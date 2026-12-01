# One currency: vectors pay for everything

Status: **planned, no code yet** (Dec 1, 2026). Gold (coins) goes away and **vectors** become the only currency in every mode.

## The owner's decisions (Dec 1, 2026)

| Question | Decision |
| --- | --- |
| Scale | **Vector scale**: every gold price and drop is divided by 2.5 (the Black Market's rate, 50 gold = 20 vectors), rounded. Room prices are unchanged. |
| Cap | **No cap**: `VectorCap`, `VectorCapBase`, `VectorsFull` and the FULL look all go away. |
| Pickups | **Vector tiles**: every drop uses the vector pickup look (`VectorPickupLook.cs`); the spinning coin look is retired. |
| Modes | **Every mode**: Survival, Bazaar, Campaign, Expanding and so on. Room costs still exist only in the Expanding arena. |

## New numbers (gold ÷ 2.5)

| Thing | Gold now | Vectors |
| --- | --- | --- |
| Shop card, by rarity: Common / Uncommon / Rare / Very rare / Mod / Milestone / Legendary | 40 / 60 / 100 / 160 / 200 / 240 / 280 | 16 / 24 / 40 / 64 / 80 / 96 / 112 |
| Heal / Revive / Room kit | 40 / 120 / 200 | 16 / 48 / 80 |
| Restock | 25 + 25 a restock | 10 + 10 a restock |
| Kill drop (`GoldPerXp`) | 0.3 per XP | 0.12 per XP |
| Gold chest | 40 + 4 a wave | merged into the Vector chest: 16 + 2 a wave on top of its vectors |
| Bonus loot | 15 + 2 a wave | 6 + 1 a wave |
| Breach | 40 gold + 10 vectors | 26 vectors |
| Remote chest fee | 15 + 2 a wave | 6 + 1 a wave |
| Arms Dealer, Black Market, other gold prices | as listed in code | ÷ 2.5, rounded |

What goes:
- The Black Market's vector pack (it was the exchange rate).
- The 1-vector pickup every 8th kill (`VectorKillEvery`): every kill drops vectors now.
- **Deep Inkwell** (cap only) is retired. **Architect** stays as "gain 20 vectors now".

## Steps

1. **Core economy**: fold `Player.Gold` into `Player.Vectors` across `Core/`: every gold source and sink pays vectors at the numbers above. Remove the cap and the vector pack. `ChestKind.Gold` folds into `Vector`. Saves: an old `gold` line loads as vectors ÷ 2.5. Bump the protocol (Gold and VectorCap leave the wire). Fix suites `core`, `features`, `shop`, `chests`, `expand` and `remotechests`.
2. **Pickups**: `Coin` is always a vector (`Coin.Vec` goes away). Drops use the vector tile look. `CoinLook.cs` is retired. The minimap dots turn cyan. The loot sweep says "+n VECTORS COLLECTED".
3. **UI and text**: every "GOLD" label, price tag and wallet tile reads VECTORS (shop, HUD modes, Inventory, wave box, Chests tab, Bazaar rules, wiki, tutorial), plus README and Glossary. Before/after previews from `Tools/Preview/uishots.sh`.
4. **Balance**: rerun the `vecbal` report and the bot runs, then tune drops and prices if runs end rich or poor.
