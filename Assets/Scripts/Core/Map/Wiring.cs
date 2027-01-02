using System;
using System.Collections.Generic;
using System.IO;

namespace Arena
{
    /// A pressure plate in the world (Docs/Wiring.md): a floor box that powers its wire while a player stands on it.
    public struct WirePlate
    {
        public V2 Min, Max;
        public int Channel;  // its wire (`Wiring.WorldChannel`)
        public bool Holds(V2 p) => p.X >= Min.X && p.X <= Max.X && p.Y >= Min.Y && p.Y <= Max.Y;
        public V2 Mid => (Min + Max) * 0.5f;
    }

    /// A lever in the world (Docs/Wiring.md): a switch on the floor a player flips with Interact; it powers its wire while on.
    public struct WireLever
    {
        public V2 Pos;
        public int Channel;  // its wire (`Wiring.WorldChannel`)
    }

    /// Wiring in the Cell Editor (Docs/Wiring.md, owner Dec 5): triggers wired to targets. A wire is a channel number (1-15) shared by a
    /// cell's rows: a trigger powers it, every target on it acts. Now: PLATE (a trigger: powered while a player stands on it) and DOOR (a
    /// target: a wall on a hinge that swings open while its wire is powered, shut about a second after). Rows live in `CellLayout.SetTraps`:
    ///   plate  { Plate, x, y, w, h, channel }                  (a box on whole floor squares, as a spike plate)
    ///   door   { Door, hinge x, y, tip x, y, channel, swing }  (two points, as a laser; swing +1 clockwise, -1 the other way)
    ///   lever  { Lever, x, y, 0, 0, channel }                  (a point on the floor, as a turret's: flipped with Interact, on until flipped back)
    ///   camera { Camera, x, y, 0, 0, sweep }                    (a point by a wall, as a turret; sweep: degrees either side, 0 the default)
    /// The CAMERA row is no wire thing: the Security Camera placed by hand (SecurityCamera.cs `PlantSetCameras`).
    public static class Wiring
    {
        public const int MaxChannel = 15;
        public const int DoorMinLen = 60;       // design frame units (the cell's 600 frame)
        public const int DoorThick = 24;        // a door leaf's thickness in the frame (36 px in the world, as a cell's walls)
        public const float SwingTime = 0.45f;   // seconds to swing all the way
        public const float SwingAngle = (float)(Math.PI / 2);  // 90 degrees
        public const float HoldOpen = 0.8f;     // a door stays open this long after its wire goes off
        public const float LeverReach = 70f;    // world px: how near a player stands to flip a lever
        public const float LeverCool = 0.35f;   // seconds between flips of one lever
        public static readonly int[] CameraSweeps = { 0, 20, 30, 45, 60, 90 };  // the CAMERA tool's sweeps, degrees either side (0: the default, 43)

        public static bool TwoPoint(int kind) => kind == (int)TrapKind.Laser || kind == (int)TrapKind.Door;
        public static bool NotATrap(int kind) => kind == (int)TrapKind.Camera || kind == (int)TrapKind.Plate || kind == (int)TrapKind.Door || kind == (int)TrapKind.Lever;
        public static bool IsTrigger(int kind) => kind == (int)TrapKind.Plate || kind == (int)TrapKind.Lever;
        /// A row that is one spot (x, y; no size): a turret, camera or lever.
        public static bool IsPoint(int kind) => kind == (int)TrapKind.Turret || kind == (int)TrapKind.Camera || kind == (int)TrapKind.Lever;
        public static bool IsTarget(int kind) => kind == (int)TrapKind.Door;
        public static bool Wireable(int kind) => IsTrigger(kind) || IsTarget(kind);

        public static int[] Camera(int x, int y, int sweep = 0) => new[] { (int)TrapKind.Camera, x, y, 0, 0, sweep };
        public static int[] Plate(int x, int y, int w, int h, int channel = 0) => new[] { (int)TrapKind.Plate, x, y, w, h, channel };
        public static int[] Lever(int x, int y, int channel = 0) => new[] { (int)TrapKind.Lever, x, y, 0, 0, channel };
        public static int[] Door(int hx, int hy, int tx, int ty, int channel = 0, int swing = 1) => new[] { (int)TrapKind.Door, hx, hy, tx, ty, channel, swing };

        /// A row's wire (0: none).
        public static int ChannelOf(int[] row) => Wireable(row[0]) && row.Length > 5 ? row[5] : 0;

        public static int SwingOf(int[] row) => row.Length > 6 && row[6] < 0 ? -1 : 1;

        /// The smallest wire no row of this cell uses (0: all 15 are taken).
        public static int FreeChannel(int[][] rows)
        {
            for (int c = 1; c <= MaxChannel; c++)
            {
                bool used = false;
                foreach (var r in rows ?? new int[0][])
                    if (ChannelOf(r) == c) { used = true; break; }
                if (!used)
                    return c;
            }
            return 0;
        }

        /// A wire's id in the world: the cell's place and the channel, so cells never share a wire.
        public static int WorldChannel(int cx, int cy, int channel) => (((cx + 1024) & 2047) << 15) | (((cy + 1024) & 2047) << 4) | (channel & 15);

        /// A door as a shifting wall on a hinge (`ShiftWall.DoorPose`): `hinge` to `tip` shut, swinging `swing` (+1 clockwise on screen).
        public static ShiftWall DoorWall(V2 hinge, V2 tip, int swing, int channel, float thick)
        {
            var d = tip - hinge;
            var s = new ShiftWall
            {
                Mid = hinge, Shape = ShiftShape.Rect, W = d.Length, H = thick,
                DoorChannel = channel, Hinge = hinge, DoorAng = d.Angle, DoorSwing = swing < 0 ? -1 : 1, DoorLen = d.Length, DoorThick = thick,
            };
            s.Reach = d.Length + thick;
            return s;
        }

        /// A door's leaf at `open` (0 shut, 1 swung) as steering walls (Gates.cs `SteerPlan`): one box when it lies along an axis,
        /// else a row of discs down it.
        public static void DoorSolids(ShiftWall s, float open, List<Solid> into)
        {
            var pose = s.DoorPose(open);
            V2 dir = V2.FromAngle(pose.Rot);
            float half = s.DoorLen / 2f, t = s.DoorThick / 2f;
            if (Math.Abs(dir.X) > 0.999f || Math.Abs(dir.Y) > 0.999f)
            {
                bool across = Math.Abs(dir.X) > Math.Abs(dir.Y);
                into.Add(new Solid { Pos = pose.Mid, HW = across ? half : t, HH = across ? t : half });
                return;
            }
            int n = Math.Max(2, (int)Math.Ceiling(s.DoorLen / t));
            for (int k = 0; k <= n; k++)
                into.Add(new Solid { Round = true, Pos = s.Hinge + dir * (s.DoorLen * k / n), R = t });
        }

        /// A built room's cells' doors (into `doors`, with the shifting walls), pressure plates and levers, turned with each cell.
        public static void AddCell(List<ShiftWall> doors, List<WirePlate> plates, List<WireLever> levers, ExpansionRoom r, Dictionary<long, CellLayouts.CellPlan> plans)
        {
            foreach (var o in CellLayouts.CellOrigins(r))
            {
                CellLayouts.CellOf(o.X + 1, o.Y + 1, out int cx, out int cy);
                if (!CellLayouts.TryPlan(plans, cx, cy, out var plan))
                    continue;
                var t = CellLayouts.TurnedOf(plan);
                foreach (var row in t.SetTraps ?? new int[0][])
                {
                    if (row.Length < 6)
                        continue;
                    int ch = ChannelOf(row);
                    if (row[0] == (int)TrapKind.Plate && row[3] > 0 && row[4] > 0)
                        plates.Add(new WirePlate { Min = CellLayouts.ToWorld(o, row[1], row[2]), Max = CellLayouts.ToWorld(o, row[1] + row[3], row[2] + row[4]), Channel = ch == 0 ? 0 : WorldChannel(cx, cy, ch) });
                    else if (row[0] == (int)TrapKind.Lever)
                        levers.Add(new WireLever { Pos = CellLayouts.ToWorld(o, row[1], row[2]), Channel = ch == 0 ? 0 : WorldChannel(cx, cy, ch) });
                    else if (row[0] == (int)TrapKind.Door)
                    {
                        V2 a = CellLayouts.ToWorld(o, row[1], row[2]), b = CellLayouts.ToWorld(o, row[3], row[4]);
                        if (a.DistanceTo(b) >= DoorMinLen)
                            doors.Add(DoorWall(a, b, SwingOf(row), ch == 0 ? -1 : WorldChannel(cx, cy, ch), DoorThick * CellLayouts.Scale));
                    }
                }
            }
        }
    }

    public sealed partial class World
    {
        /// The pressure plates of the built rooms' cells (Wiring.cs); their doors are in `Shifts`.
        public WirePlate[] Plates = new WirePlate[0];
        /// The levers of the built rooms' cells (Wiring.cs).
        public WireLever[] Levers = new WireLever[0];
    }

    public partial class Game
    {
        readonly HashSet<int> wirePowered = new HashSet<int>();
        readonly List<int> wireScratch = new List<int>();
        float wireBeat;
        bool[] leverOn = new bool[0];      // each of the world's levers flipped on (host decides; sent with Msg.WireState)
        float[] leverCool = new float[0];
        WireLever[] leverOf;               // the levers those are for (a world built again keeps each lever's state by its place and wire)
        float[] doorWant;                  // guest: each wired door's swing as the host last had it (Msg.WireState; null: none yet)
        byte[] doorSent = new byte[0];     // host: the doors' swings as last sent
        float doorSendT;
        const float DoorSendEvery = 0.1f;  // host: how often the doors' swings go out while any moves

        /// Is lever i on now?
        public bool LeverOn(int i) => i >= 0 && i < leverOn.Length && leverOn[i];

        /// The lever a player at p can flip (within LeverReach), or -1.
        public int LeverNear(V2 p)
        {
            var w = CurrentWorld;
            if (w == null || !ExpandingOn || !RoomsOn)
                return -1;
            int best = -1;
            float bestD = Wiring.LeverReach;
            for (int i = 0; i < w.Levers.Length; i++)
            {
                float d = w.Levers[i].Pos.DistanceTo(p);
                if (d <= bestD) { bestD = d; best = i; }
            }
            return best;
        }

        /// This game's player flips the lever they stand by (Interact). The host decides.
        public void PullLever()
        {
            if (Me == null || Me.Downed)
                return;
            int i = LeverNear(Me.Pos);
            if (i < 0)
                return;
            if (IsHost)
            {
                HostPullLever(MyId, i);
                return;
            }
            var w = Proto.Begin(Msg.LeverPull);
            w.Write((ushort)i);
            session.SendToHost(Proto.End(w));
        }

        public void OnLeverPull(int peer, BinaryReader r) => HostPullLever(peer, r.ReadUInt16());

        void HostPullLever(int id, int i)
        {
            var w = CurrentWorld;
            SyncLevers();
            if (!IsHost || w == null || i >= w.Levers.Length || !Players.TryGetValue(id, out var p) || p.Downed || p.Pos.FartherThan(w.Levers[i].Pos, Wiring.LeverReach + 40f) || leverCool[i] > 0f)
                return;
            leverOn[i] = !leverOn[i];
            leverCool[i] = Wiring.LeverCool;
            Sounds.Add(Sfx.Pick);
            DoLog(p.Name + " flips a lever " + (leverOn[i] ? "on" : "off"));
            BroadcastWires();
        }

        /// The lever states match the world's levers: a world built again (a room added, an edit in the Cell Editor) keeps each
        /// lever's state when a lever stands at the same place on the same wire; any other lever starts off.
        void SyncLevers()
        {
            var w = CurrentWorld;
            if (w == null || leverOf == w.Levers)
                return;
            var on = new bool[w.Levers.Length];
            var cool = new float[w.Levers.Length];
            if (leverOf != null)
                for (int i = 0; i < on.Length; i++)
                    for (int j = 0; j < leverOf.Length && j < leverOn.Length; j++)
                        if (leverOf[j].Channel == w.Levers[i].Channel && leverOf[j].Pos.DistanceTo(w.Levers[i].Pos) < 1f)
                        {
                            on[i] = leverOn[j];
                            cool[i] = j < leverCool.Length ? leverCool[j] : 0f;
                            break;
                        }
            leverOf = w.Levers;
            leverOn = on;
            leverCool = cool;
        }
        readonly V2[] wireCorners = new V2[8];

        /// Is this wire powered now (a player on one of its plates, as the host has it)?
        public bool WirePowered(int channel) => channel > 0 && wirePowered.Contains(channel);

        /// Is a player standing on this plate now (every game: its look)?
        public bool PlatePressed(WirePlate p)
        {
            foreach (var q in Players.Values)
                if (!q.Downed && p.Holds(q.Pos))
                    return true;
            return false;
        }

        /// Every game, every tick: the host works out which wires are powered (sent as `Msg.WireState` when it changes, and once a
        /// second while any is, for anyone who joins), and every door eases toward open while its wire is powered, shut after
        /// `HoldOpen` without it; a door never closes on anyone: someone in its way sends it back open. The host decides each door's
        /// swing (it goes out in `Msg.WireState` while any door moves); a guest's doors ease toward the host's.
        void TickWiring(float dt)
        {
            var w = CurrentWorld;
            if (w == null || !ExpandingOn)
                return;
            SyncLevers();
            for (int i = 0; i < leverCool.Length; i++)
                leverCool[i] = Math.Max(0f, leverCool[i] - dt);
            if (IsHost)
            {
                wireScratch.Clear();
                if (RoomsOn)
                {
                    foreach (var p in w.Plates)
                        if (p.Channel > 0 && !wireScratch.Contains(p.Channel) && PlatePressed(p))
                            wireScratch.Add(p.Channel);
                    for (int i = 0; i < w.Levers.Length; i++)
                        if (leverOn[i] && w.Levers[i].Channel > 0 && !wireScratch.Contains(w.Levers[i].Channel))
                            wireScratch.Add(w.Levers[i].Channel);
                }
                bool same = wireScratch.Count == wirePowered.Count;
                foreach (int c in wireScratch)
                    same &= wirePowered.Contains(c);
                if (!same)
                {
                    wirePowered.Clear();
                    foreach (int c in wireScratch) wirePowered.Add(c);
                    BroadcastWires();
                }
                else if ((wirePowered.Count > 0 || Array.IndexOf(leverOn, true) >= 0) && (wireBeat -= dt) <= 0f)
                    BroadcastWires();
            }
            int doors = 0;
            foreach (var s in w.Shifts)
                if (s.IsDoor)
                    doors++;
            bool fromHost = !IsHost && doorWant != null && doorWant.Length == doors;
            int di = 0;
            foreach (var s in w.Shifts)
            {
                if (!s.IsDoor)
                    continue;
                if (fromHost)
                {
                    float to = doorWant[di++], ease = dt / SwingTimeOf() * 1.5f;  // (a little quicker, to catch up)
                    s.DoorOpen = s.DoorOpen < to ? Math.Min(to, s.DoorOpen + ease) : Math.Max(to, s.DoorOpen - ease);
                    continue;
                }
                if (WirePowered(s.DoorChannel))
                    s.DoorHeld = HoldOpen;
                else
                    s.DoorHeld = Math.Max(0f, s.DoorHeld - dt);
                float want = s.DoorHeld > 0f ? 1f : 0f, step = dt / SwingTimeOf();
                float next = s.DoorOpen < want ? Math.Min(want, s.DoorOpen + step) : Math.Max(want, s.DoorOpen - step);
                if (next < s.DoorOpen && (DoorBlocked(s, next) || DoorBlocked(s, 0f)))
                {
                    s.DoorHeld = Math.Min(HoldOpen, 0.3f);  // (someone stands where it would swing or shut: it swings back open, as a lift door does)
                    next = Math.Min(1f, s.DoorOpen + step);
                }
                s.DoorOpen = next;
            }
            if (IsHost && (doorSendT -= dt) <= 0f && DoorsMoved(w, doors))
                BroadcastWires();
        }

        /// Host: do the doors' swings differ from the ones last sent?
        bool DoorsMoved(World w, int doors)
        {
            if (doors != doorSent.Length)
                return true;
            int i = 0;
            foreach (var s in w.Shifts)
                if (s.IsDoor && DoorByte(s.DoorOpen) != doorSent[i++])
                    return true;
            return false;
        }

        static byte DoorByte(float open) => (byte)Math.Max(0, Math.Min(255, (int)Math.Round(open * 255f)));

        /// The world's wired doors, in order, for steering (null: none).
        List<ShiftWall> SteerDoors()
        {
            var w = CurrentWorld;
            if (w == null || !ExpandingOn)
                return null;
            steerDoors.Clear();
            List<ShiftWall> list = null;
            foreach (var s in w.Shifts)
                if (s.IsDoor)
                    (list ?? (list = steerDoors)).Add(s);
            return list;
        }
        readonly List<ShiftWall> steerDoors = new List<ShiftWall>();

        /// Which doors steering takes as shut (bit i: door i): less than half open. A door swinging past half flips its plan.
        static long DoorMask(List<ShiftWall> doors)
        {
            long m = 0;
            if (doors != null)
                for (int i = 0; i < doors.Count && i < 64; i++)
                    if (doors[i].DoorOpen < 0.5f)
                        m |= 1L << i;
            return m;
        }

        static float SwingTimeOf() => Wiring.SwingTime;
        const float HoldOpen = Wiring.HoldOpen;

        /// Would the door, swung to `open`, close on a player or an enemy?
        bool DoorBlocked(ShiftWall s, float open)
        {
            ShiftingWalls.Corners(s.DoorPose(open), wireCorners);
            foreach (var p in Players.Values)
                if (!p.Downed && s.Near(p.Pos, p.Def.HitR) && ShiftingWalls.Inside(wireCorners, p.Pos, p.Def.HitR))
                    return true;
            foreach (var e in Enemies.Values)
                if (e.Hp > 0f && !e.Def.IsBoss && s.Near(e.Pos, e.Radius) && ShiftingWalls.Inside(wireCorners, e.Pos, e.Radius * 0.8f))
                    return true;
            return false;
        }

        void BroadcastWires()
        {
            wireBeat = 1f;
            var w = Proto.Begin(Msg.WireState);
            w.Write((ushort)wirePowered.Count);
            foreach (int c in wirePowered)
                w.Write(c);
            SyncLevers();
            w.Write((ushort)leverOn.Length);  // (then the levers, eight to a byte)
            for (int i = 0; i < leverOn.Length; i += 8)
            {
                int b = 0;
                for (int k = 0; k < 8 && i + k < leverOn.Length; k++)
                    if (leverOn[i + k]) b |= 1 << k;
                w.Write((byte)b);
            }
            var cw = CurrentWorld;  // (then the wired doors' swings, a byte each, 255 wide open)
            var sent = new List<byte>();
            if (cw != null && ExpandingOn)
                foreach (var s in cw.Shifts)
                    if (s.IsDoor)
                        sent.Add(DoorByte(s.DoorOpen));
            doorSent = sent.ToArray();
            doorSendT = DoorSendEvery;
            w.Write((ushort)doorSent.Length);
            w.Write(doorSent);
            session.Broadcast(Proto.End(w));
        }

        void ReadWireState(BinaryReader r)
        {
            int n = r.ReadUInt16();
            wireScratch.Clear();
            for (int i = 0; i < n; i++)
                wireScratch.Add(r.ReadInt32());
            int levers = r.ReadUInt16();
            SyncLevers();
            for (int i = 0; i < levers; i += 8)
            {
                int b = r.ReadByte();
                for (int k = 0; k < 8 && i + k < levers; k++)
                    if (!IsHost && i + k < leverOn.Length)
                    {
                        bool on = (b & (1 << k)) != 0;
                        if (on != leverOn[i + k])
                            Sounds.Add(Sfx.Pick);
                        leverOn[i + k] = on;
                    }
            }
            int doors = r.ReadUInt16();
            var want = new float[doors];
            for (int i = 0; i < doors; i++)
                want[i] = r.ReadByte() / 255f;
            if (IsHost)
                return;
            doorWant = want;
            wirePowered.Clear();
            foreach (int c in wireScratch)
                wirePowered.Add(c);
        }
    }
}
