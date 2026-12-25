using System;
using System.Collections.Generic;
using System.Linq;
using Arena;

// The Warden's countdown to his next volley (WardenBeat, Warden.cs), which his animated moves are timed by (WardenMoves.cs): it has to be right at any fire
// rate, from the breather before a turn on, and the same for a client between snapshots.
static partial class Program
{
    static void WardenBeatTest(float dt)
    {
        var flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.Instance;
        var s = StartScripted(dt, 5, 0);
        var g = s[0].Game; var cg = s[1].Game;
        g.Bot = false; cg.Bot = false;
        Run(s, dt, 12, () => { var b = Find(s[0], EnemyType.Warden); return b != null && b.SpawnT <= 0f && b.Warden != null && b.Warden.TurnT > 0f; });
        var e = Find(s[0], EnemyType.Warden); var w = e.Warden;
        var rounds = (WardenTurn[][])typeof(Game).GetField("StageTurns", flags).GetValue(null);
        g.DevSetGod(1, true); g.DevSetGod(2, true);
        foreach (float rate in new[] { 1f, 1.6f })
        {
            g.Diff.Set(DiffKnob.FireRate, rate);
            foreach (var turn in new[] { WardenTurn.Rings, WardenTurn.Fan, WardenTurn.Spiral, WardenTurn.Gas, WardenTurn.Cage, WardenTurn.Rioters })
            {
                int stage = turn == WardenTurn.Gas || turn == WardenTurn.Cage ? 1 : turn == WardenTurn.Rioters ? 2 : 0, at = Array.IndexOf(rounds[stage], turn), n = rounds[stage].Length;
                w.Stage = (WardenStage)stage; w.Step = (at + n - 1) % n; w.Turn = rounds[stage][w.Step]; w.TurnT = 0f; w.TurnLen = 0.8f; w.TransT = w.StunT = w.ExposedT = 0f; w.LightMode = WardenLight.Off;
                e.Hp = e.MaxHp * (stage == 0 ? 0.9f : stage == 1 ? 0.6f : 0.25f);
                foreach (var b in g.Bullets.Values.ToList()) b.Life = 0f;
                bool before = w.Turn == WardenTurn.Rest;
                var seen = new HashSet<int>(); int volleys = 0, close = 0, apart = 0, looks = 0; float worst = 0f, clock = 0f, due = -1f;
                Run(s, dt, 6.4f, () => w.Turn == WardenTurn.Rest && clock > 1f, () =>
                {
                    foreach (var o in g.Enemies.Values) if (o.Type == EnemyType.Grunt) o.Hp = 0f;
                    e.Hp = e.MaxHp * (stage == 0 ? 0.9f : stage == 1 ? 0.6f : 0.25f);
                    g.Players[1].Pos = new V2(200f, 800f);
                    clock += dt;
                    int made = g.Bullets.Values.Count(b => b.Source == EnemyType.Warden && !seen.Contains(b.Id));
                    foreach (int id in g.Bullets.Keys) seen.Add(id);
                    if (made > 0 && w.Turn == turn)
                    {
                        volleys++;
                        float off = due < 0f ? 0f : Math.Abs(clock - due);  // (what it said the tick before)
                        worst = Math.Max(worst, off);
                        if (off <= dt * 1.6f) close++;
                    }
                    due = w.ShotEvery > 0f && (before || w.Turn == turn) ? clock + w.ShotIn : -1f;
                    Enemy there;
                    if (w.Turn == turn && w.ShotEvery > 0.2f && cg.Enemies.TryGetValue(e.Id, out there) && there.Warden != null && there.Warden.Turn == turn)
                    {
                        looks++;
                        float d = Math.Abs(there.Warden.ShotIn - w.ShotIn);
                        if (Math.Min(d, w.ShotEvery - d) > 0.15f) apart++;  // (round the countdown; a snapshot's age off)
                    }
                });
                Console.WriteLine("  warden beat {0} at x{1}: {2} volleys, every {3:0.00} s, off by at most {4:0.000} s; the client apart {5} of {6}", turn, rate, volleys, w.ShotEvery, worst, apart, looks);
                Check(volleys >= 3 && close == volleys, "his countdown is right for every " + turn + " volley at x" + rate);
                Check(apart <= looks / 20, "a client counts down to the same " + turn + " volleys at x" + rate);
            }
        }
        // from the breather on, the first ring's time is known
        w.Stage = WardenStage.Count; w.Step = rounds[0].Length - 1; w.Turn = WardenTurn.Rest; w.TurnT = 0f; w.TurnLen = 0.9f; e.Hp = e.MaxHp * 0.9f;
        Run(s, dt, 0.1f);
        float said = w.ShotIn, took = 0f; var had = new HashSet<int>(g.Bullets.Keys);
        Run(s, dt, 3f, () => g.Bullets.Values.Any(b => b.Source == EnemyType.Warden && !had.Contains(b.Id)), () => took += dt);
        Console.WriteLine("  warden beat: in the breather it said {0:0.00} s to the first ring, it took {1:0.00}", said, took);
        Check(Math.Abs(said - took) < 0.05f, "the breather before a turn already counts down to its first volley");
        Check(w.Turn == WardenTurn.Rings && Game.WardenTurnBeside(w, -1) == WardenTurn.Rest && Game.WardenTurnBeside(w, 2) == WardenTurn.Fan, "the turns either side of this one, round the phase's list");
    }
}
