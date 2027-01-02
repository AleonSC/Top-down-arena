using System;

namespace Arena
{
    /// Stun Gun (the Warden's legendary ability, a 2nd, 3rd or 4th key): it swaps your weapon for a six-shot stun gun, its cooldown starting once
    /// the shots are spent. Mastered: nine shots. (The wires and the switch: CardMoves.cs.)
    public partial class Game
    {
        /// Its entry (WardenAbilities, Stun.cs): name, cooldown, text, and when a bot uses it.
        static AbilityDef StunGunDef() => new AbilityDef
        {
            Id = AbilityId.StunGun,
            Name = "Stun Gun", Cooldown = 14f,
            Desc = "Your next shots wire up who they hit; then the switch stuns them all at once.",
            Capstone = "Nine shots instead of six.",
            Bot = b => b.HaveTarget && b.TargetD < 560f,
        };

        public const int StunGunShots = 6, StunGunMasteredShots = 9;
        public const float StunBoltSpeed = 900f, StunBoltLife = 0.7f;  // it reaches 630 px
        const float StunGunInterval = 0.3f, StunBoltDamage = 15f, StunGunStun = 1.5f, StunBossSlow = 0.5f;

        /// Cast: the weapon goes away and the stun gun comes out, loaded.
        void DrawStunGun(Player p, bool mastered)
        {
            p.StunShots = mastered ? StunGunMasteredShots : StunGunShots;
            p.FireCd = Math.Min(p.FireCd, 0.1f);
            p.BowRelease = 0f;
            BroadcastFx(FxKind.Ring, p.Pos, Defs.BulletColor(Defs.StunBolt), 40f, 0.3f, Sfx.StunGunDraw);
        }

        /// While the gun is out its slot's cooldown waits (TickSlots); it starts with the last shot.
        static bool StunHeld(Player p, AbilitySlot s) => s.Id == AbilityId.StunGun && p.StunShots > 0;

        /// Host, from TickPlayers while the gun is out: a bolt per trigger pull, at its own pace.
        void TickStunGun(Player p)
        {
            p.BowRelease = 0f;  // a bow draw let go meanwhile doesn't fire later
            if (!p.Firing || p.ParryActive || p.FireCd > 0f || State == MatchState.GameOver)
                return;
            p.FireCd = StunGunInterval / FireRate(p);
            V2 dir = V2.FromAngle(p.Aim);
            firingWeapon = true;  // it's your gun for now: weapon mods and legendaries ride its bolts
            shotSfx = Sfx.StunGunBolt;
            SpawnBullet(Defs.StunBolt, p.Pos + dir * p.Def.BodyR, dir * StunBoltSpeed, 0f, StunBoltLife, StunBoltDamage * p.Stats.DmgMult, p.Id);
            shotSfx = null;
            firingWeapon = false;
            p.StunShots--;
            TaserFired(p);  // (CardMoves.cs)
            if (p.StunShots == 0)
                p.FireCd = Math.Max(p.FireCd, 0.25f);  // a beat before the weapon is back in hand
        }

        /// A stun bolt landing (OnBulletHit): its barb stays in, on a wire, until the switch is thrown (TickTasers: CardMoves.cs).
        void StunBoltHit(Bullet b, Enemy e)
        {
            if (b.Kind == Defs.StunBolt)
                TaserWires(b, e);
        }

        /// How far the stun gun reaches (WeaponRange, while it's out).
        float StunGunRange(Player p) => p.Def.BodyR + StunBoltSpeed * StunBoltLife * p.Stats.ShotSpeedMult;
    }
}
