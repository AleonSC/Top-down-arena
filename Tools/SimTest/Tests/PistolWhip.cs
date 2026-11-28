using System.Linq;
using System;
using System.Collections.Generic;
using Arena;

// The Revolver's Pistol Whip and Fan the Hammer (PistolWhip.cs).
static partial class Program
{
    /// Alt is the Pistol Whip (stuns the pack in front, cuts small shots, misses what's behind, then a cooldown; seen on the other
    /// screen, and from a client's key). A click still fires the Gunslinger shot; holding Fire loads Fan the Hammer one round
    /// at a time (seen on the other screen) and letting go fans them (harder on stunned enemies, then a reload, shorter after a
    /// short fan); the reload stops a new load, and the parry drops one.
    static void PistolWhipTest(float dt)
    {
        var flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
        var spawn = typeof(Game).GetMethod("SpawnEnemyAt", flags);
        var shoot = typeof(Game).GetMethod("SpawnBullet", flags);
        var bonus = typeof(Game).GetMethod("FanStunBonus", flags);
        int port = nextPort++;
        var host = HostAs(new Session { AutoStart = 2, StartWave = 3 }, port, false, "Medic", Role.Healer, 0, 0, Kit.Soldier);
        var client = JoinAs(port, false, "Friend", Role.Healer, 0, 0, Kit.Soldier);
        var s = new[] { host, client };
        WaitForGame(host, client, dt);
        var g = host.Game;
        g.Bot = client.Game.Bot = false;
        Run(s, dt, 6, () => g.State == MatchState.Fighting);
        g.DevSetGod(1, true); g.DevSetGod(2, true);
        var me = g.Players[1];
        var friend = g.Players[2];
        me.Weapon = friend.Weapon = Defs.WeaponOf(WeaponId.Revolver);
        client.Game.Players[1].Weapon = client.Game.Players[2].Weapon = Defs.WeaponOf(WeaponId.Revolver);
        var queue = (List<EnemyType>)typeof(Game).GetField("spawnQueue", flags).GetValue(g);
        V2 from = new V2(400f, 450f), farAway = new V2(900f, 200f);
        Func<V2, Enemy> Dummy = at =>
        {
            var d = (Enemy)spawn.Invoke(g, new object[] { EnemyType.Grunt, at, 0f, 0, false });
            d.MaxHp = d.Hp = 1e6f; d.Speed = 0f; d.FireT = 99f; d.SpawnT = 0f;
            return d;
        };
        Func<byte, V2, Bullet> Shot = (kind, at) => (Bullet)shoot.Invoke(g, new object[] { kind, at, V2.Zero, 0f, 5f, 10f, -1, false, 0f });
        var mine = new HashSet<int>();
        int fired = 0, fanned = 0;
        // Step: Fire is down on the frames `fire` says; `parry` holds it over [p0, p1); `alt` presses Alt at frame 0 (clientAlt: the client's).
        Action<float, Func<int, bool>, int, int, bool, bool> Step = (secs, fire, p0, p1, alt, clientAlt) =>
        {
            for (int f = 0; f < secs / dt; f++)
            {
                me.Pos = from; friend.Pos = client.Game.Players[2].Pos = farAway; queue.Clear();
                bool held = fire != null && fire(f);
                foreach (var x in s) { x.Poll(); x.Game.FixedStep(dt, x == host ? new PlayerInput { AimAt = from + new V2(300f, 0f), Fire = held, Parry = f >= p0 && f < p1, WeaponAction = alt && f < 3 }
                    : new PlayerInput { AimAt = farAway + new V2(300f, 0f), WeaponAction = clientAlt && f < 3 }); x.Game.Update(dt); }
                foreach (var b in g.Bullets.Values) if (b.Owner == 1 && mine.Add(b.Id)) { fired++; if (b.FanRound) fanned++; }
            }
        };
        Func<float, Func<int, bool>> Hold = secs => f => f < secs / dt;
        var cme = client.Game.Players[1];
        queue.Clear(); g.Enemies.Clear(); g.Bullets.Clear();
        Step(0.2f, null, 0, 0, false, false);

        // the whip
        var front = Dummy(from + new V2(90f, 0f));
        var up = Dummy(from + new V2(100f, -18f));
        var down = Dummy(from + new V2(100f, 18f));
        var behind = Dummy(from + new V2(-110f, 0f));
        var small = Shot(Defs.SmallShot, from + new V2(90f, -40f));
        var back = Shot(Defs.SmallShot, from + new V2(-90f, 10f));
        fired = 0;
        Step(0.15f, null, 0, 0, true, false);
        Console.WriteLine("  whip: hit {0:0} / {1:0} / {2:0}, stunned {3:0.00} s; fired {4}", front.MaxHp - front.Hp, up.MaxHp - up.Hp, down.MaxHp - down.Hp, front.StunT, fired);
        Check(front.Hp < front.MaxHp && up.Hp < up.MaxHp && down.Hp < down.MaxHp && fired == 0, "Alt whips the whole pack in front, without firing");
        Check(front.StunT > 0.5f && up.StunT > 0.5f && down.StunT > 0.5f, "the whip stuns every enemy it hits");
        Check(behind.Hp == behind.MaxHp && behind.StunT <= 0f, "it misses what's behind you");
        Check(!g.Bullets.ContainsKey(small.Id) && g.Bullets.ContainsKey(back.Id), "it cuts a small shot in front, not one behind");
        Check(client.Game.Effects.Any(fx => fx.Kind == FxKind.PistolWhip && (int)fx.Radius == 1), "the other screen sees the whip");
        int swings = me.SwingCount;
        Step(0.4f, null, 0, 0, true, false);
        Check(me.SwingCount == swings && me.RevWhipCd > 0f && cme.RevWhipCd > 0f, "then it cools down (Alt again does nothing; the other screen sees the cooldown)");

        // a click: the Gunslinger shot, no load
        me.RevCocked = true; fired = fanned = 0;
        Step(0.3f, Hold(0.05f), 0, 0, false, false);
        Check(fired == 1 && fanned == 0 && me.RevCharge == 0, "a click still fires one Gunslinger shot (" + fired + " fired)");

        // hold: Fan the Hammer loads one round at a time, letting go fans them
        float hpWas = front.Hp;
        fired = fanned = 0;
        Step(0.45f, f => true, 0, 0, false, false);
        Console.WriteLine("  fan: {0} rounds loaded after 0.45 s (the other screen: {1})", me.RevCharge, cme.RevCharge);
        Check(me.RevStep == Game.RevCharge && me.RevCharge >= 2 && me.RevCharge < Game.RevFanRounds && cme.RevCharge >= 1, "holding Fire loads Fan the Hammer one round at a time (the other screen sees it): " + me.RevCharge);
        Step(0.6f, f => true, 0, 0, false, false);
        Check(me.RevCharge == Game.RevFanRounds && fanned == 0, "it stops at " + Game.RevFanRounds + " rounds, and nothing fans while you hold");
        Step(0.6f, null, 0, 0, false, false);
        Console.WriteLine("  fan: let go, {0} rounds fanned; the stunned grunt took {1:0}", fanned, hpWas - front.Hp);
        Check(fanned == Game.RevFanRounds, "letting go fans every loaded round (" + fanned + ")");
        Check(front.Hp < hpWas, "the fan hits the stunned pack");
        var stunned = new Enemy { StunT = 1f }; var free = new Enemy();
        var round = new Bullet { FanRound = true };
        Check((float)bonus.Invoke(g, new object[] { round, stunned }) == Game.RevFanStunMult && (float)bonus.Invoke(g, new object[] { round, free }) == 1f
            && (float)bonus.Invoke(g, new object[] { new Bullet(), stunned }) == 1f, "fan rounds hit stunned enemies 25% harder (only fan rounds)");
        float fullReload = me.RevFanReload;
        Check(fullReload > 0f && cme.RevFanReload > 0f, "then the hammer reloads (seen on the other screen)");

        // while it reloads, holding loads nothing
        fanned = 0;
        Step(0.3f, f => true, 0, 0, false, false);
        Check(me.RevCharge == 0, "holding while the fan reloads loads nothing");
        Step(0.3f, null, 0, 0, false, false);
        Step(1.5f, null, 0, 0, false, false);

        // a short load: two rounds, a shorter reload
        fanned = 0;
        Step(0.36f, Hold(0.34f), 0, 0, false, false);
        Step(0.4f, null, 0, 0, false, false);
        Check(fanned == 2 && me.RevFanReload > 0f && me.RevFanReload < fullReload - 0.3f, "a short hold fans the rounds loaded (" + fanned + "), with a shorter reload");
        Step(1.5f, null, 0, 0, false, false);

        // the parry drops a load
        fanned = 0;
        Step(0.8f, Hold(0.7f), 30, 50, false, false);
        Step(0.5f, null, 0, 0, false, false);
        Check(fanned == 0 && me.RevCharge == 0, "raising the parry drops the load (" + fanned + " fanned)");

        // from the client's key
        swings = friend.SwingCount;
        Step(0.4f, null, 0, 0, false, true);
        Check(friend.SwingCount > swings && friend.RevWhipCd > 0f, "a client's Alt whips too");

        // not with another weapon
        me.Weapon = Defs.WeaponOf(WeaponId.MendersBow);
        me.RevWhipCd = 0f;
        g.Enemies.Clear(); Step(0.5f, null, 0, 0, false, false);
        var bowDummy = Dummy(from + new V2(90f, 0f));
        int whips = g.Effects.Count(fx => fx.Kind == FxKind.PistolWhip);
        Step(0.3f, null, 0, 0, true, false);
        Check(g.Effects.Count(fx => fx.Kind == FxKind.PistolWhip) <= whips && g.Bullets.Values.Any(b => b.Kind == Defs.ScatterArrow) | bowDummy.Hp < bowDummy.MaxHp,
            "the Mender's Bow's Alt isn't the Revolver's (it's Scatter)");
        host.Leave(""); client.Leave("");
    }
}
