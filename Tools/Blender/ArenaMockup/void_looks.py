"""The arena mockup's second looks for the Singularity, plainer and out in space: horizon (inside the hole itself: walls as black as its shadow, each
edged in bent light, stars under a glass floor, its disc burning all round) and moon (a piece of a moon it has broken: rock and dust in hard sunlight)."""
from stage import *
from chapel import cut, ringed
from hole_looks import COOL, VIOLET, circle, heat, turned
from looks import LAMPS, key
from reaper_looks import lit
from wax import around, on_top
from mathutils import noise as N

X0, Y0, X1, Y1 = min(b[0] for b in D['boxes']), min(b[1] for b in D['boxes']), max(b[2] for b in D['boxes']), max(b[3] for b in D['boxes'])


def soften(x):
    x = min(1., max(0., x))
    return x * x * (3 - 2 * x)


def mesh(name, mat, vs, fs, cols=None, glows=None, angle=40.):
    """A mesh of its own, a colour (and a light, which may pass 1) at each corner."""
    me = bpy.data.meshes.new(name)
    me.from_pydata(vs, [], fs)
    for key_, q in (('Col', cols), ('Glow', glows)):
        if q is not None:
            me.color_attributes.new(key_, 'FLOAT_COLOR', 'POINT').data.foreach_set('color', np.c_[np.array(q, np.float32), np.ones(len(q))].astype(np.float32).ravel())
    me.materials.append(mat)
    me.shade_smooth()
    me.set_sharp_from_angle(angle=math.radians(angle))
    o = bpy.data.objects.new(name, me)
    S.collection.objects.link(o)
    return o


def walk(pts, step):
    """An outline in short steps: [(place, way out, how far along)], a corner's way out reaching both its faces."""
    out, m, far = [], len(pts), 0.
    for k in range(m):
        a, b, z = pts[k], pts[(k + 1) % m], pts[k - 1]
        t, back = (b - a).normalized(), (a - z).normalized()
        n0, n1 = Vector((back.y, -back.x)), Vector((t.y, -t.x))
        l = (b - a).length
        cuts = max(1, round(l / step))
        out.append((a, n0 + n1, far))
        out += [(a + (b - a) * q / cuts, n1, far + l * q / cuts) for q in range(1, cuts)]
        far += l
    return out


def strips(rows, n):
    """The faces between rows of n places round a closed outline, bottom to top."""
    return [(j * n + i, j * n + (i + 1) % n, (j + 1) * n + (i + 1) % n, (j + 1) * n + i) for j in range(rows - 1) for i in range(n)]


def bl(p, z):
    """An outline's place (x, -y), in Blender."""
    return ((p.x - MID[0]) * U, (p.y + MID[1]) * U, z * U)


def starry(bright=1., cloud=((.020, .024, .060), (.10, .06, .20))):
    """Stars in the sky the camera sees (after world())."""
    t = S.world.node_tree
    seen = [n for n in t.nodes if n.type == 'BACKGROUND'][-1]
    new, link = t.nodes.new, t.links.new
    co = new('ShaderNodeTexCoord')
    v, r, sep, m, mx, f = (new('ShaderNode' + k) for k in ('TexVoronoi', 'MapRange', 'SeparateColor', 'Math', 'Mix', 'TexNoise'))
    v.inputs['Scale'].default_value = 210. if SHOT != 'close' else 120.
    link(co.outputs['Generated'], v.inputs['Vector'])
    for i, q in enumerate((.02, .075, 1., 0.)):
        r.inputs[i + 1].default_value = q
    link(v.outputs[0], r.inputs[0])
    link(v.outputs['Color'], sep.inputs[0])
    p = new('ShaderNodeMath')
    p.operation, p.inputs[1].default_value = 'POWER', 5.
    link(sep.outputs[0], p.inputs[0])
    m.operation = 'MULTIPLY'
    link(r.outputs[0], m.inputs[0])
    link(p.outputs[0], m.inputs[1])
    f.inputs['Scale'].default_value, f.inputs['Detail'].default_value = 2.4, 6.
    link(co.outputs['Generated'], f.inputs['Vector'])
    g = new('ShaderNodeMapRange')
    g.inputs[1].default_value, g.inputs[2].default_value = .5, .78
    link(f.outputs[0], g.inputs[0])
    c = new('ShaderNodeMix')
    for x in (mx, c):
        x.data_type = 'RGBA'
    c.inputs[6].default_value, c.inputs[7].default_value = (*lin(cloud[0]), 1), (*lin(cloud[1]), 1)
    link(g.outputs[0], c.inputs[0])
    link(m.outputs[0], mx.inputs[0])
    link(c.outputs[2], mx.inputs[6])
    mx.inputs[7].default_value = (7., 7., 8., 1)
    link(mx.outputs[2], seen.inputs[0])
    seen.inputs[1].default_value = bright


# --- horizon: inside the hole -------------------------------------------------------------------------------------------------------------

def gas(name, color=(.010, .009, .016), rough=.2, power=1.):
    """Black glass, lit by the light painted on its mesh."""
    m = Mat(name, color, rough, 0., spec=.5)
    a = m.n('ShaderNodeAttribute', attribute_name='Glow')
    m.link(a.outputs[0], 'Emission Color').set('Emission Strength', power)
    return m.m


def flow(p, u, seed=0.):
    """How bright the light runs here: long threads along the wall, `u` across them, and slow bright stretches."""
    q = Vector((p.x * .006, p.y * .006, seed))
    slow = .5 + .5 * N.noise(q)
    thread = .5 + .5 * N.noise(Vector((p.x * .018, p.y * .018, u * .85 + seed)))
    fine = .5 + .5 * N.noise(Vector((p.x * .03 + 40, p.y * .03, u * 2.6 + seed)))
    return (.22 + 2.1 * slow ** 2.2) * (.35 + .9 * thread) * (.6 + .7 * fine)


def under_glass():
    """The floor: dark glass, stars and thin cloud below it."""
    m = Mat('Night glass', (.012, .013, .024), .34, 0., spec=.22)
    big = noise(m, .075, 7., .60, 1.4)
    band = noise(m, .032, 3., .5, .6)
    k = m.n('ShaderNodeMath', operation='MULTIPLY')
    m.link(ramp(m, big, .42, .74, 0, 1), k.inputs[0])
    m.link(ramp(m, band, .40, .62, .15, 1), k.inputs[1])
    rose = noise(m, .055, 5., .6, 2.)
    c = mix(m, k.outputs[0], (.040, .050, .105), mix(m, ramp(m, rose, .50, .66, 0, 1), (.13, .29, .48), (.36, .20, .50)))
    for scale, size, lo, tint in ((.62, .034, .55, (2.5, 2.6, 2.8)), (1.5, .050, .70, (1.7, 1.9, 2.4)), (3.4, .080, .60, (1.0, 1.2, 1.6))):
        v = m.n('ShaderNodeTexVoronoi', Scale=scale)
        m.link(m.coords(), v.inputs['Vector'])
        sep = m.n('ShaderNodeSeparateColor')
        m.link(v.outputs['Color'], sep.inputs[0])
        q = m.n('ShaderNodeMath', operation='MULTIPLY')
        m.link(ramp(m, v.outputs[0], size * .35, size, 1, 0), q.inputs[0])
        m.link(ramp(m, sep.outputs[0], lo, 1., 0, 1), q.inputs[1])
        c = mix(m, q.outputs[0], c, tint)
    m.link(c, 'Emission Color').set('Emission Strength', .85)
    return m.m


def disc_round(gap=1.0, wide=17.):
    """The disc, burning all round outside the arena: its heat falls with the way out from the walls, in threads that run round it."""
    m = Mat('Disc', (0, 0, 0), 1., 0., spec=0.)
    sep = m.n('ShaderNodeSeparateXYZ')
    m.link(m.coords(), sep.inputs[0])

    def op(kind, a, b=0.):
        q = m.n('ShaderNodeMath', operation=kind)
        for i, v in enumerate((a, b)):
            if isinstance(v, (int, float)):
                q.inputs[i].default_value = v
            else:
                m.link(v, q.inputs[i])
        return q.outputs[0]
    x, y = sep.outputs[0], sep.outputs[1]
    qx = op('MAXIMUM', op('SUBTRACT', op('ABSOLUTE', x), (X1 - X0) / 2 * U - 3), 0.)
    qy = op('MAXIMUM', op('SUBTRACT', op('ABSOLUTE', y), (Y1 - Y0) / 2 * U - 3), 0.)
    d = op('SUBTRACT', op('SQRT', op('ADD', op('MULTIPLY', qx, qx), op('MULTIPLY', qy, qy))), 3.)
    r = op('SQRT', op('ADD', op('MULTIPLY', x, x), op('MULTIPLY', y, y)))
    v = m.n('ShaderNodeCombineXYZ')
    for i, q in enumerate((op('MULTIPLY', d, .9), op('MULTIPLY', op('DIVIDE', x, r), 1.5), op('MULTIPLY', op('DIVIDE', y, r), 1.5))):
        m.link(q, v.inputs[i])
    f = m.n('ShaderNodeTexNoise', Scale=1.7, Detail=6., Roughness=.62, Distortion=.35)
    m.link(v.outputs[0], f.inputs['Vector'])
    col = m.n('ShaderNodeValToRGB')
    e = col.color_ramp.elements
    stops = [(k / 7, heat(.10 + .90 * k / 7)) for k in range(8)]
    e[0].position, e[0].color, e[1].position, e[1].color = 0, (*lin(stops[0][1]), 1), 1, (*lin(stops[-1][1]), 1)
    for p, c in stops[1:-1]:
        e.new(p).color = (*lin(c), 1)
    along = op('DIVIDE', op('SUBTRACT', d, gap), wide)
    m.link(op('ADD', along, op('MULTIPLY', op('SUBTRACT', f.outputs[0], .5), .5)), col.inputs[0])
    m.link(col.outputs[0], 'Emission Color')
    fade = op('POWER', op('MAXIMUM', op('SUBTRACT', 1., along), 0.), 2.2)
    thread = op('POWER', ramp(m, f.outputs[0], .30, .72, 0, 1), 1.7)
    start = ramp(m, d, gap, gap + .8, 0, 1)
    m.link(op('MULTIPLY', op('MULTIPLY', fade, op('ADD', op('MULTIPLY', thread, 2.4), .05)), start), 'Emission Strength')
    B.box(m.m, X0 - 1500, Y0 - 1300, -64, X1 + 1500, Y1 + 1300, -60)


def horizon():
    black, void_ = gas('Shadow glass'), Mat('Shadow', (.003, .002, .005), 1., 0., spec=0.).m
    foot = glow('Foot line', (.56, .40, 1.), 1.1)
    zs = [0, 3, 8, 16, 26, 36, 44, 50, 54, 57, 59.5, 61.5, 63.3, 65]
    for i, (pts, hole) in enumerate(LOOPS):
        way = walk(pts, 5.)
        n, vs, light = len(way), [], []
        for z in zs:  # the face: a blade, hollow, the edge's light sinking down it
            f = z / 65
            out = 2.6 * f ** 7 + 1.6 * (1 - f) ** 9 - 1.4 * math.sin(math.pi * f)
            for p, o, s in way:
                vs.append(bl(p + o * out, z))
                deep = 65 - z
                k = (1.1 * math.exp(-deep / 3.) + .42 * math.exp(-deep / 17.)) * flow(p, z * .20, i)
                light.append([v * k for v in lin(heat(.20 + min(.62, deep / 40)))])
        mesh('Face', black, vs, strips(len(zs), n), glows=light, angle=60)
        wide = 34 if i == RIM else 11.
        us = [wide * (k / 26) ** 1.2 for k in range(27)]
        vs, light = [], []
        for u in us:  # the light lying on the top, hot at the edge
            for p, o, s in way:
                vs.append(bl(p - o * (u - .4), 70.9))
                q = u / wide
                k = 1.9 * (1 - q) ** 1.8 * flow(p, u * (.55 if i == RIM else 1.1), 7 + i) * (.25 + 1.5 * soften(1.2 * N.noise(Vector((p.x * .012, p.y * .012, u * (1.1 if i == RIM else 2.2) + i))) + .45))
                light.append([v * k for v in lin(heat(.20 + .66 * q))])
        mesh('Edge light', black, vs, strips(len(us), n), glows=light)
        vs, light, lip = [], [], [(2.6, 65), (3.2, 66.2), (3.3, 67.6), (2.7, 69.2), (1.6, 70.3), (.2, 70.9)]
        for q, (out, z) in enumerate(lip):  # the edge itself, white hot, brighter where the light comes toward you
            for p, o, s in way:
                vs.append(bl(p + o * out, z))
                k = (.7, 1.3, 4.2, 2.6, 1.0, .9)[q] * (.25 + .95 * flow(p, 0., 3 + i))
                light.append([v * k for v in lin(heat(.05 + .05 * abs(q - 2.4)))])
        mesh('Edge', black, vs, strips(len(lip), n), glows=light)
        B.sweep(foot, pts, [(2.2, .2), (3.1, .2)])
    B.fill(void_, LOOPS, -1., 70.6)
    smear = [glow('Smeared star %d' % k, c, p) for k, (c, p) in enumerate((((.80, .88, 1.), .55), ((.66, .60, 1.), .5), ((1., .80, .72), .42)))]
    for e in EDGES:  # the stars behind, drawn out into arcs by the wall
        for k in range(int(e.len / 30)):
            s, z, long = e.len * dice(e.a.x + 3 * k, e.a.y, 11), 7 + 45 * dice(e.a.x + k, e.a.y, 12), 10 + 34 * dice(e.a.x + k, e.a.y, 13) ** 1.8
            s0, s1 = max(3., s - long / 2), min(e.len - 3., s + long / 2)
            if s1 - s0 < 3:
                continue
            m, fat = 14, .12 + .20 * dice(e.a.x + k, e.a.y, 14)
            line = []
            for q in range(m + 1):
                f = q / m * 2 - 1
                u, w = s0 + (s1 - s0) * q / m, fat * (1 - f * f) ** .5 + .02
                line.append((u, z + .008 * (u - s) ** 2, w))
            face_ = lambda v: 2.6 * (v / 65) ** 7 + 1.6 * (1 - v / 65) ** 9 - 1.4 * math.sin(math.pi * v / 65) + .25
            B.put(smear[int(dice(e.a.x + k, e.a.y, 15) * 3)], [e.at(u, face_(v), v - w) for u, v, w in line] + [e.at(u, face_(v), v + w) for u, v, w in line], [(q, q + 1, m + 2 + q, m + 1 + q) for q in range(m)])

    B.box(under_glass(), X0 + 2, Y0 + 2, -4, X1 - 2, Y1 - 2, 0)
    faint, thin = glow('Bent space', (.40, .56, 1.), .22), glow('Middle ring', (.70, .82, 1.), .60)
    mid = on_top(800, 450, 0)
    r = 104.
    ringed(thin, mid, r, r + 1.1, .08, 160)
    for k in range(9):  # how space bends here: rings closer the nearer the middle
        r *= 1.27
        place = [(q * math.cos(a), q * math.sin(a)) for a in (2 * math.pi * i / 240 for i in range(240)) for q in (r, r + .55)]
        inside = lambda i: all(X0 + 4 < 800 + u < X1 - 4 and Y0 + 4 < 450 + v < Y1 - 4 for u, v in place[2 * i:2 * i + 2])
        B.put(faint, [mid(u, v, .08) for u, v in place], [(2 * i, 2 * i + 1, 2 * j + 1, 2 * j) for i, j in ((i, (i + 1) % 240) for i in range(240)) if inside(i) and inside(j)])
    ringed(faint, mid, 74, 74.6, .08, 120)
    ringed(faint, mid, 50, 50.6, .08, 100)

    cold, trail = glow('Star edge', (.50, .68, 1.), .75), [glow('Star trail %d' % k, c, p) for k, (c, p) in enumerate((((.86, .92, 1.), 1.3), ((.62, .76, 1.), .9), ((1., .84, .72), .9)))]
    cube = Mat('Monolith', (.022, .026, .042), .16, 0., spec=.6).m
    for p in D['props']:  # a block of black glass, a night's stars turning in its top
        x, y = p['pos']
        h, z = p['hw'] - .8, 34
        B.box(cube, x - h, y - h, 1.2, x + h, y + h, z, 1.5, cold)
        put = on_top(x, y, z)
        for k in range(17):
            q, a = 2.4 + 15.6 * (k + .6 * dice(x, y, k)) / 17, 2 * math.pi * dice(x, y, 40 + k)
            long, wide = 1.3 + 1.2 * dice(x, y, 80 + k), .12 + .16 * dice(x, y, 120 + k)
            m = max(6, int(long * q / 1.4))
            arc = [((q + o) * math.cos(a + long * i / m), (q + o) * math.sin(a + long * i / m)) for o, way in ((wide, range(m + 1)), (-wide, range(m, -1, -1))) for i in way]
            cut(trail[int(dice(x, y, 160 + k) * 3)], put, arc, .02, .10)
        cut(trail[0], put, circle(.7, 10), .02, .1)
    turret_mounts(cube, cold, glow('Red', RED, 14.))
    disc_round()
    world((.40, .46, .80), .42)
    starry(1.)
    key((.92, .92, 1.), 2.6, 2.2)
    return .55


# --- moon: a piece of a broken moon --------------------------------------------------------------------------------------------------------

def stone(p, size, tilt=.55, seed=0.):
    """Broken rock: each lump a flat face of its own: (how far out -1 to 1, how near a crack 0-1, the lump's own 0-1)."""
    q = p / size + Vector((seed, seed * 1.7, 0))
    d, at_ = N.voronoi(q)
    face = []
    for c in at_[:2]:
        own = N.cell(c * 5.17 + Vector((.3, .7, .1)))
        face.append((own - .5 + (q - c).dot(N.cell_vector(c * 7.31 + Vector((.5, .5, .5))) - Vector((.5, .5, .5))) * 2 * tilt, own))
    k = .5 + .5 * soften((d[1] - d[0]) / .16)  # (they meet halfway, so no step between them)
    return face[0][0] * k + face[1][0] * (1 - k), soften(1 - (d[1] - d[0]) / .16), face[0][1] * k + face[1][1] * (1 - k)


def bowl(q):
    """A crater's section, q from its middle: -1 at the bottom, a lip at 1, dying away by 1.7."""
    if q < 1:
        return -1 + 1.32 * soften((q - .25) / .75) if q > .25 else -1.
    return .32 * (1 - soften((q - 1) / .7))


class Craters:
    def __init__(self, places):
        self.c, self.near = places, {}
        for c in places:
            x, y, r, d = c
            for i in range(int((x - 1.7 * r) // 60), int((x + 1.7 * r) // 60) + 1):
                for j in range(int((y - 1.7 * r) // 60), int((y + 1.7 * r) // 60) + 1):
                    self.near.setdefault((i, j), []).append(c)

    def at(self, x, y):
        """The ground's height here, and how fresh the dust is (thrown out round a crater)."""
        h = fresh = 0.
        for cx, cy, r, d in self.near.get((int(x // 60), int(y // 60)), ()):
            q = math.hypot(x - cx, y - cy) / r
            if q < 1.7:
                q *= 1 + .10 * N.noise(Vector((x * .05, y * .05, cx)))
                h += bowl(q) * d
                fresh = max(fresh, 1 - abs(q - 1.05) / .6)
        return h, fresh


def dust(name, rough=.95):
    """Moon rock and dust, its colour painted on the mesh, grit in its surface; violet light down in the cracks."""
    m = Mat(name, (.5, .5, .5), rough, 0., spec=.12)
    a, g = m.n('ShaderNodeAttribute', attribute_name='Col'), m.n('ShaderNodeAttribute', attribute_name='Glow')
    big, mid, fine = noise(m, .55, 6., .65), noise(m, 5., 7., .7), noise(m, 30., 4., .7)
    k = m.n('ShaderNodeMix', data_type='RGBA', blend_type='MULTIPLY')
    k.inputs[0].default_value = 1.
    m.link(a.outputs[0], k.inputs[6])
    m.link(mix(m, ramp(m, big, .3, .7, 0, 1), (.80, .80, .82), (1., 1., 1.)), k.inputs[7])
    m.link(k.outputs[2], 'Base Color')
    m.link(g.outputs[0], 'Emission Color').set('Emission Strength', 1.)
    bump(m, (mid, .55, .035), (fine, .35, .010))
    return m.m


def moon():
    rock, floor_ = dust('Moon rock'), dust('Moon dust')
    pale, deep_, grey = lin((.69, .685, .68)), lin((.30, .30, .33)), lin((.60, .598, .60))
    ground, bright = lin((.335, .335, .352)), lin((.50, .50, .515))
    violet, white = lin((.62, .36, 1.)), lin((.94, .84, 1.))

    dents = []
    for i, j in WALLCELLS:
        x, y = LX[i] + 18, LY[j] + 18
        if dice(x, y, 61) < .46:
            r = 4.5 + 10 * dice(x, y, 62) ** 1.4
            dents.append((x + 22 * (dice(x, y, 63) - .5), y + 22 * (dice(x, y, 64) - .5), r, .42 * r))
    dents = Craters(dents)

    def crag(x, y):
        """The broken crust standing up along the arena's outer edge."""
        d = min(x - X0, X1 - x, y - Y0, Y1 - y)
        if d > 30:
            return 0.
        a, _, own = stone(Vector((x, y, 0)), 46, 1.1, 3.)
        return soften((30 - d) / 24) * max(0., 9 + 22 * own + 12 * a)

    def top(x, y):
        h, fresh = dents.at(x, y)
        return 69.5 + h + crag(x, y) + 1.6 * N.noise(Vector((x * .045, y * .045, 2.))) + .5 * N.noise(Vector((x * .2, y * .2, 5.))), fresh

    # where the walls have split, light in the gap
    splits = [(e, s) for k, (e, s) in enumerate(LAMPS) if k % 2 == 0]
    gaps = []
    for e, s in splits:
        x, y = e.world(s)
        gaps.append((e, s, x, y, [4.2 * (dice(x + q, y, 71) - .5) * 2.6 for q in range(9)]))
        for z, k in ((20, 1.), (50, 1.)):
            lit(e.at(s, 9, z), VIOLET, 24, .1)

    def gap(p, n, z):
        """How deep in a split (0-1)."""
        best = 0.
        for e, s0, x, y, jag in gaps:
            if abs(p.x - x) + abs(-p.y - y) > 60 or n.dot(e.n) < .5:
                continue
            s = (p - e.a).dot(e.t) - s0
            f = z / 9.
            i = min(7, int(f))
            line = jag[i] + (jag[i + 1] - jag[i]) * (f - i)
            wide = 3.4 + 4.6 * (z / 72) + 2. * N.noise(Vector((x, z * .12, 3.)))
            best = max(best, 1 - abs(s - line) / max(1.2, wide))
        return soften(best * 1.5)

    levels = 34
    for i, (pts, hole) in enumerate(LOOPS):
        way = walk(pts, 2.)
        n, vs, cols, glows = len(way), [], [], []
        rows = ([(-230 + 230 * k / 40, None) for k in range(40)] if i == RIM else []) + [(None, k / levels) for k in range(levels + 1)]
        tops_ = [top(p.x - o.x * 3, -(p.y - o.y * 3))[0] - 7.5 * soften(2.2 * N.noise(Vector((p.x * .055, p.y * .055, 11.))) - .25) - 1.2 * (.5 + .5 * N.noise(Vector((p.x * .2, p.y * .2, 4.)))) for p, o, s in way]  # (its edge, bitten away in places)
        for z_, f in rows:
            for (p, o, s), t in zip(way, tops_):
                z = z_ if f is None else f * (t - 1.5)
                v = Vector((p.x, p.y, z))
                w = Vector((v.x, v.y, v.z * .62)) + 9 * N.noise_vector(v * .035)  # (lumps taller than wide, none of them square)
                a, c, own = stone(w, 40., 1.2)
                b, c2, own2 = stone(w, 13., 1.0, 9.)
                open_ = soften(1.6 * N.noise(v * .022 + Vector((7, 0, 0))) + .15)  # (only some of the joints have opened)
                out = 7.2 * a + 2.6 * b - 2.8 * c * open_ - .3 * c2 + .7 * N.noise(v * .16) + .35 * N.noise(v * .45) - .9
                shade, light = .46 + .36 * own + .16 * own2 - .50 * c * open_ - .06 * c2 + .16 * N.noise(v * .05), (0., 0., 0.)
                if f is None:  # the shard it all stands on, narrowing below
                    under = -z / 230
                    a2, c3, own3 = stone(v, 92., 1.2, 4.)
                    out = out * (1 + under) + 40 * a2 * soften(under * 4) - 16 * c3 * soften(under * 4) + 52 * soften(under * 5) - 260 * under ** 1.8
                    shade *= 1 - .55 * under
                else:
                    out = 4.4 * math.tanh((out - .3) / 4.4)
                    if z < 8:  # dust heaped at its foot
                        out += 6.5 * (1 - z / 8) ** 2 * (.45 + .55 * N.noise(v * .07) + .3)
                    if f > .82:
                        out -= 3.4 * ((f - .82) / .18) ** 2
                    g = gap(p, o, z)
                    if g > 0:
                        out -= 10 * g
                        k = max(0., g - .62) / .38
                        light = [1.5 * k * (v0 * (1 - k * .35) + w0 * k * .35) for v0, w0 in zip(violet, white)]
                        shade *= 1 - .75 * g
                shade = max(.12, min(1.1, shade))
                q = [d0 + (g0 - d0) * shade for d0, g0 in zip(deep_, grey)]
                if f is not None and (z < 5 or f > .95):
                    w = max(soften((5 - z) / 5) * .8, soften((f - .95) / .05))
                    to = ground if z < 5 else pale
                    q = [u * (1 - w) + v0 * w for u, v0 in zip(q, to)]
                vs.append(bl(p + o * out, z))
                cols.append(q)
                glows.append(light)
        for back in (3.4, 10.5, 12.):  # over the edge, under the dust of the top
            for (p, o, s), t in zip(way, tops_):
                vs.append(bl(p - o * (back + 1.6 * N.noise(Vector((p.x * .11, p.y * .11, back)))), t + .9 if back < 5 else top(p.x - o.x * back, -(p.y - o.y * back))[0] - (-.15 if back < 11 else 3)))
                cols.append(pale)
                glows.append((0, 0, 0))
        mesh('Rock', rock, vs, strips(len(rows) + 3, n), cols, glows, 24)

    def sheet(name, x0, y0, x1, y1, step, high, skip=None):
        nx, ny = round((x1 - x0) / step), round((y1 - y0) / step)
        vs, cols, ids, fs = [], [], {}, []
        for j in range(ny + 1):
            for i in range(nx + 1):
                x, y = x0 + (x1 - x0) * i / nx, y0 + (y1 - y0) * j / ny
                if skip and skip(x, y):
                    continue
                z, c = high(x, y)
                ids[i, j] = len(vs)
                vs.append(tuple(at(x, y, z)))
                cols.append(c)
        for j in range(ny):
            for i in range(nx):
                q = [(i, j + 1), (i + 1, j + 1), (i + 1, j), (i, j)]
                if all(k in ids for k in q):
                    fs.append(tuple(ids[k] for k in q))
        mesh(name, floor_ if name == 'Ground' else rock, vs, fs, cols, [(0, 0, 0)] * len(vs), 60)

    blend = lambda a, b, k: [u + (v - u) * k for u, v in zip(a, b)]

    def high(x, y):
        z, fresh = top(x, y)
        near = min((1 for a, b in ((6.5, 0), (-6.5, 0), (0, 6.5), (0, -6.5), (6.5, 6.5), (-6.5, 6.5), (6.5, -6.5), (-6.5, -6.5)) if not solid(x + a, y + b)), default=0)
        return z - (9. if near else 0.), blend([v * .86 for v in pale], [min(1., v * 1.12) for v in pale], max(0., fresh))
    sheet('Tops', X0, Y0, X1, Y1, 3., high, lambda x, y: not solid(x, y))

    pits = [(800, 450, 98, 2.6)]
    for k in range(300):  # craters, big ones first, none on another
        r = 58 * (1 - k / 300) ** 2.6 + 7
        x, y = X0 + (X1 - X0) * dice(k, 5, 81), Y0 + (Y1 - Y0) * dice(k, 9, 82)
        if all(math.hypot(x - a, y - b) > (r + c) * (1.25 if r > 16 else 1.) for a, b, c, d in pits):
            pits.append((x, y, r, min(3.2, .14 * r + .4)))
    pits = Craters(pits)

    def ground_(x, y):
        h, fresh = pits.at(x, y)
        r, a = math.hypot(x - 800, y - 450), math.atan2(y - 450, x - 800)
        ray = max(0., N.noise(Vector((math.cos(a) * 5.5, math.sin(a) * 5.5, 1.)))) * soften((r - 90) / 40) * math.exp(-max(0, r - 100) / 260)  # dust thrown out from the middle
        z = min(1.4, h + .5 * N.noise(Vector((x * .03, y * .03, 0))) + .12 * N.noise(Vector((x * .22, y * .22, 0)))) - .9
        c = blend(ground, bright, min(1., .85 * max(0., fresh) + 1.5 * ray))
        return z, [v * (1 - .16 * max(0., min(3., -h))) for v in c]
    sheet('Ground', X0 + 6, Y0 + 6, X1 - 6, Y1 - 6, 3.4, ground_)

    # the splits run on: over the wall's top, and out over the dust
    split, glow_ = Mat('Crack', (.035, .032, .045), .95, 0., spec=.05).m, glow('Crack light', (.62, .38, 1.), 1.7)

    def crack(x, y, way, long, wide, z, light, seed):
        """A split running on from the wall's, over its top or out over the dust, thinner as it goes."""
        side, n, off, left, right, il, ir = Vector((-way.y, way.x)), max(5, int(long / 5)), 0., [], [], [], []
        for k in range(n + 1):
            f = k / n
            off += 0 if k == 0 else 5.2 * (dice(seed, k, 21) - .5)
            c = Vector((x, y)) + way * (long * f) + side * off
            w = wide * (1 - f) ** .7 * (.75 + .5 * dice(seed, k, 22)) + .12
            for q, line, up in ((w, left, .12), (-w, right, .12), (w * .42, il, .24), (-w * .42, ir, .24)):
                p = c + side * q
                line.append(at(p.x, p.y, z(p.x, p.y) + up))
        strip = [(k, k + 1, n + 2 + k, n + 1 + k) for k in range(n)]
        B.put(split, left + right, strip)
        if light:
            B.put(glow_, il + ir, strip)
    for e, s, x, y, jag in gaps:
        n = Vector((e.n.x, -e.n.y))
        t = Vector((e.t.x, -e.t.y))
        a = Vector((x, y)) + t * jag[7]
        crack(a.x - n.x * 1, a.y - n.y * 1, -n, 34, 4.2, lambda u, v: top(u, v)[0] + .4, True, int(x * 3 + y))
        a = Vector((x, y)) + t * jag[0]
        for q, (long, wide) in enumerate(((58, 2.3), (34, 1.5), (26, 1.2))):
            w = (n + t * (0, .8, -.9)[q] + t * (dice(x, y, 23 + q) - .5) * .6).normalized()
            crack(a.x + n.x * 2, a.y + n.y * 2, w, long, wide, lambda u, v: ground_(u, v)[0] + .1, False, int(x * 5 + y + q))

    # loose rock: gravel at the walls' feet, and pieces lifting off, all drawn toward the middle
    lumps = []
    for k in range(7):
        bm = __import__('bmesh').new()
        __import__('bmesh').ops.create_icosphere(bm, subdivisions=4, radius=1.)
        cols = []
        for v in bm.verts:
            p = v.co.copy()
            a, c, own = stone(p * 10, 8.5, 1.1, 20 + 3 * k)
            b, c2, _ = stone(p * 10, 3.2, .7, 40 + k)
            v.co = Vector((p.x * (1 + .3 * dice(k, 1)), p.y, p.z * (.72 + .3 * dice(k, 2)))) * (.86 + .22 * a + .05 * b - .10 * c - .02 * c2)
            cols.append(blend(deep_, grey, max(.05, .30 + .35 * own - .5 * c)))
        me = bpy.data.meshes.new('Lump %d' % k)
        bm.to_mesh(me)
        bm.free()
        me.color_attributes.new('Col', 'FLOAT_COLOR', 'POINT').data.foreach_set('color', np.c_[np.array(cols), np.ones(len(cols))].astype(np.float32).ravel())
        me.color_attributes.new('Glow', 'FLOAT_COLOR', 'POINT').data.foreach_set('color', np.zeros(4 * len(cols), np.float32))
        me.materials.append(rock)
        me.shade_smooth()
        me.set_sharp_from_angle(angle=math.radians(28))
        lumps.append(me)

    def lump(x, y, z, r, seed):
        o = bpy.data.objects.new('Rock', lumps[int(dice(seed, 3) * 7)])
        turn = [6.28 * dice(seed, q, 5) for q in range(3)]
        o.matrix_world = Matrix.Translation(at(x, y, z)) @ Matrix.Rotation(turn[0], 4, 'Z') @ Matrix.Rotation(turn[1], 4, 'X') @ Matrix.Rotation(turn[2], 4, 'Y') @ Matrix.Scale(r * U, 4)
        S.collection.objects.link(o)
    for e in EDGES:
        for k in range(int(e.len / 26)):
            x, y = e.world(e.len * dice(e.a.x + k, e.a.y, 7), 4 + 9 * dice(e.a.x + k, e.a.y, 8) ** 2)
            if not solid(x, y) and X0 < x < X1 and Y0 < y < Y1:
                r = .9 + 2.1 * dice(x, y, 9) ** 2
                lump(x, y, r * .3, r, int(x * 7 + y * 3))
    for i, j in WALLCELLS:
        x, y = LX[i] + 18, LY[j] + 18
        r = dice(x, y, 91)
        rim = outer(Vector((x, y)))
        if r < (.34 if rim else .045):
            to = Vector((800 - x, 450 - y)).normalized()
            for k in range(3 if rim else 4):
                size = (10.5 if rim else 9.5) * (.65 + .6 * dice(x, y, 92 + k)) * .52 ** k
                f = 13 * k
                f = -46 - 16 * k if rim else f
                lump(x + to.x * f + 9 * (dice(x, y, 95 + k) - .5), y + to.y * f, (60 - 26 * k if rim else 92 + 9 * k), size, int(x * 3 + y + k * 17))
    for k in range(70):  # the rest of the moon, adrift
        a, far = 2 * math.pi * dice(k, 1, 51), 1 + 1.1 * dice(k, 2, 52) ** 1.4
        x, y = 800 + (X1 - X0) * .56 * far * math.cos(a) * 1.12, 450 + (Y1 - Y0) * .62 * far * math.sin(a) * 1.25
        if X0 - 60 < x < X1 + 60 and Y0 - 60 < y < Y1 + 60:
            continue
        lump(x, y, -60 - 300 * dice(k, 3, 53), 9 + 95 * dice(k, 4, 54) ** 3.2, 700 + k)

    foil = Mat('Gold foil', (.95, .68, .26), .30, .8)
    v = foil.n('ShaderNodeTexVoronoi', Scale=7.5)
    foil.link(foil.coords(), v.inputs['Vector'])
    bump(foil.link(ramp(foil, noise(foil, 6., 4.), .3, .7, .18, .40), 'Roughness'), (v.outputs[0], .9, .05), (noise(foil, 5., 5., .7, 1.2), .8, .05))
    frame, dark = painted('White frame', (.74, .75, .77), .45, .1, .08, (.42, .42, .44)), Mat('Black strap', (.05, .05, .055), .6).m
    for p in D['props']:  # a lander's cargo, wrapped in gold foil
        x, y = p['pos']
        h, z = p['hw'] - .8, 34
        B.box(foil.m, x - h + 1.6, y - h + 1.6, 1.6, x + h - 1.6, y + h - 1.6, z - 1.4, 2.2)
        pts, sides = around(x, y, h)
        for e in sides:
            for s in (0, 2 * h - 3.2):
                B.on(frame, e, s, s + 3.2, -3.2, 0, 0, z, .7)
            for z0, z1 in ((0, 3.2), (z - 3.2, z)):
                B.on(frame, e, 0, 2 * h, -3.2, 0, z0, z1, .7)
        put = on_top(x, y, z - 1.4)
        for q in (0, 90):
            t = turned(put, q)
            cut(dark, t, [(-h + 2, -1.7), (h - 2, -1.7), (h - 2, 1.7), (-h + 2, 1.7)], 0, .5 + q * .002)
        cut(frame, put, circle(6.4, 28), .5, 1.6)
        ringed(dark, put, 3.9, 4.7, 1.65, 28)
    turret_mounts(painted('Mount', (.20, .20, .22), .5, .5), frame, glow('Red', RED, 14.))
    world((.50, .52, .78), .16)
    starry(1.3, ((.006, .006, .012), (.05, .035, .11)))
    sun((1., .97, .92), 5.6, (.66, .50, -.66), .6)
    sun((.60, .45, 1.), .55, (-.45, -.62, -.60), 12.)
    return .35


def outer(p):
    return min(p.x - X0, X1 - p.x, p.y - Y0, Y1 - p.y) < 34
