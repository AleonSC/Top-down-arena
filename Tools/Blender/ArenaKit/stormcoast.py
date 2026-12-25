"""The Storm Herald's storm coast kit for the game's 3D view (Assets/Scripts/Game/Views/Arena/StormCoastArena.cs): wet harbour stone, weed, tarred piles, caged
lamps, foghorns, drains, quay slabs, lobster pots for crates, the lighthouse, waves breaking (six moments each), each baked in Blender from the mockup's own
harbour (../ArenaMockup/harbour.py); and painted here, the water that runs: off the tops, out of the drains, the sea, foam, spray, lightning. All on one
picture (bake.py).
Usage: ../.venv/bin/python stormcoast.py [out file]     (../build.sh stormcoast runs it; about 4 minutes)

What stands out from a wall is taken looking down on it as the game's camera does (DOWN), and drawn upright and pulled up to its full height again, so it
looks there as it does in the mockup. Running water lies along its picture and carries on into itself, with a stretch more, so the game can slide it (`Flow`)."""
import math
import numpy as np
from PIL import Image, ImageDraw, ImageFilter
from bake import B, CUT, EDGE, M, PAINT, above, file, front, kit, light, look
import harbour as h
from chapel import timber
from materials import concrete
from horizon import cloud, grid, noise, step
from mathutils import Vector
from solids import Edge, U, W, dice

X, Y = 800., 450.              # where everything is built: Blender's own middle
DOWN = math.radians(40)        # how far the game's camera looks down
LOW = math.cos(DOWN)           # so much of an upright thing's height is left, seen from there
RUN, LAP = 504., 76.          # how far foam and sea go before they begin again, and what they have more
SPILL, SLIP = 252., 44.        # the same of falling water
m = h.harbour()
m.lid = [concrete('Top %d' % k, c, 1., .85, .46) for k, c in enumerate(((.285, .342, .346), (.340, .402, .402), (.232, .284, .292)))]  # (blotchier: there's no sky in them here)
m.slat = [timber('Pot slat %s' % w, (.45, .31, .205), w, .5, .6) for w in 'xy']  # (brighter than the mockup's: no lamp shines on them here)


def wall_of(k=0):
    """Three panels' length of wall; the middle one is the piece, from s = M. `k`: a place of its own, so no two share their dirt."""
    y = Y + k * 200.
    return Edge(Vector((X - M, -y)), Vector((X + 2 * M, -y)))


def leaning(e, s, d, z, down=DOWN):
    """From in front and above, as the game's camera sees it."""
    to = -e.n.to_3d() * math.cos(down) + Vector((0, 0, -math.sin(down)))
    look(e.at(s, d, z) - to * 90 * U, to, (0, 0, 1))
    light((.55, 1., -.8))


def line_of(mat, e, line, long):
    """A moulding along the wall, in lengths of stone."""
    for q in range(round(3 * M / long)):
        for (d0, z0), (d1, z1) in zip(line, line[1:]):
            a, b = q * long + .3, (q + 1) * long - .3
            B.put(mat, [e.at(a, d0, z0), e.at(b, d0, z0), e.at(b, d1, z1), e.at(a, d1, z1)], [(0, 1, 2, 3)])


def shell(e, back=True):
    B.on(m.joint, e, 0, 3 * M, -9, -4.4 if back else 0, -2, 72)
    B.on(m.joint, e, 0, 3 * M, -9, 4.2, 61.6, 69)
    B.on(m.joint, e, 0, 3 * M, -9, -1, 60, 78)
    for line in (h.FOOT, h.COPING):  # (what's seen between them)
        line_of(m.joint, e, [(d - .5, z - .3) for d, z in line], 3 * M)
    line_of(m.rock[2], e, h.FOOT, 24.)
    line_of(m.rock[1], e, h.COPING, 36.)


# --- the walls --------------------------------------------------------------------------------------------------------------------------------

def stone(k):
    e = wall_of(k)
    shell(e)
    for p in range(3):
        for c in range(3):
            ends = (0, 18, 54, 72) if c % 2 else (0, 36, 72)
            for a, b in zip(ends, ends[1:]):
                h.block(m, e, p * M + a, p * M + b, 6 + 18 * c, 24 + 18 * c, 40 * k + a, 40 * k + b, c)
    h.barnacles(m, e, np.random.default_rng(60 + k))
    return lambda: front(e, 1.5 * M, M / 2, M, M)


FOOT_UP = math.hypot(6.8, 7.)


def foot(k):
    e = wall_of(6 + k)
    shell(e)
    return lambda: leaning(e, 1.5 * M, 4.6, 3.5, math.radians(45))


def cornice(k):
    e = wall_of(9 + k)
    shell(e)
    return lambda: front(e, 1.5 * M, 64.8, M, 9.6)


def cope(k):
    """The coping from above, from its edge, 4.8 out, to 1 in."""
    e = wall_of(12 + k)
    shell(e)
    B.on(m.joint, e, 0, 3 * M, -9, 0, 60, 69.6)

    def aim():
        look(W(X + M / 2, Y + (12 + k) * 200. + 1.9, 160), (0, 0, -1), (0, 1, 0))
        light((.5, .35, -1.1))
    return aim


def lid(k):
    """A top's slab, half a panel a side."""
    x, y = X + 144 * k, Y + 100 * k
    B.box(m.joint, x - 60, y - 60, -4, x + 96, y + 96, -1)
    for i in (-1, 0, 1):
        for j in (-1, 0, 1):
            B.box(m.lid[(k + i + 2 * j) % 3], x + 36 * i + .5, y + 36 * j + .5, -4, x + 36 * i + 35.5, y + 36 * j + 35.5, -.3 * dice(i, j, k), .7)
    return lambda: above(x + 18, y + 18, 36, 36)


def weed(k):
    e = wall_of(20 + 3 * k)
    h.weeds(m, e, np.random.default_rng(70 + k))
    return lambda: leaning(e, 1.5 * M, 5, 12)


def on_wall(build, z, d=0.):
    """What hangs on a wall, by itself."""
    def made():
        e = wall_of()
        build(m, e, 1.5 * M)
        return lambda: leaning(e, 1.5 * M, d, z)
    return made


# --- tops and rim -----------------------------------------------------------------------------------------------------------------------------

def bollard():
    e = wall_of()
    h.bollard(m, X + M / 2, Y, 0)
    return lambda: leaning(e, 1.5 * M, 0, 7)


def beacon():
    e = wall_of()
    h.lighthouse(m, X + M / 2, Y, 0)
    return lambda: leaning(e, 1.5 * M, 0, 84)


# (how much of its way the water has gone, at its tail and its head: harbour.py, thrown)
MOMENTS = (0., .34), (0., .66), (0., 1.), (.18, 1.28), (.48, 1.5), (.86, 1.74)


def wave(k, seed):
    e = wall_of()
    h.thrown(m, W(X + M / 2, Y, 0), 1., np.random.default_rng(80 + seed), (16, -6), 30, *MOMENTS[k])
    return lambda: leaning(e, 1.5 * M + 8, 0, 36)


# --- the quay, the pots -------------------------------------------------------------------------------------------------------------------------

SEED = (0, 3, 5, 8, 11, 2, 14, 6, 17, 9)


def quay(k):
    x, y = X + SEED[k] * M * 5, Y + 4 * M * k
    B.box(m.joint, x - 80, y - 80, -8, x + 152, y + 152, -.9)
    for j in (-1, 0, 1):
        for i in (-1, 0, 1):
            h.slabs(m.quay, x + i * M, y + j * M, .9, (.42, .62, .84))
    return lambda: above(x + M / 2, y + M / 2, M, M)


POT, BOUND, HIGH = 22., 24., 34.


def potted(k, bound):
    x, half = X + 300 * k, BOUND if bound else POT
    h.pot(m, x, Y, half - 1.)
    if bound:  # iron all round it, and over its top
        for z in (5, 23):
            B.box(m.iron, x - half, Y - half, z, x + half, Y + half, z + 4.6, .5)
        for f in (-11, 11):
            B.box(m.iron, x + f - 2.4, Y - half - .3, 1, x + f + 2.4, Y + half + .3, HIGH + .4, .5)
        for u in (-1, 1):
            for v in (-1, 1):
                B.box(m.iron, x + u * (half + .6), Y + v * (half + .6), 0, x + u * (half - 6), Y + v * (half - 6), HIGH + .9, .6)
    return x, half


def pot_top(k, bound=False):
    x, half = potted(k, bound)
    if not bound:
        h.coil(m, x, Y)
    B.box(m.net, x - 40, Y - 40, -4, x + 40, Y + 40, 8)
    return lambda: above(x, Y, 2 * half, 2 * half)


def pot_side(k, bound=False):
    x, half = potted(k, bound)
    e = Edge(Vector((x - half, -Y - half)), Vector((x + half, -Y - half)))
    B.on(m.net, e, -8, 2 * half + 8, -9, -4, -3, 42)
    return lambda: front(e, half, HIGH / 2, 2 * half, HIGH)


# (two on each: where, which colour)
FLOATS = ((-6, 2, 1), (5, -3, 0)), ((-5, -4, 2), (4, 3, 1)), ((-3, 5, 0), (6, 2, 0)), ((-7, 0, 1), (3, -2, 1))


def floating(k):
    e = wall_of()
    for u, v, c in FLOATS[k]:
        h.float_at(m, X + M / 2, Y, 0, u, v, c)
    return lambda: leaning(e, 1.5 * M, 0, 3)


# --- water, painted -----------------------------------------------------------------------------------------------------------------------------

def cut_out(rgb, much):
    """Its colours, and under them how much of it there is."""
    a = (np.clip(much, 0, 1) * 255).round().astype(np.uint8)[..., None].repeat(3, 2)
    c = np.broadcast_to(np.clip(rgb, 0, 1) * 255, a.shape).round().astype(np.uint8)
    return np.concatenate((c, a))


def paint(much):
    return (np.clip(much, 0, 1) * 255).round().astype(np.uint8)[..., None].repeat(3, 2)


FOAM, DEEP = np.array((.86, .93, .97)), np.array((.50, .64, .72))  # (as the screen shows them)


def running(seed, wide, much, lo, hi, side=8.):
    """Water falling, down it to the right: long threads with air between, thinning out at its two sides."""
    x, y = grid(SPILL + SLIP, wide, 3.5)
    thread = .5 + .5 * cloud(x + 9 * noise(x, y, (SPILL, 48.), (5, 6), seed + 9), y, (SPILL, 48.), (6, 27), seed, 4, .62)
    fine = .5 + .5 * noise(x, y, (SPILL, 48.), (13, 60), seed + 5)
    in_ = step(np.minimum(y, wide - y) + 3 * noise(x, y * 0, (SPILL, 1.), (12, 1), seed + 7), 0, side)
    k = step(thread + .16 * (fine - .5) - .30 * (1 - in_), lo, hi)
    return cut_out(DEEP + (FOAM - DEEP) * step(k, .1, .9)[..., None] * (.8 + .4 * fine[..., None]), k * much * (in_ > 0))


def lace(seed, w=48, high=15):
    """Water broken white on a top, by its edge (the bottom)."""
    x, y = grid(w, high, 6)
    k = 1 - np.abs(cloud(x, y, (w * 1.4, w * 1.4), (13, 20), seed, 3, .6)) * 2.
    drops = step(noise(x, y, (w * 1.4, w * 1.4), (34, 44), seed + 5), .34, .6)
    in_ = np.clip(1 - np.abs(x / w * 2 - 1), 0, 1) * 2.6 + 1.5 * noise(x, y, (w * 1.4, w * 1.4), (6, 8), seed + 7) - (1 - y / high) * 1.5
    return paint(np.clip(step(k, .52, .92) * step(in_, .1, .7) + drops * step(in_, -.5, .3) * .8, 0, 1))


def foam(seed, high):
    """Spray along a wall's foot, thick at the floor, its top torn."""
    x, y = grid(RUN + LAP, high, 3)
    up = 1 - np.clip(y / high, 0, 1)
    k = .5 + .5 * cloud(x, y, (RUN, 126.), (16, 5), seed, 5, .58)
    slow = .5 + .5 * noise(x, y * 0, (RUN, 1.), (6, 1), seed + 7)
    return paint(step(k + .34 * slow - .92 * up + .04, .22, .78) * step(up, 0, .26))


def puff(seed, w, high, cells=(4, 3), thin=1.):
    """Spray hanging in the air, soft all round."""
    x, y = grid(w, high, 2)
    k = .5 + .5 * cloud(x, y, (w * 1.5, high * 1.5), (cells[0], cells[1]), seed, 5, .55)
    u, v = x / w * 2 - 1, y / high * 2 - 1
    return paint(step(k + .30 - .95 * (u * u + v * v), .10, .85) * step(1 - np.maximum(abs(u), abs(v)), 0, .12) * thin)


def pool():
    """A lamp's light on the floor."""
    x, y = grid(72, 72, 1.5)
    r = np.hypot((x - 36) / 34, (y - 38) / 33)
    return paint(step(1 - r, 0, 1) ** 1.25)


def sea():
    """The sea from above: long dark swells, foam on their crests and drawn out along the wind, the same again every RUN both ways."""
    x, y = grid(RUN + LAP, RUN, 1.6)
    o = (RUN, RUN)
    wx, wy = x + 34 * noise(x, y, o, (3, 3), 11), y + 26 * noise(x, y, o, (4, 3), 12)
    crest = lambda c, s: 1 - np.abs(noise(wx, wy, o, c, s)) * 1.9
    tall = (crest((2, 5), 20) + .42 * crest((4, 9), 21) + .16 * crest((9, 20), 22) + .07 * crest((20, 44), 23)) / 1.65
    gy, gx = np.gradient(tall, 1 / 1.6)
    lit = np.clip(.42 - 9. * gy - 4. * gx, 0, 1.5)
    drawn = .5 + .5 * cloud(wx, wy, o, (5, 34), 31, 3, .55)  # (foam drawn out along the wind)
    lace = 1 - np.abs(cloud(wx, wy, o, (12, 20), 35, 4, .62)) * 2.
    cap = step(tall, .70, .97)
    white = 1.05 * step(tall, .62, .94) * step(drawn, .28, .72) + .42 * step(tall, .42, .85) * step(drawn, .55, .9) + .35 * cap * step(lace, .4, .95)
    deep, high = np.array((.036, .076, .098)), np.array((.270, .420, .470))
    c = deep + (high - deep) * (step(tall, .12, .95) * (.25 + .85 * lit))[..., None]
    return (np.clip(c + (np.array((.70, .80, .85)) - c) * np.clip(white, 0, 1)[..., None], 0, 1) * 255).round().astype(np.uint8)


def bolt(seed):
    """Lightning down to the middle of its foot: white, a blue light round it."""
    w, high, px = 120, 300, 2
    rng, size = np.random.default_rng(seed), (w * px + 2 * EDGE, high * px + 2 * EDGE)
    core, thin = Image.new('L', size), Image.new('L', size)

    def jag(a, b, wild, times):
        pts = [np.array(a, float), np.array(b, float)]
        for _ in range(times):
            out = [pts[0]]
            for p, q in zip(pts, pts[1:]):
                way = q - p
                out += [(p + q) / 2 + np.array((-way[1], way[0])) * rng.uniform(-wild, wild), q]
            pts = out
        return pts
    draw = lambda im, pts, r: [ImageDraw.Draw(im).line([tuple(p) for p in pts], fill=255, width=max(1, round(r)), joint='curve')]
    main = jag((size[0] * rng.uniform(.3, .7), 0), (size[0] / 2, size[1] - EDGE - 2), .13, 5)
    draw(core, main, 2.9 * px)
    for i in rng.choice(range(5, 27), 6, False):
        p, side, long = main[i], rng.choice((-1, 1)), rng.uniform(26, 62) * px
        fork = jag(p, p + np.array((side * long * .7, long)), .2, 3)
        draw(thin, fork, 1.3 * px)
        if rng.random() < .7:
            q = fork[4]
            draw(thin, jag(q, q + np.array((side * rng.uniform(.2, 1.), .8)) * long * .4, .2, 2), .8 * px)
    blur = lambda im, r: np.asarray(im.filter(ImageFilter.GaussianBlur(r * px)), float) / 255
    hot = np.clip(blur(core, .5) + blur(thin, .35) * .9, 0, 1)
    glow = np.clip(1.5 * blur(core, 3.) + 1.4 * blur(thin, 2.), 0, 1) * .42 + np.clip(2.6 * blur(core, 11.), 0, 1) * .22
    v, u = np.mgrid[0:size[1], 0:size[0]]
    glow *= step(np.minimum(np.minimum(u, size[0] - u), np.minimum(v + 40, size[1] - v)) / px, 0, 9)
    return cut_out(np.array((.42, .62, 1.)) + (1 - np.array((.42, .62, 1.))) * step(hot, .2, .8)[..., None], np.maximum(hot, glow))


def splash():
    """One drop hitting the stone, seen from above and in front."""
    x, y = grid(9, 7, 6)
    u, v = (x - 4.5) / 3.6, (y - 4.6) / 1.9
    r = np.hypot(u, v)
    crown = np.exp(-((r - .8) / .16) ** 2) * (.55 + .45 * np.sin(np.arctan2(v, u) * 7) ** 2)
    jets = sum(np.exp(-((x - 4.5 - a * (5 - y)) / .42) ** 2) * step(y, .4, 2.4) * step(5 - y, 0, .8) for a in (-.52, 0., .5))
    return paint(np.clip(.6 * crown + .8 * jets, 0, 1))


# name: how it's made, its size in units, pixels a unit, its kind (0: a picture)
PIECES = {
    'pile': (on_wall(h.pile, 38.5, 4.6), 14, 88 * LOW, 6, CUT), 'ring': (on_wall(h.mooring, 24, 5), 76, 52 * LOW, 5, CUT), 'drain': (on_wall(h.drain, 37, 1), 34, 38 * LOW, 6, CUT),
    'ladder': (on_wall(h.ladder, 38, 5.4), 18, 80 * LOW, 6, CUT), 'horn': (on_wall(h.foghorn, 37, 3), 32, 44 * LOW, 6, CUT), 'lamp': (on_wall(h.caged_lamp, 45, 10), 19, 26 * LOW, 8, CUT),
    'bollard': (bollard, 15, 26 * LOW, 6, CUT), 'beacon': (beacon, 150, 250 * LOW, 3, CUT), 'splash': (splash, 9, 7, 6, PAINT), 'pool': (pool, 72, 72, 1.5, PAINT), 'sea': (sea, RUN + LAP, RUN, 1.6, 0),
    'jet': (lambda: running(40, 20, .95, .30, .56, 3.), SPILL + SLIP, 20, 3.5, CUT), 'foam': (lambda: foam(50, 30), RUN + LAP, 30, 3, PAINT),
    'heavytop': (lambda: pot_top(2, True), 2 * BOUND, 2 * BOUND, 6, 0), 'heavyside': (lambda: pot_side(2, True), 2 * BOUND, HIGH, 6, 0)}
for name, of, n, w, high, px, kind in (
        ('stone', stone, 5, M, M, 4, 0), ('foot', foot, 2, M, FOOT_UP, 5, 0), ('cornice', cornice, 3, M, 9.6, 5, 0), ('cope', cope, 3, M, 5.8, 6, 0), ('lid', lid, 6, 36, 36, 5, 0),
        ('weed', weed, 3, M, 34 * LOW, 5, CUT), ('quay', quay, 10, M, M, 4, 0), ('pottop', pot_top, 2, 2 * POT, 2 * POT, 6, 0), ('potside', pot_side, 2, 2 * POT, HIGH, 6, 0),
        ('floats', floating, 4, 30, 24 * LOW, 6, CUT), ('fall', lambda k: running(60 + 11 * k, 40, .74, .48, .72), 3, SPILL + SLIP, 40, 3.5, CUT),
        ('lace', lambda k: lace(120 + 11 * k), 3, 48, 15, 6, PAINT), ('puff', lambda k: puff(90 + 13 * k, 128, 96), 4, 128, 96, 2, PAINT), ('scud', lambda k: puff(140 + 13 * k, 300, 80, (3, 5), .8), 2, 300, 80, 2, PAINT),
        ('bolt', lambda k: bolt((3, 8, 12)[k]), 3, 120, 300, 2, CUT)):
    for i in range(n):
        PIECES['%s%d' % (name, i)] = (lambda of=of, i=i: of(i), w, high, px, kind)
for s in range(2):
    for i in range(len(MOMENTS)):
        PIECES['wave%d%d' % (s, i)] = (lambda i=i, s=s: wave(i, s), 126, 104 * LOW, 3, CUT)

if __name__ == '__main__':
    kit(PIECES, file('StormCoast'))
