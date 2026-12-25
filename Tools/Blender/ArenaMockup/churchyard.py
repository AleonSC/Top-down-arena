"""What the Lich's graveyard is made of: rough mossy stone, headstones, tombs lit from inside, lanterns of his fire, ivy, grass, railings, dead trees,
old paving and chest tombs. Used by the mockup's look (lich_looks.py, graveyard) and by its kit in the game (../ArenaKit/graveyard.py).
`m` is yard()'s: the materials, the small things stood as copies, and the dice they fall by (m.rng)."""
import math
from types import SimpleNamespace
import numpy as np
from bones import Model, flame, lying, mossy, soul_fire, standing, turned
from chapel import cut, lancet_line, ringed, timber
from kit import Mat, clear
from materials import concrete, mix, noise, painted, ramp
from mathutils import Vector
from solids import B, U, W, dice
from wax import around, on_face, on_top, string

# mouldings along a wall, (out, up) from the bottom: the plinth, the coping
PLINTH = [(2.6, -10), (2.6, 5.), (1.6, 6.4), (-3, 6.8)]
COPING = [(-3, 60.), (1.4, 60.), (3.6, 61.2), (3.8, 65.2), (.6, 70.6), (-4, 72.2)]
RUNES = ([(0, 1.6), (1.2, 0), (0, -1.6), (-1.2, 0), (0, 1.6)], [(-1.1, 1.4), (1.1, 1.4), (-1.1, -1.4), (1.1, -1.4)], [(0, -1.7), (0, 1.7), (1.2, .5), (0, -.2), (-1.2, .5)])  # (the ones on his stole)


# --- shapes ---------------------------------------------------------------------------------------------------------------------------------

def pick(models, *k):
    return models[int(dice(*k) * len(models)) % len(models)]


def framed(M):
    return lambda u, v, h: M @ (Vector((u, v, h)) * U)


def strokes(mat, put, line, w, h0, h1):
    """A line drawn `w` wide to each side, standing from h0 to h1; each stretch a hair over the last, so no two share a plane where they cross."""
    for k, ((a, b), (c, d)) in enumerate(zip(line, line[1:])):
        l, up = math.hypot(c - a, d - b), h1 + .02 * k
        u, v = (c - a) / l * w, (d - b) / l * w
        cut(mat, put, [(a - u + v, b - v - u), (c + u + v, d + v - u), (c + u - v, d + v + u), (a - u - v, b - v + u)], h0, up)


def rune(mat, put, k, r, h0, h1, u=0., v=0., turn=0.):
    c, s = math.cos(turn), math.sin(turn)
    strokes(mat, put, [(u + r * (x * c - y * s), v + r * (x * s + y * c)) for x, y in RUNES[k % 3]], r * .14, h0, h1)


def headstone(k, w, h):
    """A headstone's outline (u, v), counter-clockwise: rounded, pointed, shouldered or a cross."""
    arc = lambda r, v, a0=0, a1=180, n=12: [(r * math.cos(math.radians(a0 + (a1 - a0) * i / n)), v + r * math.sin(math.radians(a0 + (a1 - a0) * i / n))) for i in range(n + 1)]
    if k == 0:
        return [(-w, 0), (w, 0)] + arc(w, h - w)
    if k == 1:
        return lancet_line(2 * w, 0, h - 1.73 * w)
    if k == 2:
        return [(-w, 0), (w, 0), (w, h - w * .8), (w * .72, h - w * .72)] + arc(w * .72, h - w * .72)[1:-1] + [(-w * .72, h - w * .72), (-w, h - w * .8)]
    t = w * .30
    return [(-t, 0), (t, 0), (t, h * .56), (w * .86, h * .56), (w * .86, h * .56 + 2 * t), (t, h * .56 + 2 * t), (t, h), (-t, h), (-t, h * .56 + 2 * t), (-w * .86, h * .56 + 2 * t), (-w * .86, h * .56), (-t, h * .56)]


# --- materials ------------------------------------------------------------------------------------------------------------------------------

def mist(name):
    """His light through a fog: brightest at the ground."""
    m = Mat(name, (.02, .04, .03), .9, spec=.1)
    z = m.n('ShaderNodeSeparateXYZ')
    m.link(m.coords(), z.inputs[0])
    m.link(mix(m, ramp(m, z.outputs[2], .15, 1.5, 0, 1), (.55, 1., .74), (.10, .40, .27)), 'Emission Color')
    k = m.n('ShaderNodeMath', operation='MULTIPLY')
    m.link(ramp(m, z.outputs[2], .1, 1.9, 1.15, .10), k.inputs[0])
    m.link(ramp(m, noise(m, 1.3, 4., .6, .8), .34, .64, .45, 1.2), k.inputs[1])
    m.link(k.outputs[0], 'Emission Strength')
    return m.m


def tint(name, a, b, rough=.8):
    """Each copy its own colour, from a to b."""
    m = Mat(name, a, rough, 0., spec=.2)
    m.link(mix(m, m.n('ShaderNodeObjectInfo').outputs['Random'], a, b), 'Base Color')
    return m.m


def yard(power=9.):
    """`power`: how bright his fire burns."""
    m = SimpleNamespace(rng=np.random.default_rng(4))
    m.walls = [mossy('Wall stone %d' % k, c, much=.42) for k, c in enumerate(((.262, .272, .290), (.300, .308, .322), (.226, .238, .260)))]
    m.cope, m.dark, m.slab = mossy('Coping', (.335, .342, .350), much=.72), concrete('Mortar', (.100, .102, .112)), mossy('Tomb lid', (.315, .322, .332), much=.18)
    m.graves = [mossy('Headstone %d' % k, c, much=.34, stain=.6) for k, c in enumerate(((.46, .455, .45), (.36, .375, .40), (.42, .40, .375)))]
    m.letter, m.turf = Mat('Lettering', (.125, .130, .140), .9).m, mossy('Turf', (.120, .098, .070), (.105, .135, .060), .95, .6, .95)
    m.paving = [mossy('Paving %d' % k, c, (.085, .110, .055), .10, .55, .74) for k, c in enumerate(((.176, .180, .192), (.202, .205, .215), (.154, .160, .174)))]
    m.iron, m.fire = painted('Railing', (.070, .074, .084), .45, .7, .14, (.30, .18, .12)), flame(soul_fire(power=power))
    m.behind, m.pane, m.bark = mist('Light in the tomb'), clear('Lantern pane', (.86, 1., .92), .08, .92), timber('Dead bark', (.330, .300, .290), 'z', .55, .92)
    grass, ivy, fallen = tint('Grass', (.120, .165, .065), (.235, .225, .105)), tint('Ivy', (.070, .130, .062), (.140, .195, .085), .5), tint('Fallen leaf', (.30, .175, .085), (.185, .115, .075))
    m.tufts = []
    for q in range(4):  # a tuft of grass, x right, y away, z up
        vs, fs = [], []
        for _ in range(15):
            a, r, high = m.rng.uniform(0, 6.28), m.rng.uniform(0, 1.8), m.rng.uniform(2.6, 6.2)
            c, o = np.array((r * math.cos(a), r * math.sin(a), 0)), np.array((math.cos(a), math.sin(a), 0)) * m.rng.uniform(.4, 2.6)
            w, i = np.array((-math.sin(a), math.cos(a), 0)) * .34, len(vs)
            vs += [c - w, c + w, c + o * .35 + w * .8 + (0, 0, high * .6), c + o * .35 - w * .8 + (0, 0, high * .6), c + o + (0, 0, high)]
            fs += [(i, i + 1, i + 2, i + 3), (i + 3, i + 2, i + 4)]
        m.tufts.append(Model('Tuft %d' % q, (grass, np.array(vs), fs, None)))
    leaf = np.array([(0, 0, 0), (.9, .35, .12), (.62, 1.05, .10), (0, 1.75, 0), (-.62, 1.05, .10), (-.9, .35, .12), (0, .85, .24)], float)
    fan = [(6, 0, 1), (6, 1, 2), (6, 2, 3), (6, 3, 4), (6, 4, 5), (6, 5, 0)]
    m.creeper, m.litter = Model('Ivy leaf', (ivy, leaf, fan, None)), Model('Fallen leaf', (fallen, leaf * (.8, 1, 1.6), fan, None))
    return m


# --- what grows and falls -------------------------------------------------------------------------------------------------------------------

def grow(m, x, y, z, size=1.):
    m.tufts[int(m.rng.integers(4))].put(lying(x, y, z, m.rng.uniform(0, 360)), size * m.rng.uniform(.75, 1.25))


def fall(m, x, y, z, lo=1.3, hi=2.3, tip=20.):
    """A dead leaf."""
    m.litter.put(lying(x, y, z, m.rng.uniform(0, 360)) @ turned(x=m.rng.uniform(-tip, tip), y=m.rng.uniform(-tip, tip)), m.rng.uniform(lo, hi))


def climb(m, e, s, z, up, length, lo=2., hi=None, straight=.12):
    """A strand of ivy along a face, up from the ground (up 1) or down from the top (-1), between lo and hi along it; `straight`: how
    soon it turns back to the upright."""
    hi, r = e.len - 2 if hi is None else hi, m.rng
    way, path = 90. * up + r.uniform(-20, 20), []
    for _ in range(int(length / 2.2)):
        path.append(e.at(s, .9, z))
        for _ in range(3):
            m.creeper.put(e.frame(s + r.normal(0, 1.6), 1.2 + r.uniform(0, 1.3), z + r.normal(0, 1.6)) @ turned(z=r.uniform(100, 260), x=r.uniform(-35, 10), y=r.uniform(-25, 25)), r.uniform(1.7, 3.1))
        way += r.normal(0, 15) + (90 * up - way) * straight
        s, z = s + 2.2 * math.cos(math.radians(way)), z + 2.2 * math.sin(math.radians(way))
        if not (lo < s < hi and 3 < z < 71):
            break
    if len(path) > 2:
        string(m.bark, path, [.55] * len(path), 5)


def tree(m, p, way, long, fat, depth):
    """A dead tree from p (Blender)."""
    path, r, g = [p], [fat], m.rng
    for k in range(3):
        way = (way + Vector((g.normal(0, .20), g.normal(0, .20), g.normal(.05, .13)))).normalized()
        path.append(path[-1] + way * long / 3 * U)
        r.append(fat * (1 - .15 * (k + 1)))
    string(m.bark, path, r, 8 if fat > 2 else 5)
    if depth:
        for k in range(2 + (g.random() < .55)):
            tree(m, path[-1 - (k > 1)], (way + Vector((g.normal(0, .75), g.normal(0, .5), g.uniform(-.15, .5)))).normalized(), long * g.uniform(.62, .84), r[-1] * g.uniform(.56, .8), depth - 1)


# --- the walls ------------------------------------------------------------------------------------------------------------------------------

def courses(m, e, s0, s1):
    """Rough courses of stone on a face, from s0 to s1."""
    z = 6.6
    for k, high in enumerate((10.6, 12.4, 9.6, 11.4, 9.6)):
        s = s0
        while s < s1 - .5:
            x, y = e.world(s)
            w = min(11 + 13 * dice(x + k * 9, y, 13 + k), s1 - s)
            if s1 - s - w < 7:
                w = s1 - s
            B.on(m.walls[int(dice(x, y + k * 5, 14) * 3)], e, s + .4, s + w - .4, -3, -.7 + 1.5 * dice(x, y, 15 + k), z + .35, min(z + high, 60) - .35, 1.1)
            s += w
        z += high


def pier(m, e, s):
    """Dressed blocks over the joint of two panels."""
    for k, (z0, z1) in enumerate(((0, 18), (18, 31), (31, 46), (46, 60.6))):
        B.on(m.walls[(k + int(s)) % 3], e, s - 5.2 + .5 * (k % 2), s + 5.2 - .5 * (k % 2), -2, 3. + .4 * (k % 2), z0 + .3, z1 - .3, 1.)


def arch():
    return lancet_line(27, 3.4, 26)


def tomb_frame(m, e, mid):
    """The moulding round a tomb's way in."""
    line, put = arch(), on_face(e, mid)
    B.tube(m.graves[0], [put(u, v, 1.8) for u, v in line[1:] + line[:1]], 1.7, 8)


def tomb_gate(m, e, mid):
    """His light behind its bars."""
    put = on_face(e, mid)
    cut(m.behind, put, arch(), .8, 1.3)
    for k in range(-3, 4):
        top = 26 + math.sqrt(max(0, 27 ** 2 - (13.5 + abs(k) * 3.9) ** 2)) - 1
        B.tube(m.iron, [put(k * 3.9, 3.4, 2.4), put(k * 3.9, top, 2.4)], .62, 6)
    for z in (13, 26):
        B.on(m.iron, e, mid - 13, mid + 13, 1.8, 3.2, z - .8, z + .8, .3)
    B.on(m.iron, e, mid - 2.4, mid + 2.4, 2.6, 4.2, 15, 21, .5)


def tomb_front(m, e, mid, k):
    """Its step, columns and gable, a rune in the gable."""
    put, (pale, grey) = on_face(e, mid), m.graves[:2]
    B.on(m.cope, e, mid - 31, mid + 31, -1, 6.4, 0, 3.4, .8)
    for u in (-23, 23):
        B.on(pale, e, mid + u - 4.6, mid + u + 4.6, 0, 6., 3.4, 7, .6)
        B.lathe(pale, e.at(mid + u, 2.4, 0), (0, 0, 1), [(3.4, 7), (3., 8.4), (2.7, 40), (3.4, 41.6), (4.4, 44)], 16)
        B.on(pale, e, mid + u - 4.6, mid + u + 4.6, 0, 6., 43.6, 46, .5)
    B.on(grey, e, mid - 30, mid + 30, 0, 5.8, 46, 50.4, .7)
    cut(grey, put, [(-31, 50.4), (31, 50.4), (0, 65)], -1, 5.2)
    cut(pale, put, [(-24, 52.4), (24, 52.4), (0, 63)], 5.2, 5.7)
    rune(m.letter, put, k, 2.6, 5.7, 5.85, 0, 56.2)


def stone(m, e, s, d, w, h, k, lean, tilt):
    """A headstone let into the ground `d` out from a wall, leaning back against it."""
    x, y = e.world(s)
    put, line = framed(e.frame(s, d, -1) @ turned(z=tilt, x=lean)), headstone(k, w, h)
    body = pick(m.graves, x, y, 11)
    cut(body, put, line, -1.6, 1.4)
    if k == 3:
        ringed(body, lambda u, v, q: put(u, v + h * .56 + w * .30, q), w * .42, w * .64, 1.2, 28)
        return
    my = sum(v for _, v in line) / len(line)
    cut(body, put, [(u * .86, my + (v - my) * .90) for u, v in line], 1.4, 2.0)
    strokes(m.letter, put, [(0, h * .56), (0, h * .86)], .5, 1.9, 2.08)
    strokes(m.letter, put, [(-w * .30, h * .76), (w * .30, h * .76)], .5, 1.9, 2.1)
    for q in range(3):
        l = w * (.62 - .12 * q - .1 * dice(x, q, 3))
        strokes(m.letter, put, [(-l, h * (.45 - .10 * q)), (l, h * (.45 - .10 * q))], .36, 1.9, 2.08)


def lantern(m, e, s, d=11.):
    """His fire in an iron lantern, hanging `d` out from the wall."""
    p = e.at(s, d, 33)
    B.lathe(m.iron, p, (0, 0, 1), [(.01, -1.4), (5.6, -1.2), (6.2, 0), (5.2, 1.2), (.01, 1.2)], 6)
    B.lathe(m.pane, p, (0, 0, 1), [(4.2, 1.2), (5.2, 12.6)], 6)
    B.lathe(m.iron, p, (0, 0, 1), [(6.6, 12.6), (5.4, 14), (2.2, 16.4), (1.4, 17.6), (.01, 17.8)], 6)
    for k in range(6):
        c = Vector((math.cos(k * math.pi / 3), math.sin(k * math.pi / 3), 0)) * U
        B.tube(m.iron, [p + c * 4.6 + Vector((0, 0, U)), p + c * 5.6 + Vector((0, 0, 12.8 * U))], .46, 5)
    m.fire.put(e.frame(s, d, 34), .95)


# --- the rim --------------------------------------------------------------------------------------------------------------------------------

def finial(m, x, y, z, cross):
    """What a post bears: a stone urn or a cross."""
    if cross:
        cut(m.graves[1], framed(standing(x, y, z)), headstone(3, 9, 23), -1.7, 1.7)
    else:
        B.lathe(m.graves[0], W(x, y, z), (0, 0, 1), [(5, 0), (4.4, 1.4), (2, 3), (1.8, 4.4), (4.6, 8.4), (5.6, 12), (5.2, 13.6), (5.9, 14.4), (3.4, 16), (1.2, 18.4), (.01, 19)], 16)


def spear(iron, foot, top):
    """One of the railing's bars and its point."""
    B.tube(iron, [foot, top], .66, 6)
    B.lathe(iron, top, (0, 0, 1), [(.7, 0), (1.9, 2.4), (1.1, 5), (.01, 8.4)], 4)


# --- the floor ------------------------------------------------------------------------------------------------------------------------------

def flags(m, x, y, w, h, seed, keep=lambda x, y: True):
    """A square of old paving, no two stones alike, grass in its joints. `keep`: which stones are laid, by their middles."""
    a = dice(x, y, seed)
    if max(w, h) > 40 or max(w, h) > 26 and a < .62:
        f = .36 + .28 * dice(y, x, seed)
        if w >= h:
            flags(m, x, y, w * f, h, seed + 1, keep), flags(m, x + w * f, y, w * (1 - f), h, seed + 2, keep)
        else:
            flags(m, x, y, w, h * f, seed + 1, keep), flags(m, x, y + h * f, w, h * (1 - f), seed + 2, keep)
    elif keep(x + w / 2, y + h / 2):
        B.box(m.paving[int(dice(x + 1, y, 3) * 3)], x + .7, y + .7, -4, x + w - .7, y + h - .7, -.25 + .3 * dice(x, y, 4), .9)
        if dice(x, y, 6) < .30:
            grow(m, x + m.rng.uniform(-1, 1), y + m.rng.uniform(0, h), -.4, .55)


def setts(m, x, y):
    """Rings of small stones round a place, 118 across to their grass edge."""
    put = on_top(x, y, 0)
    ringed(m.turf, on_top(x, y, -.4), .01, 118, 0, 64)
    for k in range(9):
        r0, n = 9 + k * 12, max(5, round(2 * math.pi * (15 + k * 12) / 17))
        for i in range(n):
            a0, a1 = (i + .5 * (k % 2)) * 2 * math.pi / n, (i + 1 + .5 * (k % 2)) * 2 * math.pi / n
            g = .8 / (r0 + 6)
            ring = [(r0 + .7, a0 + g), (r0 + 11.3, a0 + g), (r0 + 11.3, (a0 + a1) / 2), (r0 + 11.3, a1 - g), (r0 + .7, a1 - g), (r0 + .7, (a0 + a1) / 2)]
            cut(m.paving[0 if k == 7 else 2 if k == 4 else int(dice(i, k, 7) * 3)], put, [(r * math.cos(a), r * math.sin(a)) for r, a in ring], -.6, .05 + .22 * dice(i, k, 8))
    cut(m.paving[1], put, [(8.4 * math.cos(a), 8.4 * math.sin(a)) for a in (2 * math.pi * k / 20 for k in range(20))], -.6, .2)


# --- crates ---------------------------------------------------------------------------------------------------------------------------------

def chest_tomb(m, x, y, h, turn=0., bound=False):
    """A stone chest h from its middle to its sides, 34 high, a cross on its lid; the lid pushed round by `turn` (degrees). `bound`: shut with iron, his
    rune on it in the cross's place. Gives back its sides."""
    B.box(m.walls[2], x - h - .6, y - h - .6, 0, x + h + .6, y + h + .6, 4.4, .9)
    B.box(m.letter, x - h + 2.4, y - h + 2.4, 4, x + h - 2.4, y + h - 2.4, 25)
    sides, c = around(x, y, h - 1.)[1], h - 1
    for fx in (-1, 1):
        for fy in (-1, 1):
            B.box(m.graves[1], x + fx * (c - 3.1), y + fy * (c - 3.1), 4.4, x + fx * (c + .1), y + fy * (c + .1), 26.5, .5)
    for e in sides:
        w = e.len
        B.on(m.graves[2], e, 5, w - 5, -2.4, -1.2, 4.4, 26, .3)
        for u in (0, w - 5.4):
            B.on(m.graves[1], e, u, u + 5.4, -3, 0, 4.4, 26.4, .7)
        put = on_face(e, w / 2, 15)
        if bound:
            rune(m.letter, put, 2, 4.4, -1.25, -1.1)
            for u in (.27, .73):
                B.on(m.iron, e, w * u - 1.9, w * u + 1.9, -3, .9, 3., 27, .4)
        else:
            strokes(m.letter, put, [(0, -6), (0, 7)], .8, -1.25, -1.1)
            strokes(m.letter, put, [(-4, 2.6), (4, 2.6)], .8, -1.25, -1.08)
    co, si = math.cos(math.radians(turn)), math.sin(math.radians(turn))
    top = lambda u, v, q: W(x + (u * co - v * si), y - (u * si + v * co), q)
    k = h - 2.4 if turn else h + .8
    B.hexa(m.slab, top, (-k, -k, 26.2), (k, k, 30.6), 1.2)
    B.hexa(m.slab, top, (-k + 4, -k + 4, 30.4), (k - 4, k - 4, 32.4), 1.)
    if bound:
        rune(m.letter, top, 2, 5.2, 32.3, 32.6)
        for f in (-.46, .46):
            B.hexa(m.iron, top, (-k - .7, f * h - 1.9, 26), (k + .7, f * h + 1.9, 33.6), .5)
            B.hexa(m.iron, top, (f * h - 1.9, -k - .7, 26), (f * h + 1.9, k + .7, 33.2), .5)
            for g in (-.46, .46):
                B.lathe(m.iron, top(f * h, g * h, 33.4), (0, 0, 1), [(2.6, 0), (2.2, 1.), (.01, 1.5)], 12)
    else:
        for a in ((-2.2, -12, 2.2, 13, 34), (-8, 2.6, 8, 7, 33.9)):
            B.hexa(m.slab, top, (a[0], a[1], 32), (a[2], a[3], a[4]), .6)
    return sides
