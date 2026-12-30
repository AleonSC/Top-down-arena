using System;
using System.Collections.Generic;
using System.Linq;
using Arena;

// Spawn gates, portals and surges (SpawnGates.cs, SpawnPortals.cs, TimedWaves.cs): singles one at a time through scattered gates, portals and sealing them, the surge rhythm.
static partial class Program
{
    static void SpawnPortalsTest(float dt)
    {
        // The surge rhythm: a surge's slice of the window holds well over twice a lull's.
        Func<float, float> slice = c => TimedWaves.Share(c + 0.02f) - TimedWaves.Share(c - 0.02f);
        float surge = slice(TimedWaves.Surges[0]), lull = slice((TimedWaves.Surges[0] + TimedWaves.Surges[1]) / 2f);
        Console.WriteLine("  surge slice {0:0.000}, lull slice {1:0.000}", surge, lull);
        Check(surge > 2f * lull, "a surge brings enemies in much faster than the lull after it");
        Check(TimedWaves.InSurge(TimedWaves.Surges[1]) && !TimedWaves.InSurge(0.43f), "InSurge is true at a surge and false in a lull");

        var flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
        var queueField = typeof(Game).GetField("spawnQueue", flags);

        // A timed wave's singles come in one at a time, each through its own gate, scattered round the arena (SpawnGates.cs).
        TimedWaves.Enabled = true;
        var s = StartScripted(dt, 6, 10);
        var g = s[0].Game;
        Run(s, dt, 30, () => g.State == MatchState.Fighting);
        var gatesAt = new List<V2>();
        var seenFx = new HashSet<Effect>();
        int sameTick = 0, tooClose = 0, burstPortals = 0;
        bool clientSaw = false;
        Run(s, dt, 45, null, () =>
        {
            int fresh = 0;
            foreach (var f in g.Effects)
                if (f.Kind == FxKind.SpawnGate && seenFx.Add(f))
                {
                    fresh++;
                    gatesAt.Add(f.Pos);
                    if (g.Players.Values.Any(pl => pl.Pos.DistanceTo(f.Pos) < SpawnRules.SafeDist - 1f))
                        tooClose++;
                }
            if (fresh > 1)
                sameTick++;
            burstPortals += g.Enemies.Values.Count(e => e.Type == EnemyType.SpawnPortal && !SpawnPortals.IsSquad(e.Phase) && e.Phase != SpawnPortals.Closing) > 0 ? 1 : 0;
            clientSaw |= s[1].Game.Effects.Any(f => f.Kind == FxKind.SpawnGate);
        });
        float step = 0f;
        for (int i = 1; i < gatesAt.Count; i++)
            step += gatesAt[i].DistanceTo(gatesAt[i - 1]);
        step /= Math.Max(1, gatesAt.Count - 1);
        Console.WriteLine("  {0} gates in 45 s, {1:0} px between one and the next on average, {2} too close to a player", gatesAt.Count, step, tooClose);
        Check(gatesAt.Count >= 8, "a timed wave's singles come in through gates");
        Check(sameTick == 0, "one gate at a time, never two in one tick");
        Check(burstPortals == 0, "no burst portals for singles any more");
        Check(tooClose == 0, "no gate opens within the safe distance of a player");
        Check(step > 450f, "the gates scatter: each opens far from the last (" + step.ToString("0") + " px)");
        Check(clientSaw, "the client sees the gates (the Fx message)");

        // A gate can't be stopped: its enemy steps out once it has opened, and it counts as still to come till then.
        Run(s, dt, 30, () => g.State == MatchState.Fighting);
        g.Enemies.Clear();
        ((List<EnemyType>)queueField.GetValue(g)).Clear();
        var wavesOwn = (System.Collections.IList)typeof(Game).GetField("spawnGates", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).GetValue(g);
        Console.WriteLine("  the wave's own gates opening at that moment: {0} (dropped: only the test's gate counts)", wavesOwn.Count);
        wavesOwn.Clear();
        g.OpenSpawnGate(EnemyType.Grunt, new V2(200f, 200f));
        Check(g.SpawnGateCount == 1 && !g.Enemies.Values.Any(e => e.Type == EnemyType.Grunt), "an opening gate holds its enemy");
        Run(s, dt, SpawnGates.OpenTime + 0.1f);
        Check(g.SpawnGateCount == 0 && g.Enemies.Values.Count(e => e.Type == EnemyType.Grunt) == 1, "an open gate lets its one enemy out");

        // A portal lets its whole burst out, then shuts with no reward. (Mid-wave: in an intermission the next wave's
        // ResetPortals would wipe the test portal's cargo.)
        Run(s, dt, 30, () => g.State == MatchState.Fighting);
        g.Enemies.Clear();
        ((List<EnemyType>)queueField.GetValue(g)).Clear();
        int scoreBefore = g.Score;
        var p = g.OpenPortal(new List<EnemyType> { EnemyType.Grunt, EnemyType.Grunt, EnemyType.Grunt }, new V2(200f, 200f));
        Run(s, dt, SpawnPortals.Appear + SpawnPortals.OpenTime + 3 * SpawnPortals.EmitEvery + SpawnPortals.CloseTime + 0.3f);
        int grunts = g.Enemies.Values.Count(e => e.Type == EnemyType.Grunt);
        Check(!g.Enemies.ContainsKey(p.Id) && g.PortalCargoCount() == 0, "an emptied portal shuts");
        Check(grunts + (g.Score - scoreBefore) / Defs.Get(EnemyType.Grunt).Score >= 3, "it let all three grunts out (" + grunts + " still up)");

        // Shot closed early: the rest of the burst never comes.
        g.Enemies.Clear();
        p = g.OpenPortal(new List<EnemyType> { EnemyType.Grunt, EnemyType.Grunt, EnemyType.Grunt, EnemyType.Grunt, EnemyType.Grunt }, new V2(200f, 200f));
        Run(s, dt, 0.4f);
        scoreBefore = g.Score;
        p.Hp = 0f;
        Run(s, dt, 0.1f);
        Check(!g.Enemies.ContainsKey(p.Id), "a portal shot to 0 health dies");
        Check(g.Effects.Any(f => f.Kind == FxKind.PortalSeal), "sealing a portal sends its flash");
        Check(s[1].Game.Effects.Any(f => f.Kind == FxKind.PortalSeal), "the client sees the sealed flash");
        Run(s, dt, 2f);
        Check(g.Enemies.Values.Count(e => e.Type == EnemyType.Grunt) == 0 && g.PortalCargoCount() == 0, "the burst inside a sealed portal is cancelled");
        Check(g.Score - scoreBefore >= 5 * SpawnPortals.SealScore, "sealing it pays out for each enemy it held");

        // A squad's portal: its members hover out over the hatch's petals and come down in front of it, out of reach till they land.
        Run(s, dt, 60, () => g.State == MatchState.Fighting);  // (mid-wave, as above)
        g.Enemies.Clear();
        ((List<EnemyType>)queueField.GetValue(g)).Clear();
        g.Effects.Clear();
        var hatchOf = typeof(Game).GetMethod("OpenSquadPortalAt", flags);
        Func<V2, int, Enemy> hatch = (spot, n) => (Enemy)hatchOf.Invoke(g, new object[] { spot, Enumerable.Repeat(EnemyType.Grunt, n).ToList(), 900, 0, 1 });
        p = hatch(new V2(900f, 450f), 3);
        p.Hp = p.MaxHp = 1e6f;  // (the players shoot at it)
        V2 way = V2.FromAngle(p.Facing);
        float left = -1f, shutAt = -1f, ran = 0f;
        var landing = new Dictionary<int, V2>();
        float slid = 0f;
        bool front = true, clientSpawning = false;
        Run(s, dt, SpawnPortals.Appear + SpawnPortals.SquadOpenTime + 2f * SpawnPortals.SquadHop + SpawnPortals.SquadLinger, null, () =>
        {
            ran += dt;
            foreach (var e in g.Enemies.Values)
            {
                if (e.Type != EnemyType.Grunt || e.SquadId != 900)
                    continue;
                if (!landing.ContainsKey(e.Id))
                {
                    landing[e.Id] = e.Pos;
                    float out_ = (e.Pos - p.Pos).Dot(way);
                    front &= out_ > SpawnPortals.SquadLand - 41f && out_ < SpawnPortals.SquadLand + 1f;
                    left = ran;
                }
                if (e.SpawnT > 0f)
                    slid = Math.Max(slid, e.Pos.DistanceTo(landing[e.Id]));
                Enemy seen;
                clientSpawning |= s[1].Game.Enemies.TryGetValue(e.Id, out seen) && seen.Spawning && seen.Pos.CloserThan(landing[e.Id], 30f);
            }
            if (shutAt < 0f && p.Phase == SpawnPortals.Closing)
                shutAt = ran;
        });
        Check(landing.Count == 3 && front, "a squad's members come down in front of its hatch, clear of the petals (" + landing.Count + " out)");
        Check(slid < 30f, "each stands where it will land through its hop, but for making room for the next (" + slid.ToString("0") + " px)");
        Check(clientSpawning, "the client sees them on their way out, where they will land");
        Check(shutAt - left > SpawnPortals.SquadLinger - 0.1f, string.Format("the hatch stays open till the last one is over its edge ({0:0.00} s)", shutAt - left));

        // And never into a wall, or with one in between, on every floor plan.
        int stuck = 0, landed = 0;
        var landOf = typeof(Game).GetMethod("SquadLanding", flags);
        for (int li = 0; li < Layouts.Count; li++)
        {
            g.DevSetLayout((LayoutId)li);
            var plan = g.ActiveLayout;
            for (int k = 0; k < 40; k++)
            {
                g.Enemies.Clear();
                var q = g.OpenPortal(new List<EnemyType> { EnemyType.Grunt });
                q.Facing = MathX.Tau * k / 40f;
                V2 lands = (V2)landOf.Invoke(g, new object[] { q, 24f });
                landed++;
                if (g.PushOutOfSolids(lands, 23f).DistanceTo(lands) > 0.6f || plan != null && plan.Solids.Any(sd => !(sd.Edge && g.Walled) && Layouts.Inside(sd, (lands + q.Pos) * 0.5f, 0f)))
                    stuck++;
            }
        }
        Check(stuck == 0, stuck + " of " + landed + " landings in or behind a wall");
        g.Enemies.Clear();

        // A portal never opens clipping into a wall, pillar or the arena edge, on every floor plan.
        int clipped = 0, opened = 0;
        for (int li = 0; li < Layouts.Count; li++)
        {
            var lid = (LayoutId)li;
            g.DevSetLayout(lid);
            var lay = g.ActiveLayout;
            for (int k = 0; k < 20; k++)
            {
                g.Enemies.Clear();
                var q = g.OpenPortal(new List<EnemyType> { EnemyType.Grunt });
                opened++;
                bool bad = q.Pos.X < SpawnPortals.Clearance - 1f || q.Pos.Y < SpawnPortals.Clearance - 1f || q.Pos.X > Game.Width - SpawnPortals.Clearance + 1f || q.Pos.Y > Game.Height - SpawnPortals.Clearance + 1f;
                if (lay != null)
                    bad |= lay.Solids.Any(sd => !(sd.Edge && g.Walled) && Layouts.Inside(sd, q.Pos, SpawnPortals.Clearance - 1f));
                if (bad) { clipped++; Console.WriteLine("  clipped: " + lid + " at " + q.Pos.X + "," + q.Pos.Y); }
            }
        }
        g.DevSetLayout(LayoutId.Open);
        g.Enemies.Clear();
        Check(clipped == 0, "portals open clear of walls on every floor plan (" + clipped + " of " + opened + " clipped)");

        // In a surge a portal's Winding is on (its look speeds up), and the client sees it.
        g.Enemies.Clear();
        var clock = typeof(Game).GetField("timedClock", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        Action at = null;
        Action<float> holdAt = x => { at = () => clock.SetValue(g, x * TimedWaves.WindowFor(g.Wave)); at(); };
        p = g.OpenPortal(new List<EnemyType> { EnemyType.Grunt, EnemyType.Grunt, EnemyType.Grunt, EnemyType.Grunt, EnemyType.Grunt }, new V2(200f, 200f));
        holdAt(TimedWaves.Surges[1]);
        Run(s, dt, 0.2f, null, () => at());
        Enemy cp;
        Check(p.Winding && s[1].Game.Enemies.TryGetValue(p.Id, out cp) && cp.Winding, "a portal in a surge is marked busy, host and client");
        holdAt(0.43f);
        Run(s, dt, 0.1f, null, () => at());
        Check(!p.Winding, "out of a surge it calms down");

        TimedWaves.Enabled = false;
    }
}
