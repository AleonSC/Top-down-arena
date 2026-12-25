using System;
using System.Collections.Generic;

namespace Arena
{
    public static partial class Expansion
    {
        public const int GridCell = 900;  // one cell: a 9 x 9 tile room (owner Dec 1: was 600; the layouts drawn for 600 are scaled in, CellLayouts.ToWorld)
        public const int GridX0 = -100, GridY0 = -450;  // the lattice origin: the core's top-left corner. Every grid room's walls sit on lines GridCell apart from here.

        /// The core (Docs/GridRooms.md): the start room made 2 x 2 cells (1800 x 1800, owner Dec 25: was 2 x 1) by a free room each side of it, built when
        /// a Grid run begins, with the walls between them open. The start room stays in the middle (the start spot, the boss gate), and the side rooms run
        /// the core's whole height, so every outer wall has a door spot in the middle of each cell: 8 of them.
        public static List<ExpansionRoom> GridCore() => new List<ExpansionRoom>
        {
            new ExpansionRoom { Parent = 0, X = -100, Y = -450, W = 100, H = 1800, Kind = RoomKind.Combat },
            new ExpansionRoom { Parent = 0, X = 1600, Y = -450, W = 100, H = 1800, Kind = RoomKind.Combat },
            new ExpansionRoom { Parent = 0, X = 0, Y = -450, W = 1600, H = 450, Kind = RoomKind.Combat },
            new ExpansionRoom { Parent = 0, X = 0, Y = 900, W = 1600, H = 450, Kind = RoomKind.Combat },
        };

        /// The walls inside the core opened up, so the core is one open room (a cut is between two rooms: a side room meets three).
        public static List<WallCut> GridCoreCuts() => new List<WallCut>
        {
            new WallCut { Vertical = true, At = 0, From = -450, Till = 0 }, new WallCut { Vertical = true, At = 0, From = 0, Till = 900 }, new WallCut { Vertical = true, At = 0, From = 900, Till = 1350 },
            new WallCut { Vertical = true, At = 1600, From = -450, Till = 0 }, new WallCut { Vertical = true, At = 1600, From = 0, Till = 900 }, new WallCut { Vertical = true, At = 1600, From = 900, Till = 1350 },
            new WallCut { At = 0, From = 0, Till = 1600 }, new WallCut { At = 900, From = 0, Till = 1600 },
        };

        /// The core's box in the world.
        public static readonly V2 CoreMin = new V2(GridX0, GridY0), CoreMax = new V2(GridX0 + CoreLayouts.WorldW, GridY0 + CoreLayouts.WorldH);

        public static bool InCore(V2 p, float pad = 0f) => p.X >= CoreMin.X - pad && p.X <= CoreMax.X + pad && p.Y >= CoreMin.Y - pad && p.Y <= CoreMax.Y + pad;

        /// A saved map from before the core was 2 x 2 cells (Dec 25): its core's side room is only a cell high, and its rooms stand on the old lattice.
        public static bool OldCore(IList<ExpansionRoom> rooms)
        {
            foreach (var r in rooms)
                if (r.Price == 0 && r.Owner == 0 && r.Piece == 0 && !r.Floating && r.X == GridX0 && r.Y == 0 && r.W == -GridX0 && r.H == GridCell)
                    return true;
            return false;
        }

        /// One of the core's four rooms (they cost nothing and don't count towards the room cap).
        public static bool IsGridCore(ExpansionRoom r)
        {
            if (r.Price != 0 || r.Owner != 0 || r.Piece != 0)
                return false;
            foreach (var c in coreRooms)
                if (c.X == r.X && c.Y == r.Y && c.W == r.W && c.H == r.H)
                    return true;
            return false;
        }

        static readonly ExpansionRoom[] coreRooms = GridCore().ToArray();  // (IsGridCore runs per room every frame: one copy, not a list a call)

        static int GridMod(int v, int origin) => ((v - origin) % GridCell + GridCell) % GridCell;

        /// Where along a shared wall run [lo, hi] its door goes: on a lattice wall, the middle of the cell nearest the run's middle (a run of an even
        /// number of cells has its middle on a cell line; the tie goes to the cell on the new room's side, `toward`), else the run's middle.
        static float GridDoorAlong(int lo, int hi, int line, int lineOrigin, int alongOrigin, float toward)
        {
            float mid = (lo + hi) / 2f;
            if (GridMod(line, lineOrigin) != 0)
                return mid;
            float half = Rooms.DoorW / 2f, best = mid, bestD = float.MaxValue;
            int k = (int)Math.Floor((mid - alongOrigin) / GridCell);
            for (int j = k - 1; j <= k + 1; j++)
            {
                float c = alongOrigin + j * GridCell + GridCell / 2f;
                if (c - half < lo || c + half > hi)
                    continue;
                float d = Math.Abs(c - mid) * 2f + (Math.Abs(c - toward) < Math.Abs(mid - toward) ? 0f : 1f);
                if (d < bestD) { bestD = d; best = c; }
            }
            return best;
        }

        /// A plain door on a lattice wall that isn't in a cell's middle (a short run, like a cell beside the core's corner touching two of its boxes) goes when
        /// the same room has a door in that cell's middle into a room opened up to the first (a wide gap between them): one door a cell into one open room.
        static void DropSecondGridDoors(List<RoomDoor> doors)
        {
            for (int i = doors.Count - 1; i >= 0; i--)
            {
                var d = doors[i];
                if (d.Width > 0f || !OnGridLine(d) || CellMiddle(d))
                    continue;
                float along = d.Vertical ? d.Pos.Y : d.Pos.X;
                int origin = d.Vertical ? GridY0 : GridX0;
                float cell = origin + (float)Math.Floor((along - origin) / GridCell) * GridCell + GridCell / 2f;
                foreach (var o in doors)
                {
                    if (o.Width > 0f || o.Vertical != d.Vertical || o.B != d.B || o.A == d.A || !(d.Vertical ? o.Pos.X == d.Pos.X && o.Pos.Y == cell : o.Pos.Y == d.Pos.Y && o.Pos.X == cell))
                        continue;
                    bool open = false;
                    foreach (var g in doors)
                        open |= g.Width > 0f && g.Joins(o.A) && g.Joins(d.A);
                    if (open)
                    {
                        doors.RemoveAt(i);
                        break;
                    }
                }
            }
        }

        static bool OnGridLine(RoomDoor d) => d.Vertical ? GridMod((int)d.Pos.X, GridX0) == 0 && d.Pos.X == (int)d.Pos.X : GridMod((int)d.Pos.Y, GridY0) == 0 && d.Pos.Y == (int)d.Pos.Y;

        static bool CellMiddle(RoomDoor d)
        {
            float along = d.Vertical ? d.Pos.Y : d.Pos.X;
            return along == (int)along && GridMod((int)along, d.Vertical ? GridY0 : GridX0) == GridCell / 2;
        }

        /// A node for a cycle in Grid mode: the middle of a room-sized cell a few rooms out, so building out along the grid claims it with the
        /// node at the room's middle. `ring` (0 and up) is the first cycle's ring round the hub: each starts off a different side. `tier` (NodeTier):
        /// the chain keeps heading out until the cell is at least that tier, so middle and outer prize nodes exist from the start. Null if no cell fits.
        public static MapNode? GridNodeFor(int seed, int cycle, IList<ExpansionRoom> built, IList<MapNode> nodes, NodeKind kind, int ring = -1, int tier = 0)
        {
            var rng = new DetRandom(seed * 7351 + cycle * 977 + (ring + 1) * 131 + (int)kind * 17 + tier * 7 + 3);
            var map = new List<ExpansionRoom>(built);
            int depth = ring >= 0 ? 2 : 2 + rng.Int(2);
            var start = Game.ArenaMid;
            for (int step = 1; step <= depth + MaxTierSteps; step++)
            {
                var opts = PlacementsFor(map, PieceShape.Mono);
                if (ring >= 0 && step == 1)
                {
                    var side = opts.FindAll(o => o.Side == ring % 4);
                    if (side.Count > 0)
                        opts = side;
                }
                if (opts.Count == 0)
                    return null;
                opts.Sort((p, q) => q.Mid.DistanceTo(start).CompareTo(p.Mid.DistanceTo(start)));  // (the outer half: the chain heads away from the start)
                if (step >= depth)
                {
                    var ends = opts.FindAll(o =>
                    {
                        if (NodeTier((int)o.Mid.X, (int)o.Mid.Y) < tier)
                            return false;
                        foreach (var nd in nodes)
                            if (nd.Pos.DistanceTo(o.Mid) < NodeApart)
                                return false;
                        return true;
                    });
                    var exact = ends.FindAll(o => NodeTier((int)o.Mid.X, (int)o.Mid.Y) == tier);  // (its own tier first: a middle node doesn't overshoot to outer)
                    if (exact.Count > 0)
                        ends = exact;
                    if (ends.Count > 0)
                    {
                        var end = ends[rng.Int(Math.Max(1, ends.Count / 2))];
                        return new MapNode { X = (short)end.Mid.X, Y = (short)end.Mid.Y, Kind = kind };
                    }
                }
                int spread = step >= depth ? Math.Min(3, opts.Count) : Math.Max(1, opts.Count / 2);  // (short of its tier: straight out, one of the three farthest)
                map.AddRange(opts[rng.Int(spread)].Rooms);
            }
            return null;
        }

        const int MaxTierSteps = 12;  // how many more rooms out a node may go to reach its tier (the sideways chains wander; outer: 4 or 5 rooms off the core)
    }

    public partial class Game
    {
        /// Host, every frame: a Grid run's bare map (a new run, or after a map reset) gets its core: its four free rooms round the start room, the walls between opened.
        void TickGridCore()
        {
            if (!IsHost || !ExpandingOn || Expanded.Count > 0 || CellEdOn)  // (the Cell Editor mode's canvas has no core rooms: CellEditorMode.cs)
                return;
            Expanded.AddRange(Expansion.GridCore());
            SettleRoomFog();  // (the core starts seen, RoomFog.cs)
            Openings.AddRange(Expansion.GridCoreCuts());
            expWorld = null;
            LayoutAge = 0f;
            RaiseRoomsNow();
            BroadcastExpansion();
        }
    }
}
