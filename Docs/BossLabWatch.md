# Boss Lab in Unity: watch bots fight any boss

Status: **all 5 steps built** (December 2026): `Game/BossLabUi.cs`, `Game/BossLabLook.cs`, `Core/BossLabRecord.cs`,
`Core/BotDebug.cs`; README "Boss Lab (watch bots fight any boss)". Decisions made with the owner (December 2026).

## Goal

Pick any boss (no tier or schedule ties), press START and watch 1-3 bots fight it straight away, jump into any
bot's body and back at any time, and see why they fail: a debug overlay, a stats card, graphs and heatmaps.

The core already exists: `Core/BossLab.cs` runs a boss fight on the real game (host + bot clients over the
local network, upgrades for the wave, score keeping); today only the command line uses it (`run.sh 1 1 lab`,
`botbench`, the balance grid). This plan gives it a Unity front end.

## Decisions

- **Any boss, any strength.** The boss list is the ten bosses; strength defaults to the boss's own Quick Play
  wave (its usual tier) with a WAVE field to override it (builds and boss health follow the wave).
  `BossLab.Quick` + `QuickBoss` already decouple the boss from the schedule.
- **Seats:** 1-3, each a role / class / weapon / ability, plus bot skill (Casual, Good, Expert) and style.
- **Free control:** every seat starts as a bot; you can **take over any seat at any time and hand it back**.
- **Speed control:** pause, ½×, 1×, 2×, 4× (and a one-step key while paused).
- **Stats card:** win / loss / time-out, fight time, per bot: boss damage, DPS, damage taken by source, downs,
  healing, abilities used.
- **Bot debug overlay:** each bot's plan drawn in the arena.
- **Graphs and heatmaps.**
- **Main-menu shortcut** as well as the F1 dock.

## Steps

1. **Setup screen and start.** `Game/BossLabUi.cs`: a CRT panel (DevKit widgets) from the main menu (BOSS LAB)
   and F1 > LABS: the boss list with each boss's live model in a scope, WAVE, seats (role / class / weapon /
   ability cards), skill, START. START runs `BossLab.Start` on the game's own session and drops into the boss
   fight with no lobby and no waves before it. In the fight: **R** restarts the same setup, **Esc** ends it and
   goes back to the setup. Lab fights stay unrecorded (`Game.Unrecorded`).
2. **Watch and take over.** Unity draws one session at a time, so the lab keeps every seat's `Session` in
   process and the view follows the **focused seat** (1 / 2 / 3 or Tab). **T** takes control: that seat's
   `Game.Bot` goes off and your input goes to its `FixedStep`; **T** again hands it back to its bot. The HUD,
   ability bar and camera draw from the focused seat's session (a client gets the full snapshot, so its view is
   complete). A small seat strip shows who's a bot, who's you, health and downs.
3. **Speed control.** Pause / ½× / 1× / 2× / 4× in the lab bar (keys `[` `]`, Space pauses, `.` steps): the lab
   runs that many fixed steps per frame for host and clients alike, so the network stays in step.
4. **Bot debug overlay.** `BotBrain` fills a per-bot debug record each step (already partly there:
   `BotDanger`): the danger grid it scored, the step it picked, its target and lead point, a planned dodge /
   parry / sprint, the boss read it's acting on (Warden gate pick, laser, stomp ring...) and its reason line.
   `Game/BossLabOverlay.cs` draws it for the focused seat (or all seats, switch); a hover tooltip names the read.
5. **Stats card, graphs and heatmaps.** The lab samples every 0.25 s: boss health, each bot's health, DPS
   and danger, and each bot's position, hits taken and downs. Shown live in a Tab panel and on the end card:
   - **Graphs:** boss health over time, team health, rolling DPS per bot, with marks for downs and boss phases.
   - **Heatmaps** over the arena: where bots stood, where they were hit (by source) and where they went down.
   - **Batch mode:** RUN ×N plays N fights back to back at top speed (no drawing) and sums the heatmaps and
     win rate, so one bad fight doesn't mislead.

Each step: code, a sim test where the logic is Core (`run.sh 1 1 lab` grows a `labwatch` suite for take-over
and speed), `Tools/Preview` shots of the new screens, README "Testing tricks", CODEMAP lines.

## As built

- Keys differ from the plan where the game already uses them: **PgUp / PgDn** watch another seat, **F10** take over /
  hand back, **-** / **=** speed, **Backspace** pause, **.** one step, **End** heatmap, **Insert** graphs, **Del** debug,
  **Home** restart, **Esc** back to the setup. Everything is also a key on the lab bar.
- The fight is the boss's Quick Play fight (its own adds and faction as there); the seats talk over the in-memory network
  (`NetPeer.Loopback`) for the lab's lifetime.
- Heatmaps use 40 px world cells (`LabHeat.Cell`); a batch keeps up to 60000 marks a list.

## Open ideas

- Export a batch's numbers to a file (CSV) as well as the screen.
- Boss phase marks on the graphs (today: downs only).
