using System.Collections.Generic;
using UnityEngine;

namespace Arena
{
    /// Pits that touch drawn as one hole (owner, Dec 5: "one big continuous pit"): a long pit cut at the cell lines, a seam's bridge
    /// over the gutter (`CellLayouts.AddBridges`), boxes meeting in an L. A group (`PitGroup`) is the boxes sharing an edge or
    /// overlapping; it gets one bottom with one parallax (`PitBottom` of its bounding box, so the bottoms line up), shaft walls and the
    /// ledge only round its outside edge. A hole that isn't a plain box (an L, a T) clips its bottom and walls to itself, and leaves
    /// out the walls facing away from the eye. A lone pit draws as before (PitLook.cs). Preview `PITCELL=2 EXPANDMAP=0 GRIDCORE=1
    /// NOOFFER=1 shot.sh x hud 1 0 1`.
    public partial class ArenaApp
    {
        sealed class PitGroup
        {
            public int[] Pits;      // indexes in ActivePits (none: a trapdoor's, Views/Models/TrapModels.cs)
            public Solid[] In;      // its boxes, one a pit
            public float[] Xs, Ys;  // the lines of its boxes' edges, in order
            public bool[,] Cov;     // which grid cells between them are hole
            public Solid Box;       // the bounding box (a lone pit's own box)
            public bool Rect;       // the hole is its whole bounding box
            public PitEdge[] Edges; // its outside edge, in runs
            public PvRect[] Boxes;  // the hole as few boxes, none over another (PitBoxes, Views/Projection/Holes.cs)
            public PitShaft Shaft;  // its walls as laid for the 3D view (Views/ThreeD/ThreeDPits.cs)
        }

        /// A run of a hole's outside edge, A to B (clockwise), `Face` into the hole; whether each end turns a convex corner.
        struct PitEdge
        {
            public V2 A, B, Face;
            public bool ConvexA, ConvexB;
        }

        Solid[] pitGroupsFor;
        readonly List<PitGroup> pitGroups = new List<PitGroup>();
        int[] pitGroupOf = new int[0];

        /// The pits in groups, worked out again when the pits in play change.
        void SyncPitGroups(Solid[] pits)
        {
            if (ReferenceEquals(pits, pitGroupsFor))
                return;
            pitGroupsFor = pits;
            pitGroups.Clear();
            int n = pits.Length;
            var root = new int[n];
            for (int i = 0; i < n; i++)
                root[i] = i;
            for (int i = 0; i < n; i++)
                for (int j = i + 1; j < n; j++)
                    if (PitsTouch(pits[i], pits[j]))
                        root[PitRoot(root, i)] = PitRoot(root, j);
            pitGroupOf = new int[n];
            var byRoot = new Dictionary<int, List<int>>();
            for (int i = 0; i < n; i++)
            {
                int r = PitRoot(root, i);
                if (!byRoot.TryGetValue(r, out var list))
                    byRoot[r] = list = new List<int>();
                list.Add(i);
            }
            for (int i = 0; i < n; i++)
            {
                if (PitRoot(root, i) != i)
                    continue;
                var g = MakePitGroup(pits, byRoot[i].ToArray());
                foreach (int m in g.Pits)
                    pitGroupOf[m] = pitGroups.Count;
                pitGroups.Add(g);
            }
        }

        static int PitRoot(int[] root, int i)
        {
            while (root[i] != i)
                i = root[i] = root[root[i]];
            return i;
        }

        /// Do two pits make one hole: sharing a stretch of edge, or overlapping? (Corners only touching: two holes.)
        static bool PitsTouch(Solid a, Solid b)
        {
            if (a.Round || b.Round)
                return false;
            float ox = Mathf.Min(a.Pos.X + a.HW, b.Pos.X + b.HW) - Mathf.Max(a.Pos.X - a.HW, b.Pos.X - b.HW);
            float oy = Mathf.Min(a.Pos.Y + a.HH, b.Pos.Y + b.HH) - Mathf.Max(a.Pos.Y - a.HH, b.Pos.Y - b.HH);
            return (ox > 1f && oy > -0.5f) || (oy > 1f && ox > -0.5f);
        }

        static PitGroup MakePitGroup(Solid[] pits, int[] members)
        {
            var g = new PitGroup { Pits = members, In = System.Array.ConvertAll(members, m => pits[m]) };
            if (members.Length == 1)
            {
                g.Box = pits[members[0]];
                g.Rect = true;
                return g;
            }
            var xs = new List<float>();
            var ys = new List<float>();
            foreach (int m in members)
            {
                var s = pits[m];
                xs.Add(s.Pos.X - s.HW); xs.Add(s.Pos.X + s.HW);
                ys.Add(s.Pos.Y - s.HH); ys.Add(s.Pos.Y + s.HH);
            }
            g.Xs = PitLines(xs);
            g.Ys = PitLines(ys);
            int nx = g.Xs.Length - 1, ny = g.Ys.Length - 1;
            g.Cov = new bool[nx, ny];
            g.Rect = true;
            for (int i = 0; i < nx; i++)
                for (int j = 0; j < ny; j++)
                {
                    var c = new V2((g.Xs[i] + g.Xs[i + 1]) * 0.5f, (g.Ys[j] + g.Ys[j + 1]) * 0.5f);
                    foreach (int m in members)
                        g.Cov[i, j] |= Layouts.Inside(pits[m], c, 0f);
                    g.Rect &= g.Cov[i, j];
                }
            g.Box = World.Box(g.Xs[0], g.Ys[0], g.Xs[nx], g.Ys[ny]);
            g.Edges = PitEdges(g);
            return g;
        }

        /// Sorted, with lines closer than half a pixel made one.
        static float[] PitLines(List<float> v)
        {
            v.Sort();
            var r = new List<float>();
            foreach (float x in v)
                if (r.Count == 0 || x - r[r.Count - 1] > 0.5f)
                    r.Add(x);
            return r.ToArray();
        }

        static bool CovAt(PitGroup g, int i, int j) => i >= 0 && j >= 0 && i < g.Xs.Length - 1 && j < g.Ys.Length - 1 && g.Cov[i, j];

        /// Is p in the hole (grown by pad)?
        static bool InHole(PitGroup g, V2 p, float pad)
        {
            if (g.Rect)
                return Layouts.Inside(g.Box, p, pad);
            for (int i = 0; i + 1 < g.Xs.Length; i++)
                for (int j = 0; j + 1 < g.Ys.Length; j++)
                    if (g.Cov[i, j] && p.X > g.Xs[i] - pad && p.X < g.Xs[i + 1] + pad && p.Y > g.Ys[j] - pad && p.Y < g.Ys[j + 1] + pad)
                        return true;
            return false;
        }

        /// The hole's outside edge in runs (cell sides with no hole across them, joined along each line).
        static PitEdge[] PitEdges(PitGroup g)
        {
            var list = new List<PitEdge>();
            int nx = g.Xs.Length - 1, ny = g.Ys.Length - 1;
            for (int j = 0; j <= ny; j++)  // (along each row line: north sides face down, south sides face up)
                for (int side = 0; side < 2; side++)
                {
                    int run = -1;
                    for (int i = 0; i <= nx; i++)
                    {
                        bool on = i < nx && (side == 0 ? CovAt(g, i, j) && !CovAt(g, i, j - 1) : CovAt(g, i, j - 1) && !CovAt(g, i, j));
                        if (on && run < 0)
                            run = i;
                        if (!on && run >= 0)
                        {
                            float y = g.Ys[j], x0 = g.Xs[run], x1 = g.Xs[i];
                            list.Add(side == 0 ? new PitEdge { A = new V2(x0, y), B = new V2(x1, y), Face = new V2(0f, 1f) }
                                               : new PitEdge { A = new V2(x1, y), B = new V2(x0, y), Face = new V2(0f, -1f) });
                            run = -1;
                        }
                    }
                }
            for (int i = 0; i <= nx; i++)  // (along each column line: west sides face right, east sides face left)
                for (int side = 0; side < 2; side++)
                {
                    int run = -1;
                    for (int j = 0; j <= ny; j++)
                    {
                        bool on = j < ny && (side == 0 ? CovAt(g, i, j) && !CovAt(g, i - 1, j) : CovAt(g, i - 1, j) && !CovAt(g, i, j));
                        if (on && run < 0)
                            run = j;
                        if (!on && run >= 0)
                        {
                            float x = g.Xs[i], y0 = g.Ys[run], y1 = g.Ys[j];
                            list.Add(side == 0 ? new PitEdge { A = new V2(x, y1), B = new V2(x, y0), Face = new V2(1f, 0f) }
                                               : new PitEdge { A = new V2(x, y0), B = new V2(x, y1), Face = new V2(-1f, 0f) });
                            run = -1;
                        }
                    }
                }
            for (int k = 0; k < list.Count; k++)  // (a corner turning back into the hole is concave: no hole past it on the outside)
            {
                var e = list[k];
                V2 u = (e.B - e.A).Normalized();
                e.ConvexA = !InHole(g, e.A - u * 1f - e.Face * 1f, 0f);
                e.ConvexB = !InHole(g, e.B + u * 1f - e.Face * 1f, 0f);
                list[k] = e;
            }
            return list.ToArray();
        }

        /// The bottom a pit shows: its whole hole's (pits that touch share one).
        PitDepth PitBottomAt(int pit)
        {
            var pits = game.ActivePits;
            SyncPitGroups(pits);
            return pit >= 0 && pit < pitGroupOf.Length ? PitBottom(pitGroups[pitGroupOf[pit]].Box) : PitBottom(pits[pit]);
        }

        /// A hole of several boxes: the bottom, the walls round its outside and the floor's lines down them (as `DrawBoxPit`).
        void DrawGroupPit(PitGroup g, PitDepth pd)
        {
            var b = g.Box;
            float x0 = b.Pos.X - b.HW, y0 = b.Pos.Y - b.HH, x1 = b.Pos.X + b.HW, y1 = b.Pos.Y + b.HH;
            int nx = g.Xs.Length - 1, ny = g.Ys.Length - 1;
            if (g.Rect)
            {
                V2 b0 = pd.Of(new V2(x0, y0)), b1 = pd.Of(new V2(x1, y1));
                Quad(b0, new V2(b1.X, b0.Y), b1, new V2(b0.X, b1.Y), PitFloor);
            }
            else
                for (int i = 0; i < nx; i++)
                    for (int j = 0; j < ny; j++)
                        if (g.Cov[i, j])
                        {
                            V2 a0 = new V2(g.Xs[i], g.Ys[j]), a1 = new V2(g.Xs[i + 1], g.Ys[j + 1]);
                            Quad(a0, new V2(a1.X, a0.Y), a1, new V2(a0.X, a1.Y), PitVoid);  // (all of it dark first: what the walls and bottom leave)
                            V2 i0 = pd.Of(a0), i1 = pd.Of(a1);
                            for (int p = 0; p < nx; p++)
                                for (int q = 0; q < ny; q++)
                                    if (g.Cov[p, q])
                                    {
                                        float cx0 = Mathf.Max(i0.X, g.Xs[p]), cy0 = Mathf.Max(i0.Y, g.Ys[q]), cx1 = Mathf.Min(i1.X, g.Xs[p + 1]), cy1 = Mathf.Min(i1.Y, g.Ys[q + 1]);
                                        if (cx1 > cx0 && cy1 > cy0)
                                            Quad(new V2(cx0, cy0), new V2(cx1, cy0), new V2(cx1, cy1), new V2(cx0, cy1), PitFloor);
                                    }
                        }
            // the floor's grid on the bottom
            float sq = game.FloorGridAt(b.Pos, out V2 go);
            var ink = PitGridInk.WithAlpha(0.09f);
            for (float x = go.X + Mathf.Ceil((x0 - go.X) / sq - 0.001f) * sq; x <= x1 + 0.5f; x += sq)
                for (int j = 0; j < ny; j++)
                    if (InHole(g, new V2(x, (g.Ys[j] + g.Ys[j + 1]) * 0.5f), 0.5f))
                        PitClipLine(g, pd.Of(new V2(x, g.Ys[j])), pd.Of(new V2(x, g.Ys[j + 1])), 1f, ink);
            for (float y = go.Y + Mathf.Ceil((y0 - go.Y) / sq - 0.001f) * sq; y <= y1 + 0.5f; y += sq)
                for (int i = 0; i < nx; i++)
                    if (InHole(g, new V2((g.Xs[i] + g.Xs[i + 1]) * 0.5f, y), 0.5f))
                        PitClipLine(g, pd.Of(new V2(g.Xs[i], y)), pd.Of(new V2(g.Xs[i + 1], y)), 1f, ink);
            // the walls round its outside, cut along the lip so they bend with the floor, shaded band by band
            foreach (var e in g.Edges)
            {
                V2 a = e.A, c = e.B;
                if (e.Face.Dot(pd.Of((a + c) * 0.5f) - (a + c) * 0.5f) <= 0f)
                    continue;  // (facing away from the eye: the floor hides it)
                int n = Mathf.Max(1, Mathf.CeilToInt((c - a).Length / 25f));
                for (int k = 0; k < PitBands; k++)
                {
                    float d0 = (float)k / PitBands, d1 = (float)(k + 1) / PitBands;
                    var col = PitWallShade(e.Face, k);
                    for (int i = 0; i < n; i++)
                    {
                        V2 p = a + (c - a) * ((float)i / n), q = a + (c - a) * ((float)(i + 1) / n);
                        PitClipQuad(g, PitDown(pd, p, d0), PitDown(pd, q, d0), PitDown(pd, q, d1), PitDown(pd, p, d1), col);
                    }
                }
                // the floor's lines carry on down the wall
                bool alongX = Mathf.Abs(e.Face.Y) > 0.5f;
                float from = alongX ? Mathf.Min(a.X, c.X) : Mathf.Min(a.Y, c.Y), to = alongX ? Mathf.Max(a.X, c.X) : Mathf.Max(a.Y, c.Y);
                float o = alongX ? go.X : go.Y;
                for (float u = o + Mathf.Ceil((from - o) / sq - 0.001f) * sq; u <= to + 0.5f; u += sq)
                {
                    V2 lip = alongX ? new V2(u, a.Y) : new V2(a.X, u);
                    PitClipLine(g, TW(lip), pd.Of(lip), 1f, PitGridInk.WithAlpha(0.1f));
                }
            }
        }

        /// The ledge round a hole of several boxes: only its outside edge, corners closed (as `DrawBoxLip`).
        void DrawGroupLip(PitGroup g)
        {
            foreach (var e in g.Edges)
                PitEdgeLine(e, 2f, 2f, 4f, PitStone);
            foreach (var e in g.Edges)
                PitEdgeLine(e, 4.5f, 4.5f, 1f, new Rgba(0f, 0f, 0f, 0.45f));  // (the ledge's shadow on the wall)
            foreach (var e in g.Edges)
            {
                if (e.Face.Y < -0.5f)
                    PitEdgeLine(e, 4.5f, 4f, 1.2f, PitStoneHi.WithAlpha(0.8f));  // (the lit inner edge, far side)
                else if (e.Face.X < -0.5f)
                    PitEdgeLine(e, 4.5f, 4f, 1f, PitStoneHi.WithAlpha(0.45f));
            }
            foreach (var e in g.Edges)
                PitEdgeLine(e, 0.5f, 0.5f, 1f, PitGold.WithAlpha(0.45f));  // (the gold line, on the edge)
        }

        /// A line `inset` in from an edge run, its ends `along` in at a convex corner and out at a concave one (so the corners meet).
        void PitEdgeLine(PitEdge e, float inset, float along, float w, Rgba col)
        {
            V2 u = (e.B - e.A).Normalized();
            V2 a = e.A + e.Face * inset + u * (e.ConvexA ? along : -along);
            V2 b = e.B + e.Face * inset - u * (e.ConvexB ? along : -along);
            WLine(a, b, w, col, false);
        }

        /// A line drawn only where it is over the hole (a plain box's: the whole line).
        void PitClipLine(PitGroup g, V2 a, V2 b, float w, Rgba col)
        {
            if (g.Rect)
            {
                Line(a, b, w, col);
                return;
            }
            for (int i = 0; i + 1 < g.Xs.Length; i++)
                for (int j = 0; j + 1 < g.Ys.Length; j++)
                    if (g.Cov[i, j] && ClipSeg(a, b, g.Xs[i], g.Ys[j], g.Xs[i + 1], g.Ys[j + 1], out V2 p, out V2 q))
                        Line(p, q, w, col);
        }

        /// A segment's piece inside a box (Liang-Barsky), or false.
        static bool ClipSeg(V2 a, V2 b, float x0, float y0, float x1, float y1, out V2 p, out V2 q)
        {
            float t0 = 0f, t1 = 1f, dx = b.X - a.X, dy = b.Y - a.Y;
            p = q = a;
            if (!ClipT(-dx, a.X - x0, ref t0, ref t1) || !ClipT(dx, x1 - a.X, ref t0, ref t1)
                || !ClipT(-dy, a.Y - y0, ref t0, ref t1) || !ClipT(dy, y1 - a.Y, ref t0, ref t1) || t1 - t0 < 1e-4f)
                return false;
            p = new V2(a.X + dx * t0, a.Y + dy * t0);
            q = new V2(a.X + dx * t1, a.Y + dy * t1);
            return true;
        }

        static bool ClipT(float p, float q, ref float t0, ref float t1)
        {
            if (Mathf.Abs(p) < 1e-6f)
                return q >= 0f;
            float r = q / p;
            if (p < 0f)
            {
                if (r > t1) return false;
                if (r > t0) t0 = r;
            }
            else
            {
                if (r < t0) return false;
                if (r < t1) t1 = r;
            }
            return true;
        }

        readonly List<V2> pitClipA = new List<V2>(12), pitClipB = new List<V2>(12);

        /// A quad drawn only where it is over the hole (a plain box's: the whole quad), each covered cell's piece filled.
        void PitClipQuad(PitGroup g, V2 a, V2 b, V2 c, V2 d, Rgba col)
        {
            if (g.Rect)
            {
                Quad(a, b, c, d, col);
                return;
            }
            for (int i = 0; i + 1 < g.Xs.Length; i++)
                for (int j = 0; j + 1 < g.Ys.Length; j++)
                {
                    if (!g.Cov[i, j])
                        continue;
                    pitClipA.Clear();
                    pitClipA.Add(a); pitClipA.Add(b); pitClipA.Add(c); pitClipA.Add(d);
                    float cx0 = g.Xs[i], cy0 = g.Ys[j], cx1 = g.Xs[i + 1], cy1 = g.Ys[j + 1];
                    ClipPoly(pitClipA, pitClipB, 0, cx0, 1f);
                    ClipPoly(pitClipB, pitClipA, 0, cx1, -1f);
                    ClipPoly(pitClipA, pitClipB, 1, cy0, 1f);
                    ClipPoly(pitClipB, pitClipA, 1, cy1, -1f);
                    if (pitClipA.Count >= 3)
                        ConvexFill(pitClipA.ToArray(), col);
                }
        }

        /// One Sutherland-Hodgman step: keep the side of the line (axis 0: x = at, 1: y = at) where sign * (v - at) >= 0.
        static void ClipPoly(List<V2> from, List<V2> to, int axis, float at, float sign)
        {
            to.Clear();
            for (int k = 0; k < from.Count; k++)
            {
                V2 p = from[k], q = from[(k + 1) % from.Count];
                float dp = sign * ((axis == 0 ? p.X : p.Y) - at), dq = sign * ((axis == 0 ? q.X : q.Y) - at);
                if (dp >= 0f)
                    to.Add(p);
                if ((dp >= 0f) != (dq >= 0f))
                    to.Add(p + (q - p) * (dp / (dp - dq)));
            }
        }
    }
}
