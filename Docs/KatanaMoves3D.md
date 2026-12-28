# Katana: its moves in the 3D view

Status: **built** (Dec 2026). The owner picked a **mix** of the mockup's three sets: quick draw for the small cuts, two hands for the big ones.
The steps, damage and timing: [`KatanaCombo.md`](KatanaCombo.md).

| Step | How it's drawn |
|---|---|
| Idle | a hand on the sheathed grip, low |
| Slash 1 | out of the scabbard, across them |
| Slash 2 | down off the shoulder |
| Slash 3 | flat, back across at the waist |
| Slash 4 | from the floor, up through them |
| Slash 5 | both hands, straight down the middle: the beat to parry on |
| Engetsu | a step, then all of it turns, the blade at the end of both arms |
| Momentum Burst | over the head, off the floor, and into it |
| Dash | drawn through them and past, the arm flung wide |

- When nothing follows, the blade goes back into the scabbard. It also waits there while a Ninja casts ([`NinjaMoves3D.md`](NinjaMoves3D.md)).
- **The trail** is the blade's real path through the air, in **ink** (the owner's pick): a loaded brush, solid at the blade, its hairs parting as it
  dries, edged steel for the slashes and the dash and rose for the two big moves.

`Game/Views/Models/KatanaMoves.cs`: each move is a line of poses in time (`KtMoves`: hand, blade, body turn, lean, crouch, feet), run through
smoothly from wherever the last one left you. A pose's y is to the figure's **right**: take its frame from `KtAxes`, never `V2.Axes` (that gives the left).
`Tools/Preview/katana.sh` makes the clips.
