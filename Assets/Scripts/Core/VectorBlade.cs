namespace Arena
{
    /// The Vector Blade (DPS Engineer) and its Assault Bot. Alt, Overdrive: the bot fires twice as fast for OdTime. What the three robot weapons
    /// share: EngineerBots.cs (the robots), NinjaEngineerAlts.cs (their Alts).
    public partial class Game
    {
        /// Its entry (EngineerWeapons, Engineer.cs): its numbers, its place in the lobby and its text.
        static WeaponDef VectorBladeDef() => new WeaponDef
        {
            Damage = 24f, FireInterval = 0.4f, Reach = 88f, Grow = 12f, BotRange = 75f,
            Id = WeaponId.VectorBlade, Kit = Kit.Engineer, FillsGaps = true, Role = Role.Dps, Choice = 0, Melee = true, Sound = Sfx.VectorBladeSlash,
            BotAlt = VectorBladeBotAlt,
            Name = "Vector Blade",
            Desc = "Primary Fire: Summon a fast Assault Bot with a rapid rivet gun. With the bot out, swipe a cyan blade in front of you.\n\nAlternative Fire: Overdrive, the Assault Bot fires twice as fast for 3 s (10 s cooldown).",
            ExtraDesc = "the swipe reaches 12 px further",
        };

        /// Its minion: speed, attack, damage, reach and health (Kits.Minions).
        internal static MinionDef AssaultBotMinion() => new MinionDef { Name = "Assault Bot", Radius = 19f, Sides = 6, Color = new Rgba(0.36f, 0.88f, 1f), Move = MinionMove.Static, Speed = 175f,
            Interval = 0.22f, Damage = 11f, Range = 340f };

        public const float OdCd = 10f, OdTime = 3f;
        public const float AssaultBotHp = 380f;
        public const float AssaultBotTaunt = 150f;
        public const float BladeHalf = 1.1f;

        /// Host, from TickBot: Overdrive's second share of the robot's cooldown each tick (so it fires twice as fast).
        void NeOverdriveTick(Minion m, Player owner, float dt)
        {
            if (owner.NeOverdriveT > 0f)
                m.Cd -= dt * owner.Stats.FireRateMult;
        }

        /// Overdrive when its robot has enemies to shoot.
        static bool VectorBladeBotAlt(Game g, AltView v, float dt, bool late, ref bool firing, ref V2 aimAt)
        {
            var bot = g.NeLocalCd > 0f ? null : g.NeReadyBot(v.Me);
            return g.Tap(bot != null && g.EnemiesNear(bot.Pos, 320f) >= 2, 1f);
        }
    }
}
