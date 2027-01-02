using System.Collections.Generic;
using UnityEngine;

namespace Arena
{
    /// The relief engine's solids (Relief.cs) sculpted like the kit's figures (Docs/Models3D.md step 6): held weapons in every pose and
    /// swing, and the things on the floor without a model of their own. Relief.cs still decides where a shape stands and how tall it is;
    /// here it gets its form, lit corner by corner (MsShade), over one lit edge round the whole thing:
    ///   a line       a round rod with rounded ends (a shaft, a chain's link, a barrel)
    ///   a disc       a ball or a cushion, a big one a drum with rounded shoulders
    ///   a long point a blade: two faces up to a ridge along its middle
    ///   the rest     a slab with bevelled edges
    /// A fill over its dark outline takes the outline's place: the lit edge does that work.
    public partial class ArenaApp
    {
        bool rlTurn;                 // this relief's shapes are sculpted
        Rgba rlEdge;                 // the lit edge's colour (alpha 0: the lightest strong colour drawn)
        float rlEdgeW;
        Color rlHue;                 // that colour so far, and how strong
        float rlHueK, rlInkA;
        int rlInkRun, rlFrom, rlInkFrom;  // its place under the solids (pvRuns); where the last solid's triangles and edge start
        V2 rlTc, rlTx;               // the shape's middle and long axis, its half sizes
        float rlTA, rlTB, rlTArea;
        readonly List<Vector3> rlInk = new List<Vector3>(2048);
        Vector3[] rlVn = new Vector3[512];   // the outline's corner directions (a: 2i, b: 2i+1), z: how far a bevel goes in there

        void RlTurnBegin(V2 at, float z, float depth)
        {
            rlTurn = msOn;
            rlInk.Clear();
            rlEdge = new Rgba(0f, 0f, 0f, 0f);
            rlHueK = 0f; rlInkA = 0f; rlFrom = rlInkFrom = -1;
            if (!rlTurn)
                return;
            V2 lg = new V2(pvRight.x, pvRight.y) * -0.5f + rlFace * 0.35f;
            m3L = new Vector3(lg.X, lg.Y, 0.8f).normalized;
            msEye = (pvCam - new Vector3(at.X, at.Y, z)).normalized;
            msH = (m3L + msEye).normalized;
            msGloss = 0.55f;
            rlEdgeW = 1.5f * Mathf.Max(20f, depth) / pvFocal * Mathf.Clamp(rlPx * 0.75f, 0.8f, 1.8f);
            rlInkRun = pvRuns.Count;  // (the edge goes in at the end, but under all of it)
            pvRuns.Add(new PvRun { Group = pvGroup, Seq = rlInkRun, From = 0, To = 0, Depth = pvDepth, Clear = pvClear, Model = true });
        }

        /// The lit edge goes in under the solids.
        void RlTurnEnd()
        {
            if (!rlTurn || rlInk.Count == 0 || rlInkRun >= pvRuns.Count)
                return;
            Rgba ink = rlEdge.A > 0f ? rlEdge : new Rgba(rlHue.r, rlHue.g, rlHue.b, 1f).Mix(Rgba.White, 0.25f);
            var keep = glCur;
            glCur = new Color(ink.R, ink.G, ink.B, rlInkA);
            int runs = pvRuns.Count;
            pvGroup++;  // (a run of its own)
            for (int i = 0; i < rlInk.Count; i++)
                PvVtx(rlInk[i]);
            pvGroup++;
            glCur = keep;
            if (pvRuns.Count > runs)
            {
                ref var run = ref pvRuns[rlInkRun];
                ref var ink1 = ref pvRuns[runs];
                run.From = ink1.From; run.To = ink1.To; run.V0 = ink1.V0; run.V1 = ink1.V1; run.Lit = ink1.Lit; run.Plain = ink1.Plain;
            }
            pvRuns.Drop(pvRuns.Count - runs);
        }

        /// The last solid was a dark outline and this shape is its fill: the outline goes.
        void RlDropOutline()
        {
            if (rlFrom < 0)
                return;
            for (int i = rlFrom; i < pvV.Count; i++)
                pvV[i] = Vector3.zero;  // (no size: PvEmit draws nothing)
            if (rlInkFrom >= 0 && rlInkFrom < rlInk.Count)
                rlInk.RemoveRange(rlInkFrom, rlInk.Count - rlInkFrom);
        }

        bool RlTurns => rlTurn && !rlShot && !rlPlain && rlTall <= 0f;

        /// RlRaise for a sculpted relief: the shape in rlTri (n triangles) from z0 to z1. False: too small, or drawn the old way.
        bool RlSculpt(int n, float z0, float z1, bool fan, V2 hub, bool ball)
        {
            float h = z1 - z0;
            if (h * rlPx < 1f || rlTB * rlPx < 0.9f)
                return false;
            Color own = glCur;
            float strong = Mathf.Max(own.r, Mathf.Max(own.g, own.b)), dull = Mathf.Min(own.r, Mathf.Min(own.g, own.b));
            float k = (0.35f + strong - dull) * strong * Mathf.Sqrt(Mathf.Min(rlTArea, rlR * rlR));
            if (k > rlHueK) { rlHueK = k; rlHue = own; }
            rlInkA = Mathf.Max(rlInkA, own.a);
            rlFrom = pvWeld = pvV.Count; rlInkFrom = rlInk.Count;
            bool done;
            if (n == 2 && !ball && rlTA > rlTB * 2f && rlTB < rlR * (rlHeld ? 0.34f : 0.2f))
                done = RlRod(z0, h, own);
            else
            {
                int e = RlOutline(n, fan);
                bool closed = fan && e >= 5 && RlSame(rlEb[e - 1], rlEa[0]);
                for (int i = 0; closed && i < e; i++)  // (a star or a gear keeps its teeth)
                    closed = rlEn[i].Dot((rlEa[i] + rlEb[i] - hub * 2f).Normalized()) > 0.6f;
                if (fan && !closed)
                    e = RlOutline(n, false);
                if (e < 3 || e * 2 > rlVn.Length)
                    return false;
                RlCorners(e);
                done = closed ? RlRound(e, z0, h, hub, ball, own) : RlSlab(n, e, z0, h, own);
            }
            glCur = own;
            return done;
        }

        /// A direction of the drawing (dx, dy, and up off it) in the arena.
        Vector3 RlWay(V2 d, float up)
        {
            if (!rlUp)
                return new Vector3(d.X, d.Y, up);
            float x = d.X * rlAxR.X + d.Y * rlAxR.Y;
            return new Vector3(rlRight.X * x + rlFace.X * up, rlRight.Y * x + rlFace.Y * up, d.X * rlAxU.X + d.Y * rlAxU.Y);
        }

        bool RlSeen(V2 p, float z, Vector3 way)
        {
            var w = RlWorld(p, z);
            return (pvCam.x - w.x) * way.x + (pvCam.y - w.y) * way.y + (pvCam.z - w.z) * way.z > 0f;
        }

        void RlInkVtx(Vector3 w) => rlInk.Add(PvToCam(w.x, w.y, w.z));

        void RlInkQuad(Vector3 a, Vector3 b, Vector3 c, Vector3 d)
        {
            RlInkVtx(a); RlInkVtx(b); RlInkVtx(c); RlInkVtx(a); RlInkVtx(c); RlInkVtx(d);
        }

        static readonly float[] rlRodR = { 0.45f, 1f, 1f, 0.45f };

        /// A line: a round rod along it, as thick as it is wide.
        bool RlRod(float z0, float h, Color own)
        {
            V2 ax = rlTx, side = new V2(-ax.Y, ax.X);
            float hz = Mathf.Max(h * 0.5f, rlTB * 0.8f), zc = z0 + h * 0.5f, cap = Mathf.Min(rlTB * 0.6f, rlTA * 0.3f);
            int m = rlTB * rlPx < 3f ? 6 : rlTB * rlPx < 7f ? 9 : 13;
            float[] cu = MsCos(m), su = MsSin(m);
            for (int k = 0; k < 3; k++)
            {
                float u0 = k == 0 ? -rlTA : k == 1 ? -rlTA + cap : rlTA - cap, u1 = k == 0 ? -rlTA + cap : k == 1 ? rlTA - cap : rlTA;
                float r0 = rlRodR[k], r1 = rlRodR[k + 1], tip = k == 0 ? -0.8f : k == 2 ? 0.8f : 0f;
                V2 c0 = rlTc + ax * u0, c1 = rlTc + ax * u1;
                for (int j = 0; j < m; j++)
                {
                    int i = j + 1 == m ? 0 : j + 1;
                    Vector3 na = RlWay(side * cu[j] + ax * tip, su[j]), nb = RlWay(side * cu[i] + ax * tip, su[i]);
                    V2 a0 = c0 + side * (cu[j] * rlTB * r0), b0 = c0 + side * (cu[i] * rlTB * r0);
                    V2 a1 = c1 + side * (cu[j] * rlTB * r1), b1 = c1 + side * (cu[i] * rlTB * r1);
                    float za0 = zc + su[j] * hz * r0, zb0 = zc + su[i] * hz * r0, za1 = zc + su[j] * hz * r1, zb1 = zc + su[i] * hz * r1;
                    if (!RlSeen((a0 + b1) * 0.5f, (za0 + zb1) * 0.5f, na + nb))
                        continue;
                    if (tip != 0f) { na = na.normalized; nb = nb.normalized; }
                    Color ca = MsShade(own, na), cb = MsShade(own, nb);
                    glCur = ca; RlVtx(a0, za0); glCur = cb; RlVtx(b0, zb0); RlVtx(b1, zb1);
                    glCur = ca; RlVtx(a0, za0); glCur = cb; RlVtx(b1, zb1); glCur = ca; RlVtx(a1, za1);
                }
                if (k != 1)  // the end's flat face
                {
                    Vector3 way = RlWay(ax * (k == 0 ? -1f : 1f), 0f);
                    V2 c = k == 0 ? c0 : c1;
                    if (RlSeen(c, zc, way))
                    {
                        glCur = MsShade(own, way);
                        for (int j = 1; j + 1 < m; j++)
                        {
                            RlVtx(c + side * (cu[0] * rlTB * 0.45f), zc + su[0] * hz * 0.45f);
                            RlVtx(c + side * (cu[j] * rlTB * 0.45f), zc + su[j] * hz * 0.45f);
                            RlVtx(c + side * (cu[j + 1] * rlTB * 0.45f), zc + su[j + 1] * hz * 0.45f);
                        }
                    }
                }
            }
            // its edge: a strip across the view, a little longer and wider
            Vector3 way0 = RlWay(ax, 0f), p = RlWorld(rlTc - ax * rlTA, zc) - way0 * rlEdgeW, q = RlWorld(rlTc + ax * rlTA, zc) + way0 * rlEdgeW;
            Vector3 over = Vector3.Cross(way0, msEye);
            float len = over.magnitude;
            if (len > 0.15f)
            {
                over *= (Mathf.Max(rlTB, Mathf.Min(hz, rlTB * 1.2f)) + rlEdgeW) / len;
                Vector3 inP = way0 * Mathf.Min(rlTB * 0.6f, rlTA * 0.4f);
                RlInkQuad(p - over * 0.6f, p + over * 0.6f, p + over + inP, p - over + inP);
                RlInkQuad(p - over + inP, p + over + inP, q + over - inP, q - over - inP);
                RlInkQuad(q - over - inP, q + over - inP, q + over * 0.6f, q - over * 0.6f);
            }
            return true;
        }

        // Round profiles, foot to top: how far out, how high
        static readonly float[] rlDrumR = { 0.95f, 1f, 1f, 0.95f, 0.8f, 0.4f, 0f }, rlDrumZ = { 0f, 0.12f, 0.6f, 0.82f, 0.95f, 1f, 1f };
        static readonly float[] rlCushR = { 1f, 0.95f, 0.8f, 0.52f, 0f }, rlCushZ = { 0f, 0.4f, 0.74f, 0.94f, 1f };
        static readonly float[] rlBallR = { 0.5f, 0.86f, 1f, 0.92f, 0.71f, 0.38f, 0f }, rlBallZ = { 0.067f, 0.25f, 0.5f, 0.7f, 0.853f, 0.962f, 1f };

        /// A closed fan round its hub: a ball, a cushion on what's under it, or a standing drum; one of few sides keeps its corners.
        bool RlRound(int e, float z0, float h, V2 hub, bool ball, Color own)
        {
            bool stands = z0 > rlZ0 + 0.2f || rlSolids.Count > 0 && !rlHeld, round = ball || (rlHeld && !stands || rlUp) && rlTB > rlTA * 0.7f && rlTB < rlR * 0.6f;
            bool drum = !round && !stands && rlTB > rlR * 0.35f, facet = e < 9;
            float[] rs = round ? rlBallR : drum ? rlDrumR : rlCushR, zs = round ? rlBallZ : drum ? rlDrumZ : rlCushZ;
            if (round && !ball)
                h = Mathf.Max(h, rlTB * 1.6f);
            int rings = rs.Length;
            for (int k = 0; k + 1 < rings; k++)
            {
                float y0 = z0 + h * zs[k], y1 = z0 + h * zs[k + 1];
                // each ring's own slope, half way between its two bands
                float up0 = RlSlope(rs, zs, k, h), up1 = RlSlope(rs, zs, k + 1, h);
                for (int i = 0; i < e; i++)
                {
                    V2 a = rlEa[i] - hub, b = rlEb[i] - hub;
                    V2 na = facet ? rlEn[i] : new V2(rlVn[i * 2].x, rlVn[i * 2].y), nb = facet ? rlEn[i] : new V2(rlVn[i * 2 + 1].x, rlVn[i * 2 + 1].y);
                    float mid = (up0 + up1) * 0.5f, ms = Mathf.Sqrt(Mathf.Max(0f, 1f - mid * mid));
                    if (!RlSeen(hub + (a + b) * (0.25f * (rs[k] + rs[k + 1])), (y0 + y1) * 0.5f, RlWay(rlEn[i] * ms, mid)))
                        continue;
                    float s0 = Mathf.Sqrt(Mathf.Max(0f, 1f - up0 * up0)), s1 = Mathf.Sqrt(Mathf.Max(0f, 1f - up1 * up1));
                    Color a0 = MsShade(own, RlWay(na * s0, up0)), b0 = MsShade(own, RlWay(nb * s0, up0));
                    Color a1 = MsShade(own, RlWay(na * s1, up1)), b1 = MsShade(own, RlWay(nb * s1, up1));
                    glCur = a0; RlVtx(hub + a * rs[k], y0); glCur = b0; RlVtx(hub + b * rs[k], y0); glCur = b1; RlVtx(hub + b * rs[k + 1], y1);
                    if (rs[k + 1] > 0.01f)
                    {
                        glCur = a0; RlVtx(hub + a * rs[k], y0); glCur = b1; RlVtx(hub + b * rs[k + 1], y1); glCur = a1; RlVtx(hub + a * rs[k + 1], y1);
                    }
                }
            }
            if (round)
            {
                Vector3 c = RlWorld(hub, z0 + h * 0.5f);
                RlInkDisc(c, Mathf.Max(rlTB, Mathf.Min(rlTA, h * 0.55f)) + rlEdgeW);
            }
            else
                RlInkRound(e, z0, z0 + h * (drum ? 0.8f : 0.55f), own.a > 0.8f);
            return true;
        }

        static float RlSlope(float[] rs, float[] zs, int k, float h)
        {
            if (k == rs.Length - 1)
                return 1f;
            int a = Mathf.Max(0, k - 1), b = k + 1;
            float dr = (rs[a] - rs[b]), dz = Mathf.Max(0.001f, zs[b] - zs[a]);  // (as if as tall as wide: soft shoulders)
            return Mathf.Clamp(dr / Mathf.Sqrt(dr * dr + dz * dz), -0.9f, 1f);
        }

        void RlInkDisc(Vector3 c, float r)
        {
            const int m = 14;
            Vector3 x = pvRight * r, y = pvUp * r;
            float[] cu = MsCos(m), su = MsSin(m);
            for (int j = 1; j + 1 < m; j++)
            {
                RlInkVtx(c + x); RlInkVtx(c + x * cu[j] + y * su[j]); RlInkVtx(c + x * cu[j + 1] + y * su[j + 1]);
            }
        }

        /// The edge of a standing shape: a ribbon out from its foot toward you, from its top on the far side, and its corners' sides
        /// (none round a see-through one: a shadow or a wash).
        void RlInkRound(int e, float z0, float z1, bool solid)
        {
            if (!solid)
                return;
            for (int i = 0; i < e; i++)
            {
                V2 na = new V2(rlVn[i * 2].x, rlVn[i * 2].y), nb = new V2(rlVn[i * 2 + 1].x, rlVn[i * 2 + 1].y);
                V2 a = rlEa[i], b = rlEb[i], ao = a + na * rlEdgeW, bo = b + nb * rlEdgeW;
                if (RlFacing(a, rlEn[i], z1))
                    RlInkQuad(RlWorld(ao, z0), RlWorld(bo, z0), RlWorld(bo, z1), RlWorld(ao, z1));
                RlInkQuad(RlWorld(a, z1), RlWorld(b, z1), RlWorld(bo, z1), RlWorld(ao, z1));
                RlInkQuad(RlWorld(a, z0), RlWorld(b, z0), RlWorld(bo, z0), RlWorld(ao, z0));
            }
        }

        /// The outline's corner directions: halfway between the two edges that meet there (its z: how much further a bevel goes in).
        void RlCorners(int e)
        {
            for (int i = 0; i < e; i++)
                for (int s = 0; s < 2; s++)
                {
                    V2 p = s == 0 ? rlEa[i] : rlEb[i], m = rlEn[i];
                    float far = 1f, soft = 0f;
                    for (int q = 1; q < e; q++)
                    {
                        int j = s == 0 ? (i + e - q) % e : (i + q) % e;  // (its neighbour first)
                        if (!RlSame(rlEa[j], p) && !RlSame(rlEb[j], p))
                            continue;
                        float dot = rlEn[i].Dot(rlEn[j]);
                        V2 sum = rlEn[i] + rlEn[j];
                        if (dot > -0.95f)
                        {
                            m = sum.Normalized();
                            far = Mathf.Min(2.2f, 1f / Mathf.Max(0.3f, m.Dot(rlEn[i])));
                            soft = dot > 0.8f ? 1f : 0f;
                        }
                        break;
                    }
                    rlVn[i * 2 + s] = new Vector3(m.X, m.Y, far + soft * 10f);  // (over 10: a smooth corner)
                }
        }

        /// Any other shape: a blade when it is long, straight and pointed; else a slab with bevelled edges.
        bool RlSlab(int n, int e, float z0, float h, Color own)
        {
            float round = 0f;
            for (int i = 0; i < e; i++)
                round += (rlEb[i] - rlEa[i]).Length;
            float half = rlTArea / Mathf.Max(0.1f, round);  // (a band's half width, a square's quarter side)
            bool blade = rlTA > rlTB * 2.4f && e <= 14 && n > 1 && n != 2 && rlTB * rlPx > 2f && RlCovers(n, rlTc) && RlCovers(n, rlTc + rlTx * (rlTA * 0.45f)) && RlCovers(n, rlTc - rlTx * (rlTA * 0.45f));
            float edge = blade ? z0 + h * 0.4f : z0, top = z0 + h;
            float bev = Mathf.Min(h * 0.45f, half * 0.8f);
            if (bev * rlPx < 0.7f)
                bev = 0f;
            if (blade)
            {
                float reach = Mathf.Max(0f, rlTA - rlTB * 1.6f);
                h = Mathf.Min(h, rlTB * 1.1f);
                edge = z0 + h * 0.35f; top = z0 + h;
                for (int i = 0; i < e; i++)
                {
                    V2 a = rlEa[i], b = rlEb[i];
                    V2 a1 = rlTc + rlTx * Mathf.Clamp((a - rlTc).Dot(rlTx), -reach, reach), b1 = rlTc + rlTx * Mathf.Clamp((b - rlTc).Dot(rlTx), -reach, reach);
                    V2 m = (a + b) * 0.5f;
                    Vector3 way = RlWay(rlEn[i] * 0.62f, 0.78f), down = RlWay(rlEn[i], -0.25f);
                    if (RlSeen(m, z0, down))
                    {
                        glCur = MsShade(own, down);
                        RlVtx(a, z0); RlVtx(b, z0); RlVtx(b, edge); RlVtx(a, z0); RlVtx(b, edge); RlVtx(a, edge);
                    }
                    if (RlSeen(m, edge, way))
                    {
                        glCur = MsShade(own, way);
                        RlVtx(a, edge); RlVtx(b, edge); RlVtx(b1, top);
                        if ((a1 - b1).LengthSq > 0.0004f) { RlVtx(a, edge); RlVtx(b1, top); RlVtx(a1, top); }
                    }
                }
                RlInkRound(e, z0, edge, own.a > 0.8f);
                return true;
            }
            for (int i = 0; i < e; i++)
            {
                V2 a = rlEa[i], b = rlEb[i];
                Vector3 va = rlVn[i * 2], vb = rlVn[i * 2 + 1];
                V2 na = va.z > 10f ? new V2(va.x, va.y) : rlEn[i], nb = vb.z > 10f ? new V2(vb.x, vb.y) : rlEn[i];
                if (RlFacing((a + b) * 0.5f, rlEn[i], top))
                {
                    Color ca = MsShade(own, RlWay(na, 0f)), cb = MsShade(own, RlWay(nb, 0f));
                    Color la = RlShade(ca, 0.72f), lb = RlShade(cb, 0.72f);  // (darker at the foot)
                    glCur = la; RlVtx(a, z0); glCur = lb; RlVtx(b, z0); glCur = cb; RlVtx(b, top - bev);
                    glCur = la; RlVtx(a, z0); glCur = cb; RlVtx(b, top - bev); glCur = ca; RlVtx(a, top - bev);
                }
                if (bev <= 0f || !RlSeen(a, top, RlWay(rlEn[i] * 0.7f, 0.7f)))
                    continue;
                V2 a1 = RlIn(a, va, bev), b1 = RlIn(b, vb, bev);
                Color ea = MsShade(own, RlWay(na * 0.72f, 0.69f)), eb = MsShade(own, RlWay(nb * 0.72f, 0.69f));
                glCur = ea; RlVtx(a, top - bev); glCur = eb; RlVtx(b, top - bev); RlVtx(b1, top);
                glCur = ea; RlVtx(a, top - bev); glCur = eb; RlVtx(b1, top); glCur = ea; RlVtx(a1, top);
            }
            glCur = MsShade(own, RlWay(V2.Zero, 1f));
            for (int i = 0; i < n * 3; i++)
            {
                V2 p = rlTri[i];
                if (bev > 0f)
                    for (int j = 0; j < e; j++)
                    {
                        if (RlSame(rlEa[j], p)) { p = RlIn(p, rlVn[j * 2], bev); break; }
                        if (RlSame(rlEb[j], p)) { p = RlIn(p, rlVn[j * 2 + 1], bev); break; }
                    }
                RlVtx(p, top);
            }
            RlInkRound(e, z0, top - bev, own.a > 0.8f);
            return true;
        }

        static V2 RlIn(V2 p, Vector3 v, float bev) => p - new V2(v.x, v.y) * (bev * (v.z > 10f ? v.z - 10f : v.z));
    }
}
