using System.Collections.Generic;
using UnityEngine;

namespace Arena
{
    /// The modelling kit for detailed figures in the camera views (Docs/Models3D.md): round, jointed and draped solids lit corner by
    /// corner, beside the plain boxes and cylinders of Solids.cs, sorted and drawn with them (M3Flush). In the body frame, like
    /// those: x along the facing, y to its right, z up, in units of mU.
    ///   MsBlob     an egg or ball               MsLimb   a rounded limb from a to b, its ends' radii apart
    ///   MsLathe    a body of stacked ovals (a robe, a torso, a hood, a helmet), each with its own middle and radii
    ///   MsBox      a box with bevelled edges    MsArm    two limbs bent at the elbow (or knee), from joint to hand
    ///   MsSheet    a strip of cloth, a wing     MsSpike  a horn, a blade's point    MsGlow   an unlit light (an eye, a lamp)
    /// Finishes (`msFinish`): 0 Facet (each face one flat shade), 1 Smooth (shaded across), 2 Neon (smooth, a lit edge in `msEdge`).
    /// Curves get fewer sides the smaller the figure is on screen (`msSeg`).
    public partial class ArenaApp
    {
        int msFinish = 1;
        float msSeg = 1f;        // 0.5 (a speck) .. 1.6 (close up): how many sides a curve has
        float msTiny;            // solids thinner than this are left out: too small to see
        Rgba msEdge;             // Neon: the edge's colour
        float msEdgeW;           // and width, in the arena's units
        float msGloss = 0.25f;   // how hard the next solids shine (0 cloth .. 1 metal)
        Vector3 msH;             // halfway between the light and the eye
        Vector3 msEye;           // toward the camera, from the figure
        const int MsCap = 40 * 25;
        readonly Vector3[] msP = new Vector3[MsCap], msN = new Vector3[MsCap];
        readonly Color[] msC = new Color[MsCap];
        readonly List<Color> m3Vc = new List<Color>(2048);     // the smooth faces' corner colours
        readonly List<Vector3> msInk = new List<Vector3>(2048);  // Neon: the figure grown by msEdgeW, drawn under it

        /// Start a figure at `at` facing (mDir, mSide), one body unit `u` long; `tall`: about its height. Then the solids, then MsEnd.
        void MsBegin(V2 at, float face, float u, Rgba edge)
        {
            V2.Axes(face, out mDir, out mSide);
            mO = at; mU = u;
            mAlpha = 1f; mWhite = 0f; mTintA = 0f;
            M3Begin();
            m3Vc.Clear(); msInk.Clear(); MsWhole();
            Vector3 c = new Vector3(at.X, at.Y, 25f * u);
            msEye = (pvCam - c).normalized;
            msH = (m3L + msEye).normalized;
            float px = pvFocal / Mathf.Max(20f, PvToCam(c.x, c.y, c.z).z) * u * 50f;  // its height in pixels
            msSeg = px < 45f ? 0.42f : px < 80f ? 0.55f : px < 140f ? 0.8f : px < 240f ? 1.1f : 1.6f;
            msTiny = 0.022f * 50f * 45f / Mathf.Max(20f, px);  // (under about a pixel across)
            msEdge = edge;
            msEdgeW = 1.5f * Mathf.Max(20f, PvToCam(c.x, c.y, c.z).z) / pvFocal * Mathf.Clamp(px / 60f, 0.8f, 1.8f);
            msGloss = 0.25f;
        }

        void MsEnd()
        {
            if (msFinish == 2)
            {
                SetColor(msEdge);
                for (int i = 0; i + 2 < msInk.Count; i += 3)
                    PvModelTri(msInk[i], msInk[i + 1], msInk[i + 2]);
            }
            M3Flush();
        }

        int MsN(int full) => Mathf.Clamp(Mathf.RoundToInt(full * msSeg), 5, 24);

        /// A corner's colour: soft light from the upper left, cool shade, a shine, and a cold rim where it turns from the camera.
        Color MsShade(Color c, Vector3 n)
        {
            float d = n.x * m3L.x + n.y * m3L.y + n.z * m3L.z, w = 0.5f + 0.5f * d;
            float s = 0.34f + 0.82f * w * w + 0.06f * n.z, cool = (1f - w) * 0.05f;
            float turn = 1f - (n.x * msEye.x + n.y * msEye.y + n.z * msEye.z);
            turn = turn > 1f ? 1f : turn;
            float rim = turn * turn * turn * 0.3f, shine = 0f;
            float hi = n.x * msH.x + n.y * msH.y + n.z * msH.z;
            if (hi > 0.7f)
            {
                hi *= hi; hi *= hi; hi *= hi; hi *= hi;
                shine = msGloss * hi * 0.75f;
            }
            float r = c.r * s + rim * 0.45f + shine, g = c.g * s + rim * 0.55f + shine + cool * 0.4f, b = c.b * s + rim * 0.8f + shine + cool;
            c.r = r > 1f ? 1f : r; c.g = g > 1f ? 1f : g; c.b = b > 1f ? 1f : b;
            return c;
        }

        Color MsBase(Rgba col)
        {
            var keep = glCur;
            SetColor(Mc(col));
            var c = glCur;
            glCur = keep;
            return c;
        }

        /// msP and msN hold `rings` rings of `n` corners (world places, ways out): the faces between them, as one solid round `mid`.
        void MsSkin(int rings, int n, Rgba col, Vector3 mid, bool lit = true, bool flat = false)
        {
            M3Open(out int f0);
            Color own = MsBase(col);
            bool facet = flat || msFinish == 0;
            if (!facet)
                for (int i = 0; i < rings * n; i++)
                    msC[i] = lit ? MsShade(own, msN[i]) : own;
            for (int k = 0; k + 1 < rings; k++)
                for (int j = 0; j < n; j++)
                {
                    int j1 = j + 1 == n ? 0 : j + 1;
                    int a = k * n + j, b = k * n + j1, c = b + n, d = a + n;
                    Vector3 pa = msP[a], pb = msP[b], pc = msP[c], pd = msP[d], na = msN[a], nc = msN[c];
                    float ux = pc.x - pa.x, uy = pc.y - pa.y, uz = pc.z - pa.z, vx = pd.x - pb.x, vy = pd.y - pb.y, vz = pd.z - pb.z;
                    float gx = uy * vz - uz * vy, gy = uz * vx - ux * vz, gz = ux * vy - uy * vx;
                    float side = gx * (na.x + nc.x) + gy * (na.y + nc.y) + gz * (na.z + nc.z);
                    float front = gx * (pvCam.x - pa.x) + gy * (pvCam.y - pa.y) + gz * (pvCam.z - pa.z);
                    if (side < 0f ? front >= 0f : front <= 0f)
                        continue;  // (turned away)
                    Vector3 g = facet ? new Vector3(gx, gy, gz).normalized * (side < 0f ? -1f : 1f) : pa;
                    MsPut(a, b, c, d, facet, facet ? lit ? MsShade(own, g) : own : own);
                }
            M3Close(f0, MsAt(mid));
        }

        bool MsAway(int i) => msN[i].x * msEye.x + msN[i].y * msEye.y + msN[i].z * msEye.z < 0.85f;

        void MsPut(int a, int b, int c, int d, bool facet, Color one)
        {
            m3Faces.Add(new M3Face { P0 = m3W.Count, N = 4, Smooth = true, C0 = m3Vc.Count });
            m3W.Add(msP[a]); m3W.Add(msP[b]); m3W.Add(msP[c]); m3W.Add(msP[d]);
            if (facet) { m3Vc.Add(one); m3Vc.Add(one); m3Vc.Add(one); m3Vc.Add(one); }
            else { m3Vc.Add(msC[a]); m3Vc.Add(msC[b]); m3Vc.Add(msC[c]); m3Vc.Add(msC[d]); }
            if (msFinish == 2 && one.a > 0.8f && (MsAway(a) || MsAway(b) || MsAway(c) || MsAway(d)))  // (only near the outline does it show)
            {
                Vector3 p = msP[a] + msN[a] * msEdgeW, q = msP[b] + msN[b] * msEdgeW, r = msP[c] + msN[c] * msEdgeW, s = msP[d] + msN[d] * msEdgeW;
                msInk.Add(p); msInk.Add(q); msInk.Add(r); msInk.Add(p); msInk.Add(r); msInk.Add(s);
            }
        }

        // A part's own frame (a head, a leaning torso, an abdomen): MsPart sets it, MsWhole goes back to the body's
        Vector3 msFo = Vector3.zero, msFx = Vector3.right, msFy = Vector3.up, msFz = Vector3.forward;

        /// The next solids are in a part's frame: its origin, then pitched (nose down +), turned (toward its right +) and rolled, in radians.
        void MsPart(Vector3 at, float pitch, float yaw = 0f, float roll = 0f)
        {
            float cp = Mathf.Cos(pitch), sp = Mathf.Sin(pitch), cy = Mathf.Cos(yaw), sy = Mathf.Sin(yaw), cr = Mathf.Cos(roll), sr = Mathf.Sin(roll);
            msFo = at;
            msFx = new Vector3(cp * cy, cp * sy, -sp);
            Vector3 y0 = new Vector3(-sy, cy, 0f), z0 = new Vector3(sp * cy, sp * sy, cp);
            msFy = y0 * cr + z0 * sr;
            msFz = z0 * cr - y0 * sr;
        }

        void MsWhole() { msFo = Vector3.zero; msFx = Vector3.right; msFy = Vector3.up; msFz = Vector3.forward; }

        /// A part's point in the body frame, and in the world.
        Vector3 MsAt(Vector3 p) => msFo + msFx * p.x + msFy * p.y + msFz * p.z;
        Vector3 MsW(Vector3 p) => M3W(MsAt(p));
        Vector3 MsDir(Vector3 n) => M3N(msFx * n.x + msFy * n.y + msFz * n.z).normalized;

        /// An egg round c, its half axes along (ax, ay, az).
        void MsBlob(Vector3 c, Vector3 ax, Vector3 ay, Vector3 az, float rx, float ry, float rz, Rgba col, bool lit = true)
        {
            if (rx < msTiny && ry < msTiny)
                return;
            int n = MsN(12), rings = Mathf.Clamp(Mathf.RoundToInt(6f * msSeg) + 1, 4, 11);
            for (int k = 0; k < rings; k++)
            {
                float v = -Mathf.PI / 2f + Mathf.PI * k / (rings - 1), cv = Mathf.Cos(v), sv = Mathf.Sin(v);
                for (int j = 0; j < n; j++)
                {
                    float u = MathX.Tau * j / n, x = Mathf.Cos(u) * cv, y = Mathf.Sin(u) * cv;
                    msP[k * n + j] = MsW(c + ax * (x * rx) + ay * (y * ry) + az * (sv * rz));
                    msN[k * n + j] = MsDir(ax * (x / rx) + ay * (y / ry) + az * (sv / rz));
                }
            }
            MsSkin(rings, n, col, c, lit);
        }

        void MsBlob(float x, float y, float z, float rx, float ry, float rz, Rgba col) =>
            MsBlob(new Vector3(x, y, z), Vector3.right, Vector3.up, Vector3.forward, rx, ry, rz, col);

        void MsGlow(float x, float y, float z, float rx, float ry, float rz, Rgba col) =>
            MsBlob(new Vector3(x, y, z), Vector3.right, Vector3.up, Vector3.forward, rx, ry, rz, col, false);

        /// A limb from a to b with rounded ends.
        void MsLimb(Vector3 a, Vector3 b, float ra, float rb, Rgba col, int sides = 9)
        {
            Vector3 ax = b - a;
            float len = ax.magnitude;
            if (len < 1e-3f || ra < msTiny * 0.6f)
                return;
            ax /= len;
            Vector3 u = Vector3.Cross(ax, Mathf.Abs(ax.z) > 0.9f ? Vector3.right : Vector3.forward).normalized, v = Vector3.Cross(ax, u);
            int n = MsN(sides), r = 0;
            bool round = msSeg >= 1f;
            MsRing(ref r, n, a - ax * ra, u, v, 0.01f, -ax, 1f);
            MsRing(ref r, n, a - ax * (ra * (round ? 0.7f : 0.4f)), u, v, ra * (round ? 0.71f : 0.85f), -ax, 0.7f);
            if (round) MsRing(ref r, n, a, u, v, ra, -ax, 0f);
            if (round) MsRing(ref r, n, b, u, v, rb, ax, 0f);
            MsRing(ref r, n, b + ax * (rb * (round ? 0.7f : 0.4f)), u, v, rb * (round ? 0.71f : 0.85f), ax, 0.7f);
            MsRing(ref r, n, b + ax * rb, u, v, 0.01f, ax, 1f);
            MsSkin(r, n, col, (a + b) * 0.5f);
        }

        void MsRing(ref int k, int n, Vector3 c, Vector3 u, Vector3 v, float rad, Vector3 cap, float capK)
        {
            for (int j = 0; j < n; j++)
            {
                float t = MathX.Tau * j / n;
                Vector3 d = u * Mathf.Cos(t) + v * Mathf.Sin(t);
                msP[k * n + j] = MsW(c + d * rad);
                msN[k * n + j] = MsDir(d * (1f - capK) + cap * capK);
            }
            k++;
        }

        /// A horn, a thorn, a blade's point: from a (radius r) to the point b.
        void MsSpike(Vector3 a, Vector3 b, float r, Rgba col, int sides = 7)
        {
            Vector3 ax = (b - a).normalized;
            Vector3 u = Vector3.Cross(ax, Mathf.Abs(ax.z) > 0.9f ? Vector3.right : Vector3.forward).normalized, v = Vector3.Cross(ax, u);
            int n = Mathf.Clamp(MsN(sides), 4, 9), k = 0;
            MsRing(ref k, n, a, u, v, r, ax, 0.1f);
            MsRing(ref k, n, Vector3.Lerp(a, b, 0.5f), u, v, r * 0.58f, ax, 0.15f);
            MsRing(ref k, n, b, u, v, 0.02f, ax, 0.4f);
            MsSkin(k, n, col, (a + b) * 0.5f);
        }

        /// Two limbs from a joint to a hand (or foot), bent toward `bend` by what's left of their length.
        void MsArm(Vector3 from, Vector3 to, Vector3 bend, float len, float r0, float r1, float r2, Rgba upper, Rgba lower)
        {
            Vector3 d = to - from;
            float dist = Mathf.Max(0.1f, d.magnitude), half = len * 0.5f;
            float outK = Mathf.Sqrt(Mathf.Max(0f, half * half - dist * dist * 0.25f));
            Vector3 dir = d / dist, b = (bend - dir * Vector3.Dot(bend, dir)).normalized;
            Vector3 joint = (from + to) * 0.5f + b * outK;
            MsLimb(from, joint, r0, r1, upper);
            MsLimb(joint, to, r1, r2, lower);
        }

        // A lathe's ovals: x (its middle ahead), z, half depth rx, half width ry
        struct MsOval { public float X, Z, Rx, Ry; }
        readonly MsOval[] msL = new MsOval[12];
        int msLn;
        float msTri;
        void MsO(float x, float z, float rx, float ry) => msL[msLn++] = new MsOval { X = x, Z = z, Rx = rx, Ry = ry };

        /// The ovals set by MsO, bottom to top, skinned and capped. `sides`: a polygon's own number of them (flat faced), else 0.
        /// `ripple`: folds round its foot, fading upward. `half`: only this far to each side of the front (a visor). `msTri`: rounded
        /// three-cornered ovals, a corner ahead.
        void MsLathe(Rgba col, int full = 14, int sides = 0, float ripple = 0f, float turn = 0f, float half = 0f, bool lit = true)
        {
            int n = sides > 0 ? sides : MsN(full), m = msLn, k = 0;
            Vector3 mid = Vector3.zero;
            for (int i = -1; i <= m; i++)
            {
                var o = msL[Mathf.Clamp(i, 0, m - 1)];
                bool cap = i < 0 || i == m;
                var lo = msL[Mathf.Clamp(i - 1, 0, m - 1)]; var hi = msL[Mathf.Clamp(i + 1, 0, m - 1)];
                float dz = Mathf.Max(0.05f, hi.Z - lo.Z), slope = (lo.Rx + lo.Ry - hi.Rx - hi.Ry) * 0.5f / dz;
                if (!cap)
                    mid += new Vector3(o.X + (half > 0f ? o.Rx * 0.8f : 0f), 0f, o.Z) / m;
                for (int j = 0; j < n; j++)
                {
                    float t = half > 0f ? half * (2f * Mathf.Min(j, n - 1 - j) / (n * 0.5f - 0.5f) - 1f) : turn + MathX.Tau * j / n, c = Mathf.Cos(t), s = Mathf.Sin(t);
                    float fold = ripple > 0f && !cap ? 1f + ripple * Mathf.Sin(t * 5f + 0.6f) * (1f - (float)i / m) : 1f;
                    float c1 = c, s1 = s;
                    if (msTri > 0f)
                    {
                        float g = 1f + msTri * Mathf.Cos(3f * t), g1 = 3f * msTri * Mathf.Sin(3f * t);
                        c1 = c * g - s * g1; s1 = s * g + c * g1; fold *= g;
                    }
                    msP[k * n + j] = MsW(new Vector3(o.X + (cap ? 0f : c * o.Rx * fold), cap ? 0f : s * o.Ry * fold, o.Z));
                    msN[k * n + j] = cap ? MsDir(new Vector3(0f, 0f, i < 0 ? -1f : 1f))
                        : MsDir(new Vector3(c1 / Mathf.Max(0.3f, o.Rx), s1 / Mathf.Max(0.3f, o.Ry), 0f).normalized + new Vector3(0f, 0f, Mathf.Clamp(slope, -2f, 2f)));
                }
                k++;
            }
            msLn = 0;
            MsSkin(k, n, col, mid, lit, sides > 0);
        }

        /// A box with bevelled edges on its own axes: half sizes h, the bevel b.
        void MsBox(Vector3 c, Vector3 ax, Vector3 ay, Vector3 az, Vector3 h, float b, Rgba col)
        {
            b = Mathf.Min(b, Mathf.Min(h.x, Mathf.Min(h.y, h.z)) * 0.9f);
            M3Open(out int f0);
            Color own = MsBase(col);
            for (int s = -1; s <= 1; s += 2)  // the six faces
            {
                MsFlat(c, ax, ay, az, ax * s, own, new Vector3(s * h.x, -h.y + b, -h.z + b), new Vector3(s * h.x, h.y - b, -h.z + b), new Vector3(s * h.x, h.y - b, h.z - b), new Vector3(s * h.x, -h.y + b, h.z - b));
                MsFlat(c, ax, ay, az, ay * s, own, new Vector3(-h.x + b, s * h.y, -h.z + b), new Vector3(h.x - b, s * h.y, -h.z + b), new Vector3(h.x - b, s * h.y, h.z - b), new Vector3(-h.x + b, s * h.y, h.z - b));
                MsFlat(c, ax, ay, az, az * s, own, new Vector3(-h.x + b, -h.y + b, s * h.z), new Vector3(h.x - b, -h.y + b, s * h.z), new Vector3(h.x - b, h.y - b, s * h.z), new Vector3(-h.x + b, h.y - b, s * h.z));
            }
            if (msSeg > 0.55f)
                for (int p = -1; p <= 1; p += 2)
                    for (int q = -1; q <= 1; q += 2)  // the twelve bevels
                    {
                        MsFlat(c, ax, ay, az, ax * p + ay * q, own, new Vector3(p * h.x, q * (h.y - b), -h.z + b), new Vector3(p * (h.x - b), q * h.y, -h.z + b), new Vector3(p * (h.x - b), q * h.y, h.z - b), new Vector3(p * h.x, q * (h.y - b), h.z - b));
                        MsFlat(c, ax, ay, az, ax * p + az * q, own, new Vector3(p * h.x, -h.y + b, q * (h.z - b)), new Vector3(p * (h.x - b), -h.y + b, q * h.z), new Vector3(p * (h.x - b), h.y - b, q * h.z), new Vector3(p * h.x, h.y - b, q * (h.z - b)));
                        MsFlat(c, ax, ay, az, ay * p + az * q, own, new Vector3(-h.x + b, p * h.y, q * (h.z - b)), new Vector3(-h.x + b, p * (h.y - b), q * h.z), new Vector3(h.x - b, p * (h.y - b), q * h.z), new Vector3(h.x - b, p * h.y, q * (h.z - b)));
                    }
            M3Close(f0, MsAt(c));
        }

        void MsBox(float x, float y, float z, float hx, float hy, float hz, float b, Rgba col) =>
            MsBox(new Vector3(x, y, z), Vector3.right, Vector3.up, Vector3.forward, new Vector3(hx, hy, hz), b, col);

        void MsFlat(Vector3 c, Vector3 ax, Vector3 ay, Vector3 az, Vector3 n, Color own, Vector3 p, Vector3 q, Vector3 r, Vector3 s)
        {
            Vector3 w = MsDir(n);
            msP[0] = MsW(c + ax * p.x + ay * p.y + az * p.z); msP[1] = MsW(c + ax * q.x + ay * q.y + az * q.z);
            msP[2] = MsW(c + ax * r.x + ay * r.y + az * r.z); msP[3] = MsW(c + ax * s.x + ay * s.y + az * s.z);
            Vector3 to = pvCam - msP[0];
            if (w.x * to.x + w.y * to.y + w.z * to.z <= 0f)
                return;
            Vector3 mid = MsW(c);
            for (int i = 0; i < 4; i++)
                msN[i] = (msP[i] - mid).normalized;  // (for the edge: grown from its middle)
            MsPut(0, 1, 2, 3, true, MsShade(own, w));
        }

        // A sheet's pairs of corners, along it
        readonly Vector3[] msSa = new Vector3[12], msSb = new Vector3[12];
        int msSn;
        void MsE(Vector3 a, Vector3 b) { msSa[msSn] = a; msSb[msSn++] = b; }

        /// The pairs set by MsE as a sheet seen from both sides (a cape, a wing); `depth`: added to its order (behind the body: less).
        void MsSheet(Rgba col, float bias = 0f, bool edge = true)
        {
            M3Open(out int f0);
            Color own = MsBase(col);
            Vector3 mid = Vector3.zero;
            for (int i = 0; i < msSn; i++)
                mid += (msSa[i] + msSb[i]) * (0.5f / msSn);
            for (int i = 0; i + 1 < msSn; i++)
            {
                msP[0] = MsW(msSa[i]); msP[1] = MsW(msSb[i]); msP[2] = MsW(msSb[i + 1]); msP[3] = MsW(msSa[i + 1]);
                Vector3 g = Vector3.Cross(msP[2] - msP[0], msP[3] - msP[1]).normalized;
                if (Vector3.Dot(g, pvCam - msP[0]) < 0f)
                    g = -g;
                Vector3 at = (msP[0] + msP[1] + msP[2] + msP[3]) * 0.25f;
                for (int q = 0; q < 4; q++)
                    msN[q] = edge ? (msP[q] - at).normalized : Vector3.zero;
                MsPut(0, 1, 2, 3, true, MsShade(own, g));
            }
            msSn = 0;
            float keep = m3Bias;
            m3Bias += bias;
            M3Close(f0, MsAt(mid));
            m3Bias = keep;
        }
    }
}
