using System;
using System.Collections.Generic;
using System.Linq;
using Arena;

// Dev Kit DELETE CELL (Core/DevCells.cs): a cell cut out of its room's box, the rest regrouped and joined, the map sent to everyone.
static partial class Program
{
    static V2 MidOfCell(ExpansionRoom r, int col, int row) => new V2(r.X + col * Expansion.GridCell + Expansion.GridCell / 2f, r.Y + row * Expansion.GridCell + Expansion.GridCell / 2f);

    /// Every box's parent is in range, every leg leads back to a head, and no two boxes overlap.
    static bool MapSound(List<ExpansionRoom> map, out string why)
    {
        why = null;
        for (int i = 0; i < map.Count; i++)
        {
            var r = map[i];
            if (r.Parent < 0 || r.Parent > map.Count) { why = "box " + i + " parent " + r.Parent + " out of range"; return false; }
            int h = Expansion.HeadOf(map, i);
            if (h < 0 || h >= map.Count || map[h].Piece != 0) { why = "box " + i + " has no head"; return false; }
            for (int j = i + 1; j < map.Count; j++)
            {
                var q = map[j];
                if (r.X < q.X1 && q.X < r.X1 && r.Y < q.Y1 && q.Y < r.Y1) { why = "boxes " + i + " and " + j + " overlap"; return false; }
            }
        }
        return true;
    }

    static long FloorOf(List<ExpansionRoom> map) => map.Sum(r => (long)r.W * r.H);

    static void DevCellsTest(float dt)
    {
        const long cell = (long)Expansion.GridCell * Expansion.GridCell;

        // A three-cell line cut in the middle: two rooms left, a cell's floor less, the cut spot in no box.
        var map = Expansion.GridCore();
        map.AddRange(Expansion.PlacementsFor(map, PieceShape.TriI)[0].Rooms);
        int line = map.Count - 1;
        var lr = map[line];
        bool across = lr.W >= lr.H;
        var mid = MidOfCell(lr, across ? 1 : 0, across ? 0 : 1);
        long before = FloorOf(map);
        int heads0 = map.Count(r => r.Piece == 0);
        bool cut = Expansion.CutCell(map, mid, out int removed);
        string why;
        bool sound = MapSound(map, out why);
        Console.WriteLine("  line cut in the middle: {0}, boxes {1}, heads {2} -> {3}, removed {4}, {5}", cut, map.Count, heads0, map.Count(r => r.Piece == 0), removed, why ?? "sound");
        Check(cut && sound, "cutting a line's middle cell leaves a sound map (" + (why ?? "ok") + ")");
        Check(FloorOf(map) == before - cell, "the cut takes exactly one cell of floor");
        Check(Expansion.BoxAt(map, mid) < 0, "nothing is left at the cut cell");
        Check(map.Count(r => r.Piece == 0) == heads0 + 1, "the line cut in two is two rooms");

        // A one-cell room hanging off another: the box goes, the rooms after it move down, a room hung off it rejoins the map.
        map = Expansion.GridCore();
        map.AddRange(Expansion.PlacementsFor(map, PieceShape.Mono)[0].Rooms);
        int mono = map.Count - 1;
        map.AddRange(Expansion.PlacementsFor(map, PieceShape.Domino)[0].Rooms);
        int count = map.Count;
        before = FloorOf(map);
        cut = Expansion.CutCell(map, MidOfCell(map[mono], 0, 0), out removed);
        sound = MapSound(map, out why);
        Console.WriteLine("  one-cell room cut: removed {0} (was {1}), boxes {2} -> {3}, {4}", removed, mono, count, map.Count, why ?? "sound");
        Check(cut && removed == mono && map.Count == count - 1 && sound, "a one-cell room's box comes off and the map stays sound");
        Check(FloorOf(map) == before - cell, "and only its cell of floor goes");
        Check(!Expansion.CutCell(map, new V2(-50000f, -50000f), out removed) && removed < 0, "a click on nothing cuts nothing");

        // A square's cells can go one by one (the core's side strips stay), every map left sound.
        map = Expansion.GridCore();
        map.AddRange(Expansion.PlacementsFor(map, PieceShape.TetO)[0].Rooms);
        bool allSound = true;
        int cuts = 0;
        for (int guard = 0; guard < 20 && map.Count > CoreBoxes; guard++)
        {
            var r = map[map.Count - 1];
            if (!Expansion.CutCell(map, MidOfCell(r, 0, 0), out removed)) break;
            cuts++;
            if (!MapSound(map, out why)) { allSound = false; break; }
        }
        Console.WriteLine("  a square cut cell by cell: {0} cuts, {1}", cuts, allSound ? "sound each time" : why);
        Check(allSound && map.Count == CoreBoxes && cuts == 4, "a square's four cells cut one by one leave the core, sound at each step");

        // In a game: the host cuts the cell a player stands in; they step onto floor, the client gets the same map.
        int port = nextPort++;
        var host = HostAs(new Session { AutoStart = 2, StartWave = 3 }, port, false, "Host", Role.Tank);
        var client = JoinAs(port, false, "Friend", Role.Dps);
        WaitForGame(host, client, dt);
        var g = host.Game;
        g.Diff.Set(DiffKnob.ArenaExpanding, 1f);
        for (int i = 0; i < 600 && !g.RoomsOn; i++) { host.Poll(); g.FixedStep(dt, new PlayerInput()); g.Update(dt); client.Poll(); client.Game.FixedStep(dt, new PlayerInput()); }
        map = Expansion.GridCore();
        map.AddRange(Expansion.PlacementsFor(map, PieceShape.TriI)[0].Rooms);
        UseMap(new[] { g, client.Game }, map);
        lr = map[map.Count - 1];
        across = lr.W >= lr.H;
        mid = MidOfCell(lr, across ? 1 : 0, across ? 0 : 1);
        var p = g.Players.Values.First();
        p.Pos = p.Disp = mid;
        bool clientCant = !client.Game.DevDeleteCellAt(mid);
        bool did = g.DevDeleteCellAt(mid);
        for (int i = 0; i < 5; i++) { host.Poll(); client.Poll(); }
        var w = g.CurrentWorld;
        bool onFloor = w.Areas.Any(a => a.Contains(p.Pos));
        bool same = client.Game.Expanded.Count == g.Expanded.Count && client.Game.Expanded.Select((r, i) => r.X == g.Expanded[i].X && r.W == g.Expanded[i].W && r.Parent == g.Expanded[i].Parent).All(x => x);
        Console.WriteLine("  in a game: cut {0}, client refused {1}, player on floor {2} at {3}, client map same {4} ({5} boxes)", did, clientCant, onFloor, p.Pos, same, g.Expanded.Count);
        Check(did && clientCant, "only the host deletes a cell");
        Check(onFloor, "whoever stood in the cell steps onto floor");
        Check(same, "the client gets the map with the cell gone");
        for (int i = 0; i < 60; i++)  // (the game runs on over the cut map)
        { host.Poll(); g.FixedStep(dt, new PlayerInput()); g.Update(dt); client.Poll(); client.Game.FixedStep(dt, new PlayerInput()); client.Game.Update(dt); }
        host.Leave(""); client.Leave("");
    }
}
