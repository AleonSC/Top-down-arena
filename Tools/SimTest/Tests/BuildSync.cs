using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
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
        const BindingFlags Priv = BindingFlags.NonPublic | BindingFlags.Instance;

        // a guest takes every thing as the host has it before sending its own edits (Msg.BuildAsk / Msg.BuildAll)
        Check(g.BuildSynced && c.BuildSynced, "the guest asked for and took the host's things (" + c.BuildSynced + ")");
        var ms = new MemoryStream();
        var bw = new BinaryWriter(ms);
        BuildSync.WriteAll(bw);
        bw.Flush();
        ms.Position = 0;
        var back = BuildSync.ReadAll(new BinaryReader(ms));
        Check(back.Count == BuildSync.Domains && Enumerable.Range(0, BuildSync.Domains).All(d => back[d].Count == BuildSync.Snapshot((BuildDomain)d).Count
            && back[d].All(kv => BuildSync.Snapshot((BuildDomain)d)[kv.Key] == kv.Value)), "the host's whole snapshot reads back the same");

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
        w.Write(CellLayoutEdits.Line(edited)); w.Write(1);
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

        // the host's order wins: a guest's own edit comes back to it and goes in (its copy had moved on meanwhile), unless a newer
        // edit of its own to that thing is still on its way
        string hostHas = CellLayoutEdits.Line(CellLayouts.All[i]);
        var stale = CellLayoutEdits.Clone(CellLayouts.All[i]);
        stale.Walls = new[] { new[] { 100, 100, 50, 50 } };
        w = Proto.Begin(Msg.BuildEdit);
        w.Write(c.MyId); w.Write((byte)BuildDomain.Cell); w.Write(edited.Name);
        edited.Walls = new[] { new[] { 250, 250, 100, 100 } };
        string mine = CellLayoutEdits.Line(edited);
        w.Write(mine); w.Write(7);
        client.SendToHost(Proto.End(w));
        Step(client, dt); Step(host, dt);
        var seen = (Dictionary<string, string>[])typeof(Game).GetField("buildSeen", Priv).GetValue(c);
        BuildSync.Apply(BuildDomain.Cell, edited.Name, CellLayoutEdits.Line(stale));  // (the guest's copy, as another edit had left it)
        seen[(int)BuildDomain.Cell][edited.Name] = CellLayoutEdits.Line(stale);
        var seqOf = (Dictionary<string, int>)typeof(Game).GetField("buildSeqOf", Priv).GetValue(c);
        seqOf.Clear();  // (no newer edit of the guest's own on its way: raw messages here, not its own)
        int cIn = c.BuildEditsIn;
        Step(client, dt);
        Check(CellLayoutEdits.Line(CellLayouts.All[i]) == mine && c.BuildEditsIn > cIn, "the host's echo of a guest's own edit goes in on the guest (" + (c.BuildEditsIn - cIn) + " in)");
        seqOf[(int)BuildDomain.Cell + "\n" + edited.Name] = 99;
        w = Proto.Begin(Msg.BuildEdit);
        w.Write(c.MyId); w.Write((byte)BuildDomain.Cell); w.Write(edited.Name); w.Write(hostHas); w.Write(8);
        client.SendToHost(Proto.End(w));
        Step(client, dt); Step(host, dt);
        BuildSync.Apply(BuildDomain.Cell, edited.Name, mine);
        seen[(int)BuildDomain.Cell][edited.Name] = mine;
        Step(client, dt);
        Check(CellLayoutEdits.Line(CellLayouts.All[i]) == mine, "an older echo is skipped while a newer edit of the guest's is on its way");
        seqOf.Clear();
        steps();

        // bad edits: from no player, a line for another thing, a hub plan or arena 'taken away'
        int hostIn = g.BuildEditsIn;
        var bad = new MemoryStream();
        var bb = new BinaryWriter(bad);
        bb.Write(999); bb.Write((byte)BuildDomain.Cell); bb.Write(edited.Name); bb.Write(CellLayoutEdits.Line(stale)); bb.Write(1);
        bb.Flush();
        bad.Position = 0;
        g.OnBuildEdit(999, new BinaryReader(bad));
        Check(g.BuildEditsIn == hostIn && CellLayoutEdits.Line(CellLayouts.All[i]) == mine, "an edit from a peer that is no player is ignored");
        var other = CellLayoutEdits.Clone(CellLayouts.All[0]);
        Check(!BuildSync.Apply(BuildDomain.Cell, edited.Name, CellLayoutEdits.Line(other)), "a line for another cell under this one's name is refused");
        string hubKey = BuildSync.Snapshot(BuildDomain.Hub).Keys.First(), arenaKey = BossArenas.All[0].Name;
        Check(!BuildSync.Apply(BuildDomain.Hub, hubKey, "") && !BuildSync.Apply(BuildDomain.Arena, arenaKey, ""), "a hub plan or boss arena can't be 'taken away' (no fake UNDO step)");

        // the canvas's rooms go by id, not by place: a cell taken away before a spawned one leaves it standing, on both machines
        var early = CellGen.Empty("Sync test early");
        early.Made = true;
        var late = CellGen.Empty("Sync test late");
        late.Made = true;
        CellLayouts.Add(early);
        CellLayouts.Add(late);
        steps();
        var cat = CellShowcase.Catalog();
        int pick = CellShowcase.IndexOf(cat, "cell:Sync test late");
        Check(pick >= 0 && g.CellEdSpawn(pick, 5, 5), "the host spawns the late cell's room");
        steps();
        Check(c.CellEdEntries.Count == 1 && c.CellEdEntries[0].Id == "cell:Sync test late" && c.CellEdEntries[0].X == 5, "the guest has the same room, by id ("
            + string.Join(",", c.CellEdEntries.Select(e => e.Id)) + ")");
        BuildSync.Apply(BuildDomain.Cell, "Sync test early", "");
        g.CellEdRebuild();
        c.CellEdRebuild();
        Check(g.CellEdEntries.Count == 1 && g.CellEdEntries[0].Name == "Sync test late" && c.CellEdEntries.Count == 1 && c.CellEdEntries[0].Name == "Sync test late",
            "with an earlier cell gone the later cell's room stays (host " + g.CellEdEntries.Count + ", guest " + c.CellEdEntries.Count + ")");
        BuildSync.Apply(BuildDomain.Cell, "Sync test late", "");
        g.CellEdClear();
        steps();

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

        // a forced-open duel room's quiet: shifted when a room comes off the map, gone with the map
        var quiet = (HashSet<int>)typeof(Game).GetField("devQuietDuels", Priv).GetValue(g);
        quiet.Clear();
        quiet.Add(2); quiet.Add(3); quiet.Add(5);
        typeof(Game).GetMethod("RoomRemovedAt", Priv).Invoke(g, new object[] { 2 });  // (room 2 is area 3)
        Check(quiet.Count == 2 && quiet.Contains(2) && quiet.Contains(4), "a room off the map shifts the quiet duel rooms after it (" + string.Join(",", quiet) + ")");
        typeof(Game).GetMethod("ResetExpansion", Priv).Invoke(g, null);
        Check(g.DevQuietDuelCount == 0, "a map reset clears them");

        CellLayouts.All = cellsBefore;
        RoomDesigns.Parse(roomsBefore);
        host.Leave("");
        client.Leave("");
        CellLayouts.ClearForced();
    }
}
