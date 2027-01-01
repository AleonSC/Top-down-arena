# Wolf Whistle rework

**Status: mockups, waiting for the owner's picks** on the [pick page](https://claude.ai/artifact/K3SGfdJMr3URXMsGCkvEED). Nothing of it is in the game. Clips: `Tools/Preview/wolfmock.sh` (`ShotWolfMock.cs`), with four wolves. Numbers are first guesses.

## Today (`today`)

- Fire: hold to shoot darts (6.5 every 0.3 s) that mark prey for 4 s; the wolves go and bite it by themselves (12 every 0.5 s, a takedown of 20 a wolf and a 0.6 s stun). About 66 DPS. You hold a button and watch.
- Alt: the pack merges into an alpha, or splits again.

## The idea

Every note is a command: a wolf bites when you whistle, where you point. Kept in every option: the pack grows by kills (one wolf per 10, up to 5) and soaks 10% of the damage you take. It's a ranged weapon, so it gets no stances.

## Fire (one)

| Look | What | Numbers |
|---|---|---|
| `notes` Three Notes | three presses: notes one and two each send a wolf leaping through the target; the long third note brings the whole pack in from every side | 16, 16, then 30 + 10 a wolf in 80 px and a 0.6 s stun, over 1.7 s: about 60 DPS on one |
| `point` Point and Pounce | hold and sweep the whistle over enemies to mark them (up to 5, and several can go on one); let go, and each wolf leaps at its own | 36 a wolf: about 65 DPS with every mark on one |
| `run` Running Pack | hold: the wolves run a loop between you and your cursor, faster the longer you hold, biting whatever is on it | 11 a pass: about 60 DPS |

## Alt (any; in place of the merge)

| Look | What | Numbers |
|---|---|---|
| `ride` Ride the Alpha | the pack becomes one alpha and you jump on: through a line of enemies, a leap, a slam, and you flip off | 40 + 8 a wolf, 300 px, 95 px slam, 8 s |
| `ring` Close In | the pack runs a shrinking ring that herds a crowd together, then all go in at once | 60 + 8 a wolf, from 128 px to 62 px, 9 s |
| `howl` Moon Howl | the moon comes up and you all howl: everyone close is stunned, and the pack hunts by itself in the moonlight | 0.8 s stun in 230 px, bites +50% for 5 s, 10 s |
| `fetch` Fetch | two wolves each grab an enemy, drag it back to your feet and slam it down, knocking over whoever is in the way | 30 each, 200 px, 1 s stun, 7 s |

Heavies and bosses would take the damage but not be herded, dragged or knocked aside.
