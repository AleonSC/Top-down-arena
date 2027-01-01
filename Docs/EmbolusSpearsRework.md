# Embolus Spears rework (design)

Status: **mockup** (Jan 1), preview only: nothing is in the game. Waiting for the owner's picks.

## The owner's ask (Jan 1)
- Mockups of reworks for the DPS Hemomancer's Embolus Spears, **with an Alt attack**. So: one chain, no stances, and a strong Alt to pick.

## The weapon today
Rules `Core/EmbolusSpears.cs`, looks `Game/EmbolusLook.cs`. Fire throws the left spear, then the right (42 each, 12% of max health each, pierce, stick in the wall); a third Fire calls both back through enemies and gives the health back. Alt bursts the stuck ones where they are. About 97 a second.

## Mockup: the pick page
<https://claude.ai/artifact/TE5peLnQTieadnXsQhMfjF>. Picks are in its db (`picks`): `alt-impaler`, `alt-great`, `alt-maiden`, `alt-tourniquet`, `alt-descent` or `today` (the Alt), `chain-spears` (the chain built).
Clips: `Tools/Preview/embolusmock.sh 1 <clip> ...`; `today` is played by the game, the rest is acted out.
Damage and times are first guesses. Every move starts and ends with both spears in hand (they come back, or new ones harden).
Health, a proposal: a move costs what a throw costs today, a spear that comes back returns its cost, and a burst returns a little for each enemy it hits.

| Clip | The chain | What | First guess |
|---|---|---|---|
| `c-cross` | Crosscast | both thrown through the crowd in a cross on cords of vein, then torn back through it | 42 out, 42 back, 1.0 s |
| `c-drill` | Vein Drill | the two locked together as a drill: bores in, drags enemies onto it, bursts | 10 x 9, then 50 in 112 px, 1.2 s |
| `c-root` | Bloodroot | both driven into the floor; a vein runs to each enemy and a cluster of spikes lifts it | 70, off its feet 0.4 s, 1.16 s |
| `c-rain` | Clot Rain (finisher) | both hurled at the sky; 16 come down on the crowd, stick, and burst together | 30, then 90 in 126 px, 1.66 s |
| `c-wheel` | *Pinwheel* (spare) | glides in with both whirling round him on their cords | 28 a pass, 1.32 s |
| `c-line` | *Bloodline* (spare) | harpoons one enemy, rushes along the cord, stabs, flips away as the spears burst | 42 + 60, then 60 in 104 px, 1.3 s |

| Clip | The Alt (one of them) | What | First guess |
|---|---|---|---|
| `a-impaler` | Impaler | a pool of blood spreads under the crowd; a forest of spikes impales everyone and holds them up, then shatters | 90 + 70 in 124 px, held 0.66 s, 9 s |
| `a-great` | Great Embolus | the two fuse overhead into one giant spear; hurled, it pins the front enemies and blows up | 100 on the line, 130 in 166 px, 10 s |
| `a-maiden` | Iron Maiden | 14 spears ring the crowd; he claps and they all slam in, then burst out | 110 + 80 in 120 px, held 0.4 s, 10 s |
| `a-tourniquet` | Tourniquet | the spears wind cords round the crowd, pull it into a heap, haul it to him and burst | 20 x 2, 50, then 100 in 132 px, 9 s |
| `a-descent` | Crimson Descent | up on a jet of blood, down on the crowd with both spears; spikes burst out of the crater | 120 + 60 in 170 px, he lands there, 9 s |
