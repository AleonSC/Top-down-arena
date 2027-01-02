using System;

namespace Arena
{
    /// The riot Guard's nightstick, a string of three (Docs/GuardRework.md: "One, two, down"). With its target within BatonTrigger it swings
    /// forehand (BatonWind) then backhand (BatonBackWind), each BatonDamage across BatonHalf either side of where it faces out to BatonReach,
    /// then brings the stick down in both hands: SmashWind, following you until SmashLock s before it lands, SmashDamage in a narrow wedge
    /// (SmashHalf, SmashReach). The stick is stuck in the floor for StuckTime: it can't move, turn or hurt you by touch. Then StringRest.
    /// The string runs to its end once begun, unless its target gets BreakOff away. A shield facing it stops each blow; one that stops the
    /// smash leaves it reeling (SmashReel). A Sergeant's smash runs on down the floor out to CrackReach, CrackDelay later (SmashCrackDamage).
    /// It comes no nearer than GuardStand, and walks slowly while it draws back (GuardPace). Its other attack, batting Rioters: GuardBat.cs.
    /// It reuses the Butcher's state (Enemy.LarderStage / LarderT / LarderCd, replicated by SyncLarder) with its own stages. Look: Game/GuardLook.cs.
    public partial class Game
    {
        public const float BatonTrigger = 46f, BatonReach = 80f, BatonHalf = MathX.Pi / 3f, BatonWind = 0.36f, BatonBackWind = 0.28f, BatonFlash = 0.12f, BatonDamage = 8f;
        public const float SmashWind = 0.6f, SmashLock = 0.25f, SmashFall = 0.1f, SmashHalf = 0.3f, SmashReach = 92f, SmashDamage = 20f, StuckTime = 0.9f, SmashReel = 0.9f;
        public const float StringRest = 0.5f, BreakOff = 150f, GuardCreep = 0.35f, GuardStand = 40f;
        public const float CrackReach = 172f, CrackHalfWide = 14f, CrackDelay = 0.18f, SmashCrackDamage = 12f;
        public const byte BatonWinding = 1, BatonActing = 2, BatonWindingBack = 3, BatonActingBack = 4, SmashWinding = 5, SmashStuck = 6;  // (GuardBat.cs: 7, 8)

        sealed class GuardSwingSpecial : SpecialPart
        {
            public override void Tick(Game g, Enemy e, V2 tpos, float dt) => g.GuardBaton(e, tpos, dt);
        }

        /// A Guard drawing its stick back for a swing: how far, 0 to 1, or 0 when it isn't (drawing).
        public static float BatonWindT(Enemy e) => e.LarderStage == BatonWinding ? 1f - MathX.Clamp01(e.LarderT / BatonWind)
            : e.LarderStage == BatonWindingBack ? 1f - MathX.Clamp01(e.LarderT / BatonBackWind) : 0f;

        /// A Guard mid-swing: how far through it, 0 to 1, or -1 when it isn't swinging (drawing).
        public static float BatonSwingT(Enemy e) => e.LarderStage == BatonActing || e.LarderStage == BatonActingBack ? 1f - MathX.Clamp01(e.LarderT / BatonFlash) : -1f;

        /// Which way the swing goes: +1 from its left across to its right (forehand), -1 back (backhand).
        public static float BatonSide(Enemy e) => e.LarderStage == BatonWindingBack || e.LarderStage == BatonActingBack ? -1f : 1f;

        /// The stick going up for the smash: how far through, 0 to 1 as it lands, or -1 when it isn't (drawing).
        public static float SmashWindT(Enemy e) => e.LarderStage == SmashWinding ? 1f - MathX.Clamp01(e.LarderT / SmashWind) : -1f;

        /// Seconds since the smash landed while the stick is stuck, or -1 (drawing).
        public static float SmashAge(Enemy e) => e.LarderStage == SmashStuck ? MathX.Clamp01((StuckTime - e.LarderT) / StuckTime) * StuckTime : -1f;

        /// The smash's way is set: it no longer turns after you.
        public static bool SmashLocked(Enemy e) => e.LarderStage == SmashWinding && e.LarderT <= SmashLock;

        /// Its stick is stuck in the floor.
        public static bool GuardStuck(Enemy e) => e.Type == EnemyType.Guard && e.LarderStage == SmashStuck;

        public static bool IsSergeant(Enemy e) => e.Type == EnemyType.Guard && e.Variant == EnemyVariant.Sergeant;

        /// A Guard whose facing stays put: the smash or the bat lands where it showed.
        static bool GuardFaceLocked(Enemy e) => e.Type == EnemyType.Guard && (SmashLocked(e) || e.LarderStage == SmashStuck || BatLocked(e) || e.LarderStage == BatThrough);

        /// How much of its speed a Guard walks at: it creeps while it draws back, steps in with a swing, and stands for the rest, or at arm's length from its target.
        static float GuardPace(Enemy e, V2 tpos)
        {
            if (e.Type != EnemyType.Guard)
                return 1f;
            if (e.Pos.CloserThan(tpos, GuardStand))
                return 0f;
            switch (e.LarderStage)
            {
                case BatonWinding:
                case BatonWindingBack: return GuardCreep;
                case SmashWinding: return SmashLocked(e) ? 0f : GuardCreep;
                case SmashStuck:
                case BatWinding:
                case BatThrough: return 0f;
            }
            return 1f;
        }

        /// Host, in Special: starts, runs and ends a Guard's string.
        void GuardBaton(Enemy e, V2 tpos, float dt)
        {
            e.LarderCd -= dt;
            if (GuardBat(e, tpos, dt))
                return;
            if (e.LarderStage == LarderIdle)
            {
                if (e.LarderCd <= 0f && e.SpawnT <= 0f && !e.Pos.FartherThan(tpos, BatonTrigger + e.Radius))
                    SetGuard(e, BatonWinding, BatonWind);
                return;
            }
            float before = e.LarderT;
            e.LarderT -= dt;
            if (e.LarderStage == SmashStuck && IsSergeant(e) && before > StuckTime - CrackDelay && e.LarderT <= StuckTime - CrackDelay)
                CrackLands(e);
            if (e.LarderT > 0f)
                return;
            switch (e.LarderStage)
            {
                case BatonWinding:
                case BatonWindingBack:
                    SetGuard(e, (byte)(e.LarderStage + 1), BatonFlash);
                    GuardStrikes(e, BatonHalf, BatonReach, BatonDamage, ParryShove);  // (a short shove: a shield doesn't end the string)
                    BroadcastFx(FxKind.Spark, e.Pos + V2.FromAngle(e.Facing) * (e.Radius + 14f), new Rgba(1f, 0.9f, 0.7f), 16f, 0.14f, Sfx.SwingLight);
                    return;
                case BatonActing:
                case BatonActingBack:
                    if (e.Pos.FartherThan(tpos, BreakOff))
                        EndString(e);
                    else if (e.LarderStage == BatonActing)
                        SetGuard(e, BatonWindingBack, BatonBackWind);
                    else
                        SetGuard(e, SmashWinding, SmashWind);
                    return;
                case SmashWinding:
                    SetGuard(e, SmashStuck, StuckTime);
                    BroadcastSound(Sfx.BossSlam);
                    if (GuardStrikes(e, SmashHalf, SmashReach, SmashDamage, ParryStrikeShove))
                    {
                        EndString(e);  // a shield took it: the stick flies up, not into the floor
                        Stun(e, SmashReel);
                    }
                    return;
            }
            EndString(e);
        }

        static void SetGuard(Enemy e, byte stage, float t)
        {
            e.LarderStage = stage;
            e.LarderT = t;
        }

        static void EndString(Enemy e)
        {
            SetGuard(e, LarderIdle, 0f);
            e.LarderCd = StringRest;
        }

        /// Host: a blow of a Guard's lands on everyone in its cone. True: a shield stopped it.
        bool GuardStrikes(Enemy e, float half, float reach, float dmg, float shove)
        {
            bool stopped = false;
            V2 from = e.Pos;  // (a shield throws it back: the rest are still judged from where it struck)
            foreach (var p in Players.Values)
            {
                if (!Hittable(p) || p.SwallowT > 0f || !InCone(from, e.Facing, half, reach, p.Pos, p.Def.HitR))
                    continue;
                if ((p.ParryActive || p.BbBrace) && ParryStrike(p, e, dmg, shove))
                    stopped = true;
                else
                    Damage(p, dmg, "Guard");
            }
            DodgedCone(from, e.Facing, half, reach);  // PerfectDodge.cs
            return stopped;
        }

        /// Host: the crack of a Sergeant's smash running on past the wedge.
        void CrackLands(Enemy e)
        {
            V2 f = V2.FromAngle(e.Facing), a = e.Pos + f * SmashReach, b = e.Pos + f * CrackReach;
            foreach (var p in Players.Values)
            {
                float wide = CrackHalfWide + p.Def.HitR;
                if (p.DodgeWinT > 0f && !p.Downed && (NearLine(p.Pos, a, b, wide) || NearLine(p.DodgeSpot, a, b, wide)))
                    LandPerfectDodge(p);
                if (Hittable(p) && p.SwallowT <= 0f && NearLine(p.Pos, a, b, wide))
                    Damage(p, SmashCrackDamage, "Guard");
            }
        }

        static bool NearLine(V2 p, V2 a, V2 b, float r)
        {
            V2 ab = b - a;
            float u = MathX.Clamp01((p - a).Dot(ab) / Math.Max(0.001f, ab.LengthSq));
            return p.CloserThan(a + ab * u, r);
        }
    }
}
