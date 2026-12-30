# Excalibur rework

**Status: mockups, waiting for the owner's pick** on the [pick page](https://claude.ai/artifact/PXV44f7jtTkhgMUuS39YTU). Nothing is in the game yet.

Clips: `Tools/Preview/excaliburmock.sh 1 <id> ...` (`ShotExcaliburMock.cs`; preview only). Numbers are first guesses.

## Before (`today`, `today-end`)

- Draw: 0.5 s in a shaft of light; the sword appears from nowhere and nobody is hit.
- Fire (10 s): a swing every 0.38 s, 60 in 230 px, and a shockwave of 90 out to 700 px; every fourth a Judgement, 140 and 180. About 470 DPS on one enemy, most of it from the waves.
- End: a ring, 120 in 200 px.

## The draw (one)

| Id | Name | What | Numbers |
|---|---|---|---|
| `stone` | Sword in the Stone | a boulder comes up with the sword in it; two heaves, the third rips it out and the boulder flies through them | 1 s · 80 in 120 px · chunks 40 ahead |
| `lake` | Lady of the Lake | an arm of water holds it up; taken, the arm waves, and the first swing flings the water round | 1.2 s · 60 in 220 px · pushed 90 px |

## Fire (one)

All three drop the shockwaves: the sword does the hitting, so the reach is each one's own.

| Id | Name | What | Numbers |
|---|---|---|---|
| `grow` | Bigger Every Time | every swing the blade is longer; the fourth is a chop as long as the room | 150 · 210 · 270 · 500 (a 560 px line), about 470 DPS |
| `surf` | Hang Ten | held: dropped flat, jumped on and ridden through them; kicked up, caught, and brought down | 200 per 0.25 s under it, about 400 px, untouchable · chop 400 (96 px), about 290 DPS on one, more on crowds |
| `heavy` | Too Heavy | dragged, heaved round, and its weight spins the knight; the chop lifts them off their feet | 200 · 260 · 650 (122 px, and a 130 px split), about 460 DPS |

## The end (one)

| Id | Name | What | Numbers |
|---|---|---|---|
| `table` | Round Table | twelve swords of light land in a ring, go round once with the swing, then fly outward | 60 each landing · 180 all round · 120 as they fly 500 px |
| `give` | Give It Back | hurled spinning; the arm catches it, waves it round and takes it down in a whirlpool | 150 in a 190 px wide line · pulls in from 150 px · 250 as it closes |
| `seal` | Back in the Stone | a leap, driven in to the hilt; the floor splits in a cross of light, the sword stays behind | 300 in 105 px · arms 270 px, 200 · stun 1.5 s |

Heavies and bosses take the damage but aren't moved. A part with nothing picked stays as it is today.

## Open when building

- The waves also cut enemy shots (Judgement's the red ones too): decide what the picked Fire cuts.
- Mastered (13 s, waves 30% further) needs a new second half if the waves go.
- The draw and the end aren't part of the 10 s.
