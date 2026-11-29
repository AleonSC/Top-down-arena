# Arcanist: telekinesis, runes and enchantments

Status: **step 1 built** (Nov 21, 2026; protocol 462): one weapon, 1st ability and ultimate per role, the Kinetic Field passive,
looks and icons. Next: more weapons and abilities per role (each role has two locked weapon keys and two locked ability keys),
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

## Proposed: Possess (Healer 1st ability, not built)

Mockup `Docs/Mockups/arcanist-possess.html` (Nov 29). Key 1, 14 s: your spirit leaps into the regular enemy nearest the
cursor (360 px; not elites or bosses; nobody in reach: 80% of the cooldown back). For 5 s you control it: its speed, health
and attack on Fire (player-tuned: Grunt bolt 12 / 0.35 s, Spitter 3 x 9 / 0.6 s, Charger dash 22 / 0.9 s). **Soul Siphon**:
50% of its damage heals the most-hurt ally within 300 px, your statue included. Your body stays as a statue (can't move, 50%
damage; broken: downed and the possession ends). Enemies never target the host or the statue (stray shots still hit). Ends on
time, key 1 again or the host's death: the host is hollowed (-30% max health, 1.5 s stun). Mastered: 7 s, Elites too.
Open: does it replace Arcane Tether or take a locked key; what solo enemies do with no target; statue fully untouchable?

## Open questions

- Shard Guard has no limit beyond the slow: add a meter if it proves too safe.
- Class cards (e.g. a wider Kinetic Field, more shards) and the bots' Alt rules (they never use Shard Guard or the recall yet).
