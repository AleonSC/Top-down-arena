# Vector Sector: Arena

A 1-3 player co-op top-down bullet hell in **Unity 6** (`6000.6.7f1`). Game logic is plain C# in `Assets/Scripts/Core/`
(namespace `Arena`, no Unity); the Unity front end is `Assets/Scripts/Game/`. No Unity in the cloud container.

## Where to look (read only what the task needs)

- **Find a file:** `grep -rn "<name>" Docs/CodeMap` (one short line per source file, a part per system), or the "Where to look for..."
  table in `CODEMAP.md`. Every new source file gets a line of at most 200 characters in its part (CI checks).
- `Docs/Glossary.md`: the one word for each thing; code ids match in-game names. Use its words in code, docs and replies.
- `HANDOFF.md`: §1 the game in one page · §2 key mechanisms, "Adding a class" · §4 open ideas.
- `Docs/Testing.md`, `Docs/PreviewTools.md`: every suite, check and preview tool, one line each: grep for the weapon, boss or tool.
- `README.md`: a short player's page. Numbers: `Docs/Reference.md` (generated; grep it).
- `Docs/Workflow.md`: the steps for a PR, protocol bump, new id, visual choices or new test. Open that section when you get there.
- **Keep docs small, they cost every session tokens:** grep for the lines you need, never read a doc over 20 KB whole. Edit `README.md` only when a
  control, mode, class, or how to set up or join changes: never for a rework, a number, a look or a fix.
- `Docs/*.md`: design docs, each starting with its status. Background only: `Docs/History.md`, `Docs/CodeNotes.md`.
- `.ignore` hides big files from searches (`Docs/Reference/`, History, `*.Generated.cs`): name the path to search them.

## Rules

- Do the whole job: code, tests, a code map line for a new file, commit, push, then **open a PR to `main` with auto-merge**
  (`Docs/Workflow.md`, "Opening the PR"; auto-merge only goes on after the checks pass). Never push to `main`. A failed
  check is a real bug: fix it, never re-run until green, skip or loosen a test. Commits end with the session's
  attribution lines; no model ids.
- **Protocol:** bump `Session.ProtocolVersion` only when a message or snapshot field read or written changes (Workflow).
- **Ids:** after adding one to a growing id list, run `python3 Tools/Ids/ids.py --fix`. Other enums: new values at the end.
- Ask the owner only through `AskUserQuestion`, related questions in one box. Ask before deleting code.
- **Retired, don't build, fix, preview or mention:** the Turnkey enemy (`EnemyDef.Retired`, its code stays); the Bestiary, Armory and Field guide (gone); first person
  (`Game/Views/FirstPerson/`) and top-down 2D (`Flat2D`, back later), whose code stays. New looks and moves are for the 3D view only.
- **3D models are made in Blender**, by scripts run there without a window (`Tools/Blender/`, `build.sh <model>`): heroes, weapons, bosses and their
  arenas, enemy factions, what abilities call in, traps (`Docs/BlenderModels.md`, "How it works"). Game code poses and lights them; the figures built in code are
  only the old fallback. Each build also saves a `.blend` (`Tools/Blender/Models/`, the arenas' in `Arenas/`; a boss's model or moves: `<Boss>Moves.blend` too):
  commit both, and bring the owner's hand edits in a `.blend` into the script before building. Make a new model in Blender, and never tell the owner that models are built in code.
- **Drawing a model goes through the kit** (between `MsBegin` and `MsEnd`: `BmDraw`, `FigureDraw`, `MsBlob`, ...): `Docs/ViewGpu.md`,
  "A new model"; `Tools/Models/check.py` (CI) fails on one that doesn't.
- New UI uses `DevKit.cs`'s CRT widgets (`DkKey`, `DkSwitch`, `DkPanel`, ...); `Ui.cs` holds drawing primitives only.
  Colours: `CrtStyle` is the one palette; `ColorX` has `WithAlpha`/`ScaleAlpha`/`ToColor`.
- **Session title:** `set_session_title` twice only, a short task name at the start, e.g. "Lancer class (working)", and
  "(done)" at the end. Tag the session by system (`set_session_tags`). Archive only after asking through `AskUserQuestion`.
- **Reworking a weapon, move or cast in 3D:** keep its hands, arms and weapon out of the player's own body, and no elbow snapping over in a frame:
  `Tools/Preview/arms.sh <WeaponId>` (`Docs/BlenderModels.md`, "Arms and the body").
- **Reworking an Arcanist or Engineer weapon:** balance its damage too, unasked: `Docs/WeaponDamageAudit.md`, "Balancing a reworked weapon".
- No to-do file. The owner tries every change in Unity: never ask or remind them to, in reports or elsewhere.
- **Screenshots:** before/after PNG from `Tools/Preview` (`SendUserFile`) only for big visual changes (a new or reworked
  model, move, effect or screen) or when asked. Small tweaks (a number, colour, size or text): skip it, say what changed.
- **Cheap replies:** no long tool output in chat; test and build results as one pass/fail line plus failing lines.
- **Final report:** one-line bullets, no prose: **Changed** (per system), **Protocol** (version), **Next** (left or
  proposed). The **very last line** is `Branch used: <branch> (PR #n, auto-merge on)` or `Branch used: <branch> (not merged to main)`.

## How the owner works

- Requests are short and outcome-focused ("make the lance a rectangle", "do 1, 2"). Implement them fully and polished.
- They play-test in Unity and send **screenshots**. Analyses give concrete numbers and a short list of proposed fixes,
  then ask which to do.
- **Words first, then one mockup**, for any rework or new look: before any mockup code, offer **two ideas** in `AskUserQuestion`, one or two
  plain lines each on what they would see; mock up **only the one they pick** (Workflow, "Offering visual choices").
- They judge looks from live previews: real `Tools/Preview` renders on a pick page. Every artifact with options
  (plans too) takes comments and picks (Workflow, "Offering visual choices").
- **Cheap mockups**, unless they ask otherwise: full, rich moves and effects, but no fine polish (shading,
  small timing, tiny clipping) until they approve it; check each round on **one contact sheet**,
  opening a single frame only to chase a fault.
- Big features: **plan first** in a design doc with their decisions (e.g. `Docs/Paths.md`), then one step at a time when
  they say "start on step N": code, tests, previews and doc status, push, short report.

## Checking changes

**Run only the relevant suites**: the single-system ones for what you changed, plus core/features only when shared
`Core/` code changed. The merge queue runs them all. Mono or a Unity stub missing, or a new suite: Workflow, "Tests".

```bash
Tools/CompileCheck/check.sh            # fast compile with Unity stubs (-W: fail on any warning, as CI does)
Tools/CompileCheck/check.sh -r         # same with Unity's own compiler (slower, stricter; CI runs it)
Tools/SimTest/run.sh list              # every suite (parry, knight, bosses, ...); run one: run.sh 1 1 <suite>
Tools/SimTest/run.sh                   # core suite (defaults; `run.sh 1 1 core` is too short)
Tools/SimTest/run.sh 1 30 features     # feature suite
Tools/RenderCheck/check.sh [git-ref]   # IDENTICAL = drawing unchanged (use for render refactors)
Tools/Preview/shot.sh <name> <mode>    # PNG screenshot without Unity, to Tools/Preview/out/
Tools/Preview/uishots.sh [-r git-ref]  # every UI screen + contact sheet; -r: what changed since that commit
```
