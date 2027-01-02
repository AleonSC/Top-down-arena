# Arcanist: telekinesis, runes and enchantments

Status: **hidden for now** (`KitDef.Hidden`; Jan 2, 2027). **step 1 built** (Nov 21, 2026; protocol 462); Healer key 2 Possess built (Nov 29, protocol 569): one weapon, 1st ability and ultimate per role, the Kinetic Field passive,
looks and icons. DPS weapons 2-3 built Dec 1 (Rift Orb, Grimoire; see below); DPS abilities 2-3 built Dec 1 (Sigil of Ruin, Phase Step; protocol 586). Next: more weapons and abilities per role (each role has two locked weapon keys and two locked ability keys),
class cards, bot Alt rules. Numbers are first guesses. Previews: `ARCANIST=tank|healer|dps Tools/Preview/shot.sh x hud`,
`KIT=7 Tools/Preview/shot.sh x kitgrid`.

## The class

A mage who moves things with their mind and writes runes in the air: violet force, gold glyphs. Indigo robes, a deep hood with
a gold circlet. It floats just off the floor instead of running (3D view, looks only: `Floats` in `Game/Footsteps.cs`). Health x0.9, speed x1.0. Passive **Kinetic Field**: enemy bullets within 90 px fly at 75% speed.

## Kit (decided Nov 21)

| Role | Weapon | 1st ability | Ultimate |
|---|---|---|---|
| Tank | **Orbit Shards**: 4 shards circle you cutting small shots; Fire flings one out and back; Alt held: Shard Guard (stops every blockable shot at 46 px, you at 55% speed; let go: Refract fires up to 12 caught shots back); Alt tapped: Prism Lance (spear 300 px, 30 a hit, 5 s) | **Kinetic Grasp** (12 s): lift up to 4 enemies at the cursor into a knot that blocks shots until they die or you throw it; thrown, it bursts (60 px, 35) | **Grand Sigil** (75 s): 200 px circle that slows and taunts; runes rise round each enemy inside (cast or stepping in), circle it, then bind it 2.5 s (no moving or shooting; 3 s before it can be bound again); enemy shots freeze on its rim and fly back out when it ends |
| Healer | **Glyph Stylus** (reworked Nov 28, `Core/GlyphStylus.cs`): two sets of five orbiting glyphs; Harm glyphs stick to an enemy and burn (6/s for 4 s, seal 10), Mend glyphs stick to an ally and heal (5/s, seal 8); Alt switches set, only the stowed set reloads | **Arcane Tether** (12 s): pull the ally nearest the cursor to you, untouchable on the way, +30 health | **Sanctum Sigil** (80 s): 170 px circle following you, 25 HP/s, six rim runes that burst on enemies |
| DPS | **Dancing Blades**: 3 swords; Fire sends one to dance 1 s on the cursor's enemy (4 slashes); Alt recalls them all | **Telekinetic Crush** (toggle, force meter): a 70 px grip follows the cursor carrying up to 6 enemies (6/s) and catching shots; let go still to slam (30 +10 per other), on the move to fling them into walls (25); caught shots fly back as blades (TelekineticCrush.cs) | **Runic Array** (65 s): a rune rift behind you for 6 s pours 10 homing swords a second (8 each) at enemies within 130 px of the cursor, no Fire needed (mockup B, Rift) |

Names: the Healer's 1st ability was drafted as "Lifeline", already the Healer Soldier's ultimate, so it is **Arcane Tether**.

## How it's built

- `Core/Arcanist.cs`: everything above. The shards and blades are weapon companions (`MinionKind.OrbitShard` / `ArcBlade`),
  moved by `MoveArcane`; their Alt goes through `Msg.WeaponDash` (52-54). Kinetic Field and the sigil's rim are a speed share
  on enemy shots in `MoveBullets` (`ArcShotSpeed`, on every game from the replicated players and zones).
- `Game/ArcanistLook.cs`: the looks; the model's palette, mantle and hood are cases in `CharacterModels.cs`.
- Test: `Tools/SimTest/run.sh 1 1 arcanist`.

## Possess (Healer 1st ability, key 2; built Nov 29, protocol 569)

`Core/Possess.cs`, mockup `Docs/Mockups/arcanist-possess.html`. 14 s: your spirit takes over the regular enemy nearest the
cursor (360 px; Force Pact's `CanPact`) for 5 s. You move it at your own speed; Fire is its attack (`ThrallAttack`, twice a
thrall's rate, no 75% cut). Soul Siphon: 50% of its damage heals the most-hurt teammate within 300 px, the statue included.
The body is a statue at the cast spot: enemies never target you or it (solo they wander and hold fire); stray shots hit the
host in full and the statue at 50%; anything else that would hurt you hurts the host. Ends on time, the key again, the
host's death, going down or the wave's end: back to the statue, the host hollowed (-30% max health, 1.5 s stun). Nobody in
reach: 80% of the cooldown back. Mastered: 7 s. Decided Nov 29: key 2 (Tether stays on key 1), solo enemies wander, the
statue takes 50% from stray shots.

## DPS weapons 2 and 3 (built Dec 1)

The DPS Arcanist's two locked weapon keys, now open. Decided Dec 1: 2 orbs out at once, the pull takes regular enemies and only
slows heavy ones, Alt holds the Grimoire's page; the Singularity Orb was renamed **Rift Orb** (the Singularity is the wave-40
boss). Numbers are first guesses, raised after a DPS measure, then raised again on the owner's ask (single target: Rift Orb 95, Grimoire 93; Dancing Blades 117).

**Rift Orb** (`Core/RiftOrb.cs`). Fire (0.8 s) lobs an orb at the cursor (420 px/s, up to 380 px). Where it lands it opens
for 4 s as a 60 px well (area cards widen it) that pulls in regular enemies (170 px/s), slows heavy ones by 40%, leaves bosses
be, and grinds everything inside for 20 a second. 2 orbs at most: a 3rd shot collapses the oldest. **Alt** collapses every orb
you have out: 45 damage, +8 for each enemy inside (up to 5), in 80 px, then a shove outward. An orb whose time runs out
collapses at half. Each extra projectile: +1 orb out, and every orb 20% stronger. Bots collapse with 3 enemies inside (2 when
in danger). Each orb is a zone (no protocol field).

**Grimoire** (`Core/Grimoire.cs`). A spellbook companion at your shoulder; the page lives in the book (`Minion.Stacks`). Each
Fire (0.25 s) casts the open page, then turns to the next: **Bolt** (piercing bolt, 40, 2 pierces) → **Chain arc** (the enemy
nearest the cursor for 34, then 2 jumps within 120 px) → **Nova** (90 px ring round you, 30, a small shove). **Alt** holds
the page: Fire repeats it at 60% until Alt again. Each extra projectile: Bolt +1 bolt (fanned), Chain +1 jump, Nova +1 ring
(wider, 0.15 s later). Bots hold the Nova when 3 enemies are within 90 px.

Looks: `Game/RiftGrimoireLook.cs`; preview `ARCANIST=rift|grimoire [GRHELD=1] Tools/Preview/shot.sh x hud`. Test:
`Tools/SimTest/run.sh 1 1 riftgrimoire`.

## DPS abilities 2 and 3 (built Dec 1, protocol 586)

The DPS Arcanist's two locked ability keys. Chosen Dec 1: Sigil of Ruin (key 2) and Phase Step (key 3). Numbers are first guesses.

**Sigil of Ruin** (14 s): marks the enemy nearest the cursor (within 450 px of you; bosses too) with a gold glyph for 5 s. It
stores 40% of all damage the enemy takes, then bursts: the stored amount on it, half to everything within 80 px. If the enemy
dies before then, it bursts at once. Nothing in reach: 80% of the cooldown comes back. Mastered: stores 55%. Plays well with
Dancing Blades and Runic Array, which land many small hits on one target.

**Phase Step** (8 s, 2 charges): blink up to 220 px toward the cursor (not through walls). A rune stays where you started and
blows up 0.6 s later (35 damage in 70 px, a small shove). You can't be hurt during the blink. Mastered: 3 charges.

Built: `Core/SigilOfRuin.cs` (the mark in `Enemy.RuinT`/`RuinStored`, replicated by `SyncEnemy`'s `EnRuin`; `RuinStore` from
`HurtEnemy`, the burst from `TickEnemy` or `OnKill`) and `Core/PhaseStep.cs` (your own game blinks you as Blink does; the host's rune
in `phaseRunes`); looks `Game/SigilOfRuinLook.cs`, `Game/PhaseStepLook.cs`; preview `ARCANIST=ruin [ZOOM=1.7] shot.sh x hud`; test
suite `arcdps`.

## Open questions

- Shard Guard has no limit beyond the slow: add a meter if it proves too safe.
- Class cards (e.g. a wider Kinetic Field, more shards) and the bots' Alt rules (they never use Shard Guard or the recall yet).
