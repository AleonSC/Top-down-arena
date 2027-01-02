using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace Arena
{
    /// One cell a hand-made room's slot can take: a cell layout by name, its weight in the slot's pool (SLOTS) and its turn in the
    /// room as drawn (0-3 quarter turns clockwise, or Any: rolled).
    public struct RoomPick
    {
        public const int Any = -1;
        public string Cell;
        public int Weight, Rot;
        public RoomPick(string cell, int weight = 1, int rot = Any) { Cell = cell; Weight = weight; Rot = rot; }
    }

    /// One set of a room that rolls BY SETS: a cell for every slot, kept together, and the set's weight.
    public sealed class RoomSet
    {
        public int Weight = 1;
        public List<RoomPick> Cells = new List<RoomPick>();
    }

    /// A hand-made room (Docs/CellDesigner.md, owner Dec 3): a piece shape whose slots (the shape's cells as drawn, A to D:
    /// `Expansion.PieceShapeBase`) take cells you picked. SLOTS: each slot rolls its own cell from its pool; SETS: one whole set
    /// rolls. TURNS: the room may come out turned or mirrored (else only where the piece lies as drawn). A draft never rolls.
    public sealed class RoomDesign
    {
        public string Name = "";
        public PieceShape Shape;
        public bool Sets, Turns, Live;
        /// A node room (Docs/NodeRooms.md, owner Dec 6): a one-cell room rolled only for the node rooms the game places (a shrine's or a
        /// relic's), never for a piece; the node stands on its cell's NODE spot (`CellLayout.Node`).
        public bool Node;
        /// A node room only for one node's rooms (owner Dec 13): 1 + its NodeKind (a relic's or a shrine's); 0: any node room. Or for the rooms
        /// a named card places (owner Dec 26, Docs/BuffRooms.md): AnyBuff, or `JobRoom` + its PieceCard (one buff room, or the mini-boss room).
        public byte NodeFor;
        public const byte AnyBuff = 99, JobRoom = 100;

        /// The job of the named room a card places (0: it has none of its own; a relic or shrine room's is its node's).
        public static byte JobOf(PieceCard card)
        {
            var d = RoomCards.Of(card);
            return d == null ? (byte)0 : d.Kind == RoomKind.Node ? (byte)((int)d.Node + 1) : (byte)(JobRoom + (int)card);
        }

        /// The card whose room this design is only for (None: a piece's, any node room's, any buff room's).
        public PieceCard JobCard => !Node || NodeFor == 0 || NodeFor == AnyBuff ? PieceCard.None : NodeFor > JobRoom ? (PieceCard)(NodeFor - JobRoom)
            : NodeFor == (byte)(NodeKind.Relic + 1) ? PieceCard.RelicRoom : NodeFor == (byte)(NodeKind.Shrine + 1) ? PieceCard.ShrineRoom : PieceCard.None;

        /// The mini-boss room's: two cells, no NODE spot (its foe wakes in its middle).
        public bool ForMiniBoss => Node && NodeFor == JobRoom + (int)PieceCard.MiniBossRoom;

        /// Can this design be a room whose job is `job` (NodeFor's numbers; -1: an old node room, its node unknown)?
        public bool Suits(int job)
        {
            if (!Node)
                return false;
            if (job >= JobRoom)
                return NodeFor == job || NodeFor == AnyBuff && RoomCards.Of((PieceCard)(job - JobRoom)).Kind == RoomKind.Buff;
            return NodeFor < AnyBuff && (NodeFor == 0 || job <= 0 || NodeFor == job);
        }
        public int Weight = 1;
        public List<List<RoomPick>> Slots = new List<List<RoomPick>>();
        public List<RoomSet> SetList = new List<RoomSet>();

        public int SlotCount => Expansion.PieceShapeCells(Shape);

        /// A new room of this shape: every slot empty, one empty set.
        public static RoomDesign New(string name, PieceShape shape)
        {
            var d = new RoomDesign { Name = name, Shape = shape, Turns = true };
            d.Fit();
            return d;
        }

        /// As many slots, and cells in every set, as the shape has (a slot with no cell yet is an empty pool; a set's missing cell a blank name).
        public void Fit()
        {
            while (Slots.Count < SlotCount) Slots.Add(new List<RoomPick>());
            while (Slots.Count > SlotCount) Slots.RemoveAt(Slots.Count - 1);
            if (SetList.Count == 0) SetList.Add(new RoomSet());
            foreach (var s in SetList)
            {
                while (s.Cells.Count < SlotCount) s.Cells.Add(new RoomPick("", 1, 0));
                while (s.Cells.Count > SlotCount) s.Cells.RemoveAt(s.Cells.Count - 1);
            }
        }

        public RoomDesign Clone()
        {
            var d = new RoomDesign { Name = Name, Shape = Shape, Sets = Sets, Turns = Turns, Live = Live, Weight = Weight, Node = Node, NodeFor = NodeFor };
            foreach (var s in Slots) d.Slots.Add(new List<RoomPick>(s));
            foreach (var s in SetList) d.SetList.Add(new RoomSet { Weight = s.Weight, Cells = new List<RoomPick>(s.Cells) });
            return d;
        }
    }

    /// The hand-made rooms: every room on the grid is one (placed pieces, mystery and surprise rooms; Docs/RoomTiers.md, owner Dec 4),
    /// a LIVE room of its shape by weight; a shape with none is bare floor. A room's tier versions (I-III, for mystery rooms) are content
    /// sets on its cells (`CellSet.Room` / `Variant`): `Variants`, `PutVariant`. From the code (RoomDesignsGenerated.Data), or
    /// RoomDesigns.txt when the Cell Editor saved one; seeded rolls only, no wire data.
    public static class RoomDesigns
    {
        public const string FileName = "RoomDesigns.txt";
        public const int Shapes = 9;
        public const int Tiers = 3;  // mystery tiers I-III (`ExpansionRoom.Tier` 1-3)

        public static List<RoomDesign> All = new List<RoomDesign>();

        static RoomDesigns() { Parse(RoomDesignsGenerated.Data.Replace("\\t", "\t").Replace("\\n", "\n")); }

        public static string SlotName(int i) => ((char)('A' + i)).ToString();

        // --- The roll -----------------------------------------------------------------------------------------------

        /// One way a shape's slots land on a piece's cells: mirrored first (left to right), then turned clockwise; Cells[i] is slot i's cell offset.
        public struct Fit { public PieceShape Shape; public bool Mirror; public int Turn; public int[][] Cells; }

        static int[][] Place(int[][] cells, bool mirror, int turn)
        {
            var r = new int[cells.Length][];
            int mx = int.MaxValue, my = int.MaxValue;
            for (int i = 0; i < cells.Length; i++)
            {
                int x = mirror ? -cells[i][0] : cells[i][0], y = cells[i][1];
                for (int t = 0; t < turn; t++) { int nx = -y; y = x; x = nx; }
                r[i] = new[] { x, y };
                mx = Math.Min(mx, x); my = Math.Min(my, y);
            }
            foreach (var c in r) { c[0] -= mx; c[1] -= my; }
            return r;
        }

        static string KeyOf(IEnumerable<int[]> cells)
        {
            var l = new List<string>();
            foreach (var c in cells) l.Add(c[0] + "," + c[1]);
            l.Sort(StringComparer.Ordinal);
            return string.Join(";", l);
        }

        /// Every shape, mirror and turn that makes exactly these lattice cells (offsets from their corner), the plain one first.
        public static List<Fit> FitsOf(IList<int[]> cells)
        {
            var fits = new List<Fit>();
            if (cells.Count == 0 || cells.Count > 4)
                return fits;
            int mx = int.MaxValue, my = int.MaxValue;
            foreach (var c in cells) { mx = Math.Min(mx, c[0]); my = Math.Min(my, c[1]); }
            var rel = new List<int[]>();
            foreach (var c in cells) rel.Add(new[] { c[0] - mx, c[1] - my });
            string want = KeyOf(rel);
            for (int s = 0; s < Shapes; s++)
            {
                var shape = (PieceShape)s;
                if (Expansion.PieceShapeCells(shape) != cells.Count)
                    continue;
                var b = Expansion.PieceShapeBase(shape);
                for (int m = 0; m < 2; m++)
                    for (int t = 0; t < 4; t++)
                    {
                        var at = Place(b, m == 1, t);
                        if (KeyOf(at) == want)
                            fits.Add(new Fit { Shape = shape, Mirror = m == 1, Turn = t, Cells = at });
                    }
            }
            return fits;
        }

        const int RollStep = 97;  // (a room's own roll is used as a place this many cells apart: no two rolls' cells meet)

        /// Can this room be rolled (LIVE, and every slot has a cell to give)?
        public static bool Usable(RoomDesign d) => d.Live && Problems(d).Count == 0;

        /// A piece's cells ({cx, cy} on the lattice) as one of your rooms, or null if its shape has no LIVE room (bare floor): a LIVE room of
        /// that shape by weight (an AS DRAWN one only where the piece lies as drawn), then its cells, then their contents: at a mystery
        /// `tier` (1-3) one of the room's variants of that tier for all its cells (`TierSets`), else the piece's modifiers' sets
        /// (`CellLayouts.PickSets`, `roomSets`: `ExpansionRoom.Sets`). Seeded from the room's own roll (`roll`: `ExpansionRoom.Roll`, this
        /// run's), wherever it stands, or from the piece's place if it has none.
        public static Dictionary<long, CellLayouts.CellPlan> Roll(IList<int[]> cells, int tier = 0, int roomSets = 0, bool node = false, int nodeKind = -1, bool calm = false, byte roll = 0)
        {
            var room = RollRoom(cells, out var fit, out int mx, out int my, out var rng, node, nodeKind, calm, roll);
            if (room == null)
                return null;
            var plans = Build(room, fit, mx, my, rng);
            if (tier > 0)
                TierSets(room, plans, tier, roll > 0 ? roll * RollStep : mx, roll > 0 ? 0 : my);
            foreach (var k in new List<long>(plans.Keys))
            {
                int cx = (int)(k >> 32), cy = (int)(uint)k;
                if (roll > 0) { cx += roll * RollStep - mx; cy -= my; }  // (as if the room stood at a place of its roll's own)
                var p = plans[k];
                if (tier <= 0)
                    p = CellLayouts.PickSets(p, 0, roomSets, cx, cy);
                p.Odds = roll > 0 ? cx * 64 + cy : 0;
                plans[k] = p;
            }
            return plans;
        }

        /// Which of your rooms a piece's cells roll (null: none of its shape), and how it lies. `node`: a node room's or a named room's cells,
        /// which roll only your rooms of that job (`RoomDesign.Suits`); a piece never rolls one. `nodeKind`: its job less one (a NodeKind for a
        /// node room; -1: unknown). `calm`: a vendor's room, which never rolls one with moving walls or floors (`Moves`; it has no traps either).
        public static RoomDesign RollRoom(IList<int[]> cells, out Fit fit, out int mx, out int my, out DetRandom rng, bool node = false, int nodeKind = -1, bool calm = false, byte roll = 0)
        {
            fit = default(Fit);
            mx = int.MaxValue; my = int.MaxValue;
            rng = null;
            var fits = FitsOf(cells);
            if (fits.Count == 0)
                return null;
            var shape = fits[0].Shape;
            foreach (var c in cells) { mx = Math.Min(mx, c[0]); my = Math.Min(my, c[1]); }
            rng = new DetRandom((roll > 0 ? roll * RollStep * 40503 : mx * 40503 ^ my * 2654435) ^ (int)shape * 977 ^ 0x52d3a1);
            rng.Int(100);  // (the retired YOURS share's draw, kept so a room rolls as it did)
            var pool = new List<RoomDesign>();
            int total = 0;
            foreach (var d in All)
                if (d.Shape == shape && (node ? d.Suits(nodeKind + 1) : !d.Node) && d.Weight > 0 && Usable(d) && !(calm && Moves(d)) && (d.Turns || fits.Exists(f => !f.Mirror && f.Turn == 0)))
                {
                    pool.Add(d);
                    total += d.Weight;
                }
            if (total == 0)
                return null;
            int at = rng.Int(total);
            var room = pool[0];
            foreach (var d in pool)
            {
                if (at < d.Weight) { room = d; break; }
                at -= d.Weight;
            }
            var ways = room.Turns ? fits : fits.FindAll(f => !f.Mirror && f.Turn == 0);
            fit = ways[rng.Int(ways.Count)];
            return room;
        }

        /// Has any of its cells a shifting wall or a moving floor?
        public static bool Moves(RoomDesign d)
        {
            foreach (var name in CellsOf(d))
            {
                int i = CellLayouts.IndexOf(name);
                if (i >= 0 && ((CellLayouts.All[i].Shifters?.Length ?? 0) > 0 || (CellLayouts.All[i].Floors?.Length ?? 0) > 0))
                    return true;
            }
            return false;
        }

        // --- Tier variants (Docs/RoomTiers.md) --------------------------------------------------------------------------

        /// A set is room `room`'s variant `v` of `tier`.
        public static bool IsVariant(CellSet s, string room, int tier, int v = -1)
            => s != null && s.Room == room && (s.Tag & CellSets.TierTag(tier)) != 0 && (v < 0 || s.Variant == v);

        /// The cells a room can take (every pool's and set's cells, by name, once each, in order).
        public static List<string> CellsOf(RoomDesign d)
        {
            var r = new List<string>();
            foreach (var sl in d.Slots) foreach (var p in sl) if (p.Cell.Length > 0 && !r.Contains(p.Cell)) r.Add(p.Cell);
            foreach (var st in d.SetList) foreach (var p in st.Cells) if (p.Cell.Length > 0 && !r.Contains(p.Cell)) r.Add(p.Cell);
            return r;
        }

        /// The room's variants of a tier: {number, weight} each, by number (a variant's weight is the largest any of its cells holds).
        public static List<int[]> Variants(RoomDesign d, int tier)
        {
            var w = new SortedDictionary<int, int>();
            foreach (string cell in CellsOf(d))
            {
                int at = CellLayouts.IndexOf(cell);
                if (at < 0) continue;
                foreach (var s in CellLayouts.All[at].Sets ?? new CellSet[0])
                    if (IsVariant(s, d.Name, tier))
                        w[s.Variant] = Math.Max(w.TryGetValue(s.Variant, out int o) ? o : 0, s.Weight);
            }
            var r = new List<int[]>();
            foreach (var kv in w) r.Add(new[] { kv.Key, kv.Value });
            return r;
        }

        /// A room's cells at a mystery tier: one of its variants of that tier by weight, the same for every cell (a cell without it keeps its
        /// own tier set if it has one, else its BASE contents); no variant of the tier: each cell's own tier set, else BASE.
        public static void TierSets(RoomDesign d, Dictionary<long, CellLayouts.CellPlan> plans, int tier, int mx, int my)
        {
            var rng = new DetRandom(mx * 92821 ^ my * 68917 ^ tier * 7919 ^ 0x1f3d5b);
            var vs = new List<int[]>();
            int total = 0;
            var have = new SortedDictionary<int, int>();
            foreach (var p in plans.Values)
            {
                if (p.Layout < 0 || p.Layout >= CellLayouts.All.Length) continue;
                foreach (var s in CellLayouts.All[p.Layout].Sets ?? new CellSet[0])
                    if (IsVariant(s, d.Name, tier) && s.Weight > 0)
                        have[s.Variant] = Math.Max(have.TryGetValue(s.Variant, out int o) ? o : 0, s.Weight);
            }
            foreach (var kv in have) { vs.Add(new[] { kv.Key, kv.Value }); total += kv.Value; }
            int pick = -1;
            if (total > 0)
            {
                int at = rng.Int(total);
                foreach (var v in vs)
                {
                    if (at < v[1]) { pick = v[0]; break; }
                    at -= v[1];
                }
            }
            foreach (var k in new List<long>(plans.Keys))
            {
                var p = plans[k];
                p.Set = 0;
                p.LootSet = 0;
                var sets = p.Layout >= 0 && p.Layout < CellLayouts.All.Length ? CellLayouts.All[p.Layout].Sets ?? new CellSet[0] : new CellSet[0];
                if (pick >= 0)
                    for (int i = 0; i < sets.Length && i < CellSets.MaxSets; i++)
                        if (IsVariant(sets[i], d.Name, tier, pick)) { p.Set = i + 1; break; }
                if (p.Set == 0)
                    p = CellLayouts.PickSets(p, tier, 0, (int)(k >> 32), (int)(uint)k);
                plans[k] = p;
            }
        }

        /// The cells a room shows as drawn: a SETS room's set `set`, a SLOTS room's first cell in every pool.
        public static List<RoomPick> Shown(RoomDesign d, int set)
        {
            var r = new List<RoomPick>();
            for (int i = 0; i < d.SlotCount; i++)
                r.Add(d.Sets ? (set >= 0 && set < d.SetList.Count && i < d.SetList[set].Cells.Count ? d.SetList[set].Cells[i] : new RoomPick("", 1, 0))
                    : i < d.Slots.Count && d.Slots[i].Count > 0 ? d.Slots[i][0] : new RoomPick("", 1, 0));
            return r;
        }

        /// Each shown cell's set index (1 + its place in `Sets`, 0: BASE) for a room's variant `v` of `tier` (tier 0: all BASE).
        public static int[] ShownSets(RoomDesign d, IList<RoomPick> shown, int tier, int v)
        {
            var r = new int[shown.Count];
            if (tier <= 0) return r;
            for (int i = 0; i < shown.Count; i++)
            {
                int at = CellLayouts.IndexOf(shown[i].Cell);
                if (at < 0) continue;
                var sets = CellLayouts.All[at].Sets ?? new CellSet[0];
                for (int k = 0; k < sets.Length; k++)
                    if (IsVariant(sets[k], d.Name, tier, v)) { r[i] = k + 1; break; }
            }
            return r;
        }

        /// The next free variant number of a tier.
        public static int NewVariant(RoomDesign d, int tier)
        {
            int n = 1;
            foreach (var v in Variants(d, tier)) n = Math.Max(n, v[0] + 1);
            return n;
        }

        /// Room `d`'s variant `v` of `tier` from a whole drawing's cells (`RoomWhole.Split` of the shown cells, each in its slot's frame as
        /// drawn): each cell takes the drawing's contents (turned back by its pick's turn) as that variant's set, its walls and pits left as
        /// they are; returns the changed cells (copies, for `CellLayoutEdits.Set`) by index in `CellLayouts.All`.
        public static Dictionary<int, CellLayout> PutVariant(RoomDesign d, IList<RoomPick> shown, CellLayout[] parts, int tier, int v, int weight)
        {
            var r = new Dictionary<int, CellLayout>();
            for (int i = 0; i < shown.Count && i < parts.Length; i++)
            {
                int at = CellLayouts.IndexOf(shown[i].Cell);
                if (at < 0 || parts[i] == null) continue;
                int rot = shown[i].Rot == RoomPick.Any ? 0 : shown[i].Rot & 3;
                var back = rot == 0 ? parts[i] : CellGen.Turn(parts[i], (4 - rot) & 3, CellLayouts.Cell, CellLayouts.Cell);
                var c = r.TryGetValue(at, out var had) ? had : CellLayoutEdits.Clone(CellSets.Canonical(CellLayouts.All[at]));
                var set = CellSets.Of(back, CellSets.TierTag(tier));
                set.Room = d.Name;
                set.Variant = v;
                set.Weight = weight;
                var list = new List<CellSet>(c.Sets ?? new CellSet[0]);
                int old = list.FindIndex(s => IsVariant(s, d.Name, tier, v));
                if (old >= 0) list[old] = set;
                else if (list.Count < CellSets.MaxSets) list.Add(set);
                c.Sets = list.ToArray();
                r[at] = c;
            }
            return r;
        }

        /// Copies of the room's cells with variant `v` of `tier` taken out (v -1: every variant of the room, every tier) or its weight changed
        /// (`weight` >= 0), by index in `CellLayouts.All`.
        public static Dictionary<int, CellLayout> EditVariant(RoomDesign d, int tier, int v, int weight = -1)
        {
            var r = new Dictionary<int, CellLayout>();
            foreach (string cell in CellsOf(d))
            {
                int at = CellLayouts.IndexOf(cell);
                if (at < 0) continue;
                var l = CellLayouts.All[at];
                bool hit = false;
                var list = new List<CellSet>();
                foreach (var s in l.Sets ?? new CellSet[0])
                {
                    bool mine = v < 0 ? s.Room == d.Name : IsVariant(s, d.Name, tier, v);
                    if (!mine) { list.Add(s); continue; }
                    hit = true;
                    if (weight < 0) continue;
                    var c = CellSets.Clone(s);
                    c.Weight = weight;
                    list.Add(c);
                }
                if (!hit) continue;
                var copy = CellLayoutEdits.Clone(CellSets.Canonical(l));
                copy.Sets = list.ToArray();
                r[at] = copy;
            }
            return r;
        }

        /// The problems variant `v` of `tier` brings into the room's cells that BASE doesn't have (a chest, enemy or trap inside a wall or pit
        /// drawn on BASE since), "cell: problem" each.
        public static List<string> VariantProblems(RoomDesign d, int tier, int v)
        {
            var r = new List<string>();
            foreach (string cell in CellsOf(d))
            {
                int at = CellLayouts.IndexOf(cell);
                if (at < 0) continue;
                var l = CellLayouts.All[at];
                var sets = l.Sets ?? new CellSet[0];
                int k = Array.FindIndex(sets, s => IsVariant(s, d.Name, tier, v));
                if (k < 0) continue;
                var had = new HashSet<string>();
                foreach (var p in CellLayoutEdits.ProblemsAt(l)) had.Add(p.Text);
                foreach (var p in CellLayoutEdits.ProblemsAt(CellSets.Apply(l, new CellLayouts.CellPlan { Layout = at, Set = k + 1 })))
                    if (!had.Contains(p.Text)) { r.Add(cell + ": " + p.Text); had.Add(p.Text); }
            }
            return r;
        }

        /// How many of the room's cells hold variant `v` of `tier` (`have`) out of all the cells it can take.
        public static int VariantCover(RoomDesign d, int tier, int v, out int total)
        {
            var cells = CellsOf(d);
            total = cells.Count;
            int have = 0;
            foreach (string cell in cells)
            {
                int at = CellLayouts.IndexOf(cell);
                if (at >= 0 && Array.Exists(CellLayouts.All[at].Sets ?? new CellSet[0], s => IsVariant(s, d.Name, tier, v))) have++;
            }
            return have;
        }

        /// Copies of the room's cells with variant `from` of `tier` copied as variant `to` (same contents and weight): DUPLICATE.
        public static Dictionary<int, CellLayout> CopyVariant(RoomDesign d, int tier, int from, int to)
        {
            var r = new Dictionary<int, CellLayout>();
            foreach (string cell in CellsOf(d))
            {
                int at = CellLayouts.IndexOf(cell);
                if (at < 0) continue;
                var sets = CellLayouts.All[at].Sets ?? new CellSet[0];
                var src = Array.Find(sets, s => IsVariant(s, d.Name, tier, from));
                if (src == null || sets.Length >= CellSets.MaxSets || Array.Exists(sets, s => IsVariant(s, d.Name, tier, to))) continue;
                var copy = CellLayoutEdits.Clone(CellSets.Canonical(CellLayouts.All[at]));
                var c = CellSets.Clone(src);
                c.Variant = to;
                var list = new List<CellSet>(copy.Sets ?? new CellSet[0]) { c };
                copy.Sets = list.ToArray();
                r[at] = copy;
            }
            return r;
        }

        /// The other cells that can fill each slot (a SLOTS pool's other cells, a SETS room's other sets) given variant `v` of `tier` where they
        /// lack it: the shown cell's contents in that slot, as they lie in the room, turned into each cell's own frame, each thing that would
        /// land in that cell's walls or pits moved to the nearest free spot (`CellSets.FitInto`: `moved`; `stuck` found none and stays put,
        /// `VariantProblems` flags it). Copies by index in `CellLayouts.All`.
        public static Dictionary<int, CellLayout> SpreadVariant(RoomDesign d, IList<RoomPick> shown, int tier, int v, out int moved, out int stuck)
        {
            moved = stuck = 0;
            var r = new Dictionary<int, CellLayout>();
            for (int i = 0; i < shown.Count; i++)
            {
                int src = CellLayouts.IndexOf(shown[i].Cell);
                if (src < 0) continue;
                var set = Array.Find(CellLayouts.All[src].Sets ?? new CellSet[0], s => IsVariant(s, d.Name, tier, v));
                if (set == null) continue;
                int r0 = shown[i].Rot == RoomPick.Any ? 0 : shown[i].Rot & 3;
                var asLaid = r0 == 0 ? CellSets.AsLayout(set) : CellGen.Turn(CellSets.AsLayout(set), r0, CellLayouts.Cell, CellLayouts.Cell);
                var others = new List<RoomPick>();
                if (d.Sets) { foreach (var st in d.SetList) if (i < st.Cells.Count) others.Add(st.Cells[i]); }
                else if (i < d.Slots.Count) others.AddRange(d.Slots[i]);
                foreach (var p in others)
                {
                    int at = CellLayouts.IndexOf(p.Cell);
                    if (at < 0 || at == src) continue;
                    var cur = r.TryGetValue(at, out var had) ? had : CellLayouts.All[at];
                    var sets = cur.Sets ?? new CellSet[0];
                    if (sets.Length >= CellSets.MaxSets || Array.Exists(sets, s => IsVariant(s, d.Name, tier, v))) continue;
                    int r1 = p.Rot == RoomPick.Any ? 0 : p.Rot & 3;
                    var own = r1 == 0 ? asLaid : CellGen.Turn(asLaid, (4 - r1) & 3, CellLayouts.Cell, CellLayouts.Cell);
                    var c = CellSets.FitInto(cur, CellSets.Of(own, CellSets.TierTag(tier)), out int mv, out int st);
                    moved += mv;
                    stuck += st;
                    c.Tag = CellSets.TierTag(tier);
                    c.Room = d.Name;
                    c.Variant = v;
                    c.Weight = set.Weight;
                    var copy = had ?? CellLayoutEdits.Clone(CellSets.Canonical(cur));
                    copy.Sets = new List<CellSet>(copy.Sets ?? new CellSet[0]) { c }.ToArray();
                    r[at] = copy;
                }
            }
            return r;
        }

        /// Copies of the room's cells with its variants' room name changed (a room renamed), by index in `CellLayouts.All`.
        public static Dictionary<int, CellLayout> RenameVariants(RoomDesign d, string from)
        {
            var r = new Dictionary<int, CellLayout>();
            foreach (string cell in CellsOf(d))
            {
                int at = CellLayouts.IndexOf(cell);
                if (at < 0 || !Array.Exists(CellLayouts.All[at].Sets ?? new CellSet[0], s => s.Room == from)) continue;
                var copy = CellLayoutEdits.Clone(CellSets.Canonical(CellLayouts.All[at]));
                foreach (var s in copy.Sets) if (s.Room == from) s.Room = d.Name;
                r[at] = copy;
            }
            return r;
        }

        /// The room's cells with this fit at lattice corner (x, y): each slot's cell, turned by its own turn and the room's.
        public static Dictionary<long, CellLayouts.CellPlan> Build(RoomDesign d, Fit fit, int x, int y, DetRandom rng)
        {
            var picks = PickCells(d, rng);
            var plans = new Dictionary<long, CellLayouts.CellPlan>();
            for (int i = 0; i < fit.Cells.Length && i < picks.Count; i++)
                plans[CellLayouts.CellKey(x + fit.Cells[i][0], y + fit.Cells[i][1])] = PlanOf(picks[i], fit, rng);
            return plans;
        }

        /// A slot's pick in the room as drawn, placed by the fit: the room's mirror then turn on top of the cell's own turn.
        static CellLayouts.CellPlan PlanOf(RoomPick p, Fit fit, DetRandom rng)
        {
            int r = p.Rot == RoomPick.Any ? rng.Int(4) : p.Rot & 3;
            return new CellLayouts.CellPlan { Layout = Math.Max(0, CellLayouts.IndexOf(p.Cell)), Mirror = fit.Mirror, Rot = (fit.Mirror ? fit.Turn - r : fit.Turn + r) & 3 };
        }

        /// One cell per slot: a set by weight (SETS), or each slot's pool by weight (SLOTS).
        public static List<RoomPick> PickCells(RoomDesign d, DetRandom rng)
        {
            var r = new List<RoomPick>();
            if (d.Sets)
            {
                var sets = d.SetList.FindAll(s => s.Weight > 0 && SetOk(s));
                if (sets.Count == 0)
                    return r;
                int total = 0;
                foreach (var s in sets) total += s.Weight;
                int at = rng.Int(total);
                foreach (var s in sets)
                {
                    if (at < s.Weight) return new List<RoomPick>(s.Cells);
                    at -= s.Weight;
                }
                return new List<RoomPick>(sets[0].Cells);
            }
            foreach (var slot in d.Slots)
            {
                var ok = slot.FindAll(p => p.Weight > 0 && CellLayouts.IndexOf(p.Cell) >= 0);
                int total = 0;
                foreach (var p in ok) total += p.Weight;
                int at = rng.Int(Math.Max(1, total));
                var pick = ok.Count > 0 ? ok[0] : new RoomPick("", 1, 0);
                foreach (var p in ok)
                {
                    if (at < p.Weight) { pick = p; break; }
                    at -= p.Weight;
                }
                r.Add(pick);
            }
            return r;
        }

        static bool SetOk(RoomSet s) => s.Cells.TrueForAll(p => CellLayouts.IndexOf(p.Cell) >= 0);

        /// What stops a room rolling: an empty slot, a set with a gap, a cell that isn't there.
        public static List<string> Problems(RoomDesign d)
        {
            var list = new List<string>();
            if (d.Slots.Count != d.SlotCount)
                list.Add("the slots don't match the shape");
            if (d.Sets)
            {
                if (!d.SetList.Exists(s => s.Weight > 0))
                    list.Add("no set to roll");
                for (int i = 0; i < d.SetList.Count; i++)
                    if (d.SetList[i].Cells.Count != d.SlotCount || !SetOk(d.SetList[i]))
                        list.Add("set " + (i + 1) + " has a slot with no cell");
            }
            else
                for (int i = 0; i < d.Slots.Count; i++)
                    if (!d.Slots[i].Exists(p => p.Weight > 0 && CellLayouts.IndexOf(p.Cell) >= 0))
                        list.Add("slot " + SlotName(i) + " has no cell");
            if (d.ForMiniBoss)
            {
                if (d.Shape != PieceShape.Domino)
                    list.Add("a mini-boss room is two cells");
            }
            else if (d.Node && d.Shape != PieceShape.Mono)
                list.Add("a node room is one cell");
            else if (d.Node)
                foreach (var c in CellsOf(d))
                {
                    int at = CellLayouts.IndexOf(c);
                    if (at >= 0 && CellLayouts.All[at].Node == null)
                    {
                        list.Add("cell " + c + " has no NODE spot");
                        break;
                    }
                }
            return list;
        }

        /// Where a cell is used: "room · slot A, C" for every room it's in.
        public static List<string> UsedIn(string cell)
        {
            var r = new List<string>();
            foreach (var d in All)
            {
                var slots = new List<string>();
                for (int i = 0; i < d.SlotCount; i++)
                {
                    bool hit = d.Sets ? d.SetList.Exists(s => i < s.Cells.Count && s.Cells[i].Cell == cell) : i < d.Slots.Count && d.Slots[i].Exists(p => p.Cell == cell);
                    if (hit) slots.Add(SlotName(i));
                }
                if (slots.Count > 0)
                    r.Add(d.Name + " · slot " + string.Join(", ", slots.ToArray()));
            }
            return r;
        }

        // --- Text -----------------------------------------------------------------------------------------------------
        // One line per room, tab separated (an old file's `share` and `noroll` lines, the retired YOURS shares and ROOMS ONLY, are read past):
        //   room   <name> <shape> slots|sets turns|drawn live|draft <weight> <body>
        // SLOTS body: slots split by '|', each a pool of cell@weight@turn split by ';' (turn * = any).
        // SETS body: sets split by '|', each weight;cell@turn;cell@turn...

        static string Rot(int r) => r == RoomPick.Any ? "*" : r.ToString();
        static int RotOf(string s) => s == "*" ? RoomPick.Any : int.TryParse(s, out int v) ? v & 3 : 0;
        static int Num(string s, int or) => int.TryParse(s, out int v) ? v : or;
        static string Clean(string s) => s.Replace("\t", " ").Replace("|", "/").Replace(";", ",").Replace("@", "a").Replace("\n", " ");
        static string CleanRoom(string s) => Clean(s).Replace("/", "-");  // (a room's name is in its variants' set text too: CellLayoutEdits.JoinSets)

        public static string Line(RoomDesign d)
        {
            var body = new StringBuilder();
            if (d.Sets)
                for (int i = 0; i < d.SetList.Count; i++)
                {
                    if (i > 0) body.Append('|');
                    body.Append(d.SetList[i].Weight);
                    foreach (var p in d.SetList[i].Cells)
                        body.Append(';').Append(Clean(p.Cell)).Append('@').Append(Rot(p.Rot));
                }
            else
                for (int i = 0; i < d.Slots.Count; i++)
                {
                    if (i > 0) body.Append('|');
                    for (int j = 0; j < d.Slots[i].Count; j++)
                    {
                        var p = d.Slots[i][j];
                        if (j > 0) body.Append(';');
                        body.Append(Clean(p.Cell)).Append('@').Append(p.Weight).Append('@').Append(Rot(p.Rot));
                    }
                }
            return "room\t" + CleanRoom(d.Name) + "\t" + d.Shape + "\t" + (d.Sets ? "sets" : "slots") + "\t" + (d.Turns ? "turns" : "drawn") + "\t"
                + (d.Live ? "live" : "draft") + "\t" + d.Weight + "\t" + body + (d.Node ? "\t" + NodeTag(d.NodeFor) : "");
        }

        /// A node room's save tag: node (any), relic or shrine; a named room's: buff (any buff room) or its card's name.
        static string NodeTag(byte nodeFor) => nodeFor == RoomDesign.AnyBuff ? "buff" : nodeFor > RoomDesign.JobRoom ? ((PieceCard)(nodeFor - RoomDesign.JobRoom)).ToString().ToLowerInvariant() : nodeFor == (byte)(NodeKind.Relic + 1) ? "relic" : nodeFor == (byte)(NodeKind.Shrine + 1) ? "shrine" : "node";
        static int NodeTagOf(string tag)
        {
            if (tag == "buff")
                return RoomDesign.AnyBuff;
            foreach (var d in RoomCards.All)
                if (d.Kind != RoomKind.Node && tag == d.Card.ToString().ToLowerInvariant())
                    return RoomDesign.JobOf(d.Card);
            return tag == "node" ? 0 : tag == "relic" ? (int)NodeKind.Relic + 1 : tag == "shrine" ? (int)NodeKind.Shrine + 1 : -1;
        }

        public static RoomDesign ParseRoom(string line)
        {
            var f = line.Split('\t');
            if (f.Length < 8 || f[0] != "room")
                return null;
            PieceShape shape;
            try { shape = (PieceShape)Enum.Parse(typeof(PieceShape), f[2]); }
            catch (ArgumentException) { return null; }
            var d = new RoomDesign { Name = f[1], Shape = shape, Sets = f[3] == "sets", Turns = f[4] == "turns", Live = f[5] == "live", Weight = Num(f[6], 1), Node = f.Length > 8 && NodeTagOf(f[8]) >= 0, NodeFor = (byte)(f.Length > 8 ? Math.Max(0, NodeTagOf(f[8])) : 0) };
            d.SetList.Clear();
            var parts = f[7].Length > 0 ? f[7].Split('|') : new string[0];
            if (d.Sets)
                foreach (var part in parts)
                {
                    var bits = part.Split(';');
                    var s = new RoomSet { Weight = Num(bits[0], 1) };
                    for (int i = 1; i < bits.Length; i++)
                    {
                        var c = bits[i].Split('@');
                        s.Cells.Add(new RoomPick(c[0], 1, c.Length > 1 ? RotOf(c[1]) : 0));
                    }
                    d.SetList.Add(s);
                }
            else
                foreach (var part in parts)
                {
                    var pool = new List<RoomPick>();
                    foreach (var bit in part.Split(';'))
                    {
                        if (bit.Length == 0) continue;
                        var c = bit.Split('@');
                        pool.Add(new RoomPick(c[0], c.Length > 1 ? Num(c[1], 1) : 1, c.Length > 2 ? RotOf(c[2]) : RoomPick.Any));
                    }
                    d.Slots.Add(pool);
                }
            d.Fit();
            return d;
        }

        public static string Text()
        {
            var sb = new StringBuilder();
            foreach (var d in All)
                sb.Append(Line(d)).Append('\n');
            return sb.ToString();
        }

        /// Replace everything with this text (`Text`'s lines; a line it can't read is skipped).
        public static void Parse(string text)
        {
            All = new List<RoomDesign>();
            foreach (var raw in text.Split('\n'))
            {
                string ln = raw.TrimEnd('\r');
                var f = ln.Split('\t');
                if (f[0] == "room")
                {
                    var d = ParseRoom(ln);
                    if (d != null) All.Add(d);
                }
            }
        }

        /// The code's rooms as `Data` holds them (a SAVE in the Unity editor writes `Text` there: LayoutFold.Rooms).
        public static string Escaped(string text) => text.Replace("\\", "\\\\").Replace("\"", "\\\"").Replace("\t", "\\t").Replace("\n", "\\n");

        /// The saved file's rooms, plus the code's rooms it doesn't have (by name), so a room put in the code after the file was saved
        /// still shows (owner Dec 8: a pasted room missing in the editor); the file wins for a room both have.
        public static void Load(string path)
        {
            if (!File.Exists(path)) return;
            Parse(File.ReadAllText(path));
            var mine = All;
            Reset();
            var code = All;
            All = mine;
            foreach (var d in code)
                if (!All.Exists(x => x.Name == d.Name)) All.Add(d);
        }

        public static void Save(string path) => SaveStore.SafeWrite(path, Text());

        /// Back to the code's rooms.
        public static void Reset() => Parse(RoomDesignsGenerated.Data.Replace("\\t", "\t").Replace("\\n", "\n"));
    }
}
