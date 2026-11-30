using System;
using System.Collections.Generic;

namespace Arena
{
    /// Fair spawns (Docs/Spawns.md, "Spawn audit"): one rule for how close to a player anything may come in, how fast a
    /// timed wave may catch up after the alive cap, how the alive cap grows with the party, how big a squad is, a squad's
    /// warning, and the surges' attack fronts.
    public static class SpawnRules
    {
        public const float SafeDist = 300f;          // nothing regular comes in this close to a player (downed ones too)
        public const int SafeTries = 8;               // spots tried before the farthest one is taken
        public const float CatchUpGap = 0.25f;        // direct timed spawns: at most one unit every this many seconds (4 a second)
        public const float CatchUpGapMax = 1f;        // (a squad waits its size x the gap, up to this)
        public const float AlivePerPlayer = 0.15f;    // the alive cap grows this share per player past the first

        // Squad size: extra copies of the squad's commonest member.
        public const int GrowEvery = 6;               // +1 every this many waves (wave 7, 13, 19, ...)
        public const int GrowPerPlayer = 1;           // +1 per player past the first
        public const float GrowMax = 1.6f;            // at most this times the squad's own size
        public const int MinSize = 4;                 // a squad of 2-3 grows to at least this
        public const int MaxSize = 10;

        // The squad warning (FxKind.SquadWarn): a longer spawn-in under a marker where they form up.
        public const float SquadSpawnIn = 1.5f;       // was 0.9 s (a portal's burst opens in 1 s)
        public const float RingSpawnIn = 0.9f;        // the forms that close round a player keep theirs (their timing is set)

        // Attack fronts: each surge (TimedWaves.Surges) comes from one side, two from TwoFrontsFrom.
        public const int TwoFrontsFrom = 10;
        public const float FrontPull = 1f;            // how hard a front pulls a portal's or squad's spot toward its side

        /// How many members a squad of base size `size` has on this wave with this many players.
        public static int SizeFor(int size, int wave, int players)
        {
            int want = size + Math.Max(0, wave - 1) / GrowEvery + GrowPerPlayer * Math.Max(0, players - 1);
            int cap = Math.Max(MinSize, (int)Math.Round(size * GrowMax));
            want = Math.Min(Math.Min(want, cap), MaxSize);
            return Math.Max(want, Math.Min(MinSize, MaxSize));
        }

        /// Can this squad grow? Not the forms whose slots are laid out by count, nor the pairs that bring a partner.
        public static bool CanGrow(SquadDef s)
        {
            if (s.Form != SquadForm.Line && s.Form != SquadForm.Pincer && s.Form != SquadForm.Around && s.Form != SquadForm.RiotLine)
                return false;
            foreach (var t in s.Members)
            {
                var d = Defs.Get(t);
                if (d.IsBoss || d.Mini || t == EnemyType.BoundWraith || t == EnemyType.Pylon)
                    return false;
            }
            return true;
        }

        /// The squad's spawn-in: longer (the warning) unless its form closes round a player on its own clock.
        public static float SpawnInOf(SquadForm f) => f == SquadForm.Line || f == SquadForm.Pincer || f == SquadForm.Around || f == SquadForm.RiotLine ? SquadSpawnIn : RingSpawnIn;
    }

    public partial class Game
    {
        readonly Dictionary<SquadDef, SquadDef> grownSquads = new Dictionary<SquadDef, SquadDef>();
        int grownFor = -1;  // (wave * 8 + players) the cache was made for

        /// The squad at this wave's and party's size: the same object for the same squad all wave (the "none more than twice" checks compare them).
        SquadDef Sized(SquadDef s)
        {
            int players = Math.Max(1, Players.Count), key = Wave * 8 + players;
            if (key != grownFor)
            {
                grownSquads.Clear();
                grownFor = key;
            }
            SquadDef g;
            if (grownSquads.TryGetValue(s, out g))
                return g;
            g = s;
            int want = SpawnRules.SizeFor(s.Members.Length, Wave, players);
            if (want > s.Members.Length && SpawnRules.CanGrow(s))
            {
                // The commonest member (the first on a tie) is copied, each copy next to its kin so a line stays grouped.
                var core = s.Members[0];
                int best = 0;
                foreach (var t in s.Members)
                {
                    int c = Array.FindAll(s.Members, m => m == t).Length;
                    if (c > best) { best = c; core = t; }
                }
                var list = new List<EnemyType>(s.Members);
                int at = list.LastIndexOf(core) + 1;
                for (int k = s.Members.Length; k < want; k++)
                    list.Insert(at, core);
                g = new SquadDef { Name = s.Name, From = s.From, Members = list.ToArray(), Form = s.Form, Base = s };
            }
            grownSquads[s] = g;
            return g;
        }

        /// How far the nearest player is (downed ones too: an enemy on top of a body is unfair on whoever revives it).
        float NearestPlayerDist(V2 pos)
        {
            float near = float.MaxValue;
            foreach (var p in Players.Values)
                near = Math.Min(near, p.Pos.DistanceTo(pos));
            return near;
        }

        /// A regular spawn spot at least SafeDist from every player: a few tries, else the farthest.
        V2 SafeSpot(Func<V2> pick, float extra = 0f)
        {
            V2 best = V2.Zero;
            float bestD = -1f;
            for (int k = 0; k < SpawnRules.SafeTries; k++)
            {
                V2 s = pick();
                float d = NearestPlayerDist(s);
                if (d >= SpawnRules.SafeDist + extra)
                    return s;
                if (d > bestD) { bestD = d; best = s; }
            }
            return best;
        }

        // --- Attack fronts -----------------------------------------------------------------------------------------

        readonly List<V2> fronts = new List<V2>();  // host: the current surge's sides (directions from the party's middle)
        int frontSurge = -1;                         // the surge they were rolled for (-1: none)
        int frontTurn;                               // which front the next burst comes from

        /// TickTimedSpawn: a new surge rolls its fronts; between surges there are none.
        void TickFronts(float x)
        {
            int s = TimedWaves.SurgeAt(x);
            if (s < 0)
            {
                fronts.Clear();
                frontSurge = -1;
                return;
            }
            if (s == frontSurge)
                return;
            frontSurge = s;
            fronts.Clear();
            float a = Rand(0f, MathX.Tau);
            fronts.Add(V2.FromAngle(a));
            if (Wave >= SpawnRules.TwoFrontsFrom)
                fronts.Add(V2.FromAngle(a + Rand(MathX.Pi * 0.5f, MathX.Pi)));  // a second side, a quarter to half a turn round
        }

        /// The side the next burst or squad comes from (null: no surge on).
        V2? NextFront()
        {
            if (fronts.Count == 0)
                return null;
            return fronts[frontTurn++ % fronts.Count];
        }

        /// How well a spot lies on a front's side of the party (-1..1).
        float FrontScore(V2 spot, V2 front)
        {
            V2 d = spot - PartyMiddle(ArenaMid);
            return d.Length < 1f ? 0f : d.Normalized().Dot(front);
        }

        /// BeginTimedWave: a fresh wave has no fronts yet.
        void ResetFronts()
        {
            fronts.Clear();
            frontSurge = -1;
            frontTurn = 0;
            catchUpT = 0f;
        }

        float catchUpT;  // direct timed spawns: seconds until the next may come (TickTimedSpawn)

        // --- Squads: where they form up, and their warning -------------------------------------------------------

        readonly List<V2> warnAt = new List<V2>();  // host: the members' spots of the squad being spawned (SpawnSquadAt)

        /// A squad's base spot along an edge (or in front of a layout's enemy gate): clear of players by SafeDist plus
        /// the line's half width, and in a surge the one most on its front.
        V2 SquadBase(V2 lo, V2 hi, int members)
        {
            V2? front = NextFront();
            float need = SpawnRules.SafeDist + members * 30f;
            V2 best = V2.Zero;
            float bestScore = float.MinValue;
            for (int k = 0; k < SpawnRules.SafeTries; k++)
            {
                V2 b;
                if (LayoutOn)
                    b = LayoutSquadBase();  // in front of an enemy gate (LayoutRules.cs)
                else
                {
                    int side = rng.Next(4);
                    b = side == 0 ? new V2(Rand(lo.X + 150f, hi.X - 150f), lo.Y) : side == 1 ? new V2(Rand(lo.X + 150f, hi.X - 150f), hi.Y)
                        : side == 2 ? new V2(lo.X, Rand(lo.Y + 120f, hi.Y - 120f)) : new V2(hi.X, Rand(lo.Y + 120f, hi.Y - 120f));
                }
                float d = NearestPlayerDist(b);
                bool safe = d >= need;
                float score = (safe ? 0f : -4f + d / 1000f) + (front.HasValue ? SpawnRules.FrontPull * FrontScore(b, front.Value) : 0f);
                if (score > bestScore) { bestScore = score; best = b; }
                if (safe && (!front.HasValue || score > 0.85f))
                    break;
            }
            return best;
        }

        /// The squad's warning: a marker over where it forms up for its spawn-in (FxKind.SquadWarn: Pos its middle, Pos2 a
        /// point the way it faces, Radius its spread; SquadWarnLook.cs).
        void SquadWarning(V2 mid, V2 fwd, float dur)
        {
            float spread = 0f;
            foreach (var p in warnAt)
                spread = Math.Max(spread, p.DistanceTo(mid));
            BroadcastFx(FxKind.SquadWarn, mid, mid + fwd * 100f, SquadWarnColor, Math.Max(60f, spread + 30f), dur, Sfx.Summon);
        }

        public static readonly Rgba SquadWarnColor = new Rgba(1f, 0.42f, 0.2f);
    }
}
