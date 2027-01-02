using System;
using System.Collections.Generic;

namespace Arena
{
    /// One hand-made layout for a single lattice cell (Docs/Mockups/cell-layouts.html): its walls and what you placed in it (traps,
    /// enemies, chests, pits; no rolled slots since Dec 4, Docs/CleanSlate.md). Numbers are cell-local, in the design frame (0..600, 50 px squares);
    /// a built cell is bigger (Expansion.GridCell), so `CellLayouts.ToWorld` scales them in. The four door lanes (the middle of each side)
    /// stay open; chests stand only where they're placed (`Chests`; no middle chest since Dec 4, Docs/CleanSlate.md).
    public sealed class CellLayout
    {
        public string Name;
        public int[][] Walls;     // each: x, y, w, h
        public int[][] Pits = new int[0][];  // each: x, y, w, h: voids in the floor (Pits.cs; an old round one loads square, `SquarePit`)
        public int[][] LowWalls = new int[0][];  // each: x, y, w, h: waist-high walls (LowWalls.cs), one side `LowWalls.Thick`
        /// Traps set by hand in the Cell Editor (owner Dec 1): each kind (a `TrapKind`), x, y, w, h, phase. A spike plate or slow field is
        /// the box x, y, w, h (whole floor squares); a turret stands at x, y (w = h = 0) and goes into the nearest wall as a rolled one does;
        /// a laser runs from x, y to w, h (its two ends, not a size) and may carry two more: its motion (`LaserStill`, `LaserSweep`: slides
        /// back and forth `amount` px across itself, to its left as seen from x, y toward w, h for a plus amount; `LaserSpin`: turns about
        /// its middle, clockwise for a plus amount); phase (0/1) is a spike plate's or laser's half of the cycle. A room
        /// built over the cell takes exactly these (`RoomTraps.CellTraps`): its only traps.
        public int[][] SetTraps = new int[0][];
        /// Chests set by hand anywhere in the cell (Cell Editor CHEST tool, owner Dec 1): each a `ChestKind` + 1, x, y. A room built over the cell
        /// holds every one where it was put (`Game.PlaceSetChests`, kept off the cell's middle by `Expansion.NodeSpotIn`), in place of its rolled chest.
        public int[][] Chests = new int[0][];

        /// A set chest's code for RANDOM (owner Dec 4): a kind rolled by rarity as the room is built (`Expansion.RollChestKind`). A chest's
        /// optional 4th number is its NOTHING chance, % (`CellLayouts.ChestNothing`).
        public const int ChestRandom = 99;

        /// Its content sets (Docs/CellContentSets.md, owner Dec 4): other contents (traps, enemies, loot) for the same walls, each tagged for
        /// a mystery tier or a piece's modifiers and weighted. A room picks one by its job (`CellLayouts.PickSets`); the fields above are the
        /// BASE contents, used when no set fits.
        public CellSet[] Sets = new CellSet[0];

        /// The Cell Editor only: which set the content fields hold while it is being edited (-1: the base). Its contents and the base's are
        /// swapped (`CellSets.Swap`); `CellSets.Canonical` swaps them back, and every save does.
        public int ActiveSet = -1;

        /// Made in the Cell Editor (owner Dec 3, Docs/CellDesigner.md "Cell pile"): one of your cells, listed under MINE.
        public bool Made;

        /// A cell cut from a whole room (owner Dec 3, `RoomWhole.Split`): the sides that open onto the room's other cells (1 top, 2 bottom,
        /// 4 left, 8 right). Open floor in its room, so the problem check keeps no door lane or doorway there (`CellLayoutEdits.ProblemsAt`).
        public int Seams;

        /// A set-trap row that rolls (owner Dec 3): a floor area that each time the room is built becomes a spike plate, a slow field or a
        /// pit by its own odds (owner Dec 4: never a turret), or stays empty: { TrapOdds, x, y, w, h, beat, spike %, slow %, pit % } (`RoomTraps.RollOdds`).
        public const int TrapOdds = 9;
        public const int LaserStill = 0, LaserSweep = 1, LaserSpin = 2;

        /// Enemies set by hand in the Cell Editor (owner Dec 1): each a kind, a spot and how many. A room built over the cell plants exactly
        /// these, asleep (`Game.PlantSetSpawns`): its only enemies before the waves. Saved by name
        /// (`EnemyType` numbers move as ids are added).
        public SetSpawn[] Spawns = new SetSpawn[0];

        /// Shifting walls (Docs/ShiftingWalls.md, owner Dec 3): walls with motion. Each a row as `ShiftingWalls` lays it out: x, y, w, h, shape,
        /// move, pause, ease, offset (ms), slide dir + distance, spin step, then the MORPH stops as shape, w, h triples. Kept apart from
        /// `Walls` (the static walls, their grids and the steering corner graph never see them); built by `ShiftingWalls.AddCell`.
        public int[][] Shifters = new int[0][];
        /// Moving floors over the pits (Docs/MovingFloors.md): each its kind, then a shifting wall's row (`FloorRows`); built by `FloorRows.AddCell`.
        public int[][] Floors = new int[0][];
        /// The NODE spot (Docs/NodeRooms.md, owner Dec 6): x, y where a node room's shrine or relic stands; null: none (the cell's middle).
        public int[] Node;
    }

    /// One set enemy spawn (`CellLayout.Spawns`): `Count` of `Type`, asleep round cell-local (X, Y). A faction spawn (`Basic` set) has no
    /// type of its own: it is the faction's enemy of its `Role` for the wave the room is built on (`Game.FactionRoleType`, FactionRoles.cs),
    /// saved as `Basic` for the basic enemy (`SetSpawn.BasicName`) or `Faction` + the role (`FactionGuard`). A RANDOM one (`Random`, owner
    /// Dec 4) rolls a role for each enemy (`FactionRandom`); any spawn may roll NOTHING for each enemy (`Nothing` %, `Game.SetSpawnPick`).
    public struct SetSpawn
    {
        public const string BasicName = "Basic", FactionPrefix = "Faction", RandomName = "FactionRandom";
        public EnemyType Type;
        public int X, Y, Count;
        public bool Basic;        // a faction spawn: the current faction's enemy of `Role`
        public FactionRole Role;  // (Basic: the faction's basic enemy)
        public int Wake;          // asleep (owner Dec 4): wakes only when a player comes within this many design px (0: wakes with its room, as seen)
        public bool Random;       // (with Basic) each enemy a random role of the current faction
        public int Nothing;       // the chance (0-100 %) that each enemy is left out
        public SetSpawn(EnemyType type, int x, int y, int count) { Type = type; X = x; Y = y; Count = count; Basic = false; Role = FactionRole.Basic; Wake = 0; Random = false; Nothing = 0; }
        public static SetSpawn BasicAt(int x, int y, int count) => RoleAt(FactionRole.Basic, x, y, count);
        /// The current faction's enemy of role `r`.
        public static SetSpawn RoleAt(FactionRole r, int x, int y, int count) => new SetSpawn(default(EnemyType), x, y, count) { Basic = true, Role = r };
        /// The current faction's enemy of a random role, rolled for each enemy.
        public static SetSpawn RandomAt(int x, int y, int count) => new SetSpawn(default(EnemyType), x, y, count) { Basic = true, Random = true };
        /// The same spawn at another spot.
        public SetSpawn At(int x, int y) { var s = this; s.X = x; s.Y = y; return s; }
        /// The same spot with this many.
        public SetSpawn WithCount(int count) { var s = this; s.Count = count; return s; }
        /// The same spot, asleep until a player is within `wake` design px (0: wakes with its room).
        public SetSpawn WithWake(int wake) { var s = this; s.Wake = Math.Max(0, wake); return s; }
        /// The same spot, each enemy left out `nothing` % of the time.
        public SetSpawn WithNothing(int nothing) { var s = this; s.Nothing = Math.Max(0, Math.Min(100, nothing)); return s; }
        /// Its name in a save: the enemy's, `Basic`, `Faction<Role>` or `FactionRandom`.
        public string SaveName => !Basic ? Type.ToString() : Random ? RandomName : Role == FactionRole.Basic ? BasicName : FactionPrefix + FactionRoles.Name(Role);
        /// A save name back to a faction spawn's role (false: not one; `FactionRandom` is `IsRandom`).
        public static bool TryRole(string name, out FactionRole r)
        {
            r = FactionRole.Basic;
            if (name == BasicName)
                return true;
            return name.StartsWith(FactionPrefix) && Enum.TryParse(name.Substring(FactionPrefix.Length), out r) && Enum.IsDefined(typeof(FactionRole), r) && r != FactionRole.Basic;
        }
        /// A save name read back: the spawn it names at (x, y), count, wake, nothing; false for a name this build doesn't know.
        public static bool TryParse(string name, int x, int y, int count, int wake, int nothing, out SetSpawn s)
        {
            name = name.Trim();
            s = default(SetSpawn);
            if (name == RandomName)
                s = RandomAt(x, y, count);
            else if (TryRole(name, out var role))
                s = RoleAt(role, x, y, count);
            else if (Enum.TryParse(name, out EnemyType type) && Enum.IsDefined(typeof(EnemyType), type))
                s = new SetSpawn(type, x, y, count);
            else
                return false;
            s = s.WithWake(wake).WithNothing(nothing);
            return true;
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
        static int[] Row(params int[] v) => v;  // (any other set-trap row as saved: a trapdoor, camera, pressure plate or door, Wiring.cs)
        static int[] Turret(int x, int y) => new[] { (int)TrapKind.Turret, x, y, 0, 0, 0 };                                    // set traps (`CellLayout.SetTraps`)
        static int[] Spike(int x, int y, int w, int h, int phase) => new[] { (int)TrapKind.Spike, x, y, w, h, phase };
        static int[] Slow(int x, int y, int w, int h) => new[] { (int)TrapKind.Slow, x, y, w, h, 0 };
        static int[] Odds(int x, int y, int w, int h, int beat, int spike, int slow, int pit) => new[] { CellLayout.TrapOdds, x, y, w, h, beat, spike, slow, pit };  // (a trap square that rolls by its odds)
        static int[] Laser(int x0, int y0, int x1, int y1, int phase, int motion = 0, int amount = 0)
            => motion == 0 ? new[] { (int)TrapKind.Laser, x0, y0, x1, y1, phase } : new[] { (int)TrapKind.Laser, x0, y0, x1, y1, phase, motion, amount };
        static SetSpawn S(EnemyType type, int x, int y, int count, int wake = 0, int nothing = 0) => new SetSpawn(type, x, y, count).WithWake(wake).WithNothing(nothing);   // set enemies (`CellLayout.Spawns`; wake: asleep; nothing: % left out)
        static SetSpawn SBasic(int x, int y, int count, int wake = 0, int nothing = 0) => SetSpawn.BasicAt(x, y, count).WithWake(wake).WithNothing(nothing);                // (the faction's basic enemy)
        static SetSpawn SRole(FactionRole r, int x, int y, int count, int wake = 0, int nothing = 0) => SetSpawn.RoleAt(r, x, y, count).WithWake(wake).WithNothing(nothing);  // (the faction's enemy of a role)
        static SetSpawn SRandom(int x, int y, int count, int wake = 0, int nothing = 0) => SetSpawn.RandomAt(x, y, count).WithWake(wake).WithNothing(nothing);              // (the faction's enemy of a random role)
        static int[] Ch(ChestKind kind, int x, int y, int nothing = 0) => Chest((int)kind + 1, x, y, nothing);                  // set chests (`CellLayout.Chests`)
        static int[] ChRandom(int x, int y, int nothing = 0) => Chest(CellLayout.ChestRandom, x, y, nothing);                    // (a kind rolled by rarity)

        /// A set chest's row: its code (`ChestKind` + 1 or `CellLayout.ChestRandom`), spot, and the % chance it's left out (only written when set).
        public static int[] Chest(int code, int x, int y, int nothing) => nothing > 0 ? new[] { code, x, y, Math.Min(100, nothing) } : new[] { code, x, y };

        /// A set chest's chance (0-100 %) to be left out.
        public static int ChestNothing(int[] c) => c.Length > 3 ? c[3] : 0;
        static int[] Floor(params int[] row) => row;                                                                            // moving floors (`CellLayout.Floors`, MovingFloors.cs)
        static int[] Shift(params int[] row) => row;                                                                            // shifting walls (`CellLayout.Shifters`, ShiftingWalls.cs)

        // The cell layouts (owner Dec 4, Docs/CleanSlate.md: the 22 built-in ones are retired to Retired/CellLayouts.txt; every cell is
        // made again in the Cell Editor, whose SAVE folds it in here). With none, a grid room is bare floor inside its walls.
        public static CellLayout[] All =  // (the Cell Editor adds your cells at the end: `Add`)
        {
            new CellLayout { Name = "Cell",
                Walls = new[] { W(175, 0, 25, 150), W(400, 0, 25, 150), W(0, 175, 150, 25), W(0, 400, 150, 25), W(175, 450, 25, 150), W(400, 450, 25, 150), W(450, 400, 150, 25), W(450, 175, 150, 25), W(150, 100, 25, 25), W(425, 100, 25, 25), W(475, 150, 25, 25), W(425, 475, 25, 25), W(475, 425, 25, 25), W(150, 475, 25, 25), W(100, 425, 25, 25), W(100, 150, 25, 25) },
                Pits = new[] { W(250, 250, 100, 100) },
                Spawns = new[] { SRandom(175, 175, 1), SRandom(175, 425, 1), SRandom(425, 425, 1), SRandom(425, 175, 1), SRandom(575, 575, 1), SRandom(25, 575, 1), SRandom(575, 25, 1), SRandom(25, 25, 1) },
                Made = true,
                Sets = new[] {
                    new CellSet { Tag = SetTag.Tier1, Room = "Cell", Variant = 1,
                    SetTraps = new[] { Laser(200, 125, 400, 125, 0), Laser(475, 200, 475, 400, 0), Laser(400, 475, 200, 475, 0), Laser(125, 200, 125, 400, 0) },
                    Spawns = new[] { SRandom(175, 175, 1), SRandom(175, 425, 1), SRandom(425, 425, 1), SRandom(425, 175, 1), SRandom(575, 575, 1), SRandom(25, 575, 1), SRandom(575, 25, 1), SRandom(25, 25, 1), SBasic(75, 275, 1), SBasic(75, 325, 1), SBasic(275, 75, 1), SBasic(325, 75, 1), SBasic(525, 275, 1), SBasic(525, 325, 1), SBasic(275, 525, 1), SBasic(325, 525, 1) }, Chests = new[] { Ch(ChestKind.Vector, 75, 75), Ch(ChestKind.Vector, 525, 525) } },
                    new CellSet { Tag = SetTag.Tier2, Room = "Cell", Variant = 1,
                    SetTraps = new[] { Slow(150, 350, 50, 50), Slow(150, 300, 50, 50), Slow(150, 250, 50, 50), Slow(150, 200, 50, 50), Slow(200, 200, 50, 50), Slow(200, 250, 50, 50), Slow(200, 300, 50, 50), Slow(200, 350, 50, 50), Slow(250, 350, 50, 50), Slow(300, 350, 50, 50), Slow(350, 350, 50, 50), Slow(350, 300, 50, 50), Slow(350, 250, 50, 50), Slow(350, 200, 50, 50), Slow(300, 200, 50, 50), Slow(250, 200, 50, 50), Slow(400, 200, 50, 50), Slow(400, 250, 50, 50), Slow(400, 300, 50, 50), Slow(400, 350, 50, 50), Slow(200, 400, 50, 50), Slow(350, 400, 50, 50), Slow(250, 400, 50, 50), Slow(300, 400, 50, 50), Slow(200, 150, 50, 50), Slow(250, 150, 50, 50), Slow(300, 150, 50, 50), Slow(350, 150, 50, 50), Slow(250, 100, 50, 50), Slow(300, 100, 50, 50), Slow(100, 250, 50, 50), Slow(100, 300, 50, 50), Slow(450, 250, 50, 50), Slow(450, 300, 50, 50), Slow(250, 450, 50, 50), Slow(300, 450, 50, 50), Laser(400, 475, 200, 475, 0), Laser(125, 200, 125, 400, 0), Laser(200, 125, 400, 125, 0), Laser(475, 200, 475, 400, 0) },
                    Spawns = new[] { SRandom(175, 175, 1), SRandom(175, 425, 1), SRandom(425, 425, 1), SRandom(425, 175, 1), SRandom(575, 575, 1), SRandom(25, 575, 1), SRandom(575, 25, 1), SRandom(25, 25, 1), SBasic(525, 275, 4), SBasic(525, 325, 4), SBasic(75, 275, 4), SBasic(75, 325, 4), SBasic(275, 525, 4), SBasic(325, 525, 4), SBasic(275, 75, 4), SBasic(325, 75, 4) }, Chests = new[] { Ch(ChestKind.Vector, 75, 75), Ch(ChestKind.Upgrade, 525, 525), Ch(ChestKind.Vector, 525, 75) } },
                    new CellSet { Tag = SetTag.Tier3, Room = "Cell", Variant = 1,
                    SetTraps = new[] { Laser(125, 200, 125, 400, 0), Laser(200, 475, 400, 475, 0), Laser(475, 200, 475, 400, 0), Laser(200, 125, 400, 125, 0), Slow(200, 150, 200, 100), Slow(200, 350, 200, 100), Slow(200, 250, 50, 100), Slow(350, 250, 50, 100), Slow(150, 200, 50, 200), Slow(400, 200, 50, 200), Turret(525, 0), Turret(75, 25), Turret(75, 575), Turret(525, 575), Turret(50, 400), Turret(550, 400), Turret(225, 50), Turret(200, 550) },
                    Spawns = new[] { SRandom(175, 175, 1), SRandom(175, 425, 1), SRandom(425, 425, 1), SRandom(425, 175, 1), SRandom(575, 575, 1), SRandom(25, 575, 1), SRandom(575, 25, 1), SRandom(25, 25, 1), SRandom(300, 75, 4), SRandom(75, 300, 4), SRandom(300, 525, 4), SRandom(525, 300, 4) }, Chests = new[] { Ch(ChestKind.Gadget, 525, 75), Ch(ChestKind.Vector, 75, 75), Ch(ChestKind.Vector, 75, 525), Ch(ChestKind.Buildable, 525, 525) } } } },
            new CellLayout { Name = "Single 1 A",
                Walls = new[] { W(400, 0, 25, 125), W(175, 0, 25, 125), W(0, 175, 125, 25), W(0, 400, 125, 25), W(475, 400, 125, 25), W(475, 175, 125, 25), W(400, 475, 25, 125), W(175, 475, 25, 125) },
                SetTraps = new[] { Odds(500, 200, 50, 200, 0, 50, 50, 0), Odds(50, 200, 50, 200, 0, 50, 50, 0), Odds(200, 500, 200, 50, 0, 50, 50, 0), Turret(0, 50), Turret(50, 25), Turret(550, 0), Turret(575, 50), Turret(550, 575), Turret(0, 550), Turret(50, 575), Turret(575, 550), Odds(200, 50, 200, 50, 0, 50, 50, 0) },
                Pits = new[] { W(150, 150, 300, 300) },
                Spawns = new[] { SBasic(575, 225, 3), SBasic(575, 375, 3), SBasic(375, 575, 3), SBasic(225, 575, 3), SBasic(25, 375, 3), SBasic(25, 225, 3), SBasic(225, 25, 3), SBasic(375, 25, 3) },
                Chests = new[] { Ch(ChestKind.Generic, 50, 450) },
                Made = true },
            new CellLayout { Name = "Domino 1 A 2",
                Walls = new[] { W(100, 100, 100, 100), W(400, 100, 100, 100), W(100, 400, 100, 100), W(400, 400, 100, 100), W(500, 400, 100, 25), W(500, 175, 100, 25), W(500, 200, 25, 50), W(500, 350, 25, 50) },
                Made = true,
                Seams = 8,
                Sets = new[] {
                    new CellSet { Tag = SetTag.Tier2, Room = "Domino 1", Variant = 1,
                    Spawns = new[] { SRandom(400, 250, 1), SRandom(50, 125, 1), SBasic(150, 550, 5) }, Chests = new[] { Ch(ChestKind.Upgrade, 475, 300), Ch(ChestKind.Vector, 50, 50) } },
                    new CellSet { Tag = SetTag.Tier2, Room = "Domino 1", Variant = 2,
                    SetTraps = new[] { Spike(300, 450, 100, 100, 0) },
                    Spawns = new[] { SRole(FactionRole.Shield, 50, 475, 1), SRole(FactionRole.Gunner, 125, 550, 1), SBasic(475, 550, 4), SBasic(325, 250, 4), SRole(FactionRole.Charger, 50, 75, 1) }, Chests = new[] { Ch(ChestKind.Vector, 50, 550) } },
                    new CellSet { Tag = SetTag.Tier3, Room = "Domino 1", Variant = 1,
                    SetTraps = new[] { Turret(600, 500), Laser(525, 250, 525, 350, 0) },
                    Spawns = new[] { SRole(FactionRole.Guard, 50, 125, 1), SRole(FactionRole.Guard, 50, 475, 1), SRandom(325, 300, 4), SRandom(500, 550, 4), SRandom(425, 50, 4) }, Chests = new[] { Ch(ChestKind.Gadget, 50, 50), Ch(ChestKind.Vector, 50, 550) } },
                    new CellSet { Tag = SetTag.Tier3, Room = "Domino 1", Variant = 2,
                    SetTraps = new[] { Turret(575, 225), Turret(0, 575), Spike(250, 400, 100, 100, 0), Slow(250, 200, 100, 100) },
                    Spawns = new[] { SRole(FactionRole.Brute, 50, 475, 1), SRole(FactionRole.Shield, 125, 550, 1), SRole(FactionRole.Gunner, 50, 400, 1), SRole(FactionRole.Shield, 50, 125, 1), SRole(FactionRole.Gunner, 125, 50, 1), SBasic(450, 50, 5), SBasic(450, 550, 5), SRole(FactionRole.Lunger, 400, 275, 1) }, Chests = new[] { Ch(ChestKind.Gadget, 50, 550), Ch(ChestKind.Vector, 50, 50) } } } },
            new CellLayout { Name = "Domino 1 B 2",
                Walls = new[] { W(100, 100, 100, 100), W(400, 100, 100, 100), W(100, 400, 100, 100), W(400, 400, 100, 100), W(0, 400, 100, 25), W(0, 175, 100, 25), W(75, 350, 25, 50), W(75, 200, 25, 50) },
                Made = true,
                Seams = 4,
                Sets = new[] {
                    new CellSet { Tag = SetTag.Tier2, Room = "Domino 1", Variant = 1,
                    Spawns = new[] { SRandom(475, 550, 1), SBasic(275, 225, 5), SBasic(125, 550, 5), SRandom(550, 50, 1) }, Chests = new[] { Ch(ChestKind.Vector, 550, 550) } },
                    new CellSet { Tag = SetTag.Tier2, Room = "Domino 1", Variant = 2,
                    SetTraps = new[] { Spike(250, 200, 100, 100, 1) },
                    Spawns = new[] { SRole(FactionRole.Shield, 150, 250, 1), SRole(FactionRole.Gunner, 150, 350, 1), SRole(FactionRole.Shield, 475, 50, 1), SRole(FactionRole.Gunner, 550, 125, 1), SBasic(475, 550, 4) }, Chests = new[] { Ch(ChestKind.Upgrade, 75, 300), Ch(ChestKind.Vector, 550, 50) } },
                    new CellSet { Tag = SetTag.Tier3, Room = "Domino 1", Variant = 1,
                    SetTraps = new[] { Turret(575, 75), Laser(100, 250, 100, 350, 1) },
                    Spawns = new[] { SRole(FactionRole.Guard, 150, 300, 1), SRole(FactionRole.Guard, 475, 550, 1), SRandom(450, 50, 4), SRandom(450, 300, 4) }, Chests = new[] { Ch(ChestKind.Upgrade, 50, 300), Ch(ChestKind.Vector, 550, 550) } },
                    new CellSet { Tag = SetTag.Tier3, Room = "Domino 1", Variant = 2,
                    SetTraps = new[] { Turret(575, 550), Turret(475, 25), Spike(350, 300, 100, 100, 1), Slow(300, 50, 100, 100) },
                    Spawns = new[] { SRole(FactionRole.Brute, 125, 300, 1), SRole(FactionRole.Shield, 150, 250, 1), SRole(FactionRole.Gunner, 150, 350, 1), SRole(FactionRole.Shield, 475, 550, 1), SRole(FactionRole.Gunner, 550, 475, 1), SBasic(550, 125, 5) }, Chests = new[] { Ch(ChestKind.Upgrade, 50, 300), Ch(ChestKind.Vector, 550, 550) } } } },
            new CellLayout { Name = "Line of 3 1 A",
                Walls = new[] { W(100, 100, 500, 100), W(500, 200, 25, 100), W(525, 275, 25, 25) },
                Pits = new[] { W(0, 400, 600, 100) },
                Made = true,
                Seams = 8,
                Floors = new[] { Floor(2, 250, 400, 100, 100, 0, 1000, 1000, 1, 0, 0, 0, 0) },
                Sets = new[] {
                    new CellSet { Tag = SetTag.Tier2, Room = "Line of 3 1", Variant = 1,
                    Spawns = new[] { SRandom(375, 250, 1), SBasic(50, 75, 5), SRandom(550, 50, 1), SRandom(125, 350, 1) }, Chests = new[] { Ch(ChestKind.Vector, 450, 300) } },
                    new CellSet { Tag = SetTag.Tier2, Room = "Line of 3 1", Variant = 2,
                    SetTraps = new[] { Spike(50, 200, 100, 100, 0) },
                    Spawns = new[] { SRole(FactionRole.Shield, 375, 250, 1), SRole(FactionRole.Gunner, 375, 350, 1), SBasic(50, 50, 4), SBasic(550, 50, 4), SRole(FactionRole.Charger, 125, 350, 1) }, Chests = new[] { Ch(ChestKind.Vector, 450, 300) } },
                    new CellSet { Tag = SetTag.Tier3, Room = "Line of 3 1", Variant = 1,
                    SetTraps = new[] { Turret(400, 300) },
                    Spawns = new[] { SRole(FactionRole.Guard, 475, 350, 1), SRole(FactionRole.Guard, 50, 125, 1), SRandom(425, 50, 4), SRandom(200, 350, 4) }, Chests = new[] { Ch(ChestKind.Upgrade, 550, 350), Ch(ChestKind.Vector, 50, 50) } },
                    new CellSet { Tag = SetTag.Tier3, Room = "Line of 3 1", Variant = 2,
                    SetTraps = new[] { Turret(300, 250), Turret(575, 50), Spike(200, 300, 100, 100, 0) },
                    Spawns = new[] { SRole(FactionRole.Brute, 375, 250, 1), SRole(FactionRole.Shield, 375, 350, 1), SRole(FactionRole.Gunner, 525, 350, 1), SBasic(50, 50, 5), SBasic(550, 50, 5), SBasic(125, 350, 5) }, Chests = new[] { Ch(ChestKind.Upgrade, 450, 300) } } } },
            new CellLayout { Name = "Line of 3 1 B",
                Walls = new[] { W(0, 100, 600, 100), W(75, 200, 25, 100), W(500, 200, 25, 100), W(50, 275, 25, 25), W(525, 275, 25, 25) },
                Pits = new[] { W(0, 400, 600, 100) },
                Made = true,
                Seams = 12,
                Floors = new[] { Floor(0, 250, 400, 100, 100, 0, 1000, 1000, 1, 0, 0, 0, 0) },
                Sets = new[] {
                    new CellSet { Tag = SetTag.Tier2, Room = "Line of 3 1", Variant = 1,
                    Spawns = new[] { SRandom(225, 250, 1), SBasic(550, 50, 5) }, Chests = new[] { Ch(ChestKind.Vector, 300, 300) } },
                    new CellSet { Tag = SetTag.Tier2, Room = "Line of 3 1", Variant = 2,
                    SetTraps = new[] { Spike(150, 300, 100, 100, 1) },
                    Spawns = new[] { SRole(FactionRole.Shield, 225, 250, 1), SRole(FactionRole.Gunner, 375, 250, 1), SRole(FactionRole.Charger, 525, 50, 1) }, Chests = new[] { Ch(ChestKind.Vector, 300, 300) } },
                    new CellSet { Tag = SetTag.Tier3, Room = "Line of 3 1", Variant = 1,
                    SetTraps = new[] { Turret(550, 200) },
                    Spawns = new[] { SRole(FactionRole.Guard, 250, 250, 1), SRandom(550, 50, 4), SRandom(100, 50, 4) }, Chests = new[] { Ch(ChestKind.Vector, 325, 300) } },
                    new CellSet { Tag = SetTag.Tier3, Room = "Line of 3 1", Variant = 2,
                    SetTraps = new[] { Turret(575, 250), Turret(250, 300), Spike(450, 300, 100, 100, 1) },
                    Spawns = new[] { SRole(FactionRole.Shield, 175, 250, 1), SRole(FactionRole.Gunner, 175, 350, 1), SBasic(525, 50, 5) }, Chests = new[] { Ch(ChestKind.Vector, 250, 300) } } } },
            new CellLayout { Name = "Line of 3 1 C",
                Walls = new[] { W(0, 100, 500, 100), W(75, 200, 25, 100), W(50, 275, 25, 25) },
                Pits = new[] { W(0, 400, 600, 100) },
                Made = true,
                Seams = 4,
                Floors = new[] { Floor(0, 250, 400, 100, 100, 0, 1000, 1000, 1, 0, 0, 0, 0) },
                Sets = new[] {
                    new CellSet { Tag = SetTag.Tier2, Room = "Line of 3 1", Variant = 1,
                    Spawns = new[] { SRandom(75, 350, 1), SBasic(450, 50, 5), SBasic(475, 350, 5) }, Chests = new[] { Ch(ChestKind.Upgrade, 150, 300) } },
                    new CellSet { Tag = SetTag.Tier2, Room = "Line of 3 1", Variant = 2,
                    SetTraps = new[] { Spike(250, 250, 100, 100, 0) },
                    Spawns = new[] { SRole(FactionRole.Shield, 75, 350, 1), SRole(FactionRole.Gunner, 200, 250, 1), SBasic(500, 50, 4), SBasic(475, 350, 4) }, Chests = new[] { Ch(ChestKind.Upgrade, 150, 300) } },
                    new CellSet { Tag = SetTag.Tier3, Room = "Line of 3 1", Variant = 1,
                    SetTraps = new[] { Turret(600, 50) },
                    Spawns = new[] { SRole(FactionRole.Guard, 150, 300, 1), SRandom(475, 250, 4), SRandom(550, 50, 4) }, Chests = new[] { Ch(ChestKind.Gadget, 75, 350) } },
                    new CellSet { Tag = SetTag.Tier3, Room = "Line of 3 1", Variant = 2,
                    SetTraps = new[] { Turret(600, 50), Turret(300, 300), Spike(400, 250, 100, 100, 0), Slow(200, 300, 100, 100) },
                    Spawns = new[] { SRole(FactionRole.Brute, 125, 350, 1), SRole(FactionRole.Shield, 150, 300, 1), SRole(FactionRole.Gunner, 175, 250, 1), SRole(FactionRole.Shield, 475, 50, 1), SRole(FactionRole.Gunner, 550, 125, 1), SRole(FactionRole.Lunger, 350, 325, 1), SRole(FactionRole.Lunger, 175, 50, 1) }, Chests = new[] { Ch(ChestKind.Gadget, 50, 350), Ch(ChestKind.Vector, 550, 50) } } } },
            new CellLayout { Name = "Corner 1 A",
                Walls = new[] { W(125, 100, 25, 500), W(450, 100, 25, 500), W(125, 100, 125, 25), W(350, 100, 100, 25), W(225, 125, 25, 275), W(350, 125, 25, 275), W(225, 500, 150, 25), W(350, 525, 25, 75), W(225, 525, 25, 75) },
                SetTraps = new[] { Row(4, 250, 200, 100, 100, 0) },
                Made = true,
                Seams = 2,
                Sets = new[] {
                    new CellSet { Tag = SetTag.Tier2, Room = "Corner 1", Variant = 1,
                    SetTraps = new[] { Row(4, 250, 200, 100, 100, 0) },
                    Spawns = new[] { SRandom(225, 450, 1), SBasic(125, 50, 5), SBasic(525, 50, 5) }, Chests = new[] { Ch(ChestKind.Vector, 300, 400) } },
                    new CellSet { Tag = SetTag.Tier2, Room = "Corner 1", Variant = 2,
                    SetTraps = new[] { Row(4, 250, 200, 100, 100, 0) },
                    Spawns = new[] { SRole(FactionRole.Shield, 225, 450, 1), SRole(FactionRole.Gunner, 300, 375, 1), SBasic(50, 50, 4), SBasic(525, 100, 4) }, Chests = new[] { Ch(ChestKind.Vector, 300, 450) } },
                    new CellSet { Tag = SetTag.Tier3, Room = "Corner 1", Variant = 1,
                    SetTraps = new[] { Row(4, 250, 200, 100, 100, 0), Turret(500, 175), Laser(250, 400, 250, 500, 0) },
                    Spawns = new[] { SRole(FactionRole.Guard, 525, 125, 1), SRole(FactionRole.Guard, 300, 375, 1), SRandom(50, 150, 4) }, Chests = new[] { Ch(ChestKind.Gadget, 550, 50), Ch(ChestKind.Vector, 300, 450) } },
                    new CellSet { Tag = SetTag.Tier3, Room = "Corner 1", Variant = 2,
                    SetTraps = new[] { Row(4, 250, 200, 100, 100, 0), Turret(450, 525), Turret(0, 25) },
                    Spawns = new[] { SRole(FactionRole.Shield, 225, 450, 1), SRole(FactionRole.Gunner, 375, 450, 1), SBasic(550, 125, 5), SBasic(50, 150, 5) }, Chests = new[] { Ch(ChestKind.Vector, 300, 425) } } } },
            new CellLayout { Name = "Corner 1 B",
                Walls = new[] { W(125, 0, 25, 200), W(450, 0, 25, 125), W(350, 0, 25, 200), W(225, 0, 25, 200), W(475, 100, 125, 25), W(125, 375, 100, 125), W(375, 375, 100, 125), W(125, 200, 475, 25), W(275, 225, 50, 275), W(550, 300, 50, 300) },
                Made = true,
                Seams = 9,
                Sets = new[] {
                    new CellSet { Tag = SetTag.Tier2, Room = "Corner 1", Variant = 1,
                    Spawns = new[] { SRandom(375, 275, 1), SBasic(175, 550, 5), SRandom(50, 125, 1) }, Chests = new[] { Ch(ChestKind.Upgrade, 450, 300) } },
                    new CellSet { Tag = SetTag.Tier2, Room = "Corner 1", Variant = 2,
                    Spawns = new[] { SRole(FactionRole.Shield, 75, 475, 1), SRole(FactionRole.Gunner, 125, 550, 1), SBasic(475, 550, 4), SRole(FactionRole.Charger, 50, 125, 1) }, Chests = new[] { Ch(ChestKind.Vector, 50, 550) } },
                    new CellSet { Tag = SetTag.Tier3, Room = "Corner 1", Variant = 1,
                    SetTraps = new[] { Turret(0, 125), Laser(250, 175, 350, 175, 1) },
                    Spawns = new[] { SRole(FactionRole.Guard, 375, 275, 1), SRandom(50, 425, 4), SRandom(75, 100, 4) }, Chests = new[] { Ch(ChestKind.Upgrade, 450, 300) } },
                    new CellSet { Tag = SetTag.Tier3, Room = "Corner 1", Variant = 2,
                    SetTraps = new[] { Turret(125, 500), Turret(50, 100) },
                    Spawns = new[] { SRole(FactionRole.Brute, 400, 275, 1), SRole(FactionRole.Shield, 375, 325, 1), SRole(FactionRole.Gunner, 450, 325, 1), SBasic(75, 450, 5), SRole(FactionRole.Lunger, 50, 125, 1) }, Chests = new[] { Ch(ChestKind.Upgrade, 475, 300) } } } },
            new CellLayout { Name = "Corner 1 C",
                Walls = new[] { W(0, 100, 475, 25), W(0, 200, 475, 25), W(0, 300, 50, 300), W(450, 125, 25, 75), W(125, 375, 100, 125), W(375, 375, 100, 125), W(275, 225, 50, 275) },
                Made = true,
                Seams = 4,
                Sets = new[] {
                    new CellSet { Tag = SetTag.Tier2, Room = "Corner 1", Variant = 1,
                    Spawns = new[] { SRandom(525, 125, 1), SBasic(550, 500, 5), SRandom(150, 50, 1) }, Chests = new[] { Ch(ChestKind.Vector, 550, 50) } },
                    new CellSet { Tag = SetTag.Tier2, Room = "Corner 1", Variant = 2,
                    Spawns = new[] { SRole(FactionRole.Shield, 225, 275, 1), SRole(FactionRole.Gunner, 100, 275, 1), SBasic(550, 75, 4), SRole(FactionRole.Charger, 550, 475, 1) }, Chests = new[] { Ch(ChestKind.Upgrade, 150, 300) } },
                    new CellSet { Tag = SetTag.Tier3, Room = "Corner 1", Variant = 1,
                    SetTraps = new[] { Turret(375, 50), Laser(175, 225, 175, 375, 0) },
                    Spawns = new[] { SRole(FactionRole.Guard, 525, 125, 1), SRandom(500, 550, 4), SRandom(100, 550, 4), SRandom(125, 50, 4) }, Chests = new[] { Ch(ChestKind.Vector, 550, 50) } },
                    new CellSet { Tag = SetTag.Tier3, Room = "Corner 1", Variant = 2,
                    SetTraps = new[] { Turret(450, 375), Turret(100, 500) },
                    Spawns = new[] { SRole(FactionRole.Brute, 525, 125, 1), SRole(FactionRole.Shield, 475, 50, 1), SRole(FactionRole.Gunner, 550, 175, 1), SRole(FactionRole.Shield, 525, 475, 1), SRole(FactionRole.Gunner, 475, 550, 1), SBasic(125, 50, 5), SRole(FactionRole.Lunger, 100, 550, 1) }, Chests = new[] { Ch(ChestKind.Gadget, 550, 50), Ch(ChestKind.Vector, 550, 550) } } } },
            new CellLayout { Name = "Square 1 A",
                Walls = new[] { W(500, 550, 50, 50), W(500, 400, 50, 100), W(500, 250, 50, 100), W(500, 100, 50, 100), W(550, 100, 50, 50), W(500, 200, 50, 50), W(500, 350, 50, 50) },
                Pits = new[] { W(100, 550, 100, 50), W(250, 550, 100, 50), W(400, 550, 100, 50), W(100, 400, 100, 100), W(250, 400, 100, 100), W(400, 400, 100, 100), W(100, 250, 100, 100), W(250, 250, 100, 100), W(400, 250, 100, 100), W(100, 100, 100, 100), W(250, 100, 100, 100), W(400, 100, 100, 100) },
                Made = true,
                Seams = 10,
                Sets = new[] {
                    new CellSet { Tag = SetTag.Tier2, Room = "Square 1", Variant = 1,
                    Spawns = new[] { SRandom(50, 125, 1), SRandom(50, 425, 1) }, Chests = new[] { Ch(ChestKind.Vector, 50, 50) } },
                    new CellSet { Tag = SetTag.Tier2, Room = "Square 1", Variant = 2,
                    Spawns = new[] { SRole(FactionRole.Shield, 475, 50, 1), SRole(FactionRole.Gunner, 400, 50, 1), SBasic(50, 475, 4), SBasic(50, 75, 4) }, Chests = new[] { Ch(ChestKind.Upgrade, 550, 50) } },
                    new CellSet { Tag = SetTag.Tier3, Room = "Square 1", Variant = 1,
                    SetTraps = new[] { Turret(50, 0) },
                    Spawns = new[] { SRole(FactionRole.Guard, 475, 50, 1), SRandom(50, 525, 4), SRandom(50, 100, 4) }, Chests = new[] { Ch(ChestKind.Vector, 550, 50) } },
                    new CellSet { Tag = SetTag.Tier3, Room = "Square 1", Variant = 2,
                    SetTraps = new[] { Turret(75, 75), Turret(575, 575) },
                    Spawns = new[] { SRole(FactionRole.Brute, 125, 50, 1), SRole(FactionRole.Shield, 50, 150, 1), SRole(FactionRole.Gunner, 50, 225, 1), SRole(FactionRole.Lunger, 425, 50, 1), SRole(FactionRole.Lunger, 50, 425, 1) }, Chests = new[] { Ch(ChestKind.Upgrade, 50, 75) } } } },
            new CellLayout { Name = "Square 1 B",
                Walls = new[] { W(50, 550, 50, 50), W(50, 400, 50, 100), W(50, 250, 50, 100), W(50, 100, 50, 100), W(0, 100, 50, 50), W(50, 200, 50, 50), W(50, 350, 50, 50) },
                Pits = new[] { W(100, 550, 100, 50), W(250, 550, 100, 50), W(400, 550, 100, 50), W(100, 400, 100, 100), W(250, 400, 100, 100), W(400, 400, 100, 100), W(100, 250, 100, 100), W(250, 250, 100, 100), W(400, 250, 100, 100), W(100, 100, 100, 100), W(250, 100, 100, 100), W(400, 100, 100, 100) },
                Made = true,
                Seams = 6,
                Sets = new[] {
                    new CellSet { Tag = SetTag.Tier2, Room = "Square 1", Variant = 1,
                    Spawns = new[] { SRandom(125, 50, 1), SBasic(550, 75, 5), SRandom(550, 425, 1) }, Chests = new[] { Ch(ChestKind.Vector, 50, 50) } },
                    new CellSet { Tag = SetTag.Tier2, Room = "Square 1", Variant = 2,
                    Spawns = new[] { SBasic(525, 50, 4), SBasic(550, 475, 4) } },
                    new CellSet { Tag = SetTag.Tier3, Room = "Square 1", Variant = 1,
                    SetTraps = new[] { Turret(450, 100) },
                    Spawns = new[] { SRole(FactionRole.Guard, 475, 50, 1), SRandom(175, 50, 4) }, Chests = new[] { Ch(ChestKind.Gadget, 550, 50) } },
                    new CellSet { Tag = SetTag.Tier3, Room = "Square 1", Variant = 2,
                    SetTraps = new[] { Turret(475, 50), Turret(525, 575) },
                    Spawns = new[] { SRole(FactionRole.Shield, 475, 50, 1), SRole(FactionRole.Gunner, 550, 125, 1), SBasic(75, 50, 5), SBasic(550, 475, 5) }, Chests = new[] { Ch(ChestKind.Vector, 550, 50) } } } },
            new CellLayout { Name = "Square 1 C",
                Walls = new[] { W(500, 400, 50, 100), W(500, 250, 50, 100), W(500, 100, 50, 100), W(500, 0, 50, 50), W(550, 450, 50, 50), W(500, 350, 50, 50), W(500, 200, 50, 50) },
                Pits = new[] { W(100, 400, 100, 100), W(250, 250, 100, 100), W(400, 100, 100, 100), W(100, 250, 100, 100), W(100, 100, 100, 100), W(250, 100, 100, 100), W(100, 0, 100, 50), W(250, 0, 100, 50), W(400, 0, 100, 50), W(250, 400, 100, 100), W(400, 400, 100, 100), W(400, 250, 100, 100) },
                Made = true,
                Seams = 9,
                Sets = new[] {
                    new CellSet { Tag = SetTag.Tier2, Room = "Square 1", Variant = 1,
                    Spawns = new[] { SBasic(50, 425, 5), SBasic(50, 75, 5), SRandom(450, 550, 1) } },
                    new CellSet { Tag = SetTag.Tier2, Room = "Square 1", Variant = 2,
                    Spawns = new[] { SRole(FactionRole.Shield, 125, 550, 1), SRole(FactionRole.Gunner, 50, 450, 1), SRole(FactionRole.Charger, 50, 150, 1), SRole(FactionRole.Charger, 425, 550, 1) }, Chests = new[] { Ch(ChestKind.Vector, 50, 525) } },
                    new CellSet { Tag = SetTag.Tier3, Room = "Square 1", Variant = 1,
                    SetTraps = new[] { Turret(50, 150) },
                    Spawns = new[] { SRole(FactionRole.Guard, 50, 475, 1), SRandom(525, 550, 4), SRandom(50, 175, 4) }, Chests = new[] { Ch(ChestKind.Vector, 50, 550) } },
                    new CellSet { Tag = SetTag.Tier3, Room = "Square 1", Variant = 2,
                    SetTraps = new[] { Turret(50, 450), Turret(550, 550) },
                    Spawns = new[] { SRole(FactionRole.Shield, 475, 550, 1), SRole(FactionRole.Gunner, 400, 550, 1), SBasic(75, 550, 5), SBasic(50, 50, 5) }, Chests = new[] { Ch(ChestKind.Vector, 550, 550) } } } },
            new CellLayout { Name = "Square 1 D",
                Walls = new[] { W(50, 400, 50, 100), W(50, 250, 50, 100), W(50, 100, 50, 100), W(50, 0, 50, 50), W(0, 450, 50, 50), W(50, 350, 50, 50), W(50, 200, 50, 50) },
                Pits = new[] { W(100, 400, 100, 100), W(250, 250, 100, 100), W(400, 100, 100, 100), W(100, 250, 100, 100), W(100, 100, 100, 100), W(250, 100, 100, 100), W(100, 0, 100, 50), W(250, 0, 100, 50), W(400, 0, 100, 50), W(250, 400, 100, 100), W(400, 400, 100, 100), W(400, 250, 100, 100) },
                Made = true,
                Seams = 5,
                Sets = new[] {
                    new CellSet { Tag = SetTag.Tier2, Room = "Square 1", Variant = 1,
                    Spawns = new[] { SRandom(125, 550, 1), SBasic(550, 150, 5), SBasic(450, 550, 5) }, Chests = new[] { Ch(ChestKind.Upgrade, 50, 550) } },
                    new CellSet { Tag = SetTag.Tier2, Room = "Square 1", Variant = 2,
                    Spawns = new[] { SRole(FactionRole.Shield, 475, 550, 1), SRole(FactionRole.Gunner, 550, 475, 1), SBasic(75, 550, 4), SRole(FactionRole.Charger, 550, 175, 1) }, Chests = new[] { Ch(ChestKind.Vector, 550, 550) } },
                    new CellSet { Tag = SetTag.Tier3, Room = "Square 1", Variant = 1,
                    SetTraps = new[] { Turret(500, 525) },
                    Spawns = new[] { SRole(FactionRole.Guard, 550, 125, 1), SRandom(500, 550, 4), SRandom(175, 550, 4) }, Chests = new[] { Ch(ChestKind.Upgrade, 550, 50) } },
                    new CellSet { Tag = SetTag.Tier3, Room = "Square 1", Variant = 2,
                    SetTraps = new[] { Turret(575, 575), Turret(0, 275) },
                    Spawns = new[] { SRole(FactionRole.Brute, 475, 550, 1), SRole(FactionRole.Shield, 550, 475, 1), SRole(FactionRole.Gunner, 400, 550, 1), SBasic(550, 175, 5), SRole(FactionRole.Lunger, 175, 550, 1) }, Chests = new[] { Ch(ChestKind.Gadget, 550, 550) } } } },
            new CellLayout { Name = "T 1 A",
                Walls = new[] { W(150, 100, 350, 50), W(150, 450, 350, 50), W(150, 150, 50, 75), W(150, 375, 50, 75), W(500, 100, 100, 150), W(500, 350, 100, 150) },
                Made = true,
                Seams = 8,
                Sets = new[] {
                    new CellSet { Tag = SetTag.Tier2, Room = "T 1", Variant = 1,
                    Spawns = new[] { SRandom(375, 250, 1), SBasic(75, 125, 5), SBasic(100, 550, 5) }, Chests = new[] { Ch(ChestKind.Vector, 450, 300) } },
                    new CellSet { Tag = SetTag.Tier2, Room = "T 1", Variant = 2,
                    SetTraps = new[] { Spike(400, 300, 100, 100, 0) },
                    Spawns = new[] { SBasic(50, 425, 4), SBasic(75, 100, 4), SBasic(350, 275, 4) } },
                    new CellSet { Tag = SetTag.Tier3, Room = "T 1", Variant = 1,
                    SetTraps = new[] { Turret(400, 600), Laser(150, 225, 150, 375, 0) },
                    Spawns = new[] { SRole(FactionRole.Guard, 100, 475, 1), SRandom(100, 125, 4), SRandom(425, 300, 4) }, Chests = new[] { Ch(ChestKind.Vector, 50, 550) } },
                    new CellSet { Tag = SetTag.Tier3, Room = "T 1", Variant = 2,
                    SetTraps = new[] { Turret(125, 475), Turret(525, 25), Spike(250, 300, 100, 100, 0), Slow(50, 100, 100, 100) },
                    Spawns = new[] { SRole(FactionRole.Brute, 400, 250, 1), SRole(FactionRole.Shield, 400, 400, 1), SRole(FactionRole.Gunner, 525, 300, 1), SBasic(75, 550, 5), SRole(FactionRole.Lunger, 150, 50, 1) }, Chests = new[] { Ch(ChestKind.Gadget, 450, 325) } } } },
            new CellLayout { Name = "T 1 B",
                Walls = new[] { W(0, 100, 100, 150), W(0, 350, 100, 150), W(500, 100, 100, 150), W(500, 350, 100, 150), W(100, 100, 150, 50), W(350, 100, 150, 50), W(50, 500, 50, 100), W(500, 500, 50, 100), W(250, 250, 100, 100) },
                Made = true,
                Seams = 14,
                Sets = new[] {
                    new CellSet { Tag = SetTag.Tier2, Room = "T 1", Variant = 1,
                    Spawns = new[] { SRandom(325, 500, 1), SRandom(200, 200, 1), SRandom(500, 50, 1) }, Chests = new[] { Ch(ChestKind.Upgrade, 400, 550) } },
                    new CellSet { Tag = SetTag.Tier2, Room = "T 1", Variant = 2,
                    SetTraps = new[] { Spike(400, 250, 100, 100, 1) },
                    Spawns = new[] { SRole(FactionRole.Shield, 225, 400, 1), SRole(FactionRole.Gunner, 225, 550, 1), SRole(FactionRole.Charger, 150, 50, 1) }, Chests = new[] { Ch(ChestKind.Upgrade, 175, 475) } },
                    new CellSet { Tag = SetTag.Tier3, Room = "T 1", Variant = 1,
                    SetTraps = new[] { Turret(475, 50), Laser(500, 250, 500, 350, 1) },
                    Spawns = new[] { SRole(FactionRole.Guard, 150, 325, 1), SRandom(450, 50, 4) }, Chests = new[] { Ch(ChestKind.Upgrade, 200, 400) } },
                    new CellSet { Tag = SetTag.Tier3, Room = "T 1", Variant = 2,
                    SetTraps = new[] { Turret(500, 550), Turret(450, 0), Spike(200, 350, 100, 100, 1), Slow(450, 250, 100, 100) },
                    Spawns = new[] { SRole(FactionRole.Brute, 350, 450, 1), SRole(FactionRole.Shield, 350, 550, 1), SRole(FactionRole.Gunner, 400, 425, 1), SBasic(175, 50, 5) }, Chests = new[] { Ch(ChestKind.Upgrade, 425, 500) } } } },
            new CellLayout { Name = "T 1 C",
                Walls = new[] { W(100, 100, 350, 50), W(100, 450, 350, 50), W(400, 150, 50, 75), W(400, 375, 50, 75), W(0, 100, 100, 150), W(0, 350, 100, 150) },
                Made = true,
                Seams = 4,
                Sets = new[] {
                    new CellSet { Tag = SetTag.Tier2, Room = "T 1", Variant = 1,
                    Spawns = new[] { SRandom(225, 250, 1), SBasic(525, 75, 5), SBasic(550, 550, 5), SRandom(100, 550, 1) }, Chests = new[] { Ch(ChestKind.Vector, 300, 300) } },
                    new CellSet { Tag = SetTag.Tier2, Room = "T 1", Variant = 2,
                    SetTraps = new[] { Spike(450, 50, 100, 100, 0) },
                    Spawns = new[] { SRole(FactionRole.Shield, 150, 225, 1), SRole(FactionRole.Gunner, 150, 375, 1), SBasic(500, 525, 4), SRole(FactionRole.Charger, 500, 200, 1) }, Chests = new[] { Ch(ChestKind.Vector, 200, 300) } },
                    new CellSet { Tag = SetTag.Tier3, Room = "T 1", Variant = 1,
                    SetTraps = new[] { Turret(575, 50), Laser(100, 250, 100, 350, 0) },
                    Spawns = new[] { SRole(FactionRole.Guard, 150, 225, 1), SRandom(550, 150, 4), SRandom(425, 550, 4) }, Chests = new[] { Ch(ChestKind.Gadget, 200, 300) } },
                    new CellSet { Tag = SetTag.Tier3, Room = "T 1", Variant = 2,
                    SetTraps = new[] { Turret(500, 150), Turret(425, 575), Spike(150, 200, 100, 100, 0), Slow(450, 300, 100, 100) },
                    Spawns = new[] { SRole(FactionRole.Shield, 450, 50, 1), SRole(FactionRole.Gunner, 500, 150, 1), SBasic(525, 500, 5), SBasic(125, 50, 5), SRole(FactionRole.Lunger, 150, 400, 1) }, Chests = new[] { Ch(ChestKind.Vector, 525, 75) } } } },
            new CellLayout { Name = "T 1 D",
                Walls = new[] { W(50, 0, 50, 200), W(500, 0, 50, 200), W(100, 150, 100, 50), W(400, 150, 100, 50), W(150, 350, 100, 150), W(350, 350, 100, 150) },
                Made = true,
                Seams = 1,
                Sets = new[] {
                    new CellSet { Tag = SetTag.Tier2, Room = "T 1", Variant = 1,
                    Spawns = new[] { SBasic(300, 400, 5) } },
                    new CellSet { Tag = SetTag.Tier2, Room = "T 1", Variant = 2,
                    SetTraps = new[] { Spike(250, 100, 100, 100, 1) },
                    Spawns = new[] { SRole(FactionRole.Shield, 500, 475, 1), SRole(FactionRole.Gunner, 475, 550, 1), SBasic(225, 300, 4), SRole(FactionRole.Charger, 50, 550, 1) }, Chests = new[] { Ch(ChestKind.Vector, 550, 550) } },
                    new CellSet { Tag = SetTag.Tier3, Room = "T 1", Variant = 1,
                    SetTraps = new[] { Turret(375, 550), Laser(250, 375, 350, 375, 1) },
                    Spawns = new[] { SRole(FactionRole.Guard, 100, 475, 1), SRandom(450, 250, 4), SRandom(550, 550, 4) }, Chests = new[] { Ch(ChestKind.Vector, 50, 550) } },
                    new CellSet { Tag = SetTag.Tier3, Room = "T 1", Variant = 2,
                    SetTraps = new[] { Turret(150, 600), Turret(575, 500), Spike(300, 100, 100, 100, 1), Slow(250, 300, 100, 100) },
                    Spawns = new[] { SRole(FactionRole.Shield, 500, 475, 1), SRole(FactionRole.Gunner, 475, 550, 1), SBasic(75, 450, 5), SRole(FactionRole.Lunger, 300, 250, 1) }, Chests = new[] { Ch(ChestKind.Vector, 550, 550) } } } },
            new CellLayout { Name = "L 1 A",
                Walls = new[] { W(100, 100, 50, 350), W(450, 100, 50, 350), W(150, 100, 75, 50), W(375, 100, 75, 50), W(100, 500, 150, 100), W(350, 500, 150, 100) },
                Made = true,
                Seams = 2,
                Sets = new[] {
                    new CellSet { Tag = SetTag.Tier2, Room = "L 1", Variant = 1,
                    Spawns = new[] { SBasic(300, 375, 5), SBasic(50, 175, 5), SRandom(500, 50, 1) } },
                    new CellSet { Tag = SetTag.Tier2, Room = "L 1", Variant = 2,
                    SetTraps = new[] { Spike(200, 200, 100, 100, 0) },
                    Spawns = new[] { SRole(FactionRole.Shield, 225, 375, 1), SRole(FactionRole.Gunner, 350, 350, 1), SBasic(500, 50, 4), SRole(FactionRole.Charger, 100, 50, 1) }, Chests = new[] { Ch(ChestKind.Vector, 300, 425) } },
                    new CellSet { Tag = SetTag.Tier3, Room = "L 1", Variant = 1,
                    SetTraps = new[] { Turret(75, 475), Laser(250, 525, 350, 525, 0) },
                    Spawns = new[] { SRole(FactionRole.Guard, 475, 50, 1), SRandom(550, 450, 4), SRandom(50, 425, 4) }, Chests = new[] { Ch(ChestKind.Vector, 550, 50) } },
                    new CellSet { Tag = SetTag.Tier3, Room = "L 1", Variant = 2,
                    SetTraps = new[] { Turret(75, 425), Turret(525, 50), Spike(300, 350, 100, 100, 0), Slow(300, 150, 100, 100) },
                    Spawns = new[] { SRole(FactionRole.Shield, 50, 125, 1), SRole(FactionRole.Gunner, 150, 50, 1), SBasic(550, 175, 5), SRole(FactionRole.Lunger, 50, 475, 1), SRole(FactionRole.Lunger, 550, 500, 1) }, Chests = new[] { Ch(ChestKind.Vector, 75, 50) } } } },
            new CellLayout { Name = "L 1 B",
                Walls = new[] { W(100, 0, 150, 100), W(350, 0, 150, 100), W(100, 500, 150, 100), W(350, 500, 150, 100), W(250, 250, 100, 100), W(100, 150, 50, 75), W(100, 375, 50, 75), W(450, 150, 50, 75), W(450, 375, 50, 75) },
                Made = true,
                Seams = 3,
                Sets = new[] {
                    new CellSet { Tag = SetTag.Tier2, Room = "L 1", Variant = 1,
                    Spawns = new[] { SRandom(225, 200, 1), SBasic(50, 500, 5) }, Chests = new[] { Ch(ChestKind.Vector, 300, 150) } },
                    new CellSet { Tag = SetTag.Tier2, Room = "L 1", Variant = 2,
                    SetTraps = new[] { Spike(300, 400, 100, 100, 1) },
                    Spawns = new[] { SBasic(50, 425, 4), SBasic(50, 75, 4), SBasic(400, 200, 4) } },
                    new CellSet { Tag = SetTag.Tier3, Room = "L 1", Variant = 1,
                    SetTraps = new[] { Turret(575, 600), Laser(250, 100, 350, 100, 1) },
                    Spawns = new[] { SRole(FactionRole.Guard, 225, 200, 1), SRandom(50, 550, 4) }, Chests = new[] { Ch(ChestKind.Gadget, 300, 150) } },
                    new CellSet { Tag = SetTag.Tier3, Room = "L 1", Variant = 2,
                    SetTraps = new[] { Turret(575, 550), Turret(0, 425), Spike(150, 300, 100, 100, 1), Slow(350, 200, 100, 100) },
                    Spawns = new[] { SRole(FactionRole.Brute, 225, 150, 1), SRole(FactionRole.Shield, 375, 150, 1), SRole(FactionRole.Gunner, 300, 100, 1), SBasic(550, 450, 5) }, Chests = new[] { Ch(ChestKind.Gadget, 300, 175) } } } },
            new CellLayout { Name = "L 1 C",
                Walls = new[] { W(100, 0, 150, 100), W(350, 0, 150, 100), W(500, 100, 100, 150), W(500, 350, 100, 150), W(100, 350, 50, 150), W(150, 450, 75, 50), W(250, 250, 100, 100) },
                Made = true,
                Seams = 9,
                Sets = new[] {
                    new CellSet { Tag = SetTag.Tier2, Room = "L 1", Variant = 1,
                    Spawns = new[] { SRandom(350, 150, 1), SBasic(150, 550, 5), SBasic(525, 550, 5) }, Chests = new[] { Ch(ChestKind.Upgrade, 425, 200) } },
                    new CellSet { Tag = SetTag.Tier2, Room = "L 1", Variant = 2,
                    SetTraps = new[] { Spike(300, 450, 100, 100, 0) },
                    Spawns = new[] { SRole(FactionRole.Shield, 325, 200, 1), SRole(FactionRole.Gunner, 450, 175, 1), SBasic(50, 475, 4) }, Chests = new[] { Ch(ChestKind.Upgrade, 400, 250) } },
                    new CellSet { Tag = SetTag.Tier3, Room = "L 1", Variant = 1,
                    SetTraps = new[] { Turret(25, 425), Laser(250, 75, 350, 75, 0) },
                    Spawns = new[] { SRole(FactionRole.Guard, 325, 175, 1), SRandom(100, 550, 4) }, Chests = new[] { Ch(ChestKind.Upgrade, 400, 225) } },
                    new CellSet { Tag = SetTag.Tier3, Room = "L 1", Variant = 2,
                    SetTraps = new[] { Turret(75, 550), Turret(600, 525), Spike(150, 250, 100, 100, 0), Slow(400, 400, 100, 100) },
                    Spawns = new[] { SRole(FactionRole.Brute, 375, 175, 1), SRole(FactionRole.Shield, 400, 300, 1), SRole(FactionRole.Gunner, 500, 300, 1), SBasic(50, 475, 5), SRole(FactionRole.Lunger, 50, 125, 1) }, Chests = new[] { Ch(ChestKind.Upgrade, 450, 225) } } } },
            new CellLayout { Name = "L 1 D",
                Walls = new[] { W(100, 100, 350, 50), W(100, 450, 350, 50), W(400, 150, 50, 75), W(400, 375, 50, 75), W(0, 100, 100, 150), W(0, 350, 100, 150) },
                Made = true,
                Seams = 4,
                Sets = new[] {
                    new CellSet { Tag = SetTag.Tier2, Room = "L 1", Variant = 1,
                    Spawns = new[] { SRandom(500, 125, 1), SRandom(250, 325, 1), SRandom(550, 500, 1) }, Chests = new[] { Ch(ChestKind.Vector, 550, 50) } },
                    new CellSet { Tag = SetTag.Tier2, Room = "L 1", Variant = 2,
                    SetTraps = new[] { Spike(450, 300, 100, 100, 1) },
                    Spawns = new[] { SRole(FactionRole.Shield, 225, 250, 1), SRole(FactionRole.Gunner, 225, 350, 1), SRole(FactionRole.Charger, 550, 75, 1), SRole(FactionRole.Charger, 550, 500, 1) }, Chests = new[] { Ch(ChestKind.Vector, 300, 300) } },
                    new CellSet { Tag = SetTag.Tier3, Room = "L 1", Variant = 1,
                    SetTraps = new[] { Turret(550, 425), Laser(100, 250, 100, 350, 1) },
                    Spawns = new[] { SRole(FactionRole.Guard, 500, 475, 1), SRandom(175, 550, 4), SRandom(125, 50, 4), SRandom(525, 150, 4) }, Chests = new[] { Ch(ChestKind.Vector, 550, 550) } },
                    new CellSet { Tag = SetTag.Tier3, Room = "L 1", Variant = 2,
                    SetTraps = new[] { Turret(525, 450), Turret(475, 50), Spike(150, 300, 100, 100, 1), Slow(450, 50, 100, 100) },
                    Spawns = new[] { SRole(FactionRole.Shield, 500, 475, 1), SRole(FactionRole.Gunner, 475, 550, 1), SBasic(125, 550, 5), SBasic(275, 200, 5) }, Chests = new[] { Ch(ChestKind.Vector, 550, 550) } } } },
            new CellLayout { Name = "S 1 A",
                Walls = new[] { W(500, 100, 100, 150), W(500, 350, 100, 150), W(100, 500, 150, 100), W(350, 500, 150, 100), W(100, 100, 50, 150), W(150, 100, 75, 50), W(250, 250, 100, 100) },
                Made = true,
                Seams = 10,
                Sets = new[] {
                    new CellSet { Tag = SetTag.Tier2, Room = "S 1", Variant = 1,
                    Spawns = new[] { SRandom(225, 450, 1), SBasic(425, 75, 5) }, Chests = new[] { Ch(ChestKind.Upgrade, 300, 500) } },
                    new CellSet { Tag = SetTag.Tier2, Room = "S 1", Variant = 2,
                    SetTraps = new[] { Spike(300, 150, 100, 100, 0) },
                    Spawns = new[] { SRole(FactionRole.Shield, 375, 450, 1), SRole(FactionRole.Gunner, 400, 325, 1), SBasic(50, 475, 4), SBasic(125, 50, 4) }, Chests = new[] { Ch(ChestKind.Upgrade, 450, 400) } },
                    new CellSet { Tag = SetTag.Tier3, Room = "S 1", Variant = 1,
                    SetTraps = new[] { Turret(425, 25), Laser(250, 500, 350, 500, 0) },
                    Spawns = new[] { SRole(FactionRole.Guard, 50, 125, 1), SRandom(325, 425, 4), SRandom(450, 100, 4) }, Chests = new[] { Ch(ChestKind.Vector, 50, 50) } },
                    new CellSet { Tag = SetTag.Tier3, Room = "S 1", Variant = 2,
                    SetTraps = new[] { Turret(575, 75), Turret(0, 475), Spike(200, 400, 100, 100, 0), Slow(350, 200, 100, 100) },
                    Spawns = new[] { SRole(FactionRole.Brute, 375, 425, 1), SRole(FactionRole.Shield, 500, 300, 1), SRole(FactionRole.Gunner, 425, 450, 1), SBasic(50, 50, 5), SBasic(50, 450, 5) }, Chests = new[] { Ch(ChestKind.Upgrade, 450, 375) } } } },
            new CellLayout { Name = "S 1 B",
                Walls = new[] { W(100, 100, 350, 50), W(100, 450, 350, 50), W(400, 150, 50, 75), W(400, 375, 50, 75), W(0, 100, 100, 150), W(0, 350, 100, 150) },
                Made = true,
                Seams = 4,
                Sets = new[] {
                    new CellSet { Tag = SetTag.Tier2, Room = "S 1", Variant = 1,
                    Spawns = new[] { SRandom(200, 250, 1), SRandom(500, 75, 1), SRandom(550, 525, 1) }, Chests = new[] { Ch(ChestKind.Vector, 275, 300) } },
                    new CellSet { Tag = SetTag.Tier2, Room = "S 1", Variant = 2,
                    SetTraps = new[] { Spike(250, 300, 100, 100, 1) },
                    Spawns = new[] { SRole(FactionRole.Shield, 500, 450, 1), SRole(FactionRole.Gunner, 475, 550, 1), SBasic(125, 50, 4), SRole(FactionRole.Charger, 525, 100, 1), SRole(FactionRole.Charger, 175, 400, 1) }, Chests = new[] { Ch(ChestKind.Vector, 550, 525) } },
                    new CellSet { Tag = SetTag.Tier3, Room = "S 1", Variant = 1,
                    SetTraps = new[] { Turret(525, 100), Laser(425, 225, 425, 375, 1) },
                    Spawns = new[] { SRole(FactionRole.Guard, 150, 225, 1), SRandom(500, 500, 4), SRandom(550, 50, 4) }, Chests = new[] { Ch(ChestKind.Gadget, 100, 300) } },
                    new CellSet { Tag = SetTag.Tier3, Room = "S 1", Variant = 2,
                    SetTraps = new[] { Turret(500, 600), Turret(575, 0), Spike(350, 250, 100, 100, 1), Slow(100, 300, 100, 100) },
                    Spawns = new[] { SRole(FactionRole.Shield, 500, 125, 1), SRole(FactionRole.Gunner, 450, 50, 1), SBasic(500, 450, 5), SRole(FactionRole.Lunger, 175, 550, 1), SRole(FactionRole.Lunger, 150, 50, 1) }, Chests = new[] { Ch(ChestKind.Vector, 525, 50) } } } },
            new CellLayout { Name = "S 1 C",
                Walls = new[] { W(150, 100, 350, 50), W(150, 450, 350, 50), W(150, 150, 50, 75), W(150, 375, 50, 75), W(500, 100, 100, 150), W(500, 350, 100, 150) },
                Made = true,
                Seams = 8,
                Sets = new[] {
                    new CellSet { Tag = SetTag.Tier2, Room = "S 1", Variant = 1,
                    Spawns = new[] { SRandom(375, 250, 1), SBasic(50, 425, 5), SBasic(50, 75, 5) }, Chests = new[] { Ch(ChestKind.Vector, 450, 300) } },
                    new CellSet { Tag = SetTag.Tier2, Room = "S 1", Variant = 2,
                    SetTraps = new[] { Spike(50, 200, 100, 100, 0) },
                    Spawns = new[] { SRole(FactionRole.Shield, 375, 250, 1), SRole(FactionRole.Gunner, 375, 350, 1), SBasic(75, 75, 4) }, Chests = new[] { Ch(ChestKind.Vector, 450, 300) } },
                    new CellSet { Tag = SetTag.Tier3, Room = "S 1", Variant = 1,
                    SetTraps = new[] { Turret(400, 225), Laser(525, 250, 525, 350, 0) },
                    Spawns = new[] { SRole(FactionRole.Guard, 100, 475, 1), SRandom(325, 200, 4), SRandom(425, 550, 4) }, Chests = new[] { Ch(ChestKind.Vector, 50, 550) } },
                    new CellSet { Tag = SetTag.Tier3, Room = "S 1", Variant = 2,
                    SetTraps = new[] { Turret(275, 500), Turret(50, 25), Spike(50, 450, 100, 100, 0), Slow(350, 200, 100, 100) },
                    Spawns = new[] { SRole(FactionRole.Shield, 50, 150, 1), SRole(FactionRole.Gunner, 150, 50, 1), SBasic(300, 400, 5), SRole(FactionRole.Lunger, 550, 550, 1) }, Chests = new[] { Ch(ChestKind.Vector, 75, 75) } } } },
            new CellLayout { Name = "S 1 D",
                Walls = new[] { W(100, 0, 150, 100), W(350, 0, 150, 100), W(0, 100, 100, 150), W(0, 350, 100, 150), W(450, 350, 50, 150), W(375, 450, 75, 50), W(250, 250, 100, 100) },
                Made = true,
                Seams = 5,
                Sets = new[] {
                    new CellSet { Tag = SetTag.Tier2, Room = "S 1", Variant = 1,
                    Spawns = new[] { SBasic(225, 475, 5), SBasic(500, 150, 5), SRandom(550, 475, 1) } },
                    new CellSet { Tag = SetTag.Tier2, Room = "S 1", Variant = 2,
                    SetTraps = new[] { Spike(100, 300, 100, 100, 1) },
                    Spawns = new[] { SBasic(500, 200, 4), SRole(FactionRole.Charger, 200, 475, 1) } },
                    new CellSet { Tag = SetTag.Tier3, Room = "S 1", Variant = 1,
                    SetTraps = new[] { Turret(600, 425), Laser(250, 100, 350, 100, 1) },
                    Spawns = new[] { SRole(FactionRole.Guard, 100, 300, 1), SRandom(550, 500, 4) }, Chests = new[] { Ch(ChestKind.Upgrade, 150, 225) } },
                    new CellSet { Tag = SetTag.Tier3, Room = "S 1", Variant = 2,
                    SetTraps = new[] { Turret(575, 400), Turret(125, 550), Spike(150, 350, 100, 100, 1), Slow(450, 150, 100, 100) },
                    Spawns = new[] { SRole(FactionRole.Brute, 150, 225, 1), SRole(FactionRole.Shield, 175, 275, 1), SRole(FactionRole.Gunner, 50, 300, 1), SBasic(550, 500, 5) }, Chests = new[] { Ch(ChestKind.Gadget, 100, 300) } } } },
            new CellLayout { Name = "Line of 4 1 A",
                Walls = new[] { W(150, 100, 350, 50), W(150, 450, 350, 50), W(150, 150, 50, 75), W(150, 375, 50, 75), W(500, 100, 100, 150), W(500, 350, 100, 150) },
                Made = true,
                Seams = 8,
                Sets = new[] {
                    new CellSet { Tag = SetTag.Tier2, Room = "Line of 4 1", Variant = 1,
                    Spawns = new[] { SRandom(375, 250, 1), SBasic(100, 425, 5), SBasic(100, 50, 5) }, Chests = new[] { Ch(ChestKind.Upgrade, 450, 300) } },
                    new CellSet { Tag = SetTag.Tier2, Room = "Line of 4 1", Variant = 2,
                    SetTraps = new[] { Spike(50, 350, 100, 100, 0) },
                    Spawns = new[] { SRole(FactionRole.Shield, 425, 250, 1), SRole(FactionRole.Gunner, 425, 350, 1), SBasic(75, 150, 4), SRole(FactionRole.Charger, 175, 550, 1) }, Chests = new[] { Ch(ChestKind.Upgrade, 500, 300) } },
                    new CellSet { Tag = SetTag.Tier3, Room = "Line of 4 1", Variant = 1,
                    SetTraps = new[] { Turret(375, 50), Laser(500, 250, 500, 350, 0) },
                    Spawns = new[] { SRole(FactionRole.Guard, 375, 250, 1), SRandom(75, 550, 4), SRandom(100, 75, 4) }, Chests = new[] { Ch(ChestKind.Upgrade, 450, 300) } },
                    new CellSet { Tag = SetTag.Tier3, Room = "Line of 4 1", Variant = 2,
                    SetTraps = new[] { Turret(325, 25), Turret(500, 525), Spike(50, 300, 100, 100, 0), Slow(250, 200, 100, 100) },
                    Spawns = new[] { SRole(FactionRole.Brute, 350, 350, 1), SRole(FactionRole.Shield, 400, 225, 1), SRole(FactionRole.Gunner, 400, 375, 1), SBasic(125, 50, 5), SBasic(50, 475, 5) }, Chests = new[] { Ch(ChestKind.Upgrade, 425, 300) } } } },
            new CellLayout { Name = "Line of 4 1 B",
                Walls = new[] { W(0, 100, 100, 150), W(0, 350, 100, 150), W(500, 100, 100, 150), W(500, 350, 100, 150), W(150, 100, 75, 50), W(375, 100, 75, 50), W(150, 450, 75, 50), W(375, 450, 75, 50), W(250, 250, 100, 100) },
                Made = true,
                Seams = 12,
                Sets = new[] {
                    new CellSet { Tag = SetTag.Tier2, Room = "Line of 4 1", Variant = 1,
                    Spawns = new[] { SRandom(400, 250, 1), SBasic(175, 550, 5), SRandom(150, 50, 1) }, Chests = new[] { Ch(ChestKind.Vector, 475, 300) } },
                    new CellSet { Tag = SetTag.Tier2, Room = "Line of 4 1", Variant = 2,
                    SetTraps = new[] { Spike(150, 250, 100, 100, 1) },
                    Spawns = new[] { SRole(FactionRole.Shield, 400, 250, 1), SRole(FactionRole.Gunner, 400, 400, 1), SRole(FactionRole.Charger, 125, 50, 1) }, Chests = new[] { Ch(ChestKind.Vector, 450, 325) } },
                    new CellSet { Tag = SetTag.Tier3, Room = "Line of 4 1", Variant = 1,
                    SetTraps = new[] { Turret(575, 600), Laser(75, 250, 75, 350, 1) },
                    Spawns = new[] { SRole(FactionRole.Guard, 400, 250, 1), SRandom(175, 550, 4), SRandom(100, 50, 4) }, Chests = new[] { Ch(ChestKind.Gadget, 475, 300) } },
                    new CellSet { Tag = SetTag.Tier3, Room = "Line of 4 1", Variant = 2,
                    SetTraps = new[] { Turret(500, 100), Turret(500, 525), Spike(400, 300, 100, 100, 1), Slow(200, 350, 100, 100) },
                    Spawns = new[] { SRole(FactionRole.Shield, 150, 225, 1), SRole(FactionRole.Gunner, 150, 375, 1), SBasic(450, 550, 5), SRole(FactionRole.Lunger, 425, 50, 1) }, Chests = new[] { Ch(ChestKind.Vector, 200, 300) } } } },
            new CellLayout { Name = "Line of 4 1 C",
                Walls = new[] { W(0, 100, 100, 150), W(0, 350, 100, 150), W(500, 100, 100, 150), W(500, 350, 100, 150), W(150, 100, 75, 50), W(375, 100, 75, 50), W(150, 450, 75, 50), W(375, 450, 75, 50), W(200, 200, 50, 200), W(350, 200, 50, 200) },
                Made = true,
                Seams = 12,
                Sets = new[] {
                    new CellSet { Tag = SetTag.Tier2, Room = "Line of 4 1", Variant = 1,
                    Spawns = new[] { SBasic(175, 550, 5), SRandom(475, 50, 1) } },
                    new CellSet { Tag = SetTag.Tier2, Room = "Line of 4 1", Variant = 2,
                    SetTraps = new[] { Spike(100, 300, 100, 100, 0) },
                    Spawns = new[] { SRole(FactionRole.Shield, 450, 225, 1), SRole(FactionRole.Gunner, 450, 375, 1), SBasic(125, 550, 4), SRole(FactionRole.Charger, 75, 50, 1) }, Chests = new[] { Ch(ChestKind.Vector, 450, 300) } },
                    new CellSet { Tag = SetTag.Tier3, Room = "Line of 4 1", Variant = 1,
                    SetTraps = new[] { Turret(450, 75), Laser(400, 375, 500, 375, 0) },
                    Spawns = new[] { SRole(FactionRole.Guard, 450, 225, 1), SRandom(125, 550, 4) }, Chests = new[] { Ch(ChestKind.Vector, 475, 300) } },
                    new CellSet { Tag = SetTag.Tier3, Room = "Line of 4 1", Variant = 2,
                    SetTraps = new[] { Turret(600, 25), Turret(450, 500), Spike(450, 250, 100, 100, 0) },
                    Spawns = new[] { SRole(FactionRole.Shield, 150, 225, 1), SRole(FactionRole.Gunner, 150, 375, 1), SBasic(425, 50, 5), SRole(FactionRole.Lunger, 425, 550, 1) }, Chests = new[] { Ch(ChestKind.Vector, 100, 300) } } } },
            new CellLayout { Name = "Line of 4 1 D",
                Walls = new[] { W(100, 100, 350, 50), W(100, 450, 350, 50), W(400, 150, 50, 75), W(400, 375, 50, 75), W(0, 100, 100, 150), W(0, 350, 100, 150) },
                Made = true,
                Seams = 4,
                Sets = new[] {
                    new CellSet { Tag = SetTag.Tier2, Room = "Line of 4 1", Variant = 1,
                    Spawns = new[] { SRandom(150, 225, 1), SBasic(550, 150, 5), SRandom(550, 475, 1) }, Chests = new[] { Ch(ChestKind.Vector, 100, 300) } },
                    new CellSet { Tag = SetTag.Tier2, Room = "Line of 4 1", Variant = 2,
                    SetTraps = new[] { Spike(250, 200, 100, 100, 1) },
                    Spawns = new[] { SBasic(525, 150, 4), SBasic(425, 550, 4), SBasic(200, 200, 4) } },
                    new CellSet { Tag = SetTag.Tier3, Room = "Line of 4 1", Variant = 1,
                    SetTraps = new[] { Turret(500, 150), Laser(450, 225, 450, 375, 1) },
                    Spawns = new[] { SRole(FactionRole.Guard, 500, 125, 1), SRandom(200, 350, 4), SRandom(500, 550, 4) }, Chests = new[] { Ch(ChestKind.Vector, 550, 50) } },
                    new CellSet { Tag = SetTag.Tier3, Room = "Line of 4 1", Variant = 2,
                    SetTraps = new[] { Turret(550, 600), Turret(600, 25), Spike(150, 350, 100, 100, 1), Slow(450, 50, 100, 100) },
                    Spawns = new[] { SRole(FactionRole.Brute, 150, 225, 1), SRole(FactionRole.Shield, 175, 275, 1), SRole(FactionRole.Gunner, 50, 300, 1), SBasic(550, 550, 5), SRole(FactionRole.Lunger, 500, 200, 1) }, Chests = new[] { Ch(ChestKind.Gadget, 100, 300) } } } },
            new CellLayout { Name = "Relic 1",
                Walls = new[] { W(50, 50, 100, 100), W(450, 50, 100, 100), W(50, 450, 100, 100), W(450, 450, 100, 100), W(175, 175, 75, 25), W(175, 200, 25, 50), W(350, 175, 75, 25), W(400, 200, 25, 50), W(175, 400, 75, 25), W(175, 350, 25, 50), W(350, 400, 75, 25), W(400, 350, 25, 50) },
                Made = true,
                Node = new[] { 300, 300 } },
            new CellLayout { Name = "Shrine 1",
                Walls = new[] { W(75, 75, 125, 25), W(75, 100, 25, 100), W(400, 75, 125, 25), W(500, 100, 25, 100), W(75, 500, 125, 25), W(75, 400, 25, 100), W(400, 500, 125, 25), W(500, 400, 25, 100), W(200, 200, 50, 50), W(350, 200, 50, 50), W(200, 350, 50, 50), W(350, 350, 50, 50) },
                Made = true,
                Node = new[] { 300, 300 } },
            new CellLayout { Name = "Crossfire A",
                Walls = new[] { W(125, 125, 75, 75), W(125, 400, 75, 75), W(400, 125, 75, 75), W(400, 400, 75, 75) },
                SetTraps = new[] { Turret(212, 162), Turret(388, 162), Turret(212, 438), Turret(388, 438) },
                Spawns = new[] { SRole(FactionRole.Gunner, 75, 75, 1), SRole(FactionRole.Gunner, 525, 525, 1), SRole(FactionRole.Shield, 525, 75, 1), SRole(FactionRole.Shield, 75, 525, 1), SBasic(90, 300, 4), SBasic(510, 300, 4) },
                Chests = new[] { Ch(ChestKind.Upgrade, 300, 300) },
                Made = true,
                LowWalls = new[] { W(225, 200, 50, 25), W(325, 200, 50, 25), W(225, 375, 50, 25), W(325, 375, 50, 25) } },
            new CellLayout { Name = "Lighthouse",
                Walls = new[] { W(75, 75, 50, 50), W(75, 475, 50, 50), W(475, 75, 50, 50), W(475, 475, 50, 50) },
                SetTraps = new[] { Laser(100, 300, 500, 300, 0, 2, 1), Slow(200, 200, 200, 200) },
                Spawns = new[] { SRole(FactionRole.Lunger, 150, 60, 1), SRole(FactionRole.Lunger, 450, 540, 1), SRole(FactionRole.Charger, 540, 150, 1), SRole(FactionRole.Charger, 60, 450, 1), SBasic(60, 180, 3), SBasic(540, 420, 3) },
                Chests = new[] { Ch(ChestKind.Generic, 300, 300), Ch(ChestKind.Vector, 550, 50) },
                Made = true },
            new CellLayout { Name = "Moat",
                Walls = new int[0][],
                Pits = new[] { W(125, 125, 350, 75), W(125, 400, 350, 75), W(125, 200, 75, 200), W(400, 200, 75, 200) },
                Spawns = new[] { SRole(FactionRole.Lobber, 225, 300, 1), SRole(FactionRole.Lobber, 375, 300, 1), SRole(FactionRole.Shield, 75, 75, 1), SRole(FactionRole.Shield, 525, 525, 1), SBasic(525, 75, 4), SBasic(75, 525, 4) },
                Chests = new[] { Ch(ChestKind.Upgrade, 300, 300) },
                Made = true,
                Floors = new[] { Floor(0, 125, 262, 75, 75, 0, 1600, 700, 0, 0, 2, 60, 0), Floor(0, 400, 262, 75, 75, 0, 1600, 700, 0, 1150, 2, 60, 0), Floor(2, 262, 125, 75, 75, 0, 1000, 1000, 0, 0, 0, 0, 0), Floor(2, 262, 400, 75, 75, 0, 1000, 1000, 0, 0, 0, 0, 0) } },
            new CellLayout { Name = "Crusher",
                Walls = new[] { W(150, 125, 300, 25), W(150, 450, 300, 25) },
                Spawns = new[] { SRole(FactionRole.Brute, 90, 300, 1), SRole(FactionRole.Brute, 510, 300, 1), SBasic(75, 75, 3), SBasic(525, 75, 3), SBasic(75, 525, 3), SBasic(525, 525, 3) },
                Chests = new[] { Ch(ChestKind.Buildable, 300, 300) },
                Made = true,
                Shifters = new[] { Shift(200, 225, 50, 150, 0, 350, 1300, 1, 0, 2, 75, 0), Shift(350, 225, 50, 150, 0, 350, 1300, 1, 825, 2, -75, 0) } },
            new CellLayout { Name = "Checkerboard",
                Walls = new int[0][],
                SetTraps = new[] { Spike(100, 100, 100, 100, 0), Spike(100, 200, 100, 100, 1), Spike(100, 300, 100, 100, 0), Spike(100, 400, 100, 100, 1), Spike(200, 100, 100, 100, 1), Spike(200, 200, 100, 100, 0), Spike(200, 300, 100, 100, 1), Spike(200, 400, 100, 100, 0), Spike(300, 100, 100, 100, 0), Spike(300, 200, 100, 100, 1), Spike(300, 300, 100, 100, 0), Spike(300, 400, 100, 100, 1), Spike(400, 100, 100, 100, 1), Spike(400, 200, 100, 100, 0), Spike(400, 300, 100, 100, 1), Spike(400, 400, 100, 100, 0) },
                Spawns = new[] { SRole(FactionRole.Charger, 60, 60, 1), SRole(FactionRole.Charger, 540, 540, 1), SRole(FactionRole.Lunger, 540, 60, 1), SRole(FactionRole.Lunger, 60, 540, 1), SBasic(60, 300, 4), SBasic(540, 300, 4) },
                Chests = new[] { Ch(ChestKind.Gadget, 300, 300) },
                Made = true },
            new CellLayout { Name = "Barracks A",
                Walls = new[] { W(175, 0, 25, 125), W(175, 475, 25, 125), W(400, 0, 25, 125), W(400, 475, 25, 125) },
                Spawns = new[] { SBasic(90, 75, 7), SBasic(510, 75, 7), SBasic(90, 525, 7), SBasic(510, 525, 7), SRole(FactionRole.Guard, 240, 300, 1), SRole(FactionRole.Guard, 360, 300, 1) },
                Chests = new[] { Ch(ChestKind.Vector, 60, 60), Ch(ChestKind.Generic, 540, 540) },
                Made = true,
                LowWalls = new[] { W(25, 150, 125, 25), W(25, 425, 125, 25), W(450, 150, 125, 25), W(450, 425, 125, 25) } },
            new CellLayout { Name = "Strongroom",
                Walls = new[] { W(150, 200, 300, 25), W(150, 225, 25, 175), W(425, 225, 25, 175), W(175, 375, 75, 25), W(350, 375, 75, 25) },
                SetTraps = new[] { Laser(250, 387, 350, 387, 0), Turret(137, 300), Turret(463, 300) },
                Spawns = new[] { SRole(FactionRole.Guard, 240, 460, 1), SRole(FactionRole.Guard, 360, 460, 1), SRole(FactionRole.Brute, 300, 120, 1), SBasic(75, 300, 4), SBasic(525, 300, 4) },
                Chests = new[] { Ch(ChestKind.Upgrade, 240, 290), Ch(ChestKind.Vector, 360, 290) },
                Made = true },
            new CellLayout { Name = "Mortar Nest",
                Walls = new[] { W(150, 150, 50, 50), W(150, 400, 50, 50), W(400, 150, 50, 50), W(400, 400, 50, 50) },
                SetTraps = new[] { Slow(200, 200, 200, 200), Slow(250, 100, 100, 100), Slow(250, 400, 100, 100), Slow(100, 250, 100, 100), Slow(400, 250, 100, 100) },
                Spawns = new[] { SRole(FactionRole.Lobber, 120, 120, 1), SRole(FactionRole.Lobber, 480, 120, 1), SRole(FactionRole.Lobber, 120, 480, 1), SRole(FactionRole.Lobber, 480, 480, 1), SBasic(300, 300, 6) },
                Chests = new[] { Ch(ChestKind.Generic, 50, 50), Ch(ChestKind.Vector, 550, 550) },
                Made = true,
                LowWalls = new[] { W(50, 175, 100, 25), W(50, 400, 100, 25), W(450, 175, 100, 25), W(450, 400, 100, 25), W(175, 50, 25, 100), W(175, 450, 25, 100), W(400, 50, 25, 100), W(400, 450, 25, 100) } },
        };

        // The room-like layouts (doorways) and the junction ones, by name: a piece's dead ends, corridors, corners and junctions take
        // them when they're in `All` (the retired ones were; a cell you make with one of these names takes its role), else any cell.
        const string CornerClosets = "Corner Closets", VaultRoom = "Vault Room", Barracks = "Barracks", CornerVaults = "Corner Vaults", HallAlcoves = "Hall & Alcoves", SafeRoom = "Safe Room";
        static readonly string[] RoomLikeNames = { CornerClosets, VaultRoom, Barracks, CornerVaults, HallAlcoves, SafeRoom };
        static readonly string[] Junction = { CornerVaults, "Four Pillars", "Pillar Field", "Diagonal Cross" };

        /// Is layout `index` one of the room-like ones (doorways, Corner Closets to Safe Room)? The Cell Editor lists them apart.
        public static bool RoomLike(int index) => index >= 0 && index < All.Length && Array.IndexOf(RoomLikeNames, All[index].Name) >= 0;

        /// The retired roll (every cell its own random layout by its role in the piece) for a room with no hand-made room to take: off in
        /// the game since Dec 4 (Docs/RoomTiers.md: every room is hand-made, one with none of its shape is bare floor); the test suites
        /// that load the retired cells turn it on to test how cells work.
        public static bool OldRoll;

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
                if (OldRoll)
                    foreach (var c in list)
                    {
                        var p = PlanOf(cells, c[0], c[1]);
                        if (p.Layout >= 0) plans[Key(c[0], c[1])] = p;
                    }
            }
            MarkSeams(plans, cells);
            return plans;
        }

        /// A cell's layout and how many quarter turns (clockwise) it is turned.
        public struct CellPlan { public int Layout, Rot, Set, LootSet, Odds; public bool Mirror; public byte Seams; }  // Seams: 1 the cell to the right, 2 the one below, is the same piece's (an open seam: walls meeting over it join, `AddBridges`)  // Set 0: the base contents, n: its Sets[n - 1]; LootSet: the same for its chests (a Combat + Loot piece, CellSets.cs); Mirror: flipped left to right before the turn (a hand-made room's TURN + MIRROR, RoomDesigns.cs)

        /// A layout turned `rot` quarter turns clockwise about the cell's middle: (x, y) goes to (600 - y, x).
        public sealed class Turned
        {
            public int[][] Walls, Pits, SetTraps;
            public int[][] LowWalls = new int[0][];  // (LowWalls.cs)
            public int[][] Shifters = new int[0][];  // (shifting walls: `ShiftingWalls.Turned`)
            public int[][] Floors = new int[0][];    // (moving floors: `FloorRows.Turned`)
            public SetSpawn[] Spawns;
            public int[][] Chests;  // (each kind + 1, x, y)
            public int[] Node;      // (the NODE spot, or null)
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

        public static void ForgetTurned()
        {
            lock (turnedCache)
                turnedCache.Clear();
        }

        public static Turned TurnedOf(CellPlan plan)
        {
            long key = ((((long)plan.Layout) * 2 + (plan.Mirror ? 1 : 0)) * 4 + (plan.Rot & 3)) * 4096 + plan.Set * 64 + plan.LootSet;
            Turned t;
            lock (turnedCache)
            {
                if (turnedCache.TryGetValue(key, out t))
                    return t;
                var l = LayoutOf(plan);
                if (plan.Mirror)
                    l = Mirrored(l);
                int k = plan.Rot & 3;
                t = new Turned { Walls = new int[l.Walls.Length][], Pits = new int[l.Pits.Length][], SetTraps = new int[l.SetTraps.Length][], Spawns = new SetSpawn[l.Spawns.Length], Chests = new int[l.Chests.Length][] };
                for (int i = 0; i < l.Walls.Length; i++) t.Walls[i] = TurnRect(l.Walls[i], k);
                for (int i = 0; i < l.Pits.Length; i++) t.Pits[i] = l.Pits[i].Length == 3 ? TurnPoint(l.Pits[i], k) : TurnRect(l.Pits[i], k);
                for (int i = 0; i < l.SetTraps.Length; i++) t.SetTraps[i] = TurnSetTrap(l.SetTraps[i], k);
                t.LowWalls = Array.ConvertAll(l.LowWalls ?? new int[0][], w => TurnRect(w, k));
                t.Shifters = Array.ConvertAll(l.Shifters ?? new int[0][], s => ShiftingWalls.Turned(s, k, Cell));
                t.Floors = Array.ConvertAll(l.Floors ?? new int[0][], s => FloorRows.Turned(s, k, Cell));
                for (int i = 0; i < l.Chests.Length; i++)
                {
                    var at = TurnPoint(new[] { l.Chests[i][1], l.Chests[i][2] }, k);
                    t.Chests[i] = (int[])l.Chests[i].Clone();  // (its code and NOTHING chance kept)
                    t.Chests[i][1] = at[0];
                    t.Chests[i][2] = at[1];
                }
                if (l.Node != null)
                    t.Node = TurnPoint(l.Node, k);
                for (int i = 0; i < l.Spawns.Length; i++)
                {
                    var at = TurnPoint(new[] { l.Spawns[i].X, l.Spawns[i].Y }, k);
                    t.Spawns[i] = l.Spawns[i].At(at[0], at[1]);
                }
                turnedCache[key] = t;
            }
            return t;
        }

        /// A layout flipped left to right (x to Cell - x): walls, pits, set traps (a moving laser sweeps and spins the other way), chests, enemies.
        public static CellLayout Mirrored(CellLayout l)
        {
            Func<int[], int[]> pt = p => { var c = (int[])p.Clone(); c[0] = Cell - p[0]; return c; };
            Func<int[], int[]> box = b => { var c = (int[])b.Clone(); c[0] = Cell - (b[0] + b[2]); return c; };
            Func<int[][], Func<int[], int[]>, int[][]> all = (a, f) => Array.ConvertAll(a ?? new int[0][], x => f(x));
            var m = new CellLayout
            {
                Name = l.Name, Sets = Array.ConvertAll(l.Sets ?? new CellSet[0], CellSets.Mirrored), ActiveSet = l.ActiveSet,
                Walls = all(l.Walls, box),
                Pits = all(l.Pits, p => p.Length == 3 ? pt(p) : box(p)),
                LowWalls = all(l.LowWalls, box),
                Chests = all(l.Chests, c => { var d = (int[])c.Clone(); d[1] = Cell - c[1]; return d; }),
                Spawns = Array.ConvertAll(l.Spawns ?? new SetSpawn[0], s => s.At(Cell - s.X, s.Y)),
                Shifters = all(l.Shifters, s => ShiftingWalls.Mirrored(s, Cell)),
                Floors = all(l.Floors, s => FloorRows.Mirrored(s, Cell)),
                Node = l.Node == null ? null : pt(l.Node),
            };
            m.SetTraps = all(l.SetTraps, t =>
            {
                var c = (int[])t.Clone();
                if (Wiring.TwoPoint(t[0]))
                {
                    c[1] = Cell - t[1]; c[3] = Cell - t[3];
                    if (t[0] == (int)TrapKind.Door && c.Length > 6)
                        c[6] = -c[6];  // (a door swings the other way in a mirror)
                    else if (c.Length > 7)
                        c[7] = -c[7];  // (its left and clockwise are the other way round in a mirror)
                }
                else if (Wiring.IsPoint(t[0]))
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
            if (Wiring.TwoPoint(s[0]))  // (a laser's or door's two ends turn as points)
            {
                var a = TurnPoint(new[] { s[1], s[2] }, k);
                var b = TurnPoint(new[] { s[3], s[4] }, k);
                r[1] = a[0]; r[2] = a[1]; r[3] = b[0]; r[4] = b[1];
                return r;
            }
            var at = Wiring.IsPoint(s[0]) ? TurnPoint(new[] { s[1], s[2] }, k) : TurnRect(new[] { s[1], s[2], s[3], s[4] }, k);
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
                int tier = 0, setBits = 0;
                foreach (int gi in group)
                {
                    tier = Math.Max(tier, rooms[gi].Tier);
                    setBits |= rooms[gi].Sets;
                }
                byte roll = 0;
                foreach (int gi in group)
                    roll = Math.Max(roll, rooms[gi].Roll);
                bool node = false, calm = false;
                int nodeKind = -1;
                foreach (int gi in group)
                    calm |= RoomFog.IsVendorRoom(rooms[gi].Kind);  // (a vendor's room: nothing moving round its stall)
                foreach (int gi in group)
                    if (rooms[gi].Kind == RoomKind.Node)
                    {
                        node = true;  // (a node room rolls only your node rooms: Docs/NodeRooms.md)
                        if (rooms[gi].Mini > 0)
                            nodeKind = rooms[gi].Mini - 1;  // (its node's kind, kept in Mini: GridNodeRoomFor)
                    }
                var named = JobCardOf(rooms, group);  // (a buff room's or a mini-boss room's own designs: Docs/BuffRooms.md)
                var made = named != PieceCard.None ? RoomDesigns.Roll(list, tier, setBits, true, RoomDesign.JobOf(named) - 1, roll: roll) : null;
                if (made == null && named != PieceCard.MiniBossRoom)  // (a buff room with no design of its own takes a piece's; a mini-boss room stays open floor)
                    made = Designed(rooms, group) ? RoomDesigns.Roll(list, tier, setBits, node, nodeKind, calm, roll) : null;  // (one of your LIVE rooms of its shape, its contents by tier: RoomDesigns.cs)
                foreach (var c in list)
                {
                    if (made != null)
                    {
                        if (made.TryGetValue(Key(c[0], c[1]), out var mp))
                            plans[Key(c[0], c[1])] = mp;
                        continue;
                    }
                    if (!OldRoll || node || named == PieceCard.MiniBossRoom)
                        continue;  // (no room of yours for this shape: bare floor inside its walls)
                    var plan = PickSets(PlanOf(cells, c[0], c[1]), tier, setBits, c[0], c[1]);
                    if (plan.Layout < 0)
                        continue;  // (no cell to take: bare floor)
                    plans[Key(c[0], c[1])] = plan;
                }
            }
            lock (forced)
                foreach (var kv in forced)
                    if (plans.ContainsKey(kv.Key) || groups.Exists(g => g.Contains(kv.Key)))  // (a cell the roll left bare too: no cell in the roll yet)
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

        /// The named card whose own designs this room rolls: a buff room's, or a placed mini-boss room's (won or not, so its walls stay as they were).
        static PieceCard JobCardOf(IList<ExpansionRoom> rooms, IEnumerable<int> group)
        {
            foreach (int i in group)
            {
                var r = rooms[i];
                if (r.Kind == RoomKind.Buff)
                    return RoomCards.OfRoom(r)?.Card ?? PieceCard.None;
                if (!r.Floating && r.Owner != 0 && (r.Kind == RoomKind.Gatekeeper || r.Kind == RoomKind.Combat && FactionMinis.Is((EnemyType)r.Mini)))
                    return PieceCard.MiniBossRoom;
            }
            return PieceCard.None;
        }

        /// Is this piece one of your hand-made rooms? Placed pieces, mystery and surprise rooms are (Docs/RoomTiers.md); the Grid core
        /// (CoreLayouts) and mini-boss rooms aren't.
        static bool Designed(IList<ExpansionRoom> rooms, IEnumerable<int> group)
        {
            foreach (int i in group)
                if (rooms[i].Kind == RoomKind.Gatekeeper || Expansion.IsGridCore(rooms[i]))
                    return false;
            return true;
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
                    return Any(rng);
                case 1:
                {
                    int d = nb[0] ? 0 : nb[1] ? 1 : nb[2] ? 2 : 3;  // the way in
                    int pick = rng.Int(3);
                    int vault = IndexOf(VaultRoom), other = IndexOf(pick == 0 ? SafeRoom : Barracks);
                    if (pick == 2 && vault >= 0)  // (doorways east and west: turned so they line up with the way in)
                        return new CellPlan { Layout = vault, Rot = d == 1 || d == 3 ? 0 : 1 };
                    if (pick < 2 && other >= 0)
                        return new CellPlan { Layout = other, Rot = (d + 2) & 3 };  // (their door or strip is on the far side from the way in)
                    return Any(rng);
                }
                case 2:
                    if (nb[0] == nb[2])  // a corridor: N-S or E-W
                    {
                        bool eastWest = nb[1];
                        int hall = IndexOf(rng.Int(10) < 6 ? HallAlcoves : VaultRoom);
                        return hall >= 0 ? new CellPlan { Layout = hall, Rot = eastWest ? 0 : 1 } : Any(rng);
                    }
                    {
                        int corner = IndexOf(rng.Int(2) == 0 ? CornerClosets : CornerVaults);
                        return corner >= 0 ? new CellPlan { Layout = corner, Rot = rng.Int(4) } : Any(rng);
                    }
                default:
                {
                    int junction = IndexOf(Junction[rng.Int(Junction.Length)]);
                    return junction >= 0 ? new CellPlan { Layout = junction, Rot = rng.Int(4) } : Any(rng);
                }
            }
        }

        /// Any cell, turned any way; none at all (Layout -1): the cell stays bare floor.
        static CellPlan Any(DetRandom rng)
        {
            var any = Every();
            int pick = any.Length > 0 ? any[rng.Int(any.Length)] : -1;
            return new CellPlan { Layout = pick, Rot = rng.Int(4) };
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
            foreach (var w in t.LowWalls)
                if (InPit(w, d.X, d.Y, pad))
                    return true;
            foreach (var w in t.Pits)  // (a pit stops standing as a wall does: placed enemies keep off it)
                if (InPit(w, d.X, d.Y, pad))
                    return true;
            return false;
        }

        /// The layout a plan builds: the plain one with its content set in, if it has one (CellSets.cs).
        public static CellLayout LayoutOf(CellPlan plan) => CellSets.Apply(All[plan.Layout], plan);

        /// A pit as a box: round pits (x, y, r) are retired (owner, Dec 3), so an old one, from saved edits, is the square round it.
        public static int[] SquarePit(int[] p) => p.Length == 3 ? new[] { p[0] - p[2], p[1] - p[2], p[2] * 2, p[2] * 2 } : p;

        /// Is (x, y) (cell-local) inside this pit grown by pad? A pit is x, y, w, h (a box) or x, y, r (round).
        public static bool InPit(int[] p, float x, float y, float pad)
        {
            if (p.Length == 3)
            {
                float dx = x - p[0], dy = y - p[1], r = p[2] + pad;
                return dx * dx + dy * dy < r * r;
            }
            return x > p[0] - pad && x < p[0] + p[2] + pad && y > p[1] - pad && y < p[1] + p[3] + pad;
        }

        /// A room's pits from its cells' layouts, as boxes in world space.
        public static void AddPits(List<Solid> to, ExpansionRoom r, Dictionary<long, CellPlan> plans)
        {
            foreach (var o in CellOrigins(r))
            {
                CellOf(o.X + 1, o.Y + 1, out int cx, out int cy);
                if (!plans.TryGetValue(Key(cx, cy), out var plan))
                    continue;
                var t = TurnedOf(plan);
                foreach (var p in t.Pits)
                    to.Add(BoxToWorld(o, SquarePit(p)));  // (round pits are retired: an old one is built square)
                if (RoomTraps.Eligible(r))  // (and the trap odds squares that rolled a pit, where the room's traps are built)
                    foreach (var p in RoomTraps.OddsPits(t.SetTraps, cx, cy, plan.Odds))
                        to.Add(BoxToWorld(o, p));
            }
            AddBridges(to, r, plans, t => t.Pits);
        }

        /// A room's low walls from its cells' layouts, as boxes in world space (LowWalls.cs).
        public static void AddLowWalls(List<Solid> to, ExpansionRoom r, Dictionary<long, CellPlan> plans)
        {
            foreach (var o in CellOrigins(r))
            {
                CellOf(o.X + 1, o.Y + 1, out int cx, out int cy);
                if (plans.TryGetValue(Key(cx, cy), out var plan))
                    foreach (var w in TurnedOf(plan).LowWalls)
                        to.Add(BoxToWorld(o, w));
            }
            AddBridges(to, r, plans, t => t.LowWalls);
        }

        /// The NODE spot of the cell holding this point (`CellLayout.Node`, turned), in the world; false if its cell has no plan or no spot.
        public static bool NodeSpot(V2 p, Dictionary<long, CellPlan> plans, out V2 at)
        {
            at = p;
            CellOf(p.X, p.Y, out int cx, out int cy);
            if (plans == null || !plans.TryGetValue(Key(cx, cy), out var plan))
                return false;
            var n = TurnedOf(plan).Node;
            if (n == null)
                return false;
            var o = new V2(Expansion.GridX0 + cx * Expansion.GridCell, Expansion.GridY0 + cy * Expansion.GridCell);
            at = ToWorld(o, n[0], n[1]);
            return true;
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

        /// The spot nearest `want` in this room that a chest can stand on: off its cells' walls, low walls and pits, out of its doorways and
        /// `ChestApart` from the spots taken; `want` itself if there is none. `room`: how much clear floor it needs round it.
        public static V2 ClearSpot(V2 want, ExpansionRoom r, Dictionary<long, CellPlan> plans, IList<V2> taken, float room = 44f)
        {
            const float edge = 120f, step = 30f, door = 190f;
            V2 best = want;
            float bestD = float.MaxValue;
            for (float y = r.Y + edge; y <= r.Y1 - edge; y += step)
                for (float x = r.X + edge; x <= r.X1 - edge; x += step)
                {
                    var p = new V2(x, y);
                    float d = p.DistanceTo(want);
                    if (d >= bestD || Blocked(p, room, plans))
                        continue;
                    bool clear = true;
                    for (float m = r.X + Expansion.GridCell / 2f; clear && m < r.X1; m += Expansion.GridCell)  // (a door stands in the middle of a cell's side)
                        clear = p.DistanceTo(new V2(m, r.Y)) >= door && p.DistanceTo(new V2(m, r.Y1)) >= door;
                    for (float m = r.Y + Expansion.GridCell / 2f; clear && m < r.Y1; m += Expansion.GridCell)
                        clear = p.DistanceTo(new V2(r.X, m)) >= door && p.DistanceTo(new V2(r.X1, m)) >= door;
                    if (clear && taken != null)
                        foreach (var t in taken)
                            clear &= p.DistanceTo(t) >= ChestApart;
                    if (clear) { best = p; bestD = d; }
                }
            return best;
        }

        public const float ChestApart = 130f;  // two chests on clear spots stand at least this far apart

        /// Where a group's member stands: the wanted spot, or one nearer the group's middle if a wall is there.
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
        /// The floor grid at p (owner Dec 1): a grid piece's cell (and each of the core's four) has its own, CellLayouts.Square px squares from Inset in off its lattice
        /// lines (so the walls sit in the gutter between cells, never across a square); everywhere else (the hub, the core, rooms off the
        /// lattice) the world's 50 px grid from (0, 0). Returns the square's size; origin is a grid crossing.
        public float FloorGridAt(V2 p, out V2 origin) => FloorGridAt(p, out origin, out _);

        /// A Grid run's map has its core.
        public bool HasGridCore => Expanded.Exists(Expansion.IsGridCore);

        /// The same, with the square's height too (the same in every room now; kept for the floor's two steps).
        public float FloorGridAt(V2 p, out V2 origin, out float stepY)
        {
            foreach (var r in Expanded)
                if (p.X >= r.X && p.X <= r.X1 && p.Y >= r.Y && p.Y <= r.Y1 && CellLayouts.OnLattice(r))  // (the core's four cells too)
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
