# Vector Sector: Arena

A 1-3 player co-op top-down bullet hell in **Unity 6** (`6000.6.7f1`, Unity 6.6). The game logic is plain C# in
`Assets/Scripts/Core/` (namespace `Arena`, no Unity), and the Unity front end is in `Assets/Scripts/Game/`. There's
no Unity in the cloud container: check changes with the tools below.

## Where to look (read only what the task needs)

- `Docs/Glossary.md`: the one word for each thing (classes, runs, places, boss phases, upgrade cards) and the rule
  that code ids match in-game names. Use its words in code, docs and replies.
- `CODEMAP.md`: **start here**. One line per source file grouped by system, plus a "Where to look for..." table.
  It's the one file map to keep up to date: give every new source file a line there (`Tools/CodeMap/check.py`, run by CI,
  fails on a missing, duplicated or deleted file).
- `HANDOFF.md`: §1 the game in one page · §2 key mechanisms (networking, snapshots, ...) and "Adding a class" ·
  §3 every test and preview tool · §6 open ideas from the code audits.
- `README.md`: player-facing reference for every weapon, ability, enemy, boss, mode and control. Use `grep -n '^## '
  README.md` to jump to a section.
- `Docs/History.md`: background only (finished to-do entries, the audit notes, the old changelog); `git log` usually
  does. `Docs/CodeNotes.md`: older, detailed per-file notes, no longer maintained.
- `Docs/*.md`: design docs (Paths, Approaches, BossHuntsAndPerks, ZombieInfection, ...); each starts with its status.
- Big generated or reference files are in `.ignore` (`Docs/Reference/`, History, `*.Generated.cs`), so a
  repo-wide search skips them. Search them by naming the path.

## Rules

- Work and push on the session's branch, then **open a PR to `main` and enable auto-merge** as the last step
  (`enable_pr_auto_merge`); the GitHub merge queue runs `.github/workflows/checks.yml` and merges one PR at a time,
  so never push to `main` directly. Before opening it, `git fetch origin main && git merge origin/main`; rerun
  `Tools/CompileCheck/check.sh` only (CI runs the suites), plus the suites if the merge touched `Core/` files you
  changed. Commit messages end with the session's attribution lines; no model ids in commits.
- **Auto-merge waits for CI**: GitHub refuses `enable_pr_auto_merge` while the checks are still running ("unstable
  status"); that is not a failure. Right after opening the PR, `subscribe_pr_activity` and end the turn; when the
  checks pass, enable auto-merge. A check that fails is a real bug: find the cause in its log and fix it (never
  re-run until green, skip or loosen a test). Report a PR as queued only once auto-merge is on. If GitHub refuses
  auto-merge with "clean status" once every check passed (nothing left to wait on), squash-merge the PR directly (owner OK, Dec 2).
- Do the whole job: code, tests, README, a `CODEMAP.md` line for new files, then commit, push and open the auto-merge PR. End with a
  short report that names the protocol version and what's next.
- The **very last line** of every session's final message is `Branch used: <branch>`, e.g. `Branch used: claude/xyz (PR #n, auto-merge on)` or
  `Branch used: claude/xyz (not merged to main)`, so the owner knows whether it's queued.
- **Bump `Session.ProtocolVersion`** (`Core/Session.cs`) only when a network message or snapshot layout changes (a field
  read or written). Add a line for the new number at the top of `Docs/ProtocolHistory.md`, then `PROTOCOL=update
  Tools/SimTest/run.sh 1 1 protocol` (the `protocol` suite fails on a wire read/write change without a bump). New ids
  and cards need no bump: `Session.IdsHash`, sent with Hello, tells builds with different ones apart.
- **Ids in name order:** the growing id lists (`AbilityId`, `EnemyType`, `FxKind`, `MinionKind`, `Sfx`, `WeaponId`,
  `ZoneKind`) are kept in name order, one per line, so parallel sessions don't clash; add a new id anywhere and run
  `python3 Tools/Ids/ids.py --fix` (CI checks the order). Their tables of definitions are keyed by id (`[ZoneKind.X] = ...`,
  `IdTable.Of`), so a new definition can sit beside its relatives. Other enums still take new values at the end.
- Ask every question to the owner through the in-chat question box (`AskUserQuestion`), never as plain text or an artifact form. Batch related questions into one box. Ask before deleting code.
- The Bestiary, Armory and Field guide are gone and retired (the owner will regenerate them later): don't recreate, update or mention them in code, docs, tests or reports.
- **First person is retired** (owner, Dec 24): its code (`Game/Views/FirstPerson/`) stays but nothing opens it. Build and preview for the 3D view only; no fixes, features or previews for first person.
- **Top-down (2D) is retired for now** (owner, Dec 29; to come back later): the F8 view and the flat main menu are hidden by `Flat2D`
  (`Game/Views/ViewMode.cs`), their code stays. Build and preview new looks and moves for the 3D view only.
- **3D models go through the kit** (between `MsBegin` and `MsEnd`: `BmDraw`, `FigureDraw`, `MsBlob`, ...), so the graphics card poses and lights them
  (`Docs/ViewGpu.md`, "A new model"); `Tools/Models/check.py`, run by CI, fails on one that doesn't.
- New UI uses `DevKit.cs`'s CRT widgets (`DkKey`, `DkSwitch`, `DkField`, `DkSub`, `DkPanel`, `DkTitle`, ...); `Ui.cs` holds drawing primitives only.
  Colours: `CrtStyle` is the one palette (`Gold`, `Danger`, `Ink`, ...); `ColorX` has `WithAlpha`/`ScaleAlpha`/`ToColor`.
- **Keep the session title current** with `set_session_title`: a short task name plus the current phase in
  brackets, updated as the phase changes, e.g. "Implement Lancer class (thinking)" → "(planning)" → "(coding)" →
  "(testing)" → "(merging)" → "(done)".
- There is no to-do file. The owner tries every change in Unity and reports bugs as they find them: never ask or
  remind them to check or test anything in Unity, and leave "check in Unity" lines out of reports.
- **Screenshot first** for visual changes: send the before/after PNG from `Tools/Preview` (`SendUserFile`) instead
  of describing the look in words.
- **Final report format**: bullets only, no prose, each a one-line description: **Changed** (what, per system),
  **Protocol** (version), **Next** (what's left or proposed). Last line is `Branch used: ...`.
- **Tidy sessions**: tag sessions by system (weapons, bosses, UI, ...) with `set_session_tags`. Before archiving one
  (`archive_session`), always ask the owner through `AskUserQuestion`; never archive on your own.
- **Cheaper replies**: keep long tool output out of the chat. Report test and build results as one pass/fail line
  (plus the failing lines if any), and read only the file ranges the task needs.

## How the owner works

- Requests are short and outcome-focused ("make the lance a rectangle", "do 1, 2"). Implement them fully.
- They play-test in Unity and send **screenshots**. Analyses give concrete numbers and a short list of proposed fixes,
  then ask which to do.
- They want things to look **polished** ("make it really nice"), with live previews over names.
- For visual choices, offer options to choose from as **`Tools/Preview` renders of the real draw code** (`shot.sh`),
  shown on an **artifact pick page**: one card per option with its PNG (uploaded with `asset: true`), a comment composer
  and a pick-with-note (rule below); also send the PNGs with `SendUserFile`. Not hand-built HTML mockups: those use browser effects (blur, glow, fonts, free layout) that
  `Ui.cs`/`DevKit.cs` can't reproduce, so the result in Unity looks different. Use an HTML mockup only for layout
  ideas with no existing widget, and say that it's approximate.
  Build pick pages with `Tools/PickPage` (its README), not by hand; combo weapons get its chain builder.
- **Every artifact with options** (mockups, render galleries, plans) by default lets the owner **comment** on it
  (`comments` capability, composer on each option) and **pick options with a note** saved in the page's `db`
  (one doc per option: pick + note). Read the picks back with `ArtifactData` instead of asking them to retype them.
  Questions outside an artifact still go through `AskUserQuestion`.
- For big features, **plan first** in a design doc with their decisions (e.g. `Docs/Paths.md`), then build one step
  at a time when they say "start on step N": code, tests, previews, README and doc status, push, short report.

## Checking changes

**Run only the relevant suites** before committing: the single-system suites for what you changed (`run.sh list`),
plus core/features only when shared `Core/` code changed. The merge queue runs every suite, so leave the full run to it.
A **new suite** only needs its `Test(...)` line in `Tools/SimTest/Program.cs`: CI runs every suite `FeatureTests` doesn't
cover in its extras job (`Tools/SimTest/ci_coverage.py --extras` works the list out), so there's no list to edit. Tests talk over an in-memory network (`NetPeer.Loopback`): a message is there
on the receiver's next `Poll`, so don't add `Thread.Sleep` waits for the network (`SIMTEST_TCP=1` runs real TCP).

Mono may be missing: `apt-get update && apt-get install -y mono-mcs mono-runtime libmono-system-core4.0-cil`.

```bash
Tools/CompileCheck/check.sh            # fast compile with Unity stubs (-W: fail on any warning, as CI does)
Tools/SimTest/run.sh                   # core suite (defaults; `run.sh 1 1 core` is too short)
Tools/SimTest/run.sh 1 30 features     # feature suite
Tools/SimTest/run.sh list              # every suite (single systems: parry, knight, bosses, warden, ...)
Tools/RenderCheck/check.sh [git-ref]   # IDENTICAL = drawing unchanged (use for render refactors)
Tools/Preview/shot.sh <name> <mode>    # PNG screenshot without Unity, to Tools/Preview/out/
Tools/Preview/uishots.sh [-r git-ref]  # every UI screen + contact sheet; -r: what changed since that commit
```

If the game uses a Unity member the stubs lack, add it to `Tools/Preview/Stubs.cs` (the compile check, previews,
RenderCheck and SoundCheck all build against it).
