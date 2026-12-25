using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Arena;

// Rioters and veteran Guards chasing you round a Grid map of hand-made rooms (owner Dec 5: Guards paced back and forth with
// you behind a wall). A veteran Guard (Campaign wave 6+) heads for a point beside you, set sideways to its own heading: through
// a wall that point landed in the next room and swung as it walked. Now it flanks only with you in sight (WardenFaction.cs
// GuardFlank). Every walker spawned within 900 px of you must reach you within 20 s.
static partial class Program
{
    static void GuardSteerTest(float dt)
    {
        var flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Static;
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
        var rng = new Random(7);
        Game.TestFlank = true;
        try
        {
            for (int lay = 0; lay < CellLayouts.All.Length; lay++)
                for (int rot = 0; rot < 4; rot++)
                    g.DevTestCells(PieceShape.Mono, 0, new[] { new CellLayouts.CellPlan { Layout = lay, Rot = rot } });
            for (int f = 0; f < 30; f++) Step(host, dt);
            var d = g.ActiveLayout;
            float x0 = g.Expanded.Min(r => r.X), y0 = g.Expanded.Min(r => r.Y), x1 = g.Expanded.Max(r => r.X1), y1 = g.Expanded.Max(r => r.Y1);
            Func<V2, bool> inRoom = q => g.Expanded.Any(r => q.X > r.X + 30 && q.X < r.X1 - 30 && q.Y > r.Y + 30 && q.Y < r.Y1 - 30);
            Func<V2, float, bool> free = (q, pad) => inRoom(q) && d.Solids.All(s => !Layouts.Inside(s, q, pad)) && g.PitAt(q, pad) < 0;
            var types = new[] { EnemyType.Rioter, EnemyType.Guard };
            int total = 0, corner = 0, straight = 0, routeOk = 0;
            g.DevPaths = true;  // (F1 PATHS: DevPaths.cs)
            var pts = new List<V2>();
            var lost = new List<string>();
            for (int trial = 0; trial < 40; trial++)
            {
                spawnQueue.Clear(); squadQueue.Clear();
                foreach (var e in g.Enemies.Values) e.Hp = 0f;
                for (int f = 0; f < 3; f++) Step(host, dt);
                V2 at;
                do at = new V2(x0 + (float)rng.NextDouble() * (x1 - x0), y0 + (float)rng.NextDouble() * (y1 - y0)); while (!free(at, 30f));
                var pack = new List<Enemy>();
                for (int t = 0; t < 20000 && pack.Count < 16; t++)
                {
                    var from = new V2(at.X - 900 + (float)rng.NextDouble() * 1800, at.Y - 900 + (float)rng.NextDouble() * 1800);
                    if (!free(from, 18f) || from.CloserThan(at, 200f)) continue;
                    var w = (Enemy)spawnEnemyAt.Invoke(g, new object[] { types[pack.Count % 2], from, 0f, 0, false });
                    w.SpawnT = 0f; w.Hp = w.MaxHp = 99999f;
                    pack.Add(w);
                }
                for (int f = 0; f < 60 * 20; f++)
                {
                    g.Me.Pos = at;
                    spawnQueue.Clear();
                    Step(host, dt);
                    if (trial == 0 && f % 30 == 0)
                        foreach (var e in pack)
                        {
                            Game.DevPathMode mode;
                            if (!g.DevPathOf(e, pts, out mode)) continue;
                            if (mode == Game.DevPathMode.Corner) corner++;
                            if (mode == Game.DevPathMode.Straight) straight++;
                            if (pts.Count >= 2 && pts[0].CloserThan(e.Pos, 0.1f) && pts[pts.Count - 1].CloserThan(at, 200f) && (mode != Game.DevPathMode.Corner || pts.Count >= 3)) routeOk++;
                        }
                }
                foreach (var e in pack)
                {
                    total++;
                    if (e.Pos.FartherThan(at, 200f))
                        lost.Add(e.Type + " at " + (int)e.Pos.X + "," + (int)e.Pos.Y + ", you at " + (int)at.X + "," + (int)at.Y);
                }
            }
            g.DevPaths = false;
            Check(corner > 20 && straight > 20 && routeOk >= (corner + straight) * 9 / 10, "F1 PATHS notes each walker's route: round corners (" + corner + ") or straight (" + straight + "), from its body to near you (" + routeOk + ")");
            Check(total >= 500 && lost.Count == 0, "every Rioter and veteran Guard reaches you round the hand-made rooms' walls (" + lost.Count + " of " + total + " didn't" + (lost.Count > 0 ? ": " + lost[0] : "") + ")");
        }
        finally { Game.TestFlank = false; }
    }
}
