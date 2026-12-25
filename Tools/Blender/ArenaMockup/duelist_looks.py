"""The arena mockup's looks for the Duelist: ballroom (the masked ball: midnight panelling, gilt, mirrors, masks), opera (the stage he fights on:
velvet, footlights, boxes with a masked audience) and maze (the palace garden by night: clipped hedges, roses, lanterns). All of them pieces
a rule can lay: panels 72 along a wall, tops 36 a side, slabs of 72 on the floor. Floors stay dark and plain: his shots are red, steel, gold and white."""
from stage import *
from chapel import candles, clipped, cut, pane as pane_, ringed
from hive_looks import marble
from looks import LAMPS, SEAMS, cell, key, lamped, tops
from reaper_looks import SHORT, lit, pads
from theatre import (arch, audience, board, box_wall, coil, curtain, edged, finery, footlight, grimace, grid, house, mask, oval, parapet, pelmet, pillar, planks,
                     sandbags, stage, sums, swag, tail, tape, tassel, trap, trunk, turned)
from wax import around, blob, on_face, on_top, string


def within(e, s):
    """This lamp hangs inside the arena (outside, its light only pools on the dark deck below the last wall)."""
    x, y = e.world(s, 4)
    return -118 < x < 1718 and -18 < y < 918


# --- shapes -----------------------------------------------------------------------------------------------------------------------------

def framed(mat, e, s0, s1, z0, z1, w=1.2, d=1.):
    """A square moulding on a face."""
    for a, b, c, f in ((s0, s1, z0, z0 + w), (s0, s1, z1 - w, z1), (s0, s0 + w, z0 + w, z1 - w), (s1 - w, s1, z0 + w, z1 - w)):
        B.on(mat, e, a, b, -.5, d, c, f, .35)


def line(mat, put, a, b, w, h):
    """A flat stripe from a to b."""
    d = math.hypot(b[0] - a[0], b[1] - a[1])
    x, y = -(b[1] - a[1]) / d * w / 2, (b[0] - a[0]) / d * w / 2
    B.put(mat, [put(a[0] - x, a[1] - y, h), put(b[0] - x, b[1] - y, h), put(b[0] + x, b[1] + y, h), put(a[0] + x, a[1] + y, h)], [(0, 1, 2, 3)])


def plume(mats, put, r, n, h):
    """Feathers fanned out behind a mask."""
    for k in range(n):
        a = math.radians(-58 + 116 * k / (n - 1))
        out = lambda t, bend: put(r * (math.sin(a) * t + bend * math.cos(a)), r * (.35 + math.cos(a) * t - abs(bend) * .3), h)
        long, b = 1.35 + .25 * math.cos(a), .16 * (1 if a > 0 else -1)
        string(mats[k % len(mats)], [out(.2, 0), out(long * .5, 0), out(long * .85, b * .5), out(long, b * 1.6)], [r * .05, r * .13, r * .12, r * .03], 6)


def rapier(m, put, long, h=1.5):
    """A swept-hilt rapier in the frame `put`, its point up along v."""
    k = long / 60
    p = lambda u, v, w=0.: put(u * k, v * k, h + w * k)
    cut(m.steel, lambda u, v, w: put(u * k, v * k, w), [(-1.25, -13), (1.25, -13), (.8, 26), (0, 32), (-.8, 26)], h - .3, h + .35)
    string(m.void, [p(0, -26), p(0, -14)], [1.4 * k, 1.2 * k], 7)
    blob(m.gold, put, (0, -28 * k, h), (2.3 * k, 2.3 * k, 2. * k), 0, 10, 6, -1)
    blob(m.gold, put, (0, -12.6 * k, h), (5.2 * k, 2.6 * k, 2.8 * k), 0, 12, 6, -1)
    for path, r in (([(-10, -16), (-5, -14.4), (0, -14.4), (5, -14.4), (10, -12.6)], 1.), ([(.6, -27.6), (6, -25), (7, -19), (3, -14)], .75), ([(-1, -14), (-5.4, -11), (-4.6, -7), (0, -8.6)], .7)):
        string(m.gold, [p(u, v, .4) for u, v in path], [r * k] * len(path), 6)


def crossed(m, put, long, h=1.6, shield=True):
    """Two rapiers crossed, a buckler where they meet."""
    for f in (1, -1):
        rapier(m, turned(put, 34 * f), long, h + (f > 0) * .9)
    if shield:
        k = long / 60
        blob(m.steel, put, (0, 0, h), (10.5 * k, 10.5 * k, 3.6 * k), 0, 24, 6, 0)
        ringed(m.gold, put, 8.6 * k, 10.8 * k, h + 2.3 * k, 28)
        blob(m.gold, put, (0, 0, h + 2.6 * k), (3. * k, 3. * k, 2.4 * k), 0, 14, 5, 0)


# --- materials --------------------------------------------------------------------------------------------------------------------------

def damask(name, color, motif, size=(12., 18.)):
    """Silk on a wall, woven in rows of nested ogees."""
    m = Mat(name, color, .62, 0., spec=.3)
    sep, op = m.n('ShaderNodeSeparateXYZ'), sums(m)
    m.link(m.coords(), sep.inputs[0])
    wave = lambda s, w: op('COSINE', op('MULTIPLY', s, 2 * math.pi / (w * U)))
    k = op('ABSOLUTE', op('ADD', wave(op('ADD', sep.outputs[0], sep.outputs[1]), size[0]), wave(sep.outputs[2], size[1])))
    ring = ramp(m, op('PINGPONG', k, .42), .17, .24, 0, 1)
    c = mix(m, ring, color, motif)
    m.link(mix(m, ramp(m, noise(m, .8, 4.), .35, .7, 0, .5), c, tuple(v * .6 for v in color)), 'Base Color')
    m.link(ramp(m, ring, 0, 1, .74, .42), 'Roughness')
    return m.m


def mirror(name, color):
    """Old silvered glass, a slanting gleam across it: from above a true mirror would only show the floor."""
    m = Mat(name, color, .16, .55)
    sep, op = m.n('ShaderNodeSeparateXYZ'), sums(m)
    m.link(m.coords(), sep.inputs[0])
    slant = op('ADD', op('ADD', sep.outputs[0], sep.outputs[1]), op('MULTIPLY', sep.outputs[2], .8))
    gleam = op('POWER', op('PINGPONG', op('MULTIPLY', slant, 1.25), 1.), 3.)
    m.set('Emission Color', (*lin((.62, .70, 1.)), 1))
    m.link(op('ADD', op('MULTIPLY', gleam, .34), .05), 'Emission Strength')
    m.link(mix(m, ramp(m, noise(m, 1.6, 6., .7), .55, .75, 0, .7), color, tuple(v * .45 for v in color)), 'Base Color')
    return m.m


# --- ballroom: the masked ball ----------------------------------------------------------------------------------------------------------------

def measure(mat, put, r):
    """The fencing masters' circle, laid in brass: a ring, the squares and chords in it that a duel's steps are measured by."""
    for a, b in ((r, r + 2.6), (r - 7, r - 6), (r * .44, r * .44 + 1.2)):
        ringed(mat, put, a, b, .09, 96)
    p = lambda k, q=r: (q * math.cos(math.pi * k / 4), q * math.sin(math.pi * k / 4))
    for k in range(4):
        line(mat, put, p(2 * k), p(2 * k + 2), 1., .08)
        line(mat, put, p(2 * k + 1), p(2 * k + 3), 1., .08)
        line(mat, put, p(k), p(k, r * .46), .8, .08)
        line(mat, put, p(k + 4), p(k + 4, r * .46), .8, .08)
    for k in range(48):
        a = 2 * math.pi * k / 48
        q = lambda f: (f * math.cos(a), f * math.sin(a))
        line(mat, put, q(r - 6), q(r - (.5 if k % 6 else -7)), .9 if k % 6 else 1.8, .08)


def flat_rapiers(mat, put, long):
    """Two rapiers crossed, inlaid in a floor."""
    k = long / 60
    for f in (1, -1):
        q = turned(put, 45 * f)
        for pts in ([(-1.4, -14), (1.4, -14), (.8, 28), (0, 34), (-.8, 28)], [(-9, -16.6), (9, -16.6), (9, -14.4), (-9, -14.4)], [(-1.3, -27), (1.3, -27), (1.3, -16), (-1.3, -16)], [(2.6 * math.cos(a), -29 + 2.6 * math.sin(a)) for a in (math.pi * i / 5 for i in range(10))]):
            cut(mat, q, [(u * k, v * k) for u, v in pts], -.1, .09 + .01 * (f > 0))


def versailles(m, x, y):
    """A parquet panel 72 a side: a border round boards woven on the slant."""
    put = lambda u, v, h: at(x + u, y + 72 - v, h)
    shade = lambda k, *q: m.boards[k][int(dice(x + q[0], y + q[1], 7 + q[2]) * 3)]
    for q, (pts, way) in enumerate((([(0, 0), (72, 0), (66, 6), (6, 6)], 0), ([(72, 72), (0, 72), (6, 66), (66, 66)], 0), ([(72, 0), (72, 72), (66, 66), (66, 6)], 2), ([(0, 72), (0, 0), (6, 6), (6, 66)], 2))):
        cx, cy = sum(p[0] for p in pts) / 4, sum(p[1] for p in pts) / 4
        cut(shade(way, q, 0, 0), put, [(cx + (u - cx) * .994, cy + (v - cy) * (.994 if way else .95)) if not way else (cx + (u - cx) * .95, cy + (v - cy) * .994) for u, v in pts], -2, 0)
    inner, c, r2 = [(6.3, 6.3), (65.7, 6.3), (65.7, 65.7), (6.3, 65.7)], 60 / math.sqrt(2) / 2, math.sqrt(.5)
    for i in range(-2, 2):
        for j in range(-2, 2):
            for k in range(3):
                a0, a1, b0, b1 = i * c + .2, (i + 1) * c - .2, j * c + k * c / 3 + .2, j * c + (k + 1) * c / 3 - .2
                along = (i + j) % 2 == 0
                box = [(a0, b0), (a1, b0), (a1, b1), (a0, b1)] if along else [(i * c + k * c / 3 + .2, j * c + .2), (i * c + (k + 1) * c / 3 - .2, j * c + .2), (i * c + (k + 1) * c / 3 - .2, (j + 1) * c - .2), (i * c + k * c / 3 + .2, (j + 1) * c - .2)]
                p = clipped([(36 + (a - b) * r2, 36 + (a + b) * r2) for a, b in box], inner)
                if len(p) > 2:
                    cut(shade(1 if along else 3, i * 5 + k, j * 7, k), put, p, -2, 0)


def ballroom():
    m = finery()
    m.boards = [[board('Parquet %d %d' % (d, k), c, d) for k, c in enumerate(((.200, .135, .115), (.235, .160, .132), (.170, .115, .102)))] for d in (0, 45, 90, 135)]
    panel, dado = painted('Midnight panel', (.105, .118, .235), .34, .05, 0.), painted('Midnight dado', (.075, .084, .175), .34, .05, 0.)
    silk = damask('Midnight damask', (.110, .125, .265), (.185, .205, .400))
    ivory, black = painted('Ivory paint', (.56, .53, .53), .44, 0., .04, (.36, .32, .30)), marble('Black marble', (.075, .072, .098), (.26, .25, .33), .28)
    top = marble('Top marble', (.120, .122, .185), (.25, .25, .35), .42)
    glass_ = mirror('Old mirror', (.40, .46, .66))
    crystal = Mat('Crystal', (.80, .84, 1.), .06, 0., spec=.9).set('Emission Color', (1., .80, .55, 1)).set('Emission Strength', .5).m
    kinds = ('face', 'nose', 'half')

    for pts, hole in LOOPS:
        B.sweep(silk, pts, [(0, 20), (0, 62)])
        B.sweep(black, pts, [(2.4, -10), (2.4, 5.4), (1.6, 6.8), (.8, 7.4)])
        B.sweep(m.gold, pts, [(.8, 7.4), (1.3, 7.8), (1.3, 8.5), (.6, 8.9), (.2, 8.9)])
        B.sweep(dado, pts, [(.2, 8.9), (.2, 20)])
        B.sweep(m.gold, pts, [(.2, 20), (1.7, 20.3), (2., 21.1), (1.7, 21.9), (0, 22.2)])
        B.sweep(m.gold, pts, [(0, 58), (1., 58.2), (1.3, 59), (.9, 59.8)])
        B.sweep(ivory, pts, [(.9, 59.8), (1.5, 61.8), (3., 63.8), (3.4, 64.6), (3.4, 68.6)])
        B.sweep(m.gold, pts, [(3.4, 68.6), (3.9, 69), (3.9, 70.4), (3.2, 71.4), (1.6, 72)])
        B.sweep(top, pts, [(1.6, 72), (1.2, 71.6), (-4.4, 71.6)])
    B.fill(top, LOOPS, -4.4, 71.6)
    for e in EDGES:  # the teeth under the cornice
        n = max(1, round(e.len / 6))
        for k in range(n):
            s = (k + .5) * e.len / n
            B.on(ivory, e, s - 1.5, s + 1.5, .6, 2.6, 60.2, 62.6, .3)
    for e in SEAMS:
        for s, l in e.modules(72.):
            x, y = e.world(s + l / 2)
            r, mid = dice(x, y, 3), s + l / 2
            free, put = l > 60 and not lamped(e, s, l), on_face(e, s + l / 2)
            if l > 60:
                for a, b in ((s + 7, mid - 2), (mid + 2, s + l - 7)):
                    framed(m.gold, e, a, b, 10.6, 18.4, .6, .7)
            if free and r < .36:  # a mirror in a gilt arch
                pts = arch(34, 11, 38.5)
                cut(glass_, put, pts, -.2, .8)
                edged(m.gold, put, pts, 1.5, 1.)
                edged(m.gold, put, arch(38.6, 9.4, 38.5), .7, .7)
                B.tube(m.gold, [put(-17, 38.5, 1.), put(17, 38.5, 1.)], .5, 5)
                B.on(m.gold, e, mid - 20.4, mid + 20.4, -.5, 2.6, 8.6, 11.4, .7)
                for u, k in ((0, 1.), (-4.4, .7), (4.4, .7)):  # a shell for its keystone
                    blob(m.gold, put, (u, 57.2 - abs(u) * .35, .8), (3.4 * k, 4.6 * k, 2.4 * k), -u * 7, 12, 5, 0)
            elif free and r < .62 and e.faces_you:  # a mask of the Court on crimson, in an oval frame
                q = on_face(e, mid, 40)
                cut(m.wine, q, oval(16.5, 18.4), -.2, .5)
                edged(m.gold, q, oval(16.8, 18.7), 1.6, 1.)
                for a in range(4):
                    u, v = (0, 18.9) if a == 0 else (0, -18.9) if a == 1 else (16.9, 0) if a == 2 else (-16.9, 0)
                    blob(m.gold, q, (u, v, 1.2), (3.2, 2.2, 2.) if a < 2 else (2.2, 3.2, 2.), 0, 12, 5, 0)
                kind = kinds[int(dice(x, y, 9) * 3)]
                if kind == 'half':
                    plume((m.crimson, m.violet), turned(q, 0, 0, -4), 11, 7, 1.6)
                for f in (1, -1):
                    tail(m.violet if kind == 'half' else m.crimson, m.gold, q, f * 9, 1, 5, 17, f, 1.6)
                mask(m, turned(q, 0, 0, 0 if kind != 'half' else -3), 13.4 if kind != 'half' else 14, kind, 1.4, m.porcelain)
            elif free and r < .82:  # velvet, looped up over the silk
                a, b = s + 9, s + l - 9
                B.tube(m.gold, [e.at(a - 3, 3, 57.6), e.at(b + 3, 3, 57.6)], 1.05, 8)
                q = on_face(e, 0, 0)
                for u0, u1 in ((a, mid), (mid, b)):
                    swag(m.crimson, m.gold, q, u0, u1, 57.4, 13.5)
                tail(m.crimson, m.gold, q, a + 2.4, 57.4, 7, 33, -1)
                tail(m.crimson, m.gold, q, b - 2.4, 57.4, 7, 33, 1)
                for u in (a + .6, mid, b - .6):
                    blob(m.gold, q, (u, 57.4, 3.4), (2.3, 2.3, 1.8), 0, 12, 5, 0)
                tassel(m.gold, q, mid, 55, 4.4, 1.25)
                framed(m.gold, e, s + 14, s + l - 14, 24.4, 40, .7, .7)
            elif l > 60:
                framed(m.gold, e, s + 6.4, s + l - 6.4, 24.4, 56.4, 1.1, 1.)
                framed(m.gold, e, s + 9.4, s + l - 9.4, 27.4, 53.4, .5, .6)
                if free:
                    crossed(m, on_face(e, mid, 39.4), 36)
        for s in sorted({round(v, 1) for s, l in e.modules(72.) for v in (s, s + l) if 4 < v < e.len - 4}):  # fluted pilasters on the joints
            B.on(ivory, e, s - 4.2, s + 4.2, -1, 2.6, -2, 9.4, .5)
            B.on(ivory, e, s - 3.4, s + 3.4, -1, 1.5, 9.4, 54, .3)
            for u in (-2.1, 0, 2.1):
                B.on(ivory, e, s + u - .62, s + u + .62, 1.2, 2.3, 11.4, 51, .3)
            B.on(m.gold, e, s - 4., s + 4., -1, 2.4, 9.2, 10.8, .4)
            B.on(m.gold, e, s - 4., s + 4., -1, 2.6, 52, 53.6, .4)
            for u in (-2.8, 0, 2.8):
                blob(m.gold, on_face(e, s + u, 55.4), (0, 0, 1.6), (1.7, 2.4, 1.6), 0, 8, 4, 0)
            B.on(m.gold, e, s - 4.6, s + 4.6, -1, 3.4, 57.4, 59.4, .4)
    for e, s in LAMPS:  # a gilt sconce: a mask for its plate, three candles, crystal drops
        q = on_face(e, s, 42)
        cut(m.gold, q, oval(5.4, 8.6, 20), -.2, 1.3)
        for u, d in ((-9.4, 7.4), (0, 9.6), (9.4, 7.4)):
            string(m.gold, [e.at(s, 1, 37), e.at(s + u * .45, d * .7, 33.4), e.at(s + u * .9, d, 34.6), e.at(s + u, d, 38)], [.9, .75, .65, .7], 6)
            p = e.at(s + u, d, 38)
            B.lathe(m.gold, p, (0, 0, 1), [(.7, -.4), (2.7, .8), (2.9, 1.4), (.01, 1.4)], 12)
            a, b = e.world(s + u, d)
            candles(m.tallow, m.flame, a, b, 39.4, 1, int(a * 7 + b))
            for f in (-1.9, 1.9):
                B.lathe(crystal, e.at(s + u + f, d, 38), (0, 0, -1), [(.01, 0), (.35, 1), (.9, 3.4), (.01, 5)], 5)
        c = e.at(s, 15, 53)
        if within(e, s):
            spot(c, c + e.n.to_3d() * .9 + Vector((0, 0, -1.4)), (1., .72, .42), 210, 150, .2, 1.)

    # the tops: a crimson runner down every long wall; a gilt balustrade round the arena
    for p, q, d, n, rim in tops():
        long = (q - p).length
        if not rim:
            a, b = p - d * 11, q + d * 11
            for o0, o1, mat, z in ((-10.5, 10.5, m.gold, 72.2), (-9.3, 9.3, m.wine, 72.7), (-7.4, -6.7, m.gold, 73.), (6.7, 7.4, m.gold, 73.)):
                u, v = a + n * o0, b + n * o1
                B.box(mat, min(u.x, v.x), min(u.y, v.y), 71, max(u.x, v.x), max(u.y, v.y), z)
            continue
        f = d * 0 + Vector((abs(n.x), abs(n.y))) * 3.4 + Vector((abs(d.x), abs(d.y))) * 0
        for z0, z1, w in ((71, 73.6, 1.), (84.4, 87.4, 1.15)):
            B.box(ivory, min(p.x, q.x) - f.x * w, min(p.y, q.y) - f.y * w, z0, max(p.x, q.x) + f.x * w, max(p.y, q.y) + f.y * w, z1, .6)
        for k in range(int(long / 9) + 1):
            c = p + d * k * 9
            if k % 8 == 0:
                B.box(ivory, c.x - 5.4, c.y - 5.4, 71, c.x + 5.4, c.y + 5.4, 88.4, .7)
                B.lathe(m.gold, at(c.x, c.y, 88.4), (0, 0, 1), [(4.4, 0), (4.4, .8), (1.8, 1.8), (1.6, 3), (4.4, 5.6), (4.8, 7.4), (3.2, 9.6), (1.4, 10.4), (2., 11.6), (.01, 15.4)], 14)
            else:
                B.lathe(m.gold if k % 2 else ivory, at(c.x, c.y, 73.4), (0, 0, 1), [(1.7, 0), (1.7, .8), (1., 1.6), (2.2, 4.2), (1.9, 6), (.9, 8.6), (1.7, 10), (1.7, 11)], 9)

    # the floor: parquet, and the fencing masters' circle in the middle
    B.box(Mat('Joint', (.040, .030, .032), .9).m, -120, -20, -4, 1720, 920, -.35)
    for x, y in TILES:
        versailles(m, x, y)
    for y in range(18, 882, 72):  # the seam between the two halves
        for k in range(4):
            B.box(m.boards[2][int(dice(k, y, 5) * 3)], 782 + 9 * k + .2, y + .2, -2, 791 + 9 * k - .2, y + 71.8, 0)
    measure(m.brass, on_top(800, 450, 0), 104)
    flat_rapiers(m.brass, on_top(800, 450, 0), 62)

    # dress-up chests in the crates' places: lacquer, gilt corners, a buttoned cushion (no masks left on them: from above they'd read as the Court)
    for p in D['props']:
        x, y = p['pos']
        h, z = p['hw'] - 1., 27
        B.box(panel, x - h + 1.2, y - h + 1.2, 2, x + h - 1.2, y + h - 1.2, z, .8)
        pts, sides = around(x, y, h)
        for e in sides:
            for s in (0, 2 * h - 3.4):
                B.on(m.gold, e, s, s + 3.4, -2, 0, 0, z, .5)
            for z0, z1 in ((2.4, 4.8), (z - 2.6, z)):
                B.on(m.gold, e, 0, 2 * h, -2, .2, z0, z1, .5)
            q = on_face(e, h, 14.4)
            edged(m.gold, q, oval(8., 6.6, 20), .55, -.9)
            blob(m.gold, q, (0, 0, -1.2), (2.2, 2.2, 1.6), 0, 10, 5, 0)
        n = 13  # (the cushion)
        puff = lambda u, v: z + 7.2 * ((1 - abs(u) ** 5) * (1 - abs(v) ** 5)) ** .45 - 1.5 * sum(math.exp(-((u - a) ** 2 + (v - b) ** 2) / .012) for a, b in ((0, 0), (.5, .5), (-.5, .5), (.5, -.5), (-.5, -.5)))
        grid(m.wine, [[at(x + (h - .6) * (2 * i / n - 1), y + (h - .6) * (2 * j / n - 1), puff(2 * i / n - 1, 2 * j / n - 1)) for i in range(n + 1)] for j in range(n + 1)])
        for u, v in ((0, 0), (.5, .5), (-.5, .5), (.5, -.5), (-.5, -.5)):
            blob(m.gold, on_top(x, y, puff(u, v)), (u * h, -v * h, .2), (1.2, 1.2, .9), 0, 8, 4, 0)
        for u in (-1, 1):
            for v in (-1, 1):
                blob(m.gold, on_top(x, y, z), (u * (h - .6), v * (h - .6), 1.4), (2.2, 2.2, 2.2), 0, 10, 6, -1)
    turret_mounts(panel, m.gold, m.red)
    beyond((.016, .017, .032), (.6, .5, 1.), bright=.0)
    world((.46, .46, .76), .85)
    key((1., .89, .82), 3.9, 2.8)
    return .5


# --- opera: the stage he fights on ------------------------------------------------------------------------------------------------------------

def opera():
    m = house()
    lens = glow('Lamp lens', (1., .78, .50), 3.)  # (one dim warm colour: bright gels in red and blue read as shots)

    for pts, hole in LOOPS:
        B.sweep(m.wine, pts, [(-4.2, 4), (-4.2, 66)])
        B.sweep(m.dark, pts, [(2.2, -10), (2.2, 4.4)])
        B.sweep(m.gold, pts, [(2.2, 4.4), (2.7, 4.8), (2.7, 6.4), (2.1, 7.), (-4.2, 7.)])
        B.sweep(m.gold, pts, [(-4.2, 63.6), (2.6, 63.6), (3.4, 64.6), (3.4, 65.8), (2.6, 66.8)])
        B.sweep(m.cream, pts, [(2.6, 66.8), (3.2, 68), (4.2, 69)])
        B.sweep(m.gold, pts, [(4.2, 69), (4.6, 69.6), (4.6, 71), (3.8, 72), (1.6, 72), (1.4, 71.2), (-6, 71.2)])
    B.fill(m.dark, LOOPS, -4, 70.4)
    for e in SHORT:
        curtain(m, e, 0, e.len)
    for e in SEAMS:
        for a, b in pads(e):
            curtain(m, e, a, b)
        for s, l in e.modules(72.):
            x, y = e.world(s + l / 2)
            r, mid = dice(x, y, 3), s + l / 2
            whole, q = l > 60 and not lamped(e, s, l) and e.faces_you, on_face(e, 0, 0)
            if whole and r < .42:
                box_wall(m, e, s, s + l, mid)
                audience(m, e, mid, x, y)
                parapet(m, e, mid)
                lit(e.at(mid, -1., 46), (1., .62, .34), 16, .1)
                continue
            curtain(m, e, s, s + l)
            pelmet(m, q, s, s + l)
            if whole and r > .74:
                for f in (-1, 1):
                    grimace(m, turned(q, -9 * f, mid + 12 * f, 36 - 3 * f), 9.6, f < 0)
        for s in sorted({round(v, 1) for s, l in e.modules(72.) for v in (s, s + l) if 4 < v < e.len - 4}):  # columns on the joints
            pillar(m, e, s)
    for e, s in LAMPS:  # five footlights, throwing their light up the velvet
        for u in (-22, -11, 0, 11, 22):
            footlight(m, e, s + u)
        for u in (-15, 15):
            spot(e.at(s + u, 8.5, 3), e.at(s + u, -1, 40), (1., .70, .40), 120, 140, .12, 1.)
        if within(e, s):
            lit(e.at(s, 15, 9), (1., .70, .42), 22, .2)

    # the tops: the fly floor, boards and ropes, sandbags; stage lamps round the rim
    have = set(WALLCELLS)
    for i, j in WALLCELLS:
        along = 'x' if (i - 1, j) in have or (i + 1, j) in have else 'y'
        planks(m.fly[along], *cell(i, j), along)
    for p, q, d, n, rim in tops():
        long = (q - p).length
        if not rim:
            for o in (-9, -5.6):
                u, v = p + n * o - d * 8, q + n * o + d * 8
                B.tube(m.rope, [at(u.x, u.y, 73.2), at(v.x, v.y, 73.2)], .85, 7)
            for k in range(1, int(long / 72) + 1):
                c, r = p + d * (k * 72 - 36) + n * 5, dice(p.x + k, p.y, 31)
                if r < .45:
                    coil(m.rope, c.x, c.y)
                else:
                    sandbags(m, c.x, c.y, 'x' if abs(d.x) > .5 else 'y')
            continue
        inward = Vector((800 - p.x, 450 - p.y))
        inward = n if n.dot(inward) > 0 else -n
        for z in (78, 86):
            B.tube(m.iron, [at(*p, z), at(*q, z)], .9, 7)
        for k in range(int(long / 36) + 1):
            c = p + d * k * 36
            if k % 2 == 0:
                B.tube(m.iron, [at(c.x, c.y, 71), at(c.x, c.y, 87.4)], 1.2, 7)
                continue
            way = Vector((inward.x, -inward.y, -.72)).normalized()
            o = at(c.x, c.y, 84)
            B.lathe(m.iron, o - way * 6 * U, way, [(.01, -1), (3., -.6), (4.4, 1), (4.6, 10), (5.4, 12), (5.4, 14), (4.8, 14), (4.6, 12.6)], 14)
            B.lathe(lens, o + way * 6.4 * U, way, [(4.6, 0), (3., .5), (.01, .8)], 14)
            for f in (-1, 1):
                B.tube(m.iron, [at(c.x + d.x * 5.6 * f, c.y + d.y * 5.6 * f, 84), at(c.x + d.x * 5.6 * f, c.y + d.y * 5.6 * f, 90), at(c.x, c.y, 91.4)], .6, 5)

    # the floor: a black-brown stage, traps in it, tape; one follow spot on the middle
    B.box(m.dark, -120, -20, -4, 1720, 920, -.4)
    for x, y in TILES + [(782, y) for y in range(18, 882, 72)]:
        w, near = 36 if x == 782 else 72, math.hypot(x + 36 - 800, y + 36 - 450) < 130
        stage(m, x, y, w)
        if w == 72 and not near and dice(x, y, 5) < .085:
            trap(m, x, y)
        elif w == 72 and not near and dice(x, y, 7) < .16:
            tape(m.worn, x + 20 + 32 * dice(x, y, 8), y + 20 + 32 * dice(x, y, 9))
    ringed(m.worn, on_top(800, 450, 0), 104, 106.4, .15, 96)
    spot(at(800, 450, 700), at(800, 450, 0), (1., .88, .70), 60000, 2 * math.degrees(math.atan(104 / 700)), .06, .10)

    for p in D['props']:  # costume trunks in the crates' places
        x, y = p['pos']
        trunk(m, x, y, p['hw'] - 1.2, int(dice(x, y, 4) * 3), dice(x, y, 7) if dice(x, y, 6) < .5 else None)
    turret_mounts(m.iron, m.brass, m.red)
    beyond((.020, .012, .016), (1., .5, .5), bright=.0)
    world((.52, .42, .60), .70)
    key((1., .86, .78), 3.2, 2.4)
    return .5


# --- maze: the palace garden by night ---------------------------------------------------------------------------------------------------------

def leafage(mats, places, ways, size, rng, loose=.55):
    """A leaf at each place (Blender's metres), facing about its way out: one mesh a colour, straight from arrays."""
    n = len(places)
    unit = lambda v: v / np.linalg.norm(v, axis=1, keepdims=True)
    a = unit(ways + rng.normal(0, loose, (n, 3)))
    t = unit(np.cross(a, rng.normal(0, 1, (n, 3))))
    b = np.cross(a, t)
    long = (size * U * rng.uniform(.7, 1.3, n) / 2)[:, None]
    quads = np.stack([places - t * long, places + b * long * .56 + a * long * .18, places + t * long, places - b * long * .56 + a * long * .18], 1)
    which = rng.integers(len(mats), size=n)
    for k, mat in enumerate(mats):
        q = quads[which == k]
        me = bpy.data.meshes.new('Leaves ' + mat.name)
        me.vertices.add(4 * len(q))
        me.vertices.foreach_set('co', q.astype(np.float32).ravel())
        me.loops.add(4 * len(q))
        me.loops.foreach_set('vertex_index', np.arange(4 * len(q)))
        me.polygons.add(len(q))
        me.polygons.foreach_set('loop_start', np.arange(0, 4 * len(q), 4))
        me.update(calc_edges=True)
        me.materials.append(mat)
        S.collection.objects.link(bpy.data.objects.new(me.name, me))


def rose(petal, heart, p, way, r):
    """A rose at p (Blender), open towards `way`."""
    B.lathe(petal, p, way, [(r * .5, -.2 * r), (r * 1.05, .1 * r), (r * 1.1, .45 * r), (r * .82, .62 * r), (r * .74, .40 * r), (r * .70, .85 * r), (r * .48, .92 * r), (r * .42, .62 * r)], 7)
    B.lathe(heart, p, way, [(r * .42, .62 * r), (r * .38, 1.0 * r), (.01, .92 * r)], 6)


def garden_lantern(m, light, p, r):
    """A tall six-sided iron lantern, its middle at p. (Not a round paper one: from above that reads as a shot.)"""
    B.lathe(m.iron, p, (0, 0, 1), [(.01, -r * 1.9), (r * .5, -r * 1.8), (r * .95, -r * 1.3), (r * .95, -r * 1.1), (.01, -r * 1.1)], 6)
    B.lathe(light, p, (0, 0, 1), [(r * .62, -r * 1.1), (r * .86, r * .9), (.01, r * .9)], 6)
    B.lathe(m.iron, p, (0, 0, 1), [(r * 1.25, r * .9), (r * 1.2, r * 1.1), (r * .5, r * 1.75), (r * .3, r * 2.2), (r * .42, r * 2.4), (.01, r * 2.6)], 6)
    for k in range(6):
        c = Vector((math.cos(k * math.pi / 3), math.sin(k * math.pi / 3), 0)) * r * U
        B.tube(m.iron, [p + c * .70 + Vector((0, 0, -r * 1.1 * U)), p + c * .94 + Vector((0, 0, r * .9 * U))], r * .10, 5)


def lattice(mat, put, w, z0, z1, step, r=.62):
    """Laths crossed on the slant inside a rectangle."""
    h = z1 - z0
    for f in (1, -1):
        c = -h
        while c < w:
            a, b = max(0, -c), min(h, w - c)
            if b - a > 1:
                B.tube(mat, [put(f * (c + a - w / 2), z0 + a, 1.6 + .5 * f), put(f * (c + b - w / 2), z0 + b, 1.6 + .5 * f)], r, 5)
            c += step


def bust(m, e, s, x, y):
    """A marble bust in the hedge, a mask tied on it."""
    q = on_face(e, s)
    pts = arch(29, 9, 40)
    cut(m.pale_stone, q, arch(37, 6, 40), -.4, 2.)
    cut(m.shade, q, pts, 1., 2.15)
    edged(m.pale_stone, q, pts, 1.5, 2.2)
    B.on(m.pale_stone, e, s - 20, s + 20, -1, 8.4, 5.4, 9.4, .8)
    blob(m.pale_stone, q, (0, 59.6, 2.), (4., 4.6, 2.4), 0, 12, 5, 0)
    p = e.at(s, 4.4, 9.4)
    B.lathe(m.marble, p, (0, 0, 1), [(4.6, 0), (4.6, 1.4), (2.8, 2.8), (2.4, 5), (3.6, 6.4)], 16)
    blob(m.marble, q, (0, 19.4, 4.2), (10., 6.2, 4.6), 0, 18, 8, -1)
    B.lathe(m.marble, e.at(s, 4.4, 23), (0, 0, 1), [(3.4, 0), (2.7, 3), (2.8, 7)], 12)
    blob(m.marble, q, (0, 35.4, 4.), (6.2, 8., 5.4), 0, 18, 9, -1)
    mask(m, turned(q, 0, 0, 34.8), 8.2, ('face', 'nose', 'half')[int(dice(x, y, 9) * 3)], 6.6)
    for f in (-1, 1):
        tail(m.crimson, m.crimson, q, f * 5.6, 36, 3, 15, f, 5.6)


def maze():
    m, rng = finery(), np.random.default_rng(8)
    m.pale_stone, m.marble = concrete('Garden stone', (.40, .40, .44), stain=.6, rough=.8), Mat('Bust marble', (.36, .37, .45), .42).m
    m.shade = Mat('Niche', (.055, .065, .085), .8).m
    leaf = [Mat('Leaf %d' % k, c, .52, 0., spec=.35).m for k, c in enumerate(((.100, .205, .150), (.130, .250, .170), (.075, .160, .130), (.160, .290, .185)))]
    sunlit = [Mat('Leaf on top %d' % k, c, .52, 0., spec=.35).m for k, c in enumerate(((.205, .375, .255), (.245, .425, .275), (.170, .320, .230), (.285, .470, .300)))]
    core = Mat('Hedge core', (.030, .060, .048), .95).m
    petals = [Mat('White rose', (.84, .80, .82), .6).m, Mat('Crimson rose', (.60, .045, .115), .6).m]
    hearts = [Mat('White heart', (.66, .52, .50), .6).m, Mat('Crimson heart', (.32, .015, .06), .6).m]
    lath = painted('White lath', (.60, .60, .64), .55, 0., .16, (.32, .30, .28))
    lamp = pane_('Lantern glass', (1., .62, .28), 5.)
    flags = [concrete('Flagstone %d' % k, c, .10, .55, .74) for k, c in enumerate(((.168, .176, .222), (.196, .202, .250), (.146, .154, .198)))]
    moss, setts = concrete('Moss', (.052, .080, .060), stain=.6, rough=.95), [concrete('Sett %d' % k, c, 0., .5, .72) for k, c in enumerate(((.215, .215, .262), (.150, .156, .205)))]
    spots, outs, over, roses = [], [], [], []   # leaves: where, which way, those on the tops; roses: where, which way, colour, size
    clear_ = []                       # what the hedge leaves open: (edge, from, to)

    for pts, hole in LOOPS:
        B.sweep(core, pts, [(-1.6, 4), (-1.6, 70)])
        B.sweep(m.pale_stone, pts, [(2.8, -10), (2.8, 5.4), (2., 6.6), (-1.6, 6.8)])
    B.fill(core, LOOPS, -1.6, 70)
    for e in SEAMS:
        for s, l in e.modules(72.):
            x, y = e.world(s + l / 2)
            r, mid = dice(x, y, 3), s + l / 2
            free, n3 = l > 60 and not lamped(e, s, l), np.array(e.n.to_3d())
            if free and e.faces_you and r < .24:
                bust(m, e, mid, x, y)
                clear_.append((e, mid - 19, mid + 19))
            elif free and .24 <= r < .50:  # a trellis, roses climbing it
                put = on_face(e, mid)
                for u in (-23, 23):
                    B.on(lath, e, mid + u - 1.3, mid + u + 1.3, 0, 3.4, 5, 62, .5)
                    blob(lath, put, (u, 63.6, 2.), (2.1, 2.1, 2.1), 0, 10, 6, -1)
                for z in (9, 59):
                    B.on(lath, e, mid - 24, mid + 24, 0.4, 3., z - 1., z + 1., .4)
                lattice(lath, put, 44, 10, 58, 12)
                side = int(dice(x, y, 4) < .5)
                for k in range(24):
                    a, b = rng.uniform(-23, 23), rng.uniform(0, 1) ** .7
                    roses.append((e.at(mid + a, rng.uniform(2.4, 4.4), 12 + 48 * b * (1 - .3 * (1 - abs(a) / 23))), e.n.to_3d() + Vector((*rng.normal(0, .35, 2), .35)), side, rng.uniform(1.7, 2.7)))
            elif l > 30 and r > .64:  # roses in the hedge
                for g in range(1 + int(dice(x, y, 5) * 2)):
                    cs, cz, side = s + rng.uniform(.15, .85) * l, rng.uniform(26, 58), int(dice(x + g, y, 6) < .5)
                    for k in range(int(rng.integers(8, 17))):
                        a, z = cs + rng.normal(0, 7.5), cz + rng.normal(0, 6)
                        if s < a < s + l and 12 < z < 66:
                            roses.append((e.at(a, rng.uniform(.8, 2.2), z), e.n.to_3d() + Vector((*rng.normal(0, .3, 2), .3)), side, rng.uniform(1.6, 2.6)))
    lump = lambda a, b: 1.1 * np.sin(a * .13 + 1.7 * np.sin(b * .09)) * np.sin(b * .16 + 1.3) + .5 * np.sin(a * .41 + b * .23)
    for e in EDGES:  # the clipped faces
        n = int(e.len * 64 * .27)
        s, z = rng.uniform(-.8, e.len + .8, n), rng.uniform(5.5, 72.5, n)
        d = .1 + lump(s, z) - np.clip(z - 68.5, 0, 9) ** 1.4 * .5 + rng.normal(0, .35, n)
        ok = np.ones(n, bool)
        for q, a, b in clear_:
            if q is e:
                ok &= ~((s > a) & (s < b) & (z < 59 - .16 * np.maximum(0, np.abs(s - (a + b) / 2) - 8) ** 2 * .3))
        s, z, d = s[ok], z[ok], d[ok]
        o, t, nn = np.array(e.at(0, 0, 0)), np.array(e.t.to_3d()) * U, np.array(e.n.to_3d()) * U
        spots.append(o + s[:, None] * t + d[:, None] * nn + z[:, None] * np.array([[0, 0, U]]))
        outs.append(np.repeat(np.array([e.n.to_3d()]) + (0, 0, .25), len(s), 0))
    for i, j in WALLCELLS:  # and their tops
        x0, y0, x1, y1 = cell(i, j)
        n = int((x1 - x0) * (y1 - y0) * .27)
        x, y = rng.uniform(x0, x1, n), rng.uniform(y0, y1, n)
        over.append(np.stack([(x - MID[0]) * U, (MID[1] - y) * U, (72 + lump(x, y) * .8 + rng.normal(0, .3, n)) * U], 1))
        if dice(x0, y0, 21) < .16:
            side = int(dice(x0, y0, 22) < .5)
            for k in range(int(rng.integers(3, 9))):
                roses.append((at((x0 + x1) / 2 + rng.normal(0, 7), (y0 + y1) / 2 + rng.normal(0, 7), 72.6), Vector((*rng.normal(0, .3, 2), 1)), side, rng.uniform(1.8, 2.7)))

    def ball(c, r, tall=1.):  # a clipped ball, or a cone when tall
        n = int(4 * math.pi * r * r * .32 * tall)
        v = rng.normal(0, 1, (n, 3))
        v /= np.linalg.norm(v, axis=1, keepdims=True)
        spots.append(np.array(c) + v * (r * U + rng.normal(0, .25 * U, (n, 1))))
        outs.append(v)
        blob(core, lambda a, b, h: Vector(c) + Vector((a, b, h)) * U, (0, 0, 0), (r * .9,) * 3, 0, 12, 8, -1)

    def cone(x, y, z, r, high):
        n = int(math.pi * r * high * .36)
        t, a = 1 - np.sqrt(rng.uniform(0, 1, n)), rng.uniform(0, 2 * math.pi, n)
        q = r * (1 - t) * (1 + .10 * np.sin(t * 26))
        o = np.array(at(x, y, z))
        spots.append(o + np.stack([q * np.cos(a), q * np.sin(a), t * high], 1) * U)
        outs.append(np.stack([np.cos(a), np.sin(a), np.full(n, .4)], 1))
        B.lathe(core, at(x, y, z), (0, 0, 1), [(r * .88, 0), (.01, high * .93)], 12)

    for e, s in LAMPS:  # a lantern on an iron crook, standing out of the hedge
        B.on(m.pale_stone, e, s - 4.4, s + 4.4, -1, 4.4, -2, 9, .8)
        B.tube(m.iron, [e.at(s, 2.4, 8), e.at(s, 2.4, 54), e.at(s, 3.6, 59.6), e.at(s, 7, 61.6), e.at(s, 10, 60), e.at(s, 10.6, 56)], .95, 7)
        garden_lantern(m, lamp, e.at(s, 10.6, 44), 4.8)
        c = e.at(s, 19, 52)
        if within(e, s):
            spot(c, c + e.n.to_3d() * .8 + Vector((0, 0, -1.4)), (1., .70, .38), 420, 150, .25, 1.)
        lit(e.at(s, 18, 42), (1., .70, .38), 24, .25)
    for p, q, d, n, rim in tops():  # the rim: balls and cones on stone feet, in turn
        if rim:
            for k in range(int((q - p).length / 72) + 1):
                c = p + d * (k * 72)
                B.box(m.pale_stone, c.x - 8, c.y - 8, 70, c.x + 8, c.y + 8, 77, .8)
                B.box(m.pale_stone, c.x - 9, c.y - 9, 77, c.x + 9, c.y + 9, 79, .6)
                if k % 2:
                    cone(c.x, c.y, 79, 8.6, 27)
                else:
                    ball(at(c.x, c.y, 88), 9.4)

    # the floor: flagstones with moss between them, petals blown about; rings of setts in the middle
    B.box(moss, -120, -20, -4, 1720, 920, -.5)
    for x, y in TILES + [(782, y) for y in range(18, 882, 72)]:
        w, r = 36 if x == 782 else 72, dice(x, y)
        parts = [(0, 0, 36, 36), (0, 36, 36, 72)] if w == 36 else [(0, 0, 48, 36), (48, 0, 72, 36), (0, 36, 24, 72), (24, 36, 72, 72)] if r < .4 else [(0, 0, 36, 48), (36, 0, 72, 24), (36, 24, 72, 72), (0, 48, 36, 72)] if r < .75 else [(0, 0, 72, 36), (0, 36, 36, 72), (36, 36, 72, 72)]
        for k, (a, b, c, d) in enumerate(parts):
            g = .7 + .5 * dice(x + k, y, 5)
            B.box(flags[int(dice(x + k, y, 3) * 3)], x + a + g, y + b + g, -4, x + c - g, y + d - g, .12 * dice(x, y + k, 4), .8)
    ringed(moss, on_top(800, 450, 0), .01, 108.5, .16, 96)
    for i, (r0, r1) in enumerate(((22, 33), (34, 45), (46, 57), (58, 69), (70, 81), (82, 93), (94, 107))):
        n = round(2 * math.pi * r1 / 17)
        for k in range(n):
            a0, a1 = 2 * math.pi * (k + .04) / n, 2 * math.pi * (k + .96) / n
            am = (a0 + a1) / 2
            cut(setts[1 if i in (2, 6) else 0], on_top(800, 450, 0), [(r0 * math.cos(a0), r0 * math.sin(a0)), (r1 * math.cos(a0), r1 * math.sin(a0)), (r1 * math.cos(am), r1 * math.sin(am)), (r1 * math.cos(a1), r1 * math.sin(a1)), (r0 * math.cos(a1), r0 * math.sin(a1)), (r0 * math.cos(am), r0 * math.sin(am))], 0, .34 + .1 * dice(k, i, 3))
    cut(setts[0], on_top(800, 450, 0), oval(21, 21), 0, .4)
    flat_rapiers(m.brass, on_top(800, 450, .42), 34)
    where = [e.world(rng.uniform(0, e.len), 5 + abs(rng.normal(0, 13))) for e in EDGES for _ in range(int(e.len * .11))]
    where = np.array([w for w in where if not solid(*w)])
    leafage([Mat('Blown petal %d' % k, c, .7).m for k, c in enumerate(((.60, .56, .60), (.34, .06, .11), (.50, .46, .52)))],
            np.stack([(where[:, 0] - MID[0]) * U, (MID[1] - where[:, 1]) * U, np.full(len(where), .5 * U)], 1), np.tile((0., 0., 1.), (len(where), 1)), 3., rng, .2)

    # the orangery's white tubs in the crates' places, a clipped ball in each, roses in some
    for p in D['props']:
        x, y = p['pos']
        h, z = p['hw'] - 1.6, 25
        B.box(lath, x - h + 1.4, y - h + 1.4, 2.4, x + h - 1.4, y + h - 1.4, z - 1, .5)
        B.box(core, x - h + 2, y - h + 2, z - 2, x + h - 2, y + h - 2, z - .6)
        pts, sides = around(x, y, h)
        for e in sides:
            for s in (0, 2 * h - 4):
                B.on(lath, e, s, s + 4, -2.2, 0, 0, z + 1.6, .6)
            for z0, z1 in ((3, 6.4), (z - 4, z)):
                B.on(lath, e, 0, 2 * h, -2.2, -.2, z0, z1, .5)
            for f in (0, 1):
                B.tube(m.iron, [e.at(4 if f else 2 * h - 4, -.6, 7), e.at(2 * h - 4 if f else 4, -.6, z - 5)], .55, 5)
        for u in (-1, 1):
            for v in (-1, 1):
                blob(m.gold, on_top(x + u * (h - 2), y + v * (h - 2), z + 3.2), (0, 0, 0), (2.3, 2.3, 2.3), 0, 10, 6, -1)
        c = at(x, y, z + 6.5)
        ball(c, 16.4)
        if dice(x, y, 4) < .5:
            side = int(dice(x, y, 5) < .5)
            for k in range(16):
                a, b = rng.uniform(0, 2 * math.pi), rng.uniform(.15, 1)
                w = Vector((math.cos(a) * math.sqrt(1 - b * b), math.sin(a) * math.sqrt(1 - b * b), b))
                roses.append((c + w * 16.6 * U, w, side, rng.uniform(2., 2.9)))
    for p, way, side, r in roses:
        rose(petals[side], hearts[side], p, way, r)
    places, ways = np.concatenate(spots), np.concatenate(outs)
    print(len(places), 'leaves,', len(roses), 'roses', flush=True)
    leafage(leaf, places, ways, 5.2, rng)
    over = np.concatenate(over)
    leafage(sunlit, over, np.tile((0., 0., 1.), (len(over), 1)), 5.2, rng, .4)
    turret_mounts(m.iron, m.brass, m.red)
    beyond((.014, .020, .028), (.5, .7, 1.), bright=.0)
    world((.38, .48, .82), 1.0)
    key((.80, .88, 1.), 3.6, 2.6)
    return .5
