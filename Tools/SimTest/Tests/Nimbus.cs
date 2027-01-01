using System.Linq;
using System;
using System.Collections.Generic;
using Arena;

// The Nimbus (a cloud that follows your cursor, rains healing, strikes on click; Nimbus.cs).
static partial class Program
{
    static void NimbusTest(float dt)
    {
        var flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
        var volley = typeof(Game).GetMethod("FireVolley", flags);
        var spawn = typeof(Game).GetMethod("SpawnEnemyAt", flags);
        var shoot = typeof(Game).GetMethod("SpawnBullet", flags);
        int port = nextPort++;
        var host = HostAs(new Session { AutoStart = 2 }, port, false, "Healer", Role.Healer, 2, 0, Kit.Elementalist);  // weapon 2: the Nimbus
        var client = JoinAs(port, false, "Tank", Role.Tank, 0);
        var s = new[] { host, client };
        WaitForGame(host, client, dt);
        var g = host.Game;
        Run(s, dt, 6, () => g.State == MatchState.Fighting);
        var me = g.Players[1];
        var ally = g.Players[2];
        g.DevSetGod(1, true); g.DevSetGod(2, true);
        g.Bot = client.Game.Bot = false;
        V2 from = new V2(300f, 450f), allyAt = new V2(300f, 100f);
        var keep = new List<Enemy>();
        var pins = new Dictionary<Enemy, V2>();
        Func<V2, EnemyType, bool, Enemy> make = (at, type, pin) =>
        {
            var e = (Enemy)spawn.Invoke(g, new object[] { type, at, 0f, 0, false });
            e.Hp = e.MaxHp = 1e5f; e.SpawnT = 0f; e.FireT = 99f; keep.Add(e);
            if (pin) pins[e] = at;
            return e;
        };
        Func<V2, Enemy> dummy = at => make(at, EnemyType.Brute, true);
        Func<int, PlayerInput> idle = f => new PlayerInput();
        Action<float, Func<int, PlayerInput>> play = (secs, input) =>
        {
            for (int f = 0; f < (int)Math.Round(secs * 60); f++)
            {
                foreach (var e in g.Enemies.Values) if (!keep.Contains(e)) e.Hp = 0f;
                foreach (var e in keep) { if (pins.ContainsKey(e)) e.Pos = pins[e]; e.FireT = 99f; }
                me.Pos = from;
                ally.Pos = client.Game.Me.Pos = allyAt;
                host.Poll(); g.FixedStep(dt, input(f)); g.Update(dt);
                client.Poll(); client.Game.FixedStep(dt, new PlayerInput()); client.Game.Update(dt);
            }
        };
        Action reset = () => { foreach (var e in keep) e.Hp = 0f; keep.Clear(); pins.Clear(); g.Bullets.Clear(); };
        Func<Minion> cloud = () => g.Minions.Values.FirstOrDefault(m => m.Owner == 1 && m.Kind == MinionKind.Nimbus && m.Companion);
        play(0.3f, idle);
        me.Weapon = Defs.Weapon(Role.Healer, Kit.Elementalist, 2);

        // --- Nimbus.
        Check(me.Weapon.Id == WeaponId.Nimbus, "the Healer Elementalist's third weapon is the Nimbus (it replaced the Prism Beam)");
        V2 cursor = from + new V2(200f, 0f);
        play(2.5f, f => new PlayerInput { AimAt = cursor });
        var c = cloud();
        Check(c != null && c.Pos.DistanceTo(cursor) < 20f, "the Nimbus's cloud floats to your cursor");
        play(0.3f, f => new PlayerInput { AimAt = from + new V2(1000f, 0f) });
        play(3f, f => new PlayerInput { AimAt = from + new V2(1000f, 0f) });
        c = cloud();
        Check(c != null && Math.Abs(c.Pos.DistanceTo(from) - Game.NimbusReach(me)) < 6f, "it stays within its leash of you when the cursor is farther (" + (int)Game.NimbusLeash + " px)");
        Check(client.Game.Minions.Values.Any(m => m.Kind == MinionKind.Nimbus), "the other player sees the cloud");

        // Rain: an ally under the cloud mends, one beside it doesn't.
        play(0.2f, f => new PlayerInput { AimAt = cursor });
        play(2.5f, f => new PlayerInput { AimAt = cursor });  // back over the cursor
        c = cloud();
        allyAt = c.Pos;
        ally.Hp = ally.MaxHp * 0.3f;
        float a0 = ally.Hp;
        play(1f, f => new PlayerInput { AimAt = cursor });
        float rained = ally.Hp - a0;
        allyAt = c.Pos + new V2(0f, Game.NimbusRain + 60f);
        ally.Hp = ally.MaxHp * 0.3f;
        a0 = ally.Hp;
        play(1f, f => new PlayerInput { AimAt = cursor });
        float dry = ally.Hp - a0;
        Console.WriteLine("  nimbus: rain healed an ally under it {0:0.0} in 1 s ({1} a second), one outside it {2:0.0}", rained, (int)Game.NimbusRainHeal, dry);
        Check(rained >= Game.NimbusRainHeal * 0.9f && rained < Game.NimbusRainHeal * 1.6f && dry < 1f, "rain heals allies standing under the cloud, 8 a second, and nobody else");
        allyAt = new V2(300f, 100f);

        // The strike: on the spot under the cloud, not elsewhere.
        c = cloud();
        var under = dummy(c.Pos); var beside = dummy(c.Pos + new V2(110f, 0f));
        play(0.1f, f => new PlayerInput { AimAt = cursor });
        float u0 = under.Hp, b0 = beside.Hp;
        volley.Invoke(g, new object[] { me, 0f, 0 });
        play(1f / 60f, f => new PlayerInput { AimAt = cursor });
        float bolt = me.Weapon.Damage * me.Stats.DmgMult;
        Console.WriteLine("  nimbus: strike hit the enemy under the cloud for {0:0.0} (a strike is {1:0.0}) and the one 110 px off for {2:0.0}", u0 - under.Hp, bolt, b0 - beside.Hp);
        Check(Math.Abs(u0 - under.Hp - bolt) < 0.5f && b0 - beside.Hp < 0.01f, "a click strikes the spot under the cloud for " + (int)me.Weapon.Damage + ", in a small blast");
        play(0.1f, f => new PlayerInput { AimAt = cursor });
        Check(client.Game.Effects.Any(e => e.Kind == FxKind.NimbusStrike), "the other player sees the lightning");
        // Rain soaks: the enemy under the cloud is wet (and stays so a moment after), the one beside it isn't.
        Check(under.WetT > 0f && beside.WetT <= 0f, "enemies under the rain are wet; ones outside it aren't");
        Check(client.Game.Enemies.Values.Any(e => e.Id == under.Id && e.Wet), "the other player sees them dripping");
        // Extra projectiles: more strikes, in a ring round the first.
        me.Stats.ExtraShots = 2;
        u0 = under.Hp;
        volley.Invoke(g, new object[] { me, 0f, 2 });
        play(1f / 60f, f => new PlayerInput { AimAt = cursor });
        Check(u0 - under.Hp > bolt * 2.5f, "each extra projectile adds a strike landing round the cloud (" + (u0 - under.Hp).ToString("0") + " on the middle of it)");
        me.Stats.ExtraShots = 0;
        reset();

        // Eye of the Storm (Alt): a hurricane on the cloud for 4 s that drags enemies round, hurts and soaks them, tears up
        // their shots and heals allies in its eye; no strikes meanwhile; a burst at the end; 12 s cooldown.
        var alt = typeof(Game).GetMethod("HostWeaponDash", flags);
        play(1f, f => new PlayerInput { AimAt = cursor });
        c = cloud();
        V2 eyeAt = c.Pos;
        var caught = make(eyeAt + new V2(100f, 0f), EnemyType.Grunt, false);
        float ang0 = (caught.Pos - eyeAt).Angle, h0 = caught.Hp;
        allyAt = eyeAt;
        ally.Hp = ally.MaxHp * 0.3f;
        a0 = ally.Hp;
        alt.Invoke(g, new object[] { 1, 33, cursor });
        Check(me.NimbusStormT > 0f && me.NimbusStormCd > 11f, "Alt turns the cloud into a hurricane and starts its 12 s cooldown");
        play(0.05f, f => new PlayerInput { AimAt = cursor });
        Check(client.Game.Effects.Any(e => e.Kind == FxKind.NimbusStorm && (int)e.Pos2.X == c.Id), "the other player sees the hurricane on the cloud");
        var stormShot = (Bullet)shoot.Invoke(g, new object[] { Defs.SmallShot, eyeAt + new V2(60f, 30f), new V2(-10f, 0f), 0f, 3f, 10f, 0, false, 0f });
        play(1f, f => new PlayerInput { AimAt = cursor });
        float swirled = Math.Abs(MathX.Fmod((caught.Pos - c.Pos).Angle - ang0 + MathX.Pi, MathX.Tau) - MathX.Pi), hurt = h0 - caught.Hp, healed = ally.Hp - a0;
        Console.WriteLine("  nimbus storm: in 1 s an enemy swung {0:0.00} rad round it and took {1:0} (wet {2}), the ally in the eye healed {3:0}", swirled, hurt, caught.WetT > 0f, healed);
        Check(swirled > 0.4f && caught.WetT > 0f && hurt > Game.NimbusStormDps * me.Stats.DmgMult * 0.8f, "it drags enemies round, hurts them about 20 a second and soaks them");
        Check(!g.Bullets.ContainsKey(stormShot.Id), "enemy shots that enter it are torn apart");
        Check(healed > Game.NimbusEyeHeal * 0.8f, "allies in its calm eye heal " + (int)Game.NimbusEyeHeal + " a second");
        int fired = me.Run.ShotsFired;
        volley.Invoke(g, new object[] { me, 0f, 0 });
        Check(me.Run.ShotsFired == fired, "no strikes while it blows");
        alt.Invoke(g, new object[] { 1, 33, cursor });
        Check(me.NimbusStormT < Game.NimbusStormTime - 0.9f, "pressing Alt again doesn't restart it");
        V2 before = cloud().Pos;
        play(0.5f, f => new PlayerInput { AimAt = cursor + new V2(0f, 300f) });
        float drift = cloud().Pos.DistanceTo(before);
        Check(drift > 50f && drift < 600f * Game.NimbusStormDrift * 0.5f + 10f, "it drifts after your cursor at half speed (" + drift.ToString("0") + " px in 0.5 s)");
        int left = 0;
        while (me.NimbusStormT > 0f && left++ < 300)
            play(1f / 60f, f => new PlayerInput { AimAt = cursor });
        Check(left > 100 && left < 200 && g.Effects.Any(e => e.Kind == FxKind.Ring), "after 4 s it blows out in a burst");
        alt.Invoke(g, new object[] { 1, 33, cursor });
        Check(me.NimbusStormT <= 0f, "and waits out its cooldown");
        allyAt = new V2(300f, 100f);
        reset();
        host.Leave(""); client.Leave("");
    }
}
