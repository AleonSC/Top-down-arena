# Nodachi rework (design)

Status: **mockup**, waiting for the owner's picks. Nothing of it is in the game; what is there is `Docs/Nodachi.md`.

## The owner's ask (Jan 1)
- Try a **stance change for all melee**, with the Nodachi first. **The change does a move of its own.**
- Show the first stance's moves, the change's move, then the second stance's moves.
- If the idea doesn't land: one chain and a **normal Alt attack**.

The Nodachi already has two stances on Alt; what is new is the move on the change, and the chains cut from five steps to four.

## Mockup: the pick page
<https://claude.ai/artifact/3znq8KBgCAqTPEHCyptvDE>: the whole flow on top, then the Arashi chain (edit it), the
change (pick one), the Mamori chain (edit it). The picks are in the page's db, collection `picks`: `chain-arashi`,
`chain-mamori` (`chain`, `note`) and `ebb`, `root`, `iai`, `alt` (`pick`, `note`).
Clips: `Tools/Preview/nodmock.sh 1 <name>=<move>[+<move>...] ...`. Numbers are first guesses.

Proposed chains: **Arashi** `drag`, `kesa`, `gale`, `split`; **Mamori** `t10`, `flick`, `t13`, `flash`.

| Id | Change | Into Mamori | Into Arashi |
|---|---|---|---|
| `ebb` (proposed) | Ebb & Surge | a hop 110 px back behind a 160 px cut: 20, shoves | a dash 150 px through them, a rising cut: 22, launches 0.4 s |
| `root` | Root & Uproot | the blade driven into the floor, a 130 px ring: 14, shoves 70 px, stops shots | ripped out in a full circle, 190 px: 24, launches 0.55 s |
| `iai` | Noto & Iai | slid home with a click, everyone within 180 px is cut: 18 | a 150 px draw cut, 20, then a crescent flies 330 px: 16 |
| `alt` | no stances | one chain; Alt is one big move on a cooldown (shown with Issen) | |

The move would have a cooldown of about 5 s each way (the Vowguard's is 6 s); in between, Alt only changes stance.

| Id | New move | Stance | What |
|---|---|---|---|
| `drag` | Hikizuri | Arashi | the point dragged on the floor, then ripped up across: 165 px, 24, launches 0.5 s |
| `kesa` | Kesagiri, reversed | Arashi | left shoulder to right hip with a long step: 170 px, 26 |
| `gale` | Tatsumaki | Arashi | two full turns walking 110 px: 180 px round you, 16 each |
| `split` | Kabuto-wari ◆ | Arashi | a 90 px leap, an overhead chop, the floor opens in a 270 px line: 64, stuns 0.8 s |
| `flick` | Suriage | Mamori | a rising flick that bats small shots back: 145 px, 14 |
| `flash` | Issen ◆ | Mamori | drawn back, held, one cut down a 330 px line; the hits land a beat later: 56 |

Today's moves are `t00` to `t04` (Arashi) and `t10` to `t14` (Mamori), in their order in the game.
