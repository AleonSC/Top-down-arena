# Upgrade pools: class and weapon cards

**Status: steps 1-13 built (Nov 2026, protocol 327).** Every class and weapon (Out of Ammo too) has its cards.

## Why

The owner wants more upgrade cards, many of them only for one class or weapon, without flooding everyone's pool.
The Nov 2026 audit of `Core/Upgrades.cs` found:

- **Filters mostly exist.** A card can need a role (`Role`), an ability you have (`RequiresAbility`), one exact weapon
  (`RequiresWeapon`) or the Expanding arena (`NeedsExpanding`). A card that fails its filter is never offered, so it
  can't crowd anyone else's pool. Only one weapon card exists (Warding Ink, Spirit Chalk) and no class-only card.
- **255-card cap.** A card's id is its index in `Upgrades.All`, sent as one byte (`Msg.Upgrades`, the snapshot's
  `Offer`, shop shelves, chest loot). About 158 are used (104 written cards + 54 class-ability cards). With 59
  weapons, two cards each would pass the cap.
- **Append-only list.** Inserting a card renumbers every card after it, so new groups are chained onto the end
  (`WithClassAbilities`, `WithMilestones`, `WithBuilders`), and `Tests/Expansion.cs:1359` fails as soon as any card
  comes after the vector cards. Saves store card names (`RunSaves.cs`), so only the network cares about ids.
- **No class filter, no weapon list.** A "Knight only" or "any Knight melee weapon" card can't be written today.
- **Mods, legendaries and milestones ignore your weapon.** `ModOffer`, `LegendaryOffer` and `MilestoneOffer` don't
  take a weapon, so a weapon-specific card of those rarities would never be offered (`RequiresWeapon` reads "no weapon
  passed" as "not yours"). The optional `weapon`/`expanding` parameters make this easy to miss.

## Decisions (owner, Nov 2026)

| Question | Decision |
|---|---|
| Card id size | **2 bytes** (protocol bump) |
| Where cards live | **Per-class files**, gathered like `Upgrades.Abilities` |
| New filters | **`Kit`** (class only) and **`Weapons`** (any of a list) |
| Mod / legendary / milestone offers | **Weapon-aware** |
| Odds of "your" cards vs general ones | **By count, as now**: more cards for a weapon means they turn up more often for it |

## Steps

### Step 1: 2-byte card ids (built, protocol 309)

- Card ids cross the wire as `Int16` everywhere: `Msg.Upgrades` (`Game.BroadcastUpgrades`, read in `GameNet.cs`: the
  taken count and each id) and the snapshot's `Offer` (`GameNet.cs`) moved from one byte; the shop shelf
  (`Shop.SyncShop`) and chest loot (`Props.SyncLoot`) already used `Short`. `Msg.Pick` sends an offer index, the shop
  and dev spawn send `Int32`: unchanged. Limit: 32,767 cards.
- An empty offer slot (`-1`) now arrives as `-1` (one byte wrapped it to 255).
- Test: suite `cardids` (`CardIdWireTest`, `Tools/SimTest/Tests/Upgrades.cs`).

### Step 2: one offer context, weapon-aware offers (built, no wire change)

- `OfferCtx` (`Core/Upgrades.cs`: role, class, 1st ability, picks, weapon, Expanding arena) is the one argument every
  offer takes: `Available`, `RollOffer`, `PrizeOffer`, `RandomOfRarity`, `ModOffer`, `LegendaryOffer`,
  `MilestoneOffer`. The old loose parameters are gone.
- In a match, `Game.OfferFor(p)` builds it (`OfferCtx.Of(p, ExpandingOn)`): `Game.cs` (`NextOffer`), `Shop.cs`,
  `Props.cs`, `DevTools.cs`, `BossLab.cs`, `DevDock.cs`. Mod, legendary and milestone offers, a chest's legendary and
  the dev spawn sheet now also see your weapon and the arena.
- `BuildPower` (boss health scaling) builds `new OfferCtx(role, ability, taken)` with no weapon: a typical build of any
  weapon, so weapon-only cards never count toward it.
- Tests use the constructor. Test: suite `offers` (`OfferWeaponTest`, `Tools/SimTest/Tests/Upgrades.cs`).

### Step 3: `Kit` and `Weapons` filters (built, no wire change)

- `UpgradeDef.Kit`: only offered to that class. `UpgradeDef.Weapons`: only offered if your weapon is on the list
  (`RequiresWeapon` is gone; Warding Ink is `Weapons = { SpiritChalk }`). Both are checked in `Upgrades.Available`.
- `OfferCtx.Kits` is a bit per class (`HasKit`). Anyone but a Wildcard has one: their class (the constructor defaults
  it to the class of the 1st ability). **A Wildcard** has no class of its own, so it counts as the class of its
  1st ability, its weapon and its second ability (`Player.StartBonus`): any of those classes' cards can turn up.
- The Dev dock's Spawn-an-upgrade sheet tags a filtered card with whose it is (`Upgrades.FilterNote`: "Knight",
  "Spirit Chalk", "Knight · 2 weapons"), and "... only" when it isn't for the chosen player. Preview:
  `DEVSHEET=4 UPRARITY=2 UPSCROLL=2000 Tools/Preview/shot.sh <name> dev`.
- Test: suite `cardfilters` (`CardFilterTest`, `Tools/SimTest/Tests/Upgrades.cs`).

### Step 4: per-class card files (built, protocol 311)

- Each class keeps its own cards beside its abilities: `Game.SoldierCards` (`Abilities.cs`), `ElementalistCards` and
  `SummonerCards` (`Minions.cs`), `KnightCards` (`Knight.cs`), `NinjaCards` (`Ninja.cs`), `HemomancerCards`
  (`Hemomancer.cs`). The 37 Rare ability cards (and Warding Ink, a Summoner weapon card) moved there.
- `Upgrades.All = Gather(general cards, ClassAbilityCards(), Milestones(), VectorCards(), each class's list in Kit
  order)`. The `With...` chain is gone. `Gather` stops the game at start-up if two cards share a name.
- **Order rule:** ids are positions. Host and client share a protocol and saves name their cards, so a card can go
  anywhere: add it to its class's list (or the general list) and bump `Session.ProtocolVersion`.
- Cards per class today: Soldier 8, Elementalist 0, Summoner 2, Knight 9, Ninja 9, Hemomancer 9.
- Test: suite `classcardlists` (`ClassCardListsTest`: each list holds only its class's cards, nothing class-specific is
  left in the general list, names are unique). `Tests/Expansion.cs` no longer needs the vector cards last.

### Step 5: fill the ability gaps (built, protocol 312)

Owner decision: the first batch gives a Rare card to every 1st ability that has none, so each class has one per
1st ability like the Knight, Ninja and Hemomancer do (9 each). Style matches the existing ones (Bastion, Earthshaker):
Rare, `RequiresAbility`, `MaxStacks = 2`, two numbers per card. Each needs a `Stats` field read by the ability's code
and a sim check that the number changes. They go in the class's own list (`Game.ElementalistCards`, ...); protocol bump.

**Elementalist** (0 today → 9)

| Ability | Card | Effect (per stack) |
|---|---|---|
| Aeroaegis | Eye of the Storm | The vortex lasts 1.5 s longer and reflected bullets hit 50% harder |
| Frost Nova | Permafrost | Freezes 1 s longer and reaches 30% farther |
| Flame Wall | Inferno | The wall stands 2 s longer and burns 50% hotter |
| Healing Rain | Monsoon | The rain is 40% wider and heals 40% more |
| Gust Gate | Jet Stream | The ring lasts 3 s longer and its speed boost 1 s longer |
| ~~Energy Ward~~ | ~~Overcharged Ward~~ | (retired with Energy Ward) The bubble soaks 50% more, and gives back 25% more of what it soaked as healing (50% → 75%) |
| Lumen Ward | Dawnlight | The cone lasts 2 s longer and heals 30% more |
| Meteor | Cataclysm | Hits 50% harder and 30% wider |
| Blizzard | Whiteout | The storm is 40% bigger and lasts 2 s longer |
| Tsunami | Riptide | The wave is 40% wider and enemies stay wet 4 s longer |

**Summoner** (1 today: Soul Lantern → 9)

| Ability | Card | Effect (per stack) |
|---|---|---|
| Golem Wall | Basalt Hide | Golems have 50% more health |
| Earthquake | Deep Tremor | The Burrower tunnels 1.5 s longer and hits 50% harder |
| Force Pact | Kindred Bond | Your pact enemy has 50% more health and comes back 5 s sooner |
| Mending Web | Silk Choir | Webs reach 140 px farther between walls and last 3 s longer |
| Phoenix | Rebirth Flame | The phoenix stays 4 s longer, and the people it revives get 25% more health |
| Bat Swarm | Blood Bats | Bats bite 40% harder and hunt 2 s longer |
| Hydra | Venom Glands | The hydra's venom slows its target 30% for 1.5 s (60% with two), and the hydra stays 2 s longer |
| Alpha Call | Pack Leader | Blood Scent lasts 3 s longer and your minions start it 1 stack higher (up to one below a lunge) |

**Soldier** (8 today → 9)

| Ability | Card | Effect (per stack) |
|---|---|---|
| Pill Mortar | Field Surgeon | 3 more orbs, and each heals 5 more |

Effect of the batch on the pool: an Elementalist's Rare pool goes from 8 general cards to 9 (8 + its own one); a card
for your 1st ability is then about 1 in 9 of your Rare cards, the same as for the other classes.

Owner change (Nov 2026): Fourth Head, and the extra sprites and bats, repeated what mastering those abilities already
gives (a fourth head, 8 sprites, 14 bats), so they became Venom Glands, healing sprites and harder-biting bats.

Built: the cards sit in `Game.ElementalistCards`, `Game.SummonerCards` and `Game.SoldierCards`; their numbers are
`Stats` fields (`Upgrades.cs`, "Elementalist abilities" / "Summoner abilities") read where each ability is cast
(`Minions.cs` `KitAbility`, `LumenWard.cs`, `Tsunami.cs` (each wave carries its `HalfWidth`), `Earthquake.cs`,
`ForcePact.cs` (`PactRespawn`), `Hydra.cs` (venom bolts carry `SlowAmt`), `PillMortar.cs`, `EnergyPayback`,
`ScentStartFor`). A golem's health bar now reads against its own `MaxHp`, so Basalt Hide's extra health shows.
Test: suite `abilitycards` (`Tools/SimTest/Tests/AbilityCards.cs`).

After this batch: one card per class (`Kit`), then weapon cards class by class.

### Step 6: one card per class (built, protocol 313)

One `Kit` card per class, offered to every player of that class (a Wildcard: the classes its gear comes from). Rare,
`MaxStacks = 2`. Each leans on what the class already is (its lobby blurb) and doesn't repeat a mastery or a general card.

| Class | Card | Effect (per stack) | Why |
|---|---|---|---|
| Soldier | Quartermaster | Health orbs and medkit orbs you pick up heal 30% more, and your 2nd, 3rd or 4th abilities recharge 10% faster | Guns and gear: the class that lives off pickups and kit |
| Elementalist | Arcane Surge | Casting your 1st ability makes your weapon fire 25% faster for 3 s | Spells feed the staff |
| Summoner | Pack Bond | Every minion of yours (weapon and ability) takes 25% more before it breaks or falls, and hits 15% harder | The class is its minions |
| Knight | Plate Armour | Take 8% less damage, and your swings cut bullets out of the air 20% farther out | Armoured melee that cuts bullets |
| Ninja | Ghost Step | +6% move speed, and for 1 s after you dodge you take 30% less damage (a second copy: 2 s) | Fast, slippery |
| Hemomancer | Bloodthirst | Abilities cost 20% less health, and each kill heals you 2 | Health is its resource |

Built (owner approved all six): each sits in its class's list with `Kit` set. `Stats`: `OrbHealMult`, `BonusCdMult`
(`Game.Cooldown`, slots 1-3), `SurgeRate` (`Player.SurgeT`, set in `CastAbility` on a 1st ability cast, read by
`FireRate`, sent in the snapshot so your own firing speeds up), `MinionDmgMult` / `MinionToughMult` (`SpawnMinion`:
`Power` and `BlockHp`, a staggered minion's recovery, thralls' health), `CutReachMult` (`Knight.cs` bullet cutting),
`GhostCut` / `GhostTime` (`Player.GhostT`, set on a dodge in `Dodge.cs`, read in `Damage`), `HealthCostMult`
(`PayHealth`) plus `KillHeal`. Test: suite `abilitycards`, its class card checks.

### Step 7: Knight weapon cards (built, protocol 314)

One Rare card per Knight weapon (`Weapons = { that weapon }`, `MaxStacks = 2`), offered only while you hold it. Each
sharpens what the weapon already does and doesn't repeat a general card (damage, swing speed, reach via Piercing).

| Weapon | Card | Effect (per stack) |
|---|---|---|
| Warhammer | Quake Hammer | The slam circle is 20% wider and stuns 0.3 s longer |
| Lance | Breacher | Breaching Thrust shoves 30% farther, and Impact damage is 50% higher |
| Halberd | Long Haft | The blade reaches 15% farther and sweeps 20° wider (both stances, Hook and Whirl) |
| Quarterstaff | Pilgrim's Staff | Each hit heals 1 more, and Radiance fills 25% faster |
| Lightbringer | Daybreak | The light gauge fills 30% faster and the Sunlance heals 30% more |
| Censer | Thick Incense | Incense clouds are 30% bigger and last 2 s longer |
| Twin Blades | Whirling Sabres | The thrown sabres follow the cursor 25% longer and hit 30% harder |
| Greatsword | Lunar Arc | Skewer and Hurl reaches and throws 25% farther and hits 30% harder |
| Rapier | Duelist's Edge | Each stab skewers 1 more bullet, and Tempo holds 0.5 s longer |
| Arc Knuckles | Live Wire | Chain Fist reaches 25% farther, and the Meteor Hammer and Counter Hammer stun 0.3 s longer |

Built (owner approved all ten): in `Game.KnightCards`, each with `Weapons = { its weapon }`. Hooks: `Game.HammerR`
(the slam and its charge outline, `WorldShots.cs`), the Breaching Thrust's `Knock` and `LanceBump` / `LanceWallImpact`,
the Halberd's reach and `sweep`, the Quarterstaff's `HealPerHit` and `StaffGainMult`, `LightLanded` (`Player.LightCarry`
keeps the fraction) and `LandSunlance`, `AddZone` for every `ZoneKind.Incense` cloud, `HostTwinFang` and `FangHurt`,
`TickRapier`'s grace and the Rapier's skewer cap,
`KnuckleChainRange` (and the reticle in `ArcKnucklesLook.cs`) and the hammers' stun.
Test: suite `abilitycards`, its Knight weapon checks.

### Step 8: Ninja weapon cards (built, protocol 315)

One Rare card per Ninja weapon (`Weapons = { that weapon }`, `MaxStacks = 2`), offered only while you hold it.

| Weapon | Card | Effect (per stack) |
|---|---|---|
| Kusarigama | Heavy Weight | The Slam is 25% wider and stuns 0.4 s longer |
| Bo Staff | Iron Bo | The stance changes (Pole Kick, Floodgate) push 40% farther, and Whirlpool and Heaven Pillar hit 30% harder |
| Fuma Shuriken | Long Loop | The throws reach 20% farther, and the Orbit circle and its moves are 20% wider |
| Acupuncture Needles | Potent Dose | The Acupuncture Needles and the Straw Doll heal 30% more, and the palm thrust drives needles out 30% harder |
| Spirit Fan | Gale Fan | The Draw and the Great Fan reach 25% farther, and it heals 30% more |
| Ofuda | Blessed Paper | The Paper Serpent is 8 charms longer, the Torii Gate 25% wider, and both heal 30% more |
| Shuriken | Barbed Stars | Every star skips once more, and its skips hit 40% harder |
| Katana | Honed Edge | The Momentum Burst shoves 30% farther, and caltrops last 2 s longer |
| Kunai | Shadow Mark | The blink's hit deals 40% more, and marks last 2 s longer |
| Nunchaku | Iron Links | The Windmill's wheels are 25% wider, and each shot thrown back out as you return to Storm deals 3 more |
| Nodachi | Tamahagane | The sweeps, Kabuto-wari and Issen reach 15% farther, and Mamori's moves block shots in a 30° wider cone |

Built (owner approved all nine): in `Game.NinjaCards`. Hooks: `KusariSlamR` (width) and the Slam's `Swing.Stun`,
the Bo Staff's stance changes' push and both finishers (`PlayBo`, `BoStaff.cs`), `Game.FumaThrowFar` (the Fuma's throws) and
`Game.FumaR` (the Orbit circle, Reversal ring and its look in `FumaLook.cs`), `DoseAlly` / `PoisonHit`
(`DoseMultOf`), the Spirit Fan's reach (`FanReachOf`, `GreatFanReachOf`) and healing (`FanHeals`), `BurstWard` (radius, heal reach, heal), the Shuriken's skips
(`Shuriken.cs`), the Momentum Burst's push and the tossed caltrops' life, `ShadowKunaiLanded` and `NinjaHitMult`
(`Player.BlinkBoost`, set by the blink and spent with the ambush). Test: suite `abilitycards`, its Ninja checks.

### Step 9: Hemomancer weapon cards (built, protocol 316)

One Rare card per Hemomancer weapon (`Weapons = { that weapon }`, `MaxStacks = 2`), offered only while you hold it.

| Weapon | Card | Effect (per stack) |
|---|---|---|
| Blood Lash | Crimson Whip | The whip reaches 20% farther, each enemy holds one more link, and each Clot stack cuts 1% more damage |
| Gore Mortar | Deep Pool | The pools it leaves are 30% bigger and last 2 s longer |
| Leech Tendrils | Hungry Tendrils | The tendrils heal you 30% more and hit 15% harder |
| Transfusion Darts | Generous Blood | The darts and Full Draw heal 30% more, for the same cost |
| Sanguine Orb | Rich Blood | The heal reserve fills 30% faster, and the healing coat heals 30% more |
| Vein Tether | Lifeline | 15% more of the beam's damage heals (40% → 55%) |
| Needle Swarm | Hemophilia | The Needle Swarm bursts an enemy one bleed stack sooner (5 → 4), 30% wider |
| Implosion | Event Horizon | Pulls enemies in from 30% farther, and the falling moons and the blast hit 40% harder |
| Embolus Spears | Burst Vessels | Both bursts (Clot Rain, Great Embolus) are 30% wider and hit 30% harder |
| Blood Brawler | Puppeteer | The Puppet Flail swings one more round before the slam |

Built (owner approved all nine): in `Game.HemomancerCards`. Hooks (all in `Hemomancer.cs`): the lash's reach and
`ClotCut`, the clot's `Pool` / `PoolTime`, the grasp's `Dmg`, the dart's `HealAlly`, `ReserveGain`
and the coat's healing, `VeinSteal`, `BloodBoltBleed` (stacks needed, radius), `Collapse` (the crush and its pull radius),
the spear's `Pierce` and `TickSpearPickups`. Test: suite `abilitycards`, its Hemomancer checks.

### Step 10: Summoner weapon cards (built, protocol 317)

One Rare card per Summoner weapon (`Weapons = { that weapon }`, `MaxStacks = 2`), offered only while you hold it.
Spirit Chalk already has its card (Warding Ink), so it gets none here.

| Weapon | Card | Effect (per stack) |
|---|---|---|
| Golem Staff | Granite Golem | The staff's Golem takes 40% more before it breaks, and the boulder crushes 20% wider |
| Bone Guard | Ossuary | Cages hold 0.5 s longer, and the skeletons shoot 30% faster |
| Bear Totem | Deep Claws | The claws reach 15% farther, and their bleed is 30% stronger |
| Sprite Staff | Wildfire Seeds | The firefly hops to 1 more enemy, and the sprites heal 20% more |
| Treant Rod | Deep Roots | The root reaches 20% farther, and its healing is 30% stronger |
| Wolf Whistle | Alpha Pack | Pounces hit 30% harder, and Moon Howl stuns 0.3 s longer |
| Wisp Lantern | Will-o'-Wisp | One more wisp orbits you and joins every step |
| Imp Caller | Imp Horde | Hold 1 more imp, and they come 20% faster |
| Honeybee Staff | Bigger Hive | A harvest bursts into one more bee, and the honey puddles spread 20% wider |

Built (owner approved all eight): in `Game.SummonerCards`. Hooks: `MinionTough` (Pack Bond and Granite Golem, used at
spawn and when a staggered minion recovers), the boulder's `Splash`, `BoneDartHit`'s cage time, the minion attack rate
for Bone Guard's skeletons, `FireBearClaws` (reach, bleed), the firefly's `Hops` and the staff sprites' `HealRate`
(`SpawnMinion`, not cast ones), the Treant Rod's root reach and `RootHeal`, the Wolf Whistle pounce,
`CompanionCount` (wisps and imps) and the imps' `CompanionCd`. Test: suite `abilitycards`, its Summoner checks.

### Step 11: Soldier weapon cards (built, protocol 320)

One Rare card per Soldier weapon (`Weapons = { that weapon }`, `MaxStacks = 2`), offered only while you hold it. The
Twin Rifle's Auto variant shares its card; Out of Ammo plays too differently and gets none in this batch.

| Weapon | Card | Effect (per stack) |
|---|---|---|
| Scattergun | Point Blank | The close-range double-damage zone reaches 30% farther, and its shove is 30% harder |
| Flak Cannon | Wide Burst | Flak bursts are 25% wider, and Fire for Effect recharges 1 s sooner |
| Riot Repeater | Crowd Control | Suppression builds 50% faster, and its rubber balls bounce to 1 more enemy |
| Air Cannon | Undertow Pump | The Undertow meter fills 30% faster, and the health orbs it knocks loose heal 30% more |
| Revolver | Hot Lead | Reloads 25% faster, and the heavy last round deals triple instead of double |
| Mender's Bow | Steady Draw | A full draw comes 20% sooner, and arrows pierce 1 more |
| Twin Rifle (and Auto) | Kill Zone | The Twin Rifle fires 2 more bursts before it reloads, and reloads 30% faster; the Auto's crossfire hits for 1.75× instead of 1.5×, in a 40% wider zone |
| Railgun | Supercharge | The charged path lasts 0.5 s longer and burns 40% harder |
| Burst SMG (now the Healer's) | Redline | 2 more rounds a burst, and its bursts come 20% faster |
| Double Barrel | Quick Loader | Reloads 25% faster, and its pellets keep full damage 30% farther (the 4th-key Double Barrel has no recoil: the recoil is the Scattergun's Alt) |

Built (owner approved all ten): in `Game.SoldierCards`. Hooks: `PointBlankMult` (reach, shove), the Flak shell's
`Splash` and `FfeCooldown` (host and your own cooldown), `SuppressHit` and `FireRiot`, `RepelGain` and the tiny orbs'
`Orb.Boost`, the Revolver's reload and heavy rounds, `BowFull` (the Mender's Bow only) and the arrows' `Pierce`,
`Game.TwinMagOf` and the reload, `CrossfireMult` / `Game.CrossZone` (the Auto), the ion trail's `Time` and `Dps`,
`Game.SmgRoundsOf` and the automatic interval, `DbReload` and `Game.DbFullOf` (and the pellets' fade in `DoubleBarrelLook.cs`). The 4th-key Double
Barrel has no recoil, so Quick Loader's second effect became a longer full-damage range. Test: suite `abilitycards`,
its Soldier checks.

### Step 12: Elementalist weapon cards (built, protocol 326)

One Rare card per Elementalist weapon (`Weapons = { that weapon }`, `MaxStacks = 2`), offered only while you hold it.

| Weapon | Card | Effect (per stack) |
|---|---|---|
| Flamethrower | Napalm | The stream reaches 15% farther, and its burn is 40% hotter |
| Frost Lance | Glacier | The icicle is 20% longer, and its slow is 15% stronger (30% → 45%) |
| Storm Hammer | Stormcaller | The hammer's lightning arcs to 1 more enemy, Ricochet bounces once more, and its arcs hit 40% harder |
| Radiant Orb | Sunstone | The orb, its spike and Supernova are 30% bigger, and it heals 30% more |
| Chain Light | Prism | It locks on from 20% farther and its chain is 1 link longer |
| Nimbus | Cloudburst | The rain circle is 30% wider and heals 30% more |
| Fireball | Wildfire | The burn is 50% hotter and lasts 1 s longer |
| Arc Lightning | Static Field | A full charge comes 25% sooner, and the stun lasts 0.2 s longer |
| Ice Shards | Frozen Halo | The orbit holds 2 more shards, and they launch at enemies 25% farther out |
| Stonespear | Tectonic | One more spear a side, and the slam reaches 20% farther |

Built (owner approved all nine; Thunderhead was taken, so the Storm Hammer's card is Stormcaller): in
`Game.ElementalistCards`. Hooks: the flames' reach and `Ignite`, the icicle and splinters' reach and `Slow`,
`Electrify` (jumps, arc damage), `Game.RadiantSize` and the orb's heal, `Game.LiveReachOf` / `LiveLinksOf`,
the Nimbus rain (`Nimbus.cs` and its look), the Fireball's `Ignite` and `Bullet.IgniteBonus`, `BowFull` (Arc
Lightning) and its stun, `Game.OrbitCap` and the shards' launch range. Test: suite `abilitycards`, its Elementalist checks.

### Step 13: Out of Ammo (built, protocol 327)

Owner pick: **Gun Kata** (Rare, `Weapons = { OutOfAmmo }`, `MaxStacks = 2`): the rifle arms swat bullets 25% farther out
(72 → 90 px) and recover 30% faster (`AmmoSwat`, `Stats.SwatReachMult` / `SwatCdMult`). In `Game.SoldierCards`.
Test: suite `abilitycards`, the Gun Kata check.
