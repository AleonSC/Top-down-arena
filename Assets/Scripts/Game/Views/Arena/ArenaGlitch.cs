using UnityEngine;

namespace Arena
{
    /// A themed arena (ArenaKit.cs) as a program the old computer runs: it renders in from a hologram as a boss's stretch starts, slips a little
    /// between waves, and crashes back to a glitching hologram when the boss dies. Drawing only: the walls stand and stop shots all along.
    /// This file draws a piece at its stage; ArenaCrash.cs starts it all from the run's state. Previews: `ARGLITCH=... Tools/Preview/shot.sh` (ShotGlitch.cs).
    public partial class ArenaApp
    {
        public enum ArHoloLook { Signal, Wire, Corrupt }  // the hologram: torn scanlines, bare vector lines, wrong pictures
        public enum ArLoadLook { Sweep, Tiles, Print }    // rendering in: wire, clay, picture outward; piece by piece; up from the floor
        public static ArHoloLook ArHolo = ArHoloLook.Signal;
        public static ArLoadLook ArLoad3 = ArLoadLook.Sweep;
        public static float ArCrashAge = -1f, ArLoadAge = -1f, ArRippleAge = -1f;  // seconds since the boss died, the next stretch began, a wave was cleared (-1: not)
        public static float ArUnstable;   // between waves: how much slips, 0..1 as the boss gets near
        public static V2 ArCrashAt, ArLoadFrom;

        enum ArKind { Made, Torn, Holo, Clay }

        /// How a piece looks now: Dim its light (1: its lamps on), Flash a front passing over it, Cut how far up it's printed (Holo above; 0: all of it as Kind says).
        struct ArStage { public ArKind Kind; public float Dim, Flash, Cut; }

        static bool ArFxOn => ArCrashAge >= 0f || ArLoadAge >= 0f || ArRippleAge >= 0f || ArUnstable > 0f;
        /// The whole arena is a hologram (the ground past its edge and the props go by this).
        static bool ArAllHolo => ArLoadAge >= 0f ? ArLoadAge < 0.25f : ArCrashAge > 0.5f;

        const float ArCrashSpeed = 950f, ArRippleSpeed = 1900f, ArSweepSpeed = 560f;
        const float ArCrashed = 3f;  // seconds: by now all of it is down, however far
        float arSweep = ArSweepSpeed;  // (faster over a big map: ArLoadStart)
        bool arCalm;     // Reduced effects: a plain fade to the hologram and back, which holds still
        float arDim = 1f;  // the light on the piece being drawn

        static float ArSmooth(float a, float b, float v) { v = Mathf.Clamp01((v - a) / (b - a)); return v * v * (3f - 2f * v); }

        /// A steady 0..1 for a place in this stretch of time (`rate` a second), each place on its own beat; u: how far through it.
        static float ArBeat(float x, float y, float rate, int k, out float u)
        {
            float t = Time.time * rate + ArDice(x, y, k) * 7f;
            int n = Mathf.FloorToInt(t);
            u = t - n;
            return ArDice(x + n * 37f, y - n * 11f, k + 1);
        }

        ArStage ArStageAt(float x, float y, bool floor)
        {
            var s = new ArStage { Kind = ArKind.Made, Dim = 1f };
            float px = Mathf.Floor((x + 1f) / ArHalf) * ArHalf, py = Mathf.Floor((y + 1f) / ArHalf) * ArHalf, dice = ArDice(px, py, 61);
            if (arCalm)
            {
                bool holo = ArLoadAge >= 0f ? ArLoadAge < 0.4f : ArCrashAge >= 0.5f;
                s.Kind = holo ? ArKind.Holo : ArKind.Made;
                s.Dim = ArLoadAge >= 0f ? holo ? 1f - ArLoadAge / 0.4f : ArSmooth(0.4f, 1.1f, ArLoadAge) : ArCrashAge < 0f ? 1f : holo ? ArSmooth(0.5f, 1.1f, ArCrashAge) : 1f - ArCrashAge / 0.5f;
                return s;
            }
            if (ArLoadAge >= 0f)
            {
                float d = (new V2(x, y) - ArLoadFrom).Length, a;
                switch (ArLoad3)
                {
                    case ArLoadLook.Tiles:
                        a = ArLoadAge - dice * 0.95f - d / 1500f;
                        if (a < 0f) { s.Kind = ArKind.Holo; return s; }
                        s.Flash = 1f - ArSmooth(0f, 0.22f, a);
                        s.Dim = ArLampsUp(ArLoadAge - 1.35f - d / 1400f, dice);
                        return s;
                    case ArLoadLook.Print:
                        a = ArLoadAge - d / 700f - dice * 0.06f;
                        if (a < 0f) { s.Kind = ArKind.Holo; return s; }
                        s.Dim = ArLampsUp(a - 0.95f, dice);
                        if (floor) { s.Flash = 1f - ArSmooth(0f, 0.2f, a); return s; }
                        s.Cut = Mathf.Min(1f, a / 0.62f);
                        if (s.Cut >= 1f) { s.Cut = 0f; s.Flash = 0.5f * (1f - ArSmooth(0.62f, 0.8f, a)); }
                        return s;
                    default:
                        a = ArLoadAge - d / arSweep - dice * 0.10f;
                        if (a < 0f) { s.Kind = ArKind.Holo; return s; }
                        s.Flash = 1f - ArSmooth(0f, 0.16f, a);
                        if (a < 0.42f && !ArPlain) { s.Kind = ArKind.Clay; return s; }
                        if (!ArPlain) s.Flash = 0.35f * (1f - ArSmooth(0.42f, 0.54f, a));
                        s.Dim = ArLampsUp(a - 0.85f, dice);
                        return s;
                }
            }
            if (ArCrashAge >= 0f)
            {
                float a = ArCrashAge > ArCrashed ? 9f : ArCrashAge - (new V2(x, y) - ArCrashAt).Length / ArCrashSpeed;
                if (a < 0f)
                    return s;
                s.Flash = 0.9f * (1f - ArSmooth(0f, 0.16f, a));
                s.Kind = a < 0.16f + dice * 0.34f ? ArKind.Torn : ArKind.Holo;
                return s;
            }
            if (floor)
                return s;  // (between waves the floor stays as it is: pickups and building read over it)
            if (ArRippleAge >= 0f)
            {
                float a = ArRippleAge - (new V2(x, y) - ArLoadFrom).Length / ArRippleSpeed;
                if (a >= 0f && a < 0.13f) { s.Kind = ArKind.Torn; s.Flash = 0.3f * (1f - a / 0.13f); return s; }
            }
            if (ArUnstable > 0f)
            {
                // One panel now and then at first; near the boss whole stretches of wall at a time.
                float wide = Mathf.Lerp(72f, 216f, ArUnstable), cx = Mathf.Floor(x / wide), cy = Mathf.Floor(y / wide);
                float odds = ArBeat(cx * 71f, cy * 53f, 0.8f, 71, out float u);
                if (odds < Mathf.Lerp(0.02f, 0.26f, ArUnstable) && dice > 0.25f * ArUnstable)
                {
                    float at = u / 0.8f - dice * 0.12f, len = Mathf.Lerp(0.3f, 0.85f, ArUnstable);
                    if (at >= 0f && at < len)
                        s.Kind = at < 0.09f || at > len - 0.09f ? ArKind.Torn : ArKind.Holo;
                }
            }
            return s;
        }

        /// The lamps coming on `a` seconds after a piece is there: dark, one soft dip, then full.
        static float ArLampsUp(float a, float dice)
        {
            a -= dice * 0.2f;
            const float dark = 0.42f;
            if (a <= 0f) return dark;
            float up = a < 0.1f ? a / 0.1f * 0.8f : a < 0.24f ? 0.8f - 0.45f * ArSmooth(0.1f, 0.24f, a) : 0.35f + 0.65f * ArSmooth(0.24f, 0.5f, a);
            return Mathf.Lerp(dark, 1f, up);
        }

        // --- Drawing a piece at its stage ---------------------------------------------------------------------------------------------------

        static readonly Color ArGlass = new Color(0.373f, 0.941f, 1f), ArFringe = new Color(1f, 0.22f, 0.72f), ArVoid = new Color(0.055f, 0.105f, 0.135f);

        void ArPutAs(ArPiece p, in ArStage s)
        {
            bool dressing = p.Solid && !p.Top;  // (a lamp)
            arDim = s.Dim;
            switch (s.Kind)
            {
                case ArKind.Made:
                    if (ArPlain) ArPutPlain(p, s.Dim);  // (ArenaCrash.cs)
                    else if (s.Cut > 0f && !p.Top) { if (!dressing) ArPutPrinted(p, s.Cut); }
                    else if (s.Cut > 0f) { arDim = 1f; ArPutHolo(p); }
                    else ArPutPiece(p);
                    break;
                case ArKind.Torn:
                    if (dressing) break;
                    if (ArPlain) ArPutPlainTorn(p); else if (p.Top) ArPutPiece(p); else ArPutTorn(p, 14f);
                    break;
                case ArKind.Clay: ArPutClay(p); break;
                default:
                    if (!dressing) ArPutHolo(p);
                    break;
            }
            arDim = 1f;
            if (s.Flash > 0.02f && !dressing)
                ArPutFlash(p, s.Flash);
        }

        void ArTri2(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color col)
        {
            glCur = col;
            PvVtx(a); PvVtx(b); PvVtx(c);
            PvVtx(a); PvVtx(c); PvVtx(d);
        }

        /// A flat box z up (a wall's top, a slab).
        void ArFlat(float x0, float y0, float x1, float y1, float z, Color c) => ArTri2(PvToCam(x0, y1, z), PvToCam(x1, y1, z), PvToCam(x1, y0, z), PvToCam(x0, y0, z), c);

        /// A line on a wall's face from (s, z) to (s1, z1), s along it.
        void ArFaceLine(ArPiece p, float s, float z, float s1, float z1, float half, Color c)
        {
            V2 t = (p.Q - p.P).Normalized();
            float ds = s1 - s, dz = z1 - z, l = Mathf.Max(0.01f, Mathf.Sqrt(ds * ds + dz * dz)), ns = -dz / l * half, nz = ds / l * half;
            ArTri2(ArOnFace(p, t, s - ns, z - nz), ArOnFace(p, t, s1 - ns, z1 - nz), ArOnFace(p, t, s1 + ns, z1 + nz), ArOnFace(p, t, s + ns, z + nz), c);
        }

        /// Just off a wall's face, u along it (t), z up.
        Vector3 ArOnFace(ArPiece p, V2 t, float u, float z) => PvToCam(p.P.X + t.X * u + p.Out.X * 0.3f, p.P.Y + t.Y * u + p.Out.Y * 0.3f, z);

        /// A band of a face, z0..z1, slid `off` along it.
        void ArFaceBand(ArPiece p, float z0, float z1, float off, Color c)
        {
            V2 t = (p.Q - p.P).Normalized() * off;
            PvWallQuad(p.P + t, p.Q + t, Mathf.Max(0f, z0), Mathf.Min(PvWallH, z1), c);
        }

        /// From here what's drawn adds its light, until `pvGlowNow` is put back to what this gives.
        bool ArGlow()
        {
            bool was = pvGlowNow;
            pvGlowNow = true;
            return was;
        }

        void ArPutFlash(ArPiece p, float k)
        {
            var c = Color.Lerp(ArGlass, Color.white, 0.35f).WithAlpha(0.46f * k);
            {
                bool was = ArGlow();
                if (p.Top) ArFlat(p.X0, p.Y0, p.X1, p.Y1, PvWallH, c.WithAlpha(c.a * 0.8f));
                else PvWallQuad(p.P, p.Q, 0f, PvWallH, c);
                pvGlowNow = was;
            }
        }

        /// Not coloured in yet: its shape in plain grey, lit, with the mesh's lines on it.
        void ArPutClay(ArPiece p)
        {
            var mesh = ArGlass.WithAlpha(0.32f);
            for (int i = 0; i < p.Quads.Count; i++)
            {
                var q = p.Quads[i];
                if (p.Solid && !p.Top && q.Out.z <= 0.5f && ArBack(PvToCam(q.A.x, q.A.y, q.A.z), PvToCam(q.B.x, q.B.y, q.B.z), PvToCam(q.D.x, q.D.y, q.D.z)))
                    continue;
                if (q.U0 < 0f)
                    continue;  // (paint)
                if (q.Out.x != 0f || q.Out.y != 0f || q.Out.z != 0f)
                {
                    float k = q.U0 > 0f && pvGpu ? 1.05f : 0.55f;
                    q.La = ArGrey(q.La, k); q.Lb = ArGrey(q.Lb, k); q.Lc = ArGrey(q.Lc, k); q.Ld = ArGrey(q.Ld, k);
                }
                q.U0 = 0f;
                arDim = 0.72f;
                ArPut(q);
            }
            if (p.Solid && !p.Top)
                return;
            if (p.Top)
                ArTopLines(p, mesh, 0.8f);
            else
            {
                float w = (p.Q - p.P).Length;
                ArFaceLine(p, 0f, 0f, 0f, PvWallH, 0.7f, mesh); ArFaceLine(p, 0f, 36f, w, 36f, 0.6f, mesh); ArFaceLine(p, 0f, 0f, w, PvWallH, 0.5f, mesh.WithAlpha(0.2f));
            }
        }

        static Color ArGrey(Color c, float k)
        {
            float g = (c.r + c.g + c.b) / 3f * k;
            return new Color(g * 0.94f, g * 0.98f, g * 1.06f, c.a);
        }

        void ArTopLines(ArPiece p, Color c, float half)
        {
            ArFlat(p.X0, p.Y0, p.X0 + half * 2f, p.Y1, PvWallH, c);
            ArFlat(p.X0, p.Y0, p.X1, p.Y0 + half * 2f, PvWallH, c);
        }

        /// Printed `cut` of the way up: the picture below, the hologram above, a bright line where it's at.
        void ArPutPrinted(ArPiece p, float cut)
        {
            float dim = arDim;
            arDim = 1f;
            ArPutHolo(p);
            arDim = dim;
            float z = cut * PvWallH;
            foreach (var q in p.Quads)
                if (q.C.z > q.A.z && q.A.z < z)
                    ArPut(ArBandOf(q, 0f, Mathf.Min(1f, (z - q.A.z) / (q.C.z - q.A.z)), 0f, 0f));
            { bool was = ArGlow(); ArFaceBand(p, z - 2f, z + 1.5f, 0f, Color.white.WithAlpha(0.9f)); ArFaceBand(p, z - 10f, z + 5f, 0f, ArGlass.WithAlpha(0.35f)); pvGlowNow = was; }
        }

        /// A face quad's stretch f0..f1 of the way up, slid `off` along the wall, its picture slid by `du` of the sheet.
        ArQuad ArBandOf(ArQuad q, float f0, float f1, float off, float du)
        {
            var r = q;
            Vector3 way = (q.B - q.A).normalized * off + q.Out * 0.2f;
            r.A = Vector3.Lerp(q.A, q.D, f0) + way; r.D = Vector3.Lerp(q.A, q.D, f1) + way;
            r.B = Vector3.Lerp(q.B, q.C, f0) + way; r.C = Vector3.Lerp(q.B, q.C, f1) + way;
            r.La = Color.Lerp(q.La, q.Ld, f0); r.Ld = Color.Lerp(q.La, q.Ld, f1);
            r.Lb = Color.Lerp(q.Lb, q.Lc, f0); r.Lc = Color.Lerp(q.Lb, q.Lc, f1);
            if (q.U0 > 0f)
            {
                r.V0 = Mathf.Lerp(q.V0, q.V1, f0); r.V1 = Mathf.Lerp(q.V0, q.V1, f1);
                r.U0 = Mathf.Clamp(q.U0 + du, 0.001f, 0.999f); r.U1 = Mathf.Clamp(q.U1 + du, 0.001f, 0.999f);
            }
            return r;
        }

        /// Its picture pulled apart: rows of it slid along the wall, their edges in cyan and magenta.
        void ArPutTorn(ArPiece p, float most)
        {
            ArFaceBand(p, 0f, PvWallH, 0f, ArVoid);
            foreach (var q in p.Quads)
            {
                if (q.C.z <= q.A.z)
                    continue;
                bool shade = q.U0 == 0f;
                int rows = shade ? 1 : 3;
                for (int k = 0; k < rows; k++)
                {
                    float z = Mathf.Lerp(q.A.z, q.C.z, (k + 0.5f) / rows), row = Mathf.Floor(z / 8f), d = ArBeat(row * 19f, Mathf.Floor(p.Mid.y / 72f) * 7f, 11f, 81, out _);
                    float off = shade || d < 0.35f ? 0f : (d - 0.67f) * 3f * most;
                    ArPut(ArBandOf(q, (float)k / rows, (k + 1f) / rows, off, 0f));
                    if (Mathf.Abs(off) > most * 0.45f)
                    {
                        float z0 = Mathf.Lerp(q.A.z, q.C.z, (float)k / rows), z1 = Mathf.Lerp(q.A.z, q.C.z, (k + 1f) / rows);
                        { bool was = ArGlow(); ArFaceBand(p, z0, z1, off * 1.6f, ArGlass.WithAlpha(0.22f)); ArFaceBand(p, z0, z1, -off, ArFringe.WithAlpha(0.18f)); pvGlowNow = was; }
                    }
                }
            }
        }

        // --- The hologram -------------------------------------------------------------------------------------------------------------------

        void ArPutHolo(ArPiece p)
        {
            float px = Mathf.Floor((p.Mid.x + 1f) / ArPanel), py = Mathf.Floor((p.Mid.y + 1f) / ArPanel);
            if (ArHolo == ArHoloLook.Corrupt)
            {
                // Each panel on its own beat: hologram, a picture from somewhere else on the sheet, its own torn, or nothing there but the error's chequers.
                float d = ArBeat(px * 31f, py * 17f, 0.7f, 91, out float u);
                if (d < 0.30f && !p.Top) { ArPutWrong(p, d / 0.30f); return; }
                if (d > 0.88f && !p.Top) { arDim = 0.5f; ArPutTorn(p, 26f); arDim = 1f; return; }
                if (d > 0.855f) { ArPutMissing(p); return; }
                if (d < 0.22f) { arDim = 0.45f; ArPutPiece(p); arDim = 1f; return; }
            }
            bool wire = ArHolo == ArHoloLook.Wire;
            // Its brightness: a slow shimmer, now and then a stretch of wall sagging for a moment.
            float sag = ArBeat(px * 13f, py * 29f, 1.7f, 95, out float v);
            float on = 0.88f + 0.12f * Mathf.Sin(Time.time * 5f + px * 1.7f + py * 2.3f);
            if (sag < 0.09f)
                on *= 1f - 0.6f * ArSmooth(0f, 0.15f, v) * (1f - ArSmooth(0.6f, 0.8f, v));
            if (arCalm)
                on = 0.92f * arDim;
            if (p.Top) { ArHoloTop(p, on, wire); return; }
            float side = 0.75f + 0.25f * Mathf.Abs(p.Out.X), w = (p.Q - p.P).Length;
            var ink = ArGlass.WithAlpha(0.85f * on);
            if (wire)
            {
                ArFaceBand(p, 0f, PvWallH, 0f, new Color(0.022f, 0.045f, 0.07f, 1f));
                { bool was = ArGlow(); ArFaceBand(p, 0f, PvWallH, 0f, ArGlass.WithAlpha(0.035f * on * side)); pvGlowNow = was; }
                // The mesh: its edges and one diagonal a square; now and then a corner jumps out of place, or a line drops out.
                float jump = ArBeat(p.Mid.x, p.Mid.y, 2.4f, 97, out float j), off = jump < 0.08f && j < 0.4f ? (jump / 0.08f - 0.5f) * 60f : 0f;
                bool gone = jump > 0.93f;
                float mid = 36f + off;
                {
                    bool was = ArGlow();
                    ArFaceLine(p, 0f, PvWallH - 1f, w, PvWallH - 1f, 3.2f, ink.WithAlpha(0.16f * on));
                    ArFaceLine(p, 0f, 0f, 0f, PvWallH, 0.8f, ink.WithAlpha(0.55f * on));
                    if (!gone)
                    {
                        ArFaceLine(p, 0f, mid, w, 36f, 0.7f, ink.WithAlpha(0.34f * on));
                        ArFaceLine(p, 0f, 0f, w, 36f, 0.6f, ink.WithAlpha(0.24f * on));
                        ArFaceLine(p, 0f, mid, w, PvWallH, 0.6f, ink.WithAlpha(0.24f * on));
                        ArFaceLine(p, -1.6f, mid, 1.6f, mid, 1.6f, Color.white.WithAlpha(0.5f * on));
                    }
                    pvGlowNow = was;
                }
                float apart = ArBeat(Mathf.Floor(p.Mid.x / 200f) * 23f, Mathf.Floor(p.Mid.y / 200f) * 41f, 1.6f, 107, out float ap);
                if (apart < 0.26f && ap < 0.45f)
                    {
                        bool was = ArGlow();
                        var m = ArFringe.WithAlpha(0.7f);
                        ArFaceLine(p, 4f, 0f, 4f, PvWallH, 0.8f, m); ArFaceLine(p, 4f, 33f, w + 4f, 33f, 0.8f, m); ArFaceLine(p, 4f, 0f, w + 4f, 33f, 0.7f, m); ArFaceLine(p, 4f, PvWallH - 5f, w + 4f, PvWallH - 5f, 1.1f, m);
                        pvGlowNow = was;
                    }
                ArFaceLine(p, 0f, PvWallH - 1.1f, w, PvWallH - 1.1f, 1.1f, ink);
                ArFaceLine(p, 0f, 1f, w, 1f, 0.9f, ink.WithAlpha(0.6f * on));
                return;
            }
            ArFaceBand(p, 0f, PvWallH, 0f, new Color(ArVoid.r * 1.3f * side * (0.6f + 0.4f * on), ArVoid.g * 1.75f * side * (0.6f + 0.4f * on), ArVoid.b * 1.75f * side * (0.6f + 0.4f * on), 1f));
            float run = arCalm ? 0f : Mathf.Repeat(Time.time * 9f, 6f), t = Time.time;
            for (float z = run - 6f; z < PvWallH; z += 6f)
                if (z > -1f)
                    ArFaceBand(p, z, z + 1.7f, 0f, ArGlass.WithAlpha(0.2f * on * side));
            if (!arCalm)
                ArHoloNoise(p, on, t);
            { bool was = ArGlow(); ArFaceBand(p, PvWallH - 5.4f, PvWallH - 3f, 0f, ArFringe.WithAlpha(0.38f * on)); pvGlowNow = was; }
            ArFaceBand(p, PvWallH - 2.6f, PvWallH, 0f, ink);
            ArFaceBand(p, 0f, 2.2f, 0f, ink.WithAlpha(0.4f * on));
            ArFaceLine(p, 0f, 0f, 0f, PvWallH, 0.6f, ink.WithAlpha(0.16f * on));
        }

        /// The bad signal: a bar rolling up it, rows torn out, blocks of noise.
        void ArHoloNoise(ArPiece p, float on, float t)
        {
            float bar = Mathf.Repeat(t * 46f + (p.Mid.x + p.Mid.y) * 0.02f, 150f);
            if (bar < PvWallH + 14f)
            {
                bool was = ArGlow();
                ArFaceBand(p, bar - 14f, bar, 0f, ArGlass.WithAlpha(0.17f * on));
                pvGlowNow = was;
            }
            // A row torn out along a stretch of wall, its two colours apart.
            float tear = ArBeat(Mathf.Floor(p.Mid.x / 180f) * 23f, Mathf.Floor(p.Mid.y / 180f) * 41f, 1.9f, 99, out float into);
            if (tear < 0.34f && into < 0.5f)
            {
                float z0 = 5f + tear / 0.34f * 48f + Mathf.Floor(into * 9f) * 3f, bit = ArBeat(p.Mid.x, p.Mid.y, 9f, 101, out _), a = 0.18f + 0.5f * bit;
                ArFaceBand(p, z0 - 1f, z0 + 10f, 0f, ArVoid);
                {
                    bool was = ArGlow();
                    ArFaceBand(p, z0 + 4f, z0 + 9f, 0f, ArGlass.WithAlpha(a)); ArFaceBand(p, z0, z0 + 4f, 0f, ArFringe.WithAlpha(a * 0.8f));
                    if (bit > 0.6f) ArFaceBand(p, z0 + 13f, z0 + 15f, 0f, ArGlass.WithAlpha(0.35f));
                    if (bit < 0.3f) ArFaceBand(p, z0 - 6f, z0 - 4f, 0f, ArFringe.WithAlpha(0.3f));
                    pvGlowNow = was;
                }
            }
            // Blocks of noise, a few at a time.
            float speck = ArBeat(p.Mid.x * 1.3f, p.Mid.y * 0.7f, 3.1f, 103, out float sp);
            if (speck < 0.05f && sp < 0.5f)
            {
                float z = 8f + ArDice(p.Mid.x, p.Mid.y + Mathf.Floor(Time.time * 3f), 7) * 44f;
                V2 m = V2.Lerp(p.P, p.Q, 0.3f + speck * 6f);
                { bool was = ArGlow(); PvWallQuad(p.P, m, z, z + 12f, ArGlass.WithAlpha(0.30f)); PvWallQuad(m, p.Q, z - 6f, z + 4f, ArGlass.WithAlpha(0.18f)); pvGlowNow = was; }
            }
        }

        void ArHoloTop(ArPiece p, float on, bool wire)
        {
            var fill = wire ? new Color(0.03f, 0.06f, 0.085f, 1f) : new Color(ArVoid.r * 1.25f, ArVoid.g * 1.25f, ArVoid.b * 1.3f, 1f);
            for (int i = 0; i < p.Quads.Count; i++)
            {
                var q = p.Quads[i];
                if (q.Out.z > 0.5f && (q.U0 != 0f || i == 0 || p.Round > 0f))
                    ArTri2(PvToCam(q.A.x, q.A.y, q.A.z), PvToCam(q.B.x, q.B.y, q.B.z), PvToCam(q.C.x, q.C.y, q.C.z), PvToCam(q.D.x, q.D.y, q.D.z), fill);
            }
            if (wire && p.Round == 0f)
                {
                    bool was = ArGlow();
                    ArTopLines(p, ArGlass.WithAlpha(0.3f * on), 0.6f);
                    Vector3 a = PvToCam(p.X0, p.Y0, PvWallH), b = PvToCam(p.X1, p.Y1, PvWallH);
                    ArTri2(a, PvToCam(p.X0 + 1.4f, p.Y0, PvWallH), b, PvToCam(p.X1 - 1.4f, p.Y1, PvWallH), ArGlass.WithAlpha(0.2f * on));
                    pvGlowNow = was;
                }
            for (int i = 1; i < p.Bare; i++)  // its open edges
            {
                var q = p.Quads[i];
                if (q.U0 == 0f)
                    ArTri2(PvToCam(q.A.x, q.A.y, q.A.z), PvToCam(q.B.x, q.B.y, q.B.z), PvToCam(q.C.x, q.C.y, q.C.z), PvToCam(q.D.x, q.D.y, q.D.z), ArGlass.WithAlpha((wire ? 0.8f : 0.6f) * on));
            }
        }

        /// A picture that isn't this wall's, washed in the hologram's colour.
        void ArPutWrong(ArPiece p, float pick)
        {
            ArFaceBand(p, 0f, PvWallH, 0f, ArVoid);
            float du = (pick - 0.5f) * 0.9f;
            foreach (var q in p.Quads)
            {
                if (q.U0 <= 0f || q.C.z <= q.A.z)
                    continue;
                var r = ArBandOf(q, 0f, 1f, 0f, Mathf.Repeat(q.U0 + du, 0.92f) - q.U0);
                float dv = Mathf.Repeat(q.V0 + pick * 0.7f, 0.85f) - q.V0;
                r.V0 = Mathf.Clamp(q.V0 + dv, 0.001f, 0.999f); r.V1 = Mathf.Clamp(q.V1 + dv, 0.001f, 0.999f);
                r.La = ArCold(r.La); r.Lb = ArCold(r.Lb); r.Lc = ArCold(r.Lc); r.Ld = ArCold(r.Ld);
                ArPut(r);
            }
            { bool was = ArGlow(); ArFaceBand(p, 0f, PvWallH, 0f, ArGlass.WithAlpha(0.07f)); pvGlowNow = was; }
            ArFaceBand(p, PvWallH - 2.6f, PvWallH, 0f, ArGlass.WithAlpha(0.8f));
        }

        static Color ArCold(Color c) { float g = (c.r + c.g + c.b) / 3f; return new Color(g * 0.45f, g * 1.0f, g * 1.2f, c.a); }

        /// No picture at all: black and magenta chequers.
        void ArPutMissing(ArPiece p)
        {
            Color a = new Color(0.03f, 0.02f, 0.04f, 1f), b = new Color(0.40f, 0.05f, 0.34f, 1f);
            if (p.Top)
            {
                float mx = (p.X0 + p.X1) * 0.5f, my = (p.Y0 + p.Y1) * 0.5f;
                ArFlat(p.X0, p.Y0, p.X1, p.Y1, PvWallH, a); ArFlat(p.X0, p.Y0, mx, my, PvWallH, b); ArFlat(mx, my, p.X1, p.Y1, PvWallH, b);
                return;
            }
            ArFaceBand(p, 0f, PvWallH, 0f, a);
            V2 m = (p.P + p.Q) * 0.5f;
            for (int k = 0; k < 4; k++)
                PvWallQuad((k & 1) == 0 ? p.P : m, (k & 1) == 0 ? m : p.Q, k * 18f, (k + 1) * 18f, b);
        }

        // --- The floor ----------------------------------------------------------------------------------------------------------------------

        void ArPutSlab(ArPiece p)
        {
            ArQuad first = p.Quads[0], last = p.Quads[p.Quads.Count - 1];
            float x0 = first.A.x, y0 = first.D.y, x1 = last.B.x, y1 = last.A.y;
            var s = ArStageAt((x0 + x1) * 0.5f, (y0 + y1) * 0.5f, true);
            bool wire = ArHolo == ArHoloLook.Wire;
            if (s.Kind == ArKind.Holo && ArHolo == ArHoloLook.Corrupt && ArBeat(x0, y0, 0.5f, 111, out _) < 0.3f) { s.Kind = ArKind.Made; s.Dim = 0.36f; }
            arDim = s.Dim;
            if (s.Kind == ArKind.Holo)
            {
                float d = ArBeat(x0, y0, 0.9f, 113, out float u), lit = d < 0.05f ? Mathf.Sin(u * 3.14f) : 0f;
                float there = arCalm && ArPlain ? s.Dim : 1f;  // (over the plain floor)
                ArFlat(x0, y0, x1, y1, 0f, (wire ? new Color(0.014f, 0.026f, 0.045f) : new Color(0.03f, 0.05f, 0.072f)).WithAlpha(there));
                var line = ArGlass.WithAlpha((wire ? 0.26f : 0.15f) * s.Dim);
                ArFlat(x0, y0, x0 + 1.2f, y1, 0f, line); ArFlat(x0, y0, x1, y0 + 1.2f, 0f, line);
                if (wire) { ArFlat(x0 - 3f, y0 - 0.2f, x0 + 4.2f, y0 + 1.4f, 0f, ArGlass.WithAlpha(0.6f)); ArFlat(x0 - 0.2f, y0 - 3f, x0 + 1.4f, y0 + 4.2f, 0f, ArGlass.WithAlpha(0.6f)); }
                if (lit > 0.02f && !arCalm)
                    { bool was = ArGlow(); ArFlat(x0, y0, x1, y1, 0f, ArGlass.WithAlpha(0.09f * lit)); pvGlowNow = was; }
            }
            else if (!ArPlain)  // (the plain floor is down already: DrawFloorGrid)
                foreach (var q0 in p.Quads)
                {
                    var q = q0;
                    if (s.Kind == ArKind.Clay)
                    {
                        float k = pvGpu ? 0.8f : 0.45f;
                        q.La = ArGrey(q.La, k); q.Lb = ArGrey(q.Lb, k); q.Lc = ArGrey(q.Lc, k); q.Ld = ArGrey(q.Ld, k);
                        q.U0 = 0f; arDim = 0.72f;
                    }
                    ArPut(q);
                }
            arDim = 1f;
            if (s.Kind == ArKind.Clay) { var m = ArGlass.WithAlpha(0.26f); ArFlat(x0, y0, x0 + 1.2f, y1, 0f, m); ArFlat(x0, y0, x1, y0 + 1.2f, 0f, m); }
            if (s.Flash > 0.02f)
                { bool was = ArGlow(); ArFlat(x0, y0, x1, y1, 0f, ArGlass.WithAlpha(0.26f * s.Flash)); pvGlowNow = was; }
        }
    }
}
