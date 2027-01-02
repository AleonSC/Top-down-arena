using System;

namespace Arena
{
    /// The Greatsword's clock (TickGreat) and its reset (ResetGreatChain); the chain is in GreatswordChain.cs, the Alt in GreatswordSkewer.cs.
    public partial class Game
    {
        /// Its entry (KnightWeapons, Knight.cs): its numbers, its place in the lobby and its text.
        static WeaponDef GreatswordDef() => new WeaponDef
        {
            Damage = 40f, FireInterval = 0.5f, Reach = GreatReach,
            Id = WeaponId.Greatsword, Kit = Kit.Knight, Role = Role.Dps, Choice = 1, Melee = true,
            BotAlt = SkewerBotAlt,
            Name = "Greatsword",
            Desc = "Primary Fire: An eight-step flurry with a sword too heavy to stop. It drags you along, throws enemies in the air and ends in a crater.\n\nAlternative Fire: Skewer up to five enemies on the blade and hurl them at your cursor. In a boss or a heavy it sticks fast: you wrench it out and leap off.",
            ExtraDesc = "+1 sword wave: the Crater launches a piercing crescent",
        };

        /// Its upgrade card (KnightCards, Knight.cs).
        static UpgradeDef GreatswordCard() => new UpgradeDef { Rarity = Rarity.Rare, Weapons = new[] { WeaponId.Greatsword }, MaxStacks = 2, Name = "Lunar Arc", Desc = "Skewer and Hurl reaches and throws 25% farther and hits 30% harder",
            Apply = s => { s.SkewerRangeMult += 0.25f; s.SkewerDmgMult += 0.3f; } };

        /// Host, every tick: the chain forgets its place, everything goes when the sword is put away.
        void TickGreat(float dt)
        {
            foreach (var p in Players.Values)
            {
                p.GreatGap = Math.Min(p.GreatGap + dt, 5f);
                if (p.Weapon.Id != WeaponId.Greatsword)
                    p.GreatStep = 0;
                else if (p.GreatStep != 0 && p.GreatGap > GreatMoves[p.GreatStep].Dur / GreatRate(p) + GreatChainWindow)
                    p.GreatStep = 0;
            }
            TickSkewers(dt);
        }

        /// Raising the parry (or the Alt) cancels the chain: back to Heave, a hit still winding up never lands, who's on the blade falls off.
        void ResetGreatChain(Player p)
        {
            p.GreatStep = 0;
            p.GreatGap = 5f;
            p.FireCd = 0f;
            pendingSwings.RemoveAll(s => s.Owner == p.Id && s.Delay > 0f && s.Great != 0);
            DropSkewered(p);
        }
    }
}
