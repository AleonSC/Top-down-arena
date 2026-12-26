# Katana: new moves for the 3D view (mockup)

Status: **mockup, waiting for the owner's pick** (Dec 2026). Off by default; F1 dock, World: `KATANA MOVES` and `KATANA TRAIL`.
Only the drawing changes: steps, damage, timing and protocol are as in [`KatanaCombo.md`](KatanaCombo.md).

**Why:** in the 3D view the Katana is a stiff blade held out in front; the cuts are flat on the floor and the body hardly moves.

## The moves (pick one)

| Step | 1 Quick draw | 2 Swallow | 3 Two hands |
|---|---|---|---|
| Idle | hand on the sheathed grip | blade held backward | blade low behind the hip |
| Kiri | drawn through them, arm flung wide | a corkscrew dive | from the hip, up over the shoulder |
| Kaeshi | the backhand, then sheathed | a flat spin back | down off the shoulder |
| Tsumuji | a spin on one knee | a tornado, twice round in the air | planted, all of it turns |
| Momentum Burst | the click of the blade going home | a plunge from above | over the head, into the floor |
| Agari | a rising cut, one-handed | a leaping cut, turning over | from the floor to over the head |
| Kaeshi (Senbon) | its back to them, round, a backhand | down out of the air | the great cut down |
| Engetsu | a full circle at the knees | a circle tipped on its side | a step and a level circle |
| Senbon | six quick draws | a whirl, high and low | cross on cross, then a thrust |
| Caltrops | from the sleeve, turning | a back flip, both hands open | a wide sowing throw |

## The trail (pick one)

The blade's real path through the air, in the stance's colour. **Moonlight:** a clear film with a bright edge. **Ink:** a dry brush stroke.
**Petals:** a fainter film that sheds frost (Hayate) or cherry petals (Senbon). Tsumuji, Agari, Kaeshi and Engetsu also draw a thin line where the cut reaches.

## With any of them

- A scabbard on the belt.
- No blinking during a cut (you still can't be hurt in a dash-cut), and no general dash streaks over it.
- Senbon's slashes stand aslant in the air instead of lying on the floor.

## How it works

`Game/Views/Models/KatanaMoves.cs`: each move is a line of poses in time (`KtMoves`: hand, blade, body turn, lean, crouch, feet), run through
smoothly from wherever the last step left you. `Tools/Preview/katana.sh` makes the clips.

## Once picked

Make the pick the only one: drop the other sets, the dock keys and the flat 3D effects it replaces, and add it to the README.
