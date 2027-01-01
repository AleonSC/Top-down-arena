# Censer rework

Status: **built** (Jan 1): the proposed chain, and **Lifeline** as the Alt (the owner's pick), in place of the three-step rite and Censer Cast. The Healer Knight's Censer, not the Hive Censer.

## The owner's ask
- Rework mockups, with Alts to choose from.
- **No stance change** on this weapon: one chain, and **an Alt that both heals and hurts**.

## As built
Code: `Core/Censer.cs` (rules), `Core/CenserMotion.cs` (poses, the head's line, numbers), `Game/Views/Models/CenserMoves.cs` (look and feel).
Damage and healing are higher than the mockup's guesses: the new chain takes longer, so these keep the old damage a second and healing a second.

| Move | Takes | Damage | Healing | Reach |
|---|---|---|---|---|
| Sweep, Return Sweep | 0.42 s | 18 | 4 (140 px) | 104 px |
| Rising Swing | 0.52 s | 22, launches, stuns 0.8 s | 5 (140 px) | 112 px, 62° to each side |
| Benediction | 1 s | 26, stuns 0.5 s | 8, +1 per enemy up to 4 (170 px) | 136 px, all round |
| Lifeline | 0.92 s, 6 s cooldown | 16 on the way, 20 by the wave (116 px) | 4 when caught, 8 where they land (90 px) | 280 px |

- Lifeline needs an Ember and spends them all: +15% damage and healing for each after the first.
- It goes to the ally nearest the cursor, within 120 px of it or 20° of your aim. Nothing can hurt them on the way.
- A downed ally is hauled too: a fifth of their revive as they land, and twice as fast in the cloud.
- Pointed at nobody, the head strikes at the cursor and is hauled back through whoever is in the way.
- An extra projectile: +18 px reach, +1 HP on every heal, +1 Ember.

## Mockup
Pick page: <https://claude.ai/artifact/2YD5EWni5ExvCfGq2h4HPz>. Picks are in its db (`picks`): `alt-...` (the Alts) and `chain-censer` (the chain built).
Clips: `Tools/Preview/cenmock.sh 1 <clip> ...`; `game` is the built weapon played by the game, the rest is acted out.
The damage and healing below were first guesses.

Embers stay as they are (1 per enemy hit, up to 5): an Alt needs one, and each one held makes it stronger. Cooldown 6 s, as today.

| Alt | What | Damage | Healing |
|---|---|---|---|
| Burnt Offering | a ring of fire round you burns all within 138 px, then is smothered into incense | 24, then 12 | 4 to each ally per enemy struck |
| Answer the Call | the head thrown to an ally up to 280 px off: fire bursts round them (92 px) and you are pulled to their side | 26 | 12 and a 104 px cloud |
| Lifeline | the chain hauls an ally to you through the crowd, which is knocked aside; a shockwave (116 px) where they land | 16, then 20 | 12 |
| Halo | the head orbits you for 2 s (112 px) while you walk, and the last turn throws them out | 4 x 9 | 4 x 3 |
| The Great Censer | a giant censer swings through a lane 210 px long, there and back | 2 x 24 | 2 x 6 and a trail of cloud |

Every move of the chain hurts, and heals allies near you. Proposed: Sweep, Return Sweep, Rising Swing, Benediction.

| Move | What | Damage | Healing |
|---|---|---|---|
| Sweep, Return Sweep | as today, 104 px | 13 | 3 |
| Rising Swing | an uppercut that launches all in front, 112 px | 16 | 4 |
| Benediction | as today: a full turn, 136 px, and a bell of healing | 18 | 6, +1 per enemy |
| *Toll* (spare) | slammed down at your feet: a ring that stuns 1 s, 112 px | 16 | 2 x 3 |
| *Wreath* (spare) | two turns on the move that swat small shots | 2 x 8 | 2 x 3 |
| *Fire Lash* (spare) | the chain let out in a 236 px line that leaves fire | 16 | 3 |
| *Crossing Lash* (spare) | the same across the front, 212 px | 14 | 3 |
| *Gather* (spare) | the chain thrown round them and hauled into a heap ahead | 8 | 3 |
| *Falling Star* (spare) | brought down ahead in a burst of fire (96 px) that launches | 30 | 3 per enemy |
| *Wheel of Fire* (spare) | two turns, the second at 212 px | 10 + 18 | 6 |
| *Coal Scatter* (spare) | five coals thrown out of the lid, each a small fire | 5 x 9 | 3 |
