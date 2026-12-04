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

    public sealed partial class World
    {
        public MovingFloor[] Floors = new MovingFloor[0];  // moving floors over the pits (MovingFloors.cs)
    }

    /// Moving floors in play (Docs/MovingFloors.md). The void is a pit not covered by a floor now (`VoidAt`): falling (players' `PitLocal`,
    /// enemies' `PitEnemy`) asks it; walking (`KeepEnemyOffPits`, bots) and steering (`PitSteerLayout`) still see every pit, so an
    /// enemy never walks onto a moving floor, but one shoved onto it stands there, rides it and keeps to it. A PLATFORM carries a body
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
        public int Crumbles;  // counter (tests)

        /// Seconds since floor i began to crumble (-1: whole).
        public float CrumbleT(int i)
        {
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
            if (!IsHost)
                crumbleAt[i] = at;
        }

        /// The moving floors in play: the Expanding map's, while its walls are up.
        public MovingFloor[] ActiveFloors => RoomsOn ? CurrentWorld?.Floors ?? noFloors : noFloors;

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

        /// Pits as walking sees them: every pit for a body on the ground (it never walks onto a floor), only the void for one already
        /// on a floor (it keeps to it).
        int WalkHole(V2 p, float pad, bool onFloor) => onFloor ? VoidAt(p, pad) : PitAt(p, pad);

        /// Is a body at p standing on a floor over a pit?
        bool OnMovingFloor(V2 p) => ActiveFloors.Length > 0 && PitAt(p) >= 0 && FloorAt(p) >= 0;
    }
}
