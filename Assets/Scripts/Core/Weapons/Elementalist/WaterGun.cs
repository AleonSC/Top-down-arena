namespace Arena
{
    /// The Water Gun, a variant of the Flamethrower (Tank Elementalist). Its held stream and Alt are shared with it: FlameStream.cs.
    public partial class Game
    {
        /// Its entry (ElementalistWeapons, Elementalist.cs): its numbers, its place in the lobby and its text.
        static WeaponDef WaterGunDef() => new WeaponDef
        {
            Damage = 5f, FireInterval = 0.07f, Speed = 640f, Life = 0.55f, Reach = 370f, Grow = 0.25f, BotRange = 300f,
            Id = WeaponId.WaterGun, Kit = Kit.Elementalist, Role = Role.Tank, Choice = 4, Variant = true, Sound = Sfx.SpellFrost,
            Range = FtRangeOf,
            BotAlt = FlameBotAlt,
            Name = "Water Gun",
            Desc = "Primary Fire: Hold for a long jet of water to your cursor that tapers into a splash: wet enemies are slowed. Tap to send a wave that splashes.\n\nAlternative Fire: The jet breaks off into a water orb you drag round while you hold Fire; let go and it splashes.",
            ExtraDesc = "+100% damage and 25% more reach",
        };
    }
}
