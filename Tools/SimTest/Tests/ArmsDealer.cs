using System;
using System.Linq;
using Arena;

static partial class Program
{
    // The Arms Dealer (Docs/ArmsDealer.md step 2): its room sells every weapon mod for gold while the room shops are open, priced by the
    // stacks you hold, only to someone standing in it; a client buys through the host.
    // The Medic (Medic.cs): the only room shop with heals and revive tokens.
    static void ArmsDealerTest(float dt)
    {
        var flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
        Check(Game.ModIds.Length >= 5 && Game.ModIds.All(id => Upgrades.Look(Upgrades.All[id]) == CardLook.WeaponMod)
              && Game.ModIds.Length == Upgrades.All.Count(u => !u.Unoffered && Upgrades.Look(u) == CardLook.WeaponMod), "the Arms Dealer stocks every weapon mod below legendary (" + Game.ModIds.Length + ")");
        int port = nextPort++;
        var host = HostAs(new Session { AutoStart = 2, StartWave = 6 }, port, false, "Host", Role.Tank);
        var client = JoinAs(port, false, "Friend", Role.Dps);
        var s = new[] { host, client };
        WaitForGame(host, client, dt);
        var g = host.Game; var cg = client.Game;
        Action noPicks = () => { foreach (var p in g.Players.Values) { p.PendingPicks = p.PendingLegendary = p.PendingMods = p.PendingCards = 0; p.LegendaryQueue.Clear(); p.Offer = null; } };
        Run(s, dt, 20f, () => g.State == MatchState.Fighting && g.Wave == 6, noPicks);
        foreach (var gg in new[] { g, cg }) { gg.Diff.Set(DiffKnob.ArenaExpanding, 1f); gg.Expanded.Clear(); gg.Nodes.Clear(); gg.ExpandOpen = true; }
        Run(s, dt, 0.6f, () => cg.Expanded.Count == CoreBoxes, noPicks);  // (the Grid core)

        // An Arms Dealer and a shop, from their cards.
        var me = g.Players[1];
        Func<PieceCard, V2> play = card =>
        {
            Array.Clear(me.Hand, 0, me.Hand.Length);
            me.Hand[0] = (byte)card;
            var o = Expansion.PlacementsFor(g.Expanded, PieceShape.Mono)[0];
            typeof(Game).GetMethod("HostPlayPieceCard", flags).Invoke(g, new object[] { me.Id, 0, o.Orient, o.X, o.Y });
            var r = g.Expanded[g.Expanded.Count - 1];
            return new V2((r.X + r.X1) / 2f, (r.Y + r.Y1) / 2f);
        };
        V2 armsAt = play(PieceCard.Arms), shopAt = play(PieceCard.Shop), hubAt = g.CurrentWorld.Areas[0].Mid;
        Check(g.HasArmsRoom && g.ServiceRooms, "an Arms Dealer room makes the room shops open");
        g.ShopOpen = true;
        int mod = Game.ModIds[0];
        me.Vectors = 2000;

        me.Pos = me.Disp = hubAt;
        g.Shop(ShopAction.BuyMod, mod);
        Check(me.Vectors == 2000 && Upgrades.Count(me.Taken, mod) == 0, "in the hub the Arms Dealer sells nothing");
        me.Pos = me.Disp = shopAt;
        g.Shop(ShopAction.BuyMod, mod);
        Check(me.Vectors == 2000 && Upgrades.Count(me.Taken, mod) == 0, "nor in the shop room");

        me.Pos = me.Disp = armsAt;
        int gold = me.Vectors;
        bool rising = true;
        for (int k = 0; k < Upgrades.All[mod].MaxStacks; k++)
        {
            int price = g.RoomTypePrice(me, mod);
            rising &= price == g.Priced(Game.ModPrices[Math.Min(k, Game.ModPrices.Length - 1)]);
            g.Shop(ShopAction.BuyMod, mod);
            rising &= me.Vectors == gold - price && Upgrades.Count(me.Taken, mod) == k + 1;
            gold = me.Vectors;
        }
        Check(rising, "in its room: " + Upgrades.All[mod].Name + " for " + string.Join(", ", Game.ModPrices) + " gold, a stack each");
        g.Shop(ShopAction.BuyMod, mod);
        Check(me.Vectors == gold && Upgrades.Count(me.Taken, mod) == Upgrades.All[mod].MaxStacks, "a maxed mod isn't sold again");
        int notMod = Enumerable.Range(0, Upgrades.All.Length).First(i => Upgrades.All[i].Rarity == Rarity.Common);
        g.Shop(ShopAction.BuyMod, notMod);
        Check(me.Vectors == gold && !me.Taken.Contains(notMod), "it only sells weapon mods");
        me.Vectors = Game.ModPrices[0] - 1;
        g.Shop(ShopAction.BuyMod, Game.ModIds[1]);
        Check(me.Vectors == Game.ModPrices[0] - 1 && Upgrades.Count(me.Taken, Game.ModIds[1]) == 0, "not without the vectors");
        me.Vectors = 500; me.Hp = me.MaxHp * 0.5f;
        g.Shop(ShopAction.Heal);
        g.Shop(ShopAction.Revive);
        Check(me.Vectors == 500 && me.Hp < me.MaxHp * 0.6f && !me.ReviveToken, "it sells no heals or revives (the Medic does)");

        // The friend buys through the host, standing in the room.
        var friend = g.Players[2];
        friend.Vectors = 300; friend.Pos = friend.Disp = armsAt;
        int fm = Game.ModIds[2];
        PollBoth(host, client);
        cg.Shop(ShopAction.BuyMod, fm);
        Run(s, dt, 1f, () => Upgrades.Count(friend.Taken, fm) == 1, noPicks);
        Run(s, dt, 0.5f, null, noPicks);
        Check(Upgrades.Count(friend.Taken, fm) == 1 && friend.Vectors == 300 - g.Priced(Game.ModPrices[0]) && cg.Players[2].Vectors == friend.Vectors, "the friend buys a mod too, and sees their gold drop");

        // No guaranteed card: the Arms Dealer card comes only from the drop tables, like the other service cards.
        Check(typeof(Game).GetMethod("GuaranteeArmsCard", flags) == null && Expansion.ServiceCards.Contains(PieceCard.Arms), "the Arms Dealer card is an ordinary service card, never dealt each boss cycle");

        // The Medic (Medic.cs): heals and revive tokens, only in its room, and nothing else.
        V2 medicAt = play(PieceCard.Medic);
        Check(g.HasMedicRoom && Expansion.CardRoomKind(PieceCard.Medic) == RoomKind.Medic, "a Medic card builds a Medic");
        me.Pos = me.Disp = medicAt;
        me.Vectors = 500; me.Hp = me.MaxHp * 0.5f; me.ReviveToken = false;
        int taken = me.Taken.Count;
        g.Shop(ShopAction.Heal);
        Check(me.Vectors == 500 - g.HealPrice && me.Hp >= me.MaxHp, "the Medic heals you to full for " + g.HealPrice);
        g.Shop(ShopAction.Revive);
        Check(me.ReviveToken && me.Vectors == 500 - g.HealPrice - g.RevivePrice, "and sells a revive token for " + g.RevivePrice);
        int g3 = me.Vectors;
        g.Shop(ShopAction.Sell, me.Taken[0]);
        g.Shop(ShopAction.BuyMod, Game.ModIds[3]);
        g.Shop(ShopAction.BuyBuild, 0);
        Check(me.Vectors == g3 && me.Taken.Count == taken && me.Stash[0] == 0, "it sells nothing else and buys nothing back");
        friend.Vectors = 200; friend.Hp = friend.MaxHp * 0.5f; friend.Pos = friend.Disp = medicAt;
        PollBoth(host, client);
        cg.Shop(ShopAction.Heal);
        Run(s, dt, 1f, () => friend.Hp >= friend.MaxHp, noPicks);
        Check(cg.HasMedicRoom && friend.Hp >= friend.MaxHp && friend.Vectors == 200 - g.HealPrice, "the friend heals there through the host");

        // A bot picks its vendor (BotShopping.cs, Docs/BotAi.md step 9): the Medic when hurt or without a revive token, then
        // the shop or the Arms Dealer, where it buys a mod it can pay for.
        me.Hp = me.MaxHp * 0.4f; me.Vectors = 300; me.ReviveToken = false;
        bool medic = g.BotVendorFor(me) == RoomKind.Medic;
        me.Hp = me.MaxHp; me.ReviveToken = true; me.Vectors = 2000;
        var v = g.BotVendorFor(me);
        int pick = g.BotModFor(me);
        Check(medic && (v == RoomKind.Shop || v == RoomKind.Arms) && pick >= 0 && Upgrades.IsWeaponMod(Upgrades.All[pick]),
            "a bot heads for the Medic when hurt, else the shop or the Arms Dealer, and picks a mod it can pay for (" + v + ")");

        // The Arms Dealer's buildables (the Black Market's until Dec 2): a bot with gold and no Turret up heads there for one, and places it in the build break.
        me.Stash[(int)BuildKind.Turret] = 0; me.Vectors = 400; me.Hp = me.MaxHp; me.ReviveToken = true;
        bool wantsMarket = g.HasArmsRoom && g.BotVendorFor(me) == RoomKind.Arms;
        me.Stash[(int)BuildKind.Turret] = 1;
        bool satisfied = !g.BotWantsTurretNow(me);
        g.Bot = true; g.BotLevel = BotSkill.Good;
        g.ExpandOpen = true;
        int placed0 = g.Placed.Count;
        Run(s, dt, 2.5f, () => g.Placed.Count > placed0, noPicks);
        bool down = g.Placed.Count > placed0 && g.Placed[g.Placed.Count - 1].Kind == BuildKind.Turret && me.Stash[(int)BuildKind.Turret] == 0;
        g.Bot = false;
        Console.WriteLine("  turret bot: wants market {0}, satisfied {1}, placed {2} (stash {3}, open {4}, state {5}, turrets {6})", wantsMarket, satisfied, g.Placed.Count - placed0, me.Stash[(int)BuildKind.Turret], g.ExpandOpen, g.State, g.MapTurretsOf(me.Id));
        Check(wantsMarket && satisfied && down, "a bot buys a Turret at the Arms Dealer and places it in the build break");

        // A bot plays a vendor card by the hub (Docs/ArmsDealer.md step 4): the free spot nearest the hub's middle.
        V2 hubMid = g.ExpansionWorld.Areas[0].Mid;
        Array.Clear(me.Hand, 0, me.Hand.Length);
        me.Hand[0] = (byte)PieceCard.Shop;
        var spots = Expansion.PlacementsForCard(g.Expanded, g.Nodes, PieceCard.Shop);
        float nearest = spots.Min(o => o.Mid.DistanceTo(hubMid)), farthest = spots.Max(o => o.Mid.DistanceTo(hubMid));
        int rooms0 = g.Expanded.Count;
        bool played = (bool)typeof(Game).GetMethod("BotPlayPieceCard", flags).Invoke(g, null);
        Run(s, dt, 0.3f, () => g.Expanded.Count > rooms0, noPicks);
        var built = g.Expanded[g.Expanded.Count - 1];
        float at = new V2((built.X + built.X1) / 2f, (built.Y + built.Y1) / 2f).DistanceTo(hubMid);
        Check(played && g.Expanded.Count > rooms0 && at <= nearest + 1f && (farthest - nearest < 1f || at < farthest),
            "a bot plays a vendor card at the spot nearest the hub (" + (int)at + " px; spots " + (int)nearest + "-" + (int)farthest + ")");
    }
}

static partial class Program
{
    // The boss card pick (Docs/ArmsDealer.md step 3): with room cards on a beaten boss gives a pick of 5 cards and kits (not a weapon mod), no
    // free cards or kit; it rerolls, a card goes to the hand and a kit to the team; what can't be taken is refused; with cards off, mods as before.
    static void BossCardsTest(float dt)
    {
        var flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
        // The offer on its own: 5 different codes, all valid, every group turning up over many rolls.
        var seen = new System.Collections.Generic.HashSet<int>();
        bool fine = true;
        for (int i = 0; i < 400; i++)
        {
            var of = BossCards.Offer(new DetRandom(i * 977 + 5), new System.Collections.Generic.List<ExpansionRoom>(), new System.Collections.Generic.List<RoomToken>(), 12);
            fine &= of.Length == BossCards.OfferSize && of.Distinct().Count() == of.Length
                && of.All(c => BossCards.IsKit(c) ? Array.IndexOf(Expansion.Floors, BossCards.FloorOf(c)) >= 0 : BossCards.CardOf(c) != PieceCard.None);
            foreach (int c in of) seen.Add(c);
        }
        Check(fine, "an offer is " + BossCards.OfferSize + " different cards or kits");
        Check(RoomCards.All.All(d => seen.Contains((int)d.Card)) && !seen.Any(c => !BossCards.IsKit(c) && Expansion.IsShapePieceCard(BossCards.CardOf(c))) && Expansion.ServiceCards.All(c => seen.Contains((int)c)) && !seen.Contains((int)PieceCard.BuilderShop) && !seen.Contains((int)PieceCard.Market)
              && Expansion.Floors.All(f => seen.Contains(BossCards.KitCode(f))), "every named room, service card and floor kit turns up (never a shape card, the retired Builder Shop or Black Market)");

        int port = nextPort++;
        var host = HostAs(new Session { AutoStart = 2, StartWave = 6 }, port, false, "Host", Role.Tank);
        var client = JoinAs(port, false, "Friend", Role.Dps);
        var s = new[] { host, client };
        WaitForGame(host, client, dt);
        var g = host.Game; var cg = client.Game;
        Action noPicks = () => { foreach (var p in g.Players.Values) { p.PendingPicks = p.PendingLegendary = p.PendingMods = p.PendingCards = 0; p.LegendaryQueue.Clear(); p.Offer = null; } };
        Run(s, dt, 20f, () => g.State == MatchState.Fighting && g.Wave == 6, noPicks);
        foreach (var gg in new[] { g, cg }) { gg.Diff.Set(DiffKnob.ArenaExpanding, 1f); gg.Expanded.Clear(); gg.Nodes.Clear(); }
        noPicks();
        foreach (var p in g.Players.Values) Array.Clear(p.Hand, 0, p.Hand.Length);
        g.RoomTokens.Clear();

        // The boss falls: a legendary, then the card pick (no weapon mod).
        var boss = new Enemy { Id = 9901, Type = EnemyType.Warden, Def = Defs.Get(EnemyType.Warden), Hp = 0f };
        typeof(Game).GetField("bossRewarded", flags).SetValue(g, false);
        typeof(Game).GetMethod("OnEnemyKilled", flags).Invoke(g, new object[] { boss });
        Check(g.BossCardPicks && g.Players.Values.All(p => p.PendingCards == 1 && p.PendingMods == 0 && p.LegendaryQueue.Count == 1), "with room cards a boss gives a card pick, not a weapon mod");
        var me = g.Players[1];
        var nextOffer = typeof(Game).GetMethod("NextOffer", flags);
        me.LegendaryQueue.Clear();
        g.State = MatchState.Intermission;
        nextOffer.Invoke(g, new object[] { me });
        Check(me.OfferCards && me.Offer != null && me.Offer.Length == BossCards.OfferSize, "after the legendary comes the card pick (" + string.Join(", ", me.Offer.Select(BossCards.Name)) + ")");

        // No free drops: a cleared wave, regular or boss, gives no room card and no Floor kit (owner Dec 30: the 1 in 4 wave drop is gone).
        var grant = typeof(Game).GetMethod("GrantVectorsForWave", flags);
        for (int w = 1; w < 40; w++)
        {
            g.Wave = w;
            grant.Invoke(g, null);
        }
        Check(g.Players.Values.All(p => Game.HandCount(p) == 0), "cleared waves drop no room cards");
        g.Wave = 10;
        grant.Invoke(g, null);
        Check(Game.HandCount(me) == 0 && g.RoomTokens.Count == 0, "a boss gives no free card or kit any more");

        // Reroll: a new set, one reroll spent.
        var before = (int[])me.Offer.Clone();
        me.Rerolls = 2;
        g.HostReroll(me.Id);
        Check(me.Rerolls == 1 && me.OfferCards && !me.Offer.SequenceEqual(before), "the card pick can be rerolled");

        // Take a card: it goes to the hand. Then a kit: it goes to the team.
        me.Offer = new[] { (int)PieceCard.Ring, BossCards.KitCode(PathId.FrozenLake), (int)PieceCard.Arms, (int)PieceCard.Box, (int)PieceCard.MiniBoss };
        me.PendingCards = 2;
        g.PickUpgrade(2);
        Check(me.Hand[0] == (int)PieceCard.Arms && me.PendingCards == 1 && me.OfferCards, "a picked card goes to your hand, and the next pick comes");
        me.Offer = new[] { (int)PieceCard.Ring, BossCards.KitCode(PathId.FrozenLake), (int)PieceCard.Arms, (int)PieceCard.Box, (int)PieceCard.MiniBoss };
        g.PickUpgrade(1);
        Check(g.RoomTokens.Count == 1 && g.RoomTokens[0].Kind == RoomKind.Floor && g.RoomTokens[0].Floor == PathId.FrozenLake && me.PendingCards == 0 && me.Offer == null,
            "a picked kit goes to the team's kits");

        // A full hand: cards are refused, a kit still works; full kits too: the pick is skipped.
        for (int i = 0; i < me.Hand.Length; i++) me.Hand[i] = (int)PieceCard.Box;
        me.PendingCards = 1;
        me.Offer = new[] { (int)Expansion.MakePieceCard(PieceShape.Mono), BossCards.KitCode(PathId.BloodMoon), (int)PieceCard.Arms, (int)PieceCard.Shop, (int)PieceCard.Medic };
        me.Offering = OfferKind.BossCards;  // (set by hand: a rolled offer may hold no kit, and then a full hand skips the pick)
        g.PickUpgrade(0);
        Check(me.PendingCards == 1 && me.Hand.All(h => h == (int)PieceCard.Box), "with a full hand a card can't be taken");
        while (g.RoomTokens.Count < Expansion.MaxTokens) g.RoomTokens.Add(new RoomToken { Kind = RoomKind.Floor, Floor = PathId.Sanctuary });
        nextOffer.Invoke(g, new object[] { me });
        Check(me.PendingCards == 0 && !me.OfferCards, "with a full hand and full kits the pick is skipped");
        g.RoomTokens.Clear();

        // The friend's pick reaches their screen, and they pick through the host.
        var friend = g.Players[2];
        Array.Clear(friend.Hand, 0, friend.Hand.Length);
        friend.LegendaryQueue.Clear();
        friend.PendingCards = 1;
        nextOffer.Invoke(g, new object[] { friend });
        Action hold = () => g.State = MatchState.Intermission;  // (keep the break open: picks only count in it)
        Run(s, dt, 1f, () => cg.Players[2].OfferCards && cg.Players[2].Offer != null && cg.Players[2].Offer.SequenceEqual(friend.Offer), hold);
        Check(cg.Players[2].OfferCards && cg.Players[2].PendingCards == 1, "the friend sees their card pick");
        int want = friend.Offer[0];
        cg.PickUpgrade(0);
        Run(s, dt, 1f, () => friend.PendingCards == 0, hold);
        Check(friend.PendingCards == 0 && (BossCards.IsKit(want) ? g.RoomTokens.Count == 1 : friend.Hand[0] == (int)want), "and their pick (" + BossCards.Name(want) + ") lands");

        // A bot takes a service card the map lacks over the rest.
        me.Offer = new[] { (int)PieceCard.Box, BossCards.KitCode(PathId.FrozenLake), (int)PieceCard.Arms, (int)PieceCard.MiniBoss, (int)PieceCard.Ring };
        Array.Clear(me.Hand, 0, me.Hand.Length);
        int botPick = (int)typeof(Game).GetMethod("BotBossCard", flags).Invoke(g, new object[] { me });
        Check(botPick == 2, "a bot takes the Arms Dealer card when the map has none");

        // Out of the Expanding arena: back to the weapon mod pick.
        foreach (var gg in new[] { g, cg }) gg.Diff.Set(DiffKnob.ArenaExpanding, 0f);
        noPicks();
        g.State = MatchState.Fighting;
        typeof(Game).GetField("bossRewarded", flags).SetValue(g, false);
        typeof(Game).GetMethod("OnEnemyKilled", flags).Invoke(g, new object[] { boss });
        Check(!g.BossCardPicks && g.Players.Values.All(p => p.PendingMods == 0 && p.PendingCards == 0), "with room cards off a boss gives no weapon mod pick (weapon mods: the Arms Dealer and chests, Docs/CardKinds.md)");
    }
}
