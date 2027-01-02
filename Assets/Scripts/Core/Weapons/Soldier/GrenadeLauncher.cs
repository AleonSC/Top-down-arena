using System;
using System.Collections.Generic;

namespace Arena
{
    /// The Tank Soldier's Grenade Launcher (the 4th weapon key; Docs/GrenadeLauncherRework.md): a revolving drum launcher.
    ///   Fire, Skipping Stones: each shot swings a grenade out low (Defs.GrenadeShot, Bullet.GlSkip). It skips along the floor toward the cursor (GlSkipMin to
    ///     GlRange px) and goes off at every touch: GlSkipAt says how far along each is, GlSkipWhen when, GlSkipTime how long all of it takes. The first two do
    ///     GlSkipShare of the damage in GlSkipRadius; the last, at the cursor, all of it in GlRadius, and throws who it hits up (GlAir). Half at each edge (GlEdge).
    ///     An enemy takes only the best of a grenade's touches (Bullet.SkipHurt), so it's strong down a line, not three times over on whoever's close.
    ///     Shots are GlGap apart. GlDrum rounds (Heavy Drum: more), then a reload of GlReloadTime (Player.GlReload counts it down, speeding up with fire rate).
    ///     Player.GlUsed counts the rounds spent.
    ///   Alt, Danger Close (Msg.WeaponDash, WeaponAlt.DangerClose): six straight up (RainUp), and they come down round the cursor (RainDown, RainSpot), the
    ///     last a bigger one that throws them up. One zone (ZoneKind.DangerClose) is the whole volley, its age the clock for every game. It takes no rounds
    ///     from the drum, keeps the gun busy for RainBusy s, and is ready again RainCd s after the press (Player.GlRainCd, in hand or not).
    ///   Put away, the drum is full again.
    ///   The smoke cloud below (ZoneKind.SmokeShell) is the Smoke Bomb gadget's (Gadgets.cs): the canister flies like a gadget's grenade, bounces twice
    ///     (GlSmokeHop1, 2) and opens. Regular enemies in it are slowed GlSmokeSlow and can't attack (Enemy.SmokeT, read with the daze in EnemyAI.cs); bosses and
    ///     mini-bosses are only slowed GlSmokeBossSlow. Zone.GuardFrac is its flight distance, for drawing its arc (Game/GrenadeLauncherLook.cs).
    ///   The Grenade gadget lobs its own (Bullet.GlNade, GlFlight, GlHop) and bursts by GlBlast.
    public partial class Game
    {
        /// Its entry (SoldierWeapons, Soldier.cs): its numbers, its place in the lobby and its text.
        static WeaponDef GrenadeLauncherDef() => new WeaponDef
        {
            Damage = 40f, FireInterval = Game.GlGap, Speed = 900f, Life = 0.42f, BotRange = 340f,
            Id = WeaponId.GrenadeLauncher, Kit = Kit.Soldier, Role = Role.Tank, Choice = 3, Sound = Sfx.GrenadeThump,
            Fire = (g, p, aim, dir, muzzle, dmg, extra) => g.LaunchGrenade(p, aim, dmg, extra),
            BotAlt = GrenadeLauncherBotAlt,
            Name = "Grenade Launcher",
            Desc = "Primary Fire: Skip a grenade along the floor. It goes off at every touch; the last one throws them up.\n\nAlternative Fire: Danger Close. Fire six straight up; they land on your cursor.",
            ExtraDesc = "+1 grenade a shot, fanned out",
            AreaDesc = "blasts 25% wider",
        };

        /// Its upgrade card (SoldierCards, Soldier.cs).
        static UpgradeDef GrenadeLauncherCard() => new UpgradeDef { Rarity = Rarity.Rare, Weapons = new[] { WeaponId.GrenadeLauncher }, MaxStacks = 2, Name = "Heavy Drum", Desc = "The Grenade Launcher holds 2 more grenades a drum, and Danger Close is 20% wider",
            Apply = s => { s.GlDrumBonus += 2; s.GlRainMult += 0.2f; } };

        public const int GlDrum = 6, RainShots = 6;
        public const float GrenadeRadius = 110f;  // drawing only: how wide a lobbed grenade's ring is where its real reach isn't known (SoldierLooks.cs)
        public const float GlGap = 0.5f, GlReloadTime = 1.5f, GlRadius = 58f, GlRange = 380f, GlEdge = 0.5f, GlShove = 22f;
        public const float GlHop = 12f, GlHopTime = 0.16f, GlMuzzle = 30f;
        public const float GlSmokeRadius = 105f, GlSmokeSlow = 0.45f, GlSmokeBossSlow = 0.3f, GlSmokeGrow = 0.7f;
        public const float GlSmokeHop1 = 16f, GlSmokeHop2 = 6f, GlSmokeHopT1 = 0.16f, GlSmokeHopT2 = 0.1f;
        // Skipping Stones
        public const float GlSkipMin = 150f, GlSkipShare = 0.65f, GlSkipRadius = 42f, GlSkipPush = 12f, LastPush = 26f, GlAir = 0.42f;
        public static readonly float[] GlSkipAt = { 0.41f, 0.71f, 1f }, GlSkipWhen = { 0.27f, 0.65f, 1f };  // each touch: how far along the way, and through the time
        // Danger Close
        public const float RainCd = 9f, RainBusy = 0.95f, RainRadius = 130f, RainDamage = 45f, RainBlast = 48f, RainLast = 78f, RainPush = 20f, RainLastPush = 50f, RainAir = 0.7f;
        public const float RainFirst = 0.2f, RainEvery = 0.085f, RainLand = 1.5f, RainGap = 0.13f, RainWait = 0.1f, RainLife = RainLand + 5f * RainGap + RainWait + 0.1f;
        static readonly V2[] rainSpots = { new V2(-52f, -36f), new V2(24f, 48f), new V2(38f, -38f), new V2(-46f, 38f), new V2(56f, 6f), new V2(0f, 0f) };  // x along the aim, px at RainRadius
        public const int NadeSkip = 0, NadeLast = 1, NadeRain = 2, NadeRainLast = 3;  // FxKind.NadeBlast's Pos2.Y
        public static readonly Rgba GlBoomColor = new Rgba(1f, 0.62f, 0.27f);  // a Grenade Launcher blast's Boom (and the Grenade gadget's)

        /// Seconds a grenade or canister flies (before its hops) to land `dist` px out.
        public static float GlFlight(float dist) => 0.3f + dist / 950f;

        /// How high the arc of a `dist` px lob peaks, px.
        public static float GlPeak(float dist) => 22f + dist * 0.13f;

        /// Seconds from launch until a smoke canister flown `dist` px opens.
        public static float GlSmokeLand(float dist) => GlFlight(dist) + GlSmokeHopT1 + GlSmokeHopT2;

        /// Seconds a skipping grenade takes to its last touch, `dist` px out.
        public static float GlSkipTime(float dist) => 0.22f + dist * 0.0012f;

        /// Is this grenade a skipping one? Every game can tell from its flight (a gadget's takes longer).
        public static bool GlSkips(Bullet b) => b.Kind == Defs.GrenadeShot && Math.Abs(b.Life0 - GlSkipTime(b.Vel.Length * b.Life0)) < 0.1f;

        /// Danger Close, s after the press: round `i` leaves the gun; lands.
        public static float RainUp(int i) => RainFirst + RainEvery * i;
        public static float RainDown(int i) => RainLand + RainGap * i + (i == RainShots - 1 ? RainWait : 0f);

        /// ... and where it lands, how wide.
        public static V2 RainSpot(Zone z, int i)
        {
            V2.Axes(z.Aim, out V2 dir, out V2 side);
            float k = z.Radius / RainRadius;
            return z.Pos + dir * (rainSpots[i].X * k) + side * (rainSpots[i].Y * k);
        }
        public static float RainReach(Zone z, int i) => (i == RainShots - 1 ? RainLast : RainBlast) * z.Radius / RainRadius;

        /// HE rounds in this player's drum (Heavy Drum: more).
        public static int GlDrumOf(Player p) => GlDrum + (p != null ? p.Stats.GlDrumBonus : 0);

        /// Is a smoke zone still flying in or bouncing (not a cloud yet)?
        public static bool GlSmokeInFlight(Zone z) => z.Duration - z.T < GlSmokeLand(z.GuardFrac);

        /// How far a smoke cloud reaches now: it billows out over GlSmokeGrow after it opens, 0 before.
        public static float GlSmokeReach(Zone z)
        {
            float since = z.Duration - z.T - GlSmokeLand(z.GuardFrac);
            if (since < 0f)
                return 0f;
            float k = Math.Min(1f, since / GlSmokeGrow);
            return z.Radius * (1f - (1f - k) * (1f - k) * (1f - k));
        }

        /// Is enemy `e` jammed by a smoke cloud right now (inside one, and not a boss)? Every game can tell, from the zones.
        public bool InGlSmoke(Enemy e, bool countBosses = false)
        {
            if (!countBosses && (e.Def.IsBoss || e.Def.Mini))
                return false;
            foreach (var z in Zones.Values)
                if (z.Kind == ZoneKind.SmokeShell && z.T > 0.3f && e.Pos.CloserThan(z.Pos, GlSmokeReach(z) + e.Radius * 0.3f))
                    return true;
            return false;
        }

        float glLocalCd;  // your own game: until Alt lobs again

        /// Host, every tick the launcher is out: the reload and the trigger.
        void TickGrenadeLauncher(Player p, float dt)
        {
            if (p.GlReload > 0f)
            {
                p.GlReload -= dt * p.Stats.FireRateMult;
                if (p.GlReload <= 0f)
                {
                    p.GlReload = 0f;
                    p.GlUsed = 0;
                    Sounds.Add(Sfx.TankShellLoad);
                }
            }
            else if (p.GlUsed >= GlDrumOf(p))
                p.GlReload = GlReloadTime;
            if (!p.Firing || p.ParryActive || p.FireCd > 0f || State == MatchState.GameOver)
                return;
            if (p.GlReload > 0f || p.GlUsed >= GlDrumOf(p))
                return;
            p.FireCd = GlGap / FireRate(p);
            FirePlayer(p);  // FireVolley: LaunchGrenade (and Barrage's copies)
            p.GlUsed++;
            p.GlShot = (byte)(p.GlShot + 1);
            if (p.GlUsed >= GlDrumOf(p))
                p.GlReload = GlReloadTime;
        }

        /// Host, every tick: a launcher put away is ready again when it comes back out.
        void ResetGrenadeLauncher(Player p)
        {
            p.GlUsed = 0;
            p.GlReload = 0f;
        }

        /// Where a shot from `p` along `aim` ends: the cursor's distance (GlSkipMin to GlRange), inside the arena. `from` is the muzzle.
        V2 GlTarget(Player p, float aim, out V2 from)
        {
            V2 dir = V2.FromAngle(aim);
            from = p.Pos + dir * GlMuzzle;
            float dist = Math.Max(GlSkipMin, Math.Min(GlRange * p.Stats.ShotSpeedMult, p.AimAt.DistanceTo(p.Pos)));
            return ClampToArena(p.Pos + dir * dist, 12f);
        }

        /// One shot (FireVolley's case): a grenade skipping to the cursor (TickGlSkips, and GlSkipLast where its flight ends).
        void LaunchGrenade(Player p, float aim, float dmg, int extra)
        {
            for (int k = 0; k <= extra; k++)  // each extra projectile: one more grenade, fanned out to alternating sides
                LaunchOneGrenade(p, aim + (k == 0 ? 0f : (k % 2 == 1 ? 1f : -1f) * 0.12f * ((k + 1) / 2)), dmg);
        }

        void LaunchOneGrenade(Player p, float aim, float dmg)
        {
            V2 from, at = GlTarget(p, aim, out from);
            V2 dir = (at - from).Length > 1f ? (at - from).Normalized() : V2.FromAngle(aim);
            float dist = at.DistanceTo(from), life = GlSkipTime(dist);
            var b = SpawnBullet(Defs.GrenadeShot, from, dir * (dist / life), 0f, life, p.Weapon.Damage * dmg, p.Id);
            b.Splash = AreaMult(p);
            b.GlSkip = 1;
            b.Burst = 1;  // (marks it as landing where its flight ends: MoveBullets)
        }

        /// Host, every tick: the skipping grenades touch the floor on their way (the last touch is GlSkipLast's).
        void TickGlSkips()
        {
            foreach (var b in Bullets.Values)
                if (b.GlSkip > 0 && b.GlSkip < GlSkipAt.Length && b.Life0 - b.Life >= GlSkipWhen[b.GlSkip - 1] * b.Life0)
                {
                    skipped.Add(b);
                    b.GlSkip++;
                }
            foreach (var b in skipped)
            {
                V2 way = b.Vel.Normalized(), from = b.Pos - b.Vel * (b.Life0 - b.Life);
                NadeBurst(from + b.Vel * (b.Life0 * GlSkipAt[b.GlSkip - 2]), b.Dmg * GlSkipShare, GlSkipRadius * b.Splash, b.Owner, NadeSkip, GlSkipPush, way * 5f, b);
            }
            skipped.Clear();
        }
        readonly List<Bullet> skipped = new List<Bullet>();

        /// Host (ExplodeGrenade): the last touch.
        void GlSkipLast(Bullet b) => NadeBurst(b.Pos, b.Dmg, GlRadius * b.Splash, b.Owner, NadeLast, LastPush, b.Vel.Normalized() * 5f, b);

        /// Host: one of the launcher's own goes off: full damage at the middle, GlEdge of it at the rim, a shove outward (from a little behind it, so one it lands on goes on along `drift`); the bigger ones throw up.
        void NadeBurst(V2 at, float dmg, float r, int owner, int kind, float push, V2 drift, Bullet skip = null)
        {
            foreach (var e in FoesInCircle(at, r, by: owner))
            {
                if (BlocksShot(e, at))
                    continue;
                float d = e.Pos.DistanceTo(at), k = Math.Min(1f, d / Math.Max(1f, r));
                float hurt = dmg * (1f - (1f - GlEdge) * k), had = 0f;
                if (skip != null)
                {
                    skip.SkipHurt = skip.SkipHurt ?? new Dictionary<int, float>();
                    skip.SkipHurt.TryGetValue(e.Id, out had);
                    skip.SkipHurt[e.Id] = Math.Max(had, hurt);
                }
                if (hurt > had)
                    HurtEnemy(e, hurt - had, owner);
                if (Heavy(e) || e.Def.Mini || e.Hp <= 0f)
                {
                    RockBack(e, AwayFrom(e.Pos, at - drift, drift.IsZero ? new V2(1f, 0f) : drift.Normalized()) * push);
                    continue;
                }
                KnockEnemy(e, AwayFrom(e.Pos, at - drift, drift.IsZero ? new V2(1f, 0f) : drift.Normalized()) * (push * (1f - 0.5f * k)) + drift);
                if (kind == NadeLast || kind == NadeRainLast)
                    Launch(e, kind == NadeLast ? GlAir : RainAir);
            }
            BroadcastFx(FxKind.NadeBlast, at, new V2(owner, kind), GlBoomColor, r, 1.5f, kind == NadeSkip ? Sfx.GrenadeSkip : Sfx.Explode);
            PropBlast(at, r, owner);
            GateLockBlast(at, r, owner);
        }

        /// Host: the Grenade gadget's burst (from ExplodeGrenade): full damage at the middle, GlEdge of it at the rim, a small shove outward.
        void GlBlast(Bullet b)
        {
            foreach (var e in FoesInCircle(b.Pos, b.Splash, by: b.Owner))
            {
                if (BlocksShot(e, b.Pos))
                    continue;
                float d = e.Pos.DistanceTo(b.Pos), k = Math.Min(1f, d / Math.Max(1f, b.Splash));
                HurtEnemy(e, b.Dmg * (1f - (1f - GlEdge) * k), b.Owner);
                if (Heavy(e))
                    RockBack(e, AwayFrom(e.Pos, b.Pos, b.Vel.Normalized()) * (GlShove * (1f - 0.5f * k)));
                if (!e.Def.IsBoss && !e.Def.Mini && d > 0.5f)
                    KnockEnemy(e, (e.Pos - b.Pos) * (GlShove * (1f - 0.5f * k) / d));
            }
            BroadcastFx(FxKind.Boom, b.Pos, GlBoomColor, b.Splash, 0.6f, Sfx.Explode);
            PropBlast(b.Pos, b.Splash, b.Owner);
            GateLockBlast(b.Pos, b.Splash, b.Owner);
        }

        public static readonly Rgba GlSmokeColor = new Rgba(0.37f, 0.83f, 0.74f);

        /// Host: Alt, Danger Close.
        void HostDangerClose(Player p, V2 aimAt)
        {
            if (p.Weapon.Id != WeaponId.GrenadeLauncher || p.StunT > 0f || p.GlRainCd > 0f || State == MatchState.GameOver)
                return;
            V2 at = TankAltLanding(p, aimAt, GlRange * p.Stats.ShotSpeedMult);
            var z = AddZone(ZoneKind.DangerClose, p, at, RainRadius * AreaMult(p) * p.Stats.GlRainMult, RainLife);
            z.Aim = (at - p.Pos).Angle;
            p.GlRainCd = RainCd;
            p.FireCd = Math.Max(p.FireCd, RainBusy);
        }

        /// Host, every tick: the volleys: each round's thump as it goes up, and its blast as it lands.
        void TickDangerClose()
        {
            raining.Clear();
            foreach (var z in Zones.Values)
                if (z.Kind == ZoneKind.DangerClose)
                    raining.Add(z);
            foreach (var z in raining)
            {
                float age = z.Duration - z.T;
                while (z.RainStep < RainShots && age >= RainUp(z.RainStep))
                {
                    z.RainStep++;
                    BroadcastSound(Sfx.GrenadeThump);
                }
                while (z.RainStep >= RainShots && z.RainStep < 2 * RainShots && age >= RainDown(z.RainStep - RainShots))
                {
                    int i = z.RainStep++ - RainShots;
                    bool last = i == RainShots - 1;
                    V2 at = RainSpot(z, i);
                    NadeBurst(at, RainDamage * z.DmgMult, RainReach(z, i), z.Owner, last ? NadeRainLast : NadeRain, last ? RainLastPush : RainPush, (z.Pos - at) * 0.12f);
                }
            }
        }
        readonly List<Zone> raining = new List<Zone>();

        /// Host, every tick: the launcher's cooldown, skips and volleys, its refill when put away; and smoke clouds land, then slow and jam what's in them.
        void TickGrenades(float dt)
        {
            foreach (var p in Players.Values)
            {
                p.GlRainCd = Math.Max(0f, p.GlRainCd - dt);
                if (p.Weapon.Id != WeaponId.GrenadeLauncher)
                    ResetGrenadeLauncher(p);
            }
            TickGlSkips();
            TickDangerClose();
            foreach (var z in Zones.Values)
            {
                if (z.Kind != ZoneKind.SmokeShell || GlSmokeInFlight(z))
                    continue;
                if (!z.Landed)
                {
                    z.Landed = true;  // it pops open and hisses
                    BroadcastFx(FxKind.Spark, z.Pos, GlSmokeColor, 6f, 0.1f, Sfx.TankGasHiss);
                }
                float reach = GlSmokeReach(z);
                foreach (var e in Enemies.Values)
                {
                    if (!Targetable(e) || e.Pos.FartherThan(z.Pos, reach + e.Radius * 0.3f))
                        continue;
                    bool big = e.Def.IsBoss || e.Def.Mini;
                    e.WadeT = Math.Max(e.WadeT, 0.2f);  // the wade slow (as a Bloodbath's): it reaches Heavy enemies and bosses too, with no frost look
                    e.WadeMult = Math.Min(e.WadeMult, 1f - (big ? GlSmokeBossSlow : GlSmokeSlow));
                    if (!big)
                        e.SmokeT = 0.2f;  // jammed: no attacks while it lasts (EnemyAI.cs)
                }
            }
        }

        /// Your own game: Alt with the launcher out. True when it sent Danger Close.
        bool LocalDangerClose(Player me, V2 aimAt, bool pressed, float dt)
        {
            glLocalCd = Math.Max(0f, glLocalCd - dt);
            if (!pressed || me.Weapon.Id != WeaponId.GrenadeLauncher || glLocalCd > 0f || me.GlRainCd > 0f)
                return false;
            glLocalCd = 0.5f;
            if (IsHost)
                HostWeaponDash(MyId, WeaponAlt.DangerClose, aimAt);
            else
            {
                var w = Proto.Begin(Msg.WeaponDash);
                w.Write(WeaponAlt.DangerClose);
                w.Write(aimAt);
                session.SendToHost(Proto.End(w));
            }
            return true;
        }

        // --- Network: the player's Grenade Launcher fields (SyncPlayer) ---

        void SyncGrenadeLauncher(NetSync s, Player p)
        {
            s.Byte(ref p.GlUsed);
            s.Byte(ref p.GlShot);
            s.Float(ref p.GlReload);
            s.Float(ref p.GlRainCd);
        }

        /// WeaponDef.BotAlt (BotWeaponAlt.cs): Danger Close on a pack.
        static bool GrenadeLauncherBotAlt(Game g, AltView v, float dt, bool late, ref bool firing, ref V2 aimAt)
        {
            var e = v.ShootAt;
            return !late && v.Me.GlRainCd <= 0f && e != null && v.ShootD < GlRange && g.Tap(e.Def.IsBoss || g.EnemiesNear(e.Pos, RainRadius) >= 3, 1f);
        }
    }
}
