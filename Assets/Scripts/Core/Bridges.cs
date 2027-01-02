using System;
using System.Collections.Generic;

namespace Arena
{
    /// Bridges (owner, Dec 29: enemies couldn't find their way over them): a moving floor (MovingFloors.cs) that stands still is ground
    /// to walk on, a CRUMBLING one too. Enemies and bots cross it: steering sees the pits with every bridge's box cut out
    /// (`Game.RoutePits`), and the corner graph has a spot off each end (`Spots`). Nobody walks onto a crumbling one while it shakes or is
    /// gone (`Game.WalkPits`): they wait at its edge for it to come back. Enemies
    /// run over it (`Game.BridgeRun`), so they make it; one slowed or held up is on it when it goes, and falls. Floors that move
    /// they ride (Ferries.cs).
    public static class Bridges
    {
        const float Sliver = 1f;  // what's left of a pit thinner than this (each way from its middle) is rounding, not a gap

        /// Does this floor stay in one place?
        public static bool Is(MovingFloor f) => !f.Motion.Moves;

        /// The boxes a bridge's shape holds, one the full way across each way (a RECT: its box; an OCTAGON: a cross; a DIAMOND
        /// reaches the pit's sides in a point: none).
        static IEnumerable<Solid> BoxesOf(MovingFloor f)
        {
            var p = f.Motion.PoseAt(0f);
            float hw = p.Form.HW, hh = p.Form.HH, cut = p.Form.Ch;
            if (hh - cut > Sliver)
                yield return new Solid { Pos = p.Mid, HW = hw, HH = hh - cut };
            if (cut > 0f && hw - cut > Sliver)
                yield return new Solid { Pos = p.Mid, HW = hw - cut, HH = hh };
        }

        /// The pits with every bridge cut out of them (the pits themselves when there's none), but those `isOut` says are out (by index).
        public static Solid[] Cut(Solid[] pits, MovingFloor[] floors, Predicate<int> isOut = null)
        {
            if (pits.Length == 0 || !Array.Exists(floors, Is))
                return pits;
            var left = new List<Solid>(pits);
            for (int i = 0; i < floors.Length; i++)
                if (Is(floors[i]) && (isOut == null || !isOut(i)))
                    foreach (var b in BoxesOf(floors[i]))
                    {
                        var next = new List<Solid>();
                        foreach (var s in left)
                            CutOne(s, b, next);
                        left = next;
                    }
            return left.ToArray();
        }

        /// Pit s less box b: up to four boxes round it.
        static void CutOne(Solid s, Solid b, List<Solid> to)
        {
            float x0 = s.Pos.X - s.HW, x1 = s.Pos.X + s.HW, y0 = s.Pos.Y - s.HH, y1 = s.Pos.Y + s.HH;
            float bx0 = Math.Max(x0, b.Pos.X - b.HW), bx1 = Math.Min(x1, b.Pos.X + b.HW), by0 = Math.Max(y0, b.Pos.Y - b.HH), by1 = Math.Min(y1, b.Pos.Y + b.HH);
            if (s.Round || bx1 <= bx0 || by1 <= by0)  // (round pits are retired)
            {
                to.Add(s);
                return;
            }
            AddBox(to, x0, y0, bx0, y1);
            AddBox(to, bx1, y0, x1, y1);
            AddBox(to, bx0, y0, bx1, by0);
            AddBox(to, bx0, by1, bx1, y1);
        }

        static void AddBox(List<Solid> to, float x0, float y0, float x1, float y1)
        {
            if (x1 - x0 > 2f * Sliver && y1 - y0 > 2f * Sliver)
                to.Add(World.Box(x0, y0, x1, y1));
        }

        /// Steering spots off each bridge's ends: on its middle line, `Layouts.WayPad` out from the pit, where that is ground.
        public static List<V2> Spots(Solid[] pits, MovingFloor[] floors)
        {
            var spots = new List<V2>();
            if (pits.Length == 0 || !Array.Exists(floors, Is))
                return spots;
            var left = Cut(pits, floors);
            foreach (var f in floors)
            {
                if (!Is(f))
                    continue;
                V2 mid = f.Motion.Mid;
                foreach (var dir in new[] { new V2(1f, 0f), new V2(-1f, 0f), new V2(0f, 1f), new V2(0f, -1f) })
                {
                    float far = -1f;  // (how far the pits run this way from its middle)
                    foreach (var s in pits)
                        if (Layouts.Inside(s, mid, 0f))
                            far = Math.Max(far, (s.Pos - mid).Dot(dir) + (dir.X != 0f ? s.HW : s.HH));
                    V2 end = mid + dir * (far + Layouts.WayPad);
                    if (far >= 0f && !Array.Exists(left, s => Layouts.Inside(s, end, Layouts.TightClear) || Game.SolidBlocks(s, mid, end, Layouts.TightClear)))
                        spots.Add(end);
                }
            }
            return spots;
        }
    }

    public partial class Game
    {
        Solid[] routePits = noPits, walkPits = noPits, standPits = noPits, bridgePitsOf;
        MovingFloor[] bridgeFloorsOf;
        float bridgeClock = -1f;
        int bridgeCrumbles = -1;
        long bridgeOut = -1;  // which crumbling bridges shake or are gone, folded to a number

        /// Cuts the bridges out again when the pits or floors in play change, or a crumbling one starts to shake, goes or comes back.
        void SyncBridges()
        {
            var pits = ActivePits;
            var floors = ActiveFloors;
            bool same = pits == bridgePitsOf && floors == bridgeFloorsOf;
            if (same && bridgeClock == TrapClock && bridgeCrumbles == crumbleAt.Count)
                return;
            bridgeClock = TrapClock;
            bridgeCrumbles = crumbleAt.Count;
            long state = 0;
            if (crumbleAt.Count > 0)
                for (int i = 0; i < floors.Length; i++)
                    if (floors[i].Kind == FloorKind.Crumbling)
                        state = state * 31 + (FloorGone(i) ? 2 : FloorShaking(i) ? 1 : 0);
            if (!same)
                routePits = Bridges.Cut(pits, floors);
            else if (state == bridgeOut)
                return;
            bridgePitsOf = pits;
            bridgeFloorsOf = floors;
            bridgeOut = state;
            CutBridges(pits, floors, state);
        }

        /// Apart from SyncBridges: what its lambdas hold would be made anew at each call of that.
        void CutBridges(Solid[] pits, MovingFloor[] floors, long state)
        {
            walkPits = state == 0 ? routePits : Bridges.Cut(pits, floors, i => floors[i].Kind == FloorKind.Crumbling && CrumbleT(i) >= 0f);
            standPits = state == 0 ? routePits : Bridges.Cut(pits, floors, i => floors[i].Kind == FloorKind.Crumbling && FloorGone(i));
        }

        /// The pits as steering sees them: every bridge cut out, a crumbled one too (it comes back; the route stays).
        public Solid[] RoutePits { get { SyncBridges(); return routePits; } }

        /// The pits as a body on the ground walks round them: the bridges cut out, less those shaking or gone.
        public Solid[] WalkPits { get { SyncBridges(); return walkPits; } }

        /// The pits as a body on a bridge sees them: a shaking bridge is still ground, so it can run on off it.
        Solid[] StandPits { get { SyncBridges(); return standPits; } }

        /// An enemy on a crumbling bridge runs at least this fast (px/s, before slows): a 144 px pit in 0.6 s, inside `CrumbleShake`.
        public const float BridgeRun = 240f;

        /// Is p over a pit on a crumbling bridge that's still there?
        bool OnCrumbling(V2 p)
        {
            if (ActiveFloors.Length == 0 || PitAt(p) < 0)
                return false;
            int i = FloorAt(p, 0f);  // (FloorAt(p) is a room's theme)
            return i >= 0 && ActiveFloors[i].Kind == FloorKind.Crumbling && Bridges.Is(ActiveFloors[i]);
        }

        static bool InPits(Solid[] pits, V2 p, float pad)
        {
            foreach (var s in pits)
                if (Layouts.Inside(s, p, pad))
                    return true;
            return false;
        }

        /// The holes a step from p keeps out of (null: p rides a floor that moves, and keeps to it: `VoidAt`).
        Solid[] HolesFrom(V2 p)
        {
            var walk = WalkPits;
            if (ActiveFloors.Length == 0 || !InPits(walk, p, 0f))
                return walk;
            if (!InPits(StandPits, p, 0f))
                return StandPits;
            return FloorAt(p, 0f) >= 0 ? null : walk;
        }
    }
}
