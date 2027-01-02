# Black Market

**Retired Dec 2, 2026 (owner):** the Black Market room is gone; the **Arms Dealer** sells its four buildables. The buildables below still work as written.

Status before the retirement: **built (protocol 291)**: buying, stash, placing and the UI. The teleporter and the **Turret** (protocol 412, `MapTurret.cs`: shoots the nearest enemy for 5 waves, 120 gold, 3 each) work; the Landmine and Slow field are placeholders. The Spike trap was replaced by the Turret (Nov 18).

The Black Market room is now the **Black Market** (`RoomKind.BlackMarket` keeps its name in code). Decided with the owner on Nov 11, 2026.

- **Screen**: the shop carousel with one category like the Arms Dealer and the Medic, **Buildables** (Teleporter pair 150, Turret 120, Landmine 80, Slow field 90 gold). Selling,
  the vector pack and the Floor kit are the shop room's only (Nov 20); heals and revives are the Medic's (Nov 18, protocol 410). Add stock stays in the shop room. `ShopUi.DrawBuildCard`.
- **Stash**: `Player.Stash[BuildKind]`, at most 5 of a kind, bought with `ShopAction.BuyBuild`, synced with the shop fields, saved as a `stash` line per seat.
- **Teleporters**: the draw screen's Portal tool is now **Teleporter**: it spends a stash item and builds at once (no vote, no vectors). Bots don't build them.
- **Traps**: the draw screen's **Trap** tool places one from the stash with a click (`Msg.PlaceBuild`, `Expansion.PlaceSpot`); the list is `Game.Placed`,
  synced in `Msg.ExpandState`, saved as `build` lines. They have no effect yet.
- **Next**: give the traps their effects, draw them in the world, more buildables.
