using System;
using System.IO;

namespace Arena
{
    /// The shop room's piece cards (owner Dec 2: the Builder Shop folded into the shop room): its third pedestal wall holds BuilderOfferCount
    /// piece cards in a build round, a new seeded shelf each wave (the same on every machine), paid in vectors at a quarter off the full price.
    /// Bought cards go to your hand (ShopPedestalLook.cs draws them; Interact at one buys it).
    public static partial class Expansion
    {
        public const int BuilderOfferCount = 4;

        /// What the shop room charges for a piece card: three quarters of the full price.
        public static int BuilderPrice(PieceCard c) => (CardPrice(c) * 3 + 3) / 4;
    }

    public partial class Game
    {
        /// The shop room's piece cards this wave.
        public PieceCard[] BuilderCards => RoomCards.ShopOffers(expandSeed, Wave, Expanded);

        /// The shop room's piece cards are for sale to this player: a build round, standing in a shop room.
        public bool BuilderShopOpen(Player p) => p != null && ExpandingOn && ExpandOpen && !p.Downed && InShopRoom(p);

        /// Why this player can't buy that piece card right now (null if they can).
        public string BuilderRefusal(Player p, int offer)
        {
            if (!BuilderShopOpen(p) || offer < 0 || offer >= Expansion.BuilderOfferCount)
                return "Closed";
            if (HandCount(p) >= Expansion.HandMax)
                return "Hand full";
            if (SpendableVectors(p) < ShopCardPrice(BuilderCards[offer]))
                return "Not enough vectors";
            return null;
        }

        /// This game's player buys the shop room's piece card at this offer.
        public void BuyBuilderCard(int offer)
        {
            if (Me == null || BuilderRefusal(Me, offer) != null)
                return;
            Sounds.Add(Sfx.Pick);
            if (IsHost)
            {
                HostBuilderBuy(MyId, offer);
                return;
            }
            var w = Proto.Begin(Msg.BuilderBuy);
            w.Write((byte)offer);
            session.SendToHost(Proto.End(w));
        }

        public void OnBuilderBuy(int peer, BinaryReader r) => HostBuilderBuy(peer, r.ReadByte());

        /// Host: the card goes to the buyer's hand for its shop price in vectors.
        /// What the shop room charges for this piece card now (its base price, risen with the wave: Shop.cs Priced).
        public int ShopCardPrice(PieceCard c) => Priced(Expansion.BuilderPrice(c));

        void HostBuilderBuy(int id, int offer)
        {
            Player p;
            if (!IsHost || !Players.TryGetValue(id, out p) || BuilderRefusal(p, offer) != null)
                return;
            var c = BuilderCards[offer];
            int price = ShopCardPrice(c);
            p.Vectors -= Math.Min(p.Vectors, price);  // (not PayVectors: the card is in a hand, not on the map, so a map reset gives none of it back)
            GiveCard(p, c, "shop room, " + price + " vectors");
        }
    }
}
