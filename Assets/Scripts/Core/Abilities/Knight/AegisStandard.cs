using System;

namespace Arena
{
    /// Aegis Standard (Tank Knight's ultimate, key 3): a planted banner (throwing, standing and lifting it: KnightBanners.cs). Allies inside wear a
    /// shield of StdShield (mastered StdShieldMastered) that fills when they step in and regenerates StdShieldRegen a second once StdShieldDelay s
    /// (mastered StdShieldDelayMastered) pass without a hit; out of the ring it fades over StdShieldFade s. It soaks damage before any other shield
    /// (`StdShieldSoak`, from Combat.cs `Damage`). `Player.StdShieldHp`/`StdShieldMax` are replicated for the look.
    public partial class Game
    {
        /// Its entry (BannerUltimates, KnightBanners.cs): name, cooldown, text, and when a bot uses it.
        static AbilityDef AegisStandardDef() => new AbilityDef
        {
            Id = AbilityId.AegisStandard, Kit = Kit.Knight, Role = Role.Tank, Choice = AbilityDef.Ult, UltKey = 3,
            Name = "Aegis Standard", Cooldown = StdShieldCooldown,
            Desc = "Plant a standard for 60 s: allies inside wear an 80-point shield that regenerates. Press again to lift it.",
            Capstone = "A 120-point shield that starts regenerating after 0.75 s.",
            Bot = b => b.HaveTarget && b.TargetD < 600f,
        };

        public const float StdShieldRadius = 220f, StdShield = 80f, StdShieldMastered = 120f, StdShieldRegen = 25f, StdShieldDelay = 1.5f, StdShieldDelayMastered = 0.75f, StdShieldFade = 1.5f, StdShieldCooldown = 75f;

        /// Host, every tick, for each player: the Aegis Standard's shield fills, regenerates or fades.
        void TickStdShield(Player q, float dt)
        {
            Zone best = null;
            if (!q.Downed)
                foreach (var z in Zones.Values)
                    if (z.Kind == ZoneKind.AegisStandard && InBanner(z, q.Pos) && (best == null || z.Cap && !best.Cap))
                        best = z;
            q.StdShieldHitT += dt;
            if (best == null)
            {
                q.StdShieldIn = false;
                if (q.StdShieldHp > 0f)
                    q.StdShieldHp = Math.Max(0f, q.StdShieldHp - Math.Max(1f, q.StdShieldMax) / StdShieldFade * dt);
                if (q.StdShieldHp <= 0f)
                    q.StdShieldMax = 0f;
                return;
            }
            float max = (best.Cap ? StdShieldMastered : StdShield) * best.HealMult;
            float delay = best.Cap ? StdShieldDelayMastered : StdShieldDelay;
            q.StdShieldMax = max;
            if (!q.StdShieldIn && q.StdShieldHitT >= delay)
                q.StdShieldHp = max;  // stepping in fills it (not straight after a hit: no stepping out and back to dodge the wait)
            q.StdShieldIn = true;
            if (q.StdShieldHitT >= delay && q.StdShieldHp < max)
                q.StdShieldHp = Math.Min(max, q.StdShieldHp + StdShieldRegen * best.HealMult * dt);
            q.StdShieldHp = Math.Min(q.StdShieldHp, max);
        }

        /// Combat.cs Damage: the Aegis shield takes what it can before any other shield. Returns what gets through.
        float StdShieldSoak(Player p, float amount)
        {
            if (amount <= 0f)
                return amount;
            if (p.StdShieldMax > 0f)
                p.StdShieldHitT = 0f;  // any hit inside holds back the regeneration
            if (p.StdShieldHp <= 0f)
                return amount;
            float soak = Math.Min(p.StdShieldHp, amount);
            p.StdShieldHp -= soak;
            return amount - soak;
        }
    }
}
