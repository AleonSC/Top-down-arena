using System.Collections.Generic;
using UnityEngine;

namespace Arena
{
    /// Models made in Blender (Docs/BlenderModels.md): groups of triangles written by Tools/Blender/warden_kit.py into Resources/Models/<name>.bytes,
    /// each with a colour and shine a corner, its soft shadows baked in. Between MsBegin and MsEnd (Sculpt.cs) a group is placed, bent
    /// and lit here, then sorted, edged and drawn with the kit's own solids.
    public sealed class BmPart
    {
        public Vector3[] V, N;
        public Rgba[] C;            // its own colour, the baked shadow in it
        public float[] Gloss, W;    // W: how much a corner follows the group's bend (0 to 1)
        public bool[] Glow;         // (its own light: never shaded)
        public int[] Next;          // the next corner at the same place with another normal or colour, round to itself
        public ushort[] T, E;       // corners, three a triangle; the lines between faces: two corners, two triangles (65535: none)
        public float[] Bias;        // a triangle's: how far ahead of its place it is drawn (a button on a coat)

        static int made;
        public int Id = System.Threading.Interlocked.Increment(ref made);                // (GpuModels.cs: which groups a figure draws)
        internal ArenaApp.GmShape Shape;       // as the graphics card takes it

        /// The same shape, each corner's colour through `dye`.
        public BmPart Dyed(System.Converter<Rgba, Rgba> dye)
        {
            var p = (BmPart)MemberwiseClone();
            p.Id = System.Threading.Interlocked.Increment(ref made);
            p.Shape = null;
            p.C = System.Array.ConvertAll(C, dye);
            return p;
        }

        /// The same shape, each corner moved by `to`.
        public BmPart Moved(System.Converter<Vector3, Vector3> to)
        {
            var p = (BmPart)MemberwiseClone();
            p.Id = System.Threading.Interlocked.Increment(ref made);
            p.Shape = null;
            p.V = System.Array.ConvertAll(V, to);
            return p;
        }

        /// For each triangle: whether the connected piece it's of is taken, by that piece's lowest corner.
        internal bool[] Pieces(System.Predicate<Vector3> take)
        {
            var root = new int[V.Length];
            var near = new Dictionary<Vector3, int>();
            for (int i = 0; i < root.Length; i++)
            {
                var k = new Vector3(Mathf.Round(V[i].x * 50f), Mathf.Round(V[i].y * 50f), Mathf.Round(V[i].z * 50f));
                if (!near.TryGetValue(k, out root[i]))
                    near[k] = root[i] = i;
            }
            for (int i = 0; i < T.Length; i += 3)
            {
                root[RootOf(root, T[i + 1])] = RootOf(root, T[i]);
                root[RootOf(root, T[i + 2])] = RootOf(root, T[i]);
            }
            var low = new Dictionary<int, Vector3>();
            foreach (int i in T)
            {
                int r = RootOf(root, i);
                low[r] = low.TryGetValue(r, out var v) ? new Vector3(Mathf.Min(v.x, V[i].x), Mathf.Min(v.y, V[i].y), Mathf.Min(v.z, V[i].z)) : V[i];
            }
            var on = new bool[T.Length / 3];
            for (int i = 0; i < on.Length; i++)
                on[i] = take(low[RootOf(root, T[i * 3])]);
            return on;
        }

        static int RootOf(int[] root, int i)
        {
            while (root[i] != i)
                i = root[i];
            return i;
        }

        /// The same shape with only the triangles where `on` is `which`, moved so that `at` is its middle.
        internal BmPart Only(bool[] on, bool which, Vector3 at)
        {
            var p = Dyed(c => c);
            var t = new List<ushort>();
            var bias = new List<float>();
            var e = new List<ushort>();
            var now = new int[on.Length];
            for (int i = 0; i < on.Length; i++)
            {
                now[i] = on[i] == which ? bias.Count : -1;
                if (on[i] != which)
                    continue;
                for (int j = 0; j < 3; j++)
                    t.Add(T[i * 3 + j]);
                bias.Add(Bias[i]);
            }
            for (int i = 0; i + 3 < E.Length; i += 4)
            {
                int a = E[i + 2] == 65535 ? -1 : now[E[i + 2]], b = E[i + 3] == 65535 ? -1 : now[E[i + 3]];
                if (a < 0 && b < 0)
                    continue;
                e.Add(E[i]);
                e.Add(E[i + 1]);
                e.Add((ushort)Mathf.Max(a, b));
                e.Add(a < 0 || b < 0 ? (ushort)65535 : (ushort)Mathf.Min(a, b));
            }
            p.T = t.ToArray();
            p.Bias = bias.ToArray();
            p.E = e.ToArray();
            p.V = System.Array.ConvertAll(V, v => v - at);
            return p;
        }
    }

    public sealed class BmModel
    {
        readonly Dictionary<string, BmPart[]> parts = new Dictionary<string, BmPart[]>();
        static readonly Dictionary<string, BmModel> loaded = new Dictionary<string, BmModel>();

        /// The model of that name; null when its file isn't there (the caller draws its older figure).
        public static BmModel Get(string name)
        {
            if (loaded.TryGetValue(name, out var m))
                return m;
            if (coming.TryGetValue(name, out var read))
            {
                coming.Remove(name);
                return loaded[name] = read.Result;
            }
            var file = Resources.Load<TextAsset>("Models/" + name);
            loaded[name] = m = file == null ? null : new BmModel(file.bytes);
            return m;
        }

        static readonly Dictionary<string, System.Threading.Tasks.Task<BmModel>> coming = new Dictionary<string, System.Threading.Tasks.Task<BmModel>>();

        /// Reads that model on another thread, ahead of its first drawing, and makes its shapes for the graphics card: a big one takes 30 to 60 ms.
        public static void Ready(string name)
        {
            if (loaded.ContainsKey(name) || coming.ContainsKey(name))
                return;
            var file = Resources.Load<TextAsset>("Models/" + name);
            if (file == null)
            {
                loaded[name] = null;
                return;
            }
            byte[] bytes = file.bytes;
            coming[name] = System.Threading.Tasks.Task.Run(() =>
            {
                var m = new BmModel(bytes);
                foreach (var levels in m.parts.Values)
                    foreach (var p in levels)
                        ArenaApp.GmShapeOf(p);
                return m;
            });
        }

        BmModel dawn;

        /// The same shapes sworn to Dawn: the cult's models are made in Dusk's rose (Tools/Blender/cult.py), and only that turns blue.
        public BmModel Dawn()
        {
            if (dawn != null)
                return dawn;
            dawn = new BmModel();
            foreach (var q in parts)
                dawn.parts[q.Key] = System.Array.ConvertAll(q.Value, p => p.Dyed(DawnOf));
            return dawn;
        }

        /// A rose (more red than blue, more blue than green) as the same shade of blue; any other colour as it is.
        static Rgba DawnOf(Rgba c)
        {
            float deep = c.R - c.G;
            return c.B <= c.G || c.R <= c.B ? c : new Rgba(c.G + 0.1f * deep, c.G + 0.3f * deep, c.G + deep, c.A);
        }

        /// Cuts a group in two by whole connected pieces, kept as two groups of their own: `taken`, the pieces whose lowest corner `take` says yes to
        /// (moved so that `at` is its middle), and `left`, the others. False: the model hasn't the group.
        public bool Cut(string group, string taken, string left, Vector3 at, System.Predicate<Vector3> take)
        {
            if (Has(taken))
                return true;
            if (!Has(group))
                return false;
            var all = parts[group];
            var on = System.Array.ConvertAll(all, p => p.Pieces(take));
            var one = new BmPart[all.Length];
            var two = new BmPart[all.Length];
            for (int l = 0; l < all.Length; l++)
            {
                one[l] = all[l].Only(on[l], true, at);
                two[l] = all[l].Only(on[l], false, Vector3.zero);
            }
            parts[taken] = one;
            parts[left] = two;
            return true;
        }

        BmModel() { }

        public bool Has(string group) => parts.ContainsKey(group);

        /// A group at a fineness: 0 close up, then coarser.
        public BmPart Part(string group, int level) => parts[group][Mathf.Min(level, parts[group].Length - 1)];

        BmModel(byte[] file)
        {
            var r = new System.IO.BinaryReader(new System.IO.MemoryStream(file));
            r.ReadBytes(4);  // ("ABM1")
            int groups = r.ReadByte(), levels = r.ReadByte();
            for (int g = 0; g < groups; g++)
            {
                string name = System.Text.Encoding.ASCII.GetString(r.ReadBytes(r.ReadByte()));
                var at = parts[name] = new BmPart[levels];
                for (int l = 0; l < levels; l++)
                    at[l] = Read(r);
            }
        }

        static BmPart Read(System.IO.BinaryReader r)
        {
            int v = r.ReadUInt16(), t = r.ReadUInt16(), e = r.ReadUInt16();
            var p = new BmPart { V = new Vector3[v], N = new Vector3[v], C = new Rgba[v], Gloss = new float[v], W = new float[v], Glow = new bool[v],
                Next = new int[v], T = new ushort[t * 3], Bias = new float[t], E = new ushort[e * 4] };
            var first = new Dictionary<Vector3, int>(v);
            for (int i = 0; i < v; i++)
            {
                p.V[i] = new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle());
                p.N[i] = new Vector3(r.ReadSByte() / 127f, r.ReadSByte() / 127f, r.ReadSByte() / 127f);
                p.C[i] = new Rgba(r.ReadByte() / 255f, r.ReadByte() / 255f, r.ReadByte() / 255f, 1f);
                p.Gloss[i] = r.ReadByte() / 200f;
                p.W[i] = r.ReadByte() / 255f;
                int light = r.ReadByte();  // (0 lit, 1 its own light; see-through: 2 to 127 lit, 128 up its own light)
                p.Glow[i] = light == 1 || light >= 128;
                p.C[i].A = light < 2 ? 1f : (light - (light >= 128 ? 128 : 2)) / 125f;
                p.Next[i] = i;
                if (first.TryGetValue(p.V[i], out int f))
                {
                    p.Next[i] = p.Next[f];
                    p.Next[f] = i;
                }
                else
                    first[p.V[i]] = i;
            }
            for (int i = 0; i < t; i++)
            {
                for (int k = 0; k < 3; k++)
                    p.T[i * 3 + k] = r.ReadUInt16();
                p.Bias[i] = r.ReadSByte() * 0.1f;
            }
            for (int i = 0; i < p.E.Length; i++)
                p.E[i] = r.ReadUInt16();
            return p;
        }
    }

    public partial class ArenaApp
    {
        int BmLevel => BossLevel >= 0 ? BossLevel : gmOn || msFine ? (msSeg >= 0.8f ? 0 : 1) : msSeg >= 1.6f ? 0 : msSeg >= 0.8f ? 1 : 2;  // (by its height on the screen: 240 px and up, 80 and up; a graphics card that poses it draws it finer)

        // Where the next group goes, in the figure's frame: its origin and axes
        Vector3 bmO, bmX = Vector3.right, bmY = Vector3.up, bmZ = Vector3.forward;
        // and its bend round its own y at (bmBendX, 0, bmBendZ), a corner by its W, radians (+x toward -z)
        float bmBend, bmBendX, bmBendZ;
        float bmScale = 1f;
        Rgba bmTint = Rgba.White;  // on every colour of a posed boss's that isn't its own light (BmBoss clears both)
        Rgba bmHot;                // its own lights go to this colour, as far as its A
        System.Func<Vector3, float, Vector3> bmWarp;  // (a cloth's own: rest place, W -> its place)
        System.Func<Vector3, Vector3> bmWarpWay;      // (and which way a direction goes at the corner bmWarp has just placed, when it turns that far; cleared once it's drawn)
        // this figure's groups so far: their corners placed and lit, and the triangles shown, three corners and a depth each
        Vector3[] bmV = new Vector3[16384], bmN = new Vector3[16384];
        Color[] bmC = new Color[16384];
        bool[] bmLit = new bool[16384], bmFront = new bool[8192];
        int[] bmTri = new int[36864];
        float[] bmDeep = new float[12288];
        int bmVn, bmTn;
        const int BmBins = 4096;  // the depths they are sorted into, far to near
        readonly int[] bmBin = new int[BmBins + 1];
        int[] bmOrder = new int[16384], bmAtBin = new int[16384];
        float[] bmKeptDeep = new float[16384];  // each kept triangle's depth, for MsHidden

        /// The next group stands at `at` with its x along `x` and its z near `z`.
        void BmPlace(Vector3 at, Vector3 x, Vector3 z)
        {
            bmO = at;
            bmX = x.normalized;
            bmY = Vector3.Cross(z, bmX);
            if (bmY.sqrMagnitude < 1e-5f)
                bmY = Vector3.Cross(Mathf.Abs(bmX.z) < 0.9f ? Vector3.forward : Vector3.right, bmX);
            bmY = bmY.normalized;
            bmZ = Vector3.Cross(bmX, bmY);
            bmBend = 0f; bmScale = 1f;
            bmWarp = null;
        }

        /// The next group stands as it was modelled, moved by `at`.
        void BmRest(Vector3 at) => BmPlace(at, Vector3.right, Vector3.forward);

        /// (Tools/Preview/ShotRecord.cs: each group as it is drawn: whether it's bent, its origin and axes.)
        internal static System.Action<BmPart, bool, Vector3, Vector3, Vector3, Vector3> BmPlaced;

        /// A group drawn where BmPlace put it, stretched `sx` along its x: its shown faces lit corner by corner, its outline's edge.
        void BmDraw(BmPart p, float sx = 1f, float bias = 0f)
        {
            if (gmOn)
            {
                GmPart(p, sx, bias);  // (GpuModels.cs)
                return;
            }
            int n = p.V.Length, m = p.T.Length / 3, v0 = bmVn;
            if (bmV.Length < v0 + n)
            {
                System.Array.Resize(ref bmV, (v0 + n) * 2); System.Array.Resize(ref bmN, (v0 + n) * 2);
                System.Array.Resize(ref bmC, (v0 + n) * 2); System.Array.Resize(ref bmLit, (v0 + n) * 2);
            }
            if (bmFront.Length < m)
                bmFront = new bool[m];
            if (bmDeep.Length < bmTn + m)
            {
                System.Array.Resize(ref bmDeep, (bmTn + m) * 2); System.Array.Resize(ref bmTri, (bmTn + m) * 6);
            }
            bmVn += n;
            Vector3 o = MsW(bmO), X = MsTurn(bmX), Y = MsTurn(bmY), Z = MsTurn(bmZ);
            float cb = Mathf.Cos(bmBend), sb = Mathf.Sin(bmBend), u = mU, big = mU * bmScale;
            if (BmPlaced != null)
                BmPlaced(p, bmBend != 0f || bmWarp != null, o, X * (sx * big), Y * big, Z * big);
            for (int i = 0; i < n; i++)
            {
                Vector3 v = p.V[i], k = p.N[i];
                float w = p.W[i];
                if (bmBend != 0f && w > 0f)
                {
                    float c = cb, s = sb, dx = v.x - bmBendX, dz = v.z - bmBendZ;
                    if (w < 1f)
                    {
                        c = Mathf.Cos(bmBend * w); s = Mathf.Sin(bmBend * w);
                    }
                    v.x = bmBendX + dx * c + dz * s; v.z = bmBendZ + dz * c - dx * s;
                    dx = k.x; dz = k.z;
                    k.x = dx * c + dz * s; k.z = dz * c - dx * s;
                }
                if (bmWarp != null)
                {
                    v = bmWarp(v, w);
                    if (bmWarpWay != null)
                        k = bmWarpWay(k);
                }
                float a = v.x * sx * big, b = v.y * big, h = v.z * big;
                int at = v0 + i;
                bmV[at].x = o.x + X.x * a + Y.x * b + Z.x * h; bmV[at].y = o.y + X.y * a + Y.y * b + Z.y * h; bmV[at].z = o.z + X.z * a + Y.z * b + Z.z * h;
                bmN[at].x = X.x * k.x + Y.x * k.y + Z.x * k.z; bmN[at].y = X.y * k.x + Y.y * k.y + Z.y * k.z; bmN[at].z = X.z * k.x + Y.z * k.y + Z.z * k.z;
                bmLit[at] = false;
            }
            Vector3 cam = pvCam, f = pvFwd;
            bool turned = Vector3.Dot(Vector3.Cross(X, Y), Z) < 0f;  // (the arena's y runs down: its faces run the other way round)
            float far = f.x * cam.x + f.y * cam.y + f.z * cam.z, keep = msGloss;
            for (int t = 0, q = 0; t < m; t++, q += 3)
            {
                int i0 = p.T[q], i1 = p.T[q + 1], i2 = p.T[q + 2];
                Vector3 a = bmV[v0 + i0], b = bmV[v0 + i1], c = bmV[v0 + i2];
                float ux = b.x - a.x, uy = b.y - a.y, uz = b.z - a.z, vx = c.x - a.x, vy = c.y - a.y, vz = c.z - a.z;
                float gx = uy * vz - uz * vy, gy = uz * vx - ux * vz, gz = ux * vy - uy * vx;
                bool front = bmFront[t] = gx * (cam.x - a.x) + gy * (cam.y - a.y) + gz * (cam.z - a.z) > 0f != turned;
                if (!front)
                    continue;
                float deep = ((a.x + b.x + c.x) * f.x + (a.y + b.y + c.y) * f.y + (a.z + b.z + c.z) * f.z) / 3f - far;
                bmDeep[bmTn] = (p.Bias[t] + bias + m3Bias) * u - deep;
                int w3 = bmTn++ * 3;
                bmTri[w3] = v0 + i0; bmTri[w3 + 1] = v0 + i1; bmTri[w3 + 2] = v0 + i2;
                if (!bmLit[v0 + i0]) BmLight(p, i0, v0);
                if (!bmLit[v0 + i1]) BmLight(p, i1, v0);
                if (!bmLit[v0 + i2]) BmLight(p, i2, v0);
            }
            msGloss = keep;
            if (msFinish != 2)
                return;
            for (int i = 0; i < p.E.Length; i += 4)
            {
                int t0 = p.E[i + 2], t1 = p.E[i + 3];
                if (bmFront[t0] == (t1 != 65535 && bmFront[t1]))
                    continue;
                if (t1 == 65535 && !bmFront[t0])
                    continue;
                int e0 = v0 + p.E[i], e1 = v0 + p.E[i + 1];
                Vector3 a = bmV[e0], b = bmV[e1], c = b + BmOut(p, p.E[i + 1], v0) * msEdgeW, d = a + BmOut(p, p.E[i], v0) * msEdgeW;
                msInk.Add(a); msInk.Add(b); msInk.Add(c); msInk.Add(a); msInk.Add(c); msInk.Add(d);
            }
        }

        /// Out from the outline at a corner, across the view: the same for all the lines that meet there, so its edge has no gaps.
        Vector3 BmOut(BmPart p, int i, int v0)
        {
            Vector3 n = bmN[v0 + i];
            for (int j = p.Next[i]; j != i; j = p.Next[j])
                n += bmN[v0 + j];
            n -= msEye * Vector3.Dot(n, msEye);
            return n.sqrMagnitude > 0.01f ? n.normalized : bmN[v0 + i];
        }

        void BmLight(BmPart p, int i, int v0)
        {
            Rgba own = p.C[i];
            if (!p.Glow[i])
                own = new Rgba(own.R * bmTint.R, own.G * bmTint.G, own.B * bmTint.B, own.A);
            else if (bmHot.A > 0f && own.R + own.G + own.B > 0.3f)  // (not a hole's dark; a white-hot middle less)
                own = own.Mix(bmHot.WithAlpha(own.A), bmHot.A * Mathf.Clamp01(1.75f - 1.6f * Mathf.Min(own.R, Mathf.Min(own.G, own.B))));
            Color c = MsBase(own);  // (with the hit flash, the ghost while it spawns)
            if (!p.Glow[i])
            {
                msGloss = p.Gloss[i];
                c = MsShade(c, bmN[v0 + i]);
            }
            bmC[v0 + i] = c;
            bmLit[v0 + i] = true;
        }

        /// MsEnd's sorting when the figure has made groups: their triangles and the kit's solids far to near, into `k`.
        void BmSorted(MsKept k)
        {
            Vector3 at = new Vector3(mO.X, mO.Y, 0f);
            int solids = m3Solids.Count, n = bmTn + solids;
            if (bmOrder.Length < n)
            {
                bmOrder = new int[n * 2]; bmAtBin = new int[n * 2];
            }
            float lo = float.MaxValue, hi = float.MinValue;
            for (int i = 0; i < n; i++)
            {
                float d = i < bmTn ? bmDeep[i] : m3Solids[i - bmTn].Depth;
                lo = d < lo ? d : lo; hi = d > hi ? d : hi;
            }
            float to = (BmBins - 1) / Mathf.Max(1e-3f, hi - lo);
            System.Array.Clear(bmBin, 0, bmBin.Length);
            for (int i = 0; i < n; i++)
                bmBin[(bmAtBin[i] = (int)(((i < bmTn ? bmDeep[i] : m3Solids[i - bmTn].Depth) - lo) * to)) + 1]++;
            for (int i = 0; i < BmBins; i++)
                bmBin[i + 1] += bmBin[i];
            for (int i = 0; i < n; i++)
                bmOrder[bmBin[bmAtBin[i]]++] = i;
            k.Room(bmTn * 3);
            BmKeep(k, 0, float.MinValue);  // (the edge, under them all)
            for (int j = 0; j < n; j++)
            {
                int i = bmOrder[j];
                if (i >= bmTn)
                {
                    int from = k.N;
                    MsKeep(k, m3Solids[i - bmTn], at);
                    k.Room(bmTn * 3);
                    BmKeep(k, from, m3Solids[i - bmTn].Depth);
                    continue;
                }
                for (int q = i * 3; q < i * 3 + 3; q++)
                {
                    int c = bmTri[q];
                    k.P[k.N].x = bmV[c].x - at.x; k.P[k.N].y = bmV[c].y - at.y; k.P[k.N].z = bmV[c].z;
                    k.C[k.N++] = bmC[c];
                }
                BmKeep(k, k.N - 3, bmDeep[i]);
            }
            bmVn = bmTn = 0;
        }

        /// The triangles kept since corner `from` lie at that depth.
        void BmKeep(MsKept k, int from, float deep)
        {
            if (bmKeptDeep.Length < k.N / 3)
                System.Array.Resize(ref bmKeptDeep, k.N / 3 + 4096);
            for (int i = from / 3; i < k.N / 3; i++)
                bmKeptDeep[i] = deep;
        }

        /// A limb of two bones, 24 long at rest, from `from` to `to`, its elbow toward `bend`; `end`: which way its far half runs. `size`: a
        /// smaller one of the same shape.
        void BmArm(BmPart p, Vector3 from, Vector3 to, Vector3 bend, out Vector3 end, float size = 1f)
        {
            Vector3 d = to - from;
            float dist = Mathf.Max(0.1f, d.magnitude), stretch = Mathf.Max(1f, dist / (23.9f * size)), half = 12f * stretch * size;
            Vector3 dir = d / dist, b = (bend - dir * Vector3.Dot(bend, dir)).normalized;
            Vector3 joint = (from + to) * 0.5f + b * Mathf.Sqrt(Mathf.Max(0f, half * half - dist * dist * 0.25f));
            Vector3 up = (joint - from).normalized;
            end = (to - joint).normalized;
            BmPlace(from, up, b);  // (its z: the elbow's outer side)
            bmBend = Mathf.Acos(Mathf.Clamp(Vector3.Dot(up, end), -1f, 1f));
            bmBendX = 12f; bmBendZ = 0f;
            bmScale = size;
            BmDraw(p, stretch);
        }
    }
}
