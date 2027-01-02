using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace Arena
{
    /// A figure modelled, rigged and animated in Blender (Tools/Blender: thug.py, riot_captain.py and riot_shield.py build the .blend, export.py writes
    /// Resources/Figures/<name>.bytes): its skeleton, its clips and its mesh at four levels of detail: 0 close up (240 px tall and up),
    /// 1 at 80 px, 2 at 45 px (play size on most screens: made from 1 by export.py), 3 far off.
    /// In the body frame of Sculpt.cs: x along the facing, y the way mSide goes, z up, a person about 50 tall.
    public sealed class FigureMesh
    {
        public sealed class Clip { public int Frames; public bool Loops; public float[] Rot, Slide; }  // a frame's bones: a turn from rest (x, y, z, w) and a slide off its joint (x, y, z)
        public struct Corner { public Vector3 P, N; public float Shade, W; public byte A, B; }          // W: how much it follows bone A, the rest B
        public sealed class Level
        {
            public Corner[] Corners;
            public int[] Of;  // the one material each corner is on (-1: several)
            public int[] Tri, Mat;    // three corners a triangle, its material
            public int[] Edge;        // the edges: corner, corner, triangle, the triangle across it (-1: an open edge)
            public Vector3[] Out;     // each corner's way out for the outline: the mean normal of the corners at its place
        }

        public int Bones;
        public int[] Parent;
        public Vector3[] Head;
        public string[] BoneNames, Mats;
        public readonly Dictionary<string, Clip> Clips = new Dictionary<string, Clip>();
        public readonly Level[] Levels = new Level[4];
        public float[] Rot, Slide, Bone;  // the pose being made (ArenaApp.fgRot, fgSlide, fgBone: one figure's at a time)

        readonly Dictionary<string, int> matAt = new Dictionary<string, int>();  // (asked for each colour of each figure, each frame)

        public int MatOf(string name)
        {
            if (!matAt.TryGetValue(name, out int i))
                matAt[name] = i = System.Array.IndexOf(Mats, name);
            return i;
        }

        public int BoneOf(string name) => System.Array.IndexOf(BoneNames, name);

        readonly Dictionary<string, bool[]> from = new Dictionary<string, bool[]>();

        /// Which bones are `root` or hang on it (FigurePose: a clip for those alone).
        public bool[] From(string root)
        {
            if (from.TryGetValue(root, out var on))
                return on;
            on = new bool[Bones];
            int top = BoneOf(root);
            for (int b = 0; b < Bones; b++)  // (a bone comes after its parent)
                on[b] = b == top || Parent[b] >= 0 && on[Parent[b]];
            return from[root] = on;
        }

        static readonly Dictionary<string, FigureMesh> loaded = new Dictionary<string, FigureMesh>();

        /// The figure in Resources/Figures; null (said once in the log) if it can't be read.
        public static FigureMesh Get(string name)
        {
            if (loaded.TryGetValue(name, out var m))
                return m;
            var file = Resources.Load<TextAsset>("Figures/" + name);
            try { m = file == null ? null : Read(file.bytes); }
            catch (IOException) { m = null; }
            if (m == null)
                Debug.LogError("No figure in Resources/Figures/" + name + ".bytes (Tools/Blender/export.py)");
            return loaded[name] = m;
        }

        static string Text(BinaryReader r) => System.Text.Encoding.ASCII.GetString(r.ReadBytes(r.ReadByte()));

        static FigureMesh Read(byte[] bytes)
        {
            var r = new BinaryReader(new MemoryStream(bytes));
            if (System.Text.Encoding.ASCII.GetString(r.ReadBytes(4)) != "FIG2")
                return null;
            var m = new FigureMesh { Bones = r.ReadByte() };
            m.Parent = new int[m.Bones]; m.Head = new Vector3[m.Bones]; m.BoneNames = new string[m.Bones];
            for (int i = 0; i < m.Bones; i++)
            {
                m.BoneNames[i] = Text(r);
                m.Parent[i] = r.ReadSByte();
                m.Head[i] = new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle());
            }
            for (int c = r.ReadByte(); c > 0; c--)
            {
                string name = Text(r);
                var clip = new Clip { Frames = r.ReadByte(), Loops = r.ReadByte() != 0 };
                clip.Rot = new float[clip.Frames * m.Bones * 4]; clip.Slide = new float[clip.Frames * m.Bones * 3];
                for (int i = 0; i < clip.Frames * m.Bones; i++)
                {
                    for (int k = 0; k < 4; k++) clip.Rot[i * 4 + k] = r.ReadInt16() / 32767f;
                    for (int k = 0; k < 3; k++) clip.Slide[i * 3 + k] = r.ReadInt16() / 256f;
                }
                m.Clips[name] = clip;
            }
            m.Mats = new string[r.ReadByte()];
            for (int i = 0; i < m.Mats.Length; i++)
                m.Mats[i] = Text(r);
            m.Rot = new float[m.Bones * 4]; m.Slide = new float[m.Bones * 3]; m.Bone = new float[m.Bones * 12];
            for (int l = 0; l < m.Levels.Length; l++)
            {
                var v = m.Levels[l] = new Level { Corners = new Corner[r.ReadUInt16()] };
                int groups = r.ReadByte();
                var weld = new int[v.Corners.Length];  // corners at one place (their shade or finish differs) share its number
                for (int i = 0; i < v.Corners.Length; i++)
                {
                    v.Corners[i].P = new Vector3(r.ReadInt16() / 512f, r.ReadInt16() / 512f, r.ReadInt16() / 512f);
                    v.Corners[i].N = new Vector3(r.ReadSByte() / 127f, r.ReadSByte() / 127f, r.ReadSByte() / 127f);
                    v.Corners[i].Shade = r.ReadByte() / 200f;
                    v.Corners[i].A = r.ReadByte(); v.Corners[i].B = r.ReadByte();
                    v.Corners[i].W = r.ReadByte() / 255f;
                    weld[i] = r.ReadUInt16();
                }
                var tri = new List<int>(); var mat = new List<int>();
                for (; groups > 0; groups--)
                {
                    int g = r.ReadByte(), n = r.ReadUInt16();
                    for (int i = 0; i < n; i++)
                    {
                        mat.Add(g);
                        for (int k = 0; k < 3; k++) tri.Add(r.ReadUInt16());
                    }
                }
                v.Tri = tri.ToArray(); v.Mat = mat.ToArray(); v.Of = new int[v.Corners.Length];
                for (int i = 0; i < v.Of.Length; i++) v.Of[i] = -2;
                for (int i = 0; i < v.Tri.Length; i++) { int c = v.Tri[i], g = v.Mat[i / 3]; v.Of[c] = v.Of[c] == -2 || v.Of[c] == g ? g : -1; }
                var first = new Dictionary<long, int>(); var edge = new List<int>();
                for (int i = 0; i < v.Tri.Length; i++)
                {
                    int a = v.Tri[i], b = v.Tri[i % 3 == 2 ? i - 2 : i + 1], x = Mathf.Min(weld[a], weld[b]), y = Mathf.Max(weld[a], weld[b]);
                    long key = ((long)x << 20) | (uint)y;
                    if (first.TryGetValue(key, out int other)) { edge.Add(a); edge.Add(b); edge.Add(other / 3); edge.Add(i / 3); first.Remove(key); }
                    else first[key] = i;
                }
                foreach (int i in first.Values) { edge.Add(v.Tri[i]); edge.Add(v.Tri[i % 3 == 2 ? i - 2 : i + 1]); edge.Add(i / 3); edge.Add(-1); }
                v.Edge = edge.ToArray();
                var sum = new Dictionary<int, Vector3>(); v.Out = new Vector3[weld.Length];
                for (int i = 0; i < weld.Length; i++) { sum.TryGetValue(weld[i], out var o); sum[weld[i]] = o + v.Corners[i].N; }
                for (int i = 0; i < weld.Length; i++) v.Out[i] = sum[weld[i]].normalized;
            }
            return m;
        }
    }

    /// Posing and drawing one, between MsBegin and MsEnd: with the light, the edge and the kept triangles of Sculpt.cs.
    public partial class ArenaApp
    {
        float[] fgRot = new float[0], fgSlide = new float[0];  // the pose being made: each bone's turn and slide, as in Clip
        float[] fgBone = new float[0];                           // each bone's place in the arena: twelve numbers, rows of three and what's added
        Vector3[] fgP = new Vector3[0], fgN = new Vector3[0];
        bool[] fgShown = new bool[0];
        Color[] fgCol = new Color[0];
        float[] fgBias = new float[0], fgGloss = new float[0];
        bool[] fgLit = new bool[0];

        /// The clip's pose `at` of the way through it (0-1), over the one so far by `k`; `root`: only that bone and what hangs on it (from the
        /// spine up it strikes while its legs run on).
        void FigurePose(FigureMesh m, string clip, float at, float k = 1f, string root = null)
        {
            if (k <= 0f || !m.Clips.TryGetValue(clip, out var c))
                return;
            fgRot = m.Rot; fgSlide = m.Slide; fgBone = m.Bone;
            float f = c.Loops ? Mathf.Repeat(at, 1f) * c.Frames : Mathf.Clamp01(at) * (c.Frames - 1);
            int f0 = Mathf.Min((int)f, c.Frames - 1), f1 = c.Loops ? (f0 + 1) % c.Frames : Mathf.Min(f0 + 1, c.Frames - 1);
            f -= f0;
            var on = root == null ? null : m.From(root);
            for (int b = 0; b < m.Bones; b++)
            {
                if (on != null && !on[b])
                    continue;
                int p = (f0 * m.Bones + b) * 4, q = (f1 * m.Bones + b) * 4, o = b * 4;
                float x = c.Rot[p], y = c.Rot[p + 1], z = c.Rot[p + 2], w = c.Rot[p + 3], s = x * c.Rot[q] + y * c.Rot[q + 1] + z * c.Rot[q + 2] + w * c.Rot[q + 3] < 0f ? -f : f;
                x = x * (1f - f) + c.Rot[q] * s; y = y * (1f - f) + c.Rot[q + 1] * s; z = z * (1f - f) + c.Rot[q + 2] * s; w = w * (1f - f) + c.Rot[q + 3] * s;
                FigureTurn(o, x, y, z, w, k);
                for (int i = 0; i < 3; i++)
                {
                    float d = Mathf.Lerp(c.Slide[(f0 * m.Bones + b) * 3 + i], c.Slide[(f1 * m.Bones + b) * 3 + i], f);
                    fgSlide[b * 3 + i] = k >= 1f ? d : Mathf.Lerp(fgSlide[b * 3 + i], d, k);
                }
            }
        }

        /// The bone's turn at fgRot[o] goes `k` of the way to this one.
        void FigureTurn(int o, float x, float y, float z, float w, float k)
        {
            if (k < 1f)
            {
                float s = x * fgRot[o] + y * fgRot[o + 1] + z * fgRot[o + 2] + w * fgRot[o + 3] < 0f ? -k : k, h = 1f - k;
                x = fgRot[o] * h + x * s; y = fgRot[o + 1] * h + y * s; z = fgRot[o + 2] * h + z * s; w = fgRot[o + 3] * h + w * s;
            }
            float n = 1f / Mathf.Sqrt(Mathf.Max(1e-9f, x * x + y * y + z * z + w * w));
            fgRot[o] = x * n; fgRot[o + 1] = y * n; fgRot[o + 2] = z * n; fgRot[o + 3] = w * n;
        }

        /// Eases from the pose it was last drawn in (kept with its steps) toward the new one, `rate` a second: no jump between clips.
        void FigureEase(MsStep s, float t, float rate)
        {
            int n = fgRot.Length;
            float dt = t - s.PoseT;
            if (s.Pose != null && s.Pose.Length == n + fgSlide.Length && dt >= 0f && dt < 0.35f)
            {
                float k = Mathf.Exp(-dt * rate);  // (how much of the old one is left)
                for (int o = 0; o < n; o += 4)
                    FigureTurn(o, s.Pose[o], s.Pose[o + 1], s.Pose[o + 2], s.Pose[o + 3], k);
                for (int i = 0; i < fgSlide.Length; i++)
                    fgSlide[i] = Mathf.Lerp(fgSlide[i], s.Pose[n + i], k);
            }
            else
                s.Pose = new float[n + fgSlide.Length];
            System.Array.Copy(fgRot, s.Pose, n);
            System.Array.Copy(fgSlide, 0, s.Pose, n, fgSlide.Length);
            s.PoseT = t;
        }

        /// Colours for the materials, before FigureDraw: all left out until given one (FigureCol).
        void FigurePaint(FigureMesh m)
        {
            if (fgCol.Length < m.Mats.Length)
            {
                fgCol = new Color[m.Mats.Length]; fgBias = new float[m.Mats.Length]; fgGloss = new float[m.Mats.Length]; fgLit = new bool[m.Mats.Length];
            }
            for (int i = 0; i < m.Mats.Length; i++)
                fgCol[i] = default(Color);
        }

        /// `bias`: lies on what's under it by that much; `lit` false: a light of its own. It shines by the msGloss of now.
        void FigureCol(FigureMesh m, string mat, Rgba col, float bias = 0f, bool lit = true)
        {
            int i = m.MatOf(mat);
            if (i < 0)
                return;
            fgCol[i] = MsBase(col); fgBias[i] = bias; fgLit[i] = lit; fgGloss[i] = msGloss;
        }

        /// The figure in the pose made, its triangles into this model's solids and its outline into its edge.
        void FigureDraw(FigureMesh m)
        {
            var l = m.Levels[gmOn || msFine ? (msSeg >= 0.7f ? 0 : 1) : msSeg >= 1.5f ? 0 : msSeg >= 0.7f ? 1 : msSeg >= 0.5f ? 2 : 3];  // (by its height on the screen: MsBegin)
            FigureBones(m);
            if (gmOn)
            {
                GmFigure(m, l);  // (GpuModels.cs)
                return;
            }
            int nc = l.Corners.Length, nt = l.Mat.Length;
            if (fgP.Length < nc) { fgP = new Vector3[nc]; fgN = new Vector3[nc]; }
            if (fgShown.Length < nt) fgShown = new bool[nt];
            var M = fgBone;
            for (int i = 0; i < nc; i++)
            {
                if (l.Of[i] >= 0 && fgCol[l.Of[i]].a <= 0f)
                    continue;  // (hidden now)
                var c = l.Corners[i];
                int a = c.A * 12, b = c.B * 12;
                float u = c.W, v = 1f - u;
                float m0 = M[a] * u + M[b] * v, m1 = M[a + 1] * u + M[b + 1] * v, m2 = M[a + 2] * u + M[b + 2] * v, m3 = M[a + 3] * u + M[b + 3] * v;
                float m4 = M[a + 4] * u + M[b + 4] * v, m5 = M[a + 5] * u + M[b + 5] * v, m6 = M[a + 6] * u + M[b + 6] * v, m7 = M[a + 7] * u + M[b + 7] * v;
                float m8 = M[a + 8] * u + M[b + 8] * v, m9 = M[a + 9] * u + M[b + 9] * v, mA = M[a + 10] * u + M[b + 10] * v, mB = M[a + 11] * u + M[b + 11] * v;
                fgP[i].x = m0 * c.P.x + m1 * c.P.y + m2 * c.P.z + m3; fgP[i].y = m4 * c.P.x + m5 * c.P.y + m6 * c.P.z + m7; fgP[i].z = m8 * c.P.x + m9 * c.P.y + mA * c.P.z + mB;
                float x = m0 * c.N.x + m1 * c.N.y + m2 * c.N.z, y = m4 * c.N.x + m5 * c.N.y + m6 * c.N.z, z = m8 * c.N.x + m9 * c.N.y + mA * c.N.z;
                float q = 1f / (float)System.Math.Sqrt(Mathf.Max(1e-9f, x * x + y * y + z * z));
                fgN[i].x = x * q; fgN[i].y = y * q; fgN[i].z = z * q;
            }
            for (int t = 0; t < nt; t++)
            {
                int g = l.Mat[t];
                fgShown[t] = false;
                if (fgCol[g].a <= 0f)
                    continue;
                int i = l.Tri[t * 3], j = l.Tri[t * 3 + 1], k = l.Tri[t * 3 + 2];
                Vector3 a = fgP[i], b = fgP[j], c = fgP[k];
                float ux = b.x - a.x, uy = b.y - a.y, uz = b.z - a.z, vx = c.x - a.x, vy = c.y - a.y, vz = c.z - a.z;
                float front = (uy * vz - uz * vy) * (pvCam.x - a.x) + (uz * vx - ux * vz) * (pvCam.y - a.y) + (ux * vy - uy * vx) * (pvCam.z - a.z);
                fgShown[t] = front < 0f;  // (the body frame is the other hand of the arena's axes: y down)
                if (!fgShown[t])
                    continue;
                var mid = PvToCam((a.x + b.x + c.x) / 3f, (a.y + b.y + c.y) / 3f, (a.z + b.z + c.z) / 3f);
                m3Solids.Add(new M3Solid { Depth = -mid.z + fgBias[g] * mU, Order = m3Solids.Count, F0 = m3Faces.Count, FN = 1 });
                m3Faces.Add(new M3Face { P0 = m3W.Count, N = 3, Smooth = true, C0 = m3Vc.Count });
                m3W.Add(a); m3W.Add(b); m3W.Add(c);
                m3Vc.Add(FigureShade(g, l.Corners[i].Shade, fgN[i])); m3Vc.Add(FigureShade(g, l.Corners[j].Shade, fgN[j])); m3Vc.Add(FigureShade(g, l.Corners[k].Shade, fgN[k]));
            }
            if (msFinish == 2)  // the edge: a ribbon out from each line where a shown face meets a hidden one
                for (int i = 0; i < l.Edge.Length; i += 4)
                {
                    int t = l.Edge[i + 2], other = l.Edge[i + 3];
                    if (fgShown[t] == (other >= 0 && fgShown[other]))
                        continue;
                    int a = l.Edge[i], b = l.Edge[i + 1];
                    Vector3 p = fgP[a], q = fgP[b], r = q + FigureOut(l, b) * msEdgeW, s = p + FigureOut(l, a) * msEdgeW;
                    msInk.Add(p); msInk.Add(q); msInk.Add(r); msInk.Add(p); msInk.Add(r); msInk.Add(s);
                }
        }

        /// How far an enemy's figure is into its run (0 standing, 1 at pace), and its steps so far.
        float FigureStep(Enemy e, out MsStep step)
        {
            if (!msSteps.TryGetValue(e.Id, out step))
                msSteps[e.Id] = step = new MsStep { Last = e.Disp, Frame = Time.frameCount };
            return step.Speed >= 6f ? Mathf.Clamp01(step.Speed / 40f) : 0f;
        }

        /// How long an enemy has been in its Phase, for a move that starts with it (one first seen in it: long).
        static float FigurePhase(Enemy e, MsStep step, float t)
        {
            if (step.Phase != e.Phase || t < step.PhaseT)
            {
                step.PhaseT = step.Phase < 0 ? t - 9f : t;
                step.Phase = e.Phase;
            }
            return t - step.PhaseT;
        }

        /// Where the place `at` (at rest) on a bone of the figure just drawn is, in the body frame (for a light on it).
        Vector3 FigureSpot(FigureMesh m, string bone, Vector3 at)
        {
            int o = m.BoneOf(bone) * 12;
            float x = fgBone[o] * at.x + fgBone[o + 1] * at.y + fgBone[o + 2] * at.z + fgBone[o + 3] - mO.X, y = fgBone[o + 4] * at.x + fgBone[o + 5] * at.y + fgBone[o + 6] * at.z + fgBone[o + 7] - mO.Y;
            float z = fgBone[o + 8] * at.x + fgBone[o + 9] * at.y + fgBone[o + 10] * at.z + fgBone[o + 11] - m3Rise;
            if (m3Leans)
            {
                Vector3 d = M3Unleaned(new Vector3(x, y, z) - m3LO);
                x = d.x; y = d.y; z = d.z;
            }
            return new Vector3((x * mDir.X + y * mDir.Y) / mU, (x * mSide.X + y * mSide.Y) / mU, z / mU);
        }

        Vector3 FigureOut(FigureMesh.Level l, int i)
        {
            int b = (l.Corners[i].W >= 0.5f ? l.Corners[i].A : l.Corners[i].B) * 12;
            Vector3 n = l.Out[i];
            return new Vector3(fgBone[b] * n.x + fgBone[b + 1] * n.y + fgBone[b + 2] * n.z, fgBone[b + 4] * n.x + fgBone[b + 5] * n.y + fgBone[b + 6] * n.z,
                fgBone[b + 8] * n.x + fgBone[b + 9] * n.y + fgBone[b + 10] * n.z).normalized;
        }

        Color FigureShade(int mat, float shade, Vector3 n)
        {
            Color c = fgCol[mat];
            if (!fgLit[mat])
                return c;
            c.r *= shade; c.g *= shade; c.b *= shade;
            msGloss = fgGloss[mat];
            return MsShade(c, n);
        }

        /// Each bone's place from its turn and its parent's, straight into the arena (as M3W).
        void FigureBones(FigureMesh m)
        {
            float gx = mDir.X * mU, gy = mDir.Y * mU, hx = mSide.X * mU, hy = mSide.Y * mU;
            for (int b = 0; b < m.Bones; b++)
            {
                int o = b * 12, r = b * 4;
                float x = fgRot[r], y = fgRot[r + 1], z = fgRot[r + 2], w = fgRot[r + 3];
                float r00 = 1f - 2f * (y * y + z * z), r01 = 2f * (x * y - z * w), r02 = 2f * (x * z + y * w);
                float r10 = 2f * (x * y + z * w), r11 = 1f - 2f * (x * x + z * z), r12 = 2f * (y * z - x * w);
                float r20 = 2f * (x * z - y * w), r21 = 2f * (y * z + x * w), r22 = 1f - 2f * (x * x + y * y);
                fgBone[o] = gx * r00 + hx * r10; fgBone[o + 1] = gx * r01 + hx * r11; fgBone[o + 2] = gx * r02 + hx * r12;
                fgBone[o + 4] = gy * r00 + hy * r10; fgBone[o + 5] = gy * r01 + hy * r11; fgBone[o + 6] = gy * r02 + hy * r12;
                fgBone[o + 8] = mU * r20; fgBone[o + 9] = mU * r21; fgBone[o + 10] = mU * r22;
                Vector3 h = m.Head[b];
                int s = b * 3, p = m.Parent[b] * 12;
                float px, py, pz, ax = h.x + fgSlide[s], ay = h.y + fgSlide[s + 1], az = h.z + fgSlide[s + 2];
                if (p < 0)
                {
                    px = mO.X + gx * ax + hx * ay; py = mO.Y + gy * ax + hy * ay; pz = mU * az + m3Rise;
                }
                else
                {   // (its parent's place carries its joint; the slide is in the body's frame)
                    px = fgBone[p] * h.x + fgBone[p + 1] * h.y + fgBone[p + 2] * h.z + fgBone[p + 3] + gx * fgSlide[s] + hx * fgSlide[s + 1];
                    py = fgBone[p + 4] * h.x + fgBone[p + 5] * h.y + fgBone[p + 6] * h.z + fgBone[p + 7] + gy * fgSlide[s] + hy * fgSlide[s + 1];
                    pz = fgBone[p + 8] * h.x + fgBone[p + 9] * h.y + fgBone[p + 10] * h.z + fgBone[p + 11] + mU * fgSlide[s + 2];
                }
                fgBone[o + 3] = px - (fgBone[o] * h.x + fgBone[o + 1] * h.y + fgBone[o + 2] * h.z);
                fgBone[o + 7] = py - (fgBone[o + 4] * h.x + fgBone[o + 5] * h.y + fgBone[o + 6] * h.z);
                fgBone[o + 11] = pz - (fgBone[o + 8] * h.x + fgBone[o + 9] * h.y + fgBone[o + 10] * h.z);
            }
            if (m3Leans)
                for (int o = 0; o < m.Bones * 12; o += 12)
                    for (int k = 0; k < 4; k++)
                    {
                        bool at = k == 3;  // (a place, about the feet; the others are ways)
                        Vector3 d = M3Leaned(new Vector3(fgBone[o + k] - (at ? mO.X : 0f), fgBone[o + 4 + k] - (at ? mO.Y : 0f), fgBone[o + 8 + k] - (at ? m3Rise : 0f)));
                        if (at)
                            d += m3LO;
                        fgBone[o + k] = d.x + (at ? mO.X : 0f); fgBone[o + 4 + k] = d.y + (at ? mO.Y : 0f); fgBone[o + 8 + k] = d.z + (at ? m3Rise : 0f);
                    }
        }
    }
}
