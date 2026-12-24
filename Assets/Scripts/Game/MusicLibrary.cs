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

        // The Music Pack's slots (a boss's or faction's: SoundBank.BossTrackId, FactionTrackId).
        public const string Menu = "menu", Lobby = "lobby", Battle = "battle";

        /// Tracks that start from the top each time they come on (the others pick up where they left off): a boss's clip, and the
        /// music folder's files, which are decoded on demand and let go again when nothing needs them (a few MB each).
        public static bool IsTransient(string id) => id != null && (id.StartsWith("boss:", StringComparison.Ordinal) || id.StartsWith(CustomMusic.IdPrefix, StringComparison.Ordinal));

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

    /// What the music player has chosen: a track that plays everywhere in place of the automatic music (null =
    /// automatic), plus shuffle and repeat. Pure logic; the UI (MusicPlayerUi.cs) and SoundBank do the rest.
    public class Jukebox
    {
        public string Selected;            // a MusicLibrary id, or null for "Automatic: the game picks"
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

        /// The track after number `at` in the list, round to `at` itself: past any file that couldn't be read. Null if there's none.
        static string After(int at)
        {
            int n = MusicLibrary.All.Count;
            for (int i = 1; i <= n; i++)
            {
                string id = MusicLibrary.All[(at + i) % n].Id;
                if (!CustomMusic.IsFailed(id))
                    return id;
            }
            return null;
        }

        /// The track after the current one: random with shuffle (never the same one twice in a row, if there's another), else the
        /// next in the list. Null (back to automatic) with nothing to play.
        public string PickNext()
        {
            int cur = MusicLibrary.IndexOf(Selected);
            if (Shuffle)
            {
                var others = MusicLibrary.All.FindAll(e => e.Id != Selected && !CustomMusic.IsFailed(e.Id));
                if (others.Count > 0)
                    return others[rng.Next(others.Count)].Id;
            }
            return After(cur);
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
            int n = MusicLibrary.All.Count, cur = MusicLibrary.IndexOf(Selected);
            if (n > 0)
                Select(MusicLibrary.All[(cur <= 0 ? n : cur) - 1].Id, false);
        }

        /// The track that will follow this one, loaded ahead of time (null when it repeats or nothing is chosen).
        public string Upcoming => Selected == null || RepeatOne || Shuffle ? null : After(MusicLibrary.IndexOf(Selected));
    }
}
