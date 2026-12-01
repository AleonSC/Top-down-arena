namespace Arena
{
    /// (stub: filled in by its class group's Alts; LateAlts.cs)
    public partial class Game
    {
        bool LocalHemomancerAlts(Player me, V2 aimAt, bool held, bool pressed, bool released, float dt) => false;
        bool HostHemomancerAlts(Player p, int kind, V2 target) => false;
        void TickHemomancerAlts(float dt) { }
        public float HemomancerAltCd(WeaponId id) => 0f;
        public static Rgba? HemomancerAltColor(WeaponId id) => null;
    }
}
