# One currency: vectors pay for everything

Status: **steps 1-3 built** (Dec 1, 2026; protocol 595). Step 4 to do. Gold (coins) goes away and **vectors** become the only currency in every mode.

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
| Level-up "gold instead" | 20 + 2 a wave | 8 + 1 a wave |
| Black Market buildables | 150 / 120 / 80 / 90 | 60 / 48 / 32 / 36 |
| Arms Dealer mods (1st / 2nd / 3rd) | 150 / 250 / 400 | 60 / 100 / 160 |
| Bazaar leftovers to XP | 1 XP a gold | 2.5 XP a vector |
| Start | 0 gold, 40 vectors | 40 vectors in the Expanding arena, 0 elsewhere |
| Boss wave (Expanding) | refill to the cap (70) + 20 | top up to 90 |

What goes:
- The Black Market's vector pack (it was the exchange rate).
- The 1-vector pickup every 8th kill (`VectorKillEvery`): every kill drops vectors now.
- **Deep Inkwell** (cap only) is retired. **Architect** stays as "gain 20 vectors now".

## Steps

1. **Core economy** (built): `Player.Gold` and `Player.VectorCap` are gone; every gold source and sink pays `Player.Vectors` at the numbers above (`Game.GoldToVectors` for old saves: an old `gold` line loads as vectors ÷ 2.5, `SeatSave.LegacyGold`). The cap, the FULL look, Deep Inkwell, the vector pack and the every-8th-kill pickup are removed. Protocol 594. The money words in the UI still say gold in places (step 3).
2. **Pickups** (built): `ChestKind.Gold` is retired (kept as a value for old saves and Loot pieces: `Game.OneCurrencyChest` turns one into a Vector chest; room chest weight 0, the inner node tier always Vector). A Vector chest pays its 4 big pickups plus the old Gold chest's ring (`Game.VectorChestEach`). `Coin.Vec` is gone: every floor pickup is vectors, drawn as the vector tile, condensing like coins did, and the Engineer's Draftsman (+25%) counts on all of them. The coin drawing is gone (`CoinLook.cs` is now `PickupSlateLook.cs`, the shared Slate pieces). Minimap dots are cyan; the loot sweep says "+n VECTORS COLLECTED". Protocol 595.
3. **UI and text** (built; no wire change): `CrtStyle.Vector` (cyan) and the `ui_vector` icon mark the currency in the shop (wallet, price tags, teammates, Give 5/20/40/all), the Bazaar chip, the gift notices and **VECTORS INSTEAD**; the gold-named code ids were renamed (`VectorsInstead*`, `GrantKillVectors`, `VectorChestRing*`, `DropVectorRing`, `BreachPickups`, `TutorialStep.Vectors`, `BonusLoot.Vectors`). Was: every "GOLD" label, price tag and wallet tile reads VECTORS (shop, HUD modes, Inventory, wave box, Chests tab, Bazaar rules, wiki, tutorial), plus README and Glossary. Before/after previews from `Tools/Preview/uishots.sh`.
4. **Balance**: rerun the `vecbal` report and the bot runs, then tune drops and prices if runs end rich or poor.
