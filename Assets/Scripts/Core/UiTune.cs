using System;
using System.Collections.Generic;
using System.Globalization;

namespace Arena
{
    /// A part's box as the UI Editor stores it: x, y from its parent's origin (the window or the screen), and its size.
    public struct UiBox
    {
        public float X, Y, W, H;
        public UiBox(float x, float y, float w, float h) { X = x; Y = y; W = w; H = h; }
        public override string ToString() => UiTune.Num(X) + "," + UiTune.Num(Y) + "," + UiTune.Num(W) + "," + UiTune.Num(H);
    }

    /// The UI Editor's tunables (Docs/UiEditor.md): every screen's hard-coded sizes, switches and words read through here by key
    /// (`<screen>.<part>.<prop>`, e.g. "wc.width"). The default lives in the code at the call; an edit (UiEdits.txt, or the
    /// editor live) overrides it. The first read registers the key, so the editor can list a screen's tunables. Unknown or stale
    /// keys in the file are kept but never matter. Plain C# so the tests can read it.
    public static class UiTune
    {
        public enum Kind { Num, Flag, Text, Box }

        /// A known tunable: its kind, default and range, as the code first read it.
        public sealed class Def
        {
            public string Key;
            public Kind Kind;
            public float Num, Min, Max;
            public string Text;
            public UiBox Box;
        }

        static readonly Dictionary<string, Def> defs = new Dictionary<string, Def>();
        static readonly List<Def> order = new List<Def>();          // the order first read (the editor lists them so)
        static readonly Dictionary<string, float> nums = new Dictionary<string, float>();
        static readonly Dictionary<string, string> texts = new Dictionary<string, string>();
        static readonly Dictionary<string, UiBox> boxes = new Dictionary<string, UiBox>();

        /// Goes up on every change (caches built from tunables compare it).
        public static int Version { get; private set; }

        static Def Reg(string key, Kind kind)
        {
            Def d;
            if (defs.TryGetValue(key, out d))
                return d;
            d = new Def { Key = key, Kind = kind };
            defs[key] = d;
            order.Add(d);
            return d;
        }

        /// A number: the edit, or `def`; the editor keeps it within min..max.
        public static float F(string key, float def, float min = -2000f, float max = 4000f)
        {
            float v;
            if (nums.TryGetValue(key, out v))
                return v;
            if (!defs.ContainsKey(key))
            {
                var d = Reg(key, Kind.Num);
                d.Num = def;
                d.Min = min;
                d.Max = max;
            }
            return def;
        }

        /// A whole number (sizes of text, counts).
        public static int I(string key, int def, int min = 0, int max = 200) => (int)Math.Round(F(key, def, min, max));

        /// A switch (a section shown or not).
        public static bool B(string key, bool def = true)
        {
            float v;
            if (nums.TryGetValue(key, out v))
                return v > 0.5f;
            if (!defs.ContainsKey(key))
            {
                var d = Reg(key, Kind.Flag);
                d.Num = def ? 1f : 0f;
                d.Min = 0f;
                d.Max = 1f;
            }
            return def;
        }

        /// Words on a screen (a caption, a key's text) or an order list ("results,build,next").
        public static string S(string key, string def)
        {
            string v;
            if (texts.TryGetValue(key, out v))
                return v;
            if (!defs.ContainsKey(key))
                Reg(key, Kind.Text).Text = def;
            return def;
        }

        /// A part's box (from its parent's origin).
        public static UiBox Box(string key, UiBox def)
        {
            UiBox v;
            if (boxes.TryGetValue(key, out v))
                return v;
            if (!defs.ContainsKey(key))
                Reg(key, Kind.Box).Box = def;
            return def;
        }

        public static Def Get(string key)
        {
            Def d;
            return defs.TryGetValue(key, out d) ? d : null;
        }

        /// Every tunable read so far whose key starts with `prefix` ("wc."), in the order the code first read them.
        public static List<Def> Of(string prefix)
        {
            var l = new List<Def>();
            foreach (var d in order)
                if (d.Key.StartsWith(prefix, StringComparison.Ordinal))
                    l.Add(d);
            return l;
        }

        public static bool IsEdited(string key) => nums.ContainsKey(key) || texts.ContainsKey(key) || boxes.ContainsKey(key);

        public static void SetNum(string key, float v)
        {
            var d = Get(key);
            if (d != null && d.Kind == Kind.Num)
                v = Math.Max(d.Min, Math.Min(d.Max, v));
            nums[key] = v;
            Version++;
        }

        public static void SetFlag(string key, bool v)
        {
            nums[key] = v ? 1f : 0f;
            Version++;
        }

        public static void SetText(string key, string v)
        {
            texts[key] = v ?? "";
            Version++;
        }

        public static void SetBox(string key, UiBox b)
        {
            boxes[key] = b;
            Version++;
        }

        /// Back to the code's default.
        public static void Reset(string key)
        {
            nums.Remove(key);
            texts.Remove(key);
            boxes.Remove(key);
            Version++;
        }

        /// Every edit whose key starts with `prefix` back to the default ("" for all).
        public static void ResetAll(string prefix = "")
        {
            foreach (var k in new List<string>(nums.Keys)) if (k.StartsWith(prefix, StringComparison.Ordinal)) nums.Remove(k);
            foreach (var k in new List<string>(texts.Keys)) if (k.StartsWith(prefix, StringComparison.Ordinal)) texts.Remove(k);
            foreach (var k in new List<string>(boxes.Keys)) if (k.StartsWith(prefix, StringComparison.Ordinal)) boxes.Remove(k);
            Version++;
        }

        /// How many edits there are (the file's T lines).
        public static int EditCount => nums.Count + texts.Count + boxes.Count;

        // --- The file's lines ----------------------------------------------------------------------------------------

        public static string Num(float v) => Math.Round(v, 2).ToString("0.##", CultureInfo.InvariantCulture);

        static float Parse(string s) => float.Parse(s, NumberStyles.Float, CultureInfo.InvariantCulture);

        /// Every edit as file lines, sorted by key: "N\tkey\t12", "S\tkey\ttext", "R\tkey\tx,y,w,h".
        public static List<string> Lines()
        {
            var l = new List<string>();
            foreach (var kv in nums) l.Add("N\t" + kv.Key + "\t" + Num(kv.Value));
            foreach (var kv in texts) l.Add("S\t" + kv.Key + "\t" + UiDoc.Esc(kv.Value));
            foreach (var kv in boxes) l.Add("R\t" + kv.Key + "\t" + kv.Value);
            l.Sort((a, b) => string.CompareOrdinal(a.Substring(2), b.Substring(2)));
            return l;
        }

        /// One file line back into an edit; false when it isn't one of ours (a bad line is skipped, never an error).
        public static bool ReadLine(string line)
        {
            var p = line.Split('\t');
            if (p.Length < 3 || p[1].Length == 0)
                return false;
            try
            {
                if (p[0] == "N")
                    nums[p[1]] = Parse(p[2]);
                else if (p[0] == "S")
                    texts[p[1]] = UiDoc.Unesc(p[2]);
                else if (p[0] == "R")
                {
                    var b = p[2].Split(',');
                    if (b.Length != 4)
                        return false;
                    boxes[p[1]] = new UiBox(Parse(b[0]), Parse(b[1]), Parse(b[2]), Parse(b[3]));
                }
                else
                    return false;
            }
            catch (FormatException)
            {
                return false;
            }
            Version++;
            return true;
        }

        /// A copy of every edit (the editor's undo), and putting one back.
        public sealed class Snap
        {
            internal Dictionary<string, float> N;
            internal Dictionary<string, string> S;
            internal Dictionary<string, UiBox> R;
        }

        public static Snap Take() => new Snap { N = new Dictionary<string, float>(nums), S = new Dictionary<string, string>(texts), R = new Dictionary<string, UiBox>(boxes) };

        public static void Restore(Snap s)
        {
            nums.Clear(); foreach (var kv in s.N) nums[kv.Key] = kv.Value;
            texts.Clear(); foreach (var kv in s.S) texts[kv.Key] = kv.Value;
            boxes.Clear(); foreach (var kv in s.R) boxes[kv.Key] = kv.Value;
            Version++;
        }

        /// Same edits?
        public static bool Same(Snap a, Snap b)
        {
            if (a.N.Count != b.N.Count || a.S.Count != b.S.Count || a.R.Count != b.R.Count)
                return false;
            foreach (var kv in a.N) { float v; if (!b.N.TryGetValue(kv.Key, out v) || v != kv.Value) return false; }
            foreach (var kv in a.S) { string v; if (!b.S.TryGetValue(kv.Key, out v) || v != kv.Value) return false; }
            foreach (var kv in a.R) { UiBox v; if (!b.R.TryGetValue(kv.Key, out v) || v.ToString() != kv.Value.ToString()) return false; }
            return true;
        }
    }
}
