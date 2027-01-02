# Workflow details

Status: current. The steps behind the one-line rules in `CLAUDE.md`. Open only the section your task has reached.

## Opening the PR

1. `git fetch origin main && git merge origin/main`, then rerun `Tools/CompileCheck/check.sh` only (CI runs the suites),
   plus the suites if the merge touched `Core/` files you changed.
   A branch from before Jan 2, 2027 (the short docs) clashes in `README.md`, `CODEMAP.md` and `HANDOFF.md`: take main's version
   (`git checkout origin/main -- README.md CODEMAP.md HANDOFF.md`), then give
   each new file its short line in `Docs/CodeMap/` and each new preview tool one in `Docs/PreviewTools.md`.
   A branch from before `Entities.cs` and `Game.cs` were split (Jan 2, 2027) clashes there: take main's version of both, then put your own changed lines
   (`git diff $(git merge-base HEAD origin/main) HEAD -- Assets/Scripts/Core/Entities.cs Assets/Scripts/Core/Game.cs`) into the file in `Core/Match/` that holds that code now.
2. Push, open the PR to `main`, `subscribe_pr_activity` and end the turn. GitHub refuses `enable_pr_auto_merge` while the
   checks are still running ("unstable status"); that is not a failure.
3. When the checks pass, enable auto-merge. The merge queue runs `.github/workflows/checks.yml` and merges one PR at a
   time. Report a PR as queued only once auto-merge is on.
4. If GitHub refuses auto-merge with "clean status" once every check passed (nothing left to wait on), squash-merge the PR
   directly (owner OK, Dec 2).
5. A check that fails is a real bug: find the cause in its log and fix it. Never re-run until green, skip or loosen a test.

## Bumping the protocol

Only when a network message or snapshot layout changes (a field read or written). New ids and cards need no bump:
`Session.IdsHash`, sent with Hello, tells builds with different ones apart.

1. Raise `Session.ProtocolVersion` (`Core/Session.cs`) and add a line for the number at the top of `Docs/ProtocolHistory.md`.
2. `PROTOCOL=update Tools/SimTest/run.sh 1 1 protocol` (the `protocol` suite fails on a wire read/write change without a bump).

## Adding an id

The growing id lists (`AbilityId`, `EnemyType`, `FxKind`, `MinionKind`, `Sfx`, `WeaponId`, `ZoneKind`) are kept in name
order, one per line, so parallel sessions don't clash. Add the id anywhere and run `python3 Tools/Ids/ids.py --fix` (CI
checks the order). Their tables of definitions are keyed by id (`[ZoneKind.X] = ...`, `IdTable.Of`), so a new definition
can sit beside its relatives. Other enums still take new values at the end.

## Offering visual choices

- **Words first** (owner's rule, Jan 2 2027: two full mockups a rework cost too much usage). Read only enough code to know what
  the thing does now, then offer two clearly different ideas in `AskUserQuestion`, saying what the player would see and do.
  Mock up only the picked one. If neither fits, offer two new ideas in words; if the mockup misses, change it or go
  back to the other idea as they say. Make several mockups only when they ask for them.
- Options are `Tools/Preview` renders of the real draw code (`shot.sh`), not hand-built HTML mockups: those use browser
  effects (blur, glow, fonts, free layout) that `Ui.cs`/`DevKit.cs` can't reproduce, so the result in Unity looks
  different. Use an HTML mockup only for layout ideas with no existing widget, and say that it's approximate.
- Show them on an artifact pick page built with `Tools/PickPage` (its README), not by hand; combo weapons get its chain
  builder. One card per option with its PNG (uploaded with `asset: true`). Also send the PNGs with `SendUserFile`.
- Every artifact with options (mockups, render galleries, plans) by default lets the owner comment on it (`comments`
  capability, composer on each option) and pick options with a note saved in the page's `db` (one doc per option:
  pick + note). Read the picks back with `ArtifactData` instead of asking them to retype them.

## Tests

- A new suite only needs its `Test(...)` line in `Tools/SimTest/Program.cs`: CI runs every suite `FeatureTests` doesn't
  cover in its extras job (`Tools/SimTest/ci_coverage.py --extras` works the list out), so there's no list to edit.
- Tests talk over an in-memory network (`NetPeer.Loopback`): a message is there on the receiver's next `Poll`, so don't
  add `Thread.Sleep` waits for the network (`SIMTEST_TCP=1` runs real TCP).
- Mono missing: `apt-get update && apt-get install -y mono-mcs mono-runtime libmono-system-core4.0-cil`.
- If the game uses a Unity member the stubs lack, add it to `Tools/Preview/Stubs.cs` (the compile check, previews,
  RenderCheck and SoundCheck all build against it).
