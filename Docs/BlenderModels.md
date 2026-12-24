# The bosses in Blender (trial)

Status: **trial built (Dec 24)**: the Warden, in the 3D view. On by default; F1, World, "Blender Warden (3D view)" switches back to
the figure built in code. Waiting for the owner's pick. Top-down is unchanged.
**The other bosses are modelled and posed too (Dec 24)**, the owner's ask: each stands in for the figure built in code (F1, World,
"Blender bosses (3D view)", on by default).

| Boss | Posed | Its poses |
|---|---|---|
| Warden | yes | `WardenBlender.cs` |
| Colossus | yes | `ColossusBlender.cs` |
| Duelist (and his decoys) | yes | `DuelistBlender.cs` |
| Lich (and the Wraith) | yes | `LichBlender.cs` |
| Twin Reapers, Dual Reaper | yes | `ReaperBlender.cs` |
| Storm Herald | yes | `HeraldBlender.cs` |
| Hive Queen | yes | `QueenBlender.cs` |
| Devourer | yes | `DevourerBlender.cs` |
| Singularity, Eclipse | yes | `OmenBlender.cs` |

**The Hive Queen's faction is modelled and posed (Dec 24, the owner's ask)**: all eight bees, on by default; F1, World, "Blender Hive bees (3D view)"
switches back to the insects built in code. Her own Drones, Bombers and Eggs are too (the same day, the same switch: `QueenKinBlender.cs`), and
the Hive Drones and Bomber Escort that fly for you; the Queen herself is with the bosses above (`QueenBlender.cs`).

**The Twin Reapers' faction, the Dusk and Dawn cult, is modelled and posed too (Dec 24, the owner's ask)**: all eight, on by default; F1, World, "Blender cult
(3D view)" switches back to the figures built in code (`CultBlender.cs`).

**The Singularity's faction, the Infall, is modelled and posed (Dec 24, the owner's ask)**: all eight enemies, the Graviton's Small Well and the
Collapsar's Implosion, on by default; F1, World, "Blender Infall (3D view)" switches back to the figures built in code.

**The Duelist's faction, the Masked Court, is modelled and posed (Dec 24, the owner's ask)**: all eight, on by default; F1, World, "Blender Masked Court
(3D view)" switches back to the figures built in code (`CourtBlender.cs`). The Mummer's copies are his own model, so nothing gives them away.

**The Lich's faction, the zombies, is modelled and posed too (Dec 24, the owner's ask)**: Zombie Infection's seven and his Grave Caller, on by default; F1, World,
"Blender zombies (3D view)" switches back to the figures built in code (`ZombieBlender.cs`). His own summons (Phylactery, skeletons, graves) are still built in code.

The Thug came the same day from another session by another road (Docs/Models3D.md, "Made in Blender"): a .blend with a skeleton and clips.
The Warden is a script whose parts his pose code places, so his hands keep the exact reach of his attacks. One road for both is an open question.

## Why

The sculpted figures (Docs/Models3D.md) are built from blobs, limbs and boxes in C#. Blender gives cloth laid on a body, bevels, creases,
real hands and faces, and soft shadows baked into the folds, which code solids can't.

## How it works

1. `Tools/Blender/<model>.py` builds the model with `warden_kit.py` (Blender's Python package: no window, no `.blend` file; the script is the source).
2. `Tools/Blender/build.sh warden` (about 10 s; the first run installs Blender) writes `Assets/Resources/Models/Warden.bytes`.
3. `BlenderModel.cs` loads it, places its groups by pose, and lights, sorts and edges it with the Sculpt kit: same light, neon edge,
   hit flash and tints as every other figure.
4. `BossBlender.cs` has the joints a pose turns its groups about (`BmBone.Turn`: a group modelled in its place, turned at a joint; `BmBone.Along`: a
   limb's piece in its own frame, x along the bone, `Part.into` in Python; `BmLimb`: both pieces and the joint between them; `BmSleeve`: a sleeve in one piece that bends by its weight; `BmFist`: a hand round a rod; `BmEase`: gestures flowing into each other; `BmCloth`: a cape or skirt, looser the further down its weight says). `shapes.py` holds what their scripts share: cut stone, torn cloaks, hoods, bones, flames, lightning.
5. `WardenBlender.cs` has his poses: the same hands and reach as before, plus a lean and turn from the waist, elbows in one piece, a coat that streams.
6. `hive.py` builds the eight bees (`build.sh hive [Worker ...]`: 6 s) from shared parts (abdomen plates, fur, veined wings, legs) and the Queen's own (`HiveDrone`, `HiveDroneGold` for yours, `HiveBomber`, `HiveEgg`); `HiveBlender.cs` and `QueenKinBlender.cs` pose them.

| Bee | Dressed as | What it shows |
|---|---|---|
| Worker | a tool strap, a jar of honey, pollen on its legs | - |
| Soldier | orange plate, a crested helm, sabre jaws | jaws snap near you; charging, its visor drops and its shoulder plates close ahead |
| Comb Shield | a cap of poured wax, a shield of seven honey cells | cells crack and fall off by its health; draws back, then thrusts; arms flail once it's gone |
| Honey Lobber | goggles, a bandolier, a glass pot of honey for a belly, six walking legs | swings the pot up over its back, swelling and lit, and flings it |
| Stinger | black and lime, two venom tanks, a barbed lance | tail tucks, the lance glows and crackles |
| Needler | ivory, a brass scope, a rifle's needle | its rounds left stand on its back and slide up again as it reloads; the needle kicks |
| Bumble | a coat of fur, a scar, a broken feeler, fists bound in wax | swings its fists as it comes, pounds when it's on you |
| Hornet | red and black, a gold crest, a joust lance with a pennon | draws the lance back, glinting, then goes in flat |
| Hive Drone (hers) | the Queen's guard in royal-jelly green: a coronet, a stiff gilt collar, eyes that meet over its brow, a lamp in its tail | the lamp pulses while the swarm shields her, its shot gathers at its lips; yours is gold, and goes dark and reels when it's knocked silly |
| Hive Bomber | a flying bomb with its pilot: a red flight cap, goggles, a scarf, an iron bomb in hazard stripes with fins and a lit fuse | it banks as it swoops round, goes red hot in its dive, its fuse beating faster |
| Hive Egg | a clear waxen shell in gold bands, crowned, on a cup of honey cells, its grub curled up inside | it tumbles in from her and settles, cracks as you shoot it and as its time runs out, then shakes till its crown works loose |

7. `cult.py` builds the cult's eight (`build.sh cult [Wisp ...]`: 5 s) in Dusk's rose, with both signs, a crescent and a sun; `BmModel.Dawn` dyes a copy blue
   for those sworn to Dawn: every colour with more red than blue and more blue than green turns, so nothing else on them may be such a colour.

| Cultist | Dressed as | What it shows |
|---|---|---|
| Wisp | a flame three colours deep round a weeping child's mask | licks back from where it goes, shedding embers |
| Acolyte | a robe, a torn mantle, a rope belt, a sickle | walks with the sickle upright; raised, the blade flies out on a haft of light to its cone's rim, cuts and comes home |
| Bound Wraith | iron collar and cuffs, a padlock with its sign, a ring of chain | reaches for you; channelling, hands to the sky, the chain whirling |
| Scythe Wraith | ribs and a skull in its cowl, horned shoulders, a war scythe | marking you, the scythe goes back over its shoulder and shakes; reaping, it swings right round |
| Lamplighter | gold hems, candles melted onto its shoulders, a lantern on a crook, a taper | the lantern swings as it walks, is thrust out and flares as it winds up |
| Mourner | a porcelain face with lit tears, a lace veil, a gilt halo of thorns, a Dusk and a Dawn ribbon | hands clasped at rest; weeping, face in hands, the ribbons fly out |
| Gravedigger | a wide hat with a crow's feather, a caped coat caked with earth, a coffin chained to its back, a spade, a lantern | hunches, breathes harder and its eyes and lantern go red as its health falls |
| Shade | a torn cowl of night, long claws, smoke off its back | fades by going dark, never see-through; about to blink it crouches, claws up |

8. `infall.py` builds the Singularity's faction (`build.sh infall [Debris ...]`: 18 s for all) in the boss's void metal, thin gold and heat from white to violet, cyan steel for the
   Pulsar, the Lens and the White Dwarf; `InfallBlender.cs` poses it. One black hole (`SmallWell`, `BmHole`) serves the well, both hands that hold one and the Implosion.

| Enemy | Made as | What it shows |
|---|---|---|
| Debris | three broken boulders with crystals, fire where they split | tumbles, its fire flickering |
| Void Acolyte | a ragged robe hemmed in pink, a black sun for a clasp, long pale hands | the hole swells between its hands as it winds up |
| Pulsar | a banded star in two steel hoops, a lamp at each pole | lamps go red and its field stands out before the beams |
| Graviton | squat void plate, coiled forearms, a reactor and two pylons on its back | lifts the well on its open hand, the reactor racing |
| Orbiter | an eye in a horned iron shell, three ringed little worlds | blinks; wide open and white as it slings one |
| Collapsar | a banded star in slabs of cracked crust, loops of fire, two streams falling back | shrinks and burns dark as it's hurt, the crust coming away |
| Lens | a steel-blue pilgrim with a loupe, a clawed ring of glass carried by a bar | a glint slides over the glass; its body shows through |
| White Dwarf | a cut diamond with six long points in a fine ring | swells white before its pulse, its points growing |

9. `court.py` builds the Masked Court (`build.sh court [Fencer ...]`: 12 s for all) from one wardrobe: navy coats, white hose, porcelain masks with long noses, each with its own trim.
   Blades are as long as in the figures built in code (their reach shows). `CourtBlender.cs` poses it: one stance for each thing a courtier does, eased from one to the next.

| Courtier | Dressed as | What it shows |
|---|---|---|
| Fencer | silver plastron, a wide hat pinned up under a white plume, a half cape, a foil | en garde, the free hand up behind; draws back, then lunges full length, cape flying |
| Blade Dancer | crimson scarf hung with coins, crimson cape, slashed sleeves, a sabre | an arm out like a dancer's; the sabre goes wide of her before a dash |
| Parrier | studded brigandine, gilt gorget, waxed moustache, a sun buckler, a main-gauche | behind the buckler, drawn in and trembling before the bash, sunk low after; the buckler cracks three times, then is gone |
| Second | tricorne, powdered wig, the longest nose, a bandolier of daggers | a fan of three daggers goes back over the shoulder, the other hand pointing the way |
| Marshal | bicorne with white plumes, gold cape, sash, star, epaulettes, a baton | a hand behind his back; the baton goes up to draw his circle |
| Gallant | steel cuirass, steel-blue cape, three plumes, epaulettes, a longsword | salutes blade up before a duel; staggered, he reels and flushes crimson |
| Harlequin | crimson and midnight lozenges, a ruff, a black mask with a gold grin, a belled cap, two falchions | arms wide and hopping; crouches, then both blades ahead |
| Mummer | violet hood, mantle and cape, a mask with a tear, two more at his belt | creeps, a hand before him; lunges like the Fencer |

10. `zombies.py` builds the Lich's faction (`build.sh zombies [Shambler ...]`: 25 s for all). Flesh, hair and cloth are sculpted as distance fields (`clay`, on
   `WardenLineup/clay.py`), meshed once and thinned by Blender to so many triangles a fineness; teeth, nails, ribs and buckles are built with the kit. Colours shade
   into each other over one material (`Mat(tone=...)`: rot, stains, acid burns), and `soft` keeps thinned flesh smooth while its edges stay sharp.

| Enemy | Made as | What it shows |
|---|---|---|
| Shambler | a big dead man in a torn shirt and jeans, one boot left, an arm eaten to the bone, spore caps on its back | drags a foot, arms out ahead; called from a grave, its eyes and spores go cyan |
| Runner | starved, ribs and backbone out, a ragged hood with a tail, bandaged arms and shins | sprints bent double, arms and tail streaming behind it |
| Spitter | a hunched brute, fins down its back, a jaw split in two over a sac of acid, holes burnt in its vest | the sac swells, its head rears, the jaw spreads and a glob gathers |
| Crawler | half a body, its back laid open to the spine, thorned roots where its legs were | hauls along on its hands, roots writhing; rears up to hold you |
| Bloater | a belly sewn shut, lit boils, a burst shirt on one button, its tongue out | belly and boils swell and sink |
| Shrieker | a gown she was buried in, black hair to the waist, a dead wreath, black tears | adrift, hands limp; screaming, arms fly out, jaw down to its chest, a light in its throat |
| Mender | a dead nurse: cap and apron with lit crosses, a stitched cheek, a satchel of vials | healing, both hands lift with a lit cross over each |
| Grave Caller | a deep cowl and torn robe, a mossy grave cross chained to its back, a collar of finger bones, a soul lantern | calling, both hands thrown up, a soul burning over each |

## Rules for a model

- Frame as in `Sculpt.cs`: x ahead, z up, about 50 tall. Groups are what the game moves by itself (body, head, arm, fist, baton...).
- Three finenesses (`Q.k`): 240 px and up, 80 px and up, smaller. The Warden standing: 16,000 / 9,600 / 5,900 triangles, half of them shown.
- No depth buffer: faces are sorted by their middles. Long faces are cut (`longest`), things lying on others get a `bias`, and trim takes
  no part in the outline (`on(...)`: `ink=False`).
- A posed model gives `build` what shades a group as it stands (`near`, or a second Part in its frame; a third gives its weight), what always lies against it (`against`:
  the faces between are left out) and which groups turn any way (`free`: only faces shut in on every side are left out).
- `bmTint` darkens a boss's colours and `bmHot` reheats its own lights (the Colossus's lava), so a phase needs no second model.
- `tone(places, rgb)` gives a material's colour corner by corner; `soft` is the crease angle between its own faces (instead of the model's 38°).
- `alpha` makes a material see-through (glows, the Queen's belly, the Singularity's disc): such faces shade and hide nothing.
- The Singularity and the Eclipse are modelled as you see them (x toward you, z up the screen) and always face the camera.
- A crowd is drawn at the smallest fineness: about 700 triangles a bee, only its outside edged (`far()` in `hive.py`).
- `save` prints `INSIDE OUT` for a closed shape whose faces look inward.

## Cost

Drawing the Warden with `DRAWPERF=80 VIEW=3d` in the cloud container (Mono; compare only with each other), over the same scene without him:

| Zoom | Built in code | Blender |
|---|---|---|
| 1.3 | 1.8 ms | 3.8 ms |
| 2 | 3.1 ms | 4.5 ms |
| 3 | 5.5 ms | 8.6 ms |

Fine for one boss at a time; a crowd of enemies would need a much lighter third fineness.

The other bosses at zoom 1.6, the whole scene, measured the same way (8.4 ms without a boss):

| Boss | Built in code | Blender |
|---|---|---|
| Hive Queen (posed) | 19.7 ms | 18.9 ms |
| Reaper of Dusk (posed) | 11.3 ms | 16.4 ms |
| Dual Reaper (posed) | 12.3 ms | 20.1 ms |
| Singularity (posed) | 9.3 ms | 13.2 ms |
| Colossus (posed) | 12.2 ms | 17.5 ms |
| Duelist (posed) | 10.7 ms | 12.9 ms |
| Lich (posed) | 12.7 ms | 16.3 ms |
| Storm Herald (posed) | 14.3 ms | 15.5 ms |
| Devourer (posed) | 16.1 ms | 22.3 ms |
| Eclipse (posed) | 13.4 ms | 16.0 ms |

The Dual Reaper is Dusk's and Dawn's own models back to back, each drawn a fineness down; its file holds only what joins them.

Twenty-four Hive bees walking (ten Workers, four Soldiers, one or two of each other), the whole scene (4.7 ms without them):

| Zoom | Built in code | Blender |
|---|---|---|
| 1.3 | 12.4 ms | 16.6 ms |
| 3 | 19.2 ms | 23.0 ms |

The Queen's own, twelve Drones, four Bombers and four Eggs at zoom 1.3: 10.4 ms built in code, 14.0 ms in Blender (6.0 ms without them).

Twenty-four cultists walking (eight Wisps, four Acolytes, two of each other), the whole scene (315,000 triangles a frame against 218,000):

| Zoom | Built in code | Blender |
|---|---|---|
| 1.3 | 11.8 ms | 15.7 ms |
| 3 | 13.2 ms | 19.4 ms |

Twenty-four of the Infall walking (ten Debris, three Void Acolytes, one White Dwarf, two of each other), the whole scene (5.4 ms without them):

| Zoom | Built in code | Blender |
|---|---|---|
| 1.3 | 11.5 ms | 13.1 ms |
| 3 | 15.3 ms | 17.1 ms |

Twenty-four of the Masked Court walking (ten Fencers, two of each other), the whole scene (503,000 triangles a frame against 354,000):

| Zoom | Built in code | Blender |
|---|---|---|
| 1.3 | 10.7 ms | 17.9 ms |
| 3 | 11.7 ms | 17.6 ms |

Twenty-four zombies walking (eight Shamblers, four Runners, two of each other), the whole scene, drawn by the processor (the middle of four or five runs, which
spread by a third; where the graphics card poses and lights them, Docs/ViewGpu.md, their size hardly counts):

| Zoom | Built in code | Blender |
|---|---|---|
| 1.3 | 13 ms | 19 ms |
| 3 | 16 ms | 24 ms |

## Previews

`VIEW=3d NINJA=0 MODELCLEAN=1 MODELSHEET=enemies:Warden MODELTURN=0.5 ZOOM=4 CAMAT=600,300 Tools/Preview/shot.sh x hud 1 -50 1`; add
`WARDENOLD=1` for the figure built in code. The bees: `MODELSHEET=enemies:Worker,Soldier~p1,Hornet~p1~wind0.7,HoneyLobber~lob0.8` (each with its state:
`MODELPOSE` in `ShotModels.cs`), `HIVEOLD=1` for the ones built in code. The Queen's own: `enemies:HiveDrone,HiveDrone~guard,HiveBomber~p2,HiveEgg~h0.4` (HiveDrone: a Shard with her in
the room; `~guard`: shielding her), `minions:HiveDrone,HiveDrone~dazed,HiveBomber`, and her eggs in the air with `FLANKERS=1 QUEENHOLD=lay,0.35`.
The cult: `enemies:Wisp,Acolyte~p1~s0.4,ScytheWraith~p2,Mourner~p1,Lamplighter~wind0.9,Gravedigger~h0.2`, `CULTOLD=1` for the ones built in code.
The Infall: `MODELSHEET=enemies:VoidAcolyte~wind,Pulsar~p2,Collapsar~h0.4,WhiteDwarf~p1`, `INFALLOLD=1` for the ones built in code.
The Masked Court: `enemies:Fencer~p1,Mummer~p2,Second~wind,Parrier~p17,BladeDancer~Dash=Dancer~DashWarn=0.3,Gallant~SaluteT=0.4` (`p` a Parrier's: its state times 8, and its
cracks), `COURTOLD=1` for the ones built in code.
The zombies: `enemies:Shambler~p8,Runner~walk,Spitter~p4,Crawler~p2,Shrieker~p4,Mender~p4,GraveCaller~p4`, `ZOMBIEOLD=1` for the ones built in code.
`MODELFINE=<0-2>` holds any of them at one fineness. As the graphics card draws them: `GPU=1` before `shot.sh`, then `SS=4 BIG=1 python3 Tools/Preview/gpu.py x -o`.
