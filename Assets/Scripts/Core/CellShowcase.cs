using System;
using System.Collections.Generic;

namespace Arena
{
    /// The Cell Editor mode's map (`GameMode.CellEditor`, dev builds only; CellEditorMode.cs): every cell layout (plain, then each of its
    /// variants and content sets), every piece shape and every hand-made room (RoomDesigns.cs), laid out on the Grid lattice below
    /// the core in shelves, `Gap` empty cells between any two so each stands apart on the open floor. Each room's outer walls open at
    /// every cell's door spot (`OpenWalls`), so you walk out of one and into the next. Worked out from the layout lists alone, so every
    /// machine builds the same map.
    public static class CellShowcase
    {
        public const int Gap = 1;          // empty lattice cells between two rooms (and between two shelves)
        public const int RowCells = 20;    // a shelf's width in lattice cells before the next shelf starts
        public const int Left = -9;        // the shelves' first lattice column (the core is columns 0 and 1)
        public const int Top = 2;          // the first shelf's lattice row (the core is row 0, row 1 the gap under it)

        public enum Group : byte { Layouts, Shapes, Rooms }

        public static readonly string[] GroupNames = { "CELL LAYOUTS", "ROOM SHAPES", "YOUR ROOMS" };

        /// One room on the map: its cells (offsets from its top-left lattice cell X, Y), and a plan per cell (null: rolled as the game would).
        public sealed class Entry
        {
            public string Name = "", Note = "";
            public Group Group;
            public int[][] Cells;
            public CellLayouts.CellPlan?[] Plans;
            public int X, Y, W, H;

            /// Its box in world px (the lattice cells it spans).
            public float X0 => Expansion.GridX0 + X * Expansion.GridCell;
            public float Y0 => Expansion.GridY0 + Y * Expansion.GridCell;
            public float X1 => X0 + W * Expansion.GridCell;
            public float Y1 => Y0 + H * Expansion.GridCell;
        }

        /// Every room on the map, placed: the cell layouts, then the shapes, then your rooms, each group starting a new shelf.
        public static List<Entry> Plan()
        {
            var list = new List<Entry>();
            var one = new[] { new[] { 0, 0 } };
            for (int i = 0; i < CellLayouts.All.Length; i++)
            {
                var l = CellLayouts.All[i];
                list.Add(new Entry { Group = Group.Layouts, Name = l.Name, Note = "layout " + (i + 1), Cells = one, Plans = new CellLayouts.CellPlan?[] { new CellLayouts.CellPlan { Layout = i } } });
                var vs = CellLayouts.VariantsOf(i);
                for (int v = 0; v < vs.Length; v++)
                    list.Add(new Entry { Group = Group.Layouts, Name = vs[v].Name, Note = l.Name + " variant", Cells = one, Plans = new CellLayouts.CellPlan?[] { new CellLayouts.CellPlan { Layout = i, Variant = v + 1 } } });
                var sets = l.Sets ?? new CellSet[0];
                for (int s = 0; s < sets.Length; s++)
                    list.Add(new Entry { Group = Group.Layouts, Name = l.Name, Note = sets[s].Tag + " set", Cells = one, Plans = new CellLayouts.CellPlan?[] { new CellLayouts.CellPlan { Layout = i, Set = s + 1 } } });
            }
            foreach (PieceShape s in Enum.GetValues(typeof(PieceShape)))
            {
                var cells = Expansion.PieceShapeBase(s);
                list.Add(new Entry { Group = Group.Shapes, Name = Expansion.PieceShapeName(s), Note = cells.Length + (cells.Length == 1 ? " cell, rolled" : " cells, rolled"), Cells = cells, Plans = new CellLayouts.CellPlan?[cells.Length] });
            }
            foreach (var d in RoomDesigns.All)
            {
                if (d == null)
                    continue;
                var cells = Expansion.PieceShapeBase(d.Shape);
                if (d.Sets)
                {
                    for (int k = 0; k < d.SetList.Count; k++)
                        list.Add(new Entry { Group = Group.Rooms, Name = d.Name, Note = "set " + (k + 1) + (d.Live ? "" : " · draft"), Cells = cells, Plans = PlansOf(d.SetList[k].Cells, cells.Length) });
                    continue;
                }
                var firsts = new List<RoomPick>();
                foreach (var slot in d.Slots)
                    firsts.Add(slot.Count > 0 ? slot[0] : new RoomPick(""));
                list.Add(new Entry { Group = Group.Rooms, Name = d.Name, Note = "each slot's first cell" + (d.Live ? "" : " · draft"), Cells = cells, Plans = PlansOf(firsts, cells.Length) });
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

        /// The rooms for the whole map (the core first), added after `built` (normally empty).
        public static List<ExpansionRoom> Rooms(List<Entry> list)
        {
            var rooms = new List<ExpansionRoom>(Expansion.GridCore());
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
