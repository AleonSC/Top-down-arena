namespace Arena
{
    /// (stub: filled in by its class group's Alts; LateAlts.cs)
    public partial class Game
    {
        bool LocalNinjaEngineerAlts(Player me, V2 aimAt, bool held, bool pressed, bool released, float dt) => false;
        bool HostNinjaEngineerAlts(Player p, int kind, V2 target) => false;
        void TickNinjaEngineerAlts(float dt) { }
        public float NinjaEngineerAltCd(WeaponId id) => 0f;
        public static Rgba? NinjaEngineerAltColor(WeaponId id) => null;
    }
}
