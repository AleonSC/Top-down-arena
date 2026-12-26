using System;
using System.Collections.Generic;

namespace Arena
{
    /// What a content set is for (Docs/CellContentSets.md): a placed piece's modifiers (Plain, Combat, Loot) or a mystery room's tier. A set
    /// can carry several (owner Dec 4, e.g. Combat | Loot: a Combat + Loot piece's whole contents).
    [Flags]
    public enum SetTag : byte { Plain = 1, Combat = 2, Loot = 4, Tier1 = 8, Tier2 = 16, Tier3 = 32 }

    /// One content set of a cell layout (`CellLayout.Sets`, owner Dec 4): everything in the cell but its walls, pits and shifting walls, with
    /// a tag and a weight. Numbers are in the design frame, as the layout's own.
    public sealed class CellSet
    {
        public SetTag Tag = SetTag.Plain;
        public int Weight = 1;     // its share among the cell's sets of the same tag (0: kept, never rolled)
        public int[][] SetTraps = new int[0][];
        public SetSpawn[] Spawns = new SetSpawn[0];
        public int[][] Chests = new int[0][];
        public string Room = "";   // a hand-made room's tier variant (Docs/RoomTiers.md): the room it belongs to ("": the cell's own set)
        public int Variant;        // ...and its number among that room's variants of the tier (`RoomDesigns.Variants`)
    }

    /// Content sets: the pick (`CellLayouts.PickSets`), applying a set to its layout, and the Cell Editor's swap.
    public static class CellSets
    {
        public const int MaxSets = 63;  // per layout (a plan keeps the index in 6 bits: CellLayouts.TurnedOf's cache key)

        /// `ExpansionRoom.Sets` bits: the piece's modifiers that pick a set (PieceMods.cs).
        public const byte RoomCombat = 1, RoomLoot = 2;

        /// Every tag, in the editor's order, with its name and short name (the SET row's key: one tag by name, several as "C+L").
        public static readonly SetTag[] Tags = { SetTag.Plain, SetTag.Combat, SetTag.Loot, SetTag.Tier1, SetTag.Tier2, SetTag.Tier3 };
        public static readonly string[] TagNames = { "PLAIN", "COMBAT", "LOOT", "TIER I", "TIER II", "TIER III" };
        public static readonly string[] TagShort = { "P", "C", "L", "I", "II", "III" };
        public const SetTag PieceTags = SetTag.Plain | SetTag.Combat | SetTag.Loot, TierTags = SetTag.Tier1 | SetTag.Tier2 | SetTag.Tier3;

        /// A set's tags by name ("COMBAT + LOOT"), or short ("C+L") when there are several and `brief`.
        public static string TagName(SetTag t, bool brief = false)
        {
            var parts = new List<string>();
            for (int i = 0; i < Tags.Length; i++)
                if ((t & Tags[i]) != 0)
                    parts.Add(TagNames[i]);
            if (parts.Count == 0)
                return "NO TAG";
            if (parts.Count == 1 || !brief)
                return string.Join(" + ", parts);
            parts.Clear();
            for (int i = 0; i < Tags.Length; i++)
                if ((t & Tags[i]) != 0)
                    parts.Add(TagShort[i]);
            return string.Join("+", parts);
        }

        /// The save line's and code's text of a set's tags: "Combat", "Combat+Loot" (`ParseTag` reads it; an old single tag reads as is).
        public static string TagText(SetTag t)
        {
            var parts = new List<string>();
            foreach (var g in Tags)
                if ((t & g) != 0)
                    parts.Add(g.ToString());
            return string.Join("+", parts);
        }

        /// Tags from `TagText`; a name this build doesn't know is left out (false if none is known).
        public static bool ParseTag(string text, out SetTag tag)
        {
            tag = 0;
            foreach (var part in text.Split('+'))
                foreach (var g in Tags)
                    if (part.Trim() == g.ToString())
                        tag |= g;
            return tag != 0;
        }

        /// The tag of a mystery tier (`ExpansionRoom.Tier`: a MysteryTier + 1).
        public static SetTag TierTag(int tier) => (SetTag)((int)SetTag.Tier1 << Math.Max(0, Math.Min(2, tier - 1)));

        /// Does layout `l` hold a set carrying this tag that can roll?
        public static bool Has(CellLayout l, SetTag tag) => Has(l, s => (s.Tag & tag) != 0);

        static bool Has(CellLayout l, Func<CellSet, bool> fits)
        {
            foreach (var s in l.Sets ?? new CellSet[0])
                if (fits(s) && s.Weight > 0)
                    return true;
            return false;
        }

        /// A set carrying this tag, by weight (1 + its index in `Sets`), or 0 if the layout has none.
        public static int Pick(CellLayout l, SetTag tag, DetRandom rng) => Pick(l, s => (s.Tag & tag) != 0, rng);

        /// A set that fits, by weight (1 + its index in `Sets`), or 0 if none does.
        public static int Pick(CellLayout l, Func<CellSet, bool> fits, DetRandom rng)
        {
            var sets = l.Sets ?? new CellSet[0];
            int total = 0;
            for (int i = 0; i < sets.Length && i < MaxSets; i++)
                if (fits(sets[i]) && sets[i].Weight > 0)
                    total += sets[i].Weight;
            if (total == 0)
                return 0;
            int roll = rng.Int(total);
            for (int i = 0; i < sets.Length && i < MaxSets; i++)
                if (fits(sets[i]) && sets[i].Weight > 0 && (roll -= sets[i].Weight) < 0)
                    return i + 1;
            return 0;
        }

        /// A placed piece's set for these modifiers: one tagged with `need` (Combat, or Plain for a piece without it) and, only for a Loot piece,
        /// Loot. So a Combat + Loot set serves only Combat + Loot pieces, and a set tagged Plain + Combat serves both plain and Combat pieces.
        public static bool FitsPiece(CellSet s, SetTag need, bool loot) => (s.Tag & need) != 0 && ((s.Tag & SetTag.Loot) != 0) == loot;

        /// The layout a plan builds with its sets in: the set's contents in place of the base's (and the loot set's chests).
        public static CellLayout Apply(CellLayout l, CellLayouts.CellPlan plan)
        {
            var sets = l.Sets ?? new CellSet[0];
            var set = plan.Set > 0 && plan.Set <= sets.Length ? sets[plan.Set - 1] : null;
            var loot = plan.LootSet > 0 && plan.LootSet <= sets.Length ? sets[plan.LootSet - 1] : null;
            if (set == null && loot == null)
                return l;
            var m = new CellLayout
            {
                Name = l.Name, Walls = l.Walls, Pits = l.Pits, LowWalls = l.LowWalls, Shifters = l.Shifters, Floors = l.Floors, Seams = l.Seams, Made = l.Made, Sets = l.Sets, Node = l.Node,
                SetTraps = l.SetTraps, Spawns = l.Spawns, Chests = l.Chests,
            };
            if (set != null)
            {
                m.SetTraps = set.SetTraps;
                m.Spawns = set.Spawns; m.Chests = set.Chests;
            }
            if (loot != null)
            {
                m.Chests = loot.Chests;
            }
            return m;
        }

        /// A set's contents fitted into a cell with other walls (SPREAD, Docs/RoomTiers.md): each chest, enemy spot and set trap that would
        /// make a problem there (in a wall or pit, off the floor squares, over another trap) moves to the nearest spot that doesn't, searched in
        /// rings out to `Reach` (25 px steps for chests and enemies, whole 50 px squares for traps); one with no free spot stays put (`stuck`).
        public static CellSet FitInto(CellLayout cell, CellSet set, out int moved, out int stuck)
        {
            moved = stuck = 0;
            var l = new CellLayout { Name = cell.Name, Walls = cell.Walls, Pits = cell.Pits, LowWalls = cell.LowWalls, Shifters = cell.Shifters, Floors = cell.Floors, Seams = cell.Seams, Node = cell.Node,
                SetTraps = new int[0][], Spawns = new SetSpawn[0], Chests = new int[0][] };
            var r = Clone(set);
            Func<int> Count = () => CellLayoutEdits.ProblemsAt(l).Count;
            int base0 = Count();
            var traps = new List<int[]>();
            foreach (var t in r.SetTraps ?? new int[0][])
            {
                var fit = Fit(50, (dx, dy) => { var c = Shifted(t, dx, dy); l.SetTraps = traps.Concat1(c); return Count() <= base0; }, ref moved, ref stuck);
                var done = Shifted(t, fit[0], fit[1]);
                traps.Add(done);
                l.SetTraps = traps.ToArray();
            }
            r.SetTraps = traps.ToArray();
            base0 = Count();
            var chests = new List<int[]>();
            foreach (var ch in r.Chests ?? new int[0][])
            {
                var fit = Fit(25, (dx, dy) => { var c = (int[])ch.Clone(); c[1] += dx; c[2] += dy; l.Chests = chests.Concat1(c); return Count() <= base0; }, ref moved, ref stuck);
                var done = (int[])ch.Clone();
                done[1] += fit[0];
                done[2] += fit[1];
                chests.Add(done);
                l.Chests = chests.ToArray();
            }
            r.Chests = chests.ToArray();
            base0 = Count();
            var spawns = new List<SetSpawn>();
            foreach (var sp in r.Spawns ?? new SetSpawn[0])
            {
                var fit = Fit(25, (dx, dy) => { var c = sp; c.X += dx; c.Y += dy; var a = new List<SetSpawn>(spawns) { c }; l.Spawns = a.ToArray(); return Count() <= base0; }, ref moved, ref stuck);
                var done = sp;
                done.X += fit[0];
                done.Y += fit[1];
                spawns.Add(done);
                l.Spawns = spawns.ToArray();
            }
            r.Spawns = spawns.ToArray();
            return r;
        }

        /// How far a SPREAD item may move to fit (design px).
        public const int Reach = 200;

        /// The nearest offset (rings of `step` out to `Reach`, inside the cell) at which `ok` holds; {0, 0} (and stuck) if none.
        static int[] Fit(int step, Func<int, int, bool> ok, ref int moved, ref int stuck)
        {
            if (ok(0, 0)) return new[] { 0, 0 };
            for (int ring = 1; ring * step <= Reach; ring++)
            {
                int[] best = null;
                int bestD = int.MaxValue;
                for (int i = -ring; i <= ring; i++)
                    for (int j = -ring; j <= ring; j++)
                    {
                        if (Math.Max(Math.Abs(i), Math.Abs(j)) != ring) continue;
                        int d = i * i + j * j;
                        if (d >= bestD || !ok(i * step, j * step)) continue;
                        best = new[] { i * step, j * step };
                        bestD = d;
                    }
                if (best != null) { moved++; return best; }
            }
            stuck++;
            return new[] { 0, 0 };
        }

        /// A set trap moved by (dx, dy) (a laser's both ends).
        static int[] Shifted(int[] t, int dx, int dy)
        {
            var c = (int[])t.Clone();
            c[1] += dx;
            c[2] += dy;
            if (Wiring.TwoPoint(c[0])) { c[3] += dx; c[4] += dy; }
            return c;
        }

        static int[][] Concat1(this List<int[]> l, int[] x) { var a = new List<int[]>(l) { x }; return a.ToArray(); }

        /// A deep copy.
        public static CellSet Clone(CellSet s) => new CellSet
        {
            Tag = s.Tag, Weight = s.Weight, SetTraps = Copy(s.SetTraps), Room = s.Room ?? "", Variant = s.Variant,
            Spawns = (SetSpawn[])(s.Spawns ?? new SetSpawn[0]).Clone(), Chests = Copy(s.Chests),
        };

        static int[][] Copy(int[][] a) => Array.ConvertAll(a ?? new int[0][], x => (int[])x.Clone());

        /// A set holding a layout's contents (the Cell Editor's NEW SET starts from what's on the canvas).
        public static CellSet Of(CellLayout l, SetTag tag) => Clone(new CellSet
        {
            Tag = tag, SetTraps = l.SetTraps, Spawns = l.Spawns, Chests = l.Chests,
        });

        /// A set as a layout with no walls (so the layout transforms, `CellLayouts.Mirrored` and `CellGen.Map`, move a set's contents too).
        public static CellLayout AsLayout(CellSet s) => new CellLayout { Name = "", Walls = new int[0][], Pits = new int[0][], Shifters = new int[0][], Floors = new int[0][],
            SetTraps = s.SetTraps, Spawns = s.Spawns, Chests = s.Chests };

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
            t = l.SetTraps; l.SetTraps = s.SetTraps; s.SetTraps = t;
            t = l.Chests; l.Chests = s.Chests; s.Chests = t;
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
        /// A cell's sets (Docs/CellContentSets.md): a mystery room's tier picks a set carrying that tier; a placed piece's modifiers pick the rest
        /// (Combat: a Combat set; Loot: a mixed set tagged Loot and Combat / Plain, else a Loot set's chests over the Combat /
        /// Plain set; otherwise a Plain set). No set of the tag: the base contents. Seeded from the cell's place, so every machine agrees.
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
                plan.Set = CellSets.Pick(l, s => (s.Tag & CellSets.TierTag(tier)) != 0 && string.IsNullOrEmpty(s.Room), rng);  // (a room's tier variants: RoomDesigns.Roll)
                return plan;
            }
            bool combat = (roomSets & CellSets.RoomCombat) != 0, loot = (roomSets & CellSets.RoomLoot) != 0;
            var need = combat ? SetTag.Combat : SetTag.Plain;
            if (loot)
            {
                // (a mixed set first: one tagged Combat + Loot (or Plain + Loot) is the whole room's contents)
                plan.Set = CellSets.Pick(l, s => CellSets.FitsPiece(s, need, true), rng);
                if (plan.Set > 0)
                    return plan;
            }
            plan.Set = CellSets.Pick(l, s => CellSets.FitsPiece(s, need, false), rng);
            if (loot)
                plan.LootSet = CellSets.Pick(l, s => (s.Tag & CellSets.PieceTags) == SetTag.Loot, rng);  // (its chests: a set tagged Loot alone)
            return plan;
        }

    }
}
