using System;

namespace Arena
{
    /// A boss's fight: the turn clocks every boss state shares (Enemy.Boss holds it). Each phase (Stage) has a list of
    /// turns that repeats; NextTurn moves to the next one. Each boss replicates its own fields (its Sync method).
    public abstract class BossFight
    {
        public float TurnT, TransT;  // seconds into the turn; the phase change's clock (> 0: changing phase)

        // Host only, but for a boss whose moves are animated (SyncBeat).
        public int Step = -1;        // the turn's place in its stage's list (-1: the phase hasn't started)
        public float TurnLen;        // how long the turn lasts
        public float ShotIn, ShotEvery;  // seconds to its next volley, and between one and the next (0: this turn hasn't any), whatever its fire rate: what its animated moves are timed by (WardenBeat, QueenBeat, SingBeat, ColBeat, DuelBeat, LichBeat, HeraldBeat, DevourBeat, EclipseBeat; BossMoves.cs; the Twin Reapers have one each: ReaperBeat)

        // Host only.
        public int Fired;            // the turn's attacks done so far
        public float ActT;           // until its next attack (the Storm Herald's and the Devourer's go to clients too: SyncHerald, SyncDevour)

        /// The snapshot's part for a boss whose moves are animated: where it is in its round, and the countdown to its next volley.
        public void SyncBeat(NetSync s)
        {
            s.SByte(ref Step);
            s.Float(ref TurnLen);
            s.Float(ref ShotIn);
            s.Float(ref ShotEvery);
        }

        /// A client's countdown between snapshots, round to the next volley after each.
        public void CountDown(float dt) => CountDown(ref ShotIn, ShotEvery, dt);

        public static void CountDown(ref float left, float every, float dt)
        {
            left -= dt;
            if (left < 0f)
                left = every > 0f ? every - (-left % every) : 0f;
        }
    }

    /// A boss's fight with its own phases and turns (enums; one list of turns and of their lengths per phase).
    public abstract class BossFight<TStage, TTurn> : BossFight where TStage : struct where TTurn : struct
    {
        public TStage Stage, TransTo;
        public TTurn Turn;

        /// The phase's next turn (round to its first after the last): sets Step, Turn and TurnLen and restarts TurnT.
        public void NextTurn(Game g, TTurn[][] turns, float[][] times)
        {
            int stage = Convert.ToInt32(Stage);
            var list = turns[stage];
            Step = (Step + 1) % list.Length;
            Turn = list[Step];
            TurnLen = g.BossTurnLen(Convert.ToByte(Turn), times[stage][Step]);  // (the tier's rest pace: BossRules.cs)
            TurnT = 0f;
        }

        /// The turn before (-1) or after (+1) this one in its phase's round.
        public TTurn Beside(TTurn[][] turns, int by)
        {
            var list = turns[Convert.ToInt32(Stage)];
            return list[((Step + by) % list.Length + list.Length) % list.Length];
        }
    }

    public partial class Game
    {
        /// An enemy's boss state, made the first time it's asked for.
        static T BossOf<T>(Enemy e) where T : BossFight, new() => e.Boss as T ?? (T)(e.Boss = new T());
    }
}
