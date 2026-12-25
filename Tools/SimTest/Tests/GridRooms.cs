using System;
using System.Collections.Generic;
using System.Linq;
using Arena;

// Grid rooms (Docs/GridRooms.md): the core, door spots on built rooms' walls on one lattice;
// nodes and room chests sit at the middle of a grid cell so claiming them puts the fixture in the room's middle.
static partial class Program
{
    static void GridRoomsTest()
    {
        var empty = Expansion.GridCore();  // (the start room with its core: 2 x 2 cells)
        Check(empty.All(Expansion.IsGridCore) && empty.Min(r => r.X) == Expansion.CoreMin.X && empty.Max(r => r.X1) == Expansion.CoreMax.X && empty.Min(r => r.Y) == Expansion.CoreMin.Y && empty.Max(r => r.Y1) == Expansion.CoreMax.Y
            && Expansion.CoreMax.X - Expansion.CoreMin.X == 1800f && Expansion.CoreMax.Y - Expansion.CoreMin.Y == 1800f && Expansion.BoughtCount(empty) == 0, "the core is free rooms, a square of 1800, that don't count towards the room cap");
        var cw = Expansion.Build(empty, Expansion.GridCoreCuts());
        Check(cw.Doors.Length == Expansion.GridCoreCuts().Count && cw.Doors.All(d => d.Width == 450 || d.Width == 900 || d.Width == 1600), "the core's inner walls are opened all along: the hub's four sides and the strips above and below it (" + string.Join(",", cw.Doors.Select(d => d.Width)) + ")");
        Func<float, float, bool> walled = (px, py) => cw.Walls().Any(c => Math.Abs(c.Pos.X - px) <= c.HW && Math.Abs(c.Pos.Y - py) <= c.HH);
        int inside = 0;
        for (float px = Expansion.CoreMin.X + 20f; px < Expansion.CoreMax.X - 19f; px += 10f)
            for (float py = Expansion.CoreMin.Y + 20f; py < Expansion.CoreMax.Y - 19f; py += 10f)
                if (walled(px, py)) inside++;
        Check(inside == 0 && walled(800f, Expansion.CoreMin.Y) && walled(800f, Expansion.CoreMax.Y) && walled(Expansion.CoreMin.X, 450f) && walled(Expansion.CoreMax.X, 450f),
            "no bit of wall stands inside the core, not even where its rooms' walls cross, but its outer walls do: one open room (" + inside + " walled)");
        var rooms = Expansion.PlacementsFor(empty, PieceShape.Mono);
        Check(rooms.Count == 8 && Enumerable.Range(0, 4).All(sd => rooms.Count(o => o.Side == sd) == 2), "eight door spots round the core, two a side (" + rooms.Count + ")");
        int gc = Expansion.GridCell;
        Check(rooms.All(o => (o.Rooms[0].X - Expansion.GridX0) % gc == 0 && (o.Rooms[0].Y - Expansion.GridY0) % gc == 0 && o.Rooms[0].W == gc && o.Rooms[0].H == gc), "every one is a 9 x 9 cell on the one lattice");
        var right = rooms.First(o => o.Side == 3);
        Check(right.Rooms[0].X == 1700 && right.SX == 1700, "the right wall's spots hang off x = 1700, the core's edge");

        // Every piece, wherever it goes round the core: its doors (not the open seams) sit in the middle of one cell, never on a cell line (owner Nov 19:
        // a 4-long mystery room sharing two cells had its door between them).
        int offCentre = 0, doorsSeen = 0;
        foreach (PieceShape ps in Enum.GetValues(typeof(PieceShape)))
            foreach (var pl in Expansion.PlacementsFor(empty, ps))
            {
                var all = new List<ExpansionRoom>(empty);
                all.AddRange(pl.Rooms);
                foreach (var d in Expansion.Build(all, Expansion.GridCoreCuts()).Doors)
                {
                    if (d.Width > 0f || d.B <= empty.Count)
                        continue;
                    doorsSeen++;
                    float along = d.Vertical ? d.Pos.Y - Expansion.GridY0 : d.Pos.X - Expansion.GridX0;
                    float lineAt = d.Vertical ? d.Pos.X - Expansion.GridX0 : d.Pos.Y - Expansion.GridY0;
                    if (lineAt % gc == 0 && ((along % gc) + gc) % gc != gc / 2)
                        offCentre++;
                }
            }
        Check(doorsSeen > 0 && offCentre == 0, "every piece's door round the core is in the middle of a cell (" + offCentre + " of " + doorsSeen + " off centre)");

        // A chain: a room on the right wall brings its own spots (top, bottom, right), and none overlaps what is built.
        var map = new List<ExpansionRoom>(empty);
        map.AddRange(right.Rooms);
        var next = Expansion.PlacementsFor(map, PieceShape.Mono);
        Check(next.Count > rooms.Count - 1 && next.Any(o => o.Rooms[0].X == right.Rooms[0].X1 && o.Rooms[0].Y == right.Rooms[0].Y), "the new room has spots of its own: another room goes straight out from it");
        Check(next.All(o => !map.Any(b => o.Rooms[0].X < b.X1 && b.X < o.Rooms[0].X1 && o.Rooms[0].Y < b.Y1 && b.Y < o.Rooms[0].Y1)), "no spot on the grown map overlaps a room");

        // Nodes: the ring round the hub and a later cycle each sit at the middle of a room-sized cell that building out along the grid reaches.
        var nodes = new List<MapNode>();
        var kinds = new[] { NodeKind.Chest, NodeKind.Relic, NodeKind.Chest, NodeKind.Chest, NodeKind.Relic, NodeKind.Chest };
        for (int i = 0; i < kinds.Length; i++)
        {
            var n = Expansion.GridNodeFor(7, 0, empty, nodes, kinds[i], i, Expansion.RingTier(i));
            Check(n.HasValue, "ring node " + i + " found a cell");
            if (!n.HasValue) continue;
            Check(!Expansion.NodeClaimed(empty, n.Value) && nodes.All(o => o.Pos.DistanceTo(n.Value.Pos) >= Expansion.NodeApart), "  it is outside the map and " + Expansion.NodeApart / 100 + " tiles from the others");
            nodes.Add(n.Value);
            if (Expansion.RingTier(i) > 0) continue;  // (the middle and outer ones are more rooms out: the tiers below)
            List<ExpansionRoom> chain = GridChainTo(empty, n.Value, 3);
            Check(chain != null && chain.Count - empty.Count <= 2, "  an inner one: two rooms along the door spots claim it (" + (chain == null ? "none" : chain.Count - empty.Count + " rooms") + ")");
            if (chain != null)
            {
                var w = Expansion.Build(chain, null, null, new List<MapNode> { n.Value });
                Check(Expansion.NodeClaimed(chain, n.Value) && w.NodeSpots[0].Equals(n.Value.Pos), "  claimed, the fixture stands at the node: the middle of its room");
            }
        }

        // Node tiers: the ring is two inner, two middle and two outer nodes, and a later cycle's relic is outer (they used to all land inner).
        int[] got = new int[3]; int wrong = 0, none = 0;
        for (int seed = 1; seed <= 20; seed++)
        {
            var tn = new List<MapNode>();
            for (int i = 0; i < 6; i++)
            {
                var n = Expansion.GridNodeFor(seed, 0, empty, tn, kinds[i], i, Expansion.RingTier(i));
                if (!n.HasValue) { none++; continue; }
                if (Expansion.NodeTier(n.Value) != Expansion.RingTier(i)) wrong++;
                got[Expansion.NodeTier(n.Value)]++;
                tn.Add(n.Value);
            }
            var rel = Expansion.GridNodeFor(seed, 2, empty, tn, NodeKind.Relic, -1, Expansion.CycleTier(NodeKind.Relic, 2));
            if (!rel.HasValue || Expansion.NodeTier(rel.Value) != 2) wrong++;
        }
        Check(wrong == 0 && none <= 2 && got[1] >= 38 && got[2] >= 38, "nodes are placed at their tier: inner/middle/outer " + got[0] + "/" + got[1] + "/" + got[2] + " of 40 each (" + none + " found no cell)");
    }

    // The shortest chain of one-cell rooms (at most `depth`) built along door spots whose last room is the cell the node is the middle of; null if none.
    static List<ExpansionRoom> GridChainTo(List<ExpansionRoom> built, MapNode n, int depth)
    {
        for (int d = 1; d <= depth; d++)
        {
            var r = GridChainExact(built, n, d);
            if (r != null) return r;
        }
        return null;
    }

    static List<ExpansionRoom> GridChainExact(List<ExpansionRoom> built, MapNode n, int depth)
    {
        foreach (var o in Expansion.PlacementsFor(built, PieceShape.Mono))
        {
            var m = new List<ExpansionRoom>(built);
            m.AddRange(o.Rooms);
            if (depth == 1 ? o.Mid.Equals(n.Pos) : GridChainExact(m, n, depth - 1) != null)
                return depth == 1 ? m : GridChainExact(m, n, depth - 1);
        }
        return null;
    }

    static void GridRoomsGameTest(float dt)
    {
        var flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
        int port = nextPort++;
        var host = HostAs(new Session { AutoStart = 2, StartWave = 6 }, port, false, "Host", Role.Tank);
        var client = JoinAs(port, false, "Friend", Role.Dps);
        var s = new[] { host, client };
        WaitForGame(host, client, dt);
        var g = host.Game; var cg = client.Game;
        Action noPicks = () => { foreach (var p in g.Players.Values) { p.PendingPicks = p.PendingLegendary = p.PendingMods = p.PendingCards = 0; p.LegendaryQueue.Clear(); p.Offer = null; } };
        Run(s, dt, 20f, () => g.State == MatchState.Fighting && g.Wave == 6, noPicks);
        foreach (var gg in new[] { g, cg })
        {
            gg.Diff.Set(DiffKnob.ArenaExpanding, 1f);
            gg.Expanded.Clear(); gg.Nodes.Clear(); gg.ExpandOpen = true;
        }
        Run(s, dt, 0.6f, () => cg.Expanded.Count == CoreBoxes, noPicks);
        Check(g.Expanded.Count == CoreBoxes && cg.Expanded.Count == CoreBoxes && g.Expanded.All(Expansion.IsGridCore) && g.Openings.Count == Expansion.GridCoreCuts().Count && cg.Openings.Count == Expansion.GridCoreCuts().Count, "a Grid run's bare map gets its core, with the walls inside open, on both screens");
        Check(g.ExpandingOn && cg.ExpandingOn, "the Expanding arena is a Grid run");
    }
}
