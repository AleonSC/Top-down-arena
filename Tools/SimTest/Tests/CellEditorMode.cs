using System;
using System.Linq;
using Arena;

static partial class Program
{
    // The Cell Editor mode (CellEditorMode.cs, CellShowcase.cs): a blank canvas, held between waves, where the host spawns any catalog
    // room, removes one or clears them all; THIS ROOM and WARP find each, and every machine builds the same rooms.
    static void CellEditorModeTest(float dt)
    {
        int port = nextPort++;
        var host = HostAs(new Session { AutoStart = 2 }, port, false, "Host", Role.Dps, 0, 0);
        host.Mode = GameMode.CellEditor;
        var client = JoinAs(port, false, "Guest", Role.Healer);
        WaitForGame(host, client, dt);
        var g = host.Game;
        var c = client.Game;
        for (int f = 0; f < 60 * 3; f++) { Step(host, dt); Step(client, dt); }
        Action settle = () => { for (int f = 0; f < 20; f++) { Step(host, dt); Step(client, dt); } };

        var cat = CellShowcase.Catalog();
        int layouts = CellLayouts.All.Length, sets = 0;
        for (int i = 0; i < CellLayouts.All.Length; i++) sets += CellLayouts.All[i].Sets.Length;
        int shapes = Enum.GetValues(typeof(PieceShape)).Length;
        Check(g.Running && c.Running && g.CellEdOn && c.CellEdOn && g.Mode == GameMode.CellEditor && g.ExpandingOn && g.RoomsOn,
            "the Cell Editor mode starts on every machine as a Grid run (" + g.Mode + ", rooms " + g.RoomsOn + ")");
        Check(cat.Count == layouts + sets + shapes + RoomDesigns.All.Sum(d => d.Sets ? d.SetList.Count : 1)
            && cat.Count(e => e.Group == CellShowcase.Group.Shapes) == shapes,
            "the catalog holds every layout, content set, piece shape and hand-made room (" + cat.Count + " rooms)");

        // a blank canvas: no rooms, no walls, no cover, a floor many cells wide
        var w0 = g.ExpansionWorld;
        Check(g.CellEdEntries.Count == 0 && g.Expanded.Count == 0 && c.Expanded.Count == 0 && w0.Spans.Length == 0 && w0.Cover.Length == 0
            && w0.Max.X - w0.Min.X >= 20 * Expansion.GridCell && w0.Max.Y - w0.Min.Y >= 15 * Expansion.GridCell,
            "the canvas starts blank: no rooms, no walls, no cover, a wide open floor (" + g.CellEdEntries.Count + "/" + g.Expanded.Count + "/" + c.Expanded.Count + " rooms, " + w0.Spans.Length + " walls, " + w0.Cover.Length + " cover, " + (w0.Max.X - w0.Min.X) + " px wide)");

        // spawn: every shape fits somewhere off the pad; the pad, an overlap and the canvas's edge are refused
        int square = cat.FindIndex(e => e.Group == CellShowcase.Group.Shapes && e.Cells.Length == 4 && e.W == 2 && e.H == 2);
        int single = cat.FindIndex(e => e.Group == CellShowcase.Group.Shapes && e.Cells.Length == 1);
        Check(square >= 0 && single >= 0, "the catalog has the single and square shapes");
        Check(!g.CellEdSpawn(single, 0, 0) && !g.CellEdSpawn(single, 1, 0), "nothing spawns on the start pad");
        Check(!g.CellEdSpawn(single, CellShowcase.ColMax, 0) && !g.CellEdSpawn(single, 0, CellShowcase.RowMin - 1), "nothing spawns off the canvas");
        Check(!c.CellEdSpawn(single, 3, 0), "a guest can't spawn (the host does)");
        Check(g.CellEdSpawn(square, 2, 0), "a square spawns beside the pad");
        Check(!g.CellEdSpawn(single, 3, 1), "nothing spawns over another room");
        Check(g.CellEdSpawn(single, 4, 0), "a room may touch another");
        int layoutPick = cat.FindIndex(e => e.Group == CellShowcase.Group.Layouts);
        if (layoutPick >= 0)
            Check(g.CellEdSpawn(layoutPick, -2, 0), "a cell layout spawns");
        int roomPick = cat.FindIndex(e => e.Group == CellShowcase.Group.Rooms);
        if (roomPick >= 0)
            Check(g.CellEdSpawn(roomPick, -3, 2), "a hand-made room spawns");
        settle();
        int n = g.CellEdEntries.Count;
        Check(c.CellEdEntries.Count == n && Enumerable.Range(0, n).All(i => c.CellEdEntries[i].Pick == g.CellEdEntries[i].Pick && c.CellEdEntries[i].X == g.CellEdEntries[i].X && c.CellEdEntries[i].Y == g.CellEdEntries[i].Y),
            "the guest gets the same rooms in the same places (" + c.CellEdEntries.Count + " / " + n + ")");
        Check(g.Expanded.Count == c.Expanded.Count && g.ExpansionWorld.Spans.Length == c.ExpansionWorld.Spans.Length && g.ExpansionWorld.Spans.Length > 0,
            "host and guest build the same walls (" + g.ExpansionWorld.Spans.Length + " / " + c.ExpansionWorld.Spans.Length + ")");

        // walls only along the rooms: none on the pad's own box, and each room's side opens at its cells' door spots
        var w = g.ExpansionWorld;
        Check(!w.Spans.Any(s => s.Vertical && (Math.Abs(s.At) < 1f || Math.Abs(s.At - Game.Width) < 1f)), "the start pad has no walls of its own");
        var sq = g.CellEdEntries[0];
        float midX = sq.X0 + Expansion.GridCell / 2f, topY = sq.Y0;
        bool topOpen = !w.Spans.Any(s => !s.Vertical && Math.Abs(s.At - topY) < 1f && s.From < midX && s.Till > midX);
        bool topWalled = w.Spans.Any(s => !s.Vertical && Math.Abs(s.At - topY) < 1f && s.From <= sq.X0 + 1f && s.Till > sq.X0 + 100f);
        Check(topOpen && topWalled, "a room's walls open at each cell's door spot and stand either side of it");

        // held between waves: nothing spawns, nobody is hurt
        var me = g.Me;
        me.Hp = 1f;
        for (int f = 0; f < 60 * 4; f++) { Step(host, dt); Step(client, dt); }
        Check(g.State == MatchState.Intermission && g.Enemies.Values.All(e => Game.IsHidden(e)) && g.Wave == 1 && me.Hp == me.MaxHp,
            "the break never ends: no wave, no enemies, health kept full (" + g.State + ", " + g.Enemies.Values.Count(e => !Game.IsHidden(e)) + " enemies)");

        // THIS ROOM and WARP find every spawned room
        bool all = true;
        string bad = "";
        for (int i = 0; i < g.CellEdEntries.Count; i++)
        {
            var e = g.CellEdEntries[i];
            g.CellEdWarp(i);
            c.CellEdWarp(i);
            var here = g.DevRoomHere();
            bool ok = CellShowcase.CellAt(g.CellEdEntries, g.Me.Pos) == i && CellShowcase.CellAt(c.CellEdEntries, c.Me.Pos) == i
                && here.Kind == Game.DevRoomKind.Cell && here.HasPiece && Expansion.PieceShapeCells(here.Shape) == e.Cells.Length;
            if (e.Plans[0].HasValue)
                ok &= here.Plan.Layout == e.Plans[0].Value.Layout && here.Plan.Set == e.Plans[0].Value.Set;
            all &= ok;
            if (!ok) bad += " " + e.Name + "/" + e.Note + "->" + here.Kind + " " + here.Why;
        }
        Check(all, "WARP takes you into every spawned room and THIS ROOM finds its plan and shape (" + bad + ")");
        g.CellEdWarp(-1);
        Check(CellShowcase.CellAt(g.CellEdEntries, g.Me.Pos) < 0, "WARP -1 is back on the start pad");

        // rebuilt from the layouts as they are now: the same rooms
        int before = g.Expanded.Count;
        g.CellEdRebuild();
        settle();
        Check(g.CellEdEntries.Count == n && g.Expanded.Count == before && c.Expanded.Count == before, "rebuilding the map keeps the spawned rooms on every machine");

        // remove one (a player inside steps out to the floor), then clear the canvas
        g.CellEdWarp(0);
        Check(g.CellEdRemoveAt(g.Me.Pos) && !g.CellEdRemoveAt(new V2(Game.Width / 2f, Game.Height / 2f)), "REMOVE takes the room under the point, none on the pad");
        settle();
        Check(g.CellEdEntries.Count == n - 1 && c.CellEdEntries.Count == n - 1, "the removed room is gone on every machine");
        g.CellEdClear();
        settle();
        Check(g.CellEdEntries.Count == 0 && c.CellEdEntries.Count == 0 && g.Expanded.Count == 0 && c.ExpansionWorld.Spans.Length == 0, "CLEAR leaves a blank canvas everywhere");

        host.Leave("");
        client.Leave("");
        CellLayouts.ClearForced();
    }
}
