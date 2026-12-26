using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;

namespace Arena
{
    /// Writes layouts edited in the Cell Editor into the code (the one way in: the Unity editor's SAVE): cell layouts
    /// (CellLayoutEdits.txt lines) into Core/CellLayouts.cs, hub plans into Core/HubLayouts.Generated.cs and core plans into
    /// Core/CoreLayouts.cs. The Unity editor's SAVE calls `Write`, so the next build has the edit with no fold step. Each
    /// function takes the code's text and the edits file's text, and gives back the new code, the lines it couldn't place
    /// (`rest`) and the names it folded.
    public static class LayoutFold
    {
        public const string CellCode = "Assets/Scripts/Core/CellLayouts.cs";
        public const string HubCode = "Assets/Scripts/Core/HubLayouts.Generated.cs";
        public const string CoreCode = "Assets/Scripts/Core/CoreLayouts.cs";
        public const string RoomCode = "Assets/Scripts/Core/RoomDesigns.Generated.cs";
        public const string ArenaCode = "Assets/Scripts/Core/BossArenas.cs";

        static IEnumerable<string> Lines(string edits)
        {
            foreach (var raw in edits.Split('\n'))
            {
                string ln = raw.TrimEnd('\r');
                if (ln.Length > 0 && !ln.StartsWith("#!", StringComparison.Ordinal))
                    yield return ln;
            }
        }

        static List<int[]> Items(string text)
        {
            var list = new List<int[]>();
            if (text.Length == 0)
                return list;
            foreach (var p in text.Split(';'))
                list.Add(System.Array.ConvertAll(p.Split(','), v => int.Parse(v.Trim(), CultureInfo.InvariantCulture)));
            return list;
        }

        static string Call(string fn, int[] v, int n = -1)
        {
            if (n < 0)
                n = v.Length;
            var parts = new string[n];
            for (int i = 0; i < n; i++)
                parts[i] = v[i].ToString(CultureInfo.InvariantCulture);
            return fn + "(" + string.Join(", ", parts) + ")";
        }

        static string NewArray(IEnumerable<string> items)
        {
            var list = new List<string>(items);
            return "new[] { " + string.Join(", ", list) + " }";
        }

        static string Points(string text, string fn)
        {
            if (text.Length == 0)
                return "new int[0][]";
            var calls = new List<string>();
            foreach (var v in Items(text))
                calls.Add(Call(fn, v));
            return NewArray(calls);
        }

        static string SetTraps(string text)
        {
            var calls = new List<string>();
            foreach (var v in Items(text))
                calls.Add(v[0] == CellLayout.TrapOdds ? Call("Odds", new[] { v[1], v[2], v[3], v[4], v[5], v[6], v[7], v.Length > 8 ? v[8] : 0 })
                    : v[0] == 0 ? Call("Turret", new[] { v[1], v[2] })
                    : v[0] == 1 ? Call("Spike", new[] { v[1], v[2], v[3], v[4], v[5] })
                    : v[0] == 2 ? Call("Slow", new[] { v[1], v[2], v[3], v[4] })
                    : v[0] != 3 ? Call("Row", v)  // (a trapdoor, camera, pressure plate or door: the row as it is)
                    : v.Length < 8 || v[6] == 0 ? Call("Laser", new[] { v[1], v[2], v[3], v[4], v[5] })
                    : Call("Laser", new[] { v[1], v[2], v[3], v[4], v[5], v[6], v[7] }));
            return NewArray(calls);
        }

        static string Chest(int kindPlusOne) => ((ChestKind)(kindPlusOne - 1)).ToString();

        static string Field(string[] f, int i) => f.Length > i ? f[i] : "";

        static string SpawnsCode(string text)
        {
            var calls = new List<string>();
            foreach (var p in text.Split(';'))
            {
                var nv = p.Split(':');
                var v = Items(nv[1])[0];
                int n = v.Length > 4 && v[4] > 0 ? 5 : v.Length > 3 && v[3] > 0 ? 4 : 3;  // (a 4th number: asleep, its wake radius; a 5th: NOTHING %)
                if (nv[0] == SetSpawn.RandomName)
                    calls.Add(Call("SRandom", v, n));
                else if (nv[0] == SetSpawn.BasicName)
                    calls.Add(Call("SBasic", v, n));
                else if (SetSpawn.TryRole(nv[0], out var role))
                    calls.Add("SRole(FactionRole." + role + ", " + Call("", v, n).Substring(1));  // (a faction role's spot, FactionRoles.cs)
                else
                    calls.Add("S(EnemyType." + nv[0] + ", " + Call("", v, n).Substring(1));
            }
            return NewArray(calls);
        }

        static string ChestsCode(string text)
        {
            var calls = new List<string>();
            foreach (var v in Items(text))
            {
                var at = v.Length > 3 && v[3] > 0 ? new[] { v[1], v[2], v[3] } : new[] { v[1], v[2] };  // (a 4th number: NOTHING %)
                calls.Add(v[0] == CellLayout.ChestRandom ? Call("ChRandom", at) : "Ch(ChestKind." + Chest(v[0]) + ", " + Call("", at).Substring(1));
            }
            return NewArray(calls);
        }

        /// A layout's `Sets = new[] { new CellSet { ... }, ... }` from its line's sets field (`CellLayoutEdits.JoinSets`).
        static string SetsCode(string text)
        {
            var sets = new List<string>();
            foreach (var item in text.Split('|'))
            {
                var f = item.Split('/');
                var b = new StringBuilder("new CellSet { Tag = SetTag." + f[0].Replace("+", " | SetTag."));
                if (f[1] != "1")
                    b.Append(", Weight = ").Append(f[1]);
                if (f.Length == 11)  // (a hand-made room's tier variant: Docs/RoomTiers.md)
                    b.Append(", Room = \"").Append(f[9].Replace("\\", "\\\\").Replace("\"", "\\\"")).Append("\", Variant = ").Append(f[10]);
                // (f[2..4], the retired slots, are left out)
                if (f[5].Length > 0) b.Append(",\n                    SetTraps = ").Append(SetTraps(f[5]));
                if (f[7].Length > 0) b.Append(",\n                    Spawns = ").Append(SpawnsCode(f[7]));
                if (f[8].Length > 0) b.Append(", Chests = ").Append(ChestsCode(f[8]));
                sets.Add(b.Append(" }").ToString());
            }
            return "new[] {\n                    " + string.Join(",\n                    ", sets) + " }";
        }

        /// One `new CellLayout { ... }` entry from a CellLayoutEdits.txt line's fields (an old line's tier comes in as a set of that tier).
        public static string CellEntry(string[] f)
        {
            if (Field(f, 10).Length > 0 && Field(f, 10) != "0")
                f = CellLayoutEdits.Line(CellLayoutEdits.FromLine(f, 0)).Split('\t');
            var more = new StringBuilder();
            if (Field(f, 5).Length > 0)
                more.Append(",\n                SetTraps = ").Append(SetTraps(f[5]));
            if (Field(f, 6).Length > 0)
            {
                var calls = new List<string>();
                foreach (var v in Items(f[6]))
                    calls.Add(Call(v.Length == 3 ? "C" : "W", v));
                more.Append(",\n                Pits = ").Append(NewArray(calls));
            }
            if (Field(f, 8).Length > 0)
                more.Append(",\n                Spawns = ").Append(SpawnsCode(f[8]));
            if (Field(f, 9).Length > 0)
                more.Append(",\n                Chests = ").Append(ChestsCode(f[9]));
            if (Field(f, 11) == "1")
                more.Append(",\n                Made = true");
            if (Field(f, 12).Length > 0 && Field(f, 12) != "0")
                more.Append(",\n                Seams = ").Append(f[12]);
            if (Field(f, 13).Length > 0)
            {
                var calls = new List<string>();
                foreach (var v in Items(f[13]))
                    calls.Add(Call("Shift", v));
                more.Append(",\n                Shifters = ").Append(NewArray(calls));
            }
            if (Field(f, 14).Length > 0)
            {
                var calls = new List<string>();
                foreach (var v in Items(f[14]))
                    calls.Add(Call("Floor", v));
                more.Append(",\n                Floors = ").Append(NewArray(calls));
            }
            if (Field(f, 15).Length > 0)
                more.Append(",\n                Sets = ").Append(SetsCode(f[15]));
            if (Field(f, 16).Length > 0)
                more.Append(",\n                Node = new[] { ").Append(f[16].Replace(",", ", ")).Append(" }");
            if (Field(f, 17).Length > 0)
            {
                var calls = new List<string>();
                foreach (var v in Items(f[17]))
                    calls.Add(Call("W", v));
                more.Append(",\n                LowWalls = ").Append(NewArray(calls));
            }
            return "new CellLayout { Name = \"" + f[0] + "\",\n"
                + "                Walls = " + Points(f[1], "W") + more + " }";  // (f[2..4], the retired slots, are left out)
        }

        /// The Cell Editor's COPY CODE (owner Dec 3): the layout as the exact entry SAVE writes into CellLayouts.cs's `All` (the same
        /// `CellEntry`), with a line saying what it is, so it can be pasted to Claude and put in the code verbatim.
        public static string CopyText(CellLayout l) =>
            "// Cell layout \"" + l.Name + "\" from the Cell Editor: an entry of CellLayouts.All (replace the one of that name, or add it last)\n"
            + CellEntry(CellLayoutEdits.Line(l).Split('\t')) + ",\n";

        /// The ROOMS tab's COPY CODE (Docs/RoomTiers.md step 4): a room as its exact line in RoomDesigns.Generated.cs's `Data` (replacing the
        /// one of its name), then every cell it uses as `CopyText` gives it (its tier variants are sets on those cells), in `cells` (the
        /// editor's working copies, else the pile's), so it can be pasted to Claude and put in the code verbatim.
        public static string RoomCopyText(RoomDesign d, Func<int, CellLayout> cells = null)
        {
            var b = new StringBuilder();
            b.Append("// Room \"").Append(d.Name).Append("\" from the Cell Editor's ROOMS tab: its line in RoomDesigns.Generated.cs's Data (replace the one of that name, or add it), then its cells\n");
            b.Append("// room: ").Append(RoomDesigns.Escaped(RoomDesigns.Line(d))).Append("\n");
            foreach (string cell in RoomDesigns.CellsOf(d))
            {
                int at = CellLayouts.IndexOf(cell);
                if (at < 0) continue;
                var l = cells?.Invoke(at) ?? CellLayouts.All[at];
                b.Append(CopyText(CellSets.Canonical(l)));
            }
            return b.ToString();
        }

        /// The Grid Core editor's COPY CODE (owner Dec 3): the plan as its exact entry in CoreLayouts.cs's `All` (its `Pieces` the way SAVE
        /// folds them, `Cores`), so it can be pasted to Claude and put in the code verbatim.
        public static string CoreCopyText(CoreLayout l, int[][] pieces)
        {
            var calls = new List<string>();
            foreach (var p in pieces)
                calls.Add("P(" + string.Join(", ", Array.ConvertAll(p, v => v.ToString(CultureInfo.InvariantCulture))) + ")");
            return "// Core plan \"" + l.Name + "\" from the Grid Core editor: an entry of CoreLayouts.All (replace the one of that name, or add it last)\n"
                + CoreEntry(l.Name, l.Blurb, calls) + ",\n";
        }

        /// A `new CoreLayout { ... }` entry of CoreLayouts.cs's `All` (its Id is its place in the list).
        static string CoreEntry(string name, string blurb, List<string> calls) =>
            "            new CoreLayout { Name = \"" + name.Replace("\\", "\\\\").Replace("\"", "\\\"") + "\", Blurb = \"" + (blurb ?? "").Replace("\\", "\\\\").Replace("\"", "\\\"") + "\",\n"
            + "                Pieces = " + (calls.Count == 0 ? "new int[0][]" : NewArray(calls)) + " }";

        /// A new plan's entry put last in CoreLayouts.cs's `all`; false if the list isn't found.
        static bool AppendCore(ref string code, string entry)
        {
            int at = code.IndexOf("CoreLayout[] all =", StringComparison.Ordinal);
            int open = at < 0 ? -1 : code.IndexOf('{', at);
            int end = open < 0 ? -1 : BlockEnd(code, open);
            if (end < 0)
                return false;
            int close = end - 1;  // (the list's closing brace)
            int before = code.LastIndexOf('}', close - 1);  // (the last entry's end)
            if (before < open)  // (an empty list: the first entry)
            {
                int lineStart = code.LastIndexOf('\n', close - 1) + 1;
                code = code.Substring(0, open + 1) + "\n" + entry.TrimEnd() + ",\n" + code.Substring(lineStart);
                return true;
            }
            int after = before + 1;
            if (after < code.Length && code[after] == ',') after++;
            code = code.Substring(0, before + 1) + ",\n" + entry.TrimEnd() + "," + code.Substring(after);
            return true;
        }

        /// Just past the `}` that closes the `{` at `open` (an entry ends there whatever its last field is).
        /// Braces in a `//` comment, a `/* */` comment, a string or a char literal don't count.
        static int BlockEnd(string code, int open)
        {
            int depth = 0;
            for (int i = open; i < code.Length; i++)
            {
                char c = code[i];
                if (c == '/' && i + 1 < code.Length && code[i + 1] == '/')
                {
                    int nl = code.IndexOf('\n', i);
                    if (nl < 0)
                        return -1;
                    i = nl;
                }
                else if (c == '/' && i + 1 < code.Length && code[i + 1] == '*')
                {
                    int close = code.IndexOf("*/", i + 2, StringComparison.Ordinal);
                    if (close < 0)
                        return -1;
                    i = close + 1;
                }
                else if (c == '"' || c == '\'')
                {
                    int j = i + 1;
                    while (j < code.Length && code[j] != c && code[j] != '\n')
                        j += code[j] == '\\' ? 2 : 1;
                    if (j >= code.Length || code[j] != c)
                        return -1;
                    i = j;
                }
                else if (c == '{')
                    depth++;
                else if (c == '}' && --depth == 0)
                    return i + 1;
            }
            return -1;
        }

        /// The `// ...` comment ending each field's line of an entry, by field name (a hand note such as "flush with the door").
        static Dictionary<string, string> FieldComments(string entry)
        {
            var map = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (var ln in entry.Split('\n'))
            {
                var m = Regex.Match(ln, @"^\s*(?:new CellLayout \{ )?(\w+) = .*?,(\s*//.*)$");
                if (m.Success)
                    map[m.Groups[1].Value] = m.Groups[2].Value;
            }
            return map;
        }

        /// `entry` with the comments put back after their fields' lines (only lines that end with a comma: the last field's
        /// line ends the entry, and its comment stays outside it in the code).
        static string WithComments(string entry, Dictionary<string, string> comments)
        {
            if (comments.Count == 0)
                return entry;
            var lines = entry.Split('\n');
            for (int i = 0; i < lines.Length; i++)
            {
                var m = Regex.Match(lines[i], @"^\s*(?:new CellLayout \{ )?(\w+) = ");
                string note;
                if (m.Success && lines[i].EndsWith(",", StringComparison.Ordinal) && comments.TryGetValue(m.Groups[1].Value, out note))
                    lines[i] += note;
            }
            return string.Join("\n", lines);
        }

        /// Cell layout lines into CellLayouts.cs's text.
        public static string Cells(string code, string edits, out string rest, List<string> folded)
        {
            var keep = new StringBuilder();
            foreach (var line in Lines(edits))
            {
                var f = line.Split('\t');
                int at = f.Length >= 5 && f.Length <= 16 ? code.IndexOf("new CellLayout { Name = \"" + f[0] + "\",", StringComparison.Ordinal) : -1;
                int end = at < 0 ? -1 : BlockEnd(code, at + "new CellLayout ".Length);
                if (end >= 0 && code.IndexOf("new CellLayout", at + 1, end - at - 1, StringComparison.Ordinal) >= 0)
                    end = -1;  // (the entry's end ran into the next one: leave the code alone)
                if (end < 0 && at < 0 && Field(f, 11) == "1" && f.Length <= 16 && AppendCell(ref code, f))
                {
                    folded.Add(f[0]);  // (one of your cells: a new entry at the end of `All`)
                    continue;
                }
                if (end < 0)
                {
                    keep.Append(line).Append('\n');
                    continue;
                }
                string entry;
                try { entry = WithComments(CellEntry(f), FieldComments(code.Substring(at, end - at))); }
                catch (FormatException) { keep.Append(line).Append('\n'); continue; }
                code = code.Substring(0, at) + entry + code.Substring(end);
                folded.Add(f[0]);
            }
            rest = keep.ToString();
            return code;
        }

        /// A new `new CellLayout { ... }` entry put last in CellLayouts.cs's `All`; false if `All` isn't found.
        static bool AppendCell(ref string code, string[] f)
        {
            int all = code.IndexOf("CellLayout[] All =", StringComparison.Ordinal);
            int open = all < 0 ? -1 : code.IndexOf('{', all);
            int end = open < 0 ? -1 : BlockEnd(code, open);
            if (end < 0)
                return false;
            string entry;
            try { entry = CellEntry(f); }
            catch (FormatException) { return false; }
            int close = end - 1;  // (the array's closing brace)
            int lineStart = code.LastIndexOf('\n', close - 1) + 1;  // (its line: "        };")
            int before = code.LastIndexOf('}', lineStart);  // (the last entry's end)
            if (before < open)  // (an empty list: the first entry)
            {
                code = code.Substring(0, open + 1) + "\n            " + entry + "," + code.Substring(open + 1);
                return true;
            }
            int after = before + 1;
            if (after < code.Length && code[after] == ',') after++;
            code = code.Substring(0, before + 1) + ",\n            " + entry + "," + code.Substring(after);
            return true;
        }

        /// Hub plan lines into HubLayouts.Generated.cs's `Data` (one line per plan, in name order).
        public static string Hubs(string code, string edits, out string rest, List<string> folded)
        {
            rest = "";
            var m = Regex.Match(code, "Data = \"(.*)\";");
            if (!m.Success)
            {
                rest = edits;
                return code;
            }
            var g = m.Groups[1];
            string old = g.Value.Replace("\\t", "\t").Replace("\\n", "\n");
            var lines = new SortedDictionary<string, string>(StringComparer.Ordinal);
            foreach (var ln in old.Split('\n'))
                if (ln.Length > 0)
                    lines[ln.Split('\t')[0]] = ln;
            var keep = new StringBuilder();
            foreach (var ln in Lines(edits))
                if (ln.Split('\t').Length == 4 || ln.Split('\t').Length == 5)  // (five: with shifting walls)
                {
                    lines[ln.Split('\t')[0]] = ln;
                    folded.Add(ln.Split('\t')[0]);
                }
                else
                    keep.Append(ln).Append('\n');  // (a line it can't read stays in the edits file)
            rest = keep.ToString();
            var data = new StringBuilder();
            foreach (var ln in lines.Values)
                data.Append(ln).Append('\n');
            string esc = data.ToString().Replace("\t", "\\t").Replace("\n", "\\n");
            return code.Substring(0, g.Index) + esc + code.Substring(g.Index + g.Length);
        }

        /// Hand-made rooms (RoomDesigns.txt, the whole set: `RoomDesigns.Text`) into RoomDesigns.Generated.cs's `Data`, replacing it.
        public static string Rooms(string code, string edits, out string rest, List<string> folded)
        {
            rest = "";
            var m = Regex.Match(code, "Data = \"((?:[^\"\\\\]|\\\\.)*)\";");
            if (!m.Success)
            {
                rest = edits;
                return code;
            }
            var text = new StringBuilder();
            foreach (var ln in Lines(edits))
            {
                text.Append(ln).Append('\n');
                var f = ln.Split('\t');
                if (f[0] == "room" && f.Length > 1)
                    folded.Add(f[1]);
            }
            var g = m.Groups[1];
            return code.Substring(0, g.Index) + RoomDesigns.Escaped(text.ToString()) + code.Substring(g.Index + g.Length);
        }

        /// Core plan lines into CoreLayouts.cs's text (each replaces that plan's `Pieces`; a file from before Dec 2 holds quarters
        /// or halves, unfolded into whole rooms here; one from before the 2 x 2 core has its pieces moved to the middle, `CoreLayouts.Lift`).
        public static string Cores(string code, string edits, out string rest, List<string> folded)
        {
            bool whole = edits.Contains(CoreLayoutEdits.Whole), square = edits.Contains(CoreLayoutEdits.Square);
            var keep = new StringBuilder();
            foreach (var line in Lines(edits))
            {
                var f = line.Split('\t');
                int from = -1, to = -1;
                bool found = f.Length == 2 && PiecesSpan(code, f[0], out from, out to);
                if (!found && f.Length == 2 && whole && f[0].Trim().Length > 0 && code.IndexOf("Name = \"" + f[0] + "\",", StringComparison.Ordinal) < 0)
                {
                    var made = CorePieces(f[1]);  // (a plan of yours: a new entry at the end of `all`)
                    if (made != null && AppendCore(ref code, CoreEntry(f[0], "", CoreCalls(made, square))))
                    {
                        folded.Add(f[0]);
                        continue;
                    }
                }
                if (!found)
                {
                    keep.Append(line).Append('\n');
                    continue;
                }
                var parsed = CorePieces(f[1]);
                if (parsed == null)
                {
                    keep.Append(line).Append('\n');
                    continue;
                }
                var calls = CoreCalls(whole ? parsed : CoreLayouts.Unfold(f[0], parsed), square);  // (a file from before Dec 2: the quarter or half, unfolded into the whole room)
                string pieces = calls.Count == 0 ? "new int[0][]" : NewArray(calls);  // (`new[] { }` has no type to infer: it wouldn't compile)
                code = code.Substring(0, from) + pieces + " " + code.Substring(to);
                folded.Add(f[0]);
            }
            rest = keep.ToString();
            return code;
        }

        /// A core plan line's pieces, or null when one isn't numbers.
        static int[][] CorePieces(string text)
        {
            var parsed = new List<int[]>();
            foreach (var p in text.Split(';'))
                if (p.Length > 0)
                {
                    var nums = p.Split(',');
                    if (!Array.TrueForAll(nums, v => int.TryParse(v.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out _)))
                        return null;
                    parsed.Add(Array.ConvertAll(nums, v => int.Parse(v.Trim(), CultureInfo.InvariantCulture)));
                }
            return parsed.ToArray();
        }

        /// The pieces as code (`P(...)` calls), moved to the middle of today's core unless they were drawn for it.
        static List<string> CoreCalls(int[][] pieces, bool square)
        {
            var calls = new List<string>();
            foreach (var p in pieces)
                calls.Add("P(" + string.Join(", ", Array.ConvertAll(square ? p : CoreLayouts.Lift(p), v => v.ToString(CultureInfo.InvariantCulture))) + ")");
            return calls;
        }

        /// Boss arena lines (BossArenaEdits.txt) into BossArenas.cs's text: each replaces that arena's margins and `Pieces`.
        public static string Arenas(string code, string edits, out string rest, List<string> folded)
        {
            var keep = new StringBuilder();
            var margins = new Regex(@"Left = -?\d+, Right = -?\d+, Top = -?\d+, Bottom = -?\d+");
            foreach (var line in Lines(edits))
            {
                var f = line.Split('\t');
                var m = f.Length == 3 ? f[1].Split(',') : new string[0];
                bool ok = m.Length == 4 && Array.TrueForAll(m, v => int.TryParse(v.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out _));
                var calls = new List<string>();
                if (ok)
                    foreach (var p in f[2].Split(';'))
                        if (p.Length > 0)
                        {
                            var nums = p.Split(',');
                            ok &= Array.TrueForAll(nums, v => int.TryParse(v.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out _));
                            calls.Add("P(" + string.Join(", ", Array.ConvertAll(nums, v => v.Trim())) + ")");
                        }
                int from = -1, to = -1;
                ok = ok && PiecesSpan(code, f[0], out from, out to);
                int at = ok ? code.IndexOf("Name = \"" + f[0] + "\",", StringComparison.Ordinal) : -1;
                Match mm = at >= 0 ? margins.Match(code, at) : null;
                if (!ok || mm == null || !mm.Success || mm.Index > from)
                {
                    keep.Append(line).Append('\n');
                    continue;
                }
                string pieces = calls.Count == 0 ? "new int[0][]" : NewArray(calls);
                code = code.Substring(0, from) + pieces + " " + code.Substring(to);
                code = code.Substring(0, mm.Index) + ArenaMargins(m) + code.Substring(mm.Index + mm.Length);  // (before the pieces: their place is unmoved)
                folded.Add(f[0]);
            }
            rest = keep.ToString();
            return code;
        }

        static string ArenaMargins(string[] m) => "Left = " + m[0].Trim() + ", Right = " + m[1].Trim() + ", Top = " + m[2].Trim() + ", Bottom = " + m[3].Trim();

        /// The BOSS ARENAS tab's COPY CODE: the arena as its exact entry in BossArenas.cs's `All` (as SAVE folds it), to paste to Claude.
        public static string ArenaCopyText(BossArena a)
        {
            var calls = new List<string>();
            foreach (var p in a.Pieces)
                calls.Add("P(" + string.Join(", ", Array.ConvertAll(p, v => v.ToString(CultureInfo.InvariantCulture))) + ")");
            return "// Boss arena \"" + a.Name + "\" from the Boss Arenas editor: an entry of BossArenas.All (replace the one of that name)\n"
                + "            new BossArena { Boss = EnemyType." + a.Boss + ", Name = \"" + a.Name + "\", " + ArenaMargins(BossArenaEdits.Margins(a).Split(',')) + ",\n"
                + "                Pieces = " + (calls.Count == 0 ? "new int[0][]" : NewArray(calls)) + " },\n";
        }

        /// Where core plan `name`'s Pieces value is in the code: from just after `Pieces = ` to the `}` closing the plan's entry.
        /// False unless it is found inside that plan's own `{ ... }` and is its last field.
        static bool PiecesSpan(string code, string name, out int from, out int to)
        {
            from = to = -1;
            int at = code.IndexOf("Name = \"" + name + "\",", StringComparison.Ordinal);
            if (at < 0 || code.IndexOf("Name = \"" + name + "\",", at + 1, StringComparison.Ordinal) >= 0)
                return false;  // (missing, or twice: don't guess)
            int open = code.LastIndexOf('{', at);
            int end = open < 0 ? -1 : BlockEnd(code, open);
            if (end < 0)
                return false;
            int p = code.IndexOf("Pieces = ", at, end - at, StringComparison.Ordinal);
            if (p < 0)
                return false;
            from = p + "Pieces = ".Length;
            to = end - 1;  // (the entry's closing brace)
            string value = code.Substring(from, to - from);
            if (Regex.IsMatch(value, @"[,{]\s*\w+ = "))
                return false;  // (another field after it: not ours to replace)
            return true;
        }

        /// Fold one edits text into one code file under `root` (the Unity project folder); the edits file `editsPath` keeps the
        /// lines that didn't fold (deleted when none is left). Returns the names folded.
        public delegate string Folder(string code, string edits, out string rest, List<string> folded);

        public static List<string> Write(string root, string codeFile, string editsText, string editsPath, Folder fold)
        {
            var folded = new List<string>();
            string path = Path.Combine(root, codeFile);
            string code = File.ReadAllText(path);
            bool crlf = code.Contains("\r\n");  // (a Windows checkout: fold on \n, write back as it was)
            string lf = code.Replace("\r\n", "\n");
            string rest;
            string next = fold(lf, editsText, out rest, folded);
            if (next != lf)
                SaveStore.SafeWrite(path, crlf ? next.Replace("\n", "\r\n") : next);  // (a temp file swapped in: a crash or a full disk can't leave half a .cs file)
            if (rest.Length > 0)
                SaveStore.SafeWrite(editsPath, rest);
            else if (File.Exists(editsPath))
                File.Delete(editsPath);
            return folded;
        }
    }
}
