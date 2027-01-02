# Crimson Harvest: new looks

**Status: built: Bloodburst** (the owner's pick, January 2, 2027; no protocol change). The Blood Rose stays a mockup.

Look `Game/CrimsonHarvestBurst.cs` (3D view only; the other views: `CrimsonHarvestLook.cs`), rules `Core/Abilities/Hemomancer/CrimsonHarvest.cs` (unchanged), suite `harvest`, clip `Tools/Preview/harvestclip.sh 2 play play-close`.

Polished since the mockup: the ball's currents run smooth, its streams and arches are one solid with it; the wave breaks up into tongues at the edge instead of ending as a ring; one clean crown inside it; blood
bursts out of everyone hit, and the screen kicks for whoever is near. An artery goes on to its end if its enemy dies. If you go down, the ball falls out of the air. A crowd gets plainer arteries (over 12, over 24), and so do reduced effects.

The DPS Hemomancer's ultimate keeps how it works, its numbers and its times in both: 20 damage torn out of everyone over 2.2 s, a ball that grows with the
blood, a 5 s hold (8 s mastered) with the amber clock round you, a throw with the aim ring and amber rings on whoever it reaches, and the same blast.
Only the 3D view changes.

What was wrong with the old look: the blood comes as dotted lines and small beads, the ball is a pink solid that never changes, and the blast is three thin rings and a stain of overlapping flat circles.

| Option | The rip | The ball | The throw | The blast |
|---|---|---|---|---|
| `burst` Bloodburst | thick wet arteries torn out of everyone, lumps of blood running up them, dripping | a heaving, glossy ball of liquid: currents, arches thrown off it, a heartbeat, strings falling into a pool under you | it stretches and streams out behind | a huge crown, a column standing up, and a wave that rolls out to the edge; a splattered pool that dries up |
| `rose` Blood Rose | thorned vines shoot out and bite; a flower opens on each victim and its petals stream up the vine | a bud that gains a petal at a time until it's a full rose on thorned stems out of your hands; it opens as the time runs out | it shuts, spins and sheds petals | thorned roots, then a rose as wide as the blast opens and wilts; petals drift down on a rose-shaped stain |

See them: `Tools/Preview/harvestmock.sh 2 burst rose burst-close rose-close` (`ShotHarvestMock.cs`, drawn in the real ult as `ShotHarvest.cs` plays it).

Pick page: <https://claude.ai/artifact/F6MEETmTStCUnDzjzUxqKN>
