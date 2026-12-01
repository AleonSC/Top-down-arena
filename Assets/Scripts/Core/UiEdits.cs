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
    }
}
