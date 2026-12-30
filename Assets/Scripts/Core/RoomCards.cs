using System;
using System.Collections.Generic;
using System.IO;

namespace Arena
{
    /// One named room a card builds (Docs/BuffRooms.md): what it is, its two card lines and the room it makes.
    public sealed class RoomCardDef
    {
        public PieceCard Card;
        public string Name = "", Gives = "", Costs = "";  // (the card's two lines: what the team gets, and what it costs them)
        public Rgba Ink = Rgba.White;
        public PieceShape Shape = PieceShape.Mono;        // its size and shape (the mini-boss room: two cells)
        public RoomKind Kind = RoomKind.Buff;
        public BuffRoomId Buff;                           // a buff room's: which one (kept in ExpansionRoom.Mini)
        public NodeKind Node;                             // a relic or shrine room's node (Kind Node)
        public bool Guarded = true;                       // goes up sealed with guards in it; false: open at once
        public int Elites;                                // how many of its guards are elites
        public int Weight;                                // how often it turns up on a card (RoomCards.Roll)
    }

    /// The room cards (Docs/BuffRooms.md, owner Dec 26 2026): every card a player gets builds one named room, always a strong one: a buff
    /// room, a loot room (three chests, a mini-boss, a relic or a shrine) or a vendor. Random shapes come only from mystery doors. Shape cards
    /// (GridPieces.cs) are no longer dealt; a saved run can still place the ones it holds.
    public static class RoomCards
    {
        /// The named rooms with their own card, in card order. The vendors (Expansion.ServiceCards) keep their own texts in Hand.cs.
        public static readonly RoomCardDef[] All =
        {
            new RoomCardDef { Card = PieceCard.Foundry, Buff = BuffRoomId.Foundry, Name = "Foundry", Gives = "+20% damage", Costs = "You take 8% more damage", Ink = new Rgba(1f, 0.47f, 0.2f), Weight = 9 },
            new RoomCardDef { Card = PieceCard.ServerRoom, Buff = BuffRoomId.ServerRoom, Name = "Server Room", Gives = "Abilities recharge 20% faster", Costs = "Weapons fire 5% slower", Ink = new Rgba(0.38f, 0.6f, 1f), Weight = 9 },
            new RoomCardDef { Card = PieceCard.Bunker, Buff = BuffRoomId.Bunker, Name = "Bunker", Gives = "+20% toughness", Costs = "You move 2% slower", Ink = new Rgba(0.72f, 0.8f, 0.6f), Weight = 9 },
            new RoomCardDef { Card = PieceCard.Infirmary, Buff = BuffRoomId.Infirmary, Name = "Infirmary", Gives = "Each cleared wave heals 20% of your health, wounds first", Costs = "Health orbs heal 20% less", Ink = new Rgba(0.35f, 1f, 0.55f), Weight = 9 },
            new RoomCardDef { Card = PieceCard.Mint, Buff = BuffRoomId.Mint, Name = "Mint", Gives = "+25% vectors from waves and pickups", Costs = "One extra elite each wave", Ink = new Rgba(0.3f, 0.9f, 1f), Weight = 9 },
            new RoomCardDef { Card = PieceCard.Academy, Buff = BuffRoomId.Academy, Name = "Academy", Gives = "+25% XP", Costs = "Enemies have 6% more health", Ink = new Rgba(0.74f, 0.52f, 1f), Weight = 9 },
            new RoomCardDef { Card = PieceCard.Treasury, Buff = BuffRoomId.Treasury, Name = "Treasury", Gives = "A free chest every second wave", Costs = "Waves are 10% bigger", Ink = new Rgba(1f, 0.8f, 0.3f), Weight = 9 },
            new RoomCardDef { Card = PieceCard.LootRoom, Buff = BuffRoomId.LootRoom, Name = "Loot Room", Gives = "Three chests, one always an Upgrade chest", Costs = "Two of its guards are elites", Ink = new Rgba(1f, 0.55f, 0.78f), Elites = 2, Weight = 7 },
            new RoomCardDef { Card = PieceCard.MiniBossRoom, Kind = RoomKind.Gatekeeper, Shape = PieceShape.Domino, Guarded = false, Name = "Mini-boss Room", Gives = "Beat its mini-boss: a prize pick for everyone", Costs = "Takes two cells, and locks you in", Ink = new Rgba(1f, 0.3f, 0.3f), Weight = 4 },
            new RoomCardDef { Card = PieceCard.RelicRoom, Kind = RoomKind.Node, Node = NodeKind.Relic, Name = "Relic Room", Gives = "A relic for whoever takes it", Costs = "Guards stand over it", Ink = new Rgba(1f, 0.84f, 0.42f), Weight = 5 },
            new RoomCardDef { Card = PieceCard.ShrineRoom, Kind = RoomKind.Node, Node = NodeKind.Shrine, Guarded = false, Name = "Shrine Room", Gives = "A shrine that heals each of you once", Costs = "Nothing left once it's used", Ink = new Rgba(0.45f, 1f, 0.7f), Weight = 3 },
        };

        const int VendorWeight = 6;  // each vendor's card (Shop, Arms Dealer, Medic)
        public const int Price = 60;  // a room card's base price in vectors (the shop room charges three quarters: 45)

        /// The named room this card builds (null: a vendor, a shape card or no card).
        public static RoomCardDef Of(PieceCard c)
        {
            int i = (int)c - (int)PieceCard.Foundry;
            return i >= 0 && i < All.Length ? All[i] : null;
        }

        public static bool Is(PieceCard c) => Of(c) != null;

        /// The named room this placed room is (null: anything else).
        public static RoomCardDef OfRoom(ExpansionRoom r)
        {
            if (r.Kind != RoomKind.Buff && r.Kind != RoomKind.Node && r.Kind != RoomKind.Gatekeeper)
                return null;
            foreach (var d in All)
                if (d.Kind == r.Kind && (r.Kind == RoomKind.Gatekeeper || r.Kind == RoomKind.Buff && r.Mini == (byte)d.Buff || r.Kind == RoomKind.Node && r.Mini == (byte)d.Node + 1))
                    return d;
            return null;
        }

        /// One card's rolled room: any named room or vendor, by weight.
        public static PieceCard Roll(DetRandom rng)
        {
            int total = VendorWeight * Expansion.ServiceCards.Length;
            foreach (var d in All)
                total += d.Weight;
            int roll = rng.Int(total);
            foreach (var d in All)
            {
                if (roll < d.Weight)
                    return d.Card;
                roll -= d.Weight;
            }
            return Expansion.ServiceCards[Math.Min(roll / VendorWeight, Expansion.ServiceCards.Length - 1)];
        }

        /// A copy of one of the lasting buff rooms that are on (None: the map has none), so a stack can be built on purpose.
        public static PieceCard Copy(DetRandom rng, IList<ExpansionRoom> built)
        {
            var on = new List<PieceCard>();
            foreach (var r in built)
            {
                var d = r.Kind == RoomKind.Buff && r.On && r.Mini != (byte)BuffRoomId.LootRoom ? OfRoom(r) : null;
                if (d != null && !on.Contains(d.Card))
                    on.Add(d.Card);
            }
            on.Sort();
            return on.Count > 0 ? on[rng.Int(on.Count)] : PieceCard.None;
        }

        /// What n copies of this buff room give together, and what they cost, in full numbers (the pick, the build screen, the turn-on card).
        public static string TotalGives(BuffRoomId id, int n)
        {
            switch (id)
            {
                case BuffRoomId.Foundry: return "+" + Pct(BuffRooms.FoundryDamage * n) + " damage";
                case BuffRoomId.ServerRoom: return "Abilities recharge " + Pct(BuffRooms.ServerRecharge * n) + " faster";
                case BuffRoomId.Bunker: return "+" + Pct(BuffRooms.BunkerTough * n) + " toughness";
                case BuffRoomId.Infirmary: return "A cleared wave heals " + Pct(Math.Min(1f, BuffRooms.InfirmaryHeal * n)) + " of your health";
                case BuffRoomId.Mint: return "+" + Pct(BuffRooms.MintVectors * n) + " vectors";
                case BuffRoomId.Academy: return "+" + Pct(BuffRooms.AcademyXp * n) + " XP";
                case BuffRoomId.Treasury: return n + (n == 1 ? " free chest" : " free chests") + " every second wave";
                default: return "";
            }
        }

        public static string TotalCosts(BuffRoomId id, int n)
        {
            switch (id)
            {
                case BuffRoomId.Foundry: return "You take " + Pct(BuffRooms.FoundryHurt * n) + " more damage";
                case BuffRoomId.ServerRoom: return "Weapons fire " + Pct(1f - BuffRooms.Down(BuffRooms.ServerFire, n)) + " slower";
                case BuffRoomId.Bunker: return "You move " + Pct(1f - BuffRooms.Down(BuffRooms.BunkerSlow, n)) + " slower";
                case BuffRoomId.Infirmary: return "Health orbs heal " + Pct(1f - BuffRooms.Down(BuffRooms.InfirmaryOrbs, n)) + " less";
                case BuffRoomId.Mint: return BuffRooms.MintElites * n + (n == 1 ? " extra elite" : " extra elites") + " each wave";
                case BuffRoomId.Academy: return "Enemies have " + Pct(BuffRooms.AcademyHp * n) + " more health";
                case BuffRoomId.Treasury: return "Waves are " + Pct(BuffRooms.TreasuryCrowd * n) + " bigger";
                default: return "";
            }
        }

        static string Pct(float f) => (int)Math.Round(f * 100f) + "%";

        /// n different room cards: the sure one first (if any), then a copy of a buff room you have, then rolled ones.
        public static List<PieceCard> Offer(DetRandom rng, int n, IList<ExpansionRoom> built, PieceCard sure = PieceCard.None)
        {
            var list = new List<PieceCard>();
            if (sure != PieceCard.None)
                list.Add(sure);
            var copy = Copy(rng, built);
            if (copy != PieceCard.None && list.Count < n && !list.Contains(copy))
                list.Add(copy);
            for (int tries = 0; list.Count < n && tries < 200; tries++)
            {
                var c = Roll(rng);
                if (!list.Contains(c))
                    list.Add(c);
            }
            return list;
        }

        /// The shop room's four cards this wave (the same on every machine): one is a copy of a buff room you have.
        public static PieceCard[] ShopOffers(int seed, int wave, IList<ExpansionRoom> built)
            => Offer(new DetRandom(seed * 7919 + wave * 389 + 43), Expansion.BuilderOfferCount, built).ToArray();
    }

    public static partial class Expansion
    {
        // --- The map's size (owner Dec 26): cells, not rooms ---

        public const int CellsPerMap = 12;       // a ring round the 2 x 1 core and two more
        public const int QuickCellsPerBoss = 4;  // Quick Play keeps its map after a boss: this many more a boss beaten (up to MaxRooms)
        public const int MaxStashes = 3;         // breach Stashes a map can get (they use no cells)

        /// The cells of the map's limit this room uses: none for the core, a room still waiting off the map, a free one (a surprise room, a
        /// Stash) or one that's only there for a minute (a Field Hospital).
        public static int CellsOf(ExpansionRoom r)
            => r.Floating || r.Surprise > 0 || IsGridCore(r) || IsHospital(r) ? 0 : Math.Max(1, r.W * r.H / (GridCell * GridCell));

        public static int CellsUsed(IList<ExpansionRoom> rooms)
        {
            int n = 0;
            foreach (var r in rooms)
                n += CellsOf(r);
            return n;
        }

        /// How many breach Stashes the map has.
        public static int StashCount(IList<ExpansionRoom> rooms)
        {
            int n = 0;
            foreach (var r in rooms)
                n += r.Surprise == 1 + (int)SurpriseShape.Stash && r.Piece == 0 ? 1 : 0;
            return n;
        }
    }

    public partial class Game
    {
        /// How many cells of rooms this map can hold, and how many are left (Expansion.CellsOf).
        public int CellLimit => Math.Min(Expansion.MaxRooms, Expansion.CellsPerMap + (Quick ? Expansion.QuickCellsPerBoss * QuickBossesDown : 0)) + ExtraCells;

        /// More cells than a map has (tests that build a lot on one map; 0 in the game).
        public int ExtraCells;

        /// Quick Play, on every machine: the bosses beaten so far (the last one counts from the break after it).
        int QuickBossesDown => Bosses.LastBossWave(Math.Max(1, Wave)) / QuickPlay.Length + (BossSlot && State == MatchState.Intermission ? 1 : 0);

        public int CellsUsed => Expansion.CellsUsed(Expanded);
        public int CellsLeft => Math.Max(0, CellLimit - CellsUsed);

        /// Every place this card can go on this map now: none if it needs more cells than are left.
        public List<Placement> CardPlacements(PieceCard card)
            => Expansion.PieceShapeCells(Expansion.PieceShapeOf(card)) > CellsLeft ? new List<Placement>() : Expansion.PlacementsForCard(Expanded, Nodes, card);

        /// This wave pick is the first of its map (its boss cycle): it always has a mini-boss room.
        bool FirstWavePick => ApproachWaveOf(Wave) <= WaveCardEvery;

        /// Vectors for scrapping this card: half what the shop room would charge.
        public int CardScrapValue(PieceCard c) => Math.Max(1, Priced(Expansion.BuilderPrice(c)) / 2);

        /// This game's player scraps the card in this hand slot for vectors (a build round only).
        public void ScrapCard(int slot)
        {
            if (Me == null || !ExpandOpen || slot < 0 || slot >= Me.Hand.Length || Me.Hand[slot] == (int)PieceCard.None)
                return;
            if (IsHost)
            {
                HostScrapCard(MyId, slot, Me.Hand[slot]);
                return;
            }
            var w = Proto.Begin(Msg.ScrapCard);
            w.Write((byte)slot);
            w.Write((ushort)Me.Hand[slot]);
            session.SendToHost(Proto.End(w));
        }

        public void OnScrapCard(int peer, BinaryReader r) => HostScrapCard(peer, r.ReadByte(), r.ReadUInt16());

        /// Host: the card leaves the hand and pays its scrap value (only if it's still the card the player saw in that slot).
        void HostScrapCard(int id, int slot, int code)
        {
            Player p;
            if (!IsHost || !ExpandOpen || !Players.TryGetValue(id, out p) || slot < 0 || slot >= p.Hand.Length || code == (int)PieceCard.None || p.Hand[slot] != code)
                return;
            int v = CardScrapValue((PieceCard)code);
            TakeCard(p, slot);
            p.Vectors += v;
            p.Run.VectorsGot += v;
            BroadcastFx(FxKind.Ring, p.Pos, new Rgba(0.3f, 0.88f, 1f, 0.8f), 34f, 0.4f, Sfx.Pick);
            DoLog(p.Name + " scrapped a " + Expansion.CardName((PieceCard)code) + " card for " + v + " vectors");
            SendSnapshot();
        }
    }
}
