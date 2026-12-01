using System;

namespace Arena
{
    /// What one player's roll on a Generic chest gives (GenericChest.Table). New values go at the end.
    public enum GenericDrop : byte { Vectors, CommonCard, Gadget, Piece, RoomKit, Buildable, RareCard, VeryRareCard, LegendaryCard, Relic }

    /// The Generic chest (owner Dec 1): a room chest (RoomChests.cs) that can hold anything. Each player rolls their own drop on one loot
    /// table: mostly vectors and plain cards, the better things ever rarer (a relic 1 in 1000). A drop that can't be had (a piece outside
    /// a Grid run, the team's kits full, a full stash, no card left in that rarity) falls back to the vectors.
    public static class GenericChest
    {
        /// Each drop's weight out of 1000 (GenericDrop order).
        public static readonly int[] Table = { 410, 220, 120, 100, 40, 50, 40, 15, 4, 1 };

        public static int Total
        {
            get
            {
                int t = 0;
                foreach (int w in Table)
                    t += w;
                return t;
            }
        }

        /// A drop by the table, from a roll in [0, Total).
        public static GenericDrop Pick(int roll)
        {
            for (int k = 0; k < Table.Length; k++)
            {
                roll -= Table[k];
                if (roll < 0)
                    return (GenericDrop)k;
            }
            return GenericDrop.Vectors;
        }

        /// The chance of a drop, in percent (the wiki and README numbers).
        public static float Percent(GenericDrop d) => Table[(int)d] * 100f / Total;

        /// A room kit as a chest item's code: 0 a Shop kit, 1 + the PathId a Floor kit.
        public static int KitItem(RoomToken t) => t.Kind == RoomKind.Shop ? 0 : 1 + (int)t.Floor;
    }

    public partial class Game
    {
        /// A Generic chest's vectors for each player who rolls them: half a Vector chest's.
        public int GenericVectors => VectorChestEach / 2;

        /// The Generic chest's ink: pale silver.
        public static readonly Rgba GenericInk = new Rgba(0.82f, 0.87f, 0.95f);
        public static readonly Rgba RelicLootInk = new Rgba(0.78f, 0.5f, 1f);

        /// A room kit item's colour: its floor's, or gold for a Shop kit.
        public static Rgba KitLootInk(int item) => item <= 0 ? new Rgba(1f, 0.81f, 0.35f) : Paths.Get((PathId)(item - 1)).Accent;

        /// The room kit a chest item's code stands for.
        public static RoomToken KitOf(int item) => item <= 0 ? new RoomToken { Kind = RoomKind.Shop } : new RoomToken { Kind = RoomKind.Floor, Floor = (PathId)(item - 1) };

        /// Host: what one player's roll on a Generic chest lands on (Contraband turns a plain card rare: Contraband.cs).
        GenericDrop RollGenericDrop(Player p) => ContrabandDrop(p, GenericChest.Pick(rng.Next(GenericChest.Total)));

        /// Host: a Generic chest opens: every player rolls their own drop. Remote (RemoteChests.cs): vectors go straight into each stock,
        /// items to each player's feet.
        void OpenGenericChest(Prop c, bool remote)
        {
            int n = Players.Count, i = 0;
            foreach (var pl in Players.Values)
            {
                var drop = RollGenericDrop(pl);
                if (!GiveGenericDrop(c, pl, i, n, remote, drop))
                    GiveGenericVectors(c, pl, remote);  // (it couldn't be had: the vectors instead)
                DoLog("Generic chest: player " + pl.Id + " rolled " + drop);
                i++;
            }
        }

        /// Host: one player's drop from Generic chest c; false when it can't be had.
        bool GiveGenericDrop(Prop c, Player pl, int i, int n, bool remote, GenericDrop drop)
        {
            switch (drop)
            {
                case GenericDrop.Vectors:
                    GiveGenericVectors(c, pl, remote);
                    return true;
                case GenericDrop.Gadget:
                {
                    V2 at = remote ? pl.Pos : c.Pos;
                    var kind = RollChestGadget();
                    var g = SpawnGadget(kind, ClampToArena(at + V2.FromAngle((float)GadgetRng.NextDouble() * MathX.Tau) * 24f, 14f), GadgetTime(kind));
                    g.Owner = pl.Id;  // (their own, like their vectors)
                    return true;
                }
                case GenericDrop.Piece:
                    if (!ExpandingOn)
                        return false;
                    AddChestLoot(c, pl, i, n, remote, LootKind.Card, (int)ChestCardFor(pl, c.Id * 7 + pl.Id));
                    return true;
                case GenericDrop.RoomKit:
                {
                    if (!ExpandingOn || RoomTokens.Count >= Expansion.MaxTokens)
                        return false;
                    var t = rng.Next(4) == 0 ? new RoomToken { Kind = RoomKind.Shop } : Expansion.FloorToken(expandSeed, Wave * 13 + c.Id * 5 + pl.Id, Expanded, RoomTokens);
                    AddChestLoot(c, pl, i, n, remote, LootKind.Kit, GenericChest.KitItem(t));
                    return true;
                }
                case GenericDrop.Buildable:
                {
                    int kind = RollChestBuild(pl);
                    if (kind < 0)
                        return false;
                    AddChestLoot(c, pl, i, n, remote, LootKind.Build, kind);
                    return true;
                }
                case GenericDrop.Relic:
                {
                    int r = RollRelicFor(pl);
                    if (r < 0)
                        return false;
                    AddChestLoot(c, pl, i, n, remote, LootKind.Relic, r);
                    return true;
                }
                default:  // a card
                {
                    int u = drop == GenericDrop.LegendaryCard ? RollChestLegendary(pl)
                        : Upgrades.RandomOfRarity(rng, drop == GenericDrop.CommonCard ? (rng.Next(2) == 0 ? Rarity.Common : Rarity.Uncommon)
                            : drop == GenericDrop.RareCard ? Rarity.Rare : Rarity.VeryRare, OfferFor(pl));
                    if (u < 0)
                        return false;
                    AddChestLoot(c, pl, i, n, remote, LootKind.Upgrade, u);
                    return true;
                }
            }
        }

        /// Host: a Generic chest's vectors for one player: a ring of their own pickups round the chest, or straight into their stock.
        void GiveGenericVectors(Prop c, Player pl, bool remote)
        {
            if (remote)
                AddVectors(pl, GenericVectors);
            else
                DropVectorRingFor(pl.Id, c.Pos, GenericVectors);
        }

        /// Host: a relic this player doesn't hold, any of them alike; -1 if none.
        int RollRelicFor(Player p)
        {
            int start = rng.Next(Relics.Count);
            for (int k = 0; k < Relics.Count; k++)
            {
                int r = (start + k) % Relics.Count;
                if ((RelicId)r != p.Relic)
                    return r;
            }
            return -1;
        }

        /// Host: player p takes a relic from a chest: it fills their slot (their old one, if any, is gone).
        bool TakeRelicLoot(Player p, int item)
        {
            if (item < 0 || item >= Relics.Count)
                return false;
            var old = p.Relic;
            p.Relic = (RelicId)item;
            Recalc(p);  // (a faction relic changes stats)
            DoLog(p.Role + " took a relic from a chest: " + Relics.Name(p.Relic) + (old != RelicId.None ? " (gave up " + Relics.Name(old) + ")" : ""));
            return true;
        }

        /// Host: player p takes a room kit from a chest: the team gains it (false when the team's kits are full).
        bool TakeKitLoot(Player p, int item)
        {
            if (!ExpandingOn || RoomTokens.Count >= Expansion.MaxTokens)
                return false;
            GrantRoomToken(KitOf(item));
            DoLog(p.Role + " took a room kit from a chest: " + KitOf(item).Name);
            return true;
        }
    }
}
