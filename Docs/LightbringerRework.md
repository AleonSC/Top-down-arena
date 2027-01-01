# Lightbringer rework (design)

Status: **third rework built** (Jan 1): the owner picked **Halo Turn** as a new third step and **Searing Dawn** (Alt). It builds on the second rework (Dec 31: **Daybreak**,
the shafts and column); the first rework (at the end) is replaced, its Sunlance, crescents and Sundial ring deleted.

## Third rework: picked from these (Jan 1)
The owner wants **no stance change** on the Lightbringer: one chain, and an **Alt that heals and damages** (Blinding Dawn, the Alt before, dealt no damage). Picked: the
chain Dawn, Mercy, Halo, Noon and `flare`; the rest is only in the mockup. Pick page: https://claude.ai/artifact/BrtMW8Yrd21qj4cqzsLJmg (db `picks`).
Clips: `Tools/Preview/lightmock.sh 1 <id> ...` (`ShotLbMock.cs`); `today` and `today-alt` are played by the game.

| Id | Chain move | What | Numbers |
|---|---|---|---|
| `c-dawn` `c-mercy` `c-noon` | today's three | | as built |
| `c-halo` | Halo Turn, a third step | a full turn; a ring of light runs out and pops shots | 18, ring 130 px heals 6 |
| `c-sunfan` | Sunfan, in Mercy Cut's place | a backhand that throws five rays | 10 a ray, 215 px, heals 8 |
| `c-sunray` | Sunray, in Halo Turn's place | a thrust that shoots a ray; each foe hit sends a mote of light to an ally | 22, 260 px line, 4 a mote |
| `c-sunset` | Sunset, in Noon's place | a leap, the sun brought down on the blade's end | 45 in 84 px, heals 20 |

| Id | Alt | What | Numbers (9-12 s cooldown) |
|---|---|---|---|
| `blades` | Sunblades | six swords of light: four fly through foes, two stand by the most hurt allies | 4 x 18, heals 2 x 25, 300 px |
| `blacksun` | Black Sun | a black sun drags foes in and bursts; a mote flies to an ally off each | 30, pulls 205 px, 4 a mote |
| `sunfall` | Sunfall | a leap on wings of light, a landing that hits everyone | 40 in 98 px, heals 20 |
| `rise` | Second Sunrise | a rising cut sends a wave of light ahead | 28 in a 200 px fan, launches, heals 15 |
| `streak` | Sunstreak | a dash through them and back; motes to allies | 14 + 18, 190 px, 4 a mote |
| `sundial` | Sundial | the sword planted: a pool of sunlight | 24, then 8/s to foes and 7/s to allies, 118 px, 2.6 s |
| `flare` | Searing Dawn | today's Blinding Dawn, now with damage | 24 in 200 px, stun 1 s, heals 15 |

## Built
- **Dawn / Mercy:** cut 16, then a shaft 105 px out, 22° left / right of the aim, 0.25 s after the click: 40 px, 14 damage, heals 8.
  Mercy's also wards 12 HP for 3 s (owner: "Second shaft wards").
- **Halo Turn:** 0.62 s; lands 0.24 s in: 18 to everyone within the blade's reach (80 px) all round, a light pip each, and a ring out to 130 px that pops shots (not red)
  and heals the allies in it 6 (not you).
- **Noon Sunburst:** 1.12 s; the column falls 105 px ahead at 0.66 s: 84 px, 45 damage, launches, heals 20, you 5 anywhere.
  Radiant: 130 px, heals 40, wards everyone in it (you too).
- **Searing Dawn:** 9 s cooldown; bursts 0.5 s after the key: 200 px, 24 damage (bosses too), pops shots (not red), stuns 1 s (not bosses), heals 15, you too.
- **Damage a second:** the chain measures 49 on one target (58 with three steps: Halo Turn is for crowds); Searing Dawn adds 24 every 9 s to each foe near.
- `+1`: +1 shaft fanned outward on Dawn and Mercy, Halo Turn 15% harder, +30 px ring and column. Daybreak card: +30% gauge and Searing Dawn heal.

## Second rework: mockups
Picked from these (`Tools/Preview/lightmock.sh`, clips on the pick page: <https://claude.ai/artifact/NTmkFxnpVF8uRrQUEcqGwz>).
The light gauge and the Radiant third press stay with whichever Fire is picked; the new Alts run on a cooldown, so light then
only powers Radiant. Numbers are first guesses.

| Id | Fire | What | Numbers |
|---|---|---|---|
| `sparks` | Struck Sparks | cut, backhand, rising spin; every enemy cut sheds a spark that flies to a hurt ally | 18 / 18 / 30, spark heals 3-6, ~60 DPS |
| `daybreak` | Daybreak | each cut drops a sunlight shaft where the blade points; third: a column | 16 + 14 shaft, column 45 in 84 px, heals 8 / 20, ~58 DPS |
| `bell` | Morning Bell | the sword flipped, struck with the hilt; each blow tolls a ring | 20 / 20 / 40, rings 70-170 px, heals 3 / 3 / 14, third stuns, ~57 DPS |

| Id | Alt (in place of Sunlance) | What | Numbers |
|---|---|---|---|
| `arise` | Arise | a leap on wings of light to a fallen or hurt ally, who is knighted | ~12 s, 300 px, revive or 40% HP, +25% damage 5 s |
| `guardian` | Guardian Blade | a sword of light by an ally: swats shots, cuts attackers, heals | ~10 s, lasts 5 s, cuts 14, heals 5/s |
| `flash` | Blinding Dawn | sword to the sky: a sunburst blinds, pops shots, heals | ~9 s, 200 px, stun 1.2 s, heals 15 |
| `path` | Sunpath | a road of light to an ally; run it | ~10 s, lasts 4 s, +40% speed, heals 6/s, burns 10/s |

---

## First rework (Nov 2026), replaced

Status was: **built** (protocol 208) with Sunlance as the alt; Dawnguard was not built. Mockup: `Docs/Mockups/lightbringer-rework.html` (built on the Twin Blades mockup engine: posed sword arm, trails, hit sparks, a scrubbable replay, a playable Try it, and a loop of each move, covering the chain, the
radiant finisher and both alt-attack candidates).

## Looks
The Sundial (Noon), Sunrise (crescents), Spear (Sunlance) and Hex plates (ward) from `Docs/Mockups/lightbringer-looks.html` are built (`Game/LightbringerFxLook.cs`, protocol 215).

## Built differently
- Dawn and Mercy take 0.4 s each (a press counts 85% through, so 0.34 s apart), not 0.45 s; Noon 0.62 s. About 1.3 s a chain.
- A crescent still stops at the first ally it heals or wards (as the old crescent did), so it doesn't heal a whole line.
- The Sunlance has no self-target; with fewer than 4 pips or no ally in reach the key only flashes a small red ring.
- The sword is drawn by `Game/LightbringerLook.cs` in every state, held at the ready when idle (the model leaves its own sword and arms out).

> The Lightbringer stops being one cut on repeat. It is a three-step healer chain, **heal, protect, group heal**, the
> light gauge powers the finisher, and the weapon-action key gets an alt attack.

## The chain
| Step | Shape | Time | Damage | Healer job | Light |
|---|---|---|---|---|---|
| Dawn Cut | 100° cut + crescent (pierce 2) | 0.4 s | 17 + 12 | crescent heals allies it passes +6 | +1 / enemy |
| Mercy Cut | 100° backhand + crescent | 0.4 s | 17 + 12 | crescent wards allies it passes: 12 HP shield, 3 s | +1 / enemy |
| Noon Sunburst | blade planted, 140 px ring, 60 px knockback | 0.65 s | 22 | allies inside +10, you +5 | +2 / enemy |

- Fixed order; fire during a step queues the next; 0.8 s without swinging resets to Dawn.
- Mercy's ward reuses the Energy Ward shield (`Player.ShieldHp/ShieldT`); takes the larger, doesn't stack.
- `+1` upgrade: +1 crescent fanned out on Dawn and Mercy, +30 px on the ring.

## Radiant Sunburst
The 12-pip gauge powers the **next Sunburst** instead of the next swing: 220 px ring, 3× heal (30), a Mercy ward on
every ally inside, gauge spent.

## Alt attack (weapon-action key, Left Alt): pick one
- **A. Sunlance (recommended).** Tap: a lance of light to the ally nearest the cursor within 450 px. Needs 4+ light,
  spends all of it: heals 4 per pip (max 48), 10 + 2 per pip to enemies on the line, +25% revive progress on a downed
  ally. 1.5 s cooldown. A ranged single-target heal no other healer weapon has.
- **B. Dawnguard.** Hold: 120° light arc blocks bullets in front (covers allies behind), +1 light per bullet, 50% move,
  no swings. Release after 3+ blocks fires a Sunburst. Overlaps the Greatsword guard and Quarterstaff batting.

## Code touched when built
`Knight.cs` (fire case, `LightMax` use, ResolveSwings light gain), `Ninja.cs` `LocalWeaponDash` (alt), `Entities.cs`
(chain step + timer, replicated), `GameNet.cs` (snapshot; bump `Session.ProtocolVersion`), `MeleeLooks.cs` /
`WorldRenderer.cs` (cuts, ring, lance), `Defs` description, README rows, `WeaponsByKit.cs` test.

## Open questions
1. Sunlance, Dawnguard, or both (tap / hold)?
2. Sunlance on yourself when no ally is in range? (Proposed: no.)
3. Numbers are first guesses; balance pass after building.
