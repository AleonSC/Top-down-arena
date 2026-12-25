"""The arena mockup's weather: rain and its splashes, blown cloud, lightning, thunderheads, cloth in the wind. What hangs in the air is seen by
the camera only (it throws no shadow and lights nothing), so it can lie over a fight without changing how the fight is lit."""
from stage import *
from solids import Build
from wax import string

AIR = Build()
UP = Vector((0, 0, 1))
X0, X1, Y0, Y1 = {'play': (200, 1400, -40, 980), 'wide': (-118, 1718, -240, 1130), 'close': (440, 1560, 60, 800)}[SHOT]  # (what the shot sees)
MANY = {'play': 1., 'wide': 1.7, 'close': .8}[SHOT]


def eye():
    m = S.camera.matrix_world
    return m.translation.copy(), m.to_3x3() @ Vector((0, 1, 0)), m.to_3x3() @ Vector((0, 0, 1))  # (where, up, towards you)


# --- materials --------------------------------------------------------------------------------------------------------------------------

def film(name, hue, power, much):
    """A see-through light: `much` of it covers what's behind."""
    m = bpy.data.materials.new(name)
    m.use_nodes = True
    m.cycles.emission_sampling = 'NONE'
    n = m.node_tree
    n.nodes.clear()
    o, e, tr, mx = (n.nodes.new('ShaderNode' + x) for x in ('OutputMaterial', 'Emission', 'BsdfTransparent', 'MixShader'))
    e.inputs[0].default_value, e.inputs[1].default_value, mx.inputs[0].default_value = (*lin(hue), 1), power, much
    for a, b in ((tr.outputs[0], mx.inputs[1]), (e.outputs[0], mx.inputs[2]), (mx.outputs[0], o.inputs[0])):
        n.links.new(a, b)
    return m


def vapour(name, hue, power, much, stretch=(.55, 1.7), lo=.40, hi=.72, wall=False, bent=False):
    """Blown cloud on a card(): soft at its edges, torn along its length. wall: thick along the card's foot and gone at its far side.
    bent: for a band(), its streaks along the bend."""
    m = Mat(name)
    t = m.t
    for x in list(t.nodes):
        if x != m.out:
            t.nodes.remove(x)
    sep = m.n('ShaderNodeSeparateXYZ')
    m.link(m.coords('UV' if bent else 'Generated'), sep.inputs[0])

    def op(kind, a, b=None):
        q = m.n('ShaderNodeMath', operation=kind)
        for i, v in enumerate((a, b)):
            if isinstance(v, (int, float)):
                q.inputs[i].default_value = v
            elif v is not None:
                m.link(v, q.inputs[i])
        return q.outputs[0]

    def hump(v, soft_=.5):  # 0 at both ends, 1 in the middle
        r = m.n('ShaderNodeMapRange', interpolation_type='SMOOTHSTEP')
        r.inputs[2].default_value = soft_
        m.link(op('PINGPONG', v, .5), r.inputs[0])
        return r.outputs[0]
    fade = op('MULTIPLY', hump(sep.outputs[0], .12 if wall else .5), op('POWER', op('SUBTRACT', 1., sep.outputs[1]), 1.6) if wall else hump(sep.outputs[1]))
    who = m.n('ShaderNodeObjectInfo')
    p = m.n('ShaderNodeMapping')
    p.inputs['Scale'].default_value = (stretch[0], stretch[1], 1.)
    m.link(m.coords('UV') if bent else m.coords(), p.inputs[0])
    shift = m.n('ShaderNodeVectorMath', operation='ADD')
    m.link(p.outputs[0], shift.inputs[0])
    m.link(op('MULTIPLY', who.outputs['Random'], 91.), shift.inputs[1])
    f = m.n('ShaderNodeTexNoise', Scale=1., Detail=5., Roughness=.58, Distortion=.6)
    m.link(shift.outputs[0], f.inputs['Vector'])
    k = op('MULTIPLY', op('MULTIPLY', ramp(m, f.outputs[0], lo, hi, 0, 1), fade), much)
    e, tr, mx = m.n('ShaderNodeEmission'), m.n('ShaderNodeBsdfTransparent'), m.n('ShaderNodeMixShader')
    e.inputs[0].default_value, e.inputs[1].default_value = (*lin(hue), 1), power
    m.link(k, mx.inputs[0])
    m.link(tr.outputs[0], mx.inputs[1])
    m.link(e.outputs[0], mx.inputs[2])
    m.link(mx.outputs[0], m.out.inputs[0])
    m.m.cycles.emission_sampling = 'NONE'
    return m.m


def unseen(o):
    """In the picture only: no shadow, no light, no reflection."""
    o.visible_shadow = o.visible_diffuse = o.visible_glossy = o.visible_transmission = False


def air():
    for o in AIR.done('Air'):
        unseen(o)


# --- rain, cloud, lightning ----------------------------------------------------------------------------------------------------------------

def rain(n=2600, hue=(.70, .82, 1.), much=.34, slant=.55, long=(24, 60), wide=.62, power=.9, seed=1, high=190, keep=None):
    """Rain, blown east: streaks thin at their tails."""
    rng, (at_, _, _) = np.random.default_rng(seed), eye()
    way = Vector((slant, .06, -1.)).normalized()
    mats = [film('Rain', hue, power, much), film('Rain, far', hue, power * .8, much * .55)]
    for i in range(int(n * MANY)):
        p = at(rng.uniform(X0 - 60, X1), rng.uniform(Y0, Y1), rng.uniform(3, high))
        x, y = p.x / U + MID[0], MID[1] - p.y / U
        if (p - at_).length < (5. if SHOT == 'close' else 3.) or keep and not keep(x, y):
            continue
        side = way.cross(p - at_).normalized() * wide * U * .5 * rng.uniform(.6, 1.3)
        AIR.put(mats[i % 2], [p - way * rng.uniform(*long) * U, p - side, p + side], [(0, 1, 2)])


def splashes(n=2200, hue=(.74, .85, 1.), much=.5, floor_z=.3, top_z=72.6, seed=2, size=1.):
    """Where drops land: three drops of spray thrown up, on the floor and the wall tops."""
    near = SHOT == 'close'  # (finer there, or they read as tufts of grass)
    rng, m, size = np.random.default_rng(seed), film('Splash', hue, .9, much * (.7 if near else 1.)), size * (.42 if near else 1.)
    for i in range(int(n * MANY)):
        x, y = rng.uniform(max(-100, X0), min(1700, X1)), rng.uniform(max(-10, Y0), min(910, Y1))
        p, k = at(x, y, top_z if solid(x, y) else floor_z), rng.uniform(.6, 1.25) * size
        a0 = rng.uniform(0, 6.28)
        for q in range(3):
            a = a0 + 2.09 * q
            out, side = Vector((math.cos(a), math.sin(a), 0)), Vector((-math.sin(a), math.cos(a), 0))
            AIR.put(m, [p + out * .5 * k * U - side * .4 * k * U, p + out * .5 * k * U + side * .4 * k * U, p + (out * 2.5 + UP * 3.1) * k * U], [(0, 1, 2)])


def card(mat, M, w, h):
    me = bpy.data.meshes.new('Card')
    me.from_pydata([(-w * U / 2, 0, 0), (w * U / 2, 0, 0), (w * U / 2, h * U, 0), (-w * U / 2, h * U, 0)], [], [(0, 1, 2, 3)])
    me.materials.append(mat)
    o = bpy.data.objects.new('Card', me)
    o.matrix_world = M
    S.collection.objects.link(o)
    unseen(o)
    return o


def scud(mat, n, z=(80, 150), size=((220, 460), (50, 110)), seed=3, keep=None, tilt=4.):
    """Torn cloud racing over the arena, on cards that face you. keep(x, y) False: not there."""
    rng, (_, up, to) = np.random.default_rng(seed), eye()
    k = 0
    for _ in range(n * 6):
        x, y = rng.uniform(X0, X1), rng.uniform(Y0, Y1)
        if keep and not keep(x, y):
            continue
        w, h = rng.uniform(*size[0]), rng.uniform(*size[1])
        r = Matrix.Rotation(math.radians(rng.normal(0, tilt)), 3, to)
        M = Matrix((r @ Vector((1, 0, 0)), r @ up, to)).transposed().to_4x4()
        card(mat, Matrix.Translation(at(x, y, rng.uniform(*z)) - up * h * U / 2) @ M, w, h)
        k += 1
        if k >= n:
            break


def band(mat, path, n=40):
    """A band of cloud along a path: path(q) gives its two edges (Blender) for q in 0-1."""
    vs = [p for k in range(n + 1) for p in path(k / n)]
    me = bpy.data.meshes.new('Band')
    me.from_pydata(vs, [], [(2 * i, 2 * i + 2, 2 * i + 3, 2 * i + 1) for i in range(n)])
    uv = me.uv_layers.new()
    for l in me.loops:
        uv.data[l.index].uv = (l.vertex_index // 2 / n, l.vertex_index % 2)
    me.materials.append(mat)
    o = bpy.data.objects.new('Band', me)
    S.collection.objects.link(o)
    unseen(o)


def ground_mist(mat, deep=34., z=3., least=30., over=8.):
    """Mist lying along the foot of every wall."""
    for i, e in enumerate(EDGES):
        if e.len < least:
            continue
        t, n = e.t.to_3d(), e.n.to_3d()
        card(mat, Matrix.Translation(e.at(e.len / 2, 1, z + .23 * (i % 9))) @ Matrix((t, n, t.cross(n))).transposed().to_4x4(), e.len + over, deep)


def jagged(a, b, rng, wild=.17, times=5):
    pts = [Vector(a), Vector(b)]
    for _ in range(times):
        new = [pts[0]]
        for p, q in zip(pts, pts[1:]):
            d = q - p
            side = d.orthogonal().normalized()
            turn = Matrix.Rotation(rng.uniform(0, 6.28), 3, d.normalized())
            new += [(p + q) / 2 + turn @ side * d.length * rng.normal(0, wild), q]
        pts = new
    return pts


def bolt(mats, a, b, rng, r=2.2, forks=6, wild=.13, flash=900., hue=(.62, .76, 1.)):
    """Lightning from a down to b (Blender), forking, and the light it throws where it hits."""
    pts = jagged(a, b, rng, wild)
    n = len(pts)
    string(mats[0], pts, [r * (1 - .45 * k / n) for k in range(n)], 6)
    for _ in range(forks):
        k = int(rng.integers(n // 6, n * 4 // 5))
        way = (Vector(b) - Vector(a)).normalized() + Vector(rng.normal(0, .55, 3))
        long = (Vector(b) - Vector(a)).length * rng.uniform(.16, .36)
        q = jagged(pts[k], pts[k] + way.normalized() * long, rng, .16, 4)
        string(mats[1], q, [r * .52 * (1 - .85 * i / len(q)) for i in range(len(q))], 5)
        i = len(q) // 2
        q2 = jagged(q[i], q[i] + (way + Vector(rng.normal(0, .6, 3))).normalized() * long * .45, rng, .16, 3)
        string(mats[1], q2, [r * .3 * (1 - .85 * j / len(q2)) for j in range(len(q2))], 5)
    if flash:
        L = bpy.data.lights.new('Flash', 'POINT')
        L.energy, L.color, L.shadow_soft_size = flash, lin(hue), .3
        o = bpy.data.objects.new('Flash', L)
        o.location = Vector(b) + UP * 34 * U
        o.visible_camera = False
        S.collection.objects.link(o)


def strike_tops(mats, wants, rng, z=73., high=300, r=2., flash=1500., hue=(.62, .76, 1.)):
    """Lightning coming down on the wall tops nearest the places wanted: [(x, y)]."""
    for x, y in wants:
        mids = [((LX[i] + LX[i + 1]) / 2, (LY[j] + LY[j + 1]) / 2) for i, j in WALLCELLS]
        b = at(*min(mids, key=lambda c: (c[0] - x) ** 2 + (c[1] - y) ** 2), z)
        bolt(mats, b + Vector((rng.uniform(-70, 70), rng.uniform(-10, 40), high)) * U, b, rng, r, 7, .13, flash, hue)


def bolt_lights(hue=(.56, .72, 1.)):
    return glow('Bolt', (.88, .94, 1.), 46., sample=False), glow('Bolt, forks', hue, 17., sample=False)


# --- cloud with a shape ---------------------------------------------------------------------------------------------------------------------

def heap(u, v, layers, seed=3):
    """Billows over a plane, creased where they meet: layers [(size, height)]. u, v are arrays."""
    z, rng = np.zeros_like(u), np.random.default_rng(seed)
    for size, high in layers:
        cells = rng.random((61, 89, 3))
        a, b = u / size + 40, v / size + 40
        i, j = np.floor(a).astype(int), np.floor(b).astype(int)
        best = np.zeros(u.shape)
        for di in (-1, 0, 1):
            for dj in (-1, 0, 1):
                c = cells[(j + dj) % 61, (i + di) % 89]
                off = (i + di + c[..., 0] - a) ** 2 + (j + dj + c[..., 1] - b) ** 2
                best = np.maximum(best, (.5 + .7 * c[..., 2]) * np.sqrt(np.clip(1. - off, 0, None)))
        z += high * best
    return z


def cloud(name, dark, pale, hue=(.40, .52, 1.), power=0., scale=.35, lo=.55, hi=.72, deep=.5):
    """Thundercloud: dull in its creases, paler where it swells, lightning somewhere inside it."""
    m = Mat(name, pale, 1., 0., spec=0.)
    ao = m.n('ShaderNodeAmbientOcclusion', samples=6, Distance=deep)
    m.link(mix(m, ramp(m, ao.outputs['AO'], .22, .86, 0, 1), dark, pale), 'Base Color')
    if power:
        m.set('Emission Color', (*lin(hue), 1))
        m.link(ramp(m, noise(m, scale, 2., .5), lo, hi, 0, power), 'Emission Strength')
    bump(m, (noise(m, 2.6, 5., .6), .35, .06))
    return m.m


def grid(mat, pts, n, m, build=None, skip=None):
    """A sheet of (n + 1) by (m + 1) places, row after row."""
    (build or B).put(mat, pts, [(j * (n + 1) + i, j * (n + 1) + i + 1, (j + 1) * (n + 1) + i + 1, (j + 1) * (n + 1) + i) for j in range(m) for i in range(n) if not (skip and skip(i, j))])


def cloud_face(mat, e, layers, z0=0., z1=62., d=-2., step=2.6, seed=3, squash=1.):
    """A wall face of heaped cloud."""
    x0, y0 = e.world(0)
    n, k = max(3, round(e.len / step)), max(4, round((z1 - z0) / step))
    s, z = np.meshgrid(np.linspace(0, e.len, n + 1), np.linspace(z0, z1, k + 1))
    h = d + heap(s + x0 * 1.31 + y0 * 2.17, z * squash + 200, layers, seed)
    h = np.where((s <= .01) | (s >= e.len - .01), np.minimum(h, 1.), h)
    grid(mat, [e.at(a, b, c) for a, b, c in zip(s.ravel(), h.ravel(), z.ravel())], n, k)


PUFFS = {}


def puff_shape(seed, n=44, m=24):
    """A cauliflower head of cloud, about 1 across its half: heaps on heaps. Six are made and turned about."""
    if seed not in PUFFS:
        rng, vs = np.random.default_rng(seed), []
        q, b = np.meshgrid(math.pi * (np.arange(m + 1) / m - .5), 2 * math.pi * np.arange(n) / n, indexing='ij')
        u = np.stack((np.cos(q) * np.cos(b), np.cos(q) * np.sin(b), np.sin(q)), -1)
        r = np.full(q.shape, .62)
        for count, wide, high in ((9, .95, .32), (30, .50, .13), (110, .26, .045)):
            c = rng.normal(0, 1, (count, 3))
            c /= np.linalg.norm(c, axis=1)[:, None]
            off = np.arccos(np.clip(u @ c.T, -1, 1)) / (wide * rng.uniform(.75, 1.2, count))
            r += high * np.sqrt(np.clip(1 - off ** 2, 0, None)).max(-1)
        PUFFS[seed] = (u * r[..., None]).reshape(-1, 3), [(j * n + i, j * n + (i + 1) % n, (j + 1) * n + (i + 1) % n, (j + 1) * n + i) for j in range(m) for i in range(n)]
    return PUFFS[seed]


def puff(mat, p, size, rng, squash=.8, flat=None):
    """One head of cloud at p (Blender), size units across its half; flat: a height (units) it can't sink below."""
    vs, fs = puff_shape(int(rng.integers(6)))
    a = rng.uniform(0, 6.28)
    R = np.array(((math.cos(a), -math.sin(a), 0), (math.sin(a), math.cos(a), 0), (0, 0, squash)))
    w = vs @ R.T * size * U + np.array(p)
    if flat is not None:
        w[:, 2] = np.maximum(w[:, 2], flat * U)
    B.put(mat, w.tolist(), fs)


def bank(mat, a, b, size, rng, every=.8, z=0., squash=.75, flat=None):
    """Heads of cloud side by side from a to b (Blender), bigger towards the middle."""
    d = Vector(b) - Vector(a)
    n = max(1, round(d.length / U / (size * every)))
    for k in range(n + 1):
        t = k / n
        big = size * (.55 + .5 * math.sin(math.pi * t)) * rng.uniform(.75, 1.2)
        puff(mat, Vector(a) + d * t + Vector((rng.normal(0, .12), rng.normal(0, .12), 0)) * size * U + UP * (z + big * rng.uniform(-.1, .35)) * U, big, rng, squash, flat)


def thunderhead(mat, x, y, z, size, rng, n=26, flat=.75):
    """A tower of cloud: big heads low and wide, smaller ones piled on them."""
    for k in range(n):
        t = (k / n) ** .8
        a, r = rng.uniform(0, 6.28), size * (1 - .72 * t) * math.sqrt(rng.uniform(.05, 1))
        puff(mat, at(x + r * math.cos(a) * 1.25, y + r * math.sin(a), z + size * 1.9 * t * flat), size * (.52 - .26 * t) * rng.uniform(.75, 1.25), rng, .85)


# --- cloth ----------------------------------------------------------------------------------------------------------------------------------

def sheet(mat, a, b, down, blow, seed=0, n=14, m=12, torn=.0, wave=1.6, belly=0.):
    """Cloth held along a-b (Blender), hanging `down` and blown by `blow` (both in units). torn: how much of its free end is in rags."""
    a, b, down, blow = Vector(a), Vector(b), Vector(down) * U, Vector(blow) * U
    out = (b - a).cross(down).normalized() * U
    pts = []
    for j in range(m + 1):
        t = j / m
        for i in range(n + 1):
            s = i / n
            p = a.lerp(b, s) + down * (t - .12 * t * t) + blow * t ** 1.6
            p += out * wave * t ** .7 * (math.sin(9 * s + 5 * t + seed) + .6 * math.sin(17 * s - 4 * t + 2.3 * seed))
            p += blow.normalized() * U * belly * math.sin(math.pi * s) * math.sin(math.pi * min(1, t * 1.1)) if belly else Vector((0, 0, 0))
            pts.append(p)
    rag = [1 - torn * (.25 + .75 * dice(i // 2, seed * 13 + 5, 3)) for i in range(n)]
    grid(mat, pts, n, m, skip=lambda i, j: (j + 1) / m > rag[i] + .001 or torn and dice(i, j, seed * 7 + 1) < torn * .10)
