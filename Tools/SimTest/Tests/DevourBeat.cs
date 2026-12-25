using System;
using System.Collections.Generic;
using System.Linq;
using Arena;

// The Devourer's countdowns (DevourBeat, Devourer.cs), which its animated moves are timed by (DevourMoves.cs): to its next shots, right at any fire rate and while it's
// slowed, and which way its spiral's streams leave; to its next lunges, lobs and jaws (its own clock, ActT); when it breathes in and dives; the same for a client.
static partial class Program
{
    static void DevourBeatTest(float dt)
    {
        var flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static;
        var s = StartScripted(dt, 45, 0);
        var g = s[0].Game; var cg = s[1].Game;
        g.Bot = false; cg.Bot = false;
        g.DevSetGod(1, true); g.DevSetGod(2, true);
        Run(s, dt, 15, () => { var e0 = Find(s[0], EnemyType.Devourer); return e0 != null && e0.SpawnT <= 0f && e0.Devour != null && e0.Devour.TurnT > 0f; });
        var e = Find(s[0], EnemyType.Devourer); var q = e.Devour;
        Func<DevourState> theirs = () => { var o = Find(s[1], EnemyType.Devourer); return o != null ? o.Devour : null; };
        var rounds = (DevourTurn[][])typeof(Game).GetField("DevourTurns", flags).GetValue(null);
        Func<DevourTurn, int> stageOf = turn => Array.FindIndex(rounds, l => l.Contains(turn));
        Action<int> hold = stage =>  // its health inside the phase, the players out of its reach
        {
            e.Hp = e.MaxHp * new[] { 0.9f, 0.5f, 0.2f, 0.09f }[stage];
            g.Players[1].Pos = new V2(300f, 780f); g.Players[2].Pos = new V2(1300f, 780f);
        };
        Action<DevourTurn, float> before = (turn, breather) =>  // the breather before `turn`, with that long left of it (the last stand has only the one: that, begun)
        {
            int stage = stageOf(turn), n = rounds[stage].Length;
            q.Stage = (DevourStage)stage; q.Step = (Array.IndexOf(rounds[stage], turn) + n - 1) % n; q.Turn = rounds[stage][q.Step];
            q.TurnT = 0f; q.TurnLen = turn == DevourTurn.LastMeal ? 999f : breather; q.TransT = 0f; q.Fired = 0;
            q.Lunging = false; q.LungeWarn = q.InhaleT = q.BurrowT = q.JawsT = 0f;
            foreach (var m in g.Enemies.Values.Where(o => o.Type == EnemyType.Morsel).ToList()) m.Hp = 0f;
            if (turn == DevourTurn.LastMeal)
                q.ActT = e.FireT = Game.DevourFirst;
            e.Pos = new V2(800f, 400f);
            hold(stage);
        };
        // At the plain fire rate, at 1.6 times it, and in a Tortoise Oracle's circle (a boss at 0.75 speed): its shots.
        foreach (string how in new[] { "x1", "x1.6", "slowed" })
        {
            bool slowed = how == "slowed";
            g.Diff.Set(DiffKnob.FireRate, how == "x1.6" ? 1.6f : 1f);
            foreach (var turn in new[] { DevourTurn.Spiral, DevourTurn.Hungry, DevourTurn.Vomit, DevourTurn.LastMeal })
            {
                int stage = stageOf(turn);
                bool spins = turn == DevourTurn.Spiral || turn == DevourTurn.LastMeal;
                foreach (var b in g.Bullets.Values.ToList()) b.Life = 0f;
                before(turn, 0.8f);
                Run(s, dt, dt * 2f);
                var seen = new HashSet<int>(g.Bullets.Keys);
                float clock = 0f, due = -1f, worst = 0f, every = 0f, off = 0f;
                int volleys = 0, close = 0, apart = 0, looks = 0, along = 0;
                Run(s, dt, turn == DevourTurn.Hungry ? 9f : 4f, () => q.Turn != turn && clock > 1.4f, () =>
                {
                    hold(stage);
                    if (slowed)
                        g.Zones[99999] = new Zone { Id = 99999, Kind = ZoneKind.TortoiseOracle, Pos = e.Pos, Radius = 400f, T = 5f, Duration = 5f, Owner = 1 };
                    clock += dt;
                    var made = g.Bullets.Values.Where(b => b.Source == e.Type && !seen.Contains(b.Id)).ToList();
                    if (q.Turn == turn && made.Count > 0 && (made.Count < 12 || turn == DevourTurn.Hungry))  // (a dozen: the burst as it spits somebody out again)
                    {
                        volleys++; every = q.ShotEvery;
                        off = due < 0f ? 9f : Math.Abs(clock - due);  // (what it said the tick before)
                        worst = Math.Max(worst, off);
                        if (off <= dt * 1.6f) close++;
                        if (made.Any(b => Math.Abs(MathX.WrapPi(b.Vel.Angle - q.Arm)) < 0.18f)) along++;
                    }
                    due = q.ShotEvery > 0f ? clock + q.ShotIn : -1f;
                    var c = theirs();
                    if (q.Turn == turn && q.ShotEvery > 0f && c != null && c.Turn == turn && q.TurnT > 0.2f)
                    {
                        looks++;
                        float d = Math.Abs(c.ShotIn - q.ShotIn);
                        if (spins ? Math.Abs(MathX.WrapPi(c.Arm - q.Arm)) > 0.6f : Math.Min(d, Math.Abs(q.ShotEvery - d)) > 0.15f)
                            apart++;  // (round the countdown; a snapshot's age off)
                    }
                    foreach (int id in g.Bullets.Keys) seen.Add(id);
                });
                Console.WriteLine("  devour beat {0}, {1}: {2} volleys, every {3:0.000} s, off by at most {4:0.000} s; the client apart {5} of {6}{7}", turn, how, volleys, every, worst, apart, looks, spins ? "; " + along + " along its arm" : "");
                Check(volleys >= 3 && close == volleys, "the countdown is right for every " + turn + " volley, " + how);
                Check(looks > 0 && apart <= looks / 20, "a client is as far into the " + turn + ", " + how);
                if (spins)
                    Check(along == volleys, "its " + turn + "'s first stream leaves the way its body lies, " + how);
            }
        }
        g.Diff.Set(DiffKnob.FireRate, 1f);
        g.Zones.Remove(99999);

        // Its lunges, lobs and jaws, by its own clock; its breaths and its dives, by the turn's.
        foreach (var turn in new[] { DevourTurn.Snap, DevourTurn.Bile, DevourTurn.Frenzy, DevourTurn.Jaws, DevourTurn.Inhale, DevourTurn.Burrow })
        {
            int stage = stageOf(turn);
            float every = Game.DevourEvery(turn);
            before(turn, 0.6f);
            Run(s, dt, dt * 2f);
            var seen = new HashSet<int>(g.Patches.Keys);
            var times = new List<float>();
            float clock = 0f, due = -1f, worst = 0f, warn = 0f, jaws = 0f, breath = 0f, under = 0f;
            int close = 0, apart = 0, looks = 0, counts = 0;
            Run(s, dt, 12f, () => q.Turn != turn && clock > 1.2f, () =>
            {
                hold(stage);
                clock += dt;
                bool struck = turn == DevourTurn.Bile ? g.Patches.Values.Any(p => p.Kind == PatchKind.Bile && !seen.Contains(p.Id)) : turn == DevourTurn.Jaws ? q.JawsT > jaws : turn == DevourTurn.Inhale ? q.InhaleT > breath
                    : turn == DevourTurn.Burrow ? q.BurrowT > 0f && under <= 0f : q.LungeWarn > warn;
                if (q.Turn == turn && struck)
                {
                    times.Add(q.TurnT);
                    float off = due < 0f ? 9f : Math.Abs(clock - due);
                    worst = Math.Max(worst, off);
                    if (off <= dt * 1.6f) close++;
                }
                due = clock + Math.Max(0f, q.ActT);
                warn = q.LungeWarn; jaws = q.JawsT; breath = q.InhaleT; under = q.BurrowT;
                var c = theirs();
                if (q.Turn == turn && c != null && c.Turn == turn)
                {
                    looks++;
                    float d = Math.Abs(c.ActT - q.ActT);
                    if (every > 0f && Math.Min(d, Math.Abs(every - d)) > 0.15f)
                        apart++;
                    if (c.Fired == q.Fired) counts++;
                }
                foreach (int id in g.Patches.Keys) seen.Add(id);
            });
            g.Patches.Clear();
            Console.WriteLine("  devour strikes {0}: {1}, at {2} s, off by at most {3:0.000} s; the client apart {4} of {5}, its count the same in {6}", turn, times.Count, string.Join(" ", times.Select(t => t.ToString("0.00"))), worst, apart, looks, counts);
            int want = every <= 0f || turn == DevourTurn.Jaws ? 2 : turn == DevourTurn.Bile ? 4 : Game.DevourBites(turn);
            Check(times.Count == want, "its " + turn + " has " + want);
            Check(times.Count > 0 && Math.Abs(times[0] - Game.DevourFirst) < 0.05f, "the first of its " + turn + " comes " + Game.DevourFirst + " s in");
            if (every > 0f)
                Check(close == times.Count, "its clock is right for every one of its " + turn);
            else
                Check(times.Count > 1 && Math.Abs(times[1] - (turn == DevourTurn.Inhale ? Game.InhaleTwo : Game.BurrowTwo)) < 0.15f, "its second " + turn + " comes when its moves expect it");
            Check(looks > 0 && apart <= looks / 20, "a client's clock is the same through its " + turn);
            Check(counts >= looks * 0.8f, "a client knows how many of its " + turn + " it has done");
        }

        // The breather counts down to the next turn's first shots; which turns are either side of this one; where a client thinks it is.
        before(DevourTurn.Spiral, 0.5f);
        Run(s, dt, dt * 2f, null, () => hold(0));
        Check(q.Turn == DevourTurn.Rest && Game.DevourTurnBeside(q, 1) == DevourTurn.Spiral && Math.Abs(q.ShotIn - (q.TurnLen - q.TurnT + Game.DevourFirst * q.ShotEvery / 0.08f)) < 0.05f, "the breather counts down to the spiral's first shots");
        before(DevourTurn.Snap, 0.2f);
        Run(s, dt, 3f, () => q.Turn == DevourTurn.Snap && q.TurnT > 0.25f, () => hold(0));
        var cq = theirs();
        Check(q.Turn == DevourTurn.Snap && q.ShotEvery == 0f && q.ShotIn == 0f, "no shots to count down to while it snaps");
        Check(cq != null && cq.Step == q.Step && Math.Abs(cq.TurnLen - q.TurnLen) < 0.01f, "a client knows where in its round it is, and how long this turn is");
        Check(Game.DevourTurnBeside(q, 1) == DevourTurn.Rest && Game.DevourTurnBeside(q, 2) == DevourTurn.Hungry && Game.DevourTurnBeside(q, -2) == DevourTurn.Spiral, "the turns either side of this one, round the phase's list");
    }
}
