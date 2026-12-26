# Room modifiers (room kits)

Status: **retired for now** (owner, Dec 26, 2026): nothing gives, sells, shows or spends a room kit, and a saved run's are dropped. The code stays, off behind
`Expansion.RoomKitsOn`; turning it on brings back everything below. Built at protocol 254. Previews: `ROOMKITS=1`. Tests: `Tools/SimTest/Tests/RoomKits.cs` (`expand`). Owner's idea: change an existing room into a path floor or a shop.

- A **room kit** (`RoomToken`: Shop, or Floor + a path) is a team-held one-use token (max 6, `Expansion.MaxTokens`), synced in `Msg.ExpandState`.
- **Sources** (decided): a cleared boss wave gives a Floor kit (with room cards on: offered in the boss card pick instead, Docs/ArmsDealer.md) (`Expansion.FloorToken`, seeded, prefers floors not on the map), a won challenge
  room gives a Shop kit, the Black Market sells a Floor kit (`ShopAction.RoomKit`, 80 vectors).
- **Spending**: only in an open building round, from the build window's Room kits screen (`Msg.ExpandApply`: kit index, room index; the host
  checks `Expansion.CanRetype`). One change per room, permanent, Combat rooms only.
- The dormant Shop/Floor rules (`FloorAt`, `FloorBonusAt`, shop-room gold) start working in a room once its kind changes.
- Gaining a kit pops a card on every screen (`RoomKitLook.cs`, client-side: no message).
- Spending one flashes the room on every screen: the world, its new name, the build and Room kits maps (`RoomKitLook.cs`).
- Not done: a Gatekeeper-room source, balance numbers (kit rates and price are first guesses).
