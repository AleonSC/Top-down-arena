using System;
using System.Collections.Generic;

namespace Arena
{
    /// The Fireball and its variants, the Waterball and the Earthball (ElementBalls.cs), as charge weapons
    /// (Docs/Mockups/fireball-rework.html):
    ///   - Fire (WeaponDef.Charge): a tap throws a small, fast ball, BallRecover apart, so clicking fast spams them; holding
    ///     grows the ball at your staff tip (BallFullDraw to full): bigger (BallScale), slower, longer-lived and up to
    ///     BallFullDmg times harder. Its burn, soak, stun and rubble grow with it. From BallBurstFrom charge a Fireball bursts
    ///     where it burns out (FireBurstR0/R1) and a Waterball splashes (WaterSplashR0/R1).
    ///   - Alt, the Lob: BallLob.cs.
    /// Every game sees the ball's size: Bullet.Charge goes in Msg.Spawn. Look: Game/BallOrbitLook.cs, Game/BallChargeLook.cs.
    public partial class Game
    {
        public const float BallFullDraw = 1.2f;    // s held to a full ball (fire-rate upgrades shorten it)
        public const float BallRecover = 0.2f;     // s between balls (a tap is a shot; fire-rate upgrades shorten it)
        public const float BallFullDmg = 7.5f;     // a full ball hits this many times as hard as a tap
        public const float BallFullSpeed = 0.65f;  // and flies this much as fast
        public const float BallFullLife = 1.75f;   // for this much longer
        public const float BallScaleTap = 0.6f, BallScaleFull = 2f;  // its size against the Defs row (a Fireball: radius 9 to 30)
        public const float BallBurstFrom = 0.5f;   // charged at least this much: the Fireball bursts, the Waterball splashes where it ends
        public const float FireBurstR0 = 45f, FireBurstR1 = 90f, FireBurstShare = 0.5f;      // the burst's radius at half and full charge, and its share of the ball's damage
        public const float WaterSplashR0 = 55f, WaterSplashR1 = 100f, WaterSplashShare = 0.3f;
        public const float BallBurnTap = 0.5f, BallBurnFull = 2f;  // the Fireball's burn against FireballBurn
        public const float WetTap = 2f, WetFull = 6f;              // s of wet a Waterball leaves
        public const float StunTap = 0.25f, StunFull = 1.6f;       // s the Earthball stuns (halved on heavies, a quarter on bosses)
        public const float RubbleTap = 50f, RubbleFull = 130f;     // the Earthball's rubble radius

        public static bool IsBall(WeaponId w) => w == WeaponId.Fireball || w == WeaponId.Waterball || w == WeaponId.Earthball;
        public static bool IsBallShot(byte kind) => kind == Defs.FireballShot || kind == Defs.WaterballShot || kind == Defs.EarthballShot;
        public static byte BallShotOf(WeaponId w) => w == WeaponId.Waterball ? Defs.WaterballShot : w == WeaponId.Earthball ? Defs.EarthballShot : Defs.FireballShot;
        public static float BallScale(float c) => BallScaleTap + (BallScaleFull - BallScaleTap) * MathX.Clamp01(c);
        static float Lerp(float a, float b, float t) => a + (b - a) * MathX.Clamp01(t);

        /// A ball's charge (0 a tap, 1 full) and the size it gives: on the host when it's fired, on clients from Msg.Spawn.
        static void SetBallCharge(Bullet b, float c)
        {
            b.Charge = MathX.Clamp01(c);
            b.Radius *= BallScale(b.Charge);
            if (b.Sent != null)
                b.Sent.Charge = b.Charge;  // (host: it goes out in Msg.Spawn)
        }

        /// Host: Fire with a ball weapon, charged by how long it was held (p.BowShotDraw), and `extra` more fanned out.
        void FireBall(Player p, WeaponDef w, float aim, V2 muzzle, float dmg, int extra)
        {
            float c = BowCharge(p, p.BowShotDraw);
            byte kind = BallShotOf(w.Id);
            float speed = w.Speed * Lerp(1f, BallFullSpeed, c), life = w.Life * Lerp(1f, BallFullLife, c);
            float hit = w.Damage * dmg * Lerp(1f, BallFullDmg, c);
            V2 at = muzzle + V2.FromAngle(aim) * (Defs.BulletRadius(kind) * BallScale(c) * 0.5f);  // a big ball leaves from in front of the staff
            for (int i = 0; i <= extra; i++)
            {
                var vel = V2.FromAngle(Fanned(aim, i, extra + 1, 0.22f)) * speed;
                if (kind == Defs.EarthballShot)
                {
                    var b = SpawnBullet(kind, at, vel, 0f, life, hit, p.Id);  // it stops on the first enemy (unless Piercing Rounds carry it on)
                    SetBallCharge(b, c);
                    b.Splash = Lerp(RubbleTap, RubbleFull, c) * AreaMult(p);
                }
                else
                {
                    // It passes through everything already, so Piercing Rounds roll it farther instead (15% a stack).
                    var b = SpawnBullet(kind, at, vel, 0f, life * PierceReach(p), hit, p.Id);
                    SetBallCharge(b, c);
                    b.Pierce += 99;
                    if (kind == Defs.FireballShot)
                        BallIgnite(b, p, dmg);
                }
            }
        }

        /// The Fireball's burn, scaled by its charge (Wildfire: hotter, longer).
        void BallIgnite(Bullet b, Player p, float dmg)
        {
            b.Ignite = FireballBurn * dmg * Lerp(BallBurnTap, BallBurnFull, b.Charge) * p.Stats.FireballBurnMult;
            b.IgniteBonus = p.Stats.FireballBurnBonus;
        }

        /// The Earthball's stun: by its charge, shorter on heavies and bosses.
        static float EarthStunOf(Bullet b, Enemy e)
        {
            return Lerp(StunTap, StunFull, b.Charge) * (e.Def.IsBoss ? 0.25f : e.Def.Heavy ? 0.5f : 1f);
        }

        readonly List<Bullet> ballEnds = new List<Bullet>();

        /// Host, after MoveBullets' loop: the balls that ended (bursts, splashes).
        void SettleBalls()
        {
            foreach (var b in ballEnds)
                BallEnd(b);
            ballEnds.Clear();
        }

        /// Host: a ball's life ran out (MoveBullets).
        void BallEnd(Bullet b)
        {
            Player p;
            Players.TryGetValue(b.Owner, out p);
            float area = p != null ? AreaMult(p) : 1f, c = b.Charge;
            var col = Defs.BulletColor(b.Kind);
            if (c < BallBurstFrom || b.Kind == Defs.EarthballShot)
            {
                BroadcastFx(FxKind.BallBurst, b.Pos, new V2(b.Kind, c), col, b.Radius, 0.35f, Sfx.None);  // it burns out, runs off, crumbles
                return;
            }
            float f = (c - BallBurstFrom) / (1f - BallBurstFrom);
            bool fire = b.Kind == Defs.FireballShot;
            float r = (fire ? Lerp(FireBurstR0, FireBurstR1, f) : Lerp(WaterSplashR0, WaterSplashR1, f)) * area;
            float dmg = b.Dmg * (fire ? FireBurstShare : WaterSplashShare);
            foreach (var e in FoesInCircle(b.Pos, r, by: b.Owner))
            {
                HurtEnemy(e, dmg, b.Owner);
                if (fire)
                {
                    e.BurnT = Math.Max(e.BurnT, FlameBurnTime + b.IgniteBonus);
                    e.BurnDps = Math.Max(e.BurnDps, b.Ignite);
                    e.BurnBy = b.Owner;
                }
                else
                    e.WetT = Math.Max(e.WetT, Lerp(WetTap, WetFull, c));
            }
            BroadcastFx(FxKind.BallBurst, b.Pos, new V2(b.Kind, c), col, r, BallLobFxTime, fire ? Sfx.Explode : Sfx.WaterballBurst);
            PropBlast(b.Pos, r, b.Owner);
        }
    }
}
