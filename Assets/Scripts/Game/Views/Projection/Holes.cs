using System.Collections.Generic;
using UnityEngine;

namespace Arena
{
    /// Holes in the 3D view's floor: what's down in one is seen only through its opening, whichever way the camera looks. The camera is the
    /// middle of its own space, so the sides of an opening are planes through it (`PvHoleCell`), and every triangle on its way into the frame is
    /// cut along them here (PvVtx, ArPut), for the graphics card and without it alike:
    ///   Down   all of it is down there: a shaft's walls, its bottom, dust (`PvHoleBegin` .. `PvHoleEnd`)
    ///   Fall   something on its way in: whole over the floor, under it only through the opening (`PvFallBegin` .. `PvFallEnd`); a sculpted
    ///          figure is cut the same way by its own means (MsKept.Hole: MsCut, Figures.shader)
    ///   Off    something lying on the floor, left out over the openings near it: a shadow, a pool of light (`PvOffHoles` .. `PvHoleEnd`)
    public partial class ArenaApp
    {
        enum PvCut { None, Down, Fall, Off }

        /// One box of an opening: its four sides as planes through the camera, inside where all are over 0.
        struct PvHoleCell { public Vector3 N0, N1, N2, N3; }

        /// A corner being cut: its place in the camera's space, its colour, and where on the arena's sheet it is with the lamps' light on it (ArPut).
        struct PvHoleCorner { public Vector3 P; public Color C; public Vector4 Art; }

        PvCut pvCut;
        float pvFloorZ;       // how high what's drawn on "the floor" is (under 0: down a hole)
        PitGroup pvFallIn;    // the hole what's drawn now is falling into
        readonly List<PvHoleCell> pvHoleCells = new List<PvHoleCell>(16);
        bool pvCutArt;        // the corners being cut have a picture on them
        const int PvCutCorners = 12;  // (a triangle cut by five planes has eight at most)
        readonly PvHoleCorner[] pvCutTri = new PvHoleCorner[3];
        readonly PvHoleCorner[][] pvCutTo = { new PvHoleCorner[PvCutCorners], new PvHoleCorner[PvCutCorners], new PvHoleCorner[PvCutCorners] };
        readonly List<PvHoleCorner[]> pvOffFree = new List<PvHoleCorner[]>();
        readonly List<KeyValuePair<PvHoleCorner[], int>> pvOffNow = new List<KeyValuePair<PvHoleCorner[], int>>(), pvOffNext = new List<KeyValuePair<PvHoleCorner[], int>>();

        /// From here to PvHoleEnd what's drawn is down in the hole `g`, "the floor" `z` high (under 0).
        void PvHoleBegin(PitGroup g, float z = 0f)
        {
            pvHoleCells.Clear();
            PvHoleAdd(g);
            pvCut = PvCut.Down;
            pvFloorZ = z;
        }

        /// From here to PvFallEnd what's drawn is a body falling into the hole `g`.
        void PvFallBegin(PitGroup g)
        {
            pvHoleCells.Clear();
            PvHoleAdd(g);
            pvCut = PvCut.Fall;
            pvFallIn = g;
        }

        void PvFallEnd()
        {
            pvFallIn = null;
            PvHoleEnd();
        }

        void PvHoleEnd()
        {
            pvCut = PvCut.None;
            pvFloorZ = 0f;
        }

        /// From here to PvHoleEnd what's drawn lies on the floor of the box x0..x1, y0..y1, and none of it over a pit (a moving floor there or not) or an open trapdoor.
        /// False: there's no hole in it, nothing to end.
        bool PvOffHoles(float x0, float y0, float x1, float y1)
        {
            if (!Pv3D || pvCut != PvCut.None)
                return false;
            var pits = game.ActivePits;
            bool any = false;
            foreach (var s in pits)
                if (s.Pos.X - s.HW < x1 && s.Pos.X + s.HW > x0 && s.Pos.Y - s.HH < y1 && s.Pos.Y + s.HH > y0)
                {
                    if (!any)
                        pvHoleCells.Clear();
                    any = true;
                    PvHoleAdd(s.Pos.X - s.HW, s.Pos.Y - s.HH, s.Pos.X + s.HW, s.Pos.Y + s.HH);
                }
            foreach (var s in trapdoorsOpen)
                if (s.Open > 0.3f && s.Pos.X - s.HX < x1 && s.Pos.X + s.HX > x0 && s.Pos.Y - s.HY < y1 && s.Pos.Y + s.HY > y0)
                {
                    if (!any)
                        pvHoleCells.Clear();
                    any = true;
                    PvHoleAdd(s.Pos.X - s.HX, s.Pos.Y - s.HY, s.Pos.X + s.HX, s.Pos.Y + s.HY);
                }
            if (any)
                pvCut = PvCut.Off;
            return any;
        }

        /// The same round a body r wide at `at`; one standing on a moving floor keeps all its shadow.
        bool PvOffHoles(V2 at, float r) => Pv3D && (game.ActivePits.Length > 0 || trapdoorsOpen.Count > 0) && !(game.PitAt(at) >= 0 && game.VoidAt(at) < 0) && PvOffHoles(at.X - r, at.Y - r, at.X + r, at.Y + r);

        void PvHoleAdd(PitGroup g)
        {
            foreach (var r in PitBoxes(g))
                PvHoleAdd(r.X0, r.Y0, r.X1, r.Y1);
        }

        void PvHoleAdd(float x0, float y0, float x1, float y1)
        {
            Vector3 a = PvToCam(x0, y0, 0f), b = PvToCam(x1, y0, 0f), c = PvToCam(x1, y1, 0f), d = PvToCam(x0, y1, 0f), mid = (a + c) * 0.5f;
            pvHoleCells.Add(new PvHoleCell { N0 = PvHoleSide(a, b, mid), N1 = PvHoleSide(b, c, mid), N2 = PvHoleSide(c, d, mid), N3 = PvHoleSide(d, a, mid) });
        }

        /// The plane through the camera and an opening's edge a..b, its middle on the side over 0.
        static Vector3 PvHoleSide(Vector3 a, Vector3 b, Vector3 mid)
        {
            Vector3 n = Vector3.Cross(a, b).normalized;
            return Vector3.Dot(n, mid) < 0f ? n * -1f : n;
        }

        /// A hole as few boxes as rows of its cells make, none over another.
        static PvRect[] PitBoxes(PitGroup g)
        {
            if (g.Boxes != null)
                return g.Boxes;
            if (g.Rect)
                return g.Boxes = new[] { new PvRect(g.Box.Pos.X - g.Box.HW, g.Box.Pos.Y - g.Box.HH, g.Box.Pos.X + g.Box.HW, g.Box.Pos.Y + g.Box.HH) };
            var list = new List<PvRect>();
            int nx = g.Xs.Length - 1, ny = g.Ys.Length - 1;
            for (int j = 0; j < ny; j++)
                for (int i = 0; i < nx; i++)
                {
                    if (!g.Cov[i, j])
                        continue;
                    int k = i;
                    while (k + 1 < nx && g.Cov[k + 1, j])
                        k++;
                    var r = new PvRect(g.Xs[i], g.Ys[j], g.Xs[k + 1], g.Ys[j + 1]);
                    int n = list.FindIndex(q => q.X0 == r.X0 && q.X1 == r.X1 && q.Y1 == r.Y0);  // (the same row's length right over it: one box)
                    if (n >= 0)
                        list[n] = new PvRect(r.X0, list[n].Y0, r.X1, r.Y1);
                    else
                        list.Add(r);
                    i = k;
                }
            return g.Boxes = list.ToArray();
        }

        // --- Cutting ------------------------------------------------------------------------------------------------------------------------

        /// Nothing to cut off this triangle: it goes in as it is, as most do.
        bool PvCutWhole(Vector3 a, Vector3 b, Vector3 c)
        {
            if (pvCut == PvCut.Off)
            {
                foreach (var h in pvHoleCells)
                    if (!(PvUnder(h.N0, a, b, c) || PvUnder(h.N1, a, b, c) || PvUnder(h.N2, a, b, c) || PvUnder(h.N3, a, b, c)))
                        return false;
                return true;
            }
            if (pvCut == PvCut.Fall)
            {
                float x = pvRight.z, y = pvUp.z, z = pvFwd.z, o = pvCam.z;
                if (a.x * x + a.y * y + a.z * z + o >= 0f && b.x * x + b.y * y + b.z * z + o >= 0f && c.x * x + c.y * y + c.z * z + o >= 0f)
                    return true;
            }
            foreach (var h in pvHoleCells)
                if (PvOver(h.N0, a, b, c) && PvOver(h.N1, a, b, c) && PvOver(h.N2, a, b, c) && PvOver(h.N3, a, b, c))
                    return true;
            return false;
        }
        static bool PvOver(in Vector3 n, in Vector3 a, in Vector3 b, in Vector3 c) => n.x * a.x + n.y * a.y + n.z * a.z >= 0f && n.x * b.x + n.y * b.y + n.z * b.z >= 0f && n.x * c.x + n.y * c.y + n.z * c.z >= 0f;
        static bool PvUnder(in Vector3 n, in Vector3 a, in Vector3 b, in Vector3 c) => n.x * a.x + n.y * a.y + n.z * a.z <= 0f && n.x * b.x + n.y * b.y + n.z * b.z <= 0f && n.x * c.x + n.y * c.y + n.z * c.z <= 0f;

        /// PvVtx: the triangle just finished, cut, and what's left of it into the frame instead.
        void PvCutLast()
        {
            int n = pvT.Count - 3;
            for (int i = 0; i < 3; i++)
                pvCutTri[i] = new PvHoleCorner { P = pvV[pvT[n + i]], C = pvC[pvT[n + i]] };
            PvDropLast();
            pvCutArt = false;
            PvCutTri();
        }

        /// The triangle in pvCutTri into the frame, as pvCut has it.
        void PvCutTri()
        {
            var how = pvCut;
            var keep = glCur;
            pvCut = PvCut.None;  // (what's left goes in as it is)
            if (how == PvCut.Off)
                PvCutOff();
            else
            {
                int n = 3;
                var from = pvCutTri;
                if (how == PvCut.Fall)
                {
                    var up = new Vector3(pvRight.z, pvUp.z, pvFwd.z);  // (the arena's height, in the camera's space)
                    PvCutPut(pvCutTo[2], PvCutSide(from, n, pvCutTo[2], up, pvCam.z, false));
                    n = PvCutSide(from, n, pvCutTo[2], up, pvCam.z, true);
                    from = pvCutTo[2];
                }
                if (n >= 3)
                    foreach (var h in pvHoleCells)
                    {
                        if (n == 3 && (PvUnder(h.N0, from[0].P, from[1].P, from[2].P) || PvUnder(h.N1, from[0].P, from[1].P, from[2].P) || PvUnder(h.N2, from[0].P, from[1].P, from[2].P) || PvUnder(h.N3, from[0].P, from[1].P, from[2].P)))
                            continue;  // (none of it in this one)
                        int m = PvCutSide(from, n, pvCutTo[0], h.N0, 0f, false);
                        if (m >= 3) m = PvCutSide(pvCutTo[0], m, pvCutTo[1], h.N1, 0f, false);
                        if (m >= 3) m = PvCutSide(pvCutTo[1], m, pvCutTo[0], h.N2, 0f, false);
                        if (m >= 3) m = PvCutSide(pvCutTo[0], m, pvCutTo[1], h.N3, 0f, false);
                        if (m >= 3) PvCutPut(pvCutTo[1], m);
                    }
            }
            pvCut = how;
            glCur = keep;
        }

        /// What of the triangle lies over no opening: each cuts what the last one left.
        void PvCutOff()
        {
            pvOffNow.Clear();
            var first = PvOffRoom();
            for (int i = 0; i < 3; i++)
                first[i] = pvCutTri[i];
            pvOffNow.Add(new KeyValuePair<PvHoleCorner[], int>(first, 3));
            foreach (var h in pvHoleCells)
            {
                pvOffNext.Clear();
                foreach (var q in pvOffNow)
                {
                    PvOffSide(q.Key, q.Value, h.N0, pvCutTo[0], out int m);
                    PvOffSide(pvCutTo[0], m, h.N1, pvCutTo[1], out m);
                    PvOffSide(pvCutTo[1], m, h.N2, pvCutTo[0], out m);
                    PvOffSide(pvCutTo[0], m, h.N3, pvCutTo[1], out m);
                    pvOffFree.Add(q.Key);
                }
                pvOffNow.Clear();
                pvOffNow.AddRange(pvOffNext);
            }
            foreach (var q in pvOffNow)
            {
                PvCutPut(q.Key, q.Value);
                pvOffFree.Add(q.Key);
            }
            pvOffNow.Clear();
        }

        /// Outside this side of the opening: kept for good. Inside it: on to the next side.
        void PvOffSide(PvHoleCorner[] from, int n, Vector3 side, PvHoleCorner[] inside, out int m)
        {
            m = 0;
            if (n < 3)
                return;
            var room = PvOffRoom();
            int k = PvCutSide(from, n, room, side, 0f, true);
            if (k >= 3)
                pvOffNext.Add(new KeyValuePair<PvHoleCorner[], int>(room, k));
            else
                pvOffFree.Add(room);
            m = PvCutSide(from, n, inside, side, 0f, false);
        }

        PvHoleCorner[] PvOffRoom()
        {
            int n = pvOffFree.Count;
            if (n == 0)
                return new PvHoleCorner[PvCutCorners];
            var r = pvOffFree[n - 1];
            pvOffFree.RemoveAt(n - 1);
            return r;
        }

        /// The part of a shape (n corners) on the side of a plane where dot(plane, p) + off is over 0 (`under`: under it), into `to`: how many corners.
        int PvCutSide(PvHoleCorner[] from, int n, PvHoleCorner[] to, Vector3 plane, float off, bool under)
        {
            int m = 0;
            float s = under ? -1f : 1f;
            float dp = s * (Vector3.Dot(plane, from[n - 1].P) + off);
            for (int i = 0, was = n - 1; i < n; was = i++)
            {
                float d = s * (Vector3.Dot(plane, from[i].P) + off);
                if (dp > 0f != d > 0f && m < PvCutCorners)
                {
                    float f = dp / (dp - d);
                    var a = from[was]; var b = from[i];
                    var c = new PvHoleCorner { P = Vector3.Lerp(a.P, b.P, f), C = Color.Lerp(a.C, b.C, f) };
                    if (pvCutArt)
                    {
                        Vector2 lamps = ArBetween(new Vector2(a.Art.z, a.Art.w), new Vector2(b.Art.z, b.Art.w), f);
                        c.Art = new Vector4(a.Art.x + (b.Art.x - a.Art.x) * f, a.Art.y + (b.Art.y - a.Art.y) * f, lamps.x, lamps.y);
                    }
                    to[m++] = c;
                }
                if (d > 0f && m < PvCutCorners)
                    to[m++] = from[i];
                dp = d;
            }
            return m;
        }

        /// A shape's triangles into the frame.
        void PvCutPut(PvHoleCorner[] q, int n)
        {
            for (int i = 1; i + 1 < n; i++)
            {
                PvCutCorner(q[0]);
                PvCutCorner(q[i]);
                PvCutCorner(q[i + 1]);
            }
        }

        void PvCutCorner(in PvHoleCorner q)
        {
            if (pvCutKeep != null)
            {
                pvCutKeep.Add(q);
                return;
            }
            glCur = q.C;
            if (pvCutArt)
                pvWeld = pvV.Count;  // (a corner of its own: there is a place on the sheet to it too)
            PvVtx(q.P);
            if (!pvCutArt)
                return;
            arAt.Add(pvV.Count - 1);
            arUv.Add(q.Art);
        }

        List<PvHoleCorner> pvCutKeep;  // where what's left goes, if not into the frame
        readonly List<PvHoleCorner> pvCutKept = new List<PvHoleCorner>();

        /// A figure's triangles (no graphics card to pose it: MsEnd), it falling into the hole of PvFallBegin: cut as Figures.shader does.
        void PvCutKept(MsKept k)
        {
            Vector3 feet = PvToCam(mO.X, mO.Y, 0f), at = new Vector3(pvCam.x - mO.X, pvCam.y - mO.Y, pvCam.z);
            pvCutKept.Clear();
            pvCutKeep = pvCutKept;
            pvCutArt = false;
            for (int i = 0; i + 2 < k.N; i += 3)
            {
                for (int j = 0; j < 3; j++)
                {
                    Vector3 p = k.P[i + j];
                    pvCutTri[j] = new PvHoleCorner { P = feet + new Vector3(Vector3.Dot(p, pvRight), Vector3.Dot(p, pvUp), Vector3.Dot(p, pvFwd)), C = k.C[i + j] };
                }
                PvCutTri();
            }
            pvCutKeep = null;
            k.N = 0;
            k.Room(pvCutKept.Count);
            foreach (var q in pvCutKept)
            {
                k.P[k.N] = at + pvRight * q.P.x + pvUp * q.P.y + pvFwd * q.P.z;
                k.C[k.N++] = q.C;
            }
        }

        /// ArPut's quad, its corners lit and with a picture on them, cut.
        void PvCutPicture(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color ca, Color cb, Color cc, Color cd, Vector4 ua, Vector4 ub, Vector4 uc, Vector4 ud)
        {
            PvHoleCorner p = new PvHoleCorner { P = a, C = ca, Art = ua }, q = new PvHoleCorner { P = b, C = cb, Art = ub }, r = new PvHoleCorner { P = c, C = cc, Art = uc }, s = new PvHoleCorner { P = d, C = cd, Art = ud };
            pvCutArt = true;
            pvCutTri[0] = p; pvCutTri[1] = q; pvCutTri[2] = r;
            PvCutTri();
            pvCutTri[0] = p; pvCutTri[1] = r; pvCutTri[2] = s;
            PvCutTri();
            pvCutArt = false;
        }
    }
}
