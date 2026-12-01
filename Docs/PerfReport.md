# Performance report

**Status: built (Dec 2026).** A capture-and-report tool for someone else's PC (owner's request: "a dev-tool my friend
can use to create a comprehensive report for his game performance"). Player-facing reference: README → *Playing with a
friend* → *Performance report (F3)*.

## How it works

| Piece | Where |
| --- | --- |
| F3 start / stop, REC pill, save + open | `Game/PerfReportUi.cs` (`PerfUpdateBegin`, `PerfStop`, `DrawPerfRecorder`) |
| CPU split per frame | Stopwatch timers: `FixedUpdate` (network poll + `Game.FixedStep` = simulation), `Update`, `OnGUI`; "other" = frame - those (Unity rendering, GPU, v-sync wait) |
| Frame alignment | `Update` records the frame that just ended: its dt, the previous frame's fixed steps, update and OnGUI times |
| GC and memory | `GC.CollectionCount(0)` changing marks a frame; `GC.GetTotalMemory(false)` (managed heap only) |
| Load | `Game.PerfLoadNow` (enemies, all and enemy shots, minions, effects, players, wave, state, live boss) |
| Marks | `PerfRecorder.NoteEvents`: wave starts, a boss arriving, a bullet storm (450+ enemy shots), game over / victory |
| The page | `PerfRecorder.Html`: inline CSS and SVG, no scripts or fetches, light/dark by system setting |
| Saved to | `Application.persistentDataPath/PerfReports/perf-yyyyMMdd-HHmmss.html` |

Limits: up to 1,000,000 frames (it stops itself and saves). Hitch = a frame over 50 ms.

## Checking it

- `Tools/SimTest/run.sh 1 1 perf`; `PERF_HTML=/path/x.html` writes the made-up capture's page to look at.

## Ideas not built

- Raw CSV/JSON export, and comparing two captures.
- Custom timing scopes (e.g. per-system `Begin/End`) for finer splits than sim / update / UI.
- GPU time (needs `FrameTimingManager`, off by default in builds).
