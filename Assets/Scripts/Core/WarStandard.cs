using System;

namespace Arena
{
    /// War Standard (DPS Knight's ultimate, key 2): a planted banner (KnightBanners.cs). Allies inside attack WarFire faster and deal WarDmg more
    /// damage (mastered WarFireMastered, WarDmgMastered). Worked out from the replicated zone on every screen (`WarFireMult` in Weapons.cs
    /// `FireRate`, `WarDmgMult` in Combat.cs `HurtEnemy`), so your own swings speed up on your own game too.
    public partial class Game
    {
        /// Its entry (BannerUltimates, KnightBanners.cs): name, cooldown, text, and when a bot uses it.
        static AbilityDef WarStandardDef() => new AbilityDef
        {
            Id = AbilityId.WarStandard, Kit = Kit.Knight, Role = Role.Dps, Choice = AbilityDef.Ult, UltKey = 2,
            Name = "War Standard", Cooldown = WarCooldown,
            Desc = "Plant a standard for 60 s: allies inside attack 40% faster and hit 25% harder. Press again to lift it.",
            Capstone = "+55% attack speed and +35% damage.",
            Bot = b => b.HaveTarget && b.TargetD < 300f,
        };

        public const float WarRadius = 210f, WarFire = 0.4f, WarFireMastered = 0.55f, WarDmg = 0.25f, WarDmgMastered = 0.35f, WarCooldown = 70f;

        /// War Standard: how much faster this player attacks (1 outside any). Every screen works it out from the zones.
        public float WarFireMult(Player p)
        {
            float best = 0f;
            if (p.Downed)
                return 1f;
            foreach (var z in Zones.Values)
                if (z.Kind == ZoneKind.WarStandard && InBanner(z, p.Pos))
                    best = Math.Max(best, z.Cap ? WarFireMastered : WarFire);
            return 1f + best;
        }

        /// War Standard: how much harder this player's hits land (1 outside any).
        float WarDmgMult(int attacker)
        {
            Player p;
            if (attacker <= 0 || !Players.TryGetValue(attacker, out p) || p.Downed)
                return 1f;
            float best = 0f;
            foreach (var z in Zones.Values)
                if (z.Kind == ZoneKind.WarStandard && InBanner(z, p.Pos))
                    best = Math.Max(best, z.Cap ? WarDmgMastered : WarDmg);
            return 1f + best;
        }
    }
}
