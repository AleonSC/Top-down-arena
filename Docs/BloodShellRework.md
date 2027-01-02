# Blood Shell rework

**Status: built** (Jan 2, 2027): Maelstrom, the owner's pick of two (the other, Carapace, was plates of clotted blood). Its mockups are deleted
(`git show c23d567:Tools/Preview/ShotShellMock.cs`). Rules and numbers are as they were.

The Tank Hemomancer's Blood Shell (1st ability, 9 s): a 96 px shell you raise and drop with a press. It stops every shot and keeps enemies out; each
stopped shot costs you 4% of your max health and heals each ally inside 4; it drains 1% a second; it bursts at a third of your health, throwing enemies
near it 150 px.

| Moment | What you see (3D view) |
|---|---|
| Going up | he spins and whips the blood off the floor into a whirling wall (0.44 s; the ring on the floor shows its real size at once), then keeps it turning with his left hand overhead, his weapon free in the other |
| A shot stopped | the wall dents and swallows it; it goes dark and round with the current. The artery under it throbs, and blood flies to each ally inside |
| Health running out | the wall runs thin, low and tight; a thin ring round its foot counts what is left to spend |
| The burst | it rolls out as a wave, with a crown of blood, drops and the floor's ripple |
| Let go | it sinks and runs back into him |

The side toward the camera is more see-through, so an ally behind it shows. Reduced effects: a coarser wall, no froth, fewer drops, no shake.
Visual effects off: the plain red ring (`BloodShellLook.cs`).

Code: `Game/BloodShellFxLook.cs` (the look), `HemoClips.cs` (`HmMove.Shell`, `ShellBurst`, `ShellDrop`, `HmHold.Shell`), `HemomancerAbilitySoundBank.cs`
(all five sounds; `BloodShellWhirl` is its rush while it stands). See it: `Tools/Preview/shellclip.sh 2`.
