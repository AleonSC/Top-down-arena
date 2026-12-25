using System;
using System.Collections.Generic;
using System.Linq;
using Arena;

// The Singularity's countdown to its next volley (SingBeat, Singularity.cs), which its animated moves are timed by (SingMoves.cs): right at any fire rate,
// from the breather before a turn on, and the same for a client between snapshots; and which way its spirals' streams leave.
static partial class Program
{
    static void SingBeatTest(float dt)
    {
        var flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static;
        var s = StartScripted(dt, 20, 0);
        var g = s[0].Game; var cg = s[1].Game;
        g.Bot = false; cg.Bot = false;
        g.DevSetGod(1, true); g.DevSetGod(2, true);
        Run(s, dt, 15, () => { var e0 = Find(s[0], EnemyType.Singularity); return e0 != null && e0.SpawnT <= 0f && e0.Sing != null && e0.Sing.TurnT > 0f; });
        var e = Find(s[0], EnemyType.Singularity); var q = e.Sing;
        Func<SingState> theirs = () => { var o = Find(s[1], EnemyType.Singularity); return o != null ? o.Sing : null; };
        var rounds = (SingTurn[][])typeof(Game).GetField("SingTurns", flags).GetValue(null);
        Action<int> health = stage => e.Hp = e.MaxHp * new[] { 0.9f, 0.5f, 0.2f, 0.09f }[stage];
        Action<SingTurn, float> before = (turn, breather) =>  // the turn before `turn`, with that long left of it
        {
            int stage = Array.FindIndex(rounds, l => l.Contains(turn)), n = rounds[stage].Length;
            q.Stage = (SingStage)stage; q.Step = (Array.IndexOf(rounds[stage], turn) + n - 1) % n; q.Turn = rounds[stage][q.Step]; q.TurnT = 0f; q.TurnLen = breather; q.TransT = 0f; q.RingT = 0f;
            health(stage);
        };
        foreach (float rate in new[] { 1f, 1.6f })
        {
            g.Diff.Set(DiffKnob.FireRate, rate);
            foreach (var turn in new[] { SingTurn.Pull, SingTurn.Collapse, SingTurn.Lasers, SingTurn.Slingshot, SingTurn.Hawking, SingTurn.Last })
            {
                int stage = Array.FindIndex(rounds, l => l.Contains(turn));
                foreach (var b in g.Bullets.Values.ToList()) b.Life = 0f;
                before(turn, 0.8f);
                Run(s, dt, dt * 2f);
                var seen = new HashSet<int>(g.Bullets.Keys); float clock = 0f, due = -1f, arm = 0f, worst = 0f;
                int volleys = 0, close = 0, apart = 0, looks = 0, streams = 0, turned = 0;
                Run(s, dt, turn == SingTurn.Last ? 9f : 6.4f, () => q.Turn == SingTurn.Rest && clock > 1.2f, () =>
                {
                    health(stage);
                    g.Players[1].Pos = new V2(300f, 780f); g.Players[2].Pos = new V2(1300f, 780f);
                    clock += dt;
                    var made = g.Bullets.Values.Where(b => b.Source == e.Type && !seen.Contains(b.Id)).ToList();
                    var beat = turn == SingTurn.Last ? made.Where(b => b.Kind == Defs.BigShot).ToList() : made;  // (its countdown is the rings')
                    if (q.Turn == turn && beat.Count > 0)
                    {
                        volleys++;
                        float off = due < 0f ? 0f : Math.Abs(clock - due);  // (what it said the tick before)
                        worst = Math.Max(worst, off);
                        if (off <= dt * 1.6f) close++;
                    }
                    var stream = made.Where(b => b.Kind == Defs.SmallShot).ToList();
                    if ((turn == SingTurn.Pull || turn == SingTurn.Last) && q.Turn == turn && stream.Count > 0 && due >= 0f && q.TurnT > 0.5f)
                    {
                        streams++;
                        if (Math.Abs(MathX.WrapPi((stream[0].Vel.Angle - arm) * 3f) / 3f) < 0.08f) turned++;  // (any one of the three)
                    }
                    due = q.ShotEvery > 0f ? clock + q.ShotIn : -1f; arm = q.Arm;
                    var c = theirs();
                    if (q.Turn == turn && q.ShotEvery > 0f && c != null && c.Turn == turn && turn != SingTurn.Pull)  // (the pull's come too fast to tell one from the next: its streams, below)
                    {
                        looks++;
                        float d = Math.Abs(c.ShotIn - q.ShotIn);
                        if (Math.Min(d, Math.Abs(q.ShotEvery - d)) > 0.15f) apart++;  // (round the countdown; a snapshot's age off)
                    }
                    else if (q.Turn == turn && turn == SingTurn.Pull && q.TurnT > 0.6f && c != null && c.Turn == turn)
                    {
                        looks++;
                        if (Math.Abs(MathX.WrapPi((c.Arm - q.Arm) * 3f) / 3f) > 0.3f) apart++;
                    }
                    foreach (int id in g.Bullets.Keys) seen.Add(id);
                });
                Console.WriteLine("  singularity beat {0} at x{1}: {2} volleys, every {3:0.00} s, off by at most {4:0.000} s; the client apart {5} of {6}; {7} of {8} streams foretold", turn, rate, volleys, q.ShotEvery, worst, apart, looks, turned, streams);
                Check(volleys >= 3 && close == volleys, "the countdown is right for every " + turn + " volley at x" + rate);
                Check(looks > 0 && apart <= looks / 20, "a client counts down to the same " + turn + " volleys at x" + rate);
                if (turn == SingTurn.Pull || turn == SingTurn.Last)
                    Check(streams > 20 && turned == streams, "which way the " + turn + " spiral's streams leave is known before they do, at x" + rate);
            }
        }
        g.Diff.Set(DiffKnob.FireRate, 1f);
        // nothing to count down to in a turn without volleys
        before(SingTurn.WhiteHole, 0.2f);
        Run(s, dt, 1f, () => q.Turn == SingTurn.WhiteHole, () => health(2));
        Run(s, dt, dt * 4f);
        var cq = theirs();
        Check(q.Turn == SingTurn.WhiteHole && q.ShotEvery == 0f && q.ShotIn == 0f, "nothing to count down to in a white hole");
        Check(cq != null && cq.Step == q.Step && Math.Abs(cq.TurnLen - q.TurnLen) < 0.01f, "a client knows where in its round it is, and how long this turn is");
        before(SingTurn.WhiteHole, 1f);
        Check(Game.SingTurnBeside(q, 1) == SingTurn.WhiteHole && Game.SingTurnBeside(q, -1) == SingTurn.Hawking, "the turns either side of a breather, round the phase's list");
    }
}
