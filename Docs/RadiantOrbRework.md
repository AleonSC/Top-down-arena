# Radiant Orb rework

**Status: built. The owner picked `keep` (Keep It Up, Fire) and `nova` (Supernova, Alt)** on the [pick page](https://claude.ai/artifact/NB51ZhWAdRn9wqUNn4ed78). Rules: `Core/RadiantOrb.cs`, `Core/Supernova.cs`; look: `Game/Views/Models/OrbMoves.cs`; clips of the real thing: `Tools/Preview/orbclip.sh`. The others stay mockups: `Tools/Preview/orbmock.sh` (`ShotOrbMock.cs`).

## Before

- Fire: hold the orb on your cursor: 8 damage and 4 healing, 5 times a second, to whatever a 20 px ball touches (40 DPS). One pose, nothing builds up, nothing lands.
- Alt, Flare (6 s): 30 damage, 0.6 s stun and 20 healing within 120 px; the orb is gone for 1 s.

## Fire (one)

| Look | What | Numbers |
|---|---|---|
| `keep` Keep It Up | three presses: serve it with a palm, backhand it as it comes back, leap and spike it. It bounces between enemies, healing allies it passes | 14, 20, then 40 in 110 px over 1.7 s: about 44 DPS on one; heals 12 a pass, 20 in the spike |
| `noon` High Noon | hold: it hangs over your cursor and shines a circle of light down, growing twice; let go and it drops | 30, 40, 50 a second in 46, 62, 80 px, 40 in 120 px as it drops: about 44 DPS; heals 20 a second |
| `stars` Constellation | five presses leave five stars; threads of light join them, the fifth closes the shape and a clap sets it off | 12 a star, 20 inside the shape, 45 as it goes off: about 40 DPS; heals 30 inside |

## Alt (any; in place of Flare)

| Look | What | Numbers |
|---|---|---|
| `nova` Supernova | squeeze it: it drags everyone in, shrinks to a point and goes off | 70 in 130 px, heals 25, 8 s |
| `step` Sunstep | throw it and become light: you land where it is, and leave healing light where you stood | 45 in 95 px, up to 300 px, heals 10 a second for 3 s, 7 s |
| `lasso` Lasso | whirl it out into a hoop, drop it over a crowd, pull it shut, yank them to you, healing allies near you | 40, heals 15, held 0.8 s, hauled 90 px, 7 s |
| `split` Split Light | hang it in front of you and push a beam through it: seven colours come out | 60 over 1 s, 60 degrees, 330 px, heals 30, 7 s |
| `rise` Sunrise | lift the sun up behind you and send its light over the floor | 50 and thrown up, 240 px wide, 450 px far, heals 35, 10 s |

Heavies and bosses take the damage but aren't moved.
