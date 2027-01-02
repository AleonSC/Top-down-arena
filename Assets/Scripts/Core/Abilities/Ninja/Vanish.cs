namespace Arena
{
    /// Vanish (DPS Ninja): enemies lose you, and your next hit is an ambush (NinjaHitMult, Ninja.cs). Mastered: it also erases enemy bullets round you.
    public partial class Game
    {
        /// Its entry (NinjaAbilities, Ninja.cs): name, cooldown, text, and when a bot uses it.
        static AbilityDef VanishDef() => new AbilityDef
        {
            Id = AbilityId.Vanish, Kit = Kit.Ninja, Role = Role.Dps, Choice = 1,
            Name = "Vanish", Cooldown = 16f, Desc = "Enemies lose track of you and your next hit deals double.",
            Capstone = "Erases enemy bullets around you when you vanish.",
            Bot = b => b.Danger,
        };

        /// Its upgrade card (NinjaCards, Ninja.cs).
        static UpgradeDef VanishCard() => new UpgradeDef { Rarity = Rarity.Rare, RequiresAbility = AbilityId.Vanish, MaxStacks = 2, Name = "Unseen Blade", Desc = "Vanish lasts 1.5 s longer and your ambush hit deals one more times its damage",
            Apply = s => { s.VanishBonusTime += 1.5f; s.AmbushMult += 1f; } };

        const float VanishTime = 3f, AmbushGrace = 1f;  // the ambush still counts this long after you're seen again
        const float VanishClear = 160f;  // mastered

        void CastVanish(Player p, bool cap)
        {
            p.VanishT = VanishTime + p.Stats.VanishBonusTime;
            p.AmbushT = p.VanishT + AmbushGrace;
            p.VanishFrom = p.Pos;
            foreach (var e in Enemies.Values)
                if (e.TargetId == p.Id)
                    e.RetargetT = 0f;  // they look for someone else
            if (cap)
                EraseEnemyBullets(p.Pos, VanishClear);
            BroadcastFx(FxKind.Ring, p.Pos, new Rgba(0.45f, 0.4f, 0.65f), 45f, 0.35f, Sfx.NinjaVanish);
        }
    }
}
