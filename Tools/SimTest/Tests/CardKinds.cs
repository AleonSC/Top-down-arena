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
        Check(Upgrades.All.Where(u => Upgrades.IsWeaponMod(u) && u.Rarity < Rarity.Legendary)
                .All(u => Upgrades.Sources(u) == (CardSource.ArmsDealer | CardSource.Chest)),
            "weapon mods come from the Arms Dealer and chests only (owner Dec 2)");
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
                foreach (var offer in new[] { Upgrades.RollOffer(rng, c, level), Upgrades.RollOffer(rng, c, level, CardSource.Shop), Upgrades.PrizeOffer(rng, c) })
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
        var arms = Upgrades.ModOffer(rev, CardSource.ArmsDealer);
        Check(arms != null && arms.Contains(Array.IndexOf(Upgrades.All, card("Multishot"))) && arms.Contains(Array.IndexOf(Upgrades.All, card("Homing Rounds")))
              && !arms.Contains(Array.IndexOf(Upgrades.All, card("Warding Ink"))), "the Arms Dealer sells Multishot and Homing Rounds, not another weapon's mod");
        Check(Upgrades.MilestoneOffer(new Random(1), rev).All(id => Upgrades.IsMilestone(Upgrades.All[id])), "a milestone pick is milestone cards only");
    }
}
