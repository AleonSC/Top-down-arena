namespace Arena
{
    /// Bullet Rain (DPS Elementalist's ultimate): rain falls on a square at your cursor, hurting and soaking the enemies in it (its damage a second
    /// is the zone's, BulletRainZone below). Mastered: it lasts longer.
    public partial class Game
    {
        /// Its entry (UltimateAbilities, Ultimates.cs): name, cooldown, text, and when a bot uses it.
        static AbilityDef BulletRainDef() => new AbilityDef
        {
            Id = AbilityId.BulletRain, Kit = Kit.Elementalist, Role = Role.Dps, Choice = AbilityDef.Ult,
            Name = "Bullet Rain", Cooldown = 70f, Desc = "A downpour of needles that hurts and soaks everything in a big square.",
            Capstone = "Lasts 9 s.",
        };

        /// What its ground does (Kits.Zones).
        internal static ZoneDef BulletRainZone() => new ZoneDef { Name = "Bullet Rain", Color = new Rgba(0.47f, 0.69f, 0.94f), Dps = 45f };  // the Elementalist DPS ultimate (BulletRainLook.cs)

        public const float BulletRainRadius = 260f, BulletRainWetTime = 3f;  // a square, Radius = its half-side (520 px across); how long it leaves them wet
        const float BulletRainTime = 6f, BulletRainTimeMastered = 9f;

        void CastBulletRain(Player p, V2 target, bool cap)
        {
            V2 at = ClampToArena(target, BulletRainRadius);
            AddZone(ZoneKind.BulletRain, p, at, BulletRainRadius, cap ? BulletRainTimeMastered : BulletRainTime);
            BroadcastFx(FxKind.Ring, at, Kits.Get(ZoneKind.BulletRain).Color, BulletRainRadius, 0.6f, Sfx.SpellFire);
        }
    }
}
