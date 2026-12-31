# Vowguard rework (design)

Status: **built** (Dec 31, protocol 660): the owner's chains are the default (Valor: Edge Cut, Backhand Cut, Rising Cut,
Shield Toss, Vow Lance; Sanctuary: Halo, Rampart), the switch is Slam and Snap, and the other old moves are removed. What's
in the game is `Docs/Vowguard.md`; this page is the record of the mockups.

## The owner's decisions
- **Alt stays a stance change** (Valor, Sanctuary).
- **Chain building stays**: the rework changes the moves the chains are built from.
- **The switch does something** by itself.

## Mockup: the chain builder
<https://claude.ai/artifact/7QwoWfqM37Xpt9WAmrFBhr>: build each stance's chain (up to 10 steps) from today's moves and the
new ones, watch it play move after move, and watch both stances with the Alt switch. The picks are in the page's db:
`chains/valor`, `chains/sanctuary` (`steps`), `chains/switch` (`id`), `chains/note` (`text`).
It replaced a page of separate clips, which was too confusing; the owner had picked Slam and Snap, Rising Cut and Shield Toss
there, and the builder starts from those. Clips: `Tools/Preview/vowmock.sh 1 mv-<VgMove> c-<name> ...`
(today's moves are played by the game, the new ones are mockups). Numbers are first guesses.

| Id | Switch | To Sanctuary | To Valor | Limit |
|---|---|---|---|---|
| `sw` | Today's | the stance only | the rim shoves what's on you | none |
| `plant` | Slam and Snap | the shield slams down: pops shots, shoves foes (120 px) | the shield flies out and snaps back, 20 in a line | 6 s each |
| `vault` | Vault | leap to the hurt ally shield first, 15 ward | leap at your aim sword first, 22 where you land (220 px) | 6 s each |
| `cash` | Cash In | spends Faith: heal 3 + ward 3 a point to all allies | spends Faith: a beam, 8 a point | Faith is the cost |

| Id | New Valor move | What |
|---|---|---|
| `rising` | Rising Cut (link) | uppercut, 16, launches |
| `flurry` | Triple Thrust (link) | 7 / 7 / 10 out to 165 px |
| `toss` | Shield Toss (link) | the shield bounces through 3 foes (14) to a hurt ally (heals 10) |
| `sunfall` | Sunfall (finisher) | leap, sword driven down: 30 within 120 px, stun 0.5 s |
| `lance` | Vow Lance (finisher) | 40 down a 340 px line, heals allies it crosses 10 |
| `seal` | Threefold Seal (finisher) | a triangle of light: 34 inside, stun 0.6 s, allies inside heal 10 |

| Id | New Sanctuary move | What |
|---|---|---|
| `guard` | Thorn (link) | thrust 12 over the rim, 150 px, guard stays up |
| `mirror` | Mirror (link) | catches shots 0.6 s, throws each back |
| `bond` | Oath Tether (link) | 6 s bond: your hits heal them, your shield takes some of their shots |
| `intercede` | Intercede (link) | swap places, shield up 1 s; they get a ward and speed |
| `halo` | Halo (finisher) | ring of light, 160 px: 15 ward, heals 10, foes pushed out |
| `rampart` | Rampart (finisher) | a crescent wall of light for 3 s, stops shots, heals 3/s behind |

The owner kept only the moves in their chains (the other 17 old moves are deleted).
Owner's note on the Valor chain: a second Edge Cut after the first, the opposite direction (Backhand Cut).

## First round (not wanted)
Three fixed Fire options and three cooldown Alts in place of the stances. Turned down: Alt must stay a stance change.
