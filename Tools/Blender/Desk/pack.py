"""The cream desk's one file for the game, Assets/Resources/Desk/CreamDesk.bytes (read by DeskCream.cs): the baked pictures (bake.py; their
bloom, haze and dark corners put in by layers.py) and the shapes they're laid on (shapes.py).   Usage: python pack.py <work folder> [out file]
  "DSK1"; pictures: a count, each its name, window (4 floats), the lamps' light and the LEDs' (each a length and a JPEG or PNG)
  shapes: a count, each its name, its picture's name, corners (a count, then x y z as 1/2000ths and its share of the move, 4 shorts), faces
  lights: a count, each x, y, z, half width, half height, how dark the corner it's in, and its colour (0 LED, 1 green, 2 amber)
Names: a length byte and ASCII. Light x is kept as (x / (x + 1)) ^ (1 / 2.2), so the dark keeps its steps."""
import io, struct, sys
from layers import *

WORK = sys.argv[1]
OUT_ = sys.argv[2] if len(sys.argv) > 2 else os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..', '..', 'Assets', 'Resources', 'Desk', 'CreamDesk.bytes')
QUALITY = 93


def fill(rgb, a):
    """The colours carried out past each part's edge, near ones first, so a shape's edge never catches the emptiness beside it."""
    ok = (a > .35).astype(np.float32)[..., None]
    c = np.where(ok > 0, rgb / np.maximum(a, 1e-3)[..., None], 0)
    steps = []
    while min(c.shape[:2]) > 2:
        steps.append((c, ok))
        h, w = (c.shape[0] + 1) // 2, (c.shape[1] + 1) // 2
        p = np.pad(c * ok, ((0, h * 2 - c.shape[0]), (0, w * 2 - c.shape[1]), (0, 0)))
        q = np.pad(ok, ((0, h * 2 - ok.shape[0]), (0, w * 2 - ok.shape[1]), (0, 0)))
        s, t = (x.reshape(h, 2, w, 2, -1).sum((1, 3)) for x in (p, q))
        c, ok = s / np.maximum(t, 1e-6), (t > 0).astype(np.float32)
    for d, ok in reversed(steps):
        up = c.repeat(2, 0).repeat(2, 1)[:d.shape[0], :d.shape[1]]
        c = d * ok + up * (1 - ok)
    return c


def keep(x):
    x = np.maximum(x, 0)
    return (x / (x + 1)) ** (1 / 2.2)


rng = np.random.default_rng(3)


def code(img, png=False):
    a = np.clip(img * 255 + rng.random(img.shape[:2] + (1,)) * .9 - .45 + .5, 0, 255).astype(np.uint8)
    b = io.BytesIO()
    if png:
        Image.fromarray(a).save(b, 'PNG', optimize=True)
    else:
        Image.fromarray(a).save(b, 'JPEG', quality=QUALITY, subsampling=0, optimize=True)
    return b.getvalue()


name = lambda s: struct.pack('B', len(s)) + s.encode('ascii')
block = lambda b: struct.pack('<i', len(b)) + b
L = finish(load(WORK))
pics, out = [], [b'DSK1']
for n in ORDER:
    a = L[n]
    edge = (lambda c, _: c) if n == 'room' else fill  # (the room ends in the dark)
    pics.append((n, a['window'], [code(keep(edge(a[k][..., :3], a[k][..., 3]))) for k in ('lamp', 'led')]))
a = L['glass']
pics.append(('glass', a['window'], [code(keep(fill(a[k][..., :3], a[k][..., 3]))) for k in ('lamp', 'led')]))
for n in ('panes', 'front'):  # see-through: what they add, and how much of what's behind they hide
    a = L[n]
    lamp = np.concatenate([keep(a['lamp'][..., :3]), np.clip(a['lamp'][..., 3:4], 0, 1)], -1)
    pics.append((n, a['window'], [code(lamp, True), code(keep(a['led'][..., :3]), True)]))
look = lambda n: film(L[n]['lamp'][..., :3] + L[n]['led'][..., :3] * led(.535))
s = np.clip((look('shade') + .004) / (look('bare') + .004), 0, 1)     # the mouse's shadow: how much of the mat's look is left under and round it
h, w = s.shape[:2]
edge = np.minimum(np.minimum(np.arange(w), np.arange(w)[::-1])[None], np.minimum(np.arange(h), np.arange(h)[::-1])[:, None])
s = 1 - (1 - blur(s, 1.5)) * np.clip(edge / (.08 * w), 0, 1)[..., None]
one = code(np.zeros((4, 4, 3), np.float32))
pics.append(('shade', L['shade']['window'], [code(s), one]))
out.append(struct.pack('<i', len(pics)))
for n, win, two in pics:
    out.append(name(n) + struct.pack('<4f', *win) + block(two[0]) + block(two[1]))
    print('%-8s %7.0f KB' % (n, sum(map(len, two)) / 1024))

S = np.load(os.path.join(WORK, 'shapes.npz'))
shapes = []
quad = lambda *p: (np.array(p, np.float64), np.array([(0, 1, 2), (0, 2, 3)]), np.zeros(4))
shapes.append(('floor', 'room', quad((-16, -5, -16), (-16, -5, 7), (16, -5, 7), (16, -5, -16))))
shapes.append(('servers', 'room', quad((-16, -5, 7), (-16, 16, 7), (16, 16, 7), (16, -5, 7))))
f, r, u = basis()
x0, x1, y0, y1 = L['shade']['window']
flat = []
for x, y in ((x0, y0), (x0, y1), (x1, y1), (x1, y0)):  # the mat's part the shadow's picture covers
    d = f + r * x + u * y
    flat.append(EYE + d * (.0205 - EYE[1]) / d[1])
v, t, wt = quad(*flat)
shapes.append(('shade', 'shade', (v, t, wt + 1)))
OFPIC = dict(stand='stand', things='things', keyboard='kb', mouse='kb', button='kb', lead='kb', panes='panes', front='front', glass='glass')
for k in sorted({k.split('.')[0] for k in S.files if '.' in k}):
    shapes.append((k, OFPIC.get(k, 'keys'), (S[k + '.v'], S[k + '.t'], np.ones(len(S[k + '.v'])) if k == 'glass' else S[k + '.w'])))
out.append(struct.pack('<i', len(shapes)))
for n, pic, (v, t, wt) in shapes:
    assert len(v) < 65536
    out.append(name(n) + name(pic) + struct.pack('<i', len(v)))
    out.append(np.concatenate([np.round(np.asarray(v) * 2000), np.round(np.asarray(wt)[:, None] * 32767)], 1).clip(-32767, 32767).astype('<i2').tobytes())
    out.append(struct.pack('<i', len(t) * 3) + np.asarray(t).astype('<u2').tobytes())
p = S['spots']
d = p[:, :3] - EYE
x, y = (d @ r) / (d @ f), (d @ u) / (d @ f)
k = np.hypot(x / (2 * TV * 16 / 9) * 1.1, .5 - y / (2 * TV) - .46)
dark = 1 - .45 * np.clip((k - .28) / .5, 0, 1) ** 1.6
out.append(struct.pack('<i', len(p)) + np.concatenate([p[:, :5], dark[:, None], p[:, 5:]], 1).astype('<f4').tobytes())
b = b''.join(out)
open(OUT_, 'wb').write(b)
print('shapes %d corners, %d faces; %d lights; %.2f MB' % (sum(len(v) for _, _, (v, _, _) in shapes), sum(len(t) for _, _, (_, t, _) in shapes), len(p), len(b) / 1048576))
