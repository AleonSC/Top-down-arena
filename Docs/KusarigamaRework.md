# Kusarigama rework

**Status: picked, not built yet.** Fire: the owner's own string (below), its ending still to be chosen. Alt: Dragnet. The Whirl, its snap and the old drag throw are to be deleted (owner OK, Dec 29).
Pick page: https://claude.ai/artifact/96bp8ZhUgQxSWbnwedfNZd. The clips are the game's own 3D drawing, acted out by `Tools/Preview/ShotKusari.cs` (`Tools/Preview/kusari.sh 1 string4 string5 dragnet`);
the game's code only has empty hooks for it (`KusariMock...`, partial methods), to go when the moves are built.

## The owner's string

Cut 14 · Backhand 14 · Out 16 (the sickle thrown through a 200 px line, Twin Reaper's) · Slam 45 (the weight, 75 px, 150 px ahead, stun 0.5 s, Meteor's). Then one of:

- `string4`: it ends there, 89 in about 1.7 s, 52 DPS.
- `string5`: a leap of 70 px onto the crater and the overhead Chop, 40 in 60 px: 129 in about 2.2 s, 59 DPS.

## Today

- Fire: cut 16 (144°, 96 px), then a throw 34 (280 px, drags to your feet): 50 in 0.95 s, about 53 DPS. Alt held: Whirl, 12 a hit, 30 on release.
- Two presses, always the same. The dragged enemy is shown in ice (`Hold` sets `FrozenT`). The Whirl turns round a body that hardly moves.

## Fire string (one)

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
