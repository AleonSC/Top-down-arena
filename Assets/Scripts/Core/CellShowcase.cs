using System;
using System.Collections.Generic;

namespace Arena
{
    /// The Cell Editor mode's canvas (`GameMode.CellEditor`, dev builds only; CellEditorMode.cs): a blank floor on the Grid lattice
    /// (`ColMin`..`ColMax`, `RowMin`..`RowMax`; the core's cells are the start pad, kept empty) where the host spawns rooms from the
    /// `Catalog`: every cell layout (plain, then each content set), every piece shape and every hand-made room (RoomDesigns.cs). Only the
    /// spawned rooms have walls (`Canvas`), each opened at every cell's door spot so you walk in and out. The catalog is worked out from
    /// the layout lists alone; a room is known by its `Id` (its cell's or room's name, never a place in a list), which is what goes out.
    public static class CellShowcase
    {
        public const int Gap = 1;          // the catalog page's packing: empty lattice cells between two rooms (and between two shelves)
        public const int RowCells = 20;    // a shelf's width in lattice cells before the next shelf starts
        public const int Left = -9;        // the shelves' first lattice column (the core is columns 0 and 1)
        public const int Top = CoreLayouts.Rows + 1;  // the first shelf's lattice row (the core is rows 0 and 1, then a gap)
        public const int ColMin = -12, ColMax = 12 + CoreLayouts.Cols, RowMin = -9, RowMax = 9 + CoreLayouts.Rows;  // the canvas in lattice cells (max exclusive)

        public enum Group : byte { Layouts, Shapes, Rooms }

        public static readonly string[] GroupNames = { "CELL LAYOUTS", "ROOM SHAPES", "YOUR ROOMS" };

        /// One room: its cells (offsets from its top-left lattice cell X, Y), and a plan per cell (null: rolled as the game would).
        public sealed class Entry
        {
            public string Name = "", Note = "";
            public string Id = "";  // what it is, by name: "cell:Name" (a set: "cell:Name#2"), "shape:L", "room:Name" (a set: "room:Name#1")
            public Group Group;
            public int[][] Cells;
            public CellLayouts.CellPlan?[] Plans;
            public int X, Y, W, H;
            public int Pick = -1;  // its place in the catalog (a spawned room)
            public PieceShape Shape = PieceShape.Mono;  // its piece shape (a hand-made room's or a shape's; a layout: one cell)
            public int Set = -1;   // a SETS room's set shown (-1: a SLOTS room or not a room)

            /// Its box in world px (the lattice cells it spans).
            public float X0 => Expansion.GridX0 + X * Expansion.GridCell;
            public float Y0 => Expansion.GridY0 + Y * Expansion.GridCell;
            public float X1 => X0 + W * Expansion.GridCell;
            public float Y1 => Y0 + H * Expansion.GridCell;
        }

        /// Every room you can spawn, packed in shelves (the Game Mode page draws them so): the cell layouts, then the shapes, then
        /// your rooms, each group starting a new shelf.
        public static List<Entry> Catalog() => Plan();

        /// A copy of catalog entry `e` (number `pick`) with its top-left at lattice cell `x`, `y`.
        public static Entry Place(Entry e, int pick, int x, int y) => new Entry
        {
            Name = e.Name, Note = e.Note, Id = e.Id, Group = e.Group, Cells = e.Cells, Plans = e.Plans, Pick = pick, X = x, Y = y, W = e.W, H = e.H, Shape = e.Shape, Set = e.Set,
        };

        /// The spawned rooms again from the catalog as it is now (after the Cell Editor's edits): each found by its `Id` (its number
        /// may have moved), dropped if it's gone.
        public static List<Entry> Refresh(List<Entry> rooms, List<Entry> cat)
        {
            var list = new List<Entry>();
            foreach (var e in rooms)
            {
                int at = IndexOf(cat, e.Id, e.Pick);
                if (at >= 0 && Expansion.PieceShapeSize(cat[at].Cells)[0] == e.W && Expansion.PieceShapeSize(cat[at].Cells)[1] == e.H)
                    list.Add(Place(cat[at], at, e.X, e.Y));
            }
            return list;
        }

        /// The catalog entry with this id (`hint`: where it was last, tried first), or -1.
        public static int IndexOf(List<Entry> cat, string id, int hint = -1)
        {
            if (hint >= 0 && hint < cat.Count && cat[hint].Id == id)
                return hint;
            return cat.FindIndex(c => c.Id == id);
        }

        /// Whether a room of these cells fits with its top-left at lattice cell `x`, `y`: every cell on the canvas, off the start pad
        /// (the core's cells, from 0,0) and in no other room's cells (`skip`: a room not to count, -1 none). Rooms may touch.
        public static bool Fits(List<Entry> list, int[][] cells, int x, int y, int skip)
        {
            foreach (var c in cells)
            {
                int cx = x + c[0], cy = y + c[1];
                if (cx < ColMin || cx >= ColMax || cy < RowMin || cy >= RowMax || OnPad(cx, cy))
                    return false;
                for (int i = 0; i < list.Count; i++)
                    if (i != skip && HasCell(list[i], cx, cy))
                        return false;
            }
            return true;
        }

        /// Is this lattice cell the start pad's (the core's cells)?
        public static bool OnPad(int cx, int cy) => cx >= 0 && cx < CoreLayouts.Cols && cy >= 0 && cy < CoreLayouts.Rows;

        static bool HasCell(Entry e, int cx, int cy)
        {
            foreach (var q in e.Cells)
                if (e.X + q[0] == cx && e.Y + q[1] == cy)
                    return true;
            return false;
        }

        /// The lattice cell holding a world point.
        public static void LatticeAt(V2 p, out int cx, out int cy)
        {
            cx = (int)Math.Floor((p.X - Expansion.GridX0) / Expansion.GridCell);
            cy = (int)Math.Floor((p.Y - Expansion.GridY0) / Expansion.GridCell);
        }

        /// The room one of whose cells holds this point, or -1 (an L's empty corner isn't the room's).
        public static int CellAt(List<Entry> list, V2 p)
        {
            LatticeAt(p, out int cx, out int cy);
            for (int i = 0; i < list.Count; i++)
                if (HasCell(list[i], cx, cy))
                    return i;
            return -1;
        }

        /// Every room on the catalog, placed: the cell layouts, then the shapes, then your rooms, each group starting a new shelf.
        static List<Entry> Plan()
        {
            var list = new List<Entry>();
            var one = new[] { new[] { 0, 0 } };
            for (int i = 0; i < CellLayouts.All.Length; i++)
            {
                var l = CellLayouts.All[i];
                list.Add(new Entry { Group = Group.Layouts, Name = l.Name, Id = "cell:" + l.Name, Note = "layout " + (i + 1), Cells = one, Plans = new CellLayouts.CellPlan?[] { new CellLayouts.CellPlan { Layout = i } } });
                var sets = l.Sets ?? new CellSet[0];
                for (int s = 0; s < sets.Length; s++)
                    list.Add(new Entry { Group = Group.Layouts, Name = l.Name, Id = "cell:" + l.Name + "#" + (s + 1), Note = sets[s].Tag + " set", Cells = one, Plans = new CellLayouts.CellPlan?[] { new CellLayouts.CellPlan { Layout = i, Set = s + 1 } } });
            }
            foreach (PieceShape s in Enum.GetValues(typeof(PieceShape)))
            {
                var cells = Expansion.PieceShapeBase(s);
                list.Add(new Entry { Group = Group.Shapes, Shape = s, Name = Expansion.PieceShapeName(s), Id = "shape:" + s, Note = cells.Length + (cells.Length == 1 ? " cell, rolled" : " cells, rolled"), Cells = cells, Plans = new CellLayouts.CellPlan?[cells.Length] });
            }
            foreach (var d in RoomDesigns.All)
            {
                if (d == null)
                    continue;
                var cells = Expansion.PieceShapeBase(d.Shape);
                if (d.Sets)
                {
                    for (int k = 0; k < d.SetList.Count; k++)
                        list.Add(new Entry { Group = Group.Rooms, Shape = d.Shape, Set = k, Name = d.Name, Id = "room:" + d.Name + "#" + (k + 1), Note = "set " + (k + 1) + (d.Live ? "" : " · draft"), Cells = cells, Plans = PlansOf(d.SetList[k].Cells, cells.Length) });
                    continue;
                }
                var firsts = new List<RoomPick>();
                foreach (var slot in d.Slots)
                    firsts.Add(slot.Count > 0 ? slot[0] : new RoomPick(""));
                list.Add(new Entry { Group = Group.Rooms, Shape = d.Shape, Name = d.Name, Id = "room:" + d.Name, Note = "each slot's first cell" + (d.Live ? "" : " · draft"), Cells = cells, Plans = PlansOf(firsts, cells.Length) });
            }
            Pack(list);
            return list;
        }

        /// A hand-made room's picks as drawn (no turn: Any is 0); a slot with no cell rolls.
        static CellLayouts.CellPlan?[] PlansOf(IList<RoomPick> picks, int n)
        {
            var plans = new CellLayouts.CellPlan?[n];
            for (int i = 0; i < n && i < picks.Count; i++)
            {
                int at = string.IsNullOrEmpty(picks[i].Cell) ? -1 : CellLayouts.IndexOf(picks[i].Cell);
                if (at >= 0)
                    plans[i] = new CellLayouts.CellPlan { Layout = at, Rot = picks[i].Rot == RoomPick.Any ? 0 : picks[i].Rot & 3 };
            }
            return plans;
        }

        /// Shelves: left to right from `Left`, `Gap` cells apart, a new shelf below once `RowCells` is full or a group starts.
        static void Pack(List<Entry> list)
        {
            int x = Left, y = Top, shelf = 0;
            Group? last = null;
            foreach (var e in list)
            {
                var size = Expansion.PieceShapeSize(e.Cells);
                e.W = size[0];
                e.H = size[1];
                bool newGroup = last.HasValue && last.Value != e.Group;
                if (x > Left && (newGroup || x + e.W > Left + RowCells))
                {
                    x = Left;
                    y += shelf + Gap + (newGroup ? Gap : 0);  // (a group starts a gap further down: room for its heading)
                    shelf = 0;
                }
                e.X = x;
                e.Y = y;
                x += e.W + Gap;
                shelf = Math.Max(shelf, e.H);
                last = e.Group;
            }
        }

        /// The rooms for the whole canvas (no core rooms: the hub's box is the start pad, its walls taken away by `Canvas`).
        public static List<ExpansionRoom> Rooms(List<Entry> list)
        {
            var rooms = new List<ExpansionRoom>();
            foreach (var e in list)
                rooms.AddRange(Expansion.LooseShapeRooms(e.Cells, Expansion.GridX0 + e.X * Expansion.GridCell, Expansion.GridY0 + e.Y * Expansion.GridCell, rooms.Count));
            return rooms;
        }

        /// Fix every entry's planned cells (`CellLayouts.ForcePlan`); the rest roll as in a run.
        public static void Force(List<Entry> list)
        {
            foreach (var e in list)
                for (int i = 0; i < e.Cells.Length; i++)
                    if (e.Plans[i].HasValue)
                        CellLayouts.ForcePlan(e.X + e.Cells[i][0], e.Y + e.Cells[i][1], e.Plans[i].Value);
        }

        /// The canvas made of a built world: the floor the whole canvas wide, only the walls along a spawned room's cells (the hub's
        /// own go), each opened at every cell's door spot (`OpenWalls`).
        public static void Canvas(World w, List<Entry> rooms)
        {
            float cell = Expansion.GridCell;
            w.Min = new V2(Expansion.GridX0 + ColMin * cell, Expansion.GridY0 + RowMin * cell);
            w.Max = new V2(Expansion.GridX0 + ColMax * cell, Expansion.GridY0 + RowMax * cell);
            var keep = new List<WallSpan>();
            foreach (var s in w.Spans)
            {
                // the parts of the span along a room's cell side (a wall of the hub's box, or past a room's end, is no wall here)
                var parts = new List<float[]>();
                foreach (var e in rooms)
                    foreach (var q in e.Cells)
                    {
                        float x0 = e.X0 + q[0] * cell, y0 = e.Y0 + q[1] * cell;
                        float line0 = s.Vertical ? x0 : y0, along0 = s.Vertical ? y0 : x0;
                        if (Math.Abs(s.At - line0) > 1f && Math.Abs(s.At - (line0 + cell)) > 1f)
                            continue;
                        float a = Math.Max(s.From, along0), b = Math.Min(s.Till, along0 + cell);
                        if (b > a + 1f)
                            parts.Add(new[] { a, b });
                    }
                parts.Sort((p, q) => p[0].CompareTo(q[0]));
                for (int k = 0; k < parts.Count; k++)
                {
                    float a = parts[k][0], b = parts[k][1];
                    while (k + 1 < parts.Count && parts[k + 1][0] <= b + 1f)
                        b = Math.Max(b, parts[++k][1]);
                    keep.Add(new WallSpan(s.Vertical, s.At, a, b));
                }
            }
            w.Spans = keep.ToArray();
            OpenWalls(w);
        }

        /// The entry whose box holds this point, or -1.
        public static int At(List<Entry> list, V2 p)
        {
            for (int i = 0; i < list.Count; i++)
                if (p.X >= list[i].X0 && p.X <= list[i].X1 && p.Y >= list[i].Y0 && p.Y <= list[i].Y1)
                    return i;
            return -1;
        }

        /// Every wall span of the world cut open at each lattice cell's door spot along it (`Arena.Rooms.DoorW` wide, at the cell's middle,
        /// where a door between two cells would go), so each room opens onto the floor round it.
        public static void OpenWalls(World w)
        {
            const float half = Arena.Rooms.DoorW / 2f, cell = Expansion.GridCell;
            var spans = new List<WallSpan>();
            foreach (var s in w.Spans)
            {
                float origin = s.Vertical ? Expansion.GridY0 : Expansion.GridX0;
                float a = s.From;
                int k = (int)Math.Floor((s.From - origin) / cell);
                for (; ; k++)
                {
                    float mid = origin + k * cell + cell / 2f;
                    if (mid + half > s.Till)
                        break;
                    if (mid - half < s.From)
                        continue;
                    if (mid - half > a)
                        spans.Add(new WallSpan(s.Vertical, s.At, a, mid - half));
                    a = mid + half;
                }
                if (s.Till > a)
                    spans.Add(new WallSpan(s.Vertical, s.At, a, s.Till));
            }
            w.Spans = spans.ToArray();
        }
    }

    public static partial class Expansion
    {
        /// A piece's rooms placed anywhere on the lattice, with no checks (the Cell Editor mode's map, CellShowcase.cs): its boxes as
        /// `FromTiles` cuts them, the first a free room hanging off the hub, the rest joined open to the one they were reached from.
        /// `count` is how many rooms are listed before it.
        public static List<ExpansionRoom> LooseShapeRooms(int[][] cells, int x, int y, int count)
        {
            var inside = PieceShapeMask(cells);
            var byRows = Slabs(inside, true);
            var byCols = Slabs(inside, false);
            var boxes = byCols.Count < byRows.Count ? byCols : byRows;
            var pieces = new List<int[]>();
            foreach (var t in boxes)
                pieces.Add(new[] { x + t[0] * Step, y + t[1] * Step, t[2] * Step, t[3] * Step });
            var order = new List<int> { 0 };
            var from = new Dictionary<int, int> { { 0, -1 } };
            for (int k = 0; k < order.Count; k++)
            {
                int[] q = pieces[order[k]];
                for (int o = 0; o < pieces.Count; o++)
                {
                    if (from.ContainsKey(o))
                        continue;
                    int[] r = pieces[o];
                    if (SharedRun(q[0], q[1], q[0] + q[2], q[1] + q[3], r[0], r[1], r[0] + r[2], r[1] + r[3]) > 0)
                    {
                        from[o] = order[k];
                        order.Add(o);
                    }
                }
            }
            var made = new List<ExpansionRoom>();
            for (int k = 0; k < order.Count; k++)
            {
                int[] q = pieces[order[k]];
                made.Add(new ExpansionRoom
                {
                    Parent = k == 0 ? 0 : count + 1 + order.IndexOf(from[order[k]]),
                    X = q[0], Y = q[1], W = q[2], H = q[3],
                    Kind = RoomKind.Combat,
                    Piece = k == 0 ? (byte)0 : (byte)Math.Min(255, PieceBase + k),
                });
            }
            return made;
        }
    }
}
