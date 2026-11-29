using UnityEngine;

namespace Arena
{
    /// MOCKUP (Tools/Preview only): three other HE blasts for the Grenade Launcher, drawn in place of DrawGlBlast/GlBlastParts
    /// while `glBlastMock` is 0, 1 or 2 (-1: the current blast).
    ///   0 CONCUSSION  no fireball: a white-hot pop, a thick shock ring snapping out, a dust ring rolling along the floor past the
    ///                 blast edge, cracks in the floor and dust thrown out from the rim
    ///   1 FRAG        a small hot flash, a fast thin ring and a burst of shrapnel streaks flying past the edge; a star of scorch
    ///   2 INFERNO     a big rolling fireball that rises, a heat ring, a dark smoke column and embers drifting up; a wide scorch
    public partial class ArenaApp
    {
        internal static int glBlastMock = -1;  // Tools/Preview only

        static readonly Rgba GmHot = new Rgba(1f, 0.93f, 0.7f), GmOrange = new Rgba(1f, 0.6f, 0.25f), GmDust = new Rgba(0.62f, 0.55f, 0.43f),
            GmCrack = new Rgba(0.05f, 0.04f, 0.03f), GmSmoke = new Rgba(0.17f, 0.15f, 0.14f);

        /// DrawGlBlast with a mock look on (true: it drew it).
        bool DrawGlBlastMock(Effect fx, float f)
        {
            if (glBlastMock < 0)
                return false;
            float t = f * Mathf.Max(0.01f, fx.Dur), R = fx.Radius;
            V2 c = fx.Pos;
            if (glBlastMock == 0)
            {
                float crack = 1f - Mathf.Clamp01((t - 0.25f) / 0.35f);  // the floor cracks, fading at the end
                for (int i = 0; i < 9; i++)
                {
                    float a = i * MathX.Tau / 9f + 0.3f * Mathf.Sin(i * 2.3f), len = R * (0.45f + 0.25f * Mathf.Abs(Mathf.Sin(i * 1.7f))) * GlEaseOut(Mathf.Clamp01(t / 0.08f));
                    V2 d = V2.FromAngle(a), s = d.Orthogonal(), mid = c + d * (len * 0.5f) + s * (len * 0.12f * Mathf.Sin(i * 3.1f));
                    Line(c, mid, 2.4f, GmCrack.WithAlpha(0.8f * crack));
                    Line(mid, c + d * len, 1.4f, GmCrack.WithAlpha(0.7f * crack));
                }
                float u = Mathf.Clamp01(t / 0.55f);  // the dust ring rolling along the floor
                float dr = R * (0.5f + 0.95f * GlEaseOut(u));
                Arc(c, dr, 16f * (1f - u) + 2f, GmDust.WithAlpha(0.45f * (1f - u)), 40);
                if (t < 0.07f)  // the pop
                {
                    float q = 1f - t / 0.07f;
                    FanGradient(c, R * 0.5f, GmHot.WithAlpha(q), GmHot.WithAlpha(0.2f * q), 24);
                }
                if (t < 0.22f)  // the shock ring, snapping out thick and thinning
                {
                    float q = 1f - t / 0.22f;
                    Arc(c, R * (0.3f + 0.85f * GlEaseOut(1f - q)), 10f * q + 0.6f, GmHot.WithAlpha(q), 44);
                }
                return true;
            }
            if (glBlastMock == 1)
            {
                if (t < 0.08f)
                {
                    float q = 1f - t / 0.08f;
                    FanGradient(c, R * 0.42f, GmHot.WithAlpha(0.95f * q), GmOrange.WithAlpha(0f), 20);
                }
                if (t < 0.18f)
                {
                    float q = 1f - t / 0.18f;
                    Arc(c, R * 1.25f * GlEaseOut(1f - q) + 1f, 2.5f * q + 0.4f, GmHot.WithAlpha(q), 40);
                }
                return true;
            }
            if (t < 0.2f)  // INFERNO: a big flash and a heat ring
            {
                float q = 1f - t / 0.2f;
                FanGradient(c, R * (1.05f - 0.15f * q), new Rgba(1f, 0.78f, 0.4f, 0.8f * q), GmOrange.WithAlpha(0f), 28);
                FanGradient(c, R * 0.4f, GmHot.WithAlpha(q), new Rgba(1f, 0.78f, 0.4f, 0.5f * q), 18);
            }
            {
                float q = 1f - Mathf.Clamp01(t / 0.6f);
                Arc(c, R * (0.6f + 0.6f * GlEaseOut(1f - q)), 6f * q + 0.4f, GmOrange.WithAlpha(0.7f * q), 40);
            }
            return true;
        }

        /// GlBlastParts with a mock look on (true: it made them).
        bool GlBlastPartsMock(Effect fx)
        {
            if (glBlastMock < 0)
                return false;
            V2 c = fx.Pos;
            float R = fx.Radius;
            if (glBlastMock == 0)
            {
                for (int i = 0; i < 18; i++)  // dust thrown out from the rim, low along the floor
                {
                    V2 d = V2.FromAngle(i * MathX.Tau / 18f + Rnd(-0.12f, 0.12f));
                    float life = Rnd(0.6f, 1f);
                    AddPart(new Part { Kind = PDust, Pos = c + d * (R * 0.35f), Vel = d * Rnd(120f, 200f), Life = life, Max = life, Size = Rnd(8f, 13f), Col = GmDust });
                }
                for (int i = 0; i < 8; i++)
                {
                    float life = Rnd(0.8f, 1.3f);
                    AddPart(new Part { Kind = PDust, Pos = c, Vel = V2.FromAngle(Rnd(0f, MathX.Tau)) * Rnd(10f, 40f), Life = life, Max = life, Size = Rnd(10f, 16f), Col = GmDust });
                }
                Sparks(c, GmHot, 12, 360f, 0.25f, 1.6f);
                for (int i = 0; i < 12; i++)
                {
                    V2 d = V2.FromAngle(Rnd(0f, MathX.Tau));
                    AddPart(new Part { Kind = PTumble, Pos = c, Vel = d * Rnd(90f, 220f), Rot = Rnd(0f, MathX.Tau), Spin = Rnd(-14f, 14f), Life = Rnd(0.6f, 1f), Max = 1f, Size = Rnd(1.5f, 2.6f), Col = new Rgba(0.4f, 0.36f, 0.3f) });
                }
                Scorch(c, R * 0.45f);
            }
            else if (glBlastMock == 1)
            {
                for (int i = 0; i < 26; i++)  // shrapnel streaking out past the edge
                {
                    V2 d = V2.FromAngle(i * MathX.Tau / 26f + Rnd(-0.1f, 0.1f));
                    float life = Rnd(0.12f, 0.22f);
                    AddPart(new Part { Kind = PFrag, Pos = c + d * 6f, Vel = d * Rnd(650f, 950f), Life = life, Max = life, Size = Rnd(10f, 18f), Col = GmOrange });
                }
                for (int i = 0; i < 4; i++)
                {
                    V2 d = V2.FromAngle(Rnd(0f, MathX.Tau));
                    float life = Rnd(0.25f, 0.4f);
                    AddPart(new Part { Kind = PGlFire, Pos = c + d * Rnd(0f, 8f), Vel = d * Rnd(10f, 40f), Life = life, Max = life, Size = Rnd(9f, 14f) * R / 72f });
                }
                for (int i = 0; i < 8; i++)
                {
                    float life = Rnd(0.9f, 1.4f);
                    AddPart(new Part { Kind = PDust, Pos = c, Vel = V2.FromAngle(Rnd(0f, MathX.Tau)) * Rnd(20f, 60f) + new V2(0f, -12f), Life = life, Max = life, Size = Rnd(8f, 12f), Col = GmSmoke });
                }
                Sparks(c, GmHot, 30, 560f, 0.3f, 1.6f);
                Scorch(c, R * 0.35f);
                for (int i = 0; i < 6; i++)  // the star: small scorches out along six rays
                {
                    V2 d = V2.FromAngle(i * MathX.Tau / 6f + 0.4f);
                    Scorch(c + d * (R * 0.42f), R * 0.16f);
                    Scorch(c + d * (R * 0.68f), R * 0.09f);
                }
            }
            else
            {
                for (int i = 0; i < 22; i++)  // the rolling fireball, rising as it burns
                {
                    V2 d = V2.FromAngle(Rnd(0f, MathX.Tau));
                    float life = Rnd(0.5f, 0.9f);
                    AddPart(new Part { Kind = PGlFire, Pos = c + d * Rnd(0f, R * 0.35f), Vel = d * Rnd(15f, 60f) + new V2(0f, -45f), Life = life, Max = life, Size = Rnd(20f, 34f) * R / 72f });
                }
                for (int i = 0; i < 16; i++)  // the smoke column
                {
                    float life = Rnd(1.6f, 2.6f);
                    AddPart(new Part { Kind = PDust, Pos = c + new V2(Rnd(-12f, 12f), Rnd(-6f, 6f)), Vel = new V2(Rnd(-20f, 20f), -Rnd(25f, 70f)), Life = life, Max = life, Size = Rnd(14f, 24f), Col = GmSmoke });
                }
                for (int i = 0; i < 24; i++)  // embers drifting up
                {
                    float life = Rnd(0.9f, 1.8f);
                    AddPart(new Part { Kind = PSpark, Pos = c + V2.FromAngle(Rnd(0f, MathX.Tau)) * Rnd(0f, R * 0.5f), Vel = new V2(Rnd(-50f, 50f), -Rnd(40f, 120f)), Life = life, Max = life, Size = Rnd(1f, 2f), Col = GmOrange });
                }
                Sparks(c, GmHot, 16, 420f, 0.35f, 1.8f);
                Scorch(c, R * 0.8f);
            }
            var me = game.Me;
            if (me != null && me.Pos.DistanceTo(c) < 700f)
                Shake(glBlastMock == 2 ? 0.22f : 0.16f);
            return true;
        }
    }
}
