using System;
using System.Collections.Generic;
using System.IO;

namespace Arena
{
    /// The Bazaar (a 1-skull path, Paths.cs): kills on its waves drop gold, the same amount to every player, and
    /// before the boss everyone gets a shop. Each player has their own shelf (three cards: two upgrades for their
    /// class and a legendary or weapon mod; each Add stock brings two more) and services (add stock, sell an upgrade for half its price, full heal, revive token), and can give
    /// gold to teammates. There's no timer: the shop closes when everyone has clicked Done (the host can close it
    /// after a minute), and each player's leftover gold becomes their XP. Host-authoritative: clients send
    /// Msg.Shop requests and see the result in the snapshot.
    public enum ShopAction : byte { Buy, Restock, Sell, Heal, Revive, Done, Give, Close, RoomKit, Vectors, BuyBuild, BuyCard, BuyMod }  // (BuyCard: retired, the Black Market's old card shelf; BuyBuild: the Black Market, arg = BuildKind; BuyMod: the Arms Dealer, arg = upgrade id)

    public class ShopNotice
    {
        public string Text;
        public float Life;
    }

    public partial class Game
    {
        public const int ShelfSize = 3;                 // the first stock: two upgrades, then a legendary or a weapon mod
        public const int StockSize = 2;                 // each Add stock: an upgrade and a legendary or weapon mod (turn about)
        public const int MaxShelf = 31;                 // the most cards a shelf holds (a bit each in ShelfSold); Add stock has no limit: past this, old cards drop off
        public const float GoldPerXp = 0.3f;            // gold dropped per point of XP a kill gives
        public const float GoldToXp = 1f;               // XP per leftover gold when the shop closes
        public const float ShopHostCloseAfter = 60f;    // the host can close the shop for everyone after this long
        public const int HealPrice = 40, RevivePrice = 120, RoomKitPrice = 200;
        public const int VectorPackPrice = 50, VectorPack = 20;  // the Black Market's vector pack (Expanding arena; may go past the cap)
        const float TokenReviveTime = 2f;               // a revive token gets you up this long after you go down

        public bool ShopOpen;      // the Bazaar's shop is open (replicated)
        public float ShopT;        // how long it's been open (replicated)
        public readonly List<ShopNotice> ShopNotices = new List<ShopNotice>();  // "Mira gave you 40 gold" (local)

        public static int Price(int upgrade)
        {
            switch (Upgrades.All[upgrade].Rarity)
            {
                case Rarity.Common: return 40;
                case Rarity.Uncommon: return 60;
                case Rarity.Rare: return 100;
                case Rarity.VeryRare: return 160;
                case Rarity.Mod: return 200;
                case Rarity.Milestone: return 240;
                default: return 280;  // legendary
            }
        }

        /// Selling a held upgrade at the shop pays half what the shelf charges for it.
        public static int SellPrice(int upgrade) => Price(upgrade) / 2;

        /// "Gold instead" on a level-up offer: gold now, scaling with the wave, for taking no card.
        public const int GoldInsteadBase = 20, GoldInsteadPerWave = 2;
        public const int GoldInsteadIndex = 255;        // Msg.Pick's index for "gold instead"
        public static int GoldInsteadAmount(int wave) => GoldInsteadBase + GoldInsteadPerWave * Math.Max(0, wave);

        /// Gold is only worth having where a shop will take it (the same rule as the kill drops).
        public bool GoldUseful => HuntMapOn || ExpandingOn || (OnPath && CurrentPath == PathId.Bazaar) || ServiceRooms;

        /// Level-up offers can be swapped for gold; boss rewards, mods, milestones and prizes can't.
        public bool CanGoldInstead(Player p) => p != null && p.Offer != null && !p.OfferLegendary && !p.OfferMod && !p.OfferCards && !p.OfferMilestone && !p.OfferPrize && GoldUseful;

        /// Add stock: the price of the next one (25, then +25 each time).
        public static int RestockPrice(Player p) => 25 + 25 * Math.Min(p.Restocks, 255);

        /// How many cards are on a player's shelf now: the first stock, plus StockSize per Add stock (MaxShelf at most).
        public static int ShelfCount(Player p) => Math.Max(0, Math.Min(MaxShelf, p.ShelfLen));

        /// Add stock on a full shelf: drop a card to make room, a bought one first, else the oldest.
        static void DropShelfCard(Player p)
        {
            int n = ShelfCount(p), at = 0;
            for (int i = 0; i < n; i++)
                if (Sold(p, i)) { at = i; break; }
            for (int i = at; i < n - 1; i++)
                p.Shelf[i] = p.Shelf[i + 1];
            p.Shelf[n - 1] = -1;
            int low = p.ShelfSold & ((1 << at) - 1);
            p.ShelfSold = low | ((p.ShelfSold >> (at + 1)) << at);
            p.ShelfLen = n - 1;
        }

        public static bool Sold(Player p, int slot) => (p.ShelfSold & (1 << slot)) != 0;

        /// Host: a kill on the Bazaar's waves gives every player the same gold.
        void GrantGold(Enemy e)
        {
            int gold = (int)Math.Round(e.Def.Xp * (e.Elite ? 3 : 1) * GoldPerXp * Pace);  // (a Campaign: half, twice the waves)
            if (gold <= 0)
                return;
            foreach (var p in Players.Values)
                p.Gold += gold;
            BroadcastFx(FxKind.Spark, e.Pos, Rgba.Gold, 14f, 0.35f, Sfx.None);
        }

        /// Host, when the Bazaar's last wave is cleared: everyone gets a shelf and the shop opens.
        void OpenShop() => OpenShopRoom(true);

        void OpenShopRoom(bool reroll)
        {
            ShopOpen = true;
            ShopT = 0f;
            foreach (var p in Players.Values)
            {
                p.ShopDone = false;
                bool empty = true;
                for (int i = 0; i < MaxShelf; i++)
                    empty &= p.Shelf[i] < 0;
                if (reroll || empty)  // (the room shop keeps a player's shelf until the next boss cycle)
                {
                    p.Restocks = 0;
                    RollShelf(p);
                }
            }
            DoLog(CurrentPath == PathId.Bazaar ? "the Bazaar opens" : "the shop opens");
        }

        void RollShelf(Player p)
        {
            for (int i = 0; i < MaxShelf; i++)
                p.Shelf[i] = -1;
            p.ShelfSold = 0;
            RollStock(p, 0, ShelfSize - 1, true);
            p.ShelfLen = ShelfSize;
        }

        /// One stock into the shelf from slot `at` on: `upgrades` class upgrades, then one legendary or weapon mod
        /// (the first stock and every other Add stock a legendary, the rest a mod). Cards already on the shelf
        /// aren't rolled again.
        void RollStock(Player p, int at, int upgrades, bool legendary)
        {
            var shelf = new List<int>();
            for (int tries = 0; tries < 6 && shelf.Count < upgrades; tries++)
                foreach (int u in Upgrades.RollOffer(rng, OfferFor(p), p.Level))
                    if (u >= 0 && shelf.Count < upgrades && !shelf.Contains(u) && Array.IndexOf(p.Shelf, u) < 0)
                        shelf.Add(u);
            while (shelf.Count < upgrades)
                shelf.Add(-1);
            int special = -1;
            if (legendary)
            {
                var boss = BossAt(Math.Max(Bosses.FirstBossWave, ExpandingOn ? Bosses.LastBossWave(Wave) : PathFrom - 1));  // (the Expanding arena: the last boss beaten)
                special = PickNew(p, Upgrades.LegendaryOffer(rng, IsReaper(boss) ? EnemyType.ReaperOfDusk : boss, OfferFor(p)));
            }
            if (special < 0)
                special = PickNew(p, Upgrades.ModOffer(OfferFor(p)));
            shelf.Add(special);
            for (int i = 0; i < shelf.Count; i++)
                p.Shelf[at + i] = shelf[i];
        }

        /// A random one of these that isn't on the shelf yet (-1 if none).
        int PickNew(Player p, int[] from)
        {
            var left = new List<int>();
            if (from != null)
                foreach (int u in from)
                    if (Array.IndexOf(p.Shelf, u) < 0)
                        left.Add(u);
            return left.Count > 0 ? left[rng.Next(left.Count)] : -1;
        }

        /// The local player does something in the shop (arg: shelf slot, upgrade to remove, Done on/off, or the
        /// teammate to give to; arg2: how much gold to give).
        public void Shop(ShopAction action, int arg = 0, int arg2 = 0)
        {
            if (Me == null || !ShopOpen)
                return;
            if (action != ShopAction.Done && action != ShopAction.Give)
                Sounds.Add(Sfx.Pick);
            if (IsHost)
            {
                HostShop(MyId, action, arg, arg2);
                return;
            }
            var w = Proto.Begin(Msg.Shop);
            w.Write((byte)action);
            w.Write(arg);
            w.Write(arg2);
            session.SendToHost(Proto.End(w));
        }

        public void OnShop(int peer, BinaryReader r)
        {
            var action = (ShopAction)r.ReadByte();
            int arg = r.ReadInt32();
            HostShop(peer, action, arg, r.ReadInt32());
        }

        void HostShop(int id, ShopAction action, int arg, int arg2)
        {
            Player p;
            if (!IsHost || !ShopOpen || !Players.TryGetValue(id, out p))
                return;
            if (!ServiceAllowed(p, action))
                return;  // (the room shops: upgrades at the shop, heals and revives at the Medic)
            bool shopping = !p.ShopDone;
            switch (action)
            {
                case ShopAction.Buy:
                {
                    if (!shopping || arg < 0 || arg >= ShelfCount(p) || Sold(p, arg) || p.Shelf[arg] < 0)
                        return;
                    int u = p.Shelf[arg], price = Price(u);
                    if (p.Gold < price || !Upgrades.Available(u, OfferFor(p)))
                        return;
                    p.Gold -= price;
                    p.ShelfSold |= 1 << arg;
                    GrantUpgrade(id, u);
                    DoLog(p.Role + " bought " + Upgrades.All[u].Name + " for " + price);
                    break;
                }
                case ShopAction.Restock:
                    if (!shopping || p.Gold < RestockPrice(p))
                        return;
                    p.Gold -= RestockPrice(p);
                    while (ShelfCount(p) + StockSize > MaxShelf)
                        DropShelfCard(p);
                    RollStock(p, ShelfCount(p), StockSize - 1, p.Restocks % 2 == 1);  // Add stock: two more cards after the ones already there
                    p.ShelfLen = ShelfCount(p) + StockSize;
                    p.Restocks = Math.Min(255, p.Restocks + 1);
                    break;
                case ShopAction.Sell:
                    if (!shopping || arg < 0 || arg >= Upgrades.All.Length || !p.Taken.Contains(arg))
                        return;
                    p.Gold += SellPrice(arg);
                    p.Taken.Remove(arg);
                    Recalc(p);
                    p.Hp = Math.Min(p.Hp, p.MaxHp);
                    BroadcastUpgrades(p);
                    DoLog(p.Role + " sold " + Upgrades.All[arg].Name + " for " + SellPrice(arg));
                    break;
                case ShopAction.Heal:
                    if (!shopping || p.Gold < HealPrice || p.Downed || p.Hp >= p.MaxHp && p.Wound <= 0f)
                        return;
                    p.Gold -= HealPrice;
                    p.Wound = 0f;  // the Medic's heal clears wounds too
                    p.Hp = p.MaxHp;
                    break;
                case ShopAction.Revive:
                    if (!shopping || p.Gold < RevivePrice || p.ReviveToken)
                        return;
                    p.Gold -= RevivePrice;
                    p.ReviveToken = true;
                    break;
                case ShopAction.RoomKit:  // the Black Market sells a Floor kit to the team (Docs/RoomModifiers.md)
                    if (!shopping || p.Gold < RoomKitPrice || !ExpandingOn || RoomTokens.Count >= Expansion.MaxTokens)
                        return;
                    p.Gold -= RoomKitPrice;
                    GrantRoomToken(Expansion.FloorToken(expandSeed, Wave * 7 + id, Expanded, RoomTokens));
                    break;
                case ShopAction.Vectors:  // the Black Market sells vectors (Expanding arena); a bought pack may go past the cap
                    if (!shopping || p.Gold < VectorPackPrice || !ExpandingOn)
                        return;
                    p.Gold -= VectorPackPrice;
                    p.Vectors += VectorPack;
                    DoLog(p.Role + " bought " + VectorPack + " vectors");
                    break;
                case ShopAction.BuyBuild:  // the Black Market sells something to build into the buyer's stash (Market.cs)
                    if (!shopping || !ExpandingOn || !Market.Valid(arg) || p.Gold < Market.Prices[arg] || p.Stash[arg] >= Market.StashMax)
                        return;
                    p.Gold -= Market.Prices[arg];
                    p.Stash[arg]++;
                    DoLog(p.Role + " bought a " + Market.Names[arg].ToLowerInvariant() + " for " + Market.Prices[arg]);
                    break;
                case ShopAction.BuyMod:  // the Arms Dealer sells a weapon mod for gold (ArmsDealer.cs)
                    if (!shopping || !ExpandingOn || !BuyMod(p, arg))
                        return;
                    break;
                case ShopAction.Done:
                    p.ShopDone = arg != 0;
                    break;
                case ShopAction.Give:
                {
                    Player to;
                    int amount = Math.Min(arg2, p.Gold);
                    if (arg == id || amount <= 0 || !Players.TryGetValue(arg, out to))
                        return;
                    p.Gold -= amount;
                    to.Gold += amount;
                    to.ShopDone = false;  // giving to someone who's done reopens their shop, so they can choose
                    var w = Proto.Begin(Msg.ShopGift);
                    w.Write(id);
                    w.Write(arg);
                    w.Write(amount);
                    session.Broadcast(Proto.End(w));
                    GiftNotice(id, arg, amount);
                    DoLog(p.Role + " gave " + to.Role + " " + amount + " gold");
                    break;
                }
                case ShopAction.Close:
                    if (id == MyId && ShopT >= ShopHostCloseAfter)
                        CloseShop();
                    return;
            }
            SendSnapshot();
        }

        /// Host, in the intermission: the Bazaar's shop closes once everyone is done.
        void TickShop(float dt)
        {
            if (!ShopOpen || ServiceRooms)
                return;  // (the room shops stay open all intermission, so Done shopping can be undone with Interact; they close as the wave starts, Waves.cs)
            ShopT += dt;
            foreach (var p in Players.Values)
                if (!p.ShopDone)
                    return;
            CloseShop();
        }

        /// Everyone's leftover gold becomes their own XP (the room shops keep it for the next shop).
        void CloseShop()
        {
            ShopOpen = false;
            bool keep = ServiceRooms;
            foreach (var p in Players.Values)
            {
                if (p.Gold > 0 && !keep)
                {
                    GrantXpTo(p, p.Gold * GoldToXp);
                    DoLog(p.Role + ": " + p.Gold + " leftover gold -> XP");
                }
                if (!keep)
                    p.Gold = 0;
                p.ShopDone = false;
                if (!ServiceRooms)  // (the room shops keep a shelf until the next boss cycle)
                {
                    for (int i = 0; i < MaxShelf; i++)
                        p.Shelf[i] = -1;
                    p.ShelfSold = 0;
                    p.Restocks = 0;
                    p.ShelfLen = 0;
                }
                if (p.Offer == null)
                    NextOffer(p);  // a level-up from the XP
            }
            DoLog("the Bazaar closes");
            SendSnapshot();
        }

        /// Host: a downed player with a revive token (or Second Wind, used first) gets up on their own.
        void TickReviveToken(Player p, float dt)
        {
            if (!p.Downed || !p.ReviveToken && !p.SecondWind)
            {
                p.TokenT = 0f;
                return;
            }
            p.TokenT += dt;
            if (p.TokenT < (p.SecondWind ? Modifiers.SecondWindTime : TokenReviveTime))
                return;
            bool wind = p.SecondWind;
            if (wind)
                p.SecondWind = false;
            else
                p.ReviveToken = false;
            p.TokenT = 0f;
            RevivePlayer(p, 0.5f);
            BroadcastFx(FxKind.Ring, p.Pos, wind ? new Rgba(0.55f, 0.95f, 1f) : new Rgba(1f, 0.85f, 0.4f), 90f, 0.6f, Sfx.Revive);
            DoLog(p.Role + (wind ? " got a second wind" : " used a revive token"));
        }

        void ReadShopGift(BinaryReader r)
        {
            int from = r.ReadInt32(), to = r.ReadInt32(), amount = r.ReadInt32();
            GiftNotice(from, to, amount);
        }

        void GiftNotice(int from, int to, int amount)
        {
            Player a, b;
            if (!Players.TryGetValue(from, out a) || !Players.TryGetValue(to, out b))
                return;
            if (to == MyId)
                ShopNotices.Add(new ShopNotice { Text = a.Name + " gave you " + amount + " gold", Life = 3f });
            else if (from == MyId)
                ShopNotices.Add(new ShopNotice { Text = "You gave " + b.Name + " " + amount + " gold", Life = 3f });
            if (to == MyId || from == MyId)
                Sounds.Add(Sfx.Pickup);
        }

        void TickShopNotices(float dt)
        {
            for (int i = ShopNotices.Count - 1; i >= 0; i--)
            {
                ShopNotices[i].Life -= dt;
                if (ShopNotices[i].Life <= 0f)
                    ShopNotices.RemoveAt(i);
            }
        }

        /// A bot shops: the cheapest thing it can afford, then a heal if it needs one, then done.
        int botShopGold = -1, botShopIdle;  // the bot's gold at its last shop action, and actions in a row that changed nothing

        /// The bot at the shop (both bots, every half second while it's open): one action at a time, the way a person shops.
        /// Hurt badly: heal first. Then the shelf card worth the most for its gold (BotCardScore per price; only cards
        /// that are worth something to it), then a revive token while it has none, then add stock once the shelf has nothing
        /// it wants (only with gold to spare after it), and a top-up heal last. An action the shop turns down (the room
        /// shops only sell some things) counts as idle; after a few in a row it's done.
        void BotShop(Player me)
        {
            if (ServiceRooms && !InServiceRoom(me))
            {
                if (!BotOnWayToVendor(me))
                    Shop(ShopAction.Done, 1);  // (the room shops: done unless it's walking to the vendor it wants, BotShopping.cs)
                return;
            }
            botShopIdle = me.Gold == botShopGold ? botShopIdle + 1 : 0;
            botShopGold = me.Gold;
            if (botShopIdle >= 3)
            {
                botShopIdle = 0;
                botShopGold = -1;
                Shop(ShopAction.Done, 1);
                return;
            }
            bool hurt = !me.Downed && me.Hp < me.MaxHp;
            if (hurt && me.Hp < me.MaxHp * 0.5f && me.Gold >= HealPrice && botShopIdle == 0)
            {
                Shop(ShopAction.Heal);
                return;
            }
            int best = -1;
            float bestValue = 0f;
            for (int i = 0; i < ShelfCount(me); i++)
            {
                if (me.Shelf[i] < 0 || Sold(me, i) || Price(me.Shelf[i]) > me.Gold || !Upgrades.Available(me.Shelf[i], OfferFor(me)))
                    continue;
                float score = BotCardScore(me, me.Shelf[i]);
                float value = score / Price(me.Shelf[i]);  // worth per gold
                if (score >= BotShopWorth && value > bestValue)
                {
                    bestValue = value;
                    best = i;
                }
            }
            int mod = ExpandingOn && InArmsRoom(me) ? BotModPick(me) : -1;  // the Arms Dealer: the best mod it can pay for (BotShopping.cs)
            if (ExpandingOn && InBlackMarketRoom(me) && BotWantsTurret(me) && botShopIdle < 2)
                Shop(ShopAction.BuyBuild, (int)BuildKind.Turret);  // the Black Market: a Turret, placed in the build break
            else if (mod >= 0 && botShopIdle < 2)
                Shop(ShopAction.BuyMod, mod);
            else if (best >= 0 && botShopIdle < 2)
                Shop(ShopAction.Buy, best);
            else if (!me.ReviveToken && me.Gold >= RevivePrice && botShopIdle < 2)
                Shop(ShopAction.Revive);
            else if (me.Gold >= RestockPrice(me) + 100 && me.Restocks < 3 && botShopIdle < 2)
                Shop(ShopAction.Restock);
            else if (hurt && me.Hp < me.MaxHp * 0.85f && me.Gold >= HealPrice)
                Shop(ShopAction.Heal);
            else
            {
                botShopGold = -1;
                Shop(ShopAction.Done, 1);
            }
        }

        public const float BotShopWorth = 6f;  // a shelf card has to score at least this (BotPicks.cs) for the bot to buy it

        void SyncShop(NetSync s, Player p)
        {
            s.Int(ref p.Gold);
            s.Bool(ref p.ShopDone);
            s.Bool(ref p.ReviveToken);
            s.Bool(ref p.SecondWind);  // Modifiers.cs
            s.Byte(ref p.Restocks);
            s.Byte(ref p.ShelfLen);
            s.Int(ref p.ShelfSold);
            for (int i = 0; i < Market.Count; i++)
                s.Byte(ref p.Stash[i]);
            int count = ShelfCount(p);  // (ShelfLen came first: only the cards on the shelf are sent)
            for (int i = 0; i < count; i++)
                s.Short(ref p.Shelf[i]);
        }
    }
}
