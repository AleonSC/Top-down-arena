using System;
using Arena;

// The Twin Blades (TwinBlades.cs): each step's damage and shove, the last three throwing enemies up (a heavy one stays put), the +1 upgrade's
// crescents, the steps forward, and how often Twin Fang cuts.
static partial class Program
{
    static void TwinBladesTest(float dt)
    {
        var flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
        var fire = typeof(Game).GetMethod("FireTwinBlades", flags);
        var spawn = typeof(Game).GetMethod("SpawnEnemyAt", flags);
        int port = nextPort++;
        var host = HostAs(new Session { AutoStart = 2, StartWave = 3 }, port, false, "Dps", Role.Dps, 0, 0, Kit.Knight);
        var client = JoinAs(port, false, "Tank", Role.Tank, 0);
        WaitForGame(host, client, dt);
        var g = host.Game;
        Run(new[] { host, client }, dt, 6, () => g.State == MatchState.Fighting);
        var me = g.Players[1];
        g.DevSetGod(1, true); g.DevSetGod(2, true);
        g.Bot = client.Game.Bot = false;
        Check(me.Weapon.Id == WeaponId.TwinBlades, "the DPS Knight's first weapon is the Twin Blades");
        V2 from = new V2(400f, 450f);
        Func<EnemyType, V2, Enemy> dummy = (type, at) => { var e = (Enemy)spawn.Invoke(g, new object[] { type, at, 0f, 0, false }); e.Hp = e.MaxHp = 1e5f; e.SpawnT = 0f; e.FireT = 99f; e.FrozenT = 99f; e.Pos = at; return e; };
        var firing = typeof(Game).GetField("firingWeapon", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        // One step: clear the field, put an enemy 50 px ahead, play the step, and see how far it was pushed.
        Func<int, EnemyType, float> push = (step, type) =>
        {
            g.Enemies.Clear(); g.Bullets.Clear();
            var at = new V2(from.X + 50f, from.Y);
            var e = dummy(type, at);
            me.Combo = step - 1; me.ComboT = step > 1 ? 1f : 0f; me.FireCd = 0f;
            me.Pos = from; me.Aim = 0f;
            firing.SetValue(g, true);  // (as FireVolley does: the weapon's own hits shove by its size)
            fire.Invoke(g, new object[] { me, 0f, 1f, 0 });
            firing.SetValue(g, false);
            for (int f = 0; f < 0.9f / dt; f++) { me.Pos = from; e.FireT = 99f; host.Poll(); g.FixedStep(dt, new PlayerInput { AimAt = new V2(900f, 450f) }); }
            return e.Pos.X - at.X;
        };
        float draw = push(1, EnemyType.Grunt), rise = push(2, EnemyType.Grunt), heavy = push(1, EnemyType.Thunderhead);
        Console.WriteLine("  twin blades push: cross draw {0:0.0}, rise and fall {1:0.0}, heavy {2:0.0}", draw, rise, heavy);
        float normal = Game.MeleeKnockBy(WeaponId.TwinBlades);
        Check(Math.Abs(draw - 2f * normal) < 4f && Math.Abs(rise - 2f * normal) < 4f, "both cuts of the Cross Draw and of Rise and Fall give a small weapon's shove (MeleeHit.cs)");
        Check(Math.Abs(heavy) < 1f, "a heavy enemy isn't shoved");

        // Each step by itself on a grunt held 50 px ahead: its damage, how long it's thrown up for, and the waves it lets go.
        Func<int, int, EnemyType, float[]> one = (step, extra, type) =>
        {
            g.Enemies.Clear(); g.Bullets.Clear();
            var at = new V2(from.X + 50f, from.Y);
            var e = dummy(type, at);
            me.Combo = step - 1; me.ComboT = step > 1 ? 1f : 0f; me.FireCd = 0f;
            me.Pos = from; me.Aim = 0f;
            firing.SetValue(g, true);
            fire.Invoke(g, new object[] { me, 0f, 1f, extra });
            firing.SetValue(g, false);
            float air = 0f, dealt = -1f; int waves = 0;
            for (int f = 0; f < 0.6f / dt; f++)
            {
                me.Pos = from; e.Pos = at; e.FireT = 99f;
                host.Poll(); g.FixedStep(dt, new PlayerInput { AimAt = new V2(900f, 450f) });
                air = Math.Max(air, e.AirMax);
                waves = Math.Max(waves, g.Bullets.Count);
                if (waves > 0 && dealt < 0f) dealt = e.MaxHp - e.Hp;  // (before a wave cuts it too)
            }
            return new[] { dealt < 0f ? e.MaxHp - e.Hp : dealt, air, waves };
        };
        var want = new[] { 24f, 36f, 25f, 16f + 16f * Game.LaunchMult, 69f };  // (the Spiral's second turn finds it in the air)
        var aloft = new[] { 0f, 0f, Game.TwinTripTime, Game.TwinSpiralTime, Game.TwinMoonfallTime };
        for (int st = 1; st <= 5; st++)
        {
            float[] a = one(st, 0, EnemyType.Grunt), b = one(st, 1, EnemyType.Grunt), c = one(st, 0, EnemyType.Thunderhead);
            string name = TwinBladesMotion.Steps[st - 1].Name;
            Console.WriteLine("  {0}: {1:0.0} damage, {2:0.0} s in the air (a heavy one {3:0.0}), {4} waves, {5} with the upgrade", name, a[0], a[1], c[1], a[2], b[2]);
            Check(Math.Abs(a[0] - want[st - 1]) < 0.6f, name + " deals " + want[st - 1]);
            Check(Math.Abs(a[1] - aloft[st - 1]) < 0.02f && c[1] == 0f, name + (aloft[st - 1] > 0f ? " throws a grunt up, a heavy one stays down" : " leaves it on the floor"));
            Check(a[2] == 0f && b[2] == (st >= 4 ? 1f : 0f), name + (st >= 4 ? ": the +1 upgrade adds a crescent" : ": no crescents"));
        }

        // The whole chain, held: every one of the last three throws it up again, and it carries you forward.
        g.Enemies.Clear(); g.Bullets.Clear();
        var foe = dummy(EnemyType.Grunt, new V2(from.X + 50f, from.Y));
        me.Combo = 0; me.ComboT = 0f; me.FireCd = 0f; me.Pos = from;
        for (int f = 0; f < 0.3f / dt; f++) { host.Poll(); g.FixedStep(dt, new PlayerInput { AimAt = new V2(1500f, 450f) }); }
        me.Pos = from;
        int ups = 0; float lastAir = 0f, x5 = 0f, hpWas = foe.Hp, best = 0f;
        for (int f = 0; f < 3f / dt; f++)
        {
            foe.Pos = me.Pos + new V2(50f, 0f); foe.FireT = 99f;
            host.Poll(); g.FixedStep(dt, new PlayerInput { Fire = f < 1.6f / dt, AimAt = new V2(1500f, 450f) });
            if (foe.AirT > lastAir + 0.05f) ups++;
            lastAir = foe.AirT;
            best = Math.Max(best, hpWas - foe.Hp);
            hpWas = foe.Hp;
            x5 = Math.Max(x5, me.Pos.X - from.X);
        }
        float fwd = 0f;
        foreach (var s in TwinBladesMotion.Steps) fwd += s.Fwd;
        Console.WriteLine("  held: thrown up {0} times, carried {1:0} px (its steps say {2:0})", ups, x5, fwd);
        Check(Math.Abs(best - 69f * Game.LaunchMult) < 0.6f, "the Moonfall lands while the Spiral still has it in the air: 25% more (" + best + ")");
        Check(ups == 3, "in a chain the Rising Spiral and the Moonfall throw up what the Low Reaper tripped");
        Check(Math.Abs(x5 - fwd) < 20f, "each step carries you as far as it says");

        // Twin Fang over an enemy: a cut every FangRehit.
        g.Enemies.Clear(); g.Bullets.Clear();
        me.Pos = from; me.FangCd = 0f;
        var hover = new V2(from.X + 150f, from.Y);
        foe = dummy(EnemyType.Thunderhead, hover);
        Action<float, bool> fly = (time, press) =>
        {
            for (int f = 0; f < time / dt; f++) { me.Pos = from; foe.Pos = hover; foe.FireT = 99f; host.Poll(); g.FixedStep(dt, new PlayerInput { WeaponAction = press && f < 2, AimAt = hover }); }
        };
        fly(1.2f, true);
        float hp0 = foe.Hp;
        fly(1f, false);
        float dps = hp0 - foe.Hp;
        Console.WriteLine("  twin fang: {0:0} damage a second to what it hovers on", dps);
        Check(me.FangOut == 2 && dps >= 114f && dps <= 126f, "Twin Fang cuts what it hovers on for 12 about ten times a second");
        host.Leave(""); client.Leave("");
    }
}
