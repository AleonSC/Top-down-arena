using System;

namespace Arena
{
    /// The Embolus Spears' moves (Docs/EmbolusSpearsRework.md): the three of the chain, in order, then the Alt.
    public enum EsMove : byte { None, Cross, Rain, Wheel, Great }

    /// What leaves his hands (FxKind.EmbolusCast): each of the Crosscast's spears by itself, or what the move throws.
    public enum EsPart : byte { None, CrossL, CrossR, Rain, Wheel, Great }

    /// When each move does what, and where its spears are then: the host hits by it and every screen draws by it (Game/EmbolusLook.cs), so the two can't part. The body's poses are
    /// Views/Models/HemoClips.cs's. Times are s of the move at the base fire rate; `t` of a flight is since the move began.
    public static class EmbolusMotion
    {
        // Crosscast: each hand's spear leaves, lands in the floor past the cursor; both are torn back out together, and caught.
        public static readonly float[] CrossLeave = { 0.15f, 0.31f }, CrossHome = { 0.84f, 0.86f };
        public const float CrossFly = 0.15f, CrossPull = 0.66f, CrossPast = 80f, CrossLeast = 260f, CrossWide = 56f;
        // Clot Rain: both hurled up, the marks, the first spear down, all of them, the burst, new ones in his hands.
        public const float RainLeave = 0.28f, RainMark = 0.34f, RainLand = 0.66f, RainLast = 0.36f, RainBurst = 1.26f, RainFresh = 1.34f;
        // Pinwheel: let out on the cords, caught; his step in.
        public const float WheelLeave = 0.14f, WheelCatch = 1.06f, WheelFar = 152f, WheelStepAt = 0.1f, WheelStepTime = 0.34f, WheelStep = 74f;
        // Great Embolus: the two leave his hands and are one, it's full grown, hurled, into the first of them, stuck, and it goes off; new ones.
        public const float GreatLeave = 0.14f, GreatMade = 0.3f, GreatGrown = 0.8f, GreatHurl = 0.94f, GreatHit = 1.03f, GreatStop = 1.2f, GreatBurst = 1.5f, GreatFresh = 1.66f, GreatSlide = 34f;

        static readonly float[] lens = { 0f, 1f, 1.66f, 1.32f, 2.1f };
        public static float Len(EsMove m) => lens[(int)m];
        public static EsMove MoveOf(EsPart part) => part <= EsPart.None ? EsMove.None : part <= EsPart.CrossR ? EsMove.Cross : (EsMove)(part - 1);

        /// s of the move at which it leaves his hands.
        public static float Leave(EsPart part) =>
            part == EsPart.CrossL ? CrossLeave[0] : part == EsPart.CrossR ? CrossLeave[1] : part == EsPart.Rain ? RainLeave : part == EsPart.Wheel ? WheelLeave : GreatHurl;

        /// ... and at which there's nothing more of it to strike or to come back.
        public static float Done(EsPart part) =>
            part == EsPart.CrossL ? CrossHome[0] : part == EsPart.CrossR ? CrossHome[1] : part == EsPart.Rain ? RainBurst : part == EsPart.Wheel ? WheelCatch : GreatBurst;

        static float S(float t, float a, float b)
        {
            float u = MathX.Clamp01((t - a) / (b - a));
            return u * u * (3f - 2f * u);
        }

        // --- Crosscast ---

        /// How far from him a spear thrown to cross the other at `d` px comes down.
        public static float CrossFar(float d) => Math.Max(CrossLeast, d + CrossPast);

        /// A Crosscast spear at share `u` of its way out from `at` along `dir`, the left one (`side` -1) bowing out to the left, over the right one's path at `d`, and on past it.
        public static V2 CrossAt(V2 at, V2 dir, float d, int side, float u)
        {
            float far = CrossFar(d), x = Game.EsHandFwd + (far - Game.EsHandFwd) * u, wide = CrossWide * Math.Min(1f, 260f / d);
            float y = side * Game.EsHandSide * (x - d) * (x - far) / (d * far) - side * wide * x * (x - d) / (far * (far - d));
            return at + dir * x - dir.Orthogonal() * y;  // (Orthogonal: to their left)
        }

        /// Its share of the way back to his hand.
        public static float CrossBack(float t, int hand)
        {
            float w = MathX.Clamp01((t - CrossPull) / (CrossHome[hand] - CrossPull));
            return w * (0.45f + 0.55f * w);
        }

        /// ... and where it is then: back over the cursor the way it went (it stuck `cut` of the way out), its path shifting onto `home`, where his hand is by now.
        public static V2 CrossHomeAt(V2 at, V2 dir, float d, int side, float cut, float w, V2 home) =>
            CrossAt(at, dir, d, side, cut * (1f - w)) + (home - CrossAt(at, dir, d, side, 0f)) * w;

        // --- Clot Rain ---

        /// When its spear `i` of `n` comes down.
        public static float RainAt(int i, int n) => RainLand + RainLast * i / Math.Max(1, n - 1);

        /// ... and where, `r` px being as far as they fall from `at`: spread evenly, in no order you could follow.
        public static V2 RainSpot(V2 at, int i, int n, float r)
        {
            int k = (i * 5) % n;
            if (n % 5 == 0)
                k = i;
            return at + V2.FromAngle(k * 2.4f + at.X * 0.37f) * (r * (float)Math.Sqrt((k + 0.5f) / n));
        }

        // --- Pinwheel ---

        /// How far round him they are (rad, from his aim), and how far out.
        public static float WheelTurn(float t) => (-60f + 980f * (0.3f * (t - WheelLeave) / (WheelCatch - WheelLeave) + 0.7f * S(t, WheelLeave - 0.2f, WheelCatch + 0.25f))) * MathX.Pi / 180f;
        public static float WheelRad(float t, float size) => 24f + (WheelFar * size - 24f) * S(t, WheelLeave, WheelLeave + 0.3f) * (1f - S(t, WheelCatch - 0.24f, WheelCatch));

        // --- Great Embolus ---

        /// Its middle's share of the way to where it stops: there in a blink, then on through whoever it's in, slower and slower.
        public static float GreatAt(float t, float d)
        {
            float slide = Math.Min(GreatSlide, d * 0.3f) / Math.Max(1f, d);
            if (t < GreatHit)
                return (1f - slide) * MathX.Clamp01((t - GreatHurl) / (GreatHit - GreatHurl));
            float u = 1f - MathX.Clamp01((t - GreatHit) / (GreatStop - GreatHit));
            return 1f - slide * u * u;
        }
    }
}
