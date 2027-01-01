# Ofuda rework (design)

Status: **built** (Jan 1): the owner picked **Paper Serpent** (Fire) and **Torii Gate** (Alt). Healing Talisman and Blast Ofuda are gone (the owner's OK).

## Built
- Rules: `Core/Ofuda.cs` (`TickSerpent`), `Core/ToriiGate.cs`. Looks: `Game/Views/Models/SerpentMoves.cs`. Sounds: `Game/OfudaSoundBank.cs`. Suite: `ofuda`.
- Settled while building: a stopped shot costs the serpent a charm (8 a second grow back), so it's no lasting shield; a serpent that has gone through a gate keeps the +40%
  while that gate stands, so the gate helps a Ninja alone too; one gate each.

## The owner's ask
- Mock up reworks of the Ofuda (the Healer Ninja's weapon), with an Alt too.

## Mockup
Pick page: <https://claude.ai/artifact/TnkM5nJXCLPGpD7XLxfzFb>. Picks are in its db (`picks`): one Fire, one Alt, each with a note. Clips: `Tools/Preview/ofudamock.sh 1 <move> ...`;
`today` and `today-alt` are what was built, played by the game; the rest is acted out. **Numbers are first guesses**; none of them is in the clips.

It's a ranged weapon, so it gets one Fire and one Alt, not stances.

| Fire | What | First guess |
|---|---|---|
| Triple Seal (`cling`) | quick flicks; seals stay stuck where they land. The third on one enemy joins them into a triangle that bursts and heals allies near. On an ally a seal clings and heals | every 0.3 s, 14 each; burst 40 in 80 px, allies within 140 px heal 8; on an ally 4/s for 4 s, up to 3 |
| Paper Serpent (`serpent`) | hold: charms pour out as a ribbon that follows the cursor, cuts enemies, coils round allies to heal, stops small shots | 45 a second along its length; 10/s healed |
| Spirit Rope (`rope`) | each charm hangs in the air where you aim, tied to the last. Ropes hurt, slow and stop small shots; the third closes a field that pulses | posts 4 s, three at once; rope 10 and 30% slow; field 14 damage and 5 heal every 0.5 s |
| *Healing Talisman* (before) | a charm that bursts on a hit, heals and shoves | every 0.45 s, heals 10, and 5 in 55 px; no damage |

| Alt | What | First guess |
|---|---|---|
| Torii Gate (`gate`) | a gate drops ahead: enemy shots burn on it, allies' shots through it hit harder, allies who walk through heal and speed up | 4 s; shots +40%, heals 15; cooldown 9 s |
| Paper Guardian (`doll`) | charms build a paper giant beside an ally: it takes their hits, heals them, swats, then bursts | 5 s or 80 damage, heals 5/s; burst 45 in 80 px, heals 20; cooldown 12 s |
| Five-Point Seal (`seal`) | five charms draw a star on the ground: enemies in it are rooted and hit, allies healed | 92 px radius; 45, root 1.5 s, heals 20; cooldown 8 s |
| *Blast Ofuda* (before) | a charm that sticks, then blows up | 45 in 75 px after 0.8 s; cooldown 1.1 s |
