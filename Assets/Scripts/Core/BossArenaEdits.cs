using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace Arena
{
    /// The boss arenas (`BossArenas`) edited in the game with the Cell Editor's BOSS ARENAS tab (Game/BossArenaEditorUi.cs). An edit
    /// replaces an arena's margins and pieces and lives in BossArenaEdits.txt until the Cell Editor's SAVE in the Unity editor (`LayoutFold.Arenas`)
    /// writes it into BossArenas.cs. One line per arena, tab separated: name, the margins (left,right,top,bottom), then its pieces
    /// (CoreLayouts' kinds, comma separated, pieces separated by ;).
    public static class BossArenaEdits
    {
        public const string FileName = "BossArenaEdits.txt";

        static string[] original;  // each arena's line as the code has it

        static void Snapshot()
        {
            if (original != null)
                return;
            original = new string[BossArenas.All.Length];
            for (int i = 0; i < original.Length; i++)
                original[i] = Line("", BossArenas.All[i]);
        }

        public static string Margins(BossArena a) => a.Left + "," + a.Right + "," + a.Top + "," + a.Bottom;

        public static string Pieces(int[][] pieces)
        {
            var parts = new List<string>();
            foreach (var p in pieces)
                parts.Add(string.Join(",", Array.ConvertAll(p, v => v.ToString(System.Globalization.CultureInfo.InvariantCulture))));
            return string.Join(";", parts);
        }

        public static string Line(string name, BossArena a) => name + "\t" + Margins(a) + "\t" + Pieces(a.Pieces);

        /// The arena as the code has it (`All` before any edit), for the hash two builds compare (Session.IdsHash) and BACK TO CODE.
        public static string CodeLine(int index)
        {
            Snapshot();
            return original[index];
        }

        /// A copy of the arena (its margins and pieces), for the editor's work copy.
        public static BossArena CopyOf(BossArena a) => new BossArena { Boss = a.Boss, Name = a.Name, Left = a.Left, Right = a.Right, Top = a.Top, Bottom = a.Bottom, Pieces = CoreLayoutEdits.CopyOf(a.Pieces) };

        /// The arena as the code has it (a copy).
        public static BossArena Original(int index)
        {
            Snapshot();
            var a = CopyOf(BossArenas.All[index]);
            Read(a, original[index].Split('\t'));
            return a;
        }

        public static bool IsEdited(int index)
        {
            Snapshot();
            return Line("", BossArenas.All[index]) != original[index];
        }

        public static void Set(int index, BossArena from)
        {
            Snapshot();
            var a = BossArenas.All[index];
            a.Left = BossArenas.Margin(from.Left);
            a.Right = BossArenas.Margin(from.Right);
            a.Top = BossArenas.Margin(from.Top);
            a.Bottom = BossArenas.Margin(from.Bottom);
            a.Pieces = CoreLayoutEdits.CopyOf(from.Pieces);
        }

        /// SAVE wrote these arenas into the code (LayoutFold): the code has them as they are now.
        public static void Folded(IEnumerable<string> names)
        {
            Snapshot();
            foreach (var n in names)
            {
                int i = Array.FindIndex(BossArenas.All, a => a.Name == n);
                if (i >= 0)
                    original[i] = Line("", BossArenas.All[i]);
            }
        }

        public static void Revert(int index) => Set(index, Original(index));

        /// A line's margins and pieces into `a` (false: not a line of ours).
        static bool Read(BossArena a, string[] f)
        {
            if (f.Length != 3)
                return false;
            var m = f[1].Split(',');
            if (m.Length != 4)
                return false;
            var ci = System.Globalization.CultureInfo.InvariantCulture;
            var pieces = new List<int[]>();
            if (f[2].Length > 0)
                foreach (var item in f[2].Split(';'))
                {
                    var parts = item.Split(',');
                    var v = new int[parts.Length];
                    for (int i = 0; i < v.Length; i++)
                        v[i] = int.Parse(parts[i].Trim(), ci);
                    if (v.Length < 3)
                        throw new FormatException("too short");
                    if (CoreLayouts.Kept(v))  // (a retired sleeper or loot spot is dropped, Docs/CleanSlate.md)
                        pieces.Add(v);
                }
            a.Left = int.Parse(m[0].Trim(), ci);
            a.Right = int.Parse(m[1].Trim(), ci);
            a.Top = int.Parse(m[2].Trim(), ci);
            a.Bottom = int.Parse(m[3].Trim(), ci);
            a.Pieces = pieces.ToArray();
            return true;
        }

        // --- The file ----------------------------------------------------------------

        public static string Serialize()
        {
            Snapshot();
            var sb = new StringBuilder();
            sb.Append("#! Boss arenas edited in the game (F1 > LABS > CELL EDITOR > BOSS ARENAS). One line per arena, tab separated: name, margins (left,right,top,bottom px), pieces (CoreLayouts' kinds) separated by ;.\n");
            sb.Append("#! SAVE in the Cell Editor (Unity editor, this file in the project folder) writes them into the code\n");
            for (int i = 0; i < BossArenas.All.Length; i++)
                if (IsEdited(i))
                    sb.Append(Line(BossArenas.All[i].Name, BossArenas.All[i])).Append('\n');
            return sb.ToString();
        }

        public static int Parse(string content)
        {
            Snapshot();
            int n = 0;
            foreach (var raw in content.Split('\n'))
            {
                string line = raw.TrimEnd('\r');
                if (line.Length == 0 || line.StartsWith("#!"))
                    continue;
                var f = line.Split('\t');
                int index = f.Length == 3 ? Array.FindIndex(BossArenas.All, a => a.Name == f[0]) : -1;
                if (index < 0)
                    continue;
                try
                {
                    var a = CopyOf(BossArenas.All[index]);
                    if (Read(a, f))
                    {
                        Set(index, a);
                        n++;
                    }
                }
                catch (FormatException)
                {
                }
                catch (OverflowException)
                {
                }
            }
            return n;
        }

        public static int Load(string path) => File.Exists(path) ? Parse(File.ReadAllText(path)) : 0;

        public static void Save(string path) => File.WriteAllText(path, Serialize());
    }
}
