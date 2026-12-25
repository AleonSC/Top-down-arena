using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Arena;

// A pack squeezing into a narrow corridor after you, a crate just behind you (owner Dec 2: enemies act weird entering a
// small corridor). An enemy heading straight at you looked 70-220 px ahead for crates, past you, so the crate at your back
// read as "in its way" and sent it round (back out of the corridor). Now it looks only as far as you (PropReach).
static partial class Program
{
    static void CorridorCrowdTest(float dt)
    {
        var flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Static;
        var spawnEnemyAt = typeof(Game).GetMethod("SpawnEnemyAt", flags);
        var layoutDir = typeof(Game).GetMethod("LayoutDir", flags);
        var propDir = typeof(Game).GetMethod("PropDir", flags);
        var propReach = typeof(Game).GetMethod("PropReach", flags);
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
        var rng = new Random(5);
        int corridors = 0, heading = 0, turned = 0, near = 0, walkers = 0;
        var middle = CoreLayouts.All;
        CoreLayouts.All = Array.ConvertAll(middle, l => new CoreLayout { Name = l.Name, Blurb = "", Pieces = Array.ConvertAll(l.Pieces, CoreLayouts.Lift) });  // (the retired plans, down on the core's bottom wall: the corridors run along it)
        foreach (var l in CoreLayouts.All)
        {
            if (g.DevTestCore(l.Id) != "") { CoreLayouts.All = middle; Check(false, "TEST puts down core plan " + l.Name); return; }
            Step(host, dt);
            var d = g.ActiveLayout;
            V2 lo = CoreLayouts.InnerMin, hi = CoreLayouts.InnerMax;
            // The corridor: under a wall block standing one square off the core's bottom wall (the owner's clip).
            V2? found = null;
            foreach (var s in d.Solids)
                if (!s.Edge && !s.Round && s.HW >= 70f && Math.Abs(hi.Y - (s.Pos.Y + s.HH) - CoreLayouts.Square) < 4f && s.Pos.X > lo.X + 200f && s.Pos.X < hi.X - 200f)
                {
                    found = new V2(s.Pos.X, hi.Y - CoreLayouts.Square / 2f);
                    break;
                }
            if (found == null) continue;
            V2 at = found.Value;
            corridors++;
            spawnQueue.Clear(); squadQueue.Clear();
            foreach (var e in g.Enemies.Values) e.Hp = 0f;
            foreach (var pr in g.Props.Values.ToList()) if (pr.Pos.CloserThan(at, 350f)) g.Props.Remove(pr.Id);
            g.AddProp(PropKind.Crate, at + new V2(g.Me.Def.HitR + Game.HalfW(PropKind.Crate) + 2f, 0f));  // right at your back
            Step(host, dt);
            Func<V2, float, bool> free = (q, pad) => d.Solids.All(s => !Layouts.Inside(s, q, pad)) && g.Props.Values.All(p => !Game.PropCovers(p, q, pad));
            var pack = new List<Enemy>();
            for (int t = 0; t < 4000 && pack.Count < 18; t++)
            {
                var from = new V2(lo.X + 40f + (float)rng.NextDouble() * (hi.X - lo.X - 80f), lo.Y + 40f + (float)rng.NextDouble() * (hi.Y - lo.Y - 80f));
                if (!free(from, 30f) || from.CloserThan(at, 250f) || from.FartherThan(at, 600f) || from.Y > at.Y - 150f) continue;
                var w = (Enemy)spawnEnemyAt.Invoke(g, new object[] { EnemyType.Rioter, from, 0f, 0, false });
                w.SpawnT = 0f; w.Hp = w.MaxHp = 99999f;
                pack.Add(w);
            }
            for (int f = 0; f < 60 * 12; f++)
            {
                g.Me.Pos = at;
                spawnQueue.Clear();
                Step(host, dt);
                if (f % 10 != 0) continue;
                // Every enemy heading straight at you from close by: does the crate behind you turn it away?
                foreach (var e in pack)
                {
                    float dist = e.Pos.DistanceTo(at);
                    if (dist < 30f || dist > 200f) continue;
                    var to = (at - e.Pos) / dist;
                    var ld = (V2)layoutDir.Invoke(g, new object[] { e, at, to });
                    if (ld.Dot(to) < 0.999f) continue;
                    var pd = (V2)propDir.Invoke(g, new object[] { e, ld, (float)propReach.Invoke(null, new object[] { e, ld, to, dist }) });
                    heading++;
                    if (pd.Dot(to) < 0.87f) turned++;
                }
            }
            walkers += pack.Count;
            near += pack.Count(e => e.Pos.CloserThan(at, 160f));
        }
        CoreLayouts.All = middle;
        Check(corridors >= 5, "core plans with a one-square corridor under a wall block (" + corridors + ")");
        Check(heading > 200 && turned <= heading / 100, "a crate at your back doesn't turn the pack heading straight at you away (" + turned + " of " + heading + " turned)");
        Check(near >= walkers * 9 / 10, "the pack comes up the corridor to you (" + near + " of " + walkers + ")");
    }
}
