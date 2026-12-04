using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace Arena
{
    /// One hub floor plan's walls and crates as the Cell Editor's Hub tab edits them (the 1600 x 900 hub; not the edge wall).
    public sealed class HubLayoutData
    {
        public LayoutId Id;
        public float[][] Boxes;    // each: x, y, w, h (top-left)
        public float[][] Pillars;  // each: x, y, r (the middle)
        public float[][] Crates;   // each: x, y, heavy (1: a heavy crate)
        public int[][] Shifters = new int[0][];  // shifting walls (ShiftingWalls.cs): `CellLayout.Shifters` rows, in hub px
    }

    /// Hub floor plans (Layouts.cs) edited in the game, like `CellLayoutEdits`: an edit replaces a plan's walls and crates and lives in
    /// HubLayoutEdits.txt until the Cell Editor's SAVE in the Unity editor (`LayoutFold`) writes it into HubLayouts.Generated.cs (which `Layouts` reads as it builds). One line per
    /// layout: name, boxes (x,y,w,h), pillars (x,y,r), crates (x,y,heavy), tab separated, then (only with any) the shifting walls (each a
    /// `CellLayout.Shifters` row, comma separated); an old line of four fields has none.
    public static class HubLayoutEdits
    {
        public const string FileName = "HubLayoutEdits.txt";

        static Dictionary<string, HubLayoutData> committed;
        static Dictionary<LayoutId, HubLayoutData> original;

        public static IEnumerable<LayoutId> Ids()
        {
            foreach (var d in Layouts.Playable())
                yield return d.Id;
        }

        static float[][] Copy(float[][] a)
        {
            var c = new float[a.Length][];
            for (int i = 0; i < a.Length; i++)
                c[i] = (float[])a[i].Clone();
            return c;
        }

        static int[][] Copy(int[][] a)
        {
            var c = new int[a == null ? 0 : a.Length][];
            for (int i = 0; i < c.Length; i++)
                c[i] = (int[])a[i].Clone();
            return c;
        }

        public static HubLayoutData Clone(HubLayoutData d) => new HubLayoutData { Id = d.Id, Boxes = Copy(d.Boxes), Pillars = Copy(d.Pillars), Crates = Copy(d.Crates), Shifters = Copy(d.Shifters) };

        /// The plan as it is now.
        public static HubLayoutData Current(LayoutId id)
        {
            List<Solid> solids;
            List<LayoutCrate> crates;
            Layouts.PartsOf(Layouts.Get(id), out solids, out crates);
            var boxes = new List<float[]>();
            var pillars = new List<float[]>();
            foreach (var s in solids)
                if (s.Round)
                    pillars.Add(new[] { s.Pos.X, s.Pos.Y, s.R });
                else
                    boxes.Add(new[] { s.Pos.X - s.HW, s.Pos.Y - s.HH, s.HW * 2f, s.HH * 2f });
            var cr = new List<float[]>();
            foreach (var c in crates)
                cr.Add(new[] { c.Pos.X, c.Pos.Y, c.Heavy ? 1f : 0f });
            return new HubLayoutData { Id = id, Boxes = boxes.ToArray(), Pillars = pillars.ToArray(), Crates = cr.ToArray(), Shifters = Copy(Layouts.Get(id).Shifters) };
        }

        static void Snapshot()
        {
            if (original != null)
                return;
            original = new Dictionary<LayoutId, HubLayoutData>();
            foreach (var id in Ids())
                original[id] = Current(id);
        }

        /// The plan as the code has it (a plan added after the snapshot: as it was when first asked).
        static HubLayoutData Orig(LayoutId id)
        {
            Snapshot();
            if (!original.TryGetValue(id, out var o))
                original[id] = o = Current(id);
            return o;
        }

        /// The plan as the code has it (a copy).
        public static HubLayoutData Original(LayoutId id)
        {
            return Clone(Orig(id));
        }

        public static bool IsEdited(LayoutId id)
        {
            return Line(Current(id)) != Line(Orig(id));
        }

        public static void Set(LayoutId id, HubLayoutData d)
        {
            Orig(id);
            PartsOf(d, out var solids, out var crates);
            Layouts.Replace(id, solids, crates, Copy(d.Shifters));
        }

        static void PartsOf(HubLayoutData d, out List<Solid> solids, out List<LayoutCrate> crates)
        {
            solids = new List<Solid>();
            foreach (var b in d.Boxes)
                solids.Add(new Solid { Pos = new V2(b[0] + b[2] / 2f, b[1] + b[3] / 2f), HW = b[2] / 2f, HH = b[3] / 2f });
            foreach (var p in d.Pillars)
                solids.Add(new Solid { Round = true, Pos = new V2(p[0], p[1]), R = p[2] });
            crates = new List<LayoutCrate>();
            foreach (var c in d.Crates)
                crates.Add(new LayoutCrate { Pos = new V2(c[0], c[1]), Heavy = c[2] > 0.5f });
        }

        /// Adds a plan from a line of Retired/HubLayouts.txt (name, edge gates, spawn sides, hold point, blurb, then a line's boxes,
        /// pillars, crates): the six old Hunt hub plans, for tests and previews. Its id, or Open for a comment or a bad line.
        public static LayoutId AddRetired(string line)
        {
            var f = line.Split('\t');
            if (line.StartsWith("#") || f.Length < 8)
                return LayoutId.Open;
            var plans = ParseLines(f[0] + "\t" + string.Join("\t", f, 5, f.Length - 5));
            if (!plans.TryGetValue(f[0], out var d))
                return LayoutId.Open;
            PartsOf(d, out var solids, out var crates);
            var spawn = new bool[4];
            for (int i = 0; i < 4; i++)
                spawn[i] = f[2].Length <= i || f[2][i] != '0';
            var id = Layouts.Add(f[0], f[4], (EdgeGates)Enum.Parse(typeof(EdgeGates), f[1]), solids, crates, spawn);
            var def = Layouts.Get(id);
            if (d.Shifters.Length > 0)
                def.Shifters = Copy(d.Shifters);
            if (f[3].Length > 0)
            {
                var h = Array.ConvertAll(f[3].Split(','), v => float.Parse(v, System.Globalization.CultureInfo.InvariantCulture));
                def.HasHold = true;
                def.HoldPos = new V2(h[0], h[1]);
                def.HoldR = h[2];
            }
            return id;
        }

        /// SAVE wrote these plans into the code (LayoutFold): the code has them as they are now (a later revert is saved too).
        public static void Folded(IEnumerable<string> names)
        {
            Snapshot();
            var set = new HashSet<string>(names);
            foreach (var id in Ids())
                if (set.Contains(Layouts.Get(id).Name))
                    original[id] = Current(id);
        }

        public static void Revert(LayoutId id)
        {
            Set(id, Orig(id));
        }

        // --- The file ----------------------------------------------------------------

        static string F(float v) => Math.Round(v, 1).ToString("0.#", System.Globalization.CultureInfo.InvariantCulture);

        static string Join(float[][] a)
        {
            var parts = new List<string>();
            foreach (var r in a)
                parts.Add(string.Join(",", Array.ConvertAll(r, F)));
            return string.Join(";", parts);
        }

        public static string Line(HubLayoutData d) => Layouts.Get(d.Id).Name + "\t" + Join(d.Boxes) + "\t" + Join(d.Pillars) + "\t" + Join(d.Crates)
            + (d.Shifters != null && d.Shifters.Length > 0 ? "\t" + JoinRows(d.Shifters) : "");

        /// Shifting wall rows: each row's numbers comma separated, rows by ';'.
        public static string JoinRows(int[][] rows)
        {
            var parts = new List<string>();
            foreach (var r in rows)
                parts.Add(string.Join(",", Array.ConvertAll(r, v => v.ToString(System.Globalization.CultureInfo.InvariantCulture))));
            return string.Join(";", parts);
        }

        /// The rows back (a row that isn't a good shifting wall row is dropped).
        public static int[][] SplitRows(string s)
        {
            var list = new List<int[]>();
            if (s.Length == 0)
                return list.ToArray();
            foreach (var item in s.Split(';'))
            {
                var parts = item.Split(',');
                var v = new int[parts.Length];
                for (int i = 0; i < parts.Length; i++)
                    v[i] = int.Parse(parts[i].Trim(), System.Globalization.CultureInfo.InvariantCulture);
                if (ShiftingWalls.RowOk(v))
                    list.Add(v);
            }
            return list.ToArray();
        }

        static float[][] Split(string s, int n)
        {
            var list = new List<float[]>();
            if (s.Length == 0)
                return list.ToArray();
            foreach (var item in s.Split(';'))
            {
                var parts = item.Split(',');
                if (parts.Length != n)
                    throw new FormatException("expected " + n + " numbers in '" + item + "'");
                var v = new float[n];
                for (int i = 0; i < n; i++)
                    v[i] = float.Parse(parts[i].Trim(), System.Globalization.CultureInfo.InvariantCulture);
                list.Add(v);
            }
            return list.ToArray();
        }

        static Dictionary<string, HubLayoutData> ParseLines(string content)
        {
            var map = new Dictionary<string, HubLayoutData>();
            foreach (var raw in content.Split('\n'))
            {
                string line = raw.TrimEnd('\r');
                if (line.Length == 0 || line.StartsWith("#!"))
                    continue;
                var f = line.Split('\t');
                if (f.Length != 4 && f.Length != 5)
                    continue;  // (four: an old line, no shifting walls; five: with them)
                try
                {
                    map[f[0]] = new HubLayoutData { Boxes = Split(f[1], 4), Pillars = Split(f[2], 3), Crates = Split(f[3], 3), Shifters = f.Length > 4 ? SplitRows(f[4]) : new int[0][] };
                }
                catch (FormatException)
                {
                }
            }
            return map;
        }

        /// Layouts.cs, as it builds a plan: swap in the folded edit for this plan, if there is one (it only reads `HubLayoutsGenerated`, so it can run while `Layouts` starts up).
        internal static void Committed(string name, ref List<Solid> solids, ref List<LayoutCrate> crates, ref int[][] shifters)
        {
            if (HubLayoutsGenerated.Data.Length == 0)
                return;
            if (committed == null)
                committed = ParseLines(HubLayoutsGenerated.Data);
            HubLayoutData d;
            if (name == null || !committed.TryGetValue(name, out d))
                return;
            PartsOf(d, out solids, out crates);
            shifters = Copy(d.Shifters);
        }

        public static string Serialize()
        {
            Snapshot();
            var sb = new StringBuilder();
            sb.Append("#! Hub floor plans edited in the game (F1 > LABS > CELL EDITOR > HUB). One line per layout: name, boxes (x,y,w,h), pillars (x,y,r), crates (x,y,heavy), then any shifting walls (rows), tab separated.\n");
            sb.Append("#! SAVE in the Cell Editor (Unity editor, this file in the project folder) writes them into the code\n");
            foreach (var id in Ids())
                if (IsEdited(id))
                    sb.Append(Line(Current(id))).Append('\n');
            return sb.ToString();
        }

        public static int Parse(string content)
        {
            Snapshot();
            int n = 0;
            foreach (var kv in ParseLines(content))
                foreach (var id in Ids())
                    if (Layouts.Get(id).Name == kv.Key)
                    {
                        kv.Value.Id = id;
                        Set(id, kv.Value);
                        n++;
                    }
            return n;
        }

        public static int Load(string path) => File.Exists(path) ? Parse(File.ReadAllText(path)) : 0;

        public static void Save(string path) => File.WriteAllText(path, Serialize());
    }
}
