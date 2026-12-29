using System;
using System.Collections.Generic;
using System.IO;

namespace Arena
{
    /// A moving floor's kind (Docs/MovingFloors.md): PLATFORM (a slab over a void that carries whoever stands on it), RETRACTING
    /// (floor that slides or shrinks away and opens the void, carrying no one), CRUMBLING (shakes `Game.CrumbleShake` s after anyone
    /// steps on it, then is gone `Game.CrumbleGone` s, then comes back).
    public enum FloorKind : byte { Platform, Retracting, Crumbling }

    /// One moving floor over a void (Docs/MovingFloors.md): its shape and motion are a shifting wall's (`ShiftWall`: base shape plus
    /// SLIDE / SPIN / MORPH on one beat), so its pose is a pure function of `Game.TrapClock` and every machine sees the same floor
    /// with nothing sent. Where it covers a pit there is ground: nobody falls (`Game.VoidAt`). Not a wall: shots and bodies pass over.
    /// A CRUMBLING floor's state is the one thing sent: when it was stepped on (`Msg.FloorCrumble`).
    public sealed class MovingFloor
    {
        public FloorKind Kind;
        public ShiftWall Motion = new ShiftWall();

        /// Does it carry what stands on it (a PLATFORM)? A RETRACTING floor slides out from under you.
        public bool Carries => Kind == FloorKind.Platform;

        public MovingFloor() { }
        public MovingFloor(FloorKind kind, ShiftWall motion)
        {
            Kind = kind;
            Motion = motion;
            motion.Finish();
        }

        /// How deep p is inside the floor at this clock (0: off it).
        public float DepthAt(float clock, V2 p)
        {
            if (!Motion.Near(p, 0f))
                return 0f;
            var q = Motion.CornersAt(clock);
            return ShiftingWalls.Contains(q, p) ? ShiftingWalls.NearestEdge(q, p).DistanceTo(p) : 0f;
        }

        /// Is p on the floor at this clock, at least `pad` in from its edge?
        public bool Holds(float clock, V2 p, float pad = 0f) => DepthAt(clock, p) > pad;

        /// Where a point riding the floor from clock t0 is at t1: the same spot on the floor (slid, turned and stretched with it).
        public V2 Carry(V2 p, float t0, float t1)
        {
            ShiftPose a = Motion.PoseAt(t0), b = Motion.PoseAt(t1);
            V2 d = p - a.Mid;
            float c0 = (float)Math.Cos(-a.Rot), s0 = (float)Math.Sin(-a.Rot);
            float lx = d.X * c0 - d.Y * s0, ly = d.X * s0 + d.Y * c0;  // (in the floor's own frame at t0)
            if (a.Form.HW > 0.5f) lx *= b.Form.HW / a.Form.HW;
            if (a.Form.HH > 0.5f) ly *= b.Form.HH / a.Form.HH;
            float c1 = (float)Math.Cos(b.Rot), s1 = (float)Math.Sin(b.Rot);
            return new V2(b.Mid.X + lx * c1 - ly * s1, b.Mid.Y + lx * s1 + ly * c1);
        }
    }

    /// A moving floor as a row (`CellLayout.Floors`): its kind (a `FloorKind`), then a shifting wall's row for its shape and motion
    /// (`ShiftingWalls`: x, y, w, h, shape, move, pause, ease, offset, slide dir + distance, spin, MORPH stops), so it turns, mirrors,
    /// maps, saves and edits as one.
    public static class FloorRows
    {
        public const int Kind = 0, At = 1;

        /// The shifting wall row inside (a copy).
        public static int[] Motion(int[] row)
        {
            var m = new int[Math.Max(0, row.Length - At)];
            Array.Copy(row, At, m, 0, m.Length);
            return m;
        }

        /// A floor row from a kind and a shifting wall row.
        public static int[] Join(int kind, int[] motion)
        {
            var r = new int[motion.Length + At];
            r[Kind] = kind;
            Array.Copy(motion, 0, r, At, motion.Length);
            return r;
        }

        /// A new still PLATFORM over the box x, y, w, h.
        public static int[] Row(int x, int y, int w, int h, FloorKind kind = FloorKind.Platform) => Join((int)kind, ShiftingWalls.Row(x, y, w, h));

        public static FloorKind KindOf(int[] row) => (FloorKind)Math.Min(2, Math.Max(0, row[Kind]));

        public static bool RowOk(int[] row) => row != null && row.Length > At && ShiftingWalls.RowOk(Motion(row));

        public static int[] Turned(int[] row, int k, int size) => Join(row[Kind], ShiftingWalls.Turned(Motion(row), k, size));
        public static int[] Mirrored(int[] row, int size) => Join(row[Kind], ShiftingWalls.Mirrored(Motion(row), size));

        /// As `ShiftingWalls.MapRow`, the box (already mapped) after the kind.
        public static int[] MapRow(int[] boxed, Func<int, int, int[]> f, bool flip) => Join(boxed[Kind], ShiftingWalls.MapRow(Motion(boxed), f, flip));

        public static MovingFloor Of(int[] row, Func<float, float, V2> toWorld, float scale) => new MovingFloor(KindOf(row), ShiftingWalls.Of(Motion(row), toWorld, scale));

        /// The world's moving floors (built with the world: `Expansion.Build`): every grid cell's rows, turned and mirrored with the cell.
        public static void AddCell(List<MovingFloor> to, ExpansionRoom r, Dictionary<long, CellLayouts.CellPlan> plans)
        {
            foreach (var o in CellLayouts.CellOrigins(r))
            {
                CellLayouts.CellOf(o.X + 1, o.Y + 1, out int cx, out int cy);
                if (!CellLayouts.TryPlan(plans, cx, cy, out var plan))
                    continue;
                var t = CellLayouts.TurnedOf(plan);
                if (t.Floors == null)
                    continue;
                foreach (var row in t.Floors)
                    if (RowOk(row))
                        to.Add(Of(row, (x, y) => CellLayouts.ToWorld(o, x, y), CellLayouts.Scale));
            }
        }

        /// A plan of core pieces' moving floors (`CoreLayouts.Floor`: the Grid core's, a boss arena's) in the world.
        public static void AddPieces(List<MovingFloor> to, IEnumerable<int[]> pieces, Func<float, float, V2> at, float scale)
        {
            foreach (var p in pieces)
                if (p[0] == CoreLayouts.Floor)
                {
                    var row = CoreLayouts.FloorRow(p);
                    if (RowOk(row))
                        to.Add(Of(row, at, scale));
                }
        }

        public static void AddCore(List<MovingFloor> to, CoreLayoutId id) => AddPieces(to, CoreLayouts.Expanded(id), CoreLayouts.ToWorld, CoreLayouts.FrameToWorld);

        /// What's wrong with a core piece floor (null: fine): its middle not over one of the plan's pits.
        public static string PieceProblem(int[] p, IEnumerable<int[]> pieces)
        {
            var row = CoreLayouts.FloorRow(p);
            if (!RowOk(row))
                return "is broken";
            var m = Motion(row);
            float x = m[0] + m[2] * 0.5f, y = m[1] + m[3] * 0.5f;
            foreach (var q in pieces)
                if (q[0] == CoreLayouts.Pit || q[0] == CoreLayouts.RoundPit)
                {
                    var b = CoreLayouts.BoxOf(q);
                    if (x > b[0] && y > b[1] && x < b[2] && y < b[3])
                        return null;
                }
            return "is not over a pit";
        }

        /// What's wrong with a cell's floor (null: fine): not over a pit, or (moving) out of the cell.
        public static string Problem(int[] row, CellLayout l)
        {
            var m = Motion(row);
            float x = m[0] + m[2] * 0.5f, y = m[1] + m[3] * 0.5f;
            if (!Array.Exists(l.Pits ?? new int[0][], p => CellLayouts.InPit(p, x, y, 0)))
                return "is not over a pit";
            foreach (var q in ShiftingWalls.Sweep(ShiftingWalls.InFrame(m)))
                foreach (var c in q)
                    if (c.X < -1f || c.Y < -1f || c.X > CellLayouts.Cell + 1f || c.Y > CellLayouts.Cell + 1f)
                        return "moves out of the cell";
            return null;
        }
    }

    public sealed partial class World
    {
        public MovingFloor[] Floors = new MovingFloor[0];  // moving floors over the pits (MovingFloors.cs)
    }

    /// Moving floors in play (Docs/MovingFloors.md). The void is a pit not covered by a floor now (`VoidAt`): falling (players' `PitLocal`,
    /// enemies' `PitEnemy`) asks it. Walking (`KeepEnemyOffPits`, bots) and steering (`PitSteerLayout`) see the pits less the BRIDGES
    /// (`WalkPits`: floors that stand still and don't crumble, Bridges.cs), so enemies and bots cross those; they never walk onto one that
    /// moves or crumbles, but one shoved onto it stands there, rides it and keeps to it. A PLATFORM carries a body
    /// whose middle is on it and over a pit (`CarryOnFloors`: your own game moves you, the host its enemies). Safe ground
    /// (`pitSafe`) is still ground, never a floor.
    /// CRUMBLING (host): anyone standing on one (a player up, an enemy that doesn't hover) starts it: it shakes `CrumbleShake` s (still
    /// ground), is gone `CrumbleGone` s (void: whoever is on it falls), then comes back and can go again. The host sends the clock it
    /// began at (`Msg.FloorCrumble`), so every machine drops it together; a map reset brings them all back (`crumbleAt.Clear`).
    public partial class Game
    {
        static readonly MovingFloor[] noFloors = new MovingFloor[0];

        public const float CrumbleShake = 0.7f;  // a crumbling floor shakes this long once stepped on (still ground)
        public const float CrumbleGone = 2.5f;   // ...then is gone this long, then comes back

        /// A crumbling floor's index -> the traps' clock it began to crumble at (every machine; the host sends it).
        readonly Dictionary<int, float> crumbleAt = new Dictionary<int, float>();
        MovingFloor[] crumbleOf;  // the floors `crumbleAt` counts (a boss arena going up or down swaps them: forget the old ones)

        void CrumbleSync()
        {
            var floors = ActiveFloors;
            if (crumbleOf == floors)
                return;
            crumbleAt.Clear();
            crumbleOf = floors;
        }
        public int Crumbles;  // counter (tests)

        /// Seconds since floor i began to crumble (-1: whole).
        public float CrumbleT(int i)
        {
            CrumbleSync();
            if (!crumbleAt.TryGetValue(i, out float at))
                return -1f;
            float u = TrapClock - at;
            return u >= 0f && u < CrumbleShake + CrumbleGone ? u : -1f;
        }

        /// Floor i is shaking: about to go.
        public bool FloorShaking(int i) { float u = CrumbleT(i); return u >= 0f && u < CrumbleShake; }

        /// Floor i has crumbled away for now.
        public bool FloorGone(int i) => CrumbleT(i) >= CrumbleShake;

        /// Host, every tick: a whole crumbling floor someone stands on starts to go; one back from crumbling is forgotten.
        void TickCrumbles()
        {
            CrumbleSync();
            var floors = ActiveFloors;
            if (floors.Length == 0)
                return;
            float t = TrapClock;
            for (int i = 0; i < floors.Length; i++)
            {
                var f = floors[i];
                if (f.Kind != FloorKind.Crumbling)
                    continue;
                if (crumbleAt.TryGetValue(i, out float at))
                {
                    if (t - at < CrumbleShake + CrumbleGone && t >= at)
                        continue;
                    crumbleAt.Remove(i);
                }
                if (!SomeoneOn(f, t))
                    continue;
                crumbleAt[i] = t;
                Crumbles++;
                var w = Proto.Begin(Msg.FloorCrumble);
                w.Write((ushort)i);
                w.Write(t);
                session.Broadcast(Proto.End(w));
            }
        }

        bool SomeoneOn(MovingFloor f, float t)
        {
            foreach (var p in Players.Values)
                if (!p.Downed && f.Holds(t, p.Pos))
                    return true;
            foreach (var e in Enemies.Values)
                if (!HoversOverPits(e) && e.Hp > 0f && f.Holds(t, e.Pos))
                    return true;
            return false;
        }

        void ReadFloorCrumble(BinaryReader r)
        {
            int i = r.ReadUInt16();
            float at = r.ReadSingle();
            CrumbleSync();
            if (!IsHost)
                crumbleAt[i] = at;
        }

        /// The moving floors in play: the Expanding map's while its walls are up (the Grid core's included), else a boss arena's.
        public MovingFloor[] ActiveFloors => RoomsOn ? CurrentWorld?.Floors ?? noFloors : BossArenaOn ? ArenaPlan.Floors : noFloors;

        /// The floor under p now (at least `pad` in from its edge), or -1.
        public int FloorAt(V2 p, float pad = 0f)
        {
            var floors = ActiveFloors;
            float t = TrapClock;
            for (int i = 0; i < floors.Length; i++)
                if (floors[i].Holds(t, p, pad) && (floors[i].Kind != FloorKind.Crumbling || !FloorGone(i)))
                    return i;
            return -1;
        }

        /// The pit holding p (grown by pad) where no floor covers it now, or -1: where a body falls.
        public int VoidAt(V2 p, float pad = 0f)
        {
            int pit = PitAt(p, pad);
            if (pit < 0 || ActiveFloors.Length == 0)
                return pit;
            return FloorAt(p, pad) >= 0 ? -1 : pit;
        }

        /// A body standing at p over a pit, on a PLATFORM: where the last `dt` s of the platform's motion take it.
        public V2 CarryOnFloors(V2 p, float dt)
        {
            var floors = ActiveFloors;
            if (floors.Length == 0 || dt <= 0f || PitAt(p) < 0)
                return p;
            float t1 = TrapClock, t0 = t1 - dt;
            for (int i = 0; i < floors.Length; i++)
            {
                var f = floors[i];
                if (f.Carries && f.Motion.Moves && f.Holds(t0, p))
                    return f.Carry(p, t0, t1);
            }
            return p;
        }

        /// Pits as walking sees them: every pit less its bridges (Bridges.cs) for a body on the ground (it never walks onto a floor that
        /// moves or crumbles), only the void for one already on such a floor (it keeps to it).
        int WalkHole(V2 p, float pad, bool onFloor) => onFloor ? VoidAt(p, pad) : WalkPitAt(p, pad);

        /// Is a body at p standing over a pit on a floor that moves or crumbles?
        bool OnMovingFloor(V2 p) => ActiveFloors.Length > 0 && WalkPitAt(p) >= 0 && FloorAt(p) >= 0;
    }
}
