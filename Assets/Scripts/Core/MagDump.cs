using System;

namespace Arena
{
    /// The Burst SMG's Alt, Mag Dump (Docs/BurstSmgRework.md; Msg.WeaponDash, WeaponAlt.MagDump): lunge in, grab one, muzzle in the gut, the whole magazine, then a
    /// boot into the ones behind. Times are s from the press.
    ///   - MagLungeFrom: you lunge up to MagLunge px (your own game: LocalMagDump). MagGrabAt: the nearest enemy ahead within MagReach is grabbed. A light one is
    ///     held off the floor, harmless, MagHoldOut px in front of you. One too heavy for that (a boss, a Heavy, anything planted: MagRides) you ride instead: you hang on its
    ///     near side and go where it goes, its body doesn't hurt you, and a dodge lets go (your own game: LocalMagRide).
    ///   - MagRounds rounds from MagFireFrom, MagDamage each. One that would die is held up till the boot.
    ///   - MagBootAt: the boot, MagBoot, and MagOrbs health orbs out of them. A light one flies MagFar px and bowls over whoever it runs into (MagBowl each: ThrowEnemy,
    ///     OutOfAmmo.cs). One you ride takes that bowl too, in the boot, and rocks back (RockBack.cs); you flip MagFlipFar px off it, untouchable till you land.
    ///   - Nobody there: the magazine goes ahead of you as plain rounds, no boot, and the cooldown is only MagMissCd.
    ///   - A stun, a parry, going down or another weapon ends it. Holding someone slows you (MagSlow). Extra projectiles: half as much damage again each.
    /// Replicated: Player.MagT (s into it, 0 not in it), MagCd and MagGrab (who's held). Drawn in Game/Views/Models/SmgMoves.cs.
    public partial class Game
    {
        public const int MagRounds = 14, MagOrbs = 3;
        public const float MagCd = 7f, MagMissCd = 3f, MagLunge = 50f, MagLungeFrom = 0.08f, MagLungeTime = 0.14f;
        public const float MagGrabAt = 0.22f, MagReach = 78f, MagCone = 0.9f, MagHoldOut = 28f, MagEase = 0.08f, MagSlow = 0.45f;
        public const float MagFireFrom = 0.28f, MagGap = 0.037f, MagBootAt = 0.97f, MagTime = 1.35f, MagMissTime = MagFireFrom + MagRounds * MagGap + 0.1f;
        public const float MagDamage = 5f, MagBoot = 30f, MagBowl = 30f, MagFar = 168f, MagFlight = 0.45f, MagAir = 0.45f, MagStun = 0.6f, MagSpray = 0.1f;
        public const float MagRideOut = 6f, MagRideSpeed = 1100f, MagFlipFar = 135f, MagFlipTime = 0.45f;  // how far off its edge you hang, how fast you keep up; the flip off it

        float MagPower(Player p) => p.Stats.DmgMult * (1f + 0.5f * ExtraShots(p));

        /// Host: a player pressed Alt with the Burst SMG.
        void HostMagDump(Player p)
        {
            if (p.Weapon.Id != WeaponId.BurstSmg || p.Downed || p.StunT > 0f || p.SwallowT > 0f || p.ParryActive || p.MagT > 0f || p.MagCd > 0f || State == MatchState.GameOver)
                return;
            p.MagT = 0.0001f;
            p.MagCd = MagCd;
            p.MagShot = 0;
            p.MagGrab = 0;
            p.MagHad = p.MagLifts = p.MagDead = false;
            ResetBurstSmg(p);
        }

        /// Host, every tick: the ones running, and cooldowns.
        void TickMagDumps(float dt)
        {
            foreach (var p in Players.Values)
            {
                p.MagCd = Math.Max(0f, p.MagCd - dt);
                if (p.MagT <= 0f)
                    continue;
                if (p.Weapon.Id != WeaponId.BurstSmg || p.Downed || p.StunT > 0f || p.SwallowT > 0f || p.ParryActive || State == MatchState.GameOver)
                {
                    LetGoMag(p);
                    p.MagT = 0f;
                    continue;
                }
                float was = p.MagT;
                p.MagT += dt;
                string src = CreditTo("weapon");
                if (was < MagGrabAt && p.MagT >= MagGrabAt)
                    GrabMag(p);
                HoldMag(p);
                while (p.MagShot < MagRounds && p.MagT >= MagFireFrom + MagGap * p.MagShot)
                    MagRound(p);
                if (was < MagBootAt && p.MagT >= MagBootAt)
                    BootMag(p);
                dmgSrc = src;
                bool alone = p.MagGrab == 0 && p.MagT < MagBootAt;
                if (p.MagT < (alone ? MagMissTime : MagTime))
                {
                    p.FireCd = Math.Max(p.FireCd, 0.05f);
                    continue;
                }
                if (!p.MagHad)
                    p.MagCd = Math.Min(p.MagCd, MagMissCd);
                p.MagT = 0f;
            }
        }

        /// Who `p` has by the collar (null: nobody, or it's gone).
        Enemy MagHeld(Player p) => p.MagGrab != 0 && TryFoe(p.MagGrab, out var e) && e.Hp > 0f ? e : null;

        /// Too heavy to hold up, so whoever grabs it rides it (never a player's stand-in). The same on every screen.
        public static bool MagRides(Enemy e) => e.Stand == null && StaysDown(e);

        /// The nearest enemy ahead of `p` within reach; `lifts`: only one that can be picked up.
        Enemy MagNearest(Player p, bool lifts)
        {
            Enemy best = null;
            float near = MagReach;
            foreach (var e in FoesInCone(p.Pos, p.Aim, MagCone, MagReach, by: p.Id))
            {
                float d = e.Pos.DistanceTo(p.Pos) - e.Radius;
                if (d > near || !Targetable(e) || lifts && !Skewerable(e))
                    continue;
                best = e;
                near = d;
            }
            return best;
        }

        void GrabMag(Player p)
        {
            var e = MagNearest(p, true) ?? MagNearest(p, false);
            if (e == null)
                return;
            p.MagHad = true;
            p.MagLifts = Skewerable(e);
            p.MagGrab = e.Id;
            Daze(e);
            BroadcastFx(FxKind.SmgPop, e.Pos, new V2(p.Id, SmgFxGrab), SmgGreen, p.Aim, StitchFx, Sfx.SmgGrab);
        }

        /// Host, every tick: whoever is held stays ahead of you, off the floor and harmless.
        void HoldMag(Player p)
        {
            if (p.MagGrab == 0)
                return;
            var e = MagHeld(p);
            if (e == null || OffTheFloor(e) || !p.MagLifts && e.Pos.DistanceTo(p.Pos) - e.Radius > MagReach + 30f)
            {
                p.MagGrab = 0;
                return;
            }
            if (!p.MagLifts)
                return;
            V2 to = ClampToArena(p.Pos + V2.FromAngle(p.Aim) * (MagHoldOut + e.Radius), e.Radius);
            if (LayoutOn)
                to = PushOutOfSolids(to, e.Radius * 0.8f);
            e.Pos = V2.Lerp(e.Pos, to, MathX.Clamp01((p.MagT - MagGrabAt) / MagEase));
            e.AirT = e.AirMax = 0.3f;
            e.AirFrom = 0f;  // (the look has how high it is)
            e.AirRestT = 0f;
            e.KnockLeft = V2.Zero;
            e.KnockSpeed = 0f;
            Stun(e, 0.2f);
        }

        /// Host: whoever is held is put down.
        void LetGoMag(Player p)
        {
            var e = MagHeld(p);
            if (e != null && p.MagLifts)
                e.AirT = Math.Min(e.AirT, 0.08f);
            if (e != null && p.MagDead)
                e.Hp = 0f;
            p.MagGrab = 0;
            p.MagLifts = p.MagDead = false;
        }

        /// Host: `dmg` to who's held. One it would kill hangs on by a thread till the boot (not a boss, or anything planted).
        void HurtMag(Player p, Enemy e, float dmg)
        {
            if (p.MagDead)
                return;
            WeaponHurt(e, dmg, p.Id);
            if (e.Hp > 0f || e.Def.IsBoss || e.Stand != null || e.Def.Speed <= 0f)
                return;
            e.Hp = 1f;
            p.MagDead = true;
        }

        /// Host: a round of it, into who's held, or on ahead.
        void MagRound(Player p)
        {
            p.MagShot++;
            var e = MagHeld(p);
            if (e != null)
            {
                HurtMag(p, e, MagDamage * MagPower(p));
                BroadcastSound(Sfx.ShotSmg);
                return;
            }
            var w = p.Weapon;
            V2 dir = V2.FromAngle(p.Aim);
            SpawnBullet(Defs.HealerShot, p.Pos + dir * p.Def.BodyR, V2.FromAngle(p.Aim + Rand(-MagSpray, MagSpray)) * w.Speed, 0f, w.Life, MagDamage * MagPower(p), p.Id);
        }

        void BootMag(Player p)
        {
            var e = MagHeld(p);
            if (e == null)
                return;
            bool lifts = p.MagLifts, rides = !lifts && MagRides(e);
            V2 dir = rides ? AwayFrom(e.Pos, p.Pos, V2.FromAngle(p.Aim)) : V2.FromAngle(p.Aim);
            HurtMag(p, e, (rides ? MagBoot + MagBowl : MagBoot) * MagPower(p));  // (nobody to throw it into: it takes that too)
            for (int i = 0; i < MagOrbs; i++)
                SpawnOrb(e.Pos + V2.FromAngle(p.Aim + MathX.Tau * i / MagOrbs) * 14f, false);
            BroadcastFx(FxKind.SmgPop, e.Pos - dir * (e.Radius * 0.6f), new V2(p.Id, SmgFxBoot), SmgGreen, dir.Angle, StitchFx, Sfx.SmgBoot);
            if (rides)
            {
                RockBack(e, dir * MagFar);
                p.InvulnT = Math.Max(p.InvulnT, MagFlipTime);
            }
            bool dead = p.MagDead;
            p.MagDead = dead && !lifts;  // (a thrown one dies where it comes down: ThrowEnemy)
            LetGoMag(p);
            if (lifts)
                ThrowEnemy(p, e, dir, MagFar, MagFlight, MagAir, MagStun, MagBowl * MagPower(p), dead);
        }

        // --- Your own game: the press and the lunge ---

        float magLocalT = -1f;  // s since you pressed it, under 0: not in it

        /// How far into your own Mag Dump you are, s (the look's clock on your screen; under 0: not in it).
        public float MagNow => magLocalT;

        /// Every tick (LocalWeaponDash, Ninja.cs). True: the press was its.
        bool LocalMagDump(Player me, V2 aimAt, bool pressed, float dt)
        {
            if (magLocalT >= 0f)
            {
                float was = magLocalT;
                magLocalT += dt;
                if (me.Weapon.Id != WeaponId.BurstSmg || me.Downed || me.StunT > 0f || me.Parrying || magLocalT >= MagTime || me.MagT <= 0f && magLocalT > MagGrabAt + 0.35f)
                    magLocalT = -1f;  // (over, cut short, or the host never had it)
                else if (was < MagLungeFrom && magLocalT >= MagLungeFrom && DashT <= 0f)
                    SmgStepIn(me, MagLunge, MagLungeTime);
                return pressed && me.Weapon.Id == WeaponId.BurstSmg;
            }
            if (!pressed || me.Weapon.Id != WeaponId.BurstSmg || me.MagT > 0f || me.MagCd > 0f || me.Downed || me.StunT > 0f || me.Parrying || HoldControls || DashT > 0f)
                return false;
            magLocalT = 0f;
            SendWeaponAlt(WeaponAlt.MagDump, aimAt);  // (FlameStream.cs: Msg.WeaponDash, or straight in on the host)
            return true;
        }

        // --- Your own game: riding one too heavy to lift, and the flip off it ---

        int magRide;             // who you're on, 0 nobody
        bool magOff;             // you've let go, or flipped off: no more of it this time
        V2 magSide, magFlipDir;  // which side of it you hang on; the way the flip goes
        float magFlip = -1f;     // s into the flip, under 0: not in it

        /// Is your own player hanging on somebody in a Mag Dump (no pit takes you, nothing shoves you off), or flipping off them?
        public bool MagRiding => magRide != 0 && !magOff;
        public bool MagFlipping => magFlip >= 0f;

        /// Every tick, before you're moved (Game.cs).
        void LocalMagRide(Player me, ref V2 move, float dt)
        {
            if (magFlip >= 0f)
            {
                magFlip += dt;
                float f = magFlip / MagFlipTime;
                bool mine = DashDir.DistanceTo(magFlipDir) < 0.01f;
                if (!mine || DashT <= 0f || me.Downed || me.StunT > 0f)  // (landed, cut short, or another dash has taken over)
                {
                    if (mine)
                        DashT = 0f;
                    magFlip = -1f;
                }
                else
                    dashSpeed = MagFlipFar / MagFlipTime * (0.6f + 1.2f * (1f - f) * (1f - f));  // (off it fast)
                return;
            }
            float t = Math.Max(magLocalT, me.MagT);
            if (t <= 0f || me.Weapon.Id != WeaponId.BurstSmg)
            {
                magRide = 0;
                magOff = false;
                return;
            }
            if (magOff || magRide == 0 && me.MagGrab == 0)
                return;
            if (magRide != 0 && t >= MagBootAt - 0.02f)
            {
                magOff = true;
                MagFlipOff(me);
                return;
            }
            Enemy e;
            if (me.MagGrab == 0 || me.Downed || me.StunT > 0f || me.Parrying || DashT > 0f && !SmgThrown || !Enemies.TryGetValue(me.MagGrab, out e) || e.Hp <= 0f || OffTheFloor(e))
            {
                magOff = magRide != 0;  // (a dodge, a stun, or it's gone)
                return;
            }
            if (!MagRides(e))
                return;
            if (magRide == 0)
                magSide = AwayFrom(me.Pos, e.Pos, V2.FromAngle(me.Aim + MathX.Pi));
            magRide = e.Id;
            V2 go = e.Pos + magSide * (e.Radius + MagRideOut) - me.Pos;
            if (go.Length > MagReach + 30f)
            {
                magOff = true;  // (it has blinked away)
                return;
            }
            DashT = 0f;
            move = iceVel = V2.Zero;
            me.Pos += go.LimitLength(MagRideSpeed * dt);
            me.Aim = magSide.Angle + MathX.Pi;
        }

        /// Off it, backward: to the side if straight back is a pit or a wall.
        void MagFlipOff(Player me)
        {
            V2 way = magSide;
            for (int i = 0; i < 7; i++)
            {
                V2 dir = magSide.Rotated(0.5f * ((i + 1) / 2) * (i % 2 == 0 ? -1f : 1f));
                V2 to = ClampToArena(me.Pos + dir * MagFlipFar, me.Def.BodyR);
                if (VoidAt(to) < 0 && to.DistanceTo(me.Pos) > MagFlipFar * 0.7f && !WallBetween(ActiveLayout, ShiftWallsNow, me.Pos, to))
                {
                    way = dir;
                    break;
                }
            }
            DashDir = magFlipDir = way;
            dashSpeed = MagFlipFar / MagFlipTime * 1.8f;
            DashT = MagFlipTime;
            kickDash = false;
            smgDash = true;
            magFlip = 0f;
            me.InvulnT = Math.Max(me.InvulnT, MagFlipTime);
        }

        /// WeaponDef.BotAlt (BotWeaponAlt.cs): on whoever is close enough to be sure of.
        static bool BurstSmgBotAlt(Game g, AltView v, float dt, bool late, ref bool firing, ref V2 aimAt)
        {
            var me = v.Me;
            if (late || v.ShootAt == null || me.MagCd > 0f || me.MagT > 0f)
                return false;
            if (!g.Tap(v.ShootD < MagReach + 30f, 1f))
                return false;
            aimAt = v.ShootAt.Pos;
            return true;
        }
    }

    public partial class Player
    {
        public float MagT;    // Mag Dump: s into it, 0 not in it (replicated; MagDump.cs)
        public float MagCd;   // ... until the next (replicated)
        public int MagGrab;   // ... the enemy it holds, 0 none (replicated)
        public int MagShot;   // host: rounds of it already fired
        public bool MagHad, MagLifts, MagDead;  // host: it caught someone; they're off the floor; they're as good as dead
    }
}
