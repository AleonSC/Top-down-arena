using UnityEngine;

namespace Arena
{
    /// The Warden's arena in the 3D view: a cellblock (the owner's pick, Dec 24; the mockup: Tools/Blender/ArenaMockup, `LOOK=cellblock`). Bare
    /// concrete over a teal dado with an orange line between them, cell doors with lit barred windows, caged lamps, razor wire along the
    /// outer walls and pipes along the inner ones; slabs, drains, block letters and yellow lines on the floor; pine and steel crates.
    public partial class ArenaApp
    {
        sealed class CellblockTheme : ArTheme
        {
            const float DoorShare = 0.28f, SignShare = 0.2f, DoorRun = 140f;  // doors and signs on whole panels, on walls at least this long
            const float LampEvery = 216f, LampRun = 100f;
            const float LineOut = 24f, LineRun = 360f, LineShare = 0.6f;       // the yellow line: this far out from a long wall
            const float WireZ = 82f, WireHalf = 11f, PostEvery = 108f;
            static readonly string[] Plain = { "panel0", "panel1", "panel2", "panel3" }, Doors = { "door0", "door1", "door2", "door3", "door4", "door5" }, Signs = { "sign0", "sign1" };
            static readonly string[] Blocks = { "block0", "block1", "block2", "block3" }, Crates = { "cratetop0", "cratetop1", "cratetop2" }, Sides = { "crateside0", "crateside1" };
            static readonly Color Iron = new Color(0.13f, 0.135f, 0.14f), Wire = new Color(0.50f, 0.53f, 0.57f), Yellow = new Color(0.80f, 0.50f, 0.13f, 0.85f), Letter = new Color(0.68f, 0.68f, 0.66f, 0.72f);

            public CellblockTheme()
            {
                Kit = "Cellblock";
                Slabs = new[] { "slab0", "slab1", "slab2", "slab3", "slab4", "slab5", "slab6", "slab7", "slab8", "slab9" };
                Crust = "crust";
                CrustOver = 3;
                Drain = "drain";
                DrainShare = 0.045f;
                South = new Color(0.45f, 0.49f, 0.52f);
                West = new Color(0.41f, 0.45f, 0.48f);
                East = new Color(0.36f, 0.31f, 0.33f);
                North = new Color(0.34f, 0.28f, 0.31f);
                Up = new Color(0.75f, 0.83f, 0.91f);
                Floor = new Color(0.84f, 0.88f, 0.93f);
                LampLight = new Color(1.06f, 0.79f, 0.47f);
                LampReach = 175f;
                LampZ = 53f;
                Edge = new Color(0.78f, 0.80f, 0.80f, 0.55f);
                Beyond = new Color(0.10f, 0.11f, 0.125f);
                Shaft = Slabs; ShaftTint = new Color(1.45f, 1.5f, 1.55f);
            }

            public override string Panel(ArRun r, float s, float w, bool whole)
            {
                var mid = r.At(s + w * 0.5f, 0f);
                float x = mid.x, y = mid.y;
                if (whole && r.Len >= DoorRun)
                {
                    int nth = Mathf.FloorToInt(x / ArPanel) + Mathf.FloorToInt(y / ArPanel) * 2;  // (counts along a wall: no door beside its twin, a sign on every third panel at most)
                    float d = ArDice(x, y, 3);
                    if (d < DoorShare)
                        return Doors[(nth % Doors.Length + Doors.Length) % Doors.Length];
                    if (nth % 3 == 0 && d > 1f - SignShare)
                        return ArOneOf(Signs, x, y, 6);
                }
                return ArOneOf(Plain, x, y, 4);
            }

            /// Lamps along a wall, over the joints between panels.
            public override void DressRun(ArenaApp a, ArRun r)
            {
                if (r.Len < LampRun)
                    return;
                int n = Mathf.Max(1, Mathf.RoundToInt(r.Len / LampEvery));
                for (int i = 0; i < n; i++)
                {
                    float s = r.First + Mathf.Round(((i + 0.5f) * r.Len / n - r.First) / ArPanel) * ArPanel;
                    if (s < 8f || s > r.Len - 8f)
                        continue;
                    Vector3 at = r.At(s, LampZ, 12f), mid = r.At(s, LampZ, 2f);
                    a.arLamps.Add(new ArLamp { At = at, Out = r.Out });
                    var p = new ArPiece { Mid = mid, R = 24f, Near = 1.5f, Out = r.Out, Solid = true, Glow = true };
                    const float w = 6.5f, d = 4f;
                    Vector3 lo = r.At(s - w, 0f), hi = r.At(s + w, 0f, d);
                    a.ArBoxQuads(p.Quads, Mathf.Min(lo.x, hi.x), Mathf.Min(lo.y, hi.y), LampZ - w, Mathf.Max(lo.x, hi.x), Mathf.Max(lo.y, hi.y), LampZ + w, Iron);
                    var glass = a.ArOf("lamp", r.At(s - w, LampZ - w, d + 0.1f), r.At(s + w, LampZ - w, d + 0.1f), r.At(s + w, LampZ + w, d + 0.1f), r.At(s - w, LampZ + w, d + 0.1f), Vector3.zero, Color.white);
                    glass.La = glass.Lb = glass.Lc = glass.Ld = a.pvGpu ? new Color(0.58f, 0.56f, 0.52f, 1f) : glass.Own;  // (lit by itself)
                    p.Quads.Add(glass);
                    a.arPieces.Add(p);
                }
            }

            /// Razor wire where there's no floor behind the wall, pipes along some of the others.
            public override void DressTop(ArenaApp a, ArPiece top, float x0, float y0, float x1, float y1, bool alongX, float length)
            {
                if (length < PostEvery)
                    return;  // (a block, or a short wall)
                float mx = (x0 + x1) * 0.5f, my = (y0 + y1) * 0.5f, off = 44f;
                bool outer = alongX ? !a.ArOnFloor(mx, my - off) || !a.ArOnFloor(mx, my + off) : !a.ArOnFloor(mx - off, my) || !a.ArOnFloor(mx + off, my);
                float s0 = alongX ? x0 : y0, s1 = alongX ? x1 : y1, line = alongX ? my : mx;
                if (outer)
                {
                    float u0 = Mathf.Repeat(s0 - ArLatX, ArPanel) / ArPanel, u1 = u0 + (s1 - s0) / ArPanel;
                    top.R += 26f;
                    top.Wires = new[] { new ArWire { A = alongX ? new Vector3(x0, my, WireZ) : new Vector3(mx, y0, WireZ), B = alongX ? new Vector3(x1, my, WireZ) : new Vector3(mx, y1, WireZ), Half = WireHalf, Pic = "wire", Col = Wire, U0 = u0, U1 = Mathf.Min(1f, u1) } };
                    float post = Mathf.Ceil((s0 - ArLatX) / PostEvery) * PostEvery + ArLatX;
                    if (post < s1 - 0.5f)
                    {
                        top.Solid = true;
                        a.ArBoxQuads(top.Quads, (alongX ? post : mx) - 1f, (alongX ? my : post) - 1f, PvWallH, (alongX ? post : mx) + 1f, (alongX ? my : post) + 1f, WireZ + 10f, Iron);
                    }
                    return;
                }
                if (length < 216f || ArDice(line, alongX ? 1f : 2f, 2) > 0.6f)
                    return;
                // a pair of pipes down its middle, on brackets; they stop short of its ends
                const float Short = 20f;
                float p0 = Mathf.Max(s0, (alongX ? LidBox.X0 : LidBox.Y0) + Short), p1 = Mathf.Min(s1, (alongX ? LidBox.X1 : LidBox.Y1) - Short);
                if (p1 - p0 < 1f)
                    return;
                top.Solid = true;
                float bracket = s0 + ArHalf * 0.5f;
                if (bracket < p1 - 4f && bracket > p0 + 4f && Mathf.FloorToInt((s0 - ArLatX) / ArHalf + 0.1f) % 2 == 0)
                    Bar(a, top, alongX, line, bracket - 4f, bracket + 4f, -8f, 7f, 2.6f);
                Bar(a, top, alongX, line, p0, p1, -5.9f, -2.1f, 4.2f);
                Bar(a, top, alongX, line, p0, p1, 1.7f, 4.3f, 3.2f);
            }

            /// A black bar on a wall's top: from..to along it, a..b across it.
            static void Bar(ArenaApp a, ArPiece top, bool alongX, float line, float from, float to, float x, float y, float h) =>
                a.ArBoxQuads(top.Quads, alongX ? from : line + x, alongX ? line + x : from, PvWallH, alongX ? to : line + y, alongX ? line + y : to, PvWallH + h, Iron);

            public override void DressFloor(ArenaApp a)
            {
                // Yellow lines along the long walls, where there's room to walk beside them
                var g = a.arUnion.Edges;
                for (int i = 0; i < g.Length; i += 4)
                {
                    bool alongX = g[i + 1] == g[i + 3];
                    float s0 = alongX ? g[i] : g[i + 1], s1 = alongX ? g[i + 2] : g[i + 3], at = alongX ? g[i + 1] : g[i];
                    if (s1 - s0 < LineRun || ArDice(s0, at, 9) > LineShare)
                        continue;
                    float mid = (s0 + s1) * 0.5f + 1.3f, way = a.ArInWall(alongX ? mid : at + 2f, alongX ? at + 2f : mid) ? -1f : 1f, y = at + way * LineOut;
                    for (float s = s0 + ArHalf; s <= s1 - ArHalf * 2f + 0.5f; s += ArHalf)
                    {
                        float n0 = Mathf.Min(at + way * 3f, at + way * 100f), n1 = Mathf.Max(at + way * 3f, at + way * 100f);
                        if (!(alongX ? a.ArFree(s, n0, s + ArHalf, n1) : a.ArFree(n0, s, n1, s + ArHalf)))
                            continue;
                        a.ArPaintAt("line", alongX ? s + ArHalf * 0.5f : y, alongX ? y : s + ArHalf * 0.5f, ArHalf, 3.4f, Yellow, !alongX);
                    }
                }
                foreach (var b in Bays(a, 30f))  // (and round where crates are kept)
                {
                    a.ArPaintRow("line", b.X0, b.X1, b.Y0 + 1.7f, true, 3.4f, Yellow);
                    a.ArPaintRow("line", b.X0, b.X1, b.Y1 - 1.7f, true, 3.4f, Yellow);
                    a.ArPaintRow("line", b.Y0, b.Y1, b.X0 + 1.7f, false, 3.4f, Yellow);
                    a.ArPaintRow("line", b.Y0, b.Y1, b.X1 - 1.7f, false, 3.4f, Yellow);
                }
                // One piece of lettering a cell's worth of floor, in its most open place
                const float cell = 900f, w = 156f, h = 40f, pad = 16f;
                foreach (var r in a.arFloors)
                    for (float cy = r.Y0; cy < r.Y1 - 200f; cy += cell)
                        for (float cx = r.X0; cx < r.X1 - 300f; cx += cell)
                        {
                            float bx = 0f, by = 0f, best = float.MaxValue;
                            for (float y = cy + 60f; y < Mathf.Min(cy + cell, r.Y1) - 60f; y += ArHalf)
                                for (float x = cx + 120f; x < Mathf.Min(cx + cell, r.X1) - 120f; x += ArHalf)
                                {
                                    float far = Mathf.Abs(x - cx - cell * 0.5f) + Mathf.Abs(y - cy - cell * 0.5f) + ArDice(x, y, 7) * 260f;
                                    if (far < best && a.ArFree(x - w * 0.5f - pad, y - h * 0.5f - pad, x + w * 0.5f + pad, y + h * 0.5f + pad))
                                    {
                                        best = far; bx = x; by = y;
                                    }
                                }
                            if (best < float.MaxValue)
                            {
                                bool no = ArDice(cx, cy, 8) < 0.35f;
                                a.ArPaintAt(no ? "noentry" : ArOneOf(Blocks, cx, cy, 6), bx, by, no ? 176f : w, h, Letter);
                            }
                        }
            }

            public override void Crate(Prop p, out string top, out string side, out float h)
            {
                bool heavy = p.Kind == PropKind.HeavyCrate;
                top = heavy ? "steeltop" : Crates[(p.Seed & 0xffff) % Crates.Length];
                side = heavy ? "steelside" : Sides[(p.Seed >> 4 & 0xffff) % Sides.Length];
                h = heavy ? 34f : 32f;
            }
        }
    }
}
