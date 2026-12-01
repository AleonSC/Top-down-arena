# UI Editor: change any screen's layout and build your own UI in game

Status: **planned, nothing built.** Decided with the owner on Dec 1, 2026. Build one step at a time ("start on step N").
No protocol change in any step: edits are the look only, and custom actions call the same local code the real keys do.

## Decisions (owner, Dec 1)

- **In game, for any UI**: one dev tool, F1 > LABS > **UI EDITOR**, not a browser page. It edits the real draw code live.
- **Starts with the Wave cleared window** (`WaveClearedUi.cs`), then the **corner HUD**, **upgrade picker**, **shop**,
  **lobby and menus**, one screen a step.
- **Build your own UI**: boxes, panels, headers, text, keys, switches, dropdowns, fields, bars, tags, dividers, with
  formatting (size, bold, align, colour, padding).
- **Live values and actions**: text shows live values (`{wave}`, `{gold}`, ...), keys and dropdowns run a fixed list of
  actions (Ready, Open build, ...).
- **Saved into the game**: SAVE writes `UiEdits.txt`; a fold script bakes it into a generated `.cs` so every build ships it
  (like the Cell Editor).
- **Sample data** to see every case while editing (party size, statuses, awards, pieces held).

## How it works

**Tunables.** Each screen's hard-coded numbers become named values read through `UiTune` (Core, plain C#):
`UiTune.F("wc.width", 940)`, `UiTune.R("wc.tally", x, y, w, h)`, `UiTune.B("wc.tab.next.show", true)`,
`UiTune.Order("wc.tabs", "results,build,next")`. The default stays in the code; an edit overrides it by key. Keys are
`<screen>.<part>.<prop>` (`wc`, `hud`, `pick`, `shop`, `lobby`). Unknown or stale keys are ignored, never an error.

**Custom elements.** `UiDoc` holds your own elements per screen: id, kind, rect, anchor (the screen, or a named part like
`wc.box` so it moves with the window), style (font size, bold, align, colour from `CrtStyle` by name, padding, alpha),
text with live tokens, an optional action and a show-when rule. Drawn after the screen's own UI with `DevKit.cs`'s
`Dk...` widgets, so they look like the rest of the game.

**The file.** `UiEdits.txt` beside `CellLayoutEdits.txt` (project folder in the editor, `persistentDataPath` in a build),
one line per tunable or element, loaded at start. `Tools/UiEdits/fold.py` writes it into `Core/UiEdits.Generated.cs`.

## The editor (F1 > LABS > UI EDITOR)

- **Top bar**: screen dropdown, SAMPLE DATA, GRID (snap 2 / 5 / 10), UNDO / REDO, REVERT, SAVE.
- **Canvas**: the real screen drawn with sample data. Every tunable rect shows a dashed outline with handles: drag to move,
  corners to resize, arrows nudge 1 px (Shift 10). Tally columns are drag handles on the header. Alt shows the
  distances to the neighbours.
- **Left: Layers**: the screen's parts and your elements, in draw order: drag to reorder, eye to hide, lock, group.
- **Right: Inspector**: the selected thing's values (sliders and fields), the tab order list, section switches; for your
  elements also text, tokens, style, anchor, action, show-when.
- **Add**: a palette of element kinds; click one, drag its rect on the canvas. Copy / paste / duplicate, align left /
  centre / right, same width.

## Steps

1. **Tunables + the Wave cleared window.** `UiTune` and `UiEdits.txt` (load, save, round trip); every size, pad, row
   height, column and tab value in `WaveClearedUi.cs` through it; tab order and section switches (tiles, boss road, gate
   bar, countdown, award tags). The UI EDITOR screen with canvas handles, inspector, undo, REVERT, SAVE, and SAMPLE DATA
   (party 1-3, each player's status, awards, pieces held, tab, strip). Preview `UIED=wc shot.sh x uied`; test suite `uiedits`.
2. **Your own elements.** `UiDoc`, the palette (box, panel, header, text, key, switch, dropdown, field, bar, tag, divider),
   formatting, anchors, layers (order, hide, lock, group), copy / paste, align.
3. **Live values and actions.** Tokens (`{wave}`, `{gold}`, `{vectors}`, `{level}`, `{name}`, `{kills}`, `{damage}`,
   `{countdown}`, ... with formats like `{gold:n0}`), show-when rules (in the break, solo, host, holding pieces), actions
   (Ready, Open build, Auto-ready, Tab n, Minimize); dropdowns bind to a choice list.
4. **Bake into the game.** `Tools/UiEdits/fold.py` → `Core/UiEdits.Generated.cs`, CI check that the file folds.
5. **Corner HUD** (`HudModes.cs`, `HudLayout.cs`) as tunables.
6. **Upgrade picker** (`HudPicker.cs`).
7. **Shop** (`ShopUi.cs`).
8. **Lobby and menus** (lobby loadout boxes, pause, settings).
