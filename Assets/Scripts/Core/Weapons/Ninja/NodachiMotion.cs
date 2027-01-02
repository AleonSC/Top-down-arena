using System;

namespace Arena
{
    /// The Nodachi's moves as motion (Docs/Nodachi.md, Docs/NodachiRework.md): each step is a list of strikes timed from the press, and a
    /// pose of the one long blade at any moment. The host lands the hits from the strikes (Nodachi.cs) and every screen draws the blade
    /// from the pose (Game/NodachiLook.cs), so what you see is what lands.
    ///   Arashi (Storm, stance 0): Hikizuri, Kesagiri, Tatsumaki, Kabuto-wari (finisher): long sweeps; every wind-up is armoured.
    ///   Mamori (Guard, stance 1): Kasumi-zuki, Suriage, Tsuka-ate, Issen (finisher): quick moves; while one plays, small shots in a
    ///   cone in front are blocked (Suriage bats them back).
    ///   The stance change's own move (Change, the step after a chain's last): Ebb into Mamori, Surge into Arashi.
    /// Every step eases from wherever the blade was into its wind-up and back into the stance's ready pose after. The blade's poses
    /// are as seen from above; how the body tips, lifts and spins it is the move's NjFire line (Game/Views/Models/NinjaMoves.cs).
    public static class NodachiMotion
    {
        public enum Kind : byte { Arc, Jab, Pommel, Hop, Walk }

        /// One strike. Angles are degrees off the aim (positive turns clockwise on screen, toward the right hand).
        public struct Seg
        {
            public Kind K;
            public float T0, T1;       // when it starts and ends, seconds after the press
            public float A0, A1;       // an Arc's sweep; a Jab's lane is A0
            public float Reach, Half;  // how far (an Arc's radius, a Jab's length, a Hop's or Walk's way: less than 0 is back), a Jab's half width
            public float Mult;         // damage against the weapon's Damage
            public float Stun, Knock;  // seconds stunned (not bosses), px shoved
            public float Air;          // seconds it throws them up (Launch.cs)
        }

        public class Step
        {
            public string Name;
            public float Dur, Next;    // seconds it plays; when the next press counts
            public bool Finisher;
            public bool Bats;          // small shots go back where they came from
            public float Tail = 0.25f; // seconds its effect is seen past its end
            public Seg[] Segs;
            internal Key[] Keys;
            public float Windup => Segs[0].K == Kind.Hop || Segs[0].K == Kind.Walk ? Segs[1].T0 : Segs[0].T0;
            /// When its last strike is over (the Guard's cone drops, the recovery starts).
            public float StrikesEnd { get { float e = 0f; foreach (var s in Segs) e = Math.Max(e, s.K == Kind.Walk || s.K == Kind.Hop ? 0f : s.T1); return e; } }
        }

        /// The blade's pose: its angle off the aim (radians), the grip pushed out along it (px), the grip moved along the aim (px),
        /// how foreshortened it is (1 flat on the floor, less raised overhead), and how far its sweep reaches (the trail; 0 none).
        public struct Pose { public float Th, Ext, Fwd, Len, R; }

        internal struct Key { public float T; public Pose P; public byte E; }  // E: 0 smooth, 1 ease out, 2 ease in

        public const float Grip = 13f, Handle = 22f, Blade = 104f;  // px: the grip's distance from the body, the handle behind it, the blade past it
        public static float Tip => Grip + Blade;
        public const float Pull = 28f;  // degrees a sweep winds back past where it starts

        public static readonly Pose StormReady = new Pose { Th = D(150f), Len = 1f };      // wakigamae: low, trailing behind on the right
        public static readonly Pose GuardReady = new Pose { Th = D(14f), Ext = -4f, Fwd = 4f, Len = 1f };  // seigan: the point at their eyes
        public static Pose Ready(int stance) => stance == 0 ? StormReady : GuardReady;

        static float D(float deg) => deg * MathX.Pi / 180f;

        static Seg Arc(float t0, float t1, float a0, float a1, float reach, float mult, float air = 0f, float knock = 0f) =>
            new Seg { K = Kind.Arc, T0 = t0, T1 = t1, A0 = a0, A1 = a1, Reach = reach, Mult = mult, Air = air, Knock = knock };
        static Seg Jab(float t0, float t1, float ang, float len, float half, float mult, float stun = 0f, float knock = 0f) =>
            new Seg { K = Kind.Jab, T0 = t0, T1 = t1, A0 = ang, Reach = len, Half = half, Mult = mult, Stun = stun, Knock = knock };
        static Seg Walk(float t0, float t1, float way) => new Seg { K = Kind.Walk, T0 = t0, T1 = t1, Reach = way };
        static Seg Hop(float t1, float way) => new Seg { K = Kind.Hop, T1 = t1, Reach = way };

        public static readonly Step[] Storm =
        {
            // the point dragged round on the floor, then ripped up across: they fly
            new Step { Name = "Hikizuri", Dur = 0.76f, Next = 0.50f, Segs = new[] { Arc(0.24f, 0.40f, 110f, -72f, 165f, 1.2f, air: 0.5f) }, Keys = Poses(".16 158 4 -4 1 0,.24 128 4 0 1 2,.40 -72 20 4 1 1,.50 -84 16 2 1 0") },
            // from over the left shoulder down to the right hip, a long step under it
            new Step { Name = "Kesagiri", Dur = 0.74f, Next = 0.48f, Segs = new[] { Arc(0.22f, 0.36f, -84f, 92f, 170f, 1.3f) }, Keys = Poses(".15 -112 -4 -2 1 0,.22 -96 0 0 1 2,.36 92 22 6 1 1,.46 104 16 4 1 0") },
            // the blade held out and the whole body thrown round it, twice, walking in
            new Step { Name = "Tatsumaki", Dur = 0.98f, Next = 0.82f, Segs = new[] { Walk(0.10f, 0.74f, 110f), Arc(0.22f, 0.46f, 80f, -280f, 180f, 0.8f), Arc(0.46f, 0.72f, 80f, -280f, 180f, 0.8f) },
                Keys = Poses(".16 96 6 0 1 0,.24 84 16 2 1 0,.74 84 20 2 1 0,.84 110 10 0 1 0") },
            // up off the floor with it back over the head, and all of it down the middle: the floor opens
            new Step { Name = "Kabuto-wari", Dur = 1.30f, Next = 1.06f, Finisher = true, Tail = 0.6f, Segs = new[] { Walk(0.12f, 0.60f, 90f), Jab(0.57f, 0.64f, 0f, 270f, 32f, 3.2f, stun: 0.8f, knock: 20f) },
                Keys = Poses(".18 40 0 -4 1 0,.34 4 -6 -2 1 0,.50 0 -4 2 1 0,.60 0 22 12 1 2,.92 0 20 10 1 0") },
        };

        public static readonly Step[] Guard =
        {
            new Step { Name = "Kasumi-zuki", Dur = 0.38f, Next = 0.24f, Segs = new[] { Jab(0.08f, 0.20f, 0f, 175f, 13f, 0.6f) } },
            // a short turn of the wrists, low left to high right
            new Step { Name = "Suriage", Dur = 0.54f, Next = 0.38f, Bats = true, Segs = new[] { Arc(0.13f, 0.27f, -74f, 66f, 145f, 0.7f) }, Keys = Poses(".09 -78 -4 -2 1 0,.13 -74 0 0 1 2,.27 66 14 6 1 1,.36 58 8 4 1 0") },
            new Step { Name = "Tsuka-ate", Dur = 0.46f, Next = 0.32f, Segs = new[]
            {
                new Seg { K = Kind.Pommel, T0 = 0.08f, T1 = 0.20f, Reach = 70f, Half = 28f, Mult = 0.75f, Stun = 0.5f, Knock = 50f },
            } },
            // drawn back to the hip and held: one cut, too quick to see; they come apart a moment later
            new Step { Name = "Issen", Dur = 1.14f, Next = 0.94f, Finisher = true, Segs = new[] { Walk(0.40f, 0.49f, 30f), Jab(0.645f, 0.655f, 0f, 330f, 34f, 2.8f) },
                Keys = Poses(".16 172 -8 -8 1 0,.42 176 -12 -10 1 0,.49 -28 26 16 1 1,.78 -34 24 14 1 0") },
        };

        /// What changing stance does, by the stance it goes to: Surge into Arashi, Ebb into Mamori.
        public static readonly Step[] Change =
        {
            // through them, low, and up across on the far side
            new Step { Name = "Surge", Dur = 0.72f, Next = 0.50f, Segs = new[] { Hop(0.24f, 150f), Arc(0.18f, 0.34f, 110f, -78f, 165f, 1.1f, air: 0.4f) }, Keys = Poses(".09 150 -4 -4 1 0,.18 134 4 2 1 2,.34 -78 20 4 1 1,.44 -88 14 2 1 0") },
            // a wide cut on the way back out, down behind the point
            new Step { Name = "Ebb", Dur = 0.62f, Next = 0.42f, Tail = 0.4f, Segs = new[] { Hop(0.24f, -110f), Arc(0.06f, 0.22f, 100f, -70f, 160f, 1f, knock: 30f) }, Keys = Poses(".06 112 0 0 1 0,.22 -70 18 0 1 1,.30 -64 10 0 1 0,.42 10 -2 4 1 0") },
        };

        public const int Steps = 4;  // a combo's length, in both stances; the code after its last is the change into that stance
        public static int Code(int stance, int idx) => stance * 8 + idx;
        public static int StanceOf(int code) => code >= 8 ? 1 : 0;

        /// The step is the move of a stance change.
        public static bool IsChange(int code) => (code & 7) == Steps;

        /// The step a code (stance * 8 + index) plays, or null.
        public static Step StepOf(int code)
        {
            int i = code & 7, stance = StanceOf(code);
            if (code < 0 || code > 15 || i > Steps)
                return null;
            return i == Steps ? Change[stance] : (stance == 1 ? Guard : Storm)[i];
        }

        /// When a jab or pommel strike is at full stretch: its hit lands then.
        public static float HitAt(Seg s) => s.T0 + (s.T1 - s.T0) * 0.45f;

        /// When an Arc's edge passes `deg` (between A0 and A1): the sweep eases out from its wind-back, so the edge is fast early.
        public static float ArcTimeAt(Seg s, float deg)
        {
            float sg = Math.Sign(s.A1 - s.A0), from = s.A0 - sg * Pull;
            float u = (deg - from) / (s.A1 - from);
            u = u < 0f ? 0f : u > 1f ? 1f : u;
            float x = 1f - (float)Math.Pow(1f - u, 1f / 3f);  // the inverse of the ease out
            return s.T0 + x * (s.T1 - s.T0);
        }

        /// Whether the Guard's cone is up `c` seconds into a step (from the press until its last jab is back).
        public static bool Guarding(Step s, float c) => c >= 0f && c <= s.StrikesEnd + 0.05f;

        /// Whether the Storm's armour is up `c` seconds into a step (its wind-up, until the first edge moves).
        public static bool Armoured(Step s, float c) => c >= 0f && c < s.Windup;

        static NodachiMotion()
        {
            foreach (var all in new[] { Storm, Guard, Change })
                foreach (var s in all)
                {
                    if (s.Keys == null)
                        s.Keys = Build(s);
                    for (int i = 0; i < s.Keys.Length; i++)  // (a sweep's trail reaches as far as it does)
                        foreach (var g in s.Segs)
                            if (g.K == Kind.Arc && s.Keys[i].T > g.T0 && s.Keys[i].T <= g.T1 + 0.03f)
                                s.Keys[i].P.R = g.Reach;
                }
        }

        static Key K(float t, float th, float ext, float fwd, float len, float r, byte e) => new Key { T = t, P = new Pose { Th = th, Ext = ext, Fwd = fwd, Len = len, R = r }, E = e };

        /// A step's key poses, written out: "time angle out ahead length ease" after each other (the angle in degrees off the aim; ease: 0
        /// smooth, 1 out, 2 in).
        static Key[] Poses(string s)
        {
            var all = s.Split(',');
            var k = new Key[all.Length];
            for (int i = 0; i < k.Length; i++)
            {
                var v = Array.ConvertAll(all[i].Trim().Split(' '), x => float.Parse(x, System.Globalization.CultureInfo.InvariantCulture));
                k[i] = K(v[0], D(v[1]), v[2], v[3], v[4], 0f, (byte)v[5]);
            }
            return k;
        }

        /// The key poses of a step that only thrusts: each strike's wind-up and its stretch, the last one held a moment.
        static Key[] Build(Step s)
        {
            var k = new System.Collections.Generic.List<Key>();
            foreach (var g in s.Segs)
            {
                switch (g.K)
                {
                    case Kind.Jab:
                    {
                        float mid = HitAt(g);
                        k.Add(K(g.T0, D(g.A0), -24f, 0f, 1f, 0f, 0));
                        k.Add(K(mid, D(g.A0), 30f, 6f, 1f, 0f, 1));
                        k.Add(K(g.T1, D(g.A0), 10f, 2f, 1f, 0f, 0));
                        break;
                    }
                    case Kind.Pommel:  // the blade turned back, the butt of the handle driven out in front
                    {
                        float mid = HitAt(g);
                        k.Add(K(g.T0, D(180f), -Grip, -6f, 1f, 0f, 0));
                        k.Add(K(mid, D(180f), -Grip, 28f, 1f, 0f, 1));
                        k.Add(K(g.T1, D(180f), -Grip, 14f, 1f, 0f, 0));
                        break;
                    }
                }
            }
            var last = k[k.Count - 1];
            float hold = Math.Min(s.Dur, last.T + 0.08f);
            last.T = hold;
            last.P.R = 0f;
            last.E = 0;
            k.Add(last);
            return k.ToArray();
        }

        static float Ease(byte e, float t)
        {
            t = t < 0f ? 0f : (t > 1f ? 1f : t);
            if (e == 1) { float m = 1f - t; return 1f - m * m * m; }
            if (e == 2) return t * t * t;
            return t * t * (3f - 2f * t);
        }

        /// Between two poses (`turn`: the angle the shortest way round; otherwise as given, so a spin keeps spinning).
        public static Pose Mix(Pose a, Pose b, float k, bool turn = true) => new Pose
        {
            Th = a.Th + (turn ? MathX.WrapPi(b.Th - a.Th) : b.Th - a.Th) * k,
            Ext = a.Ext + (b.Ext - a.Ext) * k,
            Fwd = a.Fwd + (b.Fwd - a.Fwd) * k,
            Len = a.Len + (b.Len - a.Len) * k,
            R = a.R + (b.R - a.R) * k,
        };

        /// The pose `c` seconds into a step that started with the blade at `from`: eased from there into the first wind-up, through
        /// the strikes, held, then eased into the stance's ready pose by the step's end (and the ready pose after it).
        public static Pose At(Step s, int stance, float c, Pose from)
        {
            var ready = Ready(stance);
            var k = s.Keys;
            if (c <= 0f)
                return from;
            if (c < k[0].T)
                return Mix(from, k[0].P, Ease(0, c / k[0].T));
            var end = k[k.Length - 1];
            if (c >= end.T)
                return c >= s.Dur ? ready : Mix(end.P, ready, Ease(0, (c - end.T) / Math.Max(0.001f, s.Dur - end.T)));
            int i = 0;
            while (i < k.Length - 2 && c > k[i + 1].T)
                i++;
            Key a = k[i], b = k[i + 1];
            float u = Ease(b.E, (c - a.T) / Math.Max(0.0001f, b.T - a.T));
            var p = Mix(a.P, b.P, u, false);
            if (b.P.R > 0f)
                p.R = b.P.R;  // a sweep's trail reaches its full radius all the way through
            return p;
        }
    }
}
