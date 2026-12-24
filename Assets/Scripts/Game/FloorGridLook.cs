using System.Collections.Generic;
using UnityEngine;

namespace Arena
{
    /// The arena floor's grid, the "Pressure grid" (mockup https://claude.ai/artifact/4N3zygv8yPS7mpCG8X4cQM): the 50 px (RoomTraps.Tile, world-anchored: traps snap to it)
    /// lines bow away from each player like a stretched sheet and trail a little behind them while they move, and
    /// light up in the player's class colour near them; a kill's ripple runs through it (Juice.cs `Warp`). Your Dodge sends a
    /// small burst ripple from where it started (`FloorDashBurst`).
    /// Profile > Look > Reactive floor design (ReactiveFloorUi.cs): Bending (the default) or Static (the lines stay straight, only
    /// the colour shows), and the pattern: this grid or one of the others in FloorStylesLook.cs.
    /// With Visual effects off it draws the plain grid, as before.
    public partial class ArenaApp
    {
        bool floorBend = true;  // Profile > Look > Reactive floor design (pref "floor_bend"; previews: FLOORBEND=0)
        public static bool PreviewFloorStatic;  // the preview's FLOORBEND=0
        public static float PreviewDashBurst = -1f;  // the preview's DASHBURST=<s>: a dash burst that old

        const float FloorViewPad = 96f;  // DrawFloorGrid's cut round the view: more than a line ever bends
        const float FloorSeg = 25f, FloorR = 120f, FloorPush = 9f, FloorDrag = 0.035f;
        float FloorStepY = RoomTraps.Tile;  // the square's height (the core's squares are a hair off square: CoreLayouts.SquareW/SquareH)
        float FloorStep = RoomTraps.Tile;  // the grid's square: the world's 50 px, or a grid piece's cell's own (CellLayouts.Square) while DrawRoomFloor draws one

        struct FloorPull { public V2 Pos, Vel; public Rgba Col; }
        readonly List<FloorPull> floorPulls = new List<FloorPull>();
        readonly Dictionary<int, V2> floorLast = new Dictionary<int, V2>(), floorVel = new Dictionary<int, V2>();
        Game floorDodgeGame;
        int floorDodges;  // the dodges your game had counted when the floor last looked (Game.Dodges)
        const float DashBurstPower = 0.7f, DashBurstLife = 0.4f;
        int floorFrame = -1;

        /// The floor stays rigid at walls, pillars, traps and pits: the bend fades out over FloorStiffR px as a point nears one
        /// (none on or in them), so the lines meet a wall straight and a trap's or pit's squares keep their shape.
        const float FloorStiffR = 50f;
        struct FloorRigid { public float X0, Y0, X1, Y1, R; public bool Round, Wall; }  // a box, or a disc round (X0, Y0); Wall: a wall, pillar or cover (not a trap or pit)
        readonly List<FloorRigid> floorRigid = new List<FloorRigid>();

        bool FloorBends => Juicy && floorBend && !PreviewFloorStatic;

        /// Who's on the floor this frame, with a smoothed velocity from how far each moved since the last frame.
        void GatherFloorPulls()
        {
            if (floorDemo)
                return;  // (the profile's preview filled them itself, ReactiveFloorUi.cs)
            if (floorFrame == Time.frameCount)
                return;
            floorFrame = Time.frameCount;
            floorPulls.Clear();
            floorRigid.Clear();
            if (!Juicy)
                return;
            if (PreviewDashBurst >= 0f)  // (by the player highest up the screen, clear of the HUD)
            {
                Player top = null;
                foreach (var p in game.Players.Values)
                    if (top == null || p.Disp.Y < top.Disp.Y)
                        top = p;
                if (top != null)
                    ripples.Add(new Ripple { Pos = top.Disp, T = PreviewDashBurst, Power = DashBurstPower, Life = DashBurstLife, Col = top.Def.Color });
                PreviewDashBurst = -1f;
            }
            FloorDashBurst();
            float dt = Mathf.Max(0.001f, Time.unscaledDeltaTime);
            foreach (var p in game.Players.Values)
            {
                V2 v = V2.Zero, last;
                if (floorLast.TryGetValue(p.Id, out last))
                {
                    V2 raw = (p.Disp - last) / dt;
                    if (raw.Length > 2000f)
                        raw = V2.Zero;  // a teleport or respawn, not a move
                    floorVel.TryGetValue(p.Id, out v);
                    v += (raw - v) * Mathf.Min(1f, dt * 12f);
                }
                floorLast[p.Id] = p.Disp;
                floorVel[p.Id] = v;
                floorPulls.Add(new FloorPull { Pos = p.Disp, Vel = game.Paused ? V2.Zero : v, Col = p.Def.Color });
            }
            GatherFloorRigid();
        }

        /// Where the floor can bend this frame: round each player (when bending) and each ripple's ring. Only the walls, traps
        /// and pits near one are gathered; with none, nothing is (and FloorWarp never asks).
        struct BendZone { public V2 C; public float In, Out; }
        readonly List<BendZone> bendZones = new List<BendZone>();

        bool NearBend(float x0, float y0, float x1, float y1)
        {
            x0 -= FloorStiffR; y0 -= FloorStiffR; x1 += FloorStiffR; y1 += FloorStiffR;
            foreach (var z in bendZones)
            {
                float nx = Mathf.Max(0f, Mathf.Max(x0 - z.C.X, z.C.X - x1)), ny = Mathf.Max(0f, Mathf.Max(y0 - z.C.Y, z.C.Y - y1));
                if (nx * nx + ny * ny > z.Out * z.Out)
                    continue;  // the box is past the zone's outer edge
                if (z.In > 0f)
                {
                    float fx = Mathf.Max(Mathf.Abs(x0 - z.C.X), Mathf.Abs(x1 - z.C.X)), fy = Mathf.Max(Mathf.Abs(y0 - z.C.Y), Mathf.Abs(y1 - z.C.Y));
                    if (fx * fx + fy * fy < z.In * z.In)
                        continue;  // the box is inside the ring's hole
                }
                return true;
            }
            return false;
        }

        /// The walls, pillars, traps and pits in view and near a bend (FloorWarp keeps the floor rigid near them).
        void GatherFloorRigid()
        {
            bendZones.Clear();
            if (FloorBends)
                foreach (var f in floorPulls)
                    bendZones.Add(new BendZone { C = f.Pos, In = 0f, Out = FloorR * 3f });
            foreach (var r in ripples)  // (Juice.cs Warp: points within 70 px of the front)
            {
                float front = r.T * 700f;
                bendZones.Add(new BendZone { C = r.Pos, In = Mathf.Max(0f, front - 70f), Out = front + 70f });
            }
            rigidAll = Juicy && (FloorStyle == 0 || FloorStyle == SightFloorStyle);  // (the tiles keep clear of traps and pits: every one in view, SightFloorLook.cs)
            if (bendZones.Count == 0 && !rigidAll)
            {
                FileFloorRigid();
                return;
            }
            if (floorDemo)  // the profile's preview: an open floor
            {
                FileFloorRigid();
                return;
            }
            float pad = FloorStiffR + FloorViewPad;
            rigidLo = new V2(float.MinValue, float.MinValue);
            rigidHi = new V2(float.MaxValue, float.MaxValue);
            if (CamZoomed)
            {
                V2 vh = ViewHalf();
                rigidLo = new V2(camFocus.X - vh.X - pad, camFocus.Y - vh.Y - pad);
                rigidHi = new V2(camFocus.X + vh.X + pad, camFocus.Y + vh.Y + pad);
            }
            AddRigidSolids(game.ActiveLayout?.Solids, true);
            AddRigidSolids(game.ActivePits, false);
            if (game.RoomsOn || game.BossArenaOn)
                foreach (var t in game.RoomTrapList)
                    if (t.Kind != TrapKind.Turret && t.Kind != TrapKind.Trapdoor)  // (a turret sits in its wall; a trapdoor shut is the floor itself, TrapdoorLook.cs)
                        AddRigid(t.Pos.X, t.Pos.Y, t.HalfX, t.HalfY, false);
            FileFloorRigid();
        }

        // floorRigid filed in square cells (each one listed in every cell within FloorStiffR of it), so FloorGive checks only
        // the few near a point instead of every wall in view (a grown map shows hundreds; the floor asks thousands of times a frame).
        float rigidCell = 64f, rigidX0, rigidY0;
        int rigidCols, rigidRows;
        int[] rigidStart = new int[1], rigidItems = new int[0];

        void RigidCells(FloorRigid r, out int cx0, out int cy0, out int cx1, out int cy1)
        {
            float x0 = r.Round ? r.X0 - r.R : r.X0, x1 = r.Round ? r.X0 + r.R : r.X1;
            float y0 = r.Round ? r.Y0 - r.R : r.Y0, y1 = r.Round ? r.Y0 + r.R : r.Y1;
            cx0 = Mathf.Clamp((int)((x0 - FloorStiffR - rigidX0) / rigidCell), 0, rigidCols - 1);
            cx1 = Mathf.Clamp((int)((x1 + FloorStiffR - rigidX0) / rigidCell), 0, rigidCols - 1);
            cy0 = Mathf.Clamp((int)((y0 - FloorStiffR - rigidY0) / rigidCell), 0, rigidRows - 1);
            cy1 = Mathf.Clamp((int)((y1 + FloorStiffR - rigidY0) / rigidCell), 0, rigidRows - 1);
        }

        void FileFloorRigid()
        {
            rigidCols = rigidRows = 0;
            if (floorRigid.Count == 0)
                return;
            float x0 = float.MaxValue, y0 = float.MaxValue, x1 = float.MinValue, y1 = float.MinValue;
            foreach (var r in floorRigid)
            {
                x0 = Mathf.Min(x0, r.Round ? r.X0 - r.R : r.X0); x1 = Mathf.Max(x1, r.Round ? r.X0 + r.R : r.X1);
                y0 = Mathf.Min(y0, r.Round ? r.Y0 - r.R : r.Y0); y1 = Mathf.Max(y1, r.Round ? r.Y0 + r.R : r.Y1);
            }
            // (the view box when following you; an edge wall can reach far past it)
            x0 = Mathf.Max(x0, rigidLo.X) - FloorStiffR; y0 = Mathf.Max(y0, rigidLo.Y) - FloorStiffR;
            x1 = Mathf.Min(x1, rigidHi.X) + FloorStiffR; y1 = Mathf.Min(y1, rigidHi.Y) + FloorStiffR;
            rigidCell = Mathf.Max(64f, Mathf.Max(x1 - x0, y1 - y0) / 96f);  // (at most ~96 x 96 cells)
            rigidX0 = x0;
            rigidY0 = y0;
            rigidCols = Mathf.Max(1, Mathf.CeilToInt((x1 - x0) / rigidCell));
            rigidRows = Mathf.Max(1, Mathf.CeilToInt((y1 - y0) / rigidCell));
            int n = rigidCols * rigidRows;
            if (rigidStart.Length < n + 1)
                rigidStart = new int[n + 1];
            System.Array.Clear(rigidStart, 0, n + 1);
            for (int i = 0; i < floorRigid.Count; i++)  // count each cell's, then lay them out (cell c's are rigidItems[start[c]..start[c+1]])
            {
                RigidCells(floorRigid[i], out int cx0, out int cy0, out int cx1, out int cy1);
                for (int cy = cy0; cy <= cy1; cy++)
                    for (int cx = cx0; cx <= cx1; cx++)
                        rigidStart[cy * rigidCols + cx + 1]++;
            }
            for (int c = 0; c < n; c++)
                rigidStart[c + 1] += rigidStart[c];
            if (rigidItems.Length < rigidStart[n])
                rigidItems = new int[rigidStart[n] * 2];
            var fill = rigidFill;
            if (fill.Length < n)
                fill = rigidFill = new int[n * 2];
            System.Array.Copy(rigidStart, fill, n);
            for (int i = 0; i < floorRigid.Count; i++)
            {
                RigidCells(floorRigid[i], out int cx0, out int cy0, out int cx1, out int cy1);
                for (int cy = cy0; cy <= cy1; cy++)
                    for (int cx = cx0; cx <= cx1; cx++)
                        rigidItems[fill[cy * rigidCols + cx]++] = i;
            }
        }

        int[] rigidFill = new int[0];

        V2 rigidLo, rigidHi;  // GatherFloorRigid's view box
        bool rigidAll;        // gather every one in view, not only those near a bend

        void AddRigidSolids(Solid[] solids, bool wall)
        {
            if (solids == null)
                return;
            foreach (var s in solids)
                if (s.Round) AddRigid(s.Pos.X, s.Pos.Y, s.R, s.R, true, wall);
                else AddRigid(s.Pos.X, s.Pos.Y, s.HW, s.HH, false, wall);
        }

        void AddRigid(float cx, float cy, float hw, float hh, bool round, bool wall = false)
        {
            if (cx + hw < rigidLo.X || cx - hw > rigidHi.X || cy + hh < rigidLo.Y || cy - hh > rigidHi.Y || !(rigidAll || NearBend(cx - hw, cy - hh, cx + hw, cy + hh)))
                return;
            floorRigid.Add(round ? new FloorRigid { X0 = cx, Y0 = cy, R = hw, Round = true, Wall = wall }
                : new FloorRigid { X0 = cx - hw, Y0 = cy - hh, X1 = cx + hw, Y1 = cy + hh, Wall = wall });
        }

        /// How freely the floor bends at (x, y): 0 on or in a wall, pillar, trap or pit, easing up to 1 FloorStiffR px off.
        float FloorGive(float x, float y)
        {
            float t = FloorRigidDist(x, y) / FloorStiffR;
            return t >= 1f ? 1f : t * t * (3f - 2f * t);
        }

        /// How far (x, y) is from the nearest gathered wall, pillar, trap or pit, up to FloorStiffR (0 on or in one).
        float FloorRigidDist(float x, float y)
        {
            if (rigidCols == 0)
                return FloorStiffR;
            int cx = (int)Mathf.Floor((x - rigidX0) / rigidCell), cy = (int)Mathf.Floor((y - rigidY0) / rigidCell);
            if (cx < 0 || cy < 0 || cx >= rigidCols || cy >= rigidRows)
                return FloorStiffR;  // (nothing within FloorStiffR: the cells reach that far past every one)
            int c = cy * rigidCols + cx;
            float best = FloorStiffR * FloorStiffR;
            for (int k = rigidStart[c], end = rigidStart[c + 1]; k < end; k++)
            {
                var r = floorRigid[rigidItems[k]];
                float d2;
                if (r.Round)
                {
                    float dx = x - r.X0, dy = y - r.Y0, reach = r.R + FloorStiffR;
                    if (Mathf.Abs(dx) >= reach || Mathf.Abs(dy) >= reach)
                        continue;
                    float d = Mathf.Max(0f, Mathf.Sqrt(dx * dx + dy * dy) - r.R);
                    d2 = d * d;
                }
                else
                {
                    float dx = Mathf.Max(0f, Mathf.Max(r.X0 - x, x - r.X1)), dy = Mathf.Max(0f, Mathf.Max(r.Y0 - y, y - r.Y1));
                    if (dx >= FloorStiffR || dy >= FloorStiffR)
                        continue;
                    d2 = dx * dx + dy * dy;
                }
                if (d2 < best)
                {
                    best = d2;
                    if (best <= 0f)
                        return 0f;
                }
            }
            return Mathf.Sqrt(best);
        }

        /// Is the floor tile centred on (cx, cy) on a trap or pit (left out: they draw their own floor)? Walls, pillars and
        /// cover don't count: the tiles run on whole under them and the opaque slab hides them (owner Dec 2: no tiles cut
        /// back to a wall's face).
        bool FloorTileOnHole(float cx, float cy, float half)
        {
            if (rigidCols == 0)
                return false;
            int gx = (int)Mathf.Floor((cx - rigidX0) / rigidCell), gy = (int)Mathf.Floor((cy - rigidY0) / rigidCell);
            if (gx < 0 || gy < 0 || gx >= rigidCols || gy >= rigidRows)
                return false;
            int c = gy * rigidCols + gx;
            for (int k = rigidStart[c], end = rigidStart[c + 1]; k < end; k++)
            {
                var r = floorRigid[rigidItems[k]];
                if (r.Wall)
                    continue;
                if (r.Round)
                {
                    float dx = cx - r.X0, dy = cy - r.Y0, reach = r.R + half * 1.5f;
                    if (dx * dx + dy * dy < reach * reach)
                        return true;
                }
                else if (cx >= r.X0 && cx <= r.X1 && cy >= r.Y0 && cy <= r.Y1)
                    return true;
            }
            return false;
        }

        /// Your Dodge sends a small, short ripple through the grid from where it started (your own dodges only: the
        /// Dodge isn't sent to other players).
        void FloorDashBurst()
        {
            bool fresh = floorDodgeGame != game;  // (a new game counts from 0 again: no burst for that)
            if (!fresh && game.Dodges == floorDodges)
                return;
            floorDodgeGame = game;
            floorDodges = game.Dodges;
            if (fresh)
                return;
            var me = game.Me;
            if (me != null)
                ripples.Add(new Ripple { Pos = game.DodgeFrom, Power = DashBurstPower, Life = DashBurstLife, Col = me.Def.Color });  // Juice.cs
        }

        /// A floor point moved by the players (when bending) and by kill ripples.
        V2 FloorWarp(float x, float y)
        {
            if (SightFloorOn || (ViewFloorStill && !floorDemo))
                return new V2(x, y);  // (the Sightline floor and the 3D view's never bend, nor what's drawn on them)
            V2 at = new V2(x, y), p = Juicy ? Warp(x, y) : at;
            if (!FloorBends)
                return FloorRigidOff(at, p - at);
            V2 off = p - at;
            foreach (var f in floorPulls)
            {
                float dx = x - f.Pos.X, dy = y - f.Pos.Y, d2 = dx * dx + dy * dy;
                if (d2 > 9f * FloorR * FloorR)
                    continue;
                float k = Mathf.Exp(-d2 / (FloorR * FloorR)), d = Mathf.Sqrt(d2);
                V2 dir = d > 0.5f ? new V2(dx / d, dy / d) : V2.Zero;
                off += (dir * FloorPush - f.Vel * FloorDrag) * k;
            }
            return FloorRigidOff(at, off);
        }

        V2 FloorRigidOff(V2 at, V2 off)
        {
            if (off.X * off.X + off.Y * off.Y < 0.0625f || floorRigid.Count == 0)
                return at + off;  // (under a quarter pixel: nothing to see, so no wall check)
            return at + off * FloorGive(at.X, at.Y);
        }

        /// The grid inside lo..hi, lines starting at first (then every 64 px).
        void DrawFloorGrid(V2 lo, V2 hi, V2 first, Rgba grid)
        {
            if (pvXray)
                ArRoundFloor(lo, hi, first);  // (the circle round you lies on its squares: Views/Arena/ArenaRound.cs)
            bool still = ViewFloorStill && !floorDemo;  // (3D: a plain, still grid)
            if (still && arNow != null && (arFloorDone || ArOwn))  // (a boss's own arena: slabs in place of the lines, Views/Arena/ArenaLay.cs)
            {
                if (!arFloorDone)
                    ArFloor(lo, hi, first);
                return;
            }
            if (!still)
                GatherFloorPulls();
            V2 areaLo = lo, areaHi = hi, areaFirst = first;  // (the whole area, before the cut to the view below)
            bool warpAll = !still && Juicy && ripples.Count > 0, bend = !still && FloorBends;
            float reach = FloorR * 2.4f;
            if (CamZoomed && !floorDemo)
            {
                // Following you round a big room (Rooms, Survival): only the lines in view, cut on the same grid and
                // segment marks, so what shows is drawn exactly as before (a ripple bent every line of the whole room).
                V2 vh = ViewHalf();  // (the turned screen's reach, CameraRotate.cs)
                float vx = vh.X + FloorViewPad, vy = vh.Y + FloorViewPad;
                float x0 = camFocus.X - vx, x1 = camFocus.X + vx, y0 = camFocus.Y - vy, y1 = camFocus.Y + vy;
                if (x0 > first.X)
                    first.X += Mathf.Floor((x0 - first.X) / FloorStep) * FloorStep;
                if (y0 > first.Y)
                    first.Y += Mathf.Floor((y0 - first.Y) / FloorStepY) * FloorStepY;
                if (x0 > lo.X)
                    lo.X += Mathf.Floor((x0 - lo.X) / FloorSeg) * FloorSeg;
                if (y0 > lo.Y)
                    lo.Y += Mathf.Floor((y0 - lo.Y) / FloorSeg) * FloorSeg;
                hi = new V2(Mathf.Min(hi.X, x1), Mathf.Min(hi.Y, y1));
                if (lo.X >= hi.X || lo.Y >= hi.Y)
                    return;
            }
            if (still)
            {
                TdFloorSlabs(areaLo, areaHi, lo, hi, first);  // (Views/ThreeD/ThreeDFloor.cs)
                grid = grid.WithAlpha(grid.A * TdFloorLines);
                GatherFloorCuts();
                for (float x = first.X; x <= hi.X + 0.5f; x += FloorStep)
                    FloorLineCut(true, x, lo.Y, hi.Y, false, false, reach, grid);
                for (float y = first.Y; y <= hi.Y + 0.5f; y += FloorStepY)
                    FloorLineCut(false, y, lo.X, hi.X, false, false, reach, grid);
                if (arNow != null)
                    ArFloor(areaLo, areaHi, areaFirst);  // (crashed, or rendering in: the hologram over it, Views/Arena/ArenaCrash.cs)
                return;
            }
            if (Juicy && FloorStyle != 0)  // Flux, Seismo, Plates or Circuit (FloorStylesLook.cs)
            {
                DrawFloorPattern(areaLo, areaHi, lo, hi, first, grid);
                return;
            }
            if (Juicy)
                DrawFloorTiles(lo, hi, first, grid, bend || warpAll, true);  // (the tile texture under the lines, SightFloorLook.cs)
            GatherFloorCuts();
            for (float x = first.X; x <= hi.X + 0.5f; x += FloorStep)
                FloorLineCut(true, x, lo.Y, hi.Y, warpAll, bend, reach, grid);
            for (float y = first.Y; y <= hi.Y + 0.5f; y += FloorStepY)
                FloorLineCut(false, y, lo.X, hi.X, warpAll, bend, reach, grid);
            DrawFloorGlow(lo, hi, first, grid);
        }

        // The walls and solid cover in view (owner Dec 1: the grid stops at a wall's face instead of running on under it).
        readonly List<Solid> floorCuts = new List<Solid>();
        readonly List<Vector2> floorCutRuns = new List<Vector2>();
        static readonly System.Comparison<Vector2> ByStart = (p, q) => p.x.CompareTo(q.x);
        int floorCutFrame = -1;

        void GatherFloorCuts()
        {
            if (floorDemo)
            {
                floorCuts.Clear();
                floorCutFrame = -1;
                return;
            }
            if (floorCutFrame == Time.frameCount)
                return;
            floorCutFrame = Time.frameCount;
            floorCuts.Clear();
            var solids = game.ActiveLayout?.Solids;
            if (solids == null)
                return;
            float x0 = float.MinValue, y0 = float.MinValue, x1 = float.MaxValue, y1 = float.MaxValue;
            if (CamZoomed)
            {
                V2 vh = ViewHalf();
                x0 = camFocus.X - vh.X - FloorViewPad; x1 = camFocus.X + vh.X + FloorViewPad;
                y0 = camFocus.Y - vh.Y - FloorViewPad; y1 = camFocus.Y + vh.Y + FloorViewPad;
            }
            if (game.RoomsOn && !game.HasGridCore)  // the doorways: the grid's edge lines stop at the door posts instead of running across the opening (a Grid run's cells draw their floor on over the gutter, doorways too: owner Dec 2)
            {
                var wd = game.CurrentWorld;
                for (int i = 0; i < wd.Doors.Length; i++)
                {
                    if (wd.Seam(i))
                        continue;
                    var dr = wd.Doors[i];
                    bool alongX = Mathf.Abs(dr.Along.X) > 0.5f;
                    float ha = dr.W / 2f, hx = Rooms.WallT / 2f + 0.5f;
                    float cw = alongX ? ha : hx, ch = alongX ? hx : ha;
                    if (dr.Pos.X + cw >= x0 && dr.Pos.X - cw <= x1 && dr.Pos.Y + ch >= y0 && dr.Pos.Y - ch <= y1)
                        floorCuts.Add(new Solid { Pos = dr.Pos, HW = cw, HH = ch });
                }
            }
            foreach (var so in solids)
            {
                float hw = so.Round ? so.R : so.HW, hh = so.Round ? so.R : so.HH;
                if (so.Pos.X + hw >= x0 && so.Pos.X - hw <= x1 && so.Pos.Y + hh >= y0 && so.Pos.Y - hh <= y1)
                    floorCuts.Add(so);
            }
        }

        /// Is (x, y) inside a wall or solid cover (not on its face)? (The glow skips what the grid leaves out.)
        bool InFloorCut(float x, float y)
        {
            foreach (var so in floorCuts)
                if (so.Round ? (x - so.Pos.X) * (x - so.Pos.X) + (y - so.Pos.Y) * (y - so.Pos.Y) < so.R * so.R
                    : Mathf.Abs(x - so.Pos.X) < so.HW - 0.01f && Mathf.Abs(y - so.Pos.Y) < so.HH - 0.01f)
                    return true;
            return false;
        }

        /// A grid line with the stretches inside walls and solid cover left out (a line on a wall's face is kept).
        void FloorLineCut(bool vertical, float at, float a, float b, bool warpAll, bool bend, float reach, Rgba grid)
        {
            var runs = floorCutRuns;
            runs.Clear();
            foreach (var so in floorCuts)
            {
                float lo, hi;
                if (so.Round)
                {
                    float d = at - (vertical ? so.Pos.X : so.Pos.Y);
                    if (Mathf.Abs(d) >= so.R)
                        continue;
                    float h = Mathf.Sqrt(so.R * so.R - d * d), c = vertical ? so.Pos.Y : so.Pos.X;
                    lo = c - h; hi = c + h;
                }
                else
                {
                    float c = vertical ? so.Pos.X : so.Pos.Y, half = vertical ? so.HW : so.HH;
                    if (at <= c - half + 0.01f || at >= c + half - 0.01f)
                        continue;
                    float m = vertical ? so.Pos.Y : so.Pos.X, len = vertical ? so.HH : so.HW;
                    lo = m - len; hi = m + len;
                }
                if (hi > a && lo < b)
                    runs.Add(new Vector2(lo, hi));
            }
            if (runs.Count == 0)
            {
                FloorLine(vertical, at, a, b, warpAll, bend, reach, grid);
                return;
            }
            runs.Sort(ByStart);
            float pos = a;
            foreach (var r in runs)
            {
                if (r.x > pos + 0.5f)
                    FloorLine(vertical, at, pos, Mathf.Min(r.x, b), warpAll, bend, reach, grid);
                pos = Mathf.Max(pos, r.y);
                if (pos >= b)
                    return;
            }
            if (b > pos + 0.5f)
                FloorLine(vertical, at, pos, b, warpAll, bend, reach, grid);
        }

        readonly List<float> floorSpans = new List<float>();  // FloorLine's bent stretches: start, end, start, end, ...

        /// One grid line, at `at` across, from `a` to `b` along (vertical: x = at, y from a to b). Only the stretches
        /// something can bend are cut into FloorSeg pieces and warped: a kill's ripple moves points in a ring round it
        /// (Juice.cs Warp: within 70 px of its front) and a player within FloorR * 3 of them, the line within `reach` of
        /// them (FloorWarp). Everywhere else the offset is exactly zero, so the rest is drawn as straight lines: the same
        /// picture as cutting the whole line (every line in view was, while any ripple ran: most of a fight).
        void FloorLine(bool vertical, float at, float a, float b, bool warpAll, bool bend, float reach, Rgba grid)
        {
            var sp = floorSpans;
            sp.Clear();
            if (warpAll)
                foreach (var r in ripples)
                {
                    float rr = r.T * 700f + 70f, d = at - (vertical ? r.Pos.X : r.Pos.Y);
                    if (Mathf.Abs(d) >= rr)
                        continue;
                    float h = Mathf.Sqrt(rr * rr - d * d), c = vertical ? r.Pos.Y : r.Pos.X;
                    AddFloorSpan(c - h, c + h);
                }
            if (bend)
                foreach (var f in floorPulls)
                {
                    float d = at - (vertical ? f.Pos.X : f.Pos.Y), rr = FloorR * 3f;
                    if (Mathf.Abs(d) >= reach)
                        continue;
                    float h = Mathf.Sqrt(Mathf.Max(0f, rr * rr - d * d)), c = vertical ? f.Pos.Y : f.Pos.X;
                    AddFloorSpan(c - h, c + h);
                }
            float pos = a;
            for (int i = 0; i < sp.Count; i += 2)
            {
                // On the segment marks (a + k FloorSeg), as when the whole line was cut.
                float s0 = Mathf.Max(pos, a + Mathf.Floor((sp[i] - a) / FloorSeg) * FloorSeg), s1 = Mathf.Min(b, a + Mathf.Ceil((sp[i + 1] - a) / FloorSeg) * FloorSeg);
                if (s1 <= s0)
                    continue;
                if (s0 > pos)
                    Line(FloorAt(vertical, at, pos), FloorAt(vertical, at, s0), 1f, grid);
                V2 prev = FloorWarpAt(vertical, at, s0);
                for (float t = s0; t < s1; t += FloorSeg)
                {
                    V2 next = FloorWarpAt(vertical, at, Mathf.Min(t + FloorSeg, b));
                    Line(prev, next, 1f, grid);
                    prev = next;
                }
                pos = Mathf.Max(pos, Mathf.Min(b, s0 + Mathf.Ceil((s1 - s0) / FloorSeg - 0.001f) * FloorSeg));
            }
            if (pos < b)
                Line(FloorAt(vertical, at, pos), FloorAt(vertical, at, b), 1f, grid);
        }

        /// A stretch into floorSpans, kept sorted and merged.
        void AddFloorSpan(float s, float e)
        {
            var sp = floorSpans;
            int i = 0;
            while (i < sp.Count && sp[i] < s)
                i += 2;
            sp.Insert(i, e);
            sp.Insert(i, s);
            for (int k = 0; k + 2 < sp.Count;)  // merge the ones that now meet
            {
                if (sp[k + 2] <= sp[k + 1])
                {
                    sp[k + 1] = Mathf.Max(sp[k + 1], sp[k + 3]);
                    sp.RemoveRange(k + 2, 2);
                }
                else
                    k += 2;
            }
        }

        static V2 FloorAt(bool vertical, float at, float t) => vertical ? new V2(at, t) : new V2(t, at);
        V2 FloorWarpAt(bool vertical, float at, float t) => vertical ? FloorWarp(at, t) : FloorWarp(t, at);

        /// Near each player the lines and crossings take their colour, strongest right by them.
        void DrawFloorGlow(V2 lo, V2 hi, V2 first, Rgba grid)
        {
            if (!Juicy)
                return;
            DrawDashGlow(lo, hi, first);
            float reach = FloorR * 1.6f;
            var ink = new Rgba(grid.R, grid.G, grid.B, 1f);
            foreach (var f in floorPulls)
            {
                float x0 = Mathf.Max(lo.X, f.Pos.X - reach), x1 = Mathf.Min(hi.X, f.Pos.X + reach);
                float y0 = Mathf.Max(lo.Y, f.Pos.Y - reach), y1 = Mathf.Min(hi.Y, f.Pos.Y + reach);
                if (x0 >= x1 || y0 >= y1)
                    continue;
                var col = ink.Mix(f.Col, 0.55f);
                float gx0 = first.X + Mathf.Ceil((x0 - first.X) / FloorStep) * FloorStep;
                float gy0 = first.Y + Mathf.Ceil((y0 - first.Y) / FloorStepY) * FloorStepY;
                float sx0 = lo.X + Mathf.Floor((x0 - lo.X) / FloorSeg) * FloorSeg;
                float sy0 = lo.Y + Mathf.Floor((y0 - lo.Y) / FloorSeg) * FloorSeg;
                for (float x = gx0; x <= x1 + 0.5f; x += FloorStep)
                {
                    bool had = false;  // (the last piece's warped end: the next one starts there)
                    V2 end = default(V2);
                    for (float y = sy0; y < y1; y += FloorSeg)
                        had = !InFloorCut(x, y + FloorSeg * 0.5f) && FloorGlowSeg(new V2(x, y), new V2(x, Mathf.Min(y + FloorSeg, hi.Y)), f.Pos, col, had, ref end);
                }
                for (float y = gy0; y <= y1 + 0.5f; y += FloorStepY)
                {
                    bool had = false;
                    V2 end = default(V2);
                    for (float x = sx0; x < x1; x += FloorSeg)
                        had = !InFloorCut(x + FloorSeg * 0.5f, y) && FloorGlowSeg(new V2(x, y), new V2(Mathf.Min(x + FloorSeg, hi.X), y), f.Pos, col, had, ref end);
                }
                for (float x = gx0; x <= x1 + 0.5f; x += FloorStep)  // the crossings: small lit squares
                    for (float y = gy0; y <= y1 + 0.5f; y += FloorStepY)
                    {
                        float k = FloorFalloff(new V2(x, y), f.Pos);
                        if (k < 0.04f || InFloorCut(x, y))
                            continue;
                        V2 c = FloorWarp(x, y);
                        FillRect(c.X - 1.5f, c.Y - 1.5f, 3f, 3f, col.WithAlpha(0.7f * k));
                    }
            }
        }

        /// A dash burst's front lights the lines it crosses in the dasher's colour, fading as it spreads.
        void DrawDashGlow(V2 lo, V2 hi, V2 first)
        {
            foreach (var r in ripples)
            {
                if (r.Life <= 0f || r.Col.A <= 0f)
                    continue;
                float front = r.T * 700f, fade = 1f - r.T / r.Life, reach = front + 50f;
                if (fade <= 0f)
                    continue;
                float x0 = Mathf.Max(lo.X, r.Pos.X - reach), x1 = Mathf.Min(hi.X, r.Pos.X + reach);
                float y0 = Mathf.Max(lo.Y, r.Pos.Y - reach), y1 = Mathf.Min(hi.Y, r.Pos.Y + reach);
                if (x0 >= x1 || y0 >= y1)
                    continue;
                float gx0 = first.X + Mathf.Ceil((x0 - first.X) / FloorStep) * FloorStep;
                float gy0 = first.Y + Mathf.Ceil((y0 - first.Y) / FloorStepY) * FloorStepY;
                float sx0 = lo.X + Mathf.Floor((x0 - lo.X) / FloorSeg) * FloorSeg;
                float sy0 = lo.Y + Mathf.Floor((y0 - lo.Y) / FloorSeg) * FloorSeg;
                for (float x = gx0; x <= x1 + 0.5f; x += FloorStep)
                    for (float y = sy0; y < y1; y += FloorSeg)
                        DashGlowSeg(new V2(x, y), new V2(x, Mathf.Min(y + FloorSeg, hi.Y)), r, front, fade);
                for (float y = gy0; y <= y1 + 0.5f; y += FloorStepY)
                    for (float x = sx0; x < x1; x += FloorSeg)
                        DashGlowSeg(new V2(x, y), new V2(Mathf.Min(x + FloorSeg, hi.X), y), r, front, fade);
            }
        }

        void DashGlowSeg(V2 a, V2 b, Ripple r, float front, float fade)
        {
            float band = 1f - Mathf.Abs(((a + b) * 0.5f - r.Pos).Length - front) / 50f;
            if (band <= 0f)
                return;
            Line(FloorWarp(a.X, a.Y), FloorWarp(b.X, b.Y), 1.5f, r.Col.WithAlpha(0.55f * band * fade));
        }

        /// One lit piece of a line near a player; `had`: `end` already holds a's warped point (the last piece's end).
        /// Returns whether `end` now holds b's.
        bool FloorGlowSeg(V2 a, V2 b, V2 who, Rgba col, bool had, ref V2 end)
        {
            float k = FloorFalloff((a + b) * 0.5f, who);
            if (k < 0.04f)
                return false;
            V2 wa = had ? end : FloorWarp(a.X, a.Y);
            end = FloorWarp(b.X, b.Y);
            Line(wa, end, 1f, col.WithAlpha(0.32f * k));
            return true;
        }

        static float FloorFalloff(V2 at, V2 who)
        {
            float d = (at - who).Length / (FloorR * 1.6f);
            return d >= 1f ? 0f : (1f - d) * (1f - d);
        }

        // Drawing on the floor so it bends with the grid (the traps and pits, RoomTrapLook.cs and PitLook.cs).
        V2 TW(V2 p) => FloorWarp(p.X, p.Y);

        /// A line on the floor, cut in short pieces and bent with it; `glow` draws it as a GlowLine.
        void WLine(V2 a, V2 b, float w, Rgba col, bool glow)
        {
            int n = Mathf.Max(1, Mathf.CeilToInt((b - a).Length / 16f));
            V2 prev = TW(a);
            for (int i = 1; i <= n; i++)
            {
                V2 q = TW(a + (b - a) * ((float)i / n));
                if (glow) GlowLine(prev, q, w, col); else Line(prev, q, w, col);
                prev = q;
            }
        }

        /// A filled rectangle on the floor, cut in cells and bent with it.
        void WFill(float x0, float y0, float x1, float y1, Rgba col)
        {
            int nx = Mathf.Max(1, Mathf.CeilToInt((x1 - x0) / 25f)), ny = Mathf.Max(1, Mathf.CeilToInt((y1 - y0) / 25f));
            for (int i = 0; i < nx; i++)
                for (int j = 0; j < ny; j++)
                {
                    float ax = x0 + (x1 - x0) * i / nx, bx = x0 + (x1 - x0) * (i + 1) / nx;
                    float ay = y0 + (y1 - y0) * j / ny, by = y0 + (y1 - y0) * (j + 1) / ny;
                    Quad(TW(new V2(ax, ay)), TW(new V2(bx, ay)), TW(new V2(bx, by)), TW(new V2(ax, by)), col);
                }
        }

        void WRect(float x0, float y0, float x1, float y1, float w, Rgba col, bool glow)
        {
            WLine(new V2(x0, y0), new V2(x1, y0), w, col, glow);
            WLine(new V2(x1, y0), new V2(x1, y1), w, col, glow);
            WLine(new V2(x1, y1), new V2(x0, y1), w, col, glow);
            WLine(new V2(x0, y1), new V2(x0, y0), w, col, glow);
        }

        void WBrackets(V2 c, float hx, float hy, float len, float w, Rgba col)
        {
            for (int sx = -1; sx <= 1; sx += 2)
                for (int sy = -1; sy <= 1; sy += 2)
                {
                    var k = c + new V2(sx * hx, sy * hy);
                    WLine(k, k + new V2(-sx * len, 0f), w, col, true);
                    WLine(k, k + new V2(0f, -sy * len), w, col, true);
                }
        }

        /// A point `s` px round a rectangle's edge, clockwise from its top left.
        static V2 PerimPoint(float x0, float y0, float w, float h, float s)
        {
            float per = 2f * (w + h);
            s = ((s % per) + per) % per;
            if (s < w) return new V2(x0 + s, y0);
            s -= w;
            if (s < h) return new V2(x0 + w, y0 + s);
            s -= h;
            if (s < w) return new V2(x0 + w - s, y0 + h);
            return new V2(x0, y0 + h - (s - w));
        }

        void WRing(V2 c, float r, float w, Rgba col, bool glow)
        {
            const int segs = 48;
            V2 prev = TW(c + new V2(r, 0f));
            for (int i = 1; i <= segs; i++)
            {
                V2 q = TW(c + V2.FromAngle(MathX.Tau * i / segs) * r);
                if (glow) GlowLine(prev, q, w, col); else Line(prev, q, w, col);
                prev = q;
            }
        }

    }
}
