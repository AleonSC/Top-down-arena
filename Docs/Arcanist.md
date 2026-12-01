# Arcanist: telekinesis, runes and enchantments

Status: **step 1 built** (Nov 21, 2026; protocol 462); Healer key 2 Possess built (Nov 29, protocol 569): one weapon, 1st ability and ultimate per role, the Kinetic Field passive,
looks and icons. DPS weapons 2-3 planned Dec 1 (Singularity Orb, Grimoire; see below); DPS abilities 2-3 built Dec 1 (Sigil of Ruin, Phase Step; protocol 585). Next: more weapons and abilities per role (each role has two locked weapon keys and two locked ability keys),
class cards, bot Alt rules. Numbers are first guesses. Previews: `ARCANIST=tank|healer|dps Tools/Preview/shot.sh x hud`,
`KIT=7 Tools/Preview/shot.sh x kitgrid`.

## The class

A mage who moves things with their mind and writes runes in the air: violet force, gold glyphs. Indigo robes, a deep hood with
a gold circlet. Health x0.9, speed x1.0. Passive **Kinetic Field**: enemy bullets within 90 px fly at 75% speed.

## Kit (decided Nov 21)

| Role | Weapon | 1st ability | Ultimate |
|---|---|---|---|
| Tank | **Orbit Shards**: 4 shards circle you cutting small shots; Fire flings one out and back; Alt held: Shard Guard (stops every blockable shot at 46 px, you at 55% speed; let go: Refract fires up to 12 caught shots back); Alt tapped: Prism Lance (spear 300 px, 30 a hit, 5 s) | **Kinetic Grasp** (12 s): lift up to 4 enemies at the cursor into a knot that blocks shots until they die or you throw it; thrown, it bursts (60 px, 35) | **Grand Sigil** (75 s): 200 px circle that slows and taunts; runes rise round each enemy inside (cast or stepping in), circle it, then bind it 2.5 s (no moving or shooting; 3 s before it can be bound again); enemy shots freeze on its rim and fly back out when it ends |
| Healer | **Glyph Stylus** (reworked Nov 28, `Core/GlyphStylus.cs`): two sets of five orbiting glyphs; Harm glyphs stick to an enemy and burn (6/s for 4 s, seal 10), Mend glyphs stick to an ally and heal (5/s, seal 8); Alt switches set, only the stowed set reloads | **Arcane Tether** (12 s): pull the ally nearest the cursor to you, untouchable on the way, +30 health | **Sanctum Sigil** (80 s): 170 px circle following you, 25 HP/s, six rim runes that burst on enemies |
| DPS | **Dancing Blades**: 3 swords; Fire sends one to dance 1 s on the cursor's enemy (4 slashes); Alt recalls them all | **Telekinetic Crush** (toggle, force meter): a 70 px grip follows the cursor carrying up to 6 enemies (6/s) and catching shots; let go still to slam (30 +10 per other), on the move to fling them into walls (25); caught shots fly back as blades (TelekineticCrush.cs) | **Runic Array** (65 s): a rune rift behind you for 6 s pours 10 homing swords a second (8 each) at enemies within 130 px of the cursor, no Fire needed (mockup B, Rift) |

Names: the Healer's 1st ability was drafted as "Lifeline", already the Healer Soldier's ultimate, so it is **Arcane Tether**.

## How it's built

- `Core/Arcanist.cs`: everything above. The shards and blades are weapon companions (`MinionKind.ArcShard` / `ArcBlade`),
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

## DPS weapons 2 and 3 (planned Dec 1, not built)

The DPS Arcanist's two locked weapon keys. Decided Dec 1: Singularity Orb first, then Grimoire. Numbers are first guesses
and should come out near Dancing Blades' damage per second against a group.

**Step 1: Singularity Orb.** Fire (0.9 s) lobs a violet orb at the cursor (260 px/s, up to 380 px). When it lands, it stays
put for 4 s as a 60 px well that pulls in regular enemies (heavy enemies are only slowed by 40%; bosses aren't affected, the
same rule as Telekinetic Crush) and deals 8 damage a second to everything inside. **2 orbs at most**: a 3rd shot collapses the
oldest. **Alt** collapses every orb you have out: 25 damage, +6 for each enemy inside (up to +30), in 80 px, then a short shove
outward. An orb whose time runs out collapses at half damage. Each extra projectile: +1 orb allowed out. Looks: a dark core
with a violet accretion ring and gold runes falling into it; enemies being pulled stretch toward it. Bots: collapse when 3 or
more enemies are inside.

**Step 2: Grimoire.** A floating spellbook beside you. Each Fire (0.3 s) casts the open page, then turns to the next:
**Bolt** (piercing arcane bolt, 22) → **Chain arc** (hits the enemy nearest the cursor for 14, then jumps to 2 more within
120 px) → **Nova** (90 px ring around you, 18, and a small shove). **Alt** holds the page: it stays open and Fire repeats it at
60% damage until you press Alt again (a gold bookmark shows it's held). Each extra projectile: Bolt +1 bolt (fanned), Chain
+1 jump, Nova +1 ring (delayed 0.15 s). Looks: an indigo tome whose pages flip; the open page's glyph glows over the book.
Bots: hold Nova when 3 or more enemies are within 90 px.

Each step: `Core/` logic (weapon companions or zones like the other Arcanist weapons), looks, a test in the `arcanist`
suite, a `Tools/Preview` shot, README, a `CODEMAP.md` line for new files, and a protocol bump only if a wire layout changes.

## DPS abilities 2 and 3 (built Dec 1, protocol 585)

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
