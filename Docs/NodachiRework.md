# Nodachi rework (design)

Status: **built** (Jan 1, protocol 660 unchanged), as shown on the pick page's top clip: the proposed chains with Ebb & Surge. How it works now: `Docs/Nodachi.md`.
The two other changes (Root & Uproot, Noto & Iai) stay as mockups only.

## The owner's ask (Jan 1)
- Try a **stance change for all melee**, with the Nodachi first. **The change does a move of its own.**
- Show the first stance's moves, the change's move, then the second stance's moves.
- If the idea doesn't land: one chain and a **normal Alt attack**.

The Nodachi already has two stances on Alt; what is new is the move on the change, and the chains cut from five steps to four.

## Mockup: the pick page
<https://claude.ai/artifact/3znq8KBgCAqTPEHCyptvDE>: the whole flow on top, then the Arashi chain (edit it), the
change (pick one), the Mamori chain (edit it). The picks are in the page's db, collection `picks`: `chain-arashi`,
`chain-mamori` (`chain`, `note`) and `ebb`, `root`, `iai`, `alt` (`pick`, `note`); the owner left none and asked for "as is in the preview".
Clips: `Tools/Preview/nodmock.sh 1 <name>=<move>[+<move>...] ...`; the game's own flow is `flow=t00+t01+t02+t03+ebb+t10+t11+t12+t13+surge`.

| Id | Change | Into Mamori | Into Arashi |
|---|---|---|---|
| `ebb`, `surge` (**built**) | Ebb & Surge | a hop 110 px back behind a 160 px cut: 20, shoves | a dash 150 px through them, a rising cut: 22, launches 0.4 s |
| `root` | Root & Uproot | the blade driven into the floor, a 130 px ring: 14, shoves 70 px, stops shots | ripped out in a full circle, 190 px: 24, launches 0.55 s |
| `iai` | Noto & Iai | slid home with a click, everyone within 180 px is cut: 18 | a 150 px draw cut, 20, then a crescent flies 330 px: 16 |
| `alt` | no stances | one chain; Alt is one big move on a cooldown (shown with Issen) | |

The move has a 5 s cooldown each way (the Vowguard's is 6 s); in between, Alt only changes stance.

| Id | New move | Stance | What |
|---|---|---|---|
| `t00` | Hikizuri | Arashi | the point dragged on the floor, then ripped up across: 165 px, 24, launches 0.5 s |
| `t01` | Kesagiri, reversed | Arashi | left shoulder to right hip with a long step: 170 px, 26 |
| `t02` | Tatsumaki | Arashi | two full turns walking 110 px: 180 px round you, 16 each |
| `t03` | Kabuto-wari ◆ | Arashi | a 90 px leap, an overhead chop, the floor opens in a 270 px line: 64, stuns 0.8 s |
| `t11` | Suriage | Mamori | a rising flick that bats small shots back: 145 px, 14 |
| `t13` | Issen ◆ | Mamori | drawn back, held, one cut down a 330 px line; the hits land a beat later: 56 |

`t10` (Kasumi-zuki) and `t12` (Tsuka-ate) are kept from before. Gone with the rework: Nukitsuke, Engetsu, Tenchi, Nagi, Nidan-zuki, Senbon-zuki, Hiki-zuki.
