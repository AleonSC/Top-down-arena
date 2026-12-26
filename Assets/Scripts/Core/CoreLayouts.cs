using System;
using System.Collections.Generic;

namespace Arena
{
    /// The core's floor plans (Docs/Mockups/core-layouts.html): hand-made layouts for the
    /// Grid run's core, 2 x 2 cells (1800 x 1800, owner Dec 25: was 2 x 1). Each keeps the 8 door spots and the boss gate's floor in the middle clear.
    /// Walls are the only hard obstacles (a pillar is a square wall block, one or two squares); every other obstacle is crates, always a
    /// pair, a 2 x 2 block, or a heavy pair. Everything sits on the core's own grid (CoreLayouts.Sq squares, the cells' size in the world): walls
    /// one square thick with their edges on grid lines, crates one to a square on its middle.
    /// A core plan: its index in `CoreLayouts.All` (owner Dec 4: the plans are yours, made with the Grid Core tab's NEW; ten ship
    /// since Dec 26), or None (a bare core).
    public enum CoreLayoutId : byte { None = 255 }

    public class CoreLayout
    {
        public CoreLayoutId Id;
        public string Name, Blurb;
        /// The whole room (owner Dec 2: no mirroring), in the core's own frame (0..2400 x 0..2400, CoreLayouts.Sq squares): {0, x, y, w, h} wall,
        /// {1, x, y, r} pillar, {2, x, y} crate, {3, x, y} heavy crate; and since Dec 3 the Cell Editor's other things (`CoreLayouts.Chest` ...;
        /// 4 and 5, the sleeper and loot spots, are retired: `Kept`): {6, x, y, chest} chest (a `ChestKind` + 1), {7, x, y, w, h} pit, {8, x, y, r} round pit,
        /// {9, trap...} a set trap laid out as a `CellLayout.SetTraps` row (kind, x, y, w, h, phase[, motion, amount]) in the core's frame;
        /// {10, row...} a shifting wall (`CoreLayouts.Shifter`, ShiftingWalls.cs); {11, row...} a moving floor (`CoreLayouts.Floor`, MovingFloors.cs);
        /// {12, x, y, who, count, wake} enemies (`CoreLayouts.Enemy`: who a faction role or an enemy's name code, wake an ASLEEP radius in frame units).
        public int[][] Pieces;
    }

    public static class CoreLayouts
    {
        /// The core in lattice cells, across and down (its rooms: GridRooms.cs GridCore).
        public const int Cols = 2, Rows = 2;
        /// The plans' frame (owner Dec 1: the core on the cells' grid): 24 x 24 squares of Sq units, a wall at least one square thick,
        /// crates on square middles. The frame's edges are the core walls' faces.
        public const int W = Cols * CellFrame, H = Rows * CellFrame, Sq = 100, CellFrame = 1200;
        /// The core in the world.
        public const int WorldW = Cols * Expansion.GridCell, WorldH = Rows * Expansion.GridCell;
        /// Laid out as its cells are (owner Dec 2): each quarter of the frame is a cell's 12 x 12 squares (CellLayouts.Square, Inset px
        /// in off its lattice lines), with the gutter between the cells (two Insets, half a square) in the middle, so the core's floor
        /// lines up with every other cell's.
        public const float Inset = CellLayouts.Inset;
        public static V2 InnerMin => new V2(Expansion.GridX0 + Inset, Expansion.GridY0 + Inset);
        public static V2 InnerMax => new V2(Expansion.GridX0 + WorldW - Inset, Expansion.GridY0 + WorldH - Inset);

        /// A point of the core's frame (0..W x 0..H) in the world. Each quarter goes in its own cell; the frame's middle lines are the cells'
        /// lattice lines (so anything across one spans the gutter).
        public static V2 ToWorld(float x, float y) => new V2(Along(x, Expansion.GridX0), Along(y, Expansion.GridY0));

        /// A frame coordinate in the world along one axis, `origin` the core's edge there.
        static float Along(float v, float origin)
        {
            for (int k = 1; k < Cols || k < Rows; k++)
                if (Math.Abs(v - k * CellFrame) < 0.01f)
                    return origin + k * Expansion.GridCell;
            int cell = Math.Max(0, Math.Min(Math.Max(Cols, Rows) - 1, (int)Math.Floor(v / CellFrame)));
            return origin + cell * Expansion.GridCell + Inset + (v - cell * CellFrame) * Square / Sq;
        }

        /// A square of the plans in px (the cells' own).
        public const float Square = CellLayouts.Square;

        public const int GateClear = 350;      // nothing within this of the core's middle (the boss gate and the boss fight's floor), in the frame
        public const int LaneHalf = 150, LaneDeep = 350;  // each door spot's lane (the middle of each cell's side): this wide either side, this deep into the room

        static int[] P(params int[] v) => v;

        /// A piece's kind (its first number, `CoreLayout.Pieces`).
        /// Retired piece kinds (owner Dec 4, Docs/CleanSlate.md): a sleeper spot (4) and a loot spot (5). An old line's are dropped as it loads (`Kept`).
        public const int RetiredSleeper = 4, RetiredLoot = 5;

        /// Whether a loaded piece is still a thing (not a retired sleeper or loot spot).
        public static bool Kept(int[] p) => p.Length > 0 && p[0] != RetiredSleeper && p[0] != RetiredLoot;

        public const int Wall = 0, Pillar = 1, Crate = 2, Heavy = 3, Chest = 6, Pit = 7, RoundPit = 8, Trap = 9;
        /// {10, shifting wall row...}: a shifting wall (Docs/ShiftingWalls.md), the piece after its kind laid out as a `CellLayout.Shifters`
        /// row (x, y, w, h, shape, move, pause, ease, offset, slide dir + distance, spin, MORPH stops) in the core's frame.
        public const int Shifter = 10;
        /// {11, moving floor row...}: a moving floor over a pit (Docs/MovingFloors.md), the piece after its kind laid out as a
        /// `CellLayout.Floors` row (floor kind, then a shifting wall's row) in the frame.
        public const int Floor = 11;

        /// {12, x, y, who, count, wake}: enemies, as the Cell Editor's ENEMY (owner Dec 4): `count` of `who` (below `EnemyCode0` a
        /// `FactionRole`, the current faction's enemy of it; else `EnemyCode0` + a stable code of an `EnemyType`'s name, so new ids don't
        /// move it), asleep; `wake` > 0: an ASLEEP radius in the frame's units (`SetSpawn.Wake`), else it wakes as soon as it's seen.
        public const int Enemy = 12, EnemyCode0 = 1000;

        /// An enemy piece for a set spawn (its spot, count and wake radius already in the frame's units).
        /// (`who` = `EnemyRandom`: a random role for each enemy; a 7th number: the NOTHING chance, %, `SetSpawn.Nothing`.)
        public static int[] EnemyPiece(SetSpawn s)
        {
            int who = s.Random ? EnemyRandom : s.Basic ? (int)s.Role : EnemyCode0 + NameCode(s.Type.ToString());
            return s.Nothing > 0 ? new[] { Enemy, s.X, s.Y, who, s.Count, s.Wake, s.Nothing } : new[] { Enemy, s.X, s.Y, who, s.Count, s.Wake };
        }
        public const int EnemyRandom = FactionRoles.Count;

        /// An enemy piece as a set spawn (its X, Y and Wake in the frame's units), or false for a short piece or an unknown enemy.
        public static bool EnemyOf(int[] p, out SetSpawn s)
        {
            s = default(SetSpawn);
            if (p.Length < 6 || p[0] != Enemy)
                return false;
            int nothing = p.Length > 6 ? p[6] : 0;
            if (p[3] < EnemyCode0)
            {
                if (p[3] < 0 || p[3] > EnemyRandom)
                    return false;
                s = (p[3] == EnemyRandom ? SetSpawn.RandomAt(p[1], p[2], Math.Max(1, p[4])) : SetSpawn.RoleAt((FactionRole)p[3], p[1], p[2], Math.Max(1, p[4]))).WithWake(p[5]).WithNothing(nothing);
                return true;
            }
            if (byCode == null)
            {
                var d = new Dictionary<int, EnemyType>();
                foreach (EnemyType t in Enum.GetValues(typeof(EnemyType)))
                    d[NameCode(t.ToString())] = t;
                byCode = d;
            }
            if (!byCode.TryGetValue(p[3] - EnemyCode0, out var type))
                return false;
            s = new SetSpawn(type, p[1], p[2], Math.Max(1, p[4])).WithWake(p[5]).WithNothing(nothing);
            return true;
        }
        static Dictionary<int, EnemyType> byCode;

        /// A stable code for an enemy's name (FNV-1a, 28 bits): the same on every build whatever the id order.
        static int NameCode(string name)
        {
            uint h = 2166136261;
            foreach (char c in name)
                h = (h ^ c) * 16777619;
            return (int)(h & 0x0FFFFFFF);
        }

        /// A moving floor piece's row (the piece without its kind).
        public static int[] FloorRow(int[] p) => TrapRow(p);

        /// A shifting wall piece's row (the piece without its kind).
        public static int[] ShifterRow(int[] p) => TrapRow(p);

        public static bool IsCrate(int[] p) => p[0] == Crate || p[0] == Heavy;

        /// Does this piece stand in the way (a wall, pillar, crate or pit)? Those keep off the door lanes and the gate's floor.
        public static bool Blocks(int[] p) => p[0] <= Heavy || p[0] == Pit || p[0] == RoundPit;

        /// A piece's box in the frame: x0, y0, x1, y1 (a spot thing: a square's worth round its middle; a laser: round its two ends).
        public static int[] BoxOf(int[] p)
        {
            switch (p[0])
            {
                case Wall: case Pit: case Shifter: return new[] { p[1], p[2], p[1] + p[3], p[2] + p[4] };
                case Floor: if (p.Length < 6) break; return new[] { p[2], p[3], p[2] + p[4], p[3] + p[5] };
                case Pillar: case RoundPit: return new[] { p[1] - p[3], p[2] - p[3], p[1] + p[3], p[2] + p[3] };
                case Trap:
                    if (p.Length < 6) break;
                    if (p[1] == (int)TrapKind.Turret) return new[] { p[2] - 25, p[3] - 25, p[2] + 25, p[3] + 25 };
                    if (p[1] == (int)TrapKind.Laser) return new[] { Math.Min(p[2], p[4]) - 10, Math.Min(p[3], p[5]) - 10, Math.Max(p[2], p[4]) + 10, Math.Max(p[3], p[5]) + 10 };
                    return new[] { p[2], p[3], p[2] + p[4], p[3] + p[5] };
            }
            int r = p[0] == Heavy ? 31 : p[0] == Crate ? 25 : 30;
            return new[] { p[1] - r, p[2] - r, p[1] + r, p[2] + r };
        }

        /// The core frame's units in the world (a square is Sq units, Square px).
        public const float FrameToWorld = Square / Sq;

        // The plans (owner Dec 4, Docs/CleanSlate.md: the ten old ones retired to Retired/CoreLayouts.txt; yours are made with the Grid Core
        // tab's NEW and SAVE adds them here). Their `Id` is their place in the list (`Reindex`).
        // The nine after Core: owner Dec 26, picked from the mockups of the square core. A run saves its plan by place: add new ones at the end.
        static CoreLayout[] all =
        {
            new CoreLayout { Name = "Core", Blurb = "",
                Pieces = new[] { P(0, 350, 350, 50, 150), P(0, 350, 1900, 50, 100), P(0, 2000, 400, 50, 100), P(0, 2000, 1900, 50, 100), P(0, 2000, 2200, 50, 200), P(0, 350, 2200, 50, 200), P(0, 350, 0, 50, 200), P(0, 2000, 0, 50, 200), P(2, 450, 50), P(2, 450, 150), P(2, 550, 150), P(2, 550, 50), P(2, 650, 50), P(2, 650, 150), P(2, 1950, 50), P(2, 1950, 150), P(2, 1850, 150), P(2, 1750, 50), P(2, 1750, 150), P(2, 1950, 2250), P(2, 1950, 2350), P(2, 1850, 2250), P(2, 1850, 2350), P(2, 1750, 2250), P(2, 1750, 2350), P(2, 450, 2250), P(2, 450, 2350), P(2, 550, 2250), P(2, 650, 2250), P(2, 650, 2350), P(2, 750, 2250), P(2, 750, 2350), P(2, 1650, 2250), P(2, 1650, 2350), P(2, 1650, 50), P(2, 1650, 150), P(2, 750, 50), P(2, 750, 150), P(0, 1050, 2050, 50, 50), P(0, 1300, 2050, 50, 50), P(0, 1050, 300, 50, 50), P(0, 1300, 300, 50, 50), P(0, 1850, 1800, 50, 200), P(0, 500, 400, 50, 200), P(9, 0, 450, 450, 0, 0, 0), P(9, 0, 1950, 1950, 0, 0, 0), P(0, 900, 2200, 600, 50), P(0, 350, 2000, 750, 50), P(0, 1300, 2000, 750, 50), P(0, 400, 350, 700, 50), P(0, 1300, 350, 750, 50), P(0, 1050, 250, 100, 50), P(0, 1250, 250, 100, 50), P(0, 1050, 2100, 100, 50), P(0, 1250, 2100, 100, 50), P(0, 1450, 2150, 50, 50), P(0, 900, 2150, 50, 50), P(0, 900, 150, 600, 50), P(0, 900, 200, 50, 50), P(0, 1450, 200, 50, 50), P(0, 800, 300, 50, 50), P(0, 1550, 300, 50, 50), P(0, 1550, 2050, 50, 50), P(0, 800, 2050, 50, 50), P(2, 1850, 50), P(2, 550, 2350), P(0, 100, 100, 100, 100), P(0, 100, 300, 100, 100), P(0, 100, 800, 100, 100), P(0, 100, 1000, 100, 100), P(0, 100, 1300, 100, 100), P(0, 100, 1500, 100, 100), P(0, 100, 2000, 100, 100), P(0, 100, 2200, 100, 100), P(0, 2200, 100, 100, 100), P(0, 2200, 300, 100, 100), P(0, 2200, 800, 100, 100), P(0, 2200, 1000, 100, 100), P(0, 2200, 1300, 100, 100), P(0, 2200, 1500, 100, 100), P(0, 2200, 2000, 100, 100), P(0, 2200, 2200, 100, 100), P(0, 350, 700, 50, 350), P(0, 2000, 700, 50, 350), P(0, 350, 1350, 50, 350), P(0, 2000, 1350, 50, 350), P(0, 400, 1000, 50, 50), P(0, 1950, 1000, 50, 50), P(0, 400, 1350, 50, 50), P(0, 1950, 1350, 50, 50), P(0, 700, 750, 150, 50), P(0, 1550, 750, 150, 50), P(0, 700, 1600, 150, 50), P(0, 1550, 1600, 150, 50), P(0, 700, 800, 50, 100), P(0, 1650, 800, 50, 100), P(0, 700, 1500, 50, 100), P(0, 1650, 1500, 50, 100), P(2, 800, 850), P(2, 1600, 850), P(2, 800, 1550), P(2, 1600, 1550) } },
            new CoreLayout { Name = "Inner Keep", Blurb = "",
                Pieces = new[] { P(0, 350, 950, 50, 150), P(0, 350, 1300, 50, 100), P(0, 2000, 1000, 50, 100), P(0, 2000, 1300, 50, 100), P(0, 2000, 2200, 50, 200), P(0, 350, 2200, 50, 200), P(0, 350, 0, 50, 200), P(0, 2000, 0, 50, 200), P(2, 450, 50), P(2, 450, 150), P(2, 550, 150), P(2, 550, 50), P(2, 650, 50), P(2, 650, 150), P(2, 1950, 50), P(2, 1950, 150), P(2, 1850, 150), P(2, 1750, 50), P(2, 1750, 150), P(2, 1950, 2250), P(2, 1950, 2350), P(2, 1850, 2250), P(2, 1850, 2350), P(2, 1750, 2250), P(2, 1750, 2350), P(2, 450, 2250), P(2, 450, 2350), P(2, 550, 2250), P(2, 650, 2250), P(2, 650, 2350), P(2, 750, 2250), P(2, 750, 2350), P(2, 1650, 2250), P(2, 1650, 2350), P(2, 1650, 50), P(2, 1650, 150), P(2, 750, 50), P(2, 750, 150), P(0, 1050, 1450, 50, 50), P(0, 1300, 1450, 50, 50), P(0, 1050, 900, 50, 50), P(0, 1300, 900, 50, 50), P(0, 1850, 1200, 50, 200), P(0, 500, 1000, 50, 200), P(9, 0, 450, 1050, 0, 0, 0), P(9, 0, 1950, 1350, 0, 0, 0), P(0, 900, 1600, 600, 50), P(0, 350, 1400, 750, 50), P(0, 1300, 1400, 750, 50), P(0, 400, 950, 700, 50), P(0, 1300, 950, 750, 50), P(0, 1050, 850, 100, 50), P(0, 1250, 850, 100, 50), P(0, 1050, 1500, 100, 50), P(0, 1250, 1500, 100, 50), P(0, 1450, 1550, 50, 50), P(0, 900, 1550, 50, 50), P(0, 900, 750, 600, 50), P(0, 900, 800, 50, 50), P(0, 1450, 800, 50, 50), P(0, 800, 900, 50, 50), P(0, 1550, 900, 50, 50), P(0, 1550, 1450, 50, 50), P(0, 800, 1450, 50, 50), P(2, 1850, 50), P(2, 550, 2350), P(0, 100, 100, 100, 100), P(0, 100, 300, 100, 100), P(0, 100, 800, 100, 100), P(0, 100, 1000, 100, 100), P(0, 100, 1300, 100, 100), P(0, 100, 1500, 100, 100), P(0, 100, 2000, 100, 100), P(0, 100, 2200, 100, 100), P(0, 2200, 100, 100, 100), P(0, 2200, 300, 100, 100), P(0, 2200, 800, 100, 100), P(0, 2200, 1000, 100, 100), P(0, 2200, 1300, 100, 100), P(0, 2200, 1500, 100, 100), P(0, 2200, 2000, 100, 100), P(0, 2200, 2200, 100, 100) } },
            new CoreLayout { Name = "City Blocks", Blurb = "",
                Pieces = new[] { P(0, 350, 0, 50, 200), P(0, 2000, 0, 50, 200), P(0, 350, 2200, 50, 200), P(0, 2000, 2200, 50, 200), P(0, 0, 350, 200, 50), P(0, 2200, 350, 200, 50), P(0, 0, 2000, 200, 50), P(0, 2200, 2000, 200, 50), P(2, 100, 100), P(2, 2300, 100), P(2, 100, 2300), P(2, 2300, 2300), P(2, 200, 100), P(2, 2200, 100), P(2, 200, 2300), P(2, 2200, 2300), P(2, 100, 200), P(2, 2300, 200), P(2, 100, 2200), P(2, 2300, 2200), P(2, 200, 200), P(2, 2200, 200), P(2, 200, 2200), P(2, 2200, 2200), P(0, 850, 350, 250, 50), P(0, 1300, 350, 250, 50), P(0, 850, 2000, 250, 50), P(0, 1300, 2000, 250, 50), P(0, 850, 150, 50, 200), P(0, 1500, 150, 50, 200), P(0, 850, 2050, 50, 200), P(0, 1500, 2050, 50, 200), P(0, 1050, 250, 50, 100), P(0, 1300, 250, 50, 100), P(0, 1050, 2050, 50, 100), P(0, 1300, 2050, 50, 100), P(2, 950, 300), P(2, 1450, 300), P(2, 950, 2100), P(2, 1450, 2100), P(2, 1150, 100), P(2, 1250, 100), P(2, 1150, 200), P(2, 1250, 200), P(2, 1150, 2300), P(2, 1250, 2300), P(2, 1150, 2200), P(2, 1250, 2200), P(0, 2000, 850, 50, 250), P(0, 2000, 1300, 50, 250), P(0, 350, 850, 50, 250), P(0, 350, 1300, 50, 250), P(0, 2050, 850, 200, 50), P(0, 2050, 1500, 200, 50), P(0, 150, 850, 200, 50), P(0, 150, 1500, 200, 50), P(0, 2050, 1050, 100, 50), P(0, 2050, 1300, 100, 50), P(0, 250, 1050, 100, 50), P(0, 250, 1300, 100, 50), P(2, 2100, 950), P(2, 2100, 1450), P(2, 300, 950), P(2, 300, 1450), P(2, 2300, 1150), P(2, 2300, 1250), P(2, 2200, 1150), P(2, 2200, 1250), P(2, 100, 1150), P(2, 100, 1250), P(2, 200, 1150), P(2, 200, 1250), P(0, 800, 800, 200, 50), P(0, 1400, 800, 200, 50), P(0, 800, 1550, 200, 50), P(0, 1400, 1550, 200, 50), P(0, 800, 850, 50, 150), P(0, 1550, 850, 50, 150), P(0, 800, 1400, 50, 150), P(0, 1550, 1400, 50, 150), P(0, 550, 550, 100, 100), P(0, 1750, 550, 100, 100), P(0, 550, 1750, 100, 100), P(0, 1750, 1750, 100, 100) } },
            new CoreLayout { Name = "Pinwheel", Blurb = "",
                Pieces = new[] { P(0, 850, 350, 50, 450), P(0, 1600, 850, 450, 50), P(0, 1500, 1600, 50, 450), P(0, 350, 1500, 450, 50), P(0, 900, 350, 450, 50), P(0, 2000, 900, 50, 450), P(0, 1050, 2000, 450, 50), P(0, 350, 1050, 50, 450), P(0, 1300, 400, 50, 100), P(0, 1900, 1300, 100, 50), P(0, 1050, 1900, 50, 100), P(0, 400, 1050, 100, 50), P(2, 1000, 500), P(2, 1900, 1000), P(2, 1400, 1900), P(2, 500, 1400), P(2, 1100, 500), P(2, 1900, 1100), P(2, 1300, 1900), P(2, 500, 1300), P(2, 1000, 600), P(2, 1800, 1000), P(2, 1400, 1800), P(2, 600, 1400), P(2, 1100, 600), P(2, 1800, 1100), P(2, 1300, 1800), P(2, 600, 1300), P(0, 200, 200, 100, 100), P(0, 2100, 200, 100, 100), P(0, 2100, 2100, 100, 100), P(0, 200, 2100, 100, 100), P(0, 1150, 100, 100, 100), P(0, 2200, 1150, 100, 100), P(0, 1150, 2200, 100, 100), P(0, 100, 1150, 100, 100), P(0, 500, 500, 50, 200), P(0, 1700, 500, 200, 50), P(0, 1850, 1700, 50, 200), P(0, 500, 1850, 200, 50), P(0, 550, 500, 150, 50), P(0, 1850, 550, 50, 150), P(0, 1700, 1850, 150, 50), P(0, 500, 1700, 50, 150), P(2, 100, 350), P(2, 2050, 100), P(2, 2300, 2050), P(2, 350, 2300), P(2, 350, 100), P(2, 2300, 350), P(2, 2050, 2300), P(2, 100, 2050) } },
            new CoreLayout { Name = "Cloister", Blurb = "",
                Pieces = new[] { P(0, 800, 500, 300, 50), P(0, 1300, 500, 300, 50), P(0, 800, 1850, 300, 50), P(0, 1300, 1850, 300, 50), P(0, 500, 800, 50, 300), P(0, 1850, 800, 50, 300), P(0, 500, 1300, 50, 300), P(0, 1850, 1300, 50, 300), P(0, 1050, 550, 50, 50), P(0, 1300, 550, 50, 50), P(0, 1050, 1800, 50, 50), P(0, 1300, 1800, 50, 50), P(0, 550, 1050, 50, 50), P(0, 1800, 1050, 50, 50), P(0, 550, 1300, 50, 50), P(0, 1800, 1300, 50, 50), P(0, 500, 500, 150, 50), P(0, 1750, 500, 150, 50), P(0, 500, 1850, 150, 50), P(0, 1750, 1850, 150, 50), P(0, 500, 550, 50, 100), P(0, 1850, 550, 50, 100), P(0, 500, 1750, 50, 100), P(0, 1850, 1750, 50, 100), P(0, 750, 750, 100, 100), P(0, 1550, 750, 100, 100), P(0, 750, 1550, 100, 100), P(0, 1550, 1550, 100, 100), P(0, 1000, 750, 50, 50), P(0, 1350, 750, 50, 50), P(0, 1000, 1600, 50, 50), P(0, 1350, 1600, 50, 50), P(0, 750, 1000, 50, 50), P(0, 1600, 1000, 50, 50), P(0, 750, 1350, 50, 50), P(0, 1600, 1350, 50, 50), P(2, 150, 150), P(2, 2250, 150), P(2, 150, 2250), P(2, 2250, 2250), P(2, 250, 150), P(2, 2150, 150), P(2, 250, 2250), P(2, 2150, 2250), P(2, 150, 250), P(2, 2250, 250), P(2, 150, 2150), P(2, 2250, 2150), P(2, 250, 250), P(2, 2150, 250), P(2, 250, 2150), P(2, 2150, 2150), P(0, 1000, 150, 50, 200), P(0, 1350, 150, 50, 200), P(0, 1000, 2050, 50, 200), P(0, 1350, 2050, 50, 200), P(0, 150, 1000, 200, 50), P(0, 2050, 1000, 200, 50), P(0, 150, 1350, 200, 50), P(0, 2050, 1350, 200, 50), P(2, 1150, 250), P(2, 1250, 250), P(2, 1150, 2150), P(2, 1250, 2150), P(2, 250, 1150), P(2, 250, 1250), P(2, 2150, 1150), P(2, 2150, 1250) } },
            new CoreLayout { Name = "Pillar Hall", Blurb = "",
                Pieces = new[] { P(0, 300, 300, 100, 100), P(0, 300, 850, 100, 100), P(0, 300, 1450, 100, 100), P(0, 300, 2000, 100, 100), P(0, 850, 300, 100, 100), P(0, 850, 850, 100, 100), P(0, 850, 1450, 100, 100), P(0, 850, 2000, 100, 100), P(0, 1450, 300, 100, 100), P(0, 1450, 850, 100, 100), P(0, 1450, 1450, 100, 100), P(0, 1450, 2000, 100, 100), P(0, 2000, 300, 100, 100), P(0, 2000, 850, 100, 100), P(0, 2000, 1450, 100, 100), P(0, 2000, 2000, 100, 100), P(0, 550, 550, 50, 150), P(0, 1800, 550, 50, 150), P(0, 550, 1700, 50, 150), P(0, 1800, 1700, 50, 150), P(0, 600, 550, 100, 50), P(0, 1700, 550, 100, 50), P(0, 600, 1800, 100, 50), P(0, 1700, 1800, 100, 50), P(0, 1150, 300, 100, 50), P(0, 2050, 1150, 50, 100), P(0, 1150, 2050, 100, 50), P(0, 300, 1150, 50, 100), P(2, 1150, 550), P(2, 1850, 1150), P(2, 1250, 1850), P(2, 550, 1250), P(2, 1250, 550), P(2, 1850, 1250), P(2, 1150, 1850), P(2, 550, 1150), P(2, 1050, 100), P(2, 2300, 1050), P(2, 1350, 2300), P(2, 100, 1350), P(2, 1150, 100), P(2, 2300, 1150), P(2, 1250, 2300), P(2, 100, 1250), P(2, 1250, 100), P(2, 2300, 1250), P(2, 1150, 2300), P(2, 100, 1150), P(2, 1350, 100), P(2, 2300, 1350), P(2, 1050, 2300), P(2, 100, 1050), P(2, 150, 150), P(2, 2250, 150), P(2, 150, 2250), P(2, 2250, 2250) } },
            new CoreLayout { Name = "Four Chambers", Blurb = "",
                Pieces = new[] { P(0, 950, 0, 50, 200), P(0, 1400, 0, 50, 200), P(0, 950, 2200, 50, 200), P(0, 1400, 2200, 50, 200), P(0, 950, 450, 50, 250), P(0, 1400, 450, 50, 250), P(0, 950, 1700, 50, 250), P(0, 1400, 1700, 50, 250), P(0, 0, 950, 200, 50), P(0, 2200, 950, 200, 50), P(0, 0, 1400, 200, 50), P(0, 2200, 1400, 200, 50), P(0, 450, 950, 250, 50), P(0, 1700, 950, 250, 50), P(0, 450, 1400, 250, 50), P(0, 1700, 1400, 250, 50), P(0, 900, 450, 50, 50), P(0, 1450, 450, 50, 50), P(0, 900, 1900, 50, 50), P(0, 1450, 1900, 50, 50), P(0, 450, 900, 50, 50), P(0, 1900, 900, 50, 50), P(0, 450, 1450, 50, 50), P(0, 1900, 1450, 50, 50), P(0, 900, 150, 50, 50), P(0, 1450, 150, 50, 50), P(0, 900, 2200, 50, 50), P(0, 1450, 2200, 50, 50), P(0, 150, 900, 50, 50), P(0, 2200, 900, 50, 50), P(0, 150, 1450, 50, 50), P(0, 2200, 1450, 50, 50), P(0, 450, 450, 100, 100), P(0, 1850, 450, 100, 100), P(0, 450, 1850, 100, 100), P(0, 1850, 1850, 100, 100), P(2, 100, 100), P(2, 2300, 100), P(2, 100, 2300), P(2, 2300, 2300), P(2, 200, 100), P(2, 2200, 100), P(2, 200, 2300), P(2, 2200, 2300), P(2, 100, 200), P(2, 2300, 200), P(2, 100, 2200), P(2, 2300, 2200), P(2, 200, 200), P(2, 2200, 200), P(2, 200, 2200), P(2, 2200, 2200), P(2, 750, 650), P(2, 1650, 650), P(2, 750, 1750), P(2, 1650, 1750), P(2, 650, 750), P(2, 1750, 750), P(2, 650, 1650), P(2, 1750, 1650), P(2, 1150, 100), P(2, 2300, 1150), P(2, 1250, 2300), P(2, 100, 1250), P(2, 1250, 100), P(2, 2300, 1250), P(2, 1150, 2300), P(2, 100, 1150), P(2, 1150, 200), P(2, 2200, 1150), P(2, 1250, 2200), P(2, 200, 1250), P(2, 1250, 200), P(2, 2200, 1250), P(2, 1150, 2200), P(2, 200, 1150), P(0, 1150, 450, 100, 50), P(0, 1900, 1150, 50, 100), P(0, 1150, 1900, 100, 50), P(0, 450, 1150, 50, 100) } },
            new CoreLayout { Name = "Moat", Blurb = "",
                Pieces = new[] { P(7, 600, 600, 400, 150), P(7, 1400, 600, 400, 150), P(7, 600, 1650, 400, 150), P(7, 1400, 1650, 400, 150), P(7, 600, 750, 150, 250), P(7, 1650, 750, 150, 250), P(7, 600, 1400, 150, 250), P(7, 1650, 1400, 150, 250), P(0, 450, 450, 200, 50), P(0, 1750, 450, 200, 50), P(0, 450, 1900, 200, 50), P(0, 1750, 1900, 200, 50), P(0, 450, 500, 50, 150), P(0, 1900, 500, 50, 150), P(0, 450, 1750, 50, 150), P(0, 1900, 1750, 50, 150), P(0, 1000, 500, 50, 100), P(0, 1350, 500, 50, 100), P(0, 1000, 1800, 50, 100), P(0, 1350, 1800, 50, 100), P(0, 500, 1000, 100, 50), P(0, 1800, 1000, 100, 50), P(0, 500, 1350, 100, 50), P(0, 1800, 1350, 100, 50), P(2, 150, 150), P(2, 2250, 150), P(2, 150, 2250), P(2, 2250, 2250), P(2, 250, 150), P(2, 2150, 150), P(2, 250, 2250), P(2, 2150, 2250), P(2, 150, 250), P(2, 2250, 250), P(2, 150, 2150), P(2, 2250, 2150), P(0, 900, 150, 50, 200), P(0, 1450, 150, 50, 200), P(0, 900, 2050, 50, 200), P(0, 1450, 2050, 50, 200), P(0, 150, 900, 200, 50), P(0, 2050, 900, 200, 50), P(0, 150, 1450, 200, 50), P(0, 2050, 1450, 200, 50), P(2, 1050, 200), P(2, 2200, 1050), P(2, 1350, 2200), P(2, 200, 1350), P(2, 1050, 300), P(2, 2100, 1050), P(2, 1350, 2100), P(2, 300, 1350), P(2, 1350, 200), P(2, 2200, 1350), P(2, 1050, 2200), P(2, 200, 1050), P(2, 1350, 300), P(2, 2100, 1350), P(2, 1050, 2100), P(2, 300, 1050), P(0, 1100, 200, 200, 50), P(0, 2150, 1100, 50, 200), P(0, 1100, 2150, 200, 50), P(0, 200, 1100, 50, 200) } },
            new CoreLayout { Name = "Market", Blurb = "",
                Pieces = new[] { P(0, 850, 300, 300, 50), P(0, 1250, 300, 300, 50), P(0, 850, 2050, 300, 50), P(0, 1250, 2050, 300, 50), P(0, 850, 150, 50, 150), P(0, 1500, 150, 50, 150), P(0, 850, 2100, 50, 150), P(0, 1500, 2100, 50, 150), P(2, 1000, 200), P(2, 1400, 200), P(2, 1000, 2200), P(2, 1400, 2200), P(2, 1100, 200), P(2, 1300, 200), P(2, 1100, 2200), P(2, 1300, 2200), P(0, 200, 850, 50, 300), P(0, 2150, 850, 50, 300), P(0, 200, 1250, 50, 300), P(0, 2150, 1250, 50, 300), P(0, 250, 1100, 150, 50), P(0, 2000, 1100, 150, 50), P(0, 250, 1250, 150, 50), P(0, 2000, 1250, 150, 50), P(2, 350, 950), P(2, 2050, 950), P(2, 350, 1450), P(2, 2050, 1450), P(2, 350, 1050), P(2, 2050, 1050), P(2, 350, 1350), P(2, 2050, 1350), P(0, 500, 500, 250, 50), P(0, 1650, 500, 250, 50), P(0, 500, 1850, 250, 50), P(0, 1650, 1850, 250, 50), P(0, 500, 550, 50, 200), P(0, 1850, 550, 50, 200), P(0, 500, 1650, 50, 200), P(0, 1850, 1650, 50, 200), P(2, 650, 650), P(2, 1750, 650), P(2, 650, 1750), P(2, 1750, 1750), P(2, 750, 650), P(2, 1650, 650), P(2, 750, 1750), P(2, 1650, 1750), P(2, 650, 750), P(2, 1750, 750), P(2, 650, 1650), P(2, 1750, 1650), P(3, 900, 850), P(3, 1500, 850), P(3, 900, 1550), P(3, 1500, 1550), P(3, 800, 950), P(3, 1600, 950), P(3, 800, 1450), P(3, 1600, 1450), P(2, 100, 100), P(2, 2300, 100), P(2, 100, 2300), P(2, 2300, 2300), P(2, 200, 100), P(2, 2200, 100), P(2, 200, 2300), P(2, 2200, 2300), P(2, 300, 100), P(2, 2100, 100), P(2, 300, 2300), P(2, 2100, 2300), P(2, 100, 200), P(2, 2300, 200), P(2, 100, 2200), P(2, 2300, 2200), P(2, 100, 300), P(2, 2300, 300), P(2, 100, 2100), P(2, 2300, 2100) } },
            new CoreLayout { Name = "Colosseum", Blurb = "",
                Pieces = new[] { P(0, 900, 450, 200, 50), P(0, 1300, 450, 200, 50), P(0, 900, 1900, 200, 50), P(0, 1300, 1900, 200, 50), P(0, 750, 500, 150, 50), P(0, 1500, 500, 150, 50), P(0, 750, 1850, 150, 50), P(0, 1500, 1850, 150, 50), P(0, 650, 550, 100, 50), P(0, 1650, 550, 100, 50), P(0, 650, 1800, 100, 50), P(0, 1650, 1800, 100, 50), P(0, 450, 900, 50, 200), P(0, 1900, 900, 50, 200), P(0, 450, 1300, 50, 200), P(0, 1900, 1300, 50, 200), P(0, 500, 750, 50, 150), P(0, 1850, 750, 50, 150), P(0, 500, 1500, 50, 150), P(0, 1850, 1500, 50, 150), P(0, 550, 650, 50, 100), P(0, 1800, 650, 50, 100), P(0, 550, 1650, 50, 100), P(0, 1800, 1650, 50, 100), P(0, 300, 150, 50, 150), P(0, 2050, 150, 50, 150), P(0, 300, 2100, 50, 150), P(0, 2050, 2100, 50, 150), P(0, 150, 300, 150, 50), P(0, 2100, 300, 150, 50), P(0, 150, 2050, 150, 50), P(0, 2100, 2050, 150, 50), P(2, 200, 200), P(2, 2200, 200), P(2, 200, 2200), P(2, 2200, 2200), P(0, 800, 800, 50, 150), P(0, 1550, 800, 50, 150), P(0, 800, 1450, 50, 150), P(0, 1550, 1450, 50, 150), P(0, 850, 800, 100, 50), P(0, 1450, 800, 100, 50), P(0, 850, 1550, 100, 50), P(0, 1450, 1550, 100, 50), P(0, 1000, 200, 400, 50), P(0, 2150, 1000, 50, 400), P(0, 1000, 2150, 400, 50), P(0, 200, 1000, 50, 400), P(0, 1000, 150, 50, 50), P(0, 2200, 1000, 50, 50), P(0, 1350, 2200, 50, 50), P(0, 150, 1350, 50, 50), P(0, 1350, 150, 50, 50), P(0, 2200, 1350, 50, 50), P(0, 1000, 2200, 50, 50), P(0, 150, 1000, 50, 50), P(2, 1150, 150), P(2, 2250, 1150), P(2, 1250, 2250), P(2, 150, 1250), P(2, 1250, 150), P(2, 2250, 1250), P(2, 1150, 2250), P(2, 150, 1150), P(2, 1150, 600), P(2, 1800, 1150), P(2, 1250, 1800), P(2, 600, 1250), P(2, 1250, 600), P(2, 1800, 1250), P(2, 1150, 1800), P(2, 600, 1150) } },
        };

        /// The plans, in order (an id is a place in the list). Most this many: `Game.CoreLayoutsUsed` keeps a bit each.
        public static CoreLayout[] All
        {
            get { if (!indexed) Reindex(); return all; }
            set { all = value ?? new CoreLayout[0]; Reindex(); }
        }
        static bool indexed;
        public const int Most = 30;

        static void Reindex()
        {
            for (int i = 0; i < all.Length; i++)
                all[i].Id = (CoreLayoutId)i;
            indexed = true;
        }

        /// Adds a plan at the end (the Grid Core tab's NEW, or a line of yours in CoreLayoutEdits.txt); returns its index, or -1 when full.
        public static int Add(CoreLayout l)
        {
            if (all.Length >= Most)
                return -1;
            var a = all;
            Array.Resize(ref a, a.Length + 1);
            a[a.Length - 1] = l;
            All = a;
            return a.Length - 1;
        }

        /// Takes a plan out (a new one of yours, not in the code yet); the ones after it move up a place.
        public static void Remove(int index)
        {
            var l = new List<CoreLayout>(all);
            l.RemoveAt(index);
            All = l.ToArray();
        }

        /// The plan with this name's id, or None.
        public static CoreLayoutId IdOf(string name)
        {
            int i = Array.FindIndex(All, l => l.Name == name);
            return i < 0 ? CoreLayoutId.None : (CoreLayoutId)i;
        }

        public static CoreLayout Get(CoreLayoutId id) => (int)id < All.Length ? All[(int)id] : null;

        public static string Name(CoreLayoutId id) => Get(id)?.Name ?? "";

        /// Every piece of the layout over the whole core, in the core's frame (a plan is the whole room since Dec 2; it was a
        /// quarter mirrored four ways, or a half turned 180 degrees: `Unfold` turns an old edit into a whole room).
        public static List<int[]> Expanded(CoreLayoutId id)
        {
            var l = Get(id);
            return l == null ? new List<int[]>() : new List<int[]>(l.Pieces);
        }

        /// The frame's height when the core was one cell high (until Dec 25): a plan from then stands in the middle of today's (`Lift`).
        public const int OldH = CellFrame;

        /// A piece of a plan drawn when the core was one cell high, moved to the middle of today's frame.
        public static int[] Lift(int[] p)
        {
            var q = (int[])p.Clone();
            const int up = (H - OldH) / 2;
            int y = p[0] == Trap || p[0] == Floor ? 3 : 2;  // (a trap's and a moving floor's kind comes before their place)
            if (q.Length > y)
                q[y] += up;
            if (p[0] == Trap && p.Length > 5 && p[1] == (int)TrapKind.Laser)
                q[5] += up;  // (a laser's other end)
            return q;
        }

        /// An edit made before Dec 2 (the quarter, or the half for Shattered Plaza and Trenches) as the whole room it stood for (in the frame of then: `Lift` it).
        public static int[][] Unfold(string name, int[][] pieces)
        {
            bool turned = name == "Shattered Plaza" || name == "Trenches";
            var list = new List<int[]>();
            var seen = new HashSet<string>();
            Action<int[]> add = p =>
            {
                if (seen.Add(string.Join(",", p)))
                    list.Add(p);
            };
            foreach (var p in pieces)
            {
                add(p);
                if (turned)
                    add(Flip(Flip(p, true), false));
                else
                {
                    add(Flip(p, true));
                    add(Flip(p, false));
                    add(Flip(Flip(p, true), false));
                }
            }
            return list.ToArray();
        }

        static int[] Flip(int[] p, bool acrossX)
        {
            var q = (int[])p.Clone();
            if (acrossX)
                q[1] = p[0] == 0 ? W - p[1] - p[3] : W - p[1];
            else
                q[2] = p[0] == 0 ? OldH - p[2] - p[4] : OldH - p[2];
            return q;
        }

        /// The layout's walls and pillars in the world (the core's top-left corner is the lattice origin, GridRooms.cs).
        public static void AddSolids(List<Solid> to, CoreLayoutId id) => AddSolids(to, Expanded(id), ToWorld, FrameToWorld);

        /// The layout's crates in the world (they go down as props with each boss cycle's first wave, LayoutRules.cs).
        public static LayoutCrate[] Crates(CoreLayoutId id) => Crates(Expanded(id), ToWorld);

        /// The layout's pits in the world (World.Pits, Pits.cs): boxes and discs.
        public static void AddPits(List<Solid> to, CoreLayoutId id) => AddPits(to, Expanded(id), ToWorld, FrameToWorld);

        /// The layout's chests in the world: where, and the `ChestKind` + 1.
        public static List<KeyValuePair<V2, int>> Chests(CoreLayoutId id) => Chests(Expanded(id), ToWorld);

        /// The layout's set traps in the world (RoomTraps: `Game.RoomTrapList` adds them): exactly as set, no roll.
        public static List<RoomTrap> Traps(CoreLayoutId id) => Traps(Expanded(id), ToWorld, FrameToWorld);

        // --- Any plan of these pieces in the world (the core's, a boss arena's: BossArenas.cs). `at` maps a frame point into the
        // world, `scale` is the frame's units in px (a pillar's or round pit's radius, a trap's size).

        public static void AddSolids(List<Solid> to, IEnumerable<int[]> pieces, Func<float, float, V2> at, float scale)
        {
            foreach (var p in pieces)
                if (p[0] == Wall)
                {
                    V2 a = at(p[1], p[2]), b = at(p[1] + p[3], p[2] + p[4]);
                    to.Add(World.Box(a.X, a.Y, b.X, b.Y));
                }
                else if (p[0] == Pillar)
                {
                    V2 c = at(p[1], p[2]);
                    to.Add(World.Pillar(c.X, c.Y, p[3] * scale));
                }
        }

        public static LayoutCrate[] Crates(IEnumerable<int[]> pieces, Func<float, float, V2> at)
        {
            var list = new List<LayoutCrate>();
            foreach (var p in pieces)
                if (IsCrate(p))
                    list.Add(new LayoutCrate { Pos = at(p[1], p[2]), Heavy = p[0] == Heavy });
            return list.ToArray();
        }

        public static void AddPits(List<Solid> to, IEnumerable<int[]> pieces, Func<float, float, V2> at, float scale)
        {
            foreach (var p in pieces)
                if (p[0] == Pit)
                {
                    V2 a = at(p[1], p[2]), b = at(p[1] + p[3], p[2] + p[4]);
                    to.Add(World.Box(a.X, a.Y, b.X, b.Y));
                }
                else if (p[0] == RoundPit)  // (retired, Dec 3: an old one is built square)
                {
                    V2 a = at(p[1] - p[3], p[2] - p[3]), b = at(p[1] + p[3], p[2] + p[3]);
                    to.Add(World.Box(a.X, a.Y, b.X, b.Y));
                }
        }


        public static List<KeyValuePair<V2, int>> Chests(IEnumerable<int[]> pieces, Func<float, float, V2> at)
        {
            var list = new List<KeyValuePair<V2, int>>();
            foreach (var p in pieces)
                if (p[0] == Chest && p.Length > 3)
                    list.Add(new KeyValuePair<V2, int>(at(p[1], p[2]), p[3]));
            return list;
        }

        /// A set trap piece's `CellLayout.SetTraps` row (the piece without its kind).
        public static int[] TrapRow(int[] p)
        {
            var row = new int[p.Length - 1];
            Array.Copy(p, 1, row, 0, row.Length);
            return row;
        }

        public static List<RoomTrap> Traps(IEnumerable<int[]> pieces, Func<float, float, V2> at, float scale)
        {
            var rows = new List<int[]>();
            foreach (var p in pieces)
                if (p[0] == Trap && p.Length >= 7 && p[1] != CellLayout.TrapOdds)
                    rows.Add(TrapRow(p));
            var list = RoomTraps.SetTrapsOf(rows.ToArray(), 0);
            for (int i = 0; i < list.Count; i++)
            {
                var t = list[i];
                t.Pos = at(t.Pos.X, t.Pos.Y);
                if (t.Kind == TrapKind.Laser)
                {
                    t.To = at(t.To.X, t.To.Y);
                    t.Amount = (short)Math.Round(t.Amount * scale);  // (a sweep's reach; a spin keeps its sign)
                }
                else
                {
                    t.HalfX *= scale;
                    t.HalfY *= scale;
                }
                list[i] = t;
            }
            return list;
        }

        /// Host: the next layout, one not used yet this run (Used: a bit per layout; all used, they all come back); None with no plans (a bare core).
        public static CoreLayoutId Pick(Random rng, ref int used, CoreLayoutId last)
        {
            int n = All.Length;
            if (n == 0)
                return CoreLayoutId.None;
            int full = (1 << n) - 1;
            if ((used & full) == full)
                used = 0;
            var pool = new List<CoreLayoutId>();
            for (int i = 0; i < n; i++)
                if ((used & (1 << i)) == 0 && (CoreLayoutId)i != last)
                    pool.Add((CoreLayoutId)i);
            if (pool.Count == 0)
                pool.Add((int)last < n ? (CoreLayoutId)(((int)last + 1) % n) : (CoreLayoutId)0);
            var id = pool[rng.Next(pool.Count)];
            used |= 1 << (int)id;
            return id;
        }
    }

    public partial class Game
    {
        /// The core's floor plan (CoreLayouts.cs): one per run, a new one at each Campaign map reset (a new faction's map).
        public CoreLayoutId CoreLayout = CoreLayoutId.None;
        public int CoreLayoutsUsed;  // host: a bit per layout picked this run, so the Campaign's ten maps see all ten

        /// Host: the core gets its next floor plan; its crates go down with the next regular wave.
        void PickCoreLayout()
        {
            CoreLayout = CoreLayouts.Pick(sideRng, ref CoreLayoutsUsed, CoreLayout);
            expWorld = null;
            layoutFresh = true;
            DoLog("core layout: " + CoreLayouts.Name(CoreLayout));
        }

        long coreChestKey;  // host: the run, map and plan whose core chests are down (they come once a map)

        /// Host, as the core plan's crates go down (each boss cycle's first break; LayoutRules.cs PlaceLayoutCrates): its enemy pieces sleep
        /// where they were put, and (once a map) its chests stand where they were put. (Its sleeper and loot spots are retired, Docs/CleanSlate.md.)
        void PlaceCoreExtras(CoreLayoutId core)
        {
            if (!IsHost || !ExpandingOn)
                return;
            PlacePlanExtras(CoreLayouts.Expanded(core), CoreLayouts.ToWorld, (int)core, "the core", unchecked(expandSeed * 977L + MapNumber * 31L + (long)core));
        }

        /// Host: a plan's enemies (asleep, `PlantPlanEnemies`) and its chests (the core's, a boss arena's: BossArenaGame.cs), the chests once
        /// per `chestKey` (chest nodes: only in the Expanding arena, ExpansionGame.cs).
        void PlacePlanExtras(IEnumerable<int[]> pieces, Func<float, float, V2> at, int salt, string where, long chestKey)
        {
            if (!IsHost || !ExpandingOn)
                return;
            PlantPlanEnemies(pieces, at, salt, where);
            if (!ExpandingOn || coreChestKey == chestKey)
                return;
            coreChestKey = chestKey;
            foreach (var kv in CoreLayouts.Chests(pieces, at))
            {
                bool taken = false;
                foreach (var nd in Nodes)
                    taken |= nd.Kind == NodeKind.Chest && new V2(nd.X, nd.Y).DistanceTo(kv.Key) < 30f;
                if (!taken && kv.Value > 0 && kv.Value <= (int)ChestKind.Generic + 1)
                    AddRoomChestNode(kv.Key, where.Replace("the ", ""), (ChestKind)(kv.Value - 1));
            }
        }

        /// Client: the host's plan from Msg.ExpandState.
        void ReadCoreLayout(byte b)
        {
            var id = b < (byte)CoreLayoutId.None ? (CoreLayoutId)b : CoreLayoutId.None;
            if (id == CoreLayout)
                return;
            CoreLayout = id;
            expWorld = null;
            LayoutAge = 0f;
        }
    }
}
