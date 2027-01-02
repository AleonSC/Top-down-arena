using System;

namespace Arena
{
    /// How long each boss's entrance holds it: it can't act or be hurt, and its escort waits behind it, until its own has played
    /// (the look: Game/BossShow.cs, its "Spawn" clip). A boss's fall is on each screen only; the beam back waits for it (BeamBackDelay).
    public partial class Game
    {
        /// The Twin Reapers come a beat apart: Dawn this long after Dusk.
        public const float TwinBeat = 0.35f;
        /// A fallen twin coming back plays only the end of its entrance.
        public const float TwinReviveSpawn = 0.6f;

        public static float EntranceTime(EnemyType type)
        {
            switch (type)
            {
                case EnemyType.Warden: return WardenIntroTime;
                case EnemyType.HiveQueen: return 3f;
                case EnemyType.ReaperOfDusk: case EnemyType.ReaperOfDawn: return 2.8f;
                case EnemyType.Singularity: return 3f;
                case EnemyType.Colossus: return 3.2f;
                case EnemyType.Duelist: return 3f;
                case EnemyType.Lich: return 3.2f;
                case EnemyType.StormHerald: return 2.8f;
                case EnemyType.Devourer: return 2.9f;
                case EnemyType.Eclipse: return 3.1f;
                default: return Defs.Get(type).IsBoss ? 1.5f : 0.9f;
            }
        }

        /// Host: nothing else comes in while a boss makes its entrance, but the second of the Reapers.
        void HoldEscort(EnemyType type)
        {
            if (Defs.Get(type).IsBoss)
                spawnTimer = type == EnemyType.ReaperOfDusk ? TwinBeat : Math.Max(spawnTimer, EntranceTime(type));
        }
    }
}
