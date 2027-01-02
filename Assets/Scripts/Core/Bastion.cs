namespace Arena
{
    /// Bastion (Tank Engineer's ultimate): a ring of Vector Wall tiles round you with four gaps. Mastered: it lasts longer, and the gaps are filled
    /// at first.
    public partial class Game
    {
        /// Its entry (EngineerAbilities, Engineer.cs): name, cooldown, text, and when a bot uses it.
        static AbilityDef BastionDef() => new AbilityDef
        {
            Id = AbilityId.Bastion, Kit = Kit.Engineer, Role = Role.Tank, Choice = AbilityDef.Ult, FillsGaps = true,
            Name = "Bastion", Cooldown = 75f,
            Desc = "Raise a ring of walls around you with gaps to shoot through.",
            Capstone = "No gaps for the first 3 s, and it lasts 14 s.",
        };

        public const float BastionRadius = 130f, BastionLife = 10f;
        const float BastionLifeMastered = 14f, BastionGapLife = 3f;  // mastered: the ring, and the tiles in its gaps
        public const int BastionTiles = 16, BastionGaps = 4;

        /// A ring of tiles round you with four gaps (mastered: the gaps fill in for the first 3 s).
        void CastBastion(Player p, bool cap)
        {
            float life = cap ? BastionLifeMastered : BastionLife;
            for (int i = 0; i < BastionTiles; i++)
            {
                bool gap = i % (BastionTiles / BastionGaps) == 0;
                if (gap && !cap)
                    continue;
                float a = MathX.Tau * i / BastionTiles;
                var b = PlaceBlock(p, p.Pos + V2.FromAngle(a) * BastionRadius, gap ? BastionGapLife : life);
                b.Aim = a;
            }
            BroadcastFx(FxKind.Ring, p.Pos, Kits.Get(MinionKind.VectorBlock).Color, BastionRadius, 0.5f, Sfx.BastionRaise);
        }
    }
}
