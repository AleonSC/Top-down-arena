using System;

namespace Arena
{
    /// The riot Guard's "Move along" (Docs/GuardRework.md): it bats a Rioter at you. Every BatEvery s, with its target BatMin to BatMax px off in
    /// the clear and a Rioter within BatGrab, it plants its feet and hauls the Rioter in front of it over BatWind, its aim following you until
    /// BatLock s before the blow. The Rioter flies BatSpeed px/s down the lane it showed (BatLane): BatDamage and a BatKnock shove to the first
    /// player it meets (a shield stops it), and it lies stunned for BatDaze where it comes down, or against the wall it hits. One Guard bats
    /// at a time (BatGap), and never over a pit. A Sergeant takes hold of two, and bats the second straight after. Let go of if the Guard is hurt out of it (CounterHits.cs), stunned
    /// or killed. Not in the Warden's fight, where Guards beat the Rioters, nor in a Holding Cell.
    /// Stages of the Guard's own (GuardSwing.cs); the Rioter's flight is a launch's (Enemy.AirT, Launch.cs). Look: Game/GuardLook.cs.
    public partial class Enemy
    {
        public float BatCd = -1f;  // host: a Guard's time until it may bat again (-1: not set yet)
        public int BatBall;        // host: the Rioter a Guard is about to bat
        public int BatNext;        // host: a Sergeant's second one, held at its side till then
        public int BatBy;          // host: the Guard holding this Rioter
        public V2 BatWay;          // host: the way a batted Rioter flies (zero: it doesn't)
    }

    public partial class Game
    {
        public const float BatWind = 0.73f, BatLock = 0.33f, BatFlash = 0.18f, BatEvery = 6f, BatFirst = 1f, BatFirstMore = 3f, BatGap = 1f;
        public const float BatGrab = 70f, BatMin = 110f, BatMax = 228f, BatLane = 228f, BatHalfWide = 17f, BatHold = 30f, BatSpeed = 530f;
        public const float BatDamage = 12f, BatKnock = 50f, BatDaze = 1f;
        public const byte BatWinding = 7, BatThrough = 8;
        const float BatPull = 260f, BatSwingRound = 10f;  // how fast the Rioter is hauled in (px/s) and round (rad/s)

        float lastBat = -99f;  // host: when a Guard last began one

        /// A Guard about to bat a Rioter: how far through, 0 to 1 as it hits, or -1 when it isn't (drawing).
        public static float BatWindT(Enemy e) => e.Type == EnemyType.Guard && e.LarderStage == BatWinding ? 1f - MathX.Clamp01(e.LarderT / BatWind) : -1f;

        /// A Guard following through after batting one: 0 to 1, or -1 (drawing).
        public static float BatSwingT(Enemy e) => e.Type == EnemyType.Guard && e.LarderStage == BatThrough ? 1f - MathX.Clamp01(e.LarderT / BatFlash) : -1f;

        /// The lane has stopped following you.
        public static bool BatLocked(Enemy e) => e.LarderStage == BatWinding && e.LarderT <= BatLock;

        /// Host, from GuardBaton: true while it's batting (or has just begun to).
        bool GuardBat(Enemy e, V2 tpos, float dt)
        {
            if (e.BatCd < 0f)
                e.BatCd = BatFirst + BatFirstMore * IdRoll(e.Id, 23);
            if (e.LarderStage != BatWinding && e.LarderStage != BatThrough)
            {
                e.BatCd = Math.Max(0f, e.BatCd - dt);
                return e.LarderStage == LarderIdle && e.BatCd <= 0f && e.LarderCd <= 0f && StartBat(e, tpos);
            }
            e.LarderT -= dt;
            if (e.LarderStage == BatThrough)
            {
                if (e.LarderT > 0f)
                    return true;
                SetGuard(e, LarderIdle, 0f);
                int next = e.BatNext;
                e.BatNext = 0;
                if (next != 0 && Enemies.TryGetValue(next, out var second) && second.BatBy == e.Id && ClearBat(e, tpos))
                {
                    SetGuard(e, BatWinding, BatWind);
                    e.BatBall = next;
                    return true;
                }
                EndBat(e);
                return true;
            }
            if (!Enemies.TryGetValue(e.BatBall, out var ball) || ball.BatBy != e.Id || ball.Hp <= 0f)
            {
                EndBat(e);  // it got away, or died in its hands
                return true;
            }
            if (e.LarderT > 0f)
                return true;
            SetGuard(e, BatThrough, BatFlash);
            e.BatBall = 0;
            V2 f = V2.FromAngle(e.Facing);
            ball.BatBy = 0;
            ball.BatWay = f;
            ball.Facing = e.Facing;
            float air = (BatLane - BatHold) / BatSpeed + dt;  // (this tick is over)
            SetAir(ball, air, air);
            BroadcastFx(FxKind.Spark, ball.Pos, new Rgba(1f, 0.9f, 0.7f), 22f, 0.18f, Sfx.SwingHeavy);
            return true;
        }

        bool StartBat(Enemy e, V2 tpos)
        {
            if (hostClock - lastBat < BatGap && hostClock >= lastBat || TheWarden() != null || HoldingCells.Count > 0 && InCellZone(e.Pos) || !TakeBall(e, tpos))
                return false;
            lastBat = hostClock;
            e.BatCd = BatEvery;
            if (IsSergeant(e) && NearBall(e) is Enemy second)
            {
                e.BatNext = second.Id;
                Grab(e, second);
            }
            return true;
        }

        /// A clear throw at its target, in reach.
        bool ClearBat(Enemy e, V2 tpos) => !e.Pos.FartherThan(tpos, BatMax) && e.Pos.FartherThan(tpos, BatMin) && BottleClear(e.Pos, tpos) && GroundTo(e.Pos, tpos);

        /// The nearest Rioter it can reach, if there's a clear throw at its target: the wind-up begins.
        bool TakeBall(Enemy e, V2 tpos)
        {
            var ball = ClearBat(e, tpos) ? NearBall(e) : null;
            if (ball == null)
                return false;
            SetGuard(e, BatWinding, BatWind);
            e.BatBall = ball.Id;
            Grab(e, ball);
            return true;
        }

        Enemy NearBall(Enemy e)
        {
            Enemy best = null;
            foreach (var r in EnemiesOf(EnemyType.Rioter))
                if (r.Type == EnemyType.Rioter && StillIn(r) && CanBat(r) && !ThugHas(r) && r.Pos.CloserThan(e.Pos, BatGrab) && (best == null || r.Pos.DistanceSq(e.Pos) < best.Pos.DistanceSq(e.Pos))
                    && BottleClear(e.Pos, r.Pos))
                    best = r;
            return best;
        }

        static void Grab(Enemy e, Enemy ball)
        {
            ball.BatBy = e.Id;
            if (ball.Phase == 1)
                ball.Phase = 0;  // (it was about to throw a bottle: it keeps it)
        }

        /// No pit between the two (one behind you is fair: step aside at its edge and the Rioter goes in).
        bool GroundTo(V2 a, V2 b)
        {
            if (ActivePits.Length == 0)
                return true;
            int n = (int)(a.DistanceTo(b) / 10f) + 1;
            for (int i = 0; i <= n; i++)
                if (VoidAt(V2.Lerp(a, b, i / (float)n)) >= 0)
                    return false;
            return true;
        }

        static bool CanBat(Enemy r) => r.Hp > 0f && r.SpawnT <= 0f && !r.Dormant && !Airborne(r) && r.BatBy == 0 && !BatBroken(r) && r.DazeT <= 0f && !Heavy(r);

        /// Held by something stronger than a Guard: frozen, stunned, gripped, caged or possessed.
        static bool BatBroken(Enemy e) => e.FrozenT > 0f || e.GraspT > 0f || e.CageT > 0f || e.PsBy != 0;

        static void EndBat(Enemy e)
        {
            SetGuard(e, LarderIdle, 0f);
            e.BatBall = e.BatNext = 0;
            e.LarderCd = StringRest;
        }

        /// Host, each tick before it thinks: a Rioter in a Guard's hands or in the air from its stick. True: it does nothing else.
        bool TickBatted(Enemy e, float dt)
        {
            if (e.BatBy == 0 && e.BatWay.IsZero)
                return false;
            if (BatBroken(e))
            {
                e.BatBy = 0;
                e.BatWay = V2.Zero;
                return false;
            }
            if (e.BatBy != 0)
            {
                if (!Enemies.TryGetValue(e.BatBy, out var by) || by.Hp <= 0f || by.LarderStage != BatWinding && by.LarderStage != BatThrough || by.BatBall != e.Id && by.BatNext != e.Id)
                {
                    e.BatBy = 0;
                    return false;
                }
                if (BatBroken(by) || by.DazeT > 0f)
                {
                    EndBat(by);  // it lets go
                    e.BatBy = 0;
                    return false;
                }
                V2 off = e.Pos - by.Pos;
                float side = by.BatNext == e.Id ? MathX.Pi * 0.6f : 0f;  // (a Sergeant's second waits at its side)
                float far = off.Length, turn = MathX.WrapPi(by.Facing + side - off.Angle), most = BatSwingRound * dt, pull = BatPull * dt;
                float at = off.Angle + Math.Max(-most, Math.Min(most, turn));
                far += Math.Max(-pull, Math.Min(pull, BatHold - far));  // round it, not through it
                e.Pos = PushOutOfSolids(ClampToArena(by.Pos + V2.FromAngle(at) * far, e.Radius), e.Radius * 0.8f);
                e.Facing = by.Facing;
                return true;
            }
            if (!Airborne(e))
            {
                BatLands(e);
                return true;
            }
            V2 next = e.Pos + e.BatWay * (BatSpeed * dt), kept = ClampToArena(next, e.Radius);
            var d = ActiveLayout;
            bool wall = kept.FartherThan(next, 0.5f) || d != null && SegBlocked(d, e.Pos, next, e.Radius * 0.6f) || !TurretSees(e.Pos, next);
            if (wall)
            {
                BroadcastFx(FxKind.Spark, e.Pos + e.BatWay * e.Radius, new Rgba(1f, 0.85f, 0.6f), 22f, 0.2f, Sfx.None);
                BatLands(e);
                return true;
            }
            e.Pos = next;
            foreach (var p in Players.Values)
            {
                float touch = e.Radius + p.Def.HitR + 4f;
                DodgedStrike(p, e.Pos, touch);  // PerfectDodge.cs
                if (!Hittable(p) || p.SwallowT > 0f)
                    continue;
                bool shield = (p.ParryActive || p.BbBrace) && p.Pos.CloserThan(e.Pos, e.Radius + p.Def.BodyR + ParryReachOf(p)) && ParryContact(p, e, BatDamage);
                if (!shield && !p.Pos.CloserThan(e.Pos, touch))
                    continue;
                if (!shield)
                {
                    Damage(p, BatDamage, "Guard");
                    KnockPlayer(p, e.BatWay, BatKnock);
                    p.MeleeGraceT = Math.Max(p.MeleeGraceT, RiotKnockGrace);  // (no contact hit on top)
                    BroadcastFx(FxKind.Spark, p.Pos, new Rgba(1f, 0.85f, 0.6f), 26f, 0.22f, Sfx.None);
                }
                BatLands(e);
                break;
            }
            return true;
        }

        /// It comes down: stunned, and it can be batted again once it's up.
        void BatLands(Enemy e)
        {
            e.BatWay = V2.Zero;
            if (e.AirT > 0.12f)
                SetAir(e, 0.12f, 0.12f);  // (stopped short: it drops)
            Stun(e, BatDaze);
            BroadcastSound(Sfx.Hit);
        }
    }
}
