using System.Collections.Generic;

namespace Arena
{
    /// Arriving rooms (owner Dec 3 2026, Docs/GridPieces.md "Arriving rooms"): a shape piece placed in a build break goes up at once,
    /// but its doors onto the rest of the map stay walled shut (a sealed blast door in each, ArrivingRoomLook.cs) until the next wave
    /// starts. Then every arriving room bursts open together and, on a regular wave, its sleeping groups wake and pour out. On a boss
    /// wave the rooms open quietly (their sleepers wait to be found, as before). Service cards (shop, Arms Dealer, Medic) open at once.
    /// Not saved: the run is saved just after the rooms open (Waves.cs), so a save never holds one.
    public static partial class Expansion
    {
        /// From Build: every door between an arriving room and one that isn't is taken out of `doors` (the wall stays whole there) and
        /// returned (World.Arrivals, for the look and the burst); the arriving areas are marked. Doors inside an arriving piece, or
        /// between two arriving pieces, stay.
        static List<RoomDoor> SplitArrivals(IList<ExpansionRoom> rooms, List<RoomDoor> doors, RoomArea[] areas)
        {
            var res = new List<RoomDoor>();
            bool any = false;
            for (int a = 1; a < areas.Length; a++)
                if (rooms[a - 1].Arriving)
                    any = areas[a].Arriving = true;
            if (!any)
                return res;
            for (int i = 0; i < doors.Count; i++)
                if (areas[doors[i].A].Arriving != areas[doors[i].B].Arriving)
                    res.Add(doors[i]);
            doors.RemoveAll(d => areas[d.A].Arriving != areas[d.B].Arriving);
            return res;
        }

        public static bool AnyArriving(IList<ExpansionRoom> rooms)
        {
            foreach (var r in rooms)
                if (r.Arriving)
                    return true;
            return false;
        }
    }

    public sealed partial class World
    {
        /// The sealed doors of the arriving rooms (Expansion.SplitArrivals): walls for now, doors once the wave starts.
        public RoomDoor[] Arrivals = new RoomDoor[0];

        /// The way into the arriving room through sealed door d (from the side that isn't arriving).
        public V2 ArrivalInward(RoomDoor d)
        {
            int into = Areas[d.A].Arriving ? d.A : d.B;
            return (Areas[into].Mid - d.Pos).Dot(d.Across) >= 0f ? d.Across : -d.Across;
        }
    }

    /// One sealed door bursting open as the wave starts (every game, for the look: ArrivingRoomLook.cs).
    public struct ArrivalBurst
    {
        public RoomDoor Door;
        public V2 Out;    // the way out of the room that arrived (its enemies come this way)
        public float At;  // Game.AnimT when it opened
    }

    public partial class Game
    {
        /// The doors the last wave start burst open (every game; the look plays each once). ArrivalOpenings counts the wave starts that opened any.
        public readonly List<ArrivalBurst> ArrivalBursts = new List<ArrivalBurst>();
        public int ArrivalOpenings;

        /// The rooms still sealed (placed this break).
        public bool AnyArriving => Expansion.AnyArriving(Expanded);

        /// Host, as a wave starts (Waves.cs, right after ResolveBuildRound): every arriving room opens. On a regular wave its sleepers
        /// wake and come out fighting; on a boss wave (`quiet`) they keep sleeping.
        void OpenArrivingRooms(bool quiet)
        {
            if (!IsHost || !ExpandingOn || !AnyArriving)
                return;
            var old = ExpansionWorld;
            var opened = new HashSet<int>();  // area indexes (room i is area i + 1)
            for (int i = 0; i < Expanded.Count; i++)
                if (Expanded[i].Arriving)
                {
                    var q = Expanded[i];
                    q.Arriving = false;
                    Expanded[i] = q;
                    opened.Add(i + 1);
                }
            int woke = 0;
            if (!quiet)
                foreach (var e in Enemies.Values)
                    if (e.Dormant && opened.Contains(old.AreaAt(e.Pos)))
                    {
                        e.Dormant = false;
                        woke++;
                    }
            NoteArrivalsOpened(old);
            expWorld = null;  // (no LayoutAge reset: only the sealed doors change)
            DoLog(opened.Count + " arriving room" + (opened.Count == 1 ? "" : "s") + " open" + (quiet ? " (boss wave: sleepers stay asleep)" : ", " + woke + " sleepers wake"));
            BroadcastExpansion();
        }

        /// Every game, as the arriving rooms open: the old world's sealed doors become this wave start's bursts.
        void NoteArrivalsOpened(World old)
        {
            if (old == null || old.Arrivals.Length == 0)
                return;
            ArrivalBursts.Clear();
            foreach (var d in old.Arrivals)
                ArrivalBursts.Add(new ArrivalBurst { Door = d, Out = -old.ArrivalInward(d), At = AnimT });
            ArrivalOpenings++;
        }
    }
}
