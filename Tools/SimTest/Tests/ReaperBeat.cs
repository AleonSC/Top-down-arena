using System;
using System.Collections.Generic;
using System.Linq;
using Arena;

// Each Twin Reaper's countdown to its next volley (ReaperBeat, Reapers.cs), which its animated moves are timed by (ReaperMoves.cs): right at any fire rate
// and for an enraged one, from the breather before a turn on, and the same for a client between snapshots; and which way the spiral's streams leave.
static partial class Program
{
    static void ReaperBeatTest(float dt)
    {
        var flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static;
        var s = StartScripted(dt, 15, 0);
        var g = s[0].Game; var cg = s[1].Game;
        g.Bot = false; cg.Bot = false;
        g.DevSetGod(1, true); g.DevSetGod(2, true);
        Run(s, dt, 15, () => { var a0 = Find(s[0], EnemyType.ReaperOfDusk); var b0 = Find(s[0], EnemyType.ReaperOfDawn); return a0 != null && b0 != null && a0.SpawnT <= 0f && b0.SpawnT <= 0f && g.Reapers != null && g.Reapers.TurnT > 0f; });
        var both = new[] { Find(s[0], EnemyType.ReaperOfDusk), Find(s[0], EnemyType.ReaperOfDawn) }; var R = g.Reapers;
        var rounds = (ReaperTurn[][])typeof(Game).GetField("ReaperTurns", flags).GetValue(null);
        Action<int> health = stage => { foreach (var e in both) e.Hp = e.MaxHp * (stage == 0 ? 0.9f : 0.2f); };
        Action<ReaperTurn, float> before = (turn, breather) =>  // the turn before `turn`, with that long left of it
        {
            int stage = Array.FindIndex(rounds, l => l.Contains(turn)), n = rounds[stage].Length;
            R.Stage = (ReaperStage)stage; R.Step = (Array.IndexOf(rounds[stage], turn) + n - 1) % n; R.Turn = rounds[stage][R.Step]; R.TurnT = 0f; R.TurnLen = breather; R.Trans = 0;
            health(stage);
        };
        foreach (float rate in new[] { 1f, 1.6f })
        {
            g.Diff.Set(DiffKnob.FireRate, rate);
            foreach (var turn in new[] { ReaperTurn.Lines, ReaperTurn.Cross, ReaperTurn.Spiral, ReaperTurn.Crossfire })
            {
                int stage = Array.FindIndex(rounds, l => l.Contains(turn));
                foreach (var b in g.Bullets.Values.ToList()) b.Life = 0f;
                before(turn, 0.8f);
                Run(s, dt, dt * 2f);
                var seen = new HashSet<int>(g.Bullets.Keys); float clock = 0f;
                int[] volleys = new int[2], close = new int[2]; int apart = 0, looks = 0, streams = 0, turned = 0; float[] due = { -1f, -1f }, arm = new float[2]; float worst = 0f;
                Run(s, dt, 6.8f, () => R.Turn == ReaperTurn.Rest && clock > 1.2f, () =>
                {
                    health(stage);
                    g.Players[1].Pos = new V2(760f, 780f); g.Players[2].Pos = new V2(840f, 780f);
                    clock += dt;
                    for (int k = 0; k < 2; k++)
                    {
                        var e = both[k]; var beat = k == 0 ? R.BeatA : R.BeatB;
                        var made = g.Bullets.Values.Where(b => b.Source == e.Type && !seen.Contains(b.Id)).ToList();
                        if (made.Count > 0 && R.Turn == turn)
                        {
                            volleys[k]++;
                            float off = due[k] < 0f ? 0f : Math.Abs(clock - due[k]);  // (what it said the tick before)
                            worst = Math.Max(worst, off);
                            if (off <= dt * 1.6f) close[k]++;
                            if (turn == ReaperTurn.Spiral)
                            {
                                streams++;
                                float d = MathX.WrapPi((made[0].Vel.Angle - arm[k]) * 3f) / 3f;  // (any one of the three)
                                if (Math.Abs(d) < 0.08f) turned++;
                            }
                        }
                        due[k] = beat.ShotEvery > 0f ? clock + beat.ShotIn : -1f; arm[k] = beat.Arm;
                        if (R.Turn == turn && beat.ShotEvery > 0f && cg.Reapers != null && cg.Reapers.Turn == turn)
                        {
                            looks++;
                            float d = Math.Abs((k == 0 ? cg.Reapers.BeatA : cg.Reapers.BeatB).ShotIn - beat.ShotIn);
                            if (Math.Min(d, beat.ShotEvery - d) > 0.15f) apart++;  // (round the countdown; a snapshot's age off)
                        }
                    }
                    foreach (int id in g.Bullets.Keys) seen.Add(id);
                });
                Console.WriteLine("  reaper beat {0} at x{1}: {2} and {3} volleys, every {4:0.00} s, off by at most {5:0.000} s; the client apart {6} of {7}; {8} of {9} streams foretold", turn, rate, volleys[0], volleys[1], R.BeatA.ShotEvery, worst, apart, looks, turned, streams);
                Check(volleys.Min() >= 3 && close[0] == volleys[0] && close[1] == volleys[1], "both countdowns are right for every " + turn + " volley at x" + rate);
                Check(looks > 0 && apart <= looks / 20, "a client counts down to the same " + turn + " volleys at x" + rate);
                if (turn == ReaperTurn.Spiral)
                    Check(streams > 20 && turned == streams, "which way the spiral's streams leave is known before they do, at x" + rate);
            }
        }
        g.Diff.Set(DiffKnob.FireRate, 1f);
        // nothing to count down to in a turn without volleys, or while they change phase
        before(ReaperTurn.Sweep, 0.2f);
        Run(s, dt, 1f, () => R.Turn == ReaperTurn.Sweep, () => health(0));
        Run(s, dt, dt * 2f);
        Check(R.Turn == ReaperTurn.Sweep && R.BeatA.ShotEvery == 0f && R.BeatB.ShotIn == 0f, "nothing to count down to while they swing the chain");
        Check(cg.Reapers.Step == R.Step && Math.Abs(cg.Reapers.TurnLen - R.TurnLen) < 0.01f, "a client knows where in their round they are, and how long this turn is");
        before(ReaperTurn.Cross, 1f);
        Check(Game.ReaperTurnBeside(R, 1) == ReaperTurn.Cross && Game.ReaperTurnBeside(R, -1) == ReaperTurn.Lines, "the turns either side of a breather, round the phase's list");
    }
}
