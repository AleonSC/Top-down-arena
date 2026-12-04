using System;
using System.Collections.Generic;
using System.Linq;
using Arena;

static partial class Program
{
    // The Cell Editor's hub edits and TEST LAYOUT (Game.DevTestCells / DevTestHub, HubLayoutEdits.cs).
    static void LayoutTestTest(float dt)
    {
        // a hub plan edit round-trips, changes the plan's walls and reverts
        var before = Layouts.Get(LayoutId.Cross);
        var edit = HubLayoutEdits.Original(LayoutId.Cross);
        edit.Boxes = edit.Boxes.Concat(new[] { new[] { 100f, 100f, 60f, 24f } }).ToArray();
        edit.Crates = new float[0][];
        HubLayoutEdits.Set(LayoutId.Cross, edit);
        string file = HubLayoutEdits.Serialize();
        bool set = HubLayoutEdits.IsEdited(LayoutId.Cross) && Layouts.Get(LayoutId.Cross).Crates.Length == 0 && Layouts.Get(LayoutId.Cross).Solids.Length == before.Solids.Length + 1
            && Layouts.Get(LayoutId.Cross).Waypoints.Length > before.Waypoints.Length && file.Contains("Cross\t");
        HubLayoutEdits.Revert(LayoutId.Cross);
        bool back = !HubLayoutEdits.IsEdited(LayoutId.Cross) && Layouts.Get(LayoutId.Cross).Crates.Length == before.Crates.Length && HubLayoutEdits.Serialize().IndexOf('\t') < 0;
        Check(set && back && HubLayoutEdits.Parse(file) == 1 && Layouts.Get(LayoutId.Cross).Crates.Length == 0, "a hub plan's edit changes its walls, crates and corners, is saved as one line, read back and reverts");
        HubLayoutEdits.Revert(LayoutId.Cross);

        // TEST LAYOUT builds the piece in a Grid run, its cells keep the plans asked for, and the player stands in it
        int port = nextPort++;
        var host = HostAs(new Session { AutoStart = 1 }, port, false, "Host", Role.Dps, 0, 0);
        var g = host.Game;
        host.StartMatch();
        for (int f = 0; f < 60 * 8 && g.State != MatchState.Fighting; f++) Step(host, dt);
        g.Bot = false;
        g.Diff.Set(DiffKnob.ArenaExpanding, 1f); g.Expanded.Clear(); g.Nodes.Clear(); g.ExpandOpen = true;
        for (int f = 0; f < 60 * 3 && g.Expanded.Count != 4; f++) Step(host, dt);
        int rooms = g.Expanded.Count;
        var plans = new[] { new CellLayouts.CellPlan { Layout = 4, Rot = 1 }, new CellLayouts.CellPlan { Layout = 9, Rot = 0 } };
        string why = g.DevTestCells(PieceShape.Domino, 0, plans);
        var all = CellLayouts.Plans(g.Expanded);
        var last = g.Expanded[g.Expanded.Count - 1];
        int cx, cy;
        CellLayouts.CellOf(last.X + 1, last.Y + 1, out cx, out cy);
        CellLayouts.CellPlan got;
        var me = g.Me;
        Check(why == "" && g.Expanded.Count > rooms && CellLayouts.TryPlan(all, cx, cy, out got) && (got.Layout == 4 || got.Layout == 9) && me.Pos.X > last.X - 700 && me.Pos.X < last.X1 + 700,
            "TEST LAYOUT builds the piece with the asked layouts and stands the player in it (" + why + ")");
        // THIS ROOM: the cell you stand in, with its plan and its piece
        me.Pos = new V2(last.X + 450f, last.Y + 450f);
        var here = g.DevRoomHere();
        CellLayouts.CellOf(me.Pos.X, me.Pos.Y, out int hx, out int hy);
        CellLayouts.TryPlan(all, hx, hy, out var hp);
        Check(here.Kind == Game.DevRoomKind.Cell && here.Plan.Layout == hp.Layout && here.Plan.Rot == hp.Rot && here.HasPiece && here.Shape == PieceShape.Domino
            && Expansion.PieceShapeOrients(PieceShape.Domino)[here.Orient].Any(c => here.X + c[0] == hx && here.Y + c[1] == hy),
            "THIS ROOM finds the cell you stand in, its plan and the piece it belongs to (" + here.Kind + " " + here.Why + ")");
        CellLayouts.ClearForced();
        // TEST LAYOUT with no cell in the roll (the clean slate, or every cell ROOMS ONLY): the rolled cell is bare, but the tested one still builds
        {
            var keepNoRoll = new List<string>(RoomDesigns.NoRoll);
            foreach (var l in CellLayouts.All) RoomDesigns.NoRoll.Add(l.Name);
            string wb = g.DevTestCells(PieceShape.Mono, 0, new[] { new CellLayouts.CellPlan { Layout = 2, Rot = 3 } });
            var tested = g.Expanded[g.Expanded.Count - 1];
            CellLayouts.CellOf(tested.X + 1, tested.Y + 1, out int bx, out int by);
            bool built = CellLayouts.TryPlan(CellLayouts.Plans(g.Expanded), bx, by, out var bp) && bp.Layout == 2 && bp.Rot == 3;
            RoomDesigns.NoRoll.Clear();
            foreach (var n in keepNoRoll) RoomDesigns.NoRoll.Add(n);
            CellLayouts.ClearForced();
            Check(wb == "" && built, "with no cell in the roll TEST still builds the tested cell, not bare floor (" + wb + ", layout " + bp.Layout + ")");
        }
        // THIS ROOM in a surprise room: every cell of it finds the whole room as its piece shape, and its name
        bool sAll = true;
        string sInfo = "";
        foreach (SurpriseShape ss in new[] { SurpriseShape.Ring, SurpriseShape.Cross, SurpriseShape.LHall, SurpriseShape.THall, SurpriseShape.Chamfer, SurpriseShape.LongHall, SurpriseShape.Medium, SurpriseShape.Tiny })
        {
            var sp = Expansion.SurpriseFor(7, g.Wave, g.Expanded, ss, out string swhy);
            if (!sp.HasValue) { sAll = false; sInfo += " no " + ss; continue; }
            int b0 = g.Expanded.Count;
            g.Expanded.AddRange(sp.Value.Rooms);
            for (int k = b0; k < g.Expanded.Count; k++)
            {
                var q = g.Expanded[k];
                me.Pos = new V2(q.X + 450f, q.Y + 450f);
                var h2 = g.DevRoomHere();
                bool ok = h2.Kind == Game.DevRoomKind.Cell && h2.HasPiece && h2.Shape == Expansion.PieceShapeOfSurprise(ss) && h2.Surprise == Expansion.SurpriseName(ss);
                sAll &= ok;
                if (!ok) sInfo += " " + ss + "->" + h2.Kind + "/" + h2.Shape + "/" + h2.Surprise;
            }
            g.Expanded.RemoveRange(b0, g.Expanded.Count - b0);
        }
        Check(sAll, "THIS ROOM in a surprise room finds its whole piece and its name (" + sInfo + ")");

        // a layout's set chest and laser (Cell Editor): TEST builds the cell with that chest in its middle, and the laser hurts whoever stands in it
        {
            var saved = CellLayoutEdits.Original(1);
            var ed = CellLayoutEdits.Clone(saved);
            ed.SetTraps = new[] { new[] { (int)TrapKind.Laser, 100, 150, 100, 450, 0 } };
            ed.Chests = new[] { new[] { (int)ChestKind.Gadget + 1, 300, 300 }, new[] { (int)ChestKind.Relic + 1, 475, 100 } };
            ed.Spawns = new[] { new SetSpawn(EnemyType.Brute, 125, 75, 3), SetSpawn.BasicAt(475, 500, 2), SetSpawn.RoleAt(FactionRole.Lobber, 475, 300, 1) };  // (Basic / Lobber: the faction's enemy of that role as the room is built)
            ed.Walls = ed.Walls.Concat(new[] { new[] { 200, 200, 200, 50 } }).ToArray();  // (the Vault's wall, 50 px off the chest in the middle)
            CellLayoutEdits.Set(1, ed);
            var sleepersBefore = new HashSet<int>(g.Enemies.Keys);
            int nodes = g.Nodes.Count;
            string w2 = g.DevTestCells(PieceShape.Mono, 0, new[] { new CellLayouts.CellPlan { Layout = 1 } });
            var cell = g.Expanded[g.Expanded.Count - 1];
            bool chest = w2 == "" && g.Nodes.Skip(nodes).Any(n => n.Kind == NodeKind.Chest && n.Rule == (byte)((int)ChestKind.Gadget + 1) && n.X == cell.X + Expansion.GridCell / 2 && n.Y == cell.Y + Expansion.GridCell / 2);
            var co = new V2(cell.X, cell.Y);  // (the cell's corner: design-frame spots go through CellLayouts.ToWorld)
            var relicAt = CellLayouts.ToWorld(co, 475, 100);
            bool placed = g.Nodes.Skip(nodes).Any(n => n.Kind == NodeKind.Chest && n.Rule == (byte)((int)ChestKind.Relic + 1) && n.Pos.DistanceTo(relicAt) < 1f)
                && g.ExpansionWorld.NodeSpots.Any(p => p.DistanceTo(relicAt) < 1f);
            var newOnes = g.Enemies.Values.Where(e => !sleepersBefore.Contains(e.Id) && e.Dormant).ToList();
            var basicType = g.MysteryPackType();
            var brutes = newOnes.Where(e => e.Pos.DistanceTo(CellLayouts.ToWorld(co, 125, 75)) < 70f * CellLayouts.Scale).ToList();
            var basics = newOnes.Where(e => e.Pos.DistanceTo(CellLayouts.ToWorld(co, 475, 500)) < 70f * CellLayouts.Scale).ToList();
            var lobbers = newOnes.Where(e => e.Pos.DistanceTo(CellLayouts.ToWorld(co, 475, 300)) < 70f * CellLayouts.Scale).ToList();
            var lobberType = g.FactionRoleType(FactionRole.Lobber);
            bool spawned = newOnes.Count == 6 && brutes.Count == 3 && brutes.All(e => e.Type == EnemyType.Brute) && basics.Count == 2 && basics.All(e => e.Type == basicType)
                && lobbers.Count == 1 && lobbers[0].Type == lobberType && lobberType != basicType;
            bool wallKept = g.ExpansionWorld.Cover.Any(c => c.Pos.DistanceTo(CellLayouts.ToWorld(co, 300, 225)) < 0.5f && Math.Abs(c.HW - 100f * CellLayouts.Scale) < 0.5f);
            bool laser = g.RoomTrapList.Any(t => t.Kind == TrapKind.Laser && t.Pos.DistanceTo(CellLayouts.ToWorld(co, 100, 150)) < 0.01f);
            float hp0 = g.Me.Hp;
            for (int f = 0; f < 60 * 8 && g.Me.Hp >= hp0; f++)
            {
                g.Me.Pos = g.Me.Disp = CellLayouts.ToWorld(new V2(cell.X, cell.Y), 100, 300);
                Step(host, dt);
            }
            bool hurt = g.Me.Hp < hp0;
            CellLayouts.ClearForced();
            CellLayoutEdits.Revert(1);
            Check(chest && placed && wallKept && spawned && laser && hurt, "TEST on a layout with set chests, enemies and a laser: a chest in the middle (its layout's walls beside it kept) and one where it was put, exactly the set enemies asleep at their spot (a Basic spot as the faction's basic enemy), and the laser hurts ("
                + w2 + chest + placed + wallKept + spawned + "/" + string.Join(",", newOnes.Select(e => e.Type + "@" + (int)(e.Pos.X - cell.X) + "," + (int)(e.Pos.Y - cell.Y))) + laser + hurt + ")");
        }
        // RANDOM and NOTHING (owner Dec 4): a RANDOM spot's enemies each a role of the faction, a RANDOM chest a rolled kind, a 100% NOTHING
        // spot and chest left out; both saved and read readBack, and a core plan's RANDOM enemy piece too
        {
            var saved = CellLayoutEdits.Original(1);
            var ed = CellLayoutEdits.Clone(saved);
            ed.Spawns = new[] { SetSpawn.RandomAt(300, 300, 8), SetSpawn.RandomAt(475, 500, 6).WithNothing(100) };
            ed.Chests = new[] { CellLayouts.Chest(CellLayout.ChestRandom, 475, 100, 0), CellLayouts.Chest((int)ChestKind.Relic + 1, 125, 500, 100) };
            var parts = CellLayoutEdits.Line(ed).Split('\t');
            var readBack = CellLayoutEdits.FromFields(parts, 0);
            bool saves = readBack.Spawns.Length == 2 && readBack.Spawns[0].Random && readBack.Spawns[0].Nothing == 0 && readBack.Spawns[1].Random && readBack.Spawns[1].Nothing == 100 && readBack.Spawns[1].Count == 6
                && readBack.Chests.Length == 2 && readBack.Chests[0][0] == CellLayout.ChestRandom && CellLayouts.ChestNothing(readBack.Chests[0]) == 0 && CellLayouts.ChestNothing(readBack.Chests[1]) == 100;
            CoreLayouts.EnemyOf(CoreLayouts.EnemyPiece(SetSpawn.RandomAt(10, 20, 4).WithNothing(40)), out var cs);
            saves &= cs.Random && cs.Nothing == 40 && cs.Count == 4;
            CellLayoutEdits.Set(1, ed);
            var had = new HashSet<int>(g.Enemies.Keys);
            int nodes = g.Nodes.Count;
            string w3 = g.DevTestCells(PieceShape.Mono, 0, new[] { new CellLayouts.CellPlan { Layout = 1 } });
            var cell = g.Expanded[g.Expanded.Count - 1];
            var co = new V2(cell.X, cell.Y);
            var roles = Enumerable.Range(0, FactionRoles.Count).Select(r => g.FactionRoleType((FactionRole)r)).ToList();
            var fresh = g.Enemies.Values.Where(e => !had.Contains(e.Id) && e.Dormant).ToList();
            bool randoms = fresh.Count == 8 && fresh.All(e => roles.Contains(e.Type) && e.Pos.DistanceTo(CellLayouts.ToWorld(co, 300, 300)) < 120f * CellLayouts.Scale)
                && fresh.Select(e => e.Type).Distinct().Count() > 1;
            var newNodes = g.Nodes.Skip(nodes).Where(n => n.Kind == NodeKind.Chest).ToList();
            bool chests = newNodes.Count == 1 && newNodes[0].Pos.DistanceTo(CellLayouts.ToWorld(co, 475, 100)) < 1f && newNodes[0].Rule >= 1 && newNodes[0].Rule <= (int)ChestKind.Generic + 1;
            CellLayouts.ClearForced();
            CellLayoutEdits.Revert(1);
            Check(w3 == "" && saves && randoms && chests, "RANDOM and NOTHING: a RANDOM spot's enemies are each a role of the faction, a RANDOM chest a rolled kind, a 100% NOTHING spot and chest stay out, all saved and read back ("
                + w3 + saves + randoms + chests + "/" + string.Join(",", fresh.Select(e => e.Type.ToString())) + "/" + string.Join(",", newNodes.Select(n => n.Rule.ToString())) + ")");
        }
        var core = CoreLayouts.All[2];
        int cpieces = CoreLayouts.Expanded(core.Id).Count;
        var cedit = CoreLayoutEdits.Original(2).Concat(new[] { new[] { 2, 330, 330 } }).ToArray();
        CoreLayoutEdits.Set(2, cedit);
        string cfile = CoreLayoutEdits.Serialize();
        bool cset = CoreLayoutEdits.IsEdited(2) && CoreLayouts.Expanded(core.Id).Count == cpieces + 1 && cfile.Contains("Circuit Board\t");
        CoreLayoutEdits.Revert(2);
        bool cback = !CoreLayoutEdits.IsEdited(2) && CoreLayouts.Expanded(core.Id).Count == cpieces && CoreLayoutEdits.Problems(core, core.Pieces).Count == 0;
        Check(cset && cback && CoreLayoutEdits.Parse(cfile) == 1 && CoreLayouts.Expanded(core.Id).Count == cpieces + 1, "a core plan's edit adds just that piece (whole rooms), is saved as one line, read back and reverts");
        CoreLayoutEdits.Revert(2);
        Check(g.DevTestCore(CoreLayouts.IdOf("Reactor")) == "" && g.CoreLayout == CoreLayouts.IdOf("Reactor") && Math.Abs(g.Me.Pos.X - 800f) < 1f, "TEST on a core plan puts it down and stands the player in the core");
        Check(g.DevRoomHere().Kind == Game.DevRoomKind.Core && g.DevRoomHere().Core == CoreLayouts.IdOf("Reactor"), "THIS ROOM in the core finds its floor plan");
        Check(g.DevTestHub(LayoutId.Bunker) == "" && g.Layout == LayoutId.Bunker && Math.Abs(g.Me.Pos.X - Game.Width / 2f) < 1f, "TEST LAYOUT puts a hub plan down and stands the player in the hub");
        g.Expanded.Clear();
        Check(g.DevTestCells(PieceShape.Mono, 0, plans).Length > 0, "without the Grid core TEST LAYOUT says to start a run");
        Check(g.DevRoomHere().Kind == Game.DevRoomKind.Hub && g.DevRoomHere().Hub == LayoutId.Bunker, "THIS ROOM without the Grid core finds the hub's floor plan");
    }
}
