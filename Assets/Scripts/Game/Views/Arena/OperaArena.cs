using UnityEngine;

namespace Arena
{
    /// The Duelist's arena in the 3D view: the stage he fights on (the owner's pick, Dec 24; the mockup: Tools/Blender/ArenaMockup, `LOOK=opera`).
    /// Crimson velvet between gilt half columns, boxes with two of his Court watching from the dark, the laughing and the weeping mask, brass footlights;
    /// a fly floor of boards on the tops with ropes and sandbags, iron rails with stage lamps on the outer walls; dark stage boards with traps, one chalk
    /// ring under a follow spot in the middle; costume trunks for crates (heavy ones: the house's strongbox).
    public partial class ArenaApp
    {
        sealed class OperaTheme : ArTheme
        {
            const float BoxShare = 0.38f, FacesShare = 0.2f, TrapShare = 0.06f, TapeShare = 0.15f;  // of whole panels; of the floor's slabs
            const float LampEvery = 216f, LampRun = 100f, LightEvery = 11f, LightOut = 6.4f;
            const float FootOut = 2.7f, FootIn = 2.1f, FootHigh = 7f, LedgeIn = 2.8f, LedgeOut = 4.6f, LedgeLow = 63f, CopeIn = 2f;
            const float ColumnHalf = 6.4f, ColumnLow = 6.5f, ColumnHigh = 63.5f;
            const float ArchMid = 37.5f, RailLow = 14.6f, RailHigh = 29.2f, RailHalf = 24f, RailOut = 8.4f;
            const float RimRun = 108f, RailingHigh = 16f, LampUp = 11f;
            const float RingR = 108f, NearMiddle = 150f;
            static readonly string[] Drapes = { "drape0", "drape1", "drape2" }, Watchers = { "watchers0", "watchers1", "watchers2" }, Flies = { "fly0", "fly1", "fly2", "fly3" }, Ropes = { "ropes0", "ropes1" }, Bags = { "bags0", "bags1" };
            static readonly string[] Traps = { "trap0", "trap1" }, Tapes = { "tape0", "tape1", "tape2" }, TrunkTops = { "trunktop0", "trunktop1", "trunktop2" }, TrunkSides = { "trunkside0", "trunkside1", "trunkside2" };
            static readonly Color Iron = new Color(0.19f, 0.175f, 0.195f), Wine = new Color(0.30f, 0.07f, 0.11f), Chalk = new Color(0.62f, 0.58f, 0.55f, 0.6f), Spot = new Color(1f, 0.86f, 0.66f, 0.07f);
            static readonly Color Dim = new Color(0.46f, 0.46f, 0.46f, 1f), Lit = new Color(0.44f, 0.38f, 0.34f, 1f);  // (lit by themselves; a half is as they were made)
            static readonly Color Box = new Color(0.40f, 0.22f, 0.11f), Warm = new Color(1f, 0.46f, 0.16f), Brass = new Color(0.40f, 0.26f, 0.12f), Follow = new Color(0.62f, 0.52f, 0.40f);
            static readonly Vector3 Sky = new Vector3(0f, 0f, 1f);

            enum Dress { None, Box, Faces, Lights }

            public OperaTheme()
            {
                Kit = "Opera";
                Slabs = new[] { "boards0", "boards1", "boards2", "boards3", "boards4", "boards5", "boards6", "boards7" };
                Tops = Flies;
                South = new Color(0.98f, 0.86f, 0.86f);
                West = new Color(0.84f, 0.73f, 0.76f);
                East = new Color(0.70f, 0.61f, 0.66f);
                North = new Color(0.64f, 0.56f, 0.62f);
                Up = new Color(0.86f, 0.80f, 0.86f);
                Floor = new Color(0.58f, 0.57f, 0.67f);
                LampLight = new Color(1.70f, 0.86f, 0.36f);
                LampReach = 150f;
                LampZ = 12f;
                Beyond = new Color(0.050f, 0.034f, 0.042f);
            }

            // --- Along a wall -----------------------------------------------------------------------------------------------------------------

            /// What a whole panel from `s` bears: footlights every so often, else as the dice fall.
            static Dress On(ArRun r, float s)
            {
                if (s < r.First - 0.1f || s + ArPanel > r.Len + 0.1f)
                    return Dress.None;  // (what's left over at an end)
                if (r.Len >= LampRun)
                {
                    int n = Mathf.Max(1, Mathf.RoundToInt(r.Len / LampEvery)), i = Mathf.Min(n - 1, (int)((s + ArHalf) * n / r.Len));
                    float at = (i + 0.5f) * r.Len / n;
                    if (at >= s && at < s + ArPanel)
                        return Dress.Lights;
                }
                var mid = r.At(s + ArHalf, 0f);
                float d = ArDice(mid.x, mid.y, 3);
                return d < BoxShare ? Dress.Box : d > 1f - FacesShare ? Dress.Faces : Dress.None;
            }

            public override string Panel(ArRun r, float s, float w, bool whole)
            {
                var at = r.At(s + w * 0.5f, 0f);
                return whole && On(r, s) == Dress.Box ? "box" : ArOneOf(Drapes, at.x, at.y, 4);
            }

            /// How a moulding ends at a run's end: 1 it goes round an outer corner, -1 into an inner one, 0 the wall goes on.
            static float Turn(ArenaApp a, ArRun r, bool start)
            {
                float s = start ? -3f : r.Len + 3f;
                Vector3 past = r.At(s, 0f, 3f), under = r.At(s, 0f, -3f);
                return a.ArInWall(past.x, past.y) ? -1f : a.ArInWall(under.x, under.y) ? 0f : 1f;
            }

            /// Lit by itself.
            static ArQuad Shining(ArQuad q, Color c)
            {
                q.Out = Vector3.zero;
                q.La = q.Lb = q.Lc = q.Ld = c;
                return q;
            }

            /// A picture `w` wide and z0..z1 high round `mid` on the wall, `off` it: what of it lies in s0..s1.
            static ArQuad Hung(ArenaApp a, string pic, ArRun r, float mid, float w, float z0, float z1, float off, float s0, float s1)
            {
                float a0 = Mathf.Max(s0, mid - w * 0.5f), a1 = Mathf.Min(s1, mid + w * 0.5f);
                return a.ArOf(pic, r.At(a0, z0, off), r.At(a1, z0, off), r.At(a1, z1, off), r.At(a0, z1, off), new Vector3(r.Out.X, r.Out.Y, 0f), Color.white, (a0 - mid) / w + 0.5f, 0f, (a1 - mid) / w + 0.5f, 1f);
            }

            public override void DressPanel(ArenaApp a, ArPiece p, ArRun r, float s0, float s1)
            {
                var face = new Vector3(r.Out.X, r.Out.Y, 0f);
                float at = Mathf.Floor((s0 - r.First) / ArPanel + 0.01f) * ArPanel + r.First, mid = at + ArHalf;
                var on = On(r, at);
                var place = r.At(mid, 0f);
                if (on == Dress.Box)
                    p.Quads.Add(Shining(Hung(a, ArOneOf(Watchers, place.x, place.y, 5), r, mid, 42f, ArchMid - 17.5f, ArchMid + 17.5f, 0.1f, s0, s1), Dim));
                else if (on == Dress.Lights)
                    Glow(p, r, mid, s0, s1);
                else if (on == Dress.Faces)
                    p.Quads.Add(Hung(a, "faces", r, mid, 46f, 17f, 51f, 2.4f, s0, s1));
                // what stands out from it, a piece of its own: else the next panel is drawn over its end
                p = new ArPiece { Mid = r.At((s0 + s1) * 0.5f, ArHalf, 3f), R = 48f, Near = 7f, Out = r.Out, Solid = true };
                a.arPieces.Add(p);
                float e0 = s0 < 0.5f ? Turn(a, r, true) : 0f, e1 = s1 > r.Len - 0.5f ? Turn(a, r, false) : 0f, u = ArPart(s0 - r.First, s1 - s0, ArPanel, out float u1);
                p.Quads.Add(a.ArOf("foot", r.At(s0 - e0 * FootOut, 0f, FootOut), r.At(s1 + e1 * FootOut, 0f, FootOut), r.At(s1 + e1 * FootIn, FootHigh, FootIn), r.At(s0 - e0 * FootIn, FootHigh, FootIn), face, Color.white, u, 0f, u1, 1f));
                p.Quads.Add(a.ArOf("cornice", r.At(s0 - e0 * LedgeIn, LedgeLow, LedgeIn), r.At(s1 + e1 * LedgeIn, LedgeLow, LedgeIn), r.At(s1 + e1 * LedgeOut, PvWallH, LedgeOut), r.At(s0 - e0 * LedgeOut, PvWallH, LedgeOut), face, Color.white, u, 0f, u1, 1f));
                p.Quads.Add(a.ArOf("cope", r.At(s0 - e0 * FootIn, FootHigh, FootIn), r.At(s1 + e1 * FootIn, FootHigh, FootIn), r.At(s1, FootHigh, 0f), r.At(s0, FootHigh, 0f), Sky, Color.white, u, 0.4f, u1, 0.7f));  // (its top)
                if (on == Dress.Lights)
                    Footlights(a, p, r, s0 < mid - 1f ? mid - 2f * LightEvery : mid, s0 < mid - 1f ? 2 : 3);
                if (on == Dress.Box)
                    Parapet(a, p, r, mid, s0 < mid - 1f);
                // half columns on the joints
                if (Joint(r, s0))
                    Column(a, p, r, s0, 1f);
                if (Joint(r, s1))
                    Column(a, p, r, s1, -1f);
            }

            /// The footlights' light on the velvet over them, strongest at the hem.
            static void Glow(ArPiece p, ArRun r, float mid, float s0, float s1)
            {
                const float most = 0.42f, low = FootHigh, half = 24f, high = 52f;
                float k0 = Mathf.Clamp01(1.25f - Mathf.Abs(s0 - mid) / ArHalf), k1 = Mathf.Clamp01(1.25f - Mathf.Abs(s1 - mid) / ArHalf);
                for (int i = 0; i < 2; i++)
                {
                    float z0 = i == 0 ? low : half, z1 = i == 0 ? half : high, a0 = i == 0 ? most : most * 0.42f, a1 = i == 0 ? most * 0.42f : 0f;
                    p.Quads.Add(new ArQuad { A = r.At(s0, z0, 0.1f), B = r.At(s1, z0, 0.1f), C = r.At(s1, z1, 0.1f), D = r.At(s0, z1, 0.1f),
                        La = Warm.WithAlpha(a0 * k0), Lb = Warm.WithAlpha(a0 * k1), Lc = Warm.WithAlpha(a1 * k1), Ld = Warm.WithAlpha(a1 * k0) });
                }
            }

            /// `n` footlights from `s` on.
            static void Footlights(ArenaApp a, ArPiece p, ArRun r, float s, int n)
            {
                if (a.pvGpu)
                    p.Wires = new ArWire[n];
                for (int i = 0; i < n; i++)
                {
                    Vector3 foot = r.At(s + i * LightEvery, 0f, LightOut);
                    if (a.pvGpu)
                        p.Wires[i] = new ArWire { A = foot + new Vector3(0f, 0f, -1.6f), B = foot + new Vector3(0f, 0f, 11.4f), Half = 5.5f, Pic = "footlight", Col = Lit, U1 = 1f };
                    else
                        a.ArBoxQuads(p.Quads, foot.x - 3f, foot.y - 3f, 0f, foot.x + 3f, foot.y + 3f, 7f, Brass);
                }
            }

            static bool Joint(ArRun r, float s) => s > 6f && s < r.Len - 6f && Mathf.Abs(Mathf.Repeat(s - r.First + ArHalf, ArPanel) - ArHalf) < 0.5f;

            static void Column(ArenaApp a, ArPiece p, ArRun r, float s, float way)
            {
                float own = (way < 0f ? 1.1f : 0.9f), end = s + way * ColumnHalf;
                Vector3 m0 = r.At(s, ColumnLow, 4f), m1 = r.At(s, ColumnHigh, 4f), e0 = r.At(end, ColumnLow, 0.8f), e1 = r.At(end, ColumnHigh, 0.8f), face = new Vector3(r.Out.X, r.Out.Y, 0f);
                var c = new Color(own, own, own, 1f);
                p.Quads.Add(way < 0f ? a.ArOf("column", e0, m0, m1, e1, face, c, 0f, 0f, 0.5f, 1f) : a.ArOf("column", m0, e0, e1, m1, face, c, 0.5f, 0f, 1f, 1f));
            }

            /// Half of a box's parapet, bowed out from the wall, velvet over its rail: `left` of its middle or right of it.
            static void Parapet(ArenaApp a, ArPiece p, ArRun r, float mid, bool left)
            {
                const int n = 4;
                float from = left ? 0f : 0.5f;
                var face = new Vector3(r.Out.X, r.Out.Y, 0f);
                for (int i = 0; i < n; i++)
                {
                    float t0 = from + i * 0.5f / n, t1 = from + (i + 1) * 0.5f / n, a0 = MathX.Pi * (1f - t0), a1 = MathX.Pi * (1f - t1);
                    float s0 = mid + Mathf.Cos(a0) * RailHalf, s1 = mid + Mathf.Cos(a1) * RailHalf, d0 = Mathf.Sin(a0) * RailOut, d1 = Mathf.Sin(a1) * RailOut;
                    p.Quads.Add(new ArQuad { A = r.At(s0, RailHigh, d0), B = r.At(s1, RailHigh, d1), C = r.At(s1, RailHigh, 0f), D = r.At(s0, RailHigh, 0f), Out = Sky, Own = Wine });
                    float k = 1.06f - 0.22f * Mathf.Abs(t0 + t1 - 0.8f);  // (rounder than its light alone would have it)
                    p.Quads.Add(a.ArOf("parapet", r.At(s0, RailLow, d0 * 0.8f), r.At(s1, RailLow, d1 * 0.8f), r.At(s1, RailHigh, d1), r.At(s0, RailHigh, d0), face, new Color(k, k, k, 1f), t0, 0f, t1, 1f));
                }
            }

            /// What the footlights and the small light in each box throw on the walls and the floor.
            public override void DressRun(ArenaApp a, ArRun r)
            {
                for (float s = r.First; s + ArPanel < r.Len + 0.1f; s += ArPanel)
                {
                    float mid = s + ArHalf;
                    var on = On(r, s);
                    if (on == Dress.Box)
                        a.arLamps.Add(new ArLamp { At = r.At(mid, 40f, 13f), Out = r.Out, Light = Box, Reach = 110f });
                    if (on != Dress.Lights)
                        continue;
                    a.arLamps.Add(new ArLamp { At = r.At(mid, LampZ, 15f), Out = r.Out });
                    a.arPieces.Add(new ArPiece { Mid = r.At(mid, 20f, 1f), R = 48f, Near = 1.5f, Out = r.Out, Solid = true, Glow = true, Halo = LampLight.WithAlpha(0.20f), HaloR = 44f });
                }
            }

            // --- On top -----------------------------------------------------------------------------------------------------------------------

            /// `t` along the line y = `line` (alongX) or x = `line`.
            static Vector3 Along(bool alongX, float line, float t, float z) => alongX ? new Vector3(t, line, z) : new Vector3(line, t, z);

            /// How a top's edge ends, 2 past its end at `t`: 1 the wall ends there, -1 another stands out from it, 0 it goes on.
            static float Ends(ArenaApp a, bool alongX, float line, float way, float t)
            {
                Vector3 past = Along(alongX, line + 2f * way, t, 0f), under = Along(alongX, line - 2f * way, t, 0f);
                return a.ArInWall(past.x, past.y) ? -1f : a.ArInWall(under.x, under.y) ? 0f : 1f;
            }

            /// How far past a top edge's end it reaches, `o` out from the wall.
            static float Mitre(float end, float o) => o > 0f || end > 0f ? end * o : 0f;
            static float CopeZ(float o) => PvWallH + (LedgeOut - o) * 0.05f;

            /// The gilt cornice from above, its edge out over the wall's face.
            public override bool DressEdge(ArenaApp a, ArPiece top, bool alongX, float line, float from, float to, float way)
            {
                float e0 = Ends(a, alongX, line, way, from - 2f), e1 = Ends(a, alongX, line, way, to + 2f);
                float u = ArPart(from - (alongX ? ArLatX : ArLatY), to - from, ArPanel, out float u1);
                bool turned = alongX == way < 0f, inner = e0 < 0f || e1 < 0f;  // turned: left to right as you look at it from outside
                for (int i = 0; i < (inner ? 2 : 1); i++)  // (into an inner corner: mitred up to the wall's own edge, then straight; DressTop fills the corner)
                {
                    float o0 = i == 0 ? LedgeOut : 0f, o1 = inner && i == 0 ? 0f : -CopeIn, v0 = (LedgeOut - o0) / (LedgeOut + CopeIn), v1 = (LedgeOut - o1) / (LedgeOut + CopeIn);
                    Vector3 a0 = Along(alongX, line + o0 * way, from - Mitre(e0, o0), CopeZ(o0)), a1 = Along(alongX, line + o0 * way, to + Mitre(e1, o0), CopeZ(o0));
                    Vector3 b0 = Along(alongX, line + o1 * way, from - Mitre(e0, o1), CopeZ(o1)), b1 = Along(alongX, line + o1 * way, to + Mitre(e1, o1), CopeZ(o1));
                    top.Quads.Add(turned ? a.ArOf("cope", a1, a0, b0, b1, Sky, Color.white, u, v0, u1, v1) : a.ArOf("cope", a0, a1, b1, b0, Sky, Color.white, u, v0, u1, v1));
                }
                return true;
            }

            /// The fly floor: boards along the wall, two ropes on them, a coil or a pair of sandbags here and there; rails and stage lamps where there's no
            /// floor behind the wall.
            public override void DressTop(ArenaApp a, ArPiece top, float x0, float y0, float x1, float y1, bool alongX, float length)
            {
                bool thin = length > 0f;
                float mx = (x0 + x1) * 0.5f, my = (y0 + y1) * 0.5f, off = 44f;
                bool rim = length >= RimRun && (alongX ? !a.ArOnFloor(mx, my - off) || !a.ArOnFloor(mx, my + off) : !a.ArOnFloor(mx - off, my) || !a.ArOnFloor(mx + off, my));
                bool roped = thin && !rim && length >= ArPanel;
                top.Quads.RemoveAt(0);
                int n = 0;
                for (float y = y0; y < y1 - 0.5f;)
                {
                    float ny = thin && alongX ? y1 : ArNext(y, y1, ArHalf);
                    for (float x = x0; x < x1 - 0.5f;)
                    {
                        float nx = thin && !alongX ? x1 : ArNext(x, x1, ArHalf), u = 0f, v = 0f, u1 = 1f, v1 = 1f;
                        if (!(thin && !alongX)) u = ArPart(x - ArLatX, nx - x, ArHalf, out u1);
                        if (!(thin && alongX)) v = ArPart(y - ArLatY, ny - y, ArHalf, out v1);
                        float d = ArDice(x, y, 23);
                        bool whole = roped && (alongX ? nx - x : ny - y) > ArHalf - 1f;
                        string pic = !roped ? ArOneOf(Flies, x, y, 11) : whole && d < 0.16f ? "coil" : whole && d < 0.38f ? ArOneOf(Bags, x, y, 12) : ArOneOf(Ropes, x, y, 11);
                        Vector3 sw = new Vector3(x, ny, PvWallH), se = new Vector3(nx, ny, PvWallH), ne = new Vector3(nx, y, PvWallH), nw = new Vector3(x, y, PvWallH);
                        ArQuad q;
                        if (alongX)
                            q = a.ArOf(pic, sw, se, ne, nw, Sky, Color.white, u, 1f - v1, u1, 1f - v);
                        else
                        {
                            q = a.ArOf(pic, sw, se, ne, nw, Sky, Color.white, 1f - v1, u, 1f - v, u1);
                            q.Turn = true;  // (the boards run along the wall)
                        }
                        top.Quads.Insert(n++, q);
                        x = nx;
                    }
                    y = ny;
                }
                for (int i = 0; i < 4; i++)  // the cornice's own corner, where two walls meet
                {
                    float sx = i % 2 == 0 ? -1f : 1f, sy = i < 2 ? -1f : 1f, cx = sx < 0f ? x0 : x1, cy = sy < 0f ? y0 : y1;
                    if (a.ArInWall(cx + sx * 2f, cy + sy * 2f) || !a.ArInWall(cx + sx * 2f, cy - sy * 2f) || !a.ArInWall(cx - sx * 2f, cy + sy * 2f))
                        continue;
                    float ax = Mathf.Min(cx, cx - sx * CopeIn), ay = Mathf.Min(cy, cy - sy * CopeIn), z = PvWallH + 0.3f;
                    top.Quads.Add(a.ArOf("cope", new Vector3(ax, ay + CopeIn, z), new Vector3(ax + CopeIn, ay + CopeIn, z), new Vector3(ax + CopeIn, ay, z), new Vector3(ax, ay, z), Sky, Color.white, 0.1f, 0.7f, 0.13f, 1f));
                }
                if (rim)
                    Rim(a, top, x0, y0, x1, y1, alongX, a.ArOnFloor(alongX ? mx : mx + off, alongX ? my + off : my) ? 1f : -1f);
            }

            /// Iron rails down the middle of an outer wall, a post on every second slab and a stage lamp between two, turned to the floor (`way`).
            static void Rim(ArenaApp a, ArPiece top, float x0, float y0, float x1, float y1, bool alongX, float way)
            {
                float s0 = alongX ? x0 : y0, s1 = alongX ? x1 : y1, line = (alongX ? y0 + y1 : x0 + x1) * 0.5f, first = (alongX ? ArLatX : ArLatY) + ArHalf * 0.5f;
                top.R += 24f;
                for (float s = s0; s < s1 - 0.05f;)  // (the picture begins again at each post)
                {
                    float next = Mathf.Min(s1, (Mathf.Floor((s - first) / ArPanel + 0.001f) + 1f) * ArPanel + first), from = Mathf.Repeat((s - first) / ArPanel + 0.0005f, 1f), to = Mathf.Min(1f, from + (next - s) / ArPanel);
                    Vector3 l0 = Along(alongX, line, s, PvWallH), r0 = Along(alongX, line, next, PvWallH), l1 = Along(alongX, line, s, PvWallH + RailingHigh), r1 = Along(alongX, line, next, PvWallH + RailingHigh), side = alongX ? new Vector3(0f, 1f, 0f) : new Vector3(-1f, 0f, 0f);
                    top.Quads.Add(a.ArOf("railing", l0, r0, r1, l1, side, Iron, from, 0f, to, 1f));
                    top.Quads.Add(a.ArOf("railing", r0, l0, l1, r1, side * -1f, Iron, to, 0f, from, 1f));
                    s = next;
                }
                for (int i = 0; i < 2; i++)  // (the rails from above, for a wall that runs away from you)
                {
                    float hx = alongX ? (x1 - x0) * 0.5f : 0.9f, hy = alongX ? 0.9f : (y1 - y0) * 0.5f, mx = (x0 + x1) * 0.5f, my = (y0 + y1) * 0.5f, z = PvWallH + (i == 0 ? 6f : 14f);
                    top.Quads.Add(new ArQuad { A = new Vector3(mx - hx, my + hy, z), B = new Vector3(mx + hx, my + hy, z), C = new Vector3(mx + hx, my - hy, z), D = new Vector3(mx - hx, my - hy, z), Out = Sky, Own = Iron });
                }
                float at = Mathf.Ceil((s0 - first - ArHalf) / ArPanel - 0.001f) * ArPanel + first + ArHalf;
                if (at > s0 + 7f && at < s1 - 7f)
                    StageLamp(a, top, Along(alongX, line, at, PvWallH + LampUp), alongX ? new Vector3(0f, way, 0f) : new Vector3(way, 0f, 0f));
            }

            /// A stage lamp's iron case round `c`, leaning down the way it looks, a dim warm lens in it.
            static void StageLamp(ArenaApp a, ArPiece top, Vector3 c, Vector3 way)
            {
                const float w = 5.2f, long_ = 7.5f;
                Vector3 to = (way + new Vector3(0f, 0f, -0.72f)).normalized, up = (way * 0.72f + new Vector3(0f, 0f, 1f)).normalized, right = new Vector3(way.y, -way.x, 0f);  // (right as you look at the lens)
                a.ArBoxQuads(top.Quads, c.x - 1f, c.y - 1f, PvWallH, c.x + 1f, c.y + 1f, c.z - 3f, Iron);
                System.Func<float, float, float, Vector3> at = (r, u, f) => c + right * (r * w) + up * (u * w) + to * (f * long_);
                top.Quads.Add(new ArQuad { A = at(1f, -1f, -1f), B = at(-1f, -1f, -1f), C = at(-1f, 1f, -1f), D = at(1f, 1f, -1f), Out = way * -1f, Own = Iron });
                top.Quads.Add(new ArQuad { A = at(-1f, -1f, -1f), B = at(-1f, -1f, 1f), C = at(-1f, 1f, 1f), D = at(-1f, 1f, -1f), Out = right * -1f, Own = Iron });
                top.Quads.Add(new ArQuad { A = at(1f, -1f, 1f), B = at(1f, -1f, -1f), C = at(1f, 1f, -1f), D = at(1f, 1f, 1f), Out = right, Own = Iron });
                top.Quads.Add(new ArQuad { A = at(-1f, -1f, 1f), B = at(1f, -1f, 1f), C = at(1f, 1f, 1f), D = at(-1f, 1f, 1f), Out = way, Own = Iron });
                top.Quads.Add(Shining(a.ArOf("lens", at(-1.1f, -1.1f, 1.01f), at(1.1f, -1.1f, 1.01f), at(1.1f, 1.1f, 1.01f), at(-1.1f, 1.1f, 1.01f), Vector3.zero, Color.white), Dim));
                top.Quads.Add(new ArQuad { A = at(-1f, 1f, 1f), B = at(1f, 1f, 1f), C = at(1f, 1f, -1f), D = at(-1f, 1f, -1f), Out = Sky, Own = Iron });
            }

            // --- The floor --------------------------------------------------------------------------------------------------------------------

            /// Now and then a trap, or tape where someone once had to stand; none near the middle, where the ring is.
            public override string Rare(float x, float y, float dice)
            {
                float dx = x - Middle.X, dy = y - Middle.Y;
                if (dx * dx + dy * dy < NearMiddle * NearMiddle)
                    return null;
                return dice < TrapShare ? ArOneOf(Traps, x, y, 9) : dice < TrapShare + TapeShare ? ArOneOf(Tapes, x, y, 9) : null;
            }

            /// The chalk ring and the follow spot on it, as near the middle as there's room.
            public override void DressFloor(ArenaApp a)
            {
                float bx = 0f, by = 0f, best = 320f;
                for (int j = -8; j <= 8; j++)
                    for (int i = -8; i <= 8; i++)
                    {
                        float x = Middle.X + i * ArHalf, y = Middle.Y + j * ArHalf, far = Mathf.Sqrt(i * i + j * j) * ArHalf;
                        if (far < best && Clear(a, x, y)) { best = far; bx = x; by = y; }
                    }
                if (best >= 320f)
                    return;
                a.arLamps.Add(new ArLamp { At = new Vector3(bx, by, 80f), Light = Follow, Reach = 210f });
                foreach (string pic in new[] { "pool", "ring" })
                {
                    var p = new ArPiece { Mid = new Vector3(bx, by, 0f), R = RingR * 1.42f };
                    for (int j = 0; j < 6; j++)
                        for (int i = 0; i < 6; i++)  // (in squares: the lamps' light falls off across it)
                        {
                            float x = bx - RingR + i * ArHalf, y = by - RingR + j * ArHalf;
                            p.Quads.Add(a.ArOf(pic, new Vector3(x, y + ArHalf, 0f), new Vector3(x + ArHalf, y + ArHalf, 0f), new Vector3(x + ArHalf, y, 0f), new Vector3(x, y, 0f), Sky, pic == "pool" ? Spot : Chalk, i / 6f, 1f - (j + 1) / 6f, (i + 1) / 6f, 1f - j / 6f));
                        }
                    a.arPaint.Add(p);
                }
            }

            static bool Clear(ArenaApp a, float x, float y)
            {
                for (int i = 0; i < 3; i++)
                {
                    float w = i == 0 ? RingR : i == 1 ? RingR * 0.71f : RingR * 0.4f, h = i == 0 ? RingR * 0.4f : i == 1 ? RingR * 0.71f : RingR;
                    if (!a.ArFree(x - w, y - h, x + w, y + h))
                        return false;
                }
                return true;
            }

            public override void Crate(Prop p, out string top, out string side, out float h)
            {
                bool heavy = p.Kind == PropKind.HeavyCrate;
                int k = (p.Seed & 0xffff) % TrunkTops.Length;
                top = heavy ? "casetop" : TrunkTops[k];
                side = heavy ? "caseside" : TrunkSides[k];
                h = heavy ? 34f : 31f;
            }
        }
    }
}
