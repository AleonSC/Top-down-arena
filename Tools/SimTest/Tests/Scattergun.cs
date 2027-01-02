using System.Linq;
using System;
using System.Collections.Generic;
using Arena;

// The Scattergun's Slamfire and Skeet (Core/Scattergun.cs).
static partial class Program
{
    /// Held, five blasts come sooner and sooner, the sixth has twice the pellets and throws light enemies back (never a heavy one), then it reloads; letting go
    /// slows the pace a step at a time, putting it away starts over. Skeet: nothing until the grenade is shot, then everyone under it, and the gun waits for it.
    static void SlamfireTest(float dt)
    {
        var bf = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
        var spawn = typeof(Game).GetMethod("SpawnEnemyAt", bf);
        int port = nextPort++;
        var host = HostAs(new Session { AutoStart = 2, StartWave = 3 }, port, false, "Tank", Role.Tank, 0, 0, Kit.Soldier);
        var client = JoinAs(port, false, "Friend", Role.Dps, 0, 0, Kit.Soldier);
        var s = new[] { host, client };
        WaitForGame(host, client, dt);
        var g = host.Game;
        g.Bot = client.Game.Bot = false;
        Run(s, dt, 6, () => g.State == MatchState.Fighting);
        var me = g.Players[1];
        g.DevSetGod(1, true); g.DevSetGod(2, true);
        var queue = (List<EnemyType>)typeof(Game).GetField("spawnQueue", bf).GetValue(g);
        V2 from = new V2(400f, 450f), aimAt = new V2(700f, 450f);
        Func<EnemyType, V2, Enemy> Foe = (type, at) => { var d = (Enemy)spawn.Invoke(g, new object[] { type, at, 0f, 0, false }); d.MaxHp = d.Hp = 1e6f; d.Speed = 0f; d.FireT = d.T2 = 99f; d.SpawnT = 0f; return d; };  // (T2: a Riot Captain's own moves, its charge too)
        bool fire = false, parry = false, alt = false;
        float clock = 0f;
        int seq = me.ScatSeq, shots = 0, skeets = 0;
        var blasts = new List<int>(); var when = new List<float>(); var pellets = new List<int>();
        var seen = new HashSet<int>(); var skeetSeen = new HashSet<Effect>();
        Action<float> Step = secs =>
        {
            for (int f = 0; f < Math.Round(secs / dt); f++)
            {
                clock += dt; me.Pos = from; queue.Clear(); ClearSquads(g);
                foreach (var e in g.Enemies.Values) e.FireT = 99f;
                foreach (var x in s) { x.Poll(); x.Game.FixedStep(dt, x == host ? new PlayerInput { AimAt = aimAt, Fire = fire, Parry = parry, WeaponAction = alt } : new PlayerInput()); }
                foreach (var fx in client.Game.Effects) if (fx.Kind == FxKind.Skeet && skeetSeen.Add(fx)) skeets++;
                shots = g.Bullets.Values.Count(b => b.Kind == Defs.TankShot && b.Owner == 1 && seen.Add(b.Id));
                if (me.ScatSeq != seq) { seq = me.ScatSeq; blasts.Add(me.ScatBlast); when.Add(clock); pellets.Add(shots); }
            }
        };
        Action Fresh = () =>
        {
            fire = parry = alt = false; Step(0.7f); g.Enemies.Clear(); g.Bullets.Clear(); me.FireCd = 0f; me.ScatStep = 0; me.ScatShells = Game.ScatShellMax;
            Foe(EnemyType.Brute, new V2(1300f, 200f));  // (a wave with nobody left clears the bullets)
            blasts.Clear(); when.Clear(); pellets.Clear();
        };

        // The pace, with nobody in the way.
        Fresh();
        fire = true; Step(3.2f); fire = false;
        Check(blasts.Take(7).SequenceEqual(new[] { 1, 2, 3, 4, 5, 6, 1 }), "held, the blasts count up to the sixth and start again (" + string.Join(",", blasts) + ")");
        var gaps = when.Skip(1).Zip(when, (b, a) => b - a).ToList();
        Check(gaps[0] > gaps[1] && gaps[1] > gaps[2] && gaps[2] > gaps[3], "each comes sooner than the last (" + string.Join(" ", gaps.Select(x => x.ToString("0.00"))) + ")");
        Check(Math.Abs(gaps[5] - Game.ScatGap[5]) < 0.05f, "the reload after the sixth takes " + gaps[5].ToString("0.00") + " s");
        Check(pellets.Take(6).SequenceEqual(new[] { 5, 5, 5, 5, 5, 11 }), "five pellets each, the sixth eleven (" + string.Join(",", pellets) + ")");
        Check(client.Game.Players[1].ScatSeq == me.ScatSeq && client.Game.Players[1].ScatBlast == me.ScatBlast, "the other screen counts them too");

        // Letting go slows it down again, one step at a time: no quick restart after a pause.
        Fresh();
        fire = true; while (blasts.Count < 5) Step(dt);
        fire = false; Step(Game.ScatCool * 2f + 0.1f);
        Check(me.ScatStep == 3, "a pause costs a step every " + Game.ScatCool + " s (" + me.ScatStep + ")");
        Step(1.6f);
        Check(me.ScatStep == 0, "and a long one all of them");
        fire = true; while (blasts.Count < 7) Step(dt);
        me.Weapon = Defs.Weapon(Role.Tank, Kit.Soldier, 1); fire = false; Step(0.1f);
        Check(me.ScatStep == 0 && me.ScatBlast == 0, "putting it away starts it over");
        me.Weapon = Defs.Weapon(Role.Tank, Kit.Soldier, 0);
        Fresh();
        fire = parry = true; Step(0.1f);
        Check(blasts.Count == 0, "no blast while you parry");

        // The sixth throws a grunt back and stuns it, hurts a heavy one where it stands, and hits hardest close in.
        Fresh();
        var grunt = Foe(EnemyType.Grunt, new V2(from.X + 170f, from.Y - 18f)); var heavy = Foe(EnemyType.Thunderhead, new V2(from.X + 200f, from.Y + 24f));  // (a heavy with no shield to stop the blast)
        fire = true; while (blasts.Count < 5) Step(dt);
        Step(0.36f);
        V2 g0 = grunt.Pos, h0 = heavy.Pos; float hp = heavy.Hp;
        Check(g0.DistanceTo(new V2(from.X + 170f, from.Y - 18f)) < 4f, "the first five don't move a grunt out here");
        while (blasts.Count < 6) Step(dt);
        fire = false; Step(0.6f);
        float went = grunt.Pos.DistanceTo(g0);
        Check(went > 40f && went < 110f && grunt.Pos.X > g0.X, "the sixth throws it back (" + went.ToString("0") + " px)");
        Check(grunt.StunT > 0f, "and stuns it");
        Check(heavy.Hp < hp && heavy.Pos.DistanceTo(h0) < 2f && heavy.StunT <= 0f, "a heavy one is only hurt");
        Func<float, float> Dealt = dist =>
        {
            Fresh();
            var d = Foe(EnemyType.Brute, new V2(from.X + dist, from.Y));
            fire = true; while (blasts.Count < 2) Step(dt); fire = false; Step(0.4f);
            return d.MaxHp - d.Hp;
        };
        float near = Dealt(90f), away = Dealt(190f);
        Check(away > 20f && near > away * 1.9f, "close in it does double (" + near.ToString("0") + " against " + away.ToString("0") + ")");
        Fresh();
        grunt = Foe(EnemyType.Grunt, new V2(from.X + 70f, from.Y)); g0 = grunt.Pos;
        fire = true; while (blasts.Count < 5) Step(dt); fire = false; Step(0.3f);
        Check(grunt.Pos.DistanceTo(g0) > 20f && grunt.Pos.DistanceTo(g0) < 130f, "five blasts up close push it along, not across the room (" + grunt.Pos.DistanceTo(g0).ToString("0") + " px)");

        // Skeet.
        Fresh();
        aimAt = from + new V2(220f, 0f);
        var under = Foe(EnemyType.Grunt, aimAt + new V2(70f, 60f)); var boss = Foe(EnemyType.RiotCaptain, aimAt + new V2(-60f, 40f)); var outside = Foe(EnemyType.Grunt, aimAt + new V2(0f, 210f));
        skeets = 0;
        fire = alt = true; Step(dt * 3f); alt = false;
        Check(g.Zones.Values.Count(z => z.Kind == ZoneKind.ShockGrenade) == 1 && me.ScatShells == Game.ScatShellMax - 1, "Alt tosses one grenade up");
        blasts.Clear();
        Step(Game.ScatFlight - 0.1f);
        Check(under.Hp == under.MaxHp && skeets == 0, "nothing happens until it's shot");
        Check(blasts.Count == 0, "and the gun waits for it, Fire held or not");
        Step(0.14f);
        Check(Math.Abs(under.MaxHp - under.Hp - Game.ScatShockDamage) < 1f && Math.Abs(boss.MaxHp - boss.Hp - Game.ScatShockDamage) < 1f, "the lightning takes " + (under.MaxHp - under.Hp).ToString("0") + " off everyone under it");
        Check(under.StunT > Game.ScatStun - 0.2f, "and stuns them");
        Check(outside.Hp == outside.MaxHp, "one outside is left alone");
        Step(0.1f);
        Check(skeets == 1, "the other screen sees the one shot (" + skeets + ")");
        Step(0.3f);
        Check(blasts.Count > 0, "then the blasts go on");
    }
}
