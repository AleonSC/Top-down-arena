using System;
using System.Collections.Generic;

namespace Arena
{
    /// The Tank Soldier's weapon-action (Alt) fires, one per gun. Your game sends Msg.WeaponDash (WeaponAlt.Double, WeaponAlt.Effect, WeaponAlt.Beanbag) with your
    /// aim; the host checks the weapon, the stock or cooldown, and fires.
    ///   Scattergun, Skeet: a shock grenade tossed up and shot out of the air (Scattergun.cs).
    ///   Flak Cannon, Fire for Effect: three shells dropped down the barrel, landing at your cursor (FlakCannon.cs).
    ///   Riot Repeater, Beanbag: RiotRepeater.cs.
    /// Also the Land Mine gadget's shell (Gadgets.cs, ZoneKind.ProximityShell): it lands, arms after MineArm, and an enemy stepping within MineTrigger sets it off:
    /// a flak burst (FlakAirburst) in MineBurst, shredding enemy bullets too.
    /// Zone.Aim carries the direction the shell or canister came in from, for drawing its flight (Game/TankAltLook.cs).
    public partial class Game
    {
        public const float MineArm = 0.55f, MineTrigger = 40f, MineBurst = 95f, MineDamage = 45f;

        // Your own game: until each key fires again (the host checks its own; drawn as a ring under your feet).
        float scatLocalCd, ffeLocalCd;
        public float FfeLocalCd => ffeLocalCd;

        /// Your own game: the Tank Soldier's Alt. True when it sent something (LocalWeaponDash stops there).
        bool LocalTankAlt(Player me, V2 aimAt, bool pressed, float dt)
        {
            scatLocalCd = Math.Max(0f, scatLocalCd - dt);
            ffeLocalCd = Math.Max(0f, ffeLocalCd - dt);
            bagLocalCd = Math.Max(0f, bagLocalCd - dt);
            boneFuseLocalCd = Math.Max(0f, boneFuseLocalCd - dt);
            if (!pressed)
                return false;
            byte kind;
            switch (me.Weapon.Id)
            {
                case WeaponId.Scattergun:
                    if (scatLocalCd > 0f || me.ScatShells == 0)
                        return false;
                    scatLocalCd = ScatDumpCd;
                    kind = WeaponAlt.Double;
                    break;
                case WeaponId.FlakCannon:
                    if (ffeLocalCd > 0f || me.FfeT > 0f || me.Parrying)
                        return false;
                    ffeLocalCd = FfeCooldown(me);
                    kind = WeaponAlt.Effect;
                    break;
                case WeaponId.RiotRepeater:
                    if (bagLocalCd > 0f || me.BagT > 0f || me.Parrying)
                        return false;
                    bagLocalCd = BagCd;
                    kind = WeaponAlt.Beanbag;
                    break;
                case WeaponId.BoneGuard:  // (the Tank Summoner's Ossuary Fusion: BoneGuard.cs)
                    if (!LocalBoneFuse(me, aimAt))
                        return false;
                    kind = WeaponAlt.BoneFuse;
                    break;
                default:
                    return false;
            }
            if (IsHost)
                HostWeaponDash(MyId, kind, aimAt);
            else
            {
                var w = Proto.Begin(Msg.WeaponDash);
                w.Write(kind);
                w.Write(aimAt);
                session.SendToHost(Proto.End(w));
            }
            return true;
        }

        const float TankAltMin = 60f;  // px: no nearer to you than this

        /// Host: where a lobbed Alt lands: your cursor, no farther than the gun reaches, inside the arena.
        V2 TankAltLanding(Player p, V2 aimAt, float reach)
        {
            V2 toward = aimAt - p.Pos;
            float aim = toward.Length > 1f ? toward.Angle : p.Aim;
            return ClampToArena(p.Pos + V2.FromAngle(aim) * Math.Max(TankAltMin, Math.Min(reach, toward.Length)), 12f);
        }

        /// Is a mine or gas zone still in the air (its flight not done)?
        public static bool TankAltInFlight(Zone z) => z.Duration - z.T < (z.Kind == ZoneKind.ProximityShell ? MineArm : z.Kind == ZoneKind.ShockGrenade ? ScatFlight : GadgetGasFlight);

        /// Host, every tick: the cooldowns, the Scattergun's grenades loading, mines going off.
        void TickTankAlts(float dt)
        {
            foreach (var p in Players.Values)
            {
                p.GasCd = Math.Max(0f, p.GasCd - dt);
                LoadScattergun(p, dt);  // (Scattergun.cs)
            }
            List<Zone> burst = null;
            foreach (var z in Zones.Values)
            {
                if (z.Kind != ZoneKind.ProximityShell && z.Kind != ZoneKind.ShockGrenade || TankAltInFlight(z))
                    continue;
                if (z.Kind == ZoneKind.ShockGrenade)
                {
                    if (!z.Landed)
                    {
                        z.Landed = true;
                        ShockGrenadeBurst(z);
                    }
                    continue;
                }
                if (!z.Landed)
                {
                    z.Landed = true;  // down: the mine clunks and arms (TankAltSoundBank.cs)
                    BroadcastFx(FxKind.Spark, z.Pos, z.Def.Color, 6f, 0.1f, Sfx.TankMineArm);
                }
                foreach (var e in Enemies.Values)
                    if (Targetable(e) && e.Pos.CloserThan(z.Pos, MineTrigger + e.Radius))
                    {
                        (burst = burst ?? new List<Zone>()).Add(z);
                        break;
                    }
            }
            if (burst != null)
                foreach (var z in burst)
                {
                    Zones.Remove(z.Id);
                    BroadcastFx(FxKind.Spark, z.Pos, z.Def.Color, 6f, 0.1f, Sfx.TankMineBurst);  // the crack and shrapnel, over the burst's boom
                    FlakAirburst(new Bullet { Pos = z.Pos, Owner = z.Owner, Kind = Defs.FlakShell, Dmg = MineDamage * z.DmgMult, Splash = z.Radius });
                }
        }
    }
}
