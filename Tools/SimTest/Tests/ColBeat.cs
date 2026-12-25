using System;
using System.Collections.Generic;
using System.Linq;
using Arena;

// The Colossus's countdown to its next blow (ColBeat, Colossus.cs), which its animated moves are timed by (ColMoves.cs): right at any speed it lives at,
// from the breather before a turn on, and the same for a client between snapshots.
static partial class Program
{
    static void ColBeatTest(float dt)
    {
        var flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static;
        var s = StartScripted(dt, 25, 0);
        var g = s[0].Game; var cg = s[1].Game;
        g.Bot = false; cg.Bot = false;
        g.DevSetGod(1, true); g.DevSetGod(2, true);
        Run(s, dt, 15, () => { var e0 = Find(s[0], EnemyType.Colossus); return e0 != null && e0.SpawnT <= 0f && e0.Colossus != null && e0.Colossus.TurnT > 0f; });
        var e = Find(s[0], EnemyType.Colossus); var q = e.Colossus;
        Func<ColossusState> theirs = () => { var o = Find(s[1], EnemyType.Colossus); return o != null ? o.Colossus : null; };
        var rounds = (ColTurn[][])typeof(Game).GetField("ColTurns", flags).GetValue(null);
        Action<int> health = stage => e.Hp = e.MaxHp * new[] { 0.9f, 0.5f, 0.2f, 0.09f }[stage];
        Action<ColTurn, float> before = (turn, breather) =>  // the turn before `turn`, with that long left of it
        {
            int stage = Array.FindIndex(rounds, l => l.Contains(turn)), n = rounds[stage].Length;
            q.Stage = (ColStage)stage; q.Step = (Array.IndexOf(rounds[stage], turn) + n - 1) % n; q.Turn = rounds[stage][q.Step];
            q.TurnT = 0f; q.TurnLen = breather; q.TransT = q.HoldT = q.ChargeWarn = q.ChargeLeft = q.DazeT = 0f; q.Stagger = false; q.ActT = 0.2f; q.Fired = 0;
            q.Rings.Clear(); q.Drops.Clear(); q.Cracks.Clear(); q.Pillars.Clear();
            health(stage);
        };
        var turns = new[] { ColTurn.Stomps, ColTurn.Boulders, ColTurn.Fissures, ColTurn.Rockslide, ColTurn.Aftershocks, ColTurn.LavaStomps, ColTurn.Meteors, ColTurn.Last };
        foreach (bool slowed in new[] { false, true })
            foreach (var turn in turns)
            {
                int stage = Array.FindIndex(rounds, l => l.Contains(turn));
                foreach (var b in g.Bullets.Values.ToList()) b.Life = 0f;
                if (turn == ColTurn.Last)  // (the last stand has no breather before it, and never ends)
                {
                    before(turn, 999f);
                    q.Step = 0; q.Turn = turn; q.ActT = 0.8f;
                }
                else
                    before(turn, 0.8f);
                Run(s, dt, dt * 2f);
                var seen = new HashSet<int>(g.Bullets.Keys); var warned = new HashSet<StompRing>(); var drops = new HashSet<ColDrop>(q.Drops);
                float clock = 0f, due = -1f, worst = 0f, every = 0f; int blows = 0, close = 0, apart = 0, looks = 0, cracks = 0;
                Run(s, dt, turn == ColTurn.Last ? 7f : 8.5f, () => q.Turn == ColTurn.Rest && clock > 1.2f, () =>
                {
                    health(stage);
                    if (slowed)
                        g.Zones[99999] = new Zone { Id = 99999, Kind = ZoneKind.TortoiseOracle, Pos = e.Pos, Radius = 400f, T = 5f, Duration = 5f, Owner = 1 };  // (a Tortoise Oracle's circle on it: a boss at 0.75 speed)
                    q.MeteorT = 9f;  // (the last stand's meteors go by their own clock)
                    g.Players[1].Pos = new V2(300f, 780f); g.Players[2].Pos = new V2(1300f, 780f);
                    clock += dt;
                    var made = g.Bullets.Values.Where(b => b.Source == e.Type && !seen.Contains(b.Id)).ToList();
                    bool ring = q.Rings.Any(r => r.Warn <= 0f && warned.Remove(r));  // (its ring spreads)
                    bool blow = turn == ColTurn.Stomps || turn == ColTurn.LavaStomps || turn == ColTurn.Last ? ring
                        : turn == ColTurn.Boulders ? q.Drops.Any(d => d.Kind == ColDrop.Boulder && !drops.Contains(d))
                        : turn == ColTurn.Meteors ? q.Drops.Any(d => d.Kind == ColDrop.Meteor && !drops.Contains(d))
                        : turn == ColTurn.Fissures ? q.Cracks.Count > cracks
                        : turn == ColTurn.Rockslide ? made.Count(b => b.Kind == Defs.BigShot) >= 8
                        : made.Count(b => b.Kind == Defs.SmallShot) >= 8;
                    if (q.Turn == turn && blow)
                    {
                        blows++; every = q.ShotEvery;
                        float off = due < 0f ? 9f : Math.Abs(clock - due);  // (what it said the tick before)
                        worst = Math.Max(worst, off);
                        if (off <= dt * 1.6f) close++;
                    }
                    due = q.ShotEvery > 0f ? clock + q.ShotIn : -1f;
                    var c = theirs();
                    if (q.Turn == turn && q.ShotEvery > 0f && q.ShotIn < 5f && c != null && c.Turn == turn)
                    {
                        looks++;
                        float d = Math.Abs(c.ShotIn - q.ShotIn);
                        if (Math.Min(d, Math.Abs(q.ShotEvery - d)) > 0.15f) apart++;  // (round the countdown; a snapshot's age off)
                    }
                    foreach (int id in g.Bullets.Keys) seen.Add(id);
                    foreach (var r in q.Rings) if (r.Warn > 0f) warned.Add(r);
                    foreach (var d in q.Drops) drops.Add(d);
                    cracks = q.Cracks.Count;
                });
                Console.WriteLine("  colossus beat {0}{1}: {2} blows, every {3:0.00} s, off by at most {4:0.000} s; the client apart {5} of {6}", turn, slowed ? ", slowed" : "", blows, every, worst, apart, looks);
                Check(blows >= 2 && close == blows, "the countdown is right for every " + turn + " blow" + (slowed ? " while it's slowed" : ""));
                Check(looks > 0 && apart <= looks / 20, "a client counts down to the same " + turn + " blows" + (slowed ? " while it's slowed" : ""));
            }
        g.Zones.Remove(99999);
        // five scars on the floor: the next Fissures turn wakes them one after another, and a client knows it
        before(ColTurn.Fissures, 0.6f);
        for (int k = 0; k < Game.ColMaxCracks; k++)
            q.Cracks.Add(new ColCrack { From = e.Pos, Ang = k * 1.2f, Len = 400f, Max = 400f, State = ColCrack.Dormant });
        Run(s, dt, 0.2f, null, () => health(0));
        float scars = q.ShotEvery;
        Run(s, dt, 2f, () => q.Turn == ColTurn.Fissures && q.TurnT > 0.6f, () => health(0));
        var cq = theirs();
        Check(scars > 0.4f && scars < 0.5f && q.Cycling && cq != null && cq.Cycling, "waking its scars, the beat is the scars', known in the breather, and a client knows it");
        // nothing to count down to in a turn without blows
        before(ColTurn.CaveIn, 0.2f);
        Run(s, dt, 1f, () => q.Turn == ColTurn.CaveIn, () => health(2));
        Run(s, dt, dt * 4f);
        cq = theirs();
        Check(q.Turn == ColTurn.CaveIn && q.ShotEvery == 0f && q.ShotIn == 0f, "nothing to count down to in a cave-in");
        Check(cq != null && cq.Step == q.Step && Math.Abs(cq.TurnLen - q.TurnLen) < 0.01f, "a client knows where in its round it is, and how long this turn is");
        before(ColTurn.CaveIn, 1f);
        Check(Game.ColTurnBeside(q, 1) == ColTurn.CaveIn && Game.ColTurnBeside(q, -1) == ColTurn.Meteors, "the turns either side of a breather, round the phase's list");
    }
}
