# Data Gates as lock portals

Status: **built** (Dec 2026). Decisions made with the owner; the code is `Core/Challenges.cs` (look: `Game/ChallengeLook.cs`; the gate in the 3D view, the Data Well: `Game/FloorShaftLook.cs`).

## How it plays

1. **Locked in its wave.** Once in every five track waves (one of the first three regular waves of the stretch; in the
   first stretch wave 2 or 3) a Data Gate appears on the ground as the wave starts, locked: grey, still, a padlock.
2. **Unlocks with the wave cleared.** It then stays open through the break with **no timer**.
3. **Gone at the next wave.** If nobody has gone through when the next wave starts, it goes.
4. **5 s countdown.** Stepping onto it starts a 5 s countdown so the others can join; stepping off (everyone) stops it.
   When it ends, everyone standing on it goes through. A player with cards still to pick can't start or take it.
5. **Late joins.** While the challenge is on (title card or fight), anyone who steps onto the gate drops into the fight
   (a Kill Rush's goal grows by 14 for them, the crystal by 180 health, the Gatekeeper to their party's size; a Mirror
   Match makes their shadow at once). Every challenge's stream of enemies (rate and cap) also follows how many are in.
6. **Out and closed.** When the challenge is over (won and the altar's cards taken: a "?" prize card each, Interact opens the
   pick, and in the Expanding arena a Shop room kit card for one of them, [room kits are retired for now, Dec 26, 2026](RoomModifiers.md); or lost) everyone in it comes back out round
   the gate, the downed up at 30% health, and the gate closes.

## Owner decisions

- **Pocket arena**: the challenge is fought in a copy of the arena far below the map (y 9000, like the Holding Cells).
  Players who stay out keep their break in the arena (shop, cards, building) and can join any time.
- **Break clock pauses** while the gate counts down and while the challenge is on; back out, at least 8 s are left on it.
- The prize goes only to those who took part.

## Numbers

`GatherTime` 5 s, `IntroTime` 2 s, `ReturnBreak` 8 s, `PortalR` 70 px; the challenges keep their old numbers, sized
by how many go in, and each late join adds its share as it comes in.
