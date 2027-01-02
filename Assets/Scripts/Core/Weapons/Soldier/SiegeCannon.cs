using System;
using System.Collections.Generic;

namespace Arena
{
    /// Kickback: the Siege Cannon's rework (Docs/CallingWeaponsRework.md, `siege-a`).
    ///   - Fire: the shell as it was (FireSiege), and its kick swings the barrel right round you, by your right: everyone within KickReach is batted away once for
    ///     KickDmg as it comes by them (KickFrom to KickTo s after the shot).
    ///   - Alt, Human Cannonball (CallingAlts.cs): the cannon stood on its butt (BallPlant), you in it (BallIn), fired (BallFire) at most BallFar px toward the cursor, down on them
    ///     (BallLand) for BallDmg within BallR, thrown up and out; the cannon drops back into your hands. Nothing can hit you from inside it until you're down. Your own game moves you
    ///     (LocalCallMove, CallingAlts.cs): over pits you fly, walls stop you, a stun or going down ends it.
    /// Heavies and bosses take the damage and rock back. Bigger Bore widens and strengthens the shell and the landing, Aftershock stuns with both.
    public partial class Game
    {
        /// Its entry (SoldierCallingWeapons, SoldierCallings.cs): its numbers and its text.
        static WeaponDef SiegeCannonDef() => new WeaponDef
        {
            Damage = 55f, FireInterval = 1.25f, Speed = 480f, Life = 1.1f, BotRange = 340f,
            Id = WeaponId.SiegeCannon, Calling = CallingId.SiegeCannon, Kit = Kit.Soldier, Role = Role.Tank, Sound = Sfx.SiegeShot,
            Fire = (g, p, aim, dir, muzzle, dmg, extra) => g.FireSiege(p, dir, muzzle, dmg, extra),
            BotAlt = SiegeBotAlt,
            Name = "Siege Cannon",
            Desc = "Primary Fire: Kickback. A huge shell that bursts and knocks enemies back, and its kick swings the barrel round you, batting away whoever is close. You move 12% slower carrying it.\n\nAlternative Fire: Human Cannonball. Climb into the cannon and fire yourself at the cursor: you land as the shell.",
            AreaDesc = "blasts 25% wider",
            ExtraDesc = "+1 bomblet round each blast",
        };

        /// Its cards (SoldierCallingCards, SoldierCallings.cs): the Calling, its two cards, the capstone.
        static UpgradeDef[] SiegeCannonCards() => new[]
        {
            Call(Role.Tank, CallingId.SiegeCannon, "Call the Siege Cannon", "Calling: a Siege Cannon replaces your weapon for the rest of the run: huge shells that burst and knock enemies back. You move 12% slower",
                s => s.SpeedMult -= SiegeSlow),
            CallCard(Role.Tank, CallingId.SiegeCannon, "Bigger Bore", "Siege Cannon blasts are 25% wider and hit 15% harder", s => { s.SiegeBlastMult += 0.25f; s.SiegeDmgMult += 0.15f; }),
            CallCard(Role.Tank, CallingId.SiegeCannon, "Aftershock", "Siege Cannon blasts stun enemies for 0.5 s", s => s.SiegeStun += 0.5f),
            Capstone(Role.Tank, CallingId.SiegeCannon, "Bombardment", "Every 3rd Siege Cannon shell scatters 4 bomblets where it bursts", s => s.Bombardment = true),
        };

        // Tank
        public const float SiegeBlast = 84f, SiegeKnock = 70f, SiegeSlow = 0.12f, SiegeCloseShare = 0.6f;  // you move 12% slower carrying it
        public const int SiegeBombardEvery = 3, SiegeBomblets = 4;

        public const float KickDmg = 20f, KickReach = 74f, KickShove = 46f, KickAir = 0.38f, KickFrom = 0.04f, KickTo = 0.46f;
        public const float BallCd = 9f, BallDmg = 90f, BallR = 110f, BallFar = 320f, BallShove = 74f, BallAir = 0.62f;
        public const float BallPlant = 0.24f, BallIn = 0.5f, BallFire = 0.76f, BallLand = 1.32f, BallMove = 1.5f, BallDone = 2f;  // s after the press; BallMove: you can walk again
        const float BallNear = 60f;

        // --- Fire: the barrel swung round ---

        void StartKick(Player p, V2 dir)
        {
            p.KickT = 0f;
            p.KickAim = dir.Angle;
            p.KickHits.Clear();
        }

        /// How far round (radians) the barrel is, `t` s after the shot.
        public static float KickRound(float t)
        {
            float u = MathX.Clamp01((t - KickFrom) / (KickTo - KickFrom));
            return MathX.Tau * (1f - (1f - u) * (1f - u));
        }

        void TickKick(Player p, float dt, bool can)
        {
            p.KickT += dt;
            if (!can || p.Weapon.Id != WeaponId.SiegeCannon || p.KickT > KickTo + dt)
            {
                p.KickT = -1f;
                return;
            }
            float round = KickRound(p.KickT), dmg = KickDmg * p.Stats.DmgMult * p.Stats.SiegeDmgMult;
            if (round <= 0f)
                return;
            string src = CreditTo("weapon");
            foreach (var e in FoesInCircle(p.Pos, KickReach, by: p.Id))
            {
                float at = MathX.WrapPi((e.Pos - p.Pos).Angle - p.KickAim);  // (by your right)
                if (at < 0f)
                    at += MathX.Tau;
                if (at > round || !Targetable(e) || !p.KickHits.Add(e.Id))
                    continue;
                V2 away = AwayFrom(e.Pos, p.Pos, V2.FromAngle(p.KickAim));
                HurtEnemy(e, dmg, p.Id);
                CallFx(p, CallBat, e.Pos - away * e.Radius, 24f, Sfx.SiegeBat);
                BlowAway(e, p.Pos, KickShove, KickAir, away);
            }
            dmgSrc = src;
        }

        /// Thrown out and up; heavies, bosses and what never moves only rock.
        void BlowAway(Enemy e, V2 from, float shove, float air, V2 away)
        {
            if (e.Hp <= 0f)
                return;
            if (StaysDown(e))
            {
                RockBack(e, away * shove);
                return;
            }
            ShoveFrom(e, from, shove, away);
            Launch(e, air, true);
        }

        // --- Alt: Human Cannonball ---

        public static float BallRadius(Player p) => BallR * AreaMult(p) * p.Stats.SiegeBlastMult;

        /// How far along (0-1) you are, `t` s after the press.
        public static float BallAlong(float t) => MathX.Clamp01((t - BallFire) / (BallLand - BallFire));

        /// Where you'll come down: the cursor, no farther than it throws you, and this side of a wall.
        public V2 BallSpot(Player p, V2 aimAt) => LeapSpot(p, aimAt, BallNear, BallFar);

        void HostBall(Player p, V2 aimAt)
        {
            p.CallTo = BallSpot(p, aimAt);
            p.KickT = -1f;
            BroadcastSound(Sfx.FlakPlant);
        }

        void TickBall(Player p, float was)
        {
            if (was < BallIn && p.CallT >= BallIn)
                p.InvulnT = Math.Max(p.InvulnT, BallLand - BallIn + 0.1f);
            if (was < BallFire && p.CallT >= BallFire)
                CallFx(p, CallBlastOff, p.Pos, 40f, Sfx.SiegeShot);
            if (was >= BallLand || p.CallT < BallLand)
                return;
            float r = BallRadius(p), dmg = BallDmg * p.Stats.DmgMult * p.Stats.SiegeDmgMult;
            CallFx(p, CallBallLand, p.Pos, r, Sfx.Explode);
            string src = CreditTo("weapon");
            bool any = false;
            foreach (var e in FoesInCircle(p.Pos, r, by: p.Id))
            {
                if (!Targetable(e))
                    continue;
                any = true;
                V2 away = AwayFrom(e.Pos, p.Pos, V2.FromAngle(p.Aim));
                HurtEnemy(e, dmg, p.Id);
                ModHit(e, p.Id, dmg, Defs.SiegeShell, away);
                BlowAway(e, p.Pos, BallShove, BallAir, away);
                if (e.Hp > 0f && p.Stats.SiegeStun > 0f)
                    StunFor(e, p.Stats.SiegeStun);
            }
            if (any)
                p.Run.ShotsHit++;
            PopShots(p.Pos, r);
            PropBlast(p.Pos, r, p.Id);
            GateLockBlast(p.Pos, r, p.Id);
            dmgSrc = src;
        }

        /// WeaponDef.BotAlt: onto two or more, or something big, with floor to land on.
        static bool SiegeBotAlt(Game g, AltView v, float dt, bool late, ref bool firing, ref V2 aimAt)
        {
            var e = v.ShootAt;
            if (late || e == null || g.callLocalCd > 0f || v.ShootD > BallFar + 20f || v.ShootD < 80f || !g.CallMoveReady(v.Me))
                return false;
            V2 land = g.BallSpot(v.Me, e.Pos);
            if (!g.Tap((Heavy(e) || g.EnemiesNear(e.Pos, BallR * 0.9f) >= 2) && land.CloserThan(e.Pos, 60f) && g.VoidAt(land) < 0, 1f))
                return false;
            aimAt = e.Pos;
            return true;
        }

        void FireSiege(Player p, V2 dir, V2 muzzle, float dmg, int extra)
        {
            var w = p.Weapon;
            var b = SpawnBullet(Defs.SiegeShell, muzzle, dir * w.Speed, 0f, w.Life, w.Damage * dmg * p.Stats.SiegeDmgMult, p.Id);
            b.Splash = SiegeBlast * AreaMult(p) * p.Stats.SiegeBlastMult;
            b.Burst = 1;  // bursts where its flight ends too (CallShotLanded)
            b.CallShot = (byte)CallingId.SiegeCannon;
            p.CallingN = (p.CallingN + 1) % SiegeBombardEvery;
            b.Frags = p.Stats.Bombardment && p.CallingN == 0 ? SiegeBomblets : 0;
            b.Frags += extra;
            StartKick(p, dir);
        }
    }

    public partial class Player
    {
        public float KickT = -1f, KickAim;  // host: Kickback: s since the shot whose kick swings the barrel (under 0: none), and which way that went
        public readonly HashSet<int> KickHits = new HashSet<int>();  // host: whom that swing has batted
    }
}
