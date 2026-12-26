# Card art

Every upgrade card's, room card's and shop service's picture, drawn from shapes on a 24 x 24 grid in Python (numpy and Pillow) and written as outlines to `Assets/Scripts/Game/CardPictures.Generated.cs`.
The game (`Assets/Scripts/Game/PhosphorArt.cs`) shows them as a phosphor terminal would: glowing lines in the card's one colour, filled with scanlines.

```bash
Tools/CardArt/cards.sh                 # out/cards.json: every card's and ability's name and text (needs mono)
Tools/CardArt/build.py --sheet ninja   # out/ninja.png: pics_ninja.py's pictures big, and that class's cards still to draw
Tools/CardArt/build.py                 # write the C# file; fails on a card without a picture
```

A new card: add `P['Card Name'] = p` to its class's `pics_*.py`, look at the sheet, run `build.py`. An ability with no card (an ultimate) may have a picture
under its own name too; it shows in gold.
A new room card or vendor (its `Expansion.CardName`) or shop service (`Game.ServiceNames`) goes in `pics_rooms.py`.

## Drawing

`kit.py` has the shapes, `motifs.py` 50 ready-made parts (`python3 motifs.py` draws them all to `out/motifs.png`). `lines.py` turns the shapes into outlines.

```python
p = Pic()
p.add(circ(12, 12, 8), 'violet')                 # a shape: its outline, and what's behind it hidden
p.add(circ(12, 12, 3), 'fire', flat=4, sep=False)  # a mark inside the shape under it (an eye, a wound), in a fainter line
p.put(HEART, 17, 7, k=.5, a=20)                  # a motif: its middle at 17,7, half size, turned 20 degrees
p.ln('gold', 3, (2,4), (6,8))                    # a single glowing line: a string, a crack, a speed line
p.px('gold', 3, (2,4), (20,19))                  # grid cells: dots, or a line where they're in a row
p.spark('gold', 19, 4, 2)                        # a twinkle
P['Card Name'] = p
```

- Masks: `circ rect(x,y,w,h,r) ell(x,y,rx,ry,deg) poly line(x0,y0,x1,y1,w,w1) path curve arc(x,y,r,deg0,deg1,w) ring star`; join with `|`, `&`,
  `&~`; move with `shift flip vflip rot scale`; `X`, `Y` are the grid coordinates (`mask & (Y < 12)`).
- Materials (steel gold fire red ice blue green violet pink wood bone coal teal skin) and shades (`mid` or `flat`, 0-4) only set how brightly the
  scanlines fill a part: the picture has one colour, so parts are told apart by their outlines.
- One clear subject, 18 to 22 cells across, in few big shapes with a strong outline; parts at least 1.5 cells thick (use `ln` for anything thinner), then
  at most a few dots. Join overlapping bits of one thing with `|`, or every bit gets its own outline.
- Don't type details out as pixels (`grid`, `sprite`): they become lumps. Draw them as shapes.
- An upgrade of an ability or weapon shows that thing again with what the card changes (bigger, more of them, a longer trail).
