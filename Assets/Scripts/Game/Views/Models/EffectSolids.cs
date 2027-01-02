using UnityEngine;

namespace Arena
{
    /// The solids an effect is built from in the 3D view (EffectsAir.cs has the mode, Docs/Views.md the list): balls and puffs, domes, waves, crystals
    /// and shards, sweeps, plates and slabs, sheets, pillars, flames and bolts. All in arena px, z up; nothing (or false) outside the 3D view.
    /// Each sorts by its own depth, inside an effect (EfBegin) or out of one.
    public partial class ArenaApp
    {
        /// A lit ball round `c`, `z` off the floor.
        void EfBall(V2 c, float z, float r, Rgba col, int segs = 10)
        {
            EfSolidAt(c);
            if (PvBall(EfCam(EfV(c, z)), r, col))  // (a square: Views/Projection/CardDiscs.cs)
            {
                EfSolidDone();
                return;
            }
            segs = Mathf.Clamp(SegsFor(c, r, MathX.Tau, segs), 5, 20);
            var unit = UnitCircle(segs);
            Color mid = EfInk(col), rim = EfInk(pvGlowNow ? col : EfShade(col, 0.6f)), top = EfInk(pvGlowNow ? col : col.Mix(Rgba.White, 0.35f).WithAlpha(col.A));
            Vector3 at = EfCam(EfV(c, z)), lit = at + new Vector3(-r * 0.28f, r * 0.32f, 0f), q = at + new Vector3(r, 0f, 0f);
            for (int i = 1; i <= segs; i++)
            {
                Vector3 n = at + new Vector3(unit[i].X * r, unit[i].Y * r, 0f);
                EfTriCam(lit, q, n, top, i <= segs / 2 ? mid : rim, i < segs / 2 ? mid : rim);
                q = n;
            }
            EfSolidDone();
        }

        /// How many sides a puff of radius R needs: its edge has faded to nothing, so a small one on the screen does with few.
        int EfPuffSegs(V2 c, float R)
        {
            Vector3 a = Px(c), b = Px(c + new V2(R, 0f));
            float px = Mathf.Abs(b.x - a.x) + Mathf.Abs(b.y - a.y);
            return px < 10f ? 6 : px < 22f ? 8 : px < 45f ? 10 : 14;
        }

        /// A soft ball of smoke, dust or light `z` off the floor: thick in its middle, gone at its edge, lit from above.
        void EfPuff(V2 c, float z, float r, Rgba col)
        {
            if (!Ef3D || col.A <= 0.01f || r < 0.5f)
                return;
            EfSolidAt(c);
            float R = r * 1.25f;
            Vector3 at = EfCam(EfV(c, z));
            if (!pvGlowNow && PvPuff(at, R, col))
            {
                EfSolidDone();
                return;
            }
            int segs = EfPuffSegs(c, R);
            var unit = UnitCircle(segs);
            for (int k = 0; k < (pvGlowNow ? 1 : 2); k++)  // its body, then the lit top of it
            {
                float w = k == 0 ? R : R * 0.62f;
                Vector3 m = k == 0 ? at : at + new Vector3(-R * 0.16f, R * 0.3f, 0f);
                Rgba ink = k == 0 ? pvGlowNow ? col : EfShade(col, 0.82f).WithAlpha(Mathf.Min(1f, col.A * 1.25f)) : col.Mix(Rgba.White, 0.3f).WithAlpha(col.A * 0.6f);
                Color a = EfInk(ink), b = EfInk(ink.WithAlpha(ink.A * 0.72f)), n = EfInk(ink.WithAlpha(0f));
                if (PvRounds)  // (the graphics card rounds it: Views/Projection/CardDiscs.cs)
                {
                    glCur = a;
                    if (PvDiscAt(m, new Vector3(w, 0f, 0f), new Vector3(0f, w, 0f), w, 0.6f, 0.72f))
                        continue;
                }
                for (int i = 0; i < segs; i++)
                {
                    Vector3 u = new Vector3(unit[i].X, unit[i].Y, 0f) * w, v = new Vector3(unit[i + 1].X, unit[i + 1].Y, 0f) * w;
                    EfTriCam(m, m + u * 0.6f, m + v * 0.6f, a, b, b);
                    EfQuadCam(m + u * 0.6f, m + u, m + v, m + v * 0.6f, b, n, n, b);
                }
            }
            EfSolidDone();
        }

        // --- Solids and shapes with a height of their own ------------------------------------------------------------------

        /// Half a sphere of light over a circle, `h` high: its far side behind what stands in it, its near side in front, clearest face on.
        void EfDome(V2 c, float r, float h, Rgba col, float z0 = 0f)
        {
            if (!Ef3D || col.A <= 0.01f)
                return;
            bool own = EfOwn(c);
            const int bands = 4;
            int segs = Mathf.Clamp(SegsFor(c, r, MathX.Tau, 28), 12, 28);
            var unit = UnitCircle(segs);
            Vector3 toCam = -pvFwd;
            for (int k = 0; k < bands; k++)
            {
                float t0 = Mathf.PI / 2f * k / bands, t1 = Mathf.PI / 2f * (k + 1) / bands;
                float r0 = r * Mathf.Cos(t0), r1 = r * Mathf.Cos(t1), a0 = z0 + h * Mathf.Sin(t0), a1 = z0 + h * Mathf.Sin(t1), tm = (t0 + t1) * 0.5f;
                for (int i = 0; i < segs; i++)
                {
                    V2 u = unit[i], v = unit[i + 1], m = (u + v) * 0.5f;
                    var n = new Vector3(m.X * Mathf.Cos(tm), m.Y * Mathf.Cos(tm), Mathf.Sin(tm));
                    float face = Mathf.Abs(Vector3.Dot(n, toCam)), lit = Mathf.Max(0f, Vector3.Dot(n, EfToLight));
                    var ink = EfInk(col.Mix(Rgba.White, pvGlowNow ? 0f : 0.3f * lit * lit).WithAlpha(col.A * (0.3f + 0.75f * (1f - face) * (1f - face))));
                    EfSliceAt(c + m * (r * Mathf.Cos(tm)));
                    Vector3 p0 = EfCam(EfV(c + u * r0, a0)), p1 = EfCam(EfV(c + v * r0, a0)), p2 = EfCam(EfV(c + v * r1, a1)), p3 = EfCam(EfV(c + u * r1, a1));
                    EfQuadCam(p0, p1, p2, p3, ink, ink, ink, ink);
                }
            }
            EfOwnDone(own);
        }

        bool EfOwn(V2 o)
        {
            if (efIn)
                return false;
            EfBegin(o);
            return true;
        }

        void EfOwnDone(bool own)
        {
            if (own)
                EfEnd();
        }

        /// A wave standing on the floor along a circle (or `sweep` of it): bright at its foot, gone at its top, leaning out.
        void EfWave(V2 c, float r, float h, Rgba col, int segs = 40, float start = 0f, float sweep = MathX.Tau, float lean = 0.35f, float z0 = 0f)
        {
            if (!Ef3D || h <= 0f || col.A <= 0.01f)
                return;
            bool own = EfOwn(c);
            segs = Mathf.Clamp(SegsFor(c, r, sweep, Mathf.Min(segs, 56)), 6, 56);
            Color low = EfInk(col), high = EfInk(col.WithAlpha(0f));
            V2 d = V2.FromAngle(start);
            Vector3 p0 = EfCam(EfV(c + d * r, z0)), p1 = EfCam(EfV(c + d * (r + h * lean), z0 + h));
            for (int i = 1; i <= segs; i++)
            {
                d = V2.FromAngle(start + sweep * i / segs);
                Vector3 q0 = EfCam(EfV(c + d * r, z0)), q1 = EfCam(EfV(c + d * (r + h * lean), z0 + h));
                EfSliceAt(c + d * r);
                EfQuadCam(p0, q0, q1, p1, low, low, high, high);
                p0 = q0; p1 = q1;
            }
            EfOwnDone(own);
        }

        /// A facet of a solid round `mid`, lit, `ca`, `cb`, `cc` its corners' colours; left out when it faces away (or drawn if `back`, and only then).
        void EfFacet(Vector3 a, Vector3 b, Vector3 c, Vector3 mid, Rgba ca, Rgba cb, Rgba cc, float shine, bool back = false)
        {
            Vector3 n = Vector3.Cross(b - a, c - a);
            float l = n.magnitude;
            if (l < 1e-4f)
                return;
            n = n / l;
            if (Vector3.Dot(n, a - mid) < 0f)
                n = -n;
            if (Vector3.Dot(n, a - pvCam) > 0f != back)
                return;
            EfTriCam(EfCam(a), EfCam(b), EfCam(c), EfInk(EfLit(ca, n, shine)), EfInk(EfLit(cb, n, shine)), EfInk(EfLit(cc, n, shine)));
        }

        /// Does the side with `cross` across it, through `a`, of a solid round `mid` face the camera? `n`: which way it faces.
        bool EfFacing(Vector3 cross, Vector3 a, Vector3 mid, out Vector3 n)
        {
            n = cross;
            float l = cross.magnitude;
            if (l < 1e-4f)
                return false;
            n = Vector3.Dot(cross, a - mid) < 0f ? cross / -l : cross / l;
            return Vector3.Dot(n, a - pvCam) <= 0f;
        }

        void EfFacet(Vector3 a, Vector3 b, Vector3 c, Vector3 mid, Rgba col, float shine) => EfFacet(a, b, c, mid, col, col, col, shine);

        Rgba EfLit(Rgba col, Vector3 n, float shine)
        {
            if (pvGlowNow)
                return col;
            float w = Mathf.Max(0f, Vector3.Dot(n, EfToLight)), k = 0.42f + 0.68f * w;
            var c = new Rgba(Mathf.Min(1f, col.R * k), Mathf.Min(1f, col.G * k), Mathf.Min(1f, col.B * k), col.A);
            return shine > 0f ? c.Mix(Rgba.White, shine * w * w * w).WithAlpha(col.A) : c;
        }

        bool EfCrystal(Vector3 foot, Vector3 tip, float half, Rgba col, float shoulder = 0.62f, float root = 0.7f, float shine = 0.75f, int sides = 5) => EfCrystal(foot, tip, half, col, col, shoulder, root, shine, sides);

        /// A crystal from `foot` (colour `low`) to `tip` (`col`), `half` px to each side at its shoulder: lit sides. False outside the 3D view.
        bool EfCrystal(Vector3 foot, Vector3 tip, float half, Rgba low, Rgba col, float shoulder = 0.62f, float root = 0.7f, float shine = 0.75f, int sides = 5)
        {
            if (!Ef3D)
                return false;
            Vector3 ax = tip - foot;
            float len = ax.magnitude;
            if (len < 0.5f || half < 0.1f || col.A <= 0.01f)
                return true;
            ax = ax / len;
            Vector3 x = Vector3.Cross(ax, Mathf.Abs(ax.z) > 0.9f ? new Vector3(1f, 0f, 0f) : new Vector3(0f, 0f, 1f)).normalized, y = Vector3.Cross(ax, x), sh = foot + ax * (len * shoulder), mid = foot + ax * (len * 0.5f);
            Vector3 g = (foot + tip) * 0.5f;
            EfSolidAt(new V2(g.x, g.y));
            // (a frozen crowd is hundreds of these: each corner is put through the camera once, and each side's two halves lit as the one face they are)
            Rgba top = col.Mix(Rgba.White, 0.4f);
            Vector3 u = x * Mathf.Cos(0.4f) + y * Mathf.Sin(0.4f), p0 = foot + u * (half * root), q0 = sh + u * half, pc0 = EfCam(p0), qc0 = EfCam(q0), tipC = EfCam(tip);
            for (int i = 1; i <= sides; i++)
            {
                float a = MathX.Tau * i / sides + 0.4f;
                Vector3 v = x * Mathf.Cos(a) + y * Mathf.Sin(a), p1 = foot + v * (half * root), q1 = sh + v * half, pc1 = EfCam(p1), qc1 = EfCam(q1);
                if (EfFacing(Vector3.Cross(q1 - p0, q0 - p1), q0, mid, out Vector3 n))
                    EfQuadCam(pc0, pc1, qc1, qc0, EfInk(EfLit(low, n, shine)), glCur, EfInk(EfLit(col, n, shine)), glCur);
                if (EfFacing(Vector3.Cross(q1 - q0, tip - q0), q0, mid, out n))
                    EfTriCam(qc0, qc1, tipC, EfInk(EfLit(col, n, shine)), glCur, EfInk(EfLit(top, n, shine)));
                p0 = p1; q0 = q1; pc0 = pc1; qc0 = qc1;
            }
            EfSolidDone();
            return true;
        }

        int efWasMode;
        float efWasDepth;

        /// A solid drawn inside or outside an effect: its slice, or a group of its own.
        void EfSolidAt(V2 at)
        {
            efWasMode = pvMode;
            efWasDepth = pvDepth;
            if (efIn)
            {
                pvMode = PvAir;
                EfSliceAt(at);
            }
            else
                PvGroupAt((at.X - pvCam.x) * pvFwd.x + (at.Y - pvCam.y) * pvFwd.y);
        }

        void EfSolidDone()
        {
            if (!efIn)
                PvGroupAt(efWasMode == 0 ? float.MaxValue : efWasDepth);  // (back where the drawing was, or its next flat part would sort as far off as this solid)
            else if (efWasMode != PvAir)
                PvFloor();
        }

        /// A splinter in the air: a lit double point, turning with `spin`. False outside the 3D view.
        bool EfShard(Vector3 at, float size, float spin, Rgba col, float slim = 0.36f, float shine = 0.7f)
        {
            if (!Ef3D)
                return false;
            if (size < 0.3f || col.A <= 0.01f)
                return true;
            float c = Mathf.Cos(spin), s = Mathf.Sin(spin), c2 = Mathf.Cos(spin * 0.73f + at.x * 0.01f), s2 = Mathf.Sin(spin * 0.73f + at.x * 0.01f);
            Vector3 ax = new Vector3(c * c2, s * c2, s2), x = Vector3.Cross(ax, new Vector3(0.31f, -0.2f, 0.93f)).normalized, y = Vector3.Cross(ax, x);
            EfSolidAt(new V2(at.x, at.y));
            Vector3 t0 = at + ax * size, t1 = at - ax * (size * 0.7f);
            for (int i = 0; i < 3; i++)
            {
                float a0 = MathX.Tau * i / 3f, a1 = MathX.Tau * (i + 1) / 3f;
                Vector3 p = at + (x * Mathf.Cos(a0) + y * Mathf.Sin(a0)) * (size * slim), q = at + (x * Mathf.Cos(a1) + y * Mathf.Sin(a1)) * (size * slim);
                EfFacet(t0, p, q, at, col, shine);
                EfFacet(t1, p, q, at, col, shine);
            }
            EfSolidDone();
            return true;
        }

        /// A flat look's chip or shard at `p`, in the air: as high as it is bright, so it falls as it fades. False outside an effect in the 3D view.
        bool EfChip(V2 p, float size, float spin, Rgba col, float slim = 0.36f)
        {
            if (pvMode != PvAir)
                return false;
            float k = 0.5f + 0.5f * EfNoise((int)(spin * 91f) + (int)(size * 57f));
            EfShard(EfV(p, 3f + (10f + 24f * k) * Mathf.Min(1f, col.A)), size, spin * (1f + k) + col.A * 5f, col, slim);
            return true;
        }

        /// A blade's sweep round `o` in the air: from its thin tail at angle `a0` to its head at `a1`, from radius r0 to r1, its outer edge a bright
        /// band `thick` px high. `z0`, `z1`: its height at tail and head. False outside the 3D view.
        bool EfSweep(V2 o, float r0, float r1, float a0, float a1, float z0, float z1, Rgba body, Rgba edge, float thick = 4f, int segs = 22)
        {
            if (!Ef3D)
                return false;
            if (body.A <= 0.01f && edge.A <= 0.01f)
                return true;
            EfSolidAt(o);
            Vector3 pi = Vector3.zero, pm = pi, pt = pi, pb = pi;
            Color ci = default(Color), cm = ci, co = ci, ce = ci;
            for (int i = 0; i <= segs; i++)
            {
                float u = (float)i / segs, w = Mathf.Sin(Mathf.Min(1f, u * 1.12f) * MathX.Pi * 0.5f), a = a0 + (a1 - a0) * u, z = z0 + (z1 - z0) * u, fade = Mathf.Min(1f, u * 1.6f);
                V2 d = V2.FromAngle(a);
                float inner = r1 - (r1 - r0) * w, mid = r1 - (r1 - r0) * w * 0.38f, th = thick * (0.35f + 0.65f * w);
                Vector3 qi = EfCam(EfV(o + d * inner, z + th * 0.2f)), qm = EfCam(EfV(o + d * mid, z + th * 0.75f)), qt = EfCam(EfV(o + d * (r1 - 1f), z + th * 0.5f)), qb = EfCam(EfV(o + d * (r1 + 0.5f), z - th * 0.5f));
                Color ni = EfInk(body.WithAlpha(0f)), nm = EfInk(body.WithAlpha(body.A * fade)), no = EfInk(body.Mix(edge, 0.6f).WithAlpha(Mathf.Max(body.A, edge.A * 0.7f) * fade)), ne = EfInk(edge.WithAlpha(edge.A * fade));
                if (i > 0)
                {
                    if (efIn)
                        EfSliceAt(o + d * mid);
                    EfQuadCam(pi, qi, qm, pm, ci, ni, nm, cm);
                    EfQuadCam(pm, qm, qt, pt, cm, nm, no, co);
                    EfQuadCam(pt, qt, qb, pb, ce, ne, ne, ce);
                }
                pi = qi; pm = qm; pt = qt; pb = qb; ci = ni; cm = nm; co = no; ce = ne;
            }
            EfSolidDone();
            return true;
        }

        /// A shaft of light standing on the floor, `w` wide and `h` high, facing the camera: bright in the middle, gone at its sides and top.
        void EfPillar(V2 at, float w, float h, Rgba col, float top = 0f, float z0 = 0f)
        {
            if (!Ef3D || col.A <= 0.01f)
                return;
            EfSolidAt(at);
            Vector3 lo = EfCam(EfV(at, z0)), hi = EfCam(EfV(at, z0 + h)), x = new Vector3(w * 0.5f, 0f, 0f);
            Color c = EfInk(col), n = EfInk(col.WithAlpha(0f)), t = EfInk(col.WithAlpha(col.A * top));
            EfQuadCam(lo, hi, hi - x, lo - x, c, t, n, n);
            EfQuadCam(lo, hi, hi + x, lo + x, c, t, n, n);
            EfSolidDone();
        }

        /// A tongue of flame standing at `at`, licking with `t`: `hot` at its foot, `cool` at its tip.
        void EfFlame(V2 at, float z0, float w, float h, Rgba hot, Rgba cool, float t, float seed)
        {
            if (!Ef3D || hot.A <= 0.01f)
                return;
            EfSolidAt(at);
            Vector3 lo = EfCam(EfV(at, z0));
            float sway = Mathf.Sin(t * 9f + seed * 5.1f) * w * 0.35f, lick = 0.85f + 0.15f * Mathf.Sin(t * 13f + seed * 2.3f);
            float up = pvUp.z * h * lick;
            Vector3 l = lo + new Vector3(-w * 0.5f, up * 0.28f, 0f), r = lo + new Vector3(w * 0.5f, up * 0.28f, 0f), m = lo + new Vector3(sway * 0.4f, up * 0.45f, 0f), tip = lo + new Vector3(sway, up, 0f);
            Color ch = EfInk(hot), cm = EfInk(hot.Mix(cool, 0.5f).WithAlpha(hot.A * 0.9f)), cc = EfInk(cool.WithAlpha(cool.A * 0.15f)), cs = EfInk(cool.WithAlpha(cool.A * 0.7f));
            EfTriCam(lo, l, m, ch, cs, cm);
            EfTriCam(lo, r, m, ch, cs, cm);
            EfTriCam(l, tip, m, cs, cc, cm);
            EfTriCam(r, tip, m, cs, cc, cm);
            EfSolidDone();
        }

        /// A jagged bolt from `a` to `b`: `glow` round a white-hot `core`; `seed` changes its shape.
        void EfBolt(Vector3 a, Vector3 b, float width, float jag, Rgba glow, Rgba core, int seed, int joints = 7)
        {
            if (!Ef3D)
                return;
            var ax = (b - a).normalized;
            Vector3 x = Vector3.Cross(ax, new Vector3(0.13f, 0.21f, 0.97f)).normalized, y = Vector3.Cross(ax, x), p = a;
            for (int i = 1; i <= joints; i++)
            {
                float u = (float)i / joints, k = i == joints ? 0f : jag;
                Vector3 q = Vector3.Lerp(a, b, u) + x * (k * EfNoise(seed + i * 7)) + y * (k * EfNoise(seed + i * 13 + 5));
                EfSolidAt(new V2((p.x + q.x) * 0.5f, (p.y + q.y) * 0.5f));
                EfBar(p, q, width * 2.6f, width * 2.6f, glow, glow, true);
                EfBar(p, q, width, width, core, core);
                EfSolidDone();
                p = q;
            }
        }

        /// -1..1, the same for the same seed.
        static float EfNoise(int seed)
        {
            uint h = (uint)seed * 2654435761u;
            h ^= h >> 15; h *= 2246822519u; h ^= h >> 13;
            return (h & 0xffff) / 32767.5f - 1f;
        }

        /// How high something thrown stands after `u` (0-1) of its flight: from z0, up by `rise`, down to the floor at 1.
        static float EfArcUp(float u, float z0, float rise) => Mathf.Max(0f, z0 * (1f - u) + rise * 4f * u * (1f - u));

        /// The spot of a dome (EfDome's c, r, h) at angle `ang`, `up` of the way from its rim (0) to its top (1).
        static Vector3 EfDomeAt(V2 c, float r, float h, float ang, float up)
        {
            float e = up * Mathf.PI * 0.5f, k = r * Mathf.Cos(e);
            return new Vector3(c.X + Mathf.Cos(ang) * k, c.Y + Mathf.Sin(ang) * k, h * Mathf.Sin(e));
        }

        /// A stroke over a dome from (ang, up) to (ang2, up2).
        void EfDomeLine(V2 c, float r, float h, float ang, float up, float ang2, float up2, float width, Rgba col, int joints = 5)
        {
            if (!Ef3D || col.A <= 0.01f)
                return;
            Vector3 p = EfDomeAt(c, r, h, ang, up);
            for (int i = 1; i <= joints; i++)
            {
                float u = (float)i / joints;
                Vector3 q = EfDomeAt(c, r, h, ang + (ang2 - ang) * u, up + (up2 - up) * u);
                EfStick(p, q, width, width, col, col);
                p = q;
            }
        }

        /// EfBar outside an effect too: a round bar with a slice or a group of its own.
        void EfStick(Vector3 a, Vector3 b, float wa, float wb, Rgba ca, Rgba cb)
        {
            if (!Ef3D)
                return;
            EfSolidAt(new V2((a.x + b.x) * 0.5f, (a.y + b.y) * 0.5f));
            Vector3 up = EfAcross(b - a);
            EfStroke(EfCam(a), EfCam(b), up * (wa * 0.5f), up * (wb * 0.5f), ca, cb);
            EfSolidDone();
        }

        /// A curved plate standing on the floor along a circle (a shield wall, a dome's rim): from angle a0 over `sweep`, `thick` px deep outside
        /// radius r, from z0 to z1 high, leaning in by `lean` px at its top; `rim` its lit edges. False outside the 3D view.
        bool EfPlate(V2 c, float r, float thick, float a0, float sweep, float z0, float z1, Rgba col, Rgba rim, int segs = 3, float lean = 0f)
        {
            if (!Ef3D)
                return false;
            if (col.A <= 0.01f || z1 <= z0)
                return true;
            for (int i = 0; i < segs; i++)
            {
                V2 u = V2.FromAngle(a0 + sweep * i / segs), v = V2.FromAngle(a0 + sweep * (i + 1) / segs);
                EfBlock(c + u * r, c + v * r, c + v * (r + thick), c + u * (r + thick), z0, z1, u * -lean, v * -lean, col, rim, i == 0, i == segs - 1);
            }
            return true;
        }

        /// `EfPlate` for a thin low rim, at a third of the work (there are many on screen at once: Indicators.cs): of its two walls the one toward the camera, and one
        /// lit edge for its top. Nothing for a ring that's off the screen. Only in the 3D view.
        void EfRim(V2 c, float r, float thick, float a0, float sweep, float z0, float z1, Rgba col, Rgba rim, int segs)
        {
            float R = r + thick, half = 0.9f + thick * 0.2f;
            if (col.A <= 0.01f || z1 <= z0 || segs > 4 && PvOffScreen(c.X - R, c.Y - R, z0, c.X + R, c.Y + R, z1, 0.1f))
                return;
            Rgba low = EfShade(col, 0.72f);
            Color ink = EfInk(rim);
            V2 u = V2.FromAngle(a0), eye = new V2(pvCam.x, pvCam.y);
            Vector3 t0 = EfCam(EfV(c + u * (r + thick * 0.5f), z1)), foot0 = default(Vector3), top0 = default(Vector3);
            float had = -1f;  // (which side the last piece's corners were on: this one starts at them)
            for (int i = 0; i < segs; i++)
            {
                V2 v = V2.FromAngle(a0 + sweep * (i + 1) / segs), n = (u + v).Normalized(), m = c + n * (r + thick * 0.5f);
                bool outer = (eye - m).Dot(n) > 0f;
                float w = outer ? R : r;
                EfSolidAt(m);
                var face = new Vector3(outer ? n.X : -n.X, outer ? n.Y : -n.Y, 0f);
                Color dark = EfInk(EfLit(low, face, 0.15f)), lit = EfInk(EfLit(col, face, 0.15f));
                V2 p = c + u * w, q = c + v * w;
                if (had != w)
                {
                    foot0 = EfCam(EfV(p, z0));
                    top0 = EfCam(EfV(p, z1));
                }
                Vector3 foot1 = EfCam(EfV(q, z0)), top1 = EfCam(EfV(q, z1));
                EfQuadCam(foot0, foot1, top1, top0, dark, dark, lit, lit);
                foot0 = foot1; top0 = top1; had = w;
                V2 at = c + v * (r + thick * 0.5f);
                Vector3 t1 = EfCam(EfV(at, z1)), up = EfAcross(EfV(at, z1) - EfV(c + u * (r + thick * 0.5f), z1)) * half;
                EfQuadCam(t0 + up, t1 + up, t1 - up, t0 - up, ink, ink, ink, ink);
                EfSolidDone();
                u = v;
                t0 = t1;
            }
        }

        /// A straight slab standing on the floor from a to b, `thick` px deep round that line. False outside the 3D view.
        bool EfSlab(V2 a, V2 b, float thick, float z0, float z1, Rgba col, Rgba rim)
        {
            if (!Ef3D)
                return false;
            V2 d = b - a;
            float l = d.Length;
            if (l < 0.2f || col.A <= 0.01f || z1 <= z0)
                return true;
            V2 n = d.Orthogonal() / l * (thick * 0.5f);
            EfBlock(a - n, b - n, b + n, a + n, z0, z1, V2.Zero, V2.Zero, col, rim, true, true);
            return true;
        }

        /// A block over the floor quad a b c d (a-b one face, c-d the other), its top shifted by `la` (at a and d) and `lb` (at b and c): the faces
        /// toward the camera, lit, a thin `rim` along its top edges. `ea`, `eb`: draw its ends.
        void EfBlock(V2 a, V2 b, V2 c, V2 d, float z0, float z1, V2 la, V2 lb, Rgba col, Rgba rim, bool ea, bool eb)
        {
            V2 m = (a + b + c + d) * 0.25f;
            EfSolidAt(m);
            Vector3 mid = EfV(m, (z0 + z1) * 0.5f);
            Vector3 a0 = EfV(a, z0), b0 = EfV(b, z0), c0 = EfV(c, z0), d0 = EfV(d, z0), a1 = EfV(a + la, z1), b1 = EfV(b + lb, z1), c1 = EfV(c + lb, z1), d1 = EfV(d + la, z1);
            Rgba low = EfShade(col, 0.72f);
            EfFace(a0, b0, b1, a1, mid, low, col);
            EfFace(c0, d0, d1, c1, mid, low, col);
            if (ea)
                EfFace(d0, a0, a1, d1, mid, low, col);
            if (eb)
                EfFace(b0, c0, c1, b1, mid, low, col);
            EfFace(a1, b1, c1, d1, mid, col, col);
            if (rim.A > 0.01f)
            {
                Vector3 up = EfAcross(b1 - a1) * 0.9f;
                Color ink = EfInk(rim);
                Vector3 p = EfCam(a1), q = EfCam(b1), g = EfCam(d1), h = EfCam(c1);
                EfQuadCam(p + up, q + up, q - up, p - up, ink, ink, ink, ink);
                EfQuadCam(g + up, h + up, h - up, g - up, ink, ink, ink, ink);
            }
            EfSolidDone();
        }

        /// A four-cornered facet, `low` along a-b and `high` along c-d.
        void EfFace(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 mid, Rgba low, Rgba high)
        {
            EfFacet(a, b, c, mid, low, low, high, 0.15f);
            EfFacet(a, c, d, mid, low, high, high, 0.15f);
        }

        /// A spot on the outer face of the plate PlatePt lays out (x -8 to 8 is its height), for its crest and its cracks.
        Vector3 EfOnPlate(V2 c, V2 radial, V2 tang, float ca, float sa, float x, float y, float tall) => EfV(PlatePt(c, radial, tang, ca, sa, 5f, y), 3f + (x + 8f) / 16f * tall);

        /// A curved shield of light standing `z0` to `z1` along a circle, from angle a0 over `sweep`: clear at its foot, bright round its edges.
        void EfShield(V2 c, float r, float a0, float sweep, float z0, float z1, Rgba col, Rgba rim, float w = 2.4f, int segs = 14)
        {
            if (!Ef3D)
                return;
            for (int i = 0; i < segs; i++)
            {
                float u = a0 + sweep * i / segs, v = a0 + sweep * (i + 1) / segs;
                V2 a = c + V2.FromAngle(u) * r, b = c + V2.FromAngle(v) * r;
                EfSheet(a, b, z0, (z0 + z1) * 0.5f, col.WithAlpha(col.A * 0.75f), col.WithAlpha(col.A * 0.55f));
                EfSheet(a, b, (z0 + z1) * 0.5f, z1, col.WithAlpha(col.A * 0.55f), col.Mix(Rgba.White, 0.25f));
                EfStick(EfV(a, z1), EfV(b, z1), w, w, rim, rim);
                EfStick(EfV(a, z0), EfV(b, z0), w * 0.7f, w * 0.7f, rim.WithAlpha(rim.A * 0.7f), rim.WithAlpha(rim.A * 0.7f));
            }
            for (int k = 0; k <= 1; k++)
            {
                V2 e = c + V2.FromAngle(a0 + sweep * k) * r;
                EfStick(EfV(e, z0), EfV(e, z1), w * 1.3f, w * 1.3f, rim, rim);
            }
        }

        /// A hex cage round `c`: six posts `h` high with a hoop at their feet and their tops.
        void EfCage(V2 c, float r, float h, float w, Rgba col, Rgba post)
        {
            for (int i = 0; i < 6; i++)
            {
                V2 a = c + V2.FromAngle(i * MathX.Tau / 6f) * r, b = c + V2.FromAngle((i + 1) * MathX.Tau / 6f) * r, m = c + V2.FromAngle(i * MathX.Tau / 6f) * (r * 0.8f), n = c + V2.FromAngle((i + 1) * MathX.Tau / 6f) * (r * 0.8f);
                EfStick(EfV(a, 0f), EfV(a, h * 0.7f), w * 1.3f, w, post, post);
                EfStick(EfV(a, h * 0.7f), EfV(m, h), w, w, post, post);
                EfStick(EfV(a, 1f), EfV(b, 1f), w, w, col, col);
                EfStick(EfV(m, h), EfV(n, h), w, w, col, col);
                EfSheet(a, b, 0f, h * 0.7f, col.WithAlpha(col.A * 0.22f), col.WithAlpha(0f));
            }
        }

        /// A sheet of light, water or wind standing on the floor from a to b, from z0 to z1: `low` at its foot, `high` at its top, leaning by `lean`.
        void EfSheet(V2 a, V2 b, float z0, float z1, Rgba low, Rgba high, V2 lean = default(V2))
        {
            if (!Ef3D || low.A + high.A <= 0.01f)
                return;
            EfSolidAt((a + b) * 0.5f);
            Color l = EfInk(low), h = EfInk(high);
            EfQuadCam(EfCam(EfV(a, z0)), EfCam(EfV(b, z0)), EfCam(EfV(b + lean, z1)), EfCam(EfV(a + lean, z1)), l, l, h, h);
            EfSolidDone();
        }
    }
}
