using System;

namespace Arena
{
    /// The smart bot shopping in the Expanding arena's vendor rooms (Docs/BotAi.md step 9). There the shop opens in each
    /// break without holding the countdown, and each vendor sells only its own wares, so the bot walks to the one it
    /// needs: the Medic when it's hurt (or has gold for a revive token and none), else the shop room when a shelf card
    /// is worth its gold, else the Arms Dealer. Once it stands inside, BotShop (Shop.cs) buys as it would at the Bazaar;
    /// what that vendor doesn't sell is turned down and counts as idle, and a few idle actions end its shopping.
    public partial class Game
    {
        Arena.RoomKind? botVendor;  // the vendor room the bot is heading for this break (null: none)
        int botVendorWave = -1;    // the wave it was chosen for

        /// The vendor this bot wants this break, or null.
        Arena.RoomKind? BotVendorWanted(Player me)
        {
            bool hurt = me.Hp < me.MaxHp * 0.6f;
            if (HasMedicRoom && (hurt || !me.ReviveToken && me.Gold >= RevivePrice + 60))
                return Arena.RoomKind.Medic;
            if (HasShopRoom)
                for (int i = 0; i < ShelfCount(me); i++)
                    if (me.Shelf[i] >= 0 && !Sold(me, i) && Price(me.Shelf[i]) <= me.Gold && Upgrades.Available(me.Shelf[i], OfferFor(me))
                        && BotCardScore(me, me.Shelf[i]) >= BotShopWorth)
                        return Arena.RoomKind.Shop;
            if (HasArmsRoom && me.Gold >= 150)
                return Arena.RoomKind.Arms;
            return null;
        }

        /// The middle of the nearest open room of this kind, or null.
        V2? NearestVendor(Player me, Arena.RoomKind kind)
        {
            V2? best = null;
            foreach (var a in ExpansionWorld.Areas)
                if (a.Kind == kind && !a.Sealed && (best == null || a.Mid.DistanceSq(me.Pos) < best.Value.DistanceSq(me.Pos)))
                    best = a.Mid;
            return best;
        }

        /// Between waves, walk to the vendor it wants (from the bot block in Game.cs). True while it's on its way.
        bool BotVendorWalk(Player me, ref V2 move)
        {
            if (!ServiceRooms || !ShopOpen || me.ShopDone || me.Downed || me.Offer != null || GateUp || State != MatchState.Intermission)
                return false;
            if (botVendorWave != Wave)
            {
                botVendorWave = Wave;
                botVendor = BotVendorWanted(me);
            }
            if (botVendor == null)
                return false;
            var goal = NearestVendor(me, botVendor.Value);
            if (!goal.HasValue)
                return false;
            var here = ExpandedAreaAt(me.Pos);
            if (here.HasValue && here.Value.Kind == botVendor && me.Pos.CloserThan(goal.Value, 140f))
                return false;  // there: BotShop does the buying
            V2 straight = (goal.Value - me.Pos).LimitLength(1f);
            move = RoomsOn && straight.Length > 0.01f ? SteerDir(-3000 - me.Id, me.Pos, botT, me.Def.BodyR + 4f, goal.Value, straight.Normalized()) : straight;
            return true;
        }

        /// BotShop's question in a vendor room map: still walking to the vendor it wants (so not done yet).
        bool BotOnWayToVendor(Player me) => botVendorWave == Wave && botVendor != null && NearestVendor(me, botVendor.Value).HasValue
            && !(ExpandedAreaAt(me.Pos)?.Kind == botVendor);

        /// The weapon mod a bot buys from the Arms Dealer: the best-scored one it can pay for (BotCardScore), keeping
        /// some gold back; -1 for none.
        int BotModPick(Player me)
        {
            int best = -1;
            float bestScore = BotShopWorth;
            var ctx = OfferFor(me);
            foreach (int id in ModIds)
            {
                int price = RoomTypePrice(me, id);
                if (price > me.Gold || !Upgrades.Available(id, ctx))
                    continue;
                float score = BotCardScore(me, id);
                if (score > bestScore) { bestScore = score; best = id; }
            }
            return best;
        }

        /// Tests.
        public int BotModFor(Player me) => BotModPick(me);
        public Arena.RoomKind? BotVendorFor(Player me) => BotVendorWanted(me);
    }
}
