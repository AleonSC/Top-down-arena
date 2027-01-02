# Frost Nova rework

**Status: two looks mocked up (Jan 2, 2027), waiting for the owner's pick.** Nothing of it is in the game. Pick page: https://claude.ai/artifact/NqF4UqBkhQBTdes7pQ6Qv9 (picks in its `db`, collection `picks`)

Clips: `Tools/Preview/icemock.sh 2 plate hide` (`ShotIceMock.cs`; models `Tools/Blender/ice_armour_looks.py`; preview only).

## Why

The owner (Jan 2): "tank elementalist ability frost nova and glacial tomb seem too similar". Both freeze everyone around you for about the same 40 damage; the Tomb just does it to the whole map. Of the proposed reworks the owner picked "Nova: ice armour", and Glacial Tomb stays as it is.

## The rework (first numbers)

- Frost Nova becomes a defence: ice grows over you and soaks about 80 damage, for 6 s. Cooldown stays 12 s.
- Whoever hits you up close gets chilled.
- Out of time or used up, the ice bursts off.
- It no longer slows everyone in 220 px, so the card Permafrost ("freezes 1 s longer, reaches 30% farther") and the capstone (erases shots) need new effects when it's built: to be asked then.

## Looks (one)

| Id | Name | What |
|---|---|---|
| `plate` | Glacier Plate | ice breaks out of the floor, cut plates fly up and lock on: skirt, cuirass, gauntlets, shoulders, a crown on the hat. Each heavy hit breaks a plate off, so you see what's left; the rest burst off at the end |
| `hide` | Icicle Hide | curls in, then frost and a mane of icicles burst out. Hit up close, icicles shoot into the attacker; at the end every one flies out |

The clips end the armour after about 3 s, to stay short; in the game it's 6 s.
