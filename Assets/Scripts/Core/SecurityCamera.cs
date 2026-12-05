using System;
using System.Collections.Generic;

namespace Arena
{
    /// The Security Camera (Docs/SecurityCamera.md, owner's design A, the Dome): a room hazard on a wall of a
    /// built room, placed by hand in the Cell Editor (CAMERA, `PlantSetCameras`, owner Dec 5; the old corner roll `PlantCamera`, about 1 in
    /// CamChance rooms from wave CamFromWave, is kept only for its tests). Its light sweeps the room; a player it touches is
    /// locked on (the light follows them) and CamLockTime in the light raises the alarm; stepping out drains the lock.
    /// The alarm calls CamAlarmCount of the faction's basic enemy through red rings near it (CamTelegraph of warning),
    /// then it rests CamCooldown before it sweeps again. Shot down (CamHits hits, whatever they hit for) it calls
    /// CamDownCount and leaves a smoking wreck (FxKind.CameraWreck). It never blocks bullets, doesn't count for the wave,
    /// and enemies ignore it.
    /// State: Phase (CamSweep, CamLock, CamAlarm, CamRest), PhaseT, Facing (where the light points: synced), Ang (the
    /// corner's middle direction), Strafe (the sweep's way, +1 or -1), T2 (the lock, 0-1), TargetId (who it follows).
    public partial class Game
    {
        public const byte CamSweep = 0, CamLock = 1, CamAlarm = 2, CamRest = 3;
        public const float CamReach = 320f, CamHalf = 0.3f, CamSweepHalf = 0.75f, CamSweepSpeed = 0.55f, CamFollow = 2.4f;
        public const float CamLockTime = 0.7f, CamDrain = 1f, CamTelegraph = 0.9f, CamCooldown = 3f, CamInset = 34f;
        public const int CamHits = 6, CamAlarmCount = 4, CamDownCount = 2, CamFromWave = 4, CamChance = 3;

        static void CameraBrains(Brain[] t)
        {
            t[(int)EnemyType.SecurityCamera] = new Brain { Move = new StillMove(), Special = new CodeSpecial((g, e, p, dt) => g.CameraSpecial(e, dt)) };
        }

        /// Host, as a piece is built (GridPieces.cs): about one room in CamChance from wave CamFromWave gets a camera in the
        /// inner corner farthest from the doors, looking into the room.
        internal Enemy PlantCamera(IList<ExpansionRoom> boxes, bool always = false)
        {
            if (!IsHost || !ExpandingOn || boxes.Count == 0 || !always && Wave < CamFromWave)
                return null;
            var roll = new DetRandom(expandSeed * 53 + boxes[0].X * 11 + boxes[0].Y * 17 + Wave);
            if (!always && roll.Int(CamChance) != 0)
                return null;
            var b = boxes[0];
            V2[] corners = { new V2(b.X, b.Y), new V2(b.X + b.W, b.Y), new V2(b.X, b.Y + b.H), new V2(b.X + b.W, b.Y + b.H) };
            V2 best = corners[0], into = V2.Zero;
            float bestD = -1f;
            foreach (var c in corners)
            {
                V2 inward = new V2(c.X == b.X ? 1f : -1f, c.Y == b.Y ? 1f : -1f);
                V2 at = c + inward * CamInset;
                float near = float.MaxValue;
                foreach (var d in ExpansionWorld.Doors)
                    near = Math.Min(near, d.Pos.DistanceTo(at));
                if (near > bestD) { bestD = near; best = at; into = inward; }
            }
            var e = SpawnEnemyAt(EnemyType.SecurityCamera, best, 0f, 0);
            e.MaxHp = e.Hp = CamHits;  // six hits, whatever the wave (no health scaling)
            e.Ang = into.Angle;
            e.Facing = e.Ang;
            e.Strafe = roll.Int(2) == 0 ? 1f : -1f;
            e.Phase = CamSweep;
            DoLog("a security camera watches a new room");
            return e;
        }

        /// Is p in the camera's light now?
        public static bool InCameraLight(Enemy e, V2 p, float pad = 0f) =>
            e.Phase != CamRest && p.CloserThan(e.Pos, CamReach + pad) && MathX.AngleWithin((p - e.Pos).Angle, e.Facing, CamHalf + pad / CamReach);

        /// Host, every tick (its brain's Special).
        void CameraSpecial(Enemy e, float dt)
        {
            e.PhaseT += dt;
            switch (e.Phase)
            {
                case CamSweep:
                case CamLock:
                {
                    Player seen = null;
                    foreach (var p in Players.Values)
                        if (Hittable(p) && InCameraLight(e, p.Pos, p.Def.HitR) && (seen == null || p.Id == e.TargetId))
                            seen = p;
                    if (seen != null)
                    {
                        if (e.Phase != CamLock)
                            Sounds.Add(Sfx.BossLaserWarn);  // it's spotted someone
                        e.Phase = CamLock;
                        e.TargetId = seen.Id;
                        float want = (seen.Pos - e.Pos).Angle;
                        e.Facing += Math.Max(-CamFollow * dt, Math.Min(CamFollow * dt, MathX.WrapPi(want - e.Facing)));
                        e.T2 = Math.Min(1f, e.T2 + dt / CamLockTime);
                        if (e.T2 >= 1f)
                            StartCameraAlarm(e);
                    }
                    else
                    {
                        e.T2 = Math.Max(0f, e.T2 - CamDrain * dt);  // out of the light: the lock drains
                        if (e.T2 <= 0f)
                            e.Phase = CamSweep;
                        if (e.Phase == CamSweep)
                        {
                            e.Facing += e.Strafe * CamSweepSpeed * dt;
                            float off = MathX.WrapPi(e.Facing - e.Ang);
                            if (Math.Abs(off) > SweepOf(e))
                            {
                                e.Facing = e.Ang + Math.Sign(off) * SweepOf(e);
                                e.Strafe = -e.Strafe;
                            }
                        }
                    }
                    break;
                }
                case CamAlarm:
                    if (e.PhaseT >= CamTelegraph)
                    {
                        CallBackup(e, CamAlarmCount);
                        e.Phase = CamRest;
                        e.PhaseT = 0f;
                    }
                    break;
                default:  // resting after an alarm
                    if (e.PhaseT >= CamCooldown)
                    {
                        e.Phase = CamSweep;
                        e.PhaseT = 0f;
                        e.T2 = 0f;
                    }
                    break;
            }
        }

        void StartCameraAlarm(Enemy e)
        {
            e.Phase = CamAlarm;
            e.PhaseT = 0f;
            for (int k = 0; k < CamAlarmCount; k++)
                BroadcastFx(FxKind.Ring, BackupSpot(e, k, CamAlarmCount), new Rgba(1f, 0.25f, 0.25f), 26f, CamTelegraph, k == 0 ? Sfx.BossSiren : Sfx.None);
        }

        /// Where the k-th of n called enemies comes in: a fan into the room in front of the camera.
        static V2 BackupSpot(Enemy e, int k, int n) => e.Pos + V2.FromAngle(e.Ang + (k - (n - 1) / 2f) * 0.42f) * (110f + 30f * (k % 2));

        /// The faction's basic enemy, n of them, at the backup spots.
        void CallBackup(Enemy e, int n)
        {
            var type = FactionFor(ApproachBossAt(Math.Max(1, Wave))).Members[0].Type;
            for (int k = 0; k < n; k++)
                SpawnEnemyAt(type, ClampToArena(BackupSpot(e, k, n), 16f), 0.6f, 0);
        }

        /// Host, from HurtEnemy: every hit is one of its CamHits; the last brings it down (CameraDown, at the kill sweep).
        /// No spawning here: HurtEnemy runs inside loops over Enemies (FoeQuery.cs), so the backup waits for the death.
        static float CameraHit(Enemy e) => 1f;

        /// Host, from EnemyDied: a camera shot down calls its last backup and leaves a smoking wreck.
        void CameraDown(Enemy e)
        {
            if (e.Type != EnemyType.SecurityCamera)
                return;
            CallBackup(e, CamDownCount);
            BroadcastFx(FxKind.CameraWreck, e.Pos, new Rgba(0.3f, 0.3f, 0.32f), 18f, CamWreckTime, Sfx.BossCrack);
        }

        public const float CamWreckTime = 600f;  // the wreck smokes on for the rest of the run, near enough

        /// Tests.
        public Enemy PlantCameraForTest(IList<ExpansionRoom> boxes) => PlantCamera(boxes, true);

        /// Host, as a piece or mystery room is built: the cameras its cells place by hand (Cell Editor CAMERA, `Wiring.Camera` rows,
        /// turned with the cell): each on the wall nearest its spot, looking straight out, sweeping its own width. The only cameras
        /// since Dec 5 (owner: placed only, no roll). Returns how many.
        internal int PlantSetCameras(IList<ExpansionRoom> boxes)
        {
            if (!IsHost || !ExpandingOn || boxes.Count == 0 || !Expanded.Exists(Expansion.IsGridCore))
                return 0;
            var plans = CellLayouts.Plans(Expanded);
            var world = ExpansionWorld;
            var roll = new DetRandom(expandSeed * 53 + boxes[0].X * 11 + boxes[0].Y * 17 + Wave);
            int n = 0;
            foreach (var b in boxes)
                if (CellLayouts.OnLattice(b))
                    foreach (var o in CellLayouts.CellOrigins(b))
                    {
                        CellLayouts.CellOf(o.X + 1, o.Y + 1, out int cx, out int cy);
                        if (!CellLayouts.TryPlan(plans, cx, cy, out var plan))
                            continue;
                        foreach (var row in CellLayouts.TurnedOf(plan).SetTraps ?? new int[0][])
                        {
                            if (row[0] != (int)TrapKind.Camera)
                                continue;
                            V2 at = CellLayouts.ToWorld(o, row[1], row[2]);
                            if (!RoomTraps.SnapToWall(at, world, out V2 pos, out V2 face))
                                continue;  // (no wall there: the Cell Editor flags it)
                            var e = SpawnEnemyAt(EnemyType.SecurityCamera, pos + face * CamOffWall, 0f, 0);
                            e.MaxHp = e.Hp = CamHits;
                            e.Ang = face.Angle;
                            e.Facing = e.Ang;
                            e.Strafe = roll.Int(2) == 0 ? 1f : -1f;
                            e.Phase = CamSweep;
                            e.CamSweepHalf = row.Length > 5 && row[5] > 0 ? row[5] * (float)Math.PI / 180f : 0f;
                            n++;
                        }
                    }
            if (n > 0)
                DoLog(n + " placed security camera(s) watch a new room");
            return n;
        }

        /// How far a placed camera stands out from the wall's face, past the turret's spot (`RoomTraps.WallOut`).
        public const float CamOffWall = 6f;

        /// A camera's sweep either side of straight out: its own (a placed one's), else the default.
        static float SweepOf(Enemy e) => e.CamSweepHalf > 0f ? e.CamSweepHalf : CamSweepHalf;
    }

    public partial class Enemy
    {
        /// Host: a placed Security Camera's sweep either side of straight out, radians (0: the default, `Game.CamSweepHalf`).
        public float CamSweepHalf;
    }
}
