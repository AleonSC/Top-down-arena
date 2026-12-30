using System.Linq;
using System;
using System.Collections.Generic;
using Arena;

// The Tank Soldier's fourth weapon, the Grenade Launcher (GrenadeLauncher.cs).
static partial class Program
{
    /// Fire skips a grenade along the floor to the cursor: it goes off at three touches, the last does the most and throws light enemies up (a
    /// heavy only takes the damage); six to a drum, then a reload. Alt, Danger Close: six straight up, down round the cursor, the last the
    /// biggest; no rounds from the drum, ready again after RainCd. The other screen sees both. The Smoke Bomb gadget's cloud still jams.
    static void GrenadeLauncherTest(float dt)
    {
        var flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
        var spawn = typeof(Game).GetMethod("SpawnEnemyAt", flags);
        int port = nextPort++;
        var host = HostAs(new Session { AutoStart = 2, StartWave = 3 }, port, false, "Grenadier", Role.Tank, 3, 0, Kit.Soldier);
        var client = JoinAs(port, false, "Friend", Role.Dps, 0, 0, Kit.Soldier);
        var s = new[] { host, client };
        WaitForGame(host, client, dt);
        var g = host.Game;
        g.Bot = client.Game.Bot = false;
        Run(s, dt, 6, () => g.State == MatchState.Fighting);
        var me = g.Players[1];
        g.DevSetGod(1, true); g.DevSetGod(2, true);
        Check(me.Weapon.Id == WeaponId.GrenadeLauncher && Defs.WeaponCount(Role.Tank, Kit.Soldier) == 4, "the Tank Soldier's fourth key is the Grenade Launcher (" + me.Weapon.Id + ")");
        var queue = (List<EnemyType>)typeof(Game).GetField("spawnQueue", flags).GetValue(g);
        var squads = (List<SquadDef>)typeof(Game).GetField("squadQueue", flags).GetValue(g);  // (the wave's squads stay out too: only the dummies shoot)
        V2 from = new V2(400f, 450f);
        Func<EnemyType, V2, Enemy> Dummy = (type, at) =>
        {
            var d = (Enemy)spawn.Invoke(g, new object[] { type, at, 0f, 0, false });
            d.MaxHp = d.Hp = 1e6f; d.Speed = 0f; d.FireT = 99f; d.SpawnT = 0f;
            return d;
        };
        int enemyShots = 0;
        Enemy watched = null;  // (only this enemy's shots are counted, when set)
        Action<float, V2, bool, bool> Step = (secs, cursor, fire, alt) =>
        {
            for (int f = 0; f < secs / dt; f++)
            {
                me.Pos = from; queue.Clear(); squads.Clear();
                foreach (var x in s) { x.Poll(); x.Game.FixedStep(dt, x == host ? new PlayerInput { AimAt = cursor, Fire = fire, WeaponAction = alt && f < 3 } : new PlayerInput()); }
                enemyShots += g.Bullets.Values.Count(b => b.Owner == 0 && b.Life0 - b.Life < dt * 1.5f && (watched == null || b.Pos.DistanceTo(watched.Pos) < watched.Radius + 30f));
            }
        };
        queue.Clear(); squads.Clear(); g.Enemies.Clear(); g.Bullets.Clear();
        Action hold = () => Dummy(EnemyType.Grunt, new V2(1500f, 820f));  // (a quiet one far off holds the wave open: the queues stay empty, so nothing else comes in)
        hold();

        // Fire: a grenade skips to the cursor; each touch hurts who's there, not who's between two of them or beside the line
        float reach = 300f - Game.GlMuzzle;  // (from the muzzle to the cursor)
        Func<int, V2> Touch = i => from + new V2(Game.GlMuzzle + reach * Game.GlSkipAt[i], 0f);
        var foes = new[] { Dummy(EnemyType.Grunt, Touch(0)), Dummy(EnemyType.Grunt, Touch(1)), Dummy(EnemyType.Grunt, Touch(2)) };
        var beside = Dummy(EnemyType.Grunt, Touch(1) + new V2(0f, 120f));
        V2 cursor0 = from + new V2(300f, 0f);
        Step(dt * 2f, cursor0, true, false);
        Check(me.GlUsed == 1 && g.Bullets.Values.Count(b => b.Owner == 1 && Game.GlSkips(b)) == 1, "a click skips one grenade (used " + me.GlUsed + ")");
        Check(foes.All(e => e.Hp >= e.MaxHp), "nothing is hurt before it touches the floor");
        float whole = Game.GlSkipTime(reach);
        Step(whole * Game.GlSkipWhen[0] + 0.03f, cursor0, false, false);
        Check(client.Game.Bullets.Values.Any(b => b.Owner == 1 && Game.GlSkips(b)), "the other screen can tell it's a skipping one");
        Check(foes[0].Hp < foes[0].MaxHp && foes[1].Hp >= foes[1].MaxHp && foes[2].Hp >= foes[2].MaxHp, "the first touch hurts only the first");
        Step(whole * (Game.GlSkipWhen[1] - Game.GlSkipWhen[0]), cursor0, false, false);
        Check(foes[1].Hp < foes[1].MaxHp && foes[2].Hp >= foes[2].MaxHp, "the second touch the second");
        bool up = false;
        for (int i = 0; i < 20; i++) { Step(dt * 2f, cursor0, false, false); up |= Game.Airborne(foes[2]); }
        var loss = foes.Select(e => e.MaxHp - e.Hp).ToArray();
        Check(loss[2] > 35f && loss[0] > 20f && loss[0] < loss[2] && loss[1] > 20f && beside.Hp >= beside.MaxHp, "the last does more than the first (the second is on its rim too), and nothing beside the line is hurt (" + string.Join(", ", loss.Select(l => l.ToString("0"))) + ")");
        Check(up && foes[2].Pos.X > Touch(2).X, "the last throws it up and on");
        g.Enemies.Clear(); hold();
        var heavy = Dummy(FirstEnemy(d => d.Mini), Touch(2));

        Step(dt * 2f, cursor0, true, false);
        up = false;
        for (int i = 0; i < 30; i++) { Step(dt * 2f, cursor0, false, false); up |= Game.Airborne(heavy); }
        Check(heavy.Hp < heavy.MaxHp && !up, "a mini-boss is hurt but stays down");

        // one enemy under all three touches takes only the best of them
        g.Enemies.Clear(); hold(); Step(1f, cursor0, false, false);
        var close = Dummy(FirstEnemy(d => d.IsBoss), from + new V2(Game.GlSkipMin, 0f));
        Step(dt * 2f, close.Pos, true, false);
        Step(0.8f, close.Pos, false, false);
        Check(close.MaxHp - close.Hp > 35f && close.MaxHp - close.Hp < me.Weapon.Damage * 1.3f, "up close one enemy takes only the best touch (" + (close.MaxHp - close.Hp).ToString("0") + ")");

        // closer than GlSkipMin it still goes GlSkipMin
        g.Enemies.Clear(); g.Bullets.Clear(); hold(); Step(1f, cursor0, false, false);
        Step(dt * 2f, from + new V2(50f, 0f), true, false);
        var near = g.Bullets.Values.First(b => b.Owner == 1 && b.Kind == Defs.GrenadeShot);
        Check(Math.Abs(near.Vel.Length * near.Life0 - (Game.GlSkipMin - Game.GlMuzzle)) < 2f, "at least GlSkipMin px (" + (near.Vel.Length * near.Life0).ToString("0") + ")");
        Step(1f, cursor0, false, false);
        me.GlUsed = 0;

        // six to a drum, then the reload, and nothing fires meanwhile
        g.Enemies.Clear(); g.Bullets.Clear();
        hold();
        Step(Game.GlGap * 5f + 0.4f, from + new V2(250f, 0f), true, false);
        Check(me.GlUsed == Game.GlDrum && me.GlReload > 0f, "the drum empties after six and reloads (used " + me.GlUsed + ", reload " + me.GlReload.ToString("0.00") + ")");
        Check(client.Game.Players[1].GlReload > 0f && client.Game.Players[1].GlUsed == me.GlUsed, "the other screen sees the reload");
        int shot = me.GlShot;
        Step(Math.Max(dt, me.GlReload - 0.15f), from + new V2(250f, 0f), true, false);
        Check(me.GlShot == shot, "nothing fires while it reloads");
        Step(0.5f, from + new V2(250f, 0f), false, false);
        Check(me.GlUsed == 0 && me.GlReload <= 0f, "it comes back full");

        // Alt: Danger Close. All six go up, then come down round the cursor, the last the biggest
        g.Bullets.Clear(); g.Zones.Clear(); g.Enemies.Clear(); hold();
        V2 spot = from + new V2(260f, 0f);
        var pack = new[] { new V2(0f, 0f), new V2(-50f, -36f), new V2(24f, 48f), new V2(50f, 0f) }.Select(o => Dummy(EnemyType.Grunt, spot + o)).ToList();
        var far = Dummy(EnemyType.Grunt, spot + new V2(0f, 230f));
        Step(dt * 4f, spot, false, true);
        var rain = g.Zones.Values.FirstOrDefault(z => z.Kind == ZoneKind.DangerClose);
        Check(rain != null && rain.Pos.DistanceTo(spot) < 1f && me.GlRainCd > Game.RainCd - 0.5f, "Alt calls it at the cursor");
        Check(me.GlUsed == 0, "it takes nothing from the drum");
        shot = me.GlShot;
        Step(0.6f, spot, true, false);
        Check(me.GlShot == shot, "the gun is busy while they go up");
        Check(client.Game.Zones.Values.Any(z => z.Kind == ZoneKind.DangerClose) && client.Game.Players[1].GlRainCd > 0f, "the other screen sees it, and its cooldown");
        Step(Game.RainLand - 0.6f - dt * 8f, spot, false, false);
        Check(pack.All(e => e.Hp >= e.MaxHp), "nothing is hurt until they land");
        bool thrown = false;
        for (int i = 0; i < 60; i++) { Step(dt * 2f, spot, false, false); thrown |= Game.Airborne(pack[0]); }
        Check(pack.All(e => e.MaxHp - e.Hp > 30f) && far.Hp >= far.MaxHp, "they hurt all under them and nobody farther off (" + string.Join(", ", pack.Select(e => (e.MaxHp - e.Hp).ToString("0"))) + ")");
        Check(thrown && !g.Zones.Values.Any(z => z.Kind == ZoneKind.DangerClose), "the last throws them up, and it's over");
        Step(dt * 4f, spot, false, true);
        Check(!g.Zones.Values.Any(z => z.Kind == ZoneKind.DangerClose), "it can't be called again yet");
        Step(Math.Max(dt, me.GlRainCd + 0.1f), spot, false, false);
        Step(dt * 4f, spot, false, true);
        Check(g.Zones.Values.Any(z => z.Kind == ZoneKind.DangerClose), "after RainCd it can");
        g.Zones.Clear(); g.Enemies.Clear(); hold();

        // the Smoke Bomb gadget's cloud (Gadgets.cs), opened here by hand
        Action<V2, float> Smoke = (at, secs) =>
        {
            var z = g.AddZone(ZoneKind.SmokeShell, me, at, Game.GlSmokeRadius, Game.GlSmokeLand(200f) + secs);
            z.GuardFrac = 200f;
        };

        // a regular enemy shoots until a cloud opens on it; then it's jammed and slowed. A mini-boss is only slowed.
        var miniType = FirstEnemy(d => d.Mini);
        var shooter = Dummy(EnemyType.Grunt, from + new V2(250f, 0f));
        var mini = Dummy(miniType, from + new V2(270f, 50f));
        shooter.FireT = 0.1f;
        enemyShots = 0;
        watched = shooter;
        Step(1.2f, from + new V2(600f, -300f), false, false);
        Check(enemyShots > 0, "the grunt shoots while no cloud is on it (" + enemyShots + ")");
        mini.Pos = shooter.Pos + new V2(20f, 50f);  // (it wandered while the grunt shot)
        Smoke(shooter.Pos, 6f);
        Step(1.5f, from, false, false);
        Check(client.Game.Zones.Values.Any(z => z.Kind == ZoneKind.SmokeShell), "the other screen has the cloud");
        enemyShots = 0;
        Step(1.5f, from, false, false);
        Check(shooter.SmokeT > 0f && enemyShots == 0, "in the cloud the grunt is jammed: no shots (" + enemyShots + ")");
        Check(shooter.WadeT > 0f && Math.Abs(shooter.WadeMult - (1f - Game.GlSmokeSlow)) < 0.01f, "and slowed 45% (" + shooter.WadeMult.ToString("0.00") + ")");
        Check(mini.SmokeT <= 0f && mini.WadeT > 0f && Math.Abs(mini.WadeMult - (1f - Game.GlSmokeBossSlow)) < 0.01f, "a mini-boss in it is only slowed 30% (" + mini.WadeMult.ToString("0.00") + ")");
        Check(client.Game.InGlSmoke(client.Game.Enemies[shooter.Id]) && !client.Game.InGlSmoke(client.Game.Enemies[mini.Id]), "the other screen can tell who's jammed");

        // the cloud ends
        Step(4.5f, from, false, false);
        Check(!g.Zones.Values.Any(z => z.Kind == ZoneKind.SmokeShell), "the cloud is gone after its 6 s");
        enemyShots = 0;
        shooter.FireT = 0.1f;
        Step(1.2f, from, false, false);
        Check(enemyShots > 0, "out of the smoke the grunt shoots again");
        // put away and back: ready again
        me.GlUsed = 3;
        me.Weapon = Defs.Weapon(Role.Tank, Kit.Soldier, 0);
        Step(dt * 2f, from, false, false);
        me.Weapon = Defs.Weapon(Role.Tank, Kit.Soldier, 3);
        Check(me.GlUsed == 0, "put away, it comes back with a full drum");
    }
}
