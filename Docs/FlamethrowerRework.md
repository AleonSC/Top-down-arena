# Flamethrower rework (Tank Elementalist): looks only

Status: **two mockups, waiting for the owner's pick** (Jan 2 2027). Nothing of them is in the game.

Kept: how it plays (`Core/Weapons/Elementalist/FlameStream.cs`): the held stream to the cursor, the wave of a tap, the Alt's ball steered by the cursor, its burst and the relight. Only how it looks is new.

| Id | Name | In hand | Held stream | Tap | Alt: the ball | Its burst |
|---|---|---|---|---|---|---|
| `today` | (the game's) | a small brass gun | a soft orange blur | a small wave | a flat pale disc | an orange ring |
| `drake` | **Forge Drake** | a dragon-headed furnace of iron and copper in both hands; its jaws open to fire | a dragon's breath: a white-hot jet that breaks into rolling fire, with smoke and burning floor | it spits a rolling wave of fire | a drake's head of fire on the hunt, its burning body behind it | the drake rears up with wings of flame |
| `sun` | **Sunspiral** | no gun: a golden sun ring over the palm | ribbons of sunfire twist round a white core out of the ring and flower at the tip | a palm strike rolls out a widening hoop of fire | a small sun in two golden hoops, conducted with one hand | it draws in, then flares, the sun ring flying out |

## The variants

Both looks carry over to the Water Gun and the Gale Gun (the owner: "they have to be compatible with the variants"): the same moves in their own metal, colours and shapes, at each one's own reach and width.

| | Water Gun | Gale Gun |
|---|---|---|
| **Forge Drake** | a finned sea drake in teal and pearl: a thick rope of water with foam winding round it, landing in a crown of spray; a tap is a breaking wave; the ball a sea drake's head; the burst fins of water | a feathered wind drake in ivory and jade: a wide fan of wind with crescents cutting out through it; a tap is three claws of wind; the ball a wind drake's head on a whirlwind; the burst wings of wind |
| **Sunspiral** | a silver ring of curling waves: ribbons of water wound round a white jet; a tap is a hoop of water; the ball a moon of water in silver hoops | a jade ring of swept blades: ribbons of wind opening into a wide spiral; a tap is a wide hoop of wind; the ball a whirlwind in jade hoops |

In all of them, the gold ring under the ball drains with the time it has left, and a gold ring round the player fills as the flame relights.

Pick page: https://claude.ai/artifact/DrFz976pW2nPEcP8Nw6pCj (picks in its `db`, collection `picks`)

Clips, played by the real game's rules (`ShotFlameMock.cs`):

```bash
cd Tools/Blender; QUICK=1 .venv/bin/python flame_looks.py ../Preview/out/fm/Assets/Resources/Models   # their models, once
Tools/Preview/flamemock.sh 2 drake:show sun:show today:show    # also stream, ball, tap, hold; drake-water, drake-gale, sun-water, sun-gale
```

When one is built: its models move to `Tools/Blender/weapon_elementalist.py`, its damage is balanced (`Docs/WeaponDamageAudit.md`: 104 to one enemy and 133 to a pack today) and the Water Gun and the Gale Gun get theirs in the same step.
