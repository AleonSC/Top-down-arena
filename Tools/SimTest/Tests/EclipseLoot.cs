using System.Linq;
using System;
using System.Collections.Generic;
using Arena;

// The Eclipse's legendaries: Echo, Totality and Corona (EclipseLoot.cs, LateLoot.cs).
static partial class Program
{
    static void EclipseLootTest(float dt)
    {
        var flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
        var spawn = typeof(Game).GetMethod("SpawnEnemyAt", flags);
        var hurt = typeof(Game).GetMethod("HurtEnemy", flags);
        var shoot = typeof(Game).GetMethod("SpawnBullet", flags);
        var queueField = typeof(Game).GetField("spawnQueue", flags);
        Func<string, int> U = name => Array.FindIndex(Upgrades.All, u => u.Name == name);

        var own = Enumerable.Range(0, Upgrades.All.Length).Where(i => Upgrades.All[i].Boss == EnemyType.Eclipse).Select(i => Upgrades.All[i].Name).ToArray();
        var offer = Upgrades.LegendaryOffer(new Random(3), EnemyType.Eclipse, new OfferCtx(Role.Dps, AbilityId.PoisonDart, new List<int>())).Select(i => Upgrades.All[i].Name).ToArray();
        Console.WriteLine("  the Eclipse's legendaries: {0}; its offer: {1}", string.Join(", ", own), string.Join(", ", offer));
        Check(own.Length == 3 && own.Contains("Echo") && own.Contains("Totality") && own.Contains("Corona")
            && Upgrades.All[U("Totality")].Grants == AbilityId.Totality && offer.All(own.Contains),
            "the Eclipse offers its own three: Echo, Totality and Corona");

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

        // Echo: a little eclipse at your shoulder; its first echo (the Colossus's stomp, 40) comes 12 s in, then the next.
        g.GrantUpgrade(2, U("Echo"));
        var foe = dummy(home + new V2(90f, 30f));
        drive(13f);
        var echo = g.Minions.Values.FirstOrDefault(m => m.Owner == 2 && m.Kind == MinionKind.EclipseEcho);
        var cecho = s[1].Game.Minions.Values.FirstOrDefault(m => m.Owner == 2 && m.Kind == MinionKind.EclipseEcho);
        float stomped = foe.MaxHp - foe.Hp;
        Console.WriteLine("  echo: {0} px from the friend; the enemy took {1:0.0} in 13 s (the stomp {2:0.0}); the next echo on their game: {3}",
            echo != null ? echo.Pos.DistanceTo(home) : -1f, stomped, Game.EchoStomp * hp.Stats.DmgMult, cecho != null ? cecho.LinkTo : -1);
        Check(echo != null && echo.Pos.DistanceTo(home) < Game.EchoFollow + 10f && Math.Abs(stomped - Game.EchoStomp * hp.Stats.DmgMult) < 1f && cecho != null && cecho.LinkTo == 1,
            "Echo: a little eclipse follows you and casts its echoes in turn, the Colossus's stomp first");
        foreach (var m in g.Minions.Values.Where(m => m.Kind == MinionKind.EclipseEcho).ToList()) g.Minions.Remove(m.Id);
        hp.Taken.Remove(U("Echo"));
        g.GrantUpgrade(2, U("Vitality"));
        reset();

        // Totality: on a free key; for 4 s enemies lose you (Vanish) and your hits deal +50%.
        g.GrantUpgrade(2, U("Totality"));
        drive(0.3f);
        int slot = Array.FindIndex(hp.Slots, k => k.Id == AbilityId.Totality);
        Check(slot >= 1 && slot <= 3 && cp.Slots[slot].Id == AbilityId.Totality, "Totality goes on a 2nd, 3rd or 4th key");
        var mark = dummy(home + new V2(200f, 0f));
        step(new PlayerInput { AbilityQ = slot == 1, AbilityE = slot == 2, AbilityShift = slot == 3, AimAt = home + new V2(100f, 0f) });
        drive(0.5f);
        bool dark = s[1].Game.Zones.Values.Any(z => z.Kind == ZoneKind.Totality), hidden = hp.VanishT > 0f;
        float h0 = mark.Hp; hurt.Invoke(g, new object[] { mark, 100f, 2 }); float inDark = h0 - mark.Hp;
        drive(4.2f);
        h0 = mark.Hp; hurt.Invoke(g, new object[] { mark, 100f, 2 }); float after = h0 - mark.Hp;
        bool over = !g.Zones.Values.Any(z => z.Kind == ZoneKind.Totality);
        Console.WriteLine("  totality: the dark seen on their game {0}; hidden {1}; a 100 hit dealt {2:0.0} in it and {3:0.0} after; over after 4 s {4}", dark, hidden, inDark, after, over);
        Check(dark && hidden && Math.Abs(inDark / after - Game.DarkMult) < 0.01f && over,
            "Totality: for 4 s enemies lose you and your hits deal 50% more");
        hp.Taken.Remove(U("Totality"));
        reset();

        // Corona: a ring 70 px out burns enemies in it (20 a second) and the small enemy bullets crossing it.
        g.GrantUpgrade(2, U("Corona"));
        drive(0.2f);
        var ringed = dummy(home + new V2(Game.CoronaR, 0f));
        var outside = dummy(home + new V2(0f, 200f));
        drive(1f);
        float burnt = ringed.MaxHp - ringed.Hp, untouched = outside.MaxHp - outside.Hp;
        var onRing = (Bullet)shoot.Invoke(g, new object[] { Defs.SmallShot, home + new V2(-Game.CoronaR, 0f), new V2(0f, 0f), 0f, 5f, 5f, 0, false, 0f });
        var offRing = (Bullet)shoot.Invoke(g, new object[] { Defs.SmallShot, home + new V2(-200f, 0f), new V2(0f, 0f), 0f, 5f, 5f, 0, false, 0f });
        drive(0.1f);
        bool cut = !g.Bullets.ContainsKey(onRing.Id), kept = g.Bullets.ContainsKey(offRing.Id);
        Console.WriteLine("  corona: the enemy on the ring took {0:0.0} in 1 s (want {1:0.0}), the one outside {2:0.0}; a bullet on the ring burnt {3}, one off it kept {4}",
            burnt, Game.CoronaDps * hp.Stats.DmgMult, untouched, cut, kept);
        Check(Math.Abs(burnt - Game.CoronaDps * hp.Stats.DmgMult) < Game.CoronaDps * hp.Stats.DmgMult * 0.3f && untouched == 0f && cut && kept,
            "Corona: its ring burns the enemies in it and the small bullets crossing it");

        foreach (var x in s) x.Leave("");
    }
}
