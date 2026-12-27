using System;

namespace Arena
{
    /// The Healer Soldier's fourth weapon (the lobby's 4th key), the Burst SMG, with two fire modes; Alt switches between them:
    ///   Automatic (the mode it comes out in): a steady round every FireInterval, within SmgAutoSpray of your aim.
    ///   Burst: SmgBurstRounds rounds SmgBurstGap apart, sprayed wider (SmgBurstSpray), then a pause of SmgBurstPause; a burst that has
    ///     started finishes even if you let go.
    ///   A round that hits can knock a tiny health orb loose (SmgShed, at most every ShedEvery s per enemy: ShedRoundHit).
    ///   Alt (Msg.WeaponDash, WeaponAlt.SmgMode): the switch, SmgSwitchCd apart. Switching mid-burst ends it and still waits out its pause.
    ///   Each extra projectile (Multishot): one more round a shot at half damage, and a wider spray. Redline: longer bursts, faster automatic.
    /// Replicated: Player.SmgBurst (the mode) and Player.SmgShot (rounds of this burst already fired, back to 0 once it can fire again).
    /// The look is Game/SmgModeLook.cs and DpsGunLooks.cs.
    public partial class Game
    {
        public const int SmgBurstRounds = 5;
        public const float SmgBurstGap = 0.045f, SmgBurstPause = 0.22f;
        public const float SmgAutoSpray = 0.1f, SmgBurstSpray = 0.14f;  // radians either side of your aim
        public const float SmgShed = 0.08f;       // chance a hit knocks an orb loose
        public const float SmgSwitchCd = 0.2f;    // between Alt presses
        public static readonly Rgba SmgHeat = new Rgba(1f, 0.6f, 0.25f);

        /// How many rounds a burst fires for this player (Redline: more).
        public static int SmgRoundsOf(Player p) => SmgBurstRounds + p.Stats.SmgBurstBonus;

        /// FireVolley: one round, and one more at half damage per extra projectile, sprayed a little wider.
        void FireBurstSmg(Player p, float aim, V2 muzzle, float dmg, int extra)
        {
            var w = p.Weapon;
            float spray = (p.SmgBurst ? SmgBurstSpray : SmgAutoSpray) * (1f + 0.35f * extra);
            for (int i = 0; i <= extra; i++)
            {
                var b = SpawnBullet(Defs.HealerShot, muzzle, V2.FromAngle(aim + Rand(-spray, spray)) * w.Speed, 0f, w.Life, (i == 0 ? w.Damage : w.Damage * 0.5f) * dmg, p.Id);
                b.Sheds = SmgShed;
            }
        }

        /// Host, every tick the Burst SMG is out: the trigger, in either mode.
        void TickBurstSmg(Player p)
        {
            if (p.ParryActive || p.StunT > 0f || State == MatchState.GameOver)
            {
                p.SmgShot = 0;  // a burst cut short
                return;
            }
            if (p.FireCd > 0f)
                return;
            int rounds = SmgRoundsOf(p);
            if (p.SmgShot >= rounds)
                p.SmgShot = 0;  // the pause is over
            if (!p.Firing && p.SmgShot == 0)
                return;
            if (!p.SmgBurst)
                p.FireCd = p.Weapon.FireInterval * p.Stats.SmgAutoMult / FireRate(p);
            else
            {
                p.SmgShot++;
                p.FireCd = (p.SmgShot >= rounds ? SmgBurstPause : SmgBurstGap) / FireRate(p);
            }
            FirePlayer(p);
        }

        /// Host, every tick: an SMG put away (or its gunner down) comes back out in automatic.
        void ResetBurstSmg(Player p)
        {
            p.SmgBurst = false;
            p.SmgShot = 0;
        }

        /// Host: a player switched the fire mode.
        void HostSmgMode(Player p)
        {
            if (AltBlocked(p, WeaponId.BurstSmg, p.SmgSwitchAt))
                return;
            p.SmgSwitchAt = hostClock + SmgSwitchCd * 0.5f;  // (your own key keeps the full gap: half here lets a late packet through)
            if (p.SmgShot > 0 && p.SmgShot < SmgRoundsOf(p))
                p.FireCd = Math.Max(p.FireCd, SmgBurstPause / FireRate(p));  // mid-burst: the pause still counts
            p.SmgBurst = !p.SmgBurst;
            p.SmgShot = 0;
            Sounds.Add(Sfx.Pick);
        }

        /// OnBulletHit: a Burst SMG round now and then knocks a tiny health orb out of what it hits.
        void ShedRoundHit(Bullet b, Enemy e)
        {
            if (b.Sheds <= 0f || e.T < e.ShedT || rng.NextDouble() >= b.Sheds)
                return;
            e.ShedT = e.T + ShedEvery;
            SpawnOrb(e.Pos, false, true);
        }

        // --- Network: the player's Burst SMG fields (SyncPlayer) ---

        void SyncBurstSmg(NetSync s, Player p)
        {
            s.Bool(ref p.SmgBurst);
            s.Byte(ref p.SmgShot);
        }

        /// WeaponDef.BotAlt (BotWeaponAlt.cs): bursts up close, automatic (a tighter spray) farther out.
        static bool BurstSmgBotAlt(Game g, AltView v, float dt, bool late, ref bool firing, ref V2 aimAt)
        {
            if (late || v.ShootAt == null)
                return false;
            return g.Tap(v.Me.SmgBurst ? v.ShootD > 320f : v.ShootD < 240f, 1f);
        }
    }

    public partial class Player
    {
        public bool SmgBurst;      // Burst SMG: burst mode, else automatic (replicated; BurstSmg.cs)
        public byte SmgShot;       // Burst SMG: rounds of this burst already fired (replicated)
        public float SmgSwitchAt;  // host: when the mode can switch again, on the host clock
    }
}
