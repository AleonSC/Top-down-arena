namespace Arena
{
    /// Healing Rain (Healer Elementalist): rain at your cursor heals allies in it, slows enemies and soaks them (what it heals a second and how
    /// much it slows are the zone's, HealingRainZone below). Mastered: it lasts longer and helps revives.
    public partial class Game
    {
        /// Its entry (ElementalistAbilities, Elementalist.cs): name, cooldown, text, and when a bot uses it.
        static AbilityDef HealingRainDef() => new AbilityDef
        {
            Id = AbilityId.HealingRain, Kit = Kit.Elementalist, Role = Role.Healer, Choice = 0,
            Name = "Healing Rain", Cooldown = 16f, Desc = "A rain at your cursor that heals allies, and slows and soaks enemies.",
            Capstone = "Lasts 10 s, and downed allies inside revive twice as fast.",
            Bot = b => b.AllyHurt,
        };

        /// Its upgrade card (ElementalistCards, Elementalist.cs).
        static UpgradeDef HealingRainCard() => new UpgradeDef { Rarity = Rarity.Rare, RequiresAbility = AbilityId.HealingRain, MaxStacks = 2, Name = "Monsoon", Desc = "Healing Rain is 40% wider and heals 40% more",
            Apply = s => { s.RainRadiusMult += 0.4f; s.RainHealMult += 0.4f; } };

        /// What its ground does (Kits.Zones).
        internal static ZoneDef HealingRainZone() => new ZoneDef { Name = "Healing Rain", Color = new Rgba(0.4f, 0.85f, 0.5f), HealRate = 8f, Slow = 0.3f };  // the Healer Elementalist's rain (Docs/HealingRain.md)

        const float HealRainRadius = 130f, HealRainTime = 6f, HealRainTimeMastered = 10f;
        public const float RainWetTime = 2f;  // it soaks the enemies in it for this long after they leave

        void CastHealingRain(Player p, V2 target, bool cap)
        {
            var rain = AddZone(ZoneKind.HealingRain, p, target, HealRainRadius * p.Stats.RainRadiusMult, cap ? HealRainTimeMastered : HealRainTime);  // Monsoon: wider, heals more
            rain.ExtraRevive = cap ? 1f : 0f;
            rain.HealMult *= p.Stats.RainHealMult;
            BroadcastFx(FxKind.Ring, target, Kits.Get(ZoneKind.HealingRain).Color, rain.Radius, 0.4f, Sfx.HealRainCast);
        }
    }
}
