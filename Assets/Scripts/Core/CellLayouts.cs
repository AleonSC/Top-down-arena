using System;
using System.Collections.Generic;

namespace Arena
{
    /// One hand-made layout for a single lattice cell (Docs/Mockups/cell-layouts.html): its walls, the slots where sleeping
    /// groups can stand and the slots where room traps can be. Numbers are cell-local, in the design frame (0..600, 50 px squares);
    /// a built cell is bigger (Expansion.GridCell), so `CellLayouts.ToWorld` scales them in. The chest always stands in the
    /// cell's middle (`RoomChests.CellMiddles`), so no wall touches it; the four door lanes (the middle of each side) stay open.
    public sealed class CellLayout
    {
        public string Name;
        public int[][] Walls;     // each: x, y, w, h
        public int[][] Sleepers;  // each: x, y (a sleeping group's middle)
        public int[][] Traps;     // each: x, y, wall (1: leans on a wall, so a turret is likelier there)
        public int[][] Loot;      // each: x, y (a bonus loot stash: gold, now and then vectors or a health orb; BonusLoot.cs)
        public int[][] Pits = new int[0][];  // each: x, y, w, h (a box) or x, y, r (a round pit): voids in the floor (Pits.cs)
        /// Traps set by hand in the Cell Editor (owner Dec 1): each kind (a `TrapKind`), x, y, w, h, phase. A spike plate or slow field is
        /// the box x, y, w, h (whole floor squares); a turret stands at x, y (w = h = 0) and goes into the nearest wall as a rolled one does;
        /// a laser runs from x, y to w, h (its two ends, not a size) and may carry two more: its motion (`LaserStill`, `LaserSweep`: slides
        /// back and forth `amount` px across itself, to its left as seen from x, y toward w, h for a plus amount; `LaserSpin`: turns about
        /// its middle, clockwise for a plus amount); phase (0/1) is a spike plate's or laser's half of the cycle. A layout
        /// with any takes exactly these (`RoomTraps.CellTraps`) instead of rolling its trap slots, and never rolls a variant.
        public int[][] SetTraps = new int[0][];
        /// The chest set by hand in the Cell Editor (owner Dec 1): 0 rolled as usual, -1 never one, or a `ChestKind` + 1: a room built over
        /// this cell always holds that chest in the cell's middle (`Game.PlaceSetChests`), in place of its rolled room chest.
        public int Chest;
        /// Chests set by hand anywhere in the cell (Cell Editor CHEST tool, owner Dec 1): each a `ChestKind` + 1, x, y. A room built over the cell
        /// holds every one where it was put (`Game.PlaceSetChests`, kept off the cell's middle by `Expansion.NodeSpotIn`), in place of its rolled chest.
        public int[][] Chests = new int[0][];

        /// Its content sets (Docs/CellContentSets.md, owner Dec 4): other contents (traps, enemies, loot) for the same walls, each tagged for
        /// a mystery tier or a piece's modifiers and weighted. A room picks one by its job (`CellLayouts.PickSets`); the fields above are the
        /// BASE contents, used when no set fits.
        public CellSet[] Sets = new CellSet[0];

        /// The Cell Editor only: which set the content fields hold while it is being edited (-1: the base). Its contents and the base's are
        /// swapped (`CellSets.Swap`); `CellSets.Canonical` swaps them back, and every save does.
        public int ActiveSet = -1;

        /// Made in the Cell Editor (owner Dec 3, Docs/CellDesigner.md "Cell pile"): one of your cells, listed under MINE; a new one starts
        /// kept out of the old roll (`RoomDesigns.NoRoll`), for your hand-made rooms.
        public bool Made;

        /// A cell cut from a whole room (owner Dec 3, `RoomWhole.Split`): the sides that open onto the room's other cells (1 top, 2 bottom,
        /// 4 left, 8 right). Open floor in its room, so the problem check keeps no door lane or doorway there (`CellLayoutEdits.ProblemsAt`).
        public int Seams;

        public const int ChestNever = -1;

        /// A set-trap row that rolls (owner Dec 3): a floor area that each time the room is built becomes a spike plate, a slow field or a
        /// turret by its own odds, or stays empty: { TrapOdds, x, y, w, h, beat, spike %, slow %, turret % } (`RoomTraps.SetTrapsOf`).
        public const int TrapOdds = 9;
        public const int LaserStill = 0, LaserSweep = 1, LaserSpin = 2;

        /// Enemies set by hand in the Cell Editor (owner Dec 1): each a kind, a spot and how many. A room built over the cell plants exactly
        /// these, asleep, in place of the sleeping groups its sleeper spots would roll (`Game.PlantDormantGroups`). Saved by name
        /// (`EnemyType` numbers move as ids are added).
        public SetSpawn[] Spawns = new SetSpawn[0];

        /// Shifting walls (Docs/ShiftingWalls.md, owner Dec 3): walls with motion. Each a row as `ShiftingWalls` lays it out: x, y, w, h, shape,
        /// move, pause, ease, offset (ms), slide dir + distance, spin step, then the MORPH stops as shape, w, h triples. Kept apart from
        /// `Walls` (the static walls, their grids and the steering corner graph never see them); built by `ShiftingWalls.AddCell`.
        public int[][] Shifters = new int[0][];
        /// Moving floors over the pits (Docs/MovingFloors.md): each its kind, then a shifting wall's row (`FloorRows`); built by `FloorRows.AddCell`.
        public int[][] Floors = new int[0][];
    }

    /// One set enemy spawn (`CellLayout.Spawns`): `Count` of `Type`, asleep round cell-local (X, Y). A faction spawn (`Basic` set) has no
    /// type of its own: it is the faction's enemy of its `Role` for the wave the room is built on (`Game.FactionRoleType`, FactionRoles.cs),
    /// saved as `Basic` for the basic enemy (`SetSpawn.BasicName`) or `Faction` + the role (`FactionGuard`).
    public struct SetSpawn
    {
        public const string BasicName = "Basic", FactionPrefix = "Faction";
        public EnemyType Type;
        public int X, Y, Count;
        public bool Basic;        // a faction spawn: the current faction's enemy of `Role`
        public FactionRole Role;  // (Basic: the faction's basic enemy)
        public SetSpawn(EnemyType type, int x, int y, int count) { Type = type; X = x; Y = y; Count = count; Basic = false; Role = FactionRole.Basic; }
        public static SetSpawn BasicAt(int x, int y, int count) => RoleAt(FactionRole.Basic, x, y, count);
        /// The current faction's enemy of role `r`.
        public static SetSpawn RoleAt(FactionRole r, int x, int y, int count) => new SetSpawn(default(EnemyType), x, y, count) { Basic = true, Role = r };
        /// The same spawn at another spot.
        public SetSpawn At(int x, int y) => new SetSpawn(Type, x, y, Count) { Basic = Basic, Role = Role };
        /// The same spot with this many.
        public SetSpawn WithCount(int count) => new SetSpawn(Type, X, Y, count) { Basic = Basic, Role = Role };
        /// Its name in a save: the enemy's, `Basic` or `Faction<Role>`.
        public string SaveName => !Basic ? Type.ToString() : Role == FactionRole.Basic ? BasicName : FactionPrefix + FactionRoles.Name(Role);
        /// A save name back to a faction spawn's role (false: not one).
        public static bool TryRole(string name, out FactionRole r)
        {
            r = FactionRole.Basic;
            if (name == BasicName)
                return true;
            return name.StartsWith(FactionPrefix) && Enum.TryParse(name.Substring(FactionPrefix.Length), out r) && Enum.IsDefined(typeof(FactionRole), r) && r != FactionRole.Basic;
        }
    }

    /// The layouts that replace the random obstacles in grid rooms (owner Nov 20): `Pick` seeds one per cell from its place on
    /// the lattice, so every machine builds the same room. Rooms off the lattice keep `Expansion.AddCover`.
    public static partial class CellLayouts
    {
        /// The design frame layouts are drawn in (0..Cell, 50 px squares: RoomTraps.Tile); the Cell Editor and the trap rolls work in it.
        public const int Cell = 600;

        /// A built cell (owner Dec 1): Expansion.GridCell apart, its walls take Inset px each side of the cell line (half a wall, a gutter
        /// between cells), and the design frame fills the rest: a design square (50 px) is Square px in the world. Owner Dec 2: the gutter
        /// is half a square wide (one floor tile) and a wall that thick (Rooms.WallT), so a cell is 12 squares of 72 px plus 18 px each side.
        public const float Square = Expansion.GridCell / 12.5f, Inset = Square / 4f, Inner = Expansion.GridCell - 2f * Inset;
        public const float Scale = Inner / (float)Cell;

        /// A design-frame point of the cell whose top-left corner (its lattice corner) is o, in the world.
        public static V2 ToWorld(V2 o, float x, float y) => new V2(o.X + Inset + x * Scale, o.Y + Inset + y * Scale);

        /// A design-frame box (x, y, w, h) of the cell at o, as a world box.
        public static Solid BoxToWorld(V2 o, int[] w) => World.Box(o.X + Inset + w[0] * Scale, o.Y + Inset + w[1] * Scale, o.X + Inset + (w[0] + w[2]) * Scale, o.Y + Inset + (w[1] + w[3]) * Scale);

        /// A world point back in the design frame of the cell at o.
        public static V2 ToDesign(V2 o, V2 p) => new V2((p.X - o.X - Inset) / Scale, (p.Y - o.Y - Inset) / Scale);

        /// Does a wall (x, y, w, h, cell-local) reach into one of the cell's four doorways: the door's width (Rooms.DoorW, in the middle of a
        /// side) a square deep? A wall beside a door ends flush with its edge, so the door's frame and the wall line up.
        /// `seams` (1 top, 2 bottom, 4 left, 8 right): sides open onto another cell of a whole room (RoomWhole.cs), with no doorway.
        public static bool InDoorway(int[] w) => InDoorway(w, 0);

        public static bool InDoorway(int[] w, int seams)
        {
            float d0 = (Cell - Rooms.DoorW) / 2f, d1 = (Cell + Rooms.DoorW) / 2f, deep = RoomTraps.Tile;
            int x0 = w[0], y0 = w[1], x1 = w[0] + w[2], y1 = w[1] + w[3];
            bool acrossX = x0 < d1 && x1 > d0, acrossY = y0 < d1 && y1 > d0;
            return (acrossX && ((y0 < deep && (seams & 1) == 0) || (y1 > Cell - deep && (seams & 2) == 0)))
                || (acrossY && ((x0 < deep && (seams & 4) == 0) || (x1 > Cell - deep && (seams & 8) == 0)));
        }

        static int[] W(int x, int y, int w, int h) => new[] { x, y, w, h };
        static int[] P(int x, int y) => new[] { x, y };
        static int[] T(int x, int y, int wall) => new[] { x, y, wall };
        static int[] Turret(int x, int y) => new[] { (int)TrapKind.Turret, x, y, 0, 0, 0 };                                    // set traps (`CellLayout.SetTraps`)
        static int[] Spike(int x, int y, int w, int h, int phase) => new[] { (int)TrapKind.Spike, x, y, w, h, phase };
        static int[] Slow(int x, int y, int w, int h) => new[] { (int)TrapKind.Slow, x, y, w, h, 0 };
        static int[] Odds(int x, int y, int w, int h, int beat, int spike, int slow, int turret) => new[] { CellLayout.TrapOdds, x, y, w, h, beat, spike, slow, turret };  // (a trap square that rolls by its odds)
        static int[] Laser(int x0, int y0, int x1, int y1, int phase, int motion = 0, int amount = 0)
            => motion == 0 ? new[] { (int)TrapKind.Laser, x0, y0, x1, y1, phase } : new[] { (int)TrapKind.Laser, x0, y0, x1, y1, phase, motion, amount };
        static SetSpawn S(EnemyType type, int x, int y, int count) => new SetSpawn(type, x, y, count);                       // set enemies (`CellLayout.Spawns`)
        static SetSpawn SBasic(int x, int y, int count) => SetSpawn.BasicAt(x, y, count);                                    // (the faction's basic enemy)
        static SetSpawn SRole(FactionRole r, int x, int y, int count) => SetSpawn.RoleAt(r, x, y, count);                    // (the faction's enemy of a role)
        static int[] Ch(ChestKind kind, int x, int y) => new[] { (int)kind + 1, x, y };                                          // set chests (`CellLayout.Chests`)
        static int[] Floor(params int[] row) => row;                                                                            // moving floors (`CellLayout.Floors`, MovingFloors.cs)
        static int[] Shift(params int[] row) => row;                                                                            // shifting walls (`CellLayout.Shifters`, ShiftingWalls.cs)

        public static CellLayout[] All =  // (the Cell Editor adds your cells at the end: `Add`)
        {
            new CellLayout { Name = "Open Plaza",
                Walls = new[] { W(50, 50, 50, 50), W(500, 500, 50, 50) },
                Sleepers = new[] { P(130, 130), P(470, 470) },
                Traps = new[] { T(300, 150, 0), T(300, 450, 0), T(160, 300, 0), T(440, 300, 0) },
                Loot = new[] { P(470, 130) },
                Sets = new[] {
                    new CellSet { Tag = SetTag.Combat, Sleepers = new[] { P(130, 130), P(470, 470), P(60, 540) }, Traps = new[] { T(300, 150, 0), T(300, 450, 0), T(160, 300, 0), T(440, 300, 0), T(60, 400, 0) }, Loot = new[] { P(470, 130) } },
                    new CellSet { Tag = SetTag.Loot, Sleepers = new[] { P(130, 130), P(470, 470) }, Traps = new[] { T(300, 150, 0), T(300, 450, 0), T(160, 300, 0), T(440, 300, 0) }, Loot = new[] { P(470, 130), P(60, 400) }, Chests = new[] { Ch(ChestKind.Gold, 60, 540) } } } },
            new CellLayout { Name = "Four Pillars",
                Walls = new[] { W(150, 150, 50, 50), W(400, 150, 50, 50), W(150, 400, 50, 50), W(400, 400, 50, 50) },
                Sleepers = new[] { P(120, 120), P(480, 480) },
                Traps = new[] { T(300, 60, 1), T(300, 540, 1), T(300, 200, 0), T(300, 400, 0) },
                Loot = new[] { P(480, 120) },
                Sets = new[] {
                    new CellSet { Tag = SetTag.Combat, Sleepers = new[] { P(120, 120), P(480, 480), P(60, 470) }, Traps = new[] { T(300, 60, 1), T(300, 540, 1), T(300, 200, 0), T(300, 400, 0), T(140, 300, 0) }, Loot = new[] { P(480, 120) } },
                    new CellSet { Tag = SetTag.Loot, Sleepers = new[] { P(120, 120), P(480, 480) }, Traps = new[] { T(300, 60, 1), T(300, 540, 1), T(300, 200, 0), T(300, 400, 0) }, Loot = new[] { P(480, 120), P(60, 500) }, Chests = new[] { Ch(ChestKind.Gold, 150, 270) } } } },
            new CellLayout { Name = "Vault",
                Walls = new[] { W(200, 200, 200, 50), W(200, 350, 200, 50) },
                Sleepers = new[] { P(120, 120), P(480, 120) },
                Traps = new[] { T(100, 300, 1), T(500, 300, 1), T(300, 130, 0), T(300, 470, 0) },
                Loot = new[] { P(480, 490) },
                Sets = new[] {
                    new CellSet { Tag = SetTag.Combat, Sleepers = new[] { P(120, 120), P(480, 120), P(60, 540) }, Traps = new[] { T(100, 300, 1), T(500, 300, 1), T(300, 130, 0), T(300, 470, 0), T(160, 430, 1) }, Loot = new[] { P(480, 490) } },
                    new CellSet { Tag = SetTag.Loot, Sleepers = new[] { P(120, 120), P(480, 120) }, Traps = new[] { T(100, 300, 1), T(500, 300, 1), T(300, 130, 0), T(300, 470, 0) }, Loot = new[] { P(480, 490), P(170, 390) }, Chests = new[] { Ch(ChestKind.Gold, 110, 490) } } } },
            new CellLayout { Name = "Side Alcoves",
                Walls = new[] { W(150, 150, 300, 50), W(150, 400, 300, 50) },
                Sleepers = new[] { P(110, 300), P(490, 300) },
                Traps = new[] { T(300, 60, 1), T(300, 540, 1), T(200, 300, 0), T(400, 300, 0) },
                Loot = new[] { P(490, 490) },
                Sets = new[] {
                    new CellSet { Tag = SetTag.Combat, Sleepers = new[] { P(110, 300), P(490, 300), P(60, 60) }, Traps = new[] { T(300, 60, 1), T(300, 540, 1), T(200, 300, 0), T(400, 300, 0), T(60, 540, 0) }, Loot = new[] { P(490, 490) } },
                    new CellSet { Tag = SetTag.Loot, Sleepers = new[] { P(110, 300), P(490, 300) }, Traps = new[] { T(300, 60, 1), T(300, 540, 1), T(200, 300, 0), T(400, 300, 0) }, Loot = new[] { P(490, 490), P(60, 540) }, Chests = new[] { Ch(ChestKind.Gold, 150, 60) } } } },
            new CellLayout { Name = "Corner Nooks",
                Walls = new[] { W(50, 50, 100, 50), W(50, 50, 50, 100), W(450, 50, 100, 50), W(500, 50, 50, 100), W(50, 500, 100, 50), W(50, 450, 50, 100), W(450, 500, 100, 50), W(500, 450, 50, 100) },
                Sleepers = new[] { P(145, 145), P(455, 455) },
                Traps = new[] { T(300, 150, 0), T(300, 450, 0), T(150, 300, 0), T(450, 300, 0), T(300, 60, 1) },
                Loot = new[] { P(475, 125), P(125, 475) },
                Sets = new[] {
                    new CellSet { Tag = SetTag.Combat, Sleepers = new[] { P(145, 145), P(455, 455), P(210, 390) }, Traps = new[] { T(300, 150, 0), T(300, 450, 0), T(150, 300, 0), T(450, 300, 0), T(300, 60, 1), T(390, 210, 0) }, Loot = new[] { P(475, 125), P(125, 475) } },
                    new CellSet { Tag = SetTag.Loot, Sleepers = new[] { P(145, 145), P(455, 455) }, Traps = new[] { T(300, 150, 0), T(300, 450, 0), T(150, 300, 0), T(450, 300, 0), T(300, 60, 1) }, Loot = new[] { P(475, 125), P(125, 475), P(390, 210) }, Chests = new[] { Ch(ChestKind.Gold, 120, 390) } } } },
            new CellLayout { Name = "Crossfire",
                Walls = new[] { W(150, 150, 250, 50), W(200, 400, 250, 50) },
                Sleepers = new[] { P(120, 120), P(120, 480) },
                Traps = new[] { T(540, 100, 1), T(540, 500, 1), T(225, 275, 0), T(225, 325, 0) },
                Loot = new[] { P(500, 120) },
                Sets = new[] {
                    new CellSet { Tag = SetTag.Combat, Sleepers = new[] { P(120, 120), P(120, 480), P(440, 320) }, Traps = new[] { T(540, 100, 1), T(540, 500, 1), T(225, 275, 0), T(225, 325, 0), T(340, 490, 1) }, Loot = new[] { P(500, 120) } },
                    new CellSet { Tag = SetTag.Loot, Sleepers = new[] { P(120, 120), P(120, 480) }, Traps = new[] { T(540, 100, 1), T(540, 500, 1), T(225, 275, 0), T(225, 325, 0) }, Loot = new[] { P(500, 120), P(490, 310) }, Chests = new[] { Ch(ChestKind.Gold, 350, 500) } } } },
            new CellLayout { Name = "Maze Lite",
                Walls = new[] { W(100, 100, 200, 50), W(300, 100, 50, 150), W(300, 350, 50, 150), W(300, 450, 200, 50), W(100, 250, 50, 100), W(450, 250, 50, 100) },
                Sleepers = new[] { P(110, 70), P(480, 535) },
                Traps = new[] { T(60, 300, 1), T(540, 300, 1), T(210, 300, 0), T(400, 300, 0) },
                Loot = new[] { P(520, 80) },
                Sets = new[] {
                    new CellSet { Tag = SetTag.Combat, Sleepers = new[] { P(110, 70), P(480, 535), P(130, 540) }, Traps = new[] { T(60, 300, 1), T(540, 300, 1), T(210, 300, 0), T(400, 300, 0), T(260, 450, 1) }, Loot = new[] { P(520, 80) } },
                    new CellSet { Tag = SetTag.Loot, Sleepers = new[] { P(110, 70), P(480, 535) }, Traps = new[] { T(60, 300, 1), T(540, 300, 1), T(210, 300, 0), T(400, 300, 0) }, Loot = new[] { P(520, 80), P(130, 540) }, Chests = new[] { Ch(ChestKind.Gold, 400, 160) } } } },
            new CellLayout { Name = "Pillar Field",
                Walls = new[] { W(100, 100, 50, 50), W(250, 100, 50, 50), W(400, 100, 50, 50), W(100, 250, 50, 50), W(400, 250, 50, 50), W(100, 400, 50, 50), W(250, 400, 50, 50), W(400, 400, 50, 50) },
                Sleepers = new[] { P(200, 200), P(355, 355), P(200, 400) },
                Traps = new[] { T(300, 60, 1), T(300, 540, 1), T(60, 300, 1), T(210, 330, 0), T(380, 330, 0) },
                Loot = new[] { P(400, 200) },
                Sets = new[] {
                    new CellSet { Tag = SetTag.Combat, Sleepers = new[] { P(200, 200), P(355, 355), P(200, 400), P(540, 510) }, Traps = new[] { T(300, 60, 1), T(300, 540, 1), T(60, 300, 1), T(210, 330, 0), T(380, 330, 0), T(60, 60, 1) }, Loot = new[] { P(400, 200) } },
                    new CellSet { Tag = SetTag.Loot, Sleepers = new[] { P(200, 200), P(355, 355), P(200, 400) }, Traps = new[] { T(300, 60, 1), T(300, 540, 1), T(60, 300, 1), T(210, 330, 0), T(380, 330, 0) }, Loot = new[] { P(400, 200), P(540, 510) }, Chests = new[] { Ch(ChestKind.Gold, 540, 200) } } } },
            new CellLayout { Name = "Bunker",
                Walls = new[] { W(150, 150, 300, 50), W(150, 400, 300, 50), W(150, 200, 50, 50), W(150, 350, 50, 50), W(400, 200, 50, 50), W(400, 350, 50, 50) },
                Sleepers = new[] { P(120, 120), P(480, 120), P(120, 480) },
                Traps = new[] { T(300, 60, 1), T(300, 540, 1), T(75, 300, 0), T(525, 300, 0) },
                Loot = new[] { P(520, 520) },
                Sets = new[] {
                    new CellSet { Tag = SetTag.Combat, Sleepers = new[] { P(120, 120), P(480, 120), P(120, 480), P(210, 300) }, Traps = new[] { T(300, 60, 1), T(300, 540, 1), T(75, 300, 0), T(525, 300, 0), T(390, 290, 1) }, Loot = new[] { P(520, 520) } },
                    new CellSet { Tag = SetTag.Loot, Sleepers = new[] { P(120, 120), P(480, 120), P(120, 480) }, Traps = new[] { T(300, 60, 1), T(300, 540, 1), T(75, 300, 0), T(525, 300, 0) }, Loot = new[] { P(520, 520), P(480, 410) }, Chests = new[] { Ch(ChestKind.Gold, 410, 540) } } } },
            new CellLayout { Name = "Barricades",
                Walls = new[] { W(50, 100, 350, 50), W(200, 200, 350, 50), W(50, 400, 350, 50) },
                Sleepers = new[] { P(120, 330), P(480, 480) },
                Traps = new[] { T(60, 60, 1), T(540, 540, 1), T(430, 330, 0), T(150, 325, 0) },
                Loot = new[] { P(500, 310) },
                Sets = new[] {
                    new CellSet { Tag = SetTag.Combat, Sleepers = new[] { P(120, 330), P(480, 480), P(430, 60) }, Traps = new[] { T(60, 60, 1), T(540, 540, 1), T(430, 330, 0), T(150, 325, 0), T(200, 540, 0) }, Loot = new[] { P(500, 310) } },
                    new CellSet { Tag = SetTag.Loot, Sleepers = new[] { P(120, 330), P(480, 480) }, Traps = new[] { T(60, 60, 1), T(540, 540, 1), T(430, 330, 0), T(150, 325, 0) }, Loot = new[] { P(500, 310), P(200, 540) }, Chests = new[] { Ch(ChestKind.Gold, 450, 110) } } } },
            new CellLayout { Name = "Diagonal Cross",
                Walls = new[] { W(150, 150, 50, 50), W(400, 150, 50, 50), W(150, 400, 50, 50), W(400, 400, 50, 50), W(200, 200, 50, 50), W(350, 200, 50, 50), W(200, 350, 50, 50), W(350, 350, 50, 50) },
                Sleepers = new[] { P(300, 120), P(300, 480), P(120, 300), P(480, 300) },
                Traps = new[] { T(125, 300, 0), T(475, 300, 0), T(300, 125, 0), T(300, 475, 0) },
                Loot = new[] { P(175, 230) },
                Sets = new[] {
                    new CellSet { Tag = SetTag.Combat, Sleepers = new[] { P(300, 120), P(300, 480), P(120, 300), P(480, 300), P(60, 540) }, Traps = new[] { T(125, 300, 0), T(475, 300, 0), T(300, 125, 0), T(300, 475, 0), T(540, 60, 0) }, Loot = new[] { P(175, 230) } },
                    new CellSet { Tag = SetTag.Loot, Sleepers = new[] { P(300, 120), P(300, 480), P(120, 300), P(480, 300) }, Traps = new[] { T(125, 300, 0), T(475, 300, 0), T(300, 125, 0), T(300, 475, 0) }, Loot = new[] { P(175, 230), P(540, 60) }, Chests = new[] { Ch(ChestKind.Gold, 60, 540) } } } },
            new CellLayout { Name = "Fortress Corners",
                Walls = new[] { W(50, 50, 150, 50), W(50, 50, 50, 150), W(400, 50, 150, 50), W(500, 50, 50, 150), W(50, 500, 150, 50), W(50, 400, 50, 150), W(400, 500, 150, 50), W(500, 400, 50, 150), W(250, 200, 100, 50), W(250, 350, 100, 50) },
                Sleepers = new[] { P(140, 140), P(460, 460) },
                Traps = new[] { T(300, 130, 0), T(300, 470, 0), T(130, 300, 0), T(470, 300, 0) },
                Loot = new[] { P(480, 135), P(135, 465) },
                Sets = new[] {
                    new CellSet { Tag = SetTag.Combat, Sleepers = new[] { P(140, 140), P(460, 460), P(400, 210) }, Traps = new[] { T(300, 130, 0), T(300, 470, 0), T(130, 300, 0), T(470, 300, 0), T(210, 380, 1) }, Loot = new[] { P(480, 135), P(135, 465) } },
                    new CellSet { Tag = SetTag.Loot, Sleepers = new[] { P(140, 140), P(460, 460) }, Traps = new[] { T(300, 130, 0), T(300, 470, 0), T(130, 300, 0), T(470, 300, 0) }, Loot = new[] { P(480, 135), P(135, 465), P(210, 380) }, Chests = new[] { Ch(ChestKind.Gold, 400, 190) } } } },
            new CellLayout { Name = "Corner Closets",
                Walls = new[] { W(150, 0, 50, 200), W(0, 150, 50, 50), W(400, 400, 50, 200), W(550, 400, 50, 50) },  // (each closet's wall flush with the door beside it, Rooms.DoorW)
                Sleepers = new[] { P(124, 124), P(476, 476) },
                Traps = new[] { T(300, 60, 1), T(300, 540, 1), T(200, 325, 0), T(400, 275, 0) },
                Loot = new[] { P(500, 110), P(110, 500) },
                Sets = new[] {
                    new CellSet { Tag = SetTag.Combat, Sleepers = new[] { P(124, 124), P(476, 476), P(270, 200) }, Traps = new[] { T(300, 60, 1), T(300, 540, 1), T(200, 325, 0), T(400, 275, 0), T(330, 400, 0) }, Loot = new[] { P(500, 110), P(110, 500) } },
                    new CellSet { Tag = SetTag.Loot, Sleepers = new[] { P(124, 124), P(476, 476) }, Traps = new[] { T(300, 60, 1), T(300, 540, 1), T(200, 325, 0), T(400, 275, 0) }, Loot = new[] { P(500, 110), P(110, 500), P(250, 180) }, Chests = new[] { Ch(ChestKind.Gold, 100, 250) } } } },
            new CellLayout { Name = "Vault Room",
                Walls = new[] { W(150, 150, 300, 50), W(150, 400, 300, 50), W(150, 200, 50, 50), W(150, 350, 50, 50), W(400, 200, 50, 50), W(400, 350, 50, 50) },
                Sleepers = new[] { P(100, 100), P(500, 500) },
                Traps = new[] { T(300, 60, 1), T(300, 540, 1), T(90, 300, 0), T(510, 300, 0) },
                Loot = new[] { P(500, 100), P(100, 500) },
                Sets = new[] {
                    new CellSet { Tag = SetTag.Combat, Sleepers = new[] { P(100, 100), P(500, 500), P(210, 300) }, Traps = new[] { T(300, 60, 1), T(300, 540, 1), T(90, 300, 0), T(510, 300, 0), T(390, 290, 1) }, Loot = new[] { P(500, 100), P(100, 500) } },
                    new CellSet { Tag = SetTag.Loot, Sleepers = new[] { P(100, 100), P(500, 500) }, Traps = new[] { T(300, 60, 1), T(300, 540, 1), T(90, 300, 0), T(510, 300, 0) }, Loot = new[] { P(500, 100), P(100, 500), P(210, 120) }, Chests = new[] { Ch(ChestKind.Gold, 210, 300) } } } },
            new CellLayout { Name = "Barracks",
                Walls = new[] { W(0, 150, 250, 50), W(350, 150, 250, 50) },  // (flush with the side doors, Rooms.DoorW)
                Sleepers = new[] { P(130, 100), P(470, 100) },
                Traps = new[] { T(60, 400, 1), T(540, 400, 1), T(300, 420, 0), T(200, 320, 0) },
                Loot = new[] { P(500, 500), P(100, 500) },
                Sets = new[] {
                    new CellSet { Tag = SetTag.Combat, Sleepers = new[] { P(130, 100), P(470, 100), P(300, 160) }, Traps = new[] { T(60, 400, 1), T(540, 400, 1), T(300, 420, 0), T(200, 320, 0), T(410, 290, 0) }, Loot = new[] { P(500, 500), P(100, 500) } },
                    new CellSet { Tag = SetTag.Loot, Sleepers = new[] { P(130, 100), P(470, 100) }, Traps = new[] { T(60, 400, 1), T(540, 400, 1), T(300, 420, 0), T(200, 320, 0) }, Loot = new[] { P(500, 500), P(100, 500), P(300, 120) }, Chests = new[] { Ch(ChestKind.Gold, 500, 250) } } } },
            new CellLayout { Name = "Corner Vaults",
                Walls = new[] { W(150, 0, 50, 200), W(0, 150, 50, 50), W(400, 0, 50, 200), W(550, 150, 50, 50), W(150, 400, 50, 200), W(0, 400, 50, 50), W(400, 400, 50, 200), W(550, 400, 50, 50) },  // (each vault's wall flush with the door beside it, Rooms.DoorW)
                Sleepers = new[] { P(124, 124), P(476, 476) },
                Traps = new[] { T(300, 60, 1), T(300, 540, 1), T(150, 300, 0), T(450, 300, 0) },
                Loot = new[] { P(476, 124), P(124, 476) },
                Sets = new[] {
                    new CellSet { Tag = SetTag.Combat, Sleepers = new[] { P(124, 124), P(476, 476), P(280, 210) }, Traps = new[] { T(300, 60, 1), T(300, 540, 1), T(150, 300, 0), T(450, 300, 0), T(280, 390, 0) }, Loot = new[] { P(476, 124), P(124, 476) } },
                    new CellSet { Tag = SetTag.Loot, Sleepers = new[] { P(124, 124), P(476, 476) }, Traps = new[] { T(300, 60, 1), T(300, 540, 1), T(150, 300, 0), T(450, 300, 0) }, Loot = new[] { P(476, 124), P(124, 476), P(250, 420) }, Chests = new[] { Ch(ChestKind.Gold, 270, 180) } } } },
            new CellLayout { Name = "Hall & Alcoves",
                Walls = new[] { W(0, 150, 250, 50), W(350, 150, 250, 50), W(0, 400, 250, 50), W(350, 400, 250, 50) },
                Sleepers = new[] { P(130, 90), P(470, 90) },
                Traps = new[] { T(60, 300, 1), T(540, 300, 1), T(200, 300, 0), T(400, 300, 0) },
                Loot = new[] { P(130, 510), P(470, 510) },
                Sets = new[] {
                    new CellSet { Tag = SetTag.Combat, Sleepers = new[] { P(130, 90), P(470, 90), P(300, 150) }, Traps = new[] { T(60, 300, 1), T(540, 300, 1), T(200, 300, 0), T(400, 300, 0), T(300, 450, 1) }, Loot = new[] { P(130, 510), P(470, 510) } },
                    new CellSet { Tag = SetTag.Loot, Sleepers = new[] { P(130, 90), P(470, 90) }, Traps = new[] { T(60, 300, 1), T(540, 300, 1), T(200, 300, 0), T(400, 300, 0) }, Loot = new[] { P(130, 510), P(470, 510), P(300, 480) }, Chests = new[] { Ch(ChestKind.Gold, 300, 110) } } } },
            new CellLayout { Name = "Safe Room",
                Walls = new[] { W(150, 150, 300, 50), W(150, 150, 50, 300), W(400, 150, 50, 300), W(150, 400, 100, 50), W(350, 400, 100, 50) },
                Sleepers = new[] { P(100, 100), P(500, 500) },
                Traps = new[] { T(300, 60, 1), T(60, 300, 1), T(300, 520, 0), T(540, 300, 1) },
                Loot = new[] { P(500, 100), P(100, 500) },
                Sets = new[] {
                    new CellSet { Tag = SetTag.Combat, Sleepers = new[] { P(100, 100), P(500, 500), P(300, 390) }, Traps = new[] { T(300, 60, 1), T(60, 300, 1), T(300, 520, 0), T(540, 300, 1), T(110, 210, 1) }, Loot = new[] { P(500, 100), P(100, 500) } },
                    new CellSet { Tag = SetTag.Loot, Sleepers = new[] { P(100, 100), P(500, 500) }, Traps = new[] { T(300, 60, 1), T(60, 300, 1), T(300, 520, 0), T(540, 300, 1) }, Loot = new[] { P(500, 100), P(100, 500), P(120, 210) }, Chests = new[] { Ch(ChestKind.Gold, 300, 410) } } } },
            // Mystery door tier layouts (owner Dec 3): I open with cover and extra loot, III tight with pits, lasers and more sleepers.
            new CellLayout { Name = "Supply Cache",
                Walls = new[] { W(100, 100, 100, 50), W(100, 150, 50, 50), W(400, 450, 100, 50), W(450, 400, 50, 50), W(450, 100, 50, 50), W(100, 450, 50, 50) },
                Sleepers = new[] { P(200, 420), P(420, 200) },
                Traps = new[] { T(300, 150, 0) },
                Loot = new[] { P(160, 250), P(440, 350), P(520, 200) },
                Sets = new[] {
                    new CellSet { Tag = SetTag.Tier1, Sleepers = new[] { P(200, 420), P(420, 200) }, Traps = new[] { T(300, 150, 0) }, Loot = new[] { P(160, 250), P(440, 350), P(520, 200) } } } },
            new CellLayout { Name = "Garden Court",
                Walls = new[] { W(50, 50, 100, 100), W(450, 50, 100, 100), W(50, 450, 100, 100), W(450, 450, 100, 100), W(250, 150, 100, 50), W(250, 400, 100, 50) },
                Sleepers = new[] { P(170, 300), P(430, 300) },
                Traps = new[] { T(300, 100, 0), T(300, 500, 0) },
                Loot = new[] { P(200, 200), P(400, 400), P(400, 200) },
                Sets = new[] {
                    new CellSet { Tag = SetTag.Tier1, Sleepers = new[] { P(170, 300), P(430, 300) }, Traps = new[] { T(300, 100, 0), T(300, 500, 0) }, Loot = new[] { P(200, 200), P(400, 400), P(400, 200) } } } },
            new CellLayout { Name = "Kill Box",
                Walls = new[] { W(150, 250, 50, 100), W(400, 250, 50, 100) },
                Sleepers = new[] { P(460, 130), P(130, 460), P(300, 170), P(300, 430) },
                Traps = new[] { T(300, 520, 0) },
                Loot = new[] { P(520, 300), P(80, 300) },
                Pits = new[] { W(50, 50, 150, 150), W(400, 400, 150, 150) },
                Sets = new[] {
                    new CellSet { Tag = SetTag.Tier3, Sleepers = new[] { P(460, 130), P(130, 460), P(300, 170), P(300, 430) }, Traps = new[] { T(300, 520, 0) }, Loot = new[] { P(520, 300), P(80, 300) },
                    SetTraps = new[] { Laser(220, 300, 380, 300, 0, 2, 1), Spike(250, 450, 100, 50, 1) } } } },
            new CellLayout { Name = "Lane Gauntlet",
                Walls = new[] { W(50, 150, 150, 50), W(50, 400, 150, 50), W(400, 150, 150, 50), W(400, 400, 150, 50) },
                Sleepers = new[] { P(125, 100), P(475, 100), P(125, 500), P(475, 500), P(300, 180) },
                Traps = new[] { T(300, 420, 0) },
                Loot = new[] { P(300, 480), P(300, 120) },
                Sets = new[] {
                    new CellSet { Tag = SetTag.Tier3, Sleepers = new[] { P(125, 100), P(475, 100), P(125, 500), P(475, 500), P(300, 180) }, Traps = new[] { T(300, 420, 0) }, Loot = new[] { P(300, 480), P(300, 120) },
                    SetTraps = new[] { Spike(50, 250, 100, 100, 0), Spike(450, 250, 100, 100, 1), Turret(125, 125), Turret(475, 475) } } } },
        };

        // Indices of the room-like layouts (the order of `All`).
        const int CornerClosets = 12, VaultRoom = 13, Barracks = 14, CornerVaults = 15, HallAlcoves = 16, SafeRoom = 17;

        /// Is layout `index` one of the room-like ones (doorways, Corner Closets to Safe Room)? The Cell Editor lists them apart.
        public static bool RoomLike(int index) => index >= CornerClosets && index <= SafeRoom;
        static readonly int[] Junction = { CornerVaults, 1, 7, 10 };  // (Four Pillars, Pillar Field, Diagonal Cross)

        /// Percent of a tiered mystery room's cells that take a layout with a set of its tier (`CellSets.TierPlan`; the rest are planned as
        /// any room's, and take a set of their tier only if their layout has one).
        public const int TierChance = 70;

        /// Every layout, in `All` order (each one any room can roll: walls are shared, Docs/CellContentSets.md).
        public static int[] Every()
        {
            var list = new int[All.Length];
            for (int i = 0; i < All.Length; i++)
                list[i] = i;
            return list;
        }

        /// The lattice cell index (column, row) holding this point.
        public static void CellOf(float x, float y, out int cx, out int cy)
        {
            cx = (int)Math.Floor((x - Expansion.GridX0) / (double)Expansion.GridCell);
            cy = (int)Math.Floor((y - Expansion.GridY0) / (double)Expansion.GridCell);
        }

        static long Key(int cx, int cy) => ((long)cx << 32) ^ (uint)cy;

        public static long CellKey(int cx, int cy) => Key(cx, cy);

        /// Cells whose plan a layout test fixed (the Cell Editor's TEST LAYOUT: `Game.DevTestCells`); `Plans` puts them over the rolled ones. Dev only, one local game.
        static readonly Dictionary<long, CellPlan> forced = new Dictionary<long, CellPlan>();

        public static void ForcePlan(int cx, int cy, CellPlan plan)
        {
            lock (forced)
                forced[Key(cx, cy)] = plan;
        }

        public static void ClearForced()
        {
            lock (forced)
                forced.Clear();
        }

        /// The plan each of these cells (keys from `CellKey`) would get as one piece, the way `Plans` rolls them (a hand-made room too).
        public static Dictionary<long, CellPlan> PlansOfCells(HashSet<long> cells)
        {
            var list = new List<int[]>();
            foreach (long k in cells)
                list.Add(new[] { (int)(k >> 32), (int)(uint)k });
            var plans = RoomDesigns.Roll(list);
            if (plans == null)
            {
                plans = new Dictionary<long, CellPlan>();
                foreach (var c in list)
                    plans[Key(c[0], c[1])] = NotOutOfRoll(PlanOf(cells, c[0], c[1]), c[0], c[1]);
            }
            MarkSeams(plans, cells);
            return plans;
        }

        /// A cell's layout and how many quarter turns (clockwise) it is turned.
        public struct CellPlan { public int Layout, Rot, Variant, Set, LootSet; public bool Mirror; public byte Seams; }  // Seams: 1 the cell to the right, 2 the one below, is the same piece's (an open seam: walls meeting over it join, `AddBridges`)  // Variant 0: the plain layout; n: its n-th variant (CellVariants.cs); Set 0: the base contents, n: its Sets[n - 1]; LootSet: the same for its chests and loot slots (a Combat + Loot piece, CellSets.cs); Mirror: flipped left to right before the turn (a hand-made room's TURN + MIRROR, RoomDesigns.cs)

        /// A layout turned `rot` quarter turns clockwise about the cell's middle: (x, y) goes to (600 - y, x).
        public sealed class Turned
        {
            public int[][] Walls, Sleepers, Loot, Traps, Pits, SetTraps;
            public int[][] Shifters = new int[0][];  // (shifting walls: `ShiftingWalls.Turned`)
            public int[][] Floors = new int[0][];    // (moving floors: `FloorRows.Turned`)
            public SetSpawn[] Spawns;
            public int[][] Chests;  // (each kind + 1, x, y)
        }

        static readonly Dictionary<long, Turned> turnedCache = new Dictionary<long, Turned>();

        /// Make the turned copies again (after a layout was edited: `CellLayoutEdits.Set`).
        /// Adds a cell to the pile (the Cell Editor: one of yours); returns its index. Plans point at layouts by index, so cells are only
        /// ever added at the end (or a new one taken back off by `Remove`).
        public static int Add(CellLayout l)
        {
            var a = All;
            Array.Resize(ref a, a.Length + 1);
            a[a.Length - 1] = l;
            All = a;
            ForgetTurned();
            return a.Length - 1;
        }

        /// Takes a cell out of the pile (a new one of yours, not yet in the code).
        public static void Remove(int index)
        {
            var l = new List<CellLayout>(All);
            l.RemoveAt(index);
            All = l.ToArray();
            ForgetTurned();
        }

        /// The layouts not kept out of the old roll (`RoomDesigns.NoRoll`); all of them if every one is.
        static int[] InRoll(int[] list)
        {
            if (RoomDesigns.NoRoll.Count == 0)
                return list;
            var ok = new List<int>();
            foreach (int i in list)
                if (!RoomDesigns.OutOfRoll(i))
                    ok.Add(i);
            return ok.Count > 0 ? ok.ToArray() : list;
        }

        public static void ForgetTurned()
        {
            lock (turnedCache)
                turnedCache.Clear();
        }

        public static Turned TurnedOf(CellPlan plan)
        {
            long key = ((((long)plan.Layout * 8 + plan.Variant) * 2 + (plan.Mirror ? 1 : 0)) * 4 + (plan.Rot & 3)) * 4096 + plan.Set * 64 + plan.LootSet;
            Turned t;
            lock (turnedCache)
            {
                if (turnedCache.TryGetValue(key, out t))
                    return t;
                var l = LayoutOf(plan);
                if (plan.Mirror)
                    l = Mirrored(l);
                int k = plan.Rot & 3;
                t = new Turned { Walls = new int[l.Walls.Length][], Sleepers = new int[l.Sleepers.Length][], Loot = new int[l.Loot.Length][], Traps = new int[l.Traps.Length][], Pits = new int[l.Pits.Length][], SetTraps = new int[l.SetTraps.Length][], Spawns = new SetSpawn[l.Spawns.Length], Chests = new int[l.Chests.Length][] };
                for (int i = 0; i < l.Walls.Length; i++) t.Walls[i] = TurnRect(l.Walls[i], k);
                for (int i = 0; i < l.Sleepers.Length; i++) t.Sleepers[i] = TurnPoint(l.Sleepers[i], k);
                for (int i = 0; i < l.Loot.Length; i++) t.Loot[i] = TurnPoint(l.Loot[i], k);
                for (int i = 0; i < l.Traps.Length; i++) t.Traps[i] = TurnPoint(l.Traps[i], k);
                for (int i = 0; i < l.Pits.Length; i++) t.Pits[i] = l.Pits[i].Length == 3 ? TurnPoint(l.Pits[i], k) : TurnRect(l.Pits[i], k);
                for (int i = 0; i < l.SetTraps.Length; i++) t.SetTraps[i] = TurnSetTrap(l.SetTraps[i], k);
                t.Shifters = Array.ConvertAll(l.Shifters ?? new int[0][], s => ShiftingWalls.Turned(s, k, Cell));
                t.Floors = Array.ConvertAll(l.Floors ?? new int[0][], s => FloorRows.Turned(s, k, Cell));
                for (int i = 0; i < l.Chests.Length; i++)
                {
                    var at = TurnPoint(new[] { l.Chests[i][1], l.Chests[i][2] }, k);
                    t.Chests[i] = new[] { l.Chests[i][0], at[0], at[1] };
                }
                for (int i = 0; i < l.Spawns.Length; i++)
                {
                    var at = TurnPoint(new[] { l.Spawns[i].X, l.Spawns[i].Y }, k);
                    t.Spawns[i] = l.Spawns[i].At(at[0], at[1]);
                }
                turnedCache[key] = t;
            }
            return t;
        }

        /// A layout flipped left to right (x to Cell - x): walls, slots, pits, set traps (a moving laser sweeps and spins the other way), chests, enemies.
        public static CellLayout Mirrored(CellLayout l)
        {
            Func<int[], int[]> pt = p => { var c = (int[])p.Clone(); c[0] = Cell - p[0]; return c; };
            Func<int[], int[]> box = b => { var c = (int[])b.Clone(); c[0] = Cell - (b[0] + b[2]); return c; };
            Func<int[][], Func<int[], int[]>, int[][]> all = (a, f) => Array.ConvertAll(a ?? new int[0][], x => f(x));
            var m = new CellLayout
            {
                Name = l.Name, Chest = l.Chest, Sets = Array.ConvertAll(l.Sets ?? new CellSet[0], CellSets.Mirrored), ActiveSet = l.ActiveSet,
                Walls = all(l.Walls, box), Sleepers = all(l.Sleepers, pt), Traps = all(l.Traps, pt), Loot = all(l.Loot, pt),
                Pits = all(l.Pits, p => p.Length == 3 ? pt(p) : box(p)),
                Chests = all(l.Chests, c => { var d = (int[])c.Clone(); d[1] = Cell - c[1]; return d; }),
                Spawns = Array.ConvertAll(l.Spawns ?? new SetSpawn[0], s => s.At(Cell - s.X, s.Y)),
                Shifters = all(l.Shifters, s => ShiftingWalls.Mirrored(s, Cell)),
                Floors = all(l.Floors, s => FloorRows.Mirrored(s, Cell)),
            };
            m.SetTraps = all(l.SetTraps, t =>
            {
                var c = (int[])t.Clone();
                if (t[0] == (int)TrapKind.Laser)
                {
                    c[1] = Cell - t[1]; c[3] = Cell - t[3];
                    if (c.Length > 7)
                        c[7] = -c[7];  // (its left and clockwise are the other way round in a mirror)
                }
                else if (t[0] == (int)TrapKind.Turret)
                    c[1] = Cell - t[1];
                else
                    c[1] = Cell - (t[1] + t[3]);
                return c;
            });
            return m;
        }

        static int[] TurnRect(int[] w, int k)
        {
            int x = w[0], y = w[1], ww = w[2], hh = w[3];
            for (int i = 0; i < k; i++)
            {
                int nx = Cell - (y + hh), ny = x;
                x = nx; y = ny;
                int t = ww; ww = hh; hh = t;
            }
            return new[] { x, y, ww, hh };
        }

        /// A set trap (kind, x, y, w, h, phase) turned: a plate's box, a turret's point.
        static int[] TurnSetTrap(int[] s, int k)
        {
            var r = (int[])s.Clone();
            if (s[0] == (int)TrapKind.Laser)  // (both ends turn as points)
            {
                var a = TurnPoint(new[] { s[1], s[2] }, k);
                var b = TurnPoint(new[] { s[3], s[4] }, k);
                r[1] = a[0]; r[2] = a[1]; r[3] = b[0]; r[4] = b[1];
                return r;
            }
            var at = s[0] == (int)TrapKind.Turret ? TurnPoint(new[] { s[1], s[2] }, k) : TurnRect(new[] { s[1], s[2], s[3], s[4] }, k);
            Array.Copy(at, 0, r, 1, at.Length);
            return r;
        }

        static int[] TurnPoint(int[] p, int k)
        {
            int x = p[0], y = p[1];
            for (int i = 0; i < k; i++)
            {
                int nx = Cell - y, ny = x;
                x = nx; y = ny;
            }
            var r = (int[])p.Clone();
            r[0] = x; r[1] = y;
            return r;
        }

        /// A box that sits whole cells on the lattice (what grid pieces are).
        public static bool OnLattice(ExpansionRoom r)
            => r.W > 0 && r.H > 0 && r.W % Expansion.GridCell == 0 && r.H % Expansion.GridCell == 0 && Mod(r.X - Expansion.GridX0) == 0 && Mod(r.Y - Expansion.GridY0) == 0;

        static int Mod(int v) => ((v % Expansion.GridCell) + Expansion.GridCell) % Expansion.GridCell;

        /// Every cell origin (top-left corner) of this box.
        public static IEnumerable<V2> CellOrigins(ExpansionRoom r)
        {
            for (int y = r.Y; y + Expansion.GridCell <= r.Y1; y += Expansion.GridCell)
                for (int x = r.X; x + Expansion.GridCell <= r.X1; x += Expansion.GridCell)
                    yield return new V2(x, y);
        }

        /// The plan of every lattice cell in these rooms (the whole room list, so a piece's boxes are seen together). A cell's role
        /// comes from where the rest of its piece lies: a dead end gets a Safe Room, a Vault Room or a Barracks turned to face its
        /// way in, a corridor cell a Hall or Vault Room along the corridor, a corner cell closets or vaults, a junction or a lone
        /// cell one of the others; seeded from the cell's place, so every machine agrees.
        public static Dictionary<long, CellPlan> Plans(IList<ExpansionRoom> rooms)
        {
            var plans = new Dictionary<long, CellPlan>();
            var groups = new List<HashSet<long>>();
            var done = new HashSet<int>();
            for (int i = 0; i < rooms.Count; i++)
            {
                if (done.Contains(i) || !OnLattice(rooms[i]))
                    continue;
                var group = Expansion.GroupOf(rooms, i);
                var cells = new HashSet<long>();
                var list = new List<int[]>();
                foreach (int gi in group)
                {
                    done.Add(gi);
                    if (!OnLattice(rooms[gi]))
                        continue;
                    foreach (var o in CellOrigins(rooms[gi]))
                    {
                        CellOf(o.X + 1, o.Y + 1, out int cx, out int cy);
                        if (cells.Add(Key(cx, cy)))
                            list.Add(new[] { cx, cy });
                    }
                }
                groups.Add(cells);
                bool vary = CanVary(rooms, group);
                int tier = 0, setBits = 0;
                foreach (int gi in group)
                {
                    tier = Math.Max(tier, rooms[gi].Tier);
                    setBits |= rooms[gi].Sets;
                }
                var made = tier == 0 && Designed(rooms, group) ? RoomDesigns.Roll(list) : null;  // (a hand-made room, by its shape's YOURS share: RoomDesigns.cs)
                foreach (var c in list)
                {
                    if (made != null)
                    {
                        plans[Key(c[0], c[1])] = PickSets(made[Key(c[0], c[1])], tier, setBits, c[0], c[1]);
                        continue;
                    }
                    var plan = PickSets(TierPlan(NotOutOfRoll(PlanOf(cells, c[0], c[1]), c[0], c[1]), tier, c[0], c[1]), tier, setBits, c[0], c[1]);
                    if (vary && plan.Set == 0 && plan.LootSet == 0 && All[plan.Layout].SetTraps.Length == 0 && All[plan.Layout].Pits.Length == 0)  // (set traps, pits or a content set keep their layout plain: a variant's pits could swallow them)
                        plan.Variant = RollVariant(plan.Layout, c[0], c[1]);
                    plans[Key(c[0], c[1])] = plan;
                }
            }
            lock (forced)
                foreach (var kv in forced)
                    if (plans.ContainsKey(kv.Key))
                        plans[kv.Key] = kv.Value;
            foreach (var g in groups)
                MarkSeams(plans, g);
            return plans;
        }

        /// Marks each cell whose right or lower neighbour is in the same piece (`CellPlan.Seams`).
        static void MarkSeams(Dictionary<long, CellPlan> plans, HashSet<long> cells)
        {
            foreach (long k in cells)
            {
                int cx = (int)(k >> 32), cy = (int)(uint)k;
                if (!plans.TryGetValue(k, out var p))
                    continue;
                p.Seams = (byte)((cells.Contains(Key(cx + 1, cy)) ? 1 : 0) | (cells.Contains(Key(cx, cy + 1)) ? 2 : 0));
                plans[k] = p;
            }
        }

        /// Can this piece be one of your hand-made rooms (not the Grid core or a surprise room, which have their own floor plans)?
        static bool Designed(IList<ExpansionRoom> rooms, IEnumerable<int> group)
        {
            foreach (int i in group)
                if (rooms[i].Surprise != 0 || Expansion.IsGridCore(rooms[i]))
                    return false;
            return true;
        }

        /// A rolled cell whose layout is kept out of the roll (`RoomDesigns.NoRoll`: in your rooms only) takes one that isn't, turned any way.
        static CellPlan NotOutOfRoll(CellPlan plan, int cx, int cy)
        {
            if (!RoomDesigns.OutOfRoll(plan.Layout))
                return plan;
            var ok = new List<int>();
            foreach (int i in Every())
                if (!RoomDesigns.OutOfRoll(i))
                    ok.Add(i);
            if (ok.Count == 0)
                return plan;
            var rng = new DetRandom(cx * 6700417 ^ cy * 4256249 ^ 0x1b873593);
            return new CellPlan { Layout = ok[rng.Int(ok.Count)], Rot = rng.Int(4) };
        }

        public static int IndexOf(string name) => Array.FindIndex(All, l => l.Name == name);

        static CellPlan PlanOf(HashSet<long> cells, int cx, int cy)
        {
            bool[] nb = { cells.Contains(Key(cx, cy - 1)), cells.Contains(Key(cx + 1, cy)), cells.Contains(Key(cx, cy + 1)), cells.Contains(Key(cx - 1, cy)) };  // N, E, S, W
            int count = (nb[0] ? 1 : 0) + (nb[1] ? 1 : 0) + (nb[2] ? 1 : 0) + (nb[3] ? 1 : 0);
            var rng = new DetRandom(cx * 73856093 ^ cy * 19349663 ^ 0x5bd1e995);
            switch (count)
            {
                case 0:
                    if (ForcedBase() >= 0)
                        return new CellPlan { Layout = ForcedBase(), Rot = rng.Int(4) };  // (dev: the forced variant's layout, CellVariants.cs)
                {
                    var any = InRoll(Every());  // (a cell kept for your rooms never)
                    return new CellPlan { Layout = any[rng.Int(any.Length)], Rot = rng.Int(4) };
                }
                case 1:
                {
                    int d = nb[0] ? 0 : nb[1] ? 1 : nb[2] ? 2 : 3;  // the way in
                    int pick = rng.Int(3);
                    if (pick == 2)  // (doorways east and west: turned so they line up with the way in)
                        return new CellPlan { Layout = VaultRoom, Rot = d == 1 || d == 3 ? 0 : 1 };
                    return new CellPlan { Layout = pick == 0 ? SafeRoom : Barracks, Rot = (d + 2) & 3 };  // (their door or strip is on the far side from the way in)
                }
                case 2:
                    if (nb[0] == nb[2])  // a corridor: N-S or E-W
                    {
                        bool eastWest = nb[1];
                        return new CellPlan { Layout = rng.Int(10) < 6 ? HallAlcoves : VaultRoom, Rot = eastWest ? 0 : 1 };
                    }
                    return new CellPlan { Layout = rng.Int(2) == 0 ? CornerClosets : CornerVaults, Rot = rng.Int(4) };
                default:
                    return new CellPlan { Layout = Junction[rng.Int(Junction.Length)], Rot = rng.Int(4) };
            }
        }

        public static bool TryPlan(Dictionary<long, CellPlan> plans, int cx, int cy, out CellPlan plan) => plans.TryGetValue(Key(cx, cy), out plan);

        /// A room's walls from its cells' layouts.
        public static void AddWalls(List<Solid> to, ExpansionRoom r, Dictionary<long, CellPlan> plans)
        {
            foreach (var o in CellOrigins(r))
            {
                CellOf(o.X + 1, o.Y + 1, out int cx, out int cy);
                if (!plans.TryGetValue(Key(cx, cy), out var plan))
                    continue;
                foreach (var w in TurnedOf(plan).Walls)
                    to.Add(BoxToWorld(o, w));
            }
            AddBridges(to, r, plans, t => t.Walls);
        }

        /// Boxes of two cells of one piece that meet on their open seam (one ends on the line, the other starts on it, their spans
        /// overlapping: a whole room cut at its cell lines, RoomWhole.cs) joined over the gutter between the cells, so a wall or pit
        /// drawn across stays whole. Each seam from its left or upper cell.
        static void AddBridges(List<Solid> to, ExpansionRoom r, Dictionary<long, CellPlan> plans, Func<Turned, int[][]> boxes)
        {
            foreach (var o in CellOrigins(r))
            {
                CellOf(o.X + 1, o.Y + 1, out int cx, out int cy);
                if (!plans.TryGetValue(Key(cx, cy), out var plan) || plan.Seams == 0)
                    continue;
                for (int side = 0; side < 2; side++)  // (0: the cell to the right, 1: the one below)
                {
                    if ((plan.Seams & (1 << side)) == 0 || !plans.TryGetValue(Key(cx + 1 - side, cy + side), out var next))
                        continue;
                    int a0 = side, along = 1 - side;  // (the axis across the seam, and the one along it)
                    foreach (var a in boxes(TurnedOf(plan)))
                    {
                        if (a.Length != 4 || a[a0] + a[a0 + 2] != Cell)
                            continue;
                        foreach (var b in boxes(TurnedOf(next)))
                        {
                            if (b.Length != 4 || b[a0] != 0)
                                continue;
                            int lo = Math.Max(a[along], b[along]), hi = Math.Min(a[along] + a[along + 2], b[along] + b[along + 2]);
                            if (hi <= lo)
                                continue;
                            float g0 = (side == 0 ? o.X : o.Y) + Expansion.GridCell - Inset, g1 = g0 + 2f * Inset;
                            float s0 = (side == 0 ? o.Y : o.X) + Inset + lo * Scale, s1 = (side == 0 ? o.Y : o.X) + Inset + hi * Scale;
                            to.Add(side == 0 ? World.Box(g0, s0, g1, s1) : World.Box(s0, g0, s1, g1));
                        }
                    }
                }
            }
        }

        static List<V2> SlotsOf(IList<ExpansionRoom> boxes, Dictionary<long, CellPlan> plans, Func<Turned, int[][]> pick)
        {
            var list = new List<V2>();
            foreach (var b in boxes)
                if (OnLattice(b))
                    foreach (var o in CellOrigins(b))
                    {
                        CellOf(o.X + 1, o.Y + 1, out int cx, out int cy);
                        if (!plans.TryGetValue(Key(cx, cy), out var plan))
                            continue;
                        foreach (var s in pick(TurnedOf(plan)))
                            list.Add(ToWorld(o, s[0], s[1]));
                    }
            return list;
        }

        /// The middles of every sleeper slot in these boxes (lattice boxes only); `all` is the whole room list the plans come from.
        public static List<V2> SleeperSlots(IList<ExpansionRoom> boxes, IList<ExpansionRoom> all) => SlotsOf(boxes, Plans(all), t => t.Sleepers);

        /// The middles of every bonus loot slot in these boxes (lattice boxes only).
        public static List<V2> LootSlots(IList<ExpansionRoom> boxes, IList<ExpansionRoom> all) => SlotsOf(boxes, Plans(all), t => t.Loot);

        /// Is this point (grown by pad) inside a wall of the layout of the cell it is in?
        public static bool Blocked(V2 p, float pad, Dictionary<long, CellPlan> plans)
        {
            CellOf(p.X, p.Y, out int cx, out int cy);
            if (!plans.TryGetValue(Key(cx, cy), out var plan))
                return false;
            var d = ToDesign(new V2(Expansion.GridX0 + cx * Expansion.GridCell, Expansion.GridY0 + cy * Expansion.GridCell), p);
            pad /= Scale;
            var t = TurnedOf(plan);
            foreach (var w in t.Walls)
                if (d.X > w[0] - pad && d.X < w[0] + w[2] + pad && d.Y > w[1] - pad && d.Y < w[1] + w[3] + pad)
                    return true;
            foreach (var w in t.Pits)  // (a pit stops standing as a wall does: sleepers and loot keep off it)
                if (InPit(w, d.X, d.Y, pad))
                    return true;
            return false;
        }

        /// Is this point exactly where its cell's layout sets a chest (`CellLayout.Chests`, turned)?
        public static bool IsSetChestSpot(V2 p, Dictionary<long, CellPlan> plans)
        {
            CellOf(p.X, p.Y, out int cx, out int cy);
            if (!plans.TryGetValue(Key(cx, cy), out var plan))
                return false;
            var o = new V2(Expansion.GridX0 + cx * Expansion.GridCell, Expansion.GridY0 + cy * Expansion.GridCell);
            foreach (var c in TurnedOf(plan).Chests)
                if (ToWorld(o, c[1], c[2]).DistanceTo(p) < 1f)  // (a node keeps whole px: a scaled spot can be half a px off)
                    return true;
            return false;
        }

        /// Where a group's member stands: the wanted spot, or one nearer the slot's middle if a wall is there.
        public static V2 Clear(V2 want, V2 mid, Dictionary<long, CellPlan> plans)
        {
            for (int s = 0; s <= 4; s++)
            {
                V2 p = mid + (want - mid) * (1f - s * 0.25f);
                if (!Blocked(p, 22f, plans))
                    return p;
            }
            return mid;
        }
    }
}

namespace Arena
{
    public partial class Game
    {
        /// The floor grid at p (owner Dec 1): a grid piece's cell (and each of the core's two, Dec 2) has its own, CellLayouts.Square px squares from Inset in off its lattice
        /// lines (so the walls sit in the gutter between cells, never across a square); everywhere else (the hub, the core, rooms off the
        /// lattice) the world's 50 px grid from (0, 0). Returns the square's size; origin is a grid crossing.
        public float FloorGridAt(V2 p, out V2 origin) => FloorGridAt(p, out origin, out _);

        /// A Grid run's map has its core.
        public bool HasGridCore => Expanded.Exists(Expansion.IsGridCore);

        /// The same, with the square's height too (the same in every room now; kept for the floor's two steps).
        public float FloorGridAt(V2 p, out V2 origin, out float stepY)
        {
            foreach (var r in Expanded)
                if (p.X >= r.X && p.X <= r.X1 && p.Y >= r.Y && p.Y <= r.Y1 && CellLayouts.OnLattice(r))  // (the core's two cells too, owner Dec 2)
                {
                    CellLayouts.CellOf(Math.Min(p.X, r.X1 - 1), Math.Min(p.Y, r.Y1 - 1), out int cx, out int cy);
                    origin = new V2(Expansion.GridX0 + cx * Expansion.GridCell + CellLayouts.Inset, Expansion.GridY0 + cy * Expansion.GridCell + CellLayouts.Inset);
                    stepY = CellLayouts.Square;
                    return CellLayouts.Square;
                }
            origin = V2.Zero;
            stepY = RoomTraps.Tile;
            return RoomTraps.Tile;
        }
    }
}
