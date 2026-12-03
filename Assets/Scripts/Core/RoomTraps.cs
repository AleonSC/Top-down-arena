using System;
using System.IO;
using System.Collections.Generic;

namespace Arena
{
    public enum TrapKind : byte { Turret, Spike, Slow, Laser, Trapdoor }  // (Trapdoor: Trapdoors.cs)

    /// A room trap (owner Nov 20): stands at a trap slot of a cell layout (`CellLayout.Traps`) in a Combat room.
    public struct RoomTrap
    {
        public V2 Pos;
        public TrapKind Kind;
        public float HalfX, HalfY;  // a spike plate's or slow field's half width and half height (a square, or a strip in a corridor; 0 for a turret)
        public V2 Face;             // a turret set into a wall (the embrasure): the way out of the wall; zero for a free-standing one (Dev Kit)
        public V2 To;               // a laser's far end (Pos is its near one): a Cell Editor set trap (owner Dec 1)
        public byte Motion;         // a laser's motion (CellLayout.LaserStill / LaserSweep / LaserSpin) and its amount (sweep px; spin: + clockwise)
        public short Amount;
        public byte Phase;          // a spike plate's half of the cycle (0 or 1: RoomTraps.SpikeCycleAt)
    }

    /// Room traps: every Combat cell's trap slots roll in mirror groups under the cell's theme and pattern, seeded from the cell (no wire
    /// data: every machine derives the same list from `Expanded`). A turret shoots the nearest player in a wave, a spike plate hurts
    /// whoever stands on it while its spikes are up (a slow on/off cycle), a slow field slows whoever stands in it. Shops, the Black Market, chest and other rooms never get any. Look: Game/RoomTrapLook.cs.
    public static class RoomTraps
    {
        public const float EmptyChance = 0.35f;
        public const float SpikeTick = 0.6f, SlowMult = 0.55f;
        public const float Tile = 50f;  // the floor grid (FloorGridLook.cs): world-anchored lines this far apart (the lattice's origin and cell are on it); plates sit on whole squares of it
        public static readonly float[] SpikeSizes = { 25f, 50f }, SlowSizes = { 25f, 50f, 75f }, SpikeLongs = { 75f, 100f, 125f }, SlowLongs = { 100f, 125f, 150f };  // (half a side, whole grid squares; a slot takes the biggest that fits, or one smaller)
        public const float SizeGap = 10f;  // (a plate keeps this far from walls and the cell's edge)
        public const float TurretRange = 520f, TurretInterval = 1.5f, TurretShotSpeed = 330f, TurretLife = 1.8f;

        public static float SpikeDamage(int wave) => 6f + 0.4f * Math.Max(0, wave);
        public static float TurretDamage(int wave) => 8f + 0.5f * Math.Max(0, wave);
        /// A turret's magazine: its shots for the map (then it hangs empty and dark until the map resets); it fires only at a player
        /// it can see (no wall or cover on the line, `Game.TurretSees`).
        public const int TurretAmmo = 24;
        public const float TurretHitR = 26f, TurretSolidR = 24f;  // (a turret is a solid post: nothing walks through it)
        /// A map turret sits in a wall (owner Nov 24): `SnapReach` how far its slot looks for a wall straight up, down, left or right,
        /// `WallOut` how far its middle stands out from the wall's face, `ArcCos` the cosine of its 75 degree half arc of fire.
        public const float SnapReach = 110f, WallOut = 14f, ArcCos = 0.2588f;

        /// Where a turret slot's turret goes: flush on the nearest wall straight up, down, left or right within SnapReach (its face
        /// pointing out), or false when no wall is there (an open side or a door: no turret).
        public static bool SnapToWall(V2 p, World w, out V2 pos, out V2 face)
        {
            pos = p; face = new V2(0f, 0f);
            float best = SnapReach;
            bool found = false;
            SnapTry(w.Walls(), p, ref best, ref pos, ref face, ref found);
            SnapTry(w.Cover, p, ref best, ref pos, ref face, ref found);
            return found;
        }

    static void SnapTry(Solid[] boxes, V2 p, ref float best, ref V2 pos, ref V2 face, ref bool found)
        {
            if (boxes == null)
                return;
            foreach (var b in boxes)
            {
                if (b.Round)
                    continue;
                float x0 = b.Pos.X - b.HW, x1 = b.Pos.X + b.HW, y0 = b.Pos.Y - b.HH, y1 = b.Pos.Y + b.HH;
                if (p.Y > y0 && p.Y < y1)
                {
                    if (x0 >= p.X && x0 - p.X < best) { best = x0 - p.X; pos = new V2(x0 - WallOut, p.Y); face = new V2(-1f, 0f); found = true; }
                    if (x1 <= p.X && p.X - x1 < best) { best = p.X - x1; pos = new V2(x1 + WallOut, p.Y); face = new V2(1f, 0f); found = true; }
                }
                if (p.X > x0 && p.X < x1)
                {
                    if (y0 >= p.Y && y0 - p.Y < best) { best = y0 - p.Y; pos = new V2(p.X, y0 - WallOut); face = new V2(0f, -1f); found = true; }
                    if (y1 <= p.Y && p.Y - y1 < best) { best = p.Y - y1; pos = new V2(p.X, y1 + WallOut); face = new V2(0f, 1f); found = true; }
                }
            }
        }

        /// `SnapToWall` inside one cell (cell-local, for the Cell Editor): the layout's walls and the cell's four edges, but for their
        /// doorways, count as walls (an edge is one in the game only where the room ends there).
        public static bool SnapInCell(int[][] walls, float x, float y, out V2 pos, out V2 face)
        {
            float c = CellLayouts.Cell, t = 1000f, d0 = (c - Rooms.DoorW) / 2f, d1 = (c + Rooms.DoorW) / 2f;
            var boxes = new List<Solid>();
            foreach (var w in walls)
                boxes.Add(World.Box(w[0], w[1], w[0] + w[2], w[1] + w[3]));
            boxes.Add(World.Box(-t, -t, d0, 0f)); boxes.Add(World.Box(d1, -t, c + t, 0f));      // (top, either side of its door)
            boxes.Add(World.Box(-t, c, d0, c + t)); boxes.Add(World.Box(d1, c, c + t, c + t));  // (bottom)
            boxes.Add(World.Box(-t, -t, 0f, d0)); boxes.Add(World.Box(-t, d1, 0f, c + t));      // (left)
            boxes.Add(World.Box(c, -t, c + t, d0)); boxes.Add(World.Box(c, d1, c + t, c + t));  // (right)
            pos = new V2(x, y); face = new V2(0f, 0f);
            float best = SnapReach;
            bool found = false;
            SnapTry(boxes.ToArray(), new V2(x, y), ref best, ref pos, ref face, ref found);
            return found;
        }

        /// Can a turret facing `face` (zero: free-standing, any way) aim at `to` from `from`? A wall turret turns 75 degrees either side of straight out.
        public static bool InArc(V2 from, V2 face, V2 to)
        {
            if (face.X == 0f && face.Y == 0f)
                return true;
            var d = to - from;
            float l = d.Length;
            return l > 0.01f && d.Dot(face) >= ArcCos * l;
        }

        /// A turret's health: your shots wear it down, and at zero it is wrecked for the rest of the map.
        public static float TurretHp(int wave) => 40f + 4f * Math.Max(0, wave);

        /// Room around a slot: how big a square (half side) fits at cell-local (x, y) without touching a wall or leaving the cell.
        public static float Fit(int[][] walls, float x, float y)
        {
            float fit = Math.Min(Math.Min(x, y), Math.Min(CellLayouts.Cell - x, CellLayouts.Cell - y));
            foreach (var w in walls)
            {
                float dx = Math.Max(Math.Max(w[0] - x, x - (w[0] + w[2])), 0f), dy = Math.Max(Math.Max(w[1] - y, y - (w[1] + w[3])), 0f);
                fit = Math.Min(fit, Math.Max(dx, dy));
            }
            return fit - SizeGap;
        }

        /// A plate's half side: the biggest size that fits, now and then (a third) the one below, so neighbours differ.
        public static float PickHalf(float[] sizes, float fit, DetRandom rng)
        {
            int k = 0;
            while (k + 1 < sizes.Length && sizes[k + 1] <= fit)
                k++;
            if (k > 0 && rng.Float() < 0.34f)
                k--;
            else
                rng.Float();
            return sizes[k];
        }

        /// A plate's middle on one axis so its edges lie on grid lines: a square's middle for an odd number of squares, a line for an even one.
        public static float SnapCentre(float v, float half)
        {
            bool odd = ((int)Math.Round(2f * half / Tile) & 1) == 1;
            return odd ? (float)Math.Floor(v / Tile) * Tile + Tile / 2f : (float)Math.Round(v / Tile) * Tile;
        }

        /// A plate moved onto the grid: the spot nearest the slot (at most a square away) that stays clear of walls; false if none.
        public static bool SnapPlate(int[][] walls, ref float x, ref float y, float hx, float hy, List<float[]> others = null)
        {
            float cx = SnapCentre(x, hx), cy = SnapCentre(y, hy), best = float.MaxValue, bx = 0f, by = 0f;
            for (int i = -1; i <= 1; i++)
                for (int j = -1; j <= 1; j++)
                {
                    float px = cx + i * Tile, py = cy + j * Tile, d = (px - x) * (px - x) + (py - y) * (py - y);
                    if (d < best && RectFree(walls, px, py, hx, hy, SnapGap) && !Overlaps(others, px, py, hx, hy))
                    { best = d; bx = px; by = py; }
                }
            if (best == float.MaxValue)
                return false;
            x = bx; y = by;
            return true;
        }

        /// Does a plate here overlap one of `others` (each: x, y, half x, half y)? Plates may touch, never overlap.
        public static bool Overlaps(List<float[]> others, float x, float y, float hx, float hy)
        {
            if (others != null)
                foreach (var o in others)
                    if (Math.Abs(x - o[0]) < hx + o[2] - 0.5f && Math.Abs(y - o[1]) < hy + o[3] - 0.5f)
                        return true;
            return false;
        }

        public const float SnapGap = 2f;  // (a snapped plate may come this close to a wall: grid lines don't follow the walls)

        /// True when a rectangle (half sides hx, hy) at cell-local (x, y) stays inside the cell and clear of every wall, with the gap.
        public static bool RectFree(int[][] walls, float x, float y, float hx, float hy, float g = SizeGap)
        {
            if (x - hx < g || y - hy < g || x + hx > CellLayouts.Cell - g || y + hy > CellLayouts.Cell - g)
                return false;
            foreach (var w in walls)
                if (x + hx + g > w[0] && x - hx - g < w[0] + w[2] && y + hy + g > w[1] && y - hy - g < w[1] + w[3])
                    return false;
            return true;
        }

        /// A plate's half width and height: a square, or, where walls pinch the square (a lane or an alcove), now and then (half the time)
        /// a strip lying along the open way: the long side the longest that fits.
        public static void PickSize(int[][] walls, float x, float y, float[] sizes, float[] longs, DetRandom rng, out float hx, out float hy)
        {
            float fit = Fit(walls, x, y), h = PickHalf(sizes, fit, rng);
            hx = hy = h;
            bool strip = rng.Float() < 0.5f;
            if (!strip || fit >= sizes[sizes.Length - 1] || h > sizes[1])
                return;
            for (int k = longs.Length - 1; k >= 0; k--)
            {
                bool okX = RectFree(walls, x, y, longs[k], h), okY = RectFree(walls, x, y, h, longs[k]);
                if (okX || okY)
                {
                    if (okX && (!okY || rng.Float() < 0.5f)) hx = longs[k]; else hy = longs[k];
                    return;
                }
            }
        }

        public static bool InRect(V2 centre, V2 p, float hx, float hy) => Math.Abs(p.X - centre.X) <= hx && Math.Abs(p.Y - centre.Y) <= hy;

        /// A cell's trap theme (owner Nov 30: traps read as placed, not scattered): one floor kind for the whole cell, or spike plates and
        /// slow fields taking turns, group by group.
        public enum Theme : byte { Spikes, Slows, Split }

        /// Which of a cell's slot groups get a trap: all (each still may stay empty), every other one, the outer ones (the farther half from
        /// the cell's middle) or the inner ones. Only Full leaves groups empty by chance: the others are a shape already.
        public enum Pattern : byte { Full, Alternate, Outer, Inner }

        public static Theme RollTheme(DetRandom rng)
        {
            float r = rng.Float();
            return r < 0.4f ? Theme.Spikes : r < 0.75f ? Theme.Slows : Theme.Split;
        }

        public static Pattern RollPattern(DetRandom rng)
        {
            float r = rng.Float();
            return r < 0.4f ? Pattern.Full : r < 0.6f ? Pattern.Alternate : r < 0.8f ? Pattern.Outer : Pattern.Inner;
        }

        /// What a slot group holds: nothing (EmptyChance, once for the whole group, only when `mayBeEmpty`), a turret (a wall group, as
        /// likely as before), or a floor trap of the cell's theme (Split: by `floorIndex`, the group's place among the cell's floor groups so
        /// far, which a floor trap moves on). Floor groups never get a turret: turrets sit in the wall.
        public static TrapKind? RollGroup(DetRandom rng, bool onWall, Theme theme, ref int floorIndex, bool mayBeEmpty = true)
        {
            bool empty = rng.Float() < EmptyChance;
            float r = rng.Float();
            if (empty && mayBeEmpty)
                return null;
            if (onWall && r < 0.6f)
                return TrapKind.Turret;
            var kind = theme == Theme.Spikes ? TrapKind.Spike : theme == Theme.Slows ? TrapKind.Slow : (floorIndex & 1) == 0 ? TrapKind.Spike : TrapKind.Slow;
            floorIndex++;
            return kind;
        }

        /// How near (px) a slot must come to another's mirror image for the two to be one group.
        public const float GroupTol = 12f;

        /// The eight ways a cell maps onto itself about its middle: 0 as is, 1 mirrored left-right, 2 top-bottom, 3 both (a half turn),
        /// 4 and 5 quarter turns, 6 and 7 the diagonal flips (4-7 swap a plate's width and height).
        public static V2 Image(V2 p, int k)
        {
            float c = CellLayouts.Cell / 2f, u = p.X - c, v = p.Y - c;
            switch (k)
            {
                case 1: return new V2(c - u, c + v);
                case 2: return new V2(c + u, c - v);
                case 3: return new V2(c - u, c - v);
                case 4: return new V2(c - v, c + u);
                case 5: return new V2(c + v, c - u);
                case 6: return new V2(c + v, c + u);
                case 7: return new V2(c - v, c - u);
            }
            return p;
        }

        public static bool Swaps(int k) => k >= 4;

        /// The map (1-7) taking slot `a` nearest onto slot `b`, within `tol`; -1 if none does.
        public static int ImageOf(int[] a, int[] b, float tol = GroupTol)
        {
            int best = -1;
            float bd = tol;
            for (int k = 1; k < 8; k++)
            {
                var q = Image(new V2(a[0], a[1]), k);
                float d = Math.Max(Math.Abs(q.X - b[0]), Math.Abs(q.Y - b[1]));
                if (d <= bd)
                {
                    bd = d;
                    best = k;
                }
            }
            return best;
        }

        /// A cell's trap slots in mirror groups: slots that are each other's image (`ImageOf`) and lean on a wall alike roll as one, so a
        /// pair is two of the same or none. Each group lists slot indices, its leader (the lowest) first; groups in their leaders' order.
        public static List<List<int>> SlotGroups(int[][] slots)
        {
            int n = slots.Length;
            var root = new int[n];
            for (int i = 0; i < n; i++)
                root[i] = i;
            Func<int, int> find = null;
            find = q => root[q] == q ? q : (root[q] = find(root[q]));
            for (int i = 0; i < n; i++)
                for (int j = i + 1; j < n; j++)
                    if (slots[i][2] == slots[j][2] && ImageOf(slots[i], slots[j]) > 0)
                    {
                        int a = find(i), b = find(j);
                        if (a != b)
                            root[Math.Max(a, b)] = Math.Min(a, b);
                    }
            var groups = new List<List<int>>();
            var byRoot = new Dictionary<int, List<int>>();
            for (int i = 0; i < n; i++)
            {
                int r = find(i);
                if (r != i && ImageOf(slots[r], slots[i], GroupTol * 2f) < 0)
                    r = i;  // (linked only through another slot and no image of the leader itself: it rolls on its own)
                if (!byRoot.TryGetValue(r, out var g))
                {
                    byRoot[r] = g = new List<int>();
                    groups.Add(g);
                }
                g.Add(i);
            }
            return groups;
        }

        /// Does the cell's pattern keep group `gi` (its leader `d` px from the cell's middle; `dMid` halfway between the nearest and the farthest leader)?
        public static bool Keeps(Pattern pattern, int gi, float d, float dMid)
        {
            switch (pattern)
            {
                case Pattern.Alternate: return (gi & 1) == 0;
                case Pattern.Outer: return d >= dMid - 0.5f;
                case Pattern.Inner: return d <= dMid + 0.5f;
            }
            return true;
        }

        /// A plate whose partners must fit too: inside the cell (by SnapGap) and touching walls at most, never in one.
        public static bool PlateClear(int[][] walls, float x, float y, float hx, float hy)
            => x - hx >= SnapGap && y - hy >= SnapGap && x + hx <= CellLayouts.Cell - SnapGap && y + hy <= CellLayouts.Cell - SnapGap && RectFree(walls, x, y, hx, hy, 0f);

        public const float LaneMax = 200f;  // a lane at most this wide (wall to wall) gets a plate spanning it

        static bool OnGrid(float v) => Math.Abs(v / Tile - Math.Round(v / Tile)) < 0.001f;

        /// How far the plate's side (axis 0: x, 1: y; `dir` -1 or +1) is from the nearest wall face straight out across its whole side, or
        /// float.MaxValue with none.
        public static float WallGap(int[][] walls, float x, float y, float hx, float hy, int axis, int dir)
        {
            float best = float.MaxValue;
            foreach (var w in walls)
            {
                float a0 = axis == 0 ? w[1] : w[0], a1 = a0 + (axis == 0 ? w[3] : w[2]), lo = axis == 0 ? y - hy : x - hx, hi = axis == 0 ? y + hy : x + hx;
                if (a1 <= lo || a0 >= hi)
                    continue;  // (not across the plate's side)
                float edge = axis == 0 ? x + dir * hx : y + dir * hy, near = dir > 0 ? (axis == 0 ? w[0] : w[1]) : (axis == 0 ? w[0] + w[2] : w[1] + w[3]);
                float d = (near - edge) * dir;
                if (d >= -0.01f && d < best)
                    best = Math.Max(0f, d);
            }
            return best;
        }

        /// A plate fitted to the walls round it (owner Nov 30: traps built into the room): in a lane (walls both sides across it, at most
        /// LaneMax apart) it spans wall to wall; otherwise, with a wall at most a square off one side, it slides over to touch it. Its edges
        /// stay on the floor grid; it never goes into a wall, out of the cell or onto another plate. True if it moved.
        public static bool FitToWalls(int[][] walls, ref float x, ref float y, ref float hx, ref float hy, List<float[]> others)
        {
            for (int axis = 0; axis < 2; axis++)
            {
                float gn = WallGap(walls, x, y, hx, hy, axis, -1), gp = WallGap(walls, x, y, hx, hy, axis, 1), h = axis == 0 ? hx : hy, c = axis == 0 ? x : y;
                if (gn == float.MaxValue || gp == float.MaxValue || gn + gp < 1f || 2f * h + gn + gp > LaneMax)
                    continue;
                float lo = c - h - gn, hi = c + h + gp, nc = (lo + hi) / 2f, nh = (hi - lo) / 2f;
                float tx = axis == 0 ? nc : x, ty = axis == 0 ? y : nc, thx = axis == 0 ? nh : hx, thy = axis == 0 ? hy : nh;
                if (OnGrid(lo) && OnGrid(hi) && PlateClear(walls, tx, ty, thx, thy) && !Overlaps(others, tx, ty, thx, thy))
                {
                    x = tx; y = ty; hx = thx; hy = thy;
                    return true;
                }
            }
            float bestGap = Tile + 0.5f; int bAxis = -1, bDir = 0;
            for (int axis = 0; axis < 2; axis++)
                for (int dir = -1; dir <= 1; dir += 2)
                {
                    float g = WallGap(walls, x, y, hx, hy, axis, dir);
                    if (g < 0.5f)
                        return false;  // (already against a wall)
                    if (g < bestGap) { bestGap = g; bAxis = axis; bDir = dir; }
                }
            if (bAxis < 0)
                return false;
            float sx = x + (bAxis == 0 ? bDir * bestGap : 0f), sy = y + (bAxis == 1 ? bDir * bestGap : 0f);
            if (!OnGrid(sx - hx) || !OnGrid(sy - hy) || !PlateClear(walls, sx, sy, hx, hy) || Overlaps(others, sx, sy, hx, hy))
                return false;
            x = sx; y = sy;
            return true;
        }

        /// A group's plates from its leader's (x, y, hx, hy): each partner the leader's mirror image; null if one doesn't fit.
        static List<float[]> Mirrored(int[][] walls, int[][] slots, List<int> g, List<float[]> others, float x, float y, float hx, float hy)
        {
            var at = new List<float[]>();
            var lead = slots[g[0]];
            foreach (int s in g)
            {
                int k = s == g[0] ? 0 : ImageOf(lead, slots[s], GroupTol * 2f);
                var c = Image(new V2(x, y), Math.Max(0, k));
                float mhx = Swaps(k) ? hy : hx, mhy = Swaps(k) ? hx : hy;
                if (!PlateClear(walls, c.X, c.Y, mhx, mhy) || Overlaps(others, c.X, c.Y, mhx, mhy) || Overlaps(at, c.X, c.Y, mhx, mhy))
                    return null;
                at.Add(new[] { c.X, c.Y, mhx, mhy });
            }
            return at;
        }

        /// A group's plates: the leader at the size it rolled, snapped onto the grid and fitted to the walls, the partners its mirror images.
        /// A group that can't fit whole (a partner in a wall, plates overlapping) tries without the fit, then the next square size down; null: none.
        public static List<float[]> PlaceGroup(int[][] walls, int[][] slots, List<int> g, List<float[]> others, float[] sizes, float hx, float hy)
        {
            var tries = new List<float[]> { new[] { hx, hy } };
            for (int k = sizes.Length - 1; k >= 0; k--)
                if (sizes[k] < Math.Max(hx, hy))
                    tries.Add(new[] { sizes[k], sizes[k] });
            var lead = slots[g[0]];
            foreach (var t in tries)
            {
                float x = lead[0], y = lead[1];
                if (!SnapPlate(walls, ref x, ref y, t[0], t[1], others))
                    continue;
                float fx = x, fy = y, fhx = t[0], fhy = t[1];
                if (FitToWalls(walls, ref fx, ref fy, ref fhx, ref fhy, others))
                {
                    var fit = Mirrored(walls, slots, g, others, fx, fy, fhx, fhy);
                    if (fit != null)
                        return fit;
                }
                var plain = Mirrored(walls, slots, g, others, x, y, t[0], t[1]);
                if (plain != null)
                    return plain;
            }
            return null;
        }

        /// A room that may hold traps: a whole-cell Combat room (not the core).
        public static bool Eligible(ExpansionRoom r)
            => r.Kind == RoomKind.Combat && !r.Floating && r.Surprise == 0 && CellLayouts.OnLattice(r) && !Expansion.IsGridCore(r);

        /// One cell's traps, in the cell's own frame (0..600), seeded from the cell's place (cx, cy) (owner Nov 30: placed, not scattered):
        /// the cell rolls a theme (`Theme`) and a pattern (`Pattern`); its slots fall in mirror groups (`SlotGroups`), each rolling once; a
        /// group's plates are the leader's size, snapped onto the grid and fitted to the walls, and its mirror images (`PlaceGroup`). Spike
        /// plates take turns (`RoomTrap.Phase`): one spike group, then the next, half a cycle apart, and neighbouring cells the other way round.
        public static List<RoomTrap> CellTraps(CellLayouts.CellPlan plan, int cx, int cy)
        {
            var list = new List<RoomTrap>();
            var turned = CellLayouts.TurnedOf(plan);
            if (turned.SetTraps.Length > 0)
                return SetTrapsOf(turned.SetTraps, (cx + cy) & 1, new DetRandom(unchecked(cx * -2048144777 ^ cy * -1028477379 ^ 0x27d4eb2f)));
            var slots = turned.Traps;
            var sizeRng = new DetRandom(cx * 40503 ^ cy * 69069 ^ 0x1b873593);
            var rng = new DetRandom(cx * 83492791 ^ cy * 2654435 ^ 0x2545f491);
            var theme = RollTheme(rng);
            var pattern = RollPattern(rng);
            var groups = SlotGroups(slots);
            float c = CellLayouts.Cell / 2f, dMin = float.MaxValue, dMax = 0f;
            var dist = new float[groups.Count];
            for (int gi = 0; gi < groups.Count; gi++)
            {
                var l = slots[groups[gi][0]];
                dist[gi] = Math.Max(Math.Abs(l[0] - c), Math.Abs(l[1] - c));
                dMin = Math.Min(dMin, dist[gi]);
                dMax = Math.Max(dMax, dist[gi]);
            }
            var plates = new List<float[]>();  // (this cell's plates so far: a new one never overlaps them)
            int floorIndex = 0, spikeIndex = 0, cellPhase = (cx + cy) & 1;
            for (int gi = 0; gi < groups.Count; gi++)
            {
                var g = groups[gi];
                var lead = slots[g[0]];
                int fi = floorIndex;
                var kind = RollGroup(rng, lead[2] == 1, theme, ref fi, pattern == Pattern.Full);  // (every group rolls, kept or not: one stream)
                if (!kind.HasValue || !Keeps(pattern, gi, dist[gi], (dMin + dMax) / 2f))
                    continue;
                floorIndex = fi;
                if (kind.Value == TrapKind.Turret)
                {
                    foreach (int s in g)
                        list.Add(new RoomTrap { Pos = new V2(slots[s][0], slots[s][1]), Kind = TrapKind.Turret });
                    continue;
                }
                bool spike = kind.Value == TrapKind.Spike;
                var sizes = spike ? SpikeSizes : SlowSizes;
                PickSize(turned.Walls, lead[0], lead[1], sizes, spike ? SpikeLongs : SlowLongs, sizeRng, out float hx, out float hy);
                var at = PlaceGroup(turned.Walls, slots, g, plates, sizes, hx, hy);
                if (at == null)
                    continue;
                byte phase = spike ? (byte)((spikeIndex++ + cellPhase) & 1) : (byte)0;
                foreach (var p in at)
                {
                    plates.Add(p);
                    list.Add(new RoomTrap { Pos = new V2(p[0], p[1]), Kind = kind.Value, HalfX = p[2], HalfY = p[3], Phase = phase });
                }
            }
            return list;
        }

        /// A set laser as a beam at `clock` (on and off as the Relic Gauntlet's: `RelicGauntlet.Power`; phase 1 half a cycle behind).
        public static RelicBeam LaserBeam(RoomTrap t, float clock)
        {
            LaserEnds(t, clock, out V2 a, out V2 b);
            return RelicGauntlet.Power(new RelicBeam { A = a, B = b, Half = t.HalfX }, clock, (t.Phase & 1) * RelicGauntlet.LaserCycle * 0.5f);
        }

        /// A set laser's ends at `clock`: still; sweeping (there and back across itself, over RelicGauntlet.SweepPeriod, to its left
        /// for a plus Amount); or spinning about its middle (a turn in RelicGauntlet.SpinPeriod, clockwise for a plus Amount).
        public static void LaserEnds(RoomTrap t, float clock, out V2 a, out V2 b)
        {
            a = t.Pos; b = t.To;
            V2 d = b - a;
            float len = d.Length;
            if (len < 0.01f || t.Motion == CellLayout.LaserStill)
                return;
            if (t.Motion == CellLayout.LaserSweep)
            {
                V2 n = new V2(d.Y / len, -d.X / len);  // (its left, seen from a toward b, with y down the screen)
                V2 off = n * (t.Amount * RelicGauntlet.Tri(clock, RelicGauntlet.SweepPeriod));
                a += off; b += off;
                return;
            }
            V2 mid = (a + b) * 0.5f;
            float ang = (t.Amount >= 0 ? 1f : -1f) * clock / RelicGauntlet.SpinPeriod * MathX.Tau, c = (float)Math.Cos(ang), s = (float)Math.Sin(ang);
            V2 h = (b - a) * 0.5f, r = new V2(h.X * c - h.Y * s, h.X * s + h.Y * c);
            a = mid - r; b = mid + r;
        }

        /// A layout's hand-set traps (`CellLayout.SetTraps`, turned): exactly as set, no roll. A spike plate's phase is the one set,
        /// the other way round in every other cell (as rolled ones are).
        public static List<RoomTrap> SetTrapsOf(int[][] set, int cellPhase, DetRandom rng = null)
        {
            var list = new List<RoomTrap>();
            foreach (var s0 in set)
            {
                var s = s0;
                if (s[0] == CellLayout.TrapOdds)  // (a trap square with odds: rolled here, from the cell's seed; left out with no rng)
                {
                    s = RollOdds(s, rng);
                    if (s == null)
                        continue;
                }
                var kind = (TrapKind)s[0];
                if (kind == TrapKind.Turret)
                    list.Add(new RoomTrap { Pos = new V2(s[1], s[2]), Kind = kind });
                else if (kind == TrapKind.Laser)
                    list.Add(new RoomTrap { Pos = new V2(s[1], s[2]), To = new V2(s[3], s[4]), Kind = kind, HalfX = RelicGauntlet.BeamHalf, Phase = (byte)((s[5] + cellPhase) & 1),
                        Motion = s.Length > 7 ? (byte)s[6] : (byte)0, Amount = s.Length > 7 ? (short)s[7] : (short)0 });
                else
                    list.Add(new RoomTrap { Pos = new V2(s[1] + s[3] / 2f, s[2] + s[4] / 2f), Kind = kind, HalfX = s[3] / 2f, HalfY = s[4] / 2f,
                        Phase = kind == TrapKind.Spike ? (byte)((s[5] + cellPhase) & 1) : (byte)0 });
            }
            return list;
        }

        /// What an odds square (`CellLayout.TrapOdds`) comes out as this time: a spike plate, a slow field or a turret (in its middle) as a
        /// set-trap row, or null (empty). Every square takes one roll, kept or not, so the stream stays the same.
        public static int[] RollOdds(int[] s, DetRandom rng)
        {
            if (rng == null)
                return null;
            int r = rng.Int(100);
            int spike = s.Length > 6 ? s[6] : 0, slow = s.Length > 7 ? s[7] : 0, turret = s.Length > 8 ? s[8] : 0;
            if (r < spike) return new[] { (int)TrapKind.Spike, s[1], s[2], s[3], s[4], s[5] };
            if (r < spike + slow) return new[] { (int)TrapKind.Slow, s[1], s[2], s[3], s[4], 0 };
            if (r < spike + slow + turret) return new[] { (int)TrapKind.Turret, s[1] + s[3] / 2, s[2] + s[4] / 2, 0, 0, 0 };
            return null;
        }

        /// A spike plate's cycle (owner Nov 30: on and off, slow enough to read): down SpikeDown s, a warning (the grate glows, its pipe
        /// pumps) SpikeWarn s, then up SpikeUpFor s, hurting whoever stands on it every SpikeTick. Phase 1 runs half a cycle behind phase 0.
        public const float SpikeDown = 2.4f, SpikeWarn = 0.9f, SpikeUpFor = 1.5f, SpikeCycle = SpikeDown + SpikeWarn + SpikeUpFor;

        /// Seconds into a spike plate's cycle at `clock` (Game.TrapClock, the same on every machine).
        public static float SpikeCycleAt(float clock, int phase)
        {
            float t = (clock + (phase & 1) * SpikeCycle * 0.5f) % SpikeCycle;
            return t < 0f ? t + SpikeCycle : t;
        }

        public static bool SpikesUp(float clock, int phase) => SpikeCycleAt(clock, phase) >= SpikeDown + SpikeWarn;

        public static List<RoomTrap> For(IList<ExpansionRoom> rooms)
        {
            var list = new List<RoomTrap>();
            bool grid = false;
            foreach (var r in rooms)
                grid |= Expansion.IsGridCore(r);
            if (!grid)
                return list;
            var plans = CellLayouts.Plans(rooms);
            foreach (var r in rooms)
            {
                if (RelicGauntlet.Is(r))
                    RelicGauntlet.AddTurrets(list, r);  // (the Relic Gauntlet's four wall turrets)
                if (!Eligible(r))
                    continue;
                foreach (var o in CellLayouts.CellOrigins(r))
                {
                    CellLayouts.CellOf(o.X + 1, o.Y + 1, out int cx, out int cy);
                    if (!CellLayouts.TryPlan(plans, cx, cy, out var plan))
                        continue;
                    var cellTraps = CellTraps(plan, cx, cy);
                    var turnedPlan = CellLayouts.TurnedOf(plan);
                    var door = turnedPlan.SetTraps.Length == 0 ? Trapdoors.CellTrapdoor(turnedPlan, cx, cy, cellTraps) : null;  // (a trapdoor now and then, on its own stream: Trapdoors.cs; a layout with set traps has exactly those, a set trapdoor among them)
                    if (door.HasValue)
                        cellTraps.Add(door.Value);
                    foreach (var t in cellTraps)  // (design frame to the world: CellLayouts.ToWorld; a laser's beam keeps its width)
                        list.Add(new RoomTrap { Pos = CellLayouts.ToWorld(o, t.Pos.X, t.Pos.Y), To = t.Kind == TrapKind.Laser ? CellLayouts.ToWorld(o, t.To.X, t.To.Y) : V2.Zero, Kind = t.Kind,
                            HalfX = t.Kind == TrapKind.Laser ? t.HalfX : t.HalfX * CellLayouts.Scale, HalfY = t.HalfY * CellLayouts.Scale, Phase = t.Phase, Motion = t.Motion, Amount = (short)Math.Round(t.Amount * CellLayouts.Scale) });  // (a slide's reach too)
                }
            }
            return list;
        }
    }

    public partial class Game
    {
        List<RoomTrap> roomTrapList = new List<RoomTrap>();
        V2[] roomTurretPosts = new V2[0];  // the standing turrets, as the last RoomTrapList build left them (every frame builds it: the host's tick, everyone's draw)
        int roomTrapKey = int.MinValue;
        World roomTrapWorld;  // the world the list's turrets were set into (a new world: build it again)
        readonly Dictionary<long, float> trapCd = new Dictionary<long, float>();  // host: each trap's wait, by place and kind (a list rebuild keeps them)
        readonly HashSet<long> trapWrecks = new HashSet<long>();      // turrets shot to bits this map (synced in Msg.ExpandState)
        readonly Dictionary<long, float> trapHp = new Dictionary<long, float>();  // host: a turret's health left

        /// Every game, for the look: a damaged turret's health left (0-1) and when it was last hit, by its place.
        readonly Dictionary<long, float> trapHpFrac = new Dictionary<long, float>();
        readonly Dictionary<long, float> trapHitAt = new Dictionary<long, float>();

        /// Every game: the shots each turret has fired this map, by its place (host: counted as it fires; sent in Msg.TrapAmmo and Msg.ExpandState).
        readonly Dictionary<long, int> trapShots = new Dictionary<long, int>();

        public int TurretAmmoLeft(V2 pos) => Math.Max(0, RoomTraps.TurretAmmo - (trapShots.TryGetValue(TrapKey(pos), out int n) ? n : 0));

        /// Whether a turret at `from` can see `to`: no wall or cover (crate, pillar, cell layout wall) between them.
        public bool TurretSees(V2 from, V2 to)
        {
            var w = CurrentWorld;
            return w == null || !RoomFog.Blocked(w, from, to);
        }

        /// Where a turret's laser pointer from `from` along `dir` meets the first wall or cover (or `max` out).
        public V2 TurretLaserEnd(V2 from, V2 dir, float max)
        {
            var w = CurrentWorld;
            if (w == null || !RoomFog.Blocked(w, from, from + dir * max))
                return from + dir * max;
            float lo = 0f, hi = max;
            for (int k = 0; k < 9; k++)
            {
                float mid = (lo + hi) * 0.5f;
                if (RoomFog.Blocked(w, from, from + dir * mid)) hi = mid; else lo = mid;
            }
            return from + dir * lo;
        }

        public float TurretHpFrac(V2 pos) => trapHpFrac.TryGetValue(TrapKey(pos), out float f) ? f : 1f;
        public float TurretHitAgo(V2 pos) => trapHitAt.TryGetValue(TrapKey(pos), out float t) ? AnimT - t : 99f;

        static long TrapKey(V2 p) => ((long)(int)Math.Round(p.X) << 32) ^ (uint)(int)Math.Round(p.Y);

        /// Every room trap on the map (rebuilt when the rooms change; the same on every machine).
        /// Room traps are in play: the Expanding map's, the Dev Kit's, a boss arena's (BossArenaGame.cs).
        public bool TrapsLive => ExpandingOn || devTraps.Count > 0 || BossArenaOn;

        BossArenaPlan roomTrapArena;

        public List<RoomTrap> RoomTrapList
        {
            get
            {
                int key = Expanded.Count + devTrapVer * 977;
                foreach (var r in Expanded)
                    key = key * 31 + r.X * 7 + r.Y * 3 + (int)r.Kind + (r.Floating ? 1 : 0) + r.Surprise;
                var world = CurrentWorld;
                var arena = ArenaPlan;  // (a boss arena: its own traps in place of the map's; a turret there stands free)
                if (key != roomTrapKey || world != roomTrapWorld || arena != roomTrapArena)
                {
                    roomTrapKey = key;
                    roomTrapWorld = world;
                    roomTrapArena = arena;
                    roomTrapList = arena != null ? new List<RoomTrap>(arena.Traps) : RoomTraps.For(Expanded);
                    if (arena == null && world != null && world.Core != CoreLayoutId.None)
                        roomTrapList.AddRange(CoreLayouts.Traps(world.Core));  // the core plan's set traps (Grid Core editor)
                    for (int i = roomTrapList.Count - 1; i >= 0; i--)  // a map turret sits in its wall, or isn't there (no wall: an open side or a door)
                    {
                        var tr = roomTrapList[i];
                        if (tr.Kind != TrapKind.Turret || arena != null)
                            continue;
                        if (world != null && RoomTraps.SnapToWall(tr.Pos, world, out V2 at, out V2 face))
                        {
                            tr.Pos = at;
                            tr.Face = face;
                            roomTrapList[i] = tr;
                        }
                        else
                            roomTrapList.RemoveAt(i);
                    }
                    foreach (var d in devTraps)  // (DevTraps.cs; a Dev Kit spike plate's phase from its place: a checkerboard of floor squares)
                    {
                        var dt = d;
                        dt.Phase = (byte)(((int)Math.Floor(d.Pos.X / RoomTraps.Tile) + (int)Math.Floor(d.Pos.Y / RoomTraps.Tile)) & 1);
                        roomTrapList.Add(dt);
                    }
                    roomTrapList.RemoveAll(t => t.Kind == TrapKind.Turret && trapWrecks.Contains(TrapKey(t.Pos)));  // (a wrecked turret stays gone)
                    var posts = new List<V2>();
                    foreach (var t in roomTrapList)
                        if (t.Kind == TrapKind.Turret)
                            posts.Add(t.Pos);
                    roomTurretPosts = posts.ToArray();
                }
                return roomTrapList;
            }
        }

        /// Moves something of radius r out of every standing room turret (a solid post), from PushOutOfSolids.
        V2 PushOutOfTurrets(V2 pos, float r)
        {
            var posts = roomTurretPosts;
            for (int i = 0; i < posts.Length; i++)
            {
                float dist = pos.DistanceTo(posts[i]), want = RoomTraps.TurretSolidR + r;
                if (dist < want)
                    pos = posts[i] + (dist > 0.5f ? (pos - posts[i]) / dist : new V2(1f, 0f)) * want;
            }
            return pos;
        }

        /// The spike plates' clock: the host's, the same on every machine (the Relic Gauntlet's lasers keep time by it too).
        public float TrapClock => RelicGauntletClock;

        /// A slow field's pull on a mover: 1, or RoomTraps.SlowMult while standing in one.
        float TrapSlowAt(V2 pos)
        {
            if (!TrapsLive)
                return 1f;
            foreach (var t in RoomTrapList)
                if (t.Kind == TrapKind.Slow && RoomTraps.InRect(t.Pos, pos, t.HalfX, t.HalfY))
                    return RoomTraps.SlowMult;
            return 1f;
        }

        /// In WorldStops, for each bullet: your shot hits a turret (it wears down and finally wrecks); true if it stopped there.
        bool RoomTrapStops(Bullet b)
        {
            if (!IsHost || !TrapsLive || Defs.IsEnemyShot(b.Kind) || b.Owner == 0)
                return false;
            var traps = RoomTrapList;
            for (int i = 0; i < traps.Count; i++)
            {
                var t = traps[i];
                if (t.Kind != TrapKind.Turret || t.Pos.FartherOrAt(b.Pos, RoomTraps.TurretHitR + b.Radius))
                    continue;
                HurtRoomTurret(t, b.Dmg);
                return true;
            }
            return false;
        }

        /// Host: a melee cut (swing or Burst) wears down every room turret `reaches` says it touches (Katana.cs, Knight.cs).
        void MeleeHitRoomTurrets(float dmg, Func<V2, float, bool> reaches)
        {
            if (!IsHost || !TrapsLive)
                return;
            var traps = RoomTrapList;
            for (int i = traps.Count - 1; i >= 0; i--)
            {
                var t = traps[i];
                if (t.Kind == TrapKind.Turret && reaches(t.Pos, RoomTraps.TurretHitR))
                    HurtRoomTurret(t, dmg);
            }
        }

        void HurtRoomTurret(RoomTrap t, float dmg)
        {
            long key = TrapKey(t.Pos);
            if (!trapHp.TryGetValue(key, out float hp))
                hp = RoomTraps.TurretHp(Wave);
            hp -= Math.Max(1f, dmg);
            if (hp > 0f)
            {
                trapHp[key] = hp;
                BroadcastFx(FxKind.Ring, t.Pos, new Rgba(1f, 0.45f, 0.4f), 38f, 0.25f, Sfx.Hit);
                var tw = Proto.Begin(Msg.TrapHit);  // everyone's game draws the bar (RoomTrapLook.cs)
                tw.Write((short)Math.Round(t.Pos.X)); tw.Write((short)Math.Round(t.Pos.Y)); tw.Write((byte)Math.Max(1, Math.Min(255, (int)(255f * hp / RoomTraps.TurretHp(Wave)))));
                session.Broadcast(Proto.End(tw));
                NoteTrapHit(t.Pos, hp / RoomTraps.TurretHp(Wave));
                return;
            }
            trapHp.Remove(key);
            trapWrecks.Add(key);
            roomTrapKey = int.MinValue;  // (rebuilt without it)
            BroadcastFx(FxKind.Boom, t.Pos, new Rgba(1f, 0.5f, 0.3f), 70f, 0.4f, Sfx.Explode);
            foreach (int owner in LootOwners())  // (a few coins, a full copy each)
                AddCoin(owner, 5, t.Pos, 8f, 14f);
            DoLog("a room turret is destroyed");
            BroadcastExpansion();
        }

        void NoteTrapHit(V2 pos, float frac)
        {
            long key = TrapKey(pos);
            trapHpFrac[key] = Math.Max(0.01f, Math.Min(1f, frac));
            trapHitAt[key] = AnimT;
        }

        void ReadTrapHit(BinaryReader r)
        {
            int x = r.ReadInt16(), y = r.ReadInt16();
            float frac = r.ReadByte() / 255f;
            if (!IsHost)
                NoteTrapHit(new V2(x, y), frac);
        }

        void WriteTrapWrecks(BinaryWriter w)
        {
            w.Write((ushort)trapWrecks.Count);
            foreach (long k in trapWrecks)
            {
                w.Write((short)(k >> 32)); w.Write((short)(int)(k & 0xFFFFFFFF));
            }
            w.Write((ushort)trapShots.Count);  // (then the shots each turret has fired: its ammo, for a game that joins late)
            foreach (var kv in trapShots)
            {
                w.Write((short)(kv.Key >> 32)); w.Write((short)(int)(kv.Key & 0xFFFFFFFF)); w.Write((byte)Math.Min(255, kv.Value));
            }
        }

        /// Host: a turret fired one of its shots; everyone's game counts it (the ammo gauge, an empty turret's look).
        void SpendTurretShot(V2 pos)
        {
            long key = TrapKey(pos);
            trapShots.TryGetValue(key, out int n);
            trapShots[key] = ++n;
            var tw = Proto.Begin(Msg.TrapAmmo);
            tw.Write((short)Math.Round(pos.X)); tw.Write((short)Math.Round(pos.Y)); tw.Write((byte)Math.Min(255, n));
            session.Broadcast(Proto.End(tw));
            if (n >= RoomTraps.TurretAmmo)
                DoLog("a room turret runs out of ammo");
        }

        void ReadTrapAmmo(BinaryReader r)
        {
            int x = r.ReadInt16(), y = r.ReadInt16(), n = r.ReadByte();
            if (!IsHost)
                trapShots[TrapKey(new V2(x, y))] = n;
        }

        void ReadTrapWrecks(BinaryReader r)
        {
            int n = r.ReadUInt16();
            var set = new HashSet<long>();
            for (int i = 0; i < n; i++)
            {
                int x = r.ReadInt16(), y = r.ReadInt16();
                set.Add(((long)x << 32) ^ (uint)y);
            }
            if (!set.SetEquals(trapWrecks))
            {
                trapWrecks.Clear();
                trapWrecks.UnionWith(set);
                roomTrapKey = int.MinValue;
            }
            int m = r.ReadUInt16();
            var shots = new Dictionary<long, int>();
            for (int i = 0; i < m; i++)
            {
                int x = r.ReadInt16(), y = r.ReadInt16();
                shots[((long)x << 32) ^ (uint)y] = r.ReadByte();
            }
            if (!IsHost)
            {
                trapShots.Clear();
                foreach (var kv in shots)
                    trapShots[kv.Key] = kv.Value;
            }
        }

        /// Host, on a map reset: the turrets come back with the new map.
        internal void ClearTrapWrecks()
        {
            trapWrecks.Clear();
            trapHp.Clear();
            trapHpFrac.Clear();
            trapHitAt.Clear();
            trapShots.Clear();  // (full magazines again)
            trapCd.Clear();
            roomTrapKey = int.MinValue;
        }

        /// Host, every tick: spike plates hurt whoever stands on them while up (`SpikesUp`), turrets shoot the nearest player in a wave.
        void TickRoomTraps(float dt)
        {
            if (!IsHost || !TrapsLive)
                return;
            var traps = RoomTrapList;
            for (int i = 0; i < traps.Count; i++)
            {
                var t = traps[i];
                if (t.Kind == TrapKind.Slow || t.Kind == TrapKind.Trapdoor)  // (turrets and spikes work in fog too; a trapdoor is your own game's: Trapdoors.cs)
                    continue;
                long cdKey = TrapKey(t.Pos) ^ ((long)t.Kind << 58);
                trapCd.TryGetValue(cdKey, out float cd);
                cd -= dt;
                if (t.Kind == TrapKind.Laser)
                {
                    var beam = RoomTraps.LaserBeam(t, TrapClock);
                    if (cd <= 0f && beam.Live)
                        foreach (var p in Players.Values)
                            if (Hittable(p) && RelicGauntlet.Touches(beam, p.Pos, p.Def.HitR * 0.5f))
                            {
                                Damage(p, RelicGauntlet.LaserDamage(Wave), "Laser");
                                cd = RelicGauntlet.HurtEvery;
                            }
                }
                else if (t.Kind == TrapKind.Spike)
                {
                    if (!RoomTraps.SpikesUp(TrapClock, t.Phase))
                        cd = 0f;  // (down: the next pop hurts at once)
                    else if (cd <= 0f)
                        foreach (var p in Players.Values)
                            if (!p.Downed && RoomTraps.InRect(t.Pos, p.Pos, t.HalfX + p.Def.HitR * 0.5f, t.HalfY + p.Def.HitR * 0.5f))
                            {
                                Damage(p, RoomTraps.SpikeDamage(Wave), "Spike trap");
                                cd = RoomTraps.SpikeTick;  // (everyone on it is hurt; the plate then waits a tick)
                            }
                }
                else if (cd <= 0f && TurretAmmoLeft(t.Pos) > 0)
                {
                    Player best = null;
                    float bd = RoomTraps.TurretRange * RoomTraps.TurretRange;
                    foreach (var p in Players.Values)
                        if (!p.Downed && (p.Pos - t.Pos).LengthSq < bd && RoomTraps.InArc(t.Pos, t.Face, p.Pos) && TurretSees(t.Pos, p.Pos))
                        {
                            bd = (p.Pos - t.Pos).LengthSq;
                            best = p;
                        }
                    if (best != null)
                    {
                        V2 dir = (best.Pos - t.Pos).Normalized();
                        SpawnBullet(Defs.SmallShot, t.Pos + dir * (t.Face.X != 0f || t.Face.Y != 0f ? 20f : 22f), dir * RoomTraps.TurretShotSpeed, 0f, RoomTraps.TurretLife, RoomTraps.TurretDamage(Wave), 0);  // (from the one-tile barrel's tip: RoomTrapLook.cs EmbBarrel, FreeBarrel)
                        cd = RoomTraps.TurretInterval;
                        SpendTurretShot(t.Pos);
                    }
                }
                trapCd[cdKey] = Math.Max(cd, 0f);
            }
        }
    }
}
