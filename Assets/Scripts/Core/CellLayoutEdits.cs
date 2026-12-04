using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace Arena
{
    /// One thing wrong with a layout (`CellLayoutEdits.ProblemsAt`): what, and where in the design frame (R 0: the whole layout).
    public struct CellProblem
    {
        public string Text;
        public float X, Y, R;
    }

    /// Cell layouts edited in the game with the Cell Editor (F1 > LABS > CELL EDITOR). An edit replaces one entry of
    /// `CellLayouts.All` (same index and name, so every plan keeps pointing at it) and lives in CellLayoutEdits.txt, one line
    /// per edited layout, until the Cell Editor's SAVE in the Unity editor writes it into CellLayouts.cs (`LayoutFold`). Dev only: every machine in a game needs the
    /// same file, as a layout's walls are part of the room.
    public static class CellLayoutEdits
    {
        public const string FileName = "CellLayoutEdits.txt";

        static Dictionary<string, CellLayout> original;  // (by name: the code's layouts; a cell of yours not in the code yet has none)

        /// Remember the layouts as the code has them (before the first edit lands), for `Original` and `IsEdited`.
        static void Snapshot()
        {
            if (original != null)
                return;
            original = new Dictionary<string, CellLayout>();
            foreach (var l in CellLayouts.All)
                original[l.Name] = Clone(l);
        }

        /// A cell of yours that the code doesn't have yet (added in the Cell Editor, not saved into the code).
        public static bool IsNew(int index)
        {
            Snapshot();
            return !original.ContainsKey(CellLayouts.All[index].Name);
        }

        /// A new cell for the pile (`CellLayouts.Add`): yours, a free name from `name`; returns its index.
        public static int AddNew(CellLayout l, string name)
        {
            Snapshot();
            l = Clone(CellSets.Canonical(l));
            l.Made = true;
            l.Name = FreeName(name);
            return CellLayouts.Add(l);
        }

        /// `name`, or `name 2`, `name 3`... if a cell has it.
        public static string FreeName(string name)
        {
            name = name.Replace("\t", " ").Replace("\"", "'").Trim();
            if (name.Length == 0) name = "Cell";
            string n = name;
            for (int k = 2; Array.Exists(CellLayouts.All, x => x.Name == n); k++)
                n = name + " " + k;
            return n;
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
            Sets = Array.ConvertAll(l.Sets ?? new CellSet[0], CellSets.Clone),
            ActiveSet = l.ActiveSet,
            Made = l.Made,
            Shifters = CopyOf(l.Shifters ?? new int[0][]),
            Floors = CopyOf(l.Floors ?? new int[0][]),
            Seams = l.Seams,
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
            return original.TryGetValue(CellLayouts.All[index].Name, out var o) ? Clone(o) : Clone(CellLayouts.All[index]);
        }

        /// Does the layout differ from the code's?
        public static bool IsEdited(int index)
        {
            Snapshot();
            return !original.TryGetValue(CellLayouts.All[index].Name, out var o) || Line(CellLayouts.All[index]) != Line(o);
        }

        /// SAVE wrote these layouts into the code (LayoutFold): the code has them as they are now, so a later edit (a revert
        /// too) is measured from there and saved again.
        public static void Folded(IEnumerable<string> names)
        {
            Snapshot();
            foreach (var n in names)
            {
                int i = Array.FindIndex(CellLayouts.All, l => l.Name == n);
                if (i >= 0)
                    original[n] = Clone(CellLayouts.All[i]);
            }
        }

        /// Put `l` in place of layout `index` (the turned copies are made again).
        public static void Set(int index, CellLayout l)
        {
            Snapshot();
            l = Clone(CellSets.Canonical(l));  // (the game keeps the base in the fields: a set the Cell Editor showed goes back)
            l.Name = CellLayouts.All[index].Name;
            l.Made = CellLayouts.All[index].Made;
            CellLayouts.All[index] = l;
            CellLayouts.ForgetTurned();
        }

        /// Put layout `index` back as the code has it.
        public static void Revert(int index)
        {
            Snapshot();
            if (original.TryGetValue(CellLayouts.All[index].Name, out var o))
                Set(index, o);
        }

        /// What is wrong with a layout (the room rules the cell layouts test also checks): empty = fine.
        public static List<string> Problems(CellLayout l) => ProblemsAt(l).ConvertAll(p => p.Text);

        /// The same problems, each with where it is in the cell (the Cell Editor rings it), or no spot (R 0) for one about the whole layout.
        /// `seams` (by default the cell's own `CellLayout.Seams`; a whole room's cell, RoomWhole.cs: 1 top, 2 bottom, 4 left, 8 right) are sides that open onto another of the room's cells:
        /// no door lane, doorway or edge-square rule there.
        public static List<CellProblem> ProblemsAt(CellLayout l) => ProblemsAt(l, l.Seams);

        public static List<CellProblem> ProblemsAt(CellLayout l, int seams)
        {
            var list = new List<CellProblem>();
            Action<string, float, float, float> Add = (text, x, y, r) => list.Add(new CellProblem { Text = text, X = x, Y = y, R = r });
            Func<int[], float> Half = w => Math.Max(w[2], w[3]) * 0.5f + 8f;
            Func<float, float, float, bool> Hit = (x, y, pad) =>
            {
                foreach (var w in l.Walls)
                    if (x > w[0] - pad && x < w[0] + w[2] + pad && y > w[1] - pad && y < w[1] + w[3] + pad)
                        return true;
                return false;
            };
            if (Hit(300, 300, 40))
                Add("a wall touches the chest in the middle", 300, 300, 50);
            var lanes = new[] { new[] { 300, 0 }, new[] { 300, 600 }, new[] { 0, 300 }, new[] { 600, 300 } };
            Func<int, bool> Open = i => (seams & (1 << i)) == 0;  // (lane i: top, bottom, left, right)
            for (int li = 0; li < 4; li++)
            {
                var lane = lanes[li];
                if (Open(li) && Hit(lane[0], lane[1], 50))
                {
                    Add("a wall blocks a door lane (the middle of a side)", lane[0] == 0 ? 25 : lane[0] == 600 ? 575 : 300, lane[1] == 0 ? 25 : lane[1] == 600 ? 575 : 300, 55);
                    break;
                }
            }
            foreach (var w in l.Walls)
                if (CellLayouts.InDoorway(w, seams))
                {
                    Add("a wall reaches into a doorway (keep it flush with the door's edge)", w[0] + w[2] * 0.5f, w[1] + w[3] * 0.5f, Half(w));
                    break;
                }
            foreach (var w in l.Walls)
                if (w[0] < 0 || w[1] < 0 || w[0] + w[2] > CellLayouts.Cell || w[1] + w[3] > CellLayouts.Cell)
                {
                    Add("a wall leaves the cell", w[0] + w[2] * 0.5f, w[1] + w[3] * 0.5f, Half(w));
                    break;
                }
            foreach (var s in l.Sleepers)
                if (Hit(s[0], s[1], 24))
                {
                    Add("a sleeper spot is inside a wall", s[0], s[1], 20);
                    break;
                }
            foreach (var t in l.Traps)
                if (t[2] == 0 && Hit(t[0], t[1], 20))
                {
                    Add("a trap spot is inside a wall", t[0], t[1], 20);
                    break;
                }
            foreach (var p in l.Loot)
                if (Hit(p[0], p[1], 20) || Math.Abs(p[0] - 300) + Math.Abs(p[1] - 300) < 120)
                {
                    Add("a loot spot is inside a wall or too near the middle", p[0], p[1], 20);
                    break;
                }
            if (l.Sleepers.Length == 0) Add("no sleeper spot", 0, 0, 0);
            foreach (var p in l.Pits)
            {
                Func<float, float, float, bool> InPit = (x, y, pad) => CellLayouts.InPit(p, x, y, pad);
                float px = p.Length == 3 ? p[0] : p[0] + p[2] * 0.5f, py = p.Length == 3 ? p[1] : p[1] + p[3] * 0.5f, pr = (p.Length == 3 ? p[2] : Math.Max(p[2], p[3]) * 0.5f) + 8f;
                if (InPit(300, 300, 40))
                    Add("a pit is under the chest in the middle", px, py, pr);
                else if ((Open(0) && InPit(300, 0, 50)) || (Open(1) && InPit(300, 600, 50)) || (Open(2) && InPit(0, 300, 50)) || (Open(3) && InPit(600, 300, 50)))
                    Add("a pit blocks a door lane (the middle of a side)", px, py, pr);
                else if (Array.Exists(l.Sleepers, s => InPit(s[0], s[1], 24)) || Array.Exists(l.Loot, s => InPit(s[0], s[1], 20)) || Array.Exists(l.Traps, s => InPit(s[0], s[1], 10)))
                    Add("a sleeper, loot or trap spot is in a pit", px, py, pr);
                else
                    continue;
                break;
            }
            foreach (var fr in l.Floors ?? new int[0][])  // (a moving floor: over a pit, and in the cell everywhere it goes)
            {
                if (!FloorRows.RowOk(fr))
                    continue;
                string why = FloorRows.Problem(fr, l);
                if (why != null)
                    Add("a moving floor " + why, fr[1] + fr[3] * 0.5f, fr[2] + fr[4] * 0.5f, Math.Max(fr[3], fr[4]) * 0.5f + 8f);
            }
            foreach (var s in l.Shifters ?? new int[0][])  // (a shifting wall: everywhere it goes, ShiftingWalls.Sweeps)
            {
                if (!ShiftingWalls.RowOk(s))
                    continue;
                float sx = s[0] + s[2] * 0.5f, sy = s[1] + s[3] * 0.5f, sr = Math.Max(s[2], s[3]) * 0.5f + 8f;
                string why = ShiftingWalls.SweepProblem(s, l);
                if (why != null)
                {
                    Add("a shifting wall " + why, sx, sy, sr);
                    break;
                }
            }
            var plates = new List<float[]>();
            foreach (var t in l.SetTraps)
            {
                if (t[0] == (int)TrapKind.Laser)
                {
                    float lx = (t[1] + t[3]) * 0.5f, ly = (t[2] + t[4]) * 0.5f, lr = (Math.Abs(t[3] - t[1]) + Math.Abs(t[4] - t[2])) * 0.5f + 10f;
                    if (Math.Abs(t[3] - t[1]) + Math.Abs(t[4] - t[2]) < 50)
                        Add("a laser at " + t[1] + ", " + t[2] + " is too short (at least 50)", lx, ly, 30);
                    else if (t.Length > 7 && t[6] != CellLayout.LaserStill && !LaserStaysIn(t))
                        Add("a moving laser at " + t[1] + ", " + t[2] + " swings out of the cell", lx, ly, lr);
                    continue;
                }
                if (t[0] == (int)TrapKind.Turret)
                {
                    if (!RoomTraps.SnapInCell(l.Walls, t[1], t[2], out _, out _))
                        Add("a turret at " + t[1] + ", " + t[2] + " has no wall to sit in (one straight out within " + (int)RoomTraps.SnapReach + ")", t[1], t[2], 22);
                    continue;
                }
                float hx = t[3] / 2f, hy = t[4] / 2f, x = t[1] + hx, y = t[2] + hy, rr = Math.Max(hx, hy) + 8f;
                if (t[0] == CellLayout.TrapOdds && (t.Length < 9 || t[6] < 0 || t[7] < 0 || t[8] < 0 || t[6] + t[7] + t[8] > 100))
                    Add("a trap square's odds add up to more than 100%", x, y, rr);
                else if (t[3] <= 0 || t[4] <= 0 || t[1] % (int)RoomTraps.Tile != 0 || t[2] % (int)RoomTraps.Tile != 0 || t[3] % (int)RoomTraps.Tile != 0 || t[4] % (int)RoomTraps.Tile != 0)
                    Add("a set trap isn't on whole floor squares", x, y, rr);
                else if (!((!Open(2) || x - hx >= RoomTraps.SnapGap) && (!Open(0) || y - hy >= RoomTraps.SnapGap) && (!Open(3) || x + hx <= CellLayouts.Cell - RoomTraps.SnapGap) && (!Open(1) || y + hy <= CellLayouts.Cell - RoomTraps.SnapGap)))
                    Add("a set trap at " + t[1] + ", " + t[2] + " is on the cell's edge squares (the room's wall can stand there)", x, y, rr);
                else if (!RoomTraps.RectFree(l.Walls, x, y, hx, hy, 0f))
                    Add("a set trap at " + t[1] + ", " + t[2] + " is in a wall", x, y, rr);
                else if (RoomTraps.Overlaps(plates, x, y, hx, hy))
                    Add("two set traps overlap", x, y, rr);
                plates.Add(new[] { x, y, hx, hy });
            }
            foreach (var c in l.Chests)
                if (Hit(c[1], c[2], 22) || Array.Exists(l.Pits, p => CellLayouts.InPit(p, c[1], c[2], 22)) || c[1] < 25 || c[2] < 25 || c[1] > 575 || c[2] > 575)
                {
                    Add("a set chest is in a wall, a pit or the cell's edge", c[1], c[2], 28);
                    break;
                }
            foreach (var s in l.Spawns)
                if (Hit(s.X, s.Y, 20) || Array.Exists(l.Pits, p => CellLayouts.InPit(p, s.X, s.Y, 20)))
                {
                    Add("a set enemy spot is in a wall or a pit", s.X, s.Y, 24);
                    break;
                }
            if (l.Traps.Length == 0 && l.SetTraps.Length == 0) Add("no trap spot", 0, 0, 0);
            if (l.Loot.Length == 0) Add("no loot spot", 0, 0, 0);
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
        /// its set traps (kind,x,y,w,h,phase), its pits (x,y,w,h or x,y,r), its chest (`CellLayout.Chest`), enemies, chests, an empty field (the retired tier: an old file's tier loads as a set of that tier), made (`CellLayout.Made`), seams, shifting walls (`CellLayout.Shifters`), moving floors (`CellLayout.Floors`) and content sets (`CellLayout.Sets`: `JoinSets`).
        public static string Line(CellLayout l)
        {
            l = CellSets.Canonical(l);
            string s = l.Name + "\t" + Join(l.Walls) + "\t" + Join(l.Sleepers) + "\t" + Join(l.Traps) + "\t" + Join(l.Loot);
            var more = new[] { Join(l.SetTraps ?? new int[0][]), Join(l.Pits ?? new int[0][]), l.Chest != 0 ? l.Chest.ToString() : "", JoinSpawns(l.Spawns ?? new SetSpawn[0]), Join(l.Chests ?? new int[0][]), "", l.Made ? "1" : "", l.Seams != 0 ? l.Seams.ToString() : "", Join(l.Shifters ?? new int[0][]), Join(l.Floors ?? new int[0][]), JoinSets(l.Sets ?? new CellSet[0]) };
            int last = more.Length - 1;
            while (last >= 0 && more[last].Length == 0)
                last--;
            for (int i = 0; i <= last; i++)
                s += "\t" + more[i];
            return s;
        }

        /// Set enemies as `Name:x,y,count;...` (by name: enemy numbers move as ids are added; `Basic` / `FactionGuard` ... = the faction's enemy of a role).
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
                if (SetSpawn.TryRole(nv[0].Trim(), out var role))
                    list.Add(SetSpawn.RoleAt(role, v[0][0], v[0][1], v[0][2]));
                else if (Enum.TryParse(nv[0].Trim(), out type) && Enum.IsDefined(typeof(EnemyType), type))
                    list.Add(new SetSpawn(type, v[0][0], v[0][1], v[0][2]));
            }
            return list.ToArray();
        }

        /// A layout from a line's fields (from `at`: name, walls, sleepers, traps, loot, then set traps, pits, chest and enemies if there).
        internal static CellLayout FromFields(string[] f, int at) => new CellLayout
        {
            Name = f[at], Walls = Split(f[at + 1], 4), Sleepers = Split(f[at + 2], 2), Traps = Split(f[at + 3], 3), Loot = Split(f[at + 4], 2),
            SetTraps = f.Length > at + 5 ? Split(f[at + 5], 6, 8, 9) : new int[0][],
            Pits = f.Length > at + 6 ? Array.ConvertAll(Split(f[at + 6], 3, 4), CellLayouts.SquarePit) : new int[0][],  // (an old round pit loads square)
            Chest = f.Length > at + 7 && f[at + 7].Length > 0 ? int.Parse(f[at + 7], System.Globalization.CultureInfo.InvariantCulture) : 0,
            Spawns = f.Length > at + 8 ? SplitSpawns(f[at + 8]) : new SetSpawn[0],
            Chests = f.Length > at + 9 ? Split(f[at + 9], 3) : new int[0][],
            Made = f.Length > at + 11 && f[at + 11] == "1",
            Seams = f.Length > at + 12 && f[at + 12].Length > 0 ? int.Parse(f[at + 12], System.Globalization.CultureInfo.InvariantCulture) & 15 : 0,
            Shifters = f.Length > at + 13 ? SplitShifters(f[at + 13]) : new int[0][],
            Floors = f.Length > at + 14 ? SplitFloors(f[at + 14]) : new int[0][],
            Sets = f.Length > at + 15 ? SplitSets(f[at + 15]) : new CellSet[0],
        };

        /// Moving floor rows (a kind, then a shifting wall's row: `FloorRows`) from `a,b,...;...`.
        internal static int[][] SplitFloors(string s)
        {
            var list = new List<int[]>();
            if (s.Length == 0)
                return list.ToArray();
            foreach (var item in s.Split(';'))
            {
                var row = Array.ConvertAll(item.Split(','), v => int.Parse(v.Trim(), System.Globalization.CultureInfo.InvariantCulture));
                if (!FloorRows.RowOk(row))
                    throw new FormatException("expected a moving floor (a kind, 12 numbers, plus 3 a stop) in '" + item + "'");
                list.Add(row);
            }
            return list.ToArray();
        }

            
        /// A layout from a line's fields, an old line's tier (Dec 3: a tiered layout) turned into a set of that tier with its contents.
        internal static CellLayout FromLine(string[] f, int at)
        {
            var l = FromFields(f, at);
            int tier = f.Length > at + 10 && f[at + 10].Length > 0 ? int.Parse(f[at + 10], System.Globalization.CultureInfo.InvariantCulture) : 0;
            if (tier >= 1 && tier <= 3 && l.Sets.Length == 0)
                l.Sets = new[] { CellSets.Of(l, CellSets.TierTag(tier)) };
            return l;
        }

        /// Content sets as `Tag/weight/sleepers/traps/loot/set traps/chest/enemies/chests|...` (each part as the layout's own fields).
        internal static string JoinSets(CellSet[] a)
        {
            var parts = new string[a.Length];
            for (int i = 0; i < a.Length; i++)
            {
                var t = a[i];
                parts[i] = t.Tag + "/" + t.Weight + "/" + Join(t.Sleepers) + "/" + Join(t.Traps) + "/" + Join(t.Loot) + "/" + Join(t.SetTraps ?? new int[0][])
                    + "/" + (t.Chest != 0 ? t.Chest.ToString() : "") + "/" + JoinSpawns(t.Spawns ?? new SetSpawn[0]) + "/" + Join(t.Chests ?? new int[0][]);
            }
            return string.Join("|", parts);
        }

        /// Content sets from `JoinSets`'s text; a tag this build doesn't know is left out.
        internal static CellSet[] SplitSets(string s)
        {
            var list = new List<CellSet>();
            if (s.Length == 0)
                return list.ToArray();
            foreach (var item in s.Split('|'))
            {
                var f = item.Split('/');
                if (f.Length != 9)
                    throw new FormatException("expected 9 parts (tag/weight/sleepers/traps/loot/set traps/chest/enemies/chests) in '" + item + "'");
                if (!Enum.TryParse(f[0].Trim(), out SetTag tag) || !Enum.IsDefined(typeof(SetTag), tag))
                    continue;
                list.Add(new CellSet
                {
                    Tag = tag, Weight = int.Parse(f[1], System.Globalization.CultureInfo.InvariantCulture),
                    Sleepers = Split(f[2], 2), Traps = Split(f[3], 3), Loot = Split(f[4], 2), SetTraps = Split(f[5], 6, 8, 9),
                    Chest = f[6].Length > 0 ? int.Parse(f[6], System.Globalization.CultureInfo.InvariantCulture) : 0,
                    Spawns = SplitSpawns(f[7]), Chests = Split(f[8], 3),
                });
            }
            return list.ToArray();
        }

        /// Shifting wall rows (`ShiftingWalls.RowLen` numbers plus 3 a MORPH stop) from `a,b,...;...`.
        internal static int[][] SplitShifters(string s)
        {
            var list = new List<int[]>();
            if (s.Length == 0)
                return list.ToArray();
            foreach (var item in s.Split(';'))
            {
                var row = Array.ConvertAll(item.Split(','), v => int.Parse(v.Trim(), System.Globalization.CultureInfo.InvariantCulture));
                if (!ShiftingWalls.RowOk(row))
                    throw new FormatException("expected a shifting wall (12 numbers, plus 3 a stop) in '" + item + "'");
                list.Add(row);
            }
            return list.ToArray();
        }

        internal static int[][] Split(string s, int n, int orN = -1, int orN2 = -1)
        {
            var list = new List<int[]>();
            if (s.Length == 0)
                return list.ToArray();
            foreach (var item in s.Split(';'))
            {
                var parts = item.Split(',');
                if (parts.Length != n && parts.Length != orN && parts.Length != orN2)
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
            sb.Append("#! Cell layouts edited in the game (F1 > LABS > CELL EDITOR). One line per layout: name, walls (x,y,w,h), sleepers (x,y), traps (x,y,wall), loot (x,y), then optional: set traps (kind 0 turret 1 spike 2 slow 3 laser 4 trapdoor,x,y,w,h,phase), pits (x,y,w,h or x,y,r), chest (-1 never, ChestKind + 1), enemies (Name:x,y,count), chests (ChestKind + 1,x,y), (unused: the retired tier), made (1: one of your cells), seams (sides open onto the room's other cells: 1 top 2 bottom 4 left 8 right), shifting walls, content sets (Tag/weight/sleepers/traps/loot/set traps/chest/enemies/chests|...), tab separated; a laser may add motion (1 sweep, 2 spin),amount.\n");
            sb.Append("#! SAVE in the Cell Editor (Unity editor, this file in the project folder) writes them into the code\n");
            for (int i = 0; i < CellLayouts.All.Length; i++)
                if (IsEdited(i))
                    sb.Append(Line(CellLayouts.All[i])).Append('\n');
            return sb.ToString();
        }

        /// Read edits (lines of a name that matches a layout) and apply them, and add your cells the code doesn't have yet; returns how many landed.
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
                if (f.Length < 5 || f.Length > 16)
                    continue;
                int index = Array.FindIndex(CellLayouts.All, l => l.Name == f[0]);
                try
                {
                    var l = FromLine(f, 0);
                    if (index < 0 && l.Made) CellLayouts.Add(l);  // (one of your cells, not in the code yet)
                    else if (index < 0) continue;
                    else Set(index, l);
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
