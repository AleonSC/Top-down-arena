# Blood Shell rework

**Status: waiting for the owner's pick.** Two looks mocked up; nothing is in the game yet.

The Tank Hemomancer's Blood Shell (1st ability, 9 s) keeps its one job and its numbers in both: a 96 px shell you raise and drop with a press,
it stops every shot and keeps enemies out, each stopped shot costs you 4% of your max health and heals each ally inside 4, it drains 1% a second,
and it bursts at a third of your health, throwing enemies near it 150 px.

What's wrong with today's: a thin pink ring and a faint dome, the same from the first shot to the last but for its pulse, and a burst of a few drops.

| Option | Going up | A shot stopped | Nearly out of health | The burst |
|---|---|---|---|---|
| `carapace` Carapace | both fists into the floor; blood rises round you and clots into three rows of plates, closing like a bud | the plate flashes, gives, chips and stays cracked | cracks glow through every plate | the plates fly out, spinning |
| `maelstrom` Maelstrom | you spin and whip the blood off the floor into a whirling wall, and keep it turning with one hand overhead | the wall swallows the shot and carries it round with the current | the wall runs thin and low | you pull it tight and let go: it rolls out as a wave |

In both, arteries on the floor run from your feet to the wall, blood flies from you to the ally it heals, and the side nearest the camera stays low (Carapace) or see-through (Maelstrom). Carapace still covers part of an ally who stands close to the near wall: to fix if it is picked.

See them: `Tools/Preview/shellmock.sh 2 carapace maelstrom today` (`Tools/Preview/ShotShellMock.cs`; preview only). `today` is the game's own look on the same stage.

Pick page: https://claude.ai/artifact/Di7wnKdvHpaAVZ3UNDWFRM
