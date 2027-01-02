using System;
using System.Collections.Generic;

namespace Arena
{
    /// Player weapons: firing volleys, the Revolver and Mender's Bow, and how far each weapon reaches.
    public partial class Game
    {
        /// Everything that speeds up firing: upgrades, Overdrive (Adrenaline Shot doesn't stack with it: the bigger wins), Counterstance.
        internal float FireRate(Player p) => p.Stats.FireRateMult * MomentumMult(p) * Math.Max(p.OverdriveT > 0f ? 2f : 1f, p.AdrenalineT > 0f ? AdrenalineFire : 1f) * (p.OverchargeT > 0f ? OverchargeFire : 1f) * (p.RushT > 0f ? StaticRushFire : 1f)  // Overcharge (StaticShock.cs), Static Rush (StaticBubble.cs)
            * (p.CounterT > 0f ? 1f + p.Stats.CounterFireRate : 1f) * (p.SurgeT > 0f ? 1f + p.Stats.SurgeRate : 1f)  // Arcane Surge
            * (OverclockOn(p) ? OverclockMult : 1f)  // an Overclock Chip (Gadgets.cs)
            * (Supplied(p) ? SupplyFire : 1f)  // a Supply Drop (SupplyDrop.cs)
            * BoilFireMult(p)  // Blood Boil (BloodBoil.cs)
            * CrFireMult(p)  // a Chakra Surge (ChakraReserves.cs)
            * WarFireMult(p)  // standing at a War Standard (WarStandard.cs)
            * OracleTempo(p);  // inside a Tortoise Oracle's circle (TortoiseOracle.cs)

        /// spread: each shot lands somewhere within this many radians of your aim.
        void FirePlayer(Player p, float spread = 0f)
        {
            // Each extra projectile (Multishot) upgrades the weapon in its own way.
            int extra = ExtraShots(p);
            FireFanned(p, p.Aim + (spread > 0f ? Rand(-spread, spread) : 0f), extra);
            if (p.Weapon.Id == WeaponId.TwinPistols)
                TwinPistolsFired(p);  // Juggler's next step (TwinPistols.cs)
            if (p.Weapon.Id == WeaponId.RiotRepeater && extra > 0)
            {
                // 1 + extra balls close together, then a longer pause.
                p.EchoLeft = extra;
                p.EchoGap = p.EchoT = 0.1f;
                p.FireCd *= 1f + 0.6f * extra;
            }
            firingWeapon = false;
        }

        readonly List<int> flakScratch = new List<int>();  // (PopShots)

        /// A flak airburst: the Flak Mount's Return Fire (SoldierCallings.cs) and the Land Mine (Gadgets.cs). The Flak Cannon's own: FlakBlow (FlakCannon.cs).
        void FlakAirburst(Bullet b)
        {
            foreach (var e in FoesInCircle(b.Pos, b.Splash, b.Pos, by: b.Owner))
            {
                HurtEnemy(e, b.Dmg, b.Owner);
                OnBulletHit(b, e);
            }
            PopShots(b.Pos, b.Splash);
            GateLockBlast(b.Pos, b.Splash, b.Owner);  // Warden.cs
            BroadcastFx(FxKind.Boom, b.Pos, Defs.BulletColor(Defs.FlakShell), b.Splash, 0.3f, Sfx.Explode);
            BroadcastFx(FxKind.Ring, b.Pos, Rgba.White, b.Splash * 1.15f, 0.2f, Sfx.None);
        }

        /// Flak destroys the enemy shots within `r` of `at` (red aimed ones get through).
        void PopShots(V2 at, float r)
        {
            var shot = flakScratch;
            shot.Clear();
            foreach (var o in Bullets.Values)
                if (Defs.IsEnemyShot(o.Kind) && !Defs.Unblockable(o.Kind) && o.Pos.CloserThan(at, r + o.Radius))
                    shot.Add(o.Id);
            foreach (int id in shot)
            {
                var o = Bullets[id];
                AddFx(FxKind.Spark, o.Pos, Defs.BulletColor(o.Kind), 8f, 0.25f);
                KillBullet(id);
            }
        }

        /// Barrage: the volley, plus a copy per stack fanned out to alternating sides (8 degrees apart).
        void FireFanned(Player p, float aim, int extra)
        {
            if (p.Weapon.Melee)
            {
                // One swing; each Barrage stack throws a sword wave instead of another swing.
                FireVolley(p, aim, extra);
                firingWeapon = true;
                FireKnightWaves(p, aim);
                firingWeapon = false;
                return;
            }
            if (p.Weapon.Id == WeaponId.ArcLightning || p.Weapon.Id == WeaponId.WolfWhistle)
            {
                FireVolley(p, aim, extra);  // Barrage adds more tags or a wolf instead (Hemomancer.cs, Minions.cs, WolfWhistle.cs)
                return;
            }
            if (p.Weapon.Id == WeaponId.GoreMortar || p.Weapon.Id == WeaponId.Implosion || p.Weapon.Id == WeaponId.HoneybeeStaff)
            {
                FireVolley(p, aim, extra + p.Stats.Fan);  // no direction to fan in: each copy is another implosion (or another bee, or more in the Gore Mortar's shell)
                return;
            }
            for (int v = 0; v <= p.Stats.Fan; v++)
            {
                volleyShare = v == 0 ? 1f : BarrageCopyDamage;  // Barrage's fanned copies hit softer than the shot itself
                FireVolley(p, aim + (v == 0 ? 0f : (v % 2 == 1 ? 1f : -1f) * 0.14f * ((v + 1) / 2)), extra);
            }
            volleyShare = 1f;
        }

        /// Barrage: each fanned copy deals this share of the shot's damage (was full damage before the Oct 2026 pass;
        /// copies multiplied every other upgrade).
        public const float BarrageCopyDamage = 0.6f;
        float volleyShare = 1f;  // set while a Barrage copy fires

        /// Extra projectiles from upgrades.
        public int ExtraShots(Player p) => p.Stats.ExtraShots
            + (p.OverdriveT > 0f && Mastered(p, AbilityId.Overdrive) ? 1 : 0);

        // --- Mender's Bow: hold to draw, release to fire ----------------------------------

        public const float BowMinDraw = 0.15f;   // a quick tap still looses a weak arrow (drawn this far)
        public const float BowRecover = 0.25f;   // after a shot, the next draw starts this much later
        public const float BowDrawSlow = 0.85f;  // move speed while drawing

        public float BowFull(Player p) => p.Weapon != null && p.Weapon.Id == WeaponId.ArcLightning ? ArcTagGap(p) * ArcTagMax(p) + 0.05f  // Arc Lightning: every tag in (ArcLightning.cs)
            : p.Weapon != null && IsBall(p.Weapon.Id) ? BallFullDraw / FireRate(p)  // the Fireball and its variants (BallCharge.cs)
            : p.Weapon != null && p.Weapon.Id == WeaponId.AirCannon ? AirFullDraw / FireRate(p)  // (AirCannon.cs)
            : p.Weapon != null && p.Weapon.Id == WeaponId.WolfWhistle ? WhistleFull(p)  // (every mark out: WolfWhistle.cs)
            : p.Weapon != null && p.Weapon.Id == WeaponId.ImpCaller ? ImpSnapHold / FireRate(p)  // (the finger snap: ImpCaller.cs)
            : (p.Weapon != null && p.Weapon.Id == WeaponId.Railgun ? RailFullDraw : p.Weapon != null && p.Weapon.Id == WeaponId.Railspike ? SpikeFull : BowFullDraw) / FireRate(p) * (p.Weapon != null && p.Weapon.Id == WeaponId.MendersBow ? p.Stats.BowDrawMult : p.Weapon != null && p.Weapon.Id == WeaponId.ArcLightning ? p.Stats.ArcChargeMult : p.Weapon != null && p.Weapon.Id == WeaponId.Railspike ? p.Stats.SpikeChargeMult : 1f);  // (Capacitors: SoldierCallings.cs)  // (Steady Draw, Static Field)  // (Steady Draw: sooner)

        /// Weapons you hold to charge and let go to fire: the Mender's Bow, the Railgun, the Golem Staff's boulder, Arc Lightning, the Imp Caller, the Wolf Whistle and the Air Cannon.
        public static bool ChargeWeapon(WeaponId w) => Defs.WeaponOf(w).Charge;  // (WeaponDef.Charge)

        /// 0 for a tap, 1 at full draw.
        public float BowCharge(Player p, float draw) => MathX.Clamp01((draw - BowMinDraw) / Math.Max(0.01f, BowFull(p) - BowMinDraw));

        /// After a shot, the next draw starts this much later: a ball weapon's taps are its spam (BallCharge.cs).
        static float BowRecoverOf(Player p) => IsBall(p.Weapon.Id) ? BallRecover : p.Weapon.Id == WeaponId.ImpCaller ? ImpThrowGap : p.Weapon.Id == WeaponId.WolfWhistle ? WhistleRest : p.Weapon.Id == WeaponId.AirCannon ? p.Weapon.FireInterval : BowRecover;

        /// Its draw starts at the press even while the last shot recovers: let go too soon, it fires when it's ready, so no tap is lost (the balls, the Air Cannon).
        static bool DrawsEarly(WeaponId w) => IsBall(w) || w == WeaponId.AirCannon;

        /// How fast you move while holding a charge (the Air Cannon doesn't slow you).
        float DrawSlow(Player me) => bowDraw >= 0f && me.Weapon.Id != WeaponId.AirCannon ? BowDrawSlow : 1f;

        public bool BowPerfect(Player p, float draw) => draw >= BowFull(p) && draw <= BowFull(p) + BowPerfectWindow;

        /// The host fires a bow shot when the shooter's release arrives (with how long they drew).
        void TickBow(Player p)
        {
            if (p.BowRelease <= 0f || State == MatchState.GameOver)
                return;
            p.BowShotDraw = p.BowRelease;
            p.BowShotFocus = p.BowFocus && p.Weapon.Id == WeaponId.MendersBow;
            p.BowRelease = 0f;
            p.BowFocus = false;
            if (!p.RepelPull)  // (the Air Cannon's Undertow: no blast while it pulls)
                FirePlayer(p);
        }

        // Local draw state for this machine's player (the shooter measures the draw).
        float bowDraw = -1f, bowCd;

        /// Your own draw: starts when you hold fire (once the last shot has recovered); letting go fires.
        /// Returns the draw time on the frame you let go, else 0.
        /// Your own charge weapon's releases, counted, with the last one's weapon and charge (0 a tap, 1 full), for the
        /// charge camera's kick (Game/ChargeCameraFx.cs). Local only.
        public int ChargeReleases { get; private set; }
        public WeaponId ChargeLastWeapon { get; private set; }
        public float ChargeLastCharge { get; private set; }

        float LocalBow(Player me, bool firing, float dt)
        {
            bowCd -= dt;
            float release = 0f;
            bowFocusOut = false;
            if (!ChargeWeapon(me.Weapon.Id) || me.Downed || me.ParryActive || me.StunShots > 0 || BoltOn(me) || me.RepelPull)
                bowDraw = -1f;  // the shield (or going down, or Living Bolt: Fire is its ricochet, or the Undertow) cancels a draw
            else if (firing && !(me.Weapon.Id == WeaponId.ImpCaller && bowDraw >= BowFull(me)))  // (the Imp Caller's snap goes by itself when it's held long enough)
            {
                if (bowDraw < 0f && (bowCd <= 0f || DrawsEarly(me.Weapon.Id)))
                    bowDraw = 0f;  // (a ball weapon's click starts at once: it waits for the recovery when let go, below)
                if (bowDraw >= 0f)
                    bowDraw += dt;
            }
            else if (bowDraw >= 0f && !(DrawsEarly(me.Weapon.Id) && bowCd > 0f))  // a ball weapon's tap let go too soon fires when it's ready (BallCharge.cs)
            {
                bowFocusOut = BowInZone(me, bowDraw);  // let go in the Focus bar's zone: a Focus shot (MendersBow.cs)
                NoteBowRelease(me, bowDraw);
                ChargeReleases++;  // (the charge camera, Game/ChargeCameraFx.cs)
                ChargeLastWeapon = me.Weapon.Id;
                ChargeLastCharge = BowCharge(me, bowDraw);
                release = Math.Min(10f, Math.Max(BowMinDraw, bowDraw));
                bowDraw = -1f;
                bowCd = BowRecoverOf(me) / FireRate(me);
            }
            me.DrawT = Math.Max(0f, bowDraw);
            return release;
        }

        /// One shot of the player's weapon, upgraded by `extra` extra projectiles: the weapon's own WeaponDef.Fire, or else its
        /// class's KitDef.Fire.
        void FireVolley(Player p, float aim, int extra)
        {
            firingWeapon = true;
            float dmg = p.Stats.DmgMult * volleyShare;
            V2 dir = V2.FromAngle(aim);
            V2 muzzle = p.Pos + dir * p.Def.BodyR;
            var w = p.Weapon;  // its Speed, Life and Damage (Defs)
            (w.Fire ?? Classes.Get(w.Kit).Fire)?.Invoke(this, p, aim, dir, muzzle, dmg, extra);
            firingWeapon = false;
        }

        /// The Training Pistol's Fire (Training.cs): one plain round.
        internal void FirePlainRound(Player p, V2 dir, V2 muzzle, float dmg)
        {
            var w = p.Weapon;
            SpawnBullet(Defs.DpsShot, muzzle, dir * w.Speed, 0f, w.Life, w.Damage * dmg, p.Id);
        }

        /// How far the player's weapon reaches from their centre right now: its WeaponDef.Range, or a swing's reach, or a
        /// shot's speed times its lifetime (with Velocity Rounds) plus the muzzle offset, from the weapon's numbers in Defs
        /// (the firing code reads the same ones; SimTest checks it against real shots). The aim line uses it.
        public float WeaponRange(Player p)
        {
            if (p.StunShots > 0)
                return StunGunRange(p);  // StunGun.cs
            int x = ExtraShots(p);
            var w = p.Weapon;
            if (w.Range != null)
                return w.Range(this, p, w, x);
            if (w.Melee)
                return MeleeReach(p, w.Reach + w.Grow * x);
            return p.Def.BodyR + w.Speed * w.Life * (1f + w.Grow * x) * p.Stats.ShotSpeedMult;
        }

        /// The charge of your own draw in progress (0 for anyone else, or with no draw): where a charged weapon's range sits.
        internal float LiveDraw(Player p) => p.Id == MyId && bowDraw >= 0f ? BowCharge(p, bowDraw) : 0f;

        /// WeaponDef.Range of the gust and stream weapons (Flamethrower, Water Gun, Gale Gun): the lead shot's reach.
        static float StreamRange(Game g, Player p, WeaponDef w, int x) => p.Def.BodyR + w.Speed * w.Life * (1f + w.Grow * x) * p.Stats.ShotSpeedMult * PierceReach(p);

        /// On hit, the bullet throws `n` fragments: out to the sides, or all around.
        static void SetFrags(Bullet b, int n, byte kind, float dmg, float speed, float life, float splash, bool sideways)
        {
            b.Frags = n;
            b.FragKind = kind;
            b.FragDmg = dmg;
            b.FragSpeed = speed;
            b.FragLife = life;
            b.FragSplash = splash;
            b.FragSideways = sideways;
        }

        bool firingWeapon;  // set while a player's weapon fires, to tag gun shots for accuracy
    }
}
