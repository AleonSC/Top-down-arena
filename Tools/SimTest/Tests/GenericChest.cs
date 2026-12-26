using System;
using System.Collections.Generic;
using System.Linq;
using Arena;

// The Generic chest (GenericChest.cs, owner Dec 1): a room chest that can hold anything, every player their own roll on one loot table.
static partial class Program
{
    static void GenericChestTest(float dt)
    {
        // The table: 1000 in all, the better drops ever rarer, and the Generic chest the most common room chest.
        Check(GenericChest.Total == 1000 && GenericChest.Table.Length == Enum.GetValues(typeof(GenericDrop)).Length, "the loot table has a weight for every drop, 1000 in all");
        Check(GenericChest.Percent(GenericDrop.Vectors) > GenericChest.Percent(GenericDrop.CommonCard)
              && GenericChest.Percent(GenericDrop.RareCard) > GenericChest.Percent(GenericDrop.VeryRareCard)
              && GenericChest.Percent(GenericDrop.VeryRareCard) > GenericChest.Percent(GenericDrop.LegendaryCard)
              && GenericChest.Percent(GenericDrop.LegendaryCard) > GenericChest.Percent(GenericDrop.Relic) && GenericChest.Percent(GenericDrop.Relic) > 0f,
            "vectors most often; rare, very rare, legendary cards and relics ever rarer, none impossible");
        Check(GenericChest.Pick(0) == GenericDrop.Vectors && GenericChest.Pick(999) == GenericDrop.Relic && GenericChest.Pick(998) == GenericDrop.LegendaryCard, "a roll picks by the table");
        int top = Expansion.RoomChestWeights.Max();
        Check(Expansion.RoomChestWeights[(int)ChestKind.Generic] == top && Expansion.RoomChestWeights.Count(w => w == top) == 1, "the Generic chest is the most common room chest");
        var kit = Game.KitOf(GenericChest.KitItem(new RoomToken { Kind = RoomKind.Floor, Floor = Expansion.Floors[1] }));
        Check(kit.Kind == RoomKind.Floor && kit.Floor == Expansion.Floors[1] && Game.KitOf(GenericChest.KitItem(new RoomToken { Kind = RoomKind.Shop })).Kind == RoomKind.Shop,
            "a room kit's item code reads back as the same kit");

        var flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
        int port = nextPort++;
        var host = HostAs(new Session { AutoStart = 2, StartWave = 6 }, port, false, "Host", Role.Tank);
        var client = JoinAs(port, false, "Friend", Role.Dps);
        var s = new[] { host, client };
        WaitForGame(host, client, dt);
        var g = host.Game; var cg = client.Game;
        Action noPicks = () => { foreach (var p in g.Players.Values) { p.PendingPicks = p.PendingLegendary = p.PendingMods = p.PendingCards = 0; p.LegendaryQueue.Clear(); p.Offer = null; } };
        Run(s, dt, 20f, () => g.State == MatchState.Fighting && g.Wave == 6, noPicks);
        foreach (var gg in new[] { g, cg }) { gg.Diff.Set(DiffKnob.ArenaExpanding, 1f); gg.Expanded.Clear(); gg.Nodes.Clear(); }
        foreach (var p in g.Players.Values) p.Perks = Perks.Empty;
        var open = typeof(Game).GetMethod("OpenChest", flags);
        var give = typeof(Game).GetMethod("GiveGenericDrop", flags);
        var hostLoot = typeof(Game).GetMethod("HostLoot", flags);
        var rollGeneric = typeof(Game).GetMethod("RollGenericDrop", flags);
        V2 at = new V2(800f, 300f);
        Action clear = () => { g.Props.Clear(); g.Loots.Clear(); g.Coins.Clear(); g.Gadgets.Clear(); };

        // The roll follows the table.
        var counts = new int[GenericChest.Table.Length];
        for (int i = 0; i < 20000; i++)
            counts[(int)(GenericDrop)rollGeneric.Invoke(g, new object[] { g.Players[1] })]++;
        Console.WriteLine("  Generic chest rolls in 20000: " + string.Join(", ", Enumerable.Range(0, counts.Length).Select(k => (GenericDrop)k + " " + counts[k])));
        Check(Enumerable.Range(0, counts.Length).All(k => Math.Abs(counts[k] / 20000f * 1000f - GenericChest.Table[k]) < Math.Max(4f, GenericChest.Table[k] * 0.15f)),
            "each drop turns up about as often as the table says");

        // Opening one: every player gets exactly one thing of their own (an item, a gadget, or a ring of vectors), and the client sees the chest's kind.
        int oneEach = 0;
        for (int round = 0; round < 60; round++)
        {
            clear();
            var c = g.AddProp(PropKind.Chest, at); c.Chest = ChestKind.Generic;
            open.Invoke(g, new object[] { c });
            bool ok = g.Players.Values.All(p =>
                g.Loots.Values.Count(l => l.Owner == p.Id) + g.Gadgets.Values.Count(q => q.Owner == p.Id) + (g.Coins.Values.Any(q => q.Owner == p.Id) ? 1 : 0) == 1);
            if (ok) oneEach++;
        }
        Check(oneEach == 60, "a Generic chest gives every player exactly one thing of their own (" + oneEach + " / 60 openings)");
        clear();
        var seen = g.AddProp(PropKind.Chest, at); seen.Chest = ChestKind.Generic;
        Run(s, dt, 1f, () => cg.Props.ContainsKey(seen.Id), noPicks);
        Check(cg.Props.ContainsKey(seen.Id) && cg.Props[seen.Id].Chest == ChestKind.Generic, "the client sees a Generic chest's kind");

        // Each drop pays what it says. Vectors: half a Vector chest's, as a ring of the player's own pickups.
        clear();
        var me = g.Players[1]; var ally = g.Players[2];
        var box = g.AddProp(PropKind.Chest, at); box.Chest = ChestKind.Generic;
        Func<Player, GenericDrop, bool> drop = (p, d) => (bool)give.Invoke(g, new object[] { box, p, 0, 1, d });
        Check(drop(me, GenericDrop.Vectors) && g.Coins.Values.Where(q => q.Owner == me.Id).Sum(q => q.Value) == g.GenericVectors && !g.Coins.Values.Any(q => q.Owner == ally.Id),
            "Vectors: " + g.GenericVectors + " vectors of the player's own, nobody else's");
        clear(); box = g.AddProp(PropKind.Chest, at); box.Chest = ChestKind.Generic;
        Check(drop(me, GenericDrop.Gadget) && g.Gadgets.Values.Count(q => q.Owner == me.Id) == 1, "Gadget: a gadget of the player's own on the floor");
        foreach (var d in new[] { GenericDrop.CommonCard, GenericDrop.RareCard, GenericDrop.VeryRareCard })
        {
            g.Loots.Clear();
            var want = d == GenericDrop.CommonCard ? new[] { Rarity.Common, Rarity.Uncommon } : d == GenericDrop.RareCard ? new[] { Rarity.Rare } : new[] { Rarity.VeryRare };
            Check(drop(me, d) && g.Loots.Values.Count(l => l.Owner == me.Id && l.Kind == LootKind.Upgrade && want.Contains(Upgrades.All[l.Upgrade].Rarity)) == 1, d + ": a card of that rarity to take or discard");
        }
        g.Loots.Clear();
        Check(drop(me, GenericDrop.Piece) && g.Loots.Values.Count(l => l.Owner == me.Id && l.Kind == LootKind.Card) == 1, "Piece: a piece card to take or discard");
        g.Loots.Clear();
        Check(drop(me, GenericDrop.Buildable) && g.Loots.Values.Count(l => l.Owner == me.Id && l.Kind == LootKind.Build) == 1, "Buildable: a build to take or discard");

        // A relic: taking it fills the slot, past the client too.
        g.Loots.Clear();
        me.Relic = RelicId.None;
        Check(drop(me, GenericDrop.Relic), "Relic: a relic to take or discard");
        var rl = g.Loots.Values.FirstOrDefault(l => l.Owner == me.Id && l.Kind == LootKind.Relic);
        Check(rl != null && rl.Item >= 0 && rl.Item < Relics.Count, "the relic item names a real relic");
        if (rl != null)
        {
            Run(s, dt, 0.4f, null, noPicks);
            Check(cg.Loots.Values.Any(l => l.Id == rl.Id && l.Kind == LootKind.Relic && l.Item == rl.Item), "the client gets the relic item with its kind");
            me.Pos = rl.Pos;
            hostLoot.Invoke(g, new object[] { me.Id, rl.Id, true });
            Check(me.Relic == (RelicId)rl.Item && !g.Loots.ContainsKey(rl.Id), "taking it fills the relic slot");
            g.Loots.Clear();
            for (int i = 0; i < 20; i++) { drop(me, GenericDrop.Relic); }
            Check(g.Loots.Values.All(l => l.Item != (int)me.Relic), "a relic roll never offers the relic you hold");
        }
        me.Relic = RelicId.None;

        // A room kit: taking it adds a team kit; none while the team's kits are full (the vectors instead, via the opening).
        Expansion.RoomKitsOn = true;  // (retired: RoomKits.cs)
        g.Loots.Clear(); g.RoomTokens.Clear();
        Check(drop(me, GenericDrop.RoomKit), "RoomKit: a room kit to take or discard");
        var kl = g.Loots.Values.FirstOrDefault(l => l.Owner == me.Id && l.Kind == LootKind.Kit);
        if (kl != null)
        {
            me.Pos = kl.Pos;
            hostLoot.Invoke(g, new object[] { me.Id, kl.Id, true });
            Check(g.RoomTokens.Count == 1 && g.RoomTokens[0].Name == Game.KitOf(kl.Item).Name, "taking it gives the team that kit (" + Game.KitOf(kl.Item).Name + ")");
        }
        while (g.RoomTokens.Count < Expansion.MaxTokens) g.RoomTokens.Add(new RoomToken { Kind = RoomKind.Shop });
        g.Loots.Clear();
        Check(!drop(me, GenericDrop.RoomKit) && g.Loots.Count == 0, "no room kit while the team's kits are full");
        g.RoomTokens.Clear();
        Expansion.RoomKitsOn = false;

        // Outside a Grid run a piece or kit can't be had: the vectors instead.
        foreach (var gg in new[] { g, cg }) gg.Diff.Set(DiffKnob.ArenaExpanding, 0f);
        g.Loots.Clear();
        Check(!drop(me, GenericDrop.Piece) && !drop(me, GenericDrop.RoomKit) && g.Loots.Count == 0, "no piece or room kit outside an Expanding run (the opening gives vectors instead)");
        host.Leave(""); client.Leave("");
    }
}
