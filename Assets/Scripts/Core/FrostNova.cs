namespace Arena
{
    /// Frost Nova (Tank Elementalist): a burst of cold round you hurts and all but freezes every enemy in reach, and chills them (Chill.cs).
    /// Mastered: it also erases enemy bullets in reach. Look: Game/FrostNovaLook.cs.
    public partial class Game
    {
        /// Its entry (ElementalistAbilities, Elementalist.cs): name, cooldown, text, and when a bot uses it.
        static AbilityDef FrostNovaDef() => new AbilityDef
        {
            Id = AbilityId.FrostNova, Kit = Kit.Elementalist, Role = Role.Tank, Choice = 1, Instant = true,
            Name = "Frost Nova", Cooldown = 12f, Desc = "Freeze every enemy near you and damage them.",
            Capstone = "Also erases enemy bullets around you.",
            Bot = b => b.Danger || b.HaveTarget && b.TargetD < 230f,
        };

        const float FrostNovaReach = 220f, FrostNovaDamage = 40f;
        const float FrostNovaFreeze = 3f, FrostNovaSpeed = 0.1f;  // s they are held, and the share of their speed they keep
        public const float FrostNovaFxTime = 3.3f;

        void CastFrostNova(Player p, bool cap)
        {
            var s = p.Stats;
            float reach = FrostNovaReach * s.NovaRangeMult;  // Permafrost: farther, and a longer freeze
            foreach (var e in FoesInCircle(p.Pos, reach, by: p.Id))
            {
                HurtEnemy(e, FrostNovaDamage * s.DmgMult, p.Id);
                Chill(e, 1, FrostNovaFreeze + s.NovaFreezeBonus, FrostNovaSpeed);  // nearly still, and chilled (Chill.cs)
            }
            if (cap)
                EraseEnemyBullets(p.Pos, reach);
            BroadcastFx(FxKind.Ring, p.Pos, Defs.BulletColor(Defs.FrostShot), reach, FrostNovaFxTime + s.NovaFreezeBonus, Sfx.FrostNovaBurst);  // lasts as long as the freeze: the frost stays on the ground (Game/FrostNovaLook.cs)
        }
    }
}
