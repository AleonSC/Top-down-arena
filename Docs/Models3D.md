# Detailed 3D models (design)

Status: **step 1 built (Dec 23), waiting for the owner's pick**: the kit and seven sample enemies in three finishes.
Not merged yet. The 3D view only: Top-down and first person stay as they are.

## Goal

The 3D view's models more detailed and refined, and every enemy a real figure instead of its top-down drawing raised.

## The kit (`Game/Views/Models/Sculpt.cs`)

- Round, jointed and draped solids lit corner by corner, drawn with the older boxes and cylinders (Solids.cs).
- Finish (`msFinish`): 0 Facet, 1 Smooth, 2 Neon (Smooth with a lit edge in the enemy's own colour). Owner's pick: open.
- Figures walk, wind up and strike from the same state as the top-down look; a weapon reaches exactly as far as its hit.
- Curves get fewer sides and specks are left out the smaller a figure is on screen.
- Cost in the mono preview (`DRAWPERF`, 24 enemies, noisy): about +7 to +10 ms a frame in Smooth and +13 to +23 ms in Neon
  over the raised drawings. Too much for a full wave: bring it down before step 3 (keep each figure's shape between frames,
  a thinner edge pass).

## Steps

1. The kit and one sample a body type: Grunt (trooper), Brute (hulk), Acolyte (robe), Fencer (duelist), Hornet (insect),
   Quarryman (worker), Shambler (zombie). **Built.**
2. The owner's pick of finish and notes on the samples.
3. The rest of the enemies, a faction at a time: basic, zombies, the Hive Queen's, the Reapers' cult, the Colossus's quarry,
   the Duelist's court, the Devourer's larder, the Storm Herald's, the Singularity's, the Eclipse's, the Warden's (its
   officers and prisoners rebuilt with the kit).
4. The bosses, posed for every move.
5. Players, minions, turrets and props refined with the same kit.

Preview: `SCULPT=<-1 off, 0-2 finish> MODELCLEAN=1 VIEW=3d NINJA=0 MODELSHEET=enemies:Grunt,Brute MODELTURN=0.5 ZOOM=6 CAMAT=640,360
Tools/Preview/shot.sh x hud -50 9 1`.
