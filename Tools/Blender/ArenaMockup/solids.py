"""The arena mockup's shapes: the game's wall boxes traced into outlines, mouldings swept round them, modules set along them, and
chamfered boxes, tubes and plates, gathered into one mesh a material. All in the game's units (x right, y down the screen, z up; 25 to a metre)."""
import bpy, bmesh, math
from collections import defaultdict
from mathutils import Matrix, Vector
from mathutils.geometry import tessellate_polygon

U = .04  # metres a unit
MID = (800., 450.)


def W(x, y, z=0.):
    """A place in the arena, in Blender."""
    return Vector(((x - MID[0]) * U, (MID[1] - y) * U, z * U))


def outline(boxes):
    """The union of the boxes as closed outlines, solid on the left of each edge as drawn in (x, -y): [(points, is a hole)]."""
    xs = sorted({v for b in boxes for v in (b[0], b[2])})
    ys = sorted({-v for b in boxes for v in (b[1], b[3])})
    full = [[any(b[0] <= (x0 + x1) / 2 <= b[2] and b[1] <= -(y0 + y1) / 2 <= b[3] for b in boxes) for y0, y1 in zip(ys, ys[1:])] for x0, x1 in zip(xs, xs[1:])]
    at = lambda i, j: 0 <= i < len(xs) - 1 and 0 <= j < len(ys) - 1 and full[i][j]
    go = defaultdict(list)
    for i in range(len(xs) - 1):
        for j in range(len(ys) - 1):
            if not full[i][j]:
                continue
            for other, a, b in ((at(i, j - 1), (i, j), (i + 1, j)), (at(i + 1, j), (i + 1, j), (i + 1, j + 1)),
                                (at(i, j + 1), (i + 1, j + 1), (i, j + 1)), (at(i - 1, j), (i, j + 1), (i, j))):
                if not other:
                    go[a].append(b)
    loops = []
    while go:
        a = next(iter(go))
        path, p, d = [a], a, None
        while True:
            to = go[p]
            if d and len(to) > 1:  # (two corners touching: keep to the same solid, the sharpest left)
                to.sort(key=lambda q: -(d[0] * (q[1] - p[1]) - d[1] * (q[0] - p[0])))
            q = to.pop(0)
            if not to:
                del go[p]
            d, p = (q[0] - p[0], q[1] - p[1]), q
            if p == a:
                break
            path.append(p)
        pts = [Vector((xs[i], ys[j])) for i, j in path]
        n = len(pts)
        pts = [pts[k] for k in range(n) if abs((pts[k] - pts[k - 1]).cross(pts[(k + 1) % n] - pts[k])) > 1e-6]
        area = sum(pts[k - 1].cross(pts[k]) for k in range(len(pts)))
        loops.append((pts, area < 0))
    return loops


def grown(pts, d):
    """The outline moved out of its solid by d (square corners stay square)."""
    out = []
    n = len(pts)
    for k in range(n):
        a, b = (pts[k] - pts[k - 1]).normalized(), (pts[(k + 1) % n] - pts[k]).normalized()
        out.append(pts[k] + d * (Vector((a.y, -a.x)) + Vector((b.y, -b.x))))
    return out


class Edge:
    """One straight stretch of wall face: a point on it is (s along it, d out of it, z)."""
    def __init__(self, a, b):
        self.a, self.len = a, (b - a).length
        self.t = (b - a) / self.len
        self.n = Vector((self.t.y, -self.t.x))

    def at(self, s, d, z):
        p = self.a + self.t * s + self.n * d
        return Vector(((p.x - MID[0]) * U, (p.y + MID[1]) * U, z * U))

    def world(self, s, d=0.):
        p = self.a + self.t * s + self.n * d
        return p.x, -p.y

    @property
    def faces_you(self):
        return self.n.y < -.5

    def frame(self, s, d, z):
        """A drawing's matrix on the face: x along it, y up, facing out."""
        t, n = self.t.to_3d(), self.n.to_3d()
        m = Matrix((t, Vector((0, 0, 1)), n)).transposed().to_4x4()
        return Matrix.Translation(self.at(s, d, z)) @ m

    def modules(self, size, least=30.):
        """The face cut into pieces `size` long, what's left over split between the ends: [(from, length)]."""
        n = int((self.len + .1) // size)
        rest = self.len - n * size
        if rest < .5:
            return [(k * size, size) for k in range(n)]
        if rest >= least:
            return [(0, rest)] + [(rest + k * size, size) for k in range(n)]
        pad = rest / 2
        return [(pad + k * size, size) for k in range(n)]


class Build:
    """Faces gathered by material; done() makes one object of each."""
    def __init__(self):
        self.v, self.f, self.sharp = defaultdict(list), defaultdict(list), set()

    def put(self, mat, verts, faces):
        n = len(self.v[mat])
        self.v[mat] += [tuple(p) for p in verts]
        self.f[mat] += [tuple(n + i for i in f) for f in faces]

    def hexa(self, mat, at, lo, hi, bevel=0., edge=None):
        """A box in any frame `at(a, b, c)`, its edges cut by `bevel`, the cuts of another material if `edge`."""
        lo, hi = list(lo), list(hi)
        for i in range(3):
            if lo[i] > hi[i]:
                lo[i], hi[i] = hi[i], lo[i]
        r = min(bevel, .45 * min(hi[i] - lo[i] for i in range(3)))
        flip = (at(1, 0, 0) - at(0, 0, 0)).cross(at(0, 1, 0) - at(0, 0, 0)).dot(at(0, 0, 1) - at(0, 0, 0)) < 0
        turn = (lambda f: f[::-1]) if flip else (lambda f: f)
        if r <= 0:
            c = [(x, y, z) for z in (lo[2], hi[2]) for y in (lo[1], hi[1]) for x in (lo[0], hi[0])]
            self.put(mat, [at(*p) for p in c], [turn(f) for f in ((0, 2, 3, 1), (4, 5, 7, 6), (0, 1, 5, 4), (2, 6, 7, 3), (0, 4, 6, 2), (1, 3, 7, 5))])
            return
        vid, vs = {}, []
        for s in ((x, y, z) for x in (0, 1) for y in (0, 1) for z in (0, 1)):
            for ax in range(3):  # the corner's point on the face across `ax`
                p = [(hi if s[i] else lo)[i] + (0 if i == ax else (-r if s[i] else r)) for i in range(3)]
                vid[s, ax] = len(vs)
                vs.append(at(*p))
        big, cut = [], []
        for ax in range(3):
            b, c = (ax + 1) % 3, (ax + 2) % 3
            for side in (0, 1):
                q = []
                for u, w in ((0, 0), (1, 0), (1, 1), (0, 1)):
                    s = [0, 0, 0]
                    s[ax], s[b], s[c] = side, u, w
                    q.append(vid[tuple(s), ax])
                big.append(turn(q if side else q[::-1]))
            for u, w in ((0, 0), (1, 0), (1, 1), (0, 1)):  # the cuts along `ax`
                s0, s1 = [0, 0, 0], [0, 0, 0]
                s0[b] = s1[b] = u
                s0[c] = s1[c] = w
                s1[ax] = 1
                s0, s1 = tuple(s0), tuple(s1)
                q = [vid[s0, b], vid[s1, b], vid[s1, c], vid[s0, c]]
                cut.append(turn(q if u != w else q[::-1]))
        for s in ((x, y, z) for x in (0, 1) for y in (0, 1) for z in (0, 1)):
            q = [vid[s, 0], vid[s, 1], vid[s, 2]]
            cut.append(turn(q if sum(s) % 2 else q[::-1]))
        if edge is None or edge == mat:
            self.put(mat, vs, big + cut)
        else:
            self.put(mat, vs, big)
            self.put(edge, vs, cut)

    def box(self, mat, x0, y0, z0, x1, y1, z1, bevel=0., edge=None):
        self.hexa(mat, W, (x0, y0, z0), (x1, y1, z1), bevel, edge)

    def on(self, mat, e, s0, s1, d0, d1, z0, z1, bevel=0., edge=None):
        """A box on a wall face."""
        self.hexa(mat, e.at, (s0, d0, z0), (s1, d1, z1), bevel, edge)

    def sweep(self, mat, pts, profile, closed=False):
        """A moulding round an outline: profile [(out, up)], bottom to top."""
        rings = [[Vector(((p.x - MID[0]) * U, (p.y + MID[1]) * U, z * U)) for p in grown(pts, d)] for d, z in profile]
        n, m = len(pts), len(rings)
        vs, fs = [], []
        for k in range(m if closed else m - 1):  # (each strip its own corners: its edges stay crisp)
            a, b = rings[k], rings[(k + 1) % m]
            for i in range(n):
                j = (i + 1) % n
                c = len(vs)
                vs += [a[i], a[j], b[j], b[i]]
                fs.append((c, c + 1, c + 2, c + 3))
        self.put(mat, vs, fs)

    def fill(self, mat, loops, d, z):
        """The whole outline's top, moved in by -d, at z."""
        pts = [[Vector(((p.x - MID[0]) * U, (p.y + MID[1]) * U, 0.)) for p in grown(l, d)] for l, _ in loops]
        outer = [p for p, (_, hole) in zip(pts, loops) if not hole]
        holes = [p for p, (_, hole) in zip(pts, loops) if hole]
        for o in outer:
            mine = [h for h in holes if inside(h[0], o) and not any(q is not o and inside(h[0], q) and inside(q[0], o) for q in outer)]
            flat = [p for l in [o] + mine for p in l]
            tris = []
            for t in tessellate_polygon([o] + mine):
                a, b, c = (flat[i] for i in t)
                tris.append(t if (b - a).cross(c - a).z > 0 else t[::-1])
            self.put(mat, [(p.x, p.y, z * U) for p in flat], tris)

    def tube(self, mat, pts, r, n=10, caps=True):
        """A pipe through places already in Blender, r in units."""
        r *= U
        pts = [Vector(p) for p in pts]
        rings, up = [], None
        for k, p in enumerate(pts):
            d = (pts[min(k + 1, len(pts) - 1)] - pts[max(k - 1, 0)]).normalized()
            if up is None:
                up = d.orthogonal().normalized()
            up = (up - d * up.dot(d)).normalized()
            side = d.cross(up)
            rings.append([p + r * (math.cos(a) * up + math.sin(a) * side) for a in (2 * math.pi * i / n for i in range(n))])
        vs = [q for g in rings for q in g]
        fs = [(k * n + i, k * n + (i + 1) % n, (k + 1) * n + (i + 1) % n, (k + 1) * n + i) for k in range(len(rings) - 1) for i in range(n)]
        if caps:
            fs += [tuple(range(n))[::-1], tuple(range(len(vs) - n, len(vs)))]
        self.put(mat, vs, fs)

    def lathe(self, mat, at, axis, profile, n=24, half=None):
        """Turned round `axis` from `at` (Blender): profile [(radius, along)] in units. half: a way out, only the half on that side."""
        axis = Vector(axis).normalized()
        u = (Vector(half) if half else axis.orthogonal()).normalized()
        v = axis.cross(u)
        span = (-math.pi / 2, math.pi / 2) if half else (0, 2 * math.pi)
        m = n + 1 if half else n
        vs, fs = [], []
        for r, h in profile:
            for i in range(m):
                a = span[0] + (span[1] - span[0]) * i / n
                vs.append(Vector(at) + (axis * h + (u * math.cos(a) + v * math.sin(a)) * r) * U)
        for k in range(len(profile) - 1):
            for i in range(n):
                j = i + 1 if half else (i + 1) % n
                fs.append((k * m + i, k * m + j, (k + 1) * m + j, (k + 1) * m + i))
        self.put(mat, vs, fs)

    def done(self, name, angle=40., only=None):
        out = []
        for mat, vs in self.v.items():
            me = bpy.data.meshes.new(f'{name} {mat.name}')
            me.from_pydata(vs, [], self.f[mat])
            me.materials.append(mat)
            bm = bmesh.new()
            bm.from_mesh(me)
            bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=.0004)
            bm.to_mesh(me)
            bm.free()
            me.shade_smooth()
            me.set_sharp_from_angle(angle=math.radians(angle))
            o = bpy.data.objects.new(me.name, me)
            (only or bpy.context.scene.collection).objects.link(o)
            out.append(o)
        self.__init__()
        return out


def inside(p, poly):
    hit = False
    for a, b in zip(poly, poly[-1:] + poly[:-1]):
        if (a.y > p.y) != (b.y > p.y) and p.x < (b.x - a.x) * (p.y - a.y) / (b.y - a.y) + a.x:
            hit = not hit
    return hit


def dice(*k):
    """A steady 0-1 for a place (the game's own tile hash)."""
    h = (int(k[0]) * 73856093 ^ int(k[1]) * 19349663 ^ int(k[2] if len(k) > 2 else 7) * 83492791) & 0xffffffff
    h ^= h >> 13
    h = h * 1274126177 & 0xffffffff
    return ((h ^ h >> 16) & 0xffff) / 65536.


B = Build()  # what's being built: the mockup's stage, or a kit's piece
