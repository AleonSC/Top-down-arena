# Card art

Every upgrade card's picture, 24 x 24 pixels, drawn from shapes in Python (numpy and Pillow) and written to `Assets/Scripts/Game/CardPictures.Generated.cs`.

```bash
Tools/CardArt/cards.sh                 # out/cards.json: every card's name and text (needs mono)
Tools/CardArt/build.py --sheet ninja   # out/ninja.png: pics_ninja.py's pictures big, and that class's cards still to draw
Tools/CardArt/build.py                 # write the C# file; fails on a card without a picture
```

A new card: add `P['Card Name'] = p` to its class's `pics_*.py`, look at the sheet, run `build.py`.

## Drawing

`kit.py` has the shapes, `motifs.py` 50 ready-made parts (`python3 motifs.py` draws them all to `out/motifs.png`).

```python
p = Pic()
p.add(circ(12, 12, 8), 'violet', bev=5)          # a mask in a material; bev = how rounded (1 thin line .. 6 ball)
p.add(poly((3,3),(9,3),(6,9)), 'fire', flat=2)   # flat: one shade, 0 dark .. 4 light, with no shading (fire, light, eyes)
p.put(HEART, 17, 7, k=.5, a=20, mat='green')     # a motif: its middle at 17,7, half size, turned 20 degrees, in green
p.px('gold', 3, (2,4), (20,19))                  # single pixels: sparks, glints
p.spark('gold', 19, 4, 2)                        # a four-pointed twinkle
P['Card Name'] = p
```

- Masks: `circ rect(x,y,w,h,r) ell(x,y,rx,ry,deg) poly line(x0,y0,x1,y1,w,w1) path curve arc(x,y,r,deg0,deg1,w) ring star`; join with `|`, `&`,
  `&~`; move with `shift flip vflip rot scale`; `X`, `Y` are the pixel coordinates (`mask & (Y < 12)`).
- `add` options: `mid` the middle shade (0-4, 2 by default), `amp` the contrast, `sep=False` for no dark seam over the part under it.
- Materials: steel gold fire red ice blue green violet pink wood bone coal teal skin.
- One clear subject, 18 to 22 px across, thick shapes (2 px or more), a strong outline and two or three materials; then at most a few sparks.
  The panel behind is dark and glows in the picture's own colour, so don't draw a background, and never coal alone.
- An upgrade of an ability or weapon shows that thing again with what the card changes (bigger, more of them, a longer trail).
