"""Shapes the bosses share, on top of warden_kit.py: chiselled stone, torn cloth, hoods, bones, hands, skulls, flames and lightning.
Same frame as the kit: x ahead, y to its right, z up."""
import math, os, sys
import numpy as np
from warden_kit import *

pi = math.pi; tau = 2 * pi
VOID = Mat(0.014, 0.010, 0.022, glow=True)
BONE = Mat(0.74, 0.69, 0.57, 0.30); BONEDK = Mat(0.47, 0.41, 0.33, 0.22)
GOLD = Mat(0.93, 0.68, 0.25, 0.75); GOLDDK = Mat(0.60, 0.39, 0.13, 0.6)
IRON = Mat(0.27, 0.30, 0.38, 0.85); IRONDK = Mat(0.13, 0.145, 0.19, 0.8)


def on(m, bias, **kw): return m.but(bias=bias, ink=False, **kw)
def lit(r, g, b, alpha=1.0, bias=0.0, ink=False): return Mat(r, g, b, glow=True, alpha=alpha, bias=bias, ink=ink)
def ss(a, b, x): x = min(1.0, max(0.0, (x - a) / (b - a))); return x * x * (3 - 2 * x)
def R(n, lo=2): return max(lo, int(round(n * Q.k)))
def fine(k=0.5): return Q.k > k
def rnd(*k):
    x = math.sin(sum(a * b for a, b in zip(k, (12.9898, 78.233, 37.719, 4.581)))) * 43758.5453; return x - math.floor(x)


def orient(q, out):
    """Every face turned so its front looks along `out(middle)`."""
    for i, t in enumerate(q.f):
        p = q.v[list(t)]; n = np.zeros(3)
        for a in range(len(p)): n += np.cross(p[a], p[(a + 1) % len(p)])
        if n @ np.asarray(out(p.mean(0)), float) < 0: q.f[i] = t[::-1]
    return q


def stud(at, out, r=0.95, m=GOLD, bias=2.2, up=(0, 0, 1), h=1.0):
    if abs(np.dot(np.asarray(out, float) / np.linalg.norm(out), up)) > 0.97: up = (1, 0, 0)
    return lathe([(-0.2, r), (0.35 * h, r * 0.94), (0.62 * h, r * 0.5)], on(m, bias), 8, False, True, 5).aim(at, out, up)


def spot(tree, a, z, off=0.0, mid=(0, 0)):
    """Where a body's skin is at the angle `a` round it and the height z, and which way is out."""
    d = Vector((math.cos(a), math.sin(a), 0)); hit, nor, _, _ = tree.ray_cast(Vector((mid[0], mid[1], z)) + d * 90, -d)
    if hit is None: return np.array([mid[0], mid[1], z]) + np.array(d) * 5, np.array(d)
    if nor.dot(d) < 0: nor = -nor
    return np.array(hit) + np.array(nor) * off, np.array(nor)


def touch(tree, a, b):
    """Where the line from a to b meets the skin, and which way is out."""
    a, b = Vector(a), Vector(b); d = (b - a).normalized(); hit, nor, _, _ = tree.ray_cast(a, d)
    if hit is None: return np.array(b), -np.array(d)
    return np.array(hit), np.array(nor if nor.dot(d) < 0 else -nor)


def hoop(at, axis, r, thick, m, n=24, seg=5, flat=1.0, ry=None):
    """A ring round `axis`."""
    x = np.asarray(axis, float); x = x / np.linalg.norm(x); u = np.cross(x, (0, 0, 1) if abs(x[2]) < 0.9 else (1, 0, 0)); u /= np.linalg.norm(u); w = np.cross(x, u); k = sides(n, 6)
    return tube([np.asarray(at, float) + r * math.cos(t) * u + (ry or r) * math.sin(t) * w for t in np.arange(k) * tau / k], thick, m, seg, closed=True, up=x, flat=flat)


def sweep(path, a, b, m, n=16, cap0=True, cap1=True, up=(0, 0, 1), p=2.0, shape=None, steps=None):
    """A body along a path: half as wide as `a` across, `b` along its up, each one or one a point; `shape(u, angle)` a scale."""
    path = np.asarray(path, float)
    if steps:
        s = np.linspace(0, 1, len(path)); path2 = smooth_path(path, steps); u = np.linspace(0, 1, steps)
        a = np.interp(u, s, np.broadcast_to(np.asarray(a, float), len(path))); b = np.interp(u, s, np.broadcast_to(np.asarray(b, float), len(path))); path = path2
    k = len(path); a = np.broadcast_to(np.asarray(a, float), k); b = np.broadcast_to(np.asarray(b, float), k); n = sides(n, 6)
    d = np.gradient(path, axis=0); d /= np.linalg.norm(d, axis=1)[:, None]; t = np.arange(n) * tau / n; rings = []
    c, s = np.cos(t), np.sin(t); c, s = np.sign(c) * np.abs(c) ** (2 / p), np.sign(s) * np.abs(s) ** (2 / p); U = np.asarray(up, float)
    for i in range(k):
        side = np.cross(U, d[i]); side /= max(1e-6, np.linalg.norm(side)); w = np.cross(d[i], side)
        f = np.ones(n) if shape is None else np.array([shape(i / (k - 1), q) for q in t])
        rings.append(path[i] + (a[i] * c * f)[:, None] * side + (b[i] * s * f)[:, None] * w)
    return skin(rings, m, cap0, cap1)


def surf(G, m, thick=0.6, inner=None, closed=False, mid=None, wall=None, walls='b'):
    """A sheet: G[i][j] (i down it, j across), an inner side `thick` in, the edges between (`walls`: t top, b bottom, s sides). `mid`: a
    place (or one a row) inside it, so it knows which side is out."""
    G = np.asarray(G, float); rows, cols, _ = G.shape
    du = np.roll(G, -1, 1) - np.roll(G, 1, 1) if closed else np.gradient(G, axis=1); dv = np.gradient(G, axis=0)
    N = np.cross(du, dv); N /= np.maximum(1e-6, np.linalg.norm(N, axis=2))[:, :, None]
    M = np.asarray(mid if mid is not None else G.reshape(-1, 3).mean(0), float); M = M.reshape(-1, 1, 3) if M.ndim == 2 else M
    if ((G - M) * N).sum() < 0: N = -N
    I = G - N * thick; c1 = cols if closed else cols - 1; at = lambda i, j: i * cols + j % cols
    f = [(at(i, j), at(i, j + 1), at(i + 1, j + 1), at(i + 1, j)) for i in range(rows - 1) for j in range(c1)]
    v = G.reshape(-1, 3); w = N.reshape(-1, 3); t = np.array(f)
    if (np.cross(v[t[:, 2]] - v[t[:, 0]], v[t[:, 3]] - v[t[:, 1]]) * w[t[:, 0]]).sum() < 0: f = [q[::-1] for q in f]
    q = Part(v, f, m)
    if inner is not None:
        q.add(Part(I.reshape(-1, 3), [k[::-1] for k in f], inner)); w = wall or m
        def strip(A, B, away):
            s = Part(np.vstack([A, B]), [(k, k + 1, k + 1 + len(A), k + len(A)) for k in range(len(A) - 1)], w); q.add(orient(s, away))
        ring = lambda X, i: np.vstack([X[i], X[i][:1]]) if closed else X[i]
        if 'b' in walls: d = G[-1].mean(0) - G[-2].mean(0); strip(ring(G, -1), ring(I, -1), lambda c: d)
        if 't' in walls: e = G[0].mean(0) - G[1].mean(0); strip(ring(G, 0), ring(I, 0), lambda c: e)
        if 's' in walls and not closed:
            for j, k in ((0, 1), (-1, -2)): h = (G[:, j] - G[:, k]).mean(0); strip(G[:, j], I[:, j], lambda c, h=h: h)
    q.outer, q.under = G, I
    return q


def hem(G, r, m, row=-1, a=0, b=None, out=0.0, mid=(0, 0)):
    """A cord along a sheet's edge."""
    p = np.array(G[row][a:b], float); d = p[:, :2] - np.array(mid); p[:, :2] += out * d / np.maximum(1e-6, np.linalg.norm(d, axis=1))[:, None]; return tube(p, r, m, 5)


def tatter(j, n, deep=0.3, seed=1.0, teeth=11):
    """How much of a hem is torn away at j of n round it (0 whole .. `deep`): long rags, a deep rip here and there."""
    u = j / n * teeth; k = math.floor(u); f = u - k; a = 1 - abs(2 * f - 1); h = 0.45 + 0.55 * rnd(k, seed); rip = 0.8 * (rnd(k + 0.5, seed) > 0.75) * max(0, 1 - abs(f) * 5 if f < 0.5 else 1 - abs(1 - f) * 5)
    return deep * ((1 - a) * h + rip)


# --- Stone ----------------------------------------------------------------------------------------------------------------

def _stone(bm, m, edge, bev, soft):
    bmesh.ops.dissolve_limit(bm, angle_limit=math.radians(soft), verts=bm.verts, edges=bm.edges)
    if bev > 0 and Q.k > 0.45:
        bmesh.ops.bevel(bm, geom=[e for e in bm.edges if (e.calc_face_angle(0) or 0) >= Q.sharp], offset=bev, offset_type='OFFSET', segments=1, profile=0.5, affect='EDGES', clamp_overlap=True, material=1)
    bm.verts.index_update(); q = Part([v.co[:] for v in bm.verts], [tuple(v.index for v in f.verts) for f in bm.faces], [edge if f.material_index == 1 else m for f in bm.faces]); bm.free()
    c = q.v.mean(0); return orient(q, lambda p: p - c)


def rock(c, r, m, seed=1, n=22, jit=0.3, bev=0.3, edge=None, soft=20, p=2.0, dent=0.14):
    """A chiselled boulder: flat cuts, worn lighter edges; `p` 2 round to 4 squarish."""
    n = R(n, 9); g = np.random.RandomState(seed); i = np.arange(n) + 0.5; ph = np.arccos(1 - 2 * i / n); th = pi * (1 + 5 ** 0.5) * i + seed
    d = np.stack([np.sin(ph) * np.cos(th), np.sin(ph) * np.sin(th), np.cos(ph)], 1) + g.randn(n, 3) * jit * 0.4; d /= (np.abs(d) ** p).sum(1)[:, None] ** (1 / p)
    bm = bmesh.new()
    for v in d * np.broadcast_to(np.asarray(r, float), 3) * (1 - dent * g.rand(n)[:, None]): bm.verts.new(v)
    h = bmesh.ops.convex_hull(bm, input=bm.verts); bmesh.ops.delete(bm, geom=list({v for v in h['geom_interior'] + h['geom_unused'] if isinstance(v, bmesh.types.BMVert)}), context='VERTS')
    return _stone(bm, m, edge or m.mix(Mat(1, 0.95, 0.85), 0.28), bev, soft).move(*c)


def block(c, h, m, seed=1, bev=0.6, chips=4, slant=0.08, edge=None, top=(1, 1)):
    """A cut stone, its corners knocked off here and there; `top` how wide its top is against its foot."""
    g = np.random.RandomState(seed); bm = bmesh.new(); bmesh.ops.create_cube(bm, size=2.0); h = np.asarray(h, float)
    for v in bm.verts:
        k = np.array(top) if v.co.z > 0 else np.ones(2); q = np.array(v.co[:]) * h * (1 + slant * (g.rand(3) - 0.5) * 2); v.co = (q[0] * k[0], q[1] * k[1], q[2])
    for _ in range(chips if Q.k > 0.45 else chips // 2):
        s = np.array([g.choice((-1, 1)) for _ in range(3)], float); nrm = s * (0.5 + g.rand(3)); nrm /= np.linalg.norm(nrm); far = max((np.array(v.co[:]) @ nrm for v in bm.verts))
        bmesh.ops.bisect_plane(bm, geom=bm.verts[:] + bm.edges[:] + bm.faces[:], plane_co=nrm * (far - (0.10 + 0.22 * g.rand()) * h.min() * 1.4), plane_no=nrm, clear_outer=True)
        bmesh.ops.holes_fill(bm, edges=bm.edges)
    return _stone(bm, m, edge or m.mix(Mat(1, 0.95, 0.85), 0.28), bev, 4).move(*c)


def band(z, hx, hy, h, t, m, p=7.0, n=28, lip=0.25, c=(0, 0)):
    """A metal band round a squared (p high) or round (p 2) body: z its middle, h half as tall, t how far it stands off."""
    o = lambda zz, k: oval(c[0], c[1], zz, hx + k, hy + k, sides(n, 12), p)
    return skin([o(z - h, -0.4), o(z - h, t - lip), o(z - h + lip, t), o(z + h - lip, t), o(z + h, t - lip), o(z + h, -0.4)], m, False, False)


def crack(tree, pts, m, w=0.35, bias=1.4, eye=(120, 0, 60), rag=0.6, seed=1, depth=0.12):
    """A crooked line cut along a body through (y, z) places seen from `eye`, or 3D places when they have three numbers."""
    q = np.array([touch(tree, eye, p if len(p) == 3 else (0, p[0], p[1]))[0] for p in pts]); n = max(len(q), R(len(q) * 3)); s = np.linspace(0, 1, len(q)); u = np.linspace(0, 1, n)
    line = np.stack([np.interp(u, s, q[:, k]) for k in range(3)], 1); g = np.random.RandomState(seed); line[1:-1] += g.randn(n - 2, 3) * rag * 0.4
    nrm = []
    for i, p in enumerate(line): line[i], k = touch(tree, eye, p + (p - np.array(eye)) * 0.02); nrm.append(k)
    return tube(line + np.array(nrm) * depth, w * np.interp(u, [0, 0.15, 0.85, 1], [0.35, 1, 1, 0.3]), on(m, bias), 4, up=np.mean(nrm, 0), flat=0.4)


# --- Bones ----------------------------------------------------------------------------------------------------------------

def bone(a, b, r, m=BONE, n=8, knob=1.55, up=(0, 0, 1)):
    a, b = np.asarray(a, float), np.asarray(b, float); l = np.linalg.norm(b - a); k = min(0.3, 1.6 * r / l)
    if abs(np.dot((b - a) / l, up)) > 0.97: up = (1, 0, 0)
    return lathe([(-0.4 * r, r * 0.6), (0.2 * r, r * knob), (k * l * 0.7, r * knob * 0.85), (k * l + r, r), (l * 0.5, r * 0.86), (l - k * l - r, r), (l - k * l * 0.7, r * knob * 0.85), (l - 0.2 * r, r * knob), (l + 0.4 * r, r * 0.6)] if fine()
                 else [(0, r * knob * 0.8), (l * 0.5, r * 0.9), (l, r * knob * 0.8)], m, n).aim(a, b - a, up)


def claw(path, r, m, tip=None, n=7, steps=7):
    """A horn, a claw, a tooth: from thick to a point along a smooth path."""
    k = R(steps, 4); u = np.linspace(0, 1, k); P = np.asarray(path, float); d = np.abs(P[-1] - P[0]); up = np.eye(3)[int(np.argmin(d))]; q = tube(smooth_path(path, k), r * np.maximum(0.05, (1 - u) ** 0.8), m, n, up=up)
    if tip is not None: q.paint(lambda c, w: w)
    return q


def bonehand(m=BONE, grip=0.0, s=1.0, nail=None):
    """A skeleton's hand from the wrist, x along the forearm, palm down; `grip` 0 open to 1 closed round a rod along y."""
    q = Part(); nail = nail or m; q.add(ball((0.2, 0, 0), (1.5, 1.9, 1.2), m, 9, 6))
    for i, y in enumerate((-2.1, -0.75, 0.7, 2.0)):
        k = np.array([3.4, y * 1.05, 0.9]); q.add(bone((0.6, y * 0.6, 0.2), k, 0.55, m, 6)); a = 0.15 + 1.05 * grip; L = (2.6, 3.0, 2.9, 2.3)[i]; at = k; sp = (y * 0.12) * (1 - grip)
        for j in range(3):
            d = np.array([math.cos(a), sp * (1 - 0.3 * j), -math.sin(a)]); e = at + d * L * (1, 0.85, 0.9)[j]
            if j < 2: q.add(bone(at, e, 0.48 - 0.05 * j, m, 6))
            else: q.add(claw([at, (at + e) / 2 + np.array([0.15, 0, 0.12]), e + d * 0.6 - np.array([0, 0, 0.3])], 0.55, nail, n=6, steps=5))
            at = e; a += 0.25 + 0.95 * grip
    t0 = np.array([0.6, -1.6, -0.4]); t1 = t0 + np.array([1.9, -1.5 + 0.5 * grip, -1.2 - 0.6 * grip]); q.add(bone(t0, t1, 0.55, m, 6), claw([t1, t1 + (1.3, -0.2 + 0.5 * grip, -0.8), t1 + (2.3, 0.3 + 1.0 * grip, -1.8)], 0.55, nail, n=6, steps=5))
    return q.scale(s)


def skull(m=BONE, dark=None, eye=None, jaw=0.0, s=1.0, ratio=0.10, teeth=True, apart=False):
    """Looking along x, its middle at the eyes' height; `jaw` how far it hangs open; `apart`: the skull and its jaw, two parts (hinged at (-1, 0, -2.4))."""
    f = lambda n: n / Q.k
    lump = ball((-0.8, 0, 1.6), (6.0, 5.2, 5.2), m, f(18), f(11)); parts = [ball((2.9, 0, 1.2), (2.9, 4.3, 3.4), m, f(14), f(9)), loft([(-4.2, 3.6, 1.9, 2.4, 2.4), (-2.6, 3.4, 2.4, 2.9, 2.4), (-0.4, 2.8, 2.6, 3.4, 2.2), (1.2, 2.2, 2.6, 3.4)], m, f(16))]
    for q in (-1, 1): parts += [ball((3.3, q * 3.5, -1.1), (1.6, 1.4, 0.95), m, f(12), f(8)), tube([(3.4, q * 3.7, -1.0), (0.4, q * 4.7, -0.6), (-1.6, q * 4.5, -0.2)], 0.6, m, f(8)), tube([(5.0, q * 0.4, 2.3), (4.7, q * 2.3, 2.9), (3.0, q * 4.1, 2.0)], [0.75, 0.9, 0.7], m, f(9))]
    lump.add(*parts); cut = Part()
    for q in (-1, 1): cut.add(ball((5.3, q * 2.05, 0.75), (2.2, 1.45, 1.35), m, 12 / Q.k, 8 / Q.k).turn('x', 0))
    lump.mod(('REMESH', dict(mode='VOXEL', voxel_size=0.36)), ('SMOOTH', dict(factor=0.5, iterations=2)))
    lump.mod(('BOOLEAN', dict(object=cut, operation='DIFFERENCE', solver='EXACT')), ('BOOLEAN', dict(object=claw([(5.6, 0, -2.3), (5.4, 0, -1.2), (5.0, 0, 0.0)], 0.95, m, n=6), operation='DIFFERENCE', solver='EXACT')), ('DECIMATE', dict(ratio=ratio * Q.k ** 1.5)))
    d = dark or VOID; lump.paint(lambda c, w: d if ((c[0] - 5.3) / 2.25) ** 2 + ((abs(c[1]) - 2.05) / 1.42) ** 2 + ((c[2] - 0.75) / 1.32) ** 2 < 1.0 and c[0] < 5.4 or c[0] > 3.6 and abs(c[1]) < 0.85 and -2.3 < c[2] < -0.3 and c[0] < 5.35 - 0.0 * c[2] and abs(c[1]) < 0.5 else w)
    q = Part().add(lump)
    if eye is not None:
        for y in (-1, 1): q.add(ball((4.3, y * 2.05, 0.75), (0.7, 0.75, 0.7), on(eye, 1.6), 8, 5), ball((4.2, y * 2.05, 0.75), (1.0, 1.35, 1.25), on(eye.but(alpha=0.35), 1.8), 8, 5))
    low = Part(); n = R(11, 7); arc = smooth_path([(-1.2, -4.2, -2.4), (0.6, -3.9, -5.4), (4.4, -2.4, -6.4), (5.6, 0, -6.6), (4.4, 2.4, -6.4), (0.6, 3.9, -5.4), (-1.2, 4.2, -2.4)], n)
    low.add(tube(arc, np.interp(np.linspace(0, 1, n), [0, 0.2, 0.5, 0.8, 1], [0.7, 0.95, 1.15, 0.95, 0.7]), m, 7))
    if teeth and fine():
        for i in range(7):
            y = (i - 3) * 0.74; x = 5.75 - 0.10 * y * y
            q.add(box((x, y, -4.2), (0.34, 0.31, 0.75), on(m.mix(Mat(1, 0.98, 0.9), 0.3), 0.7), 0.12)); low.add(box((x - 0.15, y, -5.55), (0.32, 0.30, 0.55), on(m.mix(Mat(1, 0.98, 0.9), 0.15), 0.7), 0.1))
    low.turn('y', 0.0).warp(lambda x, y, z: (x + (z + 2.4) * 0.35 * jaw, y, z - max(0, x + 1) * 0.35 * jaw))
    return (q.scale(s), low.scale(s)) if apart else q.add(low).scale(s)


# --- Cloth ----------------------------------------------------------------------------------------------------------------

def cloak(prof, tear, seed, teeth, fold, rows, n, whole=(0.12, 0.5), at=0.35):
    """A cloak's sheet: prof [(down 0..1, z, half depth, half width, how far ahead)]; torn except in front."""
    a = np.arange(n) * tau / n; k = [p[0] for p in prof]; g = []
    for i in range(rows):
        u = i / (rows - 1); zz, rx, ry, cx = (np.interp(u, k, [p[j] for p in prof]) for j in (1, 2, 3, 4)); row = []
        for j in range(n):
            b = abs(math.atan2(math.sin(a[j]), math.cos(a[j]))); h = tear * tatter(j, n, 1.0 if fine() else 0.7, seed, teeth) * ss(whole[0], whole[1], b); f = 1 + fold * math.sin(a[j] * teeth + 1.3 * seed + 1.5 * u) * ss(0.1, 1, u) + 0.4 * fold * math.sin(a[j] * 5 + 2.4 * u)
            row.append((cx + rx * f * math.cos(a[j]), ry * f * math.sin(a[j]), prof[0][1] + (zz - prof[0][1]) * (1 - h * ss(at, 1, u))))
        g.append(row)
    return np.array(g)


def middle(g): return np.stack([g[:, :, 0].mean(1), g[:, :, 1].mean(1), g[:, :, 2].mean(1)], 1)


def hood(m, void=VOID, trim=None, s=1.0, tip=((-6.8, 0, 7.8), (-11.6, 0, 8.2), (-14.4, 0, 6.0)), wide=1.0, brow=1.0, trim_r=0.62, folds=0.05):
    """A cowl looking along x, the face's middle at 0: an almond opening with a trimmed edge, the peak folded over behind."""
    n = R(30, 14); rows = []; path = [(7.2, 0, -0.2), (5.2, 0, 0.4), (2.0, 0, 0.9), (-2.0, 0, 1.4), (-5.6, 0, 3.4)] + [tuple(t) for t in tip]
    W = [5.6, 6.8, 7.7, 7.6, 6.2, 4.3, 2.3, 0.35]; H = [6.9, 7.9, 8.6, 8.4, 6.6, 4.2, 2.2, 0.35]; st = R(15, 8); k = np.linspace(0, 1, len(path)); u = np.linspace(0, 1, st)
    P = smooth_path(path, st); W = np.interp(u, k, W) * wide; H = np.interp(u, k, H); d = np.gradient(P, axis=0); d /= np.linalg.norm(d, axis=1)[:, None]
    for i in range(st):
        side = np.array([0, 1.0, 0]); up = np.cross(d[i], side); up = up if up[2] > 0 or i > st * 0.7 else -up; row = []
        for j in range(n):
            a = tau * j / n; c, q = math.cos(a), math.sin(a); point = 1 + 0.13 * max(0, q) ** 6 - 0.10 * max(0, -q) ** 3; f = 1 + folds * math.sin(a * 5 + 9 * u[i]) * ss(0.05, 0.3, u[i])
            lean = (1.5 * brow * max(0, q) ** 2 - 1.7 * max(0, -q) ** 1.5) * (1 - ss(0, 0.25, u[i]))  # (its brow juts out, its foot falls back)
            row.append(P[i] + side * W[i] * c * f + up * H[i] * q * f * point + np.array([lean, 0, 0]))
        rows.append(row)
    front = surf(rows[:max(3, st // 3)], m, 0.7, void.but(bias=-2.0), True, P[:max(3, st // 3)], wall=trim or m, walls='t'); lining = len(rows[0]) * (max(3, st // 3) - 1)
    q = surf(rows, m, closed=True, mid=P); front.f, front.m = front.f[lining:], front.m[lining:]; q.under = front.under; q.add(front)
    if trim is not None: G = np.array(rows[0]); q.add(tube(G + np.array([0.1, 0, 0]), trim_r, on(trim, 1.0), 6, closed=True, up=(1, 0, 0)))
    v = q.under[min(2, st - 1)]; q.add(orient(Part(np.vstack([v, v.mean(0)[None]]), [(j, (j + 1) % n, n) for j in range(n)], void.but(bias=-3.0)), lambda c: (1, 0, 0)))
    return q.scale(s)


SHORT = ((-6.4, 0, 6.2), (-8.6, 0, 5.2), (-9.4, 0, 3.0))  # a cowl's peak cut short


def eyes(m, y=2.3, z=0.6, x=5.6, w=1.7, h=0.75, tilt=0.4, s=1.0, halo=0.3):
    """Two slanted burning eyes."""
    q = Part()
    for k in (-1, 1):
        o = [(-w, 0.15 * h), (-w * 0.3, -h * 0.8), (w * 0.7, -h * 0.55), (w, 0.5 * h), (w * 0.2, h * 0.75), (-w * 0.5, h * 0.6)]; o = [(a * math.cos(tilt) - b * math.sin(tilt), a * math.sin(tilt) + b * math.cos(tilt)) for a, b in o]
        o = [(k * a, b) for a, b in o]; o = o if k > 0 else o[::-1]
        q.add(plate(o, 0.3, on(m, 2.4)).move(x, k * y, z), plate([(a * 0.5, b * 0.45) for a, b in o], 0.3, lit(1, 1, 1, bias=2.8)).move(x + 0.25, k * y, z))
        if halo: q.add(ball((x + 0.2, k * y, z), (0.8, w * 1.5, h * 2.4), on(m.but(alpha=halo), 2.2), 9, 6))
    return q.scale(s)


def sleeve(a, b, bend, r0, r1, m, inner=None, trim=None, n=12, droop=2.6, steps=9, elbow=0.5):
    """An arm in a wide sleeve from the shoulder to the wrist, its mouth open and hanging."""
    a, b, bend = (np.asarray(t, float) for t in (a, b, bend)); mid = a + (b - a) * elbow + bend; st = R(steps, 5); P = smooth_path([a, mid, b], st); u = np.linspace(0, 1, st)
    r = np.interp(u, [0, 0.12, 0.5, 0.8, 1], [r0 * 0.8, r0, (r0 + r1) * 0.46, r1 * 0.85, r1]); n = sides(n, 7); d = np.gradient(P, axis=0); d /= np.linalg.norm(d, axis=1)[:, None]; rows = []
    for i in range(st):
        s = np.cross((0, 0, 1), d[i]); s /= max(1e-6, np.linalg.norm(s)); w = np.cross(d[i], s); row = []
        for j in range(n):
            t = tau * j / n; f = 1 + 0.07 * math.sin(3 * t + 11 * u[i]) * (1 if fine() else 0); low = max(0, -math.sin(t)) * droop * ss(0.55, 1, u[i]); row.append(P[i] + r[i] * f * (math.cos(t) * s + math.sin(t) * w) - np.array([0, 0, low]))
        rows.append(row)
    q = surf(rows, m, 0.55, inner or VOID, True, P, wall=trim or m, walls='b')
    if trim is not None: q.add(tube(np.array(rows[-1]), 0.42, on(trim, 0.8), 5, closed=True, up=d[-1]))
    return q


def straight_sleeve(r0, r1, m, inner=None, trim=None, n=12, droop=2.6, steps=11, long=24.0):
    """The same for a pose to bend (BmSleeve): straight along x, its mouth drooping to +z, the elbow's outer side. Its weight: `past_elbow`."""
    st = R(steps, 6); u = np.linspace(0, 1, st); n = sides(n, 7); r = np.interp(u, [0, 0.12, 0.5, 0.8, 1], [r0 * 0.8, r0, (r0 + r1) * 0.46, r1 * 0.85, r1]); rows = []; P = np.stack([u * long, 0 * u, 0 * u], 1)
    for i in range(st): rows.append([(P[i][0] - 0.5 * max(0, math.sin(tau * j / n)) * ss(0.7, 1, u[i]), r[i] * (1 + 0.07 * math.sin(3 * tau * j / n + 11 * u[i]) * fine()) * math.cos(tau * j / n), r[i] * math.sin(tau * j / n) + max(0, math.sin(tau * j / n)) * droop * ss(0.55, 1, u[i])) for j in range(n)])
    q = surf(rows, m, 0.55, inner or VOID, True, P, wall=trim or m, walls='b')
    if trim is not None: q.add(tube(np.array(rows[-1]), 0.42, on(trim, 0.8), 5, closed=True, up=(1, 0, 0)))
    return q


def past_elbow(long=24.0): return lambda x, y, z: ss(long * 0.5 - 3.5, long * 0.5 + 3.5, x)


# --- Light ----------------------------------------------------------------------------------------------------------------

def bolt(a, b, w, m, seed=1, n=7, rag=0.16, forks=1, core=True):
    """Lightning from a to b: a crooked bright line, a fork or two."""
    a, b = np.asarray(a, float), np.asarray(b, float); g = np.random.RandomState(seed); n = R(n, 4); L = np.linalg.norm(b - a); p = a + (b - a) * np.linspace(0, 1, n)[:, None]; p[1:-1] += (g.rand(n - 2, 3) - 0.5) * 2 * rag * L
    up = (0, 0, 1) if abs((b - a)[2]) / L < 0.9 else (1, 0, 0); q = tube(p, w * np.interp(np.linspace(0, 1, n), [0, 0.5, 1], [1, 0.9, 0.35]), on(m, 2.0), 4, up=up)
    if core: q.add(tube(p, w * 2.6, on(m.but(alpha=0.22), 1.6), 5, up=up))
    for i in range(forks if fine() else 0):
        k = 1 + g.randint(n - 2); d = (b - a) / L + (g.rand(3) - 0.5) * 1.8; q.add(bolt(p[k], p[k] + d * L * 0.3, w * 0.6, m, seed + 7 + i, 4, rag, 0, core))
    return q


def flame(at, h, r, m, core=None, lean=(0, 0), n=9, seed=1, tongues=3):
    """A soul flame: a drop of light with tongues curling off it."""
    q = Part(); at = np.asarray(at, float); g = np.random.RandomState(seed)
    def drop(o, hh, rr, mm, l): u = np.linspace(0, 1, R(8, 5)); q.add(tube([o + np.array([l[0] * v ** 2 + 0.12 * rr * math.sin(6 * v + seed), l[1] * v ** 2 + 0.2 * rr * math.sin(5 * v), hh * v]) for v in u], [max(0.04, rr * math.sin(pi * min(1, 0.12 + 0.88 * v ** 0.75)) ** 0.9) for v in u], mm, n, up=(1, 0, 0)))
    drop(at, h, r, m, lean)
    for i in range(tongues if fine() else 0): a = tau * (i + g.rand()) / tongues; drop(at + np.array([math.cos(a), math.sin(a), 0.1 * h]) * r * 0.55, h * (0.45 + 0.25 * g.rand()), r * 0.45, m, (lean[0] + math.cos(a) * r * 0.7, lean[1] + math.sin(a) * r * 0.7))
    if core is not None: drop(at + np.array([0.1, 0, h * 0.05]), h * 0.55, r * 0.55, on(core, 2.0), (lean[0] * 0.4, lean[1] * 0.4))
    return q


def glow(c, r, m, alpha=0.2, n=12): return ball(c, r, on(m.but(alpha=alpha, glow=True), 0.0), n, 8)


def halo(x, r, m, alpha, n=30):
    """A flat ring of light round 0, seen along x (for what is modelled as you see it)."""
    return lathe([(x, r), (x, r * 0.5), (x, 0.01)], on(m.but(alpha=alpha, glow=True), 0.0), n, False, False)


def build(out, parts, near=None, **kw):
    """`parts()` gives the groups at Q.k: {name: Part, or (Part, what else shades it as it stands or None, its weight at x, y, z)}; written as they stand."""
    m = Model()
    for li, k in enumerate(Model.LODS):
        Q.k = k
        for name, p in parts().items(): m.put(li, name, *((p[0], p[2] if len(p) > 2 else None, p[1]) if isinstance(p, tuple) else (p,)))
    names = list(m.groups); m.save(out, near=near or (lambda n: [o for o in names if o != n and 'glow' not in o and 'glow' not in n]), **kw)
    return m
