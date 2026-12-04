using System;
using System.Collections.Generic;
using System.Linq;
using Arena;

// Trapdoors (Core/Trapdoors.cs): rolled per Combat cell on their own stream, on the floor grid clear of walls, pits and traps;
// a player steps on one, drops into the trapdoor room, and the portal in its corner brings them back up beside it.
static partial class Program
{
    static void TrapdoorsTest(float dt)
    {
        // The roll: seeded from the cell, about 3 in 10 plain Combat cells (Chance, less those with no clear spot), each on whole floor squares, clear of walls and pits.
        int cells = 0, doors = 0, bad = 0, differ = 0;
        for (int cx = -12; cx < 12; cx++)
            for (int cy = -12; cy < 12; cy++)
            {
                var r = new ExpansionRoom { X = Expansion.GridX0 + cx * Expansion.GridCell, Y = Expansion.GridY0 + cy * Expansion.GridCell, W = Expansion.GridCell, H = Expansion.GridCell };
                if (!CellLayouts.TryPlan(CellLayouts.Plans(new List<ExpansionRoom> { r }), cx, cy, out var plan))
                    continue;
                var turned = CellLayouts.TurnedOf(plan);
                if (!turned.Traps.Any(sl => sl[2] == 0))
                    continue;
                cells++;
                var traps = RoomTraps.CellTraps(plan, cx, cy);
                var a = Trapdoors.CellTrapdoor(turned, cx, cy, traps);
                var b = Trapdoors.CellTrapdoor(turned, cx, cy, traps);
                if (a.HasValue != b.HasValue || a.HasValue && a.Value.Pos.FartherThan(b.Value.Pos, 0.01f)) differ++;
                if (!a.HasValue) continue;
                doors++;
                var d = a.Value;
                bool onGrid = Math.Abs(d.Pos.X / RoomTraps.Tile - Math.Round(d.Pos.X / RoomTraps.Tile)) < 0.01 && Math.Abs(d.Pos.Y / RoomTraps.Tile - Math.Round(d.Pos.Y / RoomTraps.Tile)) < 0.01;
                bool clear = RoomTraps.RectFree(turned.Walls, d.Pos.X, d.Pos.Y, d.HalfX, d.HalfY, RoomTraps.SnapGap) && !turned.Pits.Any(p => CellLayouts.InPit(p, d.Pos.X, d.Pos.Y, d.HalfX))
                    && !traps.Any(t => t.Kind != TrapKind.Turret && t.Kind != TrapKind.Laser && Math.Abs(t.Pos.X - d.Pos.X) < t.HalfX + d.HalfX && Math.Abs(t.Pos.Y - d.Pos.Y) < t.HalfY + d.HalfY);
                if (!onGrid || !clear) { bad++; Console.WriteLine("  cell " + cx + "," + cy + ": trapdoor at " + d.Pos + (onGrid ? "" : " off the grid") + (clear ? "" : " on a wall, pit or trap")); }
            }
        float share = cells > 0 ? doors / (float)cells : 0f;
        Check(differ == 0 && share > 0.2f && share < Trapdoors.Chance, "a Combat cell rolls its trapdoor from its place, the same every time (" + doors + " of " + cells + ")");
        Check(bad == 0, "a trapdoor sits on whole floor squares, clear of walls, pits and other traps (" + bad + " bad)");

        // A Cell Editor set trapdoor (kind 4, whole floor squares) comes out as one, exactly where it was set.
        var set = RoomTraps.SetTrapsOf(new[] { new[] { (int)TrapKind.Trapdoor, 200, 350, 100, 100, 0 } }, 0);
        Check(set.Count == 1 && set[0].Kind == TrapKind.Trapdoor && set[0].Pos.CloserThan(new V2(250f, 400f), 0.01f) && set[0].HalfX == 50f && set[0].HalfY == 50f, "a set trapdoor (Cell Editor) is placed exactly as set");

        // In play: the client's player steps on one, drops into the trapdoor room, and the portal brings them back up beside it.
        Trapdoors.Forced = true;
        int port = nextPort++;
        var host = HostAs(new Session { AutoStart = 2, StartWave = 6 }, port, false, "Host", Role.Tank);
        var client = JoinAs(port, false, "Friend", Role.Dps);
        var s = new[] { host, client };
        try
        {
            WaitForGame(host, client, dt);
            var g = host.Game; var cg = client.Game;
            Action calm = () => { foreach (var p in g.Players.Values) { p.PendingPicks = p.PendingLegendary = p.PendingMods = p.PendingCards = 0; p.LegendaryQueue.Clear(); p.Offer = null; } g.Enemies.Clear(); };
            Run(s, dt, 20f, () => g.State == MatchState.Fighting && g.Wave == 6, calm);
            foreach (var gg in new[] { g, cg }) { gg.Diff.Set(DiffKnob.ArenaExpanding, 1f); gg.Expanded.Clear(); gg.Nodes.Clear(); gg.ExpandOpen = true; }
            Run(s, dt, 0.6f, () => cg.Expanded.Count == 2, calm);
            var me = g.Players[1];
            me.Hand[0] = (int)Expansion.MakePieceCard(PieceShape.Mono);
            // (a spot whose cell has a clear trapdoor spot: Forced makes every cell roll one, but not every layout has room for it)
            Func<Placement, bool> doorFits = sp =>
            {
                var r = sp.Rooms[0];
                int cx = (int)Math.Floor((r.X - Expansion.GridX0) / (double)Expansion.GridCell), cy = (int)Math.Floor((r.Y - Expansion.GridY0) / (double)Expansion.GridCell);
                if (!CellLayouts.TryPlan(CellLayouts.Plans(new List<ExpansionRoom> { r }), cx, cy, out var plan))
                    return false;
                var turned = CellLayouts.TurnedOf(plan);
                return turned.SetTraps.Length == 0 && Trapdoors.CellTrapdoor(turned, cx, cy, RoomTraps.CellTraps(plan, cx, cy)).HasValue;
            };
            var spot = Expansion.PlacementsFor(g.Expanded, PieceShape.Mono).First(doorFits);
            g.PlayPieceCard(0, spot.Orient, spot.X, spot.Y);
            Run(s, dt, 1f, () => g.Expanded.Count == 3 && cg.Expanded.Count == 3, calm);
            for (int i = 0; i < g.Expanded.Count; i++) { var r = g.Expanded[i]; r.Unseen = false; g.Expanded[i] = r; }
            Run(s, dt, 0.3f, null, calm);
            var hd = g.RoomTrapList.Where(t => t.Kind == TrapKind.Trapdoor).ToList();
            var cd = cg.RoomTrapList.Where(t => t.Kind == TrapKind.Trapdoor).ToList();
            Check(hd.Count == 1 && cd.Count == 1 && hd[0].Pos.CloserThan(cd[0].Pos, 0.01f), "the built cell has its trapdoor, in the same place on both machines (" + hd.Count + ", " + cd.Count + ")");
            if (hd.Count == 1)
            {
                var door = hd[0];
                var friend = g.Players[2];
                cg.Me.Pos = door.Pos + new V2(door.HalfX + 60f, 0f);
                Run(s, dt, 0.2f, null, calm);
                Check(cg.TrapdoorFallT <= 0f && !Game.InTrapdoorRoom(cg.Me.Pos), "standing beside a trapdoor is safe");
                cg.Me.Pos = door.Pos + new V2(door.HalfX * 0.5f, 0f);
                Run(s, dt, 0.2f, null, calm);
                Check(cg.TrapdoorFallT > 0f && cg.Me.Pos.CloserThan(door.Pos, 1f), "stepping onto a trapdoor drops you through: held on it a moment (" + cg.TrapdoorFallT.ToString("0.00") + " s left)");
                Run(s, dt, 0.6f, null, calm);
                Check(cg.TrapdoorFallT <= 0f && Game.InTrapdoorRoom(cg.Me.Pos) && Game.InTrapdoorRoom(friend.Pos) && cg.TrapdoorFalls == 1, "then lands in the trapdoor room, on both machines (" + cg.Me.Pos + ")");

                cg.Me.Pos = Trapdoors.RoomMin - new V2(100f, 100f);
                Run(s, dt, 0.1f, null, calm);
                V2 lo = Trapdoors.FloorMin, hi = Trapdoors.FloorMax;
                Check(cg.Me.Pos.X >= lo.X && cg.Me.Pos.Y >= lo.Y && cg.Me.Pos.X <= hi.X && cg.Me.Pos.Y <= hi.Y, "its walls keep you in");
                var near = typeof(Game).GetMethod("NearestPlayer", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                Check(near.Invoke(g, new object[] { door.Pos }) == me, "no enemy up on the map targets someone down there");

                cg.Me.Pos = Trapdoors.PortalAt;
                Run(s, dt, 0.3f, null, calm);
                Check(!Game.InTrapdoorRoom(cg.Me.Pos) && cg.Me.Pos.CloserThan(door.Pos, door.HalfX * 1.6f + 40f) && cg.TrapdoorAt(cg.Me.Pos, 0f) < 0 && cg.TrapdoorExits == 1,
                    "the portal in its corner brings you back up beside the trapdoor, not on it (" + cg.Me.Pos + ", door " + door.Pos + ")");
                Run(s, dt, 0.3f, null, calm);
                Check(!Game.InTrapdoorRoom(friend.Pos) && friend.Pos.CloserThan(cg.Me.Pos, 30f), "and the host sees you back up");
            }
        }
        finally
        {
            Trapdoors.Forced = false;
            host.Leave(""); client.Leave("");
        }
    }
}
