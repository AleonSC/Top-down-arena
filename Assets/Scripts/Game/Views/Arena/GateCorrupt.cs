using System.Collections.Generic;
using UnityEngine;

namespace Arena
{
    /// The boss gate (GateHolo.cs) corrupting the arena round it: the arena is a program (ArenaGlitch.cs), and the coming boss breaks it. It spreads out
    /// from the gate in arms while it waits, further as the team fills it, bursts out as it takes them and heals from the rim in.
    ///   3D view     each quarter of a floor slab and each piece of wall in it loses its picture: the wrong one off the sheet, its blocks shuffled, smeared,
    ///               the missing-texture check, bare grey, the hologram under it, or knocked loose (GcStage, GcPutQuarter, GcPutWall). Bits of the floor
    ///               float over it and now and then a corner is flung off into the air (GcLoose).
    ///   from above  the same on the floor's squares, flat (GcFlat)
    ///   both        rows of the floor slipped sideways and dust at the rim (GcRows)
    /// Each piece holds a picture for a second or two; every few seconds a fit shakes them all. Reduced effects: a small patch that holds still.
    /// Drawing only: the walls stand and stop shots all along. Preview: `GATE=0.3 GATEAGE=30 WALLBOSS=<boss> GPU=1` (ShotBossGate.cs).
    public partial class ArenaApp
    {
        const float GcNear = 215f, GcFar = 420f, GcFills = 90f;  // how far it reaches as the gate opens, once it has waited GcCreep seconds, and more with the team in
        const float GcCreep = 20f;
        const int GcWays = 13;            // arms round it
        V2 gcAt;
        float gcReach, gcSeen = -9f;      // px; when it was last set (Time.unscaledTime)
        static readonly Color GcPink = new Color(0.95f, 0.06f, 0.8f), GcInk = new Color(0.015f, 0.01f, 0.02f), GcHole = new Color(0.02f, 0.035f, 0.05f);

        /// Is the gate's corruption on the arena now?
        bool GcOn => gcReach > 1f && Time.unscaledTime - gcSeen < 0.3f;

        /// And is the arena up to be broken (not down as a hologram, or rendering in)?
        bool GcBreaks => GcOn && ArCrashAge < 0f && ArLoadAge < 0f;

        /// How far it reaches now (from DrawBossGate): `age` seconds open, the team's `fill`, `go` as it takes them.
        void GcSpread(V2 at, float open, float age, float fill, float go)
        {
            gcAt = at;
            gcSeen = Time.unscaledTime;
            float r = (Mathf.Lerp(GcNear, GcFar, ArSmooth(0f, GcCreep, age)) + GcFills * fill) * EaseOut3(open);
            if (go > 0f)
                r = Mathf.Lerp(r, 900f, EaseOut3(Mathf.Clamp01(go / 0.3f))) * (1f - ArSmooth(0.35f, 0.95f, go));
            gcReach = FxCalm ? Mathf.Min(r, GcNear + 40f) * 0.9f : r;
        }

        /// How broken a place is: 1 at the gate, 0 past its arms' ends.
        float GcBroken(float x, float y)
        {
            float dx = x - gcAt.X, dy = y - gcAt.Y, d2 = dx * dx + dy * dy, most = gcReach * 1.4f;
            if (d2 > most * most)
                return 0f;
            float way = Mathf.Repeat(Mathf.Atan2(dy, dx) / MathX.Tau, 1f) * GcWays;
            int k = (int)way;
            float f = way - k, far = Mathf.Lerp(GcArm(k), GcArm((k + 1) % GcWays), f * f * (3f - 2f * f));
            return Mathf.Clamp01(1f - Mathf.Sqrt(d2) / (gcReach * far));
        }

        /// How far arm k reaches of the whole: each its own, feeling its way in and out.
        float GcArm(int k)
        {
            float own = ArDice(k * 7, 3, 201);
            return 0.6f + 0.8f * own * own + (FxCalm ? 0f : 0.1f * Mathf.Sin(Time.time * (0.5f + own) + k * 2.4f));
        }

        /// The picture a place is on: a number that changes on its own beat, faster in a fit; `u` how long it's been on it (seconds).
        int GcBeat(float x, float y, int k, out float u)
        {
            u = 1f;
            if (FxCalm)
                return 0;
            float own = ArDice(x, y, k), rate = 0.35f + 0.75f * own, t = Time.time * rate + own * 9f;
            int n = Mathf.FloorToInt(t);
            u = (t - n) / rate;
            int fit = GcFit(out float into);
            if (fit > 0 && ArDice(x, y + fit * 3, k + 5) < 0.4f)  // (in a fit: about half of them flicker)
            {
                n += 1000 + fit * 40 + (int)(into * 13f);
                u = Mathf.Repeat(into, 1f / 13f);
            }
            return n;
        }

        /// Which fit it's having (0: none), and how far into it: one every 3 s or so, a quarter of a second long.
        static int GcFit(out float into)
        {
            const float every = 2.9f;
            float t = Time.time / every;
            int n = Mathf.FloorToInt(t);
            into = (t - n - 0.6f * ArDice(n, 5, 207)) * every;
            return into >= 0f && into < 0.26f ? n + 1 : 0;
        }

        /// How a piece of the arena at x, y is broken by the gate: false if it isn't.
        bool GcStage(float x, float y, bool floor, ref ArStage s)
        {
            float k = GcBroken(x, y);
            if (k <= 0f)
                return false;
            int n = GcBeat(x, y, floor ? 211 : 221, out float u);
            float roll = ArDice(x + n * 31f, y - n * 17f, 213);
            if (roll > (FxCalm ? 0.45f : 0.94f) * ArSmooth(0f, 0.6f, k * (floor ? 1f : 2f)))
                return false;
            float pick = ArDice(x - n * 13f, y + n * 29f, 215);
            s.Kind = pick < 0.22f ? ArKind.Wrong : pick < 0.45f ? ArKind.Blocks : pick < 0.57f ? ArKind.Smear : pick < 0.68f ? ArKind.Missing : pick < 0.76f ? ArKind.Clay
                : pick < 0.87f ? ArKind.Holo : ArKind.Loose;
            if (ArPlain || !pvGpu)  // (no pictures to break)
                s.Kind = pick < 0.35f ? ArKind.Missing : pick < 0.7f || !ArPlain ? ArKind.Holo : floor ? ArKind.Missing : ArKind.Torn;
            if (u < 0.05f && !FxCalm)
                s.Flash = 0.5f;
            return true;
        }

        // --- Pieces with their pictures broken --------------------------------------------------------------------------------------------

        readonly List<ArPic> gcPics = new List<ArPic>();  // the sheet's bigger pictures
        ArTheme gcPicsOf;

        ArPic GcPic(int seed)
        {
            if (gcPicsOf != arHeld)
            {
                gcPicsOf = arHeld;
                gcPics.Clear();
                foreach (var p in arPics.Values)
                    if (!p.Paint && !p.Cut && p.U1 - p.U0 > 0.07f && p.V1 - p.V0 > 0.02f)
                        gcPics.Add(p);
            }
            return gcPics.Count == 0 ? default(ArPic) : gcPics[(int)(ArDice(seed, 17, 219) * gcPics.Count)];
        }

        static bool GcPictured(in ArQuad q) => q.U0 > 0f && q.V0 > 0f && !q.Glow;

        /// A cell of a quad, f0..f1 of the way along it and g0..g1 of the way up.
        static ArQuad GcCell(in ArQuad q, float f0, float f1, float g0, float g1)
        {
            var r = q;
            Vector3 l0 = Vector3.Lerp(q.A, q.D, g0), l1 = Vector3.Lerp(q.A, q.D, g1), m0 = Vector3.Lerp(q.B, q.C, g0), m1 = Vector3.Lerp(q.B, q.C, g1);
            r.A = Vector3.Lerp(l0, m0, f0); r.B = Vector3.Lerp(l0, m0, f1); r.D = Vector3.Lerp(l1, m1, f0); r.C = Vector3.Lerp(l1, m1, f1);
            float f = (f0 + f1) * 0.5f, g = (g0 + g1) * 0.5f;  // (each cell in one light: it's blocks)
            r.La = r.Lb = r.Lc = r.Ld = Color.Lerp(Color.Lerp(q.La, q.Lb, f), Color.Lerp(q.Ld, q.Lc, f), g);
            r.Ga = r.Gb = r.Gc = r.Gd = ArBetween(ArBetween(q.Ga, q.Gb, f), ArBetween(q.Gd, q.Gc, f), g);
            GcCut(q, ref r, f0, f1, g0, g1);
            return r;
        }

        /// The picture `of` has in that cell, on `r`.
        static void GcCut(in ArQuad of, ref ArQuad r, float f0, float f1, float g0, float g1)
        {
            r.U0 = Mathf.Lerp(of.U0, of.U1, f0); r.U1 = Mathf.Lerp(of.U0, of.U1, f1);
            r.V0 = Mathf.Lerp(of.V0, of.V1, g0); r.V1 = Mathf.Lerp(of.V0, of.V1, g1);
            r.Loop = 0f; r.Lean0 = r.Lean1 = 0f;
        }

        /// Lit by nothing but itself, as a picture with its shading gone.
        static void GcUnlit(ref ArQuad q, float k)
        {
            q.La = q.Lb = q.Lc = q.Ld = new Color(k, k, k, q.La.a);
            q.Ga = q.Gb = q.Gc = q.Gd = Vector2.zero;
        }

        /// A quad put again in one colour of its light, `off` from where it is.
        void GcGhost(ArQuad q, Vector3 off, Color c)
        {
            q.A += off; q.B += off; q.C += off; q.D += off;
            q.La = q.Lb = q.Lc = q.Ld = c;
            q.Ga = q.Gb = q.Gc = q.Gd = Vector2.zero;
            q.Out = Vector3.zero;
            q.Glow = true;
            ArPut(q);
        }

        /// A quad's picture broken as `kind`: w by h px.
        void GcPutQuad(in ArQuad q, ArKind kind, int seed, float w, float h)
        {
            var r = q;
            float bare = ArDice(seed, 1, 223);
            switch (kind)
            {
                case ArKind.Wrong:
                {
                    var p = GcPic(seed);
                    float cut = bare < 0.5f ? 1f : 0.35f, u = ArDice(seed, 2, 223) * (1f - cut), v = ArDice(seed, 3, 223) * (1f - cut);  // (all of it, or a bit of it far too big)
                    r.U0 = Mathf.Lerp(p.U0, p.U1, u); r.U1 = Mathf.Lerp(p.U0, p.U1, u + cut); r.V0 = Mathf.Lerp(p.V0, p.V1, v); r.V1 = Mathf.Lerp(p.V0, p.V1, v + cut);
                    r.Loop = 0f; r.Lean0 = r.Lean1 = 0f;
                    if (ArDice(seed, 4, 223) < 0.6f)
                        GcUnlit(ref r, 0.42f);
                    ArPut(r);
                    if (ArDice(seed, 5, 223) < 0.5f)
                    {
                        Vector3 along = (q.B - q.A).normalized * 3f;
                        GcGhost(r, along, new Color(0f, 0.16f, 0.2f)); GcGhost(r, along * -1f, new Color(0.2f, 0f, 0.13f));
                    }
                    break;
                }
                case ArKind.Smear:
                {
                    bool across = bare < 0.5f;
                    float at = ArDice(seed, 6, 223);
                    if (across) r.U0 = r.U1 = Mathf.Lerp(q.U0, q.U1, at);
                    else r.V0 = r.V1 = Mathf.Lerp(q.V0, q.V1, at);
                    r.Loop = 0f;
                    if (at < 0.4f)
                        GcUnlit(ref r, 0.4f);
                    ArPut(r);
                    break;
                }
                default:
                {
                    int nx = Mathf.Clamp(Mathf.RoundToInt(w / 14f), 1, 6), ny = Mathf.Clamp(Mathf.RoundToInt(h / 14f), 1, 6);
                    for (int j = 0; j < ny; j++)
                        for (int i = 0; i < nx; i++)
                        {
                            float d = ArDice(seed + i * 5, j * 3 + 1, 225);
                            var c = GcCell(q, (float)i / nx, (i + 1f) / nx, (float)j / ny, (j + 1f) / ny);
                            if (d > 0.35f && d < 0.8f)  // another block's place in it
                            {
                                int a = (int)(ArDice(seed + i, j, 227) * nx), b = (int)(ArDice(seed + i, j, 229) * ny);
                                GcCut(q, ref c, (float)a / nx, (a + 1f) / nx, (float)b / ny, (b + 1f) / ny);
                            }
                            else if (d >= 0.8f && d < 0.93f)  // off another picture
                            {
                                var p = GcPic(seed + i + j * 9);
                                float a = ArDice(seed + i, j, 227) * 0.8f, b = ArDice(seed + i, j, 229) * 0.8f;
                                c.U0 = Mathf.Lerp(p.U0, p.U1, a); c.U1 = Mathf.Lerp(p.U0, p.U1, a + 0.2f); c.V0 = Mathf.Lerp(p.V0, p.V1, b); c.V1 = Mathf.Lerp(p.V0, p.V1, b + 0.2f);
                                GcUnlit(ref c, 0.42f);
                            }
                            else if (d >= 0.93f)  // or none
                            {
                                var ink = ArDice(seed + i, j, 231);
                                c.U0 = 0f; c.Out = Vector3.zero;
                                c.La = c.Lb = c.Lc = c.Ld = ink < 0.4f ? GcPink * 0.8f : ink < 0.7f ? ArGlass * 0.6f : GcInk;
                                c.La.a = c.Lb.a = c.Lc.a = c.Ld.a = 1f;
                            }
                            ArPut(c);
                        }
                    break;
                }
            }
        }

        /// Bare grey in about the light it had.
        static Color GcBare(Color c)
        {
            float g = 0.16f + 0.4f * Mathf.Min(0.5f, (c.r + c.g + c.b) / 3f);
            return new Color(g * 0.94f, g * 0.98f, g * 1.08f, c.a);
        }

        static int GcSeed(float x, float y, int n) => Mathf.RoundToInt(x) * 31 + Mathf.RoundToInt(y) * 17 + n * 101;

        /// The missing-texture check, in squares of `cell` px, over a flat stretch at height z.
        void GcCheck(float x0, float y0, float x1, float y1, float z, float cell)
        {
            ArFlat(x0, y0, x1, y1, z, GcInk);
            int nx = Mathf.Max(1, Mathf.RoundToInt((x1 - x0) / cell)), ny = Mathf.Max(1, Mathf.RoundToInt((y1 - y0) / cell));
            float sx = (x1 - x0) / nx, sy = (y1 - y0) / ny;
            for (int j = 0; j < ny; j++)
                for (int i = j & 1; i < nx; i += 2)
                    ArFlat(x0 + i * sx, y0 + j * sy, x0 + (i + 1) * sx, y0 + (j + 1) * sy, z, GcPink);
        }

        /// Where there's no floor: dark, with the hologram's mesh down in it.
        void GcHoleAt(float x0, float y0, float x1, float y1, float z)
        {
            ArFlat(x0, y0, x1, y1, z, GcHole);
            var line = ArGlass.WithAlpha(0.4f);
            ArFlat(x0, y0, x0 + 1.2f, y1, z, line); ArFlat(x0, y0, x1, y0 + 1.2f, z, line);
            float mx = (x0 + x1) * 0.5f, my = (y0 + y1) * 0.5f;
            line = ArGlass.WithAlpha(0.18f);
            ArFlat(mx - 0.5f, y0, mx + 0.5f, y1, z, line); ArFlat(x0, my - 0.5f, x1, my + 0.5f, z, line);
        }

        /// A floor slab while the gate's corruption is on the arena: each quarter of it whole or broken on its own, now and then all of it at once.
        void GcPutSlab(ArPiece p)
        {
            for (int i = 0; i < p.Quads.Count; i++)
            {
                var q = p.Quads[i];
                float x0 = q.A.x, x1 = q.B.x, y0 = q.D.y, y1 = q.A.y, mx = (x0 + x1) * 0.5f, my = (y0 + y1) * 0.5f;
                var one = p.Quads[0];
                bool all = ArDice(one.A.x, one.A.y, 233) < 0.3f;  // (this slab breaks as one)
                var s = new ArStage { Kind = ArKind.Made, Dim = 1f };
                if (!GcStage(all ? one.B.x : mx, all ? one.A.y : my, true, ref s))
                {
                    if (!ArPlain)
                        ArPut(q);
                    continue;
                }
                int n = GcBeat(all ? one.B.x : mx, all ? one.A.y : my, 211, out _), seed = GcSeed(mx, my, n);
                if (!GcPictured(q) && s.Kind != ArKind.Missing && s.Kind != ArKind.Loose)
                    s.Kind = ArKind.Holo;
                switch (s.Kind)
                {
                    case ArKind.Missing: GcCheck(x0, y0, x1, y1, 0f, 12.5f); break;
                    case ArKind.Holo: GcHoleAt(x0, y0, x1, y1, 0f); break;
                    case ArKind.Clay:
                    {
                        var c = q;
                        c.La = GcBare(q.La); c.Lb = GcBare(q.Lb); c.Lc = GcBare(q.Lc); c.Ld = GcBare(q.Ld);
                        c.U0 = 0f;
                        ArPut(c);
                        var m = ArGlass.WithAlpha(0.4f);
                        ArFlat(x0, y0, x0 + 1f, y1, 0f, m); ArFlat(x0, y0, x1, y0 + 1f, 0f, m);
                        ArTri2(PvToCam(x0, y1, 0f), PvToCam(x0 + 1.4f, y1, 0f), PvToCam(x1, y0, 0f), PvToCam(x1 - 1.4f, y0, 0f), m);  // (a triangle of the mesh)
                        break;
                    }
                    case ArKind.Loose:
                    {
                        GcHoleAt(x0, y0, x1, y1, 0f);
                        float dx = (ArDice(seed, 1, 235) - 0.5f) * 26f, dy = (ArDice(seed, 2, 235) - 0.5f) * 20f;
                        var c = q;
                        c.A += V3(dx, dy, 14f * ArDice(seed, 3, 235)); c.B += V3(dx, dy, 14f * ArDice(seed, 4, 235));
                        c.C += V3(dx, dy, 14f * ArDice(seed, 5, 235)); c.D += V3(dx, dy, 14f * ArDice(seed, 6, 235));
                        ArPut(c);
                        break;
                    }
                    default: GcPutQuad(q, s.Kind, seed, x1 - x0, y1 - y0); break;
                }
                if (s.Flash > 0.02f)
                    { bool was = ArGlow(); ArFlat(x0, y0, x1, y1, 0f, ArGlass.WithAlpha(0.2f * s.Flash)); pvGlowNow = was; }
            }
        }

        /// A piece of wall or its top, broken (ArPutAs).
        void GcPutWall(ArPiece p, ArKind kind)
        {
            int n = GcBeat(p.Mid.x, p.Mid.y, 221, out _), seed = GcSeed(p.Mid.x, p.Mid.y, n);
            if (kind == ArKind.Missing)
            {
                if (p.Round > 0f) { ArPutHolo(p); return; }
                if (p.Top) { GcCheck(p.X0, p.Y0, p.X1, p.Y1, PvWallH, 12.5f); return; }
                ArFaceBand(p, 0f, PvWallH, 0f, GcInk);
                float len = (p.Q - p.P).Length;
                int nx = Mathf.Max(1, Mathf.RoundToInt(len / 12.5f)), nz = Mathf.Max(1, Mathf.RoundToInt(PvWallH / 12.5f));
                for (int j = 0; j < nz; j++)
                    for (int i = j & 1; i < nx; i += 2)
                        PvWallQuad(V2.Lerp(p.P, p.Q, (float)i / nx), V2.Lerp(p.P, p.Q, (i + 1f) / nx), PvWallH * j / nz, PvWallH * (j + 1) / nz, GcPink);
                return;
            }
            if (kind == ArKind.Loose)  // knocked out of its place, the hologram behind it
            {
                ArPutHolo(p);
                Vector3 off = V3(p.Out.X, p.Out.Y, 0f) * (3f + 13f * ArDice(seed, 1, 237)) + V3(0f, 0f, 20f * (ArDice(seed, 2, 237) - 0.3f));
                foreach (var q0 in p.Quads)
                {
                    var q = q0;
                    if (!GcPictured(q) || q.Side)
                        continue;
                    q.A += off; q.B += off; q.C += off; q.D += off;
                    ArPut(q);
                }
                return;
            }
            foreach (var q in p.Quads)
            {
                if (q.Side || q.Glow || q.U0 < 0f || q.V0 < 0f)
                    continue;  // (what stands off it, its paint and its lights are gone)
                if (!GcPictured(q) || p.Round > 0f)
                    ArPut(q);
                else
                    GcPutQuad(q, kind, seed, (q.B - q.A).magnitude, (q.D - q.A).magnitude);
            }
        }

        // --- Off the floor (3D view) --------------------------------------------------------------------------------------------------------

        /// Bits of the floor afloat round the gate, and corners of it flung into the air (DrawBossGate, once the floor's down).
        void GcLoose()
        {
            if (!Pv3D || !MsThings || FxCalm || !pvGpu || !ArOwn)
                return;
            float t = Time.time;
            int many = Mathf.Min(26, (int)(gcReach / 15f));
            for (int i = 0; i < many; i++)
            {
                float own = ArDice(i, 1, 241), beat = t * (0.16f + 0.14f * own) + own * 5f;
                int n = Mathf.FloorToInt(beat);
                float u = beat - n, d = 118f + (gcReach * 0.95f - 118f) * ArDice(i, n, 243);
                V2 at = gcAt + V2.FromAngle(ArDice(i, n, 245) * MathX.Tau) * d;
                if (d < 118f || GcBroken(at.X, at.Y) < 0.08f || FloorTileOnHole(at.X, at.Y, 14f))
                    continue;
                float there = ArSmooth(0f, 0.12f, u) * (1f - ArSmooth(0.9f, 1f, u)), step = Mathf.Floor(t * 9f + own * 9f);
                float jolt = ArDice(i, step, 247) < 0.08f ? (ArDice(i, step, 249) - 0.5f) * 30f : 0f;
                GcChunk(at + new V2(jolt, 0f), (6f + 9f * own) * there, there * (10f + 62f * ArDice(i, n, 251)) * (0.55f + 0.45f * u), t * (own - 0.5f) * 0.8f + i, GcSeed(i, n, 0), jolt != 0f);
            }
            for (int i = 0; i < 5; i++)  // a corner of a slab flung off: there for a blink
            {
                float beat = t * 1.1f + i * 0.37f;
                int n = Mathf.FloorToInt(beat);
                float u = beat - n;
                if (u > 0.2f || ArDice(i, n, 253) < 0.45f)
                    continue;
                V2 at = gcAt + V2.FromAngle(ArDice(i, n, 255) * MathX.Tau) * (110f + gcReach * 0.5f * ArDice(i, n, 257)), way = V2.FromAngle(ArDice(i, n, 259) * MathX.Tau);
                float far = 60f + 130f * ArDice(i, n, 261), high = 50f + 130f * ArDice(i, n, 263);
                PvGroupAt((at.X - pvCam.x) * pvFwd.x + (at.Y - pvCam.y) * pvFwd.y);
                var p = GcPic(GcSeed(i, n, 3));
                var q = new ArQuad { U0 = p.U0, U1 = p.U1, V0 = p.V0, V1 = p.V1, A = V3(at.X - 22f, at.Y + 22f, 0.5f), B = V3(at.X + 22f, at.Y + 22f, 0.5f) };
                q.C = q.D = V3(at.X + way.X * far, at.Y + way.Y * far, high);
                GcUnlit(ref q, 0.42f);
                q.La.a = q.Lb.a = q.Lc.a = q.Ld.a = 1f;
                ArPut(q);
                GcGhost(q, V3(4f, 0f, 0f), new Color(0f, 0.2f, 0.24f)); GcGhost(q, V3(-4f, 0f, 0f), new Color(0.24f, 0f, 0.15f));
            }
            PvFloor();
        }

        /// A square bit of the floor, `half` px out from its middle, `z` up, turned and tipped, its colours apart while it jumps.
        void GcChunk(V2 at, float half, float z, float turn, int seed, bool apart)
        {
            if (half < 1f || PvOffScreen(at.X - 20f, at.Y - 20f, 0f, at.X + 20f, at.Y + 20f, z + 20f))
                return;
            Circle(at, half * 1.1f, new Rgba(0f, 0f, 0f, 0.3f), 10);  // (its shadow)
            PvGroupAt((at.X - pvCam.x) * pvFwd.x + (at.Y - pvCam.y) * pvFwd.y);
            float c = Mathf.Cos(turn) * half, s = Mathf.Sin(turn) * half, tx = (ArDice(seed, 1, 265) - 0.5f) * 0.9f, ty = (ArDice(seed, 2, 265) - 0.5f) * 0.9f;
            Vector3 mid = V3(at.X, at.Y, z), u = V3(c, s, c * tx + s * ty), v = V3(-s, c, -s * tx + c * ty), deep = V3(0f, 0f, -half * 0.45f);
            Vector3 p0 = mid - u + v, p1 = mid + u + v, p2 = mid + u - v, p3 = mid - u - v;
            GcEdge(p0, p1, deep); GcEdge(p1, p2, deep); GcEdge(p2, p3, deep); GcEdge(p3, p0, deep);
            if (ArDice(seed, 3, 265) < 0.22f)  // one with no picture
            {
                for (int k = 0; k < 4; k++)
                {
                    float a = (k & 1) * 0.5f, b = (k >> 1) * 0.5f;
                    Vector3 o = Vector3.Lerp(p0, p1, a), e = Vector3.Lerp(p3, p2, a) - Vector3.Lerp(p0, p1, a), w = (p1 - p0) * 0.5f;
                    o += e * b; e = e * 0.5f;
                    ArTri2(PvToCam(o.x, o.y, o.z), PvToCam(o.x + w.x, o.y + w.y, o.z + w.z), PvToCam(o.x + w.x + e.x, o.y + w.y + e.y, o.z + w.z + e.z), PvToCam(o.x + e.x, o.y + e.y, o.z + e.z),
                        k == 0 || k == 3 ? GcPink : GcInk);
                }
                return;
            }
            var pic = arPics.TryGetValue(arNow.Ground ?? ArOneOf(arNow.Slabs, seed, 3, 1), out var own) ? own : GcPic(seed);
            float cut = arNow.Ground != null ? 0.08f : 0.3f, pu = ArDice(seed, 4, 265) * (1f - cut), pv = ArDice(seed, 5, 265) * (1f - cut);
            var q = new ArQuad { A = p0, B = p1, C = p2, D = p3, U0 = Mathf.Lerp(pic.U0, pic.U1, pu), U1 = Mathf.Lerp(pic.U0, pic.U1, pu + cut), V0 = Mathf.Lerp(pic.V0, pic.V1, pv), V1 = Mathf.Lerp(pic.V0, pic.V1, pv + cut) };
            GcUnlit(ref q, 0.4f);
            q.La.a = q.Lb.a = q.Lc.a = q.Ld.a = 1f;
            ArPut(q);
            if (apart)
            {
                GcGhost(q, V3(5f, 0f, 0f), new Color(0f, 0.3f, 0.36f)); GcGhost(q, V3(-5f, 0f, 0f), new Color(0.36f, 0f, 0.22f));
            }
        }

        /// The side of it under the edge a to b, if it's turned to you, its top line lit.
        void GcEdge(Vector3 a, Vector3 b, Vector3 deep)
        {
            Vector3 p = PvToCam(a.x, a.y, a.z), q = PvToCam(b.x, b.y, b.z), r = PvToCam(b.x + deep.x, b.y + deep.y, b.z + deep.z), s = PvToCam(a.x + deep.x, a.y + deep.y, a.z + deep.z);
            ArTri2(s, r, q, p, new Color(0.05f, 0.055f, 0.075f));
            Vector3 lip = (s - p) * 0.22f;
            ArTri2(p + lip, q + lip, q, p, ArGlass.WithAlpha(0.75f));
        }

        // --- Flat on the floor (both views) -------------------------------------------------------------------------------------------------

        /// Under the gate: from above the floor's squares broken, and in both views rows of it slipped and dust at its rim.
        void DrawGateCorrupt()
        {
            if (!GcOn)
                return;
            if (!Pv3D)
                GcFlat();
            if (!FxCalm)
                GcRows();
        }

        void GcFlat()
        {
            const float cell = 25f;
            float most = gcReach * 1.4f;
            int x0 = Mathf.FloorToInt((gcAt.X - most) / cell), x1 = Mathf.CeilToInt((gcAt.X + most) / cell), y0 = Mathf.FloorToInt((gcAt.Y - most) / cell), y1 = Mathf.CeilToInt((gcAt.Y + most) / cell);
            for (int j = y0; j < y1; j++)
                for (int i = x0; i < x1; i++)
                {
                    float x = i * cell, y = j * cell, k = GcBroken(x + cell * 0.5f, y + cell * 0.5f);
                    if (k <= 0f)
                        continue;
                    bool big = ArDice(i >> 1, j >> 1, 271) < 0.55f;  // (four of them as one)
                    float bx = big ? (i >> 1) * 2f : i, by = big ? (j >> 1) * 2f : j;
                    int n = GcBeat(bx * 7f, by * 7f, 273, out float u);
                    float roll = ArDice(bx + n * 31f, by - n * 17f, 275), pick = ArDice(bx - n * 13f, by + n * 29f, 277);
                    if (roll > (FxCalm ? 0.4f : 0.72f) * ArSmooth(0f, 0.8f, k) || FloorTileOnHole(x + cell * 0.5f, y + cell * 0.5f, 10f))
                        continue;
                    if (u < 0.05f && !FxCalm)
                        FillRect(x, y, cell, cell, GgCyan.WithAlpha(0.18f));
                    else if (pick < 0.13f)  // no picture
                    {
                        FillRect(x, y, cell, cell, new Rgba(0.02f, 0.01f, 0.03f, 0.95f));
                        FillRect(x, y, cell * 0.5f, cell * 0.5f, GgPink.WithAlpha(0.85f)); FillRect(x + cell * 0.5f, y + cell * 0.5f, cell * 0.5f, cell * 0.5f, GgPink.WithAlpha(0.85f));
                    }
                    else if (pick < 0.42f)  // no floor
                    {
                        FillRect(x, y, cell, cell, GgVoid);
                        FillRect(x, y, cell, 1f, GgCyan.WithAlpha(0.35f)); FillRect(x, y, 1f, cell, GgCyan.WithAlpha(0.35f));
                    }
                    else if (pick < 0.54f)  // bare grey, a line of its mesh across it
                    {
                        FillRect(x, y, cell, cell, new Rgba(0.2f, 0.22f, 0.27f));
                        Line(new V2(x, y + cell), new V2(x + cell, y), 1f, GgCyan.WithAlpha(0.6f));
                    }
                    else if (pick < 0.8f)  // its blocks shuffled
                        for (int b = 0; b < 9; b++)
                        {
                            float d = ArDice(i * 3 + b, j * 5 + n, 279), s = cell / 3f;
                            FillRect(x + b % 3 * s, y + b / 3 * s, s, s, d > 0.94f ? GgPink : d > 0.88f ? GgCyan : new Rgba(0.09f + 0.2f * d, 0.12f + 0.2f * d, 0.17f + 0.24f * d));
                        }
                    else  // smeared
                        for (int b = 0; b < 5; b++)
                        {
                            float d = ArDice(by * 3 + b, n, 281);
                            FillRect(x, y + b * cell / 5f, cell, cell / 5f, new Rgba(0.08f + 0.22f * d, 0.1f + 0.22f * d, 0.15f + 0.26f * d));
                        }
                }
        }

        /// Rows of the floor slipped sideways, their colours apart, and dust along the corruption's rim: jumps from picture to picture.
        void GcRows()
        {
            int fit = GcFit(out _), beat = (int)(Time.time * (fit > 0 ? 15f : 5f)), rows = fit > 0 ? 26 : 10;
            for (int i = 0; i < rows; i++)
            {
                float y = gcAt.Y + (ArDice(i, beat, 283) * 2f - 1f) * gcReach * 0.9f, x = gcAt.X + (ArDice(i, beat, 285) * 2f - 1f) * gcReach * 0.9f;
                if (GcBroken(x, y) < 0.1f)
                    continue;
                float w = 24f + 90f * ArDice(i, beat, 287), h = i % 3 == 0 ? 7f : 3f;
                GgBar(x - 5f, y, w, h, GgPink.WithAlpha(0.4f));
                GgBar(x + 5f, y, w, h, GgCyan.WithAlpha(0.4f));
                GgBar(x, y, w, h, GgVoid.WithAlpha(0.7f));
            }
            for (int i = 0; i < 90; i++)
            {
                int b = (beat + i % 4) / 2;
                float a = ArDice(i, b, 289) * MathX.Tau, k = ArDice(i, b, 291), way = a / MathX.Tau * GcWays;
                int arm = (int)way;
                float far = Mathf.Lerp(GcArm(arm % GcWays), GcArm((arm + 1) % GcWays), way - arm);
                V2 p = gcAt + V2.FromAngle(a) * (gcReach * far * (0.72f + 0.36f * k));
                float s = i % 4 == 0 ? 6f : 3f;
                GgBar(Mathf.Floor(p.X / 3f) * 3f, Mathf.Floor(p.Y / 3f) * 3f, i % 5 == 0 ? s * 3f : s, s, (i % 3 == 0 ? GgPink : i % 3 == 1 ? GgCyan : GgVoid).WithAlpha(0.8f));
            }
        }
    }
}
