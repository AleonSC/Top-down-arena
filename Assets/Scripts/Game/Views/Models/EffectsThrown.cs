using UnityEngine;

namespace Arena
{
    /// Loose solid things in the 3D view's effects (EffectsAir.cs, EffectSolids.cs): a rock, a kunai. Each is false outside the 3D view,
    /// where the look draws its own flat one.
    public partial class ArenaApp
    {
        bool efAsRock;  // (TitanLook.cs: the stones it draws now lie loose on the floor)

        /// A boulder or a chip of one: six uneven sides round two rings and a flat top, lit, a glowing seam round it if `glow` shows.
        bool EfRock(V2 at, float r, float seed, Rgba dark, Rgba col, Rgba lite, Rgba glow, float alpha)
        {
            if (!Ef3D)
                return false;
            if (alpha <= 0.02f || r < 0.6f)
                return true;
            float z = pvMode == PvAir ? Mathf.Max(0f, EfHeight(at) - r * 0.5f) : -r * 0.12f, turn = TH(seed) * MathX.Tau;
            const int n = 6;
            EfSolidAt(at);
            Vector3 mid = EfV(at, z + r * 0.5f), top = EfV(at + V2.FromAngle(turn) * (r * 0.12f), z + r * (1.02f + 0.2f * TH(seed + 9f)));
            Vector3 a0 = mid, b0 = mid;
            for (int i = 0; i <= n; i++)
            {
                int k = i % n;
                V2 d = V2.FromAngle(turn + MathX.Tau * (k + 0.35f * TH(seed + k * 3.1f)) / n);
                Vector3 a1 = EfV(at + d * (r * (0.86f + 0.26f * TH(seed + k * 1.7f))), z + r * (0.1f + 0.2f * TH(seed + k * 4.3f)));
                Vector3 b1 = EfV(at + d * (r * (0.56f + 0.22f * TH(seed + k * 2.3f))), z + r * (0.72f + 0.26f * TH(seed + k * 5.9f)));
                if (i > 0)
                {
                    Rgba low = dark.Mix(col, 0.45f).WithAlpha(alpha), high = col.WithAlpha(alpha), peak = col.Mix(lite, 0.6f).WithAlpha(alpha);
                    EfFacet(a0, a1, b1, mid, low, low, high, 0.15f);
                    EfFacet(a0, b1, b0, mid, low, high, high, 0.15f);
                    EfFacet(b0, b1, top, mid, high, high, peak, 0.2f);
                    if (glow.A > 0.02f)
                        EfStroke(EfCam(Vector3.Lerp(a0, b0, 0.55f) * 1f), EfCam(Vector3.Lerp(a1, b1, 0.55f)), EfAcross(a1 - a0) * (r * 0.05f), EfAcross(a1 - a0) * (r * 0.05f), glow.WithAlpha(glow.A * alpha), glow.WithAlpha(glow.A * alpha));
                }
                a0 = a1; b0 = b1;
            }
            EfSolidDone();
            return true;
        }

        /// A kunai at `at`, `z` off the floor, pointing `dir`: a leaf blade, its wrapped grip and its ring.
        void EfKunai(V2 at, float z, V2 dir, Rgba steel, Rgba wrap)
        {
            EfCrystal(EfV(at - dir * 1f, z), EfV(at + dir * 13f, z), 3.4f, steel, 0.3f, 0.4f, 1f, 4);
            EfStick(EfV(at - dir * 9f, z), EfV(at - dir * 1f, z), 2.4f, 2.4f, wrap, wrap);
            EfBall(at - dir * 11f, z, 2.4f, wrap, 6);
        }
    }
}
