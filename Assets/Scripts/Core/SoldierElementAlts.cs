namespace Arena
{
    /// (stub: filled in by its class group's Alts; LateAlts.cs)
    public partial class Game
    {
        bool LocalSoldierElementAlts(Player me, V2 aimAt, bool held, bool pressed, bool released, float dt) => false;
        bool HostSoldierElementAlts(Player p, int kind, V2 target) => false;
        void TickSoldierElementAlts(float dt) { }
        public float SoldierElementAltCd(WeaponId id) => 0f;
        public static Rgba? SoldierElementAltColor(WeaponId id) => null;
    }
}
