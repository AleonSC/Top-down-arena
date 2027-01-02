namespace Arena
{
    /// The Gale Gun, a variant of the Flamethrower (Tank Elementalist). Its held stream and Alt are shared with it: FlameStream.cs.
    public partial class Game
    {
        /// Its entry (ElementalistWeapons, Elementalist.cs): its numbers, its place in the lobby and its text.
        static WeaponDef GaleGunDef() => new WeaponDef
        {
            Damage = 2.5f, FireInterval = 0.06f, Speed = 560f, Life = 0.4f, Reach = 260f, Grow = 0.25f, BotRange = 180f,
            Id = WeaponId.GaleGun, Kit = Kit.Elementalist, Role = Role.Tank, Choice = 5, Variant = true, Sound = Sfx.GaleHum,
            Range = FtRangeOf,
            BotAlt = FlameBotAlt,
            Name = "Gale Gun",
            Desc = "Primary Fire: Hold for a wide fan of cutting wind to your cursor: it slices enemies (they bleed) and slows them. Tap to send a wide gust.\n\nAlternative Fire: The wind breaks off into a whirlwind you drag round while you hold Fire: it pulls enemies in, and throws them out when you let go.",
            ExtraDesc = "+50% damage and 25% more reach",
        };
    }
}
