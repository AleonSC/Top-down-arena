using System.Collections.Generic;
using UnityEngine;

namespace Arena
{
    /// How each boss comes and how it goes: an entrance while the host holds it (Game.EntranceTime: Core/BossEntrances.cs) that ends in its name on the
    /// CRT scan band, and a fall that plays on after the killing blow. In the 3D view the figure plays its "Spawn" and "Death" clips
    /// (Tools/Blender/<boss>_moves.py, "shows"); from above its drawing fades, drops, swells or shrinks (ShowBody); what happens round it is the same in
    /// both (BossShowIn.cs, BossShowOut.cs, on the pieces of BossShowFx.cs). A fall is this screen's own: it starts when the boss is gone, a client's as
    /// the host's, and until it's over the cards, the paths, the wave's report and the victory wait (BossFallHolds), and the host's beam back (BossBeam.cs).
    /// Preview: BOSSSHOW=<boss>,in|out[,<s>] (Tools/Preview/ShotBossShow.cs).
    public partial class ArenaApp
    {
        /// A sound, and a shake, at a moment of a show.
        struct ShowCue
        {
            public float At, Vol, Shake;
            public Sfx Sound;
            public ShowCue(float at, Sfx sound, float vol, float shake = 0f) { At = at; Sound = sound; Vol = vol; Shake = shake; }
        }

        sealed class ShowDef
        {
            public string Title, Sub, Sys;   // the scan band's ({0}: the wave)
            public Rgba Ink;
            public ShowCue[] In, Out;
            public float Fall, Climax;       // seconds: how long its fall is, and when it goes up in it
        }

        sealed class BossShow
        {
            public Enemy E;
            public ShowDef D;
            public bool Falls, Big, Band;    // Big: the last of its fight
            public float From, Was = -1f;    // the game's clock (AnimT) at its start; how far in it was last frame
            public V2 At;
            public float R;
            public int Seed;
        }

        static Dictionary<EnemyType, ShowDef> showDefs;
        static Dictionary<EnemyType, ShowDef> ShowDefs => showDefs ?? (showDefs = new Dictionary<EnemyType, ShowDef>  // (made when first asked for: it uses other files' colours)
        {
            { EnemyType.Warden, new ShowDef { Title = "THE WARDEN", Sub = "LOCKDOWN IN EFFECT  ·  ALL INMATES TO CELLS", Sys = "SYS> CELL BLOCK {0}\nSYS> DOORS SEALED", Ink = new Rgba(1f, 0.42f, 0.55f), Fall = 3f, Climax = 2.3f,
                In = new[] { new ShowCue(0f, Sfx.BossSiren, 0.55f), new ShowCue(WiClose1, Sfx.BossCage, 0.7f, 0.25f), new ShowCue(WiShut, Sfx.BossChime, 0.45f), new ShowCue(WiBreak, Sfx.BossCrack, 0.8f, 0.45f) },
                Out = new[] { new ShowCue(0.86f, Sfx.BossSlam, 0.4f, 0.15f), new ShowCue(1.45f, Sfx.BossCage, 0.8f, 0.4f), new ShowCue(1.8f, Sfx.BossSiren, 0.4f), new ShowCue(2.3f, Sfx.BossCrack, 0.9f) } } },
            { EnemyType.HiveQueen, new ShowDef { Title = "HIVE QUEEN", Sub = "THE HIVE ANSWERS HER  ·  SO WILL YOU", Sys = "SYS> COMB {0}\nSYS> SWARM INBOUND", Ink = new Rgba(1f, 0.8f, 0.3f), Fall = 3f, Climax = 2.1f,
                In = new[] { new ShowCue(0f, Sfx.BossBuzz, 0.6f), new ShowCue(0.8f, Sfx.BossBuzz, 0.8f), new ShowCue(1.55f, Sfx.BossSlam, 0.7f, 0.4f), new ShowCue(2.25f, Sfx.BossBuzz, 1f, 0.35f) },
                Out = new[] { new ShowCue(0f, Sfx.BossBuzz, 0.8f), new ShowCue(0.75f, Sfx.BossSlam, 0.6f, 0.4f), new ShowCue(1.3f, Sfx.BossSplat, 0.6f, 0.15f), new ShowCue(2.1f, Sfx.BossSplat, 1f) } } },
            { EnemyType.ReaperOfDusk, ReaperShow(DuskCol) }, { EnemyType.ReaperOfDawn, ReaperShow(DawnCol) }, { EnemyType.DualReaper, ReaperShow(DualGold) },
            { EnemyType.Singularity, new ShowDef { Title = "THE SINGULARITY", Sub = "NOTHING LEAVES  ·  NOT EVEN LIGHT", Sys = "SYS> MASS ERROR {0}\nSYS> CLOCKS SLIPPING", Ink = new Rgba(0.72f, 0.55f, 1f), Fall = 3.2f, Climax = 2f,
                In = new[] { new ShowCue(0f, Sfx.BossRumble, 0.5f), new ShowCue(0.5f, Sfx.BossCharge, 0.7f), new ShowCue(1.7f, Sfx.BossWarp, 0.9f, 0.5f), new ShowCue(2.4f, Sfx.BossPulse, 0.6f, 0.15f) },
                Out = new[] { new ShowCue(0.1f, Sfx.BossCharge, 0.8f, 0.2f), new ShowCue(1.1f, Sfx.BossRumble, 0.8f, 0.3f), new ShowCue(2f, Sfx.BossWarp, 1f) } } },
            { EnemyType.Colossus, new ShowDef { Title = "THE COLOSSUS", Sub = "THE QUARRY WAKES  ·  THE GROUND REMEMBERS", Sys = "SYS> SEISMIC {0}\nSYS> FLOOR FAILING", Ink = new Rgba(1f, 0.66f, 0.32f), Fall = 3.2f, Climax = 2.2f,
                In = new[] { new ShowCue(0f, Sfx.BossRumble, 0.7f, 0.2f), new ShowCue(0.6f, Sfx.ColossusRise, 0.9f, 0.4f), new ShowCue(1.5f, Sfx.BossRumble, 0.6f, 0.2f), new ShowCue(2.62f, Sfx.ColossusSlam, 1f, 0.7f) },
                Out = new[] { new ShowCue(0.1f, Sfx.BossCrack, 0.7f, 0.2f), new ShowCue(0.8f, Sfx.ColossusStomp, 0.8f, 0.4f), new ShowCue(1.4f, Sfx.BossRumble, 0.8f, 0.3f), new ShowCue(2.2f, Sfx.ColossusCrumble, 1f) } } },
            { EnemyType.Duelist, new ShowDef { Title = "THE DUELIST", Sub = "THE COURT IS SEATED  ·  EN GARDE", Sys = "SYS> ACT {0}\nSYS> HOUSE LIGHTS DOWN", Ink = new Rgba(1f, 0.38f, 0.5f), Fall = 3.1f, Climax = 2.35f,
                In = new[] { new ShowCue(0.1f, Sfx.BossChime, 0.6f), new ShowCue(0.75f, Sfx.BossWhoosh, 0.7f), new ShowCue(1.1f, Sfx.BossSlam, 0.4f, 0.2f), new ShowCue(2.5f, Sfx.BossScythe, 0.7f, 0.1f) },
                Out = new[] { new ShowCue(0f, Sfx.BossScythe, 0.7f), new ShowCue(0.9f, Sfx.BossSlam, 0.35f, 0.15f), new ShowCue(1.5f, Sfx.BossChime, 0.6f), new ShowCue(2.35f, Sfx.BossWhoosh, 0.9f) } } },
            { EnemyType.Lich, new ShowDef { Title = "THE LICH", Sub = "DEATH WAS ONLY THE FIRST RITE", Sys = "SYS> GRAVE {0}\nSYS> SEAL BROKEN", Ink = new Rgba(0.5f, 1f, 0.72f), Fall = 3.2f, Climax = 2.2f,
                In = new[] { new ShowCue(0f, Sfx.BossRumble, 0.5f, 0.1f), new ShowCue(0.45f, Sfx.BoneCrumble, 0.7f), new ShowCue(0.95f, Sfx.BossGong, 0.6f, 0.2f), new ShowCue(2.3f, Sfx.BossGong, 0.9f, 0.5f) },
                Out = new[] { new ShowCue(0f, Sfx.BoneCrumble, 0.7f), new ShowCue(0.9f, Sfx.BossGong, 0.6f, 0.2f), new ShowCue(1.5f, Sfx.BoneCrumble, 0.8f), new ShowCue(2.2f, Sfx.BossGong, 1f) } } },
            { EnemyType.StormHerald, new ShowDef { Title = "STORM HERALD", Sub = "THE SKY HAS SENT WORD", Sys = "SYS> FRONT {0}\nSYS> GROUND YOURSELF", Ink = new Rgba(0.55f, 0.85f, 1f), Fall = 2.9f, Climax = 2.15f,
                In = new[] { new ShowCue(0f, Sfx.BossRumble, 0.6f), new ShowCue(0.7f, Sfx.BossThunder, 1f, 0.7f), new ShowCue(2.2f, Sfx.BossThunder, 0.8f, 0.4f) },
                Out = new[] { new ShowCue(0.3f, Sfx.BossThunder, 0.6f, 0.25f), new ShowCue(0.95f, Sfx.BossThunder, 0.7f, 0.3f), new ShowCue(1.5f, Sfx.BossCharge, 0.8f, 0.2f), new ShowCue(2.15f, Sfx.BossThunder, 1f) } } },
            { EnemyType.Devourer, new ShowDef { Title = "THE DEVOURER", Sub = "IT HAS NOT EATEN IN YEARS", Sys = "SYS> DEPTH {0}\nSYS> SOMETHING BELOW", Ink = new Rgba(1f, 0.45f, 0.42f), Fall = 3.1f, Climax = 2.3f,
                In = new[] { new ShowCue(0f, Sfx.BossRumble, 0.8f, 0.2f), new ShowCue(0.55f, Sfx.BossRumble, 0.9f, 0.35f), new ShowCue(1.05f, Sfx.BossSlam, 1f, 0.7f), new ShowCue(1.95f, Sfx.BossChomp, 0.9f, 0.4f) },
                Out = new[] { new ShowCue(0.1f, Sfx.BossChomp, 0.7f, 0.2f), new ShowCue(1f, Sfx.BossSplat, 0.6f, 0.2f), new ShowCue(1.7f, Sfx.BossRumble, 0.9f, 0.3f), new ShowCue(2.3f, Sfx.BossSplat, 1f) } } },
            { EnemyType.Eclipse, new ShowDef { Title = "THE ECLIPSE", Sub = "LOOK AWAY  ·  THE SUN IS CLOSING", Sys = "SYS> TOTALITY {0}\nSYS> DAYLIGHT LOST", Ink = new Rgba(1f, 0.82f, 0.45f), Fall = 3.3f, Climax = 2.4f,
                In = new[] { new ShowCue(0f, Sfx.BossCharge, 0.6f), new ShowCue(1.2f, Sfx.BossRumble, 0.6f, 0.15f), new ShowCue(2.2f, Sfx.BossGong, 0.9f, 0.5f), new ShowCue(2.35f, Sfx.BossLaser, 0.4f) },
                Out = new[] { new ShowCue(0.1f, Sfx.BossCrack, 0.8f, 0.3f), new ShowCue(1f, Sfx.BossCharge, 0.8f, 0.2f), new ShowCue(1.7f, Sfx.BossCrack, 0.8f, 0.3f), new ShowCue(2.4f, Sfx.BossGong, 1f) } } },
        });

        static ShowDef ReaperShow(Rgba ink) => new ShowDef
        {
            Title = "TWIN REAPERS", Sub = "DUSK TAKES THE BODY  ·  DAWN TAKES THE SOUL", Sys = "SYS> HOUR {0}\nSYS> TWO SOULS BOUND", Ink = ink, Fall = 3f, Climax = 2.15f,
            In = new[] { new ShowCue(0f, Sfx.BossGong, 0.6f), new ShowCue(1.15f, Sfx.BossScythe, 0.6f), new ShowCue(1.6f, Sfx.BossScythe, 0.7f), new ShowCue(2.2f, Sfx.BossSlam, 0.6f, 0.25f) },
            Out = new[] { new ShowCue(0f, Sfx.BossScythe, 0.7f), new ShowCue(0.9f, Sfx.BossSlam, 0.4f, 0.15f), new ShowCue(1.3f, Sfx.BossGong, 0.7f), new ShowCue(2.15f, Sfx.BossWarp, 0.9f) }
        };

        const float ShowBandAt = 0.1f, ShowTypeAt = 0.35f, ShowTypeLen = 0.6f, ShowSubAt = 1f, ShowBandLen = 1.9f, ShowAfter = 2.1f;  // the scan band, in seconds after the entrance
        const float ShowHudAt = 0.3f;

        readonly List<BossShow> bossShows = new List<BossShow>();
        readonly List<Enemy> bossesUp = new List<Enemy>();
        Game showGame;

        float ShowT(BossShow b) => game.AnimT - b.From;
        static bool Crossed(float a, float b, float at) => a < at && b >= at;

        /// Is a boss's fall still playing (the big one: the cards, the paths, the report and the victory wait for it)?
        bool BossFallHolds => ShowOn(true, 0f) != null;
        /// Has a boss fallen and not gone up yet (the arena stands until then: ArenaCrash.cs)?
        bool BossFallStands
        {
            get
            {
                var b = ShowOn(true, 0f);
                return b != null && ShowT(b) < b.D.Climax;
            }
        }
        bool BossShowHoldsHud
        {
            get
            {
                var b = ShowOn(false, 0f);
                return b != null && b.Band && fxOn && ShowT(b) >= ShowHudAt && ShowT(b) < Game.EntranceTime(b.E.Type) + ShowBandLen;
            }
        }

        BossShow ShowOn(bool falls, float after)
        {
            if (showGame == game)
                foreach (var b in bossShows)
                    if (b.Falls == falls && (falls ? b.Big : b.Band) && ShowT(b) >= after)
                        return b;
            return null;
        }

        /// The entrance this boss is making, or the fall it's taking (null: neither).
        BossShow BossShowOf(Enemy e)
        {
            if (bossShows.Count > 0 && showGame == game)
                foreach (var b in bossShows)
                    if (b.E == e)
                        return b;
            return null;
        }

        /// Has this enemy (gone from the game) a fall playing?
        bool BossFalling(int id)
        {
            foreach (var b in bossShows)
                if (b.Falls && b.E.Id == id)
                    return true;
            return false;
        }

        /// Its clip for that, and which way it faces: coming in, the camera (*Moves.cs).
        string BossShowClip(Enemy e, ref float at, ref float face)
        {
            var b = BossShowOf(e);
            if (b == null || !b.Falls && !game.IsSpawning(e))
                return null;
            at = ShowT(b);
            if (!b.Falls)
                face = UnrotateView(new V2(0f, 1f)).Angle;
            return b.Falls ? "Death" : "Spawn";
        }

        /// Update, after the game's: bosses that came or went since the last frame, and each show's sounds, shakes and last blast.
        void TickBossShows()
        {
            if (showGame != game || !game.Running || game.State == MatchState.Idle)
            {
                showGame = game;
                bossShows.Clear(); bossesUp.Clear();
                if (!game.Running)
                    return;
            }
            float now = game.AnimT;
            foreach (var e in game.Enemies.Values)
                if (e.Def.IsBoss && !bossesUp.Contains(e) && ShowDefs.ContainsKey(e.Type))
                {
                    bossesUp.Add(e);
                    if (game.IsSpawning(e))
                        StartEntrance(e, now);
                }
            for (int i = bossesUp.Count - 1; i >= 0; i--)
            {
                var e = bossesUp[i];
                if (game.Enemies.TryGetValue(e.Id, out var had) && had == e)
                    continue;
                bossesUp.RemoveAt(i);
                StartFall(e, now);
            }
            for (int i = bossShows.Count - 1; i >= 0; i--)
            {
                var b = bossShows[i];
                float whole = Game.EntranceTime(b.E.Type);
                if (!b.Falls && session.IsHost && b.E.SpawnT > 0f)
                    b.From = now - Mathf.Max(0f, whole - b.E.SpawnT);  // (the host's own clock for it)
                float s = now - b.From;
                if (!b.Falls && b.E.Hp > 0f)
                    b.At = b.E.Disp;
                PlayShow(b, b.Was, s, whole);
                b.Was = s;
                if (s >= (b.Falls ? b.D.Fall : whole + ShowAfter))
                    bossShows.RemoveAt(i);
            }
        }

        void StartEntrance(Enemy e, float now)
        {
            bool twin = Game.IsTwin(e.Type), back = false;
            foreach (var o in bossesUp)
                back |= twin && o != e && Game.IsTwin(o.Type) && !game.IsSpawning(o);  // (a fallen Reaper back at the other's side: the end of its entrance)
            var b = new BossShow { E = e, D = ShowDefs[e.Type], At = e.Disp, R = e.Radius, Seed = e.Id, From = now - (back ? Game.EntranceTime(e.Type) - Game.TwinReviveSpawn : 0f) };
            b.Band = !back && e.Type != EnemyType.ReaperOfDawn && game.State == MatchState.Fighting && introWave != game.Wave;
            if (b.Band)
                introWave = game.Wave;
            if (back)
                b.Was = now - b.From;
            bossShows.Add(b);
        }

        void StartFall(Enemy e, float now)
        {
            bossShows.RemoveAll(o => o.E == e && !o.Falls);
            bool twinLeft = false, dualLeft = false, left = false;
            foreach (var o in game.Enemies.Values)
            {
                twinLeft |= Game.IsTwin(o.Type); dualLeft |= o.Type == EnemyType.DualReaper; left |= o.Def.IsBoss;
            }
            if (!fxOn || game.State == MatchState.GameOver || session.IsHost && e.Hp > 0f)
                return;  // (cleared away, not beaten)
            if (Game.IsTwin(e.Type) && dualLeft || e.Type == EnemyType.DualReaper && twinLeft)
                return;  // (the Reapers fusing, or coming apart)
            var b = new BossShow { E = e, D = ShowDefs[e.Type], At = e.Disp, R = e.Type == EnemyType.Singularity ? e.Def.Radius : e.Radius, Seed = e.Id, From = now, Falls = true, Big = !left };
            bossShows.Add(b);
            e.Winding = e.Frozen = e.Venomed = e.Dazed = e.Open = false;
            // The killing blow: a white ring, and time drags (JuiceMoments.cs); the rest is for the end of it.
            Ring(b.At, b.R * 3f, 0.25f, Rgba.White, PFlash);
            Sparks(b.At, b.D.Ink, b.Big ? 40 : 16, 420f, 0.7f, 2.8f);
            if (!b.Big)
                return;
            Shake(0.5f);
            Hold(0.12f);
            StartBossSlow();
            StartFinisher(b.At, true, b.R);  // (Views/ThreeD/FinisherCam.cs)
            ripples.Add(new Ripple { Pos = b.At, Power = 1f });
        }

        void PlayShow(BossShow b, float was, float s, float whole)
        {
            float now = Time.unscaledTime;
            bool loud = b.Falls ? b.Big : b.Band || Game.IsTwin(b.E.Type);
            foreach (var c in b.Falls ? b.D.Out : b.D.In)
                if (Crossed(was, s, c.At))
                {
                    sounds?.Play(c.Sound, c.Vol * (loud ? 1f : 0.5f), now);
                    if (fxOn && loud && c.Shake > 0f)
                        Shake(c.Shake);
                }
            if (b.Falls && Crossed(was, s, b.D.Climax))
                FallClimax(b);
            if (b.Falls || !b.Band || !fxOn)
                return;
            was -= whole; s -= whole;
            if (Crossed(was, s, ShowBandAt)) sounds?.Play(Sfx.CrtSweep, 0.5f, now);
            for (int i = 0, n = Mathf.Min(2, ShowTyped(b, s) - ShowTyped(b, was)); i < n; i++)
                sounds?.Play(Sfx.CrtType, 0.5f, now);
        }

        /// It goes up: the burst every boss's death ends in, over its own (BossShowOut.cs).
        void FallClimax(BossShow b)
        {
            Ring(b.At, b.R * (b.Big ? 4.5f : 3f), 0.3f, Rgba.White, PFlash);
            Sparks(b.At, b.D.Ink, b.Big ? 90 : 30, b.Big ? 560f : 380f, 1.1f, 3.2f);
            Scorch(b.At, b.R * 3.4f);
            ripples.Add(new Ripple { Pos = b.At, Power = b.Big ? 2.2f : 0.8f });
            if (!b.Big)
                return;
            FinisherClimax();
            sounds?.Play(Sfx.BigExplode, 0.7f, Time.unscaledTime);
            Shake(0.9f);
            for (int k = 1; k <= 3; k++)
                bursts.Add(new Burst { At = juiceClock + k * 0.13f, Pos = b.At + new V2(Rnd(-40f, 40f), Rnd(-40f, 40f)), R = 120f + k * 45f, Col = b.D.Ink });
        }

        // --- Its body -------------------------------------------------------------------------------------------------------------

        /// How a boss's body stands in a show: how much of it there is, how high off the floor, how big (from above), and what colour it has gone.
        struct ShowPose
        {
            public float A, Z, K, Tint;
            public Rgba Ink;
        }

        /// From above, its drawing in this pose: `alpha` for what's drawn until ShowDone. (The 3D view: PvSculptModel, which asks for the pose itself.)
        ShowPose ShowPoseOf(BossShow b)
        {
            var p = new ShowPose { A = 1f, K = 1f, Ink = Rgba.White };
            if (b == null)
                return p;
            if (b.Falls)
                PoseOut(b, ShowT(b), ref p);
            else if (game.IsSpawning(b.E))
                PoseIn(b, ShowT(b), ref p);
            p.A = Mathf.Clamp01(p.A); p.Tint = Mathf.Clamp01(p.Tint);
            return p;
        }

        /// The same from above: what's under the floor is small and dim down there, not lower on the screen.
        static ShowPose ShowFlat(ShowPose p)
        {
            if (p.Z < 0f)
            {
                float deep = Mathf.Clamp01(p.Z / -110f);
                p.K *= 1f - 0.5f * deep; p.A *= 1f - deep; p.Z = 0f;
            }
            return p;
        }

        /// After the enemies: the fallen ones, still falling.
        void DrawBossFalls(float t)
        {
            if (showGame != game)
                return;
            foreach (var b in bossShows)
            {
                if (!b.Falls)
                    continue;
                var e = b.E;
                e.Disp = e.Pos = b.At;
                var p = ShowPoseOf(b);
                if (p.A > 0.02f)
                {
                    PvStandEnemy(e);
                    Rgba col = e.Def.Color.Mix(p.Ink, p.Tint);
                    if (!PvSculptModel(e, b.At, b.R, col, t))
                    {
                        p = ShowFlat(p);
                        glAlpha = p.A;
                        float s = ShowT(b), jolt = 6f * Mathf.Clamp01(1f - s / 0.4f) + 2.5f * Smooth(s, b.D.Climax - 0.9f, b.D.Climax);  // (struck; then coming apart)
                        DrawFallenBody(e, b.At + new V2(Mathf.Sin(s * 71f) * jolt, Mathf.Sin(s * 57f) * jolt * 0.7f - p.Z), b.R * p.K, col, t);
                        glAlpha = 1f;
                    }
                    PvEnemyDone();
                }
            }
        }

        void DrawFallenBody(Enemy e, V2 pos, float r, Rgba col, float t)
        {
            switch (e.Type)
            {
                case EnemyType.Warden: DrawWardenBody(e, pos, r, col, false, t); break;
                case EnemyType.HiveQueen: DrawQueenBody(e, pos, r, col, t); break;
                case EnemyType.ReaperOfDusk: case EnemyType.ReaperOfDawn: DrawTwinBody(e, pos, r, col, t); break;
                case EnemyType.DualReaper: DrawDualBody(e, pos, r, col, t); break;
                case EnemyType.Singularity: DrawSingularityCore(e, pos, r, col, t); break;
                case EnemyType.Colossus: DrawColossusBody(e, pos, r, t); break;
                case EnemyType.Duelist: DrawDuelistBody(e, pos, r, t); break;
                case EnemyType.Lich: DrawLichBody(e, pos, r, col, t); break;
                case EnemyType.StormHerald: DrawHeraldBody(e, pos, r, col, t); break;
                case EnemyType.Devourer: DrawDevourerBody(e, pos, r, col, t); break;
                case EnemyType.Eclipse: DrawEclipseBody(e, pos, r, col, t); break;
            }
        }

        // --- Its name -------------------------------------------------------------------------------------------------------------

        static int ShowTyped(BossShow b, float s) => Mathf.FloorToInt(Mathf.Clamp01((s - ShowTypeAt) / ShowTypeLen) * b.D.Title.Length);

        /// The CRT scan band, low on the screen, typing its name (HUD layer, over the world).
        void DrawBossShowBand()
        {
            var b = ShowOn(false, 0f);
            if (b == null)
                return;
            float s = ShowT(b) - Game.EntranceTime(b.E.Type);
            if (s < ShowBandAt || s >= ShowBandLen)
                return;
            float open = Mathf.Clamp01((s - ShowBandAt) / 0.3f) * (1f - Mathf.Clamp01((s - (ShowBandLen - 0.3f)) / 0.3f));
            int n = ShowTyped(b, s);
            string title = b.D.Title.Substring(0, n) + (n < b.D.Title.Length && Mathf.FloorToInt(s * 8f) % 2 == 0 ? "_" : "");
            DrawScanBand(title, s >= ShowSubAt ? b.D.Sub : "", string.Format(b.D.Sys, game.ShownWave), "WAVE " + game.ShownWave, -1f, b.D.Ink.ToColor(), open, false, H / 2f + 90f);
        }
    }
}
