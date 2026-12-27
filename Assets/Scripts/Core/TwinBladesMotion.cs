using System;

namespace Arena
{
    /// The Twin Blades' Crescent Waltz as motion (Docs/TwinBlades3D.md): the five chain steps and Twin Fang, timed from the click.
    /// The host times each step's hits from these numbers (TwinBlades.cs). The key poses for both hands are the view from above's and the
    /// Rubber Chicken's (Game/TwinBladesLook.cs); the 3D view has its own, timed the same (Game/Views/Models/TwinMoves.cs).
    ///   1 Cross Draw     both out of a cross at the hips        4 Rising Spiral  twice round, the blades climbing
    ///   2 Rise and Fall  the left hand up, the right down       5 Moonfall       over them, both points into the floor
    ///   3 Low Reaper     once round at the ankles               Twin Fang (alt)  both sabres thrown, spinning after the cursor
    /// A hand's pose is its angle off the aim and distance from the body's centre (positive angles turn clockwise on screen, so the
    /// right hand sits at +), and its blade's angle off the aim. Tw twists the shoulders; Sp turns the whole body.
    public static class TwinBladesMotion
    {
        public struct Pose { public float Ra, Rr, Rb, La, Lr, Lb, Tw, Sp; }

        internal struct Key { public float T; public Pose P; public byte E; }  // E: 0 ease in-out, 1 ease out, 2 linear, 3 ease in

        public class Step
        {
            public string Name;
            public float Dur;    // seconds the move plays
            public float Next;   // the share of Dur after which the next press counts (1: the chain ends here)
            public float Fwd;    // px the swordsman steps forward with it (their own game moves them)
            public float FwdAt, FwdFor;  // s: when it begins to, and for how long
            public float[] Hits;  // s: when each of its hits lands
            public float HotR0, HotR1, HotL0, HotL1;  // the shares of Dur when each blade is cutting (its trail is drawn)
            internal Key[] Keys;
            internal Pose Entry, Exit;  // where it starts (the step before's end), and its end turned back into one turn
            internal bool HasHome; internal Pose Home;  // another weapon's guard to settle back to (the Lightbringer's; LightbringerMotion.cs)
        }

        public const float BladeLen = 48f, Recover = 0.25f;
        public const float FangRelease = 0.25f, FangTotal = 0.95f;  // the throw's pose: released at FangRelease; FangOpen in, the hands wait empty; the catch plays from FangCatch

        public const float FangOpen = 0.57f, FangCatch = 0.78f;

        public static readonly Pose Ready = P(0.75f, 18f, 0.35f, -0.75f, 18f, -0.35f);

        internal static Pose P(float ra, float rr, float rb, float la, float lr, float lb, float tw = 0f, float sp = 0f)
            => new Pose { Ra = ra, Rr = rr, Rb = rb, La = la, Lr = lr, Lb = lb, Tw = tw, Sp = sp };
        internal static Key K(float t, Pose p, byte e = 0) => new Key { T = t, P = p, E = e };

        public static readonly Step[] Steps =
        {
            new Step { Name = "Cross Draw", Dur = 0.3f, Next = 0.2f / 0.3f, Fwd = 14f, FwdAt = 0.04f, FwdFor = 0.09f, Hits = new[] { 0.095f, 0.12f }, HotR0 = 0.2f, HotR1 = 0.46f, HotL0 = 0.2f, HotL1 = 0.46f, Keys = new[] {
                K(0.2f, P(-0.6f, 14f, -1.9f, 0.6f, 14f, 1.9f)), K(0.44f, P(1.3f, 23f, 2f, -1.3f, 23f, -2f), 1), K(1f, P(1.15f, 20f, 1.6f, -1.15f, 20f, -1.6f), 1) } },
            new Step { Name = "Rise and Fall", Dur = 0.42f, Next = 0.36f / 0.42f, Fwd = 24f, FwdAt = 0.03f, FwdFor = 0.24f, Hits = new[] { 0.09f, 0.24f }, HotR0 = 0.48f, HotR1 = 0.68f, HotL0 = 0.13f, HotL1 = 0.33f, Keys = new[] {
                K(0.13f, P(0.8f, 16f, 0.55f, -1.25f, 16f, -2.1f, -0.3f)), K(0.31f, P(0.95f, 16f, 1.4f, 1.1f, 24f, 1.75f, 0.3f)), K(0.48f, P(1.3f, 16f, 2.2f, 0.7f, 20f, 1f, 0.3f)),
                K(0.66f, P(-1.1f, 24f, -1.75f, -0.75f, 16f, -0.5f, -0.3f)), K(1f, P(-0.95f, 22f, -1.4f, -0.8f, 16f, -0.55f, -0.25f), 1) } },
            new Step { Name = "Low Reaper", Dur = 0.46f, Next = 0.36f / 0.46f, Fwd = 16f, FwdAt = 0.06f, FwdFor = 0.24f, Hits = new[] { 0.22f }, HotR0 = 0.18f, HotR1 = 0.72f, HotL0 = 0.18f, HotL1 = 0.72f, Keys = new[] {
                K(0.18f, P(1.2f, 20f, 1.4f, 0.75f, 20f, 0.85f, 0f, 0.4f)), K(0.72f, P(1.2f, 23f, 1.45f, 0.75f, 23f, 0.85f, 0f, -MathX.Tau), 2), K(1f, P(1f, 20f, 1.1f, -0.9f, 18f, -0.8f, 0f, -MathX.Tau), 1) } },
            new Step { Name = "Rising Spiral", Dur = 0.56f, Next = 0.46f / 0.56f, Fwd = 22f, FwdAt = 0.06f, FwdFor = 0.24f, Hits = new[] { 0.17f, 0.32f }, HotR0 = 0.18f, HotR1 = 0.77f, HotL0 = 0.18f, HotL1 = 0.77f, Keys = new[] {
                K(0.16f, P(1.4f, 21f, 1.5f, -1.4f, 21f, -1.5f, 0f, 0.4f)), K(0.77f, P(1.4f, 23f, 1.55f, -1.4f, 23f, -1.55f, 0f, -2f * MathX.Tau), 2), K(1f, P(1.15f, 20f, 1.25f, -1.15f, 20f, -1.25f, 0f, -2f * MathX.Tau - 0.12f), 1) } },
            new Step { Name = "Moonfall", Dur = 0.78f, Next = 0.68f / 0.78f, Fwd = 62f, FwdAt = 0.1f, FwdFor = 0.38f, Hits = new[] { 0.5f }, HotR0 = 0.54f, HotR1 = 0.68f, HotL0 = 0.54f, HotL1 = 0.68f, Keys = new[] {
                K(0.24f, P(2.3f, 15f, 2.9f, -2.3f, 15f, -2.9f)), K(0.54f, P(2.3f, 16f, 2.95f, -2.3f, 16f, -2.95f)), K(0.64f, P(0.25f, 30f, 0.05f, -0.25f, 30f, -0.05f), 3), K(1f, P(0.4f, 26f, 0.15f, -0.4f, 26f, -0.15f), 1) } },
        };

        /// Twin Fang's throw: the wind-up, the release, empty hands while the sabres fly (held at FangOpen), the catch (from FangCatch).
        public static readonly Step Fang = new Step { Name = "Twin Fang", Dur = FangTotal, Next = 1f, HotR0 = 0.14f, HotR1 = 0.27f, HotL0 = 0.14f, HotL1 = 0.27f, Keys = new[] {
            K(0.14f, P(1.45f, 18f, 2.3f, -1.45f, 18f, -2.3f)), K(0.26f, P(0.45f, 25f, 0.25f, -0.45f, 25f, -0.25f), 1), K(0.82f, P(0.6f, 22f, 0.3f, -0.6f, 22f, -0.3f)), K(1f, Ready, 1) } };

        static TwinBladesMotion()
        {
            Pose prev = Ready;
            foreach (var s in Steps)
            {
                s.Entry = prev;
                s.Exit = Wrap(s.Keys[s.Keys.Length - 1].P);
                prev = s.Exit;
            }
            Steps[0].Entry = Ready;  // (the chain starts over from the guard)
            Fang.Entry = Ready;
            Fang.Exit = Ready;
        }

        internal static Pose Wrap(Pose p)
        {
            p.Sp = MathX.WrapPi(p.Sp);
            return p;
        }

        static float C01(float v) => v < 0f ? 0f : (v > 1f ? 1f : v);
        static float Ease(byte e, float t)
        {
            t = C01(t);
            if (e == 1) { float m = 1f - t; return 1f - m * m * m; }
            if (e == 2) return t;
            if (e == 3) return t * t * t;  // ease in (a blow that speeds up into the ground)
            return t < 0.5f ? 2f * t * t : 1f - (float)Math.Pow(-2f * t + 2f, 2) / 2f;
        }

        public static Pose Mix(Pose a, Pose b, float t) => new Pose
        {
            Ra = MathX.Lerp(a.Ra, b.Ra, t), Rr = MathX.Lerp(a.Rr, b.Rr, t), Rb = MathX.Lerp(a.Rb, b.Rb, t),
            La = MathX.Lerp(a.La, b.La, t), Lr = MathX.Lerp(a.Lr, b.Lr, t), Lb = MathX.Lerp(a.Lb, b.Lb, t), Tw = MathX.Lerp(a.Tw, b.Tw, t), Sp = MathX.Lerp(a.Sp, b.Sp, t)
        };

        /// The pose `c` seconds into a move: its keys, then back to the guard over Recover once it ends.
        public static Pose At(Step s, float c)
        {
            if (c >= s.Dur)
            {
                float u = C01((c - s.Dur) / Recover);
                return Mix(s.Exit, s.HasHome ? s.Home : Ready, Ease(1, u));
            }
            float k = C01(c / s.Dur);
            float t0 = 0f;
            Pose from = s.Entry;
            foreach (var key in s.Keys)
            {
                if (k <= key.T)
                    return Mix(from, key.P, Ease(key.E, (k - t0) / Math.Max(0.0001f, key.T - t0)));
                t0 = key.T;
                from = key.P;
            }
            return from;
        }

        /// The chain step (1 to 5) out of a player's replicated Combo byte (the high bits count swings).
        public static int StepOf(int combo) => combo & 7;
    }
}
