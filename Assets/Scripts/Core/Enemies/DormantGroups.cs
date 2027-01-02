using System;
using System.Collections.Generic;

namespace Arena
{
    /// Dormant groups (Docs/FogOfWar.md, "Dormant groups"): when a piece card or a mystery room is built, the enemies its cells place by
    /// hand (the Cell Editor's ENEMY: `CellLayout.Spawns`) stand asleep at their spots (`Game.PlantSetSpawns`; the rolled groups at sleeper
    /// spots are gone since Dec 4, Docs/CleanSlate.md). They stand still (no moving, shooting, or counting for the wave) in their room
    /// until a player has one in view from close (`RoomFog.WakeReach`; with the room fog on, also once the room is seen: RoomFog.cs) or one of them is hit; then the room's groups wake and fight. A spawn set **asleep** (owner Dec 4,
    /// `SetSpawn.Wake`) ignores being looked at: it wakes, the spawn's group together, when a player comes within its radius (`Enemy.WakeReach`) or one of them is hit (`WakeHit`).
    /// (The core's and boss arenas' sleeper pieces are retired too.)
    public static class DormantGroups
    {
        public const float Spread = 46f;        // a placed spawn's spacing, a tight cluster round its spot

        /// Where the k-th of a placed spawn's n stands: a ring round its spot (one in the middle from 5 up).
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
        /// Host, as a piece card or mystery room is built: the enemies these boxes' cell layouts set by hand (`CellLayout.Spawns`, turned with
        /// the cell), asleep round their spots; their only enemies before the waves. Returns how many spots (each a group).
        internal int PlantSetSpawns(IList<ExpansionRoom> boxes)
        {
            if (!IsHost || !ExpandingOn || boxes.Count == 0 || !Expanded.Exists(Expansion.IsGridCore))
                return 0;
            var plans = CellLayouts.Plans(Expanded);
            var roll = new DetRandom(expandSeed * 31 + boxes[0].X * 7 + boxes[0].Y * 13 + Wave);
            int groups = 0;
            foreach (var b in boxes)
                if (CellLayouts.OnLattice(b))
                    foreach (var o in CellLayouts.CellOrigins(b))
                    {
                        CellLayouts.CellOf(o.X + 1, o.Y + 1, out int cx, out int cy);
                        if (!CellLayouts.TryPlan(plans, cx, cy, out var plan))
                            continue;
                        var set = CellLayouts.TurnedOf(plan).Spawns;
                        foreach (var s in set)  // (a faction spot, `Basic`: the faction's enemy of its role as the room is built)
                        {
                            V2 mid = CellLayouts.ToWorld(o, s.X, s.Y);  // (design frame to the cell)
                            int n = Math.Max(1, s.Count);
                            for (int k = 0; k < n; k++)
                            {
                                if (!SetSpawnPick(s, roll, out var type))
                                    continue;  // (NOTHING: this one is left out)
                                var e = SpawnEnemyAt(type, CellLayouts.Clear(DormantGroups.Spot(mid, k, n), mid, plans), 0f, 0);
                                e.Dormant = true;
                                e.Facing = (float)(roll.Float() * MathX.Tau);
                                if (s.Wake > 0)  // (asleep: only a player within its radius wakes it, TickDormant)
                                {
                                    e.WakeReach = s.Wake * CellLayouts.Scale;
                                    e.WakeGroup = groups + 1 + nextWakeGroup;
                                }
                            }
                            groups++;
                        }
                    }
            nextWakeGroup += groups;
            if (groups > 0)
                DoLog(groups + " placed enemy group(s) wait in a new room");
            return groups;
        }

        /// Host: a dormant enemy is hit: its room's sleepers wake, and if it was set asleep, its own spot's group too.
        void WakeHit(Enemy hit)
        {
            WakeDormant(hit.Pos);
            if (hit.WakeReach > 0f)
                foreach (var e in Enemies.Values)
                    if (e.Dormant && e.WakeReach > 0f && e.WakeGroup == hit.WakeGroup)
                        e.Dormant = false;
        }

        /// Host: a core plan's or boss arena's enemy pieces (`CoreLayouts.Enemy`), asleep round their spots like a cell's ENEMY spots;
        /// an ASLEEP one's radius goes from the frame's units into the world through `at`.
        void PlantPlanEnemies(IEnumerable<int[]> pieces, Func<float, float, V2> at, int salt, string where)
        {
            var roll = new DetRandom(expandSeed * 41 + Wave * 7 + salt);
            int groups = 0;
            foreach (var p in pieces)
            {
                if (!CoreLayouts.EnemyOf(p, out var s))
                    continue;
                var mid = at(s.X, s.Y);
                float reach = s.Wake > 0 ? at(s.X + s.Wake, s.Y).DistanceTo(mid) : 0f;
                int n = Math.Max(1, s.Count);
                groups++;
                for (int k = 0; k < n; k++)
                {
                    if (!SetSpawnPick(s, roll, out var type))
                        continue;  // (NOTHING: this one is left out)
                    var e = SpawnEnemyAt(type, DormantGroups.Spot(mid, k, n), 0f, 0);
                    e.Dormant = true;
                    e.Facing = (float)(roll.Float() * MathX.Tau);
                    if (reach > 0f)
                    {
                        e.WakeReach = reach;
                        e.WakeGroup = nextWakeGroup + groups;
                    }
                }
            }
            nextWakeGroup += groups;
            if (groups > 0)
                DoLog(groups + " placed enemy group(s) in " + where);
        }

        /// Host: what one enemy of a set spawn becomes as its room is built: its kind, the faction's enemy of its role, or of a random role
        /// (RANDOM); false when its NOTHING chance leaves it out. Rolls only for RANDOM or NOTHING, so other spawns roll as before.
        /// A faction spot only holds enemies the run has met (`MetKin`): RANDOM rolls among those, a role still to come is the basic enemy.
        internal bool SetSpawnPick(SetSpawn s, DetRandom roll, out EnemyType type)
        {
            type = s.Type;
            if (s.Nothing > 0 && roll.Int(100) < s.Nothing)
                return false;
            if (!s.Basic)
            {
                if (Defs.Get(s.Type).Retired)  // (a room saved before it was)
                    type = FactionRoleType(FactionRole.Basic);
                return true;
            }
            var met = AllRolesInRooms ? null : MetKin();
            if (s.Random)
            {
                var roles = new List<EnemyType>();
                for (int i = 0; i < FactionRoles.Count; i++)
                {
                    var t = FactionRoleType((FactionRole)i);
                    if (i == 0 || met == null || met.Contains(t))
                        roles.Add(t);
                }
                type = roles[roll.Int(roles.Count)];
                return true;
            }
            type = FactionRoleType(s.Role);
            if (met != null && !met.Contains(type))
                type = FactionRoleType(FactionRole.Basic);
            return true;
        }

        /// A room's faction spots hold any of the faction, met or not: the Cell Editor's TEST (DevTestCells), and modes without a wave ladder.
        bool AllRolesInRooms => devAllRoles || !ModeRules.RunEvents || SurvivalOn;
        bool devAllRoles;

        int nextWakeGroup;  // host: the last placed spawn's group number (Enemy.WakeGroup)

        /// Host: every dormant enemy in the room at `at` wakes (one of them looked at from close or hit); one set asleep (`Enemy.WakeReach`) sleeps on.
        void WakeDormant(V2 at)
        {
            if (!IsHost)
                return;
            int area = CurrentWorld.AreaAt(at);
            foreach (var e in Enemies.Values)
                if (e.Dormant && e.WakeReach <= 0f && (area < 0 ? e.Pos.CloserThan(at, 300f) : CurrentWorld.AreaAt(e.Pos) == area))
                    e.Dormant = false;
        }

        /// Host, every frame (from TickRoomFog): a dormant enemy that a player looks at from close (or, with the room fog on, whose room is seen) wakes its room; one set
        /// asleep wakes (with its spawn's group) only when a player stands within its radius; in a mystery room only once its reveal has
        /// played (MysteryRevealing).
        void TickDormant()
        {
            List<V2> wake = null;
            HashSet<int> groups = null;
            foreach (var e in Enemies.Values)
                if (e.Dormant && e.WakeReach > 0f)
                {
                    if (PlayerWithin(e.Pos, e.WakeReach) && !MysteryRevealing(e.Pos))
                        (groups ?? (groups = new HashSet<int>())).Add(e.WakeGroup);
                }
                else if (e.Dormant && (RoomFog.On && !UnseenAt(e.Pos) || FogSees(e.Pos, RoomFog.WakeReach)) && !MysteryRevealing(e.Pos))  // (a mystery room's wait for its reveal)
                    (wake ?? (wake = new List<V2>())).Add(e.Pos);
            if (wake != null)
                foreach (var p in wake)
                    WakeDormant(p);
            if (groups != null)
                foreach (var e in Enemies.Values)
                    if (e.Dormant && e.WakeReach > 0f && groups.Contains(e.WakeGroup))
                        e.Dormant = false;
        }

        /// Bots: the nearest sleeper that wakes on being looked at (null: none), to go and wake its room when there is nothing to fight. As
        /// far as the walk through its room's nearest door.
        V2? NearestSleeper(V2 from)
        {
            if (!ExpandingOn || !RoomsOn)
                return null;
            var wd = CurrentWorld;
            int mine = wd.AreaAt(from);
            V2? best = null;
            float bd = float.MaxValue;
            foreach (var e in Enemies.Values)
            {
                if (!e.Dormant || e.WakeReach > 0f || e.Hp <= 0f)
                    continue;
                int ai = wd.AreaAt(e.Pos);
                if (ai < 0 || wd.Areas[ai].Sealed)
                    continue;  // (a sealed room can't be walked into)
                float d = float.MaxValue;
                if (ai != mine)
                    foreach (var dr in wd.Doors)
                        if (dr.Joins(ai))
                            d = Math.Min(d, from.DistanceTo(dr.Pos) + dr.Pos.DistanceTo(e.Pos));
                if (d == float.MaxValue)
                    d = from.DistanceTo(e.Pos);
                if (d < bd)
                {
                    bd = d;
                    best = e.Pos;
                }
            }
            return best;
        }

        /// Whether a player who is up stands within `reach` of `at`.
        bool PlayerWithin(V2 at, float reach)
        {
            foreach (var p in Players.Values)
                if (!p.Downed && p.Pos.CloserThan(at, reach))
                    return true;
            return false;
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
