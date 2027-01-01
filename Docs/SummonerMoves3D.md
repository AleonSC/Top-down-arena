# Summoner: its moves in the 3D view

Status: **built** (Dec 2026). Drawing only: nothing is sent, no rule changes. The Bear Totem has its own (`BearMoves.cs`); the casts below lie over it.

**The audit.** Before this, only the Bear Totem and the Bone Guard moved when they attacked: the other ten weapons were held still, no ability or
ultimate had a gesture, Alts moved nobody, and the creatures slid through turns, popped in at full size and stood frozen when idle. The Bear Totem's
arms were crossed over the chest, each to the wrong paw (fixed).

## The body

Every weapon has a guard, a pose while the button is held, a shot, an Alt and a fidget (after 7.5 s standing).

| Weapon | Fire | Alt |
|---|---|---|
| Golem Staff | hauled back over the shoulder as it charges, heaved over the top | struck on the floor, flung at the spot |
| Wyvern Staff | the staff levelled, the falconer's arm thrown out | the arm goes up with it, and comes down |
| Bone Guard | sweep, backhand, a two-handed crush | the club raised, a fist hauling the bones up |
| Sprite Staff | a flick from the toes | once round on the toes, staff overhead |
| Treant Rod | a whip crack, a sweep round, driven into the floor (`TreantRodMoves.cs`) | a thump that tears the Treant loose; swung over and pointed where it lands |
| Spirit Chalk | a clip for each drawing: across and flung up, back the other way, hauled up with both hands | round once on the heel, the brush on the floor, then the whale raised with both arms |
| Hive Censer | swung in wide eights as it pours, a step under each | a spin and a leap with it hoisted, a small sun thrown down |
| Wolf Whistle | at the lips while it marks, a sharp blow as you let go | a breath in, then a long howl at the moon |
| Wisp Lantern | a clip a step: waved off, arms thrown open, a hand pushed at them twice, the lantern held out and hauled back | swung round and thrown, a hand up over it, slammed down, caught again |
| Imp Caller | an imp slung off the free hand; held, that hand goes up and snaps its fingers | both arms up, conducting the dance; flung open at the enemies |
| Honeybee Staff | a quick flick of the hive a click: across, back, down over the top | a hose, held down with both hands |

- **Each of the 23 abilities and ultimates has its own gesture** (`SmCasts`), with any weapon. Iron Armadillo has none: its ball hides you.
- The weapon's head and the left hand light up, leave a ribbon and sparks; ultimates draw a summoning circle on the floor.

## The creatures

- **They arrive**: wolves leap in, imps pop out, the Treant grows from a seed, golems stand up.
- **They have weight**: they lean into turns, stretch at speed, brake, and flinch when their guard is struck.
- **They idle**: wolves glance and sniff, imps rub their claws, golems breathe, skeletons rap their shields.
- **They answer you**: the pack howls on Alpha Call, imps quiver as you gather, the Treant slams on your lash and punches its fist up through the floor, Hydra heads snap as they spit.

## In code

- `Game/Views/Models/SummonerMoves.cs`: poses in time, in the Katana's words (`KatanaMoves3D.md`): `SmKits` (weapons), `SmCasts`. A move starts from
  what every screen already has (`SmSee`: effects; `SmShot`: bullets; `SmSlots`: a charge spent).
- A hand's y in those clips is to its **right**, as in every pose (`KtAxes`, `KatanaMoves.cs`).
- `Game/Views/Models/MinionMoves.cs`: what a creature's model asks about itself (`MnOf`).
- Look one over: `Tools/Preview/fxaudit.py` with a list of your own; `warm=`, `follow=`, `walk=`, `move=` (`ShotFxAudit.cs`).
