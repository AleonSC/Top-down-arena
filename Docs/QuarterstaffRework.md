# Quarterstaff rework

Status: **built** (Jan 1): the chain as proposed and Gathering Light, the owner's picks. Numbers: `Core/Quarterstaff.cs`; what each does: `README.md`.

## As built
- Chain: Sweep 12, Return Sweep 14, Halo 22, Lantern Slam 40. The pushes are small (12 to 46 px, were 70 to 120), so the chain keeps its enemies in reach.
- **Gathering Light** replaces the Lighthouse and costs what it did: full Radiance. It roots you for 1.8 s; a stun breaks it. Bullets that come near are drawn in.

## The owner's ask
- Rework the Healer Knight's Quarterstaff, with Alts mocked up as well.
- **No stance change**: one chain, and an Alt that **heals allies and damages enemies**.

## The mockup
Pick page: <https://claude.ai/artifact/PdWoVW1n62KgCkWLa9uTDW>. Picks are in its db (`picks`): `alt-...` (the Alt) and `chain-staff` (the chain built).
Clips: `Tools/Preview/staffmock.sh 1 <clip> ...`; `today` and `today-alt` are played by the game (now the rework itself), the rest is acted out.
**Damage, heals and times are first guesses**; none of them is in the clips.

| Alt | What | First guess |
|---|---|---|
| Will-o'-Wisp | the flame leaves the lantern, hits enemies by itself, heals both allies, comes home; you keep fighting | 5 hits of 22, stun 0.5 s, heals 20 each |
| Beacon Stamp | the staff's foot stamped down: a ring that hurts and shoves enemies, heals allies | 45, 142 px, stun 0.6 s, heals 20 each, 0.9 s |
| Gathering Light | light drained out of every enemy near you into your allies, then a burst | 30 a second for 1.2 s, then 30, 215 px, heals what it drains |
| Shepherd's Round | the staff thrown spinning through enemies, round behind past both allies, back to the hand | 30 a hit, heals 20 each, empty-handed 0.8 s |
| Left Light | the flame left hanging while you leap back; it bursts | 50, 116 px, leap 88 px, heals 20 each |
| Searchlight | the old Lighthouse, but levelled, walking and turning; its burn heals | 45 a second, 320 px, 1.8 s |

| Chain | What | First guess |
|---|---|---|
| Lantern Sweep | as today, and bats shots back | 12 |
| Return Sweep | the same back | 14 |
| Halo (new) | two turns: the lantern draws a ring of light that flares when it closes | 22, 132 px, heals 2x |
| Lantern Slam | as today | 40, stun 0.6 s, heals 3x |
| *One-Two* (spare) | the iron foot, then the lantern | 10 + 16 |
| *Ankle Sweep* (spare) | the foot low around: trips | 12, stun 0.9 s |
| *Rising Lamp* (spare) | rips up, launches | 24 |
| *Ember Cast* (spare) | a ball of light flicked 208 px | 26, 62 px burst |
| *Vaulting Kick* (spare) | up the planted staff, both boots out | 28, stun 0.9 s |
