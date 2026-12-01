using System.Linq;
using System;
using System.Collections.Generic;
using Arena;

// The Lich's legendaries: Wailing Spirits, Bone Prison and Grave Hands (LichLoot.cs, LateLoot.cs).
static partial class Program
{
    static void LichLootTest(float dt)
    {
        var flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
        var spawn = typeof(Game).GetMethod("SpawnEnemyAt", flags);
        var hurt = typeof(Game).GetMethod("HurtEnemy", flags);
        var queueField = typeof(Game).GetField("spawnQueue", flags);
        Func<string, int> U = name => Array.FindIndex(Upgrades.All, u => u.Name == name);

        var own = Enumerable.Range(0, Upgrades.All.Length).Where(i => Upgrades.All[i].Boss == EnemyType.Lich).Select(i => Upgrades.All[i].Name).ToArray();
        var offer = Upgrades.LegendaryOffer(new Random(3), EnemyType.Lich, new OfferCtx(Role.Dps, AbilityId.PoisonDart, new List<int>())).Select(i => Upgrades.All[i].Name).ToArray();
        Console.WriteLine("  the Lich's legendaries: {0}; its offer: {1}", string.Join(", ", own), string.Join(", ", offer));
        Check(own.Length == 3 && own.Contains("Wailing Spirits") && own.Contains("Bone Prison") && own.Contains("Grave Hands")
            && Upgrades.All[U("Bone Prison")].Grants == AbilityId.BonePrison && offer.All(own.Contains),
            "the Lich offers its own three: Wailing Spirits, Bone Prison and Grave Hands");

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

        Func<V2, Enemy> grunt = at => { var e = (Enemy)spawn.Invoke(g, new object[] { EnemyType.Grunt, at, 0f, 0, false }); e.SpawnT = 0f; keep.Add(e); return e; };
        Action<Enemy> kill = e => { hurt.Invoke(g, new object[] { e, e.Hp + 1f, 2 }); keep.Remove(e); };

        // Wailing Spirits: a kill raises a spirit (seen on your own game); your next hit sends it diving (35), spent.
        g.GrantUpgrade(2, U("Wailing Spirits"));
        drive(0.3f);
        Func<Game, int> spirits = gm => gm.Minions.Values.Count(m => m.Owner == 2 && m.Kind == MinionKind.WailSpirit);
        kill(grunt(home + new V2(120f, 0f)));
        drive(0.5f);
        int raised = spirits(g), clientRaised = spirits(s[1].Game);
        var prey = dummy(home + new V2(-200f, 0f));
        hurt.Invoke(g, new object[] { prey, 1f, 2 });
        bool dived = false;
        for (int f = 0; f < 60; f++) { step(new PlayerInput { AimAt = home + new V2(100f, 0f) }); dived |= s[1].Game.Minions.Values.Any(m => m.Owner == 2 && m.Kind == MinionKind.WailSpirit && m.Wind > 0.5f); }
        float wailed = prey.MaxHp - prey.Hp - 1f;
        Console.WriteLine("  wailing spirits: a kill raised {0} (their game sees {1}); a hit sent it diving (seen diving on their game: {2}): the enemy took {3:0.0} more; spirits left {4}",
            raised, clientRaised, dived, wailed, spirits(g));
        Check(raised == 1 && clientRaised == 1 && dived && Math.Abs(wailed - Game.WailDamage * hp.Stats.DmgMult) < 1f && spirits(g) == 0,
            "Wailing Spirits: kills raise spirits that circle you, and your hits send one diving at the enemy (35)");
        hp.Taken.Remove(U("Wailing Spirits"));
        g.GrantUpgrade(2, U("Vitality"));
        reset();

        // Bone Prison: on a free key; the bones rise round the cursor, hold an enemy in, and fire inward every 0.5 s.
        g.GrantUpgrade(2, U("Bone Prison"));
        drive(0.3f);
        int slot = Array.FindIndex(hp.Slots, k => k.Id == AbilityId.BonePrison);
        Check(slot >= 1 && slot <= 3 && cp.Slots[slot].Id == AbilityId.BonePrison, "Bone Prison goes on a 2nd, 3rd or 4th key");
        V2 mid = home + new V2(260f, 0f);
        var inside = dummy(mid);
        step(new PlayerInput { AbilityQ = slot == 1, AbilityE = slot == 2, AbilityShift = slot == 3, AimAt = mid });
        drive(0.2f);
        var prison = g.Zones.Values.FirstOrDefault(z => z.Kind == ZoneKind.BonePrison);
        bool clientPrison = s[1].Game.Zones.Values.Any(z => z.Kind == ZoneKind.BonePrison);
        var runner = grunt(mid + new V2(Game.PrisonR - 4f, 0f));  // at the bones on the far side (the gap faces the friend)
        drive(0.1f);
        float held = runner.Pos.DistanceTo(mid);
        drive(4.2f);
        float stabbed = inside.MaxHp - inside.Hp, per = Game.BoneSpike * hp.Stats.DmgMult;
        Console.WriteLine("  bone prison: up at the cursor {0} (their game sees it {1}); an enemy at the bones held {2:0} px in (ring {3:0}); the one inside took {4:0.0} ({5:0.0} a stab)",
            prison != null && prison.Pos.DistanceTo(mid) < 2f, clientPrison, held, Game.PrisonR, stabbed, per);
        Check(prison != null && prison.Pos.DistanceTo(mid) < 2f && clientPrison && held < Game.PrisonR - runner.Radius && stabbed >= per * 6f && Math.Abs(stabbed / per - Math.Round(stabbed / per)) < 0.01f,
            "Bone Prison: the bones rise at your cursor, hold enemies in (but the gap), and stab everything inside every 0.5 s");
        hp.Taken.Remove(U("Bone Prison"));
        reset();

        // Grave Hands: a kill leaves a grave; the next enemy on it is grabbed (held, 20 damage), and the grave is spent.
        g.GrantUpgrade(2, U("Grave Hands"));
        drive(0.3f);
        V2 plot = home + new V2(150f, 80f);
        kill(grunt(plot));
        drive(0.5f);
        int graves = g.Zones.Values.Count(z => z.Kind == ZoneKind.GraveHands), clientGraves = s[1].Game.Zones.Values.Count(z => z.Kind == ZoneKind.GraveHands);
        var walker = grunt(plot + new V2(0f, 200f));
        walker.Hp = walker.MaxHp = 500f;
        drive(0.1f);
        walker.Pos = plot;
        step(new PlayerInput { AimAt = home + new V2(100f, 0f) });
        float grabbed = walker.MaxHp - walker.Hp, frozen = walker.FrozenT;
        drive(0.2f);
        int left = g.Zones.Values.Count(z => z.Kind == ZoneKind.GraveHands);
        Console.WriteLine("  grave hands: a kill left {0} grave (their game sees {1}); an enemy stepping on it took {2:0.0} and is held {3:0.00} s; graves left {4}", graves, clientGraves, grabbed, frozen, left);
        Check(graves == 1 && clientGraves == 1 && Math.Abs(grabbed - Game.GraveDamage * hp.Stats.DmgMult) < 1f && frozen > Game.GraveHold - 0.1f && left == 0,
            "Grave Hands: kills leave graves, and the next enemy on one is grabbed (20, held 1.5 s)");

        foreach (var x in s) x.Leave("");
    }
}
