using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace Arena
{
    /// Cell layouts edited in the game with the Cell Editor (F1 > LABS > CELL EDITOR). An edit replaces one entry of
    /// `CellLayouts.All` (same index and name, so every plan keeps pointing at it) and lives in CellLayoutEdits.txt, one line
    /// per edited layout, until Tools/CellEdits/fold.py writes it into CellLayouts.cs. Dev only: every machine in a game needs the
    /// same file, as a layout's walls are part of the room.
    public static class CellLayoutEdits
    {
        public const string FileName = "CellLayoutEdits.txt";

        static CellLayout[] original;

        /// Remember the layouts as the code has them (before the first edit lands), for `Original` and `IsEdited`.
        static void Snapshot()
        {
            if (original != null)
                return;
            original = new CellLayout[CellLayouts.All.Length];
            for (int i = 0; i < original.Length; i++)
                original[i] = Clone(CellLayouts.All[i]);
        }

        /// A deep copy.
        public static CellLayout Clone(CellLayout l) => new CellLayout
        {
            Name = l.Name,
            Walls = CopyOf(l.Walls),
            Sleepers = CopyOf(l.Sleepers),
            Traps = CopyOf(l.Traps),
            Loot = CopyOf(l.Loot),
            Pits = CopyOf(l.Pits),
            SetTraps = CopyOf(l.SetTraps ?? new int[0][]),
            Chest = l.Chest,
            Spawns = (SetSpawn[])(l.Spawns ?? new SetSpawn[0]).Clone(),
            Chests = CopyOf(l.Chests ?? new int[0][]),
        };

        static int[][] CopyOf(int[][] a)
        {
            var c = new int[a.Length][];
            for (int i = 0; i < a.Length; i++)
                c[i] = (int[])a[i].Clone();
            return c;
        }

        /// The layout as the code has it (a copy).
        public static CellLayout Original(int index)
        {
            Snapshot();
            return Clone(original[index]);
        }

        /// Does the layout differ from the code's?
        public static bool IsEdited(int index)
        {
            Snapshot();
            return Line(CellLayouts.All[index]) != Line(original[index]);
        }

        /// Put `l` in place of layout `index` (the turned copies are made again).
        public static void Set(int index, CellLayout l)
        {
            Snapshot();
            l = Clone(l);
            l.Name = CellLayouts.All[index].Name;
            CellLayouts.All[index] = l;
            CellLayouts.ForgetTurned();
        }

        /// Put layout `index` back as the code has it.
        public static void Revert(int index)
        {
            Snapshot();
            Set(index, original[index]);
        }

        /// What is wrong with a layout (the room rules the cell layouts test also checks): empty = fine.
        public static List<string> Problems(CellLayout l)
        {
            var list = new List<string>();
            Func<float, float, float, bool> Hit = (x, y, pad) =>
            {
                foreach (var w in l.Walls)
                    if (x > w[0] - pad && x < w[0] + w[2] + pad && y > w[1] - pad && y < w[1] + w[3] + pad)
                        return true;
                return false;
            };
            if (Hit(300, 300, 40))
                list.Add("a wall touches the chest in the middle");
            if (Hit(300, 0, 50) || Hit(300, 600, 50) || Hit(0, 300, 50) || Hit(600, 300, 50))
                list.Add("a wall blocks a door lane (the middle of a side)");
            foreach (var w in l.Walls)
                if (CellLayouts.InDoorway(w))
                {
                    list.Add("a wall reaches into a doorway (keep it flush with the door's edge)");
                    break;
                }
            foreach (var w in l.Walls)
                if (w[0] < 0 || w[1] < 0 || w[0] + w[2] > CellLayouts.Cell || w[1] + w[3] > CellLayouts.Cell)
                {
                    list.Add("a wall leaves the cell");
                    break;
                }
            foreach (var s in l.Sleepers)
                if (Hit(s[0], s[1], 24))
                {
                    list.Add("a sleeper spot is inside a wall");
                    break;
                }
            foreach (var t in l.Traps)
                if (t[2] == 0 && Hit(t[0], t[1], 20))
                {
                    list.Add("a trap spot is inside a wall");
                    break;
                }
            foreach (var p in l.Loot)
                if (Hit(p[0], p[1], 20) || Math.Abs(p[0] - 300) + Math.Abs(p[1] - 300) < 120)
                {
                    list.Add("a loot spot is inside a wall or too near the middle");
                    break;
                }
            if (l.Sleepers.Length == 0) list.Add("no sleeper spot");
            foreach (var p in l.Pits)
            {
                Func<float, float, float, bool> InPit = (x, y, pad) => CellLayouts.InPit(p, x, y, pad);
                if (InPit(300, 300, 40))
                    list.Add("a pit is under the chest in the middle");
                else if (InPit(300, 0, 50) || InPit(300, 600, 50) || InPit(0, 300, 50) || InPit(600, 300, 50))
                    list.Add("a pit blocks a door lane (the middle of a side)");
                else if (Array.Exists(l.Sleepers, s => InPit(s[0], s[1], 24)) || Array.Exists(l.Loot, s => InPit(s[0], s[1], 20)) || Array.Exists(l.Traps, s => InPit(s[0], s[1], 10)))
                    list.Add("a sleeper, loot or trap spot is in a pit");
                else
                    continue;
                break;
            }
            var plates = new List<float[]>();
            foreach (var t in l.SetTraps)
            {
                if (t[0] == (int)TrapKind.Laser)
                {
                    if (Math.Abs(t[3] - t[1]) + Math.Abs(t[4] - t[2]) < 50)
                        list.Add("a laser at " + t[1] + ", " + t[2] + " is too short (at least 50)");
                    else if (t.Length > 7 && t[6] != CellLayout.LaserStill && !LaserStaysIn(t))
                        list.Add("a moving laser at " + t[1] + ", " + t[2] + " swings out of the cell");
                    continue;
                }
                if (t[0] == (int)TrapKind.Turret)
                {
                    if (!RoomTraps.SnapInCell(l.Walls, t[1], t[2], out _, out _))
                        list.Add("a turret at " + t[1] + ", " + t[2] + " has no wall to sit in (one straight out within " + (int)RoomTraps.SnapReach + ")");
                    continue;
                }
                float hx = t[3] / 2f, hy = t[4] / 2f, x = t[1] + hx, y = t[2] + hy;
                if (t[3] <= 0 || t[4] <= 0 || t[1] % (int)RoomTraps.Tile != 0 || t[2] % (int)RoomTraps.Tile != 0 || t[3] % (int)RoomTraps.Tile != 0 || t[4] % (int)RoomTraps.Tile != 0)
                    list.Add("a set trap isn't on whole floor squares");
                else if (!RoomTraps.PlateClear(new int[0][], x, y, hx, hy))
                    list.Add("a set trap at " + t[1] + ", " + t[2] + " is on the cell's edge squares (the room's wall can stand there)");
                else if (!RoomTraps.PlateClear(l.Walls, x, y, hx, hy))
                    list.Add("a set trap at " + t[1] + ", " + t[2] + " is in a wall");
                else if (RoomTraps.Overlaps(plates, x, y, hx, hy))
                    list.Add("two set traps overlap");
                plates.Add(new[] { x, y, hx, hy });
            }
            foreach (var c in l.Chests)
                if (Hit(c[1], c[2], 22) || Array.Exists(l.Pits, p => CellLayouts.InPit(p, c[1], c[2], 22)) || c[1] < 25 || c[2] < 25 || c[1] > 575 || c[2] > 575)
                {
                    list.Add("a set chest is in a wall, a pit or the cell's edge");
                    break;
                }
            foreach (var s in l.Spawns)
                if (Hit(s.X, s.Y, 20) || Array.Exists(l.Pits, p => CellLayouts.InPit(p, s.X, s.Y, 20)))
                {
                    list.Add("a set enemy spot is in a wall or a pit");
                    break;
                }
            if (l.Traps.Length == 0 && l.SetTraps.Length == 0) list.Add("no trap spot");
            if (l.Loot.Length == 0) list.Add("no loot spot");
            return list;
        }

        /// Does a moving laser (a set trap) stay inside the cell all the way through its motion?
        public static bool LaserStaysIn(int[] t)
        {
            var tr = RoomTraps.SetTrapsOf(new[] { t }, 0)[0];
            for (float c = 0f; c < RelicGauntlet.SpinPeriod; c += 0.1f)
            {
                RoomTraps.LaserEnds(tr, c, out V2 a, out V2 b);
                foreach (var p in new[] { a, b })
                    if (p.X < -0.5f || p.Y < -0.5f || p.X > CellLayouts.Cell + 0.5f || p.Y > CellLayouts.Cell + 0.5f)
                        return false;
            }
            return true;
        }

        // --- The file ----------------------------------------------------------------

        static string Join(int[][] a)
        {
            var sb = new StringBuilder();
            for (int i = 0; i < a.Length; i++)
            {
                if (i > 0)
                    sb.Append(';');
                sb.Append(string.Join(",", Array.ConvertAll(a[i], v => v.ToString())));
            }
            return sb.ToString();
        }

        /// One layout as a line: name, then walls, sleepers, traps and loot (`x,y,w,h;...`), tab separated; then, as far as any is set,
        /// its set traps (kind,x,y,w,h,phase), its pits (x,y,w,h or x,y,r) and its chest (`CellLayout.Chest`).
        public static string Line(CellLayout l)
        {
            string s = l.Name + "\t" + Join(l.Walls) + "\t" + Join(l.Sleepers) + "\t" + Join(l.Traps) + "\t" + Join(l.Loot);
            var more = new[] { Join(l.SetTraps ?? new int[0][]), Join(l.Pits ?? new int[0][]), l.Chest != 0 ? l.Chest.ToString() : "", JoinSpawns(l.Spawns ?? new SetSpawn[0]), Join(l.Chests ?? new int[0][]) };
            int last = more.Length - 1;
            while (last >= 0 && more[last].Length == 0)
                last--;
            for (int i = 0; i <= last; i++)
                s += "\t" + more[i];
            return s;
        }

        /// Set enemies as `Name:x,y,count;...` (by name: enemy numbers move as ids are added; `Basic` = the faction's basic enemy).
        static string JoinSpawns(SetSpawn[] a)
        {
            var parts = new string[a.Length];
            for (int i = 0; i < a.Length; i++)
                parts[i] = a[i].SaveName + ":" + a[i].X + "," + a[i].Y + "," + a[i].Count;
            return string.Join(";", parts);
        }

        /// Set enemies from `Name:x,y,count;...`; a name this build doesn't know is left out.
        internal static SetSpawn[] SplitSpawns(string s)
        {
            var list = new List<SetSpawn>();
            if (s.Length == 0)
                return list.ToArray();
            foreach (var item in s.Split(';'))
            {
                var nv = item.Split(':');
                if (nv.Length != 2)
                    throw new FormatException("expected name:x,y,count in '" + item + "'");
                var v = Split(nv[1], 3);
                EnemyType type;
                if (nv[0].Trim() == SetSpawn.BasicName)
                    list.Add(SetSpawn.BasicAt(v[0][0], v[0][1], v[0][2]));
                else if (Enum.TryParse(nv[0].Trim(), out type) && Enum.IsDefined(typeof(EnemyType), type))
                    list.Add(new SetSpawn(type, v[0][0], v[0][1], v[0][2]));
            }
            return list.ToArray();
        }

        /// A layout from a line's fields (from `at`: name, walls, sleepers, traps, loot, then set traps, pits, chest and enemies if there).
        internal static CellLayout FromFields(string[] f, int at) => new CellLayout
        {
            Name = f[at], Walls = Split(f[at + 1], 4), Sleepers = Split(f[at + 2], 2), Traps = Split(f[at + 3], 3), Loot = Split(f[at + 4], 2),
            SetTraps = f.Length > at + 5 ? Split(f[at + 5], 6, 8) : new int[0][],
            Pits = f.Length > at + 6 ? Split(f[at + 6], 3, 4) : new int[0][],
            Chest = f.Length > at + 7 && f[at + 7].Length > 0 ? int.Parse(f[at + 7], System.Globalization.CultureInfo.InvariantCulture) : 0,
            Spawns = f.Length > at + 8 ? SplitSpawns(f[at + 8]) : new SetSpawn[0],
            Chests = f.Length > at + 9 ? Split(f[at + 9], 3) : new int[0][],
        };

        internal static int[][] Split(string s, int n, int orN = -1)
        {
            var list = new List<int[]>();
            if (s.Length == 0)
                return list.ToArray();
            foreach (var item in s.Split(';'))
            {
                var parts = item.Split(',');
                if (parts.Length != n && parts.Length != orN)
                    throw new FormatException("expected " + n + " numbers in '" + item + "'");
                var v = new int[parts.Length];
                for (int i = 0; i < v.Length; i++)
                    v[i] = int.Parse(parts[i].Trim(), System.Globalization.CultureInfo.InvariantCulture);
                list.Add(v);
            }
            return list.ToArray();
        }

        /// Every layout that differs from the code's, one line each.
        public static string Serialize()
        {
            Snapshot();
            var sb = new StringBuilder();
            sb.Append("#! Cell layouts edited in the game (F1 > LABS > CELL EDITOR). One line per layout: name, walls (x,y,w,h), sleepers (x,y), traps (x,y,wall), loot (x,y), then optional: set traps (kind 0 turret 1 spike 2 slow 3 laser,x,y,w,h,phase), pits (x,y,w,h or x,y,r), chest (-1 never, ChestKind + 1), enemies (Name:x,y,count), chests (ChestKind + 1,x,y), tab separated; a laser may add motion (1 sweep, 2 spin),amount.\n");
            sb.Append("#! Write them into the code with: python3 Tools/CellEdits/fold.py\n");
            for (int i = 0; i < CellLayouts.All.Length; i++)
                if (IsEdited(i))
                    sb.Append(Line(CellLayouts.All[i])).Append('\n');
            return sb.ToString();
        }

        /// Read edits (lines of a name that matches a layout) and apply them; returns how many landed.
        public static int Parse(string content)
        {
            Snapshot();
            int n = 0;
            foreach (var raw in content.Split('\n'))
            {
                string line = raw.TrimEnd('\r');
                if (line.Length == 0 || line.StartsWith("#!"))
                    continue;
                var f = line.Split('\t');
                if (f.Length < 5 || f.Length > 10)
                    continue;
                int index = Array.FindIndex(CellLayouts.All, l => l.Name == f[0]);
                if (index < 0)
                    continue;
                try
                {
                    Set(index, FromFields(f, 0));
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
