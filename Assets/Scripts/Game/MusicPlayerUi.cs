using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.Networking;

namespace Arena
{
    /// The music player in Settings > Audio: pick any of your tracks (MusicLibrary.cs: the Music Pack's, Assets/Resources/Music's and the
    /// music folder's) to play everywhere instead of the automatic music, with play / pause, previous /
    /// next, shuffle, repeat one / all and a bar for how far into the track you are. The choice is saved.
    public partial class ArenaApp
    {
        readonly Jukebox juke = new Jukebox();
        int audioTab;              // Settings > Audio: 0 volumes, 1 music player
        float jukeScroll;          // the track list's scroll offset
        float jukeLastTime;        // where the track was last frame (a jump back = it looped round)
        bool slotMusic;            // the menus, lobby or waves have a clip (Music Pack or by name): Automatic plays those, and only those

        // --- Your own tracks (CustomMusic.cs) ---------------------------------------------------------------------------

        /// Your clips in the Unity project: a Music Pack asset (Resources/MusicPack, see MusicPack.cs) and clips in Assets/Resources/Music
        /// named after a slot (MusicNames) give the menus, runs and bosses their music; every other clip there becomes a track in the
        /// player. Call before StartMusic.
        void LoadMusicPack()
        {
            var entries = new List<MusicLibrary.Entry>();
            var ids = new HashSet<string>();
            var used = new HashSet<AudioClip>();
            var pack = Resources.Load<MusicPack>("MusicPack");
            int unpicked = 0;
            if (pack != null)
            {
                pack.FixOldNumbers();
                AddSlot(entries, MusicLibrary.Menu, pack.MainMenu, "Main Menu", "Chill");
                AddSlot(entries, MusicLibrary.Lobby, pack.Lobby, "Lobby", "Chill");
                AddSlot(entries, MusicLibrary.Battle, pack.WaveBattle, "Wave Battle", "Action");
                foreach (var fs in pack.Factions)
                    if (fs != null && MusicBosses.TryEnemy(fs.Boss, out var boss))
                        AddSlot(entries, SoundBank.FactionTrackId(boss), fs.Music);
                    else
                        unpicked++;
                foreach (var t in pack.Tracks)
                    if (t != null)
                        AddProjectClip(entries, ids, used, t.Title, t.Clip, t.Mood.ToString(), VolumeOf(t.Volume));
                foreach (var bs in pack.Bosses)
                    if (bs != null && MusicBosses.TryEnemy(bs.Boss, out var boss))
                        AddSlot(entries, SoundBank.BossTrackId(boss), bs.Music, Defs.ListName(boss), "Boss");
                    else
                        unpicked++;
            }
            int packed = sounds.Overrides.Count;
            var files = Resources.LoadAll<AudioClip>("Music");
            var named = new List<string>();
            foreach (var clip in files)
            {
                string slot = MusicNames.SlotOf(clip.name);
                if (slot == null || sounds.Overrides.ContainsKey(slot))  // (the pack's clip goes first)
                {
                    AddProjectClip(entries, ids, used, null, clip, "Custom", 0.6f);
                    continue;
                }
                string mood = slot.StartsWith(MusicLibrary.BossPrefix) ? "Boss" : slot == MusicLibrary.Menu || slot == MusicLibrary.Lobby ? "Chill" : "Action";
                AddSlot(entries, slot, new MusicPack.Slot { Clip = clip }, CustomMusic.TitleOf(clip.name), mood);
                named.Add(clip.name);
            }
            if (sounds.Overrides.TryGetValue(MusicNames.AnyBoss, out var any))
                foreach (var boss in Defs.Bosses)
                    if (!sounds.Overrides.ContainsKey(SoundBank.BossTrackId(boss)))
                        sounds.Overrides[SoundBank.BossTrackId(boss)] = any;
            foreach (var id in sounds.Overrides.Keys)
                slotMusic |= !id.StartsWith(MusicLibrary.BossPrefix);  // (a boss's clip plays over whatever is on)
            MusicLibrary.SetProject(entries);
            Debug.Log("Arena music: " + (pack == null ? "no Music Pack at Assets/Resources/MusicPack" : "Music Pack found, " + packed + " slots with a clip"
                + (unpicked > 0 ? ", " + unpicked + " with no boss picked" : "")) + "; " + files.Length + " clips in Assets/Resources/Music"
                + (named.Count > 0 ? ", playing by name: " + string.Join(", ", named) : files.Length > 0 ? ", none named after a slot (Menu, Lobby, Battle, Boss, Warden, ...)" : ""));
        }

        static void AddProjectClip(List<MusicLibrary.Entry> entries, HashSet<string> ids, HashSet<AudioClip> used, string title, AudioClip clip, string mood, float volume)
        {
            if (clip == null || !used.Add(clip))
                return;
            string id = MusicLibrary.ClipPrefix + clip.name;
            for (int n = 2; !ids.Add(id); n++)
                id = MusicLibrary.ClipPrefix + clip.name + "#" + n;
            entries.Add(new MusicLibrary.Entry
            {
                Id = id, Title = string.IsNullOrEmpty(title) || title.Trim().Length == 0 ? CustomMusic.TitleOf(clip.name) : title,
                Mood = mood, Gain = volume, Clip = clip, Blurb = "From your Unity project: " + clip.name,
            });
        }

        /// A slot added to an Inspector list (Factions, Bosses, Tracks) comes in at volume 0, not the 0.6 default, which
        /// would play the clip silently: 0 means "not set" (leave the slot out, or the clip empty, to have no music).
        static float VolumeOf(float v) => v > 0.001f ? v : 0.6f;

        /// A Music Pack slot's clip: what the game plays there on its own (UpdateMusic), and a track in the player too when it has a title.
        void AddSlot(List<MusicLibrary.Entry> entries, string id, MusicPack.Slot slot, string title = null, string mood = null)
        {
            if (slot == null || slot.Clip == null)
                return;
            float volume = VolumeOf(slot.Volume);
            sounds.Overrides[id] = new KeyValuePair<AudioClip, float>(slot.Clip, volume);
            if (title != null)
            {
                entries.RemoveAll(e => e.Id == id);  // (a boss listed twice: the later one)
                entries.Add(new MusicLibrary.Entry { Id = id, Title = title, Mood = mood, Gain = volume, Clip = slot.Clip, Blurb = "Your clip: " + slot.Clip.name });
            }
        }

        static string MusicFolder => Path.Combine(Application.persistentDataPath, "music");
        int customCount;
        readonly Dictionary<string, UnityWebRequest> decodeJobs = new Dictionary<string, UnityWebRequest>();

        /// Look in the music folder and put what's there in the player's list. Cheap: nothing is decoded until a track is played.
        /// The folder for your own tracks, in the file browser (made first if it isn't there).
        static void OpenMusicFolder()
        {
            Directory.CreateDirectory(MusicFolder);
            Application.OpenURL("file:///" + MusicFolder.Replace('\\', '/'));
        }

        void ScanCustomMusic()
        {
            var files = CustomMusic.Scan(MusicFolder);
            customCount = files.Count;
            MusicLibrary.SetCustom(CustomMusic.Entries(files));
            CustomMusic.ClearFailed();
            if (juke.Selected != null && MusicLibrary.Find(juke.Selected) == null)
                juke.Selected = null;  // its file is gone
            Debug.Log("Arena music: " + customCount + " files in " + MusicFolder);
        }

        /// Ask for a track to be made ready. WAVs decode on a background thread (SoundBank); mp3 and ogg are decoded by
        /// Unity here first, then handed over (CustomMusic.Give).
        void RequestMusic(string id)
        {
            var e = id == null ? null : MusicLibrary.Find(id);
            if (e == null)
                return;
            if (!e.NeedsUnity || CustomMusic.HasDecoded(id) || sounds.IsTrackReady(id))
            {
                if (!CustomMusic.IsFailed(id))
                    sounds.RequestLibraryTrack(id);
                return;
            }
            if (decodeJobs.ContainsKey(id) || CustomMusic.IsFailed(id))
                return;
            var type = Path.GetExtension(e.Path).ToLowerInvariant() == ".mp3" ? AudioType.MPEG : AudioType.OGGVORBIS;
            var req = UnityWebRequestMultimedia.GetAudioClip(new System.Uri(e.Path).AbsoluteUri, type);
            req.SendWebRequest();
            decodeJobs[id] = req;
        }

        void TickDecodes()
        {
            if (decodeJobs.Count == 0)
                return;
            string done = null;
            foreach (var kv in decodeJobs)
                if (kv.Value.isDone)
                {
                    done = kv.Key;
                    break;
                }
            if (done == null)
                return;
            var req = decodeJobs[done];
            decodeJobs.Remove(done);
            AudioClip clip = null;
            try { clip = req.result == UnityWebRequest.Result.Success ? DownloadHandlerAudioClip.GetContent(req) : null; }
            catch (System.Exception) { }  // (no clip: the track is marked failed just below)
            if (clip != null && clip.samples > 0)
            {
                var data = new float[clip.samples * clip.channels];
                if (clip.GetData(data, 0))
                    CustomMusic.Give(done, CustomMusic.Finish(data, clip.channels, clip.frequency));
                else
                    CustomMusic.MarkFailed(done);
            }
            else
                CustomMusic.MarkFailed(done);
            if (clip != null)
                Destroy(clip);
            req.Dispose();
        }

        static Color MoodColor(string mood)
        {
            switch (mood)
            {
                case "Chill": return new Color(0.5f, 0.8f, 1f);
                case "Action": return CrtStyle.StatRange;
                case "Dark": return new Color(0.72f, 0.52f, 1f);
                case "Epic": return new Color(1f, 0.5f, 0.45f);
                case "Custom": return new Color(0.5f, 0.95f, 0.6f);
                default: return new Color(1f, 0.42f, 0.62f);  // Boss
            }
        }

        /// The music player's settings are the active profile's (Profile.Juke*): read at start and on choosing a profile,
        /// so a new profile starts on the defaults. Settings kept in PlayerPrefs by older builds move into the profile once.
        void LoadJukebox()
        {
            var p = Profile.Current;
            if (PlayerPrefs.HasKey("juke_track") || PlayerPrefs.HasKey("juke_shuffle"))
            {
                p.JukeShuffle = PlayerPrefs.GetInt("juke_shuffle", 0) == 1;
                p.JukeRepeatOne = PlayerPrefs.GetInt("juke_repeat1", 0) == 1;
                p.JukeBossThemes = PlayerPrefs.GetInt("juke_boss", 1) == 1;
                p.JukeTrack = PlayerPrefs.GetString("juke_track", "");
                foreach (var k in new[] { "juke_shuffle", "juke_repeat1", "juke_boss", "juke_track" })
                    PlayerPrefs.DeleteKey(k);
                PlayerPrefs.Save();
                p.Save();
            }
            juke.Shuffle = p.JukeShuffle;
            juke.RepeatOne = p.JukeRepeatOne;
            juke.BossThemes = p.JukeBossThemes;
            juke.Select(p.JukeTrack.Length == 0 ? null : p.JukeTrack, false);
            sounds.MusicPaused = false;
            jukeLastTime = 0f;
        }

        void SaveJukebox()
        {
            var p = Profile.Current;
            p.JukeShuffle = juke.Shuffle;
            p.JukeRepeatOne = juke.RepeatOne;
            p.JukeBossThemes = juke.BossThemes;
            p.JukeTrack = juke.Selected ?? "";
            p.Save();
        }

        void PlayTrack(string id)
        {
            if (id == null)
                juke.Selected = null;
            else
            {
                juke.Select(id);
                sounds.RestartTrack(id);
            }
            sounds.MusicPaused = false;
            jukeLastTime = 0f;
            SaveJukebox();
        }

        /// Repeat all: when the chosen track comes round to its start again, go on to the next.
        void AdvanceJukebox()
        {
            if (juke.Selected != null && CustomMusic.IsFailed(juke.Selected) && !juke.RepeatOne)
            {
                PlayTrack(juke.PickNext());  // a file that can't be read: on to the next one
                return;
            }
            if (juke.Current == null || sounds.MusicPaused || sounds.PlayingId != juke.Current)
            {
                jukeLastTime = 0f;
                return;
            }
            float t = sounds.PlayingTime;
            if (!juke.RepeatOne && jukeLastTime > 2f && t < jukeLastTime - 1f)
            {
                if (juke.Selected != null)
                    PlayTrack(juke.PickNext());
                else
                {
                    juke.NextAuto();  // (still Automatic: nothing chosen, nothing saved)
                    sounds.RestartTrack(juke.Auto);
                    jukeLastTime = 0f;
                }
            }
            else
                jukeLastTime = t;
        }

        static string Clock(float s)
        {
            int m = (int)(s / 60f), r = (int)(s % 60f);
            return m + ":" + (r < 10 ? "0" : "") + r;
        }

        void DrawMusicPlayer(float t)
        {
            float x = DrawerPanel.x + 28f, w = DrawerPanel.width - 56f, y = DrawerPanel.y + 104f;
            var entry = juke.Selected == null ? null : MusicLibrary.Find(juke.Selected);
            string shown = sounds.PlayingId;
            var playing = shown == null ? null : MusicLibrary.Find(shown);
            Color accent = entry != null ? MoodColor(entry.Mood) : CrtStyle.Ink;

            // Now playing.
            var card = new Rect(x, y, w, 134f);
            DkSub(card, new Color(1f, 1f, 1f, 0.03f));
            string title = entry != null ? entry.Title : "Automatic";
            string line = entry != null ? entry.Mood + "  ·  " + entry.Blurb
                : (slotMusic ? "Your menu, lobby, battle and boss clips" : "Your own tracks, one after another") + (playing != null ? "  ·  now: " + playing.Title : "");
            Ui.Label(new Rect(card.x + 18f, card.y + 8f, w - 160f, 32f), title, 22, Color.white, TextAnchor.MiddleLeft, true);
            Ui.Label(new Rect(card.x + 18f, card.y + 38f, w - 36f, 18f), line, 13, CrtStyle.Desc);
            bool failed = juke.Current != null && CustomMusic.IsFailed(juke.Current);
            bool loading = juke.Current != null && !failed && !sounds.IsTrackReady(juke.Current);
            string state = failed ? "CAN'T PLAY THIS FILE" : sounds.MusicPaused ? "PAUSED" : loading ? "LOADING THE FILE…" : sounds.Muted ? "MUTED" : shown == null ? "NO MUSIC" : "PLAYING";
            Ui.Label(new Rect(card.xMax - 230f, card.y + 10f, 212f, 20f), state, 11, failed || sounds.MusicPaused || loading || sounds.Muted ? CrtStyle.Warn : CrtStyle.Good, TextAnchor.MiddleRight, true);
            float len = sounds.PlayingLength, pos = sounds.PlayingTime;
            DkBar(new Rect(card.x + 18f, card.y + 66f, w - 36f, 8f), len > 0f ? pos / len : 0f, accent);
            Ui.Label(new Rect(card.x + 18f, card.y + 76f, 80f, 16f), Clock(pos), 11, CrtStyle.Desc, TextAnchor.MiddleLeft, true);
            Ui.Label(new Rect(card.xMax - 98f, card.y + 76f, 80f, 16f), Clock(len), 11, CrtStyle.Desc, TextAnchor.MiddleRight, true);

            float bx = card.x + 18f, by = card.y + 96f;
            if (DkKey(new Rect(bx, by, 70f, 30f), "Prev", false, 13))
            {
                juke.Previous();
                PlayTrack(juke.Selected);
            }
            bx += 78f;
            if (DkKey(new Rect(bx, by, 96f, 30f), sounds.MusicPaused ? "Play" : "Pause", true, 13))
                sounds.MusicPaused = !sounds.MusicPaused;
            bx += 104f;
            if (DkKey(new Rect(bx, by, 70f, 30f), "Next", false, 13))
            {
                juke.Select(juke.PickNext());
                PlayTrack(juke.Selected);
            }
            bx += 100f;
            if (DkKey(new Rect(bx, by, 110f, 30f), juke.Shuffle ? "Shuffle: on" : "Shuffle: off", juke.Shuffle, 13))
            {
                juke.Shuffle = !juke.Shuffle;
                SaveJukebox();
            }
            bx += 118f;
            if (DkKey(new Rect(bx, by, 130f, 30f), juke.RepeatOne ? "Repeat: this one" : "Repeat: all", false, 13))
            {
                juke.RepeatOne = !juke.RepeatOne;
                SaveJukebox();
            }
            y += 144f;

            bool boss = SwitchRow(new Rect(x, y, w - 250f, 40f), juke.BossThemes, "Boss themes still play", "A boss with its own clip plays it, then yours returns");
            if (DkKey(new Rect(x + w - 240f, y + 5f, 132f, 30f), "Open folder", false, 13))
                OpenMusicFolder();
            if (DkKey(new Rect(x + w - 100f, y + 5f, 100f, 30f), "Rescan", false, 13))
                ScanCustomMusic();
            if (boss != juke.BossThemes)
            {
                juke.BossThemes = boss;
                SaveJukebox();
            }
            y += 50f;

            // The track list (scrolls with the mouse wheel).
            var list = new Rect(x, y, w, DrawerPanel.yMax - 22f - y);
            DkSub(list);
            const float row = 40f;
            int n = MusicLibrary.All.Count + 2;   // "Automatic" first, a tip for your own tracks last
            float maxScroll = Mathf.Max(0f, n * row - list.height + 8f);
            var ev = Event.current;
            if (ev.type == EventType.ScrollWheel && list.Contains(ev.mousePosition))
            {
                jukeScroll = Mathf.Clamp(jukeScroll + ev.delta.y * 24f, 0f, maxScroll);
                ev.Use();
            }
            jukeScroll = Mathf.Clamp(jukeScroll, 0f, maxScroll);
            GUI.BeginGroup(list);
            for (int i = 0; i < n; i++)
            {
                float ry = 4f + i * row - jukeScroll;
                if (ry < -row || ry > list.height)
                    continue;
                var r = new Rect(6f, ry, list.width - 18f, row - 4f);
                if (i == n - 1)
                {
                    Ui.Label(new Rect(r.x + 14f, r.y, r.width - 28f, r.height), "Your own tracks: click Open folder, drop .wav, .mp3 or .ogg files in, then Rescan.  "
                        + (customCount > 0 ? customCount + " found." : "None yet."), 12, CrtStyle.Desc, TextAnchor.MiddleLeft, false, true);
                    continue;
                }
                var e = i == 0 ? null : MusicLibrary.All[i - 1];
                bool chosen = e == null ? juke.Selected == null : juke.Selected == e.Id;
                bool hover = r.Contains(Event.current.mousePosition);
                Color c = e == null ? CrtStyle.Ink : MoodColor(e.Mood);
                DkSub(r, chosen ? c.WithAlpha(0.22f) : new Color(1f, 1f, 1f, hover ? 0.07f : 0.025f));
                if (chosen)
                    CrtKit.Frame(r, 2f, c);
                if (chosen)
                    for (int b = 0; b < 3; b++)  // a little equaliser on the chosen track
                    {
                        float hgt = sounds.MusicPaused ? 4f : 5f + 11f * Mathf.Abs(Mathf.Sin(t * (3.1f + b * 1.7f) + b));
                        Ui.Fill(new Rect(r.x + 14f + b * 6f, r.center.y + 8f - hgt, 4f, hgt), c);
                    }
                Ui.Label(new Rect(r.x + 44f, r.y, 210f, r.height), e == null ? "Automatic" : e.Title, 15, chosen ? Color.white : CrtStyle.Body, TextAnchor.MiddleLeft, true);
                bool bad = e != null && CustomMusic.IsFailed(e.Id);
                Ui.Label(new Rect(r.x + 260f, r.y, r.width - 360f, r.height), e == null ? "Let the game choose the music" : bad ? "Couldn't read this file" : e.Blurb, 12, bad ? CrtStyle.Warn : CrtStyle.Desc);
                if (e != null)
                    DkTag(new Rect(r.xMax - 86f, r.y + 8f, 76f, r.height - 16f), e.Mood, c);
                if (Ui.HitArea(r) && !chosen)
                    PlayTrack(e == null ? null : e.Id);
            }
            GUI.EndGroup();
            if (maxScroll > 0f)
            {
                float th = list.height * list.height / (n * row + 8f), ty = list.y + (list.height - th) * (jukeScroll / maxScroll);
                Ui.Fill(new Rect(list.xMax - 5f, ty, 3f, th), new Color(1f, 1f, 1f, 0.3f));
            }
        }
    }
}
