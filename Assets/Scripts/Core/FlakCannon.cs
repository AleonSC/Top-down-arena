using System;
using System.Collections.Generic;

namespace Arena
{
    /// The Flak Cannon, the Tank Soldier's second gun (Docs/FlakCannonRework.md).
    ///   - Fire, Skip Shot: the shell skims the floor along your aim (Defs.SkipShell), over whoever is in between, and goes off at every skip: SkipFirst px from you
    ///     (nearer if somebody stands nearer: on them), then every SkipGap px, SkipBursts in all (an extra projectile: one more, closer together (SkipRun), and every burst SkipWider wider). Each burst (FlakBlow) hurts everyone
    ///     within SkipRadius (the last SkipLastRadius), throws them up and out, and destroys enemy shots. A wall ends it: it bursts there. Each stretch
    ///     between two bursts is a bullet of its own. Shots go side-arm and backhand in turn; the backhand shoves harder. Velocity Rounds: longer skips.
    ///   - Alt, Fire for Effect (Msg.WeaponDash, WeaponAlt.Effect): the gun stood on its butt for FfeUp s (you walk at FfeSlow, no other shot), a shell dropped down it at
    ///     each of FfeShot, and each comes down FfeFall later (ZoneKind.FlakRound) round where your cursor was as it went up: FfeDamage in FfeRadius, the
    ///     last in FfeLastRadius and throwing them farther. Cooldown FfeWait from the press; a stun, a parry, going down or another weapon stops it (what is up still
    ///     comes down).
    /// Heavies, bosses and what never moves take the damage and stay where they are.
    /// Replicated: Player.FfeT (s left of the move, 0 not in it). Drawn in Game/Views/Models/FlakMoves.cs.
    public partial class Game
    {
        /// Its entry (SoldierWeapons, Soldier.cs): its numbers, its place in the lobby and its text.
        static WeaponDef FlakCannonDef() => new WeaponDef
        {
            Damage = 26f, FireInterval = 0.8f, Speed = SkipSpeed, Life = SkipGap / SkipSpeed, BotRange = 210f,
            Id = WeaponId.FlakCannon, Kit = Kit.Soldier, Role = Role.Tank, Choice = 1, Sound = Sfx.ShotCannon,
            Fire = (g, p, aim, dir, muzzle, dmg, extra) => g.FireSkipShot(p, dir, muzzle, dmg, extra),
            BotAlt = FlakCannonBotAlt,
            Range = (g, p, w, x) => SkipReach(p, x),
            Name = "Flak Cannon",
            Desc = "Primary Fire: Skip Shot. The shell skims the floor and bursts at every skip, destroying enemy bullets.\n\nAlternative Fire: Fire for Effect. Stand the gun up and drop three shells down it: they land at your cursor a second later.",
            ExtraDesc = "Shells skip once more and burst 10% wider",
            AreaDesc = "bursts 25% wider",
        };

        /// Its upgrade card (SoldierCards, Soldier.cs).
        static UpgradeDef FlakCannonCard() => new UpgradeDef { Rarity = Rarity.Rare, Weapons = new[] { WeaponId.FlakCannon }, MaxStacks = 2, Name = "Wide Burst", Desc = "Flak bursts are 25% wider, and Fire for Effect recharges 1 s sooner",
            Apply = s => { s.FlakBurstMult += 0.25f; s.FfeCdCut += 1f; } };

        public const int SkipBursts = 3;
        public const float SkipFirst = 98f, SkipGap = 66f, SkipSpeed = 508f, SkipQuick = 1.55f;  // (the first stretch is SkipQuick times as fast)
        public const float SkipRadius = 50f, SkipLastRadius = 60f, SkipAir = 0.4f, SkipShove = 13f, SkipBackShove = 26f, SkipSwap = 1.5f, SkipWider = 0.1f;  // (SkipSwap s without a shot: side-arm again)

        public const float FfeWait = 9f, FfeUp = 1.95f, FfeSlow = 0.45f, FfeReach = 420f;
        public static readonly float[] FfeShot = { 0.68f, 1.04f, 1.4f }, FfeFall = { 1.27f, 1.11f, 0.95f };
        public const float FfeDamage = 50f, FfeRadius = 66f, FfeLastRadius = 84f, FfeAir = 0.5f, FfeLastAir = 0.7f, FfeStun = 0.8f, FfeShove = 14f, FfeLastShove = 44f;
        const float FfeLinger = 0.1f, FfeWhistle = 0.42f;  // s the zone stays after its shell went off; before that, how long it is heard
        static readonly V2[] FfeOff = { new V2(-26f, -14f), new V2(28f, -4f), new V2(0f, 12f) };  // px off the cursor (ahead, right), each

        public const int FlakSkip = 0, FlakSkipLast = 1, FlakEffect = 2, FlakEffectLast = 3;  // FxKind.FlakBurst's Pos2.Y
        public const float FlakFxTime = 1.5f;

        // --- Skip Shot ---

        /// The Flak Cannon's Fire: one shell on its way to its first skip.
        void FireSkipShot(Player p, V2 dir, V2 muzzle, float dmg, int extra)
        {
            if (p.SkipIdle > 0.05f)  // (not Barrage's others, out with the first)
                p.SkipBack = p.SkipIdle < SkipSwap && !p.SkipBack;
            p.SkipIdle = 0f;
            float speed = SkipSpeed * SkipQuick, first = SkipLanding(p, dir) - p.Def.BodyR;
            var b = SpawnBullet(Defs.SkipShell, muzzle, dir * speed, 0f, first / (speed * p.Stats.ShotSpeedMult), p.Weapon.Damage * dmg, p.Id);
            b.Splash = SkipRadius * SkipWide(p, extra);
            b.Skips = SkipBursts - 1 + extra;
            b.SkipStep = SkipRun(extra) / b.Skips;
            b.SkipShove = (p.SkipBack ? SkipBackShove : SkipShove) * SkipBursts / (SkipBursts + extra);  // (more bursts, each a lighter shove: they stay in the line)
            b.Burst = 1;  // (it goes off where its flight ends: MoveBullets)
        }

        /// How far from you the first skip is: on the nearest enemy in its way, SkipFirst at most.
        float SkipLanding(Player p, V2 dir)
        {
            float far = SkipFirst * p.Stats.ShotSpeedMult;
            foreach (var e in FoesInCircle(p.Pos, far, by: p.Id))
            {
                V2 d = e.Pos - p.Pos;
                float along = d.Dot(dir);
                if (along > 0f && Math.Abs(d.Dot(dir.Orthogonal())) < e.Radius + 8f)
                    far = Math.Min(far, along);
            }
            return Math.Max(far, p.Def.BodyR + 10f);
        }

        /// px from its first skip to its last: every extra projectile is one more skip for only half a SkipGap more way, so more of them reach the same enemy.
        static float SkipRun(int extra) => SkipGap * (SkipBursts - 1 + 0.5f * extra);

        /// WeaponDef.Range: to the far edge of the last burst.
        static float SkipReach(Player p, int extra) => (SkipFirst + SkipRun(extra)) * p.Stats.ShotSpeedMult + SkipLastRadius * SkipWide(p, extra);

        static float SkipWide(Player p, int extra) => AreaMult(p) * p.Stats.FlakBurstMult * (1f + SkipWider * extra);  // (FlakBurstMult: Wide Burst)

        /// A shell is down: it goes off, and skips on unless that was the last (`stopped`: a wall).
        void SkipBurst(Bullet b, bool stopped)
        {
            bool last = stopped || b.Skips <= 0;
            if (!stopped)
                b.Pos += b.Vel * b.Life;  // (back to where it touched down: it flew on for the rest of the tick)
            V2 dir = b.Vel.Normalized();
            int hits = FlakBlow(b, b.Splash * (last ? SkipLastRadius / SkipRadius : 1f), b.SkipShove, SkipAir, 0f, last ? FlakSkipLast : FlakSkip, Sfx.FlakSkip);
            if (hits > 0 && !b.SkipHit && b.FromWeapon && Players.TryGetValue(b.Owner, out var shooter))
            {
                b.SkipHit = true;
                shooter.Run.ShotsHit++;
            }
            if (last)
                return;
            float mult = Players.TryGetValue(b.Owner, out var p) ? p.Stats.ShotSpeedMult : 1f, speed = SkipSpeed * mult;
            var nb = SpawnSecondary(Defs.SkipShell, b.Pos, dir * speed, b.SkipStep / SkipSpeed, b.Dmg, b.Owner);
            nb.Splash = b.Splash;
            nb.Skips = b.Skips - 1;
            nb.SkipStep = b.SkipStep;
            nb.SkipShove = b.SkipShove;
            nb.SkipHit = b.SkipHit;
            nb.FromWeapon = b.FromWeapon;
            nb.WeaponDmg = b.WeaponDmg;
            nb.Bounces = b.Bounces;
            nb.Burst = 1;
        }

        readonly List<Bullet> skipStops = new List<Bullet>();  // (ResolveHits: those a wall has just stopped)

        void StopSkips()
        {
            foreach (var b in skipStops)
            {
                Bullets.Remove(b.Id);
                string was = CreditTo(BulletSrc(b));
                SkipBurst(b, true);
                dmgSrc = was;
            }
            skipStops.Clear();
        }

        /// Shell `b` goes off where it is: b.Dmg to everyone within `r`, thrown `air` s up and up to `shove` px out, stunned at least `stun` s. Returns how many it hurt.
        int FlakBlow(Bullet b, float r, float shove, float air, float stun, int what, Sfx sound)
        {
            int n = 0;
            V2 ahead = b.Vel.IsZero ? new V2(1f, 0f) : b.Vel.Normalized();
            foreach (var e in FoesInCircle(b.Pos, r, b.Pos, by: b.Owner))
            {
                n++;
                float near = 1.15f - 0.4f * MathX.Clamp01(e.Pos.DistanceTo(b.Pos) / r);
                HurtEnemy(e, b.Dmg, b.Owner);
                OnBulletHit(b, e);
                if (StaysDown(e) || e.Hp <= 0f)
                {
                    RockBack(e, AwayFrom(e.Pos, b.Pos, ahead) * (shove * near));
                    continue;
                }
                ShoveFrom(e, b.Pos, shove * near, ahead);
                Launch(e, air, what == FlakEffectLast);
                if (stun > 0f)
                    Stun(e, stun);
            }
            PopShots(b.Pos, r);
            PropBlast(b.Pos, r, b.Owner);
            GateLockBlast(b.Pos, r, b.Owner);
            BroadcastFx(FxKind.FlakBurst, b.Pos, new V2(b.Owner, what), Defs.BulletColor(Defs.SkipShell), r, FlakFxTime, sound);
            return n;
        }

        // --- Fire for Effect ---

        static float FfeCooldown(Player p) => FfeWait - p.Stats.FfeCdCut;  // (Wide Burst: sooner)

        /// Walking with the gun stood up (Player.Speed).
        public static float FfeSpeed(Player p) => p.FfeT > FfeUp - FfeShot[FfeShot.Length - 1] - 0.1f ? FfeSlow : 1f;

        /// Host: a player pressed Alt with the Flak Cannon.
        void HostFireForEffect(Player p)
        {
            if (p.Weapon.Id != WeaponId.FlakCannon || p.Downed || p.StunT > 0f || p.FfeCd > 0f || p.ParryActive || State == MatchState.GameOver)
                return;
            p.FfeCd = FfeCooldown(p);
            p.FfeT = FfeUp;
            p.FireCd = Math.Max(p.FireCd, FfeUp);
            BroadcastSound(Sfx.FlakPlant);
        }

        /// Host, every tick: the shells going up and coming down.
        void TickFlakCannon(float dt)
        {
            foreach (var p in Players.Values)
            {
                p.FfeCd = Math.Max(0f, p.FfeCd - dt);
                p.SkipIdle += dt;
                if (p.FfeT <= 0f)
                    continue;
                if (p.Weapon.Id != WeaponId.FlakCannon || p.Downed || p.StunT > 0f || p.ParryActive || State == MatchState.GameOver)
                {
                    p.FfeT = 0f;
                    p.FireCd = Math.Min(p.FireCd, 0.3f);
                    continue;
                }
                float was = FfeUp - p.FfeT;
                p.FfeT = Math.Max(0f, p.FfeT - dt);
                for (int i = 0; i < FfeShot.Length; i++)
                    if (was < FfeShot[i] && FfeUp - p.FfeT >= FfeShot[i])
                        SendShell(p, i);
            }
            List<Zone> down = null;
            foreach (var z in Zones.Values)
            {
                if (z.Kind != ZoneKind.FlakRound || z.Landed)
                    continue;
                if (z.T <= FfeLinger)
                    (down = down ?? new List<Zone>()).Add(z);
                else if (FfeLeft(z) <= FfeWhistle && FfeLeft(z) + dt > FfeWhistle)
                    BroadcastSound(Sfx.FlakFall);
            }
            if (down == null)
                return;
            string src = CreditTo("weapon");
            foreach (var z in down)
            {
                z.Landed = true;
                bool last = z.TickT > 0f;
                FlakBlow(new Bullet { Pos = z.Pos, Owner = z.Owner, Kind = Defs.SkipShell, Dmg = FfeDamage * z.DmgMult, WeaponDmg = true }, z.Radius, last ? FfeLastShove : FfeShove, last ? FfeLastAir : FfeAir, FfeStun,
                    last ? FlakEffectLast : FlakEffect, Sfx.Explode);
            }
            dmgSrc = src;
        }

        /// Shell `i` is up and out: it comes down round where the cursor is now.
        void SendShell(Player p, int i)
        {
            bool last = i == FfeShot.Length - 1;
            V2.Axes((p.AimAt - p.Pos).Angle, out V2 ahead, out V2 side);
            V2 at = TankAltLanding(p, p.AimAt, FfeReach);
            at = ClampToArena(at + ahead * FfeOff[i].X + side * FfeOff[i].Y, 12f);
            var z = AddZone(ZoneKind.FlakRound, p, at, (last ? FfeLastRadius : FfeRadius) * AreaMult(p) * p.Stats.FlakBurstMult, FfeFall[i] + FfeLinger);
            z.Aim = ahead.Angle;
            z.TickT = last ? 1f : 0f;  // (host: the one that throws them)
            BroadcastSound(Sfx.TankMineLaunch);
        }

        /// How long until a FlakRound's shell is down (every game).
        public static float FfeLeft(Zone z) => z.T - FfeLinger;

        /// WeaponDef.BotAlt: on two or more of them together, or a boss, not with somebody in its face.
        static bool FlakCannonBotAlt(Game g, AltView v, float dt, bool late, ref bool firing, ref V2 aimAt)
        {
            var e = v.ShootAt;
            return !late && e != null && v.ShootD > 130f && v.ShootD < FfeReach && g.Tap(g.FfeLocalCd <= 0f && (e.Def.IsBoss || g.EnemiesNear(e.Pos, FfeLastRadius) >= 2), 2f);
        }
    }
}
