using System.Collections.Generic;
using UnityEngine;

namespace Arena
{
    /// What the built arena looks share (ArenaKit.cs has the theme itself): a picture hung on a wall, half columns, mouldings that stand off it and are
    /// mitred at its corners, a wall top's slabs and edge, spires, and room for something round near the middle of the floor. Cathedral, Opera
    /// stage, Sun and moon temple and Basalt deep use it.
    public partial class ArenaApp
    {
        abstract partial class ArTheme
        {
            protected static readonly Vector3 Sky = new Vector3(0f, 0f, 1f);

            /// Lit by itself: its colour is `c`, whatever the light.
            protected static ArQuad SelfLit(ArQuad q, Color c)
            {
                q.Out = Vector3.zero;
                q.La = q.Lb = q.Lc = q.Ld = c;
                return q;
            }

            // --- On a wall --------------------------------------------------------------------------------------------------------------------

            /// A picture `w` wide and z0..z1 high round `mid` on the wall, `off` it: what of it lies in s0..s1. `flip`: turned left to right.
            protected static ArQuad Hung(ArenaApp a, string pic, ArRun r, float mid, float w, float z0, float z1, float off, float s0, float s1, bool flip = false)
            {
                float a0 = Mathf.Max(s0, mid - w * 0.5f), a1 = Mathf.Min(s1, mid + w * 0.5f), u0 = (a0 - mid) / w + 0.5f, u1 = (a1 - mid) / w + 0.5f;
                return a.ArOf(pic, r.At(a0, z0, off), r.At(a1, z0, off), r.At(a1, z1, off), r.At(a0, z1, off), new Vector3(r.Out.X, r.Out.Y, 0f), Color.white, flip ? 1f - u0 : u0, 0f, flip ? 1f - u1 : u1, 1f);
            }

            /// Do two panels meet at `s`?
            protected static bool Joint(ArRun r, float s) => s > 6f && s < r.Len - 6f && Mathf.Abs(Mathf.Repeat(s - r.First + ArHalf, ArPanel) - ArHalf) < 0.5f;

            /// Half of a half column over a joint, on its `way` side; the panel beyond the joint has the other half, so neither is drawn over.
            protected static void Column(ArenaApp a, ArPiece p, ArRun r, string pic, float s, float way, float half, float low, float high)
            {
                float own = way < 0f ? 1.1f : 0.9f, end = s + way * half;
                Vector3 m0 = r.At(s, low, 4f), m1 = r.At(s, high, 4f), e0 = r.At(end, low, 0.8f), e1 = r.At(end, high, 0.8f), face = new Vector3(r.Out.X, r.Out.Y, 0f);
                var c = new Color(own, own, own, 1f);
                var q = way < 0f ? a.ArOf(pic, e0, m0, m1, e1, face, c, 0f, 0f, 0.5f, 1f) : a.ArOf(pic, m0, e0, e1, m1, face, c, 0.5f, 0f, 1f, 1f);
                q.Side = true;
                p.Quads.Add(q);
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

            /// A moulding along s0..s1, from `d0` off the wall at z0 to `d1` off it at z1: v0..v1 of its picture. Its ends turn by e0 and e1 (Turns).
            protected static void Mould(ArenaApp a, ArPiece p, ArRun r, string pic, float s0, float s1, float e0, float e1, float d0, float z0, float d1, float z1, float v0, float v1)
            {
                float u = ArPart(s0 - r.First, s1 - s0, ArPanel, out float u1);
                p.Quads.Add(a.ArOf(pic, r.At(s0 - e0 * d0, z0, d0), r.At(s1 + e1 * d0, z0, d0), r.At(s1 + e1 * d1, z1, d1), r.At(s0 - e0 * d1, z1, d1), new Vector3(r.Out.X, r.Out.Y, 0f), Color.white, u, v0, u1, v1));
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

            /// The cornice from above, from `outer` over the wall's face (at `low`) to `inner` in from its edge: v0..v1 of its picture.
            protected static void Cope(ArenaApp a, ArPiece top, string pic, bool alongX, float line, float from, float to, float way, float outer, float low, float inner, float v0, float v1)
            {
                float e0 = Ends(a, alongX, line, way, from - 2f), e1 = Ends(a, alongX, line, way, to + 2f);
                float u = ArPart(from - (alongX ? ArLatX : ArLatY), to - from, ArPanel, out float u1);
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
