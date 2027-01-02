# Handoff: Vector Sector: Arena

How the game and its code fit together, for a session that needs the background. Read only the section your task needs; if it disagrees with the
code, the code wins: fix it here. CI keeps this page under 30 KB: a new feature goes in its design doc, not here.

- Finding a file: `CODEMAP.md` · numbers: `Docs/Reference.md` · how the owner works: `CLAUDE.md` · past work: `git log`, `Docs/History.md`.
- "README" or "HANDOFF" followed by a section that isn't there, in older docs and comments, means the old long pages in `Docs/Reference/`
  (`ReadmeFull.md`, `HandoffFull.md`).

## 1. The game in one page

- **What:** a 1-3 player **co-op top-down bullet hell** made in **Unity 6** (`6000.6.7f1`, Unity 6.6; built-in render
  pipeline). The owner plays it with a friend over **Tailscale** (one hosts, the other joins by IP).
- **Players** pick a **role** (Tank, Healer, DPS) × **class/kit** (Soldier, Elementalist, Summoner, Knight, Ninja, Engineer,
  Hemomancer, Arcanist; old saves may still say `Mage`/`BloodMage`, loaded by `KitFromSave`) (the Engineer and Arcanist are hidden for now: `KitDef.Hidden`), then one of 3 weapons and one of 3 1st abilities. Each role × kit has an ultimate (F). Very rare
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
Assets/Scripts/Core/   game logic, plain C# (namespace Arena), no Unity
Assets/Scripts/Game/   the Unity front end: drawing (GL), IMGUI menus and HUD, sounds, music
Assets/Editor/         ArenaEditor.cs: scene setup and the Windows build menu item
Tools/SimTest/         headless test suites (mono) over an in-memory network
Tools/CompileCheck/    compile check with Unity stubs
Tools/Preview/         screens and clips without Unity
Tools/RenderCheck/     proves a refactor left the drawing identical
Tools/Blender/         where the 3D models are made (Docs/BlenderModels.md, Docs/AbilityModels.md)
Tools/CardArt/         draws the cards' pictures into CardPictures.Generated.cs
Tools/CodeMap/         check.py (CI): the code map is complete and the docs stay short; board.py: the owner's Code Map Board page
Tools/BuildTree/, Tools/PickPage/       the build tree page; the owner's pick pages
Tools/SoundCheck/, Tools/SoundForge/    sounds to WAV; a browser synth
Docs/                  design docs; CodeMap/ the per-file map; Reference/ archives
```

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
  and `LocalControl.cs`) rather than `0..Width`, so new code respects the walls. Boss-only code still uses the full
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
   fields (timers, buffs) go on `Player` (a `Player<Class>.cs` beside `Player.cs`), and in `SyncPlayer` (`GameNet.cs`) if clients draw them.
5. **Icons** in `PixelArt.cs`: the class card (`class_<name>`, named by `KitDef.Icon`) and one per 1st ability
   with no upgrade card of its name (named by its `AbilityDef.Icon`). Ultimates have none.
   **Upgrade cards** for the class (its 1st abilities' Rare cards, weapon or class cards) go in `Game.<Class>Cards`
   beside its abilities, added to `Upgrades.All`'s `Gather` (Docs/UpgradePools.md); an ability's or weapon's card is a static method
   `XCard()` in its own file, as are the minion (`XMinion()`) and the healing or burning ground (`XZone()`) it makes. Each needs its own picture, drawn in
   `Tools/CardArt/pics_<class>.py` (`Tools/CardArt/README.md`), which an ability with a card shows too.
6. **Check:** `Tools/SimTest/run.sh 1 1 classes` lists every missing piece (weapon cases, ability casts, icons, blurb,
   look). Then a sim test file for the class (`Tests/<Class>.cs`, see `Tests/Ninja.cs`), `run.sh 1 1 extra` and `aim`
   (every weapon's extra projectiles and range), a Boss Lab run (`run.sh 1 1 lab 5 2 3 D/<Name>/0`), previews
   (`KIT=<n> Tools/Preview/shot.sh <name> kitgrid`, `LOADOUT=...` in `lobby`).
   The loadout preview has to show what each ability does (`run.sh 1 1 showcaseabilities`): a line in `ShowcaseAbility.cs` if a bare press doesn't.

Things that already work for any class without edits: the lobby's class cards (they size themselves to
`Defs.KitCount`), saves and records (by name).
The lobby fits about 8 class cards in a row before they get too small.

## 3. Testing and previewing

- **Setup:** mono missing: `apt-get update && apt-get install -y mono-mcs mono-runtime libmono-system-core4.0-cil` (`mono-devel` too for `check.sh -r`).
- **3D previews** ("needs what `gpu.py` needs"): `apt-get install -y glslang-tools spirv-cross libegl1 libgl1-mesa-dri` and
  `pip install moderngl numpy pillow`; videos need `ffmpeg`.
- **Tests and checks:** the everyday ones are in `CLAUDE.md`; every suite, report and check: grep `Docs/Testing.md`.
- **Screenshots, clips, cost measuring, editors:** grep `Docs/PreviewTools.md` for the weapon, boss or tool.

## 4. Open ideas

What's still open from the audits; what was done is in `Docs/Reference/HandoffFull.md` §6 and `Docs/History.md`.

- **Balance (the owner's pick, Dec 2 2026):** late-boss scaling 0.1 -> 0.06 (late bosses in the open arena run 170-230 s), Elite Gauntlet XP, Burning Grounds danger, Narrow
  Pass count. The `ttk`, `levels` and `teambosses` reports run as Quick Play, not the Campaign.
- **Paths** are untuned; not built: a route strip in the Tab menu, the route in the run summary, a path choice for waves 1-4 (`Docs/Paths.md`).
- **Legendaries for the last six bosses:** proposals in `Docs/BossLegendaries.md`.
- **Hub editor:** no problem check of its own. No sim test for the steering cache cap or the editor's reindex.
- **Leave as they are:** `M3Glow` and `M3Beam` stay separate (their ends differ); `TtInCone` and `AmmoInCone` don't fit `MathX.InCone`; `Effect`s aren't
  pooled (looks keep references across frames); collision is all-pairs, cheap under the bullet budget; the simple test bot in `LocalControl` (`Bot`
  without a `BotLevel`) is used by most sim tests and `--bot`.
