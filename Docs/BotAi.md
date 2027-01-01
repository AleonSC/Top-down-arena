# Bot AI overhaul

Status: **all steps and open ends built** (0-2 Nov 29, 3-14 and the open ends Nov 30, 2026; protocol 574 for step 8's `IsBot` in the snapshot). Code:
`Core/BotBrain.cs` and the `Bot*.cs` files next to it (CODEMAP "Bots, Boss Lab, lobby bots"). Open ends at the bottom.

## Measuring

- **Boss fights:** `run.sh 1 1 botbench [runs] [wave] [skill 1-3] [trio | mix | seats...] [only=<boss>]`
  (`Tests/BotBench.cs`): smart bots fight every boss in Quick Play fights (after `wave`, with its typical build) on fixed
  seeds; one row a boss and a `SCORE` line. Defaults: 4 runs, wave 20, Good, the trio T/S/0 D/S/0 H/M/1 (~20 minutes).
  **It's noisy and it depends on the machine's load**: the lab's fights run on real threads, so the same code scores
  worse while other runs share the CPU (four at once: about twice the downs). Compare only runs made side by side (a
  `git worktree` of `origin/main` started at the same moment) or both alone; 2 runs a boss can't tell a small change
  from luck.
- **Each weapon:** `run.sh 1 1 botweapons [runs] [only=<name>]`: each lobby weapon in a bot's hands against the Warden,
  its boss damage a second next to its measured one (`Defs.WeaponDps`); median ratio 1.33 (the build's cards).
- **Alt rules:** `run.sh 1 1 botalts` lists the weapons with no bot Alt rule.
- **Survival:** `run.sh 1 1 survbal 4 1 2 3 15` (4 runs, 3 Good bots, a 15-minute cap). It repeats exactly for a seed,
  so runs side by side are fine. **Waves:** `run.sh 1 1 arenabal 20 1` (a duo through 20 waves, Classic and Expanding).

| Date | Change | `botbench` SCORE (defaults) |
| --- | --- | --- |
| Nov 29 | main before steps 1-2 (run beside the next) | won 16/40, boss HP left 28.8%, downs/fight 1.48, taken/fight 1146 |
| Nov 29 | steps 1-2 | won 15/40, boss HP left 29.0%, **downs/fight 0.83**, **taken/fight 860** |
| Nov 30 | step 4 (ultimate timing; beside the weapon report) | won 16/40, boss HP left 26.1%, downs/fight 0.70, taken/fight 865 |
| Nov 30 | main, then steps 3-14 (six runs at once: load) | main won 15/40, 26.2%, 1.03 downs; steps 3-14 with the Scattergun at its old range: won 16/40, 25.8%, 1.15 downs, taken 989 |

Other measures, main (steps 0-2) vs steps 3-14:
- **Survival** (`survbal 4 1 2 3 15`): shortest run 7.2 -> 13.2 min, runs reaching the 15-minute cap 2/4 -> 3/4,
  average phase 5.0 -> 5.8, level 23.3 -> 30.0.
- **Waves** (`arenabal 20 1`): the duo lost at wave 3 (216 s) on main; with steps 3-14 it wins at wave 10 (716 s).

What the numbers say:
- **The bots fire almost all the time** (75-95% of a fight, mostly at the boss), so the boss fights that time out are
  **damage-bound**: Quick Play's boss health is sized for a 120 s fight, and the team does about 450-650 a second at
  wave 20 (the Colossus has 170k health). The Eclipse (600k, five phases) can't finish in 300 s. A balance question.
- **Still bad: the Colossus** (4-5 downs a fight, ~65% from its red aimed volleys). Weighting shots by damage in the
  danger map, and ranking the bot's attention by it, were tried and dropped (no better over 6 runs). Step 12's cover
  behind its plates helps only once the bot is hurt.
- Two weapons play badly: the **Scattergun** (0.33 of its paper damage; its pellets spread, and paper is point blank)
  and the **Spirit Fan** (0.35; its old shove-and-heal gust; Updraft, `Docs/SpiritFanRework.md`, has replaced it).

## Steps (owner's picks, Nov 29)

0. ✅ **Benchmark** (above).
1. ✅ **Boss reads** (`Core/BotBosses.cs`, suite `botbosses`): the Duelist (lunge and crossing lines, the dueling circle,
   its guard: circle round it, hold fire into it), the Lich (soul sweep, soul beams, bone prisons, diving spirits), the
   Reapers (the Dual Reaper's lasers and blast, its pillars as targets, the chased bot leads it over a hole; Sundered's
   reaps), the Eclipse's moon (no shots into it). The Warden, Colossus, Singularity, Storm Herald, Devourer and Eclipse
   already had reads in `BotBrain.cs`; the Hive Queen needs none (won 4/4).
2. ✅ **Alt rules for every weapon with an Alt**: Wolf Whistle, Blood Blast, Spirit Chalk, Nodachi and Vowguard (stance by
   incoming shots and crowd), Orbit Shards, Dancing Blades. The Glyph Stylus swaps by itself (`TickGlyphs`); the
   Shuriken's Great Star needs a drawn route. Known gap: bots don't draw Spirit Chalk loops, so Ignite seldom fires.
3. ✅ **Combo and stance weapons**: they all have Alt rules (Katana, Nodachi, Nunchaku, Twin Blades, Censer, Blood Brawler,
   Arc Knuckles, Vowguard) and their chains play on while Fire is held; `botweapons` measures every weapon. Fixed from
   it: a bot never stands farther off than its weapon reaches (`BotAnchor`; the Spirit Fan of then stood at 330 px with a 126 px
   gust). (A Scattergun bot range of 150 was tried and dropped: the Tank stood point blank and its downs doubled.)
4. ✅ **Ultimate timing** (`Core/BotUltimates.cs`): in a boss fight kept for the boss (not its adds, unless five are on
   the bot), never into a boss that can't be hurt, at once into a window (the Lich's, the Dual Reaper trapped, the
   Duelist staggered, Totality), and 3 s after a teammate's; in trouble its own rule decides. The Blood Golem's Hurl Clot
   (its Alt while it's on) is used too.
5. ✅ **Roles** (`Core/BotRoles.cs`, suite `botroles`): against a boss or a heavy the Tank stands between it and the team,
   the others don't stand in front of the Tank; focus fire among enemies in reach (one a teammate aims at, a hurt one).
6. ✅ **Revives**: the nearest bot goes, the others keep fighting (a downed ally doesn't bleed out); a nearer person
   doesn't count, in case they aren't going.
7. ✅ **Callouts** (`Core/BotCallouts.cs`): lobby bots only, in the run chat: "Need heal!", "I'm down!", "Getting X up",
   "Ult ready", "Phase change, get ready", "It's open, burn it!"; each has its own wait and 6 s between any two.
8. ✅ **Around people**: out of the line of fire of a person who's shooting, with them between waves, a healing orb left
   to a more hurt person nearer to it. `Player.IsBot` now comes in every snapshot (protocol 574), so every machine's
   bots tell people from bots (without it a guest's bots took each other for people and dodged each other's fire).
9. ✅ **Shops and dealers** (`Core/BotShopping.cs`): in the Expanding arena bots walk to the vendor room they need between
   waves (the Medic when hurt or without a revive token, the shop for a card worth its gold, else the Arms Dealer) and
   buy there; at the Arms Dealer they buy the best-scored mod they can pay for. Before, they skipped vendor rooms.
10. ✅ **Gadgets** (`Core/BotGadgets.cs`): bots use the gadget in hand (timed ones on while they help, Medkit when hurt,
    EMP under a hail, throwables at a crowd or the boss). Placed abilities already land well (cover along the aim,
    turrets at the feet, mines and totems on the target).
11. ✅ **Room navigation**: pits are danger (`BotTerrain.cs`); routes round walls and through doors were already there
    (`SteerDir`, scouting fogged rooms). Not done: One-way doors aren't planned around (a bot may walk at a closed side).
12. ✅ **Terrain** (`Core/BotTerrain.cs`): hurt, a bot takes cover from a boss or heavy (behind a wall in the rooms, behind
    the Colossus's plates and pillars). Not done: shoving enemies into pits.
13. ✅ **Survival**: the team keeps together in the big room (each bot stays near its nearest teammate), and steps 5, 8
    and 12 were narrowed after Survival runs showed them hurting in a crowd (the Tank's line and cover only against a
    boss or heavy, focus only within reach).
14. ✅ **Styles** (`Core/BotPersonality.cs`): lobby bots get one at random: Aggressive (nearer, smaller margin, ultimates
    without waiting), Cautious (farther, wider margin, cover sooner), Support (stays by the most hurt teammate, always
    revives); the F1 and lab bots stay Balanced.

## Open ends (done Nov 30, after steps 3-14)

- ✅ **The Colossus's volleys:** while it throws them, a bot keeps 340 px off its edge (`BotBosses.cs` `ColVolleyPlace`):
  over 8 runs each, side by side, downs 4.4 -> 3.3, taken 1778 -> 1589, its health left 20% -> 12%.
- ✅ **The Scattergun:** point blank (105 px) on small fry; a boss or a heavy is kept at its range (150 doubled the
  Tank's downs).
- ✅ **Spirit Chalk loops** (`Chalk.cs` `BotChalkLoop`): with three or more bunched in reach (no boss), the bot draws a
  ring round them, then holds the line while it seals; its Alt rule sets it alight. Test in `botroles`.
- ✅ **One-way doors:** nothing to do: the routes already cross them only the way they open (`SteerDir`, OneWayDoors.cs).
- ✅ **Shoving into pits** (`BotTerrain.cs` `ShovePlace`): a bot with a shoving weapon lines up on the far side of a
  regular enemy from a pit near it.
- ✅ **Black Market:** a bot with gold and fewer than 3 Turrets up walks to the Black Market, buys one and places it in
  the build break, on the grid in rings round the hub's middle (`BotShopping.cs`). The landmine and slow field do
  nothing yet and the teleporter needs two rooms, so bots leave those.
- ✅ **Styles shown:** a key on each lobby bot's card shows its style and cycles it (LobbyUi.cs `DrawBotButtons`).
- Quick Play's boss health: left as it is (owner, Nov 30): bots aren't who it's tuned for.
