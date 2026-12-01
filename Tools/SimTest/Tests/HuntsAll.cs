using System;
using System.Linq;
using System.Reflection;
using Arena;

// Every boss's Boss Hunt (Hunts.cs): one per boss in the Campaign's order, each with its unlock and its faction's miniboss,
// and every boss fought at the hunt's strength (Game.HuntBossHp: Quick Play's rule), so no starting build is needed.
static partial class Program
{
    static void HuntsAllTest(float dt)
    {
        // One hunt per boss, in the Campaign's order, each opened by beating its boss in a run (and only by that).
        Check(Hunts.All.Length == Game.BossCycle.Length && Hunts.All.Select(h => h.Boss).SequenceEqual(Game.BossCycle),
            "every boss has a Boss Hunt, listed in the Campaign's order");
        int unlockBad = 0;
        foreach (var h in Hunts.All)
        {
            var u = Unlocks.Get(h.UnlockId);
            var p = new Profile();
            if (u == null || u.Name != h.Name || Hunts.Available(h, p)) unlockBad++;
            p.BossBeaten(h.Boss, h.HomeWave);
            if (!Hunts.Available(h, p) || !u.Earned(p) || Hunts.All.Count(o => Hunts.Available(o, p)) != 1) unlockBad++;
        }
        Check(unlockBad == 0 && Hunts.All.Select(h => h.UnlockId).Distinct().Count() == Hunts.All.Length,
            "each hunt has its own unlock: locked on a fresh profile, opened by beating its boss in a run, and only that one (" + unlockBad + " bad)");
        Check(Unlocks.Get("hunt-warden").Desc == "Beat the Warden in a run: hunt it any time from the lobby's Boss Hunt"
            && Unlocks.Get("hunt-twin-reapers").Desc.StartsWith("Beat the Twin Reapers in a run: hunt them"),
            "the unlocks read: Beat the Warden / the Twin Reapers in a run");

        // The miniboss (the long hunt's step 10): each faction's own enemy, never a boss.
        int miniBad = 0;
        foreach (var h in Hunts.All)
        {
            var f = Approaches.For(h.Boss);
            if (f == null || Defs.Get(h.Miniboss).IsBoss || !f.Members.Any(m => m.Type == h.Miniboss)) miniBad++;
        }
        Check(miniBad == 0 && Hunts.Get(EnemyType.Warden).Miniboss == EnemyType.RiotShield,
            "each hunt's miniboss is one of its own faction's enemies (the Warden's is still the Riot Shield) (" + miniBad + " bad)");

        // Health: every boss at the hunt's strength (Quick Play's rule at strength wave 10), the same for the short and long hunt
        // (with no players here; the played hunts below check it's far below a late boss's Campaign health).
        var campaign = new Game(new Session());
        var shortHunt = new Game(new Session()) { HuntLength = Hunts.Length };
        var longHunt = new Game(new Session()) { HuntLength = Hunts.LongLength };
        int hpBad = 0;
        foreach (var h in Hunts.All)
        {
            shortHunt.Hunt = longHunt.Hunt = h;
            float s = shortHunt.HuntBossHp(h.Boss), l = longHunt.HuntBossHp(h.Boss), q = campaign.QuickBossHp(h.Boss, Hunts.Length) * Hunts.BossHpShare;
            float home = campaign.SpawnHp(h.Boss, h.HomeWave);
            Console.WriteLine("  {0,-18} home wave {1,2}: hunt boss {2,6:0} hp (Campaign at its wave {3,6:0})  miniboss {4}", h.Name, h.HomeWave, s, home, h.Miniboss);
            if (Math.Abs(s - q) > 1f || Math.Abs(l - q) > 1f) hpBad++;
            if (Math.Abs(longHunt.SpawnHp(h.Boss, h.HomeWave, true) - home) > 1f) hpBad++;  // (its own wave isn't halved as a long hunt's steps are)
        }
        Check(hpBad == 0, "every hunt boss's health is Quick Play's rule (85% of it) at the hunt's strength, short or long (" + hpBad + " bad)");

        // Played: the late bosses' long map hunts start for everyone; the boss and the miniboss spawn as they should.
        foreach (var boss in new[] { EnemyType.Lich, EnemyType.Eclipse })
        {
            var h = Hunts.Get(boss);
            int port = nextPort++;
            var host = new Session();
            host.Game.ProfileOverride = new Profile();
            host.Game.ProfileOverride.BossBeaten(boss, h.HomeWave);
            host.Host(port, "Host", Role.Tank);
            var client = new Session();
            client.Game.ProfileOverride = new Profile();
            client.Join("127.0.0.1", port, "Friend", Role.Dps);
            WaitForLobby(host, client);
            host.SetMode(GameMode.Hunt);
            host.SetHuntBoss(boss);
            host.SetHuntMapMode(true);
            host.SetHuntLong(true);
            PollBoth(host, client);
            Check(client.HuntBoss == boss && host.LobbyHunt == h, "the " + h.Name + " can be picked once its boss is beaten, and the friend's lobby shows it");
            client.RequestReady(true); host.RequestReady(true); PollBoth(host, client);
            host.StartMatch();
            WaitForGame(host, client, dt);
            var g = host.Game;
            Check(g.Hunt == h && client.Game.Hunt != null && client.Game.Hunt.Boss == boss && g.HuntLength == Hunts.LongLength && g.BossAt(Hunts.LongLength) == boss,
                "the " + h.Name + " starts on both games, its boss at step 20");

            var flags = BindingFlags.NonPublic | BindingFlags.Instance;
            var spawn = typeof(Game).GetMethod("SpawnEnemy", flags, null, new[] { typeof(EnemyType) }, null);
            g.Wave = Hunts.LongLength;
            spawn.Invoke(g, new object[] { boss });
            var e = Find(host, boss);
            float want = g.HuntBossHp(boss) * (e == null ? 1f : e.PowerScale);
            Check(e != null && Math.Abs(e.MaxHp - want) < want * 0.01f && e.MaxHp < campaign.SpawnHp(boss, h.HomeWave) * 0.6f,
                "the " + h.Name + "'s boss spawns with the hunt's health, not its Campaign health (" + (e == null ? 0f : e.MaxHp) + " vs " + want + ")");
            foreach (var x in g.Enemies.Values.ToList()) g.Enemies.Remove(x.Id);

            g.Wave = Hunts.LongLength / 2;
            typeof(Game).GetField("huntMiniBossDue", flags).SetValue(g, true);
            spawn.Invoke(g, new object[] { h.Miniboss });
            var m = Find(host, h.Miniboss);
            Check(m != null && m.Elite && m.MaxHp >= g.SpawnHp(h.Miniboss, g.Wave) * 2.5f * Game.HuntMiniBossHp * 0.99f && m.Radius > Defs.Get(h.Miniboss).Radius * Game.HuntMiniBossSize,
                "the " + h.Name + "'s miniboss is a huge elite " + Defs.Get(h.Miniboss).Name);
            host.Leave(""); client.Leave("");
        }
    }
}
