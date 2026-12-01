using System;
using System.Linq;
using System.Collections.Generic;
using Arena;

// The late Alts of NinjaEngineer (Assets/Scripts/Core/NinjaEngineerAlts.cs): Spirit Fan Spirit Gale, Iron Fist Bulldoze, Stasis Gun Triage, Vector Blade Overdrive.
static partial class Program
{
    static void NinjaEngineerAltsTest(float dt)
    {
        SpiritGaleTest(dt);
        RobotAltsTest(dt);
    }

    /// Spirit Gale: enemy shots in the half-disc turn into your shots, enemies are shoved, allies healed; the cooldown; other weapons.
    static void SpiritGaleTest(float dt)
    {
        var flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
        var spawn = typeof(Game).GetMethod("SpawnEnemyAt", flags);
        var shoot = typeof(Game).GetMethod("SpawnBullet", flags);
        var dash = typeof(Game).GetMethod("HostWeaponDash", flags);
        int port = nextPort++;
        var host = HostAs(new Session { AutoStart = 2, StartWave = 3 }, port, false, "Fan", Role.Healer, 1, 0, Kit.Ninja);
        var client = JoinAs(port, false, "Friend", Role.Dps);
        var s = new[] { host, client };
        WaitForGame(host, client, dt);
        var g = host.Game;
        Run(s, dt, 6, () => g.State == MatchState.Fighting);
        var me = g.Players[1]; var friend = g.Players[2];
        g.DevSetGod(1, true); g.DevSetGod(2, true);
        Check(me.Weapon.Id == WeaponId.SpiritFan && me.Weapon.Desc.Contains("Alternative Fire: Spirit Gale"), "the Healer Ninja's Spirit Fan, with Spirit Gale in its description");
        V2 mePos = new V2(600f, 450f), aim = new V2(900f, 450f), friendPos = new V2(720f, 520f);
        var keep = new HashSet<Enemy>();
        Func<EnemyType, V2, Enemy> make = (type, at) =>
        {
            var e = (Enemy)spawn.Invoke(g, new object[] { type, at, 0f, 0, false });
            e.Hp = e.MaxHp = 1e6f; e.SpawnT = 0f; e.FireT = 99f; e.Speed = 0f; keep.Add(e);
            return e;
        };
        Action<float> step = secs =>
        {
            for (int f = 0; f < secs / dt; f++)
            {
                me.Pos = mePos; friend.Pos = friendPos;
                foreach (var e in g.Enemies.Values) { if (!keep.Contains(e)) e.Hp = 0f; e.FireT = 99f; }
                host.Poll(); g.FixedStep(dt, new PlayerInput { AimAt = aim }); g.Update(dt);
                client.Poll(); client.Game.FixedStep(dt, new PlayerInput { AimAt = aim }); client.Game.Update(dt);
            }
        };
        step(0.2f);
        g.Bullets.Clear();
        var grunt = make(EnemyType.Grunt, mePos + new V2(120f, 0f));
        var heavy = make(EnemyType.Gatekeeper, mePos + new V2(30f, -150f));
        var behind = make(EnemyType.Grunt, mePos + new V2(-120f, 0f));
        V2 grunt0 = grunt.Pos, heavy0 = heavy.Pos, behind0 = behind.Pos;
        Func<V2, int> enemyShot = at => ((Bullet)shoot.Invoke(g, new object[] { Defs.SmallShot, at, new V2(-200f, 0f), 0f, 3f, 10f, 0, false, 0f })).Id;
        var inFront = new[] { enemyShot(mePos + new V2(100f, 40f)), enemyShot(mePos + new V2(180f, -60f)), enemyShot(mePos + new V2(60f, 150f)) };
        int outside = enemyShot(mePos + new V2(-100f, 30f)), far = enemyShot(mePos + new V2(320f, 0f));
        friend.Hp = friend.MaxHp - 50f;
        friend.Pos = friendPos;
        float fhp = friend.Hp;
        dash.Invoke(g, new object[] { 1, (int)WeaponAlt.SpiritGale, aim });
        var turned = g.Bullets.Values.Where(b => b.Owner == 1 && b.Kind == Defs.GustShot && b.AngVel == Game.SgShotSpin).ToList();
        Console.WriteLine("  spirit gale: {0} shots turned, friend healed {1:0.0}", turned.Count, friend.Hp - fhp);
        Check(inFront.All(id => !g.Bullets.ContainsKey(id)) && g.Bullets.ContainsKey(outside) && g.Bullets.ContainsKey(far), "the enemy shots in the 180° gust are gone; those behind you or past its 220 px stay");
        Check(turned.Count == 3 && turned.All(b => b.Vel.Dot(b.Pos - mePos) > 0f) && Math.Abs(turned[0].Dmg - Game.SgShotDmg * me.Stats.DmgMult) < 0.5f,
            "each turned into your own shot flying outward, for " + Game.SgShotDmg);
        Check(Math.Abs(friend.Hp - fhp - Game.SgHeal * me.Stats.FanHealMult) < 0.5f, "an ally in it is healed " + Game.SgHeal);
        Check(me.NeAltReadyAt > 0f, "the cooldown starts");
        step(0.1f);
        Check(client.Game.Effects.Any(x => x.Kind == FxKind.SpiritGale), "the client sees the gust");
        step(0.5f);
        float shoved = grunt.Pos.X - grunt0.X;
        Console.WriteLine("  spirit gale: grunt shoved {0:0} px, heavy {1:0} px, behind {2:0} px", shoved, heavy.Pos.DistanceTo(heavy0), behind.Pos.DistanceTo(behind0));
        Check(shoved > Game.SgShove * 0.8f && shoved < Game.SgShove * 1.25f, "an enemy in it is shoved about " + Game.SgShove + " px (" + shoved.ToString("0") + ")");
        Check(heavy.Pos.DistanceTo(heavy0) < 3f && behind.Pos.DistanceTo(behind0) < 3f, "heavies, bosses and enemies behind you aren't shoved");
        // The client sees the turned shots as turned ones (the look tells them from the fan's puffs by their spin).
        enemyShot(mePos + new V2(80f, 0f));
        me.NeAltReadyAt = 0f;
        dash.Invoke(g, new object[] { 1, (int)WeaponAlt.SpiritGale, aim });
        step(0.1f);
        Check(client.Game.Bullets.Values.Any(b => b.Kind == Defs.GustShot && b.AngVel == Game.SgShotSpin), "the client sees the turned shot");

        // The cooldown: a second press does nothing for 6 s.
        g.Bullets.Clear();
        int shotA = enemyShot(mePos + new V2(90f, 0f));
        dash.Invoke(g, new object[] { 1, (int)WeaponAlt.SpiritGale, aim });
        Check(g.Bullets.ContainsKey(shotA), "a second press inside the cooldown does nothing");
        // Your own press: the Alt key, the local cooldown and its ring.
        me.NeAltReadyAt = 0f;
        g.Bullets.Clear();
        int shotB = enemyShot(mePos + new V2(90f, 0f));
        host.Poll(); g.FixedStep(dt, new PlayerInput { AimAt = aim, WeaponAction = true }); g.Update(dt);
        Check(!g.Bullets.ContainsKey(shotB) && g.NinjaEngineerAltCd(WeaponId.SpiritFan) > 0.9f && g.LateAltCd(WeaponId.SpiritFan) > 0.9f, "the Alt key fires it, and the ring under you shows its cooldown");
        // Another weapon: nothing.
        me.NeAltReadyAt = 0f;
        me.Weapon = Defs.WeaponOf(WeaponId.Ofuda);
        g.Bullets.Clear();
        int shotC = enemyShot(mePos + new V2(90f, 0f));
        dash.Invoke(g, new object[] { 1, (int)WeaponAlt.SpiritGale, aim });
        Check(g.Bullets.ContainsKey(shotC) && me.NeAltReadyAt == 0f, "with another weapon, Spirit Gale does nothing");
        host.Leave(""); client.Leave("");
    }

    /// The robot weapons' Alts: Bulldoze, Triage, Overdrive.
    static void RobotAltsTest(float dt)
    {
        var flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
        var spawn = typeof(Game).GetMethod("SpawnEnemyAt", flags);
        var dash = typeof(Game).GetMethod("HostWeaponDash", flags);
        var robotTarget = typeof(Game).GetMethod("RobotTarget", flags);
        int port = nextPort++;
        var host = HostAs(new Session { AutoStart = 2, StartWave = 3 }, port, false, "Eng", Role.Tank, 0, 0, Kit.Engineer);
        var client = JoinAs(port, false, "Friend", Role.Dps);
        var s = new[] { host, client };
        WaitForGame(host, client, dt);
        var g = host.Game;
        Run(s, dt, 6, () => g.State == MatchState.Fighting);
        var me = g.Players[1]; var friend = g.Players[2];
        g.DevSetGod(1, true); g.DevSetGod(2, true);
        Check(me.Weapon.Id == WeaponId.IronFist, "the Tank Engineer holds the Iron Fist");
        V2 mePos = new V2(400f, 450f), friendPos = new V2(300f, 800f);
        V2 aim = new V2(600f, 450f);
        bool fire = false;
        var keep = new HashSet<Enemy>();
        Func<EnemyType, V2, Enemy> make = (type, at) =>
        {
            var e = (Enemy)spawn.Invoke(g, new object[] { type, at, 0f, 0, false });
            e.Hp = e.MaxHp = 1e6f; e.SpawnT = 0f; e.FireT = 99f; e.Speed = 0f; keep.Add(e);
            return e;
        };
        Action<float> step = secs =>
        {
            for (int f = 0; f < secs / dt; f++)
            {
                me.Pos = mePos; friend.Pos = friendPos;
                foreach (var e in g.Enemies.Values) { if (!keep.Contains(e)) e.Hp = 0f; e.FireT = 99f; }
                host.Poll(); g.FixedStep(dt, new PlayerInput { AimAt = aim, Fire = fire }); g.Update(dt);
                client.Poll(); client.Game.FixedStep(dt, new PlayerInput { AimAt = friendPos }); client.Game.Update(dt);
            }
        };
        Func<Minion> bot = () => g.Minions.Values.FirstOrDefault(m => Game.IsBot(m.Kind) && m.Owner == 1);
        Action summon = () => { fire = true; step(dt); fire = false; step(1.2f); };
        Func<FxKind, int> fxCount = k => g.Effects.Count(x => x.Kind == k);
        step(0.3f);

        // --- Bulldoze ---
        dash.Invoke(g, new object[] { 1, (int)WeaponAlt.Bulldoze, aim + new V2(300f, 0f) });
        Check(me.NeAltReadyAt == 0f, "Bulldoze with no Tank Bot out does nothing and costs no cooldown");
        summon();
        var b = bot();
        Check(b != null && b.Kind == MinionKind.TankBot, "the Iron Fist's click puts out the Tank Bot");
        V2 from = b.Pos, to = from + new V2(400f, 0f);
        var hitA = make(EnemyType.Grunt, from + new V2(140f, 8f));
        var hitB = make(EnemyType.Grunt, from + new V2(290f, -10f));
        var missed = make(EnemyType.Grunt, from + new V2(200f, 160f));
        V2 a0 = hitA.Pos, b0 = hitB.Pos;
        float hpA = hitA.Hp, hpB = hitB.Hp, hpMiss = missed.Hp;
        aim = to;
        dash.Invoke(g, new object[] { 1, (int)WeaponAlt.Bulldoze, to });
        Check(me.NeAltReadyAt > 0f, "Bulldoze starts its cooldown");
        bool charging = false;
        for (int f = 0; f < 30; f++)
        {
            step(dt);
            charging |= client.Game.Minions.Values.Any(m => m.Kind == MinionKind.TankBot && (m.Stacks & Game.NeBitBulldoze) != 0);
        }
        b = bot();
        float dmgA = hpA - hitA.Hp, dmgB = hpB - hitB.Hp, asideA = Math.Abs(hitA.Pos.Y - a0.Y), asideB = Math.Abs(hitB.Pos.Y - b0.Y);
        Console.WriteLine("  bulldoze: bot {0:0} px from the cursor, hits {1:0}/{2:0} (missed {3:0}), shoved aside {4:0}/{5:0} px", b.Pos.DistanceTo(to), dmgA, dmgB, hpMiss - missed.Hp, asideA, asideB);
        Check(b.Pos.DistanceTo(to) < 30f, "the Tank Bot charges to the cursor");
        Check(dmgA >= Game.BdzDmg * 0.95f && dmgB >= Game.BdzDmg * 0.95f && dmgA < Game.BdzDmg * 3f, "each enemy in its path is hit for " + Game.BdzDmg);
        Check(asideA > 40f && asideB > 40f, "and shoved aside out of its path");
        Check(charging && client.Game.Effects.Any(x => x.Kind == FxKind.BotBulldoze), "the client sees the charge and its end");
        // The taunt: an enemy near the bot goes for it even when you're nearer.
        var near = make(EnemyType.Grunt, b.Pos + new V2(0f, 170f));
        V2 lure = near.Pos + new V2(-10f, 0f);
        Check(((V2)robotTarget.Invoke(g, new object[] { near, lure })).DistanceTo(lure) < 1f, "an enemy that came after the Bulldoze isn't taunted");
        Check(((V2)robotTarget.Invoke(g, new object[] { hitB, hitB.Pos + new V2(5f, 0f) })).DistanceTo(b.Pos) < 1f, "an enemy within 200 px when it stops goes for the Tank Bot, even with you nearer");
        // The cooldown.
        int ends = fxCount(FxKind.BotBulldoze);
        dash.Invoke(g, new object[] { 1, (int)WeaponAlt.Bulldoze, from });
        step(0.6f);
        Check(fxCount(FxKind.BotBulldoze) == ends && bot().Pos.DistanceTo(to) < 120f, "a second Bulldoze inside the cooldown does nothing");
        step(3f);
        Check(((V2)robotTarget.Invoke(g, new object[] { hitB, hitB.Pos + new V2(5f, 0f) })).DistanceTo(hitB.Pos) < 10f, "the taunt wears off after 3 s");
        // Another kind with the Iron Fist: nothing.
        me.NeAltReadyAt = 0f;
        dash.Invoke(g, new object[] { 1, (int)WeaponAlt.Overdrive, from });
        Check(me.NeOverdriveT == 0f && me.NeAltReadyAt == 0f, "Overdrive does nothing with the Iron Fist");
        foreach (var e in keep) e.Hp = 0f;
        keep.Clear();
        step(0.2f);

        // --- Triage ---
        me.Weapon = Defs.WeaponOf(WeaponId.StasisGun);
        step(0.2f);
        Check(bot() == null, "re-armed with the Stasis Gun, the Tank Bot goes");
        aim = new V2(600f, 450f);
        summon();
        b = bot();
        Check(b != null && b.Kind == MinionKind.MedicBot, "the Stasis Gun's click puts out the Medic Bot");
        me.Hp = me.MaxHp; friend.Hp = friend.MaxHp;
        dash.Invoke(g, new object[] { 1, (int)WeaponAlt.Triage, aim });
        Check(me.NeAltReadyAt == 0f, "Triage with nobody hurt does nothing and costs no cooldown");
        friendPos = b.Pos + new V2(380f, 0f);
        step(0.05f);
        me.Hp = me.MaxHp * 0.6f; friend.Hp = friend.MaxHp * 0.3f;
        float meHp = me.Hp, frHp = friend.Hp;
        dash.Invoke(g, new object[] { 1, (int)WeaponAlt.Triage, aim });
        Check(me.NeAltReadyAt > 0f, "Triage starts its cooldown");
        int landed = 0; bool dashing = false;
        for (int f = 0; f < 60 && landed == 0; f++)
        {
            step(dt);
            landed = fxCount(FxKind.BotTriage);
            dashing |= client.Game.Minions.Values.Any(m => m.Kind == MinionKind.MedicBot && (m.Stacks & Game.NeBitTriage) != 0);
        }
        b = bot();
        Console.WriteLine("  triage: friend healed {0:0}, you {1:0}; the Medic Bot {2:0} px from the friend", friend.Hp - frHp, me.Hp - meHp, b.Pos.DistanceTo(friend.Pos));
        Check(landed == 1 && friend.Hp - frHp >= Game.TriageHeal && friend.Hp - frHp < Game.TriageHeal + 6f, "the Medic Bot dashes to the most hurt ally (30% beats your 60%) and heals them " + Game.TriageHeal);
        Check(b.Pos.DistanceTo(friend.Pos) < 60f, "it ends beside them");
        step(0.1f);
        Check(dashing && client.Game.Effects.Any(x => x.Kind == FxKind.BotTriage), "the client sees the dash and the heal");
        frHp = friend.Hp; meHp = me.Hp;
        dash.Invoke(g, new object[] { 1, (int)WeaponAlt.Triage, aim });
        step(0.6f);
        Check(fxCount(FxKind.BotTriage) <= 1 && friend.Hp - frHp < 20f, "a second Triage inside the cooldown does nothing");
        // You count too: alone and hurt, it comes to you.
        me.NeAltReadyAt = 0f;
        friend.Hp = friend.MaxHp; friendPos = new V2(300f, 800f);
        step(0.05f);
        me.Hp = me.MaxHp * 0.5f; meHp = me.Hp;
        dash.Invoke(g, new object[] { 1, (int)WeaponAlt.Triage, aim });
        step(0.8f);
        Check(me.Hp - meHp >= Game.TriageHeal, "you count as an ally: hurt, it heals you (" + (me.Hp - meHp).ToString("0") + ")");

        // --- Overdrive ---
        me.Weapon = Defs.WeaponOf(WeaponId.VectorBlade);
        step(0.2f);
        me.NeAltReadyAt = 0f;
        dash.Invoke(g, new object[] { 1, (int)WeaponAlt.Overdrive, aim });
        Check(me.NeAltReadyAt == 0f && me.NeOverdriveT == 0f, "Overdrive with no Assault Bot out does nothing and costs no cooldown");
        aim = new V2(600f, 450f);
        summon();
        b = bot();
        Check(b != null && b.Kind == MinionKind.AssaultBot, "the Vector Blade's click puts out the Assault Bot");
        make(EnemyType.Brute, b.Pos + new V2(150f, 0f));
        var seen = new HashSet<int>();
        Func<float, int> shots = secs =>
        {
            seen.Clear();
            for (int f = 0; f < secs / dt; f++)
            {
                step(dt);
                foreach (var x in g.Bullets.Values) if (x.Owner == 1 && x.Kind == Defs.DpsShot) seen.Add(x.Id);
            }
            return seen.Count;
        };
        shots(1f);
        int before = shots(2.5f);
        dash.Invoke(g, new object[] { 1, (int)WeaponAlt.Overdrive, aim });
        Check(me.NeOverdriveT > 2.9f && me.NeAltReadyAt > 0f, "Overdrive starts (3 s) and its cooldown");
        step(0.2f);
        Check(client.Game.Minions.Values.Any(m => m.Kind == MinionKind.AssaultBot && (m.Stacks & Game.NeBitOverdrive) != 0) && client.Game.Effects.Any(x => x.Kind == FxKind.BotOverdrive), "the client sees the robot glow hot");
        int during = shots(2.5f);
        Console.WriteLine("  overdrive: {0} shots in 2.5 s before, {1} during", before, during);
        Check(before > 4 && during >= before * 1.7f && during <= before * 2.4f, "the Assault Bot fires twice as fast");
        step(0.6f);
        Check(me.NeOverdriveT == 0f && !bot().Stacks.Equals(Game.NeBitOverdrive) && (bot().Stacks & Game.NeBitOverdrive) == 0, "it ends after 3 s");
        dash.Invoke(g, new object[] { 1, (int)WeaponAlt.Overdrive, aim });
        Check(me.NeOverdriveT == 0f, "a second Overdrive inside the cooldown does nothing");
        host.Leave(""); client.Leave("");
    }
}
