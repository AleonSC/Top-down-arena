using System.Collections.Generic;

namespace Arena
{
    /// Golem Wall (Tank Summoner): three basalt golems (five mastered) rise in a row across your aim and block bullets until they break. A new wall
    /// replaces the old one. (A golem's health is BasaltGolemMinion's, below.)
    public partial class Game
    {
        /// Its entry (SummonerAbilities, Summoner.cs): name, cooldown, text, and when a bot uses it.
        static AbilityDef GolemWallDef() => new AbilityDef
        {
            Id = AbilityId.GolemWall, Kit = Kit.Summoner, Role = Role.Tank, Choice = 0,
            Name = "Golem Wall", Cooldown = 13f, Desc = "Raise three golems that block every enemy bullet.",
            Capstone = "Raises five golems.",
            Bot = b => b.Danger,
        };

        /// Its upgrade card (SummonerCards, Summoner.cs).
        static UpgradeDef GolemWallCard() => new UpgradeDef { Rarity = Rarity.Rare, RequiresAbility = AbilityId.GolemWall, MaxStacks = 2, Name = "Basalt Hide", Desc = "Golem Wall's golems have 50% more health",
            Apply = s => { s.GolemHpMult += 0.5f; } };

        /// Its minion: speed, attack, damage, reach and health (Kits.Minions).
        internal static MinionDef BasaltGolemMinion() => new MinionDef { Name = "Basalt Golem", Radius = 38f, Sides = 8, Color = new Rgba(0.26f, 0.25f, 0.3f), Move = MinionMove.Static,
            BlockRadius = 46f, BlockCapacity = 200f };  // Golem Wall: stays until its health is gone (BlockedBySummons); look in Game/GolemWallLook.cs

        const int GolemWallSide = 1, GolemWallSideMastered = 2;  // golems each side of the middle one
        public const float GolemWallAhead = 112f, GolemWallGap = 76f;  // golems touch (radius 38), their backs clear the caster

        void CastGolemWall(Player p, bool cap)
        {
            V2.Axes(p.Aim, out V2 fwd, out V2 side);
            int half = cap ? GolemWallSideMastered : GolemWallSide;
            var old = new List<int>();  // a new wall replaces the caster's old one
            foreach (var m in Minions.Values)
                if (m.Kind == MinionKind.BasaltGolem && m.Owner == p.Id)
                    old.Add(m.Id);
            foreach (int oldId in old)
                Minions.Remove(oldId);
            for (int i = -half; i <= half; i++)
            {
                var g = SpawnMinion(MinionKind.BasaltGolem, p, p.Pos + fwd * GolemWallAhead + side * (i * GolemWallGap), -1f);  // -1: no timer, it stands until broken
                g.BlockHp *= p.Stats.GolemHpMult;  // Basalt Hide
                g.MaxHp = g.BlockHp;               // (its health bar reads against this)
            }
            Sounds.Add(Sfx.GolemWallRise);
        }
    }
}
