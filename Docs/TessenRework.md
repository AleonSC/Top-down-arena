# Twin Tessen rework (design)

Status: **built** (Jan 1, protocol 675): the **Paper Crane** is the Fire chain and **Swallow Dance** the Alt (the owner's picks). The other Alts and moves below are spares, in the preview only.

## As built
- Times and numbers: `Core/TwinTessenMotion.cs`; rules: `Core/TwinTessen.cs`; look: `Game/TwinTessenLook.cs`, `TwinTessenPose.cs`, `TwinTessenFxLook.cs`; sounds: `TwinTessenSoundBank.cs`.
- The mockup's damage kept. Changed: the Lotus opens 90 px ahead (was 128), so what the Silk Whirl has drawn in is in it.
- Healing: allies reached by the first three steps 10, 10, 12, by the Great Crane 10 with Tailwind; petals 3 (Lotus), 8 (Great Crane), 8 (Swallow Dance), 5 each, to the most hurt player near.
- Kamikaze Gust is gone: the Great Crane's first beat turns enemy shots round now; Divine Wind gives the Swallow Dance two more enemies and petals +50%.
- A full Breeze bar (2 a hit, 3 a heal): the dance passes two more and uses it up. Few enemies: the same ones again. Nobody within 250 px: no dance, no cooldown.
- Bots dance at a boss, two or more enemies near, shots coming in, or a badly hurt ally near.
- One target: 38 damage a second from the chain (54 before), and about 12 from the Alt: the chain's reach over a whole pack makes up for it.

## The owner's ask
- Rework the Twin Tessen, with an **Alt attack**: the Alt then, Kamikaze Gust, was a held shove that hardly hurt (12).
- So a normal Alt on a cooldown: one tap, no stances.
- The first page's chain moves looked simple beside the recent reworks: **build a new combo chain**.

## Mockup: the pick page
https://claude.ai/artifact/CbYLJgjunt8Fn34Tv7bkeD: the new chain in one take, the chain builder, then the Alts.
Picks are in the page's db, collection `picks`: `flow` and `crane`, `dance`, `cyclone`, `swallows`, `gust` (`pick`, `note`), `chain-paper` (`chain`, `note`); `chain-dance` is the first page's chain.
Clips: `Tools/Preview/tesmock.sh 1 <name>=<move>[+<move>...][,<tail>] ...`. Numbers in the tables are the mockup's.

### The Paper Crane: the new Fire chain
Each step leaves one big thing of folded paper, silk or petals in the arena, and the whole body goes with it. In the chain: the first five, in this order.

| Id | Step | What | Time |
|---|---|---|---|
| `unfurl` | Great Unfurl | in on a turn; a giant fan opens leaf by leaf across 200 degrees, 168 px: 6 + 6 + 10, then its leaves fly off | 0.78 s |
| `ribbons` | Silk Whirl | three turns in the air, a long silk off each fan: 4 x 5 in 150 px round you, draws them in, then 12 as the silks crack | 0.9 s |
| `lotus` | Lotus | a somersault, both fans into the floor: a lotus opens under them, 122 px round a spot 128 px ahead: 16, launches 0.6 s, then 8 | 1.08 s |
| `cranes` | Thousand Cranes | ten folded cranes fly out of the fans and dive on enemies: 10 x 7 | 1.1 s |
| `greatcrane` | Great Crane (finisher) | up with the fans as its wings: 12 in 130 px, then a great crane flies 262 px ahead, 250 px wide: 44, launches 0.7 s; 8 healing petals | 1.62 s |
| `wave` | Paper Wave (spare) | a sea of paper carries them 120 px: 14, then breaks: 12, stuns 0.5 s | 1.02 s |
| `moon` | Split Moon (spare finisher) | a moon drawn in the air, then cut in two on a 196 px dash: 14 on the way, 30 in 150 px, launches; 8 healing petals | 1.42 s |

### The Alts
| Id | Alt | What | Cooldown | With a full Breeze bar |
|---|---|---|---|---|
| `dance` | Swallow Dance | dashes past up to four foes, 14 each, and back to where it began; the fans shut and everyone near the path takes 18 more | 6 s | six foes |
| `cyclone` | Petal Cyclone | a whirlwind walks 240 px ahead, pulls foes in and up, 6 x 5, then 20 as it drops them | 9 s | goes on 1 s longer |
| `swallows` | Twin Swallows | both fans thrown 320 px: they cross and come back through them, 12 each time | 5 s | two rounds |
| `crane` | Crane Dive | a beat of the fans lifts it off (10, shoves), then a dive 134 px ahead: 34 in a 130 px ring, launches | 7 s | 45 in 180 px |
| `gust` | Kamikaze Gust (the old Alt) | held: 12 in a 460 px cone, throws back up to 260 px | 9 s | Typhoon: 150 degrees wide, stuns 1 s |

Each new Alt ends by sending petals to the most hurt teammate, as the Petal Spin does (5 each).

### The first page's moves for the Crane Dance (turned down as too simple)
| Id | New move for the dance | What |
|---|---|---|
| `snap` | Iron Snap (in Scissor Cut's place) | the fans slapped shut and driven in: a 130 px line, 18, stuns 0.6 s |
| `scoop` | Updraft | both fans up from the floor: 120 px, 14, launches 0.5 s |
| `storm` | Petal Storm (in Crane Bloom's place) | seven quick cuts on the walk, 5 each, then a 170 px blast: 20, shoves 130 px |

In `tesmock.sh` the game's own moves are `t1` to `t5` and `dance`; `wave`, `moon` and the tables' other ids are the spares.
