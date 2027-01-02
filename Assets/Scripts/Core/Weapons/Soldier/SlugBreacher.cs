using System;
using System.Collections.Generic;

namespace Arena
{
    /// Return to Sender: the Slug Breacher's rework (Docs/CallingWeaponsRework.md, `slug-b`).
    ///   - Fire: one slug out at a time (FireSlug). It goes from enemy to enemy, SlugHits of them at most and SlugHop px apart, then flies home to you, harmless. Let it
    ///     come and you catch it. Press Fire as it gets to you (a press holds for SlugSwing s, within SlugReach) and you bat it with the stock: it goes out at the cursor, golden
    ///     (Bullet.Full), and bursts on the first one it meets or where its flight ends. A press too early is a miss, and the next waits SlugMiss s.
    ///   - Alt, Both Boots (CallingAlts.cs): a hop at the cursor (BootFar), both barrels at once (BootFire) into everyone in the cone, BootPellets pellets of BootDmg up close and fewer
    ///     farther off, and the kick throws you back (BootBack).
    /// Heavies and bosses take the damage and rock back. Door Kicker: one more enemy and harder; Concussive: a longer stun; Breach and Clear: the next 3 slugs burst on their last enemy.
    /// The host steers the slug (Bullet.Pulled: Msg.Steer keeps every copy on course), as the Dragon Fang's (DragonFangKunai.cs).
    public partial class Game
    {
        /// Its entry (SoldierCallingWeapons, SoldierCallings.cs): its numbers and its text.
        static WeaponDef SlugBreacherDef() => new WeaponDef
        {
            Damage = 30f, FireInterval = 0.85f, Speed = SlugSpeed, Life = 0.55f, BotRange = 260f,
            Id = WeaponId.SlugBreacher, Calling = CallingId.SlugBreacher, Kit = Kit.Soldier, Role = Role.Tank, Sound = Sfx.SlugShot,
            Fire = (g, p, aim, dir, muzzle, dmg, extra) => g.FireSlug(p, dir, muzzle, dmg, extra),
            BotAlt = SlugBotAlt,
            Name = "Slug Breacher",
            Desc = "Primary Fire: Return to Sender. One heavy slug bounces from enemy to enemy, stunning them, and comes back to you. Press Fire as it reaches you to bat it out again, golden: it bursts on what it hits.\n\nAlternative Fire: Both Boots. Jump at the cursor and fire both barrels point blank; the kick throws you back.",
            ExtraDesc = "The slug bounces to one more enemy and hits 25% harder",
        };

        /// Its cards (SoldierCallingCards, SoldierCallings.cs): the Calling, its two cards, the capstone.
        static UpgradeDef[] SlugBreacherCards() => new[]
        {
            Call(Role.Tank, CallingId.SlugBreacher, "Call the Slug Breacher", "Calling: a Slug Breacher joins your weapon: press Swap weapon to switch. One heavy slug that bounces from enemy to enemy and back to you: bat it with Fire"),
            CallCard(Role.Tank, CallingId.SlugBreacher, "Door Kicker", "Slugs bounce to 1 more enemy and hit 20% harder", s => { s.SlugPierce += 1; s.SlugDmgMult += 0.2f; }),
            CallCard(Role.Tank, CallingId.SlugBreacher, "Concussive", "Slugs stun 0.4 s longer", s => s.SlugStun += 0.4f),
            Capstone(Role.Tank, CallingId.SlugBreacher, "Breach and Clear", "Swapping to the Slug Breacher loads 3 slugs that explode on their last enemy", s => s.BreachClear = true),
        };

        public const float SlugStunBase = 0.35f, SlugShove = 40f;
        public const int SlugPierceBase = 2, BreachLoads = 3;

        public const float SlugHop = 250f, SlugSpeed = 900f, SlugHomeSpeed = 700f, SlugSeek = 1.6f;
        public const float SlugReach = 62f, SlugSwing = 0.24f, SlugMiss = 0.42f, SlugGoldDmg = 55f, SlugGoldR = 66f, SlugGoldSpeed = 1100f, SlugGoldLife = 0.45f, SlugGoldShove = 60f, SlugGoldSize = 1.5f;
        public const float BootCd = 7f, BootDmg = 8f, BootR = 190f, BootHalf = 0.44f, BootFar = 76f, BootBack = 84f, BootShove = 90f, BootAir = 0.45f;
        public const int BootPellets = 12, BootPelletsFar = 4;
        public const float BootHop = 0.08f, BootFire = 0.5f, BootLand = 0.86f, BootDone = 1.1f;  // s after the press

        sealed class SlugFlight
        {
            public int Owner, Max, Hits, Target;
            public bool Home, Bursts;
            public readonly HashSet<int> Bitten = new HashSet<int>();
        }

        readonly Dictionary<int, SlugFlight> slugs = new Dictionary<int, SlugFlight>();  // host: bullet id -> its flight
        readonly List<int> slugGone = new List<int>();

        void FireSlug(Player p, V2 dir, V2 muzzle, float dmg, int extra)
        {
            var w = p.Weapon;
            var b = SpawnBullet(Defs.SlugRound, muzzle, dir * w.Speed, 0f, w.Life, w.Damage * dmg * p.Stats.SlugDmgMult * (1f + 0.25f * extra), p.Id);
            b.Pierce = 99;
            b.Pulled = true;  // (the host steers it: SendSteer)
            b.Homing = 0f;    // (it picks its own way, Homing Rounds or not)
            if (b.Sent != null)
                b.Sent.Homing = 0f;
            b.CallShot = (byte)CallingId.SlugBreacher;
            var f = slugs[b.Id] = new SlugFlight { Owner = p.Id, Max = SlugPierceBase + 1 + p.Stats.SlugPierce + extra };
            if (p.CallingN > 0)
            {
                p.CallingN--;  // Breach and Clear
                f.Bursts = true;
            }
        }

        /// Host, from CallShotHit: it hit one; on to the next, or home.
        void SlugHits(Player p, Bullet b, Enemy e)
        {
            V2 way = b.Vel.Normalized();
            StunFor(e, SlugStunBase + p.Stats.SlugStun);
            if (b.Full)
            {
                SlugBoom(p, b.Pos, b.Dmg, e.Id);
                return;
            }
            Shove(e, way * SlugShove);
            SlugFlight f;
            if (!slugs.TryGetValue(b.Id, out f) || f.Home)
                return;
            f.Hits++;
            f.Bitten.Add(e.Id);
            b.Life = SlugSeek;
            b.Pierce = 99;
            CallFx(p, CallSlugHit, b.Pos, f.Hits, Sfx.SlugPing);
            f.Target = f.Hits < f.Max ? SlugNext(b.Pos, f) : 0;
            f.Home = f.Target == 0;
            if (f.Home && f.Bursts)
                SlugBoom(p, b.Pos, b.Dmg, e.Id);
            SlugSteer(b, f, p);
        }

        int SlugNext(V2 from, SlugFlight f)
        {
            int best = 0;
            float bestD = SlugHop * SlugHop;
            foreach (var e in FoesInCircle(from, SlugHop, by: f.Owner))
            {
                float d = from.DistanceSq(e.Pos);
                if (d >= bestD || f.Bitten.Contains(e.Id) || !Targetable(e))
                    continue;
                bestD = d;
                best = e.Id;
            }
            return best;
        }

        void SlugSteer(Bullet b, SlugFlight f, Player p)
        {
            Enemy e = null;
            if (!f.Home && (f.Target == 0 || !TryFoe(f.Target, out e)))
                return;
            V2 to = (f.Home ? p.Pos : e.Pos) - b.Pos;
            if (!to.IsZero)
                b.Vel = to.Normalized() * ((f.Home ? SlugHomeSpeed : SlugSpeed) * p.Stats.ShotSpeedMult);
        }

        /// Host, from PlayerShotHits: it passes over that one (hit already, or it's on its way home).
        bool SlugPasses(Bullet b, Enemy e)
        {
            SlugFlight f;
            return b.Kind == Defs.SlugRound && slugs.TryGetValue(b.Id, out f) && (f.Home || f.Bitten.Contains(e.Id));
        }

        /// Host, every tick before bullets move (PrepareNinjaBullets).
        void TickSlugs(float dt)
        {
            if (!IsHost || slugs.Count == 0)
                return;
            slugGone.Clear();
            foreach (var kv in slugs)
            {
                var f = kv.Value;
                Bullet b;
                Player p;
                if (!Bullets.TryGetValue(kv.Key, out b) || !Players.TryGetValue(f.Owner, out p) || p.Downed)
                {
                    if (b != null)
                        KillBullet(b.Id);
                    slugGone.Add(kv.Key);
                    continue;
                }
                Enemy e;
                if (f.Hits > 0 && !f.Home && (!TryFoe(f.Target, out e) || !Targetable(e)))
                    f.Home = (f.Target = SlugNext(b.Pos, f)) == 0;  // (that one died: another, or home)
                SlugSteer(b, f, p);
                float d = b.Pos.DistanceTo(p.Pos);
                if (!f.Home)
                    continue;
                if (p.SlugSwingT > 0f && d < p.Def.BodyR + SlugReach)
                    SlugBatted(p, b);
                else if (d < p.Def.BodyR + 12f)
                    CallFx(p, CallSlugCaught, b.Pos, 10f, Sfx.TankShellLoad);
                else
                    continue;
                KillBullet(b.Id);
                slugGone.Add(kv.Key);
            }
            foreach (int id in slugGone)
                slugs.Remove(id);
        }

        /// Back out at the cursor, golden.
        void SlugBatted(Player p, Bullet b)
        {
            V2 dir = V2.FromAngle(p.Aim), from = p.Pos + dir * (p.Def.BodyR + 14f);
            var g = SpawnBullet(Defs.SlugRound, from, dir * (SlugGoldSpeed * p.Stats.ShotSpeedMult), 0f, SlugGoldLife, b.Dmg * (SlugGoldDmg / p.Weapon.Damage), p.Id);
            MarkFull(g);
            g.SoundOverride = Sfx.None;
            if (g.Sent != null)
                g.Sent.SoundOverride = Sfx.None;
            g.Radius *= SlugGoldSize;  // (guests redo it from Msg.Spawn's Full bit, Game.cs)
            g.Pierce = 0;
            g.Burst = 1;  // (bursts where its flight ends too: CallShotLanded)
            g.CallShot = (byte)CallingId.SlugBreacher;
            p.SlugSwingT = 0f;
            p.FireCd = Math.Max(p.FireCd, 0.35f);
            CallFx(p, CallSlugBatted, from, p.Aim, Sfx.SlugBat);
        }

        /// The golden slug's burst, and Breach and Clear's: everyone but the one it struck.
        void SlugBoom(Player p, V2 at, float dmg, int struck)
        {
            float r = SlugGoldR * AreaMult(p);
            string src = CreditTo("weapon");
            foreach (var e in FoesInCircle(at, r, by: p.Id))
            {
                if (!Targetable(e))
                    continue;
                if (e.Id != struck)
                    HurtEnemy(e, dmg, p.Id);
                BlowAway(e, at, SlugGoldShove, 0.3f, AwayFrom(e.Pos, at, V2.FromAngle(p.Aim)));
            }
            dmgSrc = src;
            CallFx(p, CallSlugBoom, at, r, Sfx.Explode);
            PropBlast(at, r, p.Id);
        }

        bool SlugOut(int owner)
        {
            foreach (var f in slugs.Values)
                if (f.Owner == owner)
                    return true;
            return false;
        }

        /// Host, every tick, from TickCallingAlts: the trigger while the slug is out is the swing.
        void TickSlugBat(Player p, float dt, bool can)
        {
            bool press = p.Firing && !p.SlugTrigger;
            p.SlugTrigger = p.Firing;
            p.SlugSwingT = Math.Max(0f, p.SlugSwingT - dt);
            p.SlugSwingCd = Math.Max(0f, p.SlugSwingCd - dt);
            if (!can || p.Weapon.Id != WeaponId.SlugBreacher || !SlugOut(p.Id))
                return;
            p.FireCd = Math.Max(p.FireCd, 0.05f);  // (nothing to shoot till it's back)
            if (!press || p.SlugSwingCd > 0f || p.StunT > 0f || p.ParryActive || p.CallT > 0f)
                return;
            p.SlugSwingT = SlugSwing;
            p.SlugSwingCd = SlugMiss;
            CallFx(p, CallSlugSwing, p.Pos, p.Aim, SlugComing(p, SlugMeets(p)) ? Sfx.None : Sfx.SwingHeavy);
        }

        /// A swing at a slug this close on its way home meets it, px.
        public static float SlugMeets(Player p) => p.Def.BodyR + SlugReach + SlugSwing * SlugHomeSpeed * p.Stats.ShotSpeedMult;

        /// Every screen: this player's slug is on its way home and `within` px of them.
        public bool SlugComing(Player p, float within)
        {
            foreach (var b in Bullets.Values)
            {
                if (b.Kind != Defs.SlugRound || b.Full || b.Owner != p.Id)
                    continue;
                V2 to = p.Pos - b.Pos;
                if (to.Length < within && b.Vel.Dot(to) > 0.94f * b.Vel.Length * to.Length)
                    return true;
            }
            return false;
        }

        /// Every screen: it's out and not batted.
        public bool SlugAway(Player p)
        {
            foreach (var b in Bullets.Values)
                if (b.Kind == Defs.SlugRound && !b.Full && b.Owner == p.Id)
                    return true;
            return false;
        }

        // --- Alt: Both Boots ---

        /// How far along the hop (px) you are, `t` s after the press: in, then thrown back.
        public static float BootAlong(float t)
        {
            float u = MathX.Clamp01((t - BootHop) / (BootFire - BootHop)), v = MathX.Clamp01((t - BootFire) / (BootLand - BootFire));
            return BootFar * u * u * (3f - 2f * u) - BootBack * (1f - (1f - v) * (1f - v));
        }

        void TickBoots(Player p, float was)
        {
            if (was >= BootFire || p.CallT < BootFire)
                return;
            V2 dir = V2.FromAngle(p.Aim);
            float reach = BootR * AreaMult(p), dmg = BootDmg * p.Stats.DmgMult * p.Stats.SlugDmgMult;
            CallFx(p, CallBoots, p.Pos, p.Aim, Sfx.BothBarrels);
            string src = CreditTo("weapon");
            bool any = false;
            foreach (var e in FoesInCircle(p.Pos, reach, by: p.Id))
            {
                float d = Math.Max(0f, e.Pos.DistanceTo(p.Pos) - e.Radius - p.Def.BodyR);
                if (!Targetable(e) || d > 12f && !InArc(p.Pos, p.Aim, BootHalf + (float)Math.Atan2(e.Radius, Math.Max(1f, e.Pos.DistanceTo(p.Pos))), e.Pos))
                    continue;
                any = true;
                float far = MathX.Clamp01(d / reach), hit = dmg * (float)Math.Round(MathX.Lerp(BootPellets, BootPelletsFar, far));
                HurtEnemy(e, hit, p.Id);
                ModHit(e, p.Id, hit, Defs.SlugRound, dir);
                BlowAway(e, p.Pos, BootShove * (1f - 0.5f * far), BootAir, AwayFrom(e.Pos, p.Pos, dir));
                if (e.Hp > 0f && p.Stats.SlugStun > 0f)
                    StunFor(e, p.Stats.SlugStun);
            }
            if (any)
                p.Run.ShotsHit++;
            dmgSrc = src;
        }

        /// WeaponDef.BotAlt: the boots at somebody close; and it clicks as its slug comes home.
        static bool SlugBotAlt(Game g, AltView v, float dt, bool late, ref bool firing, ref V2 aimAt)
        {
            if (g.SlugAway(v.Me))
                firing = g.SlugComing(v.Me, 130f);
            var e = v.ShootAt;
            if (late || e == null || g.callLocalCd > 0f || v.ShootD > 120f || !g.CallMoveReady(v.Me))
                return false;
            if (!g.Tap(Heavy(e) || g.EnemiesNear(v.Me.Pos, 150f) >= 2, 1f))
                return false;
            aimAt = e.Pos;
            return true;
        }
    }

    public partial class Player
    {
        public float SlugSwingT, SlugSwingCd;  // host: the stock is still swinging for this long; until the next swing
        public bool SlugTrigger;               // host: Fire was down last tick
    }
}
