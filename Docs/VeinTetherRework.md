# Vein Tether rework (design)

Status: **mockup** (Jan 1): nothing is in the game. The owner picks one Fire (or keeps today's) and one or more Alts on the pick page.

Pick page: <https://claude.ai/artifact/RfqVAwepBbvgGraQugjn91>. Picks are in its db (`picks`), by the look's id. Clips: `Tools/Preview/veinmock.sh 1 <look> ...` (`ShotVeinMock.cs`);
`today` and `today-alt` are played by the game, the rest is acted out. **Damage, heals and cooldowns are first guesses**; the clips don't show them.

## Before

- Fire: an instant beam, 350 px, 4 damage every 0.08 s (50 DPS) to the first enemy; 40% of it heals you and the nearest ally. The hands stay still, the ally gets no
  vein of their own, letting go does nothing.
- Alt, Snap (6 s): the beam breaks and the last 2 s of damage lands again. One small ring: it reads as the beam stopping.

## Fire (one)

| Look | What | First guess |
|---|---|---|
| `beat` Heartline | Hold. A vein hooks the first enemy, a heart beats in your other hand: each beat pulls a gulp home and on to the ally through a vein of their own. Beat 2 branches to a second enemy, beat 3 to everyone near. Let go: torn out, they all burst | 16 a beat on each (a beat every 0.42 s), 20 in 48 px at the end, heals 40% of it |
| `cross` Crossed Veins | Three presses: a vein from the right hand, one from the left, then you cross your arms and smash the two together; the blood wrung out flows to you and the ally | 14, 14, 30 in 92 px (55 DPS), heals 40% |
| `stream` Bloodstream | Hold. A river of blood runs out of them, round you and over the ally; a second enemy's blood joins it. Let go: the coil flies open as a wave | 45 DPS, 24 in 200 px at the end, heals 40% |

## Alt (one or more; in place of Snap)

| Look | What | First guess |
|---|---|---|
| `rebound` Rebound | Veins to the ally behind and the enemy ahead sling you feet first into the pack; you flip off and snap back, landing by the ally in a healing splash | 40 in 88 px, heals 25 in 80 px, 7 s |
| `lamprey` Lamprey | A giant lamprey bursts from your arms, swallows the line, drinks three gulps, rears up and pours the blood over the ally | 12 a gulp, 300 px, heals 35 in 90 px, 9 s |
| `tree` Heart Tree | Your vein takes root: a tree of vessels with a beating heart latches onto everyone in 118 px, drinks three times while it drags them in, blossoms and bursts | 10 a drink and 25, heals 8 a drink and 10, 10 s |
| `cradle` Cat's Cradle | You weave a net between your fingers, throw it over the crowd, haul it shut and wring it out | 20 and 30 in 88 px, held 0.8 s, heals 30, 9 s |
| `wire` Bloodline | A barbed vein goes taut between you and the ally; you dash round and sweep it through everyone, then pluck it: all are thrown up, both of you heal | 22 a cut, 25 for the pluck, heals 20 each, 7 s |

Heavies and bosses take the damage but aren't moved, lifted or dragged.

## Open

- With no ally near: Rebound anchors on the floor behind you, Lamprey pours over you, Bloodline plants its far end. To settle with the pick.
- The Vein Tether's card (+25% beam length and damage), Pierce and Barrage need a meaning for the picked Fire (more enemies hooked, longer veins).
