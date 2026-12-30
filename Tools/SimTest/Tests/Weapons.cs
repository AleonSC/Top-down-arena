using System.Linq;
using System;
using System.IO;
using System.Collections.Generic;
using System.Threading;
using Arena;

// Weapons: every weapon over the network, the Repulsion Cannon, Quarterstaff and Tank Knight, extra projectiles,
// range and aim, and the Frost Lance, Storm Hammer, Golem Staff, Bone Guard, Light Cone, Sanguine Orb and Fireball.
// More in WeaponsByKit.cs and WeaponsSpecial.cs.
static partial class Program
{
    // Every weapon fires and the client's bullets match the host's.
    static void WeaponSweep(float dt)
    {
        int port = 7792;
        foreach (var roles in new[] { new[] { Role.Tank, Role.Healer }, new[] { Role.Dps, Role.Dps } })
        {
            for (int w = 0; w < Defs.WeaponsPerRole; w++)
            {
                var host = HostAs(new Session { AutoStart = 2, StartWave = 2 }, port, true, "Host", roles[0], w);
                var client = JoinAs(port, true, "Friend", roles[1], w);
                port++;
                WaitForGame(host, client, dt);
                int ghosts = 0, fired = 0;
                for (int i = 0; i < 60 * 10; i++)
                {
                    Step(host, dt);
                    Step(client, dt);
                    if (i % 2 == 0)
                        Nap(1);
                    foreach (var b in host.Game.Bullets.Values)
                        if (!Defs.IsEnemyShot(b.Kind))  // (a player's: rubber balls and arrows have later ids than the first enemy shot)
                            fired++;
                    fired += host.Game.Effects.Count(fx => fx.Kind == FxKind.RailBeam);  // (the Railgun's beam has no bullets)
                    if (i % 30 == 0)
                    {
                        for (int k = 0; k < 5; k++) { Nap(2); client.Poll(); }
                        foreach (var b in client.Game.Bullets.Values)
                            if (!host.Game.Bullets.ContainsKey(b.Id))
                                ghosts++;
                    }
                }
                string names = Defs.Weapon(roles[0], Kit.Soldier, w).Name + " + " + Defs.Weapon(roles[1], Kit.Soldier, w).Name;
                Check(fired > 0 && ghosts == 0, "weapons fire and stay in sync: " + names + " (" + fired + " shots seen, " + ghosts + " ghosts)");
                host.Leave("");
                client.Leave("");
            }
        }
    }

    // Extra projectiles upgrade each weapon in its own way. Every weapon fires at a cluster of dummies
    // with 0 and then 2 extra projectiles; each must get stronger in its own way, and none turns
    // into a line of bullets.
    /// The Repulsion Cannon (Soldier Healer): a cone blast that shoves enemies away, does a little damage and knocks
    /// tiny health orbs loose.
    static void RepulsionTest(float dt)
    {
        var s = StartScripted(dt, 1, 0);
        s[0].Game.Bot = s[1].Game.Bot = false;
        Run(s, dt, 3, () => s[0].Game.State == MatchState.Fighting);
        var g = s[0].Game;
        var bf = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
        var spawn = typeof(Game).GetMethod("SpawnEnemyAt", bf);
        var queue = (List<EnemyType>)typeof(Game).GetField("spawnQueue", bf).GetValue(g);
        var me = g.Players[1];
        me.Weapon = Defs.Weapon(Role.Healer, Kit.Soldier, 0);
        Check(me.Weapon.Name == "Repulsion Cannon", "the Soldier Healer's first weapon is the Repulsion Cannon");
        queue.Clear(); g.Enemies.Clear(); g.Orbs.Clear();
        V2 from = new V2(500f, 450f);
        Func<V2, EnemyType, Enemy> Dummy = (at, t) => { var e = (Enemy)spawn.Invoke(g, new object[] { t, at, 0f, 0, false }); e.MaxHp = e.Hp = 1e5f; e.Speed = 0f; e.FireT = 99f; return e; };
        var front = Dummy(new V2(680f, 450f), EnemyType.Grunt);   // in the cone
        var side = Dummy(new V2(560f, 300f), EnemyType.Grunt);    // 68 degrees off the aim: outside it
        var boss = Dummy(new V2(700f, 520f), EnemyType.Warden);     // in the cone, too heavy to shove
        V2 f0 = front.Pos, b0 = boss.Pos;
        me.Pos = from;
        foreach (var x in s) { x.Poll(); x.Game.FixedStep(dt, x == s[0] ? new PlayerInput { AimAt = new V2(800f, 450f), Fire = true } : new PlayerInput()); }
        float pushedNow = front.Pos.X - f0.X;
        bool knockFx = g.Effects.Any(fx => fx.Kind == FxKind.Knock);
        SettleKnocks(g);  // the push slides (Knock.cs)
        float pushed = front.Pos.X - f0.X;
        Console.WriteLine("  knockback: {0:0} px on the blast's tick, {1:0} px once it has slid; streak effect {2}", pushedNow, pushed, knockFx);
        Check(pushedNow < pushed - 20f && knockFx, "the blast slides enemies back over a moment (with a streak) instead of jumping them there");
        Console.WriteLine("  repulsion: front pushed {0:0} px, took {1:0}; side took {2:0}; boss moved {3:0} px, took {4:0}", pushed, front.MaxHp - front.Hp, side.MaxHp - side.Hp, boss.Pos.DistanceTo(b0), boss.MaxHp - boss.Hp);
        Check(pushed > 60f && front.Hp < front.MaxHp && side.Hp == side.MaxHp, "it blasts enemies in its cone away and hurts them a little (not ones outside it)");
        Check(boss.Pos.DistanceTo(b0) < 1f && boss.Hp < boss.MaxHp, "bosses take the damage but don't budge");
        // Keep blasting: tiny orbs come loose, everyone sees them, and they heal a little.
        int tiny = 0; bool clientTiny = false;
        for (int f = 0; f < 8 * 60; f++)
        {
            me.Pos = from; front.Pos = f0; boss.Pos = b0; queue.Clear();
            foreach (var x in s) { x.Poll(); x.Game.FixedStep(dt, x == s[0] ? new PlayerInput { AimAt = new V2(800f, 450f), Fire = true } : new PlayerInput()); }
            tiny = Math.Max(tiny, g.Orbs.Values.Count(o => o.Tiny));
            clientTiny |= s[1].Game.Orbs.Values.Any(o => o.Tiny);
        }
        var orb = g.Orbs.Values.FirstOrDefault(o => o.Tiny);
        Console.WriteLine("  repulsion: {0} tiny orbs about after 8 s of blasting (client saw them {1}), heal {2}", tiny, clientTiny, orb != null ? orb.Heal : 0f);
        Check(tiny >= 2 && clientTiny && orb != null && orb.Heal < Game.OrbHeal && orb.Radius < 6f, "enemies it hits shed tiny health orbs (smaller than the others; everyone sees them)");

        // The Undertow (Alt): blasts that hit fill a meter, more per enemy the more they hit at once; holding Alt pulls
        // enemies in the cone toward you, drains the meter and stops you firing; it ends when you let go or run dry.
        queue.Clear(); g.Enemies.Clear(); g.Orbs.Clear();
        me.RepelMeterF = 0f; me.RepelMeter = 0; me.FireCd = 0f;
        V2 aim = new V2(800f, 450f);
        Action<int, bool, bool> Hold = (frames, fire, alt) =>
        {
            for (int f = 0; f < frames; f++)
            {
                me.Pos = from; queue.Clear();
                foreach (var x in s) { x.Poll(); x.Game.FixedStep(dt, x == s[0] ? new PlayerInput { AimAt = aim, Fire = fire, WeaponAction = alt } : new PlayerInput()); }
            }
        };
        Hold(10, false, true);
        Check(!me.RepelPull, "Alt does nothing with the meter empty");
        Hold(2, false, false);
        Check(Game.RepelGain(1) == 5f && Game.RepelGain(4) == 38f && Game.RepelGain(6) == 75f, "each enemy hit adds more the more one blast hits (1: 5, 4: 38, 6: 75)");
        var pack = new List<Enemy>();
        for (int i = 0; i < 4; i++)
            pack.Add(Dummy(new V2(640f, 390f + 40f * i), EnemyType.Grunt));
        me.FireCd = 0f;
        Hold(1, true, false);
        Hold(1, false, false);
        Console.WriteLine("  undertow: one blast hitting {0} enemies filled the meter to {1:0.0}", pack.Count, me.RepelMeterF);
        Check(Math.Abs(me.RepelMeterF - Game.RepelGain(4)) < 0.5f, "a blast hitting four enemies fills the meter by RepelGain(4)");
        Hold(6, false, false);
        Check(s[1].Game.Players[1].RepelMeter == me.RepelMeter, "the other screen sees the meter");
        foreach (var e in pack) g.Enemies.Remove(e.Id);
        var far = Dummy(new V2(500f + 270f, 450f), EnemyType.Grunt);
        var far2 = Dummy(new V2(500f + 240f, 500f), EnemyType.Grunt);
        var big = Dummy(new V2(500f + 250f, 400f), EnemyType.Warden);
        V2 far0 = far.Pos, big0 = big.Pos;
        float m0 = me.RepelMeterF;
        int blasts0 = g.Sounds.Count(x => x.Sfx == Sfx.ShotRepulse);
        Hold(30, true, true);  // half a second, fire held too
        float pulled = far0.X - far.Pos.X;
        Console.WriteLine("  undertow: 0.5 s pulled a grunt {0:0} px in, the boss {1:0} px; meter {2:0.0} -> {3:0.0}; client sees the pull {4}", pulled, big.Pos.DistanceTo(big0), m0, me.RepelMeterF, s[1].Game.Players[1].RepelPull);
        Check(me.RepelPull && pulled > 50f && pulled < 80f && far2.Pos.X < 740f - 50f, "holding Alt drags enemies in the cone toward you (about 140 px a second)");
        Check(big.Pos.DistanceTo(big0) < 1f, "bosses don't budge");
        Check(Math.Abs(m0 - me.RepelMeterF - Game.RepelDrain * 0.5f) < 2f, "the pull drains the meter (35 a second)");
        Check(g.Sounds.Count(x => x.Sfx == Sfx.ShotRepulse) == blasts0, "you can't fire while pulling");
        Check(s[1].Game.Players[1].RepelPull, "the other screen sees the pull");
        Check(far.Hp < far.MaxHp, "the current stings what it holds");
        Check(g.Sounds.Any(x => x.Sfx == Sfx.SpellPullStart) && g.Sounds.Any(x => x.Sfx == Sfx.SpellPullHum), "the pull has its own sound: an inhale, then a hum while it holds");
        me.RepelMeterF = Game.RepelMeterMax;  // (enough to bring it all the way in)
        Hold(240, false, true);
        float stopAt = far.Pos.DistanceTo(from);
        Console.WriteLine("  undertow: held till dry, the grunt stopped {0:0} px from you; meter {1:0.0}, pulling {2}", stopAt, me.RepelMeterF, me.RepelPull);
        Check(!me.RepelPull && me.RepelMeter == 0, "the pull ends when the meter runs dry");
        Check(g.Sounds.Any(x => x.Sfx == Sfx.SpellPullStop), "letting go pops");
        Check(stopAt > far.Radius + me.Def.BodyR + Game.RepelPullStop - 2f && stopAt < 110f, "pulled enemies stop just in front of you, not inside you");
        // Let go, pull, let go: the blast lands on the pulled crowd and refills the meter.
        me.RepelMeterF = 50f; me.RepelMeter = 50;
        Hold(1, false, false);
        Hold(10, false, true);
        Check(me.RepelPull, "a pull starts again with the meter refilled");
        Hold(1, false, false);
        Check(!me.RepelPull, "letting go of Alt stops the pull");
        me.FireCd = 0f;
        float before = me.RepelMeterF;
        Hold(1, true, false);
        Check(me.RepelMeterF > before, "the blast after a pull refills the meter");
        me.Weapon = Defs.Weapon(Role.Healer, Kit.Soldier, 1);
        Hold(2, false, false);
        Check(me.RepelMeter == 0 && !me.RepelPull, "the meter empties when the cannon is put away");
        s[0].Leave(""); s[1].Leave("");
    }

    /// The Quarterstaff (Knight Healer): its first step, the Sweep, knocks enemies back and parries bullets as it swings.
    static void QuarterstaffTest(float dt)
    {
        var s = StartScripted(dt, 1, 0);
        s[0].Game.Bot = s[1].Game.Bot = false;
        Run(s, dt, 3, () => s[0].Game.State == MatchState.Fighting);
        var g = s[0].Game;
        var bf = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
        var spawn = typeof(Game).GetMethod("SpawnEnemyAt", bf);
        var shoot = typeof(Game).GetMethod("SpawnBullet", bf);
        var queue = (List<EnemyType>)typeof(Game).GetField("spawnQueue", bf).GetValue(g);
        var me = g.Players[1];
        me.Weapon = Defs.Weapon(Role.Healer, Kit.Knight, 0);
        Check(me.Weapon.Name == "Quarterstaff", "the Knight Healer's first weapon is the Quarterstaff");
        queue.Clear(); g.Enemies.Clear(); g.Bullets.Clear();
        V2 from = new V2(500f, 450f);
        var dummy = (Enemy)spawn.Invoke(g, new object[] { EnemyType.Grunt, new V2(590f, 450f), 0f, 0, false });
        dummy.MaxHp = dummy.Hp = 1e5f; dummy.Speed = 0f; dummy.FireT = 99f;
        V2 d0 = dummy.Pos;
        me.Hp = me.MaxHp * 0.5f; float hp0 = me.Hp;
        // Enemy bullets coming at the swing: a small one, a big orb, and a red aimed shot (which gets through).
        var small = (Bullet)shoot.Invoke(g, new object[] { Defs.SmallShot, new V2(590f, 420f), new V2(-60f, 0f), 0f, 5f, 12f, 0, false, 0f });
        var big = (Bullet)shoot.Invoke(g, new object[] { Defs.BigShot, new V2(595f, 480f), new V2(-50f, 0f), 0f, 5f, 20f, 0, false, 0f });
        var red = (Bullet)shoot.Invoke(g, new object[] { Defs.PierceShot, new V2(600f, 450f), new V2(-60f, 0f), 0f, 5f, 16f, 0, false, 0f });
        int idSmall = small.Id, idBig = big.Id, idRed = red.Id;
        int before = g.Bullets.Values.Count(b => b.Owner == 1 && b.Kind == Defs.HolyShot);
        for (int f = 0; f < 40; f++)  // (the Sweep lands 0.18 s after the press)
        {
            me.Pos = from; queue.Clear();
            foreach (var x in s) { x.Poll(); x.Game.FixedStep(dt, x == s[0] ? new PlayerInput { AimAt = new V2(800f, 450f), Fire = f == 0 } : new PlayerInput()); }
        }
        int deflected = g.Bullets.Values.Count(b => b.Owner == 1 && b.Kind == Defs.HolyShot && b.Vel.X > 0f) - before;
        Console.WriteLine("  quarterstaff: dummy pushed {0:0} px, took {1:0}; {2} bullets batted back; small gone {3}, big gone {4}, red still flying {5}",
            dummy.Pos.X - d0.X, dummy.MaxHp - dummy.Hp, deflected, !g.Bullets.ContainsKey(idSmall), !g.Bullets.ContainsKey(idBig), g.Bullets.ContainsKey(idRed));
        Check(Game.QuarterstaffStepOf(me) == 1, "the first press is the Sweep");
        Check(dummy.Pos.X - d0.X > 40f && dummy.Hp < dummy.MaxHp, "its swings knock enemies back and hurt them");
        Check(me.Hp > hp0, "each enemy it hits heals you (and allies near you)");
        Check(deflected == 2 && !g.Bullets.ContainsKey(idSmall) && !g.Bullets.ContainsKey(idBig) && g.Bullets.ContainsKey(idRed),
            "each sweep parries: bullets in its arc fly back at enemies as yours (red aimed shots get through)");
        s[0].Leave(""); s[1].Leave("");
    }

    /// The Quarterstaff's chain (Sweep, Return Sweep, Lantern Slam), its Radiance (filled by hits, never fading, capped) and
    /// the Lighthouse: a beam that burns what's in it, heals allies in it, erases bullets crossing it and roots you.
    static void QuarterstaffStacksTest(float dt)
    {
        var s = StartScripted(dt, 1, 0);
        s[0].Game.Bot = s[1].Game.Bot = false;
        Run(s, dt, 3, () => s[0].Game.State == MatchState.Fighting);
        var g = s[0].Game;
        var bf = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
        var spawn = typeof(Game).GetMethod("SpawnEnemyAt", bf);
        var shoot = typeof(Game).GetMethod("SpawnBullet", bf);
        var queue = (List<EnemyType>)typeof(Game).GetField("spawnQueue", bf).GetValue(g);
        var me = g.Players[1];
        me.Weapon = Defs.Weapon(Role.Healer, Kit.Knight, 0);
        me.Hp = me.MaxHp;
        V2 from = new V2(500f, 450f), aimAt = new V2(900f, 450f);
        Func<V2, Enemy> Dummy = at =>
        {
            var d = (Enemy)spawn.Invoke(g, new object[] { EnemyType.Grunt, at, 0f, 0, false });
            d.MaxHp = d.Hp = 1e5f; d.Speed = 0f; d.FireT = 99f; d.SpawnT = 0f;
            return d;
        };
        bool pin = true;
        Action<int, bool, bool> Step = (frames, fire, alt) =>
        {
            for (int f = 0; f < frames; f++)
            {
                if (pin) me.Pos = from;
                queue.Clear();
                foreach (var x in s) { x.Poll(); x.Game.FixedStep(dt, x == s[0] ? new PlayerInput { AimAt = aimAt, Fire = fire, WeaponAction = alt && f < 3, Move = pin ? V2.Zero : new V2(1f, 0f) } : new PlayerInput()); }
            }
        };
        queue.Clear(); g.Enemies.Clear(); g.Bullets.Clear();
        Check(me.Radiance == 0, "Radiance starts empty");
        Step(30, false, true);
        Check(!me.StaffBeam, "the Alt does nothing without full Radiance");

        // The chain: hold Fire and watch the steps go by; two dummies close in front take every step.
        var a = Dummy(new V2(600f, 440f)); var b2 = Dummy(new V2(590f, 480f));
        var steps = new List<int>();
        var dmg = new List<float>();
        float lastHp = a.Hp;
        int seen = 0;
        for (int f = 0; f < 120; f++)
        {
            Step(1, f < 70, false);
            int st = Game.QuarterstaffStepOf(me);
            if (st != seen && st != 0) { steps.Add(st); seen = st; }
            a.Pos = new V2(600f, 440f); b2.Pos = new V2(590f, 480f);
            if (a.Hp < lastHp) { dmg.Add(lastHp - a.Hp); lastHp = a.Hp; }
        }
        Console.WriteLine("  staff chain: steps {0}; one dummy took {1}; Radiance {2}; stunned {3:0.00} s",
            string.Join(",", steps), string.Join(" / ", dmg.Select(d => d.ToString("0"))), me.Radiance, a.StunT);
        Check(steps.Count >= 3 && steps[0] == 1 && steps[1] == 2 && steps[2] == 3, "held Fire plays Sweep, Return Sweep, Lantern Slam");
        Check(dmg.Count >= 3 && dmg[2] > dmg[0] * 2.5f && dmg[1] > dmg[0], "each step hits harder, the Slam hardest (" + string.Join(",", dmg.Select(d => d.ToString("0"))) + ")");
        Check(me.Radiance == 2 * Game.StaffSweepGain * 2 + 2 * Game.StaffSlamGain, "Radiance: 6 for each enemy a sweep hits, 10 for each the Slam hits (" + me.Radiance + ")");
        Step(60 * 6, false, false);
        Check(me.Radiance == 2 * Game.StaffSweepGain * 2 + 2 * Game.StaffSlamGain, "it never fades");
        me.Radiance = 98;
        Step(40, true, false);
        Check(me.Radiance == Game.RadianceMax, "it stops at 100 (" + me.Radiance + ")");

        // The Slam: a ring ahead that stuns and bats every bullet in it back out (red aimed shots get through).
        g.Enemies.Clear(); g.Bullets.Clear();
        Step(90, false, false);  // (the chain forgets its place)
        var ring = Dummy(new V2(640f, 470f));
        me.Combo = (byte)((me.Combo & ~7) | 2); me.ComboT = 1f;  // the next press is the Slam
        var orb = (Bullet)shoot.Invoke(g, new object[] { Defs.BigShot, new V2(560f, 420f), new V2(0f, 0f), 0f, 5f, 20f, 0, false, 0f });
        var redS = (Bullet)shoot.Invoke(g, new object[] { Defs.PierceShot, new V2(600f, 460f), new V2(0f, 0f), 0f, 5f, 16f, 0, false, 0f });
        int idOrb = orb.Id, idRedS = redS.Id;
        Step(1, true, false);
        Step(50, false, false);
        Console.WriteLine("  lantern slam: dummy stunned {0:0.00} s, took {1:0}; orb batted {2}, red still there {3}", ring.StunT, ring.MaxHp - ring.Hp, !g.Bullets.ContainsKey(idOrb), g.Bullets.ContainsKey(idRedS));
        Check(ring.StunT > 0f && ring.Hp < ring.MaxHp, "the Slam's ring hurts and stuns what's in it");
        Check(!g.Bullets.ContainsKey(idOrb) && g.Bullets.ContainsKey(idRedS), "it bats the bullets in it back out (not red aimed shots)");

        // The Lighthouse.
        g.Enemies.Clear(); g.Bullets.Clear();
        var lit = Dummy(new V2(800f, 450f)); var off = Dummy(new V2(700f, 650f));
        var ally = g.Players[2];
        ally.Pos = new V2(680f, 450f); ally.Hp = ally.MaxHp * 0.4f; float ah = ally.Hp;
        me.Radiance = (byte)Game.RadianceMax;
        Step(1, false, true);
        Check(me.StaffBeam && me.Radiance == 0, "with full Radiance the Alt plants the Lighthouse and spends it all");
        Step(20, false, false);
        Check(s[1].Game.Players[1].StaffBeam, "the Lighthouse replicates (your own game roots you)");
        var smallB = (Bullet)shoot.Invoke(g, new object[] { Defs.SmallShot, new V2(760f, 470f), new V2(0f, -40f), 0f, 5f, 12f, 0, false, 0f });
        var redB = (Bullet)shoot.Invoke(g, new object[] { Defs.PierceShot, new V2(740f, 470f), new V2(0f, -40f), 0f, 5f, 16f, 0, false, 0f });
        int idSmallB = smallB.Id, idRedB = redB.Id;
        Step(6, false, false);
        Check(!g.Bullets.ContainsKey(idSmallB) && g.Bullets.ContainsKey(idRedB), "bullets crossing the beam turn to light (not red aimed shots)");
        pin = false;
        V2 p0 = me.Pos;
        Step(30, false, false);
        Check(me.Pos.DistanceTo(p0) < 1f, "you can't move while it burns");
        pin = true;
        Step(150, false, false);
        float burnt = lit.MaxHp - lit.Hp;
        Console.WriteLine("  lighthouse: in the beam took {0:0}, off to the side took {1:0}; the ally healed {2:0}; still planted {3}",
            burnt, off.MaxHp - off.Hp, ally.Hp - ah, me.StaffBeam);
        Check(burnt >= Game.LhDps * Game.LhTime * 0.9f, "it burns what's in the beam for 45 a second over 2 s");
        Check(off.Hp == off.MaxHp, "and misses what's outside it");
        Check(ally.Hp - ah >= Game.LhHealPs * Game.LhTime * 0.9f, "allies in the beam heal 18 a second");
        Check(!me.StaffBeam, "it ends and the staff comes back");
        s[0].Leave(""); s[1].Leave("");
    }

    static void GreatswordTest(float dt)
    {
        var s = StartScripted(dt, 1, 0);
        s[0].Game.Bot = s[1].Game.Bot = false;
        Run(s, dt, 3, () => s[0].Game.State == MatchState.Fighting);
        var g = s[0].Game;
        var bf = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
        var spawn = typeof(Game).GetMethod("SpawnEnemyAt", bf);
        var shoot = typeof(Game).GetMethod("SpawnBullet", bf);
        var queue = (List<EnemyType>)typeof(Game).GetField("spawnQueue", bf).GetValue(g);
        var me = g.Players[1];
        me.Weapon = Defs.Weapon(Role.Dps, Kit.Knight, 1);
        me.Hp = me.MaxHp;
        V2 from = new V2(500f, 450f), aimAt = new V2(800f, 450f);
        Func<V2, Enemy> Dummy = at =>
        {
            var d = (Enemy)spawn.Invoke(g, new object[] { EnemyType.Grunt, at, 0f, 0, false });
            d.MaxHp = d.Hp = 1e5f; d.Speed = 0f; d.FireT = 99f; d.SpawnT = 0f;
            return d;
        };
        var heard = new HashSet<Sfx>();
        Action<int, bool, bool> Step = (frames, fire, alt) =>
        {
            for (int f = 0; f < frames; f++)
            {
                me.Pos = from; queue.Clear();
                foreach (var x in s) { x.Poll(); x.Game.FixedStep(dt, x == s[0] ? new PlayerInput { AimAt = aimAt, Fire = fire && f < 3, WeaponAction = alt } : new PlayerInput()); }
                foreach (var c in g.Sounds) heard.Add(c.Sfx);
                g.Sounds.Clear();
            }
        };
        queue.Clear(); g.Enemies.Clear(); g.Bullets.Clear();
        float mult = me.Stats.DmgMult, baseDmg = me.Weapon.Damage * mult;

        // The chain, Runaway: eight steps in order, then round again. A dummy 70 px ahead is in reach of every step.
        V2 dAt = new V2(570f, 450f);
        var dummy = Dummy(dAt);
        Func<float> Taken = () => { float t = dummy.MaxHp - dummy.Hp; dummy.Hp = dummy.MaxHp; dummy.Pos = dummy.Disp = dAt; dummy.KnockLeft = V2.Zero; return t; };
        int many = Game.GreatSteps;
        var dealt = new float[many];
        var steps = new int[many];
        bool aloft = false;
        int count0 = me.Combo >> 3;
        for (int i = 0; i < many; i++)
        {
            Taken();
            Step(1, true, false);
            steps[i] = me.GreatStep;
            aloft |= i == 6 && me.InvulnT > 0f;
            Step((int)Math.Ceiling(Game.GreatMoves[i + 1].Dur / dt) + 1, false, false);
            dealt[i] = Taken();
        }
        Console.WriteLine("  greatsword chain: " + string.Join(" / ", dealt.Select((x, i) => Game.GreatMoves[i + 1].Name + " " + x.ToString("0"))));
        Check(steps.SequenceEqual(Enumerable.Range(1, many)), "each press plays the next of the eight steps (" + string.Join(",", steps) + ")");
        Check((me.Combo >> 3) - count0 == many && (me.Combo & 7) == 0, "and the swing count goes up by one a step (your own game moves you on it)");
        for (int i = 0; i < many; i++)
        {
            var d = Game.GreatMoves[i + 1];
            float want = baseDmg * d.Hits.Sum(h => h.Mult) * (i >= 6 ? Game.LaunchMult : 1f);  // (the last two catch it where the Skyrip threw it)
            Check(Math.Abs(dealt[i] - want) < 0.5f, d.Name + " hits " + d.Hits.Length + "x for its share (" + dealt[i] + " of " + want + ")" + (i >= 6 ? ", +25% in the air" : ""));
        }
        Check(aloft, "nothing hits you in the Cartwheel's leap");
        Check(new[] { Sfx.GreatSwing, Sfx.GreatHit, Sfx.GreatHitHeavy, Sfx.GreatCrash }.All(heard.Contains), "the swings, the hits and the Crater are heard");
        Step(1, true, false);
        Check(me.GreatStep == 1, "after the Crater the chain starts over");
        Step(90, false, false);
        Check(me.GreatStep == 0, "and it starts over too after a pause without a swing");

        // The parry takes a swing back before it lands.
        Taken();
        Step(1, true, false);
        ((Action<Player>)Delegate.CreateDelegate(typeof(Action<Player>), g, typeof(Game).GetMethod("ResetGreatChain", bf)))(me);
        Step(30, false, false);
        Check(me.GreatStep == 0 && dummy.Hp == dummy.MaxHp, "a parry takes the swing back and the chain with it");

        // Your own game: each step carries you.
        g.Enemies.Clear();
        me.Pos = from; me.GreatStep = 0; me.FireCd = 0f;
        for (int f = 0; f < 230; f++)
            foreach (var x in s) { x.Poll(); queue.Clear(); x.Game.FixedStep(dt, x == s[0] ? new PlayerInput { AimAt = me.Pos + new V2(300f, 0f), Fire = f < 215 } : new PlayerInput()); }
        float run = me.Pos.X - from.X, table = Enumerable.Range(1, many).Sum(i => Game.GreatMoves[i].Fwd);
        Console.WriteLine("  greatsword: the chain ran {0:0} px (its steps add up to {1:0})", run, table);
        Check(run > table * 0.9f && run < table * 1.15f, "the sword drags you along, step by step");
        me.Pos = from;
        Step(90, false, false);

        // Skewer and Hurl: everything in line is stabbed, up to five stay on the blade, and they crash at the cursor.
        var localCd = typeof(Game).GetField("fangLocalCd", bf);
        Action ready = () => { g.Enemies.Clear(); Step(70, false, false); me.FangCd = 0f; localCd.SetValue(g, 0f); g.Bullets.Clear(); };
        ready();
        var line = Enumerable.Range(0, 6).Select(i => Dummy(from + new V2(50f + 25f * i, i % 2 * 8f))).ToList();
        var beside = Dummy(from + new V2(80f, 90f));
        var there = Dummy(aimAt + new V2(0f, 40f));
        Step(1, false, true);
        Step(20, false, false);
        float stab = baseDmg * Game.SkewerMult;
        Check(line.Take(5).All(e => me.Skewered.Contains(e.Id)) && me.Skewered.Count == Game.SkewerMax && me.Skewered[0] == line[0].Id, "five of the six in line are on the blade, the nearest by the hands");
        Check(line.All(e => Math.Abs(e.MaxHp - e.Hp - stab) < 0.5f) && beside.Hp == beside.MaxHp, "everything in line took the stab (" + stab + "), nothing beside it");
        Check(s[1].Game.Players[1].Skewered.SequenceEqual(me.Skewered), "the other screen has the same five on the blade");
        int swungAt = me.Combo;
        Step(20, true, false);
        Check(line.Take(5).All(e => Game.Airborne(e) && e.StunT > 0f && e.Pos.DistanceTo(from) < 80f) && me.Combo == swungAt, "held up over you: in the air, stunned, and you can't swing");
        foreach (var e in line) e.Hp = e.MaxHp;
        Step(50, false, false);
        float crash = baseDmg * (Game.SkewerCrashMult + 5f * Game.SkewerCrashPer);
        Console.WriteLine("  greatsword skewer: stab {0:0}, then a crash of {1:0} each; they lie {2:0} px round the cursor", stab, crash, line.Take(5).Max(e => e.Pos.DistanceTo(aimAt)));
        Check(me.Skewered.Count == 0 && line.Take(5).All(e => !Game.Airborne(e) && e.Pos.DistanceTo(aimAt) < 120f), "thrown, they come down at the cursor");
        Check(line.Take(5).All(e => Math.Abs(e.MaxHp - e.Hp - crash) < 0.5f) && Math.Abs(there.MaxHp - there.Hp - crash) < 0.5f, "and the crash hits them and who was there, harder for five of them");
        Check(new[] { Sfx.GreatSkewer, Sfx.GreatHurl }.All(heard.Contains), "the stab and the throw are heard");
        Check(me.FangCd > 0f, "its cooldown runs from the press");
        Step(40, false, true);
        Check(me.Skewered.Count == 0 && beside.Hp == beside.MaxHp, "a press inside it does nothing");

        // A heavy one takes the stab where it stands.
        ready();
        var heavy = (Enemy)spawn.Invoke(g, new object[] { EnemyType.Gnomon, from + new V2(120f, 0f), 0f, 0, false });
        heavy.MaxHp = heavy.Hp = 1e5f; heavy.Speed = 0f; heavy.FireT = 99f; heavy.SpawnT = 0f;
        Step(1, false, true);
        Step(20, false, false);
        Check(heavy.Hp < heavy.MaxHp && me.Skewered.Count == 0 && !Game.Airborne(heavy), "a heavy one takes the stab and stays where it is");

        // Dropped: by the parry, a stun, going down, putting the sword away.
        foreach (string how in new[] { "the parry", "a stun", "going down", "another weapon" })
        {
            ready();
            var held = Dummy(from + new V2(80f, 0f));
            Step(1, false, true);
            Step(30, false, false);
            bool on = me.Skewered.Contains(held.Id);
            held.Hp = held.MaxHp;
            if (how == "the parry") typeof(Game).GetMethod("ResetGreatChain", bf).Invoke(g, new object[] { me });
            else if (how == "a stun") me.StunT = 0.3f;
            else if (how == "going down") me.Downed = true;
            else me.Weapon = Defs.Weapon(Role.Dps, Kit.Knight, 0);
            Step(20, false, false);
            Check(on && me.Skewered.Count == 0 && !Game.Airborne(held) && held.Hp == held.MaxHp, how + " drops who's on the blade, and there is no throw");
            me.Downed = false; me.StunT = 0f; me.Hp = me.MaxHp; me.Weapon = Defs.WeaponOf(WeaponId.Greatsword);
        }

        // A stab at nothing: you can swing again soon.
        ready();
        Step(1, false, true);
        Step((int)(Game.SkewerMissDur / dt) + 2, false, false);
        int c1 = me.Combo;
        Step(2, true, false);
        Check(me.Combo != c1 && me.GreatStep == 1, "a stab that catches no one is over in " + Game.SkewerMissDur + " s");

        // Putting the sword away clears the chain.
        me.GreatStep = 3;
        me.Weapon = Defs.Weapon(Role.Dps, Kit.Knight, 0);
        Step(4, false, false);
        Check(me.GreatStep == 0, "the chain goes when the sword is put away");
        s[0].Leave(""); s[1].Leave("");
    }

    static void TankKnightTest(float dt)
    {
        var s = StartScripted(dt, 1, 0);
        s[0].Game.Bot = s[1].Game.Bot = false;
        Run(s, dt, 3, () => s[0].Game.State == MatchState.Fighting);
        var g = s[0].Game;
        var bf = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
        var spawn = typeof(Game).GetMethod("SpawnEnemyAt", bf);
        var queue = (List<EnemyType>)typeof(Game).GetField("spawnQueue", bf).GetValue(g);
        var me = g.Players[1];
        V2 from = new V2(500f, 450f);
        Func<V2, Enemy> Dummy = at =>
        {
            var d = (Enemy)spawn.Invoke(g, new object[] { EnemyType.Grunt, at, 0f, 0, false });
            d.MaxHp = d.Hp = 1e5f; d.Speed = 0f; d.FireT = 99f; d.SpawnT = 0f;
            return d;
        };
        // Hold fire for `hold` frames, let go, and watch for a second.
        Action<int, V2> Attack = (hold, aimAt) =>
        {
            for (int f = 0; f < hold + 60; f++)
            {
                me.Pos = from; queue.Clear();
                foreach (var x in s) { x.Poll(); x.Game.FixedStep(dt, x == s[0] ? new PlayerInput { AimAt = aimAt, Fire = f < hold } : new PlayerInput()); }
            }
        };

        // The Warhammer: tap or charge, then slam a fixed circle in front of you.
        me.Weapon = Defs.Weapon(Role.Tank, Kit.Knight, 0);
        Check(me.Weapon.Name == "Warhammer" && Game.ChargeWeapon(me.Weapon.Id), "the Warhammer charges up like a bow");
        queue.Clear(); g.Enemies.Clear(); g.Bullets.Clear();
        var front = Dummy(new V2(610f, 450f));
        var side = Dummy(new V2(560f, 560f));  // off to the side: inside a wide arc, outside the circle
        var edge = Dummy(new V2(500f + Game.HammerCentre(me.Weapon.Reach) + Game.HammerRadius - 6f, 450f));  // on the circle's far rim: still hit
        var beyond = Dummy(new V2(500f + Game.HammerCentre(me.Weapon.Reach) + Game.HammerRadius + 60f, 450f));  // past it: safe
        var behind = Dummy(new V2(420f, 450f));  // behind you: safe
        float stunTap = 0f, stunFull = 0f;
        Attack(3, new V2(800f, 450f));
        float tap = front.MaxHp - front.Hp;
        front.Hp = front.MaxHp; front.FrozenT = 0f;
        for (int f = 0; f < 140; f++)
        {
            me.Pos = from; queue.Clear();
            foreach (var x in s) { x.Poll(); x.Game.FixedStep(dt, x == s[0] ? new PlayerInput { AimAt = new V2(800f, 450f), Fire = f < 80 } : new PlayerInput()); }
            stunFull = Math.Max(stunFull, front.FrozenT);
        }
        float full = front.MaxHp - front.Hp;
        front.Hp = front.MaxHp; front.FrozenT = 0f;
        for (int f = 0; f < 70; f++)
        {
            me.Pos = from; queue.Clear();
            foreach (var x in s) { x.Poll(); x.Game.FixedStep(dt, x == s[0] ? new PlayerInput { AimAt = new V2(800f, 450f), Fire = f < 3 } : new PlayerInput()); }
            stunTap = Math.Max(stunTap, front.FrozenT);
        }
        Console.WriteLine("  warhammer: tap {0:0} dmg, stun {1:0.00} s; full charge {2:0} dmg, stun {3:0.00} s; side dummy took {4:0}",
            tap, stunTap, full, stunFull, side.MaxHp - side.Hp);
        Check(tap > 0f && full > tap * 2.5f, "the slam's damage grows with the charge");
        Check(stunTap > 0f && stunFull > stunTap + 0.3f, "the slam stuns what it hits, longer at full charge");
        Check(side.Hp == side.MaxHp, "the slam hits a circle in front, not the sides");
        Check(edge.Hp < edge.MaxHp && beyond.Hp == beyond.MaxHp && behind.Hp == behind.MaxHp, "the slam's circle is a fixed size: its far rim is hit, past it and behind you are safe");

        // The Halberd: a thin cone swept across; each enemy hit once a sweep.
        me.Weapon = Defs.Weapon(Role.Tank, Kit.Knight, 2);
        Check(me.Weapon.Name == "Halberd", "the Knight Tank's third weapon is the Halberd");
        queue.Clear(); g.Enemies.Clear(); g.Bullets.Clear();
        var a = Dummy(new V2(500f + 170f * (float)Math.Cos(0.6), 450f - 170f * (float)Math.Sin(0.6)));
        var b = Dummy(new V2(670f, 450f));
        var c = Dummy(new V2(500f + 170f * (float)Math.Cos(0.6), 450f + 170f * (float)Math.Sin(0.6)));
        var far = Dummy(new V2(500f + 120f * (float)Math.Cos(1.3), 450f + 120f * (float)Math.Sin(1.3)));  // outside the sweep
        Attack(1, new V2(800f, 450f));
        float dmg = me.Weapon.Damage * me.Stats.DmgMult;
        Console.WriteLine("  halberd: hits {0:0} / {1:0} / {2:0} (one swing {3:0}); outside the sweep took {4:0}",
            a.MaxHp - a.Hp, b.MaxHp - b.Hp, c.MaxHp - c.Hp, dmg, far.MaxHp - far.Hp);
        Check(a.Hp < a.MaxHp && b.Hp < b.MaxHp && c.Hp < c.MaxHp, "the Halberd sweeps across, reaching enemies on both sides of the aim");
        Check(b.MaxHp - b.Hp < dmg * 1.5f, "each enemy is hit once a sweep, however many steps pass over it");
        Check(far.Hp == far.MaxHp, "enemies outside the sweep are safe");
        // Reaper's Wheel (Halberd.cs): Sweep, Return Sweep, Overhead Chop, Reaping Wheel, then over; each step timed from its motion.
        {
            Func<int, bool> smoothStep = st =>
            {
                var pp = HalberdMotion.StepAt(st, 0f);
                for (float t = 0.002f; t < HalberdMotion.StepTotal(st) + 0.05f; t += 0.002f)
                {
                    var q = HalberdMotion.StepAt(st, t);
                    float da = Math.Abs(MathX.WrapPi(q.A - pp.A));
                    if (da > (st == 4 ? 0.4f : 0.2f) || Math.Abs(q.K - pp.K) > (st == 3 ? 0.25f : 0.1f) || Math.Abs(Math.Cos(q.Roll) - Math.Cos(pp.Roll)) > 0.4) return false;
                    pp = q;
                }
                return true;
            };
            bool smooth = smoothStep(1) && smoothStep(2) && smoothStep(3) && smoothStep(4);
            float first = HalberdMotion.StepCross(1, -HalberdMotion.Sweep), last = HalberdMotion.StepCross(1, HalberdMotion.Sweep);
            float ret0 = HalberdMotion.StepCross(2, HalberdMotion.Sweep), ret1 = HalberdMotion.StepCross(2, -HalberdMotion.Sweep);
            float w0 = HalberdMotion.StepCross(4, HalberdMotion.WindA + 0.01f), w1 = HalberdMotion.StepCross(4, HalberdMotion.WindA - 0.01f);
            Console.WriteLine("  halberd motion: sweep {0:0.000}-{1:0.000} s, return {2:0.000}-{3:0.000} s, chop lands {4:0.000} s, wheel {5:0.000}-{6:0.000} s; totals {7:0.00} {8:0.00} {9:0.00} {10:0.00}",
                first, last, ret0, ret1, HalberdMotion.ChopHit, w0, w1, HalberdMotion.StepTotal(1), HalberdMotion.StepTotal(2), HalberdMotion.StepTotal(3), HalberdMotion.StepTotal(4));
            Check(first > 0.03f && first < 0.2f && last > first && last < 0.3f && ret0 > 0f && ret1 > ret0 && ret1 < 0.4f, "the sweeps land in order soon after the click (the return sweep after the head turns over)");
            Check(w0 < w1 && w1 - w0 > 0.3f && w1 < HalberdMotion.StepTotal(4), "the Reaping Wheel's edge goes all the way round, in order");
            Check(smooth, "every step's pose moves smoothly the whole way (no jump in the pole, its reach or the head's roll)");
            Check(HalberdMotion.StepTotal(1) < 0.6f, "a lone sweep is back at the ready before the next swing (0.6 s)");
        }
        {
            g.Enemies.Clear(); g.Bullets.Clear(); me.Combo = 0; me.ComboT = 0f; me.FireCd = 0f;
            var line = Dummy(new V2(500f + 215f, 450f));  // on the aim, past the sweeps' reach: only the chop's long box gets it
            var back = Dummy(new V2(500f - 120f, 450f));  // behind you: only the wheel
            var steps = new List<int>();
            float lineStun = 0f, backX0 = back.Pos.X;
            float[] lineHp = new float[5], backHp = new float[5];
            for (int k = 0; k < 4; k++)
            {
                for (int f = 0; f < 36; f++)
                {
                    me.Pos = from; queue.Clear();
                    foreach (var x in s) { x.Poll(); x.Game.FixedStep(dt, x == s[0] ? new PlayerInput { AimAt = new V2(800f, 450f), Fire = f == 0 } : new PlayerInput()); }
                    lineStun = Math.Max(lineStun, line.StunT);
                }
                steps.Add(me.Combo & 7);
                lineHp[k + 1] = line.MaxHp - line.Hp; backHp[k + 1] = back.MaxHp - back.Hp;
            }
            Console.WriteLine("  reaper's wheel: steps {0}; line dummy took {1:0}/{2:0}/{3:0}/{4:0} (stun {5:0.00} s), behind {6:0}/{7:0}/{8:0}/{9:0}, shoved {10:0} px",
                string.Join(",", steps), lineHp[1], lineHp[2], lineHp[3], lineHp[4], lineStun, backHp[1], backHp[2], backHp[3], backHp[4], backX0 - back.Pos.X);
            Check(string.Join(",", steps) == "1,2,3,4", "presses run the chain: Sweep, Return Sweep, Overhead Chop, Reaping Wheel");
            Check(lineHp[2] == 0f && lineHp[3] > 0f && lineStun > 0.3f, "the Overhead Chop reaches past the sweeps along the aim and stuns what it lands on");
            Check(backHp[3] == 0f && backHp[4] > 0f && back.Pos.X < backX0 - 20f, "the Reaping Wheel goes all the way round, hitting and shoving what's behind you");
            Attack(1, new V2(800f, 450f));
            Check((me.Combo & 7) == 1, "after the Wheel the chain starts over at the Sweep");
            for (int f = 0; f < 150; f++) { me.Pos = from; foreach (var x in s) { x.Poll(); x.Game.FixedStep(dt, new PlayerInput()); } }
            Attack(1, new V2(800f, 450f));
            Check((me.Combo & 7) == 1, "a pause past the chain window starts it over at the Sweep");
        }
        // Ground Rend (Alt, held): slow, no swings, the blade cuts a crack as you move; let go and it erupts RendDelay later.
        {
            g.Enemies.Clear(); g.Bullets.Clear(); me.Combo = 0; me.ComboT = 0f; me.FireCd = 0f; me.HbRendCd = 0f;
            float walk = me.Speed, tipR = Game.RendTip(me);
            V2 start = new V2(500f, 300f);
            // walking down with the aim to the right: the crack runs down, tipR px right of the walk
            var onLine = Dummy(new V2(500f + tipR, 450f));
            var offLine = Dummy(new V2(500f + tipR + 120f, 450f));
            me.Pos = start;
            int combo0 = me.Combo, rends0 = me.HbRends;
            float slowed = 0f, crackLen = 0f;
            bool clientRend = false;
            Action<int, PlayerInput> run = (k, inp) => { for (int f = 0; f < k; f++) { queue.Clear(); foreach (var x in s) { x.Poll(); x.Game.FixedStep(dt, x == s[0] ? inp : new PlayerInput()); } } };
            for (int f = 0; f < 120 && me.Pos.Y < 600f; f++)
            {
                run(1, new PlayerInput { Move = new V2(0f, 1f), AimAt = me.Pos + new V2(300f, 0f), Fire = true, WeaponAction = true });
                if (f == 20) { slowed = me.Speed; clientRend = s[1].Game.Players[1].HbRend; }
                crackLen = me.HbCrackLen;
            }
            float heldTook = onLine.MaxHp - onLine.Hp;
            run(1, new PlayerInput { AimAt = me.Pos + new V2(300f, 0f) });  // let go
            float stun = 0f, at = 0f;
            for (int f = 0; f < 60; f++)
            {
                run(1, new PlayerInput { AimAt = me.Pos + new V2(300f, 0f) });
                if (onLine.Hp < onLine.MaxHp && at == 0f) at = (f + 1) * dt;
                stun = Math.Max(stun, onLine.StunT);
            }
            float took = onLine.MaxHp - onLine.Hp, want = me.Weapon.Damage * me.Stats.DmgMult * Game.RendMult;
            Console.WriteLine("  ground rend: speed {0:0} -> {1:0}; crack {2:0} px; held {3:0} dmg; let go: {4} rend, on the line {5:0} dmg after {6:0.00} s (stun {7:0.00} s), off it {8:0}; other screen dragging {9}",
                walk, slowed, crackLen, heldTook, me.HbRends - rends0, took, at, stun, offLine.MaxHp - offLine.Hp, clientRend);
            Check(Math.Abs(slowed / walk - Game.RendSlow) < 0.02f, "dragging the blade slows you to 70%");
            Check(me.Combo == combo0, "Fire doesn't swing while the blade is dragged");
            Check(clientRend, "the other screen sees the blade dragged");
            Check(crackLen > 150f && heldTook == 0f, "the blade cuts a crack as you walk, and nothing is hit until you let go");
            Check(me.HbRends == rends0 + 1 && Math.Abs(took - want) < 1f && at > Game.RendDelay - 0.05f, "letting go erupts the crack after its delay: once per enemy (" + want.ToString("0") + ")");
            Check(stun > Game.RendStun - 0.1f, "the eruption stuns what it hits");
            Check(offLine.Hp == offLine.MaxHp, "enemies off the crack are safe");
            // a tap: a short straight rend along the aim; then the cooldown
            g.Enemies.Clear(); me.Pos = from; me.HbRendCd = 0f;
            var ahead = Dummy(from + new V2(100f, 0f));
            run(1, new PlayerInput { AimAt = from + new V2(300f, 0f), WeaponAction = true });
            run(1, new PlayerInput { AimAt = from + new V2(300f, 0f) });
            run(50, new PlayerInput { AimAt = from + new V2(300f, 0f) });
            int rends1 = me.HbRends;
            run(1, new PlayerInput { AimAt = from + new V2(300f, 0f), WeaponAction = true });
            bool again = me.HbRend;
            run(1, new PlayerInput { AimAt = from + new V2(300f, 0f) });
            Console.WriteLine("  ground rend tap: ahead took {0:0}; tap again inside the cooldown: dragging {1}, rends {2}", ahead.MaxHp - ahead.Hp, again, me.HbRends - rends1);
            Check(ahead.Hp < ahead.MaxHp, "a tap rends a short straight line out along the aim");
            Check(!again && me.HbRends == rends1, "a tap right after does nothing (cooldown)");
            // A guest's own screen: a press inside the cooldown (which the host refuses) doesn't slow them and drag the blade.
            var cg = s[1].Game;
            var mine = cg.Me;
            var oldWeapon = mine.Weapon;
            mine.Weapon = me.Weapon;
            var local = typeof(Game).GetMethod("LocalHalberd", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            Func<bool, bool> press = down => { local.Invoke(cg, new object[] { mine, mine.Pos, down, false, dt }); return mine.HbRend; };
            mine.HbRend = true; press(false);  // (dragging, as the snapshot had it)
            mine.HbRend = false; press(false);  // (the snapshot after the eruption: the blade came up)
            bool inCd = press(true);
            mine.HbRend = false;
            for (int f = 0; f < 200; f++) press(false);
            bool afterCd = press(true);
            mine.HbRend = false; mine.HbRendCd = 0f; mine.Weapon = oldWeapon;
            Console.WriteLine("  guest's own Ground Rend: a press inside the cooldown drags {0}, after it {1}", inCd, afterCd);
            Check(!inCd && afterCd, "a guest's press inside the Rend cooldown doesn't slow them on their own screen; after it, it does at once");
        }
        s[0].Leave(""); s[1].Leave("");
    }

    static void WeaponExtraTest(float dt)
    {
        var s = StartScripted(dt, 1, 0);
        s[0].Game.Bot = s[1].Game.Bot = false;
        Run(s, dt, 3, () => s[0].Game.State == MatchState.Fighting);
        var g = s[0].Game;
        var bf = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
        var spawn = typeof(Game).GetMethod("SpawnEnemyAt", bf);
        var queue = (List<EnemyType>)typeof(Game).GetField("spawnQueue", bf).GetValue(g);
        var me = g.Players[1];
        var ally = g.Players[2];
        V2 from = new V2(540f, 450f), center = new V2(700f, 450f);  // the nearest dummy is 100 px out
        Func<WeaponDef, int, float[]> Trial = (w, extra) =>
        {
            center = new V2(700f, 450f);
            queue.Clear();
            g.Enemies.Clear();
            g.Minions.Clear();
            g.Zones.Clear();
            g.Bullets.Clear();
            typeof(Game).GetMethod("ResetHive", bf).Invoke(g, null);  // (the last weapon's Hive Censer swarms don't hurt this trial's dummies)
            var dummies = new List<Enemy>();
            for (int k = 0; k < 9; k++)
            {
                V2 at = k == 0 ? center : center + V2.FromAngle(MathX.Tau * (k - 1) / 8f) * (k % 2 == 0 ? 110f : 60f);
                var e = (Enemy)spawn.Invoke(g, new object[] { EnemyType.Grunt, at, 0f, 0, false });
                e.MaxHp = e.Hp = 1e6f;
                dummies.Add(e);
            }
            ((System.Collections.IList)typeof(Game).GetField("pendingSwings", bf).GetValue(g)).Clear();  // the last weapon's swings still in flight don't land in this trial
            me.FireCd = 0f; me.Combo = 0; me.ComboT = 0f;
            me.Weapon = w;
            me.Stats.ExtraShots = extra;
            me.RevCocked = true; me.RevCockT = 0f; me.RevStep = Game.RevIdle; me.RevCharge = 0; me.RevHoldT = 0f; me.RevFanReload = 0f; me.TapQueued = false;
            me.Cinder = Game.CinderMax;  // (the Wyvern Staff's meter starts full each trial)
            me.CompanionCd = 0f;
            me.PackStarted = false;  // (the Wolf Whistle's starting wolves come again: WolfPack.cs)
            me.SsMask = 0; me.SsWindT = 0f; me.SsCdT = 0f; me.SsQueue.Clear();  // (the Stonespear starts each trial with no spears up)
            me.EsSt[0] = me.EsSt[1] = Game.EsInHand; me.Hp = me.MaxHp;  // (the Embolus Spears start each trial in hand)
            int spawned = 0, totems = 0;  // totems: now the most ink dots down at once (Spirit Chalk's extra projectiles are more ink)
            var seen = new HashSet<int>();
            for (int f = 0; f < 6 * 60; f++)
            {
                queue.Clear();
                me.Pos = w.Id == WeaponId.Kusarigama ? center - new V2(70f, 0f)  // within its sickle cut
                    : w.Id == WeaponId.GoreMortar ? center - new V2(Game.ClotDistance(1f) * me.Stats.ShotSpeedMult, 0f)  // a full charge lobs the clot onto the cluster
                    : w.Id == WeaponId.OutOfAmmo ? center - new V2(50f, 0f)  // its knife chain works close in front of you
                    : w.Melee ? center - new V2(Game.MeleeRange(w.Id) * 0.5f + 40f, 0f) : from;  // knights stand in reach
                ally.Pos = new V2(560f, 300f);
                foreach (var e in dummies) { e.Speed = 0f; e.FireT = 99f; e.Pos = e.Disp; }
                foreach (var x in s)
                {
                    x.Poll();
                    // The bow fires when you let go: draw past full (1.25 s), release, repeat.
                    x.Game.FixedStep(dt, x == s[0] ? new PlayerInput { AimAt = w.Id == WeaponId.SpiritChalk ? from + V2.FromAngle(f * 0.06f) * 280f : center, Fire = w.Id == WeaponId.Revolver ? f % 8 < 2 : !Game.ChargeWeapon(w.Id) || f % 90 < 75 } : new PlayerInput());
                }
                foreach (var b in g.Bullets.Values)
                    if (b.Owner == 1 && seen.Add(b.Id)) spawned++;
                totems = Math.Max(totems, g.Ink.Count(d => d.Owner == 1 && d.T > Game.ChalkErase));
            }
            float dmg = 0f;
            foreach (var e in dummies) dmg += e.MaxHp - e.Hp;
            int companions = 0;
            float scale = 1f;
            foreach (var m in g.Minions.Values)
                if (m.Owner == 1 && m.Companion) { companions++; scale = Math.Max(scale, m.Scale); }
            return new[] { dmg, spawned, companions, totems, scale };
        };
        int pass = 0;
        var weak = new List<string>();
        Console.WriteLine("  weapon            dmg 0 -> +2    shots 0 -> +2   companions   (6 s at a cluster of dummies)");
        foreach (var w in Defs.Weapons)
        {
            var a = Trial(w, 0);
            var b = Trial(w, 2);
            float ratio = b[0] / Math.Max(1f, a[0]);
            bool ok;
            switch (w.Id)
            {
                case WeaponId.SpriteStaff: ok = b[2] == a[2] + 2; break;                 // +1 sprite each
                case WeaponId.SpiritChalk: ok = b[3] > a[3]; break;                      // more ink: a longer line
                case WeaponId.Ofuda: ok = b[1] >= a[1] * 2.5f; break;
                case WeaponId.AcupunctureNeedles: ok = b[1] >= a[1] * 2.5f; break;       // the healing needles deal no damage (AcupunctureNeedles.cs): more needles                    // the Healing Talisman deals no damage (Ofuda.cs): more talismans
                case WeaponId.MendersBow: ok = b[1] >= a[1] * 2.5f && ratio > 1.2f; break;  // full draws loose extra arrows
                case WeaponId.Greatsword: ok = b[1] > a[1] && ratio > 1.05f; break;      // the Crater's sword waves: only one step in eight has them
                case WeaponId.TwinBlades: ok = b[1] > a[1] && ratio > 1.1f; break;       // crescents off the Rising Spiral and the Moonfall: two steps in five have them
                case WeaponId.WyvernStaff: ok = b[2] == a[2] && ratio > 1.1f; break;     // one Wyvern, breathing harder
                case WeaponId.BearTotem: ok = ratio > 1.1f; break;                        // claws plus the Bear's cleave (it wanders)
                case WeaponId.TreantRod: ok = Math.Abs(b[4] - 1.6f) < 0.01f; break;       // a bigger treant
                case WeaponId.Quarterstaff: ok = Math.Abs(g.SlamRadiusOf(me) - Game.StaffSlamRadius * 1.2f) < 0.01f; break;  // each extra projectile: the Lantern Slam's ring 10% wider
                case WeaponId.GolemStaff: ok = a[2] == 1 && b[2] == 3; break;
                case WeaponId.RiftOrb:  // more orbs out at once, each stronger (RiftOrb.cs)
                {
                    me.Stats.ExtraShots = 2;
                    ok = g.RiftCap(me) == Game.RiftMax + 2 && ratio > 1.1f;
                    me.Stats.ExtraShots = 0;
                    break;
                }
                case WeaponId.HeartFlail:  // the heart swings and spins 10% farther each, and each swing hit squeezes one more blood drop (HeartFlail.cs)
                {
                    me.Stats.ExtraShots = 0;
                    float r0 = g.HfSpinROf(me);
                    me.Stats.ExtraShots = 2;
                    float r2 = g.HfSpinROf(me);
                    me.Stats.ExtraShots = 0;
                    ok = r2 > r0 * 1.15f && a[0] > 0f;
                    break;
                }
                case WeaponId.BoneGuard: ok = b[2] == a[2] + 2; break;                     // guards block bullets around you
                case WeaponId.WolfWhistle: case WeaponId.WispLantern: ok = b[2] == a[2] + 2 && ratio > 1.1f; break;
                case WeaponId.RadiantOrb: ok = a[2] == 0 && b[2] == 2 && ratio > 1.1f; break;  // the orbs mostly guard and heal you
                case WeaponId.IronFist: case WeaponId.VectorBlade: case WeaponId.StasisGun:  // the robot weapons: the robot does the fighting; extras widen the basic attack
                {
                    me.Stats.ExtraShots = 0;
                    float r0 = w.Id == WeaponId.StasisGun ? g.StasisRadiusOf(me) : g.WeaponRange(me);
                    me.Stats.ExtraShots = 2;
                    float r2 = w.Id == WeaponId.StasisGun ? g.StasisRadiusOf(me) : g.WeaponRange(me);
                    me.Stats.ExtraShots = 0;
                    ok = r2 > r0 + 10f;
                    break;
                }
                default: ok = ratio > 1.2f; break;
            }
            Console.WriteLine("  {0,-17} {1,6:0} -> {2,6:0} (x{3:0.00})  {4,4} -> {5,4}      {6} -> {7}{8}", w.Name, a[0], b[0], ratio, a[1], b[1], a[2], b[2], ok ? "" : "   <-- not stronger");
            if (ok) pass++; else weak.Add(w.Name);
        }
        Check(pass == Defs.Weapons.Length, "every weapon gets its own upgrade from extra projectiles (" + pass + "/" + Defs.Weapons.Length + ")" + (weak.Count > 0 ? ": " + string.Join(", ", weak) : ""));

        // Barrage builds the wall: every shot also fires copies fanned out to the sides.
        {
            Func<WeaponDef, int, int, List<Bullet>> FirstVolley = (w, fan, extra) =>
            {
                g.Bullets.Clear();
                me.Weapon = w;
                me.Stats.Fan = fan;
                me.Stats.ExtraShots = extra;
                me.RevCocked = true; me.RevCockT = 0f; me.WasFiring = false; me.TapQueued = false; me.FireCd = 0f;  // a fresh trigger pull (and no cooldown left from the weapon tried before)
                var seen = new HashSet<int>();
                var shots = new List<Bullet>();
                for (int f = 0; f < 60 && shots.Count == 0; f++)
                {
                    foreach (var x in s) { x.Poll(); x.Game.FixedStep(dt, x == s[0] ? new PlayerInput { AimAt = me.Pos + new V2(300f, 0f), Fire = true } : new PlayerInput()); }
                    foreach (var b in g.Bullets.Values) if (b.Owner == 1 && seen.Add(b.Id)) shots.Add(b);
                }
                return shots;
            };
            var rev = FirstVolley(Defs.Weapon(Role.Healer, Kit.Soldier, 1), 2, 0);
            var angles = rev.ConvertAll(b => (float)Math.Round(b.Vel.Angle, 2));
            angles.Sort();
            var scatter0 = FirstVolley(Defs.Weapon(Role.Tank, Kit.Soldier, 0), 0, 0);
            var scatter2 = FirstVolley(Defs.Weapon(Role.Tank, Kit.Soldier, 0), 2, 0);
            Func<List<Bullet>, float> Width = bs => { float lo = 9f, hi = -9f; foreach (var b in bs) { lo = Math.Min(lo, b.Vel.Angle); hi = Math.Max(hi, b.Vel.Angle); } return hi - lo; };
            Console.WriteLine("  barrage: revolver x2 fires at {0}; scattergun {1} pellets over {2:0.00} rad -> {3} over {4:0.00} rad",
                string.Join(" ", angles), scatter0.Count, Width(scatter0), scatter2.Count, Width(scatter2));
            Check(rev.Count == 3 && Math.Abs(angles[0] + 0.14f) < 0.011f && Math.Abs(angles[2] - 0.14f) < 0.011f,
                "Barrage fans every shot out to the sides (one Revolver click fires all three)");
            Check(scatter2.Count == 3 * scatter0.Count && Width(scatter2) > Width(scatter0) + 0.25f, "Barrage stacks into a wall: a Scattergun with two copies fires three cones side by side");
            me.Stats.Fan = 0;
        }
        // Twin Rifle: extra projectiles are more rounds in a burst, all of it from one rifle, before the other's turn.
        {
            g.Bullets.Clear();
            me.Weapon = Defs.Weapon(Role.Dps, Kit.Soldier, 0);
            me.Stats.ExtraShots = 2;
            me.TwinShots = 0; me.TwinReload = 0f; me.TwinLeft = 0;
            var seen = new HashSet<int>();
            var first = new List<float>();
            for (int f = 0; f < 60 && me.TwinShots < 2; f++)
            {
                foreach (var x in s) { x.Poll(); x.Game.FixedStep(dt, x == s[0] ? new PlayerInput { AimAt = me.Pos + new V2(300f, 0f), Fire = true } : new PlayerInput()); }
                foreach (var b in g.Bullets.Values) if (b.Owner == 1 && seen.Add(b.Id) && me.TwinShots == 1) first.Add(b.Pos.Y - me.Pos.Y);
            }
            Check(first.Count == Game.TwinBurst + 2 && first.All(y => y > 10f), "the Twin Rifle with +2 fires bursts of five, each from one rifle (" + first.Count + ")");
        }
        s[0].Leave(""); s[1].Leave("");
    }

    static void WeaponRangeTest(float dt)
    {
        // The aim line ends at Game.WeaponRange: check it against how far each weapon's shots really go.
        var flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
        var volley = typeof(Game).GetMethod("FireVolley", flags);
        int port = nextPort++;
        var host = HostAs(new Session { AutoStart = 1 }, port, false, "Solo", Role.Dps, 0, 0, Kit.Soldier);
        var g = host.Game;
        host.StartMatch();
        var me = g.Players[1];
        g.DevSetGod(1, true);
        int pass = 0;
        var off = new List<string>();
        foreach (var w in Defs.Weapons)
        {
            foreach (int extra in new[] { 0, 2 })
            {
                g.Enemies.Clear(); g.Bullets.Clear(); g.Minions.Clear(); g.Effects.Clear();
                me.Weapon = w;
                me.Stats.ExtraShots = extra;
                me.BowShotDraw = 0f;
                me.Orbiters = w.Id == WeaponId.IceShards ? Game.OrbitCap(extra) : 0;  // a full orbit: the cast flies at your aim
                me.SwingCount = 0;
                me.KatanaNext = 0;  // (the Katana: a quick slash)
                me.Pos = new V2(120f, 450f);
                me.Aim = 0f;
                float range = g.WeaponRange(me);
                if (w.Id == WeaponId.RadiantOrb)
                {
                    // The spike's blast at its reach (the aim line's end) touches an enemy against its edge but not one just past it.
                    Func<float, bool> Touches = gap =>
                    {
                        g.Enemies.Clear();
                        var dummy = (Enemy)typeof(Game).GetMethod("SpawnEnemyAt", flags).Invoke(g, new object[] { EnemyType.Grunt, new V2(120f, 450f), 0f, 0, false });
                        dummy.Hp = dummy.MaxHp = 1e5f; dummy.SpawnT = 0f;
                        V2 at = new V2(120f + range + Game.OrbSpikeRadius(me) + dummy.Radius + gap, 450f);
                        for (int f = 0; f < 240; f++)
                        {
                            dummy.Pos = at; dummy.FrozenT = 1f; me.Pos = new V2(120f, 450f);
                            foreach (var lo in g.Minions.Values.Where(m => m.Kind == MinionKind.LightOrb).ToList()) g.Minions.Remove(lo.Id);  // the ball alone: its light orbs circle it and reach past its edge
                            host.Poll(); g.FixedStep(dt, new PlayerInput { Fire = true, AimAt = new V2(1500f, 450f) });
                        }
                        for (int f = 0; f < 120; f++) { host.Poll(); g.FixedStep(dt, new PlayerInput { AimAt = new V2(1500f, 450f) }); }  // let go
                        return dummy.Hp < dummy.MaxHp;
                    };
                    bool touch = Touches(-4f), past = Touches(4f);
                    if (touch && !past) pass++; else off.Add(w.Name + (extra > 0 ? " +2" : "") + " (spike: touching hit " + touch + ", past hit " + past + ")");
                    continue;
                }
                if (Game.IsBotWeapon(w.Id))
                {
                    // The Engineer's robot weapons: the Stasis Gun's field sits no farther than StasisReach; the fist's shove and the
                    // blade's swipe (with no robot to summon) hit an enemy just inside their reach and not one just past it.
                    if (w.Id == WeaponId.StasisGun)
                    {
                        if (Math.Abs(range - Game.StasisReach * me.Stats.ShotSpeedMult) < 0.5f) pass++; else off.Add(w.Name + " (" + range.ToString("0") + ")");
                        continue;
                    }
                    Func<float, bool> Swipe = edge =>
                    {
                        g.Enemies.Clear(); g.Minions.Clear();
                        me.BotCd = 99f; me.FireCd = 0f; me.BotFireWas = false; me.BotSummonT = 0f;
                        var dummy = (Enemy)typeof(Game).GetMethod("SpawnEnemyAt", flags).Invoke(g, new object[] { EnemyType.Grunt, new V2(120f, 450f), 0f, 0, false });
                        dummy.Hp = dummy.MaxHp = 1e5f; dummy.SpawnT = 0f;
                        V2 at = new V2(120f + edge + dummy.Radius, 450f);
                        for (int k = 0; k < 2; k++)
                        {
                            dummy.Pos = at; dummy.FrozenT = 1f; me.Pos = new V2(120f, 450f);
                            host.Poll(); g.FixedStep(dt, new PlayerInput { AimAt = new V2(1500f, 450f), Fire = true });
                        }
                        host.Poll(); g.FixedStep(dt, new PlayerInput { AimAt = new V2(1500f, 450f) });
                        me.BotCd = 0f;
                        return dummy.Hp < dummy.MaxHp;
                    };
                    bool inReach = Swipe(range - 4f), pastReach = Swipe(range + 4f);
                    if (inReach && !pastReach) pass++; else off.Add(w.Name + (extra > 0 ? " +2" : "") + " (inside hit " + inReach + ", outside hit " + pastReach + ")");
                    continue;
                }
                if (w.Id == WeaponId.ArcLightning)
                {
                    // The lock-on cone (ArcLock.cs): an enemy just inside its reach can be tagged, one just past it can't.
                    const float r0 = 14f;
                    me.Pos = new V2(120f, 450f);
                    bool inCone = Game.InArcCone(me, 0f, new V2(120f + range - 4f + r0, 450f), r0), pastCone = Game.InArcCone(me, 0f, new V2(120f + range + 4f + r0, 450f), r0);
                    if (inCone && !pastCone) pass++; else off.Add(w.Name + (extra > 0 ? " +2" : "") + " (inside " + inCone + ", outside " + pastCone + ")");
                    continue;
                }
                if (w.Id == WeaponId.VeinTether || w.Id == WeaponId.Implosion || w.Id == WeaponId.BloodBrawler || w.Id == WeaponId.LeechTendrils || w.Id == WeaponId.RepulsionCannon || w.Id == WeaponId.ChainLight || w.Id == WeaponId.NanoSprayer)
                {
                    // A beam, an implosion, the Blood Brawler's string, a tendril, a repulsion blast or a cone of light has no shots to follow: an enemy just inside its range is hit, one just past it isn't.
                    Func<float, bool> Hits = edge =>
                    {
                        me.Grasp.Clear(); me.GraspCharge.Clear(); me.GraspCd = 0f;
                        g.Enemies.Clear();
                        var dummy = (Enemy)typeof(Game).GetMethod("SpawnEnemyAt", flags).Invoke(g, new object[] { EnemyType.Grunt, new V2(120f, 450f), 0f, 0, false });
                        dummy.Pos = new V2(120f + edge + dummy.Radius, 450f);
                        dummy.Hp = dummy.MaxHp = 1e5f; dummy.SpawnT = 0f;
                        me.AimAt = dummy.Pos;  // an implosion goes where you click
                        volley.Invoke(g, new object[] { me, 0f, extra });
                        host.Poll(); dummy.FrozenT = 1f; dummy.Pos = new V2(120f + edge + dummy.Radius, 450f); me.Pos = new V2(120f, 450f);
                        g.FixedStep(dt, new PlayerInput { AimAt = new V2(1500f, 450f) });
                        for (int k = 0; w.Id == WeaponId.BloodBrawler && k < 12; k++)  // (the Blood Brawler's move lands a moment after the press)
                        {
                            dummy.Pos = new V2(120f + edge + dummy.Radius, 450f); me.Pos = new V2(120f, 450f);
                            g.FixedStep(dt, new PlayerInput { AimAt = new V2(1500f, 450f) });
                        }
                        return w.Id == WeaponId.LeechTendrils ? me.Grasp.Contains(dummy.Id) : dummy.Hp < dummy.MaxHp;  // (tendrils only hold on; they hurt when they burst)
                    };
                    bool inside = Hits(range - 4f), outside = Hits(range + (w.Id == WeaponId.VeinTether ? Game.VeinBeamHalfWidth : 0f) + 4f);
                    if (inside && !outside) pass++; else off.Add(w.Name + (extra > 0 ? " +2" : "") + " (inside hit " + inside + ", outside hit " + outside + ")");
                    continue;
                }
                if (w.Id == WeaponId.StaticShock)
                {
                    // No shots: a cone of crackle out of your hand (StaticShock.cs). Held on an enemy just inside the aim line's end it
                    // shocks it; one just past the end isn't touched.
                    Func<float, bool> Shocks = edge =>
                    {
                        g.Enemies.Clear();
                        var dummy = (Enemy)typeof(Game).GetMethod("SpawnEnemyAt", flags).Invoke(g, new object[] { EnemyType.Grunt, new V2(120f, 450f), 0f, 0, false });
                        dummy.Hp = dummy.MaxHp = 1e5f; dummy.SpawnT = 0f;
                        V2 at = new V2(120f + edge + dummy.Radius, 450f);
                        for (int f = 0; f < 40; f++)
                        {
                            dummy.Pos = at; dummy.FrozenT = 1f; me.Pos = new V2(120f, 450f); me.Aim = 0f;
                            host.Poll(); g.FixedStep(dt, new PlayerInput { Fire = true, AimAt = new V2(1500f, 450f) });
                        }
                        for (int f = 0; f < 5; f++) { host.Poll(); g.FixedStep(dt, new PlayerInput { AimAt = new V2(1500f, 450f) }); }
                        return dummy.Hp < dummy.MaxHp;
                    };
                    bool inside = Shocks(range - 4f), outside = Shocks(range + 4f);
                    if (inside && !outside) pass++; else off.Add(w.Name + (extra > 0 ? " +2" : "") + " (inside hit " + inside + ", outside hit " + outside + ")");
                    continue;
                }
                if (w.Id == WeaponId.Kusarigama)
                {
                    // Its pieces are state, not effects: the aim line shows how far the next one reaches (Game.KusariReachOf), the Cut first.
                    if (Math.Abs(range - g.KusariCutFar(me)) < 0.5f) pass++; else off.Add(w.Name + (extra > 0 ? " +2" : "") + " (cuts " + g.KusariCutFar(me).ToString("0") + " vs " + range.ToString("0") + ")");
                    continue;
                }
                if (w.Id == WeaponId.OutOfAmmo)
                {
                    // No shots: the knife chain and the rifles' swats work close in front of you (OutOfAmmo.cs); the aim line shows that reach.
                    if (Math.Abs(range - (me.Def.BodyR + Game.AmmoReach)) < 0.5f) pass++; else off.Add(w.Name + " (" + range.ToString("0") + ")");
                    continue;
                }
                if (w.Id == WeaponId.Railgun)
                {
                    // No shots: the beam runs to the first wall, then bounces (railgun test); the aim line shows the first stretch.
                    float want = me.Def.BodyR + (g.ArenaMax.X - (120f + me.Def.BodyR));
                    if (Math.Abs(range - want) < 1f) pass++; else off.Add(w.Name + (extra > 0 ? " +2" : "") + " (" + want.ToString("0") + " vs " + range.ToString("0") + ")");
                    continue;
                }
                if (w.Id == WeaponId.EmbolusSpears)
                {
                    // No bullets: a spear flies until a wall stops it, or EsRange (EmbolusSpears test); the aim line shows that.
                    if (Math.Abs(range - Game.EsRange) < 0.5f) pass++; else off.Add(w.Name + " (" + range.ToString("0") + ")");
                    continue;
                }
                if (w.Id == WeaponId.HeartFlail)
                {
                    // No shots or swings: the heart spins round you at HfSpinR (10% more an extra projectile; HeartFlail test); the aim line shows its outer edge.
                    float want = Game.HfSpinR * (1f + Game.HfExtraReach * extra) + Game.HfHeartR;
                    if (Math.Abs(range - want) < 0.5f) pass++; else off.Add(w.Name + (extra > 0 ? " +2" : "") + " (" + want.ToString("0") + " vs " + range.ToString("0") + ")");
                    continue;
                }
                if (w.Id == WeaponId.FrostLance)
                {
                    // No shots: the chain's sweeps reach FlArcR (10% more an extra projectile; FrostLance test); the aim line shows that.
                    float want = me.Def.BodyR + Game.FlArcR * (1f + 0.1f * extra);
                    if (Math.Abs(range - want) < 0.5f) pass++; else off.Add(w.Name + (extra > 0 ? " +2" : "") + " (" + want.ToString("0") + " vs " + range.ToString("0") + ")");
                    continue;
                }
                if (w.Id == WeaponId.BumbleRemote)
                {
                    // No shots from you: the Bumble Bot flies at your cursor, no farther than BumbleLeash (BumbleRemote test); the aim line shows how far.
                    if (Math.Abs(range - Game.BumbleLeash) < 0.5f) pass++; else off.Add(w.Name + " (" + range.ToString("0") + ")");
                    continue;
                }
                if (w.Id == WeaponId.WyvernStaff)
                {
                    // No shots: the breath streams at your cursor, no farther than BreathReach (WyvernStaff test); the aim line shows how far.
                    if (Math.Abs(range - Game.BreathReach) < 0.5f) pass++; else off.Add(w.Name + " (" + range.ToString("0") + ")");
                    continue;
                }
                if (w.Id == WeaponId.HoneybeeStaff)
                {
                    // No shots: a bee hatches at the cursor, no farther than HatchReach (HoneybeeStaff test); the aim line shows how far.
                    if (Math.Abs(range - Game.HatchReach) < 0.5f) pass++; else off.Add(w.Name + " (" + range.ToString("0") + ")");
                    continue;
                }
                if (w.Id == WeaponId.WispLantern || w.Id == WeaponId.ImpCaller)
                {
                    // No shots: your companions are sent (WispLantern/ImpCaller tests); the aim line shows how far.
                    if (Math.Abs(range - (w.Id == WeaponId.WispLantern ? Game.WispReach : Game.ImpReach)) < 0.5f) pass++; else off.Add(w.Name + " (" + range.ToString("0") + ")");
                    continue;
                }
                if (w.Id == WeaponId.OrbitShards || w.Id == WeaponId.DancingBlades)
                {
                    // No shots: a shard or blade is sent out (arcanist test); the aim line shows how far.
                    if (Math.Abs(range - (w.Id == WeaponId.OrbitShards ? Game.ShardReach : Game.BladeReach)) < 0.5f) pass++; else off.Add(w.Name + " (" + range.ToString("0") + ")");
                    continue;
                }
                if (w.Id == WeaponId.GlyphStylus)
                {
                    // No shots: a glyph is sent at a target near the cursor (arcanist test); the aim line shows how far.
                    if (Math.Abs(range - Game.GlyphReach) < 0.5f) pass++; else off.Add(w.Name + " (" + range.ToString("0") + ")");
                    continue;
                }
                if (w.Id == WeaponId.HiveCenser)
                {
                    // No shots: insects pour from the cursor, no farther than the reach (the aim line's end).
                    V2 stand = new V2(120f, 450f);
                    for (int f = 0; f < 10; f++)
                    {
                        me.Pos = stand;
                        host.Poll(); g.FixedStep(dt, new PlayerInput { AimAt = new V2(1500f, 450f), Fire = true });
                    }
                    float reached = me.HivePour.DistanceTo(stand);
                    for (int f = 0; f < 5; f++) { host.Poll(); g.FixedStep(dt, new PlayerInput { AimAt = new V2(1500f, 450f) }); }
                    if (Math.Abs(reached - range) <= 2f) pass++; else off.Add(w.Name + (extra > 0 ? " +2" : "") + " (poured at " + reached.ToString("0") + " vs " + range.ToString("0") + ")");
                    continue;
                }
                if (Game.IsFlameStream(w.Id))
                {
                    // No shots: a held stream runs to the cursor, no farther than its reach (FlameStream.cs).
                    V2 stand = new V2(120f, 450f);
                    for (int f = 0; f < 60; f++) { me.Pos = stand; host.Poll(); g.FixedStep(dt, new PlayerInput { AimAt = new V2(1500f, 450f), Fire = true }); }
                    float reached = me.FtChain != null ? me.FtChain[Game.FtSegs].DistanceTo(stand) : 0f;
                    for (int f = 0; f < 10; f++) { host.Poll(); g.FixedStep(dt, new PlayerInput { AimAt = new V2(1500f, 450f) }); }
                    if (Math.Abs(reached - range) <= 3f) pass++; else off.Add(w.Name + (extra > 0 ? " +2" : "") + " (reached " + reached.ToString("0") + " vs " + range.ToString("0") + ")");
                    continue;
                }
                if (w.Id == WeaponId.Nimbus || w.Id == WeaponId.SpiritChalk)
                {
                    // No shots: the cloud drifts to your cursor (and no further than its leash); the chalk draws to it (and no further than its reach).
                    g.Ink.Clear();
                    V2 stand = new V2(120f, 450f);
                    for (int f = 0; f < 5; f++) { me.Pos = stand; host.Poll(); g.FixedStep(dt, new PlayerInput { AimAt = new V2(1500f, 450f) }); }  // let go of the chalk first, so this is a new stroke
                    for (int f = 0; f < 240; f++)
                    {
                        me.Pos = stand;
                        host.Poll(); g.FixedStep(dt, new PlayerInput { AimAt = new V2(1500f, 450f), Fire = w.Id == WeaponId.SpiritChalk });
                    }
                    float reached = 0f;
                    foreach (var m in g.Minions.Values) if (m.Owner == 1 && m.Kind == MinionKind.Nimbus) reached = Math.Max(reached, m.Pos.DistanceTo(stand));
                    foreach (var d in g.Ink) reached = Math.Max(reached, d.Pos.DistanceTo(stand));
                    if (Math.Abs(reached - range) <= 12f) pass++; else off.Add(w.Name + (extra > 0 ? " +2" : "") + " (reached " + reached.ToString("0") + " vs " + range.ToString("0") + ")");
                    continue;
                }
                if (w.Id == WeaponId.RiftOrb)
                {
                    // The orb lands at the cursor, no farther than its reach.
                    V2 stand = new V2(120f, 450f);
                    for (int f = 0; f < 3; f++) { me.Pos = stand; host.Poll(); g.FixedStep(dt, new PlayerInput { AimAt = new V2(1500f, 450f) }); }
                    volley.Invoke(g, new object[] { me, 0f, extra });
                    for (int f = 0; f < 90; f++) { me.Pos = stand; host.Poll(); g.FixedStep(dt, new PlayerInput { AimAt = new V2(1500f, 450f) }); }
                    float reached = 0f;
                    foreach (var z in g.Zones.Values) if (z.Owner == 1 && z.Kind == ZoneKind.RiftOrb && z.Landed) reached = Math.Max(reached, z.Pos.DistanceTo(stand));
                    if (Math.Abs(reached - range) <= 4f) pass++; else off.Add(w.Name + (extra > 0 ? " +2" : "") + " (landed " + reached.ToString("0") + " vs " + range.ToString("0") + ")");
                    continue;
                }
                volley.Invoke(g, new object[] { me, 0f, extra });
                if (w.Id == WeaponId.StormHammer)  // the hammer leaves the hand a moment after the click (StormHammer.cs)
                    for (int f = 0; f < 15; f++) { me.Pos = new V2(120f, 450f); host.Poll(); g.FixedStep(dt, new PlayerInput { AimAt = new V2(1500f, 450f) }); }
                if (w.Id == WeaponId.ArcKnuckles || w.Id == WeaponId.Greatsword)
                {
                    // No shots, and no effect for a swing that hits nothing: the jab or the Heave waiting to land (ArcKnuckles.cs, GreatswordChain.cs).
                    float jab = 0f;
                    var waiting = (System.Collections.IList)typeof(Game).GetField("pendingSwings", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).GetValue(g);
                    foreach (var sw in waiting) jab = Math.Max(jab, (float)sw.GetType().GetField("Reach").GetValue(sw));
                    for (int f = 0; f < 60; f++) { g.Enemies.Clear(); me.Pos = new V2(120f, 450f); host.Poll(); g.FixedStep(dt, new PlayerInput { AimAt = new V2(1500f, 450f) }); }
                    if (Math.Abs(jab - range) <= 2f) pass++; else off.Add(w.Name + (extra > 0 ? " +2" : "") + " (" + jab.ToString("0") + " vs " + range.ToString("0") + ")");
                    continue;
                }
                var first = new HashSet<int>(g.Bullets.Values.Where(b => b.Owner == 1).Select(b => b.Id));
                float far = 0f;
                for (int f = 0; f < 150; f++)
                {
                    g.Enemies.Clear();
                    me.Pos = new V2(120f, 450f);
                    if (w.Id == WeaponId.Lightbringer)  // its crescent leaves as the cut lands, a moment after the click (Lightbringer.cs)
                        foreach (var b in g.Bullets.Values) if (b.Owner == 1) first.Add(b.Id);
                    foreach (var b in g.Bullets.Values)
                        if (first.Contains(b.Id))
                            far = Math.Max(far, b.Pos.DistanceTo(new V2(120f, 450f)));
                    foreach (var fx in g.Effects)
                        if (fx.Kind == FxKind.Slash || fx.Kind == FxKind.Jab || fx.Kind == FxKind.Claw || fx.Kind == FxKind.RootLash || fx.Kind == FxKind.TwinStep || fx.Kind == FxKind.CenserStep || fx.Kind == FxKind.StaffStep || fx.Kind == FxKind.BoneSwing || fx.Kind == FxKind.LanceStep || fx.Kind == FxKind.BulwarkStep || fx.Kind == FxKind.NunStep || fx.Kind == FxKind.NodStep || fx.Kind == FxKind.VgStep || fx.Kind == FxKind.KatanaDash || fx.Kind == FxKind.BlastCut || fx.Kind == FxKind.HalberdStep || fx.Kind == FxKind.TessenStep)
                            far = Math.Max(far, fx.Pos2.DistanceTo(fx.Pos));
                        else if (fx.Kind == FxKind.FlakBurst && w.Id == WeaponId.FlakCannon)
                            far = Math.Max(far, fx.Pos.DistanceTo(new V2(120f, 450f)) + fx.Radius);  // (each skip is a shot of its own: to the far edge of the last burst)
                        else if (fx.Kind == FxKind.KatanaSweep)
                            far = Math.Max(far, fx.Radius % 1000f);  // (its crescent: the owner * 1000 + its reach)
                    host.Poll(); g.FixedStep(dt, new PlayerInput { AimAt = new V2(1500f, 450f) });
                }
                // Shots move in 1/60 s steps, so they can stop up to a step short; Ice Shards curve.
                float step = w.Melee && range < 200f ? 2f : 1700f / 60f;
                bool ok = w.Id == WeaponId.IceShards ? far <= range + 2f && far > range * 0.6f : Math.Abs(far - range) <= step + 4f;
                if (ok) pass++; else off.Add(w.Name + (extra > 0 ? " +2" : "") + " (" + far.ToString("0") + " vs " + range.ToString("0") + ")");
            }
        }
        Console.WriteLine("  weapon ranges: " + pass + "/" + Defs.Weapons.Length * 2 + " match" + (off.Count > 0 ? "; off: " + string.Join(", ", off) : ""));
        Check(off.Count == 0, "the aim line's length matches how far each weapon's shots and swings reach");
        host.Leave("");
    }

    // Aim precision: a tiny change in where you point (a quarter of a degree) shows up exactly in
    // the direction of your shots, for the host and for a player who joined.
    static void AimTest(float dt)
    {
        int port = nextPort++;
        var host = new Session { AutoStart = 2, StartWave = 1 };
        host.Host(port, "Host", Role.Healer, 1);  // Pistol
        var client = JoinAs(port, false, "Friend", Role.Healer, 1);
        var s = new[] { host, client };
        WaitForGame(host, client, dt);
        bool ok = true;
        float worst = 0f;
        foreach (var who in new[] { host, client })
        {
            var me = who.Game.Players[who.Game.MyId];
            foreach (float deg in new[] { 30f, 30.25f, 30.5f })
            {
                float want = deg * MathX.Pi / 180f;
                var seen = new HashSet<int>(host.Game.Bullets.Keys);
                float got = float.NaN;
                for (int i = 0; i < 90 && float.IsNaN(got); i++)
                {
                    V2 target = me.Pos + V2.FromAngle(want) * 400f;
                    foreach (var x in s)
                    {
                        x.Poll();
                        x.Game.FixedStep(dt, x == who ? new PlayerInput { AimAt = target, Fire = i % 4 < 2 } : new PlayerInput { AimAt = new V2(0f, 0f) });  // clicks: the Revolver is single-action (a click fires, the next cocks it)
                    }
                    Nap(1);
                    foreach (var b in host.Game.Bullets.Values)
                        if (b.Owner == me.Id && !seen.Contains(b.Id))
                            got = b.Vel.Angle;
                }
                float err = Math.Abs(got - want) * 180f / MathX.Pi;
                worst = Math.Max(worst, float.IsNaN(err) ? 99f : err);
                ok &= !float.IsNaN(got) && err < 0.05f;
                // Let go of the trigger and wait out the fire delay before the next angle.
                for (int i = 0; i < 30; i++) foreach (var x in s) { x.Poll(); x.Game.FixedStep(dt, new PlayerInput { AimAt = me.Pos + V2.FromAngle(want) * 400f }); }
            }
        }
        Console.WriteLine("  aim: worst difference between aimed and fired direction {0:0.000} degrees", worst);
        Check(ok, "shots go exactly where you aim, to a quarter of a degree (host and joining player)");

        // The aim debug overlay's numbers: ping, and the client's record of its last shot.
        var cme = client.Game.Players[client.Game.MyId];
        float shotOff = Math.Abs(MathX.Fmod(client.Game.LastShotAngle - cme.Aim + MathX.Pi, MathX.Tau) - MathX.Pi) * 180f / MathX.Pi;
        Console.WriteLine("  aim debug: client ping {0:0.0} ms, last shot {1:0.00} degrees off its aim", client.Game.PingMs, shotOff);
        Check(client.Game.PingMs > 0f && client.Game.PingMs < 500f && client.Game.LastShotId != 0 && shotOff < 0.05f,
            "the aim debug overlay gets a ping and the direction of your last shot");
        host.Leave(""); client.Leave("");
    }

    /// The Frost Lance's chain (FrostLance.cs): Fire held runs Shiver Crescent (ahead, not behind), Backhand Rime, Crystal Row
    /// (down the aim) and the Shatterquake (their crystals burst, two on one enemy at most) and comes round; three chilling hits
    /// freeze a regular enemy (the other screen sees the chill), a burst shatters a frozen one for 2.5x; raising the parry breaks the
    /// step (its hit never lands) and keeps the chain's place; a Rime Counter skips the quake's wind-up and adds chill; stopping
    /// starts it over; Alt's
    /// Winterfall lands and freezes, Fire goes on meanwhile, called back it shatters and cuts its way home, then it cools down.
    static void FrostLanceTest(float dt)
    {
        var flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
        var spawn = typeof(Game).GetMethod("SpawnEnemyAt", flags);
        int port = nextPort++;
        var host = HostAs(new Session { AutoStart = 2, StartWave = 3 }, port, false, "Rime", Role.Tank, 1, 0, Kit.Elementalist);
        var client = JoinAs(port, false, "Friend", Role.Dps, 0, 0, Kit.Soldier);
        var s = new[] { host, client };
        WaitForGame(host, client, dt);
        var g = host.Game;
        g.Bot = client.Game.Bot = false;
        Run(s, dt, 6, () => g.State == MatchState.Fighting);
        var me = g.Players[1];
        g.DevSetGod(1, true); g.DevSetGod(2, true);
        Check(me.Weapon.Id == WeaponId.FrostLance, "the Tank Elementalist's second weapon is the Frost Lance (" + me.Weapon.Id + ")");
        var queue = (List<EnemyType>)typeof(Game).GetField("spawnQueue", flags).GetValue(g);
        V2 from = new V2(500f, 450f), right = from + new V2(400f, 0f);
        var pinned = new Dictionary<Enemy, V2>();
        Func<EnemyType, V2, Enemy> Dummy = (type, at) =>
        {
            var d = (Enemy)spawn.Invoke(g, new object[] { type, at, 0f, 0, false });
            d.MaxHp = d.Hp = 1e6f; d.Speed = 0f; d.FireT = 99f; d.SpawnT = 0f;
            pinned[d] = at;
            return d;
        };
        Action<float, bool, bool, bool> Step = (secs, fire, alt, parry) =>
        {
            for (int f = 0; f < secs / dt; f++)
            {
                me.Pos = from; queue.Clear();
                foreach (var kv in pinned) { kv.Key.Pos = kv.Value; kv.Key.FireT = 99f; }
                foreach (var x in s) { x.Poll(); x.Game.FixedStep(dt, x == host ? new PlayerInput { AimAt = right, Fire = fire, WeaponAction = alt && f < 3, Parry = parry } : new PlayerInput()); }
            }
        };
        Action Clear = () => { g.Enemies.Clear(); g.Bullets.Clear(); pinned.Clear(); };
        Func<Enemy, float> took = e => e.MaxHp - e.Hp;
        Func<float, float, bool> near = (a, b) => Math.Abs(a - b) < 0.6f;
        float unit = me.Weapon.Damage * me.Stats.DmgMult;
        Clear();

        // the chain, Fire held (Brutes: heavy, so they don't slide off)
        var ahead = Dummy(EnemyType.Brute, from + new V2(110f, 0f));
        var behind = Dummy(EnemyType.Brute, from + new V2(-90f, 0f));
        var far = Dummy(EnemyType.Brute, from + new V2(270f, 0f));
        Func<List<Zone>> garden = () => g.Zones.Values.Where(z => z.Kind == ZoneKind.FrostCrystal).ToList();
        Step(0.2f, true, false, false);
        Check(near(took(ahead), Game.FlMult[0] * unit) && took(behind) == 0f, "Shiver Crescent hits the enemy ahead for " + (Game.FlMult[0] * unit).ToString("0.#") + ", not the one behind (" + took(ahead).ToString("0.#") + ")");
        Check(garden().Count == 3, "and plants 3 crystals (" + garden().Count + ")");
        Check(client.Game.Effects.Any(e => e.Kind == FxKind.FrostStep), "the other screen sees the step (FxKind.FrostStep)");
        Check(client.Game.Zones.Values.Count(z => z.Kind == ZoneKind.FrostCrystal) == 3, "and its crystals");
        Check(client.Game.Enemies.Values.Any(e => e.FrostChill == 1), "and the chill on the enemy it hit");
        Step(0.36f, true, false, false);
        Check(near(took(ahead), (Game.FlMult[0] + Game.FlMult[1]) * unit) && took(behind) == 0f && garden().Count == 5, "Backhand Rime hits it again and plants 2 (" + took(ahead).ToString("0.#") + ", " + garden().Count + ")");
        Check(took(far) == 0f, "neither sweep reaches 270 px");
        Step(0.36f, true, false, false);
        Check(near(took(far), Game.FlMult[2] * unit) && garden().Count == 9, "Crystal Row stabs that far down the aim and plants 4 (" + took(far).ToString("0.#") + ", " + garden().Count + ")");
        Check(Game.IceFrozen(ahead), "three chilling hits freeze an enemy");
        Check(me.FlStep == 3, "the Shatterquake is next (" + me.FlStep + ")");
        // (what a quake deals: every crystal in reach up to the cap, the first on ice for 2.5x)
        Func<Enemy, bool, float> quake = (e, ice) => Math.Min(e.Def.Heavy ? Game.FlBurstMostBig : Game.FlBurstMost, garden().Count(z => e.Pos.DistanceTo(z.Pos) <= z.Radius + e.Radius)) + (ice ? Game.FlShatterMult - 1f : 0f);
        var small = Dummy(EnemyType.Grunt, from + new V2(200f, 10f));
        float want1 = quake(ahead, true), want2 = quake(far, false), want3 = quake(small, false);
        float a0 = took(ahead), f0 = took(far);
        for (int k = 0; k < 90 && garden().Count > 0; k++)
            Step(dt, me.FlStep == 3, false, false);
        Check(garden().Count == 0, "the quake bursts every crystal");
        float burst = Game.FlMult[3] * unit;
        Check(near(took(ahead) - a0, burst * want1), "each in reach hits a heavy enemy, the first shattering it (" + (took(ahead) - a0).ToString("0.#") + ")");
        Check(near(took(far) - f0, burst * want2), "three of them at most (" + (took(far) - f0).ToString("0.#") + ")");
        Check(want3 == 2f && near(took(small), burst * 2f), "and two at most a regular one (" + took(small).ToString("0.#") + ")");
        Check(took(behind) == 0f, "nothing behind you");
        Check(me.FlStep == 0, "the chain comes round to the first step again (" + me.FlStep + ")");

        // crystals only burst with the quake: left alone, they wear off
        Step(1.2f, false, false, false);
        me.FireCd = 0f;
        Step(0.2f, true, false, false);
        float alone = took(ahead);
        Step(Game.FlCrystalTime, false, false, false);
        Check(garden().Count == 0 && took(ahead) == alone, "crystals left alone wear off without a burst");

        // freeze and shatter on a regular enemy
        Clear();
        Step(1.2f, false, false, false);
        Check(me.FlStep == 0, "stop for a moment and the chain starts over");
        var grunt = Dummy(EnemyType.Grunt, from + new V2(130f, 0f));
        grunt.FrostChill = 2; grunt.FrostChillT = 5f;
        me.FireCd = 0f;
        Step(0.15f, true, false, false);
        Check(Game.IceFrozen(grunt) && grunt.FrostChill == 0, "the third chill freezes a regular enemy");
        Check(g.Effects.Any(e => e.Kind == FxKind.FrostBurst && Math.Round(e.Radius) == 0), "with a freeze burst (FxKind.FrostBurst)");
        Step(1.2f, false, false, false);
        grunt.FrozenT = 3f;
        me.FlStep = 3; me.FlIdle = 0f; me.FireCd = 0f;
        float g0 = took(grunt);
        Step(0.5f, true, false, false);
        float slam = took(grunt) - g0;
        Check(slam >= burst * Game.FlShatterMult - 0.6f && !Game.IceFrozen(grunt), "a crystal's burst shatters a frozen enemy for 2.5x (" + slam.ToString("0.#") + ")");

        // the parry: it breaks the step in your hands, keeps the chain's place
        Clear();
        Step(1.2f, false, false, false);
        var target = Dummy(EnemyType.Brute, from + new V2(110f, 0f));
        me.FireCd = 0f;
        Step(dt * 2f, true, false, false);
        int stepAfter = me.FlStep;
        Step(0.2f, false, false, true);
        Check(took(target) == 0f, "raising the parry before the sweep lands breaks it: no hit (" + took(target).ToString("0.#") + ")");
        Check(g.Effects.Any(e => e.Kind == FxKind.FrostBreak), "the lance bursts (FxKind.FrostBreak)");
        Check(me.FlStep == stepAfter && stepAfter == 1, "and the chain keeps its place (" + me.FlStep + ")");
        Step(0.4f, false, false, false);

        // the Rime Counter (a perfect parry primes it): the quake comes out with no wind-up and one more chill
        Clear(); g.Zones.Clear();
        me.FlStep = 0; me.FlIdle = 0f; me.FireCd = 0f;
        Step(0.2f, true, false, false);
        var rimeT = Dummy(EnemyType.Grunt, from + new V2(118f, 0f));
        me.FlStep = 3; me.FlIdle = 0f; me.FireCd = 0f; me.FlRime = true;
        Step(0.22f, true, false, false);
        Check(took(rimeT) > 0f && !me.FlRime, "a Rime Counter quake lands without its wind-up (" + took(rimeT).ToString("0.#") + " after 0.22 s)");
        Check(rimeT.FrostChill == 2, "and adds one more chill (" + rimeT.FrostChill + ")");
        Step(1.5f, false, false, false);

        // Alt: Winterfall
        Clear(); g.Zones.Clear();
        V2 spot = right;
        var in1 = Dummy(EnemyType.Grunt, spot + new V2(40f, 30f));
        var in2 = Dummy(EnemyType.Grunt, spot + new V2(-60f, -40f));
        var onWay = Dummy(EnemyType.Brute, from + new V2(150f, 0f));
        var outside = Dummy(EnemyType.Grunt, from + new V2(0f, 360f));
        me.FireCd = 0f; me.FlStep = 0;
        Step(dt * 4f, false, true, false);
        var lance = g.WinterfallOf(1);
        Check(lance != null && lance.Pos.CloserThan(spot, 1f) && took(in1) == 0f, "Alt hurls the lance at the cursor");
        int steps = g.Effects.Count(e => e.Kind == FxKind.FrostStep);
        Step(Game.WfHold - dt * 8f, true, false, false);
        Check(g.Effects.Count(e => e.Kind == FxKind.FrostStep) == steps, "you can't attack while your new one grows");
        Check(client.Game.WinterfallOf(1) != null && client.Game.WinterfallOf(1).Origin.CloserThan(from, 1f), "the other screen sees it fly from you");
        Step(Game.WfLand - Game.WfHold + 0.1f, false, false, false);
        Check(near(took(in1), Game.WfMult * unit) && Game.IceFrozen(in1) && Game.IceFrozen(in2), "it lands on everything round the spot and freezes it (" + took(in1).ToString("0.#") + ")");
        Check(took(outside) == 0f && took(onWay) == 0f, "and nothing outside, or under its way there");
        me.FireCd = 0f;
        Step(0.2f, true, false, false);
        Check(g.Effects.Count(e => e.Kind == FxKind.FrostStep) > steps && g.WinterfallOf(1) != null, "you fight on with the new one while it stands");
        float z0 = took(in1), w0 = took(onWay);
        Step(dt * 4f, false, true, false);
        Step(Game.WfPull, false, false, false);
        Check(near(took(in1) - z0, Game.WfBackMult * unit * Game.FlShatterMult) && !Game.IceFrozen(in1), "Alt again bursts it, shattering them for 2.5x (" + (took(in1) - z0).ToString("0.#") + ")");
        Step(Game.WfBackTime + 0.1f, false, false, false);
        Check(near(took(onWay) - w0, Game.WfCutMult * unit), "and it cuts what's on its way home once (" + (took(onWay) - w0).ToString("0.#") + ")");
        Check(g.WinterfallOf(1) == null, "it's gone");
        Step(dt * 4f, false, true, false);
        Check(g.WinterfallOf(1) == null, "and Alt does nothing while it cools down");
        Step(Game.WfCd, false, false, false);
        Step(dt * 4f, false, true, false);
        Check(g.WinterfallOf(1) != null, "ready again after its cooldown");
        Step(Game.WfLand + Game.WfStand - 0.3f, false, false, false);
        Check(g.WinterfallOf(1) != null, "left alone it stands for 3 s");
        Step(0.4f, false, false, false);
        Check(g.WinterfallOf(1) == null && g.Effects.Any(e => e.Kind == FxKind.WinterfallBack), "then comes back by itself");

        Check(Math.Abs(g.WeaponRange(me) - (me.Def.BodyR + Game.FlArcR)) < 0.5f, "the aim line reaches as far as the sweeps");
        var card = Upgrades.All.FirstOrDefault(u => u.Name == "Glacier");
        Check(card != null && card.Weapons != null && card.Weapons.Contains(WeaponId.FrostLance), "Glacier is a Frost Lance card");
        host.Leave(""); client.Leave("");
    }

    static void StormHammerTest(float dt)
    {
        // The Storm Hammer: a spinning hammer smashes one enemy (most of the damage) and electrifies it; it arcs a
        // little lightning to the enemies round it, three times over a second.
        var flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
        var volley = typeof(Game).GetMethod("FireVolley", flags);
        var spawn = typeof(Game).GetMethod("SpawnEnemyAt", flags);
        int port = nextPort++;
        var host = HostAs(new Session { AutoStart = 1 }, port, false, "Solo", Role.Tank, 2, 0, Kit.Elementalist);
        var g = host.Game;
        host.StartMatch();
        var me = g.Players[1];
        g.DevSetGod(1, true);
        Check(me.Weapon.Id == WeaponId.StormHammer, "the Elementalist Tank's third weapon is the Storm Hammer");
        g.Enemies.Clear(); g.Bullets.Clear();
        var spots = new[] { new V2(400f, 450f), new V2(400f, 540f), new V2(400f, 360f), new V2(470f, 530f), new V2(400f, 700f) };  // the target, three round it, one too far
        var dummies = spots.Select(at => { var e = (Enemy)spawn.Invoke(g, new object[] { EnemyType.Brute, at, 0f, 0, false }); e.Hp = e.MaxHp = 1e5f; e.SpawnT = 0f; return e; }).ToArray();
        Action<float> step = secs => { for (int f = 0; f < secs * 60; f++) { for (int k = 0; k < dummies.Length; k++) { dummies[k].Pos = spots[k]; dummies[k].FrozenT = 1f; } me.Pos = new V2(200f, 450f); host.Poll(); g.FixedStep(dt, new PlayerInput { AimAt = new V2(900f, 450f) }); } };
        me.Pos = new V2(200f, 450f);
        volley.Invoke(g, new object[] { me, 0f, 0 });
        bool early = g.Bullets.Values.Any(b => b.Owner == 1 && b.Kind == Defs.HammerShot);  // the hammer is still in the hand: it leaves HammerThrowRelease after the click
        step(Game.HammerThrowRelease + 0.04f);
        bool hammer = !early && g.Bullets.Values.Any(b => b.Owner == 1 && b.Kind == Defs.HammerShot);
        float landed = 0f;
        for (int f = 0; f < 60 && landed == 0f; f++) { step(1f / 60f); landed = dummies[0].MaxHp - dummies[0].Hp; }
        float first = dummies[1].MaxHp - dummies[1].Hp;
        step(1.2f);
        float[] took = dummies.Select(e => e.MaxHp - e.Hp).ToArray();
        Console.WriteLine("  storm hammer: target {0:0.0}; round it {1:0.0} / {2:0.0} / {3:0.0} (first arc {4:0.0}); too far {5:0.0}",
            took[0], took[1], took[2], took[3], first, took[4]);
        Check(hammer && landed > 0f && took[0] == landed, "the Storm Hammer flies as a spinning hammer and smashes the enemy it hits (the arcs never hit it)");
        Check(Math.Abs(first - landed * Game.HammerArcMult) < 0.2f && took.Skip(1).Take(3).All(d => Math.Abs(d - landed * Game.HammerArcMult * Game.ShockPulses) < 0.3f) && took[4] == 0f,
            "the electrified enemy arcs a little lightning to 3 enemies round it, three times, and not to one too far away");
        Check(took[1] < took[0] * 0.5f, "most of the damage is the hammer's");
        host.Leave("");
    }

    static void StormHammerSlamTest(float dt)
    {
        // The Storm Hammer's Alt slam: after its wind-up a shockwave runs out from a point ahead of you and hurts every enemy it
        // crosses once (and electrifies it), not the ones beyond its reach; the key has a cooldown.
        var flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
        var slam = typeof(Game).GetMethod("HostHammerSlam", flags);
        var spawn = typeof(Game).GetMethod("SpawnEnemyAt", flags);
        int port = nextPort++;
        var host = HostAs(new Session { AutoStart = 1 }, port, false, "Solo", Role.Tank, 2, 0, Kit.Elementalist);
        var g = host.Game;
        host.StartMatch();
        var me = g.Players[1];
        g.DevSetGod(1, true);
        g.Enemies.Clear(); g.Bullets.Clear(); g.Effects.Clear();
        var spots = new[] { new V2(330f, 450f), new V2(480f, 450f), new V2(800f, 450f) };  // near the crater (252, 450), inside the reach, far outside it
        var dummies = spots.Select(at => { var e = (Enemy)spawn.Invoke(g, new object[] { EnemyType.Brute, at, 0f, 0, false }); e.Hp = e.MaxHp = 1e5f; e.SpawnT = 0f; return e; }).ToArray();
        Action<float> step = secs => { for (int f = 0; f < secs * 60; f++) { for (int k = 0; k < dummies.Length; k++) { dummies[k].Pos = spots[k]; dummies[k].FrozenT = 1f; } me.Pos = new V2(200f, 450f); host.Poll(); g.FixedStep(dt, new PlayerInput { AimAt = new V2(900f, 450f) }); } };
        me.Pos = new V2(200f, 450f); me.Aim = 0f;
        slam.Invoke(g, new object[] { me, new V2(600f, 450f) });
        slam.Invoke(g, new object[] { me, new V2(600f, 450f) });  // (pressed again: the cooldown refuses it)
        Check(g.Effects.Count(e => e.Kind == FxKind.HammerThrow) == 1, "the slam's wind-up is one HammerThrow effect, and a second press inside the cooldown is refused");
        step(Game.HammerSlamWind - 0.1f);
        Check(dummies.All(e => e.Hp == e.MaxHp) && !g.Effects.Any(e => e.Kind == FxKind.HammerSlam), "nothing is hurt during the wind-up");
        step(0.1f + 1.2f);
        float[] took = dummies.Select(e => e.MaxHp - e.Hp).ToArray();
        Console.WriteLine("  hammer slam: near {0:0.0}, inside {1:0.0}, outside {2:0.0}", took[0], took[1], took[2]);
        Check(g.Effects.Any(e => e.Kind == FxKind.HammerSlam) || took[0] > 0f, "the impact sends the shockwave effect");
        Check(took[0] >= me.Weapon.Damage * Game.HammerSlamDmg && took[1] >= me.Weapon.Damage * Game.HammerSlamDmg, "the wave hurts every enemy it crosses for the slam's damage (plus the electrify arcs)");
        Check(took[2] == 0f, "an enemy beyond the wave's reach is not hurt");
        host.Leave("");
    }

    static void GolemStaffTest(float dt)
    {
        // The Golem Staff: hold to charge, let go to lob a boulder over enemies; the charge sets how far (and how hard)
        // it lands, and it crushes everything under it. The Golem still fights beside you.
        var flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
        var volley = typeof(Game).GetMethod("FireVolley", flags);
        var spawn = typeof(Game).GetMethod("SpawnEnemyAt", flags);
        int port = nextPort++;
        var host = HostAs(new Session { AutoStart = 1 }, port, false, "Solo", Role.Tank, 0, 0, Kit.Summoner);
        var g = host.Game;
        host.StartMatch();
        var me = g.Players[1];
        g.DevSetGod(1, true);
        for (int f = 0; f < 30; f++) { host.Poll(); g.FixedStep(dt, new PlayerInput()); }
        Check(me.Weapon.Id == WeaponId.GolemStaff && Game.ChargeWeapon(WeaponId.GolemStaff) && g.Minions.Values.Any(m => m.Owner == 1 && m.Companion),
            "the Summoner Tank's Golem Staff charges like a bow, and its Golem is still there");
        var golem = g.Minions.Values.First(m => m.Owner == 1 && m.Kind == MinionKind.Golem);
        for (int f = 0; f < 120; f++) { host.Poll(); g.FixedStep(dt, new PlayerInput()); }
        Check(Math.Abs(golem.Scale - Game.GolemScale) < 1e-4f && Game.TitanBlocking(golem) && golem.BlockHp > 300f && golem.BlockHp < 500f,
            "the Golem is a small Titan: scaled to " + Game.GolemScale + ", risen and standing, soaking about 400");
        V2 from = new V2(200f, 450f);
        Func<V2[], float, float[]> Throw = (spots, draw) =>
        {
            g.Enemies.Clear(); g.Bullets.Clear(); g.Minions.Clear();
            var dummies = spots.Select(at => { var e = (Enemy)spawn.Invoke(g, new object[] { EnemyType.Brute, at, 0f, 0, false }); e.Hp = e.MaxHp = 1e5f; e.SpawnT = 0f; return e; }).ToArray();
            me.Pos = from;
            me.BowShotDraw = draw;
            volley.Invoke(g, new object[] { me, 0f, 0 });
            for (int f = 0; f < 60; f++)
            {
                for (int k = 0; k < dummies.Length; k++) { dummies[k].Pos = spots[k]; dummies[k].FrozenT = 1f; }
                me.Pos = from;
                g.Minions.Clear();  // only the boulder's damage counts here
                host.Poll(); g.FixedStep(dt, new PlayerInput { AimAt = new V2(900f, 450f) });
            }
            return dummies.Select(e => e.MaxHp - e.Hp).ToArray();
        };
        float far = Game.BoulderDistance(1f), near = Game.BoulderDistance(0f);
        // Full charge: lands at its farthest. Under the throw and well beside the landing are untouched.
        var full = Throw(new[] { from + new V2(far, 0f), from + new V2(far, 60f), from + new V2(far * 0.5f, 0f), from + new V2(far, 120f) }, g.BowFull(me));
        Console.WriteLine("  golem staff, full: landing {0:0.0}, 60 px off {1:0.0}, under the throw {2:0.0}, 120 px off {3:0.0}", full[0], full[1], full[2], full[3]);
        Check(full[0] > 0f && full[1] == full[0] && full[2] == 0f && full[3] == 0f,
            "a fully charged boulder flies over enemies and crushes everything where it lands, at its farthest");
        // A tap: lands close, for half damage, and doesn't reach the far spot.
        var tap = Throw(new[] { from + new V2(near, 0f), from + new V2(far, 0f) }, Game.BowMinDraw);
        Console.WriteLine("  golem staff, tap: near {0:0.0}, far {1:0.0}", tap[0], tap[1]);
        Check(Math.Abs(tap[0] - full[0] * Game.BoulderTap) < 0.5f && tap[1] == 0f, "a tap lobs it close, for half the damage");
        me.Pos = from;
        Check(Math.Abs(g.WeaponRange(me) - near * me.Stats.ShotSpeedMult) < 0.5f, "the aim line shows where an uncharged boulder lands");
        host.Leave("");
    }

    static void BoneGuardTest(float dt)
    {
        // The Bone Guard (BoneGuard.cs): a three-step femur club combo whose hits mark enemies and charge Skeleton Guards (0 to
        // start, 3 at most, no charge while full), the Crush's shove, and Alt's Ossuary Fusion into the Bone Colossus.
        var flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
        var spawn = typeof(Game).GetMethod("SpawnEnemyAt", flags);
        var fuse = typeof(Game).GetMethod("HostBoneFuse", flags);
        var raise = typeof(Game).GetMethod("RaiseSkeleton", flags);
        var hurt = typeof(Game).GetMethod("HurtGuard", flags);
        var pick = typeof(Game).GetMethod("SkelTarget", flags);
        int port = nextPort++;
        var host = HostAs(new Session { AutoStart = 2 }, port, false, "Tank", Role.Tank, 1, 0, Kit.Summoner);
        var client = JoinAs(port, false, "Healer", Role.Healer, 0);
        var s = new[] { host, client };
        WaitForGame(host, client, dt);
        var g = host.Game;
        Run(s, dt, 6, () => g.State == MatchState.Fighting);
        var me = g.Players[1];
        g.DevSetGod(1, true); g.DevSetGod(2, true);
        Check(me.Weapon.Id == WeaponId.BoneGuard && me.Weapon.Melee, "the Summoner Tank's second weapon is the Bone Guard, a melee weapon");
        g.Bot = client.Game.Bot = false;
        V2 from = new V2(500f, 450f);
        var mine = new List<Enemy>();
        var pins = new Dictionary<Enemy, V2>();
        Func<EnemyType, V2, Enemy> dummy = (type, at) =>
        {
            var e = (Enemy)spawn.Invoke(g, new object[] { type, at, 0f, 0, false });
            pins[e] = at;
            e.Hp = e.MaxHp = 1e6f; e.SpawnT = 0f; e.FireT = 99f; e.CageT = 999f;  // held still, no shots
            mine.Add(e);
            return e;
        };
        Func<int> skeletons = () => g.Minions.Values.Count(m => m.Owner == 1 && m.Kind == MinionKind.SkeletonGuard && !Game.IsColossus(m));
        int maxStep = 0;
        Action<float, bool, V2> play = (secs, fire, aimAt) =>
        {
            for (int f = 0; f < secs * 60; f++)
            {
                foreach (var e in g.Enemies.Values) if (!mine.Contains(e)) e.Hp = 0f;
                foreach (var e in mine) { e.FireT = 99f; if (e.CageT > 0f) { e.Pos = pins[e]; e.KnockLeft = default(V2); } }
                me.Pos = from;
                host.Poll(); g.FixedStep(dt, new PlayerInput { Fire = fire, AimAt = aimAt }); g.Update(dt);
                client.Poll(); client.Game.FixedStep(dt, new PlayerInput()); client.Game.Update(dt);
                maxStep = Math.Max(maxStep, me.Combo & 7);
            }
        };
        play(0.3f, false, from + new V2(100f, 0f));
        g.Minions.Clear();
        Check(skeletons() == 0 && me.BoneCharge == 0, "you start with no skeletons and no charge");

        // Three grunts in reach: the combo marks them and its hits raise skeletons.
        V2 front = from + new V2(40f, 0f);
        dummy(EnemyType.Grunt, front + new V2(0f, -18f));
        var b = dummy(EnemyType.Grunt, front);
        dummy(EnemyType.Grunt, front + new V2(0f, 18f));
        play(0.4f, true, front);
        Enemy cb;
        bool clientMark = client.Game.Enemies.TryGetValue(b.Id, out cb) && cb.BoneMarked;
        Check(b.BoneMarkT > 0f && b.Hp < b.MaxHp && clientMark, "a club hit marks the enemy (everyone sees the rune)");
        int first = -1;
        for (int f = 0; f < 240 && first < 0; f++) { play(1f / 60f, true, front); if (skeletons() > 0) first = f; }
        Check(first >= 0 && skeletons() == 1, "hits charge a skeleton: it claws up beside you");
        play(4f, true, front);
        var cme = client.Game.Players[1];
        Console.WriteLine("  bone guard: steps reached {0}, skeletons {1}, charge host {2} client {3}", maxStep, skeletons(), me.BoneCharge, cme.BoneCharge);
        Check(maxStep == 3, "Fire runs the Sweep, Backhand and Crush");
        Check(skeletons() == Game.BoneSkelBase && me.BoneCharge == 0 && cme.BoneCharge == 0, "at most 3 skeletons, and a full squad holds no charge");
        play(1f, true, front);
        Check(skeletons() == Game.BoneSkelBase && me.BoneCharge == 0, "while full, hits charge nothing");

        // One falls: the charge picks up again.
        var victim = g.Minions.Values.First(m => m.Owner == 1 && m.Kind == MinionKind.SkeletonGuard);
        hurt.Invoke(g, new object[] { victim, 1e6f });
        bool crumbled = g.Effects.Exists(x => x.Kind == FxKind.BoneCrumble);
        play(0.5f, true, front);
        Check(crumbled && (skeletons() == Game.BoneSkelBase - 1 && me.BoneCharge > 0 || skeletons() == Game.BoneSkelBase), "a fallen skeleton crumbles, and hits charge again");

        // The skeletons go for marked enemies first.
        var near = dummy(EnemyType.Grunt, from + new V2(-60f, 0f));
        var sk = g.Minions.Values.First(m => m.Owner == 1 && m.Kind == MinionKind.SkeletonGuard);
        near.BoneMarkT = 0f;
        var picked = (Enemy)pick.Invoke(g, new object[] { sk, me, Game.SkelLeash });
        Check(picked != null && picked.BoneMarkT > 0f, "a skeleton goes for a marked enemy over an unmarked one");
        near.Hp = 0f; mine.Remove(near);

        // The Crush shoves a grunt (not a heavy).
        foreach (var e in mine) e.Hp = 0f;
        mine.Clear();
        play(0.9f, false, front);
        var loose = dummy(EnemyType.Grunt, front); loose.CageT = 0f; loose.Speed = 0f;
        var brute = dummy(EnemyType.Brute, from + new V2(0f, 60f));
        me.Combo = 2; me.ComboT = 0.5f; me.FireCd = 0f;  // the next press is the Crush
        V2 before = loose.Pos;
        play(0.9f, true, front);
        float moved = loose.Pos.DistanceTo(before);
        Console.WriteLine("  bone guard: the Crush moved a grunt {0:0} px", moved);
        Check(moved > Game.BoneCrushKnock * 0.6f, "the Crush shoves what it hits back");
        loose.Hp = 0f; brute.Hp = 0f; mine.Clear();

        // Ossuary Fusion: every skeleton into the Colossus, its health their sum.
        g.Minions.Clear();
        me.BoneFuseCd = 0f;
        for (int k = 0; k < 3; k++) raise.Invoke(g, new object[] { me, k });
        var sks = g.Minions.Values.Where(m => m.Owner == 1 && m.Kind == MinionKind.SkeletonGuard).ToList();
        sks[2].Hp *= 0.5f;
        float sum = sks.Sum(m => m.Hp), maxSum = sks.Sum(m => m.MaxHp);
        V2 cursor = from + new V2(150f, 0f);
        fuse.Invoke(g, new object[] { me, cursor });
        var big = g.Minions.Values.FirstOrDefault(m => m.Owner == 1 && Game.IsColossus(m));
        play(0.2f, false, cursor);
        bool clientBig = client.Game.Minions.Values.Any(m => m.Owner == 1 && Game.IsColossus(m));
        Check(big != null && skeletons() == 0 && Math.Abs(big.Hp - sum) < 0.5f && Math.Abs(big.MaxHp - maxSum) < 0.5f && big.Pos.DistanceTo(cursor) < 2f && me.BoneFuseCd > 5f && clientBig,
            "Alt fuses every skeleton into one Bone Colossus at the cursor, its health their sum (everyone sees it)");

        // Feed it: a new skeleton's health is added and it grows.
        float hp0 = big.Hp, max0 = big.MaxHp, sc0 = big.Scale;
        raise.Invoke(g, new object[] { me, 0 });
        me.BoneFuseCd = 0f;
        fuse.Invoke(g, new object[] { me, from });
        Check(g.Minions.Values.Count(m => m.Owner == 1 && Game.IsColossus(m)) == 1 && skeletons() == 0 && big.MaxHp > max0 && big.Hp > hp0 && big.Scale > sc0,
            "with the Colossus up, Alt feeds it new skeletons: more health, and it grows");
        for (int k = 0; k < 6; k++) { raise.Invoke(g, new object[] { me, k % 3 }); me.BoneFuseCd = 0f; fuse.Invoke(g, new object[] { me, from }); }
        Check(big.MaxHp <= Game.ColossusCap * g.EnemyDamageScale(Math.Max(1, g.Wave)) * me.Stats.MinionToughMult + 0.5f && big.Scale <= Game.ColossusScale * Game.ColossusGrowMax + 0.01f,
            "its health is capped at 400 (wave-scaled) and it stops growing at 1.5x");

        // No skeletons: Alt does nothing and costs nothing.
        me.BoneFuseCd = 0f;
        int before2 = g.Minions.Count;
        fuse.Invoke(g, new object[] { me, from });
        Check(me.BoneFuseCd == 0f && g.Minions.Count == before2, "with no skeletons, Alt does nothing (no cooldown)");

        // The Colossus slams a marked enemy in front of it.
        var foe = dummy(EnemyType.Grunt, big.Pos + new V2(45f, 0f));
        foe.BoneMarkT = 99f;
        big.Cd = 0f;
        for (int f = 0; f < 150; f++) { foe.BoneMarkT = 99f; play(1f / 60f, false, from); }
        bool slammed = g.Effects.Exists(x => x.Kind == FxKind.BoneSlam) || foe.Hp < foe.MaxHp;
        Check(slammed && foe.Hp < foe.MaxHp, "the Colossus walks to a marked enemy and slams it");
        host.Leave(""); client.Leave("");
    }

    static void LightConeTest(float dt)
    {
        // Chain Light: a cone of light whose damage is shared between every enemy in it; light arcs to each.
        var flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
        var volley = typeof(Game).GetMethod("FireVolley", flags);
        var spawn = typeof(Game).GetMethod("SpawnEnemyAt", flags);
        int port = nextPort++;
        var host = HostAs(new Session { AutoStart = 1 }, port, false, "Solo", Role.Healer, 0, 0, Kit.Elementalist);
        var g = host.Game;
        host.StartMatch();
        var me = g.Players[1];
        g.DevSetGod(1, true);
        me.Weapon = Defs.Weapons.First(w => w.Id == WeaponId.ChainLight);
        V2 from = new V2(300f, 450f);
        Func<V2[], float[]> Cast = spots =>
        {
            g.Enemies.Clear(); g.Effects.Clear();
            var dummies = spots.Select(at => { var e = (Enemy)spawn.Invoke(g, new object[] { EnemyType.Brute, at, 0f, 0, false }); e.Hp = e.MaxHp = 1e5f; e.SpawnT = 0f; return e; }).ToArray();
            me.Pos = from;
            volley.Invoke(g, new object[] { me, 0f, 0 });
            return dummies.Select(e => e.MaxHp - e.Hp).ToArray();
        };
        var one = Cast(new[] { from + new V2(200f, 0f) });
        int arcs1 = g.Effects.Count(fx => fx.Kind == FxKind.Bolt);
        var four = Cast(new[] { from + new V2(150f, 0f), from + new V2(200f, 60f), from + new V2(250f, -80f), from + new V2(120f, 30f), from + new V2(-150f, 0f), from + new V2(150f, 260f) });
        int arcs4 = g.Effects.Count(fx => fx.Kind == FxKind.Bolt);
        bool cone = g.Effects.Any(fx => fx.Kind == FxKind.LightCone);
        Console.WriteLine("  chain light: one enemy takes {0:0.0}; four share it: {1:0.0} / {2:0.0} / {3:0.0} / {4:0.0}; behind {5:0.0}, off to the side {6:0.0}; arcs {7} then {8}",
            one[0], four[0], four[1], four[2], four[3], four[4], four[5], arcs1, arcs4);
        Check(cone && one[0] > 0f && arcs1 == 1, "Chain Light flashes a cone of light, and one enemy in it takes all of its damage");
        Check(four.Take(4).All(d => Math.Abs(d - one[0] / 4f) < 0.2f) && four[4] == 0f && four[5] == 0f && arcs4 == 4,
            "with four enemies in the cone each takes a quarter, light arcs to each, and nothing outside it is hit");
        // Barrage: more cones side by side, each sharing its own damage; a lone enemy is still in just one.
        var fanned = typeof(Game).GetMethod("FireFanned", flags);
        Func<V2[], int, float[]> CastFanned = (spots, fan) =>
        {
            g.Enemies.Clear(); g.Effects.Clear();
            var dummies = spots.Select(at => { var e = (Enemy)spawn.Invoke(g, new object[] { EnemyType.Brute, at, 0f, 0, false }); e.Hp = e.MaxHp = 1e5f; e.SpawnT = 0f; return e; }).ToArray();
            me.Pos = from; me.Stats.Fan = fan;
            fanned.Invoke(g, new object[] { me, 0f, 0 });
            me.Stats.Fan = 0;
            return dummies.Select(e => e.MaxHp - e.Hp).ToArray();
        };
        V2 beside = from + V2.FromAngle(2f * Game.LightConeHalf) * 200f;  // the middle of the first Barrage cone
        var lone = CastFanned(new[] { from + new V2(200f, 0f) }, 3);
        int cones = g.Effects.Count(fx => fx.Kind == FxKind.LightCone);
        var noBarrage = CastFanned(new[] { beside }, 0);
        var withBarrage = CastFanned(new[] { from + new V2(200f, 0f), beside }, 1);
        Console.WriteLine("  chain light + barrage: lone enemy takes {0:0.0} with 3 stacks ({1} cones); beside the cone {2:0.0} without, {3:0.0} with (and the one ahead {4:0.0})",
            lone[0], cones, noBarrage[0], withBarrage[1], withBarrage[0]);
        Check(cones == 4 && Math.Abs(lone[0] - one[0]) < 0.2f, "Barrage on Chain Light adds cones, but a lone enemy still takes one cone's damage");
        Check(noBarrage[0] == 0f && Math.Abs(withBarrage[1] - one[0] * Game.BarrageCopyDamage) < 0.2f && Math.Abs(withBarrage[0] - one[0]) < 0.2f,
            "each Barrage cone sits beside the first and shares out its own damage (60%, like other weapons' Barrage copies)");
        // Widened by Homing and Magnum Rounds and fanned by Barrage, it still never reaches round behind you.
        me.Stats.Homing = 6f; float size0 = me.Stats.ShotSizeMult; me.Stats.ShotSizeMult = 1.6f;
        float spread = 2f * Game.LightConeHalfFor(me, 3) * 3f;
        var round = CastFanned(new[] { from + new V2(-200f, 0f), from + new V2(0f, 200f) }, 2);
        me.Stats.Homing = 0f; me.Stats.ShotSizeMult = size0;
        Console.WriteLine("  chain light, 3 Homing + big Magnum + 2 Barrage: cones cover {0:0} degrees; behind you {1:0.0}, beside you {2:0.0}",
            spread * 180f / MathX.Pi, round[0], round[1]);
        Check(spread <= Game.LightConeMaxSpread + 1e-3f && round[0] == 0f, "Chain Light's cones never make a ring: at most 200 degrees, nothing behind you is hit");
        host.Leave("");
    }

    static void SanguineOrbTest(float dt)
    {
        // The Sanguine Orb: flies straight, homes at the last moment, circles in and coats the enemy (its hit and a bleed
        // stack land as it closes), charging the heal reserve; with enough reserve it coats a hurt ally in healing blood.
        var flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
        var volley = typeof(Game).GetMethod("FireVolley", flags);
        var spawn = typeof(Game).GetMethod("SpawnEnemyAt", flags);
        int port = nextPort++;
        var host = HostAs(new Session { AutoStart = 2 }, port, false, "Healer", Role.Healer, 0, 0, Kit.Hemomancer);
        var client = JoinAs(port, false, "Tank", Role.Tank, 0);
        var s = new[] { host, client };
        WaitForGame(host, client, dt);
        var g = host.Game;
        Run(s, dt, 6, () => g.State == MatchState.Fighting);
        var me = g.Players[1];
        var ally = g.Players[2];
        g.DevSetGod(1, true); g.DevSetGod(2, true);
        g.Bot = client.Game.Bot = false;
        me.Weapon = Defs.Weapons.First(w => w.Id == WeaponId.SanguineOrb);
        V2 from = new V2(300f, 450f), allyAt = new V2(300f, 200f);
        var keep = new List<Enemy>();
        Action<float> play = secs =>
        {
            for (int f = 0; f < secs * 60; f++)
            {
                foreach (var e in g.Enemies.Values) if (!keep.Contains(e)) e.Hp = 0f;
                foreach (var e in keep) e.FrozenT = 1f;
                me.Pos = from; ally.Pos = client.Game.Me.Pos = allyAt;  // the client sends its own position
                host.Poll(); g.FixedStep(dt, new PlayerInput()); g.Update(dt);
                client.Poll(); client.Game.FixedStep(dt, new PlayerInput()); client.Game.Update(dt);
            }
        };
        Func<V2, Enemy> dummy = at => { var e = (Enemy)spawn.Invoke(g, new object[] { EnemyType.Brute, at, 0f, 0, false }); e.Hp = e.MaxHp = 1e5f; e.SpawnT = 0f; keep.Add(e); return e; };
        play(0.3f);
        me.BloodReserve = 0f;
        // An enemy 40 px off the line of fire: the orb homes onto it at the last moment. One 150 px off is left alone.
        var near = dummy(from + new V2(260f, 40f));
        var wide = dummy(from + new V2(200f, 150f));
        volley.Invoke(g, new object[] { me, 0f, 0 });
        float caught = -1f;
        for (int f = 0; f < 90 && caught < 0f; f++) { play(1f / 60f); if (g.Effects.Any(fx => fx.Kind == FxKind.BloodCoat)) caught = f / 60f; }
        float during = near.MaxHp - near.Hp;
        play(Game.CoatTime + 0.05f);
        float hit = near.MaxHp - near.Hp, bleed1 = near.BleedDps;
        Console.WriteLine("  sanguine orb: caught after {0:0.00} s; {1:0.0} while circling, {2:0.0} once covered; bleed {3:0.0}/s; reserve {4:0}; the wide one {5:0.0}",
            caught, during, hit, bleed1, me.BloodReserve, wide.MaxHp - wide.Hp);
        Check(caught > 0f && during == 0f && hit > 0f && wide.Hp == wide.MaxHp, "a Sanguine Orb homes onto an enemy near its path at the last moment, circles it, and hits once it's covered");
        Check(near.BleedT > 0f && Math.Abs(me.BloodReserve - Game.ReserveGain) < 0.5f && client.Game.Players[1].BloodReserve == me.BloodReserve,
            "covering an enemy makes it bleed and charges the heal reserve (and the client sees it)");
        volley.Invoke(g, new object[] { me, (near.Pos - from).Angle, 0 });
        play(1f);
        Check(near.BleedDps > bleed1 * 1.5f, "each orb that covers an enemy adds a bleed stack");
        keep.Clear(); near.Hp = wide.Hp = 0f;
        // Shooting a hurt ally: nothing without enough reserve, a coat of healing blood with it.
        ally.Hp = ally.MaxHp * 0.3f;
        me.BloodReserve = Game.AllyCoatCost - 1f;
        volley.Invoke(g, new object[] { me, (allyAt - from).Angle, 0 });
        play(0.8f);
        bool noCoat = ally.CoatT <= 0f;
        me.BloodReserve = Game.AllyCoatCost + 5f;
        float h0 = ally.Hp;
        volley.Invoke(g, new object[] { me, (allyAt - from).Angle, 0 });
        play(0.8f);
        bool coated = ally.CoatT > 0f && client.Game.Players[2].CoatT > 0f;
        float reserveLeft = me.BloodReserve;
        play(Game.AllyCoatTime);
        Console.WriteLine("  sanguine orb: ally coated {0} (without reserve {1}); reserve left {2:0}; healed {3:0.0}", coated, !noCoat, reserveLeft, ally.Hp - h0);
        Check(noCoat && coated && Math.Abs(reserveLeft - 5f) < 0.5f && ally.Hp - h0 >= Game.AllyCoatHeal - 1f && ally.Hp - h0 < Game.AllyCoatHeal + 6f,  // (plus a little from the healer's aura)
            "with 25 reserve an orb coats a hurt ally in healing blood (30 health over 4 s); without it, nothing");
        host.Leave(""); client.Leave("");
    }

    static void FireballArcTest(float dt)
    {
        // The Fireball rolls on through a line of enemies, hitting and burning each.
        var flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
        var volley = typeof(Game).GetMethod("FireVolley", flags);
        var spawn = typeof(Game).GetMethod("SpawnEnemyAt", flags);
        int port = nextPort++;
        var host = HostAs(new Session { AutoStart = 1 }, port, false, "Solo", Role.Dps, 0, 0, Kit.Elementalist);
        var g = host.Game;
        host.StartMatch();
        var me = g.Players[1];
        g.DevSetGod(1, true);
        V2 from = new V2(200f, 450f);
        Func<V2[], Enemy[]> dummies = spots =>
        {
            g.Enemies.Clear(); g.Bullets.Clear(); g.Effects.Clear();
            return spots.Select(at => { var e = (Enemy)spawn.Invoke(g, new object[] { EnemyType.Brute, at, 0f, 0, false }); e.Hp = e.MaxHp = 1e5f; e.SpawnT = 0f; return e; }).ToArray();
        };
        Action<Enemy[], V2[], float> play = (ds, spots, secs) =>
        {
            for (int f = 0; f < secs * 60; f++)
            {
                for (int k = 0; k < ds.Length; k++) { ds[k].Pos = spots[k]; ds[k].FrozenT = Math.Max(ds[k].FrozenT, 0.01f); }
                me.Pos = from;
                host.Poll(); g.FixedStep(dt, new PlayerInput { AimAt = new V2(1500f, 450f) });
            }
        };

        me.Weapon = Defs.Weapons.First(w => w.Id == WeaponId.Fireball);
        var line = new[] { from + new V2(150f, 0f), from + new V2(230f, 10f), from + new V2(310f, -10f) };
        var row = dummies(line);
        me.Pos = from;
        me.BowShotDraw = 5f;  // a full ball (a tap is small: ballcharge, Tests/BallCharge.cs)
        volley.Invoke(g, new object[] { me, 0f, 0 });
        var ball = g.Bullets.Values.FirstOrDefault(b => b.Owner == 1);
        play(row, line, 1.2f);
        Console.WriteLine("  fireball: radius {0}; hits {1:0.0} / {2:0.0} / {3:0.0}; all burning {4}", ball == null ? 0f : ball.Radius,
            row[0].MaxHp - row[0].Hp, row[1].MaxHp - row[1].Hp, row[2].MaxHp - row[2].Hp, row.All(e => e.BurnT > 0f || e.BurnDps > 0f));
        Check(ball != null && ball.Kind == Defs.FireballShot && ball.Radius >= 25f && row.All(e => e.Hp < e.MaxHp) && row.All(e => e.BurnDps > 0f),
            "the Fireball is big, rolls on through every enemy in its path and sets each burning");

        // It passes through everything already, so Piercing Rounds roll it 15% farther a stack instead.
        g.Bullets.Clear();
        volley.Invoke(g, new object[] { me, 0f, 0 });
        float life0 = g.Bullets.Values.First(b => b.Owner == 1).Life;
        float reach0 = g.WeaponRange(me);
        me.Stats.Pierce += 2;
        g.Bullets.Clear();
        volley.Invoke(g, new object[] { me, 0f, 0 });
        float life1 = g.Bullets.Values.First(b => b.Owner == 1).Life;
        float reach1 = g.WeaponRange(me);
        me.Stats.Pierce -= 2;
        g.Bullets.Clear();
        Console.WriteLine("  fireball with Piercing Rounds: lives {0:0.00} s (was {1:0.00}), reach {2:0} px (was {3:0})", life1, life0, reach1, reach0);
        Check(Math.Abs(life1 / life0 - 1.15f) < 0.01f && reach1 > reach0, "Piercing Rounds roll the Fireball 15% farther a stack (it passes through everything already)");

        // (Arc Lightning's lock-on chain has its own suite: arclock, Tests/ArcLock.cs)
        host.Leave("");
    }
}
