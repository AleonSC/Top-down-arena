using System;
using System.Collections.Generic;

namespace Arena
{
    /// Enemy spacing (host): walking regular enemies steer to keep a little room round each other, shooters spread round the player they're
    /// after instead of firing from one clump, and a pack splits between players in co-op. Without it a wave piled into one
    /// blob whose shots all left from one spot and read as one attack.
    public partial class Game
    {
        /// Personal space: a regular enemy walking closer than this times their radii added to another steers away from it.
        public const float SpaceMult = 1.8f;
        /// How much personal space bends a walking enemy's own move (its move is at most 1).
        public const float SpacePull = 1.2f;
        /// Shooters after the same player, less than this angle apart round them (radians, 46°), drift apart round the player.
        public const float SpreadArc = 0.8f;
        /// Only shooters this far from their player spread (a far one is still coming in; one up close is in a scrap).
        public const float SpreadMin = 120f, SpreadReach = 750f;
        /// The least push round the player that picks a shooter's strafe side (1 = another shooter on the same line).
        public const float SpreadMinPush = 0.15f;
        /// The smart bot's crowd checks (an Alt that wants enemies bunched) reach this much further, as enemies keep apart.
        public const float BotCrowdPad = 30f;

        /// Picking a player: one that this many enemies near you already go for is half as likely to be picked.
        public const float SplitNear = 320f;

        /// Same squad: it keeps its own shape (a riot line, a ring, Snipers behind their Shielder, ...).
        static bool SameSquad(Enemy a, Enemy b) => a.SquadId != 0 && a.SquadId == b.SquadId;

        static bool Spreads(Enemy e) => !e.Def.Melee && !Heavy(e) && e.TargetId != 0;

        /// Something other than its own walk moved it a moment ago (a pull, a well, a shove): it spaces out once that's over,
        /// so wells and vortexes keep their crowds.
        public const float PulledHold = 0.4f;

        /// Start of the enemy tick: an enemy that moved since the last one was moved by something else.
        void NotePulls(float dt)
        {
            foreach (var e in Enemies.Values)
            {
                e.PulledT = Math.Max(0f, e.PulledT - dt);
                if (e.T > 0f && (e.Pos - e.SpaceAt).LengthSq > 0.25f || e.KnockLeft.LengthSq > 0.01f)
                    e.PulledT = PulledHold;
            }
        }

        /// End of the enemy tick: where each one stands.
        void NoteSpaceAt()
        {
            foreach (var e in Enemies.Values)
                e.SpaceAt = e.Pos;
        }

        /// One pair, after the hard push (d = b - a, l2 its length squared): personal space and the spread, both steering
        /// (Enemy.SpreadV), so pulls, shoves and enemies standing still are left as they are. From the separation
        /// loop in TickEnemies.
        void SpacePair(Enemy a, Enemy b, V2 d, float l2)
        {
            if (a.Def.IsBoss || b.Def.IsBoss || SameSquad(a, b))
                return;
            bool pa = a.PulledT > 0f, pb = b.PulledT > 0f;
            float minD = a.Radius + b.Radius, want = minD * SpaceMult;
            if (l2 < want * want && l2 > 0.000001f)  // (squared first: no square root for the pairs far apart)
            {
                float l = (float)Math.Sqrt(l2);
                V2 away = d / l * (SpacePull * Math.Min(1f, (want - l) / (want - minD)));  // full at touching
                if (!Heavy(a) && !pa && !pb)
                    a.SpaceV -= away;
                if (!Heavy(b) && !pa && !pb)
                    b.SpaceV += away;
            }
            if (pa || pb || a.TargetId != b.TargetId || !Spreads(a) || !Spreads(b))
                return;
            Player p;
            if (!Players.TryGetValue(a.TargetId, out p))
                return;
            V2 ra = a.Pos - p.Pos, rb = b.Pos - p.Pos;
            float la = ra.Length, lb = rb.Length;
            if (la < SpreadMin || lb < SpreadMin || la > SpreadReach || lb > SpreadReach)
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

        /// Personal space turns a walking enemy's own move, at the speed it had (standing still stays still; a squad placing
        /// it keeps its place: MoveEnemy skips this then).
        V2 SpaceMove(Enemy e, V2 v)
        {
            if (e.SpaceV.LengthSq < 0.0001f || v.LengthSq < 0.0001f || e.Ferrying || InGap(e))  // (stepping on or off a floor that moves: straight, Ferries.cs)
                return v;
            float speed = Math.Min(1f, v.Length);
            V2 bent = v + e.SpaceV.LimitLength(1.5f);
            return bent.LengthSq < 0.0001f ? v : bent.Normalized() * speed;  // (it turns the move, never speeds it up)
        }

        /// Between walls on both sides, each within WallRoom, or heading for a narrow gap's corner close by (LayoutRules.cs
        /// WallsBothSides, HeadsIntoGap): no personal space, which turned walkers queueing at a narrow door into its jambs so none
        /// went in (owner Dec 5: Guards and Rioters at a half-square gap).
        const float WallRoom = 24f, GapNear = 80f;
        bool InGap(Enemy e) => WallsBothSides(e.Pos, e.Radius + WallRoom) || HeadsIntoGap(e, GapNear);

        /// Right of way at a narrow gap: of two touching walkers both heading into one, a goes first (1), b does (-1), or neither (0,
        /// no gap: they share the push). The first isn't pushed aside, the other makes room: shoved apart evenly, two at a door's
        /// jambs held each other off its middle line, the only way in, and stood there for good (Dec 25: Guards at a one-square
        /// door). By id, so the order never flips and somebody always gets in.
        int GapFirst(Enemy a, Enemy b)
        {
            if (!HeadsIntoGap(a, GapNear) || !HeadsIntoGap(b, GapNear))
                return 0;
            return a.Id < b.Id ? 1 : -1;
        }

        /// Its strafe is its own: Security Guards, Debris, a Pulsar's sweep and the like keep their side on their own timers.
        bool StrafeFree(Enemy e) => !IsSecurity(e.Type) && !PulsarLocked(e) && !HelioLocked(e) && e.Type != EnemyType.Debris && e.Type != EnemyType.SquallGunner;

        /// A shooter with others close beside it round its player picks its strafe side.
        bool SpreadSteers(Enemy e) => e.SpreadV.LengthSq > SpreadMinPush * SpreadMinPush;

        /// The spread: a shooter strafes the way round its player that leads away from the shooters beside it. Only the side
        /// of its strafe changes, so its speed and its own way of moving stay (an enemy that doesn't strafe is left as it is).
        void SpreadStrafe(Enemy e, V2 dir)
        {
            if (!SpreadSteers(e) || dir.IsZero || !StrafeFree(e))
                return;
            float along = e.SpreadV.Dot(dir.Orthogonal());
            if (Math.Abs(along) > SpreadMinPush)
                e.Strafe = along > 0f ? Math.Abs(e.Strafe) : -Math.Abs(e.Strafe);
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
