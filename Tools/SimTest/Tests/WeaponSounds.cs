using System.Linq;
using System;
using Arena;

// Weapon sounds for weapons that fire no bullets: the Air Cannon's blast, and Chain Light's links and blasts.
static partial class Program
{
    static void WeaponSoundsTest(float dt)
    {
        var flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
        var volley = typeof(Game).GetMethod("FireVolley", flags);
        var spawn = typeof(Game).GetMethod("SpawnEnemyAt", flags);

        // The Air Cannon: its own blast sound, and not the shared shockwave sweep.
        var host = HostAs(new Session { AutoStart = 1 }, nextPort++, false, "Solo", Role.Healer, 0, 0, Kit.Soldier);
        var g = host.Game;
        host.StartMatch();
        var me = g.Players[1];
        g.DevSetGod(1, true);
        Check(me.Weapon.Id == WeaponId.AirCannon, "the Soldier Healer's first weapon is the Air Cannon");
        g.Enemies.Clear(); g.Bullets.Clear();
        me.Pos = new V2(200f, 450f);
        var e1 = (Enemy)spawn.Invoke(g, new object[] { EnemyType.Grunt, new V2(320f, 450f), 0f, 0, false });
        e1.SpawnT = 0f; e1.Hp = e1.MaxHp = 1e5f;
        g.Sounds.Clear();
        volley.Invoke(g, new object[] { me, 0f, 0 });
        int blasts = g.Sounds.Count(s => s.Sfx == Sfx.ShotRepulse), sweeps = g.Sounds.Count(s => s.Sfx == Sfx.Shockwave);
        Console.WriteLine("  air cannon: {0} blast sound(s), {1} shockwave sound(s)", blasts, sweeps);
        Check(blasts == 1 && sweeps == 0, "an Air Cannon shot plays its own blast sound once");

        // Chain Light: one sound a link as it joins, however many hits follow, and one a link as it goes off (the last its own).
        var host2 = HostAs(new Session { AutoStart = 1 }, nextPort++, false, "Solo", Role.Healer, 1, 0, Kit.Elementalist);
        var g2 = host2.Game;
        host2.StartMatch();
        var cl = g2.Players[1];
        g2.DevSetGod(1, true);
        Check(cl.Weapon.Id == WeaponId.ChainLight, "the Elementalist Healer's second weapon is Chain Light");
        g2.Enemies.Clear(); g2.Bullets.Clear();
        cl.Pos = new V2(200f, 450f);
        for (int k = 0; k < 4; k++)
        {
            var e = (Enemy)spawn.Invoke(g2, new object[] { EnemyType.Grunt, new V2(330f + 20f * k, 440f + 14f * k), 0f, 0, false });
            e.SpawnT = 0f; e.Hp = e.MaxHp = 1e5f;
        }
        g2.Sounds.Clear();
        Action<float, bool> hold = (secs, fire) => { for (int f = 0; f < secs / dt; f++) { foreach (var e in g2.Enemies.Values) e.FrozenT = 1f; cl.Pos = new V2(200f, 450f); host2.Poll(); g2.FixedStep(dt, new PlayerInput { Fire = fire, AimAt = new V2(330f, 440f) }); } };
        Func<Sfx, int> heard = x => g2.Sounds.Count(s => s.Sfx == x);
        hold(2f, true);
        int links = heard(Sfx.LiveChainLink), thrown = heard(Sfx.LiveChainThrow), hums = heard(Sfx.LiveChainBurn);
        hold(0.8f, false);
        Console.WriteLine("  chain light: {0} thrown, {1} links, {2} hums over 2 s, then {3} + {4} going off", thrown, links, hums, heard(Sfx.LiveChainBlast), heard(Sfx.LiveChainEnd));
        Check(thrown == 1 && links == 4 && hums >= 3 && hums <= 5, "Chain Light sounds once as it's thrown, once a link, and hums while it burns");
        Check(heard(Sfx.LiveChainRun) == 1 && heard(Sfx.LiveChainBlast) == 3 && heard(Sfx.LiveChainEnd) == 1, "let go, it runs once and each link sounds as it goes off, the last its own");

        // With nobody in reach it's thrown, and that's all.
        g2.Enemies.Clear();
        g2.Sounds.Clear();
        hold(1f, true); hold(0.5f, false);
        Check(heard(Sfx.LiveChainThrow) == 1 && heard(Sfx.LiveChainLink) + heard(Sfx.LiveChainBurn) + heard(Sfx.LiveChainRun) == 0, "with nobody in reach it's only thrown out");
    }
}
