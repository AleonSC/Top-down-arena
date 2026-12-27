using System;

namespace Arena
{
    /// The Greatsword's clock (TickGreat) and its reset (ResetGreatChain); the chain is in GreatswordChain.cs, the Alt in GreatswordSkewer.cs.
    public partial class Game
    {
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
