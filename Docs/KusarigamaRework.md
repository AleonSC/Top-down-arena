# Kusarigama rework

**Status: built** (owner's picks, Dec 29; protocol 644). Fire: Cut, Backhand, Out, Slam, Chop. Alt: Dragnet. The Whirl, its snap and the old drag throw are deleted (owner OK).
Pick page: https://claude.ai/artifact/96bp8ZhUgQxSWbnwedfNZd.

## The moves

| Press | What | Damage | Holds Fire | Strikes at |
|---|---|---|---|---|
| 1 Cut | low, right to left, 144 degrees, 110 px | 14, stun 0.12 s | 0.30 s | 0.12 s |
| 2 Backhand | back across, the same reach | 14, stun 0.12 s | 0.28 s | 0.07 s |
| 3 Out | the sickle thrown through a 200 px line; it flies home by itself | 16 | 0.35 s | leaves at 0.05 s, 200 px by 0.22 s, home by 0.35 s |
| 4 Slam | the weight, up and down where you aim (60 to 150 px out), 75 px crater | 45, stun 0.5 s, thrown up | 0.65 s | 0.36 s |
| 5 Chop | a leap of up to 70 px, short of what you aim at, then the sickle overhead, 60 px | 40, stun 0.3 s | 0.62 s | 0.23 s |

129 in 2.2 s: 59 DPS. A press within 1 s goes on with the string. Dragnet (Alt, 7 s cooldown): both ends fly 240 px out, 100 degrees apart (leave at 0.19 s), the chain between them hauls
everyone in it to your feet (0.50 to 0.72 s): 30, stun 0.6 s. Heavies and bosses take the damage but aren't moved.

A parry takes back whatever hasn't landed and starts the string over (`DropKusariMove`), as for every melee combo.

State (replicated): `KusariMove` (0 none, 1 to 5 the string, 6 Dragnet), `KusariT` (s into it, at its own speed), `KusariAim` and `KusariFar`; `Core/Kusarigama.cs` plays it on the host and
`Views/Models/KusariMoves.cs` draws body, weapon, chain, ink and blows from the same clock.

## Before

- Fire: cut 16 (144°, 96 px), then a throw 34 (280 px, drags to your feet): 50 in 0.95 s, about 53 DPS. Alt held: Whirl, 12 a hit, 30 on release.
- Two presses, always the same. The dragged enemy is shown in ice (`Hold` sets `FrozenT`). The Whirl turns round a body that hardly moves.

## The options the owner picked from: Fire string (one)

| Id | Name | Presses | Total |
|---|---|---|---|
| `reap` | Reap & Haul | low cut 14 · backhand 14 · throw and haul 22 (280 px) · overhead chop 40 (60 px) | 90 in 1.6 s, 56 DPS |
| `meteor` | Meteor | side swing 18 (150 px, 200°) · full turn 18 (170 px) · slam 45 (75 px, stun 0.5 s) | 81 in 1.45 s, 56 DPS |
| `twin` | Twin Reaper | sickle out 16 (200 px line) · ripped back 16, pulls 60 px · both ends round you 2 × 18 (130 px) | 68 in 1.3 s, 52 DPS |

## Alt (any)

| Id | Name | What | Numbers |
|---|---|---|---|
| `grinder` | Grinder | the Whirl redone: your whole body turns with it; let go to sling the weight and the pack where you aim | 12 a hit, pulls from 200 px, sling 45 in 80 px, up to 260 px away, 3 s cooldown |
| `leash` | Grave Leash | the weight bites, the chain hauls you to it, cutting all you pass; you land behind it | 360 px, 40 and 20 to those passed, 6 s cooldown |
| `bound` | Bound Fates | loops up to 5 enemies and pulls them into one knot; a hit on one hurts all | 140 px loop, tied 2.5 s, 40% shared, 10 s cooldown |
| `mill` | Sickle Mill | the sickle spins at the cursor on the taut chain; press again to rip it home | 10 hits of 6 in 1.5 s, pulls from 90 px, rip 30, 8 s cooldown |
| `dragnet` | Dragnet | both ends thrown wide round the crowd, all of it hauled to your feet | 30, 100° and 240 px, stun 0.6 s, 7 s cooldown |

Heavies and bosses take the damage but aren't moved.
