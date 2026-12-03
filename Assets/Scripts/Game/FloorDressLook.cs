using System;
using System.Collections.Generic;
using UnityEngine;

namespace Arena
{
    /// Floor dressing: things in the empty floor between the walls and crates, each layer its own bit of `FloorDress`
    /// (pref "floor_dress", off by default; preview DRESS=1,2,3,5,6 or DRESS=all; mockup
    /// https://claude.ai/artifact/SBWmTwiSDgzY16FUTZM2Gr):
    ///   1 markings     worn stencil paint: a sector code, a centre ring, hazard stripes along the walls, lane chevrons
    ///   2 fixtures     drain grates glowing from below, vents puffing steam, cables between the cover with pulses
    ///   3 under-floor  pipes, fans and light pulses under the floor, sliding slower than the camera (depth)
    ///   5 light pools  overhead lamps lighting patches of floor, one flickering, a searchlight sweeping the biggest room
    ///   6 backdrop     past the floor's edge, a city far below, scrolling at a third of the camera's speed
    /// All of it is seeded per room (where it can sit clear of walls and crates) and timed off the clock: nothing is sent.
    public partial class ArenaApp
    {
        public const int DressMarks = 1, DressFixtures = 2, DressUnder = 4, DressLights = 8, DressBackdrop = 16;
        int floorDress;  // pref "floor_dress": the layers on (Dress* bits)
        public static int PreviewFloorDress = -1;  // the preview's DRESS=
        int FloorDress => PreviewFloorDress >= 0 ? PreviewFloorDress : floorDress;
        bool DressOn(int bit) => (FloorDress & bit) != 0 && !ZombieArena;

        static readonly Rgba DressPaint = new Rgba(0.85f, 0.88f, 0.95f);
        static readonly Rgba DressYellow = new Rgba(1f, 0.8f, 0.25f);
        static readonly Rgba DressCyan = new Rgba(0.3f, 0.84f, 1f);
        static readonly Rgba DressEmber = new Rgba(1f, 0.5f, 0.15f);
        static readonly Rgba DressPipe = new Rgba(0.16f, 0.42f, 0.5f);

        // --- Each room's plan, made once ------------------------------------------------------------------------------

        class DressPlan
        {
            public V2 Lo, Hi;
            public int Index;
            public bool Ring;
            public V2 CodeAt;
            public string Code;
            public readonly List<V2[]> Hazards = new List<V2[]>();     // { centre, along }
            public readonly List<V2[]> Chevrons = new List<V2[]>();    // { start, pointing }
            public readonly List<V2> Grates = new List<V2>();
            public readonly List<bool> GrateAcross = new List<bool>();
            public readonly List<V2> Vents = new List<V2>();
            public readonly List<V2[]> Cables = new List<V2[]>();      // bezier: from, ctrl, ctrl, to
            public readonly List<V2[]> Pipes = new List<V2[]>();
            public readonly List<V2> Fans = new List<V2>();
            public readonly List<V2> Lamps = new List<V2>();
            public bool Searchlight;
        }

        readonly Dictionary<long, DressPlan> dressPlans = new Dictionary<long, DressPlan>();
        readonly List<DressPlan> dressSeen = new List<DressPlan>();
        readonly List<V2> dressTaken = new List<V2>();

        static float DH(int a, int b)  // a hash in [0, 1)
        {
            unchecked
            {
                uint h = (uint)a * 0x9E3779B1u ^ (uint)b * 0x85EBCA77u;
                h ^= h >> 15; h *= 0x2C1B3C6Du; h ^= h >> 12; h *= 0x297A2D39u; h ^= h >> 15;
                return (h & 0xFFFFFF) / 16777216f;
            }
        }

        /// The floor's rooms near the view this frame, each with its plan.
        List<DressPlan> DressRooms()
        {
            dressSeen.Clear();
            WallView();
            if (game.RoomsOn)
            {
                var wd = game.CurrentWorld;
                for (int i = 0; i < wd.Areas.Length; i++)
                {
                    var a = wd.Areas[i];
                    if (a.Floating || a.Size.X < 220f || a.Size.Y < 220f || !WallSeen(a.Min.X, a.Min.Y, a.Max.X, a.Max.Y))
                        continue;
                    dressSeen.Add(DressPlanFor(a.Min, a.Max, i));
                }
            }
            else
                dressSeen.Add(DressPlanFor(V2.Zero, new V2(AW, AH), 0));
            return dressSeen;
        }

        DressPlan DressPlanFor(V2 lo, V2 hi, int index)
        {
            long key = ((long)Mathf.RoundToInt(lo.X) * 73856093L) ^ ((long)Mathf.RoundToInt(lo.Y) * 19349663L) ^ ((long)Mathf.RoundToInt(hi.X) * 83492791L) ^ (long)Mathf.RoundToInt(hi.Y);
            if (dressPlans.TryGetValue(key, out var plan))
                return plan;
            plan = MakeDressPlan(lo, hi, index, (int)(key & 0x7FFFFFFF));
            dressPlans[key] = plan;
            return plan;
        }

        bool DressClear(V2 p, float pad)
        {
            if (game.NearSolid(p, pad))
                return false;
            foreach (var pr in game.Props.Values)
                if (Game.PropCovers(pr, p, pad))
                    return false;
            foreach (var q in dressTaken)
                if (q.CloserThan(p, pad + 30f))
                    return false;
            return true;
        }

        bool DressSpot(System.Random r, V2 lo, V2 hi, float margin, float pad, out V2 at)
        {
            for (int i = 0; i < 40; i++)
            {
                at = new V2(lo.X + margin + (float)r.NextDouble() * (hi.X - lo.X - 2f * margin), lo.Y + margin + (float)r.NextDouble() * (hi.Y - lo.Y - 2f * margin));
                if (DressClear(at, pad))
                {
                    dressTaken.Add(at);
                    return true;
                }
            }
            at = default(V2);
            return false;
        }

        DressPlan MakeDressPlan(V2 lo, V2 hi, int index, int seed)
        {
            var r = new System.Random(seed);
            var p = new DressPlan { Lo = lo, Hi = hi, Index = index };
            dressTaken.Clear();
            V2 size = hi - lo, mid = (lo + hi) * 0.5f;
            float area = size.X * size.Y;
            int many = Mathf.Clamp(Mathf.RoundToInt(area / (420f * 420f)), 1, 6);
            bool big = size.X >= 500f && size.Y >= 400f;

            // 1: paint
            p.Ring = big;
            if (big)
                dressTaken.Add(mid);
            p.Code = (char)('A' + index % 6) + "-" + ((index * 7 + 3) % 100).ToString("00");
            if (!DressSpot(r, lo, hi, 140f, 90f, out p.CodeAt))
                p.Code = null;
            for (int k = 0; k < many + 1; k++)  // hazard stripes along an edge, 34 px in
            {
                int side = r.Next(4);
                bool across = side < 2;  // along a top or bottom edge
                float len = 150f + (float)r.NextDouble() * 80f;
                float u = (float)r.NextDouble();
                V2 c = across ? new V2(lo.X + 80f + u * (size.X - 160f), side == 0 ? lo.Y + 34f : hi.Y - 34f)
                              : new V2(side == 2 ? lo.X + 34f : hi.X - 34f, lo.Y + 80f + u * (size.Y - 160f));
                V2 along = across ? new V2(1f, 0f) : new V2(0f, 1f);
                if (DressClear(c, 14f) && DressClear(c + along * (len / 2f), 14f) && DressClear(c - along * (len / 2f), 14f))
                    p.Hazards.Add(new[] { c, along * len });
            }
            for (int k = 0; k < Mathf.Max(1, many / 2); k++)
                if (DressSpot(r, lo, hi, 120f, 70f, out V2 at))
                {
                    V2 to = mid - at;
                    V2 dir = Mathf.Abs(to.X) > Mathf.Abs(to.Y) ? new V2(Mathf.Sign(to.X), 0f) : new V2(0f, Mathf.Sign(to.Y));
                    p.Chevrons.Add(new[] { at - dir * 50f, dir });
                }

            // 2: fixtures
            for (int k = 0; k < many + 1; k++)
                if (DressSpot(r, lo, hi, 70f, 40f, out V2 at))
                {
                    float sq = RoomTraps.Tile;
                    p.Grates.Add(new V2(Mathf.Floor(at.X / sq) * sq + sq / 2f, Mathf.Floor(at.Y / sq) * sq + sq / 2f));
                    p.GrateAcross.Add(r.NextDouble() < 0.5);
                }
            for (int k = 0; k < Mathf.Max(1, many - 1); k++)
                if (DressSpot(r, lo, hi, 70f, 34f, out V2 at))
                    p.Vents.Add(at);
            for (int k = 0; k < many + 1; k++)
            {
                if (!DressSpot(r, lo, hi, 60f, 16f, out V2 a))
                    continue;
                for (int tries = 0; tries < 20; tries++)
                {
                    float ang = (float)r.NextDouble() * MathX.Tau, d = 160f + (float)r.NextDouble() * 180f;
                    V2 b = a + V2.FromAngle(ang) * d;
                    if (b.X < lo.X + 60f || b.X > hi.X - 60f || b.Y < lo.Y + 60f || b.Y > hi.Y - 60f || !DressClear(b, 16f))
                        continue;
                    V2 n = (b - a).Normalized().Orthogonal() * (40f + (float)r.NextDouble() * 50f);
                    float flip = r.NextDouble() < 0.5 ? 1f : -1f;
                    p.Cables.Add(new[] { a, a + (b - a) * 0.3f + n * flip, a + (b - a) * 0.7f - n * flip, b });
                    dressTaken.Add(b);
                    break;
                }
            }

            // 3: under the floor (50 px in, so the parallax never slides it past the room's edge)
            const float m = 60f;
            for (int k = 0; k < Mathf.Clamp(many, 1, 3); k++)
            {
                bool flat = k % 2 == 0 || size.Y < 300f;
                float u = 0.2f + 0.6f * (float)r.NextDouble(), u2 = Mathf.Clamp01(u + ((float)r.NextDouble() < 0.5f ? -0.12f : 0.12f));
                if (flat)
                {
                    float y0 = lo.Y + m + u * (size.Y - 2f * m), y1 = lo.Y + m + u2 * (size.Y - 2f * m), xj = lo.X + size.X * (0.3f + 0.4f * (float)r.NextDouble());
                    p.Pipes.Add(new[] { new V2(lo.X + m, y0), new V2(xj, y0), new V2(xj + Mathf.Abs(y1 - y0), y1), new V2(hi.X - m, y1) });
                }
                else
                {
                    float x0 = lo.X + m + u * (size.X - 2f * m), x1 = lo.X + m + u2 * (size.X - 2f * m), yj = lo.Y + size.Y * (0.3f + 0.4f * (float)r.NextDouble());
                    p.Pipes.Add(new[] { new V2(x0, lo.Y + m), new V2(x0, yj), new V2(x1, yj + Mathf.Abs(x1 - x0)), new V2(x1, hi.Y - m) });
                }
            }
            for (int k = 0; k < Mathf.Clamp(many, 1, 3); k++)
                p.Fans.Add(new V2(lo.X + 110f + (float)r.NextDouble() * (size.X - 220f), lo.Y + 110f + (float)r.NextDouble() * (size.Y - 220f)));

            // 5: lamps (anywhere: light falls on crates too)
            for (int k = 0; k < Mathf.Clamp(many + 1, 2, 6); k++)
                p.Lamps.Add(new V2(lo.X + 120f + (float)r.NextDouble() * (size.X - 240f), lo.Y + 120f + (float)r.NextDouble() * (size.Y - 240f)));
            p.Searchlight = big && (index == 0 || area > 900f * 700f);
            return p;
        }

        // --- Drawing helpers --------------------------------------------------------------------------------------------

        /// A line of worn paint: cut into short pieces, some scuffed off, the rest a little uneven.
        void WornLine(V2 a, V2 b, float w, Rgba c, int seed)
        {
            float len = a.DistanceTo(b);
            int n = Mathf.Max(1, Mathf.CeilToInt(len / 9f));
            V2 d = (b - a) / n;
            for (int i = 0; i < n; i++)
            {
                float h = DH(seed, i);
                if (h < 0.13f)
                    continue;
                Line(a + d * i, a + d * (i + 1), w * (0.8f + 0.3f * DH(seed + 1, i)), c.WithAlpha(c.A * (0.55f + 0.45f * h)));
            }
        }

        static readonly Dictionary<char, string> SegGlyph = new Dictionary<char, string>
        {
            ['0'] = "abcdef", ['1'] = "bc", ['2'] = "abged", ['3'] = "abgcd", ['4'] = "fgbc", ['5'] = "afgcd", ['6'] = "afgedc",
            ['7'] = "abc", ['8'] = "abcdefg", ['9'] = "abcdfg", ['A'] = "abcefg", ['B'] = "cdefg", ['C'] = "adef",
            ['D'] = "bcdeg", ['E'] = "adefg", ['F'] = "aefg", ['-'] = "g",
        };

        /// Stencil lettering: seven-segment glyphs with the bridges left unpainted, h tall, centred on `at`.
        void StencilText(string s, V2 at, float h, Rgba c, int seed)
        {
            float w = h * 0.55f, adv = w + h * 0.38f, gap = h * 0.11f, lw = h * 0.16f;
            float x = at.X - (s.Length * adv - h * 0.38f) / 2f, y = at.Y - h / 2f;
            for (int i = 0; i < s.Length; i++, x += adv)
            {
                if (!SegGlyph.TryGetValue(s[i], out var segs))
                    continue;
                foreach (char g in segs)
                {
                    V2 p0, p1;
                    switch (g)
                    {
                        case 'a': p0 = new V2(x, y); p1 = new V2(x + w, y); break;
                        case 'b': p0 = new V2(x + w, y); p1 = new V2(x + w, y + h / 2f); break;
                        case 'c': p0 = new V2(x + w, y + h / 2f); p1 = new V2(x + w, y + h); break;
                        case 'd': p0 = new V2(x, y + h); p1 = new V2(x + w, y + h); break;
                        case 'e': p0 = new V2(x, y + h / 2f); p1 = new V2(x, y + h); break;
                        case 'f': p0 = new V2(x, y); p1 = new V2(x, y + h / 2f); break;
                        default: p0 = new V2(x, y + h / 2f); p1 = new V2(x + w, y + h / 2f); break;
                    }
                    V2 d = (p1 - p0).Normalized() * gap;
                    WornLine(p0 + d, p1 - d, lw, c, seed + i * 31 + g);
                }
            }
        }

        static V2 Bez(V2[] c, float u)
        {
            float m = 1f - u;
            return c[0] * (m * m * m) + c[1] * (3f * m * m * u) + c[2] * (3f * m * u * u) + c[3] * (u * u * u);
        }

        static float PolyLen(V2[] p)
        {
            float l = 0f;
            for (int i = 1; i < p.Length; i++)
                l += p[i].DistanceTo(p[i - 1]);
            return l;
        }

        static V2 PolyAt(V2[] p, float d)
        {
            for (int i = 1; i < p.Length; i++)
            {
                float l = p[i].DistanceTo(p[i - 1]);
                if (d <= l)
                    return p[i - 1] + (p[i] - p[i - 1]) * (d / Mathf.Max(l, 0.001f));
                d -= l;
            }
            return p[p.Length - 1];
        }

        /// A soft pool of light: two fades, so it is brighter in its middle half.
        void LightPool(V2 c, float r, Rgba col, float a)
        {
            FanGradient(c, r, col.WithAlpha(a * 0.55f), col.WithAlpha(0f), 28);
            FanGradient(c, r * 0.55f, col.WithAlpha(a * 0.6f), col.WithAlpha(0f), 22);
        }

        // --- 6: the city below, before the floor --------------------------------------------------------------------

        bool OverFloor(float x0, float y0, float x1, float y1, float pad)
        {
            if (!game.RoomsOn)
                return x1 > -pad && x0 < AW + pad && y1 > -pad && y0 < AH + pad;
            foreach (var a in game.CurrentWorld.Areas)
                if (x1 > a.Min.X - pad && x0 < a.Max.X + pad && y1 > a.Min.Y - pad && y0 < a.Max.Y + pad)
                    return true;
            return false;
        }

        void DrawDressBackdrop(float t)
        {
            if (!DressOn(DressBackdrop))
                return;
            const float B = 210f, Road = 36f, Depth = 2f / 3f, Pad = 22f;
            V2 vh = CamZoomed ? ViewHalf() : new V2(AW / 2f, AH / 2f);
            V2 eye = CamZoomed ? camFocus : new V2(AW / 2f, AH / 2f);
            V2 shift = eye * Depth;  // a world point = city point + shift: the city slides at a third of the camera's speed
            float lx0 = eye.X - vh.X - 140f - shift.X, ly0 = eye.Y - vh.Y - 140f - shift.Y;
            float lx1 = eye.X + vh.X + 140f - shift.X, ly1 = eye.Y + vh.Y + 140f - shift.Y;
            int i0 = Mathf.FloorToInt(lx0 / B), i1 = Mathf.FloorToInt(lx1 / B), j0 = Mathf.FloorToInt(ly0 / B), j1 = Mathf.FloorToInt(ly1 / B);
            var roadInk = new Rgba(0.075f, 0.08f, 0.11f);
            for (int j = j0; j <= j1; j++)
                for (int i = i0; i <= i1; i++)
                {
                    float cx = i * B + shift.X, cy = j * B + shift.Y;
                    int s = i * 7919 + j * 104729;
                    // the roads: this cell's top and left lanes, a car on each
                    if (!OverFloor(cx, cy, cx + B, cy + Road, Pad))
                    {
                        FillRect(cx, cy, B, Road, roadInk);
                        float sp = 45f + 60f * DH(s, 1), dir = DH(s, 2) < 0.5f ? 1f : -1f;
                        float x = cx + MathX.Fmod(DH(s, 3) * B + t * sp * dir, B);
                        FillRect(x, cy + (dir > 0 ? Road * 0.62f : Road * 0.3f), 10f, 3f, (dir > 0 ? new Rgba(1f, 0.92f, 0.75f) : new Rgba(1f, 0.25f, 0.2f)).WithAlpha(0.6f));
                    }
                    if (!OverFloor(cx, cy, cx + Road, cy + B, Pad))
                    {
                        FillRect(cx, cy + Road, Road, B - Road, roadInk);
                        float sp = 45f + 60f * DH(s, 4), dir = DH(s, 5) < 0.5f ? 1f : -1f;
                        float y = cy + MathX.Fmod(DH(s, 6) * B + t * sp * dir, B);
                        FillRect(cx + (dir > 0 ? Road * 0.3f : Road * 0.62f), y, 3f, 10f, (dir > 0 ? new Rgba(1f, 0.92f, 0.75f) : new Rgba(1f, 0.25f, 0.2f)).WithAlpha(0.6f));
                    }
                    // the rooftops
                    float bx = cx + Road + 6f, by = cy + Road + 6f, bs = B - Road - 12f;
                    int n = 1 + (int)(DH(s, 7) * 3f);
                    for (int k = 0; k < n; k++)
                    {
                        int q = s * 31 + k * 977;
                        float w = bs * (0.35f + 0.6f * DH(q, 1)), h = bs * (0.35f + 0.6f * DH(q, 2));
                        float x = bx + DH(q, 3) * (bs - w), y = by + DH(q, 4) * (bs - h);
                        if (OverFloor(x, y, x + w, y + h, Pad))
                            continue;
                        float v = 0.07f + 0.05f * DH(q, 5);
                        FillRect(x, y, w, h, new Rgba(v, v, v + 0.035f));
                        FillRect(x, y, w, 3f, new Rgba(v + 0.05f, v + 0.05f, v + 0.09f));  // the lit edge
                        FillRect(x, y + h - 4f, w, 4f, new Rgba(0f, 0f, 0.02f, 0.5f));      // the shade
                        for (int u = 0; u < 2; u++)  // rooftop units
                            FillRect(x + 6f + DH(q, 10 + u) * Mathf.Max(1f, w - 22f), y + 6f + DH(q, 20 + u) * Mathf.Max(1f, h - 22f), 9f, 9f, new Rgba(v + 0.04f, v + 0.04f, v + 0.07f));
                        if (DH(q, 6) < 0.18f)  // a neon sign
                        {
                            var neon = DH(q, 8) < 0.5f ? new Rgba(1f, 0.25f, 0.7f) : new Rgba(0.25f, 0.88f, 1f);
                            float a = 0.4f + 0.2f * Mathf.Sin(t * 2f + DH(q, 9) * 6f);
                            FillRect(x + 4f, y + h - 9f, w * 0.6f, 3f, neon.WithAlpha(a));
                            FanGradient(new V2(x + 4f + w * 0.3f, y + h - 8f), w * 0.4f, neon.WithAlpha(a * 0.18f), neon.WithAlpha(0f), 14);
                        }
                        if (DH(q, 7) < 0.3f && MathX.Fmod(t + DH(q, 11) * 3f, 2.4f) < 0.28f)  // a blinking beacon
                        {
                            V2 bc = new V2(x + w - 6f, y + 6f);
                            FanGradient(bc, 14f, new Rgba(1f, 0.2f, 0.15f, 0.4f), new Rgba(1f, 0.2f, 0.15f, 0f), 12);
                            Circle(bc, 2.6f, new Rgba(1f, 0.35f, 0.3f), 8);
                        }
                    }
                }
        }

        // --- 3: under the floor, before the grid ------------------------------------------------------------------------

        void DrawDressUnder(float t)
        {
            if (!DressOn(DressUnder))
                return;
            V2 eye = CamZoomed ? camFocus : new V2(AW / 2f, AH / 2f);
            foreach (var p in DressRooms())
            {
                V2 mid = (p.Lo + p.Hi) * 0.5f;
                V2 sh = (eye - mid) * 0.12f;  // deeper than the floor: it lags the camera
                sh = new V2(Mathf.Clamp(sh.X, -40f, 40f), Mathf.Clamp(sh.Y, -40f, 40f));
                for (int k = 0; k < p.Pipes.Count; k++)
                {
                    var pipe = p.Pipes[k];
                    for (int i = 1; i < pipe.Length; i++)
                    {
                        Line(pipe[i - 1] + sh, pipe[i] + sh, 18f, DressPipe.WithAlpha(0.2f));
                        Line(pipe[i - 1] + sh, pipe[i] + sh, 3f, DressCyan.WithAlpha(0.06f));
                        Circle(pipe[i] + sh, 9f, DressPipe.WithAlpha(0.2f), 12);  // (the joints)
                    }
                    float len = PolyLen(pipe);
                    for (float d = 70f; d < len - 20f; d += 130f)  // flanges
                    {
                        V2 f = PolyAt(pipe, d) + sh;
                        FillRect(f.X - 13f, f.Y - 13f, 26f, 26f, DressPipe.WithAlpha(0.16f));
                    }
                    for (int n = 0; n < 2; n++)  // light running along it
                    {
                        V2 at = PolyAt(pipe, MathX.Fmod(t * 140f + n * len / 2f + k * 211f, len)) + sh;
                        FanGradient(at, 28f, DressCyan.WithAlpha(0.32f), DressCyan.WithAlpha(0f), 16);
                    }
                }
                for (int k = 0; k < p.Fans.Count; k++)
                {
                    V2 c = p.Fans[k] + sh;
                    float r = 38f + 22f * DH(p.Index, k), spin = (DH(p.Index, k + 9) < 0.5f ? -1f : 1f) * (2f + 2f * DH(p.Index, k + 5));
                    Arc(c, r, 5f, DressPipe.WithAlpha(0.28f), 40);
                    for (int b = 0; b < 5; b++)
                        Arc(c, (r - 8f) / 2f + 2f, r - 12f, DressPipe.WithAlpha(0.2f), 8, t * spin + b * MathX.Tau / 5f, 0.55f);
                    Circle(c, 6f, DressCyan.WithAlpha(0.14f), 12);
                }
            }
        }

        // --- 1, 2 and 5: on the floor, after the grid -----------------------------------------------------------------

        void DrawDressFloor(float t)
        {
            bool marks = DressOn(DressMarks), fix = DressOn(DressFixtures), lights = DressOn(DressLights);
            if (!marks && !fix && !lights)
                return;
            foreach (var p in DressRooms())
            {
                if (marks)
                    DrawDressMarks(p);
                if (fix)
                    DrawDressFixtures(p, t);
                if (lights)
                    DrawDressLights(p, t);
            }
        }

        void DrawDressMarks(DressPlan p)
        {
            var paint = DressPaint.WithAlpha(0.085f);
            var yel = DressYellow.WithAlpha(0.15f);
            int s = p.Index * 1013;
            V2 mid = (p.Lo + p.Hi) * 0.5f;
            if (p.Ring)  // a dashed target ring, an inner ring and ticks
            {
                for (int i = 0; i < 24; i++)
                {
                    float a0 = MathX.Tau * i / 24f, a1 = a0 + MathX.Tau / 24f * 0.68f;
                    if (DH(s, i) < 0.12f)
                        continue;
                    Arc(mid, 120f, 4f, paint.WithAlpha(paint.A * (0.6f + 0.4f * DH(s + 3, i))), 6, a0, a1 - a0);
                }
                Arc(mid, 70f, 2f, paint.WithAlpha(paint.A * 0.8f), 48);
                for (int i = 0; i < 12; i++)
                {
                    V2 d = V2.FromAngle(MathX.Tau * i / 12f);
                    WornLine(mid + d * 128f, mid + d * 146f, 2.5f, paint, s + 50 + i);
                }
            }
            if (p.Code != null)
                StencilText(p.Code, p.CodeAt, 64f, DressPaint.WithAlpha(0.07f), s + 7);
            foreach (var hz in p.Hazards)  // stripes along a wall: keep clear
            {
                V2 along = hz[1].Normalized(), across = along.Orthogonal();
                float len = hz[1].Length, W = 20f;
                V2 a = hz[0] - along * (len / 2f) - across * (W / 2f);
                SetColor(yel);
                for (float u = 0f; u + 13f + W <= len; u += 26f)
                    Quad(a + along * u + across * W, a + along * (u + 13f) + across * W, a + along * (u + 13f + W), a + along * (u + W));
                WornLine(a, a + along * len, 2f, yel, s + (int)u0(hz[0]));
                WornLine(a + across * W, a + along * len + across * W, 2f, yel, s + 5 + (int)u0(hz[0]));
            }
            foreach (var ch in p.Chevrons)  // lane chevrons, pointing into the room
            {
                V2 d = ch[1], n = d.Orthogonal();
                for (int i = 0; i < 3; i++)
                {
                    V2 tip = ch[0] + d * (i * 40f + 24f);
                    WornLine(tip - d * 22f + n * 24f, tip, 7f, paint, s + 200 + i * 2);
                    WornLine(tip - d * 22f - n * 24f, tip, 7f, paint, s + 201 + i * 2);
                }
            }
            // a dashed keep-in line round the room, 26 px inside its walls
            float m = 26f;
            V2 lo = p.Lo + new V2(m, m), hi = p.Hi - new V2(m, m);
            var edge = DressPaint.WithAlpha(0.045f);
            DashEdge(lo, new V2(hi.X, lo.Y), edge, s + 400);
            DashEdge(new V2(lo.X, hi.Y), hi, edge, s + 401);
            DashEdge(lo, new V2(lo.X, hi.Y), edge, s + 402);
            DashEdge(new V2(hi.X, lo.Y), hi, edge, s + 403);
        }

        static float u0(V2 v) => v.X * 3f + v.Y;

        void DashEdge(V2 a, V2 b, Rgba c, int seed)
        {
            float len = a.DistanceTo(b);
            V2 d = (b - a) / Mathf.Max(len, 1f);
            int i = 0;
            for (float u = 0f; u < len; u += 54f, i++)
                if (DH(seed, i) > 0.15f)
                    Line(a + d * u, a + d * Mathf.Min(u + 40f, len), 3f, c);
        }

        void DrawDressFixtures(DressPlan p, float t)
        {
            for (int k = 0; k < p.Grates.Count; k++)  // drain grates, lit from below
            {
                V2 c = p.Grates[k];
                bool across = p.GrateAcross[k];
                float w = across ? 46f : 26f, h = across ? 26f : 46f;
                float glow = 0.12f + 0.06f * Mathf.Sin(t * 1.6f + c.X * 0.01f);
                FanGradient(c, 46f, DressEmber.WithAlpha(glow * 0.35f), DressEmber.WithAlpha(0f), 18);
                FillRect(c.X - w / 2f, c.Y - h / 2f, w, h, new Rgba(0.03f, 0.03f, 0.06f, 0.95f));
                FillRect(c.X - w / 2f + 3f, c.Y - h / 2f + 3f, w - 6f, h - 6f, DressEmber.WithAlpha(glow));
                var bar = new Rgba(0.12f, 0.12f, 0.2f);
                for (float u = 6f; u < (across ? w : h) - 4f; u += 7f)
                {
                    if (across)
                        FillRect(c.X - w / 2f + u, c.Y - h / 2f + 3f, 3f, h - 6f, bar);
                    else
                        FillRect(c.X - w / 2f + 3f, c.Y - h / 2f + u, w - 6f, 3f, bar);
                }
                var rim = new Rgba(0.22f, 0.22f, 0.32f);
                FillRect(c.X - w / 2f, c.Y - h / 2f, w, 2f, rim);
                FillRect(c.X - w / 2f, c.Y + h / 2f - 2f, w, 2f, rim);
                FillRect(c.X - w / 2f, c.Y - h / 2f, 2f, h, rim);
                FillRect(c.X + w / 2f - 2f, c.Y - h / 2f, 2f, h, rim);
            }
            for (int k = 0; k < p.Cables.Count; k++)  // cables, a pulse running along each
            {
                var cb = p.Cables[k];
                V2 prev = cb[0];
                for (int i = 1; i <= 18; i++)
                {
                    V2 next = Bez(cb, i / 18f);
                    Line(prev, next, 6f, new Rgba(0.02f, 0.02f, 0.04f, 0.85f));
                    prev = next;
                }
                prev = cb[0];
                for (int i = 1; i <= 18; i++)
                {
                    V2 next = Bez(cb, i / 18f);
                    Line(prev, next, 1.5f, DressCyan.WithAlpha(0.2f));
                    prev = next;
                }
                foreach (var e in new[] { cb[0], cb[3] })
                {
                    FillRect(e.X - 7f, e.Y - 7f, 14f, 14f, new Rgba(0.13f, 0.13f, 0.21f));
                    FillRect(e.X - 7f, e.Y - 7f, 14f, 2f, new Rgba(0.22f, 0.22f, 0.32f));
                    FillRect(e.X - 1.5f, e.Y - 1.5f, 3f, 3f, DressCyan.WithAlpha(MathX.Fmod(t + k * 0.4f, 1.2f) < 0.6f ? 0.85f : 0.3f));
                }
                V2 at = Bez(cb, MathX.Fmod(t * 0.45f + k * 0.31f, 1f));
                FanGradient(at, 11f, DressCyan.WithAlpha(0.8f), DressCyan.WithAlpha(0f), 12);
            }
            for (int k = 0; k < p.Vents.Count; k++)  // vents: a fan under a round hatch, puffing steam now and then
            {
                V2 c = p.Vents[k];
                const float R = 19f;
                Circle(c, R + 3f, new Rgba(0.2f, 0.2f, 0.3f), 24);
                Circle(c, R, new Rgba(0.04f, 0.04f, 0.07f), 24);
                for (int b = 0; b < 6; b++)
                {
                    V2 d = V2.FromAngle(t * 2.2f + b * MathX.Tau / 6f);
                    Line(c + d * 3f, c + d * (R - 3f), 3f, new Rgba(0.15f, 0.15f, 0.24f));
                }
                Circle(c, 4f, new Rgba(0.22f, 0.22f, 0.32f), 10);
                float period = 4f + 3f * DH(p.Index * 17, k), age = MathX.Fmod(t + DH(p.Index * 17, k + 40) * period, period);
                for (int i = 0; i < 9; i++)
                {
                    float a = age - i * 0.07f, life = 1.5f + 0.7f * DH(k * 13 + i, p.Index);
                    if (a < 0f || a > life)
                        continue;
                    float f = a / life;
                    V2 drift = new V2((DH(i, k + 3) - 0.5f) * 70f, -30f - 40f * DH(i, k + 7)) * f + new V2((DH(i, k + 11) - 0.5f) * 10f, 0f);
                    float r = 7f + 32f * f;
                    var steam = new Rgba(0.86f, 0.9f, 0.95f);
                    FanGradient(c + drift, r, steam.WithAlpha((1f - f) * 0.13f), steam.WithAlpha(0f), 14);
                }
            }
        }

        void DrawDressLights(DressPlan p, float t)
        {
            var warm = new Rgba(1f, 0.88f, 0.7f);
            var cool = new Rgba(0.67f, 0.86f, 1f);
            for (int k = 0; k < p.Lamps.Count; k++)
            {
                float r = 130f + 60f * DH(p.Index + 70, k), a = 0.075f + 0.03f * DH(p.Index + 71, k);
                if (k == 0 && MathX.Fmod(t + p.Index, 6f) < 1.3f)  // the bad lamp: a burst of flicker every six seconds
                    a *= DH(Mathf.FloorToInt(t * 14f), p.Index) < 0.45f ? 0.2f : 1f;
                LightPool(p.Lamps[k], r, DH(p.Index + 72, k) < 0.55f ? warm : cool, a);
            }
            if (p.Searchlight)
            {
                V2 mid = (p.Lo + p.Hi) * 0.5f, half = (p.Hi - p.Lo) * 0.5f - new V2(140f, 140f);
                V2 c = mid + new V2(Mathf.Sin(t * 0.35f) * half.X, Mathf.Sin(t * 0.53f + 1f) * half.Y);
                var beam = new Rgba(0.8f, 0.93f, 1f);
                FanGradient(c, 92f, beam.WithAlpha(0.035f), beam.WithAlpha(0.075f), 36);
                Arc(c, 94f, 5f, beam.WithAlpha(0.1f), 48);
                Arc(c, 101f, 9f, beam.WithAlpha(0.035f), 48);
            }
        }
    }
}
