using UnityEngine;

namespace Arena
{
    /// Moving floors' look (Docs/MovingFloors.md, Core/MovingFloors.cs), drawn over the pits and under the fog veil and the walls: each
    /// floor at its pose now, its shadow cast on the pit's bottom far below (with the pit's parallax, `PitBottom`), and the GHOST of its
    /// next pose (the shifting walls' dashed gold outline) before it moves. By kind: a PLATFORM plain; a RETRACTING floor with a red
    /// dashed warning edge; a CRUMBLING floor cracked, shaking harder as it goes, then sinking away down the shaft and fading, and a faint
    /// outline where it will come back. The look: the walls' Slate hologram laid flat (`DrawFloorHolo`; picked Dec 4 over a stone slab
    /// and a floor tile). In the 3D view it's a slab over a real shaft (Views/ThreeD/ThreeDFloors.cs). Preview `FLOORCELL=1 [FLOORAT=<clock>] ZOOM=1.6 EXPANDMAP=0 GRIDCORE=1 NOOFFER=1 shot.sh x hud 1 0 1`.
    public partial class ArenaApp
    {
        const float FloorSinkTime = 0.6f;  // a crumbled floor's fall away down the shaft
        readonly V2[] floorQ = new V2[8], floorLow = new V2[8], floorGhost = new V2[8];

        void DrawMovingFloors(float t)
        {
            var floors = game.ActiveFloors;
            if (floors.Length == 0)
                return;
            float clock = game.TrapClock;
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
                var pd = overPit ? PitBottomAt(pi) : default(PitDepth);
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
                bool falling = false;
                if (Pv3D)  // (the 3D view: a slab over a real shaft, Views/ThreeD/ThreeDFloors.cs)
                    falling = overPit && TdFloorUnder(floorQ, pi, 0.5f * TdFloorPull * sink * sink * FloorSinkTime * FloorSinkTime, a);
                else if (overPit)  // its shadow on the bottom, far below
                {
                    for (int k = 0; k < 8; k++)
                        floorLow[k] = pd.Of(floorQ[k]);
                    ConvexFill(floorLow, new Rgba(0f, 0f, 0f, 0.5f * a));
                }
                if (sink > 0f && overPit && !Pv3D)
                {
                    // falling away: down the shaft and smaller
                    V2 c = ShiftingWalls.Middle(floorQ);
                    float d = sink * sink * 0.85f;
                    for (int k = 0; k < 8; k++)
                        floorQ[k] = c + (floorQ[k] - c) * (1f - 0.4f * sink) + (pd.Of(c) - c) * d;
                }
                DrawFloorHolo(floorQ, a, t);
                if (f.Kind == FloorKind.Crumbling)
                    DrawFloorCracks(floorQ, pose, (uint)i, 0.35f + 0.65f * Mathf.Max(shake, sink > 0f ? 1f : 0f), a);
                if (f.Kind == FloorKind.Retracting)
                    DrawFloorWarn(floorQ, a, t);
                if (falling)
                    PvHoleEnd();
                if (m.GhostOn(clock) && f.Kind != FloorKind.Crumbling)
                {
                    ShiftingWalls.Corners(m.NextPose(clock), floorGhost);
                    DrawShiftGhost(floorGhost, 1f - pose.Wait / ShiftingWalls.GhostLead, t);
                }
            }
        }

        /// The walls' Slate hologram laid flat (the owner's pick, Dec 4): fainter than a wall, its scanlines drifting, a bright rim.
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
    }
}
