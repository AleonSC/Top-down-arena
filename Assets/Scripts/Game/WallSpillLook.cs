using UnityEngine;

namespace Arena
{
    /// The walls casting light (Visual effects on, look 1 "Neon spill" of the lighting mockups): the neon of every wall
    /// and pillar throws a soft glow of the walls' colour (`Ink`, the coming boss's) across the floor next to it.
    /// Drawn in the additive glow pass (DrawWallSpill, from Juice.cs DrawGlowPass). Boxes glow only on their outside
    /// (each outside edge's open side is worked out once per wall shape and kept); pillars glow all round.
    public partial class ArenaApp
    {
        const float SpillWide = 70f, SpillWideA = 0.16f;    // the wide wash
        const float SpillNear = 22f, SpillNearA = 0.2f;     // the bright band hugging the wall
        const float RevealSpillStep = 25f;  // a revealing mystery room: its walls' light worked out in bits this long
        const float PillarSpill = 2.6f, PillarSpillA = 0.28f, PillarCore = 1.4f, PillarCoreA = 0.22f;  // x the pillar's radius

        SolidUnion spillFor;
        float[] spillSide = new float[0];  // per outside edge of spillFor: +1 or -1, which way its normal points to open floor

        /// DrawGlowPass: the light of the floor plan's walls and pillars on the floor.
        void DrawWallSpill()
        {
            var d = game.ActiveLayout;
            if (d == null)
                return;
            float a = Mathf.Clamp01(game.LayoutAge / 0.9f) * WallSpillAmt * arNeon;  // (a boss's own arena: no neon on its walls)  // comes up with the walls as they rise
            if (a <= 0.01f)
                return;
            V2 lo = new V2(-1e9f, -1e9f), hi = new V2(1e9f, 1e9f);
            if (CamZoomed)  // a big room: only what's near the view
            {
                V2 vh = ViewFloor(out V2 mid);  // (the floor on the screen, turned or tipped: Views/ViewMode.cs)
                float vx = vh.X + SpillWide, vy = vh.Y + SpillWide;
                lo = new V2(mid.X - vx, mid.Y - vy);
                hi = new V2(mid.X + vx, mid.Y + vy);
            }
            bool reveal = MysteryRevealOn();
            var u = SolidUnion.For(d.Solids, false, ref wallUnion);
            if (u != null && u.Edges.Length > 0)
            {
                SpillSides(u);
                var g = u.Edges;
                for (int i = 0, k = 0; i < g.Length; i += 4, k++)
                {
                    if (g[i + 2] < lo.X || g[i] > hi.X || g[i + 3] < lo.Y || g[i + 1] > hi.Y)
                        continue;
                    V2 p0 = new V2(g[i], g[i + 1]), p1 = new V2(g[i + 2], g[i + 3]);
                    V2 n = (p1 - p0).Normalized().Orthogonal() * spillSide[k];
                    if (reveal)  // a mystery room revealing: its walls light the floor only as the reveal shows them (MysteryDoorLook.cs)
                    {
                        int steps = Mathf.Max(1, Mathf.CeilToInt((p1 - p0).Length / RevealSpillStep));
                        for (int j = 0; j < steps; j++)
                        {
                            V2 q0 = V2.Lerp(p0, p1, (float)j / steps), q1 = V2.Lerp(p0, p1, (float)(j + 1) / steps);
                            float m = MysteryShownAt((q0 + q1) * 0.5f);
                            if (m <= 0.01f)
                                continue;
                            SpillBand(q0, q1, n, SpillWide, Ink, SpillWideA * a * m);
                            SpillBand(q0, q1, n, SpillNear, Ink, SpillNearA * a * m);
                        }
                        continue;
                    }
                    SpillBand(p0, p1, n, SpillWide, Ink, SpillWideA * a);
                    SpillBand(p0, p1, n, SpillNear, Ink, SpillNearA * a);
                }
            }
            foreach (var s in d.Solids)
                if (s.Round && !s.Edge && s.Pos.X + s.R > lo.X && s.Pos.X - s.R < hi.X && s.Pos.Y + s.R > lo.Y && s.Pos.Y - s.R < hi.Y)
                {
                    float m = reveal ? MysteryShownAt(s.Pos) : 1f;
                    GlowDisc(s.Pos, s.R * PillarSpill, Ink, PillarSpillA * a * m);
                    GlowDisc(s.Pos, s.R * PillarCore, Ink, PillarCoreA * a * m);
                }
        }

        /// Which side of each outside edge is open floor: the side whose point just off the edge's middle is in no box.
        void SpillSides(SolidUnion u)
        {
            if (spillFor == u && spillSide.Length * 4 == u.Edges.Length)
                return;
            spillFor = u;
            var g = u.Edges;
            spillSide = new float[g.Length / 4];
            for (int i = 0, k = 0; i < g.Length; i += 4, k++)
            {
                V2 p0 = new V2(g[i], g[i + 1]), p1 = new V2(g[i + 2], g[i + 3]);
                V2 n = (p1 - p0).Normalized().Orthogonal();
                spillSide[k] = InUnion(u, (p0 + p1) * 0.5f + n * 2f) ? -1f : 1f;
            }
        }

        static bool InUnion(SolidUnion u, V2 p)
        {
            var f = u.Fills;
            for (int i = 0; i < f.Length; i += 4)
                if (p.X > f[i] && p.X < f[i] + f[i + 2] && p.Y > f[i + 1] && p.Y < f[i + 1] + f[i + 3])
                    return true;
            return false;
        }

        /// Light on one side of a wall edge, fading out over `w` like a GlowDisc (full, 0.38 at 30%, none at the rim),
        /// with a quarter fan past each end at half strength, so the two edges meeting at a box's corner round it off.
        void SpillBand(V2 p0, V2 p1, V2 n, float w, Rgba col, float a)
        {
            if (glClipOn)  // (a clipped preview: through VTri's clipping)
            {
                SpillBandWorld(p0, p1, n, w, col, a);
                return;
            }
            // The same triangles as SpillBandWorld, in the same order, but each corner put on screen once (Px) rather
            // than once for every triangle it's in: a wall edge was 66 of them a band, now 22.
            Rgba on = col.WithAlpha(a), mid = col.WithAlpha(a * 0.38f), off = col.WithAlpha(0f);
            V2 m = n * (w * 0.3f), o = n * w;
            Vector3 P0 = Px(p0), P1 = Px(p1), M0 = Px(p0 + m), M1 = Px(p1 + m), O0 = Px(p0 + o), O1 = Px(p1 + o);
            VTriPx(O0, off, O1, off, M1, mid);
            VTriPx(O0, off, M1, mid, M0, mid);
            VTriPx(M0, mid, M1, mid, P1, on);
            VTriPx(M0, mid, P1, on, P0, on);
            V2 along = (p1 - p0).Normalized();
            SpillFanPx(p1, P1, n, along, w, col, a * 0.5f);
            SpillFanPx(p0, P0, n, -along, w, col, a * 0.5f);
        }

        // The quarter fan's directions (cos, sin of i/3 of a right angle), as SpillFan works them out.
        static readonly float[] SpillFanCos = { Mathf.Cos(0f), Mathf.Cos(MathX.Pi / 2f * 1 / 3), Mathf.Cos(MathX.Pi / 2f * 2 / 3), Mathf.Cos(MathX.Pi / 2f * 3 / 3) };
        static readonly float[] SpillFanSin = { Mathf.Sin(0f), Mathf.Sin(MathX.Pi / 2f * 1 / 3), Mathf.Sin(MathX.Pi / 2f * 2 / 3), Mathf.Sin(MathX.Pi / 2f * 3 / 3) };
        readonly Vector3[] spillOut = new Vector3[4], spillIn = new Vector3[4];

        /// SpillFan with each point put on screen once; `cPx` is c already on screen.
        void SpillFanPx(V2 c, Vector3 cPx, V2 n, V2 e, float w, Rgba col, float a)
        {
            Rgba on = col.WithAlpha(a), mid = col.WithAlpha(a * 0.38f), off = col.WithAlpha(0f);
            for (int i = 0; i <= 3; i++)
            {
                V2 d = n * SpillFanCos[i] + e * SpillFanSin[i];
                spillOut[i] = Px(c + d * w);
                spillIn[i] = Px(c + d * (w * 0.3f));
            }
            for (int i = 0; i < 3; i++)
            {
                VTriPx(spillOut[i], off, spillOut[i + 1], off, spillIn[i + 1], mid);
                VTriPx(spillOut[i], off, spillIn[i + 1], mid, spillIn[i], mid);
                VTriPx(spillIn[i], mid, spillIn[i + 1], mid, cPx, on);
            }
        }

        /// VTri for corners already on screen.
        void VTriPx(Vector3 pa, Rgba ca, Vector3 pb, Rgba cb, Vector3 pc, Rgba cc)
        {
            if (OffScreen(pa, pb, pc))
                return;
            SetColor(ca); Vtx(pa);
            SetColor(cb); Vtx(pb);
            SetColor(cc); Vtx(pc);
        }

        void SpillBandWorld(V2 p0, V2 p1, V2 n, float w, Rgba col, float a)
        {
            Rgba on = col.WithAlpha(a), mid = col.WithAlpha(a * 0.38f), off = col.WithAlpha(0f);
            V2 m = n * (w * 0.3f), o = n * w;
            VTri(p0 + o, off, p1 + o, off, p1 + m, mid);
            VTri(p0 + o, off, p1 + m, mid, p0 + m, mid);
            VTri(p0 + m, mid, p1 + m, mid, p1, on);
            VTri(p0 + m, mid, p1, on, p0, on);
            V2 along = (p1 - p0).Normalized();
            SpillFan(p1, n, along, w, col, a * 0.5f);
            SpillFan(p0, n, -along, w, col, a * 0.5f);
        }

        /// A quarter of a GlowDisc at `c`, between the directions `n` and `e`.
        void SpillFan(V2 c, V2 n, V2 e, float w, Rgba col, float a)
        {
            const int segs = 3;
            Rgba on = col.WithAlpha(a), mid = col.WithAlpha(a * 0.38f), off = col.WithAlpha(0f);
            for (int i = 0; i < segs; i++)
            {
                float t0 = MathX.Pi / 2f * i / segs, t1 = MathX.Pi / 2f * (i + 1) / segs;
                V2 d0 = n * Mathf.Cos(t0) + e * Mathf.Sin(t0), d1 = n * Mathf.Cos(t1) + e * Mathf.Sin(t1);
                VTri(c + d0 * w, off, c + d1 * w, off, c + d1 * (w * 0.3f), mid);
                VTri(c + d0 * w, off, c + d1 * (w * 0.3f), mid, c + d0 * (w * 0.3f), mid);
                VTri(c + d0 * (w * 0.3f), mid, c + d1 * (w * 0.3f), mid, c, on);
            }
        }
    }
}
