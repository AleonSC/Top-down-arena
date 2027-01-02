namespace Arena
{
    /// The Fireball (DPS Elementalist). Its tap, its charge and its Alt, shared with the Waterball and the Earthball: BallCharge.cs, BallLob.cs.
    public partial class Game
    {
        /// Its entry (ElementalistWeapons, Elementalist.cs): its numbers, its place in the lobby and its text.
        static WeaponDef FireballDef() => new WeaponDef
        {
            Damage = 13f, FireInterval = Game.BallRecover, Speed = 560f, Life = 0.85f, BotRange = 390f,
            Id = WeaponId.Fireball, Charge = true, BotAltHold = true, Kit = Kit.Elementalist, Role = Role.Dps, Choice = 0, Sound = Sfx.ShotFireball,
            BotAlt = BallBotAlt,
            Range = (g, p, w, x) => p.Def.BodyR + w.Speed * w.Life * p.Stats.ShotSpeedMult * PierceReach(p),
            Name = "Fireball",
            Desc = "Primary Fire: Tap to spam small fireballs; hold to grow a big, slow one that rolls through enemies, sets them burning and bursts at the end.\n\nAlternative Fire: Hold to aim a throw with your cursor, farther the longer you hold; let go to lob a fireball that bursts there and sets everything burning.",
            ExtraDesc = "+1 fireball, fanned out",
        };

        /// Its upgrade card (ElementalistCards, Elementalist.cs).
        static UpgradeDef FireballCard() => new UpgradeDef { Rarity = Rarity.Rare, Weapons = new[] { WeaponId.Fireball }, MaxStacks = 2, Name = "Wildfire", Desc = "The Fireball's burn is 50% hotter and lasts 1 s longer",
            Apply = s => { s.FireballBurnMult += 0.5f; s.FireballBurnBonus += 1f; } };

        public const float FireballBurn = 8f;  // the Fireball sets what it passes through burning: 8 a second (for FlameBurnTime)
    }
}
