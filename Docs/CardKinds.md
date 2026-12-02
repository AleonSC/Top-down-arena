# Card kinds and sources

Status: **steps 1-3 built (Dec 2, 2026; step 3 protocol 598)**: kinds, sources, offer specs, one offer kind. Step 4 is an option.

## Why (the audit)

- **`Rarity` does two jobs.** `Rarity { Common, Uncommon, Rare, VeryRare, Legendary, Mod, Milestone }`: weapon mod and
  milestone are stored as rarities, so ~20 call sites (shop prices, Arms Dealer, picker colours, bots, stat sheet) pick a
  pool by testing a rarity.
- **Nothing says what a card changes.** 8 cards are `Rarity.Mod`; other cards that change how the weapon works (Multishot,
  Barrage, Piercing Rounds, Collapse Rounds, ...) sit in other rarities, and Velocity Rounds (a mod) only changes numbers.
- **Each source hand-codes its pool**: level-up `RollOffer`, Shop shelf `RollOffer` + one legendary/mod, Arms Dealer
  `Rarity == Mod`, chests `RandomOfRarity`, Generic chest `GenericDrop`, boss pick `LegendaryOffer`/`ModOffer`, prize
  `PrizeOffer`, milestones `MilestoneOffer`. No card can say where it may come from.
- **7 offer flags** on `Player` (`OfferLegendary/Mod/Cards/Wave/Start/Milestone/Prize`) instead of one offer kind.
- **5 id spaces** for card-like things: upgrade ids, `PieceCard`, `BossCards` codes (room kits at 20000 + floor),
  `RoomToken` (room kits), `BuildKind` (buildables and traps).

## Decisions (owner, Dec 2)

| Question | Decision |
|---|---|
| What is a weapon mod? | A card that changes **how the weapon works** (homing, multishot, ricochet, pierce, on-hit effects, ...) |
| What is a player upgrade? | Everything that changes **numbers or abilities**: damage, fire rate, shot size, HP, speed, regen, cooldowns, parry, ability cards, new abilities, Callings |
| Where cards come from | Any card can be limited to some sources (shops only, bosses only, chests only, ...) |
| Where weapon mods come from | **The Arms Dealer and chests only**: not level-ups, the Shop shelf or the after-boss pick (owner Dec 2) |

## Design

Every upgrade card gets two independent fields, and every place that offers cards asks for them with one spec.

- **`CardKind`** (what it changes): `Player`, `WeaponMod`.
- **`Rarity`** (how rare): `Common` ... `Legendary` only. `Mod` and `Milestone` leave the enum.
- **`CardSource`** flags (where it may come from): `LevelUp`, `Shop`, `ArmsDealer`, `Chest`, `Boss`, `Milestone`,
  `Prize`. Default: every source except `Boss` and `Milestone`. Examples:
  - a boss's legendary: `Sources = Boss` (plus `Boss = EnemyType.X`, as today);
  - a milestone card: `Sources = Milestone` (the milestone pool becomes a source, not a rarity);
  - a shop exclusive: `Sources = Shop`.
- **`OfferSpec`** (one per source): `{ Source, Kinds, rarity weights, count }`. `Upgrades.Offer(rng, ctx, spec)`
  replaces `RollOffer`, `ModOffer`, `LegendaryOffer`, `PrizeOffer`, `MilestoneOffer`, `RandomOfRarity`. Examples:

| Source | Kinds | Rarities |
|---|---|---|
| Level-up | Player + WeaponMod | Common-Very rare (as `RollOffer` today) |
| Shop shelf | Player + WeaponMod | as level-up, + 1 Legendary slot |
| Arms Dealer | WeaponMod | any |
| Boss reward | any, `Boss` source | Legendary |
| Upgrade chest | Player + WeaponMod | rolled as today |

- **Weapon mod look** comes from the kind (the teal mod frame and "WEAPON MOD" tag), so a Rare weapon mod shows both.
- **`Player.OfferKind`** (one byte enum) replaces the 7 offer flags. Wire change: protocol bump.
- **Price** = rarity price, + a weapon mod premium (today Mod 80).

## Cards that change kind (first pass, to check card by card in step 1)

- **Become weapon mods**: Homing Rounds, Ricochet, Incendiary, Cryo, Shock, Explosive Rounds (already mods); Multishot,
  Barrage, Piercing Rounds; legendaries Collapse Rounds, Graviton Rounds, Dark Matter (pierce); weapon cards that add a
  behaviour (e.g. Counter Hammer, Warding Ink, Star Thief, Rime Counter, Frozen Halo, ~11 of 74).
- **Become player upgrades**: Velocity Rounds (damage + shot speed: numbers), Mirror Guard (parry), and the ~63 weapon cards
  that only scale numbers (e.g. Hot Lead: revolver cock speed).
- **Open**: what a legendary's kind is when it summons things (Hive Drones, Stone Sentinel): proposed Player.

## Built in step 1

- `CardKind` (`UpgradeDef.Kind`), `CardSource` (`UpgradeDef.From`; step 2 moved the per-kind defaults into the offer specs), `Upgrades.Offerable`.
- Every offer passes its source: `RollOffer` (Level-up; the Shop shelf passes Shop), `RandomOfRarity` (Chest),
  `LegendaryOffer` (Boss; the Shop and legendary chests pass theirs), `ModOffer` (Boss; the Arms Dealer list is
  `Game.ModIds`), `PrizeOffer` (Prize), `MilestoneOffer` (Milestone). `BuildPower`/`BossLab` count a mod as bought.
- `Rarity` is Common to Legendary. The old mods are Rare weapon mods; milestone cards are Very Rare with `From = Milestone`.
  The look (`CardLook`: teal weapon mod, gold milestone) and the bots' card scores are unchanged.
- The after-boss mod pick finds no mod now, so bosses don't queue it (`EnemyAI`); the Shop's mod slot rolls one more card.
- The Arms Dealer shows only the mods for your weapon (`Game.ModFits`).
- Suite `cardkinds`.
- **Open**: Velocity Rounds only changes numbers (damage, shot speed): by the rule it is a player upgrade, kept a weapon mod for now.
  Collapse Rounds, Graviton Rounds and Dark Matter are legendary weapon mods that still come from bosses.

## Steps

1. **Kinds and sources** (built, above).
2. **Offer specs** (built): `Core/OfferSpecs.cs`. An `OfferSpec { Source, Kinds, Odds, Count, BuildSlot }` per place in
   `Offers` (Level-up, First Light, Shop shelf, Shop special slot, Shop/Chest/Boss legendary, Arms Dealer, Chest,
   After-boss mod pick, Challenge prize, Milestone pick). `Upgrades.Offer(rng, ctx, spec, level)` rolls any place; every
   offer function takes a spec. **To change what a place offers, change its `Kinds`** (`Player`, `WeaponMods`, `Both`,
   `None`); to keep a card to some places, give it `From`. `Upgrades.Sources` is now just `From`, else every source but
   the milestone pick (the weapon-mod rule lives in the specs: only the Arms Dealer and Chest want mods). Golden check:
   8,034 offers on fixed seeds identical before and after.
3. **One offer kind** (built, protocol 598): `Player.Offering` (`OfferKind`: LevelUp, Legendary, Mod, BossCards, WaveCards,
   StartCards, Milestone, Prize; in `OfferSpecs.cs`) is the one field set and sent in the snapshot; `OfferLegendary`,
   `OfferMod`, `OfferCards`, `OfferWave`, `OfferStart`, `OfferMilestone` and `OfferPrize` are read-only views of it
   (a start pick reads as a wave pick, both as card picks).
4. **Later (option)**: one card reference (`kind + id`) for pieces, room kits, buildables, gadgets and relics, so loot
   tables and shops can mix them and the `BossCards.KitBase` offset goes.
