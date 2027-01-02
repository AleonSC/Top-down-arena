namespace Arena
{
    /// The Iron Fist (Tank Engineer) and its Tank Bot. Alt, Ram: the bot charges to your cursor and taunts who's near. What the three robot weapons
    /// share: EngineerBots.cs (the robots), NinjaEngineerAlts.cs (their Alts).
    public partial class Game
    {
        /// Its entry (EngineerWeapons, Engineer.cs): its numbers, its place in the lobby and its text.
        static WeaponDef IronFistDef() => new WeaponDef
        {
            Damage = 10f, FireInterval = 0.7f, Reach = 95f, Grow = 15f, BotRange = 80f,
            Id = WeaponId.IronFist, Kit = Kit.Engineer, FillsGaps = true, Role = Role.Tank, Choice = 0, Melee = true, Sound = Sfx.IronFistPunch,
            BotAlt = IronFistBotAlt,
            Name = "Iron Fist",
            Desc = "Primary Fire: Summon a heavy Tank Bot that draws enemies and shoots nails. With the bot out, shove enemies away with a robotic fist.\n\nAlternative Fire: Ram, the Tank Bot charges to your cursor, hitting and shoving aside every enemy in its path, then taunts the enemies round it for 3 s (8 s cooldown).",
            ExtraDesc = "the fist's arc reaches 15 px further",
        };

        /// Its minion: speed, attack, damage, reach and health (Kits.Minions).
        internal static MinionDef TankBotMinion() => new MinionDef { Name = "Tank Bot", Radius = 24f, Sides = 6, Color = new Rgba(1f, 0.71f, 0.28f), Move = MinionMove.Static, Speed = 115f,
            Interval = 0.75f, Damage = 6f, Range = 210f };

        public const float BdzCd = 8f, BdzReach = 450f, BdzSpeed = 1100f, BdzDmg = 30f, BdzAside = 80f;
        public const float BdzTaunt = 200f, BdzTauntT = 3f;
        public const float TankBotHp = 850f;
        public const float TankBotTaunt = 240f;
        public const float FistHalf = 0.95f, FistShove = 180f;

        /// Ram into what the bot shoots at, once its robot is out and a few enemies are about.
        static bool IronFistBotAlt(Game g, AltView v, float dt, bool late, ref bool firing, ref V2 aimAt)
        {
            var bot = g.NeLocalCd > 0f || v.ShootAt == null ? null : g.NeReadyBot(v.Me);
            if (bot == null || g.EnemiesNear(bot.Pos, 300f) < 2)
                return false;
            aimAt = v.ShootAt.Pos;
            return g.Tap(true, 1f);
        }
    }
}
