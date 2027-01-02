# Ability sounds: unique audio for every ability

Status: **built** (November 2026): every ability below has its own cues, in the seven `Game/<Kit>AbilitySoundBank.cs` banks. Same recipe as
`Docs/WeaponSounds.md`: new `Sfx` ids named after the ability (`python3 Tools/Ids/ids.py --fix`), recipes in the kit's
`Game/<Kit>AbilitySoundBank.cs`, swapped in where the ability casts, lands, holds and ends; impact feedback (`Hit`,
`Clang`, `Explode`) stays shared. No protocol bump (`Session.IdsHash`).

**Ability shots** (fixed, protocol 581): a bullet an ability spawns used to play the player's weapon sound (Combat.cs `ShotSound`).
The host sends a shot's sound in `Msg.Spawn` when it isn't its kind's or weapon's own, so clients agree (test `abilityshots`). A shot spawned while casting is silent, and ability code sets `shotSfx = Sfx.X` around its `SpawnBullet` calls (then
`shotSfx = null`) to give its shots a sound: Ballista bolts, Hazard Foam globs, Astral Projection bolts,
Lightning Rod, Possess, Rocket Drop, Soul Lantern, Telekinetic Crush, Blade Fan, Stun Gun.

Already unique: Attack Helicopter, Ceremonial Armor, Decoy Dummy, Deployable Cover, Deployable Turret, Dragon's Dogma,
Flood, Gale Wall, A Literal Tank, Orbital Laser, Rodent Minigun, Siege Bell, Sleepy Cat, Warhorn Volley, Water Ward,
Bullet Rain, Starburst, Turret, Shadow Step, Vanish, Blade Fan, Death Lotus.

## To do, by kit ([U] ultimate; G = only shared cues, B = borrows another's cues, S = silent)

- **Soldier**: G Adrenaline, Airstrike, Barrier, Bulldoze, Claymore, Mend Pulse, Poison Dart, Roar,
  Tactical Vest, Armor Drop [U], Field Hospital [U] (also the Engineer's Safe Room cast), Fortress [U], Juggernaut Suit
  [U], Lifeline [U], Supply Drop [U]. B Hazard Foam [U] (TankGasHiss), Rocket Drop [U] (LitTank*, KnuckleRocket).
- **Knight**: S Leap Slam. G Aegis/Pilgrim's/War Standard [U], Bladed Dive, Caltrop Run, Cannon Call, Cavalry Call,
  Chalice of Life [U], Consecrate, Drawbridge [U], Gauntlet, Guardian's Oath, Hallowed Blade [U], Last Stand [U], Lay on
  Hands, Shield Wall. B Ballista [U] (ShotCannon, CoverBreak), Excalibur [U] (Light*, SiegeBell), Holy Lance Rain [U]
  (LanceImpactSfx), Sanctum Glass (FrostShatter), Trojan Horse [U] (Cover*, ShotBow).
- **Elementalist**: G Aeroaegis (now its storm's four: Cast, Whirl, Turn, Lift), Blizzard, Flame Wall, Frost Nova, Healing Rain, Lumen Ward, Meteor, Tsunami, Flash
  Fire [U], Glacial Tomb [U], Lightning Rod [U], Living Bolt [U], Static Bubble [U], Conduit Web [U], Sanctum [U], Eye of
  Calm [U], Vortex [U], Stone Colossus [U]. B Gust Gate (DodgeSwish, GaleCast), Rock Gloves [U] (KnuckleImpact, Stone*).
- **Summoner**: G Alpha Call, Bat Swarm, Earthquake, Force Pact, Golem Wall, Hydra, Land Shark, Mending Web, Phoenix,
  Soul Lantern, Stampede, Bone Phalanx [U], Brood Queen [U], Honey Raid [U], Legion [U], Titan [U], Tortoise Oracle [U],
  World Tree [U]. B Iron Armadillo [U] (StoneSlam), Mammoth Fall [U] (RodentPortal), Octopus Familiar (WwSplash),
  Tidal Tusker [U] (WwCast, WwSplash).
- **Hemomancer**: G Arterial Spray, Blood Debt, Blood Freeze, Blood Gift, Blood Shell, Blood Totem, Blood Wall, Clot
  Crystals, Exsanguinate, Martyr, Vein Rush, Bloodbath [U], Blood Boil [U], Blood Garden [U], Blood Ravager [U], Blood
  Ritual [U], Crimson Harvest [U], Heartbeat [U], Heart of the Swarm [U], Sanguine Rain [U], Vein Tithe [U].
  B Blood Golem [U] (Blast*, WwSplash), Sacrificial Ritual [U] (Blast*), Thorn Bloom (BlastWhirl).
- **Ninja**: G Chakra Reserves, Healing Dash, Shadow Clone, Smoke Bomb, Spirit Ward, Substitution, Blossom Storm [U],
  Spirit Avatar [U], Thousand Clones [U]. B Astral Projection [U], Bamboo Grove (StoneSlam), Five Shadow Gong [U],
  Forbidden Path [U], Hundred Paper Cranes [U], Oni Mask [U] (DogmaRoar), Pressure Point Press [U], Senbon Seekers,
  Shadow Clone Medics [U] (the Ninja DPS's NinjaVanish/StepStrike/FanOpen and the Katana's cues).
- **Arcanist, Engineer, cards**: G Arcane Tether, Kinetic Grasp, Possess, Telekinetic Crush, Grand Sigil [U], My Domain
  [U], Runic Array [U], Sanctum Sigil [U]; Drag Pylon, Med Pylon, Vector Wall, Bastion [U], Breach [U], Safe Room [U];
  cards Blink, Overdrive, Shockwave, Stun Gun, Royal Dive, Scythe Throw.
