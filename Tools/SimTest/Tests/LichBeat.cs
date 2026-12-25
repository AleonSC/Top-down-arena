using System;
using System.Collections.Generic;
using System.Linq;
using Arena;

// The Lich's countdown to its next volley (LichBeat, Lich.cs), which its animated moves are timed by (LichMoves.cs): right at any fire rate and while it's slowed, the
// same for a client between snapshots; which way its storm's streams leave and its soul beam will swing, and when the Final Rite's fans leave and its dead rise.
static partial class Program
{
    static void LichBeatTest(float dt)
    {
        var flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static;
        var s = StartScripted(dt, 35, 0);
        var g = s[0].Game; var cg = s[1].Game;
        g.Bot = false; cg.Bot = false;
        g.DevSetGod(1, true); g.DevSetGod(2, true);
        Run(s, dt, 15, () => { var e0 = Find(s[0], EnemyType.Lich); return e0 != null && e0.SpawnT <= 0f && e0.Lich != null && e0.Lich.TurnT > 0f; });
        var e = Find(s[0], EnemyType.Lich); var q = e.Lich;
        Func<LichState> theirs = () => { var o = Find(s[1], EnemyType.Lich); return o != null ? o.Lich : null; };
        var rounds = (LichTurn[][])typeof(Game).GetField("LichTurns", flags).GetValue(null);
        float step = (float)typeof(Game).GetField("LichStormTurn", flags).GetValue(null);  // (its storm turns that much a shot)
        var begin = typeof(Game).GetMethod("NextLichTurn", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        Action<int> health = stage => e.Hp = e.MaxHp * new[] { 0.9f, 0.5f, 0.2f, 0.09f }[stage];
        Action<LichTurn, float> before = (turn, breather) =>  // the turn before `turn`, with that long left of it (the Final Rite has only the one: that, begun)
        {
            int stage = Array.FindIndex(rounds, l => l.Contains(turn)), n = rounds[stage].Length;
            q.Stage = (LichStage)stage; q.Step = (Array.IndexOf(rounds[stage], turn) + n - 1) % n; q.Turn = rounds[stage][q.Step];
            q.TurnT = 0f; q.TurnLen = breather; q.TransT = q.FadeT = 0f; q.SweepOn = 0; q.Fired = 99;
            q.Prisons.Clear(); q.Spirits.Clear();
            if (turn == LichTurn.Rite)
                begin.Invoke(g, new object[] { e, q });
            health(stage);
        };
        // At the plain fire rate, at 1.6 times it, and in a Tortoise Oracle's circle (a boss at 0.75 speed).
        foreach (string how in new[] { "x1", "x1.6", "slowed" })
        {
            bool slowed = how == "slowed";
            g.Diff.Set(DiffKnob.FireRate, how == "x1.6" ? 1.6f : 1f);
            foreach (var turn in new[] { LichTurn.Fans, LichTurn.Rings, LichTurn.Hop, LichTurn.Hands, LichTurn.Storm, LichTurn.Rite })
            {
                int stage = Array.FindIndex(rounds, l => l.Contains(turn));
                foreach (var b in g.Bullets.Values.ToList()) b.Life = 0f;
                before(turn, 0.8f);
                Run(s, dt, dt * 2f);
                var seen = new HashSet<int>(g.Bullets.Keys);
                var stirred = new HashSet<int>(g.Hazards.Keys);
                float clock = 0f, due = -1f, arm = 0f, worst = 0f, every = 0f, dead = -1f, ringAt = -1f, half = 0f, late = 0f;
                int volleys = 0, close = 0, apart = 0, looks = 0, turned = 0, streams = 0, rises = 0, risen = 0, fans = 0;
                Run(s, dt, turn == LichTurn.Rite ? 9f : 9.5f, () => q.Turn != turn && clock > 1.4f, () =>
                {
                    health(stage);
                    if (slowed)
                        g.Zones[99999] = new Zone { Id = 99999, Kind = ZoneKind.TortoiseOracle, Pos = e.Pos, Radius = 400f, T = 5f, Duration = 5f, Owner = 1 };
                    g.Players[1].Pos = new V2(300f, 780f); g.Players[2].Pos = new V2(1300f, 780f);
                    clock += dt;
                    var made = g.Bullets.Values.Where(b => b.Source == e.Type && !seen.Contains(b.Id)).ToList();
                    var volley = made.Where(b => b.Kind == (turn == LichTurn.Fans ? Defs.PierceShot : turn == LichTurn.Storm ? Defs.SmallShot : Defs.BigShot)).ToList();
                    bool stir = g.Hazards.Values.Any(h => h.Kind == Game.HazardHand && !stirred.Contains(h.Id)), rose = g.Enemies.Values.Any(o => o.Type == EnemyType.Grunt);
                    if (q.Turn == turn && (turn == LichTurn.Hands ? stir : volley.Count > 0))
                    {
                        volleys++; every = q.ShotEvery;
                        float off = due < 0f ? 9f : Math.Abs(clock - due);  // (what it said the tick before)
                        worst = Math.Max(worst, off);
                        if (off <= dt * 1.6f) close++;
                        if (turn == LichTurn.Storm)
                        {
                            streams++;
                            if (volley.Count == 2 && Math.Abs(MathX.WrapPi((volley[0].Vel.Angle - arm) * 2f) / 2f) < 0.02f) turned++;  // (either of the two)
                        }
                        if (turn == LichTurn.Rite)
                        {
                            ringAt = clock; half = every / 2f;
                        }
                    }
                    if (turn == LichTurn.Rite && ringAt >= 0f && made.Any(b => b.Kind == Defs.PierceShot))  // (its fans: a lane's warning after the ring, and after half a round)
                    {
                        fans++;
                        float since = clock - ringAt - Game.RedWarnTime;
                        late = Math.Max(late, Math.Min(Math.Abs(since), Math.Abs(since - half)));
                    }
                    if (turn == LichTurn.Rite && rose)
                    {
                        rises++;
                        if (dead >= 0f && Math.Abs(clock - dead) <= dt * 1.6f) risen++;
                    }
                    foreach (var o in g.Enemies.Values.Where(o => o.Type == EnemyType.Grunt).ToList()) g.Enemies.Remove(o.Id);  // (so there's always room for more)
                    due = q.ShotEvery > 0f ? clock + q.ShotIn : -1f; dead = clock + q.RiseIn;
                    arm = q.Arm + (q.ShotEvery > 0f ? (q.TurnT + Math.Max(1f, (float)Math.Ceiling(q.ShotIn / dt - 0.001f)) * dt * (slowed ? 0.75f : 1f) < q.TurnLen / 2f ? step : -step) * q.ShotIn / q.ShotEvery : 0f);
                    var c = theirs();
                    if (q.Turn == turn && q.ShotEvery > 0f && c != null && c.Turn == turn)
                    {
                        looks++;
                        float d = Math.Abs(c.ShotIn - q.ShotIn);
                        if (turn == LichTurn.Storm ? Math.Abs(MathX.WrapPi((c.Arm - q.Arm) * 2f) / 2f) > 0.45f  // (its shots come too fast to tell one from the next: its streams)
                            : Math.Min(d, Math.Abs(q.ShotEvery - d)) > 0.15f || turn == LichTurn.Rite && Math.Min(Math.Abs(c.RiseIn - q.RiseIn), Math.Abs(6f - Math.Abs(c.RiseIn - q.RiseIn))) > 0.15f)
                            apart++;  // (round the countdown; a snapshot's age off)
                    }
                    foreach (int id in g.Bullets.Keys) seen.Add(id);
                    foreach (int id in g.Hazards.Keys) stirred.Add(id);
                });
                Console.WriteLine("  lich beat {0}, {1}: {2} volleys, every {3:0.00} s, off by at most {4:0.000} s; the client apart {5} of {6}{7}{8}", turn, how, volleys, every, worst, apart, looks,
                    turn == LichTurn.Storm ? "; " + turned + " of " + streams + " streams foretold" : "", turn == LichTurn.Rite ? string.Format("; {0} fans, at most {1:0.000} s late; {2} of {3} risings foretold", fans, late, risen, rises) : "");
                Check(volleys >= (turn == LichTurn.Hop || turn == LichTurn.Rings || turn == LichTurn.Rite ? 3 : 4) && close == volleys, "the countdown is right for every " + turn + " volley, " + how);
                Check(looks > 0 && apart <= looks / 20, "a client counts down to the same " + turn + " volleys, " + how);
                if (turn == LichTurn.Storm)
                    Check(streams > 20 && turned == streams, "which way the storm's streams leave is known before they do, " + how);
                if (turn == LichTurn.Rite)
                {
                    Check(fans >= 4 && late < 0.09f, "the Final Rite's fans leave a lane's warning after its ring, and after half a round, " + how);
                    Check(rises >= 1 && risen == rises, "when the dead rise is known before they do, " + how);
                }
            }
        }
        g.Diff.Set(DiffKnob.FireRate, 1f);
        g.Zones.Remove(99999);

        // The soul beam: which way it will swing, from the moment its line shows.
        int told = 0, went = 0, sweeps = 0;
        for (int round = 0; round < 3; round++)
        {
            before(LichTurn.Sweep, 0.1f);
            byte on = 0; float from = 0f, dir = 0f; bool knew = false, moved = false;
            Run(s, dt, 7f, () => q.Turn == LichTurn.Rest && q.TurnT > 0.2f && sweeps > round * 2, () =>
            {
                health(1);
                if (q.SweepOn == 1 && on == 0)
                {
                    sweeps++; from = q.SweepA; dir = q.SweepDir; knew = moved = false;
                }
                var c = theirs();
                if (q.SweepOn == 1 && !knew && c != null && c.SweepOn == 1 && c.SweepDir == dir)
                {
                    knew = true; told++;
                }
                if (q.SweepOn == 2 && !moved && Math.Abs(q.SweepA - from) > 0.5f)
                {
                    moved = true;
                    if (Math.Sign(q.SweepA - from) == Math.Sign(dir)) went++;
                }
                on = q.SweepOn;
            });
        }
        Console.WriteLine("  lich beam: {0} sweeps, {1} known to the client while its line shows, {2} that way", sweeps, told, went);
        Check(sweeps >= 4 && told == sweeps && went == sweeps, "a client knows which way the soul beam will swing before it fires");

        // Nothing to count down to in a turn without volleys.
        before(LichTurn.Prison, 0.2f);
        Run(s, dt, 3f, () => q.Turn == LichTurn.Prison && q.TurnT > 0.3f, () => health(1));
        var cq = theirs();
        Check(q.Turn == LichTurn.Prison && q.ShotEvery == 0f && q.ShotIn == 0f, "nothing to count down to while its prisons rise");
        Check(cq != null && cq.Step == q.Step && Math.Abs(cq.TurnLen - q.TurnLen) < 0.01f, "a client knows where in its round it is, and how long this turn is");
        Check(Game.LichTurnBeside(q, 1) == LichTurn.Rest && Game.LichTurnBeside(q, 2) == LichTurn.Spirits && Game.LichTurnBeside(q, -2) == LichTurn.Sweep, "the turns either side of this one, round the phase's list");
    }
}
