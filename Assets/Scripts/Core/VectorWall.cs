using System;

namespace Arena
{
    /// Vector Wall (Tank Engineer): a wall of tiles across your aim at the cursor that stops enemy shots. Mastered: two more tiles, and it lasts
    /// longer. (A tile's health is VectorBlockMinion's, below; Bastion's are the same: PlaceBlock.)
    public partial class Game
    {
        /// Its entry (EngineerAbilities, Engineer.cs): name, cooldown, text, and when a bot uses it.
        static AbilityDef VectorWallDef() => new AbilityDef
        {
            Id = AbilityId.VectorWall, Kit = Kit.Engineer, Role = Role.Tank, Choice = 0, FillsGaps = true,
            Name = "Vector Wall", Cooldown = 10f,
            Desc = "Draw a wall that stops enemy shots.",
            Capstone = "Seven tiles, and it lasts 12 s.",
            Bot = b => b.Danger,
        };

        /// Its minion: speed, attack, damage, reach and health (Kits.Minions).
        internal static MinionDef VectorBlockMinion() => new MinionDef { Name = "Vector Block", Radius = 24f, Sides = 4, Color = new Rgba(0.36f, 0.88f, 1f), Move = MinionMove.Static,
            BlockRadius = 24f, BlockCapacity = 400f };

        public const int VWallTiles = 5;
        public const float VWallReach = 220f, VWallSpacing = 36f, VWallLife = 8f;
        const float VWallLifeMastered = 12f;

        Minion PlaceBlock(Player p, V2 at, float life)
        {
            var b = SpawnMinion(MinionKind.VectorBlock, p, at, life);
            b.MaxHp = b.BlockHp;
            return b;
        }

        /// A wall of tiles across your aim, centred on the cursor (at most VWallReach away).
        void CastVectorWall(Player p, V2 target, bool cap)
        {
            V2 to = target - p.Pos;
            V2 dir = to.Length > 1f ? to.Normalized() : V2.FromAngle(p.Aim), side = new V2(-dir.Y, dir.X);
            V2 mid = p.Pos + dir * Math.Max(60f, Math.Min(VWallReach, to.Length));
            int n = cap ? VWallTiles + 2 : VWallTiles;
            for (int i = 0; i < n; i++)
            {
                var b = PlaceBlock(p, mid + side * ((i - (n - 1) / 2f) * VWallSpacing), cap ? VWallLifeMastered : VWallLife);
                b.Aim = dir.Angle;
            }
            BroadcastFx(FxKind.Ring, mid, Kits.Get(MinionKind.VectorBlock).Color, VWallSpacing * n / 2f, 0.35f, Sfx.VectorWallRaise);
        }
    }
}
