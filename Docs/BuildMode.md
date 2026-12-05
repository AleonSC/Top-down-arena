# Build mode: editing the Cell Editor mode together

**Status:** step 1 built (Dec 5, protocol 613). Owner's picks: edit in the world, host saves, cells + rooms + arenas + live cursors.

## What it is

In the Cell Editor mode (dev builds only), every player can press **BUILD** (O) on the plate: their player stands still and the
camera pulls up over the canvas (wheel zooms, WASD / arrows pan). Click any room's cell and the Cell Editor's canvas opens right over
it in the world, with the CELLS tab's tools, inspector, THIS LAYOUT and actions docked at the right. **FULL EDITOR** opens the whole
Cell Editor (CELLS, ROOMS, ARENAS). Whatever anyone edits shows on every machine within a moment; everyone's pointer shows with their
name and what they're editing. Only the host's SAVE writes the files (a guest's SAVE says so).

## How it works

- **Sync** (`Core/BuildSync.cs`): every editable thing is one line of text keyed by its name: cells (`CellLayoutEdits.Line`), rooms
  (`RoomDesigns.Line`), core plans (`CoreLayoutEdits.Line`), hub plans (`HubLayoutEdits.Line`), boss arenas (`BossArenaEdits.Line`).
  Every machine diffs them five times a second against the last agreed lines (`TickBuildSync`) and sends only what changed
  (`Msg.BuildEdit`: player, domain, name, line; an empty line takes a cell, room or plan of yours away). A guest sends to the host,
  which applies it and sends it on. Two players on different cells never clash; on the same cell the last edit wins.
- **Working copies** (`Game/CellEditorBuildUi.cs`): the editor edits copies; in the mode they're put into the game every 0.2 s
  (`CedBuildTick`: `CedApplyAll`, `CoreApplyAll`, `HubApplyAll`, `ArenaApplyAll`; not mid-drag), and another player's edit drops your
  copy of that thing (`CedBuildEditIn`) so you see theirs at once.
- **The map** is rebuilt on each machine from the changed layouts (`BuildMapChanged`); the spawned rooms' list itself only changes
  through the host (`Msg.ExpandState`).
- **Cursors** (`Core/BuildCursors.cs`): your pointer, state (walking / overhead / editing) and what you edit, 10 times a second through
  the host (`Msg.BuildCursor`); drawn as a coloured arrow with name and cell (`DrawBuildCursors`).

## Next steps (proposed)

1. Whole rooms in place: a multi-cell room drawn as one canvas over the world (the editor's WHOLE ROOM mode) instead of cell by cell.
2. The ROOMS and ARENAS tabs docked in the world too (today they open in the FULL EDITOR window, still synced live).
3. A per-cell lock or "who's here" ring, so two players don't overwrite each other on the same cell.
4. Shared UNDO across players (today each player's UNDO is their own).
