using System;
using System.Collections.Generic;

namespace Arena
{
    /// Bridges (owner, Dec 29: enemies couldn't find their way over them): a moving floor (MovingFloors.cs) that stands still and
    /// doesn't crumble is ground to walk on. Enemies and bots cross it: walking and steering see the pits with every bridge's box cut
    /// out (`Game.WalkPits`), and the corner graph has a spot off each end (`Spots`). Floors that move or crumble stay off their
    /// routes (they'd ride off or fall).
    public static class Bridges
    {
        const float Sliver = 1f;  // what's left of a pit thinner than this (each way from its middle) is rounding, not a gap

        /// Is this floor always there, in one place?
        public static bool Is(MovingFloor f) => f.Kind != FloorKind.Crumbling && !f.Motion.Moves;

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

        /// The pits with every bridge cut out of them (the pits themselves when there's none).
        public static Solid[] Cut(Solid[] pits, MovingFloor[] floors)
        {
            if (pits.Length == 0 || !Array.Exists(floors, Is))
                return pits;
            var left = new List<Solid>(pits);
            foreach (var f in floors)
                if (Is(f))
                    foreach (var b in BoxesOf(f))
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
        Solid[] walkPits = noPits, walkPitsOf;
        MovingFloor[] walkFloorsOf;

        /// The pits as walking and steering see them: with the bridges over them cut out (kept until the pits or floors in play change).
        public Solid[] WalkPits
        {
            get
            {
                var pits = ActivePits;
                var floors = ActiveFloors;
                if (pits != walkPitsOf || floors != walkFloorsOf)
                {
                    walkPits = Bridges.Cut(pits, floors);
                    walkPitsOf = pits;
                    walkFloorsOf = floors;
                }
                return walkPits;
            }
        }

        /// The part of a pit no bridge covers holding p (grown by pad), or -1.
        int WalkPitAt(V2 p, float pad = 0f)
        {
            var pits = WalkPits;
            for (int i = 0; i < pits.Length; i++)
                if (Layouts.Inside(pits[i], p, pad))
                    return i;
            return -1;
        }
    }
}
