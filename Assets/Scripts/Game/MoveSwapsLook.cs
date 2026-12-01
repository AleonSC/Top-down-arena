using UnityEngine;

namespace Arena
{
    /// The move swap cards' looks (Core/MoveSwaps.cs, Docs/MoveSwaps.md): the Phase Shift ghost and the Bubble's dome.
    public partial class ArenaApp
    {
        /// Phase Shift: the body fades to a violet ghost (DrawPlayer takes the alpha), two echoes drift apart either side
        /// and a thin ring shimmers round it, closing as the ghost runs out.
        void DrawPhaseShift(Player p, float t)
        {
            if (!Game.Phased(p))
                return;
            float k = Mathf.Clamp01(p.PhaseShiftT / Game.PhaseTime);  // 1 fresh, 0 ending
            float r = p.Def.BodyR;
            var ink = Game.PhaseInk;
            V2 side = V2.FromAngle(p.Aim + MathX.Pi * 0.5f);
            float drift = 3f + 7f * (1f - k);
            for (int s = -1; s <= 1; s += 2)
            {
                V2 at = p.Disp + side * (s * drift) + new V2(0f, Mathf.Sin(t * 14f + s) * 1.5f);
                Circle(at, r * 0.95f, ink.WithAlpha(0.12f * k), 24);
                Arc(at, r * 0.95f, 1.5f, ink.WithAlpha(0.35f * k), 24);
            }
            float ring = r + 6f + 4f * k;
            for (int i = 0; i < 6; i++)  // dashed shimmer turning round the ghost
                Arc(p.Disp, ring, 2f, ink.Mix(Rgba.White, 0.3f).WithAlpha(0.7f * k), 6, t * 4f + i * MathX.Tau / 6f, MathX.Tau / 12f);
            GlowDisc(p.Disp, r * 1.6f, ink, 0.18f * k);
        }

        /// The Bubble: a soft dome round you, its rim brighter where it's thin, with slow ripples; the gauge runs round the
        /// whole rim and blinks red when nearly gone.
        void DrawBubble(Player p, float t)
        {
            float rr = Game.BubbleRadius;
            var bc = Game.BubbleInk;
            float hp = Mathf.Clamp01(p.ParryHp / Game.ParryMax(p));
            Circle(p.Disp, rr, bc.WithAlpha(0.07f), 40);                                       // the dome's tint
            Arc(p.Disp, rr - 3f, 6f, bc.WithAlpha(0.14f), 40);                                 // inner glow
            Arc(p.Disp, rr, 2f, bc.Mix(Rgba.White, 0.5f).WithAlpha(0.55f + 0.35f * hp), 40);   // the rim
            float hl = p.Aim - 2.2f;  // a highlight arc, as if lit from above-left of your aim
            Arc(p.Disp, rr - 7f, 3f, Rgba.White.WithAlpha(0.25f), 12, hl, 0.9f);
            for (int i = 0; i < 2; i++)  // ripples running out to the rim
            {
                float f = Mathf.Repeat(t * 0.7f + i * 0.5f, 1f);
                Arc(p.Disp, rr * (0.45f + 0.55f * f), 1.2f, bc.WithAlpha(0.18f * (1f - f)), 32);
            }
            var gc = new Rgba(0.37f, 0.71f, 1f);
            var warn = new Rgba(1f, 0.42f, 0.42f);
            Arc(p.Disp, rr + 6f, 3.5f, new Rgba(0.02f, 0.03f, 0.07f, 0.5f), 40);
            if (hp > 0f)
            {
                Rgba c = hp < 0.35f ? (MathX.Fmod(t, 0.2f) < 0.1f ? warn : gc.Mix(warn, 0.35f)) : gc;
                Arc(p.Disp, rr + 6f, 2.2f, c.WithAlpha(0.95f), 40, p.Aim - MathX.Pi * hp, MathX.Tau * hp);
            }
        }
    }
}
