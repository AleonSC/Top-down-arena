using System.Collections.Generic;
using System;

namespace Arena
{
    /// The Soldier DPS's third weapon (the lobby's 3rd key), the Twin Pistols: a pistol in each hand (Docs/TwinPistolsRework.md).
    ///   Fire: Juggler. One gun keeps shooting while the other (Player.TpSide) is tossed up, spinning; then both shoot, and the other one goes up.
    ///         - TpShots rounds a turn, TpGap apart (Player.TpStep counts them): six from the gun in hand, one from the one just caught, one from the other.
    ///         - The toss (Player.TpToss, s left of it) goes up right behind the turn's first round. In the air the gun shoots by itself: TpTossRounds
    ///           rounds, each at whoever is nearest to where it points, within TpTossReach px of you and in sight; nobody there, nothing.
    ///         - Letting go stops the hand, not the toss; the turn goes on where it was, or from the top after TpRest s.
    ///   Alt:  Downpour (Downpour.cs).
    ///   Each extra projectile (Multishot): one more round a shot, fanned TpFan apart, TpTossExtra more from the air and PourExtra more in Downpour.
    /// The look is Game/Views/Models/PistolMoves.cs (3D) and Game/TwinPistolsLook.cs.
    public partial class Game
    {
        /// Its entry (SoldierWeapons, Soldier.cs): its numbers, its place in the lobby and its text.
        static WeaponDef TwinPistolsDef() => new WeaponDef
        {
            Damage = 14f, FireInterval = TpTurn / TpShots, Speed = 780f, Life = 0.8f, BotRange = 380f,
            Id = WeaponId.TwinPistols, Kit = Kit.Soldier, Role = Role.Dps, Choice = 2, Sound = Sfx.TwinPistolsShot,
            Fire = (g, p, aim, dir, muzzle, dmg, extra) => g.FireTwinPistols(p, aim, dmg, extra),
            BotAlt = TwinPistolsBotAlt,
            Name = "Twin Pistols",
            Desc = "Primary Fire: Juggler. One gun shoots while the other spins in the air, shooting whoever is close.\n\nAlternative Fire: Downpour. Leap over them, both guns straight down.",
            ExtraDesc = "+1 round a shot, fanned a little, 5 more from the gun in the air, 7 more in Downpour",
        };

        public const float TpSpread = 0.026f;          // radians either side of your aim (3° in all)
        public const float TpGunGap = 11f;             // each gun's distance from your middle, sideways
        public const float TpMuzzleOut = 22f;          // how far past your edge the muzzles are
        public const float TpFan = 0.07f;              // Multishot's extra rounds fan out this far apart (radians)
        public const int TpShots = 8, TpHandShots = 6;
        public const float TpTurn = 0.92f;             // s a turn takes
        static readonly float[] TpGap = { 0.1f, 0.1f, 0.1f, 0.1f, 0.1f, 0.21f, 0.08f, 0.13f };  // s after each of a turn's rounds
        public const float TpTossLead = 0.03f, TpTossTime = 0.56f;   // s after the first round it leaves the hand, and in the air
        public const float TpTossSpin = 2.6f;          // turns it makes up there
        public const int TpTossRounds = 10, TpTossExtra = 5;
        public const float TpTossFrom = 0.1f, TpTossFor = 0.36f;     // s after it leaves the hand, and for how long, it shoots
        public const float TpTossShare = 0.8f;         // of a round's damage
        public const float TpTossReach = 130f, TpTossOver = 45f;     // px from you; how much farther its rounds fly
        public const float TpRest = 1f;
        const float TpRoundR = 4f;

        /// Which gun (0 left, 1 right) fires round `step` of a turn that tosses gun `side`.
        public static int TpGunOf(int side, int step) => step == TpHandShots ? side : side ^ 1;

        /// How long `p`'s tossed gun has been in the air, s (its own clock: it runs with your fire rate); under 0: in the hand.
        public static float TpAir(Player p) => p.TpToss > 0f ? TpTossTime - p.TpToss : -1f;

        /// Which way (radians) gun `gun` points, `air` s into its toss, thrown up by someone aiming along `aim`.
        public static float TpTossAim(float aim, int gun, float air) => aim + (gun == 1 ? 1f : -1f) * MathX.Clamp01(air / TpTossTime) * TpTossSpin * 2f * MathX.Pi;

        /// Is this Twin Pistols round from the gun in the air? (They don't live as long; every game knows a shot's life.)
        public static bool TpFromAir(Bullet b) => b.Life0 < 0.35f;

        /// Where gun `gun` (0 left, 1 right) holds its muzzle, aiming along `aim`.
        public static V2 TpMuzzle(Player p, float aim, int gun)
        {
            V2.Axes(aim, out V2 v, out V2 side);
            return p.Pos + v * (p.Def.BodyR + TpMuzzleOut) - side * ((gun == 1 ? 1f : -1f) * TpGunGap);  // (side is your left)
        }

        /// FireVolley: one gun's round.
        void FireTwinPistols(Player p, float aim, float dmg, int extra)
        {
            V2 from = TpMuzzle(p, aim, TpGunOf(p.TpSide, p.TpStep));
            if (ActiveLayout != null && SegBlocked(ActiveLayout, p.Pos, from, 0f))
                from = p.Pos + V2.FromAngle(aim) * p.Def.BodyR;  // a gun pushed into a wall fires from your edge
            float a = aim + Rand(-TpSpread, TpSpread);
            for (int k = 0; k <= extra; k++)  // (Multishot: more rounds, fanned a little)
            {
                float fan = k == 0 ? 0f : (k % 2 == 1 ? 1f : -1f) * TpFan * ((k + 1) / 2);
                var b = SpawnBullet(Defs.DpsShot, from, V2.FromAngle(a + fan) * p.Weapon.Speed, 0f, p.Weapon.Life, p.Weapon.Damage * dmg, p.Id);
                b.Radius = TpRoundR * p.Stats.ShotSizeMult;  // Magnum Rounds
            }
        }

        /// FirePlayer, after the volley: the first round of a turn throws the other gun up, the last one hands the turn over.
        void TwinPistolsFired(Player p)
        {
            float gap = TpGap[p.TpStep];
            p.TpIdle = 0f;
            if (p.TpStep == 0)
            {
                p.TpToss = TpTossTime + TpTossLead;
                p.TpAirShots = 0;
            }
            else if (p.TpStep == TpHandShots - 1)
                gap = Math.Max(gap, p.TpToss + 0.1f);  // (it has to come down first)
            if (++p.TpStep >= TpShots)
            {
                p.TpStep = 0;
                p.TpSide ^= 1;
            }
            p.FireCd = gap / FireRate(p) - 0.5f / 60f;  // (the nearest tick, not the next one)
        }

        /// Host, every tick: the gun in the air, Downpour, and its cooldown.
        void TickTwinPistols(Player p, float dt)
        {
            p.TpCd = Math.Max(0f, p.TpCd - dt);
            if (p.Weapon.Id != WeaponId.TwinPistols || p.Downed || p.StunT > 0f)
            {
                p.TpToss = p.TpPour = 0f;
                p.TpStep = 0;
                return;
            }
            string src = CreditTo("weapon");
            if (p.TpPour > 0f)
                TickDownpour(p, dt);
            if ((p.TpIdle += dt) > TpRest)
                p.TpStep = 0;
            if (p.TpToss > 0f)
            {
                p.TpToss = Math.Max(0f, p.TpToss - dt * FireRate(p));
                float air = TpTossTime - p.TpToss;
                int rounds = TpTossRounds + TpTossExtra * ExtraShots(p);
                while (p.TpAirShots < rounds && air >= TpTossFrom + TpTossFor * p.TpAirShots / rounds)
                {
                    p.TpAirShots++;
                    TpTossShot(p, TpTossAim(p.Aim, p.TpSide, air));
                }
            }
            dmgSrc = src;
        }

        /// The gun in the air shoots at whoever is nearest to the way it points.
        void TpTossShot(Player p, float way)
        {
            Enemy at = null;
            float best = 99f;
            foreach (var e in FoesInCircle(p.Pos, TpTossReach, p.Pos, p.Id))
            {
                float off = Math.Abs(MathX.WrapPi((e.Pos - p.Pos).Angle - way));
                if (off < best)
                {
                    best = off;
                    at = e;
                }
            }
            if (at == null)
                return;
            var w = p.Weapon;
            firingWeapon = true;
            var b = SpawnBullet(Defs.DpsShot, p.Pos, AwayFrom(at.Pos, p.Pos, V2.FromAngle(p.Aim)) * w.Speed, 0f, (TpTossReach + TpTossOver) / w.Speed, w.Damage * TpTossShare * p.Stats.DmgMult, p.Id);
            b.Radius = TpRoundR * p.Stats.ShotSizeMult;
            firingWeapon = false;
        }

        // --- Network: the player's Twin Pistols fields (SyncPlayer) ---

        void SyncTwinPistols(NetSync s, Player p)
        {
            s.Byte(ref p.TpSide);  // the Twin Pistols
            s.Byte(ref p.TpStep);
            s.Float(ref p.TpToss);
            s.Float(ref p.TpPour);
            s.Float(ref p.TpCd);
        }
    }

    public partial class Player
    {
        public byte TpSide;        // Twin Pistols: the gun this turn throws up, 0 left, 1 right (replicated; TwinPistols.cs)
        public byte TpStep;        // Twin Pistols: rounds fired this turn (replicated)
        public float TpToss;       // Twin Pistols: s until the gun in the air is caught (replicated)
        public float TpPour, TpCd; // Twin Pistols: s of Downpour left, and until the key works again (replicated; Downpour.cs)
        public float TpIdle;       // host: s since the last round
        public int TpAirShots;     // host: rounds fired from the air this toss
        public int TpPourShots;    // host: rounds of this Downpour
        public System.Collections.Generic.Dictionary<int, int> TpPoured;  // host: how many each enemy took of it
    }
}
