# Audio (Game)

- `SoundBank.cs`: the sound table, the 32-voice pool, the recipes built at startup, one bank per job over up to 4 threads with a noise seed each
- `MusicPack.cs`: the Inspector asset for the game's music, all your own clips
- `PauseBackdrop.cs`: behind the pause and lobby Esc menus: the arena darkening over 1.5 s under a drifting hologram grid in the mode's colour with
- `PickSounds.cs`, `PauseGlitch.cs`: upgrade picker and pause-menu sounds
- `Game/CustomMusic.cs`: Your own tracks for the music player: any.wav,.mp3 or.ogg dropped in the music folder
- `Game/MusicLibrary.cs`: Every track the music player can play; All of them are yours: the Music Pack's clips and Assets/Resources/Music
- `Game/MusicPlayerUi.cs`: The music player in Settings > Audio: pick any of your tracks to play everywhere instead of the automatic music
