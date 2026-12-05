using System;
using System.Collections.Generic;
using System.Linq;
using Arena;

// Hand-made rooms everywhere, with tiers (Docs/RoomTiers.md, owner Dec 4): placed pieces, mystery and surprise rooms all roll your rooms;
// a room's tier I-III variants are content sets on its cells (`CellSet.Room` / `Variant`), one variant for the whole room, BASE without one.
static partial class Program
{
    static void RoomTiersTest()
    {
        var keepCells = CellLayouts.All;
        CellLayouts.All = (CellLayout[])CellLayouts.All.Clone();
        try
        {
            string a = CellLayouts.All[5].Name, b = CellLayouts.All[6].Name;
            var room = RoomDesign.New("Tiered", PieceShape.Domino);
            room.Sets = true;
            room.Live = true;
            room.Turns = false;
            room.SetList[0] = new RoomSet { Cells = { new RoomPick(a, 1, 0), new RoomPick(b, 1, 1) } };
            RoomDesigns.All = new List<RoomDesign> { room };
            Func<int, int, byte, byte, List<ExpansionRoom>> box = (cx, cy, tier, surprise) => new List<ExpansionRoom> { new ExpansionRoom {
                X = Expansion.GridX0 + cx * Expansion.GridCell, Y = Expansion.GridY0 + cy * Expansion.GridCell, W = 2 * Expansion.GridCell, H = Expansion.GridCell, Tier = tier, Surprise = surprise } };
            Action<Dictionary<int, CellLayout>> put = ch => { foreach (var kv in ch) CellLayouts.All[kv.Key] = kv.Value; CellLayouts.ForgetTurned(); };

            // A tier I variant drawn on the whole room: a chest added in slot B (a cell turned in the room) lands back where it was drawn
            var shown = RoomDesigns.Shown(room, 0);
            var whole = RoomWhole.Compose(PieceShape.Domino, shown);
            var ob = RoomWhole.Origin(PieceShape.Domino, 1);
            var chest = new[] { (int)ChestKind.Generic + 1, ob[0] + 450, ob[1] + 150 };
            whole.Chests = whole.Chests.Concat(new[] { chest }).ToArray();
            var parts = RoomWhole.Split(PieceShape.Domino, whole, shown.Select(p => p.Cell).ToList());
            put(RoomDesigns.PutVariant(room, shown, parts, 1, 1, 2));
            var vs = RoomDesigns.Variants(room, 1);
            var again = RoomWhole.Compose(PieceShape.Domino, shown, RoomDesigns.ShownSets(room, shown, 1, 1));
            bool walls = again.Walls.Length == RoomWhole.Compose(PieceShape.Domino, shown).Walls.Length;
            Check(vs.Count == 1 && vs[0][0] == 1 && vs[0][1] == 2 && again.Chests.Any(c => c.SequenceEqual(chest)) && walls && RoomDesigns.Variants(room, 2).Count == 0,
                "a tier I variant drawn on the whole room is kept on its cells and shows again as drawn, walls unchanged (" + vs.Count + " variants)");

            // Rolled at tier I: every cell takes that variant; a second variant: one of them, the same for all the room's cells
            var v2 = RoomWhole.Compose(PieceShape.Domino, shown);
            put(RoomDesigns.PutVariant(room, shown, RoomWhole.Split(PieceShape.Domino, v2, shown.Select(p => p.Cell).ToList()), 1, 2, 1));
            int same = 0, rolled = 0;
            var seen = new HashSet<int>();
            for (int s = 0; s < 40; s++)
            {
                var plans = CellLayouts.Plans(box(s * 3 - 20, s % 7, 1, 0));
                if (plans.Count != 2) continue;
                rolled++;
                var vars = plans.Values.Select(p => p.Set > 0 ? CellLayouts.All[p.Layout].Sets[p.Set - 1] : null).ToList();
                if (vars.All(x => x != null && x.Room == "Tiered" && x.Variant == vars[0].Variant)) { same++; seen.Add(vars[0].Variant); }
            }
            Check(rolled == 40 && same == 40 && seen.Count == 2, "a tier I room is one of its tier I variants, the same for all its cells (" + same + " of " + rolled + ", variants " + string.Join(",", seen) + ")");

            // No variant of the tier: BASE (or a cell's own tier set); a placed piece never takes a room's variant
            int leak = 0;
            for (int s = 0; s < 30; s++)
                foreach (byte t in new byte[] { 0, 2, 3 })
                    foreach (var p in CellLayouts.Plans(box(s * 3 - 40, -s, t, 0)).Values)
                        foreach (int k in new[] { p.Set, p.LootSet })
                            if (k > 0 && CellLayouts.All[p.Layout].Sets[k - 1].Room.Length > 0) leak++;
            Check(leak == 0, "a tier with no variant, and a placed piece, never take a room's tier variant (" + leak + ")");

            // Mystery and surprise rooms roll your rooms too; the Grid core and mini-boss rooms don't
            bool asSurprise = Enumerable.Range(0, 20).All(s => CellLayouts.Plans(box(s * 4, 9, 2, 1)).Values.Select(p => CellLayouts.All[p.Layout].Name).OrderBy(n => n).SequenceEqual(new[] { a, b }.OrderBy(n => n)));
            var gate = box(30, 30, 0, 0);
            var g0 = gate[0];
            g0.Kind = RoomKind.Gatekeeper;
            g0.Floating = true;
            gate[0] = g0;
            CellLayouts.OldRoll = false;
            bool gateBare = CellLayouts.Plans(gate).Count == 0;
            CellLayouts.OldRoll = true;
            Check(asSurprise && gateBare, "a surprise or mystery room is one of your rooms of its shape; a mini-boss room isn't (" + asSurprise + "/" + gateBare + ")");

            // Saved with the cell, folded into the code, copied with the room
            int at = CellLayouts.IndexOf(a);
            string line = CellLayoutEdits.Line(CellLayouts.All[at]);
            var back = CellLayoutEdits.FromFields(line.Split('\t'), 0);
            string entry = LayoutFold.CellEntry(line.Split('\t'));
            string copy = LayoutFold.RoomCopyText(room);
            Check(CellLayoutEdits.Line(back) == line && back.Sets.Count(x => x.Room == "Tiered") == 2 && entry.Contains("Room = \"Tiered\", Variant = 2")
                && copy.Contains("// room: room\\tTiered\\tDomino") && copy.Contains("new CellLayout { Name = \"" + a + "\"") && copy.Contains("new CellLayout { Name = \"" + b + "\""),
                "a variant is kept in its cell's saved line and code entry, and the room's COPY CODE gives its line and its cells");

            // Weight, rename, delete
            put(RoomDesigns.EditVariant(room, 1, 2, 4));
            bool weighted = RoomDesigns.Variants(room, 1).Single(v => v[0] == 2)[1] == 4;
            room.Name = "Renamed";
            put(RoomDesigns.RenameVariants(room, "Tiered"));
            bool renamed = RoomDesigns.Variants(room, 1).Count == 2 && RoomDesigns.NewVariant(room, 1) == 3;
            put(RoomDesigns.EditVariant(room, 1, 1));
            bool one = RoomDesigns.Variants(room, 1).Count == 1;
            put(RoomDesigns.EditVariant(room, 0, -1));
            bool none = RoomDesigns.Variants(room, 1).Count == 0 && !CellLayouts.All.Any(l => l.Sets.Any(x => x.Room.Length > 0));
            Check(weighted && renamed && one && none, "a variant's weight changes, a renamed room keeps its variants, and they delete one at a time or all at once");

            // The editor's helpers (owner Dec 5 audit): DUPLICATE, SPREAD to a room's other cells, and a variant's contents in BASE's walls
            put(RoomDesigns.PutVariant(room, shown, parts, 1, 1, 2));
            put(RoomDesigns.CopyVariant(room, 1, 1, 2));
            var vd = RoomDesigns.Variants(room, 1);
            int ai = CellLayouts.IndexOf(a);
            Func<int, int, int[][]> chestsOf = (li, v) => CellLayouts.All[li].Sets.First(x => RoomDesigns.IsVariant(x, room.Name, 1, v)).Chests;
            bool dup = vd.Count == 2 && vd[1][0] == 2 && vd[1][1] == 2 && chestsOf(ai, 2).Length == chestsOf(ai, 1).Length;
            string cc = CellLayouts.All[7].Name, d = CellLayouts.All[8].Name;
            room.SetList.Add(new RoomSet { Cells = { new RoomPick(cc, 1, 0), new RoomPick(d, 1, 1) } });
            int before = RoomDesigns.VariantCover(room, 1, 1, out int cells);
            put(RoomDesigns.SpreadVariant(room, shown, 1, 1, out int nudged, out int stuck));
            int after = RoomDesigns.VariantCover(room, 1, 1, out _);
            int ci = CellLayouts.IndexOf(cc), di = CellLayouts.IndexOf(d), bi = CellLayouts.IndexOf(b);
            bool sameA = chestsOf(ci, 1).Length == chestsOf(ai, 1).Length && chestsOf(ci, 1).Zip(chestsOf(ai, 1), (x, y) => x.SequenceEqual(y)).All(t => t);
            bool sameB = chestsOf(di, 1).Length == chestsOf(bi, 1).Length && chestsOf(di, 1).Zip(chestsOf(bi, 1), (x, y) => x.SequenceEqual(y)).All(t => t);  // (both turned once: the same frame)
            var spreadBad = RoomDesigns.VariantProblems(room, 1, 1).Where(x => x.StartsWith(cc + ": ") || x.StartsWith(d + ": ")).ToList();
            bool kept = chestsOf(ci, 1).Length == chestsOf(ai, 1).Length && chestsOf(di, 1).Length == chestsOf(bi, 1).Length;
            Check(dup && before == 2 && cells == 4 && after == 4 && kept && (nudged > 0 || (sameA && sameB)) && (spreadBad.Count == 0 || stuck > 0),
                "DUPLICATE copies a variant with its weight; SPREAD gives it to the other sets' cells in their slots, nudged off their walls (" + before + "/" + cells + " then " + after
                + ", " + nudged + " nudged, " + stuck + " stuck" + (spreadBad.Count > 0 ? ": " + string.Join("; ", spreadBad) : "") + ")");

            // SPREAD fits a cell with other walls: a chest drawn in the middle of a wall moves to the nearest free spot, a clear one stays
            var wl = CellLayouts.All[ai].Walls.First(w => w[2] >= 50 && w[3] >= 50 || w[2] >= 100 || w[3] >= 100);
            var inside = new CellSet { Chests = new[] { new[] { (int)ChestKind.Generic + 1, wl[0] + wl[2] / 2, wl[1] + wl[3] / 2 } } };
            var fitted = CellSets.FitInto(CellLayouts.All[ai], inside, out int mvd, out int stk);
            var probe = CellLayoutEdits.Clone(CellLayouts.All[ai]);
            probe.Chests = fitted.Chests;
            probe.Spawns = new SetSpawn[0];
            probe.SetTraps = new int[0][];
            bool clear = !CellLayoutEdits.ProblemsAt(probe).Any(x => x.Text.Contains("chest"));
            int far = Math.Abs(fitted.Chests[0][1] - inside.Chests[0][1]) + Math.Abs(fitted.Chests[0][2] - inside.Chests[0][2]);
            var still = CellSets.FitInto(CellLayouts.All[ai], fitted, out int mv2, out _);
            Check(mvd == 1 && stk == 0 && clear && far > 0 && far <= 2 * CellSets.Reach && mv2 == 0 && still.Chests[0].SequenceEqual(fitted.Chests[0]),
                "SPREAD moves a chest out of a wall to the nearest free spot (" + far + " px) and leaves a clear one where it is");
            var wall = CellLayouts.All[ai].Walls.FirstOrDefault(w => w[2] >= 50 && w[3] >= 50) ?? CellLayouts.All[ai].Walls[0];
            var inWall = new[] { (int)ChestKind.Generic + 1, wall[0] + wall[2] / 2, wall[1] + wall[3] / 2 };
            var bad = RoomWhole.Compose(PieceShape.Domino, shown);
            var o0 = RoomWhole.Origin(PieceShape.Domino, 0);
            bad.Chests = bad.Chests.Concat(new[] { new[] { inWall[0], o0[0] + inWall[1], o0[1] + inWall[2] } }).ToArray();
            put(RoomDesigns.PutVariant(room, shown, RoomWhole.Split(PieceShape.Domino, bad, shown.Select(p => p.Cell).ToList()), 3, 1, 1));
            var stale = RoomDesigns.VariantProblems(room, 3, 1);
            Check(stale.Any(x => x.StartsWith(a + ": ")) && !RoomDesigns.VariantProblems(room, 1, 2).Any(x => x.StartsWith(a + ": ")),
                "a variant with a chest in BASE's wall is flagged on that cell, one with BASE's contents there isn't (" + string.Join("; ", stale) + ")");
        }
        finally
        {
            CellLayouts.All = keepCells;
            CellLayouts.ForgetTurned();
            RoomDesigns.Reset();
        }
    }
}
