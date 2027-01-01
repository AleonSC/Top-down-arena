# Blood Lash rework (design)

Status: **mockup, waiting for the owner's picks** (Jan 1). Nothing is in the game. What is built today: `BloodLashChains.md`.

## The owner's ask (Jan 1)
- Reworks of the Blood Lash, shown as mockups, with an **Alt attack** (today's Alt, Martyr's Leash, is a hold that taunts and soaks).
- So: one chain and a strong Alt, no stances, as on the Storm Hammer.

## Mockup: the pick page
<https://claude.ai/artifact/TFnkccrSXbXRt6KbCWNUxd>. Picks are in its db (`picks`): `alt-hangman`, `alt-cyclone`, `alt-serpent`, `alt-thousand`, `alt-constrict` or `today` (the Alt), `chain-lash` (the chain built).
Clips: `Tools/Preview/lashmock.sh 1 <clip> ...`; `today` and `today-alt` play the built ones in the game, the rest is acted out.

Kept from today: hits hook blood chains (up to 4 links an enemy), the last step spends them for damage and Clot, the tip taunts.
Damage and times are first guesses. Today: 142 to one enemy every 1.59 s with 4 links and no tip hits (89 a second); the proposed chain 304 every 3.52 s (86 a second).

| Clip | The chain | What | First guess |
|---|---|---|---|
| `c-flay` | Flay | a stepping forehand, a sheet of blood behind it | 52 in 185 px, +1 link (+2 tip, taunts), 0.62 s |
| `c-undertow` | Undertow | spins low, a full circle at the ankles: trips them and drags them in 20 px | 52 in 180 px, +1, 0.8 s |
| `c-crossfang` | Crossfang | a figure eight overhead, two cracks that cross | 40 x 2 in front (92°), +1 each, 0.86 s |
| `c-reap` | Reap (finisher) | ropes the chained, spins them in over his shoulder and bursts them | 40 + 20 a link, links to Clot, 1.24 s |
| `c-spine` | *Spine Splitter* (spare) | leaps and splits the floor; blood thorns run down the line | 90 in a 230 px line, +2, 1.04 s |
| `c-impaler` | *Impaler* (spare) | the lash goes stiff as a lance, runs them through, shoots barbs, rips out | 45 + 45, +2, 1.0 s |
| `c-viper` | *Viper* (spare) | the tip strikes from enemy to enemy, six of them | 30 each, +1, 0.98 s |

| Clip | The Alt (one of them) | What | First guess |
|---|---|---|---|
| `a-hangman` | Hangman | coils one enemy, slams it down behind him, then over his head onto the crowd | 80 + 100 in 130 px, stun 0.7 s, 9 s |
| `a-cyclone` | Red Cyclone | whirls it overhead; everyone near is carried round him and brought down | 3 x 25 + 90 in 180 px, stun 0.7 s, 10 s |
| `a-serpent` | Blood Serpent | drives the lash into the floor; it comes up under them as a serpent and bites down | 50 + 120 in 130 px, stun 0.6 s, 10 s |
| `a-thousand` | Thousand Lashes | ten lashes in a second, then one overhead; thorns out of every enemy | 10 x 14 + 80 in front (190 px), stun 0.6 s, 9 s |
| `a-constrict` | Constrictor | one coil round the whole crowd, three squeezes that feed him, then it bursts | 3 x 30 + 90 in 92 px, heals 2% a squeeze, 10 s |

Each Alt would give 1 Clot for every enemy it hits (up to the usual 5). Heavy enemies and bosses are hit but not carried: Hangman slams the lash itself, Cyclone and Constrictor leave them where they stand.

## Open
- Which Alt, and whether Martyr's Leash goes or stays as an upgrade card.
