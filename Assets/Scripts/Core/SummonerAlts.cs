namespace Arena
{
    /// (stub: filled in by its class group's Alts; LateAlts.cs)
    public partial class Game
    {
        bool LocalSummonerAlts(Player me, V2 aimAt, bool held, bool pressed, bool released, float dt) => false;
        bool HostSummonerAlts(Player p, int kind, V2 target) => false;
        void TickSummonerAlts(float dt) { }
        public float SummonerAltCd(WeaponId id) => 0f;
        public static Rgba? SummonerAltColor(WeaponId id) => null;
    }
}
