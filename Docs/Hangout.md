# Lobby Hangout

> **Status: Practice (the Hangout mode, `GameMode.Hangout`) plays inside the lobby's loadout window** (`Game/HangoutUi.cs`, protocol 480):
> the lobby's **Practice** key (`LobbyUi.DrawLobbyTabs`, `OpenPractice`) asks for the room (`Session.StartHangout`) and swaps this player's big
> screen to it with a glitch (`DrawPracticeSwap`); the screen stays the lobby (`Game.Practicing`; lobby requests check `Game.InRun`), so the
> party column, Ready and Start work. Each player views it on their own; the room is shared. A loadout change swaps just that player
> (`Msg.PracticePlayer`, `Game.SyncPractice`); a newcomer restarts it; Start replaces it. No target dummies, PvP always on (the PVP switch
> is gone), control from the first frame. Spawners as below (`Core/HangoutSpawners.cs`).
> The first build, a room in the lobby to walk and shoot in, is removed (its last code and messages went in protocol 642; `git log` has it).

## The Hangout mode

- **Hidden mode**: `GameMode.Hangout` (end of the enum, before `None`), one `ModeDef` row (nothing recorded, saved or built). The
  carousel shows only the first five, and `Session.SetMode` refuses it. The lobby's **Hangout key** calls `Session.StartHangout`: the
  host starts it for everyone (nobody has to be ready); a client sends `Msg.HangoutOpen` and the host does it.
- **On the wire**: one flag at the end of `Msg.Start` (`Game.HangoutOn`, protocol 468). The lobby's own pick (Quick Play, a hunt,
  Practice, Survival) never leaks in: the host writes the start as no quick, no survival, and `HangoutRead` drops the lobby's Practice
  plan and hunt.
- **Between waves for good**: `TickWaves` hands over to `TickHangout`, which pins `State = Intermission` and `StateTimer = 60` every
  tick. No wave, no countdown, no level-ups (`Game.Quiet`: no XP, mastery, tutorial, recording or run stats; enemies stand still), and
  the host puts everyone in god mode.
- **Target dummies**: removed (the loadout preview keeps its own).
- **Window**: a PRACTICE chip at the window's top left; the world's own health bars and names (`Game/HangoutUi.cs`).
- **Leaving**: the Loadout tab (your view only); the room ends when the run starts or the lobby closes.
- Test: `Tools/SimTest/run.sh 1 30 hangoutmode`.
- **Not built yet**: kit swapping inside the Hangout. (PvP is in: `Core/Pvp.cs`, Docs/Targeting.md; spawning enemies is the spawners.)
