# UI Editor: change any screen's layout and build your own UI in game

Status: **built, all eight steps** (owner: "build all", Dec 1, 2026). Code: `Core/UiTune.cs`, `Core/UiDoc.cs`, `Core/UiTokens.cs`,
`Core/UiEdits.cs`, `Game/UiTuneDraw.cs`, `Game/UiEditorUi.cs`; suite `uiedits`; preview `UIED=wc [UIEDELS=1] shot.sh x hud`.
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
one line per tunable or element, loaded at start. SAVE in the Unity editor skips the file and writes straight into
`Core/UiEdits.Generated.cs` (`UiEdits.Bake`), so builds have it; `Tools/UiEdits/fold.py` folds a file saved in a build the same way.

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
5. **Corner HUD** (`HudModes.cs`): the health, keys and wave blocks (`hud.health`, `hud.keys`, `hud.wave`), teammate and
   carry rows' spacing, key widths, words.
   Each carried row (`hud.vectors`, `hud.lives`, `hud.relic`, `hud.path`, `hud.sector`, `hud.flow`) and each teammate's row (`hud.mate1`..`3`)
   is its own part, dragged alone (its `.x` / `.y` offset from where it stacks; owner, Dec 1).
6. **Upgrade picker** (`HudPicker.cs`): the cards row (`pick.cards`: x, y, card size, gap), the title, the Reroll / Choose
   row, words.
7. **Shop** (`ShopUi.cs`): the heading, wallet, the carousel (`shop.rail`: y, card size, spacing), the category panels, the
   Done row.
8. **Lobby** (`LobbyLayout.cs`): the big screen (`lobby.body`), mode card, title, tab width.
9. **Pause and settings menus** (Dec 1, "do the next"; `MenuDrawer.cs`): the cabinet (`menu.cab`) and the window beside it
   (`menu.panel`), for the pause and the lobby's Esc menu alike.
10. **SAMPLE for every screen but the lobby**: the corner HUD, the picker (three cards, which one is picked) and the shop
   (a shelf of four) from the made-up game; the pause menu or its Settings drawn settled, never clickable.
11. **The other Esc-menu windows** (Dec 1): How to play, Records and the Quit question share `menu.cab` / `menu.panel`;
   SAMPLE shows each (MENU, SETTINGS, HOW TO, RECORDS, QUIT); show words `main`, `settings`, `howto`, `records`, `quit` put an
   element on one window (the editor applies them while editing too, so each window shows its own).

## As built

- SAMPLE draws every screen but the lobby from a made-up offline game (the lobby is LIVE: it's one key away).
- A part with a box (dashed outline) drags and resizes; a part worked out from numbers (`pick.cards`, `shop.rail`) drags by its
  `.x` / `.y` and shows its numbers under ITS VALUES; a part with a fixed height resizes sideways only.
- Elements anchor to the screen or to a part (they move with it) and draw after the screen's own UI, faded with it.
- Edits are local to each machine's look: no protocol change. Actions call the same code as the real keys.
