using System;
using System.Collections.Generic;
using System.Linq;
using Arena;

// The Storm Herald's countdowns (HeraldBeat, Herald.cs), which its animated moves are timed by (HeraldMoves.cs): to its next shots, right at any fire rate and while
// it's slowed, and to its next strikes, rods, arcs and balls (its own clock, ActT); the same for a client between snapshots; and which way its storm front rolls.
static partial class Program
{
    static void HeraldBeatTest(float dt)
    {
        var flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static;
        var s = StartScripted(dt, 40, 0);
        var g = s[0].Game; var cg = s[1].Game;
        g.Bot = false; cg.Bot = false;
        g.DevSetGod(1, true); g.DevSetGod(2, true);
        Run(s, dt, 15, () => { var e0 = Find(s[0], EnemyType.StormHerald); return e0 != null && e0.SpawnT <= 0f && e0.Herald != null && e0.Herald.TurnT > 0f; });
        var e = Find(s[0], EnemyType.StormHerald); var q = e.Herald;
        Func<HeraldState> theirs = () => { var o = Find(s[1], EnemyType.StormHerald); return o != null ? o.Herald : null; };
        var rounds = (HeraldTurn[][])typeof(Game).GetField("HeraldTurns", flags).GetValue(null);
        Action<int> health = stage => e.Hp = e.MaxHp * new[] { 0.9f, 0.5f, 0.2f, 0.09f }[stage];
        Func<HeraldTurn, int> stageOf = turn => Array.FindIndex(rounds, l => l.Contains(turn));
        Action<HeraldTurn, float> before = (turn, breather) =>  // the breather before `turn`, with that long left of it (the last stand has only the one: that, begun)
        {
            int stage = stageOf(turn), n = rounds[stage].Length;
            q.Stage = (HeraldStage)stage; q.Step = (Array.IndexOf(rounds[stage], turn) + n - 1) % n; q.Turn = rounds[stage][q.Step];
            q.TurnT = 0f; q.TurnLen = turn == HeraldTurn.Eye ? 999f : breather; q.TransT = 0f; q.Wind = 0; q.CondId = 0; q.CondWait = 999f; q.Fired = 0;
            q.Rods.Clear(); q.Arcs.Clear();
            if (turn == HeraldTurn.Eye)
                q.ActT = e.FireT = Game.HeraldFirst;
            health(stage);
        };
        // At the plain fire rate, at 1.6 times it, and in a Tortoise Oracle's circle (a boss at 0.75 speed): its shots.
        foreach (string how in new[] { "x1", "x1.6", "slowed" })
        {
            bool slowed = how == "slowed";
            g.Diff.Set(DiffKnob.FireRate, how == "x1.6" ? 1.6f : 1f);
            foreach (var turn in new[] { HeraldTurn.Rest, HeraldTurn.Thunderclap, HeraldTurn.Crosswind, HeraldTurn.Eye })
            {
                var from = turn == HeraldTurn.Rest ? HeraldTurn.Strikes : turn;  // (a long breather: a volley a second)
                int stage = stageOf(from);
                foreach (var b in g.Bullets.Values.ToList()) b.Life = 0f;
                before(from, turn == HeraldTurn.Rest ? 6f : 0.8f);
                Run(s, dt, dt * 2f);
                var seen = new HashSet<int>(g.Bullets.Keys);
                float clock = 0f, due = -1f, worst = 0f, every = 0f;
                int volleys = 0, close = 0, apart = 0, looks = 0;
                Run(s, dt, turn == HeraldTurn.Eye || turn == HeraldTurn.Rest ? 6f : 9f, () => q.Turn != turn && clock > 1.4f, () =>
                {
                    health(stage);
                    if (slowed)
                        g.Zones[99999] = new Zone { Id = 99999, Kind = ZoneKind.TortoiseOracle, Pos = e.Pos, Radius = 400f, T = 5f, Duration = 5f, Owner = 1 };
                    g.Players[1].Pos = new V2(300f, 780f); g.Players[2].Pos = new V2(1300f, 780f);
                    clock += dt;
                    int made = g.Bullets.Values.Count(b => b.Source == e.Type && !seen.Contains(b.Id));
                    if (q.Turn == turn && made > 0)
                    {
                        volleys++; every = q.ShotEvery;
                        float off = due < 0f ? 9f : Math.Abs(clock - due);  // (what it said the tick before)
                        worst = Math.Max(worst, off);
                        if (off <= dt * 1.6f) close++;
                    }
                    due = q.ShotEvery > 0f ? clock + q.ShotIn : -1f;
                    var c = theirs();
                    if (q.Turn == turn && q.ShotEvery > 0f && c != null && c.Turn == turn)
                    {
                        looks++;
                        float d = Math.Abs(c.ShotIn - q.ShotIn);
                        if (Math.Min(d, Math.Abs(q.ShotEvery - d)) > 0.15f)
                            apart++;  // (round the countdown; a snapshot's age off)
                    }
                    foreach (int id in g.Bullets.Keys) seen.Add(id);
                });
                Console.WriteLine("  herald beat {0}, {1}: {2} volleys, every {3:0.00} s, off by at most {4:0.000} s; the client apart {5} of {6}", turn, how, volleys, every, worst, apart, looks);
                Check(volleys >= 3 && close == volleys, "the countdown is right for every " + turn + " volley, " + how);
                Check(looks > 0 && apart <= looks / 20, "a client counts down to the same " + turn + " volleys, " + how);
            }
        }
        g.Diff.Set(DiffKnob.FireRate, 1f);
        g.Zones.Remove(99999);

        // Its strikes, by its own clock: marked on the floor, rods in the air, arcs alight, balls let go.
        foreach (var turn in new[] { HeraldTurn.Strikes, HeraldTurn.Rods, HeraldTurn.BallLightning, HeraldTurn.Downburst, HeraldTurn.StormFront, HeraldTurn.StrikeRain, HeraldTurn.RodCage, HeraldTurn.Eye })
        {
            int stage = stageOf(turn);
            before(turn, 0.6f);
            Run(s, dt, dt * 2f);
            var seen = new HashSet<int>(g.Hazards.Keys); var balls = new HashSet<int>(g.Enemies.Keys);
            float clock = 0f, due = -1f, worst = 0f, first = -1f, fall = 0f;
            int strikes = 0, close = 0, apart = 0, looks = 0, arcs = 0, sided = 0, fronts = 0;
            Run(s, dt, 9f, () => q.Turn != turn && clock > 1.2f, () =>
            {
                health(stage);
                g.Players[1].Pos = new V2(300f, 780f); g.Players[2].Pos = new V2(1300f, 780f);
                clock += dt;
                float falls = q.Rods.Count > 0 ? q.Rods[q.Rods.Count - 1].Fall : 0f;
                int alight = q.Arcs.Count(a => a.T < dt * 0.5f);
                bool struck = g.Hazards.Keys.Any(id => !seen.Contains(id)) || g.Enemies.Values.Any(o => o.Type == EnemyType.BallLightning && !balls.Contains(o.Id)) || falls > fall + 0.5f || alight > 0;
                if (q.Turn == turn && struck)
                {
                    strikes++;
                    if (first < 0f) first = q.TurnT;
                    float off = due < 0f ? 9f : Math.Abs(clock - due);
                    worst = Math.Max(worst, off);
                    if (off <= dt * 1.6f) close++;
                    if (alight > 0) arcs++;
                }
                due = clock + Math.Max(0f, q.ActT); fall = falls;
                var c = theirs();
                if (q.Turn == turn && c != null && c.Turn == turn)
                {
                    looks++;
                    float d = Math.Abs(c.ActT - q.ActT);
                    if (Math.Min(d, Math.Abs(Game.HeraldEvery(turn) - d)) > 0.15f)
                        apart++;
                    if (turn == HeraldTurn.StormFront)
                    {
                        fronts++;
                        if (c.FrontSide == q.FrontSide) sided++;
                    }
                }
                foreach (int id in g.Hazards.Keys) seen.Add(id);
                foreach (int id in g.Enemies.Keys) balls.Add(id);
            });
            g.Hazards.Clear();
            Console.WriteLine("  herald strikes {0}: {1}, the first {2:0.00} s in, off by at most {3:0.000} s; the client apart {4} of {5}{6}", turn, strikes, first, worst, apart, looks, arcs > 0 ? "; " + arcs + " with arcs" : "");
            Check(strikes >= (turn == HeraldTurn.BallLightning ? 2 : 3) && close == strikes, "its clock is right for every one of its " + turn);
            Check(Math.Abs(first - Game.HeraldFirst) < 0.05f, "the first of its " + turn + " comes " + Game.HeraldFirst + " s in");
            Check(looks > 0 && apart <= looks / 20, "a client's clock is the same through its " + turn);
            if (turn == HeraldTurn.StormFront)
                Check(fronts > 0 && sided == fronts, "a client knows which way the storm front rolls");
        }

        // Nothing to count down to in a turn without shots; which turns are either side of this one.
        before(HeraldTurn.Rods, 0.2f);
        Run(s, dt, 3f, () => q.Turn == HeraldTurn.Rods && q.TurnT > 0.3f, () => health(0));
        var cq = theirs();
        Check(q.Turn == HeraldTurn.Rods && q.ShotEvery == 0f && q.ShotIn == 0f, "no shots to count down to while its rods fall");
        Check(cq != null && cq.Step == q.Step && Math.Abs(cq.TurnLen - q.TurnLen) < 0.01f, "a client knows where in its round it is, and how long this turn is");
        Check(Game.HeraldTurnBeside(q, 1) == HeraldTurn.Rest && Game.HeraldTurnBeside(q, 2) == HeraldTurn.Thunderclap && Game.HeraldTurnBeside(q, -2) == HeraldTurn.Strikes, "the turns either side of this one, round the phase's list");
    }
}
