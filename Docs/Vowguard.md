# Vowguard (Healer Knight, 4th weapon)

Status: built (protocol 453); **moves reworked** to the owner's chains (protocol 660, `Docs/VowguardRework.md`). First mockup: https://claude.ai/artifact/Ca5cn1c4Hd88ZnakEtqT49 (`Docs/Mockups/vowguard.html`).
Look: Radiant, with springs, wind-ups, hit-stop, body twist, afterimages, a stance-switch twirl and an idle sway (mockup
https://claude.ai/artifact/Az1cwjCX5DxnEpfYtXNx4X, `Docs/Mockups/vowguard-models.html`; the owner picked look C and all the motion).

## The owner's decisions

- A sword and shield for the Healer Knight with **two stances**: **Valor** uses the blade and shield offensively, **Sanctuary**
  mainly blocks and uses the shield defensively.
- Each stance plays a **combo the player customises** from a pool of moves.
- A chain holds **up to 10 steps**, and steps are **easy to add and remove**.

## How it works

- Alt (the weapon-action key) switches stance; each stance keeps its own place in its chain (like the Nodachi).
- **The switch acts:** into Sanctuary the shield **Slams** down (small shots within 120 px pop, foes are shoved); into Valor
  it **Snaps** out and back (20 to everything in a 220 px line). Each every 6 s; while one cools down the switch is plain
  (into Valor the rim shoves what's on you).
- Fire plays the next step. The chain starts over 0.8 s after a step ends without a press, and after its last step.
- Any move of a stance can go anywhere in its chain, repeats allowed; finishers don't end the chain.
- **Faith** (0-6): Valor links light one per enemy hit, Sanctuary one per shot the shield stops; with the Steadfast Faith
  card a perfect parry fills it. A finisher spends it all: +3 damage on its last hit and +2 on each of its heals per Faith.
- Sanctuary: 80% speed, and small shots in a 100° front arc always stop on the shield. Valor's shield doesn't guard.
- Raising the parry starts both chains over.
- Extra projectiles: +15% damage and healing on every step.

## The moves

| Stance | Move | What | Default chain |
|---|---|---|---|
| Valor | Edge Cut | 16, a 110° cut, 115 px | 1 |
| Valor | Backhand Cut | the cut back the other way | 2 |
| Valor | Rising Cut | 16, small foes are thrown up | 3 |
| Valor | Shield Toss | bounces through 3 foes (14) to a hurt ally (heals 10; you, if only you are hurt), then home | 4 |
| Valor | **Vow Lance** (finisher) | 40 down a 340 px line; allies it crosses heal 10 | 5 |
| Sanctuary | **Halo** (finisher) | 160 px: allies get a 15 HP ward and heal 10, foes are pushed out | 1 |
| Sanctuary | **Rampart** (finisher) | a crescent wall of light 84 px ahead for 3 s: stops shots coming in, heals 3 a second behind it | 2 |

Numbers are in `Core/VowguardMotion.cs` (moves) and `Core/Vowguard.cs` (the switch).

## The chain editor

The weapon's detail box in the lobby has **EDIT CHAINS** while the Vowguard is picked. It opens over the loadout's right
column (as Saved loadouts does) while the preview on the left plays the chains:

- Each stance: its steps as up to ten keys, then its moves. Click a move to add it to the end; click a step to select
  it, and the next move clicked replaces it. `<` `>` move the selected step, `X` removes it (the last step when nothing is
  selected), `CLEAR` leaves one step.
- `DEFAULT` puts both chains back (also what bots play, and what a chain saved with the old moves loads as).
- The chains are saved in the profile (`vgchain` line), shared with the lobby (`Msg.Cosmetics`, `Msg.Lobby`) and sent with
  the run's start (`Msg.Start`), so every screen draws everyone's pips.

## Ideas not built

- Its own sound bank (the moves use the Twin Blades', Lance's, Greatsword's and Censer's sounds for now).
- A Rare upgrade card for it.
- Balance: the default Valor chain measures 71 damage a second (the old one 74, the Lightbringer 58). Sanctuary's two moves
  are both finishers, so it gives a lot of ward and healing.
