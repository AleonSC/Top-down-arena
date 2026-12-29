using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace Arena
{
    /// Sound effects synthesized at startup, so the project needs no audio files.
    /// Gunshots are built from layers (muzzle crack, body blast, low thump, room
    /// tail and a small reverb); tweak the recipes in Build() to change them.
    public partial class SoundBank
    {
        const int Rate = 44100;
        const int Variants = 3;  // slightly different takes of each gunshot, played in turn

        enum Osc { Sine, Square, Triangle, Saw }

        /// Recipe for one gunshot. Decays are in seconds, filter cutoffs in Hz.
        class Gun
        {
            public float Crack, CrackDecay, CrackHighpass = 2500f;
            public float Body, BodyDecay, BodyLowpass;
            public float Thump, ThumpFrom, ThumpTo, ThumpDecay;
            public float Tail, TailDecay, TailLowpass;
            public float Reverb, Duration, Peak;
        }

        // --- The sound table ---------------------------------------------------------
        // One entry per Sfx. The recipes (Build below and each *SoundBank.cs's Build*) run once, in order, on a background thread
        // at startup (BuildAll), and leave each sound's takes in Samples; PumpClips (a few a frame) or the first play turns them
        // into clips. A sound with a file of its own ("Your own sounds" below) plays that instead. To add a sound: a name at the end of
        // Core's Sfx enum, a Set(...) recipe in its bank, and a line in Categories() if it isn't on the Effects volume.
        class Entry
        {
            public volatile float[][] Samples;  // the synthesised (or decoded) takes, until they're clips
            public AudioClip[] Clips, Muffled;
            public volatile float[][] MuffledSamples;  // the muffled takes, filtered on a worker thread, until they're clips
            public bool MuffleQueued;
            public bool Own;                    // from a file of the player's or the project's: the recipe's takes are dropped
            public float Gap;                   // shortest time between two plays of it
            public float Jitter = 0.08f;        // how far its pitch wanders from play to play (0.08 = +-4%)
            public float Last = -10f, LastMuffled = -10f;
            public int Next;                    // the take to play next (they play in turn)
        }

        static readonly int count = Enum.GetValues(typeof(Sfx)).Length;
        readonly Entry[] table;
        // The recipes' noise: one generator per build thread, re-seeded per bank (BuildAll), so each bank's sounds are the same
        // whichever thread builds it and in whatever order.
        [ThreadStatic] static System.Random buildRng;
        static System.Random rng => buildRng ?? (buildRng = new System.Random(7));
        readonly System.Random playRng = new System.Random(11);  // pitch wander, footstep takes (the main thread)
        readonly System.Threading.Thread builder;
        volatile bool built;

        /// True once every recipe has been synthesised (a second or two after startup; a sound asked for before then is skipped).
        public bool Ready => built;

        /// Wait for the build to finish (the tools; the game never waits).
        public void WaitUntilBuilt() => builder.Join();

        /// A sound's synthesised takes before they become clips (Tools/SoundCheck): null once played, or for a file of your own.
        public float[][] TakesOf(Sfx s)
        {
            WaitUntilBuilt();
            return table[(int)s].Own ? null : table[(int)s].Samples;
        }

        // --- Voices ----------------------------------------------------------------------
        // Each sound plays on a source of its own (Play, not PlayOneShot), so its pitch is its own: a free voice, or else the
        // one that started longest ago. Music has priority 0, the loops 64 and these 128, so when Unity runs out of real
        // voices it drops the oldest effects, never the music.
        const int VoiceCount = 32;
        readonly AudioSource[] voices;
        readonly float[] voiceStart;
        int nextVoice;

        static AudioSource NewSource(GameObject owner, int priority, bool loop)
        {
            var a = owner.AddComponent<AudioSource>();
            a.playOnAwake = false;
            a.spatialBlend = 0f;
            a.loop = loop;
            a.priority = priority;
            return a;
        }

        void PlayClip(AudioClip clip, float volume, float pitch)
        {
            int pick = 0;
            float oldest = float.MaxValue;
            for (int k = 0; k < voices.Length; k++)
            {
                int v = (nextVoice + k) % voices.Length;
                if (!voices[v].isPlaying)
                {
                    pick = v;
                    break;
                }
                if (voiceStart[v] < oldest)
                {
                    oldest = voiceStart[v];
                    pick = v;
                }
            }
            nextVoice = (pick + 1) % voices.Length;
            var voice = voices[pick];
            voice.clip = clip;
            voice.pitch = pitch;
            voice.volume = Mathf.Min(1f, volume);
            voiceStart[pick] = Time.unscaledTime;
            voice.Play();
        }

        public bool Muted;

        // Volume settings (0..1), set from the pause menu.
        public float Master = 1f, Weapons = 1f, Enemies = 1f, Effects = 1f, Music = 0.7f;

        // --- Music ---------------------------------------------------------------
        // All of it is yours (MusicLibrary.cs): clips from the Unity project play as they are; files from the music folder are
        // decoded on background threads the first time they're asked for, turned into clips here on the main thread, and
        // released again once they're not needed. Two sources crossfade between tracks. With no track for a moment: silence.
        class Track
        {
            public string Id;
            public float Gain;
            public volatile float[] Samples;  // the decoded file, until it's all copied into Clip
            public AudioClip Clip;
            public int Uploaded;              // samples copied into Clip so far (UploadMusic)
            public float Length;    // seconds
            public bool External;   // a clip from the Unity project: never destroyed or dropped
            public float ResumeAt;  // where to pick up next time (MusicLibrary.IsTransient tracks start over)
        }

        readonly System.Collections.Generic.Dictionary<string, Track> tracks = new System.Collections.Generic.Dictionary<string, Track>();
        readonly AudioSource[] musicVoices = new AudioSource[2];
        readonly Track[] voiceTrack = new Track[2];
        readonly float[] voiceFade = new float[2];
        int activeVoice;

        public void StartMusic(GameObject owner)
        {
            for (int v = 0; v < musicVoices.Length; v++)
            {
                musicVoices[v] = NewSource(owner, 0, true);
                musicVoices[v].volume = 0f;
            }
        }

        /// Clips from the Unity project (MusicPack.cs, Assets/Resources/Music): id -> (clip, volume).
        public readonly System.Collections.Generic.Dictionary<string, System.Collections.Generic.KeyValuePair<AudioClip, float>> Overrides =
            new System.Collections.Generic.Dictionary<string, System.Collections.Generic.KeyValuePair<AudioClip, float>>();

        /// Start loading a track if it isn't already: its clip from the Unity project, or a file `render` decodes. Safe to call every frame.
        void RequestTrack(string id, Func<float[]> render, float gain)
        {
            if (tracks.ContainsKey(id))
                return;
            if (Overrides.TryGetValue(id, out var own) && own.Key != null)
            {
                tracks[id] = new Track { Id = id, Gain = own.Value, Clip = own.Key, Length = own.Key.length, External = true };
                return;
            }
            if (render == null)
                return;
            var track = new Track { Id = id, Gain = gain };
            tracks[id] = track;
            System.Threading.ThreadPool.QueueUserWorkItem(_ => track.Samples = render());
        }

        // Track ids per enemy type, made once (UpdateMusic asks for them every frame of a run: no string building per frame).
        static readonly string[] bossIds = new string[256], factionIds = new string[256];

        static EnemyType OneReaper(EnemyType boss) => Game.IsReaper(boss) ? EnemyType.ReaperOfDusk : boss;  // (the Twin Reapers share a slot)

        /// The Music Pack slot of a boss (or a faction's mini-boss), playing while it's on the field.
        public static string BossTrackId(EnemyType boss) => bossIds[(int)boss] ?? (bossIds[(int)boss] = MusicLibrary.BossPrefix + OneReaper(boss));
        /// The Music Pack slot of a faction's own wave battle track (MusicPack.Factions).
        public static string FactionTrackId(EnemyType boss) => factionIds[(int)boss] ?? (factionIds[(int)boss] = MusicLibrary.FactionPrefix + OneReaper(boss));

        /// A Music Pack slot's clip, ready to switch to: the slot's id, or null when you gave it no clip.
        public string PackTrack(string id)
        {
            if (!Overrides.TryGetValue(id, out var own) || own.Key == null)
                return null;
            RequestTrack(id, null, own.Value);
            return id;
        }

        /// Start loading any track of the music player's library (MusicLibrary.cs) if it isn't already.
        public void RequestLibraryTrack(string id)
        {
            var e = id == null ? null : MusicLibrary.Find(id);
            if (e != null && e.Clip is AudioClip clip)
                Overrides[e.Id] = new System.Collections.Generic.KeyValuePair<AudioClip, float>(clip, e.Gain);
            if (e != null)
                RequestTrack(e.Id, e.Render, e.Gain);
        }

        /// Music player: pause or resume whatever is playing (the fades and track switches wait while paused).
        public bool MusicPaused;
        bool pauseApplied;

        /// The track on the active voice, how far into it we are, and how long it is (for the player's bar).
        public string PlayingId => voiceTrack[activeVoice] == null ? null : voiceTrack[activeVoice].Id;
        public float PlayingTime => voiceTrack[activeVoice] == null ? 0f : musicVoices[activeVoice].time;
        public float PlayingLength => voiceTrack[activeVoice] == null || !Loaded(voiceTrack[activeVoice]) ? 0f : voiceTrack[activeVoice].Length;

        /// The music's spectrum right now (MenuBeat.cs): the active voice's FFT into `into` (a power of two, 64..8192 long).
        /// False when nothing is audible (no track, paused, muted or the volume at 0), so the visuals rest.
        public bool MusicSpectrum(float[] into)
        {
            var v = musicVoices[activeVoice];
            if (v == null || voiceTrack[activeVoice] == null || !v.isPlaying || MusicPaused || Muted || v.volume < 0.01f)
                return false;
            v.GetSpectrumData(into, 0, FFTWindow.BlackmanHarris);
            return true;
        }

        /// True once the track can play (a file from the music folder takes a moment the first time).
        public bool IsTrackReady(string id) => id != null && tracks.TryGetValue(id, out var t) && Loaded(t);

        static bool Loaded(Track t) => t.Clip != null && t.Samples == null;

        // A decoded file goes into its clip a couple of seconds of samples a frame, not all at once (45 s of it is
        // 8 MB: one SetData of that is a visible hitch).
        const int UploadChunk = 2 * CustomMusic.Rate;
        readonly float[] uploadBuffer = new float[UploadChunk];

        void UploadMusic()
        {
            foreach (var t in tracks.Values)
            {
                var samples = t.Samples;
                if (samples == null)
                    continue;
                if (t.Clip == null)
                {
                    t.Clip = AudioClip.Create(t.Id, samples.Length, 1, CustomMusic.Rate, false);
                    t.Length = samples.Length / (float)CustomMusic.Rate;
                }
                int n = Math.Min(UploadChunk, samples.Length - t.Uploaded);
                var chunk = n == UploadChunk ? uploadBuffer : new float[n];
                Array.Copy(samples, t.Uploaded, chunk, 0, n);
                t.Clip.SetData(chunk, t.Uploaded);
                t.Uploaded += n;
                if (t.Uploaded >= samples.Length)
                    t.Samples = null;
                return;  // one chunk a frame
            }
        }

        /// The next time this track starts, start it from the top (used when the player picks a track).
        public void RestartTrack(string id)
        {
            if (id != null && tracks.TryGetValue(id, out var t))
                t.ResumeAt = 0f;
        }

        /// Call every frame. wanted: the track that should be playing (null for silence);
        /// keep: another track to hold on to (the music player's, under a boss's or coming up next), so it's ready in time.
        public void UpdateMusic(string wanted, string keep, float dt)
        {
            if (musicVoices[0] == null)
                return;
            PumpClips();    // sound effects built at startup become clips, a few a frame
            UploadMusic();  // decoded files go into their clips

            if (MusicPaused != pauseApplied)
            {
                pauseApplied = MusicPaused;
                for (int v = 0; v < musicVoices.Length; v++)
                    if (MusicPaused)
                        musicVoices[v].Pause();
                    else
                        musicVoices[v].UnPause();
            }
            if (MusicPaused)
                return;

            // Switch when the wanted track is ready (until then, whatever's playing carries on).
            Track want = null;
            if (wanted != null)
                tracks.TryGetValue(wanted, out want);
            bool ready = want != null && Loaded(want);
            if ((wanted == null || ready) && voiceTrack[activeVoice] != want)
            {
                activeVoice = 1 - activeVoice;
                var src = musicVoices[activeVoice];
                if (src.isPlaying)
                    Release(activeVoice);
                voiceTrack[activeVoice] = want;
                voiceFade[activeVoice] = 0f;
                if (want != null)
                {
                    src.clip = want.Clip;
                    src.time = want.ResumeAt;
                    src.Play();
                }
            }

            for (int v = 0; v < musicVoices.Length; v++)
            {
                var t = voiceTrack[v];
                bool active = v == activeVoice && t != null;
                voiceFade[v] = Mathf.Clamp01(voiceFade[v] + (active ? dt / 1.5f : -dt / 1.2f));
                musicVoices[v].volume = t == null || Muted ? 0f : voiceFade[v] * t.Gain * Master * Music;
                if (!active && voiceFade[v] <= 0f && t != null)
                    Release(v);
            }

            // Let go of the music folder's tracks nobody needs any more (they're a few MB each).
            string drop = null;
            foreach (var t in tracks.Values)
                if (MusicLibrary.IsTransient(t.Id) && Loaded(t) && t.Id != wanted && t.Id != keep && !t.External && t != voiceTrack[0] && t != voiceTrack[1])
                    drop = t.Id;
            if (drop != null)
            {
                UnityEngine.Object.Destroy(tracks[drop].Clip);
                tracks.Remove(drop);
            }
        }

        void Release(int v)
        {
            var t = voiceTrack[v];
            if (t != null && !MusicLibrary.IsTransient(t.Id))
                t.ResumeAt = musicVoices[v].time;  // pick it up where it left off
            musicVoices[v].Stop();
            voiceTrack[v] = null;
            voiceFade[v] = 0f;
        }

        public enum Category { Weapons, Enemies, Effects }

        /// Which volume slider each sound is on: the lists below, everything else Effects.
        static readonly Category[] categories = Categories();

        static Category[] Categories()
        {
            var c = new Category[count];
            for (int i = 0; i < count; i++)
                c[i] = Category.Effects;
            foreach (var s in new[] {
            Sfx.Hit, Sfx.ShotShotgun, Sfx.ShotCannon, Sfx.ShotRifle, Sfx.ShotPistol, Sfx.ShotBow, Sfx.ShotAssault,
            Sfx.ShotSniper, Sfx.ShotSmg, Sfx.ShotTurret, Sfx.ShotNova, Sfx.SpellFire, Sfx.SpellFrost, Sfx.SpellZap, Sfx.SpellArcane, Sfx.SpellHoly,
            Sfx.Throw, Sfx.SwingLight, Sfx.SwingHeavy, Sfx.ShotRepulse, Sfx.SpellChainCone, Sfx.SpellChainArc, Sfx.ShotKunai, Sfx.KatanaSwipe1,
            Sfx.KatanaSwipe2, Sfx.KatanaWindup, Sfx.KatanaLunge, Sfx.KatanaHit, Sfx.SwingRoot, Sfx.ShotSeed, Sfx.ShotSeedHit, Sfx.GreatCrash,
            Sfx.GreatHit, Sfx.GreatHitHeavy, Sfx.GreatHurl, Sfx.GreatSkewer, Sfx.GreatSwing, Sfx.TwinCut1, Sfx.TwinCut2, Sfx.TwinDraw, Sfx.TwinSpin, Sfx.TwinMoonfall, Sfx.TwinHit, Sfx.TwinHitHeavy, Sfx.TwinThrow,
            Sfx.RiotBag, Sfx.RiotBagHit, Sfx.RiotBagLoad, Sfx.RiotBall, Sfx.RiotBounce, Sfx.TwinCross, Sfx.TwinBlast, Sfx.TwinBlastLoad, Sfx.BothBarrels, Sfx.DoubleBarrelSnap, Sfx.DragonBreath, Sfx.LightCut1, Sfx.LightCut2, Sfx.LightNoon, Sfx.LightRadiant, Sfx.LightHit, Sfx.LanceRelease, Sfx.CenserSweep1,
            Sfx.CenserSweep2, Sfx.CenserWhirl, Sfx.CenserHit, Sfx.CenserHitHeavy, Sfx.LanceJab, Sfx.LanceSweep, Sfx.LanceBreach, Sfx.LanceHitSfx,
            Sfx.LanceHitHeavy, Sfx.LanceHookOut, Sfx.TankDouble, Sfx.TankMineLaunch, Sfx.TankGasLaunch, Sfx.SpellPullStart, Sfx.SpellPullHum,
            Sfx.SpellPullStop, Sfx.KnuckleJab, Sfx.KnuckleHook, Sfx.KnuckleUpper, Sfx.KnuckleSlam, Sfx.KnuckleCounter, Sfx.KnuckleArm,
            Sfx.KnuckleRocket, Sfx.KnuckleRocketHit, Sfx.KnuckleGrab, Sfx.KnuckleThrow, Sfx.KnuckleImpact, Sfx.KnuckleImpactHeavy,
                Sfx.StoneThrow, Sfx.StoneWind, Sfx.StoneSlam, Sfx.ArcTag, Sfx.ArcHop, Sfx.ArcCrack, Sfx.ArcFork, Sfx.ArcFizzle, Sfx.ArcHum,
                Sfx.ShotFireball, Sfx.ShotFireballBurn, Sfx.NunSnap, Sfx.NunBack, Sfx.NunFig8, Sfx.NunCrush, Sfx.NunCounter, Sfx.NunGuard,
                Sfx.RodentSqueak, Sfx.HeliRotor, Sfx.HeliShot, Sfx.HeliSpin, Sfx.FrostCrescent, Sfx.FrostBackhand, Sfx.FrostBloom, Sfx.FrostFan, Sfx.FrostSlamWind,
                Sfx.FrostSlam, Sfx.FrostBreak, Sfx.BlastSlash, Sfx.BlastFlurry, Sfx.BlastWhirl, Sfx.BlastCleave, Sfx.BlastFlight, Sfx.BlastTideGather, Sfx.BlastTideWave,
                Sfx.ChickCut1, Sfx.ChickCut2, Sfx.ChickDraw, Sfx.ChickSpin, Sfx.ChickMoonfall, Sfx.ChickHit, Sfx.ChickHitHeavy, Sfx.ChickThrow, Sfx.ChickCross,
                Sfx.NodNuki, Sfx.NodKesa, Sfx.NodMoon, Sfx.NodTenchi, Sfx.NodNagi, Sfx.NodKasumi, Sfx.NodNidan, Sfx.NodSenbon, Sfx.NodTsuka, Sfx.NodHiki,
                Sfx.NodToStorm, Sfx.NodToGuard, Sfx.DtShot, Sfx.DtSpool, Sfx.LitTankEngine, Sfx.LitTankCannon, Sfx.LitTankFall,
                Sfx.LitTankLand, Sfx.LitTankWarn, Sfx.LitTankHatch, Sfx.FtFireLoop, Sfx.FtWaterLoop, Sfx.FtGaleLoop, Sfx.FtFireWave, Sfx.FtWaterWave,
                Sfx.FtGaleWave, Sfx.FtBallForm, Sfx.FtFireBurst, Sfx.FtWaterBurst, Sfx.FtGaleBurst })
                c[(int)s] = Category.Weapons;
            foreach (var list in new[] { MeleeWeaponsVolume(), ThrowWeaponsVolume(), SpellWeaponsVolume(), GunWeaponsVolume() })  // the weapon banks' own lists
                foreach (var s in list)
                    c[(int)s] = Category.Weapons;
            foreach (var s in new[] {
            Sfx.EnemyShot, Sfx.BossShift, Sfx.BossCharge, Sfx.BossPulse, Sfx.BossChime, Sfx.BossLaserWarn, Sfx.BossLaser, Sfx.BossSlam,
            Sfx.BossWhoosh, Sfx.BossSiren, Sfx.BossBuzz, Sfx.BossSplat, Sfx.BossGong, Sfx.BossScythe, Sfx.BossThunder, Sfx.BossWarp, Sfx.BossRumble,
            Sfx.BossCrack, Sfx.BossCage, Sfx.BossChomp, Sfx.ZombieGroan, Sfx.ZombieRise, Sfx.ZombieSpit, Sfx.ZombieGrab, Sfx.ZombieShriek,
            Sfx.ZombieBurst, Sfx.ZombieMend, Sfx.SwarmerChomp, Sfx.SwarmerDie, Sfx.BruteStep,
            Sfx.BruteGrunt, Sfx.BruteBash, Sfx.BruteDie, Sfx.LungerTell, Sfx.LungerLeap, Sfx.LungerLand, Sfx.LungerDie,
            Sfx.SwarmerPatter, Sfx.LungerPad, Sfx.RiotYell, Sfx.RiotAttack, Sfx.RiotHup, Sfx.RiotWhoosh, Sfx.RiotShatter, Sfx.RiotDie, Sfx.RiotStep })
                c[(int)s] = Category.Enemies;
            return c;
        }

        float CategoryVolume(Sfx s)
        {
            switch (categories[(int)s])
            {
                case Category.Weapons: return Weapons;
                case Category.Enemies: return Enemies;
                default: return Effects;
            }
        }

        public SoundBank(GameObject owner)
        {
            table = new Entry[count];
            for (int i = 0; i < count; i++)
                table[i] = new Entry();
            voices = new AudioSource[VoiceCount];
            voiceStart = new float[VoiceCount];
            for (int i = 0; i < voices.Length; i++)
                voices[i] = NewSource(owner, 128, false);
            wallHumVoice = NewSource(owner, 64, true);  // the wall hum (WallHumSoundBank.cs)
            arcHumVoice = NewSource(owner, 64, true);   // Arc Lightning's charge hum (ArcLockSoundBank.cs)
            heliVoice = NewSource(owner, 64, true);     // the Attack Helicopter's rotor (HeliSoundBank.cs)
            litTankVoice = NewSource(owner, 64, true);  // A Literal Tank's engine (LitTankSoundBank.cs)
            galeHumVoice = NewSource(owner, 64, true);    // Gale Wall's field hum (GaleWallSoundBank.cs)
            ftLoopVoice = NewSource(owner, 64, true);     // the Flamethrower's (and its variants') stream (FlameStreamSoundBank.cs)
            iceSpinVoice = NewSource(owner, 64, true);    // Ice Shards' Shard Spin whirl (IceSpinSoundBank.cs)
            pitWindVoice = NewSource(owner, 64, true);    // the wind up out of a pit (PitSoundBank.cs)
            gateStaticVoice = NewSource(owner, 64, true); // the boss gate's bad signal (BossGateSoundBank.cs)
            var folderFiles = OwnSoundFiles();          // the player's own sounds (decoded on the build thread)
            LoadProjectSounds(folderFiles);
            builder = new System.Threading.Thread(() => BuildAll(folderFiles)) { IsBackground = true, Name = "SoundBank build" };
            builder.Start();
        }

        /// Every recipe, spread over a few threads: each bank (Build and each *SoundBank.cs's Build*) is one job with its own noise seed,
        /// so the result doesn't depend on which thread runs it. Banks write only their own sounds; MenuHolo runs last, alone (it
        /// replaces some of the menu's older sounds and reads their pitch wander).
        void BuildAll(List<KeyValuePair<Sfx, string[]>> folderFiles)
        {
            try
            {
                DecodeOwnSounds(folderFiles);
            }
            catch (Exception ex)
            {
                Debug.LogException(ex);
            }
            Action[] banks =
            {
                Build,
                BuildMelee,  // MeleeSoundBank.cs
                BuildWallHum,  // WallHumSoundBank.cs
                BuildArcLock,  // ArcLockSoundBank.cs
                BuildNinja,  // NinjaSoundBank.cs
                BuildKatana,  // KatanaSoundBank.cs
                BuildGreatsword,  // GreatswordSoundBank.cs
                BuildTwin,  // TwinSoundBank.cs
                BuildChicken,  // ChickenSoundBank.cs (the Twin Blades' Rubber Chicken skin)
                BuildKnuckles,  // ArcKnucklesSoundBank.cs
                BuildLight,  // LightSoundBank.cs
                BuildCenser,  // CenserSoundBank.cs
                BuildLance,  // LanceSoundBank.cs
                BuildParry,  // ParrySoundBank.cs
                BuildTreant,  // TreantSoundBank.cs
                BuildDodge,  // DodgeSoundBank.cs
                BuildFootsteps,  // FootstepSoundBank.cs
                BuildTankAlt,  // TankAltSoundBank.cs
                BuildStonespear,  // StonespearSoundBank.cs
                BuildSentryNova,  // SentryNovaSoundBank.cs
                BuildBulletRain,  // BulletRainSoundBank.cs
                BuildFireball,  // FireballSoundBank.cs
                BuildNunchaku,  // NunchakuSoundBank.cs
                BuildNodachi,  // NodachiSoundBank.cs
                BuildHeli,  // HeliSoundBank.cs
                BuildLitTank,  // LitTankSoundBank.cs
                BuildFlood,  // FloodSoundBank.cs
                BuildWaterWard,  // WaterWardSoundBank.cs
                BuildGaleWall,  // GaleWallSoundBank.cs
                BuildIceSpin,  // IceSpinSoundBank.cs
                BuildPit,  // PitSoundBank.cs
                BuildCover,  // CoverSoundBank.cs
                BuildDecoy,  // DecoyDummySoundBank.cs
                BuildDeployTurret,  // DeployTurretSoundBank.cs
                BuildOneWayDoor,  // OneWayDoorSoundBank.cs
                BuildArrivingRooms,  // ArrivingRoomSoundBank.cs
                BuildDogma,  // DogmaSoundBank.cs
                BuildCeremonialArmor,  // CeremonialArmorSoundBank.cs
                BuildFrost,  // FrostSoundBank.cs
                BuildBloodBlast,  // BloodBlastSoundBank.cs
                BuildWarhorn,  // WarhornSoundBank.cs
                BuildSiegeBell,  // SiegeBellSoundBank.cs
                BuildSleepyCat,  // SleepyCatSoundBank.cs
                BuildTwinRifle,  // TwinRifleSoundBank.cs
                BuildRiot,  // RiotSoundBank.cs
                BuildDoubleBarrel,  // DoubleBarrelSoundBank.cs
                BuildOrbital,  // OrbitalSoundBank.cs
                BuildRodent,  // RodentSoundBank.cs
                BuildRioter,  // RioterSoundBank.cs
                BuildGraze,  // GrazeSoundBank.cs
                BuildSkill,  // SkillSoundBank.cs
                BuildFlameStream,  // FlameStreamSoundBank.cs
                BuildMeleeWeapons,  // MeleeWeaponSoundBank.cs
                BuildThrowWeapons,  // ThrowWeaponSoundBank.cs
                BuildSpellWeapons,  // SpellWeaponSoundBank.cs
                BuildGunWeapons,  // GunWeaponSoundBank.cs
                BuildCompanions,  // CompanionSoundBank.cs
                BuildSoldierAbilities,  // SoldierAbilitySoundBank.cs
                BuildKnightAbilities,  // KnightAbilitySoundBank.cs
                BuildElementalistAbilities,  // ElementalistAbilitySoundBank.cs
                BuildSummonerAbilities,  // SummonerAbilitySoundBank.cs
                BuildHemomancerAbilities,  // HemomancerAbilitySoundBank.cs
                BuildNinjaAbilities,  // NinjaAbilitySoundBank.cs
                BuildArcanistAbilities,  // ArcanistAbilitySoundBank.cs
                BuildBossGate,  // BossGateSoundBank.cs
            };
            int next = -1;
            System.Threading.ThreadStart work = () =>
            {
                for (int b; (b = System.Threading.Interlocked.Increment(ref next)) < banks.Length;)
                    RunBank(banks[b], b);
            };
            // The game's main thread and the music renders need cores too: at most 4 builders, one core left free.
            var helpers = new System.Threading.Thread[Math.Max(0, Math.Min(4, Environment.ProcessorCount - 1) - 1)];
            for (int h = 0; h < helpers.Length; h++)
            {
                helpers[h] = new System.Threading.Thread(work) { IsBackground = true, Name = "SoundBank build " + (h + 1) };
                helpers[h].Start();
            }
            work();
            foreach (var h in helpers)
                h.Join();
            RunBank(BuildMenuHolo, banks.Length);  // MenuSoundBank.cs (last: it replaces some of the menu's older sounds)
            built = true;
        }

        /// One bank's recipes, with its own noise (bank 0, Build, keeps the original seed 7). A bank that throws leaves only its sounds silent.
        void RunBank(Action bank, int index)
        {
            buildRng = new System.Random(7 + 7919 * index);
            try
            {
                bank();
            }
            catch (Exception ex)
            {
                Debug.LogException(ex);
            }
        }

        void Build()
        {
            // --- Gunshots (gap = shortest time between two plays of the same sound) ---
            SetGun(Sfx.ShotShotgun, 0.1f, new Gun
            {
                Crack = 0f, CrackDecay = 0.003f, CrackHighpass = 1800f,
                Body = 1f, BodyDecay = 0.05f, BodyLowpass = 900f,
                Thump = 0.7f, ThumpFrom = 100f, ThumpTo = 45f, ThumpDecay = 0.08f,
                Tail = 0.2f, TailDecay = 0.25f, TailLowpass = 600f,
                Reverb = 0.2f, Duration = 0.4f, Peak = 0.4f,
            });
            SetGun(Sfx.ShotCannon, 0.2f, new Gun
            {
                Crack = 0.4f, CrackDecay = 0.003f, CrackHighpass = 1500f,
                Body = 1f, BodyDecay = 0.15f, BodyLowpass = 1200f,
                Thump = 1f, ThumpFrom = 90f, ThumpTo = 35f, ThumpDecay = 0.25f,
                Tail = 0.4f, TailDecay = 0.7f, TailLowpass = 500f,
                Reverb = 0.3f, Duration = 1f, Peak = 0.9f,
            });
            SetGun(Sfx.ShotRifle, 0.1f, new Gun
            {
                Crack = 1f, CrackDecay = 0.0025f, CrackHighpass = 3000f,
                Body = 0.7f, BodyDecay = 0.05f, BodyLowpass = 4000f,
                Thump = 0.5f, ThumpFrom = 180f, ThumpTo = 70f, ThumpDecay = 0.06f,
                Tail = 0.25f, TailDecay = 0.25f, TailLowpass = 1500f,
                Reverb = 0.2f, Duration = 0.45f, Peak = 0.6f,
            });
            SetGun(Sfx.ShotPistol, 0.1f, new Gun  // a snappy handgun: sharp crack, short body, a little room
            {
                Crack = 0.85f, CrackDecay = 0.002f, CrackHighpass = 2600f,
                Body = 0.75f, BodyDecay = 0.035f, BodyLowpass = 3200f,
                Thump = 0.45f, ThumpFrom = 200f, ThumpTo = 90f, ThumpDecay = 0.045f,
                Tail = 0.18f, TailDecay = 0.18f, TailLowpass = 1400f,
                Reverb = 0.15f, Duration = 0.35f, Peak = 0.5f,
            });
            SetGun(Sfx.ShotAssault, 0.07f, new Gun
            {
                Crack = 0.9f, CrackDecay = 0.002f, CrackHighpass = 2800f,
                Body = 0.75f, BodyDecay = 0.045f, BodyLowpass = 3500f,
                Thump = 0.55f, ThumpFrom = 170f, ThumpTo = 60f, ThumpDecay = 0.055f,
                Tail = 0.2f, TailDecay = 0.22f, TailLowpass = 1300f,
                Reverb = 0.18f, Duration = 0.35f, Peak = 0.55f,
            });
            SetGun(Sfx.ShotSniper, 0.2f, new Gun
            {
                Crack = 1f, CrackDecay = 0.003f, CrackHighpass = 2500f,
                Body = 0.9f, BodyDecay = 0.07f, BodyLowpass = 4500f,
                Thump = 0.8f, ThumpFrom = 120f, ThumpTo = 40f, ThumpDecay = 0.12f,
                Tail = 0.45f, TailDecay = 0.9f, TailLowpass = 1200f,
                Reverb = 0.35f, Duration = 1.2f, Peak = 0.9f,
            });
            SetGun(Sfx.ShotSmg, 0.045f, new Gun
            {
                Crack = 0.8f, CrackDecay = 0.0015f, CrackHighpass = 3000f,
                Body = 0.6f, BodyDecay = 0.03f, BodyLowpass = 3000f,
                Thump = 0.4f, ThumpFrom = 200f, ThumpTo = 90f, ThumpDecay = 0.035f,
                Tail = 0.12f, TailDecay = 0.15f, TailLowpass = 1200f,
                Reverb = 0.12f, Duration = 0.22f, Peak = 0.45f,
            });
            SetGun(Sfx.ShotTurret, 0.12f, new Gun
            {
                Crack = 0.6f, CrackDecay = 0.0015f, CrackHighpass = 3500f,
                Body = 0.5f, BodyDecay = 0.025f, BodyLowpass = 3000f,
                Thump = 0.3f, ThumpFrom = 220f, ThumpTo = 110f, ThumpDecay = 0.03f,
                Tail = 0.08f, TailDecay = 0.12f, TailLowpass = 1200f,
                Reverb = 0.1f, Duration = 0.2f, Peak = 0.3f,
            });
            SetGun(Sfx.ShotNova, 0.1f, new Gun
            {
                Crack = 0.6f, CrackDecay = 0.005f, CrackHighpass = 1500f,
                Body = 1f, BodyDecay = 0.12f, BodyLowpass = 2000f,
                Thump = 1f, ThumpFrom = 110f, ThumpTo = 40f, ThumpDecay = 0.15f,
                Tail = 0.35f, TailDecay = 0.5f, TailLowpass = 700f,
                Reverb = 0.3f, Duration = 0.8f, Peak = 0.7f,
            });
            // Enemy fire: duller and quieter, like shots from across the room.
            SetGun(Sfx.EnemyShot, 0.07f, new Gun
            {
                Crack = 0.3f, CrackDecay = 0.002f, CrackHighpass = 1500f,
                Body = 0.7f, BodyDecay = 0.04f, BodyLowpass = 1200f,
                Thump = 0.4f, ThumpFrom = 150f, ThumpTo = 60f, ThumpDecay = 0.05f,
                Tail = 0.3f, TailDecay = 0.3f, TailLowpass = 600f,
                Reverb = 0.3f, Duration = 0.4f, Peak = 0.28f,
            });
            var bow = new float[Variants][];
            for (int v = 0; v < Variants; v++)
                bow[v] = Bow(v);
            Set(Sfx.ShotBow, bow, 0.1f);

            // --- Everything else ---
            Set(Sfx.Hit, Tone(0.05f, Osc.Sine, 300f, 200f, 0.14f, noise: 1f, lowpass: 0.6f, decay: 3f), 0.045f);
            Set(Sfx.Hurt, Tone(0.18f, Osc.Square, 220f, 90f, 0.3f, lowpass: 0.4f), 0.1f);
            Set(Sfx.Explode, Tone(0.4f, Osc.Sine, 120f, 40f, 0.45f, noise: 0.8f, lowpass: 0.2f), 0.05f);
            Set(Sfx.BigExplode, Tone(1.2f, Osc.Sine, 80f, 30f, 0.7f, noise: 0.7f, lowpass: 0.1f, decay: 1.5f));
            Set(Sfx.Ability, Tone(0.25f, Osc.Sine, 300f, 900f, 0.3f, attack: 0.02f));
            Set(Sfx.Shockwave, Tone(0.5f, Osc.Saw, 200f, 50f, 0.4f, noise: 0.4f, lowpass: 0.3f));
            Set(Sfx.Blink, Tone(0.15f, Osc.Sine, 1200f, 400f, 0.25f));
            Set(Sfx.Pick, Tone(0.08f, Osc.Sine, 660f, 990f, 0.25f));
            Set(Sfx.SpellFire, Tone(0.25f, Osc.Sine, 200f, 120f, 0.3f, noise: 0.8f, lowpass: 0.25f, attack: 0.02f), 0.07f);
            Set(Sfx.SpellFrost, Tone(0.18f, Osc.Triangle, 1800f, 2600f, 0.16f, noise: 0.15f), 0.08f);
            Set(Sfx.SpellZap, Tone(0.12f, Osc.Saw, 900f, 300f, 0.2f, noise: 0.3f, lowpass: 0.6f), 0.07f);
            Set(Sfx.SpellArcane, Tone(0.2f, Osc.Sine, 500f, 1100f, 0.2f, attack: 0.01f), 0.06f);
            // The Repulsion Cannon: a compressed-air thump with a crack on the front, a rush of air through the cone, and a short room tail.
            {
                var dry = Mix(
                    Tone(0.03f, Osc.Sine, 2600f, 800f, 0.55f, noise: 1f, lowpass: 0.85f, attack: 0.0005f, decay: 3f),                       // the crack
                    Tone(0.32f, Osc.Sine, 150f, 36f, 0.95f, lowpass: 0.5f, attack: 0.002f, decay: 2.2f),                                    // the thump
                    Tone(0.2f, Osc.Sine, 650f, 180f, 0.55f, noise: 0.95f, lowpass: 0.22f, attack: 0.004f, decay: 2.4f),                     // the burst of air
                    Tone(0.36f, Osc.Saw, 240f, 70f, 0.3f, lowpass: 0.16f, attack: 0.01f, decay: 1.8f),                                      // the body of the blast
                    Concat(new float[(int)(0.04f * Rate)], Tone(0.45f, Osc.Sine, 900f, 260f, 0.26f, noise: 0.9f, lowpass: 0.14f, attack: 0.12f, decay: 1.3f)));  // air racing out
                var wet = Reverb(dry);
                var all = new float[Math.Max(dry.Length, wet.Length)];
                for (int i = 0; i < all.Length; i++)
                    all[i] = (i < dry.Length ? dry[i] : 0f) + (i < wet.Length ? wet[i] * 0.7f : 0f);
                Set(Sfx.ShotRepulse, Finish(all, 0.6f), 0.1f);
            }
            // The Undertow (the Repulsion Cannon's Alt pull): the blast run backwards. The start is an inhale, air rushing in and rising
            // to the muzzle with a vacuum motor spinning up under it; the hum is that motor and a swirl of air, made to overlap itself as
            // it's repeated (RepelHumEvery); letting go is a soft cork-like pop and a sigh of air.
            {
                var rush = Reverse(Tone(0.42f, Osc.Sine, 900f, 260f, 0.5f, noise: 0.95f, lowpass: 0.2f, attack: 0.003f, decay: 2.2f));
                var motor = Tremolo(Tone(0.55f, Osc.Saw, 70f, 150f, 0.32f, lowpass: 0.14f, attack: 0.12f, decay: 0.6f), 22f, 0.45f);
                var whine = Tone(0.55f, Osc.Sine, 380f, 760f, 0.1f, attack: 0.2f, decay: 1f);
                var suck = Concat(new float[(int)(0.36f * Rate)], Tone(0.12f, Osc.Sine, 110f, 220f, 0.45f, lowpass: 0.4f, attack: 0.01f, decay: 3f));
                Set(Sfx.SpellPullStart, Finish(Mix(rush, motor, whine, suck), 0.5f), 0.15f);
                Set(Sfx.SpellPullHum, Finish(Mix(
                    Tremolo(Tone(0.8f, Osc.Saw, 150f, 150f, 0.3f, lowpass: 0.12f, attack: 0.15f, decay: 0.5f), 22f, 0.4f),             // the motor
                    Tremolo(Tone(0.8f, Osc.Sine, 700f, 520f, 0.32f, noise: 1f, lowpass: 0.16f, attack: 0.18f, decay: 0.6f), 6f, 0.6f),  // air swirling in
                    Tone(0.8f, Osc.Sine, 760f, 740f, 0.06f, attack: 0.2f, decay: 0.6f)), 0.32f), 0.3f);                              // the whine held
                Set(Sfx.SpellPullStop, Finish(Mix(
                    Tone(0.16f, Osc.Sine, 260f, 70f, 0.7f, lowpass: 0.5f, attack: 0.002f, decay: 2.5f),                                  // the pop
                    Tone(0.3f, Osc.Sine, 500f, 160f, 0.3f, noise: 0.95f, lowpass: 0.15f, attack: 0.01f, decay: 2f)), 0.42f), 0.12f);     // air let go
            }
            // Chain Light: a bright flash and rising shimmer, a buzzing zap, and a crackle of light arcing to each enemy.
            Set(Sfx.SpellChainCone, Finish(Mix(
                Tone(0.1f, Osc.Sine, 3400f, 900f, 0.5f, noise: 0.8f, lowpass: 0.85f, attack: 0.001f, decay: 3f),                                          // the flash
                Tremolo(Tone(0.42f, Osc.Saw, 560f, 170f, 0.5f, noise: 0.15f, lowpass: 0.4f, attack: 0.004f, decay: 1.5f), 52f, 0.55f),               // the zap
                Notes(new[] { 1568f, 2093f, 2637f, 3136f, 4186f }, 0.035f, Osc.Sine, 0.22f, 1f),                                                       // light, rising
                Crackle(0.38f, 26)), 0.5f), 0.1f);
            Set(Sfx.SpellChainArc, Finish(Mix(
                Tone(0.07f, Osc.Square, 2200f, 700f, 0.35f, noise: 0.35f, lowpass: 0.7f, attack: 0.0008f, decay: 3f),
                Crackle(0.14f, 7)), 0.3f), 0.05f);
            Set(Sfx.SpellHoly, Notes(new[] { 1047f, 1319f }, 0.06f, Osc.Sine, 0.18f, 1f), 0.1f);
            Set(Sfx.Throw, Tone(0.1f, Osc.Sine, 400f, 200f, 0.16f, noise: 0.6f, lowpass: 0.3f), 0.07f);
            // Knight: a quick airy whoosh, a heavier one with a low thud, and steel on steel.
            Set(Sfx.SwingLight, Tone(0.12f, Osc.Sine, 900f, 300f, 0.14f, noise: 0.85f, lowpass: 0.45f, attack: 0.02f), 0.05f);
            Set(Sfx.SwingHeavy, Tone(0.26f, Osc.Sine, 260f, 70f, 0.3f, noise: 0.6f, lowpass: 0.22f, attack: 0.03f), 0.08f);
            Set(Sfx.Clang, Tone(0.3f, Osc.Square, 1400f, 1250f, 0.16f, noise: 0.1f, lowpass: 0.7f, decay: 4f), 0.08f);
            // Bosses: soft cues when they start an ability (kept quiet under the bullets).
            Set(Sfx.BossShift, Tone(0.45f, Osc.Sine, 140f, 200f, 0.1f, lowpass: 0.4f, attack: 0.12f, decay: 1.5f), 0.3f);
            Set(Sfx.BossCharge, Tone(0.6f, Osc.Triangle, 260f, 620f, 0.08f, lowpass: 0.5f, attack: 0.25f, decay: 1.2f), 0.3f);
            Set(Sfx.BossPulse, Tone(0.5f, Osc.Sine, 95f, 45f, 0.16f, noise: 0.15f, lowpass: 0.15f, attack: 0.02f, decay: 1.5f), 0.3f);
            Set(Sfx.BossChime, Notes(new[] { 392f, 523f, 659f }, 0.09f, Osc.Sine, 0.09f, 1f), 0.3f);
            // Bosses' own mechanics: each boss's attacks have a sound of their own (wired in each boss's file).
            Set(Sfx.BossLaserWarn, Tone(0.7f, Osc.Triangle, 380f, 1500f, 0.14f, lowpass: 0.5f, attack: 0.45f, decay: 0.6f), 0.25f);  // a thin rising whine
            Set(Sfx.BossLaser, Finish(Mix(Tremolo(Tone(0.65f, Osc.Saw, 160f, 120f, 0.5f, noise: 0.12f, lowpass: 0.35f, attack: 0.01f, decay: 1f), 38f, 0.5f),
                Tone(0.5f, Osc.Sine, 1300f, 900f, 0.18f, attack: 0.005f, decay: 2f)), 0.32f), 0.25f);  // a buzzing beam with a bright edge
            Set(Sfx.BossSlam, Finish(Mix(Tone(0.9f, Osc.Sine, 75f, 28f, 1f, noise: 0.5f, lowpass: 0.08f, attack: 0.002f, decay: 2.2f),
                Tone(0.08f, Osc.Sine, 900f, 300f, 0.5f, noise: 0.9f, lowpass: 0.5f, decay: 3f)), 0.6f), 0.15f);  // a crack, then a deep thud
            Set(Sfx.BossWhoosh, Tone(0.45f, Osc.Sine, 320f, 90f, 0.5f, noise: 0.9f, lowpass: 0.22f, attack: 0.12f, decay: 1.3f), 0.12f);  // something big rushing past
            Set(Sfx.BossSiren, Finish(Concat(Tone(0.22f, Osc.Square, 660f, 660f, 0.3f, lowpass: 0.25f, attack: 0.02f, decay: 0.3f), Tone(0.22f, Osc.Square, 880f, 880f, 0.3f, lowpass: 0.25f, attack: 0.02f, decay: 0.3f),
                Tone(0.22f, Osc.Square, 660f, 660f, 0.3f, lowpass: 0.25f, attack: 0.02f, decay: 0.3f), Tone(0.3f, Osc.Square, 880f, 880f, 0.3f, lowpass: 0.25f, attack: 0.02f, decay: 1.5f)), 0.14f), 0.8f);  // the prison alarm
            Set(Sfx.BossBuzz, Finish(Tremolo(Tone(0.75f, Osc.Saw, 150f, 175f, 0.6f, noise: 0.2f, lowpass: 0.3f, attack: 0.12f, decay: 0.8f), 27f, 0.7f), 0.22f), 0.3f);  // a swarm
            Set(Sfx.BossSplat, Tone(0.28f, Osc.Sine, 190f, 55f, 0.38f, noise: 0.65f, lowpass: 0.3f, attack: 0.002f, decay: 3f), 0.1f);  // something wet landing
            Set(Sfx.BossGong, Finish(Reverb(Bell(1.8f, 98f, 0.6f)), 0.42f), 0.6f);  // a deep bell: phase shifts, rites, tolls
            Set(Sfx.BossScythe, Finish(Mix(Tone(0.22f, Osc.Sine, 1200f, 350f, 0.4f, noise: 0.85f, lowpass: 0.5f, attack: 0.03f, decay: 1.6f),
                Tone(0.35f, Osc.Sine, 2300f, 2050f, 0.12f, attack: 0.04f, decay: 2.5f)), 0.36f), 0.1f);  // a blade's swish with a ring
            Set(Sfx.BossThunder, Finish(Mix(Tone(0.1f, Osc.Sine, 2000f, 600f, 0.9f, noise: 1f, lowpass: 0.8f, decay: 4f),
                Tremolo(Tone(1.6f, Osc.Sine, 60f, 35f, 0.8f, noise: 0.7f, lowpass: 0.04f, attack: 0.03f, decay: 1.6f), 6f, 0.4f)), 0.6f), 0.2f);  // a crack, then rolling thunder
            Set(Sfx.BossWarp, Finish(Reverse(Tone(0.85f, Osc.Sine, 700f, 70f, 0.5f, noise: 0.35f, lowpass: 0.28f, decay: 2f)), 0.34f), 0.4f);  // an in-rush: something pulling everything in
            Set(Sfx.BossRumble, Finish(Tremolo(Tone(1.3f, Osc.Sine, 50f, 38f, 0.8f, noise: 0.8f, lowpass: 0.035f, attack: 0.2f, decay: 1.2f), 9f, 0.5f), 0.5f), 0.4f);  // the ground shaking
            Set(Sfx.BossCrack, Finish(Mix(Crackle(0.35f, 7), Tone(0.3f, Osc.Sine, 120f, 50f, 0.6f, noise: 0.5f, lowpass: 0.12f, decay: 2.5f)), 0.42f), 0.15f);  // stone breaking
            Set(Sfx.BossCage, Finish(Concat(Tone(0.12f, Osc.Square, 720f, 690f, 0.3f, noise: 0.1f, lowpass: 0.6f, decay: 4f), Tone(0.4f, Osc.Square, 540f, 520f, 0.3f, noise: 0.1f, lowpass: 0.6f, decay: 3.5f)), 0.3f), 0.3f);  // bars slamming shut
            Set(Sfx.BossChomp, Finish(Concat(Tone(0.08f, Osc.Sine, 160f, 80f, 0.6f, noise: 0.6f, lowpass: 0.2f, decay: 3f), Tone(0.16f, Osc.Sine, 140f, 60f, 0.8f, noise: 0.5f, lowpass: 0.18f, decay: 3f)), 0.45f), 0.12f);  // jaws snapping shut

            // The upgrade picker (PickSounds.cs): the gold pillar rising out of you, each card flying out (a little higher
            // each time: the takes play in turn) and landing with a bell ping (rising across the three cards), a sparkle for
            // a very rare or better, the cards flying back in, and yours landing in you with a warm chord.
            Set(Sfx.PickRise, Finish(Reverb(Mix(Tone(0.75f, Osc.Sine, 220f, 880f, 0.3f, attack: 0.03f, decay: 1.3f),
                Tremolo(Tone(0.75f, Osc.Triangle, 880f, 1760f, 0.1f, attack: 0.15f, decay: 1.6f), 14f, 0.5f),
                Tone(0.55f, Osc.Sine, 300f, 90f, 0.25f, noise: 0.8f, lowpass: 0.25f, attack: 0.15f, decay: 1.4f))), 0.38f), 0.3f);
            var cardOut = new float[3][];
            var cardLand = new float[3][];
            float[] pings = { 1047f, 1175f, 1319f };  // C6, D6, E6
            for (int k = 0; k < 3; k++)
            {
                float f0 = 500f * (1f + 0.18f * k);
                cardOut[k] = Finish(Tone(0.17f, Osc.Sine, f0, f0 * 1.6f, 0.14f, noise: 0.7f, lowpass: 0.4f, attack: 0.03f, decay: 2f), 0.22f);
                cardLand[k] = Finish(Mix(Tone(0.05f, Osc.Sine, 260f, 140f, 0.35f, noise: 0.5f, lowpass: 0.3f, decay: 4f),
                    Tone(0.3f, Osc.Sine, pings[k], pings[k], 0.14f, attack: 0.002f, decay: 3f)), 0.26f);
            }
            Set(Sfx.PickCardOut, cardOut, 0.04f);
            Set(Sfx.PickCardLand, cardLand, 0.04f);
            Set(Sfx.PickRare, Finish(Notes(new[] { 1568f, 2093f, 2637f }, 0.045f, Osc.Sine, 0.12f, 1f), 0.2f), 0.1f);
            Set(Sfx.PickReturn, Finish(Reverse(Tone(0.3f, Osc.Sine, 900f, 300f, 0.14f, noise: 0.7f, lowpass: 0.35f, decay: 2f)), 0.22f), 0.05f);
            Set(Sfx.PickAbsorb, Finish(Reverb(Mix(Tone(0.5f, Osc.Sine, 110f, 70f, 0.4f, noise: 0.2f, lowpass: 0.15f, attack: 0.005f, decay: 2f),
                Tone(0.65f, Osc.Sine, 523f, 523f, 0.12f, attack: 0.01f, decay: 1.6f), Tone(0.65f, Osc.Sine, 659f, 659f, 0.1f, attack: 0.01f, decay: 1.6f),
                Tone(0.65f, Osc.Sine, 784f, 784f, 0.1f, attack: 0.01f, decay: 1.6f), Tone(0.4f, Osc.Sine, 1568f, 1568f, 0.05f, attack: 0.02f, decay: 2.5f))), 0.4f), 0.2f);

            // A run launching (LaunchIntro.cs): the lobby sweeping away, the ripple across the arena, each pillar beaming
            // down (a falling shimmer) and landing (a thump with a chime, rising player by player: the takes play in turn),
            // and the HUD sliding in. The fight's own WaveStart plays as WAVE 1 pops in.
            Set(Sfx.LaunchSweep, Finish(Mix(Tone(0.7f, Osc.Sine, 420f, 140f, 0.35f, noise: 0.9f, lowpass: 0.25f, attack: 0.18f, decay: 1.4f),
                Tone(0.6f, Osc.Triangle, 660f, 990f, 0.06f, attack: 0.2f, decay: 1.8f)), 0.3f), 0.5f);
            Set(Sfx.LaunchRipple, Finish(Reverb(Mix(Tone(0.9f, Osc.Sine, 85f, 38f, 0.7f, noise: 0.2f, lowpass: 0.1f, attack: 0.01f, decay: 2.2f),
                Tremolo(Tone(0.8f, Osc.Triangle, 1320f, 1760f, 0.06f, attack: 0.1f, decay: 1.8f), 11f, 0.5f))), 0.45f), 0.5f);
            Set(Sfx.LaunchBeam, Finish(Mix(Tone(0.35f, Osc.Triangle, 2400f, 700f, 0.12f, attack: 0.01f, decay: 1.6f),
                Tone(0.35f, Osc.Sine, 900f, 300f, 0.12f, noise: 0.5f, lowpass: 0.4f, attack: 0.02f, decay: 1.6f)), 0.26f), 0.08f);
            var lands = new float[3][];
            float[] chimes = { 784f, 988f, 1175f };  // G5, B5, D6
            for (int k = 0; k < 3; k++)
                lands[k] = Finish(Mix(Tone(0.3f, Osc.Sine, 130f, 55f, 0.6f, noise: 0.3f, lowpass: 0.15f, attack: 0.002f, decay: 2.5f),
                    Tone(0.45f, Osc.Sine, chimes[k], chimes[k], 0.15f, attack: 0.005f, decay: 2.5f), Tone(0.35f, Osc.Sine, chimes[k] * 2f, chimes[k] * 2f, 0.05f, attack: 0.005f, decay: 3f)), 0.4f);
            Set(Sfx.LaunchLand, lands, 0.08f);
            Set(Sfx.LaunchHud, Finish(Tone(0.25f, Osc.Sine, 380f, 760f, 0.12f, noise: 0.6f, lowpass: 0.35f, attack: 0.05f, decay: 2f), 0.2f), 0.3f);

            // The pause menu (WindowAnim.cs; it now uses the settle and the close; the ticks were its old glitch opening's): a key tick
            // for each letter of PAUSED (three pitches, played in turn), a low CRT thunk as the panel settles, and a short backwards
            // digital tear (chopped square chirps and static) as it closes.
            float[] silence = Tone(0.012f, Osc.Sine, 100f, 100f, 0f);
            var ticks = new float[3][];
            for (int k = 0; k < 3; k++)
                ticks[k] = Finish(Mix(Tone(0.03f, Osc.Square, 2000f + 300f * k, 1900f + 300f * k, 0.1f, lowpass: 0.5f, attack: 0.001f, decay: 6f),
                    Tone(0.012f, Osc.Sine, 500f, 500f, 0.12f, noise: 1f, lowpass: 0.6f, attack: 0.001f, decay: 5f)), 0.16f);
            Set(Sfx.PauseType, ticks, 0.03f);
            Set(Sfx.PauseSettle, Finish(Mix(Tone(0.35f, Osc.Sine, 140f, 62f, 0.4f, noise: 0.1f, lowpass: 0.15f, attack: 0.003f, decay: 2.5f),
                Tremolo(Tone(0.3f, Osc.Saw, 60f, 60f, 0.05f, lowpass: 0.08f, attack: 0.01f, decay: 2.5f), 50f, 0.6f),
                Tone(0.15f, Osc.Sine, 1600f, 1600f, 0.03f, attack: 0.002f, decay: 4f)), 0.3f), 0.2f);
            Set(Sfx.PauseClose, Finish(Reverse(Concat(Tone(0.03f, Osc.Square, 1500f, 1300f, 0.2f, lowpass: 0.6f, attack: 0.001f, decay: 1f), silence,
                Tone(0.04f, Osc.Sine, 600f, 600f, 0.25f, noise: 1f, lowpass: 0.7f, attack: 0.001f, decay: 1f),
                Tone(0.07f, Osc.Saw, 300f, 120f, 0.25f, noise: 0.4f, lowpass: 0.35f, attack: 0.001f, decay: 2f))), 0.26f), 0.15f);

            // The Radiant Orb (RadiantOrb.cs): a rising shimmer as it's cast, a small twinkle (three takes, in turn) each time its
            // tick touches an enemy or an ally, and a falling shimmer as it fades.
            Set(Sfx.RadiantCast, Finish(Reverb(Mix(Tone(0.35f, Osc.Sine, 700f, 1400f, 0.18f, attack: 0.03f, decay: 2f),
                Tone(0.4f, Osc.Triangle, 1047f, 2093f, 0.08f, attack: 0.05f, decay: 2f), Tone(0.3f, Osc.Sine, 1568f, 2349f, 0.05f, attack: 0.08f, decay: 2.5f))), 0.28f), 0.1f);
            var twinkles = new float[3][];
            float[][] pairs = { new[] { 2093f, 2637f }, new[] { 1760f, 2349f }, new[] { 1976f, 2794f } };
            for (int k = 0; k < 3; k++)
                twinkles[k] = Finish(Notes(pairs[k], 0.04f, Osc.Sine, 0.1f, 1f), 0.1f);
            Set(Sfx.RadiantTouch, twinkles, 0.1f);
            Set(Sfx.RadiantFade, Finish(Reverb(Mix(Tone(0.4f, Osc.Sine, 1400f, 500f, 0.16f, attack: 0.01f, decay: 2.2f),
                Tone(0.4f, Osc.Triangle, 2100f, 900f, 0.06f, attack: 0.01f, decay: 2.5f))), 0.22f), 0.1f);

            // Zombie Infection: rasping, wet and low. Groans come in three takes so a horde doesn't repeat itself.
            Set(Sfx.ZombieGroan, new[] {
                Tone(0.7f, Osc.Saw, 95f, 60f, 0.32f, noise: 0.3f, lowpass: 0.12f, attack: 0.12f, decay: 1.6f),
                Tone(0.8f, Osc.Saw, 80f, 50f, 0.3f, noise: 0.35f, lowpass: 0.1f, attack: 0.15f, decay: 1.4f),
                Tone(0.6f, Osc.Saw, 120f, 70f, 0.3f, noise: 0.25f, lowpass: 0.14f, attack: 0.1f, decay: 1.8f) }, 0.3f);
            Set(Sfx.ZombieRise, Mix(Tone(0.5f, Osc.Saw, 55f, 130f, 0.3f, noise: 0.4f, lowpass: 0.1f, attack: 0.2f, decay: 1.2f),
                Tone(0.25f, Osc.Sine, 160f, 50f, 0.25f, noise: 0.7f, lowpass: 0.3f, attack: 0.01f, decay: 3f)), 0.15f);
            Set(Sfx.ZombieSpit, Mix(Tone(0.12f, Osc.Sine, 300f, 700f, 0.2f, noise: 0.5f, lowpass: 0.4f, attack: 0.005f, decay: 3f),
                Tone(0.2f, Osc.Sine, 500f, 150f, 0.15f, noise: 0.7f, lowpass: 0.3f, attack: 0.03f, decay: 3f)), 0.2f);
            Set(Sfx.ZombieGrab, Mix(Tone(0.3f, Osc.Saw, 140f, 70f, 0.35f, noise: 0.3f, lowpass: 0.15f, attack: 0.005f, decay: 2.5f),
                Tone(0.12f, Osc.Sine, 200f, 60f, 0.3f, noise: 0.5f, lowpass: 0.25f, attack: 0.002f, decay: 4f)), 0.2f);
            Set(Sfx.ZombieShriek, Mix(Tone(0.8f, Osc.Saw, 700f, 1500f, 0.25f, noise: 0.25f, lowpass: 0.6f, attack: 0.02f, decay: 1.5f),
                Tone(0.8f, Osc.Square, 1050f, 2100f, 0.1f, attack: 0.05f, decay: 1.5f)), 0.5f);
            Set(Sfx.ZombieBurst, Mix(Tone(0.4f, Osc.Sine, 120f, 40f, 0.4f, noise: 0.6f, lowpass: 0.2f, attack: 0.002f, decay: 2.5f),
                Tone(0.3f, Osc.Sine, 400f, 120f, 0.2f, noise: 0.8f, lowpass: 0.4f, attack: 0.002f, decay: 3f)), 0.15f);
            Set(Sfx.ZombieMend, Notes(new[] { 330f, 440f, 392f }, 0.1f, Osc.Triangle, 0.18f, 0.5f), 0.3f);

            // The profile picker and the menu (ProfileTransition.cs): a two-note select click, a sweep as your point opens into the box (and backwards),
            // a pen scratch for the title, the bar sliding up, and a low chord as the menu settles.
            Set(Sfx.ProfSelect, Finish(Concat(Tone(0.09f, Osc.Triangle, 520f, 780f, 0.22f, attack: 0.003f, decay: 2.5f),
                Tone(0.14f, Osc.Triangle, 780f, 1170f, 0.2f, attack: 0.003f, decay: 2.5f)), 0.3f), 0.1f);
            var sweep = Mix(Tone(0.5f, Osc.Sine, 300f, 1400f, 0.14f, attack: 0.12f, decay: 1.5f), Tone(0.5f, Osc.Sine, 450f, 2100f, 0.05f, attack: 0.12f, decay: 1.5f));
            Set(Sfx.ProfSweep, Finish(sweep, 0.2f), 0.3f);
            Set(Sfx.ProfSweepBack, Finish(Reverse(Mix(Tone(0.5f, Osc.Sine, 300f, 1400f, 0.14f, attack: 0.12f, decay: 1.5f), Tone(0.5f, Osc.Sine, 450f, 2100f, 0.05f, attack: 0.12f, decay: 1.5f))), 0.2f), 0.3f);
            Set(Sfx.ProfScratch, Finish(Tremolo(Tone(0.55f, Osc.Sine, 2800f, 3800f, 0.1f, noise: 1f, lowpass: 0.75f, attack: 0.05f, decay: 0.8f), 24f, 0.7f), 0.1f), 0.3f);
            Set(Sfx.ProfBar, Finish(Mix(Tone(0.3f, Osc.Sine, 900f, 300f, 0.12f, noise: 0.9f, lowpass: 0.2f, attack: 0.05f, decay: 2f),
                Tone(0.25f, Osc.Sine, 200f, 250f, 0.06f, attack: 0.08f, decay: 2f)), 0.16f), 0.2f);
            Set(Sfx.ProfChord, Finish(Reverb(Mix(Tone(0.85f, Osc.Sine, 110f, 110f, 0.12f, attack: 0.03f, decay: 2f), Tone(0.85f, Osc.Triangle, 165f, 165f, 0.12f, attack: 0.03f, decay: 2f),
                Tone(0.85f, Osc.Sine, 220f, 220f, 0.12f, attack: 0.03f, decay: 2f), Tone(0.85f, Osc.Triangle, 277f, 277f, 0.1f, attack: 0.03f, decay: 2f))), 0.22f), 0.4f);

            // The menu title typing (MenuIntro.cs): a mechanical keyboard. Each key is a click over a soft thock (four takes, slightly
            // different pitch, played in turn); the space bar is deeper; the last letter is Enter, a bigger thock.
            var titleKeys = new float[4][];
            float[] keyHz = { 0.92f, 1f, 1.08f, 0.97f };
            for (int k = 0; k < 4; k++)
                titleKeys[k] = Finish(Mix(Tone(0.008f, Osc.Sine, 2200f * keyHz[k], 2200f * keyHz[k], 0.18f, noise: 0.9f, lowpass: 0.6f, attack: 0.001f, decay: 3f),
                    Tone(0.045f, Osc.Sine, 150f * keyHz[k], 90f, 0.22f, attack: 0.002f, decay: 3f)), 0.2f);
            Set(Sfx.TitleKey, titleKeys, 0f);
            Set(Sfx.TitleSpace, Finish(Mix(Tone(0.012f, Osc.Sine, 1500f, 1500f, 0.16f, noise: 0.9f, lowpass: 0.5f, attack: 0.001f, decay: 3f),
                Tone(0.07f, Osc.Sine, 95f, 60f, 0.3f, attack: 0.002f, decay: 3f)), 0.26f), 0f);
            Set(Sfx.TitleEnter, Finish(Mix(Tone(0.014f, Osc.Sine, 1400f, 1400f, 0.22f, noise: 0.9f, lowpass: 0.5f, attack: 0.001f, decay: 3f),
                Tone(0.12f, Osc.Sine, 110f, 55f, 0.4f, attack: 0.002f, decay: 3f)), 0.34f), 0f);

            // A saved run's row being hovered (RunRowHover, MenuHolo.cs): a dry tick with a puff of tape hiss, like a head touching the tape. Three takes, rotated.
            var hover = new float[3][];
            float[] hoverHz = { 0.95f, 1f, 1.06f };
            for (int k = 0; k < 3; k++)
                hover[k] = Finish(Mix(Tone(0.012f, Osc.Sine, 5500f, 5500f, 0.12f, noise: 1f, lowpass: 0.9f, attack: 0.001f, decay: 3f),
                    Tone(0.018f, Osc.Sine, 1200f * hoverHz[k], 900f, 0.09f, attack: 0.001f, decay: 3f)), 0.14f);
            Set(Sfx.MenuHover, hover, 0.04f);

            // The main menu's bay (MenuMachine.cs): two beeps (takes rotated), the doors' servo whine and its reverse, a clamp click, the screen's
            // power-on zap, a falling whirr for each key leaving, a ratchet tick as it lands, the box lifting, its seating thud, and a flap click per header letter.
            Set(Sfx.BayBeep, new[] { Finish(Tone(0.07f, Osc.Sine, 1320f, 1320f, 0.3f, attack: 0.004f, decay: 2.5f), 0.26f),
                Finish(Tone(0.07f, Osc.Sine, 1760f, 1760f, 0.3f, attack: 0.004f, decay: 2.5f), 0.26f) }, 0.04f);
            Set(Sfx.BayServo, Finish(Tone(0.32f, Osc.Saw, 280f, 920f, 0.1f, lowpass: 0.12f, attack: 0.05f, decay: 1.2f), 0.22f), 0.1f);
            Set(Sfx.BayServoBack, Finish(Reverse(Tone(0.32f, Osc.Saw, 280f, 920f, 0.1f, lowpass: 0.12f, attack: 0.05f, decay: 1.2f)), 0.22f), 0.1f);
            Set(Sfx.BayClamp, Finish(Concat(Tone(0.012f, Osc.Sine, 2600f, 2600f, 0.3f, noise: 1f, lowpass: 0.6f, attack: 0.001f, decay: 3f),
                Tone(0.03f, Osc.Sine, 700f, 400f, 0.25f, noise: 0.6f, lowpass: 0.3f, attack: 0.001f, decay: 3f)), 0.3f), 0.05f);
            Set(Sfx.BayZap, Finish(Mix(Tone(0.18f, Osc.Saw, 90f, 2400f, 0.12f, lowpass: 0.4f, attack: 0.005f, decay: 1.5f),
                Tone(0.15f, Osc.Sine, 3500f, 3500f, 0.1f, noise: 1f, lowpass: 0.8f, attack: 0.002f, decay: 3f)), 0.2f), 0.05f);
            Set(Sfx.BayWhirr, Finish(Tone(0.24f, Osc.Saw, 700f, 260f, 0.07f, lowpass: 0.12f, attack: 0.03f, decay: 1.5f), 0.16f), 0.03f);
            Set(Sfx.BayTick, Finish(Mix(Tone(0.008f, Osc.Sine, 3600f, 3600f, 0.2f, noise: 1f, lowpass: 0.7f, attack: 0.001f, decay: 3f),
                Tone(0.02f, Osc.Square, 520f, 520f, 0.05f, attack: 0.001f, decay: 3f)), 0.22f), 0.03f);
            Set(Sfx.BayLift, Finish(Tone(0.24f, Osc.Saw, 420f, 760f, 0.08f, lowpass: 0.12f, attack: 0.04f, decay: 1.4f), 0.18f), 0.05f);
            Set(Sfx.BaySeat, Finish(Mix(Tone(0.18f, Osc.Sine, 95f, 40f, 0.45f, attack: 0.002f, decay: 3f),
                Tone(0.08f, Osc.Sine, 320f, 320f, 0.3f, noise: 1f, lowpass: 0.15f, attack: 0.001f, decay: 3f)), 0.4f), 0.05f);
            var clacks = new float[3][];
            float[] clackHz = { 0.92f, 1f, 1.1f };
            for (int k = 0; k < 3; k++)
                clacks[k] = Finish(Mix(Tone(0.014f, Osc.Sine, 2300f * clackHz[k], 2300f * clackHz[k], 0.25f, noise: 0.9f, lowpass: 0.6f, attack: 0.001f, decay: 3f),
                    Tone(0.01f, Osc.Square, 700f * clackHz[k], 700f * clackHz[k], 0.05f, attack: 0.001f, decay: 3f)), 0.16f);
            Set(Sfx.BayClack, clacks, 0.015f);

            // New run's CRT boot (LobbyCrt.cs): a degauss thump with a rising whine, a soft key per typed character (takes rotated), a two-tone beep per log line,
            // the scan line's rising sweep, and a short ready chime.
            Set(Sfx.CrtPower, Finish(Mix(Tone(0.35f, Osc.Sine, 70f, 38f, 0.5f, attack: 0.003f, decay: 2.5f),
                Tone(0.9f, Osc.Saw, 120f, 1800f, 0.07f, lowpass: 0.2f, attack: 0.15f, decay: 1.6f),
                Tone(0.2f, Osc.Sine, 3000f, 3000f, 0.08f, noise: 1f, lowpass: 0.8f, attack: 0.002f, decay: 3f)), 0.4f), 0.05f);
            var ctype = new float[3][];
            float[] ctypeHz = { 0.94f, 1f, 1.08f };
            for (int k = 0; k < 3; k++)
                ctype[k] = Finish(Mix(Tone(0.01f, Osc.Sine, 2800f * ctypeHz[k], 2800f * ctypeHz[k], 0.18f, noise: 0.9f, lowpass: 0.6f, attack: 0.001f, decay: 3f),
                    Tone(0.025f, Osc.Square, 900f * ctypeHz[k], 900f * ctypeHz[k], 0.05f, attack: 0.001f, decay: 3f)), 0.14f);
            Set(Sfx.CrtType, ctype, 0.01f);
            Set(Sfx.CrtLine, Finish(Concat(Tone(0.06f, Osc.Square, 880f, 880f, 0.1f, lowpass: 0.4f, attack: 0.003f, decay: 2.5f),
                Tone(0.09f, Osc.Square, 1320f, 1320f, 0.1f, lowpass: 0.4f, attack: 0.003f, decay: 2.5f)), 0.2f), 0.04f);
            Set(Sfx.CrtSweep, Finish(Mix(Tone(1.0f, Osc.Saw, 200f, 1400f, 0.08f, lowpass: 0.25f, attack: 0.1f, decay: 1.2f),
                Tone(1.0f, Osc.Sine, 3200f, 5200f, 0.04f, noise: 0.6f, lowpass: 0.8f, attack: 0.2f, decay: 1.5f)), 0.22f), 0.05f);
            Set(Sfx.CrtReady, Finish(Notes(new[] { 784f, 1047f, 1568f }, 0.09f, Osc.Sine, 0.22f, 1f), 0.3f), 0.05f);

            // Picking a profile disk (ProfileTransition.cs): the clamps let go (a clunk and a rising servo), a whoosh as the disk flies up, a plastic
            // clack as it tips flat, a hissing slide into the slot (backwards, with a pop, for the eject), a latch click, the drive's read chatter
            // (two ticking noises at different rates) and a two-note chime when the profile is loaded.
            Set(Sfx.DiskLift, Finish(Mix(Tone(0.09f, Osc.Sine, 130f, 70f, 0.3f, noise: 0.5f, lowpass: 0.25f, attack: 0.002f, decay: 3f),
                Tone(0.14f, Osc.Triangle, 900f, 1500f, 0.06f, attack: 0.01f, decay: 3f)), 0.3f), 0.1f);
            Set(Sfx.DiskFly, Finish(Mix(Tone(1.0f, Osc.Sine, 300f, 1100f, 0.12f, noise: 1f, lowpass: 0.5f, attack: 0.35f, decay: 2f),
                Tone(1.0f, Osc.Sine, 200f, 520f, 0.06f, attack: 0.35f, decay: 2f)), 0.2f), 0.3f);
            Set(Sfx.DiskTip, Finish(Mix(Tone(0.05f, Osc.Square, 700f, 420f, 0.12f, noise: 0.5f, lowpass: 0.5f, attack: 0.001f, decay: 5f),
                Tone(0.08f, Osc.Sine, 260f, 150f, 0.22f, attack: 0.001f, decay: 4f)), 0.3f), 0.1f);
            Set(Sfx.DiskSlide, Finish(Mix(Tremolo(Tone(0.42f, Osc.Sine, 500f, 900f, 0.1f, noise: 0.9f, lowpass: 0.35f, attack: 0.03f, decay: 1.2f), 40f, 0.5f),
                Tone(0.4f, Osc.Sine, 160f, 260f, 0.08f, attack: 0.04f, decay: 1.2f)), 0.25f), 0.1f);
            Set(Sfx.DiskEject, Finish(Concat(Reverse(Mix(Tremolo(Tone(0.42f, Osc.Sine, 500f, 900f, 0.1f, noise: 0.9f, lowpass: 0.35f, attack: 0.03f, decay: 1.2f), 40f, 0.5f),
                Tone(0.4f, Osc.Sine, 160f, 260f, 0.08f, attack: 0.04f, decay: 1.2f))),
                Mix(Tone(0.05f, Osc.Square, 1400f, 700f, 0.1f, noise: 0.4f, lowpass: 0.5f, attack: 0.001f, decay: 5f), Tone(0.08f, Osc.Sine, 220f, 120f, 0.2f, attack: 0.001f, decay: 4f))), 0.25f), 0.1f);
            Set(Sfx.DiskClick, Finish(Mix(Tone(0.03f, Osc.Square, 2200f, 1200f, 0.15f, noise: 0.4f, attack: 0.0005f, decay: 6f),
                Tone(0.1f, Osc.Sine, 150f, 80f, 0.35f, attack: 0.001f, decay: 4f)), 0.3f), 0.1f);
            Set(Sfx.DiskRead, Finish(Mix(Tremolo(Tone(0.9f, Osc.Sine, 1900f, 2300f, 0.07f, noise: 0.9f, lowpass: 0.45f, attack: 0.02f, decay: 0.6f), 22f, 0.9f),
                Tremolo(Tone(0.9f, Osc.Sine, 3100f, 2600f, 0.05f, noise: 0.6f, lowpass: 0.5f, attack: 0.02f, decay: 0.6f), 9f, 0.9f),
                Tone(0.9f, Osc.Sine, 120f, 120f, 0.04f, attack: 0.05f, decay: 0.8f)), 0.18f), 0.4f);
            Set(Sfx.DiskReady, Finish(Reverb(Notes(new[] { 784f, 1175f }, 0.1f, Osc.Triangle, 0.2f, 0.45f)), 0.25f), 0.3f);

            Set(Sfx.Summon, Tone(0.4f, Osc.Triangle, 200f, 600f, 0.3f, attack: 0.05f));
            Set(Sfx.Freeze, Tone(0.4f, Osc.Triangle, 2000f, 800f, 0.3f, noise: 0.2f));
            Set(Sfx.Victory, Notes(new[] { 523f, 659f, 784f, 1047f, 784f, 1047f, 1319f }, 0.13f, Osc.Square, 0.25f, 0.4f));
            Set(Sfx.Roar, Tone(0.7f, Osc.Saw, 110f, 55f, 0.45f, noise: 0.35f, lowpass: 0.15f, attack: 0.04f, decay: 1.2f));
            Set(Sfx.Pickup, Notes(new[] { 880f, 1320f }, 0.06f, Osc.Sine, 0.25f, 1f), 0.05f);
            Set(Sfx.PickupBig, Notes(new[] { 660f, 880f, 1100f, 1320f }, 0.07f, Osc.Triangle, 0.3f, 1f));
            Set(Sfx.LevelUp, Notes(new[] { 523f, 659f, 784f, 1047f }, 0.08f, Osc.Square, 0.2f, 0.5f));
            Set(Sfx.WaveStart, Notes(new[] { 392f, 523f }, 0.15f, Osc.Saw, 0.25f, 0.3f));
            Set(Sfx.WaveClear, Notes(new[] { 523f, 659f, 784f }, 0.1f, Osc.Triangle, 0.3f, 1f));
            Set(Sfx.GameOver, Notes(new[] { 392f, 330f, 262f, 196f }, 0.22f, Osc.Square, 0.3f, 0.3f));
            Set(Sfx.Downed, Tone(0.4f, Osc.Square, 400f, 100f, 0.3f, lowpass: 0.3f));
            Set(Sfx.Revive, Tone(0.3f, Osc.Sine, 300f, 800f, 0.3f, attack: 0.02f));

            // Menus: the hover tick and click are set only in BuildMenuHolo (the main menu's glassy tick and chirp). Setting the old ones
            // here let a hover during the build (Who's playing? is up by then) turn them into clips that the new ones couldn't replace.
            // Their recipes still run, unused, so the shared noise generator keeps its place for every sound after them.
            Tone(0.045f, Osc.Sine, 1500f, 2100f, 0.09f, lowpass: 0.5f, attack: 0.002f, decay: 3f);
            Tone(0.07f, Osc.Triangle, 950f, 560f, 0.16f, noise: 0.08f, lowpass: 0.35f, attack: 0.001f, decay: 4f);
        }

        /// The menus' click (the main menu's two-step chirp), at the Effects volume. lobby: the lobby's buttons, which play the main
        /// menu Settings tiles' light tick (BayTick) instead.
        public void PlayUiClick(float now, bool lobby = false)
        {
            if (lobby ? Play(Sfx.BayTick, 0.5f, now, -1) : Play(Sfx.UiClick, MenuSoundVolume, now, -1))
                table[(int)Sfx.UiHover].Last = now;  // no hover tick right on top of the click
        }

        /// The main menu's hover tick and key volume (MenuHolo's MenuSound and RunRowHover); every menu's hover and click play at it.
        public const float MenuSoundVolume = 0.7f;

        /// The menus' hover tick (the main menu's glassy tick), at the Effects volume; half as loud when calm (Reduced effects).
        /// Rapid sweeps across a row play at most every 40 ms.
        public void PlayUiHover(float now, bool calm) => Play(Sfx.UiHover, MenuSoundVolume * (calm ? 0.5f : 1f), now);

        void SetGun(Sfx s, float gap, Gun g)
        {
            var takes = new float[Variants][];
            for (int v = 0; v < Variants; v++)
                takes[v] = Gunshot(g, (int)s * 31 + v);
            Set(s, takes, gap);
        }

        void Set(Sfx s, float[] samples, float gap = 0f)
        {
            Set(s, new[] { samples }, gap);
        }

        /// A sound's recipe has run (on the build thread): keep its takes until they become clips.
        void Set(Sfx s, float[][] takes, float gap)
        {
            var e = table[(int)s];
            e.Gap = gap;
            if (!e.Own)
                e.Samples = takes;
        }

        /// How far these sounds' pitch wanders from play to play (default 0.08, +-4%).
        void Jitter(float amount, params Sfx[] list)
        {
            foreach (var s in list)
                table[(int)s].Jitter = amount;
        }

        /// The sound's clips, made from its takes the first time (null while it's still being built).
        AudioClip[] ClipsOf(Sfx s)
        {
            var e = table[(int)s];
            if (e.Clips == null)
            {
                var takes = e.Samples;
                if (takes == null)
                    return null;
                var list = new AudioClip[takes.Length];
                for (int v = 0; v < takes.Length; v++)
                {
                    list[v] = AudioClip.Create(s + "_" + v, takes[v].Length, 1, Rate, false);
                    list[v].SetData(takes[v], 0);
                }
                e.Clips = list;
                e.Samples = null;
            }
            return e.Clips;
        }

        int pumped = 1;
        const int PumpBudget = 1 << 18;  // samples copied into clips a frame (~1 MB, 6 s of sound; the whole table in ~40 frames)

        /// After the build, turn sounds into clips a few a frame, so no first play has to (UpdateMusic, every frame). Paced by
        /// how much audio is copied, not by count, so a frame of long sounds (Orbital Laser, Siege Bell) is no hitch.
        void PumpClips()
        {
            if (!built || table == null || pumped >= count)
                return;
            for (int budget = PumpBudget; pumped < count && budget > 0; pumped++)
            {
                var takes = table[pumped].Samples;
                if (table[pumped].Clips != null || takes == null)
                    continue;
                foreach (var t in takes)
                    budget -= t.Length;
                ClipsOf((Sfx)pumped);
            }
        }

        public void Play(Sfx s, float volume, float now) => Play(s, volume, now, -1);

        /// A cue at its own volume (ally: someone else's, quieter; Quiet: further away).
        public void Play(SoundCue cue, float now) => Play(cue.Sfx, cue.Volume, now, -1);

        /// take: which take (-1: the next in turn); pitch: an exact pitch (0: 1 plus the sound's own wander). False when it didn't play.
        bool Play(Sfx s, float volume, float now, int take, float pitch = 0f)
        {
            if (Hush)
                return false;
            if (Muffle)
            {
                PlayMuffled(s, volume, now);  // (the lobby preview's draw-time sounds: Stonespear, Nova, Gale Wall, ...)
                return true;
            }
            int i = (int)s;
            if (Muted || table == null || i <= 0 || i >= count)
                return false;
            var e = table[i];
            if (now - e.Last < e.Gap)
                return false;
            volume *= Master * CategoryVolume(s);
            if (volume <= 0.001f)
                return false;
            var takes = ClipsOf(s);
            if (takes == null)
                return false;  // still being built (the first second or so)
            e.Last = now;
            var clip = takes[(take < 0 ? e.Next++ : take) % takes.Length];
            PlayClip(clip, volume, pitch > 0f ? pitch : 1f + ((float)playRng.NextDouble() - 0.5f) * e.Jitter);
            return true;
        }

        // --- Muffled playback (the lobby's loadout preview) ------------------------
        // A copy of each clip run through a low-pass filter, built the first time it's needed.
        /// While set (the lobby preview is being drawn), every Play comes out muffled, and the Gale hum is quieter.
        public bool Muffle, Hush;  // Hush: the preview's MUTE key, nothing plays
        const float MuffleHz = 450f, MuffleVolume = 0.4f, MuffleLowHz = 140f, MuffleLevel = 0.55f;

        /// Like Play, but dull and quieter: the sound as heard through a wall.
        public void PlayMuffled(Sfx s, float volume, float now)
        {
            int i = (int)s;
            if (Muted || table == null || i <= 0 || i >= count)
                return;
            var e = table[i];
            if (now - e.LastMuffled < e.Gap)
                return;
            volume *= Master * CategoryVolume(s) * MuffleVolume;
            if (volume <= 0.001f)
                return;
            var src = ClipsOf(s);
            if (src == null)
                return;
            if (e.Muffled == null && !MakeMuffled(e, src))
                return;  // being filtered on a worker thread (a few ms): only this first play is skipped
            e.LastMuffled = now;
            var takes = e.Muffled;
            PlayClip(takes[e.Next++ % takes.Length], volume, 1f + ((float)playRng.NextDouble() - 0.5f) * 0.08f);
        }

        /// The muffled clips from the filtered takes once the worker is done (true), or queue the filtering (false). The clips' samples
        /// are read here (a copy), the filter runs on the thread pool, so the lobby preview's first plays don't stall the frame.
        bool MakeMuffled(Entry e, AudioClip[] src)
        {
            var done = e.MuffledSamples;
            if (done == null)
            {
                if (!e.MuffleQueued)
                {
                    e.MuffleQueued = true;
                    var copies = new float[src.Length][];
                    for (int v = 0; v < src.Length; v++)
                    {
                        copies[v] = new float[src[v].samples * src[v].channels];
                        if (!src[v].GetData(copies[v], 0))
                            copies[v] = null;  // (a compressed file of the player's: played as it is, just quieter)
                    }
                    System.Threading.ThreadPool.QueueUserWorkItem(_ =>
                    {
                        foreach (var data in copies)
                            if (data != null)
                                MuffleFilter(data);
                        e.MuffledSamples = copies;
                    });
                }
                return false;
            }
            var list = new AudioClip[src.Length];
            for (int v = 0; v < src.Length; v++)
                if (done[v] == null)
                    list[v] = src[v];
                else
                {
                    list[v] = AudioClip.Create(src[v].name + "_muffled", done[v].Length / src[v].channels, src[v].channels, src[v].frequency, false);
                    list[v].SetData(done[v], 0);
                }
            e.Muffled = list;
            e.MuffledSamples = null;
            return true;
        }

        /// Low-pass (a dull top), then high-pass (a thin bottom: deep booms barely change under the low-pass alone), then the level
        /// is set to a fixed share of the original's, so a sound that was mostly low doesn't come out louder than it went in. In place.
        static void MuffleFilter(float[] data)
        {
            double a = 1.0 - Math.Exp(-2.0 * Math.PI * MuffleHz / Rate);  // one-pole coefficient, applied twice
            double hp = Math.Exp(-2.0 * Math.PI * MuffleLowHz / Rate);    // the high-pass's
            double y1 = 0, y2 = 0, h = 0, prev = 0, eIn = 0, eOut = 0;
            for (int n = 0; n < data.Length; n++)
            {
                double x = data[n];
                y1 += a * (x - y1);
                y2 += a * (y1 - y2);
                h = hp * (h + y2 - prev);
                prev = y2;
                data[n] = (float)h;
                eIn += x * x;
                eOut += h * h;
            }
            float gain = eOut > 1e-12 ? Math.Min(1.6f, MuffleLevel * (float)Math.Sqrt(eIn / eOut)) : 1f;
            for (int n = 0; n < data.Length; n++)
                data[n] *= gain;
        }

        // --- Your own sounds -------------------------------------------------------------
        // A file named after the sound replaces it: ShotRifle.wav (or ShotRifle_1.wav, ShotRifle_2.wav... for takes played in
        // turn) in the sounds folder (persistentDataPath/sounds, any PCM WAV), or an AudioClip of that name in
        // Assets/Resources/Sfx. The folder wins over the project. The names are Core's Sfx enum (README "Your own sounds").
        public static string SoundsFolder => Path.Combine(Application.persistentDataPath, "sounds");

        /// "ShotRifle" -> (ShotRifle, 0), "ShotRifle_2" -> (ShotRifle, 2).
        static bool ParseSoundName(string name, out Sfx s, out int take)
        {
            s = Sfx.None;
            take = 0;
            int us = name.LastIndexOf('_');
            if (us > 0 && int.TryParse(name.Substring(us + 1), out int n) && n >= 0)
            {
                take = n;
                name = name.Substring(0, us);
            }
            if (name.StartsWith("Kw"))  // (Gale Wall's sounds were Kw*, from its old name Kinetic Wall)
                name = "Gale" + name.Substring(2);
            return name.Length > 0 && char.IsLetter(name[0]) && Enum.TryParse(name, out s) && s != Sfx.None;
        }

        /// The sounds folder's WAVs, per sound, takes in order (main thread: decoded on the build thread).
        static List<KeyValuePair<Sfx, string[]>> OwnSoundFiles()
        {
            var found = new SortedDictionary<Sfx, SortedDictionary<int, string>>();
            try
            {
                string dir = SoundsFolder;
                if (Directory.Exists(dir))
                    foreach (var f in Directory.GetFiles(dir, "*.wav"))
                        if (ParseSoundName(Path.GetFileNameWithoutExtension(f), out var s, out int take))
                        {
                            if (!found.TryGetValue(s, out var takes))
                                found[s] = takes = new SortedDictionary<int, string>();
                            takes[take] = f;
                        }
            }
            catch (Exception ex) { Diag.Warn("sounds: couldn't scan the sounds folder " + SoundsFolder, ex); }
            var list = new List<KeyValuePair<Sfx, string[]>>();
            foreach (var kv in found)
                list.Add(new KeyValuePair<Sfx, string[]>(kv.Key, new List<string>(kv.Value.Values).ToArray()));
            return list;
        }

        /// The project's own clips (Assets/Resources/Sfx), for sounds the folder doesn't replace.
        void LoadProjectSounds(List<KeyValuePair<Sfx, string[]>> folderFiles)
        {
            var found = new SortedDictionary<Sfx, SortedDictionary<int, AudioClip>>();
            foreach (var clip in Resources.LoadAll<AudioClip>("Sfx"))
                if (clip != null && ParseSoundName(clip.name, out var s, out int take))
                {
                    if (!found.TryGetValue(s, out var takes))
                        found[s] = takes = new SortedDictionary<int, AudioClip>();
                    takes[take] = clip;
                }
            foreach (var kv in found)
                if (!folderFiles.Exists(f => f.Key == kv.Key))
                {
                    var e = table[(int)kv.Key];
                    e.Clips = new List<AudioClip>(kv.Value.Values).ToArray();
                    e.Own = true;
                }
            foreach (var kv in folderFiles)
                table[(int)kv.Key].Own = true;  // (DecodeOwnSounds fills them in, before any recipe runs)
        }

        /// Build thread, first: the folder's WAVs. A sound whose files can't be read keeps its recipe.
        void DecodeOwnSounds(List<KeyValuePair<Sfx, string[]>> folderFiles)
        {
            foreach (var kv in folderFiles)
            {
                var takes = new List<float[]>();
                foreach (var f in kv.Value)
                {
                    float[] data = null;
                    try { data = CustomMusic.DecodeWav(File.ReadAllBytes(f)); }
                    catch (Exception ex) { Diag.Warn("sounds: couldn't read " + f + " (its generated sound plays instead)", ex); }
                    if (data != null && data.Length > 0)
                        takes.Add(data);
                }
                var e = table[(int)kv.Key];
                if (takes.Count > 0)
                    e.Samples = takes.ToArray();
                else
                    e.Own = false;
            }
        }

        // --- Synthesis ---------------------------------------------------------

        /// Second-order filter (RBJ cookbook), used for the gunshot layers.
        class Biquad
        {
            double b0, b1, b2, a1, a2, x1, x2, y1, y2;

            public static Biquad Lowpass(double hz) => Make(hz, false);
            public static Biquad Highpass(double hz) => Make(hz, true);

            static Biquad Make(double hz, bool high)
            {
                double w = 2.0 * Math.PI * Math.Min(hz, Rate * 0.45) / Rate;
                double cos = Math.Cos(w), alpha = Math.Sin(w) / (2.0 * 0.7071);
                double a0 = 1.0 + alpha;
                var f = new Biquad();
                f.b0 = (high ? (1.0 + cos) : (1.0 - cos)) / 2.0 / a0;
                f.b1 = (high ? -(1.0 + cos) : (1.0 - cos)) / a0;
                f.b2 = f.b0;
                f.a1 = -2.0 * cos / a0;
                f.a2 = (1.0 - alpha) / a0;
                return f;
            }

            public float Process(float x)
            {
                double y = b0 * x + b1 * x1 + b2 * x2 - a1 * y1 - a2 * y2;
                x2 = x1;
                x1 = x;
                y2 = y1;
                y1 = y;
                return (float)y;
            }
        }

        float[] Gunshot(Gun g, int seed)
        {
            var noise = new System.Random(seed);
            int n = (int)(g.Duration * Rate);
            var dry = new float[n];
            var crackHp = Biquad.Highpass(g.CrackHighpass);
            var bodyLp = Biquad.Lowpass(g.BodyLowpass * (0.9f + 0.2f * (float)noise.NextDouble()));
            var tailLp1 = Biquad.Lowpass(g.TailLowpass);
            var tailLp2 = Biquad.Lowpass(g.TailLowpass);
            double phase = 0;
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / Rate;
                float white = (float)noise.NextDouble() * 2f - 1f;
                float crack = crackHp.Process(white) * (float)Math.Exp(-t / g.CrackDecay);
                float body = bodyLp.Process(white) * Mathf.Min(1f, t / 0.0005f) * (float)Math.Exp(-t / g.BodyDecay);
                float sweep = Mathf.Min(1f, t / (g.ThumpDecay * 2f));
                phase += g.ThumpFrom * Math.Pow(g.ThumpTo / g.ThumpFrom, sweep) / Rate;
                float thump = (float)Math.Sin(2.0 * Math.PI * phase) * (float)Math.Exp(-t / g.ThumpDecay);
                float tail = tailLp2.Process(tailLp1.Process(white)) * (1f - (float)Math.Exp(-t / 0.01f)) * (float)Math.Exp(-t / g.TailDecay);
                float mix = g.Crack * crack + g.Body * body * 2f + g.Thump * thump + g.Tail * tail * 3f;
                dry[i] = (float)Math.Tanh(mix * 1.5f);  // soft clip for punch
            }
            var wet = Reverb(dry);
            for (int i = 0; i < n; i++)
                dry[i] += wet[i] * g.Reverb;
            return Finish(dry, g.Peak);
        }

        /// A bowstring: plucked-string synthesis (Karplus-Strong) plus the whoosh of the arrow.
        float[] Bow(int seed)
        {
            var noise = new System.Random(100 + seed);
            int n = (int)(0.35f * Rate);
            var data = new float[n];
            int period = (int)(Rate / (95f + seed * 4f));
            var str = new float[period];
            for (int i = 0; i < period; i++)
                str[i] = (float)noise.NextDouble() * 2f - 1f;
            var whooshHp = Biquad.Highpass(900);
            var whooshLp = Biquad.Lowpass(3500);
            double phase = 0;
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / Rate;
                int k = i % period;
                float s = str[k];
                str[k] = 0.996f * 0.5f * (s + str[(k + 1) % period]);
                float whoosh = whooshLp.Process(whooshHp.Process((float)noise.NextDouble() * 2f - 1f)) * (float)Math.Exp(-t / 0.05f);
                phase += (150.0 - 60.0 * Math.Min(1.0, t / 0.04)) / Rate;
                float thunk = (float)Math.Sin(2.0 * Math.PI * phase) * (float)Math.Exp(-t / 0.02f);
                data[i] = s * (float)Math.Exp(-t / 0.12f) * 0.8f + whoosh * 1.5f + thunk * 0.6f;
            }
            return Finish(data, 0.45f);
        }

        /// Small room reverb: four damped comb filters into two allpasses.
        static float[] Reverb(float[] input)
        {
            int n = input.Length;
            var outp = new float[n];
            float[] combMs = { 29.7f, 37.1f, 41.1f, 43.7f };
            foreach (float ms in combMs)
            {
                int d = (int)(ms * Rate / 1000f);
                var buf = new float[d];
                float store = 0f;
                for (int i = 0; i < n; i++)
                {
                    float y = buf[i % d];
                    store = y * 0.7f + store * 0.3f;  // damping: high frequencies die faster
                    buf[i % d] = input[i] + store * 0.72f;
                    outp[i] += y * 0.25f;
                }
            }
            foreach (float ms in new[] { 5f, 1.7f })
            {
                int d = (int)(ms * Rate / 1000f);
                var buf = new float[d];
                for (int i = 0; i < n; i++)
                {
                    float b = buf[i % d];
                    float x = outp[i];
                    buf[i % d] = x + b * 0.5f;
                    outp[i] = b - x * 0.5f;
                }
            }
            return outp;
        }

        /// Fade the end to avoid clicks and normalize to the requested peak.
        static float[] Finish(float[] data, float peak)
        {
            int n = data.Length, fade = Math.Min(n, Rate / 100);
            for (int i = 0; i < fade; i++)
                data[n - 1 - i] *= (float)i / fade;
            float max = 0f;
            foreach (float v in data)
                max = Math.Max(max, Math.Abs(v));
            if (max > 0f)
                for (int i = 0; i < n; i++)
                    data[i] *= peak / max;
            return data;
        }

        /// A single sweep from f0 to f1 Hz with an attack/decay envelope.
        /// noise mixes in white noise (0..1); lowpass smooths the result (1 = off).
        float[] Tone(float dur, Osc osc, float f0, float f1, float vol,
                     float noise = 0f, float lowpass = 1f, float attack = 0.003f, float decay = 2f)
        {
            int n = (int)(dur * Rate);
            var data = new float[n];
            double phase = 0;
            float y = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / Rate, u = (float)i / n;
                float f = f0 * Mathf.Pow(f1 / f0, u);
                phase += f / Rate;
                float p = (float)(phase - Math.Floor(phase));
                float x;
                switch (osc)
                {
                    case Osc.Square: x = p < 0.5f ? 1f : -1f; break;
                    case Osc.Triangle: x = 4f * Mathf.Abs(p - 0.5f) - 1f; break;
                    case Osc.Saw: x = 2f * p - 1f; break;
                    default: x = Mathf.Sin(2f * Mathf.PI * p); break;
                }
                if (noise > 0f)
                    x = x * (1f - noise) + ((float)rng.NextDouble() * 2f - 1f) * noise;
                y += lowpass * (x - y);
                float env = Mathf.Min(1f, t / attack) * Mathf.Pow(1f - u, decay);
                data[i] = y * env * vol;
            }
            return data;
        }

        /// Two or more layers played together (the longest sets the length).
        static float[] Mix(params float[][] layers)
        {
            int n = 0;
            foreach (var l in layers)
                n = Math.Max(n, l.Length);
            var outp = new float[n];
            foreach (var l in layers)
                for (int i = 0; i < l.Length; i++)
                    outp[i] += l[i];
            return outp;
        }

        /// Sounds one after another.
        static float[] Concat(params float[][] parts)
        {
            int n = 0;
            foreach (var p in parts)
                n += p.Length;
            var outp = new float[n];
            int at = 0;
            foreach (var p in parts)
            {
                Array.Copy(p, 0, outp, at, p.Length);
                at += p.Length;
            }
            return outp;
        }

        /// Played backwards: a decaying sweep becomes a swell (an in-rush).
        static float[] Reverse(float[] data)
        {
            var outp = (float[])data.Clone();
            Array.Reverse(outp);
            return outp;
        }

        /// A wobble in loudness (hz times a second; depth 0..1): buzzing, humming, rumbling.
        static float[] Tremolo(float[] data, float hz, float depth)
        {
            for (int i = 0; i < data.Length; i++)
                data[i] *= 1f - depth * (0.5f + 0.5f * Mathf.Sin(2f * Mathf.PI * hz * i / Rate));
            return data;
        }

        /// A struck bell: a few inharmonic partials, each dying away at its own pace.
        static float[] Bell(float dur, float f, float vol) =>
            Partials(dur, f, vol, new[] { 1f, 2.76f, 5.4f, 8.93f }, new[] { 1f, 0.5f, 0.25f, 0.12f }, new[] { 1f, 0.6f, 0.35f, 0.2f }, 0.004f);

        /// Struck partials (Bell, Chime): each `ratio` x f at its `amp`, dying away over its share `life` of `dur`,
        /// with an `attack`-second fade-in against clicks.
        static float[] Partials(float dur, float f, float vol, float[] ratio, float[] amp, float[] life, float attack)
        {
            int n = (int)(dur * Rate);
            var data = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / Rate, u = (float)i / n, x = 0f;
                for (int k = 0; k < ratio.Length; k++)
                    x += amp[k] * Mathf.Sin(2f * Mathf.PI * f * ratio[k] * t) * Mathf.Pow(Mathf.Max(0f, 1f - u / life[k]), 2f);
                data[i] = x * vol * Mathf.Min(1f, t / attack);
            }
            return data;
        }

        /// A burst of sharp clicks (stone cracking), fading over dur.
        float[] Crackle(float dur, int clicks)
        {
            int n = (int)(dur * Rate);
            var data = new float[n];
            for (int c = 0; c < clicks; c++)
            {
                int at = (int)(n * Mathf.Pow((float)rng.NextDouble(), 1.6f));
                float amp = 0.5f + 0.5f * (float)rng.NextDouble();
                for (int i = 0; i < Rate / 200 && at + i < n; i++)
                    data[at + i] += ((float)rng.NextDouble() * 2f - 1f) * amp * (1f - (float)i / (Rate / 200));
            }
            return data;
        }

        float[] Notes(float[] freqs, float noteDur, Osc osc, float vol, float lowpass)
        {
            int per = (int)(noteDur * Rate);
            var data = new float[per * freqs.Length];
            for (int k = 0; k < freqs.Length; k++)
            {
                var note = Tone(noteDur, osc, freqs[k], freqs[k], vol, lowpass: lowpass, decay: 1f);
                Array.Copy(note, 0, data, k * per, Math.Min(note.Length, per));
            }
            return data;
        }
    }
}
