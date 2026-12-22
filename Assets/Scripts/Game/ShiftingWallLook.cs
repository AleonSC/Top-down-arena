using UnityEngine;

namespace Arena
{
    /// The shifting walls' look (Docs/ShiftingWalls.md, Core/ShiftingWalls.cs): each at its pose now in the walls' own Slate look (the slab,
    /// the hologram tint and scanlines, the rim and the crisp outline: LayoutLook.cs), so a moving wall looks like the other walls; and the
    /// GHOST, a dashed gold outline of its next pose for the last `ShiftingWalls.GhostLead` s of each pause. Preview
    /// `SHIFTCELL=1 [SHIFTAT=<clock>] EXPANDMAP=0 GRIDCORE=1 NOOFFER=1 shot.sh x hud 1 0 1`.
    public partial class ArenaApp
    {
        readonly V2[] shiftGhost = new V2[8];

        /// Over the static walls: every shifting wall in view, then the ghosts.
        void DrawShiftWalls(float t)
        {
            var walls = game.ShiftWallsNow;
            if (walls.Length == 0)
                return;
            float clock = game.TrapClock;
            float a = Mathf.Clamp01(game.LayoutAge / 0.35f) * WallBrightness;
            WallView();
            foreach (var s in walls)
                if (WallSeenAt(s.Mid, s.Reach))
                {
                    PvTall(s.Mid, s.Reach, PvWallH, true);  // (the 3D view: as high as the walls, Views/Models/ReliefThings.cs)
                    DrawShiftSlab(s.CornersAt(clock), a);
                    PvTallEnd();
                }
            foreach (var s in walls)
                if (WallSeenAt(s.Mid, s.Reach) && s.GhostOn(clock))
                {
                    var p = s.PoseAt(clock);
                    ShiftingWalls.Corners(s.NextPose(clock), shiftGhost);
                    DrawShiftGhost(shiftGhost, 1f - p.Wait / ShiftingWalls.GhostLead, t);
                }
        }

        /// One wall's pose as a Slate slab: fill and tint, scanlines across it on the world-fixed grid, the rim inside, the outline.
        void DrawShiftSlab(V2[] q, float a)
        {
            ConvexFill(q, Slate.WithAlpha(a));
            ConvexFill(q, Ink.WithAlpha(WallHoloTint * a));
            float y0 = float.MaxValue, y1 = float.MinValue;
            foreach (var p in q)
            {
                y0 = Mathf.Min(y0, p.Y);
                y1 = Mathf.Max(y1, p.Y);
            }
            var scan = Ink.WithAlpha(WallHoloScan * a);
            for (float y = Mathf.Ceil(y0 / WallScanStep) * WallScanStep; y < y1; y += WallScanStep)
                if (ConvexSpan(q, y + 0.5f, out float x0, out float x1))
                    FillRect(x0, y, x1 - x0, Mathf.Min(1f, y1 - y), scan);
            V2 mid = ShiftingWalls.Middle(q);
            PolyOutline(q, mid, 4f, 8f, Ink.WithAlpha(WallHoloRim * a));  // (the hologram's brighter rim, inside the edge)
            PolyOutline(q, mid, 0f, 10f, Ink.WithAlpha(0.10f * a));
            PolyOutline(q, mid, 0f, 2f, Ink.WithAlpha(0.85f * a));
        }

        /// The GHOST: the next pose as a dashed gold outline, brightening as the move nears (k 0 to 1), the dashes crawling.
        void DrawShiftGhost(V2[] q, float k, float t)
        {
            var gold = CrtStyle.Gold.ToRgba(0.35f + 0.55f * Mathf.Clamp01(k));
            var glow = CrtStyle.Gold.ToRgba(0.10f + 0.12f * Mathf.Clamp01(k));
            for (int i = 0; i < q.Length; i++)
            {
                V2 a = q[i], b = q[(i + 1) % q.Length];
                if (a.DistanceSq(b) < 1f)
                    continue;
                PhosDash(a, b, 10f, 7f, t * 24f, 6f, glow);
                PhosDash(a, b, 10f, 7f, t * 24f, 2f, gold);
            }
        }

        /// A convex polygon filled (a fan from its first corner).
        void ConvexFill(V2[] q, Rgba c)
        {
            SetColor(c);
            for (int i = 1; i + 1 < q.Length; i++)
                Tri(q[0], q[i], q[i + 1]);
        }

        /// Where the row at y crosses a convex polygon (false: it misses).
        static bool ConvexSpan(V2[] q, float y, out float x0, out float x1)
        {
            x0 = float.MaxValue;
            x1 = float.MinValue;
            for (int i = 0; i < q.Length; i++)
            {
                V2 a = q[i], b = q[(i + 1) % q.Length];
                if ((a.Y <= y && b.Y > y) || (b.Y <= y && a.Y > y))
                {
                    float x = a.X + (y - a.Y) / (b.Y - a.Y) * (b.X - a.X);
                    x0 = Mathf.Min(x0, x);
                    x1 = Mathf.Max(x1, x);
                }
            }
            return x1 > x0;
        }

        /// Each edge drawn `inset` px in from the polygon's edge, each a little past its ends so the corners close.
        void PolyOutline(V2[] q, V2 mid, float inset, float width, Rgba c)
        {
            for (int i = 0; i < q.Length; i++)
            {
                V2 a = q[i], b = q[(i + 1) % q.Length];
                float len = a.DistanceTo(b);
                if (len < 0.5f)
                    continue;
                V2 dir = (b - a) / len, n = new V2(-dir.Y, dir.X);
                if (n.Dot(mid - a) < 0f)
                    n = -n;  // (inward)
                float ext = Mathf.Min(width * 0.5f, len * 0.5f);
                V2 off = n * inset;
                Line(a + off - dir * ext, b + off + dir * ext, width, c);
            }
        }
    }
}
