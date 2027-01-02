using System;

namespace Arena
{
    /// The late Alts of the Soldier and Elementalist (hub LateAlts.cs), each over Msg.WeaponDash with its WeaponAlt kind:
    ///   - Burst SMG, Mag Dump (WeaponAlt.MagDump): its rules and its press are in MagDump.cs.
    ///   - Radiant Orb, Supernova (WeaponAlt.Supernova): its rules are in Supernova.cs.
    ///   - Chain Light, Chain Wheel (WeaponAlt.ChainWheel): its rules are in ChainWheel.cs.
    /// Cooldowns run on the host clock (Player.*ReadyAt); your own screen keeps its own (*LocalCd) for the ring under you.
    public partial class Game
    {
        bool LocalSoldierElementAlts(Player me, V2 aimAt, bool held, bool pressed, bool released, float dt)
        {
            supernovaLocalCd = Math.Max(0f, supernovaLocalCd - dt);
            chainWheelLocalCd = Math.Max(0f, chainWheelLocalCd - dt);
            if (!pressed)
                return false;
            byte kind;
            switch (me.Weapon.Id)
            {
                case WeaponId.RadiantOrb:
                    if (supernovaLocalCd > 0f) return false;
                    supernovaLocalCd = SupernovaCd;
                    kind = WeaponAlt.Supernova;  // (Supernova.cs)
                    break;
                case WeaponId.ChainLight:
                    if (chainWheelLocalCd > 0f) return false;
                    chainWheelLocalCd = ChainWheelCd;
                    kind = WeaponAlt.ChainWheel;  // (ChainWheel.cs)
                    break;
                default:
                    return false;
            }
            SendWeaponAlt(kind, aimAt);  // (FlameStream.cs: Msg.WeaponDash, or straight in on the host)
            return true;
        }

        bool HostSoldierElementAlts(Player p, int kind, V2 target)
        {
            switch (kind)
            {
                case WeaponAlt.MagDump: HostMagDump(p); return true;
                case WeaponAlt.Supernova: HostSupernova(p, target); return true;
                case WeaponAlt.ChainWheel: HostChainWheel(p); return true;
            }
            return false;
        }

        bool AltBlocked(Player p, WeaponId id, float readyAt) => p.Weapon.Id != id || p.Downed || p.StunT > 0f || hostClock < readyAt || State == MatchState.GameOver;

        // --- the hub's hooks -------------------------------------------------------------------------------------------

        void TickSoldierElementAlts(float dt)
        {
            TickSupernovas(dt);  // (Supernova.cs)
            TickLiveRuns(dt);    // (ChainLight.cs)
        }

        public float SoldierElementAltCd(WeaponId id) =>
            id == WeaponId.RadiantOrb ? supernovaLocalCd / SupernovaCd : id == WeaponId.ChainLight ? chainWheelLocalCd / ChainWheelCd : id == WeaponId.BurstSmg && Me != null ? Me.MagCd / MagCd : 0f;

        public static Rgba? SoldierElementAltColor(WeaponId id) =>
            id == WeaponId.RadiantOrb ? Defs.BulletColor(Defs.HolyShot) : id == WeaponId.ChainLight ? LiveLight : id == WeaponId.BurstSmg ? SmgGreen : (Rgba?)null;
    }
}
