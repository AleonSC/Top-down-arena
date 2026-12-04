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

        // The plans (owner Dec 4, Docs/CleanSlate.md: retired to Retired/CoreLayouts.txt, each made again in the Cell Editor's GRID CORE tab).
        public static readonly CoreLayout[] All =
        {
            new CoreLayout { Id = CoreLayoutId.Colonnade, Name = "Colonnade", Blurb = "",
                Pieces = new int[0][] },
            new CoreLayout { Id = CoreLayoutId.Citadel, Name = "Citadel", Blurb = "",
                Pieces = new int[0][] },
            new CoreLayout { Id = CoreLayoutId.CircuitBoard, Name = "Circuit Board", Blurb = "",
                Pieces = new int[0][] },
            new CoreLayout { Id = CoreLayoutId.Bastions, Name = "Bastions", Blurb = "",
                Pieces = new int[0][] },
            new CoreLayout { Id = CoreLayoutId.Terraces, Name = "Terraces", Blurb = "",
                Pieces = new int[0][] },
            new CoreLayout { Id = CoreLayoutId.ShatteredPlaza, Name = "Shattered Plaza", Blurb = "",
                Pieces = new int[0][] },
            new CoreLayout { Id = CoreLayoutId.HedgeMaze, Name = "Hedge Maze", Blurb = "",
                Pieces = new int[0][] },
            new CoreLayout { Id = CoreLayoutId.Reactor, Name = "Reactor", Blurb = "",
                Pieces = new int[0][] },
            new CoreLayout { Id = CoreLayoutId.Trenches, Name = "Trenches", Blurb = "",
                Pieces = new int[0][] },
            new CoreLayout { Id = CoreLayoutId.Pinball, Name = "Pinball", Blurb = "",
                Pieces = new int[0][] },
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
        /// get a sleeping group of the wave's faction, its loot spots a loot stash (`DropStash`), and (once a map) its chests stand where they were put.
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

        /// Host: one loot stash at a plan's loot piece (`CoreLayouts.Loot`; the cells' rolled bonus loot is gone since Dec 4,
        /// Docs/CleanSlate.md): `6 + wave` vectors in pickups, now and then (a quarter each) a small vector pickup or a health orb, a full
        /// copy for each player.
        void DropStash(V2 at, DetRandom roll)
        {
            bool vec = roll.Float() < 0.25f, orb = roll.Float() < 0.25f;
            foreach (int owner in LootOwners())  // (a full copy each)
            {
                int gold = 6 + Math.Max(0, Wave);  // (vectors: Docs/OneCurrency.md)
                while (gold > 0)
                {
                    int v = Math.Min(5, gold);
                    gold -= v;
                    AddCoin(owner, v, at, 6f, 16f);
                }
                if (vec)
                    AddCoin(owner, 4, at, 6f, 16f);
                if (orb)
                    SpawnOrb(at, false, owner: owner);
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
