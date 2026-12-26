using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Arena;

// Room kits are retired for now (owner Dec 26 2026, Docs/RoomModifiers.md): with Expansion.RoomKitsOn off nothing gives, sells or spends one.
// The tests of the kept kit code run inside WithRoomKits.
static partial class Program
{
    static void WithRoomKits(Action test)
    {
        Expansion.RoomKitsOn = true;
        try { test(); }
        finally { Expansion.RoomKitsOn = false; }
    }

    static void RoomKitsRetiredTest(float dt)
    {
        var flags = BindingFlags.NonPublic | BindingFlags.Instance;
        Check(!Expansion.RoomKitsOn, "room kits are off");

        // The boss pick: still 5 different cards, never a Floor kit.
        bool full = true, noKit = true;
        for (int i = 0; i < 400; i++)
        {
            var of = BossCards.Offer(new DetRandom(i * 977 + 5), new List<ExpansionRoom>(), new List<RoomToken>(), 12);
            full &= of.Length == BossCards.OfferSize && of.Distinct().Count() == of.Length;
            noKit &= !of.Any(BossCards.IsKit);
        }
        Check(full && noKit, "a boss pick is " + BossCards.OfferSize + " different room cards, never a kit");

        int port = nextPort++;
        var host = HostAs(new Session { AutoStart = 2, StartWave = 6 }, port, false, "Host", Role.Tank);
        var client = JoinAs(port, false, "Friend", Role.Dps);
        var s = new[] { host, client };
        WaitForGame(host, client, dt);
        var g = host.Game; var cg = client.Game;
        Action noPicks = () => { foreach (var p in g.Players.Values) { p.PendingPicks = p.PendingLegendary = p.PendingMods = p.PendingCards = 0; p.LegendaryQueue.Clear(); p.Offer = null; } };
        Run(s, dt, 20f, () => g.State == MatchState.Fighting && g.Wave == 6, noPicks);
        foreach (var gg in new[] { g, cg }) { gg.Diff.Set(DiffKnob.ArenaExpanding, 1f); gg.Expanded.Clear(); gg.Nodes.Clear(); }
        g.Expanded.Add(new ExpansionRoom { Parent = 0, X = 1600, Y = 100, W = 800, H = 600, Kind = RoomKind.Combat });
        g.RoomTokens.Clear(); g.Loots.Clear();
        var me = g.Players[1];

        // The shop: no kit, no vectors taken.
        g.State = MatchState.Intermission; g.StateTimer = 30f; g.ShopOpen = true;
        me.ShopDone = false; me.Vectors = 5000;
        g.Shop(ShopAction.RoomKit, 0);
        Check(g.RoomTokens.Count == 0 && me.Vectors == 5000, "the shop sells no kit and takes no vectors for one");

        // A chest that rolls one, and a won Data Gate: no kit card.
        var box = g.AddProp(PropKind.Chest, new V2(800f, 300f)); box.Chest = ChestKind.Generic;
        bool gave = (bool)typeof(Game).GetMethod("GiveGenericDrop", flags).Invoke(g, new object[] { box, me, 0, 1, GenericDrop.RoomKit });
        Check(!gave && g.Loots.Count == 0, "a Generic chest's kit roll gives nothing of its own (the opening pays vectors instead)");
        g.ChallengePhase = RoomPhase.Won; g.ChallengeNow = ChallengeKind.KillRush;
        g.RoomIn.Clear(); g.RoomIn.Add(1); g.RoomIn.Add(2);
        g.AltarPos = Challenges.PocketMid;
        typeof(Game).GetMethod("DropRoomPrizes", flags).Invoke(g, null);
        Check(g.Loots.Values.Count(l => l.Kind == LootKind.Prize) == 2 && !g.Loots.Values.Any(l => l.Kind == LootKind.Kit), "a won Data Gate gives its \"?\" cards and no kit card");
        g.Loots.Clear(); g.ChallengePhase = RoomPhase.None; g.ChallengeNow = ChallengeKind.None; g.RoomIn.Clear();

        // Nothing grants or spends one.
        typeof(Game).GetMethod("GrantRoomToken", flags).Invoke(g, new object[] { new RoomToken { Kind = RoomKind.Shop } });
        Check(g.RoomTokens.Count == 0, "the team can't be given one");
        g.RoomTokens.Add(new RoomToken { Kind = RoomKind.Shop });
        g.ExpandOpen = true;
        g.ApplyRoomToken(0, 0);
        Check(g.Expanded[0].Kind == RoomKind.Combat && g.RoomTokens.Count == 1, "and one can't be spent");
        g.RoomTokens.Clear(); g.ExpandOpen = false;
        host.Leave(""); client.Leave("");
    }
}
