namespace Arena
{
    /// Blossom Storm (Healer Ninja's ultimate): while the petals blow, every ally heals and enemy bullets near them vanish. Mastered: it lasts longer.
    public partial class Game
    {
        /// Its entry (NinjaAbilities, Ninja.cs): name, cooldown, text, and when a bot uses it.
        static AbilityDef BlossomStormDef() => new AbilityDef
        {
            Id = AbilityId.BlossomStorm, Kit = Kit.Ninja, Role = Role.Healer, Choice = AbilityDef.Ult,
            Name = "Blossom Storm", Cooldown = 80f, Desc = "Petals heal the whole party and erase enemy bullets.",
            Capstone = "Lasts 8 s.",
            Bot = b => b.AllyHurt,
        };

        const float BlossomTime = 5f, BlossomTimeMastered = 8f, BlossomHeal = 20f, BlossomClear = 100f;  // healing a second; the px round each ally kept clear of bullets
        const float BlossomWindEvery = 1.2f;  // (its sound)

        void CastBlossomStorm(Player p, bool cap)
        {
            p.UltT = cap ? BlossomTimeMastered : BlossomTime;
            BroadcastFx(FxKind.Ring, p.Pos, new Rgba(1f, 0.7f, 0.85f), 160f, 0.6f, Sfx.BlossomStormCast);
        }

        /// Host, every tick, for each player (TickNinjas).
        void TickBlossomStorm(Player p, float dt)
        {
            if (p.UltT > 0f && p.Slots[Upgrades.UltSlot].Id == AbilityId.BlossomStorm)
            {
                HeldCue(p, Sfx.BlossomStormWind, BlossomWindEvery);  // the petals' wind while it lasts (SoldierCallings.cs)
                foreach (var q in Players.Values)
                {
                    if (q.Downed)
                        continue;
                    Heal(q, BlossomHeal * dt, p);
                    EraseEnemyBullets(q.Pos, BlossomClear);
                }
            }
        }
    }
}
