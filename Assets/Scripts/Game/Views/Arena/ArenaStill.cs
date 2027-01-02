using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Arena
{
    /// The themed arena's walls kept on the graphics card (Docs/ViewGpu.md, step 5). A piece (ArPiece: a face, a top, a lamp, what stands on them) is sent
    /// once, where it stands in the arena, when it has been lit; from then on a frame sends only which pieces it draws, in what order, and twelve numbers
    /// for each: how it fades, its level in the depth buffer, the light on it. View.shader's second pass does the rest as ArPutPiece, ArPutWire and ArHalo do: leaves out what
    /// turns its back, turns the strips and halos to the camera, runs the moving pictures along, puts the frame's lights on them (PvWallLight, PvLidLight) and brings the arena's
    /// own up (arShow). Drawn the old way (ArenaLay.cs): a piece just lit, one that is glitching or loading in right now (ArWhole), and without the card.
    public partial class ArenaApp
    {
        const int ArStAsIs = 0, ArStGlow = 1, ArStLit = 2, ArStHalo = 3, ArStWire = 4, ArStLight = 5;  // what a corner is (View.shader, VertStill)
        const int ArStNumbers = 3;  // rows of gmFrame a piece
        const int ArStillMany = 24, ArStillWait = 20;  // new pieces go to the card (all of them again) once there are so many, or an eighth more than it has, or after so many frames

        Mesh arStill;
        int arStillLay = -1;                 // the laying they're from (arLays)
        int arStillN, arStillV, arStillI;    // pieces, corners and corner numbers so far
        int arStillSent, arStillSentN, arStillAge;  // corners (and pieces) on the card; frames since others wait
        Vector3[] arStP = new Vector3[4096];
        Vector3[] arStFlow = new Vector3[4096];  // a moving picture's: how far into its stretch it starts, how long that is (0: it's still), how fast
        Color[] arStC = new Color[4096];
        Vector4[] arStLook = new Vector4[4096], arStTurn = new Vector4[4096], arStArt = new Vector4[4096];  // its piece, what it is, 1: it has a picture; which way it faces and how far out that is, or a strip's, halo's or light's (below); ArPut's four
        int[] arStIx = new int[8192];        // each piece's triangles, piece after piece
        int[] arStNow = new int[8192];       // the frame's, in the order they're drawn
        int arStNowN, arStRoom;              // how many; how many the mesh has room for
        int arStLooks = -1;                  // where the pieces' numbers start in gmFrame; -1: none drawn this frame
        Vector3 arStUpX, arStUpY, arStRight;  // across a strip along x, along y, and a standing one

        static class StId
        {
            internal static readonly int How = Shader.PropertyToID("_PvStill"), UpX = Shader.PropertyToID("_PvStillX"), UpY = Shader.PropertyToID("_PvStillY"), Right = Shader.PropertyToID("_PvStillRight");
        }

        bool ArStillReady() => gmPose && !ArPlain && pvCut == PvCut.None;

        /// While the arena glitches: is a piece at this stage just as it always looks (so it can come off the card)?
        static bool ArWhole(in ArStage s) => s.Kind == ArKind.Made && s.Dim == 1f && s.Flash <= 0f;

        /// Before the walls are drawn: those laid anew forgotten, the new ones sent.
        void ArStillBegin(Vector3 upX, Vector3 upY, Vector3 right)
        {
            arStUpX = upX; arStUpY = upY; arStRight = right;
            if (arStillLay != arLays)
            {
                arStillLay = arLays;
                arStillN = arStillV = arStillI = arStillSent = arStillSentN = arStillAge = 0;
            }
            if (arStillSent == arStillV || arStillN - arStillSentN < Mathf.Max(ArStillMany, arStillSentN / 8) && ++arStillAge < ArStillWait)
                return;
            if (arStill == null)
                arStill = PvKeptMesh();
            arStill.Clear();
            arStill.SetVertices(arStP, 0, arStillV); arStill.SetColors(arStC, 0, arStillV);
            arStill.SetUVs(0, arStLook, 0, arStillV); arStill.SetUVs(1, arStTurn, 0, arStillV); arStill.SetUVs(2, arStArt, 0, arStillV);
            arStill.SetNormals(arStFlow, 0, arStillV);
            arStillSent = arStillV;
            arStillSentN = arStillN;
            arStillAge = arStRoom = 0;
        }

        /// Is this piece (lit) on the card? If not it goes with the next ones.
        bool ArStillHas(ArPiece p)
        {
            if (p.Still == 0)
                ArStillJoin(p);
            return p.StillSent <= arStillSent;
        }

        void ArStillJoin(ArPiece p)
        {
            p.Still = ++arStillN;
            p.StillFrom = arStillV;
            p.StillTris = arStillI / 3;
            foreach (var q in p.Quads)
            {
                bool seen = !p.Solid && !p.Top && !q.Side || q.Out.z > 0.5f || p.Top && q.Glow;  // (from both sides: ArPutPiece)
                var n = seen ? default(Vector3) : Vector3.Cross(q.B - q.A, q.D - q.A).normalized;
                var turn = new Vector4(n.x, n.y, n.z, Vector3.Dot(n, q.A));
                ArStillQuad(p, q, q.Glow ? ArStGlow : q.Out.x == 0f && q.Out.y == 0f && q.Out.z == 0f ? ArStAsIs : ArStLit, turn, turn);
            }
            p.StillWires = arStillI / 3;
            if (p.Wires != null)
                foreach (var w in p.Wires)
                {
                    bool stands = w.Stands || w.A.x == w.B.x && w.A.y == w.B.y;
                    var q = ArOf(w.Pic, w.A, stands ? w.A : w.B, w.B, stands ? w.B : w.A, new Vector3(0f, 0f, 1f), w.Col, w.U0, 0f, w.U1, 1f);
                    q.La = q.Lb = q.Lc = q.Ld = q.Own;
                    float axis = stands ? 0f : Mathf.Abs(w.B.x - w.A.x) > Mathf.Abs(w.B.y - w.A.y) ? 1f : 2f;
                    Vector4 less = new Vector4(axis, -w.Half, 0f, 0f), more = new Vector4(axis, w.Half, 0f, 0f);
                    ArStillQuad(p, q, ArStWire, less, more, stands);
                }
            if (p.Glow)
                ArStillHalo(p, p.HaloR > 0f ? p.Halo : ArBlend(arNow.LampLight, Color.white, 0.3f).WithAlpha(0.6f), p.HaloR > 0f ? p.HaloR : 20f, p.HaloR > 0f ? 10 : 14);
            Vector3 low = new Vector3(float.MaxValue, float.MaxValue, float.MaxValue), high = low * -1f;
            for (int i = p.StillFrom; i < arStillV; i++)
            {
                var t = arStTurn[i];
                int kind = (int)arStLook[i].y;
                float r = kind == ArStWire ? Mathf.Abs(t.y) : kind == ArStHalo ? Mathf.Sqrt(t.x * t.x + t.y * t.y) : 0f;  // (turned to the camera: any way)
                var by = new Vector3(r, r, r);
                low = Vector3.Min(low, arStP[i] - by); high = Vector3.Max(high, arStP[i] + by);
            }
            p.StillLow = low; p.StillHigh = high;
            p.StillTo = arStillV;  // (its light lies on it: no further corners for PvRunHides)
            p.StillLight = arStillI / 3;
            if (p.Top)
                ArStillGleam(p, new Vector3(p.X0, p.Y0, PvWallH), new Vector3(p.X1, p.Y0, PvWallH), new Vector3(p.X1, p.Y1, PvWallH), new Vector3(p.X0, p.Y1, PvWallH), new Vector4(0f, 1f, 2f, 3f), 1f, 1f);
            else if (!p.Solid)
            {
                const float mid = PvWallH * 0.4f;
                Vector3 a = new Vector3(p.P.X, p.P.Y, 0f), b = new Vector3(p.Q.X, p.Q.Y, 0f), m = new Vector3(0f, 0f, mid), h = new Vector3(0f, 0f, PvWallH);
                var ends = new Vector4(0f, 1f, 1f, 0f);
                ArStillGleam(p, a, b, b + m, a + m, ends, 1f, PvWallLightMid);
                ArStillGleam(p, a + m, b + m, b + h, a + h, ends, PvWallLightMid, 0f);
            }
            p.StillEnd = arStillI / 3;
            p.StillSent = arStillV;
        }

        /// A quad's four corners (ArPut). less, more: a strip's two edges: its A and B along it and C and D over them, or standing A and D, B and C.
        void ArStillQuad(ArPiece p, in ArQuad q, int kind, Vector4 less, Vector4 more, bool stands = false)
        {
            ArStillRoom(4, 6);
            int v = arStillV, i = arStillI;
            float pic = q.U0 != 0f ? 1f : 0f;
            ArStillCorner(p, q.A, q.La, kind, pic, less, new Vector4(q.U0, q.V0, q.Ga.x, q.Ga.y));
            ArStillCorner(p, q.B, q.Lb, kind, pic, stands ? more : less, new Vector4(q.Turn ? q.U0 : q.U1, q.Turn ? q.V1 : q.V0, q.Gb.x, q.Gb.y));
            ArStillCorner(p, q.C, q.Lc, kind, pic, more, new Vector4(q.U1 + q.Lean1, q.V1, q.Gc.x, q.Gc.y));
            ArStillCorner(p, q.D, q.Ld, kind, pic, stands ? less : more, new Vector4(q.Turn ? q.U1 : q.U0 + q.Lean0, q.Turn ? q.V0 : q.V1, q.Gd.x, q.Gd.y));
            if (q.Loop > 0f)
                for (int k = v; k < v + 4; k++)
                    arStFlow[k] = new Vector3(q.U0 - q.Base, q.Loop, q.Flow);
            ArStillTwo(i, v);
        }

        /// A quad of this frame's light: each corner as strong as one of the piece's four (LightAt), k0 of it along A B and k1 along C D.
        void ArStillGleam(ArPiece p, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector4 which, float k0, float k1)
        {
            ArStillRoom(4, 6);
            int v = arStillV, i = arStillI;
            ArStillCorner(p, a, default(Color), ArStLight, 0f, new Vector4(which.x, k0, 0f, 0f), default(Vector4));
            ArStillCorner(p, b, default(Color), ArStLight, 0f, new Vector4(which.y, k0, 0f, 0f), default(Vector4));
            ArStillCorner(p, c, default(Color), ArStLight, 0f, new Vector4(which.z, k1, 0f, 0f), default(Vector4));
            ArStillCorner(p, d, default(Color), ArStLight, 0f, new Vector4(which.w, k1, 0f, 0f), default(Vector4));
            ArStillTwo(i, v);
        }

        void ArStillTwo(int i, int v)
        {
            arStIx[i] = v; arStIx[i + 1] = v + 1; arStIx[i + 2] = v + 2;
            arStIx[i + 3] = v; arStIx[i + 4] = v + 2; arStIx[i + 5] = v + 3;
            arStillI += 6;
        }

        /// A lamp's halo (ArHalo): its middle, a ring at 0.4 of it, its rim.
        void ArStillHalo(ArPiece p, Color t, float r, int n)
        {
            ArStillRoom(2 * n + 1, 9 * n);
            float most = Mathf.Max(t.r, Mathf.Max(t.g, t.b));
            Color mid = new Color(t.r / most, t.g / most, t.b / most, t.a), part = mid.WithAlpha(t.a * 0.32f), none = mid.WithAlpha(0f);
            int v = arStillV;
            ArStillCorner(p, p.Mid, mid, ArStHalo, 0f, default(Vector4), default(Vector4));
            for (int i = 0; i < n; i++)
            {
                float a = MathX.Tau * i / n, x = Mathf.Cos(a) * r, y = Mathf.Sin(a) * r;
                ArStillCorner(p, p.Mid, part, ArStHalo, 0f, new Vector4(x * 0.4f, y * 0.4f, 0f, 0f), default(Vector4));
                ArStillCorner(p, p.Mid, none, ArStHalo, 0f, new Vector4(x, y, 0f, 0f), default(Vector4));
            }
            for (int i = 0; i < n; i++)
            {
                int a = v + 1 + 2 * i, b = v + 1 + 2 * ((i + 1) % n);
                arStIx[arStillI++] = v; arStIx[arStillI++] = a; arStIx[arStillI++] = b;
                arStIx[arStillI++] = a; arStIx[arStillI++] = a + 1; arStIx[arStillI++] = b + 1;
                arStIx[arStillI++] = a; arStIx[arStillI++] = b + 1; arStIx[arStillI++] = b;
            }
        }

        void ArStillCorner(ArPiece p, Vector3 at, Color c, int kind, float pic, Vector4 turn, Vector4 art)
        {
            int i = arStillV++;
            arStP[i] = at; arStC[i] = c;
            arStLook[i] = new Vector4(p.Still - 1, kind, pic, 0f);
            arStTurn[i] = turn; arStArt[i] = art;
            arStFlow[i] = default(Vector3);
        }

        void ArStillRoom(int corners, int numbers)
        {
            if (arStP.Length < arStillV + corners)
            {
                int n = arStP.Length * 2;
                System.Array.Resize(ref arStP, n); System.Array.Resize(ref arStC, n); System.Array.Resize(ref arStLook, n); System.Array.Resize(ref arStTurn, n); System.Array.Resize(ref arStArt, n); System.Array.Resize(ref arStFlow, n);
            }
            if (arStIx.Length < arStillI + numbers)
                System.Array.Resize(ref arStIx, arStIx.Length * 2);
        }

        /// A piece into the frame, in the current group, this frame's lights on it.
        void ArStillRun(ArPiece p)
        {
            p.LitNow = false;
            if (p.Top)
                p.LitNow = PvLidLightOf(p.X0, p.Y0, p.X1, p.Y1, PvWallLidLight, out p.LightNow, out p.LightAt);
            else if (!p.Solid)
            {
                p.LitNow = PvWallLightOf(p.P, p.Q, p.Out, out p.LightNow, out float a, out float b);
                p.LightAt = new Vector4(a, b, 0f, 0f);
            }
            if (p.StillEnd > p.StillTris)
                pvRuns.Add(new PvRun { Group = pvGroup, Seq = pvRuns.Count, From = p.StillTris, To = p.StillEnd, Depth = pvDepth, Clear = pvClear, Wall = pvWallNow, Prop = pvPropNow, Still = p });
        }

        /// One of its corners in the camera's space (PvRunHides), as the shader has it.
        Vector3 ArStillAt(int i)
        {
            Vector3 p = arStP[i];
            var t = arStTurn[i];
            int kind = (int)arStLook[i].y;
            if (kind == ArStWire)
                p += (t.x < 0.5f ? arStRight : t.x < 1.5f ? arStUpX : arStUpY) * t.y;
            p = PvToCam(p.x, p.y, p.z);
            return kind == ArStHalo ? new Vector3(p.x + t.x, p.y + t.y, p.z) : p;
        }

        // --- Drawing (PvDrawGpu, PvSend: ProjectionGpu.cs) ----------------------------------------------------------------------------------

        struct ArBox { public float X0, Y0, X1, Y1; }
        readonly List<ArBox> arStOver = new List<ArBox>(256);  // on the screen: what's drawn over the last stretch of walls so far
        ArBox arStAll;         // round all of it
        int arStLast, arStLeft;  // that stretch (pvParts; -1: none yet), and how many pieces are still to come

        static readonly ArBox ArNoBox = new ArBox { X0 = float.MaxValue, Y0 = float.MaxValue, X1 = float.MinValue, Y1 = float.MinValue },
            ArEverywhere = new ArBox { X0 = float.MinValue, Y0 = float.MinValue, X1 = float.MaxValue, Y1 = float.MaxValue };

        static bool ArApart(in ArBox a, in ArBox b) => a.X1 + 2f < b.X0 || b.X1 + 2f < a.X0 || a.Y1 + 2f < b.Y0 || b.Y1 + 2f < a.Y0;  // (a pixel's width to spare)

        /// A corner (camera space) into a box on the screen; false: it's behind the near plane, and the box could be anywhere.
        bool ArBoxTake(ref ArBox b, in Vector3 v)
        {
            if (v.z < PvNear)
            {
                b = ArEverywhere;
                return false;
            }
            float f = pvFocal / v.z, x = v.x * f, y = v.y * f;
            if (x < b.X0) b.X0 = x;
            if (x > b.X1) b.X1 = x;
            if (y < b.Y0) b.Y0 = y;
            if (y > b.Y1) b.Y1 = y;
            return true;
        }

        void ArStillSort()
        {
            arStNowN = 0;
            arStLooks = arStLast = -1;
            arStLeft = 0;
            foreach (var run in pvRuns)
                arStLeft += run.Still != null ? 1 : 0;
        }

        /// Something else has been put on the end of the order, over the walls before it: where it is on the screen. Walls after it that don't touch
        /// any such thing go with the walls before it, or every spark and drop of rain between two pieces would cost two more draw calls.
        void ArStillUnder(in PvRun run)
        {
            if (arStLast < 0 || arStLeft == 0)
                return;
            var b = ArNoBox;
            if (run.Fig > 0)
            {
                var f = pvFigs[run.Fig - 1];
                float r = f.Kept.Reach;
                if (f.Head < 0 || r <= 0f)
                    b = ArEverywhere;
                else if (ArBoxTake(ref b, f.At + new Vector3(-r, -r, -r)) && ArBoxTake(ref b, f.At + new Vector3(r, r, -r)))
                {
                    ArBoxTake(ref b, f.At + new Vector3(-r, -r, r)); ArBoxTake(ref b, f.At + new Vector3(r, r, r));
                }
            }
            else
                for (int i = run.From * 3, to = run.To * 3; i < to; i++)
                    if (!ArBoxTake(ref b, pvV[i]))
                        break;
            arStOver.Add(b);
            arStAll.X0 = Mathf.Min(arStAll.X0, b.X0); arStAll.Y0 = Mathf.Min(arStAll.Y0, b.Y0); arStAll.X1 = Mathf.Max(arStAll.X1, b.X1); arStAll.Y1 = Mathf.Max(arStAll.Y1, b.Y1);
        }

        /// Is a piece clear of all of it?
        bool ArStillClear(ArPiece p)
        {
            if (arStOver.Count == 0)
                return true;
            var b = ArNoBox;
            Vector3 l = p.StillLow, h = p.StillHigh;
            for (int i = 0; i < 8; i++)
                if (!ArBoxTake(ref b, PvToCam((i & 1) == 0 ? l.x : h.x, (i & 2) == 0 ? l.y : h.y, (i & 4) == 0 ? l.z : h.z)))
                    return false;
            if (ArApart(b, arStAll))
                return true;
            foreach (var o in arStOver)
                if (!ArApart(b, o))
                    return false;
            return true;
        }

        /// A run of them on the end of the order, `look` how it fades and its level.
        void ArStillPart(in PvRun run, Vector4 look)
        {
            if (arStLooks < 0)
                arStLooks = GmFrameRoom(arStillN * ArStNumbers);  // (after the figures' poses, and no further on when a held frame is drawn again)
            var of = run.Still;
            int at = arStLooks + (of.Still - 1) * ArStNumbers, start = arStNowN, n = (of.StillEnd - of.StillTris) * 3;
            gmFrame[at] = look;
            if (of.LitNow)
            {
                gmFrame[at + 1] = of.LightNow;
                gmFrame[at + 2] = of.LightAt;
            }
            if (arStNow.Length < start + n)
                System.Array.Resize(ref arStNow, (start + n) * 2);
            ArStillTake(of.StillTris, of.StillWires);
            if (of.LitNow)
                ArStillTake(of.StillLight, of.StillEnd);  // (over its quads, under what stands on them)
            ArStillTake(of.StillWires, of.StillLight);
            n = arStNowN - start;
            arStLeft--;
            if (arStLast >= 0 && ArStillClear(of))
            {
                var q = pvParts[arStLast];
                q.Count += n;
                pvParts[arStLast] = q;
                return;
            }
            arStLast = pvParts.Count;
            arStOver.Clear();
            arStAll = ArNoBox;
            pvParts.Add(new PvPart { From = start, Count = n, Still = true });
        }

        void ArStillTake(int from, int to)
        {
            System.Array.Copy(arStIx, from * 3, arStNow, arStNowN, (to - from) * 3);
            arStNowN += (to - from) * 3;
        }

        /// The frame's order onto the card.
        void ArStillSend()
        {
            const MeshUpdateFlags plain = MeshUpdateFlags.DontRecalculateBounds | MeshUpdateFlags.DontValidateIndices | MeshUpdateFlags.DontNotifyMeshUsers;
            if (arStRoom < arStNowN)
                arStill.SetIndexBufferParams(arStRoom = Mathf.NextPowerOfTwo(arStNowN), IndexFormat.UInt32);
            arStill.SetIndexBufferData(arStNow, 0, 0, arStNowN, plain);
            int subs = 0, sub = 0;
            foreach (var p in pvParts)
                subs += p.Still ? 1 : 0;
            arStill.subMeshCount = subs;
            foreach (var p in pvParts)
                if (p.Still)
                    arStill.SetSubMesh(sub++, new SubMeshDescriptor(p.From, p.Count) { vertexCount = arStillSent }, plain);
            pvMat.SetTexture(GmId.Pose, gmTex);
            float hand = Vector3.Dot(Vector3.Cross(pvRight, pvUp), pvFwd) < 0f ? -1f : 1f;  // (arena y runs down: the camera's space is its mirror image)
            pvMat.SetVector(StId.How, new Vector4(arStLooks, arShow, hand, arCalm ? -1f : Time.time));
            pvMat.SetVector(StId.UpX, new Vector4(arStUpX.x, arStUpX.y, arStUpX.z, 0f));
            pvMat.SetVector(StId.UpY, new Vector4(arStUpY.x, arStUpY.y, arStUpY.z, 0f));
            pvMat.SetVector(StId.Right, new Vector4(arStRight.x, arStRight.y, arStRight.z, 0f));
        }
    }
}
