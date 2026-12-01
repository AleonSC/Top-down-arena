using UnityEngine;

namespace Arena
{
    /// Phase Step's look (Core/PhaseStep.cs), FxKind.PhaseRune (Pos: where you stood, Pos2: where you landed; it lasts the
    /// rune's fuse): a violet streak of motes from the rune to you fading fast, a ghost of the blink's flash where you left, and
    /// the rune itself: a dashed ring at the blast's reach closing in as the fuse burns, a turning violet sigil with gold runes,
    /// its core brightening to the blast (drawn by Kinetic Grasp's FxKind.GraspBurst).
    public partial class ArenaApp
    {
        void DrawPhaseRune(Effect fx, float f, float t)
        {
            V2 c = fx.Pos;
            float R = fx.Radius;
            // the streak to where you landed
            float st = 1f - Mathf.Clamp01(f / 0.45f);
            if (st > 0f && fx.Pos2.FartherThan(c, 4f))
            {
                V2 d = fx.Pos2 - c;
                for (int k = 0; k <= 12; k++)
                {
                    float u = k / 12f;
                    V2 at = c + d * u;
                    Circle(at, 2.6f + 3f * u, ArcViolet.WithAlpha(0.35f * st * (0.4f + 0.6f * u)), 8);
                }
                Line(c, fx.Pos2, 1.4f, ArcLite.WithAlpha(0.7f * st));
                SoftGlow(fx.Pos2, 22f, ArcViolet.WithAlpha(0.5f * st));
            }
            // the fuse: a dashed ring closing from the blast's reach
            float close = Mathf.Lerp(R, R * 0.4f, f);
            for (int k = 0; k < 18; k++)
            {
                float a = -t * 1.4f + MathX.Tau * k / 18f;
                Arc(c, close, 1.6f, ArcViolet.WithAlpha(0.65f), 4, a, MathX.Tau / 36f);
            }
            Arc(c, R, 1f, ArcViolet.WithAlpha(0.18f), 40);
            // the sigil
            float r = 18f, spin = t * 3f;
            float hot = f * f;
            SoftGlow(c, r * 2.2f, ArcViolet.WithAlpha(0.35f + 0.45f * hot));
            Circle(c, r, ArcInk.WithAlpha(0.6f), 24);
            Arc(c, r, 2f, ArcViolet.WithAlpha(0.95f), 24);
            Polygon(c, r * 0.8f, 3, spin, ArcViolet.WithAlpha(0.18f));
            for (int k = 0; k < 3; k++)
                Line(c + V2.FromAngle(spin + MathX.Tau * k / 3f) * (r * 0.8f), c + V2.FromAngle(spin + MathX.Tau * (k + 1) / 3f) * (r * 0.8f), 1.3f, ArcLite.WithAlpha(0.9f));
            for (int k = 0; k < 4; k++)
                DrawRune(c + V2.FromAngle(-spin * 0.7f + MathX.Tau * k / 4f) * (r + 7f), 3.2f, spin + k, ArcGold.WithAlpha(0.9f));
            Circle(c, 3f + 5f * hot, ArcWhite.WithAlpha(0.5f + 0.5f * hot), 12);
        }
    }
}
