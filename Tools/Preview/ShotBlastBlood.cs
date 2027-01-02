using System; using System.Collections.Generic; using System.Linq; using UnityEngine;
// The blood of the Blood Blast's mockup (ShotBlastMock.cs): wet, lit solids built with the game's own effect drawing (Game/Views/Models/EffectsAir.cs, EffectSolids.cs). Places are px from
// where he stands: x ahead, y to his right, z up. Preview only.
namespace Arena
{
    public struct BzDrop
    {
        public const float Pull = 780f; public float T, Size, Land; public Vector3 P, V;
        public BzDrop(float t, Vector3 p, Vector3 v, float size) { T = t; P = p; V = v; Size = size; float z = Mathf.Max(0f, p.z - 1f); Land = (v.z + Mathf.Sqrt(Mathf.Max(0f, v.z * v.z + 2f * Pull * z))) / Pull; }
        public Vector3 At(float a) => new Vector3(P.x + V.x * a, P.y + V.y * a, P.z + V.z * a - 0.5f * Pull * a * a);
    }

    /// A smooth way through some points, by length.
    public sealed class Curve
    {
        readonly List<Vector3> pts = new List<Vector3>(); readonly List<float> len = new List<float>(); public float Length;
        public Curve(params Vector3[] p)
        {
            for (int i = 0; i + 1 < p.Length; i++) for (int k = 0; k < 14; k++) { Vector3 a = p[Math.Max(0, i - 1)], b = p[i], c = p[i + 1], d = p[Math.Min(p.Length - 1, i + 2)]; float u = k / 14f; Add((b * 2f + (c - a) * u + (a * 2f - b * 5f + c * 4f - d) * (u * u) + (b * 3f - a - c * 3f + d) * (u * u * u)) * 0.5f); }
            Add(p[p.Length - 1]);
        }
        void Add(Vector3 v) { if (pts.Count > 0) Length += (v - pts[pts.Count - 1]).magnitude; pts.Add(v); len.Add(Length); }
        public Vector3 At(float s) { if (s <= 0f) return pts[0]; int i = len.BinarySearch(s); if (i < 0) i = ~i; if (i >= pts.Count) return pts[pts.Count - 1]; if (i < 1) return pts[0]; return Vector3.Lerp(pts[i - 1], pts[i], (s - len[i - 1]) / Mathf.Max(1e-4f, len[i] - len[i - 1])); }
    }

    public partial class ArenaApp
    {
        internal static KtClip BzBody;
        static readonly Rgba BzBlack = new Rgba(0f, 0f, 0f), BzDeep = new Rgba(0.2f, 0f, 0.035f), BzMid = new Rgba(0.8f, 0.03f, 0.1f), BzHot = new Rgba(1f, 0.26f, 0.28f), BzPale = new Rgba(1f, 0.8f, 0.8f), BzFloorC = new Rgba(0.36f, 0.01f, 0.055f), BzGlowC = new Rgba(1f, 0.1f, 0.14f), BzBone = new Rgba(1f, 0.86f, 0.82f);
        public static float BzRand(int i) { float f = Mathf.Sin(i * 12.9898f + 4.1f) * 43758.547f; return f - Mathf.Floor(f); }
        public static void BzPaint() { LkGold = BzHot; LkWarm = BzPale; LkDeep = BzGlowC; LkWhite = BzPale; }
        static float BzS(float t, float a, float b) { float u = Mathf.Clamp01((t - a) / (b - a)); return u * u * (3f - 2f * u); }

        /// The clip's pose instead of the game's (HemoMoves.cs, HmTick).
        static void BzPose(float[] v) { if (LkNow == null || BzBody == null) return; for (int k = 0; k < KtN; k++) v[k] = BzBody.At(k, LkT, 0f); }
        static readonly float[] bzV = new float[KtN];
        static float[] BzKeys(KtClip c, float t) { for (int k = 0; k < KtN; k++) bzV[k] = c.At(k, t, 0f); return bzV; }
        internal static Vector3 BzHand(KtClip c, float t, int s, Vector3 from) { var v = BzKeys(c, t); int k = s > 0 ? 0 : 6; return KtAt(v, new V2(from.x, from.y), 0f, 18f / 18f * MsHeroU, new Vector3(v[k], v[k + 1], v[k + 2])); }
        internal static Vector3 BzWay(KtClip c, float t, int s) { var v = BzKeys(c, t); int k = s > 0 ? 3 : 24; return KtTurn(v, KtWay(v[k], v[k + 1])); }
        static Vector3 BzLat(float t) => KtTurn(BzKeys(BzBody, t), new Vector3(0f, 1f, 0f));
        static Vector3 BzW(Vector3 p) { p = LightMocks.Spin(p, LightMocks.Turn); return new Vector3(LkHome.X + p.x, LkHome.Y + p.y, p.z); }
        static Vector3 BzIn(Vector3 w) => LightMocks.Spin(new Vector3(w.x - LkHome.X, w.y - LkHome.Y, w.z), -LightMocks.Turn);  // (back again)
        static Vector3 BzUpOf(Vector3 w) => new Vector3(w.x, w.y, Mathf.Max(0.6f, w.z));

        // ---- Wet solids ----
        /// Blood's colour on a face that way: dark away from the light, a wet glint where it mirrors it, red light through its rim.
        Color BzInk(Vector3 n, Rgba deep, Rgba core, float a, float wet = 0.95f)
        {
            if (pvGlowNow) return EfInk(core.WithAlpha(a));
            Vector3 l = EfToLight.normalized, v = pvFwd * -1f, h = (l + v).normalized; float w = Mathf.Max(0f, Vector3.Dot(n, l)), s = Mathf.Pow(Mathf.Max(0f, Vector3.Dot(n, h)), 15f), rim = Mathf.Pow(1f - Mathf.Clamp01(Vector3.Dot(n, v)), 3f);
            return EfInk(deep.Mix(core, Mathf.Clamp01(0.16f + 0.95f * w)).Mix(BzHot, 0.3f * rim).Mix(BzPale, Mathf.Clamp01(wet * s)).WithAlpha(a));
        }

        /// A wet tube along `at` (0 to 1), `rad` px thick there; `band` darkens it (scales, ribs).
        void BzTube(Func<float, Vector3> at, Func<float, float> rad, int n, int sides, Rgba deep, Rgba core, float a = 1f, float wet = 0.95f, Func<float, float> band = null, Func<float, float> bone = null)
        {
            var p = new Vector3[n + 1]; var r = new float[n + 1]; var x = new Vector3[n + 1]; var y = new Vector3[n + 1]; var col = new Rgba[n + 1]; var low = new Rgba[n + 1];
            for (int i = 0; i <= n; i++) { p[i] = BzW(at(i / (float)n)); r[i] = Mathf.Max(0.05f, rad(i / (float)n)); col[i] = band == null ? core : core.Mix(deep, band(i / (float)n)); low[i] = deep; if (bone != null) { float q = bone(i / (float)n); col[i] = col[i].Mix(BzBone, q); low[i] = deep.Mix(new Rgba(0.62f, 0.3f, 0.3f), q); } }
            bool own = EfOwn(Lk2(p[n / 2])); Vector3 was = Vector3.zero;
            for (int i = 0; i <= n; i++)
            {
                Vector3 d = p[Math.Min(n, i + 1)] - p[Math.Max(0, i - 1)]; d = d.sqrMagnitude < 1e-6f ? new Vector3(0f, 0f, 1f) : d.normalized;
                Vector3 q = i == 0 ? Vector3.Cross(d, Mathf.Abs(d.z) > 0.9f ? new Vector3(1f, 0f, 0f) : new Vector3(0f, 0f, 1f)) : was - d * Vector3.Dot(was, d); if (q.sqrMagnitude < 1e-6f) q = Vector3.Cross(d, new Vector3(0f, 1f, 0.1f));
                x[i] = was = q.normalized; y[i] = Vector3.Cross(d, x[i]);
            }
            var order = new int[n]; var far = new float[n]; for (int i = 0; i < n; i++) { order[i] = i; far[i] = -Vector3.Dot((p[i] + p[i + 1]) * 0.5f, pvFwd); } Array.Sort(far, order);
            foreach (int i in order)
            {
                if (p[i].z < -r[i] && p[i + 1].z < -r[i + 1]) continue; Vector3 m = (p[i] + p[i + 1]) * 0.5f; EfSliceAt(Lk2(m)); float tilt = (r[i] - r[i + 1]) / Mathf.Max(0.5f, (p[i + 1] - p[i]).magnitude); Vector3 ax = (p[i + 1] - p[i]).normalized;
                for (int j = 0; j < sides; j++)
                {
                    float g0 = MathX.Tau * j / sides, g1 = MathX.Tau * (j + 1) / sides, c0 = Mathf.Cos(g0), s0 = Mathf.Sin(g0), c1 = Mathf.Cos(g1), s1 = Mathf.Sin(g1);
                    Vector3 a0 = x[i] * c0 + y[i] * s0, a1 = x[i] * c1 + y[i] * s1, b0 = x[i + 1] * c0 + y[i + 1] * s0, b1 = x[i + 1] * c1 + y[i + 1] * s1;
                    if (Vector3.Dot(a0 + a1 + b0 + b1 + ax * (4f * tilt), m - pvCam) > 0f) continue; Vector3 t = ax * tilt;
                    EfQuadCam(EfCam(BzUpOf(p[i] + a0 * r[i])), EfCam(BzUpOf(p[i] + a1 * r[i])), EfCam(BzUpOf(p[i + 1] + b1 * r[i + 1])), EfCam(BzUpOf(p[i + 1] + b0 * r[i + 1])), BzInk((a0 + t).normalized, low[i], col[i], a, wet), BzInk((a1 + t).normalized, low[i], col[i], a, wet), BzInk((b1 + t).normalized, low[i + 1], col[i + 1], a, wet), BzInk((b0 + t).normalized, low[i + 1], col[i + 1], a, wet));
                }
            }
            EfOwnDone(own);
        }

        /// A blade between its back and its edge (0 to 1 along it), ridged, `thick` px at the ridge; the edge shines.
        void BzBlade(Func<float, Vector3> back, Func<float, Vector3> edge, Func<float, float> thick, int n, Rgba deep, Rgba core, float a = 1f, float line = 1.5f)
        {
            bool own = EfOwn(Lk2(BzW(back(0.5f)))); Vector3 was = new Vector3(0f, 0f, 1f);
            for (int i = 0; i < n; i++)
            {
                float u = i / (float)n, w = (i + 1f) / n; Vector3 b0 = BzW(back(u)), b1 = BzW(back(w)), e0 = BzW(edge(u)), e1 = BzW(edge(w)), c = Vector3.Cross(b1 - b0 + e1 - e0, e0 - b0 + e1 - b1); if (c.sqrMagnitude > 1e-4f) was = c.normalized; EfSliceAt(Lk2((b0 + e1) * 0.5f));
                if (Mathf.Max(b0.z, e0.z) < 0f && Mathf.Max(b1.z, e1.z) < 0f) continue;
                for (int s = -1; s <= 1; s += 2)
                {
                    Vector3 o = was * s; if (Vector3.Dot(o, (b0 + e1) * 0.5f - pvCam) > 0f) continue; Vector3 m0 = Vector3.Lerp(b0, e0, 0.4f) + o * (0.5f * thick(u)), m1 = Vector3.Lerp(b1, e1, 0.4f) + o * (0.5f * thick(w)), side = (e0 + e1 - b0 - b1).normalized;
                    Color back_ = BzInk((o - side * 0.75f).normalized, deep, core, a), mid = BzInk(o, deep, core, a), lip = BzInk((o + side * 0.55f).normalized, deep, core.Mix(BzHot, 0.55f), a), rim = EfInk((pvGlowNow ? BzGlowC : BzHot.Mix(BzPale, 0.35f)).WithAlpha(a));
                    EfQuadCam(EfCam(BzUpOf(b0)), EfCam(BzUpOf(b1)), EfCam(BzUpOf(m1)), EfCam(BzUpOf(m0)), back_, back_, mid, mid); EfQuadCam(EfCam(BzUpOf(m0)), EfCam(BzUpOf(m1)), EfCam(BzUpOf(e1)), EfCam(BzUpOf(e0)), lip, lip, rim, rim);
                }
                if (line > 0f && !pvGlowNow) EfBar(BzUpOf(e0), BzUpOf(e1), line, line, BzPale.WithAlpha(0.9f * a), BzPale.WithAlpha(0.9f * a));
            }
            EfOwnDone(own);
        }
        void BzPuff(Vector3 p, float r, Rgba c) { Vector3 w = BzUpOf(BzW(p)); EfPuff(Lk2(w), w.z, r, c); }
        void BzBall(Vector3 p, float r, Rgba c) { Vector3 w = BzUpOf(BzW(p)); EfBall(Lk2(w), w.z, r, c, 9); }
        void BzBar(Vector3 p, Vector3 q, float a, float b, Rgba c, Rgba d) { Vector3 w = BzUpOf(BzW(p)), z = BzUpOf(BzW(q)); bool own = EfOwn(Lk2((w + z) * 0.5f)); EfBar(w, z, a, b, c, d); EfOwnDone(own); }

        // ---- What it forges ----
        static Vector3 BzAround(Vector3 way) => new Vector3(way.y, -way.x, 0f).normalized;  // (the way a swing to the left goes)

        public void BzScythe(Vector3 h, Vector3 w, float k, bool glow)
        {
            if (k <= 0.02f) return; Vector3 side = BzAround(w), up = Vector3.Cross(side, w); if (up.z < 0f) up = up * -1f; float reach = 30f + 58f * k; Func<float, Vector3> shaft = u => h + w * Mathf.Lerp(-30f * k, reach, u) + side * (4f * Mathf.Sin(u * 6.3f) * k);
            Vector3 top = h + w * reach; float big = 78f * k; Func<float, Vector3> back = u => top + side * (big * Mathf.Sin(u * 1.75f) * 0.98f) + w * (12f * k - 34f * k * u * u - 4f * u) + up * (9f * Mathf.Sin(u * 2.4f)), edge = u => back(u) - w * (25f * k * Mathf.Pow(Mathf.Sin(MathX.Pi * Mathf.Clamp01(0.14f + 0.86f * u)), 0.7f)) - side * (3f * u);
            if (glow) { for (int i = 1; i < 6; i++) BzPuff(edge(i / 6f), 15f * k, BzGlowC.WithAlpha(0.22f)); return; }
            BzTube(shaft, u => 2.9f + 1.1f * Mathf.Sin(u * 21f) * 0.5f, 16, 7, BzDeep, BzMid.Mix(BzDeep, 0.3f)); BzBlade(back, edge, u => 8f * (1f - 0.8f * u), 14, BzDeep, BzMid);
            BzTube(u => top + side * (-22f * u * k) + w * (8f * u) + up * (3f * u), u => 5.5f * (1f - u) + 0.2f, 5, 6, BzDeep, BzMid); BzBall(top, 5.6f * k, BzMid); for (int i = 0; i < 4; i++) { float u = 0.2f + 0.2f * i; Vector3 q = back(u); BzTube(z => q + (w * 9f - side * 7f) * (z * k), z => 3f * (1f - z) + 0.1f, 3, 5, BzDeep, BzMid); }
        }

        public void BzTalons(Vector3 h, Vector3 w, int s, float k, bool glow)
        {
            if (k <= 0.02f) return; Vector3 side = Vector3.Cross(w, new Vector3(0f, 0f, 1f)); side = side.sqrMagnitude < 0.01f ? new Vector3(0f, 1f, 0f) : side.normalized; Vector3 up = Vector3.Cross(side, w);
            if (glow) { BzPuff(h + w * 18f, 17f * k, BzGlowC.WithAlpha(0.3f)); return; }
            for (int i = -1; i <= 1; i++) { int j = i; Func<float, Vector3> b = u => h + w * (4f + 41f * u * k) + side * (6.5f * j * (1f + 0.5f * u)) + up * (9f * Mathf.Sin(u * 2.6f) * k); BzBlade(b, u => b(u) - up * (8.5f * k * Mathf.Sin(MathX.Pi * Mathf.Clamp01(0.12f + 0.88f * u))), u => 4.4f * (1f - u), 8, BzDeep, BzMid, 1f, 1.1f); }
            BzBall(h + w * 3f, 6.5f * k, BzMid);
        }

        /// A toothed wheel of it standing on its edge, rolling the way `dir`.
        public void BzSaw(Vector3 p, Vector3 dir, float r, float spin, bool cuts, bool glow)
        {
            if (r < 1f) return; Vector3 up = new Vector3(0f, 0f, 1f), ax = new Vector3(-dir.y, dir.x, 0f); Vector3 c = BzW(p); if (Vector3.Dot(ax, c - pvCam) > 0f) ax = ax * -1f; EfBegin(Lk2(c), c.z);
            if (glow) { EfPuff(Lk2(c), c.z, r * 1.1f, BzGlowC.WithAlpha(0.28f)); EfEnd(); return; }
            const int teeth = 13, per = 5; int n = teeth * per; Func<float, Vector3> way = g => dir * Mathf.Cos(g) - up * Mathf.Sin(g); Func<int, float> rim = i => { float f = (i % per) / (float)per; return r * (0.8f + 0.24f * f * f); };
            EfSliceAt(Lk2(c)); Vector3 f0 = ax * 3.4f;
            for (int i = 0; i < n; i++)  // the tread, then the face
            {
                float g0 = spin + MathX.Tau * i / n, g1 = spin + MathX.Tau * (i + 1) / n; Vector3 d0 = way(g0), d1 = way(g1); float r0 = rim(i), r1 = (i + 1) % per == 0 ? r * 1.04f : rim(i + 1); Vector3 m = (d0 + d1).normalized; if (Vector3.Dot(m, c + m * r - pvCam) > 0f) continue;
                Color k = BzInk(m, BzDeep, BzMid, 1f); EfQuadCam(EfCam(BzUpOf(c + d0 * r0 - f0)), EfCam(BzUpOf(c + d1 * r1 - f0)), EfCam(BzUpOf(c + d1 * r1 + f0)), EfCam(BzUpOf(c + d0 * r0 + f0)), k, k, k, k);
            }
            for (int i = 0; i < n; i++)
            {
                float g0 = spin + MathX.Tau * i / n, g1 = spin + MathX.Tau * (i + 1) / n; Vector3 d0 = way(g0), d1 = way(g1); float r0 = rim(i), r1 = (i + 1) % per == 0 ? r * 1.04f : rim(i + 1); bool groove = (i / per) % 2 == 0;
                Rgba body = groove ? BzMid : BzMid.Mix(BzDeep, 0.35f); Color hub = BzInk((ax + d0 * 0.9f).normalized, BzDeep, BzMid.Mix(BzDeep, 0.5f), 1f), mid = BzInk((ax - d0 * 0.3f).normalized, BzDeep, body, 1f), tip = EfInk(BzHot.Mix(BzPale, 0.25f + 0.5f * ((i % per) / (float)per)));
                Vector3 h0 = c + f0 * 1.6f + d0 * (r * 0.2f), h1 = c + f0 * 1.6f + d1 * (r * 0.2f), m0 = c + f0 + d0 * (r * 0.72f), m1 = c + f0 + d1 * (r * 0.72f);
                EfQuadCam(EfCam(BzUpOf(h0)), EfCam(BzUpOf(h1)), EfCam(BzUpOf(m1)), EfCam(BzUpOf(m0)), hub, hub, mid, mid); EfQuadCam(EfCam(BzUpOf(m0)), EfCam(BzUpOf(m1)), EfCam(BzUpOf(c + d1 * r1 + f0 * 0.4f)), EfCam(BzUpOf(c + d0 * r0 + f0 * 0.4f)), mid, mid, tip, tip);
            }
            for (int i = 0; i < 3; i++) { float g = -spin * 0.35f + i * 2.1f; Vector3 q = c + f0 * 1.5f; for (int j = 0; j < 7; j++) EfBar(BzUpOf(q + way(g + 0.16f * j) * (r * 0.5f)), BzUpOf(q + way(g + 0.16f * (j + 1)) * (r * 0.5f)), 0.6f + 2.2f * j / 7f, 0.6f + 2.2f * (j + 1) / 7f, BzPale.WithAlpha(0.1f * j), BzPale.WithAlpha(0.1f * (j + 1))); }
            EfBall(Lk2(c + f0 * 2f), c.z, r * 0.2f, BzDeep.Mix(BzMid, 0.5f), 10);
            if (cuts) { Vector3 foot = new Vector3(c.x, c.y, 3f); for (int i = 0; i < 5; i++) { float j = BzRand((int)(spin * 7f) * 5 + i); EfBar(foot - dir * (4f + 5f * i), foot - dir * (20f + 20f * j) + up * (12f + 24f * BzRand((int)(spin * 7f) * 5 + i + 77)), 4f, 0.5f, BzMid, BzHot.WithAlpha(0.3f)); } }
            EfEnd();
        }

        public void BzThorn(Vector3 foot, Vector3 tip, float half, float k, bool glow)
        {
            if (k <= 0.02f) return; Vector3 d = tip - foot, o = new Vector3(d.x, d.y, 0f); Func<float, Vector3> at = u => foot + new Vector3(0f, 0f, d.z * u * k) + o * (u * u * k) - new Vector3(0f, 0f, 2f);
            if (glow) { BzPuff(at(0.8f), 9f, BzGlowC.WithAlpha(0.2f)); return; }
            BzTube(at, u => half * Mathf.Pow(1f - u, 0.75f) * (1f + 0.12f * Mathf.Sin(u * 19f)), 11, 8, BzDeep, BzMid, 1f, 1f, u => 0.85f * (1f - u) * (1f - u)); float s = foot.y > 0f ? 1f : -1f; for (int i = 0; i < 2; i++) { Vector3 q = at(0.3f + 0.26f * i); int j = i; BzTube(u => q + new Vector3(-5f + 10f * j, s * 8f, 11f) * (u * k), u => half * 0.42f * (1f - u) + 0.1f, 4, 5, BzDeep, BzMid); }
            BzBar(at(0.86f), at(1f), 1.5f, 0.3f, BzPale, BzPale);
        }

        /// The moon on a short haft: a crescent as tall as he is, its belly leading.
        public void BzMoonBlade(Vector3 h, Vector3 w, float k, bool glow)
        {
            if (k <= 0.02f) return; Vector3 lat = BzLat(LkT), lead = Vector3.Cross(lat, w).normalized, c = h + w * (34f + 36f * k); float r = 52f * k;
            Func<float, Vector3> edge = u => { float g = (u - 0.5f) * 3.9f; return c + lead * (r * Mathf.Cos(g)) + w * (r * 1.05f * Mathf.Sin(g)); }, back = u => { float g = (u - 0.5f) * 2f, f = 1.95f * g, j = Mathf.Cos(f); return c + lead * (r * (0.9f * j - 0.42f * (1f - g * g))) + w * (r * 1.05f * Mathf.Sin(f) * (1f - 0.1f * (1f - g * g))); };
            if (glow) { for (int i = 0; i <= 8; i++) BzPuff(edge(i / 8f), 20f * k, BzGlowC.WithAlpha(0.26f)); return; }
            BzTube(u => h + w * Mathf.Lerp(-26f, 40f + 26f * k, u), u => 3.4f, 9, 7, BzDeep, BzMid.Mix(BzDeep, 0.35f)); BzBlade(back, edge, u => 13f * Mathf.Sin(MathX.Pi * u) + 1f, 26, BzDeep, BzMid, 1f, 2f);
            for (int i = 0; i < 5; i++) { float u = 0.26f + 0.12f * i; Vector3 q = Vector3.Lerp(back(u), edge(u), 0.1f), v = (back(u) - edge(u)).normalized; BzTube(z => q + v * (12f * z * k), z => 3.6f * (1f - z) + 0.1f, 4, 5, BzDeep, BzMid); }
        }

        public void BzSabre(Vector3 h, Vector3 w, float s, float len, bool glow)
        {
            if (len <= 2f) return; Vector3 side = BzAround(w) * -s; Func<float, Vector3> b = u => h + w * (len * u) - side * (16f * u * u * len / 76f); if (glow) { BzPuff(b(0.6f), 20f, BzGlowC.WithAlpha(0.22f)); return; }
            BzBlade(b, u => b(u) + side * (12f * Mathf.Sin(MathX.Pi * Mathf.Clamp01(0.1f + 0.9f * u))), u => 6f * (1f - 0.8f * u), 10, BzDeep, BzMid);
        }

        /// A funnel of blood round him: ribbons wound up it, wider toward its top.
        public void BzTwister(Vector3 c, float t, float k, bool glow)
        {
            if (k <= 0.02f) return; if (glow) { BzPuff(c + new Vector3(0f, 0f, 40f), 70f, BzGlowC.WithAlpha(0.12f * k)); return; }
            EfBegin(Lk2(BzW(c)), 30f); const int R = 8, N = 34;
            for (int i = 0; i < R; i++)
            {
                float z0 = 4f + 12.5f * i, g0 = -t * (17f - 1.2f * i) + i * 2.3f, rr = (40f + 6.5f * i + 0.5f * i * i) * (0.55f + 0.45f * k), sweep = 3.3f + 1.4f * BzRand(i), tall = (15f + 1.6f * i) * k; Vector3 a0 = Vector3.zero, a1 = a0, a2 = a0; Color c0 = default(Color), c1 = c0, c2 = c0;
                for (int j = 0; j <= N; j++)
                {
                    float u = j / (float)N, g = g0 + sweep * u, r = rr + 4f * Mathf.Sin(3f * g + i), w = Mathf.Pow(Mathf.Sin(MathX.Pi * Mathf.Clamp01(0.03f + 0.94f * Mathf.Pow(u, 0.6f))), 0.7f), z = z0 + 16f * u + 2.5f * Mathf.Sin(5f * g + i * 2f); Vector3 o = new Vector3(Mathf.Cos(g), Mathf.Sin(g), 0f), m = BzW(c) + o * r; bool inner = Vector3.Dot(o, pvFwd) > 0f; Vector3 n = (o * (inner ? -1f : 1f) + new Vector3(0f, 0f, 0.35f + 0.25f * Mathf.Sin(9f * g))).normalized;
                    Vector3 b0 = EfCam(BzUpOf(m + new Vector3(0f, 0f, z))), b1 = EfCam(BzUpOf(m + o * (2f + 2.6f * w) + new Vector3(0f, 0f, z + tall * 0.62f * w))), b2 = EfCam(BzUpOf(m + o * (7f * w) + new Vector3(0f, 0f, z + tall * w)));
                    Color d0 = BzInk(n, BzDeep, BzMid.Mix(BzDeep, inner ? 0.7f : 0.45f), 0.15f * w), d1 = BzInk(n, BzDeep, BzMid.Mix(BzDeep, inner ? 0.45f : 0.1f), 0.92f * w * k), d2 = EfInk(BzHot.Mix(BzPale, 0.2f + 0.4f * (1f - u)).WithAlpha(0.95f * w * k));
                    if (j > 0) { EfSliceAt(Lk2(m)); EfQuadCam(a0, b0, b1, a1, c0, d0, d1, c1); EfQuadCam(a1, b1, b2, a2, c1, d1, d2, c2); } a0 = b0; a1 = b1; a2 = b2; c0 = d0; c1 = d1; c2 = d2;
                }
            }
            EfEnd();
        }

        public void BzSpear(Vector3 p, Vector3 d, float len, bool flies, bool glow)
        {
            if (len <= 1f) return; Vector3 side = Vector3.Cross(d, new Vector3(0f, 1f, 0f)); side = side.sqrMagnitude < 0.01f ? new Vector3(0f, 0f, 1f) : side.normalized; float k = len / 66f;
            if (glow) { BzPuff(p, flies ? 20f : 13f, BzGlowC.WithAlpha(0.34f * k)); if (flies) BzBar(p, p - d * 110f, 16f, 2f, BzGlowC.WithAlpha(0.35f), BzGlowC.WithAlpha(0f)); return; }
            if (flies) for (int i = -1; i <= 1; i++) BzBar(p + side * (4f * i) - d * 10f, p + side * (7f * i) - d * (96f + 20f * Mathf.Abs(i)), 4f, 0.4f, BzMid.WithAlpha(0.9f), BzHot.WithAlpha(0f));
            BzTube(u => p - d * (len * (1f - u)), u => 1f + 2.4f * u, 7, 6, BzDeep, BzMid); for (int s = -1; s <= 1; s += 2) { int j = s; BzBlade(u => p + d * (22f * k * u - 4f), u => p + d * (22f * k * u - 4f - 7f * (1f - u)) + side * (j * 8f * k * Mathf.Sin(MathX.Pi * Mathf.Clamp01(0.25f + 0.75f * u))), u => 4f, 6, BzDeep, BzMid, 1f, 1f); }
        }

        // ---- The Alts ----
        public void BzWyrm(Curve way, float head, float len, float r, float jaw, float t, bool glow)
        {
            Func<float, Vector3> at = u => { float s = head - len * (1f - u); Vector3 p = way.At(s); return p + new Vector3(0f, 7f * Mathf.Sin(s * 0.035f - t * 9f) * (1f - u * 0.8f), 0f); };
            Vector3 h = at(1f), d = (way.At(head + 4f) - way.At(head - 8f)).normalized, lat = new Vector3(0f, 1f, 0f), up = Vector3.Cross(lat, d).normalized * -1f; if (Vector3.Dot(up, Vector3.Cross(new Vector3(0f, 1f, 0f), d)) > 0f) up = up * -1f; up = new Vector3(-d.z, 0f, d.x).normalized;
            if (glow) { if (h.z > 4f) { BzPuff(h, r * 2.6f, BzGlowC.WithAlpha(0.3f)); for (int s = -1; s <= 1; s += 2) BzPuff(h + d * 7f + up * 11f + lat * (s * 9f), 7f, new Rgba(1f, 0.75f, 0.35f, 0.9f)); } for (int i = 1; i < 6; i++) { var q = at(i / 6f); if (q.z > 4f) BzPuff(q, r * 1.7f, BzGlowC.WithAlpha(0.12f)); } return; }
            BzTube(at, u => r * (0.24f + 0.76f * Mathf.Pow(Mathf.Clamp01(u * 1.35f), 0.7f)) * (1f - 0.16f * BzS(u, 0.86f, 1f)) * (1f + 0.07f * Mathf.Sin(u * 130f)), 64, 11, BzDeep, BzMid, 1f, 1f, u => 0.32f * (0.5f + 0.5f * Mathf.Sin(u * 130f)));
            for (int i = 0; i < 17; i++)  // the fins down its back
            {
                float u = 0.12f + 0.05f * i; Vector3 p = at(u), g = (at(u + 0.01f) - at(u - 0.01f)).normalized, o = new Vector3(-g.z, 0f, g.x).normalized; float w = r * (0.24f + 0.76f * Mathf.Pow(Mathf.Clamp01(u * 1.35f), 0.7f)); if (p.z < 0f) continue;
                BzBlade(z => p + o * (w * 0.8f) + g * (9f - 9f * z) + o * (15f * z * (0.5f + u)) - g * (16f * z * z), z => p + o * (w * 0.8f) - g * 9f * (1f - z) + o * (15f * z * (0.5f + u)) - g * (16f * z * z + 4f), z => 3f * (1f - z), 3, BzDeep, BzMid, 1f, 0.9f);
            }
            if (h.z < -6f) return; float hi = 30f * jaw * Mathf.Deg2Rad, lo = -46f * jaw * Mathf.Deg2Rad; Vector3 dU = d * Mathf.Cos(hi) + up * Mathf.Sin(hi), nU = up * Mathf.Cos(hi) - d * Mathf.Sin(hi), dL = d * Mathf.Cos(lo) + up * Mathf.Sin(lo), nL = up * Mathf.Cos(lo) - d * Mathf.Sin(lo), root = h - d * 7f;
            BzTube(u => root + dL * (r * 2.5f * u) - up * (4f * (1f - u)), u => r * (0.74f - 0.5f * u * u), 8, 9, BzDeep, BzMid); for (int i = 0; i < 4; i++) for (int s = -1; s <= 1; s += 2) { Vector3 q = root + dL * (r * (0.9f + 0.45f * i)) + lat * (s * r * (0.6f - 0.09f * i)) + nL * (r * 0.3f); BzTooth(q, q + nL * (8f + 1.5f * i) + dL * 1f, 2.1f); }
            if (jaw > 0.2f) BzTube(u => root + d * (r * 2f * u) + up * (1.5f - 3f * u * jaw), u => r * (0.5f - 0.3f * u), 5, 7, BzDeep.Mix(BzBlack, 0.4f), BzDeep); 
            BzTube(u => root + dU * (r * 2.95f * u) + up * (4f * (1f - u)) + nU * (3f * Mathf.Sin(u * 3.1f)), u => r * (1.05f - 0.62f * u), 10, 10, BzDeep, BzMid); for (int i = 0; i < 5; i++) for (int s = -1; s <= 1; s += 2) { Vector3 q = root + dU * (r * (0.9f + 0.47f * i)) + lat * (s * r * (0.72f - 0.11f * i)) - nU * (r * 0.35f); BzTooth(q, q - nU * (i == 4 ? 15f : 9f) + dU * 1f, i == 4 ? 2.9f : 2.3f); }
            for (int s = -1; s <= 1; s += 2) { int j = s; for (int i = 0; i < 3; i++) { int k = i; Vector3 q = root + up * (r * (0.75f - 0.35f * i)) + lat * (s * r * (0.45f + 0.28f * i)); BzTube(u => q - d * (r * (2.3f - 0.4f * k) * u) + up * (r * (0.9f - 0.5f * k) * u * u) + lat * (j * r * 0.8f * u), u => (4.6f - 0.7f * k) * (1f - u) + 0.2f, 7, 6, BzDeep, BzMid.Mix(BzPale, 0.12f)); } BzBall(root + dU * (r * 0.95f) + nU * (r * 0.66f) + lat * (s * r * 0.66f), 3.4f, new Rgba(1f, 0.85f, 0.45f)); }
        }
        void BzTooth(Vector3 foot, Vector3 tip, float half) { Vector3 a = BzW(foot), b = BzW(tip); if (a.z < 1f) return; EfCrystal(BzUpOf(a), BzUpOf(b), half, new Rgba(0.95f, 0.5f, 0.48f), BzBone, 0.3f, 1f, 0.5f, 5); }

        public void BzVein(Vector3 a, Vector3 b, float u1, float u2, float t, int seed, bool glow)
        {
            if (u1 <= 0.02f || u2 >= 0.98f) return; Vector3 m = (a + b) * 0.5f + new Vector3(0f, 26f * (BzRand(seed) - 0.5f) * 2f, 34f + 16f * BzRand(seed + 9)); Func<float, Vector3> q = s => a * ((1f - s) * (1f - s)) + m * (2f * s * (1f - s)) + b * (s * s), at = u => { float s = Mathf.Lerp(u2, u1, u), e = Mathf.Sin(MathX.Pi * s); return q(s) + new Vector3(0f, 3.5f * Mathf.Sin(s * 17f - t * 12f + seed), 3.5f * Mathf.Cos(s * 17f - t * 12f + seed)) * e; };
            if (glow) { BzPuff(at(0.5f), 14f, BzGlowC.WithAlpha(0.12f)); return; }
            BzTube(at, u => { float s = Mathf.Repeat(u * 3f - t * 3.4f + seed * 0.37f, 1f); return 1.9f + 3.1f * Mathf.Exp(-60f * (s - 0.5f) * (s - 0.5f)) + 2f * Mathf.Pow(1f - u, 8f); }, 34, 6, BzDeep, BzMid, 1f); int k = seed; for (int i = 0; i < 2; i++) { int j = i; BzTube(u => at(u) + new Vector3(0f, 5f * Mathf.Sin(u * 15f + j * 3f + t * 8f), 5f * Mathf.Cos(u * 15f + j * 3f + t * 8f)) * Mathf.Sin(MathX.Pi * u), u => 0.95f, 26, 4, BzDeep, BzHot, 1f); }
        }

        public void BzHeart(Vector3 c, float r, float t, bool glow)
        {
            if (r < 1f) return; if (glow) { BzPuff(c, r * 1.9f, BzGlowC.WithAlpha(0.18f)); return; }
            Vector3 o = BzW(c); EfBegin(Lk2(o), o.z); EfSliceAt(Lk2(o)); const int A = 18, B = 11; float tilt = 0.32f;
            BzTube(u => c + new Vector3(r * (-0.1f + 0.95f * u * u), -7f, r * (0.3f + 1.5f * Mathf.Sin(u * 2.1f))), u => r * 0.24f * (1f - 0.35f * u), 12, 9, BzDeep, BzMid); BzTube(u => c + new Vector3(r * (-0.35f - 0.55f * u), -7f, r * (0.35f + 0.95f * u)), u => r * 0.2f * (1f - 0.3f * u), 6, 8, BzDeep, BzMid.Mix(BzDeep, 0.35f));
            for (int k = 0; k < 3; k++) { int q = k; BzTube(u => c + new Vector3(r * (0.12f + 0.24f * q + 0.1f * u), -7f, r * (1.35f - 0.14f * q + 0.5f * u)), u => r * 0.085f, 4, 6, BzDeep, BzMid); } EfSliceAt(Lk2(o) + new V2(0f, 9f));
            Func<int, int, Vector3> n = (i, j) => { float a = MathX.Tau * i / A, b = MathX.Pi * j / B; return new Vector3(Mathf.Sin(b) * Mathf.Cos(a), Mathf.Sin(b) * Mathf.Sin(a), Mathf.Cos(b)); };
            Func<Vector3, Vector3> at = v => { float low = Mathf.Clamp01(0.5f - 0.5f * v.z), x = v.x * (1.12f - 0.5f * low * low), y = v.y * (0.86f - 0.3f * low * low), z = v.z * 1.02f + 0.42f * Mathf.Abs(v.x) * Mathf.Clamp01(v.z + 0.35f) - 0.16f * low * low; return o + new Vector3(x * Mathf.Cos(tilt) + z * Mathf.Sin(tilt) * -0.5f, y, z * Mathf.Cos(tilt) + x * Mathf.Sin(tilt) * 0.5f) * r; };
            for (int j = 0; j < B; j++) for (int i = 0; i < A; i++) { Vector3 a = n(i, j), b = n(i + 1, j), d = n(i + 1, j + 1), e = n(i, j + 1); if (Vector3.Dot(a + b + d + e, o - pvCam) > 0f) continue; Func<Vector3, Color> ink = v => BzInk(v, BzDeep, BzMid.Mix(BzDeep, 0.12f + 0.45f * BzS(v.z, 0.1f, -1f)), 1f, 1f); EfQuadCam(EfCam(at(a)), EfCam(at(b)), EfCam(at(d)), EfCam(at(e)), ink(a), ink(b), ink(d), ink(e)); }
            EfSliceAt(Lk2(o) + new V2(0f, 30f)); foreach (var w in new[] { new Vector3(0.1f, 1.1f, -0.25f), new Vector3(-0.75f, 0.8f, 0.5f), new Vector3(0.9f, 0.55f, -0.5f), new Vector3(-0.2f, 0.9f, -0.8f) })  // the vessels over it
            {
                Vector3 was = Vector3.zero; for (int k = 0; k <= 9; k++) { float u = k / 9f, b = Mathf.Lerp(0.5f, 2.45f, u), a = MathX.Pi * 0.5f - (w.x * (0.35f + 0.8f * u) + w.z * 0.35f * Mathf.Sin(u * 7f + w.y * 9f)); Vector3 q = at(new Vector3(Mathf.Sin(b) * Mathf.Cos(a), Mathf.Sin(b) * Mathf.Sin(a), Mathf.Cos(b)) * 1.02f); if (k > 0) { float h = r * 0.1f * (1f - 0.8f * u); EfBar(was, q, h * 1.7f, h * 1.6f, BzDeep, BzDeep); EfBar(was + new Vector3(0f, 1f, 0.5f), q + new Vector3(0f, 1f, 0.5f), h, h * 0.9f, BzHot, BzHot); } was = q; }
            }
            EfEnd();
        }

        public void BzBurstThorns(Vector3 c, float len, int seed, bool glow)
        {
            if (len < 1f) return; if (glow) { BzPuff(c, 22f, BzGlowC.WithAlpha(0.3f)); return; }
            for (int i = 0; i < 11; i++) { float g = i * 2.4f + seed, z = -0.15f + 1.1f * ((i + 0.5f) / 11f), h = Mathf.Sqrt(Mathf.Max(0.05f, 1f - z * z)), l = len * (0.7f + 0.55f * BzRand(seed * 31 + i)); Vector3 d = new Vector3(Mathf.Cos(g) * h, Mathf.Sin(g) * h, z); BzTube(u => c + d * (l * u) + new Vector3(0f, 0f, -5f * u * u), u => 4.9f * Mathf.Pow(1f - u, 0.8f) + 0.1f, 6, 6, BzDeep, BzMid, 1f, 1f); BzBar(c + d * (l * 0.82f) - new Vector3(0f, 0f, 3.4f), c + d * l - new Vector3(0f, 0f, 5f), 1.4f, 0.3f, BzPale, BzPale); }
        }

        /// A ring of fangs out of the floor round `c`, `shut` (0 to 1) over what stands in it.
        public void BzMaw(Vector3 c, float r, float h, Func<float, float> grow, float shut, float t, bool glow)
        {
            const int N = 18; if (glow) { for (int i = 0; i < 9; i++) { float g = MathX.Tau * i / 9f; BzPuff(c + new Vector3(Mathf.Cos(g) * r, Mathf.Sin(g) * r, 8f), 24f * grow(0.5f), BzGlowC.WithAlpha(0.2f)); } return; }
            float gum = Mathf.Clamp01(grow(0f)); BzTube(u => { float g = MathX.Tau * u; float q = r + 5f + 4f * Mathf.Sin(9f * g + t * 5f); return c + new Vector3(Mathf.Cos(g) * q, Mathf.Sin(g) * q, 3f + 2f * Mathf.Sin(7f * g - t * 4f)); }, u => (9f + 2f * Mathf.Sin(u * 56f)) * gum, 48, 7, BzDeep, BzMid.Mix(BzDeep, 0.25f));
            for (int i = 0; i < N; i++)
            {
                float f = i / (float)N, g = MathX.Tau * (f + 0.01f), k = grow(Mathf.Abs(2f * f - 1f)); if (k <= 0.02f) continue; bool big = i % 2 == 0; float hi = h * (big ? 1f : 0.66f) * (0.92f + 0.16f * BzRand(i + 400)) * k, lean = (-0.28f + 1.5f * shut) * (big ? 1f : 0.86f); Vector3 o = new Vector3(Mathf.Cos(g), Mathf.Sin(g), 0f), foot = c + o * (r + (big ? 2f : -5f)) - new Vector3(0f, 0f, 4f);
                Func<float, Vector3> at = u => { float a = lean * (0.28f + 0.72f * u); return foot - o * (Mathf.Sin(a) * hi * u) + new Vector3(0f, 0f, Mathf.Cos(a) * hi * u); }; float w = big ? 12.5f : 8.5f;
                BzTube(at, u => w * Mathf.Min(1f, k) * Mathf.Pow(1f - u, 0.66f) + 0.15f, 14, 8, BzDeep, BzMid, 1f, 1f, u => 0.6f * (1f - u) * (1f - u), u => BzS(u, 0.4f, 0.82f));
            }
        }

        /// A wall of it curling over ahead, its ends swept back; `curl` 0: a swell, 1: about to fall.
        public void BzTide(Vector3 c, float high, float wide, float curl, float t, bool glow)
        {
            if (high < 2f || wide < 4f) return; Func<float, float> tall = y => Mathf.Sqrt(Mathf.Max(0.02f, 1f - 0.995f * y * y)) * (1f + 0.06f * Mathf.Sin(5f * y + t * 6f)); Func<float, float, Vector3> at = (y, v) =>
            {
                float h = high * tall(y), x0 = -34f * y * y, x, z; if (v < 0.55f) { float u = v / 0.55f; x = Mathf.Lerp(-78f * Mathf.Min(1f, 1.15f * tall(y)), -2f, u); z = h * u * u * (1.9f - 0.9f * u); } else { float u = (v - 0.55f) / 0.45f, g = u * (1.1f + 1.5f * curl); x = -2f + 0.42f * h * Mathf.Sin(g); z = h * (1f - 0.42f * (1f - Mathf.Cos(g))) + 0.05f * h * Mathf.Sin(g); }
                return c + new Vector3(x0 + x, y * wide, z);
            };
            if (glow) { for (int i = -2; i <= 2; i++) BzPuff(at(i * 0.36f, 0.9f), 26f, BzGlowC.WithAlpha(0.16f)); return; }
            const int Y = 26, X = 14; Vector3 o = BzW(c); EfBegin(Lk2(o), 10f);
            for (int i = 0; i < Y; i++)
            {
                float y0 = -1f + 2f * i / Y, y1 = -1f + 2f * (i + 1) / Y; var quads = new List<KeyValuePair<float, int>>(); for (int j = 0; j < X; j++) quads.Add(new KeyValuePair<float, int>(-Vector3.Dot(at((y0 + y1) / 2f, (j + 0.5f) / X), pvFwd), j)); quads.Sort((a, b) => a.Key.CompareTo(b.Key));
                foreach (var q in quads)  // (the front of it, under the curl, comes before its near end)
                {
                    int j = q.Value; float v0 = j / (float)X, v1 = (j + 1f) / X; Vector3 a = BzW(at(y0, v0)), b = BzW(at(y1, v0)), d = BzW(at(y1, v1)), e = BzW(at(y0, v1)), n = Vector3.Cross(b - a, e - a).normalized; if (n.sqrMagnitude < 0.5f) continue; bool inside = false; if (Vector3.Dot(n, a - pvCam) > 0f) n = n * -1f; EfSliceAt(Lk2((a + d) * 0.5f)); if (inside) continue;
                    Func<float, float, Color> ink = (y, v) => { float yy = Mathf.Clamp(y, -0.96f, 0.96f), vv = Mathf.Clamp(v, 0.02f, 0.98f); Vector3 f = n, sm = Vector3.Cross(at(yy + 0.03f, vv) - at(yy - 0.03f, vv), at(yy, vv + 0.02f) - at(yy, vv - 0.02f)).normalized; if (Vector3.Dot(sm, f) < 0f) sm = sm * -1f; if (sm.sqrMagnitude > 0.5f) f = (sm * 2f + f * 0.4f).normalized; float s = Mathf.Sin(y * 31f + 2.2f * Mathf.Sin(v * 7f + t * 9f) + v * 5f - t * 7f); Rgba k = BzMid.Mix(BzDeep, 0.2f + 0.14f * s + 0.35f * BzS(v, 0.6f, 0f)).Mix(BzHot, 0.6f * BzS(v, 0.72f, 1f)); Vector3 m = (f + new Vector3(0.12f * s, 0.2f * s, 0f)).normalized; return BzInk(m, BzDeep, k, 1f, 0.8f); };
                    EfQuadCam(EfCam(BzUpOf(a)), EfCam(BzUpOf(b)), EfCam(BzUpOf(d)), EfCam(BzUpOf(e)), ink(y0, v0), ink(y1, v0), ink(y1, v1), ink(y0, v1));
                }
                EfSliceAt(Lk2(BzW(at(y0, 1f)))); for (int k = 0; k < 5; k++) { int s = i * 5 + k; float y = y0 + (y1 - y0) * (k / 5f); Vector3 p = at(y, k < 3 ? 1f : 0.82f + 0.1f * BzRand(s + 7)) + new Vector3(3f * Mathf.Sin(t * 23f + s), 0f, 2.5f * Mathf.Sin(t * 19f + s * 2f)); float w = (1.8f + 3f * BzRand(s + 50) * BzRand(s + 51)) * tall(y); BzBall(p, w, BzHot.Mix(BzPale, 0.25f + 0.5f * BzRand(s + 90))); if (s % 4 == 0) BzTube(u => p + new Vector3(11f * u, 0f, -16f * u * u + 3f * u), u => w * 0.75f * (1f - u) + 0.3f, 4, 5, BzDeep, BzMid); }
            }
            EfEnd();
        }

        // ---- Blood in the air ----
        /// What a blade leaves behind it: strands of a torn sheet between `near` and `far`, over the last `life` s.
        public void BzSheet(Func<float, Vector3> near, Func<float, Vector3> far, float a, float b, float life, bool glow)
        {
            float t1 = Mathf.Min(b, LkT), t0 = Mathf.Max(a, LkT - life); if (t1 - t0 < 0.002f) return; const int N = 20, K = 9; var c = (near(t1) + far(t1)) * 0.5f; var o = BzW(c); EfBegin(Lk2(o), o.z);
            var p = new Vector3[N + 1, K + 1]; var q = new Color[N + 1, K + 1]; 
            for (int i = 0; i <= N; i++)
            {
                float t = Mathf.Lerp(t0, t1, i / (float)N), age = (LkT - t) / life; Vector3 n = near(t), f = far(t);
                for (int k = 0; k <= K; k++)
                {
                    float w = k / (float)K, last = Mathf.Lerp(0.5f, 1f, Mathf.Max(w * w, BzRand(k * 7 + (int)(a * 31f)))), u = Mathf.Clamp01(1f - age / last), e = k == K ? 1f : 0f; Vector3 m = Vector3.Lerp(n, f, w); m.z -= 16f * age * age; p[i, k] = EfCam(BzUpOf(BzW(m)));
                    Rgba col = BzDeep.Mix(BzMid, 0.25f + 0.75f * w).Mix(BzHot, 0.75f * u * u * w).Mix(BzPale, 0.75f * u * u * u * (w > 0.85f ? 1f : 0.15f)); q[i, k] = EfInk(glow ? BzGlowC.WithAlpha(0.2f * u * w) : col.WithAlpha(Mathf.Min(0.95f, 1.5f * u) * (0.35f + 0.65f * w)));
                }
            }
            for (int i = 0; i < N; i++) { float t = Mathf.Lerp(t0, t1, (i + 0.5f) / N); EfSliceAt(Lk2(BzW(Vector3.Lerp(near(t), far(t), 0.7f)))); for (int k = 0; k < K; k++) EfQuadCam(p[i, k], p[i, k + 1], p[i + 1, k + 1], p[i + 1, k], q[i, k], q[i, k + 1], q[i + 1, k + 1], q[i + 1, k]); }
            EfEnd();
        }

        /// A wound left in the air from `p` to `q` at `from`; it bursts at `pop`.
        public void BzGash(Vector3 p, Vector3 q, float w, float from, float pop, bool glow)
        {
            float t = LkT; if (t < from || t > pop + 0.07f) return; float u1 = BzS(t, from, from + 0.07f), out_ = Mathf.Clamp01((t - pop) / 0.07f), k = (1f + 1.6f * out_) * (1f - out_ * out_) * (0.8f + 0.2f * Mathf.Sin(t * 60f + w) * BzS(t, pop - 0.16f, pop)) * (0.75f + 0.25f * BzS(t, pop - 0.12f, pop)); Vector3 bow = new Vector3(13f, 0f, 9f);
            Func<float, Vector3> at = u => Vector3.Lerp(p, q, u * u1) + bow * (4f * u * u1 * (1f - u * u1)); if (glow) { for (int i = 1; i < 6; i++) BzPuff(at(i / 6f), w * 1.1f, BzGlowC.WithAlpha(0.22f * k)); return; }
            BzTube(at, u => 0.5f * w * k * Mathf.Pow(Mathf.Sin(MathX.Pi * Mathf.Clamp01(0.02f + 0.96f * u)), 0.8f) + 0.1f, 20, 7, BzDeep, BzMid, 1f, 1f); for (int i = 2; i < 17; i++) BzBar(at(i / 20f) + new Vector3(0f, 0f, w * 0.2f * k), at((i + 1) / 20f) + new Vector3(0f, 0f, w * 0.2f * k), 1.4f * k, 1.4f * k, BzPale.WithAlpha(0.8f), BzPale.WithAlpha(0.8f));
        }

        public void BzFlash(Vector3 p, float r, float t, bool glow)
        {
            float a = LkAge(t); if (a < 0f || a > 0.16f) return; float u = a / 0.16f, k = 1f - u; Vector3 w = BzUpOf(BzW(p)); EfBegin(Lk2(w), w.z); if (glow) EfPuff(Lk2(w), w.z, r * (0.6f + 0.5f * u), BzGlowC.WithAlpha(0.7f * k)); else { if (u < 0.5f) EfPuff(Lk2(w), w.z, r * 0.42f * (1f - u), BzPale.WithAlpha(0.9f * k)); for (int i = 0; i < 9; i++) { float g = i * 2.4f + t * 7f, l = r * (0.5f + 0.6f * BzRand(i + (int)(t * 91f))); Vector3 d = new Vector3(Mathf.Cos(g), 0.5f * Mathf.Sin(g), 0.8f * Mathf.Sin(g)); EfBar(w + d * (l * (0.25f + 0.6f * u)), BzUpOf(w + d * (l * (0.7f + 0.6f * u))), 5f * k, 0.5f, BzPale.WithAlpha(k), BzHot.WithAlpha(0f)); } } EfEnd();
        }

        /// The crown a drop makes, as big as it says.
        public void BzCrown(Vector3 c, float r, float h, float t, bool glow)
        {
            float a = LkT - t; if (a < 0f || a > 0.52f) return; float u = a / 0.52f, hi = h * Mathf.Sin(MathX.Pi * Mathf.Pow(u, 0.55f)), rr = r * (0.45f + 0.75f * KnUp(u)); if (glow) { BzPuff(c + new Vector3(0f, 0f, hi * 0.4f), r, BzGlowC.WithAlpha(0.25f * (1f - u))); return; } int N = r > 40f ? 18 : 12, sd = (int)(t * 311f) + (int)(c.y * 3f);
            Vector3 o = BzW(c); EfBegin(Lk2(o), 6f); const int per = 4; int n = N * per; Func<int, float> top = i => { int s = (i / per) % N; float f = (i % per) / (float)per, j = 0.55f + 0.45f * BzRand(sd + s), j2 = 0.55f + 0.45f * BzRand(sd + (s + 1) % N); return Mathf.Lerp(j, j2, f) * (0.42f + 0.3f * Mathf.Abs(2f * f - 1f)); }; Func<int, float, Vector3> at = (i, v) => { float g = MathX.Tau * i / n, z = hi * top(i) * v; return o + new Vector3(Mathf.Cos(g) * (rr + 0.34f * z * v), Mathf.Sin(g) * (rr + 0.34f * z * v), z); };
            for (int i = 0; i < n; i++) { float g = MathX.Tau * (i + 0.5f) / n; Vector3 d = new Vector3(Mathf.Cos(g), Mathf.Sin(g), 0.25f).normalized; bool inner = Vector3.Dot(d, pvFwd) > 0f; if (inner) d = d * -1f; EfSliceAt(Lk2(o + d * (inner ? -rr : rr))); Color lo = BzInk((d + new Vector3(0f, 0f, 0.5f)).normalized, BzDeep, BzMid.Mix(BzDeep, inner ? 0.6f : 0.3f), 1f), up = BzInk((d + new Vector3(0f, 0f, 0.2f)).normalized, BzDeep, BzMid.Mix(BzHot, 0.35f), 1f); EfQuadCam(EfCam(at(i, 0f)), EfCam(at(i + 1, 0f)), EfCam(at(i + 1, 1f)), EfCam(at(i, 1f)), lo, lo, up, up); }
            for (int s = 0; s < N; s++) { int i = s * per; Vector3 f = BzIn(at(i, 1f)); float g = MathX.Tau * s / N, j = BzRand(sd + s), l = hi * (0.35f + 0.55f * j); Vector3 d = LightMocks.Spin(new Vector3(Mathf.Cos(g) * 0.5f, Mathf.Sin(g) * 0.5f, 1f), -LightMocks.Turn); float w = 2.2f + 0.05f * r; BzTube(v => f - d * 3f + d * (l * v), v => w * (1f - 0.72f * v), 5, 6, BzDeep, BzMid); BzBall(f + d * (l + 3f), w * (0.42f + 0.5f * j), BzMid); }
            EfEnd();
        }

        public void BzRipple(Vector3 c, float r, float t, bool glow)
        {
            float a = LkAge(t); if (a < 0f || a > 0.42f) return; float u = a / 0.42f, k = 1f - u; V2 o = Lk2(BzW(c)); EfBegin(o, 4f); if (glow) EfWave(o, r * KnUp(u), 20f * k, BzGlowC.WithAlpha(0.35f * k)); else { EfWave(o, r * 1.02f * KnUp(u), 24f * k + 2f, BzMid.WithAlpha(0.95f * k)); EfWave(o, r * KnUp(u), 9f * k + 1f, BzPale.WithAlpha(0.9f * k)); } EfEnd();
        }

        /// A sheet of it thrown up off the floor.
        public void BzGeyser(Vector3 p, Vector3 lean, float h, float w, float t, float life, bool glow)
        {
            float a = LkT - t; if (a < 0f || a > life) return; float u = a / life, up = h * Mathf.Sin(MathX.Pi * Mathf.Pow(u, 0.5f)); if (up < 1f) return; if (glow) { BzPuff(p + new Vector3(0f, 0f, up * 0.5f), 12f, BzGlowC.WithAlpha(0.14f)); return; }
            Func<float, Vector3> at = v => p + lean * (v * v * (0.5f + u)) + new Vector3(0f, 0f, up * v - 3f); BzTube(at, v => w * (1f - 0.8f * v) * (1f - 0.5f * u) * (1f + 0.25f * Mathf.Sin(v * 13f + t * 50f - a * 30f)), 9, 7, BzDeep, BzMid, 1f, 1f); BzBall(at(1f) + lean * 0.1f + new Vector3(0f, 0f, 6f), w * 0.24f, BzMid); BzBall(at(1f) + lean * 0.22f + new Vector3(0f, 0f, 13f), w * 0.16f, BzHot);
        }

        /// Blood drawn in to `c` from all round.
        public void BzDraw(Vector3 c, float r, float u, bool glow)
        {
            if (glow) { BzPuff(c, 22f * u, BzGlowC.WithAlpha(0.35f * u)); return; }
            for (int i = 0; i < 16; i++) { float v = Mathf.Repeat(u * 2.1f + BzRand(i + 7), 1f); if (v > 1f - 0.25f * (1f - u) && u > 0.8f) continue; float g0 = i * 2.4f, far = r * (1f - v); Func<float, Vector3> at = z => { float w = Mathf.Clamp01(v - 0.16f * z), g = g0 + 2.4f * w, q = r * (1f - w); return c + new Vector3(Mathf.Cos(g) * q, Mathf.Sin(g) * q * 0.7f, (BzRand(i + 31) - 0.5f) * 1.5f * q); }; if (c.z + 0f < 0f || far < 2f) continue; BzTube(at, z => 2.9f * Mathf.Sin(MathX.Pi * Mathf.Clamp01(v + 0.1f)) * (1f - z) + 0.1f, 6, 5, BzDeep, BzMid); }
        }

        /// A gob of it home to him, and what it gives when it gets there.
        public void BzHome(Vector3 from, Func<float, Vector3> to, float a, float b, int seed, bool glow)
        {
            float t = LkT; if (t < a) return; if (t < b)
            {
                float u = (t - a) / (b - a); Vector3 e = to(t), m = (from + e) * 0.5f + new Vector3(0f, 90f * (BzRand(seed + 3) - 0.5f), 62f + 30f * BzRand(seed + 5)); Func<float, Vector3> at = s => from * ((1f - s) * (1f - s)) + m * (2f * s * (1f - s)) + e * (s * s); float h = u * u * (1.6f - 0.6f * u), l = Mathf.Max(0f, h - 0.3f * Mathf.Min(1f, 3f * u));
                if (glow) { BzPuff(at(h), 15f, BzGlowC.WithAlpha(0.5f)); return; } BzTube(z => at(Mathf.Lerp(l, h, z)), z => 0.3f + 5.6f * Mathf.Pow(z, 1.4f) * (1f + 0.15f * Mathf.Sin(z * 20f - t * 30f)), 16, 7, BzDeep, BzMid, 1f, 1f); BzBall(at(h), 6.2f, BzHot); return;
            }
            float v = (t - b) / 0.26f; if (v > 1f) return; Vector3 w = BzW(to(t)); EfBegin(Lk2(w), w.z); if (glow) EfPuff(Lk2(w), w.z, 30f, BzGlowC.WithAlpha(0.4f * (1f - v))); else { Vector3 f = w; f.z = 6f + 46f * v; EfHoop(Lk2(f), f.z, 24f + 3f * seed % 5, 3.6f * (1f - v), BzHot.Mix(BzPale, 0.4f).WithAlpha(1f - v), 26); for (int i = 0; i < 5; i++) { float g = i * 1.26f + seed; EfBar(w + new Vector3(Mathf.Cos(g) * 20f, Mathf.Sin(g) * 20f, -20f + 44f * v), w + new Vector3(Mathf.Cos(g) * 20f, Mathf.Sin(g) * 20f, -6f + 50f * v), 2.4f * (1f - v), 0.4f, BzPale.WithAlpha(1f - v), BzHot.WithAlpha(0f)); } } EfEnd();
        }

        public void BzDrops(BzDrop[] all, bool glow)
        {
            if (glow) return; EfAir(20f);
            foreach (var d in all) { float a = LkT - d.T; if (a < 0f || a >= d.Land || a > 1.3f) continue; Vector3 p = BzUpOf(BzW(d.At(a))), q = BzUpOf(BzW(d.At(Mathf.Max(0f, a - 0.05f)))); if ((p - q).magnitude > d.Size * 1.6f) EfBar(p, q, d.Size * 1.75f, d.Size * 0.15f, BzMid, BzMid.Mix(BzDeep, 0.6f)); EfBall(Lk2(p), p.z, d.Size * 0.92f, BzMid, 7); if (d.Size > 2f) EfBall(Lk2(p), p.z + d.Size * 0.35f, d.Size * 0.28f, BzPale, 5); }
            EfEnd();
        }

        /// His own health over him while an Alt plays: what it costs, and what comes back.
        public void BzLife(Vector3 p, float f)
        {
            Vector3 c = BzW(p); const float w = 24f; Rgba back = new Rgba(0.05f, 0.04f, 0.05f, 0.95f), col = new Rgba(0.42f, 0.92f, 0.45f); Vector3 x = new Vector3(w, 0f, 0f); EfBegin(Lk2(c), c.z); EfSliceAt(Lk2(c) + new V2(0f, 60f)); EfBar(c - x - new Vector3(1.4f, 0f, 0f), c + x + new Vector3(1.4f, 0f, 0f), 7.6f, 7.6f, back, back); if (f > 0.01f) EfBar(c - x, c - x + x * (2f * f), 4.8f, 4.8f, col, col); EfEnd();
        }

        // ---- Blood on the floor ----
        public void BzStains(BzDrop[] all)
        {
            foreach (var d in all) { float a = LkT - d.T - d.Land; if (a < 0f || a > 0.75f || d.Size < 1.5f) continue; V2 c = Lk2(BzW(d.At(d.Land))); float r = d.Size * 1.25f * Mathf.Min(1f, 0.5f + a / 0.05f) * (1f - BzS(a, 0.35f, 0.75f)); Circle(c, r, BzFloorC, 9); }
        }
        public void BzPool(Vector3 c, float r, float a, float b)
        {
            float t = LkT; if (t < a || t > b) return; float k = KnUp((t - a) / 0.18f) * (1f - BzS(t, b - 0.35f, b)), R = r * k; if (R < 1f) return; V2 o = Lk2(BzW(c)); int sd = (int)(c.x * 7f + c.y * 3f); for (int ring = 0; ring < 2; ring++)
            {
                Rgba col = ring == 0 ? BzFloorC.Mix(BzBlack, 0.45f) : BzFloorC.Mix(BzMid, 0.18f); float e = ring == 0 ? 1.06f : 0.94f; Circle(o, R * 0.8f * e, col, 30); for (int i = 0; i < 11; i++) { float g = MathX.Tau * i / 11f + 0.3f * BzRand(sd + i), q = R * (0.2f + 0.12f * BzRand(sd + i + 20)); Circle(o + V2.FromAngle(g) * (R * (0.66f + 0.1f * BzRand(sd + i + 40))), q * e + (ring == 0 ? 1f : 0f), col, 14); }
            }
            for (int i = 0; i < 3; i++) { float g = -2.3f + 0.24f * i, q = R * (0.72f - 0.16f * i) + 2f * Mathf.Sin(t * 5f + i); V2 was = o + V2.FromAngle(g) * q; for (int j = 1; j <= 6; j++) { V2 n = o + V2.FromAngle(g + 0.16f * j) * q; Line(was, n, Mathf.Min(3f, 0.05f * R) * Mathf.Sin(MathX.Pi * j / 7f), BzHot.Mix(BzPale, 0.3f).WithAlpha(0.5f)); was = n; } }
        }
        public void BzFissure(Vector3 a, Vector3 b, float t)
        {
            float age = LkT - t; if (age < 0f || age > 0.9f) return; V2 p = Lk2(BzW(a)), q = Lk2(BzW(b)), d = (q - p).Normalized(), n = new V2(-d.Y, d.X); float grow = Mathf.Clamp01(age / 0.08f), thin = 1f - BzS(age, 0.5f, 0.9f); int sd = (int)(t * 97f);
            for (int layer = 0; layer < 3; layer++) { V2 was = p; for (int i = 1; i <= 14 && i <= 14f * grow + 0.01f; i++) { V2 at = p + (q - p) * (i / 14f) + n * (i == 14 ? 0f : 7f * (BzRand(sd + i) - 0.5f) * 2f); float w = 15f * Mathf.Sin(MathX.Pi * Mathf.Clamp01(0.12f + 0.84f * i / 14f)) * thin; Line(was, at, layer == 0 ? w + 7f * thin : layer == 1 ? w : w * 0.34f, layer == 0 ? new Rgba(0.05f, 0.01f, 0.02f) : layer == 1 ? BzFloorC.Mix(BzMid, 0.4f) : BzHot); if (layer == 0 && i % 2 == 0) for (int s = -1; s <= 1; s += 2) { V2 o = at + (n * s + d * 0.5f) * (26f * (0.5f + BzRand(sd + i * 5 + s))); Line(at, o, 4f * thin, new Rgba(0.05f, 0.01f, 0.02f)); Line(at, o, 1.6f * thin, BzMid); } was = at; } }
        }
        public void BzGroove(Func<float, Vector3> at, float a, float b, float wide)
        {
            if (LkT < a) return; const int N = 22; for (int layer = 0; layer < 2; layer++) { float end = Mathf.Min(b, LkT); V2 was = Lk2(BzW(at(a))); for (int i = 1; i <= N; i++) { float t = Mathf.Lerp(a, b, i / (float)N); bool last = t > end; if (last) t = end; float k = (1f - BzS(LkT - t, 0.35f, 0.8f)) * Mathf.Min(1f, 0.1f + (t - a) / (0.25f * (b - a))); V2 p = Lk2(BzW(at(t))); if (k > 0.02f) Line(was, p, (layer == 0 ? 8f : 3.4f) * (wide > 5f ? wide / 4f : wide) * k, layer == 0 ? BzFloorC.Mix(BzBlack, 0.4f) : BzMid.Mix(BzDeep, 0.3f)); was = p; if (last) break; } }
        }
        public void BzCreep(Vector3 p, Vector3 q, float a, float b)
        {
            if (LkT < a || LkT > b + 0.5f) return; float u = Mathf.Clamp01((LkT - a) / (b - a)), k = 1f - BzS(LkT, b + 0.1f, b + 0.5f); for (int j = -1; j <= 1; j++) { V2 was = Lk2(BzW(p)); for (int i = 1; i <= 16 && i <= 16f * u + 0.01f; i++) { float f = i / 16f; V2 n = Lk2(BzW(Vector3.Lerp(p, q, f))) + new V2(0f, (11f * j + 5f * Mathf.Sin(f * 9f + j * 2f)) * Mathf.Sin(MathX.Pi * f) + 20f * j * f * f); Line(was, n, (j == 0 ? 8f : 4.6f) * k, BzFloorC.Mix(BzMid, 0.35f)); Line(was, n, (j == 0 ? 2.6f : 1.4f) * k, BzHot); was = n; } }
        }
    }
}
