using System.Collections.Generic;

namespace Arena
{
    /// Golem Wall (Tank Summoner): three basalt golems (five mastered) rise in a row across your aim and block bullets until they break. A new wall
    /// replaces the old one. (A golem's health is its MinionDef's, Kits.cs.)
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
