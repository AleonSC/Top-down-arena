# Build mode: editing the Cell Editor mode together

**Status:** step 1 built (Dec 5, protocol 613); step 2 built (Dec 6, protocol 614): whole rooms and arenas in place, who's here, TEAM UNDO. Owner's picks: edit in the world, host saves, cells + rooms + arenas + live cursors.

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
  which applies it and sends it on, back to the sender too (numbered: an older echo is skipped while a newer edit is on its way).
  Two players on different cells never clash; on the same cell the last edit to reach the host wins, on every machine. A guest
  first takes every thing as the host has it (`Msg.BuildAsk` / `Msg.BuildAll`), so files saved on one machine only can't make
  the canvases differ; the canvas's rooms go out by catalog id (`CellShowcase.Entry.Id`, by name), never by a place in a list.
- **Working copies** (`Game/CellEditorBuildUi.cs`): the editor edits copies; in the mode they're put into the game every 0.2 s
  (`CedBuildTick`: `CedApplyAll`, `CoreApplyAll`, `HubApplyAll`, `ArenaApplyAll`; not mid-drag), and another player's edit drops your
  copy of that thing (`CedBuildEditIn`) so you see theirs at once.
- **The map** is rebuilt on each machine from the changed layouts (`BuildMapChanged`); the spawned rooms' list itself only changes
  through the host (`Msg.ExpandState`).
- **Cursors** (`Core/BuildCursors.cs`): your pointer, state (walking / overhead / editing) and what you edit, 10 times a second through
  the host (`Msg.BuildCursor`); drawn as a coloured arrow with name and cell (`DrawBuildCursors`).

## Step 2 (built, protocol 614)

- **Whole rooms in place**: editing a cell of a multi-cell room, the dock's **WHOLE ROOM** key draws the room as one canvas over its
  cells (`CedWholeInPlace`: a hand-made room's shown set, or a rolled shape's cells, which SAVE TO ROOM makes a new room). **ONE CELL**
  goes back. A guest's SAVE TO ROOM puts it in the room for everyone; only the host's writes the files.
- **ROOM SETUP** (hand-made rooms): the FULL EDITOR's ROOMS tab on that room (slots, sets, tiers, LIVE / DRAFT).
- **Arenas on the START pad**: a click on the pad draws an arena plan where it stands (`DrawCedPad`): HUB (the 1600 x 900 hub), CORE
  (the grid core plan on the pad's two cells), BOSS ARENA (its frame round the hub, side grips too), with `< name >` and the ARENAS
  tab's right column in the dock.
- **Who's here**: another player editing a cell or room rings every cell of it in their colour with "NAME IS HERE"
  (`DrawWhosHere`); in your dock, "NAME EDITS THIS TOO: the last edit wins" when they edit what you do.
- **TEAM UNDO / REDO** (`BuildSync.cs`): the host keeps one history of everyone's edits (one player's quick run on one thing is one
  step, 200 kept); TEAM UNDO (Ctrl+Alt+Z) takes back the last edit, whoever made it, TEAM REDO (Ctrl+Alt+Y) makes it again
  (`Msg.BuildUndo`; the counts ride on the host's `Msg.BuildCursor`). Your own UNDO (Ctrl+Z) stays your own.

## Next steps (proposed)

1. A real lock: claim a cell while editing it, so others get it read-only until you're DONE.
2. Spawn rooms from the BUILD view (SPAWN's ghost while overhead).
3. TEAM UNDO for the spawned rooms themselves (SPAWN / REMOVE / CLEAR).
