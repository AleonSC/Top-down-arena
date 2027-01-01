using System;
using System.Collections.Generic;
using System.Linq;
using Arena;

// The Tank Knight's Halberd: two stances, and the switch between them a move of its own (Halberd.cs, HalberdMotion.cs; Docs/HalberdRework.md).
static partial class Program
{
    /// The poses are whole and the cuts cover the arcs they're drawn through; each stance plays its four steps in order, each enemy is hit once a cut with what the move
    /// does to it; Hook hauls a crowd into a row and Whirl bats it back out; the cooldowns, a plain change of stance, the parry and a boss; the other screen sees the stance.
    static void HalberdTest(float dt)
    {
        foreach (HbMove id in Enum.GetValues(typeof(HbMove)))
        {
            var m = HalberdMotion.Of(id);
            if (m == null)
                continue;
            foreach (var c in m.Cuts)
            {
                var slices = HalberdMotion.Slices(m, c);
                float swept = Math.Abs(m.Bearing(c.To) - m.Bearing(c.From)), had = slices.Sum(x => 2f * x.Half);
                bool order = true;
                for (int i = 1; i < slices.Count; i++)
                    order &= slices[i].T > slices[i - 1].T;
                Check(slices.Count > 2 && order && had > swept - 0.05f && had < swept + 0.1f && slices.All(x => x.T >= c.From && x.T <= c.To + 0.001f),
                    m.Name + ": its cut lands in order all along the " + (swept * 180f / MathX.Pi).ToString("0") + " degrees the blade is drawn through (" + slices.Count + " slices)");
            }
        }

        var s = StartScripted(dt, 1, 0);
        s[0].Game.Bot = s[1].Game.Bot = false;
        Run(s, dt, 3, () => s[0].Game.State == MatchState.Fighting);
        var g = s[0].Game;
        var bf = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
        var spawn = typeof(Game).GetMethod("SpawnEnemyAt", bf);
        var queue = (List<EnemyType>)typeof(Game).GetField("spawnQueue", bf).GetValue(g);
        var me = g.Players[1];
        me.Weapon = Defs.WeaponOf(WeaponId.Halberd);
        Check(Defs.Weapon(Role.Tank, Kit.Knight, 2).Name == "Halberd", "the Knight Tank's third weapon is the Halberd");
        V2 from = new V2(500f, 450f), aimAt = new V2(900f, 450f);
        Func<EnemyType, V2, Enemy> put = (type, off) =>
        {
            var d = (Enemy)spawn.Invoke(g, new object[] { type, from + off, 0f, 0, false });
            d.MaxHp = d.Hp = 1e5f; d.Speed = 0f; d.FireT = 99f; d.SpawnT = 0f;
            return d;
        };
        Func<V2, Enemy> grunt = off => put(EnemyType.Grunt, off);
        Action<float, bool, bool> play = (time, fire, alt) =>  // pressed on the first tick
        {
            int n = (int)Math.Round(time / dt);
            for (int f = 0; f < n; f++)
            {
                me.Pos = from; queue.Clear();
                foreach (var x in s) { x.Poll(); x.Game.FixedStep(dt, x == s[0] ? new PlayerInput { AimAt = aimAt, Fire = fire && f == 0, WeaponAction = alt && f == 0 } : new PlayerInput()); }
            }
        };
        Action clear = () =>
        {
            play(1.2f, false, false);
            g.Enemies.Clear(); g.Bullets.Clear();
            me.Combo &= ~7; me.ComboT = me.FireCd = me.HbHookCd = me.HbWhirlCd = me.HbSwitchCd = 0f; me.HbStance = 0;
            foreach (var n in new[] { "hbHookLocalCd", "hbWhirlLocalCd", "hbSwitchLocalCd" })
                typeof(Game).GetField(n, bf).SetValue(g, 0f);
        };
        Func<Enemy, float> lost = e => { float d = e.MaxHp - e.Hp; e.Hp = e.MaxHp; return d; };
        Func<float, float, bool> near = (a, b) => Math.Abs(a - b) < 0.6f;
        float unit = me.Stats.DmgMult;

        // --- Reaper ---
        clear();
        var mid = grunt(new V2(150f, 0f)); var left = grunt(new V2(120f, -95f)); var right = grunt(new V2(120f, 95f)); var behind = grunt(new V2(-130f, 0f));
        var took = new List<float[]>(); var moves = new List<int>(); float air = 0f, stun = 0f, x0 = 0f;
        for (int k = 0; k < 4; k++)
        {
            var step = HalberdMotion.Of(1 + k);
            mid.Pos = from + new V2(150f, 0f); left.Pos = from + new V2(120f, -95f); right.Pos = from + new V2(120f, 95f); behind.Pos = from + new V2(-130f, 0f);
            foreach (var e in new[] { mid, left, right, behind }) { e.AirT = e.StunT = 0f; e.KnockLeft = V2.Zero; }
            x0 = mid.Pos.X; air = stun = 0f;
            for (float t = 0f; t < step.Len + 0.01f; t += dt)
            {
                play(dt, t == 0f, false);
                air = Math.Max(air, mid.AirMax * (mid.AirT > 0f ? 1f : 0f)); stun = Math.Max(stun, mid.StunT);
            }
            moves.Add(me.HbMove);
            took.Add(new[] { lost(mid), lost(left), lost(right), lost(behind) });
            if (k == 2)
                Check(air > 0.3f && stun > 0.5f, "Low Reap takes their legs: up in the air and stunned (" + stun.ToString("0.00") + " s)");
        }
        Console.WriteLine("  reaper: {0}; took {1}", string.Join(",", moves), string.Join(" | ", took.Select(x => string.Join("/", x.Select(v => v.ToString("0"))))));
        Check(moves.SequenceEqual(new[] { 1, 2, 3, 4 }), "Reaper's chain: Sweep, Return Sweep, Low Reap, Reaping Wheel, each as soon as the last has played");
        Check(near(took[0][0], 30f * unit) && near(took[0][1], 30f * unit) && near(took[0][2], 30f * unit) && took[0][3] == 0f, "the Sweep hits each of them in front once, and nobody behind you");
        Check(near(took[1][0], 24f * unit) && took[1][3] == 0f, "so does the Return Sweep");
        Check(near(took[2][0], 24f * unit) && near(took[2][3], 24f * unit), "Low Reap goes all the way round");
        Check(near(took[3][0], 40f * unit) && near(took[3][3], 40f * unit), "the Reaping Wheel goes round twice, each of them hit once a turn");
        play(0.3f, false, false);
        Check(mid.Pos.X > x0 + 25f, "and throws them out (" + (mid.Pos.X - x0).ToString("0") + " px)");
        play(0.02f, true, false);
        Check(me.HbMove == (byte)HbMove.Sweep, "after the Wheel the chain starts over at the Sweep");
        play(0.5f, false, false); play(0.02f, true, false);
        Check(me.HbMove == (byte)HbMove.ReturnSweep, "a next step in time goes on");
        play(0.44f + Game.HbChainWindow + 0.1f, false, false); play(0.02f, true, false);
        Check(me.HbMove == (byte)HbMove.Sweep, "a pause past the chain window starts it over");
        var typed = typeof(Game).GetMethod("ResetHalberdChain", bf);
        play(0.5f, false, false); lost(mid); mid.Pos = from + new V2(150f, 0f);
        play(0.04f, true, false); typed.Invoke(g, new object[] { me }); play(0.5f, false, false);
        Check(lost(mid) == 0f, "the parry takes back a cut still winding up");

        // --- Hook: a crowd into a row ---
        clear();
        var crowd = HalberdMotion.Crowd.Select(at => grunt(at)).ToList(); var boss = put(EnemyType.Gnomon, new V2(150f, 120f));
        V2 bossAt = boss.Pos;
        play(0.72f, false, true);
        float wideOf = crowd.Max(e => Math.Abs(e.Pos.Y - from.Y)), close = crowd.Min(e => e.Pos.X - from.X), deep = crowd.Max(e => e.Pos.X - from.X);
        Console.WriteLine("  hook: the row is {0:0} px off the aim at most, {1:0} to {2:0} px out; took {3}", wideOf, close, deep, string.Join("/", crowd.Select(e => lost(e).ToString("0"))));
        Check(me.HbStance == 1 && me.HbMove == (byte)HbMove.Hook, "Alt goes from Reaper to Pike with Hook");
        Check(wideOf < 24f && close > 60f && deep < 250f, "Hook hauls the crowd into one row ahead of you");
        Check(crowd.All(e => e.StunT > 0f) && lost(boss) > 0f && boss.Pos.DistanceTo(bossAt) < 3f, "and holds them there; a heavy one is hurt but stays where it is");
        Check(s[1].Game.Players[1].HbStance == 1, "the other screen sees the stance");

        // --- Pike ---
        g.Enemies.Clear();
        play(0.3f, false, false);
        mid = grunt(new V2(120f, 0f)); var end = grunt(new V2(225f, 5f)); var side = grunt(new V2(150f, 70f)); var rear = grunt(new V2(330f, -5f));
        took.Clear(); moves.Clear();
        float butt = 0f;
        for (int k = 0; k < 4; k++)
        {
            var step = HalberdMotion.Of((int)HbMove.Thrust + k);
            mid.Pos = from + new V2(120f, 0f); end.Pos = from + new V2(225f, 5f); side.Pos = from + new V2(150f, 70f); rear.Pos = from + new V2(330f, -5f);
            foreach (var e in new[] { mid, end, side, rear }) { e.AirT = 0f; e.StunT = 0f; e.KnockLeft = V2.Zero; }
            air = stun = 0f;
            for (float t = 0f; t < step.Len + 0.01f; t += dt)
            {
                play(dt, t == 0f, false);
                air = Math.Max(air, rear.AirT > 0f ? rear.AirMax : 0f); stun = Math.Max(stun, rear.StunT); butt = Math.Max(butt, k == 2 ? mid.StunT : 0f);
            }
            moves.Add(me.HbMove);
            took.Add(new[] { lost(mid), lost(end), lost(side), lost(rear) });
        }
        Console.WriteLine("  pike: {0}; took {1}", string.Join(",", moves), string.Join(" | ", took.Select(x => string.Join("/", x.Select(v => v.ToString("0"))))));
        Check(moves.SequenceEqual(new[] { 5, 6, 7, 8 }), "Pike's chain: Thrust, Second Thrust, Butt Stroke, Ground Rend");
        Check(near(took[0][0], 20f * unit) && near(took[0][1], 20f * unit) && took[0][2] == 0f && near(took[1][1], 24f * unit), "the thrusts go through everyone on the line, and nobody off it");
        Check(near(took[2][0], 18f * unit) && took[2][1] == 0f && butt > 0.9f, "the Butt Stroke stuns whoever is right in front (" + butt.ToString("0.00") + " s)");
        Check(near(took[3][0], 44f * unit) && near(took[3][1], 44f * unit) && near(took[3][3], 44f * unit) && took[3][2] == 0f, "Ground Rend's crack erupts under everyone on it once, past the blade's reach too");
        Check(air > 0.5f && stun > 0.6f, "and throws them up, stunned");

        // --- Whirl: the row back out into a crowd ---
        g.Enemies.Clear();
        foreach (var at in HalberdMotion.Row) grunt(at);
        var back = grunt(new V2(-60f, 10f)); boss = put(EnemyType.Gnomon, new V2(0f, 90f)); bossAt = boss.Pos;
        play(1.0f, false, true);
        Check(me.HbStance == 0 && me.HbMove == (byte)HbMove.Whirl, "Alt goes back to Reaper with Whirl");
        var spread = g.Enemies.Values.Where(e => e != back && e != boss).ToList();
        float wide = spread.Max(e => e.Pos.Y) - spread.Min(e => e.Pos.Y);
        Console.WriteLine("  whirl: {0:0} px wide, the one behind {1:0} px out", wide, back.Pos.DistanceTo(from));
        Check(wide > 80f && spread.All(e => e.Hp < e.MaxHp), "Whirl bats the row back out into a crowd in front of you (" + wide.ToString("0") + " px wide)");
        Check(back.Pos.DistanceTo(from) > 120f && boss.Pos.DistanceTo(bossAt) < 3f && boss.Hp < boss.MaxHp, "and whoever is behind you away; a heavy one is only hurt");

        // --- The cooldowns ---
        int played = me.HbPlayed;
        play(0.3f, false, true);
        Check(me.HbStance == 1 && me.HbPlayed == played, "Hook is still cooling: that change of stance is plain");
        play(0.02f, true, false);
        Check(me.HbMove == (byte)HbMove.Thrust, "and the new stance's chain starts at its first step");
        play(Game.HbAltCd, false, false); play(0.1f, false, true);
        Check(me.HbStance == 0 && me.HbMove == (byte)HbMove.Whirl, "six seconds later the next one is a move again");
        play(1.2f, false, false);
        me.Weapon = Defs.WeaponOf(WeaponId.Warhammer);
        me.HbStance = 1; play(0.1f, false, false);
        Check(me.HbStance == 0, "another weapon leaves the stance behind");
        s[0].Leave(""); s[1].Leave("");
    }
}
