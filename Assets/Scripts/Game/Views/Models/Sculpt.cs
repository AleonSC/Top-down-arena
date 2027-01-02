using System.Collections.Generic;
using UnityEngine;

namespace Arena
{
    /// The modelling kit for detailed figures in the camera views (Docs/Models3D.md): round, jointed and draped solids lit corner by
    /// corner, beside the plain boxes and cylinders of Solids.cs, sorted and drawn with them (M3Flush). In the body frame, like
    /// those: x along the facing, y to its right, z up, in units of mU.
    ///   MsBlob     an egg or ball               MsLimb   a rounded limb from a to b, its ends' radii apart
    ///   MsLathe    a body of stacked ovals (a robe, a torso, a hood, a helmet), each with its own middle and radii
    ///   MsBox      a box with bevelled edges    MsArm    two limbs bent at the elbow (or knee), from joint to hand
    ///   MsSheet    a strip of cloth, a wing     MsSpike  a horn, a blade's point    MsGlow   an unlit light (an eye, a lamp)
    /// Finishes (`msFinish`): 0 Facet (each face one flat shade), 1 Smooth (shaded across), 2 Neon (smooth, a lit edge in `msEdge`).
    /// Curves get fewer sides the smaller the figure is on screen (`msSeg`).
    public partial class ArenaApp
    {
        /// Sculpted figures stand in this view: enemies, minions, props and fixtures in every camera view (from the eye the flat
        /// cards showed a boss's top-down drawing on end: the Lich stood on its head). Players and deployables: the 3D view only.
        bool MsFigures => msOn && pvProject;

        int msFinish = 2;        // (Neon: the owner's pick, Dec 23)
        float msSeg = 1f;        // 0.5 (a speck) .. 1.6 (close up): how many sides a curve has
        float msTiny;            // solids thinner than this are left out: too small to see
        Rgba msEdge;             // Neon: the edge's colour
        float msEdgeW;           // and width, in the arena's units
        float msGloss = 0.25f;   // how hard the next solids shine (0 cloth .. 1 metal)
        Vector3 msH;             // halfway between the light and the eye
        Vector3 msEye;           // toward the camera, from the figure
        const float MsLight = 1.2f, MsRimLight = 0.3f, MsEdgeA = 0.75f;  // how brightly figures are lit, their cold rim and how solid their lit edge is: over the walls behind them, short of washing out their colours (Views/ThreeD/ThreeDLight.cs)
        const int MsCap = 40 * 25;
        readonly Vector3[] msP = new Vector3[MsCap], msN = new Vector3[MsCap];
        readonly Color[] msC = new Color[MsCap];
        readonly List<Color> m3Vc = new List<Color>(2048);     // the smooth faces' corner colours
        readonly List<Vector3> msInk = new List<Vector3>(2048);  // Neon: the figure grown by msEdgeW, drawn under it

        /// Start a figure at `at` facing (mDir, mSide), one body unit `u` long; `tall`: about its height. Then the solids, then MsEnd.
        void MsBegin(V2 at, float face, float u, Rgba edge, float tall = 50f)
        {
            V2.Axes(face, out mDir, out mSide);
            mO = at; mU = u;
            mAlpha = 1f; mWhite = 0f; mTintA = 0f;
            m3Rise = pvAloft;
            M3Begin();
            m3Vc.Clear(); msInk.Clear(); MsWhole();
            Vector3 c = new Vector3(at.X, at.Y, 25f * u);
            msEye = (pvCam - c).normalized;
            msH = (m3L + msEye).normalized;
            float px = pvFocal / Mathf.Max(20f, PvToCam(c.x, c.y, c.z).z) * u * tall;  // its height in pixels
            msSeg = px < 45f ? 0.42f : px < 80f ? 0.55f : px < 140f ? 0.8f : px < 240f ? 1.1f : 1.6f;
            msTiny = 0.022f * tall * 45f / Mathf.Max(20f, px);  // (under about a pixel across)
            msEdge = edge.WithAlpha(edge.A * MsEdgeA);
            msEdgeW = 1.5f * Mathf.Max(20f, PvToCam(c.x, c.y, c.z).z) / pvFocal * Mathf.Clamp(px / 60f, 0.8f, 1.8f);
            msGloss = 0.25f;
            if (gmPose)
                GmBegin();  // (posed and lit on the graphics card: GpuModels.cs)
        }

        bool msCast;   // the solids of Solids.cs asked for next are sculpted instead: bevelled, smooth, with an edge (between MsBegin and MsEnd)
        bool msPlain;  // the next boxes and sheets are lights: one flat colour, no edge

        /// A tube or cone with flat ends (a barrel).
        void MsTube(Vector3 a, Vector3 b, Vector3 ax, Vector3 u, Vector3 v, float ra, float rb, int sides, Rgba col, bool lit)
        {
            int n = MsN(Mathf.Max(8, sides)), k = 0;
            MsRing(ref k, n, a, u, v, 0.01f, -ax, 1f); MsRing(ref k, n, a, u, v, ra, -ax, 0.5f);
            MsRing(ref k, n, b, u, v, rb, ax, 0.5f); MsRing(ref k, n, b, u, v, 0.01f, ax, 1f);
            MsSkin(k, n, col, (a + b) * 0.5f, lit);
        }

        // Each figure's triangles from when it was last built, placed from its feet: a small one is built again only every few frames
        // and drawn from these in between.
        class MsKept
        {
            public Vector3[] P = new Vector3[2048];
            public Color[] C = new Color[2048];
            public int N, Frame, Seen, Phase;
            public float Face, Turn, White, Alpha;  // Turn: the camera's, as Face is the figure's
            public Vector3 LeanX, LeanZ;  // M3Lean's
            public float Aloft;           // pvAloft's
            public Mesh Card;    // the same on the graphics card (ProjectionGpu.cs)
            public bool Sent;    // up to date there
            public float Low;    // how much of it fades out at the bottom of the screen (there too)
            public bool Queued;  // in the frame being collected: not to be changed until that is drawn
            public bool Cut;     // it's partly under the floor (m3Rise below 0: a boss climbing out of it): only what's over it shows
            public PitGroup Hole;  // it's falling into this one: under the floor it shows through the opening (Projection/Holes.cs)
            // posed there (GpuModels.cs): the meshes it is drawn with, its pose, Card's corners (Solid, then See: the see-through ones), its opacity
            public bool Gm, Heavy, Faded, SeeAny, SeeEdge, OwnEdge, Inked;
            public readonly List<GmDraw> Draws = new List<GmDraw>();
            public Vector4[] Pose = new Vector4[256];
            public int PoseN, Solid, See;
            public int Shapes, ShapesSee, ShapesAt, Fine;  // its solids that are shapes there (GpuSolids.cs): how many, see-through ones after them, where in its pose, 1: close up
            public float Clear, Reach;  // (Reach: how far any of it is from its feet)
            public Color Ink;    // its edge's

            /// Room for `more` without growing on the way.
            public void Room(int more)
            {
                if (N + more <= P.Length)
                    return;
                System.Array.Resize(ref P, (N + more) * 2);
                System.Array.Resize(ref C, (N + more) * 2);
            }

            public void Add(Vector3 p, Color c)
            {
                if (N == P.Length)
                {
                    System.Array.Resize(ref P, N * 2);
                    System.Array.Resize(ref C, N * 2);
                }
                P[N] = p; C[N++] = c;
            }
        }
        readonly Dictionary<int, MsKept> msKept = new Dictionary<int, MsKept>();
        readonly Stack<MsKept> msFree = new Stack<MsKept>();
#pragma warning disable 0649
        internal static bool msKeepAll;  // no figure loses its hidden triangles (only Tools/Preview/ShotGpu.cs sets it, to compare)
        internal static bool msFine;     // Blender's shapes as fine as the graphics card draws them (the same)
#pragma warning restore 0649
        readonly List<MsKept> msLent = new List<MsKept>();  // built anew while still queued: free once the frame is drawn
        readonly List<int> msGone = new List<int>();
        int msSwept, msBuildFrame = -1, msBuilds, msDrawn, msCrowd;  // (this frame's builds and figures; the last frame's figures)

        Vector3 MsLeanX => m3Leans ? m3LX : Vector3.right;
        Vector3 MsLeanZ => m3Leans ? m3LZ : Vector3.forward;

        const int MsStandEvery = 10;
        bool msStands;  // the figure asked for next is a thing that stands still (a sealed door): built every MsStandEvery frames however big it is, sooner if its phase changes or you turn

        /// Whether the figure `id`, placed by MsBegin, can be drawn as it was last built (and is). Else build it, then MsEnd.
        bool MsAgain(int id, float face, int phase)
        {
            bool hero = id <= MsHeroIds;
            id += pwSalt;  // (a menu preview's: Views/ThreeD/PreviewPane.cs)
            int now = Time.frameCount;
            if (now - msSwept > 120)  // forget the figures not drawn lately
            {
                msSwept = now;
                msGone.Clear();
                foreach (var q in msKept)
                    if (now - q.Value.Seen > 120)
                        msGone.Add(q.Key);
                foreach (int g in msGone)
                {
                    msFree.Push(msKept[g]);
                    msKept.Remove(g);
                }
                GmSweep(now);
            }
            if (!msKept.TryGetValue(id, out var k))
                return false;
            if (now != msBuildFrame)
            {
                msBuildFrame = now;
                msCrowd = msDrawn;
                msDrawn = msBuilds = 0;
            }
            if (k.Gm != gmOn)
                return false;
            if (k.Gm && (hero || !k.Heavy))
                return false;  // (the graphics card poses it: every frame; a player's body always, or its arms and weapon, a figure of their own, move without it)
            msDrawn++;
            // a small one every 2 to 6 frames, the more of them the fewer; no more than its share of them in one frame
            int every = msSeg < 1f ? Mathf.Clamp(Mathf.CeilToInt(msCrowd / 8f), 2, 6) : msSeg < 1.5f && hero ? 2 : 1;  // (a player at a middling size too)
            if (every > 1 && msBuilds > msCrowd / every + 1)
                every *= 2;
            if (msStands)
                every = MsStandEvery;
            if (pwHeld.HasValue && k.Face != face)
                every = 1;  // (turned by hand in a menu: at once)
            float turned = Mathf.Min(Mathf.Cos(k.Face - face), Pv3D ? Mathf.Cos(k.Turn - camAng) : 1f);  // (either way round you see another side of it)
            bool same = now != k.Frame && now - k.Seen <= 1 && k.Phase == phase && Mathf.Abs(k.White - mWhite) < 0.12f && Mathf.Abs(k.Alpha - mAlpha) < 0.05f
                && (k.LeanX - MsLeanX).sqrMagnitude + (k.LeanZ - MsLeanZ).sqrMagnitude < 0.0009f && Mathf.Abs(k.Aloft - pvAloft) < 0.5f
                && (now - k.Frame < every && turned > 0.993f
                    || every > 1 && msBuilds > msCrowd / every && now - k.Frame < every * 2 && turned > 0.95f);  // (a mob turning all at once: its share of them now, the rest over the next frames)
            k.Seen = now;
            if (same)
            {
                MsDraw(k);
                gmOn = false;
            }
            else
                msBuilds++;
            return same;
        }

        /// The figure's solids far to near over its edge, kept and drawn.
        void MsEnd(int id, float face, int phase)
        {
            id += pwSalt;
            if (!msKept.TryGetValue(id, out var k) || k.Queued)
            {
                if (k != null)
                    msLent.Add(k);
                msKept[id] = k = msFree.Count > 0 ? msFree.Pop() : new MsKept();
            }
            k.N = 0; k.Sent = false; k.Face = face; k.Turn = camAng; k.Phase = phase; k.White = mWhite; k.Alpha = mAlpha; k.LeanX = MsLeanX; k.LeanZ = MsLeanZ; k.Aloft = pvAloft;
            k.Frame = k.Seen = Time.frameCount;
            k.Gm = gmOn;
            k.Hole = pvFallIn;
            k.Cut = m3Rise < 0f || k.Hole != null;
            if (gmOn)
            {
                GmEnd(k);
                MsDraw(k);
                return;
            }
            var at = new Vector3(mO.X, mO.Y, 0f);
            if (msInk.Count > 0)
            {
                var ink = MsBase(msEdge);
                for (int i = 0; i < msInk.Count; i++)
                    k.Add(msInk[i] - at, ink);
            }
            bool blender = bmTn > 0;
            if (blender)
                BmSorted(k);  // (a figure made in Blender: BlenderModel.cs)
            else
            {
                m3Solids.Sort(msFarFirst);
                foreach (var s in m3Solids)
                    MsKeep(k, s, at);
            }
            m3Solids.Clear();
            if (k.Hole != null)
                PvCutKept(k);
            else if (k.Cut)
                MsCut(k);
            if (msSeg < 1f && !pvGpu && !msKeepAll)  // (the graphics card draws over them in no time)
                MsHidden(k, blender);
            MsDraw(k);
        }

        /// Cuts a figure's triangles off at the floor, as Figures.shader does for one posed on the graphics card.
        static void MsCut(MsKept k)
        {
            int n = k.N, kept = 0;
            var p = new Vector3[4]; var c = new Color[4];
            var over = new List<KeyValuePair<Vector3, Color>>();  // (what's left of the ones that are cut)
            for (int i = 0; i + 2 < n; i += 3)
            {
                int up = (k.P[i].z >= 0f ? 1 : 0) + (k.P[i + 1].z >= 0f ? 1 : 0) + (k.P[i + 2].z >= 0f ? 1 : 0);
                if (up == 0)
                    continue;
                int m = 0;
                for (int j = 0; j < 3; j++)
                {
                    int a = i + j, b = i + (j + 1) % 3;
                    if (k.P[a].z >= 0f)
                    {
                        p[m] = k.P[a]; c[m++] = k.C[a];
                    }
                    if (k.P[a].z >= 0f != k.P[b].z >= 0f)
                    {
                        float f = k.P[a].z / (k.P[a].z - k.P[b].z);
                        p[m] = Vector3.Lerp(k.P[a], k.P[b], f); c[m++] = Color.Lerp(k.C[a], k.C[b], f);
                    }
                }
                for (int j = 1; j + 1 < m; j++)
                {
                    over.Add(new KeyValuePair<Vector3, Color>(p[0], c[0])); over.Add(new KeyValuePair<Vector3, Color>(p[j], c[j])); over.Add(new KeyValuePair<Vector3, Color>(p[j + 1], c[j + 1]));
                }
            }
            k.N = 0;
            k.Room(over.Count);
            foreach (var q in over)
            {
                k.P[kept] = q.Key; k.C[kept++] = q.Value;
            }
            k.N = kept;
        }

        /// One solid's triangles into `k`, from the figure's feet.
        void MsKeep(MsKept k, M3Solid s, Vector3 at)
        {
            for (int f = s.F0; f < s.F0 + s.FN; f++)
            {
                var q = m3Faces[f];
                for (int i = 1; i + 1 < q.N; i++)
                {
                    k.Add(m3W[q.P0] - at, m3Vc[q.C0]);
                    k.Add(m3W[q.P0 + i] - at, m3Vc[q.C0 + i]);
                    k.Add(m3W[q.P0 + i + 1] - at, m3Vc[q.C0 + i + 1]);
                }
            }
        }

        const int MsGrid = 112;  // pixels across, round the figure's middle
        readonly bool[] msCover = new bool[MsGrid * MsGrid];
        readonly float[] msCoverDeep = new float[MsGrid * MsGrid];
        bool[] msShown = new bool[4096];

        /// Drops a small figure's triangles that nearer ones cover (the edge inside its outline, limbs behind its body): from the
        /// nearest back, each marks the pixels it fills, and one that fills none of its own goes (its corners on marked pixels too).
        /// The edge comes last and marks nothing, so its corners and middle are enough.
        /// A figure from Blender has faces finer than a pixel: those go only when what covers them is well in front (`bmKeptDeep`),
        /// not for a neighbour on the same surface, which would leave pinholes.
        void MsHidden(MsKept k, bool blender)
        {
            System.Array.Clear(msCover, 0, msCover.Length);
            if (msShown.Length < k.N / 3)
                msShown = new bool[k.N / 3 + 1024];
            Vector3 mid = PvToCam(mO.X, mO.Y, 26f * mU);
            float f = pvFocal / Mathf.Max(20f, mid.z), half = MsGrid * 0.5f;
            Vector3 r = pvRight * f, u = pvUp * f;
            float lift = -26f * mU * u.z;
            int ink = blender ? 0 : msInk.Count;  // (kept first: MsEnd)
            for (int i = k.N - 3; i >= 0; i -= 3)
            {
                Vector3 a = k.P[i], b = k.P[i + 1], c = k.P[i + 2];
                float ax = a.x * r.x + a.y * r.y + half, ay = a.x * u.x + a.y * u.y + a.z * u.z + lift + half;
                float bx = b.x * r.x + b.y * r.y + half, by = b.x * u.x + b.y * u.y + b.z * u.z + lift + half;
                float cx = c.x * r.x + c.y * r.y + half, cy = c.x * u.x + c.y * u.y + c.z * u.z + lift + half;
                if (i < ink)
                {
                    msShown[i / 3] = !(MsMarked(ax, ay) && MsMarked(bx, by) && MsMarked(cx, cy) && MsMarked((ax + bx + cx) / 3f, (ay + by + cy) / 3f));
                    continue;
                }
                float deep = blender ? bmKeptDeep[i / 3] : 0f, over = blender ? deep + 3f * mU : float.MinValue;
                bool shown = !(MsCovered(ax, ay, over) && MsCovered(bx, by, over) && MsCovered(cx, cy, over)), solid = k.C[i].a >= 0.95f;
                float area = (bx - ax) * (cy - ay) - (by - ay) * (cx - ax);
                if (area < 0f)
                {
                    float q = bx; bx = cx; cx = q;
                    q = by; by = cy; cy = q;
                }
                int x0 = Mathf.Max(0, (int)Mathf.Min(ax, Mathf.Min(bx, cx))), x1 = Mathf.Min(MsGrid - 1, (int)Mathf.Max(ax, Mathf.Max(bx, cx)));
                int y0 = Mathf.Max(0, (int)Mathf.Min(ay, Mathf.Min(by, cy))), y1 = Mathf.Min(MsGrid - 1, (int)Mathf.Max(ay, Mathf.Max(by, cy)));
                // (each edge's side at the first pixel, and its step a pixel across and down)
                float e0x = ay - by, e0y = bx - ax, e1x = by - cy, e1y = cx - bx, e2x = cy - ay, e2y = ax - cx, sx = x0 + 0.5f, sy = y0 + 0.5f;
                float w0 = e0y * (sy - ay) + e0x * (sx - ax), w1 = e1y * (sy - by) + e1x * (sx - bx), w2 = e2y * (sy - cy) + e2x * (sx - cx);
                for (int y = y0; y <= y1; y++, w0 += e0y, w1 += e1y, w2 += e2y)
                {
                    float v0 = w0, v1 = w1, v2 = w2;
                    int at = y * MsGrid + x0;
                    for (int x = x0; x <= x1; x++, at++, v0 += e0x, v1 += e1x, v2 += e2x)
                        if (v0 >= 0f && v1 >= 0f && v2 >= 0f && !msCover[at])
                        {
                            shown = true;
                            msCover[at] = solid;
                            msCoverDeep[at] = deep;
                        }
                }
                msShown[i / 3] = shown;
            }
            int n = 0;
            for (int i = 0; i < k.N; i += 3)
                if (msShown[i / 3])
                {
                    if (n != i)
                        for (int j = 0; j < 3; j++)
                        {
                            k.P[n + j] = k.P[i + j];
                            k.C[n + j] = k.C[i + j];
                        }
                    n += 3;
                }
            k.N = n;
        }

        bool MsMarked(float x, float y) => x >= 0f && y >= 0f && x < MsGrid && y < MsGrid && msCover[(int)y * MsGrid + (int)x];

        bool MsCovered(float x, float y, float over)
        {
            if (x < 0f || y < 0f || x >= MsGrid || y >= MsGrid)
                return false;
            int at = (int)y * MsGrid + (int)x;
            return msCover[at] && msCoverDeep[at] > over;
        }

        static readonly System.Comparison<M3Solid> msFarFirst = (a, b) => a.Depth != b.Depth ? a.Depth.CompareTo(b.Depth) : a.Order.CompareTo(b.Order);

        void MsDraw(MsKept k)
        {
            if (k.Gm && pvMode != 2)
                GmDrawKept(k, PvToCam(mO.X, mO.Y, 0f));
            if (k.N == 0 || pvMode == 2)
                return;
            if (pvGpu)
                PvFigureGpu(k, PvToCam(mO.X, mO.Y, 0f));
            else
                PvFigure(k.P, k.C, k.N, PvToCam(mO.X, mO.Y, 0f));
        }

        int MsN(int full) => Mathf.Clamp(Mathf.RoundToInt(full * msSeg), 5, 24);

        /// A corner's colour: soft light from the upper left, cool shade, a shine, and a cold rim where it turns from the camera.
        Color MsShade(Color c, Vector3 n)
        {
            float d = n.x * m3L.x + n.y * m3L.y + n.z * m3L.z, w = 0.5f + 0.5f * d;
            float s = (0.34f + 0.82f * w * w + 0.06f * n.z) * MsLight, cool = (1f - w) * 0.05f;
            float turn = 1f - (n.x * msEye.x + n.y * msEye.y + n.z * msEye.z);
            turn = turn > 1f ? 1f : turn;
            float rim = turn * turn * turn * MsRimLight, shine = 0f;
            float hi = n.x * msH.x + n.y * msH.y + n.z * msH.z;
            if (hi > 0.7f)
            {
                hi *= hi; hi *= hi; hi *= hi; hi *= hi;
                shine = msGloss * hi * 0.75f;
            }
            float r = c.r * s + rim * 0.45f + shine, g = c.g * s + rim * 0.55f + shine + cool * 0.4f, b = c.b * s + rim * 0.8f + shine + cool;
            c.r = r > 1f ? 1f : r; c.g = g > 1f ? 1f : g; c.b = b > 1f ? 1f : b;
            return c;
        }

        Color MsBase(Rgba col)
        {
            var keep = glCur;
            SetColor(Mc(col));
            var c = glCur;
            glCur = keep;
            return c;
        }

        /// msP and msN hold `rings` rings of `n` corners (world places, ways out): the faces between them, as one solid round `mid`.
        void MsSkin(int rings, int n, Rgba col, Vector3 mid, bool lit = true, bool flat = false)
        {
            bool facet = flat || msFlat || msFinish == 0;
            if (gmOn)
            {
                GmSkin(rings, n, col, mid, lit, facet);
                return;
            }
            M3Open(out int f0);
            Color own = MsBase(col);
            if (!facet)
                for (int i = 0; i < rings * n; i++)
                    msC[i] = lit ? MsShade(own, msN[i]) : own;
            float speck = 0.0025f * mU * mU;
            for (int k = 0; k + 1 < rings; k++)
            {
                bool pole0 = k == 0 && (msP[1] - msP[0]).sqrMagnitude < speck, pole1 = k == rings - 2 && (msP[(rings - 1) * n + 1] - msP[(rings - 1) * n]).sqrMagnitude < speck;
                for (int j = 0; j < n; j++)
                {
                    int j1 = j + 1 == n ? 0 : j + 1;
                    int a = k * n + j, b = k * n + j1, c = b + n, d = a + n;
                    Vector3 pa = msP[a], pb = msP[b], pc = msP[c], pd = msP[d], na = msN[a], nc = msN[c];
                    float ux = pc.x - pa.x, uy = pc.y - pa.y, uz = pc.z - pa.z, vx = pd.x - pb.x, vy = pd.y - pb.y, vz = pd.z - pb.z;
                    float gx = uy * vz - uz * vy, gy = uz * vx - ux * vz, gz = ux * vy - uy * vx;
                    float side = gx * (na.x + nc.x) + gy * (na.y + nc.y) + gz * (na.z + nc.z);
                    float front = gx * (pvCam.x - pa.x) + gy * (pvCam.y - pa.y) + gz * (pvCam.z - pa.z);
                    msOn4[a] = side < 0f ? front < 0f : front > 0f;
                    if (!msOn4[a])
                        continue;  // (turned away)
                    if (facet)
                    {
                        Color one = lit ? MsShade(own, new Vector3(gx, gy, gz).normalized * (side < 0f ? -1f : 1f)) : own;
                        msC[a] = msC[b] = msC[c] = msC[d] = one;
                    }
                    if (pole0) MsPut(a, c, d);
                    else if (pole1) MsPut(a, b, c);
                    else MsPut(a, b, c, d);
                }
            }
            if (msFinish == 2 && lit && own.a > 0.8f)  // the edge: a ribbon out from each line where its shown side meets its hidden one
                for (int k = 0; k + 1 < rings; k++)
                    for (int j = 0; j < n; j++)
                    {
                        int a = k * n + j;
                        if (!msOn4[a])
                            continue;
                        int j1 = j + 1 == n ? 0 : j + 1, b = k * n + j1;
                        if (!msOn4[b]) MsRim(b, b + n);
                        if (!msOn4[k * n + (j == 0 ? n - 1 : j - 1)]) MsRim(a, a + n);
                        if (k > 0 && !msOn4[a - n]) MsRim(a, b);
                        if (k + 2 < rings && !msOn4[a + n]) MsRim(a + n, b + n);
                    }
            M3Close(f0, MsAt(mid));
        }

        bool msFlat;  // (true: what's built next in flat faces, hewn)
        readonly bool[] msOn4 = new bool[MsCap];  // the faces turned to the camera, by their first corner

        void MsPut(int a, int b, int c, int d = -1)
        {
            m3Faces.Add(new M3Face { P0 = m3W.Count, N = d < 0 ? 3 : 4, Smooth = true, C0 = m3Vc.Count });
            m3W.Add(msP[a]); m3W.Add(msP[b]); m3W.Add(msP[c]);
            m3Vc.Add(msC[a]); m3Vc.Add(msC[b]); m3Vc.Add(msC[c]);
            if (d < 0)
                return;
            m3W.Add(msP[d]);
            m3Vc.Add(msC[d]);
        }

        void MsRim(int a, int b)
        {
            Vector3 p = msP[a], q = msP[b], r = q + msN[b] * msEdgeW, s = p + msN[a] * msEdgeW;
            msInk.Add(p); msInk.Add(q); msInk.Add(r); msInk.Add(p); msInk.Add(r); msInk.Add(s);
        }

        /// The edge behind a flat four-cornered face: all of it, grown.
        void MsRim4()
        {
            Vector3 p = msP[0] + msN[0] * msEdgeW, q = msP[1] + msN[1] * msEdgeW, r = msP[2] + msN[2] * msEdgeW, s = msP[3] + msN[3] * msEdgeW;
            msInk.Add(p); msInk.Add(q); msInk.Add(r); msInk.Add(p); msInk.Add(r); msInk.Add(s);
        }

        // A part's own frame (a head, a leaning torso, an abdomen): MsPart sets it, MsWhole goes back to the body's
        Vector3 msFo = Vector3.zero, msFx = Vector3.right, msFy = Vector3.up, msFz = Vector3.forward;

        /// The next solids are in a part's frame: its origin, then pitched (nose down +), turned (toward its right +) and rolled, in radians.
        void MsPart(Vector3 at, float pitch, float yaw = 0f, float roll = 0f)
        {
            float cp = Mathf.Cos(pitch), sp = Mathf.Sin(pitch), cy = Mathf.Cos(yaw), sy = Mathf.Sin(yaw), cr = Mathf.Cos(roll), sr = Mathf.Sin(roll);
            msFo = at;
            msFx = new Vector3(cp * cy, cp * sy, -sp);
            Vector3 y0 = new Vector3(-sy, cy, 0f), z0 = new Vector3(sp * cy, sp * sy, cp);
            msFy = y0 * cr + z0 * sr;
            msFz = z0 * cr - y0 * sr;
        }

        void MsWhole() { msFo = Vector3.zero; msFx = Vector3.right; msFy = Vector3.up; msFz = Vector3.forward; }

        /// A part's point in the body frame, and in the world.
        Vector3 MsAt(Vector3 p) => msFo + msFx * p.x + msFy * p.y + msFz * p.z;
        Vector3 MsW(Vector3 p) => M3W(MsAt(p));
        /// A part's unit direction in the world (its length kept).
        Vector3 MsTurn(Vector3 n) => M3N(msFx * n.x + msFy * n.y + msFz * n.z);

        static readonly float[][] msCosOf = new float[25][], msSinOf = new float[25][];
        static float[] MsCos(int n)
        {
            if (msCosOf[n] == null)
            {
                msCosOf[n] = new float[n]; msSinOf[n] = new float[n];
                for (int j = 0; j < n; j++)
                {
                    msCosOf[n][j] = Mathf.Cos(MathX.Tau * j / n);
                    msSinOf[n][j] = Mathf.Sin(MathX.Tau * j / n);
                }
            }
            return msCosOf[n];
        }
        static float[] MsSin(int n) { MsCos(n); return msSinOf[n]; }

        Vector3 MsDir(Vector3 n) => M3N(msFx * n.x + msFy * n.y + msFz * n.z).normalized;

        /// An egg round c, its half axes along (ax, ay, az).
        void MsBlob(Vector3 c, Vector3 ax, Vector3 ay, Vector3 az, float rx, float ry, float rz, Rgba col, bool lit = true)
        {
            if (rx < msTiny && ry < msTiny)
                return;
            int n = MsN(12), rings = Mathf.Clamp(Mathf.RoundToInt(6f * msSeg) + 1, 4, 11);
            Vector3 o = MsW(c), X = MsTurn(ax), Y = MsTurn(ay), Z = MsTurn(az);
            if (GmShapes)
            {
                GmSolid(GmSoBall, c, o, X * (rx * mU), Y * (ry * mU), Z * (rz * mU), default(Vector4), Mathf.Max(rx, Mathf.Max(ry, rz)) * mU, col, lit);
                return;
            }
            float sx = rx * mU, sy = ry * mU, sz = rz * mU, ix = 1f / rx, iy = 1f / ry, iz = 1f / rz;
            float[] cu = MsCos(n), su = MsSin(n);
            for (int k = 0, i = 0; k < rings; k++)
            {
                float v = -Mathf.PI / 2f + Mathf.PI * k / (rings - 1), cv = Mathf.Cos(v), sv = Mathf.Sin(v);
                float zx = o.x + Z.x * sv * sz, zy = o.y + Z.y * sv * sz, zz = o.z + Z.z * sv * sz, nz = sv * iz;
                for (int j = 0; j < n; j++, i++)
                {
                    float x = cu[j] * cv, y = su[j] * cv, px = x * sx, py = y * sy;
                    msP[i].x = zx + X.x * px + Y.x * py; msP[i].y = zy + X.y * px + Y.y * py; msP[i].z = zz + X.z * px + Y.z * py;
                    float nx = x * ix, ny = y * iy, q = 1f / (float)System.Math.Sqrt(nx * nx + ny * ny + nz * nz);
                    nx *= q; ny *= q; q *= nz;
                    msN[i].x = X.x * nx + Y.x * ny + Z.x * q; msN[i].y = X.y * nx + Y.y * ny + Z.y * q; msN[i].z = X.z * nx + Y.z * ny + Z.z * q;
                }
            }
            MsSkin(rings, n, col, c, lit);
        }

        void MsBlob(float x, float y, float z, float rx, float ry, float rz, Rgba col) =>
            MsBlob(new Vector3(x, y, z), Vector3.right, Vector3.up, Vector3.forward, rx, ry, rz, col);

        void MsGlow(float x, float y, float z, float rx, float ry, float rz, Rgba col) =>
            MsBlob(new Vector3(x, y, z), Vector3.right, Vector3.up, Vector3.forward, rx, ry, rz, col, false);

        /// A limb from a to b with rounded ends.
        void MsLimb(Vector3 a, Vector3 b, float ra, float rb, Rgba col, int sides = 9)
        {
            Vector3 ax = b - a;
            float len = ax.magnitude;
            if (len < 1e-3f || ra < msTiny * 0.6f)
                return;
            ax /= len;
            Vector3 u = Vector3.Cross(ax, Mathf.Abs(ax.z) > 0.9f ? Vector3.right : Vector3.forward).normalized, v = Vector3.Cross(ax, u);
            if (GmShapes)
            {
                GmSolid(GmSoLimb, (a + b) * 0.5f, MsW(a), MsTurn(u), MsTurn(v), MsTurn(ax), new Vector4(ra * mU, rb * mU, len * mU, msSeg >= 1f ? 1f : 0f), (len + Mathf.Max(ra, rb)) * mU, col, true);
                return;
            }
            int n = MsN(sides), r = 0;
            bool round = msSeg >= 1f;
            MsRing(ref r, n, a - ax * ra, u, v, 0.01f, -ax, 1f);
            MsRing(ref r, n, a - ax * (ra * (round ? 0.7f : 0.4f)), u, v, ra * (round ? 0.71f : 0.85f), -ax, 0.7f);
            if (round) MsRing(ref r, n, a, u, v, ra, -ax, 0f);
            if (round) MsRing(ref r, n, b, u, v, rb, ax, 0f);
            MsRing(ref r, n, b + ax * (rb * (round ? 0.7f : 0.4f)), u, v, rb * (round ? 0.71f : 0.85f), ax, 0.7f);
            MsRing(ref r, n, b + ax * rb, u, v, 0.01f, ax, 1f);
            MsSkin(r, n, col, (a + b) * 0.5f);
        }

        void MsRing(ref int k, int n, Vector3 c, Vector3 u, Vector3 v, float rad, Vector3 cap, float capK)
        {
            Vector3 o = MsW(c), U = MsTurn(u), V = MsTurn(v), A = MsTurn(cap);
            float w = rad * mU, side = 1f - capK, q = 1f / (float)System.Math.Sqrt(side * side + capK * capK);
            side *= q; A = A * (capK * q);
            float[] cu = MsCos(n), su = MsSin(n);
            for (int j = 0, i = k * n; j < n; j++, i++)
            {
                float x = cu[j], y = su[j], dx = U.x * x + V.x * y, dy = U.y * x + V.y * y, dz = U.z * x + V.z * y;
                msP[i].x = o.x + dx * w; msP[i].y = o.y + dy * w; msP[i].z = o.z + dz * w;
                msN[i].x = dx * side + A.x; msN[i].y = dy * side + A.y; msN[i].z = dz * side + A.z;
            }
            k++;
        }

        /// A horn, a thorn, a blade's point: from a (radius r) to the point b.
        void MsSpike(Vector3 a, Vector3 b, float r, Rgba col, int sides = 7)
        {
            Vector3 ax = (b - a).normalized;
            Vector3 u = Vector3.Cross(ax, Mathf.Abs(ax.z) > 0.9f ? Vector3.right : Vector3.forward).normalized, v = Vector3.Cross(ax, u);
            if (GmShapes)
            {
                float len = (b - a).magnitude;
                GmSolid(GmSoSpike, (a + b) * 0.5f, MsW(a), MsTurn(u), MsTurn(v), MsTurn(ax), new Vector4(r * mU, 0f, len * mU, 0f), (len + r) * mU, col, true);
                return;
            }
            int n = Mathf.Clamp(MsN(sides), 4, 9), k = 0;
            MsRing(ref k, n, a, u, v, r, ax, 0.1f);
            MsRing(ref k, n, Vector3.Lerp(a, b, 0.5f), u, v, r * 0.58f, ax, 0.15f);
            MsRing(ref k, n, b, u, v, 0.02f, ax, 0.4f);
            MsSkin(k, n, col, (a + b) * 0.5f);
        }

        /// Two limbs from a joint to a hand (or foot), bent toward `bend` by what's left of their length.
        void MsArm(Vector3 from, Vector3 to, Vector3 bend, float len, float r0, float r1, float r2, Rgba upper, Rgba lower)
        {
            Vector3 d = to - from;
            float dist = Mathf.Max(0.1f, d.magnitude), half = len * 0.5f;
            float outK = Mathf.Sqrt(Mathf.Max(0f, half * half - dist * dist * 0.25f));
            Vector3 dir = d / dist, b = (bend - dir * Vector3.Dot(bend, dir)).normalized;
            Vector3 joint = (from + to) * 0.5f + b * outK;
            MsLimb(from, joint, r0, r1, upper);
            MsLimb(joint, to, r1, r2, lower);
        }

        // A lathe's ovals: x (its middle ahead), z, half depth rx, half width ry
        struct MsOval { public float X, Z, Rx, Ry; }
        readonly MsOval[] msL = new MsOval[12];
        int msLn;
        float msTri;
        void MsO(float x, float z, float rx, float ry) => msL[msLn++] = new MsOval { X = x, Z = z, Rx = rx, Ry = ry };

        /// The ovals set by MsO, bottom to top, skinned and capped. `sides`: a polygon's own number of them (flat faced), else 0.
        /// `ripple`: folds round its foot, fading upward. `half`: only this far to each side of the front (a visor). `msTri`: rounded
        /// three-cornered ovals, a corner ahead.
        void MsLathe(Rgba col, int full = 14, int sides = 0, float ripple = 0f, float turn = 0f, float half = 0f, bool lit = true)
        {
            int n = sides > 0 ? sides : MsN(full), m = msLn, k = 0;
            Vector3 mid = Vector3.zero;
            for (int i = -1; i <= m; i++)
            {
                var o = msL[Mathf.Clamp(i, 0, m - 1)];
                bool cap = i < 0 || i == m;
                var lo = msL[Mathf.Clamp(i - 1, 0, m - 1)]; var hi = msL[Mathf.Clamp(i + 1, 0, m - 1)];
                float dz = Mathf.Max(0.05f, hi.Z - lo.Z), slope = (lo.Rx + lo.Ry - hi.Rx - hi.Ry) * 0.5f / dz;
                if (!cap)
                    mid += new Vector3(o.X + (half > 0f ? o.Rx * 0.8f : 0f), 0f, o.Z) / m;
                for (int j = 0; j < n; j++)
                {
                    float t = half > 0f ? half * (2f * Mathf.Min(j, n - 1 - j) / (n * 0.5f - 0.5f) - 1f) : turn + MathX.Tau * j / n, c = Mathf.Cos(t), s = Mathf.Sin(t);
                    float fold = ripple > 0f && !cap ? 1f + ripple * Mathf.Sin(t * 5f + 0.6f) * (1f - (float)i / m) : 1f;
                    float c1 = c, s1 = s;
                    if (msTri > 0f)
                    {
                        float g = 1f + msTri * Mathf.Cos(3f * t), g1 = 3f * msTri * Mathf.Sin(3f * t);
                        c1 = c * g - s * g1; s1 = s * g + c * g1; fold *= g;
                    }
                    msP[k * n + j] = MsW(new Vector3(o.X + (cap ? 0f : c * o.Rx * fold), cap ? 0f : s * o.Ry * fold, o.Z));
                    msN[k * n + j] = cap ? MsDir(new Vector3(0f, 0f, i < 0 ? -1f : 1f))
                        : MsDir(new Vector3(c1 / Mathf.Max(0.3f, o.Rx), s1 / Mathf.Max(0.3f, o.Ry), 0f).normalized + new Vector3(0f, 0f, Mathf.Clamp(slope, -2f, 2f)));
                }
                k++;
            }
            msLn = 0;
            MsSkin(k, n, col, mid, lit, sides > 0);
        }

        /// A box with bevelled edges on its own axes: half sizes h, the bevel b.
        void MsBox(Vector3 c, Vector3 ax, Vector3 ay, Vector3 az, Vector3 h, float b, Rgba col)
        {
            b = Mathf.Min(b, Mathf.Min(h.x, Mathf.Min(h.y, h.z)) * 0.9f);
            if (msSeg < 0.6f)
                b = 0f;  // (too small for its bevels to show)
            if (gmOn && h.x > 0f && h.y > 0f && h.z > 0f)
            {
                GmSolid(GmSoBox, c, MsW(c), MsTurn(ax) * (h.x * mU), MsTurn(ay) * (h.y * mU), MsTurn(az) * (h.z * mU), new Vector4(b / h.x, b / h.y, b / h.z, 0f), h.magnitude * mU, col, !msPlain);
                return;
            }
            M3Open(out int f0);
            Color own = MsBase(col);
            for (int s = -1; s <= 1; s += 2)  // the six faces
            {
                MsFlat(c, ax, ay, az, ax * s, own, new Vector3(s * h.x, -h.y + b, -h.z + b), new Vector3(s * h.x, h.y - b, -h.z + b), new Vector3(s * h.x, h.y - b, h.z - b), new Vector3(s * h.x, -h.y + b, h.z - b));
                MsFlat(c, ax, ay, az, ay * s, own, new Vector3(-h.x + b, s * h.y, -h.z + b), new Vector3(h.x - b, s * h.y, -h.z + b), new Vector3(h.x - b, s * h.y, h.z - b), new Vector3(-h.x + b, s * h.y, h.z - b));
                MsFlat(c, ax, ay, az, az * s, own, new Vector3(-h.x + b, -h.y + b, s * h.z), new Vector3(h.x - b, -h.y + b, s * h.z), new Vector3(h.x - b, h.y - b, s * h.z), new Vector3(-h.x + b, h.y - b, s * h.z));
            }
            if (b > 0f)
                for (int p = -1; p <= 1; p += 2)
                    for (int q = -1; q <= 1; q += 2)  // the twelve bevels
                    {
                        MsFlat(c, ax, ay, az, ax * p + ay * q, own, new Vector3(p * h.x, q * (h.y - b), -h.z + b), new Vector3(p * (h.x - b), q * h.y, -h.z + b), new Vector3(p * (h.x - b), q * h.y, h.z - b), new Vector3(p * h.x, q * (h.y - b), h.z - b));
                        MsFlat(c, ax, ay, az, ax * p + az * q, own, new Vector3(p * h.x, -h.y + b, q * (h.z - b)), new Vector3(p * (h.x - b), -h.y + b, q * h.z), new Vector3(p * (h.x - b), h.y - b, q * h.z), new Vector3(p * h.x, h.y - b, q * (h.z - b)));
                        MsFlat(c, ax, ay, az, ay * p + az * q, own, new Vector3(-h.x + b, p * h.y, q * (h.z - b)), new Vector3(-h.x + b, p * (h.y - b), q * h.z), new Vector3(h.x - b, p * (h.y - b), q * h.z), new Vector3(h.x - b, p * h.y, q * (h.z - b)));
                    }
            if (b > 1.2f)
                for (int k = 0; k < 8; k++)  // the eight corners between them
                {
                    float x = (k & 1) * 2 - 1, y = (k & 2) - 1, z = (k & 4) / 2 - 1;
                    Vector3 last = new Vector3(x * (h.x - b), y * (h.y - b), z * h.z);
                    MsFlat(c, ax, ay, az, ax * x + ay * y + az * z, own, new Vector3(x * h.x, y * (h.y - b), z * (h.z - b)), new Vector3(x * (h.x - b), y * h.y, z * (h.z - b)), last, last);
                }
            M3Close(f0, MsAt(c));
        }

        void MsBox(float x, float y, float z, float hx, float hy, float hz, float b, Rgba col) =>
            MsBox(new Vector3(x, y, z), Vector3.right, Vector3.up, Vector3.forward, new Vector3(hx, hy, hz), b, col);

        void MsFlat(Vector3 c, Vector3 ax, Vector3 ay, Vector3 az, Vector3 n, Color own, Vector3 p, Vector3 q, Vector3 r, Vector3 s)
        {
            Vector3 w = MsDir(n);
            msP[0] = MsW(c + ax * p.x + ay * p.y + az * p.z); msP[1] = MsW(c + ax * q.x + ay * q.y + az * q.z);
            msP[2] = MsW(c + ax * r.x + ay * r.y + az * r.z); msP[3] = MsW(c + ax * s.x + ay * s.y + az * s.z);
            Vector3 to = pvCam - msP[0];
            if (w.x * to.x + w.y * to.y + w.z * to.z <= 0f)
                return;
            Vector3 mid = MsW(c);
            for (int i = 0; i < 4; i++)
                msN[i] = (msP[i] - mid).normalized;  // (for the edge: grown from its middle)
            bool rim = msFinish == 2 && !msPlain && own.a > 0.8f && n.sqrMagnitude < 1.5f;  // (its six faces, not the bevels)
            if (gmOn)
            {
                GmQuad(w, own, !msPlain, rim);
                return;
            }
            msC[0] = msC[1] = msC[2] = msC[3] = msPlain ? own : MsShade(own, w);
            MsPut(0, 1, 2, 3);
            if (rim)
                MsRim4();
        }

        // A sheet's pairs of corners, along it
        readonly Vector3[] msSa = new Vector3[12], msSb = new Vector3[12];
        int msSn;
        void MsE(Vector3 a, Vector3 b) { msSa[msSn] = a; msSb[msSn++] = b; }

        /// The pairs set by MsE as a sheet seen from both sides (a cape, a wing); `depth`: added to its order (behind the body: less).
        void MsSheet(Rgba col, float bias = 0f, bool edge = true)
        {
            M3Open(out int f0);
            Color own = MsBase(col);
            Vector3 mid = Vector3.zero;
            for (int i = 0; i < msSn; i++)
                mid += (msSa[i] + msSb[i]) * (0.5f / msSn);
            for (int i = 0; i + 1 < msSn; i++)
            {
                msP[0] = MsW(msSa[i]); msP[1] = MsW(msSb[i]); msP[2] = MsW(msSb[i + 1]); msP[3] = MsW(msSa[i + 1]);
                Vector3 g = Vector3.Cross(msP[2] - msP[0], msP[3] - msP[1]).normalized;
                if (Vector3.Dot(g, pvCam - msP[0]) < 0f)
                    g = -g;
                Vector3 at = (msP[0] + msP[1] + msP[2] + msP[3]) * 0.25f;
                for (int q = 0; q < 4; q++)
                    msN[q] = edge ? (msP[q] - at).normalized : Vector3.zero;
                if (gmOn)
                {
                    GmQuad(g, own, !msPlain, msFinish == 2 && edge && own.a > 0.8f);
                    continue;
                }
                msC[0] = msC[1] = msC[2] = msC[3] = msPlain ? own : MsShade(own, g);
                MsPut(0, 1, 2, 3);
                if (msFinish == 2 && edge && own.a > 0.8f)
                    MsRim4();
            }
            msSn = 0;
            float keep = m3Bias;
            m3Bias += bias;
            M3Close(f0, MsAt(mid));
            m3Bias = keep;
        }
    }
}
