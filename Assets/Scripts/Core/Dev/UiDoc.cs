using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace Arena
{
    /// What a UI element you build in the UI Editor is (Docs/UiEditor.md step 2). Saved by name, so new kinds go anywhere.
    public enum UiElKind { Box, Panel, Header, Text, Key, Switch, Dropdown, Field, Bar, Tag, Divider }

    /// One UI element you built: on a screen (`Screen`, the tunables' prefix: "wc", "hud", ...), placed from an anchor (a part's
    /// box like "wc.box", so it moves with the window, or "" for the screen's top left), with its words (live values in braces,
    /// `UiTokens`), its look, an action (`UiActions`) and a rule for when it shows (`UiShow`).
    public sealed class UiEl
    {
        public int Id;
        public string Screen = "wc";
        public UiElKind Kind = UiElKind.Text;
        public string Anchor = "";
        public float X, Y, W = 160f, H = 30f;
        public string Text = "";
        public int Size = 14;
        public bool Bold = true;
        public int Align;                    // 0 left, 1 centre, 2 right
        public string Color = "Ink";         // a palette name (UiDoc.Colors)
        public float Alpha = 1f;
        public float Pad = 6f;
        public string Action = "";           // UiActions name ("" none)
        public string Show = "";             // UiShow rule ("" always)
        public string Choices = "";          // a dropdown's items, "a|b|c"
        public string Value = "";            // a bar's fill (a 0..1 token, "{countdown%}"), a switch's state ("{autoready}")
        public bool Hidden, Locked;
        public int Group;                    // elements with the same group (not 0) move together

        public UiEl Clone()
        {
            var c = (UiEl)MemberwiseClone();
            return c;
        }
    }

    /// The elements you built, every screen's, in draw order (later on top), and their file lines.
    public static class UiDoc
    {
        public static readonly List<UiEl> All = new List<UiEl>();

        /// The palette an element's colour picks from (CrtStyle's names; drawn by the Game side).
        public static readonly string[] Colors = { "Ink", "Dim", "Head", "Body", "Desc", "Gold", "Danger", "Good", "White", "Bg" };

        public static int Version { get; private set; }
        public static void Touch() => Version++;

        public static int NextId()
        {
            int m = 0;
            foreach (var e in All)
                m = Math.Max(m, e.Id);
            return m + 1;
        }

        public static UiEl Find(int id)
        {
            foreach (var e in All)
                if (e.Id == id)
                    return e;
            return null;
        }

        /// A screen's elements, in draw order.
        public static List<UiEl> For(string screen)
        {
            var l = new List<UiEl>();
            foreach (var e in All)
                if (e.Screen == screen)
                    l.Add(e);
            return l;
        }

        public static UiEl Add(UiEl e)
        {
            if (e.Id <= 0 || Find(e.Id) != null)
                e.Id = NextId();
            All.Add(e);
            Version++;
            return e;
        }

        public static void Remove(UiEl e)
        {
            All.Remove(e);
            Version++;
        }

        /// Up or down one in the draw order among its screen's elements.
        public static void Move(UiEl e, int dir)
        {
            int i = All.IndexOf(e);
            int j = i;
            do j += dir; while (j >= 0 && j < All.Count && All[j].Screen != e.Screen);
            if (i < 0 || j < 0 || j >= All.Count)
                return;
            All[i] = All[j];
            All[j] = e;
            Version++;
        }

        public static List<UiEl> Copy()
        {
            var l = new List<UiEl>();
            foreach (var e in All)
                l.Add(e.Clone());
            return l;
        }

        public static void Restore(List<UiEl> l)
        {
            All.Clear();
            foreach (var e in l)
                All.Add(e.Clone());
            Version++;
        }

        // --- The file's lines ----------------------------------------------------------------------------------------

        public static string Esc(string s)
        {
            if (string.IsNullOrEmpty(s))
                return "";
            var b = new StringBuilder(s.Length + 4);
            foreach (char c in s)
            {
                if (c == '\\') b.Append("\\\\");
                else if (c == '\t') b.Append("\\t");
                else if (c == '\n') b.Append("\\n");
                else if (c == '\r') { }
                else b.Append(c);
            }
            return b.ToString();
        }

        public static string Unesc(string s)
        {
            if (string.IsNullOrEmpty(s) || s.IndexOf('\\') < 0)
                return s ?? "";
            var b = new StringBuilder(s.Length);
            for (int i = 0; i < s.Length; i++)
            {
                char c = s[i];
                if (c == '\\' && i + 1 < s.Length)
                {
                    char n = s[++i];
                    b.Append(n == 't' ? '\t' : n == 'n' ? '\n' : n);
                }
                else
                    b.Append(c);
            }
            return b.ToString();
        }

        static string N(float v) => UiTune.Num(v);

        /// An element as a file line: "E" then key=value fields, tab separated (only what differs from a new element).
        public static string Line(UiEl e)
        {
            var d = new UiEl();
            var b = new StringBuilder("E");
            Action<string, string> f = (k, v) => b.Append('\t').Append(k).Append('=').Append(Esc(v));
            f("id", e.Id.ToString(CultureInfo.InvariantCulture));
            f("screen", e.Screen);
            f("kind", e.Kind.ToString());
            if (e.Anchor != d.Anchor) f("anchor", e.Anchor);
            f("box", N(e.X) + "," + N(e.Y) + "," + N(e.W) + "," + N(e.H));
            if (e.Text != d.Text) f("text", e.Text);
            if (e.Size != d.Size) f("size", e.Size.ToString(CultureInfo.InvariantCulture));
            if (e.Bold != d.Bold) f("bold", e.Bold ? "1" : "0");
            if (e.Align != d.Align) f("align", e.Align.ToString(CultureInfo.InvariantCulture));
            if (e.Color != d.Color) f("color", e.Color);
            if (e.Alpha != d.Alpha) f("alpha", N(e.Alpha));
            if (e.Pad != d.Pad) f("pad", N(e.Pad));
            if (e.Action != d.Action) f("action", e.Action);
            if (e.Show != d.Show) f("show", e.Show);
            if (e.Choices != d.Choices) f("choices", e.Choices);
            if (e.Value != d.Value) f("value", e.Value);
            if (e.Hidden) f("hidden", "1");
            if (e.Locked) f("locked", "1");
            if (e.Group != 0) f("group", e.Group.ToString(CultureInfo.InvariantCulture));
            return b.ToString();
        }

        /// A file line back into an element (null when it isn't one; unknown fields are skipped).
        public static UiEl Parse(string line)
        {
            var p = line.Split('\t');
            if (p.Length < 2 || p[0] != "E")
                return null;
            var e = new UiEl();
            try
            {
                for (int i = 1; i < p.Length; i++)
                {
                    int eq = p[i].IndexOf('=');
                    if (eq <= 0)
                        continue;
                    string k = p[i].Substring(0, eq), v = Unesc(p[i].Substring(eq + 1));
                    var ci = CultureInfo.InvariantCulture;
                    switch (k)
                    {
                        case "id": e.Id = int.Parse(v, ci); break;
                        case "screen": e.Screen = v; break;
                        case "kind":
                            UiElKind kind;
                            if (!Enum.TryParse(v, out kind))
                                return null;
                            e.Kind = kind;
                            break;
                        case "anchor": e.Anchor = v; break;
                        case "box":
                            var b = v.Split(',');
                            if (b.Length == 4)
                            {
                                e.X = float.Parse(b[0], ci); e.Y = float.Parse(b[1], ci);
                                e.W = float.Parse(b[2], ci); e.H = float.Parse(b[3], ci);
                            }
                            break;
                        case "text": e.Text = v; break;
                        case "size": e.Size = int.Parse(v, ci); break;
                        case "bold": e.Bold = v == "1"; break;
                        case "align": e.Align = int.Parse(v, ci); break;
                        case "color": e.Color = v; break;
                        case "alpha": e.Alpha = float.Parse(v, ci); break;
                        case "pad": e.Pad = float.Parse(v, ci); break;
                        case "action": e.Action = v; break;
                        case "show": e.Show = v; break;
                        case "choices": e.Choices = v; break;
                        case "value": e.Value = v; break;
                        case "hidden": e.Hidden = v == "1"; break;
                        case "locked": e.Locked = v == "1"; break;
                        case "group": e.Group = int.Parse(v, ci); break;
                    }
                }
            }
            catch (FormatException)
            {
                return null;
            }
            return e;
        }
    }
}
