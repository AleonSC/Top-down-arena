using System;

namespace Arena
{
    /// The Twin Rifle's Alt: Blowback (Docs/TwinRifleRework.md). Both launch tubes into the floor at your feet: TwinBlastDamage to everyone within
    /// TwinBlastRadius, thrown away and stunned (heavies and bosses only take it), and you go the other way, TwinBlowFar px back in a flip, out of
    /// reach until you land, the rifles still firing at whatever is in line (TwinAirRounds), then a short slide.
    ///   - Rifle hits load it: TwinHits a charge, TwinBlastMax at most (Player.TwinBlasts, TwinCharge); a press spends one. The rounds of the flip load nothing.
    ///   - Your own game moves you (LocalBlowback: a dash whose speed it sets) and sends Msg.WeaponDash (WeaponAlt.Blowback) with your aim;
    ///     the host has the blast, TwinBlowWind later where you stood, and the rounds.
    ///   - Over pits you fly; walls stop you; a stun or going down ends it.
    /// Replicated: TwinBlasts, TwinCharge and TwinBlow (s left of it); the blast is FxKind.TwinBlast. Drawn in Game/Views/Models/TwinRifleMoves.cs.
    public partial class Game
    {
        public const int TwinBlastMax = 2, TwinHits = 60;
        public const float TwinBlastDamage = 80f, TwinBlastRadius = 90f, TwinBlastAhead = 24f, TwinBlastStun = 0.5f, TwinBlastKnock = 75f, TwinBlastAir = 0.46f;
        public const float TwinBlowWind = 0.15f, TwinBlowFlight = 0.66f, TwinBlowSlide = 0.2f, TwinBlowTime = TwinBlowWind + TwinBlowFlight + TwinBlowSlide;  // s: the crouch, the flip, the slide
        public const float TwinBlowFar = 170f, TwinSlideFar = 34f;  // px back in the air, and along the floor
        public const int TwinAirRounds = 14, TwinAirExtra = 5;      // rounds fired in the flip; more an extra projectile
        public const float TwinAirFrom = 0.2f, TwinAirFor = 0.63f;  // s after the blast the first goes, and for how long
        public const float TwinBlastFx = 1.4f;

        /// Is tube `tube` (0 left, 1 right) loaded, for the screen? One charge: the left.
        public static bool TwinTubeLoaded(Player p, int tube) => p.TwinBlasts > tube;

        /// Host: a Twin Rifle round hit an enemy (Combat.cs): it loads Blowback.
        void TwinRifleHit(Bullet b, Enemy e)
        {
            Player p;
            if (!Players.TryGetValue(b.Owner, out p) || p.Weapon.Id != WeaponId.TwinRifle || p.TwinBlasts >= TwinBlastMax)
                return;
            int charge = p.TwinCharge + 1;
            if (charge >= TwinHits)
            {
                charge = 0;
                p.TwinBlasts++;
                BroadcastFx(FxKind.Ring, p.Pos, Defs.BulletColor(Defs.GrenadeShot), 24f, 0.25f, Sfx.TwinBlastLoad);
            }
            p.TwinCharge = (byte)charge;
        }

        /// Host: a player pressed Alt with the Twin Rifle, aiming at `aimAt`.
        void HostBlowback(Player p, V2 aimAt)
        {
            if (p.Weapon.Id != WeaponId.TwinRifle || p.Downed || p.StunT > 0f || p.TwinBlow > 0f || p.TwinBlasts == 0 || State == MatchState.GameOver)
                return;
            V2 toward = aimAt - p.Pos;
            p.TwinBlasts--;
            p.TwinBlow = TwinBlowTime;
            p.TwinBlowAim = toward.Length > 1f ? toward.Angle : p.Aim;
            p.TwinBlowFrom = p.Pos;
            p.TwinLeft = 0;  // (a burst is cut short)
            p.TwinAir = 0;
        }

        /// Host, every tick: Blowback running; put away, the rifles are empty of charges and full of rounds again.
        void TickTwinRifle(float dt)
        {
            foreach (var p in Players.Values)
            {
                if (p.Weapon.Id != WeaponId.TwinRifle)
                {
                    p.TwinBlasts = p.TwinCharge = p.TwinShots = 0;
                    p.TwinReload = p.TwinBlow = 0f;
                    p.TwinLeft = 0;
                }
                else if (p.TwinBlow > 0f)
                {
                    string src = CreditTo("weapon");
                    TickBlowback(p, dt);
                    dmgSrc = src;
                }
            }
        }

        void TickBlowback(Player p, float dt)
        {
            if (p.Downed || p.StunT > 0f || State == MatchState.GameOver)
            {
                p.TwinBlow = 0f;
                return;
            }
            float was = TwinBlowTime - p.TwinBlow, now = was + dt;
            p.TwinBlow = Math.Max(0f, p.TwinBlow - dt);
            if (was < TwinBlowWind && now >= TwinBlowWind)
                TwinBlast(p);
            int rounds = TwinAirRounds + TwinAirExtra * ExtraShots(p);
            while (p.TwinAir < rounds && now >= TwinBlowWind + TwinAirFrom + TwinAirFor * p.TwinAir / rounds)
            {
                int gun = p.TwinAir++ % 2 == 0 ? 1 : 0;
                float aim = p.Aim + Rand(-TwinRifleSpread, TwinRifleSpread);
                firingWeapon = true;
                TwinRound(p, aim, TwinMeetDistance(p, p.Aim), (gun == 0 ? 0.5f : -0.5f) * TwinBarrelGap, p.Pos + V2.FromAngle(aim) * p.Def.BodyR, p.Stats.DmgMult, false);
                firingWeapon = false;
            }
        }

        /// Host: the tubes go off into the floor, and `p` with them.
        void TwinBlast(Player p)
        {
            V2 dir = V2.FromAngle(p.TwinBlowAim), at = ClampToArena(p.TwinBlowFrom + dir * TwinBlastAhead, 6f);
            float r = TwinBlastRadius * AreaMult(p), dmg = TwinBlastDamage * p.Stats.DmgMult;
            p.InvulnT = Math.Max(p.InvulnT, TwinBlowFlight);
            foreach (var e in FoesInCircle(at, r, by: p.Id))
            {
                V2 away = AwayFrom(e.Pos, at, dir);
                WeaponHurt(e, dmg, p.Id);
                Daze(e);
                if (Heavy(e))
                    continue;
                Stun(e, TwinBlastStun);
                KnockEnemy(e, away * TwinBlastKnock);
                Launch(e, TwinBlastAir);
            }
            BroadcastFx(FxKind.TwinBlast, at, new V2(p.Id, 0f), Defs.BulletColor(Defs.GrenadeShot), r, TwinBlastFx, Sfx.TwinBlast);
            PropBlast(at, r, p.Id);      // sets barrels off (Props.cs)
            GateLockBlast(at, r, p.Id);  // and cracks a Warden gate's lock (Warden.cs)
        }

        // --- Your own game: the press, and being thrown ---

        float twinBlowT = -1f;  // s since you pressed it, under 0: not in it
        V2 twinBlowDir;         // the way it throws you

        /// How far into your own Blowback you are, s (the look's clock on your screen; under 0: not in it).
        public float TwinBlowNow => twinBlowT;

        /// Every tick (LocalWeaponAlt, Ninja.cs). True: the press was Blowback's.
        bool LocalBlowback(Player me, V2 aimAt, bool pressed, float dt)
        {
            if (twinBlowT >= 0f)
            {
                twinBlowT += dt;
                if (DashDir.DistanceTo(twinBlowDir) > 0.01f)
                {
                    twinBlowT = -1f;  // (an ability's own dash has taken over)
                    return false;
                }
                if (DashT <= 0f || me.Weapon.Id != WeaponId.TwinRifle || me.Downed || me.StunT > 0f)  // (landed, or cut short)
                {
                    twinBlowT = -1f;
                    DashT = 0f;
                    return false;
                }
                float f = (twinBlowT - TwinBlowWind) / TwinBlowFlight, g = 1f - (twinBlowT - TwinBlowWind - TwinBlowFlight) / TwinBlowSlide;
                dashSpeed = f < 0f ? 0f : f < 1f ? TwinBlowFar / TwinBlowFlight * (0.6f + 1.2f * (1f - f) * (1f - f)) : 2f * TwinSlideFar / TwinBlowSlide * Math.Max(0f, g);
                return true;
            }
            LocalTwinKick(me);
            if (!pressed || me.Weapon.Id != WeaponId.TwinRifle || me.TwinBlasts == 0 || me.TwinBlow > 0f || me.Downed || me.StunT > 0f || me.Parrying || HoldControls
                || DashT > 0f && dashSpeed != TwinKickBack / TwinKickTime)
                return false;
            V2 back = me.Pos - aimAt;
            DashDir = back.Length > 1f ? back.Normalized() : V2.FromAngle(me.Aim + MathX.Pi);
            twinBlowDir = DashDir;
            dashSpeed = 0f;
            DashT = TwinBlowTime;
            kickDash = false;
            twinBlowT = 0f;
            if (IsHost)
                HostWeaponDash(MyId, WeaponAlt.Blowback, aimAt);
            else
            {
                var w = Proto.Begin(Msg.WeaponDash);
                w.Write(WeaponAlt.Blowback);
                w.Write(aimAt);
                session.SendToHost(Proto.End(w));
            }
            return true;
        }

        /// WeaponDef.BotAlt (BotWeaponAlt.cs): when the blast would catch a pair, a boss, or anyone with both loaded, and there's floor to land on.
        static bool TwinRifleBotAlt(Game g, AltView v, float dt, bool late, ref bool firing, ref V2 aimAt)
        {
            var me = v.Me;
            if (late || me.TwinBlasts == 0 || v.ShootAt == null)
                return false;
            V2 dir = AwayFrom(v.ShootAt.Pos, me.Pos, V2.FromAngle(me.Aim)), land = me.Pos - dir * (TwinBlowFar + TwinSlideFar);
            int near = g.EnemiesNear(me.Pos + dir * TwinBlastAhead, TwinBlastRadius);
            bool worth = near >= 2 || near == 1 && (me.TwinBlasts >= TwinBlastMax || v.ShootAt.Def.IsBoss && v.ShootD < TwinBlastRadius);
            return g.Tap(worth && g.VoidAt(land) < 0 && g.ClampToArena(land, me.Def.BodyR).CloserThan(land, 60f), 1.2f);
        }

        // --- Network: the player's Blowback (SyncPlayer) ---

        void SyncBlowback(NetSync s, Player p)
        {
            s.Byte(ref p.TwinBlasts);
            s.Byte(ref p.TwinCharge);
            s.Float(ref p.TwinBlow);
        }
    }

    public partial class Player
    {
        public byte TwinBlasts;     // Twin Rifle: Blowbacks loaded, 0 to 2 (replicated; TwinBlowback.cs)
        public byte TwinCharge;     // Twin Rifle: hits toward the next (replicated)
        public float TwinBlow;      // Twin Rifle: s of Blowback left, 0 not in one (replicated)
        public float TwinBlowAim;   // host: which way it was aimed
        public V2 TwinBlowFrom;     // host: where from
        public int TwinAir;         // host: rounds fired in it
    }
}
