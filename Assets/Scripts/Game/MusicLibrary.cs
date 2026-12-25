using System;
using System.Collections.Generic;

namespace Arena
{
    /// Every track the music player can play. All of them are yours (the game has no music of its own): the Music Pack's clips
    /// and Assets/Resources/Music (SetProject, from MusicPlayerUi.cs), then the music folder's files (SetCustom). Plain C# (no
    /// Unity), so SimTest covers it.
    public static class MusicLibrary
    {
        public class Entry
        {
            public string Id, Title, Mood, Blurb;
            public float Gain;
            public Func<float[]> Render;   // a file's samples, decoded on a background thread (null for a Unity clip)
            public string Path;       // a track from the music folder: the file
            public object Clip;       // an AudioClip assigned in Unity (MusicPack.cs, Assets/Resources/Music)
            public bool NeedsUnity;    // mp3 / ogg: Unity decodes it (MusicPlayerUi.cs)
        }

        // The music's slots, filled by the Music Pack or a clip's name (MusicNames). A boss's or faction's: SoundBank.BossTrackId, FactionTrackId.
        public const string Menu = "menu", Lobby = "lobby", Battle = "battle", BossPrefix = "boss:", FactionPrefix = "faction:";

        /// Tracks that start from the top each time they come on (the others pick up where they left off): a boss's clip, and the
        /// music folder's files, which are decoded on demand and let go again when nothing needs them (a few MB each).
        public static bool IsTransient(string id) => id != null && (id.StartsWith(BossPrefix, StringComparison.Ordinal) || id.StartsWith(CustomMusic.IdPrefix, StringComparison.Ordinal));

        /// The list the music player shows, in order (empty until you add music).
        public static readonly List<Entry> All = new List<Entry>();

        /// Swap in the tracks found in the music folder (after the Unity project's).
        public static void SetCustom(List<Entry> entries)
        {
            All.RemoveAll(e => e.Id.StartsWith(CustomMusic.IdPrefix));
            All.AddRange(entries);
        }

        public const string ClipPrefix = "clip:";

        /// Swap in the clips found in the Unity project (the Music Pack's slots and Tracks, and Assets/Resources/Music).
        public static void SetProject(List<Entry> entries)
        {
            All.RemoveAll(e => e.Clip != null);
            int at = All.FindIndex(e => e.Id.StartsWith(CustomMusic.IdPrefix));
            All.InsertRange(at < 0 ? All.Count : at, entries);   // (before any tracks from the music folder)
        }

        public static Entry Find(string id)
        {
            foreach (var e in All)
                if (e.Id == id)
                    return e;
            return null;
        }

        public static int IndexOf(string id)
        {
            for (int i = 0; i < All.Count; i++)
                if (All[i].Id == id)
                    return i;
            return -1;
        }
    }

    /// The boss (or faction mini-boss) a Music Pack slot is for. The Music Pack asset stores the number, so each keeps its own for good
    /// and a new boss takes the next one (EnemyType's numbers move whenever an enemy is added, which left slots on the wrong enemy).
    public enum MusicBoss
    {
        None = 0,  // not picked yet (what Unity gives a slot added to the list)
        Warden = 1001, HiveQueen = 1002, TwinReapers = 1003, Singularity = 1004, Colossus = 1005, Duelist = 1006, Lich = 1007,
        StormHerald = 1008, Devourer = 1009, Eclipse = 1010, RiotCaptain = 1011,
    }

    public static class MusicBosses
    {
        /// The enemy whose music it is (ReaperOfDusk stands for both Twin Reapers). False for None.
        public static bool TryEnemy(MusicBoss boss, out EnemyType enemy)
        {
            enemy = EnemyType.ReaperOfDusk;
            return boss == MusicBoss.TwinReapers || boss != MusicBoss.None && Enum.IsDefined(typeof(MusicBoss), boss) && Enum.TryParse(boss.ToString(), out enemy);
        }

        // Slots saved before MusicBoss hold EnemyType's number of the day: every numbering there was, newest first. (History: never add to it.)
        static readonly Dictionary<int, MusicBoss>[] old =
        {
            Numbering(119, 49, 77, 76, 99, 14, 23, 56, 112, 20, 26, 79),   // Dec 5, 2026
            Numbering(118, 49, 77, 76, 98, 14, 23, 56, 111, 20, 26, 79),   // Nov 30
            Numbering(117, 49, 77, 76, 97, 14, 23, 56, 110, 20, 26, 79),   // Nov 26 (name order)
            Numbering(3, 7, 8, 9, 10, 11, 12, 14, 16, 17, 18, 83),         // Nov 18
            Numbering(4, 11, 12, 13, 14, 19, 20, 22, 24, 25, 26, 107),     // Nov 4
        };

        static Dictionary<int, MusicBoss> Numbering(int warden, int queen, int dusk, int dawn, int singularity, int colossus, int duelist, int lich, int herald, int devourer, int eclipse, int captain) =>
            new Dictionary<int, MusicBoss>
            {
                { warden, MusicBoss.Warden }, { queen, MusicBoss.HiveQueen }, { dusk, MusicBoss.TwinReapers }, { dawn, MusicBoss.TwinReapers },
                { singularity, MusicBoss.Singularity }, { colossus, MusicBoss.Colossus }, { duelist, MusicBoss.Duelist }, { lich, MusicBoss.Lich },
                { herald, MusicBoss.StormHerald }, { devourer, MusicBoss.Devourer }, { eclipse, MusicBoss.Eclipse }, { captain, MusicBoss.RiotCaptain },
            };

        static bool IsOld(MusicBoss b) => b > MusicBoss.None && b < MusicBoss.Warden;

        /// Turns a slot list's old numbers into bosses, in place. The same number meant different bosses over time (14 was the Singularity,
        /// the Lich, then the Colossus), so the list is read in the numbering that makes the most of its slots bosses (the newest, on a
        /// tie), and a slot that isn't one there in the newest where it is. One that never was a boss becomes None.
        public static void FixOldNumbers(List<MusicBoss> slots)
        {
            Dictionary<int, MusicBoss> best = null;
            int most = 0;
            foreach (var numbering in old)
            {
                int fits = slots.FindAll(b => IsOld(b) && numbering.ContainsKey((int)b)).Count;
                if (fits > most)
                {
                    most = fits;
                    best = numbering;
                }
            }
            for (int i = 0; i < slots.Count; i++)
            {
                if (!IsOld(slots[i]))
                    continue;
                int number = (int)slots[i];
                var from = best != null && best.ContainsKey(number) ? best : Array.Find(old, n => n.ContainsKey(number));
                slots[i] = from == null ? MusicBoss.None : from[number];
            }
        }
    }

    /// Clips in Assets/Resources/Music that fill a slot by their name alone: "Menu", "Lobby", "Battle", "Boss" (every boss without its
    /// own), a boss ("Warden", "Hive Queen") or its faction's waves ("Warden Waves"). No Music Pack, so no links to break.
    public static class MusicNames
    {
        public const string AnyBoss = MusicLibrary.BossPrefix + "any";

        /// The slot a clip of this name fills, or null (a loose track). Case, spaces, dashes, a leading "The" and a last word
        /// "music", "theme", "track" or "song" don't matter.
        public static string SlotOf(string name)
        {
            string n = "";
            foreach (char c in name ?? "")
                if (char.IsLetterOrDigit(c))
                    n += char.ToLowerInvariant(c);
            foreach (var end in new[] { "music", "theme", "track", "song" })
                if (n.Length > end.Length && n.EndsWith(end, StringComparison.Ordinal))
                {
                    n = n.Substring(0, n.Length - end.Length);
                    break;
                }
            if (n.StartsWith("the", StringComparison.Ordinal))
                n = n.Substring(3);
            switch (n)
            {
                case "menu": case "mainmenu": return MusicLibrary.Menu;
                case "lobby": return MusicLibrary.Lobby;
                case "battle": case "wavebattle": case "waves": case "gameplay": return MusicLibrary.Battle;
                case "boss": case "bosses": case "bossfight": case "bossbattle": return AnyBoss;
            }
            bool waves = n.EndsWith("waves", StringComparison.Ordinal);
            if (waves)
                n = n.Substring(0, n.Length - 5);
            foreach (MusicBoss b in Enum.GetValues(typeof(MusicBoss)))
                if (n == b.ToString().ToLowerInvariant() && MusicBosses.TryEnemy(b, out var enemy))
                    return (waves ? MusicLibrary.FactionPrefix : MusicLibrary.BossPrefix) + enemy;
            return null;
        }
    }

    /// What the music player has chosen: a track that plays everywhere in place of the automatic music (null =
    /// automatic), plus shuffle and repeat. On automatic it can also take your loose tracks in turn (Auto). Pure logic; the UI (MusicPlayerUi.cs) and SoundBank do the rest.
    public class Jukebox
    {
        public string Selected;            // a MusicLibrary id, or null for "Automatic: the game picks"
        public string Auto;                // on Automatic, the loose track that's on (StartAuto); null when the slots' clips play
        public string Current => Selected ?? Auto;
        public bool Shuffle;
        public bool RepeatOne;             // false: go on to the next track when one ends
        public bool BossThemes = true;     // a boss with a clip of its own in the Music Pack still plays it

        readonly List<string> history = new List<string>();
        readonly Random rng;

        public Jukebox(int seed = 5) { rng = new Random(seed); }

        public void Select(string id, bool remember = true)
        {
            if (remember && Selected != null && Selected != id)
                history.Add(Selected);
            if (history.Count > 32)
                history.RemoveAt(0);
            Selected = MusicLibrary.IndexOf(id) >= 0 ? id : null;
        }

        /// Automatic with no clip for the menus and waves (from the Music Pack or by name): your loose tracks (Assets/Resources/Music,
        /// the pack's Tracks and the music folder) play in turn, so music you only dropped in a folder is heard. Call every frame of it.
        public void StartAuto()
        {
            if (MusicLibrary.All.Count == 0)
                Auto = null;
            else if (Auto == null || MusicLibrary.IndexOf(Auto) < 0 || CustomMusic.IsFailed(Auto))
                NextAuto();
        }

        /// Automatic's next loose track (null with none to play).
        public void NextAuto() => Auto = PickNext(true);

        static bool IsLoose(string id) => id.StartsWith(MusicLibrary.ClipPrefix, StringComparison.Ordinal) || id.StartsWith(CustomMusic.IdPrefix, StringComparison.Ordinal);

        /// Whether a track can come up next: not a file that couldn't be read, and only a loose track when automatic picks it.
        static bool CanPlay(string id, bool auto) => !CustomMusic.IsFailed(id) && (!auto || IsLoose(id));

        /// The track after number `at` in the list, round to `at` itself: past any that can't play. Null if there's none.
        static string After(int at, bool auto)
        {
            int n = MusicLibrary.All.Count;
            for (int i = 1; i <= n; i++)
            {
                string id = MusicLibrary.All[(at + i) % n].Id;
                if (CanPlay(id, auto))
                    return id;
            }
            return null;
        }

        /// The track after the current one: random with shuffle (never the same one twice in a row, if there's another), else the
        /// next in the list. Null (back to automatic) with nothing to play.
        public string PickNext(bool auto = false)
        {
            int cur = MusicLibrary.IndexOf(Current);
            if (Shuffle)
            {
                var others = MusicLibrary.All.FindAll(e => e.Id != Current && CanPlay(e.Id, auto));
                if (others.Count > 0)
                    return others[rng.Next(others.Count)].Id;
            }
            return After(cur, auto);
        }

        public void Next() => Select(PickNext());

        public void Previous()
        {
            if (history.Count > 0)
            {
                string id = history[history.Count - 1];
                history.RemoveAt(history.Count - 1);
                Select(id, false);
                return;
            }
            int n = MusicLibrary.All.Count, cur = MusicLibrary.IndexOf(Current);
            if (n > 0)
                Select(MusicLibrary.All[(cur <= 0 ? n : cur) - 1].Id, false);
        }

        /// The track that will follow this one, loaded ahead of time (null when it repeats or nothing is on).
        public string Upcoming => Current == null || RepeatOne || Shuffle ? null : After(MusicLibrary.IndexOf(Current), Selected == null);
    }
}
