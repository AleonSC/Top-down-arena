# Sanguine Orb rework

**Status: built. The owner picked `volley` (Blood Volley, Fire) and `maw` (Crimson Maw, Alt)** on the [pick page](https://claude.ai/artifact/8t4f6hYgq6uxPERTNymGi3). Rules: `Core/BloodVolley.cs`, `Core/CrimsonMaw.cs`; look: `Game/Views/Models/SanguineMoves.cs`; clips of the real thing: `Tools/Preview/sangclip.sh`. The others stay mockups: `Tools/Preview/sangmock.sh` (`ShotSangMock.cs`).

## Before

- Fire: an orb every 0.45 s that homes in at the last moment and circles an enemy, 16 plus a bleed stack (64 DPS). It charges the heal reserve; with 25 in it, an orb that
  touches a hurt ally coats them (30 over 4 s). One throw over and over, no finisher.
- Alt, Outpour (8 s, needs 10 reserve): the reserve pours out in a 150 px pulse that heals by its amount. It does nothing to enemies.

## Fire (one, or a chain of their steps)

| Look | Press 1 | Press 2 | Press 3 | First guess |
|---|---|---|---|---|
| `volley` Blood Volley | the orb ricochets from enemy to enemy and grows | you smack it back through them | you jump and spike it: it bursts in 112 px, its blood heals an ally | 18, 26, 70 |
| `moons` Blood Moons | a crescent sweeps round the pack | two crescents cross through it | they close into a full moon that drops on them, 114 px, and heals an ally | 20, 2 x 14, 64 |
| `bats` Colony | the orb bursts into 5 blood bats that bite and carry the blood to you or an ally | the same from the other side | a swarm of 16 | 5 a bite, heals 1 a bite |

About 60 DPS on one enemy, as today; every hit still bleeds and charges the reserve, and the last step's blood is today's coat.

## Alt (one; in place of Outpour)

Every one hurts and heals. The heal is the reserve, as in Outpour, but the attack works with an empty one. First guess: 8 s.

| Look | What | First guess |
|---|---|---|
| `drown` Drown | the orb swells into a globe that swallows the pack and drains it into an ally; you crush it and it bursts, 132 px | 30 drained, then 40 |
| `roll` Red Roller | you ride the giant orb; enemies stick to it, its track heals allies; you flip off and it bursts, 100 px | 25, then 45 |
| `maw` Crimson Maw | the orb hits the floor and toothed jaws rise round them: three bites, then it spits a clot that heals an ally, 104 px | 3 x 25 |
| `strings` Marionettes | the orb hangs overhead, its threads lift the enemies; you swing them, clap them together and slam them down, 116 px | 30, then 45 |

Heavies and bosses take the damage but aren't swallowed, lifted or carried.

## Cards

Rich Blood (+30% reserve, +30% coat) stays as it is. An extra projectile: +1 orb today; for a chain, +15% damage and healing (the Spirit Fan's rule), for the Colony +1 bat.

## As built

- Damage 14, 20, 54 (the first guess did 80 a second on one enemy; this does 62, as the old one's 64). Each hit bleeds and puts 6 in the reserve, the Spike 10.
- Fire held runs the chain; a press while the ball is out is kept for when it's back. It starts over a second after the last swing. A parry drops the swing but not the ball.
- The Serve goes for the enemy at your cursor, or the first on the way, then up to two within 200 px; the Return takes those it missed first. Nobody there: to your cursor and back.
- The Spike coats the hurt by it or by you for 25 of the reserve each, the most hurt first, you last. Nobody hurt: the reserve is kept.
- Crimson Maw: 8 s, 300 px reach, 104 px, 3 x 25; each bite that finds someone adds 10. Every hurt ally within 400 px, and you, is healed by the whole reserve. No Fire for 1.7 s.
- Each extra projectile: +15% damage and healing. Homing Rounds widen the burst and the jaws.
