using System.Collections.Generic;
using UnityEngine;

namespace Arena
{
    /// Laying a themed arena (ArenaKit.cs): the map's wall boxes joined into one outline; along each straight run whole panels with what's
    /// left over at an end; tops from the boxes, floor slabs on the grid's own squares, and the theme's dressing. Laid again only when the
    /// walls or rooms change, and each piece lit (its lamps, the walls in their way) the first time it's seen. Drawn piece by piece, far to
    /// near with the bodies, like the plain walls (Projection.cs), and fading over the HUD and round you the same way.
    public partial class ArenaApp
    {
        const float ArPanel = 72f, ArHalf = 36f;  // a panel; it's drawn in halves, so each sorts well against the bodies near it
        const float ArThin = 40f;                 // a wall this thick at most is a wall, not a block

        /// A straight stretch of wall face: from P along Along (left to right as you look at it), facing Out.
        struct ArRun
        {
            public V2 P, Along, Out;
            public float Len, First;  // First: where the first whole panel starts
            public Vector3 At(float s, float z, float off = 0f) => new Vector3(P.X + Along.X * s + Out.X * off, P.Y + Along.Y * s + Out.Y * off, z);
        }

        /// A light. Out: the way the wall it hangs on faces (zero: it stands on top of the walls and shines over them). Light, Reach: its own (none: the
        /// theme's); Down: how much more of its own light falls on the floor.
        struct ArLamp
        {
            public Vector3 At; public V2 Out; public Color Light; public float Reach, Down;
            public long Key => ((long)Mathf.RoundToInt(At.x * 16f) << 32) ^ (uint)(Mathf.RoundToInt(At.y * 16f) * 4 + (Light.a <= 0f ? 0 : Light.r > Light.b ? 1 : 2));  // where it is and what kind of light
        }

        sealed class ArPiece
        {
            public Vector3 Mid;
            public float R, Near;    // its reach round Mid; how much nearer it sorts than it stands
            public V2 Out;           // a face's: not drawn from behind (zero: a top, or a solid whose own quads turn away)
            public V2 P, Q;          // a face's two ends
            public bool Top, Solid;  // Solid: each quad checked for its back
            public float X0, Y0, X1, Y1;   // a top's box
            public List<Vector4> Rims;     // a top's open edges, whatever the theme lays on them: the hologram's lines (ArenaGlitch.cs)
            public float Round;      // a pillar's top: its radius
            public readonly List<ArQuad> Quads = new List<ArQuad>(8);
            public bool Lit, Draft;  // Draft: not Lit, but fit to be drawn till it is (ArLitNow)
            public V2 SurfAt, SurfIn;  // the Storm Coast's: the sea breaks over this top here, that way (zero: it doesn't)
            public ArWire[] Wires;   // strips that turn to the camera
            public bool Glow;        // a lamp's halo round Mid
            public Color Halo;       // its own colour, and how far it goes (none: the theme's lamps')
            public float HaloR;
            public int Still, StillFrom, StillTo, StillSent, StillTris, StillWires, StillLight, StillEnd;  // on the card (ArenaStill.cs): its number (0: not yet), its corners (to Sent: with its light's), and its triangles: its quads, its strips and halo, the light on it
            public Vector3 StillLow, StillHigh;  // and the box round them in the arena
            public bool LitNow; public Color LightNow; public Vector4 LightAt;  // there: this frame's lights on it (PvWallLightOf, PvLidLightOf)
        }

        /// Along the wall, turned to the camera round its length; or standing (B right over A, or Stands: it leans), turned round its middle. Facing: lit there as what
        /// faces that way (zero: Col as it is).
        struct ArWire { public Vector3 A, B, Facing; public float Half; public string Pic; public Color Col; public float U0, U1; public bool Stands, Lit; public Color Bare; }  // (Bare: its colour before it was Lit)

        ArTheme arLaid;  // what's laid is this theme's
        readonly List<PvRect> arBoxes = new List<PvRect>();   // the walls and rooms it was laid for
        readonly List<PvRect> arFloors = new List<PvRect>();
        readonly List<PvRect> arFloorsNow = new List<PvRect>();
        readonly List<Solid> arRounds = new List<Solid>();
        bool arLaidGpu;
        readonly List<ArPiece> arPieces = new List<ArPiece>();     // walls, tops, lamps
        readonly List<ArPiece> arPaint = new List<ArPiece>();      // on the floor, over the slabs
        readonly List<ArPiece> arOutside = new List<ArPiece>();    // past the walls, under everything
        readonly List<ArLamp> arLamps = new List<ArLamp>();
        readonly Dictionary<long, ArPiece> arSlabs = new Dictionary<long, ArPiece>();
        readonly Dictionary<int, ArPiece> arCrates = new Dictionary<int, ArPiece>();
        SolidUnion arUnion;
        bool arFloorDone;  // this frame's slabs are down (DrawRoomsFloor lays every room's first, under the rooms' marks)

        // --- Laying -------------------------------------------------------------------------------------------------------------------------

        void ArLay()
        {
            PvGatherWalls();
            ArFloorsNow();
            ArSides();
            bool rounds = ArRoundsSame();  // (always asked: it takes the new pillars, and skipped when a wall changed too, all of it was laid twice)
            bool same = arLaid == arNow && arLaidGpu == pvGpu && ArSame(arBoxes, pvBoxes) && ArSame(arFloors, arFloorsNow) && rounds;
            if (same)
                return;
            if (arLaid != arNow)
            {
                arLit.Clear();
                arLitIn = null;
            }
            var middle = new V2((arFloorsNow[0].X0 + arFloorsNow[0].X1) * 0.5f, (arFloorsNow[0].Y0 + arFloorsNow[0].Y1) * 0.5f);
            float wide = (arFloorsNow[0].X1 - arFloorsNow[0].X0) * 0.5f;
            arLampsWere.Clear(); arLampsWere.AddRange(arLamps);
            ArKeepFrom(arLaid == arNow && arLaidGpu == pvGpu && !ArPlain && arNow.Middle.X == middle.X && arNow.Middle.Y == middle.Y && arNow.Wide == wide);  // (ArenaKeep.cs: what's not near a change stays)
            arNow.Middle = middle;
            arNow.Wide = wide;
            arLaid = arNow;
            arLaidGpu = pvGpu;
            arLays++;
            if (!arKeep)
                arLightLeft = int.MaxValue;  // (all of it is new: one long frame anyway)
            arBoxes.Clear(); arBoxes.AddRange(pvBoxes);
            arFloors.Clear(); arFloors.AddRange(arFloorsNow);
            arPieces.Clear(); arPaint.Clear(); arOutside.Clear(); arLamps.Clear(); arCrates.Clear();
            var solids = new List<Solid>(pvBoxes.Count);
            foreach (var r in pvBoxes)
                solids.Add(new Solid { Pos = new V2((r.X0 + r.X1) * 0.5f, (r.Y0 + r.Y1) * 0.5f), HW = (r.X1 - r.X0) * 0.5f, HH = (r.Y1 - r.Y0) * 0.5f });
            arUnion = SolidUnion.Build(solids);
            ArWallsBySquare();
            if (ArPlain)
            {
                ArLayPlain();  // (ArenaCrash.cs)
                ArKeepLight();
                return;
            }
            var g = arUnion.Edges;
            for (int i = 0; i < g.Length; i += 4)
                ArLayUnit(ArUnitKind.Run, g[i], g[i + 1], g[i + 2], g[i + 3]);
            var f = arUnion.Fills;
            for (int i = 0; i < f.Length; i += 4)
                ArLayUnit(ArUnitKind.Top, f[i], f[i + 1], f[i] + f[i + 2], f[i + 1] + f[i + 3]);
            foreach (var s in arRounds)
                ArLayUnit(ArUnitKind.Round, s.Pos.X, s.Pos.Y, s.R, 0f);
            arNow.DressFloor(this);
            ArStaleLight();
            ArKeepLight();
        }

        static bool ArSame(List<PvRect> a, List<PvRect> b)
        {
            if (a.Count != b.Count)
                return false;
            for (int i = 0; i < a.Count; i++)
                if (a[i].X0 != b[i].X0 || a[i].Y0 != b[i].Y0 || a[i].X1 != b[i].X1 || a[i].Y1 != b[i].Y1)
                    return false;
            return true;
        }

        bool ArRoundsSame()
        {
            int n = 0;
            bool same = true;
            var d = game.ActiveLayout;
            if (d != null)
                foreach (var s in d.Solids)
                    if (s.Round && !(s.Edge && game.Walled))
                    {
                        same &= n < arRounds.Count && arRounds[n].Pos.X == s.Pos.X && arRounds[n].Pos.Y == s.Pos.Y && arRounds[n].R == s.R;
                        n++;
                    }
            if (same && n == arRounds.Count)
                return true;
            arRounds.Clear();
            if (d != null)  // (none: a plan with pillars gave way to the open arena)
                foreach (var s in d.Solids)
                    if (s.Round && !(s.Edge && game.Walled))
                        arRounds.Add(s);
            return false;
        }

        /// Where there's floor: the rooms, a boss's arena, or the plain one.
        void ArFloorsNow()
        {
            arFloorsNow.Clear();
            if (game.RoomsOn)
                foreach (var a in game.CurrentWorld.Areas)
                    arFloorsNow.Add(new PvRect(a.Min.X, a.Min.Y, a.Max.X, a.Max.Y));
            else
            {
                V2 lo = game.BossArenaOn ? game.ArenaMin : V2.Zero, hi = game.BossArenaOn ? game.ArenaMax : new V2(AW, AH);
                arFloorsNow.Add(new PvRect(lo.X, lo.Y, hi.X, hi.Y));
            }
        }

        bool ArOnFloor(float x, float y)
        {
            foreach (var r in arFloors)
                if (x >= r.X0 && x <= r.X1 && y >= r.Y0 && y <= r.Y1)
                    return true;
            return false;
        }

        readonly Dictionary<long, List<PvRect>> arWallsNear = new Dictionary<long, List<PvRect>>();  // the union's boxes by square, ArLampCell wide

        void ArWallsBySquare()
        {
            arWallsNear.Clear();
            var f = arUnion.Fills;
            for (int i = 0; i < f.Length; i += 4)
            {
                var r = new PvRect(f[i], f[i + 1], f[i] + f[i + 2], f[i + 1] + f[i + 3]);
                for (float y = Mathf.Floor(r.Y0 / ArLampCell) * ArLampCell; y <= r.Y1; y += ArLampCell)
                    for (float x = Mathf.Floor(r.X0 / ArLampCell) * ArLampCell; x <= r.X1; x += ArLampCell)
                    {
                        long cell = ArCell(x + 1f, y + 1f);
                        if (!arWallsNear.TryGetValue(cell, out var near))
                            arWallsNear[cell] = near = new List<PvRect>();
                        near.Add(r);
                    }
            }
        }

        bool ArInWall(float x, float y)
        {
            if (arUnion != null && arWallsNear.TryGetValue(ArCell(x, y), out var near))
                foreach (var r in near)
                    if (x > r.X0 && x < r.X1 && y > r.Y0 && y < r.Y1)
                        return true;
            return false;
        }

        /// Bare floor all over a box: no wall or pit in it, no room's edge.
        bool ArFree(float x0, float y0, float x1, float y1)
        {
            foreach (var r in arBoxes)
                if (r.X0 < x1 && r.X1 > x0 && r.Y0 < y1 && r.Y1 > y0)
                    return false;
            foreach (var s in arRounds)
                if (s.Pos.X - s.R < x1 && s.Pos.X + s.R > x0 && s.Pos.Y - s.R < y1 && s.Pos.Y + s.R > y0)
                    return false;
            var pits = game.ActivePits;
            if (pits != null)
                foreach (var s in pits)
                    if (s.Pos.X - s.HW < x1 && s.Pos.X + s.HW > x0 && s.Pos.Y - s.HH < y1 && s.Pos.Y + s.HH > y0)
                        return false;
            return ArOnFloor(x0, y0) && ArOnFloor(x1, y0) && ArOnFloor(x1, y1) && ArOnFloor(x0, y1) && ArOnFloor((x0 + x1) * 0.5f, (y0 + y1) * 0.5f);
        }

        /// A steady 0..1 for a place, the same for everyone and every frame.
        static float ArDice(float x, float y, int k)
        {
            uint h = unchecked((uint)(Mathf.RoundToInt(x) * 73856093 ^ Mathf.RoundToInt(y) * 19349663 ^ k * 83492791));
            h ^= h >> 13;
            h = unchecked(h * 1274126177u);
            return ((h ^ h >> 16) & 0xffff) / 65536f;
        }

        static string ArOneOf(string[] of, float x, float y, int k) => of[Mathf.Min(of.Length - 1, (int)(ArDice(x, y, k) * of.Length))];

        void ArLayRun(V2 a, V2 b)
        {
            float len = (b - a).Length;
            if (len < 1f)
                return;
            V2 t = (b - a) / len, n = t.Orthogonal();
            V2 m = (a + b) * 0.5f + t * Mathf.Min(1.3f, len * 0.2f);  // (off the middle: two boxes may meet right there, and a point on their seam is in neither)
            if (ArInWall(m.X + n.X * 2f, m.Y + n.Y * 2f))
                n = -n;
            var along = new V2(n.Y, -n.X);  // (left to right as you look at it)
            var run = new ArRun { P = along.X * t.X + along.Y * t.Y > 0f ? a : b, Along = along, Out = n, Len = len };
            int whole = (int)((len + 0.1f) / ArPanel);
            float rest = len - whole * ArPanel, at = 0f;
            bool lump = rest >= 30f;  // (what's left over: one narrow panel, or a sliver at both ends)
            if (rest > 0.5f)
            {
                at = run.First = lump ? rest : rest * 0.5f;
                ArLayPanel(run, 0f, at, false);
            }
            for (int i = 0; i < whole; i++, at += ArPanel)
                ArLayPanel(run, at, ArPanel, true);
            if (rest > 0.5f && !lump)
                ArLayPanel(run, at, rest * 0.5f, false);
            arNow.DressRun(this, run);
        }

        /// A panel `w` wide from `s` along a run, in halves; darker in a corner where another wall stands out from this one.
        void ArLayPanel(ArRun r, float s, float w, bool whole)
        {
            string pic = arNow.Panel(r, s, w, whole);
            float skip = arNow.Joined && s < 0.5f ? ArPanel - w : 0f;
            for (float u = 0f; u < w - 0.5f; u += ArHalf)
            {
                float u1 = Mathf.Min(w, u + ArHalf);
                if (w - u1 < 2f)
                    u1 = w;
                Vector3 p = r.At(s + u, 0f), q = r.At(s + u1, 0f), face = new Vector3(r.Out.X, r.Out.Y, 0f);
                var piece = new ArPiece { Mid = (p + q) * 0.5f + new Vector3(0f, 0f, ArPanel * 0.5f), R = 42f, Out = r.Out, P = new V2(p.x, p.y), Q = new V2(q.x, q.y) };
                for (int k = 0; k < 3; k++)  // (three high: a lamp's light has somewhere to fall off)
                {
                    float z0 = k == 0 ? 0f : k == 1 ? 30f : 54f, z1 = k == 0 ? 30f : k == 1 ? 54f : arNow.FaceHigh;
                    piece.Quads.Add(ArOf(pic, r.At(s + u, z0), r.At(s + u1, z0), r.At(s + u1, z1), r.At(s + u, z1), face, Color.white, (skip + u) / ArPanel, z0 / PvWallH, (skip + u1) / ArPanel, z1 / PvWallH));
                }
                ArShade(piece, r, s + u, s + u1);
                arPieces.Add(piece);
                u = u1 - ArHalf;
            }
        }

        /// A box's top: a wall's in one line of tiles, a block's in squares, its open edges worn pale.
        void ArLayTop(float x0, float y0, float x1, float y1)
        {
            float w = x1 - x0, h = y1 - y0;
            arNow.LidBox = new PvRect { X0 = x0, Y0 = y0, X1 = x1, Y1 = y1 };
            bool alongX = w >= h, thin = Mathf.Min(w, h) <= ArThin;
            float step = thin ? ArHalf : ArPanel;
            for (float y = y0; y < y1 - 0.5f;)
            {
                float ny = thin && alongX ? y1 : ArNext(y, y1, step);
                for (float x = x0; x < x1 - 0.5f;)
                {
                    float nx = thin && !alongX ? x1 : ArNext(x, x1, step);
                    ArTopTile(x, y, nx, ny, alongX, thin, thin ? Mathf.Max(w, h) : 0f);
                    x = nx;
                }
                y = ny;
            }
        }

        const float ArLatX = -118f, ArLatY = -18f;  // the walls' lattice (GridRooms.cs, CellLayouts.cs: 36 px): tiles lie on it, whatever the box

        /// The next line of the lattice after v (or the end, when that's nearer or leaves a sliver).
        static float ArNext(float v, float end, float step)
        {
            float n = Mathf.Floor((v - ArLatX) / step + 1.02f) * step + ArLatX;
            return n > end - 4f ? end : n;
        }

        void ArTopTile(float x0, float y0, float x1, float y1, bool alongX, bool thin, float length)
        {
            float mx = (x0 + x1) * 0.5f, my = (y0 + y1) * 0.5f, z = PvWallH;
            float cx = Mathf.Floor((mx - ArLatX) / ArPanel), cy = Mathf.Floor((my - ArLatY) / ArPanel);
            float u0 = Mathf.Clamp01((x0 - ArLatX) / ArPanel - cx), u1 = Mathf.Clamp01((x1 - ArLatX) / ArPanel - cx), v0 = Mathf.Clamp01((y0 - ArLatY) / ArPanel - cy), v1 = Mathf.Clamp01((y1 - ArLatY) / ArPanel - cy);
            if (thin && alongX) { float t = (y1 - y0) / ArPanel * 0.5f; v0 = 0.5f - t; v1 = 0.5f + t; }   // (a wall: the middle of the tile, no joint down its length)
            if (thin && !alongX) { float t = (x1 - x0) / ArPanel * 0.5f; u0 = 0.5f - t; u1 = 0.5f + t; }
            var up = new Vector3(0f, 0f, 1f);
            var p = new ArPiece { Mid = new Vector3(mx, my, z), R = new V2(x1 - x0, y1 - y0).Length * 0.5f + (thin ? 14f : 0f), Top = true, X0 = x0, Y0 = y0, X1 = x1, Y1 = y1 };
            if (arNow.Crust != null)
            {
                u0 = ArPart(x0 - ArLatX, x1 - x0, ArPanel * arNow.CrustOver, out u1);
                v0 = ArPart(y0 - ArLatY, y1 - y0, ArPanel * arNow.CrustOver, out v1);
            }
            p.Quads.Add(ArOf(arNow.Crust ?? arNow.TopAt(mx, my, cx, cy), new Vector3(x0, y1, z), new Vector3(x1, y1, z), new Vector3(x1, y0, z), new Vector3(x0, y0, z), up, Color.white, u0, 1f - v1, u1, 1f - v0));
            const float E = 2.2f;
            PvOpen(true, y0, x0, x1, -1f); foreach (var iv in pvOpen) if (ArRim(p, iv.x, y0, iv.y, y0 + E) && !arNow.DressEdge(this, p, true, y0, iv.x, iv.y, -1f)) ArEdge(p, iv.x, y0, iv.y, y0 + E, 0.7f);
            PvOpen(true, y1, x0, x1, 1f); foreach (var iv in pvOpen) if (ArRim(p, iv.x, y1 - E, iv.y, y1) && !arNow.DressEdge(this, p, true, y1, iv.x, iv.y, 1f)) ArEdge(p, iv.x, y1 - E, iv.y, y1, 1f);
            PvOpen(false, x0, y0, y1, -1f); foreach (var iv in pvOpen) if (ArRim(p, x0, iv.x, x0 + E, iv.y) && !arNow.DressEdge(this, p, false, x0, iv.x, iv.y, -1f)) ArEdge(p, x0, iv.x, x0 + E, iv.y, 0.9f);
            PvOpen(false, x1, y0, y1, 1f); foreach (var iv in pvOpen) if (ArRim(p, x1 - E, iv.x, x1, iv.y) && !arNow.DressEdge(this, p, false, x1, iv.x, iv.y, 1f)) ArEdge(p, x1 - E, iv.x, x1, iv.y, 0.8f);
            arNow.DressTop(this, p, x0, y0, x1, y1, alongX, length);
            arPieces.Add(p);
        }

        /// Where in a picture that carries on into itself every `over` a stretch `long_` from `at` begins and ends (0..1).
        static float ArPart(float at, float long_, float over, out float end)
        {
            float from = Mathf.Repeat(at / over + 0.0005f, 1f) - 0.0005f;
            end = from + long_ / over;
            if (end > 1f) { from -= end - 1f; end = 1f; }  // (a wall off the lattice: moved along a little)
            return Mathf.Max(0f, from);
        }

        /// A top's open edge, for the hologram (true: so it can stand in a condition).
        static bool ArRim(ArPiece p, float x0, float y0, float x1, float y1)
        {
            (p.Rims = p.Rims ?? new List<Vector4>(2)).Add(new Vector4(x0, y0, x1, y1));
            return true;
        }

        void ArEdge(ArPiece p, float x0, float y0, float x1, float y1, float k)
        {
            var c = arNow.Edge;
            p.Quads.Add(new ArQuad { A = new Vector3(x0, y1, PvWallH), B = new Vector3(x1, y1, PvWallH), C = new Vector3(x1, y0, PvWallH), D = new Vector3(x0, y0, PvWallH), Out = new Vector3(0f, 0f, 1f), Own = c.WithAlpha(c.a * k) });
        }

        /// A pillar: the same panel all round it, its top cut from a tile.
        void ArLayRound(V2 c, float r)
        {
            int n = Mathf.Clamp(Mathf.CeilToInt(MathX.Tau * r / (ArPlain ? PvSeg : ArHalf)), 10, ArPlain ? 32 : 40);
            float wide = Mathf.Min(1f, 2f * r * Mathf.Sin(MathX.Pi / n) / ArPanel), k = Mathf.Min(1f / (ArPanel * (arNow.Crust != null ? arNow.CrustOver : 1)), 0.47f / r);
            string pic = arNow.Panel(new ArRun { P = c }, 0f, 0f, false), top = arNow.Crust ?? arNow.TopAt(c.X, c.Y, c.X, c.Y);
            var lid = new ArPiece { Mid = new Vector3(c.X, c.Y, PvWallH), R = r, Top = true, Round = r, X0 = c.X - r, Y0 = c.Y - r, X1 = c.X + r, Y1 = c.Y + r };
            arPics.TryGetValue(top, out var tp);
            for (int i = 0; i < n; i++)
            {
                V2 da = V2.FromAngle(-MathX.Tau * i / n), db = V2.FromAngle(-MathX.Tau * (i + 1) / n), m = V2.FromAngle(-MathX.Tau * (i + 0.5f) / n);  // (left to right as you look at it)
                V2 a = c + da * r, b = c + db * r;
                var face = new Vector3(m.X, m.Y, 0f);
                var p = new ArPiece { Mid = new Vector3((a.X + b.X) * 0.5f, (a.Y + b.Y) * 0.5f, ArPanel * 0.5f), R = 42f, Out = m, P = a, Q = b };
                for (int j = 0; j < 3; j++)
                {
                    float z0 = j == 0 ? 0f : j == 1 ? 30f : 54f, z1 = j == 0 ? 30f : j == 1 ? 54f : PvWallH;
                    p.Quads.Add(ArOf(pic, new Vector3(a.X, a.Y, z0), new Vector3(b.X, b.Y, z0), new Vector3(b.X, b.Y, z1), new Vector3(a.X, a.Y, z1), face, Color.white, 0.5f - wide * 0.5f, z0 / PvWallH, 0.5f + wide * 0.5f, z1 / PvWallH));
                }
                arPieces.Add(p);
                // its slice of the top: a strip of the tile, near enough to a wedge
                var q = ArOf(top, new Vector3(c.X, c.Y, PvWallH), new Vector3(a.X, a.Y, PvWallH), new Vector3(b.X, b.Y, PvWallH), new Vector3(c.X, c.Y, PvWallH), new Vector3(0f, 0f, 1f), Color.white, 0.5f, 0.5f, 0.5f + r * k, 0.5f + wide * r * k);
                lid.Quads.Add(q);
                arNow.DressPillar(this, p, lid, c, r, i);
            }
            arPieces.Add(lid);
        }

        /// A box's five open sides, lit, in a plain colour.
        void ArBoxQuads(List<ArQuad> to, float x0, float y0, float z0, float x1, float y1, float z1, Color c)
        {
            to.Add(new ArQuad { A = V3(x0, y1, z0), B = V3(x1, y1, z0), C = V3(x1, y1, z1), D = V3(x0, y1, z1), Out = V3(0f, 1f, 0f), Own = c });
            to.Add(new ArQuad { A = V3(x1, y0, z0), B = V3(x0, y0, z0), C = V3(x0, y0, z1), D = V3(x1, y0, z1), Out = V3(0f, -1f, 0f), Own = c });
            to.Add(new ArQuad { A = V3(x1, y1, z0), B = V3(x1, y0, z0), C = V3(x1, y0, z1), D = V3(x1, y1, z1), Out = V3(1f, 0f, 0f), Own = c });
            to.Add(new ArQuad { A = V3(x0, y0, z0), B = V3(x0, y1, z0), C = V3(x0, y1, z1), D = V3(x0, y0, z1), Out = V3(-1f, 0f, 0f), Own = c });
            to.Add(new ArQuad { A = V3(x0, y1, z1), B = V3(x1, y1, z1), C = V3(x1, y0, z1), D = V3(x0, y0, z1), Out = V3(0f, 0f, 1f), Own = c });
        }

        // --- Light --------------------------------------------------------------------------------------------------------------------------

        // Each corner's light, kept from one laying to the next: only what a changed wall or lamp could touch is worked out again.
        readonly Dictionary<long, Dictionary<long, ArLights>> arLit = new Dictionary<long, Dictionary<long, ArLights>>();  // by square, ArLampCell wide
        long arLitCell; Dictionary<long, ArLights> arLitIn;  // the square asked last
        readonly List<ArLamp> arLampsWere = new List<ArLamp>();
        readonly List<long> arStaleKeys = new List<long>();
        readonly HashSet<long> arLampKeys = new HashSet<long>();
        readonly Dictionary<long, List<ArLamp>> arLampsNear = new Dictionary<long, List<ArLamp>>();  // by square, ArLampCell wide
        const float ArLampCell = 256f;

        static long ArCell(float x, float y) => ArCellOf(Mathf.FloorToInt(x / ArLampCell), Mathf.FloorToInt(y / ArLampCell));
        static long ArCellOf(int x, int y) => ((long)x << 32) ^ (uint)y;

        void ArStaleLamps(List<ArLamp> a, List<ArLamp> b)
        {
            arLampKeys.Clear();
            foreach (var m in b)
                arLampKeys.Add(m.Key);
            foreach (var l in a)
                if (!arLampKeys.Contains(l.Key))
                {
                    float o = ArReach(l);
                    arStale.Add(new PvRect(l.At.x - o, l.At.y - o, l.At.x + o, l.At.y + o));
                }
        }

        float ArReach(in ArLamp l) => l.Reach > 0f ? l.Reach : arNow.LampReach;

        /// Forgets the light a changed wall or lamp could touch, and files the lamps by where they reach.
        void ArStaleLight()
        {
            ArStaleLamps(arLampsWere, arLamps);
            ArStaleLamps(arLamps, arLampsWere);
            foreach (var square in arStale.Squares)
            {
                if (!arLit.TryGetValue(square.Key, out var lit))
                    continue;
                arStaleKeys.Clear();
                foreach (var key in lit.Keys)
                {
                    float x = ((key >> 40) - ArKeyMid) * 0.5f, y = ((key >> 16 & 0xffffff) - ArKeyMid) * 0.5f;
                    foreach (var r in square.Value)
                        if (x >= r.X0 && x <= r.X1 && y >= r.Y0 && y <= r.Y1) { arStaleKeys.Add(key); break; }
                }
                foreach (var key in arStaleKeys)
                    lit.Remove(key);
            }
            arLampsNear.Clear();
            foreach (var l in arLamps)
            {
                float o = ArReach(l);
                for (float y = Mathf.Floor((l.At.y - o) / ArLampCell) * ArLampCell; y <= l.At.y + o; y += ArLampCell)
                    for (float x = Mathf.Floor((l.At.x - o) / ArLampCell) * ArLampCell; x <= l.At.x + o; x += ArLampCell)
                    {
                        long cell = ArCell(x + 1f, y + 1f);
                        if (!arLampsNear.TryGetValue(cell, out var near))
                            arLampsNear[cell] = near = new List<ArLamp>();
                        near.Add(l);
                    }
            }
        }

        const long ArKeyMid = 1 << 22;

        /// The light at a place: the side's own, and the lamps' as bright as it is on what faces them; Way: where from, on the whole (as long as they agree).
        struct ArLights
        {
            public Color Own, Lamps;
            public Vector3 Way;

            /// All of it on what faces `n`.
            public Color On(Vector3 n)
            {
                float k = 0.12f + 0.88f * Mathf.Max(0f, Way.x * n.x + Way.y * n.y + Way.z * n.z);
                return new Color(Own.r + Lamps.r * k, Own.g + Lamps.g * k, Own.b + Lamps.b * k, 1f);
            }
        }

        /// The light at a place facing `n` (ArLightNow), kept.
        ArLights ArLight(Vector3 p, Vector3 n)
        {
            if (arDrafting)
                return ArLightOwn(p, n);
            int side = n.z > 0.5f ? 0 : n.x > 0.99f ? 1 : n.x < -0.99f ? 2 : n.y > 0.99f ? 3 : n.y < -0.99f ? 4 : -1;
            if (side < 0)
                return ArLightNow(p, n);  // (round a pillar)
            int x = Mathf.RoundToInt(p.x * 2f), y = Mathf.RoundToInt(p.y * 2f);
            long key = ((x + ArKeyMid) << 40) + ((y + ArKeyMid) << 16) + Mathf.RoundToInt(p.z * 4f) * 8L + side, cell = ArCell(x * 0.5f, y * 0.5f);
            if (arLitIn == null || arLitCell != cell)
            {
                if (!arLit.TryGetValue(cell, out arLitIn))
                    arLit[cell] = arLitIn = new Dictionary<long, ArLights>();
                arLitCell = cell;
            }
            if (!arLitIn.TryGetValue(key, out var c))
                arLitIn[key] = c = ArLightNow(p, n);
            return c;
        }

        /// The side's own light alone.
        ArLights ArLightOwn(Vector3 p, Vector3 n)
        {
            var t = arNow;
            return new ArLights { Own = n.z > 0.5f ? p.z > 1f ? t.Up : t.Floor : ArBlend(ArBlend(t.West, t.East, n.x * 0.5f + 0.5f), n.y > 0f ? t.South : t.North, n.y * n.y) };
        }

        /// The side's own light, and every lamp near it that no wall hides.
        ArLights ArLightNow(Vector3 p, Vector3 n)
        {
            var t = arNow;
            var all = ArLightOwn(p, n);
            float r = 0f, g = 0f, b = 0f, sure = 0f;
            Vector3 way = Vector3.zero;
            if (!arLampsNear.TryGetValue(ArCell(p.x, p.y), out var lamps))
                return all;
            foreach (var l in lamps)
            {
                float dx = l.At.x - p.x, dy = l.At.y - p.y, reach = ArReach(l);
                if (dx > reach || dx < -reach || dy > reach || dy < -reach || dx * l.Out.X + dy * l.Out.Y > 14f)
                    continue;  // (out of reach, or behind the wall it's on)
                float dz = l.At.z - p.z, d = Mathf.Sqrt(dx * dx + dy * dy + dz * dz);
                if (d >= reach)
                    continue;
                float face = Mathf.Max(0f, (dx * n.x + dy * n.y + dz * n.z) / Mathf.Max(1f, d)), k = 1f - d / reach;
                k *= k * 2f / (1f + d * d / 2200f);
                if (k * (0.12f + 0.88f * face) < 0.015f)
                    continue;
                float flat = Mathf.Max(1f, Mathf.Sqrt(dx * dx + dy * dy));
                if (flat > 16f && (l.Out.X != 0f || l.Out.Y != 0f) && PvLightBlocked(new V2(l.At.x, l.At.y), new V2(p.x + dx / flat * 4f + n.x * 2f, p.y + dy / flat * 4f + n.y * 2f)))
                    continue;
                bool own = l.Light.a > 0f;
                if (own && p.z < 1f && l.Down > 0f)
                    k *= l.Down;
                var lit = own ? l.Light : t.LampLight;
                if (face <= 0f)
                {
                    k *= 0.12f;  // (from behind: only what's scattered)
                    all.Own.r += lit.r * k; all.Own.g += lit.g * k; all.Own.b += lit.b * k;
                    continue;
                }
                r += lit.r * k; g += lit.g * k; b += lit.b * k;
                float much = k * (lit.r + lit.g + lit.b);
                sure += much;
                way += new Vector3(dx, dy, dz) * (much / Mathf.Max(1f, d));
            }
            if (sure > 0f)
            {
                all.Lamps = new Color(r, g, b, 1f);
                all.Way = way * (1f / sure);
            }
            return all;
        }

        static Color ArBlend(Color a, Color b, float k) => new Color(a.r + (b.r - a.r) * k, a.g + (b.g - a.g) * k, a.b + (b.b - a.b) * k, a.a + (b.a - a.a) * k);

        /// How many quads' light is worked out in a frame: a new room, or one walked into, is lit over several (a whole laying at once: ArLay). The preview tools' stills take it all.
        public static int ArLightQuads = 400;
        int arLightLeft;  // of this frame's
        bool arDrafting;

        /// A piece in the picture, lit if this frame has light to spare. False: not yet, so not for the card; it's drawn with the light it had before the walls changed, or without lamps.
        bool ArLitNow(ArPiece p)
        {
            if (p.Lit || ArPlain)
                return true;
            if (arLightLeft > 0)
            {
                arLightLeft -= p.Quads.Count;
                ArLightPiece(p);
                return true;
            }
            if (!p.Draft)
            {
                arDrafting = true;
                ArLightPiece(p);
                arDrafting = false;
                p.Lit = false;
                p.Draft = true;
            }
            return false;
        }

        void ArLightPiece(ArPiece p)
        {
            p.Lit = true;
            for (int i = 0; i < p.Quads.Count; i++)
            {
                var q = p.Quads[i];
                if (q.Out.x == 0f && q.Out.y == 0f && q.Out.z == 0f)
                    continue;  // (its colours are set)
                if (q.U0 > 0f && pvGpu && arBumps != null)
                    ArRelief(ref q);
                else
                    { q.La = ArTone(q, q.A); q.Lb = ArTone(q, q.B); q.Lc = ArTone(q, q.C); q.Ld = ArTone(q, q.D); }
                p.Quads[i] = q;
            }
            for (int i = 0; p.Wires != null && i < p.Wires.Length; i++)
            {
                ref var w = ref p.Wires[i];
                if (w.Facing.x == 0f && w.Facing.y == 0f && w.Facing.z == 0f)
                    continue;
                if (w.Lit)
                    w.Col = w.Bare;
                w.Lit = true;
                w.Bare = w.Col;
                var l = ArLight((w.A + w.B) * 0.5f, w.Facing).On(w.Facing);
                w.Col = new Color(Mathf.Min(1f, w.Col.r * l.r * 0.5f), Mathf.Min(1f, w.Col.g * l.g * 0.5f), Mathf.Min(1f, w.Col.b * l.b * 0.5f), w.Col.a);  // (a picture: ArTone)
            }
        }

        /// A quad's colour at a corner, as the shader takes it: a picture is times two, so a lamp can light it past what it was made with.
        Color ArTone(in ArQuad q, Vector3 at)
        {
            var l = ArLight(at, q.Out).On(q.Out);
            float k = q.U0 > 0f && pvGpu ? 0.5f : 1f;
            var c = new Color(Mathf.Min(1f, q.Own.r * l.r * k), Mathf.Min(1f, q.Own.g * l.g * k), Mathf.Min(1f, q.Own.b * l.b * k), q.Own.a);
            return pvGpu || q.UB <= 0f ? c : new Color(ArFilm(c.r), ArFilm(c.g), ArFilm(c.b), c.a);
        }

        /// The pictures' contrast, as View.shader puts it on (without the graphics card there's only their middle colour to put it on).
        float ArFilm(float v) => Mathf.Min(1f, Mathf.Pow(Mathf.Max(0.0001f, v), arNow.Deep) * arNow.Gain);

        /// A picture's corners lit for its relief: the side's own light, and apart from it the lamps', as the picture sees it come (View.shader).
        void ArRelief(ref ArQuad q)
        {
            Vector3 right = (q.B - q.A).normalized, up = (q.D - q.A).normalized;
            if (q.Turn)
                (right, up) = (up, right);
            if (q.U1 < q.U0)
                right = right * -1f;
            if (Mathf.Abs(q.V1) < Mathf.Abs(q.V0))
                up = up * -1f;
            ArReliefAt(q, q.A, right, up, out q.La, out q.Ga);
            ArReliefAt(q, q.B, right, up, out q.Lb, out q.Gb);
            ArReliefAt(q, q.C, right, up, out q.Lc, out q.Gc);
            ArReliefAt(q, q.D, right, up, out q.Ld, out q.Gd);
        }

        void ArReliefAt(in ArQuad q, Vector3 at, Vector3 right, Vector3 up, out Color own, out Vector2 lamps)
        {
            var l = ArLight(at, q.Out);
            Vector3 n = q.Out, w = l.Way;
            own = new Color(Mathf.Min(1f, q.Own.r * l.Own.r * 0.5f), Mathf.Min(1f, q.Own.g * l.Own.g * 0.5f), Mathf.Min(1f, q.Own.b * l.Own.b * 0.5f), q.Own.a);
            lamps = new Vector2(ArPack(Mathf.Sqrt(q.Own.r * l.Lamps.r * 0.5f), Mathf.Sqrt(q.Own.g * l.Lamps.g * 0.5f), Mathf.Sqrt(q.Own.b * l.Lamps.b * 0.5f)),
                1f + ArPack((w.x * right.x + w.y * right.y + w.z * right.z) * 0.5f + 0.5f, (w.x * up.x + w.y * up.y + w.z * up.z) * 0.5f + 0.5f, (w.x * n.x + w.y * n.y + w.z * n.z) * 0.5f + 0.5f));
        }

        // --- The floor ----------------------------------------------------------------------------------------------------------------------

        /// Every room's slabs and the paint on them, before anything else on the floor (from DrawRoomsFloor).
        void ArRoomsFloor(World wd, Rgba grid)
        {
            for (int i = 0; i < wd.Areas.Length; i++)
            {
                var a = wd.Areas[i];
                RoomFloorBox(a, out V2 floorLo, out V2 floorHi);
                if (!PvOffScreen(floorLo.X, floorLo.Y, 0f, floorHi.X, floorHi.Y, 0f))
                    DrawRoomFloor(a, i > 0 && i <= game.Expanded.Count ? game.Expanded[i - 1] : (ExpansionRoom?)null, grid);
            }
            ArFloorPaint();
            ArLightAhead(wd, grid);  // (ArenaStill.cs)
            arFloorDone = true;
        }

        /// The slabs of an area lo..hi, on the grid's squares (its lines start at `first`).
        void ArFloor(V2 lo, V2 hi, V2 first)
        {
            if (!arAheadOn && PvOffScreen(lo.X, lo.Y, 0f, hi.X, hi.Y, 0f))
                return;
            bool still = ArFloorStill(), fx = ArFloorFx;  // (ArenaStill.cs)
            bool small = FloorStep < 60f;  // (a finer grid: a slab every second square)
            float sx = small ? FloorStep * 2f : FloorStep, sy = small ? FloorStepY * 2f : FloorStepY;
            if (small)
            {
                first.X -= Mathf.Repeat(Mathf.Round(first.X / FloorStep), 2f) * FloorStep;
                first.Y -= Mathf.Repeat(Mathf.Round(first.Y / FloorStepY), 2f) * FloorStepY;
            }
            float r = Mathf.Sqrt(sx * sx + sy * sy) * 0.5f;
            for (float y = first.Y - sy; y < hi.Y; y += sy)
                for (float x = first.X - sx; x < hi.X; x += sx)
                {
                    float ax = Mathf.Max(lo.X, x), ay = Mathf.Max(lo.Y, y), bx = Mathf.Min(hi.X, x + sx), by = Mathf.Min(hi.Y, y + sy);
                    if (bx - ax < 0.5f || by - ay < 0.5f || !arAheadOn && !ArSeen(PvToCam((ax + bx) * 0.5f, (ay + by) * 0.5f, 0f), r))
                        continue;
                    long key = ((long)Mathf.RoundToInt(ax * 2f) << 32) ^ (uint)Mathf.RoundToInt(ay * 2f);
                    if (!arSlabs.TryGetValue(key, out var p))
                        arSlabs[key] = p = ArSlab(x, y, sx, sy, ax, ay, bx, by);
                    if (p == null)
                        continue;  // (under a wall)
                    if (arAheadOn)
                    {
                        if (p.Still == 0)
                            ArAheadPiece(p, true);
                        if (arAhead <= 0)
                            return;
                        continue;
                    }
                    if (ArLitNow(p) && still && !fx && ArStillHas(p, true))
                    {
                        ArFloorRun(p);
                        continue;
                    }
                    if (fx)
                    {
                        ArPutSlab(p);  // (rendering in, or crashed: ArenaGlitch.cs)
                        continue;
                    }
                    foreach (var q in p.Quads)
                        ArPut(q);
                }
        }

        /// The slab at x, y (sx by sy), what of it lies in ax..bx, ay..by: in quarters, so the lamps' light falls off across it.
        ArPiece ArSlab(float x, float y, float sx, float sy, float ax, float ay, float bx, float by)
        {
            foreach (var w in arBoxes)
                if (w.X0 <= ax + 0.5f && w.X1 >= bx - 0.5f && w.Y0 <= ay + 0.5f && w.Y1 >= by - 0.5f)
                    return null;
            float kx = ax > x + 0.5f ? ax : bx < x + sx - 0.5f ? bx : x, ky = ay > y + 0.5f ? ay : by < y + sy - 0.5f ? by : y;  // (cut at a cell's edge: the next cell's half of it is the same slab)
            float dice = ArDice(x, y, 0), mx = x + sx * 0.5f, my = y + sy * 0.5f;
            bool own = arNow.Ground != null;  // (one picture that carries on: each quarter has its place in it)
            string rare = own ? null : arNow.Rare(mx, my, dice);
            string pic = own ? arNow.Ground : rare != null && bx - ax > sx - 1f && by - ay > sy - 1f && ArFree(ax, ay, bx, by) ? rare : ArOneOf(arNow.Slabs, kx, ky, 1);
            float across = own ? arNow.GroundOver : 1f, gx = own ? ArQuarter(x, sx) : 0f, gy = own ? ArQuarter(y, sy) : 0f;
            var p = new ArPiece();
            var up = new Vector3(0f, 0f, 1f);
            bool strip = !own && FloorStep == CellLayouts.Square;
            for (int j = 0; j < 2; j++)
                for (int i = 0; i < 2; i++)
                {
                    float qx0 = Mathf.Max(ax, i == 0 ? x : mx), qx1 = Mathf.Min(bx, i == 0 ? mx : x + sx), qy0 = Mathf.Max(ay, j == 0 ? y : my), qy1 = Mathf.Min(by, j == 0 ? my : y + sy);
                    float ox = own ? Mathf.Repeat(gx + i, across * 2f) * 0.5f - i * 0.5f : 0f, oy = own ? Mathf.Repeat(gy + j, across * 2f) * 0.5f - j * 0.5f : 0f;
                    if (qx1 - qx0 > 0.1f && qy1 - qy0 > 0.1f)
                        p.Quads.Add(ArOf(pic, new Vector3(qx0, qy1, 0f), new Vector3(qx1, qy1, 0f), new Vector3(qx1, qy0, 0f), new Vector3(qx0, qy0, 0f), up, Color.white,
                            (ArAlong(qx0, x, sx, ax, bx, strip) + ox) / across, 1f - (ArAlong(qy1, y, sy, ay, by, strip) + oy) / across, (ArAlong(qx1, x, sx, ax, bx, strip) + ox) / across, 1f - (ArAlong(qy0, y, sy, ay, by, strip) + oy) / across));
                }
            return p;
        }

        /// How far along its picture the slab at `at` (s across, only from..to of it laid here) is at v. Two grid cells meet in a `strip` half a slab wide,
        /// a quarter from each: the whole picture goes across that strip, so it carries on over the line between them.
        static float ArAlong(float v, float at, float s, float from, float to, bool strip)
        {
            float k = (v - at) / s;
            return !strip ? k : from > at + 0.5f ? 1f - (1f - k) * 2f : to < at + s - 0.5f ? k * 2f : k;
        }

        /// Which half slab of the world a slab at v (s across) begins on; the same for two rooms' halves of one, and in step where the grid jumps half a slab.
        static float ArQuarter(float v, float s) => Mathf.Floor(v / (s * 0.5f) + 0.07f);

        /// Is the floor anything but whole now? Between waves it is (ArStageAt): only the walls slip.
        bool ArFloorFx => ArFxOn && (ArCrashAge >= 0f || ArLoadAge >= 0f || GcOn || ArPlain);

        void ArFloorPaint()
        {
            bool still = ArFloorStill(), fx = ArFloorFx;
            foreach (var p in arPaint)
            {
                if (!ArSeen(PvToCam(p.Mid.x, p.Mid.y, 0f), p.R) || (p.Out.X != 0f || p.Out.Y != 0f) && (pvCam.x - p.Mid.x) * p.Out.X + (pvCam.y - p.Mid.y) * p.Out.Y <= 0f)
                    continue;  // (or it goes with a wall's face, and that's its back)
                if (fx)
                {
                    var s = ArStageAt(p.Mid.x, p.Mid.y, true, true);
                    if (s.Kind != ArKind.Made)
                        continue;  // (no paint on a hologram)
                    arDim = s.Dim;
                }
                if (ArLitNow(p) && still && !fx && ArStillHas(p, true))
                {
                    ArFloorRun(p);
                    continue;
                }
                foreach (var q in p.Quads)
                    ArPut(q);
                arDim = 1f;
            }
        }

        /// What's past the walls (TdFloorBeyond, under everything).
        void ArOutside()
        {
            foreach (var p in arOutside)
                if (ArSeen(PvToCam(p.Mid.x, p.Mid.y, p.Mid.z), p.R))
                    foreach (var q in p.Quads)
                        ArPut(q);
        }

        /// Paint on the floor: a picture w by h round x, y, `turn` a quarter turn.
        void ArPaintAt(string pic, float x, float y, float w, float h, Color c, bool turn = false)
        {
            float hw = (turn ? h : w) * 0.5f, hh = (turn ? w : h) * 0.5f;
            var q = ArOf(pic, new Vector3(x - hw, y + hh, 0f), new Vector3(x + hw, y + hh, 0f), new Vector3(x + hw, y - hh, 0f), new Vector3(x - hw, y - hh, 0f), new Vector3(0f, 0f, 1f), c);
            q.Turn = turn;
            var p = new ArPiece { Mid = new Vector3(x, y, 0f), R = new V2(hw, hh).Length };
            p.Quads.Add(q);
            arPaint.Add(p);
        }

        /// A line of paint from..to in half panels, where there's floor for it (`wide` across; the picture a half panel long).
        void ArPaintRow(string pic, float from, float to, float line, bool alongX, float wide, Color c)
        {
            for (float s = from; s < to - 0.5f; s += ArHalf)
            {
                float e = Mathf.Min(to, s + ArHalf), mid = (s + e) * 0.5f, o = wide * 0.5f;
                if (alongX ? ArFree(s, line - o, e, line + o) : ArFree(line - o, s, line + o, e))
                    ArPaintAt(pic, alongX ? mid : line, alongX ? line : mid, e - s, wide, c, !alongX);
            }
        }

        /// The ground under the walls, seen where they fade (over the HUD, round you).
        void ArUnderWalls()
        {
            var c = new Rgba(arNow.Beyond.r * 0.6f, arNow.Beyond.g * 0.6f, arNow.Beyond.b * 0.6f);
            var f = arUnion.Fills;
            for (int i = 0; i < f.Length; i += 4)
                if (!PvOffScreen(f[i], f[i + 1], 0f, f[i] + f[i + 2], f[i + 1] + f[i + 3], 0f))
                    FillRect(f[i], f[i + 1], f[i + 2], f[i + 3], c);
            foreach (var s in arRounds)
                Circle(s.Pos, s.R, c, 24);
        }

        // --- Drawing the walls --------------------------------------------------------------------------------------------------------------

        void ArWalls()
        {
            Vector3 upX = ArFacing(new Vector3(1f, 0f, 0f)), upY = ArFacing(new Vector3(0f, 1f, 0f)), right = new Vector3(pvRight.x, pvRight.y, 0f);
            bool still = ArStillReady(), fx = ArFxOn;  // (ArenaStill.cs)
            if (still)
                ArStillBegin(upX, upY, right);
            foreach (var p in arPieces)
            {
                if ((p.Out.X != 0f || p.Out.Y != 0f) && (pvCam.x - p.Mid.x) * p.Out.X + (pvCam.y - p.Mid.y) * p.Out.Y <= 0f)
                    continue;  // its back
                var c = PvToCam(p.Mid.x, p.Mid.y, p.Mid.z);
                if (!ArSeen(c, p.R))
                    continue;
                bool lit = ArLitNow(p);
                PvGroupAt((p.Mid.x - pvCam.x) * pvFwd.x + (p.Mid.y - pvCam.y) * pvFwd.y - p.Near);
                var s = fx ? ArStageAt(p.Mid.x, p.Mid.y, false) : default(ArStage);
                if (lit && still && (!fx || ArWhole(s)) && ArStillHas(p))
                {
                    ArStillRun(p);
                    continue;
                }
                bool made = true;
                float dim = 1f;
                if (fx)
                {
                    ArPutAs(p, s);
                    made = s.Kind == ArKind.Made && (s.Dim > 0.6f || !p.Glow);
                    dim = s.Dim;
                }
                else
                    ArPutPiece(p);
                if (p.Top)
                    PvLidLight(p.X0, p.Y0, p.X1, p.Y1, PvWallH, PvWallLidLight);
                else if (!p.Solid)
                    PvWallLight(p.P, p.Q, p.Out);
                if (!made)
                    continue;
                arDim = dim;
                if (p.Wires != null)
                    foreach (var w in p.Wires)
                        ArPutWire(w, w.Stands || w.A.x == w.B.x && w.A.y == w.B.y ? right : Mathf.Abs(w.B.x - w.A.x) > Mathf.Abs(w.B.y - w.A.y) ? upX : upY);
                arDim = 1f;
                if (p.Glow && p.HaloR > 0f)
                    ArHalo(c, p.Halo, p.HaloR, 10);
                else if (p.Glow)
                    ArHalo(c, ArBlend(arNow.LampLight, Color.white, 0.3f).WithAlpha(0.6f), 20f, 14);
            }
            ArLive();  // (StormCoastWeather.cs)
            PvGroupAt(float.MaxValue);
        }

        void ArPutPiece(ArPiece p)
        {
            foreach (var q in p.Quads)
            {
                if (!p.Solid && !p.Top && !q.Side)
                {
                    ArPut(q);
                    continue;
                }
                Vector3 a = PvToCam(q.A.x, q.A.y, q.A.z), b = PvToCam(q.B.x, q.B.y, q.B.z), c = PvToCam(q.C.x, q.C.y, q.C.z), d = PvToCam(q.D.x, q.D.y, q.D.z);
                if (q.Out.z > 0.5f || p.Top && q.Glow || !ArBack(a, b, d))
                    ArPut(q, a, b, c, d);
            }
        }

        /// Across a strip along `axis`, square to the camera.
        Vector3 ArFacing(Vector3 axis)
        {
            var u = Vector3.Cross(axis, pvFwd).normalized;
            return u.z < 0f ? u * -1f : u;
        }

        void ArPutWire(in ArWire w, Vector3 across)
        {
            var o = across * w.Half;
            bool stands = w.Stands || w.A.x == w.B.x && w.A.y == w.B.y;
            var q = ArOf(w.Pic, w.A - o, stands ? w.A + o : w.B - o, w.B + o, stands ? w.B - o : w.A + o, new Vector3(0f, 0f, 1f), w.Col, w.U0, 0f, w.U1, 1f);
            q.La = q.Lb = q.Lc = q.Ld = q.Own;
            ArPut(q);
        }

        /// A lamp's soft glow in the air round it (added light).
        void ArHalo(Vector3 at, Color t, float r, int n)
        {
            bool was = pvGlowNow;
            pvGlowNow = true;
            float most = Mathf.Max(t.r, Mathf.Max(t.g, t.b));
            Color mid = new Color(t.r / most, t.g / most, t.b / most, t.a * arShow), part = mid.WithAlpha(t.a * 0.32f * arShow), none = mid.WithAlpha(0f);
            Vector3 was0 = new Vector3(1f, 0f, 0f);
            for (int i = 1; i <= n; i++)
            {
                float a = MathX.Tau * i / n;
                var now = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f);
                Vector3 p = at + was0 * (r * 0.4f), q = at + now * (r * 0.4f), p1 = at + was0 * r, q1 = at + now * r;
                glCur = mid; PvVtx(at); glCur = part; PvVtx(p); PvVtx(q);
                PvVtx(p); glCur = none; PvVtx(p1); PvVtx(q1);
                glCur = part; PvVtx(p); glCur = none; PvVtx(q1); glCur = part; PvVtx(q);
                was0 = now;
            }
            pvGlowNow = was;
        }

        // --- Crates -------------------------------------------------------------------------------------------------------------------------

        /// Is a prop drawn as one of the theme's crates?
        bool ArCrated(Prop p) => ArOwn && pvProject && Game.IsCrate(p) && !(ArFxOn && ArStageAt(p.Pos.X, p.Pos.Y, true).Kind == ArKind.Holo);

        /// A crate from the kit, `lift` off the floor; what's drawn next lies on its top (its cracks, the flash when it's hit).
        void ArCrate(Prop p, V2 at, out float h)
        {
            arNow.Crate(p, out string top, out string side, out h);
            float hw = Game.HalfW(p), hh = Game.HalfH(p), lift = p.Pos.Y - at.Y, a = Mathf.Clamp01(p.Age / 0.15f);
            if (!arCrates.TryGetValue(p.Id, out var k) || Mathf.Abs(k.Mid.x - p.Pos.X) + Mathf.Abs(k.Mid.y - p.Pos.Y) > 0.05f || k.R != lift || k.Near != a)
            {
                bool moved = k == null || Mathf.Abs(k.P.X - p.Pos.X) + Mathf.Abs(k.P.Y - p.Pos.Y) > 9f;
                var had = k;
                k = new ArPiece { Mid = new Vector3(p.Pos.X, p.Pos.Y, 0f), R = lift, Near = a, Solid = true, P = moved ? p.Pos : had.P };
                float x0 = p.Pos.X - hw, y0 = p.Pos.Y - hh, x1 = p.Pos.X + hw, y1 = p.Pos.Y + hh, z0 = lift, z1 = lift + h;
                ArBoxQuads(k.Quads, x0, y0, z0, x1, y1, z1, Color.white.WithAlpha(a));
                for (int i = 0; i < 5; i++)
                {
                    var q = k.Quads[i];
                    k.Quads[i] = ArOf(i == 4 ? top : side, q.A, q.B, q.C, q.D, q.Out, q.Own);
                }
                arNow.DressCrate(this, k, p, z1);
                if (moved)
                    ArLightPiece(k);
                for (int i = 0; i < k.Quads.Count; i++)
                {
                    var q = k.Quads[i];
                    if (!moved && i < had.Quads.Count)
                    {
                        var o = had.Quads[i];  // (pushed a little: the light it had)
                        q.La = o.La; q.Lb = o.Lb; q.Lc = o.Lc; q.Ld = o.Ld;
                        q.Ga = o.Ga; q.Gb = o.Gb; q.Gc = o.Gc; q.Gd = o.Gd;
                    }
                    q.La.a = q.Lb.a = q.Lc.a = q.Ld.a = a;
                    k.Quads[i] = q;
                }
                for (int i = 0; !moved && k.Wires != null && had.Wires != null && i < k.Wires.Length && i < had.Wires.Length; i++)
                {
                    var f = k.Wires[i].Facing;
                    if (f.x != 0f || f.y != 0f || f.z != 0f)
                        k.Wires[i].Col = had.Wires[i].Col.WithAlpha(a);
                }
                k.Lit = true;
                arCrates[p.Id] = k;
            }
            PvGroupAt((p.Pos.X - pvCam.x) * pvFwd.x + (p.Pos.Y - pvCam.y) * pvFwd.y);
            ArPutCrate(k, ArFxOn ? ArStageAt(p.Pos.X, p.Pos.Y, true) : new ArStage { Kind = ArKind.Made, Dim = 1f });  // (ArenaGlitch.cs)
        }
    }
}
