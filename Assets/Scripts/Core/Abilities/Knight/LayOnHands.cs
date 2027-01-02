namespace Arena
{
    /// Lay on Hands (Healer Knight): heals the most hurt ally in reach (you too), or stands a downed one back up.
    /// Mastered: the others near them heal half as much.
    public partial class Game
    {
        /// Its entry (KnightAbilities, Knight.cs): name, cooldown, text, and when a bot uses it.
        static AbilityDef LayOnHandsDef() => new AbilityDef
        {
            Id = AbilityId.LayOnHands, Kit = Kit.Knight, Role = Role.Healer, Choice = 2,
            Name = "Lay on Hands", Cooldown = 18f, Desc = "Heal the most hurt ally, or revive a downed one.",
            Capstone = "Also heals everyone else near them for half as much.",
            Bot = b => b.AllyHurt,
        };

        /// Its upgrade card (KnightCards, Knight.cs).
        static UpgradeDef LayOnHandsCard() => new UpgradeDef { Rarity = Rarity.Rare, RequiresAbility = AbilityId.LayOnHands, MaxStacks = 2, Name = "Miracle", Desc = "Lay on Hands heals 60% more and reaches 30% further", Apply = s => s.LayMult += 0.6f };

        const float LayRange = 300f, LayHeal = 70f, LayRevive = 0.5f;  // (the share of their health a downed ally gets up with)
        const float LaySplash = 35f, LaySplashRange = 200f;  // mastered

        void CastLayOnHands(Player p, bool cap)
        {
            float range = LayRange * (1f + 0.5f * (p.Stats.LayMult - 1f));
            Player best = null;
            foreach (var q in Players.Values)
            {
                if (q.Pos.FartherThan(p.Pos, range))
                    continue;
                if (best == null || q.Downed && !best.Downed || q.Downed == best.Downed && q.Hp / q.MaxHp < best.Hp / best.MaxHp)
                    best = q;
            }
            if (best != null)
            {
                if (best.Downed)
                    RevivePlayer(best, LayRevive, p);
                else
                    Heal(best, LayHeal * p.Stats.LayMult, p);
                castHits++;
                if (best != p)
                    BroadcastFx(FxKind.Link, p.Pos, best.Pos, new Rgba(1f, 0.95f, 0.6f), 0f, 0.5f, Sfx.None);
                BroadcastFx(FxKind.Ring, best.Pos, new Rgba(1f, 0.95f, 0.6f), 70f, 0.5f, Sfx.LayOnHands);
                if (cap)
                    foreach (var q in Players.Values)
                        if (q != best && !q.Downed && q.Pos.CloserThan(best.Pos, LaySplashRange))
                            Heal(q, LaySplash * p.Stats.LayMult, p);
            }
        }
    }
}
