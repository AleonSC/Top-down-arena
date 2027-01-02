# CODEMAP

Index of the source. Paths are under `Assets/Scripts/` (`Core/` = plain C# logic, namespace `Arena`, no Unity;
`Game/` = Unity front end). `Game` (Core) is one big `partial class` split by feature; `ArenaApp` (Game/) is the
front-end `partial class`.

**Core's folders:** `Weapons/<Class>` and `Abilities/<Class>` (one file each, numbers on top; `Abilities/AnyClass`: chest, boss and room ones) ·
`Classes` (class files, Callings, minions) · `Combat` (statuses, parry, hits) · `Enemies` · `Bosses` (and their loot) · `Bots` · `Waves` · `Map` (rooms,
cells, traps, doors) · `Run` (modes, shops, gadgets, upgrades) · `Match` (the player, enemy and bullet classes, `FxKind`, `Sfx`, a match's start, picks and player ticks) · `Net` · `Saves` (and stats) · `Dev` · `Text` (wiki) · on top: `Balance.cs`, `Game.cs`,
`Defs.cs`, `Entities.cs`. Names are unique, so here, in the docs and in comments `X.cs` or `Core/X.cs` means that file in whichever folder it is.

## Finding a file

**Grep, don't read:** `grep -rn "IceArmor" Docs/CodeMap`. The task table below is the other way in. Open a whole part only when you need its whole system.

| Part (`Docs/CodeMap/`) | What's in it |
|---|---|
| `engine.md` | match flow, waves, spawns, map and rooms, modes, chests, shops, bots |
| `combat.md` | hits, statuses, parry, weapons shared, upgrades |
| `classes.md` | every class: weapons, abilities, ultimates and their looks |
| `enemies.md` | enemies, factions, bosses, boss loot |
| `network.md` | session, snapshots, sync |
| `saves.md` | saves, profiles, stats, wiki text |
| `world.md` | drawing the arena, enemies, shots, effects |
| `views.md` | the 3D view, models and moves |
| `hud.md` | HUD and in-run UI |
| `menus.md` | menus, lobby, settings, rank |
| `devtools.md` | dev tools, Cell Editor, Boss Lab |
| `audio.md` | sounds and music |
| `tools.md` | `Tools/`, `Docs/` and the repo root |

**Adding a line** (every new source file; CI checks): one line in its part, `- `File.cs`: what it is`, the description at most 200 characters. Say what the file
is for, nothing more: no function lists, preview commands, dates or history (the code's comments have those). Edit a line only when it's wrong.

Old long notes, not maintained: `Docs/Reference/CodemapFull.md`, `Docs/CodeNotes.md` (grep one file name).

## Where to look for...
| Task | Files |
|---|---|
| Add or change a weapon (or its numbers) | the file named after it (`IceShards.cs`: its entry `IceShardsDef`, numbers, code); listed in its class's file; shared: `Weapons.cs`, `Combat.cs`, look in `ShotLooks.cs`/`WorldShots.cs` |
| Make an attack hit things (area, lane, cone) | `FoeQuery.cs` (`FoesInCircle`, `FoesInBox`, `FoesInCone`, `AllFoes`), `Combat.cs` (`HurtEnemy`), Docs/Targeting.md |
| Add or change an ability or ultimate (or its numbers) | the file named after it (`IceArmor.cs`: its entry `IceArmorDef`, numbers, `CastIceArmor`); listed in its class's file (or `Ultimates.cs`, `LateLoot.cs`...); registry in `Upgrades.cs`; feedback in `AbilityLooks.cs` |
| Add or change a buff room (or its numbers) | `RoomCards.cs` (its card), `BuffRooms.cs` (its numbers and effect), `Tools/CardArt/pics_rooms.py` (picture), `Game/Views/Models/RoomMachines.cs` (machine), Docs/BuffRooms.md |
| Add a new class | `HANDOFF.md` "Adding a class", `Defs.cs` (`Kit` enum, at the end), `Classes.cs`, `ClassLooks.cs`, `Docs/ClassTemplate` |
| Tune damage, health, wave numbers | `Balance.cs` (general numbers; its header says where a weapon's, ability's or boss's live), `Difficulty.cs`, `Docs/UpgradeBalance.md`, `Docs/WeaponDamageAudit.md` (weapons) |
| Add or change an enemy | `Defs.cs` (`EnemyType`, def), `EnemyAI.cs` or `Variety.cs`, look in `WorldEnemies.cs`/`VarietyLook.cs` |
| Add an enemy variant (spawns in place of a regular one) | `EnemyVariants.cs` (`EnemyVariant`, `VariantTable`), the look reads `e.Variant` |
| Warn of an attack on the floor | `Game/ZoneLook.cs` (`ZnWarn*`, drawn in the floor pass: `DrawFoeZones`), a line in `Tools/Preview/zones.txt` |
| Edit a boss fight | the boss's Core file plus its `*Look.cs`; bars in `HudBossBars.cs`; snapshot sync in the boss file |
| Make a card a weapon mod or limit where it comes from (shops, chests, bosses, ...) | `Upgrades.cs` (`UpgradeDef.Kind`, `UpgradeDef.From`, `Sources`; Docs/CardKinds.md) |
| Make a shop or reward offer weapon mods only, player upgrades only or both | `OfferSpecs.cs` (that place's `Kinds` in `Offers`) |
| Change what a weapon mod does for a kind of weapon or one weapon | `WeaponMods.cs` (`ByKind` rows; a weapon's `Mods` entry) |
| Upgrade cards and picker | `Upgrades.cs` (cards; class cards in each class file, `Game.<Class>Cards`), `PlayerPicks.cs` (`HostPick`, `NextOffer`), `HudPicker.cs`, `CardArt.cs`, `CardPanel.cs`, `PhosphorArt.cs`, `PickIntro.cs`; pictures: `Tools/CardArt`; class/weapon pools planned in Docs/UpgradePools.md |
| Milestone upgrades (every 10 levels, the Milestone Compass) | `Upgrades.cs` (`Milestones()`, `MilestoneOffer`), `PlayerPicks.cs` (`GrantXpTo`, `NextOffer`, `HostPick`), `Tools/SimTest/Tests/Milestones.cs` |
| Damage numbers, hit effects, shake | `Juice.cs` (`HitFlashMix`, `ImpactCrowd`), `WorldEffects.cs`, `Combat.cs` (`HurtEnemy`, `Damage`, `SplashFxNearby`); `Enemy.FlashHeat`; test `hitfx` |
| Late-game pressure (fire rate, budget, melee share, enemy jobs) | `WaveRecipe.cs`, `NonShooters.cs`, `Docs/EnemyRoles.md`, `Docs/LateGamePressure.md`, report `wavemix`, `EnemyAI.cs` (`WaveFireRate`, `ShotBudget`, `MeleeShare`), `Readability.cs`, `Variety.cs` |
| Camera lean (view shift, mouse/label offsets) | `CameraLean.cs`, `Px` in `WorldRenderer.cs`, `MouseArena` in `ArenaApp.cs` |
| Scroll-wheel zoom, auto camera | `CameraZoom.cs` (same hooks as the lean; screen overlays skip it in `DrawWorld`); `Core/AutoCamera.cs`, `AutoCameraView.cs` |
| A view (3D; top-down and first person are retired) | `Game/Views/ViewMode.cs` (the seam), `Game/Views/Projection/Projection.cs` (camera views), `Game/Views/ThreeD/`; every hook line outside: `Tools/Views/hooks.sh` |
| HUD layout | `HudLayout.cs` (where everything goes), `Hud.cs`, `HudTiles.cs`, `HealthBars.cs` |
| Menus, lobby, settings | `Menus.cs`, `MenuDrawer.cs` (pause / lobby rows: `PauseMenuRows`, `LobbyMenuRows`), `LobbyUi.cs`, `Ui.cs`; new tool window: `UiScreens.cs`, `UiLayout.cs`; move lobby boxes in `LobbyLayout.cs` |
| Multiplayer, new network message | `Session.cs` (`Msg`, `ProtocolVersion`), `GameNet.cs`, `NetSync.cs`; bump the protocol version |
| Save/load, records, unlocks | `RunSaves.cs`, `SaveData.cs`, `Profile.cs`, `SavesUi.cs` |
| Recent runs graphs | `RunTimeline.cs` (data, sampler, files), `RunBreakdown.cs` (breakdowns), `RunGraphs.cs` + `RunGraphsMore.cs` (page), Tests `RecentRuns.cs` |
| Profiles, "Who's playing?", main menu machine | `ProfileStore.cs`, `ProfilesUi.cs`, `DiskCarousel.cs`, `ProfileTransition.cs`, `DriveSlot.cs`, `DiskEject.cs`, `PcMonitor.cs`, `MenuMachine.cs`, `MachineLook.cs` (`Docs/Profiles.md`) |
| The in-game wiki (entries, references, search screen, Wiki key, eyedropper) | `Wiki.cs`, `BayWiki.cs`, `WikiPick.cs`, `Tools/SimTest/Tests/Wiki.cs` (suite `wiki`), `Docs/Wiki.md` |
| Account rank, XP, cosmetics | `Rank.cs`, `Profile.cs`, `RankLook.cs`, `RankUi.cs`, `RankTrails.cs` (`Docs/Rank.md`); class expertise and weapon skins: `Expertise.cs`, `WeaponSkinUi.cs` |
| Shop and gold | `Shop.cs`, `ShopUi.cs` |
| Buildables (Arms Dealer, stash, trap placing) | `Market.cs`, `ShopUi.cs` (`DrawBuildCard`), `ExpansionUi.cs` (Teleporter and Trap tools) |
| Power stacking (diminishing returns, wounds) | `Upgrades.cs` (`Compute`, `CopyStrength`), `Combat.cs` (`Player.Wound` in `Damage`, `HealCap` in every heal), `RunStats.cs` (`Heal`), `HealthBars.cs` (`DrawWound`), `HudPicker.cs` (`UpgradeNote`), `Tools/SimTest/Tests/Stacking.cs` (suite `stacking`); Docs/PowerStacking.md |
| The boss between waves (BossSlot, BossNow/BossNext, negative start wave) | `BossSchedule.cs`, `Hunts.cs`, `Waves.cs` (`BossStartsNext`), `GameNet.cs` (snapshot), `SaveData.cs`/`RunSaves.cs` (`slot`), `DevTools.cs` (`DevJumpToWave(n, true)`), `Tools/SimTest/Tests/BossSlot.cs` (suite `bossslot`) |
| Expanding vs Classic balance (bots) | `Tools/SimTest/Tests/ArenaBalance.cs` (report `arenabal`: the Campaign by shown wave; Classic is the Simple Arena modifier) |
| What a buff room is worth (table, bots) | `Tools/SimTest/Tests/BuffBalance.cs` (report `buffbal`: a cell's crowd against its buff) |
| Expanding arena economy (bots) | `Tools/SimTest/Tests/VectorBalance.cs` (report `vecbal`: vectors, proposals, rooms built per round) |
| Arena layouts (walls, edge gates) | `Layouts.cs` (floor plans), `LayoutRules.cs` (pick per cycle, `PushOutOfSolids`, `SolidStops`, spawn through gates, `LayoutDir` steering), `LayoutLook.cs`, `Tools/SimTest/Tests/Layouts.cs` |
| Paths, challenge rooms, props | `Paths.cs`/`PathsUi.cs`, `Challenges.cs`/`ChallengeLook.cs`, `Props.cs`/`PropsLook.cs` |
| Sounds and music | `SoundBank.cs`, `BossSounds.cs`; music (your own clips only): `MusicPack.cs`, `MusicLibrary.cs`, `MusicPlayerUi.cs`, `UpdateMusic` in `ArenaApp.cs`; hear the sounds with `Tools/SoundCheck/render.sh` |
| Pixel icons | `PixelArt.cs` (an upgrade card's, room card's or shop service's picture: `Tools/CardArt`) |
| Bots, Boss Lab, lobby bots | `BotBrain.cs`, `BossLab.cs`, `Game/BossLabUi.cs` (the Unity lab), `BotDebug.cs`, `PartyBots.cs`; plan and benchmark: `Docs/BotAi.md` (`run.sh 1 1 botbench`) |
| Pick between looks (variants) or see motion (GIF) | `Tools/Preview/variants.sh`, `Tools/Preview/clip.sh` (`Docs/PreviewTools.md`) |
| A video of a boss's attacks | `Tools/Preview/bossclip.sh <boss>` (`Docs/PreviewTools.md`) |
| Which class or weapon is too strong or weak vs a boss | `Tools/BalanceGrid/grid.sh [waves] [runs] [roles]` (heatmap in `Tools/BalanceGrid/out/grid.png`) |
| Which upgrade cards a weapon, ability or Ultimate has (or has none) | `Tools/BuildTree/tree.sh` (prints the gaps; the page: `Tools/BuildTree/README.md`) |
| Put clips or renders on a pick page for the owner | `Tools/PickPage/README.md` |
| See every UI screen, or what a UI change changed | `Tools/Preview/uishots.sh [-r git-ref]` (list in `Tools/Preview/ui-screens.txt`; `Docs/PreviewTools.md`) |
| A change doesn't compile or a test fails | `Tools/CompileCheck/check.sh`, `Tools/SimTest/run.sh`; Unity stubs in `Tools/Preview/Stubs.cs` (one copy for every tool) |
