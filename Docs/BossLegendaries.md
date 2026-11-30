# Legendaries for the last six bosses

Status: **proposal** (Nov 30 2026, from the gameplay audit). Nothing built. The owner picks the cards, then they are
built one boss at a time ("start on the Colossus").

## Why

After a boss you choose one of three legendaries (`Upgrades.LegendaryOffer`). Only the first four bosses have their
own: the Warden, the Hive Queen, the Twin Reapers and the Singularity, three each. The Colossus, Duelist, Lich,
Storm Herald, Devourer and Eclipse have none, so their offer is three random leftovers from those 12. By the
Eclipse a player has seen the same 12 cards six times, and a late boss hands out nothing of its own.

The first four bosses' sets follow one rule (`Docs/QueenLoot.md`, `Docs/ReaperLoot.md`): **each card hands you
one of that boss's own mechanics, with its look.** A set is usually:

- a **companion** (Warden's Guard, Hive Drones),
- a **new ability** (`Grants`: Stun Gun, Royal Dive, Scythe Throw),
- a **passive** that changes how your shots or body work (Searchlight, Collapse Rounds).

The proposals below keep that rule, and no name clashes with an existing card, ability or perk. Each boss has the three cards it would get, plus one **alternative** to swap in
for any of them. Numbers are first drafts, to tune in the Boss Lab. Each card stacks to 3 unless it grants an
ability (those stack once, like the others).

## The Colossus (stone, quakes, lava)

| Card | Kind | What it does |
|---|---|---|
| **Stoneskin** | passive | Below 50% health you harden: 25% less damage taken and knockback moves you 50% less. Your body greys over with cracks. +10% less damage a stack. |
| **Aftershock** | ability | A stomp: 140 px ring, 40 damage and a 0.6 s stun, then two weaker rings 0.4 s apart (20 each). 14 s. Its fissure lines show on the floor. |
| **Molten Core** | passive | Every 6th hit you land sprays lava: a 70 px pool for 3 s, 10 damage a second to enemies in it. One fewer hit a stack (to 4). |
| *Alt: Boulder Toss* | ability | Throw a boulder up to 400 px: 60 in 80 px where it lands, leaving 3 rocks that stop enemy shots for 5 s. |

## The Duelist (blades, guard, masquerade)

| Card | Kind | What it does |
|---|---|---|
| **En Garde** | passive | A perfect parry sends a red blade back along the shot's line (60 damage, pierces). +20 damage a stack. |
| **Lunge** | ability | Dash 260 px along your aim, cutting everything you pass (45) with a sword trail. Hit 2+ enemies and it refunds half its 8 s cooldown. |
| **Masquerade** | companion | Two masked decoys circle you. Enemies aim at a decoy 1 shot in 3; a decoy takes 3 hits, then breaks and returns after 10 s. +1 decoy a stack. |
| *Alt: Flourish* | passive | Every 4th shot is a spinning blade that circles out and back (2x damage). |

## The Lich (souls, the dead, prisons)

| Card | Kind | What it does |
|---|---|---|
| **Soul Jar** | passive | Kills fill a jar (30 souls). Full, the next time you'd go down you stand up at 30% instead and the jar empties. One jar per stack held at once. |
| **Raise Dead** | ability | Raise up to 3 of the last enemies killed near you as ghosts for 12 s (half their health, your damage). 25 s. |
| **Soul Sweep** | passive | Every 3 s a ghostly beam sweeps 120° in front of you, 25 damage to each enemy it crosses. +10 damage a stack. |
| *Alt: Bone Prison* | ability | Cage the enemy under your cursor for 3 s (bosses 1 s): it can't move or shoot, and takes 20% more damage. |

## The Storm Herald (lightning, wind, rods)

| Card | Kind | What it does |
|---|---|---|
| **Conductor Rod** | companion | A rod follows you; every 2 s it arcs to the nearest enemy within 260 px (30, chains to 1 more). +1 chain a stack. |
| **Crosswind** | ability | A gust 420 px long along your aim: enemies are shoved 200 px and their shots in it turned aside. 10 s. |
| **Static Charge** | passive | Moving builds charge (full after 3 s of running); your next shot discharges it: +100% damage and an arc to 2 enemies. +50% a stack. |
| *Alt: Calm Centre* | passive | While you stand still, enemy shots within 90 px of you are slowed 50%. |

## The Devourer (jaws, bile, swallowing)

| Card | Kind | What it does |
|---|---|---|
| **Gorge** | passive | Kills heal 2% of your max health, and an elite or mini-boss kill 15%. +1% a stack. |
| **Swallow** | ability | Inhale for 0.8 s: enemy shots within 200 px in front of you are pulled in and eaten; press again to spit them all back as one bile ball (10 each, up to 300). 16 s. |
| **Bile Rounds** | passive | Hits leave enemies dripping bile for 3 s: 15% slower and 10% more damage taken from everyone. +5% a stack. |
| *Alt: Lamprey* | companion | A small lamprey bites the nearest enemy, latches on and drains 8 a second, healing you half of it. |

## The Eclipse (light and shadow, echoes of the other bosses)

The final boss's cards are the strongest and come once per run (the run is usually over after it, so they matter
most in endless).

| Card | Kind | What it does |
|---|---|---|
| **Corona** | passive | A ring of light circles you 70 px out: 20 damage a second to enemies in it, and it burns away small enemy shots that cross it. |
| **Echo** | ability | Call an echo of a boss you beat this run for 6 s, using one of its moves (the Warden's riot line, the Queen's bombers, the Herald's strikes...). 45 s. |
| **Blackout** | passive | Every 30 s the screen darkens for 3 s: your shots deal double damage and enemies can't see you (as Cloak). |
| *Alt: Penumbra* | passive | Half of the damage you take is delayed over 3 s instead of all at once (a shadow bar under your health). |

## Building notes

- One `UpgradeDef` per card with `Rarity = Legendary` and `Boss = EnemyType.X`, in that boss's loot file
  (`ColossusLoot.cs`, ... like `QueenLoot.cs`), with a look file each. New `AbilityId`s for the ability cards.
- `LegendaryOffer` already prefers a boss's own cards: nothing to change there.
- Each card needs a sim test (it works, it's replicated) and a `Tools/Preview` scene for its look.
- A card that adds a network field bumps `Session.ProtocolVersion`.

## Questions for the owner

1. Which cards (or alternatives) to keep, per boss?
2. Build order: the Campaign order (Colossus first), or the most-played bosses first?
