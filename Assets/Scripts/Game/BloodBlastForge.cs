using System;
using UnityEngine;

namespace Arena
{
    /// What the Blood Blast forges out of blood, as wet, lit solids in the 3D view (what is made when: BloodBlastFxLook.cs): the scythe, the talons, the
    /// bonesaw, the thorn, the moon and the Tide, and the blood itself (sheets, gashes, crowns, geysers, pools).
    /// All places and ways are in a move's own frame (VbFrame: x ahead, y to its right, z up, px), which VbW puts into the arena; `VbPlain` makes that frame
    /// the arena itself. `glow`: the additive pass.
    public partial class ArenaApp
    {
        static readonly Rgba VbBlack = new Rgba(0f, 0f, 0f), VbDeep = new Rgba(0.2f, 0f, 0.035f), VbMid = new Rgba(0.8f, 0.03f, 0.1f), VbHot = new Rgba(1f, 0.26f, 0.28f),
            VbPale = new Rgba(1f, 0.8f, 0.8f), VbFloorC = new Rgba(0.36f, 0.01f, 0.055f), VbGlowC = new Rgba(1f, 0.1f, 0.14f), VbCrack = new Rgba(0.05f, 0.01f, 0.02f);

        struct VbFrame
        {
            public V2 O, F, S;  // where it is, the way it faces, and to its right
            public static readonly VbFrame Plain = new VbFrame { O = V2.Zero, F = new V2(1f, 0f), S = new V2(0f, 1f) };
            public Vector3 Way(Vector3 d) => new Vector3(F.X * d.x + S.X * d.y, F.Y * d.x + S.Y * d.y, d.z);
            public Vector3 At(Vector3 p, float far = 1f) { var d = Way(p); return new Vector3(O.X + d.x * far, O.Y + d.y * far, p.z); }
        }

        VbFrame vbIn = VbFrame.Plain;  // the frame being drawn in, how far its places reach (x and y), and the time into the move
        float vbFar = 1f, vbT;

        Vector3 VbW(Vector3 p) => vbIn.At(p, vbFar);
        void VbPlain() { vbIn = VbFrame.Plain; vbFar = 1f; }
        static V2 VbXY(Vector3 v) => new V2(v.x, v.y);
        static Vector3 VbOver(Vector3 w) => new Vector3(w.x, w.y, Mathf.Max(0.6f, w.z));  // (never under the floor)
        static float VbRand(int i) { float f = Mathf.Sin(i * 12.9898f + 4.1f) * 43758.547f; return f - Mathf.Floor(f); }
        static float VbS(float t, float a, float b) { float u = Mathf.Clamp01((t - a) / (b - a)); return u * u * (3f - 2f * u); }

        /// Up fast, a little too far, and back.
        static float VbSpring(float u) => u <= 0f ? 0f : u < 1f ? 1.14f * (1f - (1f - u) * (1f - u) * (1f - u)) : 1f + 0.14f * Mathf.Exp(-4f * (u - 1f)) * Mathf.Cos(5f * (u - 1f));

        // --- Wet solids -----------------------------------------------------------------------------------------------------------

        /// Blood's colour on a face that way (the arena's): dark away from the light, a wet glint where it mirrors it, red light through its rim.
        Color VbInk(Vector3 n, Rgba deep, Rgba core, float wet = 0.95f)
        {
            if (pvGlowNow)
                return EfInk(core);
            Vector3 l = EfToLight.normalized, v = pvFwd * -1f, h = (l + v).normalized;
            float w = Mathf.Max(0f, Vector3.Dot(n, l)), s = Mathf.Pow(Mathf.Max(0f, Vector3.Dot(n, h)), 15f), rim = Mathf.Pow(1f - Mathf.Clamp01(Vector3.Dot(n, v)), 3f);
            return EfInk(deep.Mix(core, Mathf.Clamp01(0.16f + 0.95f * w)).Mix(VbHot, 0.3f * rim).Mix(VbPale, Mathf.Clamp01(wet * s)));
        }

        const int VbMost = 26;
        static readonly Vector3[] vbP = new Vector3[VbMost], vbX = new Vector3[VbMost], vbY = new Vector3[VbMost];
        static readonly float[] vbR = new float[VbMost], vbFar01 = new float[VbMost];
        static readonly int[] vbOrder = new int[VbMost];
        static readonly Rgba[] vbCol = new Rgba[VbMost];

        /// A wet tube along `at` (0 to 1), `rad` px thick there; `band` darkens it (ribs).
        void VbTube(Func<float, Vector3> at, Func<float, float> rad, int n, int sides, Rgba deep, Rgba core, Func<float, float> band = null)
        {
            n = Mathf.Min(n, VbMost - 1);
            for (int i = 0; i <= n; i++)
            {
                float u = i / (float)n;
                vbP[i] = VbW(at(u));
                vbR[i] = Mathf.Max(0.05f, rad(u));
                vbCol[i] = band == null ? core : core.Mix(deep, band(u));
            }
            bool own = EfOwn(VbXY(vbP[n / 2]));
            Vector3 was = Vector3.zero;
            for (int i = 0; i <= n; i++)
            {
                Vector3 d = vbP[Mathf.Min(n, i + 1)] - vbP[Mathf.Max(0, i - 1)];
                d = d.sqrMagnitude < 1e-6f ? Vector3.forward : d.normalized;
                Vector3 q = i == 0 ? Vector3.Cross(d, Mathf.Abs(d.z) > 0.9f ? Vector3.right : Vector3.forward) : was - d * Vector3.Dot(was, d);
                if (q.sqrMagnitude < 1e-6f)
                    q = Vector3.Cross(d, new Vector3(0f, 1f, 0.1f));
                vbX[i] = was = q.normalized;
                vbY[i] = Vector3.Cross(d, vbX[i]);
            }
            for (int i = 0; i < n; i++)
            {
                vbOrder[i] = i;
                vbFar01[i] = -Vector3.Dot((vbP[i] + vbP[i + 1]) * 0.5f, pvFwd);
            }
            Array.Sort(vbFar01, vbOrder, 0, n);
            var unit = UnitCircle(sides);
            for (int o = 0; o < n; o++)
            {
                int i = vbOrder[o];
                float r0 = vbR[i], r1 = vbR[i + 1];
                if (vbP[i].z < -r0 && vbP[i + 1].z < -r1)
                    continue;
                Vector3 p0 = vbP[i], p1 = vbP[i + 1], m = (p0 + p1) * 0.5f, go = p1 - p0, ax = go.normalized, lean = ax * ((r0 - r1) / Mathf.Max(0.5f, go.magnitude));
                EfSliceAt(VbXY(m));
                for (int j = 0; j < sides; j++)
                {
                    V2 g0 = unit[j], g1 = unit[j + 1];
                    Vector3 a0 = vbX[i] * g0.X + vbY[i] * g0.Y, a1 = vbX[i] * g1.X + vbY[i] * g1.Y, b0 = vbX[i + 1] * g0.X + vbY[i + 1] * g0.Y, b1 = vbX[i + 1] * g1.X + vbY[i + 1] * g1.Y;
                    if (Vector3.Dot(a0 + a1 + b0 + b1 + lean * 4f, m - pvCam) > 0f)
                        continue;
                    EfQuadCam(EfCam(VbOver(p0 + a0 * r0)), EfCam(VbOver(p0 + a1 * r0)), EfCam(VbOver(p1 + b1 * r1)), EfCam(VbOver(p1 + b0 * r1)),
                        VbInk((a0 + lean).normalized, deep, vbCol[i]), VbInk((a1 + lean).normalized, deep, vbCol[i]), VbInk((b1 + lean).normalized, deep, vbCol[i + 1]), VbInk((b0 + lean).normalized, deep, vbCol[i + 1]));
                }
            }
            EfOwnDone(own);
        }

        /// A blade between its back and its edge (0 to 1 along it), ridged, `thick` px at the ridge; the edge shines `line` px wide.
        void VbBlade(Func<float, Vector3> back, Func<float, Vector3> edge, Func<float, float> thick, int n, float line = 1.5f)
        {
            bool own = EfOwn(VbXY(VbW(back(0.5f))));
            Vector3 was = Vector3.forward;
            Color rim = EfInk(pvGlowNow ? VbGlowC : VbHot.Mix(VbPale, 0.35f));
            for (int i = 0; i < n; i++)
            {
                float u = i / (float)n, w = (i + 1f) / n;
                Vector3 b0 = VbW(back(u)), b1 = VbW(back(w)), e0 = VbW(edge(u)), e1 = VbW(edge(w)), c = Vector3.Cross(b1 - b0 + e1 - e0, e0 - b0 + e1 - b1);
                if (c.sqrMagnitude > 1e-4f)
                    was = c.normalized;
                if (Mathf.Max(b0.z, e0.z) < 0f && Mathf.Max(b1.z, e1.z) < 0f)
                    continue;
                EfSliceAt(VbXY((b0 + e1) * 0.5f));
                for (int s = -1; s <= 1; s += 2)
                {
                    Vector3 o = was * s;
                    if (Vector3.Dot(o, (b0 + e1) * 0.5f - pvCam) > 0f)
                        continue;
                    Vector3 m0 = Vector3.Lerp(b0, e0, 0.4f) + o * (0.5f * thick(u)), m1 = Vector3.Lerp(b1, e1, 0.4f) + o * (0.5f * thick(w)), side = (e0 + e1 - b0 - b1).normalized;
                    Color far = VbInk((o - side * 0.75f).normalized, VbDeep, VbMid), mid = VbInk(o, VbDeep, VbMid), lip = VbInk((o + side * 0.55f).normalized, VbDeep, VbMid.Mix(VbHot, 0.55f));
                    EfQuadCam(EfCam(VbOver(b0)), EfCam(VbOver(b1)), EfCam(VbOver(m1)), EfCam(VbOver(m0)), far, far, mid, mid);
                    EfQuadCam(EfCam(VbOver(m0)), EfCam(VbOver(m1)), EfCam(VbOver(e1)), EfCam(VbOver(e0)), lip, lip, rim, rim);
                }
                if (line > 0f && !pvGlowNow)
                    EfBar(VbOver(e0), VbOver(e1), line, line, VbPale.WithAlpha(0.9f), VbPale.WithAlpha(0.9f));
            }
            EfOwnDone(own);
        }

        void VbPuff(Vector3 p, float r, Rgba c) { Vector3 w = VbOver(VbW(p)); EfPuff(VbXY(w), w.z, r, c); }
        void VbBall(Vector3 p, float r, Rgba c) { Vector3 w = VbOver(VbW(p)); EfBall(VbXY(w), w.z, r, c, 9); }

        void VbBar(Vector3 p, Vector3 q, float a, float b, Rgba c, Rgba d)
        {
            Vector3 w = VbOver(VbW(p)), z = VbOver(VbW(q));
            bool own = EfOwn(VbXY((w + z) * 0.5f));
            EfBar(w, z, a, b, c, d);
            EfOwnDone(own);
        }

        // --- What it forges (`h` the hand, `w` the way it points, `k` how far it has formed) --------------------------------------

        /// Reaper's Hook: a scythe, its blade out on the side it swings to.
        void VbScythe(Vector3 h, Vector3 w, float k, bool glow)
        {
            if (k <= 0.02f)
                return;
            Vector3 side = new Vector3(w.y, -w.x, 0f).normalized, up = Vector3.Cross(side, w);
            if (up.z < 0f)
                up = -up;
            float reach = 30f + 58f * k, big = 78f * k;
            Vector3 top = h + w * reach;
            Func<float, Vector3> back = u => top + side * (big * Mathf.Sin(u * 1.75f) * 0.98f) + w * (12f * k - 34f * k * u * u - 4f * u) + up * (9f * Mathf.Sin(u * 2.4f));
            Func<float, Vector3> edge = u => back(u) - w * (25f * k * Mathf.Pow(Mathf.Sin(MathX.Pi * Mathf.Clamp01(0.14f + 0.86f * u)), 0.7f)) - side * (3f * u);
            if (glow)
            {
                for (int i = 1; i < 6; i++)
                    VbPuff(edge(i / 6f), 15f * k, VbGlowC.WithAlpha(0.22f));
                return;
            }
            VbTube(u => h + w * Mathf.Lerp(-30f * k, reach, u) + side * (4f * Mathf.Sin(u * 6.3f) * k), u => 2.9f + 0.55f * Mathf.Sin(u * 21f), 16, 7, VbDeep, VbMid.Mix(VbDeep, 0.3f));
            VbBlade(back, edge, u => 8f * (1f - 0.8f * u), 14);
            VbTube(u => top + side * (-22f * u * k) + w * (8f * u) + up * (3f * u), u => 5.5f * (1f - u) + 0.2f, 5, 6, VbDeep, VbMid);
            VbBall(top, 5.6f * k, VbMid);
            for (int i = 0; i < 4; i++)  // the barbs down its back
            {
                Vector3 q = back(0.2f + 0.2f * i);
                VbTube(z => q + (w * 9f - side * 7f) * (z * k), z => 3f * (1f - z) + 0.1f, 3, 5, VbDeep, VbMid);
            }
        }

        /// Red Talons: three claws off a fist.
        void VbTalons(Vector3 h, Vector3 w, float k, bool glow)
        {
            if (k <= 0.02f)
                return;
            if (glow)
            {
                VbPuff(h + w * 18f, 17f * k, VbGlowC.WithAlpha(0.3f));
                return;
            }
            Vector3 side = Vector3.Cross(w, Vector3.forward);
            side = side.sqrMagnitude < 0.01f ? Vector3.up : side.normalized;
            Vector3 up = Vector3.Cross(side, w);
            for (int i = -1; i <= 1; i++)
            {
                int j = i;
                Func<float, Vector3> back = u => h + w * (4f + 41f * u * k) + side * (6.5f * j * (1f + 0.5f * u)) + up * (9f * Mathf.Sin(u * 2.6f) * k);
                VbBlade(back, u => back(u) - up * (8.5f * k * Mathf.Sin(MathX.Pi * Mathf.Clamp01(0.12f + 0.88f * u))), u => 4.4f * (1f - u), 8, 1.1f);
            }
            VbBall(h + w * 3f, 6.5f * k, VbMid);
        }

        /// A bonesaw: a toothed wheel standing on its edge at `p`, rolling the way `dir`. In the arena's own frame.
        void VbSaw(Vector3 p, Vector3 dir, float r, float spin, bool cuts, bool glow)
        {
            if (r < 1f)
                return;
            Vector3 up = Vector3.forward, ax = new Vector3(-dir.y, dir.x, 0f), c = p;
            if (Vector3.Dot(ax, c - pvCam) > 0f)
                ax = -ax;
            EfBegin(VbXY(c), c.z);
            if (glow)
            {
                EfPuff(VbXY(c), c.z, r * 1.1f, VbGlowC.WithAlpha(0.28f));
                EfEnd();
                return;
            }
            const int teeth = 13, per = 5, n = teeth * per;
            Vector3 f0 = ax * 3.4f;
            EfSliceAt(VbXY(c));
            Vector3 d0 = VbSpoke(dir, spin);
            for (int pass = 0; pass < 2; pass++)  // the tread, then the face
                for (int i = 0; i < n; i++)
                {
                    float in01 = (i % per) / (float)per, r0 = r * (0.8f + 0.24f * in01 * in01), next = ((i + 1) % per) / (float)per, r1 = (i + 1) % per == 0 ? r * 1.04f : r * (0.8f + 0.24f * next * next);
                    Vector3 d1 = VbSpoke(dir, spin + MathX.Tau * (i + 1) / n);
                    if (pass == 0)
                    {
                        Vector3 m = (d0 + d1).normalized;
                        if (Vector3.Dot(m, c + m * r - pvCam) <= 0f)
                        {
                            Color k = VbInk(m, VbDeep, VbMid);
                            EfQuadCam(EfCam(VbOver(c + d0 * r0 - f0)), EfCam(VbOver(c + d1 * r1 - f0)), EfCam(VbOver(c + d1 * r1 + f0)), EfCam(VbOver(c + d0 * r0 + f0)), k, k, k, k);
                        }
                    }
                    else
                    {
                        Rgba body = (i / per) % 2 == 0 ? VbMid : VbMid.Mix(VbDeep, 0.35f);
                        Color hub = VbInk((ax + d0 * 0.9f).normalized, VbDeep, VbMid.Mix(VbDeep, 0.5f)), mid = VbInk((ax - d0 * 0.3f).normalized, VbDeep, body), tip = EfInk(VbHot.Mix(VbPale, 0.25f + 0.5f * in01));
                        Vector3 h0 = c + f0 * 1.6f + d0 * (r * 0.2f), h1 = c + f0 * 1.6f + d1 * (r * 0.2f), m0 = c + f0 + d0 * (r * 0.72f), m1 = c + f0 + d1 * (r * 0.72f);
                        EfQuadCam(EfCam(VbOver(h0)), EfCam(VbOver(h1)), EfCam(VbOver(m1)), EfCam(VbOver(m0)), hub, hub, mid, mid);
                        EfQuadCam(EfCam(VbOver(m0)), EfCam(VbOver(m1)), EfCam(VbOver(c + d1 * r1 + f0 * 0.4f)), EfCam(VbOver(c + d0 * r0 + f0 * 0.4f)), mid, mid, tip, tip);
                    }
                    d0 = d1;
                }
            for (int i = 0; i < 3; i++)  // three streaks that turn slower than it does
                for (int j = 0; j < 7; j++)
                {
                    float g = -spin * 0.35f + i * 2.1f;
                    Vector3 q = c + f0 * 1.5f;
                    EfBar(VbOver(q + VbSpoke(dir, g + 0.16f * j) * (r * 0.5f)), VbOver(q + VbSpoke(dir, g + 0.16f * (j + 1)) * (r * 0.5f)), 0.6f + 2.2f * j / 7f, 0.6f + 2.2f * (j + 1) / 7f, VbPale.WithAlpha(0.1f * j), VbPale.WithAlpha(0.1f * (j + 1)));
                }
            EfBall(VbXY(c + f0 * 2f), c.z, r * 0.2f, VbDeep.Mix(VbMid, 0.5f), 10);
            if (cuts)  // what it throws up behind it
                for (int i = 0; i < 5; i++)
                {
                    Vector3 foot = new Vector3(c.x, c.y, 3f);
                    int sd = (int)(spin * 7f) * 5 + i;
                    EfBar(foot - dir * (4f + 5f * i), foot - dir * (20f + 20f * VbRand(sd)) + up * (12f + 24f * VbRand(sd + 77)), 4f, 0.5f, VbMid, VbHot.WithAlpha(0.3f));
                }
            EfEnd();
        }

        static Vector3 VbSpoke(Vector3 dir, float g) => dir * Mathf.Cos(g) - Vector3.forward * Mathf.Sin(g);

        /// A thorn of the Briar Patch, from its foot in the floor to its tip, `k` of the way up.
        void VbThorn(Vector3 foot, Vector3 tip, float half, float k, bool glow)
        {
            if (k <= 0.02f)
                return;
            Vector3 d = tip - foot, o = new Vector3(d.x, d.y, 0f);
            Func<float, Vector3> at = u => foot + new Vector3(0f, 0f, d.z * u * k - 2f) + o * (u * u * k);
            if (glow)
            {
                VbPuff(at(0.8f), 9f, VbGlowC.WithAlpha(0.2f));
                return;
            }
            VbTube(at, u => half * Mathf.Pow(1f - u, 0.75f) * (1f + 0.12f * Mathf.Sin(u * 19f)), 11, 8, VbDeep, VbMid, u => 0.85f * (1f - u) * (1f - u));
            float s = foot.y > 0f ? 1f : -1f;
            for (int i = 0; i < 2; i++)
            {
                Vector3 q = at(0.3f + 0.26f * i), way = new Vector3(-5f + 10f * i, s * 8f, 11f) * k;
                VbTube(u => q + way * u, u => half * 0.42f * (1f - u) + 0.1f, 4, 5, VbDeep, VbMid);
            }
            VbBar(at(0.86f), at(1f), 1.5f, 0.3f, VbPale, VbPale);
        }

        /// Blood Moon: a crescent as tall as he is on a short haft, its belly leading; `lat`: to the right of his turning body.
        void VbMoon(Vector3 h, Vector3 w, Vector3 lat, float k, bool glow)
        {
            if (k <= 0.02f)
                return;
            Vector3 lead = Vector3.Cross(lat, w).normalized, c = h + w * (34f + 36f * k);
            float r = 52f * k;
            Func<float, Vector3> edge = u => { float g = (u - 0.5f) * 3.9f; return c + lead * (r * Mathf.Cos(g)) + w * (r * 1.05f * Mathf.Sin(g)); };
            Func<float, Vector3> back = u => { float g = (u - 0.5f) * 2f, f = 1.95f * g; return c + lead * (r * (0.9f * Mathf.Cos(f) - 0.42f * (1f - g * g))) + w * (r * 1.05f * Mathf.Sin(f) * (1f - 0.1f * (1f - g * g))); };
            if (glow)
            {
                for (int i = 0; i <= 8; i++)
                    VbPuff(edge(i / 8f), 20f * k, VbGlowC.WithAlpha(0.26f));
                return;
            }
            VbTube(u => h + w * Mathf.Lerp(-26f, 40f + 26f * k, u), u => 3.4f, 9, 7, VbDeep, VbMid.Mix(VbDeep, 0.35f));
            VbBlade(back, edge, u => 13f * Mathf.Sin(MathX.Pi * u) + 1f, 26, 2f);
            for (int i = 0; i < 5; i++)
            {
                float u = 0.26f + 0.12f * i;
                Vector3 q = Vector3.Lerp(back(u), edge(u), 0.1f), v = (back(u) - edge(u)).normalized;
                VbTube(z => q + v * (12f * z * k), z => 3.6f * (1f - z) + 0.1f, 4, 5, VbDeep, VbMid);
            }
        }

        // --- The Crimson Tide -------------------------------------------------------------------------------------------------------

        const int VbTideY = 26, VbTideX = 14;
        static readonly Vector3[] vbTideAt = new Vector3[(VbTideY + 1) * (VbTideX + 1)];
        static readonly Color[] vbTideInk = new Color[(VbTideY + 1) * (VbTideX + 1)];

        static float VbTideTall(float y, float t) => Mathf.Sqrt(Mathf.Max(0.02f, 1f - 0.995f * y * y)) * (1f + 0.06f * Mathf.Sin(5f * y + t * 6f));

        /// A spot on the wave: `y` -1 to 1 across it, `v` from its back foot (0) up and over to its lip (1).
        static Vector3 VbTideAt(Vector3 c, float high, float wide, float curl, float t, float y, float v)
        {
            float tall = VbTideTall(y, t), h = high * tall, x, z;
            if (v < 0.55f)
            {
                float u = v / 0.55f;
                x = Mathf.Lerp(-78f * Mathf.Min(1f, 1.15f * tall), -2f, u);
                z = h * u * u * (1.9f - 0.9f * u);
            }
            else
            {
                float u = (v - 0.55f) / 0.45f, g = u * (1.1f + 1.5f * curl);
                x = -2f + 0.42f * h * Mathf.Sin(g);
                z = h * (1f - 0.42f * (1f - Mathf.Cos(g))) + 0.05f * h * Mathf.Sin(g);
            }
            return c + new Vector3(x - 34f * y * y, y * wide, z);
        }

        /// A wall of it curling over ahead of `c`, its ends swept back; `curl` 0: a swell, 1: about to fall.
        void VbTide(Vector3 c, float high, float wide, float curl, float t, bool glow)
        {
            if (high < 2f || wide < 4f)
                return;
            Func<float, float, Vector3> at = (y, v) => VbTideAt(c, high, wide, curl, t, y, v);
            if (glow)
            {
                for (int i = -2; i <= 2; i++)
                    VbPuff(at(i * 0.36f, 0.9f), 26f, VbGlowC.WithAlpha(0.16f));
                return;
            }
            const int row = VbTideX + 1;
            for (int i = 0; i <= VbTideY; i++)
                for (int j = 0; j < row; j++)
                {
                    float y = -1f + 2f * i / VbTideY, v = j / (float)VbTideX, yy = Mathf.Clamp(y, -0.96f, 0.96f), vv = Mathf.Clamp(v, 0.02f, 0.98f);
                    Vector3 p = VbW(at(y, v)), n = Vector3.Cross(VbW(at(yy + 0.03f, vv)) - VbW(at(yy - 0.03f, vv)), VbW(at(yy, vv + 0.02f)) - VbW(at(yy, vv - 0.02f))).normalized;
                    if (Vector3.Dot(n, p - pvCam) > 0f)
                        n = -n;
                    float s = Mathf.Sin(y * 31f + 2.2f * Mathf.Sin(v * 7f + t * 9f) + v * 5f - t * 7f);  // (the streaks running up it)
                    Rgba k = VbMid.Mix(VbDeep, 0.2f + 0.14f * s + 0.35f * (1f - VbS(v, 0f, 0.6f))).Mix(VbHot, 0.6f * VbS(v, 0.72f, 1f));
                    vbTideAt[i * row + j] = VbOver(p);
                    vbTideInk[i * row + j] = VbInk((n + new Vector3(0.12f * s, 0.2f * s, 0f)).normalized, VbDeep, k, 0.8f);
                }
            EfBegin(VbXY(VbW(c)), 10f);
            for (int i = 0; i < VbTideY; i++)
            {
                for (int j = 0; j < VbTideX; j++)  // (the front of it, under the curl, comes before its near end)
                {
                    vbOrder[j] = j;
                    vbFar01[j] = -Vector3.Dot(vbTideAt[i * row + j] + vbTideAt[(i + 1) * row + j + 1], pvFwd);
                }
                Array.Sort(vbFar01, vbOrder, 0, VbTideX);
                for (int o = 0; o < VbTideX; o++)
                {
                    int a = i * row + vbOrder[o], b = a + row;
                    EfSliceAt(VbXY((vbTideAt[a] + vbTideAt[b + 1]) * 0.5f));
                    EfQuadCam(EfCam(vbTideAt[a]), EfCam(vbTideAt[b]), EfCam(vbTideAt[b + 1]), EfCam(vbTideAt[a + 1]), vbTideInk[a], vbTideInk[b], vbTideInk[b + 1], vbTideInk[a + 1]);
                }
                float y0 = -1f + 2f * i / VbTideY, step = 2f / VbTideY;
                EfSliceAt(VbXY(vbTideAt[i * row + VbTideX]));
                for (int k = 0; k < 5; k++)  // the foam along its lip, and what drips off it
                {
                    int s = i * 5 + k;
                    float y = y0 + step * (k / 5f), w = (1.8f + 3f * VbRand(s + 50) * VbRand(s + 51)) * VbTideTall(y, t);
                    Vector3 p = at(y, k < 3 ? 1f : 0.82f + 0.1f * VbRand(s + 7)) + new Vector3(3f * Mathf.Sin(t * 23f + s), 0f, 2.5f * Mathf.Sin(t * 19f + s * 2f));
                    VbBall(p, w, VbHot.Mix(VbPale, 0.25f + 0.5f * VbRand(s + 90)));
                    if (s % 4 == 0)
                        VbTube(u => p + new Vector3(11f * u, 0f, -16f * u * u + 3f * u), u => w * 0.75f * (1f - u) + 0.3f, 4, 5, VbDeep, VbMid);
                }
            }
            EfEnd();
        }

        // --- Blood in the air -----------------------------------------------------------------------------------------------------

        const int VbSheetN = 20, VbSheetK = 9;
        static readonly Vector3[,] vbSheetP = new Vector3[VbSheetN + 1, VbSheetK + 1];
        static readonly Color[,] vbSheetC = new Color[VbSheetN + 1, VbSheetK + 1];

        /// What a blade leaves behind it from `a` to `b` s: strands of a torn sheet between `near` and `far`, over the last `life` s.
        void VbSheet(Func<float, Vector3> near, Func<float, Vector3> far, float a, float b, float life, bool glow)
        {
            float t1 = Mathf.Min(b, vbT), t0 = Mathf.Max(a, vbT - life);
            if (t1 - t0 < 0.002f)
                return;
            Vector3 mid = VbW((near(t1) + far(t1)) * 0.5f);
            EfBegin(VbXY(mid), mid.z);
            for (int i = 0; i <= VbSheetN; i++)
            {
                float t = Mathf.Lerp(t0, t1, i / (float)VbSheetN), age = (vbT - t) / life;
                Vector3 n = near(t), f = far(t);
                for (int k = 0; k <= VbSheetK; k++)
                {
                    float w = k / (float)VbSheetK, last = Mathf.Lerp(0.5f, 1f, Mathf.Max(w * w, VbRand(k * 7 + (int)(a * 31f)))), u = Mathf.Clamp01(1f - age / last);
                    Vector3 m = Vector3.Lerp(n, f, w);
                    m.z -= 16f * age * age;
                    vbSheetP[i, k] = EfCam(VbOver(VbW(m)));
                    Rgba col = VbDeep.Mix(VbMid, 0.25f + 0.75f * w).Mix(VbHot, 0.75f * u * u * w).Mix(VbPale, 0.75f * u * u * u * (w > 0.85f ? 1f : 0.15f));
                    vbSheetC[i, k] = EfInk(glow ? VbGlowC.WithAlpha(0.2f * u * w) : col.WithAlpha(Mathf.Min(0.95f, 1.5f * u) * (0.35f + 0.65f * w)));
                }
            }
            for (int i = 0; i < VbSheetN; i++)
            {
                float t = Mathf.Lerp(t0, t1, (i + 0.5f) / VbSheetN);
                EfSliceAt(VbXY(VbW(Vector3.Lerp(near(t), far(t), 0.7f))));
                for (int k = 0; k < VbSheetK; k++)
                    EfQuadCam(vbSheetP[i, k], vbSheetP[i, k + 1], vbSheetP[i + 1, k + 1], vbSheetP[i + 1, k], vbSheetC[i, k], vbSheetC[i, k + 1], vbSheetC[i + 1, k + 1], vbSheetC[i + 1, k]);
            }
            EfEnd();
        }

        /// A wound left in the air from `p` to `q` at `from`; it bursts at `pop`.
        void VbGash(Vector3 p, Vector3 q, float w, float from, float pop, bool glow)
        {
            float t = vbT;
            if (t < from || t > pop + 0.07f)
                return;
            float u1 = VbS(t, from, from + 0.07f), burst = Mathf.Clamp01((t - pop) / 0.07f);
            float k = (1f + 1.6f * burst) * (1f - burst * burst) * (0.8f + 0.2f * Mathf.Sin(t * 60f + w) * VbS(t, pop - 0.16f, pop)) * (0.75f + 0.25f * VbS(t, pop - 0.12f, pop));
            Func<float, Vector3> at = u => Vector3.Lerp(p, q, u * u1) + new Vector3(13f, 0f, 9f) * (4f * u * u1 * (1f - u * u1));
            if (glow)
            {
                for (int i = 1; i < 6; i++)
                    VbPuff(at(i / 6f), w * 1.1f, VbGlowC.WithAlpha(0.22f * k));
                return;
            }
            VbTube(at, u => 0.5f * w * k * Mathf.Pow(Mathf.Sin(MathX.Pi * Mathf.Clamp01(0.02f + 0.96f * u)), 0.8f) + 0.1f, 20, 7, VbDeep, VbMid);
            var lift = new Vector3(0f, 0f, w * 0.2f * k);
            for (int i = 2; i < 17; i++)
                VbBar(at(i / 20f) + lift, at((i + 1) / 20f) + lift, 1.4f * k, 1.4f * k, VbPale.WithAlpha(0.8f), VbPale.WithAlpha(0.8f));
        }

        void VbFlash(Vector3 p, float r, float t, bool glow)
        {
            float a = vbT - t;
            if (a < 0f || a > 0.16f)
                return;
            float u = a / 0.16f, k = 1f - u;
            Vector3 w = VbOver(VbW(p));
            EfBegin(VbXY(w), w.z);
            if (glow)
                EfPuff(VbXY(w), w.z, r * (0.6f + 0.5f * u), VbGlowC.WithAlpha(0.7f * k));
            else
            {
                if (u < 0.5f)
                    EfPuff(VbXY(w), w.z, r * 0.42f * (1f - u), VbPale.WithAlpha(0.9f * k));
                for (int i = 0; i < 9; i++)
                {
                    float g = i * 2.4f + t * 7f, l = r * (0.5f + 0.6f * VbRand(i + (int)(t * 91f)));
                    Vector3 d = new Vector3(Mathf.Cos(g), 0.5f * Mathf.Sin(g), 0.8f * Mathf.Sin(g));
                    EfBar(w + d * (l * (0.25f + 0.6f * u)), VbOver(w + d * (l * (0.7f + 0.6f * u))), 5f * k, 0.5f, VbPale.WithAlpha(k), VbHot.WithAlpha(0f));
                }
            }
            EfEnd();
        }

        /// The crown a drop makes, as big as it says.
        void VbCrown(Vector3 c, float r, float h, float t, bool glow)
        {
            float a = vbT - t;
            if (a < 0f || a > 0.52f)
                return;
            float u = a / 0.52f, hi = h * Mathf.Sin(MathX.Pi * Mathf.Pow(u, 0.55f)), rr = r * (0.45f + 0.75f * KnUp(u));
            if (glow)
            {
                VbPuff(c + new Vector3(0f, 0f, hi * 0.4f), r, VbGlowC.WithAlpha(0.25f * (1f - u)));
                return;
            }
            const int per = 4;
            int spikes = r > 40f ? 18 : 12, sd = (int)(t * 311f) + (int)(c.y * 3f), n = spikes * per;
            Vector3 o = VbW(c);
            VbPlain();
            EfBegin(VbXY(o), 6f);
            Func<int, float, Vector3> at = (i, v) =>
            {
                int s = (i / per) % spikes;
                float f = (i % per) / (float)per, g = MathX.Tau * i / n;
                float top = Mathf.Lerp(0.55f + 0.45f * VbRand(sd + s), 0.55f + 0.45f * VbRand(sd + (s + 1) % spikes), f) * (0.42f + 0.3f * Mathf.Abs(2f * f - 1f)), z = hi * top * v;
                return o + new Vector3(Mathf.Cos(g) * (rr + 0.34f * z * v), Mathf.Sin(g) * (rr + 0.34f * z * v), z);
            };
            for (int i = 0; i < n; i++)
            {
                float g = MathX.Tau * (i + 0.5f) / n;
                Vector3 d = new Vector3(Mathf.Cos(g), Mathf.Sin(g), 0.25f).normalized;
                bool inner = Vector3.Dot(d, pvFwd) > 0f;
                if (inner)
                    d = -d;
                EfSliceAt(VbXY(o + d * (inner ? -rr : rr)));
                Color lo = VbInk((d + new Vector3(0f, 0f, 0.5f)).normalized, VbDeep, VbMid.Mix(VbDeep, inner ? 0.6f : 0.3f)), up = VbInk((d + new Vector3(0f, 0f, 0.2f)).normalized, VbDeep, VbMid.Mix(VbHot, 0.35f));
                EfQuadCam(EfCam(at(i, 0f)), EfCam(at(i + 1, 0f)), EfCam(at(i + 1, 1f)), EfCam(at(i, 1f)), lo, lo, up, up);
            }
            for (int s = 0; s < spikes; s++)
            {
                Vector3 f = at(s * per, 1f);
                float g = MathX.Tau * s / spikes, j = VbRand(sd + s), l = hi * (0.35f + 0.55f * j), w = 2.2f + 0.05f * r;
                Vector3 d = new Vector3(Mathf.Cos(g) * 0.5f, Mathf.Sin(g) * 0.5f, 1f);
                VbTube(v => f - d * 3f + d * (l * v), v => w * (1f - 0.72f * v), 5, 6, VbDeep, VbMid);
                VbBall(f + d * (l + 3f), w * (0.42f + 0.5f * j), VbMid);
            }
            EfEnd();
        }

        void VbRipple(Vector3 c, float r, float t, bool glow)
        {
            float a = vbT - t;
            if (a < 0f || a > 0.42f)
                return;
            float u = a / 0.42f, k = 1f - u;
            V2 o = VbXY(VbW(c));
            EfBegin(o, 4f);
            if (glow)
                EfWave(o, r * KnUp(u), 20f * k, VbGlowC.WithAlpha(0.35f * k));
            else
            {
                EfWave(o, r * 1.02f * KnUp(u), 24f * k + 2f, VbMid.WithAlpha(0.95f * k));
                EfWave(o, r * KnUp(u), 9f * k + 1f, VbPale.WithAlpha(0.9f * k));
            }
            EfEnd();
        }

        /// A sheet of it thrown up off the floor.
        void VbGeyser(Vector3 p, Vector3 lean, float h, float w, float t, float life, bool glow)
        {
            float a = vbT - t;
            if (a < 0f || a > life)
                return;
            float u = a / life, up = h * Mathf.Sin(MathX.Pi * Mathf.Pow(u, 0.5f));
            if (up < 1f)
                return;
            if (glow)
            {
                VbPuff(p + new Vector3(0f, 0f, up * 0.5f), 12f, VbGlowC.WithAlpha(0.14f));
                return;
            }
            Func<float, Vector3> at = v => p + lean * (v * v * (0.5f + u)) + new Vector3(0f, 0f, up * v - 3f);
            VbTube(at, v => w * (1f - 0.8f * v) * (1f - 0.5f * u) * (1f + 0.25f * Mathf.Sin(v * 13f + t * 50f - a * 30f)), 9, 7, VbDeep, VbMid);
            VbBall(at(1f) + lean * 0.1f + new Vector3(0f, 0f, 6f), w * 0.24f, VbMid);
            VbBall(at(1f) + lean * 0.22f + new Vector3(0f, 0f, 13f), w * 0.16f, VbHot);
        }

        /// Blood drawn in to `c` from all round, `u` of the way through.
        void VbDraw(Vector3 c, float r, float u, bool glow)
        {
            if (glow)
            {
                VbPuff(c, 22f * u, VbGlowC.WithAlpha(0.35f * u));
                return;
            }
            for (int i = 0; i < 16; i++)
            {
                float v = Mathf.Repeat(u * 2.1f + VbRand(i + 7), 1f), g0 = i * 2.4f, high = (VbRand(i + 31) - 0.5f) * 1.5f;
                if (v > 1f - 0.25f * (1f - u) && u > 0.8f || r * (1f - v) < 2f)
                    continue;
                Func<float, Vector3> at = z => { float w = Mathf.Clamp01(v - 0.16f * z), g = g0 + 2.4f * w, q = r * (1f - w); return c + new Vector3(Mathf.Cos(g) * q, Mathf.Sin(g) * q * 0.7f, high * q); };
                VbTube(at, z => 2.9f * Mathf.Sin(MathX.Pi * Mathf.Clamp01(v + 0.1f)) * (1f - z) + 0.1f, 6, 5, VbDeep, VbMid);
            }
        }

        /// A gob of it from `from` home to `to` between `a` and `b` s, and what it gives when it gets there. In the arena's own frame.
        void VbHome(Vector3 from, Vector3 to, float a, float b, int seed, bool glow)
        {
            float t = vbT;
            if (t < a)
                return;
            if (t < b)
            {
                float u = (t - a) / (b - a), h = u * u * (1.6f - 0.6f * u), l = Mathf.Max(0f, h - 0.3f * Mathf.Min(1f, 3f * u));
                Vector3 m = (from + to) * 0.5f + new Vector3(0f, 90f * (VbRand(seed + 3) - 0.5f), 62f + 30f * VbRand(seed + 5));
                Func<float, Vector3> at = s => from * ((1f - s) * (1f - s)) + m * (2f * s * (1f - s)) + to * (s * s);
                if (glow)
                {
                    VbPuff(at(h), 15f, VbGlowC.WithAlpha(0.5f));
                    return;
                }
                VbTube(z => at(Mathf.Lerp(l, h, z)), z => 0.3f + 5.6f * Mathf.Pow(z, 1.4f) * (1f + 0.15f * Mathf.Sin(z * 20f - t * 30f)), 16, 7, VbDeep, VbMid);
                VbBall(at(h), 6.2f, VbHot);
                return;
            }
            float v = (t - b) / 0.26f;
            if (v > 1f)
                return;
            EfBegin(VbXY(to), to.z);
            if (glow)
                EfPuff(VbXY(to), to.z, 30f, VbGlowC.WithAlpha(0.4f * (1f - v)));
            else
            {
                EfHoop(VbXY(to), to.z - 24f + 46f * v, 24f + seed % 5, 3.6f * (1f - v), VbHot.Mix(VbPale, 0.4f).WithAlpha(1f - v), 26);
                for (int i = 0; i < 5; i++)
                {
                    float g = i * 1.26f + seed;
                    Vector3 o = new Vector3(Mathf.Cos(g) * 20f, Mathf.Sin(g) * 20f, 0f);
                    EfBar(VbOver(to + o + new Vector3(0f, 0f, 44f * v - 20f)), VbOver(to + o + new Vector3(0f, 0f, 50f * v - 6f)), 2.4f * (1f - v), 0.4f, VbPale.WithAlpha(1f - v), VbHot.WithAlpha(0f));
                }
            }
            EfEnd();
        }

        // --- Blood on the floor (the world's floor pass) ------------------------------------------------------------------------------

        void VbPool(Vector3 c, float r, float a, float b)
        {
            float t = vbT, R = r * KnUp((t - a) / 0.18f) * (1f - VbS(t, b - 0.35f, b));
            if (t < a || t > b || R < 1f)
                return;
            V2 o = VbXY(VbW(c));
            int sd = (int)(c.x * 7f + c.y * 3f);
            for (int ring = 0; ring < 2; ring++)
            {
                Rgba col = ring == 0 ? VbFloorC.Mix(VbBlack, 0.45f) : VbFloorC.Mix(VbMid, 0.18f);
                float e = ring == 0 ? 1.06f : 0.94f;
                Circle(o, R * 0.8f * e, col, 30);
                for (int i = 0; i < 11; i++)
                {
                    float g = MathX.Tau * i / 11f + 0.3f * VbRand(sd + i), q = R * (0.2f + 0.12f * VbRand(sd + i + 20));
                    Circle(o + V2.FromAngle(g) * (R * (0.66f + 0.1f * VbRand(sd + i + 40))), q * e + (ring == 0 ? 1f : 0f), col, 14);
                }
            }
            for (int i = 0; i < 3; i++)  // the light on it
            {
                float g = -2.3f + 0.24f * i, q = R * (0.72f - 0.16f * i) + 2f * Mathf.Sin(t * 5f + i);
                V2 was = o + V2.FromAngle(g) * q;
                for (int j = 1; j <= 6; j++)
                {
                    V2 n = o + V2.FromAngle(g + 0.16f * j) * q;
                    Line(was, n, Mathf.Min(3f, 0.05f * R) * Mathf.Sin(MathX.Pi * j / 7f), VbHot.Mix(VbPale, 0.3f).WithAlpha(0.5f));
                    was = n;
                }
            }
        }

        void VbFissure(Vector3 a, Vector3 b, float t)
        {
            float age = vbT - t;
            if (age < 0f || age > 0.9f)
                return;
            V2 p = VbXY(VbW(a)), q = VbXY(VbW(b)), d = (q - p).Normalized(), n = new V2(-d.Y, d.X);
            float grow = Mathf.Clamp01(age / 0.08f), thin = 1f - VbS(age, 0.5f, 0.9f);
            int sd = (int)(t * 97f);
            for (int layer = 0; layer < 3; layer++)
            {
                V2 was = p;
                for (int i = 1; i <= 14 && i <= 14f * grow + 0.01f; i++)
                {
                    V2 at = p + (q - p) * (i / 14f) + n * (i == 14 ? 0f : 14f * (VbRand(sd + i) - 0.5f));
                    float w = 15f * Mathf.Sin(MathX.Pi * Mathf.Clamp01(0.12f + 0.84f * i / 14f)) * thin;
                    Line(was, at, layer == 0 ? w + 7f * thin : layer == 1 ? w : w * 0.34f, layer == 0 ? VbCrack : layer == 1 ? VbFloorC.Mix(VbMid, 0.4f) : VbHot);
                    if (layer == 0 && i % 2 == 0)
                        for (int s = -1; s <= 1; s += 2)
                        {
                            V2 o = at + (n * s + d * 0.5f) * (26f * (0.5f + VbRand(sd + i * 5 + s)));
                            Line(at, o, 4f * thin, VbCrack);
                            Line(at, o, 1.6f * thin, VbMid);
                        }
                    was = at;
                }
            }
        }

        /// What a wheel cuts in the floor along `at` from `a` to `b` s.
        void VbGroove(Func<float, Vector3> at, float a, float b)
        {
            const int N = 22;
            float end = Mathf.Min(b, vbT);
            for (int layer = 0; layer < 2; layer++)
            {
                V2 was = VbXY(VbW(at(a)));
                for (int i = 1; i <= N; i++)
                {
                    float t = Mathf.Lerp(a, b, i / (float)N);
                    bool last = t > end;
                    if (last)
                        t = end;
                    float k = (1f - VbS(vbT - t, 0.35f, 0.8f)) * Mathf.Min(1f, 0.1f + (t - a) / (0.25f * (b - a)));
                    V2 p = VbXY(VbW(at(t)));
                    if (k > 0.02f)
                        Line(was, p, (layer == 0 ? 8.8f : 3.7f) * k, layer == 0 ? VbFloorC.Mix(VbBlack, 0.4f) : VbMid.Mix(VbDeep, 0.3f));
                    was = p;
                    if (last)
                        break;
                }
            }
        }
    }
}
