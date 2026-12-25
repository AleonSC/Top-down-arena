"""The arena mockup's looks for the Lich: ossuary (walls of stacked bones, skulls, the shrouded dead), graveyard (mossy stone, headstones and iron by
moonlight) and library (the books he learned to outlive death from). Green is only ever light, his soul fire: his zombies are green, and stood on
green walls they were lost. All of them pieces a rule can lay: panels 72 along a wall, tops 36 a side, slabs of 72 on the floor. Kept off the floors:
graves, hands and bones (his attacks come out of them) and anything green (acid) or red (his shots); no soul jars on a wall (a Phylactery is one)."""
from stage import *
from types import SimpleNamespace
from bones import (SOUL, Model, flame, knuckles, long_bone, lying, mossy, old_bone, rib, shrouded, skulls, soul_fire, standing, turned, vertebra)
from chapel import cloth, cut, lancet_line, ledger, pierced, ringed, timber
from looks import LAMPS, SEAMS, cell, key, lamped, tops
from reaper_looks import SHORT, lit, pads
from wax import around, on_face, on_top, string


# --- shared --------------------------------------------------------------------------------------------------------------------------------

RUNES = ([(0, 1.6), (1.2, 0), (0, -1.6), (-1.2, 0), (0, 1.6)], [(-1.1, 1.4), (1.1, 1.4), (-1.1, -1.4), (1.1, -1.4)], [(0, -1.7), (0, 1.7), (1.2, .5), (0, -.2), (-1.2, .5)])  # (the ones on his stole)


def pick(models, *k):
    return models[int(dice(*k) * len(models)) % len(models)]


def framed(M):
    return lambda u, v, h: M @ (Vector((u, v, h)) * U)


def strokes(mat, put, line, w, h0, h1):
    for (a, b), (c, d) in zip(line, line[1:]):
        l = math.hypot(c - a, d - b)
        u, v = (c - a) / l * w, (d - b) / l * w
        cut(mat, put, [(a - u + v, b - v - u), (c + u + v, d + v - u), (c + u - v, d + v + u), (a - u - v, b - v + u)], h0, h1)


def rune(mat, put, k, r, h0, h1, u=0., v=0., turn=0.):
    c, s = math.cos(turn), math.sin(turn)
    strokes(mat, put, [(u + r * (x * c - y * s), v + r * (x * s + y * c)) for x, y in RUNES[k % 3]], r * .14, h0, h1)


def seal(ink, hollow, mid):
    """His seal in the middle of the floor: a skull in a ring of runes, worn flat."""
    for r0, r1 in ((104, 107), (97, 98.2), (62, 63.4)):
        ringed(ink, mid, r0, r1, .09, 96)
    for k in range(12):
        a = 2 * math.pi * k / 12
        rune(ink, mid, k, 7.6, 0, .09, 80 * math.sin(a), 80 * math.cos(a), -a)
        cut(ink, mid, [(r * math.sin(a + o), r * math.cos(a + o)) for r, o in ((92, .262), (80, .29), (68, .262), (80, .234))], 0, .09)
    skull = [(25 * math.cos(math.radians(a)), 10 + 25 * math.sin(math.radians(a))) for a in range(-28, 209, 9)]
    skull += [(-20, -9), (-13, -14), (-12, -29), (12, -29), (13, -14), (20, -9)]
    cut(ink, mid, skull, 0, .09)
    for f in (1, -1):
        cut(hollow, mid, [(f * 9.6 + 6.6 * math.cos(a), 6 + 6.2 * math.sin(a)) for a in (2 * math.pi * k / 18 for k in range(18))], .05, .12)
    cut(hollow, mid, [(-3, -9), (3, -9), (0, -2)], .05, .12)
    for u in (-6, 0, 6):
        cut(hollow, mid, [(u - .6, -30), (u + .6, -30), (u + .6, -17), (u - .6, -17)], .05, .12)


def bowl(iron, fire, e, s, d=8., z=37.):
    """A bowl of his soul fire on an iron arm, and its light."""
    B.on(iron, e, s - 2.4, s + 2.4, -1, 1.2, z - 9, z + 5, .5)
    B.tube(iron, [e.at(s, .6, z - 6), e.at(s, d * .6, z - 7), e.at(s, d, z - 3.4)], .85, 7)
    B.lathe(iron, e.at(s, d, z), (0, 0, 1), [(.01, -3.6), (2.4, -3.2), (4.7, -.6), (5.3, 1.), (4.6, 1.1), (3.6, -.4), (.01, -.6)], 14)
    fire.put(e.frame(s, d, z - .6), 1.15)
    p = e.at(s, 15, 52)
    spot(p, p + e.n.to_3d() * .9 + Vector((0, 0, -1.4)), SOUL, 135, 150, .2, 1.)
    lit(e.at(s, d + 2, z + 8), SOUL, 15)


def rimmed():
    """The arena's rim: (a point on it, the way along, the way across, how far along, the run's length)."""
    for p, q, d, n, rim in tops():
        if rim:
            yield p, q, d, n, (q - p).length


# --- ossuary: walls of the dead -------------------------------------------------------------------------------------------------------------

def ossuary():
    stones = [concrete('Crypt stone %d' % k, c, stain=.5, rough=.82) for k, c in enumerate(((.250, .245, .268), (.285, .278, .298), (.220, .216, .242)))]
    pale, dark = concrete('Crypt moulding', (.375, .360, .365), stain=.5, rough=.75), concrete('Crypt plinth', (.150, .146, .168), stain=.4, rough=.75)
    lid = [concrete('Crypt top %d' % k, c, stain=.5, rough=.88) for k, c in enumerate(((.178, .172, .195), (.205, .198, .220)))]
    m = SimpleNamespace(ledgers=[concrete('Flagstone %d' % k, c, .08, .45, .66) for k, c in enumerate(((.150, .147, .165), (.174, .170, .186), (.130, .128, .146)))], joint=Mat('Joint', (.045, .042, .050), .9).m)
    worn, inlay = stencil('Worn carving', (.255, .245, .260), .8), stencil('Bone inlay', (.285, .270, .250), .7)
    earth, iron, red = Mat('Behind the bones', (.050, .038, .030), .95, spec=.1).m, painted('Black iron', (.080, .078, .088), .42, .7, .08, (.27, .23, .22)), glow('Red', RED, 14.)
    old, brow = old_bone('Bone', (.60, .50, .365), .6), old_bone('Skull bone', (.70, .61, .475), .45)
    linen, cord = old_bone('Linen', (.66, .62, .52), .45, .95), old_bone('Cord', (.21, .14, .10), .4, .9)
    heads, ends, long, spine, dead, fire = skulls(brow), knuckles(old), long_bone(old), vertebra(old), shrouded(linen, cord, 56.), flame(soul_fire())
    eyes = glow('Soul eye', SOUL, 26.)

    def head(M, size=1., k=1, alight=False):
        heads[k].put(M, size)
        if alight:
            for f in (-1, 1):
                B.lathe(eyes, M @ (Vector((1.72 * f, -.3, 2.3)) * U * size), M.to_3x3() @ Vector((0, 0, 1)), [(.95 * size, -.5 * size), (.8 * size, .25 * size), (.01, .5 * size)], 10)

    def stack(e, s0, s1, z0, z1):
        """The ends of long bones, packed."""
        rows = max(1, round((z1 - z0) / 4.3))
        n = max(1, round((s1 - s0) / 5.5))
        for j in range(rows):
            for i in range(n + j % 2):
                s = s0 + (s1 - s0) * min(max((i + .5 - .5 * (j % 2)) / n, .22 / n), 1 - .22 / n)
                a, z = e.world(s)[0] * 7 + e.world(s)[1] * 3, z0 + (z1 - z0) * (j + .5) / rows
                ends[dice(a, z * 5, 41) < .36].put(e.frame(s, -1.9 + 1.7 * dice(a, z * 5, 42), z) @ turned(z=-24 + 48 * dice(a, z * 5, 43) + 180 * (dice(a, z * 5, 44) < .5)), 1.08 + .2 * dice(a, z * 5, 45))

    def rail(e, s0, s1, z):
        """Thigh bones laid end to end."""
        n = max(1, round((s1 - s0) / 31))
        for k in range(n):
            s = s0 + (s1 - s0) * (k + .5) / n
            long.put(e.frame(s, .5, z) @ turned(z=180 * (dice(s * 3, z, e.world(s)[0]) < .5), x=40 * dice(s, z, 3)), ((s1 - s0) / n / 31, 1., 1.))

    def row(e, s0, s1, z, seed, some=.13, shift=0.):
        n = max(1, round((s1 - s0 - shift * 10.4) / 10.4))
        for k in range(n):
            s = s0 + (s1 - s0) * (k + .5) / n
            x, y = e.world(s)
            r = dice(x * 3, y * 3, seed)
            head(e.frame(s, -1.4 + .7 * dice(x, y, seed + 1), z - .8) @ turned(y=-13 + 26 * dice(x * 3, y, seed + 2), z=-7 + 14 * dice(x, y * 3, seed + 3)), .98 + .08 * r, 1 if r < .72 else 2 if r < .86 else 0, e.faces_you and dice(x * 5, y * 5, seed + 4) < some)

    for pts, hole in LOOPS:
        B.sweep(earth, pts, [(-4.6, -10), (-4.6, 64)])
        B.sweep(dark, pts, [(3., -10), (3., 4.4), (2.2, 5.6), (2.2, 7.), (.8, 8.4), (-4.6, 8.4)])
        B.sweep(pale, pts, [(-4.6, 58.6), (.6, 58.6), (1.2, 59.6), (1.6, 61.4), (3., 63.), (3.4, 64.4), (3.4, 69.6), (2.6, 71.2), (1.2, 72.)])
        B.sweep(lid[0], pts, [(1.2, 72.), (.4, 71.4), (-3.4, 71.4)])
    B.fill(dark, LOOPS, -3.4, 70.6)
    for e in SHORT:
        stack(e, 0, e.len, 8.6, 58.4)
    for e in SEAMS:
        for a, b in pads(e):
            stack(e, a, b, 8.6, 58.4)
        for s, l in e.modules(72.):
            x, y = e.world(s + l / 2)
            r, mid = dice(x, y, 3), s + l / 2
            free = l > 60 and not lamped(e, s, l)
            if free and r < .20:  # skull and crossed bones, set in the stack
                stack(e, s + 3, s + l - 3, 8.6, 58.4)
                for f in (1, -1):
                    long.put(e.frame(mid, 1.6 + .9 * (f > 0), 32) @ turned(z=34 * f), 1.48)
                head(e.frame(mid, 3.2, 36), 1.95, 0, True)
                lit(e.at(mid, 12, 34), SOUL, 7)
            elif free and r < .38:  # a shrine: skulls heaped in an arch round his fire
                pierced(pick(stones, x, y, 5), e, s, s + l, 8.2, 59, [(mid, 38, 15, 26)])
                put, line = on_face(e, mid), lancet_line(38, 15, 26)
                B.tube(pale, [put(u, v, .6) for u, v in line[1:] + line[:1]], 1.5, 8)
                B.on(pale, e, mid - 22, mid + 22, -4.4, 5.6, 12.4, 15.4, .7)
                for n, z, w in ((4, 20.4, 8.8), (3, 29.4, 8.8), (2, 38.2, 8.6), (1, 46.6, 0)):
                    for k in range(n):
                        head(e.frame(mid + (k - (n - 1) / 2) * w, -1.8 + .5 * dice(k, n, x), z) @ turned(y=-12 + 24 * dice(k, x, n)), .92, 1, dice(k + x, n, 9) < .4)
                for f in (-1, 1):
                    B.lathe(iron, e.at(mid + f * 14, 3.4, 15.4), (0, 0, 1), [(2.6, 0), (3., 1.2), (2.4, 1.4), (.01, 1.)], 12)
                    fire.put(e.frame(mid + f * 14, 3.4, 16), .62)
                lit(e.at(mid, 9, 26), SOUL, 20)
            elif free and r < .60:  # two of the dead on their shelves
                for z0, z1 in ((8.2, 12.2), (32.4, 36.2), (56.2, 59)):
                    B.on(pale, e, s + 3.4, s + l - 3.4, -4.6, 2.8, z0, z1, .7)
                for u in (s + .2, s + l - 6.2):
                    B.on(pick(stones, x, u, 6), e, u, u + 6, -4.6, 1., 8.2, 59, .6)
                for z in (12.2, 36.2):
                    t = dice(x, z, 8) < .5
                    dead.put(e.frame(mid + (1 if t else -1), -.6, z + 4.4) @ turned(y=180 * t), (1.02, 1., .70))
            else:  # bones, a row of skulls, bones
                rows = ((8.6, 24.4), (39.6, 58.4)) if r < .86 else ((8.6, 12.6), (52.8, 58.4))
                for z0, z1 in rows:
                    stack(e, s + .4, s + l - .4, z0, z1)
                if r < .86:
                    rail(e, s, s + l, 25.4)
                    row(e, s, s + l, 32.4, 51)
                    rail(e, s, s + l, 39.4)
                else:
                    for q, z in enumerate((18.4, 29.4, 40.4, 50)):
                        row(e, s + 5 * (q % 2), s + l - 5 * (q % 2 == 0), z, 61 + q, .2)
        for s in sorted({round(v, 1) for s, l in e.modules(72.) for v in (s, s + l) if 3 < v < e.len - 3}):  # on the joints: a pilaster, a skull on it
            B.on(dark, e, s - 4.6, s + 4.6, -2, 3.8, 0, 9.6, .7)
            B.on(stones[1], e, s - 3.3, s + 3.3, -3, 2.4, 9.6, 46, .8)
            B.on(pale, e, s - 4.4, s + 4.4, -3, 3.6, 44.6, 47.4, .7)
            if not any(q is e and abs(t - s) < 4 for q, t in LAMPS):
                head(e.frame(s, 1.4, 52.4), .88, 1, e.faces_you and dice(e.world(s)[0], e.world(s)[1], 71) < .35)
    for e, s in LAMPS:
        bowl(iron, fire, e, s)

    # the tops: slabs, and bones nobody found room for; the rim: a backbone the length of it, its ribs in the air
    for i, j in WALLCELLS:
        x0, y0, x1, y1 = cell(i, j)
        x, y, r = (x0 + x1) / 2, (y0 + y1) / 2, dice(x0, y0, 23)
        B.box(lid[int(dice(x0, y0, 21) * 2)], x0 + .3, y0 + .3, 69, x1 - .3, y1 - .3, 71.9 + .3 * dice(x0, y0, 22), .5)
        if y < 0 or y > 900 or x < -90 or x > 1690:
            continue
        if r < .20:
            for k in range(3 + int(r * 20)):
                long.put(lying(x - 7 + 14 * dice(i, j, k), y - 7 + 14 * dice(j, i, k), 73.4 + .9 * k, 360 * dice(i, k, j)) @ turned(x=30 * k), .62 + .2 * dice(k, i, j))
            head(standing(x, y + 3, 79 + r * 6, -50 + 100 * dice(i, j, 31)) @ turned(x=-24), 1.05, 1, r < .05)
        elif r > .95:
            B.lathe(iron, at(x, y, 72), (0, 0, 1), [(6, 0), (3, 1.6), (2.2, 4), (5.4, 7), (5.8, 8.4), (4.8, 8.2), (.01, 7)], 14)
            fire.put(standing(x, y, 79.4), 1.1)
            lit(at(x, y, 92), SOUL, 14)
    for p, q, d, n, far in rimmed():
        along = Vector((d.x, -d.y, 0))
        side = Vector((n.x, -n.y, 0))
        for k in range(int(far / 12.6) + 1):
            c = p + d * k * 12.6
            z = 79 + 1.2 * math.sin(k * .31)
            spine.put(Matrix.Translation(at(c.x, c.y, z)) @ Matrix((Vector((0, 0, 1)).cross(along), Vector((0, 0, 1)), along)).transposed().to_4x4(), 1.04)
            if k % 2:  # its ribs, swept back along the wall so they show as curves from any side
                for f in (1, -1):
                    if dice(k, f + 2, far) > .10:
                        rib(old, at(c.x, c.y, z + 1) + side * f * 5 * U, side * f * .55 + along * .84, Vector((0, 0, 1)), 17, 23 + 4 * math.sin(k * .23), 2.0)

    # the floor: worn flags, a rune cut in one here and there, his seal in the middle
    B.box(m.joint, -120, -20, -4, 1720, 920, -.5)
    for x, y in TILES + [(782, y) for y in range(18, 882, 72)]:
        w = 36 if x == 782 else 72
        near = math.hypot(x + w / 2 - 800, y + 36 - 450) < 130
        if ledger(m, worn, x, y, w, dice(x, y), near) == 1 and w == 72 and dice(x, y, 5) < .26 and not near:
            rune(worn, on_top(x + 36, y + 36, 0), int(dice(x, y, 6) * 3), 9, 0, .07)
    seal(inlay, m.ledgers[2], on_top(800, 450, 0))

    # the crates: bone boxes, a skull behind each side, skull and crossed bones on the lid
    for c in D['props']:
        x, y, h = *c['pos'], c['hw'] - .8
        B.box(earth, x - h + 3.6, y - h + 3.6, .5, x + h - 3.6, y + h - 3.6, 27)
        B.box(dark, x - h, y - h, 0, x + h, y + h, 4.6, .8)
        for u in (-1, 1):
            for v in (-1, 1):
                B.box(stones[0], x + u * h, y + v * h, 4.4, x + u * (h - 6), y + v * (h - 6), 26.4, .6)
        B.box(pale, x - h - .4, y - h - .4, 25.6, x + h + .4, y + h + .4, 30.6, 1.3)
        for e in around(x, y, h)[1]:
            head(e.frame(h, -2.2, 14.6), .98, 1)
            for u in (-1, 1):
                for q in range(4):
                    pick(ends, x + u, y + q, 3).put(e.frame(h + u * 9.6, -2.2, 7.4 + q * 5.2) @ turned(z=30 * dice(x, q, u)), 1.15)
        for f in (1, -1):
            long.put(lying(x, y + 2, 31.4 + .6 * f, 38 * f), 1.06)
        head(lying(x, y, 32.4) @ turned(x=16), 1.35, 1)
    turret_mounts(iron, pale, red)
    beyond((.020, .020, .026), SOUL, bright=.0)
    world((.44, .43, .66), .60)
    key((1., .885, .74), 3.5, 2.5)
    return .45


# --- graveyard: mossy stone and iron by moonlight ---------------------------------------------------------------------------------------------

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


def graveyard():
    walls = [mossy('Wall stone %d' % k, c, much=.42) for k, c in enumerate(((.262, .272, .290), (.300, .308, .322), (.226, .238, .260)))]
    cope, dark, slab_ = mossy('Coping', (.335, .342, .350), much=.72), concrete('Mortar', (.100, .102, .112)), mossy('Tomb lid', (.315, .322, .332), much=.18)
    graves = [mossy('Headstone %d' % k, c, much=.34, stain=.6) for k, c in enumerate(((.46, .455, .45), (.36, .375, .40), (.42, .40, .375)))]
    cut_, turf = Mat('Lettering', (.125, .130, .140), .9).m, mossy('Turf', (.120, .098, .070), (.105, .135, .060), .95, .6, .95)
    paving = [mossy('Paving %d' % k, c, (.085, .110, .055), .10, .55, .74) for k, c in enumerate(((.176, .180, .192), (.202, .205, .215), (.154, .160, .174)))]
    iron, red, fire = painted('Railing', (.070, .074, .084), .45, .7, .14, (.30, .18, .12)), glow('Red', RED, 14.), flame(soul_fire())
    behind, glass_ = mist('Light in the tomb'), clear('Lantern pane', (.86, 1., .92), .08, .92)
    bark, rng = timber('Dead bark', (.330, .300, .290), 'z', .55, .92), np.random.default_rng(4)

    def tint(name, a, b, rough=.8):
        m = Mat(name, a, rough, 0., spec=.2)
        m.link(mix(m, m.n('ShaderNodeObjectInfo').outputs['Random'], a, b), 'Base Color')
        return m.m
    grass, ivy, fallen = tint('Grass', (.120, .165, .065), (.235, .225, .105)), tint('Ivy', (.070, .130, .062), (.140, .195, .085), .5), tint('Fallen leaf', (.30, .175, .085), (.185, .115, .075))
    tufts = []
    for q in range(4):  # a tuft of grass, x right, y away, z up
        vs, fs = [], []
        for k in range(15):
            a, r, high = rng.uniform(0, 6.28), rng.uniform(0, 1.8), rng.uniform(2.6, 6.2)
            c, o = np.array((r * math.cos(a), r * math.sin(a), 0)), np.array((math.cos(a), math.sin(a), 0)) * rng.uniform(.4, 2.6)
            w, i = np.array((-math.sin(a), math.cos(a), 0)) * .34, len(vs)
            vs += [c - w, c + w, c + o * .35 + w * .8 + (0, 0, high * .6), c + o * .35 - w * .8 + (0, 0, high * .6), c + o + (0, 0, high)]
            fs += [(i, i + 1, i + 2, i + 3), (i + 3, i + 2, i + 4)]
        tufts.append(Model('Tuft %d' % q, (grass, np.array(vs), fs, None)))
    leaf = np.array([(0, 0, 0), (.9, .35, .12), (.62, 1.05, .10), (0, 1.75, 0), (-.62, 1.05, .10), (-.9, .35, .12), (0, .85, .24)], float)
    fan = [(6, 0, 1), (6, 1, 2), (6, 2, 3), (6, 3, 4), (6, 4, 5), (6, 5, 0)]
    creeper, litter = Model('Ivy leaf', (ivy, leaf, fan, None)), Model('Fallen leaf', (fallen, leaf * (.8, 1, 1.6), fan, None))

    def grow(x, y, z, size=1.):
        tufts[int(rng.integers(4))].put(lying(x, y, z, rng.uniform(0, 360)), size * rng.uniform(.75, 1.25))

    def climb(e, s, z, up, length):
        """A strand of ivy along a face, up from the ground or down from the top."""
        way = 90. * up + rng.uniform(-20, 20)
        path = []
        for k in range(int(length / 2.2)):
            path.append(e.at(s, .9, z))
            for q in range(3):
                creeper.put(e.frame(s + rng.normal(0, 1.6), 1.2 + rng.uniform(0, 1.3), z + rng.normal(0, 1.6)) @ turned(z=rng.uniform(100, 260), x=rng.uniform(-35, 10), y=rng.uniform(-25, 25)), rng.uniform(1.7, 3.1))
            way += rng.normal(0, 15) + (90 * up - way) * .12
            s, z = s + 2.2 * math.cos(math.radians(way)), z + 2.2 * math.sin(math.radians(way))
            if not (2 < s < e.len - 2 and 3 < z < 71):
                break
        if len(path) > 2:
            string(bark, path, [.55] * len(path), 5)

    def stone(e, s, d, w, h, k, lean, tilt):
        """A headstone let into the ground, leaning back against the wall."""
        x, y = e.world(s)
        put, line = framed(e.frame(s, d, -1) @ turned(z=tilt, x=lean)), headstone(k, w, h)
        body = pick(graves, x, y, 11)
        cut(body, put, line, -1.6, 1.4)
        if k < 3:
            my = sum(v for _, v in line) / len(line)
            cut(body, put, [(u * .86, my + (v - my) * .90) for u, v in line], 1.4, 2.0)
            strokes(cut_, put, [(0, h * .56), (0, h * .86)], .5, 1.9, 2.08)
            strokes(cut_, put, [(-w * .30, h * .76), (w * .30, h * .76)], .5, 1.9, 2.08)
            for q in range(3):
                l = w * (.62 - .12 * q - .1 * dice(x, q, 3))
                strokes(cut_, put, [(-l, h * (.45 - .10 * q)), (l, h * (.45 - .10 * q))], .36, 1.9, 2.08)
        else:
            ringed(body, lambda u, v, q: put(u, v + h * .56 + w * .30, q), w * .42, w * .64, 1.2, 28)

    for pts, hole in LOOPS:
        B.sweep(dark, pts, [(-3, -10), (-3, 66)])
        B.sweep(walls[2], pts, [(2.6, -10), (2.6, 5.), (1.6, 6.4), (-3, 6.8)])
        B.sweep(cope, pts, [(-3, 60.), (1.4, 60.), (3.6, 61.2), (3.8, 65.2), (.6, 70.6), (-4, 72.2)])
    B.fill(turf, LOOPS, -4, 72.2)
    for e in EDGES:  # rough courses
        z = 6.6
        for k in range(5):
            high = (10.6, 12.4, 9.6, 11.4, 9.6)[k]
            s = 0.
            while s < e.len - .5:
                x, y = e.world(s)
                w = min(11 + 13 * dice(x + k * 9, y, 13 + k), e.len - s)
                if e.len - s - w < 7:
                    w = e.len - s
                B.on(walls[int(dice(x, y + k * 5, 14) * 3)], e, s + .4, s + w - .4, -3, -.7 + 1.5 * dice(x, y, 15 + k), z + .35, min(z + high, 60) - .35, 1.1)
                s += w
            z += high
    for e in SEAMS:
        for s, l in e.modules(72.):
            x, y = e.world(s + l / 2)
            r, mid = dice(x, y, 3), s + l / 2
            free = l > 60 and not lamped(e, s, l)
            if free and r < .20:  # a tomb's front: his light behind its bars
                B.on(cope, e, mid - 31, mid + 31, -1, 6.4, 0, 3.4, .8)
                line, put = lancet_line(27, 3.4, 26), on_face(e, mid)
                cut(behind, put, line, .8, 1.3)
                B.tube(graves[0], [put(u, v, 1.8) for u, v in line[1:] + line[:1]], 1.7, 8)
                for k in range(-3, 4):
                    top = 26 + math.sqrt(max(0, 27 ** 2 - (13.5 + abs(k) * 3.9) ** 2)) - 1
                    B.tube(iron, [put(k * 3.9, 3.4, 2.4), put(k * 3.9, top, 2.4)], .62, 6)
                for z in (13, 26):
                    B.on(iron, e, mid - 13, mid + 13, 1.8, 3.2, z - .8, z + .8, .3)
                B.on(iron, e, mid - 2.4, mid + 2.4, 2.6, 4.2, 15, 21, .5)
                for u in (-23, 23):
                    B.on(graves[0], e, mid + u - 4.6, mid + u + 4.6, 0, 6., 3.4, 7, .6)
                    B.lathe(graves[0], e.at(mid + u, 2.4, 0), (0, 0, 1), [(3.4, 7), (3., 8.4), (2.7, 40), (3.4, 41.6), (4.4, 44)], 16)
                    B.on(graves[0], e, mid + u - 4.6, mid + u + 4.6, 0, 6., 43.6, 46, .5)
                B.on(graves[1], e, mid - 30, mid + 30, 0, 5.8, 46, 50.4, .7)
                cut(graves[1], put, [(-31, 50.4), (31, 50.4), (0, 65)], -1, 5.2)
                cut(graves[0], put, [(-24, 52.4), (24, 52.4), (0, 63)], 5.2, 5.7)
                rune(cut_, put, int(x), 2.6, 5.7, 5.85, 0, 56.2)
                lit(e.at(mid, 9, 18), SOUL, 24)
                continue
            if free and r < .62:  # headstones put out of the way, and the grass they stand in
                n = 2 + (dice(x, y, 7) < .55)
                for k in range(n):
                    u = mid + (k - (n - 1) / 2) * (52 / n) + 5 * (dice(x, k, 8) - .5)
                    kind = int(dice(x + k * 31, y, 9) * 4) % 4
                    stone(e, u, 6.2 + 1.6 * dice(x, k, 12), 8 + 2.4 * dice(x, k, 5), 28 + 12 * dice(y + k, x, 6), kind, -7 - 3 * dice(k, x, 10), -9 + 18 * dice(x, y + k, 13))
                for k in range(16):
                    grow(*e.world(s + 6 + (l - 12) * rng.random(), rng.uniform(3, 11)), 0, 1.15)
            for k in range(1 + int(dice(x, y, 16) * 3.4)):
                if dice(x, k, 17) < .5:
                    climb(e, s + l * rng.random(), 70, -1, 20 + 44 * rng.random())
                elif r > .62 or not free:
                    climb(e, s + l * rng.random(), 5, 1, 26 + 44 * rng.random())
        for s in sorted({round(v, 1) for s, l in e.modules(72.) for v in (s, s + l) if 6 < v < e.len - 6}):  # piers on the joints
            for k, (z0, z1) in enumerate(((0, 18), (18, 31), (31, 46), (46, 60.6))):
                B.on(walls[(k + int(s)) % 3], e, s - 5.2 + .5 * (k % 2), s + 5.2 - .5 * (k % 2), -2, 3. + .4 * (k % 2), z0 + .3, z1 - .3, 1.)
    for e, s in LAMPS:  # his fire in an iron lantern
        B.tube(iron, [e.at(s, 2, 40), e.at(s, 2.6, 52), e.at(s, 7, 56), e.at(s, 11, 54), e.at(s, 11, 50.6)], .85, 7)
        p = e.at(s, 11, 33)
        B.lathe(iron, p, (0, 0, 1), [(.01, -1.4), (5.6, -1.2), (6.2, 0), (5.2, 1.2), (.01, 1.2)], 6)
        B.lathe(glass_, p, (0, 0, 1), [(4.2, 1.2), (5.2, 12.6)], 6)
        B.lathe(iron, p, (0, 0, 1), [(6.6, 12.6), (5.4, 14), (2.2, 16.4), (1.4, 17.6), (.01, 17.8)], 6)
        for k in range(6):
            c = Vector((math.cos(k * math.pi / 3), math.sin(k * math.pi / 3), 0)) * U
            B.tube(iron, [p + c * 4.6 + Vector((0, 0, U)), p + c * 5.6 + Vector((0, 0, 12.8 * U))], .46, 5)
        fire.put(e.frame(s, 11, 34), .95)
        q = e.at(s, 17, 50)
        spot(q, q + e.n.to_3d() * .9 + Vector((0, 0, -1.4)), SOUL, 185, 150, .2, 1.)

    # the tops: turf, grass, fallen leaves; the rim: railings between stone posts, dead trees behind the far wall
    for i, j in WALLCELLS:
        x0, y0, x1, y1 = cell(i, j)
        for k in range(3 + int(6 * dice(x0, y0, 21))):
            grow(rng.uniform(x0 + 2, x1 - 2), rng.uniform(y0 + 2, y1 - 2), 72, .95)
        for k in range(5):
            litter.put(lying(rng.uniform(x0, x1), rng.uniform(y0, y1), 72.5, rng.uniform(0, 360)) @ turned(x=rng.uniform(-20, 20)), rng.uniform(1.3, 2.3))
    for p, q, d, n, far in rimmed():
        lean = lambda t: .07 * math.sin(t * .021) + .04 * math.sin(t * .057)
        spot_ = lambda t, z: at(p.x + d.x * t + n.x * lean(t) * (z - 72), p.y + d.y * t + n.y * lean(t) * (z - 72), z)
        for z in (77, 93):
            B.tube(iron, [spot_(t, z) for t in np.linspace(0, far, max(2, int(far / 24)))], .8, 6)
        for k in range(int(far / 9) + 1):
            t = k * 9.
            if k % 16 == 0:
                c = p + d * t
                B.box(walls[1], c.x - 7, c.y - 7, 71, c.x + 7, c.y + 7, 95, 1.)
                B.box(cope, c.x - 8.6, c.y - 8.6, 95, c.x + 8.6, c.y + 8.6, 98.4, .9)
                if k % 32:
                    B.lathe(graves[0], at(c.x, c.y, 98.4), (0, 0, 1), [(5, 0), (4.4, 1.4), (2, 3), (1.8, 4.4), (4.6, 8.4), (5.6, 12), (5.2, 13.6), (5.9, 14.4), (3.4, 16), (1.2, 18.4), (.01, 19)], 16)
                else:
                    cut(graves[1], framed(standing(c.x, c.y, 98.4)), headstone(3, 9, 23), -1.7, 1.7)
            elif dice(k, far, 5) > .05:
                B.tube(iron, [spot_(t, 72), spot_(t, 98)], .66, 6)
                B.lathe(iron, spot_(t, 98), (0, 0, 1), [(.7, 0), (1.9, 2.4), (1.1, 5), (.01, 8.4)], 4)

    def branch(p, way, long, fat, depth):
        path, r = [p], [fat]
        for k in range(3):
            way = (way + Vector((rng.normal(0, .20), rng.normal(0, .20), rng.normal(.05, .13)))).normalized()
            path.append(path[-1] + way * long / 3 * U)
            r.append(fat * (1 - .15 * (k + 1)))
        string(bark, path, r, 8 if fat > 2 else 5)
        if depth:
            for k in range(2 + (rng.random() < .55)):
                branch(path[-1 - (k > 1)], (way + Vector((rng.normal(0, .75), rng.normal(0, .5), rng.uniform(-.15, .5)))).normalized(), long * rng.uniform(.62, .84), r[-1] * rng.uniform(.56, .8), depth - 1)
    for x, y in ((62, -14), (470, -12), (905, -14), (1290, -12), (1560, -14), (-108, 300), (1708, 520)):
        branch(at(x, y, 70), Vector((rng.normal(0, .12), rng.normal(.05, .08), 1)), rng.uniform(34, 44), rng.uniform(5.6, 7.4), 5)

    # the floor: old paving, no two flags alike, grass in its joints; a ring of setts in the middle
    B.box(turf, -120, -20, -4, 1720, 920, -.7)

    def flags(x, y, w, h, seed):
        a = dice(x, y, seed)
        if max(w, h) > 40 or max(w, h) > 26 and a < .62:
            f = .36 + .28 * dice(y, x, seed)
            if w >= h:
                flags(x, y, w * f, h, seed + 1), flags(x + w * f, y, w * (1 - f), h, seed + 2)
            else:
                flags(x, y, w, h * f, seed + 1), flags(x, y + h * f, w, h * (1 - f), seed + 2)
        elif math.hypot(x + w / 2 - 800, y + h / 2 - 450) > 104:
            B.box(paving[int(dice(x + 1, y, 3) * 3)], x + .7, y + .7, -4, x + w - .7, y + h - .7, -.25 + .3 * dice(x, y, 4), .9)
            if dice(x, y, 6) < .30:
                grow(x + rng.uniform(-1, 1), y + rng.uniform(0, h), -.4, .55)
    for x, y in TILES + [(782, y) for y in range(18, 882, 72)]:
        flags(x, y, 36 if x == 782 else 72, 72, 31)
    ringed(turf, on_top(800, 450, -.4), .01, 118, 0, 64)
    for k in range(9):
        r0, n = 9 + k * 12, max(5, round(2 * math.pi * (15 + k * 12) / 17))
        for i in range(n):
            a0, a1 = (i + .5 * (k % 2)) * 2 * math.pi / n, (i + 1 + .5 * (k % 2)) * 2 * math.pi / n
            g = .8 / (r0 + 6)
            ring = [(r, a) for r, a in ((r0 + .7, a0 + g), (r0 + 11.3, a0 + g), (r0 + 11.3, (a0 + a1) / 2), (r0 + 11.3, a1 - g), (r0 + .7, a1 - g), (r0 + .7, (a0 + a1) / 2))]
            cut(paving[0 if k == 7 else 2 if k == 4 else int(dice(i, k, 7) * 3)], on_top(800, 450, 0), [(r * math.cos(a), r * math.sin(a)) for r, a in ring], -.6, .05 + .22 * dice(i, k, 8))
    cut(paving[1], on_top(800, 450, 0), [(8.4 * math.cos(a), 8.4 * math.sin(a)) for a in (2 * math.pi * k / 20 for k in range(20))], -.6, .2)
    for e in EDGES:  # grass and leaves drifted at the walls' feet
        for k in range(int(e.len / 5)):
            if rng.random() < .55:
                grow(*e.world(rng.uniform(0, e.len), 2.6 + abs(rng.normal(0, 2.4))), -.3, .85)
            if rng.random() < .8:
                litter.put(lying(*e.world(rng.uniform(0, e.len), 4 + abs(rng.normal(0, 11))), .5, rng.uniform(0, 360)) @ turned(x=rng.uniform(-25, 25), y=rng.uniform(-25, 25)), rng.uniform(1.3, 2.4))
    for k in range(700):
        litter.put(lying(rng.uniform(-80, 1680), rng.uniform(22, 878), .4, rng.uniform(0, 360)) @ turned(x=rng.uniform(-14, 14)), rng.uniform(1.1, 1.9))

    # the crates: chest tombs, some with the lid pushed aside
    for c in D['props']:
        x, y, h = *c['pos'], c['hw'] - 1.4
        B.box(walls[2], x - h - .6, y - h - .6, 0, x + h + .6, y + h + .6, 4.4, .9)
        B.box(cut_, x - h + 2.4, y - h + 2.4, 4, x + h - 2.4, y + h - 2.4, 25)
        for e in around(x, y, h - 1.)[1]:
            w = e.len
            B.on(graves[2], e, 5, w - 5, -2.4, -1.2, 4.4, 26, .3)
            for u in (0, w - 5.4):
                B.on(graves[1], e, u, u + 5.4, -3, 0, 4.4, 26.4, .7)
            strokes(cut_, on_face(e, w / 2, 15), [(0, -6), (0, 7)], .8, -1.25, -1.1)
            strokes(cut_, on_face(e, w / 2, 15), [(-4, 2.6), (4, 2.6)], .8, -1.25, -1.1)
        turn = math.radians(-13 + 26 * dice(x, y, 5)) if dice(x, y, 4) < .34 else 0.
        co, si = math.cos(turn), math.sin(turn)
        top = lambda u, v, q, x=x, y=y, co=co, si=si: at(x + (u * co - v * si), y - (u * si + v * co), q)
        k = h - 2.4 if turn else h + .8
        B.hexa(slab_, top, (-k, -k, 26.2), (k, k, 30.6), 1.2)
        B.hexa(slab_, top, (-k + 4, -k + 4, 30.4), (k - 4, k - 4, 32.4), 1.)
        for a in ((-2.2, -12, 2.2, 13), (-8, 2.6, 8, 7)):
            B.hexa(slab_, top, (a[0], a[1], 32), (a[2], a[3], 34), .6)
        for q in range(5):
            grow(x + rng.uniform(-h, h), y + h + rng.uniform(.5, 2.5), -.2, .8)
    turret_mounts(iron, walls[1], red)
    beyond((.018, .022, .026), SOUL, bright=.0)
    world((.36, .47, .66), .70)
    key((.76, .87, 1.), 4.3, 2.4)
    return .5


# --- library: the books he outlived death with -----------------------------------------------------------------------------------------------

def leathers(name, colors, rough=.5):
    """Old bindings, each book one of these colours."""
    m = Mat(name, colors[0], rough, 0., spec=.45)
    pick_ = m.n('ShaderNodeValToRGB')
    ramp_ = pick_.color_ramp
    ramp_.interpolation = 'CONSTANT'
    while len(ramp_.elements) < len(colors):
        ramp_.elements.new(.5)
    for k, c in enumerate(colors):
        ramp_.elements[k].position = k / len(colors)
        ramp_.elements[k].color = (*lin(c), 1)
    m.link(m.n('ShaderNodeObjectInfo').outputs['Random'], pick_.inputs[0])
    wear = m.n('ShaderNodeMixRGB', blend_type='MULTIPLY')
    wear.inputs[0].default_value = 1.
    m.link(pick_.outputs[0], wear.inputs[1])
    m.link(mix(m, ramp(m, noise(m, 6., 6., .7), .35, .7, 0, 1), (1., 1., 1.), (.68, .65, .62)), wear.inputs[2])
    m.link(wear.outputs[0], 'Base Color')
    return m.m


BINDINGS = ((.47, .125, .105), (.17, .225, .42), (.42, .265, .135), (.225, .165, .140), (.56, .41, .215), (.34, .150, .37), (.135, .285, .290), (.60, .53, .41))


def library():
    oak, trim = {w: timber('Black oak ' + w, (.300, .200, .150), w, .5, .5) for w in 'xyz'}, {w: timber('Oak trim ' + w, (.400, .268, .185), w, .55, .46) for w in 'xyz'}
    void, brass, iron = Mat('Behind the shelves', (.030, .022, .022), .9).m, painted('Worn brass', (.52, .39, .19), .36, .75, .10, (.22, .17, .12)), painted('Black iron', (.080, .076, .086), .42, .7, .08, (.26, .22, .22))
    paper, hide, drape = Mat('Paper', (.60, .52, .385), .85, spec=.2).m, leathers('Bindings', BINDINGS), cloth('Violet curtain', (.235, .085, .300))
    boards = [timber('Parquet %d%s' % (k, w), c, w, .55, .46) for w in 'xy' for k, c in enumerate(((.190, .144, .126), (.222, .168, .144), (.165, .126, .113)))]
    inlay, red, fire = stencil('Brass inlay', (.285, .230, .165), .65), glow('Red', RED, 14.), flame(soul_fire())
    tallow, ink = Mat('Tallow', (.70, .64, .53), .45).m, Mat('Ink', (.10, .07, .06), .9).m
    page = Mat('Page', (.70, .62, .46), .85, spec=.15).set('Emission Color', (*lin((.62, 1., .72)), 1)).set('Emission Strength', .05).m
    flasks = [Mat('Flask %d' % k, c, .10, 0., coat=1.).set('Emission Color', (*lin(c), 1)).set('Emission Strength', .25).m for k, c in enumerate(((.52, .25, .06), (.30, .09, .38), (.12, .20, .42)))]
    heads = skulls(old_bone('Skull bone', (.70, .61, .475), .45))
    rng = np.random.default_rng(12)

    # a book, standing: x its thickness, y its height, z its depth, all 1
    arc = [(-.5 + t, -.14 * (2 * t - 1) ** 2) for t in (k / 8 for k in range(9))]
    ring = arc + [(.5, -1.), (-.5, -1.)]
    n = len(ring)
    P = np.array([(u, y, z) for y in (0., 1.) for u, z in ring])
    faces = [(k, (k + 1) % n, n + (k + 1) % n, n + k) for k in range(n)] + [tuple(range(n))[::-1], tuple(range(n, 2 * n))]
    bands, bf = [], []
    for y0, y1 in ((.10, .125), (.20, .215), (.70, .715), (.80, .90)):
        i = len(bands)
        bands += [(u * 1.01, y, z + .012) for y in (y0, y1) for u, z in arc]
        bf += [(i + k, i + k + 1, i + 9 + k + 1, i + 9 + k) for k in range(8)]
    top = np.array([(-.36, 1.004, -.93), (.36, 1.004, -.93), (.36, 1.004, -.16), (-.36, 1.004, -.16)])
    book = Model('Book', (hide, P, faces, None), (brass, np.array(bands), bf, None), (paper, top, [(0, 3, 2, 1)], None))
    way, have = lambda e: 'x' if abs(e.t.x) > .5 else 'y', set(WALLCELLS)

    def candle(p, high, fat=1.5, power=0.):
        """A tallow candle at p (Blender) burning with his fire."""
        B.lathe(tallow, p, (0, 0, 1), [(fat * 1.6, 0), (fat * 1.3, .6), (fat, 1.6), (fat * .95, high - .5), (fat * .8, high), (.01, high - .4)], 12)
        fire.put(Matrix.Translation(p + Vector((0, 0, high * U))) @ standing(800, 450, 0).to_3x3().to_4x4(), .46)
        if power:
            lit(p + Vector((0, 0, (high + 6) * U)), SOUL, power)

    def shelf(e, s0, s1, z, high, seed):
        """One shelf of books, a gap in it now and then with something else stood there."""
        x, y = e.world(s0)
        s, k = s0 + .3, 0
        while s < s1 - 1.6:
            a = dice(x * 3 + s * 7, y * 3 + z, seed)
            if a < .055 and s1 - s > 14:
                b = dice(s * 3, y + z, seed + 1)
                if b < .30:
                    heads[1].put(e.frame(s + 6, -1.2, z + 5.4) @ turned(y=-20 + 40 * a / .055), .94)
                    s += 12
                elif b < .68:  # a pile lying down
                    zz = z
                    for q in range(3 + int(b * 4)):
                        t = 1.7 + 1.5 * dice(s, q, seed)
                        if zz + t > z + high - 1:
                            break
                        book.put(e.frame(s + 6.4, -.4, zz + t / 2) @ turned(z=90, x=0) @ Matrix.Translation((0, -5.8 * U, 0)), (t, 11.6, 4))
                        zz += t
                    s += 13
                else:  # flasks
                    for q in range(2):
                        p = e.at(s + 3 + q * 5.6, -.6, z)
                        w = 2.3 + .4 * dice(s, q, 4)
                        B.lathe(pick(flasks, x + s, q, z), p, (0, 0, 1), [(.01, 0), (w, .2), (w * 1.05, 3.6), (w * .8, 5.4), (.8, 6.8), (.75, 9.), (1.1, 9.4), (.01, 9.4)], 14)
                        B.lathe(trim['z'], p, (0, 0, 1), [(.8, 9.2), (.95, 11), (.01, 11)], 8)
                    s += 11.4
                continue
            w, h = 1.9 + 2.5 * dice(x + s * 5, z, seed + 2) ** 1.4, high * (.66 + .26 * dice(x + s * 5, y + z, seed + 3))
            w = min(w, s1 - s - .2)
            lean = -9 if dice(s * 9, z, seed + 5) < .05 else 0
            book.put(e.frame(s + w / 2 - .02 * lean, .1 - 1.3 * dice(s * 5, y + z, seed + 4), z) @ turned(z=lean), (w - .12, h, 4.2))
            s += w + (h * .10 if lean else 0)

    for pts, hole in LOOPS:
        B.sweep(void, pts, [(-4.6, -10), (-4.6, 64)])
        B.sweep(oak['x'], pts, [(3., -10), (3., 6.6), (2., 7.8), (1.4, 9.), (-4.6, 9.)])
        B.sweep(oak['x'], pts, [(-4.6, 58.), (1., 58.), (1.4, 59.2), (1.4, 61), (3.2, 63.4), (3.6, 65), (3.6, 69.6), (2.6, 71.4), (1.2, 72.)])
        B.sweep(brass, pts, [(1.5, 59.7), (1.9, 60.1), (1.5, 60.5)])
        B.sweep(oak['x'], pts, [(1.2, 72.), (-3.4, 72.)])
    B.fill(oak['x'], LOOPS, -3.4, 71.4)
    levels = ((9., 15.2), (25.6, 15.2), (42.2, 15.4))
    for e in SHORT:
        B.on(oak['z'], e, .3, e.len - .3, -4.6, -.6, 9, 58, .4)
        B.on(trim['z'], e, 5, e.len - 5, -1, .3, 14, 53, .8)
    for e in SEAMS:
        w = way(e)
        for a, b in pads(e):
            B.on(oak['z'], e, a + .2, b - .2, -4.6, -.6, 9, 58, .4)
            if b - a > 12:
                B.on(trim['z'], e, a + 3, b - 3, -1, .3, 13, 54, .8)
        for s, l in e.modules(72.):
            x, y = e.world(s + l / 2)
            r, mid = dice(x, y, 3), s + l / 2
            free = l > 60 and not lamped(e, s, l)
            if free and r < .19:  # an alcove: his book open on its stand, the curtain tied back
                B.on(void, e, s + 3, s + l - 3, -4.5, -4.2, 9, 58)
                for f in (-1, 1):
                    n_ = 14
                    fold = lambda u, v, f=f: (mid + f * (31 - (u * (17 - 8.5 * math.sin(math.pi * min(1, (58 - v) / 58)) ** 1.6))), -1.2 + 1.5 * math.sin(u * 17 + v * .03), v)
                    vs = [e.at(*fold(i / n_, 58 - 48.6 * j / 10)) for j in range(11) for i in range(n_ + 1)]
                    B.put(drape, vs, [(j * (n_ + 1) + i, (j + 1) * (n_ + 1) + i, (j + 1) * (n_ + 1) + i + 1, j * (n_ + 1) + i + 1)[::1 if f < 0 else -1] for j in range(10) for i in range(n_)])
                    B.tube(brass, [e.at(mid + f * 31, 1.8, 27.4), e.at(mid + f * 24, 2.4, 26.6), e.at(mid + f * 19.6, 1.4, 28)], .8, 6)
                B.lathe(trim['z'], e.at(mid, 1.6, 9), (0, 0, 1), [(7, 0), (6.4, 1.6), (2.4, 3), (1.9, 8), (2.8, 12), (1.8, 15), (2.8, 19), (4, 20)], 14)
                put = framed(e.frame(mid, 1.8, 31) @ turned(x=-34))
                B.hexa(trim['z'], put, (-13, -8, -1.4), (13, 8.4, 0), .5)
                B.hexa(hide, put, (-12, -7.4, 0), (12, 7.8, .7), .3)
                for f in (-1, 1):
                    leaf_ = [(f * 11.2 * t, .9 + 2.4 * math.sin(math.pi * min(1, t * 1.15) ** .7) * (1 - .55 * t)) for t in (k / 8 for k in range(9))]
                    vs = [put(u, v, h) for v in (-6.6, 7.) for u, h in leaf_]
                    B.put(page, vs, [(k, k + 1, 9 + k + 1, 9 + k)[::f] for k in range(8)])
                    for q in range(6):
                        h = 2.7
                        strokes(ink, lambda u, v, o: put(u, v, o), [(f * 2.6, 5 - q * 2), (f * (8.6 - 2 * dice(q, f + 2, x)), 5 - q * 2)], .22, h - .1, h + .06)
                lit(e.at(mid, 12, 50), SOUL, 22)
                fire.put(e.frame(mid, 3.4, 41), .8)
                B.on(oak[w], e, s + 3, s + l - 3, -4.4, .8, 54.6, 58, .5)
            elif free and r < .33:  # scrolls in a lattice
                B.on(void, e, s + 3, s + l - 3, -4.5, -4.2, 9, 58)
                inner = l - 6
                nx, step = 5, inner / 5
                for i in range(nx):
                    for j in range(4):
                        cu, cv, wd, hd = s + 3 + (i + .5) * step, 9 + (j + .5) * 12.25, step / 2, 6.1
                        for f in (-1, 1):
                            B.put(trim['z'], [e.at(cu + a * wd + o * .5, .2, cv + f * a * hd + (-f) * o * .5) for a, o in ((-1, -1), (1, -1), (1, 1), (-1, 1))][::-1 if f < 0 else 1], [(0, 1, 2, 3), (3, 2, 1, 0)])
                        for dx, dz in ((0, 3.2), (0, -3.4), (-3.4, 0), (3.6, 0)):
                            for t in ((-.9, .3), (.9, -.2)) if dice(cu + dx, cv + dz, x) < .85 else ():
                                rr = 1.05 + .35 * dice(cu + t[0], cv + dx, dz)
                                q = e.at(cu + dx + t[0], -4.2, cv + dz + t[1])
                                B.lathe(paper, q, e.n.to_3d(), [(rr, 0), (rr, 3.4 + 1.4 * dice(cu, cv + dx, dz + t[0])), (rr * .55, 3.6), (rr * .5, 2.6), (.01, 2.6)], 10)
            else:
                for k, (z, high) in enumerate(levels):
                    shelf(e, s + 3, mid - .8, z + .8, high, 81 + k)
                    shelf(e, mid + .8, s + l - 3, z + .8, high, 91 + k)
                    if k:
                        B.on(trim[w], e, s + 2, s + l - 2, -4.6, .9, z - 1.2, z + .8, .3)
                B.on(trim['z'], e, mid - .8, mid + .8, -4.6, .7, 9, 58, .3)
                if free and e.faces_you and dice(x, y, 18) < .24:  # the ladder to the top shelf
                    foot, head_ = lambda u: e.at(mid + 12 + u, 10, 0), lambda u: e.at(mid + 12 + u, 3.2, 61)
                    for u in (-6, 6):
                        B.tube(trim['z'], [foot(u), head_(u)], .95, 6)
                    for q in range(1, 8):
                        B.tube(trim['z'], [foot(-6).lerp(head_(-6), q / 8.2), foot(6).lerp(head_(6), q / 8.2)], .7, 6)
        for s in sorted({round(v, 1) for s, l in e.modules(72.) for v in (s, s + l) if 3 < v < e.len - 3}):  # on the joints: a fluted post
            B.on(oak['z'], e, s - 4., s + 4., -3, 3.6, 0, 10, .6)
            B.on(trim['z'], e, s - 3., s + 3., -4, 1.9, 10, 56, .5)
            for u in (-1.5, 0, 1.5):
                B.tube(oak['z'], [e.at(s + u, 1.9, 13), e.at(s + u, 1.9, 53)], .42, 5)
            B.on(oak['z'], e, s - 4.2, s + 4.2, -3, 3.4, 54.6, 58.4, .7)
    for e, s in LAMPS:  # three candles on a brass arm
        B.lathe(brass, e.at(s, 2, 38), e.n.to_3d(), [(4.4, 0), (4., .8), (1.8, 1.4), (.01, 1.6)], 16)
        B.tube(brass, [e.at(s, 3, 37), e.at(s, 6, 33.4), e.at(s, 9, 35), e.at(s, 9, 38)], .75, 7)
        B.tube(brass, [e.at(s - 8.6, 9, 38.6), e.at(s - 5, 9, 36.6), e.at(s, 9, 37.6), e.at(s + 5, 9, 36.6), e.at(s + 8.6, 9, 38.6)], .6, 7)
        for u in (-8.6, 0, 8.6):
            B.lathe(brass, e.at(s + u, 9, 39), (0, 0, 1), [(.6, -.8), (2.9, .6), (3., 1.1), (.01, 1.1)], 12)
            candle(e.at(s + u, 9, 40), 5.4 + (u == 0) * 2.4, 1.3)
        q = e.at(s, 15, 53)
        spot(q, q + e.n.to_3d() * .9 + Vector((0, 0, -1.4)), (.56, 1., .70), 150, 150, .2, 1.)

    # the tops: planks, books in piles, a candle left burning; the rim: a balustrade, a skull on every newel
    def tome(x, y, z, w, d, h, turn, mat, clasp=False):
        """A great book lying down."""
        M = lying(x, y, z, turn)
        put = framed(M)
        B.hexa(mat, put, (-w, -d, 0), (w, d, h * .13), .5)
        B.hexa(mat, put, (-w, -d, h * .87), (w, d, h), .5)
        B.hexa(mat, put, (-w, -d, .1), (-w + h * .16, d, h - .1), .6)
        B.hexa(paper, put, (-w + 1, -d + 1.1, h * .12), (w - 1.2, d - 1.1, h * .88), .3)
        if clasp:
            for u in (-w, w):
                for v in (-d, d):
                    su, sv = (1 if u > 0 else -1), (1 if v > 0 else -1)
                    B.hexa(brass, put, (u - su * 6, v - sv * 6, h - .4), (u + su * .4, v + sv * .4, h + .5), .4)
            for v in (-d * .45, d * .45):
                B.hexa(brass, put, (w - 5, v - 1.5, h - .5), (w + .7, v + 1.5, h + .6), .4)
                B.hexa(brass, put, (w - .3, v - 1.5, h * .1), (w + .8, v + 1.5, h), .3)
        return put
    dyed = [Mat('Tome %d' % k, c, .5, spec=.45).m for k, c in enumerate(BINDINGS[:7])]
    for i, j in WALLCELLS:
        x0, y0, x1, y1 = cell(i, j)
        x, y, r = (x0 + x1) / 2, (y0 + y1) / 2, dice(x0, y0, 23)
        w = 'x' if (i - 1, j) in have or (i + 1, j) in have else 'y'
        for k in range(3):
            a = (x0 + .2, y0 + 12 * k + .2, x1 - .2, y0 + 12 * k + 11.8) if w == 'x' else (x0 + 12 * k + .2, y0 + .2, x0 + 12 * k + 11.8, y1 - .2)
            B.box(oak[w], a[0], a[1], 70, a[2], a[3], 72.1 + .3 * dice(x0 + k, y0, 22), .4)
        if y < 0 or y > 900 or x < -90 or x > 1690:
            continue
        if r < .24:
            z = 72.3
            for k in range(2 + int(r * 14)):
                h = 2.6 + 2.2 * dice(i, j, k)
                tome(x - 2 + 4 * dice(i, k, j), y - 2 + 4 * dice(j, k, i), z, 9.5 - k + 2 * dice(k, i, j), 7.5 - .5 * k, h, -35 + 70 * dice(i + k, j, 9), pick(dyed, i, j, k))
                z += h + .1
            if r < .06:
                candle(at(x, y, z), 7, 1.7, 9)
            elif r < .10:
                heads[1].put(standing(x, y + 1, z + 5, -40 + 80 * dice(i, j, 31)), 1.)
        elif r > .90:
            for k in range(5):
                a = -20 + 40 * dice(i, j, k)
                M = lying(x, y - 7 + 3.4 * k if k < 4 else y - 2, 73.6 if k < 4 else 76, a * .5)
                B.lathe(paper, M @ (Vector((-11, 0, 0)) * U), M.to_3x3() @ Vector((1, 0, 0)), [(.6, .6), (1.6, 0), (1.6, 22), (.6, 21.4)], 10)
    for p, q, d, n_, far in rimmed():
        dw = 'x' if abs(d.x) > .5 else 'y'
        for z, w in ((73.4, 4.2), (95, 4.6)):
            a, b = p - n_ * w, q + n_ * w
            B.box(trim[dw], min(a.x, b.x), min(a.y, b.y), z - 1.6, max(a.x, b.x), max(a.y, b.y), z + 1.6, .8)
        for k in range(int(far / 9) + 1):
            c = p + d * k * 9
            if k % 16 == 0:
                B.box(oak['z'], c.x - 7, c.y - 7, 71, c.x + 7, c.y + 7, 99, .9)
                B.box(trim['z'], c.x - 8.4, c.y - 8.4, 98.6, c.x + 8.4, c.y + 8.4, 101.6, .8)
                to = Vector((800 - c.x, 700 - c.y))
                heads[0].put(standing(c.x, c.y, 113, math.degrees(math.atan2(to.x, max(60., to.y)))), 1.5)
            else:
                B.lathe(trim['z'], at(c.x, c.y, 75), (0, 0, 1), [(2.2, 0), (2.2, 2), (1.2, 3), (2.5, 7), (2.3, 9), (1., 14), (1.6, 15.4), (2.1, 17), (2.1, 18.6)], 10)

    # the floor: parquet in squares of boards, his seal let into the middle
    B.box(void, -120, -20, -4, 1720, 920, -.6)
    for x, y in TILES + [(782, y) for y in range(18, 882, 72)]:
        for u in range(1 if x == 782 else 2):
            for v in range(2):
                a, b, along = x + 36 * u, y + 36 * v, (u + v + (x == 782) * (y // 72)) % 2
                for k in range(4):
                    t = int(dice(a + k * 5, b, 3) * 3)
                    q = (a, b + 9 * k, a + 36, b + 9 * k + 9) if along else (a + 9 * k, b, a + 9 * k + 9, b + 36)
                    B.box(boards[t + (0 if along else 3)], q[0] + .16, q[1] + .16, -3, q[2] - .16, q[3] - .16, .06 * dice(a, b + k, 4), .22)
    seal(inlay, boards[2], on_top(800, 450, .06))
    for k in range(150):  # leaves torn out, swept to the walls
        e = SEAMS[int(rng.integers(len(SEAMS)))]
        x, y = e.world(rng.uniform(8, e.len - 8), rng.uniform(7, 20))
        put = framed(lying(x, y, .25 + .2 * rng.random(), rng.uniform(0, 360)))
        B.put(paper, [put(u, v, .5 * (u > 0) * rng.random()) for u, v in ((-3, -4), (3, -4), (3, 4), (-3, 4))], [(0, 1, 2, 3)])

    # the crates: his great books, in piles
    for c in D['props']:
        x, y, h = *c['pos'], c['hw'] - 1.
        z, k = 0., 0
        for t in (10.5, 8.5, 12.):
            a, put = dice(x, y, 40 + k), None
            turn = (-5 + 10 * a) if k else 0
            put = tome(x, y, z, h - 1.4 * k, h - 1.4 * k - 1, t, turn, pick(dyed, x, y, 45 + k), k == 2)
            for v in (-.55, .55):
                B.hexa(brass, put, (-h + 1.4 * k - .35, v * h - 1, .3), (-h + 1.4 * k + 1, v * h + 1, t - .3), .3)
            z, k = z + t + .1, k + 1
        ringed(brass, lambda u, v, q: put(u, v, 12.1), 9.2, 10.4, 0, 40)
        rune(brass, put, int(x + y), 4.2, 12., 12.5)
    turret_mounts(iron, brass, red)
    beyond((.022, .018, .024), SOUL, bright=.0)
    world((.54, .46, .62), .85)
    key((1., .86, .70), 5.2, 2.8)
    return .6

