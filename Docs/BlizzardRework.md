# Blizzard rework

**Status: built**: the owner picked **Northwind** (`wind`) on the [pick page](https://claude.ai/artifact/LhXdXURZSpgtkToHSUd6Fe), which has the clips of all four. Rules `Core/Blizzard.cs`, look and leaning `Game/Views/Models/BlizzardLook.cs`, the cast `SpellClips.cs`, tests `run.sh 1 1 blizzard`; see it with `CASTFREE=1 CASTAIM=0 CASTCAM=230 CASTZOOM=1.9 CASTTO=5.8 CASTEVERY=2 CROP=1080x600 Tools/Preview/cast.sh nw a:Blizzard`. The mockups' code is gone (pull request 1751's first commits have it).

## Built

- On the key, down your aim (no ghost). A 0.42 s breath, the lane still turning with you; then the front runs its 500 px in 0.62 s and the wind blows till 4 s after the gust, from where you stood.
- The lane: 500 px long, 190 wide, 48 wide at your hands and full 170 px on. After the wind drops the snow takes 0.9 s to melt and does nothing.
- In it: 25 damage a second, 60% slower, a chill a second (the 3rd freezes). Light enemies are carried 45 px/s down the lane, frozen ones 16, never through a wall or out of the arena. Heavies and bosses take the damage, rock, and stay put.
- 14 s cooldown. Mastery 5: blows 2 s longer. Whiteout: the lane 40% bigger (longer and wider) and 2 s longer a card.
- You can walk, shoot and dodge while it blows; standing still, you stay leant into it.
- The snow banks up against whoever is stuck in it, and doesn't lie on walls or past the floor's edge.

## Before

- Blizzard (DPS Elementalist, 1st ability, 14 s): one press, a lane at the cursor for 5 s, 570 px long and 200 px wide. 20 damage a second, enemies slowed 60%, a chill stack a second (the 3rd freezes). Mastery 5: lasts 10 s. Whiteout: 40% bigger and 2 s longer a card.
- It looks like thin fog with a few streaks; the floor, the ice and the enemies don't change.
- Its timer ring is a circle, but what it hits is a long lane.

## In every option

- The same job: a storm that slows, chills and hurts what's in it. 14 s cooldown.
- Real snow piles up on the floor, ice stands along its edge (so its reach can be read without a ring), and frozen enemies are held in ice.
- A casting move of its own, for as long as the storm is made.
- Whiteout stays. Bosses and heavies take the damage but aren't moved. All numbers are first guesses.

## Options (one)

| Id | Name | What | Numbers |
|---|---|---|---|
| `wind` | Northwind | you throw a wall of snow down your aim, and the wind keeps blowing after it, pushing enemies back | a lane from you, 500 x 190 px, 4 s; 25 damage a second; light enemies pushed 45 px/s |
| `devil` | Snow Devil | a twister of snow that follows your cursor and leaves ice where it went | 75 px round, 4 s; 40 damage a second and a chill stack every 0.4 s; the ice it leaves slows 30% |
| `hail` | Hailstorm | a cloud over your cursor; its hailstones get bigger and bigger, the last one huge | 130 px round, 3.5 s; about 30 stones of 10 to 20, three of 40, the last 90 to all in it |
| `winter` | Long Winter | a snowflake grows over the floor, ice standing up along its arms; at the end all of it shatters | 50 to 170 px round over 3 s; 15 damage a second; the shatter 80, and throws light enemies |

Mastery 5, for each: `wind` blows 2 s longer; `devil` lasts 2 s longer; `hail` a second huge stone; `winter` the shatter leaves the floor frozen for 3 s.
