# Vector Sector: Arena

A co-op top-down bullet hell for **1 to 3 players** over the network, made in **Unity 6**. Pick a role, a class and a loadout, then fight waves, build
out the arena and beat the bosses.

- **Every number** (weapons, abilities, enemies, roles): [`Docs/Reference.md`](Docs/Reference.md), generated from the game.
- **In the game:** the Wiki key (I) looks up anything on screen.
- **Working on the code:** [`CODEMAP.md`](CODEMAP.md) finds a file, [`HANDOFF.md`](HANDOFF.md) explains how it fits together and every test and preview tool.
- **Old, long version of this page** (not maintained): [`Docs/Reference/ReadmeFull.md`](Docs/Reference/ReadmeFull.md).

## Opening the project

1. Install [Unity Hub](https://unity.com/download) and the **Unity 6.6** editor (6000.6.7f1, pinned in `ProjectSettings/ProjectVersion.txt`), with
   **Windows Build Support** ticked.
2. In Unity Hub: **Add → Add project from disk** and pick this folder.
3. When it finishes importing, press **Play**. The project makes `Assets/Scenes/Main.unity` the first time. If it asks to restart Unity, say yes:
   that turns the keyboard and mouse on for the game.
4. Commit the `.meta` files Unity generates.

## Roles and classes

| Role | What it does |
|---|---|
| **Tank** | Most health; enemies prefer you. **Ironhide**: a shield that takes half of every hit and refills out of combat |
| **Healer** | An aura that heals allies near you, more the closer they stand, and mends wounds |
| **DPS** | Least health, fastest. **Momentum**: kills stack move speed and fire rate |
| **Wildcard** | Locked until you have won as all three: mixes DPS gear from any class |

| Class | Style |
|---|---|
| **Soldier** | Guns and gear; one more card in every level-up offer |
| **Elementalist** | Fire, frost, lightning, water, wind, earth and light |
| **Summoner** | Minions that come with your weapon |
| **Knight** | Melee that cuts small bullets out of the air; armoured |
| **Ninja** | Thrown blades, quick melee and tricks; fast |
| **Hemomancer** | Blood spells that cost health, drain and heal |
| **Engineer** | Builds, and works in vectors |
| **Arcanist** | Telekinesis, runes and enchantments |

Each role and class pair has its own weapons, 1st abilities and ultimates.

## Modes

| Mode | What it is |
|---|---|
| **Quick Play** | Ten waves and a boss, then endless |
| **Campaign** | 100 waves, a boss after every 10th, then endless |
| **Boss Hunt** | Twenty steps along a hunt map against one boss and its faction |
| **Survival** | No waves: one clock, and pressure that climbs until everyone is down |
| **Training** | Short drills, one mechanic each |

The Campaign and Quick Play use the **Expanding arena**: between waves you build new rooms onto it. Difficulty is Easy, Normal, Hard, Nightmare or
Custom, and enemies scale with the party's size.

## Controls

Change the keys in Settings → Keybinds.

| | |
|---|---|
| Move / aim / shoot | WASD or arrows / mouse / hold left click |
| Alternative fire | Left Alt |
| Dodge | Ctrl, or double tap a movement key |
| Parry | Hold right click |
| 1st to 4th ability / ultimate | 1, 2, 3, 4 / Q |
| Swap weapon (a second-slot Calling) | E |
| Interact / scrap | F / B |
| Gadget / gadget wheel | X / hold C |
| Pick an upgrade / reroll | Click or 1, 2, 3, then Enter / R twice |
| Ready for the next wave | Y |
| Map / stats and builds / Wiki | M / hold Tab / I |
| Ping / emotes | G (hold for the wheel) / hold T |
| Camera: zoom / turn | Mouse wheel / `[` and `]`, or drag the middle button |
| Aim line / HUD / name labels | V / H / N |
| Pause | Esc |

Tools: F1 developer tools, F2 log folder, F3 performance report, F5 lag chart, F6 and F7 save and load a run snapshot, F9 click debug readout.

## Playing with a friend

**You both need the same version**, shown at the bottom of the main menu. One **hosts**, the others **join**.

**Over Steam:** everybody has Steam running, the game open, and is Steam friends with the host. The host clicks **+ Invite** on an open slot; the friend
accepts in Steam's chat with the game already open. For now Steam calls the game **Spacewar** (Valve's free test app). After a drop, **Join game** has a
**Rejoin** key.

**By address:**

1. Both install [Tailscale](https://tailscale.com/download) and join the same tailnet.
2. Host: **Play → New run**, then the **!** next to the Lobby title shows your addresses; give your friend the one starting with `100.`.
3. Friend: type it into **Host address** and click **Join game**.
4. Everyone picks a loadout and clicks **Ready**; the host clicks **Start**.

Without Tailscale the game tries to open the router's port by itself (the **!** popup says how it went); if it can't, forward **TCP port 7777** to the
host's PC. On the same Wi-Fi use the host's `192.168.x.x` address. Windows Firewall may ask the host to allow the game.

**Dropped out?** Join again with the **same name** and you're back in the run as you were. **Bots** can fill open slots (**+ Add a bot**); runs with bots
aren't saved and don't count for records or rank.

## Making a build

**Arena → Build Windows Game** in Unity builds to `Build/VectorSectorArena/`. Zip the whole folder and send it. If Windows says it "protected your PC":
**More info → Run anyway**. To test multiplayer on one computer, run it twice and join `127.0.0.1`.

## Command-line flags

```
"Vector Sector Arena.exe" --host --role=tank --autostart=2     # host, start when a friend joins
"Vector Sector Arena.exe" --join=127.0.0.1 --role=dps          # join a local host
```

Also `--name=X`, `--port=N`, `--class=<class>`, `--weapon=1-4`, `--ability=1-4`, `--ultimate=N`, `--start-wave=N`, `--bot` (plays by itself), `--record`.
