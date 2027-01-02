namespace Arena
{
    /// The Lightbringer's moves as motion (design in Docs/LightbringerRework.md): Dawn Cut, Mercy Cut, Halo Turn, Noon Sunburst and Searing
    /// Dawn as key poses, timed from the click. The host times each hit from these numbers (Lightbringer.cs) and each screen draws
    /// the pose from them (Game/LightbringerLook.cs; the 3D view's body clips are in Game/Views/Models/KnightClips.cs).
    /// The pose is TwinBladesMotion's: R is the sword hand, L the off hand.
    ///   1 Dawn Cut       a rising cut, right to left                3 Halo Turn         once round, the blade level
    ///   2 Mercy Cut      the backhand return cut                    4 Noon Sunburst     raised in both hands, the blade brought down
    ///                                                               Searing Dawn (alt) the sword held to the sky
    public static class LightbringerMotion
    {
        public const float BladeLen = 54f;
        public const float CutHit = 0.52f, HaloHit = 0.39f, NoonHit = 0.59f;  // the share of each move's time when it lands

        public static readonly TwinBladesMotion.Pose Ready = TwinBladesMotion.P(0.7f, 18f, 0.45f, -0.95f, 15f, -0.4f);

        static TwinBladesMotion.Pose P(float ra, float rr, float rb, float la, float lr, float lb, float tw = 0f, float sp = 0f) => TwinBladesMotion.P(ra, rr, rb, la, lr, lb, tw, sp);

        public static readonly TwinBladesMotion.Step[] Steps =
        {
            new TwinBladesMotion.Step { Name = "Dawn Cut", Dur = 0.4f, Next = 0.85f, Fwd = 10f, HotR0 = 0.36f, HotR1 = 0.66f, HotL0 = 2f, HotL1 = 2f, Keys = new[] {
                TwinBladesMotion.K(0.3f, P(1.5f, 16f, 2.3f, -1.1f, 13f, -0.4f, 0.38f)), TwinBladesMotion.K(0.64f, P(-1.05f, 24f, -1.55f, -0.8f, 15f, -0.4f, -0.32f)),
                TwinBladesMotion.K(1f, P(-0.85f, 21f, -1.15f, -0.85f, 15f, -0.4f, -0.24f), 1) } },
            new TwinBladesMotion.Step { Name = "Mercy Cut", Dur = 0.4f, Next = 0.85f, Fwd = 10f, HotR0 = 0.36f, HotR1 = 0.66f, HotL0 = 2f, HotL1 = 2f, Keys = new[] {
                TwinBladesMotion.K(0.3f, P(-1.55f, 16f, -2.35f, -0.7f, 14f, -0.2f, -0.38f)), TwinBladesMotion.K(0.64f, P(1.1f, 24f, 1.6f, -0.95f, 15f, -0.4f, 0.32f)),
                TwinBladesMotion.K(1f, P(0.9f, 21f, 1.2f, -0.95f, 15f, -0.4f, 0.24f), 1) } },
            new TwinBladesMotion.Step { Name = "Halo Turn", Dur = 0.62f, Next = 0.95f, Fwd = 8f, HotR0 = 0.24f, HotR1 = 0.8f, HotL0 = 2f, HotL1 = 2f, Keys = new[] {
                TwinBladesMotion.K(0.16f, P(1.3f, 18f, 1.6f, -0.9f, 14f, -0.4f, 0.2f, 0.5f)), TwinBladesMotion.K(0.78f, P(1.2f, 23f, 1.2f, -0.9f, 15f, -0.4f, 0f, -MathX.Tau), 2),
                TwinBladesMotion.K(1f, P(0.8f, 19f, 0.6f, -0.95f, 15f, -0.4f, 0f, -MathX.Tau), 1) } },
            new TwinBladesMotion.Step { Name = "Noon Sunburst", Dur = 1.12f, Next = 1f, HotR0 = 0.5f, HotR1 = 0.62f, HotL0 = 2f, HotL1 = 2f, Keys = new[] {
                TwinBladesMotion.K(0.3f, P(0.35f, 8f, 2.9f, -0.35f, 8f, 2.9f), 1), TwinBladesMotion.K(0.5f, P(0.35f, 8f, 2.9f, -0.35f, 8f, 2.9f), 1),
                TwinBladesMotion.K(0.59f, P(0.12f, 24f, 0.03f, -0.12f, 22f, 0.03f), 3), TwinBladesMotion.K(0.85f, P(0.15f, 23f, 0.06f, -0.15f, 21f, 0.06f), 1),
                TwinBladesMotion.K(1f, P(0.15f, 23f, 0.06f, -0.15f, 21f, 0.06f), 1) } },
        };

        /// Searing Dawn: the sword drawn down, then held to the sky while the sun bursts over it.
        public static readonly TwinBladesMotion.Step Sear = new TwinBladesMotion.Step { Name = "Searing Dawn", Dur = 1.15f, Next = 1f, HotR0 = 2f, HotR1 = 2f, HotL0 = 2f, HotL1 = 2f, Keys = new[] {
            TwinBladesMotion.K(0.26f, P(1.5f, 11f, 2.7f, -1.1f, 13f, -0.4f, 0.1f)), TwinBladesMotion.K(0.42f, P(0.35f, 8f, 2.9f, -0.35f, 8f, 2.9f), 1),
            TwinBladesMotion.K(0.76f, P(0.35f, 8f, 2.9f, -0.35f, 8f, 2.9f), 1), TwinBladesMotion.K(1f, P(0.7f, 18f, 0.45f, -0.95f, 15f, -0.4f), 1) } };

        public const float Recover = TwinBladesMotion.Recover;

        static LightbringerMotion()
        {
            var prev = Ready;
            foreach (var s in Steps)
            {
                s.Entry = prev;
                s.Exit = TwinBladesMotion.Wrap(s.Keys[s.Keys.Length - 1].P);
                s.HasHome = true;
                s.Home = Ready;
                prev = s.Exit;
            }
            Steps[0].Entry = Ready;
            Sear.Entry = Ready;
            Sear.Exit = TwinBladesMotion.Wrap(Sear.Keys[Sear.Keys.Length - 1].P);
            Sear.HasHome = true;
            Sear.Home = Ready;
        }

        /// The pose `c` seconds into a move, then back to the guard.
        public static TwinBladesMotion.Pose At(TwinBladesMotion.Step s, float c) => TwinBladesMotion.At(s, c);
    }
}
