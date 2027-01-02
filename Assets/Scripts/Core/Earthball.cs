namespace Arena
{
    /// The Earthball, a variant of the Fireball (DPS Elementalist). Its tap, its charge and its Alt are shared with it: BallCharge.cs, BallLob.cs.
    public partial class Game
    {
        /// Its entry (ElementalistWeapons, Elementalist.cs): its numbers, its place in the lobby and its text.
        static WeaponDef EarthballDef() => new WeaponDef
        {
            Damage = 15f, FireInterval = Game.BallRecover, Speed = 480f, Life = 0.85f, BotRange = 380f,
            Id = WeaponId.Earthball, Charge = true, BotAltHold = true, Kit = Kit.Elementalist, Role = Role.Dps, Choice = 5, Variant = true, Sound = Sfx.EarthballHurl,
            BotAlt = BallBotAlt,
            Name = "Earthball",
            Desc = "Primary Fire: Tap to spam small rocks; hold to grow a heavy one. It stuns the first enemy it hits, longer the bigger it is, then shatters into rubble.\n\nAlternative Fire: Hold to aim a throw with your cursor, farther the longer you hold; let go to lob a rock that bursts there and stuns everything it hits.",
            ExtraDesc = "+1 earthball, fanned out",
            AreaDesc = "the rubble and the Lob 25% wider",
        };
    }
}
