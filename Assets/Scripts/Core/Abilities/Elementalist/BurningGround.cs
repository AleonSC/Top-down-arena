using System;

namespace Arena
{
    /// Burning ground (ZoneKind.BurningGround): what a mastered Meteor's embers, the Incendiary gadget and Hellfire leave. It hurts the enemies in it and sets
    /// them burning; shots fly over it. Its look: Game/BurningGroundLook.cs.
    public partial class Game
    {
        public const float GroundBurnTime = 2f, GroundBurnShare = 0.4f;  // it sets what's in it burning: this long, at this share of its own damage

        /// What it does (Kits.Zones).
        internal static ZoneDef BurningGroundZone() => new ZoneDef { Name = "Burning Ground", Color = new Rgba(1f, 0.45f, 0.15f), Dps = 30f };

        /// Host, each tick for an enemy in one (TickZones): set burning, it keeps burning a moment after it leaves (and steams, fans...).
        void GroundBurns(Zone z, Enemy e)
        {
            e.BurnT = Math.Max(e.BurnT, GroundBurnTime);
            e.BurnDps = Math.Max(e.BurnDps, z.Def.Dps * z.DmgMult * GroundBurnShare);
            e.BurnBy = z.Owner;
        }
    }
}
