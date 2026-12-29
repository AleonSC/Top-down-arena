using System;
using System.Collections.Generic;
using System.Linq;
using Arena;

// Enemy spacing (EnemySpacing.cs): a clump of Grunts eases apart and spreads round the player; a pack splits between players.
static partial class Program
{
    const float SpreadNeed = 18f;

    static void EnemySpacingTest(float dt)
    {
        int port = nextPort++;
        var host = HostAs(new Session { AutoStart = 2, StartWave = 3 }, port, false, "Host", Role.Dps);
        var client = JoinAs(port, false, "Friend", Role.Dps);
        var s = new[] { host, client };
        WaitForGame(host, client, dt);
        var g = host.Game;
        Run(s, dt, 30f, () => g.State == MatchState.Fighting);
        var flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
        var spawn = typeof(Game).GetMethod("SpawnEnemyAt", flags);
        var pick = typeof(Game).GetMethod("PickTargetFor", flags);
        Func<List<Enemy>> clear = () => { foreach (var id in g.Enemies.Keys.ToList()) g.Enemies.Remove(id); return new List<Enemy>(); };
        var ps = g.Players.Values.ToList();
        V2 me = Game.ArenaMid, far = me + new V2(-2000f, 0f);
        Action hold = () =>
        {
            ps[0].Pos = me; ps[1].Pos = far;
            foreach (var p in ps) { p.Hp = p.MaxHp; p.Downed = false; }
        };

        // A clump of 8 Grunts dropped on one spot, all after the near player.
        var crowd = clear();
        V2 drop = me + new V2(320f, 0f);
        for (int i = 0; i < 8; i++)
            crowd.Add((Enemy)spawn.Invoke(g, new object[] { EnemyType.Grunt, drop + new V2(i * 0.5f, i * 0.3f), 0.1f, -1, false }));
        Run(s, dt, 6f, null, () =>
        {
            hold();
            foreach (var e in crowd) { e.TargetId = ps[0].Id; e.RetargetT = 9f; e.Hp = e.MaxHp; }
        });
        var live = crowd.Where(e => g.Enemies.ContainsKey(e.Id)).ToList();
        float minGap = float.MaxValue;
        for (int i = 0; i < live.Count; i++)
            for (int j = i + 1; j < live.Count; j++)
                minGap = Math.Min(minGap, (live[i].Pos - live[j].Pos).Length - live[i].Radius - live[j].Radius);
        Check(live.Count == 8 && minGap > 8f, "a clump of Grunts eases apart (closest edge gap " + minGap.ToString("0") + " px)");
        // How far round the player each one's nearest neighbour is (one clump: a few degrees).
        float near = 0f;
        foreach (var a in live)
            near += live.Where(b => b != a).Min(b => Math.Abs(MathX.WrapPi((b.Pos - me).Angle - (a.Pos - me).Angle))) * 180f / MathX.Pi / live.Count;
        Check(near > SpreadNeed, "they spread round the player (nearest neighbour " + near.ToString("0") + " deg round on average)");

        // A pack after one player: a new pick near them mostly goes to the other.
        crowd = clear();
        for (int i = 0; i < 9; i++)
        {
            var e = (Enemy)spawn.Invoke(g, new object[] { EnemyType.Grunt, drop + new V2(i * 30f, 0f), 0.1f, -1, false });
            e.TargetId = ps[0].Id;
            crowd.Add(e);
        }
        hold();
        int other = 0;
        for (int i = 0; i < 400; i++)
            if ((int)pick.Invoke(g, new object[] { crowd[0] }) == ps[1].Id) other++;
        Check(other > 300, "a pack splits between players (" + other + "/400 picks go to the other player, was ~200)");

        // At your feet a walker stands and faces the way it came; it used to step past you and turn round every tick. (Shambler and Crawler weave as they come.)
        foreach (var type in new[] { EnemyType.Grunt, EnemyType.Rioter, EnemyType.Runner, EnemyType.Shambler, EnemyType.Crawler, EnemyType.Thug })
        {
            crowd = clear();
            var e = (Enemy)spawn.Invoke(g, new object[] { type, me + new V2(-90f, 4f), 0f, -1, false });
            e.SpawnT = 0f;
            int turns = 0;
            float was = 0f;
            Run(s, dt, 6f, null, () =>
            {
                hold();
                e.TargetId = ps[0].Id; e.RetargetT = 9f; e.Hp = e.MaxHp;
                if (Math.Abs(MathX.WrapPi(e.Facing - was)) > 2f) turns++;
                was = e.Facing;
            });
            Check(turns <= 6, "a " + type + " at your feet doesn't spin (" + turns + " turns in 6 s)");
        }

        // PLAY AGAIN: the same Game, its ids from 1 again, so the views are told that it is a new run (Juice.cs).
        int runs = g.RunsStarted, theirs = client.Game.RunsStarted;
        g.HostStart();
        Run(s, dt, 0.5f);
        Check(g.RunsStarted == runs + 1 && client.Game.RunsStarted == theirs + 1, "a run started again counts as a new one, for the host and a friend");
        clear();
    }
}
