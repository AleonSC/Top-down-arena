using System;

namespace Arena
{
    /// The Lance's moves, by number: a stance's chain, then the two Alt moves that change stance. An effect's Radius carries it (LanceStep: owner x 16 + move).
    public enum LanceMove : byte { None, RimJab, ShieldBash, WideSweep, BreachingThrust, RunningThrust, Hoist, RideThrough, Timber, PoleVault, HookHaul, HookFly }

    /// The Lance's two stances as motion (Docs/LanceRework.md): each move's times (s from the press), where it moves you, and a flat pose for it. The host times
    /// each hit from these (Lance.cs). The 3D view has the whole body, the lance and the shield in LanceMoves.cs, in the same moves' own time: `Pace` of it a second.
    ///   Shield  1 Rim Jab         over the shield's rim          Rush  5 Running Thrust  strides into a two-handed thrust
    ///           2 Shield Bash     the shield punched out               6 Hoist           one lifted on the point, thrown into the rest
    ///           3 Wide Sweep      flat across the front                7 Ride Through    a dash through the crowd
    ///           4 Breaching Thrust  a wind-up, then the big shove      8 Timber          stood on end and felled along a line
    ///   Alt     9 Pole Vault (into Rush)  over their heads      10 Hook & Haul (into Shield)  one hauled onto the shield
    ///          11 Hook & Haul on one too heavy to haul: the lance holds, and hauls you to it
    /// The pose is TwinBladesMotion's: R is the lance hand (Rb the lance's angle off the aim), L the shield arm (Lb the way the
    /// shield faces). Every move starts and ends at the guard, lance couched along your right side.
    public static class LanceMotion
    {
        /// The Winged War Lance: the tip is Len past the glove, the butt spike Butt behind it.
        public const float Len = 130f, Butt = 30f;
        public const float ShieldPace = 1.15f, RushPace = 1.25f;
        public const float Recover = TwinBladesMotion.Recover;

        // When each lands, in the move's own time (At gives the seconds).
        public const float JabHit = 0.14f, BashHit = 0.17f, SweepFrom = 0.17f, SweepTo = 0.31f, BreachHit = 0.32f, RunHit = 0.185f, HoistCatch = 0.15f, HoistLand = 0.655f,
            RideFrom = 0.2f, RideTo = 0.54f, TimberHit = 0.53f, VaultUp = 0.2f, VaultHit = 0.6f, HookHit = 0.17f, HookHome = 0.44f, HookBash = 0.56f;

        public static readonly TwinBladesMotion.Pose Ready = P(0.62f, 17f, -0.04f, -0.95f, 15f, -0.35f);

        static TwinBladesMotion.Pose P(float ra, float rr, float rb, float la = -0.95f, float lr = 15f, float lb = -0.35f, float tw = 0f)
            => TwinBladesMotion.P(ra, rr, rb, la, lr, lb, tw);

        /// Where each move moves you, in its own time: from X to Y, Fwd px along the aim (your own game moves you). By move - 1.
        static readonly V2[] moved =
        {
            new V2(0.07f, 0.16f), new V2(0.1f, 0.19f), new V2(0.16f, 0.3f), new V2(0.26f, 0.34f), new V2(0.03f, 0.25f), new V2(0.07f, 0.16f), new V2(0.13f, 0.54f),
            new V2(0.32f, 0.53f), new V2(0.14f, 0.66f), new V2(0.5f, 0.58f), new V2(0.5f, 0.58f),
        };

        /// Every move, by number - 1.
        public static readonly TwinBladesMotion.Step[] Moves =
        {
            M("Rim Jab", 0.36f, 0.27f, 8f, 0.1f, 0.2f, Thrust(0.08f, 0.14f, 0.36f, -0.03f)),
            M("Shield Bash", 0.48f, 0.34f, 20f, 9f, 9f, new[] { K(0.1f, 0.48f, P(0.95f, 12f, 0.1f, -0.9f, 9f, -0.3f, 0.3f)), K(0.17f, 0.48f, P(1.5f, 14f, 0.5f, -0.1f, 33f, 0f, -0.5f)),
                K(0.27f, 0.48f, P(1.5f, 14f, 0.5f, -0.1f, 32f, 0f, -0.45f)), K(0.48f, 0.48f, Ready) }),
            M("Wide Sweep", 0.56f, 0.4f, 12f, 0.16f, 0.33f, new[] { K(0.17f, 0.56f, P(1.35f, 15f, 1.25f, -1.2f, 15f, -0.35f, 0.35f)), K(0.31f, 0.56f, P(-0.5f, 21f, -1.3f, -1.3f, 15f, -0.35f, -0.4f)),
                K(0.56f, 0.56f, Ready) }),
            M("Breaching Thrust", 0.86f, 0.6f, 34f, 0.28f, 0.42f, new[] { K(0.26f, 0.86f, P(1.5f, 8f, 0.05f, -0.6f, 18f, -0.35f, 0.55f)), K(0.33f, 0.86f, P(0.05f, 31f, 0f, -1.3f, 15f, -0.35f, -0.25f)),
                K(0.5f, 0.86f, P(0.05f, 30f, 0f, -1.3f, 15f, -0.35f, -0.2f)), K(0.86f, 0.86f, Ready) }),
            M("Running Thrust", 0.56f, 0.38f, 66f, 0.13f, 0.3f, Thrust(0.1f, 0.2f, 0.56f, 0f)),
            M("Hoist", 0.92f, 0.74f, 30f, 0.1f, 0.6f, Thrust(0.08f, 0.15f, 0.92f, 0f)),
            M("Ride Through", 0.82f, 0.64f, 186f, 0.18f, 0.56f, new[] { K(0.12f, 0.82f, P(0.95f, 12f, 0f, -0.95f, 15f, -0.35f, 0.2f)), K(0.2f, 0.82f, P(0.4f, 24f, 0f)), K(0.54f, 0.82f, P(0.4f, 24f, 0f)), K(0.82f, 0.82f, Ready) }),
            M("Timber", 1.12f, 0.84f, 26f, 0.45f, 0.6f, Thrust(0.4f, 0.53f, 1.12f, 0f)),
            M("Pole Vault", 1.16f, 0.84f, 214f, 0.56f, 0.76f, Thrust(0.5f, 0.6f, 1.16f, 0f)),
            M("Hook & Haul", 1.04f, 0.74f, 14f, 9f, 9f, new[] { K(0.16f, 1.04f, P(0.15f, 27f, 0f, -0.95f, 15f, -0.35f, -0.15f)), K(0.24f, 1.04f, P(0.15f, 27f, 0f, -0.95f, 15f, -0.35f, -0.15f)),
                K(0.42f, 1.04f, P(1.1f, 11f, 0.02f, -0.95f, 15f, -0.35f, 0.3f)), K(0.56f, 1.04f, P(1.5f, 14f, 0.5f, -0.1f, 33f, 0f, -0.5f)), K(1.04f, 1.04f, Ready) }),
            M("Hook & Haul", 1.04f, 0.74f, 0f, 9f, 9f, new[] { K(0.16f, 1.04f, P(0.15f, 27f, 0f, -0.95f, 15f, -0.35f, -0.15f)), K(0.42f, 1.04f, P(0.15f, 27f, 0f, -0.95f, 15f, -0.35f, -0.15f)),
                K(0.56f, 1.04f, P(1.5f, 14f, 0.5f, -0.1f, 33f, 0f, -0.5f)), K(1.04f, 1.04f, Ready) }),
        };

        static TwinBladesMotion.Key K(float t, float len, TwinBladesMotion.Pose p) => TwinBladesMotion.K(t / len, p);

        /// Drawn back by `a`, out by `b`.
        static TwinBladesMotion.Key[] Thrust(float a, float b, float len, float lance) => new[] {
            K(a, len, P(0.95f, 10f, lance, -0.95f, 15f, -0.35f, 0.18f)), K(b, len, P(0.2f, 29f, lance, -0.95f, 15f, -0.35f, -0.14f)), K(b + 0.1f, len, P(0.2f, 28f, lance, -0.95f, 15f, -0.35f, -0.12f)), K(len, len, Ready) };

        /// A move `len` long of its own time, the next press counting from `next`; its lance lit from `hot0` to `hot1`.
        static TwinBladesMotion.Step M(string name, float len, float next, float fwd, float hot0, float hot1, TwinBladesMotion.Key[] keys) => new TwinBladesMotion.Step {
            Name = name, Dur = len, Next = next / len, Fwd = fwd, HotR0 = hot0 / len, HotR1 = hot1 / len, HotL0 = 9f, HotL1 = 9f, Keys = keys };

        static LanceMotion()
        {
            for (int i = 0; i < Moves.Length; i++)
            {
                var s = Moves[i];
                s.Dur /= Pace((LanceMove)(i + 1));
                s.Entry = Ready;  // every move starts from the guard
                s.Exit = TwinBladesMotion.Wrap(s.Keys[s.Keys.Length - 1].P);
                s.HasHome = true;
                s.Home = Ready;
            }
        }

        public static TwinBladesMotion.Step Of(LanceMove m) => Moves[(int)m - 1];
        /// How much of its own time a move plays in a second.
        public static float Pace(LanceMove m) => m <= LanceMove.BreachingThrust ? ShieldPace : RushPace;
        /// The Alt's hook, whoever it hauls.
        public static bool Hooks(LanceMove m) => m >= LanceMove.HookHaul;
        /// `own` of a move's own time, in seconds.
        public static float At(LanceMove m, float own) => own / Pace(m);
        /// The move the next press of a chain is: `step` 1-4 of the stance.
        public static LanceMove Chain(bool rush, int step) => (LanceMove)(rush ? step + 4 : step);
        /// When it starts to move you, and for how long (s).
        public static float MoveFrom(LanceMove m) => At(m, moved[(int)m - 1].X);
        public static float MoveTime(LanceMove m) => At(m, moved[(int)m - 1].Y - moved[(int)m - 1].X);

        /// The pose `c` seconds into a move, then back to the guard.
        public static TwinBladesMotion.Pose At(TwinBladesMotion.Step s, float c) => TwinBladesMotion.At(s, c);

        // One hoisted: its own time, how far ahead of you, how high.
        static readonly float[] hoistT = { 0.15f, 0.24f, 0.32f, 0.42f, 0.49f, 0.54f, 0.6f, 0.655f }, hoistX = { 128f, 122f, 104f, 54f, 66f, 138f, 168f, 192f }, hoistZ = { 2f, 38f, 90f, 138f, 126f, 70f, 34f, 0f };
        /// Where one on the Hoist's point is `c` seconds into the move: X ahead of you, Y up.
        public static V2 HoistAt(float c)
        {
            float t = c * RushPace;
            for (int i = 1; i < hoistT.Length; i++)
                if (t < hoistT[i])
                {
                    float u = C01((t - hoistT[i - 1]) / (hoistT[i] - hoistT[i - 1]));
                    return new V2(hoistX[i - 1] + (hoistX[i] - hoistX[i - 1]) * u, hoistZ[i - 1] + (hoistZ[i] - hoistZ[i - 1]) * u);
                }
            return new V2(hoistX[hoistX.Length - 1], 0f);
        }

        static float C01(float v) => v < 0f ? 0f : (v > 1f ? 1f : v);

        /// How far the lance slides out through the hands during the hook, `c` seconds in, for an enemy `dist` px away: out to it
        /// by HookHit, then back in as it is hauled.
        public static float HookSlide(float c, float dist)
        {
            float t = c * RushPace, s = Math.Max(0f, Math.Min(112f, dist - 150f)), u = t < 0.24f ? C01((t - 0.06f) / (HookHit - 0.06f)) : 1f - C01((t - 0.24f) / (HookHome - 0.24f));
            return s * u * u * (3f - 2f * u);
        }
    }
}
