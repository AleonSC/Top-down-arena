using System;
using System.Collections.Generic;
using System.Linq;
using Arena;

// Hand-made rooms (RoomDesigns.cs, Docs/CellDesigner.md, Docs/RoomTiers.md): a piece shape's slots take cells you picked, by SLOTS or SETS;
// every room of a shape with a LIVE room is one of them.
static partial class Program
{
    static void RoomDesignsTest()
    {
        string a = CellLayouts.All[0].Name, b = CellLayouts.All[1].Name, c = CellLayouts.All[2].Name, d = CellLayouts.All[3].Name;
        try
        {
            // The text: a SLOTS room and a SETS room read back the same
            var slots = RoomDesign.New("Bend", PieceShape.TetL);
            slots.Live = true;
            slots.Weight = 3;
            slots.Slots[0].Add(new RoomPick(a, 2, 1));
            slots.Slots[1].Add(new RoomPick(b, 1, RoomPick.Any));
            slots.Slots[1].Add(new RoomPick(c, 3, 0));
            slots.Slots[2].Add(new RoomPick(d, 1, 2));
            slots.Slots[3].Add(new RoomPick(a, 1, 3));
            var sets = RoomDesign.New("Hall", PieceShape.TriI);
            sets.Sets = true;
            sets.Live = true;
            sets.Turns = false;
            sets.SetList[0] = new RoomSet { Weight = 2, Cells = { new RoomPick(a, 1, 0), new RoomPick(a, 1, 0), new RoomPick(b, 1, 1) } };
            sets.SetList.Add(new RoomSet { Weight = 1, Cells = { new RoomPick(a, 1, 0), new RoomPick(c, 1, RoomPick.Any), new RoomPick(d, 1, 0) } });
            RoomDesigns.All = new List<RoomDesign> { slots, sets };
            string text = RoomDesigns.Text();
            RoomDesigns.Parse("share\t100,0,0,0,0,0,0,0,0\nnoroll\t" + b + "\n" + text);  // (an old file's retired share and noroll lines are read past)
            Check(RoomDesigns.Text() == text && RoomDesigns.All.Count == 2 && RoomDesigns.All[1].Sets && !RoomDesigns.All[1].Turns,
                "a SLOTS room and a SETS room read back as saved (an old file's YOURS shares and ROOMS ONLY lines read past)");
            slots = RoomDesigns.All[0];
            sets = RoomDesigns.All[1];

            // Fits: every turn and mirror of every shape is found as its own shape
            bool fitsOk = true;
            for (int s = 0; s < RoomDesigns.Shapes; s++)
                foreach (var cells in Expansion.PieceShapeOrients((PieceShape)s))
                {
                    var f = RoomDesigns.FitsOf(cells.Select(x => new[] { x[0] + 7, x[1] - 3 }).ToList());
                    fitsOk &= f.Count > 0 && f.All(x => x.Shape == (PieceShape)s);
                }
            Check(fitsOk, "every turn and mirror of every piece shape is matched to its shape");

            // Placement: a wall's middle lands where turning and mirroring the whole room as drawn puts it
            var bend = Expansion.PieceShapeBase(PieceShape.TetL);
            int bad = 0, tried = 0;
            foreach (var fit in RoomDesigns.FitsOf(bend.ToList()).Concat(Enumerable.Range(0, 8).SelectMany(k => RoomDesigns.FitsOf(Expansion.PieceShapeOrients(PieceShape.TetL)[k % Expansion.PieceShapeOrients(PieceShape.TetL).Count].ToList()))))
                for (int r = 0; r < 4; r++)
                {
                    var pick = new RoomPick(CellLayouts.All[4].Name, 1, r);  // (a layout with walls off its middle)
                    var plans = RoomDesigns.Build(new RoomDesign { Shape = PieceShape.TetL, Sets = true, SetList = { new RoomSet { Cells = { pick, pick, pick, pick } } } }, fit, 0, 0, new DetRandom(r));
                    for (int i = 0; i < 4; i++)
                    {
                        var drawn = CellLayouts.TurnedOf(new CellLayouts.CellPlan { Layout = 4, Rot = r }).Walls;
                        var placed = CellLayouts.TurnedOf(plans[CellLayouts.CellKey(fit.Cells[i][0], fit.Cells[i][1])]).Walls;
                        for (int w = 0; w < drawn.Length; w++)
                        {
                            // the room as drawn: slot i's cell at bend[i]; mirror (x to -x) then turn (x, y) to (-y, x) about the room's corner
                            double px = bend[i][0] * 600 + drawn[w][0] + drawn[w][2] / 2.0 - (bend[i][0] * 600 + 300), py = drawn[w][1] + drawn[w][3] / 2.0 - 300;
                            if (fit.Mirror) px = -px;
                            for (int t = 0; t < fit.Turn; t++) { double nx = -py; py = px; px = nx; }
                            double qx = px + 300, qy = py + 300;
                            tried++;
                            if (!placed.Any(p => Math.Abs(p[0] + p[2] / 2.0 - qx) < 0.01 && Math.Abs(p[1] + p[3] / 2.0 - qy) < 0.01))
                                bad++;
                        }
                    }
                }
            Check(bad == 0 && tried > 100, "a room turned or mirrored: every cell's walls turn and mirror with the room (" + bad + " of " + tried + " off)");

            // Mirror: twice is the layout again; a moving laser sweeps and spins the other way
            int mi = Array.FindIndex(CellLayouts.All, l => l.SetTraps.Any(t => t[0] == (int)TrapKind.Laser && t.Length > 7));
            var m2 = CellLayouts.Mirrored(CellLayouts.Mirrored(CellLayouts.All[4]));
            bool twice = m2.Walls.Zip(CellLayouts.All[4].Walls, (p, q) => p.SequenceEqual(q)).All(x => x);
            bool laser = mi < 0 || CellLayouts.Mirrored(CellLayouts.All[mi]).SetTraps.Zip(CellLayouts.All[mi].SetTraps, (p, q) => p[0] != (int)TrapKind.Laser || p.Length < 8 || p[7] == -q[7]).All(x => x);
            Check(twice && laser, "a cell mirrored twice is itself, and a mirrored moving laser turns the other way");

            // The roll: share 100 makes every Bend piece yours, each cell from its slot's pool
            int yours = 0, inPool = 0;
            for (int s = 0; s < 40; s++)
            {
                var placed = RoomDesigns.Roll(bend.Select(x => new[] { x[0] + s * 5, x[1] - s }).ToList());
                if (placed == null) continue;
                yours++;
                var names = bend.Select(x => CellLayouts.All[placed[CellLayouts.CellKey(x[0] + s * 5, x[1] - s)].Layout].Name).ToArray();
                if (names[0] == a && (names[1] == b || names[1] == c) && names[2] == d && names[3] == a) inPool++;
            }
            Check(yours == 40 && inPool == 40, "every L piece as drawn is your room, each slot from its pool (" + yours + ", " + inPool + " of 40)");

            // A room AS DRAWN only where the piece lies as drawn; SETS keep their cells together
            var line = new[] { new[] { 0, 0 }, new[] { 1, 0 }, new[] { 2, 0 } };
            var upright = new[] { new[] { 0, 0 }, new[] { 0, 1 }, new[] { 0, 2 } };
            int asSet = 0, rolled = 0;
            for (int s = 0; s < 40; s++)
            {
                var p = RoomDesigns.Roll(line.Select(x => new[] { x[0] + s * 3, x[1] + s }).ToList());
                if (p == null) continue;
                rolled++;
                var names = line.Select(x => CellLayouts.All[p[CellLayouts.CellKey(x[0] + s * 3, x[1] + s)].Layout].Name).ToArray();
                if (names.SequenceEqual(new[] { a, a, b }) || names.SequenceEqual(new[] { a, c, d })) asSet++;
            }
            bool none = Enumerable.Range(0, 20).All(s => RoomDesigns.Roll(upright.Select(x => new[] { x[0] + s, x[1] + s * 4 }).ToList()) == null);
            Check(rolled == 40 && asSet == 40 && none, "SETS: a whole set each time (" + asSet + " of 40); AS DRAWN: never on a piece turned the other way");

            // Every piece of a shape with a LIVE room is one (no YOURS share since Dec 4); a draft or an empty slot: none (bare floor)
            bool off0 = Enumerable.Range(0, 30).All(s => RoomDesigns.Roll(bend.Select(x => new[] { x[0] + s * 5, x[1] - s }).ToList()) != null);
            slots.Live = false;
            bool draft = RoomDesigns.Roll(bend.ToList()) == null;
            slots.Live = true;
            slots.Slots[2].Clear();
            bool empty = RoomDesigns.Roll(bend.ToList()) == null && RoomDesigns.Problems(slots).Count == 1;
            Check(off0 && draft && empty, "every piece of a shape with a LIVE room is one of yours; a draft or a slot with no cell: none");

            // No room of the shape, no old roll (the game since Dec 4): bare floor
            RoomDesigns.All.Clear();
            CellLayouts.OldRoll = false;
            bool bare = CellLayouts.PlansOfCells(new HashSet<long> { CellLayouts.CellKey(3, 4) }).Count == 0;
            CellLayouts.OldRoll = true;
            Check(bare, "a shape with no room of yours is bare floor (the old roll is retired)");

            // The code: SAVE in the Unity editor writes the rooms into RoomDesigns.Generated.cs's Data
            RoomDesigns.All.Add(sets);
            string want = RoomDesigns.Text();
            string code = "        public const string Data = \"\";\n";
            var folded = new List<string>();
            string rest;
            string next = LayoutFold.Rooms(code, want + "#! a comment\n", out rest, folded);
            var mm = System.Text.RegularExpressions.Regex.Match(next, "Data = \"((?:[^\"\\\\]|\\\\.)*)\";");
            string back = mm.Groups[1].Value.Replace("\\t", "\t").Replace("\\n", "\n").Replace("\\\"", "\"").Replace("\\\\", "\\");
            Check(mm.Success && back == want && rest == "" && folded.SequenceEqual(new[] { "Hall" }), "SAVE folds the rooms into the code's Data and reads back the same");

            // A saved RoomDesigns.txt keeps its own rooms and gains the code's rooms it lacks (a room pasted into the code after it was saved)
            RoomDesigns.Reset();
            var codeNames = RoomDesigns.All.Select(r => r.Name).ToList();
            var older = RoomDesign.New("Mine Only", PieceShape.Domino);
            var mineCopy = RoomDesigns.Line(RoomDesigns.All[0]).Replace("\tlive\t", "\tdraft\t");
            string path = System.IO.Path.GetTempFileName();
            System.IO.File.WriteAllText(path, mineCopy + "\n" + RoomDesigns.Line(older) + "\n");
            RoomDesigns.Load(path);
            System.IO.File.Delete(path);
            Check(codeNames.Count > 0 && codeNames.All(n => RoomDesigns.All.Exists(r => r.Name == n)) && RoomDesigns.All.Exists(r => r.Name == "Mine Only")
                && !RoomDesigns.All.Find(r => r.Name == codeNames[0]).Live && RoomDesigns.All.Count == codeNames.Count + 1,
                "a saved rooms file keeps its rooms (its version wins) and gains the code's rooms it lacks (" + RoomDesigns.All.Count + ")");
        }
        finally
        {
            RoomDesigns.Reset();
        }
    }
}
