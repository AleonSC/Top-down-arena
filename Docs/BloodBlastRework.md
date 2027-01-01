# Blood Blast rework (design)

Status: **built** (Jan 1, no protocol change). Its stacks, kill heal and Blood Harvest are as before: `Docs/BloodBlast.md`.

## The picks (Jan 1)
- **Alt: Crimson Tide, ridden.**
- The chain was left as proposed: **Reaper's Hook, Red Talons, Bonesaws, Briar Patch, Blood Moon**.

## As built
Rules `Core/BloodBlast.cs`, times and shapes `Core/BloodBlastMotion.cs`; poses `Views/Models/HemoClips.cs`, look `Game/BloodBlastFxLook.cs` and `BloodBlastForge.cs`, sounds `Game/BloodBlastSoundBank.cs`; suite `bloodblast`; clip `Tools/Preview/blastmock.sh 1 today`.

| Step | Damage | Reach | Lands | Time | Health |
|---|---|---|---|---|---|
| Reaper's Hook | 36, hauls in 34 px | 152 px, 250° | 0.27 s | 0.8 s | 1.5% |
| Red Talons | 16 + 16 + 24 | 158 px, 150°; the burst 96 px | 0.19, 0.36, 0.56 s | 0.8 s | 1.5% |
| Bonesaws | up to 3 x 14, + 24 | 212 px out; the burst 62 px | 0.32-0.86 s | 1.0 s | 2% |
| Briar Patch | 50, thrown up | seven ranks out to 212 px | 0.34-0.54 s | 1.06 s | 2.2% |
| Blood Moon | 84, thrown up, stun 0.6 s | 232 px, 116 px wide | 0.86 s | 1.56 s | 3.3% |

- A step goes where he aims as it lands. The chain never times out. A parry takes back a step that hasn't landed.
- **Crimson Tide**: 12% max health, 8 s; rises 0.36 s, carries him 196 px (enemies can't turn him, he can't fire, parry or dodge), 40 to everyone it meets and sweeps them along; breaks at 1.16 s for 65 in 105 px, thrown up, stun 0.6 s; 3.5% max health back from each (at most 8).
- Measured: 72 damage a second on one target (it was 60).

## The owner's ask (Jan 1)
- Mockups of a reworked Blood Blast, **with an Alt attack**.

## The mockup's pick page
<https://claude.ai/artifact/AxeHTPX51iTAhVEhseX3WG>. Picks are in its db (`picks`): `chain-fire` (the chain built), and `alt-wyrm`, `alt-letting`, `alt-maw` or `alt-tide`.
Clips: `Tools/Preview/blastmock.sh 1 <clip> ...`; `today` is the built weapon, played by the game; the rest is acted out.

One chain, no stances. His blood forges another weapon every step; each hit still adds a blood stack.
First guesses, aimed at the old weapon's 53-60 damage a second (the proposed chain: 292 on one enemy in 5.2 s, 56 a second).

| Clip | The chain | What | Time | First guess |
|---|---|---|---|---|
| `c-scythe` | Reaper's Hook | a scythe swung right round, hauls them in | 0.8 s | 36, pull 34 px |
| `c-talons` | Red Talons | two rakes leave six wounds in the air, which burst | 0.8 s | 16 + 16 + 24 |
| `c-saws` | Bonesaws | two toothed wheels weave through the crowd, burst at the end | 1.0 s | 14 x 3 + 24 |
| `c-thorns` | Briar Patch | fists into the floor, ranks of thorns run out and lift them | 1.06 s | 50, thrown up |
| `c-moon` | Blood Moon (finisher) | a somersault with a crescent as tall as he is, splits the floor | 1.56 s | 84, thrown up, stun 0.6 s |
| `c-cyclone` | *Red Cyclone* (spare) | four turns with two blades, drags them round him | 1.14 s | 14 a turn |
| `c-volley` | *Spear Gallery* (spare) | seven spears over him, one each, then they burst | 1.04 s | 30 + 24 |

| Clip | The Alt (one of them) | What | First guess |
|---|---|---|---|
| `a-wyrm` | Crimson Wyrm | a blood serpent rears up behind him and crashes through the crowd | 110 in 120 px, stun 0.7 s, heals 4% each |
| `a-letting` | Heartrend | rips their stacks into a beating heart, crushes it, thorns burst out of each | 30 + 12 a stack, heals 1.5% a stack |
| `a-maw` | The Red Maw | a mouth opens under them, drags them in, bites twice | 45 + 75 in 95 px, stun 0.6 s, heals 3.5% each |
| `a-tide` | Crimson Tide, ridden | the old wave, ridden 200 px with everyone swept along | 40 + 65, stun 0.6 s, heals 3.5% each |

Every Alt: 12% max health, 8 s cooldown (as the old Crimson Tide: 60 damage, no heal).
