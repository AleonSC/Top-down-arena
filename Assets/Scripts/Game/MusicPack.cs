using System;
using System.Collections.Generic;
using UnityEngine;

namespace Arena
{
    public enum MusicMood { Chill, Action, Dark, Epic, Custom }

    /// The game's music: your own clips, assigned in the Unity Inspector (there is no other music). Make one with
    /// Assets > Create > Arena > Music Pack and save it as Assets/Resources/MusicPack (that exact name and folder).
    /// Everything here is optional, and what's left empty is silent unless noted:
    ///  - Main Menu / Lobby / Wave Battle / Bosses: what plays there.
    ///  - Factions: a battle track for the regular waves of each boss's faction (the waves leading up to that boss).
    ///  - Tracks: extra songs for the music player (Settings > Audio > Music player), with your own title and mood.
    /// Even simpler: drop audio files into Assets/Resources/Music and they appear in the music player on their own.
    [CreateAssetMenu(fileName = "MusicPack", menuName = "Arena/Music Pack")]
    public class MusicPack : ScriptableObject
    {
        [Serializable]
        public class Slot
        {
            public AudioClip Clip;
            [Range(0f, 1f), Tooltip("0 counts as not set: plays at 0.6.")] public float Volume = 0.6f;
        }

        [Serializable]
        public class BossSlot
        {
            [Tooltip("The Twin Reapers share one slot: pick ReaperOfDusk.")] public EnemyType Boss = EnemyType.Warden;
            public Slot Music = new Slot();
        }

        [Serializable]
        public class Extra
        {
            [Tooltip("Shown in the player. Leave empty to use the clip's name.")] public string Title;
            public AudioClip Clip;
            public MusicMood Mood = MusicMood.Custom;
            [Range(0f, 1f)] public float Volume = 0.6f;
        }

        [Tooltip("Plays on the main menu.")] public Slot MainMenu = new Slot();
        [Tooltip("Plays in the lobby. Left empty, the Main Menu clip plays on.")] public Slot Lobby = new Slot();
        [Tooltip("Plays under the waves of a run.")] public Slot WaveBattle = new Slot();
        [Tooltip("Plays instead of Wave Battle during the regular waves before this boss (its faction's waves).")] public List<BossSlot> Factions = new List<BossSlot>();
        [Tooltip("Plays while this boss is on the field. Left out, the waves' music plays on.")] public List<BossSlot> Bosses = new List<BossSlot>();
        [Tooltip("Extra songs for the music player.")] public List<Extra> Tracks = new List<Extra>();
    }
}
