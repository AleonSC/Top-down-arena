"""The Lich's graveyard kit for the game's 3D view (Assets/Scripts/Game/Views/Arena/GraveyardArena.cs): rough mossy stone between piers, headstones, tombs
lit from inside, lanterns, ivy, turf on the wall tops, the rim's railings, posts and dead trees, old paving with a ring of setts, chest tombs for
crates, each baked in Blender from the mockup's own graveyard (../ArenaMockup/churchyard.py), all on one picture (bake.py).
Usage: ../.venv/bin/python graveyard.py [out file]     (../build.sh graveyard runs it; about 3 minutes)

What gives light (the tombs' gates, the lantern) is a cut-out of its own, so the game can keep it bright where the wall is dark. The plinth's and the
coping's moss carries on from panel to panel, and the turf from one 144 to the next (materials.py, rounded)."""
import numpy as np
from bake import B, CUT, M, PAINT, above, file, front, kit, light, look
from churchyard import (COPING, PLINTH, chest_tomb, climb, courses, fall, finial, flags, grow, pier, setts, spear, stone, tomb_front, tomb_frame,
                        tomb_gate, tree, yard, arch, lantern)
from chapel import cut
from kit import Mat
from materials import FACES, rounded
from mathutils import Vector
from solids import Edge, W, dice
from wax import on_face

X, Y = 800., 450.              # where everything is built: Blender's own middle
CRUST = 2 * M                  # how far the tops' picture reaches before it repeats
m = yard(1.)
turf_ = rounded(m.turf.copy(), CRUST, True)
rounded(m.cope, M, False), rounded(m.walls[2], M, False)
paint = Mat('Paint', (0, 0, 0), 1.)
paint.set('Emission Color', (1, 1, 1, 1)).set('Emission Strength', 1.)


def wall_of(k=0):
    """Three panels' length of wall; the middle one is the piece, from s = M. `k`: a place of its own, so no two share their dirt."""
    m.rng = np.random.default_rng(50 + k)
    y = Y + k * 200.
    return Edge(Vector((X - M, -y)), Vector((X + 2 * M, -y)))


def shell(e, k=0):
    """The plinth and the coping along it, in lengths of stone, and what's behind them."""
    for i, f in enumerate(FACES):
        f.default_value = k * 1.9 + i
    B.on(m.dark, e, 0, 3 * M, -9, -3, -2, 72)
    B.on(m.dark, e, 0, 3 * M, -9, 2.8, 61.5, 65)
    B.on(m.dark, e, 0, 3 * M, -9, .2, 65, 69.4)
    for mat, line, long in ((m.walls[2], PLINTH, 24.), (m.cope, COPING, 36.)):
        for q in range(round(3 * M / long)):
            for (d0, z0), (d1, z1) in zip(line, line[1:]):
                a, b = q * long + .25, (q + 1) * long - .25
                B.put(mat, [e.at(a, d0, z0), e.at(b, d0, z0), e.at(b, d1, z1), e.at(a, d1, z1)], [(0, 1, 2, 3)])


# --- the walls --------------------------------------------------------------------------------------------------------------------------------

def wall(k, tomb=False):
    e = wall_of(k)
    shell(e)
    for q in range(3):
        courses(m, e, q * M, (q + 1) * M)
    if tomb:
        cut(m.letter, on_face(e, 1.5 * M), arch(), -.5, .9)
        tomb_frame(m, e, 1.5 * M)
    return lambda: front(e, 1.5 * M, M / 2, M, M)


def moulding(what, k):
    """The plinth's or the coping's face, or the coping from above: from its edge, 3.8 out, to 4 in."""
    e = wall_of(6 + k)
    shell(e, k)
    if what == 'cope':
        B.on(m.dark, e, 0, 3 * M, -9, 9, 30, 58)

    def aim():
        if what != 'cope':
            return front(e, 1.5 * M, 3.3 if what == 'foot' else 63., M, 6.6)
        look(W(X + M / 2, Y + (6 + k) * 200. - .1, 160), (0, 0, -1), (0, 1, 0))
        light((.5, .35, -1.1))
    return aim


def pillar():
    e = wall_of(12)
    B.on(m.dark, e, 0, 3 * M, -9, 1., -2, 72)
    pier(m, e, 1.5 * M)
    return lambda: front(e, 1.5 * M, 30.3, 9.6, 60)


# --- what's on them ---------------------------------------------------------------------------------------------------------------------------

def gate():
    e = wall_of()
    tomb_gate(m, e, 1.5 * M)
    return lambda: front(e, 1.5 * M, 26.6, 27, 46.4)


def tomb(k):
    e = wall_of(13 + k)
    tomb_front(m, e, 1.5 * M, 2 * k)
    return lambda: front(e, 1.5 * M, 33, 63, 66)


# (each headstone's kind, half its width, its height, how far it's sunk to one side)
YARDS = (((0, 9.4, 34, -4), (1, 9., 38, 3), (3, 9.8, 33, 7)), ((2, 10., 36, 2), (0, 8.4, 30, -7)), ((3, 10.2, 38, -5), (2, 8.6, 31, 4), (0, 9.4, 36, -2)),
         ((1, 9.8, 36, -8), (1, 8.4, 29, 5)), ((0, 8.8, 29, 6), (2, 9.8, 38, -3), (1, 8.4, 33, -6)), ((3, 9.4, 30, 9), (0, 10., 37, -3)))


def graves(k):
    e, n = wall_of(16 + k), len(YARDS[k])
    for q, (kind, w, h, tilt) in enumerate(YARDS[k]):
        stone(m, e, 1.5 * M + (q - (n - 1) / 2) * 52 / n + m.rng.uniform(-2, 2), 5 + (q % 2) * 1.5, w, h, kind, 0, tilt)
    for q in range(20):
        grow(m, *e.world(1.5 * M + (q - 9.5) * 2.7 + m.rng.uniform(-1, 1), m.rng.uniform(3, 11)), 0, 1.15)
    return lambda: front(e, 1.5 * M, 21, 62, 42)


def verge(k):
    """Grass at a wall's foot."""
    e = wall_of()
    m.rng = np.random.default_rng(80 + k)
    for q in range(26):
        s = M + 4 + 64 * m.rng.random()
        if dice(s // 9, k, 3) < .74:
            grow(m, *e.world(s, m.rng.uniform(1, 6)), -.3, .95)
    return lambda: front(e, 1.5 * M, 3.6, M, 7.2)


def ivy(k):
    e = wall_of(24 + k)
    for q in range(4):
        climb(m, e, 1.5 * M + (-7, 5, -1, 9)[q], 4 if k < 2 else 68, 1 if k < 2 else -1, ((62, 40, 50, 24), (36, 60, 26, 46), (30, 52, 40, 20), (56, 26, 20, 44))[k][q], 1.5 * M - 15, 1.5 * M + 15, .4)
    return lambda: front(e, 1.5 * M, 36, 36, 68)


def lamp():
    e = wall_of()
    lantern(m, e, 1.5 * M)
    return lambda: front(e, 1.5 * M, 41.3, 15, 21)


# --- tops and rim -----------------------------------------------------------------------------------------------------------------------------

def turf():
    """Turf that carries on into itself: what stands on one 144 stands on the next."""
    m.rng = np.random.default_rng(7)
    B.box(turf_, X - 60, Y - 60, -4, X + CRUST + 60, Y + CRUST + 60, 0)
    r = m.rng
    for what, n in ((grow, 130), (fall, 60)):
        for _ in range(n):
            x, y, seed = r.uniform(0, CRUST), r.uniform(0, CRUST), int(r.integers(1 << 30))
            for i in (-1, 0, 1):
                for j in (-1, 0, 1):
                    if -12 < x + i * CRUST < CRUST + 12 and -12 < y + j * CRUST < CRUST + 12:
                        m.rng = np.random.default_rng(seed)
                        what(m, X + x + i * CRUST, Y + y + j * CRUST, .1)
    return lambda: above(X + CRUST / 2, Y + CRUST / 2, CRUST, CRUST)


def clump(k):
    """Grass standing on a wall's top, against what's behind it."""
    e = wall_of()
    m.rng = np.random.default_rng(90 + k)
    for q in range(5 - k % 2):
        grow(m, *e.world(1.5 * M + (q - 2 + .5 * (k % 2)) * 4.4 + m.rng.uniform(-1.4, 1.4), m.rng.uniform(-3, 3)), -.2, .72 + .5 * dice(q, k, 5))
    return lambda: front(e, 1.5 * M, 3.8, 26, 7.6)


def railing():
    """A panel's length of iron, a bar every 9; painted dark by the game."""
    e = wall_of()
    for q in range(-1, 26):
        spear(paint.m, W(X - M + 9 * q, Y, 72), W(X - M + 9 * q, Y, 93))
    for z in (76, 89):
        B.tube(paint.m, [W(X - M, Y, z), W(X + 2 * M, Y, z)], .8, 6)
    return lambda: front(e, 1.5 * M, 87, M, 30)


def post():
    e = wall_of(28)
    for q, (z0, z1) in enumerate(((0, 8), (8, 16), (16, 22))):
        B.box(m.walls[(q + 1) % 3], X + M / 2 - 7, Y + 28 * 200. - 7, z0, X + M / 2 + 7, Y + 28 * 200. + 7, z1 - .4, 1.)
    B.box(m.dark, X + M / 2 - 10, Y + 28 * 200. - 5, -4, X + M / 2 + 10, Y + 28 * 200. + 5, 30)
    return lambda: front(e, 1.5 * M, 11, 13, 21)


def topped(cross):
    e = wall_of()
    finial(m, X + M / 2, Y, 0, cross)
    return lambda: front(e, 1.5 * M, 12, 19 if cross else 14, 24)


def dead(k):
    e = wall_of()
    m.rng = np.random.default_rng((3, 8, 12)[k])
    tree(m, W(X + M / 2, Y, -2), Vector((m.rng.normal(0, .12), 0, 1)), 27, 5.2, 5)
    return lambda: front(e, 1.5 * M, 55, 124, 112)


# --- the floor --------------------------------------------------------------------------------------------------------------------------------

SEED = (0, 3, 5, 8, 11, 2, 14, 6, 17, 9)


def paved(k):
    x, y = X + SEED[k] * M * 5, Y + 4 * M * k
    m.rng = np.random.default_rng(30 + k)
    B.box(m.turf, x - 80, y - 80, -4, x + 152, y + 152, -.7)
    for j in (-1, 0, 1):
        for i in (-1, 0, 1):
            flags(m, x + i * M, y + j * M, M, M, 31)
    for _ in range(3):
        fall(m, x + m.rng.uniform(8, 64), y + m.rng.uniform(8, 64), .4, 1.1, 1.9, 14)
    return lambda: above(x + M / 2, y + M / 2, M, M)


def round_():
    setts(m, X, Y)
    return lambda: above(X, Y, 236, 236)


# --- crates -----------------------------------------------------------------------------------------------------------------------------------

CHEST, BOUND, HIGH = 22., 24., 34.


def lid(k, bound=False):
    h = BOUND if bound else CHEST
    chest_tomb(m, X + 300 * k, Y, h - .9, (0, 9, 0, -12)[k], bound)
    B.box(m.walls[2], X + 300 * k - 30, Y - 30, 0, X + 300 * k + 30, Y + 30, 20)
    return lambda: above(X + 300 * k, Y, 2 * h, 2 * h)


def side(k, bound=False):
    h = BOUND if bound else CHEST
    e = next(e for e in chest_tomb(m, X + 300 * k, Y, h - .9, 0, bound) if e.faces_you)
    B.on(m.graves[1], e, -8, e.len + 8, -9, -3.2, -3, 42)
    return lambda: front(e, e.len / 2, HIGH / 2, 2 * h, HIGH)


# name: how it's built, its size in units, pixels a unit, its kind (0: a picture)
PIECES = {'tombwall': (lambda: wall(5, True), M, M, 4, 0), 'pier': (pillar, 9.6, 60, 5, 0), 'gate': (gate, 27, 46.4, 7, CUT), 'lantern': (lamp, 15, 21, 9, CUT),
          'turf': (turf, CRUST, CRUST, 4, 0), 'railing': (railing, M, 30, 7, PAINT), 'post': (post, 13, 21, 6, 0), 'urn': (lambda: topped(False), 14, 24, 7, CUT),
          'cross': (lambda: topped(True), 19, 24, 7, CUT), 'setts': (round_, 236, 236, 3.5, CUT), 'boundlid': (lambda: lid(2, True), 2 * BOUND, 2 * BOUND, 6, 0),
          'boundside': (lambda: side(2, True), 2 * BOUND, HIGH, 6, 0)}
for name, of, n, w, h, px, kind in (('stone', wall, 5, M, M, 4, 0), ('foot', lambda k: moulding('foot', k), 2, M, 6.6, 5, 0), ('cornice', lambda k: moulding('cornice', k), 3, M, 6.6, 6, 0),
                                    ('cope', lambda k: moulding('cope', k), 3, M, 7.8, 6, 0), ('tomb', tomb, 2, 63, 66, 6, CUT), ('graves', graves, len(YARDS), 62, 42, 6, CUT),
                                    ('verge', verge, 3, M, 7.2, 6, CUT), ('ivy', ivy, 4, 36, 68, 5, CUT), ('clump', clump, 4, 26, 7.6, 7, CUT), ('tree', dead, 3, 124, 112, 4, CUT),
                                    ('flags', paved, 10, M, M, 4, 0), ('lid', lid, 4, 2 * CHEST, 2 * CHEST, 6, 0), ('side', side, 2, 2 * CHEST, HIGH, 6, 0)):
    for i in range(n):
        PIECES['%s%d' % (name, i)] = (lambda of=of, i=i: of(i), w, h, px, kind)

kit(PIECES, file('Graveyard'))
