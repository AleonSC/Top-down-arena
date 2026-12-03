# Round flow: a smoother break, per-player loot and remote chests

Status: **built, all five steps; step 5 (remote chests) removed Dec 3, owner: walk to a chest, its vectors and gadgets burst out onto the floor** (steps 1 and 4 no protocol change; steps 2, 3 and 5 protocol 414). Decided with the owner on Nov 18, 2026. Mockup (approximate HTML): https://claude.ai/artifact/3TnYbQxWmeuuRYe5tduhUn Build one step at a
time ("start on step N").

**Dec 2 update (owner):** the build map no longer opens by itself (the BUILD NOW? box is gone); the break shows the WAVE CLEARED
banner and the small card, and the player opens the map with its **Build** key.

**Nov 30 update (owner):** the break now goes in order: card picks, then the build map opens once under a **BUILD NOW?** box
(Yes keeps you there, No goes to the report; only while you hold pieces), then the report. The start key reads **NEXT** and readies
you; the build window's one key is **Done building** (back to the report, or the strip if opened from there). Build still reopens the
map from the box's tab or the strip any time in the break. Mockup: https://claude.ai/artifact/73aUbmVcRHn8LowSzdGX4y

## Why

The break between waves (`Game/WaveClearedUi.cs`, `Core/WaveReady.cs`) is slow:

- Results, Build and Ready are steps you go through in order, and the Ready key has to step you through each one.
- Ready is silently ignored while you still have picks to make (cards, mods, milestones, prizes).
- Auto-ready only counts once you reach the Ready step.
- Getting a chest means minimizing the box, walking out, walking over the loot it drops, and walking back.
- In co-op you can't see who the wave is waiting on, or why.

## Decisions

- **Tabs, not steps.** Results / Build · n / Next wave (Chests joins in step 5) are tabs, in any order. The box opens on
  Results; Build opens the build window; the start key sits on the bottom bar of every tab.
- **The key reads "START WAVE 8"** (not "Ready", which could read as "ready to build"). While you have picks left it reads
  "2 PICKS LEFT" and opens the first pending pick. (Built without this: pending picks open on their own before the box
  shows, so the key never needed it.)
- **Building is hard to miss, but never forced** (players can save pieces for later). Results shows a gold strip with the
  pieces in your hand and a Build key. The Build tab shows a piece count and pulses until you open it. Under the start
  key, "3 pieces saved for later" makes skipping a choice you can see.
- **Auto-ready counts from the start of the break**, once your picks are done, except in a building round while you hold
  pieces and haven't opened the build window (or pressed Start) that break, so it never skips building by accident.
- **Status chips.** Each player row shows Picking / Building / Shopping / Looting, or the ready mark (tick, A, dashed box)
  while they're on the box. (Shopping added while building it: the shop screen is a common reason to wait.)
- **Per-player pickups.** Gold coins, vector pickups, health orbs and Magnets drop as **a full copy for each player**
  (not split). You see and pick up only your own. Shared as before: the Healer's orbs, Medkit orbs, chest loot cards
  (already per-player).
- **Floor loot is auto-collected when the next wave starts**: your own coins, vector pickups and chest loot cards. Health
  orbs and Magnets aren't collected (healing only counts when you're hurt, and a Magnet is a choice).
- **Uncollected chests tab.** It lists every unopened chest on the map: its kind, which room it's in, and a dot on the
  mini-map. **Anyone** can press Collect. The chest opens where it stands and everyone gets their share, the same as
  opening it in person. Loot cards go straight to each player and gold straight to each wallet. The node is spent.
- **Fee:** 15 + 2 per wave, paid by whoever presses Collect (the key is greyed out when they can't afford it). Walking
  there stays free. Chests can only be collected from the tab during the break, because that's where the tab lives.

## Risks

- **A full copy each multiplies gold by the player count** (3 players: about 3x the gold, vectors and orb healing).
  Prices, vector caps and orb healing are tuned for shared drops. Step 3 runs the balance suite at 1-3 players and
  reports the numbers; whether to rebalance is decided then.
- **Snapshot size:** a copy per player triples the coins in the snapshot. Each pickup carries an `Owner`. The host still
  sends every pickup, so a later step could cut it down to each player's own.

## Steps

1. **Break flow (no protocol change).** Tabs with the START WAVE n key on every tab, "n PICKS LEFT" opening the first
   pick, the Results build strip, the pulsing Build tab and the "n pieces saved" line, auto-ready counting from the start
   of the break. Previews: `uishots.sh` before and after.
2. **Status chips (protocol bump).** The host works out each player's break status (picks pending, the build window
   open, outside the hub, ready) and sends it with `Msg.WaveReady`. The client sends "build window open". Chips go on
   the player rows.
3. **Per-player pickups (protocol bump).** `Owner` added to `Coin`, `Orb` and the gadget (0 = shared). `DropGold`,
   `DropVectors`, `SpawnOrb` and `DropGadget` make one copy per player. Coins and orbs can only be picked up, or pulled
   by a Magnet, by their owner. Other players' pickups aren't drawn. Off-screen markers count only your own. Test suite
   `pickups`, plus the balance numbers. (Built: also a Gold chest's burst, a breach's and a sealed portal's gold, crates' orbs;
   every 8th kill's vector stays the killer's alone; the arena's orbs (health barrels, the Warden's, a Gatekeeper room's, a
   breach's Strider repair) stay shared; a player who leaves takes their copies.)
4. **Auto-collect at wave start (no protocol change).** When the break ends, the host gives each player their own coins,
   vector pickups and unclaimed chest loot cards, with a pickup sound and a "+n gold" toast.
5. **Uncollected chests tab (protocol bump).** `Msg.CollectChest` (a chest id); the host checks the fee, takes it and
   opens the chest remotely (`OpenChest` with a `remote` flag: no ground drops, gold straight to wallets, loot cards
   straight to their owner). The tab is a list of `DkPanel` rows (chest look, kind, room, fee, Collect key) next to a
   mini-map. Preview of the tab, test suite `chests`, README section. (Built: `Core/RemoteChests.cs`, `Game/ChestsTabUi.cs`;
   each player's card lands at their own feet so they still choose take or throw away; vector chest nodes are listed too;
   a row gives the way and seconds' walk instead of a room name; suite `remotechests`. Removed Dec 3, protocol 603.)
