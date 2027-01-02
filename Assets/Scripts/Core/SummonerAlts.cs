using System;
using System.Collections.Generic;

namespace Arena
{
    /// The Summoner's late Alts (hub: LateAlts.cs), each over Msg.WeaponDash with its WeaponAlt kind, a cooldown on the host clock
    /// (Player.*ReadyAt) and one on your own screen (*LocalCd, for the ring under you):
    ///   - Golem Staff, Rally (WeaponAlt.Rally; GolemStaff.cs): every Golem leaps to your cursor (RallyReach) over RallyLeapT with its fists up and
    ///     slams: RallyDamage within RallySlam, and regular enemies within RallyTaunt go for it for RallyTauntT (Enemy.ImpTauntId,
    ///     BloodRitual.cs ImpTarget). No standing Golem: nothing happens, no cooldown. The Golem is a small Titan (Titan.cs): while it
    ///     flies its slam timer (SlamT) is held in the wind-up, so TickTitan neither walks it nor slams on its own.
    ///   - Sprite Staff, Bloom (WeaponAlt.Bloom; SpriteStaff.cs): every enemy you seeded pops at once for BloomDamage and frees a healing sprite as a
    ///     kill on it would (SeededKill, up to FreedCap out); the seeds are used up.
    ///   - Treant Rod, Uproot (WeaponAlt.Uproot): the Treant changes stance (TreantRod.cs).
    ///   - Imp Caller, Ring Dance (WeaponAlt.RingDance, RingDanceOff; held): ImpCaller.cs.
    ///   - Spirit Chalk, Whale Breach (WeaponAlt.WhaleBreach): SpiritChalk.cs.
    /// Looks: Game/SummonerAltsLook.cs (FxKind.GolemRally, SeedBloom, RootSnare).
    public partial class Game
    {
        // --- your own game -------------------------------------------------------------------------------------------------------

        float rallyLocalCd, bloomLocalCd;

        bool LocalSummonerAlts(Player me, V2 aimAt, bool held, bool pressed, bool released, float dt)
        {
            rallyLocalCd = Math.Max(0f, rallyLocalCd - dt);
            bloomLocalCd = Math.Max(0f, bloomLocalCd - dt);
            uprootLocalCd = Math.Max(0f, uprootLocalCd - dt);
            lockUpLocalCd = Math.Max(0f, lockUpLocalCd - dt);
            howlLocalCd = Math.Max(0f, howlLocalCd - dt);
            whaleLocalCd = Math.Max(0f, whaleLocalCd - dt);
            if (LocalRingDance(me, aimAt, held, pressed, dt))
                return true;  // (the Imp Caller's, held: ImpCaller.cs)
            if (!pressed)
                return false;
            switch (me.Weapon.Id)
            {
                case WeaponId.GolemStaff:
                    if (rallyLocalCd > 0f || !OwnsMinion(me, MinionKind.Golem))
                        return false;  // (no Golem out: nothing happens)
                    rallyLocalCd = RallyCd;
                    return SendSummonerAlt(WeaponAlt.Rally, aimAt);
                case WeaponId.SpriteStaff:
                    if (bloomLocalCd > 0f)
                        return false;
                    bloomLocalCd = BloomCd;
                    return SendSummonerAlt(WeaponAlt.Bloom, aimAt);
                case WeaponId.TreantRod:
                    if (uprootLocalCd > 0f || !OwnsMinion(me, MinionKind.Treant))
                        return false;
                    uprootLocalCd = UprootCd;
                    return SendSummonerAlt(WeaponAlt.Uproot, aimAt);
                case WeaponId.WispLantern:
                    if (lockUpLocalCd > 0f)
                        return false;
                    lockUpLocalCd = LockUpCd;
                    return SendSummonerAlt(WeaponAlt.LockUp, aimAt);
                case WeaponId.WolfWhistle:
                    if (howlLocalCd > 0f)
                        return false;
                    howlLocalCd = MoonHowlCd;
                    return SendSummonerAlt(WeaponAlt.Howl, aimAt);
                case WeaponId.SpiritChalk:
                    if (whaleLocalCd > 0f)
                        return false;
                    whaleLocalCd = WhaleCd;
                    return SendSummonerAlt(WeaponAlt.WhaleBreach, aimAt);
            }
            return false;
        }

        bool SendSummonerAlt(byte kind, V2 aimAt)
        {
            SendWeaponAlt(kind, aimAt);  // Msg.WeaponDash: the kind and the cursor (FlameStream.cs)
            return true;
        }

        bool OwnsMinion(Player p, MinionKind kind)
        {
            foreach (var m in Minions.Values)
                if (m.Owner == p.Id && m.Kind == kind)
                    return true;
            return false;
        }

        public float SummonerAltCd(WeaponId id)
        {
            switch (id)
            {
                case WeaponId.GolemStaff: return rallyLocalCd / RallyCd;
                case WeaponId.SpriteStaff: return bloomLocalCd / BloomCd;
                case WeaponId.TreantRod: return uprootLocalCd / UprootCd;
                case WeaponId.WispLantern: return lockUpLocalCd / LockUpCd;
                case WeaponId.WolfWhistle: return howlLocalCd / MoonHowlCd;
                case WeaponId.SpiritChalk: return whaleLocalCd / WhaleCd;
                case WeaponId.ImpCaller: return ringDanceCdLocal / RingDanceCd;
            }
            return 0f;
        }

        public static Rgba? SummonerAltColor(WeaponId id)
        {
            switch (id)
            {
                case WeaponId.GolemStaff: return RallyColor;
                case WeaponId.SpriteStaff: return BloomColor;
                case WeaponId.TreantRod: return TreantColor;
                case WeaponId.WispLantern: return LockUpColor;
                case WeaponId.WolfWhistle: return MoonColor;
                case WeaponId.SpiritChalk: return ChalkColor;
                case WeaponId.ImpCaller: return RingDanceColor;
            }
            return null;
        }

        // --- host -----------------------------------------------------------------------------------------------------------------

        bool HostSummonerAlts(Player p, int kind, V2 target)
        {
            WeaponId want;
            switch (kind)
            {
                case WeaponAlt.Rally: want = WeaponId.GolemStaff; break;
                case WeaponAlt.Bloom: want = WeaponId.SpriteStaff; break;
                case WeaponAlt.Uproot: want = WeaponId.TreantRod; break;
                case WeaponAlt.LockUp: want = WeaponId.WispLantern; break;
                case WeaponAlt.Howl: want = WeaponId.WolfWhistle; break;
                case WeaponAlt.WhaleBreach: want = WeaponId.SpiritChalk; break;
                case WeaponAlt.RingDance: case WeaponAlt.RingDanceOff: want = WeaponId.ImpCaller; break;
                default: return false;
            }
            if (p.Weapon.Id != want || p.Downed || p.StunT > 0f || State == MatchState.GameOver)
                return true;
            switch (kind)
            {
                case WeaponAlt.Rally: HostRally(p, target); break;
                case WeaponAlt.Bloom: HostBloom(p); break;
                case WeaponAlt.Uproot: HostUproot(p, target); break;
                case WeaponAlt.LockUp: HostLockUp(p, target); break;  // (LockUp.cs)
                case WeaponAlt.Howl: HostMoonHowl(p); break;  // (MoonHowl.cs)
                case WeaponAlt.WhaleBreach: HostWhale(p, target); break;  // (SpiritChalk.cs)
                case WeaponAlt.RingDance: HostRingDance(p, true); break;
                case WeaponAlt.RingDanceOff: HostRingDance(p, false); break;
            }
            return true;
        }

        void TickSummonerAlts(float dt)
        {
            TickRallyLeaps(dt);
            TickTreants(dt);  // TreantRod.cs
            TickLockUps(dt);
            TickImps(dt);  // ImpCaller.cs
        }

    }

    public partial class Player
    {
        public float RallyReadyAt, BloomReadyAt;  // host clock: when each Summoner late Alt is ready (SummonerAlts.cs)
    }
}
