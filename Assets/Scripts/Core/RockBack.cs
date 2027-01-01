using System;

namespace Arena
{
    /// A push or a pull meets somebody too heavy to move (a boss or a Heavy enemy: Heavy, LateGame.cs): they stay where they are and rock back on their heels the way it
    /// went. Only to see and hear: no damage, no stun, not a step.
    ///   - Weapons push through PushFoe and PushFoeFrom (KnockEnemy's and ShoveFrom's twins: Knock.cs), which pick between the slide and this. Those that pull a little every
    ///     tick call RockBack with what they would have moved. So does everything else of yours that pushes: abilities, ultimates, summons, loot, a parry.
    ///   - What still slides a Heavy (or even a boss) some of the way calls both: it rocks as it slides.
    ///   - Walking into what stands in the way (Barrier's bubble, Deployable Cover's plates) rocks them once a touch (NewTouch).
    ///   - Pushes add up till they come to RockMin px (small ones and steady pulls), at most one rock every RockEvery s. A single one of RockLoud px or more is heard.
    /// Host only. FxKind.RockBack: Pos their middle, Pos2 (the way, as an angle, and their id), Radius how hard (0-1). Drawn in Game/RockBackLook.cs, through the flinch (Bodies.cs).
    public partial class Game
    {
        public const float RockMin = 24f, RockFull = 130f;  // px of push: the least that rocks them, and the most that counts
        public const float RockLeast = 0.35f;               // how hard RockMin rocks them, against RockFull
        public const float RockEvery = 0.27f, RockRest = 0.4f;  // s between two; s without a push before small ones stop adding up
        public const float RockLoud = 40f, RockFxTime = 0.5f;
        public const float RockClear = 0.6f;  // s they have to be clear of something that stands there (a Barrier, a plate) before coming up against it rocks them again
        public const float RockHaul = 90f;  // what a hook, a net or a move that would have put them somewhere else counts as

        /// Knock `e` by `delta`, or rock it back if it's too heavy to move.
        void PushFoe(Enemy e, V2 delta)
        {
            if (Heavy(e))
                RockBack(e, delta);
            else
                KnockEnemy(e, delta);
        }

        /// ShoveFrom, or rocked back if it's too heavy to move.
        void PushFoeFrom(Enemy e, V2 from, float dist, V2 fallback) => PushFoe(e, AwayFrom(e.Pos, from, fallback) * dist);

        void PushFoeFrom(Enemy e, V2 from, float dist)
        {
            if (Heavy(e))
                RockFrom(e, from, dist);
            else
                ShoveFrom(e, from, dist);
        }

        /// RockBack, away from `from` (some way or other if that's right under them, as ShoveFrom has it).
        void RockFrom(Enemy e, V2 from, float dist)
        {
            if (Heavy(e))
                RockBack(e, (e.Pos.CloserThan(from, 0.5f) ? RandDir() : (e.Pos - from).Normalized()) * dist);
        }

        /// Host: a push of `push` px (a whole one, or a tick's worth) that can't move `e`. Nothing for the ones that could have been.
        void RockBack(Enemy e, V2 push)
        {
            if (!Heavy(e) || e.Stand != null || e.Hp <= 0f || e.SpawnT > 0f || !e.Def.IsBoss && e.Def.Speed <= 0f || OffTheFloor(e))
                return;
            if (e.T - e.RockPushedAt > RockRest)
                e.RockLoad = V2.Zero;
            e.RockPushedAt = e.T;
            e.RockLoad += push;
            float far = e.RockLoad.Length;
            if (push.Length >= RockLoud)
                e.RockHeard = true;
            if (far < RockMin || e.T - e.RockAt < RockEvery)
                return;
            BroadcastFx(FxKind.RockBack, e.Pos, new V2(e.RockLoad.Angle, e.Id), e.Def.Color, MathX.Lerp(RockLeast, 1f, MathX.Clamp01((far - RockMin) / (RockFull - RockMin))), RockFxTime,
                e.RockHeard ? Sfx.RockBack : Sfx.None);
            e.RockAt = e.T;
            e.RockLoad = V2.Zero;
            e.RockHeard = false;
        }

        /// Host, every tick `e` is up against something that stands there: is this the first of it? `last`: when (e.T) it last was.
        static bool NewTouch(Enemy e, ref float last)
        {
            bool first = e.T - last >= RockClear;
            last = e.T;
            return first;
        }

        /// Up in the air or under the floor: nothing to push against, or to hold on to.
        static bool OffTheFloor(Enemy e) => QueenAirborne(e) || DevourUnder(e) || GutwormUnder(e);
    }

    public partial class Enemy
    {
        public V2 RockLoad;                      // host: pushes it stood up to that haven't rocked it yet (RockBack.cs)
        public float RockPushedAt = -9f, RockAt = -9f;  // ... when (e.T) the last came, and when it last rocked
        public bool RockHeard;                   // ... one of them was big enough to hear
    }
}
