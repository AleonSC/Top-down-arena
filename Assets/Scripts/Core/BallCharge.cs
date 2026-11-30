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
    ///   - Alt (Msg.WeaponDash, WeaponAlt.BallSwirl), the Swirl: the ball you're holding (at least SwirlMin charged) whips
    ///     once round you (SwirlR out, SwirlT long, following you), hitting each enemy it passes once and eating enemy shots,
    ///     then bursts into sparks. A Fireball's leaves a Ring of Fire (ZoneKind.RingOfFire) that burns whoever crosses it;
    ///     a Waterball's shoves everyone out (SwirlShove) and soaks them; an Earthball's stuns them (SwirlStun) and crumbles.
    ///     SwirlCd to cool down (host: Player.SwirlReadyAt on the host clock; your own screen: swirlLocalCd).
    /// Every game sees the ball's size: Bullet.Charge and Bullet.Swirl go in Msg.Spawn. Look: Game/BallChargeLook.cs.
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
        public const float SwirlR = 86f, SwirlT = 0.5f, SwirlCd = 3f, SwirlMin = 0.35f;
        public const float SwirlShove = 120f, SwirlStun = 0.5f;
        public const float RingOfFireTime = 1.5f, RingOfFireDps = 8f, RingOfFireBand = 8f;  // the Fireball Swirl's ring: s, burn a second, px either side of the ring that catch fire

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

        /// A swirling ball: it orbits its owner from this angle (on clients worked out from its Vel, the way round it goes).
        static void SetSwirl(Bullet b, float a0)
        {
            b.Swirl = true;
            b.SwirlA0 = a0;
            if (b.Sent != null)
                b.Sent.Swirl = true;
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

        /// The Earthball's stun: by its charge (or the Swirl's), shorter on heavies and bosses.
        static float EarthStunOf(Bullet b, Enemy e)
        {
            float s = b.Swirl ? SwirlStun : Lerp(StunTap, StunFull, b.Charge);
            return s * (e.Def.IsBoss ? 0.25f : e.Def.Heavy ? 0.5f : 1f);
        }

        // --- The Swirl (Alt) ---

        /// Host: the Swirl, if it is ready. `arg.X` is the ball's charge when Alt was pressed (0 with nothing held).
        void HostBallSwirl(Player p, V2 arg)
        {
            if (!IsBall(p.Weapon.Id) || p.Downed || p.StunT > 0f || hostClock < p.SwirlReadyAt || State == MatchState.GameOver)
                return;
            p.SwirlReadyAt = hostClock + SwirlCd - 0.1f;  // (a little slack for the shooter's own timer)
            float c = Math.Max(SwirlMin, MathX.Clamp01(Finite(arg.X) ? arg.X : 0f));
            var w = p.Weapon;
            byte kind = BallShotOf(w.Id);
            float dmg = p.Stats.DmgMult, hit = w.Damage * dmg * Lerp(1f, BallFullDmg, c);
            int n = 1 + ExtraShots(p);  // Barrage: more balls, spaced round the loop
            for (int i = 0; i < n; i++)
            {
                float a0 = p.Aim + MathX.Tau * i / n;
                V2 vel = V2.FromAngle(a0 + MathX.Pi / 2f) * (MathX.Tau * SwirlR / SwirlT);
                var b = SpawnBullet(kind, p.Pos + V2.FromAngle(a0) * SwirlR, vel, 0f, SwirlT, hit, p.Id);
                SetBallCharge(b, c);
                SetSwirl(b, a0);
                b.Swept = new HashSet<int>();
                b.Pierce = 999;
                b.Splash = 0f;
                if (kind == Defs.FireballShot)
                    BallIgnite(b, p, dmg);
            }
            BroadcastSound(w.Sound);
        }

        float swirlLocalCd;  // your own game: until the Swirl is ready again
        public float SwirlLocalCd => swirlLocalCd;

        /// Your own game: Alt with a ball weapon. Swirls the ball you're holding (the draw ends). True when it sent something.
        bool LocalBallSwirl(Player me, bool pressed, float dt)
        {
            swirlLocalCd = Math.Max(0f, swirlLocalCd - dt);
            if (!pressed || !IsBall(me.Weapon.Id) || swirlLocalCd > 0f)
                return false;
            swirlLocalCd = SwirlCd;
            var arg = new V2(bowDraw >= 0f ? BowCharge(me, bowDraw) : 0f, 0f);
            bowDraw = -1f;  // the ball in your hand goes round
            bowCd = BallRecover / FireRate(me);
            me.DrawT = 0f;
            if (IsHost)
                HostWeaponDash(MyId, WeaponAlt.BallSwirl, arg);
            else
            {
                var w = Proto.Begin(Msg.WeaponDash);
                w.Write(WeaponAlt.BallSwirl);
                w.Write(arg);
                session.SendToHost(Proto.End(w));
            }
            return true;
        }

        /// MoveBullets, every game: a swirling ball goes round its owner instead of flying. True: it was moved here.
        bool SwirlStep(Bullet b, float dt)
        {
            if (!b.Swirl)
                return false;
            Player o;
            if (!Players.TryGetValue(b.Owner, out o))
                b.Life = 0f;
            b.Life -= dt;
            if (o != null)
            {
                float k = 1f - MathX.Clamp01(b.Life / Math.Max(0.01f, b.Life0));
                V2 np = o.Pos + V2.FromAngle(b.SwirlA0 + MathX.Tau * k) * SwirlR;
                if (dt > 0f)
                    b.Vel = (np - b.Pos) * (1f / dt);
                b.Pos = np;
            }
            if (IsHost && b.Life > 0f)
                foreach (var s in Bullets.Values)
                    if (Defs.IsEnemyShot(s.Kind) && s.Pos.CloserThan(b.Pos, b.Radius + s.Radius))
                        swirlEaten.Add(s.Id);  // it eats the enemy shots it passes through (after the loop)
            if (b.Life <= 0f)
            {
                scratchIds.Add(b.Id);
                if (IsHost)
                    ballEnds.Add(b);
            }
            return true;
        }

        readonly List<int> swirlEaten = new List<int>();
        readonly List<Bullet> ballEnds = new List<Bullet>();

        /// Host, after MoveBullets' loop: the enemy shots the Swirls ate, and the balls that ended (bursts, splashes, rings).
        void SettleBalls()
        {
            foreach (int id in swirlEaten)
            {
                Bullet s;
                if (!Bullets.TryGetValue(id, out s))
                    continue;
                KillBullet(id);
                AddFx(FxKind.Ring, s.Pos, Defs.BulletColor(s.Kind), 8f, 0.2f);
            }
            swirlEaten.Clear();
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
            if (b.Swirl)
            {
                if (b.Kind == Defs.FireballShot && p != null)
                {
                    var ring = AddZone(ZoneKind.RingOfFire, p, p.Pos, SwirlR, RingOfFireTime);
                    ring.Origin = new V2(b.Ignite, b.IgniteBonus);  // (host: the burn it sets)
                }
                BroadcastFx(FxKind.BallBurst, b.Pos, new V2(b.Kind, c), col, b.Radius, 0.45f, Sfx.None);
                return;
            }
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
            BroadcastFx(FxKind.BallBurst, b.Pos, new V2(b.Kind, c), col, r, 0.55f, fire ? Sfx.Explode : Sfx.WaterballBurst);
            PropBlast(b.Pos, r, b.Owner);
        }

        /// The Ring of Fire a Fireball Swirl leaves (TickZones): whoever stands on the ring catches fire.
        void TickRingOfFire(Zone z, float dt)
        {
            float burn = z.Origin.X > 0f ? z.Origin.X : RingOfFireDps * z.DmgMult;
            foreach (var e in FoesInCircle(z.Pos, z.Radius + RingOfFireBand + 40f, by: z.Owner))
            {
                float d = e.Pos.DistanceTo(z.Pos);
                if (Math.Abs(d - z.Radius) > e.Radius + RingOfFireBand)
                    continue;
                e.BurnT = Math.Max(e.BurnT, FlameBurnTime + z.Origin.Y);
                e.BurnDps = Math.Max(e.BurnDps, Math.Max(burn, RingOfFireDps * z.DmgMult));
                e.BurnBy = z.Owner;
            }
        }

        /// WeaponDef.BotAlt (BotWeaponAlt.cs): the Swirl when enemies crowd in or shots are coming.
        static bool BallBotAlt(Game g, AltView v, float dt, bool late, ref bool firing, ref V2 aimAt)
        {
            return g.Tap(g.SwirlLocalCd <= 0f && (g.EnemiesNear(v.Me.Pos, SwirlR + 30f) >= 2 || v.Incoming > 0), 1f);
        }
    }
}
