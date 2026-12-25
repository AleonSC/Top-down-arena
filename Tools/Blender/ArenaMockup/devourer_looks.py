"""The arena mockup's looks for the Devourer: throat (inside it: folds of wet hide, muscle, gills, mouths, fangs round the rim), coldroom (where its butchers hang what it
eats) and warren (the rock it bores through, and what it left there). All of them pieces a rule can lay: panels 72 along a wall, tops 36 a side,
slabs of 72 on the floor. In the game its bites and pulls are drawn red on the floor, its acid green, its Jaws as rows of teeth, and its morsels lie
there as meat: so the floors stay dark, with none of those on them."""
from stage import *
from types import SimpleNamespace
from chapel import clipped, cut, pane, ringed, timber
from looks import LAMPS, SEAMS, cell, key, lamped, tops
from reaper_looks import lit
from wax import around, blob, moulding, on_face, on_top, soft, string

UP = Vector((0, 0, 1))


# --- shapes -----------------------------------------------------------------------------------------------------------------------------

def relief(mat, e, z0, z1, f, holes=(), step=2.):
    """A whole face of wall modelled by f(s, z), how far out it stands; flat at its two ends, so corners meet. holes: [(s, z, radius)] left open."""
    n, m = max(2, round(e.len / step)), max(2, round((z1 - z0) / step))
    ss, zs = [e.len * i / n for i in range(n + 1)], [z0 + (z1 - z0) * j / m for j in range(m + 1)]
    ease = lambda s: min(1., min(s, e.len - s) / 7) ** .5
    vs = [e.at(s, f(s, z) * ease(s), z) for z in zs for s in ss]
    fs = [(j * (n + 1) + i, j * (n + 1) + i + 1, (j + 1) * (n + 1) + i + 1, (j + 1) * (n + 1) + i) for j in range(m) for i in range(n)
          if not any(math.hypot((ss[i] + ss[i + 1]) / 2 - a, (zs[j] + zs[j + 1]) / 2 - b) < r for a, b, r in holes)]
    B.put(mat, vs, fs)


def torus(mat, p, axis, R, r, n=30, m=8, lump=0.):
    """A ring round `axis`; `lump`: how uneven its thickness is."""
    axis = Vector(axis).normalized()
    u = axis.orthogonal().normalized()
    v, vs = axis.cross(u), []
    for i in range(n):
        a = 2 * math.pi * i / n
        out, q = u * math.cos(a) + v * math.sin(a), r * (1 + lump * (math.sin(3 * a + R) * .5 + math.sin(7 * a + 2 * R) * .5))
        vs += [Vector(p) + (out * (R + q * math.cos(b)) + axis * q * math.sin(b)) * U for b in (2 * math.pi * j / m for j in range(m))]
    B.put(mat, vs, [(i * m + j, (i + 1) % n * m + j, (i + 1) % n * m + (j + 1) % m, i * m + (j + 1) % m) for i in range(n) for j in range(m)])


def fang(mat, p, up, lean, long, r, n=8, bow=.45):
    """A tooth or a claw: from p along `up`, bowed over toward `lean`."""
    up, lean = Vector(up).normalized(), Vector(lean)
    t = [k / 7 for k in range(8)]
    string(mat, [p + (up * long * (a - .12 * a * a) + lean * long * bow * a * a) * U for a in t], [max(.12, r * (1 - a ** 1.35) ** .8) for a in t], n)


def grid(mat, put, f, u0, u1, v0, v1, n, m):
    """A sheet: put(u, v, f(u, v))."""
    vs = [put(u0 + (u1 - u0) * i / n, v0 + (v1 - v0) * j / m, f(u0 + (u1 - u0) * i / n, v0 + (v1 - v0) * j / m)) for j in range(m + 1) for i in range(n + 1)]
    B.put(mat, vs, [(j * (n + 1) + i, j * (n + 1) + i + 1, (j + 1) * (n + 1) + i + 1, (j + 1) * (n + 1) + i) for j in range(m) for i in range(n)])


def squarish(a, k=4.):
    """How far out a rounded square's edge is, at the angle a."""
    return (abs(math.cos(a)) ** k + abs(math.sin(a)) ** k) ** (-1 / k)


def block(mat, x, y, rings, n=40, k=4., shape=None):
    """A lump standing on the floor: rings [(half width, height)] bottom to top, closed at the top. shape(place, from the middle) moves its points."""
    vs = []
    for h, z in rings:
        for i in range(n):
            a = 2 * math.pi * i / n
            q = Vector((h * squarish(a, k) * math.cos(a), h * squarish(a, k) * math.sin(a), z))
            q = shape(q) if shape else q
            vs.append(at(x + q.x, y - q.y, q.z))
    B.put(mat, vs, [(j * n + i, j * n + (i + 1) % n, (j + 1) * n + (i + 1) % n, (j + 1) * n + i) for j in range(len(rings) - 1) for i in range(n)] + [tuple(range((len(rings) - 1) * n, len(rings) * n))])


def inward(p, n):
    """Of a rim's two sides, the one the arena is on (a Blender direction)."""
    v = Vector((n.x, -n.y, 0))
    return v if (800 - p.x) * n.x + (450 - p.y) * n.y > 0 else -v


# --- materials --------------------------------------------------------------------------------------------------------------------------

def flesh(name, color, wet=.30, vein=(.20, .03, .10), lumps=.6):
    """Wet muscle: blotched, veined, dark down in its folds."""
    m = Mat(name, color, wet, 0., spec=.5, coat=.55)
    m.set('Coat Roughness', .22)
    big, mid, fine = noise(m, .55, 4., .6, .8), noise(m, 2.6, 6., .66, 1.2), noise(m, 16., 3.)
    c = mix(m, ramp(m, big, .32, .68, 0, 1), tuple(v * .62 for v in color), tuple(min(1, v * 1.25) for v in color))
    c = mix(m, ramp(m, mid, .52, .66, 0, .55), c, vein)
    m.link(c, 'Base Color')
    m.link(ramp(m, mid, .3, .7, wet * .7, wet * 1.7), 'Roughness')
    bump(m, (big, .4 * lumps, .06), (mid, .45 * lumps, .025), (fine, .12, .004))
    m.dirt((.055, .010, .028), .30, .85)
    return m.m


def bone(name, color, dark=(.24, .15, .11), rough=.48):
    m = Mat(name, color, rough, 0., spec=.4)
    big, mid = noise(m, .9, 5., .6, .6), noise(m, 6., 6., .7)
    c = mix(m, ramp(m, big, .3, .7, 0, 1), tuple(v * .74 for v in color), tuple(min(1, v * 1.1) for v in color))
    m.link(mix(m, ramp(m, mid, .56, .74, 0, .5), c, dark), 'Base Color')
    bump(m, (mid, .3, .012))
    m.dirt(dark, .16, .8)
    return m.m


# --- throat: inside it --------------------------------------------------------------------------------------------------------------------

def line(m, src, mid, wide):
    """1 where a socket is `mid`, gone `wide` away from it: a noise's contour, drawn as a vein."""
    a = m.n('ShaderNodeMath', operation='SUBTRACT')
    m.link(src, a.inputs[0])
    a.inputs[1].default_value = mid
    b = m.n('ShaderNodeMath', operation='ABSOLUTE')
    m.link(a.outputs[0], b.inputs[0])
    return ramp(m, b.outputs[0], 0, wide, 1, 0)


def meat(name, color, fat=(.80, .52, .42), fats=.75, bruise=(.23, .045, .15), vein=(.16, .03, .13), wet=.20, fibre=None, under=.30, coat=.85, spec=.5, veins=.012):
    """Raw tissue: the light goes into it, fat marbles it, veins run under it, and it's wet. fibre: its grain, a stretch on (x, y, z)."""
    m = Mat(name, color, wet, 0., spec=spec, coat=coat)
    m.set('Coat Roughness', .10).set('Subsurface Weight', under).set('Subsurface Radius', (1., .30, .18)).set('Subsurface Scale', .10)
    big, mid, fine = noise(m, .62, 4., .55, .9), noise(m, 1.7, 3., .5, .9), noise(m, 21., 3., .6)
    marble, run = noise(m, .8, 2., .45, 1.1), noise(m, .7, 2., .45, .8)
    c = mix(m, ramp(m, mid, .34, .66, 0, 1), tuple(v * .66 for v in color), tuple(min(1, v * 1.22) for v in color))
    c = mix(m, ramp(m, big, .54, .72, 0, .75), c, bruise)
    grain = None
    if fibre:
        at_ = m.n('ShaderNodeMapping')
        at_.inputs['Scale'].default_value = fibre
        m.link(m.coords(), at_.inputs[0])
        grain = m.n('ShaderNodeTexNoise', Scale=1., Detail=3., Roughness=.6, Distortion=.4)
        m.link(at_.outputs[0], grain.inputs['Vector'])
        grain = grain.outputs[0]
        c = mix(m, ramp(m, grain, .50, .70, 0, .75), c, fat)
        c = mix(m, ramp(m, grain, .30, .44, .8, 0), c, tuple(v * .35 for v in color))
    streak = m.n('ShaderNodeMath', operation='MULTIPLY')  # fat, in soft seams that come and go
    m.link(line(m, marble, .5, .045), streak.inputs[0])
    m.link(ramp(m, noise(m, .5, 2.), .44, .60, 0, 1), streak.inputs[1])
    streak = streak.outputs[0]
    c = mix(m, ramp(m, streak, 0, 1, 0, fats), c, fat)
    blue = line(m, run, .47, veins)
    c = mix(m, ramp(m, blue, 0, 1, 0, .8), c, vein)
    m.link(c, 'Base Color')
    m.link(ramp(m, mid, .3, .7, wet * .6, wet * 1.5), 'Roughness')
    bump(m, (mid, .25, .03), (streak, .35, .012), (blue, .6, .016), (grain or fine, .5 if grain else .16, .012 if grain else .005))
    m.dirt((.075, .008, .022), .22, .85)
    return m.m


SWELLS = [(dice(k, 1, 77) * 2 - 1, dice(k, 2, 77) * 2 - 1, dice(k, 3, 77) * 2 - 1, dice(k, 4, 77) * 6.283) for k in range(11)]


def swell(x, y, z, size):
    """Smooth, unrepeating, about -1..1 over space (arrays): lumps about `size` across."""
    t = 0.
    for a, b, c, o in SWELLS:
        k = math.pi / size / math.sqrt(a * a + b * b + c * c)
        t = t + np.cos(k * (a * x + b * y + c * z) + o)
    return t / 3.3


def folds(x, y, z, size, tight=.5):
    """Plump lobes 0..1 with tight creases between them, one field over the walls, their corners and their tops."""
    return np.minimum(1, np.abs(swell(x + 5 * swell(y, z, x, size * 1.7), y, z, size)) * 1.5) ** tight


SIDE = [(8.8, -2), (7.4, 1.5), (4.8, 5), (2.2, 10), (.5, 17), (-.4, 26), (-.2, 36), (1.2, 46), (3.4, 54), (5.6, 60), (6.6, 65), (5.8, 69.6), (3.4, 72.8), (0, 74.4), (-4, 74.8), (-8, 73.4), (-11, 70)]


def skin(mat, pts, edges, out, step=2., R=9.):
    """One hide over a wall: up its face, over its edge, on to its top, round its corners. out(e, s, x, y, d, z): how far it swells (arrays)."""
    path = [Vector(q) for q in SIDE]
    far = np.cumsum([0] + [(b - a).length for a, b in zip(path, path[1:])])
    t = np.linspace(0, far[-1], int(far[-1] / step))
    d, z = np.interp(t, far, [q.x for q in path]), np.interp(t, far, [q.y for q in path])
    for _ in range(3):
        d[1:-1], z[1:-1] = (d[:-2] + 2 * d[1:-1] + d[2:]) / 4, (z[:-2] + 2 * z[1:-1] + z[2:]) / 4
    dd, dz = np.gradient(d), np.gradient(z)
    k = np.hypot(dd, dz)
    nd, nz = dz / k, -dd / k  # (the way out of the profile: bottom to top, so to its right)
    n, ring, spans = len(pts), [], []
    cut = [min(R, edges[i].len / 2 - .2, edges[(i + 1) % n].len / 2 - .2) for i in range(n)]
    for i, e in enumerate(edges):
        r0, r1, nxt = cut[i - 1], cut[i], edges[(i + 1) % n]
        s = np.linspace(r0, e.len - r1, max(2, int((e.len - r0 - r1) / step) + 1))
        spans.append((e, len(ring), len(s) + 5))
        ring += [(e.a + e.t * v, e.n, v) for v in s]
        turn, b = e.t.x * nxt.t.y - e.t.y * nxt.t.x, pts[i]
        side = -1 if turn > 0 else 1  # (a corner that sticks out turns round a middle inside the wall)
        mid = b - e.t * r1 + e.n * r1 * side
        for q in range(1, 6):
            a = math.pi / 2 * q / 6
            w = (e.n * math.cos(a) + nxt.n * math.sin(a)).normalized()
            ring.append((mid - w * r1 * side, w, e.len))
    vs = []
    for e, at0, count in spans:
        some = ring[at0:at0 + count]
        px, py, nx, ny, s = (np.array(v)[:, None] for v in zip(*[(p.x, p.y, w.x, w.y, v) for p, w, v in some]))
        D_, Z = np.broadcast_to(d, (count, len(d))), np.broadcast_to(z, (count, len(d)))
        x, y = px + nx * D_, py + ny * D_
        o = out(e, np.broadcast_to(s, D_.shape), x, -y, D_, Z)
        x, y, z_ = x + nx * nd * o, y + ny * nd * o, Z + nz * o
        vs.append(np.stack(((x - MID[0]) * U, (y + MID[1]) * U, z_ * U), -1))
    vs = np.concatenate(vs)
    a, m = len(vs), len(d)
    B.put(mat, vs.reshape(-1, 3).tolist(), [(i * m + j, (i + 1) % a * m + j, (i + 1) % a * m + j + 1, i * m + j + 1) for i in range(a) for j in range(m - 1)])


def ridge(t, wide):
    return np.exp(-(t / wide) ** 2)


def mouth(m, e, s, z, R, x):
    """A round mouth in the wall: swollen lips, rings of teeth, a glow far down."""
    axis = e.n.to_3d()
    B.lathe(m.gum, e.at(s, 0, z), axis, [(R + 1, .6), (R - 1.4, -.6), (R * .80, -3.6)], 30)
    B.lathe(m.deep, e.at(s, 0, z), axis, [(R * .80, -3.6), (R * .56, -7.4), (R * .34, -11), (R * .20, -13)], 30)
    B.lathe(m.ember, e.at(s, 0, z), axis, [(R * .20, -13), (.01, -13.2)], 16)
    n = 44  # the lip: lumps of it, pinched between one another
    for r, d, fat, many, o in ((R + 1.6, 1.2, 4.6, 13, x), (R * .80, -3.4, 2.3, 11, x + 1), (R * .54, -7.4, 1.7, 9, x + 2)):
        path = []
        for k in range(n + 1):
            a = 2 * math.pi * k / n
            path.append(e.at(s + (r + .8 * math.sin(3 * a + o)) * math.cos(a), d + .5 * math.sin(2 * a + o), z + (r + .8 * math.sin(3 * a + o)) * math.sin(a)))
        string(m.gum if r > R else m.lip, path, [fat * (.70 + .36 * abs(math.sin(math.pi * k * many / n + o)) ** .6) for k in range(n)] + [fat * (.70 + .36 * abs(math.sin(o)) ** .6)], 9)
    for n, r, d, long, fat, turn in ((11, R - .6, .8, 10.5, 2.7, .25), (9, R * .76, -3.6, 7., 2., .0), (7, R * .50, -7.4, 4.4, 1.4, .3)):
        for k in range(n):
            a = 2 * math.pi * (k + turn) / n
            out = e.t.to_3d() * math.cos(a) + UP * math.sin(a)
            p = e.at(s + r * math.cos(a), d, z + r * math.sin(a))
            fang(m.tooth, p, -out + axis * .75, -axis, long * (.78 + .44 * dice(k, x, n)), fat, 8, .42)
    for k in range(3):  # spit strung across it
        a, b = 1.1 + .5 * k + dice(x, k, 4) * .5, -1.2 - .45 * k - dice(x, k, 5) * .5
        p, q = ((s + (R - 2) * math.cos(v) * (1 if k % 2 else -1), z + (R - 2) * math.sin(v)) for v in (a, b))
        string(m.slime, [e.at(p[0] + (q[0] - p[0]) * t, 3.4 + .8 * math.sin(math.pi * t), p[1] + (q[1] - p[1]) * t) for t in (0, .15, .4, .6, .85, 1)], [1.1, .5, .26, .24, .5, 1.1], 6)


def gill(m, e, s, z, tall, wide):
    """A gill: a slit held open by its lip, lit from inside, as the beast's own are."""
    put, n = on_face(e, s, z), 20
    ring = [(wide * math.cos(2 * math.pi * k / n) + .35 * math.sin(4 * math.pi * k / n + s), tall * math.sin(2 * math.pi * k / n)) for k in range(n)]
    B.put(m.gill, [put(u * .8, v * .9, .1) for u, v in ring] + [put(0, 0, -.8)], [(k, (k + 1) % n, n) for k in range(n)])
    string(m.lip, [put(u, v, .7) for u, v in ring + ring[:1]], [2.0 + .55 * math.sin(k * 1.9 + s) for k in range(n)] + [2.0 + .55 * math.sin(s)], 8)


def molar(m, x, y, h):
    """A back tooth in its gum, in a crate's place."""
    turn = dice(x, y, 9) * .5
    def top(q):
        u, v = abs(q.x), abs(q.y)
        cusp = 5.6 * math.exp(-((u - h * .50) ** 2 + (v - h * .50) ** 2) / 52) - 3.4 * math.exp(-min(u, v) ** 2 / 5.) * (1 if max(u, v) < h * .82 else .5)
        return Vector((q.x, q.y, q.z + cusp * (1 if q.z > 27 else 0)))
    block(m.enamel, x, y, [(h * .84, 0), (h * .90, 7), (h * .99, 15), (h, 21), (h * .97, 25.6), (h * .92, 28.6)] + [(h * f, 29.6 + turn) for f in (.86, .76, .66, .56, .46, .36, .27, .18, .09, .02)], 48, 4.6, top)

    def swollen(q):  # the gum climbs between the roots, in lumps
        a = math.atan2(q.y, q.x)
        k = 1 + .045 * math.sin(7 * a + x) + .03 * math.sin(11 * a + y)
        return Vector((q.x * k, q.y * k, q.z * (1 + .34 * math.sin(a * 4 + math.pi) + .12 * math.sin(9 * a + x)) if q.z > 1 else q.z))
    block(m.gum, x, y, [(h * 1.20, -2.4), (h * 1.17, 1.5), (h * 1.12, 5), (h * 1.05, 8.4), (h * .97, 10.4), (h * .86, 10.6)], 56, 4.2, swollen)


def lining(mat, x0, y0, x1, y1, step=3.):
    """The floor: a stomach's lining, low soft folds running down the gullet. It repeats every 288, so slabs can lay it."""
    waves = [(i, j, dice(i, j, 55) * 6.283) for i, j in ((1, 3), (2, 3), (1, 4), (3, 2), (1, -3), (2, -4), (3, -3), (0, 4), (2, -2), (3, 4))]
    xs, ys = np.arange(x0, x1 + step, step), np.arange(y0, y1 + step, step)
    x, y = np.meshgrid(xs, ys)
    k = 2 * math.pi / 288
    warp = 7 * np.sin(2 * k * x + 1.4 * np.sin(k * y)) + 4 * np.sin(5 * k * x + 3 * k * y)
    t = sum(np.cos(k * (i * x + j * (y + warp)) + o) for i, j, o in waves) / 3
    h = -5.2 + 4.9 * np.minimum(1, np.abs(t) * 2.) ** .42 + .25 * np.sin(9 * k * x + 2 * np.sin(6 * k * y)) * np.sin(8 * k * y)
    h = np.minimum(h, -.25)
    n = len(xs)
    vs = np.stack(((x - MID[0]) * U, (MID[1] - y) * U, h * U), -1).reshape(-1, 3).tolist()
    B.put(mat, vs, [(j * n + i, (j + 1) * n + i, (j + 1) * n + i + 1, j * n + i + 1) for j in range(len(ys) - 1) for i in range(n - 1)])


def throat():
    m = SimpleNamespace(gum=meat('Gum', (.60, .16, .19), fats=.35, wet=.16, under=.35), lip=meat('Inner lip', (.66, .22, .24), fats=.3, wet=.16, under=.35),
                        deep=flesh('Gullet', (.12, .016, .040), .34), tooth=bone('Tooth', (.80, .73, .58), (.42, .16, .12), .30), enamel=bone('Enamel', (.70, .63, .50), (.36, .17, .12), .28),
                        ember=glow('Belly fire', (1., .36, .10), 5.), gill=pane('Gill light', (1., .46, .12), 8.),
                        slime=Mat('Slime', (.86, .74, .66), .06, 0., coat=1.).set('Alpha', .55).m)
    hide = meat('Hide', (.52, .150, .170), fats=.75, bruise=(.36, .060, .13), wet=.27, coat=.42, spec=.4, under=.4)
    back = meat('Back', (.36, .095, .125), (.58, .30, .28), .5, (.22, .050, .125), (.12, .02, .09), .42, coat=.14, spec=.3, under=.35)
    raw = meat('Raw muscle', (.52, .075, .085), fats=.2, fibre=(9., 9., .8), wet=.18)
    sinew, floor_ = meat('Sinew', (.74, .46, .40), fats=.5, wet=.2), meat('Lining', (.200, .058, .098), (.27, .11, .145), .3, (.130, .042, .095), (.33, .115, .175), .55, under=.12, coat=.05, spec=.16, veins=.022)
    ribs, sac, red = bone('Rib', (.70, .58, .46), (.45, .10, .09), .34), glow('Sac', (1., .60, .26), 11.), glow('Red', RED, 14.)
    blister = Mat('Blister', (.72, .26, .19), .10, 0., coat=1.).set('Subsurface Weight', .5).set('Subsurface Scale', .1).set('Emission Color', (*lin((1., .36, .17)), 1)).set('Emission Strength', .22).m

    inside_ = {}
    for e in EDGES:  # what each stretch of wall holds: panels, and the ribs between them
        panels = []
        if e in SEAMS:
            for s, l in e.modules(72.):
                x, y = e.world(s + l / 2)
                r, free = dice(x, y, 3), l > 60 and not lamped(e, s, l)
                panels.append((s, l, x, y, 'mouth' if free and r < .34 and e.faces_you else 'gills' if free and r < .58 else 'blisters' if free and r < .70 else 'raw' if l > 60 and r < .90 else ''))
        guns = [(Vector((q['pos'][0], -q['pos'][1])) - e.a).dot(e.t) for q in D['traps'] if abs((Vector((q['pos'][0], -q['pos'][1])) - e.a).dot(e.n) - 18) < 14]
        inside_[id(e)] = panels, sorted({round(v, 1) for s, l, *_ in panels for v in (s, s + l) if 3 < v < e.len - 3}), [g for g in guns if 0 < g < e.len]

    def swells(e, s, x, y, d, z):
        """How far the hide stands out of the plain wall."""
        panels, joints, guns = inside_[id(e)]
        face = np.clip((66 - z) / 14, 0, 1)
        sag = np.zeros_like(s)
        for a, l, *_ in panels:  # it hangs between the ribs
            u = np.clip((s - a) / l, 0, 1)
            sag = sag + 9 * 4 * u * (1 - u)
        o = 1.7 * swell(x, y, z, 44) + 5.4 * folds(x * .62, y * .62, z + sag, 14.) - 3.6
        o = o + .5 * swell(x, y, z, 8)
        for a, l, px, py, kind in panels:
            mid = a + l / 2
            if kind == 'gills':  # flatter round the gills
                k = np.clip((34 - np.abs(s - mid)) / 7, 0, 1) * np.clip((17 - np.abs(z - 34)) / 6, 0, 1)
                o = o + (-.6 + .25 * o - o) * k
            elif kind == 'raw':  # torn open: the hide's edge rolls back from the muscle under it
                an = np.arctan2(z - 33, s - mid)
                q = np.hypot((s - mid) / 25, (z - 33) / 17) - 1 - .10 * np.sin(5 * an + px) - .07 * np.sin(8 * an + py)
                q = q * 19
                o = np.where(q < 0, -9, np.where(q < 3, -9 + 12.4 * np.clip(q / 3, 0, 1) ** .5, o + (3.4 - o) * np.clip(1 - (q - 3) / 7, 0, 1)))
            elif kind == 'mouth':  # puckered toward the mouth
                q, an = np.hypot(s - mid, z - 33) - 22, np.arctan2(z - 33, s - mid)
                k = np.clip(1 - q / 13, 0, 1)
                o = np.where(q < .5, -18, o * (1 - k) + (1.6 + 2.0 * np.abs(np.sin(an * 11 + .4 * np.sin(q))) ** .6 - 1) * k)
        for a in joints:  # a rib: it shows in the middle, the flesh grown over its two ends
            t, open_ = np.abs(s - a), np.clip((z - 7) / 6, 0, 1) * np.clip((60 - z) / 6, 0, 1)
            if dice(a, e.len, 4) < .6:  # and over some of them once more on the way
                open_ = open_ * (1 - ridge(z - 18 - 26 * dice(a, e.len, 5), 5.))
            k = ridge(t, 9)
            o = o * (1 - .7 * k) + open_ * (2.8 * ridge(t - 7.2, 2.6) - 2.6 * ridge(t, 3.8)) + (1 - open_) * 6.6 * ridge(t, 6.4)
        for g in guns:
            k = np.clip((34 - np.abs(s - g)) / 8, 0, 1) * face
            o = o * (1 - k) - 6 * k
        return o

    off = 0
    for pts, hole in LOOPS:
        skin(hide, pts, EDGES[off:off + len(pts)], swells)
        off += len(pts)
    for e in EDGES:
        panels, joints, guns = inside_[id(e)]
        for s, l, x, y, kind in panels:
            mid = s + l / 2
            if kind == 'mouth':
                mouth(m, e, mid, 33, 21.4, x)
                p = e.at(mid, 8, 33)
                spot(p, p + e.n.to_3d() + Vector((0, 0, -.9)), (1., .40, .20), 45, 140, .3, 1.)
            elif kind == 'gills':
                for q in range(5):
                    gill(m, e, mid - 25 + q * 12.5, 36 - 2.4 * abs(q - 2), 10.5 - abs(q - 2), 2.5)
                p = e.at(mid, 8, 36)
                spot(p, p + e.n.to_3d() + Vector((0, 0, -1.05)), (1., .46, .18), 120, 150, .4, 1.)
            elif kind == 'blisters':
                for q in range(15):
                    a, f = q * 2.4, 5. * math.sqrt(q)
                    g = 6.2 * (1 - f / 26) * (.7 + .6 * dice(x, q, 8))
                    blob(blister, on_face(e, mid + f * 1.4 * math.cos(a), 35 + f * math.sin(a)), (0, 0, 1.4), (g, g, g * .85), n=14, m=7, low=-.4)
            elif kind == 'raw':  # bundles of it, slanting, under the torn hide
                put = on_face(e, mid, 33)
                grid(raw, put, lambda u, v: -2.2 + 3.4 * abs(math.sin(math.pi * (u + v * .22 + 1.6 * math.sin(v * .09 + x)) / 7.5)) ** .6 - .0032 * (u * u * .5 + v * v), -29, 29, -20, 20, 58, 20)
                for q in range(3):  # sinews still holding it shut
                    u, h = -15 + 14 * q + 6 * dice(x, q, 2), 4 + 3 * dice(y, q, 2)
                    string(sinew, [put(u + 3 * math.sin(q * 2 + x), 20, 2.4), put(u + 1, 12, h * .7), put(u, 0, h), put(u - 2, -12, h * .7), put(u - 3 * math.sin(q + x), -20, 2.4)], [2.4, .9, .55, .9, 2.4], 7)
        for s in joints:  # a rib on every joint, half sunk
            k = 1 + .16 * (dice(s, e.len, 2) - .5)
            string(ribs, [e.at(s + 1.3 * math.sin(z * .07 + s), d, z) for d, z in ((1., 4), (1.4, 11), (1.6, 20), (1.6, 30), (1.8, 40), (2.8, 49), (4.4, 56), (4.4, 62))], [3.6 * k, 4.3 * k, 4.4 * k, 4.1 * k, 4.1 * k, 4.4 * k, 4.2 * k, 3.4 * k], 12)
        if e in SEAMS:  # slime run down from the edge
            for q in range(int(e.len / 46)):
                s = 14 + (e.len - 28) * dice(e.a.x, e.a.y, q)
                if not any(abs(s - g) < 34 for g in guns):
                    long = 7 + 15 * dice(e.a.y, q, 3)
                    string(m.slime, [e.at(s, 6.6, 67), e.at(s, 7.4, 62), e.at(s, 6.8, 60 - long * .4), e.at(s, 6.4, 60 - long * .85), e.at(s, 6.3, 60 - long), e.at(s, 6.3, 58.6 - long)], [2., 1.2, .42, .5, 1.0, .2], 8)
    for e, s in LAMPS:  # a sac of glowing bile, hung in tendrils
        for a in (-1, 0, 1):
            string(m.gum, [e.at(s + a * 3.4, 4, 65), e.at(s + a * 6.6, 8.5 + (a == 0) * 5, 58), e.at(s + a * 6.6, 9 + (a == 0) * 5.6, 50), e.at(s + a * 4.4, 9 + (a == 0) * 4, 42), e.at(s + a * 1.6, 9 + (a == 0) * 1.5, 38)], [3.4, 2.0, 1.25, 1., .4], 8)
        B.lathe(m.gum, e.at(s, 8.5, 63), (0, 0, -1), [(.01, -3), (5.4, 0), (4.4, 3), (4.6, 6), (3.2, 8)], 16)
        B.lathe(sac, e.at(s, 8.5, 57), (0, 0, -1), [(3., 0), (4.6, 3), (5.5, 7), (5.2, 11), (3.4, 14.6), (.01, 16)], 16)
        q = e.at(s, 16, 50)
        spot(q, q + e.n.to_3d() * .9 + Vector((0, 0, -1.4)), (1., .66, .40), 165, 150, .2, 1.)

    # the tops: the same hide, a spine sunk in it down each long wall, fangs all round the rim
    have = set(WALLCELLS)
    for i, j in WALLCELLS:
        x0, y0, x1, y1 = cell(i, j)
        gx, gy = np.meshgrid(np.linspace(x0, x1, 19), np.linspace(y0, y1, 19))
        far = np.full_like(gx, 99.)  # how far in from an open side
        for near, step in ((gx - x0, (-1, 0)), (x1 - gx, (1, 0)), (gy - y0, (0, -1)), (y1 - gy, (0, 1))):
            if (i + step[0], j + step[1]) not in have:
                far = np.minimum(far, near)
        z = 70.6 + 1.7 * swell(gx, gy, 74., 44) + 4.4 * folds(gx * .62, gy * .62, 74., 14.) + .5 * swell(gx, gy, 74., 8) - 7 * np.clip(1 - (far - 2) / 6, 0, 1) ** 1.5
        B.put(back, np.stack(((gx - MID[0]) * U, (MID[1] - gy) * U, z * U), -1).reshape(-1, 3).tolist(), [(b * 19 + a, (b + 1) * 19 + a, (b + 1) * 19 + a + 1, b * 19 + a + 1) for b in range(18) for a in range(18)])
    for p, q, d, n, rim in tops():
        long, way = (q - p).length, Vector((d.x, -d.y, 0))
        side = Vector((n.x, -n.y, 0))
        if rim:
            in_ = inward(p, n)
            for k in range(int(long / 24) + 1):
                c, big = p + d * k * 24, k % 3 == 0
                tall, foot = (40 if big else 22) * (.88 + .24 * dice(c.x, c.y, 5)), at(c.x, c.y, 73) - in_ * 3.6 * U
                r = 8. if big else 5.4
                B.lathe(m.gum, foot, (0, 0, 1), [(r * 1.75, -2), (r * 1.55, 1.6), (r * 1.25, 4.2), (r * .98, 5.4), (r * .8, 4.8)], 18)
                fang(m.tooth, foot - UP * U, UP + way * .16 * (dice(c.x, c.y, 6) - .5), in_, tall, 8.2 if big else 5.4, 14, .5)
            continue
        for k in range(1, int(long / 13)):
            c = p + d * (k * 13)
            f = .8 + .35 * math.sin(math.pi * k * 13 / long)
            put = lambda u, v, h: at(c.x, c.y, 75.4) + (way * u + side * v + UP * h) * U
            blob(m.gum, put, (0, 0, -1.6), (7.4, 8.4 * f, 4.2 * f), n=16, m=6, low=-.3)
            blob(ribs, put, (0, 0, .8), (4.8, 3.8 * f, 3.6 * f), n=12, m=6, low=-.6)
            fang(ribs, at(c.x, c.y, 78), UP, -way, 9.5 * f, 2.2 * f, 7, .7)
            for o in (-1, 1):
                fang(ribs, at(c.x, c.y, 76.6) + side * o * 3 * U, side * o + UP * .2, -way * .5 - UP * .5, 9. * f, 1.7 * f, 6, .5)

    B.box(floor_, -120, -20, -9, 1720, 920, -6.)
    lining(floor_, -120, -20, 1720, 920)
    for p in D['props']:
        molar(m, *p['pos'], p['hw'] - 1.4)
    turret_mounts(m.gum, ribs, red)
    beyond((.024, .012, .018), (1., .3, .4), bright=.0)
    world((.56, .44, .60), .72)
    key((1., .87, .84), 3.7, 2.8)
    return .5


# --- coldroom: where the butchers hang what it eats ---------------------------------------------------------------------------------------

def hook(mat, p, side, long=9., r=.62):
    """A meat hook hung at p (Blender): its eye, its shank, its point turned up toward `side`. Where its bend is."""
    pts = [p + UP * 1.6 * U, p, p - UP * long * .55 * U] + [p - UP * (long * .75 + 2.6 * math.sin(a)) * U + side * 2.6 * (1 - math.cos(a)) * U for a in (math.pi * k / 7 for k in range(8))]
    string(mat, pts, [r, r, r, r, r, r, r, r, r * .8, r * .5, .14], 6)
    return p - UP * (long * .75 + 2.6) * U + side * 2.6 * U


def carcass(m, e, s, top, seed):
    """Half a beast on a hook, its ribs to you."""
    k = .92 + .16 * dice(seed, 3, 1)
    put, long = on_face(e, s, top), 45 * k
    marks = ((0, 2.2), (.08, 4.2), (.20, 8.4), (.30, 7.6), (.42, 5.8), (.56, 7.6), (.72, 9.6), (.86, 7.8), (.95, 4.4), (1, 1.4))  # shank, haunch, waist, chest, neck

    def half(t):
        (a, u), (b, v) = next(q for q in zip(marks, marks[1:]) if t <= q[1][0] + 1e-6)
        f = (t - a) / (b - a)
        return k * (u + (v - u) * f * f * (3 - 2 * f))
    sway = lambda t: 1.2 * math.sin(t * 5 + seed)
    open_ = lambda t: min(1, max(0, t - .36) / .08, max(0, .93 - t) / .08)

    def out(u, t):
        w = half(t)
        h = 2.2 + 5.8 * max(0, 1 - (u / w) ** 2) ** .36 * min(1, w / 6)
        return h - 4.2 * open_(t) * max(0, 1 - (u / w / .76) ** 2) ** .5
    n, r, vs = 30, 17, []
    for j in range(n + 1):
        for i in range(r + 1):
            u = -half(j / n) * math.cos(math.pi * i / r)
            vs.append(put(u + sway(j / n), -long * j / n, out(u, j / n)))
    quads = [(j * (r + 1) + i, (j + 1) * (r + 1) + i, (j + 1) * (r + 1) + i + 1, j * (r + 1) + i + 1) for j in range(n) for i in range(r)]
    lean = lambda q: 2 < q % r < r - 3 and .30 < q // r / n < .94 or 4 < q % r < r - 2 and .06 < q // r / n <= .30
    B.put(m.meat, vs, [f for q, f in enumerate(quads) if lean(q)])
    B.put(m.fat, vs, [f for q, f in enumerate(quads) if not lean(q)])
    for q in range(7):  # the ribs, and the spine they hang from
        t = .46 + q * .066
        w = half(t) * .74
        string(m.bone, [put(u * w + sway(t), -long * (t + .03 * abs(u)), out(u * w, t) + .55) for u in (-1, -.7, -.35, 0, .35, .7, 1)], [.3, .6, .66, .66, .66, .6, .3], 6)
    string(m.bone, [put(sway(t), -long * t, out(0, t) + .3) for t in (.38, .5, .62, .74, .86, .94)], [.6, 1.2, 1.3, 1.3, 1.1, .6], 7)
    string(m.bone, [put(.2, 4.4, 4), put(0, 0, 4.4), put(.4, -5, 4.6)], [1.7, 1.2, 1.6], 8)


def ham(m, e, s, top, seed):
    """A cured ham by its shank, in string."""
    k = .9 + .25 * dice(seed, 5, 2)
    p = e.at(s, 7.4, top)
    prof = [(1.5, -2), (1.7, 3), (3., 7), (5.6, 12), (7.4, 18), (7.8, 23), (6.6, 28), (3.8, 31.4), (.01, 32.6)]
    B.lathe(m.cured if dice(seed, 7) < .6 else m.fat, p, (0, 0, -1), [(r * k, z * k) for r, z in prof], 18)
    B.lathe(m.bone, p, (0, 0, 1), [(.01, 5), (1.7, 4.6), (2., 3), (1.2, 1.4), (1.1, -2)], 10)
    for z, r in ((10, 4.7), (16, 7.05), (22, 7.95), (27, 7.)):
        torus(m.twine, p - UP * z * k * U, (0, 0, 1), r * k, .32, 20, 5)
    for a in (0, math.pi / 2):
        out = e.t.to_3d() * math.cos(a) + e.n.to_3d() * math.sin(a)
        for f in (1, -1):
            string(m.twine, [p + (out * f * (r * k + .25) - UP * z * k) * U for r, z in prof[1:]], [.3] * 8, 5)


def links(m, a, b, sag, seed, r=2.1):
    """Sausages strung from a to b (Blender)."""
    n = max(3, round(((b - a).length / U + sag * 1.5) / 9.4))
    pts = [a.lerp(b, k / n) - UP * 4 * sag * U * (k / n) * (1 - k / n) for k in range(n + 1)]
    for k, (p, q) in enumerate(zip(pts, pts[1:])):
        d = q - p
        mid = (p + q) / 2 - UP * .7 * U
        string(m.cured if (k + seed) % 5 else m.fat, [p, p + d * .10 - UP * .2 * U, p + d * .24 - UP * .5 * U, mid, p + d * .76 - UP * .5 * U, p + d * .90 - UP * .2 * U, q], [.35, r * .74, r, r * 1.04, r, r * .74, .35], 9)


def cleaver(m, put, k=1.):
    """A cleaver, its blade up v from the grip; put(u, v, h)."""
    cut(m.blade, put, [(-7 * k, 1 * k), (6 * k, 0), (7 * k, 18 * k), (-6.4 * k, 19 * k)], 0, .7)
    cut(m.edge, put, [(-8 * k, 1.4 * k), (-6.9 * k, 1 * k), (-6.3 * k, 19 * k), (-7.4 * k, 18.6 * k)], .1, .6)
    string(m.haft, [put(4.4 * k, 1 * k, .4), put(4.4 * k, -4 * k, .4), put(4.8 * k, -11 * k, .4)], [1.1 * k, 1.5 * k, 1.7 * k], 8)


def icicles(m, e, s, l, seed, z=61.):
    for k in range(3 + int(5 * dice(seed, 2, 3))):
        u, long = s + l * dice(seed, k, 11), 3 + 12 * dice(seed, k, 12) ** 2
        if 2 < u < e.len - 2:
            fat = .8 + long * .085
            B.lathe(m.ice, e.at(u, 1.6 + 1.2 * dice(seed, k, 13), z + .6), (0, 0, -1), [(fat * 1.3, 0), (fat, 1), (fat * .72, long * .45), (fat * .34, long * .8), (.01, long)], 7)


def coldroom():
    m = SimpleNamespace(meat=flesh('Meat', (.46, .095, .085), .42, (.22, .035, .045), .5), fat=flesh('Fat', (.66, .53, .43), .46, (.47, .25, .20), .4), cured=flesh('Cured meat', (.34, .125, .085), .40, (.17, .05, .04), .5),
                        bone=bone('Bone', (.76, .70, .58)), twine=Mat('Twine', (.55, .46, .33), .9).m, blade=painted('Cleaver', (.56, .60, .63), .26, .85, .08, (.30, .30, .31)),
                        edge=Mat('Cleaver edge', (.80, .84, .87), .16, 1.).m, haft=timber('Cleaver haft', (.24, .13, .085)), ice=Mat('Ice', (.62, .78, .86), .10, 0., coat=1.).set('Emission Color', (*lin((.45, .75, 1.)), 1)).set('Emission Strength', .16).m)
    tiles = [painted('Glazed tile %d' % k, c, .16, 0., .03, (.30, .25, .20)) for k, c in enumerate(((.55, .63, .625), (.61, .68, .67), (.49, .57, .57), (.59, .63, .59)))]
    oxblood, dado = painted('Oxblood tile', (.24, .050, .058), .18, 0., .02, (.12, .08, .08)), painted('Oxblood tile, darker', (.175, .040, .050), .20, 0., .02, (.12, .08, .08))
    grout, steel, dark = concrete('Grout', (.20, .215, .215), stain=.8), painted('Galvanised', (.44, .48, .50), .40, .65, .06, (.33, .27, .22)), painted('Dark steel', (.17, .19, .205), .42, .7, .10, (.30, .22, .17))
    shell, rubber = painted('Cold door', (.55, .60, .61), .36, .25, .10, (.30, .24, .20)), Mat('Rubber', (.04, .045, .05), .8).m
    sheets = [painted('Roof sheet %d' % k, c, .44, .5, .06, (.30, .26, .22)) for k, c in enumerate(((.33, .375, .40), (.375, .42, .445)))]
    frost, thin, rime = stencil('Frost', (.40, .49, .55), .2), stencil('Thin frost', (.30, .37, .42), .75), concrete('Rime', (.62, .71, .77), stain=.2, rough=.7)
    enamel, bulb, pale, red = painted('Lamp enamel', (.10, .20, .19), .25, .1, .05), glow('Cold lamp', (.78, .92, 1.), 30.), pane('Frosted pane', (.50, .78, 1.), 1.7), glow('Red', RED, 14.)
    ink = stencil('Door number', (.24, .05, .06), .3)

    for pts, hole in LOOPS:
        B.sweep(grout, pts, [(-1.5, -10), (-1.5, 64)])
        B.sweep(dark, pts, [(2.6, -10), (2.6, 2.2), (1.2, 4.6), (-.2, 5.6), (-1.5, 5.6)])
        B.sweep(steel, pts, [(-1.5, 60.6), (1.4, 60.6), (2.6, 61.4), (2.6, 70.6), (1.8, 71.8), (.6, 72.2)])
        B.sweep(sheets[0], pts, [(.6, 72.2), (-.4, 71.4), (-4, 71.4)])
    B.fill(sheets[0], LOOPS, -4, 71.)
    rows = [(5.8, 11.8, 'x', 18.), (12.1, 18.1, 'd', 18.)] + [(18.4 + 5.6 * k, 23.8 + 5.6 * k, 't', 12.) for k in range(6)] + [(52., 54.4, 'x', 12.), (54.7, 60.4, 't', 12.)]
    for e in EDGES:
        doors = [(s, l) for s, l in (e.modules(72.) if e in SEAMS else []) if l > 60 and e.faces_you and not lamped(e, s, l) and dice(*e.world(s + l / 2), 3) < .16]
        for q, (z0, z1, what, wide) in enumerate(rows):  # the glaze, in rows, some tiles gone
            n = max(1, round(e.len / wide))
            w = e.len / n
            for k in range(n + q % 2):
                a, b = max(0, (k - .5 * (q % 2)) * w), min(e.len, (k + 1 - .5 * (q % 2)) * w)
                if any(s + 12 < (a + b) / 2 < s + l - 12 for s, l in doors):
                    continue
                x, y = e.world(a)
                r = dice(x * 3 + z0, y * 3 + z0, 8)
                if what == 't' and r < .022:
                    continue
                t = {'x': oxblood, 'd': dado}.get(what) or tiles[int(dice(x + z0, y + z0, 9) * 4)]
                tilt = .35 * dice(x, y + z0, 10)
                B.on(t, e, a + .22, b - .22, -1.6, -.3 + tilt, z0, z1, .5)
    for e in SEAMS:
        rail = e.len > 60
        if rail:  # the rail the meat goes round on
            for z, r in ((56.6, 1.15),):
                B.tube(steel, [e.at(1.5, 8.6, z), e.at(e.len - 1.5, 8.6, z)], r, 9)
        for s, l in e.modules(72.):
            x, y = e.world(s + l / 2)
            r, mid, seed = dice(x, y, 3), s + l / 2, int(x * 7 + y * 3)
            free = l > 60 and not lamped(e, s, l)
            if rail:
                for u in (s, s + l):
                    if 3 < u < e.len - 3:
                        B.on(dark, e, u - 1.6, u + 1.6, -1, 1.6, 50, 60, .4)
                        B.tube(dark, [e.at(u, 1, 58.4), e.at(u, 6.6, 59.4), e.at(u, 8.6, 57.4)], .9, 7)
            icicles(m, e, s, l, seed)
            if not e.faces_you or not l > 60:
                if l > 60:
                    for q in range(3):
                        if dice(seed, q, 4) < .6:
                            hook(steel, e.at(s + 14 + 22 * q, 8.6, 56.6), e.t.to_3d())
                continue
            if free and r < .16:  # a cold store's door
                B.on(dark, e, mid - 25, mid + 25, -1.5, 1.4, 4, 54.4, .7)
                B.on(rubber, e, mid - 22.6, mid + 22.6, -1, 1.8, 5, 52.6, .4)
                B.on(shell, e, mid - 21.6, mid + 21.6, 0, 5.2, 6, 51.6, 1.3, steel)
                B.on(steel, e, mid - 19, mid + 19, 5, 5.5, 8, 17, .3)
                B.lathe(steel, e.at(mid, 5, 38), e.n.to_3d(), [(8.4, 0), (8.4, 1.), (7.2, 1.6), (6.4, 1.), (6.4, .3)], 26)
                B.lathe(pale, e.at(mid, 5, 38), e.n.to_3d(), [(6.4, .35), (.01, .5)], 26)
                for z in (14, 44):
                    B.on(dark, e, mid - 24.6, mid - 9, 4.6, 6.4, z - 1.7, z + 1.7, .5)
                    B.tube(dark, [e.at(mid - 23.4, 5.4, z - 3.4), e.at(mid - 23.4, 5.4, z + 3.4)], 1.5, 9)
                B.on(dark, e, mid + 12, mid + 20.6, 5, 6.6, 24, 29, .5)
                B.tube(steel, [e.at(mid + 17, 6.4, 27), e.at(mid + 17, 9.6, 27), e.at(mid + 7, 9.8, 26)], .95, 8)
                text(str(1 + int(9 * dice(x, y, 12))), 8, ink, e.frame(mid - 11, 5.3, 25), 'Rajdhani-Bold')
                p = e.at(mid, 12, 38)
                spot(p, p + e.n.to_3d() + Vector((0, 0, -1.2)), (.50, .78, 1.), 90, 140, .3, 1.)
            elif r < .44:  # carcasses
                for u in ((-20, 0, 20) if free and r < .30 else (-21, 21)):
                    p = hook(steel, e.at(mid + u, 8.6, 56.6), e.t.to_3d(), 7.)
                    carcass(m, e, mid + u + 1.4, 48.6, seed + u)
            elif r < .62:  # hams
                for u in ((-24, -8, 8, 24) if free else (-26, 26)):
                    hook(steel, e.at(mid + u, 8.6, 56.6), e.n.to_3d(), 5.)
                    ham(m, e, mid + u, 47.6 + 2 * dice(seed, u + 40, 3), seed + u)
            elif r < .78:  # sausages
                stops = (-31, -10, 11, 31) if free else (-31, -14)
                for u in stops:
                    hook(steel, e.at(mid + u, 8.6, 56.6), e.n.to_3d(), 4.6)
                for q, (a, b) in enumerate(zip(stops, stops[1:])):
                    links(m, e.at(mid + a, 8.6, 50), e.at(mid + b, 8.6, 50), 13 + 9 * dice(seed, q, 6), seed + q)
                    links(m, e.at(mid + a, 10.4, 50), e.at(mid + b, 10.4, 50), 5 + 5 * dice(seed, q, 7), seed + q + 2, 1.8)
            elif free and r < .90:  # its knives
                B.on(dark, e, mid - 27, mid + 27, -.2, 1.5, 43, 46.4, .4)
                for q, u in enumerate((-19, 1, 20)):
                    f = on_face(e, mid + u, 44)
                    cleaver(m, lambda a, b, h, f=f, q=q: f(a * (1 if q != 1 else -1), -b + 3, h + 1.7), .92 + .12 * (q == 1))
            else:
                for q in range(3):
                    if not lamped(e, s, l) or q != 1:
                        hook(steel, e.at(mid - 21 + 21 * q, 8.6, 56.6), e.t.to_3d())
    for e, s in LAMPS:  # an enamelled shade on a swan neck
        B.lathe(dark, e.at(s, .4, 47), e.n.to_3d(), [(3.6, -1), (3.6, 1), (2.6, 1.6), (.01, 1.6)], 14)
        B.tube(dark, [e.at(s, 1, 47), e.at(s, 6, 50.6), e.at(s, 11, 52), e.at(s, 14.4, 50.4), e.at(s, 14.8, 47.6)], .8, 8)
        B.lathe(enamel, e.at(s, 14.8, 40.6), (0, 0, 1), [(8.4, 0), (8., 1.6), (5.4, 4.4), (2.4, 6.4), (1.8, 8.2), (.01, 8.4)], 22)
        B.lathe(steel, e.at(s, 14.8, 40.6), (0, 0, 1), [(8.4, 0), (8.7, -.3), (8.7, .5), (8.3, .7)], 22)
        B.lathe(bulb, e.at(s, 14.8, 41.4), (0, 0, -1), [(3.4, -1.6), (4.2, .4), (3.2, 2.8), (.01, 4)], 14)
        q = e.at(s, 15, 38)
        spot(q, q + e.n.to_3d() * .25 + Vector((0, 0, -1.)), (.76, .90, 1.), 250, 150, .2, 1.)

    # the tops: roof sheets, rime on them, coolers and their pipes; hooks on a rail round the rim
    for i, j in WALLCELLS:
        x0, y0, x1, y1 = cell(i, j)
        B.box(sheets[int(dice(x0, y0, 21) * 2)], x0 + .35, y0 + .35, 70, x1 - .35, y1 - .35, 71.9, .5)
        if dice(x0, y0, 22) < .6:
            B.box(thin, x0 + .8, y0 + .8, 71.9, x1 - .8, y1 - .8, 72.0)
    for p, q, d, n, rim in tops():
        long, way, side = (q - p).length, Vector((d.x, -d.y, 0)), Vector((n.x, -n.y, 0))
        lay = lambda o, z, a=0., b=0.: [at(*(p + n * o + d * a), z), at(*(q + n * o - d * b), z)]
        if rim:
            for k in range(int(long / 72) + 1):
                c = p + d * k * 72
                B.box(dark, c.x - 2.6, c.y - 2.6, 71, c.x + 2.6, c.y + 2.6, 90, .7)
                B.box(dark, c.x - 5, c.y - 5, 71, c.x + 5, c.y + 5, 74, .7)
            B.tube(steel, lay(0, 91), 1.7, 10)
            for k in range(int(long / 18)):
                if k % 4:
                    c = p + d * (k * 18)
                    hook(steel, at(c.x, c.y, 91), way * (1 if k % 2 else -1), 13., .95)
            continue
        for o in (-8, -3.4):
            B.tube(rime if o < -5 else dark, lay(o, 74.4, 12, 12), 1.7, 9)
        for k in range(int(long / 252) + 1):  # a cooler: a finned box, its fan
            c = p + d * (long / 2 + (k - int(long / 252) / 2) * 252)
            ax = abs(d.x) > .5
            hx, hy = (19, 11) if ax else (11, 19)
            B.box(shell, c.x - hx, c.y - hy, 71.6, c.x + hx, c.y + hy, 84, 1.2, steel)
            for f in range(9):
                o = -16 + 4 * f
                a, b = (c.x + o, c.y) if ax else (c.x, c.y + o)
                B.box(dark, a - (.7 if ax else 11.4), b - (11.4 if ax else .7), 74, a + (.7 if ax else 11.4), b + (11.4 if ax else .7), 81.4)
            top = at(c.x, c.y, 84)
            B.lathe(rubber, top, (0, 0, 1), [(8.4, .1), (.01, .12)], 24)
            torus(steel, top + UP * .4 * U, (0, 0, 1), 8.6, .9, 26, 7)
            for f in range(5):
                a = 2 * math.pi * f / 5 + c.x
                cut(steel, on_top(c.x, c.y, 84), [(r * math.cos(a + o), r * math.sin(a + o)) for r, o in ((1.4, -.5), (7.4, -.02), (7.4, .62), (1.4, .7))], .2, .6)
            for r in (3.4, 6.):
                torus(dark, top + UP * 1.5 * U, (0, 0, 1), r, .28, 22, 5)
            for f in range(4):
                a = math.pi * f / 4
                o = Vector((math.cos(a), math.sin(a), 0)) * 8.6 * U
                B.tube(dark, [top + o + UP * 1.2 * U, top - o + UP * 1.2 * U], .3, 5)

    # the floor: slate quarry tiles, four to a slab's side, a drain here and there, frost along the walls
    quarry = [concrete('Quarry tile %d' % k, c, .25, .5, .50) for k, c in enumerate(((.118, .138, .160), (.140, .162, .185), (.100, .118, .138), (.128, .140, .166)))]
    B.box(grout, -120, -20, -4, 1720, 920, -.45)
    for x, y in TILES + [(782, y) for y in range(18, 882, 72)]:
        w = 36 if x == 782 else 72
        drain = w == 72 and dice(x, y, 5) < .085
        for i in range(w // 18):
            for j in range(4):
                if drain and 0 < i < 3 and 0 < j < 3:
                    continue
                a, b = x + i * 18, y + j * 18
                B.box(quarry[min(3, int(dice(a, b, 3) ** 1.3 * 4))], a + .35, b + .35, -4, a + 17.65, b + 17.65, -.22 * dice(a, b, 4), .55)
        if drain:
            B.box(rubber, x + 18, y + 18, -4, x + 54, y + 54, -2.6)
            for a, b, c, f in ((18, 18, 54, 20.4), (18, 51.6, 54, 54), (18, 18, 20.4, 54), (51.6, 18, 54, 54)):
                B.box(dark, x + a, y + b, -3, x + c, y + f, .1, .3)
            for k in range(7):
                B.box(dark, x + 22.6 + k * 4.2, y + 20, -3, x + 24.8 + k * 4.2, y + 52, 0, .3)
    for e in EDGES:
        B.on(frost, e, 0, e.len, 0, 5.6, .02, .12)
        B.on(thin, e, 0, e.len, 5.6, 13, .02, .10)

    # butcher's blocks in the crates' places, a cleaver left in some; tubs of ice in others
    ends = [timber('End grain %d' % k, c, 'z', .6) for k, c in enumerate(((.50, .335, .20), (.43, .28, .165), (.56, .39, .245)))]
    plank = timber('Block', (.44, .29, .175), 'z')
    for p in D['props']:
        x, y = p['pos']
        h, z, r = p['hw'] - 1.2, 32, dice(x, y, 6)
        pts, sides = around(x, y, h)
        if r < .34:  # a steel tub: ice, and what's kept on it
            B.box(steel, x - h, y - h, 1.4, x + h, y + h, z - 7, 1.4)
            for e in sides:
                B.on(steel, e, 0, 2 * h, -2.2, .6, z - 8, z - 3, .6)
                B.on(dark, e, h - 7, h + 7, 0, 1.8, 14, 16.4, .5)
            for k in range(64):
                a, b, g = (dice(x, y, 30 + k) - .5) * 2 * (h - 5), (dice(x, y, 130 + k) - .5) * 2 * (h - 5), 2.4 + 1.8 * dice(x, y, 230 + k)
                M = Matrix.Rotation(6.28 * dice(x, y, 330 + k), 3, 'Z') @ Matrix.Rotation(1.2 * dice(x, y, 430 + k), 3, 'X')
                c = at(x + a, y + b, z - 6 + 4.6 * (1 - max(abs(a), abs(b)) / h))
                B.hexa(m.ice, lambda u, v, t: c + M @ Vector((u, v, t)) * U, (-g, -g, -g), (g, g, g), .7)
            links(m, at(x - 13, y - 5, z + 2.4), at(x + 12, y + 2, z + 2.4), -1.4, int(x), 2.7)
            links(m, at(x - 11, y + 8, z + 1.6), at(x + 13, y + 11, z + 1.6), -1.6, int(y), 2.5)
            continue
        B.box(plank, x - h + .8, y - h + .8, 1, x + h - .8, y + h - .8, z - 3, 1.4)
        w = 2 * h / 5
        for i in range(5):
            for j in range(5):
                a, b = x - h + i * w, y - h + j * w
                B.box(ends[int(dice(a * 3, b * 3, 7) * 3)], a + .12, b + .12, z - 9, a + w - .12, b + w - .12, z - .5 * dice(a, b, 8), .5)
        for z0, z1 in ((3.4, 7), (z - 13, z - 9.6)):
            for e in sides:
                B.on(dark, e, -.6, 2 * h + .6, -1, .7, z0, z1, .3)
        if r < .74:
            t = math.radians(-40 + 80 * dice(x, y, 9))
            ax = Vector((math.cos(t), math.sin(t), 0))
            M = lambda u, v, o: at(x, y, z) + (ax * (v - 10) * .86 + UP * (-u + 5.4 + (v - 10) * -.5) + ax.cross(UP) * o) * U
            cleaver(m, M, 1.05)
    turret_mounts(steel, dark, red)
    beyond((.014, .020, .026), (.5, .8, 1.), bright=.0)
    world((.46, .57, .74), .95)
    key((.93, .96, 1.), 4.6, 3.4)
    return .60


# --- warren: the rock it bores through --------------------------------------------------------------------------------------------------------

def rock(name, color, seam=(.10, .075, .060), stain=.6, rough=.88):
    """Bedrock: banded, gritty, earth in its cracks."""
    m = Mat(name, color, rough, 0., spec=.3)
    p = m.n('ShaderNodeMapping')
    p.inputs['Scale'].default_value = (.8, .8, 2.4)
    m.link(m.coords(), p.inputs[0])
    band = m.n('ShaderNodeTexNoise', Scale=1.5, Detail=6., Roughness=.62, Distortion=.5)
    m.link(p.outputs[0], band.inputs['Vector'])
    big, mid, fine = noise(m, .5, 4.), noise(m, 3.2, 7., .7), noise(m, 24., 3.)
    c = mix(m, ramp(m, band.outputs[0], .34, .66, 0, 1), tuple(v * .60 for v in color), tuple(min(1, v * 1.18) for v in color))
    c = mix(m, ramp(m, big, .35, .7, 0, .5 * stain), c, tuple(v * .55 for v in color))
    m.link(mix(m, ramp(m, mid, .58, .72, 0, .6 * stain), c, seam), 'Base Color')
    bump(m, (mid, .55, .035), (band.outputs[0], .35, .02), (fine, .25, .006))
    m.dirt(tuple(v * .5 for v in seam), .26, .75)
    return m.m


def stone(mat, x, y, z, r, seed, flat=.7, n=11, k=7):
    """A loose stone lying at x, y."""
    vs = []
    for j in range(k + 1):
        b = -.6 + (math.pi / 2 + .6) * j / k
        for i in range(n):
            a = 2 * math.pi * i / n
            q = Vector((math.cos(a) * math.cos(b), math.sin(a) * math.cos(b), math.sin(b)))
            f = r * (.82 + .30 * math.sin(q.x * 2.3 + seed) * math.cos(q.y * 2.9 + seed * 1.7) + .16 * math.sin(q.z * 4 + q.x * 5 + seed * 2.3))
            vs.append(at(x + q.x * f, y - q.y * f * .86, z + max(-1., q.z * f * flat)))
    B.put(mat, vs, [(j * n + i, j * n + (i + 1) % n, (j + 1) * n + (i + 1) % n, (j + 1) * n + i) for j in range(k) for i in range(n)])


def skull(m, put, k=1.):
    """A horned beast's skull, looking out along h, its nose down v."""
    blob(m.bone, put, (0, 3 * k, 0), (7.6 * k, 6.6 * k, 6. * k), n=18, m=9, low=-.3)
    string(m.bone, [put(0, 1 * k, 3.4 * k), put(0, -5 * k, 4.6 * k), put(0, -11 * k, 4.2 * k), put(0, -14.6 * k, 3. * k)], [5.8 * k, 4.5 * k, 3.5 * k, 2.2 * k], 12)
    for f in (-1, 1):
        blob(m.hollow, put, (f * 3.9 * k, .9 * k, 4.4 * k), (2.3 * k, 1.9 * k, 2.2 * k), f * 24, 12, 6)
        blob(m.hollow, put, (f * 1.1 * k, -11.6 * k, 6.6 * k), (.7 * k, 1.5 * k, 1.3 * k), f * -14, 9, 5)
        string(m.bone, [put(f * 5 * k, -1 * k, 2.4 * k), put(f * 5.4 * k, -4 * k, 2.8 * k), put(f * 3.4 * k, -8 * k, 3. * k)], [1.3 * k, 1.1 * k, .8 * k], 7)
        string(m.horn, [put(f * u * k, v * k, h * k) for u, v, h in ((5, 6, 1.4), (10, 8.4, 2.4), (15, 8, 4.4), (18.6, 11.6, 6.4), (19.4, 16.6, 7.2))], [2.6 * k, 2.4 * k, 1.8 * k, 1.1 * k, .2], 9)


def fossil(m, e, s, seed):
    """What it left in the rock: a spine and its ribs."""
    put, f = on_face(e, s, 36), 1 if seed % 2 else -1
    spine = lambda t: (f * (-27 + 54 * t), 9 * math.sin(2.2 * t + .4) - 1, 1.2)
    for k in range(13):
        u, v, h = spine(k / 12)
        blob(m.bone, put, (u, v, h), (2.4, 2.9 - .09 * k, 2.4), n=10, m=5)
    for k in range(9):
        u, v, h = spine(.10 + k * .083)
        long = 19 * math.sin(math.pi * (.22 + k * .083)) + 2
        string(m.bone, [put(u, v - 1, h + 1), put(u + f * 3.4, v - long * .3, h + 2.8), put(u + f * 3.8, v - long * .7, h + 2.6), put(u + f * 1.2, v - long, h + .2)], [1.1, 1.25, 1.05, .4], 7)


def bore(m, e, s, z, R, seed):
    """One of its tunnels: ringed by its teeth, dark, spoil at the foot."""
    axis = e.n.to_3d()
    prof, r, d = [(R + 1.4, 1.), (R, .2)], R, .2
    for k in range(6):
        prof += [(r - .3, d - .5), (r - 1.5, d - 1.5), (r - .6, d - 2.3)]
        r, d = r * .93 - .3, d - 2.3
    B.lathe(m.cut, e.at(s, 0, z), axis, prof, 34)
    B.lathe(m.hollow, e.at(s, 0, z), axis, [(r + .4, d), (r * .4, d - 1), (.01, d - 1.2)], 24)
    torus(m.cut, e.at(s, .4, z), axis, R + 1.4, 2.5, 34, 8, .34)
    for k in range(5):  # teeth it broke off in the rim
        a = 6.28 * dice(seed, k, 3)
        out = e.t.to_3d() * math.cos(a) + UP * math.sin(a)
        fang(m.bone, e.at(s + (R + .6) * math.cos(a), 1.4, z + (R + .6) * math.sin(a)), -out + axis * (.5 + dice(seed, k, 4)), -axis, 6 + 4 * dice(seed, k, 5), 1.9, 7, .4)
    for k in range(9):
        x, y = e.world(s + 40 * (dice(seed, k, 6) - .5), 4 + 9 * dice(seed, k, 7) ** 2)
        stone(m.loose[k % 2], x, y, 0, 1.6 + 2.6 * dice(seed, k, 8), seed + k)


def fungus(m, e, s, seed):
    """Shelves of glowing fungus, the warren's lamps."""
    axis = e.n.to_3d()
    for k, (u, z, r) in enumerate(((0, 43, 9.4), (-8.6, 34.6, 6.6), (8.4, 32, 7.2), (-1.4, 25, 5.2), (11.6, 44.6, 4.6))):
        r *= .88 + .24 * dice(seed, k, 3)
        p = e.at(s + u, -1.4, z)
        B.lathe(m.cap, p, (0, 0, 1), [(r * 1.02, -.2), (r, .8), (r * .86, 2.), (r * .5, 3.4), (.01, 4.2)], 16, axis)
        B.lathe(m.gills, p, (0, 0, 1), [(r * .98, -.2), (r * .7, -1.3), (r * .3, -3.2), (.01, -4.4)], 16, axis)
        torus_half = [e.at(s + u + r * 1.0 * math.sin(a), -1.4 + r * 1.0 * math.cos(a), z + .3) for a in (math.pi * (q / 14 - .5) for q in range(15))]
        string(m.spore, torus_half, [.62] * 15, 6)


def boulder(m, x, y, h, seed):
    """A block of rock with a bite out of it, in a crate's place."""
    a = math.radians((45, 135, 225, 315)[int(seed * 4)] + 14 * (dice(x, y, 3) - .5))
    c, R = Vector((h * 1.12 * math.cos(a), h * 1.12 * math.sin(a), 34)), h * 1.0

    def bitten(q):
        n = .5 + .5 * math.sin(q.x * .31 + x) * math.cos(q.y * .27 + y) + .3 * math.sin(q.z * .5 + q.x * .2 + x)
        q = Vector((q.x * (.955 + .045 * n), q.y * (.955 + .045 * n), q.z + (1.3 * n if q.z > 6 else 0)))
        v = q - c
        if v.length < R and q.z > 0:  # its teeth's grooves run round the bite
            way = math.atan2(v.z, math.hypot(v.x, v.y))
            q = c + v.normalized() * (R + .9 * math.cos(way * 17))
            q.z = max(q.z, 2)
        return q
    rings = [(h * f, z) for f, z in ((.95, 0), (.97, 3), (.985, 6), (1, 9), (1, 12), (.99, 15), (.985, 18), (.98, 21), (.97, 24), (.95, 27), (.92, 29.4), (.87, 31), (.80, 32), (.72, 32.4), (.62, 32.6), (.52, 32.8), (.42, 33), (.32, 33), (.22, 33.2), (.12, 33.2), (.03, 33.2))]
    block(m.pale, x, y, rings, 64, 5., bitten)
    for k in range(4):
        b = 6.28 * dice(x, y, 20 + k)
        stone(m.loose[k % 2], x + (h - 1.5) * squarish(b) * math.cos(b), y + (h - 1.5) * squarish(b) * math.sin(b), 0, 2 + 2 * dice(x, y, 30 + k), k + x)


def warren():
    m = SimpleNamespace(cut=rock('Bored rock', (.46, .40, .345), stain=.4), hollow=Mat('Hollow', (.022, .016, .018), .9).m, bone=bone('Old bone', (.74, .67, .53)), horn=bone('Horn', (.36, .29, .23), (.12, .08, .06), .4),
                        pale=rock('Boulder', (.50, .45, .40), stain=.4), loose=[rock('Loose stone %d' % k, c, stain=.4) for k, c in enumerate(((.42, .38, .345), (.32, .30, .285)))],
                        cap=concrete('Fungus cap', (.20, .30, .33), stain=.5, rough=.5), gills=pane('Fungus gills', (.16, .82, .86), 3.4), spore=glow('Fungus edge', (.36, .95, .95), 5.))
    wall, crust, earth = rock('Bedrock', (.50, .435, .365), stain=.5), rock('Crust', (.355, .325, .295), stain=.7), concrete('Packed earth', (.120, .105, .098), stain=.7, rough=.95)
    root, moss = wood('Root', (.235, .165, .120)), [Mat('Moss %d' % k, c, .95, spec=.1).m for k, c in enumerate(((.105, .150, .115), (.135, .180, .125), (.085, .120, .105)))]
    skin = Mat('Shed skin', (.62, .50, .43), .55, 0., spec=.4)
    veins = ramp(skin, noise(skin, 5., 6., .7), .35, .7, .50, .92)
    skin.link(veins, 'Alpha')
    skin.link(mix(skin, ramp(skin, noise(skin, 1.4, 5.), .3, .7, 0, 1), (.42, .28, .25), (.70, .60, .51)), 'Base Color')
    skin = skin.m
    red, rng = glow('Red', RED, 14.), np.random.default_rng(12)

    for pts, hole in LOOPS:
        moulding(crust, pts, [(-6, 56), (-1, 57.2), (2.6, 60), (4.8, 63.6), (4.6, 68), (2.6, 71.4), (-1.4, 73), (-7, 73.4)], 6.4, 5.)
        moulding(earth, pts, [(7.4, -3), (5.8, .7), (3., 2.8), (.4, 5.8), (-5, 7.4)], 7., 6.)
    B.fill(crust, LOOPS, -7, 72.6)
    for e in EDGES:
        panels, holes = [], []
        if e in SEAMS:
            for s, l in e.modules(72.):
                x, y = e.world(s + l / 2)
                r, free = dice(x, y, 3), l > 60 and not lamped(e, s, l)
                kind = 'bore' if free and e.faces_you and r < .30 else 'skull' if free and e.faces_you and r < .42 else 'fossil' if free and e.faces_you and r < .60 else 'gnawed' if l > 60 and r < .84 else ''
                panels.append((s, l, x, y, kind))
                if kind == 'bore':
                    holes.append((s + l / 2, 32, 21.6))
        gnaws = [(s + l * (.2 + .6 * dice(x, y, 5)), 4 + 60 * (dice(x, y, 6) < .5), 20 + 9 * dice(x, y, 7)) for s, l, x, y, kind in panels if kind == 'gnawed']

        def face(s, z, e=e, holes=holes, gnaws=gnaws):
            x, y = e.world(s)
            h = x + y
            bed = z + 3.4 * soft(h, 5, 46, 2) + 1.4 * math.sin(h * .045)
            k = math.floor(bed / 8.6)
            step = lambda q: 4.4 * soft(h, q * 41., 31, 3 + q % 7) - 3.6
            t = min(1, max(0, (bed / 8.6 - k - .80) / .20))
            d = step(k) * (1 - t) + step(k + 1) * t + 1.7 * (soft(h, z, 7, 11) - .5) - 1.1 * max(0, 1 - abs(bed / 8.6 - k - .9) * 9)
            for a, b, r in gnaws:  # the grooves its teeth left, ring in ring
                q = math.hypot(s - a, z - b)
                if r - 1 < q < r + 25:
                    d += -1.1 + 1.5 * math.cos((q - r) * 2 * math.pi / 5.) * min(1, (q - r + 1) / 3, (r + 25 - q) / 3)
            for a, b, r in holes:
                q = math.hypot(s - a, z - b) - r
                if q < 7:
                    d = d * max(0, q / 7) + .6 * (1 - max(0, q / 7))
            return d
        relief(wall, e, 1, 60, face, holes, 1.7)
        for s, l, x, y, kind in panels:
            mid, seed = s + l / 2, int(x * 7 + y * 3)
            if kind == 'bore':
                bore(m, e, mid, 32, 21, seed)
            elif kind == 'skull':
                skull(m, on_face(e, mid, 34), 1.15)
            elif kind == 'fossil':
                fossil(m, e, mid, seed)
            if e.faces_you and l > 60:  # roots, hanging from the lip
                for q in range(int(4 * dice(x, y, 8))):
                    u, long, w = s + 6 + (l - 12) * dice(x + q, y, 9), 14 + 26 * dice(x, y + q, 10), dice(x, q, 11) * 6
                    if holes and any(abs(u - a) < r for a, b, r in holes):
                        long *= .4
                    string(root, [e.at(u - 3, -8, 75), e.at(u, 3, 73), e.at(u + .6, 6., 66)] + [e.at(u + 2.2 * math.sin(w + 3.4 * t), 5.4 - 2.4 * t, 66 - long * t) for t in (.25, .5, .75, 1.)], [1.2, 1.9, 1.7, 1.4, 1.1, .75, .2], 7)
    for k, (e, s) in enumerate(LAMPS):
        fungus(m, e, s, k)
        q = e.at(s, 15, 44)
        spot(q, q + e.n.to_3d() * .9 + Vector((0, 0, -1.4)), (.42, .92, .98), 210, 150, .3, 1.)

    # the tops: broken crust, moss, roots along the long walls, skins it shed; stone spires and a few great ribs round the rim
    for i, j in WALLCELLS:
        x0, y0, x1, y1 = cell(i, j)
        cx, cy = (x0 + x1) / 2, (y0 + y1) / 2
        grid(crust, on_top(cx, cy, 71.6), lambda u, v: 1. + 5. * soft(cx + u, cy - v, 15, 6) * max(0, 1 - max(abs(u), abs(v)) / 19) ** .4, -18, 18, -18, 18, 14, 14)
        for k in range(int(5 * dice(x0, y0, 23))):
            stone(m.loose[k % 2], cx + 26 * (dice(cx, cy, 40 + k) - .5), cy + 26 * (dice(cx, cy, 50 + k) - .5), 74.4, 1.6 + 3.2 * dice(cx, cy, 60 + k) ** 2, k + cx)
        if dice(x0, y0, 24) < .42:  # a cushion of moss
            a, b = cx + rng.uniform(-9, 9), cy + rng.uniform(-9, 9)
            for k in range(8):
                blob(moss[k % 3], on_top(a + rng.normal(0, 4.4), b + rng.normal(0, 3.6), 74), (0, 0, 0), (rng.uniform(2.4, 4.6), rng.uniform(2.4, 4.6), rng.uniform(1.8, 3.4)), n=9, m=4)
    for p, q, d, n, rim in tops():
        long, way, side = (q - p).length, Vector((d.x, -d.y, 0)), Vector((n.x, -n.y, 0))
        if rim:
            in_ = inward(p, n)
            for k in range(int(long / 15) + 1):
                c = p + d * k * 15 + n * 14 * (dice(k, p.x, 3) - .5)
                tall, fat = 10 + 24 * dice(c.x, c.y, 5) ** 2, 5 + 3.4 * dice(c.x, c.y, 6)
                lean = Vector((dice(k, 1, 2) - .5, dice(k, 2, 2) - .5, 0)) * .3
                string(m.loose[k % 2], [at(c.x, c.y, 71) + (UP + lean) * tall * t * U for t in (0, .22, .48, .74, .92, 1)], [fat * 1.3, fat, fat * .74, fat * .48, fat * .26, .3], 7)
            for k in range(int(long / 288) + 1):  # ribs of something it finished, five at a time
                o = 60 + k * 288
                for v in range(5):
                    if o + v * 17 > long - 10:
                        break
                    c, tall = p + d * (o + v * 17), 58 * (1 - .13 * abs(v - 2))
                    path = [at(c.x, c.y, 72) + (in_ * (-9 * math.sin(2.5 * t) + 19 * t ** 3) + UP * tall * math.sin(1.45 * t) + way * 5 * t * t) * U for t in (0, .15, .3, .45, .6, .75, .9, 1)]
                    string(m.bone, path, [3.6, 3.2, 3., 2.9, 2.6, 2.2, 1.4, .3], 9)
            continue
        for f in (-1, 1):  # roots run along it
            path = [at(*(p + d * (k * 12) + n * (f * 6 + 5 * math.sin(k * .8 + f + p.x))), 76.4 + 1.4 * math.sin(k * 1.1 + f)) for k in range(1, int(long / 12))]
            if dice(p.x, p.y, 7 + f) < .75 and len(path) > 3:
                string(root, path, [2.3 - 1.7 * k / len(path) + .3 * math.sin(k * 2.1) for k in range(len(path))], 8)
        if dice(p.x, p.y, 2) < .72:  # a skin, ringed as it was
            run, c = min(118., long * .5), p + d * long * (.22 + .3 * dice(p.x, p.y, 4))
            prof = []
            for k in range(int(run / 2.) + 1):
                t = k * 2. / run
                prof.append((13.4 * (1 - .52 * t ** 2.2) * (.90 + .10 * abs(math.sin(math.pi * k * 2 / 9)) ** .5) * (1 if k else 1.08), k * 2.))
            B.lathe(skin, at(c.x, c.y, 73.4), way, prof, 22, UP)

    # the floor: flags of bedrock, fitted by a rule that repeats every slab, earth between them
    flags = [concrete('Flag %d' % k, c, .12, .55, .74) for k, c in enumerate(((.142, .140, .152), (.168, .165, .176), (.118, .117, .130), (.155, .148, .152)))]
    B.box(earth, -120, -20, -4, 1720, 920, -.7)
    seed = {(i, j): ((i + .5 + .62 * (dice(i, j, 71) - .5)) * 24, (j + .5 + .62 * (dice(i, j, 72) - .5)) * 24) for i in range(3) for j in range(3)}
    where = lambda i, j: (seed[i % 3, j % 3][0] + 72 * (i // 3), seed[i % 3, j % 3][1] + 72 * (j // 3))
    shapes = {}
    for i in range(3):
        for j in range(3):
            c, poly = where(i, j), None
            poly = [(c[0] - 60, c[1] - 60), (c[0] + 60, c[1] - 60), (c[0] + 60, c[1] + 60), (c[0] - 60, c[1] + 60)]
            for a in range(-2, 3):
                for b in range(-2, 3):
                    if (a, b) != (0, 0):
                        o = where(i + a, j + b)
                        mx, my, dx, dy = (c[0] + o[0]) / 2, (c[1] + o[1]) / 2, o[0] - c[0], o[1] - c[1]
                        r = math.hypot(dx, dy)
                        dx, dy, mx, my = dx / r, dy / r, mx - dx / r * .75, my - dy / r * .75
                        big = [(mx + dy * 90, my - dx * 90), (mx - dy * 90, my + dx * 90), (mx - dy * 90 - dx * 200, my + dx * 90 - dy * 200), (mx + dy * 90 - dx * 200, my - dx * 90 - dy * 200)]
                        poly = clipped(poly, big)
            shapes[i, j] = c, poly
    for x in range(-118, 1718, 72):
        for y in range(18 - 72, 954, 72):
            for (i, j), (c, poly) in shapes.items():
                r, z = dice(x + i * 24, y + j * 24, 3), -.35 * dice(x + i * 24, y + j * 24, 4)
                pts, n = [(u, v) for u, v in poly][::-1], len(poly)
                put = lambda f, h: [at(x + c[0] + (u - c[0]) * f, y + c[1] + (v - c[1]) * f, h) for u, v in pts]
                t = flags[0 if r < .4 else 1 if r < .66 else 2 if r < .88 else 3]
                B.put(t, put(1, -2) + put(1, z - .5) + put(.95, z), [(b * n + k, b * n + (k + 1) % n, (b + 1) * n + (k + 1) % n, (b + 1) * n + k) for b in range(2) for k in range(n)] + [tuple(range(2 * n, 3 * n))])
    for e in EDGES:  # scree at the walls' feet
        for k in range(int(e.len / 9)):
            x, y = e.world(e.len * rng.random(), 3.5 + abs(rng.normal(0, 4.5)))
            stone(m.loose[k % 2], x, y, 0, rng.uniform(.8, 2.6), k, n=7, k=4)
    for p in D['props']:
        boulder(m, *p['pos'], p['hw'] - .6, dice(*p['pos'], 12))
    turret_mounts(m.cut, m.horn, red)
    beyond((.016, .016, .018), (.4, .9, 1.), bright=.0)
    world((.46, .54, .66), .85)
    key((1., .91, .80), 4.6, 3.2)
    return .60
