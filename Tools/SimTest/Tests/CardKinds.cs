using System.Linq;
using System;
using System.Collections.Generic;
using Arena;

// Card kinds and sources (Docs/CardKinds.md): what a card changes (player upgrade or weapon mod) and where it may come from.
static partial class Program
{
    static void CardKindsTest(float dt)
    {
        Func<string, UpgradeDef> card = n => Upgrades.All.First(u => u.Name == n);
        var none = new List<int>();

        // The tags: mods change how the weapon works, stat cards are player upgrades.
        string[] mods = { "Homing Rounds", "Ricochet", "Incendiary Rounds", "Cryo Rounds", "Shock Rounds", "Explosive Rounds", "Multishot", "Barrage",
            "Piercing Rounds", "Rime Counter", "Warding Ink", "Counter Hammer", "Steadfast Faith", "Star Thief", "Collapse Rounds", "Graviton Rounds", "Dark Matter" };
        string[] player = { "Sharpened Rounds", "Quick Trigger", "Magnum Rounds", "Hollow Points", "Hair Trigger", "Vitality", "Focus", "Hot Lead", "Glacier", "Scholar" };
        Check(mods.All(n => Upgrades.IsWeaponMod(card(n))) && player.All(n => !Upgrades.IsWeaponMod(card(n))),
            "weapon mods change how the weapon works (" + mods.Length + " checked); stat cards are player upgrades");
        Check(Upgrades.All.All(u => Upgrades.Sources(u) != CardSource.None), "every card comes from somewhere");
        Check(Upgrades.All.Where(u => u.Boss.HasValue).All(u => Upgrades.Comes(u, CardSource.Boss)), "every boss's legendary comes from that boss");
        var modPlaces = Offers.All.Where(o => o.WantsKind(CardKind.WeaponMod) && o.Source != CardSource.Milestone && !o.Name.Contains("legendary")).Select(o => o.Name).ToArray();
        Check(modPlaces.Length == 2 && modPlaces.Contains(Offers.ArmsDealer.Name) && modPlaces.Contains(Offers.Chest.Name),
            "weapon mods (below legendary) are offered by the Arms Dealer and chests only (owner Dec 2): " + string.Join(", ", modPlaces));
        Check(Upgrades.All.Count(Upgrades.IsMilestone) >= 8 && Upgrades.All.Where(Upgrades.IsMilestone).All(u => Upgrades.Look(u) == CardLook.Milestone),
            "the milestone cards come from the milestone pick only, and look gold");

        // The offers: no weapon mod or milestone card in a level-up, shop or prize offer, for any weapon.
        int rolls = 0;
        bool clean = true;
        var rng = new Random(5);
        foreach (var w in Defs.Weapons)
            for (int level = 1; level <= 30; level += 4)
            {
                var c = new OfferCtx(w.Role, AbilityId.None, none, w.Id);
                foreach (var offer in new[] { Upgrades.RollOffer(rng, c, level), Upgrades.Offer(rng, c, Offers.ShopShelf, level), Upgrades.Offer(rng, c, Offers.FirstLight, level), Upgrades.PrizeOffer(rng, c) })
                    foreach (int id in offer)
                    {
                        rolls++;
                        clean &= !Upgrades.IsWeaponMod(Upgrades.All[id]) && !Upgrades.IsMilestone(Upgrades.All[id]) && Upgrades.All[id].Rarity < Rarity.Legendary;
                    }
            }
        Check(clean && rolls > 500, "level-ups, the Shop shelf and challenge prizes never offer a weapon mod, milestone or legendary (" + rolls + " cards)");

        // Chests can give a weapon mod; the after-boss pick has none to give, the Arms Dealer sells them.
        var rev = new OfferCtx(Role.Dps, AbilityId.None, none, WeaponId.Revolver);
        int chestMods = 0;
        for (int i = 0; i < 2000; i++)
        {
            int id = Upgrades.RandomOfRarity(rng, Rarity.Rare, rev);
            if (id >= 0 && Upgrades.IsWeaponMod(Upgrades.All[id])) chestMods++;
        }
        Check(chestMods > 0, "a Rare chest card can be a weapon mod (" + chestMods + " of 2000)");
        Check(Upgrades.ModOffer(rev) == null, "the after-boss pick offers no weapon mod (they come from the Arms Dealer and chests)");
        var arms = Upgrades.ModOffer(rev, Offers.ArmsDealer);
        Check(arms != null && arms.Contains(Array.IndexOf(Upgrades.All, card("Multishot"))) && arms.Contains(Array.IndexOf(Upgrades.All, card("Homing Rounds")))
              && !arms.Contains(Array.IndexOf(Upgrades.All, card("Warding Ink"))), "the Arms Dealer sells Multishot and Homing Rounds, not another weapon's mod");
        Check(Upgrades.MilestoneOffer(new Random(1), rev).All(id => Upgrades.IsMilestone(Upgrades.All[id])), "a milestone pick is milestone cards only");

        // One offer kind (step 3): each reads as its old flag; the card picks are cards, a start pick is a wave pick too.
        var pk = new Player();
        Func<OfferKind, string> flags = k => { pk.Offering = k; return (pk.OfferLegendary ? "L" : "") + (pk.OfferMod ? "M" : "") + (pk.OfferCards ? "C" : "") + (pk.OfferWave ? "W" : "")
            + (pk.OfferStart ? "S" : "") + (pk.OfferMilestone ? "I" : "") + (pk.OfferPrize ? "P" : ""); };
        Check(flags(OfferKind.LevelUp) == "" && flags(OfferKind.Legendary) == "L" && flags(OfferKind.Mod) == "M" && flags(OfferKind.BossCards) == "C"
              && flags(OfferKind.WaveCards) == "CW" && flags(OfferKind.StartCards) == "CWS" && flags(OfferKind.Milestone) == "I" && flags(OfferKind.Prize) == "P",
            "each offer kind reads as its one offer flag (a start pick is a wave card pick, both are card picks)");

        // A place's spec decides the kinds it offers; a card's From keeps it to some places.
        var modsOnly = new OfferSpec { Name = "test", Source = CardSource.Shop, Kinds = CardKinds.WeaponMods, Odds = new[] { 0f, 0f, 1f, 0f }, Count = 3 };
        var playerOnly = new OfferSpec { Name = "test", Source = CardSource.Shop, Kinds = CardKinds.Player, Odds = new[] { 1f, 1f, 1f, 1f }, Count = 3 };
        bool onlyMods = true, onlyPlayer = true;
        for (int i = 0; i < 200; i++)
        {
            onlyMods &= Upgrades.Offer(rng, rev, modsOnly, 5).All(id => Upgrades.IsWeaponMod(Upgrades.All[id]));
            onlyPlayer &= Upgrades.Offer(rng, rev, playerOnly, 5).All(id => !Upgrades.IsWeaponMod(Upgrades.All[id]));
        }
        Check(onlyMods && onlyPlayer, "a place set to weapon mods only offers only mods; one set to player upgrades only offers none");
        var vit = card("Vitality");
        int vitId = Array.IndexOf(Upgrades.All, vit);
        vit.From = CardSource.Shop;  // (test only: put back below)
        try
        {
            int inShop = 0, inLevel = 0;
            for (int i = 0; i < 400; i++)
            {
                inShop += Upgrades.Offer(rng, rev, Offers.ShopShelf, 5).Count(id => id == vitId);
                inLevel += Upgrades.RollOffer(rng, rev, 5).Count(id => id == vitId);
            }
            Check(inShop > 0 && inLevel == 0, "a card marked shop-only turns up on the Shop shelf (" + inShop + ") and never in a level-up");
        }
        finally { vit.From = CardSource.None; }
    }
}
