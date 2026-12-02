using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Arena;

// The Rioters' flank sprint (FlankSprint.cs): a pack bunched up at one mouth of the corridor you stand in sends a few
// round to the other mouth at a run; with a crate sealing the far side, nobody goes.
static partial class Program
{
    static void FlankSprintTest(float dt)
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
        for (int f = 0; f < 60 * 3 && g.Expanded.Count != 4; f++) Step(host, dt);
        g.DevSetGod(g.MyId, true);
        var spawnQueue = (IList)typeof(Game).GetField("spawnQueue", flags).GetValue(g);
        var squadQueue = (IList)typeof(Game).GetField("squadQueue", flags).GetValue(g);
        var rng = new Random(7);
        string tracePath = Environment.GetEnvironmentVariable("FLANKTRACE");  // frames for a picture (plan, positions, flankers)
        var trace = tracePath != null ? new System.IO.StreamWriter(tracePath) : null;
        int plans = 0, openFlanks = 0, openRound = 0, sealedFlanks = 0, sealedRound = 0, guardFlanks = 0;
        float maxRun = 0f;
        foreach (var l in CoreLayouts.All)
        {
            if (g.DevTestCore(l.Id) != "") { Check(false, "TEST puts down core plan " + l.Name); return; }
            Step(host, dt);
            var d = g.ActiveLayout;
            V2 lo = CoreLayouts.InnerMin, hi = CoreLayouts.InnerMax;
            // The corridor: under a wall block one square off the core's bottom wall; you stand in its middle.
            Solid? found = null;
            foreach (var s in d.Solids)
                if (!s.Edge && !s.Round && s.HW >= 70f && Math.Abs(hi.Y - (s.Pos.Y + s.HH) - CoreLayouts.SquareH) < 4f && s.Pos.X > lo.X + 300f && s.Pos.X < hi.X - 300f)
                { found = s; break; }
            if (found == null) continue;
            var block = found.Value;
            plans++;
            V2 at = new V2(block.Pos.X, hi.Y - CoreLayouts.SquareH / 2f);
            for (int sealedRun = 0; sealedRun < 2; sealedRun++)
            {
                spawnQueue.Clear(); squadQueue.Clear();
                foreach (var e in g.Enemies.Values) e.Hp = 0f;
                foreach (var pr in g.Props.Values.ToList()) if (pr.Pos.CloserThan(at, block.HW + 250f)) g.Props.Remove(pr.Id);
                if (sealedRun == 1)
                    g.AddProp(PropKind.Crate, at + new V2(g.Me.Def.HitR + Game.HalfW(PropKind.Crate) + 2f, 0f));  // the far side sealed
                Step(host, dt);
                Func<V2, bool> free = q => d.Solids.All(s => !Layouts.Inside(s, q, 30f)) && g.Props.Values.All(p => !Game.PropCovers(p, q, 30f));
                var pack = new List<Enemy>();
                for (int t = 0; t < 4000 && pack.Count < 16; t++)
                {
                    // all from up and to the left: they pile in at the corridor's left mouth
                    var from = new V2(at.X - block.HW - 80f - (float)rng.NextDouble() * 250f, at.Y - 120f - (float)rng.NextDouble() * 250f);
                    if (from.X < lo.X + 40f || from.Y < lo.Y + 40f || !free(from)) continue;
                    var type = pack.Count == 0 ? EnemyType.Guard : EnemyType.Rioter;  // (one Guard: it never flanks)
                    var w = (Enemy)spawnEnemyAt.Invoke(g, new object[] { type, from, 0f, 0, false });
                    w.SpawnT = 0f; w.Hp = w.MaxHp = 99999f;
                    pack.Add(w);
                }
                var flanked = new HashSet<int>();
                var round = new HashSet<int>();
                for (int f = 0; f < 60 * 14; f++)
                {
                    g.Me.Pos = at;
                    spawnQueue.Clear();
                    Step(host, dt);
                    foreach (var e in pack)
                    {
                        if (e.FlankT > 0f) flanked.Add(e.Id);
                        if (e.FlankT > 0f && e.Type != EnemyType.Rioter) guardFlanks++;
                        // round to the far side: to your right, in the corridor
                        if (flanked.Contains(e.Id) && e.Pos.X > at.X + 25f && e.Pos.Y > block.Pos.Y + block.HH && e.Pos.CloserThan(at, 140f)) round.Add(e.Id);
                    }
                    if (trace != null && sealedRun == 0 && f % 6 == 0)
                    {
                        if (f == 0)
                        {
                            trace.WriteLine("P " + l.Name + " " + (int)at.X + "," + (int)at.Y);
                            foreach (var so in d.Solids) if (!so.Round) trace.WriteLine("S " + l.Name + " " + (int)(so.Pos.X - so.HW) + "," + (int)(so.Pos.Y - so.HH) + "," + (int)(2 * so.HW) + "," + (int)(2 * so.HH));
                        }
                        trace.WriteLine("F " + l.Name + " " + f + " " + string.Join(" ", pack.Select(e => (int)e.Pos.X + "," + (int)e.Pos.Y + "," + (e.FlankT > 0f ? 1 : flanked.Contains(e.Id) ? 2 : 0))));
                    }
                    int flankingNow = pack.Count(e => e.FlankT > 0f);
                    if (flankingNow > Game.FlankMax) maxRun = Math.Max(maxRun, flankingNow);
                }
                if (sealedRun == 0) { openFlanks += flanked.Count; openRound += round.Count; }
                else { sealedFlanks += flanked.Count; sealedRound += round.Count; }
                Console.WriteLine("  " + l.Name + (sealedRun == 1 ? " (sealed)" : "") + ": " + flanked.Count + " flanked, " + round.Count + " came round");
            }
        }
        if (trace != null) trace.Close();
        Check(plans >= 4, "core plans with a corridor under a wall block (" + plans + ")");
        Check(openFlanks >= plans, "a pack bunched at one mouth sends Rioters on a flank (" + openFlanks + " in " + plans + " plans)");
        Check(openRound >= plans, "flankers come round to your far side (" + openRound + " of " + openFlanks + ")");
        Check(sealedRound == 0, "with a crate sealing the far side nobody comes round it (" + sealedRound + "; " + sealedFlanks + " set off)");
        Check(guardFlanks == 0, "only Rioters flank");
        Check(maxRun == 0f, "at most " + Game.FlankMax + " flank one player at once");
    }
}
