# The abilities' models (audit)

Status: **built (Dec 26)**, the owner's ask: every ability and ultimate looked at in the 3D view, and a Blender model for each that puts something solid in the arena.
On by default; F1, World, "Blender abilities (3D view)" switches back to what was there before. Top-down is unchanged.

All 174, by what stood there before:

| Was | Count | Now |
|---|---|---|
| A flat drawing raised off the floor | 42 | in Blender |
| A figure built in code | 50 | in Blender |
| The player's own figure (clones, the astral body) | 4 | in Blender since Dec 24 (`Docs/BlenderModels.md`, "The heroes") |
| An effect: light, fire, wind, water, blood, a move of your own | 78 | an effect still (`Docs/Views.md`, "Effects"): nothing solid to model |

## How it works

- `AbilityBlender.cs`: the switch, `AbThing(name)` (a look asks whether its thing has a model) and `BmAb(name)` (the model to pose next, inside `MsThingBegin`..`MsThingEnd`). Each look keeps
  its older drawing for the switch and for Top-down. Rings, washes, tells, beams and glows stay the look's own.
- Sizes are the look's own, so reach and tells are where they were.
- A model's script and its poses go together:

| Script (`Tools/Blender/`) | Poses (`Game/Views/Models/`) | What |
|---|---|---|
| `beasts.py` | `AbilityBeasts.cs` | wolves, Bear, spiders, bats, Blood Imps; the switch over minions (`BmMinion`) |
| `herd.py` | `AbilityHerd.cs` | the great beasts, the Stampede, the Sleepy Cat's walk |
| `wilds.py` | `AbilityWilds.cs` | Hydra, Octopus, Phoenix, Burrower, World Tree, the small ones |
| `stones.py` | `AbilityStones.cs` | golems, rock, blood |
| `relics.py` | `AbilityRelics.cs` | the Knight's works |
| `engines.py` | `AbilityEngines.cs` | the Soldier's and the Engineer's machines |
| `spirits.py` | `AbilitySpirits.cs` | the Ninja's, the spirits' and the dead's |
| `creatures.py` | `AbilityCreatures.cs` | weapons' and cards' summons: Demon, Fairy, Butterfly, Wyvern, Imp, Bee, Treant (the Stone Sentinel: `stones.py`) |
| `bots.py` | `AbilityBots.cs` | the Engineer's robots, the Bone Colossus, graves' headstones and hands |
| `familiars.py` | `AbilityFamiliars.cs` | shards, blades, glyphs, the Grimoire, Nimbus, orbs, sprites, wisps, spirits |
| `traps.py` | `TrapModels.cs`, `TurretModels.cs` | not an ability's, but behind the same switch: the room traps (spike plate, slow field, set laser), laid square by square, and the map turrets (standing, in a wall) |
| `weapon_thrown.py`, `weapons.py` | the looks themselves (`WpLoose`, `ShotFlies`) | the paper cranes, the senbon, the Blade Fan's kunai: the thrown weapons' own models |

- `Tools/Blender/build.sh stones [Meteor ...]` builds a script's models, those or all of them (about 5 to 30 s each; `QUICK=1`: only the finest level).
- **A new one:** its function in the script (what turns or bends by itself is a group of its own), its pose, a line in the look (`if (AbThing("X")) { AbX(...); }`), a row below, and in `AbModels` when it isn't named after its ability.
- **Pictures:** `python3 Tools/Preview/fxaudit.py cast` casts them all; `ABILITYOLD=1` before it (or before `shot.sh` with `VIEW=3d`) shows what was there before.
- **Cost:** 18 summons on screen at zoom 1.6 take 20 ms a frame in the preview tools without the graphics card's posing (14 ms built in code); with it a model's corners go up once.
- **Loading:** a player's models are read on another thread as soon as they have the ability, weapon or card (`AbReady`), so the first cast doesn't stall (20 to 50 ms for a big one).

## What weapons, Callings and cards call in

Built Dec 26 (the owner's ask), behind the same switch:

| From | Summons | Blender model |
|---|---|---|
| Callings (Summoner) | Demon, Fairy, Spider | `Demon`, `Fairy`, `Spider` |
| Golem Staff, Bear Totem, Wolf Whistle, Wyvern Staff | Golem, Bear, wolves, Wyvern | `RuneGolem`, `Bear`, `Wolf`, `Wyvern` |
| Treant Rod | Treant | `Treant` |
| Imp Caller | imps | `Imp` |
| Honeybee Staff | bees | `Bee` |
| Sprite Staff, Wisp Lantern | sprites, wisps | `Sprite`, `LanternWisp` |
| Bone Guard | skeletons, the Bone Colossus | `BoneSoldier`, `BoneColossus` |
| World Tree (ult) | butterflies | `Butterfly` |
| Arcanist's weapons | Orbit Shards, Dancing Blades, glyphs, the Grimoire | `OrbitShard`, `DancingBlade`, `Glyph`, `Grimoire` |
| Radiant Orb | Light Orbs | `LightOrb` |
| Nimbus | the cloud | `Nimbus` |
| Bumble Remote | Bumble Bot, its bees | `BumbleBot`, `Bee` |
| Robot weapons | Assault, Tank and Medic Bot | `AssaultBot`, `TankBot`, `MedicBot` |
| Bosses' cards | Stone Sentinel, Wailing Spirit, Storm Orb, Echo, bile ball, tunnel worm | `StoneSentinel`, `WailingSpirit`, `StormOrb`, `Echo`, `BileBall`, `TunnelWorm` |
| A grave (the Lich's card, and his own fight) | headstone, heap, hands | `Headstone`, `GraveHands` |

Still built in code: Warhorn Volley's arrows (plain sticks, up to 640 at once) and the Ballista's flying wreckage.

## The 174

### Arcanist (10)

| Ability | Role | Was | Blender model |
|---|---|---|---|
| Grand Sigil (ult) | Tank | effect | - |
| Kinetic Grasp | Tank | effect | - |
| My Domain (ult) | Tank | effect | - |
| Arcane Tether | Healer | effect | - |
| Possess | Healer | effect | - |
| Sanctum Sigil (ult) | Healer | effect | - |
| Phase Step | DPS | effect | - |
| Runic Array (ult) | DPS | flat drawing | `SpectralBlade` |
| Sigil of Ruin | DPS | effect | - |
| Telekinetic Crush | DPS | effect | - |

### Elementalist (24)

| Ability | Role | Was | Blender model |
|---|---|---|---|
| Aeroaegis | Tank | effect | - |
| Flame Wall | Tank | effect | - |
| Flood | Tank | effect | - |
| Glacial Tomb (ult) | Tank | effect | - |
| Ice Armor | Tank | new | `IceArmor` |
| Lightning Rod (ult) | Tank | its own (`Docs/LightningRodRework.md`) | `ThunderRod` |
| Stone Colossus (ult) | Tank | built in code | `StoneColossus` |
| Vortex (ult) | Tank | effect | - |
| Conduit Web (ult) | Healer | effect | - |
| Eye of Calm (ult) | Healer | effect | - |
| Gust Gate | Healer | effect | - |
| Healing Rain | Healer | effect | - |
| Lumen Ward | Healer | effect | - |
| Sanctum (ult) | Healer | effect | - |
| Static Bubble (ult) | Healer | effect | - |
| Water Ward | Healer | effect | - |
| Blizzard | DPS | effect | - |
| Bullet Rain (ult) | DPS | effect | - |
| Flash Fire (ult) | DPS | effect | - |
| Gale Wall | DPS | effect | - |
| Living Bolt (ult) | DPS | effect | - |
| Meteor | DPS | flat drawing | `Meteor` |
| Rock Gloves (ult) | DPS | flat drawing | `RockGlove` (two) |
| Tsunami | DPS | effect | - |

### Engineer (6)

| Ability | Role | Was | Blender model |
|---|---|---|---|
| Bastion (ult) | Tank | built in code | `VectorBlock` |
| Vector Wall | Tank | built in code | `VectorBlock` |
| Med Pylon | Healer | flat drawing | `MedPylon` |
| Safe Room (ult) | Healer | flat drawing | `Gadgets` (its medkits; the cell is light) |
| Breach (ult) | DPS | flat drawing | `BreachHammer` |
| Drag Pylon | DPS | flat drawing | `DragPylon` |

### Hemomancer (24)

| Ability | Role | Was | Blender model |
|---|---|---|---|
| Blood Golem (ult) | Tank | built in code | `BloodGolem`, a giant risen out of its pool (`Docs/BloodGolemRework.md`) |
| Blood Shell | Tank | effect | - |
| Blood Totem | Tank | flat drawing | `BloodTotem` |
| Blood Wall (the hands that come out of it) | Tank | built in code | `BloodWall` |
| Bloodbath (ult) | Tank | effect | - |
| Exsanguinate | Tank | effect | - |
| Sacrificial Ritual (ult) | Tank | its own (`Docs/SacrificialRitualRework.md`) | `RiteReaper` |
| Vein Tithe (ult) | Tank | effect | `BloodHeart` |
| Blood Freeze | Healer | effect | - |
| Blood Garden (ult) | Healer | built in code | `BloodSapling` |
| Blood Gift | Healer | effect | - |
| Clot Crystals | Healer | built in code | `ClotCrystal` |
| Heart of the Swarm (ult) | Healer | built in code | `BloodHeart` |
| Heartbeat (ult) | Healer | effect | - |
| Martyr | Healer | effect | - |
| Sanguine Rain (ult) | Healer | effect | - |
| Arterial Spray | DPS | effect | - |
| Blood Boil (ult) | DPS | effect | - |
| Blood Debt | DPS | effect | - |
| Blood Ravager (ult) | DPS | built in code | `BloodWidow` |
| Blood Ritual (ult) | DPS | built in code | `BloodImp` |
| Crimson Harvest (ult) | DPS | flat drawing | - (liquid, an effect: `CrimsonHarvestBurst.cs`; `HarvestOrb`, its ball till January 2027, is used by the views other than the 3D one) |
| Thorn Bloom | DPS | effect | - |
| Vein Rush | DPS | effect | - |

### Knight (24)

| Ability | Role | Was | Blender model |
|---|---|---|---|
| Aegis Standard (ult) | Tank | flat drawing | `AegisStandard` |
| Cavalry Call | Tank | built in code | `Lancer` |
| Drawbridge (ult) | Tank | flat drawing | `Drawbridge` |
| Last Stand (ult) | Tank | built in code | `ShieldPlate` |
| Leap Slam | Tank | effect | - |
| Shield Wall | Tank | built in code | `ShieldPlate` |
| Siege Bell | Tank | flat drawing | `SiegeBell` |
| Trojan Horse (ult) | Tank | built in code | `TrojanHorse` |
| Chalice of Life (ult) | Healer | flat drawing | `Chalice` |
| Consecrate | Healer | effect | - |
| Guardian's Oath | Healer | effect | - |
| Hallowed Blade (ult) | Healer | flat drawing | `HallowedBlade` |
| Holy Lance Rain (ult) | Healer | flat drawing | `HolyLance` |
| Lay on Hands | Healer | effect | - |
| Pilgrim's Standard (ult) | Healer | flat drawing | `PilgrimsStandard` |
| Sanctum Glass | Healer | flat drawing | `SanctumGlass` |
| Ballista (ult) | DPS | flat drawing | `Ballista`, `BallistaBolt` |
| Bladed Dive | DPS | effect | - |
| Caltrop Run | DPS | built in code | `Caltrop` |
| Cannon Call | DPS | flat drawing | `Cannonball` |
| Excalibur (ult) | DPS | built in code | `Excalibur` |
| The Gauntlet | DPS | effect | - |
| War Standard (ult) | DPS | flat drawing | `WarStandard` |
| Warhorn Volley (ult) | DPS | flat drawing | `Warhorn` |

### Ninja (24)

| Ability | Role | Was | Blender model |
|---|---|---|---|
| Bamboo Grove | Tank | flat drawing | `BambooStalk` |
| Ceremonial Armor | Tank | flat drawing | `CerePlate` |
| Dragon's Dogma (ult) | Tank | flat drawing | `SpiritDragon` |
| Five Shadow Gong (ult) | Tank | flat drawing | `ShadowGong` |
| Shadow Clone | Tank | Blender already | the hero models |
| Smoke Bomb | Tank | effect | - |
| Spirit Avatar (ult) | Tank | built in code | `SpiritAvatar` |
| Thousand Clones (ult) | Tank | Blender already | the hero models |
| Astral Projection (ult) | Healer | Blender already | the hero models |
| Blossom Storm (ult) | Healer | effect | - |
| Chakra Reserves | Healer | effect | - |
| Healing Dash | Healer | effect | - |
| Pressure Point Press (ult) | Healer | effect | - |
| Shadow Clone Medics (ult) | Healer | Blender already | the hero models |
| Spirit Ward | Healer | flat drawing | `Talisman` |
| Substitution | Healer | effect | - |
| Blade Fan | DPS | flat drawing | `WeaponsNinja` (its Kunai) |
| Death Lotus (ult) | DPS | effect | - |
| Forbidden Path (ult) | DPS | built in code | `ForbiddenBeast` |
| Hundred Paper Cranes (ult) | DPS | flat drawing | `WeaponsThrown` (its PaperCrane) |
| Oni Mask (ult) | DPS | built in code | `OniMask` |
| Senbon Seekers | DPS | flat drawing | `WeaponsThrown` (its Senbon) |
| Shadow Step | DPS | effect | - |
| Vanish | DPS | effect | - |

### Soldier (24)

| Ability | Role | Was | Blender model |
|---|---|---|---|
| A Literal Tank (ult) | Tank | built in code | `LiteralTank` |
| Armor Drop (ult) | Tank | flat drawing | `ArmorCrate` |
| Barrier | Tank | effect | - |
| Bulldoze | Tank | effect | - |
| Deployable Cover | Tank | built in code | `Cover` |
| Fortress (ult) | Tank | built in code | `RampartPlate` |
| Juggernaut Suit (ult) | Tank | flat drawing | `JuggPlate` |
| Roar | Tank | effect | - |
| Adrenaline Shot | Healer | effect | - |
| Decoy Dummy | Healer | built in code | `DecoyDummy` |
| Deployable Medkit | Healer | flat drawing | `Gadgets` |
| Field Hospital (ult) | Healer | flat drawing | `Shrine` (its shrine; the cell is light) |
| Rescue Hounds (ult) | Healer | new | `RescueHound` |
| Lifeline (ult) | Healer | effect | - |
| Mend Pulse | Healer | effect | - |
| Supply Drop (ult) | Healer | flat drawing | `SupplyCrate` |
| Airstrike | DPS | flat drawing | `Jet` |
| Attack Helicopter (ult) | DPS | flat drawing | `Helicopter` |
| Claymore | DPS | built in code | `Claymore` |
| Deployable Turret (ult) | DPS | flat drawing | `DeployTurret` |
| Orbital Laser (ult) | DPS | effect | - |
| Poison Dart | DPS | effect | - |
| Rocket Drop (ult) | DPS | flat drawing | `RocketPod` (with the rocket in flight; its fire is `RocketDropFx.cs`) |
| Tactical Vest | DPS | flat drawing | `Gadgets` (three) |

### Summoner (24)

| Ability | Role | Was | Blender model |
|---|---|---|---|
| Bone Phalanx (ult) | Tank | built in code | `BoneSoldier` |
| Earthquake | Tank | built in code | `Burrower` |
| Force Pact | Tank | effect | - |
| Golem Wall | Tank | built in code | `BasaltGolem` |
| Iron Armadillo (ult) | Tank | built in code | `IronArmadillo` |
| Stampede | Tank | built in code | `Bison`, `Boar`, `Stag` |
| Tidal Tusker (ult) | Tank | built in code | `TidalTusker` |
| Titan (ult) | Tank | built in code | `RuneGolem` |
| Honey Raid (ult) | Healer | built in code | `HoneyBee` |
| Mending Web | Healer | flat drawing | `MendingSpider` |
| Octopus Familiar | Healer | built in code | `Octopus` |
| Phoenix | Healer | built in code | `Phoenix` |
| Sleepy Cat (ult) | Healer | flat drawing | `SleepyCat`, `SleepyCatNap` |
| Soul Lantern | Healer | built in code | `SoulLantern` |
| Tortoise Oracle (ult) | Healer | built in code | `TortoiseOracle` |
| World Tree (ult) | Healer | built in code | `WorldTree` |
| Alpha Call | DPS | built in code | `Wolf` |
| Bat Swarm | DPS | built in code | `Bat` |
| Brood Queen (ult) | DPS | built in code | `BroodQueen`, `Broodling` |
| Hydra | DPS | built in code | `Hydra` |
| Land Shark | DPS | built in code | `LandShark` |
| Legion (ult) | DPS | built in code | `Wolf` |
| Mammoth Fall (ult) | DPS | built in code | `Mammoth` |
| Rodent Minigun (ult) | DPS | flat drawing | `Mouse`, `Rat`, `Hamster`, `RodentPortal` |

### From a card, a weapon or a boss (14)

| Ability | Role | Was | Blender model |
|---|---|---|---|
| Blink | any | effect | - |
| Bone Prison | any | built in code | `PrisonRib` |
| Meteor Call | any | built in code | `Meteor` |
| Overdrive | any | effect | - |
| Rod Cage | any | built in code | `StormRod` |
| Royal Dive | any | effect | - |
| Salute | any | effect | - |
| Scythe Throw | any | built in code | `Scythes` |
| Shockwave | any | effect | - |
| Starburst | any | effect | - |
| Stun Gun | any | effect | - |
| Swallow | any | effect | - |
| Totality | any | effect | - |
| Turret | any | built in code | `Sentry` |
