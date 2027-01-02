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

        /// The models a boss's fight also needs, beside the one of its own name.
        static readonly Dictionary<EnemyType, string> FoeWith = new Dictionary<EnemyType, string>
        {
            [EnemyType.HiveQueen] = "HiveDrone HiveBomber HiveEgg",
            [EnemyType.ReaperOfDusk] = "ReaperOfDawn DualReaper",
            [EnemyType.ReaperOfDawn] = "ReaperOfDusk DualReaper",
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
            if (foeWait.Count > 0)
                BmModel.Ready(foeWait.Dequeue());
        }
    }
}
