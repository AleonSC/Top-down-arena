using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Arena;

// The Cell Editor speed-ups (CellGen.cs, Docs/CellDesigner.md steps 2-4): picks move, turn and flip exactly, stamps keep, ROLL and REMIX
// give only problem-free layouts from a seed, and text drafts read and write back.
static partial class Program
{
    static void CellGenTest()
    {
        Func<CellLayout, string> Key = l => CellLayoutEdits.Line(l);
        Func<CellLayout, string> Sorted = l =>  // (the same things in any order)
            string.Join("\t", Key(l).Split('\t').Skip(1).Select(f => string.Join(";", f.Split(';').OrderBy(x => x, StringComparer.Ordinal))));

        // Pick and merge: a box splits a layout into a piece and the rest, and back together it's the layout again
        bool split = CellLayouts.All.All(l =>
        {
            var p = CellGen.Pick(l, 0, 0, 300, 600, out var keep);
            return Sorted(CellGen.Merge(keep, p)) == Sorted(l) && CellGen.Count(p) + CellGen.Count(keep) == CellGen.Count(l);
        });
        Check(split, "a box pick and the rest merge back to every layout");

        // Moves, turns and flips undo exactly
        bool exact = CellLayouts.All.All(l =>
            Key(CellGen.Shift(CellGen.Shift(l, 50, -25), -50, 25)) == Key(l)
            && Key(CellGen.Turn(CellGen.Turn(l, 3, 600, 600), 1, 600, 600)) == Key(l)
            && Key(CellGen.Flip(CellGen.Flip(l, 600), 600)) == Key(l));
        Check(exact, "a move, a quarter turn and a flip each undo exactly on every layout");

        // A turned layout has the same problems count as turning the canvas would (a turn about the middle keeps doors and the middle)
        int worse = CellLayouts.All.Count(l => CellLayoutEdits.ProblemsAt(l).Count == 0 && CellLayoutEdits.ProblemsAt(CellGen.Turn(l, 1, 600, 600)).Count > 0);
        Check(worse == 0, "a clean layout turned a quarter about its middle is still clean (" + worse + " not)");

        // Placed: on the 50 grid and inside the cell, wherever the mouse is
        bool placed = true;
        var stamps = CellGen.BuiltInStamps();
        float[][] spots = { new[] { 0f, 0f }, new[] { 313f, 287f }, new[] { 600f, 600f }, new[] { 590f, 20f } };
        foreach (var s in stamps)
            for (int k = 0; k < 4; k++)
                foreach (var at in spots)
                {
                    var p = CellGen.Placed(s, k, k % 2 == 1, at[0], at[1]);
                    var b = CellGen.Bounds(p);
                    bool ok = b[0] >= 0 && b[1] >= 0 && b[2] <= 600 && b[3] <= 600 && p.Walls.All(w => w[0] % 50 == 0 && w[1] % 50 == 0) && CellGen.Count(p) == CellGen.Count(s);
                    if (!ok) Console.WriteLine("  " + s.Name + " k" + k + " at " + at[0] + ": " + string.Join(",", b) + " " + CellLayoutEdits.Line(p));
                    placed &= b[0] >= 0 && b[1] >= 0 && b[2] <= 600 && b[3] <= 600 && p.Walls.All(w => w[0] % 50 == 0 && w[1] % 50 == 0) && CellGen.Count(p) == CellGen.Count(s);
                }
        Check(placed && stamps.Length >= 4, "a stamp dropped anywhere, turned or flipped, stays inside the cell on the 50 grid");

        // Stamps: yours save and load back beside the built-in ones
        string path = Path.Combine(Path.GetTempPath(), "cellstamps_test_" + System.Diagnostics.Process.GetCurrentProcess().Id + ".txt");
        try
        {
            CellGen.LoadStamps(null);
            var mine = CellGen.AsStamp(CellGen.Pick(CellLayouts.All[4], 0, 0, 300, 300, out _), "Test nook");
            CellGen.Stamps.Add(mine);
            CellGen.SaveStamps(path);
            CellGen.LoadStamps(path);
            var back = CellGen.Stamps.FirstOrDefault(x => x.Name == "Test nook");
            Check(back != null && Key(back) == Key(mine) && CellGen.Stamps.Count == stamps.Length + 1 && File.ReadAllText(path).Split('\n').Count(x => x.Length > 0) == 1,
                "a saved stamp loads back as it was, and only yours go in the file");
        }
        finally { if (File.Exists(path)) File.Delete(path); CellGen.LoadStamps(null); }

        // ROLL: 100 seeds at every knob setting, each problem-free; the same seed gives the same layout
        int rolled = 0, clean = 0, tried = 0;
        var seen = new HashSet<string>();
        for (int seed = 1; seed <= 100; seed++)
        {
            int d = seed % 3;
            bool room = seed % 2 == 0, pits = seed % 5 != 0;
            tried++;
            var l = CellGen.Roll(seed, d, room, pits);
            if (l == null) continue;
            rolled++;
            if (CellLayoutEdits.ProblemsAt(l).Count == 0 && l.Walls.Length > 0) clean++;
            seen.Add(Key(l));
        }
        bool same = Enumerable.Range(1, 20).All(s => Key(CellGen.Roll(s, 1, false, true)) == Key(CellGen.Roll(s, 1, false, true)));
        Check(rolled == tried && clean == rolled && seen.Count >= 90 && same,
            "ROLL: 100 seeds all give a problem-free layout (" + clean + " of " + tried + ", " + seen.Count + " different), and a seed rolls the same again");

        // REMIX: a changed, problem-free layout that keeps its symmetry
        int remixed = 0, kept = 0, cleanR = 0, n = 0;
        for (int seed = 1; seed <= 40; seed++)
        {
            var src = CellGen.Roll(seed + 500, 1, false, false);
            if (src == null) continue;
            n++;
            var r = CellGen.Remix(src, seed);
            if (r == null) continue;
            remixed++;
            if (Key(r) != Key(src) && CellLayoutEdits.ProblemsAt(r).Count == 0) cleanR++;
            if (CellGen.SymOf(r) == CellGen.SymOf(src) || CellGen.SymOf(src) == CellGen.Sym.X) kept++;
        }
        Check(n > 30 && remixed >= n - 2 && cleanR == remixed && kept >= remixed - 2,
            "REMIX: changes a rolled layout, problem-free, its symmetry kept (" + remixed + " of " + n + " remixed, " + cleanR + " clean, " + kept + " same symmetry)");

        // Drafts: the text reads into boxes (touching squares one wall) and writes back the same
        string draft = "= Test draft\n" +
            "............\n" +
            ".###......#.\n" +
            ".###......#.\n" +
            "..........#.\n" +
            "....oo......\n" +
            "....oo......\n" +
            "............\n" +
            ".....SS.....\n" +
            "..U.....WW..\n" +
            "..e.....c...\n" +
            "............\n" +
            "............\n";
        var ds = CellGen.ParseDrafts("#! a comment\n\n" + draft);
        var dl = ds.Count == 1 ? ds[0] : null;
        Check(dl != null && dl.Name == "Test draft" && dl.Walls.Length == 2 && dl.Pits.Length == 1
            && dl.SetTraps.Length == 3 && dl.Spawns.Length == 1 && dl.Chests.Length == 1 && ToDraft(dl) == draft,
            "a text draft reads into walls, pits, plates, a turret, an enemy and a chest, and writes back the same");
        var oldDraft = CellGen.ParseDrafts(draft.Replace("= Test draft", "= Old draft").Replace(".###......#.\n..........#.", ".###..s...#.\n..t..T..$.#."));  // (an old draft's slots)
        Check(oldDraft.Count == 1 && ToDraft(oldDraft[0]).Replace("= Old draft", "= Test draft") == draft, "an old draft's sleeper, trap and loot slots (s t T $, retired) read as floor");

        // The example drafts all read, and IMPORT's templates line up with the editor's own format
        string ex = Path.Combine(ScriptsDir, "..", "..", "Docs", "CellDrafts", "examples.txt");
        var exs = File.Exists(ex) ? CellGen.ParseDrafts(File.ReadAllText(ex)) : new List<CellLayout>();
        bool lines = exs.All(x => Key(CellLayoutEdits.FromFields(Key(x).Split('\t'), 0)) == Key(x));
        int bad = exs.Count(x => CellLayoutEdits.ProblemsAt(x).Count > 0);
        foreach (var x in exs) foreach (var pb in CellLayoutEdits.ProblemsAt(x)) Console.WriteLine("  " + x.Name + ": " + pb.Text);
        Check(exs.Count >= 3 && lines && bad == 0, "Docs/CellDrafts/examples.txt: " + exs.Count + " drafts read, none with a problem (" + bad + ")");

        // The cell pile (owner Dec 3): a cell you make is a real cell at the end of `All`, saved and read back as one, kept out of the old
        // roll, and SAVE writes it into the code as a new entry
        var before = CellLayouts.All;
        var noRoll = new HashSet<string>(RoomDesigns.NoRoll);
        try
        {
            var made = CellGen.ParseDrafts(File.ReadAllText(ex))[0];
            int at = CellLayoutEdits.AddNew(made, CellLayouts.All[0].Name);  // (a name taken: a free one)
            var cell = CellLayouts.All[at];
            RoomDesigns.NoRoll.Add(cell.Name);
            bool added = at == before.Length && cell.Made && cell.Name == CellLayouts.All[0].Name + " 2" && CellLayoutEdits.IsNew(at) && CellLayouts.IndexOf(cell.Name) == at;
            string saved = CellLayoutEdits.Serialize();
            bool inFile = saved.Contains(CellLayoutEdits.Line(cell)) && CellLayoutEdits.Line(cell).EndsWith("\t1");
            int outs = 0;
            for (int s2 = 0; s2 < 300; s2++)
                outs += CellLayouts.PlansOfCells(new HashSet<long> { CellLayouts.CellKey(s2 * 7, -s2 * 3) }).Values.Count(x => x.Layout == at);
            CellLayouts.Remove(at);
            bool gone = CellLayouts.All.Length == before.Length && CellLayouts.IndexOf(cell.Name) < 0;
            int back = CellLayoutEdits.Parse(saved);  // (a fresh start: the file adds your cell again)
            bool reread = back >= 1 && CellLayouts.IndexOf(cell.Name) == before.Length && CellLayouts.All[before.Length].Made && Key(CellLayouts.All[before.Length]) == Key(cell);
            Check(added && inFile && outs == 0 && gone && reread, "a cell you make joins the pile under a free name, saves and reads back as yours, and the old roll never gives it (" + added + "/" + inFile + "/" + outs + "/" + gone + "/" + reread + ")");

            // SAVE in the Unity editor: your new cell becomes the last entry of CellLayouts.cs's All, and folds back the same after
            string real = File.ReadAllText(Path.Combine(ScriptsDir, "Core", "CellLayouts.cs")).Replace("\r\n", "\n");
            var fo = new List<string>();
            string rest2;
            string code = LayoutFold.Cells(real, CellLayoutEdits.Line(cell) + "\n", out rest2, fo);
            int entryAt = code.IndexOf("new CellLayout { Name = \"" + cell.Name + "\",", StringComparison.Ordinal);
            int arrayEnd = code.IndexOf("\n        };", entryAt, StringComparison.Ordinal);
            var fo2 = new List<string>();
            bool appended = rest2 == "" && fo.SequenceEqual(new[] { cell.Name }) && entryAt > 0 && arrayEnd > entryAt && code.Substring(entryAt, arrayEnd - entryAt).Contains("Made = true },")
                && code.Length > real.Length && LayoutFold.Cells(code, CellLayoutEdits.Line(cell) + "\n", out rest2, fo2) == code && rest2 == "";
            Check(appended, "SAVE writes a new cell of yours into CellLayouts.cs as the last entry of All, and saving it again changes nothing");
        }
        finally
        {
            CellLayouts.All = before;
            RoomDesigns.NoRoll = noRoll;
            CellLayouts.ForgetTurned();
        }
    }

    // (only the tests write a layout back as a draft)
    static string ToDraft(CellLayout l)
    {
        var g = new char[CellGen.Grid, CellGen.Grid];
        for (int r = 0; r < CellGen.Grid; r++) for (int c = 0; c < CellGen.Grid; c++) g[c, r] = '.';
        Action<int[], char> fill = (b, ch) =>
        {
            for (int r = 0; r < CellGen.Grid; r++)
                for (int c = 0; c < CellGen.Grid; c++)
                {
                    int x = c * 50 + 50 / 2, y = r * 50 + 50 / 2;
                    if (x > b[0] && x < b[0] + b[2] && y > b[1] && y < b[1] + b[3]) g[c, r] = ch;
                }
        };
        Action<float, float, char> spot = (x, y, ch) => { int c = (int)(x / 50), r = (int)(y / 50); if (c >= 0 && c < CellGen.Grid && r >= 0 && r < CellGen.Grid) g[c, r] = ch; };
        foreach (var p in l.Pits) if (p.Length == 4) fill(p, 'o'); else fill(new[] { p[0] - p[2], p[1] - p[2], 2 * p[2], 2 * p[2] }, 'o');
        foreach (var w in l.Walls) fill(w, '#');
        foreach (var t in l.SetTraps ?? new int[0][])
        {
            if (t[0] == (int)TrapKind.Spike) fill(new[] { t[1], t[2], t[3], t[4] }, 'S');
            else if (t[0] == (int)TrapKind.Slow) fill(new[] { t[1], t[2], t[3], t[4] }, 'W');
            else if (t[0] == (int)TrapKind.Turret) spot(t[1], t[2], 'U');
        }
        foreach (var p in l.Chests ?? new int[0][]) spot(p[1], p[2], 'c');
        foreach (var p in l.Spawns ?? new SetSpawn[0]) spot(p.X, p.Y, 'e');
        var sb = new StringBuilder("= ").Append(l.Name).Append('\n');
        for (int r = 0; r < CellGen.Grid; r++)
        {
            for (int c = 0; c < CellGen.Grid; c++) sb.Append(g[c, r]);
            sb.Append('\n');
        }
        return sb.ToString();
    }
}
