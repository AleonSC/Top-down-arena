"""The Colossus in Blender: a temple guardian of cut sandstone, bolted slabs on its shoulders and back, gold bands, and the light
that moves it showing through its cracks. `Tools/Blender/build.sh colossus` writes Assets/Resources/Models/Colossus.bytes."""
from shapes import *

STONE = Mat(0.52, 0.375, 0.25, 0.10); PALE = Mat(0.66, 0.51, 0.345, 0.12); DARK = Mat(0.255, 0.175, 0.135, 0.08); WORN = Mat(0.80, 0.64, 0.44, 0.16); SLAB = Mat(0.42, 0.30, 0.215, 0.12)
LIGHT = lit(1.0, 0.66, 0.20); HOT = lit(1.0, 0.92, 0.62); IRONB = Mat(0.23, 0.18, 0.16, 0.7)


def runes(kind, s=1.0, bias=2.6):
    """A cut sign in the y-z plane, x out: gold edge, light inside."""
    K = {0: [[(-1, -2), (-1, 2), (1, 1)], [(-1, 0), (1, -1)]], 1: [[(0, 2.2), (1.4, 0), (0, -2.2), (-1.4, 0), (0, 2.2)], [(0, 0.5), (0, -0.5)]], 2: [[(-1.3, 2), (1.3, 2), (0, 0), (1.3, -2), (-1.3, -2)]], 3: [[(0, -2.2), (0, 2.2)], [(-1.3, 1), (0, 0), (1.3, 1)], [(-1.3, -1), (1.3, -1)]]}[kind]
    q = Part()
    for l in K:
        p = [(0, a * s, b * s) for a, b in l]; q.add(tube(p, 0.62 * s, on(DARK, bias), 4, up=(1, 0, 0), flat=0.3), tube([(0.1, b, c) for _, b, c in p], 0.36 * s, on(LIGHT, bias + 0.6), 4, up=(1, 0, 0), flat=0.4))
    return q


def slab(h, seed, sign=0, rs=1.5):
    """A bolted slab lying flat (z its outer face): the stone, an iron-dark bed under it, a gold border, four bolts and a sign."""
    q = Part(); q.add(block((0, 0, -h[2] * 0.75), (h[0] * 0.9, h[1] * 0.9, h[2] * 0.7), DARK, seed + 3, 0.4, 0, 0.02, STONE)); q.add(block((0, 0, 0.2), h, SLAB, seed, 0.75, 5, 0.05, WORN))
    z = 0.25 + h[2] * 1.0; a, b = h[0] * 0.74, h[1] * 0.74
    if fine(0.3):
        for x0, y0, x1, y1 in ((-a, -b, a, -b), (a, -b, a, b), (a, b, -a, b), (-a, b, -a, -b)):
            l = math.hypot(x1 - x0, y1 - y0) / 2; q.add(box(((x0 + x1) / 2, (y0 + y1) / 2, z), (l + 0.28 if x0 != x1 else 0.42, l + 0.28 if y0 != y1 else 0.42, 0.24), on(GOLD, 1.6), 0.12))
    for x in (-a, a):
        for y in (-b, b): q.add(stud((x, y, z + 0.15), (0, 0, 1), 1.35, IRONB.mix(GOLDDK, 0.5), 2.4, h=1.3))
    r = runes(sign, rs, 3.0).turn('y', -pi / 2); q.add(r.move(0, 0, z + 0.15)); return q


def fist(s):
    q = Part().add(rock((0, 0, 0), (6.6, 6.0, 6.4), STONE, 41 + s, 20, 0.16, 0.3, WORN, p=3.2))
    for i in range(4):  # knuckles in front, the fingers folded down and under
        y = (i - 1.5) * 3.15; q.add(block((4.9, y, 2.6), (2.6, 1.42, 2.3), PALE, 50 + i, 0.45, 2, 0.1, WORN), block((6.5, y, -1.9), (1.7, 1.36, 2.7), STONE, 60 + i, 0.4, 2, 0.1, WORN), block((4.4, y * 0.96, -5.0), (2.2, 1.3, 1.3), DARK, 70 + i, 0.3, 1, 0.1, STONE))
    q.add(block((4.0, -s * 5.6, -1.4), (3.4, 1.7, 1.9), PALE, 80, 0.5, 3, 0.1, WORN).turn('z', 0)); return q


def palm(s):
    """The same hand open, to take hold of things: a slab of a palm, four fingers a little bent (toward -x, where the palm looks) and a thumb inside."""
    q = Part().add(block((-0.4, 0, 0.2), (2.9, 6.0, 4.6), STONE, 200 + s, 0.8, 5, 0.08, WORN, top=(0.9, 0.86)), block((2.3, 0, -1.6), (1.1, 5.4, 2.4), PALE, 202 + s, 0.4, 3, 0.1, WORN))
    for i in range(4):
        y = (i - 1.5) * 3.25; f = Part().add(block((0, 0, -2.3), (1.75, 1.42, 2.6), PALE, 210 + i, 0.4, 2, 0.1, WORN), block((0, 0, -2.2), (1.5, 1.28, 2.4), STONE, 220 + i, 0.4, 2, 0.1, WORN).turn('y', 0.42).move(-0.2, 0, -4.7))
        q.add(f.turn('y', 0.16).turn('x', y * 0.028).move(-0.3, y, -4.0 + 0.10 * y * y * 0.3))
    t = Part().add(block((0, 0, -2.0), (1.7, 1.7, 2.6), PALE, 230 + s, 0.4, 2, 0.1, WORN), block((0, 0, -1.9), (1.45, 1.45, 2.1), STONE, 232 + s, 0.4, 2, 0.1, WORN).turn('x', -s * 0.35).move(0, 0, -4.2))
    return q.add(t.turn('x', -s * 0.75).turn('y', 0.35).move(-1.4, -s * 5.2, 0.6))


def chunk(i):
    """A piece of the floor thrown up by a blow, 1 across from its middle out."""
    r = [(1.0, 0.86, 0.62), (0.8, 1.0, 0.5), (0.9, 0.7, 0.82)][i]; return rock((0, 0, 0), r, DARK.mix(STONE, 0.7), 240 + i, 11, 0.24, 0.1, None, p=2.8, dent=0.2)


SH, EL, HAND = np.array([-1.0, 21.5, 38.0]), np.array([-2.0, 26.5, 28.5]), np.array([8.2, 27.0, 9.2])  # its left arm's joints as it stands (the game's: ColossusBlender.cs)


def limb(q, s, a, b):
    """A piece of an arm in its own frame: x from its joint `a` to the next, z toward the elbow's outer side."""
    m = np.array([1, s, 1]); a, b = a * m, b * m; return q.into(a, b - a, (-1.0, s * 0.35, -0.2))


def upper(s):
    q = Part(); q.add(rock((-1, s * 21.5, 38), (8.0, 7.2, 7.6), STONE, 11 + s, 24, 0.22, 0.3, WORN), rock((-1.8, s * 26.0, 29.4), (5.2, 4.8, 5.8), DARK.mix(STONE, 0.45), 15 + s, 18, 0.2, 0.28, STONE.mix(WORN, 0.22)))
    return limb(q, s, SH, EL)


def fore(s, lava=False):
    f = Part().add(block((0, 0, 0), (6.2, 5.9, 7.2), STONE, 21 + s, 0.8, 6, 0.06, WORN, top=(0.78, 0.8)))
    if lava:  # (the molten core: seams down it; between its fingers: seams)
        T = f.tree(); q = Part()
        for l in ([(-2.5, 6), (0.5, 2.5), (-1.5, -1), (1.8, -4), (0.5, -6.6)], [(3.6, 3.4), (2.2, 0.8), (3.9, -2.6)]): q.add(crack(T, l, LIGHT, 0.75, 3.4, (90, 0, 6), 0.6, 3 + s))
        q.add(crack(T, [(0.5, 0, 6), (-1.8, 0, 2), (1.2, 0, -2), (-1, 0, -6)], LIGHT, 0.7, 3.4, (0, s * 90, 6), 0.6, 9))
        return limb(q.turn('y', -0.28).move(3.6, s * 27.2, 20.5), s, EL, HAND)
    for z, k in ((4.6, 0.90), (-4.9, 1.02)):
        f.add(band(z, 6.2 * k, 5.9 * k, 1.05, 0.75, GOLD.but(bias=1.0), 8))
        for y in (-1, 1): f.add(stud((6.2 * k + 0.75, y * 3.6 * k, z), (1, 0, 0), 0.75, IRONB), stud((y * 3.6 * k, s * (5.9 * k + 0.75), z), (0, s, 0), 0.75, IRONB))
    f.add(runes(1 if s < 0 else 2, 1.55).turn('y', -0.06).move(6.35, 0, -0.2)); f.add(runes(3, 1.4).turn('z', s * pi / 2).move(0, s * 6.05, -0.2))
    q = Part().add(f.turn('y', -0.28).move(3.6, s * 27.2, 20.5), rock((6.6, s * 27.0, 14.2), (4.3, 4.2, 4.0), DARK, 25 + s, 14, 0.18, 0.2, STONE)); return limb(q, s, EL, HAND)


def hand(s, open):
    """What its forearm ends in, in the forearm's frame: a fist, or its hand open."""
    return limb((palm(s) if open else fist(s)).turn('y', 0.12).move(8.2, s * 27.0, 9.2), s, EL, HAND)


def seams(s):
    """The molten core's light between a fist's fingers."""
    h = Part()
    for i in range(3): y = (i - 1) * 3.15; h.add(tube([(7.0, y, 4.4), (7.7, y, 1.0), (8.2, y, -1.4), (7.4, y, -4.4)], [0.35, 0.7, 0.7, 0.3], on(LIGHT, 3.4), 4))
    return limb(h.turn('y', 0.12).move(8.2, s * 27.0, 9.2), s, EL, HAND)


def thigh(s): return rock((0.0, s * 9.6, 15.2), (6.6, 6.2, 6.2), DARK.mix(STONE, 0.5), 91 + s, 20, 0.2, 0.28, STONE.mix(WORN, 0.22))


def shin(s):
    q = Part().add(block((0.8, s * 11.2, 8.0), (5.6, 5.4, 5.4), STONE, 95 + s, 0.7, 5, 0.08, WORN, top=(0.86, 0.86)), block((5.2, s * 11.2, 11.2), (1.9, 3.6, 2.5), PALE, 97 + s, 0.5, 3, 0.1, WORN))
    q.add(band(5.0, 5.7, 5.5, 0.95, 0.7, GOLD.but(bias=1.0), 8, c=(0.8, s * 11.2)))
    q.add(block((2.0, s * 11.4, 2.3), (8.0, 6.3, 2.3), DARK.mix(STONE, 0.7), 99 + s, 0.6, 4, 0.06, WORN))
    for i in range(3): q.add(block((9.4, s * 11.4 + (i - 1) * 3.9, 1.9), (2.5, 1.75, 1.9), PALE, 104 + i, 0.45, 2, 0.1, WORN))
    return q


def hips():
    q = Part().add(rock((-0.6, 0, 18.5), (9.6, 12.2, 6.2), DARK, 5, 22, 0.16, 0.28, STONE), block((0.6, 0, 22.6), (9.2, 11.4, 2.5), STONE, 6, 0.6, 5, 0.06, WORN))
    # a waist cloth of stone: a gold belt, three tablets hanging from it
    q.add(band(20.4, 9.6, 11.9, 1.5, 1.1, GOLD.but(bias=1.3), 5, 32, c=(0.4, 0)))
    q.add(block((10.6, 0, 15.2), (1.1, 4.4, 5.4), SLAB.but(bias=1.0), 14, 0.5, 3, 0.05, WORN, top=(1, 0.86)), runes(2, 1.5, 2.6).move(11.9, 0, 15.2), block((10.7, 0, 20.1), (1.3, 3.0, 2.3), on(GOLD, 2.0), 15, 0.5, 0, 0.0, GOLD.mix(Mat(1, 1, 0.9), 0.35)))
    q.add(ball((12.0, 0, 20.1), (0.9, 1.6, 1.3), on(LIGHT, 2.8), 8, 5)); return q


HEART = np.array([12.4, 0, 30.4]); OUT = np.array([1, 0, 0.10])


def rump():
    """The bare stone of its chest and back."""
    q = Part().add(rock((-0.6, 0, 33.4), (12.6, 18.6, 11.4), STONE, 7, 40, 0.10, 0.4, WORN, p=2.7))
    for s in (-1, 1): q.add(block((8.6, s * 7.9, 36.4), (4.4, 7.0, 5.6), PALE, 8 + s, 0.8, 6, 0.10, WORN))
    return q.add(block((-10.6, 0, 33), (3.0, 4.0, 9.0), DARK.mix(STONE, 0.5), 12, 0.6, 5, 0.1, STONE.mix(WORN, 0.5)))


def chest():
    q = rump()
    # round its heart: a gold ring in the breast, cracks running from it
    q.add(lathe([(-2.0, 6.4), (0.2, 6.2), (0.9, 5.2), (0.6, 4.1), (-0.6, 3.9)], on(GOLD, 1.8), 12, False, False).aim(HEART, OUT))
    for i in range(8): a = i * tau / 8 + 0.39; q.add(stud(HEART + np.array([0.75, 5.0 * math.cos(a), 5.0 * math.sin(a)]), OUT, 0.62, IRONB, 3.0))
    T2 = q.tree()
    for i, l in enumerate(([(5.6, 27), (9.5, 24.8), (12.5, 25.5)], [(-5.8, 27.4), (-8.6, 23.6), (-11, 23.0)], [(4.8, 35.6), (7.0, 39.4), (10.5, 40.6), (12.6, 39.2)], [(-4.8, 35.8), (-6.2, 40.0), (-9.8, 41.2)], [(-9.8, 34.6), (-12.8, 33.0), (-14.4, 34.6)])):
        q.add(crack(T2, l, DARK, 0.75, 1.0, (90, 0, 34), 0.5, i), crack(T2, l, LIGHT, 0.4, 1.8, (90, 0, 34), 0.5, i))
    for l in ([(-90, 5, 44), (-90, 7, 38), (-90, 4.5, 33), (-90, 7.6, 27)], [(-90, -6, 40), (-90, -4.6, 35), (-90, -8, 29)]):
        q.add(crack(T2, [(0, b, c) for _, b, c in l], LIGHT, 0.45, 1.6, (-90, 0, 34), 0.5, 5))
    # under each slab the bed it is bolted to: broken stone, a hole with light in it (seen once the slab is gone)
    for s in (-1, 1):
        for at, rx, rz, w in SPOTS(s):
            b = Part().add(rock((0, 0, 0), (w * 0.72, w * 0.62, 1.7), DARK, 140 + s, 16, 0.3, 0.2, STONE), rock((0.4, 0.3, 1.2), (w * 0.34, w * 0.26, 0.8), on(LIGHT, 1.0), 150 + s, 9, 0.3, 0.0, HOT))
            for i in range(R(5, 3)): t = i * tau / 5 + s; b.add(rock((math.cos(t) * w * 0.52, math.sin(t) * w * 0.44, 1.2), (1.5, 1.3, 1.1), STONE.but(bias=0.6), 160 + i, 9, 0.3, 0.2, WORN))
            q.add(b.turn('x', rx[0]).turn('y', rx[1]).turn('z', rz).move(*at))
    return q


def SPOTS(s):
    """Where its slabs' beds are: (place, turn round x and y, round z, how wide), the shoulder's and the back's."""
    return [((-0.6, s * 15.6, 43.4), (-s * 0.42, 0.10), 0.0, 6.6), ((-10.6, s * 8.4, 40.0), (0.0, -1.02), s * -0.16, 5.4)]


def heart():
    """The light in its breast, x out from the middle of the ring: it beats, and grows as the fight goes on."""
    q = Part().add(lathe([(-0.7, 4.2), (-0.5, 0.01)], on(LIGHT, 2.0), 12, False, False), rock((0.6, 0, 0), (1.9, 2.7, 3.0), on(HOT, 3.0), 3, 14, 0.1, 0.0, HOT), ball((1.4, 0, 0), (2.2, 5.4, 5.4), on(LIGHT.but(alpha=0.22), 3.2), 12, 7)); return q


def rift(lava):
    """From Crumbling on: its breast and back split; `lava` the light welling up in them."""
    T = rump().tree(); q = Part(); w, m, b = (0.95, LIGHT, 3.2) if lava else (1.5, DARK.mix(VOID, 0.5), 2.4)
    for i, l in enumerate(([(4.5, 26.4), (8.2, 28.6), (12.4, 27.0), (15.6, 29.6)], [(-4.6, 26.0), (-7.4, 28.8), (-12.0, 27.6), (-15.0, 31.0)], [(2.6, 36.0), (3.6, 39.0), (1.6, 41.8), (3.4, 43.6)], [(-6.0, 34.0), (-9.6, 37.4), (-12.6, 36.6), (-15.4, 38.8)], [(6.2, 33.4), (10.4, 36.2), (13.2, 35.0), (15.8, 36.8)], [(-1.5, 24.8), (-3.4, 22.8), (-1.0, 21.6)])): q.add(crack(T, l, m, w, b, (90, 0, 34), 0.7, 20 + i))
    for i, l in enumerate(([(12, 42), (9, 37), (12.6, 32), (9.4, 27)], [(-12, 41), (-8.8, 36), (-12, 31), (-10, 26)], [(1.6, 43), (-1.4, 39.4)])): q.add(crack(T, [(0, y, z) for y, z in l], m, w, b, (-90, 0, 34), 0.7, 30 + i))
    return q


def slabs(s, back):
    """A slab as it lies on the shoulder or the back, the gold-edged stone the fight tears off first."""
    if back: return slab((6.4, 6.2, 2.0), 110 + s, 3 if s < 0 else 2, 1.5).turn('y', -1.02).turn('z', s * -0.16).move(-12.4, s * 8.6, 41.6)
    return slab((9.2, 7.4, 2.3), 100 + s, 0 if s < 0 else 1, 1.9).turn('x', -s * 0.50).turn('y', 0.10).move(-0.6, s * 21.6, 46.8)


def boulder():
    """The rock it lifts over its head: 10 across the middle, the middle at 0."""
    q = Part().add(rock((0, 0, 0), (10, 10, 9.2), STONE.mix(DARK, 0.35), 57, 34, 0.24, 0.5, WORN, dent=0.2)); T = q.tree()
    for i, l in enumerate(([(-6, 5), (-2, 1.5), (1, 3), (5.4, -1.5)], [(-2, 1.5), (-3.4, -3), (-1, -6)])): q.add(crack(T, l, DARK, 0.7, 1.0, (90, 0, 0), 0.6, i), crack(T, l, LIGHT, 0.32, 1.8, (90, 0, 0), 0.6, i))
    return q


def meteor():
    """The molten rock it digs out of its chest: a burning ball under a broken crust, as big as the boulder."""
    q = Part().add(ball((0, 0, 0), (8.6, 8.6, 8.6), on(lit(1.0, 0.50, 0.13), 0.0), 12, 8)); n = 17
    for i in range(n):
        z = 1 - (2 * i + 1) / n; a = i * 2.39996; h = math.sqrt(1 - z * z); q.add(rock((6.7 * h * math.cos(a), 6.7 * h * math.sin(a), 6.7 * z), (3.5 + 0.7 * (i % 3), 3.6, 3.1 + 0.4 * (i % 2)), DARK.mix(LIGHT, 0.10), 260 + i, 10, 0.22, 0.12, None, p=2.6, dent=0.15))
    return q


def head():
    """Its head, looking along x, its neck's joint at 0."""
    q = Part().add(block((-1.6, 0, 1.0), (5.4, 5.6, 5.6), STONE, 31, 0.8, 5, 0.08, WORN, top=(0.86, 0.84)), rock((-3, 0, -4), (5.4, 6.4, 4.0), DARK, 32, 16, 0.2, 0.28, STONE))
    q.add(block((3.4, 0, 1.2), (0.7, 4.8, 1.9), on(VOID, 0.6), 33, 0.0, 0, 0.0), block((2.6, 0, 3.75), (2.3, 6.1, 1.15), PALE.but(bias=1.0), 34, 0.55, 4, 0.08, WORN), block((3.6, 0, -1.6), (1.5, 1.35, 2.3), PALE.but(bias=1.0), 35, 0.4, 2, 0.1, WORN, top=(0.6, 0.7)))
    for s in (-1, 1): q.add(plate([(-1.9, -1.15), (1.5, -1.0), (1.9, 0.95), (-1.5, 0.25)][::1] if s > 0 else [(-1.5, -1.0), (1.9, -1.15), (1.5, 0.25), (-1.9, 0.95)], 0.4, on(LIGHT, 1.8)).move(4.35, s * 2.7, 1.2), box((4.85, s * 2.6, 0.75), (0.15, 0.75, 0.5), on(HOT, 2.2), 0.1), ball((4.7, s * 2.7, 1.2), (0.7, 2.3, 1.5), on(LIGHT.but(alpha=0.3), 2.4), 9, 6), block((1.6, s * 5.5, -1.2), (3.2, 1.0, 3.3), PALE, 36 + s, 0.45, 3, 0.1, WORN))
    # a gold headband with a stone of light, a crest of slabs behind it
    q.add(band(5.4, 4.9, 4.9, 1.05, 0.75, GOLD, 7, c=(-1.6, 0)), rock((4.2, 0, 5.6), (0.9, 1.5, 1.7), on(LIGHT, 2.4), 4, 12, 0.1, 0.0, HOT))
    for i in range(3): q.add(block((1.2 - 3.6 * i, 0, 8.2 - 0.5 * i), (1.55, 1.7, 2.7 - 0.35 * i), PALE if i % 2 == 0 else STONE, 130 + i, 0.45, 2, 0.08, WORN).turn('y', 0))
    return q.move(3.0, 0, 3.0)


def jaw():
    """A heavy block with a beard of cut stone, in the head's frame."""
    q = Part().add(block((2.6, 0, -5.2), (4.0, 5.2, 2.5), STONE, 38, 0.7, 4, 0.08, WORN, top=(1, 1.08)), box((6.0, 0, -3.0), (0.5, 2.6, 0.3), on(VOID, 0.7), 0.1))
    for i in range(5): y = (i - 2) * 2.05; q.add(block((6.0, y, -7.0 + 0.35 * abs(i - 2)), (1.0, 0.92, 2.7 - 0.42 * abs(i - 2)), PALE.but(bias=0.8), 120 + i, 0.35, 1, 0.06, WORN))
    return q.move(3.0, 0, 3.0)


NECK, NOD = np.array([9.1, 0, 42.2]), -0.40  # its neck's joint and how it holds its head (the game's: ColossusBlender.cs)


def parts():
    q = {'hips': hips(), 'heart': heart(), 'rift': rift(False), 'lava': rift(True), 'jaw': jaw(), 'boulder': boulder(), 'meteor': meteor(), **{'chunk%d' % i: chunk(i) for i in range(3)}}; c = chest(); h = head()
    way = np.array([math.cos(NOD), 0, -math.sin(NOD)]); near = Part().add(h.copy().aim(NECK, way), q['jaw'].copy().aim(NECK, way))
    for s, n in ((-1, 'L'), (1, 'R')):
        q.update({'upper' + n: upper(s), 'fore' + n: fore(s), 'veins' + n: fore(s, True), 'fist' + n: hand(s, False), 'palm' + n: hand(s, True), 'seams' + n: seams(s), 'thigh' + n: thigh(s), 'shin' + n: shin(s), 'slab' + n: slabs(s, False), 'back' + n: slabs(s, True)}); m = np.array([1, s, 1])
        near.add(q['upper' + n].copy().aim(SH * m, (EL - SH) * m, (-1.0, s * 0.35, -0.2)), *(q[k + n].copy().aim(EL * m, (HAND - EL) * m, (-1.0, s * 0.35, -0.2)) for k in ('fore', 'fist')))
    q['chest'] = (c, near); q['head'] = (h, Part().add(q['jaw'].copy(), c.copy().into(NECK, way))); return q


AGAINST = {'hips': ['chest'], 'chest': ['hips']}  # (what always lies on what: the faces between are left out)
FREE = [a + b for a in ('upper', 'fore', 'fist', 'palm', 'thigh', 'shin', 'slab', 'back') for b in 'LR'] + ['head', 'jaw', 'boulder', 'meteor', 'chunk0', 'chunk1', 'chunk2']
near = lambda n: AGAINST.get(n) or ([n.replace('thigh', 'shin'), 'hips'] if 'thigh' in n else [n.replace('shin', 'thigh'), 'hips'] if 'shin' in n else ['fore' + n[-1]] if n[:4] in ('fist', 'palm') else ['fist' + n[-1]] if 'fore' in n else [])
if __name__ == '__main__': build(sys.argv[1], parts, near=near, against=lambda n: AGAINST.get(n, []), reach=11, free=FREE)
