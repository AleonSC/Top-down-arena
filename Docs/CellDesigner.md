# Cell Designer speed-ups

Status: **planned** (Dec 3, 2026; owner picked all four ideas the same day). Nothing built yet. Builds on the Cell Editor
(`Game/CellEditorUi.cs`, `Game/CellEditorPanels.cs`, `Core/CellLayoutEdits.cs`) and its problem check
(`CellLayoutEdits.ProblemsAt`). Goal: turn out new cell layouts fast instead of drawing each wall by hand.

## Decisions

- **All four speed-ups**, built one step at a time: symmetry painting, ROLL / REMIX, select + copy/paste + stamps,
  batch text + contact sheet.
- **One transform helper for everything**: mirror X, mirror Y and quarter turns of any wall, pit, slot, set trap, chest
  or enemy in the 600 frame live in Core (`CellLayoutEdits.Mirror`/`Turn` per thing), so symmetry painting, stamps,
  REMIX and the existing MIRROR / TURN buttons share one code path, and suite `celllayouts` tests it once.
- **The problem check is the generator's judge**: ROLL and REMIX only offer layouts with no problems; batch import flags
  problems on each card instead of refusing it.
- Everything stays on the existing grid: walls snap 10 (min 20), set traps and plates on whole floor squares.
- No wire change: layouts are already data in `CellLayouts.cs`; no protocol bump expected.

## Steps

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
   code, problems ringed). An IMPORT button in the editor (and `fold.py --drafts`) turns the drafts you pick into
   templates (`CellTemplateRequests`), as NEW does today. This is also how I can hand you 10-20 drafts at once from a
   one-line description ("tight corridors, two pits, a turret nest").

## Open

- Weights: should a new layout also get a roll weight / which piece kinds it can appear in? Not in these steps.
