using System.Linq;
using System;
using System.Collections.Generic;
using Arena;

// The Duelist's legendaries: Masquerade, Salute and Hanging Blades (DuelistLoot.cs, LateLoot.cs).
static partial class Program
{
    static void DuelistLootTest(float dt)
    {
        var flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
        var spawn = typeof(Game).GetMethod("SpawnEnemyAt", flags);
        var queueField = typeof(Game).GetField("spawnQueue", flags);
        Func<string, int> U = name => Array.FindIndex(Upgrades.All, u => u.Name == name);

        var own = Enumerable.Range(0, Upgrades.All.Length).Where(i => Upgrades.All[i].Boss == EnemyType.Duelist).Select(i => Upgrades.All[i].Name).ToArray();
        var offer = Upgrades.LegendaryOffer(new Random(3), EnemyType.Duelist, new OfferCtx(Role.Dps, AbilityId.PoisonDart, new List<int>())).Select(i => Upgrades.All[i].Name).ToArray();
        Console.WriteLine("  the Duelist's legendaries: {0}; its offer: {1}", string.Join(", ", own), string.Join(", ", offer));
        Check(own.Length == 3 && own.Contains("Masquerade") && own.Contains("Salute") && own.Contains("Hanging Blades")
            && Upgrades.All[U("Salute")].Grants == AbilityId.Salute && offer.All(own.Contains),
            "the Duelist offers its own three: Masquerade, Salute and Hanging Blades");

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

        var maskTarget = typeof(Game).GetMethod("MaskTarget", flags);
        Action<V2> dodgeRight = at =>
        {
            pin = false;
            cp.Pos = cp.Disp = hp.Pos = at;
            drive(0.2f);
            step(new PlayerInput { Dodge = true, Move = new V2(1f, 0f), AimAt = at + new V2(300f, 0f) });
        };

        // Masquerade: a dodge leaves a double where it started (seen on your own game); enemies near it go for it, and
        // it throws blades at them.
        g.GrantUpgrade(2, U("Masquerade"));
        drive(0.3f);
        var foe = dummy(home + new V2(-180f, 0f));
        dodgeRight(home);
        drive(0.3f);
        var dbl = g.Minions.Values.FirstOrDefault(m => m.Owner == 2 && m.Kind == MinionKind.MaskedDouble);
        int clientDoubles = s[1].Game.Minions.Values.Count(m => m.Owner == 2 && m.Kind == MinionKind.MaskedDouble);
        V2 drawn = dbl != null ? (V2)maskTarget.Invoke(g, new object[] { foe, hp.Pos }) : hp.Pos;
        float h0 = foe.Hp;
        drive(2f);
        float thrown = h0 - foe.Hp, blade = Kits.Get(MinionKind.MaskedDouble).Damage * hp.Stats.DmgMult;
        drive(1.5f);
        bool gone = !g.Minions.Values.Any(m => m.Owner == 2 && m.Kind == MinionKind.MaskedDouble);
        Console.WriteLine("  masquerade: a double {0:0} px from where the dodge started (their game sees {1}); the enemy near it goes for it: {2}; it took {3:0.0} in 2 s ({4:0.0} a blade); gone after its 3 s: {5}",
            dbl != null ? dbl.Pos.DistanceTo(home) : -1f, clientDoubles, dbl != null && drawn.DistanceTo(dbl.Pos) < 1f, thrown, blade, gone);
        Check(dbl != null && dbl.Pos.DistanceTo(home) < 20f && clientDoubles == 1 && drawn.DistanceTo(dbl.Pos) < 1f && thrown >= blade * 3f && gone,
            "Masquerade: a dodge leaves a double that draws nearby enemies and throws blades at them, for 3 s");
        hp.Taken.Remove(U("Masquerade"));
        g.GrantUpgrade(2, U("Vitality"));
        pin = true;
        reset();

        // Salute: on a free key; a dash through the enemy under the cursor, 150 to it and 40 to one passed on the way.
        g.GrantUpgrade(2, U("Salute"));
        drive(0.3f);
        int slot = Array.FindIndex(hp.Slots, k => k.Id == AbilityId.Salute);
        Check(slot >= 1 && slot <= 3 && cp.Slots[slot].Id == AbilityId.Salute, "Salute goes on a 2nd, 3rd or 4th key");
        pin = false;
        cp.Pos = cp.Disp = hp.Pos = home;
        var passed = dummy(home + new V2(120f, 0f));
        var marked = dummy(home + new V2(260f, 10f));
        drive(0.2f);
        step(new PlayerInput { AbilityQ = slot == 1, AbilityE = slot == 2, AbilityShift = slot == 3, AimAt = marked.Pos + new V2(20f, 0f) });
        drive(0.6f);
        float markHit = marked.MaxHp - marked.Hp, passHit = passed.MaxHp - passed.Hp;
        Console.WriteLine("  salute: the marked enemy took {0:0.0}, the one passed {1:0.0}; the friend ended at x {2:0} (the mark at {3:0})", markHit, passHit, hp.Pos.X, marked.Pos.X);
        Check(Math.Abs(markHit - Game.SaluteDamage * hp.Stats.DmgMult) < 1f && Math.Abs(passHit - Game.SalutePass * hp.Stats.DmgMult) < 1f && hp.Pos.X > marked.Pos.X,
            "Salute: you dash through the enemy under your cursor (150), cutting what you pass (40)");
        hp.Taken.Remove(U("Salute"));
        pin = true;
        reset();

        // Hanging Blades: a dodge leaves a blade where it started that fires out both ways across the dodge.
        g.GrantUpgrade(2, U("Hanging Blades"));
        drive(0.3f);
        var above = dummy(home + new V2(0f, -150f));
        var below = dummy(home + new V2(0f, 150f));
        var far = dummy(home + new V2(0f, 330f));
        dodgeRight(home);
        int hangs = 0, clientHangs = 0;
        for (int f = 0; f < 90; f++)
        {
            step(new PlayerInput { AimAt = home + new V2(300f, 0f) });
            hangs = Math.Max(hangs, g.Zones.Values.Count(z => z.Kind == ZoneKind.HangingBlade));
            clientHangs = Math.Max(clientHangs, s[1].Game.Zones.Values.Count(z => z.Kind == ZoneKind.HangingBlade));
        }
        float up = above.MaxHp - above.Hp, down = below.MaxHp - below.Hp, beyond = far.MaxHp - far.Hp;
        Console.WriteLine("  hanging blades: {0} blade (their game sees {1}); above took {2:0.0}, below {3:0.0}, beyond its reach {4:0.0}", hangs, clientHangs, up, down, beyond);
        Check(hangs == 1 && clientHangs == 1 && Math.Abs(up - Game.BladeDamage * hp.Stats.DmgMult) < 1f && Math.Abs(down - up) < 0.01f && beyond == 0f,
            "Hanging Blades: the blade fires both ways across your dodge (30 each), up to its reach");
        pin = true;

        foreach (var x in s) x.Leave("");
    }
}
