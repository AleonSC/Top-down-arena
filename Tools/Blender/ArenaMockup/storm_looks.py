"""The arena mockup's looks for the Storm Herald: powerhouse (coils, discharge tubes and busbars, the storm put to work), temple (his mountain-top
shrine in the wind: wet stone, green copper, thunder drums, streamers) and struck (sand that lightning has fused to glass, its branching figures
still lit). All of them pieces a rule can lay: panels 72 along a wall, tops 36 a side, slabs of 72 on the floor. His strikes land as amber and pale
blue rings on the floor, so floors stay dark and dull, with no light in them; lightning is only drawn on walls and along the rim."""
from stage import *
from types import SimpleNamespace
from chapel import cloth, cut, pane, ringed, timber
from looks import LAMPS, SEAMS, cell, key, lamped, tops
from reaper_looks import SHORT, black_glass, lit, pads
from wax import around, blob, moulding, on_face, on_top, soft, string

ARC, VOLT = (.42, .66, 1.), (1., .80, .34)
UP = Vector((0, 0, 1))
ZAG = [(-.2, 2.), (-1.1, -.25), (-.15, -.1), (-.55, -2.2), (1.1, .45), (.1, .3), (.85, 2.)]  # (the sign he wears: ../herald.py, zag)


# --- shapes -----------------------------------------------------------------------------------------------------------------------------

def zag(mat, put, size, h0, h1, u=0., v=0.):
    """The storm's sign, about four times `size` high."""
    cut(mat, put, [(u + x * size, v + y * size) for x, y in ZAG], h0, h1)


def ring_of(mat, p, axis, r, fat, n=32, m=10):
    """A hoop round `axis`."""
    B.lathe(mat, p, axis, [(r + fat * math.cos(2 * math.pi * k / m), fat * math.sin(2 * math.pi * k / m)) for k in range(m + 1)], n)


def winding(mat, p, axis, r, long, turns, fat, n=28):
    """Wire wound round `axis`, `turns` of it side by side."""
    B.lathe(mat, p, axis, [(r + fat * abs(math.sin(math.pi * k / 4)), long * k / turns / 4) for k in range(turns * 4 + 1)], n)


def ribbon(pts, half):
    """A flat strip through pts, `half` its half width: what Build.put takes."""
    n = len(pts)
    return [p + half * k for k in (-1, 1) for p in pts], [(k, k + n, k + n + 1, k + 1) for k in range(n - 1)]


def insulator(mat, cap, p, axis=(0, 0, 1), k=1., sheds=3):
    """A stack of porcelain skirts, a metal cap on it; gives its top (Blender)."""
    prof = [(1.8, 0)]
    for q in range(sheds):
        z = .6 + q * 2.5
        prof += [(1.7, z), (3.7, z + .3), (3.8, z + .8), (2.9, z + 1.4), (1.7, z + 2.1)]
    top = .6 + sheds * 2.5
    B.lathe(mat, p, axis, [(r * k, h * k) for r, h in prof], 16)
    B.lathe(cap, p, axis, [(r * k, h * k) for r, h in ((1.9, top - .5), (2.2, top), (2.2, top + 1.4), (1.5, top + 2.), (.01, top + 2.))], 12)
    return Vector(p) + Vector(axis).normalized() * (top + 2.) * k * U


def arc(mats, a, b, rng, r=.6, wild=.11, n=9, forks=3, bow=.10):
    """Lightning from a to b (Blender): a hot thread, forks off it in the second material."""
    d = b - a
    long = d.length
    side = d.cross(UP).normalized()
    over = side.cross(d).normalized()
    pts = [a]
    for k in range(1, n):
        t = (k + rng.uniform(-.28, .28)) / n
        pts.append(a + d * t + side * rng.normal(0, wild) * long * .5 + over * (rng.normal(0, wild) * .5 + bow * math.sin(math.pi * t)) * long)
    pts.append(b)
    string(mats[0], pts, [r * (.75 + .5 * rng.random()) for _ in pts], 6)
    for _ in range(forks):
        k = int(rng.integers(1, n - 1))
        p, w = pts[k], (pts[k + 1] - pts[k]).normalized()
        way = (w + side * rng.normal(0, .7) + over * rng.uniform(.2, 1.)).normalized()
        q = [p]
        for i in range(3):
            q.append(q[-1] + (way + Vector(rng.normal(0, .45, 3))) * long * .055)
        string(mats[1], q, [r * .6, r * .5, r * .36, r * .12], 5)


def branching(seed, w, h, roots, n=300, step=1.45, near=2.1, far=17., wild=.42):
    """A figure as lightning burns it in glass, filling w by h round the middle from its `roots`: [(points, radii)], the trunk first. Each place
    left empty pulls the nearest branch towards it until it's reached."""
    rng = np.random.default_rng(seed)
    want = np.c_[rng.uniform(-w / 2, w / 2, n), rng.uniform(-h / 2, h / 2, n)]
    want = want[(np.abs(want[:, 0]) / (w / 2)) ** 3 + (np.abs(want[:, 1]) / (h / 2)) ** 3 < 1.]
    node, up = [np.array(r, float) for r in roots], [-1] * len(roots)
    for _ in range(90):
        if not len(want):
            break
        at_ = np.array(node)
        gap = np.linalg.norm(want[:, None] - at_[None], axis=2)
        best = gap.argmin(1)
        close = gap[np.arange(len(want)), best]
        new = []
        for i in np.unique(best[close < far]):
            pull = want[(best == i) & (close < far)] - at_[i]
            d = (pull / np.linalg.norm(pull, axis=1)[:, None]).mean(0) + rng.normal(0, wild, 2)
            new.append((at_[i] + d / max(1e-6, np.linalg.norm(d)) * step, i))
        for p, i in new:
            node.append(p)
            up.append(int(i))
        at_ = np.array(node)
        want = want[np.linalg.norm(want[:, None] - at_[None], axis=2).min(1) > near]
    kids = [[] for _ in node]
    for i, p in enumerate(up):
        if p >= 0:
            kids[p].append(i)
    load = [0] * len(node)
    for i in range(len(node) - 1, -1, -1):  # (a branch always comes after what it grew from)
        load[i] = max(1, sum(load[k] for k in kids[i]))
    out, todo = [], [(i, None) for i, p in enumerate(up) if p < 0]
    while todo:
        i, start = todo.pop(0)
        path = ([start] if start is not None else []) + [i]
        while kids[i]:
            best = max(kids[i], key=lambda k: load[k])
            todo += [(k, i) for k in kids[i] if k != best]
            i = best
            path.append(i)
        if len(path) > 1:
            out.append(([tuple(node[k]) for k in path], [load[k] for k in path]))
    return out


def burnt(mats, put, figure, height, flip=1., k=1., thick=.21):
    """A figure laid on a surface: height(u, v) is where the surface is. Its trunk in the first material, twigs in the last."""
    for pts, load in figure:
        m = mats[0] if load[0] > 34 else mats[1] if load[0] > 7 else mats[2]
        string(m, [put(flip * u * k, v * k, height(flip * u * k, v * k)) for u, v in pts], [thick * l ** .40 for l in load], 5)


# --- materials --------------------------------------------------------------------------------------------------------------------------

def patina(name, green=.6, copper=(.50, .245, .135), verd=(.215, .405, .385), rough=.5):
    """Copper left in the rain: green in blotches and streaks down it, bare where it's rubbed."""
    m = Mat(name, copper, rough, .6)
    p = m.n('ShaderNodeMapping')
    p.inputs['Scale'].default_value = (5., 5., .8)
    m.link(m.coords(), p.inputs[0])
    streak = m.n('ShaderNodeTexNoise', Scale=1.3, Detail=6., Roughness=.65)
    m.link(p.outputs[0], streak.inputs['Vector'])
    both = m.n('ShaderNodeMath', operation='MULTIPLY_ADD')
    both.inputs[1].default_value = .55
    m.link(streak.outputs[0], both.inputs[0])
    half = m.n('ShaderNodeMath', operation='MULTIPLY')
    half.inputs[1].default_value = .45
    m.link(noise(m, 1.1, 6., .66), half.inputs[0])
    m.link(half.outputs[0], both.inputs[2])
    k = ramp(m, both.outputs[0], .60 - .26 * green, .68 - .22 * green, 0, 1)
    c = mix(m, ramp(m, noise(m, 4., 5.), .3, .7, 0, 1), tuple(v * .66 for v in verd), tuple(min(1, v * 1.18) for v in verd))
    m.link(mix(m, k, copper, c), 'Base Color')
    m.link(ramp(m, k, 0, 1, .85, .05), 'Metallic')
    m.link(ramp(m, k, 0, 1, .34, .72), 'Roughness')
    bump(m, (noise(m, 6., 5.), .16, .012), (k, .12, .006))
    return m.m


def dusted(name, glass, sand):
    """Fused glass with sand blown over it, bare in patches."""
    m = Mat(name, glass, .3, 0., spec=.6)
    k = ramp(m, noise(m, .42, 5., .55, .6), .34, .62, .12, 1)
    grit = mix(m, ramp(m, noise(m, 7., 5.), .3, .7, 0, 1), tuple(v * .72 for v in sand), sand)
    m.link(mix(m, k, glass, grit), 'Base Color')
    m.link(ramp(m, k, 0, 1, .22, .92), 'Roughness')
    bump(m, (noise(m, 1.6, 4.), .22, .05), (k, .30, .02), (noise(m, 30., 3.), .10, .005))
    return m.m


def porcelain(name, color):
    return Mat(name, color, .20, 0., coat=.7).m


def figure_lights(name, hues, power):
    return [glow(f'{name} {k}', c, p) for k, (c, p) in enumerate(zip(hues, power))]


# --- powerhouse: the storm put to work ---------------------------------------------------------------------------------------------------

def dial(m, e, s, z, r, seed):
    """A round gauge, its needle somewhere up the scale."""
    p, n, put = e.at(s, 0, z), e.n.to_3d(), on_face(e, s, z)
    B.lathe(m.copper, p, n, [(r + 1.5, -1), (r + 1.5, 1.8), (r + .9, 2.8), (r, 2.4), (r - .2, 1.3)], 32)
    B.lathe(m.face, p, n, [(r, 1.3), (.01, 1.3)], 32)
    for k in range(9):
        a = math.radians(220 - 260 * k / 8)
        c, q = math.cos(a), math.sin(a)
        w = .28 if k % 2 else .5
        cut(m.ink if k < 6 else m.hot, put, [(r * .72 * c + w * q, r * .72 * q - w * c), (r * .90 * c + w * q, r * .90 * q - w * c), (r * .90 * c - w * q, r * .90 * q + w * c), (r * .72 * c - w * q, r * .72 * q + w * c)], 1.3, 1.5)
    a = math.radians(220 - 260 * (.35 + .55 * dice(seed, r, 3)))
    c, q = math.cos(a), math.sin(a)
    cut(m.ink, put, [(-.2 * r * c + .7 * q, -.2 * r * q - .7 * c), (.76 * r * c, .76 * r * q), (-.2 * r * c - .7 * q, -.2 * r * q + .7 * c)], 1.6, 1.9)
    B.lathe(m.copper, e.at(s, 1.5, z), n, [(r * .15, 0), (r * .13, .8), (.01, .9)], 12)


def powerhouse():
    m, rng = SimpleNamespace(), np.random.default_rng(8)
    m.iron = painted('Iron plate', (.150, .178, .222), .44, .50, .09, (.34, .28, .25))
    m.iron2 = painted('Iron plate, lighter', (.205, .238, .290), .42, .50, .09, (.42, .35, .31))
    m.dark = painted('Black iron', (.055, .062, .078), .46, .6, .06, (.22, .18, .16))
    m.copper = painted('Copper', (.74, .37, .18), .30, .85, .04, (.34, .17, .11))
    m.copper2 = painted('Copper, dull', (.46, .235, .135), .40, .8, .08, (.20, .12, .09))
    m.white, m.slate = porcelain('Porcelain', (.80, .77, .70)), Mat('Switch slate', (.085, .092, .105), .32).m
    m.face, m.ink, m.hot = Mat('Dial', (.86, .82, .70), .5).set('Emission Color', (1., .82, .55, 1)).set('Emission Strength', .22).m, Mat('Dial ink', (.05, .05, .06), .6).m, Mat('Dial red', (.72, .10, .07), .6).m
    tube, thread = pane('Discharge tube', (.16, .30, 1.), 2.6), glow('Discharge', (.62, .76, 1.), 9.)
    bulb, red = glow('Filament', (1., .58, .20), 16.), glow('Red', RED, 14.)
    bolts = figure_lights('Arc', ((.80, .90, 1.), (.42, .58, 1.)), (30., 12.))
    paint = stencil('Works paint', (.62, .64, .62), .65)

    def rivets(e, s0, s1, z, step=6., d=.1, r=.85):
        for k in range(max(1, round((s1 - s0) / step)) + 1):
            B.lathe(m.iron2, e.at(s0 + (s1 - s0) * k / max(1, round((s1 - s0) / step)), d, z), e.n.to_3d(), [(r, 0), (r * .8, .5), (.01, .7)], 7)

    for pts, hole in LOOPS:
        B.sweep(m.dark, pts, [(-4.6, -10), (-4.6, 64)])
        B.sweep(m.dark, pts, [(2.6, -10), (2.6, 4.6), (1.8, 5.8), (-4.6, 5.8)])
        B.sweep(m.iron2, pts, [(-4.6, 58.4), (.8, 58.4), (2.6, 60.2), (2.6, 70.), (1.6, 71.4), (-3., 71.4)])
        B.sweep(m.copper, pts, [(2.6, 63.), (3.3, 63.3), (3.3, 66.5), (2.6, 66.8)])
    B.fill(m.iron, LOOPS, -3., 71.)
    for e in SHORT:
        B.on(m.iron2, e, .3, e.len - .3, -4.4, 0, 6, 58.4, .6)
        rivets(e, 4, e.len - 4, 11)
        rivets(e, 4, e.len - 4, 54)
    for e in SEAMS:
        n3 = e.n.to_3d()
        for a, b in pads(e):
            B.on(m.iron, e, a + .2, b - .2, -4.4, 0, 6, 58.4, .6)
        for s, l in e.modules(72.):
            x, y = e.world(s + l / 2)
            r, mid = dice(x, y, 3), s + l / 2
            free = l > 60 and not lamped(e, s, l)
            if free and r < .27:  # a coil on its side, wound in copper between two flanges
                B.on(m.iron2, e, s + .4, s + 8, -4.4, 0, 6, 58.4, .6)
                B.on(m.iron2, e, s + l - 8, s + l - .4, -4.4, 0, 6, 58.4, .6)
                B.on(m.iron, e, s + 8, s + l - 8, -4.4, -.2, 6, 15, .5)
                B.on(m.iron, e, s + 8, s + l - 8, -4.4, -.2, 52, 58.4, .5)
                t3, p = e.t.to_3d(), e.at(mid - 19, -3.6, 33.5)
                winding(m.copper, p, t3, 9.6, 38, 13, 1.7)
                for u in (-21.4, 19):
                    B.lathe(m.white, e.at(mid + u, -3.6, 33.5), t3, [(.01, 0), (12.4, 0), (13.2, .6), (13.2, 1.8), (12.4, 2.4), (.01, 2.4)], 32)
                for u in (-24.5, 21.4):
                    B.lathe(m.dark, e.at(mid + u, -3.6, 33.5), t3, [(5., 0), (5., 3.2)], 6)
                for u in (-21, 21):
                    B.tube(m.copper2, [e.at(mid + u, 3, 45), e.at(mid + u, 2, 52), e.at(mid + u, 1., 59)], .8, 7)
            elif free and r < .52:  # discharge tubes, lit from end to end
                B.on(m.iron2, e, s + .4, s + 7, -4.4, 0, 6, 58.4, .6)
                B.on(m.iron2, e, s + l - 7, s + l - .4, -4.4, 0, 6, 58.4, .6)
                for z0, z1 in ((6, 13), (51.6, 58.4)):
                    B.on(m.iron2, e, s + 7, s + l - 7, -4.4, .6, z0, z1, .6)
                    B.on(m.copper2, e, s + 9, s + l - 9, .4, 1.1, (z0 + z1) / 2 - 1., (z0 + z1) / 2 + 1., .3)
                for q in range(5):
                    c = mid + (q - 2) * 11.4
                    B.lathe(tube, e.at(c, -.6, 16), UP, [(2.2, 0), (3.1, 1.6), (3.1, 31), (2.2, 32.6)], 14)
                    B.put(thread, *ribbon([e.at(c + 1.1 * math.sin(k * 1.9 + c), 2.75, 17.6 + k * 2.45) for k in range(13)], e.t.to_3d() * .42 * U))
                    for z, d in ((13, 1), (51.6, -1)):
                        B.lathe(m.copper, e.at(c, -.6, z), UP * d, [(4., 0), (4., 2.), (3.4, 3.), (2.6, 4.)], 14)
                q = e.at(mid, 9, 33)
                spot(q, q + n3 + Vector((0, 0, -.95)), (.34, .50, 1.), 210, 140, .5, 1.)
            else:
                B.on(m.iron, e, s + .4, s + l - .4, -4.4, -.2, 6, 31.8, .6)
                B.on(m.iron2 if dice(x, y, 4) < .5 else m.iron, e, s + .4, s + l - .4, -4.4, 0, 32.2, 58.4, .6)
                for z in (9.4, 28.6, 35.4, 55.2):
                    rivets(e, s + 7, s + l - 7, z, 7.2, -.1)
                if not free:
                    continue
                if r < .68:  # a big gauge and two small ones, copper pipe to each
                    dial(m, e, mid - 8, 34, 11.5, x + y)
                    for z, k in ((43, 1), (25, 2)):
                        dial(m, e, mid + 16, z, 5.6, x + y * k)
                    B.tube(m.copper2, [e.at(mid - 8, .8, 22), e.at(mid - 8, 1.4, 14), e.at(mid + 16, 1.4, 14), e.at(mid + 16, .8, 19)], .9, 8)
                    B.tube(m.copper2, [e.at(mid + 16, 1.2, 49), e.at(mid + 16, 1.4, 59)], .9, 8)
                elif r < .84:  # knife switches on a slate board, one or two thrown
                    B.on(m.slate, e, mid - 21, mid + 21, 0, 1.6, 15, 53, .5, m.copper2)
                    for q in range(3):
                        c, open_ = mid + (q - 1) * 12.4, dice(x + q, y, 6) < .4
                        for z in (20.5, 45.5):
                            B.on(m.copper, e, c - 3, c + 3, 1.6, 3.8, z - 2, z + 2, .4)
                        a, b = e.at(c, 4.4, 20.5), e.at(c, 12.5 if open_ else 4.4, 42. if open_ else 47.)
                        w = e.t.to_3d() * 1.5 * U
                        o = n3 * .5 * U
                        B.put(m.copper, [a - w - o, a + w - o, b + w - o, b - w - o, a - w + o, a + w + o, b + w + o, b - w + o], [(4, 5, 6, 7), (3, 2, 1, 0), (0, 1, 5, 4), (1, 2, 6, 5), (2, 3, 7, 6), (3, 0, 4, 7)])
                        B.tube(m.dark, [b, b + (b - a).normalized() * 5 * U], 1.5, 9)
                elif e.faces_you:
                    zag(paint, on_face(e, mid - 17, 45), 4.2, -.02, .16)
                    text('%d kV' % (110 * (1 + int(dice(x, y, 7) * 4))), 12, paint, e.frame(mid + 8, .16, 45))
        for s in sorted({round(v, 1) for s, l in e.modules(72.) for v in (s, s + l) if 3 < v < e.len - 3}):  # girders on the joints
            B.on(m.iron2, e, s - 3.4, s + 3.4, -1, 1.1, 6, 60, .4)
            B.on(m.dark, e, s - 1., s + 1., 1., 2.6, 6, 60, .3)
            for z in (10, 18, 48, 56):
                for u in (-2.3, 2.3):
                    B.lathe(m.iron2, e.at(s + u, 1.1, z), n3, [(.7, 0), (.6, .4), (.01, .6)], 6)
    for e, s in LAMPS:  # a filament lamp stood on a bracket, a wire guard over it
        B.on(m.dark, e, s - 4, s + 4, 0, 2.8, 32, 43, .6)
        B.tube(m.copper, [e.at(s, 2, 36), e.at(s, 6, 34.6), e.at(s, 9, 36), e.at(s, 9.2, 39)], .9, 8)
        p = e.at(s, 9.2, 38.4)
        B.lathe(m.white, p, UP, [(1.6, 0), (3.8, .5), (4., 1.4), (2.4, 2.2), (2.4, 3.4)], 18)
        B.lathe(bulb, p, UP, [(1.7, 3.2), (3.5, 6.), (3.8, 8.2), (2.7, 10.8), (.01, 11.8)], 16)
        for k in range(4):
            c = Vector((math.cos(math.pi * (.25 + k / 2)), math.sin(math.pi * (.25 + k / 2)), 0))
            B.tube(m.copper2, [p + (c * 3.8 + UP * 1.4) * U, p + (c * 5. + UP * 6) * U, p + (c * 4.2 + UP * 11) * U, p + UP * 13.4 * U], .36, 5)
        q = e.at(s, 14, 46)
        spot(q, q + e.n.to_3d() * .9 + Vector((0, 0, -1.4)), (1., .66, .36), 165, 150, .2, 1.)

    # the tops: plates; busbars on porcelain down the runs; coils along the rim, arcs between them
    for i, j in WALLCELLS:
        x0, y0, x1, y1 = cell(i, j)
        r = dice(x0, y0, 21)
        B.box(m.iron2 if r < .3 else m.iron, x0 + .5, y0 + .5, 70, x1 - .5, y1 - .5, 72., .6)
        for u in (x0 + 4, x1 - 4):
            for v in (y0 + 4, y1 - 4):
                B.lathe(m.iron2, at(u, v, 72), UP, [(1., 0), (.8, .5), (.01, .7)], 7)
    for p, q, d, n, rim in tops():
        long = (q - p).length
        if not rim:
            if long < 100:
                continue
            u, v = p + d * 14, q - d * 14
            k = max(1, round((v - u).length / 72))
            for o in (-9.5, 0, 9.5):
                for i in range(k + 1):
                    c = u.lerp(v, i / k) + n * o
                    insulator(m.white, m.copper2, at(c.x, c.y, 72), k=.62, sheds=2)
                a, b = u - d * 5 + n * o, v + d * 5 + n * o
                B.tube(m.copper, [at(a.x, a.y, 77.6), at(b.x, b.y, 77.6)], 1.35, 10)
            continue
        balls, count = [], max(1, round(long / 144))
        for i in range(count * 2 + 1):
            c = p + d * long * i / count / 2
            if i % 2:
                for o in (-8, 8):
                    w = c + n * o
                    insulator(m.white, m.copper2, at(w.x, w.y, 72), k=.7, sheds=2)
                B.tube(m.copper, [at(*(c + n * 8), 79), at(*(c - n * 8), 79)], 1.2, 8)
                continue
            b = at(c.x, c.y, 72)
            B.lathe(m.dark, b, UP, [(9.5, 0), (9.5, 2.4), (8.4, 3.2), (4.2, 3.2)], 24)
            winding(m.copper, b + UP * 3.2 * U, UP, 4.4, 14, 12, .7, 20)
            B.lathe(m.white, b + UP * 17 * U, UP, [(4.9, 0), (5.4, .8), (3., 2.2), (2.4, 4.4)], 18)
            ring_of(m.copper, b + UP * 23. * U, UP, 6.2, 2.7, 28)
            B.lathe(m.copper2, b + UP * 22.6 * U, UP, [(6., 0), (.01, .4)], 24)
            balls.append(b + UP * 25. * U)
        for i, (a, b) in enumerate(zip(balls, balls[1:])):
            if dice(a.x * 9, a.y * 9, i) < .62:
                w = (b - a).normalized() * 6 * U
                arc(bolts, a + w, b - w, rng, .55, .07, 11, 4, .05)
                lit((a + b) / 2 + UP * 6 * U, ARC, 55, .5)

    # the floor: iron deck plates, a covered cable trench down the middle
    plates = [painted('Deck plate %d' % k, c, .46, .35, .05, (.20, .20, .22)) for k, c in enumerate(((.098, .108, .130), (.118, .130, .154), (.082, .091, .110)))]
    B.box(m.dark, -120, -20, -4, 1720, 920, -1.2)
    for x, y in TILES:
        r = dice(x, y)
        cuts = [(0, 0, 72, 72)] if r < .45 else [(0, 0, 36, 72), (36, 0, 72, 72)] if r < .72 else [(0, 0, 72, 36), (0, 36, 72, 72)]
        for k, (a, b, c, d) in enumerate(cuts):
            B.box(plates[int(dice(x + k, y, 3) * 3)], x + a + .6, y + b + .6, -4, x + c - .6, y + d - .6, 0, .6)
            for u in (x + a + 5, x + c - 5):
                for v in (y + b + 5, y + d - 5):
                    B.lathe(m.iron, at(u, v, 0), UP, [(1.3, 0), (1.1, .3), (.01, .4)], 8)
    for y in range(18, 882, 36):
        B.box(plates[1], 783, y + .6, -4, 817, y + 35.4, .1, .6)
        for u in range(5 if abs(y + 18 - 450) > 90 else 0):
            B.box(m.dark, 788, y + 6 + u * 5, 0, 812, y + 8 + u * 5, .16)
    worn = stencil('Deck paint', (.235, .250, .280), .8)
    mid = on_top(800, 450, 0)
    ringed(worn, mid, 84, 88, .2, 96)
    ringed(worn, mid, 78, 80, .2, 96)
    zag(worn, mid, 27, .1, .2)
    for x0, y0, x1, y1 in crate_bays():
        for a in ((x0, y0, x1, y0 + 2.6), (x0, y1 - 2.6, x1, y1), (x0, y0, x0 + 2.6, y1), (x1 - 2.6, y0, x1, y1)):
            B.box(worn, a[0], a[1], .02, a[2], a[3], .08)

    # transformers in the crates' places
    for p in D['props']:
        x, y = p['pos']
        h, z = p['hw'] - .4, 29
        B.box(m.dark, x - h + 4, y - h + 4, .5, x + h - 4, y + h - 4, z - 1, .6)
        pts, sides = around(x, y, h)
        for e in sides:
            for k in range(8):
                s = 5 + k * (2 * h - 10) / 7
                B.on(m.iron2, e, s - .8, s + .8, -4.4, -.8, 4, z - 4, .3)
            for z0, z1 in ((0, 4), (z - 4.4, z)):
                B.on(m.iron, e, 0, 2 * h, -3, 0, z0, z1, .6)
            for s in (0, 2 * h - 3.6):
                B.on(m.iron, e, s, s + 3.6, -3, 0, 0, z, .6)
        B.box(m.iron2, x - h + 2, y - h + 2, z - 2, x + h - 2, y + h - 2, z + .8, .8)
        ends = []
        for u, v in ((-9.5, 8), (9.5, 8), (0, -9)):
            ends.append(insulator(m.white, m.copper, at(x + u, y + v, z + .8), k=1.05, sheds=2))
        B.tube(m.copper, [ends[0], (ends[0] + ends[2]) / 2 + UP * 1.6 * U, ends[2], (ends[1] + ends[2]) / 2 + UP * 1.6 * U, ends[1]], .8, 7)
    turret_mounts(m.dark, m.copper2, red)
    beyond((.018, .022, .032), (.4, .6, 1.), bright=.0)
    world((.42, .50, .74), .85)
    key((.90, .93, 1.), 4.6, 3.6)
    return .5


# --- temple: his shrine on the mountain -------------------------------------------------------------------------------------------------

def drum(m, p, axis, r, deep, put, studs=18):
    """A thunder drum facing `axis`: lacquer, two rows of copper studs, his sign on the skin. `put` is its face's frame at the skin."""
    B.lathe(m.lacquer, p, axis, [(r * .90, -deep), (r * 1.03, -deep * .5), (r * .97, -.8)], 36)
    B.lathe(m.copper, p, axis, [(r * .97, -2.6), (r * 1.05, -2.4), (r * 1.05, -.2), (r * .97, .5), (r * .90, .5)], 36)
    B.lathe(m.skin, p, axis, [(r * .91, .2), (r * .80, .5), (.01, .6)], 36)
    for k in range(studs):
        a = 2 * math.pi * k / studs
        q = put(r * .97 * math.cos(a), r * .97 * math.sin(a), .4)
        B.lathe(m.gilt, q, axis, [(r * .055, 0), (r * .045, .6), (.01, .9)], 8)
    ringed(m.mark, put, r * .66, r * .73, .72, 40)
    zag(m.mark, put, r * .25, .5, .74)


def curl(mat, put, u, v, r, flip=1, tail=12., fat=1.5, h=.4, turns=1.45):
    """A cloud's scroll in relief: a line running in along the bottom and rolling up."""
    pts = [(u - flip * tail * (1 - t), v - r - 1.2 * math.sin(math.pi * t)) for t in (0, .35, .7)]
    n = 22
    for k in range(n + 1):
        t = k / n
        a, q = -math.pi / 2 + turns * 2 * math.pi * t, r * (1 - .84 * t)
        pts.append((u + flip * q * math.cos(a), v + q * math.sin(a)))
    k = len(pts) - 1
    string(mat, [put(a, b, h) for a, b in pts], [fat * (.35 + .65 * min(1, 3.2 * i / k)) * (1 - .35 * i / k) for i in range(k + 1)], 8)


def streamers(m, e, mid, x):
    """Strips of cloth on a rail, all blown the one way (east)."""
    put, wind = on_face(e, mid), e.t.x
    for k in range(6):
        u0, long, seed = -22 + k * 7.4, 33 + 9 * dice(x, k, 41), 6.28 * dice(x, k, 42)
        n, vs = 14, []
        for i in range(n + 1):
            t = i / n
            u = u0 + wind * 15 * t ** 1.5 + 1.4 * t * math.sin(7 * t + seed)
            h = 3. + 1.7 * t * math.sin(9 * t + seed) + 1.2 * t
            w = 3.4 * (1 - .22 * t)
            v = 56.5 - long * (t - .16 * t * t * abs(wind))
            tip = 3.4 if i == n else 0
            vs += [put(u - w, v, h), put(u, v + tip, h + .3), put(u + w, v, h)]
        B.put(m.strip[int(dice(x, k, 43) * 4)], vs, [f for i in range(n) for f in ((3 * i, 3 * i + 3, 3 * i + 4, 3 * i + 1), (3 * i + 1, 3 * i + 4, 3 * i + 5, 3 * i + 2))])
    B.tube(m.copper, [e.at(mid - 28, 3, 57), e.at(mid + 28, 3, 57)], 1., 8)
    for s in (-28, 28):
        B.lathe(m.gilt, e.at(mid + s, 3, 57), e.t.to_3d() * (1 if s > 0 else -1), [(1.8, 0), (2., 1), (1., 2.2), (.01, 2.4)], 10)


def elmo(mats, p, rng, k=1.):
    """St. Elmo's fire: blue tongues over a bowl."""
    for i in range(6):
        a, r = 2 * math.pi * i / 6 + rng.uniform(-.3, .3), (1.7 if i else 0) * k
        q = p + Vector((math.cos(a) * r, math.sin(a) * r, 0)) * U
        high = (rng.uniform(6, 9) if i else 11.5) * k
        lean = Vector((.8 + rng.normal(0, .5), rng.normal(0, .5), 0))
        string(mats[0] if i == 0 else mats[1], [q, q + (UP * high * .4 + lean * .4) * U, q + (UP * high * .75 + lean * 1.6) * U, q + (UP * high + lean * 3.) * U], [1.5 * k, 1.75 * k, .9 * k, .1 * k], 8)


def clouds():
    """Below the mountain: a sea of cloud, lightning in it here and there."""
    nx, ny = 210, 150
    x, y = np.linspace(-900, 2500, nx), np.linspace(-700, 1500, ny)
    gx, gy = np.meshgrid(x, y)
    z = np.zeros_like(gx)
    rng = np.random.default_rng(3)
    for size, high in ((230, 24), (110, 22), (52, 13), (25, 6)):
        cells = rng.random((60, 90, 3))
        u, v = gx / size + 20, gy / size + 20
        i, j = np.floor(u).astype(int), np.floor(v).astype(int)
        best = np.zeros(gx.shape)
        for di in (-1, 0, 1):
            for dj in (-1, 0, 1):
                c = cells[(j + dj) % 60, (i + di) % 90]
                off = (i + di + c[..., 0] - u) ** 2 + (j + dj + c[..., 1] - v) ** 2
                best = np.maximum(best, (.45 + .75 * c[..., 2]) * np.sqrt(np.clip(1. - off, 0, None)))  # (billows of all heights, creased where they meet)
        z += high * best
    m = Mat('Cloud sea', (.2, .2, .2), 1., 0., spec=0.)
    sep = m.n('ShaderNodeSeparateXYZ')
    m.link(m.coords(), sep.inputs[0])
    m.link(mix(m, ramp(m, sep.outputs[2], -56 * U, -20 * U, 0, 1), (.020, .026, .045), (.185, .210, .285)), 'Base Color')
    m.set('Emission Color', (*lin((.40, .50, 1.)), 1))
    m.link(ramp(m, noise(m, .11, 2., .5), .60, .74, 0, .85), 'Emission Strength')
    z = (z - z.min()) / (z.max() - z.min()) * 64
    vs = [at(a, b, c - 78) for a, b, c in zip(gx.ravel(), gy.ravel(), z.ravel())]
    B.put(m.m, vs, [(j * nx + i, (j + 1) * nx + i, (j + 1) * nx + i + 1, j * nx + i + 1) for j in range(ny - 1) for i in range(nx - 1)])


def temple():
    m, rng = SimpleNamespace(), np.random.default_rng(5)
    m.stones = [concrete('Temple stone %d' % k, c, stain=.5, rough=.62) for k, c in enumerate(((.205, .232, .285), (.238, .266, .318), (.178, .203, .255)))]
    m.pale, m.dark = concrete('Temple moulding', (.325, .355, .405), stain=.45, rough=.6), concrete('Temple plinth', (.120, .138, .176), stain=.4, rough=.55)
    m.green, m.green2 = patina('Green copper', .95, (.36, .205, .135)), patina('Green copper, rubbed', .66, (.44, .225, .130))
    m.copper, m.gilt = painted('Copper', (.70, .35, .17), .32, .85, .06, (.30, .16, .11)), painted('Gilt copper', (.86, .52, .22), .30, .8, .03)
    m.lacquer, m.skin, m.mark = painted('Drum lacquer', (.070, .115, .235), .26, .1, .03, (.20, .16, .15)), Mat('Drum skin', (.76, .70, .58), .62, 0., spec=.3).m, Mat('Drum mark', (.065, .115, .270), .6).m
    m.strip = [cloth('Streamer %d' % k, c) for k, c in enumerate(((.085, .200, .540), (.150, .330, .680), (.72, .76, .82), (.66, .270, .105)))]
    m.beam = timber('Drum frame', (.200, .150, .135), 'z')
    m.beam_x = timber('Drum frame, across', (.215, .160, .145), 'x')
    rune, dim, red = glow('Rune', (.46, .70, 1.), 7.5), glow('Rune ring', (.32, .52, 1.), 2.2), glow('Red', RED, 14.)
    fire = figure_lights("St Elmo's fire", ((.66, .82, 1.), (.16, .34, 1.)), (11., 6.5))

    for pts, hole in LOOPS:
        B.sweep(m.dark, pts, [(-4.6, -90), (-4.6, 64)])
        B.sweep(m.dark, pts, [(4., -90), (4., 3.6), (3.2, 4.6), (1.8, 4.6), (1.8, 8.2), (1., 9.2), (-4.6, 9.2)])
        B.sweep(m.pale, pts, [(-4.6, 57.4), (.3, 57.4), (1.5, 58.8), (1.5, 60.6)])
        B.sweep(m.green2, pts, [(1.5, 60.6), (3.4, 61.4), (4.4, 63.), (4.4, 65.2), (3.4, 66.6), (2.8, 68.), (3.8, 69.2), (3.8, 71.), (2.8, 72.), (-3.4, 72.4)])
    B.fill(m.green, LOOPS, -3.4, 72.4)

    def courses(e, s, l, x, y):
        for k, (z0, z1) in enumerate(((9.2, 25), (25, 41.4), (41.4, 57.4))):
            n = max(1, round(l / 30))
            ends = [s] + [s + (i + (.5 if k % 2 else 0)) * l / n for i in range(1 - k % 2, n)] + [s + l]
            for a, b in zip(ends, ends[1:]):
                B.on(m.stones[int(dice(a + x, k + y, 11) * 3)], e, a + .25, b - .25, -4.4, -.3 + .7 * dice(b + x, k + y, 12), z0 + .25, z1 - .25, .8)

    def frame(e, s, l, z0=11., z1=55.6, w=6.):
        """A stone surround with the dark behind it."""
        for a, b in ((s + .2, s + w), (s + l - w, s + l - .2)):
            B.on(m.stones[1], e, a, b, -4.4, .2, 9.4, 57.4, .7)
        B.on(m.stones[0], e, s + w, s + l - w, -4.4, .2, 9.4, z0, .5)
        B.on(m.stones[0], e, s + w, s + l - w, -4.4, .2, z1, 57.4, .5)

    for e in SHORT:
        B.on(m.stones[0], e, .3, e.len - .3, -4.4, 0, 9.4, 57.4, .8)
    for e in SEAMS:
        n3 = e.n.to_3d()
        for a, b in pads(e):
            B.on(m.stones[1], e, a + .2, b - .2, -4.4, 0, 9.4, 57.4, .8)
        for s, l in e.modules(72.):
            x, y = e.world(s + l / 2)
            r, mid = dice(x, y, 3), s + l / 2
            free = l > 60 and not lamped(e, s, l)
            if free and r < .27:  # a thunder drum hung in a niche
                frame(e, s, l)
                B.on(m.dark, e, s + 6, s + l - 6, -4.6, -4, 11, 55.6)
                put = lambda u, v, h: e.at(mid + u, 4.2 + h, 33.4 + v)
                drum(m, e.at(mid, 4.2, 33.4), n3, 18.4, 8, put)
                for u in (-1, 1):
                    B.tube(m.copper, [e.at(mid + u * 12, 1.4, 47), e.at(mid + u * 15, .8, 55.8)], .8, 7)
            elif free and r < .48:  # his sign cut in the stone, lit
                frame(e, s, l, 11, 55.6, 12)
                B.on(m.stones[2], e, s + 12, s + l - 12, -4.4, -2., 11, 55.6, .5)
                put = lambda u, v, h: e.at(mid + u, -2 + h, 33.4 + v)
                ring_of(m.green2, put(0, 0, .6), n3, 19.2, 1.5, 44, 8)
                ringed(dim, put, 15.4, 16.3, .25, 44)
                zag(rune, put, 6., 0, .5)
                for k in range(8):
                    a = math.pi / 8 + math.pi / 4 * k
                    B.lathe(m.gilt, put(19.2 * math.cos(a), 19.2 * math.sin(a), 1.6), n3, [(1.5, 0), (1.2, .8), (.01, 1.1)], 8)
                q = e.at(mid, 8, 36)
                spot(q, q + n3 + Vector((0, 0, -1.)), (.36, .56, 1.), 120, 140, .5, 1.)
            elif free and r < .66:
                courses(e, s, l, x, y)
                streamers(m, e, mid, x)
            elif free and r < .84:  # clouds in green copper
                frame(e, s, l, 12, 55, 7)
                B.on(m.green, e, s + 7, s + l - 7, -4.4, -1.6, 12, 55, .6)
                put = lambda u, v, h: e.at(mid + u, -1.4 + h, 33.4 + v)
                f = 1 if dice(x, y, 8) < .5 else -1
                for u, v, q, g, tail in ((-11, 5, 10.6, 1, 13), (12, 9, 8.2, 1, 14), (15, -9.6, 7.2, -1, 13), (-6, -12.6, 5., 1, 16), (-22.5, -9.5, 4.4, 1, 5)):
                    curl(m.green2 if q < 8.5 else m.copper, put, f * u, v, q, f * g, tail, 1.55 + .05 * q)
            else:
                courses(e, s, l, x, y)
        for s in sorted({round(v, 1) for s, l in e.modules(72.) for v in (s, s + l) if 3 < v < e.len - 3}):
            if dice(*e.world(s), 15) < .55:  # a rain pipe on the joint, or a flat pier
                B.tube(m.green2, [e.at(s, 2.8, 63), e.at(s, 2.8, 8), e.at(s, 6.4, 4.6)], 2.1, 12)
                for z in (16, 36, 54):
                    ring_of(m.copper, e.at(s, 2.8, z), UP, 2.3, .9, 14, 6)
                    B.on(m.copper, e, s - 4, s + 4, -.4, 1., z - 1.2, z + 1.2, .3)
            else:
                B.on(m.pale, e, s - 3.6, s + 3.6, -1, 1.5, 9, 58, .6)
                B.on(m.pale, e, s - 4.8, s + 4.8, -1, 2.6, 53, 58.4, .7)
    for e, s in LAMPS:  # a copper bowl of St. Elmo's fire
        B.on(m.copper, e, s - 3.4, s + 3.4, -1, 2.2, 28, 41, .6)
        B.tube(m.copper, [e.at(s, 1.4, 30), e.at(s, 5, 29.4), e.at(s, 8.6, 32.4), e.at(s, 8.8, 35)], 1., 8)
        p = e.at(s, 8.8, 35)
        B.lathe(m.gilt, p, UP, [(.01, 0), (2.4, .4), (5., 2.6), (5.9, 5.2), (6.5, 5.6), (5.6, 5.6), (4.4, 3.4), (.01, 2.6)], 20)
        elmo(fire, p + UP * 3. * U, rng, 1.5)
        q = e.at(s, 13, 52)
        spot(q, q + e.n.to_3d() * .9 + Vector((0, 0, -1.4)), (.50, .68, 1.), 190, 150, .25, 1.)

    # the tops: a copper roof with standing seams; forked rods and flags along the rim
    have = set(WALLCELLS)
    for i, j in WALLCELLS:
        x0, y0, x1, y1 = cell(i, j)
        across = (i - 1, j) in have or (i + 1, j) in have
        for k in (0, .5):
            if across:
                B.box(m.green2, x0 + 36 * k - .7, y0 + 1.5, 72, x0 + 36 * k + .7, y1 - 1.5, 74.4, .4)
            else:
                B.box(m.green2, x0 + 1.5, y0 + 36 * k - .7, 72, x1 - 1.5, y0 + 36 * k + .7, 74.4, .4)
    for p, q, d, n, rim in tops():
        long = (q - p).length
        if not rim:
            continue
        count, heads = max(1, round(long / 108)), []
        for i in range(count + 1):
            c = p + d * long * i / count
            B.lathe(m.pale, at(c.x, c.y, 72), UP, [(6., 0), (6., 3), (4.6, 4), (3.6, 7), (.01, 7)], 8)
            foot = at(c.x, c.y, 78)
            string(m.copper, [foot, foot + UP * 18 * U], [1.4, 1.1], 9)
            for w in (-1, 1):  # his staff's fork
                o = Vector((d.x, -d.y, 0)) * w
                string(m.copper, [foot + UP * 14 * U, foot + (UP * 16.5 + o * 4.4) * U, foot + (UP * 19 + o * 3.) * U, foot + (UP * 22 + o * 5.) * U, foot + (UP * 28 + o * 2.4) * U], [.9, 1.1, .9, .9, .1], 7)
            string(m.gilt, [foot + UP * 18 * U, foot + UP * 21 * U, foot + UP * 26 * U], [1.1, 1.7, .1], 8)
            heads.append(foot + UP * 12 * U)
        for a, b in zip(heads, heads[1:]):
            line = [a.lerp(b, k / 12) - UP * 4 * 6. * (k / 12) * (1 - k / 12) * U for k in range(13)]
            B.tube(m.beam, line, .35, 5)
            for k in range(1, 12):
                c, w = line[k], (b - a).normalized() * 3.1 * U
                blow = (Vector((1, .1, 0)) * rng.uniform(3.5, 6.) - UP * rng.uniform(6.4, 8.2)) * U
                B.put(m.strip[int(dice(k, c.x * 7, c.y * 5) * 4)], [c - w, c + w, c + w * .9 + blow, c - w * .9 + blow, c + blow * .5 + Vector((0, 1, 0)) * .7 * U], [(0, 4, 1), (1, 4, 2), (2, 4, 3), (3, 4, 0)])

    # the floor: flagstones running with rain, a wind rose in the middle
    flags = [concrete('Wet flag %d' % k, c, 0., .4, .40) for k, c in enumerate(((.112, .128, .160), (.134, .151, .184), (.094, .109, .139)))]
    B.box(Mat('Joint', (.030, .035, .046), .5).m, -120, -20, -90, 1720, 920, -.9)
    for x, y in TILES + [(782, y) for y in range(18, 882, 72)]:
        r, w = dice(x, y), 36 if x == 782 else 72
        parts = [(0, 0, w, 72)] if r < .30 else [(0, 0, w, 30), (0, 30, w, 72)] if r < .5 else [(0, 0, w * .56, 72), (w * .56, 0, w, 72)] if r < .72 else [(0, 0, w * .5, 40), (w * .5, 0, w, 40), (0, 40, w, 72)]
        for k, (a, b, c, d) in enumerate(parts):
            B.box(flags[int(dice(x + k, y, 3) * 3)], x + a + .7, y + b + .7, -4, x + c - .7, y + d - .7, -.25 * dice(x, y + k, 4), 1.)
    inlay = [concrete('Inlay %d' % k, c, .2, .3, .5) for k, c in enumerate(((.215, .245, .285), (.150, .205, .215)))]
    mid = on_top(800, 450, .05)
    for r0, r1 in ((100, 104), (66, 68)):
        ringed(inlay[1], mid, r0, r1, .1, 96)
    for k in range(16):
        a, long, wide = math.pi / 8 * k, 96 if k % 4 == 0 else 74 if k % 2 == 0 else 60, .16 if k % 2 == 0 else .08
        tip, l, r = (long * math.cos(a), long * math.sin(a)), (26 * math.cos(a - wide * 2), 26 * math.sin(a - wide * 2)), (26 * math.cos(a + wide * 2), 26 * math.sin(a + wide * 2))
        cut(inlay[0], mid, [(0, 0), l, tip], 0, .12 + .01 * (k % 2 == 0))
        cut(inlay[1], mid, [(0, 0), tip, r], 0, .12 + .01 * (k % 2 == 0))

    # drums in their frames in the crates' places
    for p in D['props']:
        x, y = p['pos']
        h, z = p['hw'] - .4, 33
        for u in (-1, 1):
            for v in (-1, 1):
                B.box(m.beam, x + u * h, y + v * h, 0, x + u * (h - 5), y + v * (h - 5), z + 2, .7)
                B.box(m.copper, x + u * (h + .3), y + v * (h + .3), z - 3, x + u * (h - 5.3), y + v * (h - 5.3), z + 2.6, .6)
            for z0, z1 in ((3, 8), (z - 9, z - 4)):
                B.box(m.beam_x, x - h + 4, y + u * h, z0, x + h - 4, y + u * (h - 3), z1, .5)
                B.box(m.beam_x, x + u * h, y - h + 4, z0, x + u * (h - 3), y + h - 4, z1, .5)
        drum(m, at(x, y, z), UP, h - 2.6, z - 2, on_top(x, y, z), 20)
    turret_mounts(m.dark, m.copper, red)
    clouds()
    world((.40, .52, .78), .95)
    key((.86, .92, 1.), 4.2, 3.6)
    return .55


# --- struck: sand that lightning has fused ------------------------------------------------------------------------------------------------

def fulgurite(mats, p, rng, high, lean=(0, 0)):
    """What lightning leaves in sand, dug out and stood up: a crusted glass tube, branching."""
    def grow(a, way, long, r, deep):
        n, pts = max(3, int(long / 3.4)), [a]
        for k in range(n):
            way = (way + Vector(rng.normal(0, .26, 3)) + UP * .05).normalized()
            pts.append(pts[-1] + way * long / n * U)
        string(mats[0], pts, [r * (1 - .72 * k / n) * rng.uniform(.84, 1.2) for k in range(n)] + [r * .20], 7)
        if deep:
            for _ in range(2 if deep > 1 else 1 + int(rng.random() < .5)):
                k = int(rng.integers(max(1, n // 3), n))
                out = Vector((rng.normal(), rng.normal(), 0)).normalized()
                grow(pts[k], (way * .8 + out * .95 + UP * .2).normalized(), long * rng.uniform(.42, .62), r * .60, deep - 1)
        elif rng.random() < .55:
            B.lathe(mats[1], pts[-1], way, [(.01, -.6), (r * .52, 0), (.01, .9)], 6)
    grow(p, Vector((lean[0], lean[1], 1)).normalized(), high, 1.9, 2)


def struck():
    rng = np.random.default_rng(11)
    glass = black_glass('Fused glass', (.050, .062, .100), .16)
    glass2 = black_glass('Fused glass, smoky', (.085, .092, .130), .24)
    crust = dusted('Glass under sand', (.095, .106, .150), (.225, .215, .235))
    sandy = concrete('Crusted sand', (.300, .285, .300), stain=.5, rough=.95)
    tube = concrete('Fulgurite', (.400, .385, .410), stain=.45, rough=.62)
    hues = ((.84, .92, 1.), (.36, .56, 1.), (.40, .32, 1.))
    vein = figure_lights('Struck', hues, (12., 5.5, 2.4))
    faint, caught = figure_lights('Struck, fading', hues[1:] + hues[2:], (.9, .55, .35)), figure_lights('Struck, caught', hues, (3.6, 1.9, 1.))
    tip, red = glow('Fulgurite tip', (.46, .62, 1.), 9.), glow('Red', RED, 14.)
    molten = Mat('Molten glass', (.9, .3, .05), .2)
    f = molten.n('ShaderNodeLayerWeight')
    f.inputs[0].default_value = .5
    molten.link(mix(molten, f.outputs['Facing'], (1., .72, .28), (.92, .16, .03)), 'Emission Color').set('Emission Strength', 9.)

    # the figures: some struck from above, some from a corner, one from both sides
    figs = [branching(20 + k, 66, 47, roots) for k, roots in enumerate(([(-6, 24)], [(12, 24)], [(-31, 22)], [(0, 24), (4, -24)], [(26, 23)], [(-14, 24), (22, 24)]))]
    cube = [branching(60 + k, 36, 26, [(rng.uniform(-9, 9), 13)], 110, 1.5, 2.3, 14) for k in range(4)]
    lids = [branching(80 + k, 36, 36, [(rng.uniform(-14, 14), 17)], 130, 1.5, 2.3, 14) for k in range(3)]
    runs = [branching(90 + k, 210, 24, [(-104, 0)], 420, 1.9, 2.8, 26, .34) for k in range(3)]

    for pts, hole in LOOPS:
        B.sweep(glass, pts, [(-5., -10), (-5., 66)])
        moulding(sandy, pts, [(11, -2.), (8, .7), (4.4, 3.2), (1.6, 6.8), (-.4, 9.4), (-3, 10)], 3.4, 7.)
        moulding(crust, pts, [(-4, 57), (.6, 57.6), (2.6, 60.4), (3.2, 64.6), (2.5, 69.), (.4, 71.8), (-3.6, 72.6), (-7, 72.4)], 2.6, 7.)
    B.fill(crust, LOOPS, -7, 72.3)
    for e in EDGES:
        x0, y0 = e.world(0)
        height = lambda s, z: -.9 + 2.5 * (soft(s + x0 * 1.7 + y0, z * 1.25, 19, 7) - .5) + 1.2 * (soft(s * 1.3 + x0, z + y0, 8, 9) - .5)
        n, k = max(2, round(e.len / 4.5)), 13
        grid = [e.at(e.len * i / n, height(e.len * i / n, 6 + 53 * j / k), 6 + 53 * j / k) for j in range(k + 1) for i in range(n + 1)]
        B.put(glass, grid, [(j * (n + 1) + i, j * (n + 1) + i + 1, (j + 1) * (n + 1) + i + 1, (j + 1) * (n + 1) + i) for j in range(k) for i in range(n)])
        for s, l in (e.modules(72.) if e.len > 30 else []):
            x, y = e.world(s + l / 2)
            r, mid = dice(x, y, 3), s + l / 2
            if l < 60 or lamped(e, s, l):
                continue
            if r < .62:
                put, flip = on_face(e, mid, 34), 1 if dice(x, y, 5) < .5 else -1
                old = r > .47
                burnt(faint if old else vein, put, figs[int(dice(x, y, 6) * len(figs))], lambda u, v, mid=mid: height(mid + u, 34 + v) + .1, flip)
                if not old:
                    q = e.at(mid, 9, 36)
                    spot(q, q + e.n.to_3d() + Vector((0, 0, -1.)), (.34, .48, 1.), 130, 140, .6, 1.)
            elif r < .90:  # sand blown up against the wall, a fulgurite or two in it
                for q, (u, w, high) in enumerate(((-13, 21, 15), (11, 25, 20), (2, 33, 9))):
                    blob(sandy, on_face(e, mid, -1), (u + 6 * dice(x, q, 8), 0, -1.5), (w, high * (.8 + .4 * dice(y, q, 9)), 9.5 - q), 0, 26, 9, -.2)
                for u in (-12, 14)[:1 + (r > .72)]:
                    fulgurite((tube, tip), e.at(mid + u, 6, 9), rng, 21, (e.n.x * .10, e.n.y * .10))
    for e, s in LAMPS:  # still molten where it was struck last: a hole and what ran out of it
        put = on_face(e, s, 43)
        blob(sandy, put, (0, 0, -1.6), (8.6, 7.4, 2.8), 0, 20, 5, 0.)
        blob(molten.m, put, (0, 0, -.6), (5.6, 4.8, 3.), 0, 18, 6, 0.)
        for u, long, r in ((-2.6, 13, 1.5), (.8, 21, 1.9), (3.6, 9, 1.2)):
            string(molten.m, [put(u, 0, 1.6), put(u * 1.1, -5, 1.6), put(u * 1.2, -5 - long * .6, 1.), put(u * 1.2, -5 - long, 1.1), put(u * 1.2, -7 - long, .8)], [r, r * .9, r * .62, r * .95, r * .2], 9)
        q = e.at(s, 14, 48)
        spot(q, q + e.n.to_3d() * .9 + Vector((0, 0, -1.4)), (1., .50, .20), 175, 150, .25, 1.)

    # the tops: glass under blown sand, an old figure here and there, fulgurites along the rim
    for p, q, d, n, rim in tops():
        long = (q - p).length
        if rim:
            k = 0.
            while k < long:
                c = p + d * k + n * rng.uniform(-7, 7)
                fulgurite((tube, tip), at(c.x, c.y, 71), rng, rng.uniform(17, 30))
                k += rng.uniform(26, 58)
        for k in range(int(long / 216) + 1):
            c = p + d * (108 + 216 * k)
            if 216 * k + 180 > long or rim or dice(c.x, c.y, 3) < .4:
                continue
            put = lambda u, v, h, c=c: at(c.x + d.x * u + n.x * v, c.y + d.y * u + n.y * v, 72.6 + h)
            burnt(faint, put, runs[int(dice(c.x, c.y, 2) * 3)], lambda u, v: .7, 1., 1., .19)

    # the floor: dark sand in ripples, splinters of glass by the walls
    sand = Mat('Dark sand', (.128, .126, .152), .94, 0., spec=.2)
    big = noise(sand, .35, 5., .6, .5)
    wave = sand.n('ShaderNodeTexWave', wave_type='BANDS', bands_direction='DIAGONAL', Scale=1.15, Distortion=5.5, Detail=2.5)
    wave.inputs['Detail Scale'].default_value = .55
    sand.link(sand.coords(), wave.inputs['Vector'])
    c = mix(sand, ramp(sand, big, .3, .7, 0, 1), (.096, .096, .120), (.158, .154, .180))
    sand.link(mix(sand, ramp(sand, wave.outputs[1], .1, .9, .0, .30), c, (.190, .186, .214)), 'Base Color')
    bump(sand, (wave.outputs[1], .40, .04), (noise(sand, 26., 3.), .20, .008))
    B.box(sand.m, -120, -20, -4, 1720, 920, 0)
    for e in EDGES:
        for k in range(int(e.len / 9)):
            s, out = rng.uniform(4, max(5, e.len - 4)), 10 + abs(rng.normal(0, 8))
            x, y = e.world(s, out)
            if solid(x, y) or not (0 < y < 900):
                continue
            a, l, w = rng.uniform(0, 6.28), rng.uniform(1.6, 4.6), rng.uniform(.8, 1.8)
            c, q = math.cos(a), math.sin(a)
            top, put = rng.uniform(.8, 2.4), on_top(x, y, 0)
            rim = [(l * c, l * q), (-w * q, w * c), (-l * .7 * c, -l * .7 * q), (w * q, -w * c)]
            B.put(glass2 if k % 3 else tube, [put(u, v, 0) for u, v in rim] + [put(.2 * l * c, .2 * l * q, top)], [(0, 1, 4), (1, 2, 4), (2, 3, 4), (3, 0, 4)])

    # blocks of glass in the crates' places, a figure caught in each
    clear = black_glass('Glass block', (.070, .090, .150), .10)
    for p in D['props']:
        x, y = p['pos']
        h, z = p['hw'] - 1., 34
        B.box(clear, x - h, y - h, -1, x + h, y + h, z, 2.4)
        pts, sides = around(x, y, h)
        moulding(sandy, pts, [(4.4, -1), (2.6, 1.2), (.8, 3.2), (-1, 4.)], 1.8, 6.)
        for k, e in enumerate(sides):
            burnt(caught, on_face(e, h, 18.), cube[int(dice(x, y, 50 + k) * 4)], lambda u, v: .05, 1 if k % 2 else -1, .94, .17)
        burnt(caught, on_top(x, y, z), lids[int(dice(x, y, 55) * 3)], lambda u, v: .05, 1 if dice(x, y, 56) < .5 else -1, .94, .17)
    turret_mounts(glass2, tube, red)
    beyond((.020, .020, .030), (.4, .5, 1.), bright=.0)
    world((.46, .50, .78), .95)
    key((.92, .92, 1.), 4.6, 4.2)
    return .5
