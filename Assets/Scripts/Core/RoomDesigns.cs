using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace Arena
{
    /// One cell a hand-made room's slot can take: a cell layout by name, its weight in the slot's pool (SLOTS) and its turn in the
    /// room as drawn (0-3 quarter turns clockwise, or Any: rolled).
    public struct RoomPick
    {
        public const int Any = -1;
        public string Cell;
        public int Weight, Rot;
        public RoomPick(string cell, int weight = 1, int rot = Any) { Cell = cell; Weight = weight; Rot = rot; }
    }

    /// One set of a room that rolls BY SETS: a cell for every slot, kept together, and the set's weight.
    public sealed class RoomSet
    {
        public int Weight = 1;
        public List<RoomPick> Cells = new List<RoomPick>();
    }

    /// A hand-made room (Docs/CellDesigner.md, owner Dec 3): a piece shape whose slots (the shape's cells as drawn, A to D:
    /// `Expansion.PieceShapeBase`) take cells you picked. SLOTS: each slot rolls its own cell from its pool; SETS: one whole set
    /// rolls. TURNS: the room may come out turned or mirrored (else only where the piece lies as drawn). A draft never rolls.
    public sealed class RoomDesign
    {
        public string Name = "";
        public PieceShape Shape;
        public bool Sets, Turns, Live;
        public int Weight = 1;
        public List<List<RoomPick>> Slots = new List<List<RoomPick>>();
        public List<RoomSet> SetList = new List<RoomSet>();

        public int SlotCount => Expansion.PieceShapeCells(Shape);

        /// A new room of this shape: every slot empty, one empty set.
        public static RoomDesign New(string name, PieceShape shape)
        {
            var d = new RoomDesign { Name = name, Shape = shape, Turns = true };
            d.Fit();
            return d;
        }

        /// As many slots, and cells in every set, as the shape has (a slot with no cell yet is an empty pool; a set's missing cell a blank name).
        public void Fit()
        {
            while (Slots.Count < SlotCount) Slots.Add(new List<RoomPick>());
            while (Slots.Count > SlotCount) Slots.RemoveAt(Slots.Count - 1);
            if (SetList.Count == 0) SetList.Add(new RoomSet());
            foreach (var s in SetList)
            {
                while (s.Cells.Count < SlotCount) s.Cells.Add(new RoomPick("", 1, 0));
                while (s.Cells.Count > SlotCount) s.Cells.RemoveAt(s.Cells.Count - 1);
            }
        }

        public RoomDesign Clone()
        {
            var d = new RoomDesign { Name = Name, Shape = Shape, Sets = Sets, Turns = Turns, Live = Live, Weight = Weight };
            foreach (var s in Slots) d.Slots.Add(new List<RoomPick>(s));
            foreach (var s in SetList) d.SetList.Add(new RoomSet { Weight = s.Weight, Cells = new List<RoomPick>(s.Cells) });
            return d;
        }
    }

    /// The hand-made rooms and how they take over from the old roll: each shape's YOURS share (0-100: how often a piece of that
    /// shape is one of your LIVE rooms instead of the old roll) and the cells kept out of the old roll (in your rooms only).
    /// From the code (RoomDesignsGenerated.Data), or RoomDesigns.txt when the Cell Editor saved one; seeded rolls only, no wire data.
    public static class RoomDesigns
    {
        public const string FileName = "RoomDesigns.txt";
        public const int Shapes = 9;

        public static List<RoomDesign> All = new List<RoomDesign>();
        public static int[] Share = new int[Shapes];
        public static HashSet<string> NoRoll = new HashSet<string>();

        static RoomDesigns() { Parse(RoomDesignsGenerated.Data.Replace("\\t", "\t").Replace("\\n", "\n")); }

        public static string SlotName(int i) => ((char)('A' + i)).ToString();

        // --- The roll -----------------------------------------------------------------------------------------------

        /// One way a shape's slots land on a piece's cells: mirrored first (left to right), then turned clockwise; Cells[i] is slot i's cell offset.
        public struct Fit { public PieceShape Shape; public bool Mirror; public int Turn; public int[][] Cells; }

        static int[][] Place(int[][] cells, bool mirror, int turn)
        {
            var r = new int[cells.Length][];
            int mx = int.MaxValue, my = int.MaxValue;
            for (int i = 0; i < cells.Length; i++)
            {
                int x = mirror ? -cells[i][0] : cells[i][0], y = cells[i][1];
                for (int t = 0; t < turn; t++) { int nx = -y; y = x; x = nx; }
                r[i] = new[] { x, y };
                mx = Math.Min(mx, x); my = Math.Min(my, y);
            }
            foreach (var c in r) { c[0] -= mx; c[1] -= my; }
            return r;
        }

        static string KeyOf(IEnumerable<int[]> cells)
        {
            var l = new List<string>();
            foreach (var c in cells) l.Add(c[0] + "," + c[1]);
            l.Sort(StringComparer.Ordinal);
            return string.Join(";", l);
        }

        /// Every shape, mirror and turn that makes exactly these lattice cells (offsets from their corner), the plain one first.
        public static List<Fit> FitsOf(IList<int[]> cells)
        {
            var fits = new List<Fit>();
            if (cells.Count == 0 || cells.Count > 4)
                return fits;
            int mx = int.MaxValue, my = int.MaxValue;
            foreach (var c in cells) { mx = Math.Min(mx, c[0]); my = Math.Min(my, c[1]); }
            var rel = new List<int[]>();
            foreach (var c in cells) rel.Add(new[] { c[0] - mx, c[1] - my });
            string want = KeyOf(rel);
            for (int s = 0; s < Shapes; s++)
            {
                var shape = (PieceShape)s;
                if (Expansion.PieceShapeCells(shape) != cells.Count)
                    continue;
                var b = Expansion.PieceShapeBase(shape);
                for (int m = 0; m < 2; m++)
                    for (int t = 0; t < 4; t++)
                    {
                        var at = Place(b, m == 1, t);
                        if (KeyOf(at) == want)
                            fits.Add(new Fit { Shape = shape, Mirror = m == 1, Turn = t, Cells = at });
                    }
            }
            return fits;
        }

        /// Can this room be rolled (LIVE, and every slot has a cell to give)?
        public static bool Usable(RoomDesign d) => d.Live && Problems(d).Count == 0;

        /// A piece's cells ({cx, cy} on the lattice) as one of your rooms, or null for the old roll: its shape's YOURS share decides, then a
        /// LIVE room of that shape by weight (an AS DRAWN one only where the piece lies as drawn), then its cells; seeded from the piece's place.
        public static Dictionary<long, CellLayouts.CellPlan> Roll(IList<int[]> cells)
        {
            var fits = FitsOf(cells);
            if (fits.Count == 0)
                return null;
            var shape = fits[0].Shape;
            int mx = int.MaxValue, my = int.MaxValue;
            foreach (var c in cells) { mx = Math.Min(mx, c[0]); my = Math.Min(my, c[1]); }
            var rng = new DetRandom(mx * 40503 ^ my * 2654435 ^ (int)shape * 977 ^ 0x52d3a1);
            if (rng.Int(100) >= Share[(int)shape])
                return null;
            var pool = new List<RoomDesign>();
            int total = 0;
            foreach (var d in All)
                if (d.Shape == shape && d.Weight > 0 && Usable(d) && (d.Turns || fits.Exists(f => !f.Mirror && f.Turn == 0)))
                {
                    pool.Add(d);
                    total += d.Weight;
                }
            if (total == 0)
                return null;
            int at = rng.Int(total);
            var room = pool[0];
            foreach (var d in pool)
            {
                if (at < d.Weight) { room = d; break; }
                at -= d.Weight;
            }
            var ways = room.Turns ? fits : fits.FindAll(f => !f.Mirror && f.Turn == 0);
            var fit = ways[rng.Int(ways.Count)];
            return Build(room, fit, mx, my, rng);
        }

        /// The room's cells with this fit at lattice corner (x, y): each slot's cell, turned by its own turn and the room's.
        public static Dictionary<long, CellLayouts.CellPlan> Build(RoomDesign d, Fit fit, int x, int y, DetRandom rng)
        {
            var picks = PickCells(d, rng);
            var plans = new Dictionary<long, CellLayouts.CellPlan>();
            for (int i = 0; i < fit.Cells.Length && i < picks.Count; i++)
                plans[CellLayouts.CellKey(x + fit.Cells[i][0], y + fit.Cells[i][1])] = PlanOf(picks[i], fit, rng);
            return plans;
        }

        /// A slot's pick in the room as drawn, placed by the fit: the room's mirror then turn on top of the cell's own turn.
        static CellLayouts.CellPlan PlanOf(RoomPick p, Fit fit, DetRandom rng)
        {
            int r = p.Rot == RoomPick.Any ? rng.Int(4) : p.Rot & 3;
            return new CellLayouts.CellPlan { Layout = Math.Max(0, CellLayouts.IndexOf(p.Cell)), Mirror = fit.Mirror, Rot = (fit.Mirror ? fit.Turn - r : fit.Turn + r) & 3 };
        }

        /// One cell per slot: a set by weight (SETS), or each slot's pool by weight (SLOTS).
        public static List<RoomPick> PickCells(RoomDesign d, DetRandom rng)
        {
            var r = new List<RoomPick>();
            if (d.Sets)
            {
                var sets = d.SetList.FindAll(s => s.Weight > 0 && SetOk(s));
                if (sets.Count == 0)
                    return r;
                int total = 0;
                foreach (var s in sets) total += s.Weight;
                int at = rng.Int(total);
                foreach (var s in sets)
                {
                    if (at < s.Weight) return new List<RoomPick>(s.Cells);
                    at -= s.Weight;
                }
                return new List<RoomPick>(sets[0].Cells);
            }
            foreach (var slot in d.Slots)
            {
                var ok = slot.FindAll(p => p.Weight > 0 && CellLayouts.IndexOf(p.Cell) >= 0);
                int total = 0;
                foreach (var p in ok) total += p.Weight;
                int at = rng.Int(Math.Max(1, total));
                var pick = ok.Count > 0 ? ok[0] : new RoomPick("", 1, 0);
                foreach (var p in ok)
                {
                    if (at < p.Weight) { pick = p; break; }
                    at -= p.Weight;
                }
                r.Add(pick);
            }
            return r;
        }

        static bool SetOk(RoomSet s) => s.Cells.TrueForAll(p => CellLayouts.IndexOf(p.Cell) >= 0);

        /// What stops a room rolling: an empty slot, a set with a gap, a cell that isn't there.
        public static List<string> Problems(RoomDesign d)
        {
            var list = new List<string>();
            if (d.Slots.Count != d.SlotCount)
                list.Add("the slots don't match the shape");
            if (d.Sets)
            {
                if (!d.SetList.Exists(s => s.Weight > 0))
                    list.Add("no set to roll");
                for (int i = 0; i < d.SetList.Count; i++)
                    if (d.SetList[i].Cells.Count != d.SlotCount || !SetOk(d.SetList[i]))
                        list.Add("set " + (i + 1) + " has a slot with no cell");
            }
            else
                for (int i = 0; i < d.Slots.Count; i++)
                    if (!d.Slots[i].Exists(p => p.Weight > 0 && CellLayouts.IndexOf(p.Cell) >= 0))
                        list.Add("slot " + SlotName(i) + " has no cell");
            return list;
        }

        /// Is this layout kept out of the old roll (in your rooms only)?
        public static bool OutOfRoll(int layout) => NoRoll.Count > 0 && layout >= 0 && layout < CellLayouts.All.Length && NoRoll.Contains(CellLayouts.All[layout].Name);

        /// How much of the grid's rooms are yours: the shapes' YOURS shares (a shape with no LIVE room counts 0), averaged.
        public static int HandMadeShare()
        {
            int sum = 0;
            for (int s = 0; s < Shapes; s++)
                if (All.Exists(d => (int)d.Shape == s && Usable(d)))
                    sum += Share[s];
            return sum / Shapes;
        }

        /// Where a cell is used: "room · slot A, C" for every room it's in.
        public static List<string> UsedIn(string cell)
        {
            var r = new List<string>();
            foreach (var d in All)
            {
                var slots = new List<string>();
                for (int i = 0; i < d.SlotCount; i++)
                {
                    bool hit = d.Sets ? d.SetList.Exists(s => i < s.Cells.Count && s.Cells[i].Cell == cell) : i < d.Slots.Count && d.Slots[i].Exists(p => p.Cell == cell);
                    if (hit) slots.Add(SlotName(i));
                }
                if (slots.Count > 0)
                    r.Add(d.Name + " · slot " + string.Join(", ", slots.ToArray()));
            }
            return r;
        }

        // --- Text -----------------------------------------------------------------------------------------------------
        // One line per thing, tab separated:
        //   share  <9 numbers, comma separated, in PieceShape order>
        //   noroll <cell;cell;...>
        //   room   <name> <shape> slots|sets turns|drawn live|draft <weight> <body>
        // SLOTS body: slots split by '|', each a pool of cell@weight@turn split by ';' (turn * = any).
        // SETS body: sets split by '|', each weight;cell@turn;cell@turn...

        static string Rot(int r) => r == RoomPick.Any ? "*" : r.ToString();
        static int RotOf(string s) => s == "*" ? RoomPick.Any : int.TryParse(s, out int v) ? v & 3 : 0;
        static int Num(string s, int or) => int.TryParse(s, out int v) ? v : or;
        static string Clean(string s) => s.Replace("\t", " ").Replace("|", "/").Replace(";", ",").Replace("@", "a").Replace("\n", " ");

        public static string Line(RoomDesign d)
        {
            var body = new StringBuilder();
            if (d.Sets)
                for (int i = 0; i < d.SetList.Count; i++)
                {
                    if (i > 0) body.Append('|');
                    body.Append(d.SetList[i].Weight);
                    foreach (var p in d.SetList[i].Cells)
                        body.Append(';').Append(Clean(p.Cell)).Append('@').Append(Rot(p.Rot));
                }
            else
                for (int i = 0; i < d.Slots.Count; i++)
                {
                    if (i > 0) body.Append('|');
                    for (int j = 0; j < d.Slots[i].Count; j++)
                    {
                        var p = d.Slots[i][j];
                        if (j > 0) body.Append(';');
                        body.Append(Clean(p.Cell)).Append('@').Append(p.Weight).Append('@').Append(Rot(p.Rot));
                    }
                }
            return "room\t" + Clean(d.Name) + "\t" + d.Shape + "\t" + (d.Sets ? "sets" : "slots") + "\t" + (d.Turns ? "turns" : "drawn") + "\t"
                + (d.Live ? "live" : "draft") + "\t" + d.Weight + "\t" + body;
        }

        public static RoomDesign ParseRoom(string line)
        {
            var f = line.Split('\t');
            if (f.Length < 8 || f[0] != "room")
                return null;
            PieceShape shape;
            try { shape = (PieceShape)Enum.Parse(typeof(PieceShape), f[2]); }
            catch (ArgumentException) { return null; }
            var d = new RoomDesign { Name = f[1], Shape = shape, Sets = f[3] == "sets", Turns = f[4] == "turns", Live = f[5] == "live", Weight = Num(f[6], 1) };
            d.SetList.Clear();
            var parts = f[7].Length > 0 ? f[7].Split('|') : new string[0];
            if (d.Sets)
                foreach (var part in parts)
                {
                    var bits = part.Split(';');
                    var s = new RoomSet { Weight = Num(bits[0], 1) };
                    for (int i = 1; i < bits.Length; i++)
                    {
                        var c = bits[i].Split('@');
                        s.Cells.Add(new RoomPick(c[0], 1, c.Length > 1 ? RotOf(c[1]) : 0));
                    }
                    d.SetList.Add(s);
                }
            else
                foreach (var part in parts)
                {
                    var pool = new List<RoomPick>();
                    foreach (var bit in part.Split(';'))
                    {
                        if (bit.Length == 0) continue;
                        var c = bit.Split('@');
                        pool.Add(new RoomPick(c[0], c.Length > 1 ? Num(c[1], 1) : 1, c.Length > 2 ? RotOf(c[2]) : RoomPick.Any));
                    }
                    d.Slots.Add(pool);
                }
            d.Fit();
            return d;
        }

        public static string Text()
        {
            var sb = new StringBuilder();
            var share = new string[Shapes];
            for (int i = 0; i < Shapes; i++) share[i] = Share[i].ToString();
            sb.Append("share\t").Append(string.Join(",", share)).Append('\n');
            var nr = new List<string>(NoRoll);
            nr.Sort(StringComparer.Ordinal);
            sb.Append("noroll\t").Append(string.Join(";", nr.ToArray())).Append('\n');
            foreach (var d in All)
                sb.Append(Line(d)).Append('\n');
            return sb.ToString();
        }

        /// Replace everything with this text (`Text`'s lines; a line it can't read is skipped).
        public static void Parse(string text)
        {
            All = new List<RoomDesign>();
            Share = new int[Shapes];
            NoRoll = new HashSet<string>();
            foreach (var raw in text.Split('\n'))
            {
                string ln = raw.TrimEnd('\r');
                var f = ln.Split('\t');
                if (f[0] == "share" && f.Length > 1)
                {
                    var v = f[1].Split(',');
                    for (int i = 0; i < Shapes && i < v.Length; i++) Share[i] = Math.Max(0, Math.Min(100, Num(v[i], 0)));
                }
                else if (f[0] == "noroll" && f.Length > 1)
                {
                    foreach (var n in f[1].Split(';'))
                        if (n.Length > 0) NoRoll.Add(n);
                }
                else if (f[0] == "room")
                {
                    var d = ParseRoom(ln);
                    if (d != null) All.Add(d);
                }
            }
        }

        /// The code's rooms as `Data` holds them (a SAVE in the Unity editor writes `Text` there: LayoutFold.Rooms).
        public static string Escaped(string text) => text.Replace("\\", "\\\\").Replace("\"", "\\\"").Replace("\t", "\\t").Replace("\n", "\\n");

        public static void Load(string path)
        {
            if (File.Exists(path))
                Parse(File.ReadAllText(path));
        }

        public static void Save(string path) => SaveStore.SafeWrite(path, Text());

        /// Back to the code's rooms.
        public static void Reset() => Parse(RoomDesignsGenerated.Data.Replace("\\t", "\t").Replace("\\n", "\n"));
    }
}
