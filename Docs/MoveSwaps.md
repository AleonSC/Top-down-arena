# Move swaps: cards that replace the Dodge and the Parry

Status: **all six steps built** (Phase Shift and Bubble, protocol 589; the weapons' perfect-parry cards; Grapple; Maelstrom (the Magnet), protocol 590; bots and the wiki, Dec 1, 2026). Owner picked four cards:
**Grapple** and **Phase Shift** (Dodge), **Magnet** and **Bubble** (Parry).

## Decisions (owner, Dec 1)

| Question | Decision |
|---|---|
| Rarity | **Very Rare**, any class |
| Limit | One swap per move: taking a Dodge swap takes the other Dodge swap out of the pool (same for the Parry) |
| Magnet and red shots | Red aimed shots aren't caught; they still hit (Bubble: they aren't slowed or soaked either) |
| Weapons and the parry | A swap keeps the **combo cancel** (raising it resets attack chains). Weapons get **no perfect-parry bonus by default**: the Frost Lance's Rime Counter, the Vowguard's Faith, the Arc Knuckles' Counter Hammer and the Fuma's Reversal/kept star each move to a Rare card for that weapon (step 3) |

## Shared rules

- A swap card replaces the move on the same key, with the same cooldown.
- Cards that only work with the old move leave the pool once you hold a swap: Wide Guard, Riposte, Counterstance and Light
  Guard leave with a Parry swap; Reinforced Guard stays (it adds to the swap's soak); Ghost Step stays (it triggers on any dodge).
- Bots: each swap has its own bot rule (BotMoveSwaps.cs).
- Wire: the cards are already sent, so owning a swap costs nothing; each move adds its own replicated fields.

## Dodge swaps (today: 95 px dash, 0.22 s invulnerable, 1.1 s cooldown, sprint, wall kick)

| Card | What it does | Numbers (proposed) |
|---|---|---|
| **Grapple** | Fire a hook at the cursor. Held on a wall, prop, pillar, heavy enemy or boss, you **swing** on the rope; let go to fly off. A light enemy is yanked to you and stunned. A miss returns the hook. | Range 420 px, hook 1400 px/s; swing: reel 220 px/s to 105 px, pump 750 px/s² to 1100 px/s, +25% on letting go, glide; invulnerable while swinging (3 s most); 2.2 s cooldown from letting go (none on a miss); yank stun 0.6 s; no sprint |
| **Phase Shift** | You don't dash: you go ghostly where you stand. Shots and melee pass through you; you move at half speed; you can't shoot. | 0.6 s intangible, 1.6 s cooldown; hold to sprint keeps working after it; no wall kick |

## Parry swaps (today: held 110° shield, 150 soak, perfect parry reflects shots and slows the world)

| Card | What it does | Numbers (proposed) |
|---|---|---|
| **Magnet** | While held, enemy shots near you bend into orbit around you instead of hitting (bosses' big shots too, red aimed shots no). Release flings every held shot toward the cursor as your own, in a tight spread. | Pull radius 110 px, holds up to 8 shots, flung at 700 px/s for 1.5x the shot's damage; 70% move speed, can't shoot; 0.8 s cooldown after release; a 9th shot hits you normally |
| **Bubble** | A 360° dome instead of the arc. It doesn't block: shots inside it slow to 25% speed so you can walk out of them. Melee enemies are pushed out. | Radius 70 px, soaks 60 (a slowed shot that still hits costs its damage to the dome first), 3 s lockout on break; no perfect parry; full move speed, can't shoot |

## What was built (steps 1-2)

- Cards and pool: `MoveSwaps.cs` (`Stats.Dodge`/`Parry` from the cards, so no wire for owning one); `ShieldCard` on Wide
  Guard, Riposte, Counterstance, Light Guard.
- Phase Shift: as above; `Player.PhaseShiftT` in the player snapshot (protocol 589).
- Bubble: as above; the shield's own code with a full circle (`HalfArc` = pi), the dome's reach for blows, 60 soak, no
  perfect parry or Mirror Guard; shots slowed in `MoveBullets` on every game.

## Steps

1. ~~Core: the card defs, pool rules, wire, protocol bump; suite `moveswaps`.~~ Done.
2. ~~Phase Shift and Bubble: logic, look, sounds, previews.~~ Done.
3. ~~Weapons' perfect-parry bonuses move to Rare weapon cards~~ Done: Rime Counter (Frost Lance), Steadfast Faith (Vowguard), Counter Hammer (Arc Knuckles), Star Thief (Fuma Shuriken: only the kept star; Reversal and the star catch happen on raising the parry, not on a perfect one, so they stay).
4. ~~Grapple~~ Done (Grapple.cs). Reworked into a swing (owner, Dec 1 2026; protocol 596): hold to swing round what it bites (heavies and bosses too), let go to fly off; your own game runs the swing, the host holds you untouchable until `WeaponAlt.GrappleLet`. Before that: played out on the host from the existing Alt message (`WeaponAlt.Grapple`) and knockback, so no wire change. Not built: the free dodge on reaching a wall (the reel is the host's knockback, so your own game doesn't see the arrival).
5. ~~Magnet~~ Done as **Maelstrom** (Maelstrom.cs): the game already has a Magnet and a Lodestone gadget, so the card took a name of its own. Shots spiral in (the bend tightens with closeness and speed, so a fast shot can't circle you forever), are caught at 40 px, and fly as needles on letting go. Protocol 590 (`Player.MaelstromN`).
6. ~~Bots, Training, wiki~~ Done: smart bots use each swap their own way (BotMoveSwaps.cs: Phase Shift when a hit can't be walked out of, Grapple to hook a light enemy when calm, Bubble raised under fire and held while shots are inside, Maelstrom collects shots and turns on the nearest enemy to fling them); a wiki topic, Move swap. Training drills are left as they are: everyone in a drill is a plain recruit with no cards, so the swaps never apply there.
