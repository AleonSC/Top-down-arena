# Legendaries for the last six bosses

Status: **building** (Dec 1 2026): the Colossus's, Duelist's, Lich's, Storm Herald's and Devourer's sets are built (ColossusLoot.cs, DuelistLoot.cs, LichLoot.cs, HeraldLoot.cs, DevourerLoot.cs). Bone Prison mastered: 6 s and +50% (not gapless: the gap is what funnels enemies at you). Salute has no bow before the dash (a gold flourish at the start instead): a delay would leave you standing in fire. The owner chose the set below (each card one of the boss's own moves turned to
your side, like the Warden's). Built one boss at a time, in Campaign order: Colossus, Duelist, Lich, Storm Herald,
Devourer, Eclipse. The first proposal (Nov 30) is kept at the end for reference.

## Why

After a boss you choose one of three legendaries (`Upgrades.LegendaryOffer`). Only the first four bosses have their
own: the Warden, the Hive Queen, the Twin Reapers and the Singularity, three each. The Colossus, Duelist, Lich,
Storm Herald, Devourer and Eclipse have none, so their offer is three random leftovers from those 12.

The rule (the Warden's set: Warden's Guard, Stun Gun, Searchlight): **each card is one of that boss's own moves,
switched to your side, with its look.** No plain stat cards. Each boss gets a companion, an ability and a passive.
Numbers are first drafts, to tune in the Boss Lab.

## The set

| Boss | Companion | Ability | Passive |
|---|---|---|---|
| **Colossus** | **Stone Sentinel**: a small quarry golem walks behind you and blocks shots (300, dazed 4 s when worn out). Every 8 s it stomps (6 s, 5 s with stacks): a 130 px ring (+20 px a stack), 35 damage, shoves regular enemies 70 px and wipes enemy shots in it. | **Meteor Call** (16 s): 3 meteors at your cursor (up to 420 px), their shadows growing 1, 1.25 and 1.5 s; each lands 70 in 70 px and leaves a cave-in pillar that stops enemy shots for 6 s. Mastered: 5 meteors. | **Fault Line**: your dodge cracks the floor along its path; 0.5 s later the crack erupts, 40 damage (+20 a stack) to enemies on it and a 0.3 s stun. |
| **Duelist** | **Masquerade**: a dodge leaves a masked double where you started, for 3 s (+1 s a stack): regular enemies within 400 px aim at it, and it throws a blade at the nearest enemy every 0.4 s (12). One double at a time (2, 3 with stacks). | **Salute** (10 s): bow for 0.5 s, then dash through the enemy under your cursor (up to 450 px), untouchable: 150 to it, 40 to everything you pass. Mastered: +50% damage, half the cooldown back on a kill. | **Hanging Blades**: each dodge leaves a blade hanging where it started; 1.2 s later it fires two piercing blades out sideways, 30 each (+15 a stack). |
| **Lich** | **Wailing Spirits**: kills release spirits that circle you (up to 3, +2 a stack); when you hit an enemy, a spirit dives at it (35, every 0.4 s at most). | **Bone Prison** (14 s): a 110 px ring of bone spikes at your cursor with one gap facing you, for 4 s: regular enemies inside can't leave, and the spikes fire inward every 0.5 s (15 a spike hit). Mastered: 6 s, no gap. | **Grave Hands**: kills leave a grave for 10 s (6 at most); the next enemy to step on one is grabbed by hands, 20 damage and rooted 1.5 s (+0.5 s a stack; bosses aren't rooted). |
| **Storm Herald** | **Storm Orb**: a ball of lightning drifts to the biggest crowd within 350 px and zaps an enemy within 90 px every 0.5 s (14, +7 a stack). Your shots that pass through it split into 2 arcs (+1 a stack) at enemies within 220 px (10 each). | **Rod Cage** (3 charges, 5 s each): plant a lightning rod at your cursor for 12 s; your rods within 360 px of each other are joined by a fence that hurts enemies touching it (25 every 0.4 s). Mastered: the rods also zap enemies within 80 px. | **Calm Eye**: stand still 1 s and the storm's eye settles on you: while you stay, lightning strikes an enemy within 260 px every 0.5 s (30, +15 a stack). |
| **Devourer** | **Tunnel Worm**: a worm burrows under the floor, then bursts up under the nearest enemy within 400 px every 4 s (3 s, 2.5 s with stacks): 45 in 50 px, regular enemies tossed (0.5 s stun). It can't be hit underground. | **Swallow** (14 s): inhale for 0.8 s, pulling in and eating enemy shots in a 200 px cone ahead, then spit them back as one bile ball along your aim: 12 a shot eaten (30 to 360), bursting in 90 px. Mastered: 18 a shot. | **Jaws**: every 5th hit on the same enemy (4th, 3rd with stacks) snaps jaws shut on it: 60 damage, and a small regular enemy (120 health or less) is eaten whole, healing you 5. |
| **Eclipse** | **Echo** (ability-like companion card): an echo of the Eclipse follows you; every 12 s (10, 8 with stacks) it casts one of the Eclipse's echoes in turn: the Colossus's stomp ring, the Lich's soul sweep, the Herald's strike rain, the Singularity's pull. | **Totality** (25 s): the arena goes dark for 4 s: enemies lose you (as the Cloak), and your shots pierce and deal +50%. Mastered: 6 s. | **Corona**: a ring of light circles you 70 px out: 20 damage a second to enemies in it, and it burns away small enemy shots that cross it. +10 a second and +15 px a stack. |

Renamed against existing names: Ball Lightning (an enemy shot) → Storm Orb, Eye of the Storm (an Elementalist
ability) → Calm Eye, Burrower (a minion) → Tunnel Worm.

## Building notes

- One `UpgradeDef` per card with `Rarity = Legendary` and `Boss = EnemyType.X`, in that boss's loot file
  (`ColossusLoot.cs`, ... like `QueenLoot.cs`), with a look file each. New `AbilityId`s for the ability cards.
- `LegendaryOffer` already prefers a boss's own cards: nothing to change there.
- Each card needs a sim test (it works, it's replicated) and a `Tools/Preview` scene for its look.
- Only generic zone and minion fields are used (Pos, Aim, Radius, T, GuardFrac, Wind), so no protocol bump.
- `FxKind` is a byte with 10 values left: one shared `FxKind.LootStreak` (a cut of light) for every card; otherwise reuse Ring, Boom and Spark.

## The first proposal (Nov 30, not chosen)

### The Colossus (stone, quakes, lava)

| Card | Kind | What it does |
|---|---|---|
| **Stoneskin** | passive | Below 50% health you harden: 25% less damage taken and knockback moves you 50% less. Your body greys over with cracks. +10% less damage a stack. |
| **Aftershock** | ability | A stomp: 140 px ring, 40 damage and a 0.6 s stun, then two weaker rings 0.4 s apart (20 each). 14 s. Its fissure lines show on the floor. |
| **Molten Core** | passive | Every 6th hit you land sprays lava: a 70 px pool for 3 s, 10 damage a second to enemies in it. One fewer hit a stack (to 4). |
| *Alt: Boulder Toss* | ability | Throw a boulder up to 400 px: 60 in 80 px where it lands, leaving 3 rocks that stop enemy shots for 5 s. |

### The Duelist (blades, guard, masquerade)

| Card | Kind | What it does |
|---|---|---|
| **En Garde** | passive | A perfect parry sends a red blade back along the shot's line (60 damage, pierces). +20 damage a stack. |
| **Lunge** | ability | Dash 260 px along your aim, cutting everything you pass (45) with a sword trail. Hit 2+ enemies and it refunds half its 8 s cooldown. |
| **Masquerade** | companion | Two masked decoys circle you. Enemies aim at a decoy 1 shot in 3; a decoy takes 3 hits, then breaks and returns after 10 s. +1 decoy a stack. |
| *Alt: Flourish* | passive | Every 4th shot is a spinning blade that circles out and back (2x damage). |

### The Lich (souls, the dead, prisons)

| Card | Kind | What it does |
|---|---|---|
| **Soul Jar** | passive | Kills fill a jar (30 souls). Full, the next time you'd go down you stand up at 30% instead and the jar empties. One jar per stack held at once. |
| **Raise Dead** | ability | Raise up to 3 of the last enemies killed near you as ghosts for 12 s (half their health, your damage). 25 s. |
| **Soul Sweep** | passive | Every 3 s a ghostly beam sweeps 120° in front of you, 25 damage to each enemy it crosses. +10 damage a stack. |
| *Alt: Bone Prison* | ability | Cage the enemy under your cursor for 3 s (bosses 1 s): it can't move or shoot, and takes 20% more damage. |

### The Storm Herald (lightning, wind, rods)

| Card | Kind | What it does |
|---|---|---|
| **Conductor Rod** | companion | A rod follows you; every 2 s it arcs to the nearest enemy within 260 px (30, chains to 1 more). +1 chain a stack. |
| **Crosswind** | ability | A gust 420 px long along your aim: enemies are shoved 200 px and their shots in it turned aside. 10 s. |
| **Static Charge** | passive | Moving builds charge (full after 3 s of running); your next shot discharges it: +100% damage and an arc to 2 enemies. +50% a stack. |
| *Alt: Calm Centre* | passive | While you stand still, enemy shots within 90 px of you are slowed 50%. |

### The Devourer (jaws, bile, swallowing)

| Card | Kind | What it does |
|---|---|---|
| **Gorge** | passive | Kills heal 2% of your max health, and an elite or mini-boss kill 15%. +1% a stack. |
| **Swallow** | ability | Inhale for 0.8 s: enemy shots within 200 px in front of you are pulled in and eaten; press again to spit them all back as one bile ball (10 each, up to 300). 16 s. |
| **Bile Rounds** | passive | Hits leave enemies dripping bile for 3 s: 15% slower and 10% more damage taken from everyone. +5% a stack. |
| *Alt: Lamprey* | companion | A small lamprey bites the nearest enemy, latches on and drains 8 a second, healing you half of it. |

### The Eclipse (light and shadow, echoes of the other bosses)

The final boss's cards are the strongest and come once per run (the run is usually over after it, so they matter
most in endless).

| Card | Kind | What it does |
|---|---|---|
| **Corona** | passive | A ring of light circles you 70 px out: 20 damage a second to enemies in it, and it burns away small enemy shots that cross it. |
| **Echo** | ability | Call an echo of a boss you beat this run for 6 s, using one of its moves (the Warden's riot line, the Queen's bombers, the Herald's strikes...). 45 s. |
| **Blackout** | passive | Every 30 s the screen darkens for 3 s: your shots deal double damage and enemies can't see you (as Cloak). |
| *Alt: Penumbra* | passive | Half of the damage you take is delayed over 3 s instead of all at once (a shadow bar under your health). |

