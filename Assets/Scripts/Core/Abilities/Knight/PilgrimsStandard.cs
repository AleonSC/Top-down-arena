namespace Arena
{
    /// Pilgrim's Standard (Healer Knight's ultimate, key 1): a planted banner (KnightBanners.cs). Allies inside heal PilgrimHeal (mastered
    /// PilgrimHealMastered) of their max health a second, in ticks of PilgrimTick s; downed allies inside are stood back up PilgrimRevive faster.
    public partial class Game
    {
        /// Its entry (BannerUltimates, KnightBanners.cs): name, cooldown, text, and when a bot uses it.
        static AbilityDef PilgrimsStandardDef() => new AbilityDef
        {
            Id = AbilityId.PilgrimsStandard, Kit = Kit.Knight, Role = Role.Healer, Choice = AbilityDef.Ult, UltKey = 1,
            Name = "Pilgrim's Standard", Cooldown = PilgrimCooldown,
            Desc = "Plant a standard for 60 s: allies inside heal 4% of their max health a second. Press again to lift it.",
            Capstone = "Allies inside heal 5% a second.",
            Bot = b => b.HaveTarget && b.TargetD < 600f,
        };

        public const float PilgrimRadius = 230f, PilgrimHeal = 0.04f, PilgrimHealMastered = 0.05f, PilgrimTick = 0.5f, PilgrimRevive = 0.5f, PilgrimCooldown = 80f;

        /// Host, every tick, while it stands (TickBanner); `o` is its owner.
        void TickPilgrim(Zone z, Player o, float dt)
        {
            foreach (var q in Players.Values)
                if (q.Downed && InBanner(z, q.Pos))
                {
                    q.Revive += dt / D(DiffKnob.ReviveTime) * PilgrimRevive;  // on top of the normal revive
                    q.ReviveBy = z.Owner;
                }
            z.TickT += dt;
            while (z.TickT >= PilgrimTick)
            {
                z.TickT -= PilgrimTick;
                float rate = z.Cap ? PilgrimHealMastered : PilgrimHeal;
                foreach (var q in Players.Values)
                    if (!q.Downed && InBanner(z, q.Pos))
                        Heal(q, q.MaxHp * rate * PilgrimTick * z.HealMult, o, "Pilgrim's Standard");
            }
        }
    }
}
