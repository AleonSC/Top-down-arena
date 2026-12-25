"""What the Storm Herald's storm coast is made of: wet harbour blocks under a coping, weed and barnacles up to the high-water mark, tarred piles, caged
lamps, foghorns, drains, mooring rings, ladders, quay slabs, lobster pots, bollards, a lighthouse, and the sea thrown over it. Used by the mockup's look
(gale_looks.py, stormcoast) and by its kit in the game (../ArenaKit/stormcoast.py). `m` is harbour()'s materials; `e` a wall's face (solids.py, Edge)."""
import math
from types import SimpleNamespace
import numpy as np
from chapel import cloth, timber
from kit import Mat, glow, lin
from materials import concrete, painted, ramp
from mathutils import Vector
from solids import B, U, W, dice
from wax import blob, on_face, on_top, soft, string

UP = Vector((0, 0, 1))
# mouldings along a wall, (out, up) from the bottom
FOOT = [(8, -3), (6.4, 1.6), (4., 4.4), (1.2, 7), (-4, 8)]
COPING = [(-4, 59.6), (2.8, 59.6), (4.8, 61.2), (4.8, 69.), (3.6, 70.4), (-1, 70.4)]


def ring_of(mat, p, axis, r, fat, n=32, m=10):
    """A hoop round `axis`."""
    B.lathe(mat, p, axis, [(r + fat * math.cos(2 * math.pi * k / m), fat * math.sin(2 * math.pi * k / m)) for k in range(m + 1)], n)


def water(name, much=.8, lo=.46, hi=.66, foot=None, fine=9.):
    """Water in the air or down a wall: streaks of it, see-through between them. foot: (z, z) it thins out between, units."""
    m = Mat(name, (.74, .84, .90), .16, 0., spec=.6)
    p = m.n('ShaderNodeMapping')
    p.inputs['Scale'].default_value = (fine, fine, .75)
    m.link(m.coords(), p.inputs[0])
    f = m.n('ShaderNodeTexNoise', Scale=1., Detail=4., Roughness=.6, Distortion=.35)
    m.link(p.outputs[0], f.inputs['Vector'])
    k = ramp(m, f.outputs[0], lo, hi, 0, much)
    if foot:
        sep, q = m.n('ShaderNodeSeparateXYZ'), m.n('ShaderNodeMath', operation='MULTIPLY')
        m.link(m.coords(), sep.inputs[0])
        m.link(k, q.inputs[0])
        m.link(ramp(m, sep.outputs[2], foot[0] * U, foot[1] * U, .25, 1), q.inputs[1])
        k = q.outputs[0]
    m.link(k, 'Alpha')
    m.set('Emission Color', (*lin((.55, .72, .86)), 1)).set('Emission Strength', .16)
    return m.m


def harbour():
    """The materials."""
    m = SimpleNamespace()
    m.rock = [concrete('Harbour stone %d' % k, c, .3, .55, .48) for k, c in enumerate(((.175, .222, .232), (.210, .258, .268), (.140, .182, .194)))]
    m.lid = [concrete('Harbour top %d' % k, c, 1., .5, .46) for k, c in enumerate(((.290, .345, .352), (.330, .388, .392), (.255, .305, .315)))]
    m.quay = [concrete('Quay %d' % k, c, 1., .5, .42) for k, c in enumerate(((.112, .146, .160), (.134, .170, .184), (.094, .125, .140)))]
    m.joint = Mat('Joint', (.028, .034, .042), .4).m
    m.weed = [Mat('Weed %d' % k, c, .34, 0., spec=.6).m for k, c in enumerate(((.070, .165, .085), (.125, .190, .060), (.140, .115, .050)))]
    m.shell = Mat('Barnacle', (.52, .52, .48), .8).m
    m.pile = timber('Pile', (.170, .135, .115), 'z', .5, .5)
    m.iron, m.rope = painted('Wet iron', (.105, .100, .100), .36, .7, .16, (.34, .17, .09)), cloth('Rope', (.46, .39, .28))
    m.red, m.white, m.brass = painted('Red paint', (.56, .085, .060), .34, .05, .10, (.42, .36, .32)), painted('White paint', (.70, .71, .70), .38, .02, .10, (.40, .33, .27)), painted('Horn', (.68, .47, .20), .30, .85, .08, (.24, .30, .26))
    m.lamp, m.beam = glow('Harbour lamp', (1., .84, .56), 12.), glow('Lighthouse lamp', (1., .96, .82), 60.)
    m.spray, m.drops = water('Spray', .92, .34, .60, fine=5.), Mat('Drops', (.80, .88, .94), .2, 0., spec=.7).set('Emission Color', (*lin((.7, .82, .95)), 1)).set('Emission Strength', .22).m
    m.hole = Mat('Drain', (.01, .012, .015), .9).m
    m.net, m.slat = Mat('Net', (.10, .20, .21), .8).m, [timber('Slat %s' % w, (.34, .265, .195), w, .5, .55) for w in 'xy']
    m.float_ = [painted('Float %d' % k, c, .34, 0., .08, (.5, .5, .48)) for k, c in enumerate(((.68, .17, .07), (.72, .71, .66), (.10, .26, .44)))]
    return m


# --- along a wall ---------------------------------------------------------------------------------------------------------------------------

def blocks(m, e):
    """Three courses of big rough blocks."""
    x, y = e.world(0)
    for k in range(3):
        z0, z1 = 6 + 18 * k, 6 + 18 * (k + 1)
        n = max(1, round(e.len / 40))
        ends = [0] + [(i + (.5 if k % 2 else 0)) * e.len / n for i in range(1 - k % 2, n)] + [e.len]
        for a, b in zip(ends, ends[1:]):
            if b - a > 1:
                block(m, e, a, b, z0, z1, a + x, b + x, k + y)


def block(m, e, a, b, z0, z1, p, q, r):
    B.on(m.rock[int(dice(p, r, 11) * 3)], e, a + .4, b - .4, -4.4, -.6 + 2.2 * dice(q, r, 12), z0 + .4, z1 - .4, 1.7)


def weeds(m, e, rng):
    for k in range(int(e.len / 3.2)):
        s, long = 1.5 + 3.2 * k + rng.uniform(-1, 1), 7 + 15 * soft(e.world(3.2 * k)[0], e.world(3.2 * k)[1], 34, 6) + rng.uniform(-3, 4)
        w = 1.6 * rng.normal(0, 1)
        string(m.weed[int(rng.integers(3))], [e.at(s, 2.6, long), e.at(s + w * .4, 4.2, long * .66), e.at(s + w, 4.8 + rng.uniform(0, 2), long * .3), e.at(s + w * 1.3, 6.4 + rng.uniform(0, 2.4), .4)], [.4, 1.5, 1.7, .5], 5)


def barnacles(m, e, rng):
    for k in range(int(e.len / 7)):
        s, z = rng.uniform(2, e.len - 2), rng.uniform(8, 30)
        B.lathe(m.shell, e.at(s, 1., z), e.n.to_3d(), [(1.5, 0), (.9, 1.3), (.5, 1.2), (.4, .4)], 7)


def pile(m, e, s):
    """A fender pile, banded and roped."""
    p = e.at(s, 4.6, -6)
    B.lathe(m.pile, p, UP, [(5.6, 0), (5.3, 40), (5.1, 80), (4.2, 82.4), (.01, 82.8)], 18)
    for z in (24, 62):
        B.lathe(m.iron, p, UP, [(5.4, z), (6., z + .3), (6., z + 3), (5.3, z + 3.3)], 18)
    for k in range(4):
        ring_of(m.rope, p + UP * (44 + 1.7 * k) * U, UP, 5.7, .9, 16, 6)


def mooring(m, e, mid):
    """A mooring ring, a line blown out from it."""
    put = on_face(e, mid, 34)
    B.on(m.iron, e, mid - 6, mid + 6, 0, 2.8, 36, 48, .8)
    ring_of(m.iron, put(0, .5, 4), (e.n.to_3d() + UP * .3), 8.6, 1.35, 26, 8)
    f = 1 if e.t.x >= 0 else -1
    string(m.rope, [put(0, -8, 5), put(2 * f, -13, 6.4), put(8 * f, -18, 8), put(15 * f, -21, 9), put(23 * f, -20, 11), put(29 * f, -23, 12)], [1.25] * 6, 8)


def drain(m, e, mid):
    B.lathe(m.rock[1], e.at(mid, 1, 37), e.n.to_3d(), [(16, -1), (16, 2), (14.4, 3.4), (11, 3), (10.4, -2)], 28)
    B.lathe(m.hole, e.at(mid, 1, 37), e.n.to_3d(), [(10.6, 1.2), (.01, 1.2)], 24)


def ladder(m, e, mid):
    for f in (-7, 7):
        B.tube(m.iron, [e.at(mid + f, 5.4, 2), e.at(mid + f, 5.4, 66), e.at(mid + f, 2, 74)], 1.1, 8)
    for k in range(8):
        B.tube(m.iron, [e.at(mid - 7, 5.4, 8 + 7.6 * k), e.at(mid + 7, 5.4, 8 + 7.6 * k)], .8, 6)


def foghorn(m, e, mid):
    B.on(m.red, e, mid - 10, mid + 10, 0, 4, 28, 46, 1.2)
    way = (e.n.to_3d() + Vector((0, 0, -.25)) + e.t.to_3d() * .1).normalized()
    B.lathe(m.brass, e.at(mid, 3, 38), way, [(3, 0), (2.4, 3), (2.8, 6), (4.6, 10), (8.4, 13), (12, 14.4), (12.4, 15.2), (11.4, 15), (5, 11), (.01, 9)], 26)


def caged_lamp(m, e, s):
    """A caged lamp under a hood."""
    B.on(m.iron, e, s - 4, s + 4, -1, 3, 38, 52, .8)
    B.tube(m.iron, [e.at(s, 2, 48), e.at(s, 7, 51), e.at(s, 10, 48)], 1.2, 8)
    p = e.at(s, 10, 48)
    B.lathe(m.red, p, UP, [(.01, 2.4), (3, 1.6), (8, -2.4), (8.2, -3.4), (3, -1)], 20)
    B.lathe(m.lamp, p, UP, [(3.2, -2), (3.8, -6), (3., -10), (.01, -11.4)], 14)
    for k in range(6):
        a = math.pi / 3 * k
        c = Vector((math.cos(a), math.sin(a), 0))
        B.tube(m.iron, [p + (c * 5 - UP * 2.4) * U, p + (c * 5.4 - UP * 8) * U, p + (c * 2 - UP * 12.6) * U], .4, 5)


# --- the rim, the quay ----------------------------------------------------------------------------------------------------------------------

def bollard(m, x, y, z=72):
    B.lathe(m.iron, W(x, y, z), UP, [(7, 0), (7, 1.4), (4, 2.6), (3.6, 9), (6.6, 12), (6., 14), (.01, 14.6)], 18)


def slabs(mats, x, y, gap=.7, cuts=(.30, .5, .72), w=72):
    """A square of floor, 72 a side, whole or cut in two or three."""
    r = dice(x, y)
    parts = [(0, 0, w, 72)] if r < cuts[0] else [(0, 0, w, 30), (0, 30, w, 72)] if r < cuts[1] else [(0, 0, w * .56, 72), (w * .56, 0, w, 72)] if r < cuts[2] else [(0, 0, w * .5, 40), (w * .5, 0, w, 40), (0, 40, w, 72)]
    for k, (a, b, c, d) in enumerate(parts):
        B.box(mats[int(dice(x + k, y, 3) * len(mats))], x + a + gap, y + b + gap, -4, x + c - gap, y + d - gap, -.25 * dice(x, y + k, 4), .9)


def pot(m, x, y, h, z=34):
    """A lobster pot, h half its width: slats round a net."""
    B.box(m.net, x - h + 2, y - h + 2, 1, x + h - 2, y + h - 2, z - 3, 1.)
    for k in range(6):
        a = -h + (2 * h - 3) * k / 5
        B.box(m.slat[0], x - h, y + a, z - 2.6, x + h, y + a + 3.4, z, .5)
    for k in range(4):
        for f in (-1, 1):
            B.box(m.slat[0], x - h, y + f * h, 2 + 8 * k, x + h, y + f * (h - 1.8), 6 + 8 * k, .4)
            B.box(m.slat[1], x + f * h, y - h, 2 + 8 * k, x + f * (h - 1.8), y + h, 6 + 8 * k, .4)
    for u in (-1, 1):
        for v in (-1, 1):
            B.box(m.slat[1], x + u * (h + .5), y + v * (h + .5), 0, x + u * (h - 3.4), y + v * (h - 3.4), z + .5, .5)


def float_at(m, x, y, z, u, v, k):
    blob(m.float_[k], on_top(x, y, z), (u, v, 3), (4.6, 4.6, 4.2), 0, 16, 9, -.8)


def floats(m, x, y, z=34):
    for k in range(2):
        float_at(m, x, y, z, (dice(x, y + k, 51) - .5) * 22, (dice(x, y + k, 52) - .5) * 22, int(dice(x, y + k, 53) * 3))


def coil(m, x, y, z=34):
    """The pot's line, coiled on it."""
    pts = [(math.cos(a) * (9 + 2 * math.sin(3 * a)), math.sin(a) * (8 + 2 * math.cos(2 * a))) for a in (.2 * k for k in range(58))]
    string(m.rope, [W(x + a + 3 * math.sin(k * .14), y + b, z + .9 + .025 * k) for k, (a, b) in enumerate(pts)], [.85] * 58, 6)


def lighthouse(m, x, y, z, g=.6):
    """On its rock, `g` its size; gives back where a height, how far out and which way is on it."""
    put = lambda h, r=0, a=0: W(x + r * g * math.cos(a), y + r * g * math.sin(a), z + h * g)
    turned = lambda mat, h, pts, n=32: B.lathe(mat, put(h), UP, [(max(.01, r * g), v * g) for r, v in pts], n)
    turned(m.rock[0], 0, [(120, -60), (100, 14), (72, 40), (42, 52), (.01, 52)], 11)
    for k in range(4):
        turned((m.white, m.red)[k % 2], 50, [(34 - 3.5 * k, 40 * k), (30.5 - 3.5 * k, 40 * k + 40)])
    turned(m.iron, 210, [(20, 0), (28, 3), (28, 6), (14, 6)])
    for k in range(16):
        a = 2 * math.pi * k / 16
        B.tube(m.iron, [put(216, 27, a), put(226, 27, a)], .5, 5)
    ring_of(m.iron, put(226), UP, 27 * g, .6, 32, 6)
    turned(m.beam, 216, [(12, 0), (12, 22)], 20)
    turned(m.red, 238, [(17, 0), (16, 3), (8, 15), (2, 19), (.01, 26)], 24)
    return put


# --- the sea --------------------------------------------------------------------------------------------------------------------------------

def thrown(m, p, k, rng, lean=(0, 0), n=30, t0=0., t1=1.):
    """A wave thrown up against the wall: sheets of water falling apart into drops. p: its foot (Blender), k: its size; t0, t1: how much of its way each has
    gone, at its tail and its head (0, 1: at its highest, standing on the wall; both past that: falling)."""
    for i in range(n):
        a, r = rng.uniform(0, 6.28), rng.uniform(.05, 1.) ** .6
        out = Vector((math.cos(a) * 34 + lean[0] * rng.uniform(.3, 1.2), math.sin(a) * 10 + lean[1] * rng.uniform(.3, 1.2), 0)) * r
        high, pts = 66 * (1.15 - .65 * r) * rng.uniform(.6, 1.15), []
        for j in range(8):
            t = t0 + (t1 - t0) * j / 7
            pts.append(p + (out * t * 1.1 + UP * high * (1.9 * t - 1.05 * t * t) + Vector(rng.normal(0, 1.4, 3)) * t) * k * U)
        w = rng.uniform(1.6, 5.2) * k
        string(m.spray, pts, [w * (1.2 - 1.12 * (j / 7) ** 1.4) for j in range(8)], 8)
        for _ in range(16):
            q = pts[int(rng.integers(3, 8))] + Vector(rng.normal(0, 7.5, 3)) * k * U
            s = rng.uniform(.25, 1.) ** 2 * 1.6 * k
            B.lathe(m.drops, q, UP, [(.01, -s), (s * .8, -s * .5), (s, 0), (s * .7, s * .7), (.01, s * 1.5)], 6)
