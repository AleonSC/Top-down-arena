using System;
using System.Collections.Generic;

namespace Arena
{
    /// Hub floor plans for the arena. Each boss cycle (the waves between two bosses) gets one at random; boss waves, challenge rooms
    /// and the Showcase use the open arena. Owner Dec 4 (Docs/CleanSlate.md): the six old Hunt hub plans are retired to
    /// Retired/HubLayouts.txt; the game ships with one bare **Default** hub, the plan every run off the grid uses when no other is there.
    /// Plans added later (`Layouts.Add`) take the next ids; an id this build doesn't have reads as Default.
    public enum LayoutId : byte { Open, Default }

    /// What the arena's edges do. Open: the arena wraps everywhere and enemies come in anywhere. The others wall the
    /// edges in: players can only wrap through the (teal) player gates, and enemies only come in through the
    /// (red, holographic) enemy gates, which are part of the wall.
    public enum EdgeGates : byte { Open, Centre, Twin, Sides }

    /// A wall (a box) or a pillar (a disc) that stops walking and every shot, yours and theirs. Crates are not solids:
    /// they're props, so they wear away and your shots fly over them.
    public struct Solid
    {
        public bool Round, Edge;  // Edge: part of the wall round the arena (Narrow Pass and the other walls drop it)
        public V2 Pos;
        public float HW, HH, R;   // half width and height of a box; radius of a disc
    }

    /// A stretch along one edge: Side 0 top, 1 bottom, 2 left, 3 right; From..To is x for top and bottom, y for left and right.
    public struct EdgeSpan
    {
        public int Side;
        public float From, To;
        public float Mid { get { return (From + To) * 0.5f; } }
        public float Len { get { return To - From; } }
    }

    /// A wall portal's steering spot (World.cs): waypoint Wp, just off the wall at At (facing In, Half long either side),
    /// joined to waypoint Partner on the far end.
    public struct PortalMouth
    {
        public int Wp, Partner;
        public V2 At, In;
        public float Half;
    }

    public struct LayoutCrate
    {
        public V2 Pos;
        public bool Heavy;
    }

    public partial class LayoutDef
    {
        public LayoutId Id;
        public string Name, Blurb;
        public EdgeGates Edge;
        public bool[] SpawnSide = { true, true, true, true };  // top, bottom, left, right: where enemies may come in
        public Solid[] Solids;           // walls and pillars, then the edge wall
        public LayoutCrate[] Crates;     // the cover it starts the cycle with
        public EdgeSpan[] PlayerGates;   // gaps in the edge wall you can wrap through
        public EdgeSpan[] EnemyGates;    // the holographic parts of the edge wall enemies come in through
        public V2[] Waypoints;           // corners enemies steer round (LayoutRules.cs)
        public int[] Links;              // pairs of waypoints joined by a portal (the Rooms map: Rooms.cs), or null
        public Ferry[] Ferries;          // the ways over pits on floors that move, between waypoints (Ferries.cs), or null
        public PortalMouth[] Mouths;     // the wall portals' waypoints (World.With): there, walk into the wall to go through
        public bool HasHold;             // the Bunker's hold point
        public V2 HoldPos;
        public float HoldR;
        public SolidGrid Grid;           // its walls by cell, for quick line tests (SolidGrid.cs; built on first use)
        public LayoutDef Base;           // WithSolids: the plan this one adds walls to (its corner graph starts from Base's, LayoutRules.cs GraphFor)

        /// This plan with more solids added (the same corners and portal links): for steering round a shut gate (Gates.cs).
        public LayoutDef WithSolids(Solid[] extra)
        {
            var d = (LayoutDef)MemberwiseClone();
            var all = new Solid[Solids.Length + extra.Length];
            Solids.CopyTo(all, 0);
            extra.CopyTo(all, Solids.Length);
            d.Solids = all;
            d.Grid = null;
            d.Base = this;
            return d;
        }
    }

    public static class Layouts
    {
        public const float EdgeT = 25f, WallT = 50f, WayPad = 30f;
        /// A corner's spot hugging it in a tight gap (MakeWaypoints), and how clear of other walls it must be: inside the steering's slim line width (LayoutRules.cs NarrowR).
        public const float TightPad = 17f, TightClear = 16f;
        /// Gaps between walls narrower than this get a spot either side of their middle (MakeWaypoints): twice the steering's line width, LayoutRules.cs GraphR.
        internal const float GapMost = 44f;  // (on the 50 px floor grid, RoomTraps.Tile: walls a square thick, the edge wall half one)
        const float W = Game.Width, H = Game.Height;

        static readonly List<LayoutDef> defs = Build();

        /// Most plans (the id rides the layout byte's low 6 bits: LayoutRules.cs SyncLayout).
        public const int Most = 63;

        /// The plan with this id; Default for an id this build doesn't have.
        public static LayoutDef Get(LayoutId id) { return (int)id < defs.Count ? defs[(int)id] : defs[(int)LayoutId.Default]; }

        public static int Count => defs.Count;

        /// Every layout the cycle can pick (not the open arena): Default, then any added.
        public static IEnumerable<LayoutDef> Playable()
        {
            for (int i = 1; i < defs.Count; i++)
                yield return defs[i];
        }

        /// The plan with this name's id, or Open.
        public static LayoutId IdOf(string name)
        {
            int i = defs.FindIndex(d => d.Name == name);
            return i < 0 ? LayoutId.Open : (LayoutId)i;
        }

        /// Adds a plan at the end (tests and previews load the retired ones this way: HubLayoutEdits.AddRetired); its id, or Default when full.
        public static LayoutId Add(string name, string blurb, EdgeGates edge, List<Solid> solids, List<LayoutCrate> crates, bool[] spawn = null)
        {
            if (defs.Count > Most)
                return LayoutId.Default;
            var id = (LayoutId)defs.Count;
            defs.Add(Make(id, name, blurb, edge, solids, crates, spawn));
            return id;
        }

        /// Takes out every plan added after Default.
        public static void ClearAdded()
        {
            if (defs.Count > 2)
                defs.RemoveRange(2, defs.Count - 2);
        }

        // --- Building --------------------------------------------------------------------------------

        static Solid Box(float cx, float cy, float w, float h, bool edge = false)
        {
            return new Solid { Pos = new V2(cx, cy), HW = w / 2f, HH = h / 2f, Edge = edge };
        }

        static EdgeSpan Span(int side, float from, float to) { return new EdgeSpan { Side = side, From = from, To = to }; }

        /// The gaps and holograms of an edge preset. Left and right use y, top and bottom use x. Each gap pairs with
        /// the same spot on the opposite edge.
        static void EdgeSpans(EdgeGates g, List<EdgeSpan> gates, List<EdgeSpan> foes)
        {
            float[][] lrGate, tbGate, lrFoe, tbFoe;
            switch (g)
            {
                case EdgeGates.Centre:
                    lrGate = new[] { new[] { 350f, 550f } }; tbGate = new[] { new[] { 700f, 900f } };
                    lrFoe = new[] { new[] { 100f, 250f }, new[] { 650f, 800f } }; tbFoe = new[] { new[] { 250f, 450f }, new[] { 1150f, 1350f } };
                    break;
                case EdgeGates.Twin:
                    lrGate = new[] { new[] { 150f, 300f }, new[] { 600f, 750f } }; tbGate = new[] { new[] { 300f, 500f }, new[] { 1100f, 1300f } };
                    lrFoe = new[] { new[] { 400f, 500f } }; tbFoe = new[] { new[] { 700f, 900f } };
                    break;
                case EdgeGates.Sides:
                    lrGate = new[] { new[] { 300f, 600f } }; tbGate = new float[0][];
                    lrFoe = new[] { new[] { 100f, 200f }, new[] { 700f, 800f } }; tbFoe = new[] { new[] { 500f, 700f }, new[] { 900f, 1100f } };
                    break;
                default:
                    return;
            }
            foreach (var s in lrGate) { gates.Add(Span(2, s[0], s[1])); gates.Add(Span(3, s[0], s[1])); }
            foreach (var s in tbGate) { gates.Add(Span(0, s[0], s[1])); gates.Add(Span(1, s[0], s[1])); }
            foreach (var s in lrFoe) { foes.Add(Span(2, s[0], s[1])); foes.Add(Span(3, s[0], s[1])); }
            foreach (var s in tbFoe) { foes.Add(Span(0, s[0], s[1])); foes.Add(Span(1, s[0], s[1])); }
        }

        /// The edge wall: everything along each edge except the player gates (the enemy gates are part of it).
        static void EdgeWall(List<Solid> to, List<EdgeSpan> gates)
        {
            for (int side = 0; side < 4; side++)
            {
                float len = side < 2 ? W : H, at = 0f;
                var holes = new List<EdgeSpan>();
                foreach (var s in gates)
                    if (s.Side == side)
                        holes.Add(s);
                holes.Sort((a, b) => a.From.CompareTo(b.From));
                for (int i = 0; i <= holes.Count; i++)
                {
                    float to2 = i < holes.Count ? holes[i].From : len;
                    if (to2 - at > 1f)
                        to.Add(side == 0 ? Box((at + to2) / 2f, EdgeT / 2f, to2 - at, EdgeT, true)
                            : side == 1 ? Box((at + to2) / 2f, H - EdgeT / 2f, to2 - at, EdgeT, true)
                            : side == 2 ? Box(EdgeT / 2f, (at + to2) / 2f, EdgeT, to2 - at, true)
                            : Box(W - EdgeT / 2f, (at + to2) / 2f, EdgeT, to2 - at, true));
                    if (i < holes.Count)
                        at = holes[i].To;
                }
            }
        }

        static LayoutDef Make(LayoutId id, string name, string blurb, EdgeGates edge, List<Solid> solids, List<LayoutCrate> crates, bool[] spawn = null)
        {
            int[][] shifters = null;
            HubLayoutEdits.Committed(name, ref solids, ref crates, ref shifters);  // (edits folded into the code: HubLayouts.Generated.cs)
            var d = MakeRaw(id, name, blurb, edge, solids, crates, spawn);
            if (shifters != null)
                d.Shifters = shifters;
            return d;
        }

        /// The walls and crates `d` was built from (not the edge wall).
        public static void PartsOf(LayoutDef d, out List<Solid> solids, out List<LayoutCrate> crates)
        {
            solids = new List<Solid>();
            foreach (var s in d.Solids)
                if (!s.Edge)
                    solids.Add(s);
            crates = new List<LayoutCrate>(d.Crates);
        }

        /// Put new walls, crates and shifting walls in a floor plan (the Cell Editor's Hub tab): same name, edge gates and spawn sides, its corners made again.
        public static void Replace(LayoutId id, List<Solid> solids, List<LayoutCrate> crates, int[][] shifters = null)
        {
            var old = Get(id);
            var d = MakeRaw(id, old.Name, old.Blurb, old.Edge, solids, crates, old.SpawnSide);
            d.Shifters = shifters ?? new int[0][];  // (its shifting walls: ShiftingWalls.cs)
            d.HasHold = old.HasHold;
            d.HoldPos = old.HoldPos;
            d.HoldR = old.HoldR;
            if ((int)id < defs.Count)
                defs[(int)id] = d;
        }

        static LayoutDef MakeRaw(LayoutId id, string name, string blurb, EdgeGates edge, List<Solid> solids, List<LayoutCrate> crates, bool[] spawn)
        {
            var d = new LayoutDef { Id = id, Name = name, Blurb = blurb, Edge = edge, Crates = crates.ToArray() };
            if (spawn != null)
                d.SpawnSide = spawn;
            var gates = new List<EdgeSpan>();
            var foes = new List<EdgeSpan>();
            EdgeSpans(edge, gates, foes);
            var all = new List<Solid>(solids);
            EdgeWall(all, gates);
            d.Solids = all.ToArray();
            d.PlayerGates = gates.ToArray();
            d.EnemyGates = foes.ToArray();
            d.Waypoints = MakeWaypoints(d);
            return d;
        }

        /// Corners to steer round: each box's four corners and eight spots round each pillar, pushed out from it, and
        /// only the ones that aren't inside something else.
        static V2[] MakeWaypoints(LayoutDef d) => MakeWaypoints(d, V2.Zero, new V2(W, H), null);

        /// The same for any bounds (lo..hi), plus extra spots of the caller's (Rooms.cs: either side of each door).
        /// squarePillars: a pillar gets the four corners of its square, as a box does, not eight spots round it (the walled
        /// worlds: their many pillars would make the route graph, all pairs of spots, slow to build).
        internal static V2[] MakeWaypoints(LayoutDef d, V2 lo, V2 hi, IEnumerable<V2> extra, float clear = 18f, bool squarePillars = false)
        {
            var pts = new List<V2>();
            var tight = new List<V2>();  // each box corner's spot hugging it, for when the usual one falls in another wall (below)
            var usual = new List<int>();  // (the usual spot's place in pts, for each)
            if (extra != null)
                pts.AddRange(extra);
            foreach (var s in d.Solids)
            {
                if (s.Edge)
                    continue;
                if (s.Round && !squarePillars)
                {
                    for (int i = 0; i < 8; i++)
                        pts.Add(s.Pos + V2.FromAngle(MathX.Tau * i / 8f + 0.39f) * (s.R + WayPad));
                    continue;
                }
                float hw = s.Round ? s.R : s.HW, hh = s.Round ? s.R : s.HH;
                for (int i = 0; i < 4; i++)
                {
                    float sx = i % 2 == 0 ? -1f : 1f, sy = i < 2 ? -1f : 1f;
                    usual.Add(pts.Count);
                    pts.Add(s.Pos + new V2(sx * (hw + WayPad), sy * (hh + WayPad)));
                    tight.Add(s.Pos + new V2(sx * (hw + TightPad), sy * (hh + TightPad)));
                }
            }
            // A corner whose usual spot is inside another wall (a gap narrower than two pads: a half-square channel) gets the spot
            // hugging it instead, so steering has a corner in the gap (owner Dec 5: a pack piled up under a player in a 36 px channel).
            int first = pts.Count;  // (the tight spots added from here)
            for (int i = 0; i < tight.Count; i++)
            {
                if (InWall(d, pts[usual[i]], clear))
                    pts.Add(tight[i]);  // (checked like any spot below, against TightClear)
            }
            // A gap between two walls too narrow for the usual lines (under two GraphR, LayoutRules.cs) but one a slim walker fits
            // (over two TightClear): a spot either side of its middle, so a line runs straight through it (owner Dec 5: Guards paced
            // between the two corners beside a half-square door, neither of them lined up with it).
            var boxCorners = new List<KeyValuePair<int, V2>>();  // (solid, corner)
            for (int k = 0; k < d.Solids.Length; k++)
            {
                var s = d.Solids[k];
                if (s.Edge || s.Round && !squarePillars)
                    continue;
                float hw = s.Round ? s.R : s.HW, hh = s.Round ? s.R : s.HH;
                for (int i = 0; i < 4; i++)
                    boxCorners.Add(new KeyValuePair<int, V2>(k, s.Pos + new V2((i % 2 == 0 ? -1f : 1f) * hw, (i < 2 ? -1f : 1f) * hh)));
            }
            var near = new SpotCells();  // (only corners in the cells next to each other can be that close: a grown map has over a thousand)
            foreach (var c in boxCorners)
                near.Add(c.Value);
            var others = new List<int>();
            for (int i = 0; i < boxCorners.Count; i++)
            {
                near.After(boxCorners[i].Value, i, others);
                foreach (int j in others)
                {
                    if (boxCorners[i].Key == boxCorners[j].Key)
                        continue;
                    V2 a = boxCorners[i].Value, b = boxCorners[j].Value, ab = b - a;
                    if (Math.Abs(ab.X) >= GapMost || Math.Abs(ab.Y) >= GapMost)
                        continue;
                    float gap = ab.Length;
                    if (gap <= 2f * TightClear || gap >= GapMost)
                        continue;
                    V2 m = (a + b) * 0.5f, across = ab.Orthogonal() / gap;
                    pts.Add(m + across * WayPad);
                    pts.Add(m - across * WayPad);
                }
            }
            var keep = new List<V2>();
            var kept = new SpotCells();
            int idx = 0;
            foreach (var p in pts)
            {
                bool tightSpot = idx++ >= first;
                if (p.X < lo.X + 40f || p.Y < lo.Y + 40f || p.X > hi.X - 40f || p.Y > hi.Y - 40f)
                    continue;
                if (InWall(d, p, tightSpot ? TightClear : clear))
                    continue;
                if (kept.Any(p, 1f))  // two walls' padded corners can coincide: twin spots point at each other and trap an enemy standing on them
                    continue;
                keep.Add(p);
                kept.Add(p);
            }
            return keep.ToArray();
        }

        /// Is p within pad (at most SolidGrid.Margin) of one of the plan's solids, those numbered from..to only? A big map asks the walls in p's cell.
        internal static bool InWall(LayoutDef d, V2 p, float pad, int from = 0, int to = int.MaxValue)
        {
            var grid = SolidGrid.For(d);
            if (grid == null)
            {
                for (int i = from; i < d.Solids.Length && i < to; i++)
                    if (Inside(d.Solids[i], p, pad))
                        return true;
                return false;
            }
            foreach (int i in grid.CellAt(p))
                if (i >= from && i < to && Inside(d.Solids[i], p, pad))
                    return true;
            foreach (int i in grid.Edges)
                if (i >= from && i < to && Inside(d.Solids[i], p, pad))
                    return true;
            return false;
        }

        /// Spots filed by square cell, to find those close by without looking at them all.
        sealed class SpotCells
        {
            const float Cell = 50f;  // (at least GapMost: anything nearer is in p's cell or one beside it)
            readonly Dictionary<long, List<int>> cells = new Dictionary<long, List<int>>();
            readonly List<V2> spots = new List<V2>();

            static long Key(int cx, int cy) => ((long)cx << 32) ^ (uint)cy;
            static int At(float v) => (int)Math.Floor(v / Cell);

            public void Add(V2 p)
            {
                long key = Key(At(p.X), At(p.Y));
                List<int> l;
                if (!cells.TryGetValue(key, out l))
                    cells[key] = l = new List<int>();
                l.Add(spots.Count);
                spots.Add(p);
            }

            /// The spots added after number i in p's cell and the eight round it, in the order they were added.
            public void After(V2 p, int i, List<int> into)
            {
                into.Clear();
                int cx = At(p.X), cy = At(p.Y);
                List<int> l;
                for (int y = cy - 1; y <= cy + 1; y++)
                    for (int x = cx - 1; x <= cx + 1; x++)
                        if (cells.TryGetValue(Key(x, y), out l))
                            foreach (int j in l)
                                if (j > i)
                                    into.Add(j);
                into.Sort();
            }

            /// Is there a spot closer to p than `least` (at most Cell)?
            public bool Any(V2 p, float least)
            {
                int cx = At(p.X), cy = At(p.Y);
                List<int> l;
                for (int y = cy - 1; y <= cy + 1; y++)
                    for (int x = cx - 1; x <= cx + 1; x++)
                        if (cells.TryGetValue(Key(x, y), out l))
                            foreach (int j in l)
                                if (spots[j].CloserThan(p, least))
                                    return true;
                return false;
            }
        }

        /// Is p within pad of the solid (inside it, or touching its padded outline)?
        public static bool Inside(Solid s, V2 p, float pad)
        {
            if (s.Round)
                return p.CloserThan(s.Pos, s.R + pad);
            return Math.Abs(p.X - s.Pos.X) < s.HW + pad && Math.Abs(p.Y - s.Pos.Y) < s.HH + pad;
        }

        static List<LayoutDef> Build()
        {
            var open = new LayoutDef { Id = LayoutId.Open, Name = "Open arena", Blurb = "The plain arena.", Solids = new Solid[0], Crates = new LayoutCrate[0], PlayerGates = new EdgeSpan[0], EnemyGates = new EdgeSpan[0], Waypoints = new V2[0] };
            // Default: the bare hub (owner Dec 4). Every plan sits on the 50 px floor grid (RoomTraps.Tile); the hub is 32 x 18 squares.
            var bare = Make(LayoutId.Default, "Default", "The bare hub.", EdgeGates.Open, new List<Solid>(), new List<LayoutCrate>());
            return new List<LayoutDef> { open, bare };
        }
    }
}
