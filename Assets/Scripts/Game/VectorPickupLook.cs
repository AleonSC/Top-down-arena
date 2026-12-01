using UnityEngine;

namespace Arena
{
    public partial class ArenaApp
    {
        /// A vector pickup (the Slate look, Dec 2026): a dark tile with cyan scanlines, a crisp cyan outline and a plus;
        /// a white tracer dot runs round the edge. Big drops (elites, bosses) are larger with a slow amber ring of 12 sides.
        /// It bobs a little and glows.
        void DrawVectorPickup(Coin c, float t)
        {
            bool big = c.Value >= Coin.VectorDropBigAt;
            float r = c.Radius * 1.1f, bob = Mathf.Sin(t * 3f + c.Id) * 1.2f;
            V2 p = c.Disp + new V2(0f, bob);
            PickupShadow(c.Disp, r, 1.2f - bob);  // PickupSlateLook.cs
            Circle(p, r * 2f, VectorNeon.WithAlpha(0.07f), 14);
            FillRect(p.X - r, p.Y - r, r * 2f, r * 2f, PickupSlab);
            if (!fxReduced)
                for (float y = p.Y - r + 1f; y < p.Y + r; y += 3f)
                    FillRect(p.X - r, y, r * 2f, 1f, VectorNeon.WithAlpha(0.12f));
            SlatePoly(p, r * 1.414f, 4, Mathf.PI / 4f, 1.5f, VectorNeon);
            float u = r * 0.5f;
            Line(p - new V2(u, 0f), p + new V2(u, 0f), 1.5f, VectorNeon);
            Line(p - new V2(0f, u), p + new V2(0f, u), 1.5f, VectorNeon);
            float L = Mathf.Repeat(t * 0.5f + c.Id * 0.13f, 1f) * 4f;  // how far round the square the tracer has got
            V2[] q = { new V2(-r, -r), new V2(r, -r), new V2(r, r), new V2(-r, r), new V2(-r, -r) };
            int k = Mathf.Min(3, (int)L);
            V2 tip = p + q[k] + (q[k + 1] - q[k]) * (L - k);
            FillRect(tip.X - 1.5f, tip.Y - 1.5f, 3f, 3f, Rgba.White);
            if (big)
                SlatePoly(p, r * 2f, 12, t * 0.6f, 1f, new Rgba(1f, 0.84f, 0.4f, 0.8f));
        }
    }
}
