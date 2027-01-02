using System;

namespace Arena
{
    /// Shield Wall (Tank Knight): a wall of plates in front of you stops bullets until each plate breaks. Mastered: it reflects them.
    /// (The shots are stopped in Combat.cs.)
    public partial class Game
    {
        /// Its entry (KnightAbilities, Knight.cs): name, cooldown, text, and when a bot uses it.
        static AbilityDef ShieldWallDef() => new AbilityDef
        {
            Id = AbilityId.ShieldWall, Kit = Kit.Knight, Role = Role.Tank, Choice = 0,
            Name = "Shield Wall", Cooldown = 12f, Desc = "Raise a wall of steel plates that blocks bullets at your front.",
            Capstone = "Bullets that hit the shield are reflected back as your own.",
            Bot = b => b.Danger,
        };

        /// Its upgrade card (KnightCards, Knight.cs).
        static UpgradeDef ShieldWallCard() => new UpgradeDef { Rarity = Rarity.Rare, RequiresAbility = AbilityId.ShieldWall, MaxStacks = 2, Name = "Tower Shield", Desc = "Shield Wall covers 160° and its plates take 50% more before they break",
            Apply = s => { s.WallArcMult += 0.33f; s.WallCapMult += 0.5f; } };

        const float WallCapacity = 400f, WallHalfArc = 1.05f;  // 120 degrees across; the capacity is shared out between the plates

        void CastShieldWall(Player p, bool cap, float pw)
        {
            p.WallPlateMax = WallCapacity * p.Stats.WallCapMult * pw / Player.WallPlates;
            for (int k = 0; k < Player.WallPlates; k++)
            {
                p.WallPlateHp[k] = p.WallPlateMax;
                p.WallPlate[k] = 255;
            }
            p.WallReflect = cap;
            BroadcastFx(FxKind.Ring, p.Pos, new Rgba(0.75f, 0.85f, 1f), 50f, 0.35f, Sfx.ShieldWallRaise);
        }

        /// Does a raised Shield Wall cover this point (in front of the knight)? `plate` is the one it would hit; a
        /// broken plate leaves a gap, so only a plate that is still standing covers.
        bool WallCovers(Player p, V2 pos, float radius, out int plate)
        {
            plate = -1;
            V2 d = pos - p.Pos;
            float reach = p.Def.BodyR + 34f + radius;
            if (d.LengthSq > reach * reach)
                return false;
            float half = WallHalfArc * p.Stats.WallArcMult;
            float off = MathX.WrapPi(d.Angle - p.Aim);  // -pi..pi, signed
            if (Math.Abs(off) >= half)
                return false;
            plate = Math.Min(Player.WallPlates - 1, (int)((off + half) / (2f * half) * Player.WallPlates));
            return p.WallPlate[plate] > 0;
        }

        /// A blocked shot wears its plate down; at zero the plate breaks and the wall has a hole there.
        void WearWall(Player p, int plate, float wear, V2 at)
        {
            p.WallPlateHp[plate] -= wear;
            if (p.WallPlateHp[plate] <= 0f)
            {
                p.WallPlate[plate] = 0;
                BroadcastFx(FxKind.Boom, at, new Rgba(0.75f, 0.85f, 1f), 26f, 0.3f, Sfx.ShieldWallBreak);
            }
            else
                p.WallPlate[plate] = (byte)Math.Max(1, (int)Math.Ceiling(255f * p.WallPlateHp[plate] / p.WallPlateMax));
        }
    }
}
