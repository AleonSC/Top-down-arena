using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Arena
{
    /// The kit's own solids (MsBlob, MsLimb, MsSpike, MsBox, MsHoop, MsBand) on the graphics card: one mesh there for all of them, GmSoMost copies of a plain grid
    /// and a plain box. A solid is a copy of it and six texels in its figure's pose: where it is, its colour, its sizes. Figures.shader's Solid makes the
    /// shape of them, so none of its corners is built or sent. Each shape is written twice, in Sculpt.cs and there: a change goes in both.
    /// What has no shape there (MsLathe, MsSheet, flat-faced ones) goes as its corners (GmSkin, GmQuad).
    public partial class ArenaApp
    {
        const int GmSoBall = 1, GmSoLimb = 2, GmSoSpike = 3, GmSoBox = 4, GmSoArc = 5, GmSoBand = 6;  // (Figures.shader's Solid)
        const int GmSoTexels = 6, GmSoMost = 64;  // a solid's texels, and how many of them one draw call takes

        Vector4[] gmSo = new Vector4[GmSoTexels * 64];
        int gmSoN;
        readonly List<GmSee> gmSoSolid = new List<GmSee>(), gmSoSee = new List<GmSee>();  // (From: its first texel)
        static readonly Mesh[] gmSoMesh = new Mesh[2];   // for a figure of a usual size, and close up

        /// Does the next solid go as a shape? (Flat faces, hewn, have their own corners.)
        bool GmShapes => gmOn && !msFlat && msFinish != 0;

        /// A solid round `o` (`centre`, in the part's frame (MsPart), what it's ordered by), its axes in the world as long as the shape takes them, `far` its furthest corner from `o`.
        void GmSolid(int kind, Vector3 centre, Vector3 o, Vector3 x, Vector3 y, Vector3 z, Vector4 sizes, float far, Rgba col, bool lit, bool edged = true)
        {
            Color own = MsBase(col);
            bool see = GmIsSee(own.a), edge = edged && msFinish == 2 && lit && own.a > 0.8f;
            gmSeeEdge |= see && edge;
            gmOwnEdge |= edge;
            if (gmSo.Length < gmSoN + GmSoTexels)
                System.Array.Resize(ref gmSo, gmSo.Length * 2);
            float order = GmOrder(MsAt(centre)), ox = o.x - mO.X, oy = o.y - mO.Y;
            int i = gmSoN;
            gmSo[i] = new Vector4(x.x, x.y, x.z, ox);
            gmSo[i + 1] = new Vector4(y.x, y.y, y.z, oy);
            gmSo[i + 2] = new Vector4(z.x, z.y, z.z, o.z);
            gmSo[i + 3] = own;
            gmSo[i + 4] = sizes;
            gmSo[i + 5] = new Vector4(kind, order, lit ? msGloss : -1f, edge ? 1f : 0f);
            gmSoN += GmSoTexels;
            (see ? gmSoSee : gmSoSolid).Add(new GmSee { Deep = order, From = i });
            gmReach = Mathf.Max(gmReach, Mathf.Sqrt(ox * ox + oy * oy + o.z * o.z) + far);
        }

        /// The figure's solids after its pose: the solid ones, then the see-through ones far to near.
        void GmSolidsEnd(MsKept k)
        {
            k.Shapes = gmSoSolid.Count; k.ShapesSee = gmSoSee.Count; k.ShapesAt = k.PoseN;
            k.Fine = msSeg > 1.2f ? 1 : 0;
            if (gmSoN == 0)
                return;
            if (k.Pose.Length < k.PoseN + gmSoN)
                System.Array.Resize(ref k.Pose, (k.PoseN + gmSoN) * 2);
            foreach (var s in gmSoSolid)
                GmSolidPut(k, s.From);
            gmSoSee.Sort(gmFarFirst);
            foreach (var s in gmSoSee)
                GmSolidPut(k, s.From);
        }

        void GmSolidPut(MsKept k, int from)
        {
            System.Array.Copy(gmSo, from, k.Pose, k.PoseN, GmSoTexels);
            k.PoseN += GmSoTexels;
        }

        /// `n` of a figure's solids, from its `from`th, in the pass `m` is set for; `edged`: with their edge.
        void GmSolidsDraw(MsKept k, int head, ref Matrix4x4 m, int from, int n, bool edged)
        {
            if (n == 0)
                return;
            if (gmSoMesh[k.Fine] == null)
                gmSoMesh[k.Fine] = k.Fine == 1 ? GmSolidMesh(11, 20) : GmSolidMesh(7, 12);
            for (; n > 0; from += GmSoMost, n -= GmSoMost)
            {
                m.m11 = head + GmHead + k.ShapesAt + from * GmSoTexels;
                Graphics.DrawMeshNow(gmSoMesh[k.Fine], m, Mathf.Min(n, GmSoMost) - 1 + (edged ? GmSoMost : 0));
            }
        }

        /// The mesh: each copy a grid of `rings` rings of `n` corners (the first again at the end) and a box with bevelled edges; its i-th submesh is the first i + 1 copies, and GmSoMost on, those with
        /// their edge: their corners once more (GmInk).
        static Mesh GmSolidMesh(int rings, int n)
        {
            var v = new List<Vector3>(); var way = new List<Vector3>(); var on = new List<Vector4>(); var ix = new List<int>();
            for (int copy = 0; copy < GmSoMost; copy++)
            {
                int first = v.Count;
                for (int k = 0; k < rings; k++)
                    for (int j = 0; j <= n; j++)
                    {
                        float a = MathX.Tau * (j % n) / n;
                        v.Add(new Vector3(Mathf.Cos(a), Mathf.Sin(a), k)); way.Add(new Vector3((float)j / n, rings, 0f)); on.Add(new Vector4(copy, -3f, 0f, 0f));
                    }
                for (int k = 0; k + 1 < rings; k++)
                    for (int j = 0; j < n; j++)
                    {
                        int a = first + k * (n + 1) + j, c = a + n + 2;
                        ix.Add(a); ix.Add(a + 1); ix.Add(c);
                        ix.Add(a); ix.Add(c); ix.Add(c - 1);
                    }
                // the box: a half in place of a one is that much short of the side, by the bevel
                for (int s = -1; s <= 1; s += 2)
                    for (int ax = 0; ax < 3; ax++)
                    {
                        Vector3 o = GmAxis(ax) * s, p = GmAxis((ax + 1) % 3) * 0.5f, q = GmAxis((ax + 2) % 3) * 0.5f;
                        GmBoxFace(v, way, on, ix, copy, 1f, o, o - p - q, o + p - q, o + p + q, o - p + q);
                        for (int t = -1; t <= 1; t += 2)
                        {
                            Vector3 e = GmAxis((ax + 1) % 3) * t;
                            GmBoxFace(v, way, on, ix, copy, 2f, o + e, o + e * 0.5f - q, o * 0.5f + e - q, o * 0.5f + e + q, o + e * 0.5f + q);
                            Vector3 u = GmAxis((ax + 2) % 3);
                            if (ax == 0)
                                for (int w = -1; w <= 1; w += 2)
                                {
                                    Vector3 last = (o + e) * 0.5f + u * w;
                                    GmBoxFace(v, way, on, ix, copy, 2f, o + e + u * w, o + e * 0.5f + u * (w * 0.5f), o * 0.5f + e + u * (w * 0.5f), last, last);
                                }
                        }
                    }
            }
            int n1 = v.Count, one = n1 / GmSoMost, each = ix.Count / GmSoMost, corners = n1 * 2;
            v.AddRange(v.ToArray()); way.AddRange(way.ToArray()); on.AddRange(on.ToArray());
            var white = new Color32[corners];
            var ink = new Vector4[corners];
            for (int i = 0; i < corners; i++)
            {
                white[i] = new Color32(255, 255, 255, 255);
                ink[i].w = i < n1 ? 0f : GmInk;
            }
            int faces = ix.Count;
            for (int copy = 0; copy < GmSoMost; copy++)
                for (int part = 0; part <= n1; part += n1)
                    for (int i = copy * each; i < (copy + 1) * each; i++)
                        ix.Add(ix[i] + part);
            const MeshUpdateFlags plain = MeshUpdateFlags.DontRecalculateBounds | MeshUpdateFlags.DontValidateIndices | MeshUpdateFlags.DontNotifyMeshUsers;
            var mesh = GmNewMesh();
            mesh.SetVertices(v.ToArray(), 0, corners); mesh.SetNormals(way.ToArray(), 0, corners); mesh.SetColors(white, 0, corners); mesh.SetUVs(0, on.ToArray(), 0, corners);
            mesh.SetUVs(1, ink, 0, corners);
            mesh.SetIndexBufferParams(ix.Count, IndexFormat.UInt32);
            mesh.SetIndexBufferData(ix.ToArray(), 0, 0, ix.Count, plain);
            mesh.subMeshCount = GmSoMost * 2;
            for (int i = 0; i < GmSoMost; i++)
            {
                mesh.SetSubMesh(i, new SubMeshDescriptor(0, each * (i + 1)) { vertexCount = one * (i + 1) }, plain);
                mesh.SetSubMesh(GmSoMost + i, new SubMeshDescriptor(faces, each * 2 * (i + 1)) { vertexCount = corners }, plain);
            }
            mesh.UploadMeshData(true);
            return mesh;
        }

        static Vector3 GmAxis(int i) => i == 0 ? Vector3.right : i == 1 ? Vector3.up : Vector3.forward;

        static void GmBoxFace(List<Vector3> v, List<Vector3> way, List<Vector4> on, List<int> ix, int copy, float part, Vector3 n, Vector3 a, Vector3 b, Vector3 c, Vector3 d)
        {
            int f = v.Count;
            v.Add(a); v.Add(b); v.Add(c); v.Add(d);
            for (int i = 0; i < 4; i++)
            {
                way.Add(n); on.Add(new Vector4(copy, -3f, 0f, part));
            }
            ix.Add(f); ix.Add(f + 1); ix.Add(f + 2); ix.Add(f); ix.Add(f + 2); ix.Add(f + 3);
        }
    }
}
