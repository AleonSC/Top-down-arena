using System.Collections.Generic;
using UnityEngine;

namespace Arena
{
    /// Four looks for Momentum to pick from (previews only).
    public partial class ArenaApp
    {
        internal static int moPick = 0;
        static readonly Rgba MoEmber = new Rgba(1f, 0.42f, 0.16f), MoHeat = new Rgba(1f, 0.62f, 0.3f), MoWhite = new Rgba(1f, 0.93f, 0.84f);
        internal class MoView { public float Spin; public readonly List<V2> At = new List<V2>(); public readonly List<float> T = new List<float>(); }
        internal readonly Dictionary<int, MoView> moViews = new Dictionary<int, MoView>();

        static V2 MoWhere(MoView v, V2 now, float t, float ago)
        {
            float want = t - ago, lt = t;
            V2 last = now;
            for (int i = v.At.Count - 1; i >= 0; i--)
            {
                if (v.T[i] <= want)
                    return last + (v.At[i] - last) * Mathf.Clamp01((lt - want) / Mathf.Max(1e-4f, lt - v.T[i]));
                last = v.At[i]; lt = v.T[i];
            }
            return last;
        }

        void MoBar(Vector3 a, Vector3 b, float wa, float wb, Rgba ca, Rgba cb)
        {
            if (Ef3D) { EfStick(a, b, wa, wb, ca, cb); return; }
            Line(new V2(a.x, a.y - a.z * 0.3f), new V2(b.x, b.y - b.z * 0.3f), (wa + wb) * 0.5f, ca.Mix(cb, 0.5f).WithAlpha((ca.A + cb.A) * 0.5f));
        }

        const int MoMost = 64;
        static readonly Vector3[] moP = new Vector3[MoMost], moCam = new Vector3[MoMost], moN = new Vector3[MoMost];
        static readonly float[] moW = new float[MoMost];
        static readonly Rgba[] moC = new Rgba[MoMost];

        /// A soft-edged ribbon of light through the first n of moP (moW wide, moC its colour).
        void MoRibbon(int n, float wide, float alpha, float white)
        {
            if (!Ef3D)
            {
                for (int i = 1; i < n; i++)
                    MoBar(moP[i - 1], moP[i], moW[i - 1] * wide * 0.5f, moW[i] * wide * 0.5f, moC[i - 1].Mix(MoWhite, white).WithAlpha(moC[i - 1].A * alpha), moC[i].Mix(MoWhite, white).WithAlpha(moC[i].A * alpha));
                return;
            }
            for (int i = 0; i < n; i++)
            {
                moCam[i] = EfCam(moP[i]);
                Vector3 b = i < n - 1 ? EfAcross(moP[i + 1] - moP[i]) : Vector3.zero, a = i > 0 ? EfAcross(moP[i] - moP[i - 1]) : b;
                if (i == n - 1) b = a;
                Vector3 m = (a + b).normalized;
                moN[i] = m / Mathf.Max(0.5f, Vector3.Dot(m, a));
            }
            for (int i = 1; i < n; i++)
            {
                Vector3 h0 = moN[i - 1] * (moW[i - 1] * wide * 0.5f), h1 = moN[i] * (moW[i] * wide * 0.5f);
                Rgba c0 = moC[i - 1].Mix(MoWhite, white), c1 = moC[i].Mix(MoWhite, white);
                c0 = c0.WithAlpha(moC[i - 1].A * alpha); c1 = c1.WithAlpha(moC[i].A * alpha);
                Color m0 = EfInk(c0), m1 = EfInk(c1), e0 = EfInk(c0.WithAlpha(0f)), e1 = EfInk(c1.WithAlpha(0f));
                EfSolidAt(new V2((moP[i - 1].x + moP[i].x) * 0.5f, (moP[i - 1].y + moP[i].y) * 0.5f));
                EfQuadCam(moCam[i - 1] + h0, moCam[i] + h1, moCam[i], moCam[i - 1], e0, e1, m1, m0);
                EfQuadCam(moCam[i - 1], moCam[i], moCam[i] - h1, moCam[i - 1] - h0, m0, m1, e1, e0);
                EfSolidDone();
            }
        }

        /// The ribbon as a streak: a wide ember glow, its colour, a thin white-hot middle.
        void MoStreak(int n, float hot)
        {
            MoRibbon(n, 4.5f, 0.3f, 0f);
            MoRibbon(n, 1.9f, 0.9f, 0f);
            MoRibbon(n, 0.9f, 0.9f * hot, 1f);
        }

        void DrawMomentumMock(Player p, float t, float n, float fade)
        {
            MoView v;
            if (!moViews.TryGetValue(p.Id, out v))
                moViews[p.Id] = v = new MoView();
            v.Spin += Time.deltaTime * (4.5f + 0.7f * n);
            v.At.Add(p.Disp); v.T.Add(t);
            while (v.T.Count > 2 && v.T[1] < t - 0.8f) { v.T.RemoveAt(0); v.At.RemoveAt(0); }
            bool was = pvGlowNow; pvGlowNow = true;
            if (moPick == 1) MoSlip(p, v, t, n, fade);
            else if (moPick == 2) MoGyro(p, v, t, n, fade);
            else if (moPick == 3) MoChevrons(p, v, t, n, fade);
            else MoBlades(p, v, t, n, fade);
            pvGlowNow = was;
        }

        void MoSlip(Player p, MoView v, float t, float n, float fade)
        {
            float full = Mathf.Clamp01(n - 4f), w = 4.5f + 0.7f * n, r = p.Def.BodyR;
            const int pts = 26;
            for (int i = 0; i < 5; i++)
            {
                float s = Mathf.Clamp01(n - i);
                if (s <= 0.01f) continue;
                float ph = i * 2f * MathX.Tau / 5f, span = (0.12f + 0.2f * s + 0.03f * n), R = r + 9f + 1.2f * i, z = 7f + 6f * i;
                for (int k = 0; k <= pts; k++)
                {
                    float u = (float)k / pts, ago = u * span, a = v.Spin + ph - ago * w, f = 1f - u;
                    V2 at = MoWhere(v, p.Disp, t, ago) + V2.FromAngle(a) * (R * (1f - 0.25f * u));
                    moP[k] = new Vector3(at.X, at.Y, Mathf.Max(2f, z + 3f * Mathf.Sin(a + i)));
                    moW[k] = (0.3f + 2.7f * f) * Mathf.Clamp01((k + 1) / 3f);
                    moC[k] = MoHeat.Mix(MoEmber, Mathf.Clamp01(u * 1.8f)).WithAlpha(Mathf.Pow(f, 1.3f) * fade);
                }
                MoStreak(pts + 1, 0.75f + 0.25f * full);
            }
        }

        void MoGyro(Player p, MoView v, float t, float n, float fade)
        {
            float full = Mathf.Clamp01(n - 4f), r = p.Def.BodyR;
            for (int i = 0; i < 5; i++)
            {
                float s = Mathf.Clamp01(n - i);
                if (s <= 0.01f) continue;
                float R = r + 11f + 2.6f * i, inc = (i % 2 == 0 ? 1f : -1f) * (0.22f + 0.1f * i), pr = i * MathX.Tau / 5f + v.Spin * 0.22f * (i % 2 == 0 ? 1f : -1f), run = v.Spin * (1f - 0.1f * i) * (i % 2 == 0 ? 1f : -1f);
                Vector3 c = new Vector3(p.Disp.X, p.Disp.Y, 17f), uu = new Vector3(Mathf.Cos(pr), Mathf.Sin(pr), 0f), vv = new Vector3(-Mathf.Sin(pr) * Mathf.Cos(inc), Mathf.Cos(pr) * Mathf.Cos(inc), Mathf.Sin(inc));
                const int segs = 48;
                float dir = i % 2 == 0 ? -1f : 1f;
                for (int k = 0; k <= segs; k++)
                {
                    float f = 1f - (float)k / segs, a = run + dir * MathX.Tau * s * k / segs, b = f * f * f;
                    moP[k] = c + (uu * Mathf.Cos(a) + vv * Mathf.Sin(a)) * R;
                    moP[k].z = Mathf.Max(1f, moP[k].z);
                    moW[k] = (1.1f + 1.7f * b) * Mathf.Clamp01((k + 1) / 4f);
                    moC[k] = MoEmber.Mix(MoHeat, 0.2f + 0.8f * b).WithAlpha((0.4f + 0.25f * full + 0.6f * b) * fade);
                }
                MoStreak(segs + 1, 0.35f + 0.4f * full);
            }
        }

        void MoChevrons(Player p, MoView v, float t, float n, float fade)
        {
            float full = Mathf.Clamp01(n - 4f), r = p.Def.BodyR, R = r + 14f;
            float rot = v.Spin * 0.35f, lit = n * 3f;
            V2 c = p.Disp;
            for (int layer = 0; layer < (full > 0f ? 3 : 1); layer++)
            {
                float rise = layer == 0 ? 0f : MathX.Fmod(t * 1.1f + layer * 0.5f, 1f), z = 2f + rise * 34f;
                float la = layer == 0 ? 1f : (1f - rise) * 0.55f * full, RR = R * (1f + 0.12f * rise);
                for (int i = 0; i < 15; i++)
                {
                    float s = Mathf.Clamp01(lit - i + 0.02f);
                    float wave = 0.5f + 0.5f * Mathf.Cos(MathX.Tau * MathX.Fmod(t * (0.8f + 0.2f * n) - i / 15f * 2f, 1f));
                    float a = rot + MathX.Tau * (i / 3 * 3 + 0.35f + i % 3 * 0.75f) / 15f, da = 0.1f;
                    moP[0] = MoOn(c, a - da, RR + 5f, z); moP[1] = MoOn(c, a + da, RR, z); moP[2] = MoOn(c, a - da, RR - 5f, z);
                    var col = MoEmber.Mix(MoWhite, s * wave * 0.85f).WithAlpha((0.3f + 0.7f * s) * la * fade);
                    moW[0] = moW[1] = moW[2] = 2.6f; moC[0] = moC[1] = moC[2] = MoEmber.WithAlpha(col.A);
                    if (s > 0f) MoRibbon(3, 2.4f, 0.4f * s * wave, 0f);
                    pvGlowNow = layer > 0;
                    float w = (s > 0f ? 1.7f : 1f) * (layer > 0 ? 0.8f : 1f);
                    MoBar(moP[0], moP[1], w, w, col, col); MoBar(moP[2], moP[1], w, w, col, col);
                    pvGlowNow = true;
                }
            }
        }

        static Vector3 MoOn(V2 c, float a, float r, float z) => new Vector3(c.X + Mathf.Cos(a) * r, c.Y + Mathf.Sin(a) * r, z);

        void MoBlades(Player p, MoView v, float t, float n, float fade)
        {
            float full = Mathf.Clamp01(n - 4f), r = p.Def.BodyR;
            for (int i = 0; i < 5; i++)
            {
                float s = Mathf.Clamp01(n - i);
                if (s <= 0.01f) continue;
                float off = (i == 0 ? 0f : (i % 2 == 1 ? 1f : -1f) * (i < 3 ? 0.44f : 0.88f)) * (1f + 0.06f * Mathf.Sin(t * 3f + i));
                float lag = 0.05f + 0.02f * i;
                V2 at = MoWhere(v, p.Disp, t, lag * 0.5f), dir = V2.FromAngle(p.Aim + MathX.Pi + off);
                float len = (28f + 6f * full - 5f * Mathf.Abs(off)) * (0.45f + 0.55f * s), z0 = 15f + 1.5f * Mathf.Sin(t * 4f + i * 1.3f), up = 0.8f + 0.35f * Mathf.Abs(off);
                V2 a = at + dir * (r + 5f), m = a + dir * (len * 0.32f), e = a + dir * len;
                Vector3 A = new Vector3(a.X, a.Y, z0), M = new Vector3(m.X, m.Y, z0 + len * 0.32f * up), E = new Vector3(e.X, e.Y, z0 + len * up);
                float al = fade * (0.35f + 0.65f * s);
                moP[0] = A; moP[1] = M; moP[2] = E; moW[0] = 2f; moW[1] = 9f; moW[2] = 1.5f; moC[0] = moC[1] = moC[2] = MoEmber.WithAlpha(al);
                MoRibbon(3, 2.6f, 0.4f + 0.2f * full, 0f);
                pvGlowNow = false;
                MoBar(A, M, 1f, 7.5f, MoHeat.WithAlpha(0.95f * al), MoEmber.WithAlpha(0.95f * al)); MoBar(M, E, 7.5f, 0.3f, MoEmber.WithAlpha(0.95f * al), MoHeat.WithAlpha(0.95f * al));
                MoBar(A, M, 0.4f, 2.4f, MoWhite.WithAlpha(al), MoWhite.WithAlpha(al)); MoBar(M, E, 2.4f, 0.2f, MoWhite.WithAlpha(al), MoWhite.WithAlpha(al));
                pvGlowNow = true;
                for (int k = 0; k <= 10; k++)
                {
                    float u = k / 10f, f = 1f - u;
                    V2 q = MoWhere(v, p.Disp, t, u * 0.3f) - p.Disp + e;
                    moP[k] = new Vector3(q.X, q.Y, E.z - 6f * u); moW[k] = 0.4f + 2f * f; moC[k] = MoHeat.Mix(MoEmber, u).WithAlpha(0.8f * f * al);
                }
                if ((moP[10] - moP[0]).magnitude > 8f) MoStreak(11, 0.4f);
            }
        }
    }
}
