using System;

namespace Arena
{
    /// The Twin Rifle's Fire: two streams from rifles held out wide (Spread arms, Docs/Mockups/twin-rifle-firing.html) that turn in to
    /// meet on the first enemy in line (TwinMeetDistance), or at your cursor with nobody there, so both hit. A magazine of TwinMag volleys
    /// (Player.TwinShots counts the spent ones), then a reload of TwinReloadTime (Player.TwinReload counts it down, faster with fire rate).
    /// Kill Zone: a bigger magazine and a shorter reload. Hits load the grenade tubes (TwinGrenades.cs). The variants keep their own rules
    /// (TwinAuto.cs, whose locked streams are crossfire: CrossfireMult in Weapons.cs; OutOfAmmo.cs).
    /// Replicated: TwinShots and TwinReload; the look is DpsGunLooks.cs (TwinSpreadPose, DrawTwinReload).
    public partial class Game
    {
        public const int TwinMag = 32;
        public const float TwinReloadTime = 0.9f;

        /// How many volleys this player's magazine holds.
        public static int TwinMagOf(Player p) => TwinMag + p.Stats.TwinMagBonus;

        /// How far through the reload the rifles are, 0 to 1 (0 when they aren't reloading).
        public static float TwinReloadAt(Player p) => p.Weapon.Id != WeaponId.TwinRifle || p.TwinReload <= 0f ? 0f : MathX.Clamp01(1f - p.TwinReload / (TwinReloadTime * p.Stats.TwinReloadMult));

        /// How far ahead of `p` the streams meet, aiming along `aim`: the nearest enemy near the aim line within range, else your cursor's
        /// distance. Never short of just past the muzzles, so an enemy against you is hit by both.
        public float TwinMeetDistance(Player p, float aim)
        {
            float range = p.Weapon.Speed * p.Weapon.Life * p.Stats.ShotSpeedMult, near = p.Def.BodyR + TwinMuzzleOut + 6f, best = float.MaxValue;
            V2.Axes(aim, out V2 v, out V2 side);
            foreach (var e in Enemies.Values)
            {
                if (!Targetable(e))
                    continue;
                V2 to = e.Pos - p.Pos;
                float ahead = to.Dot(v);
                if (ahead > 0f && ahead < range && ahead < best && Math.Abs(to.Dot(side)) < e.Radius + 12f)
                    best = ahead;
            }
            return best < float.MaxValue ? Math.Max(near, best) : TwinCrossDistance(p);
        }

        /// FireVolley: the barrels (two, plus one per extra projectile) share a fixed width, and Barrage's fanned copies fire from a
        /// narrow cluster so the fan reads as a fan, not overlapping wide pairs. Each volley strays up to 2°.
        void FireTwinRifle(Player p, float aim, V2 muzzle, float dmg, int extra)
        {
            var w = p.Weapon;
            int n = 2 + extra;
            float gap = (volleyShare < 1f ? TwinCopySpan : TwinBarrelGap) / (n - 1);
            float a = aim + Rand(-TwinRifleSpread, TwinRifleSpread);
            V2.Axes(a, out V2 v, out V2 side);
            V2 meet = p.Pos + v * TwinMeetDistance(p, aim);  // (along your aim, not the stray)
            float outFrom = p.Def.BodyR + TwinMuzzleOut;
            for (int i = 0; i < n; i++)
            {
                V2 from = p.Pos + v * outFrom + side * ((i - (n - 1) / 2f) * gap);
                if (ActiveLayout != null && SegBlocked(ActiveLayout, p.Pos, from, 0f))
                    from = muzzle + side * ((i - (n - 1) / 2f) * gap);  // a gun pushed into a wall fires from your edge
                var b = SpawnBullet(Defs.DpsShot, from, (meet - from).Normalized() * w.Speed, 0f, w.Life, w.Damage * dmg, p.Id);
                b.TwinRound = true;
            }
        }

        /// Host, every tick the Twin Rifle is out: the reload, and the trigger.
        void TickTwinRifleFire(Player p, float dt)
        {
            if (p.TwinReload > 0f)
            {
                p.TwinReload -= dt * p.Stats.FireRateMult;
                if (p.TwinReload <= 0f)
                {
                    p.TwinReload = 0f;
                    p.TwinShots = 0;
                    Sounds.Add(Sfx.TankShellLoad);
                }
                return;
            }
            if (!p.Firing || p.ParryActive || p.FireCd > 0f || State == MatchState.GameOver)
                return;
            p.FireCd = p.Weapon.FireInterval / FireRate(p);
            FirePlayer(p);
            if (++p.TwinShots >= TwinMagOf(p))
                p.TwinReload = TwinReloadTime * p.Stats.TwinReloadMult;
        }

        // --- Network: the player's Twin Rifle magazine (SyncPlayer) ---

        void SyncTwinRifle(NetSync s, Player p)
        {
            s.Byte(ref p.TwinShots);
            s.Float(ref p.TwinReload);
        }
    }

    public partial class Player
    {
        public byte TwinShots;    // Twin Rifle: volleys fired from this magazine (replicated; TwinRifle.cs)
        public float TwinReload;  // Twin Rifle: seconds of the reload left, 0 when it isn't reloading (replicated)
    }
}
