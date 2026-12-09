using System;
using System.IO;
using System.Collections.Generic;

namespace Arena
{
    public enum TrapKind : byte { Turret, Spike, Slow, Laser, Trapdoor, Camera, Plate, Door, Lever }  // (Trapdoor: Trapdoors.cs; Camera, Plate, Door, Lever: set in a cell, not traps: Wiring.cs)

    /// A room trap (owner Nov 20): one a cell layout sets by hand (`CellLayout.SetTraps`) in a Combat room, or a core plan's or boss arena's.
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

    /// Room traps: every Combat cell's set traps (`CellLayout.SetTraps`, placed in the Cell Editor; a trap odds square rolls, seeded from
    /// the cell: no wire data, every machine derives the same list from `Expanded`; no rolled slots since Dec 4, Docs/CleanSlate.md). A turret shoots the nearest player in a wave, a spike plate hurts
    /// whoever stands on it while its spikes are up (a slow on/off cycle), a slow field slows whoever stands in it. Shops, the Black Market, chest and other rooms never get any. Look: Game/RoomTrapLook.cs.
    public static class RoomTraps
    {
        public const float SpikeTick = 0.6f, SlowMult = 0.55f;
        public const float Tile = 50f;  // the floor grid (FloorGridLook.cs): world-anchored lines this far apart (the lattice's origin and cell are on it); plates sit on whole squares of it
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

        /// A plate's middle on one axis so its edges lie on grid lines: a square's middle for an odd number of squares, a line for an even one.
        public static float SnapCentre(float v, float half)
        {
            bool odd = ((int)Math.Round(2f * half / Tile) & 1) == 1;
            return odd ? (float)Math.Floor(v / Tile) * Tile + Tile / 2f : (float)Math.Round(v / Tile) * Tile;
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

        public static bool InRect(V2 centre, V2 p, float hx, float hy) => Math.Abs(p.X - centre.X) <= hx && Math.Abs(p.Y - centre.Y) <= hy;

        /// A room that may hold traps: a whole-cell Combat room (not the core).
        public static bool Eligible(ExpansionRoom r)
            => (r.Kind == RoomKind.Combat || r.Kind == RoomKind.Node) && !r.Floating && r.Surprise == 0 && CellLayouts.OnLattice(r) && !Expansion.IsGridCore(r);

        /// One cell's traps, in the cell's own frame (0..600): exactly the ones its layout sets (`SetTrapsOf`; a trap odds square rolls,
        /// seeded from the cell's place (cx, cy)). Spike plates take turns (`RoomTrap.Phase`) as set, shifted by `roomPhase` (`RoomPhase`:
        /// one for all of a room's cells, so a plate cut at a seam fires as one; owner Dec 9); none given, by the cell's own place.
        public static List<RoomTrap> CellTraps(CellLayouts.CellPlan plan, int cx, int cy, int roomPhase = -1)
        {
            var turned = CellLayouts.TurnedOf(plan);
            return SetTrapsOf(turned.SetTraps, roomPhase >= 0 ? roomPhase & 1 : (cx + cy) & 1, OddsRng(cx, cy));
        }

        /// The roll of a cell's trap odds squares (seeded from its place): the traps (`CellTraps`) and the pits (`OddsPits`) take the
        /// same rolls in the same order, so a square comes out as one thing on every machine.
        public static DetRandom OddsRng(int cx, int cy) => new DetRandom(unchecked(cx * -2048144777 ^ cy * -1028477379 ^ 0x27d4eb2f));

        /// The trap odds squares of a cell's set traps (turned) that roll a pit this time: each as a box (x, y, w, h) in the cell's frame.
        public static List<int[]> OddsPits(int[][] set, int cx, int cy)
        {
            var list = new List<int[]>();
            var rng = OddsRng(cx, cy);
            foreach (var s in set)
                if (s[0] == CellLayout.TrapOdds)
                {
                    var r = RollOdds(s, rng);
                    if (r != null && r[0] == OddsPit)
                        list.Add(new[] { r[1], r[2], r[3], r[4] });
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
        /// the other way round in every other cell.
        public static List<RoomTrap> SetTrapsOf(int[][] set, int cellPhase, DetRandom rng = null)
        {
            var list = new List<RoomTrap>();
            foreach (var s0 in set)
            {
                var s = s0;
                if (s[0] == CellLayout.TrapOdds)  // (a trap square with odds: rolled here, from the cell's seed; left out with no rng)
                {
                    s = RollOdds(s, rng);
                    if (s == null || s[0] == OddsPit)
                        continue;  // (empty, or a pit: built with the cell's pits, `OddsPits`)
                }
                var kind = (TrapKind)s[0];
                if (Wiring.NotATrap(s[0]))
                    continue;  // (a camera, pressure plate or door: Wiring.cs builds them)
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

        /// An odds square that rolled a pit (`RollOdds`): { OddsPit, x, y, w, h, 0 }.
        public const int OddsPit = -1;

        /// What an odds square (`CellLayout.TrapOdds`) comes out as this time (owner Dec 4, Docs/CleanSlate.md): a spike plate, a slow field
        /// or a pit (the whole square, `OddsPit`) as a row, or null (empty); never a turret (turrets are placed by hand). Every square takes
        /// one roll, kept or not, so the stream stays the same.
        public static int[] RollOdds(int[] s, DetRandom rng)
        {
            if (rng == null)
                return null;
            int r = rng.Int(100);
            int spike = s.Length > 6 ? s[6] : 0, slow = s.Length > 7 ? s[7] : 0, pit = s.Length > 8 ? s[8] : 0;
            if (r < spike) return new[] { (int)TrapKind.Spike, s[1], s[2], s[3], s[4], s[5] };
            if (r < spike + slow) return new[] { (int)TrapKind.Slow, s[1], s[2], s[3], s[4], 0 };
            if (r < spike + slow + pit) return new[] { OddsPit, s[1], s[2], s[3], s[4], 0 };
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
                int phase = RoomPhase(r);
                foreach (var o in CellLayouts.CellOrigins(r))
                {
                    CellLayouts.CellOf(o.X + 1, o.Y + 1, out int cx, out int cy);
                    if (!CellLayouts.TryPlan(plans, cx, cy, out var plan))
                        continue;
                    foreach (var t in CellTraps(plan, cx, cy, phase))  // (design frame to the world: CellLayouts.ToWorld; a laser's beam keeps its width)
                        list.Add(new RoomTrap { Pos = CellLayouts.ToWorld(o, t.Pos.X, t.Pos.Y), To = t.Kind == TrapKind.Laser ? CellLayouts.ToWorld(o, t.To.X, t.To.Y) : V2.Zero, Kind = t.Kind,
                            HalfX = t.Kind == TrapKind.Laser ? t.HalfX : t.HalfX * CellLayouts.Scale, HalfY = t.HalfY * CellLayouts.Scale, Phase = t.Phase, Motion = t.Motion, Amount = (short)Math.Round(t.Amount * CellLayouts.Scale) });  // (a slide's reach too)
                    AddPlateBridges(list, o, plans, cx, cy, plan, phase);
                }
            }
            return list;
        }

        /// The spike phase shift every cell of a room shares: its first cell's place, so neighbouring rooms still tend to alternate.
        public static int RoomPhase(ExpansionRoom r)
        {
            foreach (var o in CellLayouts.CellOrigins(r))
            {
                CellLayouts.CellOf(o.X + 1, o.Y + 1, out int cx, out int cy);
                return (cx + cy) & 1;
            }
            return 0;
        }

        /// Slow fields and spike plates of two cells of one piece that meet on their open seam (a whole room cut at its cell lines,
        /// RoomWhole.cs) joined over the gutter between the cells, as `CellLayouts.AddBridges` does for walls and pits: a plate of the
        /// same kind over the gutter, along the span both share. A spike bridge fires with its halves (the room's one phase, `RoomPhase`).
        public static void AddPlateBridges(List<RoomTrap> to, V2 o, Dictionary<long, CellLayouts.CellPlan> plans, int cx, int cy, CellLayouts.CellPlan plan, int roomPhase = -1)
        {
            if (plan.Seams == 0)
                return;
            var mine = CellTraps(plan, cx, cy, roomPhase);
            for (int side = 0; side < 2; side++)  // (0: the cell to the right, 1: the one below)
            {
                if ((plan.Seams & (1 << side)) == 0 || !CellLayouts.TryPlan(plans, cx + 1 - side, cy + side, out var next))
                    continue;
                var theirs = CellTraps(next, cx + 1 - side, cy + side, roomPhase);
                foreach (var a in mine)
                {
                    if (a.Kind != TrapKind.Slow && a.Kind != TrapKind.Spike)
                        continue;
                    float aAcross = side == 0 ? a.Pos.X + a.HalfX : a.Pos.Y + a.HalfY;
                    if (Math.Abs(aAcross - CellLayouts.Cell) > 0.5f)
                        continue;
                    float aMid = side == 0 ? a.Pos.Y : a.Pos.X, aHalf = side == 0 ? a.HalfY : a.HalfX;
                    foreach (var b in theirs)
                    {
                        if (b.Kind != a.Kind)
                            continue;
                        float bAcross = side == 0 ? b.Pos.X - b.HalfX : b.Pos.Y - b.HalfY;
                        if (Math.Abs(bAcross) > 0.5f)
                            continue;
                        float bMid = side == 0 ? b.Pos.Y : b.Pos.X, bHalf = side == 0 ? b.HalfY : b.HalfX;
                        float lo = Math.Max(aMid - aHalf, bMid - bHalf), hi = Math.Min(aMid + aHalf, bMid + bHalf);
                        if (hi <= lo)
                            continue;
                        float g = (side == 0 ? o.X : o.Y) + Expansion.GridCell;  // (the gutter's middle: it runs Inset either side of the cell line)
                        float s = (side == 0 ? o.Y : o.X) + CellLayouts.Inset + (lo + hi) / 2f * CellLayouts.Scale, half = (hi - lo) / 2f * CellLayouts.Scale;
                        to.Add(new RoomTrap { Pos = side == 0 ? new V2(g, s) : new V2(s, g), Kind = a.Kind,
                            HalfX = side == 0 ? CellLayouts.Inset : half, HalfY = side == 0 ? half : CellLayouts.Inset, Phase = a.Phase });
                    }
                }
            }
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

        /// Host, from SyncTurretStandIns: a turret's stand-in lost health (any hit: RoomTurretStandIn.cs); `hp` is what's left.
        void TurretWorn(V2 pos, float hp)
        {
            float full = RoomTraps.TurretHp(Wave);
            BroadcastFx(FxKind.Ring, pos, new Rgba(1f, 0.45f, 0.4f), 38f, 0.25f, Sfx.Hit);
            var tw = Proto.Begin(Msg.TrapHit);  // everyone's game draws the bar (RoomTrapLook.cs)
            tw.Write((short)Math.Round(pos.X)); tw.Write((short)Math.Round(pos.Y)); tw.Write((byte)Math.Max(1, Math.Min(255, (int)(255f * hp / full))));
            session.Broadcast(Proto.End(tw));
            NoteTrapHit(pos, hp / full);
        }

        /// Host, from TurretStandInDown: the turret `key` (at `pos`) is wrecked (a few coins each; it stays gone this map).
        void TurretWrecked(long key, V2 pos)
        {
            trapHp.Remove(key);
            trapWrecks.Add(key);
            roomTrapKey = int.MinValue;  // (rebuilt without it)
            BroadcastFx(FxKind.Boom, pos, new Rgba(1f, 0.5f, 0.3f), 70f, 0.4f, Sfx.Explode);
            foreach (int owner in LootOwners())  // (a few coins, a full copy each)
                AddCoin(owner, 5, pos, 8f, 14f);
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
            DropTurretStandIns();  // (RoomTurretStandIn.cs: back at full health with the new map)
            roomTrapKey = int.MinValue;
        }

        /// Host, every tick: spike plates hurt whoever stands on them while up (`SpikesUp`), turrets shoot the nearest player in a wave.
        void TickRoomTraps(float dt)
        {
            if (!IsHost)
                return;
            SyncTurretStandIns();  // each turret's stand-in enemy: what every weapon hits (RoomTurretStandIn.cs)
            if (!TrapsLive)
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
