using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Arena;

// A Rioter pack after you in a half-square (36 px) channel (owner Dec 5 video: they piled up under the player at the small
// gaps of the "Core" plan). The corner graph's lines cleared a 22 px body only, so a gap under 44 px was a wall to steering,
// and no corner sat in it. Now a corner whose usual spot falls in another wall gets one hugging it (Layouts.TightPad), and a
// line a 16 px body clears is a narrow line that slim walkers take (LayoutRules.cs NarrowR). The plan is the owner's Core
// as of Dec 5, kept here so the check doesn't change when the plan does.
static partial class Program
{
    static void ChannelSteerTest(float dt)
    {
        int port = nextPort++;
        var host = HostAs(new Session { AutoStart = 1 }, port, false, "Host", Role.Tank, 0, 0);
        var g = host.Game;
        host.StartMatch();
        for (int f = 0; f < 60 * 8 && g.State != MatchState.Fighting; f++) Step(host, dt);
        g.Bot = false;
        g.Diff.Set(DiffKnob.ArenaExpanding, 1f); g.Expanded.Clear(); g.Nodes.Clear(); g.ExpandOpen = true;
        for (int f = 0; f < 60 * 3; f++) Step(host, dt);  // (the core goes up, the first enemies come)
        var keep = CoreLayouts.All;
        try
        {
            CoreLayouts.All = new[] { new CoreLayout { Name = "Channel test", Blurb = "", Pieces = new[] { CoreP(0, 350, 350, 50, 150), CoreP(0, 350, 700, 50, 100), CoreP(0, 2000, 400, 50, 100), CoreP(0, 2000, 700, 50, 100), CoreP(0, 2000, 1000, 50, 200), CoreP(0, 350, 1000, 50, 200), CoreP(0, 350, 0, 50, 200), CoreP(0, 2000, 0, 50, 200), CoreP(0, 100, 100, 100, 100), CoreP(0, 100, 1000, 100, 100), CoreP(0, 2200, 1000, 100, 100), CoreP(0, 2200, 100, 100, 100), CoreP(0, 2200, 300, 100, 100), CoreP(0, 2200, 800, 100, 100), CoreP(0, 100, 800, 100, 100), CoreP(0, 100, 300, 100, 100), CoreP(2, 450, 50), CoreP(2, 450, 150), CoreP(2, 550, 150), CoreP(2, 550, 50), CoreP(2, 650, 50), CoreP(2, 650, 150), CoreP(2, 1950, 50), CoreP(2, 1950, 150), CoreP(2, 1850, 150), CoreP(2, 1750, 50), CoreP(2, 1750, 150), CoreP(2, 1950, 1050), CoreP(2, 1950, 1150), CoreP(2, 1850, 1050), CoreP(2, 1850, 1150), CoreP(2, 1750, 1050), CoreP(2, 1750, 1150), CoreP(2, 450, 1050), CoreP(2, 450, 1150), CoreP(2, 550, 1050), CoreP(2, 650, 1050), CoreP(2, 650, 1150), CoreP(2, 750, 1050), CoreP(2, 750, 1150), CoreP(2, 1650, 1050), CoreP(2, 1650, 1150), CoreP(2, 1650, 50), CoreP(2, 1650, 150), CoreP(2, 750, 50), CoreP(2, 750, 150), CoreP(0, 1050, 850, 50, 50), CoreP(0, 1300, 850, 50, 50), CoreP(0, 1050, 300, 50, 50), CoreP(0, 1300, 300, 50, 50), CoreP(0, 1850, 600, 50, 200), CoreP(0, 500, 400, 50, 200), CoreP(9, 0, 450, 450, 0, 0, 0), CoreP(9, 0, 1950, 750, 0, 0, 0), CoreP(0, 900, 1000, 600, 50), CoreP(0, 350, 800, 750, 50), CoreP(0, 1300, 800, 750, 50), CoreP(0, 400, 350, 700, 50), CoreP(0, 1300, 350, 750, 50), CoreP(0, 1050, 250, 100, 50), CoreP(0, 1250, 250, 100, 50), CoreP(0, 1050, 900, 100, 50), CoreP(0, 1250, 900, 100, 50), CoreP(0, 1450, 950, 50, 50), CoreP(0, 900, 950, 50, 50), CoreP(0, 900, 150, 600, 50), CoreP(0, 900, 200, 50, 50), CoreP(0, 1450, 200, 50, 50), CoreP(0, 800, 300, 50, 50), CoreP(0, 1550, 300, 50, 50), CoreP(0, 1550, 850, 50, 50), CoreP(0, 800, 850, 50, 50), CoreP(2, 1850, 50), CoreP(2, 550, 1150) } } };
            string why = g.DevTestCore(CoreLayouts.IdOf("Channel test"));
            for (int f = 0; f < 10; f++) Step(host, dt);
            var d = g.ActiveLayout;
            var flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Static;
            var spawnEnemyAt = typeof(Game).GetMethod("SpawnEnemyAt", flags);
            var spawnQueue = (IList)typeof(Game).GetField("spawnQueue", flags).GetValue(g);
            var squadQueue = (IList)typeof(Game).GetField("squadQueue", flags).GetValue(g);
            g.DevSetGod(g.MyId, true);
            Func<V2, float, bool> free = (q, pad) => q.X > -60 && q.X < 1660 && q.Y > 40 && q.Y < 860 && d.Solids.All(s => !Layouts.Inside(s, q, pad)) && g.Props.Values.All(pr => !Game.PropCovers(pr, q, pad));
            var rng = new Random(3);
            int total = 0, reached = 0;
            foreach (float px in new[] { 615f, 650f, 700f, 760f, 800f, 840f, 900f, 950f, 985f })
            {
                V2 at = new V2(px, 162f);
                if (!free(at, 12f)) continue;
                spawnQueue.Clear(); squadQueue.Clear();
                foreach (var e in g.Enemies.Values) e.Hp = 0f;
                for (int f = 0; f < 3; f++) Step(host, dt);
                var pack = new List<Enemy>();
                for (int t = 0; t < 20000 && pack.Count < 8; t++)
                {
                    var from = new V2(300 + (float)rng.NextDouble() * 1000, 330 + (float)rng.NextDouble() * 220);
                    if (!free(from, 30f)) continue;
                    var w = (Enemy)spawnEnemyAt.Invoke(g, new object[] { EnemyType.Rioter, from, 0f, 0, false });
                    w.SpawnT = 0f; w.Hp = w.MaxHp = 99999f;
                    pack.Add(w);
                }
                for (int f = 0; f < 60 * 15; f++) { g.Me.Pos = at; spawnQueue.Clear(); Step(host, dt); }
                int near = pack.Count(e => e.Pos.CloserThan(at, 70f));
                total += pack.Count; reached += near;
            }
            Check(why == "" && total >= 60 && reached >= total * 9 / 10, "a Rioter pack comes into a half-square channel after you (" + reached + " of " + total + ")");

            // A room shut off but for a half-square door (owner Dec 5, second video: two Guards in the next room stood still):
            // a wall down the core, its one gap 36 px, low down: 738 to 774, where the clip had it, and 18 px lower. Whole packs of
            // Guards and Rioters come through. Several packs at each: where they start decides whether two meet at the jambs (Dec
            // 25: about one Guard pack in five left a pair stuck there, wherever the gap was).
            const int packs = 6, size = 6;
            foreach (int down in new[] { 0, 25 })  // (25 on the plan: 18 px)
            {
                CoreLayouts.All = new[] { new CoreLayout { Name = "Door test", Blurb = "", Pieces = new[] { CoreP(0, 1150, -600, 50, 1575 + down), CoreP(0, 1150, 1025 + down, 50, 775 - down) } } };
                string why2 = g.DevTestCore(CoreLayouts.IdOf("Door test"));
                for (int f = 0; f < 10; f++) Step(host, dt);
                d = g.ActiveLayout;
                var you = new V2(1250f, 300f);
                var came = new Dictionary<EnemyType, int>();
                foreach (var type in new[] { EnemyType.Guard, EnemyType.Rioter })
                {
                    came[type] = 0;
                    for (int n = 0; n < packs; n++)
                    {
                        spawnQueue.Clear(); squadQueue.Clear();
                        foreach (var e in g.Enemies.Values) e.Hp = 0f;
                        for (int f = 0; f < 3; f++) Step(host, dt);
                        var pack = new List<Enemy>();
                        for (int t = 0; t < 20000 && pack.Count < size; t++)
                        {
                            var from = new V2(0 + (float)rng.NextDouble() * 650, 80 + (float)rng.NextDouble() * 500);
                            if (!free(from, 30f)) continue;
                            var w = (Enemy)spawnEnemyAt.Invoke(g, new object[] { type, from, 0f, 0, false });
                            w.SpawnT = 0f; w.Hp = w.MaxHp = 99999f;
                            pack.Add(w);
                        }
                        for (int f = 0; f < 60 * 20 && !pack.All(e => e.Pos.CloserThan(you, 80f)); f++) { g.Me.Pos = you; spawnQueue.Clear(); Step(host, dt); }
                        came[type] += pack.Count(e => e.Pos.CloserThan(you, 80f));
                    }
                }
                Check(why2 == "" && came[EnemyType.Guard] == packs * size && came[EnemyType.Rioter] == packs * size,
                    "Guards and Rioters come through a half-square door to you, its gap " + (down == 0 ? "at 738" : "18 px lower") + " (Guards " + came[EnemyType.Guard] + ", Rioters " + came[EnemyType.Rioter] + " of " + packs * size + ")");
            }
        }
        finally { CoreLayouts.All = keep; }
    }
}

static partial class Program
{
    static int[] CoreP(params int[] v) => CoreLayouts.Lift(v);  // (a core piece in the 2 x 1 core's frame, in the middle of today's)
}
