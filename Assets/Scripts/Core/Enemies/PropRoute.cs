using System;
using System.Collections.Generic;

namespace Arena
{
    /// Enemies path round crates and barrels (host). When one is in a walker's way (`PropAhead`), a breadth-first search
    /// on a small grid of 16 px squares round it (480 px across, walls and the arena's edge counted too) finds the way to
    /// a point PropPlanAhead px along its heading, and it walks at the farthest point of that path it can see straight.
    /// The route is kept while the straight line to that point stays blocked, so a walker backing out of a pocket of
    /// crates doesn't turn straight back in. No way round (boxed in): it keeps on and shoves (`PropDir`).
    /// A slot narrower than two squares (28 px between crates one to a square) rarely holds a square's middle, so a square whose
    /// middle a crate covers but that holds a spot the body fits takes that spot instead (`SnapOpen`, owner Dec 13: enemies stuck at
    /// crates in front of a door).
    public partial class Game
    {
        const float RouteCell = 16f;             // the search grid's square
        const int PropHalfCells = 15;           // squares each side of the walker (31 x 31)
        const int PropGridN = PropHalfCells * 2 + 1;
        const float PropPlanAhead = 220f;       // how far along its heading the walker aims its route
        const float PropRouteHold = 0.4f;       // seconds a route holds before it's planned again
        const int PropPlansPerTick = 12;        // searches a tick may run; the rest turn the old way (PropTurn)

        sealed class PropRouteMem
        {
            public float Until, Planned;
            public V2 Wp, Goal;
            public bool Active;
        }

        readonly Dictionary<int, PropRouteMem> propRoutes = new Dictionary<int, PropRouteMem>();
        readonly List<int> propRouteGone = new List<int>();
        readonly byte[] prState = new byte[PropGridN * PropGridN];  // 0 unknown, 1 open, 2 blocked
        readonly int[] prFrom = new int[PropGridN * PropGridN];     // -1 unseen; else the square it was reached from
        readonly int[] prQueue = new int[PropGridN * PropGridN];
        readonly V2[] prPt = new V2[PropGridN * PropGridN];         // a square's spot: its middle, or the free spot SnapOpen found
        readonly bool[] prSnap = new bool[PropGridN * PropGridN];   // its spot is a snapped one
        readonly V2[] prVia = new V2[PropGridN * PropGridN];        // the bend on the way in from prFrom (a snapped step round a corner)
        readonly bool[] prBend = new bool[PropGridN * PropGridN];
        readonly List<int> prCovered = new List<int>();
        readonly List<Prop> routeNear = new List<Prop>();
        readonly List<V2> prPath = new List<V2>();
        int propPlansLeft = PropPlansPerTick;  // topped up each enemy tick (TickEnemies)
        static readonly int[] PrDx = { 1, -1, 0, 0, 1, 1, -1, -1 }, PrDy = { 0, 0, 1, -1, 1, -1, 1, -1 };

        /// Does the straight line a→b, for something of radius r, run into a crate or barrel (near: the props round it)?
        static bool PropLineBlocked(List<Prop> near, V2 a, V2 b, float r)
        {
            float len = a.DistanceTo(b);
            int steps = Math.Max(1, (int)Math.Ceiling(len / 8f));
            for (int i = 1; i <= steps; i++)
            {
                V2 pt = a + (b - a) * (i / (float)steps);
                foreach (var p in near)
                    if (Pushable(p) && PropCovers(p, pt, r))
                        return true;
            }
            return false;
        }

        bool PropClear(List<Prop> near, LayoutDef layout, V2 a, V2 b, float r)
            => !PropLineBlocked(near, a, b, r) && (layout == null || !SegBlocked(layout, a, b, r));

        /// The way round the crates and barrels for enemy e heading along dir (r: its padded radius). Returns false
        /// when it has no route to give (nothing in the way, or no way round, or no searches left this tick).
        /// reach: how far along dir the walker's own goal is; its route aims no farther.
        bool PropRouteDir(Enemy e, V2 dir, float r, bool blockedAhead, float reach, out V2 outDir)
        {
            outDir = dir;
            PropRouteMem m;
            propRoutes.TryGetValue(e.Id, out m);
            var layout = LayoutOn ? SteerLayout : null;
            V2 goal = e.Pos + dir * Math.Min(PropPlanAhead, reach);
            var near = PropsNear(e.Pos, PropHalfCells * RouteCell + r, routeNear);
            bool following = m != null && m.Active && e.T < m.Until + 2f && m.Goal.DistanceTo(goal) < 90f;
            if (!blockedAhead && !(following && !PropClear(near, layout, e.Pos, goal, r)))
            {
                if (m != null)
                    m.Active = false;
                return false;
            }
            // A route still good: the same goal, its waypoint not reached and still in sight.
            if (following && e.T < m.Until && e.T >= m.Planned && e.Pos.FartherThan(m.Wp, 10f) && PropClear(near, layout, e.Pos, m.Wp, r))
            {
                outDir = (m.Wp - e.Pos).Normalized();
                return true;
            }
            if (propPlansLeft <= 0)
                return false;
            propPlansLeft--;
            V2 wp;
            if (!PlanPropRoute(near, layout, e.Pos, goal, r, out wp))
            {
                if (m != null)
                    m.Active = false;
                return false;
            }
            if (m == null)
            {
                if (propRoutes.Count > 200)
                    PrunePropRoutes();
                propRoutes[e.Id] = m = new PropRouteMem();
            }
            m.Active = true;
            m.Wp = wp;
            m.Goal = goal;
            m.Planned = e.T;
            m.Until = e.T + PropRouteHold;
            outDir = (wp - e.Pos).Normalized();
            return true;
        }

        void PrunePropRoutes()
        {
            propRouteGone.Clear();
            foreach (var k in propRoutes.Keys)
                if (!Enemies.ContainsKey(k))
                    propRouteGone.Add(k);
            foreach (var k in propRouteGone)
                propRoutes.Remove(k);
        }

        /// Breadth-first search (8 ways) on the grid round from, for the way to goal (or, if goal can't be reached,
        /// to the square nearest it). wp: the farthest point of that path in straight sight. False when there's no
        /// square nearer the goal than from to go to.
        bool PlanPropRoute(List<Prop> near, LayoutDef layout, V2 from, V2 goal, float r, out V2 wp)
        {
            wp = from;
            V2 origin = from - new V2(PropHalfCells * RouteCell, PropHalfCells * RouteCell);
            Array.Clear(prState, 0, prState.Length);
            Array.Clear(prSnap, 0, prSnap.Length);
            Array.Clear(prBend, 0, prBend.Length);
            prCovered.Clear();
            for (int i = 0; i < prFrom.Length; i++)
            {
                prFrom[i] = -1;
                prPt[i] = origin + new V2((i % PropGridN + 0.5f) * RouteCell, (i / PropGridN + 0.5f) * RouteCell);
            }
            // The crates and barrels, padded by r, mark their squares blocked.
            foreach (var p in near)
            {
                if (!Pushable(p))
                    continue;
                float hw = HalfW(p) + r, hh = HalfH(p) + r;
                int x0 = Math.Max(0, (int)Math.Ceiling((p.Pos.X - hw - origin.X) / RouteCell - 0.5f));
                int x1 = Math.Min(PropGridN - 1, (int)Math.Floor((p.Pos.X + hw - origin.X) / RouteCell - 0.5f));
                int y0 = Math.Max(0, (int)Math.Ceiling((p.Pos.Y - hh - origin.Y) / RouteCell - 0.5f));
                int y1 = Math.Min(PropGridN - 1, (int)Math.Floor((p.Pos.Y + hh - origin.Y) / RouteCell - 0.5f));
                for (int y = y0; y <= y1; y++)
                    for (int x = x0; x <= x1; x++)
                        if (prState[y * PropGridN + x] != 2 && PropCovers(p, origin + new V2((x + 0.5f) * RouteCell, (y + 0.5f) * RouteCell), r))
                        {
                            prState[y * PropGridN + x] = 2;
                            prCovered.Add(y * PropGridN + x);
                        }
            }
            foreach (int c in prCovered)  // (a slot between crates: the spot in it the body fits)
            {
                V2 pt;
                if (SnapOpen(near, prPt[c], r, out pt))
                {
                    prState[c] = 0;
                    prSnap[c] = true;
                    prPt[c] = pt;
                }
            }
            int start = PropHalfCells * PropGridN + PropHalfCells;
            prState[start] = 1;  // (where it stands is open, even pressed against a crate)
            prFrom[start] = start;
            V2 lo = ArenaMin + new V2(r, r), hi = ArenaMax - new V2(r, r);
            int head = 0, tail = 0, best = start;
            float bestD = from.DistanceTo(goal);
            prQueue[tail++] = start;
            while (head < tail)
            {
                int c = prQueue[head++];
                int cx = c % PropGridN, cy = c / PropGridN;
                V2 cp = prPt[c];
                float d = cp.DistanceTo(goal);
                if (d < bestD - 0.01f)
                {
                    bestD = d;
                    best = c;
                    if (d < RouteCell)
                        break;
                }
                for (int k = 0; k < 8; k++)
                {
                    int nx = cx + PrDx[k], ny = cy + PrDy[k];
                    if (nx < 0 || ny < 0 || nx >= PropGridN || ny >= PropGridN)
                        continue;
                    int n = ny * PropGridN + nx;
                    if (prFrom[n] >= 0 || prState[n] == 2)
                        continue;
                    int sideA = cy * PropGridN + nx, sideB = ny * PropGridN + cx;
                    if (k >= 4 && (prState[sideA] == 2 || prState[sideB] == 2 || prSnap[sideA] || prSnap[sideB]))
                        continue;  // no cutting a crate's corner (a snapped square's middle is in a crate too)
                    bool bend = false;
                    V2 via = cp;
                    if ((prSnap[n] || prSnap[c]) && PropLineBlocked(near, cp, prPt[n], r))
                    {
                        // A snapped spot: only along a line the body fits, or two (across, then along: into a slot's mouth).
                        V2 np0 = prPt[n], v1 = new V2(np0.X, cp.Y), v2 = new V2(cp.X, np0.Y);
                        if (!PropLineBlocked(near, cp, v1, r) && !PropLineBlocked(near, v1, np0, r))
                            via = v1;
                        else if (!PropLineBlocked(near, cp, v2, r) && !PropLineBlocked(near, v2, np0, r))
                            via = v2;
                        else
                            continue;
                        bend = true;
                    }
                    if (prState[n] == 0)
                    {
                        V2 np = prPt[n];
                        bool open = np.X >= lo.X && np.Y >= lo.Y && np.X <= hi.X && np.Y <= hi.Y
                            && (layout == null || !SegBlocked(layout, cp, np, r));
                        prState[n] = (byte)(open ? 1 : 2);
                        if (!open)
                            continue;
                    }
                    prFrom[n] = c;
                    prBend[n] = bend;
                    prVia[n] = via;
                    prQueue[tail++] = n;
                }
            }
            if (best == start || from.DistanceTo(goal) - bestD < 2f * RouteCell && bestD > RouteCell)
                return false;  // (under two squares nearer, short of the goal: a spot inside its own pocket of crates is no way out)
            prPath.Clear();
            for (int c = best; c != start; c = prFrom[c])
            {
                prPath.Add(prPt[c]);
                if (prBend[c])
                    prPath.Add(prVia[c]);
            }
            // prPath runs goal → start: the first point in straight sight is the farthest along.
            for (int i = 0; i < prPath.Count; i++)
                if (PropClear(near, layout, from, prPath[i], r))
                {
                    wp = prPath[i];
                    return true;
                }
            wp = prPath[prPath.Count - 1];
            return true;
        }

        /// A spot in the square round cp (RouteCell across) that no crate or barrel, padded by r, covers: along cp's row or
        /// column, the middle of the free stretch nearest cp (a slot's middle when the slot lies in the square). A slot (cover
        /// both sides) beats a crate's edge, so a square at a slot's mouth leads into it. False if none.
        static bool SnapOpen(List<Prop> near, V2 cp, float r, out V2 pt)
        {
            pt = cp;
            V2 best = cp;
            float bestD = float.MaxValue;
            for (int axis = 0; axis < 2; axis++)
            {
                V2 q;
                bool slot;
                if (FreeAlong(near, cp, r, axis == 0, out q, out slot) && q.DistanceTo(cp) + (slot ? 0f : RouteCell) < bestD)
                {
                    bool clear = true;
                    foreach (var p in near)
                        if (Pushable(p) && PropCovers(p, q, r))
                        {
                            clear = false;
                            break;
                        }
                    if (clear)
                    {
                        best = q;
                        bestD = q.DistanceTo(cp) + (slot ? 0f : RouteCell);
                    }
                }
            }
            pt = best;
            return bestD < float.MaxValue;
        }

        static readonly List<float> snapLo = new List<float>(), snapHi = new List<float>();

        /// Along cp's row (alongX) or column: the free stretch within half a square of cp nearest it, and its middle (or, when it
        /// runs past the square, the point of it nearest cp; slot: cover ends it both ways). The stretch must be at least a px long.
        static bool FreeAlong(List<Prop> near, V2 cp, float r, bool alongX, out V2 q, out bool slot)
        {
            q = cp;
            slot = false;
            float c = alongX ? cp.X : cp.Y, o = alongX ? cp.Y : cp.X, h = RouteCell / 2f;
            snapLo.Clear();
            snapHi.Clear();
            foreach (var p in near)
            {
                if (!Pushable(p))
                    continue;
                float pc = alongX ? p.Pos.X : p.Pos.Y, po = alongX ? p.Pos.Y : p.Pos.X, half;
                if (Round(p))
                {
                    float rr = PropRadius(p) + r, dz = o - po;
                    if (Math.Abs(dz) >= rr)
                        continue;
                    half = (float)Math.Sqrt(rr * rr - dz * dz);
                }
                else
                {
                    if (Math.Abs(o - po) >= (alongX ? HalfH(p) : HalfW(p)) + r)
                        continue;
                    half = (alongX ? HalfW(p) : HalfH(p)) + r;
                }
                if (pc + half > c - h - PropLook && pc - half < c + h + PropLook)  // (and a little round it: is a stretch a slot?)
                {
                    snapLo.Add(pc - half);
                    snapHi.Add(pc + half);
                }
            }
            // The free stretches between the covered ones, inside [c - h, c + h].
            float bestD = float.MaxValue, bestAt = c;
            bool bestSlot = false;
            float from = c - h - PropLook;
            while (from < c + h)
            {
                // Skip past every stretch that covers `from`.
                bool moved = true;
                while (moved)
                {
                    moved = false;
                    for (int i = 0; i < snapLo.Count; i++)
                        if (snapLo[i] <= from && snapHi[i] > from)
                        {
                            from = snapHi[i];
                            moved = true;
                        }
                }
                if (from >= c + h)
                    break;
                bool closedLo = from > c - h - PropLook;  // (a cover ends it this side)
                float to = float.MaxValue;
                for (int i = 0; i < snapLo.Count; i++)
                    if (snapLo[i] > from && snapLo[i] < to)
                        to = snapLo[i];
                // [from, to] is free: its middle if that's in the square, else the point of it in the square nearest the middle.
                float lo = from, hi = to;
                bool closed = closedLo && to < float.MaxValue;
                if (hi > c - h && hi - lo >= 1f)
                {
                    float at = closed ? (lo + hi) / 2f : c;
                    at = Math.Max(Math.Max(lo + 0.5f, c - h), Math.Min(Math.Min(hi - 0.5f, c + h), at));
                    if (at > lo && at < hi && Math.Abs(at - c) < bestD)
                    {
                        bestD = Math.Abs(at - c);
                        bestAt = at;
                        bestSlot = closed;
                    }
                }
                if (to == float.MaxValue)
                    break;
                from = to;
            }
            if (bestD == float.MaxValue)
                return false;
            q = alongX ? new V2(bestAt, cp.Y) : new V2(cp.X, bestAt);
            slot = bestSlot;
            return true;
        }
    }
}
