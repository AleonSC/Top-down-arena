using System;
using System.Collections.Generic;
using System.Linq;
using Arena;

// The Hive Queen's countdown to her next volley (QueenBeat, Queen.cs), which her animated moves are timed by (QueenMoves.cs): it has to be right at any fire
// rate, from the breather before a turn on, and the same for a client between snapshots; and the side her bombers go out on is known before they do.
static partial class Program
{
    static void QueenBeatTest(float dt)
    {
        var flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static;
        var s = StartScripted(dt, 10, 0);
        var g = s[0].Game; var cg = s[1].Game;
        g.Bot = false; cg.Bot = false;
        Run(s, dt, 12, () => { var b = Find(s[0], EnemyType.HiveQueen); return b != null && b.SpawnT <= 0f && b.Queen != null && b.Queen.TurnT > 0f; });
        var e = Find(s[0], EnemyType.HiveQueen); var q = e.Queen;
        var rounds = (QueenTurn[][])typeof(Game).GetField("QueenTurns", flags).GetValue(null);
        g.DevSetGod(1, true); g.DevSetGod(2, true);
        Action<int> health = stage => e.Hp = e.MaxHp * (stage == 0 ? 0.9f : stage == 1 ? 0.6f : stage == 2 ? 0.25f : 0.05f);
        Action<QueenTurn, float> before = (turn, breather) =>  // the turn before `turn`, with that long left of it
        {
            int stage = Array.FindIndex(rounds, l => l.Contains(turn)), n = rounds[stage].Length;
            q.Stage = (QueenStage)stage; q.Step = (Array.IndexOf(rounds[stage], turn) + n - 1) % n; q.Turn = rounds[stage][q.Step]; q.TurnT = 0f; q.TurnLen = breather; q.TransT = 0f;
            health(stage);
        };
        foreach (float rate in new[] { 1f, 1.6f })
        {
            g.Diff.Set(DiffKnob.FireRate, rate);
            foreach (var turn in new[] { QueenTurn.Bombers, QueenTurn.Fan, QueenTurn.Rings, QueenTurn.Barrage, QueenTurn.LastStand })
            {
                int stage = Array.FindIndex(rounds, l => l.Contains(turn));
                bool sends = turn == QueenTurn.Bombers || turn == QueenTurn.Barrage || turn == QueenTurn.LastStand;  // (bombers, not shots)
                foreach (var b in g.Bullets.Values.ToList()) b.Life = 0f;
                foreach (var o in g.Enemies.Values.ToList()) if (o != e) o.Hp = 0f;
                before(turn, 0.8f);
                if (turn == QueenTurn.LastStand) { e.Pos = Game.ArenaMid; q.BombT = 1f; q.TurnT = 0f; q.TurnLen = 999f; }
                Run(s, dt, dt * 2f);
                var seen = new HashSet<int>(g.Bullets.Keys.Concat(g.Enemies.Keys)); int volleys = 0, close = 0, apart = 0, looks = 0, sides = 0; float worst = 0f, clock = 0f, due = -1f, side = 0f;
                Run(s, dt, 6.4f, () => q.Turn == QueenTurn.Rest && clock > 1.2f, () =>
                {
                    health(stage);
                    g.Players[1].Pos = new V2(500f, 700f); g.Players[2].Pos = new V2(620f, 700f);
                    clock += dt;
                    var sent = g.Enemies.Values.Where(o => o.Type == EnemyType.HiveBomber && !seen.Contains(o.Id)).ToList();
                    int made = sends ? sent.Count : g.Bullets.Values.Count(b => b.Source == EnemyType.HiveQueen && !seen.Contains(b.Id));
                    foreach (int id in g.Bullets.Keys.Concat(g.Enemies.Keys)) seen.Add(id);
                    if (made > 0 && q.Turn == turn)
                    {
                        volleys++;
                        float off = due < 0f ? 0f : Math.Abs(clock - due);  // (what it said the tick before)
                        worst = Math.Max(worst, off);
                        if (off <= dt * 1.6f) close++;
                        if (turn == QueenTurn.Bombers && sent.Any(o => o.TargetId == e.TargetId && MathX.WrapPi(o.Facing - (g.Players[e.TargetId].Pos - e.Pos).Angle) * side > 0f)) sides++;
                    }
                    due = q.ShotEvery > 0f ? clock + q.ShotIn : -1f; side = q.FlingSide;
                    Enemy there;
                    if (q.Turn == turn && q.ShotEvery > 0f && cg.Enemies.TryGetValue(e.Id, out there) && there.Queen != null && there.Queen.Turn == turn)
                    {
                        looks++;
                        float d = Math.Abs(there.Queen.ShotIn - q.ShotIn);
                        if (Math.Min(d, q.ShotEvery - d) > 0.15f) apart++;  // (round the countdown; a snapshot's age off)
                    }
                });
                Console.WriteLine("  queen beat {0} at x{1}: {2} volleys, every {3:0.00} s, off by at most {4:0.000} s; the client apart {5} of {6}", turn, rate, volleys, q.ShotEvery, worst, apart, looks);
                Check(volleys >= (turn == QueenTurn.LastStand || turn == QueenTurn.Rings ? 2 : 3) && close == volleys, "her countdown is right for every " + turn + " volley at x" + rate);
                Check(looks > 0 && apart <= looks / 20, "a client counts down to the same " + turn + " volleys at x" + rate);
                if (turn == QueenTurn.Bombers)
                    Check(sides == volleys, "the side each pair of bombers goes out on is known before they do, at x" + rate);
            }
        }
        // the phase she changes to begins with no volley left over
        before(QueenTurn.Rings, 0.8f);
        Run(s, dt, 0.3f);
        e.Hp = e.MaxHp * 0.6f;
        Run(s, dt, 1f, () => q.TransT > 0f);
        Run(s, dt, dt * 2f);
        Check(q.TransT > 0f && q.ShotEvery == 0f && q.ShotIn == 0f, "nothing to count down to while she changes phase");
        before(QueenTurn.Cells, 1f);
        Check(Game.QueenTurnBeside(q, 1) == QueenTurn.Cells && Game.QueenTurnBeside(q, -1) == QueenTurn.Eggs, "the turns either side of a breather, round the phase's list");
    }
}
