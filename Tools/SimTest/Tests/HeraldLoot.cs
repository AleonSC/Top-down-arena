using System.Linq;
using System;
using System.Collections.Generic;
using Arena;

// The Storm Herald's legendaries: Storm Orb, Rod Cage and Calm Eye (HeraldLoot.cs, LateLoot.cs).
static partial class Program
{
    static void HeraldLootTest(float dt)
    {
        var flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
        var spawn = typeof(Game).GetMethod("SpawnEnemyAt", flags);
        var queueField = typeof(Game).GetField("spawnQueue", flags);
        Func<string, int> U = name => Array.FindIndex(Upgrades.All, u => u.Name == name);

        var own = Enumerable.Range(0, Upgrades.All.Length).Where(i => Upgrades.All[i].Boss == EnemyType.StormHerald).Select(i => Upgrades.All[i].Name).ToArray();
        var offer = Upgrades.LegendaryOffer(new Random(3), EnemyType.StormHerald, new OfferCtx(Role.Dps, AbilityId.PoisonDart, new List<int>())).Select(i => Upgrades.All[i].Name).ToArray();
        Console.WriteLine("  the Storm Herald's legendaries: {0}; its offer: {1}", string.Join(", ", own), string.Join(", ", offer));
        Check(own.Length == 3 && own.Contains("Storm Orb") && own.Contains("Rod Cage") && own.Contains("Calm Eye")
            && Upgrades.All[U("Rod Cage")].Grants == AbilityId.RodCage && offer.All(own.Contains),
            "the Storm Herald offers its own three: Storm Orb, Rod Cage and Calm Eye");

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

        var shoot = typeof(Game).GetMethod("SpawnBullet", flags);

        // Storm Orb: it drifts to the crowd near you and zaps (14 every 0.5 s); a shot of yours through it arcs to the
        // nearest enemies (10 each).
        g.GrantUpgrade(2, U("Storm Orb"));
        var crowd = dummy(home + new V2(170f, 0f));
        var aside = dummy(home + new V2(170f, 150f));
        drive(2.5f);
        var orb = g.Minions.Values.FirstOrDefault(m => m.Owner == 2 && m.Kind == MinionKind.StormOrb);
        bool clientOrb = s[1].Game.Minions.Values.Any(m => m.Owner == 2 && m.Kind == MinionKind.StormOrb);
        float zapped = crowd.MaxHp - crowd.Hp, zap = Game.OrbZap * hp.Stats.DmgMult;
        float asideBefore = aside.MaxHp - aside.Hp;
        if (orb != null) shoot.Invoke(g, new object[] { Defs.MinionShot, orb.Pos, new V2(0f, 0f), 0f, 1f, 5f, 2, false, 0f });
        drive(0.1f);
        float arced = aside.MaxHp - aside.Hp - asideBefore;
        Console.WriteLine("  storm orb: {0} px from the crowd (their game sees it {1}); the crowd took {2:0.0} ({3:0.0} a zap); a shot through it arced {4:0.0} to the one aside",
            orb != null ? orb.Pos.DistanceTo(crowd.Pos) : -1f, clientOrb, zapped, zap, arced);
        Check(orb != null && orb.Pos.DistanceTo(crowd.Pos) < Game.OrbZapReach && clientOrb && zapped >= zap * 2f && Math.Abs(arced - Game.OrbArc * hp.Stats.DmgMult) < 0.5f && asideBefore == 0f,
            "Storm Orb: it drifts to the crowd and zaps it, and your shots through it arc to the enemies near");
        foreach (var m in g.Minions.Values.Where(m => m.Kind == MinionKind.StormOrb).ToList()) g.Minions.Remove(m.Id);
        hp.Taken.Remove(U("Storm Orb"));
        g.GrantUpgrade(2, U("Vitality"));
        reset();

        // Rod Cage: three charges; two rods 200 px apart fence the enemy between them (25 every 0.4 s).
        g.GrantUpgrade(2, U("Rod Cage"));
        drive(0.3f);
        int slot = Array.FindIndex(hp.Slots, k => k.Id == AbilityId.RodCage);
        Check(slot >= 1 && slot <= 3 && cp.Slots[slot].Id == AbilityId.RodCage && cp.Slots[slot].MaxCharges == 3, "Rod Cage goes on a 2nd, 3rd or 4th key, with three charges");
        var caught = dummy(home + new V2(200f, 0f));
        foreach (var at in new[] { home + new V2(200f, -100f), home + new V2(200f, 100f) })
        {
            step(new PlayerInput { AbilityQ = slot == 1, AbilityE = slot == 2, AbilityShift = slot == 3, AimAt = at });
            drive(0.1f);
        }
        int rods = g.Zones.Values.Count(z => z.Kind == ZoneKind.LightningRod), clientRods = s[1].Game.Zones.Values.Count(z => z.Kind == ZoneKind.LightningRod);
        drive(2f);
        float fenced = caught.MaxHp - caught.Hp, fence = Game.FenceDamage * hp.Stats.DmgMult;
        Console.WriteLine("  rod cage: {0} rods (their game sees {1}); the enemy between them took {2:0.0} in 2 s ({3:0.0} a shock)", rods, clientRods, fenced, fence);
        Check(rods == 2 && clientRods == 2 && fenced >= fence * 4f && Math.Abs(fenced / fence - Math.Round(fenced / fence)) < 0.01f,
            "Rod Cage: your rods arc to each other, shocking what's between them");
        hp.Taken.Remove(U("Rod Cage"));
        reset();
        foreach (var z in g.Zones.Values.Where(z => z.Kind == ZoneKind.LightningRod).ToList()) z.T = 0f;

        // Calm Eye: stand still 1 s and the eye settles (seen on your game); strikes every 0.5 s within 260 px; moving breaks it.
        g.GrantUpgrade(2, U("Calm Eye"));
        var near = dummy(home + new V2(-180f, 60f));
        drive(0.6f);
        bool early = g.Zones.Values.Any(z => z.Kind == ZoneKind.CalmEye);
        drive(2.4f);
        bool eye = g.Zones.Values.Any(z => z.Kind == ZoneKind.CalmEye), clientEye = s[1].Game.Zones.Values.Any(z => z.Kind == ZoneKind.CalmEye);
        float struck = near.MaxHp - near.Hp, strike = Game.CalmDamage * hp.Stats.DmgMult;
        home += new V2(60f, 0f);
        cp.Pos = cp.Disp = hp.Pos = home;  // (their own game moves them)
        drive(0.3f);
        bool broke = !g.Zones.Values.Any(z => z.Kind == ZoneKind.CalmEye);
        Console.WriteLine("  calm eye: on after 0.6 s {0}, after 3 s {1} (their game sees it {2}); the enemy took {3:0.0} ({4:0.0} a strike); moving broke it {5}", early, eye, clientEye, struck, strike, broke);
        Check(!early && eye && clientEye && struck >= strike * 3f && Math.Abs(struck / strike - Math.Round(struck / strike)) < 0.01f && broke,
            "Calm Eye: standing still brings the eye, striking enemies round you until you move");

        foreach (var x in s) x.Leave("");
    }
}
