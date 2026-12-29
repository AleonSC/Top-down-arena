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
    }
}
