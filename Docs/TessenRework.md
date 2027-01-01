# Twin Tessen rework (design)

Status: **mockup** (Jan 1): waiting for the owner's picks. Nothing of it is in the game.

## The owner's ask
- Rework the Twin Tessen, with an **Alt attack**: today's Alt, Kamikaze Gust, is a held shove that hardly hurts (12).
- So a normal Alt on a cooldown: one tap, no stances.

## Mockup: the pick page
https://claude.ai/artifact/CbYLJgjunt8Fn34Tv7bkeD: the Alts (pick one, today's beside them), then the Crane Dance as a chain builder.
Picks are in the page's db, collection `picks`: `gust`, `dance`, `cyclone`, `swallows`, `crane` (`pick`, `note`) and `chain-dance` (`chain`, `note`).
Clips: `Tools/Preview/tesmock.sh 1 <name>=<move>[+<move>...][,<tail>] ...`. Numbers are first guesses.

| Id | Alt | What | Cooldown | With a full Breeze bar |
|---|---|---|---|---|
| `dance` | Swallow Dance | dashes past up to four foes, 14 each, and back to where it began; the fans shut and everyone near the path takes 18 more | 6 s | six foes |
| `cyclone` | Petal Cyclone | a whirlwind walks 240 px ahead, pulls foes in and up, 6 x 5, then 20 as it drops them | 9 s | goes on 1 s longer |
| `swallows` | Twin Swallows | both fans thrown 320 px: they cross and come back through them, 12 each time | 5 s | two rounds |
| `crane` | Crane Dive | a beat of the fans lifts it off (10, shoves), then a dive 134 px ahead: 34 in a 130 px ring, launches | 7 s | 45 in 180 px |
| `gust` | Kamikaze Gust (today) | held: 12 in a 460 px cone, throws back up to 260 px | 9 s | Typhoon: 150 degrees wide, stuns 1 s |

Each new Alt ends by sending petals to the most hurt teammate, as the Petal Spin does (5 each).

| Id | New move for the dance | What |
|---|---|---|
| `snap` | Iron Snap (in Scissor Cut's place) | the fans slapped shut and driven in: a 130 px line, 18, stuns 0.6 s |
| `scoop` | Updraft | both fans up from the floor: 120 px, 14, launches 0.5 s |
| `storm` | Petal Storm (in Crane Bloom's place) | seven quick cuts on the walk, 5 each, then a 170 px blast: 20, shoves 130 px |

Today's moves are `t1` to `t5`, in their order in the game.

## Open
- If Kamikaze Gust goes: what becomes of its healing, its batting shots back and the Divine Wind card.
- Bots: when they tap the new Alt.
