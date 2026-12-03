using System.Linq;
using System;
using System.Collections.Generic;
using Arena;

// The Colossus's legendaries: Stone Sentinel, Meteor Call and Fault Line (ColossusLoot.cs, LateLoot.cs).
static partial class Program
{
    static void ColossusLootTest(float dt)
    {
        var flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
        var spawn = typeof(Game).GetMethod("SpawnEnemyAt", flags);
        var queueField = typeof(Game).GetField("spawnQueue", flags);
        Func<string, int> U = name => Array.FindIndex(Upgrades.All, u => u.Name == name);

        var own = Enumerable.Range(0, Upgrades.All.Length).Where(i => Upgrades.All[i].Boss == EnemyType.Colossus).Select(i => Upgrades.All[i].Name).ToArray();
        var offer = Upgrades.LegendaryOffer(new Random(3), EnemyType.Colossus, new OfferCtx(Role.Dps, AbilityId.PoisonDart, new List<int>())).Select(i => Upgrades.All[i].Name).ToArray();
        Console.WriteLine("  the Colossus's legendaries: {0}; its offer: {1}", string.Join(", ", own), string.Join(", ", offer));
        Check(own.Length == 3 && own.Contains("Stone Sentinel") && own.Contains("Meteor Call") && own.Contains("Fault Line")
            && Upgrades.All[U("Meteor Call")].Grants == AbilityId.MeteorCall && offer.All(own.Contains),
            "the Colossus offers its own three: Stone Sentinel, Meteor Call and Fault Line");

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

        // Stone Sentinel: one companion (seen on your own game too) that stomps an enemy near it every 8 s.
        g.GrantUpgrade(2, U("Stone Sentinel"));
        drive(0.5f);
        Func<Game, List<Minion>> sentinels = gm => gm.Minions.Values.Where(m => m.Owner == 2 && m.Kind == MinionKind.StoneSentinel).ToList();
        int clientSentinels = sentinels(s[1].Game).Count;
        var sent = sentinels(g).FirstOrDefault();
        var near = dummy(home + new V2(-Game.SentinelFollow - 60f, 0f));
        float wound = 0f;
        for (int f = 0; f < 60 * 9; f++) { step(new PlayerInput { AimAt = home + new V2(100f, 0f) }); wound = Math.Max(wound, sentinels(s[1].Game).Select(m => m.Wind).DefaultIfEmpty(0f).Max()); if (f % 2 == 0) Nap(1); }
        float stomped = near.MaxHp - near.Hp, each = Kits.Get(MinionKind.StoneSentinel).Damage * hp.Stats.DmgMult;
        Console.WriteLine("  stone sentinel: {0} with the friend (their game sees {1}), {2:0} px behind them; an enemy beside it took {3:0.0} in 9 s ({4:0.0} a stomp); the wind-up seen on their game: {5:0.00}",
            sentinels(g).Count, clientSentinels, sent != null ? sent.Pos.DistanceTo(home) : -1f, stomped, each, wound);
        Check(sentinels(g).Count == 1 && clientSentinels == 1 && sent.Pos.DistanceTo(home) < Game.SentinelFollow + 20f
            && Math.Abs(stomped - each) < 1f && wound > 0.5f,
            "Stone Sentinel: one golem walks behind you and stomps (35) once in its first 8 s, its wind-up shown on every game");
        g.Minions.Remove(sent.Id);
        hp.Taken.Remove(U("Stone Sentinel"));
        g.GrantUpgrade(2, U("Vitality"));
        reset();

        // Meteor Call: on a free key; three shadows, three hits on what's under them, three pillars that stop enemy bullets.
        g.GrantUpgrade(2, U("Meteor Call"));
        drive(0.3f);
        int slot = Array.FindIndex(hp.Slots, k => k.Id == AbilityId.MeteorCall);
        Check(slot >= 1 && slot <= 3 && cp.Slots[slot].Id == AbilityId.MeteorCall, "Meteor Call goes on a 2nd, 3rd or 4th key");
        var target = dummy(home + new V2(250f, 0f));
        step(new PlayerInput { AbilityQ = slot == 1, AbilityE = slot == 2, AbilityShift = slot == 3, AimAt = target.Pos });
        int shadows = 0, clientShadows = 0, pillars = 0;
        for (int f = 0; f < 60 * 2; f++)
        {
            step(new PlayerInput { AimAt = target.Pos });
            shadows = Math.Max(shadows, g.Zones.Values.Count(z => z.Kind == ZoneKind.MeteorCall));
            clientShadows = Math.Max(clientShadows, s[1].Game.Zones.Values.Count(z => z.Kind == ZoneKind.MeteorCall));
            pillars = Math.Max(pillars, g.Zones.Values.Count(z => z.Kind == ZoneKind.CaveInPillar));
        }
        float crushed = target.MaxHp - target.Hp;
        var pillar = g.Zones.Values.FirstOrDefault(z => z.Kind == ZoneKind.CaveInPillar);
        bool stops = false;
        if (pillar != null)
        {
            var shoot = typeof(Game).GetMethod("SpawnBullet", flags);
            var b = (Bullet)shoot.Invoke(g, new object[] { Defs.SmallShot, pillar.Pos + new V2(-60f, 0f), new V2(300f, 0f), 0f, 3f, 5f, 0, false, 0f });
            drive(0.4f);
            stops = !g.Bullets.ContainsKey(b.Id);
        }
        Console.WriteLine("  meteor call: {0} shadows (their game sees {1}); the enemy at the cursor took {2:0.0} ({3:0.0} a meteor); {4} pillars; one stopped an enemy bullet: {5}",
            shadows, clientShadows, crushed, Game.MeteorCallDamage * hp.Stats.DmgMult, pillars, stops);
        Check(shadows == Game.MeteorCount && clientShadows == Game.MeteorCount && crushed >= Game.MeteorCallDamage * hp.Stats.DmgMult - 1f && pillars == Game.MeteorCount && stops,
            "Meteor Call: three meteors land round the cursor, each leaving a pillar that stops enemy bullets");
        hp.Taken.Remove(U("Meteor Call"));
        reset();

        // Fault Line: a dodge (on your own game) cracks the floor along its way; it erupts half a second later.
        g.GrantUpgrade(2, U("Fault Line"));
        drive(0.3f);
        pin = false;
        cp.Pos = cp.Disp = hp.Pos = home;
        var onLine = dummy(home + new V2(60f, 0f));
        var offLine = dummy(home + new V2(60f, 120f));
        drive(0.2f);
        step(new PlayerInput { Dodge = true, Move = new V2(1f, 0f), AimAt = home + new V2(300f, 0f) });
        int cracks = 0, clientCracks = 0;
        for (int f = 0; f < 60; f++)
        {
            step(new PlayerInput { AimAt = home + new V2(300f, 0f) });
            cracks = Math.Max(cracks, g.Zones.Values.Count(z => z.Kind == ZoneKind.FaultLine));
            clientCracks = Math.Max(clientCracks, s[1].Game.Zones.Values.Count(z => z.Kind == ZoneKind.FaultLine));
        }
        float hitOn = onLine.MaxHp - onLine.Hp, hitOff = offLine.MaxHp - offLine.Hp;
        Console.WriteLine("  fault line: {0} crack (their game sees {1}); the enemy on the dodge's way took {2:0.0}, the one beside it {3:0.0}", cracks, clientCracks, hitOn, hitOff);
        Check(cracks == 1 && clientCracks == 1 && Math.Abs(hitOn - Game.FaultDamage * hp.Stats.DmgMult) < 1f && hitOff == 0f,
            "Fault Line: a dodge cracks the floor along its way, and it erupts on what's on it (40), not beside it");
        pin = true;

        foreach (var x in s) x.Leave("");
    }
}
