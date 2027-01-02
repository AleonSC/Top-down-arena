using System;
using System.Collections.Generic;

namespace Arena
{
    /// The DPS Arcanist's Rift Orb (weapon 2; Docs/Arcanist.md). Fire lobs a violet orb at the cursor (RiftFly px/s, up to
    /// RiftReach; Piercing Rounds farther). It flies over everything and, where it lands, opens for RiftTime as a well
    /// (RiftR, x the area cards) that pulls regular enemies in (RiftPull px/s), slows heavy ones (RiftHeavySlow), leaves bosses
    /// be and grinds everything inside for the weapon's damage a second. At most RiftMax orbs (+1 per extra projectile, which also
    /// makes every orb RiftExtraPower stronger): a shot
    /// past that collapses the oldest. Alt collapses every orb you have out, flying or not: RiftBurstDmg, +RiftBurstPer for
    /// each enemy inside (up to RiftBurstPerMax of them), in RiftBurst, and a shove outward. An orb whose time runs out
    /// collapses at RiftFizzle of that.
    /// Each orb is a ZoneKind.RiftOrb zone (no protocol field): Radius is RiftFlyR while it flies (the look draws the orb) and
    /// the well's once it lands; Aim counts the enemies inside (the look's gold pips). Host fields: Landed, Origin (where it
    /// lands), TickT (the grind's clock), Quiet (collapsed). Look: Game/RiftGrimoireLook.cs. Test: `run.sh 1 1 arcanist`.
    public partial class Game
    {
        /// Its entry (ArcanistWeapons, Arcanist.cs): its numbers, its place in the lobby and its text.
        // Damage: the well's grind each second (RiftOrb.cs)
        static WeaponDef RiftOrbDef() => new WeaponDef
        {
            Damage = 20f, FireInterval = 0.8f, Speed = RiftFly, Life = RiftReach / RiftFly, BotRange = 320f,
            Id = WeaponId.RiftOrb, Kit = Kit.Arcanist, Role = Role.Dps, Choice = 1, Sound = Sfx.RiftOrbLob,
            BotAlt = RiftOrbBotAlt,
            Range = (g, p, w, x) => RiftReach * PierceReach(p),
            Name = "Rift Orb",
            Desc = "Primary Fire: Lob an orb that opens a rift where it lands, pulling enemies in and grinding them for 4 s. Two can be out at once.\n\nAlternative Fire: Collapse every orb at once, harder for each enemy caught inside.",
            ExtraDesc = "+1 orb out at once, and every orb 20% stronger",
        };

        public const float RiftFly = 420f, RiftReach = 380f, RiftFlyR = 11f, RiftR = 60f, RiftTime = 4f, RiftPull = 170f, RiftPullBand = 24f;
        public const float RiftHeavySlow = 0.6f, RiftTick = 0.25f, RiftExtraPower = 0.2f;
        public const float RiftBurst = 80f, RiftBurstDmg = 45f, RiftBurstPer = 8f, RiftShove = 45f, RiftFizzle = 0.5f;
        public const int RiftMax = 2, RiftBurstPerMax = 5;

        readonly List<Zone> riftMine = new List<Zone>();
        readonly List<Enemy> riftIn = new List<Enemy>();

        /// This player's orbs, oldest first (host).
        List<Zone> RiftOrbsOf(Player p)
        {
            riftMine.Clear();
            foreach (var z in Zones.Values)
                if (z.Kind == ZoneKind.RiftOrb && z.Owner == p.Id && !z.Quiet && z.T > 0f)
                    riftMine.Add(z);
            riftMine.Sort((a, b) => a.Id.CompareTo(b.Id));
            return riftMine;
        }

        /// How many orbs a player may have out: RiftMax, +1 per extra projectile.
        public int RiftCap(Player p) => RiftMax + ExtraShots(p);

        /// Host, Fire: one orb lobbed at the cursor; past the cap, the oldest collapses first.
        void FireRiftOrb(Player p, V2 muzzle)
        {
            var mine = RiftOrbsOf(p);
            if (mine.Count >= RiftCap(p))
                CollapseRift(mine[0], 1f);
            V2 at = ClampToArena(p.Pos + (p.AimAt - p.Pos).LimitLength(RiftReach * PierceReach(p)), 10f);
            var z = AddZone(ZoneKind.RiftOrb, p, muzzle, RiftFlyR, RiftTime);
            z.Origin = at;
            z.Aim = 0f;
            z.DmgMult *= 1f + RiftExtraPower * ExtraShots(p);  // each extra projectile: every orb a little stronger too
            p.Run.ShotsFired++;
            BroadcastSound(Sfx.RiftOrbLob);
        }

        /// Host, Alt: every orb of yours collapses where it is. False with none out.
        bool CollapseRifts(Player p)
        {
            var mine = RiftOrbsOf(p);
            if (mine.Count == 0)
                return false;
            foreach (var z in mine.ToArray())
                CollapseRift(z, 1f);
            return true;
        }

        /// The well's reach once it has landed (the area cards widen it).
        float RiftRadius(Player p) => RiftR * (p != null ? AreaMult(p) : 1f);

        /// Host, from TickArcanist: an orb flies to where it lands, then its well pulls and grinds.
        void TickRiftOrb(Zone z, float dt)
        {
            if (z.Quiet)
                return;
            Player owner = PlayerOrNull(z.Owner);
            if (!z.Landed)
            {
                z.T = Math.Min(z.Duration, z.T + dt);  // (its time starts once it lands)
                V2 to = z.Origin - z.Pos;
                float step = RiftFly * dt;
                if (to.Length > step)
                {
                    z.Pos += to.Normalized() * step;
                    return;
                }
                z.Pos = z.Origin;
                z.Landed = true;
                z.Radius = RiftRadius(owner);
                z.T = z.Duration;
                BroadcastFx(FxKind.Ring, z.Pos, z.Def.Color, z.Radius, 0.35f, Sfx.None);
                return;
            }
            bool grind = (z.TickT += dt) >= RiftTick;
            if (grind)
                z.TickT -= RiftTick;
            int inside = 0;
            float reach = z.Radius + RiftPullBand;
            foreach (var e in AllFoes(by: z.Owner))
            {
                if (!Targetable(e) || e.Pos.FartherThan(z.Pos, reach + e.Radius))
                    continue;
                bool within = e.Pos.CloserThan(z.Pos, z.Radius + e.Radius * 0.5f);
                if (within)
                {
                    inside++;
                    if (grind)
                        HurtEnemy(e, Defs.WeaponOf(WeaponId.RiftOrb).Damage * RiftTick * z.DmgMult, z.Owner);
                }
                if (Heavy(e) && !e.Def.IsBoss)
                    Slow(e, 0.2f, RiftHeavySlow);
                V2 d = z.Pos - e.Pos;
                float len = d.Length;
                if (len > 10f)
                    PushFoe(e, d / len * Math.Min(len - 8f, RiftPull * (0.7f + 0.3f * Math.Min(1f, len / reach)) * dt));
            }
            z.Aim = inside;
        }

        /// Host: an orb collapses where it is (`mult` 1, or RiftFizzle when its time ran out): the burst hits everything in
        /// RiftBurst, harder for each enemy caught, and shoves it out from the middle.
        void CollapseRift(Zone z, float mult)
        {
            if (z.Quiet)
                return;
            z.Quiet = true;
            z.T = 0f;  // TickZones takes it away (ArcZoneEnds leaves it be: Quiet)
            Player owner = PlayerOrNull(z.Owner);
            float reach = RiftBurst * (owner != null ? AreaMult(owner) : 1f) * (z.Landed ? 1f : 0.7f);
            riftIn.Clear();
            foreach (var e in AllFoes(by: z.Owner))
                if (Targetable(e) && e.Pos.CloserThan(z.Pos, reach + e.Radius))
                    riftIn.Add(e);
            int caught = 0;
            foreach (var e in riftIn)
                if (e.Pos.CloserThan(z.Pos, z.Radius + e.Radius * 0.5f) || !z.Landed)
                    caught++;
            caught = Math.Min(caught, RiftBurstPerMax);
            float dmg = (RiftBurstDmg + RiftBurstPer * caught) * mult * z.DmgMult;
            foreach (var e in riftIn)
            {
                HurtEnemy(e, dmg, z.Owner);
                PushFoeFrom(e, z.Pos, RiftShove * mult);
            }
            BroadcastFx(FxKind.RiftCollapse, z.Pos, new V2(caught, mult), z.Def.Color, reach, 0.55f, mult >= 1f ? Sfx.RiftOrbCollapse : Sfx.None);
        }

        /// WeaponDef.BotAlt: collapse once three enemies are inside the orbs (or two when things turn dangerous).
        static bool RiftOrbBotAlt(Game g, AltView v, float dt, bool late, ref bool firing, ref V2 aimAt)
        {
            if (late)
                return false;
            int inside = 0;
            foreach (var z in g.Zones.Values)
                if (z.Kind == ZoneKind.RiftOrb && z.Owner == v.Me.Id)
                    inside += (int)z.Aim;
            return g.Tap(inside >= (g.BotDanger >= 2f ? 2 : 3), 0.8f);
        }
    }
}
