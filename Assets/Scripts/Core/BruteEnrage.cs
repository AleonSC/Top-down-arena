namespace Arena
{
    /// A Brute enrages as it is shot: the more of its health is gone, the faster it walks and the harder it hits.
    /// A Thug quickens further (ThugEnrageSpeed) and toughens too: by the time it dies it's twice as fast and takes half of each hit (ThugTough).
    /// Stateless (worked out from Hp / MaxHp, which every peer has), so a heal calms it down again.
    public partial class Game
    {
        public const float BruteEnrageSpeed = 0.8f, BruteEnrageDamage = 0.6f;  // extra speed / contact damage at the brink of death
        public const float ThugEnrageSpeed = 1f, ThugEnrageTough = 1f;             // a Thug's extra speed / toughness there

        /// 0 at full health up to 1 as it nears death (Brutes only).
        public static float BruteRage(Enemy e)
        {
            if (!Game.IsBrute(e.Type) || e.MaxHp <= 0f) return 0f;
            return MathX.Clamp01(1f - e.Hp / e.MaxHp);
        }

        public static float BruteSpeedMult(Enemy e) => 1f + (e.Type == EnemyType.Thug ? ThugEnrageSpeed : BruteEnrageSpeed) * BruteRage(e);
        public static float BruteDamageMult(Enemy e) => 1f + BruteEnrageDamage * BruteRage(e);

        /// How tough a Thug has become: each hit on it is divided by this.
        public static float ThugTough(Enemy e) => 1f + (e.Type == EnemyType.Thug ? ThugEnrageTough : 0f) * BruteRage(e);
    }
}
