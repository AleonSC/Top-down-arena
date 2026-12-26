# Heart Flail: real flail mechanics

Status: **planned** (Dec 26, 2026), nothing built. The owner's picks from the "Heart Flail real physics" mockup. Its physics, tuned and tested, is
`Mockups/heart-flail-physics.js`: step 1 ports it.

## Decisions (owner, Dec 26)

| Question | Decision |
|---|---|
| Weight | **Brutal**: about 0.35 s from pressing to the hit ahead of you (today about 0.1 s), a long shove |
| Speed is damage | **No**: every swing hits for the same, however fast the heart is |
| Hits cost speed | **Yes**: each body slows it, a shield throws it back and ends the swing |
| Chain wraps | **Yes**: it catches enemies too close for the heart; click again to yank them in |
| Third click smashes | **Yes**: overhead, over shields, with a stun |
| Throw keeps the spin | **Yes**, and **Alt again once it has landed makes it explode**, bleeding enemies round it |
| Exploding | **Ends Open Heart early**: the healing left is given up and the heart flies home |
| Damage | **26 a hit** (was 18): about 25% less damage and healing than today, paid for by the control |
| Bosses and Heavies | The chain **never catches them**: the heart glances off and keeps going |

## The moves

- **Click: Swing.** The wind-up starts when you press, not when you let go. Swings alternate sides by where the heart is.
- **Third click: Smash.** Two swings, then overhead. It lands about 95 px ahead, hits everyone within 58 px and stuns them 0.9 s. A shield doesn't block it.
- **Hold: Spin.** It takes 1.5 s to reach full speed. Let go and the heart coasts back to you.
- **Caught.** When the chain wraps a regular enemy (shield or not) it holds them up to 1.6 s. Click, or keep holding Fire, to yank them to your feet, stunned.
- **Alt: Open Heart.** From standing it's a slow lob. Out of a full spin it flies 1.7x as fast and lands harder. It hits what it passes, then roots and heals as today.
- **Alt again: Rupture.** Only once it has landed, on a new press. The heart bursts, then reels home.

The beat, the Cardiac Burst, Pacemaker, blood drops and low-health healing stay as they are.

## Numbers (first guesses)

| | Today | New |
|---|---|---|
| Swing | 18, 40 px shove | **26**, about 80 px shove |
| Smash | none | **26** within 58 px, 0.9 s stun |
| Spin hit | 9, once per 0.4 s | **13**, once per 0.4 s |
| Catch, then yank | none | **13**, then **26** and a 1.1 s stun |
| Open Heart lands | 23 within 70 px | **26** standing to **42** from a full spin, within 70 px |
| Rupture | none | **26** within 120 px and 3 bleed stacks (12 a second for 3 s) |
| Beat a hit | +10, spin +5 | +15, spin +7 |
| A blood drop heals | 4 | 6 |

Damage a second to each enemy, clicking fast or holding Fire:

| | Today | The mockup's physics at these numbers | Target |
|---|---|---|---|
| Swings, crowd of 3-5 | 30 | 20 | 23 |
| Swings, one that can't be shoved | 30 | 31 | 23: a glance costs the heart more speed |
| Spin, crowd of 3-5 | 16 | 8-9 | 12: a hit costs the spin less speed |
| Swings, enemies 62 px away | **0**: the heart passes them by | 30 | 30: catching them is the point |

Extra projectiles: 10% more chain and +1 blood drop, as today. Area upgrades also widen Rupture.

## How it works

- **`Core/HeartFlailRig.cs`** (new, plain C#): 14 light links and a heavy heart, a steady solver, no allocation. It knows only positions, circles and
  walls, so tests can run it alone.
- **The host's rig decides every hit.** `TickHeartFlail` feeds it the trigger, your aim and what's near, then turns its contacts into damage, bleed, `KnockEnemy` and `Stun`.
- **Every screen runs its own rig** for the look, pulled to the host's heart. Your own starts winding up the moment you press, so ping doesn't add to the weight.
- **Walls block attacks** already, so the heart bounces off walls, pillars and crates and the chain drapes round them. It passes over low walls. If it's caught
  behind something for 0.6 s it slips through.
- **Shields** use the enemy's own guard (`Brain.Guard`): a blocked hit wears the shield, as a shot does.
- **Network:** `HfMode` gains Smash and Caught; new fields for the phase, the heart's height and speed and who is caught; `HfAng` and `HfAim0` go. One protocol bump in step 1, holding
  the fields for steps 2 and 3 too.
- **Cost:** the mockup's rig takes 0.12-0.37 ms a tick. Goal: under 0.2 ms with five enemies in reach, and nothing while it hangs still.

## Steps

1. **The flail.** The rig, Swing and Spin at Brutal weight, hits costing speed, shields, walls, the new numbers and network fields. Both views draw the heart and chain from the rig. Open Heart works as today.
2. **The chain.** Catching, holding and yanking; the Smash.
3. **The throw.** Open Heart keeping the spin's speed; Rupture on the second Alt.
4. **The feel.** In the 3D view your body leans against the pull, lunges and swings two-handed; the speed trail, blood smears, floor cracks, sparks and sounds. Bots learn the yank, Smash and Rupture.

Each step ends with its tests, before/after pictures and README lines.

## Tests

- New suite `heartflailrig`: no runaway speeds over a minute of random input; the chain never stretches; it catches at 45-76 px at every angle; a shield ends a swing; a wall stops the heart; the cost.
- `heartflail`: each move above, on both screens.
- `weapondps` against the targets, `meleeweight`, `botweapon`, `weaponmods`, `protocol`.

## Risks

- **A long wind-up can feel like lag.** Weight is one number set (`HfFeel`), so Heavy is a one-line change.
- **The chain catching someone stops a spin.** Holding Fire yanks them free after 0.3 s and spins on. If crowds still smother it, a full-speed spin stops catching.
