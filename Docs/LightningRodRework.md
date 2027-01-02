# Lightning Rod rework (Tank Elementalist's ultimate): looks only

Status: **built. The owner picked Thunderhead** (Jan 2 2027). Rules: `Core/Abilities/Elementalist/LightningRod.cs`; the look: `Game/Views/Models/Thunderhead.cs`; from above, the old one: `Game/LightningRodLook.cs`.

Kept: everything it does: 6 s charged (8 s mastered), 80% less damage, every enemy aims at you, each hit calls a bolt onto its shooter and two arcs on from there. Only how it looks is new.

| Id | Name | The cast | While it's up | A hit | The end |
|---|---|---|---|---|---|
| (before) | | a blue ring | a glow at your feet, thin sparks on you | one thin bolt | it stops |
| `today` | **Thunderhead** (built) | both fists go down and haul three copper rods out of the floor; the sky strikes you | the rods circle you under a turning thundercloud, which grows with each bolt | its light runs up the nearest rod into the cloud, and the cloud strikes back | the rods sink, the cloud tears apart |
| `drums` | Raijin (not picked) | arms wide and two claps; a golden bolt | the thunder god rises behind you in a ring of eight drums | he beats the drum on the shooter's side, and a golden bolt leaps off its skin | a drum roll, and he fades into cloud |

Told by what's sent already (`Player.RodT`, `FxKind.RodBolt`, `FxKind.RodArc`), so it needed no new message.

## As built

- **Model**: `Tools/Blender/build.sh thunderrod` (`thunderrod.py`) writes `ThunderRod`: a copper rod, and the ball in its crown.
- **Clock**: `ThdOf` keeps one cast for each player: its age from `RodT`, its hits from the bolts sent. A hit's light jumps to the rod on that side (`ThdTaken`), climbs it (`ThdClimb`), and the cloud strikes 0.05 s later (`ThdStrike`, `ThdLand`). The damage is where it was: with the hit.
- **The cloud hides nothing**: it thins in front of enemies, friends and enemy shots (`ThdLookBehind`, `ThdVeil`).
- **Many shooters**: the five newest strikes are drawn in full, the rest without forks and sparks; shakes are at least 0.12 s apart, and only for your own.
- **Reduced effects**: weaker flashes, no shake. **Visual effects off**: the rods stand, with the old plain lines.
- **The cast**: both fists at the floor, then hauled up to the sky (`SpellClips.cs`).
- Static Bubble's arcs are the same `RodArc` in other colours, and stay `LightningRodLook.cs`'s.

Clips: `Tools/Preview/rodmock.sh 2 today` (`ShotRodMock.cs`; its first lines list the settings). The look that wasn't picked: `drums`, its model first: `cd Tools/Blender; QUICK=1 .venv/bin/python rod_looks.py ../Preview/out/rod/Assets/Resources/Models`.
Pick page: https://claude.ai/artifact/PhwXXjL32Qm8Vm6sLx7r6P
