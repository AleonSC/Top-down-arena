using System;
using System.Collections.Generic;

namespace Arena
{
    public partial class Enemy
    {
        public float FlankT;      // host: > 0 while flank-sprinting: time left
        public float FlankCd;     // host: until it may think about a flank again
        public float FlankBest;   // host: its nearest yet to the next spot on the flank route, and the time it last got nearer
        public float FlankGain;
        public List<V2> FlankPath; // host: the flank route's spots still to reach (the last is the spot behind its player)
    }

    /// The flank sprint (owner Dec 2, Rioters only for now): a Rioter on its way in that sees the pack bunched up in front
    /// of its player (a crowd near them, few of it touching them: a corridor's mouth, a doorway) looks for a way round the
    /// crowd to the player's far side and sprints it. The route is a walk over the wall corners (LayoutRules.cs) that keeps
    /// clear of the crowd; with none (a dead end, a crate sealing the far side) it doesn't go. At most `FlankMax` at a time
    /// go for one player. Host only; a ring and a puff of dust mark the start (no snapshot change).
    public partial class Game
    {
        public const float FlankCrowdR = 150f;   // enemies this close to the player count as the crowd round them
        public const int FlankCrowdMin = 6;      // this many in the crowd...
        public const int FlankTouchMax = 4;      // ...with at most this many touching the player: bunched up, not surrounding
        public const int FlankMax = 3;           // flankers at once per player
        public const float FlankSpeed = 1.6f;    // its run while flanking
        public const float FlankBehind = 70f;    // the spot it runs for: this far past the player, away from the crowd
        public const float FlankMaxWalk = 1800f; // a longer way round isn't worth it
        public const float FlankTime = 8f, FlankCool = 6f, FlankStall = 1.5f;

        static bool CanFlank(Enemy e) => e.Type == EnemyType.Rioter;

        /// The run multiplier while flanking.
        static float FlankSpeedMult(Enemy e) => e.FlankT > 0f ? FlankSpeed : 1f;

        /// Where e heads this tick: the next spot of its flank route while flanking, else tpos. Starts a flank when it's worth it.
        V2 FlankTarget(Enemy e, Player target, V2 tpos, float dt)
        {
            if (!IsHost || !CanFlank(e) || target == null)
                return tpos;
            e.FlankCd -= dt;
            if (e.FlankT > 0f)
            {
                e.FlankT -= dt;
                if (tpos.X != target.Pos.X || tpos.Y != target.Pos.Y || e.FlankPath == null || e.FlankPath.Count == 0 || e.FlankT <= 0f)
                    return EndFlank(e, tpos);  // drawn off (a decoy, a clone), or out of time
                V2 next = e.FlankPath[0];
                float to = e.Pos.DistanceTo(next);
                if (to < 22f || e.FlankPath.Count > 1 && !SteerBlocked(SteerLayout, e.Pos, e.FlankPath[1], e.Radius * 0.8f + 3f))
                {
                    e.FlankPath.RemoveAt(0);  // reached it, or the one after is in sight already
                    if (e.FlankPath.Count == 0)
                        return EndFlank(e, tpos);  // round: now straight at them from the far side
                    e.FlankBest = e.Pos.DistanceTo(e.FlankPath[0]);
                    e.FlankGain = e.FlankT;
                    return e.FlankPath[0];
                }
                if (to < e.FlankBest - 8f)
                {
                    e.FlankBest = to;
                    e.FlankGain = e.FlankT;
                }
                else if (e.FlankGain - e.FlankT > FlankStall)
                    return EndFlank(e, tpos);  // stuck (pushed about, blocked): give up
                return next;
            }
            if (e.FlankCd > 0f || !Battle || e.SpawnT > 0f || !LayoutOn)
                return tpos;
            e.FlankCd = 0.4f + (e.Id % 5) * 0.05f;  // (a look about twice a second, staggered)
            var path = PlanFlank(e, target);
            if (path == null)
                return tpos;
            e.FlankPath = path;
            e.FlankT = FlankTime;
            e.FlankBest = e.Pos.DistanceTo(path[0]);
            e.FlankGain = FlankTime;
            BroadcastFx(FxKind.Ring, e.Pos, e.Def.Color, 26f, 0.35f, Sfx.None);
            return path[0];
        }

        V2 EndFlank(Enemy e, V2 tpos)
        {
            e.FlankT = 0f;
            e.FlankPath = null;
            e.FlankCd = FlankCool;
            return tpos;
        }

        /// A flank for e round the crowd at its player, or null (no crowd worth it, not behind it, no way round).
        List<V2> PlanFlank(Enemy e, Player target)
        {
            var d = SteerLayout;
            if (d == null || d.Waypoints.Length == 0)
                return null;
            V2 p = target.Pos;
            float dist = e.Pos.DistanceTo(p);
            if (dist < FlankCrowdR || dist > FlankMaxWalk * 0.5f)
                return null;
            // The crowd: how many, how many touching, its middle and size; and the flankers already out for this player.
            int crowd = 0, touching = 0, flankers = 0;
            V2 sum = V2.Zero;
            foreach (var o in Enemies.Values)
            {
                if (o == e || o.Def.IsBoss)
                    continue;
                if (o.FlankT > 0f && o.TargetId == target.Id)
                    flankers++;
                if (o.Pos.FartherThan(p, FlankCrowdR))
                    continue;
                crowd++;
                sum += o.Pos;
                if (o.Pos.CloserThan(p, o.Radius + target.Def.HitR + 8f))
                    touching++;
            }
            if (crowd < FlankCrowdMin || touching > FlankTouchMax || flankers >= FlankMax)
                return null;
            V2 c = sum / crowd;
            float spread = 0f;
            foreach (var o in Enemies.Values)
                if (o != e && !o.Def.IsBoss && o.Pos.CloserThan(p, FlankCrowdR))
                    spread += o.Pos.DistanceTo(c);
            float cr = Math.Max(60f, Math.Min(130f, spread / crowd + 20f));  // the crowd's reach round its middle
            // Behind the crowd: it lies on e's way to the player.
            if ((c - e.Pos).Normalized().Dot((p - e.Pos).Normalized()) < 0.6f || e.Pos.DistanceTo(c) > dist)
                return null;
            // The spot past the player, away from the crowd, in the open and in the player's sight.
            float r = e.Radius * 0.8f + 3f;
            V2 away = (p - c).LengthSq > 1f ? (p - c).Normalized() : (p - e.Pos).Normalized();
            V2? spot = null;
            foreach (float turn in new[] { 0f, 0.6f, -0.6f })
                foreach (float far in new[] { FlankBehind, FlankBehind * 0.7f })
                {
                    if (spot != null)
                        break;
                    V2 f = ClearOfWalls(d, p + away.Rotated(turn) * far, r);
                    if ((f - p).Dot(away) > FlankBehind * 0.4f && !f.CloserThan(c, cr) && f.CloserThan(p, FlankBehind * 1.5f) && !SteerBlocked(d, p, f, r))
                        spot = f;
                }
            if (spot == null)
                return null;
            return FlankRoute(d, e.Pos, spot.Value, c, cr, r);
        }

        /// The shortest walk over the wall corners from `from` to `to` that keeps out of the crowd (middle c, reach cr), or
        /// null. Its spots in order, `to` last.
        List<V2> FlankRoute(LayoutDef d, V2 from, V2 to, V2 c, float cr, float r)
        {
            var w = d.Waypoints;
            int n = w.Length;
            var graph = GraphFor(d, false);
            SealCuts(graph, w);  // (links through crates that seal a gap: CrateSeals.cs)
            float startClear = Math.Min(cr, from.DistanceTo(c) - 10f);  // its first leg may start close to the crowd, but not go nearer
            if (!SteerBlocked(d, from, to, r) && SegDistTo(from, to, c) >= startClear)
                return from.DistanceTo(to) < FlankMaxWalk ? new List<V2> { to } : null;
            var cost = new float[n];
            var next = new int[n];
            var done = new bool[n];
            var heap = new List<KeyValuePair<float, int>>();
            for (int j = 0; j < n; j++)
            {
                next[j] = -1;
                bool ok = !w[j].CloserThan(c, cr) && !SteerBlocked(d, w[j], to, r) && SegDistTo(w[j], to, c) >= cr;
                cost[j] = ok ? w[j].DistanceTo(to) : float.MaxValue;
                if (ok)
                    HeapPush(heap, cost[j], j);
            }
            while (heap.Count > 0)
            {
                var top = HeapPop(heap);
                int k = top.Value;
                if (done[k])
                    continue;
                done[k] = true;
                var into = graph.In[k];
                for (int j = 0; j < into.Length; j++)
                {
                    if (graph.InCut != null && graph.InCut[k][j])
                        continue;
                    int i = into[j];
                    if (w[i].CloserThan(c, cr) || SegDistTo(w[i], w[k], c) < cr)
                        continue;
                    float cc = top.Key + graph.InW[k][j];
                    if (cc < cost[i])
                    {
                        cost[i] = cc;
                        next[i] = k;
                        HeapPush(heap, cc, i);
                    }
                }
            }
            int best = -1;
            float bestCost = FlankMaxWalk;
            for (int i = 0; i < n; i++)
            {
                if (cost[i] == float.MaxValue)
                    continue;
                float total = from.DistanceTo(w[i]) + cost[i];
                if (total < bestCost && !SteerBlocked(d, from, w[i], r) && SegDistTo(from, w[i], c) >= startClear)
                {
                    best = i;
                    bestCost = total;
                }
            }
            if (best < 0)
                return null;
            var path = new List<V2>();
            for (int i = best; i >= 0 && path.Count <= n; i = next[i])
                path.Add(w[i]);
            path.Add(to);
            return path;
        }

        /// How close the segment a-b comes to p.
        static float SegDistTo(V2 a, V2 b, V2 p)
        {
            V2 ab = b - a;
            float l2 = ab.LengthSq;
            float t = l2 < 0.0001f ? 0f : Math.Max(0f, Math.Min(1f, (p - a).Dot(ab) / l2));
            return p.DistanceTo(a + ab * t);
        }
    }
}
