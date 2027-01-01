using System;

namespace Arena
{
    public partial class Enemy
    {
        public float TossCd;     // host: a Thug's, until it may throw again
        public int ThugHeld;     // replicated: the Rioter a Thug has called over, holds or has just thrown (0 none)
        public V2 ThugSpot;      // replicated: where he'll come down
        public float HoldHp;     // host: a Thug's health as it began to (ThugDropShare)
        public float LiftZ;      // every game: how high a Thug holds this one, px (0: it doesn't)
        public int LiftTick;     //   and the last tick it did
        public int TossBy;       // host: the Thug that threw this one, while he's in the air
        public V2 TossFrom;      // host: where he was as he was called over, then as he was thrown
    }

    /// The Thug's Rioter Toss (Docs/ThugRework.md): with a Rioter within TossGrab of it and you TossMin to TossMax away it calls him over
    /// (he runs to it), lifts him over its head (ThugHefting, HeftTime), holds him there (ThugAloft, AloftTime), then throws him (ThugTossing):
    /// a ring on the floor follows you from the lift on and stops as its arms go back (TossWind); TossFlight s after he leaves its hands he
    /// comes down on it: TossDamage to everyone within TossR. He's unhurt, and up again after TossDown s.
    ///   dropped  ThugDropShare of its health lost while it has him, a counter hit (CounterHits.cs), or anything that stuns, dazes or lifts it,
    ///            and it drops him on the spot: both dazed for FumbleDaze (ThugFumbled)
    ///   held     nothing hits him in its hands (HeldUp): the shots are for the Thug. In the air he can be shot
    ///   killed   a Thug that dies lets him fall, and one thrown by a dead Thug hurts nobody
    /// It shares the punch's state (LarderStage / LarderT) and, with who and where, is sent by SyncThug. Every game works out how high he is held
    /// from that (HoldUp); in the air it's a launch like any other (AirT, Launch.cs).
    public partial class Game
    {
        public const float TossGrab = 130f, TossMin = 90f, TossMax = 340f, TossEvery = 5f, TossR = 58f, TossDamage = 20f, TossDown = 0.9f;
        public const float HeftTime = 0.85f, AloftTime = 0.3f, TossWind = 0.45f, TossFlight = 0.58f, TossRest = 0.12f, TossHigh = 52f, HeftGrab = 0.5f;
        public const float ThugDropShare = 0.1f, FumbleDaze = 2f, CallSpeed = 260f, SlamFx = 1.7f, SlamPlatesFx = 3f, SlamWallR = 52f, SlamDropR = 30f;
        public const byte ThugHefting = 7, ThugAloft = 8, ThugTossing = 9, ThugFumbled = 10;  // LarderStage values
        public const int SlamLand = 0, SlamDrop = 1, SlamWall = 2, SlamWallPlates = 3;        // FxKind.ThugSlam's Pos2.X

        /// A Rioter over a Thug's head: it's the Thug the shots hit. Or in a Hemomancer's leech: nothing does (SwallowWhole.cs).
        public static bool HeldUp(Enemy e) => e.LiftZ > 0f || e.GulpBy != 0;

        /// Has it a Rioter coming, in hand, or on his way out of it?
        public static bool ThugHolding(Enemy e) => e.Type == EnemyType.Thug && (e.LarderStage == ThugHefting || e.LarderStage == ThugAloft || e.LarderStage == ThugTossing && e.LarderT > TossFlight + TossRest);

        /// Dazed after dropping one or running into a wall: its touch doesn't hurt.
        static bool ThugOut(Enemy e) => e.Type == EnemyType.Thug && (e.LarderStage == ThugCrashed || e.LarderStage == ThugFumbled);

        /// How far through lifting him it is, 0 to 1 (below 0: he's still on his way to it).
        public static float HeftT(Enemy e) => 1f - e.LarderT / HeftTime;

        /// How far through the throw, 0 to 1 (its arms go back, he's gone at TossWind, they follow through).
        public static float TossT(Enemy e) => 1f - e.LarderT / (TossWind + TossFlight + TossRest);

        /// The ring he'll come down on: how far through its warning, 0 to 1, or -1 for none. `locked`: it has stopped following you.
        public float TossRingT(Enemy e, out bool locked)
        {
            const float All = HeftTime * (1f - HeftGrab) + AloftTime + TossWind + TossFlight;
            locked = e.LarderStage == ThugTossing;
            float left = e.LarderStage == ThugHefting && HeftT(e) >= HeftGrab ? e.LarderT + AloftTime + TossWind + TossFlight
                : e.LarderStage == ThugAloft ? e.LarderT + TossWind + TossFlight
                : locked ? e.LarderT - TossRest : -1f;
            return e.Type != EnemyType.Thug || left <= 0f || !Enemies.ContainsKey(e.ThugHeld) ? -1f : MathX.Clamp01(1f - left / All);
        }

        /// The Rioter it has, alive, or null.
        Enemy ThugHeldOne(Enemy e)
        {
            Enemy r;
            return e.ThugHeld != 0 && Enemies.TryGetValue(e.ThugHeld, out r) && r.Hp > 0f ? r : null;
        }

        /// Host, an idle Thug: calls the nearest free Rioter over, if there's one to throw and somebody to throw him at.
        bool ThugGrab(Enemy e, V2 tpos)
        {
            if (e.TossCd > 0f || e.SpawnT > 0f || e.Pos.FartherThan(tpos, TossMax) || e.Pos.CloserThan(tpos, TossMin))
                return false;
            Enemy best = null;
            foreach (var r in Enemies.Values)
                if (r.Type == EnemyType.Rioter && r.Variant == EnemyVariant.None && r.Phase != 1 && Free(r) && !r.Pos.FartherThan(e.Pos, TossGrab)
                    && (best == null || r.Pos.DistanceSq(e.Pos) < best.Pos.DistanceSq(e.Pos)) && !(LayoutOn && SegBlocked(ActiveLayout, e.Pos, r.Pos, 4f)) && FloorBetween(r.Pos, e.Pos))
                    best = r;
            if (best == null)
            {
                e.TossCd = 0.25f;  // (looks again in a moment)
                return false;
            }
            e.ThugHeld = best.Id;
            e.HoldHp = e.Hp;
            e.ThugSpot = TossSpot(e, tpos);
            e.TossCd = TossEvery;
            e.Facing = (best.Pos - e.Pos).Angle;
            e.LarderStage = ThugHefting;
            best.TossFrom = best.Pos;
            e.LarderT = HeftTime * (1f - HeftGrab) + CallTime(e, best);
            BroadcastSound(Sfx.BossCharge);
            return true;
        }

        /// Is there floor all the way from him to it?
        bool FloorBetween(V2 a, V2 b)
        {
            for (int k = 1; ActivePits.Length > 0 && k < 5; k++)
                if (VoidAt(V2.Lerp(a, b, k * 0.2f)) >= 0)
                    return false;
            return true;
        }

        const float HandsOut = 24f;  // px ahead of its middle: where it picks him up

        /// A Rioter it can take: on his feet, awake, and in nobody else's hands.
        bool Free(Enemy r)
        {
            if (!Targetable(r) || r.Dormant || Airborne(r) || r.FrozenT > 0f || r.DazeT > 0f || r.GraspT > 0f || r.CageT > 0f || r.TossBy != 0 || r.KnockLeft.Length > 1f)
                return false;
            return r.BatBy == 0 && r.BatWay.IsZero && !ThugHas(r);  // (a Guard's to bat: GuardBat.cs)
        }

        /// Is a Thug calling him over, holding him or throwing him?
        bool ThugHas(Enemy r)
        {
            foreach (var o in Enemies.Values)
                if (o.ThugHeld == r.Id && o.Type == EnemyType.Thug && o.LarderStage >= ThugHefting && o.LarderStage <= ThugTossing)
                    return true;
            return false;
        }

        /// How long he takes to run to its hands.
        static float CallTime(Enemy e, Enemy r) => Math.Max(HeftTime * HeftGrab, (r.TossFrom.DistanceTo(e.Pos) - HandsOut) / CallSpeed);

        /// Where he'd come down for you at `at`.
        V2 TossSpot(Enemy e, V2 at) => ClampToArena(e.Pos + (at - e.Pos).LimitLength(TossMax + 40f), 14f);

        /// Host, in Special: its lift, its hold and its throw. (Where he is meanwhile: HoldUp.)
        void ThugToss(Enemy e, V2 tpos, float dt)
        {
            float was = e.LarderT;
            e.LarderT -= dt;
            if (e.LarderStage != ThugTossing)
            {
                e.ThugSpot = TossSpot(e, tpos);
                if (HeftT(e) >= HeftGrab || e.LarderStage == ThugAloft)
                    e.Facing += MathX.WrapPi((tpos - e.Pos).Angle - e.Facing) * Math.Min(1f, dt * 9f);  // turns to you with him
                if (e.LarderT > 0f)
                    return;
                e.LarderT = e.LarderStage == ThugHefting ? AloftTime : TossWind + TossFlight + TossRest;
                e.LarderStage++;
                if (e.LarderStage == ThugTossing)
                    BroadcastSound(Sfx.SwingHeavy);  // its arms go back: the ring stays where it is
                return;
            }
            var r = ThugHeldOne(e);
            if (was > TossFlight + TossRest && !ThugHolding(e) && r != null)
            {
                SetAir(r, TossFlight, TossFlight);
                r.AirRestT = 0f;
                r.TossBy = e.Id;
                r.TossFrom = r.Pos;
                BroadcastSound(Sfx.BossWhoosh);
            }
            if (e.LarderT <= 0f)
                ThugDone(e);
        }

        /// Host: it has nobody any more.
        static void ThugDone(Enemy e)
        {
            e.LarderStage = LarderIdle;
            e.ThugHeld = 0;
            e.LarderCd = 0.3f;
            e.ChargeCd = Math.Max(e.ChargeCd, 0.8f);  // (a moment before the next thing)
        }

        /// Host: it lets go of him. Lifted, he falls at its feet, and both are dazed.
        void ThugDrop(Enemy e)
        {
            var r = ThugHeldOne(e);
            ThugDone(e);
            e.TossCd = TossEvery;
            if (r == null || !HeldUp(r))
                return;
            LetFall(r);
            KnockEnemy(r, V2.FromAngle(e.Facing + 0.7f) * 40f);
            Stun(r, FumbleDaze);
            e.LarderStage = ThugFumbled;
            e.LarderT = FumbleDaze;
            e.StunT = Math.Max(e.StunT, FumbleDaze);  // (the stars; the stage holds it where it is)
            BroadcastFx(FxKind.ThugSlam, r.Pos + V2.FromAngle(e.Facing + 0.7f) * 20f, new V2(SlamDrop, e.Facing), Rgba.White, SlamDropR, SlamFx, Sfx.SwingHeavy);
        }

        static void LetFall(Enemy r)
        {
            SetAir(r, 0.25f, 0.25f);
            r.AirRestT = 0f;
        }

        /// Every game, each tick, for a Thug: how high the one it has is held; on the host, where he is, and whether it still has him.
        void HoldUp(Enemy e)
        {
            if (!ThugHolding(e))
                return;
            var r = ThugHeldOne(e);
            float h = HeftT(e), up = e.LarderStage == ThugHefting ? MathX.Clamp01((h - HeftGrab) / (1f - HeftGrab)) : 1f;
            bool lifted = e.LarderStage != ThugHefting || h >= HeftGrab;
            up = up * up * (3f - 2f * up);
            if (IsHost && (r == null || r.AirT > 0f || r.PsBy != 0))
            {
                ThugDone(e);  // shot on his way, or somebody else has him
                return;
            }
            if (r == null)
                return;
            if (IsHost && (e.HoldHp - e.Hp >= e.MaxHp * ThugDropShare || e.FrozenT > 0f || e.StunT > 0f || e.DazeT > 0f || e.GraspT > 0f || e.CageT > 0f || e.PsBy != 0 || Airborne(e)))
            {
                ThugDrop(e);
                return;
            }
            if (lifted)
            {
                float z = Math.Max(0.5f, TossHigh * up);
                r.LiftZ = IsHost ? z : r.LiftZ + (z - r.LiftZ) * 0.4f;  // (a guest hears of it a few ticks at a time)
                r.LiftTick = tick;
            }
            if (!IsHost)
                return;
            V2 fwd = V2.FromAngle(e.Facing);
            r.KnockLeft = V2.Zero;
            r.KnockSpeed = 0f;
            r.FireT = Math.Max(r.FireT, 0.6f);
            if (!lifted)
            {   // running to it
                float left = e.LarderT - HeftTime * (1f - HeftGrab);
                r.Pos = V2.Lerp(r.TossFrom, e.Pos + fwd * HandsOut, MathX.Clamp01(1f - left / CallTime(e, r)));
                r.Facing = (e.Pos - r.Pos).Angle;
                return;
            }
            float back = e.LarderStage == ThugTossing ? MathX.Clamp01((TossWind + TossFlight + TossRest - e.LarderT) / TossWind) : 0f;  // over its head, back behind it, then out ahead
            float along = MathX.Lerp(HandsOut, 1f, up) + (back < 0.67f ? -13f * back / 0.67f : MathX.Lerp(-13f, 25f, (back - 0.67f) / 0.33f));
            r.Pos = e.Pos + fwd * along;
            r.Facing = e.Facing;
            Stun(r, 0.2f);
        }

        /// Every game, each tick, after HoldUp: one that was held a moment ago and isn't any more falls; the host flies one that was thrown.
        void TickTossed(Enemy e)
        {
            if (e.LiftZ > 0f && e.LiftTick != tick)
            {
                if (IsHost && e.AirT <= 0f)
                {
                    LetFall(e);
                    Stun(e, TossDown);
                }
                e.LiftZ = 0f;
            }
            if (e.TossBy == 0)
                return;
            Enemy by;
            if (!Enemies.TryGetValue(e.TossBy, out by) || by.Hp <= 0f || by.ThugHeld != e.Id)
                by = null;
            if (by == null)
            {
                e.TossBy = 0;  // its Thug died: he comes down where he is, on nobody
                return;
            }
            V2 spot = by.ThugSpot;
            float u = e.AirMax > 0f ? MathX.Clamp01(1f - e.AirT / e.AirMax) : 1f;
            e.Pos = ClampToArena(V2.Lerp(e.TossFrom, spot, u), e.Radius);
            e.KnockLeft = V2.Zero;
            e.KnockSpeed = 0f;
            Stun(e, 0.1f);
            if (e.AirT > 0f)
                return;
            e.TossBy = 0;
            if (LayoutOn)
                e.Pos = PushOutOfSolids(e.Pos, e.Radius * 0.8f);
            Stun(e, TossDown);
            foreach (var p in Players.Values)
            {
                DodgedStrike(p, spot, TossR);  // PerfectDodge.cs
                if (Hittable(p) && p.SwallowT <= 0f && p.Pos.CloserThan(spot, TossR))
                    Damage(p, TossDamage, HitBy(by.Def, "throw"));
            }
            BroadcastFx(FxKind.ThugSlam, spot, new V2(SlamLand, 0f), Rgba.White, TossR, SlamFx, Sfx.BossSlam);
        }

        /// A bot's danger at `p`, `t` s from now: under a Rioter about to land, or in a charge's way (AddEnemyDanger, BotBrain.cs).
        float ThugBotDanger(Enemy e, V2 p, float t, float hitR)
        {
            bool locked;
            if (TossRingT(e, out locked) >= 0f)
                return locked && e.LarderT - TossRest < t + 0.25f && p.CloserThan(e.ThugSpot, TossR + hitR + 8f) ? 3f : 0f;
            return (e.LarderStage == ThugLocked || e.LarderStage == ThugRushStage)
                && p.DistanceToSegment(e.Pos, e.Pos + V2.FromAngle(e.Facing) * ChargeLen) < e.Radius + hitR + 14f ? 3f : 0f;
        }

        /// The Thug's part of its snapshot: its stage, whether its plates are gone, who it has and where he'll land.
        void SyncThug(NetSync s, Enemy e)
        {
            SyncLarder(s, e);
            s.Bool(ref e.ThugBare);
            if (e.LarderStage >= ThugHefting && e.LarderStage <= ThugTossing)
            {
                s.Int(ref e.ThugHeld);
                s.Vec(ref e.ThugSpot);
            }
            else if (s.Reading)
                e.ThugHeld = 0;
        }
    }
}
