using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Arena;

// A door with a block of crates right in front of it (owner Dec 13: enemies stuck at the Core plan's top door, its 2 x 4
// crates one square in). The slots between the crates (28 px) fit a slim walker, so it threads them: the block isn't a
// seal for it (CrateSeals.cs `SlimSealGap`), and the crate search finds the slot (PropRoute.cs `SnapOpen`).
static partial class Program
{
    static void CrateDoorTest(float dt)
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
        // The owner's clip as a wall across the core with a door (Rooms.DoorW, 278 frame units) in it, a wall down from the door's
        // right, 2 x 4 crates one to a square in front of the door, half a square off both walls (14 px slots): the slots between
        // the crates (28 px) are the only way through.
        var plan = new CoreLayout { Name = "Crate door", Blurb = "", Pieces = new[] { new[] { 0, 0, 200, 461, 100 }, new[] { 0, 739, 200, 1661, 100 }, new[] { 0, 800, 300, 50, 250 } }
            .Concat(from cx in new[] { 450, 550, 650, 750 } from cy in new[] { 350, 450 } select new[] { 2, cx, cy })
            .Select(CoreLayouts.Lift).ToArray() };
        var kept = CoreLayouts.All;
        CoreLayouts.All = new[] { plan };
        try { CrateDoorRun(host, g, dt, flags, spawnEnemyAt); }
        finally { CoreLayouts.All = kept; }
    }

    static void CrateDoorRun(Session host, Game g, float dt, System.Reflection.BindingFlags flags, System.Reflection.MethodInfo spawnEnemyAt)
    {
        if (g.DevTestCore((CoreLayoutId)0) != "") { Check(false, "TEST puts down the crate door plan"); return; }
        for (int f = 0; f < 10; f++) Step(host, dt);
        var spawnQueue = (IList)typeof(Game).GetField("spawnQueue", flags).GetValue(g);
        var squadQueue = (IList)typeof(Game).GetField("squadQueue", flags).GetValue(g);
        var d = g.ActiveLayout;
        Func<V2, float, bool> free = (q, pad) => d.Solids.All(s => !Layouts.Inside(s, q, pad)) && g.Props.Values.All(p => !Game.PropCovers(p, q, pad));
        int crates = g.Props.Values.Count(p => p.Kind == PropKind.Crate && p.Pos.CloserThan(CoreLayouts.ToWorld(600, 1000), 260f));
        Check(crates == 8, "the Core plan's 2 x 4 crates stand in front of its top-left door (" + crates + ")");
        V2 at = CoreLayouts.ToWorld(600, 1190);
        int fat = ((Solid[])typeof(Game).GetField("sealBoxes", flags).GetValue(g)).Length, slim = ((Solid[])typeof(Game).GetField("sealSlim", flags).GetValue(g)).Length;
        Check(fat == 8 && slim <= 1, "the block seals the door for a fat walker; for a slim one at most its corner crate counts (" + fat + " / " + slim + " crates)");
        int tried = 0, reached = 0;
        var stuck = new List<string>();
        foreach (var x in new[] { 520f, 600f, 680f })
            foreach (var type in new[] { EnemyType.Rioter, EnemyType.Guard })
            {
                spawnQueue.Clear(); squadQueue.Clear();
                foreach (var e in g.Enemies.Values) e.Hp = 0f;
                Step(host, dt);
                V2 from = CoreLayouts.ToWorld(x, 660);
                if (!free(from, 20f)) { Check(false, "floor outside the top door at " + (int)from.X + "," + (int)from.Y); return; }
                var w = (Enemy)spawnEnemyAt.Invoke(g, new object[] { type, from, 0f, 0, false });
                w.SpawnT = 0f; w.Hp = w.MaxHp = 99999f;
                float best = 9999f;
                for (int f = 0; f < 60 * 15 && best > 50f; f++)
                {
                    g.Me.Pos = at;
                    spawnQueue.Clear();
                    Step(host, dt);
                    best = Math.Min(best, w.Pos.DistanceTo(at));
                }
                tried++;
                if (best <= 50f) reached++;
                else stuck.Add(type + " from x " + x + " stuck at " + (int)w.Pos.X + "," + (int)w.Pos.Y + " (best " + (int)best + ")");
            }
        foreach (var s in stuck) Console.WriteLine("  " + s);
        Check(reached == tried, "slim walkers come through the door's crate block to you, one at a time (" + reached + " of " + tried + ")");

        // A pack at once (the clip: Rioters and a Guard).
        spawnQueue.Clear(); squadQueue.Clear();
        foreach (var e in g.Enemies.Values) e.Hp = 0f;
        Step(host, dt);
        var pack = new List<Enemy>();
        for (int i = 0; i < 8; i++)
        {
            var w = (Enemy)spawnEnemyAt.Invoke(g, new object[] { i % 4 == 0 ? EnemyType.Guard : EnemyType.Rioter, CoreLayouts.ToWorld(480 + 40 * i, 640 + 30 * (i % 2)), 0f, 0, false });
            w.SpawnT = 0f; w.Hp = w.MaxHp = 99999f;
            pack.Add(w);
        }
        var near = new HashSet<int>();
        for (int f = 0; f < 60 * 25 && near.Count < pack.Count; f++)
        {
            g.Me.Pos = at;
            spawnQueue.Clear();
            Step(host, dt);
            foreach (var w in pack) if (w.Pos.CloserThan(at, 90f)) near.Add(w.Id);
        }
        Check(near.Count >= pack.Count - 1, "a pack of 8 comes through the crate block to you (" + near.Count + " of " + pack.Count + ")");
    }
}
