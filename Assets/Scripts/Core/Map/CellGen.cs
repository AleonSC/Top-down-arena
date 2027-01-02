using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace Arena
{
    /// Cell Editor speed-ups (Docs/CellDesigner.md steps 2-4), no Unity: pieces of a layout picked by a box, moved, turned and flipped
    /// (copy / paste and stamps), ROLL (a fresh symmetric layout with no problems) and REMIX (a few walls of this one changed), and
    /// cells written as 12 x 12 text drafts. A "piece" is a CellLayout holding just the picked things, in the 600 frame.
    public static class CellGen
    {
        const int C = CellLayouts.Cell, Sq = 50;

        public static CellLayout Empty(string name = "") => new CellLayout
        {
            Name = name, Walls = new int[0][],
            Pits = new int[0][], SetTraps = new int[0][], Chests = new int[0][], Spawns = new SetSpawn[0], Shifters = new int[0][], Floors = new int[0][], LowWalls = new int[0][],
        };

        // --- Where each thing is ------------------------------------------------------------------------------------------

        static void Mid(int[] box, out float x, out float y) { x = box[0] + box[2] / 2f; y = box[1] + box[3] / 2f; }

        static void SetMid(int[] t, out float x, out float y)
        {
            if (Wiring.TwoPoint(t[0])) { x = (t[1] + t[3]) / 2f; y = (t[2] + t[4]) / 2f; }
            else if (Wiring.IsPoint(t[0])) { x = t[1]; y = t[2]; }
            else { x = t[1] + t[3] / 2f; y = t[2] + t[4] / 2f; }
        }

        /// Every thing of `l` whose middle is in the box (x0, y0)-(x1, y1), as a piece (copies); `keep` gets the rest.
        public static CellLayout Pick(CellLayout l, float x0, float y0, float x1, float y1, out CellLayout keep)
        {
            float ax = Math.Min(x0, x1), bx = Math.Max(x0, x1), ay = Math.Min(y0, y1), by = Math.Max(y0, y1);
            Func<float, float, bool> In = (x, y) => x >= ax && x <= bx && y >= ay && y <= by;
            var p = Empty();
            keep = CellLayoutEdits.Clone(l);
            Func<int[][], Func<int[], bool>, int[][][]> split = (a, f) =>
            {
                var yes = new List<int[]>(); var no = new List<int[]>();
                foreach (var t in a ?? new int[0][]) (f(t) ? yes : no).Add((int[])t.Clone());
                return new[] { yes.ToArray(), no.ToArray() };
            };
            Func<int[], bool> box = t => { Mid(t, out float x, out float y); return In(x, y); };
            Func<int[], bool> pt = t => In(t[0], t[1]);
            var s = split(l.Walls, box); p.Walls = s[0]; keep.Walls = s[1];
            s = split(l.Pits, t => t.Length == 3 ? pt(t) : box(t)); p.Pits = s[0]; keep.Pits = s[1];
            s = split(l.LowWalls, box); p.LowWalls = s[0]; keep.LowWalls = s[1];
            s = split(l.SetTraps, t => { SetMid(t, out float x, out float y); return In(x, y); }); p.SetTraps = s[0]; keep.SetTraps = s[1];
            s = split(l.Chests, t => In(t[1], t[2])); p.Chests = s[0]; keep.Chests = s[1];
            s = split(l.Shifters, box); p.Shifters = s[0]; keep.Shifters = s[1];
            s = split(l.Floors, t => { Mid(FloorRows.Motion(t), out float x, out float y); return In(x, y); }); p.Floors = s[0]; keep.Floors = s[1];
            var sy = new List<SetSpawn>(); var sn = new List<SetSpawn>();
            foreach (var t in l.Spawns ?? new SetSpawn[0]) (In(t.X, t.Y) ? sy : sn).Add(t);
            p.Spawns = sy.ToArray(); keep.Spawns = sn.ToArray();
            return p;
        }

        public static int Count(CellLayout p) => p.Walls.Length + p.Pits.Length + (p.LowWalls ?? new int[0][]).Length
            + (p.SetTraps ?? new int[0][]).Length + (p.Chests ?? new int[0][]).Length + (p.Spawns ?? new SetSpawn[0]).Length + (p.Shifters ?? new int[0][]).Length + (p.Floors ?? new int[0][]).Length;

        /// The box round everything in the piece {x0, y0, x1, y1} (a spot counts as a square round it).
        public static int[] Bounds(CellLayout p)
        {
            int x0 = int.MaxValue, y0 = int.MaxValue, x1 = int.MinValue, y1 = int.MinValue;
            Action<float, float, float, float> add = (a, b, c, d) => { x0 = Math.Min(x0, (int)a); y0 = Math.Min(y0, (int)b); x1 = Math.Max(x1, (int)Math.Ceiling(c)); y1 = Math.Max(y1, (int)Math.Ceiling(d)); };
            Action<float, float> spot = (x, y) => add(x - Sq / 2f, y - Sq / 2f, x + Sq / 2f, y + Sq / 2f);
            foreach (var w in p.Walls) add(w[0], w[1], w[0] + w[2], w[1] + w[3]);
            foreach (var w in p.LowWalls ?? new int[0][]) add(w[0], w[1], w[0] + w[2], w[1] + w[3]);
            foreach (var w in p.Shifters ?? new int[0][]) add(w[0], w[1], w[0] + w[2], w[1] + w[3]);
            foreach (var w in p.Floors ?? new int[0][]) add(w[1], w[2], w[1] + w[3], w[2] + w[4]);
            foreach (var t in p.Pits) if (t.Length == 3) add(t[0] - t[2], t[1] - t[2], t[0] + t[2], t[1] + t[2]); else add(t[0], t[1], t[0] + t[2], t[1] + t[3]);
            foreach (var t in p.SetTraps ?? new int[0][])
            {
                if (Wiring.TwoPoint(t[0])) { add(Math.Min(t[1], t[3]), Math.Min(t[2], t[4]), Math.Max(t[1], t[3]), Math.Max(t[2], t[4])); }
                else if (Wiring.IsPoint(t[0])) spot(t[1], t[2]);
                else add(t[1], t[2], t[1] + t[3], t[2] + t[4]);
            }
            foreach (var t in p.Chests ?? new int[0][]) spot(t[1], t[2]);
            foreach (var t in p.Spawns ?? new SetSpawn[0]) spot(t.X, t.Y);
            return x0 == int.MaxValue ? new[] { 0, 0, 0, 0 } : new[] { x0, y0, x1, y1 };
        }

        // --- Moving, turning, flipping ---------------------------------------------------------------------------------------

        /// Every point of the piece mapped by f (a box by its two corners); `flip`: the map mirrors, so a moving laser turns the other way.
        public static CellLayout Map(CellLayout l, Func<int, int, int[]> f, bool flip)
        {
            Func<int[], int[]> pt = t => { var r = (int[])t.Clone(); var q = f(t[0], t[1]); r[0] = q[0]; r[1] = q[1]; return r; };
            Func<int[], int, int[]> box = (t, at) =>
            {
                var r = (int[])t.Clone();
                var a = f(t[at], t[at + 1]); var b = f(t[at] + t[at + 2], t[at + 1] + t[at + 3]);
                r[at] = Math.Min(a[0], b[0]); r[at + 1] = Math.Min(a[1], b[1]); r[at + 2] = Math.Abs(a[0] - b[0]); r[at + 3] = Math.Abs(a[1] - b[1]);
                return r;
            };
            Func<int[][], Func<int[], int[]>, int[][]> all = (a, g) => Array.ConvertAll(a ?? new int[0][], x => g(x));
            var m = Empty(l.Name);
            m.ActiveSet = l.ActiveSet;
            m.Sets = Array.ConvertAll(l.Sets ?? new CellSet[0], st => CellSets.Like(st, Map(CellSets.AsLayout(st), f, flip)));  // (its content sets move with it)
            m.Walls = all(l.Walls, t => box(t, 0));
            m.Pits = all(l.Pits, t => t.Length == 3 ? pt(t) : box(t, 0));
            m.LowWalls = all(l.LowWalls, t => box(t, 0));
            m.Chests = all(l.Chests, t => { var r = (int[])t.Clone(); var q = f(t[1], t[2]); r[1] = q[0]; r[2] = q[1]; return r; });
            m.Spawns = Array.ConvertAll(l.Spawns ?? new SetSpawn[0], s => { var q = f(s.X, s.Y); return s.At(q[0], q[1]); });
            m.Node = l.Node == null ? null : f(l.Node[0], l.Node[1]);  // (the NODE spot moves with it)
            m.Shifters = all(l.Shifters, t => ShiftingWalls.MapRow(box(t, 0), f, flip));
            m.Floors = all(l.Floors, t => FloorRows.MapRow(box(t, FloorRows.At), f, flip));  // (the box by its corners; its slide, spin and stops by the map's turn)
            m.SetTraps = all(l.SetTraps, t =>
            {
                if (Wiring.TwoPoint(t[0]))
                {
                    var r = (int[])t.Clone(); var a = f(t[1], t[2]); var b = f(t[3], t[4]);
                    r[1] = a[0]; r[2] = a[1]; r[3] = b[0]; r[4] = b[1];
                    if (flip && t[0] == (int)TrapKind.Door && r.Length > 6) r[6] = -r[6];
                    else if (flip && r.Length > 7) r[7] = -r[7];
                    return r;
                }
                if (Wiring.IsPoint(t[0])) { var r = (int[])t.Clone(); var q = f(t[1], t[2]); r[1] = q[0]; r[2] = q[1]; return r; }
                return box(t, 1);
            });
            return m;
        }

        public static CellLayout Shift(CellLayout p, int dx, int dy) => Map(p, (x, y) => new[] { x + dx, y + dy }, false);

        /// A quarter turn clockwise (k times) about the point (cx, cy); doubled so a half-square middle stays exact.
        public static CellLayout Turn(CellLayout p, int k, int cx2, int cy2)
        {
            k &= 3;
            return k == 0 ? p : Map(p, (x, y) =>
            {
                int dx = 2 * x - cx2, dy = 2 * y - cy2;
                for (int i = 0; i < k; i++) { int t = dx; dx = -dy; dy = t; }
                return new[] { (dx + cx2) / 2, (dy + cy2) / 2 };
            }, false);
        }

        /// Flipped left to right about x = cx2 / 2.
        public static CellLayout Flip(CellLayout p, int cx2) => Map(p, (x, y) => new[] { cx2 - x, y }, true);

        /// Everything of b added to a (copies).
        public static CellLayout Merge(CellLayout a, CellLayout b)
        {
            var m = CellLayoutEdits.Clone(a);
            Func<int[][], int[][], int[][]> cat = (x, y) => { var l = new List<int[]>(x ?? new int[0][]); foreach (var t in y ?? new int[0][]) l.Add((int[])t.Clone()); return l.ToArray(); };
            m.Walls = cat(a.Walls, b.Walls);
            m.LowWalls = cat(a.LowWalls, b.LowWalls);
            m.Pits = cat(a.Pits, b.Pits); m.SetTraps = cat(a.SetTraps, b.SetTraps); m.Chests = cat(a.Chests, b.Chests); m.Shifters = cat(a.Shifters, b.Shifters); m.Floors = cat(a.Floors, b.Floors);
            var s = new List<SetSpawn>(a.Spawns ?? new SetSpawn[0]); s.AddRange(b.Spawns ?? new SetSpawn[0]); m.Spawns = s.ToArray();
            if (m.Node == null && b.Node != null)
                m.Node = (int[])b.Node.Clone();  // (one NODE spot: a's, else b's)
            return m;
        }

        /// The piece made ready to drop: turned (k quarter turns) and flipped about its own middle, then moved so its middle is at (x, y),
        /// its corner kept on the 50 grid (25 for a piece with a thin wall).
        public static CellLayout Placed(CellLayout piece, int k, bool flip, float x, float y) => Placed(piece, k, flip, x, y, C, C);

        /// The same, kept inside a w x h frame (a whole room drawn at once: RoomWhole.cs).
        public static CellLayout Placed(CellLayout piece, int k, bool flip, float x, float y, int w, int h)
        {
            var b = Bounds(piece);
            int cx2 = b[0] + b[2], cy2 = b[1] + b[3];
            var p = flip ? Flip(piece, cx2) : piece;
            p = Turn(p, k, cx2, cy2);
            b = Bounds(p);
            int g = GridOf(p);
            var a = Anchor(p) ?? b;  // (walls, pits and plates land on the grid; spots keep where they sit by them)
            int fx = ((-a[0]) % g + g) % g, fy = ((-a[1]) % g + g) % g;
            if (fx > g / 2) fx -= g;
            if (fy > g / 2) fy -= g;
            int dx = (int)Math.Round((x - (b[0] + b[2]) / 2f) / g) * g + fx, dy = (int)Math.Round((y - (b[1] + b[3]) / 2f) / g) * g + fy;
            while (b[0] + dx < 0) dx += g;
            while (b[2] + dx > w) dx -= g;
            while (b[1] + dy < 0) dy += g;
            while (b[3] + dy > h) dy -= g;
            return Shift(p, dx, dy);
        }

        /// The corner of the piece's walls, square pits and plates (null if it has none).
        static int[] Anchor(CellLayout p)
        {
            var only = Empty();
            only.Walls = p.Walls;
            only.LowWalls = p.LowWalls ?? new int[0][];
            var pits = new List<int[]>();
            foreach (var t in p.Pits) if (t.Length == 4) pits.Add(t);
            only.Pits = pits.ToArray();
            return only.Walls.Length + only.LowWalls.Length + only.Pits.Length == 0 ? null : Bounds(only);
        }

        static int GridOf(CellLayout p)
        {
            foreach (var w in p.Walls) if (w[2] % Sq != 0 || w[3] % Sq != 0) return Sq / 2;  // (a thin wall: by its size, as a turned piece may sit between squares)
            foreach (var w in p.LowWalls ?? new int[0][]) if (w[2] % Sq != 0 || w[3] % Sq != 0) return Sq / 2;
            return Sq;
        }

        // --- Stamps --------------------------------------------------------------------------------------------------------

        /// Pieces kept by name to drop again (the Cell Editor's STAMPS): a few built in, yours in CellStamps.txt (one CellLayoutEdits.Line each).
        public const string StampFile = "CellStamps.txt";
        public static readonly List<CellLayout> Stamps = new List<CellLayout>();

        static int[] W(int x, int y, int w, int h) => new[] { x, y, w, h };

        public static CellLayout[] BuiltInStamps() => new[]
        {
            new CellLayout { Name = "Pillar pair", Walls = new[] { W(0, 0, 50, 50), W(150, 0, 50, 50) }, Pits = new int[0][] },
            new CellLayout { Name = "Alcove", Walls = new[] { W(0, 0, 150, 50), W(0, 50, 50, 100), W(0, 150, 150, 50) }, Pits = new int[0][] },
            new CellLayout { Name = "Corner nook", Walls = new[] { W(0, 0, 100, 50), W(0, 0, 50, 100) }, Pits = new int[0][] },
            new CellLayout { Name = "Barricade line", Walls = new[] { W(0, 0, 100, 50), W(150, 0, 100, 50), W(300, 0, 100, 50) }, Pits = new int[0][] },
            new CellLayout { Name = "L block", Walls = new[] { W(0, 0, 150, 50), W(0, 50, 50, 100) }, Pits = new int[0][] },
            new CellLayout { Name = "Pit pair", Walls = new int[0][], Pits = new[] { W(0, 0, 100, 50), W(200, 0, 100, 50) } },
        };

        public static void LoadStamps(string path)
        {
            Stamps.Clear();
            foreach (var s in BuiltInStamps()) Stamps.Add(Fill(s));
            if (path == null || !File.Exists(path)) return;
            foreach (var raw in File.ReadAllText(path).Split('\n'))
            {
                var f = raw.TrimEnd('\r').Split('\t');
                if (f.Length < 5) continue;
                try
                {
                    var s = CellLayoutEdits.FromFields(f, 0);
                    Stamps.RemoveAll(x => x.Name == s.Name);
                    Stamps.Add(s);
                }
                catch (FormatException) { }
            }
        }

        /// Your stamps (not the built-in ones) to the file.
        public static void SaveStamps(string path)
        {
            var sb = new StringBuilder();
            var built = new HashSet<string>();
            foreach (var s in BuiltInStamps()) built.Add(s.Name);
            foreach (var s in Stamps)
                if (!built.Contains(s.Name)) sb.Append(CellLayoutEdits.Line(s)).Append('\n');
            SaveStore.SafeWrite(path, sb.ToString());
        }

        /// A piece as a stamp: moved to the top left (0, 0), named.
        public static CellLayout AsStamp(CellLayout piece, string name)
        {
            var b = Bounds(piece);
            var s = Shift(piece, -(b[0] / Sq) * Sq, -(b[1] / Sq) * Sq);
            s.Name = name;
            return s;
        }

        static CellLayout Fill(CellLayout l)
        {
            l.SetTraps = l.SetTraps ?? new int[0][]; l.Chests = l.Chests ?? new int[0][]; l.Spawns = l.Spawns ?? new SetSpawn[0];
            return l;
        }

        // --- ROLL and REMIX --------------------------------------------------------------------------------------------------

        public enum Sym { X, Y, XY, Turn }

        /// The images of a box under the symmetry (the box itself first), duplicates left out.
        static List<int[]> Images(int[] w, Sym s)
        {
            var l = new List<int[]> { w };
            Action<int[]> add = r => { if (!l.Exists(q => q[0] == r[0] && q[1] == r[1] && q[2] == r[2] && q[3] == r[3])) l.Add(r); };
            int[] fx = { C - w[0] - w[2], w[1], w[2], w[3] }, fy = { w[0], C - w[1] - w[3], w[2], w[3] };
            if (s == Sym.X || s == Sym.XY) add(fx);
            if (s == Sym.Y || s == Sym.XY) add(fy);
            if (s == Sym.XY) add(new[] { C - w[0] - w[2], C - w[1] - w[3], w[2], w[3] });
            if (s == Sym.Turn)
            {
                var r = w;
                for (int i = 0; i < 3; i++) { r = new[] { C - (r[1] + r[3]), r[0], r[3], r[2] }; add(r); }
            }
            return l;
        }

        static bool Overlaps(int[] a, int[] b, int pad = 0) => a[0] < b[0] + b[2] + pad && b[0] < a[0] + a[2] + pad && a[1] < b[1] + b[3] + pad && b[1] < a[1] + a[3] + pad;

        /// A fresh layout from a seed: a symmetry, wall motifs in one part mirrored round the cell, maybe pits (no enemies, traps or
        /// chests: you place those); rolled again until the problem check is clean. density 0 open, 1 medium, 2 dense; roomLike: walls off the
        /// cell's edge (flush beside the doors). Null if no try came out clean.
        public static CellLayout Roll(int seed, int density, bool roomLike, bool pits, string name = "Rolled")
        {
            var rng = new DetRandom(seed * 92821 + 7);
            for (int tries = 0; tries < 300; tries++)
            {
                var l = Empty(name);
                var sym = (Sym)rng.Int(4);
                var walls = new List<int[]>();
                int motifs = 1 + density + rng.Int(2 + density);
                for (int m = 0; m < motifs; m++)
                {
                    foreach (var w in Motif(rng, roomLike && m == 0))
                        foreach (var img in Images(w, sym))
                            if (!walls.Exists(q => Overlaps(q, img)))
                                walls.Add(img);
                }
                l.Walls = walls.ToArray();
                if (pits && rng.Int(3) > 0)
                {
                    var pl = new List<int[]>();
                    int pw = (1 + rng.Int(2)) * Sq, ph = (1 + rng.Int(2)) * Sq;
                    int px = (1 + rng.Int(4)) * Sq, py = (1 + rng.Int(4)) * Sq;
                    foreach (var img in Images(new[] { px, py, pw, ph }, sym))
                        if (!walls.Exists(q => Overlaps(q, img, Sq)) && !pl.Exists(q => Overlaps(q, img)))
                            pl.Add(img);
                    l.Pits = pl.ToArray();
                }
                if (CellLayoutEdits.ProblemsAt(l).Count == 0 && l.Walls.Length > 0)
                    return l;
            }
            return null;
        }

        /// A wall motif in the cell's top-left part (on the 50 grid): a pillar, a bar, an L or a block; `edge`: a bar from the cell's side.
        static List<int[]> Motif(DetRandom rng, bool edge)
        {
            var l = new List<int[]>();
            if (edge)
            {
                int len = (3 + rng.Int(3)) * Sq, at = (2 + rng.Int(2)) * Sq;
                l.Add(rng.Int(2) == 0 ? new[] { 0, at, len, Sq } : new[] { at, 0, Sq, len });
                return l;
            }
            int x = (1 + rng.Int(4)) * Sq, y = (1 + rng.Int(4)) * Sq;
            switch (rng.Int(5))
            {
                case 0: l.Add(new[] { x, y, Sq, Sq }); break;
                case 1: l.Add(new[] { x, y, (2 + rng.Int(3)) * Sq, Sq }); break;
                case 2: l.Add(new[] { x, y, Sq, (2 + rng.Int(3)) * Sq }); break;
                case 3: { int a = (2 + rng.Int(2)) * Sq, b = (2 + rng.Int(2)) * Sq; l.Add(new[] { x, y, a, Sq }); l.Add(new[] { x, y + Sq, Sq, b - Sq }); break; }
                default: l.Add(new[] { x, y, 2 * Sq, 2 * Sq }); break;
            }
            return l;
        }

        /// The symmetry this layout's walls keep (the richest that fits), for REMIX.
        public static Sym SymOf(CellLayout l)
        {
            foreach (var s in new[] { Sym.XY, Sym.Turn, Sym.X, Sym.Y })
            {
                bool ok = true;
                foreach (var w in l.Walls)
                    foreach (var img in Images(w, s))
                        if (!Array.Exists(l.Walls, q => q[0] == img[0] && q[1] == img[1] && q[2] == img[2] && q[3] == img[3])) { ok = false; break; }
                if (ok) return s;
            }
            return Sym.X;
        }

        /// This layout with one to three of its walls changed (moved a square, grown or shrunk a square, or taken out) along with their
        /// mirror images, keeping what's placed; rolled again until the problem check is clean. Null if no try came out clean.
        public static CellLayout Remix(CellLayout src, int seed)
        {
            var rng = new DetRandom(seed * 104729 + 3);
            var sym = SymOf(src);
            for (int tries = 0; tries < 200; tries++)
            {
                var l = CellLayoutEdits.Clone(src);
                var walls = new List<int[]>(l.Walls);
                int changes = 1 + rng.Int(3);
                for (int c = 0; c < changes && walls.Count > 0; c++)
                {
                    var w = walls[rng.Int(walls.Count)];
                    var imgs = Images(w, sym);
                    walls.RemoveAll(q => imgs.Exists(i => i[0] == q[0] && i[1] == q[1] && i[2] == q[2] && i[3] == q[3]));
                    int op = rng.Int(walls.Count > 2 ? 6 : 5);
                    var n = (int[])w.Clone();
                    if (op == 0) n[0] += rng.Int(2) == 0 ? -Sq : Sq;
                    else if (op == 1) n[1] += rng.Int(2) == 0 ? -Sq : Sq;
                    else if (op == 2) n[2] = Math.Max(Sq / 2, n[2] + (rng.Int(2) == 0 ? -Sq : Sq));
                    else if (op == 3) n[3] = Math.Max(Sq / 2, n[3] + (rng.Int(2) == 0 ? -Sq : Sq));
                    else if (op == 4) { n = Motif(rng, false)[0]; }
                    else n = null;  // (taken out)
                    if (n != null)
                        foreach (var img in Images(n, sym))
                            if (!walls.Exists(q => q[0] == img[0] && q[1] == img[1] && q[2] == img[2] && q[3] == img[3]))
                                walls.Add(img);
                }
                l.Walls = walls.ToArray();
                if (l.Walls.Length > 0 && CellLayoutEdits.Line(l) != CellLayoutEdits.Line(src) && CellLayoutEdits.ProblemsAt(l).Count == 0)
                    return l;
            }
            return null;
        }

        // --- Text drafts -----------------------------------------------------------------------------------------------------
        // A draft is a name line "= Name" and 12 rows of 12 squares (50 px each):
        //   . floor   # wall   o pit   (s, t, T, $: the retired slots, read as floor)
        //   S spike plate   W slow plate   U turret   e basic enemy (3)   c chest
        // Touching squares of the same wall, pit or plate make one box. Blank and "#!" lines between drafts are skipped.

        public const int Grid = 12;

        public static List<CellLayout> ParseDrafts(string text)
        {
            var list = new List<CellLayout>();
            string name = null;
            var rows = new List<string>();
            Action flush = () =>
            {
                if (name != null) list.Add(FromGrid(name, rows));
                name = null;
                rows.Clear();
            };
            foreach (var raw in text.Split('\n'))
            {
                string ln = raw.TrimEnd('\r');
                if (ln.StartsWith("#!")) continue;
                if (ln.StartsWith("="))
                {
                    flush();
                    name = ln.Substring(1).Trim();
                    if (name.Length == 0) name = "Draft " + (list.Count + 1);
                }
                else if (name != null && ln.Trim().Length > 0 && rows.Count < Grid)
                    rows.Add(ln.Trim());
            }
            flush();
            return list;
        }

        static char At(List<string> rows, int c, int r) => r < rows.Count && c < rows[r].Length ? rows[r][c] : '.';

        /// Touching squares of one character merged into boxes (a run along the row, grown down while the rows below match).
        static List<int[]> Boxes(List<string> rows, char ch)
        {
            var used = new bool[Grid, Grid];
            var boxes = new List<int[]>();
            for (int r = 0; r < Grid; r++)
                for (int c = 0; c < Grid; c++)
                {
                    if (used[c, r] || At(rows, c, r) != ch) continue;
                    int w = 1;
                    while (c + w < Grid && !used[c + w, r] && At(rows, c + w, r) == ch) w++;
                    int h = 1;
                    for (bool ok = true; ok && r + h < Grid; )
                    {
                        for (int i = 0; i < w; i++) if (used[c + i, r + h] || At(rows, c + i, r + h) != ch) { ok = false; break; }
                        if (ok) h++;
                    }
                    for (int i = 0; i < w; i++) for (int j = 0; j < h; j++) used[c + i, r + j] = true;
                    boxes.Add(new[] { c * Sq, r * Sq, w * Sq, h * Sq });
                }
            return boxes;
        }

        public static CellLayout FromGrid(string name, List<string> rows)
        {
            var l = Empty(name);
            l.Walls = Boxes(rows, '#').ToArray();
            l.Pits = Boxes(rows, 'o').ToArray();
            var set = new List<int[]>();
            foreach (var b in Boxes(rows, 'S')) set.Add(new[] { (int)TrapKind.Spike, b[0], b[1], b[2], b[3], 0 });
            foreach (var b in Boxes(rows, 'W')) set.Add(new[] { (int)TrapKind.Slow, b[0], b[1], b[2], b[3], 0 });
            var ch = new List<int[]>(); var sp = new List<SetSpawn>();
            for (int r = 0; r < Grid; r++)
                for (int c = 0; c < Grid; c++)
                {
                    int x = c * Sq + Sq / 2, y = r * Sq + Sq / 2;
                    switch (At(rows, c, r))
                    {
                        case 'U': set.Add(new[] { (int)TrapKind.Turret, x, y, 0, 0, 0 }); break;
                        case 'e': sp.Add(SetSpawn.BasicAt(x, y, 3)); break;
                        case 'c': ch.Add(new[] { (int)ChestKind.Generic + 1, x, y }); break;
                    }
                }
            l.SetTraps = set.ToArray(); l.Chests = ch.ToArray(); l.Spawns = sp.ToArray();
            return l;
        }
    }
}
