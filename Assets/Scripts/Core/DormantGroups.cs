using System;
using System.Collections.Generic;

namespace Arena
{
    /// Dormant groups (Docs/FogOfWar.md, "Dormant groups"): when a piece card is built, each of its cells has a chance of holding a
    /// sleeping group of the faction enemies of the wave it was built on. They stand still (no moving, shooting, or counting for the
    /// wave) in the unseen room until it is seen (RoomFog.cs) or one of them is hit; then the room's groups wake and fight.
    public static class DormantGroups
    {
        public static float CellChance = 0.65f;  // each sleeper slot of a Combat piece: the chance it holds a group (static: tests set it; owner Nov 20: combat rooms hold the majority)
        public static float PlainChance = 0.2f;  // each sleeper slot of a plain piece (no combat modifier): a few hold one
        public const float Spread = 46f;        // the group's spacing, a tight cluster round the cell's middle

        /// How many enemies a group holds on this wave: 3, then one more every 15 waves, at most 6.
        public static int GroupSize(int wave) => Math.Min(6, 3 + Math.Max(0, wave) / 15);

        /// The middles of every grid cell in a room's boxes.
        public static List<V2> CellMids(IList<ExpansionRoom> boxes)
        {
            var mids = new List<V2>();
            int c = Expansion.GridCell;
            foreach (var b in boxes)
                for (int y = b.Y; y + c <= b.Y1; y += c)
                    for (int x = b.X; x + c <= b.X1; x += c)
                        mids.Add(new V2(x + c / 2f, y + c / 2f));
            return mids;
        }

        /// Where the k-th of n stands: a ring round the middle (one in the middle from 5 up).
        public static V2 Spot(V2 mid, int k, int n)
        {
            if (n >= 5 && k == 0)
                return mid;
            int ring = n >= 5 ? n - 1 : n, i = n >= 5 ? k - 1 : k;
            return mid + V2.FromAngle(MathX.Tau * i / ring + 0.4f) * Spread * (n >= 5 ? 1.6f : 1.1f);
        }
    }

    public partial class Game
    {
        /// The faction enemies a group can be drawn from on this wave: the coming boss's faction as far as the wave reaches into it,
        /// with no bosses, minis, planted things or pairs. Sorted, so the host's rolls repeat.
        public List<EnemyType> DormantPool(int wave)
        {
            wave = Math.Max(1, wave);
            var f = FactionFor(ApproachBossAt(wave));
            int reach = Math.Max(1, ApproachStepAt(wave));
            var pool = new List<EnemyType>();
            foreach (var m in f.Members)
            {
                var d = Defs.Get(m.Type);
                if (m.From > reach || d.IsBoss || d.Mini || IsPlanted(m.Type) || m.Type == EnemyType.SpawnPortal
                    || m.Type == EnemyType.BoundWraith || m.Type == EnemyType.Pylon || pool.Contains(m.Type))
                    continue;
                pool.Add(m.Type);
            }
            if (pool.Count == 0)
                pool.Add(f.Members[0].Type);
            pool.Sort();
            return pool;
        }

        /// Host, as a piece card is built: each cell rolls for a sleeping group of this wave's faction enemies. Returns how many groups.
        internal int PlantDormantGroups(IList<ExpansionRoom> boxes, bool atLeastOne = false, EnemyType? only = null, int groupSize = 0, bool all = false, float? chance = null)
        {
            if (!IsHost || !ExpandingOn || boxes.Count == 0)
                return 0;
            var pool = only.HasValue ? new List<EnemyType> { only.Value } : DormantPool(Wave);
            var roll = new DetRandom(expandSeed * 31 + boxes[0].X * 7 + boxes[0].Y * 13 + Wave);
            int groups = 0, size = groupSize > 0 ? groupSize : DormantGroups.GroupSize(Wave);
            var plans = Expanded.Exists(Expansion.IsGridCore) ? CellLayouts.Plans(Expanded) : null;
            var mids = plans != null ? CellLayouts.SleeperSlots(boxes, Expanded) : new List<V2>();  // (a cell layout's sleeper slots; rooms off the lattice use their cells' middles)
            var setCells = plans != null ? PlantSetSpawns(boxes, plans, roll, ref groups) : null;  // (a layout's set enemies, Cell Editor: those cells roll none)
            if (setCells != null && setCells.Count > 0)
                mids.RemoveAll(m => { CellLayouts.CellOf(m.X, m.Y, out int scx, out int scy); return setCells.Contains(CellLayouts.CellKey(scx, scy)); });
            bool slots = mids.Count > 0;
            if (!slots && (setCells == null || setCells.Count == 0))
                mids = DormantGroups.CellMids(boxes);
            var cellOf = new List<long>(mids.Count);  // each slot's lattice cell: a Combat piece guarantees a group in every cell (owner Nov 20)
            foreach (var m in mids)
            {
                CellLayouts.CellOf(m.X, m.Y, out int mcx, out int mcy);
                cellOf.Add(slots ? ((long)mcx << 32) ^ (uint)mcy : (long)cellOf.Count);
            }
            bool cellHas = false;
            for (int c = 0; c < mids.Count; c++)
            {
                var mid = mids[c];
                if (c == 0 || cellOf[c] != cellOf[c - 1])
                    cellHas = false;
                bool lastInCell = c == mids.Count - 1 || cellOf[c + 1] != cellOf[c];
                bool guarantee = atLeastOne && (slots ? lastInCell && !cellHas : groups == 0 && c == mids.Count - 1);  // (a Combat piece: a group in every cell, or at least one in a room off the lattice)
                if (!all && roll.Float() >= (chance ?? DormantGroups.CellChance) && !guarantee)
                    continue;
                cellHas = true;
                var type = pool[roll.Int(pool.Count)];
                for (int k = 0; k < size; k++)
                {
                    V2 spot = DormantGroups.Spot(mid, k, size);
                    var e = SpawnEnemyAt(type, slots ? CellLayouts.Clear(spot, mid, plans) : spot, 0f, 0);
                    e.Dormant = true;
                    e.Facing = (float)(roll.Float() * MathX.Tau);
                }
                groups++;
            }
            if (groups > 0)
                DoLog(groups + " dormant group(s) of " + size + " wait in a new room");
            return groups;
        }

        /// Host: the enemies these boxes' cell layouts set by hand (`CellLayout.Spawns`, turned with the cell), asleep round their spots; returns the
        /// cells that set any (their sleeper spots roll nothing). Counts each spot as a group.
        HashSet<long> PlantSetSpawns(IList<ExpansionRoom> boxes, Dictionary<long, CellLayouts.CellPlan> plans, DetRandom roll, ref int groups)
        {
            var cells = new HashSet<long>();
            foreach (var b in boxes)
                if (CellLayouts.OnLattice(b))
                    foreach (var o in CellLayouts.CellOrigins(b))
                    {
                        CellLayouts.CellOf(o.X + 1, o.Y + 1, out int cx, out int cy);
                        if (!CellLayouts.TryPlan(plans, cx, cy, out var plan))
                            continue;
                        var set = CellLayouts.TurnedOf(plan).Spawns;
                        if (set.Length == 0)
                            continue;
                        EnemyType basic = MysteryPackType();  // (a `Basic` spot: the faction's basic enemy as the room is built)
                        cells.Add(CellLayouts.CellKey(cx, cy));
                        foreach (var s in set)
                        {
                            V2 mid = CellLayouts.ToWorld(o, s.X, s.Y);  // (design frame to the cell)
                            int n = Math.Max(1, s.Count);
                            for (int k = 0; k < n; k++)
                            {
                                var e = SpawnEnemyAt(s.Basic ? basic : s.Type, CellLayouts.Clear(DormantGroups.Spot(mid, k, n), mid, plans), 0f, 0);
                                e.Dormant = true;
                                e.Facing = (float)(roll.Float() * MathX.Tau);
                            }
                            groups++;
                        }
                    }
            return cells;
        }

        /// Host: every dormant enemy in the room at `at` wakes (the room seen, or one of them hit).
        void WakeDormant(V2 at)
        {
            if (!IsHost)
                return;
            int area = CurrentWorld.AreaAt(at);
            foreach (var e in Enemies.Values)
                if (e.Dormant && (area < 0 ? e.Pos.CloserThan(at, 300f) : CurrentWorld.AreaAt(e.Pos) == area))
                    e.Dormant = false;
        }

        /// Host, every frame (from TickRoomFog): a dormant enemy whose room is seen, or that a player looks at from close, wakes; in a
        /// mystery room only once its reveal has played (MysteryRevealing).
        void TickDormant()
        {
            List<V2> wake = null;
            foreach (var e in Enemies.Values)
                if (e.Dormant && (!UnseenAt(e.Pos) || FogSees(e.Pos, RoomFog.WakeReach)) && !MysteryRevealing(e.Pos))  // (a mystery room's wait for its reveal)
                    (wake ?? (wake = new List<V2>())).Add(e.Pos);
            if (wake != null)
                foreach (var p in wake)
                    WakeDormant(p);
        }

        /// Host, as the map resets: the old rooms' sleeping groups go with them.
        void ClearDormant()
        {
            var gone = new List<int>();
            foreach (var e in Enemies.Values)
                if (e.Dormant)
                    gone.Add(e.Id);
            foreach (int id in gone)
                Enemies.Remove(id);
        }
    }
}
