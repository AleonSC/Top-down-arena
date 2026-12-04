using System;
using System.Linq;
using Arena;

static partial class Program
{
    // The Cell Editor mode (CellEditorMode.cs, CellShowcase.cs): every layout and shape on one floor, held between waves, THIS ROOM finds each.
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

        var plan = CellShowcase.Plan();
        int layouts = CellLayouts.All.Length, variants = 0, sets = 0;
        for (int i = 0; i < CellLayouts.All.Length; i++) { variants += CellLayouts.VariantsOf(i).Length; sets += CellLayouts.All[i].Sets.Length; }
        int shapes = Enum.GetValues(typeof(PieceShape)).Length;
        Check(g.Running && c.Running && g.CellEdOn && c.CellEdOn && g.Mode == GameMode.CellEditor && g.ExpandingOn && g.RoomsOn,
            "the Cell Editor mode starts on every machine as a Grid run with its walls up (" + g.Mode + ", rooms " + g.RoomsOn + ")");
        Check(plan.Count == layouts + variants + sets + shapes + RoomDesigns.All.Sum(d => d.Sets ? d.SetList.Count : 1)
            && plan.Count(e => e.Group == CellShowcase.Group.Shapes) == shapes,
            "the map holds every layout, variant, content set and piece shape (" + plan.Count + " rooms)");

        // apart: no two rooms' boxes touch or overlap (an empty cell between), and none touches the core
        bool apart = true;
        for (int i = 0; i < plan.Count; i++)
        {
            apart &= plan[i].Y0 >= Expansion.GridY0 + 2 * Expansion.GridCell;
            for (int j = i + 1; j < plan.Count; j++)
                apart &= plan[i].X1 < plan[j].X0 || plan[j].X1 < plan[i].X0 || plan[i].Y1 < plan[j].Y0 || plan[j].Y1 < plan[i].Y0;
        }
        Check(apart, "every room stands apart, an empty cell from any other and from the core");
        Check(g.Expanded.Count == c.Expanded.Count && g.Expanded.Count > plan.Count && g.ExpansionWorld.Spans.Length == c.ExpansionWorld.Spans.Length,
            "host and guest build the same map (" + g.Expanded.Count + " / " + c.Expanded.Count + " boxes)");

        // held between waves: nothing spawns, nobody is hurt
        var me = g.Me;
        me.Hp = 1f;
        for (int f = 0; f < 60 * 4; f++) { Step(host, dt); Step(client, dt); }
        Check(g.State == MatchState.Intermission && g.Enemies.Count == 0 && g.Wave == 1 && me.Hp == me.MaxHp,
            "the break never ends: no wave, no enemies, health kept full (" + g.State + ", " + g.Enemies.Count + " enemies)");

        // open walls: a door's gap in the middle of each cell's side, so you can walk out of a room onto the floor
        var first = plan[0];
        float midX = first.X0 + Expansion.GridCell / 2f, topY = first.Y0;
        bool topOpen = !g.ExpansionWorld.Spans.Any(s => !s.Vertical && Math.Abs(s.At - topY) < 1f && s.From < midX && s.Till > midX);
        bool topWalled = g.ExpansionWorld.Spans.Any(s => !s.Vertical && Math.Abs(s.At - topY) < 1f && s.From <= first.X0 + 1f && s.Till > first.X0 + 100f);
        Check(topOpen && topWalled, "a room's walls open at each cell's door spot and stand either side of it");

        // THIS ROOM: every room on the map is found where it stands, with its layout, variant or set, and its piece
        bool all = true;
        string bad = "";
        foreach (var e in plan)
        {
            var cell = e.Cells[0];
            me.Pos = new V2(e.X0 + cell[0] * Expansion.GridCell + 450f, e.Y0 + cell[1] * Expansion.GridCell + 450f);
            var here = g.DevRoomHere();
            bool ok = here.Kind == Game.DevRoomKind.Cell && here.HasPiece && Expansion.PieceShapeCells(here.Shape) == e.Cells.Length;
            if (e.Plans[0].HasValue)
                ok &= here.Plan.Layout == e.Plans[0].Value.Layout && here.Plan.Variant == e.Plans[0].Value.Variant && here.Plan.Set == e.Plans[0].Value.Set;
            if (e.Group == CellShowcase.Group.Shapes)
                ok &= here.Shape == (PieceShape)plan.Where(q => q.Group == CellShowcase.Group.Shapes).ToList().IndexOf(e);
            all &= ok;
            if (!ok) bad += " " + e.Name + "/" + e.Note + "->" + here.Kind + " " + here.Why;
        }
        Check(all, "THIS ROOM finds every room on the map, its plan and its shape (" + bad + ")");
        me.Pos = new V2(Game.Width / 2f, Game.Height / 2f);
        Check(g.DevRoomHere().Kind == Game.DevRoomKind.Core, "THIS ROOM in the core finds the core");

        // WARP: to every room by its place on the list (host and guest), standing clear in it; -1 back to the core
        bool warps = true;
        string wbad = "";
        for (int i = 0; i < g.CellEdEntries.Count; i++)
        {
            g.CellEdWarp(i);
            c.CellEdWarp(i);
            bool ok = CellShowcase.At(g.CellEdEntries, g.Me.Pos) == i && CellShowcase.At(c.CellEdEntries, c.Me.Pos) == i && g.DevRoomHere().Kind == Game.DevRoomKind.Cell
                && !g.ExpansionWorld.Cover.Any(s => Math.Abs(s.Pos.X - g.Me.Pos.X) < s.HW + g.Me.Def.BodyR && Math.Abs(s.Pos.Y - g.Me.Pos.Y) < s.HH + g.Me.Def.BodyR);
            warps &= ok;
            if (!ok) wbad += " " + g.CellEdEntries[i].Name + "/" + g.CellEdEntries[i].Note;
        }
        g.CellEdWarp(-1);
        Check(warps && g.DevRoomHere().Kind == Game.DevRoomKind.Core, "WARP takes you into every room on the map, clear of its walls, and back to the core (" + wbad + ")");

        // the map is built again from the layouts as they are now
        int before = g.Expanded.Count;
        g.CellEdRebuild();
        for (int f = 0; f < 30; f++) { Step(host, dt); Step(client, dt); }
        Check(g.Expanded.Count == before && c.Expanded.Count == before, "rebuilding the map gives the same rooms on every machine");

        host.Leave("");
        client.Leave("");
        CellLayouts.ClearForced();
    }
}
