# Handoff: Vector Sector: Arena

Everything a new session needs to pick up this project: what the game is, how the code is put together,
how to test and preview changes without Unity, and the ideas still open from the code audits. How the owner likes
to work is in `CLAUDE.md`; the per-file map is `CODEMAP.md`.

`README.md` is the player-facing and feature-level reference (every weapon, ability, enemy, boss, control
and tool is described there). This document is the developer-facing overview. `CLAUDE.md` is the short
version that loads on its own; read the sections here (and of README) that your task needs, not the whole file.

There is no to-do file; the owner sends requests per session. Design docs in `Docs/` start with their status.

---

## 1. The game in one page

(Rewritten Nov 2026. If something here disagrees with the code, the code wins: fix this page.)

- **What:** a 1-3 player **co-op top-down bullet hell** made in **Unity 6** (`6000.6.7f1`, Unity 6.6; built-in render
  pipeline). The owner plays it with a friend over **Tailscale** (one hosts, the other joins by IP).
- **Players** pick a **role** (Tank, Healer, DPS) × **class/kit** (Soldier, Elementalist, Summoner, Knight, Ninja, Engineer,
  Hemomancer, Arcanist; old saves may still say `Mage`/`BloodMage`, loaded by `KitFromSave`), then one of 3 weapons and one of 3 1st abilities. Each role × kit has an ultimate (F). Very rare
  cards add 2nd, 3rd or 4th abilities. Abilities level up with use (**mastery** 1-5, capstone at 5). **Perks** (unlocked by
  winning a Boss Hunt; one per boss at least, e.g. Riot Gear, Death's Door: `Perks.cs`, `BossPerks.cs`) are equipped in the lobby.
- **The ten bosses, in Campaign order:** Warden, Hive Queen, Twin Reapers, Singularity, Colossus, Duelist, Lich,
  Storm Herald, Devourer, Eclipse (`Game.BossCycle`, EnemyAI.cs). **Every boss has its own faction** of themed enemies,
  squads and a finale set piece (`Approaches.cs`: Warden's prison, Hive, Dusk and Dawn cult, Infall, Quarry, Masked
  Court, the dead, Squall, Larder, Penumbral Court).
- **Lobby modes** (host picks on the Game Mode screen's carousel, `ModeScreenUi.cs`; a new profile starts on Quick Play):
  - **Quick Play** (`QuickPlay.cs`): 10 waves of one boss's faction, then that boss (the Warden on a profile's first
    play, then a shuffled bag). Boss health tuned to ~2 min. Then optional endless: 10 more waves + a new boss, repeat.
    Has the tutorial. No paths, Data Gates, lives or saves.
  - **Campaign** (the main mode): **100 waves, a boss after every 10th** (Warden after 10, Hive Queen after 20, ...
    Eclipse after 100), then optional endless. Saved, with **lives** (Difficulty: Easy 3, Normal 2, Hard 1).
  - **Boss Hunt** (`Hunts.cs`): 20 steps of one boss's faction (a save at step 10), the boss at step 20 (`Docs/LongHunt.md`). Opens once that boss is beaten
    anywhere; winning unlocks its perk. **Every boss has a hunt** (each boss at the hunt's strength: `Game.HuntBossHp`). Optional **Hunt map** (node choices).
  - **Survival** (`Survival.cs`): no waves, one clock, factions join every 4 min, one big walled room, ends when all
    are down.
- **Track waves vs shown waves (important):** the Campaign is the old 50-wave track with **each track wave fought
  twice** ("legs", `Game.Leg`). All scaling code reads `Wave` (track, 1-50, a boss after every 5th:
  `CampaignBosses.Every = 5`); the player sees `ShownWave` (1-100). Wave numbers in README and older docs are usually
  **track** waves: double them for what the player sees. XP, gold, chests and vectors per wave are halved to match.
  Quick Play and Boss Hunts don't use legs.
- **How Campaign waves are filled — Campaign buildup** (default on, `Approaches.Campaign`): every wave is the coming
  boss's faction, growing through its stretch; the last boss's faction fades out over the next waves; older bosses
  stay as a small pool and return as **comeback squads**. Each boss's 10 Campaign waves are a **teaching cycle**
  (`FactionDef.Lessons`): one new enemy per wave, arriving alone and last, a recap at 5, all squads at 9, the finale
  set piece (e.g. the Warden's Riot line) at 10. The old **boss approach** (faction only in the 4 track waves before a
  boss) is what you get with Campaign buildup turned off.
- **Arena:** Campaign and Quick Play are played on the **Expanding arena**: it starts as a box and grows as the party
  places **room cards** between waves (`Docs/BuffRooms.md`: named rooms that buff the team at a price, 12 cells a map; vendor rooms), with
  mystery doors to open and a free surprise room after each boss; every room is one cell but the Mini-boss Room (`Docs/OneCellRooms.md`). The **Simple Arena** modifier keeps the open arena. Boss Hunts use the open arena; Survival has its
  own 3200 x 1800 room.
- **Between waves (Campaign):** level-up cards (3 picks, rerolls, or gold instead), room building and gold shops,
  mini-boss rooms (a card; a faction's mini-boss, `FactionMinis.cs`), **Data Gates** (a gate locked through one of
  every 5 track waves, open in the break: an optional challenge in a pocket arena, `Docs/DataGates.md`), and after each boss a legendary + a weapon mod. **Paths** (`Docs/Paths.md`, a pick of two after each
  boss) only run with Simple Arena: the Expanding arena has none.
- **Defence:** a **parry** shield (right mouse) that soaks damage and can reflect; Knights' swings cut small bullets.
  Boss bullets: violet (wear down blockers) and **red aimed shots** (unblockable except by the Knight's Shield Wall).
  Down at 0 HP; an ally revives you in 4 s; everyone down = a life is spent (respawn at the start of that wave) or
  game over.
- **Pacing:** a **bullet budget** caps regular enemies' bullets (40 + 3/track wave, max 85, +20% per extra player; 60%
  while a boss is up on Normal). Enemy damage grows 3% per track wave. Touching a boss hurts once a second and shoves
  you ~100 px.
- **Lobby settings:** Difficulty tab (Easy/Normal/Hard/Nightmare/Custom, lives, Campaign buildup), Modifiers tab
  (Glass Cannon, Tough Crowd, Frenzy, Swift Foes, Famine, Lucky, Simple Arena, ...).
- **Profile:** rank XP and Cores, records per mode, **Recent runs** with graphs, saved loadouts.
- **Dev tools (F1):** a movable, sizable window over the live game (`DevDock.cs`: God / Full heal / Skip wave / Skip to boss / Kill all, WAVE / PARTY /
  VIEW / LABS tabs, stat editor, run snapshots; `DevWindow.cs`: drag, size, fold, AUTO HIDE). Bots fight any boss from the command line (`run.sh 1 1 lab`, `Core/BossLab.cs`).

## 2. How the code is organised

```
Assets/Scripts/Core/   plain C# game logic (namespace Arena); no UnityEngine dependency at all; in folders (Weapons/<Class>, Enemies, Map, ...: top of CODEMAP.md)
Assets/Scripts/Game/   the Unity front end: rendering (GL), IMGUI menus/HUD, sound synthesis, playing your music
Assets/Editor/         ArenaEditor.cs: scene setup and the Windows build menu item
Tools/SimTest/         headless test suite (mono) that drives real Sessions over the in-memory `NetPeer.Loopback` (SIMTEST_TCP=1: real localhost TCP)
Tools/Preview/         renders screens to PNG without Unity (stubs + Pillow)         [added in the audit]
Tools/CompileCheck/    fast compile check with Unity stubs                           [added in the audit]
Tools/CodeMap/         check.py: CODEMAP.md names every source file once, and no deleted one (CI) [added Nov 2026]
                       board.py + board.html: the Code Map Board (https://claude.ai/artifact/JRaz16RYqk9LKsiVg5LyoT): every file and type by group; the owner drags, links, marks and notes how code should be organized; `board.py seed` refreshes its board.json (republish the page with it), the saved edits are the artifact's db doc `board/state` (read it with ArtifactData), `board.py plan <state.json>` turns them into a Markdown plan [added Dec 2026]
Tools/CardArt/         draws every upgrade card's, room card's and shop service's phosphor-line picture (Python, numpy + Pillow) into CardPictures.Generated.cs [added Dec 2026]
Tools/BuildTree/       rebuilds the Arena build tree page: every role, class, weapon and ability with its upgrade cards [added Dec 2026]
Tools/PickPage/        builds the owner's artifact pick pages from a spec, with chain builders [added Dec 2026]
Tools/RenderCheck/     proves a refactor left the arena's drawing byte-identical      [added Oct 2026]
Tools/Blender/         **where the game's 3D models are made** (Docs/BlenderModels.md): the Blender models of the Thug, the Riot Captain and the Riot Shield, and their exporter (Docs/Models3D.md "Made in Blender"); the scripts that build the Warden's, the bosses', the Hive faction's, the Reapers' cult's, the Singularity's faction's, the Masked Court's, the Colossus's faction's, the Devourer's faction's, the Storm Herald's faction's, the Lich's horde's, the players' and their weapons' (Docs/BlenderModels.md), and what abilities, weapons and cards call in (Docs/AbilityModels.md); ArenaKit/ the Warden's, the Hive Queen's, the Twin Reapers', the Duelist's, the Eclipse's, the Colossus's, the Lich's, the Singularity's and the Devourer's arenas in the 3D view (Docs/Views.md "Arena looks")
Tools/SoundCheck/      renders the synthesized sounds to WAV to listen without Unity  [added Nov 2026]
Tools/SoundForge/      browser synth that exports WAVs named after game sounds (replace any Sfx)
Docs/                  design docs, mockups, history
```

Per-file map: **`CODEMAP.md`** (one line per source file; add new files there). The older, more detailed per-file
notes (function names, message flow) are in `Docs/CodeNotes.md`, kept as a reference but no longer maintained.

### Key mechanisms worth knowing

- **Networking:** host-authoritative TCP. Clients send inputs; **clients are authoritative for their own
  movement** (`LocalControl`), the host for everything else. The host sends a full **snapshot every 3 ticks**
  (20 Hz) of players/enemies/minions/orbs, its zero runs squeezed (`ZeroRuns`; about a third of the raw size); bullets are sent as spawn/remove events and simulated on both
  sides with periodic `BulletSync`. Coins go as changes (`SyncCoins`, Coins.cs: dropped/moved/taken since the last snapshot, a full list every 60): they
  pile up all wave, and sending every one 20 times a second swamped the link. Effects and sounds are broadcast (`Msg.Fx`, `Msg.Sound`).
  **`Session.ProtocolVersion` (see `Core/Session.cs`) must be bumped whenever any message layout changes** (a field read
  or written); `Session.IdsHash` (every enum and card, sent with Hello) catches builds with different ids, so new ids
  need no bump. Mismatched players are turned away with a clear message. New `Msg` values go at the end of the enum.
  Sends never block (Net.cs queues per peer; a backlogged peer skips snapshots, so the next one carries the full coin list).
  Guests send back the clock of the last snapshot they applied with each `Msg.Input`; the host skips snapshots to a guest
  more than 0.3 s behind (`Game.SnapshotBehind`), as the system's send buffer would otherwise hold seconds of them.
  Lag compensation: a guest draws each new enemy shot one round trip ahead (`LeadEnemyShot`, at most 0.2 s), where the
  host will judge it against the guest's reported position.
  A guest's own game runs its ability cooldowns: a cooldown changed on the host only must reach it (`CutCooldown`, or
  `SendSlot` → `Msg.SlotSet`). A guest who drops keeps their seat and rejoins by name (`Rejoin.cs`: the whole match goes
  as `RunSnapshot` bytes, so a new `Game` field reaches a rejoiner by itself; a machine-local one belongs in `RejoinKeeps`; the other guests keep the leaver in `Game.Away` and take them back when
  the snapshots name them again).
- **Rendering:** no sprites. The world is drawn with **GL triangles** in `OnPostRender`, through `Gl` (`GlBatch.cs`: each
  Begin..End drawn as one mesh; PlayerPrefs `gl_batch` 0 for GL immediate mode)
  (arena 1600×900 scaled to the screen). The UI is **IMGUI** on a 1280×720 virtual canvas (`W`, `H`), scaled.
  Menus can draw game models on top of panels: `BeginUiGl()` / `UiModelAt(pos, zoom)` / `EndUiGl()` issue GL
  during IMGUI's Repaint (used by the lobby, the dev tools' enemy list and the pause menu).
- **Loadout preview:** `DrawShowcase` swaps the `Showcase` game into `ArenaApp.game` and calls `DrawArenaContents`
  (the part of `DrawWorld` between the floor and the overlays), clipped with `UiClip` (software clipping in `Tri`,
  so it works the same in Unity and the preview tool).
- **Colour space: Gamma.** Everything is drawn with raw vertex colours (`GL.Color`), which Unity doesn't convert in a
  Linear project, so there every colour and see-through layer comes out lighter and greyer and glows blend differently
  from the mockups. `ArenaEditor` sets `PlayerSettings.colorSpace = Gamma` when the project opens (ProjectSettings
  aren't in git), and the game logs a line at start if it's still Linear. It also turns on 4x MSAA.
- **IMGUI gotcha:** with a modal open (F1 menu, Cell Editor) the screen underneath is drawn **only on
  Repaint**, otherwise its buttons steal clicks (see `modal` in `OnGUI`).
- **Knight melee:** swings are queued (`pendingSwings`) and resolved in `Collide` via a pseudo-bullet
  (`Defs.KnightSlash`) through `OnBulletHit`, so weapon mods apply. The Lance's thrusts hit a box
  (`Swing.HalfWidth`; `Lance.cs` `LanceBox`), drawn by the move's own `FxKind.LanceStep`.
- **Arena bounds:** players wrap round the edges (`WrapArena`) except while Narrow Pass's walls are up. Use
  `ClampToArena` / `KeepInArena` / `RandomInArena` / `ArenaMin`-`ArenaMax` (instance members, in `Paths.cs`
  and `Game.cs`) rather than `0..Width`, so new code respects the walls. Boss-only code still uses the full
  arena (paths never apply to boss fights).
- **The 100-wave Campaign (legs):** `Game.LongRun` (start message, saved) makes each track wave `Wave` two fights, `Leg` 0
  and 1 (snapshot, saved); the player sees `ShownWave` (1-100), `ShownStart/ShownEnd(n)` convert a track wave, and
  `NextTrackWave` is the next regular fight's. Everything that scales or unlocks keeps reading `Wave`; per-wave rewards
  multiply by `Pace` (0.5). Show numbers to players with `ShownWave`, never `Wave`. Off (`LongLegs` false) in Hunts,
  the Boss Lab, the lobby preview and older saves. Sim tests run the 50-wave track (`Game.LongRunDefault`
  false) except suite `longrun`. Profile records (best wave, unlocks, rank XP) are still on the track's scale.
- **The boss between waves:** `Game.BossSlot` (`Hunts.cs`) is true while the boss after regular wave `Wave` is fought (and in the box after it); `Wave` itself doesn't move for it. Ask `BossNow` ("a boss fight, or just beaten") and `BossNext` ("the boss starts next") instead of `Wave % 5`; `IsBossWave(n)` only says "a boss follows wave n" (and, in a hunt, "n is the last wave"). `Waves.cs` starts it (`BossStartsNext`), the snapshot and saves carry it (a save from before it counts a multiple of 5 as beaten), and a negative `Session.StartWave` (-10) starts at the boss after that wave (Boss Lab, tests; `DevJumpToWave(n, true)` in the dev dock).
- **Path state is derived, not sent:** each game eases `NarrowF` / `FogF` from `CurrentPath` + wave, and ages
  patches itself; only the offer, the choice and each patch's spawn go over the network.
- **Classes** are registries, like abilities: each class keeps its `KitDef` (name, blurb, icon, health and speed
  shares, hooks), its `WeaponDef` list and its `AbilityDef` list in its own file (each weapon's and ability's entry, numbers and code are in the file named after it: `XDef()`, `CastX`); one line in `Classes.Lists` gathers them (`Classes.All`,
  `Defs.Weapons` and `Upgrades.Abilities` are built from it), and each entry's `Kit`/`Role`/`Choice` places it in the lobby tables (indexed by
  role × kit, `Defs.KitCount = 6`). FireVolley calls the weapon's `WeaponDef.Fire`, or else its class's `KitDef.Fire`;
  CastAbility's default goes to `KitAbility`, then each class's `KitDef.Ability`, then `Ultimate`. The look is a
  `KitLook` line in `Game/ClassLooks.cs`. See "Adding a class" below. Hemomancer abilities cost health:
  `AbilityDef.HealthCost` (share of max health, or of current with `CostsCurrent`), paid in `HostAbility` before the
  cast, never below 1 HP.

### Grid vocabulary

See "Building on the grid" in `Docs/Glossary.md`: cell, shape (`PieceShape`), piece card (`PieceCard`), modifier (`PieceMod`), placement, piece chest, Black Market.

### Adding an enemy

Every non-boss enemy runs on a **brain** (Docs/EnemyBehaviours.md): parts for its move (and turning, touch damage),
special, fire and shield, plus role flags. Add a line to its family's `...Brains(t)` (e.g. `ShootBrains` in
`Core/ShootBrains.cs`), reusing parts or wiring a new method with `CodeMove`/`CodeSpecial`/`CodeFire`; looks stay in
`Game/*Look.cs`. `Tools/SimTest/run.sh 1 1 aitrace` fails until it has one; then `AITRACE=update` adds its line to
`Golden/aitrace.txt`.
The owner designs new enemies in **Enemy Forge** (`Tools/EnemyForge`, Docs/EnemyForge.md) and pastes its brief: a
Markdown summary, an `EnemyDef` draft and the JSON spec, with a "plays like" enemy to start the brain from.

### Adding a screen or a menu row

UI code is built from four small pieces (all CRT look; `Ui.cs` is drawing primitives only):

- **Widgets** (`Game/DevKit.cs`): `DkKey` (button), `DkChoice` (lit while chosen), `DkToggle` (ON / OFF, lit with a tick), `DkSwitch` (label + toggle), `DkField`, `DkSub` / `DkPanel` /
  `DkHud` / `DkBox` (boxes), `DkTitle`, `DkTag`, `DkBar`. Colours come from `CrtStyle` (`Neutral`, `Danger`, `GoldButton`, ...)
  or any colour for an accent.
- **Layout** (`Game/UiLayout.cs`): `DkStack.Column/Row(area, gap)` with `.Next(size)`, `.Space`, `.Rest()`, and `DkStack.Cells` /
  `Grid` for keys and tiles, so rows reflow when you change a size. `DkWindow(panel, title, sub, onClose)` is the shell of a tool
  window (dim backdrop, box, title, X key) and returns the body rect.
- **Tool screens** (`Game/UiScreens.cs`): a `UiScreen` (id, draw method, `Modal`, `OnEsc`, `EscNeedsFreeFocus`, `OnClose`) in a stack.
  To add one: make a `UiScreen` in `InitScreens()` (draw method = your `DrawFoo`), optionally a `bool fooOpen` property over it like
  `devMenuOpen`, and call `OpenScreen` / `CloseScreen`. ArenaApp blocks the game's input while a modal screen is open, draws the top
  one and gives it Esc: no edits to the Esc chain or the draw switch.
- **Menu rows** (`Game/MenuDrawer.cs`): the pause and lobby menus are `List<MenuRow>` (title, line, icon, colour, action, `Key`,
  `Danger`, `Visible`) drawn by `DrawMenuRows` and moved by `MenuRowKeys`. Add or remove a row in `PauseMenuRows()` /
  `LobbyMenuRows()`; nothing else changes.

Screens that are part of a flow (the pause menu, lobby, Settings, profile, run stats) still use their own flags and the Esc chain in
`ArenaApp.Update`; move one onto the stack by giving it a `UiScreen` the same way.

### Adding a class

A class is mostly two new files plus a line in each registry. Templates: `Docs/ClassTemplate/MyClass.cs` (logic) and
`Docs/ClassTemplate/MyClassLook.cs` (drawing); both compile once copied in and renamed (checked as a 7th class in Oct
2026).

1. **Ids** (the growing lists, `WeaponId`, `AbilityId`, ..., in name order: `python3 Tools/Ids/ids.py --fix`; `Kit` at the end): a `Kit`
   value (`Defs.cs`) and `Defs.KitCount` + 1; 9 `WeaponId`s (`Defs.cs`); 9 1st-ability and 3 ultimate `AbilityId`s
   (`Upgrades.cs`). New player bullet kinds, if any: a `Defs` byte constant with a row in `Defs.BuildBulletTable` (radius,
   colour, and damage for enemy shots) and its drawing in `WorldShots.DrawSmallShot`. (No protocol bump for ids alone.)
2. **`Core/<Class>.cs`** from the template: its `KitDef` (name, blurb, icon, `HpMult`/`SpeedMult`, hooks), its 9
   weapons' list (each in a file of its own too, its `WeaponDef` from a static method `XDef()` with `Kit`, `Role`, `Choice` 0-2; `Sound`; `AreaDesc` if its damage lands in an area), its 12
   abilities' list (each ability in a file of its own: its `AbilityDef` from a static method `XDef()`, never a static field, then its
   numbers and `CastX`; 1st ability `Choice` 0-2, ultimates `AbilityDef.Ult`; a `Bot` rule each), the fire method (one `case` per
   weapon), the cast method (one `case` per ability, ultimates included, calling its `CastX` and returning true) and a tick if it needs one.
   Extra-projectile and Barrage texts: `ExtraDesc`, `BarrageDesc` on the weapon. A weapon with an Alt
   gets a smart-bot rule: `BotAlt = <Weapon>BotAlt` on its `WeaponDef` (a static method beside the weapon's code, e.g.
   `LanceBotAlt` in `Lance.cs`; `BotAltHold = true` if the Alt is held, not tapped).
   Unusual weapon ranges (charge, beam, boomerang) get a `Range` on the `WeaponDef` (read by `WeaponRange`, `Weapons.cs`);
   a hold-to-charge weapon sets `Charge = true`.
3. **Register it** with one line in `Classes.Lists` (`Classes.cs`: its `KitDef`, weapon list and ability list); `Classes.All`,
   `Defs.Weapons` and `Upgrades.Abilities` are built from it. The game stops at start-up with a message naming anything missing or doubled.
4. **`Game/<Class>Look.cs`** from the template, plus its `KitLook` line in `Game/ClassLooks.cs`, and an `L(WeaponId.X, ...)`
   line per weapon in `Game/WeaponLooks.cs` (held model, grip, arms/pauldrons, melee colour and rest pose). Per-class player
   fields (timers, buffs) go on `Player` in `Game.cs`, and in `SyncPlayer` (`GameNet.cs`) if clients draw them.
5. **Icons** in `PixelArt.cs`: the class card (`class_<name>`, named by `KitDef.Icon`) and one per 1st ability
   with no upgrade card of its name (named by its `AbilityDef.Icon`). Ultimates have none.
   **Upgrade cards** for the class (its 1st abilities' Rare cards, weapon or class cards) go in `Game.<Class>Cards`
   beside its abilities, added to `Upgrades.All`'s `Gather` (Docs/UpgradePools.md); an ability's or weapon's card is a static method
   `XCard()` in its own file, as are the minion (`XMinion()`) and the healing or burning ground (`XZone()`) it makes. Each needs its own picture, drawn in
   `Tools/CardArt/pics_<class>.py` (`Tools/CardArt/README.md`), which an ability with a card shows too.
6. **Check:** `Tools/SimTest/run.sh 1 1 classes` lists every missing piece (weapon cases, ability casts, icons, blurb,
   look). Then a sim test file for the class (`Tests/<Class>.cs`, see `Tests/Ninja.cs`), `run.sh 1 1 extra` and `aim`
   (every weapon's extra projectiles and range), a Boss Lab run (`run.sh 1 1 lab 5 2 3 D/<Name>/0`), previews
   (`KIT=<n> Tools/Preview/shot.sh <name> kitgrid`, `LOADOUT=...` in `lobby`), README.
   The loadout preview has to show what each ability does (`run.sh 1 1 showcaseabilities`): a line in `ShowcaseAbility.cs` if a bare press doesn't.

Things that already work for any class without edits: the lobby's class cards (they size themselves to
`Defs.KitCount`), saves and records (by name).
The lobby fits about 8 class cards in a row before they get too small.

## 3. Testing and previewing (no Unity in the cloud container)

- **Setup:** the cloud container may not have mono. Install it with
  `apt-get install -y mono-mcs mono-runtime libmono-system-core4.0-cil` (Pillow for previews is already there).
  Without mono, `check.sh` now fails with a clear message (exit 2); it used to print "OK" anyway.
- **Cell layouts:** edit them in the game (F1 > LABS > CELL EDITOR); SAVE in the Unity editor writes the edit straight into the code (`Core/CellLayouts.cs`, `HubLayouts.Generated.cs`, `CoreLayouts.cs`, via `LayoutFold.cs`), so builds have it; commit those files. In a build, SAVE writes `CellLayoutEdits.txt` (the save folder), which the game loads at start; to fold such a file into the code, put it in the project folder and SAVE in the editor. The editor's tabs: CELLS (the cell layouts, walls shared by every room; none ship since the clean slate (Docs/CleanSlate.md: the old ones in `Retired/`, loaded as test data by `Tools/SimTest/Tests/RetiredFixtures.cs`), the editor opens a blank starter cell; the SET row edits a cell's content sets and the TAGS row a set's tags (several at once), Docs/CellContentSets.md; SPIKES / SLOW / TURRET set a layout's traps by hand, `CellLayout.SetTraps` incl. still / sweeping / spinning lasers, PIT and ROUND pits, CHEST (anywhere) and the MIDDLE chest, ENEMY (`CellLayout.Spawns`); preview `CELLED=1 CEDTRAPS=1`, in a room `SETCELL=1`), ROOMS (hand-made rooms, `RoomDesigns.cs`, Docs/CellDesigner.md: a piece shape's slots take cells you pick, SLOTS or SETS, every room of a shape is one of its LIVE rooms (Docs/RoomTiers.md: tier I-III variants, preview `CEDTIER=1 CEDTIERDEMO=1`); saved to `RoomDesigns.txt`, folded into `RoomDesigns.Generated.cs`; preview `CEDTAB=1 CEDSHAPE=n CEDROOM=i CEDROOMS=<file>`; WHOLE ROOM draws a shape's cells as one canvas and SAVE TO ROOM cuts it into a set's cells, `RoomWhole.cs`, preview `CEDWHOLE=<shape>,demo`), HUB (the six hub floor plans, folded into `HubLayouts.Generated.cs`) and CORE (the ten core floor plans, thick or thin walls, folded into `CoreLayouts.cs`; the `corelayouts` suite checks the rules). Drafting fast (`CellGen.cs`): SELECT box picks with copy / paste, STAMP (CellStamps.txt), ROLL / REMIX, and 12 x 12 text drafts in `Docs/CellDrafts/*.txt` brought in by IMPORT; `Tools/CellEdits/sheet.sh <file>` renders a drafts file as a contact sheet (suite `cellgen`). TEST LAYOUT / TEST builds the cell, piece or hub plan in your current run (start a run first). Dev only: every machine in a game needs the same files.
- **UI Editor** (Docs/UiEditor.md): F1 > LABS > UI EDITOR. A screen reads its sizes, switches and words through `UiTune` by key (`TRect` / `NotePart` / `TCol` in `UiTuneDraw.cs` note where each part is drawn, for the handles) and draws your own elements with `DrawUiLayer("<screen>")`. To make a new screen editable: read its numbers through `TNum` / `TShow` / `TText` / `TRect` with a `<screen>.` prefix, call `DrawUiLayer` at the end of its draw, and add it to `UiEdScreens` (UiEditorUi.cs). SAVE writes `UiEdits.txt`; `python3 Tools/UiEdits/fold.py` bakes it into `Core/UiEdits.Generated.cs` (do it before committing; CI runs `--check`). Suite `uiedits`; preview `UIED=wc shot.sh x hud`, `UIED=<screen>,live`.
- **Per-tick garbage and distance tests:** to walk a copy of the enemies while they change, use `SnapEnemies()` / `SnapKeys(Players)` and `Free(list)` (`Core/Scratch.cs`), not `new List<Enemy>(Enemies.Values)`; for a one-off list, `enemyLists.Rent()` and `Return`. To compare a distance, use `a.CloserThan(b, r)` / `WithinReach` / `FartherThan` / `FartherOrAt` (`MathTypes.cs`) rather than `a.DistanceTo(b) < r` (no square root). Suite `scratch`.
- **Reference tables:** `Docs/Reference.md` (weapons, abilities, enemies, roles, classes) is generated from the definitions: after a balance or text change run `Tools/SimTest/run.sh 1 1 refdocwrite` and commit it; the `refdoc` suite fails when it is stale.
- **Compile check:** `Tools/CompileCheck/check.sh` (mono `mcs` + the Unity stubs in `Tools/Preview/Stubs.cs`, shared
  with the previews, RenderCheck and SoundCheck). If the game starts using a Unity member the stubs lack, add it there.
  Missing so far and avoided: `Mathf.Lerp`, `Mathf.Tan`, `Mathf.Approximately` (use `System.Math`).
  `check.sh -W` (run by CI) also fails on any compiler warning: the game compiles with none. A field only
  `Tools/Preview` sets (by reflection) gets `#pragma warning disable 0649` around it; `check.sh -w` lists them.
  `check.sh -r` (CI's `roslyn` job) compiles with Roslyn, the compiler Unity uses: `mcs` misses some errors that stop the
  game from starting in Unity (CS0165 on an `out var` read after a bool that tested it). Needs `apt-get install -y mono-devel`.
- **Sim tests:** `Tools/SimTest/run.sh <wave> <seconds> [suite]` builds `Program.cs` (shared helpers, the **`Suites`
  table** and `Main`) and `Tests/*.cs` (one file per system: `Match`, `Upgrades`, `Weapons`, `Abilities`, `Parry`,
  `Knight`, `Ninja`, `Hemomancer`, `Classes`, `Enemies`, `Bosses`, `Paths`, `BossLab`, `Reports`, `Music`). `run.sh list` prints every suite.
  - **Setup helpers** (`Program.cs`): `HostAs(new Session { ... }, port, bot, name, role, ...)`, `JoinAs(port, bot, name,
    role, ...)`, `WaitForGame(host, client, dt)`, `WaitForLobby(host, client)` and `PollBoth(host, client)`. Use them in
    new tests instead of writing the loops out. To loop over content, use the registries, not a typed-out list, so new
    entries are covered: `Defs.Bosses` (every boss fight; `Defs.BossParts` are the Reapers' second halves), `Classes.All`,
    `Defs.Weapons`, `Defs.Enemies`, `Upgrades.All`, `Modifiers.All`, `Paths.All`, `Hunts.All`, `Challenges.All`; and
    `FirstEnemy(d => ...)` / `HeavyFoe()` (Program.cs) for "some heavy" or "some boss" without naming one.
    Suites that cover every entry by themselves: `everyenemy` (each enemy type over the network), `lists` (each modifier,
    path, hunt, challenge room), `ultimates` (each class's ultimates), `stages` (each boss's stages, cycle, faction, relics).
    **Protocol guard** (`protocol`): `Golden/protocol.txt` keeps the version and a hash of the wire
    read/write lines (stream reads and writes, `NetSync` fields, the `Sync*`, `Write*` and `Read*` helper calls, and the `if`s, loops, early returns and consts that decide which run; `PROTOCOL=show` prints them); after a bump (or a change that sends nothing new) run `PROTOCOL=update run.sh 1 1 protocol`. Big systems span several files (`Weapons`, `WeaponsByKit`,
    `WeaponsSpecial`; `Bosses`, `BossesLate`, `BossMechanics`).
  - `run.sh 1 30` (or `core`) = the **core** match tests (~165 checks).
  - `run.sh 1 30 features` = the **feature** suite (~247 checks). `music` still works: it was its old name.
    **Run both before committing.** `run.sh 1 30 all` runs the two back to back.
  - `Tools/SimTest/extras.sh [k/n] [jobs]` = every pass/fail suite the two above skip (`ci_coverage.py --extras` works it out),
    each in its own process, built once, one per CPU at a time; `k/n` runs one shard. CI runs it as two shards beside
    `core` and `features`. A failing suite is run once more alone and reported as FLAKY if it then passes (a bug to fix).
    **A new suite needs no list**: every `Test(...)` whose tests aren't all in `FeatureTests` is an extra, worked out
    from `Program.cs` by `Tools/SimTest/ci_coverage.py --extras` (the hand-kept `CiExtras` list it replaced kept clashing
    between sessions, and 76 suites were once left out of it).
    `TIMES=1 run.sh ...` prints each test's time.
  - **In-memory network:** the suites set `NetPeer.Loopback` (Core/Net.cs): a host and its joiners in one process are
    wired together in memory, so a message sent is waiting on the receiver's next `Poll`, every time, and suites share
    no ports (they can run in parallel). Over real localhost TCP a busy CI machine sometimes hadn't delivered a message
    by the next `Poll`, which was the main cause of checks failing once and passing on a re-run. `SIMTEST_TCP=1` runs
    the old real-TCP way. Don't add `Thread.Sleep` waits for the network in new tests (`Nap` in Program.cs sleeps only over TCP).
  - **Writing tests that survive new content:** never name a class as the example of a content property ("the Healer
    Knight has one ultimate", "the Tank Hemomancer has three 1st abilities"): it breaks the day that class gets new
    content, which happened over and over in Nov 2026. Ask `Tools/SimTest/Content.cs` instead: `Content.RoleWithoutUlt(key)`,
    `RoleWithUlt`, `RoleWithWeapons(n)`, `RoleWithAbilityChoices(n)`, `RoleWithMore...Than(n)` (the first match in a fixed
    order, a failed check with a clear message when none), `Content.UltFallsBack(key)` / `WildUltFallsBack` /
    `ThreeAbilitiesFallBack()` for "a pick the class lacks falls back", and counts read from the data (`WeaponCount`,
    `AbilityCount`, `UltCount`, `TotalWeaponKeys`, `DpsFourthWeapons`, ...) instead of literal numbers or hand-kept
    exception lists. Checking a named weapon or ability's own place (the Twin Tessen is the Healer Ninja's 4th key) is fine.
    The `contentfuzz` suite (or `CONTENTFUZZ=1` before any suite) adds a fake 4th weapon, 4th 1st ability and an
    ultimate on a free key to every role and class (`Content.Fuzz`, keeping one free place of each kind) and runs the
    content tests: add a new table or lobby test to its list. Sweeps that fire every weapon or cast every ability
    (completeness, aim line, DPS table, `Docs/Reference.md`) fail under `CONTENTFUZZ=1` by design: the fakes have no code.
  - Single systems: `snapshot` (run snapshots, F6 / F7), `parry`, `aim`, `extra`, `knight`, `ninja`, `blood`, `bloodlash`, `paths`, `bazaar`, `bosses`,
    `warden`, `wardenbeat` (the Warden's countdown to his next volley, which his animated moves are timed by), `queenbeat` (the Hive Queen's, and which side her bombers take), `reaperbeat` (the Twin Reapers', and which way their spiral turns), `singbeat` (the Singularity's, and which way its spirals' streams leave), `colbeat` (the Colossus's, to its next blow), `duelbeat` (the Duelist's: thrust or fan, whose turn it is in the Masquerade, which way his spiral's streams leave, his parries), `lichbeat` (the Lich's, which way his storm's streams leave and his soul beam swings, when his dead rise), `heraldbeat` (the Storm Herald's, and his clock to the next strikes, rods, arcs and balls), `devourbeat` (the Devourer's, its clock to the next lunge, lob or jaws, and which way its spiral's streams leave), `eclipsebeat` (the Eclipse's, its moon's, its flashes, and which way its spirals' streams leave), `singularity`, `mastery`, `longrun` (the 100-wave Campaign), `bossschedule` (the boss schedules match the old formulas), `quickfights` (Quick Play boss fights with bots: each boss's fight length after waves 10/20/30), `quick` (Quick Play: its waves, boss, records, endless, room building with two bots, the tutorial; prints each boss's health after waves 10/20/30), `setpieces` (every boss's set piece: Quick Play's waves 5 and 10 of ten, a hunt's Elite nodes, steps 10 and 19), `bossgate` (the boss gate before a boss: holds the wave until everyone is in, bots walk in; the only suite with `Game.GatesOn`), `wardencycle` (its Warden wave lessons), `reapercult` (the Twin Reapers' faction: Bound Wraiths, Scythe Wraith, Lamplighter, Mourner), `checkpoints` (lives and retries), `classcards`, `showcase`, `ultimates`, `mods`, `cardids` (card ids over the network as 2 bytes), `offers` (every card offer reads the weapon), `cardfilters` (class and weapon-list cards), `classcardlists` (each class's card list), `hitfx` (hit flash and blast thinning), `nonshooters` (Fuse Runner, Hookman, Sapper), `turnkey` (the Warden faction's Turnkey: wave-3 debut, running, traps, Cell Doors), `aitrace` (every non-boss enemy alone for 12 s vs `Golden/aitrace.txt`, the enemy behaviour refactor's safety net, Docs/EnemyBehaviours.md; `AITRACE=update` rewrites it), ... Reports (numbers, no pass/fail):
    `ttk`, `lab`, `levels`, `bulletcount`, `simcost` (sim ms a frame, host and friend, through a Quick Play breach wave: `run.sh 1 1 simcost [secs] [boss] [wave]`), `survperf` (the same for Survival at the 60-enemy cap: `run.sh 1 1 survperf [secs] [start min]`), `wavemix` (each wave's share of shooters, melee and support), `dps`, `ultdps`, `balance` (each damage upgrade's worth per pick and full
    stack in a boss, pack and spread fight; see `Docs/UpgradeBalance.md`), `weaponaudit` (every weapon on one enemy, a boss, a pack and a crowd, with and without its Alt; `Docs/WeaponDamageAudit.md`), `upgradecov` (which weapon upgrades each
    weapon ignores, and each upgrade's damage gain), `laserdebug`. A new test: add it to its system's file, then to
    the `Suites` table (and to `FeatureTests` if it belongs in the feature suite; otherwise CI runs it with the extras by itself).
  - **Repeatable random rolls:** every test runs with its own seed (from the suite's name and the test's place in
    it) through `Game.SeedForTests`, so the game's random choices (enemy mixes, spawns, drops, bot decisions)
    come out the same each run. Rolls a game keeps off its own rng (the Expanding map's seed, the Warden's orbs,
    Quick Play's order, party bots) come from `Game.NewSideRandom()`, seeded the same way. `SEED=random` gives fresh
    rolls; `SEED=<n>` tries another fixed set (sweep a few to find seed-fragile checks); `ONLY=<i> run.sh 1 1 <suite>`
    runs just the suite's i-th test (from 0) with its usual seed; `PORTBASE=<n>` lets real-TCP runs go in parallel. The real game never seeds, so it stays random.
  - Formerly flaky checks, now steady under the seeds (each passed 4+ runs in a row in Oct 2026): perfect
    parry, extra projectiles, bullet budget, Barrier vs regular waves, Mirror Guard, Swarm Fields / Sniper Ridge
    mixes, fire warning, the session's "regeneration" entry. "Once broken, the parry stops blocking" used to wait
    for the Warden to fire; it now fires its own test shot. If one starts failing for every run, it's a real
    break (or that seed found an edge): check it with `SEED=random` a few times before blaming the seed.
  - **Test team:** `StartTeam(dt, wave)` (`Tests/Team.cs`, Docs/TestTeam.md): the default players for tests, three plain Good Soldier bots (Tank, DPS, Healer) that play the fight; `run.sh 1 1 teambosses` reports them against every boss.
  - **Bot benchmark:** `run.sh 1 1 botbench [runs] [wave] [skill] [trio | mix | seats]`: smart bots vs every boss on fixed seeds, one `SCORE` line to compare bot changes; its log of scores and the bot plan are in `Docs/BotAi.md`.
  - Boss Lab in Unity (watch bots fight any boss, take a seat over, debug overlay, graphs, heatmaps): README "Boss Lab", `Docs/BossLabWatch.md`; suite `labwatch`, previews `shot.sh x labsetup` / `x lab`.
  - Boss Lab batch from the CLI: `run.sh 1 1 lab <wave> <skill 1-3> <runs> <seat> [seat] [seat]`, seats like `T/K/1`
    (Tank Knight, second weapon; `M` = Elementalist, `U` = Summoner, `N` = Ninja, `B` = Hemomancer, or the start of
    any class's name, e.g. `D/Hemo/0`).
- **Visual effects check** (run by CI): `Tools/RenderCheck/juice.sh` drives the effects (`Game/Juice.cs`) through real frames and
  checks each one fires; the render check below runs with effects off. It also measures that no robed class's legs come out of its robe
  (`RobeCheck.cs`; `juice.sh robes` runs that alone and lists every role and move), and that what a player holds is sorted with their body
  (`HeldCheck.cs`; `juice.sh held`).
- **Sound check:** `Tools/SoundCheck/render.sh [prefix]` renders the synthesized sound effects whose names start with
  prefix (default `Boss`) from `SoundBank.cs` to `Tools/SoundCheck/out/*.wav`, so they can be heard (and their levels
  checked) without Unity; `TAKES=1` writes every take of a sound, not just the first.
- **Sound Forge:** open `Tools/SoundForge/index.html` in a browser: a three-layer synth (tone or noise, pitch glide,
  FM, envelope, swept filter, tremolo/flicker; drive, bit crush, a 5-band EQ over the sound's spectrum, echo,
  output volume; a seamless loop mode for hums) with presets and your own saved presets (browser storage, Export/Import JSON), that exports 44.1 kHz 16-bit WAVs named after a
  game sound (`ShotRifle.wav`, takes `ShotRifle_1.wav`...) for the sounds folder. `names.py` refreshes its name list
  from the `Sfx` enum; its settings JSON can be pasted to Claude to make a code recipe.
- **Render check:** `Tools/RenderCheck/check.sh [git-ref]` renders 16 fixed, seeded scenes (every enemy and minion
  type, each class's abilities and ultimate; four Ninja and three Hemomancer scenes, so every class's own shots are
  drawn; refs before the Ninja can't build it) with `DrawWorld`, in the working tree and at `git-ref` (default
  `HEAD`), and compares every GL triangle. `IDENTICAL` means nothing on screen changed: use it for any rendering
  refactor.
- **Cell Editor input check:** `Tools/Preview/cedcheck.sh` drives the real editor (`DrawCellEditor`) with mouse and key
  events through the Unity stubs and checks what they did (UNDO steps, Escape, unsaved cells kept, zoom, the hover ring,
  copy / paste, the ARENAS tab's SELECT on core, arena and hub plans, a boss arena's zoom, MIRROR's twins, the saved
  settings line, the list's scrollbar): "CEDCHECK ok (n checks)" or each failure and exit 1. Run it after touching the
  editor's canvases or keys (`Tools/Preview/ShotCedCheck.cs`; the stubs' `Event.Use()` marks an event Used, as Unity does).
- **Boss display check:** `Tools/Preview/scopecheck.sh` drags each Campaign boss round in the Game Mode page's display with mouse
  events (the left button, then the middle one), a frame at a time in the 3D view: it must stay the same boss and face the way it was
  dragged in every frame, with its portrait in the list beside it still; then turn on by itself at the right speed, and face you again
  when that's switched off. "SCOPECHECK ok" or each failure and exit 1 (50 s). Run it after touching the Game Mode page, the menu
  previews, their turntables (`PreviewTurn.cs`) or how a boss turns (`Tools/Preview/ShotScope.cs`).
- **Camera drag check:** `Tools/Preview/camdragcheck.sh` turns the run's camera with the middle button in the 3D view, a frame at a time:
  the pointer and you must stay put on the screen (in the middle, by a wall, in a corner, in a bigger boss arena), the view turn as far as
  the hand went, then glide to where the walls hold it. "CAMDRAG ok" or each failure and exit 1
  (10 s). Run it after touching the camera's turn, lean or follow (`Tools/Preview/ShotCamDrag.cs`).
- **Menu previews turned:** `PREVIEWTURN=<deg> Tools/Preview/shot.sh <name> <any menu mode>` renders every preview that far round its
  turntable (without it they face you), `PREVIEWSPIN=0` with the turntables switched off, `PREVIEWAT=<x>,<y>` with the pointer there.
- **The 3D view's shaders:** `GPU=1 VIEW=3d Tools/Preview/shot.sh <name> hud [wave secs players]`, then `python3 Tools/Preview/gpu.py <name>`: the frame as the
  graphics card draws it (the real `View.shader` and `Figures.shader`, on Mesa) against the processor's version, pixels apart, and `out/<name>-gpu.png` / `-cpu.png`; `-bloom.png` is as bright as the game shows it, so judge looks by that one (Docs/ViewGpu.md);
  in a menu mode (`lobby`, `cosmetics`...) the menu's 3D previews instead, with `gpu.py <name> -o` (
  needs `apt-get install glslang-tools spirv-cross libegl1 libgl1-mesa-dri`, `pip install moderngl numpy pillow`). `GPU=2`: models as triangles. A new model: `Tools/Models/check.py` says if it goes around the kit.
- **The lobby's loadout preview in the 3D view:** `Tools/Preview/stage.sh <out> <WeaponId>[:alt|:ability|:ult|:skin|:chicken] ...`: that weapon on the lobby's stage (or on the Look tab's skin stage), as the game plays it, a sheet each to
  `out/<out>-<WeaponId>.png` (`STAGEEVERY=1`: videos too; `STAGEFROM`, `STAGETO`, `STAGEZOOM`; `STAGENEAR=30 STAGETURN=180`: close on the player, from the front; `:ability2`, `:ult4`: another of its role's; needs what `gpu.py` needs). Look a reworked weapon over with it: a move that's off in menus shows its old one there.
- **The Soldier in the 3D view:** `Tools/Preview/soldier.sh "<name>|<Role>/<WeaponId>|<scene>|<aim=,zoom=,...>" ...`: a clip for each, through the real game (scenes `ready run fire movefire runfire reload dodge still cast:<AbilityId> castfire:<AbilityId> press:<AbilityId>`; `SHEET=9 ONLYSHEET=1`: sheets; needs what `gpu.py` needs).
- **The Spirit Chalk:** `Tools/Preview/chalkclip.sh <every> [fire] [lone] [alt]`: through the real game.
- **The reworked Calling weapons, for real:** `Tools/Preview/callclip.sh <every> <weapon>-<fire|alt> ...` (`siege`, `slug`, `flak`, `defib`, `nano`, `tether`, `spike`, `pod`, `mini`): through the real game, as a video and a sheet.
- **The Gore Mortar, for real:** `Tools/Preview/goreclip.sh <every> [fire] [alt]`: Three Shells and the Red Leap through the real game, as a video and a sheet.
- **The Implosion, for real:** `Tools/Preview/implodeclip.sh <every> [fire] [alt]`: Blood Moons and Dead Weight through the real game, as a video and a sheet.
- **The Honeybee Staff, for real:** `Tools/Preview/beeclip.sh <every> [fire] [gold]`: clicks on a bare floor; the spray, clicks on the honey and a harvest, through the real game, as a video and a sheet.
- **The Twin Blades in the 3D view:** `Tools/Preview/twin.sh <out> [<every>]`: the chain, Twin Fang and a parry mid-chain, through the real game, as videos (`SHEET=7 ONLYSHEET=1`: sheets; `TWINONLY="chain fang"`: only those; needs what `gpu.py` needs).
- **The Greatsword in the 3D view:** `Tools/Preview/great.sh <out> [<every>]`: the chain, Skewer and Hurl and a parry mid-chain, through the real game, as videos (`SHEET=6`: sheets too; `GREATONLY="chain skewer"`: only those; needs what `gpu.py` needs).
- **The Katana's 3D moves:** `Tools/Preview/katana.sh <out> [<every>[,<from>,<to>]]`: the combo, the parry cancel and the dash on three grunts as a video and a sheet (`ONLYSHEET=1` for
  the sheet alone, `KATANAZOOM`, `CROP`; it lists the rest).
- **The Ninja's 3D moves:** `Tools/Preview/ninja.sh <every> <name>=<show> ...` (`stand: run: dodge: move:` a role, `fire: alt:` a weapon, `cast:` an ability): each played in the real game, as a video and a sheet (`NJZOOM`, `NJAIM`, `NJAT`, `NJSEAT=mate`, `CROP`). `NJKIT=Knight`: the same for the Knight (`Docs/KnightMoves3D.md`), or any class; `NJFOLLOW=1`: the camera goes with it; `NJSPOTS="90,0;166,-22"`: grunts there (px from you; `NJFOE=Warden`: that enemy instead), `NJFREE=1`: they stay where they're knocked.
- **Any other weapon as a clip:** `NJKIT=<Kit> ninja.sh <every>,<from>,<to> <name>=fire:<WeaponId>` (or `alt:`). A rework's mockup is deleted once it's built; what the ones still waiting share is in `ShotMockKit.cs`. Getting a deleted one back: `Docs/Reference/README.md`.
- **How a clip shakes:** `ninja.sh` shows the game's own shake and hit-stop (`NJSTILL=1`: a still camera); `NJFEEL=1` also writes `out/nj-<name>.feel`, a line a frame: the hit-stop left and
  how far the picture is off. A mock clip for a new move must shake through `ClipFeel.cs` (`ClipBlow`, `Recoil`) and use the numbers the game will, not a camera shake of its own, or the game won't feel like the clip that was picked.
- **Enemy shots in a `ninja.sh` clip:** `NJSHOTS="<from>-<to>/<every>"` fires one at the player from ahead every so many frames (the Bulwark Barrier's Brace: `NJKIT=Knight NJSHOTS="10-70/5" NJKEYS="alt 6-76" ./ninja.sh 1,0,150 rep=alt:BulwarkBarrier`).
- **The Bo Staff's moves:** `Tools/Preview/bomock.sh <every> <name>=<move>[+<move>...] ...`: moves played one after another by the game, as a video and a sheet; the move ids and the `BO*` settings (aim, a turn mid-move, zoom) are in its header (`Docs/BoStaffRework.md`).
- **Living Bolt:** `Tools/Preview/boltclip.sh <every> [pack] [boss] [friend] [plain]`: the real game, each as a video and a sheet.
- **The Sanguine Orb, for real:** `Tools/Preview/sangclip.sh <every> [fire] [alt]`: Blood Volley and the Crimson Maw through the real game, as a video and a sheet.
- **The Spirit Fan, for real:** `Tools/Preview/fanclip.sh <every> [fire] [alt]`: Updraft and the Great Fan through the real game, as a video and a sheet.
- **The Hive Censer:** `Tools/Preview/hiveclip.sh <every>`: through the real game.
- **The Wisp Lantern:** `Tools/Preview/wispclip.sh <every> [fire] [alt]`: through the real game.
- **Chain Light in the game:** `Tools/Preview/chainclip.sh <every> [fire] [alt]`: Live Chain and the Chain Wheel played through the real game (`ShotChain.cs`), as a video and a sheet.
- **The Imp Caller:** `NJKIT=Summoner NJFREE=1 NJKEYS="fire 60-64 75-79 90-94 150-182" ./ninja.sh 2,55,250 imps=fire:ImpCaller` and `NJKEYS="alt 60-200" ... imps=alt:ImpCaller`.
- **The Vein Tether:** `Tools/Preview/veinclip.sh <every> [fire] [alt] [boss]`: the real game, each as a video and a sheet.
- **The Leech Tendrils:** `Tools/Preview/leechclip.sh <every> [fire] [alt] [lone] [boss]`: the real game, each as a video and a sheet.
- **The Nunchaku's moves as clips:** `Tools/Preview/nunmock.sh <every> <name>=<move>[+<move>...] ...`: a move, or moves chained at the game's pace, as a video and a sheet; the move ids are in its header.
- **The Blood Blast's rework mockups:** `Tools/Preview/blastmock.sh <every>[,<from>,<to>] <clip> ...` (`today`: the built weapon played by the game; `chain a-wyrm a-letting a-maw a-tide show-wyrm c-<move>`: the mockup): `Docs/BloodBlastRework.md`.
- **The Blood Wall's rework mockups:** the same `blastmock.sh` with `w-fall w-thorns` (`Docs/BloodWallRework.md`); the game has `w-fall`: `CASTFREE=1 CASTFOE=Crawler CASTTO=7 Tools/Preview/cast.sh <out> a:BloodWall`.
- **The Blood Totem as a clip:** `Tools/Preview/totemmock.sh <every> today` (played by the game; `TOTEMENDS=1`: a 4th bursts the 1st, then they run out). Its mockups, `totem-idol totem-hands`: first `cd Tools/Blender; QUICK=1 .venv/bin/python totem_looks.py ../Preview/out/totem TotemIdol`: `Docs/BloodTotemRework.md`.
- **The Embolus Spears, for real:** `Tools/Preview/emclip.sh <every> [fire] [alt]`: the chain and the Great Embolus through the real game, as a video and a sheet.
- **The Blood Golem, played by the game:** `Tools/Preview/golemclip.sh <every> pack|boss|friend|plain`: `Docs/BloodGolemRework.md`.
- **The Blood Lash (built) and its mockups:** `Tools/Preview/lashmock.sh <every>[,<from>,<to>] <clip> ...` (`chain a-thousand c-<move>`, and `today`, `today-alt`, the built ones played by the game): `Docs/BloodLashRework.md`.
- **The Nodachi's moves as clips:** `Tools/Preview/nodmock.sh <every> <name>=<move>[+<move>...] ...`: a move, or moves chained at the game's pace, as a video and a sheet, and the two stance changes that weren't picked; the move ids are in its header (`Docs/NodachiRework.md`).
- **The Wolf Whistle:** `Tools/Preview/wolfclip.sh <every> [sweep] [one] [alt]`: through the real game.
- **Pick pages:** `python3 Tools/PickPage/build.py <spec.json>` turns rendered clips or stills into the owner's comment-and-pick page (a chain builder for combo weapons); `node Tools/PickPage/check.js` checks it in a browser. `Tools/PickPage/README.md`.
- **The Acupuncture Needles:** `Tools/Preview/needleclip.sh <every> [fire] [mate] [alt]`: the real game, each as a video and a sheet.
- **The Needle Swarm:** `Tools/Preview/swarmclip.sh <every> [fire] [alt]`: the real game, each as a video and a sheet.
- **The Transfusion Darts:** `Tools/Preview/dartclip.sh <every> [fire] [mate] [alt]`: the real game, each as a video and a sheet.
- **The Barrier's rework mockups:** `Tools/Preview/barriermock.sh <every>[,<from>,<to>] <id> ...` (`today payback toss ball lockup spread`): each as a video and a sheet; only Payback is in the game (`Docs/BarrierRework.md`).
- **The Calling weapons' rework mockups:** `Tools/Preview/callmock.sh <every> <weapon>-<today|a|b> ...` (`siege slug flak defib nano tether spike pod mini`): each as a video and a sheet; the picked ones are built, the rest are not in the game (`Docs/CallingWeaponsRework.md`).
- **The Deployable Cover:** `CROP=1080x608 Tools/Preview/soldier.sh "rampart|Tank/Scattergun|cover|total=200,side=130,zoom=2.5,aim=0"` (a row up, then marched on twice); among walls, `COVER=2.2 COVERWALL=1 COVERAT=560,420,-90` with the 3D view's shot above.
- **The DPS Soldier's abilities:** `Tools/Preview/strike.sh x PoisonDart Airstrike Claymore TacticalVest` (a sheet each; `SCEVERY=2` a video; `REDUCED=1`, `SCPLAIN=1` the calmer looks).
- **The Healer Soldier's abilities:** `Tools/Preview/medic.sh x MendPulse Medkit Adrenaline DecoyDummy` (a sheet each; `HCEVERY=2` a video; `HCZOOM=3.6 CROP=640x560` close up; `HCWALK=<s>` walking off, `HCSOLO=1` alone).
- **The Healer Soldier's rework mockups:** `Tools/Preview/healmock.sh <every>[,<from>,<to>] <id> ...` (`paddles vitals wraps needle highfive redline crab pills volley tubeman swell surprise`; the second round: `boosters heartbeat mainline popup siren wobbler`): each as a video and a sheet; none is in the game (`Docs/HealerSoldierRework.md`).
- **The card abilities' rework mockups:** the same `healmock.sh` with `livewire doors redhot sidearms quake thunderclap pinwheel pocketstar suitcase gundog taser cuffs sting swarm moon pair fists haul encore curtain ribcage grip javelins strikes maw belly blacksun nightcloak` (`Docs/CardAbilityRework.md`). The built ones, on any class's weapon: `soldier.sh` with `press:<AbilityId>` (the real key press), `foes=<px>` for a crowd and `shots=1` for enemy fire.
- **Exsanguinate:** `Tools/Preview/exsmock.sh <every>[,<from>,<to>] today`, played by the game (`XSFOES=<n>`: fewer enemies, 0 nobody); its rework's mockups: `whirlpool gallows` (`Docs/ExsanguinateRework.md`).
- **The Blood Ravager as a clip:** `Tools/Preview/ravagermock.sh <every>[,<from>,<to>] today`, played by the game; its rework's mockups: `widow`, and `scythes` after `Tools/Blender/.venv/bin/python Tools/Blender/ravager_looks.py Tools/Preview/out/ravager` (`Docs/BloodRavagerRework.md`).
- **Lightning Rod:** `Tools/Preview/rodmock.sh <every>[,<from>,<to>] today` plays the game's among shooting enemies (env `RODZOOM`, `RODX`, `RODY`, `RODSHOTS`, `RODWALK`, `RODBEHIND=1`, `RODMASTER=1`, `RODFX=0`, `RODCOST=1`, `RODLABEL=1`, `REDUCED=1`); `drums` is the look that wasn't picked, its model first: `cd Tools/Blender; QUICK=1 .venv/bin/python rod_looks.py ../Preview/out/rod/Assets/Resources/Models`.
- **Sacrificial Ritual:** `Tools/Preview/sacmock.sh <every>[,<from>,<to>] today` plays the game's (env `SACWEAPON`, `SACFOLLOW=0` stays on the body, `SACFX=0`, `SACZOOM`); `fiend` is the look that wasn't picked, its model first: `cd Tools/Blender; QUICK=1 .venv/bin/python rite_looks.py ../Preview/out/rite/Assets/Resources/Models`.
- **The Vein Tithe (the Open Heart), through the real game:** `CASTAROUND=1 CASTPRESS=3.4 CASTAIM=0 CASTZOOM=2.4 CASTTO=5.6 CASTEVERY=8 CROP=1120x620 SHEET=6 cast.sh x a:VeinTithe` (`CASTAROUND=<n>`: that many enemies, 8 at the least; `CASTPRESS=<s>`: the key again).
- **Rescue Hounds' mockup** (to take Hazard Foam's place): `Tools/Preview/houndmock.sh <every>[,<from>,<to>] hounds model` (`HHZOOM`, `HHLABEL=1`), the dog's model first: `cd Tools/Blender; .venv/bin/python hound_looks.py ../Preview/out/hound`: `Docs/RescueHounds.md`.
- **Aeroaegis, for real:** `Tools/Preview/aeroclip.sh <every>[,<from>,<to>] [self] [ally] [mastered] [break]`: shot at and rushed, through the real game, as a video and a sheet (`AEROGUN=<WeaponId>`, `AEROZOOM`, `AEROLABEL=1`, `REDUCED=1`).
- **The Blood Shell, for real:** `Tools/Preview/shellclip.sh <every> [burst] [drop] [walk]`: shot at till it bursts, let go, walked about in, through the real game, as a video and a sheet (`SHELLGUN=<WeaponId>`, `SHELLFROM`/`SHELLTO`).
- **Crimson Harvest, for real:** `Tools/Preview/harvestclip.sh <every> [play] [play-close]`: cast at a pack, held, thrown, through the real game, as a video and a sheet (`HARVESTFOES=<n>`, `HARVESTFROM`/`HARVESTTO`, `HARVESTDOWN=<s>`: its owner goes down, `HARVESTCOST=1`: ms a frame). Its looks' mockups: `harvestmock.sh <every> [burst] [rose] [burst-close] [rose-close]` (`Docs/CrimsonHarvestLooks.md`).
- **Flood, for real:** `Tools/Preview/floodmock.sh <every> [today] [today-close]`, as a video and a sheet; `swell` is the look that wasn't picked (`Docs/FloodRework.md`). A still: `FLOOD=<s since the press> shot.sh x hud`.
- **Flame Wall as clips:** `Tools/Preview/firemock.sh <every>[,<from>,<to>] wall`, or `serpent`, the mockup that wasn't picked, (`FWZOOM`, `FWAIM`, `FWCAM`, `FWLABEL=1`), the serpent's model first: `cd Tools/Blender; QUICK=1 .venv/bin/python flamewall_looks.py ../Preview/out/fire`: `Docs/FlameWallRework.md`.
- **The Bulldoze:** `soldier.sh "bz|Tank/Scattergun|bull|total=160,side=190,up=10,zoom=2.3,tilt=40"` (`follow=1`: the camera goes with it).
- **The Thug's throw and charge:** `Tools/Preview/thugclip.sh <every>[,<from>,<to>] <toss|rush> ...`: the real rules and drawing, each as a video and a sheet.
- **The Arc Knuckles' 3D moves:** `Tools/Preview/knuckles.sh <every> <show> ...` (`combo chain air heavy counter hang`): each played in the real game, as a video and a sheet (`ONLYSHEET=1`, `KNZOOM`, `KNAIM`, `KNAT`, `CROP`).
- **The Elementalist's casting in the 3D view:** `Tools/Preview/cast.sh <out> <WeaponId>[:tap|:alt|:althold] a:<AbilityId> ...`: each close up through the real game, a sheet each (`CASTEVERY=2`: a video too; `CASTZOOM`, `CASTAIM`, `CASTWALK=1`,
  `REDUCED=1`; needs what `gpu.py` needs). `CASTSTAT=1` measures how far the hands and body go instead (`ShotCast.cs`).
- **Hands showing through a weapon:** `Tools/Preview/grips.sh [<WeaponId>[:tap|:alt|:althold] ...]` (none: every weapon, tap and Alt, about 6 minutes): % of each fist buried in
  the grip and of the weapon in the body (`grips.py` explains the numbers). Over about 15% the knuckles poke through: open the fist in `WpWide` (`ReadyStance.cs`), or make the grip thinner.
- **Ground slams:** `Tools/Preview/slams.sh <every> <frames> [<WeaponId> ...]`: each weapon's slam and the ground rippling under it, as a sheet and a video (`ONLYSHEET=1`, `REDUCED=1`); no weapons: all 18.
- **The Mender's Bow's other looks:** `python Tools/Blender/weapon_bow_looks.py <folder>` (needs `bpy`), then `Tools/Preview/bowlooks.sh <folder> [<look> ...]`: each at rest, drawn, from the front and in play (`now`: today's).
- **The Twin Tessen's moves as clips:** `Tools/Preview/tesmock.sh <every> <name>=<move>[+<move>...] ...`: a move, or moves chained, as a video and a sheet in the 3D view: the game's own (`t1`-`t5`, `dance`) and the rework's spares, which aren't in the game (`Docs/TessenRework.md`).
- **The Guard fighting you:** `Tools/Preview/guardfight.sh <every> string|sergeant|bat|bats ...`: its string and its bat by the game's own rules, videos and sheets (settings in its header).
- **The parry shields:** `Tools/Preview/parrymock.sh <look> ...` (a class's name in small letters, `soldier`, `knight`, ...: the game's own shield for it, a shorter show; `buckler hex fan deflect`: older mockups): raised, four blocks, a perfect parry, broken, then two bursts blocked (from 5.4 s) and one sent back (7.6 s), as videos, or with `SHEET=4 EVERY=26` a sheet of frames (`PMFRAMES=42,166`: only those; `PMWHO=<WeaponId>`).
- **The Orbital Laser in the 3D view:** `Tools/Preview/orbital.sh <out> <s>,<s>,...` (a sheet at those times since its cast) or `<from>:<to>:<fps>` (a video too), through the real game; `ORBCAP=1` mastered,
  `ORBROOM=1` the run's own crates, `WALLBOSS=<boss>` its arena, `REDUCED=1`. From above: `VIEW=top ORBITAL=<s> shot.sh x hud`.
- **Finisher camera:** `Tools/Preview/finisher.sh <out> wave|<EnemyType> [<frames a second>]`: a wave's last kill or a boss's fall, without the camera move and with it side by side, to `out/<out>.mp4` (needs what `gpu.py` needs, plus ffmpeg).
- **Light on figures:** `FIGSHOW=blast|beam FIGLIGHT=<strength, 0: none> GPU=1 VIEW=3d ZOOM=5.5 CAMAT=870,400 Tools/Preview/shot.sh <name> hud 3 0.5 2`, then `gpu.py <name> -o`.
- **Walking:** `Tools/Preview/walk.sh <out> [<class>/<role>[/<WeaponId>] | <EnemyType>,...] [<every>[,<from>,<to>]]`: a player running, strafing, backing off, stopping, turning and running a circle in
  the 3D view (or enemies walking) as a video and a sheet; `WALKTILT=78 WALKZOOM=6` is close up from the side, to see the feet (`ONLYSHEET=1`, `CROP` up to 1280x720).
- **An enemy's attack:** `Tools/Preview/foeclip.sh <out> <EnemyType>,<seconds>[,<every>[,<how far you stand>]]`: one enemy attacking you for real in the 3D view, its shots and all, to
  `out/<out>.png` (`ANIM=1`: a looping `out/<out>-r0.webp`; `ZOOM`, `FOETURN=<deg>`, `BASICOLD=1`; needs what `gpu.py` needs).
- **Arms through the body:** `Tools/Preview/arms.sh [<WeaponId> ...]` (all: 2 minutes): every weapon standing, firing, on its Alt, firing after its Alt (`both`: the other stance) and walking, how deep an arm goes into its own chest or head and for how many
  frames, elbows that snap, and for melee how long the weapon itself cuts through; `ARMSHOW=<from>,<to>,<every> ARMPART=fire` for its frames (needs what `gpu.py` needs). Run it after any weapon, move or cast rework.
- **A melee weapon's swing:** `Tools/Preview/melee.sh <out> <WeaponId>,<from>,<to>,<every> ["<label>=<step>,<flinch>,<kill 0-2>[,<flow 0-1>]" ...]`: its real swings on three enemies in the 3D view,
  a row of frames per look to `out/<out>.png` (`MELEEHP=10`: they die; `ANIM=1`: a looping `.webp` a row too; needs what `gpu.py` needs).
  (`KEEP=1` keeps every frame, `NOBUILD=1` skips the compile).
- **Flicker (z-fighting):** `Tools/Preview/flicker.sh [Weapon ...]` (30 s for all): every held weapon and its player close up in the 3D view, standing, running and firing; counts the pixels where
  two surfaces are at one depth and look different, worst first (`out/flicker/all.tsv`), with pictures of them in magenta (needs what `gpu.py` needs; Docs/ViewGpu.md).
- **The 3D view's effects:** `python3 Tools/Preview/fxaudit.py cast|fire|alt|fx|all [<sheet>]` (or a list of your own, `ShotFxAudit.cs`) draws every ability, weapon and effect (`indicators.txt`: every weapon's meters, charges and pips; `enemyclocks.txt`: the enemies' and bosses' clocks; `rings.txt`: every other ring; `zones.txt`: every warning on the floor) by itself as the
  graphics card does, a labelled sheet per 24 to `out/<sheet>-1.png`, and `out/<sheet>.tsv`: how much of each effect lies on the floor (1: flat). A line's last field can play on first, follow a minion, walk or change the weapon (`warm=2;follow=Wolf;walk=90`). Look a new effect over with it (Docs/Views.md, "Effects"; needs what `gpu.py` needs).
- **The 3D desk:** `Tools/Preview/desk3d.sh <name> [open|hue|load,<s>|eject,<s>]` draws Who's playing?'s real 3D scene: `ShotDesk.cs` has the game
  build and tick it (the stubs keep objects, meshes and materials while `GameObject.Real` is on), `desk3d.js` draws it in Chromium with the
  game's own `Desk.shader` and `DeskLights.shader` (compiled from the files, so a mistake in them shows), the menu goes over it.
  `DESKHUE=.9 DESKMOUSE=.8,.4 DESKCLICK=1 DESKKEY=ENTER DESKDISKS=1`; `DESKPLAIN=1` the desk built in code (Unity's own shaders only roughly).
- **Every UI screen at once:** `Tools/Preview/uishots.sh` builds the preview once and renders each screen listed in
  `Tools/Preview/ui-screens.txt` (main menu, Play picker, Who's playing, profile, Look, Records, settings sections,
  lobby tabs, lobby Esc menu, HUD, Tab, pause, wave cleared, picker, paths, shop, game over, victory; about 30) in
  parallel to `Tools/Preview/out/ui/<name>.png`, plus `sheet.png` (all of them, labelled). Names after it render only
  screens starting with those (`uishots.sh lobby- menu`). `-r <git-ref>` also renders the same screens at that commit
  and prints which are unchanged (pixel-identical) and which changed, with `compare.png` showing the changed ones side
  by side (ref left, now right). Shots are repeatable: the preview seeds the game's and Juice's random rolls
  (`Game.SeedForTests(1)`; `RANDOM=1` turns it off) and dates its made-up saves from `Shot.Now`, a fixed time. Screens with
  several players differ a little from run to run (real network timing); they're marked `NOISY=1` in the list and
  reported apart, to check by eye. Use it for UI redesigns: `-r HEAD` before committing a refactor that should look the
  same. About 80 s for all, about 3 min with `-r`.
- **Variant sheet:** `Tools/Preview/variants.sh <name> <mode> [wave secs players] VAR=a,b,c [VAR2=x,y]` renders every
  combination of the listed env-flag values (or `WAVE`/`SECS`/`PLAYERS`) in parallel and lays them out as a labelled
  grid, `Tools/Preview/out/<name>.png`. Values split on `|` when they hold commas (`MOUSE=100,200|300,400`). `CROP=x,y,w,h`
  zooms on a part of the screen, `SCALE`, `COLS`. Use it to offer the owner looks to choose from.
- **Build round cost:** `EXPANDVOTE=0 GRID=1 GRIDCARDS=tett:combat,tetl,tril,domino,mono PERFBUILD=200 Tools/Preview/shot.sh x hud 7 1 1`
  (`ShotPerfBuild.cs`): ms, corners and garbage a frame before and after pieces are placed, in the break after and in the next wave;
  `PERFPLACE=0` places nothing, to compare.
- **Draw cost (lag):** `PERFRUN=70[,boss] PERFIDLE=50 Tools/Preview/shot.sh <name> hud 7 1 2` (`ShotPerf.cs`) plays a Quick
  Play breach wave (default the Twin Reapers' cult, two rooms built) with the bots standing still `PERFIDLE` s so a crowd
  builds, drawing every frame; every 2 s it prints enemies, particles, GL vertices a frame and draw ms, plus the top
  vertex sources of one traced frame (`GL.Trace` in `Stubs.cs`), and the garbage a frame makes (drawing, and the host's sim at the end:
  keep both near zero, a GC pause is a hitch). Every vertex still costs CPU, so the
  vertex count is what to cut (`OffScreen`, `SegsFor`, `CrowdTol` in `WorldRenderer.cs`; `PartCrowd` in `Juice.cs`; round-ended
  limbs use half discs, `Cap`/`HalfDisc` in `WardenLook.cs`). One frame: `CROWD=<n>` (a mob round you) with `VTXTRACE=1`. `PERFMAP=<n>`: on a grown
  map (the grid core and n pieces). Its stdout goes to `/dev/null` in `shot.sh`: run `mono shot.exe` in `Tools/Preview/out`.
  Its draw ms counts the one traced frame every 2 s out (a traced frame is many times slower). Each vertex is put on screen
  (`Px`) once where it can be: `Quad` projects its 4 corners once, `SpillBand` its shared corners; what scales with the map
  (walls, room floors, the fog veil) is cut to the follow camera's view (`WallView`/`WallSeen` in `LayoutLook.cs`).
  `PERFGPU=1` draws it as it goes to the graphics card, as the game does, and prints a `FIGHT` line (draw ms p50, p95, p99, garbage,
  corners and draws a frame) and each model read on the way with that frame's ms. Use it, not the vertex trace, to compare two commits.
- **Cost of one weapon, ability or enemy:** `COSTAUDIT=0/1,FrostLance,a:Blizzard,e:Shade COSTSECS=3 mono shot.exe x 7 1 1 hud` in `Tools/Preview/out`
  (`ShotAudit.cs`), against the same 24 enemies with nothing used (`idle`); no ids: all of them, `<shard>/<shards>` to split the work; `COSTFOES=1`: 24
  of each enemy; `COSTN=<n>` how many, `COSTZOOM=<zoom>`, `COSTREC=<name>` each one's last frame as `<name>-<job>.gpu` for `gpu.py`, to compare two commits' looks; `COSTALT=10`: a weapon's Alt alone, pressed every 10 s, with a line for each moment after the press (which part of it lags). What it costs is mostly the corners it sends: about 0.13 ms a thousand in the preview tools.
- **UI cost:** `UIPERF=200 Tools/Preview/shot.sh <name> <hud|pause|menu|lobby> 7 4 2` (`ShotPerf.cs`) runs that screen's own
  frame 200 times (OnPostRender, OnGUI's Repaint, the lobby's loadout preview) with the stubs recording nothing (`GUI.Quiet`)
  and prints each part's ms and garbage a frame. Text drawn every frame: numbers through `NumText.Of`, keys made once.
- **Sim cost on a big map (lag):** `run.sh 1 1 breachcrowd [secs] [wave]` (`Tests/BreachCrowd.cs`) plays a Warden breach wave
  with timed spawning on a six-breach map, bots fighting: alive enemies by type and host ms a frame. Enemy steering
  (`SteerDir`, `GoalCosts` in `LayoutRules.cs`) was the cost there; `SolidGrid.cs` keeps its line tests to nearby walls.
  A map change's corner graph (`GraphFor`, ~1M corner pairs on a grown map) was a 100-250 ms freeze: now a plan with the same
  corners and walls reuses the last graph (`graphMemo`), a gate plan derives from its base (`AddedWalls`), and a new big map
  builds `RouteSlice` pairs a tick while steering keeps to the last map (`RoutedLayout`, suite `routebuild`). To find a hitch,
  wrap `HostTick`'s calls in a scratch copy with Stopwatch sums and print the frames over 20 ms.
- **GIF clips:** `Tools/Preview/clip.sh <name> <mode> [wave secs players]` keeps the run running after the shot
  (`CLIP=<frames>` in `ShotClip.cs`; `FRAMES=30`, `CLIPSTEP=3` fixed steps a frame = 20 fps, `CLIPHURT=1`), or with
  `VAR=from:to:step` draws one frame per value of a scene's time flag (`CASTT`, `THRUST`, `KDT`, ...). Writes
  `out/<name>.gif` and `out/<name>-strip.png` (six frames). About 3 s a frame on 4 cores; `CROP` keeps GIFs small.
- **Boss attack videos:** `Tools/Preview/bossclip.sh <boss> [turn ...]` makes `out/<boss>-attacks.mp4`: each attack of a boss's as a captioned
  clip of a live fight in the 3D view (bots playing, kept alive; the boss's health held in the attack's phase), drawn with the real shaders like
  `gpu.py` (same installs, plus ffmpeg); a minute of video takes about 12 on 4 cores. `BOARD=1` (1 to 4 minutes) makes `out/<boss>-board.png` instead, a frame a second of each attack, to choose settings with;
  `bossclip.sh <boss> list` prints its turns. Titles, times and camera per clip go in `Tools/Preview/bossclips/<boss>.txt` (the Warden has one);
  without it, every turn, 3 to 7 s each. The settings (`zoom`, `mid`, `nofire`, ...) are at the top of `ShotBossClip.cs`.
- **Boss gate:** `GATEBOSS=<boss> Tools/Preview/gateclip.py <name> clip` makes `out/<name>.mp4`, the gate opening, filling and
  taking three players (same installs as `bossclip.sh`; about a minute); `... <name> shots 0.6:2:1:0` makes stills instead (`fill:players in:open:taking them`, comma-separated).
  Build `out/shot.exe` first with any `shot.sh` run. `WALLBOSS=<boss>` lays that boss's arena round it. `GATELOOK=old|0|2|3|4` draws the circle it was before the hologram, or a look that wasn't picked (`ShotGateMock.cs`).
- **Mystery door looks:** `Tools/Preview/doorlooks.py . <name> shots now:2:0:-1:0:2.6:62:92:22` (from the repo's root) makes `out/<name>-0.png` and `... clip now:2:24:1.9` makes `out/<name>.mp4`,
  you walking up and it opening. `now` is the game's; for the ones that weren't picked (`vault`, `chained`, `blocks`, `keeper`, `signal`, `hblocks`, `hkeeper`) build the models with
  `Tools/Blender/.venv/bin/python Tools/Blender/mystery_door_looks.py <folder>` (and `mystery_door_holo.py`, those in light) and give that folder in place of `.`; `DOORHOLO=1` puts them in the arena as a run begins, a hologram. The settings are at the bottom of `ShotDoorMock.cs`. Build `out/shot.exe` first with any `shot.sh` run.
- **Squad portal and Data Gate:** `Tools/Preview/portalclip.py <name> shots squad:now:out:0.4,data:now:gather:0.6` makes `out/<name>-0.png`, `-1.png` (`<kind>:<look>:<state>:<how far 0-1>`; a squad's
  `load`, `out`, `shut`, `seal`; the gate's `locked`, `open`, `gather`, `join`), and `... clip squad:now:24` makes `out/<name>.mp4`, its whole life. `now` is the game's; `ring`, `loader`, `servers` and `arch` weren't picked
  (`ShotPortalMock.cs`). `BIG=1`: twice the size. Build `out/shot.exe` first with any `shot.sh` run.
- **Balance grid:** `Tools/BalanceGrid/grid.sh [waves=10,20,30] [runs=2] [roles=DTH] [skill=2] [classes]` runs the
  `grid` report (`Tests/BalanceGrid.cs`: each role, class and weapon fights each listed boss in the Boss Lab, through
  `LabFight`) on every core (`GRIDSHARD`, `PORTBASE`), writes `out/grid.csv` and draws `out/grid.png`: win rate, fight time
  and the seat's boss DPS per cell, coloured by `METRIC=wins|dps|time` (dps and time against the role's median), plus
  the biggest DPS outliers. `GRIDTEAM=auto` (default) gives every row the same two partners (Soldier Tank / Soldier
  DPS / Elementalist Healer for the other roles); `GRIDTEAM=` fights alone. 330 fights (three bosses, two runs) take ~3 min.
- **Screenshots without Unity:** `Tools/Preview/shot.sh <name> <mode>` → `Tools/Preview/out/<name>.png`, in the 3D view as
  the game is by default (`VIEW=top`: Top-down, with the menus' previews flat). The arena's
  triangles are drawn like the GPU (`Tools/Preview/raster.py`: colour blended across each triangle, alpha blending, the
  glow pass adding light, 2x supersampled; about 7 s); `FAST=1` gives the old quick look (each triangle flat in its
  first vertex's colour, no glow), which can't show gradients or glows, so don't judge effects with it. Text is drawn
  in the game's own fonts (VT323 for the CRT text, Rajdhani for all other text: `Resources.Load<Font>` in the stubs returns a named
  font, `TextW` measures with its width table, `shot.py` draws with `Assets/Resources/Fonts`); unstyled labels stay
  Arial (Liberation Sans). `SHOTW=<WeaponId>` fires that weapon three times (shots at 0.06 / 0.18 / 0.3 s) for comparing shot looks with
  `Docs/Mockups/projectiles.html`. `LINEAR=1` shows
  how a Linear-colour-space project would draw it (washed out); the game is meant for **Gamma** (see below). Modes: `hud`,
  `tab`, `picker`, `dev`, `lobby`, `menu`, `bg` (with
  `BG=0..9`), `pause`, `kitgrid`, `legendary`, ... Path flags: `PATHOFFER=1|2|3|4` (the choice screen with each pair
  of paths), `PATHON=<PathId number>` (in-arena look of that path; 8 = Fogbound, 9 = Narrow Pass), `PATCHES=1` (sample
  fire/pools). Others: `LOBBYTAB=n` (lobby tab, e.g. Modifiers), `BOTS=1|edit` (a bot in Aleon's seat; `edit` also opens its loadout), 
  `DEVSIDE=1` / `DEVSHEET=4..7` / `DEVWIN=x,y,w,h` / `DEVFOLD=1` / `DEVFADE=<0-1>` (F1 dock (window: place, folded, AUTO HIDE faded that far in): stat editor, sheet: upgrades, enemies, snapshots, gadgets, chests and relics; `SPAWNERMODE=1` the enemy sheet's Spawner row), `DEVSPAWNER=1` (two dev spawner pads in the world), `SHOCK=<s>` (the Shockwave ability that long after the cast, played through the game; `SHOCKCAP=1` mastered), `HAMMER=1` (Storm
  Hammers in flight and an electrified enemy arcing), `BOULDER=<draw secs>` (the Golem Staff charging, with its
  landing marker, and boulders in flight), `WYVERN=<s>` (the Wyvern Staff hovering, then breathing; `WYALT=1` the slam), `WEAPONS5=1` (Fuma
  Shuriken, an ally coated in healing blood, Fireballs and Arc Lightning in one scene), `HEMO=1` (enemies with 1-4
  bleed stacks), `NEEDLESWARM=<s held>` (`NSALT=<s>`: the Needle Swarm's Murmuration and Iron Maiden), `HOOK=<piece 1 to 6>,<s into it>` (a Kusarigama's string, 6: its Dragnet). Env flags: `KNIGHT=<weapon>`,
  `POSE=1`, `THRUST=<0..1>`, `BOW=<draw>`, `MASTERY=1`, `KIT=n` with mode `kitgrid` (every role and weapon of a class,
  drawn big), `NINJA=<weapon>` / `BLOOD=<weapon>` (like `KNIGHT=`), `MOUSE=x,y`, `AIMLINE=<px>` (mouse that far from
  you, with the aim line), `SOLO=1`, `INFO=1` (open the lobby's "!" connection popup), `BG=n` (also in `hud`: the
  arena background), `PICKCARDS=a,b,c` (picker: these three cards), `LOADOUT=role,kit,weapon,ability` / `ABILITY=n`
  (that ability picked, the preview casting it) / `LOADDROP=<box 0-4>[,<hovered row>]` (a loadout box's list open) / `LOBBYCLICKS=x,y;x,y` (clicks played first, the loadout printed after each) / `SHOWT=secs` (the lobby's live preview; `SHOWDRAW=<n>`: the last n steps drawn too, for looks that go by the frame before). The renderer is approximate (no text fields, faint seams in big
  circles, thin translucent lines look a few times brighter than in Unity; translucent UI and rimmed cards were fixed
  to match Unity in Oct 2026, so older preview PNGs look fainter); use it to check layout, then ask the owner to look
  in Unity.
## 4. How the owner works

Moved to `CLAUDE.md` ("How the owner works"), which every session reads.

## 5. Recent history

Moved to [`Docs/History.md`](Docs/History.md) (newest first). Read it only when you need the background to a
feature; `git log --oneline` is usually enough.

---

## 6. Open ideas from the audits

The October 2026 audit and its work plan are done; the full notes (and the November second pass) are in
[`Docs/History.md`](Docs/History.md) under "Audit findings". Still open:

- **Dec 9 2026 audit (build mode, wiring, Cell Editor, 3D view; protocol 615):** done: guests take the host's full build snapshot (`Msg.BuildAsk`/`BuildAll`), the host's echo wins, rooms matched by `Entry.Id`, lever states kept across rebuilds, door swing in `Msg.WireState`, grid-backed `SolidAt`, gate plan cache capped at 64, guest edits checked; Cell Editor wire/mirror/REVERT/undo fixes and cached problem checks; 3D view caches `PvOpen`, culls off-screen walls (`PvOffScreen`), no per-face arrays; card icon keys derived (`CardKey`), one `CardIcons` table; `DigitalMock` moved to `Tools/Preview`. Open: `M3Glow` and `M3Beam` stay separate (ends differ); no sim test for the steering cache cap or editor reindex.
- **Dec 2 2026 audit (build screen and rooms; checkpoint and offer netcode):** 16 fixes, suite `decaudit`. Checked clean: the one offer kind (598), turret ammo and one currency on the wire, the sliced graph builds, two players buying at once. Not a bug: perks on Continue (`RiotGear.cs` gives the seat's saved perks).
- **Dec 2 2026 editors audit (SAVE into the code):** 9 fixes (`LayoutFold` scoped core folds, comment-aware brace counting, kept hand comments, safe writes; `*LayoutEdits.Folded`; SAVE refuses a layout with problems; layout editors in dev builds only; `UiEdits.Escape`), checks in suite `celllayouts`. Open: the hub editor has no problem check of its own.
- **Dec 2 2026 Campaign balance audit (bot sims):** done: Warden 3.25 -> 2.6 and Storm Herald 2.6 -> 1.9 boss HP; Expanding kill vectors halved (Pace) and vector prices +5% a track wave (`Game.Priced`); kill XP shared out by the Enemy count knob, elites 2x XP; regular enemies +10% base HP per track wave past 25 (`LateWaveHp`). Not done (owner's pick): late-boss scaling 0.1 -> 0.06 (Classic late bosses run 170-230 s), Elite Gauntlet XP, Burning Grounds danger, Narrow Pass count, lives 3/2/1/0 kept. Note: the `ttk`, `levels` and `teambosses` reports run as Quick Play (`Session.QuickDefault`), not the Campaign.
- **Late-Nov 2026 audit, still open:** `TtInCone` and `AmmoInCone` stay their own (reach tested as `d - r > reach`, a
  full-circle shortcut, a linear angle pad and mixed `<`/`<=`: four options `MathX.InCone` would need); `Effect`s stay unpooled (the looks keep
  references across frames and test `Effects.Contains`, Game.cs). Done: HUD strings cached (`HudText`, the last ones Nov 29),
  received messages pooled (`NetPeer.MsgBuffer`) and the client's 60 Hz `Msg.Input` built in a reused buffer, every
  ability's icon (suite `classes` checks it), 11 network/sim bugs, solo snapshot cost, `EnemyIndex`, render
  buckets (`FxOf`/`EnemiesOf`), `BossFight`, `WeaponAlt`, `AbilityDef.Icon`, ~900 lines of dead code, `WeaponDef.BotAlt`
  and `WeaponLooks.cs`, the weapon switches (`WeaponDef.Fire`/`Range`/`Charge`; `WeaponLook.Model`, `DpsShot`/`DpsTick`/`DpsPose`,
  `TankShot`/`TankPose`), per-weapon `Sync*` methods (SyncPlayer 550 -> 219 lines), `MathX.InCone`/`AngleWithin`,
  `EnemyRing` (with a gap or twin gaps, and `EnemyRingLayers` for nested streaks: every hand-written ring moved onto them, Nov 30), one gold (`Rgba.Gold` = `CrtStyle.Gold`; the 1/.82/.3 and 1/.82/.4 near-golds folded in).
- **Reference tables are generated** into [`Docs/Reference.md`](Docs/Reference.md) (`run.sh 1 1 refdocwrite`; suite `refdoc` fails when stale). Still open: the README's hand-written weapon/enemy prose could link to or drop numbers that table now holds.
- **Collision is all-pairs** (player bullets x enemies, enemy bullets x players). Cheap with the bullet budget; a
  uniform grid only matters if counts grow a lot (endless mode, more players).
- **Rendering** is GL immediate mode with many small circles (8-48 segments). Fine on desktop; if frame time ever
  matters, lower segment counts for small bullets and batch the menu backgrounds. The faction looks are the heaviest
  enemies (a Hive bee was 4-5x a Warden enemy's triangles): `HiveLook.cs` sizes its ellipses by screen size and drops
  the glow strokes past `HiveCrowd` enemies; do the same for another faction look if a flood of it lags. Bandwidth is fine for 3 players
  (full state at 20 Hz, no bullets); delta compression only if player counts grow.
- `Kits.Zones`, `Kits.Minions` and `Defs.Enemies` are keyed by id (`[ZoneKind.X] = ...`, `IdTable.Of`), so removing a
  kind means removing its entry too (`IdTable.Of` throws on an id with no entry). The **simple test bot** in
  `LocalControl` (`Bot` without a `BotLevel`) is *not* dead: most sim tests and `--bot` rely on it.
- **Paths** are built but untuned (Frozen Lake's grip, Fogbound's 350 px sight, Narrow Pass's 1120 x 720, fire
  damage); planned but not built: a route strip in the Tab menu, the route in the run summary. Open: should waves 1-4 get a path choice? See [`Docs/Paths.md`](Docs/Paths.md).
- **Boss approaches:** built for all ten bosses (status line of [`Docs/Approaches.md`](Docs/Approaches.md)).
- **Campaign as a themed-enemy buildup (built: `Approaches.Campaign`, §1):** the campaign accumulates each boss's themed enemies;
  after a boss falls they phase out slowly while the next boss's faction phases in, and some squads or enemies can
  return later on. The **Boss Hunt** should then be an enhanced version of those themed mobs (more types, more of
  them, tougher squads). Design: [`Docs/Campaign.md`](Docs/Campaign.md).
- **Legendaries for the last six bosses (proposal):** the Colossus to the Eclipse have no legendaries of their own (their offer is leftovers from the first four). Proposals, three cards and an alternative each: [`Docs/BossLegendaries.md`](Docs/BossLegendaries.md).
- **Checkpoints and lives (built, protocol 279):** every boss kill is a checkpoint; a wipe can retry from it while lives last
  (by difficulty: 3/2/1/0), at a score cut. Design: [`Docs/Checkpoints.md`](Docs/Checkpoints.md).
- **100-wave Campaign (built, protocol 273):** two main modes (Campaign, Boss Hunt); a boss every 10 waves, each cycle teaching its
  boss, arena style per cycle, scaling by effective wave. Design: [`Docs/RunLength.md`](Docs/RunLength.md).
