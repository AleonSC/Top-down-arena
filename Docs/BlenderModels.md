# The models made in Blender

Status: **in use (since Dec 24): this is how the game's 3D models are made.** It began as a trial of the Warden. All on by default in the 3D view; the switches
on F1, World ("Blender Warden (3D view)" for him) go back to the old figures built in code, kept as a fallback. Top-down is unchanged.
**The other bosses are modelled and posed too (Dec 24)**, the owner's ask: each stands in for the figure built in code (F1, World,
"Blender bosses (3D view)", on by default).

| Boss | Posed | Its poses |
|---|---|---|
| Warden | yes | `WardenBlender.cs`, his moves animated (`WardenMoves.cs`) |
| Colossus | yes | `ColossusBlender.cs`, its moves animated (`ColMoves.cs`) |
| Duelist (and his decoys) | yes | `DuelistBlender.cs`, his moves animated (`DuelMoves.cs`) |
| Lich (and the Wraith) | yes | `LichBlender.cs`, his moves animated (`LichMoves.cs`) |
| Twin Reapers, Dual Reaper | yes | `ReaperBlender.cs`, their moves animated (`ReaperMoves.cs`) |
| Storm Herald | yes | `HeraldBlender.cs`, his moves animated (`HeraldMoves.cs`) |
| Hive Queen | yes | `QueenBlender.cs`, her moves animated (`QueenMoves.cs`) |
| Devourer | yes | `DevourerBlender.cs`, its moves animated (`DevourMoves.cs`) |
| Singularity | yes | `OmenBlender.cs`, its moves animated (`SingMoves.cs`) |
| Eclipse | yes | `OmenBlender.cs`, its moves animated (`EclipseMoves.cs`) |

**The Hive Queen's faction is modelled and posed (Dec 24, the owner's ask)**: all eight bees, on by default; F1, World, "Blender Hive bees (3D view)"
switches back to the insects built in code. Her own Drones, Bombers and Eggs are too (the same day, the same switch: `QueenKinBlender.cs`), and
the Hive Drones and Bomber Escort that fly for you; the Queen herself is with the bosses above (`QueenBlender.cs`).

**The Twin Reapers' faction, the Dusk and Dawn cult, is modelled and posed too (Dec 24, the owner's ask)**: all eight, on by default; F1, World, "Blender cult
(3D view)" switches back to the figures built in code (`CultBlender.cs`).

**The Eclipse's faction, the Penumbral Court, is modelled and posed (Dec 24, the owner's ask)**: all eight, on by default; F1, World, "Blender Penumbral
Court (3D view)" switches back to the figures built in code (`PenumbralBlender.cs`).

**The Singularity's faction, the Infall, is modelled and posed (Dec 24, the owner's ask)**: all eight enemies, the Graviton's Small Well and the
Collapsar's Implosion, on by default; F1, World, "Blender Infall (3D view)" switches back to the figures built in code.

**The Duelist's faction, the Masked Court, is modelled and posed (Dec 24, the owner's ask)**: all eight, on by default; F1, World, "Blender Masked Court
(3D view)" switches back to the figures built in code (`CourtBlender.cs`). The Mummer's copies are his own model, so nothing gives them away.

**The Colossus's faction, the Quarry, is modelled and posed (Dec 24, the owner's ask)**: all eight enemies, the Rock Hurler's boulder in the air and the
pile it leaves, and the slab a Slab Bearer drops, on by default; F1, World, "Blender Quarry (3D view)" switches back to the ones built in code.

**The Devourer's faction, the Larder, is modelled and posed (Dec 24, the owner's ask)**: all eight enemies and the Morsel the Carcass Bearer drops, on by
default; F1, World, "Blender Larder (3D view)" switches back to the figures built in code.

**The Storm Herald's faction, the Squall, is modelled and posed (Dec 24, the owner's ask)**: all eight enemies, on by default; F1, World,
"Blender Squall (3D view)" switches back to the figures built in code (`SquallBlender.cs`).

**The basic faction is modelled and posed too (Dec 28, the owner's ask: all eight, in the style of the Sniper's design they picked)**: one recon squad
in the same plate and helmet, each in its own colour, on by default, in a run and (the Grunt) as the lobby preview's dummies; F1, World, "Blender basic enemies
(3D view)" switches back to the figures built in code (`BasicBlender.cs`). They share the Sniper's kit in `basic.py` (`recon_helm`, `plates`, `collar`,
`cell`, `hip_plates`, `legs`, `hands_`), which `dyed` paints in each one's colours.

**The Lich's faction, the zombies, is modelled and posed too (Dec 24, the owner's ask)**: Zombie Infection's seven and his Grave Caller, on by default; F1, World,
"Blender zombies (3D view)" switches back to the figures built in code (`ZombieBlender.cs`). His own summons (Phylactery, skeletons, graves) are still built in code.

**The players and their weapons are modelled and posed (Dec 24, the owner's ask)**: eight classes, each in its three roles' build and gear, and every
solid weapon they hold; on by default; F1, World, "Blender players and weapons (3D view)" switches back to the figures built in code. See "The heroes" and
"The weapons".

**What abilities, ultimates, weapons and cards call in is modelled and posed (Dec 26, the owner's ask)**: beasts, golems, machines, the Knight's works, spirits and the dead, robots, orbs; on by
default; F1, World, "Blender abilities (3D view)" switches back to the ones built in code. All 174 abilities and the weapons' and cards' summons, and which has which model: `Docs/AbilityModels.md`.

The Thug came the same day from another session by another road (Docs/Models3D.md, "Made in Blender"): a .blend with a skeleton and clips.
The Warden is a script whose parts his pose code places, so his hands keep the exact reach of his attacks. One road for both is an open question.

## Why

The sculpted figures (Docs/Models3D.md) are built from blobs, limbs and boxes in C#. Blender gives cloth laid on a body, bevels, creases,
real hands and faces, and soft shadows baked into the folds, which code solids can't.

## How it works

1. `Tools/Blender/<model>.py` builds the model with `warden_kit.py` (Blender's Python package: no window; the script is the source, and a `.blend` is saved beside it to look at: "The .blend files").
2. `Tools/Blender/build.sh warden` (about 10 s; the first run installs Blender) writes `Assets/Resources/Models/Warden.bytes`.
3. `BlenderModel.cs` loads it, places its groups by pose, and lights, sorts and edges it with the Sculpt kit: same light, neon edge,
   hit flash and tints as every other figure.
4. `BossBlender.cs` has the joints a pose turns its groups about (`BmBone.Turn`: a group modelled in its place, turned at a joint; `BmBone.Along`: a
   limb's piece in its own frame, x along the bone, `Part.into` in Python; `BmLimb`: both pieces and the joint between them; `BmSleeve`: a sleeve in one piece that bends by its weight; `BmFist`: a hand round a rod; `BmEase`: gestures flowing into each other; `BmCloth`: a cape or skirt, looser the further down its weight says). `shapes.py` holds what their scripts share: cut stone, torn cloaks, hoods, bones, flames, lightning.
5. `WardenBlender.cs` puts his parts together: a lean and turn from the waist, elbows in one piece, a coat that streams. What he does is animated in Blender too ("The Warden's moves" below).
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

The Penumbral Court: `penumbral.py` builds it (`build.sh penumbral [Ember ...]`: 12 s for all) in umber, gold and ivory for the sun's, slate, silver and violet for the moon's.
`PenumbralBlender.cs` poses it with the sizes and reach of the figures built in code: the moon goes round where it hits, the lantern swells to its flash.

| Of the Court | Dressed as | What it shows |
|---|---|---|
| Ember | a small face with a sun on its brow, in a flame three colours deep | streams behind it as it runs, shedding sparks |
| Corona Priest | umber and gold, an ivory stole of suns, a halo of blades and short flames | a small sun cupped in its hands; calling, its arms go up and out, a sun in each, and the halo's rays draw out, white |
| Heliograph | brass goggles, a sun mirror held in both fists | a glint slides over the glass; it whitens as it aims, and burns |
| Moonward | plate the colour of the moon, a crescent-horned helm, a violet plume, tabard and cape | its cratered moon goes round it; it turns to the nearest player |
| Gnomon | a chipped stone dial on clawed feet, a caged sun on a crook behind | its hand goes round; planted, the sun swells and light runs in its cracks |
| Dusk Lobber | violet sewn with stars, a hood with a star at its tip | a ball of night in a broken ring over its palm: lifted overhead, thrown, then a new one gathers |
| Sickle | slate, silver hems, bound forearms, a stole of moons | the crescent upright beside it; winding up, it lifts and shines |
| Nova | a scowling gold star, thirteen spikes in worn sockets | the spikes wheel; lit, it swells, reddens and shakes, its mouth opening |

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

10. `quarry.py` builds the Colossus's faction (`build.sh quarry [Rubble ...]`: 20 s for all) in the boss's sandstone, magma and gold runes, the crew in canvas, leather and
    hi-vis orange; `QuarryBlender.cs` poses it. A boulder is split into plates with magma in the seams (`cracked`). Stone is flat-shaded, and `Q.sharp` keeps bevels to its sharp edges.

| Enemy | Made as | What it shows |
|---|---|---|
| Rubble | a boulder in split plates (three kinds), gold eyes under stone brows | rolls as it goes, its eyes staying on you |
| Quarryman | a broad bearded digger, hard hat with its lamp lit, hi-vis vest, tool belt | the pickaxe on its shoulder comes down across its front when you're close |
| Slab Bearer | the biggest digger, leather pauldrons, a carved slab in iron corners | braces and shoves; the slab cracks in three stages, then lies as cover |
| Driller | brass goggles, a compressor on its back, a hose to a striped drill | leans in as it winds up; the drill shakes, its bit turning white-hot |
| Stomper | a golem of cut blocks, slab shoulders with gold runes, spires on its back | the foot rises with its leg bent, its sole lit, and comes down with its ring |
| Rock Hurler | a hunched golem, one great arm ending in a cup, spare rocks on its back | the arm winds back and hurls; the boulder tumbles, bursts into a pile; it reaches back for the next |
| Geomancer | a robe and a mantle of slate, a gold-hemmed hood, a crystal staff | the staff goes up and shards rise round it as it charges |
| Cinder Priest | a robe of charred stone with fire between, coals round its hood | holds its molten core out, the crust coming off it as it swells |

11. `larder.py` builds the Devourer's faction (`build.sh larder [Gnawling ...]`: a minute for all): the brood in the boss's own raw pink, gums and teeth, eyeless;
    the butchers in coarse brown, each with a bone mask, a stained apron and a pointed hood; `LarderBlender.cs` poses it. A head's jaws are one skin whose corners
    carry how far they open, so a mouth stretches at its corners.

| Enemy | Made as | What it shows |
|---|---|---|
| Gnawling | a head on four clawed legs, warts, a long tongue, a stub of a tail | snaps as it runs; fed, it's bigger and redder |
| Gulper | a barrel of a head, tusks, rings of teeth down its throat, a slung belly | shut, its cheeks fill; breathing in, the jaws gape and the throat burns; full, the belly swells |
| Bile Spitter | a small head on a low body, a clear sac of bile held in its tendrils, a skull afloat in it | the sac swells before it throws, bubbles rising |
| Gutworm | a ringed body with spurs and a sting, earth on its rings | it bends along its path, reared up from the ground |
| Butcher | a stained apron, a string of sausages and two knives at its belt, a nicked cleaver | the cleaver goes back and up, then sweeps its half-circle, the body turning with it |
| Carcass Bearer | a broad porter behind a side of meat: ribs, a sawn spine, twine, a shank bone | a gash for each crack; the slab flashes and is thrust out, then hangs low; broken, bare hands |
| Hook Thrower | a chain across its chest, spare hooks at its belt | whirls its hook on six links; thrown, its hand is empty; it glows while it's open |
| Maw Priest | a dark red robe with a maw stood open in it, a ruff of great teeth, hands of bone | the maw chews; charging, it gapes and burns, the hands lifted |
| Morsel | a roast on its bone, scored and tied | bobs |

12. `squall.py` builds the Storm Herald's faction (`build.sh squall [DustDevil ...]`: 30 s for all) in his copper, porcelain and arc blue; the crews share a helmet, pauldrons, boots and
    gauntlets, `SquallBlender.cs` poses them (`BmCrew`). `fade` colours a body smoothly from one place to another (`Mat.ramp`): the clouds, the whirlwind, the Pylon's globe.

| Enemy | Made as | What it shows |
|---|---|---|
| Dust Devil | six whorls of wind round a dark throat, slanted eyes, dust at its foot, stones caught up in it | writhes as it spins, its foot leading as it chases |
| Squall Gunner | an oilskin coat under steel plate, a horn of a wind cannon with a turbine in it, a vane on the tank on its back | the vane points the way its shots will curve; the turbine races as it winds up |
| Stormcaller | a slate mantle scrolled like the edge of a cloud, a tall cowl with amber eyes, a crooked staff with a copper fork | lifts the staff; a small storm gathers over the fork and strikes it |
| Grounder | a diver's suit and a drum of wire behind a riveted copper shield with three lightning rods | a cell of the shield lights for every shot it drinks; nearly full, arcs leap from rod to rod |
| Pylon | a riveted housing on three piston legs, copper wound between porcelain, a globe of plasma in three claws | squats when planted; the globe flickers, then swells as the claws open and the windings burn |
| Lineman | a hard hat with a lamp, lit goggles, bright braces, two coils on its back, a long insulated prod | sparks leap the fork, an arc joins its coils as it winds up |
| Thunderhead | a heaped cloud, its brow drawn down over its eyes | lights up from within before its row, lightning veins on it, three bolts under it instead of one |
| Ball Lightning | a white heart turning in a thin shell, forked bolts crawling round it | the bolts jump about; it blinks white before it bursts |

13. `zombies.py` builds the Lich's faction (`build.sh zombies [Shambler ...]`: 25 s for all). Flesh, hair and cloth are sculpted as distance fields (`clay`, on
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

## The .blend files

`Tools/Blender/Models/<Name>.blend` (Jan 2, the owner's ask): every model above, to open and look at in Blender. `Model.save` writes it (`blend_file.py`) whenever
a script writes that model into `Assets/Resources/Models`, so the two are always from the same build: commit both. CI runs `python3 Tools/Blender/blend_file.py`, which
fails when one has none or has one from another build (each holds the checksum of its game file). Building again never changes a model whose script didn't change.

- **The script is the original.** Building again replaces the .blend: bring what the owner changed in one by hand into the script first, then build.
- **In the file:** the finest level, an object a group, its colours as the script gives them (`Colour`, without the baked shading), `bend` the weight of what bends. What stands
  together is in its place; the parts a pose places (arms, feet, a weapon's pieces) are set out beside it. Its `Read me` text says so too.
- **Colours read from the game's code** (`look` in `ability_kit.py`): one that a rework takes out of the code goes into its `_GONE` table, or the model can't be built again.
- None for a try-out in another folder or with `QUICK=1`; `BLENDS=<folder>` puts them in that folder. The Warden's men are the other way round: their `.blend` in `Tools/Blender/` is the original (Docs/Models3D.md, "Made in Blender").

**The bosses' moves:** `Models/<Boss>Moves.blend` (`blend_moves.py`): the boss itself, every clip on one timeline with a marker at each. A moves script only animates handles and cloth;
the game poses the body from them, so the clips are played through the game's own drawing (`Tools/Preview/record.sh`, `ShotRecord.cs`, through the `BmPlaced` hook; needs mono) and each part
is keyed where it was drawn, 30 a second. What bends (coats, robes, flesh, flames) has shape keys, within about 0.1 of a unit on average. The kit's own sparks and arcs aren't in it.

- `build.sh` saves it again by itself after a boss's moves **or** its model; only that: `Tools/Blender/build.sh bossblends [Warden ...]` (all ten: 2 minutes). Posing code changed (`<Boss>Moves.cs`)?
  Run it too: the check knows only the moves file and the models (`BOSSES` in `blend_file.py`).
- `BLEND=<file>` on a moves script still saves its handles, to work on a clip.

**The arenas:** `Arenas/<Name>.blend` (`shelf` in `ArenaKit/bake.py`): every piece of the kit once, as modelled, in rows, a collection each; what's painted rather than modelled (`horizon.py`, water) is
a picture on a board. Saved after a bake; `BLENDONLY=1 Tools/Blender/build.sh <arena>` saves only that, baking nothing (10 s).

## The Warden's moves

Status: **built (Dec 25)**, 3D view only; top-down is unchanged. His attacks are animations: a wind-up, the hit, the follow-through, with planted feet and his coat simulated as cloth.

- `Tools/Blender/warden_moves.py` has the 26 clips and his rig, `moves_kit.py` what every boss's moves share (clips, keys, the solver's run, the export). `Tools/Blender/build.sh wardenmoves` (20 s) writes `Assets/Resources/Models/WardenMoves.bytes`
  (740 KB): 60 poses a second, the coat 30. `CLOTH=0` skips the cloth, `BLEND=<file.blend>` saves the scene to look at.
  The poses come out the same each time; the coat of a clip or two can fall a little differently (Blender's cloth solver), so look at them after a rebuild.
- `BossMoves.cs` loads and blends any boss's clips; `WardenMoves.cs` picks the clip and its time from what the fight says, and `BmWardenMove` (`WardenBlender.cs`) puts his parts there. Without the file he's posed in code as before (`BmWarden`).
- **On the shot, always**: each clip has the frame its shot leaves on, and the host tells how long until his next volley (`WardenState.ShotIn`, `ShotEvery`; `WardenBeat` in `Core/Warden.cs`; suite `wardenbeat`),
  so the frame falls on the shot at any fire rate, for a client too. With little time between volleys only the wind-up and the settling get shorter.
- Between turns he draws and puts away what the next one needs (`WardenTurnBeside`).

| Turn | What he does |
|---|---|
| Rings | crosses his arms, draws up a boot, stamps and flings his arms wide: the ring goes out (left and right boot by turns) |
| Fan | shotgun at the shoulder: the shot, the kick, the pump racked (a shell flies), sighted again |
| Spiral | shotgun and baton held out opposite ways, one along each arm of the spiral, stepping round |
| Searchlight | radios the tower, points out the light with his baton; the net is swung overhead and thrown |
| Cross | runs up, leaps, slams the baton into the floor: the cross goes out from it |
| Gas | tears the cans off his belt and lobs them; they fly to their marks |
| Cage | radios the tower, then the shotgun as in Fan |
| Rioters | slams a riot shield down and fires over its rim |
| Charge | paws the floor, sprints slashing, skids to a stop; into a wall: dazed |
| Last stand | stomps each ring out, weapons crossed, then thrusts them along the streams |
| Else | staggered and dazed, an arm over his eyes in the light, his three phase changes |

A new clip: `m.clip(name, length, loops)` in `warden_moves.py`, keyed control by control, then a case in `WdClip` (`WardenMoves.cs`).

## The Hive Queen's moves

Status: **built (Dec 25)**, 3D view only; top-down is unchanged. As the Warden's: a wind-up, the hit, the follow-through, with her egg sac simulated as a soft body that whips, sloshes and slaps the floor.

- `Tools/Blender/queen_moves.py` has the 21 clips and her rig. `Tools/Blender/build.sh queenmoves` (50 s) writes `Assets/Resources/Models/QueenMoves.bytes` (615 KB). `CLOTH=0` skips the sac, `BLEND=<file.blend>` saves the scene.
- `QueenMoves.cs` picks the clip and its time, `BmQueenMove` (`QueenBlender.cs`) puts her parts there and bends the sac (`QnSacPose`). Without the file she's posed in code as before (`BmQueen`).
- **On the shot, always**: `QueenState.ShotIn`, `ShotEvery` (`QueenBeat` in `Core/Queen.cs`; suite `queenbeat`). `FlingSide` says which side her next bombers take, so she winds up the right way.
- Her bombers leave from the sac's tip, where the fling lets go of them (`QnSlung`); the host's bombers are where they always were.

| Turn | What she does |
|---|---|
| Drones | rears up and screams with her forelegs spread, wings wide: they come; hides behind them after |
| Bombers | whips her sac to one side and the other, one off its tip each time |
| Fan | rears back, then lunges and spits it from her jaws |
| Rings | hauls herself up and drops her weight on the floor: the ring goes out |
| Barrage | curls her sac over her back like a scorpion's tail and lobs them |
| Cells | drums the floor with her forelegs as they light up, then slams as they seal |
| Spray | draws her head back, then pours it out, leaning into it as she sweeps round |
| Eggs | strains, her sac bulging, then throws it over her back: the eggs fly from it |
| Cloud | rears and sweeps both forelegs at you: the swarm goes |
| Dive | leaps, hovers over you with her legs drawn up, drops: the sac slaps the floor |
| Last stand | reels round with the spiral pouring from her, lobbing bombers over her back |
| Else | calls the hive on, staggers when broken, her two phase changes |

A new clip: `m.clip(name, length, loops)` in `queen_moves.py`, then a case in `QnClip` (`QueenMoves.cs`). Another boss's moves: a rig of its own on `moves_kit.py`'s `Rig`, `SyncBeat` in its state, a `BossMotion` of its own.

## The Twin Reapers' moves

Status: **built (Dec 25)**, 3D view only; top-down is unchanged. As the Warden's: a wind-up, the hit, the follow-through, with robe and cape simulated as cloth.

- `Tools/Blender/reaper_moves.py` has the 28 clips and one Reaper's rig, his scythe in his left hand: Dawn plays it so, Dusk and both halves of the Dual Reaper mirrored. `Tools/Blender/build.sh reapermoves` (25 s) writes
  `Assets/Resources/Models/ReaperMoves.bytes` (720 KB). `CLOTH=0` skips the cloth, `BLEND=<file.blend>` saves the scene.
- `ReaperMoves.cs` picks the clip and its time (`RpClip`, `RpDualClip`) and draws the figure from it (`RpFigure`), the light its blade leaves behind (`RpSweep`) and the chain up to his fist (`RpChain`). Without the file they're posed in
  code as before (`BmTwin`, `BmDual`).
- **On the shot, always**: `ReaperFight.BeatA` and `BeatB` (Dusk's, Dawn's), `ShotIn`, `ShotEvery`, and `Arm`, which way the spiral's streams leave (`ReaperBeat` in `Core/Reapers.cs`; suite `reaperbeat`). Reaps and the Dual Reaper's swings
  go by the fight's own clocks.

| Turn | What they do |
|---|---|
| Sweep | bends for the chain, hauls it taut and hangs his whole weight back on it as they circle |
| Lines | a two-handed cut from one side, the next from the other: the volley leaves off the blade |
| Cross | whirls the scythe over his hood, then slams its butt on the floor: the cross goes out |
| Reap | winds right back, flies flat over the floor and cuts through; the next one back the other way |
| Spiral | robe spread, the scythe held out along one stream, his light along the next, turning with them |
| Crossfire | the light swells in his palm, is drawn back over his shoulder and hurled |
| Fusing | drawn in reaching for each other; the Dual Reaper unfolds, then slams both scythes down as the floor blows |
| Lasers | gathers the light and thrusts it out as the beam fires, shaking against it |
| The pull | arms wide, then hauling it all in to a light at his chest; flung open as it blows |
| Chase | both halves cut to their own side at once, the whole of it wheeling with the blow, forehand and backhand |
| The hole | falls in, braces on both shafts and heaves; the shield breaks and it hangs there open; leaps out and lands on both scythes |
| Splitting | strains apart till the seam gives; each flung backward, robe streaming, catching himself on a hand |

A new clip: `m.clip(name, length, loops)` in `reaper_moves.py`, then a case in `RpClip` or `RpDualClip` (`ReaperMoves.cs`).

## The Singularity's moves

Status: **built (Dec 25)**, 3D view only; top-down is unchanged. It has no limbs, so what is left of its cage became them: six arcs of dark metal, each its own part, that reach, clench, aim and whip. Its disc of light is simulated as cloth.

- `Tools/Blender/singularity_moves.py` has the 21 clips: the hole (its middle, size, which way it's stretched, how far into three), the six arms, the disc's pole, width and spin, its rocks on springs. `Tools/Blender/build.sh singularitymoves`
  (10 s) writes `Assets/Resources/Models/SingularityMoves.bytes` (810 KB). `CLOTH=0` skips the cloth, `BLEND=<file.blend>` saves the scene.
- `SingMoves.cs` picks the clip and its time (`SgClip`) and draws the figure from it (`SgFigure`): the hole pulled about (`SgHoleAt`), the disc an eighth at a time laid on its cloth (`SgDiscAt`), the light its arms leave (`SgSweep`), the
  lasers' mouths (`SgMuzzles`). Without the file it's posed in code as before (`BmSingularity`).
- **On the shot, always**: `SingState.ShotIn`, `ShotEvery` and `Arm`, which way its spiral's streams leave (`SingBeat` in `Core/Singularity.cs`; suite `singbeat`). The Slingshot's are its throws, the last stand's its rings of orbs; lasers,
  cages, the white hole and the shards go by the turn's own clock.

| Turn | What it does |
|---|---|
| Pull | rears up with every arm wide, slams them on the floor and hauls it in, pair after pair between the spiral's streams, the disc a whirlpool under it |
| Collapse | crushed into itself with its arms clenched round it, then thrown wide open as the ring leaves |
| Lasers | a gulp and a kick for each orb; its arms swing down and lock in pairs astride the beams, which pour out of it over the disc and down to the floor |
| Cage | a hand opened wide, snapped shut as the cages do; its fist tightens as they shrink and springs open when they're gone |
| Slingshot | two arms of three, whirled: one lashes out to the debris with each throw, toward whoever is nearest |
| Twin lasers | the same as the lasers, three arms to a beam |
| Hawking | boils, jolts and bristles with each ring of shots; a ring of light runs out over the black and is at its edge as they leave |
| White hole | hugs everything in and glows, turns inside out in white, strains to push, sags and is black again |
| Split | three pairs of arms take hold and tear it in three; the cinder left keeps a pair on each shard; a gulp makes it whole |
| Last stand | thrashes, torn wide open with each ring of orbs |
| Change of phase | falls in on itself for two seconds, then bursts out as the next |

A new clip: `m.clip(name, length, loops)` in `singularity_moves.py`, then a case in `SgClip` (`SingMoves.cs`).

## The Colossus's moves

Status: **built (Dec 25)**, 3D view only; top-down is unchanged. Its fists are now their own parts, with an open hand for the boulders and the meteors, and it leaves broken floor behind it.

- `Tools/Blender/colossus_moves.py` has the 34 clips: the hips, chest, head and jaw, where each hand and foot goes and how it's turned, the fists' opening, its heat, its slabs on springs, and seven bursts of rubble as rigid bodies
  (26 chips each, dropped on the floor by Blender). `Tools/Blender/build.sh colossusmoves` writes `Assets/Resources/Models/ColossusMoves.bytes` (1.2 MB). `ONLY=<clip>` builds one, `BLEND=<file.blend>` saves the scene.
- `ColMoves.cs` picks the clip and its time (`CoClip`), plants the feet on the floor and steps them as it turns (`CoFeet`), solves the arms and legs and draws the figure (`CoFigure`). Each blow leaves cracks (`CoCracks`), dust (`CoDust`) and
  the clip's rubble (`CoRubble`) where the fist or foot landed. A boulder or a meteor is the same model in its hands and in the air (`CoRock`). Without the file it's posed in code as before (`ColossusBlender.cs`).
- **On the blow, always**: `ColossusState.ShotIn` and `ShotEvery` (`ColBeat` in `Core/Colossus.cs`; suite `colbeat`): a ring spreading, a boulder let go, a fissure opening, a row of rocks, a ring of shots, a meteor flung. The charge, the
  cave-in and the daze go by the fight's own clocks; its rock volley between turns by its warning.

| Turn | What it does |
|---|---|
| Stomps | a foot hauled up high and driven down, then the other; the third is both fists together from over its head |
| Boulders | digs both hands into the floor, tears a boulder out of it, presses it overhead and hurls it |
| Fissures | winds a fist right back and punches it through the floor; five scars: both fists hammer, one a scar |
| Charge | down on its knuckles, pawing; gallops on all fours; hits the wall or a plate head first and reels |
| Rockslide | reaches high for the edge the rocks come from and hauls each row down |
| Aftershocks | pounds the floor, fist after fist, one to a ring |
| Lava stomps | crouches, jumps and lands on feet and fists together |
| Meteors | digs a molten rock out of its own chest and flings it up, one hand then the other |
| Cave-in | punches the roof with both hands, holds it, then hauls it down |
| Last stand | on its knees, both fists over its head for each ring; hurls a meteor between two |
| Rock volley | a backhand that throws the three shots |
| Change of phase | buckles, kneels reeling; broken, it wraps itself up and bursts out as the next |

A new clip: `m.clip(name, length, loops)` in `colossus_moves.py`, then a case in `CoClip` (`ColMoves.cs`).

## The Duelist's moves

Status: **built (Dec 25)**, 3D view only; top-down is unchanged. His decoys play the same clips, so the Masquerade's four look alike.

- `Tools/Blender/duelist_moves.py` has the 26 clips: the hips, chest and head, each hand, the blade's way, which way the elbows and the free palm go, the feet, the mask, and his cape and coat tails simulated as cloth
  (his left hand takes hold of the cape's edge, wraps it round him, draws it across him or throws it off). `Tools/Blender/build.sh duelistmoves` writes `Assets/Resources/Models/DuelistMoves.bytes` (0.9 MB).
  `ONLY=<clip>` builds one, `CLOTH=0` leaves the cloth out, `BLEND=<file.blend>` saves the scene.
- `DuelMoves.cs` picks the clip and its time (`DlClip`; a decoy's `DlDecoyClip`, the Masquerade's `DlMaskClip`), solves the arms and legs and draws the figure (`DlFigure`), hangs the model's cape and tails on the simulated sheets
  (`DlHung`) and draws the light his blade leaves (`DlSweep`). Without the file he's posed in code as before (`DuelistBlender.cs`).
- **On the shot, always**: `DuelState.ShotIn`, `ShotEvery`, `Fan`, `Arm` and `MaskShot` (`DuelBeat` in `Core/Duelist.cs`; suite `duelbeat`). His dashes, the salute and the stagger go by the fight's own clocks, his parries by `Parried` and `ParryAt`.

| Turn | What he does |
|---|---|
| Volleys | a full thrust to each red volley; every third, a wide slash that throws the fan |
| Lunge, lunge chain | coils back on his rear leg behind the blade, flies out flat, lands and recovers |
| Guard | takes the cape's edge and draws it across him, blade over it; a parry for each shot it turns aside, never the same twice running |
| Blink | spins himself into his cape and is gone; throws it open where he comes out |
| Masquerade | the four part with a whirl; each whips his blade over and out as his own shot leaves |
| Crossing | spins away, crouches at the corner, sprints across with the blade trailing, skids to a stop |
| Salute | blade up before his face, sweeps it down, strikes; misses, and rakes the spot; parried, his blade is knocked away and he drops to a knee |
| Flurry | ten slashes, each on its shots |
| Last stand | rips his cape off and flings it, then turns and turns on the spot, the blade leading his spiral |
| Change of phase | runs in; bows and lifts his mask, or carves the dueling circle round him with the point of his blade |

A new clip: `m.clip(name, length, loops)` in `duelist_moves.py`, then a case in `DlClip` (`DuelMoves.cs`).

## The Lich's moves

Status: **built (Dec 25)**, 3D view only; top-down is unchanged.

- `Tools/Blender/lich_moves.py` has the 24 clips, 20 for the sorcerer and 4 for the Wraith he becomes: the hips, chest, head and jaw, each hand, his staff's way and where along it he holds it, which way the elbows and the open palm go,
  how bright the staff and the flame in his hand burn, and his robe, mantle and the Wraith's shroud simulated as cloth. `Tools/Blender/build.sh lichmoves` writes `Assets/Resources/Models/LichMoves.bytes` (0.9 MB).
  `ONLY=<clip>` builds one, `CLOTH=0` leaves the cloth out, `BLEND=<file.blend>` saves the scene.
- `LichMoves.cs` picks the clip and its time (`LiClip`; the Final Rite's `LiRiteClip`), solves the arms and draws the figure (`LiSorcerer`, `LiWraith`), hangs the model's cloth on the simulated sheets (`BmHungCloth`, `BossMoves.cs`: the
  Reapers' too), sends the soul beam out of his staff's head (`LiBeamFrom`) and draws the light his staff and claws leave (`BmTrail`, `BossMoves.cs`). Without the file he's posed in code as before (`LichBlender.cs`).
- **On the shot, always**: `LichState.ShotIn`, `ShotEvery`, `Arm` and `RiseIn` (`LichBeat` in `Core/Lich.cs`; suite `lichbeat`). The sweep, prisons, spirits, his fading and the broken phylacteries go by the fight's own clocks; `SweepDir`
  says which way he heaves the beam before it fires.

| Turn | What he does |
|---|---|
| Soul fans | flings a handful of green fire down each red lane, one hand's throw and then the other way |
| Rings | heaves the staff up in both hands and stamps it down as the ring leaves |
| Raise dead | plunges his claw to the floor and drags the dead up out of it, then points the staff at you |
| Soul sweep | throws the staff down before him in both hands, braces, and heaves the beam round |
| Bone prisons | sows the spikes with an open hand, raises them, shuts his fist and wrenches it down as they close |
| Wailing spirits | curls round the souls and flings them out, stirs them, then sends each one off, by staff and by hand |
| Grave hop | folds up round his staff and fades; rises arms wide out of the next grave as its ring leaves |
| Dead hands | plunges his claw into the floor for one stir, stamps his staff on it for the next, and heaves up as the hands burst out |
| Soul storm | arms flung out, turns and turns on the spot with the staff leading a stream; turns back at half way |
| Phylacteries broken | knocked back, then bowed over his staff for as long as he can be hurt |
| Change of phase | drinks the souls in and bursts with them; folds down and comes up a spectre |
| Final Rite | tears his cloak off as the Wraith: both claws down for each ring, a claw slashed for each fan, the dead hauled up in both |

A new clip: `m.clip(name, length, loops)` in `lich_moves.py`, then a case in `LiClip` (`LichMoves.cs`).

## The Storm Herald's moves

Status: **built (Dec 25)**, 3D view only; top-down is unchanged.

- `Tools/Blender/herald_moves.py` has the 27 clips: the hips, chest and head, each hand (open, a fist or round the staff), his staff's way, its place and how far it has spun, the spark, the ball and the lightning between his hands, bolts from the
  sky and cracks along the floor, and his robe and half cape simulated as cloth. In the Gale a clip has two versions, the wind to his right (`R`) and to his left (`L`). `Tools/Blender/build.sh heraldmoves` writes
  `Assets/Resources/Models/HeraldMoves.bytes` (1.2 MB). `ONLY=<clip>` builds one, `CLOTH=0` leaves the cloth out, `BLEND=<file.blend>` saves the scene, `GALE=<strength>` the wind's.
- `HeraldMoves.cs` picks the clip and its time (`HeClip`, `HeAttack`), what his left arm does over the rest of him (`HeArm`: pointing out the Conductor, hurling the last stand's volleys), solves the arms and draws the figure (`HeFigure`) and
  its lightning (`HeLightning`). Without the file he's posed in code as before (`HeraldBlender.cs`).
- **On the strike, always**: his strikes, rods, arcs, balls, rows and front go by the fight's own clock (`HeraldState.ActT`, every `Game.HeraldEvery(turn)`), his shots by `ShotIn` and `ShotEvery` (`HeraldBeat` in `Core/Herald.cs`; suite
  `heraldbeat`); `FrontSide` says which way the storm front rolls.

| Turn | What he does |
|---|---|
| Breathers | draws the staff back and thrusts it at you, three shots off its head |
| Strikes | thrusts the staff at the sky, which answers; strains under the charge, then wrenches it down as they strike |
| Lightning rods | heaves the staff up in both hands as they're marked, and drives it into the floor as they land |
| Their arcs | holds the staff level like a great switch, straining, and throws it over as they fire; back again for the next |
| Thunderclap | lets go of the staff (it hangs on his coils' lightning), draws his arms wide with lightning strung between them, and claps |
| Crosswind | leans into the wind, his robes streaming, and scythes the staff into it, one way and then the other |
| Ball lightning | kneads a ball between his palms until it's as big as his chest, and tears it apart into the three |
| Downburst | swings the staff up over his head, hammers it down upwind and drags it downwind, a thud for each strike of the row |
| Storm front | turns to where it strikes and hauls it across the arena by the staff, a heave a column |
| Strike rain | the staff spins before him like a wheel, and he beats each volley out of it with a palm |
| Rod cage | flings both hands up at its rods, closes them and hauls the rods down; then crushes the air between his hands as the arcs fire |
| The Conductor | his left arm points them out for as long as they're marked, and clenches as the charge goes off |
| Change of phase | wraps his cape round the wind until it bursts out of him; calls three bolts down on himself |
| The last stand | hangs in the eye with a bolt standing on his raised staff, wrenches it down for each strike, and hurls the volleys with his left hand |

A new clip: `m.clip(name, length, loops)` in `herald_moves.py`, then a case in `HeAttack` (`HeraldMoves.cs`).

## The Devourer's moves

Status: **built (Dec 25)**, 3D view only; top-down is unchanged.

- `Tools/Blender/devourer_moves.py` has the 29 clips: its spine in ten places (laid along a path, always as long as it is), its mouth's way, how wide it is, its hooks and how fast its teeth go round, the lumps going down it, bile and fire in its
  throat; its flesh is a soft body that drags after its head, wobbles and spreads on the floor, and the floor it breaks is two bursts of rigid bodies (`bIn`, `bOut`). In and out of the floor it follows a track (`c.line`), so the body goes
  through where its head did. `Tools/Blender/build.sh devourermoves` writes `Assets/Resources/Models/DevourerMoves.bytes` (1 MB). `ONLY=<clip>` builds one, `CLOTH=0` leaves the flesh out, `BLEND=<file.blend>` saves the scene.
- `DevourMoves.cs` picks the clip and its time (`DvClip`, `DvAttack`; `DvLunge`, `DvBurrow` and `DvFull` go first), and lays the worm, its skin and its maw out from it (`DvPose`); what's under the floor isn't drawn (`DvFloor`). The game adds
  its crawl, and the body coming round after its head as it turns. Underground its back shows over the ripple (`DrawDevourerUnder`, the clip `Swim`, along the way it has come), and holes, rubble and dust stay where it broke the floor
  (`DvHoles`, `DrawDevourerAir`). Bile and morsels fly out of its mouth to where they land (`DvThrown`). Without the file it's posed in code as before (`DevourerBlender.cs`).
- **On the strike, always**: its lunges, lobs and jaws go by the fight's own clock (`DevourState.ActT`, every `Game.DevourEvery(turn)`), its shots by `ShotIn` and `ShotEvery` (`DevourBeat` in `Core/Devourer.cs`; suite `devourbeat`); `Arm` says
  which way its spiral's streams leave.

| Turn | What it does |
|---|---|
| Spiral, and the breather after | curls up, then lies along its two streams, one out of each end, and spins like a wheel, spitting; staggers off giddy |
| Snap | draws back into a spring while the line shows, is let go flat out, bites shut on the spot, worries it and gulps |
| Hungry | brings its morsels up, crawls after them on its belly, heaving a ring of shots off its body, and pounces on each |
| Inhale | breathes out, braces its tail and drags the air in, gasp after gasp, swelling from the throat back; claps shut and belches |
| Swallowed | gulps whoever it caught, who goes down it and kicks as a lump in its side; hurls them out in a gush of bile |
| Bile | brings a lump up from its belly into its throat, rears back and lobs it |
| Burrow | rears and goes over into the floor head first, all of it after its head; its back rolls over the ripple; bursts out with its mouth wide under you, once over in an arch and straight down again, once to fall on its belly |
| Frenzy | the same spring, and hammers its mouth into the floor: the ring of shots comes off the blow |
| Jaws | hooks its own lips and tears its mouth wide as the teeth show, claps it shut as they fly, and grinds them together |
| Vomit | retches twice, then heave after heave of it, a lump up its neck for each |
| Change of phase | gulps down three great lumps, each leaves it fatter, and roars bile; tears its own mouth wider three times and roars fire |
| The last meal | winds itself into a nest in the middle, its maw turned up in the midst of it, turning with its spiral, and swallows the air |

A new clip: `m.clip(name, length, loops)` in `devourer_moves.py`, then a case in `DvAttack` (`DevourMoves.cs`).

## The Eclipse's moves

Status: **built (Dec 25)**, 3D view only; top-down is unchanged. With it every boss's moves are animated.

- `Tools/Blender/eclipse_moves.py` has the 29 clips: its place, its head, its face (eyes, brow, mouth, cheeks), its moon, and its crown: a hoop of eight blades it can drop round its chin, lay flat over the floor, whirl, gather up,
  shut over its face like a bud or burst open. Each blade is on a spring, so it bends back as the crown whips round; its flames and loops are fifteen strips of cloth, blown about and dragged round after it. `Tools/Blender/build.sh eclipsemoves`
  writes `Assets/Resources/Models/EclipseMoves.bytes` (1.1 MB). `ONLY=<clip>` builds one, `CLOTH=0` leaves the flames out, `BLEND=<file.blend>` saves the scene.
- `EclipseMoves.cs` picks the clip and its time (`EcClip`) and draws the figure from it (`EcFigure`). The game turns the crown so a blade is at each stream of its spirals (`EclipseState.Arm`), a loop lashes along each flare, and its longest blade
  points at the moon on the floor. What goes with a move is in `EcEffects`: the rein of fire to that moon (`EcRein`), the Lich echo's beams gathering between two pairs of blades and poured down to the floor (`EcBarrels`), the Herald echo's
  sparks (`EcSparks`), the air it drags in (`EcDrawn`), the shock, dust and rays of its blows. Without the file it's posed in code as before (`OmenBlender.cs`).
- **On the shot, always**: `EclipseBeat` in `Core/Eclipse.cs` counts down to its next shots, flares, rings of shadow and strikes (`ShotIn`, `ShotEvery`; `Game.EclipseEvery(turn)`), the flashes go by `FlashT`, its moon's shots by `MoonFireT`
  (suite `eclipsebeat`).

| Turn | What it does |
|---|---|
| Spiral, Dark spiral, Frantic spiral | lifts its crown over its brow, drops it flat round its chin and whirls it, a blade at each stream; the Frantic one's flung the other way round every 3 s |
| Corona rings, Totality's rings | gathers its crown up over its head and slams it down flat with a shout as the ring leaves |
| Solar flares | lays its crown out, shuts its eyes and draws all its light in while the lines show; a loop of fire lashes out along each |
| Lunar wake | throws a rein of fire round the moon on the floor and hauls it round, leaning back against it |
| Eclipse flash, Shadow nova | folds its blades shut over its face, light swelling through the seams, and bursts open |
| Gravity | gapes and drags the air in, coughing its shots out between breaths |
| Crescents | winds its crown up like a scythe and flings each blade of light off it |
| Closing umbra | throws its crown wide, takes hold of the dark and pulls it in, heave by heave |
| Echo of the Colossus | climbs up and drops with its whole weight: dust, and the ring |
| Echo of the Lich | makes two barrels of its blades, light gathering in them, and pours the beams out, turning with them |
| Echo of the Storm Herald | stabs its blades at the sky by turns, four and four, lightning from tip to tip |
| Echo of the Singularity | draws its moon right over its face and wheels its crown round it, a disc of light spiralling in |
| Solar storm | a lash of flares, then a fling of crescents, by turns |
| Breathers | puffs its cheeks and spits its volley |
| Change of phase, the nova | its moon grinds a step further over it as it heaves against it; at the last it folds into a red bud and bursts |

A new clip: `m.clip(name, length, loops)` in `eclipse_moves.py`, then a case in `EcClip` (`EclipseMoves.cs`).

## Entrances and deaths

Status: **built (Dec 25)**. Every boss's file has two more clips, `Spawn` and `Death` (the Lich's also `WDeath`, for the Wraith). They play in the 3D view only; what's drawn round them
(`BossShowIn.cs`, `BossShowOut.cs`) is the same in both views.

- A clip's length is the scene's: `Spawn` is `Game.EntranceTime` (`Core/BossEntrances.cs`), `Death` the boss's `Fall` in `ShowDefs` (`BossShow.cs`). Change both together.
- The clip only acts. Where the body is (falling in, under the floor), how big, how see-through and what colour it goes is `PoseIn`/`PoseOut`, so top-down has it too.
- `Death` has its last beat at `Climax`: the body is gone in the flash there.
- `ONLY=Spawn,Death KEEP=1 Tools/Blender/build.sh <boss>moves` makes just those anew and keeps the file's other clips byte for byte.
- To see one: `BOSSSHOW=Colossus,in VIEW=3d ZOOM=1.7 CAMAT=warden FRAMES=20 CLIPSTEP=10 Tools/Preview/clip.sh col hud -20 9 1`.

## The heroes

`heroes.py` builds a file a class (`build.sh heroes [Knight ...]`: 15 to 35 s each, all three roles in it), from `hero_kit.py` (a body, limbs, hands, boots, straps, cloth,
streamers) and a `hero_<class>.py` each. Every class has the same groups, so one pose does for all: `BmHero` (`HeroBlender.cs`), with the hands where the
figures built in code have them. A role is its own build (`BmHero` widens a Tank), head, gear and trim; trim is white in the model and takes the role's colour.

The Elementalist has one group more, `palm`: an open hand (`hero_kit.palm`), drawn in place of a fist while it casts ([`SpellMoves3D.md`](SpellMoves3D.md)).

| Class | Dressed as | Tank / Healer / DPS |
|---|---|---|
| Soldier | camouflaged fatigues, a plate carrier with pouches, a helmet with a lit visor, a pack | a throat guard, shoulder slabs, a belt of shells / white medic's panels and vials / night vision, a scarf, grenades |
| Engineer | navy coveralls, a hi-vis vest, a hard hat with a lamp, a great beard, a tool belt, a pack of lit cable | striped steel shoulders, gas bottles, a welding mask / a white repair kit / blueprints, a drill |
| Knight | full plate over mail, a great helm with a plume, a cape with a device on it | heavy shoulders, bone horns, a fur collar / a gold crown and wings, a white tabard / a pointed visor, throwing knives |
| Ninja | a crossed jacket over mail, a sash, wound limbs, a wrapped head, a scarf | lacquered plates, a crescent on the brow / prayer beads, paper charms / a topknot, a fang mask, throwing stars |
| Elementalist | a violet robe with runes, a wide pointed hat, a face lost in shadow, bottles of the elements | stone and embers / a white stole, sunlight / ice crystals, a lightning strap |
| Summoner | a forest robe, a mantle of leaves, a deep hood with lit eyes, vines, a glowing seed | antlers, bark shoulders / blossoms, gold leaf ears / thorns, a bandolier of seeds |
| Hemomancer | a robe in tatters, ribs clasped over a beating heart, vials, clawed gauntlets, a pale mask | a crown of bone, skulls / bone horns, a white stole / crimson horns, blades of blood |
| Arcanist | an indigo robe sown with stars, a circlet over a hood, a great book, scrolls | gold plates, a crown of spikes / a white stole, a sun behind the head / swept gold wings, a strap of crystals |

**Robes go round the legs** (`RobeLegs.cs`): a robed class (one with a `skirt` group: Elementalist, Summoner, Hemomancer, Arcanist) has its skirt pushed outside its
shins and shoes each frame, whatever the stride, and its hem lifted over its toes. A new robed class gets it from the group's name; `Tools/RenderCheck/juice.sh robes` measures it.

## The weapons

`weapons.py` builds a file a class (`build.sh weapons [Knight ...]`: 2 to 30 s each) from `weapon_kit.py` (blades, barrels, stocks, shafts, chains). A weapon's frame is the look's own from
above (grip at 0, x along it, the same units), so its point and its muzzle are where the hit and the shot are. A part's name is unique over the nine files: a Wildcard holds any class's. The ninth, `weapon_thrown.py`, is what is only ever thrown.

- `WeaponBlender.cs`: a look with its own arms (swords, poles, whips, gauntlets) hands its poses over: `if (WpPose(o, alpha, "Katana")) { WpArms(...); WpAdd(...); WpDone(); return; }`; `false`
  (another view, the switch off, a part that isn't there) draws it as before. `WpChain` hangs a chain, `WpWhip` the Blood Lash, `WpLoose` draws a thrown one by itself.
- `HeldWeaponsBlender.cs`: what the model's own hands hold (`WpPut` a part in the weapon's frame), with its live cues. `GunsBlender.cs`: the Soldier's and the Engineer's guns, their pump, drum, coils and barrels moving.
- `ReadyStance.cs`: a look lays its weapon flat, straight out from the player's middle, which on a standing figure runs a pole through the chest. A long weapon at rest has a stance
  instead: a place for each hand (model units; an arm reaches 27 from a shoulder at (0, ±10, 31)), the weapon along the line between them. The swings stay the look's own.
- **Arms and the body** (`HeroArms.cs`; owner, Jan 2 2027: "arms seem to glitch through the player model"). Each arm is drawn from its shoulder to wherever the pose puts its hand, so a hand inside
  the chest, or on its far side, used to run the arm through it. Now the body is a shape of its own there (`HaZ`.., the torso of `hero_kit.py`, and the head): a hand inside it is moved out round
  the chest with what it holds (`HaHand`, `HaMove`: `HaClear` for `WpFlush`'s parts, `KmGroup`, `HaFree` for a figure's own arms, `HaGun` for the Soldier's guns), and the elbow goes to the nearest
  place round its circle that is clear, never over in one frame (`HaElbow`, `HaTurn`). Hands go out in a few frames and back slowly (`HaEase`; a gun's stay out while its pose would only bring them in again, `HaSettle`, or it twitches), slide along a weapon they share to stay in reach
  (`haSlip`), and leave to the side when it trails behind, so its blade goes past the body (`HaWay`). That is a safety net: it can only move a hand so far. So in every rework:
  - pose the hands ahead of the chest or beside it (the torso is about 7 deep and 10 wide either side, wider for a Tank), never in it; a pole crosses in front;
  - a hand may cross to the other side only well ahead of the chest (an arm is 24 long to the wrist, its shoulder 10 to 12 out): past that, turn the chest (`w`) or slide the hand along the grip;
  - a hand that goes past its own shoulder, or behind the back, goes round the outside, not through;
  - both hands on a pole that swings across: its middle 18 to 24 ahead, so the back hand stays in front of the chest; drawn back or thrust ahead: out by the hip;
  - a second hand lets go for the stretch the weapon is round its far side (the Heart Flail, `HfView.Two`), or is driven out past its reach (the Nodachi's butt strike, `NodView.Free`);
  - a look whose poses start at the player's middle moves that line off it in the 3D view only: ahead of the chest when it points to a side, by the hip when drawn back (`FlFrom`, `NodFrom`);
  - a new figure that draws its own gun calls `HaGun` before `MsHero`;
  - check it: `Tools/Preview/arms.sh <WeaponId>` (how deep, how many frames, elbow jumps, frames the weapon cuts through; `ARMSHOW` for the frames).
- `ShotModels.cs`: a thrown one in flight is a shot, which the 3D view draws as a relief of its flat look (a star becomes a block): `if (ShotFlies("Shuriken", b)) { ...glows...; ShotPart("Shuriken", b, ...); return; }`
  before the flat body flies the model instead. Pictures: `THROWN=Shuriken:StarShot` before `shot.sh <name> hud`.
- They are built as one figure with the body (`WpFlush`), so each hides the other where it should.
- A gun's muzzle must stay where `S3MarkTips` and `MarkCallingTip` say it is: its shots leave from there (`GunMuzzle.cs`).
- An enemy's too: the Grunt's three (`GruntMuzzles`, BasicBlender.cs) are `MUZZLES` in `basic.py`, the Sniper's (`SniperMuzzle`) `RAILS`,
  the Mortar's (`MortarMouth`) `TUBE`, the Shielder's (`ShielderMuzzle`, its wall `ShielderWall`) `SCATTER` and `SHIELD`, the Spinner's (`SpinnerReach`) `BARRELS`; move both together.
- Magic with nothing solid to it (a flame or an orb on the palm, a phantom blade's light) keeps its look.

A new weapon: its part in `weapon_<class>.py`, then a `case` in `WpHeldParts`, or `WpPose` in its own look; a long one, a line in `WpStances` too.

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
- `tone(fn)` shades a part a corner at a time (stains, a gum's flush, a mask's dark sockets) and `rig(w)` gives a corner its weight where the part is made; both ride along
  through `add`, copies and mirrors. `stain=True`: a material that lies flat on something and throws no shade on it.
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

Twenty-four of the Penumbral Court walking (ten Embers, three Corona Priests, three Sickles, one Moonward, one Gnomon, two of each other), the whole scene (4.3 ms
without them):

| Zoom | Built in code | Blender |
|---|---|---|
| 1.3 | 8.8 ms | 12.0 ms |
| 3 | 11.2 ms | 15.0 ms |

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

Twenty-four of the Quarry walking (six Rubble, six Quarrymen, two of each other), the whole scene (6.3 ms without them):

| Zoom | Built in code | Blender |
|---|---|---|
| 1.3 | 14.9 ms | 16.7 ms |
| 3 | 19.0 ms | 23.0 ms |

Twenty-four of the Larder walking (eight Gnawlings, four Butchers, two of each other), the whole scene (4.7 ms without them):

| Zoom | Built in code | Blender |
|---|---|---|
| 1.3 | 13.0 ms | 15.4 ms |
| 3 | 14.8 ms | 25.0 ms |

Twenty-four of the Squall walking (ten Dust Devils, four Squall Gunners, one Thunderhead, one Ball Lightning, two of each other), the whole scene
(390,000 triangles a frame against 254,000):

| Zoom | Built in code | Blender |
|---|---|---|
| 1.3 | 12.9 ms | 17.2 ms |
| 3 | 13.7 ms | 23.0 ms |

Twenty-four zombies walking (eight Shamblers, four Runners, two of each other), the whole scene, drawn by the processor (the middle of four or five runs, which
spread by a third; where the graphics card poses and lights them, Docs/ViewGpu.md, their size hardly counts):

| Zoom | Built in code | Blender |
|---|---|---|
| 1.3 | 13 ms | 19 ms |
| 3 | 16 ms | 24 ms |

Eight players walking with their weapons, one of each class, the whole scene (4.2 ms without them; a run has three):

| Zoom | Built in code | Blender |
|---|---|---|
| 1.6 | 17.3 ms | 29.2 ms |
| 3 | 27.2 ms | 45.3 ms |

## Previews

`VIEW=3d NINJA=0 MODELCLEAN=1 MODELSHEET=enemies:Warden MODELTURN=0.5 ZOOM=4 CAMAT=600,300 Tools/Preview/shot.sh x hud 1 -50 1`; add
`WARDENOLD=1` for the figure built in code. His moves, through the real fight: `WARDENMOVE=Fan,0 NINJA=0 VIEW=3d ZOOM=3 CAMAT=warden FRAMES=60 CLIPSTEP=2 FPS=30 Tools/Preview/clip.sh fan hud -50 9 1`; the Queen's: `QUEENMOVE=Bombers,0,20 CAMAT=queen` the same way, the Reapers': `REAPERMOVE=Lines,0 CAMAT=dusk` (or `dawn`, `reapers`), the Singularity's: `SINGMOVE=-Slingshot,0.4 CAMAT=sing` (`-`: from the breather before that turn), the Colossus's: `COLMOVE=-Stomps CAMAT=col`, the Duelist's: `DUELMOVE=-Lunge CAMAT=duel` (also `Parried`, `ToMasquerade`, `ToToTheDeath`, `ToLastStand`), the Lich's: `LICHMOVE=-Sweep CAMAT=lich` (also `Open`, `ToHarvest`, `ToUndeath`, `ToLastStand`); the Storm Herald's: `HERALDMOVE=-Rods CAMAT=herald` (also `Mark`, the Conductor's, `ToGale`, `ToSupercell`, `ToLastStand`; `HERALDWIND=1`: the wind the other way), the Devourer's: `DEVOURMOVE=-Burrow CAMAT=devourer` (also `Swallow`, you inside it, `ToGorging`, `ToRavenous`, `ToLastMeal`), the Eclipse's: `ECLIPSEMOVE=-Flash CAMAT=eclipse` (also `Nova`, `ToPenumbra`, `ToUmbra`, `ToEchoes`, `ToLastLight`, `ToTotality`). The bees: `MODELSHEET=enemies:Worker,Soldier~p1,Hornet~p1~wind0.7,HoneyLobber~lob0.8` (each with its state:
`MODELPOSE` in `ShotModels.cs`), `HIVEOLD=1` for the ones built in code. The Queen's own: `enemies:HiveDrone,HiveDrone~guard,HiveBomber~p2,HiveEgg~h0.4` (HiveDrone: a Shard with her in
the room; `~guard`: shielding her), `minions:HiveDrone,HiveDrone~dazed,HiveBomber`, and her eggs in the air with `FLANKERS=1 QUEENHOLD=lay,0.35`.
The cult: `enemies:Wisp,Acolyte~p1~s0.4,ScytheWraith~p2,Mourner~p1,Lamplighter~wind0.9,Gravedigger~h0.2`, `CULTOLD=1` for the ones built in code.
The Penumbral Court: `enemies:CoronaPriest~wind0.9,Heliograph~p1~s0.6,Gnomon~p1~s0.8,DuskLobber~lob0.8,Nova~p1~s0.5`, `PENUMBRALOLD=1` for the ones built in code.
The Infall: `MODELSHEET=enemies:VoidAcolyte~wind,Pulsar~p2,Collapsar~h0.4,WhiteDwarf~p1`, `INFALLOLD=1` for the ones built in code.
The Masked Court: `enemies:Fencer~p1,Mummer~p2,Second~wind,Parrier~p17,BladeDancer~Dash=Dancer~DashWarn=0.3,Gallant~SaluteT=0.4` (`p` a Parrier's: its state times 8, and its
cracks), `COURTOLD=1` for the ones built in code.
The Quarry: `MODELSHEET=enemies:Stomper~stomp0.6,RockHurler~lob0.8,SlabBearer~p1,Driller~p1,CinderPriest~wind`, `QUARRYOLD=1` for the ones built in code; `QUARRY2=1 QUARRY=0.2` for the boulder,
the pile and the slab.
The Larder: `enemies:Gnawling~l1,Gulper~l2,Butcher~l1~t0.1,CarcassBearer~p10,HookThrower~p1,MawPriest~wind0.9,BileSpitter~lob0.8` (`~l1`: winding up, or a fed Gnawling; `~l2`: acting; a Carcass
Bearer's `~p<state * 8 + cracks>`), `LARDEROLD=1` for the ones built in code.
The Squall: `MODELSHEET=enemies:Stormcaller~wind,Grounder~p7,Pylon~p3,Thunderhead~p1`, `SQUALLOLD=1` for the ones built in code.
The basic faction: `enemies:Grunt,Grunt~wind,Grunt~shot0.03,Grunt~shot0.3` (Sniper the same; `shot`: seconds since it fired; `hold0.5/0.2`: its eased pose caught there; `Lunger~p1~wind1`, `Lunger~p2`, `Spinner~p1~shot0.01`, `Mortar~shot1`, `Shielder~p0` to `~p4`, `Brute~h0.2`, `Swarmer~hold1`), `BASICOLD=1` for the ones built in code; one attacking you for real: `foeclip.sh`; built by `build.sh basic`.
The zombies: `enemies:Shambler~p8,Runner~walk,Spitter~p4,Crawler~p2,Shrieker~p4,Mender~p4,GraveCaller~p4`, `ZOMBIEOLD=1` for the ones built in code.
`MODELFINE=<0-2>` holds any of them at one fineness. As the graphics card draws them: `GPU=1` before `shot.sh`, then `SS=4 BIG=1 python3 Tools/Preview/gpu.py x -o`.
The players: `MODELSHEET=players:Knight/Tank/Greatsword,Ninja/Dps/Katana` (class, role, weapon), `MODELPOSE=walk` walking, `HEROFIRE=<s>` holding Fire that long (mid-swing), `HEROOLD=1`
for the ones built in code.
