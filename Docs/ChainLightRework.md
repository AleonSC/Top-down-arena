# Chain Light rework

Status: **built** (Jan 1): Fire is `live` Live Chain (`Core/ChainLight.cs`), the Alt `wheel` Chain Wheel (`Core/ChainWheel.cs`), the owner's picks; the cone and the Storm Rod are deleted. Pick page: <https://claude.ai/artifact/AvneY5f8LYD7MxDECQsfAf>. The game's own clips: `Tools/Preview/chainclip.sh 1`.
Clips of the real thing: `Tools/Preview/chainclip.sh`. The mockups' code is gone (git history has it). **The other looks' damage and times are first guesses.**

## Before

- Fire: a cone, 320 px and about 70° wide, every 0.5 s: 40 damage shared between everyone in it (80 DPS on one, 20 each on four). One flick of the rod, over and over.
- Alt, Storm Rod (10 s): a rod that stands 5 s and repeats half of each cast within 200 px.
- It's a Healer's weapon that heals nobody, and nothing in it is a chain.

## The idea

The light becomes a real chain, with links: it catches, holds and drags enemies, and heals the allies it passes through.

## Fire (one)

| Look | What | Numbers |
|---|---|---|
| `ring` Close the Ring | three presses: a chain through two enemies; one through an ally and the rest, which closes the ring; haul it shut, and they're dragged together as it goes off | 24, 24, then 50 in 85 px over 1.6 s: about 60 DPS on one; heals 10 a pass, 15 as it shuts |
| `live` Live Chain | hold: it locks on and grows a link about every 0.4 s, to 5, through allies too; the longer the chain, the harder it burns. Let go: the light runs down it and each link goes off | 10, 5 times a second, +10% a link; 30 each in 44 px, the last in 82 px: about 60 DPS on one; heals 12 a second |
| `glass` Burning Glass | hold: today's shared cone, squeezed from 80° to 12°, so fewer share it; let go: a beam, and chains leap from it to those beside it | 80 a second shared for 1.2 s, beam 45, chains 25: about 70 DPS on one; heals 12 a second in the light |

## Alt (any; in place of Storm Rod)

| Look | What | Numbers |
|---|---|---|
| `shackle` Shackles | leap and drive the rod into the floor: chains run out, bind everyone near, then are torn out | 20, held 1.1 s, 40 as they tear, 175 px, heals 20, 10 s |
| `trip` Tripline | throw the rod; a chain stays taut from your hand to it: run, and it sweeps them off their feet; the rod flies back | 30 and thrown up, 15 on the way back, 300 px, heals 15, 7 s |
| `wheel` Chain Wheel | three turns with the chain out round you: shots break on it, enemies are pushed out; then it's cracked down | 12 a turn, 118 px, 40 in 150 px, heals 10 a turn for those inside, 9 s |
| `anchor` Anchor Drop | pull an anchor of light down out of the sky, then haul it back with everyone it caught | 50 in 92 px, hauled 130 px, 25 as it stops, heals 15, 10 s |

Heavies and bosses take the damage but aren't held or moved. None of the Alts pulls an ally: the Arcane Tether does that.
