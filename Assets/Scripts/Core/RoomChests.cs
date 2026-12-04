using System.Collections.Generic;

namespace Arena
{
    /// Room chests (owner Nov 20, Docs/Nodes.md; since Dec 4 only placed ones, Docs/CleanSlate.md): a piece or mystery room holds the chests
    /// its cells' layouts place (the Cell Editor's CHEST tool), each kept in its node's Rule (ChestKind + 1), so TickNodes spawns that kind.
    /// A Loot card's kind (rolled by rarity, RoomChestWeights) and a tier III room's sure chest take the first placed spot.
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
        /// Host: a chest of this kind (a Loot piece's guarantee, a tier III mystery room's sure chest) stands at the first chest spot these
        /// rooms' cells place, the other spots keeping their own kinds; true if there was one. No spot: no chest (Docs/CleanSlate.md).
        internal bool PlaceRoomChest(IList<ExpansionRoom> made, string what, ChestKind kind)
        {
            if (!IsHost || made == null || made.Count == 0)
                return false;
            bool first = true;
            foreach (var kv in SetChestsIn(made, Expanded))
            {
                if (kv.Value <= 0 || kv.Value > (int)ChestKind.Generic + 1)
                    continue;
                AddRoomChestNode(kv.Key, what, first ? kind : (ChestKind)(kv.Value - 1));
                first = false;
            }
            return !first;
        }

        /// Host: a Loot piece's guaranteed chest (PieceMods.cs): the card's kind at the first chest spot its cells place (a Loot content set's
        /// when one was picked, CellSets.cs, else the cell's own), the other spots keeping theirs; none if no cell places a chest.
        internal void PlaceLootPieceChest(IList<ExpansionRoom> made, ChestKind kind) => PlaceRoomChest(made, "loot piece", kind);

        /// The chests these rooms' cells place in the Cell Editor (`CellLayout.Chests`, a content set's when one was picked), from every lattice
        /// cell's plan: each spot in the world and its `ChestKind` + 1.
        internal static List<KeyValuePair<V2, int>> SetChestsIn(IList<ExpansionRoom> made, IList<ExpansionRoom> all)
        {
            var list = new List<KeyValuePair<V2, int>>();
            var plans = CellLayouts.Plans(all);
            foreach (var r in made)
                if (CellLayouts.OnLattice(r))
                    foreach (var o in CellLayouts.CellOrigins(r))
                    {
                        CellLayouts.CellOf(o.X + 1, o.Y + 1, out int cx, out int cy);
                        if (!CellLayouts.TryPlan(plans, cx, cy, out var plan))
                            continue;
                        foreach (var c in CellLayouts.TurnedOf(plan).Chests)
                            list.Add(new KeyValuePair<V2, int>(CellLayouts.ToWorld(o, c[1], c[2]), c[0]));
                    }
            return list;
        }

        /// Host: a new piece or mystery room holds the chests its cells' layouts place (the Cell Editor's CHEST tool, `CellLayout.Chests`),
        /// where they were put; nothing is rolled and no chest stands in a cell's middle (owner Dec 4, Docs/CleanSlate.md). True if any cell places one.
        internal bool PlaceSetChests(IList<ExpansionRoom> made, string what)
        {
            if (!IsHost || made == null || made.Count == 0)
                return false;
            var set = SetChestsIn(made, Expanded);
            foreach (var kv in set)
                if (kv.Value > 0 && kv.Value <= (int)ChestKind.Generic + 1)
                    AddRoomChestNode(kv.Key, what, (ChestKind)(kv.Value - 1));
            return set.Count > 0;
        }

        void AddRoomChestNode(V2 at, string what, ChestKind kind)
        {
            Nodes.Add(new MapNode { X = (short)at.X, Y = (short)at.Y, Kind = NodeKind.Chest, Rule = (byte)((int)kind + 1) });
            DoLog("the " + what + " holds a " + kind + " chest at " + (int)at.X + "," + (int)at.Y);
            expWorld = null;  // (its chest stands where the rebuilt world says: TickNodes, after the caller builds the room)
            TickNodes();
            BroadcastExpansion();
        }
    }
}
