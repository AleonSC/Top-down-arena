using System;

namespace Arena
{
    /// Flame Wall (DPS Elementalist): a patch of fire at your cursor. It burns enemies in it (its damage a second is the zone's, FlameWallZone below) and stops
    /// bullets. Mastered: it also slows them. Meteor's embers, the Incendiary gadget and Hellfire leave the same kind of zone.
    public partial class Game
    {
        /// Its entry (ElementalistAbilities, Elementalist.cs): name, cooldown, text, and when a bot uses it.
        static AbilityDef FlameWallDef() => new AbilityDef
        {
            Id = AbilityId.FlameWall, Kit = Kit.Elementalist, Role = Role.Tank, Choice = 2,
            Name = "Flame Wall", Cooldown = 14f, Desc = "A wall of fire at your cursor that burns enemies and blocks bullets.",
            Capstone = "The fire also slows enemies by 40%.",
        };

        /// Its upgrade card (ElementalistCards, Elementalist.cs).
        static UpgradeDef FlameWallCard() => new UpgradeDef { Rarity = Rarity.Rare, RequiresAbility = AbilityId.FlameWall, MaxStacks = 2, Name = "Inferno", Desc = "Flame Wall stands 2 s longer and burns 50% hotter",
            Apply = s => { s.FlameWallBonusTime += 2f; s.FlameWallBurnMult += 0.5f; } };

        /// What its ground does (Kits.Zones).
        internal static ZoneDef FlameWallZone() => new ZoneDef { Name = "Flame Wall", Color = new Rgba(1f, 0.45f, 0.15f), Dps = 30f, BlockCapacity = 300f };

        const float SpellRange = 420f;  // how far from you it can be aimed (Meteor too, Meteor.cs)
        const float FlameWallRadius = 90f, FlameWallTime = 5f, FlameWallSlowMastered = 0.4f;
        public const float FlameWallBurnTime = 2f, FlameWallBurnShare = 0.4f;  // it (and Meteor's embers, Incendiary ground) sets what's in it burning: this long, at this share of its own damage

        void CastFlameWall(Player p, V2 target, bool cap)
        {
            var wall = AddZone(ZoneKind.FlameWall, p, target, FlameWallRadius, FlameWallTime + p.Stats.FlameWallBonusTime);  // Inferno: longer, hotter
            wall.ExtraSlow = cap ? FlameWallSlowMastered : 0f;
            wall.DmgMult *= p.Stats.FlameWallBurnMult;
            BroadcastFx(FxKind.Ring, target, Kits.Get(ZoneKind.FlameWall).Color, FlameWallRadius, 0.4f, Sfx.FlameWallCast);
        }

        /// Host, each tick for an enemy in one (TickZones): set burning, it keeps burning a moment after it leaves (and steams, fans...).
        void FlameWallBurns(Zone z, Enemy e)
        {
            e.BurnT = Math.Max(e.BurnT, FlameWallBurnTime);
            e.BurnDps = Math.Max(e.BurnDps, z.Def.Dps * z.DmgMult * FlameWallBurnShare);
            e.BurnBy = z.Owner;
        }
    }
}
