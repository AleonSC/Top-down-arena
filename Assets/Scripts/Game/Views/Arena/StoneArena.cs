using System.Collections.Generic;
using UnityEngine;

namespace Arena
{
    /// What the arenas built of stone share (CathedralArena.cs, GraveyardArena.cs): a moulding at a wall's foot and another along its top, standing
    /// out from the face and mitred round its corners, what hangs flat on a wall, what stands turned to the camera, the open place in the middle.
    public partial class ArenaApp
    {
        abstract class StoneTheme : ArTheme
        {
            /// The foot: how far out it stands at the floor and at its top, and how high it is. The cornice: how far out, its face from Low to High; the
            /// cornice's pictures run from CorniceZ, CorniceTall high. The cope, the cornice from above: from its edge to CopeIn into the wall's top, CopeV of
            /// its picture; CopeLap: how far each length of it reaches over the next.
            protected float FootOut = 2.6f, FootIn = 0.4f, FootHigh = 8.4f, LedgeOut = 3.2f, LedgeLow = 62.6f, LedgeHigh = 70.4f, CorniceZ = 59f, CorniceTall = 13f, CopeIn = 4.6f, CopeV = 0.94f, CopeLap;
            protected string[] Feet = { "foot" }, Cornices = { "cornice" }, Copes = { "cope" };  // (one picked for each panel's length)
            protected const float LampEvery = 216f, LampRun = 100f, RimRun = 108f;
            protected static readonly Vector3 Sky = new Vector3(0f, 0f, 1f);

            // --- Along a wall -----------------------------------------------------------------------------------------------------------------

            /// Where the panel begins that s0 lies on.
            protected static float PanelAt(ArRun r, float s0) => Mathf.Floor((s0 - r.First) / ArPanel + 0.01f) * ArPanel + r.First;

            /// Is s a joint between two panels (not a run's end)?
            protected static bool Joint(ArRun r, float s) => s > 6f && s < r.Len - 6f && Mathf.Abs(Mathf.Repeat(s - r.First + ArHalf, ArPanel) - ArHalf) < 0.5f;

            /// How a moulding ends at a run's end: 1 it goes round an outer corner, -1 into an inner one, 0 the wall goes on.
            static float Turn(ArenaApp a, ArRun r, bool start)
            {
                float s = start ? -3f : r.Len + 3f;
                Vector3 past = r.At(s, 0f, 3f), under = r.At(s, 0f, -3f);
                return a.ArInWall(past.x, past.y) ? -1f : a.ArInWall(under.x, under.y) ? 0f : 1f;
            }

            /// The foot and the cornice on a panel's half, s0..s1, standing out from it.
            protected void Mouldings(ArenaApp a, ArPiece p, ArRun r, float s0, float s1)
            {
                var face = new Vector3(r.Out.X, r.Out.Y, 0f);
                var at = r.At(PanelAt(r, s0), 0f);
                float e0 = s0 < 0.5f ? Turn(a, r, true) : 0f, e1 = s1 > r.Len - 0.5f ? Turn(a, r, false) : 0f, u = ArPart(s0 - r.First, s1 - s0, ArPanel, out float u1);
                p.Quads.Add(a.ArOf(ArOneOf(Feet, at.x, at.y, 31), r.At(s0 - e0 * FootOut, 0f, FootOut), r.At(s1 + e1 * FootOut, 0f, FootOut), r.At(s1 + e1 * FootIn, FootHigh, FootIn), r.At(s0 - e0 * FootIn, FootHigh, FootIn), face, Color.white, u, 0f, u1, 1f));
                p.Quads.Add(a.ArOf(ArOneOf(Cornices, at.x, at.y, 32), r.At(s0 - e0 * LedgeOut, LedgeLow, LedgeOut), r.At(s1 + e1 * LedgeOut, LedgeLow, LedgeOut), r.At(s1 + e1 * LedgeOut, LedgeHigh, LedgeOut), r.At(s0 - e0 * LedgeOut, LedgeHigh, LedgeOut),
                    face, Color.white, u, (LedgeLow - CorniceZ) / CorniceTall, u1, (LedgeHigh - CorniceZ) / CorniceTall));
            }

            /// The joints a lamp hangs on: about every LampEvery along a run, none on a short one.
            protected static IEnumerable<float> LampJoints(ArRun r)
            {
                if (r.Len < LampRun)
                    yield break;
                int n = Mathf.Max(1, Mathf.RoundToInt(r.Len / LampEvery));
                for (int i = 0; i < n; i++)
                {
                    float s = r.First + Mathf.Round(((i + 0.5f) * r.Len / n - r.First) / ArPanel) * ArPanel;
                    if (s >= 14f && s <= r.Len - 14f)
                        yield return s;
                }
            }

            /// A thin bar of a bracket, `half` thick each way round z: what's seen of it from above, its top and its front.
            protected static void Bar(ArPiece p, ArRun r, float s0, float s1, float d0, float d1, float z, float half, Color c)
            {
                float lo = z - half, hi = z + half;
                p.Quads.Add(new ArQuad { A = r.At(s0, hi, d1), B = r.At(s1, hi, d1), C = r.At(s1, hi, d0), D = r.At(s0, hi, d0), Out = Sky, Own = c });
                p.Quads.Add(new ArQuad { A = r.At(s0, lo, d1), B = r.At(s1, lo, d1), C = r.At(s1, hi, d1), D = r.At(s0, hi, d1), Out = new Vector3(r.Out.X, r.Out.Y, 0f), Own = c });
            }

            /// Lit by itself.
            protected static ArQuad Lit(ArQuad q, Color c)
            {
                q.Out = Vector3.zero;
                q.La = q.Lb = q.Lc = q.Ld = c;
                return q;
            }

            /// A picture `w` wide and z0..z1 high round `mid` on the wall, `off` it (its top `back` nearer the wall): what of it lies in s0..s1.
            protected static ArQuad Hung(ArenaApp a, string pic, ArRun r, float mid, float w, float z0, float z1, float off, float s0, float s1, float back = 0f)
            {
                float a0 = Mathf.Max(s0, mid - w * 0.5f), a1 = Mathf.Min(s1, mid + w * 0.5f);
                return a.ArOf(pic, r.At(a0, z0, off), r.At(a1, z0, off), r.At(a1, z1, off - back), r.At(a0, z1, off - back), new Vector3(r.Out.X, r.Out.Y, 0f), Color.white, (a0 - mid) / w + 0.5f, 0f, (a1 - mid) / w + 0.5f, 1f);
            }

            /// A picture standing on `foot`, turned to the camera, `lit` as it is; without the graphics card a plain box in its place.
            protected static void Stand(ArenaApp a, ArPiece p, string pic, Vector3 foot, float half, float high, Color lit, Color plain)
            {
                if (a.pvGpu)
                    p.Wires = new[] { new ArWire { A = foot, B = foot + new Vector3(0f, 0f, high), Half = half, Pic = pic, Col = lit, U1 = 1f } };
                else
                    a.ArBoxQuads(p.Quads, foot.x - half * 0.4f, foot.y - half * 0.4f, foot.z, foot.x + half * 0.4f, foot.y + half * 0.4f, foot.z + high * 0.6f, plain);
            }

            // --- On top -----------------------------------------------------------------------------------------------------------------------

            /// `t` along the line y = `line` (alongX) or x = `line`.
            protected static Vector3 Along(bool alongX, float line, float t, float z) => alongX ? new Vector3(t, line, z) : new Vector3(line, t, z);

            /// How a top's edge ends, 2 past its end at `t`: 1 the wall ends there, -1 another stands out from it, 0 it goes on.
            static float Ends(ArenaApp a, bool alongX, float line, float way, float t)
            {
                Vector3 past = Along(alongX, line + 2f * way, t, 0f), under = Along(alongX, line - 2f * way, t, 0f);
                return a.ArInWall(past.x, past.y) ? -1f : a.ArInWall(under.x, under.y) ? 0f : 1f;
            }

            /// The cornice from above, its edge out over the wall's face.
            public override bool DressEdge(ArenaApp a, ArPiece top, bool alongX, float line, float from, float to, float way)
            {
                float e0 = Ends(a, alongX, line, way, from - 2f), e1 = Ends(a, alongX, line, way, to + 2f), i0 = Mathf.Max(0f, e0), i1 = Mathf.Max(0f, e1);
                float lat = alongX ? ArLatX : ArLatY, u = ArPart(from - lat, to - from, ArPanel, out float u1);
                string pic = ArOneOf(Copes, Mathf.Floor((from - lat) / ArPanel + 0.001f), line, 33);
                from -= e0 == 0f ? CopeLap : 0f;
                to += e1 == 0f ? CopeLap : 0f;
                Vector3 a0 = Along(alongX, line + LedgeOut * way, from - e0 * LedgeOut, LedgeHigh), a1 = Along(alongX, line + LedgeOut * way, to + e1 * LedgeOut, LedgeHigh);
                Vector3 b0 = Along(alongX, line - CopeIn * way, from + i0 * CopeIn, PvWallH + 0.3f), b1 = Along(alongX, line - CopeIn * way, to - i1 * CopeIn, PvWallH + 0.3f);
                bool turned = alongX == way < 0f;  // (left to right as you look at it from outside)
                top.Quads.Add(turned ? a.ArOf(pic, a1, a0, b0, b1, Sky, Color.white, u, 0f, u1, CopeV) : a.ArOf(pic, a0, a1, b1, b0, Sky, Color.white, u, 0f, u1, CopeV));
                return true;
            }

            /// The cornice's own corner on a top, where two walls meet.
            protected void CopeCorners(ArenaApp a, ArPiece top, float x0, float y0, float x1, float y1)
            {
                for (int i = 0; i < 4; i++)
                {
                    float sx = i % 2 == 0 ? -1f : 1f, sy = i < 2 ? -1f : 1f, cx = sx < 0f ? x0 : x1, cy = sy < 0f ? y0 : y1;
                    if (a.ArInWall(cx + sx * 2f, cy + sy * 2f) || !a.ArInWall(cx + sx * 2f, cy - sy * 2f) || !a.ArInWall(cx - sx * 2f, cy + sy * 2f))
                        continue;
                    float ax = Mathf.Min(cx, cx - sx * CopeIn), ay = Mathf.Min(cy, cy - sy * CopeIn), z = PvWallH + 0.3f;
                    top.Quads.Add(a.ArOf(Copes[0], new Vector3(ax, ay + CopeIn, z), new Vector3(ax + CopeIn, ay + CopeIn, z), new Vector3(ax + CopeIn, ay, z), new Vector3(ax, ay, z), Sky, Color.white, 0.1f, 0.45f, 0.16f, CopeV));
                }
            }

            /// Is there no floor on one side of a wall round mx, my?
            protected static bool Outer(ArenaApp a, float mx, float my, bool alongX)
            {
                const float off = 44f;
                return alongX ? !a.ArOnFloor(mx, my - off) || !a.ArOnFloor(mx, my + off) : !a.ArOnFloor(mx - off, my) || !a.ArOnFloor(mx + off, my);
            }

            /// Ironwork down the middle of an outer wall's top, seen from both sides: a picture `high`, beginning again every panel from `first`; its rail from
            /// above, `rail` up, for a wall that runs away from you.
            protected static void Fence(ArenaApp a, ArPiece top, string pic, float high, float rail, float half, Color c, float x0, float y0, float x1, float y1, bool alongX, float first)
            {
                float s0 = alongX ? x0 : y0, s1 = alongX ? x1 : y1, line = (alongX ? y0 + y1 : x0 + x1) * 0.5f;
                top.R += high + 7f;
                for (float s = s0; s < s1 - 0.05f;)
                {
                    float next = Mathf.Min(s1, (Mathf.Floor((s - first) / ArPanel + 0.001f) + 1f) * ArPanel + first), from = Mathf.Repeat((s - first) / ArPanel + 0.0005f, 1f), to = Mathf.Min(1f, from + (next - s) / ArPanel);
                    Vector3 l0 = Along(alongX, line, s, PvWallH), r0 = Along(alongX, line, next, PvWallH), l1 = Along(alongX, line, s, PvWallH + high), r1 = Along(alongX, line, next, PvWallH + high), way = alongX ? new Vector3(0f, 1f, 0f) : new Vector3(-1f, 0f, 0f);
                    top.Quads.Add(a.ArOf(pic, l0, r0, r1, l1, way, c, from, 0f, to, 1f));
                    top.Quads.Add(a.ArOf(pic, r0, l0, l1, r1, way * -1f, c, to, 0f, from, 1f));
                    s = next;
                }
                float hx = alongX ? (x1 - x0) * 0.5f : half, hy = alongX ? half : (y1 - y0) * 0.5f, mx = (x0 + x1) * 0.5f, my = (y0 + y1) * 0.5f, z = PvWallH + rail;
                top.Quads.Add(new ArQuad { A = new Vector3(mx - hx, my + hy, z), B = new Vector3(mx + hx, my + hy, z), C = new Vector3(mx + hx, my - hy, z), D = new Vector3(mx - hx, my - hy, z), Out = Sky, Own = c });
            }

            /// Does one of the posts `every` from `first` stand on this stretch of a wall's top, `room` off its ends? Where.
            protected static bool Post(float x0, float y0, float x1, float y1, bool alongX, float first, float every, float room, out Vector3 c)
            {
                float s0 = alongX ? x0 : y0, s1 = alongX ? x1 : y1, at = Mathf.Ceil((s0 - first) / every - 0.001f) * every + first;
                c = Along(alongX, (alongX ? y0 + y1 : x0 + x1) * 0.5f, at, 0f);
                return at >= s0 + room && at <= s1 - room;
            }

            /// Something round on the floor, r across to its edge, as near the middle as there's room for it: in squares, as the lamps' light falls off across it.
            protected void InMiddle(ArenaApp a, string pic, float r, Color c)
            {
                float bx = 0f, by = 0f, best = 320f;
                for (int j = -8; j <= 8; j++)
                    for (int i = -8; i <= 8; i++)
                    {
                        float x = Middle.X + i * ArHalf, y = Middle.Y + j * ArHalf, far = Mathf.Sqrt(i * i + j * j) * ArHalf;
                        if (far < best && Clear(a, x, y, r)) { best = far; bx = x; by = y; }
                    }
                if (best >= 320f)
                    return;
                var p = new ArPiece { Mid = new Vector3(bx, by, 0f), R = r * 1.42f };
                float w = r / 3f;
                for (int j = 0; j < 6; j++)
                    for (int i = 0; i < 6; i++)
                    {
                        float x = bx - r + i * w, y = by - r + j * w;
                        p.Quads.Add(a.ArOf(pic, new Vector3(x, y + w, 0f), new Vector3(x + w, y + w, 0f), new Vector3(x + w, y, 0f), new Vector3(x, y, 0f), Sky, c, i / 6f, 1f - (j + 1) / 6f, (i + 1) / 6f, 1f - j / 6f));
                    }
                a.arPaint.Add(p);
            }

            static bool Clear(ArenaApp a, float x, float y, float r)
            {
                for (int i = 0; i < 3; i++)
                {
                    float w = i == 0 ? r : i == 1 ? r * 0.71f : r * 0.4f, h = i == 0 ? r * 0.4f : i == 1 ? r * 0.71f : r;
                    if (!a.ArFree(x - w, y - h, x + w, y + h))
                        return false;
                }
                return true;
            }
        }
    }
}
