using System.Collections.Generic;

namespace Arena
{
    /// Room chests (owner Nov 20, Docs/Nodes.md): a basic piece a player places (modifiers or not) or a mystery room may hold a treasure chest,
    /// in the middle of one of its cells. Vendor rooms (shop, Arms Dealer, Medic) never do. The chest's kind is rolled by
    /// rarity (RoomChestWeights) and kept in its node's Rule (ChestKind + 1), so TickNodes spawns that kind.
    public static partial class Expansion
    {
        public static int RoomChestChance = 30;  // percent (a field: tests set it): a placed piece or opened mystery room holds a chest
        /// Percent (a field: tests set it): a placed piece or opened mystery room also holds a Gadget chest, rolled apart from its room chest
        /// (owner Nov 30: gadgets come only from chests now, no kill drops).
        public static int GadgetChestChance = 25;

        /// How often each ChestKind turns up (by ChestKind order: Upgrade, Gold, Vector, Relic, Piece, Buildable, Gadget, Generic): the better the
        /// chest, the rarer; the Generic chest (anything, GenericChest.cs) the most common (owner Dec 1).
        public static readonly int[] RoomChestWeights = { 8, 0, 55, 3, 16, 10, 8, 60 };  // (Gold 0: folded into Vector, Docs/OneCurrency.md)

        /// The chest a new room rolls, or null for none.
        public static ChestKind? RollRoomChest(DetRandom rng)
        {
            if (rng.Int(100) >= RoomChestChance)
                return null;
            return RollChestKind(rng);
        }

        /// Whether a new room holds a Gadget chest besides its room chest (GadgetChestChance).
        public static bool RollGadgetChest(DetRandom rng) => rng.Int(100) < GadgetChestChance;

        /// A chest kind by rarity (RoomChestWeights): what a Loot piece guarantees, and what a room's chest roll holds.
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
        /// Host: a new basic piece or mystery room may hold a chest (Expansion.RollRoomChest), placed as a chest node in one of its cells.
        void RollRoomChest(IList<ExpansionRoom> made, string what)
        {
            if (!IsHost || made == null || made.Count == 0)
                return;
            if (PlaceSetChests(made, what))
                return;  // (a layout's set chest takes the rolled one's place)
            var rng = new DetRandom(expandSeed * 911 + Expanded.Count * 37 + Nodes.Count * 13 + made[0].X * 7 + made[0].Y * 3 + Wave);
            var kind = Expansion.RollRoomChest(rng);
            if (!kind.HasValue)
                return;
            PlaceRoomChest(made, what, kind.Value, rng);
        }

        /// Host: a chest of this kind stands in the middle of one of these rooms' cells (a Loot piece's guarantee, or a rolled room chest).
        internal void PlaceRoomChest(IList<ExpansionRoom> made, string what, ChestKind kind, DetRandom rng)
        {
            if (!IsHost || made == null || made.Count == 0)
                return;
            var cells = Expansion.CellMiddles(made);
            AddRoomChestNode(cells[rng.Int(cells.Count)], what, kind);
        }

        /// Host: a Loot piece's guaranteed chest (PieceMods.cs). If its cells took a Loot content set with chests (CellSets.cs), the card's kind
        /// stands at the set's first chest spot and the set's other chests at theirs; else in the middle of one of its cells, as before.
        internal void PlaceLootPieceChest(IList<ExpansionRoom> made, ChestKind kind, DetRandom rng)
        {
            if (!IsHost || made == null || made.Count == 0)
                return;
            bool lootSet = false;
            var plans = CellLayouts.Plans(Expanded);
            foreach (var r in made)
                if (CellLayouts.OnLattice(r))
                    foreach (var o in CellLayouts.CellOrigins(r))
                    {
                        CellLayouts.CellOf(o.X + 1, o.Y + 1, out int cx, out int cy);
                        lootSet |= CellLayouts.TryPlan(plans, cx, cy, out var plan) && plan.LootSet > 0;
                    }
            var spots = lootSet ? SetChestsIn(made, Expanded) : new List<KeyValuePair<V2, int>>();
            bool first = true;
            foreach (var kv in spots)
            {
                if (kv.Value <= 0 || kv.Value > (int)ChestKind.Generic + 1)
                    continue;
                AddRoomChestNode(kv.Key, "loot piece", first ? kind : (ChestKind)(kv.Value - 1));
                first = false;
            }
            if (first)
                PlaceRoomChest(made, "loot piece", kind, rng);
        }

        /// Host: a new basic piece or mystery room may also hold a Gadget chest (Expansion.RollGadgetChest), in a cell no other chest, relic or
        /// shrine stands in (none if every cell is taken).
        void RollGadgetChest(IList<ExpansionRoom> made, string what)
        {
            if (!IsHost || made == null || made.Count == 0)
                return;
            var rng = new DetRandom(expandSeed * 577 + Expanded.Count * 41 + Nodes.Count * 17 + made[0].X * 5 + made[0].Y * 11 + Wave * 3);
            if (!Expansion.RollGadgetChest(rng))
                return;
            var cells = Expansion.CellMiddles(made);
            int start = rng.Int(cells.Count);
            for (int i = 0; i < cells.Count; i++)
            {
                V2 at = cells[(start + i) % cells.Count];
                var spot = Expansion.NodeSpotIn(Expanded, new MapNode { X = (short)at.X, Y = (short)at.Y, Kind = NodeKind.Chest }, null);
                bool taken = false;
                foreach (var nd in Nodes)
                    taken |= Expansion.CentresInRoom(nd.Kind) && Expansion.NodeSpotIn(Expanded, nd, null).DistanceTo(spot) < Expansion.GridCell / 2f;
                if (taken)
                    continue;
                AddRoomChestNode(at, what, ChestKind.Gadget);
                return;
            }
        }

        /// The chests these rooms' cells set in the Cell Editor (`CellLayout.Chest` in the middle, `CellLayout.Chests` where they were put; -1: none,
        /// so no roll; a variant takes its plain layout's), from
        /// every lattice cell's plan.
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
                        int chest = CellLayouts.LayoutOf(new CellLayouts.CellPlan { Layout = plan.Layout, Set = plan.Set, LootSet = plan.LootSet }).Chest;  // (the plain layout's, or its content set's)
                        var placed = CellLayouts.TurnedOf(plan).Chests;
                        if (chest != 0 && (chest > 0 || placed.Length == 0))
                            list.Add(new KeyValuePair<V2, int>(new V2(o.X + Expansion.GridCell / 2, o.Y + Expansion.GridCell / 2), chest));
                        foreach (var c in placed)
                            list.Add(new KeyValuePair<V2, int>(CellLayouts.ToWorld(o, c[1], c[2]), c[0]));
                    }
            return list;
        }

        /// Host: put the chests these rooms' layouts set (`CellLayout.Chest`) in their cells' middles. True if any cell set one (a kind or
        /// never): then the room's chest roll is skipped.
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
