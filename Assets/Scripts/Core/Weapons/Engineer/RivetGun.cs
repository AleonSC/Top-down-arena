using System;

namespace Arena
{
    /// The Rivet Gun, the DPS Engineer's fourth weapon (Choice 3): the gun the Engineer's model was drawn with, now a weapon of its own.
    ///   - Fire (FireRivetGun): a steady stream of rivets, extra shots fanned either side (drawn as rivets: EngineerModel.cs DrawEngineerShot).
    ///   - Alt (Msg.WeaponDash, WeaponAlt.RivetFan), Rivet Fan: RivetFanCount rivets in a RivetFanArc fan at once, each a full shot's
    ///     damage, then RivetFanCd seconds to cool down (host: Player.RivetReadyAt on the host clock; your own screen: rivetLocalCd).
    /// Drawn by the 3D Engineer (Game/Engineer3D.cs) holding it.
    public partial class Game
    {
        /// Its entry (EngineerWeapons, Engineer.cs): its numbers, its place in the lobby and its text.
        static WeaponDef RivetGunDef() => new WeaponDef
        {
            Damage = 9f, FireInterval = 0.16f, Speed = 900f, Life = 0.55f, BotRange = 420f,
            Id = WeaponId.RivetGun, Kit = Kit.Engineer, Role = Role.Dps, Choice = 3, Sound = Sfx.RivetShot,
            Fire = (g, p, aim, dir, muzzle, dmg, extra) => g.FireRivetGun(p, aim, muzzle, dmg, extra),
            BotAlt = RivetGunBotAlt,
            Name = "Rivet Gun",
            Desc = "Primary Fire: Drive a steady stream of rivets.\n\nAlternative Fire: Rivet Fan: fire " + RivetFanCount + " rivets in a wide fan at once (" + (int)RivetFanCd + " s cooldown).",
            ExtraDesc = "+1 rivet a shot, and one more in the Rivet Fan",
        };

        public const float RivetFanCd = 5f, RivetFanArc = 0.9f;
        public const int RivetFanCount = 7;

        /// Host: Fire: one rivet straight ahead, and each extra shot (Multishot) one more, fanned a little either side.
        void FireRivetGun(Player p, float aim, V2 muzzle, float dmg, int extra)
        {
            var w = p.Weapon;
            for (int i = 0; i <= extra; i++)
            {
                float off = i == 0 ? 0f : ((i + 1) / 2) * 0.08f * (i % 2 == 1 ? 1f : -1f);
                SpawnBullet(Defs.DpsShot, muzzle, V2.FromAngle(aim + off) * w.Speed, 0f, w.Life, w.Damage * dmg, p.Id);
            }
        }

        /// Host: the Alt, the Rivet Fan, toward `aimAt`, if it is ready.
        void HostRivetFan(Player p, V2 aimAt)
        {
            if (p.Weapon.Id != WeaponId.RivetGun || p.Downed || p.StunT > 0f || hostClock < p.RivetReadyAt || State == MatchState.GameOver)
                return;
            p.RivetReadyAt = hostClock + RivetFanCd;
            var w = p.Weapon;
            float aim = (aimAt - p.Pos).Angle;
            V2 muzzle = p.Pos + V2.FromAngle(aim) * (p.Def.BodyR + 12f);
            int n = RivetFanCount + ExtraShots(p);
            for (int i = 0; i < n; i++)
            {
                float a = aim + RivetFanArc * ((float)i / (n - 1) - 0.5f);
                SpawnBullet(Defs.DpsShot, muzzle, V2.FromAngle(a) * w.Speed, 0f, w.Life, w.Damage * p.Stats.DmgMult, p.Id);
            }
            BroadcastSound(Sfx.RivetFan);  // (GunWeaponSoundBank.cs)
        }

        float rivetLocalCd;  // your own game: until the Rivet Fan is ready again
        public float RivetFanLocalCd => rivetLocalCd;

        /// Your own game: Alt with the Rivet Gun. True when it sent something (LocalWeaponDash stops there).
        bool LocalRivetFan(Player me, V2 aimAt, bool pressed, float dt)
        {
            rivetLocalCd = Math.Max(0f, rivetLocalCd - dt);
            if (!pressed || me.Weapon.Id != WeaponId.RivetGun || rivetLocalCd > 0f)
                return false;
            rivetLocalCd = RivetFanCd;
            if (IsHost)
                HostWeaponDash(MyId, WeaponAlt.RivetFan, aimAt);
            else
            {
                var w = Proto.Begin(Msg.WeaponDash);
                w.Write(WeaponAlt.RivetFan);
                w.Write(aimAt);
                session.SendToHost(Proto.End(w));
            }
            return true;
        }

        /// WeaponDef.BotAlt (BotWeaponAlt.cs): the Rivet Fan into a group in front.
        static bool RivetGunBotAlt(Game g, AltView v, float dt, bool late, ref bool firing, ref V2 aimAt)
        {
            return g.Tap(g.RivetFanLocalCd <= 0f && g.EnemiesNear(v.Me.Pos, 300f) >= 3, 1f);
        }
    }
}
