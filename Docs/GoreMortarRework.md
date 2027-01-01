# Gore Mortar rework

**Status: built. The owner picked `shells` (Three Shells, Fire) and `leap` (Red Leap, Alt)** on the pick page below. Rules: `Core/GoreMortar.cs`, `Core/RedLeap.cs`; look: `Game/Views/Models/GoreMoves.cs`; clips of the real thing: `Tools/Preview/goreclip.sh`. The others stay mockups.

The owner asked for reworks of the weapon, with an Alt attack.

## Before
- Fire: hold up to 0.9 s and lob a glob 160 to 520 px for 3% of max health: 27 in 70 px, and a 130 px pool that slows 40% for 4 s.
- Alt, Burst Pool: 50 to everyone in the newest pool and a 2 s taunt, 5 s cooldown. It does nothing with no pool out, so it isn't an attack of its own.

## Mockup: the pick page
<https://claude.ai/artifact/BBdQbkqkQp3WGrYyVeWa6u>
Picks are in the page's db, collection `picks`. Clips: `Tools/Preview/goremock.sh 1 <id> ...`; the looks are acted out
(`today` and `today-alt` are the weapon as it is now, played by the game). **Numbers are first guesses.**

| Id | Alt (one; in place of Burst Pool) | What | First guess |
|---|---|---|---|
| `hand` | Red Hand | he fires into the floor; a bulge runs under it, and a giant hand of gore rises under them, grabs, crushes and slams them down | 20, 20, then 50 in 110 px, stuns while it holds them; grabs in 62 px, 84 px from a pool; 10 s |
| `leap` | Red Leap | he blasts himself into the air, fires straight down from the top (ropes of blood hold them) and lands on them | 25, then 55 in 110 px, launches, taunts 2 s; 300 px at most; 9 s |
| `roll` | Rolling Clot | fired flat: a clot rolls along, grows, picks enemies up on its surface and bursts at the end | 12 each picked up, then 60 in 110 px, launches; 320 px; 8 s |

| Id | Fire (one) | What | First guess |
|---|---|---|---|
| `shells` | Three Shells | three presses: a glob and its pool; a rib out of his own side that bursts overhead and rains bones; his own heart, which beats twice, draws them in and bursts | 27; 8 a bone, up to 3 each, pins 1 s; 60 in 110 px, launches |
| `jaws` | Jaws | hold and lob; the pool opens into a mouth with bone teeth, bites twice and spits them out; the blood flies back to him | 30 a bite in 86 px, holds them, heals 5 for each enemy bitten |
| `drum` | Drumfire | hold: globs in pairs on his heartbeat, walking forward; let go and every pool erupts in turn in blood and bone | 14 a glob; 30 an eruption, up to 6, launches |

- Every Fire keeps the health cost and leaves pools.

## As built
- Numbers as shown: 27, 8 a bone (13 bones, 3 at most in anyone), 60; the leap 25 then 55. 58 damage a second held on one enemy and about 300 on a pack of nine; the lobby showed 116 before.
- Fire held or pressed runs the chain; it starts over 0.8 s after the last shell. It's aimed as each goes off, and the 3% is paid then. A parry or the Alt drops the one he's loading, free.
- The Glob's pool is 100 px, the Heart's and the leap's 130; the Heart shrinks your pools it touches as it beats, and takes them.
- Heavies and bosses take every hit and the taunt, but aren't pinned, pulled or thrown.
- Each extra projectile: one more Glob, 4 more bones, the Heart 15% harder. Deep Pool works on every pool.
- Red Leap: nothing can hit him in the air; pits are flown over, walls stop him; a stun ends it.
