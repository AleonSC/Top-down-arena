# Elementalist: its casting in the 3D view

Status: **built** (Dec 2026). The owner asked for an audit of the Elementalist's animations and for more detail in them.

## The audit

How far the hands went from where they rested when each was cast, in the figure's units (it's about 60 tall; 2 is the sway of standing still):

| Cast | Hands before (right / left) | Hands now | Chest leans, turns | Hips sink | Off the floor | Spin |
|---|---|---|---|---|---|---|
| Fireball | 0 / 2 | 21 / 24 | 32°, 8° | 9 |  |  |
| Fireball, Alt | 0 / 2 | 28 / 17 | 28°, 30° | 5 | 3 |  |
| Waterball | 0 / 2 | 21 / 24 | 32°, 6° | 9 |  |  |
| Waterball, Alt | 0 / 2 | 28 / 16 | 28°, 30° | 5 | 3 |  |
| Earthball | 0 / 2 | 23 / 25 | 32°, 8° | 9 |  |  |
| Earthball, Alt | 0 / 2 | 31 / 17 | 28°, 30° | 5 | 3 |  |
| Radiant Orb (before Keep It Up) | 0 / 2 | 13 / 10 | 10°, 14° | 4 |  |  |
| Radiant Orb, Alt (Flare, before Supernova) | 0 / 2 | 27 / 27 | 14°, 5° | 6 | 2 |  |
| Chain Light (the cone, before Live Chain) | 0 / 2 | 13 / 9 | 16°, 24° | 4 |  |  |
| Chain Light, Alt (Storm Rod, before the Chain Wheel) | 0 / 2 | 34 / 22 | 28°, 20° | 8 |  |  |
| Arc Lightning | 0 / 2 | 16 / 17 | 24°, 34° | 7 |  |  |
| Arc Lightning, Alt | 0 / 2 | 17 / 15 | 22°, 35° | 6 |  |  |
| Nimbus | 0 / 2 | 15 / 15 | 16°, 16° | 5 |  |  |
| Nimbus, Alt | 0 / 2 | 34 / 33 | 24°, 5° | 7 |  |  |
| Static Shock | 0 / 2 | 12 / 12 | 17°, 0° | 6 |  |  |
| Static Shock, Alt | 0 / 2 | 15 / 15 | 28°, 0° | 8 |  |  |
| Ice Shards | 0 / 2 | 12 / 21 | 5°, 8° | 2 |  |  |
| Ice Shards, Alt | 0 / 2 | 18 / 16 | 3°, 10° | 3 |  |  |
| Stonespear | 0 / 2 | 30 / 33 | 42°, 34° | 11 | 6 |  |
| Stonespear, Alt | 0 / 2 | 18 / 20 | 24°, 34° | 7 |  |  |
| Wind Clash | 23 / 21 | 32 / 30 | 32°, 46° | 9 | 6 | 360° |
| Wind Clash, Alt | 0 / 2 | 35 / 37 | 9°, 23° | 3 |  |  |
| Flamethrower | 0 / 0 | 2 / 2 | 18°, 8° | 5 |  |  |
| Flamethrower, Alt | 0 / 0 | 7 / 7 | 18°, 8° | 6 |  |  |
| Water Gun | 0 / 0 | 2 / 2 | 18°, 8° | 5 |  |  |
| Water Gun, Alt | 0 / 0 | 7 / 7 | 18°, 8° | 6 |  |  |
| Gale Gun | 0 / 0 | 2 / 2 | 18°, 8° | 5 |  |  |
| Gale Gun, Alt | 0 / 0 | 7 / 7 | 18°, 8° | 6 |  |  |
| Frost Lance | 33 / 32 | 34 / 32 | 38°, 42° | 10 |  |  |
| Frost Lance, Alt | 57 / 55 | 55 / 52 | 5°, 6° | 3 |  |  |
| Aeroaegis (the spin, before Hurricane) | 0 / 0 | 0 / 39 | 16°, 4° | 7 | 4 | 360° |
| Blizzard | 0 / 2 | 35 / 33 | 32°, 8° | 8 |  |  |
| Bullet Rain | 0 / 2 | 34 / 33 | 18°, 14° | 5 |  |  |
| Conduit Web | 0 / 2 | 27 / 25 | 18°, 5° | 8 |  |  |
| Eye of Calm | 0 / 2 | 31 / 27 | 16°, 5° | 8 | 6 | 720° |
| Flame Wall | (reworked since, below) |  |  |  |  |  |
| Flash Fire | 0 / 2 | 28 / 23 | 30°, 8° | 10 |  |  |
| Flood (before its rework) | 0 / 0 | 0 / 39 | 34°, 4° | 10 |  |  |
| Gale Wall | 0 / 2 | 23 / 23 | 20°, 8° | 8 |  |  |
| Glacial Tomb | 0 / 0 | 0 / 48 | 34°, 4° | 9 | 7 |  |
| Gust Gate | 0 / 2 | 21 / 22 | 18°, 20° | 5 |  |  |
| Healing Rain | 0 / 2 | 30 / 31 | 16°, 5° | 6 |  |  |
| Lightning Rod | 0 / 0 | 0 / 42 | 22°, 18° | 8 |  |  |
| Living Bolt | 0 / 2 | 37 / 34 | 34°, 8° | 10 | 9 |  |
| Lumen Ward | 0 / 2 | 31 / 18 | 14°, 24° | 5 |  |  |
| Meteor | 0 / 2 | 33 / 35 | 30°, 8° | 8 | 2 |  |
| Rock Gloves | 0 / 2 | 22 / 20 | 42°, 8° | 12 |  |  |
| Sanctum | 0 / 2 | 28 / 28 | 18°, 5° | 9 | 3 |  |
| Static Bubble | 0 / 2 | 32 / 33 | 28°, 5° | 9 |  |  |
| Stone Colossus | 0 / 0 | 0 / 36 | 44°, 4° | 12 |  |  |
| Tsunami | 0 / 2 | 27 / 26 | 38°, 8° | 10 | 2 |  |
| Vortex | 0 / 0 | 0 / 20 | 24°, 16° | 7 |  |  |
| Water Ward | 0 / 2 | 27 / 17 | 14°, 5° | 7 |  | 360° |

(A cast from a weapon held in both hands moves the left one only.)

- **Before**: all 24 abilities and ultimates left the body standing still, and so did 13 of the 16 weapons and all but two Alts. The hands were always fists. Nothing leaned,
  sank or left the floor (a thrown ball turned the body a little), and nothing ran off the hands: only the effect in the arena said that something had been cast.
- **After**: every one has a move of its own.

## How it moves

| Cast | The move |
|---|---|
| Fireball, Waterball, Earthball | a sidearm throw, the next with the other hand; charged: both palms round the ball as it grows, shoved off; Alt: held overhead, lobbed off the back foot |
| Radiant Orb | tossed and served with a palm, met with the back of the left hand, leapt after and smashed down in both; Alt: shoved out with both palms, dragged shut in the fists, thrown open |
| Chain Light | the rod cast out and held on the chain, hauled as it burns; let go: a lash that sends the light down it; Alt: swung round overhead for three turns, then cracked down |
| Arc Lightning | the fork held up as it marks them, thrust as its bolts leave; Alt: three jabs |
| Nimbus | conducts, a downbeat for each strike; Alt: the storm gathered overhead and let break |
| Static Shock | both palms out, shaking; Alt: heaved, and thrown back by it |
| Ice Shards | a flick a shard, hand after hand; Alt: the arms swept round with the ring |
| Stonespear | leaps and slams both palms down; then each spear called off its shoulder; Alt: sends them hand after hand |
| Wind Clash | (before its stances, `Docs/WindClashRework.md`) crescents off each hand, a two-palm lance, a full spin; Alt: the arms up, turning the tempest |
| Flamethrower, Water Gun, Gale Gun | leant into the stream, weaving; a tap or the ball kicks the gun back |
| Frost Lance | its own hands, now with the hips, legs and back in every step |
| Storm Hammer | reworked since: a clip for each throw and the slam (`StormHammerRework.md`) |
| Aeroaegis | (reworked, `AeroaegisRework.md`) one arm stirs the sky round, then both haul the storm down and throw it open |
| Water Ward, Eye of Calm | spins on the spot, once and twice |
| Ice Armor | curled in tight, then thrown open as the ice breaks out (`IceArmor.md`) |
| Flood | reworked since: a leap, both fists driven into the floor, then the water hauled up out of it (`FloodRework.md`) |
| Rock Gloves, Stone Colossus | down to the floor with both hands; the last two haul something up out of it |
| Flame Wall | reworked since: wound up low, the palm dragged across the floor, then the whole wall heaved up with it (`FlameWallRework.md`) |
| Gust Gate | a ring drawn in the air with the left hand |
| Healing Rain, Lumen Ward, Sanctum, Static Bubble | arms to the sky |
| Lightning Rod | both fists driven at the floor, then hauled up to the sky with its rods (`LightningRodRework.md`) |
| Meteor, Bullet Rain | reached for and dragged down out of the sky (Meteor: held up over the head for as long as the key is) |
| Blizzard, Vortex | a breath drawn back over the shoulder, then both palms thrown out and leant into for as long as it blows; wound between the hands and let go |
| Tsunami, Gale Wall | heaved up from behind; swept up from both sides |
| Glacial Tomb, Flash Fire, Conduit Web | drawn in tight, then thrown open |
| Living Bolt | gathered in, curled up into the ball; out of its slam, a skid with one hand down (`CmMove.BoltLand`) |

With a weapon in both hands, the left lets go of it to cast. Its element runs off the hands as they go: licks of flame, drops, slivers of ice, threads of wind, grit off
the floor, arcs, rising motes. **Reduced effects** keeps the moves and drops the light and the shaking.

## Changing one

- `Game/Views/Models/SpellClips.cs`: a move is a line of poses in time (the letters are explained at its top), in the Katana's own form (`KtClip`, [`KatanaMoves3D.md`](KatanaMoves3D.md)).
  The hit of a move sits at the moment the game does it: Stonespear's slam and Flood's fists at 0.3 s, Living Bolt's ball at 0.5 s.
- `Game/Views/Models/SpellMoves.cs` plays them from what every screen already has (effects, shots, held Fire), so nothing is sent and nothing in the game waits for them.
- A new weapon needs a line in `CmCarries` and a case in `CmWatch`; a new ability only a line in `CmCasts`.
- `Tools/Preview/cast.sh look a:Meteor Fireball:tap` shows them; `CASTSTAT=1` gives the numbers above.
