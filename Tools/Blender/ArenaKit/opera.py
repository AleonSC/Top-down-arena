"""The Duelist's opera kit for the game's 3D view (Assets/Scripts/Game/Views/Arena/OperaArena.cs): velvet in deep folds, boxes and who watches from them,
gilt columns, footlights, the fly floor on the walls' tops, stage boards with traps, costume trunks for crates, each baked in Blender from the mockup's
own theatre (../ArenaMockup/theatre.py), all on one picture (bake.py).
Usage: ../.venv/bin/python opera.py [out file]     (../build.sh opera runs it; about 3 minutes)

What stands out from a wall (a box's parapet, a footlight, the cornice) is a piece of its own, so the game can put it where it belongs. What gives light
(a box's inside, footlights, a stage lamp's lens) is a cut-out, so the game can keep it bright where the wall is dark."""
import math
import bpy
from bake import B, CUT, M, PAINT, above, file, front, kit, light, look
from chapel import ringed
from kit import Mat
from materials import mix, painted, ramp, stencil
from mathutils import Vector
from solids import Edge, W
from theatre import (PARAPET, arch, audience, box_wall, coil, curtain, footlight, grid, grimace, house, pelmet, pillar, planks, sandbags, stage, tape, trap,
                     trunk, turned, velvet)
from wax import around, blob, on_face, on_top

X, Y = 800., 450.     # where everything is built: Blender's own middle


def hot(name, middle, rim, power):
    """White hot in the middle, its own colour at the rim."""
    q = Mat(name, (0, 0, 0), .3)
    f = q.n('ShaderNodeLayerWeight')
    f.inputs[0].default_value = .5
    q.link(mix(q, ramp(q, f.outputs['Facing'], .25, .95, 0, 1), middle, rim), 'Emission Color')
    return q.set('Emission Strength', power).m


m = house()
# (daylight from everywhere flattens gilt and velvet: worn into its hollows, and deeper)
m.gold = painted('Gilt, worn', (.90, .62, .20), .34, .5, .34, (.30, .15, .045))
m.crimson, m.wine = velvet('Crimson velvet, deep', (.50, .015, .018)), velvet('Wine velvet, deep', (.25, .010, .020))
m.bulb = hot('Footlight', (1., .97, .90), (1., .66, .36), 1.)
paint = Mat('Paint', (0, 0, 0), 1.)
paint.set('Emission Color', (1, 1, 1, 1)).set('Emission Strength', 1.)


def wall_of(k=0):
    """Three panels' length of wall; the middle one is the piece, from s = M. `k`: a place of its own, so no two share their folds or their dirt."""
    y = Y + k * 200.
    return Edge(Vector((X - M, -y)), Vector((X + 2 * M, -y)))


def band(mat, e, profile):
    """A moulding along the wall: profile [(out, up)], bottom to top."""
    for (d0, z0), (d1, z1) in zip(profile, profile[1:]):
        B.put(mat, [e.at(0, d0, z0), e.at(3 * M, d0, z0), e.at(3 * M, d1, z1), e.at(0, d1, z1)], [(0, 1, 2, 3)])


def shell(e, up=True):
    """The plinth and the gilt cornice along it. `up`: carried on past its top, so no sky shows at the picture's edge."""
    B.on(m.wine, e, 0, 3 * M, -9, -4.2, -2, 72)
    band(m.dark, e, [(2.2, -10), (2.2, 4.4)])
    band(m.gold, e, [(2.2, 4.4), (2.7, 4.8), (2.7, 6.4), (2.1, 7.), (-4.2, 7.)])
    band(m.gold, e, [(-4.2, 63.6), (2.6, 63.6), (3.4, 64.6), (3.4, 65.8), (2.6, 66.8)])
    band(m.cream, e, [(2.6, 66.8), (3.2, 68), (4.2, 69)])
    band(m.gold, e, [(4.2, 69), (4.6, 69.6), (4.6, 71), (3.8, 72), (1.6, 72), (1.4, 71.2), (-6, 71.2)])
    if up:
        B.on(m.gold, e, 0, 3 * M, -2, 3.6, 72, 80)


def lamp(at, power, color, soft=.12):
    d = bpy.data.lights.new('Lamp', 'POINT')
    d.energy, d.color, d.shadow_soft_size = power, color, soft
    o = bpy.data.objects.new('Lamp', d)
    o.location = at
    bpy.context.scene.collection.objects.link(o)


# --- the walls --------------------------------------------------------------------------------------------------------------------------------

def drape(k):
    """Velvet from the cornice to the plinth, looped along the top."""
    e = wall_of(k)
    shell(e)
    curtain(m, e, 0, 3 * M)
    for q in range(3):
        pelmet(m, on_face(e, 0, 0), q * M, (q + 1) * M)
    return lambda: front(e, 1.5 * M, M / 2, M, M)


def box():
    """A box's wall, its arch empty: who sits in it, and the parapet, are pieces of their own."""
    e = wall_of(5)
    shell(e)
    for q in range(3):
        box_wall(m, e, q * M, (q + 1) * M, (q + .5) * M, 63.6)
        B.put(m.gloom, [on_face(e, (q + .5) * M)(u, v, -3.) for u, v in arch(42, 20, 34)], [tuple(range(17))])
    return lambda: front(e, 1.5 * M, M / 2, M, M)


def foot():
    e = wall_of(6)
    shell(e)
    curtain(m, e, 0, 3 * M)
    return lambda: front(e, 1.5 * M, 3.5, M, 7)


def cornice():
    e = wall_of(7)
    shell(e)
    curtain(m, e, 0, 3 * M)
    return lambda: front(e, 1.5 * M, 67.5, M, 9)


def cope():
    """The cornice from above: from its edge, 4.6 out, to 2 in."""
    e = wall_of(8)
    shell(e, up=False)
    B.on(m.gold, e, 0, 3 * M, -3, 8, 64, 69)

    def aim():
        look(W(X + M / 2, Y + 8 * 200. + 1.3, 160), (0, 0, -1), (0, 1, 0))
        light((.5, .35, -1.1))
    return aim


# --- what's on them ---------------------------------------------------------------------------------------------------------------------------

def watchers(k):
    """A box's inside, by its own small lamp."""
    e, q = wall_of(), (2, 3, 25)[k]
    audience(m, e, 1.5 * M, X + q * 13, Y + q * 7)
    lamp(e.at(1.5 * M, 7, 47), 20., (1., .60, .32))
    lamp(e.at(1.5 * M, 9, 30), 7., (1., .70, .44))
    return lambda: front(e, 1.5 * M, 37.5, 42, 35)


def rail():
    """A box's parapet unrolled: the game bends it."""
    e = wall_of()
    prof = [(r * .74 - 14, z) for r, z in PARAPET]
    for i, mat in enumerate((m.gold,) * 4 + (m.cream,) * 2 + (m.gold,) * 2 + (m.wine,)):
        band(mat, e, prof[i:i + 2])
    B.on(m.wine, e, 0, 3 * M, -3, 2.4, 29, 36)  # (past its edges, so no sky shows there)
    B.on(m.gold, e, 0, 3 * M, -6, -.4, 6, 14.7)
    for i in range(-4, 13):
        blob(m.gold, on_face(e, 1.5 * M + (i - 4) * 6.75, 22.6), (0, 0, 2.2), (1.9, 2.3, 1.2), 0, 8, 4, 0)
    return lambda: front(e, 1.5 * M, 21.9, 54, 14.6)


def faces():
    """The laughing mask and the weeping one, in gilt."""
    e = wall_of()
    for f in (-1, 1):
        grimace(m, turned(on_face(e, 0, 0), -9 * f, 1.5 * M + 12 * f, 36 - 3 * f), 9.6, f < 0)
    return lambda: front(e, 1.5 * M, 34, 46, 34)


def gilt():
    e = wall_of()
    pillar(m, e, 1.5 * M)
    return lambda: front(e, 1.5 * M, 35, 11, 57)


def shell_of():
    """A footlight as you see it from the house: its shell, white hot where its bulb shines through and over its edge."""
    e = wall_of()
    footlight(m, e, 1.5 * M)
    blob(m.bulb, on_face(e, 1.5 * M, 6.9), (0, 0, 8.6), (2.5, 2.7, 1.), 0, 14, 7, 0)
    lamp(e.at(1.5 * M, 11.5, 11.), 9., (1., .74, .50), .1)
    return lambda: front(e, 1.5 * M, 4.6, 11, 11)


# --- tops, rim, floor -------------------------------------------------------------------------------------------------------------------------

def fly(k, rope=False, on=None):
    """A square of the fly floor, 36 a side, its boards along x; two ropes laid on it; a coil or sandbags."""
    x, y = X + k * 160., Y
    B.box(m.dark, x - 60, y - 60, 60, x + 100, y + 100, 70.4)
    for j in (-1, 0, 1):
        for i in (-1, 0, 1):
            planks(m.fly['x'], x + i * 36 + .01, y + j * 36, x + i * 36 + 36, y + j * 36 + 36, 'x')
    if rope:
        for v in (9, 12.4):
            B.tube(m.rope, [W(x - 40, y + v, 73.2), W(x + 80, y + v, 73.2)], .85, 7)
    if on == 'coil':
        coil(m.rope, x + 18, y + 24)
    elif on:
        sandbags(m, x + 18, y + 24, 'x')

    def aim():
        look(W(x + 18, y + 18, 160), (0, 0, -1), (0, 1, 0))
        light((.5, .35, -1.1))
    return aim


def railing():
    """The rim's iron rails, a panel long, a post at each end of it."""
    e = wall_of()
    for z in (78, 86):
        B.tube(paint.m, [W(X - M, Y, z), W(X + 2 * M, Y, z)], .9, 7)
    for k in range(-1, 3):
        B.tube(paint.m, [W(X + k * M, Y, 71), W(X + k * M, Y, 88)], 1.3, 7)
    return lambda: front(e, 1.5 * M, 80, M, 16)


def lens():
    """A stage lamp's glass."""
    e = wall_of()
    B.lathe(m.iron, e.at(1.5 * M, 0, 40), e.n.to_3d(), [(4.4, 0), (4.6, 2), (5.4, 2), (5.4, 0)], 28)
    B.lathe(hot('Lens', (1., .84, .58), (.72, .42, .16), .9), e.at(1.5 * M, 0, 40), e.n.to_3d(), [(4.6, .6), (3., 1.4), (.01, 1.8)], 24)
    return lambda: front(e, 1.5 * M, 40, 12, 12)


def boards(k, on=None):
    x, y = X + k * 360., Y + 288. * k
    B.box(m.dark, x - 80, y - 80, -4, x + 152, y + 152, -.5)
    for j in (-1, 0, 1):
        for i in (-1, 0, 1):
            stage(m, x + i * 72, y + j * 72)
    if on == 'trap':
        trap(m, x, y)
    elif on == 'tape':
        tape(m.worn, x + 26 + 12 * (k % 3), y + 40 - 14 * (k % 2))
    return lambda: above(x + 36, y + 36, M, M)


def chalk():
    """The ring in the middle of the stage."""
    b = stencil('Chalk', (0, 0, 0), .62)
    n = next(n for n in b.node_tree.nodes if n.type == 'BSDF_PRINCIPLED')
    n.inputs['Emission Color'].default_value, n.inputs['Emission Strength'].default_value = (1, 1, 1, 1), 1.
    ringed(b, on_top(X, Y, 0), 104, 106.6, .1, 96)
    return lambda: above(X, Y, 216, 216)


def pool():
    """The follow spot's light on the floor: even, soft at its edge."""
    q = Mat('Pool', (0, 0, 0), 1.)
    q.set('Emission Color', (1, 1, 1, 1))
    away = q.n('ShaderNodeVectorMath', operation='LENGTH')
    q.link(q.coords(), away.inputs[0])
    far = q.n('ShaderNodeMapRange', interpolation_type='SMOOTHSTEP')
    for i, v in enumerate((4.4, 5.35, 1., 0.)):
        far.inputs[i + 1].default_value = v
    q.link(away.outputs['Value'], far.inputs[0])
    q.link(far.outputs[0], 'Emission Strength')
    B.put(q.m, [W(X + u, Y + v, 0) for u, v in ((-130, 130), (130, 130), (130, -130), (-130, -130))], [(0, 1, 2, 3)])
    return lambda: above(X, Y, 216, 216)


# --- crates -----------------------------------------------------------------------------------------------------------------------------------

TRUNK, CASE, HIGH, DEEP = 22., 24., 31., 34.


def lid_of(k):
    trunk(m, X, Y, TRUNK, k, (None, .3, None)[k])
    B.box(m.dark, X - 30, Y - 30, 0, X + 30, Y + 30, 20)
    return lambda: above(X, Y, 2 * TRUNK, 2 * TRUNK)


def side_of(k):
    e = next(e for e in trunk(m, X, Y, TRUNK, k) if e.faces_you)
    B.on(m.dark, e, -8, e.len + 8, -8, -5, -3, 40)
    return lambda: front(e, e.len / 2, HIGH / 2, 2 * TRUNK, HIGH)


def case():
    """A heavy crate's: the strongbox the house's takings travel in, black iron in gilt bands."""
    h = CASE - 1.
    pts, sides = around(X, Y, h)
    B.box(m.iron, X - h + 1.2, Y - h + 1.2, 0, X + h - 1.2, Y + h - 1.2, 33., 1.2)
    for e in sides:
        for z0, z1 in ((0, 4.6), (14.6, 18.2), (28.4, 33.)):
            B.on(m.brass, e, .4, 2 * h - .4, -2, .2, z0, z1, .5)
        for s in (0, 2 * h - 5):
            B.on(m.gold, e, s, s + 5, -2.2, .7, 0, 33.4, .7)
        for z in (2.3, 16.4, 30.7):
            for k in range(1, 8):
                if abs(k - 4) > .5 or z != 16.4:
                    B.lathe(m.gold, e.at(k * h / 4, .2, z), e.n.to_3d(), [(1.1, 0), (.9, .6), (.01, .8)], 9)
        q = on_face(e, h, 16.4)  # the lock: the laughing mask
        B.lathe(m.gold, q(0, 0, 0), e.n.to_3d(), [(6.6, 0), (6.6, .7), (5.8, 1.1), (.01, 1.1)], 28)
        grimace_small(q)
    return sides


def grimace_small(q):
    blob(m.gold, q, (0, 0, .6), (3.8, 4.7, 2.2), 0, 16, 6, 0)
    for s in (-1, 1):
        B.put(m.void, [q(s * 1.6 + .9 * math.cos(a), 1.2 + .55 * math.sin(a), 2.75) for a in (2 * math.pi * k / 10 for k in range(10))], [tuple(range(10))])
    grid(m.void, [[q(-2 + .5 * k, -1.7 - .9 * (1 - (k / 4 - 1) ** 2), 2.7) for k in range(9)], [q(-2 + .5 * k, -1.75 - 1.9 * (1 - (k / 4 - 1) ** 2), 2.7) for k in range(9)]])


def case_lid():
    case()
    B.box(m.dark, X - 32, Y - 32, 0, X + 32, Y + 32, 20)
    for u in (-14, 0, 14):
        B.box(m.brass, X + u - 1.8, Y - CASE + 1, 32, X + u + 1.8, Y + CASE - 1, 33.8, .5)
        for v in (-18, -9, 9, 18):
            B.lathe(m.gold, W(X + u, Y + v, 33.7), (0, 0, 1), [(1.1, 0), (.9, .6), (.01, .8)], 9)
    for x0, y0, x1, y1 in ((-24, -24, 24, -20), (-24, 20, 24, 24), (-24, -20, -20, 20), (20, -20, 24, 20)):
        B.box(m.gold, X + x0 + 1, Y + y0 + (1 if y0 < 0 else -1), 31, X + x1 - 1, Y + y1 + (1 if y0 < 0 else -1) * (1 if y1 - y0 < 10 else 0), 34, .6)
    return lambda: above(X, Y, 2 * CASE, 2 * CASE)


def case_side():
    e = next(e for e in case() if e.faces_you)
    B.on(m.dark, e, -8, e.len + 8, -8, -5, -3, 42)
    return lambda: front(e, e.len / 2, DEEP / 2, 2 * CASE, DEEP)


# name: how it's built, its size in units, pixels a unit, its kind (0: a picture)
PIECES = {'box': (box, M, M, 4, 0), 'foot': (foot, M, 7, 5, 0), 'cornice': (cornice, M, 9, 5, 0), 'cope': (cope, M, 6.6, 5, 0), 'parapet': (rail, 54, 14.6, 5, 0),
          'faces': (faces, 46, 34, 6, CUT), 'column': (gilt, 11, 57, 6, CUT), 'footlight': (shell_of, 11, 11, 10, CUT), 'lens': (lens, 12, 12, 7, CUT),
          'railing': (railing, M, 16, 6, PAINT), 'ring': (chalk, 216, 216, 3, PAINT), 'pool': (pool, 216, 216, 1, PAINT),
          'coil': (lambda: fly(6, True, 'coil'), 36, 36, 6, 0), 'casetop': (case_lid, 2 * CASE, 2 * CASE, 6, 0), 'caseside': (case_side, 2 * CASE, DEEP, 6, 0)}
for i in range(3):
    PIECES['drape%d' % i] = (lambda i=i: drape(i), M, M, 5, 0)
    PIECES['watchers%d' % i] = (lambda i=i: watchers(i), 42, 35, 6, CUT)
    PIECES['tape%d' % i] = (lambda i=i: boards(8 + i, 'tape'), M, M, 4, 0)
    PIECES['trunktop%d' % i] = (lambda i=i: lid_of(i), 2 * TRUNK, 2 * TRUNK, 6, 0)
    PIECES['trunkside%d' % i] = (lambda i=i: side_of(i), 2 * TRUNK, HIGH, 6, 0)
for i in range(4):
    PIECES['fly%d' % i] = (lambda i=i: fly(i), 36, 36, 5, 0)
for i in range(2):
    PIECES['ropes%d' % i] = (lambda i=i: fly(4 + i, True), 36, 36, 5, 0)
    PIECES['bags%d' % i] = (lambda i=i: fly(7 + i, True, 'bags'), 36, 36, 6, 0)
    PIECES['trap%d' % i] = (lambda i=i: boards(11 + i, 'trap'), M, M, 4, 0)
for i in range(8):
    PIECES['boards%d' % i] = (lambda i=i: boards(i), M, M, 4, 0)

kit(PIECES, file('Opera'))
