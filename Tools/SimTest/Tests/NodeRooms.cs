using System;
using System.Collections.Generic;
using System.Linq;
using Arena;

// Node rooms (Docs/NodeRooms.md, owner Dec 6): a shrine or relic waits in a sealed one-cell room one cell out from the map; a piece next to it
// opens it from any side; its cell's NODE spot (Cell Editor) is where the node stands, the cell's middle with no node room of yours.
static partial class Program
{
    static void NodeRoomsTest()
    {
        int gc = Expansion.GridCell;
        var core = Expansion.GridCore();
        var none = new List<MapNode>();

        // Placed: one cell on the lattice, sealed and apart from the map, its node in the middle, the same each time
        var got = Expansion.GridNodeRoomFor(5, 0, NodeKind.Shrine, core, none, out MapNode nd);
        Check(got.HasValue, "a node room finds a spot off the core");
        if (!got.HasValue) return;
        var r = got.Value;
        bool lattice = (r.X - Expansion.GridX0) % gc == 0 && (r.Y - Expansion.GridY0) % gc == 0 && r.W == gc && r.H == gc;
        Check(r.Floating && r.Kind == RoomKind.Node && lattice && nd.Kind == NodeKind.Shrine && nd.X == r.X + gc / 2 && nd.Y == r.Y + gc / 2,
            "it is one cell on the lattice, a floating node room, its shrine in the middle (" + r.X + "," + r.Y + ")");
        Check(Expansion.GridNodeRoomFor(5, 0, NodeKind.Shrine, core, none, out MapNode nd2).Value.Equals(r) && nd2.Equals(nd), "the same spot each time from the seed");
        Check(!core.Any(c => c.X < r.X1 + 1 && r.X - 1 < c.X1 && c.Y < r.Y1 + 1 && r.Y - 1 < c.Y1), "it touches nothing of the map");
        var map = new List<ExpansionRoom>(core) { r };
        var nodes = new List<MapNode> { nd };
        Check(Expansion.NodeRoomsWaiting(map, nodes, NodeKind.Shrine) == 1 && Expansion.NodeRoomsWaiting(map, nodes, NodeKind.Relic) == 0 && !Expansion.NodeClaimed(map, nd),
            "it waits sealed, its shrine not yet claimed");
        Check(!Expansion.OpenNodeRooms(map) && map[map.Count - 1].Floating, "nothing reaches it: it stays sealed");
        Func<GridSpot, bool> onR = sp => !(sp.X == r.X && sp.Y == r.Y) && ((sp.SX == r.X || sp.SX == r.X1) && sp.SY > r.Y && sp.SY < r.Y1 || (sp.SY == r.Y || sp.SY == r.Y1) && sp.SX > r.X && sp.SX < r.X1);  // (a spot off its walls, not into it)
        Check(!Expansion.GridSpots(map).Any(onR), "a sealed node room has no door spots of its own");
        var w0 = Expansion.Build(map, null, null, nodes);
        Check(w0.Areas[map.Count].Sealed && w0.Areas[map.Count].Name == "Shrine Room" && w0.NodeSpots[0].Equals(nd.Pos), "the map shows a sealed Shrine room, its node in the middle");
        var relic = Expansion.GridNodeRoomFor(5, 0, NodeKind.Relic, map, nodes, out MapNode rn);
        Check(relic.HasValue && !(relic.Value.X < r.X1 + 1 && r.X - 1 < relic.Value.X1 && relic.Value.Y < r.Y1 + 1 && r.Y - 1 < relic.Value.Y1),
            "a relic room waits apart from the shrine room");

        // Joined: a single in the cell between opens it for good; its node is claimed and its other sides take door spots
        var bridge = Expansion.PlacementsFor(map, PieceShape.Mono).FirstOrDefault(o => o.Rooms.Any(q => (q.X1 == r.X || q.X == r.X1) && q.Y < r.Y1 && r.Y < q.Y1 || (q.Y1 == r.Y || q.Y == r.Y1) && q.X < r.X1 && r.X < q.X1));
        Check(bridge.Rooms != null, "a single fits in the cell between the map and the node room");
        if (bridge.Rooms == null) return;
        map.AddRange(bridge.Rooms);
        Check(Expansion.OpenNodeRooms(map) && !map[core.Count].Floating && map[core.Count].Kind == RoomKind.Node && Expansion.NodeClaimed(map, nd),
            "built, it joins the map: the node room opens and its shrine is claimed");
        Check(Expansion.NodeRoomsWaiting(map, nodes, NodeKind.Shrine) == 0, "and no shrine room waits now");
        var spots = Expansion.GridSpots(map);
        int sides = 0;
        foreach (var side in new Func<GridSpot, bool>[] { sp => sp.SX == r.X, sp => sp.SX == r.X1, sp => sp.SY == r.Y, sp => sp.SY == r.Y1 })
            sides += spots.Any(sp => onR(sp) && side(sp)) ? 1 : 0;
        Check(sides == 3, "its three other sides take door spots (" + sides + ")");
        int area = core.Count + 1;
        var other = Expansion.PlacementsFor(map, PieceShape.Mono).FirstOrDefault(o => o.Rooms.Count == 1 && !bridge.Rooms.Any(q => q.X == o.Rooms[0].X && q.Y == o.Rooms[0].Y) && Expansion.Touches(r, o.Rooms[0].X, o.Rooms[0].Y, o.Rooms[0].X1, o.Rooms[0].Y1));
        Check(other.Rooms != null, "a second single fits on another side");
        if (other.Rooms != null)
        {
            map.AddRange(other.Rooms);
            var w = Expansion.Build(map, null, null, nodes);
            Check(w.Doors.Count(d => d.Joins(area)) >= 2 && !w.Areas[area].Sealed && w.Areas[area].Name == "Shrine Room", "any side opens: a door to each room touching it (" + w.Doors.Count(d => d.Joins(area)) + ")");
        }

        // Your node rooms: the NODE spot, the tag, and a piece never rolling one
        var keepCells = CellLayouts.All;
        var keepRooms = RoomDesigns.All;
        bool keepOld = CellLayouts.OldRoll;
        CellLayouts.OldRoll = false;  // (the game's roll: a room with none of yours of its shape is bare floor)
        try
        {
            var cell = CellGen.Empty("Altar");
            cell.Walls = new[] { new[] { 250, 250, 100, 100 } };  // (a block in the middle: the node can't stand there)
            cell.Node = new[] { 150, 450 };
            cell.Made = true;
            var back = CellLayoutEdits.FromLine(CellLayoutEdits.Line(cell).Split('\t'), 0);
            Check(back.Node != null && back.Node[0] == 150 && back.Node[1] == 450 && CellLayoutEdits.Line(back) == CellLayoutEdits.Line(cell), "a cell's NODE spot reads back from its line");
            Check(CellLayoutEdits.FromLine(CellLayoutEdits.Line(CellGen.Empty("Plain")).Split('\t'), 0).Node == null, "a cell with no NODE spot reads back none");
            Check(LayoutFold.CopyText(cell).Contains("Node = new[] { 150, 450 }"), "the code fold writes it");
            var mid = CellLayoutEdits.Clone(cell); mid.Node = new[] { 300, 300 };
            Check(CellLayoutEdits.Problems(cell).Count == 0 && CellLayoutEdits.Problems(mid).Any(t => t.Contains("NODE")), "a NODE spot in a wall is a problem; on clear floor it isn't");
            Check(CellLayouts.Mirrored(cell).Node[0] == CellLayouts.Cell - 150, "a mirrored cell's NODE spot flips with it");

            int at = CellLayouts.Add(cell);
            var room = RoomDesign.New("Shrine nook", PieceShape.Mono);
            room.Live = true; room.Node = true;
            room.Slots[0].Add(new RoomPick("Altar", 1, 0));
            var tagged = RoomDesigns.ParseRoom(RoomDesigns.Line(room));
            Check(tagged != null && tagged.Node && RoomDesigns.Line(tagged) == RoomDesigns.Line(room), "a room's NODE ROOM tag reads back");
            var plainRoom = RoomDesign.New("Plain", PieceShape.Mono);
            plainRoom.Slots[0].Add(new RoomPick("Altar", 1, 0));
            Check(!RoomDesigns.ParseRoom(RoomDesigns.Line(plainRoom)).Node, "an old line (no tag) is a piece's room");
            var two = RoomDesign.New("Long", PieceShape.Domino); two.Node = true;
            two.Slots[0].Add(new RoomPick("Altar", 1, 0)); two.Slots[1].Add(new RoomPick("Altar", 1, 0));
            var noSpot = RoomDesign.New("Bare", PieceShape.Mono); noSpot.Node = true;
            noSpot.Slots[0].Add(new RoomPick(keepCells.Length > 0 ? keepCells[0].Name : "Altar", 1, 0));
            Check(RoomDesigns.Problems(room).Count == 0 && RoomDesigns.Problems(two).Any(t => t.Contains("one cell")) && (keepCells.Length == 0 || RoomDesigns.Problems(noSpot).Any(t => t.Contains("NODE"))),
                "a node room is one cell whose cell has a NODE spot");
            RoomDesigns.All = new List<RoomDesign> { room };
            Check(Enumerable.Range(0, 12).All(k => RoomDesigns.Roll(new List<int[]> { new[] { k, 3 } }) == null) && Enumerable.Range(0, 12).All(k => RoomDesigns.Roll(new List<int[]> { new[] { k, 3 } }, 0, 0, true) != null),
                "a piece never rolls a node room; a node room rolls only those");
            var relicOnly = RoomDesign.New("Reliquary", PieceShape.Mono);
            relicOnly.Live = true; relicOnly.Node = true; relicOnly.NodeFor = (byte)(NodeKind.Relic + 1);
            relicOnly.Slots[0].Add(new RoomPick("Altar", 1, 0));
            var relicBack = RoomDesigns.ParseRoom(RoomDesigns.Line(relicOnly));
            Check(RoomDesigns.Line(relicOnly).EndsWith("\trelic") && relicBack.Node && relicBack.NodeFor == relicOnly.NodeFor, "a RELIC room's tag reads back");
            RoomDesigns.All = new List<RoomDesign> { relicOnly };
            Func<int, int, bool> rolls = (k, kind) => RoomDesigns.Roll(new List<int[]> { new[] { k, 3 } }, 0, 0, true, kind) != null;
            Check(Enumerable.Range(0, 12).All(k => rolls(k, (int)NodeKind.Relic) && !rolls(k, (int)NodeKind.Shrine) && rolls(k, -1)),
                "a RELIC room rolls for a relic's room (and an old save's, kind unknown), never a shrine's");
            var kept = r; kept.Kind = RoomKind.Node; kept.Mini = (byte)(NodeKind.Shrine + 1);
            var relicKept = kept; relicKept.Mini = (byte)(NodeKind.Relic + 1);
            Check(!CellLayouts.Plans(new List<ExpansionRoom> { kept }).Values.Any(pl => pl.Layout == at) && CellLayouts.Plans(new List<ExpansionRoom> { relicKept }).Values.Any(pl => pl.Layout == at),
                "a shrine's room skips a RELIC room; a relic's room rolls it");
            Check(r.Mini == (byte)(NodeKind.Shrine + 1), "a placed node room keeps its node's kind");
            RoomDesigns.All = new List<RoomDesign> { room };

            var built = new List<ExpansionRoom>(core) { r };
            built.AddRange(bridge.Rooms);
            Expansion.OpenNodeRooms(built);
            var plans = CellLayouts.Plans(built);
            CellLayouts.CellOf(r.X + 1, r.Y + 1, out int cx, out int cy);
            Check(plans.TryGetValue(CellLayouts.CellKey(cx, cy), out var plan) && plan.Layout == at, "the node room takes your node room's cell");
            var bw = Expansion.Build(built, null, null, nodes);
            var want = CellLayouts.ToWorld(new V2(r.X, r.Y), CellLayouts.TurnedOf(plan).Node[0], CellLayouts.TurnedOf(plan).Node[1]);
            Check(bw.NodeSpots[0].DistanceTo(want) < 1f && bw.NodeSpots[0].DistanceTo(nd.Pos) > 50f, "its shrine stands on the NODE spot, off the walled middle (" + bw.NodeSpots[0].X + "," + bw.NodeSpots[0].Y + ")");
            var sealedMap = new List<ExpansionRoom>(core) { r };
            Check(Expansion.Build(sealedMap, null, null, nodes).NodeSpots[0].DistanceTo(want) < 1f, "it stands there while the room still waits too");
            var pieceMap = new List<ExpansionRoom>(core) { new ExpansionRoom { Parent = 0, X = r.X, Y = r.Y, W = gc, H = gc, Kind = RoomKind.Combat, Piece = Expansion.PieceBase } };
            Check(!CellLayouts.Plans(pieceMap).ContainsKey(CellLayouts.CellKey(cx, cy)), "a piece in that cell stays bare floor (your only room there is a node room)");
        }
        finally
        {
            CellLayouts.All = keepCells;
            CellLayouts.ForgetTurned();
            RoomDesigns.All = keepRooms;
            CellLayouts.OldRoll = keepOld;
        }
    }

    /// A Grid run's boss cycle places one shrine room and one relic room; while one waits, the next cycle adds none of its kind; the client gets them.
    static void NodeRoomsGameTest(float dt)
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
        var place = typeof(Game).GetMethod("PlaceFloatingRooms", flags);
        var cycleField = typeof(Game).GetField("floatCycle", flags);
        cycleField.SetValue(g, -1);
        place.Invoke(g, null);
        Check(!g.Expanded.Any(q => q.Kind == RoomKind.Node), "no node room waits on the map any more (owner Dec 26: cards place them)");
        g.WaitingRooms = true;  // (as a saved run's were placed)
        cycleField.SetValue(g, -1);
        place.Invoke(g, null);
        var rooms = g.Expanded.Where(q => q.Kind == RoomKind.Node).ToList();
        Check(rooms.Count == 2 && rooms.All(q => q.Floating) && Expansion.NodeRoomsWaiting(g.Expanded, g.Nodes, NodeKind.Shrine) == 1 && Expansion.NodeRoomsWaiting(g.Expanded, g.Nodes, NodeKind.Relic) == 1,
            "a boss cycle places one shrine room and one relic room, both waiting (" + rooms.Count + ")");
        var relicNode = g.Nodes.FirstOrDefault(n => n.Kind == NodeKind.Relic);
        int faction = ((g.Wave - 1) / Expansion.Milestone) % Game.BossCycle.Length;
        Check(Relics.IsFaction(Relics.Held(relicNode)) && Relics.FactionOf(Relics.Held(relicNode)) == faction, "the relic room holds one of the cycle's boss faction's relics");
        Check(g.Nodes.Count == 2 && g.Nodes.All(n => !Expansion.NodeClaimed(g.Expanded, n)), "with no node room of yours LIVE they're bare, their nodes waiting in the middle");
        int before = g.Expanded.Count;
        cycleField.SetValue(g, -1);
        place.Invoke(g, null);
        Check(g.Expanded.Count == before, "while they wait, a new cycle adds no more (one of each at a time)");
        Run(s, dt, 0.6f, () => cg.Expanded.Count == g.Expanded.Count && cg.Nodes.Count == g.Nodes.Count, noPicks);
        Check(cg.Expanded.Count(q => q.Kind == RoomKind.Node && q.Floating) == 2 && cg.Nodes.SequenceEqual(g.Nodes), "the client gets the node rooms and their nodes");
        host.Leave(""); client.Leave("");
    }
}
