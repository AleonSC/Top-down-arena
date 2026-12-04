using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace Arena
{
    /// The core's floor plans (`CoreLayouts`) edited in the game with the Cell Editor's GRID CORE tab. An edit replaces a layout's `Pieces` (the whole room since Dec 2; a file
    /// without the `Whole` line holds older quarter or half edits, unfolded as they load) and lives in CoreLayoutEdits.txt until the Cell Editor's SAVE in the Unity editor (`LayoutFold`) writes it into CoreLayouts.cs. One line per layout: name, then its pieces
    /// ({kind,x,y,w,h} wall, {1,x,y,r} pillar, {2,x,y} crate, {3,x,y} heavy crate; comma separated, pieces separated by ;), tab separated.
    public static class CoreLayoutEdits
    {
        public const string FileName = "CoreLayoutEdits.txt";
        /// The header line that marks a file of whole-room edits (Dec 2); a file without it is unfolded (`CoreLayouts.Unfold`).
        public const string Whole = "#! whole rooms";

        static int[][][] original;

        static int[][] Copy(int[][] a)
        {
            var c = new int[a.Length][];
            for (int i = 0; i < a.Length; i++)
                c[i] = (int[])a[i].Clone();
            return c;
        }

        static void Snapshot()
        {
            if (original != null)
                return;
            original = new int[CoreLayouts.All.Length][][];
            for (int i = 0; i < original.Length; i++)
                original[i] = Copy(CoreLayouts.All[i].Pieces);
        }

        public static int[][] CopyOf(int[][] pieces) => Copy(pieces);

        /// The layout's pieces as the code has them (a copy).
        public static int[][] Original(int index)
        {
            Snapshot();
            return Copy(original[index]);
        }

        public static string Line(string name, int[][] pieces)
        {
            var parts = new List<string>();
            foreach (var p in pieces)
                parts.Add(string.Join(",", Array.ConvertAll(p, v => v.ToString())));
            return name + "\t" + string.Join(";", parts);
        }

        public static bool IsEdited(int index)
        {
            Snapshot();
            return Line("", CoreLayouts.All[index].Pieces) != Line("", original[index]);
        }

        public static void Set(int index, int[][] pieces)
        {
            Snapshot();
            CoreLayouts.All[index].Pieces = Copy(pieces);
        }

        /// SAVE wrote these plans into the code (LayoutFold): the code has them as they are now (a later revert is saved too).
        public static void Folded(IEnumerable<string> names)
        {
            Snapshot();
            foreach (var n in names)
            {
                int i = Array.FindIndex(CoreLayouts.All, l => l.Name == n);
                if (i >= 0)
                    original[i] = Copy(CoreLayouts.All[i].Pieces);
            }
        }

        public static void Revert(int index)
        {
            Snapshot();
            Set(index, original[index]);
        }

        static bool Hits(int[] b, int[] d) => b[0] < d[2] && b[2] > d[0] && b[1] < d[3] && b[3] > d[1];

        static int[] BoxOf(int[] p) => CoreLayouts.BoxOf(p);

        /// Every door spot's lane in the core's frame: x0, y0, x1, y1.
        public static List<int[]> DoorLanes()
        {
            const int W = CoreLayouts.W, H = CoreLayouts.H;
            var doors = new List<int[]>();
            for (int x = W / 4; x < W; x += W / 2)  // (a door spot in the middle of each cell along a wall: two cells across, one down)
            {
                doors.Add(new[] { x - CoreLayouts.LaneHalf, 0, x + CoreLayouts.LaneHalf, CoreLayouts.LaneDeep });
                doors.Add(new[] { x - CoreLayouts.LaneHalf, H - CoreLayouts.LaneDeep, x + CoreLayouts.LaneHalf, H });
            }
            for (int y = H / 2; y < H; y += H)
            {
                doors.Add(new[] { 0, y - CoreLayouts.LaneHalf, CoreLayouts.LaneDeep, y + CoreLayouts.LaneHalf });
                doors.Add(new[] { W - CoreLayouts.LaneDeep, y - CoreLayouts.LaneHalf, W, y + CoreLayouts.LaneHalf });
            }
            return doors;
        }

        /// What breaks the core rules (the `corelayouts` test also checks): empty = fine. Counts pieces over the whole core.
        public static List<string> Problems(CoreLayout l, int[][] pieces)
        {
            const int W = CoreLayouts.W, H = CoreLayouts.H;
            var old = l.Pieces;
            l.Pieces = pieces;
            var all = CoreLayouts.Expanded(l.Id);
            l.Pieces = old;
            var doors = DoorLanes();
            int outside = 0, lane = 0, gate = 0, adrift = 0;
            foreach (var p in all)
            {
                if (p[0] == CoreLayouts.Floor)  // (a moving floor: its whole sweep inside, its middle over a pit)
                {
                    var row = CoreLayouts.FloorRow(p);
                    var fb = FloorRows.RowOk(row) ? ShiftingWalls.SweepBox(FloorRows.Motion(row)) : CoreLayouts.BoxOf(p);
                    if (fb[0] < 0 || fb[1] < 0 || fb[2] > W || fb[3] > H) outside++;
                    else if (FloorRows.PieceProblem(p, all) != null) adrift++;
                    continue;
                }
                if (p[0] == CoreLayouts.Shifter && ShiftingWalls.RowOk(CoreLayouts.ShifterRow(p)))  // (a shifting wall: every pose it sweeps through)
                {
                    var sb = ShiftingWalls.SweepBox(CoreLayouts.ShifterRow(p));
                    if (sb[0] < 0 || sb[1] < 0 || sb[2] > W || sb[3] > H) outside++;
                    else if (doors.Exists(d => Hits(sb, d))) lane++;
                    continue;
                }
                var b = BoxOf(p);
                if (b[0] < 0 || b[1] < 0 || b[2] > W || b[3] > H) { outside++; continue; }  // (the frame's edges are the walls' faces)
                if (!CoreLayouts.Blocks(p))
                    continue;  // (a sleeper, loot, chest or trap may stand anywhere inside)
                if (doors.Exists(d => Hits(b, d))) { lane++; continue; }
                float nx = Math.Max(b[0], Math.Min(W / 2, b[2])), ny = Math.Max(b[1], Math.Min(H / 2, b[3]));
                if (Math.Sqrt((nx - W / 2) * (nx - W / 2) + (ny - H / 2) * (ny - H / 2)) < CoreLayouts.GateClear)
                    gate++;
            }
            var list = new List<string>();
            if (outside > 0) list.Add(outside + " pieces leave the core");
            if (lane > 0) list.Add(lane + " pieces are in a door lane");
            if (gate > 0) list.Add(gate + " pieces are on the gate's floor");
            if (adrift > 0) list.Add(adrift + " moving floors not over a pit");
            return list;
        }

        // --- The file ----------------------------------------------------------------

        public static string Serialize()
        {
            Snapshot();
            var sb = new StringBuilder();
            sb.Append("#! Core floor plans edited in the game (F1 > LABS > CELL EDITOR > GRID CORE). One line per layout: name, pieces (kind,x,y,w,h / 1,x,y,r / 2,x,y / 3,x,y) separated by ;, tab separated.\n");
            sb.Append("#! SAVE in the Cell Editor (Unity editor, this file in the project folder) writes them into the code\n");
            sb.Append(Whole).Append('\n');
            for (int i = 0; i < CoreLayouts.All.Length; i++)
                if (IsEdited(i))
                    sb.Append(Line(CoreLayouts.All[i].Name, CoreLayouts.All[i].Pieces)).Append('\n');
            return sb.ToString();
        }

        public static int Parse(string content)
        {
            Snapshot();
            int n = 0;
            bool whole = content.Contains(Whole);
            foreach (var raw in content.Split('\n'))
            {
                string line = raw.TrimEnd('\r');
                if (line.Length == 0 || line.StartsWith("#!"))
                    continue;
                var f = line.Split('\t');
                if (f.Length != 2)
                    continue;
                int index = Array.FindIndex(CoreLayouts.All, l => l.Name == f[0]);
                if (index < 0)
                    continue;
                try
                {
                    var pieces = new List<int[]>();
                    if (f[1].Length > 0)
                        foreach (var item in f[1].Split(';'))
                        {
                            var parts = item.Split(',');
                            var v = new int[parts.Length];
                            for (int i = 0; i < v.Length; i++)
                                v[i] = int.Parse(parts[i].Trim(), System.Globalization.CultureInfo.InvariantCulture);
                            if (v.Length < 3)
                                throw new FormatException("too short");
                            if (CoreLayouts.Kept(v))  // (a retired sleeper or loot spot is dropped, Docs/CleanSlate.md)
                                pieces.Add(v);
                        }
                    Set(index, whole ? pieces.ToArray() : CoreLayouts.Unfold(f[0], pieces.ToArray()));
                    n++;
                }
                catch (FormatException)
                {
                }
            }
            return n;
        }

        public static int Load(string path) => File.Exists(path) ? Parse(File.ReadAllText(path)) : 0;

        public static void Save(string path) => File.WriteAllText(path, Serialize());
    }
}
