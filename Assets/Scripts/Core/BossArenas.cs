using System;
using System.Collections.Generic;

namespace Arena
{
    /// A boss arena (Docs/BossArenas.md): the room one boss is fought in. A box round the hub, grown (or shrunk) on each side on its own,
    /// and a plan of the Grid Core's pieces (CoreLayouts' kinds: walls, pillars, crates, sleepers, loot, chests, pits, set traps).
    public class BossArena
    {
        public EnemyType Boss;  // the boss (the Twin Reapers: ReaperOfDusk, Reaper of Dawn shares it)
        public string Name;
        /// How far the box reaches past the hub on each side, in px (BossArenas.MinMargin..MaxMargin, whole squares): the box is
        /// (-Left, -Top) to (Game.Width + Right, Game.Height + Bottom), so all 0 is the hub.
        public int Left, Right, Top, Bottom;
        /// The plan in the arena's frame: CoreLayouts' piece kinds, 100 a square (BossArenas.Sq), the frame's (0, 0) the hub's top-left
        /// corner (so a piece in the left or top margin has a negative x or y) and a square BossArenas.Square px in the world.
        public int[][] Pieces;
        internal BossArenaPlan Built;  // (BossArenas.Plan's cache)
    }

    /// The boss arenas: one per boss, the Twin Reapers' two share one (11). Edited in the Cell Editor's BOSS ARENAS tab
    /// (Game/BossArenaEditorUi.cs, BossArenaEdits.cs); SAVE in the Unity editor folds an edit into `All` (LayoutFold.Arenas).
    public static class BossArenas
    {
        /// The frame: 100 a square (the Grid Core's units), a square the hub's floor grid (RoomTraps.Tile, 50 px).
        public const int Sq = CoreLayouts.Sq;
        public const float Square = RoomTraps.Tile, FrameToWorld = Square / Sq;
        /// A side's margin, px: at most 800 past the hub (owner Dec 3: up to 3200 x 2500), at least 200 in; whole squares.
        public const int MaxMargin = 800, MinMargin = -200, MarginStep = (int)Square;

        static int[] P(params int[] v) => v;  // (a piece, as SAVE folds them into `All`: LayoutFold.Arenas)

        public static readonly BossArena[] All =
        {
            new BossArena { Boss = EnemyType.Colossus, Name = "Colossus", Left = 0, Right = 0, Top = 0, Bottom = 0,
                Pieces = new int[0][] },
            new BossArena { Boss = EnemyType.Devourer, Name = "Devourer", Left = 0, Right = 0, Top = 0, Bottom = 0,
                Pieces = new int[0][] },
            new BossArena { Boss = EnemyType.DualReaper, Name = "Dual Reaper", Left = 0, Right = 0, Top = 0, Bottom = 0,
                Pieces = new int[0][] },
            new BossArena { Boss = EnemyType.Duelist, Name = "Duelist", Left = 0, Right = 0, Top = 0, Bottom = 0,
                Pieces = new int[0][] },
            new BossArena { Boss = EnemyType.Eclipse, Name = "Eclipse", Left = 0, Right = 0, Top = 0, Bottom = 0,
                Pieces = new int[0][] },
            new BossArena { Boss = EnemyType.HiveQueen, Name = "Hive Queen", Left = 0, Right = 0, Top = 0, Bottom = 0,
                Pieces = new int[0][] },
            new BossArena { Boss = EnemyType.Lich, Name = "Lich", Left = 0, Right = 0, Top = 0, Bottom = 0,
                Pieces = new int[0][] },
            new BossArena { Boss = EnemyType.Singularity, Name = "Singularity", Left = 0, Right = 0, Top = 0, Bottom = 0,
                Pieces = new int[0][] },
            new BossArena { Boss = EnemyType.StormHerald, Name = "Storm Herald", Left = 0, Right = 0, Top = 0, Bottom = 0,
                Pieces = new int[0][] },
            new BossArena { Boss = EnemyType.ReaperOfDusk, Name = "Twin Reapers", Left = 0, Right = 0, Top = 0, Bottom = 0,
                Pieces = new int[0][] },
            new BossArena { Boss = EnemyType.Warden, Name = "Warden", Left = 0, Right = 0, Top = 0, Bottom = 0,
                Pieces = new int[0][] },
        };

        /// The arena's index in `All` for a boss (Reaper of Dawn: the Twin Reapers'), or -1 (not a boss with an arena).
        public static int IndexOf(EnemyType boss)
        {
            if (boss == EnemyType.ReaperOfDawn)
                boss = EnemyType.ReaperOfDusk;
            return Array.FindIndex(All, a => a.Boss == boss);
        }

        public static BossArena For(EnemyType boss)
        {
            int i = IndexOf(boss);
            return i >= 0 ? All[i] : null;
        }

        /// Untouched: the hub's own box and nothing in it. A plain arena plays as the hub always has (wraps round the edges, the boss
        /// cycle's open floor), so only a drawn one is put up (BossArenaGame.cs).
        public static bool Plain(BossArena a) => a.Left == 0 && a.Right == 0 && a.Top == 0 && a.Bottom == 0 && a.Pieces.Length == 0;

        /// A margin as kept: whole squares, MinMargin..MaxMargin.
        public static int Margin(int px) => Math.Max(MinMargin, Math.Min(MaxMargin, (int)Math.Round(px / (float)MarginStep) * MarginStep));

        public static V2 Min(BossArena a) => new V2(-a.Left, -a.Top);
        public static V2 Max(BossArena a) => new V2(Game.Width + a.Right, Game.Height + a.Bottom);

        /// The box in the frame's units: x0, y0, x1, y1.
        public static int[] FrameBox(BossArena a) => new[] { -a.Left * 2, -a.Top * 2, (int)(Game.Width + a.Right) * 2, (int)(Game.Height + a.Bottom) * 2 };

        /// A point of the arena's frame in the world.
        public static V2 ToWorld(float x, float y) => new V2(x * FrameToWorld, y * FrameToWorld);

        /// The outer walls' thickness: half a square, just outside the box (as the hub's edge wall, Layouts.EdgeT).
        public const float RimT = Layouts.EdgeT;

        /// The arena in the world, built once per shape (an edit, which sets new margins or a new Pieces array, builds it again).
        public static BossArenaPlan Plan(BossArena a)
        {
            var p = a.Built;
            if (p != null && p.Pieces == a.Pieces && p.Count == a.Pieces.Length && p.Left == a.Left && p.Right == a.Right && p.Top == a.Top && p.Bottom == a.Bottom)
                return p;
            return a.Built = Build(a);
        }

        static BossArenaPlan Build(BossArena a)
        {
            V2 lo = Min(a), hi = Max(a);
            var solids = new List<Solid>();
            CoreLayouts.AddSolids(solids, a.Pieces, ToWorld, FrameToWorld);
            // The rim: a wall all round, just outside the box (the walled box keeps everything in; these stop shots and are drawn as walls).
            solids.Add(World.Box(lo.X - RimT, lo.Y - RimT, hi.X + RimT, lo.Y));
            solids.Add(World.Box(lo.X - RimT, hi.Y, hi.X + RimT, hi.Y + RimT));
            solids.Add(World.Box(lo.X - RimT, lo.Y, lo.X, hi.Y));
            solids.Add(World.Box(hi.X, lo.Y, hi.X + RimT, hi.Y));
            var pits = new List<Solid>();
            CoreLayouts.AddPits(pits, a.Pieces, ToWorld, FrameToWorld);
            var d = new LayoutDef
            {
                Id = LayoutId.Open,
                Name = a.Name + " arena",
                Blurb = "",
                Edge = EdgeGates.Open,
                Solids = solids.ToArray(),
                Crates = CoreLayouts.Crates(a.Pieces, ToWorld),
                PlayerGates = new EdgeSpan[0],
                EnemyGates = new EdgeSpan[0],
            };
            var floors = FloorsOf(a.Pieces);
            var spots = PitCorners(pits, lo, hi);
            spots.AddRange(Bridges.Spots(pits.ToArray(), floors));  // (either end of each bridge over a pit, Bridges.cs)
            var wps = new List<V2>(Layouts.MakeWaypoints(d, lo, hi, spots));
            d.Ferries = Ferries.Build(pits.ToArray(), floors, d.Solids, wps);  // (where the floors that move come in, Ferries.cs)
            d.Waypoints = wps.ToArray();
            return new BossArenaPlan
            {
                Arena = a,
                Pieces = a.Pieces,
                Count = a.Pieces.Length,
                Left = a.Left,
                Right = a.Right,
                Top = a.Top,
                Bottom = a.Bottom,
                Min = lo,
                Max = hi,
                Layout = d,
                Pits = pits.ToArray(),
                Traps = CoreLayouts.Traps(a.Pieces, ToWorld, FrameToWorld),
                Shifts = ShiftsOf(a.Pieces),
                Floors = floors,
            };
        }

        /// The plan's shifting walls (core piece kind `CoreLayouts.Shifter`) in the world, mapped as its walls are.
        static ShiftWall[] ShiftsOf(int[][] pieces)
        {
            var list = new List<ShiftWall>();
            foreach (var p in pieces)
                if (p[0] == CoreLayouts.Shifter)
                {
                    var row = CoreLayouts.ShifterRow(p);
                    if (ShiftingWalls.RowOk(row))
                        list.Add(ShiftingWalls.Of(row, ToWorld, FrameToWorld));
                }
            return list.ToArray();
        }

        /// The plan's moving floors (core piece kind `CoreLayouts.Floor`, MovingFloors.cs) in the world.
        static MovingFloor[] FloorsOf(int[][] pieces)
        {
            var list = new List<MovingFloor>();
            FloorRows.AddPieces(list, pieces, ToWorld, FrameToWorld);
            return list.ToArray();
        }

        /// Steering spots round each pit (as World.PitSpots does for a walled world's), inside the box.
        static List<V2> PitCorners(List<Solid> pits, V2 lo, V2 hi)
        {
            const float gap = 30f;
            var list = new List<V2>();
            foreach (var s in pits)
                for (int k = 0; k < (s.Round ? 8 : 4); k++)
                {
                    V2 p = s.Round ? s.Pos + V2.FromAngle(k * MathX.Pi / 4f) * (s.R + gap)
                        : s.Pos + new V2((k & 1) == 0 ? -(s.HW + gap) : s.HW + gap, k < 2 ? -(s.HH + gap) : s.HH + gap);
                    bool ok = p.X > lo.X && p.Y > lo.Y && p.X < hi.X && p.Y < hi.Y;
                    foreach (var q in pits)
                        ok &= !Layouts.Inside(q, p, 18f);
                    if (ok)
                        list.Add(p);
                }
            return list;
        }

        /// What's wrong with a plan (empty: fine): pieces outside the box, and the hub's middle (where every boss comes in,
        /// BossWaves.SpawnPoint) under a wall or pit. A shifting wall counts by the box round its whole sweep (as the Grid Core's check).
        public static List<string> Problems(BossArena a, int[][] pieces)
        {
            var box = FrameBox(a);
            int outside = 0, middle = 0, adrift = 0;
            float mx = Game.Width, my = Game.Height;  // (the hub's middle in the frame: 2 units a px)
            foreach (var p in pieces)
            {
                if (p[0] == CoreLayouts.Floor)  // (a moving floor: its whole sweep inside, its middle over a pit)
                {
                    var row = CoreLayouts.FloorRow(p);
                    var fb = FloorRows.RowOk(row) ? ShiftingWalls.SweepBox(FloorRows.Motion(row)) : CoreLayouts.BoxOf(p);
                    if (fb[0] < box[0] || fb[1] < box[1] || fb[2] > box[2] || fb[3] > box[3])
                        outside++;
                    else if (FloorRows.PieceProblem(p, pieces) != null)
                        adrift++;
                    continue;
                }
                bool shift = p[0] == CoreLayouts.Shifter && ShiftingWalls.RowOk(CoreLayouts.ShifterRow(p));
                var b = shift ? ShiftingWalls.SweepBox(CoreLayouts.ShifterRow(p)) : CoreLayouts.BoxOf(p);
                if (b[0] < box[0] || b[1] < box[1] || b[2] > box[2] || b[3] > box[3])
                    outside++;
                else if ((shift || CoreLayouts.Blocks(p) && !CoreLayouts.IsCrate(p)) && b[0] < mx + BossClear && b[2] > mx - BossClear && b[1] < my + BossClear && b[3] > my - BossClear)
                    middle++;
            }
            var list = new List<string>();
            if (outside > 0) list.Add(outside + " pieces leave the arena");
            if (middle > 0) list.Add(middle + " walls or pits on the boss's spot (the middle)");
            if (adrift > 0) list.Add(adrift + " moving floors not over a pit");
            return list;
        }

        /// The hub's middle keeps this clear of walls and pits (frame units), where the bosses come in.
        public const int BossClear = 200;
    }

    /// A boss arena put into the world (BossArenas.Plan): its box, its floor plan (walls, pillars, the rim, crates, steering), pits and set traps.
    public sealed class BossArenaPlan
    {
        public BossArena Arena;
        public V2 Min, Max;
        public LayoutDef Layout;
        public Solid[] Pits;
        public List<RoomTrap> Traps;
        public ShiftWall[] Shifts;  // its shifting walls (ShiftingWalls.cs): Game.PlanShiftsNow while the arena is up
        public MovingFloor[] Floors;  // its moving floors (MovingFloors.cs): Game.ActiveFloors while the arena is up
        internal int[][] Pieces;  // (what it was built from: BossArenas.Plan builds again when the arena changes)
        internal int Count, Left, Right, Top, Bottom;
        public V2 Mid => (Min + Max) * 0.5f;
    }
}
