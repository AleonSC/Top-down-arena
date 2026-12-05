using System.Collections.Generic;

namespace Arena
{
    /// F1 PATHS (DevDock.cs TOGGLES): each walking enemy's steering drawn over the arena (Game/DevPathsLook.cs). The host's
    /// SteerDir (LayoutRules.cs) notes what it chose for each enemy while it's on: straight at the goal, a corner and the
    /// route on from it, or no way round (it walks straight at a wall: the frozen case). Host only (a client steers nothing).
    public partial class Game
    {
        public enum DevPathMode : byte { Straight, Corner, Blocked }

        struct DevPathNote
        {
            public DevPathMode Mode;
            public V2 Goal;
            public int Wp;
            public float R, T;
            public LayoutDef Def;
        }

        bool devPaths;
        readonly Dictionary<int, DevPathNote> devPathNotes = new Dictionary<int, DevPathNote>();

        /// The toggle (local: only the host's own game has the notes).
        public bool DevPaths
        {
            get => devPaths;
            set
            {
                devPaths = value;
                devPathNotes.Clear();
            }
        }

        /// SteerDir's choice for an enemy (key = its id; bots' negative keys aren't noted).
        void NoteSteer(int key, float now, LayoutDef d, V2 goal, float r, DevPathMode mode, int wp = -1)
        {
            if (!devPaths || key < 0)
                return;
            if (devPathNotes.Count > 600)
                devPathNotes.Clear();  // (dead enemies' notes)
            devPathNotes[key] = new DevPathNote { Mode = mode, Goal = goal, Wp = wp, R = r, T = now, Def = d };
        }

        /// The route an enemy is steering along, from its body to its goal (through the corners it will take), and how it was chosen.
        /// False when nothing was noted lately (not walking round walls: a boss, a still enemy, PATHS off, or a client).
        public bool DevPathOf(Enemy e, List<V2> pts, out DevPathMode mode)
        {
            pts.Clear();
            mode = DevPathMode.Straight;
            DevPathNote n;
            if (!devPaths || !devPathNotes.TryGetValue(e.Id, out n) || e.T - n.T > 0.25f)
                return false;
            mode = n.Mode;
            pts.Add(e.Pos);
            if (n.Mode == DevPathMode.Corner && n.Def != null && n.Wp >= 0 && n.Wp < n.Def.Waypoints.Length)
            {
                var w = n.Def.Waypoints;
                pts.Add(w[n.Wp]);
                if (n.Def == SteerLayout)  // (the corner graph of the plan steering uses now: no rebuild for an old one)
                {
                    var next = GoalCosts(n.Def, n.Goal, n.R, false).Next;
                    for (int i = n.Wp, k = 0; k < 64 && next[i] >= 0; k++)
                    {
                        i = next[i];
                        pts.Add(w[i]);
                    }
                }
            }
            pts.Add(n.Goal);
            return true;
        }
    }
}
