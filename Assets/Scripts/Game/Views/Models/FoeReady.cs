using System.Collections.Generic;
using UnityEngine;

namespace Arena
{
    /// The next fight's enemy models read on another thread, ahead of their first drawing (BmModel.Ready): read when one first came into sight,
    /// a model held up that frame, in the middle of the wave. Which ones: Game.NextFightTypes, as the new-enemy chips show; the boss when it's next.
    public partial class ArenaApp
    {
        const float FoeLook = 1f;  // s between two looks at what comes next (a hunt picked or a boss slot moves it)
        readonly List<EnemyType> foeNext = new List<EnemyType>(), foeFresh = new List<EnemyType>();
        readonly HashSet<EnemyType> foeReady = new HashSet<EnemyType>();
        readonly Queue<string> foeWait = new Queue<string>();
        float foeLookAt = -99f;

        /// The files an enemy also needs, beside the model of its own name: what it throws, a boss's other models, and its moves (BossMoves.cs).
        static readonly Dictionary<EnemyType, string> FoeWith = new Dictionary<EnemyType, string>
        {
            [EnemyType.Rioter] = ThrownFile,  // (its bottle: ShotModels.cs)
            [EnemyType.HiveQueen] = "QueenMoves HiveDrone HiveBomber HiveEgg",
            [EnemyType.ReaperOfDusk] = "ReaperMoves ReaperOfDawn DualReaper",
            [EnemyType.ReaperOfDawn] = "ReaperMoves ReaperOfDusk DualReaper",
            [EnemyType.Warden] = "WardenMoves",
            [EnemyType.Colossus] = "ColossusMoves",
            [EnemyType.Lich] = "LichMoves",
            [EnemyType.StormHerald] = "HeraldMoves",
            [EnemyType.Singularity] = "SingularityMoves",
            [EnemyType.Devourer] = "DevourerMoves",
            [EnemyType.Duelist] = "DuelistMoves",
            [EnemyType.Eclipse] = "EclipseMoves",
        };

        /// Once a frame in the 3D view: starts one model at most, so handing the files over never adds up to a hitch of its own.
        void FoeReady()
        {
            float now = Time.unscaledTime;
            if (now - foeLookAt >= FoeLook || now < foeLookAt)
            {
                foeLookAt = now;
                game.NextFightTypes(foeNext, foeFresh);
                if (game.BossNext)
                    foeNext.Add(game.ApproachBossAt(game.NextTrackWave));
                foreach (var t in foeNext)
                    if (foeReady.Add(t))
                    {
                        foeWait.Enqueue(t.ToString());
                        if (FoeWith.TryGetValue(t, out string more))
                            foreach (string name in more.Split(' '))
                                foeWait.Enqueue(name);
                    }
            }
            if (foeWait.Count == 0)
                return;
            string next = foeWait.Dequeue();
            if (next.EndsWith("Moves"))
                BossClips.Ready(next);
            else
                BmModel.Ready(next);
        }
    }
}
