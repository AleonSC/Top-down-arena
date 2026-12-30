using System;

namespace Arena
{
    public partial class Enemy
    {
        public float HitAt = -99f;      // host: when a player's own hit last landed on it (hostClock)
        public float CounterGapT;       // host: it can't be countered again until this runs out
    }

    /// Counter hits (Docs/SkillRewards.md): a well-timed hit on a regular enemy while it winds up (a shooter's glow, a lunger's
    /// coil, a raised sword, fist or foot) cancels that attack, dazes it and deals CounterShare of its max health on top (half that
    /// for elites and heavies). Any weapon or ability hit does it; minions and lasting damage don't. It has to be a fresh hit:
    /// an enemy you've been hitting in the last CounterFresh seconds can't be countered (holding fire on it isn't timing), nor
    /// can the same one again for CounterGap. Bosses and mini-bosses never.
    /// The state each wind-up is cut back to is the one its attack ends in, so it has to rest before it tries again.
    public partial class Game
    {
        public const float CounterShare = 0.2f, CounterFresh = 0.5f, CounterGap = 3f, CounterHold = 1.2f, CounterFxTime = 0.4f;

        /// Host: is it winding up an attack a hit can cancel?
        public static bool WindingUp(Enemy e)
        {
            switch (e.Type)
            {
                case EnemyType.Thug: return e.LarderStage == LarderWinding || e.LarderStage == ThugAiming || e.LarderStage == ThugLocked || ThugHolding(e);
                case EnemyType.Butcher:
                case EnemyType.Gulper: return e.LarderStage == LarderWinding;
                case EnemyType.Guard: return e.LarderStage == BatonWinding || e.LarderStage == BatonWindingBack || e.LarderStage == SmashWinding || e.LarderStage == BatWinding;
                case EnemyType.Stomper: return StomperPlanted(e);
                case EnemyType.Pulsar:
                case EnemyType.Heliograph:
                case EnemyType.Gnomon: return e.Phase == 1;
                case EnemyType.SpawnPortal: return false;  // (its Winding is a surge)
            }
            if (IsWallKin(e.Type))
                return RiotState(e) == RiotWinding;
            if (IsLunger(e.Type) || IsSwordsman(e.Type) || IsHook(e.Type))
                return e.Phase == 1;
            return e.Winding;
        }

        /// Host, from HurtEnemy: player p's hit is landing on e. The extra damage if it's a counter, else 0.
        float CounterHit(Player p, Enemy e)
        {
            if (e.Def.IsBoss || !casting && dmgSrc != "weapon" && dmgSrc != "shot")
                return 0f;  // (minions, burns, bleeds and the like neither counter nor spoil one)
            bool fresh = hostClock - e.HitAt >= CounterFresh || hostClock < e.HitAt;
            e.HitAt = hostClock;
            if (!fresh || e.CounterGapT > 0f || e.Def.Mini || e.HuntMiniBoss || e.SpawnT > 0f || e.Dormant || e.Hp <= 0f || e.PsBy != 0
                || e.DazeT > 0f || e.FrozenT > 0f || e.CageT > 0f || !Battle || !WindingUp(e))
                return 0f;
            e.CounterGapT = CounterGap;
            CancelAttack(e);
            p.Run.Counters++;
            AddFlow(p, FlowCounter);
            BroadcastFx(FxKind.CounterHit, e.Pos, new V2(p.Id, (e.Pos - p.Pos).Angle), p.Def.Color, e.Radius, CounterFxTime, Sfx.CounterHit);
            return e.MaxHp * CounterShare * (e.Elite || e.Def.Heavy ? 0.5f : 1f);
        }

        /// Host: cuts a wind-up short: the attack is lost, and it rests as if it had made it.
        void CancelAttack(Enemy e)
        {
            switch (e.Type)
            {
                case EnemyType.Thug:
                    if (ThugHolding(e))
                    {
                        ThugDrop(e);  // the Rioter it had up falls at its feet (ThugToss.cs)
                        break;
                    }
                    if (e.LarderStage == LarderWinding)
                        e.LarderCd = PunchEvery;
                    else
                        e.ChargeCd = ChargeEvery;
                    e.LarderStage = LarderIdle;
                    break;
                case EnemyType.Butcher:
                case EnemyType.Gulper:
                    e.LarderStage = LarderIdle;
                    e.LarderCd = e.Type == EnemyType.Gulper ? GulpEvery - GulpWind - GulpTime : ChopEvery;
                    break;
                case EnemyType.Guard:
                    EndBat(e);  // (the Rioter it was about to bat too: GuardBat.cs)
                    e.LarderCd = CounterHold;
                    break;
                case EnemyType.Stomper:
                    e.Stomp = null;  // (its next one: StompT, already counting)
                    break;
                case EnemyType.Pulsar:
                case EnemyType.Heliograph:
                    e.Phase = 3;
                    e.PhaseT = e.Type == EnemyType.Pulsar ? PulsarRest : HelioRest;
                    break;
                case EnemyType.Gnomon:
                    e.Phase = 2;
                    e.PhaseT = GnomonRecover;
                    break;
                default:
                    if (IsWallKin(e.Type))
                        SetRiotState(e, RiotLow, RiotLowTime);
                    else if (IsLunger(e.Type))
                    {
                        e.Phase = 3;
                        e.PhaseT = 0.8f;  // (a Lunger's own recovery: LungeBrains.cs)
                    }
                    else if (IsSwordsman(e.Type))
                    {
                        e.Phase = 3;
                        e.PhaseT = SwordRecoverOf(e.Type);
                    }
                    else if (IsHook(e.Type))
                        HookMissed(e);
                    else  // a shooter: this volley is lost
                    {
                        float rate = WaveFireRate(Wave) * D(DiffKnob.FireRate) * TraitFireMult(e);
                        e.FireT = Math.Max(e.FireT, (CounterHold + WindUpOf(e.Type)) * rate);
                        e.GasLocked = false;
                    }
                    break;
            }
            e.Winding = false;
            e.DazeImmuneT = 0f;
            Daze(e);
        }
    }
}
