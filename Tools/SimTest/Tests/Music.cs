using System.Linq;
using System;
using System.IO;
using System.Collections.Generic;
using System.Threading;
using Arena;

// The music player's list and jukebox, and your own tracks.
static partial class Program
{
    // The jukebox steps sensibly through your tracks, past files that couldn't be read, and rests on automatic with none.
    static void JukeboxTest()
    {
        var j = new Jukebox { BossThemes = false };
        j.Next();
        j.Previous();
        j.Shuffle = true;
        j.Next();
        Check(MusicLibrary.All.Count == 0 && j.Selected == null && j.PickNext() == null && j.Upcoming == null, "jukebox: the game has no music of its own, and an empty list stays on automatic");

        var mine = new List<MusicLibrary.Entry>();
        foreach (var id in new[] { "menu", "clip:a", "clip:b", "boss:Lich" })
            mine.Add(new MusicLibrary.Entry { Id = id, Title = id, Mood = "Custom", Gain = 0.6f, Clip = new object() });
        MusicLibrary.SetProject(mine);
        try
        {
            j = new Jukebox();
            j.Select("menu");
            j.Next();
            string second = j.Selected;
            j.Next();
            j.Previous();
            bool order = second == "clip:a" && j.Selected == second && j.Upcoming == "clip:b";
            j.Select("boss:Lich");
            j.Next();
            order &= j.Selected == "menu";  // wraps round
            j.Shuffle = true;
            bool shuffled = true;
            for (int i = 0; i < 40; i++)
            {
                string before = j.Selected;
                j.Next();
                shuffled &= j.Selected != before && MusicLibrary.IndexOf(j.Selected) >= 0;
            }
            j.Select("no-such-track");
            Check(order && shuffled && j.Selected == null, "jukebox: next / previous / wrap, shuffle never repeats a track, bad ids fall back to automatic");

            j.Shuffle = false;
            j.Select("menu");
            CustomMusic.MarkFailed("clip:a");
            bool skips = j.Upcoming == "clip:b" && j.PickNext() == "clip:b";
            foreach (var e in mine)
                CustomMusic.MarkFailed(e.Id);
            bool none = j.PickNext() == null && j.Upcoming == null;
            j.Shuffle = true;
            Check(skips && none && j.PickNext() == null, "jukebox: files that couldn't be read are passed over, and it gives up when none can be");
            Check(MusicLibrary.IsTransient("boss:Lich") && !MusicLibrary.IsTransient("menu"), "jukebox: a boss's track starts from the top each time, the menu's picks up where it left off");
        }
        finally
        {
            CustomMusic.ClearFailed();
            MusicLibrary.SetProject(new List<MusicLibrary.Entry>());
        }
    }

    // On automatic with nothing in the Music Pack's menu and wave slots, your loose tracks take turns (nothing chosen).
    static void AutoTracksTest()
    {
        var mine = new List<MusicLibrary.Entry>();
        foreach (var id in new[] { "clip:a", "boss:Lich", "clip:b" })
            mine.Add(new MusicLibrary.Entry { Id = id, Title = id, Mood = "Custom", Gain = 0.6f, Clip = new object() });
        try
        {
            var j = new Jukebox();
            j.StartAuto();
            bool empty = j.Current == null;
            MusicLibrary.SetProject(mine);
            MusicLibrary.SetCustom(CustomMusic.Entries(new List<string> { "/x/zed.wav" }));
            j.StartAuto();
            bool turns = j.Current == "clip:a" && j.Upcoming == "clip:b";
            j.StartAuto();
            turns &= j.Current == "clip:a";  // (called every frame: it stays on)
            j.NextAuto();
            turns &= j.Current == "clip:b" && j.Upcoming == "file:zed.wav";  // past the boss's own clip
            j.NextAuto();
            j.NextAuto();
            Check(empty && turns && j.Current == "clip:a" && j.Selected == null, "automatic: your loose tracks play in turn, never a boss's clip, and nothing is chosen");

            CustomMusic.MarkFailed("clip:a");
            j.StartAuto();
            bool skips = j.Current == "clip:b";
            MusicLibrary.SetCustom(new List<MusicLibrary.Entry>());
            MusicLibrary.SetProject(new List<MusicLibrary.Entry> { mine[1] });
            j.StartAuto();
            Check(skips && j.Current == null && j.PickNext() == "boss:Lich", "automatic: a file that can't be read or is gone is passed over, silence with no loose track; Next still reaches every track");
        }
        finally
        {
            CustomMusic.ClearFailed();
            MusicLibrary.SetCustom(new List<MusicLibrary.Entry>());
            MusicLibrary.SetProject(new List<MusicLibrary.Entry>());
        }
    }

    // The Music Pack's boss slots: every boss has a number of its own, and slots saved with EnemyType's old numbers find their boss again.
    static void MusicBossTest()
    {
        var known = new HashSet<EnemyType>();
        bool named = !MusicBosses.TryEnemy(MusicBoss.None, out _) && !MusicBosses.TryEnemy((MusicBoss)50, out _);
        foreach (MusicBoss b in Enum.GetValues(typeof(MusicBoss)))
            if (b != MusicBoss.None)
                named &= MusicBosses.TryEnemy(b, out var enemy) && known.Add(enemy) && (int)b > 1000;
        string missing = "";
        foreach (EnemyType t in Enum.GetValues(typeof(EnemyType)))
            if ((Defs.Get(t).IsBoss || FactionMinis.Is(t)) && !Defs.BossParts.Contains(t) && !known.Contains(t))  // (BossParts: the Twin Reapers' one slot)
                missing += " " + t;
        Check(named && missing == "", "music pack: every boss and mini-boss has a MusicBoss of its own" + (missing == "" ? "" : " (missing:" + missing + ")"));

        var all = new[] { MusicBoss.Warden, MusicBoss.HiveQueen, MusicBoss.TwinReapers, MusicBoss.Singularity, MusicBoss.Colossus, MusicBoss.Duelist,
            MusicBoss.Lich, MusicBoss.StormHerald, MusicBoss.Devourer, MusicBoss.Eclipse, MusicBoss.RiotCaptain };
        bool every = true;
        foreach (var numbers in new[]
        {
            new[] { 119, 49, 77, 99, 14, 23, 56, 112, 20, 26, 79 }, new[] { 118, 49, 77, 98, 14, 23, 56, 111, 20, 26, 79 }, new[] { 117, 49, 77, 97, 14, 23, 56, 110, 20, 26, 79 },
            new[] { 3, 7, 8, 10, 11, 12, 14, 16, 17, 18, 83 }, new[] { 4, 11, 12, 14, 19, 20, 22, 24, 25, 26, 107 },
        })
            every &= Fixed(numbers).SequenceEqual(all);
        Check(every, "music pack: a full set of boss slots saved in any of the five old numberings comes back on the right bosses");
        Check(Fixed(3, 14).SequenceEqual(new[] { MusicBoss.Warden, MusicBoss.Lich }) && Fixed(4, 14).SequenceEqual(new[] { MusicBoss.Warden, MusicBoss.Singularity })
            && Fixed(119, 14).SequenceEqual(new[] { MusicBoss.Warden, MusicBoss.Colossus }), "music pack: a number that meant different bosses is read by the slots beside it");
        Check(Fixed(0, 50, (int)MusicBoss.Lich, 117).SequenceEqual(new[] { MusicBoss.None, MusicBoss.None, MusicBoss.Lich, MusicBoss.Warden }),
            "music pack: slots already picked stay, and one that was never a boss is left unpicked");
    }

    // Clips in Assets/Resources/Music fill the slot they're named after, with no Music Pack.
    static void MusicNamesTest()
    {
        string wrong = "";
        foreach (var p in new[]
        {
            new[] { "Menu", "menu" }, new[] { "main_menu", "menu" }, new[] { "Main Menu Theme", "menu" }, new[] { "LOBBY", "lobby" }, new[] { "lobby-music", "lobby" },
            new[] { "Battle", "battle" }, new[] { "gameplay", "battle" }, new[] { "Waves", "battle" }, new[] { "Boss", MusicNames.AnyBoss }, new[] { "Boss Fight", MusicNames.AnyBoss },
            new[] { "The Warden", "boss:Warden" }, new[] { "hive queen", "boss:HiveQueen" }, new[] { "Twin Reapers", "boss:ReaperOfDusk" }, new[] { "Riot Captain", "boss:RiotCaptain" },
            new[] { "Storm Herald theme", "boss:StormHerald" }, new[] { "Warden Waves", "faction:Warden" }, new[] { "lich_waves", "faction:Lich" },
            new[] { "my song", null }, new[] { "Menu 2", null }, new[] { "None", null }, new[] { "music", null }, new[] { "The", null }, new[] { "", null }, new string[] { null, null },
        })
            if (MusicNames.SlotOf(p[0]) != p[1])
                wrong += " " + p[0] + "=" + MusicNames.SlotOf(p[0]);
        foreach (var boss in Defs.Bosses)
            if (MusicNames.SlotOf(Defs.ListName(boss)) != MusicLibrary.BossPrefix + boss)
                wrong += " " + Defs.ListName(boss);
        Check(wrong == "", "music by name: Menu, Lobby, Battle, Boss, every boss's in-game name and its waves fill their slot, anything else is a loose track" + (wrong == "" ? "" : " (wrong:" + wrong + ")"));
    }

    static List<MusicBoss> Fixed(params int[] numbers)
    {
        var slots = numbers.Select(n => (MusicBoss)n).ToList();
        MusicBosses.FixOldNumbers(slots);
        return slots;
    }

    static byte[] MakeWav(int format, int bits, int channels, int rate, double seconds, double hz)
    {
        int frames = (int)(rate * seconds), bytes = bits / 8;
        var ms = new MemoryStream();
        var w = new BinaryWriter(ms);
        w.Write(new[] { 'R', 'I', 'F', 'F' }); w.Write(36 + frames * channels * bytes); w.Write(new[] { 'W', 'A', 'V', 'E' });
        w.Write(new[] { 'f', 'm', 't', ' ' }); w.Write(16); w.Write((short)format); w.Write((short)channels); w.Write(rate);
        w.Write(rate * channels * bytes); w.Write((short)(channels * bytes)); w.Write((short)bits);
        w.Write(new[] { 'd', 'a', 't', 'a' }); w.Write(frames * channels * bytes);
        for (int f = 0; f < frames; f++)
            for (int c = 0; c < channels; c++)
            {
                double v = 0.5 * Math.Sin(2 * Math.PI * hz * f / rate);
                if (bits == 8) w.Write((byte)(128 + v * 127));
                else if (bits == 16) w.Write((short)(v * 32767));
                else if (bits == 24) { int x = (int)(v * 8388607); w.Write((byte)x); w.Write((byte)(x >> 8)); w.Write((byte)(x >> 16)); }
                else if (format == 3) w.Write((float)v);
                else w.Write((int)(v * 2147483647));
            }
        return ms.ToArray();
    }

    // Your own tracks: WAV decoding (every common format, any rate), the music folder scan, and the library/jukebox picking them up.
    static void CustomMusicTest()
    {
        bool ok = true;
        foreach (var spec in new[] { new[] { 1, 8, 1, 44100 }, new[] { 1, 16, 2, 22050 }, new[] { 1, 24, 2, 48000 }, new[] { 1, 32, 1, 44100 }, new[] { 3, 32, 2, 96000 } })
        {
            var s = CustomMusic.DecodeWav(MakeWav(spec[0], spec[1], spec[2], spec[3], 2.0, 440));
            float peak = 0f;
            if (s != null)
                foreach (var v in s) peak = Math.Max(peak, Math.Abs(v));
            bool good = s != null && Math.Abs(s.Length - 2 * CustomMusic.Rate) <= 2 && Math.Abs(peak - 0.8f) < 0.02f && Math.Abs(s[0]) < 0.05f && Math.Abs(s[s.Length - 1]) < 0.05f;
            if (!good) Console.WriteLine("  bad wav: format " + spec[0] + " bits " + spec[1] + " ch " + spec[2] + " rate " + spec[3] + (s == null ? " (null)" : " len " + s.Length + " peak " + peak));
            ok &= good;
        }
        Check(ok, "custom music: 8 / 16 / 24 / 32-bit and float WAVs, mono or stereo, any rate, become mono at the game's rate, peak 0.8, quiet ends");
        Check(CustomMusic.DecodeWav(new byte[100]) == null && CustomMusic.DecodeWav(null) == null && CustomMusic.DecodeWav(MakeWav(2, 16, 1, 44100, 1.0, 440)) == null,
            "custom music: a file that isn't a plain WAV is refused (not a crash)");

        string dir = Path.Combine(Path.GetTempPath(), "arena-music-test-" + Guid.NewGuid().ToString("N"));
        try
        {
            Check(CustomMusic.Scan(dir).Count == 0 && Directory.Exists(dir), "custom music: the folder is made if it's missing");
            File.WriteAllBytes(Path.Combine(dir, "b_song.wav"), MakeWav(1, 16, 1, 44100, 1.5, 330));
            File.WriteAllBytes(Path.Combine(dir, "A Song.MP3"), new byte[10]);
            File.WriteAllText(Path.Combine(dir, "notes.txt"), "not music");
            var files = CustomMusic.Scan(dir);
            Check(files.Count == 2 && CustomMusic.TitleOf(files[0]) == "A Song" && CustomMusic.TitleOf(files[1]) == "b song", "custom music: scan finds .wav / .mp3 / .ogg (any case), skips the rest, sorted by name");

            MusicLibrary.SetProject(new List<MusicLibrary.Entry> { new MusicLibrary.Entry { Id = "clip:first", Title = "First", Mood = "Custom", Gain = 0.6f, Clip = new object() } });
            MusicLibrary.SetCustom(CustomMusic.Entries(files));
            var wav = MusicLibrary.Find("file:b_song.wav");
            var mp3 = MusicLibrary.Find("file:A Song.MP3");
            var played = wav == null ? null : wav.Render();
            bool lib = MusicLibrary.All.Count == 3 && wav != null && mp3 != null && !wav.NeedsUnity && mp3.NeedsUnity && wav.Mood == "Custom"
                && played != null && Math.Abs(played.Length - (int)(1.5 * CustomMusic.Rate)) <= 2 && MusicLibrary.IsTransient("file:x");
            Check(lib, "custom music: files appear in the music player's list after the Unity project's tracks and a WAV renders");

            var j = new Jukebox();
            j.Select("clip:first");
            j.Next();
            bool reaches = j.Selected == "file:A Song.MP3";
            CustomMusic.Give("file:A Song.MP3", new float[1000]);
            reaches &= mp3.Render().Length == 1000 && !CustomMusic.HasDecoded("file:A Song.MP3");  // handed over once, then freed
            MusicLibrary.SetCustom(new List<MusicLibrary.Entry>());
            Check(reaches && MusicLibrary.All.Count == 1 && MusicLibrary.Find("file:b_song.wav") == null, "custom music: the jukebox steps into your tracks, Unity-decoded audio is handed over once, and a rescan drops removed files");
        }
        finally
        {
            MusicLibrary.SetCustom(new List<MusicLibrary.Entry>());
            MusicLibrary.SetProject(new List<MusicLibrary.Entry>());
            try { Directory.Delete(dir, true); } catch (Exception) { }
        }
    }

    // Clips assigned in Unity join the player's list before any tracks from the music folder, and can be swapped out.
    static void ProjectClipsTest()
    {
        MusicLibrary.SetCustom(CustomMusic.Entries(new List<string> { "/x/zed.wav" }));
        var mine = new List<MusicLibrary.Entry>
        {
            new MusicLibrary.Entry { Id = "clip:a", Title = "A", Mood = "Custom", Gain = 0.6f, Clip = new object() },
            new MusicLibrary.Entry { Id = "clip:b", Title = "B", Mood = "Epic", Gain = 0.6f, Clip = new object() },
        };
        MusicLibrary.SetProject(mine);
        bool order = MusicLibrary.All.Count == 3 && MusicLibrary.IndexOf("clip:a") == 0 && MusicLibrary.IndexOf("clip:b") == 1
            && MusicLibrary.IndexOf("file:zed.wav") == 2 && !MusicLibrary.IsTransient("clip:a");
        MusicLibrary.SetProject(new List<MusicLibrary.Entry> { mine[1] });
        order &= MusicLibrary.Find("clip:a") == null && MusicLibrary.Find("clip:b") != null && MusicLibrary.All.Count == 2;
        MusicLibrary.SetProject(new List<MusicLibrary.Entry>());
        MusicLibrary.SetCustom(new List<MusicLibrary.Entry>());
        Check(order && MusicLibrary.All.Count == 0, "unity clips: they join the list before the music folder's tracks, and a reload swaps them out");
    }
}
