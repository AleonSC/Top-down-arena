using UnityEngine;

namespace Arena
{
    /// Moving floors' look (Docs/MovingFloors.md, Core/MovingFloors.cs), drawn over the pits and under the fog veil and the walls: each
    /// floor at its pose now, its shadow cast on the pit's bottom far below (with the pit's parallax, `PitBottom`), and the GHOST of its
    /// next pose (the shifting walls' dashed gold outline) before it moves. By kind: a PLATFORM plain; a RETRACTING floor with a red
    /// dashed warning edge; a CRUMBLING floor cracked, shaking harder as it goes, then sinking away down the shaft and fading, and a faint
    /// outline where it will come back. Three looks to pick from (`FloorLook`): 0 STONE SLAB (the pits' ledge stone, a lit edge and a
    /// thick side down into the void), 1 HOLOGRAM (the walls' Slate hologram, laid flat), 2 FLOOR TILE (a piece of the floor grid with a
    /// gold rim and corner brackets). Preview `FLOORCELL=1 [FLOORLOOK=<0-2>] [FLOORAT=<clock>] EXPANDMAP=0 GRIDCORE=1 NOOFFER=1
    /// shot.sh x hud 1 0 1`.
    public partial class ArenaApp
    {
        public static int FloorLook = 0;  // which look (the pick; preview FLOORLOOK)
        const float FloorSinkTime = 0.6f;  // a crumbled floor's fall away down the shaft
        const float FloorThick = 0.07f;    // the stone slab's side: this far down the shaft
        static readonly Rgba FloorTileInk = new Rgba(0.035f, 0.042f, 0.07f);
        readonly V2[] floorQ = new V2[8], floorLow = new V2[8], floorGhost = new V2[8];

        void DrawMovingFloors(float t)
        {
            var floors = game.ActiveFloors;
            if (floors.Length == 0)
                return;
            float clock = game.TrapClock;
            var pits = game.ActivePits;
            for (int i = 0; i < floors.Length; i++)
            {
                var f = floors[i];
                var m = f.Motion;
                if (game.FogHidesStill(m.Mid))
                    continue;
                var pose = m.PoseAt(clock);
                float ct = f.Kind == FloorKind.Crumbling ? game.CrumbleT(i) : -1f;
                float shake = ct >= 0f && ct < Game.CrumbleShake ? ct / Game.CrumbleShake : 0f;
                float sink = ct >= Game.CrumbleShake ? (ct - Game.CrumbleShake) / FloorSinkTime : 0f;
                int pi = game.PitAt(pose.Mid);
                bool overPit = pi >= 0;
                var pd = overPit ? PitBottom(pits[pi]) : default(PitDepth);
                if (sink >= 1f)
                {
                    // gone: a faint dashed outline where it comes back, brightening as it nears
                    ShiftingWalls.Corners(pose, floorGhost);
                    float back = Mathf.Clamp01((ct - Game.CrumbleShake) / Game.CrumbleGone);
                    DrawFloorOutline(floorGhost, CrtStyle.Gold.ToRgba(0.08f + 0.3f * back * back), t);
                    continue;
                }
                if (shake > 0f)
                    pose.Mid += new V2(Mathf.Sin(t * 91f), Mathf.Cos(t * 77f)) * (0.6f + 2.2f * shake);
                ShiftingWalls.Corners(pose, floorQ);
                float a = 1f - Mathf.Clamp01(sink);
                // its shadow on the bottom, far below
                if (overPit)
                {
                    for (int k = 0; k < 8; k++)
                        floorLow[k] = pd.Of(floorQ[k]);
                    ConvexFill(floorLow, new Rgba(0f, 0f, 0f, 0.5f * a));
                }
                if (sink > 0f && overPit)
                {
                    // falling away: down the shaft and smaller
                    V2 c = ShiftingWalls.Middle(floorQ);
                    float d = sink * sink * 0.85f;
                    for (int k = 0; k < 8; k++)
                        floorQ[k] = c + (floorQ[k] - c) * (1f - 0.4f * sink) + (pd.Of(c) - c) * d;
                }
                switch (FloorLook)
                {
                    case 1: DrawFloorHolo(floorQ, a, t); break;
                    case 2: DrawFloorTile(floorQ, pose, a); break;
                    default: DrawFloorStone(floorQ, pd, overPit && sink <= 0f, a); break;
                }
                if (f.Kind == FloorKind.Crumbling)
                    DrawFloorCracks(floorQ, pose, (uint)i, 0.35f + 0.65f * Mathf.Max(shake, sink > 0f ? 1f : 0f), a);
                if (f.Kind == FloorKind.Retracting)
                    DrawFloorWarn(floorQ, a, t);
                if (m.GhostOn(clock) && f.Kind != FloorKind.Crumbling)
                {
                    ShiftingWalls.Corners(m.NextPose(clock), floorGhost);
                    DrawShiftGhost(floorGhost, 1f - pose.Wait / ShiftingWalls.GhostLead, t);
                }
            }
        }

        /// 0 STONE SLAB: the ledge's stone, a thick side down into the void (the side facing you), a lit edge on top, a dim gold line.
        void DrawFloorStone(V2[] q, PitDepth pd, bool side, float a)
        {
            V2 mid = ShiftingWalls.Middle(q);
            if (side)
                for (int i = 0; i < q.Length; i++)
                {
                    V2 p = q[i], r = q[(i + 1) % q.Length];
                    if (p.DistanceSq(r) < 1f)
                        continue;
                    V2 dir = (r - p).Normalized(), n = new V2(dir.Y, -dir.X);
                    if (n.Dot(p - mid) < 0f)
                        n = -n;  // (outward)
                    V2 pl = p + (pd.Of(p) - p) * FloorThick, rl = r + (pd.Of(r) - r) * FloorThick;
                    Quad(p, r, rl, pl, PitWallShade(-n, 1).WithAlpha(a));
                }
            ConvexFill(q, PitStone.WithAlpha(a));
            ConvexFill(q, new Rgba(0f, 0f, 0f, 0.18f * a));
            for (int i = 0; i < q.Length; i++)
            {
                V2 p = q[i], r = q[(i + 1) % q.Length];
                if (p.DistanceSq(r) < 1f)
                    continue;
                V2 dir = (r - p).Normalized(), n = new V2(dir.Y, -dir.X);
                if (n.Dot(p - mid) < 0f)
                    n = -n;
                float lit = Mathf.Clamp01(n.X * PitLight.X + n.Y * PitLight.Y);
                Line(p - n * 2f, r - n * 2f, 2f, PitStoneHi.WithAlpha((0.15f + 0.7f * lit) * a));
            }
            PolyOutline(q, mid, 0f, 1f, PitGold.WithAlpha(0.45f * a));
        }

        /// 1 HOLOGRAM: the walls' Slate hologram laid flat, fainter than a wall, its scanlines and a bright rim.
        void DrawFloorHolo(V2[] q, float a, float t)
        {
            ConvexFill(q, Slate.WithAlpha(0.8f * a));
            ConvexFill(q, Ink.WithAlpha(WallHoloTint * 0.6f * a));
            float y0 = float.MaxValue, y1 = float.MinValue;
            foreach (var p in q)
            {
                y0 = Mathf.Min(y0, p.Y);
                y1 = Mathf.Max(y1, p.Y);
            }
            var scan = Ink.WithAlpha(WallHoloScan * 0.8f * a);
            float drift = (t * 6f) % WallScanStep;
            for (float y = Mathf.Ceil(y0 / WallScanStep) * WallScanStep + drift; y < y1; y += WallScanStep)
                if (ConvexSpan(q, y + 0.5f, out float x0, out float x1))
                    FillRect(x0, y, x1 - x0, Mathf.Min(1f, y1 - y), scan);
            V2 mid = ShiftingWalls.Middle(q);
            PolyOutline(q, mid, 3f, 6f, Ink.WithAlpha(WallHoloRim * a));
            PolyOutline(q, mid, 0f, 2f, Ink.WithAlpha(0.7f * a));
        }

        /// 2 FLOOR TILE: a piece of the floor, its grid turning with it, a gold rim and corner brackets.
        void DrawFloorTile(V2[] q, ShiftPose pose, float a)
        {
            ConvexFill(q, FloorTileInk.WithAlpha(a));
            float co = Mathf.Cos(pose.Rot), si = Mathf.Sin(pose.Rot);
            V2 ux = new V2(co, si), uy = new V2(-si, co);
            float hw = pose.Form.HW, hh = pose.Form.HH;
            var grid = PitGridInk.WithAlpha(0.22f * a);
            for (float u = -Mathf.Floor(hw / 25f) * 25f; u <= hw; u += 25f)
                ClipLine(q, pose.Mid + ux * u - uy * (hh + 2f), pose.Mid + ux * u + uy * (hh + 2f), 1f, grid);
            for (float v = -Mathf.Floor(hh / 25f) * 25f; v <= hh; v += 25f)
                ClipLine(q, pose.Mid + uy * v - ux * (hw + 2f), pose.Mid + uy * v + ux * (hw + 2f), 1f, grid);
            V2 mid = ShiftingWalls.Middle(q);
            PolyOutline(q, mid, 0f, 6f, PitGold.WithAlpha(0.12f * a));
            PolyOutline(q, mid, 0f, 1.6f, PitGold.WithAlpha(0.75f * a));
            for (int sx = -1; sx <= 1; sx += 2)  // (brackets at the box's corners)
                for (int sy = -1; sy <= 1; sy += 2)
                {
                    V2 c = pose.Mid + ux * (sx * hw) + uy * (sy * hh);
                    Line(c, c - ux * (sx * Mathf.Min(14f, hw)), 3f, PitGold.WithAlpha(0.9f * a));
                    Line(c, c - uy * (sy * Mathf.Min(14f, hh)), 3f, PitGold.WithAlpha(0.9f * a));
                }
        }

        /// A crumbling floor's cracks from near its middle out toward the edge (`k`: how far they've run), the same every frame.
        void DrawFloorCracks(V2[] q, ShiftPose pose, uint seed, float k, float a)
        {
            float co = Mathf.Cos(pose.Rot), si = Mathf.Sin(pose.Rot);
            var ink = new Rgba(0f, 0f, 0f, 0.75f * a);
            for (int c = 0; c < 5; c++)
            {
                float ang = (c + Hash01(seed * 31u + (uint)c) * 0.7f) * Mathf.PI * 2f / 5f;
                V2 dir = new V2(Mathf.Cos(ang), Mathf.Sin(ang));
                V2 p = pose.Mid + new V2((Hash01(seed + 7u * (uint)c) - 0.5f) * pose.Form.HW * 0.4f, (Hash01(seed + 11u * (uint)c) - 0.5f) * pose.Form.HH * 0.4f);
                float reach = Mathf.Min(pose.Form.HW, pose.Form.HH) * k;
                for (int s = 0; s < 4; s++)
                {
                    float bend = (Hash01(seed * 7u + (uint)(c * 4 + s)) - 0.5f) * 1.1f;
                    V2 d = new V2(dir.X * Mathf.Cos(bend) - dir.Y * Mathf.Sin(bend), dir.X * Mathf.Sin(bend) + dir.Y * Mathf.Cos(bend));
                    V2 r = p + new V2(d.X * co - d.Y * si, d.X * si + d.Y * co) * (reach / 4f);
                    if (!ShiftingWalls.Contains(q, r))
                        break;
                    Line(p, r, 1.6f - s * 0.25f, ink);
                    p = r;
                }
            }
        }

        /// A retracting floor's warning: a red dashed line just inside its edge, crawling.
        void DrawFloorWarn(V2[] q, float a, float t)
        {
            V2 mid = ShiftingWalls.Middle(q);
            var red = CrtStyle.Danger.ToRgba(0.7f * a);
            for (int i = 0; i < q.Length; i++)
            {
                V2 p = q[i], r = q[(i + 1) % q.Length];
                if (p.DistanceSq(r) < 1f)
                    continue;
                V2 dir = (r - p).Normalized(), n = new V2(-dir.Y, dir.X);
                if (n.Dot(mid - p) < 0f)
                    n = -n;
                PhosDash(p + n * 6f, r + n * 6f, 8f, 6f, t * 18f, 2f, red);
            }
        }

        void DrawFloorOutline(V2[] q, Rgba c, float t)
        {
            for (int i = 0; i < q.Length; i++)
            {
                V2 p = q[i], r = q[(i + 1) % q.Length];
                if (p.DistanceSq(r) >= 1f)
                    PhosDash(p, r, 6f, 8f, t * 10f, 1.5f, c);
            }
        }

        /// The part of segment a-b inside a convex polygon, drawn.
        void ClipLine(V2[] q, V2 a, V2 b, float w, Rgba c)
        {
            float t0 = 0f, t1 = 1f;
            V2 mid = ShiftingWalls.Middle(q), d = b - a;
            for (int i = 0; i < q.Length; i++)
            {
                V2 p = q[i], r = q[(i + 1) % q.Length];
                if (p.DistanceSq(r) < 1e-4f)
                    continue;
                V2 e = r - p, n = new V2(-e.Y, e.X);
                if (n.Dot(mid - p) < 0f)
                    n = -n;  // (inward)
                float num = n.Dot(a - p), den = n.Dot(d);
                if (Mathf.Abs(den) < 1e-6f)
                {
                    if (num < 0f)
                        return;
                    continue;
                }
                float u = -num / den;
                if (den > 0f) t0 = Mathf.Max(t0, u);
                else t1 = Mathf.Min(t1, u);
                if (t0 >= t1)
                    return;
            }
            Line(a + d * t0, a + d * t1, w, c);
        }
    }
}
