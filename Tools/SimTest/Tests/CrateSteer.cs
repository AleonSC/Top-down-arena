using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Arena;

// Enemies walking round the core plans' walls and crates together (owner Dec 2: enemies stuck at a crate stack between two
// walls). Crates bridging two walls count as wall for the wall router (CrateSeals.cs); the rest stay PropRoute.cs's job.
static partial class Program
{
    static void CrateSteerTest(float dt)
    {
        var flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
        var spawnEnemyAt = typeof(Game).GetMethod("SpawnEnemyAt", flags);
        int port = nextPort++;
        var host = HostAs(new Session { AutoStart = 1 }, port, false, "Host", Role.Tank, 0, 0);
        var g = host.Game;
        host.StartMatch();
        for (int f = 0; f < 60 * 8 && g.State != MatchState.Fighting; f++) Step(host, dt);
        g.Bot = false;
        g.Diff.Set(DiffKnob.ArenaExpanding, 1f); g.Expanded.Clear(); g.Nodes.Clear(); g.ExpandOpen = true;
        for (int f = 0; f < 60 * 3; f++) Step(host, dt);  // (the core goes up, the first enemies come)
        g.DevSetGod(g.MyId, true);
        var spawnQueue = (IList)typeof(Game).GetField("spawnQueue", flags).GetValue(g);
        var squadQueue = (IList)typeof(Game).GetField("squadQueue", flags).GetValue(g);
        var sealBoxes = typeof(Game).GetField("sealBoxes", flags);
        var rng = new Random(11);
        int tried = 0, reached = 0, sealing = 0;
        var stuckAt = new List<string>();
        foreach (var l in CoreLayouts.All)
        {
            if (g.DevTestCore(l.Id) != "") { Check(false, "TEST puts down core plan " + l.Name); return; }
            Step(host, dt);
            var d = g.ActiveLayout;
            V2 lo = CoreLayouts.InnerMin, hi = CoreLayouts.InnerMax;
            Func<V2> spot = () =>
            {
                for (int t = 0; t < 400; t++)
                {
                    var q = new V2(lo.X + 40f + (float)rng.NextDouble() * (hi.X - lo.X - 80f), lo.Y + 40f + (float)rng.NextDouble() * (hi.Y - lo.Y - 80f));
                    if (d.Solids.All(s => !Layouts.Inside(s, q, 34f)) && g.Props.Values.All(p => !Game.PropCovers(p, q, 34f)))
                        return q;
                }
                return (lo + hi) * 0.5f;
            };
            for (int trip = 0; trip < 6; trip++)
            {
                spawnQueue.Clear(); squadQueue.Clear();
                foreach (var e in g.Enemies.Values) e.Hp = 0f;
                Step(host, dt);
                V2 at = spot();
                var walkers = new List<Enemy>();
                while (walkers.Count < 3)  // (three: with more, the rest wait their turn round you)
                {
                    V2 from = spot();
                    if (from.CloserThan(at, 250f)) continue;
                    var w = (Enemy)spawnEnemyAt.Invoke(g, new object[] { EnemyType.Brute, from, 0f, 0, false });
                    w.SpawnT = 0f; w.Hp = w.MaxHp = 99999f;
                    walkers.Add(w);
                }
                var best = walkers.ToDictionary(w => w.Id, w => 9999f);
                for (int f = 0; f < 60 * 40 && best.Values.Any(v => v >= 110f); f++)
                {
                    g.Me.Pos = at;
                    spawnQueue.Clear();
                    Step(host, dt);
                    foreach (var w in walkers) best[w.Id] = Math.Min(best[w.Id], w.Pos.DistanceTo(at));
                }
                foreach (var w in walkers)
                {
                    tried++;
                    if (best[w.Id] < 110f) reached++;
                    else stuckAt.Add(l.Name + " " + (int)w.Pos.X + "," + (int)w.Pos.Y + " to " + (int)at.X + "," + (int)at.Y);
                }
            }
            sealing += ((Solid[])sealBoxes.GetValue(g)).Length;
        }
        foreach (var s in stuckAt.Take(8)) Console.WriteLine("  stuck: " + s);
        Check(sealing > 0, "some core plans' crates bridge two walls and count as wall for steering (" + sealing + " crates)");
        Check(reached >= tried - 1, "walkers reach you round the walls and crates of every core plan (" + reached + " of " + tried + ")");
    }
}
