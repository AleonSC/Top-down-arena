namespace Arena
{
    /// The Waterball, a variant of the Fireball (DPS Elementalist). Its tap, its charge and its Alt are shared with it: BallCharge.cs, BallLob.cs.
    public partial class Game
    {
        /// Its entry (ElementalistWeapons, Elementalist.cs): its numbers, its place in the lobby and its text.
        static WeaponDef WaterballDef() => new WeaponDef
        {
            Damage = 13f, FireInterval = Game.BallRecover, Speed = 540f, Life = 0.85f, BotRange = 390f,
            Id = WeaponId.Waterball, Charge = true, BotAltHold = true, Kit = Kit.Elementalist, Role = Role.Dps, Choice = 4, Variant = true, Sound = Sfx.WaterballLob,
            BotAlt = BallBotAlt,
            Range = (g, p, w, x) => p.Def.BodyR + w.Speed * w.Life * p.Stats.ShotSpeedMult * PierceReach(p),
            Name = "Waterball",
            Desc = "Primary Fire: Tap to spam small water balls; hold to grow a big one that soaks everything it rolls through (wet enemies are slowed) and splashes at the end.\n\nAlternative Fire: Hold to aim a throw with your cursor, farther the longer you hold; let go to lob a water ball that bursts there, shoving everything out and soaking it.",
            ExtraDesc = "+1 waterball, fanned out",
        };
    }
}
