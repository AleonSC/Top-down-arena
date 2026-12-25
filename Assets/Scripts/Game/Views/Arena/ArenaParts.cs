using System.Collections.Generic;
using UnityEngine;

namespace Arena
{
    /// What the built arena looks share (ArenaKit.cs has the theme itself): a picture hung on a wall, half columns, a column on a corner,
    /// mouldings that stand off it and are mitred at its corners, lamps' joints and brackets, a wall top's slabs and edge, ironwork along the rim, spires, room for something round near
    /// the middle of the floor, and where the crates stand in groups.
    public partial class ArenaApp
    {
        abstract partial class ArTheme
        {
            protected static readonly Vector3 Sky = new Vector3(0f, 0f, 1f);

            /// Where the floor plan keeps its crates: a box round each group of three or more, `pad` out from their middles.
            protected static List<PvRect> Bays(ArenaApp a, float pad)
            {
                var found = new List<PvRect>();
                var left = new List<V2>();
                foreach (var c in a.game.ActiveLayout?.Crates ?? new LayoutCrate[0])
                    left.Add(c.Pos);
                while (left.Count > 0)
                {
                    var group = new List<V2> { left[left.Count - 1] };
                    left.RemoveAt(left.Count - 1);
                    for (int i = 0; i < group.Count; i++)
                        for (int k = left.Count - 1; k >= 0; k--)
                            if ((left[k] - group[i]).Length < 90f)
                            {
                                group.Add(left[k]);
                                left.RemoveAt(k);
                            }
                    if (group.Count < 3)
                        continue;
                    var b = new PvRect { X0 = float.MaxValue, Y0 = float.MaxValue, X1 = float.MinValue, Y1 = float.MinValue };
                    foreach (var c in group)
                        b = new PvRect { X0 = Mathf.Min(b.X0, c.X - pad), Y0 = Mathf.Min(b.Y0, c.Y - pad), X1 = Mathf.Max(b.X1, c.X + pad), Y1 = Mathf.Max(b.Y1, c.Y + pad) };
                    found.Add(b);
                }
                return found;
            }

            /// Lit by itself: its colour is `c`, whatever the light.
            protected static ArQuad SelfLit(ArQuad q, Color c)
            {
                q.Out = Vector3.zero;
                q.La = q.Lb = q.Lc = q.Ld = new Color(c.r * q.Own.r, c.g * q.Own.g, c.b * q.Own.b, c.a);
                return q;
            }

            // --- On a wall --------------------------------------------------------------------------------------------------------------------

            /// A picture `w` wide and z0..z1 high round `mid` on the wall, `off` it: what of it lies in s0..s1. `flip`: turned left to right; `back`: its top
            /// that much nearer the wall.
            protected static ArQuad Hung(ArenaApp a, string pic, ArRun r, float mid, float w, float z0, float z1, float off, float s0, float s1, bool flip = false, float back = 0f)
            {
                float a0 = Mathf.Max(s0, mid - w * 0.5f), a1 = Mathf.Min(s1, mid + w * 0.5f), u0 = (a0 - mid) / w + 0.5f, u1 = (a1 - mid) / w + 0.5f;
                return a.ArOf(pic, r.At(a0, z0, off), r.At(a1, z0, off), r.At(a1, z1, off - back), r.At(a0, z1, off - back), new Vector3(r.Out.X, r.Out.Y, 0f), Color.white, flip ? 1f - u0 : u0, 0f, flip ? 1f - u1 : u1, 1f);
            }

            /// Do two panels meet at `s`?
            protected static bool Joint(ArRun r, float s) => s > 6f && s < r.Len - 6f && Mathf.Abs(Mathf.Repeat(s - r.First + ArHalf, ArPanel) - ArHalf) < 0.5f;

            /// Half of a half column over a joint, on its `way` side; the panel beyond the joint has the other half, so neither is drawn over. `shade`: how much
            /// lighter and darker its two sides are than its picture; `past`: how far it goes past the joint, but for `clear` at its foot and its head (the wall beside
            /// it is further back, and drawn over it).
            protected static void Column(ArenaApp a, ArPiece p, ArRun r, string pic, float s, float way, float half, float low, float high, float shade = 0.1f, float past = 0f, float clear = 0f)
            {
                float own = way < 0f ? 1f + shade : 1f - shade, end = s + way * half;
                Vector3 m0 = r.At(s, low, 4f), m1 = r.At(s, high, 4f), e0 = r.At(end, low, 0.8f), e1 = r.At(end, high, 0.8f), face = new Vector3(r.Out.X, r.Out.Y, 0f);
                var c = new Color(own, own, own, 1f);
                var q = way < 0f ? a.ArOf(pic, e0, m0, m1, e1, face, c, 0f, 0f, 0.5f, 1f) : a.ArOf(pic, m0, e0, e1, m1, face, c, 0.5f, 0f, 1f, 1f);
                q.Side = true;
                if (way > 0f && q.V0 >= 0f)  // (a cut-out throws its own shape: ArShade)
                    ArBeside(p, r, end - 1f, 6f, low, high);
                p.Quads.Add(q);
                if (past <= 0f)
                    return;
                float s0 = way < 0f ? s : s - past, u = 0.5f * past / half, u0 = way < 0f ? 0.5f : 0.5f - u, v = clear / (high - low);
                q = a.ArOf(pic, r.At(s0, low + clear, 4f), r.At(s0 + past, low + clear, 4f), r.At(s0 + past, high - clear, 4f), r.At(s0, high - clear, 4f), face, c, u0, v, u0 + u, 1f - v);
                q.Side = q.Bare = true;
                p.Quads.Add(q);
            }

            /// Does a run end on an outer corner (end: where along it, `into` it which way)?
            protected static bool Corner(ArenaApp a, ArRun r, float end, float into)
            {
                Vector3 past = r.At(end - into * 3f, 0f, 3f), under = r.At(end - into * 3f, 0f, -3f);
                return !a.ArInWall(past.x, past.y) && !a.ArInWall(under.x, under.y);
            }

            /// This face's side of a column on an outer corner, its middle `at` in from both walls, `half` wide each way, its own corners cut by `cut`: half the
            /// corner it shares, its front, and back to the wall. `shade`: how unlike the three are lit.
            protected static void CornerPost(ArenaApp a, ArPiece p, ArRun r, string pic, float end, float into, float at, float half, float cut, float shade = 1f)
            {
                float o = half - at;  // (how far it stands out)
                for (int i = 0; i < 3; i++)
                {
                    float s0 = i == 0 ? 0f : i == 1 ? cut - o : 2f * at + o - cut, d0 = i == 0 ? 0f : o, s1 = i == 0 ? cut - o : i == 1 ? 2f * at + o - cut : 2f * at + 2f * o - cut, d1 = i == 2 ? 0f : o;
                    float own = 1f + shade * (i == 0 ? -0.1f : i == 1 ? 0.08f : -0.28f);
                    if (into < 0f) { (s0, s1) = (s1, s0); (d0, d1) = (d1, d0); }
                    float u0 = (s0 + o) / (2f * half), u1 = (s1 + o) / (2f * half);
                    if (into < 0f) { u0 = 1f - u0; u1 = 1f - u1; }
                    s0 = end + into * s0; s1 = end + into * s1;
                    for (int j = 0; j < 3; j++)
                    {
                        float z0 = j * 24f, z1 = z0 + 24f;
                        var q = a.ArOf(pic, r.At(s0, z0, d0), r.At(s1, z0, d1), r.At(s1, z1, d1), r.At(s0, z1, d0), new Vector3(r.Out.X, r.Out.Y, 0f), new Color(own, own, own, 1f), u0, z0 / PvWallH, u1, z1 / PvWallH);
                        q.Side = q.Bare = true;  // (its sides would throw shadows on each other)
                        p.Quads.Add(q);
                    }
                }
            }

            /// How a moulding ends at the start and the end of a run, for the stretch s0..s1: 1 it goes round an outer corner, -1 into an inner one, 0 the wall goes on.
            protected static void Turns(ArenaApp a, ArRun r, float s0, float s1, out float e0, out float e1)
            {
                e0 = s0 < 0.5f ? Turn(a, r, true) : 0f;
                e1 = s1 > r.Len - 0.5f ? Turn(a, r, false) : 0f;
            }

            static float Turn(ArenaApp a, ArRun r, bool start)
            {
                float s = start ? -3f : r.Len + 3f;
                Vector3 past = r.At(s, 0f, 3f), under = r.At(s, 0f, -3f);
                return a.ArInWall(past.x, past.y) ? -1f : a.ArInWall(under.x, under.y) ? 0f : 1f;
            }

            /// A moulding along s0..s1, from `d0` off the wall at z0 to `d1` off it at z1: v0..v1 of its picture. Its ends turn by e0 and e1 (Turns); where the
            /// wall goes on it reaches `lap` over the next length of it.
            protected static void Mould(ArenaApp a, ArPiece p, ArRun r, string pic, float s0, float s1, float e0, float e1, float d0, float z0, float d1, float z1, float v0, float v1, float lap = 0f)
            {
                float u = ArPart(s0 - r.First, s1 - s0, ArPanel, out float u1);
                s0 -= e0 == 0f ? lap : 0f;
                s1 += e1 == 0f ? lap : 0f;
                p.Quads.Add(a.ArOf(pic, r.At(s0 - e0 * d0, z0, d0), r.At(s1 + e1 * d0, z0, d0), r.At(s1 + e1 * d1, z1, d1), r.At(s0 - e0 * d1, z1, d1), new Vector3(r.Out.X, r.Out.Y, 0f), Color.white, u, v0, u1, v1));
            }

            /// The joints a lamp hangs on: one about every `every` along a run, none on one shorter than `least`.
            protected static IEnumerable<float> LampJoints(ArRun r, float every, float least)
            {
                if (r.Len < least)
                    yield break;
                int n = Mathf.Max(1, Mathf.RoundToInt(r.Len / every));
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

            /// How far past a top edge's end it reaches, `o` out from the wall.
            static float Mitre(float end, float o) => o > 0f || end > 0f ? end * o : 0f;

            /// The cornice from above, from `outer` over the wall's face (at `low`) to `inner` in from its edge: v0..v1 of its picture; `lap`: how far each
            /// length of it reaches over the next. `blunt`: it doesn't go round the wall's outer corners, but stops at them.
            protected static void Cope(ArenaApp a, ArPiece top, string pic, bool alongX, float line, float from, float to, float way, float outer, float low, float inner, float v0, float v1, float lap = 0f, bool blunt = false)
            {
                float e0 = Ends(a, alongX, line, way, from - 2f), e1 = Ends(a, alongX, line, way, to + 2f);
                if (blunt) { e0 = Mathf.Min(0f, e0); e1 = Mathf.Min(0f, e1); }
                float u = ArPart(from - (alongX ? ArLatX : ArLatY), to - from, ArPanel, out float u1);
                from -= e0 == 0f ? lap : 0f;
                to += e1 == 0f ? lap : 0f;
                bool turned = alongX == way < 0f, corner = e0 < 0f || e1 < 0f;  // turned: left to right as you look at it from outside
                for (int i = 0; i < (corner ? 2 : 1); i++)  // (into an inner corner: mitred as far as the wall's face, then straight; CopeCorners fills the corner)
                {
                    float o0 = i == 0 ? outer : 0f, o1 = corner && i == 0 ? 0f : -inner, k0 = (outer - o0) / (outer + inner), k1 = (outer - o1) / (outer + inner);
                    float z0 = Mathf.Lerp(low, PvWallH + 0.3f, k0), z1 = Mathf.Lerp(low, PvWallH + 0.3f, k1), p0 = Mathf.Lerp(v0, v1, k0), p1 = Mathf.Lerp(v0, v1, k1);
                    Vector3 a0 = Along(alongX, line + o0 * way, from - Mitre(e0, o0), z0), a1 = Along(alongX, line + o0 * way, to + Mitre(e1, o0), z0);
                    Vector3 b0 = Along(alongX, line + o1 * way, from - Mitre(e0, o1), z1), b1 = Along(alongX, line + o1 * way, to + Mitre(e1, o1), z1);
                    top.Quads.Add(turned ? a.ArOf(pic, a1, a0, b0, b1, Sky, Color.white, u, p0, u1, p1) : a.ArOf(pic, a0, a1, b1, b0, Sky, Color.white, u, p0, u1, p1));
                }
            }

            /// The cornice's own corners, where two walls meet round one: a plain bit of its picture.
            protected static void CopeCorners(ArenaApp a, ArPiece top, string pic, float x0, float y0, float x1, float y1, float inner, float v0, float v1)
            {
                for (int i = 0; i < 4; i++)
                {
                    float sx = i % 2 == 0 ? -1f : 1f, sy = i < 2 ? -1f : 1f, cx = sx < 0f ? x0 : x1, cy = sy < 0f ? y0 : y1;
                    if (a.ArInWall(cx + sx * 2f, cy + sy * 2f) || !a.ArInWall(cx + sx * 2f, cy - sy * 2f) || !a.ArInWall(cx - sx * 2f, cy + sy * 2f))
                        continue;
                    float ax = Mathf.Min(cx, cx - sx * inner), ay = Mathf.Min(cy, cy - sy * inner), z = PvWallH + 0.3f;
                    top.Quads.Add(a.ArOf(pic, new Vector3(ax, ay + inner, z), new Vector3(ax + inner, ay + inner, z), new Vector3(ax + inner, ay, z), new Vector3(ax, ay, z), Sky, Color.white, 0.1f, v0, 0.16f, v1));
                }
            }

            /// Slabs of half a panel a side over a top, tinted `own`, in place of what ArTopTile laid; one across a wall's whole thickness.
            protected static void Slabbed(ArenaApp a, ArPiece top, string[] slabs, Color own, float x0, float y0, float x1, float y1, bool alongX, bool thin)
            {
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
                        const float z = PvWallH;
                        top.Quads.Insert(n++, a.ArOf(ArOneOf(slabs, x, y, 11), new Vector3(x, ny, z), new Vector3(nx, ny, z), new Vector3(nx, y, z), new Vector3(x, y, z), Sky, own, u, 1f - v1, u1, 1f - v));
                        x = nx;
                    }
                    y = ny;
                }
            }

            /// Is there no floor on one side of a wall whose top's middle is mx, my?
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

            /// Four sides leaning in from `r0` at z0 to `r1` at z1, a picture on each (or none: plain).
            protected static void Spire(ArenaApp a, ArPiece top, Vector3 c, float r0, float z0, float r1, float z1, Color own, string pic = null)
            {
                for (int i = 0; i < 4; i++)
                {
                    float ox = i == 0 ? 0f : i == 1 ? 1f : i == 2 ? 0f : -1f, oy = i == 0 ? 1f : i == 1 ? 0f : i == 2 ? -1f : 0f;  // (south, east, north, west)
                    float tx = oy, ty = -ox;  // (left to right as you look at it)
                    top.Quads.Add(a.ArOf(pic, new Vector3(c.x + (ox - tx) * r0, c.y + (oy - ty) * r0, z0), new Vector3(c.x + (ox + tx) * r0, c.y + (oy + ty) * r0, z0),
                        new Vector3(c.x + (ox + tx) * r1, c.y + (oy + ty) * r1, z1), new Vector3(c.x + (ox - tx) * r1, c.y + (oy - ty) * r1, z1), new Vector3(ox, oy, 0f), own));
                }
            }

            // --- The floor --------------------------------------------------------------------------------------------------------------------

            /// The place nearest the middle with bare floor `r` round it; false: none near enough.
            protected bool Hub(ArenaApp a, float r, out float bx, out float by)
            {
                const float Far = 320f;
                float best = Far;
                bx = by = 0f;
                for (int j = -8; j <= 8; j++)
                    for (int i = -8; i <= 8; i++)
                    {
                        float x = Middle.X + i * ArHalf, y = Middle.Y + j * ArHalf, far = Mathf.Sqrt(i * i + j * j) * ArHalf;
                        if (far < best && Clear(a, x, y, r)) { best = far; bx = x; by = y; }
                    }
                return best < Far;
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

            /// A picture `r` round x, y, in squares about half a panel a side: the lamps' light falls off across it.
            protected static ArPiece Round(ArenaApp a, string pic, float x, float y, float r, Color own)
            {
                var p = new ArPiece { Mid = new Vector3(x, y, 0f), R = r * 1.42f };
                int n = Mathf.Max(1, Mathf.RoundToInt(r * 2f / ArHalf));
                float side = r * 2f / n;
                for (int j = 0; j < n; j++)
                    for (int i = 0; i < n; i++)
                    {
                        float x0 = x - r + i * side, y0 = y - r + j * side;
                        p.Quads.Add(a.ArOf(pic, new Vector3(x0, y0 + side, 0f), new Vector3(x0 + side, y0 + side, 0f), new Vector3(x0 + side, y0, 0f), new Vector3(x0, y0, 0f), Sky, own, i / (float)n, 1f - (j + 1f) / n, (i + 1f) / n, 1f - j / (float)n));
                    }
                return p;
            }
        }
    }
}
