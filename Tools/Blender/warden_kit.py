"""The modelling and export kit for the game's Blender models (Docs/BlenderModels.md). A model script (warden.py) builds parts with
these, and `Model.save` writes them as one small file the game draws (Assets/Scripts/Game/Views/Models/BlenderModel.cs).

A model is in the figure frame of Sculpt.cs, as Blender shows it: x along its facing, z up, y to the side its `mSide` is (its left);
a person stands about 50 tall.

A part belongs to a group (a thing the game places by itself: the body, a forearm, the baton) and holds faces with materials.
Material: colour, gloss (0 cloth .. 1 metal), `bias` (drawn after what it lies on: the game sorts faces, it has no depth buffer),
`glow` (its own flat light), `alpha` (see-through), `ink` (False: too small to matter to the lit edge round the figure's outline),
`tone(places, rgb)` (its colour at each corner, for what shades from one into another), `soft` (the crease angle between its own faces)."""
import math, os, struct, sys
import numpy as np
import bpy, bmesh
from mathutils import Vector
from mathutils.bvhtree import BVHTree
import blend_file


class Mat:
    def __init__(self, r, g, b, gloss=0.12, bias=0.0, glow=False, ink=True, alpha=1.0, stain=False, tone=None, soft=None):
        self.rgb = (r, g, b); self.gloss = gloss; self.bias = bias; self.glow = glow; self.alpha = alpha; self.ink = ink; self.stain = stain  # ink: takes part in the outline; stain: lies flat on something, darkening nothing under it
        self.tone = tone; self.soft = soft
        self.ramp = None  # its colour at x, y, z of its group instead, corner by corner: a smooth fade over a body

    def mix(self, other, k, **kw):
        q = Mat(*[a + (b - a) * k for a, b in zip(self.rgb, other.rgb)], gloss=self.gloss, bias=self.bias, glow=self.glow, ink=self.ink, alpha=self.alpha, stain=self.stain, tone=self.tone, soft=self.soft); q.ramp = self.ramp
        for n, v in kw.items(): setattr(q, n, v)
        return q

    def light(self):
        """Its last byte: 0 lit, 1 its own light; see-through ones 2 to 127 (lit) or 128 up (own light), by how solid they are."""
        if self.alpha >= 0.995: return 1 if self.glow else 0
        return 2 + int(round(self.alpha * 125)) + (126 if self.glow else 0)

    def but(self, **kw): return self.mix(self, 0.0, **kw)


class Part:
    """Vertices, faces (any number of corners) and a material a face. `t`, a corner's own, when a shape is toned or rigged: what its material's
    red, green and blue are multiplied by, and its weight."""
    def __init__(self, v=None, f=None, m=None):
        self.v = np.zeros((0, 3)) if v is None else np.asarray(v, float).reshape(-1, 3)
        self.f = [] if f is None else [tuple(q) for q in f]
        self.m = list(m) if isinstance(m, (list, tuple)) else [m] * len(self.f)
        self.t = None

    def own(self):
        if self.t is None: self.t = np.tile([1.0, 1.0, 1.0, 0.0], (len(self.v), 1))
        return self.t
    def tone(self, fn):
        """Shaded a corner: `fn(x, y, z)` what its colour is multiplied by, one number or three."""
        t = self.own(); t[:, :3] *= np.array([np.broadcast_to(fn(*p), 3) for p in self.v]).reshape(-1, 3); return self
    def rig(self, w):
        """How far each corner follows its group's bend or warp: a number, one a corner, or `w(x, y, z)`."""
        self.own()[:, 3] = [w(*p) for p in self.v] if callable(w) else w; return self

    def add(self, *others):
        for o in others:
            n = len(self.v)
            if self.t is not None or o.t is not None: self.t = np.vstack([self.own(), o.own()])
            self.v = np.vstack([self.v, o.v]); self.f += [tuple(i + n for i in q) for q in o.f]; self.m += o.m
        return self

    def move(self, x=0, y=0, z=0): self.v = self.v + np.array([x, y, z], float); return self
    def scale(self, x, y=None, z=None):
        s = np.array([x, x if y is None else y, x if z is None else z], float)
        self.v = self.v * s
        if s.prod() < 0: self.f = [q[::-1] for q in self.f]
        return self
    def turn(self, axis, a):
        c, s = math.cos(a), math.sin(a); i, j = {'x': (1, 2), 'y': (2, 0), 'z': (0, 1)}[axis]
        v = self.v.copy(); v[:, i] = c * self.v[:, i] - s * self.v[:, j]; v[:, j] = s * self.v[:, i] + c * self.v[:, j]
        self.v = v; return self
    def aim(self, a, x, z=(0, 0, 1)):
        """From its own frame (x along it, z its up) to one at `a` with x along `x`."""
        x = np.array(x, float); x /= np.linalg.norm(x); z = np.array(z, float); y = np.cross(z, x); y /= np.linalg.norm(y); z = np.cross(x, y)
        self.v = np.array(a, float) + self.v @ np.array([x, y, z]); return self
    def into(self, a, x, z=(0, 0, 1)):
        """The other way: from where it stands into the frame at `a` with x along `x` (a limb's own, for a pose to place)."""
        x = np.array(x, float); x /= np.linalg.norm(x); z = np.array(z, float); y = np.cross(z, x); y /= np.linalg.norm(y); z = np.cross(x, y)
        self.v = (self.v - np.array(a, float)) @ np.array([x, y, z]).T; return self
    def warp(self, fn): self.v = np.array([fn(*p) for p in self.v], float).reshape(-1, 3); return self
    def copy(self): q = Part(self.v.copy(), list(self.f), list(self.m)); q.t = None if self.t is None else self.t.copy(); return q
    def mirror(self): return self.copy().scale(1, -1, 1)
    def paint(self, fn):
        """`fn(middle, material)`: each face's new material."""
        self.m = [fn(self.v[list(q)].mean(0), m) for q, m in zip(self.f, self.m)]; return self

    # --- Blender's own tools ---
    def to_mesh(self, name='p'):
        me = bpy.data.meshes.new(name); me.from_pydata([tuple(p) for p in self.v], [], self.f)
        self._mats = []
        for m in self.m:
            if m not in self._mats: self._mats.append(m)
        for k in range(len(self._mats)): me.materials.append(bpy.data.materials.new('m%d' % k))
        me.polygons.foreach_set('material_index', [self._mats.index(m) for m in self.m]); me.update()
        if self.t is not None: me.attributes.new('tone', 'FLOAT_COLOR', 'POINT').data.foreach_set('color', self.t.astype(np.float32).ravel())
        return me
    @staticmethod
    def toned(me):
        a = me.attributes.get('tone')
        return None if a is None else np.array([c.color[:] for c in a.data], float).reshape(-1, 4)
    def mod(self, *mods):
        """Blender modifiers in order, each (type, settings): SUBSURF, BEVEL, SOLIDIFY, REMESH, DECIMATE, BOOLEAN, SMOOTH ..."""
        me = self.to_mesh(); ob = bpy.data.objects.new('p', me); bpy.context.scene.collection.objects.link(ob); extra = []
        for kind, kw in mods:
            md = ob.modifiers.new(kind, kind)
            for n, v in kw.items():
                if isinstance(v, Part):
                    o2 = bpy.data.objects.new('q', v.to_mesh()); bpy.context.scene.collection.objects.link(o2); o2.hide_render = True; extra.append(o2); v = o2
                setattr(md, n, v)
        dg = bpy.context.evaluated_depsgraph_get(); dg.update(); ev = ob.evaluated_get(dg); m2 = ev.to_mesh()
        mats = self._mats
        self.v = np.array([v.co[:] for v in m2.vertices]).reshape(-1, 3); self.f = [tuple(p.vertices) for p in m2.polygons]
        self.m = [mats[min(p.material_index, len(mats) - 1)] for p in m2.polygons]; self.t = self.toned(m2)
        ev.to_mesh_clear()
        for o in [ob] + extra: bpy.data.objects.remove(o)
        return self
    def sub(self, n=1): return self.mod(('SUBSURF', dict(levels=n, render_levels=n))) if n > 0 else self
    def bevel(self, w, seg=1, angle=35): return self.mod(('BEVEL', dict(width=w, segments=seg, limit_method='ANGLE', angle_limit=math.radians(angle))))
    def solid(self, t, offset=-1.0): return self.mod(('SOLIDIFY', dict(thickness=t, offset=offset)))
    def drop(self, fn):
        """Without the faces whose middle `fn` picks (hidden inside another part: they would only be sorted wrong)."""
        keep = [(q, m) for q, m in zip(self.f, self.m) if not fn(self.v[list(q)].mean(0))]
        self.f, self.m = [q for q, _ in keep], [m for _, m in keep]; return self
    def tree(self): return BVHTree.FromPolygons([Vector(p) for p in self.v], self.f)


# --- Shapes ---------------------------------------------------------------------------------------------------------------

class Q:
    """How fine the shapes are now: 1 close up, less for the smaller copies. `sharp`: a stone's edges turned less than this (rad) aren't worn (shapes.rock, block)."""
    k = 1.0; sharp = 0.0
def sides(n, least=5): return max(least, int(round(n * Q.k)))


def skin(rings, m, cap0=True, cap1=True, closed=True):
    """Rings of the same number of corners, bottom to top, skinned (outside out when a ring runs anticlockwise seen from its end)."""
    n = len(rings[0]); v = np.vstack(rings); f = []
    for k in range(len(rings) - 1):
        for j in range(n if closed else n - 1):
            a, b = k * n + j, k * n + (j + 1) % n
            f.append((a, b, b + n, a + n))
    if cap0: f.append(tuple(range(n))[::-1])
    if cap1: f.append(tuple((len(rings) - 1) * n + j for j in range(n)))
    return Part(v, f, m)


def oval(cx, cy, z, rx, ry, n, p=2.0, start=0.0):
    """A ring round z: an ellipse (p 2) to a rounded box (p 4)."""
    t = start + np.arange(n) * 2 * math.pi / n; c, s = np.cos(t), np.sin(t)
    return np.stack([cx + rx * np.sign(c) * np.abs(c) ** (2 / p), cy + ry * np.sign(s) * np.abs(s) ** (2 / p), np.full(n, float(z))], 1)


def loft(prof, m, n=24, cap0=True, cap1=True, p=2.0):
    """A body of ovals: (z, x of its middle, half depth, half width[, squareness])."""
    n = sides(n); return skin([oval(q[1], 0, q[0], q[2], q[3], n, q[4] if len(q) > 4 else p) for q in prof], m, cap0, cap1)


def lathe(prof, m, n=16, cap0=True, cap1=True, least=6):
    """Turned on x: (along, radius)."""
    n = sides(n, least); t = np.arange(n) * 2 * math.pi / n
    return skin([np.stack([np.full(n, float(a)), r * np.cos(t), r * np.sin(t)], 1) for a, r in prof], m, cap0, cap1)


def smooth_path(pts, n):
    """n points evenly along a smooth curve through `pts` (Catmull-Rom)."""
    p = np.asarray(pts, float)
    if len(p) == 2: return p[0] + (p[1] - p[0]) * np.linspace(0, 1, n)[:, None]
    q = np.vstack([2 * p[0] - p[1], p, 2 * p[-1] - p[-2]]); out = []
    for i in range(len(p) - 1):
        a, b, c, d = q[i:i + 4]
        for u in np.linspace(0, 1, 16, endpoint=False):
            out.append(0.5 * (2 * b + (c - a) * u + (2 * a - 5 * b + 4 * c - d) * u ** 2 + (3 * b - a - 3 * c + d) * u ** 3))
    out.append(p[-1]); out = np.array(out)
    s = np.r_[0, np.cumsum(np.linalg.norm(np.diff(out, axis=0), axis=1))]
    return np.stack([np.interp(np.linspace(0, s[-1], n), s, out[:, k]) for k in range(3)], 1)


def tube(path, r, m, n=8, cap0=True, cap1=True, up=(0, 0, 1), flat=1.0, closed=False, least=4):
    """A tube along a path; `r` a radius or one a point; `flat` squashes it along its up."""
    p = np.asarray(path, float); r = np.broadcast_to(np.asarray(r, float), (len(p),)); n = sides(n, least)
    if closed: d = np.roll(p, -1, 0) - np.roll(p, 1, 0)
    else: d = np.gradient(p, axis=0)
    d /= np.linalg.norm(d, axis=1)[:, None]
    t = np.arange(n) * 2 * math.pi / n; rings = []; u = np.array(up, float)
    for i in range(len(p)):
        s = np.cross(u, d[i]); s /= max(1e-6, np.linalg.norm(s)); w = np.cross(d[i], s)
        rings.append(p[i] + r[i] * (np.cos(t)[:, None] * s + flat * np.sin(t)[:, None] * w))
    if not closed: return skin(rings, m, cap0, cap1)
    q = skin(rings, m, False, False); a = (len(rings) - 1) * n
    q.f += [(a + j, a + (j + 1) % n, (j + 1) % n, j) for j in range(n)]; q.m += [m] * n
    return q


def ball(c, r, m, n=12, k=7):
    r = np.broadcast_to(np.asarray(r, float), (3,)); n = sides(n, 6); k = max(3, int(round(k * Q.k)))
    q = skin([oval(0, 0, -math.cos(math.pi * i / k), math.sin(math.pi * i / k), math.sin(math.pi * i / k), n) for i in range(1, k)], m, False, False)
    a = len(q.v); q.v = np.vstack([q.v, [[0, 0, -1], [0, 0, 1]]])
    q.f += [((j + 1) % n, j, a) for j in range(n)] + [(a - n + j, a - n + (j + 1) % n, a + 1) for j in range(n)]; q.m += [m] * (2 * n)
    q.v = q.v * r + np.array(c, float)
    return q


def box(c, h, m, bev=0.0, seg=1):
    x, y, z = h; v = [(i * x, j * y, k * z) for k in (-1, 1) for j in (-1, 1) for i in (-1, 1)]
    q = Part(v, [(0, 2, 3, 1), (4, 5, 7, 6), (0, 1, 5, 4), (2, 6, 7, 3), (0, 4, 6, 2), (1, 3, 7, 5)], m)
    if bev > 0 and Q.k > 0.45: q.bevel(bev, seg)
    return q.move(*c)


def plate(outline, t, m, bev=0.0, seg=1):
    """A flat shape cut from a sheet: its outline (y, z) anticlockwise seen from ahead (+x), `t` thick, front at x = 0."""
    o = np.asarray(outline, float); n = len(o); z = np.zeros(n)
    q = Part(np.vstack([np.c_[z, o], np.c_[z - t, o]]), [tuple(range(n)), tuple(range(2 * n - 1, n - 1, -1))] + [(i + n, (i + 1) % n + n, (i + 1) % n, i) for i in range(n)], m)
    return q.bevel(bev, seg) if bev > 0 and Q.k > 0.45 else q


def cloth(tree, grid, off, thick, m, wall=None, mid=None):
    """A piece laid on a body: grid[i][j] = (angle round z from ahead, z); `off` out from it, its edges turned in by `thick`."""
    rows, cols = len(grid), len(grid[0]); P = np.zeros((rows, cols, 3)); N = np.zeros_like(P)
    for i in range(rows):
        for j in range(cols):
            a, z = grid[i][j]; d = Vector((math.cos(a), math.sin(a), 0)); cx = 0.0 if mid is None else mid(z)
            hit, nor, _, _ = tree.ray_cast(Vector((cx, 0, z)) + d * 60, -d)
            if hit is None: hit, nor = Vector((cx, 0, z)) + d * 5, d
            if nor.dot(d) < 0: nor = -nor
            P[i, j], N[i, j] = hit, nor
    N2 = N.copy()  # (soften the way out across the piece)
    for _ in range(2):
        N2[1:-1] = (N2[:-2] + N2[1:-1] * 2 + N2[2:]) / 4
        N2[:, 1:-1] = (N2[:, :-2] + N2[:, 1:-1] * 2 + N2[:, 2:]) / 4
    N2 /= np.linalg.norm(N2, axis=2)[:, :, None]
    o = off if callable(off) else (lambda i, j: off)
    F = np.array([[P[i, j] + N2[i, j] * o(i / max(1, rows - 1), j / max(1, cols - 1)) for j in range(cols)] for i in range(rows)])
    B = np.array([[F[i, j] - N2[i, j] * thick for j in range(cols)] for i in range(rows)])
    f = [(i * cols + j, i * cols + j + 1, (i + 1) * cols + j + 1, (i + 1) * cols + j) for i in range(rows - 1) for j in range(cols - 1)]
    q = Part(F.reshape(-1, 3), f, m)
    n0 = np.cross(q.v[f[0][1]] - q.v[f[0][0]], q.v[f[0][2]] - q.v[f[0][0]])
    if n0 @ N2[0, 0] < 0: q.f = [t[::-1] for t in q.f]
    ring = [(0, j) for j in range(cols)] + [(i, cols - 1) for i in range(1, rows)] + [(rows - 1, j) for j in range(cols - 2, -1, -1)] + [(i, 0) for i in range(rows - 2, 0, -1)]
    a = len(q.v); q.v = np.vstack([q.v, [B[i, j] for i, j in ring]]); k = len(ring); top = [i * cols + j for i, j in ring]; c = q.v[:a].mean(0)
    for s in range(k):
        e = (s + 1) % k; t = (top[s], top[e], a + e, a + s)
        n1 = np.cross(q.v[t[1]] - q.v[t[0]], q.v[t[2]] - q.v[t[0]])
        i, j = ring[s]; inn = F[min(max(i, 1), rows - 2) if rows > 2 else i, min(max(j, 1), cols - 2) if cols > 2 else j] - F[i, j]
        if np.linalg.norm(inn) < 1e-6: inn = c - F[i, j]
        q.f.append(t if n1 @ inn < 0 else t[::-1]); q.m.append(wall or m)
    q.front = F
    return q


# --- Export ---------------------------------------------------------------------------------------------------------------

class Model:
    """Groups of parts at each fineness, baked (soft shadow in the folds, light on the worn edges) and written for the game."""
    LODS = (1.0,) if os.environ.get('QUICK') else (1.0, 0.62, 0.36)  # (QUICK=1: the finest only, to look at it while you work)

    def __init__(self): self.groups = {}; self.around = {}  # name: [ (Part, weight fn or None, shade) a level ]; what else shades it as it stands, in its frame

    def put(self, level, name, part, weight=None, around=None):
        if around is not None: self.around[name, level] = around
        self.groups.setdefault(name, [None] * len(self.LODS))[level] = (part, weight)

    @staticmethod
    def corners(part, angle, longest):
        """Its triangles with a normal a corner (creased where faces meet sharper than `angle`), a material a triangle, its corners' own. Lines longer than
        `longest` are cut: the game sorts faces by their middles, so long ones would be drawn over what lies in front of them."""
        me = part.to_mesh(); bm = bmesh.new(); bm.from_mesh(me)
        for _ in range(4):
            far = [e for e in bm.edges if e.calc_length() > longest and any(f.calc_area() > longest * 0.3 for f in e.link_faces)]
            if not far: break
            bmesh.ops.subdivide_edges(bm, edges=far, cuts=1, use_grid_fill=True)
        bmesh.ops.triangulate(bm, faces=bm.faces, quad_method='BEAUTY'); bm.to_mesh(me); bm.free()
        for p in me.polygons: p.use_smooth = True
        me.set_sharp_from_angle(angle=math.radians(angle))
        if any(m.soft is not None for m in part._mats):
            bm = bmesh.new(); bm.from_mesh(me); soft = [m.soft for m in part._mats]
            for e in bm.edges:
                s = [soft[f.material_index] for f in e.link_faces]
                if len(s) == 2 and None not in s: e.smooth = e.calc_face_angle(0.0) < math.radians(max(s))
            bm.to_mesh(me); bm.free()
        n = np.array([c.vector[:] for c in me.corner_normals]).reshape(-1, 3, 3)
        t = np.array([p.vertices[:] for p in me.polygons]); mi = [part._mats[p.material_index] for p in me.polygons]
        return np.array([v.co[:] for v in me.vertices]), t, n, mi, part.toned(me)

    def shade(self, v, tris, nor, tree, rays, reach, floor, hide, free):
        """How open each corner is to the air (0 shut in .. 1 open), and whether each triangle can be seen at all from above the knees'
        height (one under a belt or a lapel never is: it is left out), past what always lies against it (`hide`); from anywhere at all if it
        turns about (`free`)."""
        out = {}; r = np.zeros((len(tris), 3)); seen = np.zeros(len(tris), bool)
        for i, t in enumerate(tris):
            for k in range(3):
                n = nor[i, k]; key = (int(t[k]), round(float(n[0]), 1), round(float(n[1]), 1), round(float(n[2]), 1))
                if key not in out:
                    nn = Vector(n); a = nn.orthogonal().normalized(); b = nn.cross(a); at = Vector(v[t[k]]) + nn * 0.12; hit = 0.0; sees = False
                    for (x, y, z) in rays:
                        d = a * x + b * y + nn * z
                        h = tree.ray_cast(at, d, 150.0)
                        if not sees and (free or d.z > -0.3) and (h[0] is None or hide is not tree and hide.ray_cast(at, d, 150.0)[0] is None): sees = True
                        if h[0] is not None and h[3] < reach: hit += 1.0 - 0.75 * h[3] / reach
                        elif floor and d.z < 0 and at.z / -d.z < reach: hit += 0.6
                    out[key] = (1.0 - hit / len(rays), sees)
                r[i, k], s = out[key]; seen[i] |= s
        return r, seen

    @staticmethod
    def solid(part):
        """Without its see-through faces and its stains: they shade and hide nothing."""
        k = [i for i, m in enumerate(part.m) if m.alpha >= 0.995 and not m.stain]; return Part(part.v, [part.f[i] for i in k], [part.m[i] for i in k])

    @staticmethod
    def inside_out(v, tris):
        """The middles of its closed shapes whose faces look inward (dark, with no edge, in the game)."""
        spot = {}; w = np.array([spot.setdefault(tuple(np.round(q, 3)), len(spot)) for q in v]); up = list(range(len(spot)))
        def top(a):
            while up[a] != a: up[a] = up[up[a]]; a = up[a]
            return a
        lines = {}
        for a, b, c in w[tris]:
            up[top(a)] = top(b); up[top(b)] = top(c)
            for e in ((a, b), (b, c), (c, a)): lines[tuple(sorted(e))] = lines.get(tuple(sorted(e)), 0) + 1
        is_open = {top(e[0]) for e, n in lines.items() if n == 1}; of = np.array([top(a) for a in w[tris[:, 0]]]); bad = []
        for k in set(of) - is_open:
            t = v[tris[of == k]]; m = t.reshape(-1, 3).mean(0)
            if (np.cross(t[:, 1] - t[:, 0], t[:, 2] - t[:, 0]) * (t.mean(1) - m)).sum() < -0.5: bad.append(np.round(m, 1).tolist())
        return bad

    def save(self, path, near=lambda name: [], floor=(), angle=38, rays=72, reach=11.0, dark=0.62, longest=(3.6, 5.0, 8.0), report=True, free=(), against=None):
        """`near(name)`: the groups that also shade it, as it stands; `against(name)`: those it always lies against, which hide its faces for
        good (all of `near` when not given); `free`: the groups a pose turns any way."""
        rnd = np.random.RandomState(7); u1, u2 = rnd.rand(rays), rnd.rand(rays); s = np.sqrt(u1)
        rays = [tuple(q) for q in np.stack([s * np.cos(2 * math.pi * u2), s * np.sin(2 * math.pi * u2), np.sqrt(1 - u1)], 1)]
        blob = struct.pack('<4sBB', b'ABM1', len(self.groups), len(self.LODS)); total = [0] * len(self.LODS); each = {}
        for name, levels in self.groups.items():
            nb = name.encode(); blob += struct.pack('<B', len(nb)) + nb
            for li, (part, weight) in enumerate(levels):
                v, tris, nor, mats, own = self.corners(part, angle, longest[li])
                bad = self.inside_out(v, tris)
                if bad: print('INSIDE OUT: %s, level %d, at %s' % (name, li, bad))
                around = self.solid(part)
                for o in near(name): around.add(self.solid(self.groups[o][li][0]))
                if (name, li) in self.around: around.add(self.solid(self.around[name, li]))
                tree = hide = around.tree()
                if against:
                    hid = self.solid(part)
                    for o in against(name): hid.add(self.solid(self.groups[o][li][0]))
                    hide = hid.tree()
                ao, seen = self.shade(v, tris, nor, tree, rays, reach, name in floor, hide, name in free)
                if near(name) or name in free: tris, nor, ao, mats = tris[seen], nor[seen], ao[seen], [m for m, s in zip(mats, seen) if s]
                verts, index, vb, order = {}, [], b'', []; tones = {m: np.clip(m.tone(v, np.array(m.rgb, float)), 0, 1) for m in set(mats) if m.tone}
                for i, t in enumerate(tris):
                    m = mats[i]; row = []
                    for k in range(3):
                        q = 1.0 if m.glow else 1.0 - dark * (1.0 - ao[i, k]) ** 0.9
                        at = None if own is None else own[t[k]]
                        rgb = [min(255, max(0, int(round(255 * c * (1.0 if at is None else at[ci]) * (q if ci == 0 else q ** 0.94 if ci == 1 else q ** 0.86))))) for ci, c in enumerate(tones[m][t[k]] if m in tones else m.ramp(*v[t[k]]) if m.ramp else m.rgb)]
                        n = [int(round(127 * x)) for x in nor[i, k]]
                        w = int(round(255 * min(1.0, max(0.0, weight(*v[t[k]]) if weight is not None else 0.0 if at is None else at[3]))))
                        key = (int(t[k]), *n, *rgb, int(m.gloss * 200), w, m.light())
                        if key not in verts:
                            verts[key] = len(verts); order.append(key)
                            vb += struct.pack('<3f3b3BBBB', *v[t[k]], *n, *rgb, int(m.gloss * 200), w, m.light())
                        row.append(verts[key])
                    index.append(row)
                # the lines between faces, for the lit edge round its outline
                spot = {}; at = [spot.setdefault(tuple(np.round(v[k[0]], 3)), len(spot)) for k in order]; edges = {}
                for i, row in enumerate(index):
                    for k in range(3 if mats[i].ink else 0):
                        a, b = row[k], row[(k + 1) % 3]; e = (min(at[a], at[b]), max(at[a], at[b]))
                        edges.setdefault(e, [a, b, i, 65535])
                        if edges[e][2] != i: edges[e][3] = i
                assert len(order) < 65535, name
                blob += struct.pack('<HHH', len(order), len(index), len(edges)) + vb
                blob += b''.join(struct.pack('<3Hb', *row, int(round(mats[i].bias * 10))) for i, row in enumerate(index))
                blob += b''.join(struct.pack('<4H', *e) for e in edges.values())
                total[li] += len(index); each.setdefault(name, []).append(len(index))
        open(path, 'wb').write(blob); blend_file.keep(path, self.groups, near)
        if report: print('%s: %d KB, triangles a level %s' % (path.split('/')[-1], len(blob) // 1024, total)); print('  '.join('%s %s' % (n, '/'.join(map(str, c))) for n, c in each.items()))
