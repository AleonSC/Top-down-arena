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
                Run = Shader.PropertyToID("_PvRun"), Tint = Shader.PropertyToID("_PvTint"), Ghost = Shader.PropertyToID("_PvGhost"), Art = Shader.PropertyToID("_PvArt");
        }

        struct PvFig { public MsKept Kept; public Vector3 At; }  // At: its feet, in the camera's space
        /// Triangles drawn in one go: a figure and its look, or a stretch of pvIx. Tint: a hidden enemy's, over the wall.
        struct PvPart { public int Fig, From, Count; public Vector4 Look; public Color Tint; }

        bool pvGpu;  // the frame being collected goes to the card (PvBegin .. PvEnd)
        Material pvMat;
        readonly List<PvFig> pvFigs = new List<PvFig>(128);
        readonly List<PvPart> pvParts = new List<PvPart>(256);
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
            k.Queued = true;
            pvFigs.Add(new PvFig { Kept = k, At = at });
            pvRuns.Add(new PvRun { Group = pvGroup, Seq = pvRuns.Count, From = -1, To = -1, Fig = pvFigs.Count, Glow = pvGlowNow, Depth = pvDepth, Clear = pvClear,
                Card = pvMode == 1 || pvMode == 4, Wall = pvWallNow, Prop = prop, Model = pvModelNow });
        }

        /// The look PvRunLook found, as the shader takes it: how much is gone, so nothing is 0.
        Vector4 PvLookNow(bool glow) => new Vector4(1f - pvFade, 1f - pvRunLow, pvRunHole, glow ? 1f : 0f);

        /// PvFlush's drawing: the runs, sorted already, far to near.
        void PvDrawGpu()
        {
            Gl.End();  // (what's drawn already, behind the arena)
            try
            {
                if (pvLooks.Length < pvV.Count)
                    pvLooks = new Vector4[pvV.Count * 2];
                pvIxN = 0;
                pvParts.Clear();
                foreach (var run in pvRuns)
                {
                    if (!PvRunLook(run))
                        continue;
                    if (run.Fig > 0)
                    {
                        var look = PvLookNow(run.Glow);
                        look.y = 0f;  // (in its triangles)
                        pvParts.Add(new PvPart { Fig = run.Fig, Look = look });
                        continue;
                    }
                    Vector4 solid = PvLookNow(false), light = PvLookNow(true);
                    for (int i = run.From; i < run.To; i++)
                        pvLooks[i * 3] = pvLooks[i * 3 + 1] = pvLooks[i * 3 + 2] = pvGlowOf[i] ? light : solid;
                    PvPartOf(run, default(Color), true);
                }
                if (PvAnyGhost())
                    foreach (var run in pvRuns)
                        if (PvGhostOf(run, out Color tint))
                        {
                            tint.a = PvGhostTint;
                            if (run.Fig == 0)
                                PvPartOf(run, tint, false);
                            else if (!run.Glow)
                                pvParts.Add(new PvPart { Fig = run.Fig, Tint = tint });
                        }
                foreach (int i in arAt)
                    pvLooks[i].w = PvArtLook;  // (nothing with a picture on it is light)
                PvSend(pvV.Count);
            }
            catch (System.Exception e)
            {
                pvGpuBroken = true;  // (this frame's arena is lost; the next is drawn the other way)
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
            for (int i = run.From; i < run.To; i++)
                if (light || !pvGlowOf[i])
                {
                    pvIx[pvIxN] = i * 3; pvIx[pvIxN + 1] = i * 3 + 1; pvIx[pvIxN + 2] = i * 3 + 2;
                    pvIxN += 3;
                }
            if (pvIxN == start)
                return;
            int p = pvParts.Count - 1;
            if (p >= 0 && pvParts[p].Fig == 0 && pvParts[p].Tint.Equals(tint))
            {
                var q = pvParts[p];
                q.Count = pvIxN - q.From;
                pvParts[p] = q;
            }
            else
                pvParts.Add(new PvPart { From = start, Count = pvIxN - start, Tint = tint });
        }

        /// The frame's triangles (`n` corners) onto the card, then its parts one by one.
        void PvSend(int n)
        {
            Mesh mesh = null;
            if (pvIxN > 0)
            {
                const MeshUpdateFlags plain = MeshUpdateFlags.DontRecalculateBounds | MeshUpdateFlags.DontValidateIndices | MeshUpdateFlags.DontNotifyMeshUsers;
                mesh = pvMeshes.Next();
                mesh.Clear();
                mesh.SetVertices(pvV, 0, n);
                mesh.SetColors(pvC, 0, n);
                mesh.SetUVs(0, pvLooks, 0, n);
                PvSendArt(mesh, n);
                mesh.SetIndexBufferParams(pvIxN, IndexFormat.UInt32);
                mesh.SetIndexBufferData(pvIx, 0, 0, pvIxN, plain);
                int subs = 0, sub = 0;
                foreach (var p in pvParts)
                    subs += p.Fig > 0 ? 0 : 1;
                mesh.subMeshCount = subs;
                foreach (var p in pvParts)
                    if (p.Fig == 0)
                        mesh.SetSubMesh(sub++, new SubMeshDescriptor(p.From, p.Count) { vertexCount = n }, plain);
            }
            PvSetFrame();
            var place = Matrix4x4.identity;  // a figure's own space to the camera's: turned the same for all of them
            place.SetRow(0, new Vector4(pvRight.x, pvRight.y, pvRight.z, 0f));
            place.SetRow(1, new Vector4(pvUp.x, pvUp.y, pvUp.z, 0f));
            place.SetRow(2, new Vector4(pvFwd.x, pvFwd.y, pvFwd.z, 0f));
            var was = default(PvPart);
            int at = 0;
            for (int i = 0; i < pvParts.Count; i++)
            {
                var p = pvParts[i];
                if (i == 0 || !p.Look.Equals(was.Look) || !p.Tint.Equals(was.Tint))
                    PvSetPart(p);  // (few: most of the frame is drawn plain)
                was = p;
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

        const float PvArtLook = 2f;  // a corner's look.w: it has a picture on it (View.shader)
        bool pvArtOn;                // the shader's pictures are on
        Texture2D pvArtSheet;

        /// Where in the arena's sheet each corner's picture is (Views/Arena/ArenaKit.cs). Without any, the shader leaves pictures out altogether.
        void PvSendArt(Mesh mesh, int n)
        {
            bool on = arAt.Count > 0;
            if (on != pvArtOn)
            {
                pvArtOn = on;
                if (on) pvMat.EnableKeyword("PV_ART"); else pvMat.DisableKeyword("PV_ART");
            }
            if (!on)
                return;
            if (pvArtSheet != arSheet)
            {
                pvArtSheet = arSheet;
                pvMat.SetTexture(PvId.Art, arSheet);
            }
            if (arCorner.Length < n)
                arCorner = new Vector2[n * 2];  // (only the marked corners' are looked at)
            for (int i = 0; i < arAt.Count; i++)
                arCorner[arAt[i]] = arUv[i];
            mesh.SetUVs(1, arCorner, 0, n);
        }

        /// What the whole frame shares.
        void PvSetFrame()
        {
            pvMat.SetVector(PvId.Lens, new Vector4(pvCx, pvCy, pvFocal, 0f));
            pvMat.SetVector(PvId.Shake, new Vector4(pvShakeX, pvShakeY, 0f, 0f));
            pvMat.SetVector(PvId.Haze, new Vector4(PvFog.R, PvFog.G, PvFog.B, 1f));
            pvMat.SetVector(PvId.Low, new Vector4(pvFadeY > 0f ? 1f / pvFadeY : 1f, PvFadeLow, 0f, 0f));
            bool me = pvXray && pvMe >= 0;
            var b = me ? pvBodies[pvMe] : default(PvBody);
            pvMat.SetVector(PvId.Body, new Vector4(b.Cx, b.Yb, b.Yt, me ? pvHoleR0 : 0f));
            pvMat.SetVector(PvId.Hole, new Vector4(me ? 1f / Mathf.Max(1f, pvHoleR1 - pvHoleR0) : 1f, PvSeeThrough, 0f, 0f));
        }

        /// What this part changes.
        void PvSetPart(PvPart p)
        {
            bool ghost = p.Tint.a > 0f;
            pvMat.SetVector(PvId.Run, p.Look);
            pvMat.SetVector(PvId.Tint, p.Tint);
            pvMat.SetVector(PvId.Ghost, new Vector4(ghost ? PvGhostA : 1f, 0f, 0f, 0f));
            pvMat.SetVector(PvId.Far, new Vector4(pvFogFrom, 1f / Mathf.Max(1f, pvFogSpan), ghost ? 0f : PvFogMost, 0f));
            pvMat.SetPass(0);
        }
    }
}
