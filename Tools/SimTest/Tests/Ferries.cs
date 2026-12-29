using System;
using System.Collections.Generic;
using System.Linq;
using Arena;

// Enemies ride floors that move (Core/Ferries.cs; owner, Dec 29): a pit right across a room, one moving floor over it, a pack on one side and
// you on the other (suite `botferries`: the smart bot's turn). They wait at the dock, ride a platform (or run over a retracting floor) and nobody falls.
static partial class Program
{
    static void FerriesTest(float dt, bool bots = false, bool gun = false)
    {
        int before = CellLayouts.All.Length;
        var flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
        int port = nextPort++;
        var host = HostAs(new Session { AutoStart = 1 }, port, false, "Host", gun ? Role.Dps : Role.Tank, 0, 0, bots && !gun ? Kit.Knight : Kit.Soldier);
        try
        {
            host.StartMatch();
            for (int f = 0; f < 60 * 8 && host.Game.State != MatchState.Fighting; f++) Step(host, dt);
            var g = host.Game;
            g.Bot = false;
            g.DevSetGod(g.MyId, true);
            g.Diff.Set(DiffKnob.ArenaExpanding, 1f); g.Expanded.Clear(); g.Nodes.Clear(); g.ExpandOpen = true;
            for (int f = 0; f < 60; f++) Step(host, dt);
            var spawn = typeof(Game).GetMethod("SpawnEnemyAt", flags);
            V2 origin = V2.Zero;
            V2 north = V2.Zero, south = V2.Zero;  // either side of it
            float pitY = 0f;  // the test pit's middle
            Func<float, float, V2> at = (x, y) => CellLayouts.ToWorld(origin, x, y);
            // the cell: a pit across it from y 250, `deep` high, and this floor
            Action<int, int[]> build = (deep, row) =>
            {
                var l = CellGen.Empty("Ferry test " + CellLayouts.All.Length);
                l.Pits = new[] { new[] { 0, 250, 600, deep } };
                l.Floors = new[] { row };
                int li = CellLayouts.Add(l);
                var map = Expansion.GridCore();
                var spot = Expansion.PlacementsFor(map, PieceShape.Mono).First();
                origin = CellLayouts.CellOrigins(spot.Rooms[0]).First();
                CellLayouts.ClearForced();
                ForceCells(spot.Rooms[0], li);
                map.AddRange(spot.Rooms);
                foreach (var id in g.Enemies.Keys.ToList()) g.Enemies.Remove(id);
                g.Props.Clear();
                UseMap(new[] { g }, map);
                for (int i = 0; i < g.Expanded.Count; i++) { var r = g.Expanded[i]; r.Unseen = false; g.Expanded[i] = r; }
                g.Me.Pos = at(300, 560);
                north = at(300, 150);
                south = at(300, 560);
                pitY = at(300, 250 + deep / 2f).Y;
                for (int f = 0; f < 10; f++) Step(host, dt);
            };
            // a floor row: x, y, w, h, shape, move ms, pause ms, ease, offset, slide dir, slide distance, spin, morph stops
            Func<FloorKind, int, int, int, int, int, int, int, int, int, int[], int[]> floor = (kind, x, y, w, h, move, pause, dir, dist, spin, stops) =>
                FloorRows.Join((int)kind, new[] { x, y, w, h, (int)ShiftShape.Rect, move, pause, (int)ShiftEase.Smooth, 0, dir, dist, spin }.Concat(stops).ToArray());
            var none = new int[0];
            var riot = Enumerable.Range(0, 10).Select(i => i % 5 == 4 ? EnemyType.Guard : EnemyType.Rioter).ToArray();
            Func<EnemyType[], V2, List<Enemy>> packAt = (types, from) => types.Select((t, i) =>
            {
                var e = (Enemy)spawn.Invoke(g, new object[] { t, from + new V2((i % 5 - 2) * 30f, (i / 5) * 24f), 0f, 0, false });
                e.T = 5f; e.SpawnT = 0f; e.MaxHp = e.Hp = 1e6f;
                return e;
            }).ToList();
            Action<string, EnemyType[], V2, V2, float, bool> cross = (what, types, from, me, most, crosses) =>
            {
                foreach (var id in g.Enemies.Keys.ToList()) g.Enemies.Remove(id);
                g.Me.Pos = me;
                var pack = packAt(types, from);
                int falls = g.PitKills, side = Math.Sign(me.Y - pitY);
                var there = new HashSet<int>();
                Check(g.PitAt(new V2(at(20, 0).X, pitY)) >= 0 && pack.All(e => Math.Sign(e.Pos.Y - pitY) == -side), what + ": the pack starts over the pit from you");
                bool onIt = false;
                float took = 0f;
                for (; took < most && there.Count + g.PitKills - falls < pack.Count; took += dt)
                {
                    foreach (var id in g.Enemies.Keys.Where(k => pack.All(e => e.Id != k)).ToList()) g.Enemies.Remove(id);
                    g.Me.Pos = me;
                    g.Bullets.Clear();
                    Step(host, dt);
                    foreach (var e in pack)
                        if (g.Enemies.ContainsKey(e.Id))
                        {
                            if (g.PitAt(e.Pos) >= 0) onIt = true;
                            else if (Math.Sign(e.Pos.Y - pitY) == side) there.Add(e.Id);
                        }
                }
                int n = g.ActiveLayout.Ferries.Length;
                Check(g.PitKills == falls && (crosses ? there.Count == pack.Count && n > 0 : !onIt && n == 0), what + (crosses ? ": all cross (" : ": nobody steps on (") + there.Count + "/" + pack.Count + " in " + took.ToString("0.0") + " s, " + (g.PitKills - falls) + " fell, " + n + " crossings)");
            };
            if (bots)
            {
                BotFerries(g, host, dt, spawn, at, build, floor, () => pitY, gun);
                return;
            }
            build(200, floor(FloorKind.Platform, 250, 300, 100, 100, 1200, 1000, 2, 50, 0, none));
            cross("a platform sliding from side to side of the pit", riot, north, south, 60f, true);
            cross("the same, the other way, you off to one side", riot, at(150, 520), at(500, 120), 60f, true);
            cross("wide Brutes on it", new[] { EnemyType.Brute, EnemyType.Brute, EnemyType.Brute }, north, south, 60f, true);
            // you ride it: they come on after you
            {
                foreach (var id in g.Enemies.Keys.ToList()) g.Enemies.Remove(id);
                var pack = packAt(new[] { EnemyType.Rioter, EnemyType.Rioter }, north);
                bool on = false;
                int falls = g.PitKills;
                for (int f = 0; f < 60 * 15 && !on; f++)
                {
                    foreach (var id in g.Enemies.Keys.Where(k => pack.All(e => e.Id != k)).ToList()) g.Enemies.Remove(id);
                    g.Me.Pos = g.ActiveFloors[0].Motion.PoseAt(g.TrapClock).Mid;
                    Step(host, dt);
                    on = pack.Any(e => g.Enemies.ContainsKey(e.Id) && g.PitAt(e.Pos) >= 0);
                }
                Check(on && g.PitKills == falls, "you riding it: they come onto it after you");
            }
            build(100, floor(FloorKind.Platform, 250, 250, 100, 100, 1500, 500, 1, 150, 0, none));
            cross("a bridge sliding along the pit", riot, north, south, 40f, true);
            build(150, floor(FloorKind.Platform, 260, 250, 80, 150, 800, 1000, 0, 0, 90, none));
            cross("a turning bridge", riot, north, south, 60f, true);
            build(150, floor(FloorKind.Platform, 250, 250, 100, 150, 800, 1000, 0, 0, 0, new[] { 0, 60, 60 }));
            cross("a bridge that shrinks and grows", riot, north, south, 60f, true);
            build(100, floor(FloorKind.Retracting, 250, 250, 100, 100, 800, 1500, 1, 150, 0, none));
            cross("a retracting floor sliding away", riot, north, south, 60f, true);
            build(100, floor(FloorKind.Retracting, 250, 250, 100, 100, 600, 1500, 0, 0, 0, new[] { 0, 100, 30 }));
            cross("a retracting floor shrinking away", riot, north, south, 60f, true);
            build(200, floor(FloorKind.Platform, 250, 310, 100, 80, 1200, 1000, 2, 30, 0, none));
            cross("a platform that never touches ground", riot, north, south, 10f, false);
        }
        finally
        {
            CellLayouts.ClearForced();
            while (CellLayouts.All.Length > before)
                CellLayouts.Remove(CellLayouts.All.Length - 1);
            CellLayouts.ForgetTurned();
            host.Leave("");
        }
    }

    /// The smart bot over the same floors: a Rioter held in place on the far side to go for, or the bot set down on the floor.
    static void BotFerries(Game g, Session host, float dt, System.Reflection.MethodInfo spawn, Func<float, float, V2> at, Action<int, int[]> build,
        Func<FloorKind, int, int, int, int, int, int, int, int, int, int[], int[]> floor, Func<float> pitY, bool gun)
    {
        var none = new int[0];
        g.Bot = true;
        g.BotLevel = BotSkill.Good;
        // from: where the bot starts (its side of the pit). Ends once it's on the far side; `rides`: it should
        Action<string, V2, V2, float, bool> go = (what, from, foe, most, rides) =>
        {
            foreach (var id in g.Enemies.Keys.ToList()) g.Enemies.Remove(id);
            g.Me.Pos = from;
            var e = (Enemy)spawn.Invoke(g, new object[] { EnemyType.Rioter, foe, 0f, 0, false });
            e.T = 5f; e.SpawnT = 0f; e.MaxHp = e.Hp = 1e6f;
            int side = Math.Sign(foe.Y - pitY()), falls = 0;
            bool falling = false, onIt = false, over = false;
            float took = 0f;
            Check(Math.Sign(from.Y - pitY()) != side && g.PitAt(new V2(at(20, 0).X, pitY())) >= 0, what + ": the pit is between them");
            for (; took < most && !over; took += dt)
            {
                foreach (var id in g.Enemies.Keys.Where(k => k != e.Id).ToList()) g.Enemies.Remove(id);
                e.Pos = foe;
                g.Bullets.Clear();
                Step(host, dt);
                bool f = g.PitFallT > 0f;
                if (f && !falling) falls++;
                falling = f;
                onIt |= g.PitAt(g.Me.Pos) >= 0;
                over = !f && g.PitAt(g.Me.Pos) < 0 && Math.Sign(g.Me.Pos.Y - pitY()) == side;
            }
            Check(falls == 0 && over == rides && onIt == rides, what + (rides ? ": the bot crosses (" : ": the bot stays off (") + took.ToString("0.0") + " s, " + falls + " falls, on it " + onIt + ")");
        };
        Action<string> both = what =>
        {
            for (int k = 0; k < 3; k++)
            {
                for (int f = 0; f < k * 37; f++) { g.Me.Pos = at(300, 560); Step(host, dt); }  // (another point of the floor's beat)
                go(what + " south " + k, at(300, 150), at(300, 560), 40f, true);
                go(what + " north " + k, at(200, 560), at(400, 120), 40f, true);
            }
        };
        build(200, floor(FloorKind.Platform, 250, 300, 100, 100, 1200, 1000, 2, 50, 0, none));
        if (!gun)
            both("a platform sliding from side to side");
        // set down on it: it gets off, nothing to fight or a target already in reach
        for (int k = 0; k < 2; k++)
        {
            foreach (var id in g.Enemies.Keys.ToList()) g.Enemies.Remove(id);
            Enemy e = null;
            if (k == 1)
            {
                e = (Enemy)spawn.Invoke(g, new object[] { EnemyType.Rioter, at(300, 560), 0f, 0, false });
                e.T = 5f; e.SpawnT = 0f; e.MaxHp = e.Hp = 1e6f;
            }
            g.Me.Pos = g.ActiveFloors[0].Motion.PoseAt(g.TrapClock).Mid;
            bool started = g.PitAt(g.Me.Pos) >= 0, off = false, fell = false;
            for (int f = 0; f < 60 * 15 && !off; f++)
            {
                if (e != null) { e.Pos = at(300, 560); g.Bullets.Clear(); }
                Step(host, dt);
                fell |= g.PitFallT > 0f;
                off = g.PitAt(g.Me.Pos) < 0;
            }
            Check(started && off && !fell, (gun ? "a gunner" : "a bot") + " on a platform with " + (k == 0 ? "nothing to fight" : "a target on the bank") + " rides to a side and gets off");
        }
        if (gun)
            return;
        build(100, floor(FloorKind.Platform, 250, 250, 100, 100, 1500, 500, 1, 150, 0, none));
        both("a bridge sliding along the pit");
        build(150, floor(FloorKind.Platform, 260, 250, 80, 150, 800, 1000, 0, 0, 90, none));
        both("a turning bridge");
        build(150, floor(FloorKind.Platform, 250, 250, 100, 150, 800, 1000, 0, 0, 0, new[] { 0, 60, 60 }));
        both("a bridge that shrinks and grows");
        build(100, floor(FloorKind.Retracting, 250, 250, 100, 100, 800, 1500, 1, 150, 0, none));
        both("a retracting floor sliding away");
        build(100, floor(FloorKind.Retracting, 250, 250, 100, 100, 600, 1500, 0, 0, 0, new[] { 0, 100, 30 }));
        both("a retracting floor shrinking away");
        build(100, floor(FloorKind.Retracting, 250, 250, 100, 100, 600, 700, 0, 0, 0, new[] { 0, 100, 30 }));
        go("a retracting floor too quick for it", at(300, 150), at(300, 560), 10f, false);
        build(200, floor(FloorKind.Platform, 250, 310, 100, 80, 1200, 1000, 2, 30, 0, none));
        go("a platform that never touches ground", at(300, 150), at(300, 560), 10f, false);
    }
}
