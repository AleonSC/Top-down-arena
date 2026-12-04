using System;
using System.Collections.Generic;

namespace Arena
{
    /// The core's floor plans (Docs/Mockups/core-layouts.html): ten hand-made layouts for the
    /// Grid run's 2 x 1 cell core (1800 x 900, owner Dec 1: redrawn for it). Each keeps the 6 door spots and the boss gate's floor in the middle clear.
    /// Walls are the only hard obstacles (a pillar is a square wall block, one or two squares); every other obstacle is crates, always a
    /// pair, a 2 x 2 block, or a heavy pair. Everything sits on the core's own grid (CoreLayouts.Sq squares, the cells' size in the world): walls
    /// one square thick with their edges on grid lines, crates one to a square on its middle.
    public enum CoreLayoutId : byte { Colonnade, Citadel, CircuitBoard, Bastions, Terraces, ShatteredPlaza, HedgeMaze, Reactor, Trenches, Pinball, None }

    public class CoreLayout
    {
        public CoreLayoutId Id;
        public string Name, Blurb;
        /// The whole room (owner Dec 2: no mirroring), in the core's own frame (0..2400 x 0..1200, CoreLayouts.Sq squares): {0, x, y, w, h} wall,
        /// {1, x, y, r} pillar, {2, x, y} crate, {3, x, y} heavy crate; and since Dec 3 the Cell Editor's other things (`CoreLayouts.Sleeper` ...):
        /// {4, x, y} sleeper spot, {5, x, y} loot stash, {6, x, y, chest} chest (a `ChestKind` + 1), {7, x, y, w, h} pit, {8, x, y, r} round pit,
        /// {9, trap...} a set trap laid out as a `CellLayout.SetTraps` row (kind, x, y, w, h, phase[, motion, amount]) in the core's frame;
        /// {10, row...} a shifting wall (`CoreLayouts.Shifter`, ShiftingWalls.cs); {11, row...} a moving floor (`CoreLayouts.Floor`, MovingFloors.cs).
        public int[][] Pieces;
    }

    public static class CoreLayouts
    {
        /// The plans' frame (owner Dec 1: the core on the cells' grid): 24 x 12 squares of Sq units, a wall at least one square thick,
        /// crates on square middles. The frame's edges are the core walls' faces.
        public const int W = 2400, H = 1200, Sq = 100;
        /// The core in the world: 2 x 1 cells.
        public const int WorldW = 2 * Expansion.GridCell, WorldH = Expansion.GridCell;
        /// Laid out as its two cells are (owner Dec 2): each half of the frame is a cell's 12 x 12 squares (CellLayouts.Square, Inset px
        /// in off its lattice lines), with the gutter between the cells (two Insets, half a square) in the middle, so the core's floor
        /// lines up with every other cell's.
        public const float Inset = CellLayouts.Inset;
        public const float SquareW = CellLayouts.Square, SquareH = CellLayouts.Square;
        public static V2 InnerMin => new V2(Expansion.GridX0 + Inset, Expansion.GridY0 + Inset);
        public static V2 InnerMax => new V2(Expansion.GridX0 + WorldW - Inset, Expansion.GridY0 + WorldH - Inset);

        /// A point of the core's frame (0..W x 0..H) in the world.
        /// The left half goes in the left cell, the right half in the right one; the frame's middle line is the cells' lattice line
        /// (so anything across it spans the gutter).
        public static V2 ToWorld(float x, float y) => new V2(XToWorld(x), Expansion.GridY0 + Inset + y * SquareH / Sq);

        public static float XToWorld(float x)
        {
            const float half = W / 2f;
            if (Math.Abs(x - half) < 0.01f)
                return Expansion.GridX0 + Expansion.GridCell;
            return x < half ? Expansion.GridX0 + Inset + x * SquareW / Sq : Expansion.GridX0 + Expansion.GridCell + Inset + (x - half) * SquareW / Sq;
        }

        public const int GateClear = 350;      // nothing within this of the core's middle (the boss gate and the boss fight's floor), in the frame
        public const int LaneHalf = 150, LaneDeep = 350;  // each door spot's lane (the middle of each cell's side): this wide either side, this deep into the room

        static int[] P(params int[] v) => v;

        /// A piece's kind (its first number, `CoreLayout.Pieces`).
        public const int Wall = 0, Pillar = 1, Crate = 2, Heavy = 3, Sleeper = 4, Loot = 5, Chest = 6, Pit = 7, RoundPit = 8, Trap = 9;
        /// {10, shifting wall row...}: a shifting wall (Docs/ShiftingWalls.md), the piece after its kind laid out as a `CellLayout.Shifters`
        /// row (x, y, w, h, shape, move, pause, ease, offset, slide dir + distance, spin, MORPH stops) in the core's frame.
        public const int Shifter = 10;
        /// {11, moving floor row...}: a moving floor over a pit (Docs/MovingFloors.md), the piece after its kind laid out as a
        /// `CellLayout.Floors` row (floor kind, then a shifting wall's row) in the frame.
        public const int Floor = 11;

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

        /// The core frame's units in the world (a square is Sq, SquareW px).
        public const float FrameToWorld = SquareW / Sq;

        public static readonly CoreLayout[] All =
        {
            new CoreLayout { Id = CoreLayoutId.Colonnade, Name = "Colonnade", Blurb = "A nave of pillar rows leads from every door to the gate. Short screens and crate stacks make side aisles to flank down.",
                Pieces = new[] { P(2, 950, 50), P(2, 1450, 50), P(2, 950, 1150), P(2, 1450, 1150), P(2, 1050, 50), P(2, 1350, 50), P(2, 1050, 1150), P(2, 1350, 1150), P(0, 100, 100, 100, 100), P(0, 2200, 100, 100, 100), P(0, 100, 1000, 100, 100), P(0, 2200, 1000, 100, 100), P(0, 300, 100, 100, 100), P(0, 2000, 100, 100, 100), P(0, 300, 1000, 100, 100), P(0, 2000, 1000, 100, 100), P(0, 800, 100, 100, 100), P(0, 1500, 100, 100, 100), P(0, 800, 1000, 100, 100), P(0, 1500, 1000, 100, 100), P(0, 1000, 100, 100, 100), P(0, 1300, 100, 100, 100), P(0, 1000, 1000, 100, 100), P(0, 1300, 1000, 100, 100), P(0, 100, 300, 100, 100), P(0, 2200, 300, 100, 100), P(0, 100, 800, 100, 100), P(0, 2200, 800, 100, 100), P(0, 300, 300, 100, 100), P(0, 2000, 300, 100, 100), P(0, 300, 800, 100, 100), P(0, 2000, 800, 100, 100), P(0, 800, 300, 100, 100), P(0, 1500, 300, 100, 100), P(0, 800, 800, 100, 100), P(0, 1500, 800, 100, 100), P(0, 400, 400, 100, 100), P(0, 1900, 400, 100, 100), P(0, 400, 700, 100, 100), P(0, 1900, 700, 100, 100), P(2, 450, 550), P(2, 1950, 550), P(2, 450, 650), P(2, 1950, 650), P(2, 650, 550), P(2, 1750, 550), P(2, 650, 650), P(2, 1750, 650) } },
            new CoreLayout { Id = CoreLayoutId.Citadel, Name = "Citadel", Blurb = "Two broken rings of wall round the gate: an outer corner ring in each quarter and an inner ring open at the middle of the top and bottom, so the fight spirals in.",
                Pieces = new[] { P(0, 100, 100, 300, 100), P(0, 2000, 100, 300, 100), P(0, 100, 1000, 300, 100), P(0, 2000, 1000, 300, 100), P(0, 800, 100, 300, 100), P(0, 1300, 100, 300, 100), P(0, 800, 1000, 300, 100), P(0, 1300, 1000, 300, 100), P(0, 100, 200, 100, 100), P(0, 2200, 200, 100, 100), P(0, 100, 900, 100, 100), P(0, 2200, 900, 100, 100), P(2, 250, 250), P(2, 2150, 250), P(2, 250, 950), P(2, 2150, 950), P(2, 350, 250), P(2, 2050, 250), P(2, 350, 950), P(2, 2050, 950), P(0, 800, 200, 100, 100), P(0, 1500, 200, 100, 100), P(0, 800, 900, 100, 100), P(0, 1500, 900, 100, 100), P(0, 100, 300, 100, 100), P(0, 2200, 300, 100, 100), P(0, 100, 800, 100, 100), P(0, 2200, 800, 100, 100), P(0, 400, 400, 300, 100), P(0, 1700, 400, 300, 100), P(0, 400, 700, 300, 100), P(0, 1700, 700, 300, 100), P(3, 450, 550), P(3, 1950, 550), P(3, 450, 650), P(3, 1950, 650), P(3, 550, 550), P(3, 1850, 550), P(3, 550, 650), P(3, 1850, 650) } },
            new CoreLayout { Id = CoreLayoutId.CircuitBoard, Name = "Circuit Board", Blurb = "Thin traces wired between pads, a chip block on each side of the top middle. Lots of long sight lines broken at right angles.",
                Pieces = new[] { P(2, 50, 50), P(2, 2350, 50), P(2, 50, 1150), P(2, 2350, 1150), P(2, 150, 50), P(2, 2250, 50), P(2, 150, 1150), P(2, 2250, 1150), P(0, 100, 100, 300, 100), P(0, 2000, 100, 300, 100), P(0, 100, 1000, 300, 100), P(0, 2000, 1000, 300, 100), P(0, 800, 100, 400, 100), P(0, 1200, 100, 400, 100), P(0, 800, 1000, 400, 100), P(0, 1200, 1000, 400, 100), P(0, 300, 200, 100, 100), P(0, 2000, 200, 100, 100), P(0, 300, 900, 100, 100), P(0, 2000, 900, 100, 100), P(0, 800, 200, 100, 100), P(0, 1500, 200, 100, 100), P(0, 800, 900, 100, 100), P(0, 1500, 900, 100, 100), P(0, 100, 300, 200, 100), P(0, 2100, 300, 200, 100), P(0, 100, 800, 200, 100), P(0, 2100, 800, 200, 100), P(0, 800, 300, 100, 100), P(0, 1500, 300, 100, 100), P(0, 800, 800, 100, 100), P(0, 1500, 800, 100, 100), P(0, 400, 400, 200, 100), P(0, 1800, 400, 200, 100), P(0, 400, 700, 200, 100), P(0, 1800, 700, 200, 100), P(2, 450, 550), P(2, 1950, 550), P(2, 450, 650), P(2, 1950, 650), P(2, 550, 550), P(2, 1850, 550), P(2, 550, 650), P(2, 1850, 650) } },
            new CoreLayout { Id = CoreLayoutId.Bastions, Name = "Bastions", Blurb = "A walled fort in each quarter, open toward the gate, with crates inside to hold. Flank walls along the edges stop easy wraps round them.",
                Pieces = new[] { P(0, 100, 100, 300, 100), P(0, 2000, 100, 300, 100), P(0, 100, 1000, 300, 100), P(0, 2000, 1000, 300, 100), P(0, 800, 100, 300, 100), P(0, 1300, 100, 300, 100), P(0, 800, 1000, 300, 100), P(0, 1300, 1000, 300, 100), P(0, 100, 200, 100, 100), P(0, 2200, 200, 100, 100), P(0, 100, 900, 100, 100), P(0, 2200, 900, 100, 100), P(3, 250, 250), P(3, 2150, 250), P(3, 250, 950), P(3, 2150, 950), P(0, 300, 200, 100, 100), P(0, 2000, 200, 100, 100), P(0, 300, 900, 100, 100), P(0, 2000, 900, 100, 100), P(0, 800, 200, 100, 100), P(0, 1500, 200, 100, 100), P(0, 800, 900, 100, 100), P(0, 1500, 900, 100, 100), P(2, 950, 250), P(2, 1450, 250), P(2, 950, 950), P(2, 1450, 950), P(0, 100, 300, 100, 100), P(0, 2200, 300, 100, 100), P(0, 100, 800, 100, 100), P(0, 2200, 800, 100, 100), P(0, 800, 300, 100, 100), P(0, 1500, 300, 100, 100), P(0, 800, 800, 100, 100), P(0, 1500, 800, 100, 100), P(0, 400, 400, 300, 100), P(0, 1700, 400, 300, 100), P(0, 400, 700, 300, 100), P(0, 1700, 700, 300, 100), P(3, 450, 550), P(3, 1950, 550), P(3, 450, 650), P(3, 1950, 650) } },
            new CoreLayout { Id = CoreLayoutId.Terraces, Name = "Terraces", Blurb = "Stepped walls run like stairs down toward the gate, one big flight and one small per quarter. Every step is a corner to peek from.",
                Pieces = new[] { P(2, 950, 50), P(2, 1450, 50), P(2, 950, 1150), P(2, 1450, 1150), P(2, 1050, 50), P(2, 1350, 50), P(2, 1050, 1150), P(2, 1350, 1150), P(0, 100, 100, 200, 100), P(0, 2100, 100, 200, 100), P(0, 100, 1000, 200, 100), P(0, 2100, 1000, 200, 100), P(0, 800, 100, 200, 100), P(0, 1400, 100, 200, 100), P(0, 800, 1000, 200, 100), P(0, 1400, 1000, 200, 100), P(0, 200, 200, 200, 100), P(0, 2000, 200, 200, 100), P(0, 200, 900, 200, 100), P(0, 2000, 900, 200, 100), P(0, 900, 200, 100, 100), P(0, 1400, 200, 100, 100), P(0, 900, 900, 100, 100), P(0, 1400, 900, 100, 100), P(0, 300, 300, 100, 100), P(0, 2000, 300, 100, 100), P(0, 300, 800, 100, 100), P(0, 2000, 800, 100, 100), P(0, 400, 400, 200, 100), P(0, 1800, 400, 200, 100), P(0, 400, 700, 200, 100), P(0, 1800, 700, 200, 100), P(2, 650, 550), P(2, 1750, 550), P(2, 650, 650), P(2, 1750, 650), P(2, 750, 550), P(2, 1650, 550), P(2, 750, 650), P(2, 1650, 650) } },
            new CoreLayout { Id = CoreLayoutId.ShatteredPlaza, Name = "Shattered Plaza", Blurb = "Broken shards of wall in stepped diagonals and fallen pillar rubble. Each side reads differently.",
                Pieces = new[] { P(2, 950, 50), P(2, 1450, 1150), P(2, 1050, 50), P(2, 1350, 1150), P(0, 100, 100, 200, 100), P(0, 2100, 1000, 200, 100), P(0, 800, 100, 200, 100), P(0, 1400, 1000, 200, 100), P(0, 200, 200, 100, 100), P(0, 2100, 900, 100, 100), P(0, 900, 200, 100, 100), P(0, 1400, 900, 100, 100), P(2, 150, 350), P(2, 2250, 850), P(2, 250, 350), P(2, 2150, 850), P(0, 400, 400, 100, 100), P(0, 1900, 700, 100, 100), P(0, 400, 500, 200, 100), P(0, 1800, 600, 200, 100), P(2, 650, 650), P(2, 1750, 550), P(2, 550, 750), P(2, 1850, 450), P(0, 100, 800, 100, 100), P(0, 2200, 300, 100, 100), P(0, 800, 800, 100, 100), P(0, 1500, 300, 100, 100), P(0, 100, 900, 200, 100), P(0, 2100, 200, 200, 100), P(2, 950, 1050), P(2, 1450, 150), P(2, 1050, 1050), P(2, 1350, 150), P(2, 50, 1150), P(2, 2350, 50), P(2, 150, 1150), P(2, 2250, 50), P(2, 950, 1150), P(2, 1450, 50) } },
            new CoreLayout { Id = CoreLayoutId.HedgeMaze, Name = "Hedge Maze", Blurb = "A maze ring round an open middle. Crates sit in the dead ends; the gate floor stays clear for bosses.",
                Pieces = new[] { P(2, 1150, 50), P(2, 1250, 50), P(2, 1150, 1150), P(2, 1250, 1150), P(0, 200, 100, 200, 100), P(0, 2000, 100, 200, 100), P(0, 200, 1000, 200, 100), P(0, 2000, 1000, 200, 100), P(0, 800, 100, 400, 100), P(0, 1200, 100, 400, 100), P(0, 800, 1000, 400, 100), P(0, 1200, 1000, 400, 100), P(0, 100, 200, 100, 100), P(0, 2200, 200, 100, 100), P(0, 100, 900, 100, 100), P(0, 2200, 900, 100, 100), P(0, 900, 200, 100, 100), P(0, 1400, 200, 100, 100), P(0, 900, 900, 100, 100), P(0, 1400, 900, 100, 100), P(0, 100, 300, 100, 100), P(0, 2200, 300, 100, 100), P(0, 100, 800, 100, 100), P(0, 2200, 800, 100, 100), P(2, 250, 350), P(2, 2150, 350), P(2, 250, 850), P(2, 2150, 850), P(0, 300, 300, 100, 100), P(0, 2000, 300, 100, 100), P(0, 300, 800, 100, 100), P(0, 2000, 800, 100, 100), P(0, 400, 400, 300, 100), P(0, 1700, 400, 300, 100), P(0, 400, 700, 300, 100), P(0, 1700, 700, 300, 100), P(2, 750, 550), P(2, 1650, 550), P(2, 750, 650), P(2, 1650, 650) } },
            new CoreLayout { Id = CoreLayoutId.Reactor, Name = "Reactor", Blurb = "A ring of pillars round the gate like a reactor core, spokes out to the walls and a big coolant tower in each quarter.",
                Pieces = new[] { P(0, 100, 100, 200, 100), P(0, 2100, 100, 200, 100), P(0, 100, 1000, 200, 100), P(0, 2100, 1000, 200, 100), P(0, 800, 100, 100, 100), P(0, 1500, 100, 100, 100), P(0, 800, 1000, 100, 100), P(0, 1500, 1000, 100, 100), P(0, 100, 200, 200, 100), P(0, 2100, 200, 200, 100), P(0, 100, 900, 200, 100), P(0, 2100, 900, 200, 100), P(0, 900, 200, 100, 100), P(0, 1400, 200, 100, 100), P(0, 900, 900, 100, 100), P(0, 1400, 900, 100, 100), P(3, 150, 350), P(3, 2250, 350), P(3, 150, 850), P(3, 2250, 850), P(3, 250, 350), P(3, 2150, 350), P(3, 250, 850), P(3, 2150, 850), P(0, 800, 300, 100, 100), P(0, 1500, 300, 100, 100), P(0, 800, 800, 100, 100), P(0, 1500, 800, 100, 100), P(0, 600, 400, 100, 100), P(0, 1700, 400, 100, 100), P(0, 600, 700, 100, 100), P(0, 1700, 700, 100, 100), P(0, 400, 500, 100, 100), P(0, 1900, 500, 100, 100), P(0, 400, 600, 100, 100), P(0, 1900, 600, 100, 100), P(2, 650, 550), P(2, 1750, 550), P(2, 650, 650), P(2, 1750, 650), P(2, 750, 550), P(2, 1650, 550), P(2, 750, 650), P(2, 1650, 650) } },
            new CoreLayout { Id = CoreLayoutId.Trenches, Name = "Trenches", Blurb = "Long trench walls cross the room in staggered rows with gaps to push through. Crate lines sit behind each trench.",
                Pieces = new[] { P(2, 50, 50), P(2, 2350, 1150), P(2, 1050, 50), P(2, 1350, 1150), P(0, 100, 100, 300, 100), P(0, 2000, 1000, 300, 100), P(0, 800, 100, 300, 100), P(0, 1300, 1000, 300, 100), P(2, 150, 250), P(2, 2250, 950), P(2, 250, 250), P(2, 2150, 950), P(2, 850, 250), P(2, 1550, 950), P(2, 950, 250), P(2, 1450, 950), P(0, 300, 300, 100, 100), P(0, 2000, 800, 100, 100), P(0, 400, 400, 400, 100), P(0, 1600, 700, 400, 100), P(2, 650, 550), P(2, 1750, 650), P(2, 450, 650), P(2, 1950, 550), P(0, 400, 700, 400, 100), P(0, 1600, 400, 400, 100), P(0, 300, 800, 100, 100), P(0, 2000, 300, 100, 100), P(2, 150, 950), P(2, 2250, 250), P(2, 250, 950), P(2, 2150, 250), P(0, 100, 1000, 300, 100), P(0, 2000, 100, 300, 100), P(0, 800, 1000, 300, 100), P(0, 1300, 100, 300, 100), P(2, 50, 1150), P(2, 2350, 50), P(2, 1050, 1150), P(2, 1350, 50) } },
            new CoreLayout { Id = CoreLayoutId.Pinball, Name = "Pinball", Blurb = "Bumper pillars of every size and short deflector walls. Hard to line up shots, easy to dodge round: good for swarm waves.",
                Pieces = new[] { P(3, 50, 50), P(3, 2350, 50), P(3, 50, 1150), P(3, 2350, 1150), P(3, 150, 50), P(3, 2250, 50), P(3, 150, 1150), P(3, 2250, 1150), P(2, 250, 50), P(2, 2150, 50), P(2, 250, 1150), P(2, 2150, 1150), P(2, 350, 50), P(2, 2050, 50), P(2, 350, 1150), P(2, 2050, 1150), P(0, 200, 100, 100, 100), P(0, 2100, 100, 100, 100), P(0, 200, 1000, 100, 100), P(0, 2100, 1000, 100, 100), P(0, 800, 100, 100, 100), P(0, 1500, 100, 100, 100), P(0, 800, 1000, 100, 100), P(0, 1500, 1000, 100, 100), P(0, 1000, 100, 100, 100), P(0, 1300, 100, 100, 100), P(0, 1000, 1000, 100, 100), P(0, 1300, 1000, 100, 100), P(0, 100, 200, 100, 100), P(0, 2200, 200, 100, 100), P(0, 100, 900, 100, 100), P(0, 2200, 900, 100, 100), P(0, 900, 200, 100, 100), P(0, 1400, 200, 100, 100), P(0, 900, 900, 100, 100), P(0, 1400, 900, 100, 100), P(0, 200, 300, 200, 100), P(0, 2000, 300, 200, 100), P(0, 200, 800, 200, 100), P(0, 2000, 800, 200, 100), P(0, 600, 400, 100, 100), P(0, 1700, 400, 100, 100), P(0, 600, 700, 100, 100), P(0, 1700, 700, 100, 100), P(0, 400, 500, 100, 100), P(0, 1900, 500, 100, 100), P(0, 400, 600, 100, 100), P(0, 1900, 600, 100, 100), P(2, 650, 550), P(2, 1750, 550), P(2, 650, 650), P(2, 1750, 650), P(2, 750, 550), P(2, 1650, 550), P(2, 750, 650), P(2, 1650, 650) } },
        };

        public static CoreLayout Get(CoreLayoutId id) => id < CoreLayoutId.None ? All[(int)id] : null;

        public static string Name(CoreLayoutId id) => id < CoreLayoutId.None ? All[(int)id].Name : "";

        /// Every piece of the layout over the whole core, in the core's frame (a plan is the whole room since Dec 2; it was a
        /// quarter mirrored four ways, or a half turned 180 degrees: `Unfold` turns an old edit into a whole room).
        public static List<int[]> Expanded(CoreLayoutId id)
        {
            var l = Get(id);
            return l == null ? new List<int[]>() : new List<int[]>(l.Pieces);
        }

        /// An edit made before Dec 2 (the quarter, or the half for Shattered Plaza and Trenches) as the whole room it stood for.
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
                q[2] = p[0] == 0 ? H - p[2] - p[4] : H - p[2];
            return q;
        }

        /// The layout's walls and pillars in the world (the core's top-left corner is the lattice origin, GridRooms.cs).
        public static void AddSolids(List<Solid> to, CoreLayoutId id) => AddSolids(to, Expanded(id), ToWorld, FrameToWorld);

        /// The layout's crates in the world (they go down as props with each boss cycle's first wave, LayoutRules.cs).
        public static LayoutCrate[] Crates(CoreLayoutId id) => Crates(Expanded(id), ToWorld);

        /// The layout's pits in the world (World.Pits, Pits.cs): boxes and discs.
        public static void AddPits(List<Solid> to, CoreLayoutId id) => AddPits(to, Expanded(id), ToWorld, FrameToWorld);

        /// The middles of the layout's pieces of one kind in the world (sleeper spots, loot stashes).
        public static List<V2> Spots(CoreLayoutId id, int kind) => Spots(Expanded(id), kind, ToWorld);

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

        public static List<V2> Spots(IEnumerable<int[]> pieces, int kind, Func<float, float, V2> at)
        {
            var list = new List<V2>();
            foreach (var p in pieces)
                if (p[0] == kind)
                    list.Add(at(p[1], p[2]));
            return list;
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

        /// Host: the next layout, one not used yet this run (Used: a bit per layout; all ten used, they all come back).
        public static CoreLayoutId Pick(Random rng, ref int used, CoreLayoutId last)
        {
            if ((used & ((1 << All.Length) - 1)) == (1 << All.Length) - 1)
                used = 0;
            var pool = new List<CoreLayoutId>();
            for (int i = 0; i < All.Length; i++)
                if ((used & (1 << i)) == 0 && (CoreLayoutId)i != last)
                    pool.Add((CoreLayoutId)i);
            if (pool.Count == 0)
                pool.Add((CoreLayoutId)((((int)last) + 1) % All.Length));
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

        long coreChestKey;  // host: the run, map and plan whose core chests are down (they come once a map; sleepers and loot with every lot of crates)

        /// Host, as the core plan's crates go down (each boss cycle's first break; LayoutRules.cs PlaceLayoutCrates): its sleeper spots each
        /// get a sleeping group of the wave's faction, its loot spots a bonus loot stash, and (once a map) its chests stand where they were put.
        void PlaceCoreExtras(CoreLayoutId core)
        {
            if (!IsHost || !ExpandingOn)
                return;
            PlacePlanExtras(CoreLayouts.Expanded(core), CoreLayouts.ToWorld, (int)core, "the core", unchecked(expandSeed * 977L + MapNumber * 31L + (long)core));
        }

        /// Host: a plan's sleepers and loot (CoreLayouts' piece kinds; the core's, a boss arena's: BossArenaGame.cs), and its chests once per
        /// `chestKey` (chest nodes: only in the Expanding arena, ExpansionGame.cs).
        void PlacePlanExtras(IEnumerable<int[]> pieces, Func<float, float, V2> at, int salt, string where, long chestKey)
        {
            var roll = new DetRandom(expandSeed * 41 + Wave * 7 + salt);
            var sleepers = CoreLayouts.Spots(pieces, CoreLayouts.Sleeper, at);
            if (sleepers.Count > 0)
            {
                var pool = DormantPool(Wave);
                int size = DormantGroups.GroupSize(Wave);
                foreach (var mid in sleepers)
                {
                    var type = pool[roll.Int(pool.Count)];
                    for (int k = 0; k < size; k++)
                    {
                        var e = SpawnEnemyAt(type, DormantGroups.Spot(mid, k, size), 0f, 0);
                        e.Dormant = true;
                        e.Facing = (float)(roll.Float() * MathX.Tau);
                    }
                }
                DoLog(sleepers.Count + " dormant group(s) in " + where);
            }
            foreach (var spot in CoreLayouts.Spots(pieces, CoreLayouts.Loot, at))
                DropStash(spot, roll);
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
