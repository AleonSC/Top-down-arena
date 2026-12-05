# Wiring

**Status: step 1 built** (Dec 5, 2026; protocol 610; levers: protocol 611). Plates, swing doors, wires and placed cameras in the Cell Editor.

## Owner's decisions (Dec 5)

- **Cameras:** placed only, on walls. Random cameras are retired. The camera snaps to the wall you click and faces into the room; its sweep is set per camera.
- **Plate:** opens while held. The door swings open while someone stands on the plate and shuts about a second after they step off.
- **Pressers:** players only.
- **Lever** (owner Dec 5): a floor lever wired like a plate; Interact flips it on, again off; on, it powers its wire.
- **Wiring:** general (any trigger to any target); this step ships plates (trigger) and swing doors (target).

## How it works

- Rows in `CellLayout.SetTraps` (turned and mirrored with the cell):
  - plate `{Plate, x, y, w, h, channel}`, lever `{Lever, x, y, 0, 0, channel}`, door `{Door, hinge x, y, tip x, y, channel, swing}`, camera `{Camera, x, y, 0, 0, sweep}`.
- A wire is a channel 1-15, local to its cell (`Wiring.WorldChannel` makes it a world id).
- A door is a `ShiftWall` posed by `DoorOpen` (0 shut, 1 swung 90°), so it blocks walking, shots and sight like a shifting wall.
- The host powers wires (`Game.TickWiring`) and sends `Msg.WireState` on change and once a second while any is on; every machine eases its doors.
- A closing door that would hit a player or enemy swings back open.
- Enemies and bots route round a door (Gates.cs `SteerPlan`, `Wiring.DoorSolids`): a shut door is a wall across its doorway in their floor plan, an open one a wall where its leaf rests. One plan per set of shut doors, kept.

## Next

- More triggers (kill-all, timer) and targets (laser off, spikes, trapdoor).
