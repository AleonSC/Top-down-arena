using System;
using System.Collections.Generic;
using System.Linq;
using Arena;

// Bridges (Core/Bridges.cs; owner, Dec 29: enemies couldn't find their way over them): a still floor over a pit that doesn't crumble is ground
// to walking and steering, so a pack crosses it, whole, wherever you stand over the pit; one that crumbles or moves stays off its route.
static partial class Program
{
    static void BridgesTest(float dt)
    {
        // The maths: a bridge right across a pit leaves a box either side of it; an octagon a cross; one that moves or crumbles, the whole pit.
        {
            var pit = new[] { new Solid { Pos = new V2(0f, 0f), HW = 200f, HH = 40f } };
            Func<FloorKind, ShiftShape, float, MovingFloor> fl = (k, sh, slide) => new MovingFloor(k, new ShiftWall { Mid = V2.Zero, Shape = sh, W = 100f, H = 80f, SlideDir = slide > 0f ? 1 : 0, SlideDist = slide });
            Func<MovingFloor, Solid[]> cut = f => Bridges.Cut(pit, new[] { f });
            var rect = cut(fl(FloorKind.Platform, ShiftShape.Rect, 0f));
            Check(rect.Length == 2 && rect.All(s => Math.Abs(s.HW - 75f) < 0.01f && Math.Abs(s.HH - 40f) < 0.01f && Math.Abs(Math.Abs(s.Pos.X) - 125f) < 0.01f), "a bridge across a pit leaves the pit either side of it");
            var oct = cut(fl(FloorKind.Platform, ShiftShape.Octagon, 0f));
            Check(!oct.Any(s => Layouts.Inside(s, new V2(0f, 39f), 0f) || Layouts.Inside(s, new V2(49f, 0f), 0f)) && oct.Any(s => Layouts.Inside(s, new V2(49f, 39f), 0f)), "an octagon's cut corners are still pit");
            Check(cut(fl(FloorKind.Crumbling, ShiftShape.Rect, 0f)) == pit && cut(fl(FloorKind.Platform, ShiftShape.Rect, 50f)) == pit, "a floor that crumbles or moves leaves the pit whole");
            Check(Bridges.Spots(pit, new[] { fl(FloorKind.Platform, ShiftShape.Rect, 0f) }).Count == 2, "a bridge has a steering spot off each end");
        }

        // In play: the owner's "Line of 3 1" (a copy): a pit right across a room three cells wide, a crumbling floor over it in the first cell and a
        // bridge in each of the others.
        int before = CellLayouts.All.Length;
        Func<string, int[][], FloorKind, int> cell = (name, walls, kind) =>
        {
            var l = CellGen.Empty(name);
            l.Walls = walls;
            l.Pits = new[] { new[] { 0, 400, 600, 100 } };
            l.Floors = new[] { FloorRows.Row(250, 400, 100, 100, kind) };
            return CellLayouts.Add(l);
        };
        int la = cell("Bridge test A", new[] { new[] { 100, 100, 500, 100 }, new[] { 500, 200, 25, 100 }, new[] { 525, 275, 25, 25 } }, FloorKind.Crumbling);
        int lb = cell("Bridge test B", new[] { new[] { 0, 100, 600, 100 }, new[] { 75, 200, 25, 100 }, new[] { 500, 200, 25, 100 }, new[] { 50, 275, 25, 25 }, new[] { 525, 275, 25, 25 } }, FloorKind.Platform);
        int lc = cell("Bridge test C", new[] { new[] { 0, 100, 500, 100 }, new[] { 75, 200, 25, 100 }, new[] { 50, 275, 25, 25 } }, FloorKind.Platform);
        var flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
        int port = nextPort++;
        var host = HostAs(new Session { AutoStart = 1 }, port, false, "Host", Role.Tank);
        try
        {
            host.StartMatch();
            for (int f = 0; f < 60 * 8 && host.Game.State != MatchState.Fighting; f++) Step(host, dt);
            var g = host.Game;
            g.Bot = false;
            g.DevSetGod(g.MyId, true);
            g.Diff.Set(DiffKnob.ArenaExpanding, 1f); g.Expanded.Clear(); g.Nodes.Clear(); g.ExpandOpen = true;
            for (int f = 0; f < 60; f++) Step(host, dt);
            var map = Expansion.GridCore();
            var line = Expansion.PlacementsFor(map, PieceShape.TriI).First(p => p.Rooms.Max(r => r.X + r.W) - p.Rooms.Min(r => r.X) > 2 * Expansion.GridCell && p.Rooms.Max(r => r.Y + r.H) - p.Rooms.Min(r => r.Y) <= Expansion.GridCell + 1);
            var origins = line.Rooms.SelectMany(r => CellLayouts.CellOrigins(r)).OrderBy(o => o.X).ToList();
            var li = new[] { la, lb, lc };
            for (int i = 0; i < 3; i++)
            {
                CellLayouts.CellOf(origins[i].X + 1, origins[i].Y + 1, out int cx, out int cy);
                CellLayouts.ForcePlan(cx, cy, new CellLayouts.CellPlan { Layout = li[i], Seams = (byte)(i < 2 ? 1 : 0) });
            }
            map.AddRange(line.Rooms);
            UseMap(new[] { g }, map);
            for (int i = 0; i < g.Expanded.Count; i++) { var r = g.Expanded[i]; r.Unseen = false; g.Expanded[i] = r; }
            for (int f = 0; f < 10; f++) Step(host, dt);
            Check(g.ActiveFloors.Length == 3 && g.ActivePits.Length == 5 && g.WalkPits.Length == 7, "the line of 3 has one pit right across it, two bridges and a crumbling floor (" + g.ActivePits.Length + " pits, " + g.ActiveFloors.Length + " floors, " + g.WalkPits.Length + " left to walk round)");

            var spawn = typeof(Game).GetMethod("SpawnEnemyAt", flags);
            Func<int, float, float, V2> at = (c, x, y) => CellLayouts.ToWorld(origins[c], x, y);
            // a pack on one side, you on the other: everyone gets to you, nobody falls, the crumbling floor is never stepped on
            Action<string, V2, V2, EnemyType[]> cross = (what, from, me, types) =>
            {
                foreach (var id in g.Enemies.Keys.ToList()) g.Enemies.Remove(id);
                g.Props.Clear();
                var pack = new List<Enemy>();
                g.Me.Pos = me;
                for (int i = 0; i < types.Length; i++)
                {
                    var e = (Enemy)spawn.Invoke(g, new object[] { types[i], from + new V2((i % 5 - 2) * 30f, (i / 5) * 24f), 0f, 0, false });
                    e.T = 5f; e.SpawnT = 0f; e.MaxHp = e.Hp = 1e6f;
                    pack.Add(e);
                }
                int falls = g.PitKills, crumbles = g.Crumbles;
                var there = new HashSet<int>();
                int side = Math.Sign(me.Y - g.ActivePits[0].Pos.Y);
                float took = 0f;
                for (int f = 0; f < 60 * 20 && there.Count < pack.Count; f++, took += dt)
                {
                    foreach (var id in g.Enemies.Keys.Where(k => pack.All(e => e.Id != k)).ToList()) g.Enemies.Remove(id);
                    g.Me.Pos = me;
                    g.Bullets.Clear();
                    Step(host, dt);
                    foreach (var e in pack)
                        if (g.Enemies.ContainsKey(e.Id) && g.PitAt(e.Pos) < 0 && Math.Sign(e.Pos.Y - g.ActivePits[0].Pos.Y) == side)
                            there.Add(e.Id);
                }
                Check(there.Count == pack.Count && g.PitKills == falls && g.Crumbles == crumbles, what + ": all cross (" + there.Count + "/" + pack.Count + " in " + took.ToString("0.0") + " s, " + (g.PitKills - falls) + " fell, " + (g.Crumbles - crumbles) + " crumbles)");
            };
            var riot = Enumerable.Range(0, 10).Select(i => i % 5 == 4 ? EnemyType.Guard : EnemyType.Rioter).ToArray();
            cross("a riot pack, you straight over the bridge", at(1, 300, 330), at(1, 300, 570), riot);
            cross("a riot pack, you off to the side of it", at(1, 200, 330), at(2, 100, 560), riot);
            cross("a riot pack in the first cell, by the crumbling floor", at(0, 300, 330), at(0, 300, 560), riot);
            cross("a riot pack coming back up over the bridge", at(2, 300, 550), at(1, 300, 300), riot);
            cross("heavies", at(1, 250, 330), at(2, 100, 560), new[] { EnemyType.Brute, EnemyType.Thug, EnemyType.Brute });
            // you on the bridge: they come onto it after you
            {
                foreach (var id in g.Enemies.Keys.ToList()) g.Enemies.Remove(id);
                V2 me = at(1, 300, 450);
                var e = (Enemy)spawn.Invoke(g, new object[] { EnemyType.Rioter, at(1, 150, 340), 0f, 0, false });
                e.T = 5f; e.SpawnT = 0f; e.MaxHp = e.Hp = 1e6f;
                bool on = false;
                for (int f = 0; f < 60 * 8 && !on; f++)
                {
                    foreach (var id in g.Enemies.Keys.Where(k => k != e.Id).ToList()) g.Enemies.Remove(id);
                    g.Me.Pos = me;
                    Step(host, dt);
                    on |= g.PitAt(e.Pos) >= 0 && g.Enemies.ContainsKey(e.Id);
                }
                Check(on, "you on the bridge: an enemy comes onto it after you");
            }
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
}
