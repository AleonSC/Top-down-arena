using System;

namespace Arena
{
    /// What a player's current offer is (Player.Offering, Docs/CardKinds.md step 3): one value sent in the snapshot instead of seven
    /// flags. LevelUp is the plain pick (also the value with no offer up). New kinds go at the end (it's sent as a byte).
    public enum OfferKind : byte
    {
        LevelUp,     // a level-up pick (First Light's too)
        Legendary,   // a beaten boss's legendary
        Mod,         // the after-boss weapon mod list (none since Dec 2: Offers.BossMod)
        BossCards,   // the boss card pick (Expanding arena): Offer holds BossCards codes, not upgrade ids
        WaveCards,   // a wave card pick (no reroll)
        StartCards,  // the starting piece pick (a wave card pick too; the picker rolls the cards in)
        Milestone,   // the milestone pick
        Prize,       // a challenge room's prize
    }

    /// The kinds of card an offer wants (OfferSpec.Kinds).
    [Flags]
    public enum CardKinds : byte
    {
        None = 0,
        Player = 1,      // player upgrades (CardKind.Player)
        WeaponMods = 2,  // weapon mods (CardKind.WeaponMod)
        Both = 3,
    }

    /// One place that offers upgrade cards (Docs/CardKinds.md step 2): the source it counts as (a card's
    /// UpgradeDef.From can keep it to some sources), the kinds it offers, and how it rolls them.
    public sealed class OfferSpec
    {
        public string Name;
        public CardSource Source;
        public CardKinds Kinds;
        public float[] Odds;     // weights for Common, Uncommon, Rare, Very rare; null: the level-up odds (rise with level and Fortune)
        public int Count;        // cards in the offer; 0: the level-up size (3, plus Wide Choice, Field Training, Hearty Appetite)
        public bool BuildSlot;   // an offer with no card for your build swaps one in, and the level-5 offer shows a Calling

        public bool WantsKind(CardKind k) => (Kinds & (k == CardKind.WeaponMod ? CardKinds.WeaponMods : CardKinds.Player)) != 0;

        /// Does this place offer this card: one of its kinds, and allowed from its source.
        public bool Wants(UpgradeDef u) => WantsKind(u.Kind) && Upgrades.Comes(u, Source);
    }

    /// Every place that offers upgrade cards, and what it offers. To make a place offer weapon mods only, player upgrades
    /// only or both, change its Kinds here; to keep one card to some places, give it UpgradeDef.From.
    public static class Offers
    {
        public static readonly OfferSpec LevelUp = new OfferSpec { Name = "Level-up", Source = CardSource.LevelUp, Kinds = CardKinds.Player, BuildSlot = true };

        /// First Light (BossPerks.cs): the run's first level-up, all rare or better.
        public static readonly OfferSpec FirstLight = new OfferSpec { Name = "First Light", Source = CardSource.LevelUp, Kinds = CardKinds.Player, Odds = new[] { 0f, 0f, 55f, 45f } };

        /// The Shop's shelf (Shop.cs): rolled like a level-up.
        public static readonly OfferSpec ShopShelf = new OfferSpec { Name = "Shop shelf", Source = CardSource.Shop, Kinds = CardKinds.Player, BuildSlot = true };

        /// The Shop's special slot: a legendary, else one of these mods, else one more shelf card (Shop.RollStock).
        public static readonly OfferSpec ShopSpecial = new OfferSpec { Name = "Shop special slot", Source = CardSource.Shop, Kinds = CardKinds.None };

        public static readonly OfferSpec ShopLegendary = new OfferSpec { Name = "Shop legendary", Source = CardSource.Shop, Kinds = CardKinds.Both };

        /// The Arms Dealer's wares (ArmsDealer.cs, Game.ModIds): weapon mods below legendary.
        public static readonly OfferSpec ArmsDealer = new OfferSpec { Name = "Arms Dealer", Source = CardSource.ArmsDealer, Kinds = CardKinds.WeaponMods };

        /// Upgrade and Generic chests' cards (Props.cs, GenericChest.cs).
        public static readonly OfferSpec Chest = new OfferSpec { Name = "Chest", Source = CardSource.Chest, Kinds = CardKinds.Both };

        public static readonly OfferSpec ChestLegendary = new OfferSpec { Name = "Chest legendary", Source = CardSource.Chest, Kinds = CardKinds.Both };

        /// A beaten boss's legendary pick.
        public static readonly OfferSpec BossLegendary = new OfferSpec { Name = "Boss legendary", Source = CardSource.Boss, Kinds = CardKinds.Both };

        /// The pick after a boss's legendary (out of the Expanding arena). None since Dec 2: weapon mods are the Arms Dealer's and chests'.
        public static readonly OfferSpec BossMod = new OfferSpec { Name = "After-boss mod pick", Source = CardSource.Boss, Kinds = CardKinds.None };

        /// A challenge room's prize (Challenges.cs): three cards, each rare or very rare.
        public static readonly OfferSpec Prize = new OfferSpec { Name = "Challenge prize", Source = CardSource.Prize, Kinds = CardKinds.Player, Odds = new[] { 0f, 0f, 55f, 45f }, Count = 3 };

        /// The milestone pick: up to three milestone cards (UpgradeDef.From = Milestone).
        public static readonly OfferSpec Milestone = new OfferSpec { Name = "Milestone pick", Source = CardSource.Milestone, Kinds = CardKinds.Both, Count = 3 };

        /// Every place, for the tests and the docs.
        public static readonly OfferSpec[] All = { LevelUp, FirstLight, ShopShelf, ShopSpecial, ShopLegendary, ArmsDealer, Chest, ChestLegendary, BossLegendary, BossMod, Prize, Milestone };
    }
}
