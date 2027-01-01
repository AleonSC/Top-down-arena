# Spirit Fan rework (design)

Status: **mockup** (Jan 1): nothing is in the game. The owner picks one Fire (or builds a chain) and one Alt on the pick page.

Pick page: <https://claude.ai/artifact/F69jmjJR2Ntoi8WTppzeRq>. Picks are in its db (`picks`): a card's id, `chain-own` for the chain. Clips: `Tools/Preview/fanmock.sh 1 <look> ...`
(`ShotFanMock.cs`); `today` and `today-alt` are played by the game on the same spots, the rest is acted out.
**Damage, heals and cooldowns are first guesses**; the clips don't show them.

## Before

- Fire: a gust of 5 puffs every 0.4 s, 6 damage a puff (75 DPS with all of them on one), 126 px, by turns pulling and pushing 60 px; heals 3. One wave of the
  hand over and over, small grey puffs, no finisher.
- Alt, Spirit Gale (6 s): a half-circle gust, 220 px, turns shots around (12 each), shoves 90 px, heals 10. Flat rings; the fan itself does nothing.

## Fire (one, or a chain of their moves)

| Look | Press 1 | Press 2 | Press 3 | About |
|---|---|---|---|---|
| `updraft` Updraft | Draw: the wind hauls a 70° cone (250 px) into one clump, 18 | Lift: a scoop, and a whirlwind throws the clump up, 22 | Downburst: leap and bring the fan down on them, 60 in 110 px, heals 14 | 57 DPS, one big crowd hit |
| `weasel` Kamaitachi | Tripper: a wind weasel runs through the pack and trips everyone, 26, stun 0.5 s | Cutter: the second leaps foe to foe with sickles, 44 each | Healer: the third nips by, 14, circles an ally with its salve jar, heals 16, and comes home to you, 8 | 52 DPS on each enemy it reaches |
| `flock` Butterfly Waltz | 4 butterflies: 3 find enemies, 9 each, 1 heals a hurt ally, 6 | the same from the other side | 8 burst out of a spin: 7 on enemies, 1 on an ally | 69 DPS, aims itself, heals the most often |

## Alt (one; in place of Spirit Gale)

| Look | What | First guess |
|---|---|---|
| `great` Great Fan | the fan grows to a 130 px ghost fan, one sweep: everyone in front is thrown 104 px, every shot becomes your dart | 20, 12 a dart, heals 10, 8 s |
| `screen` Paper Screen | a painted folding screen stands in front for 1.2 s: shots stain it as ink blots, each sends health to the ally behind; it snaps shut and throws them all back | 20 and 14 a blot, heals 3 a blot, 8 s |
| `glide` Ride the Wind | surf on your fan 300 px through them, bowling them aside; the trail heals allies; you land in a gust | 25, and 25 in 84 px, heals 20, 7 s |
| `crane` Spirit Crane | a crane of wind flies 420 px, carries enemies off on its wings, heals allies under it | 30, heals 30, 10 s |

Heavies and bosses take the damage but aren't moved, lifted or tripped.

## Open

- The Gale Fan card (+25% reach, +30% heal) should fit any pick: reach is the cone, the run, the flight; its text may need a change.
- Is Fire held (the chain runs by itself) or pressed? Planned: held, as now.
