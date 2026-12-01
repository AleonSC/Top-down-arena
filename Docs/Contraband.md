# Contraband

Status: **built**, changed Dec 1 (no protocol change): the cycle chest is gone with the wave chests; the holder's Generic chest card
rolls are rare instead. (`Core/Contraband.cs`, `perks` test suite). The second Warden perk, after Riot Gear
([`RiotGear.md`](RiotGear.md)); part of [`BossHuntsAndPerks.md`](BossHuntsAndPerks.md). Picks: a guaranteed cycle chest, and the
unlock is a Hard or Nightmare win.

## The perk

- **Unlocked by** winning the Warden Hunt on the **Hard or Nightmare** preset (Custom doesn't count). `Profile.HuntsWonHard`,
  written as a fifth field on the profile's `hunt` line (older files load with none).
- **No cycle chest** (Dec 1): wave chests are gone (loot comes from the rooms' chests), and this one with them.
- **Rare or better:** the holder's own item from an **Upgrade chest** is never uncommon (an uncommon roll becomes rare; the 20% legendary
  chance is unchanged), and their **Generic chest** roll never lands on a common or uncommon card: that slot is a rare card. Teammates
  without the perk roll their usual item from the same chest.
- One perk per boss, so it takes Riot Gear's slot if you equip it (the Warden has only these two so far).

## What the code does

- `RollChestLoot` (`Props.cs`) lifts Uncommon to Rare for the holder; `ContrabandDrop` (`Core/Contraband.cs`) turns a Generic chest's
  plain card into a rare one.
- Needs nothing on the wire: the chest and the items are host-made props and loot, already synced.

## Left out

- Bots don't need Contraband logic; they open the chest like any other.
