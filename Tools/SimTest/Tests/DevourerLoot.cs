using System.Linq;
using System;
using System.Collections.Generic;
using Arena;

// The Devourer's legendaries: Tunnel Worm, Swallow and Jaws (DevourerLoot.cs, LateLoot.cs).
static partial class Program
{
    static void DevourerLootTest(float dt)
    {
        var flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
        var spawn = typeof(Game).GetMethod("SpawnEnemyAt", flags);
        var hurt = typeof(Game).GetMethod("HurtEnemy", flags);
        var shoot = typeof(Game).GetMethod("SpawnBullet", flags);
        var queueField = typeof(Game).GetField("spawnQueue", flags);
        Func<string, int> U = name => Array.FindIndex(Upgrades.All, u => u.Name == name);

        var own = Enumerable.Range(0, Upgrades.All.Length).Where(i => Upgrades.All[i].Boss == EnemyType.Devourer).Select(i => Upgrades.All[i].Name).ToArray();
        var offer = Upgrades.LegendaryOffer(new Random(3), EnemyType.Devourer, new OfferCtx(Role.Dps, AbilityId.PoisonDart, new List<int>())).Select(i => Upgrades.All[i].Name).ToArray();
        Console.WriteLine("  the Devourer's legendaries: {0}; its offer: {1}", string.Join(", ", own), string.Join(", ", offer));
        Check(own.Length == 3 && own.Contains("Tunnel Worm") && own.Contains("Swallow") && own.Contains("Jaws")
            && Upgrades.All[U("Swallow")].Grants == AbilityId.Swallow && offer.All(own.Contains),
            "the Devourer offers its own three: Tunnel Worm, Swallow and Jaws");

        var s = StartScripted(dt, 3, 0);
        var g = s[0].Game;
        g.Bot = s[1].Game.Bot = false;
        Run(s, dt, 6, () => g.State == MatchState.Fighting);
        var hp = g.Players[2];
        var cp = s[1].Game.Players[2];
        g.DevSetGod(1, true); g.DevSetGod(2, true);
        var keep = new HashSet<Enemy>();
        var pins = new Dictionary<Enemy, V2>();
        Action clear = () => { ((List<EnemyType>)queueField.GetValue(g)).Clear(); ClearSquads(g); foreach (var e in g.Enemies.Values) if (!keep.Contains(e)) e.Hp = 0f; };
        Func<V2, Enemy> dummy = at => { var e = (Enemy)spawn.Invoke(g, new object[] { EnemyType.Brute, at, 0f, 0, false }); e.Hp = e.MaxHp = 1e6f; e.SpawnT = 0f; keep.Add(e); pins[e] = at; return e; };
        V2 home = new V2(500f, 450f);
        bool pin = true;
        Action<PlayerInput> step = input =>
        {
            clear();
            foreach (var e in keep) { e.FireT = 9f; e.Speed = 0f; e.FrozenT = 0f; if (pins.ContainsKey(e)) e.Pos = pins[e]; }
            g.State = MatchState.Fighting;
            if (pin) hp.Pos = home;
            s[0].Poll(); g.FixedStep(dt, new PlayerInput { AimAt = new V2(800f, 100f) }); g.Update(dt);
            s[1].Poll(); s[1].Game.FixedStep(dt, input); s[1].Game.Update(dt);
        };
        Action<float> drive = secs => { for (int f = 0; f < secs * 60; f++) { step(new PlayerInput { AimAt = home + new V2(100f, 0f) }); if (f % 2 == 0) Nap(1); } };
        Action reset = () => { foreach (var e in keep) e.Hp = 0f; keep.Clear(); pins.Clear(); drive(0.1f); };
        cp.Pos = cp.Disp = hp.Pos = home;
        drive(0.3f);

        // Tunnel Worm: it burrows to the nearest enemy and bursts up under it (45), seen surfacing on your own game.
        g.GrantUpgrade(2, U("Tunnel Worm"));
        var under = dummy(home + new V2(220f, 40f));
        float upSeen = 0f;
        for (int f = 0; f < 60 * 3; f++) { step(new PlayerInput { AimAt = home + new V2(100f, 0f) }); upSeen = Math.Max(upSeen, s[1].Game.Minions.Values.Where(m => m.Owner == 2 && m.Kind == MinionKind.TunnelWorm).Select(m => m.Wind).DefaultIfEmpty(0f).Max()); if (f % 2 == 0) Nap(1); }
        float burst = under.MaxHp - under.Hp, each = Game.WormBurst * hp.Stats.DmgMult;
        Console.WriteLine("  tunnel worm: the enemy took {0:0.0} in 3 s ({1:0.0} a burst); surfacing seen on their game: {2:0.00}", burst, each, upSeen);
        Check(Math.Abs(burst - each) < 1f && upSeen > 0.5f, "Tunnel Worm: it tunnels to an enemy and bursts up under it (45), every 4 s");
        foreach (var m in g.Minions.Values.Where(m => m.Kind == MinionKind.TunnelWorm).ToList()) g.Minions.Remove(m.Id);
        hp.Taken.Remove(U("Tunnel Worm"));
        g.GrantUpgrade(2, U("Vitality"));
        reset();

        // Swallow: on a free key; it eats the enemy bullets in the cone ahead and spits one bile ball (12 a bullet).
        g.GrantUpgrade(2, U("Swallow"));
        drive(0.3f);
        int slot = Array.FindIndex(hp.Slots, k => k.Id == AbilityId.Swallow);
        Check(slot >= 1 && slot <= 3 && cp.Slots[slot].Id == AbilityId.Swallow, "Swallow goes on a 2nd, 3rd or 4th key");
        var target = dummy(home + new V2(320f, 0f));
        var shots = new List<Bullet>();
        for (int i = 0; i < 5; i++)
            shots.Add((Bullet)shoot.Invoke(g, new object[] { Defs.SmallShot, home + new V2(110f + 15f * i, -20f + 10f * i), new V2(0f, 0f), 0f, 5f, 5f, 0, false, 0f }));
        var behind = (Bullet)shoot.Invoke(g, new object[] { Defs.SmallShot, home + new V2(-120f, 0f), new V2(0f, 0f), 0f, 5f, 5f, 0, false, 0f });
        step(new PlayerInput { AbilityQ = slot == 1, AbilityE = slot == 2, AbilityShift = slot == 3, AimAt = home + new V2(100f, 0f) });
        bool cone = false;
        for (int f = 0; f < 30; f++) { step(new PlayerInput { AimAt = home + new V2(100f, 0f) }); cone |= s[1].Game.Zones.Values.Any(z => z.Kind == ZoneKind.SwallowCone); }
        int eaten = shots.Count(b => !g.Bullets.ContainsKey(b.Id));
        bool spared = g.Bullets.ContainsKey(behind.Id);
        drive(1.5f);
        float spat = target.MaxHp - target.Hp, want = Math.Max(Game.InhaleCardMin, 5 * Game.InhaleCardPer) * hp.Stats.DmgMult;
        Console.WriteLine("  swallow: the cone seen on their game {0}; ate {1} of 5 bullets ahead, the one behind kept {2}; the bile ball hit for {3:0.0} (want {4:0.0})", cone, eaten, spared, spat, want);
        Check(cone && eaten == 5 && spared && Math.Abs(spat - want) < 1f, "Swallow: it eats the bullets in the cone ahead and spits them back as one bile ball (12 each)");
        hp.Taken.Remove(U("Swallow"));
        reset();

        // Jaws: every 5th hit on one enemy snaps for 60; a small enemy is eaten whole and heals you 5.
        g.GrantUpgrade(2, U("Jaws"));
        drive(0.2f);
        var big = dummy(home + new V2(200f, 0f));
        for (int i = 0; i < 5; i++) hurt.Invoke(g, new object[] { big, 1f, 2 });
        drive(0.1f);
        float snapped = big.MaxHp - big.Hp - 5f;
        var small = (Enemy)spawn.Invoke(g, new object[] { EnemyType.Grunt, home + new V2(-200f, 0f), 0f, 0, false });
        small.SpawnT = 0f; small.Hp = small.MaxHp = 100f; keep.Add(small);
        g.DevSetGod(2, false);
        hp.Hp = hp.MaxHp * 0.5f;
        float before = hp.Hp;
        for (int i = 0; i < 5; i++) hurt.Invoke(g, new object[] { small, 1f, 2 });
        drive(0.1f);
        float healed = hp.Hp - before;
        g.DevSetGod(2, true);
        Console.WriteLine("  jaws: the 5th hit on a big enemy snapped for {0:0.0}; a small one was eaten whole {1}, healing {2:0.0}", snapped, small.Hp <= 0f || !g.Enemies.ContainsKey(small.Id), healed);
        Check(Math.Abs(snapped - Game.JawsDamage * hp.Stats.DmgMult) < 1f && (small.Hp <= 0f || !g.Enemies.ContainsKey(small.Id)) && healed >= Game.JawsHeal - 0.1f,  // (plus whatever else a kill heals: regen, the class)
            "Jaws: every 5th hit on an enemy snaps its jaws (60); small enemies are eaten whole, healing you 5");

        foreach (var x in s) x.Leave("");
    }
}
