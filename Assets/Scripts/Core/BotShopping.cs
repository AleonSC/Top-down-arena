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
            if (HasMedicRoom && (hurt || !me.ReviveToken && me.Vectors >= RevivePrice + 24))
                return Arena.RoomKind.Medic;
            if (HasBlackMarketRoom && BotWantsTurret(me))
                return Arena.RoomKind.BlackMarket;
            if (HasShopRoom)
                for (int i = 0; i < ShelfCount(me); i++)
                    if (me.Shelf[i] >= 0 && !Sold(me, i) && Price(me.Shelf[i]) <= me.Vectors && Upgrades.Available(me.Shelf[i], OfferFor(me))
                        && BotCardScore(me, me.Shelf[i]) >= BotShopWorth)
                        return Arena.RoomKind.Shop;
            if (HasArmsRoom && me.Vectors >= 60)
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
                if (price > me.Vectors || !Upgrades.Available(id, ctx))
                    continue;
                float score = BotCardScore(me, id);
                if (score > bestScore) { bestScore = score; best = id; }
            }
            return best;
        }

        /// A Turret is worth buying: none in the stash, fewer than the most it may have up, gold for it and some to spare.
        bool BotWantsTurret(Player me) => me.Stash[(int)BuildKind.Turret] == 0 && TurretsOf(me.Id) < Market.TurretsEach
            && me.Vectors >= Market.Prices[(int)BuildKind.Turret] + 16;

        float botPlaceT;  // the bot's clock at its last try to place a trap

        /// In the build break, a Turret in the stash goes down: the first free spot (Expansion.PlaceSpot) in rings round the
        /// hub's middle, where the fighting is (from the bot block in Game.cs).
        void BotPlaceTurret(Player me)
        {
            if (!ExpandingOn || !ExpandOpen || me.Downed || me.Stash[(int)BuildKind.Turret] == 0 || TurretsOf(me.Id) >= Market.TurretsEach || botT - botPlaceT < 1f)
                return;
            botPlaceT = botT;
            V2 mid = ExpansionWorld.Areas.Length > 0 ? ExpansionWorld.Areas[0].Mid : ArenaMid;
            for (int ring = 1; ring <= 4; ring++)
                for (int k = 0; k < 8; k++)
                {
                    V2 at = mid + V2.FromAngle(MathX.Tau * (k + 0.5f * ring) / 8f + me.Id) * (Market.PlaceClear * ring);
                    at = new V2((float)Math.Round(at.X / Expansion.Step) * Expansion.Step, (float)Math.Round(at.Y / Expansion.Step) * Expansion.Step);  // (on the grid)
                    if (Expansion.PlaceSpot(ExpansionWorld, Placed, at, out _))
                    {
                        PlaceBuild(BuildKind.Turret, (int)at.X, (int)at.Y);
                        return;
                    }
                }
        }

        /// Tests.
        public bool BotWantsTurretNow(Player me) => BotWantsTurret(me);
        public int BotModFor(Player me) => BotModPick(me);
        public Arena.RoomKind? BotVendorFor(Player me) => BotVendorWanted(me);
    }
}
