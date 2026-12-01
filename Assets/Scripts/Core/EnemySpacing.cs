using System;
using System.Collections.Generic;

namespace Arena
{
    /// Enemy spacing (host): regular enemies keep a little room round each other, shooters spread round the player they're
    /// after instead of firing from one clump, and a pack splits between players in co-op. Without it a wave piled into one
    /// blob whose shots all left from one spot and read as one attack.
    public partial class Game
    {
        /// Personal space: two regular enemies closer than this times their radii added are eased apart (a soft push).
        public const float SpaceMult = 1.8f;
        /// How fast the soft push closes the gap (a share of the shortfall a second).
        public const float SpaceRate = 4f;
        /// Shooters after the same player, less than this angle apart round them (radians, 46°), drift apart round the player.
        public const float SpreadArc = 0.8f;
        /// Only shooters this near their player spread (a far one is still coming in).
        public const float SpreadReach = 750f;
        /// How much the spread bends a shooter's own move (its move is at most 1, so over 1 the spread leads while it lasts).
        public const float SpreadPull = 1.5f;
        /// Picking a player: one that this many enemies near you already go for is half as likely to be picked.
        public const float SplitNear = 320f;

        /// Same squad: it keeps its own shape (a riot line, a ring, Snipers behind their Shielder, ...).
        static bool SameSquad(Enemy a, Enemy b) => a.SquadId != 0 && a.SquadId == b.SquadId;

        /// Stunned, frozen or flung: it isn't walking, so it doesn't step aside (a Reap's yank keeps them touching you).
        static bool NotWalking(Enemy e) => e.StunT > 0f || e.FrozenT > 0f || e.KnockLeft.LengthSq > 0.01f;

        static bool Spreads(Enemy e) => !e.Def.Melee && !Heavy(e) && e.TargetId != 0;

        /// One pair, after the hard push (d = b - a, l2 its length squared): the soft push and the spread. From the separation
        /// loop in TickEnemies.
        void SpacePair(Enemy a, Enemy b, V2 d, float l2, float dt)
        {
            if (a.Def.IsBoss || b.Def.IsBoss || SameSquad(a, b))
                return;
            float want = (a.Radius + b.Radius) * SpaceMult;
            if (l2 < want * want && l2 > 0.000001f)  // (squared first: no square root for the pairs far apart)
            {
                float l = (float)Math.Sqrt(l2);
                bool ha = Heavy(a) || NotWalking(a), hb = Heavy(b) || NotWalking(b);
                float wa = ha ? 0f : (hb ? 1f : 0.5f);
                float wb = hb ? 0f : (ha ? 1f : 0.5f);
                V2 push = d / l * ((want - l) * Math.Min(1f, SpaceRate * dt));
                a.Pos -= push * wa;
                b.Pos += push * wb;
            }
            if (a.TargetId != b.TargetId || !Spreads(a) || !Spreads(b))
                return;
            Player p;
            if (!Players.TryGetValue(a.TargetId, out p))
                return;
            V2 ra = a.Pos - p.Pos, rb = b.Pos - p.Pos;
            float la = ra.Length, lb = rb.Length;
            if (la < 1f || lb < 1f || la > SpreadReach || lb > SpreadReach)
                return;
            float gap = MathX.WrapPi(rb.Angle - ra.Angle);  // b's turn from a, round the player
            if (Math.Abs(gap) >= SpreadArc)
                return;
            float w = 1f - Math.Abs(gap) / SpreadArc;
            float side = gap > 0f || gap == 0f && a.Id < b.Id ? 1f : -1f;  // a turns away from b, b away from a
            V2 ta = new V2(-ra.Y, ra.X) / la, tb = new V2(-rb.Y, rb.X) / lb;  // the way round (anticlockwise)
            a.SpreadV -= ta * (side * w);
            b.SpreadV += tb * (side * w);
        }

        /// The spread bends a moving shooter's own move round its player (standing still stays still; a squad placing it
        /// keeps its place: MoveEnemy skips this then).
        V2 SpreadMove(Enemy e, V2 v)
        {
            if (e.SpreadV.LengthSq < 0.0001f || v.LengthSq < 0.0001f)
                return v;
            return v + e.SpreadV.LimitLength(1f) * SpreadPull;
        }

        /// A pack splits between players (a squad keeps to one): a player that k enemies near e already go for is 1/(1+k) as likely.
        int SplitPick(Enemy e, List<int> ids)
        {
            if (e == null || ids.Count < 2)
                return ids[rng.Next(ids.Count)];
            if (e.SquadId != 0)
                foreach (var o in Enemies.Values)
                    if (o != e && o.SquadId == e.SquadId && ids.Contains(o.TargetId))
                        return o.TargetId;  // a squad sticks together: it goes for its mates' player
            double total = 0;
            var w = splitWeights;
            w.Clear();
            foreach (int id in ids)
            {
                int k = 0;
                foreach (var o in Enemies.Values)
                    if (o != e && o.TargetId == id && (o.Pos - e.Pos).LengthSq < SplitNear * SplitNear)
                        k++;
                double x = 1.0 / (1 + k);
                w.Add(x);
                total += x;
            }
            double r = rng.NextDouble() * total;
            for (int i = 0; i < ids.Count; i++)
                if ((r -= w[i]) < 0)
                    return ids[i];
            return ids[ids.Count - 1];
        }

        readonly List<double> splitWeights = new List<double>();
    }
}
