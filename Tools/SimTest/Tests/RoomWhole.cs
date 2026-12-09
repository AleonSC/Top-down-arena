using System;
using System.Collections.Generic;
using System.Linq;
using Arena;

// Whole rooms (RoomWhole.cs, Docs/CellDesigner.md "Whole rooms"): a piece shape drawn as one, cut at the cell lines into a cell per slot,
// put back together, problems per cell with the seams open, and walls or pits cut at a seam joined again over the gutter in a built room.
static partial class Program
{
    static void RoomWholeTest()
    {
        int before = CellLayouts.All.Length;
        try
        {
            // The frame: a shape's cell box, 600 a cell
            RoomWhole.Frame(PieceShape.Domino, out int dw, out int dh);
            RoomWhole.Frame(PieceShape.TetL, out int lw, out int lh);
            Check(dw == 1200 && dh == 600 && lw == 1200 && lh == 1800, "a Domino draws 1200 x 600 and an L 1200 x 1800");
            Check(RoomWhole.SeamsOf(PieceShape.Domino, 0) == 8 && RoomWhole.SeamsOf(PieceShape.Domino, 1) == 4 && RoomWhole.SeamsOf(PieceShape.TetT, 1) == 4 + 8 + 2,
                "each cell knows which of its sides open onto the room's other cells");

            // Split: a wall across the seam is cut in two, things go to the cell holding them
            var whole = RoomWhole.Blank();
            whole.Walls = new[] { new[] { 500, 100, 200, 50 }, new[] { 150, 400, 50, 100 } };
            whole.Pits = new[] { new[] { 550, 450, 100, 50 } };
            whole.Spawns = new[] { new SetSpawn(EnemyType.Grunt, 800, 200, 2), SetSpawn.BasicAt(150, 150, 3) };
            whole.Chests = new[] { new[] { 2, 1000, 450 } };
            var cells = RoomWhole.Split(PieceShape.Domino, whole, new[] { "Whole test A", "Whole test B" });
            Check(cells.Length == 2 && cells[0].Walls.Any(w => w.SequenceEqual(new[] { 500, 100, 100, 50 })) && cells[1].Walls.Any(w => w.SequenceEqual(new[] { 0, 100, 100, 50 }))
                && cells[0].Walls.Length == 2 && cells[1].Walls.Length == 1, "a wall across the seam is cut into each cell's half; the rest stay whole");
            Check(cells[0].Pits.Length == 1 && cells[1].Pits.Length == 1 && cells[1].Pits[0].SequenceEqual(new[] { 0, 450, 50, 50 }), "a box pit across the seam is cut too");
            Check(cells[1].Spawns.Length == 1 && cells[1].Spawns[0].X == 200 && cells[1].Chests.Length == 1 && cells[1].Chests[0][1] == 400
                && cells[0].Spawns.Length == 1 && cells[0].Spawns[0].X == 150, "enemies and chests go to the cell holding them, in its own frame");
            Check(cells[0].Made && cells[1].Made && cells[1].Name == "Whole test B", "the cut cells are yours and named");

            // Compose: the cells put back together give the drawing again, the seam's halves one wall
            int ia = CellLayouts.Add(cells[0]), ib = CellLayouts.Add(cells[1]);
            var back = RoomWhole.Compose(PieceShape.Domino, new[] { new RoomPick(cells[0].Name, 1, 0), new RoomPick(cells[1].Name, 1, 0) });
            Check(back.Walls.Length == 2 && back.Walls.Any(w => w.SequenceEqual(new[] { 500, 100, 200, 50 })) && back.Pits.Length == 1 && back.Pits[0].SequenceEqual(new[] { 550, 450, 100, 50 }),
                "putting the cells back joins the halves cut at the seam into one wall and one pit");
            Check(back.Spawns.Any(sp => sp.X == 800 && sp.Y == 200) && back.Spawns.Any(sp => sp.X == 150 && sp.Y == 150) && back.Chests.Any(c => c[1] == 1000 && c[2] == 450),
                "the cells' enemies and chests come back where they were drawn");
            var again = RoomWhole.Split(PieceShape.Domino, back, new[] { cells[0].Name, cells[1].Name });
            Check(CellLayoutEdits.Line(again[0]) == CellLayoutEdits.Line(cells[0]) && CellLayoutEdits.Line(again[1]) == CellLayoutEdits.Line(cells[1]), "cut, put back and cut again gives the same cells");

            // A turned pick composes turned: slot B at a quarter turn
            var turned = RoomWhole.Compose(PieceShape.Domino, new[] { new RoomPick(cells[0].Name, 1, 0), new RoomPick(cells[0].Name, 1, 1) });
            Check(turned.Walls.Any(w => w.SequenceEqual(new[] { 600 + 600 - 100 - 50, 500, 50, 100 })), "a slot's turn turns its cell in the drawing ((x, y) to (600 - y, x))");

            // Problems: the seam is open floor (no door-lane rule there), off the room is flagged, and a laser can't cross
            var lane = RoomWhole.Blank();
            lane.Walls = new[] { new[] { 550, 250, 100, 100 } };  // (across the Domino's seam, in both cells' door lane)
            Check(!RoomWhole.Problems(PieceShape.Domino, lane).Any(p => p.Text.Contains("door lane") || p.Text.Contains("doorway")),
                "a wall on the seam isn't in a door lane: the seam is open, no door");
            var laneCell = RoomWhole.Split(PieceShape.Domino, lane, new[] { "Lane A", "Lane B" })[0];
            Check(laneCell.Seams == 8 && !CellLayoutEdits.ProblemsAt(laneCell).Any(p => p.Text.Contains("door lane")) && CellLayoutEdits.ProblemsAt(laneCell, 0).Any(p => p.Text.Contains("door lane")),
                "a cut cell knows its seam side (no door lane there), and the same walls on a door side are still a problem");
            var readBack = CellLayoutEdits.FromFields(CellLayoutEdits.Line(laneCell).Split('\t'), 0);
            Check(readBack.Seams == 8 && CellLayoutEdits.Line(readBack) == CellLayoutEdits.Line(laneCell) && LayoutFold.CopyText(laneCell).Contains("Seams = 8"),
                "a cell's seams read back from its line and go into its code entry");
            var plate = RoomWhole.Blank();
            plate.Walls = new[] { new[] { 100, 100, 50, 50 }, new[] { 1000, 100, 50, 50 } };
            plate.SetTraps = new[] { new[] { (int)TrapKind.Spike, 500, 100, 200, 100, 0 } };  // (a spike plate across the seam)
            Check(!RoomWhole.Problems(PieceShape.Domino, plate).Any(p => p.Text.Contains("set trap")),
                "a floor plate across the seam is cut into two plates with no problem (no wall or edge rule on the seam)");
            var off = RoomWhole.Blank();
            off.Walls = new[] { new[] { 800, 100, 100, 50 }, new[] { 275, 0, 50, 50 }, new[] { 875, 1750, 50, 50 } };  // (the L's empty top right; A's top and D's bottom door lanes)
            off.SetTraps = new[] { new[] { (int)TrapKind.Laser, 400, 1300, 800, 1300, 0 } };
            var offProblems = RoomWhole.Problems(PieceShape.TetL, off);
            Check(offProblems.Any(p => p.Text.Contains("off the room")) && offProblems.Any(p => p.Text.Contains("crosses a seam")),
                "a wall off the shape's cells and a laser across a seam are problems");
            Check(offProblems.Any(p => p.Text.StartsWith("A: ")) && offProblems.Any(p => p.Text.StartsWith("D: ")), "each cell's own problems (a wall in its door lane) carry its slot");

            // A built room: the seam is marked, and walls (or pits) meeting on it are joined over the gutter
            var hs = new HashSet<long> { CellLayouts.CellKey(0, 0), CellLayouts.CellKey(1, 0) };
            var plans = CellLayouts.PlansOfCells(hs);
            Check(plans[CellLayouts.CellKey(0, 0)].Seams == 1 && plans[CellLayouts.CellKey(1, 0)].Seams == 0, "a piece's cells know their open seam (right, down)");
            var room = new ExpansionRoom { X = Expansion.GridX0, Y = Expansion.GridY0, W = 2 * Expansion.GridCell, H = Expansion.GridCell };
            plans = new Dictionary<long, CellLayouts.CellPlan>
            {
                [CellLayouts.CellKey(0, 0)] = new CellLayouts.CellPlan { Layout = ia, Seams = 1 },
                [CellLayouts.CellKey(1, 0)] = new CellLayouts.CellPlan { Layout = ib },
            };
            var solids = new List<Solid>();
            CellLayouts.AddWalls(solids, room, plans);
            float seamX = Expansion.GridX0 + Expansion.GridCell;
            Func<List<Solid>, int> InGutter = l => l.Count(s => Math.Abs(s.Pos.X - seamX) < 0.5f && Math.Abs(s.HW - CellLayouts.Inset) < 0.5f);
            Check(solids.Count == 4 && InGutter(solids) == 1, "a wall cut at the seam gets one bridge over the gutter, so it stands whole");
            var pits = new List<Solid>();
            CellLayouts.AddPits(pits, room, plans);
            Check(InGutter(pits) == 1, "a pit cut at the seam is joined over the gutter too");
            // Slow fields (and spike plates) cut at the seam are joined over the gutter too (owner Dec 9: a ring of slow came out in pieces)
            var slow = RoomWhole.Blank();
            slow.SetTraps = new[] { new[] { (int)TrapKind.Slow, 500, 100, 200, 100, 0 } };
            var slowCells = RoomWhole.Split(PieceShape.Domino, slow, new[] { "Whole slow A", "Whole slow B" });
            int sa = CellLayouts.Add(slowCells[0]), sb = CellLayouts.Add(slowCells[1]);
            var slowPlans = new Dictionary<long, CellLayouts.CellPlan>
            {
                [CellLayouts.CellKey(0, 0)] = new CellLayouts.CellPlan { Layout = sa, Seams = 1 },
                [CellLayouts.CellKey(1, 0)] = new CellLayouts.CellPlan { Layout = sb },
            };
            var bridges = new List<RoomTrap>();
            var o0 = new V2(Expansion.GridX0, Expansion.GridY0);
            RoomTraps.AddPlateBridges(bridges, o0, slowPlans, 0, 0, slowPlans[CellLayouts.CellKey(0, 0)]);
            var halfA = RoomTraps.CellTraps(slowPlans[CellLayouts.CellKey(0, 0)], 0, 0)[0];
            Check(bridges.Count == 1 && bridges[0].Kind == TrapKind.Slow && Math.Abs(bridges[0].Pos.X - seamX) < 0.5f && Math.Abs(bridges[0].HalfX - CellLayouts.Inset) < 0.5f
                && Math.Abs(bridges[0].HalfY - halfA.HalfY * CellLayouts.Scale) < 0.5f && Math.Abs(bridges[0].Pos.Y - CellLayouts.ToWorld(o0, halfA.Pos.X, halfA.Pos.Y).Y) < 0.5f,
                "a slow field cut at the seam gets one slow bridge over the gutter, as tall as its halves");
            // A spike plate cut at the seam: both halves and the bridge fire together (owner Dec 9)
            var spike = RoomWhole.Blank();
            spike.SetTraps = new[] { new[] { (int)TrapKind.Spike, 500, 100, 200, 100, 0 } };
            var spikeCells = RoomWhole.Split(PieceShape.Domino, spike, new[] { "Whole spike A", "Whole spike B" });
            var pa = new CellLayouts.CellPlan { Layout = CellLayouts.Add(spikeCells[0]), Seams = 1 };
            var pb = new CellLayouts.CellPlan { Layout = CellLayouts.Add(spikeCells[1]) };
            var spikePlans = new Dictionary<long, CellLayouts.CellPlan> { [CellLayouts.CellKey(0, 0)] = pa, [CellLayouts.CellKey(1, 0)] = pb };
            int rp = RoomTraps.RoomPhase(room);
            var spikeBridge = new List<RoomTrap>();
            RoomTraps.AddPlateBridges(spikeBridge, o0, spikePlans, 0, 0, pa, rp);
            var spA = RoomTraps.CellTraps(pa, 0, 0, rp)[0]; var spB = RoomTraps.CellTraps(pb, 1, 0, rp)[0];
            Check(spikeBridge.Count == 1 && spikeBridge[0].Kind == TrapKind.Spike && spA.Phase == spB.Phase && spikeBridge[0].Phase == spA.Phase,
                "a spike plate cut at the seam: its halves and the bridge share the room's phase, so it fires as one");
            bridges.Clear();
            RoomTraps.AddPlateBridges(bridges, o0, slowPlans, 0, 0, new CellLayouts.CellPlan { Layout = sa });
            Check(bridges.Count == 0, "no seam: no slow bridge");

            plans[CellLayouts.CellKey(0, 0)] = new CellLayouts.CellPlan { Layout = ia };
            solids.Clear();
            CellLayouts.AddWalls(solids, room, plans);
            Check(InGutter(solids) == 0, "no seam (two pieces side by side): no bridge");
        }
        finally
        {
            while (CellLayouts.All.Length > before)
                CellLayouts.Remove(CellLayouts.All.Length - 1);
            CellLayouts.ForgetTurned();
        }
    }
}
