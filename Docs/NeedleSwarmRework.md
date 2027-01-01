# Needle Swarm rework

**Status: built** (protocol 674): the owner picked `flock` Murmuration (Fire) and `maiden` Iron Maiden (Alt) on the [pick page](https://claude.ai/artifact/EEvthzCckbDnWuY6tTnXKf). How they work in the game: `Docs/NeedleSwarm.md`; clips: `Tools/Preview/swarmclip.sh`. The other looks stay as mockups: `Tools/Preview/swarmmock.sh` (`ShotSwarmMock.cs`).

The owner asked (Jan 1): "can you mockup reworks of the weapon: needle storm, i want an alt attack". Read as the DPS Hemomancer's **Needle Swarm**. The Alt is the main wish; the Fires are offered beside it, and today's Fire can stay.

## Before the rework

- The swarm: 160 blood needles circle you and block bullets. Spent ones are siphoned back, 32 a second at 0.14% of max health each (`Docs/NeedleSwarm.md`).
- Fire (held): tendrils reach 260 px and wrap enemies, up to 30 needles in each at 4 damage a second, 50% slower, a bleed stack every half second.
- Alt: a fan of 24 needles, 14 each, every 2.5 s. One flick, and the other 136 needles don't take part.

In every look below the whole swarm does the move, one shape pouring into the next, and it's siphoned back after. The numbers are first guesses.

## Fire (one)

| Look | What | Numbers |
|---|---|---|
| `wings` Crimson Wings | the swarm folds into two wings: the right one swipes, the left one swipes, then you leap and clap both, throwing a storm of feathers | 45, 45 in 150 px, then 80 and a 300 px fan; 1.7 s a chain |
| `screw` Bloodscrew | held: the swarm spins up into a drill that bores a lane and drags in what's beside it; let go and it launches and bursts | 25 every 0.2 s in a 230 px lane, then 60 and thrown up |
| `flock` Murmuration | held: the swarm flies as one flock after your cursor and cuts everything on each pass | 30 a pass, up to 420 px away |

## Alt (one; in place of the fan)

| Look | What | Numbers |
|---|---|---|
| `storm` Needle Storm | the swarm wheels up over your cursor, falls in three waves and stands in the floor; then it's ripped back to you through them, pulling them along | 3 × 35 in 92 px, 50% slower, then 70 and a 90 px pull; 8 s |
| `lance` Great Needle | every needle fuses into one giant needle, hurled on a thread of blood; it strings up whoever is in its way, then bursts inside them | 70 through a line of 480 px, held, then 90 in 98 px; 8 s |
| `maiden` Iron Maiden | a cage of needles shuts round a crowd, every point inward; you close your hands and they go through, then back through | 80, held, 80 in 104 px; 10 s |
| `maw` Red Maw | a pool of blood opens under them and jaws of needles bite twice, worry them, and spit them out | 60, 60, 5 × 10, thrown up, in 80 px; 9 s |
| `lotus` Crimson Lotus | the swarm closes round you as a bud, blooms in three rings of petals, then scatters every way | nothing gets in while it's shut; 3 × 40, then 50, in 150 px round you; 10 s |

Heavies and bosses take the damage but aren't moved or held.

The mockups fly 200 needles, not 160, so the big shapes read; the game would draw them through the kit (`Docs/ViewGpu.md`).
