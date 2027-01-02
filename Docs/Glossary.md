# Glossary

Status: agreed with the owner (Nov 19 2026). One word per thing, in code comments, docs, in-game text and requests.

## Naming rule

- A weapon's, ability's or enemy's **code id is its in-game name** with the spaces taken out and any leading "The"
  dropped: Revolver = `WeaponId.Revolver`, Arterial Spray = `AbilityId.ArterialSpray`, The Warden = `EnemyType.Warden`.
  Files and look classes follow the same name (`BloodBrawler.cs`, `BloodBrawlerLook.cs`).
- Renaming something in game means renaming its id as well. Add the old id to `Core/OldNames.cs` so saves, profiles
  and wave files that use the old name still load. Enum numbers don't change, so the protocol doesn't either.
- A short id is fine where it's just a shortened name: `Medkit` (Deployable Medkit),
  `Adrenaline` (Adrenaline Shot). `Decoy` and `MummerCopy` show the name of the boss they copy.

## Players

| Term | Means | Code |
|---|---|---|
| **class** | Soldier, Elementalist, Summoner, Knight, Ninja, Hemomancer, Engineer, Arcanist (never "Mage" or "Blood Mage") | `Kit`, `KitDef` |
| **role** | Tank, Healer, DPS | `Role` |
| **Chainmail** | the Knight class's 15-point shield, on the same shield as Ironhide (stacks with it on a Tank Knight) | `Game.KnightMail`, `Player.IronCap` |
| **alternative fire** | a weapon's secondary attack; "Alt" for short (the key label and weapon text) | `Alt` |
| **level** | only your XP level in a run (level-ups bring upgrade cards); your profile's progress is **rank** | `Player.Level`, `Rank` |
| **difficulty preset** | Normal, Hard, Nightmare... (never "difficulty level") | `DifficultyLevel` |
| **mechanics tier** | which fights and enemies a run uses (Easy..Nightmare; the Mechanics knob); "tier" for short in difficulty code | `MechTier`, `Game.MechTier` |

## Skill rewards

| Term | Means | Code |
|---|---|---|
| **perfect dodge** | a dodge in whose first 0.12 s a hit would have landed; the dodge comes back (never "just dodge") | `Game.PerfectDodgeTime`, `FxKind.PerfectDodge` |
| **perfect parry** | a parry raised just as a shot arrives; it leaves the attacker **Open** | `Game.PerfectParry`, `FxKind.PerfectParry` |
| **Open** | 1.5x damage from everyone for 2 s after a perfect parry | `Enemy.Open`, `Game.OpenedMult` |
| **counter hit** | a fresh hit that cancels an enemy's wind-up; "counter" for short | `Game.CounterHit`, `RunStats.Counters` |
| **Flow** | the 0-100 bar that multiplies your score and adds rank XP (never "combo" or "style") | `Player.Flow` |
| **boss grade** | Flawless, S, A, B or C for one boss fight; "grade" for short | `BossGrade` |

## Abilities

Abilities are named by slot, not by key (keys are rebindable; the old defaults were Space, Q, E, Shift and F).

| Term | Means | Code |
|---|---|---|
| **1st ability** | picked in the lobby: 3 choices per role and class, sometimes a **4th choice** (Flood, Gale Wall, Stampede, Land Shark, Octopus Familiar, Senbon Seekers, Chakra Reserves, Thorn Bloom, Sanctum Glass, Siege Bell, Cannon Call...) | `Player.FirstAbility`, `Slots[0]`, `KeyAction.Ability1`, `AbilityDef.Choice` (`Fourth`) |
| **2nd, 3rd, 4th ability** | filled by very rare upgrade cards ("2nd–4th abilities" together) | `Player.CardAbilities`, `Slots[1..3]`, `KeyAction.Ability2..4` |
| **Wildcard ability** | the Wildcard's extra starting ability, on the 2nd, 3rd or 4th slot | `Player.WildcardAbility` |
| **Ultimate** | picked in the lobby, one per role and class (never "ult" in text; the key cap keeps "ULT") | `AbilityDef.Ult`, `Slots[4]`, `KeyAction.Ultimate` |
| **Interact** | the one "use what you stand by" key (F by default): take a chest item or a challenge's "?" prize card, open a mystery door, shut a gate, open a room shop again; never "take item" or "use key" | `KeyAction.Interact` |
| **mastery** | an ability's 1-5 rank from use; **mastery 5** unlocks its capstone (never "ability level") | `Mastery.cs`, `MasteryLevel` |
| **expertise** | a class's 0-10 level from the XP of runs played as it (account-wide, cosmetic); unlocks its **weapon skins** (never "class mastery") | `Expertise.cs`, `Profile.ExpertiseLevel` |
| **weapon size** | small, medium or big, for a melee weapon: how far its normal hits shove, and how hard bodies react to them | `MeleeSize`, `Game.MeleeSizeOf` |
| **weapon skin** | a look for one weapon, one equipped per weapon, earned by expertise | `WeaponSkinDef`, `Profile.SkinOf` |

## Helpers

| Term | Means | Code |
|---|---|---|
| **minion** | anything that fights on your side; "summon" is only a verb | `Minion`, `MinionKind` |
| **companion** | the minion your weapon keeps (Golem, wolves, the Nimbus...) | `Minion.Companion` |
| **thrall** | an enemy chained to you by Force Pact | `MinionKind.Thrall` |

## Upgrades

| Term | Means | Code |
|---|---|---|
| **upgrade card** | a card you choose in game | `UpgradeDef`, `Upgrades.All` |
| **upgrade** | the effect or benefit an upgrade card gives | `Stats`, `Player.Taken` |
| **player upgrade** | an upgrade card that changes numbers or abilities (damage, fire rate, HP, cooldowns, ability cards) | `CardKind.Player` |
| **weapon mod** | an upgrade card that changes how the weapon works (homing, multishot, ricochet, pierce, ...); only from the Arms Dealer and chests | `CardKind.WeaponMod`, `Upgrades.IsWeaponMod` |
| **offer kind** | what a player's current offer is (level-up, legendary, card pick, milestone, prize, ...); one field, sent in the snapshot | `OfferKind`, `Player.Offering` |
| **offer spec** | what one place (level-up, Shop shelf, Arms Dealer, chest, boss, prize, milestone pick) offers: its source, the card kinds it wants, odds and size | `OfferSpec`, `Offers` (OfferSpecs.cs) |
| **card source** | where an upgrade card may come from: level-up, Shop, Arms Dealer, chest, boss, milestone pick, prize (Docs/CardKinds.md) | `CardSource`, `UpgradeDef.From`, `Upgrades.Sources` |
| **Calling** | a card that commits a run to one path (Summoner: a new minion; Soldier: a weapon of its own, replacing yours, on a second slot (Swap weapon) or a shoulder mount); the others leave the pool and its own cards join (`Docs/Callings.md`) | `CallingId`, `UpgradeDef.Calling` |

## Rewards

| Term | Means | Code |
|---|---|---|
| **perk** | picked before a run; unlocked by beating bosses | `Perks.cs`, `PerkId` |
| **relic** | found on the map mid-run; one slot | `Relics.cs`, `RelicId` |
| **health shrine** | the map node a room claims; one use per player: full health plus health past max | `Shrines.cs`, `NodeKind.Shrine`, `Player.OverHp` |
| **mystery door** | a sealed door on the map's outer wall: pay its price and a one-cell room you can't see opens behind it (Docs/OneCellRooms.md); the **room** behind is a **mystery room** | `MysteryDoor`, `Mystery` |
| **red door** | the rare mystery door with a red "?": two elites and a relic chest behind it, at the same price; never "tier III door" | `MysteryDoor.Red`, `Mystery.RedOdds` |
| **room chest** | a treasure chest a placed piece or mystery room may hold (never a vendor's room) | `RoomChests.cs` |
| **legendary card** | a boss's rare upgrade card ("legendary" is its rarity, never a noun on its own) | `Rarity.Legendary` |
| **gadget** | an item you carry (one in hand, up to 4 in the bag) and can hand over (Magnet, Lodestone, Energy Drink, Shield Generator, Medkit, Cloak, Overclock Chip, EMP, Grenade, Smoke Bomb, Gas Grenade, Incendiary, Land Mine) | `Gadget` |
| **gadget chest** | the red chest that drops one gadget on the floor, anyone's to take | `ChestKind.Gadget` |
| **scrap** | break an item on the floor down into vectors with the Discard key (B): a chest item (half a shop's price) or a floor gadget (14, less part used) | `Game.ScrapValue`, `GadgetScrapValue` (Scrap.cs) |
| **Generic chest** | the pale silver room chest that can hold anything: every player rolls their own drop on one loot table | `ChestKind.Generic`, `GenericChest.cs` |
| **gadget wheel** | the wheel you hold the Gadget key (or its own Gadget wheel key) to open, to swap the gadget in hand | `OpenGadgetWheel` |
| **Energy Drink** | the gadget that makes you move 60% faster while on (60 s in all) | `GadgetId.EnergyDrink` |
| **Lodestone** | the gadget that carries you to the hub's middle after a 3 s cast (3 uses; was the Recall) | `GadgetId.Lodestone` |
| **Shield Generator** | the gadget whose dome wipes out enemy bullets round you while on (20 s in all) | `GadgetId.ShieldGenerator` |
| **Medkit** (gadget) | the gadget whose 3 uses each clear your wound and heal 30% of your max health (was the Defib Kit) | `GadgetId.Medkit` |
| **throwable** | a gadget whose tap lobs one of its 3 charges: Grenade, Smoke Bomb, Gas Grenade, Incendiary, Land Mine | `Game.Throwable` |
| **Cloak** | the gadget that hides you from enemies while on (15 s in all) | `GadgetId.Cloak` |
| **Overclock Chip** | the gadget that speeds fire rate and cooldowns 40% while on (30 s in all) | `GadgetId.OverclockChip` |
| **EMP** | the gadget whose 2 pulses wipe enemy bullets round you and stun enemies | `GadgetId.Emp` |

## Runs

| Term | Means | Code |
|---|---|---|
| **run** | one game, start to end, in any mode; never "match" | `MatchState`, `Game.State` |
| **Campaign run**, **Quick Play run**, **Boss Hunt run**, **Survival run** | a run in that mode | `GameMode` |
| **Training**, **drill** | the lobby mode of short drills, one mechanic each, started from its page; a drill's best time earns a medal (gold, silver, bronze) | `GameMode.Training`, `Training.cs`, `TrainingUi.cs` |
| **recruit**, **Training Pistol** | everyone in a drill: a plain character with no class or role look, no abilities, ultimate or perks, and the Training Pistol (a weapon in no lobby list) | `Player.Recruit`, `Game.MakeRecruit`, `RecruitLook.cs`, `WeaponId.TrainingPistol`, `Training.Pistol` |
| **Practice** | the lobby's shared room in the loadout window: the real match held between waves, PvP on, enemy spawners (never "Hangout" in text; the code still says Hangout) | `GameMode.Hangout`, `Game.Practicing`, `HangoutGame.cs`, `HangoutUi.cs` |

## Views

| Term | Means | Code |
|---|---|---|
| **view** | how the arena is seen; drawing and input only, never in Core or the network (Docs/Views.md) | `ViewMode` (Game/Views/ViewMode.cs) |
| **Top-down** | the view from straight above; the 2D game is retired for now (Dec 29, to come back later): its code stays, nothing opens it | `ViewMode.TopDown`, `ArenaApp.Flat2D` |
| **3D** | the same game from a tilted camera, with height | `ViewMode.ThreeD`, `Td*` |
| **First person** | retired (Dec 24): through your character's eyes; its code stays, nothing opens it | `ViewMode.FirstPerson`, `Fpv*` (was `Fp*`, not Forbidden Path's `Game.Fp*`) |

## Places

| Term | Means | Code |
|---|---|---|
| **arena** | the whole play space | `CurrentWorld` |
| **hub** | the Expanding arena's starting box, where bosses are fought | `Expansion` |
| **boss arena** | a boss's own arena (11; the Twin Reapers share one): a box round the hub grown or shrunk per side, with its own walls, pits, traps and crates, drawn in the Cell Editor's BOSS ARENAS tab; the boss wave's beam-in takes the team into it when it's drawn (a plain one is just the hub) | `BossArena`, `BossArenas`, `Game.BossArenaUp` |
| **arena look** | a boss's own walls, floor and light in the 3D view (the Warden's: **Cellblock**; the Hive Queen's: **Wild comb**; the Twin Reapers': **Cathedral**; the Eclipse's: **Sun and moon temple**; the Duelist's: **Opera stage**; the Colossus's: **Basalt deep**; the Lich's: **Graveyard**; the Singularity's: **Event horizon**; the Storm Herald's: **Storm coast**; the Devourer's: **Throat**); drawing only (Docs/Views.md) | `ArTheme`, `ArThemeOf` (Game/Views/Arena/) |
| **room** | a walled section the arena grows into | `ExpansionRoom`, `RoomKind` |
| **content set** | one of a cell layout's other contents (traps, enemies, loot) for the same walls, tagged PLAIN / COMBAT / LOOT (placed pieces, by their modifiers) or TIER I-III (mystery rooms), several at once (COMBAT + LOOT), and weighted; a cell's own contents are its **base** | `CellSet`, `CellLayout.Sets`, `CellSets.cs` |
| **rule room** | a room whose ground has a path's rule (was "Floor room") | `RoomToken.Floor` |
| **floor** | only the ground surface (patches, coins on the floor) | |
| **map** | only the Paths and relic node map | `MapNode`, `NodeKind` |
| **Data Gate** | the challenge's gate on the ground: locked through its wave, open in the break (never "portal", which is a spawn portal) | `Challenges.cs`, `RoomPhase` |
| **spawn gate** | the small violet gate a timed wave's single enemy comes in through, one at a time, scattered; can't be shot (never "portal": a spawn portal is the shootable one squads use) | `SpawnGates.cs`, `FxKind.SpawnGate` |
| **pocket arena** | the copy of the arena, far off the map, where a Data Gate's challenge is fought | `Challenges.PocketMin`, `Game.InPocket` |

## Building on the grid

| Term | Means | Code |
|---|---|---|
| **cell** | one 900 px square of the lattice (600 until Dec 1); its layout is drawn in a 600 frame and scaled in, with its own floor grid of 72 px squares inside a 36 px gutter (half a square: one floor tile) that its 36 px walls fill (owner Dec 2) | `Expansion.GridCell`, `CellLayouts.ToWorld` |
| **pit** | a void in a cell's floor: enemies shoved in die, players lose 15% HP and land back on their last safe ground | `World.Pits`, `Pits.cs` |
| **moving floor** | floor over a pit with a shifting wall's motion: a **platform** carries who stands on it, a **retracting floor** slides out from under you, a **crumbling floor** drops away when stepped on (Docs/MovingFloors.md) | `MovingFloor`, `FloorKind` (`Core/MovingFloors.cs`) |
| **trapdoor** | a room trap nearly hidden in the floor: step on it and you drop into the trapdoor room | `TrapKind.Trapdoor`, `Trapdoors.cs` |
| **trapdoor room** | the one-cell grid room off the map a trapdoor drops you into (a challenge later; for now its corner portal takes you back up) | `Trapdoors.RoomMin`, `Game.InTrapdoorRoom` |
| **low wall** | a waist-high cell wall: stops straight shots not fired from right behind it, Dodge **vaults** it, regular enemies **climb** it, Heavies and bosses **smash** it until the next wave (Docs/Height.md) | `World.LowWalls`, `CellLayout.LowWalls` (`Core/LowWalls.cs`) |
| **shifting wall** | a cell wall with motion properties (SLIDE, SPIN, MORPH) that moves on its own beat; its base shape may be a box, octagon or diamond (Docs/ShiftingWalls.md) | `ShiftWall` (`Core/ShiftingWalls.cs`) |
| **shape** | the 1-4 cell polyomino: Mono, Domino, ... TetL | `PieceShape` |
| **room card** | what sits in your hand: builds one named room (Foundry, Loot Room, Shop, ...). In text just "room"; never "piece" | `PieceCard`, `RoomCards.cs` |
| **buff room** | a named room whose machine, once its guards fall, gives the whole team a buff and a downside until the map resets; copies stack | `RoomKind.Buff`, `BuffRoomId`, `BuffRooms.cs` |
| **guards** | the enemies asleep in a room you placed; clear them and the room turns on | `ExpansionRoom.Guards`, `Enemy.GuardOf` |
| **cell** | one 900 px square of the map's grid; a map holds 12 | `Expansion.CellsPerMap`, `Game.CellsUsed` |
| **scrap** | turn a room card into vectors | `ScrapCard` |
| **modifier** | something a shape card in an old saved run carries (none are dealt since Dec 26): a floor (the room's ground), combat (enemies inside) or loot (a guaranteed chest kind) or one-way (all its doors but one one way); a card can carry several | `PieceMod`, `PieceMods.cs` |
| **placement** | one legal spot and turn for a room card, at a door spot | `Placement`, `PlacementsFor` |
| **room chest (orange)** | the orange chest that gives every player a room card; its tag says ROOM CHEST | `ChestKind.Piece` |
| **shop room** | the vendor room for upgrades, services and room cards (the only place room cards are bought, with vectors; the Builder Shop was folded in, Dec 2) | `RoomKind.Shop`, `BuilderShop.cs` |
| **room kit** | retired for now (Dec 26): a one-use token that turned a built room into a shop or a floor | `RoomToken`, `Expansion.RoomKitsOn` |
| **vectors** | the one currency, in every mode: shops, services, building; no cap. Never "gold" for money (gold and coins were folded in, Docs/OneCurrency.md) | `Player.Vectors` |
| **vector pickup** | a vector drop on the floor (kills, chests, stashes); never "coin" | `Coin`, `Coins.cs` |
| **Vector chest** | the cyan chest that bursts into vector pickups; it took the Gold chest in | `ChestKind.Vector` |
| **Vectors instead** | the level-up key that skips the cards for vectors | `VectorsInsteadAmount` |
| **Arms Dealer** | the vendor room for weapon mods and buildables (it took the Black Market's, Dec 2) | `RoomKind.Arms` |
| **Constructables** | the build screen's second tab: gates, teleporters and traps (the first tab is **Rooms**: pieces) | `DrawBuildTools` |
| **card** | never the bare word for a piece card: upgrade cards and milestone cards only | |

## Bosses

| Term | Means | Code |
|---|---|---|
| **phase** | one part of a boss fight; a **phase change** moves to the next (never "stage") | the boss's `Stage`, `StageShift` (`Enemy.Phase` is per-enemy state, not a boss phase) |
| **net** | what the Warden throws at a player his searchlight caught; it lands on its **shadow** 0.95 s later, and whoever is still under it goes to a Holding Cell | `WardenNet`, `WardenState.Net` |
| **Holding Cell** | the room off the arena the Warden's **net** locks a player in (one grid cell; three side by side); its **padlock** is out in the arena where they were netted | `HoldingCell`, `HoldingCell.cs` |
| **iron ball** | what the Warden calls down on every player as a phase starts: its **shackle** snaps onto you and you drag it, slowed, until it's shot apart (never the Ball and Chain, a Rioter variant, nor the Turnkey's Shackle Trap) | `EnemyType.IronBall`, `WardenBall.cs`, `WardenState.CallT` |
| **cage** | what the Warden's **cage drop** (Lockdown) brings down on a player in the arena: its **shadow** first, then the bars, broken by teammates (never a Holding Cell, which is off the arena, nor the Lich's bone prison) | `WardenCage`, `WardenCage.cs`, `WardenTurn.Cage` |
