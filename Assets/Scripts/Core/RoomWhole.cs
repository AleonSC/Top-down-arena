using System;
using System.Collections.Generic;

namespace Arena
{
    /// A hand-made room drawn as a whole (owner Dec 3, Docs/CellDesigner.md "Whole rooms"): the Cell Editor's WHOLE ROOM canvas is a
    /// piece shape's cells side by side in one frame (slot i's cell at its {col, row} * 600, `Expansion.PieceShapeBase`; the half-square
    /// gutter between built cells isn't drawn), and SAVE cuts the drawing at the cell lines into one cell per slot (`Split`), which go in
    /// as one SET of the room. `Compose` puts a set's cells back together to draw on again. Walls and box pits cut at a seam join again
    /// in a built room over the gutter (`CellLayouts.AddWalls` / `AddPits`, `CellPlan.Seams`). No Unity, no wire data.
    public static class RoomWhole
    {
        const int C = CellLayouts.Cell;

        /// The frame of a shape drawn whole: its cells' box, 600 a cell.
        public static void Frame(PieceShape s, out int w, out int h)
        {
            int cols = 0, rows = 0;
            foreach (var c in Expansion.PieceShapeBase(s)) { cols = Math.Max(cols, c[0] + 1); rows = Math.Max(rows, c[1] + 1); }
            w = cols * C;
            h = rows * C;
        }

        /// Slot i's cell corner in the frame.
        public static int[] Origin(PieceShape s, int slot)
        {
            var c = Expansion.PieceShapeBase(s)[slot];
            return new[] { c[0] * C, c[1] * C };
        }

        /// The slot whose cell holds the point (a point on a seam: the first slot in order that has it), or -1 off the room.
        public static int SlotAt(PieceShape s, float x, float y)
        {
            var b = Expansion.PieceShapeBase(s);
            for (int i = 0; i < b.Length; i++)
                if (x >= b[i][0] * C && x <= (b[i][0] + 1) * C && y >= b[i][1] * C && y <= (b[i][1] + 1) * C)
                    return i;
            return -1;
        }

        /// The sides of slot i's cell that open onto another of the room's cells (1 top, 2 bottom, 4 left, 8 right): seams, not walls.
        public static int SeamsOf(PieceShape s, int slot)
        {
            var b = Expansion.PieceShapeBase(s);
            int x = b[slot][0], y = b[slot][1], m = 0;
            foreach (var c in b)
            {
                if (c[0] == x && c[1] == y - 1) m |= 1;
                if (c[0] == x && c[1] == y + 1) m |= 2;
                if (c[0] == x - 1 && c[1] == y) m |= 4;
                if (c[0] == x + 1 && c[1] == y) m |= 8;
            }
            return m;
        }

        /// A blank room of this shape to draw on.
        public static CellLayout Blank(string name = "") => CellGen.Empty(name);

        /// The room's cells drawn as one: slot i takes cells[i] (by name; turned by its pick's turn, ANY as drawn), and walls or box pits
        /// cut at a seam (the same span on both sides) become one again. `middles` gets each cell's middle chest (`CellLayout.Chest`).
        public static CellLayout Compose(PieceShape s, IList<RoomPick> cells, out int[] middles)
        {
            int n = Expansion.PieceShapeCells(s);
            middles = new int[n];
            var whole = Blank();
            for (int i = 0; i < n && i < cells.Count; i++)
            {
                int at = CellLayouts.IndexOf(cells[i].Cell);
                if (at < 0)
                    continue;
                var l = CellLayouts.All[at];
                middles[i] = l.Chest;
                int rot = cells[i].Rot == RoomPick.Any ? 0 : cells[i].Rot & 3;
                var o = Origin(s, i);
                whole = CellGen.Merge(whole, CellGen.Shift(CellGen.Turn(l, rot, C, C), o[0], o[1]));
            }
            whole.Walls = Join(whole.Walls);
            whole.Pits = Join(whole.Pits);
            whole.Chest = 0;
            whole.Sets = new CellSet[0];  // (a whole room is drawn with its cells' base contents)
            whole.ActiveSet = -1;
            return whole;
        }

        /// Boxes (x, y, w, h; a round pit is kept as it is) that meet on a seam line with the same span joined into one.
        static int[][] Join(int[][] boxes)
        {
            var list = new List<int[]>();
            foreach (var b in boxes) list.Add((int[])b.Clone());
            bool again = true;
            while (again)
            {
                again = false;
                for (int i = 0; i < list.Count && !again; i++)
                    for (int j = 0; j < list.Count && !again; j++)
                    {
                        var a = list[i];
                        var b = list[j];
                        if (i == j || a.Length != 4 || b.Length != 4)
                            continue;
                        bool across = a[0] + a[2] == b[0] && b[0] % C == 0 && a[1] == b[1] && a[3] == b[3];
                        bool down = a[1] + a[3] == b[1] && b[1] % C == 0 && a[0] == b[0] && a[2] == b[2];
                        if (!across && !down)
                            continue;
                        list[i] = across ? new[] { a[0], a[1], a[2] + b[2], a[3] } : new[] { a[0], a[1], a[2], a[3] + b[3] };
                        list.RemoveAt(j);
                        again = true;
                    }
            }
            return list.ToArray();
        }

        /// The whole drawing cut at the cell lines: one cell per slot (named `names[i]`, its middle chest middles[i]), each in its own
        /// 600 frame. A wall, box pit or floor plate is cut where it crosses a seam (a part off the room's cells is dropped); a spot, chest,
        /// enemy, turret, round pit or laser goes to the cell holding it (a laser: its middle), and a shifting wall to the cell holding its
        /// base box's middle (its row made cell-local; it isn't cut, so it may sweep over the seam).
        public static CellLayout[] Split(PieceShape s, CellLayout whole, int[] middles, IList<string> names)
        {
            int n = Expansion.PieceShapeCells(s);
            var parts = new CellLayout[n];
            var walls = new List<int[]>[n]; var pits = new List<int[]>[n]; var sets = new List<int[]>[n]; var chests = new List<int[]>[n];
            var sleepers = new List<int[]>[n]; var traps = new List<int[]>[n]; var loot = new List<int[]>[n]; var spawns = new List<SetSpawn>[n];
            var shifters = new List<int[]>[n]; var floors = new List<int[]>[n];
            for (int i = 0; i < n; i++)
            {
                shifters[i] = new List<int[]>(); floors[i] = new List<int[]>();
                walls[i] = new List<int[]>(); pits[i] = new List<int[]>(); sets[i] = new List<int[]>(); chests[i] = new List<int[]>();
                sleepers[i] = new List<int[]>(); traps[i] = new List<int[]>(); loot[i] = new List<int[]>(); spawns[i] = new List<SetSpawn>();
            }
            Action<List<int[]>[], int[], int> Cut = (to, t, at) =>  // (a box at t[at..at+3], cut into every cell it covers)
            {
                for (int i = 0; i < n; i++)
                {
                    var o = Origin(s, i);
                    int x0 = Math.Max(t[at], o[0]), y0 = Math.Max(t[at + 1], o[1]), x1 = Math.Min(t[at] + t[at + 2], o[0] + C), y1 = Math.Min(t[at + 1] + t[at + 3], o[1] + C);
                    if (x1 <= x0 || y1 <= y0)
                        continue;
                    var r = (int[])t.Clone();
                    r[at] = x0 - o[0]; r[at + 1] = y0 - o[1]; r[at + 2] = x1 - x0; r[at + 3] = y1 - y0;
                    to[i].Add(r);
                }
            };
            Action<List<int[]>[], int[], int, float, float> Put = (to, t, at, x, y) =>  // (a thing at t[at], t[at + 1], to the cell holding (x, y))
            {
                int i = SlotAt(s, x, y);
                if (i < 0)
                    return;
                var o = Origin(s, i);
                var r = (int[])t.Clone();
                r[at] -= o[0]; r[at + 1] -= o[1];
                if (to == sets && r[0] == (int)TrapKind.Laser) { r[3] -= o[0]; r[4] -= o[1]; }
                to[i].Add(r);
            };
            foreach (var w in whole.Walls) Cut(walls, w, 0);
            foreach (var p in whole.Pits) { if (p.Length == 3) Put(pits, p, 0, p[0], p[1]); else Cut(pits, p, 0); }
            foreach (var t in whole.Sleepers) Put(sleepers, t, 0, t[0], t[1]);
            foreach (var t in whole.Traps) Put(traps, t, 0, t[0], t[1]);
            foreach (var t in whole.Loot) Put(loot, t, 0, t[0], t[1]);
            foreach (var t in whole.Chests ?? new int[0][]) Put(chests, t, 1, t[1], t[2]);
            foreach (var t in whole.SetTraps ?? new int[0][])
            {
                if (t[0] == (int)TrapKind.Laser) Put(sets, t, 1, (t[1] + t[3]) / 2f, (t[2] + t[4]) / 2f);
                else if (t[0] == (int)TrapKind.Turret) Put(sets, t, 1, t[1], t[2]);
                else Cut(sets, t, 1);
            }
            foreach (var sp in whole.Spawns ?? new SetSpawn[0])
            {
                int i = SlotAt(s, sp.X, sp.Y);
                if (i < 0) continue;
                var o = Origin(s, i);
                spawns[i].Add(sp.At(sp.X - o[0], sp.Y - o[1]));
            }
            foreach (var t in whole.Shifters ?? new int[0][])
                if (ShiftingWalls.RowOk(t))
                    Put(shifters, t, ShiftingWalls.X, t[ShiftingWalls.X] + t[ShiftingWalls.W] / 2f, t[ShiftingWalls.Y] + t[ShiftingWalls.H] / 2f);
            foreach (var t in whole.Floors ?? new int[0][])
                if (FloorRows.RowOk(t))
                    Put(floors, t, FloorRows.At, t[FloorRows.At] + t[FloorRows.At + 2] / 2f, t[FloorRows.At + 1] + t[FloorRows.At + 3] / 2f);
            for (int i = 0; i < n; i++)
            {
                var l = CellGen.Empty(names != null && i < names.Count ? names[i] : "");
                l.Walls = walls[i].ToArray(); l.Pits = pits[i].ToArray(); l.SetTraps = sets[i].ToArray(); l.Chests = chests[i].ToArray();
                l.Sleepers = sleepers[i].ToArray(); l.Traps = traps[i].ToArray(); l.Loot = loot[i].ToArray(); l.Spawns = spawns[i].ToArray();
                l.Shifters = shifters[i].ToArray();
                l.Floors = floors[i].ToArray();
                l.Chest = middles != null && i < middles.Length ? middles[i] : 0;
                l.Made = true;
                l.Seams = SeamsOf(s, i);
                parts[i] = l;
            }
            return parts;
        }

        /// The drawing's problems, each ringed where it is in the frame: every cell's own (`CellLayoutEdits.ProblemsAt`, with no door-lane
        /// or doorway rule on a seam, which is open floor), tagged with its slot, and anything off the room's cells.
        public static List<CellProblem> Problems(PieceShape s, CellLayout whole, int[] middles)
        {
            var list = new List<CellProblem>();
            Frame(s, out int fw, out int fh);
            Action<string, float, float, float> Off = (what, x, y, r) => list.Add(new CellProblem { Text = what + " is off the room's cells", X = x, Y = y, R = r });
            foreach (var w in whole.Walls)
                if (!Covered(s, w[0], w[1], w[0] + w[2], w[1] + w[3]))
                {
                    Off("a wall", w[0] + w[2] * 0.5f, w[1] + w[3] * 0.5f, Math.Max(w[2], w[3]) * 0.5f + 8f);
                    break;
                }
            Func<float, float, bool> In = (x, y) => SlotAt(s, x, y) >= 0;
            foreach (var t in whole.Sleepers) if (!In(t[0], t[1])) { Off("a sleeper spot", t[0], t[1], 20); break; }
            foreach (var t in whole.Traps) if (!In(t[0], t[1])) { Off("a trap spot", t[0], t[1], 20); break; }
            foreach (var t in whole.Loot) if (!In(t[0], t[1])) { Off("a loot spot", t[0], t[1], 20); break; }
            foreach (var t in whole.Chests ?? new int[0][]) if (!In(t[1], t[2])) { Off("a chest", t[1], t[2], 28); break; }
            foreach (var t in whole.Spawns ?? new SetSpawn[0]) if (!In(t.X, t.Y)) { Off("an enemy spot", t.X, t.Y, 24); break; }
            foreach (var t in whole.Shifters ?? new int[0][])
                if (ShiftingWalls.RowOk(t) && !In(t[0] + t[2] * 0.5f, t[1] + t[3] * 0.5f)) { Off("a shifting wall", t[0] + t[2] * 0.5f, t[1] + t[3] * 0.5f, Math.Max(t[2], t[3]) * 0.5f + 8f); break; }
            foreach (var t in whole.Floors ?? new int[0][])
                if (FloorRows.RowOk(t) && !In(t[1] + t[3] * 0.5f, t[2] + t[4] * 0.5f)) { Off("a moving floor", t[1] + t[3] * 0.5f, t[2] + t[4] * 0.5f, Math.Max(t[3], t[4]) * 0.5f + 8f); break; }
            foreach (var p in whole.Pits)
                if (p.Length == 3 ? !In(p[0], p[1]) : !Covered(s, p[0], p[1], p[0] + p[2], p[1] + p[3])) { Off("a pit", p[0], p[1], 30); break; }
            foreach (var t in whole.SetTraps ?? new int[0][])
            {
                if (t[0] == (int)TrapKind.Laser)
                {
                    int a = SlotAt(s, (t[1] + t[3]) / 2f, (t[2] + t[4]) / 2f);
                    if (a < 0 || !InCell(s, a, t[1], t[2]) || !InCell(s, a, t[3], t[4]))
                    {
                        list.Add(new CellProblem { Text = "a laser crosses a seam (keep each laser in one cell)", X = (t[1] + t[3]) * 0.5f, Y = (t[2] + t[4]) * 0.5f, R = 30 });
                        break;
                    }
                }
                else if (t[0] == (int)TrapKind.Turret ? !In(t[1], t[2]) : !Covered(s, t[1], t[2], t[1] + t[3], t[2] + t[4]))
                {
                    Off("a set trap", t[1], t[2], 26);
                    break;
                }
            }
            var cells = Split(s, whole, middles, null);
            for (int i = 0; i < cells.Length; i++)
            {
                var o = Origin(s, i);
                foreach (var p in CellLayoutEdits.ProblemsAt(cells[i], SeamsOf(s, i)))
                    list.Add(new CellProblem { Text = RoomDesigns.SlotName(i) + ": " + p.Text, X = p.R > 0 ? p.X + o[0] : 0, Y = p.R > 0 ? p.Y + o[1] : 0, R = p.R });
            }
            return list;
        }

        static bool InCell(PieceShape s, int slot, float x, float y)
        {
            var o = Origin(s, slot);
            return x >= o[0] && x <= o[0] + C && y >= o[1] && y <= o[1] + C;
        }

        /// Is the box (x0, y0)-(x1, y1) all on the room's cells (no part off them)?
        static bool Covered(PieceShape s, int x0, int y0, int x1, int y1)
        {
            long area = 0;
            foreach (var c in Expansion.PieceShapeBase(s))
            {
                int ax = Math.Max(x0, c[0] * C), ay = Math.Max(y0, c[1] * C), bx = Math.Min(x1, (c[0] + 1) * C), by = Math.Min(y1, (c[1] + 1) * C);
                if (bx > ax && by > ay)
                    area += (long)(bx - ax) * (by - ay);
            }
            return area >= (long)(x1 - x0) * (y1 - y0);
        }
    }
}
