# Cell Designer speed-ups

Status: **built** (step 1's mirrored move and erase Dec 8; a TURN symmetry is not built); **whole rooms built** (Dec 3, 2026; owner picked all four drawing speed-ups, then hand-made rooms and the room mockup, the
same day). **Hand-made rooms R1-R5 built** (Dec 3; no protocol bump: rooms are seeded from the piece's place like the old roll). **Drawing speed-ups steps 2-4 built** (Dec 3: SELECT box picks, copy / paste, STAMP, ROLL / REMIX, text drafts + IMPORT + `Tools/CellEdits/sheet.sh`; suite `cellgen`). Step 1 is MIRROR X / Y: on place, and (Dec 8, `Game/CellEditorMirror.cs`) a moved, resized, nudged or erased thing takes its mirror twins; a TURN symmetry is not built. Mockup: `Docs/Mockups/room-designer.html` (+ `.png`; approximate HTML, not the real draw code). Builds on the Cell Editor
(`Game/CellEditorUi.cs`, `Game/CellEditorPanels.cs`, `Core/CellLayoutEdits.cs`) and its problem check
(`CellLayoutEdits.ProblemsAt`). Goal: turn out new cell layouts fast instead of drawing each wall by hand.

## Hand-made rooms (owner Dec 3)

- **Cells stay the design pieces.** A **room** is new data: a piece shape (Mono … TetL) plus which cells go in its slots.
- ~~**The old roll stays** and is phased out slowly: each shape has a **YOURS %** slider.~~ Retired Dec 4 (Docs/RoomTiers.md): every room
  is one of your LIVE rooms; a shape with none is bare floor. Rooms gained tier I-III variants there.
  The editor shows each shape's share and how much of a run is hand-made.
- **Two ways a room rolls**, picked per room (ROLL BY):
  - **SLOTS**: each slot rolls on its own from its pool (cells with a weight and a turn: ANY or a set one).
  - **SETS**: the room keeps whole sets of cells, e.g. `[ . ] [ . ] [ / ]` or `[ . ] [ , ] [ 0 ]`, and one set rolls by
    weight, so cells that belong together stay together.
- **TURNS per room**: AS DRAWN, or TURN + MIRROR (the room may come out turned or mirrored, like the old roll).
- **DRAFT / LIVE** per room: a draft is saved but never rolls. A cell can be set **IN THE ROLL: NO** so it only appears in
  your rooms. The CELLS tab lists where each cell is used and filters ALL / MINE / UNUSED (the same chips as the room picker).
- The ROOMS tab replaces ROOM VIEW (ROLL, a strip of next rolls, TEST).
- **Grid Core editor gets half walls**: the THICK 50 / THIN 25 wall option the Cell Editor has.

## Cell pile (owner Dec 3, after trying steps 2-4)

- **Every cell you make is a real cell in the pile** (`CellLayout.Made`, listed first under MINE): NEW, AS NEW, ROLL, REMIX and
  IMPORT all add one (`CellLayoutEdits.AddNew`, `CellLayouts.Add`), usable in any room's slots at once. A new cell starts
  ROOMS ONLY (retired Dec 4 with the old roll, Docs/RoomTiers.md). SAVE writes it to CellLayoutEdits.txt and, in the Unity editor, into `CellLayouts.cs` as a
  new last entry of `All` (`LayoutFold.AppendCell`). The old "templates for Claude to add" (CellTemplateRequests.txt)
  are gone; **COPY CODE** (THIS LAYOUT) copies a cell as its exact code entry to paste to Claude instead. DELETE removes a new cell of yours; a saved one stays (it is in the code).
- **Rolls and edits never overwrite**: ROLL makes a new cell (rolled over while you haven't touched it), REMIX a new "<name> remix",
  **AS NEW** keeps the open cell as you have it now as a new cell and leaves the original as saved.
- **From a room**: a pool row's thumbnail (or EDIT CELL) opens the cell; AS NEW then also puts the new cell in that room's slot.
- **The room picker** shows the whole pile as thumbnails with a search and ALL / MINE / UNUSED chips; a click puts a cell in the
  slot's pool or takes it out (gold frame and dot: in the pool).
- A new cell's name can change until it's saved into the code (your rooms follow it); DELETE drops a new one outright.

## Whole rooms (owner Dec 3: built)

Load a blank room shape and design it as a whole. Decisions: **split into cells** (SAVE TO ROOM cuts the drawing at the cell lines into
cells "<Room> A", "B"... (yours, rooms only), which become one **SET** of the room; a room can hold several whole drawings, one per set;
a set's cell used nowhere else is drawn over in place), **bridge seams** (a wall, box pit, slow field or spike plate cut at a seam is joined over the half-square
gutter in the built room: `CellPlan.Seams`, `CellLayouts.AddBridges`, `RoomTraps.AddPlateBridges`), **every tool** on the whole canvas. The canvas is the shape's cells
at 600 each (the gutter isn't drawn); a cut cell keeps `CellLayout.Seams` (its sides open onto the room's other cells), so its door-lane,
doorway and edge rules skip those sides. Each cell still needs its own sleeper, trap and loot spot. Entry: CELLS list WHOLE ROOM (shape
picker), ROOMS tab DRAW NEW (under the list) / EDIT AS ONE (on the room) (a room's set, or a SLOTS room's first cells: SAVE adds it as a set). Code: `Core/RoomWhole.cs`,
`Game/RoomWholeUi.cs`; suite `roomwhole`. The Cell Editor artifact has the same mode.

## Trap odds squares (owner Dec 3)

A set trap that rolls: the **TRAP ODDS** tool (U, under ROLLED SLOTS) drags out an area of whole squares with a chance for each
of spike plate, slow field and turret (steps of 10%, at most 100% together; the rest is empty). Saved as the set-trap row
`9,x,y,w,h,beat,spike%,slow%,turret%` (`CellLayout.TrapOdds`, folded to `Odds(...)`); `RoomTraps.RollOdds` rolls it once per
room from the cell's place, so every machine agrees (no network data). A turret rolled there stands free in the middle of the area.

## Drawing speed-ups: decisions

- **All four speed-ups**, built one step at a time: symmetry painting, ROLL / REMIX, select + copy/paste + stamps,
  batch text + contact sheet.
- **One transform helper for everything**: mirror X, mirror Y and quarter turns of any wall, pit, slot, set trap, chest
  or enemy in the 600 frame live in Core (`CellLayoutEdits.Mirror`/`Turn` per thing), so symmetry painting, stamps,
  REMIX and the existing MIRROR / TURN buttons share one code path, and suite `celllayouts` tests it once.
- **The problem check is the generator's judge**: ROLL and REMIX only offer layouts with no problems; batch import flags
  problems on each card instead of refusing it.
- Everything stays on the existing grid: walls on the 50 grid (25 thin), set traps and plates on whole floor squares.
- No wire change: layouts are already data in `CellLayouts.cs`; no protocol bump expected.

## Steps: hand-made rooms

R1. **Rooms in data and the roll** (Core, no Unity): `RoomDesign` (shape, mode SLOTS/SETS, slot pools or sets, weight,
    turns, status), `RoomDesigns` per shape with the YOURS % share, the roll in `CellLayouts.Plans` (seeded as today, so
    no wire data), `RoomDesignEdits.txt` folded into code like cells; cell IN THE ROLL flag. Suite `roomdesigns`.
R2. **ROOMS tab, SLOTS mode**: shapes list with shares, rooms list (NEW / DUPLICATE / DELETE), the room canvas, a slot's
    pool (cell, weight, turn), THIS ROOM (weight, chest, turns, status), the YOURS % slider, ROLL + next rolls, TEST.
R3. **SETS mode**: the sets list (cells per slot, weight), pick a slot's cell, + NEW SET, Ctrl+D.
R4. **CELLS tab extras**: USED IN, IN THE ROLL, the ALL / MINE / UNUSED filters, the hand-made share in the header.
R5. **Grid Core half walls**: THICK 50 / THIN 25 in the core editor's tool options, as in the Cell Editor.

## Steps: drawing speed-ups

1. **Symmetry painting.** A SYMMETRY chip row above the canvas: OFF, X, Y, X+Y (4-way), TURN (4-way rotational). While
   on, every place, drag, move and erase is copied to its mirror spots live (a dashed guide line or cross on the canvas;
   a thing on the axis isn't doubled). Hotkey M cycles it. Kept per session (PlayerPrefs `ced_sym`).
   Preview `CEDSYM=3 shot.sh x celled`.
2. **Select many, copy/paste, stamps.** SELECT drags a box to pick everything inside (Shift adds); move, delete, Ctrl+C /
   Ctrl+V (pastes at the mouse, follows symmetry), Ctrl+D duplicates. STAMP saves the selection with a name to
   `CellStamps.txt` (beside CellLayoutEdits.txt); a STAMPS tool tile opens the list with thumbnails, click to drop one,
   R turns it, F flips it. Starts with a few built-in stamps cut from today's layouts (pillar pair, alcove, corner nook,
   barricade line).
3. **ROLL / REMIX.** ROLL builds a fresh layout from a seed: pick a symmetry, scatter wall motifs (pillars, bars, L's,
   alcoves, the stamps from step 2) in one quadrant or half, mirror them, then add sleepers, a trap slot or two and loot,
   and reroll until the problem check is clean (a cap of tries; open floor and a minimum walkable share kept). Knobs:
   DENSITY (open / medium / dense), STYLE (open / room-like), PITS on or off. REMIX nudges the current layout: moves,
   resizes or swaps a few walls, keeps its symmetry, again problem-free. Both land as an undoable edit, and the seed shows
   so a good one can be found again. Logic in `Core/CellGen.cs` (no Unity), tested in suite `cellgen` (100 seeds: every
   roll problem-free, same seed same layout).
4. **Batch text + contact sheet.** A plain text format, one 12 x 12 floor square grid per cell (`#` wall, `o` pit, `s`
   sleeper, `t` trap slot, `$` loot, `S`/`W`/`T`/`L` set traps, `e` enemy, `c` chest, `.` floor) with a name line, in
   `Docs/CellDrafts/*.txt`. `Tools/CellEdits/sheet.sh <file>` renders every draft in it as a contact sheet PNG (real draw
   code, problems ringed). An IMPORT button in the editor turns the drafts you pick into
   cells of the pile, as NEW does. This is also how I can hand you 10-20 drafts at once from a
   one-line description ("tight corridors, two pits, a turret nest").

## Audit fixes (owner Dec 8: "do it all")

Built: closing keeps unsaved cells (UNSAVED tag); a click that moves nothing adds no UNDO step; Esc cancels a drag; canvas zoom
and pan (cells, whole rooms, the Grid Core); a hover ring on what a click picks up; Ctrl+X / Ctrl+A; the EDITED check cached
(0.65 ms a GUI event at 7 cells, 3.3 ms at 60, before: one line now); ARENAS SELECT, copy / paste, VIEW layers and tool keys that
don't clash with CELLS. Check: `Tools/Preview/cedcheck.sh`. The leftovers, built the same day ("do the leftovers"): SELECT on the
Hunt Hub's plan (`Game/HubSelect.cs`), zoom on a boss arena's frame (its side handles wait while zoomed), mirrored move / erase
(`Game/CellEditorMirror.cs`: a thing's twins are the things sitting exactly where its mirrored copies would), the list's
scrollbar, settings remembered between launches (`Game/CellEditorPrefs.cs`, PlayerPrefs `ced_prefs`).

## Open

- Weights: should a new layout also get a roll weight / which piece kinds it can appear in? Not in these steps.
