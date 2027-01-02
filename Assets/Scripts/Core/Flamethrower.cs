namespace Arena
{
    /// The Flamethrower (Tank Elementalist). Its held stream, shared with the Water Gun and the Gale Gun, and their Alts: FlameStream.cs.
    public partial class Game
    {
        /// Its entry (ElementalistWeapons, Elementalist.cs): its numbers, its place in the lobby and its text.
        static WeaponDef FlamethrowerDef() => new WeaponDef
        {
            Damage = 3f, FireInterval = 0.06f, Speed = 480f, Life = 0.4f, Reach = 240f, Grow = 0.25f, BotRange = 160f,
            Id = WeaponId.Flamethrower, Kit = Kit.Elementalist, Role = Role.Tank, Choice = 0, Sound = Sfx.SpellFire,
            Range = FtRangeOf,
            BotAlt = FlameBotAlt,
            Name = "Flamethrower",
            Desc = "Primary Fire: Hold for a stream of fire that reaches your cursor and burns everything it touches; drag it all the way round you. Tap to send a burst of fire.\n\nAlternative Fire: The stream breaks off into a fireball you drag round with your cursor while you hold Fire; let go and it bursts.",
            ExtraDesc = "+50% damage and 25% more reach",
        };

        /// Its upgrade card (ElementalistCards, Elementalist.cs).
        static UpgradeDef FlamethrowerCard() => new UpgradeDef { Rarity = Rarity.Rare, Weapons = new[] { WeaponId.Flamethrower }, MaxStacks = 2, Name = "Napalm", Desc = "The Flamethrower's stream reaches 15% farther, and its burn is 40% hotter",
            Apply = s => { s.FlameReachMult += 0.15f; s.FlameBurnMult += 0.4f; } };

        public const float FlameBurn = 5f, FlameBurnTime = 3f, FlamePierced = 1f / 3f;  // the Flamethrower sets what it hits burning: 5 a second for 3 s; past the first enemy its stream does a third
    }
}
