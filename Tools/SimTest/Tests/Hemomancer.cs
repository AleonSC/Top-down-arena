using System.Linq;
using System;
using System.IO;
using System.Collections.Generic;
using System.Threading;
using Arena;

// The Hemomancer class.
static partial class Program
{
    // Vein Tether is a beam: it hurts what's on your aim line each tick, so you have to keep it on the enemy.
    static void VeinBeamTest(float dt)
    {
        var flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
        var spawn = typeof(Game).GetMethod("SpawnEnemyAt", flags);
        var queueField = typeof(Game).GetField("spawnQueue", flags);
        int port = nextPort++;
        var host = HostAs(new Session { AutoStart = 2, StartWave = 3 }, port, false, "Healer", Role.Healer, 2, 0, Kit.Hemomancer);
        var client = JoinAs(port, false, "Friend", Role.Dps);
        var s = new[] { host, client };
        WaitForGame(host, client, dt);
        var g = host.Game;
        g.Bot = client.Game.Bot = false;
        Run(s, dt, 8, () => g.State == MatchState.Fighting);
        var me = g.Players[1];
        Check(me.Weapon.Id == WeaponId.VeinTether, "the Hemomancer healer's third weapon is Vein Tether");
        g.DevSetGod(1, true); g.DevSetGod(2, true);
        ((List<EnemyType>)queueField.GetValue(g)).Clear(); ClearSquads(g);
        foreach (var e in g.Enemies.Values) e.Hp = 0f;
        Run(s, dt, 0.2f);
        me.Pos = me.Disp = new V2(600f, 450f);
        var target = (Enemy)spawn.Invoke(g, new object[] { EnemyType.Brute, new V2(800f, 450f), 0f, 0, false });
        target.Hp = target.MaxHp = 1e6f;
        client.Game.Players[2].Pos = new V2(300f, 200f);  // out of the Vein's sharing range
        Func<V2, float, float> Beam = (aimAt, secs) =>
        {
            float before = target.Hp;
            for (int f = 0; f < secs * 60; f++)
            {
                target.FrozenT = 1f; target.FireT = 9f; me.Pos = new V2(600f, 450f);
                host.Poll();
                g.FixedStep(dt, new PlayerInput { Fire = true, AimAt = aimAt });
                g.Update(dt);
                Step(client, dt);
                if (f % 2 == 0) Nap(1);
            }
            return before - target.Hp;
        };
        int bulletsBefore = g.Bullets.Count;
        float onTarget = Beam(target.Pos, 1f);
        bool clientSees = client.Game.Players[1].FiringSeen;
        float offTarget = Beam(new V2(600f, 100f), 1f);  // aimed straight up, away from it
        Console.WriteLine("  vein tether: {0:0} damage in 1 s on target, {1:0} aimed away; no bullets ({2}); the friend sees the beam: {3}", onTarget, offTarget, g.Bullets.Count - bulletsBefore, clientSees);
        Check(onTarget > 30f && offTarget == 0f, "Vein Tether only hurts while you hold the beam on the enemy");
        Check(g.Bullets.Values.All(b => b.Kind != Defs.VeinShot) && clientSees, "it's a beam, not bullets, and other players see it firing");
        target.Pos = new V2(600f + Defs.WeaponOf(WeaponId.VeinTether).Reach + 60f, 450f);
        Check(Beam(target.Pos, 0.5f) == 0f, "the beam doesn't reach past its range");
        target.Pos = new V2(800f, 450f);
        g.DevSetGod(1, false);
        me.Hp = me.MaxHp * 0.5f;
        float hp0 = me.Hp;
        Beam(target.Pos, 1f);
        Console.WriteLine("  vein tether: healed {0:0.0} HP in 1 s", me.Hp - hp0);
        Check(me.Hp > hp0 + 5f, "the beam drains: its damage heals you");
        host.Leave(""); client.Leave("");
    }

    // Leech Tendrils grasp the enemies in an arc in front of you for as long as you hold fire: they're stunned,
    // held for up to 5 s while a blast builds in them; let go early and they burst for what's built, then a 1 s cooldown.
    static void LeechGraspTest(float dt)
    {
        var flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
        var spawn = typeof(Game).GetMethod("SpawnEnemyAt", flags);
        var queueField = typeof(Game).GetField("spawnQueue", flags);
        int port = nextPort++;
        var host = HostAs(new Session { AutoStart = 2, StartWave = 3 }, port, false, "Tank", Role.Tank, 2, 0, Kit.Hemomancer);
        var client = JoinAs(port, false, "Friend", Role.Dps);
        var s = new[] { host, client };
        WaitForGame(host, client, dt);
        var g = host.Game;
        g.Bot = client.Game.Bot = false;
        Run(s, dt, 8, () => g.State == MatchState.Fighting);
        var me = g.Players[1];
        Check(me.Weapon.Id == WeaponId.LeechTendrils && me.Weapon.Name == "Leech Tendrils", "the Hemomancer tank's third weapon is Leech Tendrils");
        g.DevSetGod(1, true); g.DevSetGod(2, true);
        ((List<EnemyType>)queueField.GetValue(g)).Clear(); ClearSquads(g);
        foreach (var e in g.Enemies.Values) e.Hp = 0f;
        Run(s, dt, 0.2f);
        client.Game.Players[2].Pos = new V2(300f, 200f);
        V2 at = new V2(600f, 450f);
        Func<V2, Enemy> Foe = pos =>
        {
            var e = (Enemy)spawn.Invoke(g, new object[] { EnemyType.Grunt, pos, 0f, 0, false });
            e.Hp = e.MaxHp = 1e6f; e.SpawnT = 0f;
            return e;
        };
        // Three in the arc (one off to the side, 30 degrees), one more in the arc but farther, one behind you.
        var a = Foe(at + V2.FromAngle(0f) * 90f);
        var b = Foe(at + V2.FromAngle(0.52f) * 110f);
        var c = Foe(at + V2.FromAngle(-0.3f) * 120f);
        var d = Foe(at + V2.FromAngle(0.1f) * 150f);
        var behind = Foe(at - new V2(90f, 0f));
        var all = new[] { a, b, c, d, behind };
        var hp0 = all.Select(e => e.Hp).ToArray();
        V2 dPos = d.Pos, behindPos = behind.Pos;
        Action<bool, float> Hold = (fire, secs) =>
        {
            for (int f = 0; f < secs * 60; f++)
            {
                me.Pos = at;
                foreach (var e in all) e.FireT = 9f;
                d.Pos = dPos; behind.Pos = behindPos; d.FrozenT = behind.FrozenT = 0.1f;  // these two wait where they are
                host.Poll();
                g.FixedStep(dt, new PlayerInput { Fire = fire, AimAt = at + new V2(300f, 0f) });
                g.Update(dt);
                Step(client, dt);
                if (f % 2 == 0) Nap(1);
            }
        };
        Hold(true, 0.1f);
        V2 bStart = b.Pos;
        Hold(true, 1.9f);
        var dealt = all.Select((e, i) => hp0[i] - e.Hp).ToArray();
        var seen = client.Game.Players[1].Grasp.ToList();
        Console.WriteLine("  leech tendrils: held {0}; damage in 2 s: {1}; the friend sees {2} held", string.Join(",", me.Grasp), string.Join(", ", dealt.Select(x => x.ToString("0"))), seen.Count);
        Check(me.Grasp.Count == 3 && me.Grasp.Contains(a.Id) && me.Grasp.Contains(b.Id) && me.Grasp.Contains(c.Id), "the tendrils grab the three nearest enemies in the arc in front of you");
        Check(dealt[3] == 0f && dealt[4] == 0f && dealt[0] == 0f, "nothing is hurt while the blast builds, a fourth enemy waits for a free tendril, and nothing behind you is touched");
        Check(a.GraspT > 0f && b.Pos.DistanceTo(bStart) < 1f, "held enemies are stunned in place");
        Check(seen.Count == 3 && client.Game.Players[1].GraspCharge.Count == 3 && client.Game.Players[1].GraspCharge[0] > 0.2f, "other players see who the tendrils hold, and how far each has built up");
        Check(g.Bullets.Values.All(x => x.Owner != 1), "the tendrils fire no bullets");
        // Let go early: the share built up (about 2 s of 5) bursts, then a cooldown.
        Hold(false, 0.1f);
        var early = all.Select((e, i) => hp0[i] - e.Hp).ToArray();
        Console.WriteLine("  leech tendrils: released after about 2 s: {0}", string.Join(", ", early.Select(x => x.ToString("0"))));
        Check(me.Grasp.Count == 0 && a.GraspT <= 0.31f, "let go of fire and the tendrils let go");
        Check(early[0] > 20f && early[0] < 40f, "letting go early bursts for the share built up (about 2/5 of 80)");
        Check(me.GraspCd > 0.5f, "a burst starts the cooldown");
        Hold(true, 0.5f);
        Check(me.Grasp.Count == 0, "no new grab while the tendrils recover");
        Hold(true, 0.6f);
        Check(me.Grasp.Count == 3, "after a second they can grab again");
        // The cost: 2% of max health a second while holding, and no heal.
        g.DevSetGod(1, false);
        me.Hp = me.MaxHp * 0.5f;
        float before = me.Hp;
        Hold(true, 1f);
        float lost = before - me.Hp;
        Console.WriteLine("  leech tendrils: lost {0:0.0} HP in 1 s holding three", lost);
        Check(lost > 0.015f * me.MaxHp && lost < 0.03f * me.MaxHp, "holding costs 2% of max health a second, and the drain heals nothing");
        // A held enemy that gets away (pushed far off) slips free.
        a.Pos = at + new V2(400f, 0f);
        Hold(true, 0.3f);
        Check(!me.Grasp.Contains(a.Id) && me.Grasp.Contains(d.Id), "an enemy pulled out of reach slips free and a free tendril grabs the next");
        // Alone in reach, an enemy gets every tendril; held the full 5 s it bursts for all three at full strength.
        foreach (var e in all) if (e != a) e.Hp = 0f;
        a.Pos = at + new V2(90f, 0f);
        me.Hp = me.MaxHp; g.DevSetGod(1, true);
        Hold(false, 0.1f); Hold(false, 1.1f);
        Hold(true, 0.3f);
        float alone0 = a.Hp;
        for (int q = 0; q < 53; q++) { foreach (var e in g.Enemies.Values) if (e != a) e.Hp = 0f; Hold(true, 0.1f); }  // (nothing else joins in)
        float alone = alone0 - a.Hp;
        Console.WriteLine("  leech tendrils: {0:0} damage from a full burst on a lone enemy (all {1} tendrils on it)", alone, Game.TendrilsOn(3, 1, 0));
        Check(Game.TendrilsOn(3, 1, 0) == 3 && alone > 3f * 80f * Might * 0.9f && alone < 3f * 80f * Might * 1.1f, "a full 5 s burst on a lone enemy hits with all three tendrils (3 x 80)");
        Check(me.Grasp.Count == 0 && me.GraspCd > 0f, "the burst lets go and starts the cooldown");
        Check(Game.TendrilsOn(5, 2, 0) == 3 && Game.TendrilsOn(5, 2, 1) == 2 && Game.TendrilsOn(3, 3, 2) == 1, "spare tendrils are shared out, nearest first");
        host.Leave(""); client.Leave("");
    }

    static void HemomancerTest(float dt)
    {
        var flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
        var spawn = typeof(Game).GetMethod("SpawnEnemyAt", flags);
        var cast = typeof(Game).GetMethod("HostAbility", flags);
        var price = typeof(Game).GetMethod("BloodDamageMult", flags);
        var hurt = typeof(Game).GetMethod("HurtEnemy", flags);

        Check(Defs.Weapon(Role.Tank, Kit.Hemomancer, 0).Name == "Blood Lash" && Defs.Weapon(Role.Healer, Kit.Hemomancer, 0).Name == "Transfusion Darts"
            && Defs.Weapon(Role.Dps, Kit.Hemomancer, 2).Name == "Blood Brawler" && Defs.Weapon(Role.Dps, Kit.Ninja, 2).Name == "Dragon Fang Kunai"
            && Defs.Weapon(Role.Healer, Kit.Soldier, 1).Name == "Revolver" && Defs.Weapon(Role.Tank, Kit.Knight, 1).Name == "Lance",
            "Hemomancer weapons sit in the role/class tables without shifting the others");
        Check(Upgrades.FirstAbility(Role.Healer, Kit.Hemomancer, 2) == AbilityId.Martyr && Upgrades.FirstAbility(Role.Dps, Kit.Ninja, 0) == AbilityId.ShadowStep
            && Upgrades.Ultimate(Role.Dps, Kit.Hemomancer) == AbilityId.CrimsonHarvest && Upgrades.Ultimate(Role.Healer, Kit.Ninja) == AbilityId.BlossomStorm
            && Upgrades.Ultimate(Role.Tank, Kit.Hemomancer) == AbilityId.VeinTithe && Defs.KitName(Kit.Hemomancer) == "Hemomancer" && Defs.KitName(Kit.Elementalist) == "Elementalist",
            "Hemomancer abilities and ultimates map to the right role and class");

        int port = nextPort++;
        var host = HostAs(new Session { AutoStart = 2, StartWave = 3 }, port, false, "Tank", Role.Tank, 0, 0, Kit.Hemomancer);
        var client = JoinAs(port, false, "Healer", Role.Healer, 0, 0, Kit.Hemomancer);
        var s = new[] { host, client };
        WaitForGame(host, client, dt);
        var g = host.Game;
        Run(s, dt, 6, () => g.State == MatchState.Fighting);
        var hp = g.Players[1];
        var cp = g.Players[2];
        cp.Stats.AuraHealMult = 9f / Game.AuraHealAt(cp, cp.Pos + new V2(40f, 0f));  // the checks below were tuned to the flat 9 HP/s aura; the friend stands 40 px off
        g.DevSetGod(1, true); g.DevSetGod(2, true);
        Check(hp.Kit == Kit.Hemomancer && Math.Abs(hp.MaxHp - Defs.Get(Role.Tank).Hp) < 0.5f && Math.Abs(hp.Speed - Defs.Get(Role.Tank).Speed) < 0.5f,
            "Hemomancers have full health and normal speed");

        var keep = new HashSet<Enemy>();
        Action clear = () => { foreach (var e in g.Enemies.Values) if (!keep.Contains(e)) e.Hp = 0f; };
        Func<V2, Enemy> dummy = at => { var e = (Enemy)spawn.Invoke(g, new object[] { EnemyType.Brute, at, 0f, 0, false }); e.Hp = e.MaxHp = 1e6f; keep.Add(e); return e; };
        Action<float> run = secs => Run(s, dt, secs, null, () => { clear(); foreach (var e in keep) e.FrozenT = 5f; });
        Action<AbilityId, V2> use = (ability, at) => { g.ShowcaseSetAbility(ability); hp.Slots[0].Charges = 1; cast.Invoke(g, new object[] { 1, 0, at, true }); };
        Action<int, float> place = (id, x) => { var q = (id == 1 ? host : client).Game.Me; q.Pos = q.Disp = new V2(x, 450f); };
        clear(); run(0.3f);

        // Health costs: a share of max health, never below 1.
        hp.Hp = hp.MaxHp * 0.5f;
        float h0 = hp.Hp;
        use(AbilityId.Exsanguinate, hp.Pos);
        float paid = h0 - hp.Hp;
        Console.WriteLine("  exsanguinate: paid {0:0.0} of {1:0} max", paid, hp.MaxHp);
        Check(Math.Abs(paid - hp.MaxHp * 0.1f) < 0.5f, "a Hemomancer ability costs its share of max health");
        // The blood floor: a cost stops at 20% of max health, and what it can't pay goes on the cooldown (use() casts
        // without spending the charge, so the Timer holds only what the floor added).
        float floorHp = hp.MaxHp * Game.HemoFloor, cdBase = g.Cooldown(hp, 0);
        hp.Hp = floorHp; hp.Slots[0].Timer = 0f;
        use(AbilityId.Exsanguinate, hp.Pos);
        float cdFloor = hp.Slots[0].Timer;
        Check(Math.Abs(hp.Hp - floorHp) < 0.01f && !hp.Downed, "a health cost stops at the blood floor (20% of max health)");
        Check(Math.Abs(cdFloor - cdBase) < 0.05f, "cast at the floor (nothing paid), the cooldown doubles (+" + cdFloor + " on " + cdBase + ")");
        hp.Hp = floorHp + hp.MaxHp * 0.05f; hp.Slots[0].Timer = 0f;
        use(AbilityId.Exsanguinate, hp.Pos);
        float cdHalf = hp.Slots[0].Timer;
        Console.WriteLine("  blood floor: cooldown {0:0.0} s, +{1:0.0} half paid, +{2:0.0} at the floor", cdBase, cdHalf, cdFloor);
        Check(Math.Abs(hp.Hp - floorHp) < 0.01f && Math.Abs(cdHalf - 0.5f * cdBase) < 0.05f, "half paid, the cooldown is half again as long");
        hp.Hp = hp.MaxHp; hp.Slots[0].Timer = 0f;
        use(AbilityId.Exsanguinate, hp.Pos);
        Check(hp.Slots[0].Timer == 0f, "paid in full, nothing is added to the cooldown");
        hp.Slots[0].Timer = 0f;

        // Blood Shell: a toggle, free to raise; stops bullets and enemies at its skin; each bullet costs you and heals allies inside.
        place(1, 500f); place(2, 540f); run(0.3f);
        hp.Hp = hp.MaxHp * 0.5f; cp.Hp = cp.MaxHp * 0.5f;
        float s0 = hp.Hp, cAlly0 = cp.Hp;
        use(AbilityId.BloodShell, hp.Pos);
        Check(hp.ShellOn && hp.Hp == s0 && hp.ShieldHp == 0f, "Blood Shell costs nothing to raise and doesn't shield");
        var inside = dummy(hp.Pos + new V2(40f, 0f));
        run(0.3f);
        float want = Game.ShellRadius + inside.Radius - 1f;
        Console.WriteLine("  blood shell: enemy put out to {0:0} (skin at {1:0})", inside.Pos.DistanceTo(hp.Pos), Game.ShellRadius + inside.Radius);
        Check(inside.Pos.DistanceTo(hp.Pos) >= want, "enemies can't be inside the shell: one in it is put out at the skin");
        g.Bullets[900001] = new Bullet { Id = 900001, Kind = 10, Pos = hp.Pos + new V2(0f, -220f), Vel = new V2(0f, 300f), Life = 3f, Radius = 4f, Dmg = 5f };
        float prevHp = hp.Hp, maxDrop = 0f;
        Run(s, dt, 1f, null, () => { clear(); foreach (var e in keep) e.FrozenT = 5f; maxDrop = Math.Max(maxDrop, prevHp - hp.Hp); prevHp = hp.Hp; });
        Console.WriteLine("  blood shell: one bullet cost {0:0.0}, ally gained {1:0.0}", maxDrop, cp.Hp - cAlly0);
        Check(!g.Bullets.ContainsKey(900001) && Math.Abs(maxDrop - hp.MaxHp * 0.04f) < 0.6f, "a bullet stops at the skin and costs 4% of your max health");
        Check(cp.Hp - cAlly0 >= 3.5f && cp.Hp - cAlly0 < 20f && hp.ShellOn, "an ally inside heals when it stops a bullet, and the shell stays up");
        float d0 = hp.Hp;
        Run(s, dt, 2f, null, () => { clear(); foreach (var e in keep) e.FrozenT = 5f; });
        float up = hp.Hp - d0;
        use(AbilityId.BloodShell, hp.Pos);
        run(0.2f);
        Check(!hp.ShellOn, "pressing again brings the shell down");
        float dDown = hp.Hp;
        run(2f);
        float free = hp.Hp - dDown;  // what the same 2 s does with the shell down (regen, heals)
        Console.WriteLine("  blood shell: {0:0.0} in 2 s standing vs {1:0.0} with it down", up, free);
        Check(free - up > 1.5f && free - up < 5f, "a standing shell bleeds you slowly (about 3 in 2 s)");
        hp.Hp = hp.MaxHp * Game.ShellPopFrac + 1f;
        use(AbilityId.BloodShell, hp.Pos);
        var near = dummy(hp.Pos + new V2(Game.ShellRadius + 30f, 0f));
        run(0.2f);
        float before = near.Pos.DistanceTo(hp.Pos);
        g.Bullets[900002] = new Bullet { Id = 900002, Kind = 10, Pos = hp.Pos + new V2(0f, -220f), Vel = new V2(0f, 300f), Life = 3f, Radius = 4f, Dmg = 5f };
        run(1f);
        Console.WriteLine("  blood shell: burst with {0:0} of {1:0} health, an enemy at the skin was thrown {2:0} px", hp.Hp, hp.MaxHp, near.Pos.DistanceTo(hp.Pos) - before);
        Check(!hp.ShellOn && hp.Hp <= hp.MaxHp * Game.ShellPopFrac + 8f, "it bursts when your health falls to a third");
        Check(near.Pos.DistanceTo(hp.Pos) > before + 60f, "the burst throws nearby enemies back");
        keep.Remove(inside); keep.Remove(near); inside.Hp = near.Hp = 0f;
        run(0.2f);

        // Blood Price: up to +40% at the blood floor (20% health).
        hp.Hp = hp.MaxHp;
        float full = (float)price.Invoke(g, new object[] { hp });
        hp.Hp = hp.MaxHp * Game.HemoFloor;
        float low = (float)price.Invoke(g, new object[] { hp });
        hp.Hp = hp.MaxHp * 0.6f;
        float mid = (float)price.Invoke(g, new object[] { hp });
        Console.WriteLine("  blood price: x{0:0.00} full, x{1:0.00} at 60%, x{2:0.00} at 20%", full, mid, low);
        Check(Math.Abs(full - Might) < 0.01f && Math.Abs(mid - 1.2f * Might) < 0.01f && Math.Abs(low - 1.4f * Might) < 0.01f, "Blood Price: 15% more damage, and up to 40% more again the lower your health");
        hp.Hp = hp.MaxHp; hp.Role = Role.Wildcard;
        float wild = (float)price.Invoke(g, new object[] { hp });
        hp.Role = Role.Tank;
        Check(Math.Abs(wild - 1f) < 0.01f, "a Wildcard gets no Blood Price, flat bonus included (x" + wild.ToString("0.00") + ")");

        // No wounds (owner Nov 26): a Hemomancer's hits leave no wound, so heals can always bring it back to full.
        var damage = typeof(Game).GetMethod("Damage", flags);
        g.DevSetGod(1, false);
        hp.Hp = hp.MaxHp; hp.Wound = 0f; hp.InvulnT = 0f;
        float hitHp = hp.Hp;
        damage.Invoke(g, new object[] { hp, 30f, "Test" });
        Console.WriteLine("  no wounds: lost {0:0.0}, wound {1:0.0}", hitHp - hp.Hp, hp.Wound);
        Check(hp.Hp < hitHp && hp.Wound == 0f && Math.Abs(hp.HealCap - hp.MaxHp) < 0.01f, "a Hemomancer takes no wounds");
        hp.Hp = hp.MaxHp; hp.InvulnT = 0f;
        g.DevSetGod(1, true);

        // No lifesteal (owner Nov 26): hits don't heal; the class's kills drop its own health orbs instead.
        place(1, 500f); run(0.2f);
        var d1 = dummy(new V2(900f, 450f));
        hp.Hp = hp.MaxHp * 0.5f;
        float hBefore = hp.Hp, eBefore = d1.Hp;
        hurt.Invoke(g, new object[] { d1, 100f, 1 });
        float dealt = eBefore - d1.Hp, healed = hp.Hp - hBefore;
        Console.WriteLine("  no lifesteal: dealt {0:0.0} (Blood Price at half health), healed {1:0.00}", dealt, healed);
        Check(dealt > 120f && Math.Abs(healed) < 0.01f, "Hemomancer hits don't heal it (no lifesteal)");

        // Blood Wall: a toggle that lays a wall behind you as you walk. It stops enemy shots and enemies (who bleed against
        // it), drains 1% of max health a second doubling every 4 s, and ends at the blood floor; the cooldown starts when it ends.
        {
            var shoot = typeof(Game).GetMethod("SpawnBullet", flags);
            hp.Hp = hp.MaxHp;
            place(1, 400f); place(2, 1400f); run(0.2f);  // (the healer well away: a healer's aura is what stretches the wall)
            float w0 = hp.Hp;
            use(AbilityId.BloodWall, hp.Pos);
            Check(hp.BloodWallOn && hp.Hp == w0, "Blood Wall opens on a press and costs nothing up front");
            run(0.5f);  // standing still lays nothing
            int still = g.Zones.Values.Count(z => z.Kind == ZoneKind.BloodWall);
            Run(s, dt, 2f, null, () => { clear(); foreach (var e in keep) e.FrozenT = 5f; hp.Pos = new V2(Math.Min(700f, hp.Pos.X + 150f * dt), 450f); });
            var nodes = g.Zones.Values.Where(z => z.Kind == ZoneKind.BloodWall && z.Owner == 1).OrderBy(z => z.Id).ToList();
            bool chained = nodes.Skip(1).All(z => (int)z.Aim == nodes[nodes.IndexOf(z) - 1].Id) && nodes.All(z => Math.Abs(z.Pos.Y - 450f) < 0.5f);
            run(0.2f);
            bool seenWall = client.Game.Players[1].BloodWallOn && client.Game.Zones.Values.Count(z => z.Kind == ZoneKind.BloodWall) >= nodes.Count - 2;
            Console.WriteLine("  blood wall: {0} nodes standing still, {1} after walking 300 px; chained {2}; the healer sees it {3}", still, nodes.Count, chained, seenWall);
            Check(still == 0 && nodes.Count >= 22 && nodes.Count <= 26 && chained, "Blood Wall lays a node every 12 px as you walk, none standing still, each linked to the one before");
            Check(seenWall, "other players see the wall and that it's up");

            // An enemy shot crossing it stops there, red aimed shots too.
            hp.Pos = new V2(800f, 600f);
            var shot = (Bullet)shoot.Invoke(g, new object[] { Defs.BigShot, new V2(550f, 350f), new V2(0f, 260f), 0f, 5f, 8f, 0, false, 0f });
            var aimed = (Bullet)shoot.Invoke(g, new object[] { Defs.StunShot, new V2(500f, 360f), new V2(0f, 260f), 0f, 5f, 8f, 0, false, 0f });
            bool splashed = false;
            float shotY = 0f;
            Run(s, dt, 0.8f, null, () => { clear(); foreach (var e in keep) e.FrozenT = 5f; hp.Pos = new V2(800f, 600f);
                Bullet sb; if (g.Bullets.TryGetValue(shot.Id, out sb)) shotY = sb.Pos.Y;
                splashed |= client.Game.Effects.Exists(e => e.Kind == FxKind.WallSplash); });
            Console.WriteLine("  blood wall: the shot got to y {0:0}; the healer saw the splash {1}", shotY, splashed);
            bool stopped = !g.Bullets.ContainsKey(shot.Id) && !g.Bullets.ContainsKey(aimed.Id) && shotY < 450f && splashed;
            Check(stopped, "enemy shots stop on the wall (with a splash), aimed shots too");

            // An enemy can't stand in it (pushed back out the side it came from) and bleeds while against it.
            var foe = dummy(new V2(600f, 446f));
            float wf0 = foe.Hp;
            run(1f);
            float bled = wf0 - foe.Hp;
            Console.WriteLine("  blood wall: the enemy was pushed to y {0:0.0}, bled {1:0.0} in 1 s against it", foe.Pos.Y, bled);
            Check(foe.Pos.Y <= 450f - Game.WallHalf - foe.Radius + 0.1f, "an enemy on the wall is pushed back out the side it came from");
            Check(bled > 9f && bled < 16f, "an enemy pressed against the wall bleeds about 12 a second");
            keep.Remove(foe); foe.Hp = 0f;

            // The drain ramps: 1% of max a second, doubling every 4 s.
            hp.DevGod = false;
            hp.Hp = hp.MaxHp;
            float wc0 = hp.BloodWallClock, h1 = hp.Hp;
            run(2f);
            float wc1 = hp.BloodWallClock, wantW = hp.MaxHp * 0.01f * 4f / (float)Math.Log(2) * ((float)Math.Pow(2, wc1 / 4f) - (float)Math.Pow(2, wc0 / 4f));
            float lost = h1 - hp.Hp;
            Console.WriteLine("  blood wall: drained {0:0.0} from {1:0.0} s to {2:0.0} s (ramp says {3:0.0})", lost, wc0, wc1, wantW);
            Check(Math.Abs(lost - wantW) < wantW * 0.2f + 1f, "Blood Wall drains 1% of max health a second, doubling every 4 s");
            hp.DevGod = true;

            // A second press stops it; the cooldown starts then, and what was laid stands out its 6 s.
            hp.Slots[0].Charges = 0;
            cast.Invoke(g, new object[] { 1, 0, hp.Pos, false });
            int left = g.Zones.Values.Count(z => z.Kind == ZoneKind.BloodWall);
            Check(!hp.BloodWallOn && hp.Slots[0].Timer > 7f && left > 0, "pressing Blood Wall again stops it, the cooldown starts then, and the wall stays");
            run(6.2f);
            Check(!g.Zones.Values.Any(z => z.Kind == ZoneKind.BloodWall), "the wall crumbles after 6 s");

            // Ride the ramp too long and it ends at the blood floor instead of downing you.
            hp.Hp = hp.MaxHp;
            use(AbilityId.BloodWall, hp.Pos);
            hp.Slots[0].Charges = 0;  // (the charge the cast spent)
            hp.DevGod = false;
            hp.BloodWallClock = 28f;  // 128%/s
            run(1f);
            Check(!hp.Downed && !hp.BloodWallOn && Math.Abs(hp.Hp - hp.MaxHp * Game.HemoFloor) < 0.5f && hp.Slots[0].Timer > 7f, "the ramp stops at the blood floor (20%), never downing you, and the wall ends there");
            hp.Hp = hp.MaxHp;
            hp.DevGod = true;
            hp.Slots[0].Timer = 0f;
            place(2, 540f);  // (the healer back where the tests after this expect them)
            run(0.3f);
        }

        // Exsanguinate: pulls enemies in and drains them into you.
        place(1, 700f); run(0.2f);
        hp.Hp = hp.MaxHp * 0.5f;
        float dist0 = d1.Pos.DistanceTo(hp.Pos);
        float dHp0 = d1.Hp;
        use(AbilityId.Exsanguinate, hp.Pos);
        float hpCast = hp.Hp;
        run(0.4f);  // hooked: held where it stood, nothing drained yet
        float distHook = d1.Pos.DistanceTo(hp.Pos);
        float hookHeal = hp.Hp - hpCast, hookDrain = dHp0 - d1.Hp;
        bool stunned = d1.GraspT > 0f, notYet = hookHeal < 5f && hookDrain < 5f;  // (nothing but a trickle of regen)
        bool clientFx = client.Game.Effects.Exists(f => f.Kind == FxKind.Exsanguinate && (int)f.Pos2.X == d1.Id);
        run(0.7f);  // yanked in and landed
        float hpAfter = hp.Hp - hpCast, touch = d1.Radius + hp.Def.BodyR + 5f;
        Console.WriteLine("  exsanguinate: dummy {0:0} -> {1:0} (hooked) -> {2:0} px (touching at {3:0}); healed {4:0.0} on landing; drained {5:0}",
            dist0, distHook, d1.Pos.DistanceTo(hp.Pos), touch, hpAfter, dHp0 - d1.Hp);
        Console.WriteLine("  hooked: stunned {0}, healed {1:0.0} and drained {2:0.0} so far, client fx {3}", stunned, hookHeal, hookDrain, clientFx);
        Check(Math.Abs(distHook - dist0) < 2f && stunned && notYet && clientFx, "Exsanguinate hooks enemies in range and holds them, stunned, before the yank (the client sees the tendril)");
        Check(d1.Pos.DistanceTo(hp.Pos) < touch + 3f && hpAfter >= 19.9f && dHp0 - d1.Hp >= 19.9f, "Exsanguinate yanks enemies in to touching you and drains 20 from each as it lands");
        Check(d1.ReelBy == 0, "the reel lets go once it lands");
        var jug = (Enemy)spawn.Invoke(g, new object[] { EnemyType.Thunderhead, hp.Pos + new V2(0f, 150f), 0f, 0, false });
        jug.Hp = jug.MaxHp = 1e6f; keep.Add(jug); run(0.2f);
        V2 jug0 = jug.Pos; float jugHp = jug.Hp;
        use(AbilityId.Exsanguinate, hp.Pos);
        run(1.1f);
        Console.WriteLine("  exsanguinate on a Thunderhead: moved {0:0.0} px, drained {1:0}", jug.Pos.DistanceTo(jug0), jugHp - jug.Hp);
        Check(jug.Pos.DistanceTo(jug0) < 3f && jugHp - jug.Hp >= 19.9f, "a heavy enemy isn't yanked in, but is still drained");
        keep.Remove(jug); jug.Hp = 0f; run(0.1f);

        // Blood Gift: the most hurt ally heals twice what you paid.
        place(1, 600f); place(2, 700f); run(0.3f);
        hp.Hp = hp.MaxHp; cp.Hp = cp.MaxHp * 0.2f;
        float c0 = cp.Hp;
        use(AbilityId.BloodGift, hp.Pos);
        float gave = hp.MaxHp - hp.Hp;
        Console.WriteLine("  blood gift: paid {0:0}, ally healed {1:0}", gave, cp.Hp - c0);
        Check(Math.Abs(gave - hp.MaxHp * 0.25f) < 0.5f && Math.Abs(cp.Hp - c0 - Math.Min(gave * 2f, cp.MaxHp - c0)) < 1f, "Blood Gift pays 25% of your health and the most hurt ally heals twice that");

        // Martyr: revives a downed ally anywhere.
        place(2, 1400f); run(0.3f);
        cp.Hp = 0f; cp.Downed = true;
        hp.Hp = hp.MaxHp;
        use(AbilityId.Martyr, new V2(1400f, 450f));
        run(0.3f);
        Check(!cp.Downed && Math.Abs(cp.Hp - cp.MaxHp * 0.5f) < 2f && !client.Game.Me.Downed && Math.Abs(hp.Hp - hp.MaxHp * 0.6f) < 0.5f,
            "Martyr spends 40% of your health to revive a downed ally across the arena at 50%");
        Check(g.Effects.Exists(e => e.Kind == FxKind.MartyrCast && (int)e.Radius % 10 == 1 && e.Pos2.DistanceTo(cp.Pos) < 5f) || client.Game.Effects.Exists(e => e.Kind == FxKind.MartyrCast),
            "a Martyr revive plays the Martyr cast effect at the ally (Radius 1)");

        // Arterial Spray: a toggle; the jet hurts what's in front of you (not behind), drains 4% of max health a second,
        // and its cooldown starts when it stops; it sputters out at 15% health.
        place(1, 500f); run(0.2f);
        d1.Pos = new V2(620f, 450f);
        var back = dummy(new V2(380f, 450f));
        hp.Hp = hp.MaxHp; hp.Aim = 0f;
        float sp0 = d1.Hp, b0s = back.Hp;
        use(AbilityId.ArterialSpray, new V2(700f, 450f));
        bool sprayed = hp.SprayOn;
        Run(s, dt, 1f, null, () => { clear(); foreach (var e in keep) e.FrozenT = 5f; hp.Aim = 0f; });
        float sprayDealt = sp0 - d1.Hp, drained = hp.MaxHp - hp.Hp;
        bool seenSpray = client.Game.Players[1].SprayOn;
        Console.WriteLine("  arterial spray: {0:0.0} to the enemy in front, {1:0.0} behind, you drained {2:0.0} in 1 s; the friend sees it {3}", sprayDealt, b0s - back.Hp, drained, seenSpray);
        Check(sprayed && seenSpray && sprayDealt > 27f * Might && sprayDealt < 40f * Might && b0s - back.Hp < 0.01f, "Arterial Spray hurts what's in the jet (about 30 a second), not what's behind you");
        Check(drained > hp.MaxHp * 0.03f && drained < hp.MaxHp * 0.05f, "Arterial Spray drains about 4% of your max health a second");
        hp.Slots[0].Charges = 0;  // (the charge the cast spent)
        cast.Invoke(g, new object[] { 1, 0, new V2(700f, 450f), false });
        Check(!hp.SprayOn && hp.Slots[0].Timer > 7f, "pressing Arterial Spray again closes the vein, and the cooldown starts then");
        hp.Hp = hp.MaxHp * (Game.SprayFloor + 0.01f);
        use(AbilityId.ArterialSpray, new V2(700f, 450f));
        run(0.6f);
        Check(!hp.SprayOn && hp.Hp >= hp.MaxHp * Game.SprayFloor - 0.5f, "Arterial Spray sputters out at 15% health");
        keep.Remove(back); back.Hp = 0f;

        // Blood Debt: health drops to 25%, kills pay it back, and what's unpaid when the time runs out is lost.
        hp.Hp = hp.MaxHp;
        use(AbilityId.BloodDebt, hp.Pos);
        Console.WriteLine("  blood debt: health {0:0} of {1:0}, owed {2:0}, {3:0.0} s", hp.Hp, hp.MaxHp, hp.Debt, hp.DebtT);
        Check(Math.Abs(hp.Hp - hp.MaxHp * Game.DebtFloor) < 0.5f && Math.Abs(hp.Debt - hp.MaxHp * 0.75f) < 0.5f && Math.Abs(hp.DebtT - Game.DebtTime) < 0.05f,
            "Blood Debt drops you to 25% health and owes you the rest for 8 s");
        float owed0 = hp.Debt;
        var grunt = (Enemy)spawn.Invoke(g, new object[] { EnemyType.Grunt, new V2(700f, 300f), 0f, 0, false });
        grunt.SpawnT = 0f;
        hurt.Invoke(g, new object[] { grunt, 1e5f, 1 });
        run(0.1f);
        Console.WriteLine("  blood debt: a Grunt kill repaid {0:0.0} (4% is {1:0.0}); client sees owed {2:0}", owed0 - hp.Debt, hp.MaxHp * 0.04f, client.Game.Players[1].Debt);
        Check(Math.Abs(owed0 - hp.Debt - hp.MaxHp * 0.04f) < 0.3f && Math.Abs(client.Game.Players[1].Debt - hp.Debt) < 1f, "a Grunt kill repays 4% of your max health, and the debt is replicated");
        Check(g.Effects.Exists(e => e.Kind == FxKind.DebtCoin) || client.Game.Effects.Exists(e => e.Kind == FxKind.DebtCoin), "a repayment throws blood coins into the bar");
        hp.DebtT = 0.05f;
        run(0.2f);
        Check(hp.Debt == 0f && hp.DebtT == 0f && (g.Effects.Exists(e => e.Kind == FxKind.DebtSettle && e.Pos2.Y < 0.5f) || client.Game.Effects.Exists(e => e.Kind == FxKind.DebtSettle)),
            "when the window runs out, what's still owed is lost (a forfeit)");
        hp.Hp = hp.MaxHp;
        use(AbilityId.BloodDebt, hp.Pos);
        hp.Debt = 2f;
        var grunt2 = (Enemy)spawn.Invoke(g, new object[] { EnemyType.Grunt, new V2(700f, 300f), 0f, 0, false });
        grunt2.SpawnT = 0f;
        hurt.Invoke(g, new object[] { grunt2, 1e5f, 1 });
        run(0.1f);
        Check(hp.Debt == 0f && hp.DebtT > Game.DebtTime + 1.5f, "paying the debt in full keeps the lifesteal 2 s longer");
        float lh = hp.Hp = hp.MaxHp * 0.5f; float le = d1.Hp;
        hurt.Invoke(g, new object[] { d1, 50f, 1 });
        Console.WriteLine("  blood debt: lifesteal healed {0:0.00} of {1:0.0} dealt", hp.Hp - lh, le - d1.Hp);
        Check(Math.Abs(hp.Hp - lh - (le - d1.Hp) * 0.15f) < 0.05f, "while Blood Debt runs, hits heal 15% instead of 3%");
        hp.DebtT = 0f; hp.Debt = 0f;

        // Vein Rush: 10% health, everything on the path is cut and pays back 2% each, a slowing trail is left behind.
        place(1, 500f); run(0.2f);
        d1.Pos = new V2(640f, 450f);
        var d2 = dummy(new V2(700f, 462f));
        var off = dummy(new V2(640f, 600f));
        hp.Hp = hp.MaxHp * 0.5f;
        float r1 = d1.Hp, r2 = d2.Hp, r3 = off.Hp, rh = hp.Hp;
        g.Zones.Clear();
        use(AbilityId.VeinRush, new V2(780f, 450f));
        float net = hp.Hp - rh;
        int trails = g.Zones.Values.Count(z => z.Kind == ZoneKind.VeinTrail);
        float expect = -hp.MaxHp * 0.1f + 2f * hp.MaxHp * 0.02f;
        Console.WriteLine("  vein rush: cut {0:0.0} and {1:0.0}, missed {2:0.0}; net health {3:+0.0;-0.0} (cost and refunds alone {4:+0.0;-0.0}); {5} trail pools", r1 - d1.Hp, r2 - d2.Hp, r3 - off.Hp, net, expect, trails);
        Check(r1 - d1.Hp >= 25f && r2 - d2.Hp >= 25f && r3 - off.Hp < 0.01f && hp.InvulnT > 0.2f, "Vein Rush cuts every enemy on its path (25 each) and you're untouchable");
        Check(net > expect - 0.1f && net < expect + 3f, "Vein Rush costs 10% and each enemy cut gives back 2% of your max health");
        Check(trails >= 6 && g.Zones.Values.All(z => z.Kind != ZoneKind.VeinTrail || z.Def.Slow > 0.25f), "Vein Rush leaves a trail of blood that slows enemies");
        keep.Remove(d2); keep.Remove(off); d2.Hp = off.Hp = 0f;
        d1.BleedT = 0f; d1.BleedDps = 0f;  // (the cut's bleed would add to the next test's numbers)

        // Vein Rush drawn: the pool makes you untouchable and closing it for free takes that away; the rush follows the drawn line
        // (a hook round to an enemy the straight line would miss), cutting each enemy on it once, and the line is capped at 720 px.
        var veinHost = typeof(Game).GetMethod("HostVein", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        place(1, 500f); run(0.2f);
        g.ShowcaseSetAbility(AbilityId.VeinRush); hp.Slots[0].Charges = 1; hp.InvulnT = 0f;
        veinHost.Invoke(g, new object[] { hp, (byte)0, 0, null });
        bool pooled = hp.VeinPoolT > 2f && hp.InvulnT > 2f;
        veinHost.Invoke(g, new object[] { hp, (byte)1, 0, null });
        Check(pooled && hp.VeinPoolT == 0f && hp.InvulnT == 0f, "Vein Rush's pool makes you untouchable while you draw, and closing it for free ends that");
        g.Zones.Clear();
        var onHook = dummy(new V2(640f, 300f));
        var offHook = dummy(new V2(640f, 450f));
        float vh1 = onHook.Hp, vh2 = offHook.Hp, hpBefore = hp.Hp;
        var hook = new List<V2>();
        for (int i = 1; i <= 12; i++) hook.Add(new V2(500f + 140f * i / 12f, 450f - 150f * i / 12f));  // up and right, over the second dummy's head
        for (int i = 1; i <= 60; i++) hook.Add(new V2(640f + 15f * i, 300f));  // then on far past the 720 px of vein
        veinHost.Invoke(g, new object[] { hp, (byte)0, 0, null });
        veinHost.Invoke(g, new object[] { hp, (byte)2, 0, hook });
        int pools = g.Zones.Values.Count(z => z.Kind == ZoneKind.VeinTrail);
        Console.WriteLine("  vein rush drawn: on the line {0:0.0}, off it {1:0.0}; {2} trail pools; health {3:+0.0;-0.0}", vh1 - onHook.Hp, vh2 - offHook.Hp, pools, hp.Hp - hpBefore);
        Check(vh1 - onHook.Hp >= 25f && vh1 - onHook.Hp < 60f && vh2 - offHook.Hp < 0.01f, "a drawn Vein Rush cuts what's on the line you drew (once), not what's on the straight line");
        Check(pools >= 19 && pools <= 22 && hp.InvulnT > 0.45f && hp.VeinPoolT == 0f, "the drawn line is capped at 720 px, leaves its trail all along it, and you're untouchable for the rush");
        keep.Remove(onHook); keep.Remove(offHook); onHook.Hp = offHook.Hp = 0f;

        // ...and on a guest's own game: open the pool, draw toward the cursor, press again; you ride the line and the host cuts along it.
        var cg = client.Game; var cme = cg.Me; V2 guestWas = cme.Pos;
        Func<string, System.Reflection.MethodInfo> gm2 = n => typeof(Game).GetMethod(n, System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        place(2, 300f); run(0.2f);
        cme.Slots[0].Id = cp.Slots[0].Id = AbilityId.VeinRush; cme.Slots[0].Charges = cp.Slots[0].Charges = 1; cme.Slots[0].Timer = cp.Slots[0].Timer = 0f;
        var onGuest = dummy(new V2(520f, 450f));
        float gh = onGuest.Hp;
        gm2("OpenVein").Invoke(cg, new object[] { cme, 0 });
        for (int i = 0; i < 30; i++) gm2("LocalVeinDraw").Invoke(cg, new object[] { cme, new V2(700f, 450f), false, 1f / 60f });
        float drawn = Game.InkLength(cme.Pos, cg.VeinRoute);
        gm2("ReleaseVein").Invoke(cg, new object[] { cme });
        run(0.5f);
        Console.WriteLine("  vein rush guest: drew {0:0} px, ended at x {1:0}, cut {2:0.0}, slot charges {3}", drawn, cme.Pos.X, gh - onGuest.Hp, cme.Slots[0].Charges);
        Check(drawn > 380f && cg.VeinDrawSlot < 0 && Math.Abs(cme.Pos.X - 700f) < 20f && gh - onGuest.Hp >= 25f && cme.Slots[0].Charges == 0,
            "a guest draws the vein, rides the line on their own game, and the host cuts along it");
        keep.Remove(onGuest); onGuest.Hp = 0f;
        cme.Slots[0].Id = cp.Slots[0].Id = AbilityId.None; cme.Pos = cme.Disp = guestWas; g.Zones.Clear(); run(0.2f);
        foreach (var e in g.Enemies.Values) { e.BleedT = 0f; e.BleedDps = 0f; }  // (the guest's line ran through the first dummy too)

        // ...and teammates see the vein as it's drawn: the host draws, the guest's screen gets the line; closing it takes it away.
        place(1, 500f); run(0.2f);
        g.ShowcaseSetAbility(AbilityId.VeinRush); hp.Slots[0].Charges = 1;
        gm2("OpenVein").Invoke(g, new object[] { hp, 0 });
        for (int i = 0; i < 12; i++) gm2("LocalVeinDraw").Invoke(g, new object[] { hp, new V2(800f, 450f), false, 1f / 60f });
        run(0.1f);
        List<V2> seen;
        int seenN = cg.VeinLines.TryGetValue(1, out seen) ? seen.Count : 0;
        bool poolSeen = cg.Players[1].VeinPoolT > 0f;
        gm2("CancelVein").Invoke(g, new object[] { hp });
        run(0.1f);
        Console.WriteLine("  vein rush seen by a teammate: {0} points, pool {1}; after closing: {2}", seenN, poolSeen, cg.VeinLines.ContainsKey(1));
        Game.VeinFade fading;
        bool fades = cg.VeinFades.TryGetValue(1, out fading) && fading.Line.Count >= 5 && cg.AnimT - fading.At < Game.VeinFadeTime + 0.2f;
        Check(seenN >= 5 && poolSeen && !cg.VeinLines.ContainsKey(1) && fades, "teammates see the pool and the vein as it's drawn; once the pool closes it fades out");
        g.Zones.Clear();

        // Blood Brawler: with no enemy under the cursor a press does nothing and costs nothing (the string itself: suite bloodbrawler).
        g.Bullets.Clear();
        hp.Hp = 50f;
        hp.Weapon = Defs.Weapon(Role.Dps, Kit.Hemomancer, 2);
        hp.AimAt = hp.Pos + new V2(0f, -2000f);
        typeof(Game).GetMethod("FireVolley", flags).Invoke(g, new object[] { hp, 0f, 0 });
        Check(Math.Abs(hp.Hp - 50f) < 0.01f && !g.Bullets.Values.Any(b => b.Kind == Defs.BloodBrawlerShot), "a Blood Brawler press with no enemy under the cursor does nothing");

        // Implosion: the enemy you click collapses (34), enemies against it take 15 and are pulled in;
        // an extra projectile collapses one more enemy nearby (60%). Nothing under the cursor, nothing fires.
        hp.Hp = hp.MaxHp;
        place(1, 600f); run(0.2f);
        hp.Weapon = Defs.Weapon(Role.Dps, Kit.Hemomancer, 1);
        var i2 = dummy(d1.Pos + new V2(0f, d1.Radius * 2f + 20f));
        var i3 = dummy(d1.Pos + new V2(0f, -150f));
        float gap0 = i2.Pos.DistanceTo(d1.Pos);
        float a1 = d1.Hp, a2 = i2.Hp, a3 = i3.Hp;
        Check(hp.Weapon.Id == WeaponId.Implosion && g.ImplodeTarget(hp, d1.Pos + new V2(d1.Radius + 10f, 0f)) == d1
            && g.ImplodeTarget(hp, d1.Pos + new V2(-200f, 0f)) == null && g.ImplodeTarget(hp, new V2(1590f, 450f)) == null,
            "Implosion picks the enemy under the cursor (with a little slack), nothing on empty ground or out of reach");
        hp.AimAt = d1.Pos;
        typeof(Game).GetMethod("FireVolley", flags).Invoke(g, new object[] { hp, 0f, 1 });
        run(0.1f);
        float t1 = a1 - d1.Hp, t2 = a2 - i2.Hp, t3 = a3 - i3.Hp;
        Console.WriteLine("  implosion: target {0:0.0}, touching {1:0.0} (pulled {2:0.0} px), chained {3:0.0}", t1, t2, gap0 - i2.Pos.DistanceTo(d1.Pos), t3);
        Check(Math.Abs(t1 - 34f * Might) < 0.5f && Math.Abs(t2 - 15f * Might) < 0.5f && Math.Abs(t3 - 34f * 0.6f * Might) < 0.5f && i2.Pos.DistanceTo(d1.Pos) < gap0 - 10f,
            "Implosion: 34 to the target, 15 to an enemy against it (pulled in), and an extra collapses another enemy for 60%");
        keep.Remove(i2); keep.Remove(i3); i2.Hp = i3.Hp = 0f;
        hp.Weapon = Defs.Weapon(Role.Tank, Kit.Hemomancer, 0);

        // (The Blood Lash became the chain combo: tests in BloodLash.cs, suite bloodlash.)
        keep.Remove(d1); d1.Hp = 0f;

        // (Blood Rite became Vein Tithe: tests in Tithe.cs.)

        s[0].Leave(""); s[1].Leave("");
    }
}
