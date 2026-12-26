# Katana: quick slashes, two big moves, a dash (design)

Status: **built** (Dec 2026, protocol 633). It replaces the two stance combos (Nov 2026, protocol 240-632: Hayate's dash-cuts and Senbon's
sweeps, the finishers feeding each other; in git history, mockup [`Docs/Mockups/katana-stance-cancels.html`](Mockups/katana-stance-cancels.html)).

> The main attack is a run of small slashes, then a medium move and a finisher. You can parry cancel the small slashes and keep up fast damage,
> or play out the two big moves for the crowd. Alt is a dash with almost no cooldown.

## The owner's picks (Dec 26)
- The dash gives **no protection**: movement and a cut; the parry and Dodge are the only defence.
- Medium move: a **full-moon spin** (Engetsu). Finisher: the **Momentum Burst**, which now stuns and **also scatters the caltrops**.
- The stances and the moves nobody uses any more are deleted. The Honed Edge card stays as it was (the Burst shoves farther, caltrops lie longer).
- 3D moves: a **mix**: quick draw for the slashes and the dash, both hands for the two big moves ([`KatanaMoves3D.md`](KatanaMoves3D.md)).

## The combo (Fire). Damage is x the weapon's 20.
| Step | What | Damage | Next step after |
|---|---|---|---|
| 1-5 quick slashes | 90°, 100 px, each back the other way; a 3 px shove, so they never push an enemy out of reach | 0.5x (10) | 0.11 s (0.17 s after the fifth) |
| 6 Engetsu | a 30 px step into a full-moon spin, 130 px round you, a 40 px shove | 1.4x (28) | 0.4 s |
| 7 Momentum Burst | the blade stabbed into the ground after 0.18 s (planted 0.3 s): 150 px, shoves 120 px, stuns 0.6 s (a boss about a third of it), cuts the small bullets in it, scatters 10 caltrops | 1.2x (24) | 0.5 s |

- **Parry:** raising it clears the wait and goes back to slash 1. Slashes already thrown still land; an Engetsu or a Burst still winding up never does.
- The combo starts over after 1 s without a move.
- **Caltrops** land 60-150 px round you and lie 8 s, 40 at most (then the oldest break). One stepped on deals 0.2x (4), slows to half speed for 1.5 s
  and breaks. They only lie there now: with one Burst every 1.5 s, the old fling and seeking would have made holding Fire better than parrying.
- Measured (suite `katana`): one enemy **67** a second played out, **93** parrying; six round you **236** played out, **93** parrying.

## The dash (weapon-action key)
120 px along your aim in 0.09 s, a line 32 px wide for 0.5x (10; the old one did 22, but it came once a step), ready again after 0.25 s. It keeps
your place in the combo and works between any two steps, but not while planted for the Burst or with the parry up. Past a shield it cuts from behind.

## +1 (extra projectiles)
Engetsu and the dash strike once more at 60%, two more caltrops, and a 25% wider Burst. Barrage's sword waves come with every other quick slash.

## The bot
`Core/BotKatana.cs`: taps the parry after the fifth slash (Casual 30% of the time, Good 70%, Expert 95%) unless three or more enemies are round it,
and dashes at an enemy just out of reach when nothing dangerous is in the way.

## Code
- `Core/Katana.cs`: `FireKatana` (each step), `KatanaArc`/`KatanaLine` (the cuts, as swings that draw nothing themselves), `KatanaLanded` (each cut's
  look and cue), `MomentumBurst`, `ThrowCaltrops`, `TickKatanaLater`, `HostKatanaDash`, `ResetAttackChains` (the parry), `LocalKatana` (your own game's
  dash, Engetsu's step, the Burst's plant).
- Constants: top of `Core/Ninja.cs`. Replicated: `Player.KatanaNext` (the next step), `KatanaStep` (the last move, 7 the dash), `KatanaCount` (goes up
  with each move). `FxKind.KatanaDash`, `KatanaSweep`, `KatanaBurst`, `KatanaCut`, `KatanaHitCue`.
- Look: `Game/KatanaLook.cs` and `Game/Views/Models/KatanaMoves.cs`; sounds `Game/KatanaSoundBank.cs`; hit-pause `Juice.cs` (12 ms a quick slash,
  45 ms Engetsu, 70 ms and a kick on the Burst).
