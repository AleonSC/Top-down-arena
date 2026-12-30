# Meteor rework

**Status: mockups, waiting for the owner's pick** on the [pick page](https://claude.ai/artifact/GfhroAFoqZYhLFPHe8Prem). Nothing is built. Clips: `Tools/Preview/meteormock.sh` (`ShotMeteorMock.cs`).

## Before

- Meteor (DPS Elementalist, 1st ability, 10 s): 0.9 s after the press, 150 damage in 120 px at the cursor; what it hits is Brittle for 5 s. Mastery 5: burning ground for 3 s.
- One press and nothing to do after it; enemies don't react to a rock landing on them; the mark, the flash and the scorch are flat.

## In every option

- What it hits is still cracked first (Brittle), and light enemies are thrown. Heavies and bosses take the damage but aren't moved.
- A new landing: the floor cracks and glows under its shadow, then breaks up; loose stone, rolling fire, a smoke column, a crater that cools.
- Cataclysm (harder and wider) stays. All numbers are first guesses.

## Options (one)

| Id | Name | What | Numbers |
|---|---|---|---|
| `grow` | Big One | hold the key: it hangs over the cursor and grows, and its weight drags enemies in; let go and it drops | a tap 90 in 80 px, full (1.5 s) 300 in 170 px; you walk at half speed while you hold; 12 s |
| `core` | Buried Core | it stays where it lands, stops enemy shots and burns whoever is close; press again and it goes off | 100 in 105 px, 20 a second in 74 px for up to 6 s, 130 in 150 px and 12 shards of 20; goes off by itself at the end; 12 s |
| `skip` | Skipping Stone | in low over your shoulder, three bounces along your aim, each harder; the floor between them burns | 50 in 60 px, 75 in 75 px, 120 in 100 px, about 300 px long; fire 25 a second for 3 s; 10 s |
| `roll` | Wrecking Ball | it lands, then rolls after your cursor for 2 s, running enemies over, and bursts | 80 in 90 px, 45 to each it runs over (again after 0.6 s), 80 in 90 px; 12 s |

Mastery 5, for each: `grow` a full one leaves burning ground for 3 s; `core` the shards pierce; `skip` a fourth bounce; `roll` rolls 1.5 s longer.
