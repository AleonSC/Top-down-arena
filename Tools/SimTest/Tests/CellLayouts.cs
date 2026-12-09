using System.IO;
using System;
using System.Collections.Generic;
using System.Linq;
using Arena;

// Cell layouts (Core/CellLayouts.cs): a grid room's cells use hand-made, room-like layouts, not random obstacles.
static partial class Program
{
    static void CellLayoutsTest()
    {
        var hb = CellLayoutEdits.HollowBox(100, 150, 300, 200, 50);
        Check(hb.Length == 4 && hb.Sum(b => b[2] * b[3]) == 300 * 200 - 200 * 100 && hb.All(b => b[0] >= 100 && b[1] >= 150 && b[0] + b[2] <= 400 && b[1] + b[3] <= 350)
            && CellLayoutEdits.HollowBox(0, 0, 100, 300, 50).Length == 1, "the WALL tool's HOLLOW box is four walls round the hole, no overlap; too small a box stays solid");
        int bad = 0;
        for (int li = 0; li < CellLayouts.All.Length; li++)
            for (int rot = 0; rot < 4; rot++)
            {
                var l = CellLayouts.All[li];
                var t = CellLayouts.TurnedOf(new CellLayouts.CellPlan { Layout = li, Rot = rot });
                string tag = "  " + l.Name + " (turn " + rot + "): ";
                // the middle and the four door lanes are open; every wall is inside the cell
                Func<float, float, float, bool> hit = (x, y, pad) => t.Walls.Any(w => x > w[0] - pad && x < w[0] + w[2] + pad && y > w[1] - pad && y < w[1] + w[3] + pad);
                if (hit(300, 300, 40)) { bad++; Console.WriteLine(tag + "the chest's middle is walled"); }
                foreach (var d in new[] { new[] { 300, 0 }, new[] { 300, 600 }, new[] { 0, 300 }, new[] { 600, 300 } })
                    if (hit(d[0], d[1], 50)) { bad++; Console.WriteLine(tag + "a door lane is walled"); }
                if (t.Walls.Any(w => w[0] < 0 || w[1] < 0 || w[0] + w[2] > 600 || w[1] + w[3] > 600)) { bad++; Console.WriteLine(tag + "a wall leaves its cell"); }
                if (t.Walls.Any(CellLayouts.InDoorway)) { bad++; Console.WriteLine(tag + "a wall reaches into a doorway"); }
            }
        Check(CellLayouts.All.Count(l => !l.Made) == 22 && bad == 0, "twenty-two built-in layouts (and your cells, `Made`) (four of them a mystery tier's), each turned four ways: the middle and door lanes open, walls inside the cell (" + bad + " bad)");

        // the Cell Editor's file: an edit round-trips, shows in the turned copies, and reverts
        {
            var saved = CellLayoutEdits.Original(3);
            var edit = CellLayoutEdits.Clone(saved);
            edit.Walls = edit.Walls.Concat(new[] { new[] { 20, 20, 60, 20 } }).ToArray();
            CellLayoutEdits.Set(3, edit);
            string file = CellLayoutEdits.Serialize();
            bool edited = CellLayoutEdits.IsEdited(3) && file.Contains(saved.Name + "\t") && CellLayouts.TurnedOf(new CellLayouts.CellPlan { Layout = 3, Rot = 0 }).Walls.Length == saved.Walls.Length + 1;
            CellLayoutEdits.Revert(3);
            bool back = !CellLayoutEdits.IsEdited(3) && CellLayoutEdits.Serialize().IndexOf('\t') < 0;
            int n = CellLayoutEdits.Parse(file);
            bool again = n == 1 && CellLayouts.All[3].Walls.Length == saved.Walls.Length + 1;
            CellLayoutEdits.Revert(3);
            Check(edited && back && again && CellLayoutEdits.Problems(CellLayouts.All[3]).Count == 0 && CellLayoutEdits.Problems(edit).Count == 0,
                "an edited layout is saved as one line, read back, used by the turned copies and reverts");
        }

        // SAVE skips a cell with a problem (owner Dec 5 audit): the file keeps the line it last had for it, or leaves it out
        {
            var saved = CellLayoutEdits.Original(3);
            var good = CellLayoutEdits.Clone(saved);
            good.Walls = good.Walls.Concat(new[] { new[] { 20, 20, 60, 20 } }).ToArray();
            CellLayoutEdits.Set(3, good);
            CellLayoutEdits.Parse(CellLayoutEdits.Serialize());  // (as read from the file: its line remembered)
            string goodLine = CellLayoutEdits.Line(CellLayouts.All[3]);
            var broken = CellLayoutEdits.Clone(good);
            broken.Walls = broken.Walls.Concat(new[] { new[] { 250, 0, 100, 50 } }).ToArray();  // (a wall in the top door lane)
            CellLayoutEdits.Set(3, broken);
            var skip = new List<string> { saved.Name };
            string kept = CellLayoutEdits.Serialize(skip), plain = CellLayoutEdits.Serialize();
            string other = CellLayouts.All[4].Name;
            var o = CellLayoutEdits.Clone(CellLayoutEdits.Original(4));
            o.Walls = o.Walls.Concat(new[] { new[] { 20, 20, 60, 20 } }).ToArray();
            CellLayoutEdits.Set(4, o);
            bool left = !CellLayoutEdits.Serialize(new List<string> { saved.Name, other }).Contains(other + "\t");
            CellLayoutEdits.Revert(3);
            CellLayoutEdits.Revert(4);
            Check(CellLayoutEdits.Problems(broken).Count > 0 && kept.Contains(goodLine) && !kept.Contains(CellLayoutEdits.Line(broken)) && plain.Contains(CellLayoutEdits.Line(broken)) && left,
                "SAVE skipping a cell with a problem keeps its last saved line (or leaves a never-saved one out)");
        }

        // set traps (the Cell Editor's SPIKES / SLOW / TURRET): saved in the line, read back, built exactly as set and turned with the cell
        {
            var saved = CellLayoutEdits.Original(1);  // (Four Pillars: pillars at 150 and 400)
            var edit = CellLayoutEdits.Clone(saved);
            edit.SetTraps = new[] { new[] { 1, 200, 200, 50, 50, 1 }, new[] { 2, 450, 50, 100, 150, 0 }, new[] { 0, 240, 175, 0, 0, 0 } };
            bool fine = CellLayoutEdits.Problems(edit).Count == 0;
            CellLayoutEdits.Set(1, edit);
            string file = CellLayoutEdits.Serialize();
            CellLayoutEdits.Revert(1);
            bool parsed = CellLayoutEdits.Parse(file) == 1 && CellLayouts.All[1].SetTraps.Length == 3 && CellLayouts.All[1].SetTraps[0][5] == 1;
            var s0 = RoomTraps.CellTraps(new CellLayouts.CellPlan { Layout = 1, Rot = 0 }, 0, 0);
            var s1 = RoomTraps.CellTraps(new CellLayouts.CellPlan { Layout = 1, Rot = 1 }, 0, 0);
            bool exact = s0.Count == 3 && s0[0].Kind == TrapKind.Spike && s0[0].Pos.DistanceTo(new V2(225, 225)) < 0.01f && s0[0].HalfX == 25f && s0[0].Phase == 1
                && s0[1].Kind == TrapKind.Slow && s0[1].Pos.DistanceTo(new V2(500, 125)) < 0.01f && s0[1].HalfX == 50f && s0[1].HalfY == 75f
                && s0[2].Kind == TrapKind.Turret && s0[2].Pos.DistanceTo(new V2(240, 175)) < 0.01f;
            bool turned = s1.Count == 3 && s1[1].Pos.DistanceTo(new V2(475, 500)) < 0.01f && s1[1].HalfX == 75f && s1[1].HalfY == 50f;  // ((x, y) -> (600 - y, x), sides swapped)
            bool snaps = RoomTraps.SnapInCell(edit.Walls, 240, 175, out V2 at, out V2 face) && Math.Abs(at.X - (200 + RoomTraps.WallOut)) < 0.01f && face.X == 1f
                && !RoomTraps.SnapInCell(new int[0][], 300, 60, out _, out _);  // (a doorway is no wall)
            var badEdit = CellLayoutEdits.Clone(edit);
            badEdit.SetTraps = new[] { new[] { 1, 150, 150, 50, 50, 0 }, new[] { 0, 300, 300, 0, 0, 0 }, new[] { 2, 0, 50, 50, 50, 0 } };
            int flagged = CellLayoutEdits.Problems(badEdit).Count;
            var spots = CellLayoutEdits.ProblemsAt(badEdit);  // (each with where it is, for the editor's rings)
            bool ringed = spots.Count == flagged && spots.Exists(p => p.Text.Contains("chest") && Math.Abs(p.X - 175) < 1 && Math.Abs(p.Y - 175) < 1 && p.R > 0)
                && spots.Exists(p => p.Text.Contains("enemy") && Math.Abs(p.X - 225) < 1 && Math.Abs(p.Y - 475) < 1);
            int roomLike = Enumerable.Range(0, CellLayouts.All.Length).Count(CellLayouts.RoomLike);
            CellLayoutEdits.Revert(1);
            bool back = CellLayouts.All[1].SetTraps.Length == 0 && RoomTraps.CellTraps(new CellLayouts.CellPlan { Layout = 1, Rot = 0 }, 0, 0).All(t => t.Kind != TrapKind.Turret || t.HalfX == 0f);
            Check(fine && parsed && exact && turned && snaps && flagged == 3 && back,
                "set traps are saved, read back and built exactly as set (turned with the cell); a plate in a wall or on the edge, or a turret with no wall, is flagged ("
                + fine + parsed + exact + turned + snaps + flagged + back + ")");
        }

        // lasers, pits and a set chest (Cell Editor): saved and read back, a laser's ends turn with the cell and it goes on and off, a room
        // over the cell finds its chest
        {
            var saved = CellLayoutEdits.Original(1);
            var edit = CellLayoutEdits.Clone(saved);
            edit.SetTraps = new[] { new[] { 3, 450, 225, 450, 375, 1 } };
            edit.Pits = new[] { new[] { 250, 100, 100, 50 } };
            edit.Chests = new[] { new[] { (int)ChestKind.Relic + 1, 300, 300 } };  // (a placed chest in the middle)
            bool fine = CellLayoutEdits.Problems(edit).Count == 0;
            CellLayoutEdits.Set(1, edit);
            string file = CellLayoutEdits.Serialize();
            CellLayoutEdits.Revert(1);
            bool parsed = CellLayoutEdits.Parse(file) == 1 && CellLayouts.All[1].Pits.Length == 1 && CellLayouts.All[1].Chests.Length == 1 && CellLayouts.All[1].Chests[0][0] == (int)ChestKind.Relic + 1 && CellLayouts.All[1].SetTraps[0][0] == 3;
            var l1 = RoomTraps.CellTraps(new CellLayouts.CellPlan { Layout = 1, Rot = 1 }, 0, 0);
            bool turned = l1.Count == 1 && l1[0].Kind == TrapKind.Laser && l1[0].Pos.DistanceTo(new V2(375, 450)) < 0.01f && l1[0].To.DistanceTo(new V2(225, 450)) < 0.01f
                && CellLayouts.TurnedOf(new CellLayouts.CellPlan { Layout = 1, Rot = 1 }).Pits[0][0] == 450;
            int on = 0, off = 0;
            for (float t = 0f; t < RelicGauntlet.LaserCycle; t += 0.05f)
                if (RoomTraps.LaserBeam(l1[0], t).Live) on++; else off++;
            var beam = RoomTraps.LaserBeam(l1[0], RelicGauntlet.LaserCycle * 0.5f + 0.1f);  // (phase 1: on from half a cycle)
            bool cycles = on > off && off > 0 && beam.Live && RelicGauntlet.Touches(beam, new V2(300, 452), 10f) && !RelicGauntlet.Touches(beam, new V2(300, 500), 10f);
            var badEdit = CellLayoutEdits.Clone(edit);
            badEdit.Pits = new[] { new[] { 250, 250, 100, 100 } };  // (under the chest)
            badEdit.SetTraps = new[] { new[] { 3, 100, 100, 110, 100, 0 } };  // (too short)
            int flagged = CellLayoutEdits.Problems(badEdit).Count;
            var spots = CellLayoutEdits.ProblemsAt(badEdit);  // (each with where it is, for the editor's rings)
            bool ringed = spots.Count == flagged && spots.Exists(p => p.Text.Contains("chest") && Math.Abs(p.X - 175) < 1 && Math.Abs(p.Y - 175) < 1 && p.R > 0)
                && spots.Exists(p => p.Text.Contains("enemy") && Math.Abs(p.X - 225) < 1 && Math.Abs(p.Y - 475) < 1);
            int roomLike = Enumerable.Range(0, CellLayouts.All.Length).Count(CellLayouts.RoomLike);
            var core = new List<ExpansionRoom>(Expansion.GridCore());
            var lone = Expansion.PlacementsFor(core, PieceShape.Mono).First().Rooms[0];
            CellLayouts.CellOf(lone.X + 1, lone.Y + 1, out int ocx, out int ocy);
            CellLayouts.ForcePlan(ocx, ocy, new CellLayouts.CellPlan { Layout = 1 });
            var all = new List<ExpansionRoom>(core) { lone };
            var chests = Game.SetChestsIn(new List<ExpansionRoom> { lone }, all);
            bool chestFound = chests.Count == 1 && chests[0].Code == (int)ChestKind.Relic + 1 && chests[0].At.DistanceTo(new V2(lone.X + Expansion.GridCell / 2, lone.Y + Expansion.GridCell / 2)) < 0.01f;
            CellLayouts.ClearForced();
            CellLayoutEdits.Revert(1);
            bool back = CellLayouts.All[1].Pits.Length == 0 && CellLayouts.All[1].Chests.Length == saved.Chests.Length;
            Check(fine && parsed && turned && cycles && flagged == 2 && chestFound && back,
                "set lasers, pits and a set chest are saved and read back; a laser turns with the cell, goes on and off and hurts along its line; a room over the cell finds its chest ("
                + fine + parsed + turned + cycles + flagged + chestFound + back + ")");
        }

        // an old round pit (retired: loads square), moving lasers, set chests and set enemies (Cell Editor): saved and read back (enemies by name), turned with the cell
        {
            var saved = CellLayoutEdits.Original(1);
            var edit = CellLayoutEdits.Clone(saved);
            edit.Pits = new[] { new[] { 225, 475, 25 } };  // (an old save's round pit)
            edit.SetTraps = new[] { new[] { 3, 450, 225, 450, 375, 0, CellLayout.LaserSweep, 100 }, new[] { 3, 125, 225, 125, 375, 0, CellLayout.LaserSpin, 1 } };
            edit.Chests = new[] { new[] { (int)ChestKind.Relic + 1, 475, 100 } };
            edit.Spawns = new[] { new SetSpawn(EnemyType.Brute, 125, 75, 3), new SetSpawn(EnemyType.BileSpitter, 500, 450, 2), SetSpawn.BasicAt(300, 500, 4) };
            bool fine = CellLayoutEdits.Problems(edit).Count == 0;
            CellLayoutEdits.Set(1, edit);
            string file = CellLayoutEdits.Serialize();
            CellLayoutEdits.Revert(1);
            var back = CellLayoutEdits.Parse(file) == 1 ? CellLayouts.All[1] : null;
            bool parsed = back != null && back.Pits[0].SequenceEqual(new[] { 200, 450, 50, 50 }) && back.SetTraps[0].Length == 8 && back.SetTraps[1][6] == CellLayout.LaserSpin && back.Chests.Length == 1
                && back.Spawns.Length == 3 && back.Spawns[1].Type == EnemyType.BileSpitter && back.Spawns[1].Count == 2 && file.Contains("Brute:125,75,3")
                && back.Spawns[2].Basic && back.Spawns[2].Count == 4 && !back.Spawns[0].Basic && file.Contains("Basic:300,500,4");
            var tq = CellLayouts.TurnedOf(new CellLayouts.CellPlan { Layout = 1, Rot = 1 });  // ((x, y) -> (600 - y, x))
            bool turned = tq.Pits[0].SequenceEqual(new[] { 100, 200, 50, 50 }) && tq.Chests[0][1] == 500 && tq.Chests[0][2] == 475
                && tq.Spawns[0].X == 525 && tq.Spawns[0].Y == 125 && tq.Spawns[0].Type == EnemyType.Brute && tq.Spawns[2].Basic;
            var lasers = RoomTraps.CellTraps(new CellLayouts.CellPlan { Layout = 1 }, 0, 0);
            RoomTraps.LaserEnds(lasers[0], 0f, out V2 s0a, out V2 s0b);
            RoomTraps.LaserEnds(lasers[0], RelicGauntlet.SweepPeriod * 0.5f, out V2 s1a, out V2 s1b);  // (the far end of its sweep: 100 to its left, seen from 450,225 toward 450,375)
            RoomTraps.LaserEnds(lasers[1], RelicGauntlet.SpinPeriod * 0.25f, out V2 p1a, out V2 p1b);  // (a quarter turn clockwise: lying across)
            bool moves = s0a.DistanceTo(new V2(450, 225)) < 0.01f && s1a.DistanceTo(new V2(550, 225)) < 0.5f && s1b.DistanceTo(new V2(550, 375)) < 0.5f
                && Math.Abs(p1a.Y - 300f) < 0.5f && Math.Abs(p1b.Y - 300f) < 0.5f && Math.Abs(Math.Abs(p1b.X - p1a.X) - 150f) < 0.5f && p1a.X > p1b.X;
            var turnedLasers = RoomTraps.CellTraps(new CellLayouts.CellPlan { Layout = 1, Rot = 1 }, 0, 0);
            RoomTraps.LaserEnds(turnedLasers[0], RelicGauntlet.SweepPeriod * 0.5f, out V2 t1a, out _);
            bool turnsToo = t1a.DistanceTo(new V2(375, 550)) < 0.5f;  // ((550, 225) turned)
            var badEdit = CellLayoutEdits.Clone(edit);
            badEdit.SetTraps = new[] { new[] { 3, 500, 225, 500, 375, 0, CellLayout.LaserSweep, 150 } };  // (sweeps out of the cell: to its left, east)
            badEdit.Chests = new[] { new[] { (int)ChestKind.Relic + 1, 175, 175 } };  // (in a pillar)
            badEdit.Spawns = new[] { new SetSpawn(EnemyType.Brute, 225, 475, 1) };  // (in the pit)
            int flagged = CellLayoutEdits.Problems(badEdit).Count;
            var spots = CellLayoutEdits.ProblemsAt(badEdit);  // (each with where it is, for the editor's rings)
            bool ringed = spots.Count == flagged && spots.Exists(p => p.Text.Contains("chest") && Math.Abs(p.X - 175) < 1 && Math.Abs(p.Y - 175) < 1 && p.R > 0)
                && spots.Exists(p => p.Text.Contains("enemy") && Math.Abs(p.X - 225) < 1 && Math.Abs(p.Y - 475) < 1);
            int roomLike = Enumerable.Range(0, CellLayouts.All.Length).Count(CellLayouts.RoomLike);
            bool unknown = CellLayoutEdits.SplitSpawns("NoSuchEnemy:1,2,3;Brute:4,5,6").Length == 1;
            CellLayoutEdits.Revert(1);
            Check(ringed && roomLike == 6, "the Cell Editor's problems say where they are (" + string.Join("; ", spots.ConvertAll(p => p.Text + " @" + p.X + "," + p.Y)) + "), and its list finds the 6 room-like layouts (" + roomLike + ")");
            Check(fine && parsed && turned && moves && turnsToo && flagged == 3 && unknown,
                "an old round pit loads square; sweeping and spinning lasers, set chests and set enemies are saved (enemies by name) and read back, turn with the cell, move as set, and are flagged when out of place ("
                + fine + parsed + turned + moves + turnsToo + flagged + unknown + ")");
        }

        var rooms = new List<ExpansionRoom>(Expansion.GridCore());
        var spot = Expansion.PlacementsFor(rooms, PieceShape.TetO).First();
        rooms.AddRange(spot.Rooms);
        var w1 = Expansion.Build(rooms, Expansion.GridCoreCuts());
        var w2 = Expansion.Build(rooms, Expansion.GridCoreCuts());
        Check(CellLayouts.OnLattice(spot.Rooms[0]) && w1.Cover.Length > 0 && w1.Cover.Length == w2.Cover.Length && w1.Cover.Where((c, i) => c.Pos.DistanceTo(w2.Cover[i].Pos) > 0.01f).Count() == 0,
            "a grid piece's cover is its cells' layouts, the same on every build (" + w1.Cover.Length + " walls)");

        // Roles: a piece's cells take their layout from where the rest of the piece lies.
        var layoutsSeen = new HashSet<int>();
        int badRole = 0, pieces = 0;
        foreach (PieceShape ps in Enum.GetValues(typeof(PieceShape)))
            foreach (var pl in Expansion.PlacementsFor(Expansion.GridCore(), ps).Take(8))
            {
                var all = new List<ExpansionRoom>(Expansion.GridCore());
                all.AddRange(pl.Rooms);
                var plans = CellLayouts.Plans(all);
                var mine = new HashSet<string>(); var cellList = new List<int[]>();
                foreach (var r in pl.Rooms) foreach (var o in CellLayouts.CellOrigins(r)) { CellLayouts.CellOf(o.X + 1, o.Y + 1, out int cx, out int cy); mine.Add(cx + "," + cy); cellList.Add(new[] { cx, cy }); }
                pieces++;
                Func<int, int, bool> has = (a, b) => mine.Contains(a + "," + b);
                foreach (var cc in cellList)
                {
                    int cx = cc[0], cy = cc[1];
                    CellLayouts.TryPlan(plans, cx, cy, out var plan);
                    layoutsSeen.Add(plan.Layout);
                    int nbs = (has(cx, cy - 1) ? 1 : 0) + (has(cx + 1, cy) ? 1 : 0) + (has(cx, cy + 1) ? 1 : 0) + (has(cx - 1, cy) ? 1 : 0);
                    string name = CellLayouts.All[plan.Layout].Name;
                    if (nbs == 1 && !(name == "Safe Room" || name == "Barracks" || name == "Vault Room")) badRole++;
                    if (nbs == 2 && !(name == "Hall & Alcoves" || name == "Vault Room" || name == "Corner Closets" || name == "Corner Vaults")) badRole++;
                    if (nbs == 1 && name == "Safe Room")  // its doorway faces the way in: the point 140 px that way is open, the far side walled
                    {
                        int d = has(cx, cy - 1) ? 0 : has(cx + 1, cy) ? 1 : has(cx, cy + 1) ? 2 : 3;
                        float dx = d == 1 ? 1 : d == 3 ? -1 : 0, dy = d == 2 ? 1 : d == 0 ? -1 : 0;
                        float ox = Expansion.GridX0 + cx * Expansion.GridCell + Expansion.GridCell / 2, oy = Expansion.GridY0 + cy * Expansion.GridCell + Expansion.GridCell / 2;
                        float k = 140f * CellLayouts.Scale;  // (140 px in the design frame)
                        if (CellLayouts.Blocked(new V2(ox + dx * k, oy + dy * k), 6f, plans) || !CellLayouts.Blocked(new V2(ox - dx * k, oy - dy * k), 6f, plans)) badRole++;
                    }
                }
            }
        Check(badRole == 0 && pieces > 40, "dead ends get a safe room, barracks or vault, corridors a hall, vault or closets, and a safe room's doorway faces the way in (" + pieces + " pieces, " + badRole + " bad)");
        Check(layoutsSeen.Count >= 6, "pieces use the room-like layouts (" + layoutsSeen.Count + " kinds)");

        var seen = new HashSet<int>();
        var one = new List<ExpansionRoom>(Expansion.GridCore());
        for (int cx = -5; cx < 15; cx++)
            for (int cy = -5; cy < 15; cy++)
            {
                var single = new List<ExpansionRoom> { new ExpansionRoom { X = Expansion.GridX0 + cx * Expansion.GridCell, Y = Expansion.GridY0 + cy * Expansion.GridCell, W = Expansion.GridCell, H = Expansion.GridCell } };
                CellLayouts.TryPlan(CellLayouts.Plans(single), cx, cy, out var pl1);
                seen.Add(pl1.Layout);
            }
        Check(seen.Count == CellLayouts.All.Length && CellLayouts.All.Length == 22, "a lone cell can use any of the 22 layouts: walls are shared by every room (" + seen.Count + ")");

        // Content sets (Docs/CellContentSets.md, owner Dec 4): the old tier layouts' contents are their tier sets now; a tiered mystery
        // room's cell takes its tier's set when its layout has one (a room's own tier variants: Tests/RoomTiers.cs); placed pieces never take a tier set.
        int[] tierOne = Enumerable.Range(0, CellLayouts.All.Length).Where(i => CellSets.Has(CellLayouts.All[i], SetTag.Tier1)).ToArray();
        int[] tierThree = Enumerable.Range(0, CellLayouts.All.Length).Where(i => CellSets.Has(CellLayouts.All[i], SetTag.Tier3)).ToArray();
        Check(tierOne.Length >= 2 && tierThree.Length >= 2, "tier I and tier III each have sets (" + tierOne.Length + ", " + tierThree.Length + ")");
        bool setsClean = true;
        for (int i = 0; i < CellLayouts.All.Length; i++)
            for (int k = 0; k < CellLayouts.All[i].Sets.Length; k++)
                setsClean &= CellLayoutEdits.Problems(CellLayouts.LayoutOf(new CellLayouts.CellPlan { Layout = i, Set = k + 1 })).Count == 0;
        Check(setsClean && tierOne.Concat(tierThree).All(i => CellLayoutEdits.Problems(CellLayouts.All[i]).Count == 0), "every layout keeps the room rules with its base contents and with each of its sets");
        foreach (int tierTag in new[] { 1, 3 })
        {
            int mine = 0, other = 0, cells = 0;
            var tag = CellSets.TierTag(tierTag);
            for (int i = 0; i < CellLayouts.All.Length; i++)
                for (int cx = 0; cx < 6; cx++)
                {
                    cells++;
                    var p = CellLayouts.PickSets(new CellLayouts.CellPlan { Layout = i }, tierTag, 0, cx, i);
                    if (p.Set > 0 && (CellLayouts.All[i].Sets[p.Set - 1].Tag & tag) != 0) mine++;
                    else if (p.Set > 0) other++;
                    else if (CellSets.Has(CellLayouts.All[i], tag)) other++;
                }
            Check(other == 0 && mine > 0, "a tier " + (tierTag == 1 ? "I" : "III") + " mystery room's cell takes its tier's set wherever its layout has one, never another tag's (" + mine + " of " + cells + ")");
        }
        var killBox = CellLayouts.All[CellLayouts.IndexOf("Kill Box")];
        var killSet = CellLayouts.LayoutOf(new CellLayouts.CellPlan { Layout = CellLayouts.IndexOf("Kill Box"), Set = 1 });
        Check(killBox.SetTraps.Length == 0 && killSet.SetTraps.Length == 2 && killSet.Walls == killBox.Walls, "a set swaps the contents (Kill Box's lasers are its tier III set's) and keeps the walls");
        int pieceTier = 0;
        for (int cx = -6; cx < 14; cx++)
            for (int cy = -6; cy < 14; cy++)
            {
                var one1 = new List<ExpansionRoom> { new ExpansionRoom { X = Expansion.GridX0 + cx * Expansion.GridCell, Y = Expansion.GridY0 + cy * Expansion.GridCell, W = Expansion.GridCell, H = Expansion.GridCell, Sets = CellSets.RoomCombat | CellSets.RoomLoot } };
                foreach (var kv in CellLayouts.Plans(one1))
                    foreach (int k in new[] { kv.Value.Set, kv.Value.LootSet })
                        if (k > 0 && (CellLayouts.All[kv.Value.Layout].Sets[k - 1].Tag & CellSets.TierTags) != 0) pieceTier++;
            }
        Check(pieceTier == 0, "a placed piece never takes a tier set (" + pieceTier + ")");
        var setLine = CellLayoutEdits.Line(killBox);
        var setBack = CellLayoutEdits.FromFields(setLine.Split('\t'), 0);
        Check(setBack.Sets.Length == 1 && setBack.Sets[0].Tag == SetTag.Tier3 && CellLayoutEdits.Line(setBack) == setLine && LayoutFold.CellEntry(setLine.Split('\t')).Contains("Tag = SetTag.Tier3"), "a layout's sets are kept in its saved line and fold back into the code");
        var plainOld = CellLayoutEdits.Clone(CellLayouts.All[0]); plainOld.Sets = new CellSet[0];
        var oldTier = new List<string>(CellLayoutEdits.Line(plainOld).Split('\t'));
        while (oldTier.Count < 11) oldTier.Add("");
        oldTier[10] = "2";
        var fromOld = CellLayoutEdits.FromLine(oldTier.ToArray(), 0);
        Check(fromOld.Sets.Length == 1 && fromOld.Sets[0].Tag == SetTag.Tier2 && fromOld.Sets[0].Spawns.Length == CellLayouts.All[0].Spawns.Length
            && fromOld.Sets[0].SetTraps.Length == CellLayouts.All[0].SetTraps.Length, "an old saved line's tier comes in as a set of that tier");

        var allRooms = new List<ExpansionRoom>(Expansion.GridCore());
        allRooms.AddRange(spot.Rooms);
        var plansAll = CellLayouts.Plans(allRooms);
        bool clear = true; int groupsTried = 0;  // (a placed group by a wall: its members step in toward its spot, `CellLayouts.Clear`)
        foreach (var r in spot.Rooms)
            foreach (var o in CellLayouts.CellOrigins(r))
                for (int gx = 75; gx < 600; gx += 150)
                    for (int gy = 75; gy < 600; gy += 150)
                    {
                        var p = CellLayouts.ToWorld(o, gx, gy);
                        if (CellLayouts.Blocked(p, 20f, plansAll))
                            continue;
                        groupsTried++;
                        for (int k = 0; k < 6; k++)
                            clear &= !CellLayouts.Blocked(CellLayouts.Clear(DormantGroups.Spot(p, k, 6), p, plansAll), 20f, plansAll);
                    }
        Check(clear && groupsTried > 20, "a group of six at any clear spot stands clear of the walls (" + groupsTried + " spots)");

        // Room traps: only the ones a cell sets (no rolled slots since Dec 4, Docs/CleanSlate.md), derived from the rooms, the same on every
        // build; only Combat grid rooms get them.
        {
            var t0 = RoomTraps.For(allRooms);
            var plans0 = CellLayouts.Plans(allRooms);
            int bareCells = 0, strays = 0;
            foreach (var r in spot.Rooms)
                foreach (var o in CellLayouts.CellOrigins(r))
                {
                    CellLayouts.CellOf(o.X + 1, o.Y + 1, out int bcx, out int bcy);
                    if (CellLayouts.TryPlan(plans0, bcx, bcy, out var bp) && CellLayouts.TurnedOf(bp).SetTraps.Length > 0)
                        continue;
                    bareCells++;
                    strays += t0.Count(t => t.Pos.X > o.X && t.Pos.X < o.X + Expansion.GridCell && t.Pos.Y > o.Y && t.Pos.Y < o.Y + Expansion.GridCell);
                }
            Check(bareCells > 0 && strays == 0, "a cell with no set traps gets none: no rolled ones (" + bareCells + " cells, " + strays + " traps)");
        }
        var trapCell = CellGen.Empty("Trap test");
        trapCell.Walls = new[] { new[] { 100, 100, 50, 50 } };
        trapCell.SetTraps = new[] { new[] { (int)TrapKind.Spike, 200, 200, 100, 50, 0 }, new[] { (int)TrapKind.Slow, 350, 350, 100, 100, 0 }, new[] { (int)TrapKind.Turret, 175, 125, 0, 0, 0 } };
        int trapLi = CellLayouts.Add(trapCell);
        foreach (var r in spot.Rooms)
            foreach (var o in CellLayouts.CellOrigins(r)) { CellLayouts.CellOf(o.X + 1, o.Y + 1, out int fcx, out int fcy); CellLayouts.ForcePlan(fcx, fcy, new CellLayouts.CellPlan { Layout = trapLi }); }
        var t1 = RoomTraps.For(allRooms); var t2 = RoomTraps.For(allRooms);
        int pieceCells = spot.Rooms.Sum(r => CellLayouts.CellOrigins(r).Count());
        Check(t1.Count == 3 * pieceCells && t1.Select((t, i) => t.Pos.DistanceTo(t2[i].Pos) < 0.01f && t.Kind == t2[i].Kind).All(b => b), "a Combat piece gets its cells' set traps, the same every time (" + t1.Count + ")");
        Check(t1.All(t => spot.Rooms.Any(r => t.Pos.X > r.X && t.Pos.X < r.X1 && t.Pos.Y > r.Y && t.Pos.Y < r.Y1)), "they stand inside the piece, none in the core");
        var shop = new List<ExpansionRoom>(Expansion.GridCore());
        var sp = spot.Rooms[0]; sp.Kind = RoomKind.Shop; shop.Add(sp);
        Check(RoomTraps.For(shop).Count == 0, "a shop gets none");
        var plates = t1.Where(t => t.Kind != TrapKind.Turret).ToList();
        Func<float, int, bool> onLine = (v, o) =>  // (a lattice cell's own floor grid: CellLayouts.Square px squares, Inset in from its lines)
        {
            float u = (((v - o) % Expansion.GridCell) + Expansion.GridCell) % Expansion.GridCell - CellLayouts.Inset;
            return Math.Abs(u / CellLayouts.Square - Math.Round(u / CellLayouts.Square)) < 0.001f;
        };
        Check(plates.Count > 0 && plates.All(t => onLine(t.Pos.X - t.HalfX, Expansion.GridX0) && onLine(t.Pos.X + t.HalfX, Expansion.GridX0) && onLine(t.Pos.Y - t.HalfY, Expansion.GridY0) && onLine(t.Pos.Y + t.HalfY, Expansion.GridY0)),
            "every plate's edges lie on its cell's floor grid");
        var spikes = t1.Where(t => t.Kind == TrapKind.Spike).ToList();
        Check(spikes.Count > 1 && spot.Rooms.All(r => spikes.Where(t => t.Pos.X > r.X && t.Pos.X < r.X1 && t.Pos.Y > r.Y && t.Pos.Y < r.Y1).Select(t => t.Phase).Distinct().Count() <= 1),
            "a set spike plate keeps one beat across its room's cells (owner Dec 9), so a plate drawn across a seam fires as one");
        CellLayouts.ClearForced();
        CellLayouts.Remove(trapLi);
        float upFrac = 0f;
        for (int i = 0; i < 480; i++) upFrac += RoomTraps.SpikesUp(i * 0.01f, 0) ? 1f / 480f : 0f;
        bool halves = true;
        for (int i = 0; i < 200; i++) halves &= RoomTraps.SpikesUp(i * 0.137f, 1) == RoomTraps.SpikesUp(i * 0.137f + RoomTraps.SpikeCycle / 2f, 0);
        Check(Math.Abs(upFrac - RoomTraps.SpikeUpFor / RoomTraps.SpikeCycle) < 0.02f && RoomTraps.SpikeCycle >= 4f && halves, "spikes are up " + (upFrac * 100f).ToString("0") + "% of a " + RoomTraps.SpikeCycle + " s cycle; phase 1 runs half a cycle behind");

        // trap odds squares (CellLayout.TrapOdds, owner Dec 3): an area that each room rolls into a spike plate, slow field, pit or nothing (never a turret, owner Dec 4)
        {
            var odds = new[] { CellLayout.TrapOdds, 100, 450, 100, 50, 1, 40, 30, 20 };
            var rng = new DetRandom(7);
            int[] n = new int[5];
            for (int i = 0; i < 4000; i++)
            {
                var r = RoomTraps.RollOdds(odds, rng);
                n[r == null ? 3 : r[0] == (int)TrapKind.Spike ? 0 : r[0] == (int)TrapKind.Slow ? 1 : r[0] == RoomTraps.OddsPit ? 2 : 4]++;
            }
            Func<int, int, bool> near = (got, pct) => Math.Abs(got - pct * 40) < 160;
            var spikeRoll = RoomTraps.SetTrapsOf(new[] { new[] { CellLayout.TrapOdds, 100, 450, 100, 50, 1, 100, 0, 0 } }, 1, new DetRandom(1));
            var pitSquare = new[] { CellLayout.TrapOdds, 100, 450, 100, 50, 0, 0, 0, 100 };
            var pitRoll = RoomTraps.SetTrapsOf(new[] { pitSquare }, 0, new DetRandom(1));
            var pitBoxes = RoomTraps.OddsPits(new[] { pitSquare }, 2, 5);
            bool shapes = spikeRoll.Count == 1 && spikeRoll[0].Kind == TrapKind.Spike && spikeRoll[0].Phase == 0 && Math.Abs(spikeRoll[0].HalfX - 50f) < 0.01f
                && pitRoll.Count == 0 && pitBoxes.Count == 1 && pitBoxes[0].SequenceEqual(new[] { 100, 450, 100, 50 }) && RoomTraps.OddsPits(new[] { odds }, 2, 5).All(p => p.Length == 4)
                && RoomTraps.SetTrapsOf(new[] { odds }, 0).Count == 0;
            Check(near(n[0], 40) && near(n[1], 30) && near(n[2], 20) && near(n[3], 10) && n[4] == 0 && shapes,
                "a trap odds square rolls 40/30/20/10 as spike/slow/pit/empty, never a turret (" + string.Join("/", n) + " of 4000), keeps its box and beat (a pit: the whole square, with the cell's pits, not a trap), and is left out with no roll");

            var cell = CellLayoutEdits.Clone(CellLayoutEdits.Original(3));
            cell.SetTraps = cell.SetTraps.Concat(new[] { odds }).ToArray();
            var line = CellLayoutEdits.Line(cell);
            var back = CellLayoutEdits.FromFields(line.Split('\t'), 0);
            bool kept = back.SetTraps.Any(t => t.SequenceEqual(odds)) && LayoutFold.CellEntry(line.Split('\t')).Contains("Odds(100, 450, 100, 50, 1, 40, 30, 20)");
            var over = CellLayoutEdits.Clone(cell);
            over.SetTraps = over.SetTraps.Select(t => t[0] == CellLayout.TrapOdds ? new[] { t[0], t[1], t[2], t[3], t[4], t[5], 60, 50, 0 } : t).ToArray();
            bool flagged = CellLayoutEdits.Problems(over).Any(p => p.Contains("odds")) && !CellLayoutEdits.Problems(cell).Any(p => p.Contains("odds"));
            int ai = CellLayouts.Add(cell);
            bool turnsKeep = true, same = true;
            var outcomes = new HashSet<string>();
            try
            {
                for (int rot = 0; rot < 4; rot++)
                {
                    var tt = CellLayouts.TurnedOf(new CellLayouts.CellPlan { Layout = ai, Rot = rot, Mirror = rot == 2 });
                    turnsKeep &= tt.SetTraps.Any(t => t[0] == CellLayout.TrapOdds && t.Length == 9 && t[6] == 40 && t[7] == 30 && t[8] == 20 && t[3] * t[4] == 5000);
                }
                for (int cx = 0; cx < 40; cx++)
                {
                    var plan = new CellLayouts.CellPlan { Layout = ai };
                    var a = RoomTraps.CellTraps(plan, cx, 3);
                    var b = RoomTraps.CellTraps(plan, cx, 3);
                    same &= a.Count == b.Count && a.Select((t, i) => t.Kind == b[i].Kind && t.Pos.DistanceTo(b[i].Pos) < 0.01f).All(x => x);
                    outcomes.Add(a.Count + ":" + string.Join(",", a.Select(t => t.Kind)));
                }
            }
            finally { CellLayouts.Remove(ai); }
            Check(kept && flagged && turnsKeep && same && outcomes.Count >= 3,
                "a trap odds square saves, folds to Odds(...), is flagged past 100%, keeps its odds when turned or mirrored, and rolls the same per cell but differs across cells (" + outcomes.Count + " outcomes)");
        }
    }

    /// The editor's SAVE writes edits into the code (`LayoutFold`).
    static void LayoutFoldTest()
    {
        var folded = new List<string>();
        string rest;
        string cell = "            new CellLayout { Name = \"Vault\",\n                Walls = new[] { W(1, 2, 3, 4) } },\n            new CellLayout { Name = \"Hall\",\n                Walls = new int[0][] },\n";
        string edits = "#! header\nVault\t200,200,200,50\t120,120\t100,300,1\t480,490\t1,100,100,50,50,1\t300,300,40\t-1\tThug:300,300,2\t2,150,150\nNope\t1,2,3,4\t\t\t\n";
        string code = LayoutFold.Cells(cell, edits, out rest, folded);
        bool cells = code.Contains("Walls = new[] { W(200, 200, 200, 50) },") && code.Contains("Spike(100, 100, 50, 50, 1)") && code.Contains("C(300, 300, 40)")
            && !code.Contains("Chest = ") && code.Contains("S(EnemyType.Thug, 300, 300, 2)") && code.Contains("Ch(ChestKind.Gold, 150, 150)")
            && code.Contains("Name = \"Hall\",\n                Walls = new int[0][] },") && !code.Contains("W(1, 2, 3, 4)")
            && !code.Contains("Sleepers") && !code.Contains("Loot") && !code.Contains("P(120, 120)")  // (an old line's slots are read past, never folded in)
            && folded.SequenceEqual(new[] { "Vault" }) && rest == "Nope\t1,2,3,4\t\t\t\n"
            // an entry with nothing past its walls ends at its own brace, not the next entry's (twice, as a second SAVE does)
            && LayoutFold.Cells(LayoutFold.Cells(cell, "Vault\t\t\t\t\n", out rest, folded), "Vault\t\t\t\t\n", out rest, folded).Contains("Name = \"Hall\"");
        // COPY CODE: SAVE of every (retired) layout into CellLayouts.cs as it ships (no layouts: Docs/CleanSlate.md) fills the empty list,
        // and each layout's copied entry is in it word for word (what's pasted goes in verbatim)
        var savedAll = new List<string>();
        var asMine = CellLayouts.All.Select(l => { var c = CellLayoutEdits.Clone(l); c.Made = true; return c; }).ToList();  // (cells you made: SAVE adds them)
        string src = LayoutFold.Cells(File.ReadAllText(Path.Combine(ScriptsDir, "Core", "CellLayouts.cs")).Replace("\r\n", "\n"), string.Join("\n", asMine.Select(CellLayoutEdits.Line)) + "\n", out string notSaved, savedAll);
        var notVerbatim = asMine.Where(l => !src.Contains(LayoutFold.CopyText(l).Split(new[] { '\n' }, 2)[1].TrimEnd('\n', ','))).Select(l => l.Name).ToList();
        Check(savedAll.Count == CellLayouts.All.Length && notSaved.Trim().Length == 0 && notVerbatim.Count == 0,
            "SAVE fills the empty CellLayouts.cs with every layout, and COPY CODE gives each entry exactly as SAVE writes it (" + savedAll.Count + " saved, " + notVerbatim.Count + " differ: " + string.Join(", ", notVerbatim.Take(3)) + ")");
        // every layout's own line folds back to an entry the code still finds (so a second SAVE replaces it again)
        string all = "";
        foreach (var l in CellLayouts.All)
            all += "            " + LayoutFold.CellEntry(CellLayoutEdits.Line(l).Split('\t')) + ",\n";
        var again = new List<string>();
        string lines = string.Join("\n", CellLayouts.All.Select(CellLayoutEdits.Line));
        bool round = LayoutFold.Cells(all, lines, out rest, again) == all && again.Count == CellLayouts.All.Length && rest == "";
        var basicLay = CellLayoutEdits.Clone(CellLayouts.All[1]);
        basicLay.Spawns = new[] { SetSpawn.BasicAt(300, 500, 4), new SetSpawn(EnemyType.Brute, 125, 75, 3) };
        string basicEntry = LayoutFold.CellEntry(CellLayoutEdits.Line(basicLay).Split('\t'));
        round = round && basicEntry.Contains("SBasic(300, 500, 4)") && basicEntry.Contains("S(EnemyType.Brute, 125, 75, 3)");  // (a Basic spot folds to SBasic)
        folded.Clear();
        string core = LayoutFold.Cores("new CoreLayout { Name = \"Ring\", Mirror = 1,\n    Pieces = new[] { P(2, 1, 1) } },\n", CoreLayoutEdits.Whole + "\nRing\t0,100,100,50,50;2,5,5\n", out rest, folded);
        bool cores = core == "new CoreLayout { Name = \"Ring\", Mirror = 1,\n    Pieces = new[] { P(0, 100, 100, 50, 50), P(2, 5, 5) } },\n" && rest == "";
        folded.Clear();
        string hub = LayoutFold.Hubs("public const string Data = \"Islands\\t\\t\\t\\n\";", "Cross\t0,0,10,10\t\t\n", out rest, folded);
        bool hubs = hub == "public const string Data = \"Cross\\t0,0,10,10\\t\\t\\nIslands\\t\\t\\t\\n\";" && folded.SequenceEqual(new[] { "Cross" });
        Check(cells && round && cores && hubs, "SAVE writes into the code: a cell layout line (every field) replaces its entry, an unknown name stays in the file, every layout folds back the same, core pieces and hub plans too ("
            + cells + "/" + round + "/" + cores + "/" + hubs + ")");

        // Faction role spawns (FactionRoles.cs): every faction has a member for each role (Basic its first), and a role spot saves,
        // loads and folds into the code by its role.
        var factions = Approaches.All.Concat(new[] { BasicFaction.Def }).ToList();
        var roleBad = new List<string>();
        foreach (var fd in factions)
        {
            var row = FactionRoles.RowOf(fd);
            if (row == null || row.Length != FactionRoles.Count || row.Distinct().Count() != row.Length)
            {
                roleBad.Add(fd.Boss + ": no full row");
                continue;
            }
            for (int r = 0; r < FactionRoles.Count; r++)
                if (!fd.Members.Any(m => m.Type == row[r]))
                    roleBad.Add(fd.Boss + "." + (FactionRole)r + " " + row[r] + " isn't a member");
            if (FactionRoles.Of(fd, FactionRole.Basic) != fd.Members[0].Type || row[0] != fd.Members[0].Type)
                roleBad.Add(fd.Boss + ": Basic isn't its first member");
        }
        var roleLay = CellLayoutEdits.Clone(CellLayouts.All[1]);
        roleLay.Spawns = new[] { SetSpawn.RoleAt(FactionRole.Lobber, 300, 500, 2), SetSpawn.BasicAt(125, 75, 1) };
        string roleLine = CellLayoutEdits.Line(roleLay);
        var roleBack = CellLayoutEdits.SplitSpawns(roleLine.Split('\t')[8]);
        string roleEntry = LayoutFold.CellEntry(roleLine.Split('\t'));
        bool roleSaves = roleLine.Contains("FactionLobber:300,500,2") && roleLine.Contains("Basic:125,75,1") && roleBack.Length == 2 && roleBack[0].Basic
            && roleBack[0].Role == FactionRole.Lobber && roleBack[0].Count == 2 && roleBack[1].Basic && roleBack[1].Role == FactionRole.Basic
            && roleEntry.Contains("SRole(FactionRole.Lobber, 300, 500, 2)") && roleEntry.Contains("SBasic(125, 75, 1)")
            && CellLayoutEdits.SplitSpawns("FactionNope:1,1,1;FactionBasic:1,1,1").Length == 0;  // (an unknown role is left out; Basic saves only as Basic)
        Check(roleBad.Count == 0 && roleSaves, "faction role spawns: every faction has a member for each of the 8 roles, Basic its first, and a role spot saves, loads and folds by its role ("
            + string.Join("; ", roleBad.Take(4)) + " " + roleSaves + ")");

        // The Dec 2 2026 audit's editor fixes.
        // The real CellLayouts.cs and CoreLayouts.cs: every layout's own line folds back byte for byte (hand comments kept).
        // (the cells: CellLayouts.cs with every layout saved in, as above; the core: CoreLayouts.cs as it ships, its plans bare)
        string realCells = src;
        var f1 = new List<string>();
        bool realRound = LayoutFold.Cells(realCells, string.Join("\n", asMine.Select(CellLayoutEdits.Line)), out rest, f1) == realCells && rest == "" && f1.Count == CellLayouts.All.Length;
        string realCores = File.ReadAllText(Path.Combine(ScriptsDir, "Core", "CoreLayouts.cs")).Replace("\r\n", "\n");
        var f2 = new List<string>();
        bool coreRound = false;
        BareSlate(() => coreRound = LayoutFold.Cores(realCores, CoreLayoutEdits.Whole + "\n" + string.Join("\n", CoreLayouts.All.Select(l => CoreLayoutEdits.Line(l.Name, l.Pieces))), out rest, f2) == realCores && rest == "" && f2.Count == CoreLayouts.All.Length);
        Check(realRound && coreRound, "re-saving every unchanged cell layout and core plan leaves the real code files byte for byte the same (" + realRound + "/" + coreRound + ")");
        // A core plan with no pieces writes `new int[0][]` (`new[] { }` doesn't compile), and only its own plan changes.
        string two = "new CoreLayout { Name = \"Ring\", Mirror = 1,\n    Pieces = new int[0][] },\nnew CoreLayout { Name = \"Other\", Mirror = 1,\n    Pieces = new[] { P(2, 1, 1) } },\n";
        string emptied = LayoutFold.Cores(two, CoreLayoutEdits.Whole + "\nOther\t\n", out rest, folded = new List<string>());
        string ringOnly = LayoutFold.Cores(two, CoreLayoutEdits.Whole + "\nRing\t2,5,5\n", out rest, folded);
        Check(emptied.Contains("Name = \"Other\", Mirror = 1,\n    Pieces = new int[0][] },") && ringOnly.Contains("Name = \"Ring\", Mirror = 1,\n    Pieces = new[] { P(2, 5, 5) } },") && ringOnly.Contains("Pieces = new[] { P(2, 1, 1) } },"),
            "an emptied core plan writes new int[0][], and a plan whose pieces were hand-written another way only changes itself");
        // A brace in a comment or string inside an entry doesn't end it early (or late): the next entry and the array stay.
        string braced = "            new CellLayout { Name = \"Vault\",  // see {\n                Walls = new int[0][] },\n            new CellLayout { Name = \"Hall\",\n                Walls = new int[0][] },\n        };\n";
        string bracedOut = LayoutFold.Cells(braced, "Vault\t1,2,3,4\t\t\t\n", out rest, folded = new List<string>());
        Check(bracedOut.Contains("W(1, 2, 3, 4)") && bracedOut.Contains("Name = \"Hall\"") && bracedOut.EndsWith("        };\n"), "a brace in a comment inside a layout's entry doesn't make SAVE eat the next one");
        // A hub line SAVE can't read stays in the edits file (it used to be dropped, and the file deleted).
        LayoutFold.Hubs("public const string Data = \"Islands\\t\\t\\t\\n\";", "Cross\t0,0,10,10\t\n", out rest, folded = new List<string>());
        Check(rest == "Cross\t0,0,10,10\t\n" && folded.Count == 0, "a hub edits line SAVE can't read stays in the file");
        // A UI text with a line separator or a control character still bakes into code that compiles: \uXXXX.
        string baked = UiEdits.Render("a\u2028b\u0085c\u0001d\t\"e\\\n");
        Check(baked.Contains("\"a\\u2028b\\u0085c\\u0001d\\t\\\"e\\\\\",") && !baked.Contains("\u2028"), "a UI text's line separators and control characters bake as \\uXXXX escapes");
    }
}
