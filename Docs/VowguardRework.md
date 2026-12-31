# Vowguard rework (design)

Status: **second round mocked up** (Dec 31), waiting for the owner's pick. What's in the game is `Docs/Vowguard.md`.

## The owner's decisions
- **Alt stays a stance change** (Valor, Sanctuary).
- **Chain building stays**: the rework changes the moves the chains are built from.
- **The switch does something** by itself.

## Mockups
Pick one switch and any of the new moves (`Tools/Preview/vowmock.sh`, clips on the pick page:
<https://claude.ai/artifact/7QwoWfqM37Xpt9WAmrFBhr>). Each new move takes one old move's place, so a stance keeps nine.
Numbers are first guesses.
The same moves as a chain builder (`Tools/PickPage/vowguard.json`; its picks are in its own db):
<https://claude.ai/artifact/Tn5VtUjscxPf6Ppw7j8GdE>.

| Id | Switch | To Sanctuary | To Valor | Limit |
|---|---|---|---|---|
| `plant` | Slam and Snap | the shield slams down: pops shots, shoves foes (120 px) | the shield flies out and snaps back, 20 in a line | 6 s each |
| `vault` | Vault | leap to the hurt ally shield first, 15 ward | leap at your aim sword first, 22 where you land (220 px) | 6 s each |
| `cash` | Cash In | spends Faith: heal 3 + ward 3 a point to all allies | spends Faith: a beam, 8 a point | Faith is the cost |

| Id | Valor move | Replaces | What |
|---|---|---|---|
| `rising` | Rising Cut (link) | Twin Strike | uppercut, 16, launches |
| `flurry` | Triple Thrust (link) | Lunge Thrust | 7 / 7 / 10 out to 165 px |
| `toss` | Shield Toss (link) | Shield Hook | the shield bounces through 3 foes (14) to a hurt ally (heals 10) |
| `sunfall` | Sunfall (finisher) | Shield Charge | leap, sword driven down: 30 within 120 px, stun 0.5 s |
| `lance` | Vow Lance (finisher) | Judgment Cleave | 40 down a 340 px line, heals allies it crosses 10 |
| `seal` | Threefold Seal (finisher) | Hallowed Slam | a triangle of light: 34 inside, stun 0.6 s, allies inside heal 10 |

| Id | Sanctuary move | Replaces | What |
|---|---|---|---|
| `guard` | Thorn (link) | Guarded Jab | thrust 12 over the rim, 150 px, guard stays up |
| `mirror` | Mirror (link) | Deflect Sweep | catches shots 0.6 s, throws each back |
| `bond` | Oath Tether (link) | Rally Tap | 6 s bond: your hits heal them, your shield takes some of their shots |
| `intercede` | Intercede (link) | Cover Ally | swap places, shield up 1 s; they get a ward and speed |
| `halo` | Halo (finisher) | Sanctified Ward | ring of light, 160 px: 15 ward, heals 10, foes pushed out |
| `rampart` | Rampart (finisher) | Aegis Dome | a crescent wall of light for 3 s, stops shots, heals 3/s behind |

`toss`, `lance`, `guard`, `bond`, `seal`, `intercede` and `rampart` are cut from the first round's clips
(`rebound`, `thorn`, `oathbond`, ...).

## First round (not wanted)
Three fixed Fire options and three cooldown Alts in place of the stances. Turned down: Alt must stay a stance change.
