using UnityEngine;

namespace Arena
{
    /// The Singularity's arena in the 3D view: its event horizon (the owner's pick, Dec 25; the mockup: Tools/Blender/ArenaMockup, `LOOK=horizon`).
    /// Every wall is black, seen by the light bent round it: white hot along its edge, running, sinking down its face and in over its top; along the
    /// outer walls it's as wide as the wall. Past them there's nothing, then the disc burning all round. The floor is dark glass over stars, with the
    /// walls' light mirrored in it and rings where space bends round the middle; crates are blocks of black glass with star trails in them.
    public partial class ArenaApp
    {
        sealed class HorizonTheme : ArTheme
        {
            const float Loop = 504f, Long = 540f;           // the light's pictures: how much of it there is before it begins again, and how far they reach (horizon.py: LONG, LAP)
            const float Run = 13f, DiscRun = 34f;           // how fast it runs, units a second
            const float EdgeLow = 22f;                      // how far down a face it sinks
            const float BandWide = 13f, RimWide = 36f;      // how far in over a top it goes; the same on an outer wall
            const float DiscGap = 84f, DiscWide = 560f, DiscZ = -60f, DiscBig = 4f, DiscLit = 0.7f;
            const int DiscRows = 4, DiscTurn = 12;          // its quads across it, and round a corner
            const float RingsWide = 350f, RingsCell = 50f;
            const int Walls = 7;
            static readonly string[] Faces = { "wall0", "wall1", "wall2", "wall3", "wall4", "wall5", "wall6" };
            static readonly string[] BlockTops = { "blocktop0", "blocktop1" }, BlockSides = { "blockside0", "blockside1" };
            static readonly Color Spill = new Color(0.30f, 0.22f, 0.66f, 0.10f), Bent = new Color(0.62f, 0.76f, 1f, 0.72f), Deeper = new Color(0.12f, 0.40f, 1f, 0.9f);

            public HorizonTheme()
            {
                Kit = "Horizon";
                Deep = 1f; Gain = 1f;  // (painted as it should look)
                Shining = true;
                Ground = "ground";
                GroundOver = Walls;
                Tops = new[] { "top" };
                Joined = true;
                South = new Color(1f, 1f, 1f);
                West = new Color(0.92f, 0.92f, 0.94f);
                East = new Color(0.82f, 0.82f, 0.86f);
                North = new Color(0.72f, 0.72f, 0.78f);
                Up = new Color(1f, 1f, 1f);
                Floor = new Color(1f, 1f, 1f);
                Beyond = new Color(0.010f, 0.008f, 0.022f);
                Shaft = Faces; ShaftTint = new Color(2.6f, 2.3f, 2.8f);
            }

            // --- Its light --------------------------------------------------------------------------------------------------------------------

            /// A stretch of running light, t0..t1 along its picture (`big` times as big here), v0..v1 across it (1: its hot side), `k` as bright as it was
            /// made; lean0, lean1: how much further along its corners D and C are.
            static ArQuad Light(ArenaApp a, string pic, Vector3 pa, Vector3 pb, Vector3 pc, Vector3 pd, float t0, float t1, float v0, float v1, float k = 1f, float lean0 = 0f, float lean1 = 0f, float big = 1f, float run = Run)
            {
                float over = Long * big, from = Mathf.Repeat(t0 / big, Loop) * big;
                var q = a.ArOf(pic, pa, pb, pc, pd, Vector3.zero, Color.white, from / over, v0, (from + t1 - t0) / over, v1);
                q.Glow = true;
                if (a.pvGpu)
                {
                    var p = a.arPics[pic];
                    float w = p.U1 - p.U0;
                    q.Base = p.U0; q.Loop = w * Loop / Long; q.Flow = w * run / over; q.Lean0 = w * lean0 / over; q.Lean1 = w * lean1 / over;
                    q.La = q.Lb = q.Lc = q.Ld = new Color(0.5f * k, 0.5f * k, 0.5f * k, 1f);  // (a half is as it was made: View.shader)
                }
                else  // (no pictures: its middle colour, falling away)
                {
                    Color c = new Color(q.Own.r, q.Own.g, q.Own.b, 1f), hot = c.WithAlpha(Mathf.Min(1f, 1.6f * k)), none = c.WithAlpha(0f);
                    q.La = q.Lb = v0 > v1 ? hot : none;
                    q.Lc = q.Ld = v0 > v1 ? none : hot;
                }
                return q;
            }

            /// How far along its line a place on an edge is, left to right as you look at it from outside: the light on a face and on its top run on together.
            static float Along(bool alongX, float way, float at) => alongX ? (at - ArLatX) * way : (ArLatY - at) * way;

            static Vector3 On(bool alongX, float line, float way, float t, float off, float z) =>
                alongX ? new Vector3(ArLatX + t * way, line + off * way, z) : new Vector3(line + off * way, ArLatY - t * way, z);

            // --- Along a wall -----------------------------------------------------------------------------------------------------------------

            public override string Panel(ArRun r, float s, float w, bool whole)
            {
                int n = Mathf.RoundToInt((s - r.First) / ArPanel) - (s < 0.5f && !whole ? 1 : 0) + (int)(ArDice(r.P.X, r.P.Y, 9) * Walls);
                return Faces[r.Len > 0f ? (n + Walls) % Walls : 0];
            }

            public override void DressPanel(ArenaApp a, ArPiece p, ArRun r, float s0, float s1)
            {
                bool alongX = r.Along.Y == 0f;
                float t = Along(alongX, alongX ? r.Out.Y : r.Out.X, alongX ? r.P.X : r.P.Y) + s0;
                p.Quads.Add(Light(a, "edge", r.At(s0, EdgeLow), r.At(s1, EdgeLow), r.At(s1, PvWallH), r.At(s0, PvWallH), t, t + s1 - s0, 0f, 1f));
                var front = r.At((s0 + s1) * 0.5f, 0f, 8f);
                if (a.ArOnFloor(front.x, front.y))
                    Foot(a, p.P, p.Q, r.Out, t);
            }

            /// On the floor at a face's foot: a breath of light, and the edge mirrored (as far under the floor as it stands over it).
            static void Foot(ArenaApp a, V2 p, V2 q, V2 n, float t)
            {
                const float far = 44f;
                Color none = Spill.WithAlpha(0f);
                var foot = new ArPiece { Mid = new Vector3((p.X + q.X) * 0.5f, (p.Y + q.Y) * 0.5f, 0f), R = 78f, Out = n };
                foot.Quads.Add(new ArQuad { A = new Vector3(p.X + n.X * far, p.Y + n.Y * far, 0f), B = new Vector3(q.X + n.X * far, q.Y + n.Y * far, 0f), C = new Vector3(q.X, q.Y, 0f), D = new Vector3(p.X, p.Y, 0f),
                    La = none, Lb = none, Lc = Spill, Ld = Spill, Glow = true });
                V2 mid = (p + q) * 0.5f, on = n.Orthogonal() * 48f;
                if (a.pvGpu && a.ArOnFloor(mid.X + on.X, mid.Y + on.Y) && a.ArOnFloor(mid.X - on.X, mid.Y - on.Y))  // (by the floor's edge it would show past it)
                    foot.Quads.Add(Light(a, "mirror", new Vector3(p.X, p.Y, -EdgeLow), new Vector3(q.X, q.Y, -EdgeLow), new Vector3(q.X, q.Y, -PvWallH), new Vector3(p.X, p.Y, -PvWallH), t, t + (q - p).Length, 0f, 1f));
                a.arPaint.Add(foot);
            }

            public override void DressRun(ArenaApp a, ArRun r) { }

            /// A pillar's side and its slice of the top, the ith of `n`.
            public override void DressPillar(ArenaApp a, ArPiece side, ArPiece lid, V2 c, float r, int i)
            {
                float w = (side.Q - side.P).Length, t = i * w, k = 1f - Mathf.Min(BandWide, r) / r, z = PvWallH;
                side.Quads.Add(Light(a, "edge", Up3(side.P, EdgeLow), Up3(side.Q, EdgeLow), Up3(side.Q, PvWallH), Up3(side.P, PvWallH), t, t + w, 0f, 1f));
                lid.Quads.Add(Light(a, "band", Up3(side.P, z), Up3(side.Q, z), Up3(c + (side.Q - c) * k, z), Up3(c + (side.P - c) * k, z), t, t + w, 1f, 0f));
                Foot(a, side.P, side.Q, side.Out, t);
            }

            static Vector3 Up3(V2 p, float z) => new Vector3(p.X, p.Y, z);

            // --- On top -----------------------------------------------------------------------------------------------------------------------

            /// How far in over a top its edge's light goes: from the floor's side of an outer wall (no floor behind it) all the way.
            static float Reach(ArenaApp a, bool alongX, float line, float way, float at)
            {
                var front = alongX ? new V2(at, line + way * 6f) : new V2(line + way * 6f, at);
                if (!a.ArOnFloor(front.X, front.Y))
                    return BandWide;
                for (float d = 30f; d < 80f; d += 12f)  // (a wall this thick at most: one that runs away from the edge isn't)
                {
                    var p = alongX ? new V2(at, line - way * d) : new V2(line - way * d, at);
                    if (!a.ArInWall(p.X, p.Y))
                        return a.ArOnFloor(p.X, p.Y) ? BandWide : RimWide;
                }
                return BandWide;
            }

            static bool Walled(ArenaApp a, Vector3 p) => a.ArInWall(p.x, p.y);

            public override bool DressEdge(ArenaApp a, ArPiece top, bool alongX, float line, float from, float to, float way)
            {
                float wide = Reach(a, alongX, line, way, (from + to) * 0.5f), t0 = Along(alongX, way, from), t1 = Along(alongX, way, to);
                if (t0 > t1)
                    (t0, t1) = (t1, t0);
                const float z = PvWallH;
                bool cut0 = !Walled(a, On(alongX, line, way, t0 - 3f, -3f, z)), cut1 = !Walled(a, On(alongX, line, way, t1 + 3f, -3f, z));  // (an outer corner: this side's half of it)
                for (float t = t0; t < t1 - 0.05f;)
                {
                    float next = t1 - t < ArHalf + 2f ? t1 : t + ArHalf, lean0 = cut0 && t == t0 ? Mathf.Min(wide, next - t) : 0f, lean1 = cut1 && next == t1 ? -Mathf.Min(wide, next - t - lean0) : 0f;
                    top.Quads.Add(Light(a, wide == RimWide ? "rim" : "band", On(alongX, line, way, t, 0f, z), On(alongX, line, way, next, 0f, z), On(alongX, line, way, next + lean1, -wide, z), On(alongX, line, way, t + lean0, -wide, z),
                        t, next, 1f, 0f, 1f, lean0, lean1));
                    t = next;
                }
                return true;
            }

            /// Where two walls meet in an inner corner: the light goes round it.
            public override void DressTop(ArenaApp a, ArPiece top, float x0, float y0, float x1, float y1, bool alongX, float length)
            {
                for (int j = 0; j < 3; j++)
                    for (int i = 0; i < 3; i++)
                    {
                        if (i == 1 && j == 1)
                            continue;
                        float x = i == 0 ? x0 : i == 1 ? (x0 + x1) * 0.5f : x1, y = j == 0 ? y0 : j == 1 ? (y0 + y1) * 0.5f : y1;
                        for (int k = 0; k < 4; k++)
                        {
                            float dx = k % 2 == 0 ? 1f : -1f, dy = k < 2 ? 1f : -1f;
                            if (i == 0 && dx < 0f || i == 2 && dx > 0f || j == 0 && dy < 0f || j == 2 && dy > 0f)
                                continue;  // (not over this tile)
                            if (!a.ArInWall(x - dx * 2f, y - dy * 2f) && a.ArInWall(x + dx * 2f, y - dy * 2f) && a.ArInWall(x - dx * 2f, y + dy * 2f) && a.ArInWall(x + dx * 2f, y + dy * 2f))
                                Bend(a, top, x, y, dx, dy);
                        }
                    }
            }

            static void Bend(ArenaApp a, ArPiece top, float x, float y, float dx, float dy)
            {
                float w0 = Reach(a, true, y, -dy, x - dx * 8f), w1 = Reach(a, false, x, -dx, y - dy * 8f), way = -dx * dy, most = Mathf.Max(w0, w1);
                const int n = 5;
                const float z = PvWallH;
                var c = new Vector3(x, y, z);
                float t = Along(true, -dy, x), arc = most * 0.6f * MathX.Pi * 0.5f / n;
                for (int i = 0; i < n; i++)
                {
                    float f0 = (float)i / n, f1 = (i + 1f) / n, r0 = Mathf.Lerp(w0, w1, f0), r1 = Mathf.Lerp(w0, w1, f1), t0 = t + way * i * arc, t1 = t0 + way * arc;
                    f0 *= MathX.Pi * 0.5f; f1 *= MathX.Pi * 0.5f;
                    Vector3 p = c + new Vector3(dx * Mathf.Sin(f0), dy * Mathf.Cos(f0), 0f) * r0, q = c + new Vector3(dx * Mathf.Sin(f1), dy * Mathf.Cos(f1), 0f) * r1;
                    if (t0 > t1) { (t0, t1) = (t1, t0); (p, q) = (q, p); }
                    top.Quads.Add(Light(a, most == RimWide ? "rim" : "band", p, q, c, c, t0, t1, 0f, 1f));
                }
            }

            // --- The floor, and past the walls --------------------------------------------------------------------------------------------------

            public override void DressFloor(ArenaApp a)
            {
                Rings(a);
                Disc(a);
            }

            /// The rings' colour at x, y: the innermost pale, those round it deep blue.
            Color Ring(float x, float y) => Color.Lerp(Bent, Deeper, (new V2(x - Middle.X, y - Middle.Y).Length - 104f) / 40f);

            /// Space bent round the middle: thin rings, wherever there's floor.
            void Rings(ArenaApp a)
            {
                foreach (var f in a.arFloors)
                    for (float oy = -RingsWide; oy < RingsWide - 1f; oy += RingsCell)
                        for (float ox = -RingsWide; ox < RingsWide - 1f; ox += RingsCell)
                        {
                            float x0 = Mathf.Max(f.X0, Middle.X + ox), x1 = Mathf.Min(f.X1, Middle.X + ox + RingsCell), y0 = Mathf.Max(f.Y0, Middle.Y + oy), y1 = Mathf.Min(f.Y1, Middle.Y + oy + RingsCell);
                            if (x1 - x0 < 0.5f || y1 - y0 < 0.5f)
                                continue;
                            var q = a.ArOf("rings", new Vector3(x0, y1, 0f), new Vector3(x1, y1, 0f), new Vector3(x1, y0, 0f), new Vector3(x0, y0, 0f), Vector3.zero, Bent,
                                Mathf.Abs(x0 - Middle.X) / RingsWide, 1f - Mathf.Abs(y1 - Middle.Y) / RingsWide, Mathf.Abs(x1 - Middle.X) / RingsWide, 1f - Mathf.Abs(y0 - Middle.Y) / RingsWide);  // (its picture is one quarter, the middle at its top left)
                            q.La = Ring(x0, y1); q.Lb = Ring(x1, y1); q.Lc = Ring(x1, y0); q.Ld = Ring(x0, y0);
                            q.Glow = true;
                            var p = new ArPiece { Mid = new Vector3((x0 + x1) * 0.5f, (y0 + y1) * 0.5f, 0f), R = RingsCell * 0.71f };
                            p.Quads.Add(q);
                            a.arPaint.Add(p);
                        }
            }

            /// The disc: once round everything there is, square with rounded corners, a gap of nothing between.
            static void Disc(ArenaApp a)
            {
                float x0 = float.MaxValue, y0 = x0, x1 = -x0, y1 = -x0;
                foreach (var of in new[] { a.arFloors, a.arBoxes })
                    foreach (var r in of)
                    {
                        x0 = Mathf.Min(x0, r.X0); y0 = Mathf.Min(y0, r.Y0); x1 = Mathf.Max(x1, r.X1); y1 = Mathf.Max(y1, r.Y1);
                    }
                float w = x1 - x0, h = y1 - y0, over = Loop * DiscBig * 0.5f, turn = (Mathf.Ceil((2f * (w + h) + 1300f) / over) * over - 2f * (w + h)) * 0.25f;  // (round once: it ends as it begins)
                float t = 0f;
                for (int side = 0; side < 4; side++)
                {
                    V2 n = side == 0 ? new V2(0f, -1f) : side == 1 ? new V2(1f, 0f) : side == 2 ? new V2(0f, 1f) : new V2(-1f, 0f), along = new V2(-n.Y, n.X);
                    V2 from = side == 0 ? new V2(x0, y0) : side == 1 ? new V2(x1, y0) : side == 2 ? new V2(x1, y1) : new V2(x0, y1);
                    float len = side % 2 == 0 ? w : h;
                    int parts = Mathf.CeilToInt(len / ArPanel);
                    for (int i = 0; i < parts; i++)
                        Burning(a, from + along * (len * i / parts), from + along * (len * (i + 1) / parts), n, n, ref t, len / parts);
                    V2 c = from + along * len;
                    float at = Mathf.Atan2(n.Y, n.X);
                    for (int i = 0; i < DiscTurn; i++)
                        Burning(a, c, c, V2.FromAngle(at + MathX.Pi * 0.5f * i / DiscTurn), V2.FromAngle(at + MathX.Pi * 0.5f * (i + 1) / DiscTurn), ref t, turn / DiscTurn);
                }
            }

            static void Burning(ArenaApp a, V2 p, V2 q, V2 np, V2 nq, ref float t, float long_)
            {
                for (int k = 0; k < DiscRows; k++)
                {
                    float v0 = (float)k / DiscRows, v1 = (k + 1f) / DiscRows, o0 = DiscGap + v0 * DiscWide, o1 = DiscGap + v1 * DiscWide;
                    Vector3 A = Up3(p + np * o1, DiscZ), B = Up3(q + nq * o1, DiscZ), C = Up3(q + nq * o0, DiscZ), D = Up3(p + np * o0, DiscZ), mid = (A + B + C + D) * 0.25f;
                    var piece = new ArPiece { Mid = mid, R = Mathf.Max((A - mid).magnitude, (B - mid).magnitude) };
                    piece.Quads.Add(Light(a, "disc", A, B, C, D, t, t + long_, 1f - v1, 1f - v0, DiscLit, 0f, 0f, DiscBig * 0.5f, DiscRun));
                    a.arOutside.Add(piece);
                }
                t += long_;
            }

            public override void Crate(Prop p, out string top, out string side, out float h)
            {
                bool heavy = p.Kind == PropKind.HeavyCrate;
                top = heavy ? "heavytop" : BlockTops[(p.Seed & 0xffff) % BlockTops.Length];
                side = heavy ? "heavyside" : BlockSides[(p.Seed >> 4 & 0xffff) % BlockSides.Length];
                h = 34f;
            }
        }
    }
}
