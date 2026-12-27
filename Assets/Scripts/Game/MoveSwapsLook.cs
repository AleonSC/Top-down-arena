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
            FootBegin();  // (the echoes lie at your feet in the 3D view, their rims standing: WorldPlayers.cs)
            for (int s = -1; s <= 1; s += 2)
            {
                V2 at = p.Disp + side * (s * drift) + new V2(0f, Mathf.Sin(t * 14f + s) * 1.5f);
                Circle(at, r * 0.95f, ink.WithAlpha(0.12f * k), 24);
                IndRim(at, r * 0.95f, 1.5f, ink.WithAlpha(0.35f * k), 24, 3f);  // (Views/Models/Indicators.cs)
            }
            FootEnd();
            float ring = r + 6f + 4f * k;
            for (int i = 0; i < 6; i++)  // dashed shimmer turning round the ghost
                IndRim(p.Disp, ring, 2f, ink.Mix(Rgba.White, 0.3f).WithAlpha(0.7f * k), 6, 3f + 7f * k, t * 4f + i * MathX.Tau / 6f, MathX.Tau / 12f);
            GlowDisc(p.Disp, r * 1.6f, ink, 0.18f * k);
        }

        /// The Maelstrom: while held, a faint field ring with dashes drifting inward, a pink core, and the caught shots circling
        /// you (each a glowing orb with a short trail); with shots held and the key let go nothing is drawn (they've flown).
        void DrawMaelstrom(Player p, float t)
        {
            var mc = Game.MaelstromInk;
            float pull = Game.MaelstromPull;
            IndRim(p.Disp, pull, 1.2f, mc.WithAlpha(0.22f), 48, 5f);  // (Views/Models/Indicators.cs)
            EfZone(p.Disp);
            for (int i = 0; i < 10; i++)  // dashes drifting in toward you
            {
                float f = Mathf.Repeat(t * 0.9f + i * 0.1f, 1f);
                float a = i * MathX.Tau / 10f + t * 0.4f;
                float r = pull - (pull - Game.MaelstromCatch) * f;
                V2 d = V2.FromAngle(a);
                Line(p.Disp + d * r, p.Disp + d * (r - 8f), 1.5f, mc.WithAlpha(0.5f * (1f - f) + 0.1f));
            }
            IndRim(p.Disp, Game.MaelstromCatch, 2f, mc.Mix(Rgba.White, 0.3f).WithAlpha(0.6f), 32, 8f);
            int n = p.MaelstromN;
            float orbit = Game.MaelstromCatch + 8f;
            for (int i = 0; i < n; i++)  // the caught shots, circling: a comet tail, a glow, a white-hot core
            {
                float a = t * 5f + i * MathX.Tau / Mathf.Max(1, n);
                V2 at = p.Disp + V2.FromAngle(a) * orbit;
                for (int k = 1; k <= 4; k++)
                {
                    V2 back = p.Disp + V2.FromAngle(a - k * 0.12f) * orbit;
                    Circle(back, 5f - k, mc.WithAlpha(0.5f - k * 0.1f), 8);
                }
                GlowDisc(at, 13f, mc, 0.45f);
                Circle(at, 5f, mc.Mix(Rgba.White, 0.4f), 12);
                Circle(at, 2.5f, Rgba.White, 8);
            }
            EfEnd();
        }

        /// The Bubble: a soft dome round you, its rim brighter where it's thin, with slow ripples; the gauge runs round the
        /// whole rim and blinks red when nearly gone.
        void DrawBubble(Player p, float t)
        {
            float rr = Game.BubbleRadius;
            var bc = Game.BubbleInk;
            float hp = Mathf.Clamp01(p.ParryHp / Game.ParryMax(p));
            EfDome(p.Disp, rr, rr * 0.95f, bc.WithAlpha(0.26f + 0.12f * hp));
            Circle(p.Disp, rr, bc.WithAlpha(0.07f), 40);                                       // the dome's tint
            Arc(p.Disp, rr - 3f, 6f, bc.WithAlpha(0.14f), 40);                                 // inner glow
            IndRim(p.Disp, rr, 2f, bc.Mix(Rgba.White, 0.5f).WithAlpha(0.55f + 0.35f * hp), 40, 5f);   // the rim
            float hl = p.Aim - 2.2f;  // a highlight arc, as if lit from above-left of your aim
            if (Ef3D)
                EfDomeLine(p.Disp, rr * 0.97f, rr * 0.92f, hl, 0.45f, hl + 0.9f, 0.55f, 3f, Rgba.White.WithAlpha(0.35f), 6);
            else
                Arc(p.Disp, rr - 7f, 3f, Rgba.White.WithAlpha(0.25f), 12, hl, 0.9f);
            for (int i = 0; i < 2; i++)  // ripples running out to the rim (down the dome, in the 3D view)
            {
                float f = Mathf.Repeat(t * 0.7f + i * 0.5f, 1f);
                float q = 0.45f + 0.55f * f, z = rr * 0.95f * Mathf.Sqrt(Mathf.Max(0f, 1f - q * q));
                if (Ef3D)
                    IndBand(p.Disp, rr * q, 1.4f, 0f, MathX.Tau, z, z + 2.5f, bc.WithAlpha(0.3f * (1f - f)), bc.Mix(Rgba.White, 0.4f).WithAlpha(0.45f * (1f - f)));
                else
                    Arc(p.Disp, rr * q, 1.2f, bc.WithAlpha(0.18f * (1f - f)), 32);
            }
            var gc = new Rgba(0.37f, 0.71f, 1f);
            var warn = new Rgba(1f, 0.42f, 0.42f);
            Rgba c = hp < 0.35f ? (MathX.Fmod(t, 0.2f) < 0.1f ? warn : gc.Mix(warn, 0.35f)) : gc;
            IndRing(p.Disp, rr + 6f, 3.5f, new Rgba(0.02f, 0.03f, 0.07f, 0.5f), 2.2f, c.WithAlpha(0.95f), Mathf.Max(0f, hp), 40, p.Aim - MathX.Pi * hp);  // (Views/Models/Indicators.cs)
        }
    }
}
