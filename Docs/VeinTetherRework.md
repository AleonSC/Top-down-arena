# Vein Tether rework (design)

**Status: built (Jan 1). The owner picked `beat` (Heartline, Fire) and `lamprey` (Lamprey, Alt)** on the [pick page](https://claude.ai/artifact/RfqVAwepBbvgGraQugjn91). Rules: `Core/Heartline.cs`, `Core/Lamprey.cs`; look:
`Game/Views/Models/VeinMoves.cs`; sounds: `Game/VeinSoundBank.cs`; clips of the real thing: `Tools/Preview/veinclip.sh`. The mockups (`Tools/Preview/veinmock.sh`) are still there. The built numbers are at the end.

## Before

- Fire: an instant beam, 350 px, 4 damage every 0.08 s (50 DPS) to the first enemy; 40% of it heals you and the nearest ally. The hands stay still, the ally gets no
  vein of their own, letting go does nothing.
- Alt, Snap (6 s): the beam breaks and the last 2 s of damage lands again. One small ring: it reads as the beam stopping.

## Fire (one)

The owner wants to keep the tracking beam (Jan 1), so each Fire is one: held, 350 px, on your aim, hitting the first enemy on the line; swung to the next one, it cuts
whoever is in between. The clips keep it on an enemy that walks across, swing it over a second to a third, and let go.

| Look | What | First guess |
|---|---|---|
| `beat` Heartline | A vein for a beam, a heart in your other hand. Each beat you keep it on the same enemy it swells and winds round them (three steps); move off or let go and what has built up bursts. The ally has a vein of their own | 40, 55, then 70 DPS (a beat every 0.4 s); burst 10 a step in 62 px; heals 40% |
| `twine` Twin Veins | A vein out of each hand, wound round each other into one beam; kept on the same enemy it winds tighter, until it drills through to everyone behind. Move off and it slackens | 40 to 70 DPS over 1 s, then pierces to 420 px; heals 40% |
| `stream` Bloodstream | The beam draws a river out of them, round you and over the ally; let go and the coil flies open as a wave | 45 DPS, 24 in 200 px at the end, heals 40% |

Dropped: the first Fires (a hook that branched on its own, two veins smashed together), which weren't beams on your aim.

## Alt (one or more; in place of Snap)

| Look | What | First guess |
|---|---|---|
| `rebound` Rebound | Veins to the ally behind and the enemy ahead sling you feet first into the pack; you flip off and snap back, landing by the ally in a healing splash | 40 in 88 px, heals 25 in 80 px, 7 s |
| `lamprey` Lamprey | A giant lamprey bursts from your arms, swallows the line, drinks three gulps, rears up and pours the blood over the ally | 12 a gulp, 300 px, heals 35 in 90 px, 9 s |
| `tree` Heart Tree | Your vein takes root: a tree of vessels with a beating heart latches onto everyone in 118 px, drinks three times while it drags them in, blossoms and bursts | 10 a drink and 25, heals 8 a drink and 10, 10 s |
| `cradle` Cat's Cradle | You weave a net between your fingers, throw it over the crowd, haul it shut and wring it out | 20 and 30 in 88 px, held 0.8 s, heals 30, 9 s |
| `wire` Bloodline | A barbed vein goes taut between you and the ally; you dash round and sweep it through everyone, then pluck it: all are thrown up, both of you heal | 22 a cut, 25 for the pluck, heals 20 each, 7 s |

Heavies and bosses take the damage but aren't moved, lifted or dragged.

## Built

| What | Numbers |
|---|---|
| Heartline | 350 px, 3.2 damage every 0.08 s (40 a second). Every 5th tick on the same enemy is a beat: +25% to them, three at most (70 a second). `weapondps`: 77 |
| Its burst | 10 a beat to everyone in 62 px, shoved 34 px; after three beats they're thrown up. Set off by two missed ticks in a row, letting go, their death, or the Alt; going down or changing weapon just loses it |
| Its heal | 40% of ticks and burst, split with the nearest ally in range (Red Thread adds 15% of the damage) |
| Lamprey | 9 s; a 300 px line, 34 px to each side, out at 0.25 to 0.46 s; gulps of 12 at 0.66, 0.86 and 1.06 s; lets go at 1.24 s; 35 health in 90 px at 1.56 s; the beam is back at 1.95 s |

- Only the main beam's first enemy has the heart; whoever Pierce or Barrage reaches takes the plain damage.
- The Lamprey pours over the most hurt ally within 320 px; over you if none is hurt. It pours even if it caught nobody.
- Heavies, bosses and what never moves take the gulps while they're on the line, but aren't dragged.
- Everyone's screen draws the beam itself; the beats, the burst and the Lamprey are effects (`FxKind.Heartline`, `FxKind.Lamprey`), so the protocol is the same.
