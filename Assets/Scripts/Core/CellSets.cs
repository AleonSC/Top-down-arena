using System;
using System.Collections.Generic;

namespace Arena
{
    /// What a content set is for (Docs/CellContentSets.md): a placed piece's modifiers (Plain, Combat, Loot) or a mystery room's tier.
    public enum SetTag : byte { Plain, Combat, Loot, Tier1, Tier2, Tier3 }

    /// One content set of a cell layout (`CellLayout.Sets`, owner Dec 4): everything in the cell but its walls, pits and shifting walls, with
    /// a tag and a weight. Numbers are in the design frame, as the layout's own.
    public sealed class CellSet
    {
        public SetTag Tag;
        public int Weight = 1;     // its share among the cell's sets of the same tag (0: kept, never rolled)
        public int[][] Sleepers = new int[0][];
        public int[][] Traps = new int[0][];
        public int[][] Loot = new int[0][];
        public int[][] SetTraps = new int[0][];
        public int Chest;
        public SetSpawn[] Spawns = new SetSpawn[0];
        public int[][] Chests = new int[0][];
    }

    /// Content sets: the pick (`CellLayouts.PickSets`), applying a set to its layout, and the Cell Editor's swap.
    public static class CellSets
    {
        public const int MaxSets = 63;  // per layout (a plan keeps the index in 6 bits: CellLayouts.TurnedOf's cache key)

        /// `ExpansionRoom.Sets` bits: the piece's modifiers that pick a set (PieceMods.cs).
        public const byte RoomCombat = 1, RoomLoot = 2;

        public static readonly string[] TagNames = { "PLAIN", "COMBAT", "LOOT", "TIER I", "TIER II", "TIER III" };

        public static string TagName(SetTag t) => TagNames[(int)t % TagNames.Length];

        /// The tag of a mystery tier (`ExpansionRoom.Tier`: a MysteryTier + 1).
        public static SetTag TierTag(int tier) => (SetTag)((int)SetTag.Tier1 + Math.Max(0, Math.Min(2, tier - 1)));

        /// Does layout `l` hold a set of this tag that can roll?
        public static bool Has(CellLayout l, SetTag tag)
        {
            foreach (var s in l.Sets ?? new CellSet[0])
                if (s.Tag == tag && s.Weight > 0)
                    return true;
            return false;
        }

        /// A set of this tag, by weight (1 + its index in `Sets`), or 0 if the layout has none.
        public static int Pick(CellLayout l, SetTag tag, DetRandom rng)
        {
            var sets = l.Sets ?? new CellSet[0];
            int total = 0;
            foreach (var s in sets)
                if (s.Tag == tag && s.Weight > 0)
                    total += s.Weight;
            if (total == 0)
                return 0;
            int roll = rng.Int(total);
            for (int i = 0; i < sets.Length && i < MaxSets; i++)
                if (sets[i].Tag == tag && sets[i].Weight > 0 && (roll -= sets[i].Weight) < 0)
                    return i + 1;
            return 0;
        }

        /// The layout a plan builds with its sets in: the set's contents in place of the base's (and the loot set's chests and loot slots).
        public static CellLayout Apply(CellLayout l, CellLayouts.CellPlan plan)
        {
            var sets = l.Sets ?? new CellSet[0];
            var set = plan.Set > 0 && plan.Set <= sets.Length ? sets[plan.Set - 1] : null;
            var loot = plan.LootSet > 0 && plan.LootSet <= sets.Length ? sets[plan.LootSet - 1] : null;
            if (set == null && loot == null)
                return l;
            var m = new CellLayout
            {
                Name = l.Name, Walls = l.Walls, Pits = l.Pits, Shifters = l.Shifters, Floors = l.Floors, Seams = l.Seams, Made = l.Made, Sets = l.Sets,
                Sleepers = l.Sleepers, Traps = l.Traps, Loot = l.Loot, SetTraps = l.SetTraps, Chest = l.Chest, Spawns = l.Spawns, Chests = l.Chests,
            };
            if (set != null)
            {
                m.Sleepers = set.Sleepers; m.Traps = set.Traps; m.Loot = set.Loot; m.SetTraps = set.SetTraps;
                m.Chest = set.Chest; m.Spawns = set.Spawns; m.Chests = set.Chests;
            }
            if (loot != null)
            {
                m.Loot = loot.Loot; m.Chest = loot.Chest; m.Chests = loot.Chests;
            }
            return m;
        }

        /// A deep copy.
        public static CellSet Clone(CellSet s) => new CellSet
        {
            Tag = s.Tag, Weight = s.Weight, Sleepers = Copy(s.Sleepers), Traps = Copy(s.Traps), Loot = Copy(s.Loot), SetTraps = Copy(s.SetTraps),
            Chest = s.Chest, Spawns = (SetSpawn[])(s.Spawns ?? new SetSpawn[0]).Clone(), Chests = Copy(s.Chests),
        };

        static int[][] Copy(int[][] a) => Array.ConvertAll(a ?? new int[0][], x => (int[])x.Clone());

        /// A set holding a layout's contents (the Cell Editor's NEW SET starts from what's on the canvas).
        public static CellSet Of(CellLayout l, SetTag tag) => Clone(new CellSet
        {
            Tag = tag, Sleepers = l.Sleepers, Traps = l.Traps, Loot = l.Loot, SetTraps = l.SetTraps, Chest = l.Chest, Spawns = l.Spawns, Chests = l.Chests,
        });

        /// A set as a layout with no walls (so the layout transforms, `CellLayouts.Mirrored` and `CellGen.Map`, move a set's contents too).
        public static CellLayout AsLayout(CellSet s) => new CellLayout { Name = "", Walls = new int[0][], Pits = new int[0][], Shifters = new int[0][], Floors = new int[0][],
            Sleepers = s.Sleepers, Traps = s.Traps, Loot = s.Loot, SetTraps = s.SetTraps, Chest = s.Chest, Spawns = s.Spawns, Chests = s.Chests };

        /// A set with `s`'s tag and weight and the contents of `l`.
        public static CellSet Like(CellSet s, CellLayout l)
        {
            var r = Of(l, s.Tag);
            r.Weight = s.Weight;
            return r;
        }

        /// A set flipped left to right (as `CellLayouts.Mirrored` flips a layout).
        public static CellSet Mirrored(CellSet s) => Like(s, CellLayouts.Mirrored(AsLayout(s)));

        /// The Cell Editor: swap the content fields of `l` and of its set k (0-based), so the canvas tools edit that set. Twice puts it back.
        public static void Swap(CellLayout l, int k)
        {
            var s = l.Sets[k];
            var t = (int[][])null;
            t = l.Sleepers; l.Sleepers = s.Sleepers; s.Sleepers = t;
            t = l.Traps; l.Traps = s.Traps; s.Traps = t;
            t = l.Loot; l.Loot = s.Loot; s.Loot = t;
            t = l.SetTraps; l.SetTraps = s.SetTraps; s.SetTraps = t;
            t = l.Chests; l.Chests = s.Chests; s.Chests = t;
            int c = l.Chest; l.Chest = s.Chest; s.Chest = c;
            var sp = l.Spawns; l.Spawns = s.Spawns; s.Spawns = sp;
            l.ActiveSet = l.ActiveSet == k ? -1 : k;
        }

        /// The Cell Editor: show set k (0-based) on the canvas, or the base (-1).
        public static void Show(CellLayout l, int k)
        {
            if (l.ActiveSet == k)
                return;
            if (l.ActiveSet >= 0)
                Swap(l, l.ActiveSet);
            if (k >= 0 && k < l.Sets.Length)
                Swap(l, k);
        }

        /// The layout as the game keeps it: the base in its fields, every set in `Sets` (a copy if the Cell Editor had a set showing).
        public static CellLayout Canonical(CellLayout l)
        {
            if (l.ActiveSet < 0 || l.Sets == null || l.ActiveSet >= l.Sets.Length)
                return l;
            var c = CellLayoutEdits.Clone(l);
            Swap(c, c.ActiveSet);
            return c;
        }
    }

    public static partial class CellLayouts
    {
        /// A cell's sets (Docs/CellContentSets.md): a mystery room's tier picks a set of that tier; a placed piece's modifiers pick the rest
        /// (Combat: a Combat set; Loot: a Loot set's chests and loot slots; otherwise a Plain set). No set of the tag: the base contents,
        /// which mystery rooms scale for their tier as before. Seeded from the cell's place, so every machine agrees.
        public static CellPlan PickSets(CellPlan plan, int tier, int roomSets, int cx, int cy)
        {
            plan.Set = 0;
            plan.LootSet = 0;
            if (plan.Layout < 0 || plan.Layout >= All.Length || (All[plan.Layout].Sets?.Length ?? 0) == 0)
                return plan;
            var l = All[plan.Layout];
            var rng = new DetRandom(cx * 40503 ^ cy * 7368787 ^ tier * 977 ^ roomSets * 131 ^ 0x3c6ef372);
            if (tier > 0)
            {
                plan.Set = CellSets.Pick(l, CellSets.TierTag(tier), rng);
                return plan;
            }
            bool combat = (roomSets & CellSets.RoomCombat) != 0, loot = (roomSets & CellSets.RoomLoot) != 0;
            plan.Set = CellSets.Pick(l, combat ? SetTag.Combat : SetTag.Plain, rng);
            if (loot)
                plan.LootSet = CellSets.Pick(l, SetTag.Loot, rng);
            return plan;
        }

        /// A tiered mystery room's cell (ExpansionRoom.Tier, a MysteryTier + 1): TierChance in 100 take a layout that has a set of its tier,
        /// turned any way (`PickSets` then picks the set).
        static CellPlan TierPlan(CellPlan plan, int tier, int cx, int cy)
        {
            if (tier == 0)
                return plan;
            var tag = CellSets.TierTag(tier);
            var pool = new List<int>();
            for (int i = 0; i < All.Length; i++)
                if (CellSets.Has(All[i], tag))
                    pool.Add(i);
            var rng = new DetRandom(cx * 83492791 ^ cy * 2971215 ^ tier * 6151 ^ 0x2f6b);
            if (pool.Count == 0 || rng.Int(100) >= TierChance)
                return plan;
            return new CellPlan { Layout = pool[rng.Int(pool.Count)], Rot = rng.Int(4) };
        }
    }
}
