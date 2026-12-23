# Detailed 3D models (design)

Status: **steps 1 and 2 built (Dec 23)**: the kit, seven sample enemies, the Neon finish (the owner's pick: "use neon for all,
fix the speed first") and the speed. Next: step 3, the rest of the enemies. The 3D view only: Top-down and first person
stay as they are.

## Goal

The 3D view's models more detailed and refined, and every enemy a real figure instead of its top-down drawing raised.

## The kit (`Game/Views/Models/Sculpt.cs`)

- Round, jointed and draped solids lit corner by corner, drawn with the older boxes and cylinders (Solids.cs).
- Finish (`msFinish`): 0 Facet, 1 Smooth, 2 Neon (Smooth with a lit edge in the enemy's own colour). **Neon is the owner's pick (Dec 23).**
- Figures walk, wind up and strike from the same state as the top-down look; a weapon reaches exactly as far as its hit.
- Curves get fewer sides and specks are left out the smaller a figure is on screen.
- The edge is a thin ribbon out from each solid's outline, under the whole figure.
- Speed: a figure is built, then drawn again from its kept triangles for 2 to 4 frames the smaller it is (`MsAgain`; a new
  phase, a hit flash or a turn builds it at once; a crowd builds at most `MsBuildMost` a frame), and a small one drops the
  triangles nearer ones cover (`MsHidden`). In the mono preview (`DRAWPERF`) Neon went from about +13 to +23 ms over the raised
  drawings with 24 enemies to about +3 ms, and +9 ms with 64 (measured while another job ran).

## Steps

1. The kit and one sample a body type: Grunt (trooper), Brute (hulk), Acolyte (robe), Fencer (duelist), Hornet (insect),
   Quarryman (worker), Shambler (zombie). **Built.**
2. The owner's pick of finish: Neon; the speed. **Built.**
3. The rest of the enemies, a faction at a time: basic, zombies, the Hive Queen's, the Reapers' cult, the Colossus's quarry,
   the Duelist's court, the Devourer's larder, the Storm Herald's, the Singularity's, the Eclipse's, the Warden's (its
   officers and prisoners rebuilt with the kit).
4. The bosses, posed for every move.
5. Players, minions, turrets and props refined with the same kit.

Preview: `SCULPT=<-1 off, 0-2 finish> MODELCLEAN=1 VIEW=3d NINJA=0 MODELSHEET=enemies:Grunt,Brute MODELTURN=0.5 ZOOM=6 CAMAT=640,360
Tools/Preview/shot.sh x hud -50 9 1`.
