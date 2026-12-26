using System;

namespace Arena
{
    /// Pushes slide. A knocked-back enemy travels its push over KnockTime instead of jumping the whole way in one tick
    /// (hard to follow by eye): every push (the Repulsion Cannon, Roar and the shockwave, the Scattergun's point-blank
    /// shove, Knight swings, Bulldoze, the Fuma Shuriken's fan) goes through KnockEnemy, and TickKnock moves
    /// the enemy each tick. Pushes that land together add up. Host only: clients see the slide in the snapshot, and a
    /// FxKind.Knock effect (start and end) draws its dust streak and impact puff on every screen (WorldEffects.cs).
    public partial class Game
    {
        public const float KnockTime = 0.18f;   // how long a push takes to travel
        public const float KnockFxMin = 24f;    // pushes shorter than this slide but show no streak (the Scattergun's shove)
        public const float KnockFxEvery = 0.25f; // at most one streak per enemy this often
        public const float KnockFxDur = 0.45f;
        public const float WallSlamMin = 8f;      // a push must lose at least this many px to the wall to hurt
        public const float WallHeadOn = 0.35f;   // a wall inside the arena stops a push this straight into it (1 head-on, 0 along it)
        public const float WallSlamBase = 6f, WallSlamPerPx = 0.12f, WallSlamMax = 40f;  // slam damage: base + per px of push the wall ate, capped

        /// Knock `e` by `delta` (direction × distance): it slides there over KnockTime.
        void KnockEnemy(Enemy e, V2 delta)
        {
            if (delta.Length < 0.01f)
                return;
            e.KnockLeft += delta;
            e.KnockSpeed = e.KnockLeft.Length / KnockTime;
            if (delta.Length >= KnockFxMin && e.T - e.KnockFxAt >= KnockFxEvery)
            {
                e.KnockFxAt = e.T;
                BroadcastFx(FxKind.Knock, e.Pos, e.Pos + e.KnockLeft, e.Def.Color, e.Radius, KnockFxDur, Sfx.None);
            }
        }

        /// The unit direction from `from` to `at`, or `fallback` when they're on the same spot.
        static V2 AwayFrom(V2 at, V2 from, V2 fallback)
        {
            V2 away = (at - from).Normalized();
            return away.IsZero ? fallback : away;
        }

        /// Knock `e` `dist` px straight away from `from` (towards `fallback` if it's standing on that spot).
        void ShoveFrom(Enemy e, V2 from, float dist, V2 fallback) => KnockEnemy(e, AwayFrom(e.Pos, from, fallback) * dist);

        /// Knock `e` `dist` px straight away from `from` (a random way if it's standing on that spot).
        void ShoveFrom(Enemy e, V2 from, float dist)
        {
            V2 away = (e.Pos - from).Normalized();
            KnockEnemy(e, (away.IsZero ? RandDir() : away) * dist);
        }

        /// A shoved enemy meeting a wall inside the arena is kept out of it; true if that stopped it, as the arena's edge does. One that
        /// only grazes it slides on along it. Bosses go through walls.
        bool KnockWall(Enemy e, V2 move)
        {
            if (!LayoutOn || e.Def.IsBoss)
                return false;
            V2 at = e.Pos;
            e.Pos = PushOutOfSolids(at, e.Radius * 0.8f);  // (the size enemies walk round walls at)
            LowWallKnock(e);  // (LowWalls.cs)
            V2 back = e.Pos - at;
            float len = back.Length;
            return len > 0.01f && -Dot(back, move) > WallHeadOn * len * move.Length;
        }

        /// Each tick, for each enemy: travel some of a push still to go.
        void TickKnock(Enemy e, float dt)
        {
            float len = e.KnockLeft.Length;
            if (len <= 0f)
                return;
            float step = Math.Min(len, e.KnockSpeed * dt);
            V2 move = e.KnockLeft * (step / len);
            V2 want = e.Pos + move;
            e.Pos = ClampToArena(want, e.Radius);
            float lost = (want - e.Pos).Length;
            if (KnockWall(e, move))
                lost = (want - e.Pos).Length;
            if (lost > 0.01f && e.ImpactBy > 0 && len - step + lost >= ImpactArmed)
            {
                LanceWallImpact(e, e.Pos + (want - e.Pos).Normalized() * e.Radius);  // a Lance shove still sliding fast (Lance.cs)
                return;
            }
            if (lost > 0.01f && len - step + lost >= WallSlamMin)
            {
                if (e.KnuckleSlamBy > 0)
                    KnuckleWallSlam(e);  // a Drive Punch sent it: the Arc Knuckles' Wall Slam (ArcKnucklesBrawl.cs)
                e.ImpactBy = 0;
                // Slammed into the arena's edge or a wall inside it: the push that's left is spent as damage, and the slide stops.
                float dmg = Math.Min(WallSlamMax, WallSlamBase + WallSlamPerPx * (len - step + lost));
                e.KnockLeft = V2.Zero;
                e.KnockSpeed = 0f;
                BroadcastFx(FxKind.Spark, e.Pos, e.Pos, e.Def.Color, e.Radius, 0.25f, Sfx.None);
                HurtEnemy(e, dmg, 0);
                return;
            }
            if (len - step < 0.01f)
            {
                e.KnockLeft = V2.Zero;
                e.KnockSpeed = 0f;
                e.ImpactBy = 0;
                e.ImpactLast = -1;
                e.KnuckleSlamBy = 0;
            }
            else
            {
                e.KnockLeft -= move;
                if (e.ImpactBy > 0 && len >= ImpactArmed)
                    LanceBump(e);  // a Lance shove still sliding fast (as this tick began) meets whatever it runs into (Lance.cs)
            }
        }
    }
}
