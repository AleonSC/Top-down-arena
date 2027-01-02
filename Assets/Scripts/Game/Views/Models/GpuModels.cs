using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Arena
{
    /// The 3D view's models posed and lit on the graphics card (Docs/ViewGpu.md; Assets/Resources/Shaders/Figures.shader). It stands behind the
    /// modelling kit, so every model built with it (MsBegin .. MsEnd) goes this way by itself: a model never has to know. Between the two,
    /// while `gmOn`, the kit's calls end here instead of making lit, sorted triangles:
    ///   BmDraw (a group made in Blender)      where it is, its bend and its colours now; the shape itself is on the card already
    ///   FigureDraw (a rig made in Blender)    its bones and its materials' colours now; the same
    ///   MsBlob, MsLimb, MsSpike, MsBox, ...   where it is, its sizes and colour now: the card makes the shape (GpuSolids.cs)
    ///   MsLathe, MsSheet, MsSkin, ...         its corners as built, sent with the figure: neither lit nor sorted here
    ///   a group bent by code (bmWarp)         the same: the bend is worked out here, but for those the shader knows (GpuBends.cs: cloth, robes, the
    ///                                         Devourer, the Hive Queen's sac), which are groups like any other with a few numbers more
    /// The card lights them and hides what's behind (its depth buffer), in the order the kit draws them in: a solid of the kit by its middle
    /// and its bias, Blender's faces each by its own place and bias. When this can't be used the kit draws as before (GmReady).
    public partial class ArenaApp
    {
        static bool viewPoseRead, viewPose, gmBroken;

        /// F1, World, "Models posed on the graphics card" (only with "3D view on the graphics card").
        internal static bool ViewPose
        {
            get
            {
                if (!viewPoseRead)
                {
                    viewPoseRead = true;
                    viewPose = PlayerPrefs.GetInt("view_pose", 1) != 0;
                }
                return viewPose;
            }
            set
            {
                viewPoseRead = true;
                viewPose = value;
                gmBroken = false;  // (another try)
                PlayerPrefs.SetInt("view_pose", value ? 1 : 0);
                PlayerPrefs.Save();
            }
        }

        internal static bool gmPixelLight;  // lit at each pixel; false: at each corner, as the kit does

        const int GmTexels = 5;    // a group's (three rows of its place, its bend, its colours and bias) and a colour's
        const int GmInkMost = 45000;  // indices: a mesh with more (a boss's) has its edge drawn by a call of its own, not with it: twice the corners would take too long to put together mid-fight
        const float GmInk = 16f;      // in a corner's edge.w: it's the edge's copy of that corner (Figures.shader)
        const int GmHeavy = 400;   // corners built here for a figure (no Blender model; cloth is the card's): over this it is built again only every few frames (MsAgain), as without the card

        bool gmPose;  // this frame's models are posed on the card (PvBegin)
        bool gmOn;    // the figure being built is (MsBegin .. MsEnd)
        Material gmMat;
        Texture2D gmTex;
        Vector4[] gmFrame = new Vector4[512 * 16];  // the frame's poses, as they go into gmTex
        int gmFrameN;

        // The figure being built: the corners made here, from its feet,
        Vector3[] gmP = new Vector3[8192], gmN = new Vector3[8192];
        Color[] gmC = new Color[8192];
        Vector4[] gmA = new Vector4[8192], gmE = new Vector4[8192];
        int gmV, gmFrom;
        int[] gmIx = new int[32768], gmSeeIx = new int[4096];
        int gmIxN, gmSeeN, gmSolids;
        readonly Vector4[] gmMids = new Vector4[8];  // the last solids built: their middles, their depths
        struct GmSee { public float Deep; public int From, Count; }  // a see-through solid: drawn after the rest, far to near
        readonly List<GmSee> gmSees = new List<GmSee>();
        static readonly System.Comparison<GmSee> gmFarFirst = (a, b) => a.Deep != b.Deep ? b.Deep.CompareTo(a.Deep) : a.From.CompareTo(b.From);
        // its groups and bones, its colours,
        Vector4[] gmGroups = new Vector4[1024], gmSets = new Vector4[1024];
        int gmGroupN, gmSetN, gmColoursAt;  // (gmColoursAt: the last colours in gmSets)
        GmTint gmLast;    // what the last colours were made for
        float gmAlpha;    // its opacity (-1: not asked yet)
        bool gmFaded;     // a whole group or material of it is see-through now
        bool gmSeeEdge, gmOwnEdge;  // a see-through solid of the kit has an edge; any of its solids has
        float gmReach;    // how far its groups and rigs are from its feet, at most
        // and the meshes on the card it is drawn with
        readonly List<BmPart> gmParts = new List<BmPart>();
        int gmPartsAt;
        readonly List<GmDraw> gmDraws = new List<GmDraw>();

        struct GmDraw { public GmMesh Mesh; public int At; }  // At: its first group's texel
        struct GmTint
        {
            public float White, Alpha, TintA;
            public Rgba Tint, Tone, Hot;
            public bool Made;
            public bool Is(GmTint o) => Made == o.Made && White == o.White && Alpha == o.Alpha && TintA == o.TintA && Same(Tint, o.Tint) && Same(Tone, o.Tone) && Same(Hot, o.Hot);
            static bool Same(Rgba a, Rgba b) => a.R == b.R && a.G == b.G && a.B == b.B && a.A == b.A;
        }

        /// Shapes on the card: some of Blender's groups in the order a figure draws them, or a rig at a fineness.
        sealed class GmMesh
        {
            public Mesh Mesh;
            public BmPart[] Parts;  // (a rig: none)
            public int Solid, See, Seen;  // its corners in the two submeshes; the frame it was last drawn
            public bool SeeEdge;            // some of its see-through faces have an edge
            public bool Inked;              // its edge is in it (GmSub)
            public float Reach;             // (a rig: how far its corners are from its origin at rest)
        }

        /// A Blender group's corners as the card takes them.
        internal sealed class GmShape
        {
            public Vector3[] V, N;
            public Color32[] C;
            public Vector4[] On, Edge;
            public int[] Solid, See;
            public int[] Ink, SolidInk, SeeInk;  // the corners of faces with an edge, and those faces, by their places in Ink
            public bool SeeEdge;
            public float Reach;  // how far its corners are from its origin, at most
            public float Wide, Ahead, Behind;  // and from its x axis; along that, each way
        }

        readonly Dictionary<ulong, List<GmMesh>> gmMade = new Dictionary<ulong, List<GmMesh>>();
        int gmSwept;

        static class GmId
        {
            internal static readonly int Pose = Shader.PropertyToID("_GmPose"), Right = Shader.PropertyToID("_GmRight"), Up = Shader.PropertyToID("_GmUp"),
                Ahead = Shader.PropertyToID("_GmAhead"), Light = Shader.PropertyToID("_GmLight"), Rim = Shader.PropertyToID("_GmRim");
        }

        bool GmReady()
        {
            if (!ViewPose || gmBroken || RenderTexture.active != null && RenderTexture.active.depth < 16)  // (no depth buffer to hide behind)
                return false;
            if (gmMat != null)
                return true;
            var shader = Resources.Load<Shader>("Shaders/Figures");
            if (shader == null || !shader.isSupported || !SystemInfo.SupportsTextureFormat(TextureFormat.RGBAFloat))
            {
                gmBroken = true;
                return false;
            }
            gmMat = new Material(shader) { hideFlags = HideFlags.HideAndDontSave };
            return true;
        }

        void GmBegin()
        {
            gmOn = true;
            gmV = gmIxN = gmSeeN = gmSolids = gmGroupN = gmSetN = 0;
            gmLast = default(GmTint);
            gmAlpha = -1f;
            gmFaded = gmSeeEdge = gmOwnEdge = false;
            gmRobeAt = gmWormAt = gmDragonAt = -1;
            gmReach = 0f;
            gmSees.Clear(); gmParts.Clear(); gmDraws.Clear();
            gmSoN = 0; gmSoSolid.Clear(); gmSoSee.Clear();
        }

        /// The figure's own opacity (a ghost while it spawns): what's fainter than that is a see-through part.
        bool GmIsSee(float a)
        {
            if (gmAlpha < 0f)
                gmAlpha = MsBase(Rgba.White).a;
            return a < 0.97f * gmAlpha;
        }

        // --- Solids built by the kit ------------------------------------------------------------------------------------------

        void GmRoom(int corners, int ix)
        {
            if (gmP.Length < gmV + corners)
            {
                int n = (gmV + corners) * 2;
                System.Array.Resize(ref gmP, n); System.Array.Resize(ref gmN, n); System.Array.Resize(ref gmC, n);
                System.Array.Resize(ref gmA, n); System.Array.Resize(ref gmE, n);
            }
            if (gmIx.Length < gmIxN + ix)
                System.Array.Resize(ref gmIx, (gmIxN + ix) * 2);
            if (gmSeeIx.Length < gmSeeN + ix)
                System.Array.Resize(ref gmSeeIx, (gmSeeN + ix) * 2);
        }

        void GmCorner(Vector3 p, Vector3 n, Color c, Vector3 edge, float gloss)
        {
            int i = gmV++;
            gmP[i].x = p.x - mO.X; gmP[i].y = p.y - mO.Y; gmP[i].z = p.z;
            gmN[i] = n;
            gmC[i] = c;
            gmE[i].x = edge.x; gmE[i].y = edge.y; gmE[i].z = edge.z; gmE[i].w = gloss;
        }

        void GmTri(bool see, int a, int b, int c)
        {
            if (see)
            {
                gmSeeIx[gmSeeN] = a; gmSeeIx[gmSeeN + 1] = b; gmSeeIx[gmSeeN + 2] = c;
                gmSeeN += 3;
                return;
            }
            gmIx[gmIxN] = a; gmIx[gmIxN + 1] = b; gmIx[gmIxN + 2] = c;
            gmIxN += 3;
        }

        int gmSeeFrom;
        void GmOpen()
        {
            gmFrom = gmV;
            gmSeeFrom = gmSeeN;
        }

        /// The solid is done: all its corners are ordered by its middle, a later one over an earlier one at the same place.
        void GmClose(Vector3 centre)
        {
            if (gmV == gmFrom)
                return;
            float order = GmOrder(centre);
            for (int i = gmFrom; i < gmV; i++)
            {
                gmA[i].x = -1f; gmA[i].y = order; gmA[i].z = 0f; gmA[i].w = 0f;
            }
            if (gmSeeN > gmSeeFrom)
                gmSees.Add(new GmSee { Deep = order, From = gmSeeFrom, Count = gmSeeN - gmSeeFrom });
        }

        /// How far off the next solid of the kit is ordered, round `centre`.
        float GmOrder(Vector3 centre)
        {
            float deep = -M3Depth(centre) - m3Bias * mU, order = deep - PvToCam(mO.X, mO.Y, 0f).z - 0.004f * gmSolids, over = 0.3f * mU;
            for (int i = Mathf.Max(0, gmSolids - gmMids.Length); i < gmSolids; i++)  // (round the same middle, a pupil in its eye: the later one shows)
            {
                Vector4 l = gmMids[i % gmMids.Length];
                float x = l.x - centre.x, y = l.y - centre.y, z = l.z - centre.z;
                if (x * x + y * y + z * z < over * over && l.w - order < over && l.w - order > -over)
                    order = l.w - over;
            }
            gmMids[gmSolids++ % gmMids.Length] = new Vector4(centre.x, centre.y, centre.z, order);
            return order;
        }

        /// MsSkin's, from msP and msN.
        void GmSkin(int rings, int n, Rgba col, Vector3 mid, bool lit, bool facet)
        {
            GmOpen();
            Color own = MsBase(col);
            bool see = GmIsSee(own.a), edge = msFinish == 2 && lit && own.a > 0.8f;
            gmSeeEdge |= see && edge;
            gmOwnEdge |= edge;
            float gloss = lit ? msGloss : -1f, speck = 0.0025f * mU * mU;
            GmRoom(rings * n * (facet ? 4 : 1), rings * n * 6);
            int first = gmV;
            if (!facet)
                for (int i = 0; i < rings * n; i++)
                    GmCorner(msP[i], msN[i], own, edge ? msN[i] : Vector3.zero, gloss);
            for (int k = 0; k + 1 < rings; k++)
            {
                bool pole0 = k == 0 && (msP[1] - msP[0]).sqrMagnitude < speck, pole1 = k == rings - 2 && (msP[(rings - 1) * n + 1] - msP[(rings - 1) * n]).sqrMagnitude < speck;
                for (int j = 0; j < n; j++)
                {
                    int j1 = j + 1 == n ? 0 : j + 1, a = k * n + j, b = k * n + j1, c = b + n, d = a + n;
                    Vector3 pa = msP[a], g = Vector3.Cross(msP[c] - pa, msP[d] - msP[b]);
                    if (Vector3.Dot(g, msN[a] + msN[c]) < 0f)
                        g = -g;
                    if (Vector3.Dot(g, pvCam - pa) <= 0f)
                        continue;  // (turned away: left out, as all of a solid is at nearly one depth and its far side would show through its near one)
                    if (facet)  // (a face at a time: its own way out)
                    {
                        g = g.normalized;
                        int f = gmV;
                        GmCorner(pa, g, own, edge ? msN[a] : Vector3.zero, gloss); GmCorner(msP[b], g, own, edge ? msN[b] : Vector3.zero, gloss);
                        GmCorner(msP[c], g, own, edge ? msN[c] : Vector3.zero, gloss); GmCorner(msP[d], g, own, edge ? msN[d] : Vector3.zero, gloss);
                        if (!pole1) GmTri(see, f, f + 2, f + 3);
                        if (!pole0) GmTri(see, f, f + 1, f + 2);
                        continue;
                    }
                    if (!pole1) GmTri(see, first + a, first + c, first + d);
                    if (!pole0) GmTri(see, first + a, first + b, first + c);
                }
            }
            GmClose(MsAt(mid));
        }

        /// A flat face with corners msP, `n` out of it; `edge`: its corners' ways out for the outline are in msN.
        void GmQuad(Vector3 n, Color own, bool lit, bool edge)
        {
            GmRoom(4, 6);
            bool see = GmIsSee(own.a);
            gmSeeEdge |= see && edge;
            gmOwnEdge |= edge;
            int f = gmV;
            for (int i = 0; i < 4; i++)
                GmCorner(msP[i], n, own, edge ? msN[i] : Vector3.zero, lit ? msGloss : -1f);
            GmTri(see, f, f + 1, f + 2);
            GmTri(see, f, f + 2, f + 3);
        }

        // --- Blender's groups -------------------------------------------------------------------------------------------------

        /// BmDraw's.
        void GmPart(BmPart p, float sx, float bias)
        {
            int kind = GmWarpKind();
            if (kind < 0)
            {
                GmWarped(p, sx, bias);
                return;
            }
            if (gmParts.Count == 0)
                gmPartsAt = gmGroupN;
            gmParts.Add(p);
            Vector3 o = MsW(bmO), x = MsTurn(bmX) * (sx * mU * bmScale), y = MsTurn(bmY) * (mU * bmScale), z = MsTurn(bmZ) * (mU * bmScale);
            int set = GmColours();
            GmGroupRoom(GmTexels);
            int g = gmGroupN;
            gmGroups[g] = new Vector4(x.x, y.x, z.x, o.x - mO.X);
            gmGroups[g + 1] = new Vector4(x.y, y.y, z.y, o.y - mO.Y);
            gmGroups[g + 2] = new Vector4(x.z, y.z, z.z, o.z);
            gmGroups[g + 3] = new Vector4(bmBend, bmBendX, bmBendZ, 0f);
            gmGroups[g + 4] = new Vector4(set, bias + m3Bias, mU, 0f);
            gmGroupN += GmTexels;
            if (kind > 0)
            {
                gmGroups[g + 3] = new Vector4(0f, 0f, 0f, GmWarpSet(kind, GmShapeOf(p), out float reach) + 1);  // (0: not bent)
                gmGroups[g + 4].w = kind;
                gmReach = Mathf.Max(gmReach, new Vector3(o.x - mO.X, o.y - mO.Y, o.z).magnitude + reach * Mathf.Max(1f, Mathf.Abs(sx)) * mU * bmScale);
                return;
            }
            float from = new Vector3(o.x - mO.X, o.y - mO.Y, o.z).magnitude, bent = bmBend != 0f ? 2f * Mathf.Sqrt(bmBendX * bmBendX + bmBendZ * bmBendZ) : 0f;
            gmReach = Mathf.Max(gmReach, from + (GmShapeOf(p).Reach + bent) * Mathf.Max(1f, Mathf.Abs(sx)) * mU * bmScale);
        }

        void GmGroupRoom(int more)
        {
            if (gmGroups.Length < gmGroupN + more)
                System.Array.Resize(ref gmGroups, (gmGroupN + more) * 2);
        }

        /// The colours of now: what bmTint, bmHot, the hit flash, a tint, a ghost and SetColor's own looks (stone, a shadow, a run draining out) make of
        /// a group's; a texel's place in gmSets, for what's lit, and the next for its own lights. Every one of them turns colours
        /// evenly, so what comes of black, red, green and blue says it all.
        int GmColours()
        {
            var now = new GmTint { White = mWhite, Alpha = mAlpha, TintA = mTintA, Tint = mTintCol, Tone = bmTint, Hot = bmHot, Made = true };
            if (!now.Is(gmLast))
            {
                gmLast = now;
                float how = GmIsSee(MsBase(Rgba.White).a) ? 3f : 1f;  // (this part of it fades by itself: see-through now)
                gmFaded |= how > 1f;
                gmColoursAt = gmSetN;
                GmSet(bmTint, how, default(Rgba));
                GmSet(Rgba.White, how, bmHot);
            }
            return gmColoursAt;
        }

        void GmSet(Rgba tone, float how, Rgba hot)
        {
            Color o = MsBase(new Rgba(0f, 0f, 0f, 1f)), r = MsBase(new Rgba(tone.R, 0f, 0f, 1f)), g = MsBase(new Rgba(0f, tone.G, 0f, 1f)), b = MsBase(new Rgba(0f, 0f, tone.B, 1f));
            GmSetAdd(new Vector4(r.r - o.r, g.r - o.r, b.r - o.r, o.r), new Vector4(r.g - o.g, g.g - o.g, b.g - o.g, o.g), new Vector4(r.b - o.b, g.b - o.b, b.b - o.b, o.b),
                new Vector4(o.a, 1f, how, 0f), new Vector4(hot.R, hot.G, hot.B, hot.A));
        }

        void GmSetAdd(Vector4 r, Vector4 g, Vector4 b, Vector4 how, Vector4 hot)
        {
            if (gmSets.Length < gmSetN + GmTexels)
                System.Array.Resize(ref gmSets, gmSets.Length * 2);
            gmSets[gmSetN] = r; gmSets[gmSetN + 1] = g; gmSets[gmSetN + 2] = b; gmSets[gmSetN + 3] = how; gmSets[gmSetN + 4] = hot;
            gmSetN += GmTexels;
        }

        /// A colour as the shader turns it by the colours at `set`.
        Color GmTurned(int set, Color32 of)
        {
            float r = of.r / 255f, g = of.g / 255f, b = of.b / 255f;
            Vector4 x = gmSets[set], y = gmSets[set + 1], z = gmSets[set + 2], hot = gmSets[set + 4];
            if (hot.w > 0f && r + g + b > 0.3f)
            {
                float k = hot.w * Mathf.Clamp01(1.75f - 1.6f * Mathf.Min(r, Mathf.Min(g, b)));
                r += (hot.x - r) * k; g += (hot.y - g) * k; b += (hot.z - b) * k;
            }
            return new Color(x.x * r + x.y * g + x.z * b + x.w, y.x * r + y.y * g + y.z * b + y.w, z.x * r + z.y * g + z.z * b + z.w, of.a / 255f * gmSets[set + 3].x);
        }

        /// A group whose corners code moves (bmWarp): posed here, the rest as the others'.
        void GmWarped(BmPart p, float sx, float bias)
        {
            var s = GmShapeOf(p);
            int n = s.V.Length, first = gmV, set = GmColours();
            gmOwnEdge = true;
            GmRoom(n, s.Solid.Length + s.See.Length);
            Vector3 o = MsW(bmO), x = MsTurn(bmX), y = MsTurn(bmY), z = MsTurn(bmZ);
            float big = mU * bmScale;
            for (int i = 0; i < n; i++)
            {
                Vector3 v = bmWarp(s.V[i], s.On[i].z), k = s.N[i], e = s.Edge[i];
                if (bmWarpWay != null)
                {
                    k = bmWarpWay(k); e = bmWarpWay(e);
                }
                float a = v.x * sx * big, b = v.y * big, h = v.z * big;
                GmCorner(new Vector3(o.x + x.x * a + y.x * b + z.x * h, o.y + x.y * a + y.y * b + z.y * h, o.z + x.z * a + y.z * b + z.z * h), x * k.x + y * k.y + z * k.z,
                    GmTurned(s.On[i].y < -1.5f ? set + GmTexels : set, s.C[i]), x * e.x + y * e.y + z * e.z, s.Edge[i].w);
                gmA[first + i] = new Vector4(-1f, 0f, 1f, (s.On[i].w + bias + m3Bias) * mU);
            }
            bool turned = Vector3.Dot(Vector3.Cross(x, y), z) < 0f;
            Vector3 cam = pvCam - new Vector3(mO.X, mO.Y, 0f);
            for (int i = 0; i < s.Solid.Length; i += 3)  // (a cloth's far side is as good as where its near one is: left out, or the two fight)
            {
                int a = first + s.Solid[i], b = first + s.Solid[i + 1], c = first + s.Solid[i + 2];
                if (GmFaces(a, b, c, cam) != turned)
                    GmTri(false, a, b, c);
            }
            if (s.See.Length == 0)
                return;
            int from = gmSeeN;
            float deep = 0f;
            for (int i = 0; i < s.See.Length; i += 3)
            {
                int a = first + s.See[i], b = first + s.See[i + 1], c = first + s.See[i + 2];
                if (GmFaces(a, b, c, cam) == turned)
                    continue;
                GmTri(true, a, b, c);
                deep += Vector3.Dot(gmP[a], pvFwd);
            }
            if (gmSeeN > from)
                gmSees.Add(new GmSee { Deep = deep / ((gmSeeN - from) / 3) - (bias + m3Bias) * mU, From = from, Count = gmSeeN - from });
        }

        /// Whether the face of those three corners looks at `cam`.
        bool GmFaces(int a, int b, int c, Vector3 cam)
        {
            Vector3 p = gmP[a], q = gmP[b], r = gmP[c];
            float ux = q.x - p.x, uy = q.y - p.y, uz = q.z - p.z, vx = r.x - p.x, vy = r.y - p.y, vz = r.z - p.z;
            return (uy * vz - uz * vy) * (cam.x - p.x) + (uz * vx - ux * vz) * (cam.y - p.y) + (ux * vy - uy * vx) * (cam.z - p.z) > 0f;
        }

        /// The group's corners as the card takes them; made once (ahead of time on another thread, for a model read there: BmModel.Ready).
        internal static GmShape GmShapeOf(BmPart p)
        {
            if (p.Shape != null)
                return p.Shape;
            var ink = new bool[p.Bias.Length];  // whether each face has an edge (paint and light have none: no lines in E)
            for (int i = 0; i < p.E.Length; i += 4)
            {
                ink[p.E[i + 2]] = true;
                if (p.E[i + 3] != 65535)
                    ink[p.E[i + 3]] = true;
            }
            var at = new Dictionary<long, int>();  // (a corner of faces with other biases, or with and without an edge, comes once for each)
            var from = new List<int>(p.V.Length); var bias = new List<float>(p.V.Length); var edged = new List<bool>(p.V.Length);
            bool seeEdge = false;
            var solid = new List<int>(p.T.Length); var see = new List<int>();
            for (int t = 0; t < p.Bias.Length; t++)
            {
                bool through = p.C[p.T[t * 3]].A < 0.995f || p.C[p.T[t * 3 + 1]].A < 0.995f || p.C[p.T[t * 3 + 2]].A < 0.995f;
                seeEdge |= through && ink[t];
                for (int q = t * 3; q < t * 3 + 3; q++)
                {
                    long key = p.T[q] | (long)Mathf.RoundToInt(p.Bias[t] * 10f + 128f) << 20 | (ink[t] ? 1L << 40 : 0L);
                    if (!at.TryGetValue(key, out int i))
                    {
                        at[key] = i = from.Count;
                        from.Add(p.T[q]); bias.Add(p.Bias[t]); edged.Add(ink[t]);
                    }
                    (through ? see : solid).Add(i);
                }
            }
            int n = from.Count;
            var s = new GmShape { V = new Vector3[n], N = new Vector3[n], C = new Color32[n], On = new Vector4[n], Edge = new Vector4[n], Solid = solid.ToArray(), See = see.ToArray(), SeeEdge = seeEdge };
            for (int i = 0; i < n; i++)
            {
                int c = from[i];
                Vector3 edge = p.N[c];
                for (int j = p.Next[c]; j != c; j = p.Next[j])
                    edge += p.N[j];
                if (edge.sqrMagnitude < 0.01f)
                    edge = p.N[c];
                if (edge.sqrMagnitude < 0.01f)  // (a sliver's corner has no way of its own; without one the shader would leave it out and pull its face to the middle)
                    edge = Vector3.forward;
                if (!edged[i])
                    edge = Vector3.zero;
                s.V[i] = p.V[c]; s.N[i] = p.N[c];
                s.C[i] = new Color32(GmByte(p.C[c].R), GmByte(p.C[c].G), GmByte(p.C[c].B), GmByte(p.C[c].A));
                s.On[i] = new Vector4(0f, p.Glow[c] ? -2f : -1f, p.W[c], bias[i]);
                s.Edge[i] = new Vector4(edge.x, edge.y, edge.z, p.Glow[c] ? -1f : p.Gloss[c]);
                s.Reach = Mathf.Max(s.Reach, p.V[c].magnitude);
                s.Wide = Mathf.Max(s.Wide, Mathf.Sqrt(p.V[c].y * p.V[c].y + p.V[c].z * p.V[c].z)); s.Ahead = Mathf.Max(s.Ahead, p.V[c].x); s.Behind = Mathf.Max(s.Behind, -p.V[c].x);
            }
            s.Ink = GmInkOf(s.Edge, s.Solid, s.See, out s.SolidInk, out s.SeeInk);
            return p.Shape = s;
        }

        /// The corners with an edge, and the faces of `solid` and `see` between them (a face has an edge at all its corners or at none).
        static int[] GmInkOf(Vector4[] edge, int[] solid, int[] see, out int[] solidInk, out int[] seeInk)
        {
            var at = new int[edge.Length];
            var ink = new List<int>(edge.Length);
            for (int i = 0; i < edge.Length; i++)
                if (edge[i].x != 0f || edge[i].y != 0f || edge[i].z != 0f)
                {
                    at[i] = ink.Count;
                    ink.Add(i);
                }
                else
                    at[i] = -1;
            solidInk = System.Array.ConvertAll(System.Array.FindAll(solid, i => at[i] >= 0), i => at[i]);
            seeInk = System.Array.ConvertAll(System.Array.FindAll(see, i => at[i] >= 0), i => at[i]);
            return ink.ToArray();
        }

        static byte GmByte(float v) => (byte)Mathf.Clamp(Mathf.RoundToInt(v * 255f), 0, 255);

        /// The groups drawn since the last rig as one mesh: a figure draws the same ones in the same order from frame to frame, and so do all of its kind.
        void GmPartsDone()
        {
            if (gmParts.Count == 0)
                return;
            ulong key = 14695981039346656037UL;
            foreach (var p in gmParts)
                key = (key ^ (uint)p.Id) * 1099511628211UL;
            if (!gmMade.TryGetValue(key, out var same))
                gmMade[key] = same = new List<GmMesh>(1);
            GmMesh made = null;
            foreach (var m in same)
                if (GmSameParts(m.Parts))
                    made = m;
            if (made == null)
                same.Add(made = GmJoined());
            gmDraws.Add(new GmDraw { Mesh = made, At = gmPartsAt });
            gmParts.Clear();
        }

        bool GmSameParts(BmPart[] of)
        {
            if (of.Length != gmParts.Count)
                return false;
            for (int i = 0; i < of.Length; i++)
                if (of[i] != gmParts[i])
                    return false;
            return true;
        }

        // what a mesh is put together in, for each one again (a boss's is some MB, and it has a new one whenever it shows other groups)
        Vector3[] gmJoinP = new Vector3[0], gmJoinN;
        Color32[] gmJoinC;
        Vector4[] gmJoinOn, gmJoinE;
        int[] gmJoinIx = new int[0];

        GmMesh GmJoined()
        {
            int n = 0, solid = 0, see = 0, ink = 0, solidInk = 0, seeInk = 0;
            bool seeEdge = false;
            foreach (var p in gmParts)
            {
                var s = GmShapeOf(p);
                n += s.V.Length; solid += s.Solid.Length; see += s.See.Length;
                ink += s.Ink.Length; solidInk += s.SolidInk.Length; seeInk += s.SeeInk.Length;
                seeEdge |= s.SeeEdge;
            }
            bool inked = solid + see <= GmInkMost;
            if (!inked)
                ink = solidInk = seeInk = 0;
            int all = n + ink, faces = solid + see + solidInk + seeInk;
            if (gmJoinP.Length < all)
            {
                int room = Mathf.NextPowerOfTwo(all);
                gmJoinP = new Vector3[room]; gmJoinN = new Vector3[room]; gmJoinC = new Color32[room]; gmJoinOn = new Vector4[room]; gmJoinE = new Vector4[room];
            }
            if (gmJoinIx.Length < faces)
                gmJoinIx = new int[Mathf.NextPowerOfTwo(faces)];
            Vector3[] v = gmJoinP, way = gmJoinN;
            var c = gmJoinC;
            Vector4[] on = gmJoinOn, edge = gmJoinE;
            var ix = gmJoinIx;
            int at = 0, to = n, a = solidInk, b = 0, d = solid + solidInk, e = d + see;  // (the faces' order: GmIndices)
            for (int g = 0; g < gmParts.Count; g++)
            {
                var s = GmShapeOf(gmParts[g]);
                s.V.CopyTo(v, at); s.N.CopyTo(way, at); s.C.CopyTo(c, at); s.On.CopyTo(on, at); s.Edge.CopyTo(edge, at);
                for (int i = 0; i < s.V.Length; i++)
                    on[at + i].x = g;
                foreach (int i in s.Solid) ix[a++] = at + i;
                foreach (int i in s.See) ix[d++] = at + i;
                if (inked)
                {
                    foreach (int i in s.SolidInk) ix[b++] = to + i;
                    foreach (int i in s.SeeInk) ix[e++] = to + i;
                    foreach (int i in s.Ink)
                    {
                        v[to] = v[at + i]; way[to] = way[at + i]; c[to] = c[at + i]; on[to] = on[at + i]; edge[to] = edge[at + i];
                        edge[to++].w = GmInk;
                    }
                }
                at += s.V.Length;
            }
            var mesh = GmNewMesh();
            mesh.SetVertices(v, 0, all); mesh.SetNormals(way, 0, all); mesh.SetColors(c, 0, all); mesh.SetUVs(0, on, 0, all); mesh.SetUVs(1, edge, 0, all);
            GmIndices(mesh, ix, solid, see, all, solidInk, seeInk, true);
            mesh.UploadMeshData(true);  // (it stays as it is: no copy kept here)
            return new GmMesh { Mesh = mesh, Parts = gmParts.ToArray(), Solid = solid, See = see, SeeEdge = seeEdge, Inked = inked };
        }

        static Mesh GmNewMesh() => new Mesh { indexFormat = IndexFormat.UInt32, hideFlags = HideFlags.HideAndDontSave };

        /// The faces in `ix`: the solid ones, the see-through ones and their edge's; the solid ones' edge's before them all (`first`), or between the two.
        /// Submeshes: GmSub; the last three only with `first`.
        static void GmIndices(Mesh mesh, int[] ix, int solid, int see, int corners, int solidInk = 0, int seeInk = 0, bool first = false)
        {
            const MeshUpdateFlags plain = MeshUpdateFlags.DontRecalculateBounds | MeshUpdateFlags.DontValidateIndices | MeshUpdateFlags.DontNotifyMeshUsers;
            int all = solid + solidInk + see + seeInk, at = first ? solidInk : 0;
            mesh.SetIndexBufferParams(all, IndexFormat.UInt32);
            mesh.SetIndexBufferData(ix, 0, 0, all, plain);
            mesh.subMeshCount = first ? 7 : 4;
            mesh.SetSubMesh(GmSub.Solid, new SubMeshDescriptor(at, solid) { vertexCount = corners }, plain);
            mesh.SetSubMesh(GmSub.See, new SubMeshDescriptor(solid + solidInk, see) { vertexCount = corners }, plain);
            mesh.SetSubMesh(GmSub.SolidEdged, new SubMeshDescriptor(0, solid + solidInk) { vertexCount = corners }, plain);
            mesh.SetSubMesh(GmSub.SeeEdged, new SubMeshDescriptor(solid + solidInk, see + seeInk) { vertexCount = corners }, plain);
            if (!first)
                return;
            mesh.SetSubMesh(GmSub.Both, new SubMeshDescriptor(at, solid + see) { vertexCount = corners }, plain);
            mesh.SetSubMesh(GmSub.BothEdged, new SubMeshDescriptor(at, solid + see + seeInk) { vertexCount = corners }, plain);
            mesh.SetSubMesh(GmSub.SolidEdge, new SubMeshDescriptor(0, solidInk) { vertexCount = corners }, plain);
        }

        /// A mesh's submeshes: its solid faces, its see-through ones, each with their edge; both kinds, those with the see-through ones' edge, and the solid ones' edge.
        static class GmSub { internal const int Solid = 0, See = 1, SolidEdged = 2, SeeEdged = 3, Both = 4, BothEdged = 5, SolidEdge = 6; }

        // --- Rigs -------------------------------------------------------------------------------------------------------------

        /// FigureDraw's: its bones are placed (FigureBones), its materials painted.
        void GmFigure(FigureMesh m, FigureMesh.Level l)
        {
            GmPartsDone();
            int set = gmSetN, at = gmGroupN;
            for (int i = 0; i < m.Mats.Length; i++)
            {
                Color c = fgCol[i];
                bool lit = fgLit[i];
                float how = (lit ? 1f : 0f) + (c.a > 0f && GmIsSee(c.a) ? 2f : 0f);
                gmFaded |= how >= 2f;
                GmSetAdd(lit ? new Vector4(c.r, 0f, 0f, 0f) : new Vector4(0f, 0f, 0f, c.r), lit ? new Vector4(0f, c.g, 0f, 0f) : new Vector4(0f, 0f, 0f, c.g),
                    lit ? new Vector4(0f, 0f, c.b, 0f) : new Vector4(0f, 0f, 0f, c.b), new Vector4(c.a, fgGloss[i], how, fgBias[i] * mU), default(Vector4));
            }
            GmGroupRoom(m.Bones * GmTexels);
            var rig = GmRig(l);
            for (int b = 0, q = 0; b < m.Bones; b++, q += 12)
            {
                gmGroups[gmGroupN] = new Vector4(fgBone[q], fgBone[q + 1], fgBone[q + 2], fgBone[q + 3] - mO.X);
                gmGroups[gmGroupN + 1] = new Vector4(fgBone[q + 4], fgBone[q + 5], fgBone[q + 6], fgBone[q + 7] - mO.Y);
                gmGroups[gmGroupN + 2] = new Vector4(fgBone[q + 8], fgBone[q + 9], fgBone[q + 10], fgBone[q + 11]);
                gmGroups[gmGroupN + 3] = default(Vector4);
                gmGroups[gmGroupN + 4] = new Vector4(set, 0f, 0f, 0f);
                gmGroupN += GmTexels;
                float far = new Vector3(fgBone[q + 3] - mO.X, fgBone[q + 7] - mO.Y, fgBone[q + 11]).magnitude, big = new Vector3(fgBone[q], fgBone[q + 4], fgBone[q + 8]).magnitude;
                gmReach = Mathf.Max(gmReach, far + rig.Reach * big);
            }
            gmDraws.Add(new GmDraw { Mesh = rig, At = at });
        }

        static readonly Dictionary<FigureMesh.Level, GmMesh> gmRigs = new Dictionary<FigureMesh.Level, GmMesh>();

        static GmMesh GmRig(FigureMesh.Level l)
        {
            if (gmRigs.TryGetValue(l, out var made))
                return made;
            var at = new Dictionary<int, int>();  // (a corner on two materials comes once for each)
            var from = new List<int>(l.Corners.Length); var mat = new List<int>(l.Corners.Length);
            var ix = new int[l.Tri.Length];
            for (int i = 0; i < ix.Length; i++)
            {
                int key = l.Tri[i] << 8 | l.Mat[i / 3];
                if (!at.TryGetValue(key, out int c))
                {
                    at[key] = c = from.Count;
                    from.Add(l.Tri[i]); mat.Add(l.Mat[i / 3]);
                }
                ix[i] = c;
            }
            int n = from.Count, all = n * 2, faces = ix.Length;  // (every corner has an edge: each comes again for it)
            float reach = 0f;
            var v = new Vector3[all]; var way = new Vector3[all]; var col = new Color[all]; var on = new Vector4[all]; var edge = new Vector4[all];
            for (int i = 0; i < n; i++)
            {
                var c = l.Corners[from[i]]; var o = l.Out[from[i]];
                reach = Mathf.Max(reach, c.P.magnitude);
                v[i] = v[n + i] = c.P; way[i] = way[n + i] = c.N;
                col[i] = col[n + i] = new Color(c.Shade, c.Shade, c.Shade, 1f);
                on[i] = on[n + i] = new Vector4(c.A, c.B, c.W, mat[i]);
                edge[i] = edge[n + i] = o.sqrMagnitude > 0.01f ? new Vector4(o.x, o.y, o.z, 1f) : new Vector4(c.N.x, c.N.y, c.N.z, 1f);
                edge[n + i].w = GmInk;
            }
            System.Array.Resize(ref ix, faces * 2);
            for (int i = 0; i < faces; i++)
            {
                ix[faces + i] = ix[i];
                ix[i] += n;
            }
            var mesh = GmNewMesh();
            mesh.SetVertices(v, 0, all); mesh.SetNormals(way, 0, all); mesh.SetColors(col, 0, all); mesh.SetUVs(0, on, 0, all); mesh.SetUVs(1, edge, 0, all);
            GmIndices(mesh, ix, faces, 0, all, faces, 0, true);
            mesh.UploadMeshData(true);
            return gmRigs[l] = new GmMesh { Mesh = mesh, Solid = faces, Reach = reach, Inked = true };
        }

        // --- The figure ---------------------------------------------------------------------------------------------------------

        /// MsEnd's: the figure's pose, meshes and own corners into `k`.
        void GmEnd(MsKept k)
        {
            GmPartsDone();
            GmIsSee(1f);
            k.Gm = true;
            k.Clear = gmAlpha;
            k.Ink = MsBase(msEdge);  // (as it is now: a tint of its own may be gone by the time it's drawn again)
            k.Heavy = gmV > GmHeavy;
            k.Draws.Clear();
            k.Draws.AddRange(gmDraws);
            k.Faded = gmFaded;
            k.OwnEdge = gmOwnEdge;
            k.SeeAny = gmFaded || gmSeeN > 0 || gmSoSee.Count > 0;
            k.SeeEdge = gmFaded || gmSeeEdge;
            foreach (var d in gmDraws)
            {
                k.SeeAny |= d.Mesh.See > 0;
                k.SeeEdge |= d.Mesh.SeeEdge;
            }
            k.PoseN = gmGroupN + gmSetN;
            if (k.Pose.Length < k.PoseN)
                k.Pose = new Vector4[k.PoseN * 2];
            for (int g = GmTexels - 1; g < gmGroupN; g += GmTexels)
            {
                gmGroups[g].x += GmHead + gmGroupN;  // (its colours, from the pose's start: after its head and the groups)
                if (gmGroups[g - 1].w > 0f)
                    gmGroups[g - 1].w += GmHead + gmGroupN - 1;  // (how its cloth hangs; never 0: the head is before it)
            }
            System.Array.Copy(gmGroups, k.Pose, gmGroupN);
            System.Array.Copy(gmSets, 0, k.Pose, gmGroupN, gmSetN);
            GmSolidsEnd(k);
            float r2 = gmReach * gmReach;
            for (int i = 0; i < gmV; i++)
            {
                float d2 = gmP[i].x * gmP[i].x + gmP[i].y * gmP[i].y + gmP[i].z * gmP[i].z;
                r2 = d2 > r2 ? d2 : r2;
            }
            k.Reach = Mathf.Sqrt(r2) + 13f * mU;  // (and the most a face's bias brings it nearer)
            k.Solid = gmIxN; k.See = 0; k.Inked = false;
            if (gmV > 0)
            {
                gmSees.Sort(gmFarFirst);
                int ink = k.OwnEdge && !k.Heavy ? GmOwnInk() : 0;  // (more corners than that: cheaper drawn twice than sent twice)
                k.Inked = ink > 0;
                if (gmIx.Length < gmIxN + ink + gmSeeN)
                    System.Array.Resize(ref gmIx, (gmIxN + ink + gmSeeN) * 2);
                foreach (var s in gmSees)
                {
                    System.Array.Copy(gmSeeIx, s.From, gmIx, k.Solid + ink + k.See, s.Count);
                    k.See += s.Count;
                }
                if (k.Card == null)
                    k.Card = Gl.NewMesh();
                k.Card.Clear();
                k.Card.SetVertices(gmP, 0, gmV); k.Card.SetNormals(gmN, 0, gmV); k.Card.SetColors(gmC, 0, gmV); k.Card.SetUVs(0, gmA, 0, gmV); k.Card.SetUVs(1, gmE, 0, gmV);
                GmIndices(k.Card, gmIx, k.Solid, k.See, gmV, ink);
            }
            gmOn = false;
        }

        int[] gmInkAt = new int[GmHeavy * 2];

        /// The edge's copies of the solid corners made here after them all, its faces after theirs: how many of those corners' places it adds to gmIx.
        int GmOwnInk()
        {
            int n = gmV, more = 0;
            GmRoom(n, gmIxN);
            if (gmInkAt.Length < n)
                gmInkAt = new int[n * 2];
            System.Array.Clear(gmInkAt, 0, n);
            for (int i = 0; i < gmIxN; i++)
            {
                int c = gmIx[i];
                Vector4 e = gmE[c];
                if (e.x == 0f && e.y == 0f && e.z == 0f)
                    continue;  // (so for all three of its face's corners)
                if (gmInkAt[c] == 0)
                {
                    gmInkAt[c] = gmV;
                    gmP[gmV] = gmP[c]; gmN[gmV] = gmN[c]; gmC[gmV] = gmC[c]; gmA[gmV] = gmA[c];
                    e.w = GmInk;
                    gmE[gmV++] = e;
                }
                gmIx[gmIxN + more++] = gmInkAt[c];
            }
            return more;
        }

        /// Room for `need` more in gmFrame, and where.
        int GmFrameRoom(int need)
        {
            if (gmFrame.Length < gmFrameN + need)
                System.Array.Resize(ref gmFrame, Mathf.NextPowerOfTwo((gmFrameN + need) / 512 + 1) * 512);
            return gmFrameN;
        }

        /// The figure into the frame, its feet at `at` (camera space), its pose with the frame's others.
        void GmDrawKept(MsKept k, Vector3 at)
        {
            if (k.Draws.Count == 0 && k.Solid + k.See + k.Shapes + k.ShapesSee == 0)
                return;
            int now = Time.frameCount;
            var hole = k.Hole == null ? null : PitBoxes(k.Hole);
            int need = GmHead + k.PoseN + (hole == null ? 0 : 1 + hole.Length);
            int head = GmFrameRoom(need);
            bool prop = pvPropNow || (pvMode == 3 && !pvEnemyLid);
            gmFrame[head] = new Vector4(msEye.x, msEye.y, msEye.z, msEdgeW);
            gmFrame[head + 1] = k.Ink;
            gmFrame[head + 2] = new Vector4(msH.x, msH.y, msH.z, 1f - PvLowOf(pvWallNow, prop));
            FlPut(head + 3, mO);  // the lights on it (FigureLight.cs)
            System.Array.Copy(k.Pose, 0, gmFrame, head + GmHead, k.PoseN);
            if (hole != null)  // (after its pose: the opening it's falling through)
            {
                int o = head + GmHead + k.PoseN;
                gmFrame[o] = new Vector4(hole.Length, 0f, 0f, 0f);
                foreach (var b in hole)
                    gmFrame[++o] = new Vector4(b.X0, b.Y0, b.X1, b.Y1);
            }
            gmFrameN += need;
            foreach (var d in k.Draws)
                d.Mesh.Seen = now;
            PvFigureRun(k, at, prop, head);
        }

        /// The groups' meshes no figure has drawn for a while (some seconds) go.
        void GmSweep(int now)
        {
            if (now - gmSwept < 300)
                return;
            gmSwept = now;
            foreach (var same in gmMade.Values)
                for (int i = same.Count - 1; i >= 0; i--)
                    if (now - same[i].Seen > 900)
                    {
                        Destroy(same[i].Mesh);
                        same.RemoveAt(i);
                    }
        }

        // --- Drawing (PvSend, ProjectionGpu.cs) -----------------------------------------------------------------------------------

        /// The frame's poses onto the card, and what all its figures share.
        void GmSetFrame()
        {
            int rows = gmFrame.Length / 512;
            if (gmTex == null || gmTex.height != rows)
            {
                if (gmTex != null)
                    Destroy(gmTex);
                gmTex = new Texture2D(512, rows, TextureFormat.RGBAFloat, false, true) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave };
                gmMat.SetTexture(GmId.Pose, gmTex);
            }
            gmTex.SetPixelData(gmFrame, 0, 0);
            gmTex.Apply(false, false);
            PvSetFrame(gmMat);
            gmMat.SetVector(GmId.Right, new Vector4(pvRight.x, pvRight.y, pvRight.z, 0f));
            gmMat.SetVector(GmId.Up, new Vector4(pvUp.x, pvUp.y, pvUp.z, 0f));
            gmMat.SetVector(GmId.Ahead, new Vector4(pvFwd.x, pvFwd.y, pvFwd.z, 0f));
            Vector3 l = pvLight;
            gmMat.SetVector(GmId.Light, new Vector4(l.x, l.y, l.z, MsLight));
            gmMat.SetVector(GmId.Rim, new Vector4(MsRimLight, gmPixelLight ? 1f : 0f, 0f, 0f));
            GL.Clear(true, false, Color.black);  // (the depth only)
        }

        /// Where a posed figure goes: drawn with the solid ones before all else, its see-through parts in their turn; a faint one all in its turn.
        void GmSort(PvPart p)
        {
            var f = pvFigs[p.Fig - 1];
            var k = f.Kept;
            bool low = gmFrame[f.Head + 2].w > 0f && pvCy + f.At.y / Mathf.Max(20f, f.At.z) * pvFocal < pvFadeY;
            if (k.Clear < 0.99f || !p.Look.Equals(default(Vector4)) || low)
            {
                pvParts.Add(p);
                return;
            }
            pvSolids.Add(p);
            p.See = true;
            if (k.SeeAny)
                pvParts.Add(p);
        }

        /// Where a figure stands, for the shader (Figures.shader's Vert).
        Matrix4x4 GmPlace(PvPart p, float slices, bool faint)
        {
            var f = pvFigs[p.Fig - 1];
            Vector2 span = new Vector2(f.At.z - f.Kept.Reach, f.At.z + f.Kept.Reach);  // (its slice spans the figure and no more: the finer it tells its parts apart)
            if (f.Join != 0 && pvJoinSpan.TryGetValue(f.Join, out Vector2 whole))
                span = whole;
            float far = 1f / span.y, near = 1f / Mathf.Max(20f, span.x);
            var m = Matrix4x4.identity;
            m.m00 = f.At.x; m.m01 = f.At.y; m.m02 = f.At.z;
            m.m10 = f.Head; m.m12 = p.Slice / slices; m.m13 = 1f / slices;
            m.m20 = f.Kept.Hole != null ? f.Head + GmHead + 2 + f.Kept.PoseN : f.Kept.Cut ? 1f : 0f; m.m21 = far; m.m22 = 1f / (near - far); m.m23 = faint ? 0f : 1f;
            return m;
        }

        /// A solid figure and its edge.
        void GmSendSolid(PvPart p, float slices)
        {
            var f = pvFigs[p.Fig - 1];
            var m = GmPlace(p, slices, false);
            PvUse(gmMat, 0, p.Look, p.Tint);
            m.m03 = 0f;
            foreach (var d in f.Kept.Draws)
                if (d.Mesh.Inked && d.Mesh.Solid > 0)
                {
                    m.m11 = f.Head + GmHead + d.At;
                    Graphics.DrawMeshNow(d.Mesh.Mesh, m, GmSub.SolidEdged);  // (its edge with it, at the back of its slice: all else of the figure covers it)
                }
            if (f.Kept.Inked && f.Kept.Solid > 0)
                Graphics.DrawMeshNow(f.Kept.Card, m, GmSub.SolidEdged);
            GmSolidsDraw(f.Kept, f.Head, ref m, 0, f.Kept.Shapes, f.Kept.OwnEdge);
            GmPass(f.Kept, f.Head, ref m, 0f, true);
            GmPass(f.Kept, f.Head, ref m, 1f, true);  // (after it: only where nothing of it is)
        }

        /// A figure's see-through parts; if it's faint all of it, its shape first.
        void GmSendRest(PvPart p, float slices)
        {
            var f = pvFigs[p.Fig - 1];
            var k = f.Kept;
            var m = GmPlace(p, slices, !p.See);
            if (!p.See)
            {
                PvUse(gmMat, 0, p.Look, p.Tint);
                GmPass(k, f.Head, ref m, 2f);
                GmPass(k, f.Head, ref m, 0f);
                GmPass(k, f.Head, ref m, 1f);
            }
            if (!k.SeeAny)
                return;
            PvUse(gmMat, 1, p.Look, p.Tint);
            GmPass(k, f.Head, ref m, 3f);
            if (!k.SeeEdge)
                return;
            PvUse(gmMat, 0, p.Look, p.Tint);
            if (GmOneSee(k, out var one))
            {
                m.m03 = 4f;
                m.m11 = f.Head + GmHead + one.At;
                Graphics.DrawMeshNow(one.Mesh.Mesh, m, k.Faded ? GmSub.BothEdged : GmSub.SeeEdged);
                if (k.Faded)
                    Graphics.DrawMeshNow(one.Mesh.Mesh, m, GmSub.SolidEdge);
                return;
            }
            GmPass(k, f.Head, ref m, 4f);
            GmPass(k, f.Head, ref m, 5f);
        }

        /// Whether all that's see-through of a figure is in one mesh that has its edge in it: then the shape and the edge go together. (Over two, the first one's
        /// edge would be drawn before the second's shape could hide it.)
        static bool GmOneSee(MsKept k, out GmDraw one)
        {
            one = default(GmDraw);
            if (k.See > 0 || k.ShapesSee > 0)
                return false;
            foreach (var d in k.Draws)
                if (k.Faded || d.Mesh.See > 0)
                {
                    if (one.Mesh != null)
                        return false;
                    one = d;
                }
            return one.Mesh != null && one.Mesh.Inked;
        }

        /// `rest`: but for the meshes with their edge in them, which are drawn already.
        void GmPass(MsKept k, int head, ref Matrix4x4 m, float mode, bool rest = false)
        {
            m.m03 = mode;
            bool see = mode >= 3f, solid = !see || k.Faded;  // (a group fading by itself is see-through with all its corners)
            foreach (var d in k.Draws)
            {
                if (rest && d.Mesh.Inked)
                    continue;
                m.m11 = head + GmHead + d.At;
                bool a = solid && d.Mesh.Solid > 0, b = see && d.Mesh.See > 0;
                if (a || b) Graphics.DrawMeshNow(d.Mesh.Mesh, m, a && b ? GmSub.Both : a ? GmSub.Solid : GmSub.See);
            }
            if ((mode == 1f || mode == 5f) && !k.OwnEdge)
                return;  // (a glow or two: nothing of them in that pass)
            if (!rest)
                GmSolidsDraw(k, head, ref m, see ? k.Shapes : 0, see ? k.ShapesSee : k.Shapes, false);
            if (!see && k.Solid > 0 && !(rest && k.Inked)) Graphics.DrawMeshNow(k.Card, m, GmSub.Solid);
            if (see && k.See > 0) Graphics.DrawMeshNow(k.Card, m, GmSub.See);
        }
    }
}
