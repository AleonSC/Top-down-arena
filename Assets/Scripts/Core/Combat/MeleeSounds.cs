using System;
using System.Collections.Generic;

namespace Arena
{
    /// Sounds for the melee rushers (Swarmer, Brute, Lunger and their faction kin), from Docs/Mockups/melee-enemy-sounds.html.
    /// They're made on every machine from the enemies' replicated state (type, position, Phase), so nothing is sent.
    ///   - Distance: a cue gets `SoundCue.Quiet` from `QuietAt`: full volume inside `EarNear`, easing down to `EarFloor` of it at `EarFar`.
    ///     Enemy shots use it too.
    ///   - Deaths: each type has its own. Several of the same type dying together (within `DeathWindow`) make one sound, the nearest one's.
    ///   - Footsteps: every walker has a step sound; a crowd of one kind makes one step a frame, at the nearest one's volume.
    ///   - Room fog: an enemy hidden in an unseen room makes no sound (`FogHidesEnemy`), and its yell waits until it's seen.
    ///   - Min gaps in SoundBank still cap how often one cue can play.
    public partial class Game
    {
        public const float EarNear = 260f, EarFar = 1100f;  // inside the first: full volume; beyond the second: the floor
        public const float EarFloor = 0.12f;                // the share of its volume a far cue keeps
        public const float DeathWindow = 0.15f;             // same-type deaths this close together share one sound
        const float BiteEvery = 0.45f;

        class MeleeVoice
        {
            public EnemyType Type;
            public V2 Pos, Last;
            public byte Phase;
            public float BiteT, StepT;
            public bool Seen, Alerted, Hidden;  // Hidden: in room fog last frame (its death is silent too)
        }

        readonly Dictionary<int, MeleeVoice> meleeVoices = new Dictionary<int, MeleeVoice>();
        readonly Dictionary<EnemyType, float> lastMeleeDeath = new Dictionary<EnemyType, float>();
        readonly Dictionary<EnemyType, float> deathQuiet = new Dictionary<EnemyType, float>();
        readonly List<int> goneVoices = new List<int>();
        readonly Dictionary<Sfx, float> stepQuiet = new Dictionary<Sfx, float>();  // this frame's footsteps: the nearest one per sound
        float meleeClock;

        readonly Dictionary<int, V2> bottlesFlying = new Dictionary<int, V2>();  // Rioters' bottles in the air, where last seen
        readonly List<int> bottlesGone = new List<int>();

        /// A Rioter's bottle that was in the air and is gone has broken: the shatter where it was last seen (once a frame, the nearest).
        void UpdateBottleSounds()
        {
            foreach (var b in Bullets.Values)
                if (b.Kind == Defs.BottleShot)
                    bottlesFlying[b.Id] = b.Pos;
            bottlesGone.Clear();
            float best = 2f;
            foreach (var kv in bottlesFlying)
                if (!Bullets.ContainsKey(kv.Key))
                {
                    bottlesGone.Add(kv.Key);
                    best = Math.Min(best, QuietAt(kv.Value));
                }
            foreach (int id in bottlesGone)
                bottlesFlying.Remove(id);
            if (best <= 1f)
                MeleeCue(Sfx.RiotShatter, best);
        }

        bool AnyBottle()
        {
            foreach (var b in Bullets.Values)
                if (b.Kind == Defs.BottleShot)
                    return true;
            return false;
        }

        void ResetMeleeSounds()
        {
            bottlesFlying.Clear();
            meleeVoices.Clear();
            lastMeleeDeath.Clear();
            meleeClock = 0f;
        }

        /// Where you are listening from: your own player, or the nearest one if you're not in the game. False if nobody is.
        bool ListenerPos(out V2 ear)
        {
            Player me;
            if (Players.TryGetValue(MyId, out me))
            {
                ear = me.Pos;
                return true;
            }
            ear = default(V2);
            bool any = false;
            foreach (var p in Players.Values)
            {
                ear = p.Pos;
                any = true;
                break;
            }
            return any;
        }

        /// How much quieter a sound at `pos` is for being far from you: 0 near, up to 1 - EarFloor far away.
        public float QuietAt(V2 pos)
        {
            V2 ear;
            if (!ListenerPos(out ear))
                return 0f;
            float d = ear.DistanceTo(pos);
            if (d <= EarNear)
                return 0f;
            float t = Math.Min(1f, (d - EarNear) / (EarFar - EarNear));
            t = t * t * (3f - 2f * t);  // smoothstep: no sudden steps as an enemy walks by
            return (1f - EarFloor) * t;
        }

        static bool IsMeleeVoice(EnemyType t)
        {
            return t == EnemyType.Swarmer || t == EnemyType.Wisp || t == EnemyType.Rioter || IsBrute(t) || IsLunger(t);
        }

        /// A walker's step: how often it steps, and what that sounds like (null if it doesn't walk).
        static Sfx StepSound(EnemyType t, out float every)
        {
            switch (SharesWith(t))
            {
                case EnemyType.Swarmer: case EnemyType.Wisp: every = 0.28f; return Sfx.SwarmerPatter;
                case EnemyType.Brute: case EnemyType.Thug: case EnemyType.Gravedigger: every = 0.3f; return Sfx.BruteStep;
                case EnemyType.Lunger: case EnemyType.Shiv: case EnemyType.ScytheWraith: every = 0.3f; return Sfx.LungerPad;
                case EnemyType.Rioter: every = 0.26f; return Sfx.RiotStep;
                default: every = 0f; return Sfx.None;
            }
        }

        void MeleeCue(Sfx s, float quiet)
        {
            if (quiet < 0.97f)
                Sounds.Add(new SoundCue { Sfx = s, Quiet = quiet });
        }

        bool TouchingPlayer(Enemy e)
        {
            foreach (var p in Players.Values)
                if (!p.Downed && p.Pos.CloserThan(e.Pos, e.Radius + p.Def.HitR + 2f))
                    return true;
            return false;
        }

        static Sfx DeathSound(EnemyType t)
        {
            switch (SharesWith(t))
            {
                case EnemyType.Swarmer: case EnemyType.Wisp: return Sfx.SwarmerDie;
                case EnemyType.Brute: case EnemyType.Thug: case EnemyType.Gravedigger: return Sfx.BruteDie;
                case EnemyType.Lunger: case EnemyType.Shiv: case EnemyType.ScytheWraith: return Sfx.LungerDie;
                case EnemyType.Rioter: return Sfx.RiotDie;
                default: return Sfx.None;
            }
        }

        void UpdateMeleeSounds(float dt)
        {
            if (Enemies.Count == 0 && meleeVoices.Count == 0 && bottlesFlying.Count == 0 && !AnyBottle())
                return;
            meleeClock += dt;
            stepQuiet.Clear();
            foreach (var m in meleeVoices.Values)
                m.Seen = false;

            foreach (var e in Enemies.Values)
            {
                if (!IsMeleeVoice(e.Type))
                    continue;
                MeleeVoice m;
                bool fresh = !meleeVoices.TryGetValue(e.Id, out m);
                if (fresh)
                {
                    m = new MeleeVoice { Type = e.Type, Phase = e.Phase, Last = e.Pos, StepT = 0.1f };
                    meleeVoices[e.Id] = m;
                }
                m.Seen = true;
                m.Pos = e.Pos;
                m.BiteT -= dt;
                m.StepT -= dt;
                m.Hidden = FogHidesEnemy(e);
                float q = m.Hidden ? 1f : QuietAt(e.Pos);  // (in an unseen room: silent, RoomFog.cs; owner Dec 3)
                float qv = e.Type == EnemyType.Thug ? q + (1f - q) * 0.5f : q;  // a Thug is half as loud as a Brute
                bool moved = e.Pos.FartherThan(m.Last, 0.3f);
                m.Last = e.Pos;
                bool touching = !fresh && TouchingPlayer(e);
                bool bite = touching && m.BiteT <= 0f;
                if (bite)
                    m.BiteT = BiteEvery;
                bool changed = !fresh && e.Phase != m.Phase;

                switch (SharesWith(e.Type))
                {
                    case EnemyType.Swarmer: case EnemyType.Wisp:
                        if (bite)
                            MeleeCue(Sfx.SwarmerChomp, q);
                        break;
                    case EnemyType.Brute: case EnemyType.Thug: case EnemyType.Gravedigger:
                        if (!fresh && !m.Alerted && !e.Dormant && q <= 0.2f)
                        {
                            m.Alerted = true;  // one bark when it first comes within earshot
                            MeleeCue(Sfx.BruteGrunt, qv);
                        }
                        if (bite)
                            MeleeCue(Sfx.BruteBash, qv);
                        break;
                    case EnemyType.Rioter:  // Phase 1 is a bottle Rioter cocking its arm (RiotBrains.cs)
                        if (!fresh && !m.Alerted && !e.Dormant && q <= 0.2f)
                        {
                            m.Alerted = true;  // one yell when it first comes within earshot (the sound's gap keeps a crowd from drowning you)
                            MeleeCue(Sfx.RiotYell, q);
                        }
                        if (bite)
                            MeleeCue(Sfx.RiotAttack, q);
                        if (changed && e.Phase == 1)
                            MeleeCue(Sfx.RiotHup, q);
                        break;
                    case EnemyType.Lunger: case EnemyType.Shiv: case EnemyType.ScytheWraith:  // Phase 1 is the pink line, 2 the leap, 3 the recovery
                        if (changed && e.Phase == 1)
                            MeleeCue(Sfx.LungerTell, q);
                        else if (changed && e.Phase == 2)
                            MeleeCue(Sfx.LungerLeap, q);
                        else if (changed && e.Phase == 3)
                            MeleeCue(Sfx.LungerLand, q);
                        break;
                }
                // Footsteps while it moves, one sound per kind per frame: the nearest one's.
                float every;
                Sfx step = StepSound(e.Type, out every);
                if (step != Sfx.None && moved && m.StepT <= 0f)
                {
                    m.StepT = every;
                    float best;
                    if (!stepQuiet.TryGetValue(step, out best) || qv < best)
                        stepQuiet[step] = qv;
                }
                m.Phase = e.Phase;
            }
            foreach (var kv in stepQuiet)
                MeleeCue(kv.Key, kv.Value);
            UpdateBottleSounds();

            // Anything that was here and now isn't has died. One sound per type per DeathWindow, at the nearest one's volume.
            goneVoices.Clear();
            deathQuiet.Clear();
            foreach (var kv in meleeVoices)
            {
                if (kv.Value.Seen)
                    continue;
                goneVoices.Add(kv.Key);
                if (kv.Value.Hidden)
                    continue;
                float q = QuietAt(kv.Value.Pos), best;
                if (kv.Value.Type == EnemyType.Thug)
                    q += (1f - q) * 0.5f;
                if (!deathQuiet.TryGetValue(kv.Value.Type, out best) || q < best)
                    deathQuiet[kv.Value.Type] = q;
            }
            foreach (int id in goneVoices)
                meleeVoices.Remove(id);
            foreach (var kv in deathQuiet)
            {
                float last;
                if (lastMeleeDeath.TryGetValue(kv.Key, out last) && meleeClock - last < DeathWindow)
                    continue;
                lastMeleeDeath[kv.Key] = meleeClock;
                MeleeCue(DeathSound(kv.Key), kv.Value);
            }
        }
    }
}
