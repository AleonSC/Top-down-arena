using System;

namespace Arena
{
    /// The Twin Tessen's moves in time (Docs/TessenRework.md): the Paper Crane chain's five steps and the Swallow Dance. The host times the hits
    /// from them (TwinTessen.cs), your own game the steps in, and the figure, the paper and the sounds follow the same numbers
    /// (Game/TwinTessenPose.cs, TwinTessenFxLook.cs, TwinTessenSoundBank.cs). Times are s into the move, lengths px at the weapon's base reach.
    public static class TessenMotion
    {
        public const int Unfurl = 1, Whirl = 2, Lotus = 3, Cranes = 4, Great = 5, Steps = 5;

        /// One of a step's own strikes: everything within Reach of a spot Ahead px along the aim, Half degrees either side of it (180: all round).
        public sealed class Hit { public float At, Mult, Reach, Half = 180f, Ahead, Knock, Launch; public bool Bats; }

        public sealed class Step
        {
            public string Name;
            public float Dur, Next;                 // how long it lasts; from when the next press counts
            public float InAt, InTime, In;          // the step in: when, how long, how far (your own game, standing still)
            public float Cut;                       // the parry before this takes back what it leaves in the arena too
            public Hit[] Hits = new Hit[0];
        }

        static readonly Step[] All =
        {
            null,
            new Step { Name = "Great Unfurl", Dur = 0.78f, Next = 0.78f, InAt = 0.07f, InTime = 0.19f, In = 46f, Cut = UnFrom, Hits = new[]
            {
                new Hit { At = 0.21f, Mult = 0.6f, Reach = UnReach, Half = 100f }, new Hit { At = 0.27f, Mult = 0.6f, Reach = UnReach, Half = 100f },
                new Hit { At = 0.33f, Mult = 1f, Reach = UnReach, Half = 100f, Knock = 26f },
            } },
            new Step { Name = "Silk Whirl", Dur = 0.96f, Next = 0.9f, Cut = 0.12f, Hits = new[]
            {
                new Hit { At = 0.24f, Mult = 0.5f, Reach = 150f }, new Hit { At = 0.36f, Mult = 0.5f, Reach = 150f }, new Hit { At = 0.48f, Mult = 0.5f, Reach = 150f }, new Hit { At = 0.6f, Mult = 0.5f, Reach = 150f },
                new Hit { At = 0.75f, Mult = 1.2f, Reach = 170f, Knock = 20f },
            } },
            new Step { Name = "Lotus", Dur = 1.14f, Next = 1.08f, InAt = 0.1f, InTime = 0.35f, In = 38f, Cut = LoAt, Hits = new[]
            {
                new Hit { At = LoAt + 0.03f, Mult = 1.6f, Reach = LoReach, Ahead = LoX, Launch = 0.6f }, new Hit { At = LoAt + 0.2f, Mult = 0.8f, Reach = LoReach, Ahead = LoX },
            } },
            new Step { Name = "Thousand Cranes", Dur = 1.16f, Next = 1.1f, Cut = 0.3f },
            new Step { Name = "Great Crane", Dur = 1.72f, Next = 1.62f, InAt = 0.68f, InTime = 0.12f, In = 26f, Cut = GcGo, Hits = new[] { new Hit { At = GcBeat, Mult = 1.2f, Reach = 130f, Bats = true } } },
        };
        public static Step Of(int step) => step >= 1 && step <= Steps ? All[step] : null;

        /// The step a Combo value holds (1 to 5; 0: the next press is the Great Unfurl); the high bits count steps.
        public static int StepOf(int combo) => combo & 7;

        // Great Unfurl: the giant fan opens from UnFrom to UnTo and its leaves let go at UnBreak.
        public const float UnFrom = 0.17f, UnTo = 0.35f, UnBreak = 0.4f, UnReach = 168f;
        // Silk Whirl: what it draws in, from and to when, how near and how fast.
        public const float WhFrom = 0.22f, WhTo = 0.72f, WhReach = 215f, WhNear = 72f, WhPull = 180f, WhRound = 66f;
        // Lotus: it opens at LoAt, LoX ahead of you.
        public const float LoAt = 0.46f, LoX = 90f, LoReach = 122f;
        // Thousand Cranes: how many, when the first and the last of them land, what each takes (of the weapon's damage), how far they look.
        public const int Flock = 10;
        public const float CrFirst = 0.56f, CrLast = 0.938f, CrMult = 0.7f, CrReach = 400f;
        public static float CraneAt(int i, int of) => CrFirst + (CrLast - CrFirst) * i / Math.Max(1, of - 1);
        // Great Crane: one beat of its wings, and it goes GcFar px through them, GcWide either side; its petals fall at GcPetals.
        public const float GcBeat = 0.66f, GcGo = 0.7f, GcTo = 1.12f, GcPetals = 1.2f, GcFar = 262f, GcWide = 125f, GcMult = 4.4f, GcLaunch = 0.7f, GcKnock = 20f;

        /// How far ahead the great crane is, px.
        public static float GcAhead(float t)
        {
            float u = MathX.Clamp01((t - GcGo) / (GcTo - GcGo));
            return 6f + GcFar * u * u * (1.6f - 0.6f * u);
        }

        // --- Swallow Dance: from one to the next and home, then the fans shut

        public const float DanceFrom = 0.08f, DanceEach = 0.15f, DanceDash = 0.1f, DanceCut = 0.09f;  // the first dash, one each ..., how long it takes, and its cut from its start
        public const int DanceFoes = 4, DanceMost = 8;

        /// When the fans shut, past `n` enemies and home.
        public static float DanceShut(int n) => DanceFrom + DanceEach * (n + 1) + 0.13f;
        public static float DanceDur(int n) => DanceShut(n) + 0.29f;
        public static float DanceNext(int n) => DanceShut(n) + 0.24f;

        /// Where the dance along `route` (`n` stops after the start, then back to it) has you, `t` s into it.
        public static V2 DanceAt(V2[] route, int n, float t)
        {
            int i = (int)Math.Floor((t - DanceFrom) / DanceEach);
            if (i < 0 || i > n)
                return route[0];
            float u = MathX.Clamp01((t - DanceFrom - DanceEach * i) / DanceDash);
            return V2.Lerp(route[i], route[i == n ? 0 : i + 1], u * u * (3f - 2f * u));
        }
    }
}
