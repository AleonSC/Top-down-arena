using System;
using System.Linq;
using Arena;

static partial class Program
{
    // Live build sync (BuildSync.cs, BuildCursors.cs): in the Cell Editor mode an edit on any machine reaches every other within a moment.
    // Both games share this process's static lists (the layouts, rooms, plans), so each check stands in for "the other machine" by
    // watching what went over the wire (BuildEditsOut / In) and putting things back between steps as the other machine would have them.
    static void BuildSyncTest(float dt)
    {
        int port = nextPort++;
        var host = HostAs(new Session { AutoStart = 2 }, port, false, "Host", Role.Dps, 0, 0);
        host.Mode = GameMode.CellEditor;
        var client = JoinAs(port, false, "Guest", Role.Healer);
        WaitForGame(host, client, dt);
        var g = host.Game;
        var c = client.Game;
        Action steps = () => { for (int f = 0; f < 30; f++) { Step(host, dt); Step(client, dt); } };
        steps();
        var cellsBefore = CellLayouts.All.ToArray();
        var roomsBefore = RoomDesigns.Text();

        // the wire: a line the host gets from a guest is applied and sent on
        var start = CellGen.Empty("Sync test cell");
        start.Made = true;
        int i = CellLayouts.Add(start);
        steps();
        Check(g.BuildEditsOut + c.BuildEditsOut > 0, "a new cell goes out to the others (" + g.BuildEditsOut + " / " + c.BuildEditsOut + ")");

        // an edit arriving: apply a line from 'elsewhere' through Apply, as a received edit would
        var edited = CellLayoutEdits.Clone(CellLayouts.All[i]);
        edited.Walls = new[] { new[] { 300, 300, 100, 100 } };
        string line = CellLayoutEdits.Line(edited);
        Check(BuildSync.Apply(BuildDomain.Cell, edited.Name, line) && CellLayoutEdits.Line(CellLayouts.All[i]) == line, "an edited cell's line puts the edit in");
        Check(!BuildSync.Apply(BuildDomain.Cell, edited.Name, line), "the same line again changes nothing (no echo)");

        // the full path: a guest's message to the host, applied there and sent on (the counters move on both sides)
        int inBefore = g.BuildEditsIn + c.BuildEditsIn;
        var w = Proto.Begin(Msg.BuildEdit);
        w.Write(c.MyId); w.Write((byte)BuildDomain.Cell); w.Write(edited.Name);
        edited.Walls = new[] { new[] { 200, 200, 100, 100 } };
        w.Write(CellLayoutEdits.Line(edited));
        client.SendToHost(Proto.End(w));
        steps();
        Check(g.BuildEditsIn > 0 && CellLayouts.All[i].Walls.Length == 1 && CellLayouts.All[i].Walls[0][0] == 200, "a guest's edit lands on the host (" + (g.BuildEditsIn + c.BuildEditsIn - inBefore) + " in)");

        // TEAM UNDO / REDO: the host keeps everyone's edits in one history; a guest's UNDO takes back the guest's edit, REDO makes it again
        Check(g.BuildUndoCount > 0, "the host keeps the edits for TEAM UNDO (" + g.BuildUndoCount + ")");
        Check(c.BuildUndoCount == g.BuildUndoCount, "the guest sees how many there are (" + c.BuildUndoCount + " / " + g.BuildUndoCount + ")");
        c.BuildTeamUndo(false);
        steps();
        Check(CellLayouts.All[i].Walls.Length == 1 && CellLayouts.All[i].Walls[0][0] == 300 && g.BuildRedoCount == 1, "a guest's TEAM UNDO puts the last edit back (walls at "
            + (CellLayouts.All[i].Walls.Length > 0 ? CellLayouts.All[i].Walls[0][0] : -1) + ", " + g.BuildRedoCount + " to redo)");
        c.BuildTeamUndo(true);
        steps();
        Check(CellLayouts.All[i].Walls.Length == 1 && CellLayouts.All[i].Walls[0][0] == 200 && g.BuildRedoCount == 0, "TEAM REDO makes it again");

        // taken away: an empty line removes a cell of yours
        Check(BuildSync.Apply(BuildDomain.Cell, edited.Name, "") && !CellLayouts.All.Any(l => l.Name == edited.Name), "an empty line takes a new cell away");

        // rooms: a room's line adds or replaces it, an empty one removes it
        var room = new RoomDesign { Name = "Sync test room", Shape = PieceShape.Mono };
        room.Fit();
        string rl = RoomDesigns.Line(room);
        Check(BuildSync.Apply(BuildDomain.Room, room.Name, rl) && RoomDesigns.All.Any(d => d.Name == room.Name), "a room's line adds it");
        Check(BuildSync.Apply(BuildDomain.Room, room.Name, "") && !RoomDesigns.All.Any(d => d.Name == room.Name), "an empty line takes the room away");
        Check(BuildSync.Snapshot(BuildDomain.Hub).Count > 0 && BuildSync.Snapshot(BuildDomain.Arena).Count == BossArenas.All.Length, "hub plans and boss arenas are synced things too");

        // pointers: each guest's reaches the host, and everyone's comes back
        c.SetBuildCursor(new V2(1234f, -567f), BuildCursors.Overhead, "Open Plaza");
        g.SetBuildCursor(new V2(10f, 20f), BuildCursors.Editing, "Core");
        steps();
        Check(g.BuildCursorsNow.TryGetValue(c.MyId, out var gc) && Math.Abs(gc.At.X - 1234f) < 1f && gc.State == BuildCursors.Overhead && gc.What == "Open Plaza",
            "the host sees the guest's pointer and what it edits");
        Check(c.BuildCursorsNow.TryGetValue(g.MyId, out var cc) && cc.State == BuildCursors.Editing && cc.What == "Core", "the guest sees the host's");

        CellLayouts.All = cellsBefore;
        RoomDesigns.Parse(roomsBefore);
        host.Leave("");
        client.Leave("");
        CellLayouts.ClearForced();
    }
}
