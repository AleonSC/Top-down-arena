using System;
using System.Collections.Generic;

namespace Arena
{
    /// A crossing on a floor that moves (Ferries.cs): from the steering spot A (a waypoint, on ground) to B, both beside where the floor
    /// comes to rest against the ground.
    public sealed class Ferry
    {
        public MovingFloor Floor;
        public int A, B;     // waypoints of the plan it's in
        public V2 InA, InB;  // on the floor, just in from the pit's edge, when it rests at A and at B
        public float Need;   // a retracting floor: the speed (px/s) it takes to get over while it rests (0: a platform)
        public float Cost;   // the walk it's worth: the way across, the ride and half a wait at `Ferries.WalkSpeed`
    }

    /// Enemies and bots ride moving bridges (owner, Dec 29). A moving floor's DOCKS are where it rests (each pause of its beat) right against
    /// the ground: a steering spot off each, and a `Ferry` between any two. Enemies' routes take them where that's the shorter way (`GoalCosts`).
    /// - A PLATFORM: they wait at the dock, walk on once it's in, go to the side they get off at, and walk off when that side is in. It
    ///   carries them, so nobody falls by riding.
    /// - A RETRACTING floor carries no one: they run over it (`Game.BridgeRun`), only setting off while it rests long enough to make it.
    /// A floor that never comes against the ground has no docks: nobody walks onto it.
    /// Bots ride too (`Game.BotSteer`), at their own speed: a retracting floor they couldn't make isn't on their routes.
    public static class Ferries
    {
        public const float WalkSpeed = 110f;  // px/s: a wait or a ride counts as this much walking
        const int MostBeats = 24;             // poses looked at (a small spin takes more to come round: the rest are skipped)
        const float InBy = 20f;

        sealed class Dock
        {
            public V2 Out, In;
            public int Wp;
            public List<int> Beats = new List<int>();
        }

        /// How many beats until the floor's poses repeat (at most MostBeats).
        static int BeatsOf(ShiftWall m)
        {
            for (int n = 1; n < MostBeats; n++)
                if ((!m.Slides || n % 2 == 0) && (!m.Morphs || n % (m.Stops.Length + 1) == 0) && (!m.Spins || Math.Abs(Math.IEEERemainder(n * (double)m.SpinStep, 360.0)) < 0.01))
                    return n;
            return MostBeats;
        }

        /// The crossings over these pits, their docks added to the steering spots (clear of `solids`).
        public static Ferry[] Build(Solid[] pits, MovingFloor[] floors, Solid[] solids, List<V2> wps)
        {
            var list = new List<Ferry>();
            if (pits.Length == 0 || Array.TrueForAll(floors, Bridges.Is))
                return list.ToArray();
            var left = Bridges.Cut(pits, floors);
            foreach (var f in floors)
            {
                if (Bridges.Is(f) || f.Kind == FloorKind.Crumbling)
                    continue;
                int beats = BeatsOf(f.Motion);
                var docks = new List<Dock>();
                for (int k = 0; k < beats; k++)
                {
                    var pose = f.Motion.At(k, 0f);
                    var q = ShiftingWalls.Corners(pose);
                    foreach (var dir in new[] { new V2(1f, 0f), new V2(-1f, 0f), new V2(0f, 1f), new V2(0f, -1f) })
                    {
                        if (!FindDock(left, solids, q, pose.Mid, dir, out V2 at, out V2 inside))
                            continue;
                        var d = docks.Find(o => o.Out.CloserThan(at, 8f));
                        if (d == null)
                            docks.Add(d = new Dock { Out = at, In = inside, Wp = -1 });
                        d.Beats.Add(k);
                    }
                }
                if (docks.Count < 2)
                    continue;
                foreach (var a in docks)
                    foreach (var b in docks)
                    {
                        if (a == b)
                            continue;
                        int ride = beats;  // (the fewest beats from resting at a to resting at b)
                        foreach (int i in a.Beats)
                            foreach (int j in b.Beats)
                                ride = Math.Min(ride, (j - i + beats) % beats);
                        if (f.Kind == FloorKind.Retracting && ride > 0)
                            continue;  // (it carries no one: only straight over)
                        foreach (var d in new[] { a, b })
                            if (d.Wp < 0)
                            {
                                d.Wp = wps.Count;
                                wps.Add(d.Out);
                            }
                        list.Add(new Ferry { Floor = f, A = a.Wp, B = b.Wp, InA = a.In, InB = b.In, Need = f.Kind == FloorKind.Retracting ? (a.Out.DistanceTo(b.Out) - Layouts.WayPad) / Math.Max(0.01f, f.Motion.Pause - 0.25f) : 0f, Cost = a.Out.DistanceTo(b.Out) + WalkSpeed * f.Motion.Beat * (ride + beats * 0.5f) });
                    }
            }
            return list.ToArray();
        }

        /// Going `dir` from the middle of the resting floor `q`, does the floor reach ground? `at`: the spot `Layouts.WayPad` past the
        /// pit's edge; `inside`: on the floor just short of the edge.
        static bool FindDock(Solid[] pits, Solid[] solids, V2[] q, V2 mid, V2 dir, out V2 at, out V2 inside)
        {
            at = inside = mid;
            if (!Array.Exists(pits, s => Layouts.Inside(s, mid, 0f)))
                return false;
            float edge = 0f;
            int gap = 0;
            for (float s = 0f; s < edge + Layouts.WayPad && s < 2000f; s += 1f)
            {
                V2 p = mid + dir * s;
                if (!Array.Exists(pits, x => Layouts.Inside(x, p, 0f)))
                    continue;
                edge = s + 1f;
                if (!ShiftingWalls.Contains(q, p) && ++gap > 1)
                    return false;  // (void between it and the ground; one step's worth is rounding)
            }
            V2 spot = mid + dir * (edge + Layouts.WayPad);
            if (Array.Exists(pits, x => Layouts.Inside(x, spot, Layouts.TightClear)) || Array.Exists(solids, x => Layouts.Inside(x, spot, Layouts.TightClear)))
                return false;
            at = spot;
            inside = mid + dir * Math.Max(0f, edge - InBy);
            return true;
        }
    }

    public partial class Game
    {
        const float FerryNear = 70f;   // this near a dock its route rides from, it waits for the floor or walks on
        const float FerryWait = 55f;   // it stands and waits this near the dock
        const float RiderIn = 16f;     // a rider waits this far in from the side it gets off at

        /// Is the straight way from a to b ground (or floor) all along, now?
        bool PathClear(V2 a, V2 b)
        {
            int n = Math.Max(1, (int)Math.Ceiling(a.DistanceTo(b) / 4f));
            for (int i = 1; i <= n; i++)
                if (VoidAt(a + (b - a) * (i / (float)n)) >= 0)
                    return false;
            return true;
        }

        /// The floor that moves p stands on over a pit, or null.
        MovingFloor RidingOn(V2 p)
        {
            if (ActiveFloors.Length == 0 || PitAt(p) < 0)
                return null;
            int i = FloorAt(p, 0f);
            return i >= 0 && !Bridges.Is(ActiveFloors[i]) ? ActiveFloors[i] : null;
        }

        static V2 Toward(V2 from, V2 to, float near) => from.CloserThan(to, near) ? V2.Zero : (to - from).Normalized();

        /// Who asks `FerryDir` the way, and what comes of it.
        sealed class FerryWalker
        {
            public int Key;            // its steering memory (SteerDir): an enemy's id, below 0 a bot
            public V2 Pos;
            public float Now, R;
            public float Pace;         // how fast it runs over a retracting floor
            public bool AtDock;        // out: it's by a dock its route rides from, waiting or walking on
            public bool Ferrying, Run; // out: it may step on or off a floor that moves; it runs over it
        }
        readonly FerryWalker ferryWalker = new FerryWalker();  // (one, reused)

        FerryWalker WalkerFor(int key, V2 pos, float now, float r, float pace)
        {
            var e = ferryWalker;
            e.Key = key; e.Pos = pos; e.Now = now; e.R = r; e.Pace = pace;
            e.AtDock = e.Ferrying = e.Run = false;
            return e;
        }

        /// Which way a walking enemy heads for its target.
        V2 EnemyFerryDir(Enemy e, V2 tpos, V2 dir)
        {
            var w = WalkerFor(e.Id, e.Pos, e.T, e.Radius * 0.8f + 3f, BridgeRun);
            V2 way = FerryDir(w, tpos, dir);
            e.Ferrying |= w.Ferrying;  // (kept for the tick: it may ask more than once)
            e.FerryRun |= w.Run;
            return way;
        }

        // --- Bots (owner, Dec 29): the same ways, at their own walking speed (BotBrain.cs BotAnchor, and their walks between waves).
        bool botFerrying, botFerryRun, botAtDock;  // this tick: it may step on or off a floor that moves; it runs over a retracting one; it's by a dock

        /// How fast a bot counts on getting over a retracting floor (its own speed, with a little to spare).
        float BotFerryPace => (Me?.Speed ?? 0f) * 0.85f;

        /// Which way your own bot walks to `goal`: `SteerDir`, and over floors that move. Zero: it waits for one.
        V2 BotSteer(int key, Player me, float now, V2 goal, V2 dir)
        {
            var w = WalkerFor(key, me.Pos, now, me.Def.BodyR + 4f, BotFerryPace);
            V2 way = FerryDir(w, goal, dir);
            botFerrying |= w.Ferrying;
            botFerryRun |= w.Run;
            botAtDock = w.AtDock;
            return way;
        }

        /// The way to `tpos` (`SteerDir`), riding floors that move where the route does.
        V2 FerryDir(FerryWalker e, V2 tpos, V2 dir)
        {
            float r = e.R;
            var d = SteerLayout;
            var ferries = d?.Ferries;
            if (ferries == null || ferries.Length == 0)
                return SteerDir(e.Key, e.Pos, e.Now, r, tpos, dir);
            var on = RidingOn(e.Pos);
            if (on != null)
                return RideDir(e, on, d, tpos, r, dir);
            var under = RidingOn(tpos);
            if (under != null && under.Carries && PathClear(e.Pos, tpos))  // its target rides, and the floor is in: straight on after it
            {
                e.Ferrying = true;
                return dir;
            }
            V2 way = SteerDir(e.Key, e.Pos, e.Now, r, tpos, dir);
            if (!SteerBlocked(d, ClearOfWalls(d, e.Pos, r), ClearOfWalls(d, tpos, r), r) || !steerMem.TryGetValue(e.Key, out var m) || m.Def != d || m.Wp < 0)
                return way;
            var goal = GoalCosts(d, ClearOfWalls(d, tpos, r), r, e.Key < 0);
            foreach (var f in ferries)
            {
                V2 a = d.Waypoints[f.A];
                if (m.Wp != f.A && m.Wp != f.B || goal.Ferry[f.A] != f || e.Pos.FartherThan(a, FerryNear) || Array.IndexOf(ActiveFloors, f.Floor) < 0)
                    continue;
                e.AtDock = true;
                bool docked = PathClear(a, f.InA);
                if (f.Floor.Kind == FloorKind.Retracting)
                {
                    V2 b = d.Waypoints[f.B];
                    var pose = f.Floor.Motion.PoseAt(TrapClock);
                    if (!docked || pose.Moving || !PathClear(e.Pos, f.InA) || !PathClear(f.InA, b)
                        || pose.Wait < (e.Pos.DistanceTo(f.InA) + f.InA.DistanceTo(b) - Layouts.WayPad) / e.Pace + 0.15f)
                        return Toward(e.Pos, a, docked ? 6f : FerryWait);
                    e.Ferrying = e.Run = true;
                    return Toward(e.Pos, f.InA, 1f);
                }
                if (docked && PathClear(e.Pos, f.InA))
                {
                    e.Ferrying = true;
                    return Toward(e.Pos, f.InA, 1f);
                }
                return Toward(e.Pos, a, docked ? 6f : FerryWait);  // (the floor's in but not straight ahead: by the dock's spot)
            }
            return way;
        }

        /// On a floor that moves: off at the dock with the shortest way on to its target, once the floor is in there; till then it waits
        /// by that side.
        V2 RideDir(FerryWalker e, MovingFloor on, LayoutDef d, V2 tpos, float r, V2 dir)
        {
            e.Ferrying = true;
            e.Run = !on.Carries;
            if (PathClear(e.Pos, tpos))
                return dir;
            var goal = GoalCosts(d, ClearOfWalls(d, tpos, r), r, e.Key < 0);
            Ferry best = null;
            float bestCost = float.MaxValue;
            foreach (var f in d.Ferries)
            {
                if (f.Floor != on)
                    continue;
                float c = goal.Cost[f.B] + e.Pos.DistanceTo(d.Waypoints[f.B]);
                if (c < bestCost && (on.Carries || PathClear(e.Pos, f.InB) && PathClear(f.InB, d.Waypoints[f.B])))  // (one that doesn't carry it: off where it can)
                {
                    best = f;
                    bestCost = c;
                }
            }
            if (best == null)
                return on.Carries ? dir : (on.Motion.PoseAt(TrapClock).Mid - e.Pos).Normalized();
            V2 b = d.Waypoints[best.B];
            if (PathClear(e.Pos, b))
                return Toward(e.Pos, b, 1f);
            if (PathClear(e.Pos, best.InB) && PathClear(best.InB, b))  // (in, but not straight ahead)
                return Toward(e.Pos, best.InB, 1f);
            var q = on.Motion.CornersAt(TrapClock);
            V2 mid = ShiftingWalls.Middle(q), side = ShiftingWalls.Contains(q, best.InB) ? best.InB : ShiftingWalls.NearestEdge(q, best.InB);
            return Toward(e.Pos, side + (mid - side).LimitLength(RiderIn), 8f);
        }
    }
}
