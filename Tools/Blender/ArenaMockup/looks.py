"""The arena mockup's four looks: each builds the walls, the floor, the crates, the turrets' plates and the light, and gives its exposure."""
import numpy as np
from PIL import Image, ImageDraw, ImageFont
from stage import *

SEAMS = [e for e in EDGES if e.len > 30]


def long_runs(least=5):
    """Straight stretches of wall top, one cell wide: [(cells, along x)]."""
    have, out = set(WALLCELLS), []
    for dx, dy in ((1, 0), (0, 1)):
        for i, j in WALLCELLS:
            if (i - dx, j - dy) in have:
                continue
            run = []
            while (i, j) in have:
                run.append((i, j))
                i, j = i + dx, j + dy
            if len(run) >= least:
                out.append((run, dx == 1))
    return out


def key(color, front, back):
    """The game's light, from the camera's upper left, so the faces you see are lit; and a cooler one from behind for edges and shadows."""
    sun(color, front, (.62, .50, -.85), 5.)
    sun((.62, .80, 1.), back, (.42, -.55, -.90), 4.)


def cell(i, j):
    return LX[i], LY[j], LX[i + 1], LY[j + 1]


def lamp_places(every=216):
    for e in SEAMS:
        if e.len < 100:
            continue
        n = max(1, round(e.len / every))
        for k in range(n):
            yield e, round((k + .5) * e.len / n / 36) * 36


LAMPS = list(lamp_places())


def lamped(e, s, l):
    """A lamp hangs in the middle of this panel (so nothing worth seeing goes behind it)."""
    return any(q is e and s + 6 < t < s + l - 6 for q, t in LAMPS)


def outer(p, along):
    return along and (p.y < 10 or p.y > 890) or not along and (p.x < -90 or p.x > 1690)


def tops():
    """The long stretches of wall top: (from, to, direction, across, is the arena's rim)."""
    for run, along in long_runs(6):
        a, b = cell(*run[0]), cell(*run[-1])
        p, q = Vector(((a[0] + a[2]) / 2, (a[1] + a[3]) / 2)), Vector(((b[0] + b[2]) / 2, (b[1] + b[3]) / 2))
        d = (q - p).normalized()
        yield p, q, d, Vector((-d.y, d.x)), outer(p, along)


def hazard(e, z0, z1, d, yellow, black, step=9.):
    """Slanted stripes along a face."""
    B.on(black, e, 1, e.len - 1, d - .6, d, z0, z1)
    h = z1 - z0
    s = -h
    while s < e.len:
        q = [(max(1, min(e.len - 1, v)), z) for v, z in ((s, z0), (s + step * .5, z0), (s + step * .5 + h, z1), (s + h, z1))]
        if q[1][0] > q[0][0] or q[2][0] > q[3][0]:
            B.put(yellow, [e.at(v, d + .12, z) for v, z in q], [(0, 1, 2, 3)])
        s += step


# --- steel: today's colours, machined --------------------------------------------------------------------------------------------------

def steel():
    dark = painted('Dark steel', (.085, .105, .125), .5, .5, .1, (.3, .34, .38))
    wall = painted('Wall panel', (.17, .27, .31), .40, .35, .13)
    wall2 = painted('Wall panel, lighter', (.22, .34, .385), .40, .35, .13)
    lid = painted('Wall top', (.13, .205, .245), .44, .4, .10, (.36, .43, .47))
    trim = Mat('Bare edge', (.47, .55, .60), .30, .9).m
    bolt = Mat('Bolt', (.40, .45, .5), .32, .95).m
    rubber = Mat('Rubber', (.035, .038, .043), .75).m
    led, line = glow('Wall light', CYAN, 3.4), glow('Top line', CYAN, 1.5)
    amber, red = glow('Amber', (1., .55, .10), 5.), glow('Red', RED, 14.)
    yellow, black = stencil('Hazard yellow', (.95, .66, .10), .35), Mat('Hazard black', (.03, .03, .03), .6).m
    white = stencil('White paint', (.72, .82, .86), .45)

    # walls: a kick plate, a light slot, panels, a cap with a lit line round its top
    for pts, hole in LOOPS:
        B.sweep(dark, pts, [(-1.6, 0), (-1.6, 60)])
        B.sweep(rubber, pts, [(1.0, -10), (1.0, 6.4), (.2, 7.4), (-1.6, 7.4)])
        B.sweep(led, pts, [(-1.4, 8.2), (-.9, 8.2), (-.9, 10.), (-1.4, 10.)])
        B.sweep(wall, pts, [(-1.6, 11.), (-.2, 11.4), (-.2, 13.2), (-1.6, 13.6)])
        B.sweep(trim, pts, [(.0, 60.), (1.1, 60.7)])
        B.sweep(wall2, pts, [(-1.6, 60.), (.0, 60.), (1.1, 60.7), (1.1, 69.6)])
        B.sweep(trim, pts, [(1.1, 69.6), (.2, 70.8)])
        B.sweep(lid, pts, [(.2, 70.8), (-2.2, 70.8)])
        B.sweep(line, pts, [(-2.2, 70.8), (-2.3, 71.15), (-3.5, 71.15), (-3.6, 70.2)])
    B.fill(lid, LOOPS, -3.6, 70.2)
    for k, e in enumerate(SEAMS):
        for s, l in e.modules(72.):
            x, y = e.world(s + l / 2)
            r = dice(x, y, 3)
            m = wall2 if dice(x, y, 4) < .3 else wall
            if e.len < 40:  # a wall's end: striped, so you see where it stops
                B.on(m, e, 1.2, l - 1.2, -1.6, .2, 15, 46, .8, trim)
                hazard(e, 48.5, 57, -.2, yellow, black)
                continue
            if r < .16 and l > 60:  # a grille with the dark behind it
                B.on(m, e, s + 1.2, s + 13, -1.6, .2, 15, 58, .8, trim)
                B.on(m, e, s + l - 13, s + l - 1.2, -1.6, .2, 15, 58, .8, trim)
                B.on(rubber, e, s + 13, s + l - 13, -1.6, -1.2, 15, 58)
                for q in range(9):
                    B.on(m, e, s + 13, s + l - 13, -1.4, .3, 16.5 + q * 4.7, 19.2 + q * 4.7, .5, trim)
                B.on(amber, e, s + 5.5, s + 8.5, 0, .5, 50, 53)
            elif r < .34 and l > 60:  # two panels, one over the other
                B.on(m, e, s + 1.2, s + l - 1.2, -1.6, .2, 15, 34.4, .8, trim)
                B.on(m, e, s + 1.2, s + l * .62, -1.6, .2, 35.8, 58, .8, trim)
                B.on(dark, e, s + l * .62 + 1.4, s + l - 1.2, -1.6, .1, 35.8, 58, .8, trim)
                for q in range(3):
                    B.on(line if q == 0 else amber if dice(x, y, 9) < .3 else line, e, s + l * .62 + 6 + q * 6, s + l * .62 + 9 + q * 6, 0, .4, 45, 47)
            else:
                B.on(m, e, s + 1.2, s + l - 1.2, -1.6, .2, 15, 58, .8, trim)
                B.on(dark, e, s + 6, s + l - 6, 0, .28, 35.8, 36.6)
                for u in (s + 5, s + l - 5):
                    for z in (19, 54):
                        B.lathe(bolt, e.at(u, .1, z), e.n.to_3d(), [(1.3, 0), (1.3, .5), (.9, .9), (.01, .9)], 8)
                if r > .84 and e.faces_you:
                    text('%02d' % (1 + int(dice(x, y, 5) * 40)), 13, white, e.frame(s + l / 2, .32, 47))

    # the tops: plates, vents, and pipes down the long runs
    used = set()
    for run, along in long_runs(7):
        if dice(run[0][0], run[0][1], 11) < .30:
            continue
        a, b = cell(*run[1]), cell(*run[-2])
        for off, rad, m in ((-5.5, 2.3, trim), (0, 2.3, wall2), (5.2, 1.5, rubber)):
            p = [((a[0] + a[2]) / 2, (a[1] + a[3]) / 2), ((b[0] + b[2]) / 2, (b[1] + b[3]) / 2)]
            p = [(x, y + off) if along else (x + off, y) for x, y in p]
            B.tube(m, [at(*p[0], 69), at(*p[0], 73.4), at(*p[1], 73.4), at(*p[1], 69)], rad, 10)
        for c in run[1:-1]:
            used.add(c)
            x0, y0, x1, y1 = cell(*c)
            x, y = (x0 + x1) / 2, (y0 + y1) / 2
            if (c[0] + c[1]) % 2:
                w = (3, 11) if along else (11, 3)
                B.box(dark, x - w[0], y - w[1], 70, x + w[0], y + w[1], 76.6, .7, trim)
    for c in WALLCELLS:
        if c in used:
            continue
        x0, y0, x1, y1 = cell(*c)
        r = dice(x0, y0, 21)
        if r < .16:
            B.box(rubber, x0 + 7, y0 + 7, 70, x1 - 7, y1 - 7, 71.2)
            for q in range(5):
                B.box(wall, x0 + 6.5, y0 + 7.5 + q * 4.6, 70.6, x1 - 6.5, y0 + 10 + q * 4.6, 73, .5, trim)
        else:
            B.box(lid if r < .7 else wall, x0 + 6, y0 + 6, 70, x1 - 6, y1 - 6, 72.2, .9, trim)
            if r > .86:
                B.lathe(dark, at((x0 + x1) / 2, (y0 + y1) / 2, 72.2), (0, 0, 1), [(7, 0), (7, 1.4), (6, 2), (.01, 2)], 20)

    # the deck
    plates = [painted('Deck plate', (.135, .165, .195), .36, .45, .07, (.3, .35, .39)), painted('Deck plate, lighter', (.165, .20, .235), .34, .45, .07, (.33, .38, .42)),
              painted('Deck plate, darker', (.10, .125, .15), .40, .45, .07, (.26, .3, .34))]
    seam = glow('Deck seam', CYAN, .16)
    B.box(seam, -100, 0, -3.4, 1700, 900, -3)
    for x, y in TILES:
        r = dice(x, y)
        if r < .07:  # an open grating over the light below
            for q in range(12):
                B.box(plates[2], x + 3, y + 3.4 + q * 5.6, -2.4, x + 69, y + 5.8 + q * 5.6, 0, .5, trim)
            for u in (x + .9, x + 69.6):
                B.box(plates[0], u, y + .9, -2.4, u + 1.5, y + 71.1, .1, .4)
            for v in (y + .9, y + 69.6):
                B.box(plates[0], x + .9, v, -2.4, x + 71.1, v + 1.5, .1, .4)
            continue
        m = plates[1] if r < .30 else plates[2] if r < .5 else plates[0]
        if r > .90:
            for u in (x, x + 36):
                for v in (y, y + 36):
                    B.box(m, u + .8, v + .8, -3, u + 35.2, v + 35.2, 0, .6)
        else:
            B.box(m, x + .8, y + .8, -3, x + 71.2, y + 71.2, 0, .7)
            if r > .62:
                for u in (x + 6, x + 66):
                    for v in (y + 6, y + 66):
                        B.lathe(bolt, at(u, v, 0), (0, 0, 1), [(1.5, 0), (1.5, .25), (.01, .3)], 8)
    for y in range(18, 882, 36):  # the seam between the core's two cells: a covered channel, lit down its sides
        B.box(plates[2], 787, y + .8, -3, 813, y + 35.2, .1, .7)
    for x in (784.2, 815):
        B.box(glow('Channel light', CYAN, 1.3), x, 18, -1.6, x + 1.2, 882, -.7)
    for x0, y0, x1, y1 in crate_bays():
        for a in ((x0, y0, x1, y0 + 2.4), (x0, y1 - 2.4, x1, y1), (x0, y0, x0 + 2.4, y1), (x1 - 2.4, y0, x1, y1)):
            B.box(yellow, a[0], a[1], .02, a[2], a[3], .06)
    paint = stencil('Deck paint', (.42, .55, .60), .75)
    for s, x, y, z in (('A', 400, 450, 60), ('B', 1200, 450, 60), ('01', 350, 700, 26), ('02', 1250, 200, 26)):
        text(s, z, paint, floor(x, y))

    # crates: gold-edged cases
    case, brace = painted('Crate case', (.11, .105, .095), .45, .4, .08, (.4, .36, .28)), painted('Crate brace', (.62, .43, .12), .36, .75, .10, (.8, .66, .36))
    lit = glow('Crate light', GOLD, 2.2)
    for p in D['props']:
        x, y = p['pos']
        h, z = p['hw'], 36
        B.box(case, x - h + 1.6, y - h + 1.6, .8, x + h - 1.6, y + h - 1.6, z - 1.2, 1)
        for sx in (-1, 1):
            for sy in (-1, 1):
                B.box(brace, x + sx * h, y + sy * h, 0, x + sx * (h - 5), y + sy * (h - 5), z, .8)
        for a in ((x - h, y - h, x + h, y - h + 3.4), (x - h, y + h - 3.4, x + h, y + h), (x - h, y - h, x - h + 3.4, y + h), (x + h - 3.4, y - h, x + h, y + h)):
            B.box(brace, a[0], a[1], z - 3.2, a[2], a[3], z + .4, .6)
            B.box(brace, a[0], a[1], 0, a[2], a[3], 3.2, .6)
        for a in ((x - h + 5, y - h + 4.4, x + h - 5, y - h + 5.4), (x - h + 5, y + h - 5.4, x + h - 5, y + h - 4.4), (x - h + 4.4, y - h + 5, x - h + 5.4, y + h - 5), (x + h - 5.4, y - h + 5, x + h - 4.4, y + h - 5)):
            B.box(lit, a[0], a[1], z - 1.4, a[2], a[3], z - .8)
        B.box(brace, x - 7, y - 7, z - 2, x + 7, y + 7, z + .2, .8)
        B.box(lit, x - 3, y - 3, z, x + 3, y + 3, z + .5)
        B.box(lit, x - 8, y + h - 1.2, 16, x + 8, y + h - .9, 18)
    turret_mounts(dark, trim, red)
    beyond((.02, .026, .035), CYAN, bright=.4)
    world((.34, .46, .66), .7)
    key((.88, .94, 1.), 6.5, 3.2)
    return .15


# --- cellblock: poured concrete under lamps ---------------------------------------------------------------------------------------------

def cellblock():
    raw = concrete('Concrete', (.40, .40, .385))
    dado = concrete('Painted concrete', (.20, .315, .325), stain=.45, rough=.6)
    cope = concrete('Coping', (.46, .455, .435), stain=.6)
    joint = Mat('Joint', (.05, .05, .052), .9).m
    iron = painted('Iron', (.10, .105, .11), .5, .7, .14, (.36, .24, .16))
    bare = Mat('Wire', (.55, .57, .6), .3, 1.).m
    door = painted('Door', (.25, .30, .315), .45, .5, .16, (.4, .3, .22))
    orange, white = stencil('Orange band', (.90, .40, .08), .45), stencil('White stencil', (.80, .79, .74), .55)
    yellow = stencil('Yellow line', (.86, .62, .10), .8)
    lamp, inside_, red = glow('Lamp', (1., .74, .42), 55.), glow('Cell light', (1., .62, .28), 3.2), glow('Red', RED, 14.)

    for pts, hole in LOOPS:
        B.sweep(joint, pts, [(-1.4, -10), (-1.4, 64)])
        B.sweep(iron, pts, [(1.1, -10), (1.1, 5.4), (.4, 6), (-1.4, 6)])
        B.sweep(cope, pts, [(-1.4, 63.4), (2.2, 63.4), (2.4, 64.), (2.4, 70.6), (1.4, 71.8), (-3, 72)])
    B.fill(cope, LOOPS, -3, 72)
    for e in SEAMS:
        for s, l in e.modules(72.):
            x, y = e.world(s + l / 2)
            r = dice(x, y, 3)
            wide = l > 60
            if wide and e.faces_you and r < .30:  # a cell door in its frame
                B.on(raw, e, s + .4, s + 14, -1.4, 0, 6, 63, .5)
                B.on(raw, e, s + l - 14, s + l - .4, -1.4, 0, 6, 63, .5)
                B.on(iron, e, s + 14, s + l - 14, -1.4, 1.0, 6, 62, .6)
                B.on(door, e, s + 17, s + l - 17, 0, 1.9, 6, 58.5, .7)
                B.on(inside_, e, s + 27, s + l - 27, 1.8, 2.0, 44, 52)
                for q in range(5):
                    B.tube(iron, [e.at(s + 28.5 + q * 3.75, 2.4, 43), e.at(s + 28.5 + q * 3.75, 2.4, 53)], .5, 6)
                B.on(iron, e, s + 26, s + l - 26, 1.9, 2.6, 28, 34, .5)
                B.on(bare, e, s + l - 22, s + l - 20, 1.9, 4., 30, 38, .4)
                text('%d' % (100 + int(dice(x, y, 5) * 88)), 7, white, e.frame(s + l / 2, 2.0, 23))
                continue
            B.on(dado, e, s + .4, s + l - .4, -1.4, 0, 6, 35.6, .5)
            B.on(raw, e, s + .4, s + l - .4, -1.4, 0, 35.8, 63, .5)
            B.on(orange, e, s + .5, s + l - .5, 0, .1, 34, 37.6)
            if wide:
                for u in (s + l * .25, s + l * .75):
                    for z in (42, 57):
                        B.lathe(joint, e.at(u, -.2, z), e.n.to_3d(), [(1.5, .3), (.01, .3)], 10)
                if r > .9 and e.faces_you:
                    text('BLOCK ' + 'ABCD'[int(dice(x, y, 6) * 4)], 11, white, e.frame(s + l / 2, .2, 50))
    # caged lamps, one every three panels, over the panels' joints
    for e in SEAMS:
        if e.len < 100:
            continue
        n = max(1, round(e.len / 216))
        for k in range(n):
            s = round((k + .5) * e.len / n / 36) * 36
            B.on(iron, e, s - 6, s + 6, 0, 1.6, 47, 59, .6)
            B.lathe(lamp, e.at(s, 1.6, 53), e.n.to_3d(), [(3.6, 0), (3.6, 2.4), (2.4, 4.2), (.01, 4.8)], 14)
            for u in (-3, 0, 3):
                B.tube(iron, [e.at(s + u, 1.4, 58), e.at(s + u, 6.4, 57), e.at(s + u, 7.2, 53), e.at(s + u, 6.4, 49), e.at(s + u, 1.4, 48)], .38, 6)
            p = e.at(s, 11, 53)
            spot(p, p + e.n.to_3d() * .9 + Vector((0, 0, -1.4)), (1., .66, .32), 165, 150, .16, 1.)

    # the tops: razor wire on the outer wall, conduit on the rest
    for run, along in long_runs(6):
        a, b = cell(*run[0]), cell(*run[-1])
        p, q = Vector(((a[0] + a[2]) / 2, (a[1] + a[3]) / 2)), Vector(((b[0] + b[2]) / 2, (b[1] + b[3]) / 2))
        outer = along and (p.y < 10 or p.y > 890) or not along and (p.x < -90 or p.x > 1690)
        d = (q - p).normalized()
        n, l = Vector((-d.y, d.x)), (q - p).length
        if outer:
            turns = int(l / 13)
            pts = []
            for k in range(turns * 14 + 1):
                w = 2 * math.pi * k / 14
                c = p + d * (l * k / (turns * 14)) + n * 8.5 * math.sin(w)
                pts.append(at(c.x, c.y, 82 + 8.5 * math.cos(w)))
            B.tube(bare, pts, .42, 5)
            for k in range(0, len(pts), 5):  # its barbs
                B.lathe(bare, pts[k], (math.sin(k), math.cos(k), .4), [(.01, -2.2), (.7, 0), (.01, 2.2)], 4)
            for k in range(int(l / 108) + 1):
                c = p + d * min(l, k * 108)
                B.tube(iron, [at(c.x, c.y, 71), at(c.x, c.y, 92)], .9, 8)
        elif dice(p.x, p.y, 2) < .6:
            for off, rad in ((-4, 1.9), (3, 1.3)):
                u, v = p + d * 20 + n * off, q - d * 20 + n * off
                B.tube(iron, [at(u.x, u.y, 70), at(u.x, u.y, 74.2), at(v.x, v.y, 74.2), at(v.x, v.y, 70)], rad, 10)
                for k in range(1, int(l / 72)):
                    c = u + d * k * 72
                    B.box(iron, c.x - 4, c.y - 4, 72, c.x + 4, c.y + 4, 75, .6)

    # the yard
    slabs = [concrete('Slab', (.335, .338, .335), .35, .35, .78), concrete('Slab, paler', (.38, .378, .365), .2, .35, .8), concrete('Slab, darker', (.29, .295, .30), .5, .4, .74)]
    B.box(joint, -100, 0, -4, 1700, 900, -2.2)
    for x, y in TILES:
        r = dice(x, y)
        m = slabs[1] if r < .28 else slabs[2] if r < .5 else slabs[0]
        B.box(m, x + .7, y + .7, -4, x + 71.3, y + 71.3, 0, .8)
        if .955 < r:  # a drain
            B.box(iron, x + 22, y + 22, -1, x + 50, y + 50, .3, .6)
            for q in range(5):
                B.box(joint, x + 25, y + 25 + q * 5, .2, x + 47, y + 27 + q * 5, .4)
    for y in range(18, 882, 72):
        B.box(slabs[2], 782.7, y + .7, -4, 817.3, y + 71.3, 0, .8)
    for x0, y0, x1, y1 in crate_bays():
        for a in ((x0, y0, x1, y0 + 3), (x0, y1 - 3, x1, y1), (x0, y0, x0 + 3, y1), (x1 - 3, y0, x1, y1)):
            B.box(yellow, a[0], a[1], .02, a[2], a[3], .06)
    for a in ((230, 330, 1370, 333.4), (330, 567, 670, 570.4), (930, 567, 1270, 570.4)):
        B.box(yellow, a[0], a[1], .02, a[2], a[3], .06)
    paint = stencil('Yard paint', (.70, .69, .64), .8)
    for s, x, y, z in (('BLOCK C', 390, 432, 34), ('NO ENTRY', 1170, 432, 30), ('07', 350, 700, 30), ('12', 1250, 200, 30)):
        text(s, z, paint, floor(x, y))

    # crates: pine boards, iron corners
    planks = [wood('Pine', (.50, .345, .195)), wood('Pine, darker', (.41, .275, .15)), wood('Pine, paler', (.56, .40, .24))]
    for p in D['props']:
        x, y = p['pos']
        h, z = p['hw'] - .4, 36
        B.box(joint, x - h + 2, y - h + 2, .5, x + h - 2, y + h - 2, z - 1.5)
        for q in range(4):
            m = planks[int(dice(x + q, y, 8) * 3)]
            u = -h + q * h / 2
            B.box(m, x + u + .4, y - h + 1, z - 2.4, x + u + h / 2 - .4, y + h - 1, z - .6, .4)
            for sy in (-1, 1):
                B.on(m, Edge(Vector((x - h, -(y + sy * (h - 1)))), Vector((x + h, -(y + sy * (h - 1))))), 1, 2 * h - 1, -1 if sy > 0 else 0, .3 if sy > 0 else 1, 2 + q * 8, 9.4 + q * 8, .4)
            for sx in (-1, 1):
                B.box(m, x + sx * (h - 1.4), y - h + 1, 2 + q * 8, x + sx * (h - .4), y + h - 1, 9.4 + q * 8, .4)
        for sy in (-1, 1):
            B.box(planks[1], x - h, y + sy * h, z - 6, x + h, y + sy * (h - 2), z, .5)
            B.box(planks[1], x - h, y + sy * h, 0, x + h, y + sy * (h - 2), 6, .5)
            B.box(planks[1], x - h + .5, y + sy * (h - 7), z - .8, x + h - .5, y + sy * h, z + .8, .5)
        for sx in (-1, 1):
            B.box(planks[1], x + sx * h, y - h, 0, x + sx * (h - 6), y + h, 1, .4)
            for sy in (-1, 1):
                B.box(iron, x + sx * (h + .4), y + sy * (h + .4), z - 7, x + sx * (h - 6), y + sy * (h - 6), z + 1.2, .5)
                B.box(iron, x + sx * (h + .4), y + sy * (h + .4), 0, x + sx * (h - 3), y + sy * (h - 3), 7, .5)
        text(('FRAGILE', 'C-12', 'BLOCK C', 'MESS')[int(dice(x, y, 4) * 4)], 5.5, white, floor(x, y, z - .45))
    turret_mounts(iron, bare, red)
    beyond((.035, .037, .04), (1., .7, .4), bright=.0)
    world((.36, .46, .64), .6)
    key((.74, .85, 1.), 3.2, 2.4)
    return .4


# --- circuit: the arena is a board in the machine --------------------------------------------------------------------------------------

BOARD = (-460., -285., 2520., 1470.)  # the picture's place: x, y, width, height


def board():
    """The board's drawing: red the copper under the mask, green bare gold, blue the white print; and its live traces."""
    k = 8192 / BOARD[2]
    size = (8192, int(BOARD[3] * k))
    cop, gold, ink, live = (Image.new('L', size) for _ in range(4))
    dc, dg, di, dl = (ImageDraw.Draw(i) for i in (cop, gold, ink, live))
    px = lambda x, y: ((x - BOARD[0]) * k, (y - BOARD[1]) * k)
    rng = np.random.default_rng(12)
    font = lambda h: ImageFont.truetype(os.path.join(FONTS, 'Rajdhani-Bold.ttf'), int(h * k))

    def lane(path, d):
        """The path moved sideways by d, its 45 degree bends kept parallel."""
        p = np.array(path, float)
        t = np.diff(p, axis=0)
        t /= np.linalg.norm(t, axis=1)[:, None]
        n = np.c_[-t[:, 1], t[:, 0]]
        out = [p[0] + n[0] * d]
        for i in range(1, len(p) - 1):
            m = n[i - 1] + n[i]
            out.append(p[i] + m * d * 2 / (m @ m))
        return out + [p[-1] + n[-1] * d]

    def via(x, y, r=2.7):
        for d, q, v in ((dg, r, 255), (dg, r * .42, 0), (dc, r + .8, 255)):
            (a, b), w = px(x, y), q * k
            d.ellipse((a - w, b - w, a + w, b + w), fill=v)
    for _ in range(46):  # poured copper
        x, y, w, h = rng.integers(-12, 56) * 36, rng.integers(-7, 32) * 36, rng.integers(3, 11) * 36, rng.integers(2, 6) * 36
        c = 22
        dc.polygon([px(*q) for q in ((x + c, y), (x + w - c, y), (x + w, y + c), (x + w, y + h - c), (x + w - c, y + h), (x + c, y + h), (x, y + h - c), (x, y + c))], fill=70)
    for b in range(170):
        x, y = rng.integers(-12, 57) * 36. + 9, rng.integers(-7, 32) * 36. + 9
        d = np.array(((1, 0), (0, 1), (-1, 0), (0, -1))[rng.integers(4)], float)
        side = np.array((-d[1], d[0])) * rng.choice((-1, 1))
        path = [np.array((x, y))]
        for s in range(rng.integers(1, 4)):
            path.append(path[-1] + d * rng.integers(3, 12) * 24)
            path.append(path[-1] + (d + side * rng.choice((-1, 1))) * rng.integers(1, 5) * 18)
        path.append(path[-1] + d * rng.integers(2, 9) * 24)
        lanes = int(rng.integers(2, 10))
        for q in range(lanes):
            pts = lane(path, (q - (lanes - 1) / 2) * 5.2)
            line = [px(*p) for p in pts]
            dc.line(line, fill=0, width=int(4.4 * k), joint='curve')
            dc.line(line, fill=200, width=int(1.9 * k), joint='curve')
            for p in (pts[0], pts[-1]):
                via(*p, 2.3)
            if rng.random() < .10:
                dl.line(line, fill=255, width=int(1.5 * k), joint='curve')
    for _ in range(420):
        via(rng.uniform(-460, 2060), rng.uniform(-285, 1185), rng.choice((1.8, 2.4)))
    for pts, hole in LOOPS[:]:  # pads under the pins, a printed outline round each chip
        for i in range(len(pts)):
            e = Edge(pts[i - 1], pts[i])
            for s in np.arange(10, e.len - 6, 12):
                a, b = px(*e.world(s - 3.6, 4)), px(*e.world(s + 3.6, 17))
                r = (min(a[0], b[0]), min(a[1], b[1]), max(a[0], b[0]), max(a[1], b[1]))
                dg.rectangle(r, fill=255)
        q = [px(p.x, -p.y) for p in grown(pts, 21)]
        di.line(q + q[:1], fill=255, width=int(1.1 * k))
    for i, (x0, y0, x1, y1) in enumerate(crate_bays()):
        di.rectangle((*px(x0, y0), *px(x1, y1)), outline=255, width=int(1.4 * k))
        for p in D['props']:
            x, y = p['pos']
            if x0 < x < x1 and y0 < y < y1:
                for u in (-1, 1):
                    dg.rectangle((*px(x + min(u * 15, u * 31), y - 13), *px(x + max(u * 15, u * 31), y + 13)), fill=255)
        di.text(px((x0 + x1) / 2, y1 + 9 if y0 < 450 else y0 - 9), f'C{40 + i * 8}-C{47 + i * 8}', font=font(12), fill=255, anchor='mm')
    for s, x, y, h in (('A', 400, 450, 62), ('B', 1200, 450, 62), ('ARENA  REV 6.6', 400, 380, 17), ('VECTOR BUS  5V', 1200, 380, 17), ('TP1', 350, 706, 16), ('TP2', 1250, 194, 16), ('U7', 640, 330, 14), ('U9', 955, 575, 14)):
        di.text(px(x, y), s, font=font(h), fill=255, anchor='mm')
    out = []
    for name, im in (('copper', cop), ('gold', gold), ('ink', ink), ('live', live)):
        f = os.path.join(WORK, f'board_{name}.png')
        im.save(f)
        out.append(f)
    return out


def circuit():
    files = board()

    def deck(name, mask, copper, dim, wake):
        """The board itself: solder mask over copper, bare gold, white print, a few traces lit."""
        m = Mat(name, mask, .30, 0., spec=.5)
        sep = m.n('ShaderNodeMapping')
        sep.inputs['Location'].default_value = ((MID[0] - BOARD[0]) / BOARD[2], 1 - (MID[1] - BOARD[1]) / BOARD[3], 0)
        sep.inputs['Scale'].default_value = (1 / (BOARD[2] * U), 1 / (BOARD[3] * U), 1)
        m.link(m.coords(), sep.inputs[0])
        s = []
        for f in files:
            i = m.n('ShaderNodeTexImage')
            i.image = bpy.data.images.load(f, check_existing=True)
            i.image.colorspace_settings.name = 'Non-Color'
            i.extension = 'CLIP'
            m.link(sep.outputs[0], i.inputs[0])
            s.append(i.outputs[0])
        blot = ramp(m, noise(m, .5, 4.), .3, .7, 0, 1)
        c = mix(m, blot, tuple(v * .8 for v in mask), mask)
        c = mix(m, s[0], c, copper)
        c = mix(m, s[1], c, tuple(v * dim for v in (.93, .70, .30)))
        c = mix(m, s[2], c, tuple(v * dim for v in (.74, .80, .78)))
        m.link(c, 'Base Color')
        m.link(s[1], 'Metallic')
        m.link(ramp(m, noise(m, 6., 5.), .3, .7, .20, .40), 'Roughness')
        bump(m, (s[0], .5, .02))
        m.set('Emission Color', (*lin(CYAN), 1))
        m.link(ramp(m, s[3], 0, 1, 0, wake), 'Emission Strength')
        return m.m
    top, under = deck('Board', (.025, .125, .115), (.055, .245, .215), .95, .75), deck('Board, outside', (.014, .052, .050), (.022, .085, .078), .30, .35)
    B.box(top, -118, -18, -4, 1718, 918, 0)
    B.box(under, -4000, -3000, -24, 5600, 3900, -10)
    epoxy = Mat('Epoxy', (.060, .062, .068), .62, 0., spec=.4).grain(70., .22, .10).m
    smooth_ = Mat('Epoxy, polished', (.075, .078, .085), .38, 0.).m
    tin = Mat('Tin', (.72, .74, .77), .24, 1.).m
    alu = Mat('Aluminium', (.36, .40, .44), .34, .9).brushed(0, .08).m
    alu2 = Mat('Aluminium edge', (.62, .67, .72), .26, 1.).m
    gold = Mat('Gold', (.95, .70, .28), .22, 1.).m
    etch = Mat('Etched print', (.66, .69, .70), .8).m
    line, red = glow('Top line', CYAN, 1.5), glow('Red', RED, 14.)

    def fins(e):
        for s in np.arange(3, e.len - 2, 6.):
            B.on(alu, e, s - 1.1, s + 1.1, -2, 2.4, 8, 66, .5, alu2)
    big = [i for i, (p, h) in enumerate(LOOPS) if h or i == RIM]
    for i, (pts, hole) in enumerate(LOOPS):
        es = [Edge(pts[k - 1], pts[k]) for k in range(len(pts))]
        if i in big:  # the outer wall: a heat sink
            B.sweep(alu, pts, [(-2, -10), (-2, 68)])
            B.sweep(alu, pts, [(1.6, -10), (1.6, 6.5), (.8, 7.5), (-2, 7.5)])
            B.sweep(alu, pts, [(-2, 66.5), (1.6, 66.5), (1.6, 70), (.6, 71)])
            B.sweep(line, pts, [(.6, 71), (.5, 71.4), (-.7, 71.4), (-.8, 70)])
            for e in es:
                fins(e)
            continue
        B.sweep(epoxy, pts, [(-3.4, 2.5), (-1.6, 3.2), (-.3, 34)])
        B.sweep(epoxy, pts, [(-.3, 37), (-2.2, 69.4), (-3.2, 70.4)])
        B.sweep(tin, pts, [(-.3, 34), (-.3, 37)])
        B.sweep(line, pts, [(-3.2, 70.4), (-3.3, 70.8), (-4.5, 70.8), (-4.6, 70)])
        for e in es:
            for s in np.arange(10, e.len - 6, 12):
                B.on(tin, e, s - 2.6, s + 2.6, -1, 5.6, 33.6, 36.2, .5)
                B.on(tin, e, s - 2.6, s + 2.6, 3.4, 6.2, 1, 35.6, .7)
                B.on(tin, e, s - 2.6, s + 2.6, 4.2, 14.5, .1, 2, .5)
    rest = [l for i, l in enumerate(LOOPS) if i not in big]
    B.fill(alu, [LOOPS[i] for i in big], -.8, 70)
    B.fill(epoxy, rest, -4.6, 70)
    parts = ['VX-6600', 'ARENA CORE  6.6', 'BASTION 32K', 'WARDEN  8 MHz', 'VECTOR SYS', 'KX-90 GATE']
    for run, along in long_runs(3):
        a, b = cell(*run[0]), cell(*run[-1])
        cx, cy = (a[0] + b[2]) / 2, (a[1] + b[3]) / 2
        outer = cy < 10 or cy > 890 or cx < -90 or cx > 1690 or (len(run) < 5 and (cy < 170 or cy > 730) and (cx < 230 or cx > 1370))
        if outer:  # long fins, cut in lengths
            n = Vector((0, 1)) if along else Vector((1, 0))
            x0, y0, x1, y1 = a[0] + 6, a[1] + 6, b[2] - 6, b[3] - 6
            for q in range(5):
                o = q * 5.6
                for w in range(0, len(run), 3):
                    lo, hi = max(w * 36, 2), min((w + 3) * 36, len(run) * 36) - 8
                    if along:
                        B.box(alu, x0 + lo, y0 + o, 69, x0 + hi, y0 + o + 2, 80, .5, alu2)
                    else:
                        B.box(alu, x0 + o, y0 + lo, 69, x0 + o + 2, y0 + hi, 80, .5, alu2)
            continue
        s = parts[int(dice(cx, cy, 5) * len(parts))] if len(run) > 6 else 'U%d' % (10 + int(dice(cx, cy, 6) * 80))
        text(s, 13 if len(run) > 6 else 11, etch, floor(cx, cy, 70.15, 0 if along else 90))
        if len(run) > 6:
            for sgn in (-1, 1):
                o = len(run) * 18 - 60
                p = (cx + sgn * o, cy) if along else (cx, cy + sgn * o)
                text('%02d%02d' % (16 + int(dice(cx, cy, 8) * 9), 1 + int(dice(cx, cy, 9) * 51)), 9, etch, floor(*p, 70.15, 0 if along else 90))
            p = (a[0] + 14, a[1] + 18) if along else (a[0] + 18, a[1] + 14)
            B.lathe(smooth_, at(*p, 70.1), (0, 0, 1), [(5, 0), (4.6, .3), (.01, .3)], 24)
    for y in np.arange(24, 880, 13.):  # the seam between the cells: an edge connector's gold fingers
        B.box(gold, 785, y, -1, 798.4, y + 8.6, .5, .4)
        B.box(gold, 801.6, y, -1, 815, y + 8.6, .5, .4)

    # crates: tantalum capacitors
    body, band = Mat('Capacitor', (.90, .56, .10), .42, 0., coat=.25).grain(60., .10, .08).m, Mat('Capacitor band', (.26, .12, .04), .5).m
    for p in D['props']:
        x, y = p['pos']
        h = p['hw']
        B.box(body, x - h, y - h + 2, 3, x + h, y + h - 2, 35, 2.2)
        B.box(band, x - h + 1.4, y - h + 1.8, 4.5, x - h + 9, y + h - 1.8, 35.25, 1.2)
        for u in (-1, 1):
            B.box(tin, x + u * (h - 1), y - 12, 0, x + u * (h + 2.2), y + 12, 20, .7)
            B.box(tin, x + u * (h - 6), y - 12, 0, x + u * (h + 7), y + 12, 1.8, .5)
        text(('107', '476', '227')[int(dice(x, y, 4) * 3)], 11, band, floor(x + 4, y - 6, 35.05))
        text('16V', 9, band, floor(x + 4, y + 8, 35.05))
    # outside: bigger parts in the dark
    can, sleeve = Mat('Can', (.62, .65, .69), .3, 1.).m, Mat('Sleeve', (.035, .055, .13), .35).m
    rng = np.random.default_rng(5)
    for k in range(120):
        x, y = rng.uniform(-900, 2500), rng.uniform(-700, 1500)
        if -190 < x < 1790 and -100 < y < 1010:
            continue
        r = rng.random()
        if r < .45:
            q = rng.uniform(22, 48)
            B.lathe(sleeve, at(x, y, -10), (0, 0, 1), [(q, 0), (q, q * 1.7), (q * .94, q * 1.78)], 32)
            B.lathe(can, at(x, y, -10), (0, 0, 1), [(q * .94, q * 1.78), (q * .8, q * 1.75), (.01, q * 1.75)], 32)
        else:
            w, d = rng.integers(2, 6) * 24, rng.integers(2, 5) * 24
            B.box(epoxy, x - w, y - d, -8, x + w, y + d, 14, 2)
            for u in np.arange(-w + 8, w - 4, 12):
                B.box(tin, x + u - 2.6, y - d - 9, -10, x + u + 2.6, y + d + 9, -4, .6)
    turret_mounts(alu, alu2, red)
    world((.40, .52, .60), .55)
    key((1., .96, .90), 5.4, 3.)
    return .15


# --- glass: walls you can see through ----------------------------------------------------------------------------------------------------

def glass():
    steel_, edge = painted('Kerb', (.10, .13, .155), .34, .6, .06, (.32, .38, .42)), Mat('Bare edge', (.50, .58, .64), .28, 1.).m
    line, soft = glow('Glass edge', CYAN, 3.2), glow('Glass seam', CYAN, .9)
    red = glow('Red', RED, 14.)

    def pane(name, tint, light, amount, bars):
        """Glass with faint scan lines running in it."""
        m = clear(name, tint, .05, amount, .35)
        t = m.node_tree
        out = next(n for n in t.nodes if n.type == 'OUTPUT_MATERIAL')
        was = out.inputs[0].links[0].from_socket
        add, em, geo, sep, pp, lt, mul = (t.nodes.new('ShaderNode' + n) for n in ('AddShader', 'Emission', 'NewGeometry', 'SeparateXYZ', 'Math', 'Math', 'Math'))
        t.links.new(geo.outputs['Position'], sep.inputs[0])
        pp.operation, pp.inputs[1].default_value = 'PINGPONG', bars * U / 2
        t.links.new(sep.outputs[2], pp.inputs[0])
        lt.operation, lt.inputs[1].default_value = 'LESS_THAN', .018
        t.links.new(pp.outputs[0], lt.inputs[0])
        mul.operation, mul.inputs[1].default_value, mul.inputs[2].default_value = 'MULTIPLY_ADD', light * 2.4, light
        t.links.new(lt.outputs[0], mul.inputs[0])
        em.inputs[0].default_value = (*lin(tint if tint != (1, 1, 1) else CYAN), 1)
        t.links.new(mul.outputs[0], em.inputs[1])
        t.links.new(was, add.inputs[0])
        t.links.new(em.outputs[0], add.inputs[1])
        t.links.new(add.outputs[0], out.inputs[0])
        m.cycles.emission_sampling = 'NONE'
        return m
    side, top = pane('Glass wall', (.66, .95, 1.), .011, .90, 5.), pane('Glass top', (.62, .94, 1.), .040, .82, 5000.)
    for pts, hole in LOOPS:
        B.sweep(steel_, pts, [(1.2, -10), (1.2, 9.4), (.4, 10.4), (-1.8, 10.4)])
        B.sweep(line, pts, [(1.25, 5.2), (1.5, 5.2), (1.5, 6.4), (1.25, 6.4)])
        B.sweep(side, pts, [(-2, 10.4), (-2, 71)])
        B.sweep(line, pts, [(-1.5, 70), (-1.5, 71.4), (-2.9, 71.4), (-2.9, 70)], True)
        for p, q in zip(pts, pts[1:] + pts[:1]):
            e = Edge(p, q)
            B.on(line, e, 1.4, 2.4, -2.5, -1.7, 10.4, 70.4)
            for s, l in e.modules(72.)[1:]:
                B.on(edge, e, s - .7, s + .7, -2.4, -1., 10.4, 70, .3)
    B.fill(steel_, LOOPS, -1.8, 10.4)
    B.fill(top, LOOPS, -2.4, 70.8)
    for run, along in long_runs(3):  # light bars lying in the kerb
        a, b = cell(*run[0]), cell(*run[-1])
        if along:
            B.box(soft, a[0] + 14, a[1] + 17, 10, b[2] - 14, a[1] + 19, 11)
        else:
            B.box(soft, a[0] + 17, a[1] + 14, 10, a[0] + 19, b[3] - 14, 11)
    mirror = [Mat('Black glass', c, r, 0., coat=.6).m for c, r in (((.030, .042, .058), .10), ((.045, .062, .082), .13), ((.020, .028, .040), .08))]
    B.box(glow('Floor grid', CYAN, .42), -100, 0, -3, 1700, 900, -1.2)
    for x, y in TILES:
        r = dice(x, y)
        B.box(mirror[1 if r < .25 else 2 if r < .5 else 0], x + .55, y + .55, -4, x + 71.45, y + 71.45, 0, .5)
    for y in range(18, 882, 72):
        B.box(mirror[2], 783, y + .55, -4, 817, y + 71.45, 0, .5)
    dot = glow('Floor dot', CYAN, 1.8)
    for x, y in TILES:
        B.box(dot, x + 35.2, y + 35.2, 0, x + 36.8, y + 36.8, .12)
    for s, x, y, z in (('A', 400, 450, 60), ('B', 1200, 450, 60)):
        text(s, z, glow('Floor letter ' + s, CYAN, .5), floor(x, y))

    # crates: gold glass round a core
    hold, core, frame = pane('Gold glass', (1., .80, .36), .05, .84, 6.), glow('Crate core', (1., .62, .16), 4.), glow('Crate frame', GOLD, 2.6)
    for p in D['props']:
        x, y = p['pos']
        h, z = p['hw'], 36
        B.box(hold, x - h + .8, y - h + .8, 1, x + h - .8, y + h - .8, z - .8)
        for u in (-1, 1):
            for v in (-1, 1):
                for a in ((x + u * h, y + v * h, 0, x + u * (h - 1.6), y + v * (h - 1.6), z), (x - h, y + v * h, z / 2 + u * z / 2, x + h, y + v * (h - 1.4), z / 2 + u * (z / 2 - 1.4)),
                          (x + v * h, y - h, z / 2 + u * z / 2, x + v * (h - 1.4), y + h, z / 2 + u * (z / 2 - 1.4))):
                    B.box(frame, *a, .3)
        B.box(steel_, x - 12, y - 12, 1, x + 12, y + 12, 7, 1.4, edge)
        B.box(core, x - 7, y - 7, 11, x + 7, y + 7, 25, 2.5)
    turret_mounts(steel_, edge, red)
    beyond((.02, .026, .035), CYAN, bright=.4)
    world((.30, .44, .62), .45)
    key((.84, .93, 1.), 4.6, 3.2)
    return .3
