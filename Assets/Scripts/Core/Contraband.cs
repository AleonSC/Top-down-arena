namespace Arena
{
    /// Contraband (Perks.cs, Docs/Contraband.md): the Warden perk that brings treasure. The holder's own item from an Upgrade chest is
    /// rare or better (Props.cs, RollChestLoot), and their Generic chest rolls never land on a common or uncommon card: that slot is a
    /// rare card for them (ContrabandDrop, from GenericChest.cs). Teammates still roll normally from the same chest. (Its guaranteed
    /// chest on the first wave after each boss went with the wave chests, owner Dec 1.)
    public partial class Game
    {
        /// A Generic chest's roll for this player, after Contraband: a common or uncommon card turns rare for its holder.
        GenericDrop ContrabandDrop(Player p, GenericDrop d) => d == GenericDrop.CommonCard && HasPerk(p, PerkId.Contraband) ? GenericDrop.RareCard : d;
    }
}
