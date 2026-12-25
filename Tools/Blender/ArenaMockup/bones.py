"""What the Lich's looks are made of: skulls, long bones, vertebrae and the shrouded dead, sculpted once as distance fields (../WardenLineup/clay.py) and
stood wherever they're wanted as copies of one mesh; ribs, soul flames, moss. Used by the mockup's looks (lich_looks.py).
A sculpted piece's own frame, in units: x right, y up, z out towards you, its middle at 0."""
import math, os, sys
HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, os.path.join(HERE, '..', 'WardenLineup'))
import bpy
import numpy as np
from clay import cap, cut, ell, melt, mesh, noise as lumps, smin, sph, tor
from kit import Mat
from materials import bump, mix, noise, ramp
from mathutils import Matrix
from solids import B, U, W

SOUL, PALE = (.30, 1., .62), (.80, 1., .90)  # his soul fire, its heart


# --- sculpting, and copies ----------------------------------------------------------------------------------------------------------------

class Model:
    """A mesh stood in many places: parts [(material, points in units, faces, how dark each point is or None)]."""
    def __init__(self, name, *parts):
        self.me = me = bpy.data.meshes.new(name)
        P = np.concatenate([p[1] for p in parts])
        at, faces, which = 0, [], []
        for k, (mat, pts, fs, _) in enumerate(parts):
            me.materials.append(mat)
            faces += [tuple(int(i) + at for i in f) for f in fs]
            which += [k] * len(fs)
            at += len(pts)
        me.from_pydata((P * U).tolist(), [], faces)
        me.polygons.foreach_set('material_index', which)
        a = me.attributes.new('Dark', 'FLOAT', 'POINT')
        a.data.foreach_set('value', np.concatenate([np.zeros(len(p[1])) if p[3] is None else p[3] for p in parts]).astype(np.float32))
        me.shade_smooth()
        me.set_sharp_from_angle(angle=math.radians(62))

    def put(self, M, size=1.):
        o = bpy.data.objects.new(self.me.name, self.me)
        o.matrix_world = M @ (Matrix.Diagonal((*size, 1)) if isinstance(size, tuple) else Matrix.Scale(size, 4))
        bpy.context.scene.collection.objects.link(o)
        return o


def sculpt(mat, f, grain, box, dark=None):
    """A part for Model: the surface of the distance field f."""
    q = mesh(f, grain, box)
    P = np.asarray(q.P, np.float32)
    return mat, P, np.asarray(q.T), None if dark is None else np.clip(dark(P), 0, 1)


def turned(x=0., y=0., z=0.):
    """Turned about its own axes (degrees): z in its plane, y left and right, x nodding."""
    r = lambda a, k: Matrix.Rotation(math.radians(a), 4, k)
    return r(z, 'Z') @ r(y, 'Y') @ r(x, 'X')


def standing(x, y, z, turn=0.):
    """A frame on level ground: upright, facing the camera's side, turned (degrees) about the vertical."""
    return Matrix.Translation(W(x, y, z)) @ Matrix.Rotation(math.radians(turn), 4, 'Z') @ Matrix(((1, 0, 0, 0), (0, 0, -1, 0), (0, 1, 0, 0), (0, 0, 0, 1)))


def lying(x, y, z, turn=0.):
    """A frame on level ground, on its back."""
    return Matrix.Translation(W(x, y, z)) @ Matrix.Rotation(math.radians(turn), 4, 'Z')


# --- materials --------------------------------------------------------------------------------------------------------------------------------

def old_bone(name, color, stain=.5, rough=.62):
    """Bone gone brown in its hollows (a sculpted piece's Dark), each piece its own tone."""
    m = Mat(name, color, rough, 0., spec=.35)
    own = m.n('ShaderNodeObjectInfo').outputs['Random']
    dirt = tuple(v * k for v, k in zip(color, (.42, .36, .30)))
    c = mix(m, own, tuple(v * .80 for v in color), tuple(min(1, v * 1.10) for v in color))
    c = mix(m, ramp(m, noise(m, 3.1, 6., .66), .44, .72, 0, .75 * stain), c, dirt)
    d = m.n('ShaderNodeAttribute', attribute_name='Dark')
    m.link(mix(m, d.outputs[2], c, tuple(v * .10 for v in color)), 'Base Color')
    bump(m, (noise(m, 9., 5., .7), .22, .008))
    return m.m


def mossy(name, color, moss=(.115, .165, .075), much=.5, stain=.45, rough=.85):
    """Stone with moss in patches, thickest where it faces up."""
    m = Mat(name, color, rough, 0., spec=.3)
    big, mid, fine = noise(m, .55, 5., .62, .4), noise(m, 3.2, 6., .68), noise(m, 30., 4., .7)
    c = mix(m, ramp(m, big, .32, .68, 0, 1), tuple(v * (1 - .42 * stain) for v in color), tuple(min(1, v * 1.14) for v in color))
    c = mix(m, ramp(m, mid, .54, .74, 0, .5 * stain), c, tuple(v * .5 for v in color))
    up = m.n('ShaderNodeSeparateXYZ')
    m.link(m.n('ShaderNodeNewGeometry').outputs['Normal'], up.inputs[0])
    lean = m.n('ShaderNodeMath', operation='MULTIPLY_ADD')
    m.link(up.outputs[2], lean.inputs[0])
    lean.inputs[1].default_value = .10
    m.link(noise(m, 1.5, 7., .72), lean.inputs[2])
    k = ramp(m, lean.outputs[0], .70 - .20 * much, .76 - .18 * much, 0, 1)
    green = mix(m, ramp(m, fine, .3, .7, 0, 1), tuple(v * .5 for v in moss), tuple(v * 1.3 for v in moss))
    m.link(mix(m, k, c, green), 'Base Color')
    bump(m, (mid, .35, .02), (fine, .25, .010), (k, .45, .018))
    return m.m


def soul_fire(name='Soul fire', power=9.):
    """His flame: pale at its foot, green at its tip."""
    m = Mat(name, (0, 0, 0), 1., spec=0.)
    z = m.n('ShaderNodeSeparateXYZ')
    m.link(m.coords('Generated'), z.inputs[0])
    m.link(mix(m, ramp(m, z.outputs[1], .10, .62, 0, 1), PALE, SOUL), 'Emission Color')
    m.set('Emission Strength', power)
    return m.m


# --- the pieces --------------------------------------------------------------------------------------------------------------------------------

def skull_field(jaw=True, broken=False):
    def f(P):
        P = P.copy()
        side = P[:, 0].copy()
        P[:, 0] = np.abs(P[:, 0])  # (one half, mirrored)
        d = ell(P, (0, 2.3, -1.3), (4.15, 4.0, 5.1))
        d = smin(d, ell(P, (0, 1.5, 1.5), (3.35, 2.7, 2.35)), .9)
        d = smin(d, ell(P, (0, -2.5, 1.7), (2.05, 2.0, 2.3)), .8)
        d = smin(d, ell(P, (2.75, -1.15, 2.15), (1.15, .85, 1.0)), .55)
        d = smin(d, cap(P, (3.1, -1.1, 1.8), (4.0, -.5, -1.6), .42), .3)
        d = cut(d, ell(P, (4.75, .55, 1.1), (1.15, 1.9, 1.9)), .5)
        d = smin(d, cap(P, (.55, 1.0, 3.55), (3.0, .75, 2.55), .52), .45)
        d = cut(d, ell(P, (1.72, -.25, 3.9), (1.28, 1.18, 2.5)), .28)
        d = cut(d, melt(.2, cap(P, (.10, -1.1, 4.2), (.52, -2.15, 3.6), .22, .42), cap(P, (.10, -1.1, 3.2), (.52, -2.15, 2.8), .2, .4)), .12)
        teeth = np.minimum.reduce([cap(P, (x, -3.5, z), (x * 1.03, -4.75, z + .05), .36, .30) for x, z in ((.36, 3.75), (1.05, 3.55), (1.65, 3.05), (2.05, 2.35))])
        d = smin(d, teeth, .12)
        if jaw:
            low = melt(.5, cap(P, (3.55, -1.6, -.9), (3.05, -4.9, .1), .55, .72), cap(P, (3.05, -4.9, .1), (1.55, -6.55, 2.7), .72, .82), cap(P, (1.55, -6.55, 2.7), (0, -6.75, 3.35), .82, .9))
            teeth = np.minimum.reduce([cap(P, (x, -5.15, z), (x, -6.2, z - .05), .30, .36) for x, z in ((.33, 3.6), (.98, 3.42), (1.55, 2.95), (1.95, 2.25))])
            d = np.minimum(d, smin(low, teeth, .15))
        if broken:
            hole = np.stack([side - 1.7, P[:, 1] - 4.7, P[:, 2] - .9], -1)
            d = cut(d, sph(hole, (0, 0, 0), 1.7) + .22 * lumps(hole, 1.6, 5), .08)
        return d + .045 * lumps(P, 1.7, 3)
    return f


def skull_dark(P):
    x = np.abs(P[:, 0])
    eye = 1.25 - np.sqrt(((x - 1.72) / 1.25) ** 2 + ((P[:, 1] + .25) / 1.15) ** 2)
    eye = np.where(P[:, 2] < 3.4, eye * 3.2, 0) * (P[:, 2] > .8)
    nose = np.where((x < .75) & (P[:, 1] > -2.4) & (P[:, 1] < -.9) & (P[:, 2] < 3.75) & (P[:, 2] > 1.5), .95, 0)
    gap = np.where((np.abs(P[:, 1] + 4.95) < .16) & (x < 2.5), .6, 0)
    return np.clip(np.maximum(np.maximum(eye, nose), gap), 0, .97)


def skulls(mat):
    """Four kinds: whole, without its jaw, broken open, and one more whole for the odd turn."""
    box = ((-5.6, -8.4, -7.2), (5.6, 7.2, 5.4))
    return [Model('Skull %d' % k, sculpt(mat, skull_field(j, b), .20, box, skull_dark)) for k, (j, b) in enumerate(((True, False), (False, False), (True, True)))]


def knuckles(mat):
    """The ends of long bones stacked in a wall: a knee's two lobes, a hip's ball beside its shoulder."""
    box = ((-4, -4, -3.4), (4, 4, 2.6))
    knee = lambda P: cut(melt(.45, ell(P, (-1.42, .05, -.2), (1.28, 1.72, 1.75)), ell(P, (1.42, -.05, -.25), (1.22, 1.6, 1.65)), cap(P, (0, .5, -1.2), (0, .3, -3), 1.25)), ell(P, (0, -.9, .8), (.62, 1.9, 1.5)), .35) + .05 * lumps(P, 1.4, 1)
    hip = lambda P: melt(.35, sph(P, (-1.05, .3, .1), 1.55), ell(P, (1.55, -.5, -.9), (1.0, 1.35, 1.2)), cap(P, (-.9, .2, -.8), (1.3, -.4, -1.5), .8)) + .05 * lumps(P, 1.3, 2)
    dark = lambda P: np.clip((-.45 - P[:, 2]) * .75, 0, .92)
    return [Model('Knuckle %d' % k, sculpt(mat, f, .30, box, dark)) for k, f in enumerate((knee, hip))]


def long_bone(mat, long=30.):
    """A thigh bone lying along x."""
    h = long / 2
    def f(P):
        d = cap(P, (-h + 3, 0, 0), (0, .35, 0), 1.05, .92)
        d = smin(d, cap(P, (0, .35, 0), (h - 3, 0, 0), .92, 1.1), .6)
        d = melt(1.1, d, ell(P, (h - 1.6, 1.15, 0), (1.9, 1.35, 1.5)), ell(P, (h - 1.6, -1.15, 0), (1.9, 1.3, 1.45)))
        d = melt(.9, d, sph(P, (-h + 1.6, 1.9, 0), 1.5), ell(P, (-h + 1.8, -.7, 0), (1.7, 1.3, 1.2)))
        return d + .05 * lumps(P, 2.2, 6)
    return Model('Long bone', sculpt(mat, f, .30, ((-h - 2, -5, -4), (h + 2, 5, 4)), lambda P: .25 * (np.abs(P[:, 0]) > h - 3)))


def vertebra(mat):
    """A great backbone's link, its spine up (y), the bone running along z."""
    def f(P):
        P = P.copy()
        P[:, 0] = np.abs(P[:, 0])
        d = ell(P, (0, 0, 0), (5.6, 4.6, 5.4))
        d = cut(d, tor(P, (0, 0, 0), (0, 0, 1), 6.1, 1.6), .9)
        d = smin(d, cap(P, (0, 3, -.6), (0, 8.2, -4.6), 1.9, 1.05), 1.2)
        d = smin(d, cap(P, (3, 1.4, 0), (10.2, 3.6, -1.8), 1.7, 1.0), 1.1)
        return smin(d, cap(P, (2.2, 3.4, 1.), (3.6, 5.6, 4.6), 1.2, .8), .8) + .10 * lumps(P, 3., 8)
    return Model('Vertebra', sculpt(mat, f, .55, ((-13, -7, -9), (13, 14, 8)), lambda P: np.clip((1.2 - np.abs(P[:, 1])) * .3 * (np.hypot(P[:, 0], P[:, 1]) < 4.8), 0, .4)))


def shrouded(cloth, cord, long=52.):
    """One of the dead, wound in linen and tied, lying along x, its feet to the right."""
    h = long / 2
    def f(P):
        d = melt(2.2, ell(P, (-h + 4.6, .4, .4), (4.4, 3.9, 4.0)), ell(P, (-h + 14, -.2, 0), (7.6, 4.1, 5.6)), cap(P, (-h + 16, -.4, 0), (h - 5, -1.0, 0), 4.0, 2.7),
                 ell(P, (h - 3.2, .5, .2), (2.2, 3.7, 2.6)), cap(P, (-h + 11, 1.6, 2.2), (-h + 24, 2.2, 2.6), 1.9))
        a = P[:, 0] * 1.15 + 1.3 * np.sin(P[:, 1] * .5) + P[:, 2] * .55  # (the linen, wound on in turns)
        return d + .30 * np.abs(np.sin(a)) ** .6 - .2 + .16 * lumps(P, 3.4, 9)
    at = (-h + 8.4, -h + 21, 2., h - 7.6)
    ties = lambda P: np.minimum.reduce([np.maximum(np.abs(f(P) - .12) - .28, np.abs(P[:, 0] - x + .25 * P[:, 1]) - .55) for x in at])
    box = ((-h - 2, -7, -7.4), (h + 2, 8, 7.4))
    return Model('Shrouded', sculpt(cloth, f, .42, box, lambda P: np.clip((-P[:, 1] - 1.5) * .22, 0, .5)), sculpt(cord, ties, .30, box))


def flame(mat, size=1.):
    """A tongue of fire, y up from its foot."""
    f = lambda P: melt(.5, *[cap(P, a, b, r0, r1) for a, b, r0, r1 in (((0, 1.4, 0), (.3, 3.6, 0), 1.5, 1.15), ((.3, 3.6, 0), (-.25, 6.4, .1), 1.15, .5), ((-.25, 6.4, .1), (.35, 8.8, 0), .5, .08),
                                                                      ((-.7, 2, 0), (-1.25, 5.2, 0), .8, .1), ((.8, 2, .2), (1.55, 4.4, .1), .7, .08))])
    return Model('Flame', sculpt(mat, lambda P: f(P / size) * size, .24 * size, ((-3 * size, -1 * size, -2.4 * size), (3 * size, 10 * size, 2.4 * size))))


def rib(mat, root, out, up, wide, high, fat=1.5, n=9, m=8):
    """A great rib from `root` (Blender): out to its side, up, and back over; flat like a blade."""
    out, up = out.normalized(), up.normalized()
    ring, along = [], out.cross(up)
    line = [(wide * math.sin(a) * (1 if a < 1.57 else .5 + .5 * math.sin(a)), high * (1 - math.cos(a)) / 1.75) for a in (2.4 * k / n for k in range(n + 1))]
    for k, (u, v) in enumerate(line):
        a, b = line[max(0, k - 1)], line[min(n, k + 1)]
        t = (out * (b[0] - a[0]) + up * (b[1] - a[1])).normalized()
        side, r = along.cross(t), fat * (1.05 - .82 * (k / n) ** 1.5)
        ring += [root + (out * u + up * v) * U + (side * math.cos(q) * r * .62 + along * math.sin(q) * r * 1.25) * U for q in (2 * math.pi * j / m for j in range(m))]
    B.put(mat, ring, [(k * m + j, k * m + (j + 1) % m, (k + 1) * m + (j + 1) % m, (k + 1) * m + j) for k in range(n) for j in range(m)] + [tuple(range(m))[::-1], tuple(range(n * m, (n + 1) * m))])
