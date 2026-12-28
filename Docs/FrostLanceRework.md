# Frost Lance rework: a new Fire chain and a new Alt

**Status: mockups, waiting for the owner's picks (one Fire chain, one Alt). The game is unchanged.**
Clips: `Tools/Preview/frostmock.sh [<look> ...]` (`Tools/Preview/ShotFrostMock.cs`, the game's own 3D draw code).

Why: today's chain swings a lance like a sword, mostly in rings round you, and Absolute Zero is one more ring.
Chill, freeze and shatter rules stay. Percentages are of the weapon's 18 damage; each chain keeps about today's single-target damage before shatters.

## Fire (looks `skewer`, `garden`, `vault`; `today`)

- **Glacier Drive**: Ice Jab (230 px thrust, 75%), Twin Jab (45% x 2), Backhand Rime (70%), Glacier Drive (90 px lunge, 370 px spear, 150%, shatters). About 2.1 s.
- **Ice Garden**: Crescent (70%, plants 3 crystals), Backhand (70%, plants 2), Crystal Row (80%, plants 4), Shatterquake (every crystal bursts, 70 px, 70%, at most two on one enemy, shatters). About 2 s.
- **Winter Vault**: Crescent (80%), Windmill (30% x 3, swats enemy shots), Pole Vault (185 px to the cursor, untouchable in the air), Icefall (130 px, 170%, shatters). About 1.8 s.

## Alt (looks `charge`, `hurl`, `rampart`; `zero` is today's)

- **Glacier Ram** (8 s): a 300 px charge in 0.65 s behind a prow of ice that stops shots and carries light enemies; ends in a 125 px burst, 120%, that freezes, then shatters what was carried.
- **Winterfall** (10 s): the lance lands at the cursor (up to 420 px), 60%, freezing 110 px; Alt again or 3 s later it shatters them for 100% and cuts its way back.
- **Rampart** (12 s): a 138° wall of ice stops enemy shots for 4 s; Alt again sends it 235 px out as 13 shards, 90%, freezing.
