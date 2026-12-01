using System;
using System.Linq;
using System.Reflection;
using Arena;

// Every boss's second perk (BossPerks2.cs, Perks.cs): unlocked by winning its hunt on Hard or Nightmare, and each effect.
static partial class Program
{
    static void BossPerks2Test(float dt)
    {
        var flags = BindingFlags.NonPublic | BindingFlags.Instance;
        var stat = BindingFlags.NonPublic | BindingFlags.Static;

        // Two perks per boss: the first from a hunt win, the second from a win on Hard or Nightmare.
        Check(Game.BossCycle.All(bb => Perks.All.Count(d => d.Boss == bb) == 2 && Perks.All.Count(d => d.Boss == bb && d.Second) == 1), "every boss has two perks, one of them its second");
        int bad = 0;
        foreach (var d in Perks.All.Where(d => d.Second && d.Boss != EnemyType.Warden))
        {
            var p = new Profile();
            p.BossBeaten(d.Boss, 5);
            p.HuntEnded(d.Boss, true, 300f);
            if (Perks.Unlocked(p, d.Id) || !d.UnlockText.EndsWith(" Hunt on Hard or Nightmare")) bad++;
            p.HuntEnded(d.Boss, true, 300f, true);
            if (!Perks.Unlocked(p, d.Id)) bad++;
        }
        Check(bad == 0, "a second perk stays locked after a Normal win and opens with a win on Hard or Nightmare (" + bad + " bad)");
        var two = new Profile { DevAllUnlocked = true };
        Check(Perks.Equip(two, PerkId.Landslide) && Perks.Equip(two, PerkId.Stoneset) && two.PerkNames.SequenceEqual(new[] { "Stoneset" }), "one perk per boss: Stoneset takes Landslide's slot");

        // Plain rules.
        Func<string, MethodInfo> st = n => typeof(Game).GetMethod(n, stat);
        var bare = new Player();
        var escape = new Player { Perks = new[] { PerkId.EscapeVelocity } };
        Check(Math.Abs((float)st("DodgeDistFor").Invoke(null, new object[] { escape }) - Game.DodgeDist * 1.25f) < 0.01f && (float)st("DodgeDistFor").Invoke(null, new object[] { bare }) == Game.DodgeDist,
            "Escape Velocity: dodges go 25% farther");
        var course = new Player { Perks = new[] { PerkId.SecondCourse }, MaxHp = 100f, Hp = 90f };
        st("SecondCourseOverflow").Invoke(null, new object[] { course, 30f, 90f });
        Check(Math.Abs(course.OverHp - 20f) < 0.01f && !(bool)st("SecondCourseRoom").Invoke(null, new object[] { course }), "Second Course: an orb's overflow becomes overhealth, capped at 20% of max");
        course.OverHp = 5f;
        Check((bool)st("SecondCourseRoom").Invoke(null, new object[] { course }) && !(bool)st("SecondCourseRoom").Invoke(null, new object[] { bare }), "and orbs still come to you at full health while there's room");

        // In a real game.
        int port = nextPort++;
        var host = new Session { StartWave = 3 };
        var prof = host.Game.ProfileOverride = new Profile { DevAllUnlocked = true };
        Perks.Equip(prof, PerkId.HiveSwarm); Perks.Equip(prof, PerkId.Flourish); Perks.Equip(prof, PerkId.StaticCharge);
        host.Host(port, "Host", Role.Tank, 0);
        var client = new Session();
        var cprof = client.Game.ProfileOverride = new Profile { DevAllUnlocked = true };
        Perks.Equip(cprof, PerkId.Reaping); Perks.Equip(cprof, PerkId.SoulTithe); Perks.Equip(cprof, PerkId.Landslide);
        client.Join("127.0.0.1", port, "Friend", Role.Dps, 0);
        var s = new[] { host, client };
        WaitForLobby(host, client);
        PollBoth(host, client, 50);
        client.RequestReady(true); host.RequestReady(true);
        PollBoth(host, client, 50);
        host.StartMatch();
        WaitForGame(host, client, dt);
        var g = host.Game;
        Run(s, dt, 6, () => g.State == MatchState.Fighting);
        Run(s, dt, 2f);
        var me = g.Players[1];
        var ally = g.Players[2];
        Check(g.Minions.Values.Count(m => m.Owner == me.Id && m.Kind == MinionKind.HiveDrone) == 1 && !g.Minions.Values.Any(m => m.Owner == ally.Id && m.Kind == MinionKind.HiveDrone),
            "Hive Swarm: one Hive Drone flies with its holder");

        var spawn = typeof(Game).GetMethod("SpawnEnemyAt", flags);
        var hurt = typeof(Game).GetMethod("HurtEnemy", flags);
        foreach (var e in g.Enemies.Values.ToList()) g.Enemies.Remove(e.Id);
        g.Bullets.Clear();
        Func<V2, Enemy> foe = at => { var e = (Enemy)spawn.Invoke(g, new object[] { EnemyType.Brute, at, 0f, 0, false }); e.SpawnT = 0f; e.MaxHp = e.Hp = 1000f; return e; };

        // Flourish: the third hit in a string does +50%; a pause starts the string over.
        var flourish = typeof(Game).GetMethod("FlourishMult", flags);
        me.FlourishN = 0;
        var mults = Enumerable.Range(0, 3).Select(_ => (float)flourish.Invoke(g, new object[] { me })).ToArray();
        me.FlourishAt = g.RunTime - 3f;
        me.FlourishN = 2;
        float afterPause = (float)flourish.Invoke(g, new object[] { me });
        Check(mults[0] == 1f && mults[1] == 1f && Math.Abs(mults[2] - 1.5f) < 0.001f && afterPause == 1f, "Flourish: every third hit in a string does 50% more; a 2 s pause starts it over");

        // Static Charge: rested, the next hit arcs to the two nearest enemies for half; then it needs another rest.
        var a = foe(new V2(600f, 450f));
        var b = foe(new V2(680f, 450f));
        var c = foe(new V2(600f, 530f));
        var far = foe(new V2(1100f, 450f));
        me.FlourishN = 0; me.FlourishAt = g.RunTime - 5f;
        me.StaticIdleT = 2f;
        hurt.Invoke(g, new object[] { a, 100f, me.Id });
        float bLost = 1000f - b.Hp, cLost = 1000f - c.Hp, farLost = 1000f - far.Hp;
        Check(bLost > 0f && cLost > 0f && farLost == 0f && Math.Abs(bLost - (1000f - a.Hp) * 0.5f) < 1f && me.StaticIdleT == 0f,
            "Static Charge: a rested hit arcs to the 2 nearest enemies for half its damage (" + bLost + ", " + cLost + ")");
        float bBefore = b.Hp;
        hurt.Invoke(g, new object[] { a, 100f, me.Id });
        Check(b.Hp == bBefore, "and the next hit doesn't, until you rest again");

        // Reaping: a finishing blow on an enemy below 15% takes 0.5 s off the 1st ability's cooldown.
        var slot = ally.Slots[0];
        var friendSlot = client.Game.Me.Slots[0];
        slot.Charges = 0; slot.Timer = 5f;
        friendSlot.Charges = 0; friendSlot.Timer = 5f;  // (the friend's own game runs its cooldowns)
        a.Hp = 100f;  // 10% of its health
        hurt.Invoke(g, new object[] { a, 500f, ally.Id });
        Check(Math.Abs(slot.Timer - 4.5f) < 0.01f, "Reaping: a finishing blow on an enemy below 15% takes 0.5 s off the 1st ability's cooldown");
        PollBoth(host, client, 5);
        Console.WriteLine("  Reaping on the friend's own game: {0:0.00} s", friendSlot.Timer);
        Check(friendSlot.Timer < 4.6f, "and the friend's own game takes it off too (SendSlot)");
        slot.Timer = 5f;
        b.Hp = 900f;
        hurt.Invoke(g, new object[] { b, 950f, ally.Id });
        Check(slot.Timer == 5f, "but not a kill on a healthy enemy");

        // Soul Tithe: a boss beaten gives its holder a reroll.
        int rerollsAlly = ally.Rerolls, rerollsMe = me.Rerolls;
        typeof(Game).GetMethod("SoulTitheBoss", flags).Invoke(g, null);
        Check(ally.Rerolls == rerollsAlly + 1 && me.Rerolls == rerollsMe, "Soul Tithe: each boss beaten gives its holder one more reroll");

        // Landslide: a dodge shoves the regular enemies near where it started.
        foreach (var e in g.Enemies.Values.ToList()) g.Enemies.Remove(e.Id);
        var near = foe(ally.Pos + new V2(50f, 0f));
        var away = foe(ally.Pos + new V2(300f, 0f));
        V2 nearAt = near.Pos, awayAt = away.Pos;
        typeof(Game).GetMethod("LandslideDodge", flags).Invoke(g, new object[] { ally, ally.Pos });
        SettleKnocks(g);
        Check((near.Pos - nearAt).Length > 60f && (away.Pos - awayAt).Length < 0.01f, "Landslide: a dodge shoves enemies within 90 px about 70 px away");

        // Afterglow: cooldowns run at the usual speed with no boss guarding itself.
        var glow = new Player { Perks = new[] { PerkId.Afterglow } };
        Check((float)typeof(Game).GetMethod("AfterglowRate", flags).Invoke(g, new object[] { glow }) == 1f, "Afterglow: no boss break, cooldowns at the usual speed");
        host.Leave(""); client.Leave("");
    }
}
