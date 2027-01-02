using System.Collections.Generic;

namespace Arena
{
    /// Room chests (owner Nov 20, Docs/Nodes.md; since Dec 4 only placed ones, Docs/CleanSlate.md): a piece or mystery room holds the chests
    /// its cells' layouts place (the Cell Editor's CHEST tool), each kept in its node's Rule (ChestKind + 1), so TickNodes spawns that kind.
    /// A Loot card's kind (rolled by rarity, RoomChestWeights) and a tier III room's sure chest take the first placed spot, else a clear one.
    public static partial class Expansion
    {
        /// How often each ChestKind turns up (by ChestKind order: Upgrade, Gold, Vector, Relic, Piece, Buildable, Gadget, Generic): the better the
        /// chest, the rarer; the Generic chest (anything, GenericChest.cs) the most common (owner Dec 1).
        public static readonly int[] RoomChestWeights = { 8, 0, 55, 3, 16, 10, 8, 60 };  // (Gold 0: folded into Vector, Docs/OneCurrency.md)

        /// A chest kind by rarity (RoomChestWeights): what a Loot card guarantees.
        public static ChestKind RollChestKind(DetRandom rng)
        {
            int total = 0;
            foreach (int w in RoomChestWeights)
                total += w;
            int roll = rng.Int(total);
            for (int k = 0; k < RoomChestWeights.Length; k++)
            {
                roll -= RoomChestWeights[k];
                if (roll < 0)
                    return (ChestKind)k;
            }
            return ChestKind.Vector;
        }

        /// The middles of every lattice cell these boxes cover.
        public static List<V2> CellMiddles(IList<ExpansionRoom> boxes)
        {
            var list = new List<V2>();
            foreach (var b in boxes)
                for (int y = b.Y; y + GridCell <= b.Y1; y += GridCell)
                    for (int x = b.X; x + GridCell <= b.X1; x += GridCell)
                        list.Add(new V2(x + GridCell / 2, y + GridCell / 2));
            if (list.Count == 0 && boxes.Count > 0)
                list.Add(new V2((boxes[0].X + boxes[0].X1) / 2, (boxes[0].Y + boxes[0].Y1) / 2));  // (not on the lattice: the first box's middle)
            return list;
        }
    }

    public partial class Game
    {
        /// Host: a chest of this kind (a Loot piece's guarantee, a tier III mystery room's sure chest) takes the place of the best chest
        /// these rooms' cells place (their first Upgrade or Relic one; none: their first chest spot), the other spots keeping their own kinds (a RANDOM one rolled, a NOTHING chance rolled); true if there was one.
        /// No spot: it stands on a clear spot near the middle (owner Dec 26, Docs/BuffRooms.md).
        internal bool PlaceRoomChest(IList<ExpansionRoom> made, string what, ChestKind kind)
        {
            if (!IsHost || made == null || made.Count == 0)
                return false;
            var set = SetChestsIn(made, Expanded);
            var roll = SetChestRoll(made);
            int sure = set.FindIndex(c => c.Code == (int)ChestKind.Upgrade + 1 || c.Code == (int)ChestKind.Relic + 1);
            if (sure < 0)
                sure = set.FindIndex(c => IsChestCode(c.Code));
            if (sure >= 0)  // (the sure kind, never left out)
                AddRoomChestNode(set[sure].At, what, kind);
            for (int i = 0; i < set.Count; i++)
                if (i != sure && SetChestKind(set[i].Code, set[i].Nothing, roll, out var k))
                    AddRoomChestNode(set[i].At, what, k);
            if (sure < 0)  // (no cell places one: it stands on a clear spot by the middle, so a promised chest always comes; owner Dec 26)
                AddClearChest(ClearSpot(Expansion.CellMiddles(made)[0], made[0], null), what, kind);
            return true;
        }

        /// Host: a Loot piece's guaranteed chest (PieceMods.cs): the card's kind at the first chest spot its cells place (a Loot content set's
        /// when one was picked, CellSets.cs, else the cell's own), the other spots keeping theirs; none if no cell places a chest.
        internal void PlaceLootPieceChest(IList<ExpansionRoom> made, ChestKind kind) => PlaceRoomChest(made, "loot piece", kind);

        /// One chest a cell places: its spot in the world, its code (`ChestKind` + 1 or `CellLayout.ChestRandom`) and NOTHING chance (%).
        internal struct SetChest
        {
            public V2 At;
            public int Code, Nothing;
        }

        /// The chests these rooms' cells place in the Cell Editor (`CellLayout.Chests`, a content set's when one was picked), from every lattice
        /// cell's plan, as placed (not yet rolled: `SetChestKind`).
        internal static List<SetChest> SetChestsIn(IList<ExpansionRoom> made, IList<ExpansionRoom> all)
        {
            var list = new List<SetChest>();
            var plans = CellLayouts.Plans(all);
            foreach (var r in made)
                if (CellLayouts.OnLattice(r))
                    foreach (var o in CellLayouts.CellOrigins(r))
                    {
                        CellLayouts.CellOf(o.X + 1, o.Y + 1, out int cx, out int cy);
                        if (!CellLayouts.TryPlan(plans, cx, cy, out var plan))
                            continue;
                        foreach (var c in CellLayouts.TurnedOf(plan).Chests)
                            list.Add(new SetChest { At = CellLayouts.ToWorld(o, c[1], c[2]), Code = c[0], Nothing = CellLayouts.ChestNothing(c) });
                    }
            return list;
        }

        /// The roll for the chests of a new piece or room (seeded from the run, its place and the wave: the host's alone, the kinds go out in nodes).
        DetRandom SetChestRoll(IList<ExpansionRoom> made) => new DetRandom(expandSeed * 53 + made[0].X * 11 + made[0].Y * 17 + Wave);

        /// A placed chest as the room is built: false if its NOTHING chance leaves it out (or its code is no chest), else its kind (RANDOM:
        /// rolled by rarity, `Expansion.RollChestKind`). Rolls only for RANDOM or NOTHING.
        internal static bool SetChestKind(int code, int nothing, DetRandom roll, out ChestKind kind)
        {
            kind = ChestKind.Generic;
            if (!IsChestCode(code))
                return false;
            if (nothing > 0 && roll.Int(100) < nothing)
                return false;
            kind = code == CellLayout.ChestRandom ? Expansion.RollChestKind(roll) : (ChestKind)(code - 1);
            return true;
        }

        /// A chest row's code names a chest (a kind or RANDOM).
        internal static bool IsChestCode(int code) => code == CellLayout.ChestRandom || (code > 0 && code <= (int)ChestKind.Generic + 1);

        /// Host: a new piece or mystery room holds the chests its cells' layouts place (the Cell Editor's CHEST tool, `CellLayout.Chests`),
        /// where they were put, RANDOM ones rolled and NOTHING chances taken; no chest stands in a cell's middle (owner Dec 4,
        /// Docs/CleanSlate.md). True if any cell places one.
        internal bool PlaceSetChests(IList<ExpansionRoom> made, string what)
        {
            if (!IsHost || made == null || made.Count == 0)
                return false;
            var set = SetChestsIn(made, Expanded);
            var roll = SetChestRoll(made);
            foreach (var c in set)
                if (SetChestKind(c.Code, c.Nothing, roll, out var kind))
                    AddRoomChestNode(c.At, what, kind);
            return set.Count > 0;
        }

        void AddRoomChestNode(V2 at, string what, ChestKind kind, bool here = false)
        {
            Nodes.Add(new MapNode { X = (short)at.X, Y = (short)at.Y, Kind = NodeKind.Chest, Rule = (byte)((int)kind + 1), Drop = here ? MapNode.StandsHere : (byte)0 });
            DoLog("the " + what + " holds a " + kind + " chest at " + (int)at.X + "," + (int)at.Y);
            expWorld = null;  // (its chest stands where the rebuilt world says: TickNodes, after the caller builds the room)
            TickNodes();
            BroadcastExpansion();
        }
    }
}
