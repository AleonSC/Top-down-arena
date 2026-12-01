using UnityEngine;

namespace Arena
{
    public partial class ArenaApp
    {
        static readonly Rgba OrbNeon = new Rgba(0.35f, 1f, 0.55f), VectorNeon = new Rgba(0.3f, 0.88f, 1f);

        /// The Slate look's shared pieces (vector pickups, health and blood orbs; the gold coin is retired: Docs/OneCurrency.md).
        /// The Slate pickups' dark slab.
        static readonly Rgba PickupSlab = new Rgba(0.07f, 0.08f, 0.10f);

        /// A regular n-gon's outline (corner 0 at angle rot): a soft halo under a crisp line.
        void SlatePoly(V2 c, float r, int n, float rot, float w, Rgba col)
        {
            for (int i = 0; i < n; i++)
            {
                V2 a = c + V2.FromAngle(rot + MathX.Tau * i / n) * r, b = c + V2.FromAngle(rot + MathX.Tau * (i + 1) / n) * r;
                Line(a, b, w + 4f, col.WithAlpha(col.A * 0.12f));
                Line(a, b, w, col);
            }
        }

        void SlatePolyFill(V2 c, float r, int n, float rot, Rgba col)
        {
            for (int i = 0; i < n; i++)
                Tri3(c, c + V2.FromAngle(rot + MathX.Tau * i / n) * r, c + V2.FromAngle(rot + MathX.Tau * (i + 1) / n) * r, col);
        }

        /// A slab disc with the hologram's 1 px scanlines every 3 px, a soft halo and a crisp ring.
        void SlateDisc(V2 c, float r, Rgba col)
        {
            Circle(c, r, PickupSlab, 20);
            if (!fxReduced)
                for (float y = Mathf.Ceil((c.Y - r) / 3f) * 3f; y < c.Y + r; y += 3f)
                {
                    float dy = y - c.Y, hw = Mathf.Sqrt(Mathf.Max(0f, r * r - dy * dy));
                    FillRect(c.X - hw, y, 2f * hw, 1f, col.WithAlpha(0.14f));
                }
            Arc(c, r, 6f, col.WithAlpha(0.12f), 24);
            Arc(c, r, 1.6f, col, 24);
        }

        /// The floor pickups' shadow (coins, vector pickups, health orbs): a soft dark ellipse on the ground under the pickup's spot
        /// (`ground`, its size `r`); `lift` is how high it bobs (px), so the shadow shrinks and fades a little as it rises.
        void PickupShadow(V2 ground, float r, float lift)
        {
            if (PvCard)
                return;  // (first person: PvStandSprite lays its own shadow on the floor)
            float k = 1f - Mathf.Clamp01(lift / (r * 3f)) * 0.3f;
            V2 at = ground + new V2(0f, r * 1.35f);
            Ellipse(at, r * 1.5f * k, r * 0.55f * k, new Rgba(0f, 0f, 0f, 0.35f * k));
            Ellipse(at, r * 1.1f * k, r * 0.38f * k, new Rgba(0f, 0f, 0f, 0.5f * k));
            Ellipse(at, r * 0.7f * k, r * 0.24f * k, new Rgba(0f, 0f, 0f, 0.6f * k));
        }

        /// A neon outline round a box: a wide faint glow, a mid halo and a thin bright core line.
        void NeonFrame(float x, float y, float w, float h, Rgba col)
        {
            FrameRect(x - 3f, y - 3f, w + 6f, h + 6f, 4f, col.WithAlpha(0.14f));
            FrameRect(x - 1.75f, y - 1.75f, w + 3.5f, h + 3.5f, 2.5f, col.WithAlpha(0.35f));
            FrameRect(x - 1f, y - 1f, w + 2f, h + 2f, 1.25f, col.Mix(Rgba.White, 0.35f));
        }

        /// A neon outline round a disc of radius `r`, the same three layers as `NeonFrame`.
        void NeonRing(V2 c, float r, Rgba col)
        {
            Arc(c, r + 3f, 4f, col.WithAlpha(0.14f), 24);
            Arc(c, r + 1.75f, 2.5f, col.WithAlpha(0.35f), 24);
            Arc(c, r + 1f, 1.25f, col.Mix(Rgba.White, 0.35f), 24);
        }

        /// A box outline of width `th` drawn inward from (x, y, w, h).
        void FrameRect(float x, float y, float w, float h, float th, Rgba col)
        {
            FillRect(x, y, w, th, col);
            FillRect(x, y + h - th, w, th, col);
            FillRect(x, y + th, th, h - th * 2f, col);
            FillRect(x + w - th, y + th, th, h - th * 2f, col);
        }
    }
}
