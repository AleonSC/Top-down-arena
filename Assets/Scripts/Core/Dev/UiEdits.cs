using System.Collections.Generic;
using System.IO;
using System.Text;

namespace Arena
{
    /// The UI Editor's saved edits (Docs/UiEditor.md): every tunable changed (`UiTune`) and every element built (`UiDoc`), one
    /// line each. SAVE writes them all to UiEdits.txt; `Tools/UiEdits/fold.py` bakes the file into UiEdits.Generated.cs (so every
    /// build ships them) and deletes it. At start the file wins when there is one (it always holds the whole set), else the baked lines.
    public static class UiEdits
    {
        public const string FileName = "UiEdits.txt";

        /// Clear everything and read these lines (unknown or bad lines are skipped). Returns how many were read.
        public static int Read(IEnumerable<string> lines)
        {
            UiTune.ResetAll();
            UiDoc.All.Clear();
            int n = 0;
            foreach (var raw in lines)
            {
                var line = raw.TrimEnd('\r');
                if (line.Length == 0 || line[0] == '#')
                    continue;
                if (line.StartsWith("E\t"))
                {
                    var e = UiDoc.Parse(line);
                    if (e != null)
                    {
                        UiDoc.Add(e);
                        n++;
                    }
                }
                else if (UiTune.ReadLine(line))
                    n++;
            }
            UiDoc.Touch();
            return n;
        }

        /// The baked edits (UiEdits.Generated.cs).
        public static int ReadBaked() => Read(UiEditsGenerated.Lines);

        /// Every edit as the file's lines (tunables sorted by key, then the elements in draw order).
        public static List<string> Lines()
        {
            var l = UiTune.Lines();
            foreach (var e in UiDoc.All)
                l.Add(UiDoc.Line(e));
            return l;
        }

        public static string Serialize()
        {
            var b = new StringBuilder("# UI Editor edits (F1 > LABS > UI EDITOR). Bake into the game: python3 Tools/UiEdits/fold.py\n");
            foreach (var line in Lines())
                b.Append(line).Append('\n');
            return b.ToString();
        }

        /// The file when there is one, else the baked edits.
        public static int Load(string path) => File.Exists(path) ? Read(File.ReadAllLines(path)) : ReadBaked();

        public static void Save(string path) => File.WriteAllText(path, Serialize());

        public const string GeneratedCode = "Assets/Scripts/Core/Dev/UiEdits.Generated.cs";

        /// UiEdits.Generated.cs's text for these file lines (blank and # lines left out), as Tools/UiEdits/fold.py writes it.
        public static string Render(string fileText)
        {
            var b = new StringBuilder("namespace Arena\n{\n    /// The UI Editor's edits baked into the game by Tools/UiEdits/fold.py from UiEdits.txt (one file line each; UiEdits.cs reads them).\n"
                + "    public static class UiEditsGenerated\n    {\n        public static readonly string[] Lines =\n        {\n");
            foreach (var raw in fileText.Split('\n'))
            {
                string l = raw.TrimEnd('\r');
                if (l.Length > 0 && l[0] != '#')
                    b.Append("            \"").Append(Escape(l)).Append("\",\n");
            }
            return b.Append("        };\n    }\n}\n").ToString();
        }

        /// A file line as the inside of a C# string literal: \\, " and tab escaped, and any other control or line-separator character
        /// (a pasted U+2028 would end the literal's line and break the build) as \uXXXX. Tools/UiEdits/fold.py does the same.
        static string Escape(string l)
        {
            var sb = new StringBuilder();
            foreach (char c in l)
                if (c == '\\') sb.Append("\\\\");
                else if (c == '"') sb.Append("\\\"");
                else if (c == '\t') sb.Append("\\t");
                else if (c < ' ' || (c >= '\u007f' && c <= '\u009f') || c == '\u2028' || c == '\u2029')
                    sb.Append("\\u").Append(((int)c).ToString("x4", System.Globalization.CultureInfo.InvariantCulture));
                else
                    sb.Append(c);
            return sb.ToString();
        }

        /// The Unity editor's SAVE: bake every edit into UiEdits.Generated.cs under `root` (the project folder), so a build has
        /// them, and delete the edits file at `path` (the baked lines are read when there is none).
        public static void Bake(string root, string path)
        {
            SaveStore.SafeWrite(Path.Combine(root, GeneratedCode), Render(Serialize()));  // (a temp file swapped in: never half a .cs file)
            if (File.Exists(path))
                File.Delete(path);
        }
    }
}
