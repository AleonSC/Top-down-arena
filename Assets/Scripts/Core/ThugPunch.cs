using System;

namespace Arena
{
    /// The Warden's Thug's charged punch: with its target within PunchTrigger of its front it plants its feet and draws a
    /// fist back for PunchWind (its facing locked, a narrow wedge filling on the floor ahead of it), then jabs: PunchDamage
    /// to every player in the wedge (PunchHalf either side, out to PunchReach), PunchFlash of follow-through, then
    /// PunchEvery before the next. Step sideways out of the wedge to dodge it. It reuses the Butcher's state
    /// (Enemy.LarderStage / LarderT / LarderCd, replicated by SyncLarder; planted and face-locked by LarderPlanted).
    ///
    /// Its charge, the Bull Rush (Docs/ThugRework.md): with its target between ChargeMin and ChargeTrigger away it plants and braces
    /// (ThugAiming, armoured: ChargeArmor of a hit), a ghost line ChargeLen long growing out ahead of it and swinging after you
    /// (ChargeTurn rad/s); ChargeLock s before it goes the line stops on where you were (ThugLocked), then it rushes along it
    /// (ThugRushStage, ThugChargeSpeed px/s): ChargeDamage and a ChargeKnock shove to anyone it meets, its own prisoners bowled
    /// over (ThugBowl). Move as the line locks to dodge it.
    ///   missed   it turns and goes once more, after ChargeAgainAim + ChargeLock s
    ///   a wall   it is dazed (ThugCrashed, CrashDaze s) and takes CrashMult of a hit, and its plates are gone for good (Enemy.ThugBare)
    /// Then ChargeEvery s before the next, with a speed boost (ChargeRush) fading over them.
    /// Its throw is in ThugToss.cs; how it speeds up and toughens as it's hurt in BruteEnrage.cs.
    /// Look: Game/ThugLook.cs (the fist, the braced armour), its floor tells in Game/PrisonLook.cs (DrawThugFloor).
    public partial class Enemy
    {
        public float ChargeCd;   // host: a Thug's charge cooldown (its speed boost fades with it)
        public V2 ChargeLast;    // host: where a rushing Thug was last tick (a wall stops it)
        public bool ChargeHit;   // host: this charge has met a player
        public bool ChargeAgain; // host: it's on the second of its two rushes
        public bool ThugBare;    // replicated: a Thug whose plates broke on a wall: no armour on its later charges
    }

    public partial class Game
    {
        public const float PunchTrigger = 34f, PunchReach = 64f, PunchHalf = 0.42f, PunchWind = 0.6f, PunchFlash = 0.14f, PunchEvery = 1.4f, PunchDamage = 18f;
        public const float ChargeTrigger = 260f, ChargeMin = 90f, ChargeAim = 0.5f, ChargeLock = 0.3f, ChargeTurn = 6f;
        public const float ChargeLen = 400f, ThugChargeSpeed = 640f, ChargeDamage = 28f, ChargeKnock = 240f, ChargeArmor = 0.5f;
        public const float ChargeEvery = 15f, ChargeRush = 0.6f;
        public const float ChargeAgainAim = 0.45f, ChargeAgainTurn = 9f, ChargeAgainRange = 420f, CrashDaze = 2.5f, CrashMult = 1.5f;
        public const float BowlKnock = 130f, BowlAir = 0.6f, BowlStun = 1.6f;
        public const byte ThugAiming = 3, ThugLocked = 4, ThugRushStage = 5, ThugCrashed = 6;  // LarderStage values past the punch's (1 winding, 2 jab); 7 on: ThugToss.cs

        sealed class ThugPunchSpecial : SpecialPart
        {
            public override void Tick(Game g, Enemy e, V2 tpos, float dt) => g.ThugPunch(e, tpos, dt);
        }

        /// A Thug drawing its fist back: how far, 0 to 1, or 0 when it isn't (drawing).
        public static float PunchWindT(Enemy e) => e.Type == EnemyType.Thug && e.LarderStage == LarderWinding ? 1f - MathX.Clamp01(e.LarderT / PunchWind) : 0f;

        /// A Thug mid-punch: how far through it, 0 to 1, or -1 when it isn't punching (drawing).
        public static float PunchJabT(Enemy e) => e.Type == EnemyType.Thug && e.LarderStage == LarderActing ? 1f - MathX.Clamp01(e.LarderT / PunchFlash) : -1f;

        /// A Thug planted for its charge or rushing.
        public static bool ThugBracing(Enemy e) => e.Type == EnemyType.Thug && e.LarderStage >= ThugAiming && e.LarderStage <= ThugRushStage;

        /// Braced or rushing with its plates on: it takes ChargeArmor of a hit.
        public static bool ThugArmored(Enemy e) => ThugBracing(e) && !e.ThugBare;

        /// Dazed against the wall it ran into: it takes CrashMult of a hit.
        public static bool ThugCrashedOut(Enemy e) => e.Type == EnemyType.Thug && e.LarderStage == ThugCrashed;

        /// What a hit on a Thug is multiplied by: its plates, its daze, and how hurt it already is (ThugTough, BruteEnrage.cs).
        static float ThugHitMult(Enemy e) => e.Type != EnemyType.Thug ? 1f : (ThugArmored(e) ? ChargeArmor : ThugCrashedOut(e) ? CrashMult : 1f) / ThugTough(e);

        /// A Thug mid-charge (it moves itself along its Facing: EnemyAI.MoveEnemy).
        public static bool ThugRushing(Enemy e) => e.Type == EnemyType.Thug && e.LarderStage == ThugRushStage;

        /// A Thug's charge build-up, 0 to 1 over aiming and locking (drawing), or 0 when it isn't.
        public static float ChargeBuildT(Enemy e) => e.Type == EnemyType.Thug && (e.LarderStage == ThugAiming || e.LarderStage == ThugLocked)
            ? (e.LarderStage == ThugLocked ? 1f : MathX.Clamp01(1f - (e.LarderT - ChargeLock) / ChargeAim)) : 0f;

        /// Host: its speed after a charge, ChargeRush faster at first, fading out over the cooldown.
        public static float ThugRushMult(Enemy e) => e.Type == EnemyType.Thug && e.ChargeCd > 0f ? 1f + ChargeRush * MathX.Clamp01(e.ChargeCd / ChargeEvery) : 1f;

        /// Host, in Special: starts, lands and ends a Thug's punches and charges.
        void ThugPunch(Enemy e, V2 tpos, float dt)
        {
            e.LarderCd -= dt;
            e.ChargeCd -= dt;
            e.TossCd -= dt;
            byte st = e.LarderStage;
            if (st == ThugCrashed || st == ThugFumbled)
            {
                if ((e.LarderT -= dt) <= 0f)
                    e.LarderStage = LarderIdle;
                return;
            }
            if (st >= ThugHefting)
            {
                ThugToss(e, tpos, dt);  // ThugToss.cs
                return;
            }
            if (st >= ThugAiming)
            {
                ThugCharge(e, tpos, dt);
                return;
            }
            if (st == LarderIdle && ThugGrab(e, tpos))
                return;  // a Rioter near it: it throws him (ThugToss.cs)
            if (st == LarderIdle && e.ChargeCd <= 0f && e.SpawnT <= 0f && !e.Pos.FartherThan(tpos, ChargeTrigger) && e.Pos.FartherThan(tpos, ChargeMin))
            {
                e.Facing = (tpos - e.Pos).Angle;
                e.LarderStage = ThugAiming;
                e.LarderT = ChargeAim + ChargeLock;
                e.ChargeHit = e.ChargeAgain = false;
                BroadcastFx(FxKind.Ring, e.Pos, new Rgba(0.75f, 0.8f, 0.9f), 46f, 0.3f, Sfx.BossCharge);  // braces: the armour goes on
                return;
            }
            if (st == LarderIdle)
            {
                if (e.LarderCd > 0f || e.SpawnT > 0f || e.Pos.FartherThan(tpos, PunchTrigger + e.Radius))
                    return;
                e.Facing = (tpos - e.Pos).Angle;  // squares up to you, then holds it (LarderFaceLocked)
                e.LarderStage = LarderWinding;
                e.LarderT = PunchWind;
                return;
            }
            e.LarderT -= dt;
            if (e.LarderT > 0f)
                return;
            if (st == LarderWinding)
            {
                e.LarderStage = LarderActing;
                e.LarderT = PunchFlash;
                foreach (var p in Players.Values)
                    if (Hittable(p) && p.SwallowT <= 0f && InCone(e.Pos, e.Facing, PunchHalf, PunchReach, p.Pos, p.Def.HitR))
                        Damage(p, PunchDamage, "Thug");
                DodgedCone(e.Pos, e.Facing, PunchHalf, PunchReach);  // PerfectDodge.cs
                BroadcastFx(FxKind.Spark, e.Pos + V2.FromAngle(e.Facing) * (e.Radius + 22f), new Rgba(1f, 0.85f, 0.6f), 20f, 0.16f, Sfx.SwingHeavy);
                return;
            }
            e.LarderStage = LarderIdle;
            e.LarderCd = PunchEvery;
        }

        /// Host: a charge under way: the line follows you, locks, then the rush.
        void ThugCharge(Enemy e, V2 tpos, float dt)
        {
            e.LarderT -= dt;
            if (e.LarderStage == ThugAiming)
            {
                float diff = MathX.WrapPi((tpos - e.Pos).Angle - e.Facing);
                float turn = (e.ChargeAgain ? ChargeAgainTurn : ChargeTurn) * dt;
                e.Facing += Math.Max(-turn, Math.Min(turn, diff));  // the ghost line swings after you
                if (e.LarderT <= ChargeLock)
                {
                    e.LarderStage = ThugLocked;  // stops on where you are now
                    BroadcastSound(Sfx.SwingHeavy);
                }
                return;
            }
            if (e.LarderStage == ThugLocked)
            {
                if (e.LarderT > 0f)
                    return;
                e.LarderStage = ThugRushStage;
                e.LarderT = ChargeLen / ThugChargeSpeed;
                e.ChargeLast = e.Pos;
                BroadcastSound(Sfx.BossWhoosh);
                return;
            }
            ThugBash(e);
            bool stopped = e.LarderT < ChargeLen / ThugChargeSpeed - 0.08f && e.Pos.CloserThan(e.ChargeLast, ThugChargeSpeed * dt * 0.3f);
            e.ChargeLast = e.Pos;
            if (!stopped && e.LarderT > 0f)
                return;
            bool wall = stopped && WallAhead(e);
            if (!wall && !e.ChargeHit && !e.ChargeAgain && !e.Pos.FartherThan(tpos, ChargeAgainRange))
            {
                e.ChargeAgain = true;  // missed: it turns and goes again
                e.LarderStage = ThugAiming;
                e.LarderT = ChargeAgainAim + ChargeLock;
                BroadcastSound(Sfx.BossCharge);
                return;
            }
            e.LarderStage = LarderIdle;
            e.LarderCd = 0.5f;  // a moment before it can punch
            e.TossCd = Math.Max(e.TossCd, 1f);
            e.ChargeCd = ChargeEvery;
            if (!wall)
                return;
            e.LarderStage = ThugCrashed;
            e.LarderT = CrashDaze;
            e.StunT = Math.Max(e.StunT, CrashDaze);  // (the stars over its head; the stage holds it where it is)
            BroadcastFx(FxKind.ThugSlam, e.Pos + V2.FromAngle(e.Facing) * e.Radius, new V2(e.ThugBare ? SlamWall : SlamWallPlates, e.Facing + MathX.Pi), Rgba.White, SlamWallR, e.ThugBare ? SlamFx : SlamPlatesFx, Sfx.BossSlam);
            e.ThugBare = true;
        }

        /// Is it a wall (or the arena's edge, or a crate) right ahead of it, and not only a pit's lip or a slow?
        bool WallAhead(Enemy e)
        {
            V2 ahead = e.Pos + V2.FromAngle(e.Facing) * 10f, at = ClampToArena(ahead, e.Radius);
            if (Props.Count > 0 || LayoutOn)
                at = PushOutOfProps(at, e.Radius * 0.8f);
            return at.FartherThan(ahead, 3f);
        }

        /// The rush through its own: a Rioter or a Shiv in its way goes flying aside, unhurt but stunned.
        void ThugBowl(Enemy e, V2 fwd)
        {
            foreach (var o in Enemies.Values)
            {
                if (o.Type != EnemyType.Rioter && o.Type != EnemyType.Shiv || !Targetable(o) || StaysDown(o) || Airborne(o) || o.Pos.FartherThan(e.Pos, e.Radius + o.Radius + 8f))
                    continue;
                V2 to = o.Pos - e.Pos, side = fwd.Orthogonal();
                if (to.Dot(fwd) < 0f)
                    continue;
                if (to.Dot(side) < 0f)
                    side = -side;
                SetAir(o, BowlAir, BowlAir);
                KnockEnemy(o, (side + fwd * 0.6f).Normalized() * BowlKnock);
                Stun(o, BowlStun);
                BroadcastFx(FxKind.Spark, o.Pos, new Rgba(1f, 0.85f, 0.6f), 24f, 0.22f, Sfx.SwingHeavy);
            }
        }

        /// The rush: anyone in front of it is hit and shoved on along its line (once per grace period).
        void ThugBash(Enemy e)
        {
            V2 fwd = V2.FromAngle(e.Facing);
            ThugBowl(e, fwd);
            foreach (var p in Players.Values)
            {
                DodgedStrike(p, e.Pos, e.Radius + p.Def.BodyR + 12f);  // PerfectDodge.cs
                if (!Hittable(p) || p.SwallowT > 0f || p.BashGraceT > 0f)
                    continue;
                V2 to = p.Pos - e.Pos;
                if (to.Length > e.Radius + p.Def.BodyR + 12f || to.Normalized().Dot(fwd) < 0.2f)
                    continue;
                e.ChargeHit = true;
                p.BashGraceT = RiotKnockGrace;
                p.MeleeGraceT = Math.Max(p.MeleeGraceT, RiotKnockGrace);  // (no contact hit on top)
                if ((p.ParryActive || p.BbBrace) && ParryContact(p, e, ChargeDamage))
                    continue;
                Damage(p, ChargeDamage, HitBy(e.Def, "charge"));
                KnockPlayer(p, (fwd + to.Normalized()).Normalized(), ChargeKnock);
                BroadcastFx(FxKind.Spark, p.Pos, new Rgba(1f, 0.85f, 0.6f), 28f, 0.25f, Sfx.SwingHeavy);
            }
        }
    }
}
