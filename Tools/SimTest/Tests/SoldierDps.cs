using System.Linq;
using System;
using System.Collections.Generic;
using Arena;

// The Soldier DPS: the Twin Rifle's Blowback (TwinBlowback.cs), Airstrike (Airstrike.cs) and Poison Dart (PoisonDart.cs).
static partial class Program
{
    /// The tubes: rifle hits load them (60 each), two at most; the weapon-action key fires one a press, left then
    /// right, and the turn order holds when a tube is refilled in between; the grenade bursts at your cursor; the
    /// tubes empty when the rifle is put away, and the screens see all of it.
    static void TwinBlowbackTest(float dt)
    {
        var flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
        var spawn = typeof(Game).GetMethod("SpawnEnemyAt", flags);
        int port = nextPort++;
        var host = HostAs(new Session { AutoStart = 2, StartWave = 3 }, port, false, "Gunner", Role.Dps, 0, 0, Kit.Soldier);
        var client = JoinAs(port, false, "Friend", Role.Tank, 0, 0, Kit.Soldier);
        var s = new[] { host, client };
        WaitForGame(host, client, dt);
        var g = host.Game;
        g.Bot = client.Game.Bot = false;
        Run(s, dt, 6, () => g.State == MatchState.Fighting);
        var me = g.Players[1];
        g.DevSetGod(1, true); g.DevSetGod(2, true);
        Check(me.Weapon.Id == WeaponId.TwinRifle, "the Soldier DPS's first weapon is the Twin Rifle");
        var queue = (List<EnemyType>)typeof(Game).GetField("spawnQueue", flags).GetValue(g);
        V2 from = new V2(400f, 450f), aimAt = new V2(700f, 450f);
        Func<V2, EnemyType, Enemy> Dummy = (at, type) =>
        {
            var d = (Enemy)spawn.Invoke(g, new object[] { type, at, 0f, 0, false });
            d.MaxHp = d.Hp = 1e6f; d.Speed = 0f; d.FireT = 99f; d.SpawnT = 0f;
            return d;
        };
        bool stay = true;  // you and the dummy held where they are
        Enemy dummy = null;
        Action<float, bool, bool> Step = (secs, fire, alt) =>
        {
            for (int f = 0; f < secs / dt; f++)
            {
                queue.Clear();
                foreach (var id in g.Enemies.Values.Where(e => e.MaxHp < 1e5f).Select(e => e.Id).ToList()) g.Enemies.Remove(id);  // only the test's dummies: the wave's own spawns (portals, squads) would soak rounds, more or fewer by the seed
                if (stay) { me.Pos = from; if (dummy != null) dummy.Pos = aimAt; }
                foreach (var x in s) { x.Poll(); x.Game.FixedStep(dt, x == host ? new PlayerInput { AimAt = aimAt, Fire = fire, WeaponAction = alt && f < 3 } : new PlayerInput()); }
            }
        };
        queue.Clear(); g.Enemies.Clear(); g.Bullets.Clear();
        Check(me.TwinBlasts == 0, "no Blowback to start with");
        stay = false; me.Pos = from;
        Step(0.5f, false, true);
        Check(me.TwinBlow == 0f && me.Pos.DistanceTo(from) < 1f, "Alt does nothing with none loaded");

        // Hits load it: 60 a charge, two at most.
        stay = true;
        dummy = Dummy(aimAt, EnemyType.Brute);
        Step(5.5f, true, false);
        Console.WriteLine("  blowback: after 5.5 s of fire, {0} loaded, charge {1}", me.TwinBlasts, me.TwinCharge);
        Check(me.TwinBlasts == 1, "60 hits load one, in about five seconds");
        Step(6.5f, true, false);
        Check(me.TwinBlasts == Game.TwinBlastMax && me.TwinCharge == 0, "two at most (" + me.TwinBlasts + ", charge " + me.TwinCharge + ")");
        Step(1.5f, false, false);
        Check(client.Game.Players[1].TwinBlasts == 2, "the other screen sees two loaded");

        // The press: a crouch, the blast at your feet, and back you go. A light enemy is thrown and stunned, a heavy one only hurt, one out of reach nothing.
        g.Enemies.Clear(); g.Bullets.Clear(); dummy = null; stay = false;
        me.Pos = from = new V2(700f, 450f); aimAt = new V2(1000f, 450f); me.TwinShots = 0; me.TwinReload = 0f;
        var light = Dummy(from + new V2(60f, 12f), EnemyType.Grunt); var heavy = Dummy(from + new V2(70f, -40f), EnemyType.Thunderhead); var off = Dummy(from + new V2(24f, 200f), EnemyType.Grunt);
        V2 light0 = light.Pos, heavy0 = heavy.Pos;
        var ids = new HashSet<int>();
        Step(0.1f, false, true);
        Check(me.TwinBlow > 0f && me.TwinBlasts == 1 && light.Hp == light.MaxHp, "the press spends one and crouches first");
        Check(client.Game.Players[1].TwinBlow > 0f, "the other screen sees it start");
        Step(0.1f, false, false);
        float want = Game.TwinBlastDamage * me.Stats.DmgMult, gone = light.MaxHp - light.Hp;
        Check(Math.Abs(gone - want) < 1f && heavy.MaxHp - heavy.Hp >= want - 1f, "the blast deals " + want.ToString("0") + " (" + gone.ToString("0") + ")");
        Check(off.Hp == off.MaxHp, "and only within reach");
        Check(me.InvulnT > 0.4f, "nothing can hit you in the air");
        for (int i = 0; i < 60; i++) { Step(dt, true, false); foreach (var b in g.Bullets.Values) if (b.Owner == 1 && b.Kind == Defs.DpsShot && me.TwinBlow > 0f) ids.Add(b.Id); }
        float back = from.X - me.Pos.X;
        Console.WriteLine("  blowback: thrown {0:0} px back, {1} rounds on the way, the light one {2:0} px off, the heavy one {3:0}", back, ids.Count, light.Pos.DistanceTo(light0), heavy.Pos.DistanceTo(heavy0));
        Check(Math.Abs(back - Game.TwinBlowFar - Game.TwinSlideFar) < 12f && Math.Abs(me.Pos.Y - from.Y) < 2f, "it throws you about 200 px straight back (" + back.ToString("0") + ")");
        Check(ids.Count == Game.TwinAirRounds, "the rifles fire 14 rounds on the way (" + ids.Count + ")");
        Check(light.Pos.DistanceTo(light0) > 40f && light.Pos.X > light0.X && heavy.Pos.DistanceTo(heavy0) < 12f, "the light enemy is thrown the other way, the heavy one stays");
        Check(me.TwinBlow == 0f && g.DashT <= 0f && me.TwinBlasts == 1, "then it's over, with one still loaded");

        // A stun ends it.
        Step(0.5f, false, false);
        V2 at0 = me.Pos;
        Step(0.05f, false, true);
        me.StunT = 0.5f;
        Step(0.4f, false, false);
        Check(me.TwinBlow == 0f && me.Pos.DistanceTo(at0) < 5f, "a stun in the crouch calls it off");
        me.StunT = 0f;

        me.TwinBlasts = 2; me.TwinCharge = 9;
        me.Weapon = Defs.Weapon(Role.Dps, Kit.Soldier, 1);
        Step(0.1f, false, false);
        Check(me.TwinBlasts == 0 && me.TwinCharge == 0, "putting the rifles away unloads it");
        host.Leave(""); client.Leave("");
        // The lobby's loadout preview presses Alt for it (ShowcaseAlt.cs), with no hits needed, and not while idle.
        var show = new Showcase { AltFire = true };
        show.Show(Role.Dps, Kit.Soldier, 0, Upgrades.FirstAbility(Role.Dps, Kit.Soldier, 0), false);
        bool seen = false;
        for (int i = 0; i < 60 * 6; i++) { show.Step(dt); seen |= show.Me.TwinBlow > 0f; }
        Check(seen, "the lobby's preview shows Blowback");
        show.Idle = true;
        for (int i = 0; i < 90; i++) show.Step(dt);
        seen = false;
        for (int i = 0; i < 60 * 4; i++) { show.Step(dt); seen |= show.Me.TwinBlow > 0f; }
        Check(!seen, "and not while idle");
        show.Stop();
    }

    /// Airstrike: replaces the Cluster Grenade; a lane across the aim through the flare, wall to wall; nothing before the jet; each
    /// bomb hits what is near it once; the lane burns for 3 s; what is off the lane is untouched; mastered, a second wall 160 px out;
    /// Bigger Boom widens the bombs; the client gets the look.
    static void AirstrikeTest(float dt)
    {
        var flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
        var cast = typeof(Game).GetMethod("CastAbility", flags);
        var spawn = typeof(Game).GetMethod("SpawnEnemyAt", flags);
        var masteredField = typeof(Game).GetField("castMastered", flags);
        int port = nextPort++;
        var host = HostAs(new Session { AutoStart = 2, StartWave = 3 }, port, false, "Gunner", Role.Dps, 0, 1, Kit.Soldier);
        var client = JoinAs(port, false, "Friend", Role.Tank, 0, 0, Kit.Soldier);
        var s = new[] { host, client };
        WaitForGame(host, client, dt);
        var g = host.Game;
        g.Bot = client.Game.Bot = false;
        Run(s, dt, 6, () => g.State == MatchState.Fighting);
        var me = g.Players[1];
        g.DevSetGod(1, true); g.DevSetGod(2, true);
        var def = Upgrades.Ability(AbilityId.Airstrike);
        Check(def.Name == "Airstrike" && def.Kit == Kit.Soldier && def.Role == Role.Dps && def.Choice == 1 && def.Cooldown == 16f, "the Soldier DPS's second ability is Airstrike, 16 s");
        Check(me.Slots[0].Id == AbilityId.Airstrike, "a Soldier DPS who picks it has it as the 1st ability");
        var queue = (List<EnemyType>)typeof(Game).GetField("spawnQueue", flags).GetValue(g);
        var spots = new Dictionary<Enemy, V2>();
        Func<V2, Enemy> pin = at =>
        {
            var e = (Enemy)spawn.Invoke(g, new object[] { EnemyType.Brute, at, 0f, 0, false });
            e.Hp = e.MaxHp = 1e5f; e.SpawnT = 0f; e.FireT = 99f; spots[e] = at;
            return e;
        };
        V2 mePos = new V2(400f, 450f), flare = new V2(900f, 450f);
        Action<float> step = secs => { for (int f = 0; f < secs / dt; f++) { foreach (var kv in spots) kv.Key.Pos = kv.Value; me.Pos = mePos; queue.Clear(); foreach (var x in s) { x.Poll(); x.Game.FixedStep(dt, x == host ? new PlayerInput { AimAt = flare } : new PlayerInput()); } } };
        Func<Enemy, float> took = e => e.MaxHp - e.Hp;
        g.Enemies.Clear(); g.Bullets.Clear(); g.Effects.Clear(); queue.Clear();
        me.Pos = mePos; me.Aim = 0f;
        // The lane runs top to bottom through x = 900 (across an aim to the right); bombs fall every 140 px from the end the jet comes in.
        V2 laneFrom = new V2(900f, Game.Height - Game.AirEdgeInset);
        V2 onBomb = laneFrom + new V2(0f, -Game.AirBombAlong(4));
        var hitA = pin(onBomb);
        var beside = pin(onBomb + new V2(60f, 0f));   // inside the burning strip and the bomb's blast
        var offLane = pin(new V2(1250f, 450f));
        var behind = pin(new V2(300f, 300f));
        var second = pin(new V2(900f + Game.AirSecondGap, onBomb.Y));  // only the mastered second wall reaches it
        masteredField.SetValue(g, false);
        cast.Invoke(g, new object[] { me, 0, flare });
        step(0.05f);
        var fx = g.Effects.FirstOrDefault(e => e.Kind == FxKind.Airstrike);
        Check(fx != null && fx.Color.A > 0.75f && Math.Abs(fx.Pos.X - 900f) < 1f && Math.Abs(fx.Pos2.X - 900f) < 1f
            && Math.Abs(fx.Pos.Y - fx.Pos2.Y) > Game.Height - 2f * Game.AirEdgeInset - 2f, "the lane runs across the aim, through the flare, wall to wall");
        step(1.0f);
        Check(spots.Keys.All(e => e.Hp == e.MaxHp), "nothing is hit before the jet comes in");
        step(0.3f);
        Check(client.Game.Effects.Any(e => e.Kind == FxKind.Airstrike), "the other screen gets the Airstrike look");
        int bombs = Game.AirBombCount(fx.Pos.DistanceTo(fx.Pos2));
        float lastBomb = Game.AirBombTime(bombs - 1);
        step(lastBomb - 1.35f - 0.03f);  // (just before the last bomb, which also lights the lane)
        float bomb = Game.AirBombDamage * me.Stats.DmgMult;
        Console.WriteLine("  airstrike: {0} bombs, on a bomb took {1:0}, beside it {2:0}, off the lane {3:0}, behind you {4:0}", bombs, took(hitA), took(beside), took(offLane), took(behind));
        Check(bombs >= 6 && Math.Abs(took(hitA) - bomb) < 0.5f, "an enemy under a bomb takes 55, once");
        Check(took(beside) > 0f && took(beside) <= 2f * bomb + 0.5f, "one 60 px off the line is caught by the blast too");
        float before = took(hitA);
        step(Game.AirFireTime + 0.2f);
        float fire = took(hitA) - before;  // (the strip starts as the last bomb falls)
        Console.WriteLine("  airstrike: the burning strip did {0:0.0}", fire);
        Check(Math.Abs(fire - Game.AirFireDps * Game.AirFireTime * me.Stats.DmgMult) < 4f, "the lane burns for 3 s at 15 a second");
        Check(offLane.Hp == offLane.MaxHp && behind.Hp == behind.MaxHp && second.Hp == second.MaxHp, "what is off the lane is untouched");
        step(1f);
        float after = took(hitA);
        step(1f);
        Check(took(hitA) == after, "and then it is over");

        // Mastered: a second wall 160 px further out, half a second later, without a flare.
        g.Effects.Clear();
        foreach (var e in spots.Keys) e.Hp = e.MaxHp;
        masteredField.SetValue(g, true);
        cast.Invoke(g, new object[] { me, 0, flare });
        masteredField.SetValue(g, false);
        step(0.3f);
        Check(g.Effects.Count(e => e.Kind == FxKind.Airstrike) == 1, "mastered: the second wall waits half a second");
        step(0.4f);
        var walls = g.Effects.Where(e => e.Kind == FxKind.Airstrike).ToList();
        Check(walls.Count == 2 && walls.Any(w => w.Color.A < 0.75f && Math.Abs(w.Pos.X - (900f + Game.AirSecondGap)) < 1f), "...then lands 160 px further out (no flare)");
        step(lastBomb - 0.7f + Game.AirSecondDelay + 0.05f);
        Func<Enemy, bool> bombed = e => took(e) > bomb - 0.5f && took(e) < bomb + 4f * Game.AirFireDps * Game.AirFireTick + 0.5f;  // one bomb and a few ticks of fire
        Check(bombed(second) && bombed(hitA), "both walls bomb their own lane (" + took(hitA) + ", " + took(second) + ")");
        step(Game.AirFireTime + 1f);

        // Bigger Boom: bombs blast 50% wider.
        g.Effects.Clear();
        foreach (var e in spots.Keys) e.Hp = e.MaxHp;
        var wideOne = pin(onBomb + new V2(115f, 0f));
        Check(Upgrades.All.Any(u => u.Name == "Bigger Boom" && u.RequiresAbility == AbilityId.Airstrike), "Bigger Boom goes with Airstrike");
        step(0.1f);
        float w0 = took(wideOne);
        cast.Invoke(g, new object[] { me, 0, flare });
        step(lastBomb + 0.05f);
        Check(took(wideOne) == w0, "115 px off the line is outside a normal bomb");
        step(Game.AirFireTime + 1f);
        me.Stats.GrenadeRadiusMult = 1.5f;
        cast.Invoke(g, new object[] { me, 0, flare });
        step(lastBomb + 0.05f);
        Check(took(wideOne) > w0, "...but inside one Bigger Boom widened");
        me.Stats.GrenadeRadiusMult = 1f;
        host.Leave(""); client.Leave("");
    }
    /// Poison Dart: the dart hits the enemy nearest the cursor and poisons it; killed while poisoned, it passes the poison
    /// to the nearest three around it (80% as strong, the full time again), and they pass it on; mastered: five, full
    /// strength; Virulence; the other screen sees the poison and the looks.
    static void PoisonDartTest(float dt)
    {
        var flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
        var cast = typeof(Game).GetMethod("CastAbility", flags);
        var spawn = typeof(Game).GetMethod("SpawnEnemyAt", flags);
        var masteredField = typeof(Game).GetField("castMastered", flags);
        int port = nextPort++;
        var host = HostAs(new Session { AutoStart = 2, StartWave = 3 }, port, false, "Gunner", Role.Dps, 0, 0, Kit.Soldier);
        var client = JoinAs(port, false, "Friend", Role.Tank, 0, 0, Kit.Soldier);
        var s = new[] { host, client };
        WaitForGame(host, client, dt);
        var g = host.Game;
        g.Bot = client.Game.Bot = false;
        Run(s, dt, 6, () => g.State == MatchState.Fighting);
        var me = g.Players[1];
        g.DevSetGod(1, true); g.DevSetGod(2, true);
        var def = Upgrades.Ability(AbilityId.PoisonDart);
        Check(def.Name == "Poison Dart" && def.Kit == Kit.Soldier && def.Role == Role.Dps && def.Choice == 0,
            "Poison Dart is the Soldier DPS's first ability, in Dash's place");
        Check(me.Slots[0].Id == AbilityId.PoisonDart, "a Soldier DPS who picks it has it as the 1st ability");
        var queue = (List<EnemyType>)typeof(Game).GetField("spawnQueue", flags).GetValue(g);
        var spots = new Dictionary<Enemy, V2>();
        Func<V2, Enemy> pin = at =>
        {
            var e = (Enemy)spawn.Invoke(g, new object[] { EnemyType.Brute, at, 0f, 0, false });
            e.Hp = e.MaxHp = 1e5f; e.SpawnT = 0f; e.FireT = 99f; spots[e] = at;
            return e;
        };
        V2 mePos = new V2(300f, 450f);
        Action<float> step = secs => { for (int f = 0; f < secs / dt; f++) { foreach (var kv in spots) if (g.Enemies.ContainsKey(kv.Key.Id)) kv.Key.Pos = kv.Value; me.Pos = mePos; queue.Clear(); foreach (var x in s) { x.Poll(); x.Game.FixedStep(dt, x == host ? new PlayerInput { AimAt = mePos } : new PlayerInput()); } } };
        Func<Enemy, float> took = e => e.MaxHp - e.Hp;
        Action<Enemy> kill = e => { e.Hp = 0f; };
        Func<Enemy, bool> alive = e => g.Enemies.ContainsKey(e.Id);
        float k = me.Stats.DmgMult;
        g.Enemies.Clear(); g.Bullets.Clear(); g.Effects.Clear(); queue.Clear();

        // The cursor at (800, 450): the dart picks the nearest, not the nearest to you.
        var target = pin(new V2(820f, 450f));
        var nearMe = pin(new V2(450f, 450f));
        var n1 = pin(new V2(900f, 450f));    // 80 px from the target
        var n2 = pin(new V2(820f, 560f));    // 110 px
        var n3 = pin(new V2(700f, 450f));    // 120 px
        var n4 = pin(new V2(820f, 300f));    // 150 px: fourth nearest, left out
        var far = pin(new V2(1070f, 450f));  // 250 px: out of reach of the target, 170 px from n1
        masteredField.SetValue(g, false);
        cast.Invoke(g, new object[] { me, 0, new V2(800f, 450f) });
        Check(Math.Abs(took(target) - Game.VenomHit * k) < 0.5f && took(nearMe) == 0f, "the dart hits the enemy nearest the cursor for 20 (" + took(target) + ")");
        Check(target.VenomT > 0f && Math.Abs(target.VenomDps - Game.VenomDps * k) < 0.01f, "and poisons it, 18 a second");
        Check(g.Effects.Any(e => e.Kind == FxKind.VenomDart && (int)e.Radius == target.Id && e.Pos2.DistanceTo(target.Pos) < 1f), "the dart's look flies from you to it");
        float hit = took(target);
        step(2f);
        float dot = took(target) - hit;
        Console.WriteLine("  poison dart: hit {0:0}, 2 s of poison {1:0.0}", hit, dot);
        Check(Math.Abs(dot - 2f * Game.VenomDps * k) < 2f, "the poison ticks 18 a second");
        Check(client.Game.Enemies[target.Id].Venomed && !client.Game.Enemies[n1.Id].Venomed, "the other screen sees who is poisoned");
        Check(client.Game.Effects.Any(e => e.Kind == FxKind.VenomDart), "and gets the dart's look");
        Check(n1.VenomT <= 0f && n2.VenomT <= 0f, "nothing spreads while it lives");

        // It dies poisoned: the three nearest catch it, at 80%, with the full 5 s.
        kill(target);
        step(dt * 2f);
        Check(!alive(target), "the target died");
        Check(n1.VenomT > Game.VenomTime - 0.2f && n2.VenomT > 0f && n3.VenomT > 0f, "it spreads to the three nearest, with the full time");
        Check(n4.VenomT <= 0f && far.VenomT <= 0f && nearMe.VenomT <= 0f, "only three, and only within reach");
        Check(Math.Abs(n1.VenomDps - Game.VenomDps * k * Game.VenomFalloff) < 0.01f, "at 80% of the strength");
        Check(g.Effects.Count(e => e.Kind == FxKind.VenomSpread) == 3, "a glob flies to each");

        // And on: n1 dies, far (200 px from n1) catches it; n2 and n3 already have it and keep it.
        float n2Left = n2.VenomT;
        kill(n1);
        step(dt * 2f);
        Check(far.VenomT > 0f && Math.Abs(far.VenomDps - Game.VenomDps * k * Game.VenomFalloff * Game.VenomFalloff) < 0.01f, "it chains on from the ones it spread to, weaker again");
        Check(n2.VenomT <= n2Left, "enemies that already carry it don't catch it again");

        // Wearing off first: a death after the poison ran out spreads nothing.
        step(Game.VenomTime + 0.5f);
        Check(n2.VenomT <= 0f && n2.VenomDps == 0f, "the poison wears off after 5 s");
        g.Effects.Clear();
        kill(n2);
        step(dt * 2f);
        Check(!g.Effects.Any(e => e.Kind == FxKind.VenomSpread) && n4.VenomT <= 0f, "an enemy that dies after it wore off spreads nothing");

        // Mastered: five at a time, at full strength.
        g.Enemies.Clear(); spots.Clear(); g.Effects.Clear();
        var t2 = pin(new V2(800f, 450f));
        var ring = new List<Enemy>();
        for (int i = 0; i < 6; i++) ring.Add(pin(new V2(800f, 450f) + V2.FromAngle(i * MathX.Tau / 6f) * (90f + i * 10f)));
        masteredField.SetValue(g, true);
        cast.Invoke(g, new object[] { me, 0, new V2(800f, 450f) });
        masteredField.SetValue(g, false);
        kill(t2);
        step(dt * 2f);
        Check(ring.Count(e => e.VenomT > 0f) == Game.VenomJumpsMastered && ring.Where(e => e.VenomT > 0f).All(e => Math.Abs(e.VenomDps - t2.VenomDps) < 0.01f || Math.Abs(e.VenomDps - Game.VenomDps * k) < 0.01f),
            "mastered: it spreads to five, at full strength");

        // Virulence: 30% stronger, 60 px further.
        var vir = Upgrades.All.FirstOrDefault(u => u.Name == "Virulence");
        Check(vir != null && vir.RequiresAbility == AbilityId.PoisonDart && !Upgrades.All.Any(u => u.Name == "Phase Step" && u.RequiresAbility == AbilityId.PoisonDart), "Virulence (in the old Phase Step card's place) goes with Poison Dart (Phase Step is now the DPS Arcanist's)");
        g.Enemies.Clear(); spots.Clear();
        g.GrantUpgrade(1, Array.IndexOf(Upgrades.All, vir));
        var t3 = pin(new V2(800f, 450f));
        var at220 = pin(new V2(1020f, 450f));  // past 180, inside 240
        cast.Invoke(g, new object[] { me, 0, new V2(800f, 450f) });
        Check(Math.Abs(t3.VenomDps - Game.VenomDps * me.Stats.DmgMult * 1.3f) < 0.05f, "Virulence: 30% more poison");
        kill(t3);
        step(dt * 2f);
        Check(at220.VenomT > 0f, "Virulence: it spreads 60 px further");
        foreach (var x in s) x.Leave("");
    }
}
