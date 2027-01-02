using System;
using System.Collections.Generic;

namespace Arena
{
    /// The Summoner DPS's Honeybee Staff (the DPS weapon on the lobby's 4th key; Docs/HoneybeeRework.md, "Dipped in Gold").
    ///   Fire: BeesPerClick bees hatch out of wax cells at your cursor (no farther than HatchReach from you), and after BeeWait each darts at the
    ///     enemy nearest it (within BeeSeek), stings it once for the weapon's damage and dies (MinionKind.Bee, FxKind.BeeSting). With nothing to
    ///     sting it hangs about and fizzles after BeeLife. At most BeeCap of your hatched bees are out.
    ///   Gold: a bee that touches your own honey bounces off it, golden from then on (Minion.Stacks; FxKind.BeeBounce): one hatched on a puddle (a
    ///     click on your honey) drops into it first; one flying over a puddle skips off it on its way. A golden bee stings GoldMult harder, and the
    ///     sting bursts (GoldSplash): the one stung is thrown up, GoldSplashDmg to everyone else near, and a small puddle under the one stung, which the next click can use.
    ///   Alt, held (Msg.WeaponDash, WeaponAlt.HoneyOn / WeaponAlt.HoneyOff): the staff sprays honey globs (Defs.HoneyGlob) in a short cone at your
    ///     cursor while the honey meter (Player.HoneyFill) lasts; they land as honey puddles (ZoneKind.HoneyPuddle, slow 40%), a glob that
    ///     lands in one of your puddles grows it and keeps it fresh. The meter refills HoneyRegenWait after you stop.
    ///   Harvest: an enemy that dies standing in your honey bursts open (FxKind.HoneyHarvest) and HarvestBees free golden bees fly out of it at the
    ///     enemies nearest (they don't count against BeeCap).
    ///   Extra projectiles hatch one more bee a click, side by side at the cursor; Bigger Hive (the weapon's card) adds a harvest bee and
    ///   widens the puddles 20%.
    public partial class Game
    {
        /// Its entry (SummonerWeapons, Summoner.cs): its numbers, its place in the lobby and its text.
        static WeaponDef HoneybeeStaffDef() => new WeaponDef
        {
            Damage = 21f, FireInterval = 0.4f, BotRange = 360f,
            Id = WeaponId.HoneybeeStaff, BotAltHold = true, Kit = Kit.Summoner, Role = Role.Dps, Choice = 3,
            Range = (g, p, w, x) => HatchReach,
            BotAlt = HoneybeeStaffBotAlt,
            Mods = WeaponMods.Say(ModId.Homing, "bees look for enemies 25% farther out per stack"),
            Name = "Honeybee Staff",
            Desc = "Primary Fire: Click to send out two bees from your cursor; each stings the nearest enemy. Click on your honey and they bounce off it golden: they sting harder, splash everyone near and leave more honey.\n\nAlternative Fire: Spray slowing honey; enemies that die in it burst into bees.",
            ExtraDesc = "+1 bee a click, and 2 more can be out",
            BarrageDesc = "each click hatches one more bee (full damage)",
        };

        /// Its upgrade card (SummonerCards, Summoner.cs).
        static UpgradeDef HoneybeeStaffCard() => new UpgradeDef { Rarity = Rarity.Rare, Weapons = new[] { WeaponId.HoneybeeStaff }, MaxStacks = 2, Name = "Bigger Hive", Desc = "An enemy dying in the Honeybee Staff's honey bursts into one more bee, and its puddles spread 20% wider",
            Apply = s => { s.HarvestBonus += 1; s.PuddleSizeMult += 0.2f; } };

        /// Its minion: speed, attack, damage, reach and health (Kits.Minions).
        internal static MinionDef BeeMinion() => new MinionDef { Name = "Bee", Radius = 5f, Sides = 3, Color = new Rgba(1f, 0.77f, 0.24f), Move = MinionMove.Static };  // flown by HoneybeeStaff.cs (MoveBee)

        /// What its ground does (Kits.Zones).
        internal static ZoneDef HoneyPuddleZone() => new ZoneDef { Name = "Honey Puddle", Color = new Rgba(1f, 0.71f, 0.18f), Slow = 0.4f };

        public const float BeeWait = 0.1f, BeeLife = 4f, BeeSpeed = 560f, BeeTurn = 14f, BeeSeek = 320f, HatchReach = 380f, BeeFan = 32f;
        public const int BeesPerClick = 2, BeeCap = 10, HarvestBees = 2, BeesMax = 24;
        public const float BeeBounce = 0.24f, BeeTouch = 1.45f, BeeSkim = 0.75f;  // off honey: how long it takes; when it's down in it (Minion.Wind, 1 to 2); how much of a puddle's radius catches one flying over
        public const float GoldMult = 1.5f, GoldSplashR = 60f, GoldSplashDmg = 14f, GoldPuddleR = 30f, GoldPuddleTime = 1.5f, GoldAir = 0.4f;
        public const float HoneyMax = 100f, HoneyDrain = 38f, HoneyRegen = 22f, HoneyRegenWait = 0.6f, HoneyMin = 6f;
        public const float HoneyRate = 16f, HoneySpread = 0.42f, HoneySpeed = 300f, HoneyRangeMin = 110f, HoneyRangeMax = 160f;
        public const float PuddleR = 22f, PuddleGrow = 2.5f, PuddleMaxR = 58f, PuddleTime = 3f, PuddleMerge = 0.8f;

        /// How far a bee looks for an enemy: farther with Homing Rounds (its Homing Rounds text: WeaponDef.Mods).
        float BeeSeekRange(Player p) => BeeSeek * (1f + 0.125f * p.Stats.Homing);

        /// Fire: hatch the bees at the cursor (one more per extra projectile), side by side across your aim.
        void HatchBees(Player p, float dmg, int extra)
        {
            V2 at = p.AimAt;
            V2 off = at - p.Pos;
            if (off.Length > HatchReach)
                at = p.Pos + off.Normalized() * HatchReach;
            int n = BeesPerClick + extra, mine = 0;
            foreach (var m in Minions.Values)
                if (m.Owner == p.Id && m.Kind == MinionKind.Bee && !m.Mastered)
                    mine++;
            for (int i = 0; i < n && mine < BeeCap + 2 * extra; i++, mine++)
            {
                V2 spot = at + V2.FromAngle(p.Aim).Orthogonal() * (BeeFan * (i - (n - 1) / 2f));
                var b = SpawnMinion(MinionKind.Bee, p, spot, BeeLife);
                b.Power = dmg * p.Stats.MinionDmgMult;  // (the volley's damage, with Pack Bond's)
                b.Hold = BeeWait;
                b.Wind = 0f;
                b.Aim = -MathX.Pi / 2f;
            }
            p.Run.ShotsFired++;
            BroadcastSound(Sfx.BeeHatch);
        }

        /// Harvest: a bee that flies out of a burst enemy, already moving (free: it doesn't count against BeeCap).
        void HatchFreeBee(Player p, V2 at, V2 vel)
        {
            int all = 0;
            foreach (var m in Minions.Values)
                if (m.Kind == MinionKind.Bee)
                    all++;
            if (all >= BeesMax)
                return;
            var b = SpawnMinion(MinionKind.Bee, p, at, BeeLife);
            b.Power = p.Stats.DmgMult * p.Stats.MinionDmgMult;
            b.Mastered = true;  // marks a free bee (host only)
            b.Hold = 0f;
            b.Wind = 1f;
            b.Stacks = 1;  // (out of the honey: golden)
            b.Vel = vel;
            b.Aim = vel.Angle;
        }

        /// The honey of `p`'s that `at` is in, no farther from its middle than `part` of its radius (null: none).
        Zone OwnHoney(Player p, V2 at, float part = 1f)
        {
            foreach (var z in Zones.Values)
                if (z.Kind == ZoneKind.HoneyPuddle && z.Owner == p.Id && at.CloserThan(z.Pos, z.Radius * part))
                    return z;
            return null;
        }

        /// Host, each tick for a bee (instead of the usual moves). True when it is spent (it stung).
        bool MoveBee(Minion m, Player owner, float dt)
        {
            bool bouncing = m.Wind > 1f;
            if (m.Hold > 0f)
            {
                m.Hold -= dt;
                m.Wind = MathX.Clamp01(1f - m.Hold / BeeWait);
                if (m.Hold > 0f)
                    return false;  // hatching
                m.Wind = 1f;
                bouncing = OwnHoney(owner, m.Pos) != null;  // a click on your honey: straight down into it
            }
            else if (!bouncing)
            {
                m.Wind = 1f;
                bouncing = m.Stacks == 0 && OwnHoney(owner, m.Pos, BeeSkim) != null;
            }
            bool touched = false;
            if (bouncing)
            {
                float was = m.Wind;
                m.Wind += dt / BeeBounce;
                if (m.Wind < BeeTouch)
                {
                    m.Pos += m.Vel * dt;
                    return false;  // going down
                }
                touched = was < BeeTouch;
                if (m.Wind >= 2f)
                {
                    m.Wind = 1f;
                    bouncing = false;
                }
            }
            Enemy e;
            if (m.GoalEnemy == 0 || !TryFoe(m.GoalEnemy, out e) || !Targetable(e))
            {
                e = NearestEnemy(m.Pos, BeeSeekRange(owner), by: owner.Id);
                m.GoalEnemy = e != null ? e.Id : 0;
            }
            V2 to = e != null ? e.Pos - m.Pos : V2.Zero;
            float speed = BeeSpeed;
            if (bouncing)  // it comes down on them as the bounce ends, not past them
                speed = Math.Min(speed, to.Length / Math.Max(dt, (2f - m.Wind) * BeeBounce));
            if (touched)
            {
                m.Stacks = 1;
                m.T = Math.Max(m.T, BeeLife * 0.5f);
                m.Vel = e != null ? to.Normalized() * speed : V2.FromAngle(m.Aim) * 60f;
                // Pos2: (the bee, its owner); Radius: the way it goes
                BroadcastFx(FxKind.BeeBounce, m.Pos, new V2(m.Id, owner.Id), Kits.Get(ZoneKind.HoneyPuddle).Color, m.Vel.IsZero ? m.Aim : m.Vel.Angle, 1.4f, Sfx.BeeBounce);
            }
            if (e == null)
            {
                m.Vel = m.Vel * (float)Math.Pow(0.05, dt);  // nothing to sting: it drifts to a stop and hangs about
                m.Pos += m.Vel * dt;
                return false;
            }
            V2 want = to.Normalized() * speed;
            m.Vel += (want - m.Vel) * Math.Min(1f, dt * BeeTurn);
            m.Pos += m.Vel * dt;
            if (!m.Vel.IsZero)
                m.Aim = m.Vel.Angle;
            if (bouncing || e.Pos.FartherThan(m.Pos, e.Radius + m.Def.Radius + 3f))
                return false;
            Sting(m, owner, e, to);
            return true;
        }

        /// A bee reaches its enemy: one sting, and it dies. A golden one's bursts.
        void Sting(Minion m, Player owner, Enemy e, V2 dir)
        {
            bool gold = m.Stacks > 0;
            float dmg = Defs.WeaponOf(WeaponId.HoneybeeStaff).Damage * m.Power * (gold ? GoldMult : 1f);
            WeaponHurt(e, dmg, owner.Id);
            ModHit(e, owner.Id, dmg, Defs.SwarmShot, dir.Normalized());
            owner.Run.ShotsHit++;
            if (gold)
                GoldSplash(m, owner, e);
            // Pos: where the bee died (a golden one: the enemy's middle); Pos2: (the enemy's id, a golden bee's owner or 0); Radius: the way it flew
            BroadcastFx(FxKind.BeeSting, gold ? e.Pos : m.Pos, new V2(e.Id, gold ? owner.Id : 0f), Kits.Get(MinionKind.Bee).Color, dir.Angle, gold ? 1.6f : 0.9f, gold ? Sfx.BeeSplash : Sfx.None);
        }

        /// A golden sting on `hit` bursts: everyone else near is hurt, and the honey stays as a small puddle (or keeps the one there fresh).
        void GoldSplash(Minion m, Player owner, Enemy hit)
        {
            Launch(hit, GoldAir);  // Launch.cs
            float size = owner.Stats.PuddleSizeMult;
            foreach (var e in FoesInCircle(hit.Pos, GoldSplashR * size, by: owner.Id))
                if (e != hit)
                    WeaponHurt(e, GoldSplashDmg * m.Power, owner.Id);
            var z = OwnHoney(owner, hit.Pos, PuddleMerge);
            if (z != null)
                z.T = Math.Max(z.T, GoldPuddleTime);
            else
                AddZone(ZoneKind.HoneyPuddle, owner, hit.Pos, GoldPuddleR * size, GoldPuddleTime);
        }

        /// From the kill loop: an enemy that died in someone's honey bursts into free bees for the puddle's owner.
        void HoneyHarvest(Enemy dead)
        {
            foreach (var z in Zones.Values)
            {
                if (z.Kind != ZoneKind.HoneyPuddle || dead.Pos.FartherThan(z.Pos, z.Radius + dead.Radius * 0.4f))
                    continue;
                Player p;
                if (!Players.TryGetValue(z.Owner, out p) || p.Weapon.Id != WeaponId.HoneybeeStaff)
                    return;
                int n = HarvestBees + p.Stats.HarvestBonus;
                for (int i = 0; i < n; i++)
                {
                    float a = -MathX.Pi / 2f + (i - (n - 1) / 2f) * 1.1f + Rand(-0.25f, 0.25f);
                    HatchFreeBee(p, dead.Pos + V2.FromAngle(a) * 6f, V2.FromAngle(a) * 160f);
                }
                // Pos2: (the owner's id, bees); Radius: the enemy's size
                BroadcastFx(FxKind.HoneyHarvest, dead.Pos, new V2(p.Id, n), Kits.Get(ZoneKind.HoneyPuddle).Color, dead.Radius, 0.9f, Sfx.BeeHarvest);
                return;
            }
        }

        /// Host, every tick the Honeybee Staff is out (and you're up): the spray and the honey meter.
        void TickHoneybee(Player p, float dt)
        {
            if (p.HoneyOn && (p.StunT > 0f || p.SwallowT > 0f || p.HoneyFill <= 0f))
                p.HoneyOn = false;
            if (!p.HoneyOn)
            {
                if (p.HoneyHeld && p.HoneyFill <= 0f)
                    return;  // run dry with Alt still held: it refills once you let go
                p.HoneyWait -= dt;
                if (p.HoneyWait <= 0f)
                    p.HoneyFill = Math.Min(HoneyMax, p.HoneyFill + HoneyRegen * dt);
                return;
            }
            p.HoneyWait = HoneyRegenWait;
            p.HoneyFill = Math.Max(0f, p.HoneyFill - HoneyDrain * dt);
            p.HoneyGlobT -= dt;
            while (p.HoneyGlobT <= 0f)
            {
                p.HoneyGlobT += 1f / HoneyRate;
                SprayGlob(p);
            }
        }

        void SprayGlob(Player p)
        {
            float a = (p.AimAt - p.Pos).IsZero ? p.Aim : (p.AimAt - p.Pos).Angle;
            a += Rand(-HoneySpread, HoneySpread);
            float range = Rand(HoneyRangeMin, HoneyRangeMax), speed = HoneySpeed * Rand(0.9f, 1.1f);
            V2 dir = V2.FromAngle(a);
            var b = SpawnBullet(Defs.HoneyGlob, p.Pos + dir * (p.Def.BodyR + 14f), dir * speed, 0f, range / speed, 0f, p.Id);
            b.Burst = 1;  // lands where it stops (MoveBullets: LandHoney)
        }

        /// Host: a honey glob comes down: it grows a puddle of yours it lands in, or starts a new one.
        void LandHoney(Bullet b)
        {
            Player p;
            if (!Players.TryGetValue(b.Owner, out p))
                return;
            float size = p.Stats.PuddleSizeMult;
            foreach (var z in Zones.Values)
                if (z.Kind == ZoneKind.HoneyPuddle && z.Owner == p.Id && b.Pos.CloserThan(z.Pos, z.Radius * PuddleMerge))
                {
                    z.Radius = Math.Min(PuddleMaxR * size, z.Radius + PuddleGrow * size);
                    z.T = Math.Max(z.T, PuddleTime);
                    return;
                }
            AddZone(ZoneKind.HoneyPuddle, p, b.Pos, PuddleR * size, PuddleTime);
        }

        /// The Honeybee Staff was put away (or you went down): the spray stops.
        void ClearHoneybee(Player p)
        {
            p.HoneyOn = p.HoneyHeld = false;
            p.HoneyGlobT = 0f;
        }

        /// Host: Alt pressed or let go with the Honeybee Staff.
        void HostHoney(Player p, bool on)
        {
            if (p.Weapon.Id != WeaponId.HoneybeeStaff)
                return;
            p.HoneyHeld = on;
            if (!on)
            {
                p.HoneyOn = false;
                return;
            }
            if (p.HoneyOn || p.StunT > 0f || p.SwallowT > 0f || p.HoneyFill < HoneyMin)
                return;
            p.HoneyOn = true;
            p.HoneyGlobT = 0f;
            BroadcastSound(Sfx.HoneySpray);
        }

        /// Your own game: Alt with the Honeybee Staff is held, so both edges go to the host.
        bool LocalHoneySpray(Player me, bool pressed, bool released, V2 aimAt)
        {
            if (me.Weapon.Id != WeaponId.HoneybeeStaff)
                return false;
            if (!pressed && !released)
                return true;
            byte kind = pressed ? WeaponAlt.HoneyOn : WeaponAlt.HoneyOff;
            if (IsHost)
                HostWeaponDash(MyId, kind, aimAt);
            else
            {
                var w = Proto.Begin(Msg.WeaponDash);
                w.Write(kind);
                w.Write(aimAt);
                session.SendToHost(Proto.End(w));
            }
            return true;
        }

        /// From HostWeaponDash: the Honeybee Staff's kinds.
        bool HostHoneyDash(Player p, int kind)
        {
            if (kind != WeaponAlt.HoneyOn && kind != WeaponAlt.HoneyOff)
                return false;
            HostHoney(p, kind == WeaponAlt.HoneyOn);
            return true;
        }

        // --- Network: the player's Honeybee Staff fields (SyncPlayer) ---

        void SyncHoneybee(NetSync s, Player p)
        {
            s.Float(ref p.HoneyFill);  // the Honeybee Staff
            s.Bool(ref p.HoneyOn);
        }

        /// WeaponDef.BotAlt (BotWeaponAlt.cs): spray a group a little way off while the meter lasts (held)
        static bool HoneybeeStaffBotAlt(Game g, AltView v, float dt, bool late, ref bool firing, ref V2 aimAt)
        {
            var me = v.Me;
            var e = v.ShootAt;
            if (g.botAltWas)
                return me.HoneyFill > 10f && e != null && v.ShootD < 260f;
            if (e == null || v.ShootD < 100f || v.ShootD > 250f || me.HoneyFill < 40f || !g.Tap(g.EnemiesNear(e.Pos, 120f) >= 2, 1f))
                return false;
            aimAt = e.Pos;
            return true;
        }
    }
}
