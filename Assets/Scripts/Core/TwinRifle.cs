using System;

namespace Arena
{
    /// The Twin Rifle's Fire: One-Two (Docs/TwinRifleRework.md). While Fire is held the rifles punch in turn, the right first: a burst of TwinBurst rounds each
    /// TwinPunch; after TwinBursts of them both empty what's left together (TwinLast rounds, which kick you back TwinKickBack px: your own game, LocalTwinKick),
    /// and two fresh magazines go in (TwinReloadTime). Player.TwinShots counts the bursts since the reload (TwinBursts + 1: the last one), so letting go and
    /// pressing again carries on where it was; Player.TwinReload counts the reload down. Fire rate speeds up all of it.
    /// Every round starts at its own rifle's muzzle, held out wide, and is turned in to meet the first enemy in line (TwinMeetDistance), or your cursor with nobody
    /// there. An extra projectile adds a round to each burst and TwinLastExtra to the last; Barrage's copies fan from a narrower pair.
    /// Kill Zone: more bursts before the reload, and a shorter one. Hits load Alt's Blowback (TwinBlowback.cs). The variants keep their own rules
    /// (TwinRifleAuto.cs, whose locked streams are crossfire: CrossfireMult; OutOfAmmo.cs).
    /// Replicated: TwinShots and TwinReload; the look is Game/Views/Models/TwinRifleMoves.cs.
    public partial class Game
    {
        /// Its entry (SoldierWeapons, Soldier.cs): its numbers, its place in the lobby and its text.
        static WeaponDef TwinRifleDef() => new WeaponDef
        {
            Damage = 10f, FireInterval = TwinPunch / TwinBurst, Speed = 820f, Life = 0.7f,
            Id = WeaponId.TwinRifle, Kit = Kit.Soldier, Role = Role.Dps, Choice = 0, Sound = Sfx.ShotAssault,
            Fire = (g, p, aim, dir, muzzle, dmg, extra) => g.FireTwinRifle(p, aim, muzzle, dmg, extra),
            Range = (g, p, w, x) => p.Def.BodyR + TwinMuzzleOut + w.Speed * w.Life * (1f + w.Grow * x) * p.Stats.ShotSpeedMult,
            BotAlt = TwinRifleBotAlt,
            Name = "Twin Rifle",
            Desc = "Primary Fire: Hold to punch out bursts, right rifle, left rifle. After eight, both empty together and reload.\n\nAlternative Fire: Blast the floor and flip backward, still firing. Every 60 hits load one, two at most.",
            ExtraDesc = "+1 round a burst, 6 more in the last",
        };

        /// Its upgrade card (SoldierCards, Soldier.cs).
        static UpgradeDef TwinRifleCard() => new UpgradeDef { Rarity = Rarity.Rare, Weapons = new[] { WeaponId.TwinRifle, WeaponId.TwinRifleAuto }, MaxStacks = 2, Name = "Kill Zone", Desc = "The Twin Rifle fires 2 more bursts before it reloads, and reloads 30% faster; the Twin Rifle Auto's crossfire hits for 0.25x more",
            Apply = s => { s.TwinBurstBonus += 2; s.TwinReloadMult *= 0.7f; s.CrossZoneMult += 0.4f; s.CrossBonus += 0.25f; } };

        /// Twin Rifle (TwinRifle.cs; TwinRifleAuto.cs): TwinBarrelGap is the total width of the barrels (however many), TwinCopySpan the same for
        /// a Barrage copy. The Twin Rifle Auto's locked rounds are crossfire: a hit within TwinCrossZone of where they meet does TwinCrossMult.
        public const float TwinCopySpan = 20f;
        /// How far past your edge the Twin Rifle's muzzles are: the guns are held out wide (Spread arms,
        /// Docs/Mockups/twin-rifle-firing.html) and the rounds start at the drawn muzzles. Against a wall they start at your edge.
        public const float TwinMuzzleOut = 22f;
        public const float TwinBarrelGap = 60f;
        const float TwinRifleSpread = 2f * MathX.Pi / 180f;

        public const int TwinBursts = 8, TwinBurst = 3, TwinLast = 12, TwinLastExtra = 6;
        public const float TwinPunch = 0.2f, TwinRoundGap = 0.04f, TwinLastGap = 0.018f, TwinLastWind = 0.1f;  // s: from burst to burst, round to round; both rifles brought up for the last one
        public const float TwinReloadTime = 0.9f, TwinReloadCatch = 0.7f;  // (Catch: how far through it the magazines go in)
        public const float TwinKickBack = 22f, TwinKickTime = 0.1f;

        /// How many bursts this player fires before the last one.
        public static int TwinBurstsOf(Player p) => TwinBursts + p.Stats.TwinBurstBonus;

        /// How far through the reload the rifles are, 0 to 1 (0 when they aren't reloading).
        public static float TwinReloadAt(Player p) => p.Weapon.Id != WeaponId.TwinRifle || p.TwinReload <= 0f ? 0f : MathX.Clamp01(1f - p.TwinReload / (TwinReloadTime * p.Stats.TwinReloadMult));

        /// How far ahead of `p` the rounds meet, aiming along `aim`: the nearest enemy near the aim line within range, else your cursor's
        /// distance. Never short of just past the muzzles, so an enemy against you is hit from both.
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

        int twinGun = -1;  // whose round is being fired: 0 the left rifle's, 1 the right's, -1 both (the weapon fired by hand)

        /// FireVolley: one round from the rifle whose turn it is (twinGun). Fired by hand, not by the string: one from each, and one more a barrel
        /// between them per extra projectile, in the same width. A round strays up to 2°.
        void FireTwinRifle(Player p, float aim, V2 muzzle, float dmg, int extra)
        {
            float wide = volleyShare < 1f ? TwinCopySpan : TwinBarrelGap;  // (Barrage's fanned copies: a narrow pair, so the fan reads as a fan)
            float a = aim + Rand(-TwinRifleSpread, TwinRifleSpread), meet = TwinMeetDistance(p, aim);  // (along your aim, not the stray)
            if (twinGun >= 0)
            {
                TwinRound(p, a, meet, (twinGun == 0 ? 0.5f : -0.5f) * wide, muzzle, dmg, true);
                return;
            }
            int n = 2 + extra;
            for (int i = 0; i < n; i++)
                TwinRound(p, a, meet, (i / (n - 1f) - 0.5f) * wide, muzzle, dmg, true);
        }

        /// Host: a round from `across` px to your left, at a rifle's muzzle, to `meet` px ahead along `aim`. `loads`: its hit loads Blowback.
        void TwinRound(Player p, float aim, float meet, float across, V2 muzzle, float dmg, bool loads)
        {
            var w = p.Weapon;
            V2.Axes(aim, out V2 v, out V2 left);  // (arena y runs down the screen, so Orthogonal is to your left)
            V2 from = p.Pos + v * (p.Def.BodyR + TwinMuzzleOut) + left * across;
            if (ActiveLayout != null && SegBlocked(ActiveLayout, p.Pos, from, 0f))
                from = muzzle + left * across;  // a gun pushed into a wall fires from your edge
            var b = SpawnBullet(Defs.DpsShot, from, (p.Pos + v * meet - from).Normalized() * w.Speed, 0f, w.Life, w.Damage * dmg, p.Id);
            b.TwinRound = loads;
        }

        /// Host, every tick the Twin Rifle is out: the burst running, the reload, and the trigger.
        void TickTwinRifleFire(Player p, float dt)
        {
            if (p.TwinBlow > 0f)
                return;  // (in the air: TwinBlowback.cs)
            if (p.TwinReload > 0f)
            {
                float whole = TwinReloadTime * p.Stats.TwinReloadMult, was = p.TwinReload;
                p.TwinReload -= dt * p.Stats.FireRateMult;
                if (was > whole * (1f - TwinReloadCatch) && p.TwinReload <= whole * (1f - TwinReloadCatch))
                    BroadcastSound(Sfx.TankShellLoad);
                if (p.TwinReload <= 0f)
                {
                    p.TwinReload = 0f;
                    p.TwinShots = 0;
                }
                return;
            }
            int bursts = TwinBurstsOf(p);
            if (p.TwinLeft > 0 && State != MatchState.GameOver)
            {
                p.TwinT -= dt;
                TwinFireDue(p, bursts);
                return;
            }
            if (p.TwinShots > bursts)
            {
                p.TwinReload = TwinReloadTime * p.Stats.TwinReloadMult;  // (it's all gone)
                return;
            }
            if (!p.Firing || p.ParryActive || p.FireCd > 0f || State == MatchState.GameOver)
                return;
            float rate = FireRate(p);
            p.TwinShots++;
            bool last = p.TwinShots > bursts;
            int extra = ExtraShots(p);
            p.TwinLeft = last ? TwinLast + TwinLastExtra * extra : TwinBurst + extra;
            p.TwinGap = (last ? TwinLastGap * TwinLast : TwinRoundGap * TwinBurst) / p.TwinLeft / rate;  // (more rounds: closer together, in the same time)
            p.TwinT = 0f;
            p.FireCd = (TwinPunch + (p.TwinShots == bursts ? TwinLastWind : 0f)) / rate;
            TwinFireDue(p, bursts);
        }

        /// Host: the rounds of the burst that are due by now.
        void TwinFireDue(Player p, int bursts)
        {
            bool last = p.TwinShots > bursts;
            while (p.TwinLeft > 0 && p.TwinT <= 0f)
            {
                twinGun = (last ? p.TwinLeft + 1 : p.TwinShots) % 2 == 1 ? 1 : 0;  // the right first, then in turn; the last one: a round each
                FirePlayer(p);
                p.TwinLeft--;
                p.TwinT += p.TwinGap;
            }
            twinGun = -1;
        }

        // --- Your own game: the last burst shoves you back ---

        int twinShotsSeen = -1;

        /// Is it the Twin Rifle moving you (its kick, or Blowback)? No dash streak for that (SoldierLooks.cs).
        public bool TwinThrown => twinBlowT >= 0f || DashT > 0f && dashSpeed == TwinKickBack / TwinKickTime && Me != null && Me.Weapon.Id == WeaponId.TwinRifle;

        /// Every tick (LocalWeaponAlt, Ninja.cs).
        void LocalTwinKick(Player me)
        {
            int shots = me.Weapon.Id == WeaponId.TwinRifle ? me.TwinShots : -1, was = twinShotsSeen;
            twinShotsSeen = shots;
            if (was < 0 || shots == was || shots != TwinBurstsOf(me) + 1 || me.Downed || me.StunT > 0f || DashT > 0f || me.Parrying || twinBlowT >= 0f)
                return;
            V2 back = V2.FromAngle(me.Aim + MathX.Pi), to = ClampToArena(me.Pos + back * TwinKickBack, me.Def.BodyR);
            if (VoidAt(to) >= 0)
                return;  // (not over an edge)
            DashDir = back;
            dashSpeed = TwinKickBack / TwinKickTime;
            DashT = to.DistanceTo(me.Pos) / dashSpeed;
        }

        // --- Network: the player's Twin Rifle string (SyncPlayer) ---

        void SyncTwinRifle(NetSync s, Player p)
        {
            s.Byte(ref p.TwinShots);
            s.Float(ref p.TwinReload);
        }
    }

    public partial class Player
    {
        public byte TwinShots;         // Twin Rifle: bursts begun since the reload (replicated; TwinRifle.cs)
        public float TwinReload;       // Twin Rifle: seconds of the reload left, 0 when it isn't reloading (replicated)
        public int TwinLeft;           // host: rounds of the running burst still to go
        public float TwinT, TwinGap;   // host: until the next of them, and from one to the next
    }
}
