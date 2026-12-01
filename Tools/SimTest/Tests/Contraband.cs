using System.Linq;
using System;
using System.Collections.Generic;
using Arena;

// Contraband (Contraband.cs, Docs/Contraband.md): rare-or-better chest items for its holder (no wave chest since Dec 1).
static partial class Program
{
    static void ContrabandTest(float dt)
    {
        var flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
        var waveProps = typeof(Game).GetMethod("WaveProps", flags);
        var rollLoot = typeof(Game).GetMethod("RollChestLoot", flags);
        var rollGeneric = typeof(Game).GetMethod("RollGenericDrop", flags);

        int port = nextPort++;
        var host = new Session { AutoStart = 2, StartWave = 3 };
        host.Host(port, "Host", Role.Tank, 0);
        var client = new Session();
        client.Join("127.0.0.1", port, "Friend", Role.Dps, 0);
        var s = new[] { host, client };
        WaitForGame(host, client, dt);
        var g = host.Game;
        Run(s, dt, 6, () => g.State == MatchState.Fighting);
        var me = g.Players[1];
        var ally = g.Players[2];
        me.Perks = Perks.Empty; ally.Perks = Perks.Empty;
        g.PropsOn = true;  // (the simulation tests leave props off)

        // No wave chests any more (owner Dec 1): not even Contraband's after a boss. Loot comes from the rooms' chests.
        ally.Perks = new[] { PerkId.Contraband };
        int waveChests = 0;
        foreach (int wave in new[] { 6, 7, 11, 21 })
        {
            g.Wave = wave; g.BossSlot = false;
            for (int i = 0; i < 30; i++)
            {
                foreach (var key in g.Props.Keys.ToList()) g.Props.Remove(key);
                waveProps.Invoke(g, null);
                if (g.Props.Values.Any(p => p.Kind == PropKind.Chest)) waveChests++;
            }
        }
        foreach (var key in g.Props.Keys.ToList()) g.Props.Remove(key);
        Check(waveChests == 0, "no chest comes with a wave, Contraband or not (" + waveChests + " in 120 tries)");
        ally.Perks = Perks.Empty;

        // Items: never uncommon for the holder; the rest of the party still rolls normally.
        Func<Player, int> uncommons = pl =>
        {
            int n = 0;
            for (int i = 0; i < 400; i++)
            {
                int u = (int)rollLoot.Invoke(g, new object[] { pl });
                if (u >= 0 && Upgrades.All[u].Rarity == Rarity.Uncommon) n++;
            }
            return n;
        };
        me.Perks = new[] { PerkId.Contraband };
        int holder = uncommons(me), other = uncommons(ally);
        Console.WriteLine("  uncommon chest items in 400 rolls: holder {0}, teammate {1}", holder, other);
        Check(holder == 0, "the holder's chest items are never uncommon");
        Check(other > 0, "a teammate without it still rolls uncommon items");

        // A Generic chest: the holder's roll never lands on a common or uncommon card (that slot turns rare); a teammate's still does.
        int holderPlain = 0, holderRare = 0, otherPlain = 0;
        for (int i = 0; i < 2000; i++)
        {
            var d = (GenericDrop)rollGeneric.Invoke(g, new object[] { me });
            if (d == GenericDrop.CommonCard) holderPlain++;
            if (d == GenericDrop.RareCard) holderRare++;
            if ((GenericDrop)rollGeneric.Invoke(g, new object[] { ally }) == GenericDrop.CommonCard) otherPlain++;
        }
        Console.WriteLine("  Generic chest rolls in 2000: holder plain cards {0}, rare cards {1}; teammate plain cards {2}", holderPlain, holderRare, otherPlain);
        Check(holderPlain == 0 && holderRare > 300 && otherPlain > 300, "Contraband: the holder's Generic chest card rolls are rare or better; a teammate rolls plain cards as usual");
        host.Leave(""); client.Leave("");
    }
}
