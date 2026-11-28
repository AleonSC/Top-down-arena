using System;

namespace Arena
{
    /// The Warhammer's Swing stance as one motion per step, timed from the click (the mockup "Warhammer Swing Stance"). The host
    /// times each step's hits from it (HammerSwing.cs) and every screen draws the hammer from it (Game/HammerSwingLook.cs), so
    /// the head is where the hit says it is. Angles are radians off the aim; the hammer rests low at one side (-Side or +Side).
    ///   1 Hook       rests left: wound back, swept round the front to the right (StrikeFrom to StrikeTo), follow-through, rests right
    ///   2 Backhand   the same, mirrored: from the right back round to the left
    ///   3 Millstone  rests left: wound back, a full turn and a bit round you at MillK of the reach, follow-through, rests left
    public static class HammerSwingMotion
    {
        public const int Steps = 3;
        public const float Side = 2.2f, StrikeFrom = 2.45f, StrikeTo = 1.6f, FollowA = 0.28f;
        public const float Wind = 0.1f, Strike = 0.16f, Follow = 0.08f, Recover = 0.16f;
        public const float MillWind = 0.12f, MillSpin = 0.34f, MillFollow = 0.1f, MillRecover = 0.2f, MillTurn = MathX.Tau + 0.45f;
        public const float RestK = 0.72f, SweepK = 1f, MillK = 1.12f;  // how far out the head is, as a share of the swing's reach
        public const float RestLift = 0.08f, WindLift = 0.3f;          // how high the head is held (0 on the floor, 1 overhead)

        /// Where the hammer is: its angle off the aim, the head's distance as a share of the reach, its height, and true while
        /// the head is cutting.
        public struct Pose { public float A, K, Lift; public bool Pass; }

        static float C01(float v) => v < 0f ? 0f : (v > 1f ? 1f : v);
        static float Eo(float t) { t = 1f - C01(t); return 1f - t * t * t; }
        static float Eio(float t) { t = C01(t); return t < 0.5f ? 4f * t * t * t : 1f - (float)Math.Pow(-2f * t + 2f, 3) / 2f; }

        /// The Millstone's spin: speeding up over its first 30%, then flat out (0..1 of MillTurn).
        static float MillEase(float u)
        {
            u = C01(u);
            return (u < 0.3f ? 0.5f * u * u / 0.3f : 0.15f + (u - 0.3f)) / 0.85f;
        }

        /// The side the hammer rests at once `step` (1-3) has played: the Hook leaves it right, the others left.
        public static float RestAfter(int step) => step == 1 ? Side : -Side;

        /// The side a step starts from.
        public static float RestBefore(int step) => step == 2 ? Side : -Side;

        /// How long step `step` plays from the click to back at rest.
        public static float StepTotal(int step) => step == 3 ? MillWind + MillSpin + MillFollow + MillRecover : Wind + Strike + Follow + Recover;

        /// When the step's head starts and stops cutting.
        public static float CutStart(int step) => step == 3 ? MillWind : Wind;
        public static float CutEnd(int step) => step == 3 ? MillWind + MillSpin : Wind + Strike;

        /// The pose `c` s into step `step`.
        public static Pose At(int step, float c)
        {
            float rest0 = RestBefore(step), rest1 = RestAfter(step);
            var o = new Pose { A = rest1, K = RestK, Lift = RestLift };
            if (c <= 0f)
            {
                o.A = rest0;
                return o;
            }
            if (c >= StepTotal(step))
                return o;
            if (step == 3)
            {
                float a0 = -StrikeFrom - 0.1f, a1 = a0 + MillTurn;
                if (c < MillWind)
                {
                    float u = Eio(c / MillWind);
                    o.A = MathX.Lerp(rest0, a0, u); o.K = MathX.Lerp(RestK, MillK * 0.9f, u); o.Lift = MathX.Lerp(RestLift, WindLift, u);
                }
                else if (c < MillWind + MillSpin)
                {
                    float u = (c - MillWind) / MillSpin;
                    o.A = a0 + MillTurn * MillEase(u); o.K = MathX.Lerp(MillK * 0.9f, MillK, Eo(u / 0.3f)); o.Lift = MathX.Lerp(WindLift, 0.12f, Eo(u / 0.4f)); o.Pass = true;
                }
                else if (c < MillWind + MillSpin + MillFollow)
                {
                    float u = (c - MillWind - MillSpin) / MillFollow;
                    o.A = a1 + FollowA * Eo(u); o.K = MathX.Lerp(MillK, 0.85f, u); o.Lift = 0.12f;
                }
                else
                {
                    float u = Eio((c - MillWind - MillSpin - MillFollow) / MillRecover);
                    o.A = MathX.Lerp(a1 + FollowA, rest1 + MathX.Tau, u); o.K = MathX.Lerp(0.85f, RestK, u); o.Lift = MathX.Lerp(0.12f, RestLift, u);
                }
                return o;
            }
            float dir = step == 1 ? 1f : -1f, from = -dir * StrikeFrom, to = dir * StrikeTo;
            if (c < Wind)
            {
                float u = Eio(c / Wind);
                o.A = MathX.Lerp(rest0, from, u); o.K = MathX.Lerp(RestK, 0.8f, u); o.Lift = MathX.Lerp(RestLift, WindLift, u);
            }
            else if (c < Wind + Strike)
            {
                float u = (c - Wind) / Strike;
                o.A = MathX.Lerp(from, to, Eio(u)); o.K = MathX.Lerp(0.8f, SweepK, Eo(u / 0.35f)); o.Lift = MathX.Lerp(WindLift, 0.1f, Eo(u / 0.5f)); o.Pass = true;
            }
            else if (c < Wind + Strike + Follow)
            {
                float u = (c - Wind - Strike) / Follow;
                o.A = to + dir * FollowA * Eo(u); o.K = MathX.Lerp(SweepK, 0.85f, u); o.Lift = 0.1f;
            }
            else
            {
                float u = Eio((c - Wind - Strike - Follow) / Recover);
                o.A = MathX.Lerp(to + dir * FollowA, rest1, u); o.K = MathX.Lerp(0.85f, RestK, u); o.Lift = MathX.Lerp(0.1f, RestLift, u);
            }
            return o;
        }

        /// Seconds into step `step` when the head reaches the bearing `rel` (radians off the aim) while cutting: what the host
        /// times each slice's hit from. The Millstone counts round from where its spin starts.
        public static float CrossTime(int step, float rel)
        {
            float lo = CutStart(step), hi = CutEnd(step);
            if (step == 3)
            {
                float a0 = -StrikeFrom - 0.1f, d = rel - a0;
                d -= MathX.Tau * (float)Math.Floor(d / MathX.Tau);  // 0 .. Tau: how far round from where it starts
                rel = a0 + d;
            }
            float start = At(step, lo + 0.0001f).A, sign = At(step, hi - 0.0001f).A >= start ? 1f : -1f;
            for (int i = 0; i < 24; i++)  // the angle only grows (or only shrinks) while cutting: halve the window
            {
                float mid = (lo + hi) * 0.5f;
                if ((At(step, mid).A - rel) * sign < 0f)
                    lo = mid;
                else
                    hi = mid;
            }
            return (lo + hi) * 0.5f;
        }
    }
}
