# Nunchaku: the Ninja DPS's fourth weapon

Status: **built** (Nov 2026); two stances since Jan 1 (protocol 668). The rework's picks and its page: `Docs/NunchakuRework.md`. The first design's mockup:
`Docs/Mockups/ninja-nunchaku.html`, variant Twin Storm.

> A black lacquered nunchaku with crimson bands in each hand. **Storm** hits fast and hard up close; in the **Windmill** both spin as wheels that send shots back,
> and one tap of Alt goes from one to the other with a leap.

## Decisions (owner)
- **Slot:** Ninja DPS, **Choice 3** (the 4th weapon key), after the Arc Knuckles in the Wildcard's list.
- **Alt:** one tap, a move of its own each way: **Rotor** in, **Hammerfall** out (Jan 1).
- **The bullet deflection stays**, as what the Windmill is for; the shots it has counted **fly back out on the way to the Storm** (Jan 1).

## The chains (the weapon's Damage is 20)
A press plays the next step of the stance you're in; a second without one, a change of stance or the parry starts it over. Times: `Core/NunchakuMotion.cs`.

| Storm | Damage | Shape | Lands | Next press |
|---|---|---|---|---|
| Double Snap | 2 x 20 | a 118 px line, 22 px either side | 0.16, 0.3 s | 0.36 s |
| Coil | 36 | all round, 128 px; shoves 30 | 0.31 s | 0.48 s |
| Drumroll | 5 x 10 + 22 | a 105 px line, 28 px either side; walks 46 px over them | 0.2 to 0.7 s | 0.76 s |
| Thunderclap | 82 | 96 degrees, 175 px; stuns 0.8 s, throws up | 0.41 s | 0.86 s |

| Windmill | Damage | Shape | Lands | Next press |
|---|---|---|---|---|
| Buzzsaw | 3 x 10 + 14 | a 112 px line, 24 px either side; steps in 34 px | 0.2 to 0.42 s | 0.44 s |
| Gate | 20 | 170 degrees, 122 px; shoves 92 | 0.25 s | 0.44 s |
| Crosswind | 12 + 12 + 14 | all round, 145 px; drags them in to 66 px (not heavies) | 0.28, 0.5, 0.72 s | 0.8 s |
| Long Link | 60 | a 262 px line, 30 px either side; stuns 0.8 s | 0.63 s | 1.02 s |

- Storm is about 95 damage a second on one target (as the old combo was), the Windmill about 60.
- A step's own walk goes only as far as the first enemy, and not while you walk yourself.
- **+1 (extra projectiles):** another wave after the Thunderclap and Long Link, 40 px farther and 0.2 s later, at 60%.

## Alt: the change of stance
Each move has its own 5 s cooldown (the ring round you); while it cools, Alt only changes stance (0.3 s between). Nothing touches you in the air.

| Move | Into | Damage | What |
|---|---|---|---|
| Rotor | Windmill | 22 | flies 112 px over them, deflecting; hits 116 px round where it lands, shoves 42 |
| Hammerfall | Storm | 36 | straight up and down: 122 px round a point 52 px ahead, stuns 0.6 s, throws up |

## The Windmill's guard
- At rest both chucks spin a wheel (46 px) at each side in front of you; you move at 75%. An enemy touching one takes 6 and is shoved 36 px out, each once every 0.3 s.
- Every small enemy shot (not unblockable ones) that meets a wheel goes back at the nearest enemy within 420 px as your own (6 damage) and is counted, up to 8 (ticks over
  your head; the wheels' rims get brighter).
- **It stays up while you attack**, each step with its own reach: Buzzsaw in front of the grinding wheel, Gate across its arc, Crosswind and Long Link's wind-up all round you.
  The one opening is Long Link's slam (0.54 to 1 s).
- **The volley:** changing to the Storm throws every counted shot out again, a bolt each (10 damage, turning after its enemy, shared over the nearest), as Hammerfall lands,
  or at once without it.

## Card
- **Iron Links** (Rare, 2 stacks): the wheels are 25% wider, and each bolt of the volley deals 3 more.

## Sounds
Airy whooshes with a hum, electric cracks on the snaps, a boom under the slams (`Game/NunchakuSoundBank.cs`; the first set: `Docs/Mockups/nunchaku-sounds.html`).

## Code
`Core/Nunchaku.cs` (host and your own game), `Core/NunchakuMotion.cs` (the steps), `Game/NunchakuArms.cs` (both chucks' poses), `Game/NunchakuLook.cs` (drawing them),
`Game/NunchakuFxLook.cs` (wakes, wheels, effects), bodies in `Game/Views/Models/NinjaMoves.cs`. Clips: `Tools/Preview/nunmock.sh`; preview `NUNCHAKU=<s>`; test suite `nunchaku`.
