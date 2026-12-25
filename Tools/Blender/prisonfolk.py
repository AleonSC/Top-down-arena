"""What guard.py, officers.py, turnkey.py, rioter.py and shiv.py share. Their pieces are the lineup's own (WardenLineup/parts.py), sculpted standing at rest with the
arms out, then cut down to the game's budget and cut off where the next piece covers them; here too are the skeleton, the poses and the gaits.
Needs scikit-image and scipy beside bpy and numpy. A field: a function of places (n x 3) that is below 0 inside the thing."""
import os
import sys
HERE = os.path.dirname(os.path.abspath(__file__))
sys.path[:0] = [HERE, os.path.join(HERE, 'WardenLineup')]
from figure import *
from scipy.sparse import coo_matrix
from scipy.sparse.csgraph import connected_components
import clay
import parts

AD, AN, X = unit(V(0, 0.74, -0.673)), unit(V(0, 0.673, 0.74)), V(1, 0, 0)  # an arm at rest: along it, the back of its hand, what it holds


class Take:
    """Stands in for the lineup's figure: keeps the field (f) or the mesh (m) of each part its functions make."""
    def __init__(self): self.f, self.m = {}, {}
    def clay(self, name, f, *_, **__): self.f[name] = f
    def put(self, name, m, *_, **__): self.m[name] = m
    def strap(self, *_, **__): pass
    patch = text = strap


# --- a piece: a field or a mesh, light ---
grown = {}  # (each field's fine mesh, for the next level of detail)


def fine(key, f, h, cuts, region):
    if key not in grown:
        def g(P):
            d = f(P)
            for c, lap in cuts: d = np.maximum(d, -(c(P) + lap))
            return d
        m = clay.mesh(g, h, region or clay.REGION); c = m.P[m.T].mean(1); keep = np.ones(len(c), bool); own = f(c)
        for q, lap in cuts: keep &= ~((np.abs(q(c) + lap) < 0.4 * h) & (own < -0.15 * h))
        T = m.T[keep]; n = len(m.P); i = np.concatenate([T[:, 0], T[:, 1]]); _, own = connected_components(coo_matrix((np.ones(len(i), bool), (i, np.concatenate([T[:, 1], T[:, 2]]))), (n, n)), False)
        size = np.bincount(own[T[:, 0]], minlength=own.max() + 1); grown[key] = m.P, T[size[own[T[:, 0]]] > 0.04 * len(T)]  # (no crumbs)
    return grown[key]


def piece(name, src, tris, h=0.3, cuts=(), region=None, keep=None):
    """A light piece of about `tris` triangles. cuts: (field, lap): cut off `lap` inside what covers it, nothing left under there (the game
    has no depth buffer). keep: only the faces whose middles it picks."""
    P, T = fine(name, src, h, cuts, region) if callable(src) else (src.P, src.T)
    if keep is not None: T = T[keep(P[T].mean(1))]
    me = bpy.data.meshes.new(name); at = np.stack([P[:, 1], -P[:, 0], P[:, 2]], 1) * U
    me.vertices.add(len(at)); me.vertices.foreach_set('co', at.astype(np.float32).ravel()); me.loops.add(len(T) * 3); me.loops.foreach_set('vertex_index', T.astype(np.int32).ravel())
    me.polygons.add(len(T)); me.polygons.foreach_set('loop_start', np.arange(0, len(T) * 3, 3, dtype=np.int32)); me.update(); me.validate()
    ob = bpy.data.objects.new(name, me); bpy.context.collection.objects.link(ob); bm = bmesh.new(); bm.from_mesh(me)
    bmesh.ops.delete(bm, geom=[v for v in bm.verts if not v.link_faces], context='VERTS'); bm.to_mesh(me); bm.free()
    return lighter(ob, tris)


def lighter(ob, tris):
    """Down to `tris` triangles; where collapsing edges gets stuck (specks along a cut, thin rims, small loops), again from the whole piece with
    near corners welded first, a little further each time."""
    whole = ob.data.copy(); weld = 0.0
    for _ in range(12):
        for _ in range(3):
            n = sum(len(p.vertices) - 2 for p in ob.data.polygons)
            if n > tris * 1.06: modified(ob, 'DECIMATE', ratio=tris / n, use_collapse_triangulate=True)
        if sum(len(p.vertices) - 2 for p in ob.data.polygons) <= tris * 1.15: break
        weld = weld * 1.3 or 0.35; bm = bmesh.new(); bm.from_mesh(whole); bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=weld * U); seen = {}
        for f in list(bm.faces): seen.setdefault(frozenset(v.index for v in f.verts), []).append(f)  # (two faces on the same corners: neither shows)
        bmesh.ops.delete(bm, geom=[f for fs in seen.values() if len(fs) > 1 for f in fs], context='FACES'); bm.to_mesh(ob.data); bm.free()
    bpy.data.meshes.remove(whole)
    return ob


class Laid:
    """A thin sheet laid on the field `base`: rows(level) gives a grid of places beside it, taken along `way` onto it and `lift` off it (a pair: close up, further off, where what's under it is coarser)."""
    def __init__(self, base, way, rows, lift=0.3, far=40.0): self.base, self.way, self.rows, self.lift, self.far = base, way, rows, lift, far
    def at(self, level):
        P, T = [], []; n = 0
        for g in self.rows(level):
            g = np.asarray(g, np.float32); a, b = g.shape[:2]; p, nr = clay.settle(self.base, clay.cast(self.base, g.reshape(-1, 3), self.way, self.far), 3); w = np.asarray(self.way, float)
            p = p + nr * (self.lift if np.isscalar(self.lift) else self.lift[level > 0]); t = clay.quads(a, b); c = np.cross(p[t[:, 1]] - p[t[:, 0]], p[t[:, 2]] - p[t[:, 0]]); t = np.where(((c @ w) > 0)[:, None], t[:, ::-1], t); P.append(p); T.append(t + n); n += len(p)
        T = np.concatenate(T); P = np.concatenate(P); c = np.cross(P[T[:, 1]] - P[T[:, 0]], P[T[:, 2]] - P[T[:, 0]]); return clay.Mesh(P, T[np.linalg.norm(c, axis=1) > 1e-3])


class Made:
    """A mesh of its own for each level: fn(level)."""
    def __init__(self, fn): self.at = fn
def both(*things): return Made(lambda l: clay.join([t.at(l) for t in things]))
def turned(prof, fr, sides): return Made(lambda l: clay.turned(prof[l], fr, sides[l]))  # (a profile and its sides at each level)


class Wrap:
    """A field's skin as rings of corners round a line, so a limb with few triangles bends clean at its joint and never webs to the body: rows(level)
    gives how many sides, and its rings from one end to the other: (a place on the line, the way the line goes, how far the ring's rays lean that
    way). ends: whether each end is closed. close: the field itself at the closest level (cut down by `tris`), its folds and all."""
    def __init__(self, f, rows, ends=(True, False), start=(1, 0, 0), close=True): self.f, self.rows, self.ends, self.start, self.close = f, rows, ends, np.asarray(start, float), close
    def at(self, level):
        if level == 0 and self.close: return self.f
        n, rows = self.rows(level); P = []; q = np.arange(n) * math.tau / n; full = 1 + 0.55 * (1 / math.cos(math.pi / n) - 1)  # (out a little: flat sides cut a round thing's corners)
        def ray(o, d):  # (in from 26 out; the line itself where it meets nothing)
            t = np.zeros(len(d))
            for _ in range(60): t = np.minimum(t + self.f((o + d * (26 - t[:, None])).astype(clay.F)) * 0.8, 26)
            return o + d * (26 - t[:, None])
        for o, u, lean in rows:
            o, u = np.asarray(o, float), unit(u); a = unit(self.start - u * np.dot(self.start, u)); d = np.cos(q)[:, None] * a + np.sin(q)[:, None] * np.cross(u, a); d = d * math.cos(lean) + u * math.sin(lean); P.append(o + (ray(o, d) - o) * full)
        T = [clay.quads(len(rows), n, False, True)]; k = len(rows) * n; j = np.arange(n)
        for end, i, s in ((self.ends[0], 0, -1), (self.ends[1], len(rows) - 1, 1)):
            if end: d = unit(rows[i][1])[None] * s; o = np.asarray(rows[i][0], float); P.append(ray(o, d)); T.append(np.stack([np.full(n, k), i * n + (j if s > 0 else (j + 1) % n), i * n + ((j + 1) % n if s > 0 else j)], 1)); k += 1
        P, T = np.concatenate(P), np.concatenate(T); c = np.cross(P[T[:, 1]] - P[T[:, 0]], P[T[:, 2]] - P[T[:, 0]]); e = np.linalg.norm(c, axis=1); o = np.array([r[0] for r in rows], float).mean(0)
        return clay.Mesh(P, (T if np.einsum('ij,ij->', c, P[T].mean(1) - o) > 0 else T[:, ::-1])[e > 1e-3])


def links(run, size, r, sides=((8, 4), (5, 3), (4, 3))):
    """A chain's links along run (place, way, turn round it), each level's `sides`: round the link, round its bar."""
    def at(l):
        m, k = sides[l]; P, T = [], []; n = 0; a, b = np.arange(m) * math.tau / m + math.pi / m, np.arange(k) * math.tau / k
        for o, d, q in run:
            d = unit(np.asarray(d, float)); h = V(0, 1, 0) if abs(d[1]) < 0.8 else X; y = unit(np.cross(d, h)); z = np.cross(d, y); v = y * math.cos(q) + z * math.sin(q); w = np.cross(d, v); c = np.stack([np.cos(a) * size, np.sin(a) * size * 0.62], 1); out = c / np.linalg.norm(c, axis=1)[:, None]
            c = c[:, None] + out[:, None] * (np.cos(b) * r)[None, :, None]; P.append((np.asarray(o, float) + c[..., :1] * d + c[..., 1:] * v + (np.sin(b) * r)[None, :, None] * w).reshape(-1, 3)); i, j = np.meshgrid(np.arange(m), np.arange(k), indexing='ij'); f = lambda x, y: (x % m) * k + y % k
            T += [np.stack([f(i, j), f(i + 1, j), f(i + 1, j + 1)], -1).reshape(-1, 3) + n, np.stack([f(i, j), f(i + 1, j + 1), f(i, j + 1)], -1).reshape(-1, 3) + n]; n += m * k
        return facing(np.concatenate(P), np.concatenate(T), m * k)
    return Made(at)


def facing(P, T, each):
    """Every closed bit of `each` corners turned right side out (by its volume)."""
    a, b, c = P[T[:, 0]], P[T[:, 1]], P[T[:, 2]]; own = T[:, 0] // each; mid = np.stack([np.bincount(np.arange(len(P)) // each, P[:, i]) / each for i in range(3)], 1)[own]
    vol = np.bincount(own, np.einsum('ij,ij->i', a - mid, np.cross(b - mid, c - mid))); return clay.Mesh(P, np.where((vol[own] < 0)[:, None], T[:, ::-1], T))


BARS = [(-1, 1, 1, 1), (-1, 1, -1, 0), (1, 1, 1, 0), (-1, 0, 1, 0), (-1, 0, -1, -1), (1, 0, 1, -1), (-1, -1, 1, -1)]  # a seven-segment digit: top, up-left, up-right, mid, low-left, low-right, bottom
def digits(base, places, n=2, thick=0.2, show=None):
    """A number on `base`: its digits' bars, each its own row (N<digit><bar>) so the game lights those it needs. places: (the way onto it, its
    middle, the reader's right, half a digit's width and height); show: these bars alone, as one row (a number that never changes)."""
    def rows(d, i, way, at, right, hw, hh):
        y0, z0, y1, z1 = BARS[i]; at, right, w = np.asarray(at, float) + np.asarray(right, float) * (d - (n - 1) / 2) * hw * 3.1, np.asarray(right, float), hw * 0.36; flat = z0 == z1
        def g(l):
            u = np.linspace(0, 1, 3 if l == 0 and flat else 2); p = [at + right * (hw * lerp(y0, y1, k) + (w * (2 * k - 1) * 0.9 if flat else 0)) + V(0, 0, 1) * (hh * lerp(z0, z1, k)) for k in u]; return [bar(p, w, V(0, 0, 1) if flat else right)]
        return Laid(base, way, g, thick)
    if show: return both(*[rows(d, i, *p) for p in places for d, bars in enumerate(show) for i in bars])
    return {f'N{d}{i}': both(*[rows(d, i, *p) for p in places]) for d in range(n) for i in range(7)}


STROKES = dict(S='afgcd', E='adefg', C='adef', U='bcdef', I='m', T='am', F='aefg', O='abcdef', Y='fbgn', R='abefgk')  # which of a letter's strokes it has
LINES = dict(a=(0, 1, 1, 1), b=(1, 1, 1, 0.5), c=(1, 0.5, 1, 0), d=(0, 0, 1, 0), e=(0, 0.5, 0, 0), f=(0, 1, 0, 0.5), g=(0, 0.5, 1, 0.5), k=(0.3, 0.5, 1, 0), m=(0.5, 1, 0.5, 0), n=(0.5, 0.5, 0.5, 0))
def letters(base, word, way, at, right, tall, wide, gap, thick=0.35, w=0.3):
    """A word on `base` in plain strokes, about its middle `at`, `right` the reader's right; each letter `tall` and `wide`, `gap` between."""
    at, right = np.asarray(at, float), np.asarray(right, float); up = V(0, 0, 1); n = len(word); g = []
    for i, ch in enumerate(word):
        for q in STROKES[ch]:
            x0, z0, x1, z1 = LINES[q]; a, b = (right * ((i - (n - 1) / 2) * (wide + gap) + (x - 0.5) * wide) + up * (z - 0.5) * tall for x, z in ((x0, z0), (x1, z1))); d = unit(b - a); g.append(bar([at + a - d * w * 0.9, at + b + d * w * 0.9], w, np.cross(d, way)))
    return Laid(base, way, lambda l: g, thick)


class Hoop:
    """Bands laid right round the field about the upright line at `x`: rows(level) -> (height, half how tall, how many sides) of each."""
    def __init__(self, f, rows, lift=0.3, x=0.0): self.f, self.rows, self.lift, self.x = f, rows, lift, x
    def at(self, level):
        P, T = [], []; k = 0
        for z, half, n in self.rows(level):
            q = np.arange(n) * math.tau / n; d = np.stack([np.cos(q), np.sin(q), 0 * q], 1); lift = self.lift + 9 * (1 / math.cos(math.pi / n) - 1) * 0.6
            for s in (-1, 1):
                o = V(self.x, 0, z + s * half); t = np.zeros(n)
                for _ in range(60): t = np.minimum(t + self.f((o + d * (26 - t[:, None])).astype(clay.F)) * 0.8, 26)
                P.append(o + d * (26 - t[:, None] + lift))
            j = np.arange(n); i = (j + 1) % n; T += [np.stack([k + j, k + i, k + n + i], 1), np.stack([k + j, k + n + i, k + n + j], 1)]; k += 2 * n
        return clay.Mesh(np.concatenate(P), np.concatenate(T))


def bar(pts, half, across):
    """A strip's grid: along pts, `half` (or one a point) to each side the way `across`."""
    pts = np.asarray(pts, float); h = np.broadcast_to(np.asarray(half, float), (len(pts),))[:, None]; return np.stack([pts - h * np.asarray(across, float), pts + h * np.asarray(across, float)], 1)


def disc(at, r, n=8, u=(0, 1, 0), v=(0, 0, 1)):
    """A round sheet's grid, `r` (or a function of the angle) wide."""
    a = np.linspace(0, math.tau, n + 1); r = r if callable(r) else lambda q, r=r: r; at = np.asarray(at, float); return [[at, at + (np.asarray(u, float) * math.cos(q) + np.asarray(v, float) * math.sin(q)) * r(q)] for q in a]


def above(z): return lambda P: np.maximum(P[:, 2] - z, np.abs(P[:, 1]) - 14)  # cuts off what is below z (but not the arms, hanging out there)...
def below(z): return lambda P: z - P[:, 2]  # ...or over it


def drawn(rows, names, level, over=()):
    """rows: (name, material, source, triangles at each level, its bones, what piece() takes). Every piece, painted, weighted and shaded. over: what
    else shades them."""
    out = {}; apart = []
    for name, mat, src, tris, bones, kw in rows:
        if not tris[math.ceil(level)]: continue
        kw = dict(kw); alone = kw.pop('apart', False); shade = kw.pop('shade', None); own = hasattr(src, 'at'); src = src.at(level) if own else src  # (own: a mesh made for this level, not cut down)
        o = piece(name, src, 99999 if own and not callable(src) else tris[int(level)], **kw); paint(o, mat, names); out[name] = o
        if shade: shaded(o, shade)
        for f in o.data.polygons: f.use_smooth = True
        o.data.set_sharp_from_angle(angle=math.radians(42)); weigh(o, bones)
        if alone: apart.append(o)
    occlusion([o for o in out.values() if o not in apart], over=over)
    if apart: occlusion(apart, floor=0.6)
    return out


# --- the body ---
class Folk:
    """One's sizes: hip height, shoulders, reach, hands; y + is its left ('L'). grip: how thick what it holds is (a pair: in its left, its right)."""
    def __init__(self, hip, broad=1.0, reach=23.0, hand=1.0, grip=0.45, foot=6.4, hem=4.4, gap=4.6, wide=1.0, lean=(0.0, 0.0)):
        self.lean = lean  # (how far what's in its left and right hand leans from square in the fist toward the knuckles)
        self.grips = (grip, grip) if np.isscalar(grip) else tuple(grip); self.hip, self.broad, self.hand, self.foot, self.hem = hip, broad, hand, foot, hem
        self.p = parts.Pose(hip, ((0, -foot, -0.12), (0, foot, 0.12))); self.arm = Arm(V(0, 10.6 * broad, hip + 13), AD, AN, reach / 2, reach / 2, 5 * hand, hand)
        self.offs = tuple(self.offset(g) for g in self.grips)  # from its wrists to the middle of what they hold
        self.ankle = V(-0.6, foot, hem); a = np.array((0, gap * wide, hip - 0.5)); self.thigh = a; self.knee = np.array(clay.ik(a, self.ankle, (1, 0.18, 0.1), float(np.linalg.norm(a - self.ankle)) * 1.03 + 0.3), float)

    def offset(self, grip): return AD * 5 * self.hand - AN * (grip + 0.85 * self.hand)
    def wrist(self, k): return self.arm.at(self.arm.up + self.arm.fore, k=k)
    def wrists(self): return self.wrist(-1), self.wrist(1)  # (the lineup's order)
    def held(self, k, grip=None): return self.wrist(k) + self.offset(grip or self.grips[k < 0]) * V(1, k, 1)
    def hold(self, k, lean=0.0, grip=None):
        """A frame where its hand closes: z along the hole in its fist (or along what it holds, `lean`ing), x toward the knuckles."""
        d = X * math.cos(lean) + AD * V(1, k, 1) * math.sin(lean); return clay.aim(self.held(k, grip), d, AD * V(1, k, 1))
    def fist(self, k, grip=None, trigger=False): q = self.hold(k, 0, grip); g = grip or self.grips[k < 0]; return lambda P: parts.fist(q(P) / self.hand, k, g / self.hand, trigger) * self.hand

    def palm(self, k, curl=0.42, spread=0.2):
        """An open hand, its thumb ahead at rest."""
        m = V(1, k, 1); q = clay.Fr(self.wrist(k) + AD * m * 4.2 * self.hand, R=np.stack([AD * m, np.cross(AN * m, AD * m), AN * m], 1)); return lambda P: parts.open_hand(q(P) / self.hand, k, curl, spread) * self.hand

    def skeleton(self, **more):
        h = self.hip; A = self.arm; w = A.up + A.fore
        s = dict(pelvis=(None, V(0, 0, h - 0.5), V(0, 0, h + 3)), spine=('pelvis', V(0, 0, h + 3), V(0, 0, h + 8)), chest=('spine', V(0, 0, h + 8), V(0, 0, h + 17)), head=('chest', V(-0.6, 0, h + 17.6), V(0.8, 0, h + 27)))
        for k, t in ((1, 'L'), (-1, 'R')):
            m = V(1, k, 1); s['uarm' + t] = ('chest', A.at(0, k=k), A.at(A.up, k=k)); s['farm' + t] = ('uarm' + t, A.at(A.up, k=k), A.at(w, k=k)); s['fist' + t] = ('farm' + t, A.at(w, k=k), A.at(w + 5 * self.hand, k=k))
            s['thigh' + t] = ('pelvis', self.thigh * m, self.knee * m); s['shin' + t] = ('thigh' + t, self.knee * m, self.ankle * m); s['foot' + t] = ('shin' + t, self.ankle * m, V(6.6, k * (self.foot + 0.7), 1.2))
        s.update(more); return s

    # whose each corner is
    def torso(self, p): z = p[2] - self.hip; a, b = smooth(0.4, 5, z), smooth(5, 11, z); return dict(pelvis=1 - a, spine=a * (1 - b), chest=a * b)
    def top(self, p):
        """A shirt with its sleeves, or a bare trunk and arms."""
        A = self.arm; t = 'L' if p[1] > 0 else 'R'; low = max(0, A.sh[2] - 2 - p[2]); w = smooth(-2.6, 2.6, abs(p[1]) - A.sh[1] - 0.6 - 0.35 * min(low, 6) + 0.6 * max(0, low - 6))
        if w <= 0 or A.along(p) < -4: return self.torso(p)
        e = smooth(A.up - 4, A.up + 4, A.along(p)); r = {'uarm' + t: w * (1 - e), 'farm' + t: w * e}
        if w < 1: r['chest'] = 1 - w
        return r
    def legs(self, p):
        t = 'L' if p[1] > 0 else 'R'; h = self.hip; a = smooth(h + 1, h - 4.6, p[2]) * smooth(0.1, lerp(3, 0.3, smooth(h - 4, h - 8, p[2])), abs(p[1])); b = smooth(self.knee[2] + 2.6, self.knee[2] - 2.6, p[2]); f = smooth(self.hem + 1.4, self.hem - 0.6, p[2]) * 0.4
        if a < 1: return {'pelvis': 1 - a, 'thigh' + t: a}
        return {'thigh' + t: 1 - b, 'shin' + t: b} if b < 1 else {'shin' + t: 1 - f, 'foot' + t: f}
    def boot(self, p): t = 'L' if p[1] > 0 else 'R'; a = smooth(self.hem - 0.4, self.hem + 2.2, p[2]); return {'foot' + t: 1 - a, 'shin' + t: a}
    def cuffs(self, p): return {'farmL' if p[1] > 0 else 'farmR': 1.0}
    def sleeved(self, p): t = 'L' if p[1] > 0 else 'R'; e = smooth(self.arm.up - 2.6, self.arm.up + 2.6, self.arm.along(p)); return {'uarm' + t: 1 - e, 'farm' + t: e}  # (a sleeve on its own, not sewn to a shirt)
    def legged(self, p): t = 'L' if p[1] > 0 else 'R'; b = smooth(self.knee[2] + 2.6, self.knee[2] - 2.6, p[2]); f = smooth(self.hem + 1.4, self.hem - 0.6, p[2]) * 0.4; return {'thigh' + t: 1 - b, 'shin' + t: b} if b < 1 else {'shin' + t: 1 - f, 'foot' + t: f}
    def fists(self, p): A = self.arm; t = 'L' if p[1] > 0 else 'R'; w = A.up + A.fore; h = smooth(w - 1.2, w + 1, A.along(p)); return {'farm' + t: 1 - h, 'fist' + t: h}
    def neck(self, p): a = smooth(self.hip + 14.6, self.hip + 18.6, p[2]); return dict(chest=1 - a, head=a)


# --- what a prisoner is made of: rows for drawn() ---
def face_rows(t, h, R, buzz=True, stubble=True, mouth='shout', tris=(840, 210, 60), cover=()):
    """A head (parts.head's fields in t, in its frame h): the skin, cropped hair, stubble, its eyes, a mouth (shouting, worried, or a crooked line). cover: what lies over it."""
    face = t.f['Head']; ahead = V(-1, 0, 0); eye = lambda P: np.minimum(t.f['EyeL'](P), t.f['EyeR'](P)); s = h.s
    def crop(P):
        q = h(P); y = np.abs(q[:, 1]); up = 3.3 + 0.16 * (q[:, 0] - 3) - 0.75 * clay.step(3.4, 5, y); lim = np.where(q[:, 0] > 0, up, np.maximum(-3.6, up + 1.15 * q[:, 0])); return np.maximum(np.maximum(face(P) - 0.3, lim - q[:, 2]), y - 5.4)
    def beard(P):
        q = h(P); y = np.abs(q[:, 1]); return np.maximum.reduce([face(P) - 0.2, y - 4.7, q[:, 2] - 0.3 * np.maximum(0, 3.0 - q[:, 0]) + 2.55, -6.6 - q[:, 2], -0.2 - q[:, 0] - 0.1 * q[:, 2], *([1.05 - np.hypot(y / 2.35, (q[:, 2] + 3.95) / 1.75)] if mouth == 'shout' else [])])
    cuts = [(c, 0.3) for c in cover] + [(above(R.hip + 14.6), 0)]; extra = []
    if buzz: cuts.append((crop, 0.12)); extra.append(('Buzz', 'Buzz', crop, (190, 56, 18), 'head', dict(h=0.2, cuts=[(face, 0.6)] + [(c, 0.3) for c in cover])))
    if stubble: cuts.append((beard, 0.08)); extra.append(('Stubble', 'Stubble', beard, (170, 44, 0), 'head', dict(h=0.17, cuts=[(face, 0.5)])))
    lip = lambda P: clay.ell(np.stack([h(P)[:, 0], np.abs(h(P)[:, 1]), h(P)[:, 2]], 1), (4.4, 0, -4.1), (1.75, 2.75, 2.5)) * s
    line = ((-1.7, -4.45), (-0.6, -3.8), (0.6, -3.8), (1.7, -4.45)) if mouth == 'worry' else ((-1.7, -3.95), (-0.6, -3.85), (0.7, -3.65), (2.1, -3.15))
    if mouth == 'shout':
        extra.append(('Mouth', 'Mouth', Laid(lip, ahead, lambda l: [disc(h.w(12, 0, -3.95), lambda q: s / math.hypot(math.cos(q) / 2.05, math.sin(q) / 1.4), (10, 6, 4)[l])], 0.12), (9, 9, 9), 'head', {}))
        extra.append(('Teeth', 'Teeth', Laid(lip, ahead, lambda l: [bar([h.w(12, y, -3.95 + 0.98 * math.sqrt(max(0, 1 - (y / 2.05) ** 2)) - 0.12) for y in np.linspace(-1.55, 1.55, 5 if l == 0 else 3)], 0.36 * s, (0, 0, 1))] + ([bar([h.w(12, y, -3.95 - 0.98 * math.sqrt(max(0, 1 - (y / 2.05) ** 2)) + 0.05) for y in np.linspace(-1.4, 1.4, 5)], 0.27 * s, (0, 0, 1))] if l == 0 else []), 0.24), (9, 9, 0), 'head', {}))
    else: extra.append(('Mouth', 'Mouth', Laid(face, ahead, lambda l: [bar([h.w(12, y, z) for y, z in line[:: 1 if l == 0 else 3]], (0.1, 0.26, 0.26, 0.12)[:: 1 if l == 0 else 3], (0, 0, 1))], 0.25), (9, 9, 0), 'head', {}))
    return [('Head', 'Skin', face, tris, R.neck, dict(h=0.18, cuts=cuts)), *extra, ('Eyes', 'Eye', eye, (80, 16, 0), 'head', dict(h=0.14, cuts=[(face, -0.02)])),
            ('Pupils', 'Pupil', Laid(eye, ahead, lambda l: [disc(h.w(12, k * 2.0, 0.2), 0.62, 8 if l == 0 else 4) for k in (-1, 1)], 0.05), (9, 9, 0), 'head', {}), ('Brows', 'Brow', t.f['Brows'], (60, 16, 6), 'head', dict(h=0.14, cuts=[(face, 0.1)]))]


def boot_rows(t, legs, R, tris=(250, 80, 24)):
    return [r for s in 'RL' for r in (('Boot' + s, 'Boot', t.f['Boot' + s], tris, R.boot, dict(h=0.2, cuts=[(legs, 0.3), (above(0.9), 0)])), ('Sole' + s, 'Sole', t.f['Boot' + s + 'Sole'], (100, 34, 0), 'foot' + s, dict(h=0.2)))]


# --- the poses, in the body frame ---
def grasp(P, folk, k, at, bar, elbow, free=False, shrug=(0, 0, 0), point=None):
    """An arm reaching so what its hand holds is at `at`, pointing `bar` out of its thumb's side (free: only about that way, its wrist straight);
    shrug: its shoulder moved off its joint; point: where its knuckles point, whatever its forearm does (a gun's barrel)."""
    t = 'L' if k > 0 else 'R'; m = V(1, k, 1); ca, sa = math.cos(folk.lean[k < 0]), math.sin(folk.lean[k < 0]); b = unit(V(*bar)); rest = np.stack([AD * m, AN * m, X], 1); at = np.asarray(at, float); d = unit(at - P.spot('chest', folk.arm.at(0, k=k)) - shrug)
    for i in range(14):
        if free: b = unit(V(*bar) - d * np.dot(V(*bar), d))
        x = d if point is None else unit(V(*point)); x = x - b * np.dot(x, b); x = unit(x) if np.linalg.norm(x) > 0.05 else unit(np.cross(b, V(0, 1, 0)))
        if not free: x, c = b * sa + x * ca, b * ca - x * sa
        else: c = b
        r = np.stack([x, np.cross(c, x) * k, c], 1) @ rest.T
        a = P.spot('chest', folk.arm.at(0, k=k)) + shrug; w = at - r @ (folk.offs[k < 0] * m) - a; w *= max(1, 0.9 * folk.arm.up / np.linalg.norm(w)); d = unit(d + limb(P, 'uarm' + t, 'farm' + t, a + w, V(*elbow), V(-1, 0, 0), shrug))  # (never folded up)
    if free: b = unit(V(*bar) - d * np.dot(V(*bar), d)); r = np.stack([d, np.cross(b, d) * k, b], 1) @ rest.T
    P.set('fist' + t, r)


def stand(folk, bones, root=(0, 0, 0), hips=(0, 0, 0), lean=0.0, yaw=0.0, roll=0.0, head=(0, 0, 0), hands=None, bars=None, elbows=None, feet=None, free=(False, True), shrug=((0, 0, 0), (0, 0, 0)), point=(None, None), toes=(0.0, 0.0)):
    """A figure in a pose. hips, head: pitch, yaw, roll; lean, yaw, roll: its chest's; hands, bars, elbows, free, shrug, point: left then right (grasp);
    feet: each one's step from its place, up, and its pitch; toes: how far each is turned to its left."""
    P = Pose(bones); P.set('pelvis', turn(*hips), root); P.set('spine', turn(lerp(hips[0], lean, 0.55), lerp(hips[1], yaw, 0.5), lerp(hips[2], roll, 0.5))); P.set('chest', turn(lean, yaw, roll)); P.set('head', turn(*head)); toe = 6.4
    for i, (k, t) in enumerate(((1, 'L'), (-1, 'R'))):
        grasp(P, folk, k, hands[i], bars[i], elbows[i], free[i], np.asarray(shrug[i], float), point[i]); x, y, z, pitch = feet[i]; piv = V(toe if pitch > 0 else -2.6, 0, 0) - V(folk.ankle[0], 0, 0) - V(0, 0, folk.hem)
        at = folk.ankle * V(1, k, 1) + V(x, y, z) + turn(0, toes[i]) @ piv - turn(pitch, toes[i]) @ piv; limb(P, 'thigh' + t, 'shin' + t, at, turn(0, toes[i]) @ V(1, k * 0.2, 0.1), V(1, k * 0.18, 0.1)); P.set('foot' + t, turn(pitch, k * 0.1 + toes[i]))
    return P


class Held:
    """A gun in two hands: `main`, `other`: where the left and the right hand close on it, in its own frame (x the way it points, z up; clay.aim's), as the lineup's do."""
    def __init__(self, folk, main, other): self.folk, self.main, self.other = folk, main, other
    def rest(self):
        """Its frame at rest, in the left fist."""
        q = self.folk.hold(1); R = q.R @ self.main.R.T; s = self.folk.hand; return clay.Fr(q.o - R @ self.main.o * s, R=R, s=s)
    def at(self, o, pitch=0.0, yaw=0.0, roll=0.0, hand=None):
        """What stand() takes to hold it at `o`, turned so; hand: the right one elsewhere (its place, bar, point) instead."""
        R = turn(pitch, yaw, roll); o = np.asarray(o, float); g = [(o + R @ h.o * self.folk.hand, R @ h.R[:, 2], R @ h.R[:, 0]) for h in (self.main, self.other)]
        if hand is not None: g[1] = tuple(np.asarray(q, float) for q in hand)
        return dict(hands=[tuple(q[0]) for q in g], bars=[tuple(q[1]) for q in g], point=tuple(tuple(q[2]) for q in g), free=(False, False))


def with_(p, **k): return {**p, **k}


def step(u, half, lift, push, stance=0.5):
    """A foot at u of its cycle: down for `stance` of it, going back with the ground, then swung through; a cycle covers 2 * half / stance."""
    u %= 1.0
    if u < stance: v = u / stance; return (half * (1 - 2 * v), 0, 0, push * smooth(0.62, 1, v) - 0.3 * smooth(0.22, 0, v))
    v = (u - stance) / (1 - stance); return (-half * math.cos(math.pi * v), 0, lift * (math.sin(math.pi * v) ** 0.8), push * (1 + 0.35 * math.sin(math.pi * min(1, v * 1.6))) * (1 - smooth(0.1, 0.72, v)) - 0.3 * smooth(0.7, 1, v))


def wave(u, at): return math.cos(math.tau * (u - at))  # (1 at `at` of a cycle, -1 half a cycle later)
def eased(u, keys, loops=True):
    """A curve through keys (when, a number or several), round a cycle that starts over if it `loops`: smooth, and still where two neighbours are alike."""
    t = [k[0] for k in keys]; v = [np.asarray(k[1], float) for k in keys]; n = len(keys); u = u % 1.0 if loops else u; i = max([j for j in range(n) if t[j] <= u], default=n - 1); at = lambda j: t[j % n] + j // n
    if i == n - 1 and not loops: return v[-1]
    if i == n - 1 and u < t[0]: u += 1
    a, b, c, d = (v[(i + j) % n] for j in (-1, 0, 1, 2)); ta, tb, tc, td = (at(i + j) for j in (-1, 0, 1, 2)); h = tc - tb; x = (u - tb) / h; slope = lambda p, q, r, tp, tq, tr: np.where((q - p) * (r - q) > 0, (r - p) / (tr - tp), 0.0)
    return b * (1 + 2 * x) * (1 - x) ** 2 + c * x * x * (3 - 2 * x) + h * (slope(a, b, c, ta, tb, tc) * x * (1 - x) ** 2 - slope(b, c, d, tb, tc, td) * x * x * (1 - x))
def sides(l, r): return [tuple(l), tuple(r * V(1, -1, 1))]  # (his left and right, both given as if they were his left)
