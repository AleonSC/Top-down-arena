using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Arena;

// A grown map's corner graph built a slice a tick (Core/LayoutRules.cs RoutedLayout, StepRouteBuild; Dec 2026: the build in one
// frame was a 100-250 ms freeze as rooms came in), and the same graph reused when the map's plan is made anew unchanged.
static partial class Program
{
    static void RouteBuildTest(float dt)
    {
        const BindingFlags F = BindingFlags.NonPublic | BindingFlags.Instance;
        int port = nextPort++;
        var host = HostAs(new Session { AutoStart = 2, StartWave = 3 }, port, false, "Host", Role.Tank);
        var client = JoinAs(port, false, "Friend", Role.Dps);
        WaitForGame(host, client, dt);
        var g = host.Game; var c = client.Game;
        foreach (var gg in new[] { g, c }) gg.Diff.Set(DiffKnob.ArenaExpanding, 1f);
        Func<Game, LayoutDef> steer = x => (LayoutDef)typeof(Game).GetProperty("SteerLayout", F).GetValue(x);
        Func<Game, LayoutDef> plan = x => (LayoutDef)typeof(Game).GetProperty("SteerPlan", F).GetValue(x);
        Func<Game, object> job = x => typeof(Game).GetField("routeJob", F).GetValue(x);
        Func<Game, LayoutDef, float[,]> lines = (x, d) =>
        {
            var cache = (System.Collections.IDictionary)typeof(Game).GetField("plainGraphs", F).GetValue(x);
            var wg = cache.Contains(d) ? cache[d] : null;
            return wg == null ? null : (float[,])wg.GetType().GetField("Direct").GetValue(wg);
        };
        Action<int> tick = count => { for (int i = 0; i < count; i++) { host.Poll(); g.FixedStep(dt, new PlayerInput()); client.Poll(); c.FixedStep(dt, new PlayerInput()); } };

        // The core alone: small, built at once.
        UseMap(new[] { g, c }, Expansion.GridCore());
        for (int i = 0; i < 1200 && plan(g) == null; i++)
            tick(1);  // (until the run is on its map)
        var small = plan(g);
        Check(small != null && steer(g) == small && job(g) == null, "a small map's graph is built at once: steering uses it straight away (" + (small == null ? 0 : small.Waypoints.Length) + " corners)");

        // Grown: the new plan builds a slice a tick while steering keeps to the last one.
        UseMap(new[] { g, c }, GridMap(PieceShape.TriI, PieceShape.TetT, PieceShape.TetL, PieceShape.TriL, PieceShape.TetO, PieceShape.Domino, PieceShape.TetS));
        var big = plan(g);
        int n = big.Waypoints.Length;
        long pairs = (long)n * (n - 1) / 2;
        Check(big != small && steer(g) == small && job(g) != null, "a grown map (" + n + " corners, " + pairs + " lines): steering keeps to the last map while its graph builds");
        int ticks = 0;
        while (steer(g) != big && ticks < 600) { tick(1); ticks++; }
        Console.WriteLine("  built over " + ticks + " ticks (" + pairs / Math.Max(1, ticks) + " lines a tick)");
        Check(steer(g) == big && job(g) == null, "and steering takes it up once built");
        Check(ticks > 1 && ticks <= pairs / 15000 + 3, "over several ticks, not one (" + ticks + ")");

        // The sliced build is the one-go build, and every line is the walls' own answer.
        var sliced = lines(g, big);
        var jt = typeof(Game).GetNestedType("GraphJob", BindingFlags.NonPublic);
        var oneJob = Activator.CreateInstance(jt, new object[] { g, big });
        jt.GetMethod("Step").Invoke(oneJob, new object[] { int.MaxValue });
        var oneGo = (float[,])jt.GetField("Dist").GetValue(oneJob);
        int differ = 0, wrong = 0;
        var rnd = new Random(5);
        for (int i = 0; i < n; i++)
            for (int j = 0; j < n; j++)
                if (sliced[i, j] != oneGo[i, j])
                    differ++;
        for (int k = 0; k < 4000; k++)
        {
            int i = rnd.Next(n), j = rnd.Next(n);
            if (i == j) continue;
            V2 a = big.Waypoints[i], b = big.Waypoints[j];
            bool blocked = big.Solids.Any(s => !s.Edge && Game.SolidBlocks(s, a, b, 16f));  // (LayoutRules.cs NarrowR)
            bool narrow = !blocked && big.Solids.Any(s => !s.Edge && Game.SolidBlocks(s, a, b, 22f));  // (GraphR: a narrow line, stored negative)
            if ((blocked != (sliced[i, j] == float.MaxValue) || !blocked && narrow != (sliced[i, j] < 0f)) && g.CurrentWorld.OneWays.Length == 0)
                wrong++;
        }
        Check(differ == 0, "the sliced graph is the one-go graph (" + differ + " lines differ)");
        Check(wrong == 0, "4000 random lines are blocked, or narrow, exactly when a wall is in the way (" + wrong + " wrong)");

        // The same map made anew (a new world, the same walls): its graph is reused, nothing builds.
        typeof(Game).GetField("expWorld", F).SetValue(g, null);
        var again = plan(g);
        Check(again != big && steer(g) == again && job(g) == null, "the same map's plan made anew: its graph is reused, no build");

        // A run reset forgets the old map: the next map builds at once instead of steering on the last run's.
        typeof(Game).GetMethod("ForgetRoutes", F).Invoke(g, null);
        UseMap(new[] { g, c }, GridMap(PieceShape.TetT, PieceShape.TetL));
        var next = plan(g);
        Check(steer(g) == next && job(g) == null, "after a reset the next map's graph is built at once (nothing to steer on meanwhile)");
    }
}
