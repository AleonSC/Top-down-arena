using System;
using System.Collections.Generic;
using System.Linq;
using Arena;

// The Eclipse's countdowns (EclipseBeat, Eclipse.cs), which its animated moves are timed by (EclipseMoves.cs): to its next shots, flares, rings of shadow and strikes, right at
// any fire rate and while it's slowed, and which way its spirals' streams leave; when it flashes, its beams go live and its disk comes out; its moon's shots; the same for a client.
static partial class Program
{
    static void EclipseBeatTest(float dt)
    {
        var flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.Instance;
        var s = StartScripted(dt, 50, 0);
        var g = s[0].Game; var cg = s[1].Game;
        g.Bot = false; cg.Bot = false;
        g.DevSetGod(1, true); g.DevSetGod(2, true);
        Run(s, dt, 15, () => { var e0 = Find(s[0], EnemyType.Eclipse); return e0 != null && e0.SpawnT <= 0f && e0.Eclipse != null && e0.Eclipse.TurnT > 0f; });
        var e = Find(s[0], EnemyType.Eclipse); var q = e.Eclipse;
        Func<EclipseState> theirs = () => { var o = Find(s[1], EnemyType.Eclipse); return o != null ? o.Eclipse : null; };
        var rounds = (EclipseTurn[][])typeof(Game).GetField("EclipseTurns", flags).GetValue(null);
        var enter = typeof(Game).GetMethod("EnterEclipseStage", flags);
        Action hold = () =>  // its health inside the phase, the players out of its way
        {
            e.Hp = e.MaxHp * new[] { 0.9f, 0.7f, 0.5f, 0.3f, 0.12f, 0.04f }[(int)q.Stage];
            g.Players[1].Pos = new V2(300f, 780f); g.Players[2].Pos = new V2(1300f, 780f);
        };
        Action<EclipseTurn, float> before = (turn, breather) =>  // the breather before `turn`, with that long left of it (Totality has only the one: that, begun)
        {
            int stage = Array.FindIndex(rounds, l => l.Contains(turn)), n = rounds[stage].Length;
            foreach (var b in g.Bullets.Values.ToList()) b.Life = 0f;
            g.Hazards.Clear(); q.Flares.Clear(); q.Rings.Clear();
            enter.Invoke(g, new object[] { e, (EclipseStage)stage });
            foreach (int id in g.Enemies.Keys.Where(k => k != e.Id).ToList()) g.Enemies.Remove(id);  // (its court)
            if (turn != EclipseTurn.Totality)
            {
                q.Step = (Array.IndexOf(rounds[stage], turn) + n - 1) % n; q.Turn = rounds[stage][q.Step];
                q.TurnT = 0f; q.TurnLen = breather; q.FlashT = 0f; q.FlashLeft = 0; q.SweepOn = 0; q.DiskT = -1f;
            }
            hold();
        };
        // At the plain fire rate, at 1.6 times it, and in a Tortoise Oracle's circle (a boss at 0.75 speed): every turn that has a beat, and the breathers' volleys.
        foreach (string how in new[] { "x1", "x1.6", "slowed" })
        {
            bool slowed = how == "slowed";
            g.Diff.Set(DiffKnob.FireRate, how == "x1.6" ? 1.6f : 1f);
            foreach (var turn in new[] { EclipseTurn.Spiral, EclipseTurn.CoronaRings, EclipseTurn.Flares, EclipseTurn.LunarWake, EclipseTurn.Gravity, EclipseTurn.Crescents, EclipseTurn.ClosingUmbra, EclipseTurn.DarkSpiral,
                EclipseTurn.EchoColossus, EclipseTurn.EchoHerald, EclipseTurn.FranticSpiral, EclipseTurn.SolarStorm, EclipseTurn.Totality, EclipseTurn.Rest })
            {
                bool rest = turn == EclipseTurn.Rest, spins = Game.EclipseSpiralTurn(turn, 0f) != 0f;
                before(rest ? EclipseTurn.EchoLich : turn, rest ? 3.6f : 0.5f);  // (the Echoes' breather: a ring of 24)
                Run(s, dt, dt * 2f);
                var seen = new HashSet<object>(g.Bullets.Values.Cast<object>().Concat(g.Hazards.Values).Concat(q.Flares).Concat(q.Rings));
                float clock = 0f, due = -1f, worst = 0f, every = 0f;
                int beats = 0, close = 0, apart = 0, looks = 0, along = 0;
                Run(s, dt, turn == EclipseTurn.ClosingUmbra ? 6.5f : turn == EclipseTurn.Flares || turn == EclipseTurn.SolarStorm || turn == EclipseTurn.EchoColossus || turn == EclipseTurn.Totality ? 5f : 3.5f, () => q.Turn != turn && clock > 1f, () =>
                {
                    hold();
                    if (slowed)
                        g.Zones[99999] = new Zone { Id = 99999, Kind = ZoneKind.TortoiseOracle, Pos = e.Pos, Radius = 400f, T = 5f, Duration = 5f, Owner = 1 };
                    clock += dt;
                    var shots = g.Bullets.Values.Where(b => b.Source == e.Type && !seen.Contains(b)).ToList();
                    var own = shots.Where(b => b.Pos.CloserThan(e.Pos, 120f)).ToList();  // (the rest are its moon's)
                    bool beat = turn == EclipseTurn.Flares || turn == EclipseTurn.SolarStorm ? q.Flares.Any(f => !seen.Contains(f)) : turn == EclipseTurn.ClosingUmbra ? q.Rings.Any(r => !seen.Contains(r))
                        : turn == EclipseTurn.EchoHerald ? g.Hazards.Values.Any(h => !seen.Contains(h)) : turn == EclipseTurn.LunarWake ? shots.Count > 0 : own.Count > 0;
                    if (q.Turn == turn && beat)
                    {
                        beats++; every = q.ShotEvery;
                        float off = due < 0f ? 9f : Math.Abs(clock - due);  // (what it said the tick before)
                        worst = Math.Max(worst, off);
                        if (off <= dt * 1.6f) close++;
                        if (own.Any(b => Math.Abs(MathX.WrapPi(b.Vel.Angle - q.Arm)) < 0.18f)) along++;
                    }
                    due = q.ShotEvery > 0f ? clock + q.ShotIn : -1f;
                    var c = theirs();
                    if (q.Turn == turn && q.ShotEvery > 0f && q.ShotIn < 50f && c != null && c.Turn == turn && q.TurnT > 0.2f)
                    {
                        looks++;
                        float d = Math.Abs(c.ShotIn - q.ShotIn);
                        if (spins && Math.Abs(MathX.WrapPi(c.Arm - q.Arm)) > 0.6f || Math.Min(d, Math.Abs(q.ShotEvery - d)) > 0.15f)
                            apart++;  // (round the countdown; a snapshot's age off)
                    }
                    foreach (var o in g.Bullets.Values.Cast<object>().Concat(g.Hazards.Values).Concat(q.Flares).Concat(q.Rings)) seen.Add(o);
                });
                Console.WriteLine("  eclipse beat {0}, {1}: {2}, every {3:0.000} s, off by at most {4:0.000} s; the client apart {5} of {6}{7}", turn, how, beats, every, worst, apart, looks, spins ? "; " + along + " along its arm" : "");
                Check(beats >= 2 && close == beats, "the countdown is right for every " + turn + ", " + how);
                Check(looks > 0 && apart <= looks / 20, "a client is as far into the " + turn + ", " + how);
                if (spins)
                    Check(along == beats, "its " + turn + "'s first stream leaves the way its crown is turned, " + how);
            }
        }
        g.Diff.Set(DiffKnob.FireRate, 1f);
        g.Zones.Remove(99999);

        // What goes by its own clock: the flashes, the Lich echo's beams, the Singularity echo's disk.
        foreach (var turn in new[] { EclipseTurn.Flash, EclipseTurn.ShadowNova, EclipseTurn.EchoLich, EclipseTurn.EchoSingularity })
        {
            before(turn, 0.4f);
            Run(s, dt, dt * 2f);
            var times = new List<float>();
            float flash = 0f, disk = -1f, clock = 0f;
            int beams = 0, looks = 0, apart = 0;
            Run(s, dt, 7f, () => q.Turn != turn && clock > 1f, () =>
            {
                hold();
                clock += dt;
                if (q.Turn == turn && (flash > 0f && (q.FlashT <= 0f || q.FlashT > flash) || q.SweepOn == 2 && beams == 1 || q.DiskT >= 0f && disk < 0f))
                    times.Add(q.TurnT);
                flash = q.FlashT; beams = q.SweepOn; disk = q.DiskT;
                var c = theirs();
                if (q.Turn == turn && c != null && c.Turn == turn && q.TurnT > 0.2f)
                {
                    looks++;
                    if (Math.Abs(c.TurnT - q.TurnT) > 0.15f) apart++;
                }
            });
            var want = turn == EclipseTurn.Flash ? new[] { Game.FlashCharge } : turn == EclipseTurn.ShadowNova ? new[] { Game.NovaFirst, Game.NovaFirst + Game.NovaSecond } : turn == EclipseTurn.EchoLich ? new[] { Game.EclipseFirst + Game.EchoSweepWarn } : new[] { Game.EclipseFirst };
            Console.WriteLine("  eclipse {0}: at {1} s; the client apart {2} of {3}", turn, string.Join(" ", times.Select(t => t.ToString("0.00"))), apart, looks);
            Check(times.Count == want.Length && times.Zip(want, (a, b) => Math.Abs(a - b)).All(d => d < 0.05f), "its " + turn + " comes when its moves expect it");
            Check(looks > 0 && apart <= looks / 20, "a client is as far into its " + turn);
        }

        // Its moon's shots; the breather's next turn; where a client thinks it is.
        before(EclipseTurn.EchoLich, 5f);
        float fires = -1f, wrong = 0f, now = 0f; int fired = 0, same = 0, seenBy = 0;
        Run(s, dt, 4.6f, null, () =>
        {
            hold();
            now += dt;
            if (fires > 0f && q.MoonFireT > fires) { fired++; wrong = Math.Max(wrong, fires); }
            fires = q.MoonFireT;
            var c = theirs();
            if (c != null && c.Turn == q.Turn && now > 0.3f) { seenBy++; float d = Math.Abs(c.MoonFireT - q.MoonFireT); if (Math.Min(d, Math.Abs(Game.EclipseMoonFire - d)) < 0.15f) same++; }
        });
        Check(fired >= 2 && wrong <= dt * 1.6f && seenBy > 0 && same >= seenBy * 0.95f, "its moon's next shots are counted down to, on a client too");
        before(EclipseTurn.Crescents, 0.5f);
        Run(s, dt, dt * 2f, null, hold);
        Check(q.Turn == EclipseTurn.Rest && Game.EclipseTurnBeside(q, 1) == EclipseTurn.Crescents && q.ShotEvery == 0f, "no volley to count down to in the dark's breathers");
        Run(s, dt, 3f, () => q.Turn == EclipseTurn.Crescents && q.TurnT > 0.25f, hold);
        var cq = theirs();
        Check(cq != null && cq.Step == q.Step && Math.Abs(cq.TurnLen - q.TurnLen) < 0.01f, "a client knows where in its round it is, and how long this turn is");
        Check(Game.EclipseTurnBeside(q, 1) == EclipseTurn.Rest && Game.EclipseTurnBeside(q, 2) == EclipseTurn.ClosingUmbra && Game.EclipseTurnBeside(q, -2) == EclipseTurn.DarkSpiral, "the turns either side of this one, round the phase's list");
    }
}
