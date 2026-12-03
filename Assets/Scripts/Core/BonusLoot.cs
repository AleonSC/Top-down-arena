using System;
using System.Collections.Generic;

namespace Arena
{
    /// Bonus loot (owner Nov 20): a built room's cells hold a small stash at their layout's loot slot (`CellLayout.Loot`): some small vector pickups,
    /// now and then a bigger one or a health orb. Everyone gets a full copy, like any drop. A plain Combat or floor room only.
    public static class BonusLoot
    {
        public static float Chance = 0.6f;          // (static: tests set it) each slot: the chance it holds a stash
        public const float VectorChance = 0.25f, OrbChance = 0.25f;
        public const int VectorValue = 4;

        /// The gold in a stash on this wave: four to six coins' worth of 5.
        public static int Vectors(int wave) => 6 + Math.Max(0, wave);  // (vectors: Docs/OneCurrency.md)

        public static bool Eligible(ExpansionRoom r) => (r.Kind == RoomKind.Combat || r.Kind == RoomKind.Floor) && !r.Floating && CellLayouts.OnLattice(r);
    }

    public partial class Game
    {
        /// Host, as rooms are built: each loot slot of a plain room's cells may hold a stash (`chance`: a tier I mystery room's sure one). Returns how many.
        internal int PlantBonusLoot(IList<ExpansionRoom> boxes, float? chance = null)
        {
            if (!IsHost || !ExpandingOn || !Expanded.Exists(Expansion.IsGridCore))
                return 0;
            var eligible = new List<ExpansionRoom>();
            foreach (var b in boxes)
                if (BonusLoot.Eligible(b))
                    eligible.Add(b);
            var roll = new DetRandom(expandSeed * 53 + boxes[0].X * 11 + boxes[0].Y * 5 + Wave);
            int stashes = 0;
            foreach (var at in CellLayouts.LootSlots(eligible, Expanded))
            {
                if (roll.Float() >= (chance ?? BonusLoot.Chance))
                    continue;
                DropStash(at, roll);
                stashes++;
            }
            if (stashes > 0)
                DoLog(stashes + " bonus loot stash(es) in a new room");
            return stashes;
        }

        /// Host: one bonus loot stash at `at` (its bigger pickup and orb rolled from `roll`), a full copy for each player.
        void DropStash(V2 at, DetRandom roll)
        {
            bool vec = roll.Float() < BonusLoot.VectorChance, orb = roll.Float() < BonusLoot.OrbChance;
            foreach (int owner in LootOwners())  // (a full copy each)
            {
                int gold = BonusLoot.Vectors(Wave);
                while (gold > 0)
                {
                    int v = Math.Min(5, gold);
                    gold -= v;
                    AddCoin(owner, v, at, 6f, 16f);
                }
                if (vec)
                    AddCoin(owner, BonusLoot.VectorValue, at, 6f, 16f);
                if (orb)
                    SpawnOrb(at, false, owner: owner);
            }
        }
    }
}
