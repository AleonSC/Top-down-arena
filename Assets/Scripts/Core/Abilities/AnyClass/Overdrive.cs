namespace Arena
{
    /// Overdrive (a card ability): your weapon fires twice as fast for a few seconds (FireRate, Weapons.cs). Mastered: an extra projectile.
    public partial class Game
    {
        /// Its entry (SoldierAbilities, Soldier.cs): name, cooldown, text, and when a bot uses it.
        static AbilityDef OverdriveDef() => new AbilityDef
        {
            Id = AbilityId.Overdrive,
            Name = "Overdrive", Cooldown = 18f, Desc = "Your weapon goes red hot: double fire rate for a few seconds.",
            Capstone = "+1 extra projectile while it lasts.",
        };

        const float OverdriveTime = 5f;

        void CastOverdrive(Player p, float pw)
        {
            p.OverdriveT = OverdriveTime * pw;
            BroadcastFx(FxKind.Ring, p.Pos, new Rgba(1f, 0.4f, 0.3f), 60f, 0.4f, Sfx.OverdriveCast);
        }
    }
}
