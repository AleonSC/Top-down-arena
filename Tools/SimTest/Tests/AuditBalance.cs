using System;
using System.Collections.Generic;
using System.Linq;
using Arena;

// The Nov 30 gameplay audit's small balance fixes: the build-card slot in every level-up offer, the fire-rate cards
// left out for weapons that ignore them, the halfway reroll, and the Healer's aura mending wounds.
static partial class Program
{
    static void AuditBalanceTest(float dt)
    {
        // Offers: every level-up offer holds a card for your build, wherever the class has one to give.
        var rng = new Random(7);
        int offers = 0, withBuild = 0, fireRateOnHeld = 0, builds = 0;
        foreach (var w in Defs.Weapons.Where(w => !w.Variant && w.Role != Role.Wildcard))
        {
            var first = Upgrades.FirstAbility(w.Role, w.Kit, 0);
            var ctx = new OfferCtx(w.Role, first, new List<int>(), w.Id);
            bool any = Enumerable.Range(0, Upgrades.All.Length).Any(id => Upgrades.BuildCard(Upgrades.All[id]) && Upgrades.All[id].Rarity <= Rarity.VeryRare && Upgrades.Available(id, ctx));
            if (any) builds++;
            for (int k = 0; k < 40; k++)
            {
                var offer = Upgrades.RollOffer(rng, ctx, 2 + k % 20);
                offers++;
                if (!any || offer.Any(id => Upgrades.BuildCard(Upgrades.All[id]))) withBuild++;
                if (WeaponMods.IgnoresFireRate.Contains(w.Id) && offer.Any(id => Upgrades.All[id].FireRateCard)) fireRateOnHeld++;
            }
        }
        Console.WriteLine("  offers: {0} rolled, {1} with a build card where the build has one ({2} weapons do); fire-rate cards on held weapons {3}", offers, withBuild, builds, fireRateOnHeld);
        Check(offers > 0 && withBuild == offers, "every level-up offer holds a card for your class, weapon or abilities (where there is one)");
        Check(fireRateOnHeld == 0, "Quick Trigger and Hair Trigger aren't offered for a held weapon that ignores fire rate");

        // The halfway reroll and the Healer's mending, in a match.
        var s = StartScripted(dt, 4, 0);
        var g = s[0].Game;
        g.DevSetGod(1, true); g.DevSetGod(2, true);
        int before = g.Players[1].Rerolls;
        Run(s, dt, 90f, () => g.Wave >= 5 && g.State == MatchState.Fighting, () => { foreach (var e in g.Enemies.Values) e.Hp = 0f; foreach (var p in g.Players.Values) { p.PendingPicks = p.PendingCards = 0; p.Offer = null; } });
        int after = g.Players[1].Rerolls;
        Console.WriteLine("  rerolls: {0} before wave 5's break, {1} after (wave {2})", before, after, g.Wave);
        Check(g.Wave >= 5 && after >= before + Game.MidRerolls, "after the 5th wave of a boss's ten everyone gets a reroll");
        s[0].Leave(""); s[1].Leave("");

        var h = StartScripted(dt, 1, 0, null);
        var hg = h[0].Game;
        hg.DevSetGod(1, true); hg.DevSetGod(2, true);
        var tank = hg.Players[1]; var dps = hg.Players[2];
        // (the host is the Tank: make the friend's player the Healer is beyond the helper; mend the Tank with a Healer stand-in instead)
        dps.Role = Role.Healer;
        tank.Pos = dps.Pos + new V2(40f, 0f);
        tank.Wound = tank.MaxHp * 0.3f;
        float w0 = tank.Wound;
        Run(h, dt, 5f, null, () => tank.Pos = dps.Pos + new V2(40f, 0f));
        Console.WriteLine("  wound by the Healer: {0:0.0} -> {1:0.0} in 5 s (max health {2:0})", w0, tank.Wound, tank.MaxHp);
        Check(tank.Wound < w0 - tank.MaxHp * Game.AuraMend * 4f, "the Healer's aura slowly mends an ally's wound");
        h[0].Leave(""); h[1].Leave("");
    }
}
