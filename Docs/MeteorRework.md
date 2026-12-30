# Meteor rework

**Status: built** (protocol 658): the owner picked **Big One** (`grow`) on the [pick page](https://claude.ai/artifact/GfhroAFoqZYhLFPHe8Prem). Rules `Core/Meteor.cs`, look `Game/MeteorLook.cs`, tests `run.sh 1 1 meteor`; see it with `CASTCAM=150 CASTZOOM=1.7 CASTHOLD=1.7 CASTTO=4.6 Tools/Preview/cast.sh big a:Meteor`. The four mockups: `Tools/Preview/meteormock.sh` (`ShotMeteorMock.cs`).

## Built

- Hold: it grows for 1.5 s (90 in 80 px to 300 in 170 px), follows the cursor within 420 px (520 px/s, 240 when full) and drags light enemies up to 50 px past its reach in (30 px/s, 130 when full). You walk at half speed and can still shoot, dodge and parry.
- Let go: it lands 0.3 s later (a tap: 0.45 s). Brittle first, then the damage, then light enemies are thrown. It drops by itself after 4 s, or when you go down.
- 12 s cooldown from the press. Mastery 5: only a full one leaves burning ground (100 px, 3 s). Cataclysm: +50% damage and +30% reach a card, as before.
- No aim ghost: the rock over the cursor is its own. Bots hold it until it's full, or let go early in danger.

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
