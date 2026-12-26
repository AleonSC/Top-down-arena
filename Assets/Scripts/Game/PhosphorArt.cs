using System.Collections.Generic;
using UnityEngine;

namespace Arena
{
    /// The cards' pictures (upgrades, room cards, shop services) as a phosphor terminal shows them: glowing outlines in the card's colour, filled with
    /// scanlines. A picture is its parts' outlines, back to front (CardPictures.Generated.cs); what a later part covers is left
    /// out. Baked at the size it's shown, so the lines stay sharp at every resolution.
    public static class PhosphorArt
    {
        const float Grid = 24f;    // a picture's side, in cells
        const int Fine = 8;        // the covering is worked out this many times finer than the grid
        const int MostKept = 160;  // textures kept (a new window size makes them all again)

        struct Part
        {
            public char Kind;       // s: a shape, f: a mark inside one, l: a line, d: a dot (Tools/CardArt/lines.py)
            public float Glow;      // how brightly its scanlines fill it
            public float[][] Lines;  // x, y, x, y, ... in cells
        }

        /// A stretch of outline that shows (a dot: both ends the same).
        public struct Stroke
        {
            public float X0, Y0, X1, Y1;
            public bool Faint;  // a mark inside a shape
        }

        sealed class Picture
        {
            public Part[] Parts;
            public Stroke[] Strokes;
        }

        static readonly Dictionary<string, Picture> pictures = new Dictionary<string, Picture>();  // by card name; null: it has none
        static readonly Dictionary<Look, Texture2D> made = new Dictionary<Look, Texture2D>();

        /// What a texture was made of.
        struct Look : System.IEquatable<Look>
        {
            public string Name;
            public int Ink, W, H;
            public bool Screen;

            public bool Equals(Look o) => Ink == o.Ink && W == o.W && H == o.H && Screen == o.Screen && Name == o.Name;
            public override bool Equals(object o) => o is Look && Equals((Look)o);
            public override int GetHashCode() => (Name.GetHashCode() * 31 + Ink) * 31 + W * 4099 + H + (Screen ? 7 : 0);
        }

        /// A picture's key: the letters of the card's name in lower case ("Phase Shift": "phaseshift").
        static string Key(string name)
        {
            var sb = new System.Text.StringBuilder(name.Length);
            foreach (char ch in name)
                if (char.IsLetter(ch))
                    sb.Append(char.ToLowerInvariant(ch));
            return sb.ToString();
        }

        static Picture Of(string name)
        {
            Picture p;
            if (pictures.TryGetValue(name, out p))
                return p;
            string text;
            if (CardPictures.All.TryGetValue(Key(name), out text))
            {
                p = new Picture { Parts = Read(text) };
                p.Strokes = Showing(p.Parts);
            }
            pictures[name] = p;
            return p;
        }

        /// Whether a card or ability of this name has a picture.
        public static bool Has(string name) => Of(name) != null;

        /// A picture's lines, for drawing it in the world with GL, in cells (24 x 24, y down); null if it has none.
        public static Stroke[] StrokesOf(string name) => Of(name)?.Strokes;

        static Part[] Read(string text)
        {
            var parts = text.Split('|');
            var res = new Part[parts.Length];
            for (int i = 0; i < parts.Length; i++)
            {
                var lines = parts[i].Substring(2).Split(';');
                var p = new Part { Kind = parts[i][0], Glow = (parts[i][1] - '0') / 9f, Lines = new float[lines.Length][] };
                for (int k = 0; k < lines.Length; k++)
                {
                    var v = new float[lines[k].Length / 2];
                    for (int j = 0; j < v.Length; j++)
                        v[j] = ((lines[k][2 * j] - 'A') * 24 + lines[k][2 * j + 1] - 'a') / 20f;
                    p.Lines[k] = v;
                }
                res[i] = p;
            }
            return res;
        }

        /// The shape on top at each texel of a w x h picture (-1: none), its corner at x0, y0 and s texels to a cell.
        static int[] Tops(Part[] parts, int w, int h, float x0, float y0, float s)
        {
            var top = new int[w * h];
            for (int i = 0; i < top.Length; i++)
                top[i] = -1;
            var xs = new List<float>();
            for (int k = 0; k < parts.Length; k++)
                if (parts[k].Kind == 's' || parts[k].Kind == 'f')
                    for (int y = 0; y < h; y++)
                    {
                        float v = y0 + (y + 0.5f) / s;
                        xs.Clear();
                        foreach (var p in parts[k].Lines)
                            for (int i = 0; i + 3 < p.Length; i += 2)
                                if (p[i + 1] > v != p[i + 3] > v)
                                    xs.Add(p[i] + (v - p[i + 1]) / (p[i + 3] - p[i + 1]) * (p[i + 2] - p[i]));
                        xs.Sort();
                        for (int i = 0; i + 1 < xs.Count; i += 2)
                            for (int x = Mathf.Max(0, Mathf.CeilToInt((xs[i] - x0) * s - 0.5f)), to = Mathf.Min(w - 1, Mathf.FloorToInt((xs[i + 1] - x0) * s - 0.5f)); x <= to; x++)
                                top[y * w + x] = k;
                    }
            return top;
        }

        /// The stretches of the parts' outlines that no later part covers.
        static Stroke[] Showing(Part[] parts)
        {
            const int n = (int)Grid * Fine;
            var top = Tops(parts, n, n, 0f, 0f, Fine);
            var res = new List<Stroke>();
            for (int k = 0; k < parts.Length; k++)
                foreach (var p in parts[k].Lines)
                {
                    bool faint = parts[k].Kind == 'f';
                    if (p.Length == 2 && !Covered(top, n, k, p[0], p[1]))
                        res.Add(new Stroke { X0 = p[0], Y0 = p[1], X1 = p[0], Y1 = p[1] });
                    for (int i = 0; i + 3 < p.Length; i += 2)
                    {
                        float dx = p[i + 2] - p[i], dy = p[i + 3] - p[i + 1];
                        int steps = Mathf.Max(1, Mathf.CeilToInt(Mathf.Sqrt(dx * dx + dy * dy) / 0.2f)), from = -1;
                        for (int c = 0; c <= steps; c++)
                        {
                            float t = (c + 0.5f) / steps;
                            bool shows = c < steps && !Covered(top, n, k, p[i] + dx * t, p[i + 1] + dy * t);
                            if (shows && from < 0)
                                from = c;
                            if (shows || from < 0)
                                continue;
                            float a = (float)from / steps, b = (float)c / steps;
                            res.Add(new Stroke { X0 = p[i] + dx * a, Y0 = p[i + 1] + dy * a, X1 = p[i] + dx * b, Y1 = p[i + 1] + dy * b, Faint = faint });
                            from = -1;
                        }
                    }
                }
            return res.ToArray();
        }

        static readonly int[] around = { 0, 0, 2, 0, 0, 2, -2, 0, 0, -2, 2, 2, -2, 2, 2, -2, -2, -2 };  // x, y in 1/8 cells

        /// Whether a part after the kth covers a spot, or comes so close that both outlines would run together.
        static bool Covered(int[] top, int n, int k, float x, float y)
        {
            int cx = (int)(x * Fine), cy = (int)(y * Fine);
            for (int a = 0; a < around.Length; a += 2)
            {
                int ix = cx + around[a], iy = cy + around[a + 1];
                if (ix >= 0 && iy >= 0 && ix < n && iy < n && top[iy * n + ix] > k)
                    return true;
            }
            return false;
        }

        /// A card's art panel, w x h texels with s of them to a cell: the picture in the middle of a dark screen lit in its colour.
        public static Texture2D Panel(string name, Color ink, int w, int h, float s) => Make(name, ink, w, h, s, true);

        /// The picture alone on a clear ground, n x n texels, for lists and tiles. Small ones have even fills in place of the
        /// scanlines. Null if there's no picture of that name.
        public static Texture2D Icon(string name, Color ink, int n) => Has(name) ? Make(name, ink, n, n, n / (Grid + 1f), false) : null;

        static Texture2D Make(string name, Color ink, int w, int h, float s, bool screen)
        {
            var id = new Look { Name = name, Ink = Mathf.RoundToInt(ink.r * 255f) << 16 | Mathf.RoundToInt(ink.g * 255f) << 8 | Mathf.RoundToInt(ink.b * 255f), W = w, H = h, Screen = screen };
            Texture2D tex;
            if (made.TryGetValue(id, out tex) && tex != null)
                return tex;
            if (made.Count >= MostKept)
            {
                foreach (var old in made.Values)
                    if (old != null)
                        Object.Destroy(old);
                made.Clear();
            }
            tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave };
            tex.SetPixels32(Paint(Of(name), ink, w, h, s, screen));
            tex.Apply();
            return made[id] = tex;
        }

        static Color32[] Paint(Picture pic, Color ink, int w, int h, float s, bool screen)
        {
            float x0 = Grid / 2f - w / s / 2f, y0 = Grid / 2f - h / s / 2f;  // the corner, in cells
            float hi = Mathf.Max(0.01f, Mathf.Max(ink.r, Mathf.Max(ink.g, ink.b)));
            var c = new Color(ink.r / hi, ink.g / hi, ink.b / hi);
            bool small = s < 2.4f;
            float room = Mathf.Clamp01((s - 0.7f) / 1.7f);  // (a list's tiny icon: 0; less glow, so its lines don't run together)
            int side = Mathf.Max(0, (int)((w - 29f * s) / 2f)), m = w - 2 * side;  // a wide panel's empty sides, and the picture and its glow between them
            var core = new float[m * h];  // the lines
            var top = pic != null ? Tops(pic.Parts, m, h, x0 + side / s, y0, s) : null;
            if (pic != null)
                foreach (var k in pic.Strokes)
                    Line(core, m, h, (k.X0 - x0) * s - side, (k.Y0 - y0) * s, (k.X1 - x0) * s - side, (k.Y1 - y0) * s,
                        Mathf.Max(small ? 1.05f : 1.2f, (k.X0 == k.X1 && k.Y0 == k.Y1 ? 0.7f : 0.34f) * s) * (k.Faint ? 0.72f : 1f), k.Faint ? 0.42f + 0.3f * room : 1f);
            float[] near = Blur(core, m, h, 0.32f * s), far = Blur(near, m, h, 0.95f * s);
            float white = 0.22f + 0.23f * room;  // how far a line's middle goes towards white
            int pitch = Mathf.Max(3, Mathf.RoundToInt(0.72f * s));
            float nearK = 0.35f + 0.6f * room, farK = 0.1f + 0.55f * room, wr = Mathf.Lerp(c.r, 1f, white), wg = Mathf.Lerp(c.g, 1f, white), wb = Mathf.Lerp(c.b, 1f, white);
            var edge = new float[w];  // how far a column is towards the sides
            for (int x = 0; x < w; x++)
                edge[x] = 0.8f * Mathf.Pow((x + 0.5f) / w * 2f - 1f, 4f);
            var px = new Color32[w * h];
            for (int y = 0; y < h; y++)  // (plain sums, no calls: a card's panel is 100,000 texels at 1440p)
            {
                float cy = y0 + (y + 0.5f) / s - Grid / 2f, off = Mathf.Abs(((y % pitch) + 0.5f) / pitch - 0.5f) * 2f;  // off: 0 in a scanline's middle, 1 between two
                float rim = 0.5f * Mathf.Pow((y + 0.5f) / h * 2f - 1f, 4f);
                for (int x = 0; x < w; x++)
                {
                    int i = x >= side && x < side + m ? y * m + x - side : -1, part = i >= 0 && top != null ? top[i] : -1;
                    float cx = x0 + (x + 0.5f) / s - Grid / 2f, k = 0f, v = 0f, shade = 1f;
                    if (i >= 0)
                    {
                        k = core[i];
                        v = near[i] * nearK + far[i] * farK;
                    }
                    if (screen)
                    {
                        float q = 1f - (float)System.Math.Sqrt(cx * cx * 0.45f + cy * cy) / 15f, e = edge[x] + rim;
                        if (q > 0f)
                            v += 0.1f * q * q;
                        shade = 1f - 0.35f * (e < 1f ? e : 1f);  // (darker towards the corners, like a tube)
                    }
                    if (part >= 0)
                    {
                        float lit = pic.Parts[part].Glow - (cx * 0.5f + cy * 0.7f) / 57f;  // (brighter towards the top left)
                        lit = lit < 0f ? 0f : lit > 1f ? 1f : lit;
                        if (small)
                            v += (0.2f + 0.1f * room) * lit;
                        else
                        {
                            float on = (lit * 1.05f - off) * pitch / 2f + 0.5f;
                            v += (on < 0f ? 0f : on > 1f ? 1f : on) * (0.35f + 0.6f * lit);
                        }
                    }
                    float a = k > v ? k : v < 1f ? v : 1f;
                    float r = (0.008f + c.r * v) * (1f - k) + wr * k, g = (0.012f + c.g * v) * (1f - k) + wg * k, b = (0.03f + c.b * v) * (1f - k) + wb * k;
                    float to = (screen ? shade : a > 0.004f ? 1f / a : 0f) * 255f;  // (an icon's light is its opacity)
                    r *= to;
                    g *= to;
                    b *= to;
                    px[(h - 1 - y) * w + x] = new Color32((byte)(r < 255f ? r : 255f), (byte)(g < 255f ? g : 255f), (byte)(b < 255f ? b : 255f), screen ? (byte)255 : (byte)(a * 255f));
                }
            }
            return px;
        }

        /// A line with round ends into a coverage map, `wide` texels thick and `full` bright.
        static void Line(float[] map, int w, int h, float ax, float ay, float bx, float by, float wide, float full)
        {
            float r = wide / 2f + 1f, dx = bx - ax, dy = by - ay, len = dx * dx + dy * dy;
            int xa = Mathf.Max(0, (int)(Mathf.Min(ax, bx) - r)), xb = Mathf.Min(w - 1, (int)(Mathf.Max(ax, bx) + r));
            int ya = Mathf.Max(0, (int)(Mathf.Min(ay, by) - r)), yb = Mathf.Min(h - 1, (int)(Mathf.Max(ay, by) + r));
            for (int y = ya; y <= yb; y++)
                for (int x = xa; x <= xb; x++)
                {
                    float px = x + 0.5f - ax, py = y + 0.5f - ay, t = len < 0.0001f ? 0f : Mathf.Clamp01((px * dx + py * dy) / len);
                    px -= t * dx;
                    py -= t * dy;
                    float k = Mathf.Clamp01(wide / 2f + 0.5f - Mathf.Sqrt(px * px + py * py)) * full;
                    if (k > map[y * w + x])
                        map[y * w + x] = k;
                }
        }

        /// A map blurred by about `sigma` texels: two running means across, then down.
        static float[] Blur(float[] map, int w, int h, float sigma)
        {
            int r = Mathf.Max(1, Mathf.RoundToInt((Mathf.Sqrt(6f * sigma * sigma + 1f) - 1f) / 2f));
            float k = 1f / (2 * r + 1);
            float[] a = map, b = new float[map.Length], spare = new float[map.Length];
            var sum = new float[w];
            for (int pass = 0; pass < 4; pass++)
            {
                if (pass < 2)
                    for (int y = 0; y < h; y++)
                    {
                        int from = y * w, to = from + w;
                        float s = 0f;
                        for (int i = from; i < from + r && i < to; i++)
                            s += a[i];
                        for (int i = from; i < to; i++)
                        {
                            if (i + r < to)
                                s += a[i + r];
                            if (i - r - 1 >= from)
                                s -= a[i - r - 1];
                            b[i] = s * k;
                        }
                    }
                else
                {
                    System.Array.Clear(sum, 0, w);
                    for (int y = -r; y < h; y++)  // (every column's running sum at once, row by row)
                    {
                        int add = (y + r) * w, drop = (y - r - 1) * w, at = y * w;
                        if (y + r < h)
                            for (int x = 0; x < w; x++)
                                sum[x] += a[add + x];
                        if (drop >= 0)
                            for (int x = 0; x < w; x++)
                                sum[x] -= a[drop + x];
                        if (y >= 0)
                            for (int x = 0; x < w; x++)
                                b[at + x] = sum[x] * k;
                    }
                }
                a = b;
                b = spare;
                spare = a;
            }
            return a;
        }
    }
}
