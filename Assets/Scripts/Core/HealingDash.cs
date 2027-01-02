using System;

namespace Arena
{
    /// Healing Dash (Healer Ninja): you sprint, and every few steps leave a footprint that heals whoever stands in it.
    /// Mastered: the sprint is longer.
    public partial class Game
    {
        /// Its entry (NinjaAbilities, Ninja.cs): name, cooldown, text, and when a bot uses it.
        static AbilityDef HealingDashDef() => new AbilityDef
        {
            Id = AbilityId.HealingDash, Kit = Kit.Ninja, Role = Role.Healer, Choice = 0,
            Name = "Healing Dash", Cooldown = 15f, Desc = "Sprint, leaving footprints that heal you and allies.",
            Capstone = "The sprint lasts 4.5 s.",
            Bot = b => b.AllyHurt,
        };

        /// Its upgrade card (NinjaCards, Ninja.cs).
        static UpgradeDef HealingDashCard() => new UpgradeDef { Rarity = Rarity.Rare, RequiresAbility = AbilityId.HealingDash, MaxStacks = 2, Name = "Morning Dew", Desc = "Healing Dash's footprints heal 50% more and are 25% bigger",
            Apply = s => { s.MistHealMult += 0.5f; s.MistRadiusMult += 0.25f; } };

        public const float HealDashTime = 3f, HealDashTimeMastered = 4.5f, HealDashSpeed = 1.7f;  // the sprint: how long, and how much faster you are
        public const float FootprintLife = 6f, FootprintStep = 64f, FootprintRadius = 40f, FootprintHeal = 12f;  // how long a footprint lasts, the gap between them, their radius, healing a second

        void CastHealingDash(Player p, bool cap, float pw)
        {
            p.DashT = cap ? HealDashTimeMastered : HealDashTime;
            p.DashHeal = p.Stats.MistHealMult * pw;
            p.DashRadius = FootprintRadius * p.Stats.MistRadiusMult;
            p.DashLast = p.Pos;
            DropFootprint(p, p.Aim);
            BroadcastFx(FxKind.Ring, p.Pos, Kits.Get(ZoneKind.HealingFootprint).Color, 80f, 0.45f, Sfx.HealingDashMist);
        }

        /// A Healing Dash footprint goes down where the ninja stands, pointing the way it runs (Aim; the side is the zone's id).
        void DropFootprint(Player p, float heading)
        {
            var z = AddZone(ZoneKind.HealingFootprint, p, p.Pos, p.DashRadius, FootprintLife);
            z.HealMult = p.DashHeal;
            z.Aim = heading;
        }

        /// Healing Dash: the sprinting ninja leaves a footprint every FootprintStep px, and whoever stands in any footprint heals
        /// (once, however many overlap: the best one counts).
        void TickMists(float dt)
        {
            foreach (var p in Players.Values)
                if (p.DashT > 0f && !p.Downed && p.Pos.FartherOrAt(p.DashLast, FootprintStep))
                {
                    V2 d = p.Pos - p.DashLast;
                    DropFootprint(p, (float)Math.Atan2(d.Y, d.X));
                    p.DashLast = p.Pos;
                }
            foreach (var q in Players.Values)
            {
                if (q.Downed)
                    continue;
                Zone best = null;
                foreach (var z in Zones.Values)
                    if (z.Kind == ZoneKind.HealingFootprint && q.Pos.WithinReach(z.Pos, z.Radius) && (best == null || z.HealMult > best.HealMult))
                        best = z;
                if (best != null)
                    Heal(q, FootprintHeal * best.HealMult * dt, PlayerOrNull(best.Owner));
            }
        }
    }
}
