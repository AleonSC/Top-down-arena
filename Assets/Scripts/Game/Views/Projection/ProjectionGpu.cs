using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Arena
{
    /// The collected frame of a camera view drawn by the graphics card (Docs/ViewGpu.md; Assets/Resources/Shaders/View.shader): the
    /// triangles go to it as they were collected, in the camera's space, with one list saying in which order, and it does the rest: the
    /// camera, the cuts at the screen's edges, the haze and the fades. A sculpted figure's triangles (MsKept, Sculpt.cs) stay on it from
    /// when it was last built, so drawing it again is one call. The same order and the same look as PvFlush's own way (Projection.cs),
    /// which draws when this can't: no shader (the preview tools), GL immediate mode, an error, or F1, World, "3D view on the graphics card" off.
    public partial class ArenaApp
    {
        static bool viewGpuRead, viewGpu, pvGpuBroken;

        internal static bool ViewGpu
        {
            get
            {
                if (!viewGpuRead)
                {
                    viewGpuRead = true;
                    viewGpu = PlayerPrefs.GetInt("view_gpu", 1) != 0;
                }
                return viewGpu;
            }
            set
            {
                viewGpuRead = true;
                viewGpu = value;
                pvGpuBroken = false;  // (another try)
                PlayerPrefs.SetInt("view_gpu", value ? 1 : 0);
                PlayerPrefs.Save();
            }
        }

        /// The shader's settings.
        static class PvId
        {
            internal static readonly int Lens = Shader.PropertyToID("_PvLens"), Shake = Shader.PropertyToID("_PvShake"), Haze = Shader.PropertyToID("_PvHaze"),
                Far = Shader.PropertyToID("_PvFar"), Low = Shader.PropertyToID("_PvLow"), Body = Shader.PropertyToID("_PvBody"), Hole = Shader.PropertyToID("_PvHole"),
                Run = Shader.PropertyToID("_PvRun"), Tint = Shader.PropertyToID("_PvTint"), Ghost = Shader.PropertyToID("_PvGhost"), Test = Shader.PropertyToID("_PvTest"),
                Art = Shader.PropertyToID("_PvArt"), ArtBumps = Shader.PropertyToID("_PvArtBumps"), ArtCut = Shader.PropertyToID("_PvArtCut"),
                WorldX = Shader.PropertyToID("_PvWorldX"), WorldY = Shader.PropertyToID("_PvWorldY"), WorldZ = Shader.PropertyToID("_PvWorldZ");
        }

        struct PvFig { public MsKept Kept; public Vector3 At; public int Head, Join; }  // At: its feet, in the camera's space; Head: where its pose starts in the frame's (GpuModels.cs)
        int pvJoin;  // the next figure's PvFig.Join: figures with the same one (a player's body and weapon) share a slice of the depth; 0: its own
        readonly Dictionary<int, int> pvJoined = new Dictionary<int, int>();  // this frame's: Join, its slice
        readonly Dictionary<int, Vector2> pvJoinSpan = new Dictionary<int, Vector2>();  // and the nearest and farthest any of its figures reaches: the same for them all, or their depths don't compare
        /// Triangles drawn in one go: a figure and its look, or a stretch of pvIx. Tint: a hidden enemy's, over the wall.
        struct PvPart { public int Fig, From, Count, Slice; public Vector4 Look; public Color Tint; public bool See, Still; }  // Slice: a posed figure's in the depth buffer; See: only its see-through parts (the rest: pvSolids); Still: a stretch of arStNow, walls kept on the card (ArenaStill.cs)

        bool pvGpu;  // the frame being collected goes to the card (PvBegin .. PvEnd)
        Material pvMat;
        Material pvUsed;  // what's set now, while the frame is drawn
        int pvUsedPass;
        Vector4 pvUsedLook;
        Color pvUsedTint;
        readonly List<PvFig> pvFigs = new List<PvFig>(128);
        readonly List<PvPart> pvParts = new List<PvPart>(256), pvSolids = new List<PvPart>(128);  // pvSolids: the solid figures posed on the card, drawn before all else (GpuModels.cs)
        readonly Gl.MeshPool pvMeshes = new Gl.MeshPool();
        int[] pvIx = new int[1 << 16];  // the frame's corners in the order they're drawn
        int pvIxN;
        Vector4[] pvLooks = new Vector4[0];  // each corner's look (PvLookNow)
        Vector4[] pvSame = new Vector4[0];   // a figure's: the same for all its corners

        bool PvGpuReady()
        {
            if (!ViewGpu || pvGpuBroken || !Gl.Batched || Gl.InGui || Gl.Silhouette != null)
                return false;
            if (pvMat != null)
                return true;
            var shader = Resources.Load<Shader>("Shaders/View");
            if (shader == null || !shader.isSupported)
            {
                pvGpuBroken = true;
                return false;
            }
            pvMat = new Material(shader) { hideFlags = HideFlags.HideAndDontSave };
            return true;
        }

        /// A figure's kept triangles into the frame, its feet at `at` (camera space).
        void PvFigureGpu(MsKept k, Vector3 at)
        {
            bool prop = pvPropNow || (pvMode == 3 && !pvEnemyLid);
            float low = 1f - PvLowOf(pvWallNow, prop);  // (a prop keeps it with its triangles: one setting less to change for each)
            if (!k.Sent || k.Low != low)
            {
                if (k.Card == null)
                    k.Card = Gl.NewMesh();
                if (pvSame.Length < k.N)
                    pvSame = new Vector4[k.N * 2];
                if (pvSame[0].y != low)
                    for (int i = 0; i < pvSame.Length; i++)
                        pvSame[i].y = low;
                Gl.Fill(k.Card, k.P, k.C, k.N, pvSame);
                k.Sent = true;
                k.Low = low;
            }
            PvFigureRun(k, at, prop, -1);
        }

        void PvFigureRun(MsKept k, Vector3 at, bool prop, int head)
        {
            k.Queued = true;
            pvFigs.Add(new PvFig { Kept = k, At = at, Head = head, Join = pvJoin });
            pvJoin = 0;
            pvRuns.Add(new PvRun { Group = pvGroup, Seq = pvRuns.Count, From = -1, To = -1, Fig = pvFigs.Count, Glow = pvGlowNow, Depth = pvDepth, Clear = pvClear,
                Card = pvMode == 1 || pvMode == 4, Wall = pvWallNow, Prop = prop, Model = pvModelNow });
        }

        /// The look PvRunLook found, as the shader takes it: how much is gone, so nothing is 0.
        Vector4 PvLookNow(float w) => new Vector4(1f - pvFade, 1f - pvRunLow, pvRunHole, w);

        /// PvFlush's drawing: the runs, sorted already, far to near.
        void PvDrawGpu()
        {
            Gl.End();  // (what's drawn already, behind the arena)
            try
            {
                if (pvLooks.Length < pvV.Count)
                    pvLooks = new Vector4[pvV.Count * 2];
                pvIxN = 0;
                pvParts.Clear(); pvSolids.Clear();
                ArStillSort();
                // the depth buffer in slices from the far end: one for each posed figure (and its ghost), and what's drawn between two of them lies between their slices
                pvJoined.Clear(); pvJoinSpan.Clear();
                foreach (var f in pvFigs)
                    if (f.Head >= 0 && f.Join != 0)
                    {
                        Vector2 span = new Vector2(f.At.z - f.Kept.Reach, f.At.z + f.Kept.Reach);
                        pvJoinSpan[f.Join] = pvJoinSpan.TryGetValue(f.Join, out Vector2 had) ? new Vector2(Mathf.Min(had.x, span.x), Mathf.Max(had.y, span.y)) : span;
                    }
                int slice = 0, most = pvFigs.Count + 2;  // (no more slices than it takes: the fewer, the finer each)
                bool ghosts = PvAnyGhost();
                if (ghosts)
                    foreach (var run in pvRuns)
                        if (run.Fig > 0 && !run.Glow && PvGhostOf(run, out _))
                            most++;
                float slices = most;
                foreach (var run in pvRuns)
                {
                    if (!PvRunLook(run))
                        continue;
                    if (run.Fig > 0)
                    {
                        var look = PvLookNow(run.Glow ? 1f : 0f);
                        look.y = 0f;  // (in its triangles, or its pose)
                        var part = new PvPart { Fig = run.Fig, Look = look };
                        int before = pvParts.Count;
                        if (pvFigs[run.Fig - 1].Head < 0)
                            pvParts.Add(part);
                        else
                        {
                            int join = pvFigs[run.Fig - 1].Join;
                            if (join == 0)
                                part.Slice = ++slice;
                            else if (!pvJoined.TryGetValue(join, out part.Slice))
                                pvJoined[join] = part.Slice = ++slice;
                            GmSort(part);
                        }
                        if (pvParts.Count > before)  // (a solid one is drawn before all of it)
                            ArStillUnder(run);
                        continue;
                    }
                    if (run.FloorTo > run.FloorFrom)
                    {
                        ArFloorPart(run, PvLookNow((slice + 0.99f) / slices));
                        continue;
                    }
                    if (run.Still != null)
                    {
                        ArStillPart(run, PvLookNow((slice + 0.99f) / slices));
                        continue;
                    }
                    Vector4 solid = PvLookNow((slice + 0.99f) / slices), light = solid;
                    light.w += 2f;
                    if (run.Lit && run.Plain)
                        for (int i = run.From * 3, to = run.To * 3; i < to; i++)
                            pvLooks[pvT.Items[i]] = pvGlowOf.Items[i / 3] ? light : solid;
                    else
                    {
                        if (run.Lit)
                            solid = light;
                        var looks = pvLooks;
                        for (int i = run.V0; i < run.V1; i++)
                            looks[i] = solid;
                    }
                    PvPartOf(run, default(Color), true);
                    ArStillUnder(run);
                }
                if (ghosts)
                    foreach (var run in pvRuns)
                        if (PvGhostOf(run, out Color tint))
                        {
                            tint.a = PvGhostTint;
                            if (run.Fig == 0)
                                PvPartOf(run, tint, false);
                            else if (!run.Glow)
                                pvParts.Add(new PvPart { Fig = run.Fig, Tint = tint, Slice = pvFigs[run.Fig - 1].Head < 0 ? 0 : ++slice });
                        }
                foreach (int i in arAt)
                    if (pvLooks[i].w < PvArtLook)
                        pvLooks[i].w += PvArtLook;  // (on top of its level)
                foreach (int i in dsAt)
                    if (pvLooks[i].w < PvDiscLook)
                        pvLooks[i].w += PvDiscLook;  // (CardDiscs.cs)
                PvSend(pvV.Count, slices);
            }
            catch (System.Exception e)
            {
                if (gmPose)
                    gmBroken = true;  // (this frame's arena is lost; the next is drawn the other way: figures as triangles, then all of it without the card)
                else
                    pvGpuBroken = true;
                Debug.LogException(e);
            }
            finally
            {
                Gl.Use(glMaterial);
                Gl.Begin();
            }
        }

        /// A run's triangles on the end of the order: with the part before them, unless that is a figure or in another tint.
        void PvPartOf(PvRun run, Color tint, bool light)
        {
            int most = pvIxN + (run.To - run.From) * 3, start = pvIxN;
            if (pvIx.Length < most)
                System.Array.Resize(ref pvIx, most * 2);
            if (light || !run.Lit)
            {
                System.Array.Copy(pvT.Items, run.From * 3, pvIx, pvIxN, most - pvIxN);
                pvIxN = most;
            }
            else
                for (int i = run.From; i < run.To; i++)
                    if (!pvGlowOf[i])
                    {
                        pvIx[pvIxN] = pvT[i * 3]; pvIx[pvIxN + 1] = pvT[i * 3 + 1]; pvIx[pvIxN + 2] = pvT[i * 3 + 2];
                        pvIxN += 3;
                    }
            if (pvIxN == start)
                return;
            int p = pvParts.Count - 1;
            if (p >= 0 && pvParts[p].Fig == 0 && !pvParts[p].Still && pvParts[p].Tint.Equals(tint))
            {
                var q = pvParts[p];
                q.Count = pvIxN - q.From;
                pvParts[p] = q;
            }
            else
                pvParts.Add(new PvPart { From = start, Count = pvIxN - start, Tint = tint });
        }

        /// The frame's triangles (`n` corners) onto the card, then its parts one by one.
        void PvSend(int n, float slices)
        {
            Mesh mesh = null;
            PvArtSet();
            if (pvIxN > 0)
            {
                const MeshUpdateFlags plain = MeshUpdateFlags.DontRecalculateBounds | MeshUpdateFlags.DontValidateIndices | MeshUpdateFlags.DontNotifyMeshUsers;
                mesh = pvMeshes.Next();
                mesh.Clear();
                mesh.SetVertices(pvV.Items, 0, n);
                mesh.SetColors(pvC.Items, 0, n);
                mesh.SetUVs(0, pvLooks, 0, n);
                PvSendArt(mesh, n);
                mesh.SetIndexBufferParams(pvIxN, IndexFormat.UInt32);
                mesh.SetIndexBufferData(pvIx, 0, 0, pvIxN, plain);
                int subs = 0, sub = 0;
                foreach (var p in pvParts)
                    subs += p.Fig > 0 || p.Still ? 0 : 1;
                mesh.subMeshCount = subs;
                foreach (var p in pvParts)
                    if (p.Fig == 0 && !p.Still)
                        mesh.SetSubMesh(sub++, new SubMeshDescriptor(p.From, p.Count) { vertexCount = n }, plain);
            }
            PvSetFrame(pvMat);
            pvMat.SetFloat(PvId.Test, gmPose ? 4f : 8f);
            pvUsed = null;
            if (gmPose)
            {
                GmSetFrame();
                for (int i = pvSolids.Count - 1; i >= 0; i--)  // (near to far: what's hidden isn't worked out)
                    GmSendSolid(pvSolids[i], slices);
            }
            if (arStNowN > 0)
                ArStillSend();
            var place = Matrix4x4.identity;  // a figure's own space to the camera's: turned the same for all of them
            place.SetRow(0, new Vector4(pvRight.x, pvRight.y, pvRight.z, 0f));
            place.SetRow(1, new Vector4(pvUp.x, pvUp.y, pvUp.z, 0f));
            place.SetRow(2, new Vector4(pvFwd.x, pvFwd.y, pvFwd.z, 0f));
            var arena = place;  // and the arena's
            arena.m03 = -Vector3.Dot(pvRight, pvCam); arena.m13 = -Vector3.Dot(pvUp, pvCam); arena.m23 = -Vector3.Dot(pvFwd, pvCam);
            int at = 0, still = 0;
            for (int i = 0; i < pvParts.Count; i++)
            {
                var p = pvParts[i];
                if (p.Still)
                {
                    PvUse(pvMat, 1, default(Vector4), default(Color));
                    Graphics.DrawMeshNow(arStill, arena, still++);
                    continue;
                }
                if (p.Fig > 0 && pvFigs[p.Fig - 1].Head >= 0)
                {
                    GmSendRest(p, slices);
                    continue;
                }
                PvUse(pvMat, 0, p.Look, p.Tint);  // (few: most of the frame is drawn plain)
                if (p.Fig == 0)
                {
                    Graphics.DrawMeshNow(mesh, Matrix4x4.identity, at++);
                    continue;
                }
                var f = pvFigs[p.Fig - 1];
                place.m03 = f.At.x; place.m13 = f.At.y; place.m23 = f.At.z;
                Graphics.DrawMeshNow(f.Kept.Card, place);
            }
        }

        const float PvArtLook = 4f;  // on top of a corner's look.w: it has a picture on it (View.shader)
        bool pvArtOn;                // the shader's pictures are on
        Texture2D pvArtSheet;

        /// The arena's sheet (Views/Arena/ArenaKit.cs). Without any picture in the frame, the shader leaves them out altogether.
        void PvArtSet()
        {
            bool on = arAt.Count > 0 || arStNowN > 0;
            if (on != pvArtOn)
            {
                pvArtOn = on;
                if (on) pvMat.EnableKeyword("PV_ART"); else pvMat.DisableKeyword("PV_ART");
            }
            if (on && pvArtSheet != arSheet)
            {
                pvArtSheet = arSheet;
                pvMat.SetTexture(PvId.Art, arSheet);
                if (arBumps != null)  // (without: no corner asks for it)
                    pvMat.SetTexture(PvId.ArtBumps, arBumps);
                pvMat.SetVector(PvId.ArtCut, new Vector4(arCutDown, arHeld.Deep, arHeld.Gain, 0f));
            }
        }

        /// Where in the arena's sheet each corner's picture is, and the lamps' light on it.
        void PvSendArt(Mesh mesh, int n)
        {
            if (arAt.Count == 0 && dsAt.Count == 0)
                return;
            if (arCorner.Length < n)
                arCorner = new Vector4[n * 2];  // (only the marked corners' are looked at)
            for (int i = 0; i < arAt.Count; i++)
                arCorner[arAt[i]] = arUv[i];
            for (int i = 0; i < dsAt.Count; i++)
                arCorner[dsAt[i]] = dsUv[i];  // (a disc's own numbers go the same way: CardDiscs.cs)
            mesh.SetUVs(2, arCorner, 0, n);
        }

        /// A mesh whose corners stay as they are from frame to frame (Gl.NewMesh's are filled anew).
        static Mesh PvKeptMesh() => new Mesh { indexFormat = IndexFormat.UInt32, hideFlags = HideFlags.HideAndDontSave };

        /// What the whole frame shares.
        void PvSetFrame(Material mat)
        {
            mat.SetVector(PvId.Lens, new Vector4(pvCx, pvCy, pvFocal, 0f));
            mat.SetVector(PvId.Shake, new Vector4(pvShakeX, pvShakeY, 0f, 0f));
            mat.SetVector(PvId.Haze, new Vector4(PvFog.R, PvFog.G, PvFog.B, 1f));
            mat.SetVector(PvId.Low, new Vector4(pvFadeY > 0f ? 1f / pvFadeY : 1f, PvFadeLow, 0f, 0f));
            bool me = pvXray && pvMe >= 0;
            var b = me ? pvBodies[pvMe] : default(PvBody);
            mat.SetVector(PvId.Body, new Vector4(b.Cx, b.Yb, b.Yt, me ? pvHoleR0 : 0f));
            mat.SetVector(PvId.Hole, new Vector4(me ? 1f / Mathf.Max(1f, pvHoleR1 - pvHoleR0) : 1f, FxCalm ? 0f : Mathf.Repeat(Time.time, 100f), 0f, 0f));
            mat.SetVector(PvId.WorldX, new Vector4(pvRight.x, pvUp.x, pvFwd.x, pvCam.x));
            mat.SetVector(PvId.WorldY, new Vector4(pvRight.y, pvUp.y, pvFwd.y, pvCam.y));
            mat.SetVector(PvId.WorldZ, new Vector4(pvRight.z, pvUp.z, pvFwd.z, pvCam.z));
        }

        /// What's drawn next: with this material's pass, look and tint.
        void PvUse(Material mat, int pass, Vector4 look, Color tint)
        {
            if (mat == pvUsed && pass == pvUsedPass && look.Equals(pvUsedLook) && tint.Equals(pvUsedTint))
                return;
            pvUsed = mat; pvUsedPass = pass; pvUsedLook = look; pvUsedTint = tint;
            bool ghost = tint.a > 0f;
            mat.SetVector(PvId.Run, look);
            mat.SetVector(PvId.Tint, tint);
            mat.SetVector(PvId.Ghost, new Vector4(!ghost ? 1f : mat == gmMat ? PvGhostOnce : PvGhostA, 0f, 0f, 0f));
            mat.SetVector(PvId.Far, new Vector4(pvFogFrom, 1f / Mathf.Max(1f, pvFogSpan), ghost ? 0f : PvFogMost, 0f));
            mat.SetPass(pass);
        }
    }
}
