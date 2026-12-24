"""Small modelling kit on Blender's own tools (bpy), for the game's figures: solids from hulls of balls, fused by voxel remesh, smoothed and
decimated, then weighted to bones. Lengths and places are in the game's body frame (Sculpt.cs): x ahead, y to its left, z up, a person
about 50 tall; `B` turns one into Blender's (facing -Y, 1 unit = 4 cm)."""
import math
import bpy  # (first: it brings bmesh and mathutils)
import bmesh
import numpy as np
from mathutils import Matrix, Quaternion, Vector
from mathutils.bvhtree import BVHTree

U = 0.04


def B(p): return Vector((p[1] * U, -p[0] * U, p[2] * U))
def G(v): return np.array((-v[1] / U, v[0] / U, v[2] / U))
GB = np.array([[0, 1, 0], [-1, 0, 0], [0, 0, 1.0]])  # body frame -> Blender's axes
def V(*p): return np.array(p, float)
def unit(v): return np.asarray(v, float) / max(1e-9, np.linalg.norm(v))
def lerp(a, b, t): return np.asarray(a, float) * (1 - t) + np.asarray(b, float) * t
def smooth(a, b, x): x = np.clip((x - a) / (b - a), 0, 1); return x * x * (3 - 2 * x)


def mesh_object(name, bm):
    me = bpy.data.meshes.new(name); bm.normal_update(); bm.to_mesh(me); bm.free()
    ob = bpy.data.objects.new(name, me); bpy.context.collection.objects.link(ob)
    return ob


def hull(bm, balls, seg=16):
    """Into bm: the hull of balls (x, y, z, r) or (x, y, z, (rx, ry, rz))."""
    pts = []
    for x, y, z, r in balls:
        rx, ry, rz = (r, r, r) if np.isscalar(r) else r; rows = max(3, seg // 2 + (2 if seg > 8 else 0))
        for i in range(rows + 1):
            a = math.pi * i / rows
            for j in range(1 if i in (0, rows) else seg):
                q = math.tau * (j + 0.5 * (i % 2)) / seg; pts.append(bm.verts.new(B((x + rx * math.sin(a) * math.cos(q), y + ry * math.sin(a) * math.sin(q), z + rz * math.cos(a)))))
    r = bmesh.ops.convex_hull(bm, input=pts)
    bmesh.ops.delete(bm, geom=[v for v in pts if v.is_valid and not v.link_faces], context='VERTS')


def mirrored(parts):
    """Each hull and its mirror image across the middle."""
    return parts + [[(x, -y, z, r) for x, y, z, r in p] for p in parts]


def modified(ob, kind, **kw):
    """`ob` with one modifier applied."""
    m = ob.modifiers.new(kind, kind)
    for k, v in kw.items(): setattr(m, k, v)
    me = bpy.data.meshes.new_from_object(ob.evaluated_get(bpy.context.evaluated_depsgraph_get()))
    ob.modifiers.clear(); old = ob.data; ob.data = me; me.name = ob.name; bpy.data.meshes.remove(old)
    return ob


def fused(name, parts, voxel=0.4, relax=4, factor=0.5):
    """The hulls melted into one skin."""
    bm = bmesh.new()
    for p in parts:
        one = bmesh.new(); hull(one, p); bmesh.ops.recalc_face_normals(one, faces=one.faces)
        me = bpy.data.meshes.new('t'); one.to_mesh(me); one.free(); bm.from_mesh(me); bpy.data.meshes.remove(me)
    ob = mesh_object(name, bm)
    modified(ob, 'REMESH', mode='VOXEL', voxel_size=voxel * U, use_smooth_shade=True)
    if relax: modified(ob, 'SMOOTH', factor=factor, iterations=relax)
    return ob


def solid(name, build):
    """A hard-edged piece: build(bm) fills it."""
    bm = bmesh.new(); build(bm); bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    return mesh_object(name, bm)


def ring(bm, c, ax, r, n, up=None, squash=1.0):
    """n verts round c, in the plane across ax."""
    ax = unit(ax); u = np.cross(ax, up if up is not None else ((1, 0, 0) if abs(ax[2]) > 0.8 else (0, 0, 1))); u = unit(u); v = np.cross(ax, u)
    return [bm.verts.new(B(c + (u * math.cos(a) + v * math.sin(a) * squash) * r)) for a in (math.tau * i / n for i in range(n))]


def loft(bm, rings, closed=False, caps=True):
    n = len(rings[0]); m = len(rings)
    for i in range(m if closed else m - 1):
        a, b = rings[i], rings[(i + 1) % m]
        for j in range(n): bm.faces.new((a[j], a[(j + 1) % n], b[(j + 1) % n], b[j]))
    if caps and not closed: bm.faces.new(rings[0]); bm.faces.new(rings[-1])


def tube(bm, a, b, stops, n=12):
    """A turned piece from a to b: stops (how far along 0-1, radius)."""
    a, b = np.asarray(a, float), np.asarray(b, float)
    loft(bm, [ring(bm, lerp(a, b, u), b - a, r, n) for u, r in stops])


def pipe(bm, pts, r, n=5):
    """A thin round line through pts, tapering at its ends."""
    pts = [np.asarray(p, float) for p in pts]; m = len(pts)
    loft(bm, [ring(bm, p, pts[min(i + 1, m - 1)] - pts[max(i - 1, 0)], r * (0.45 if i in (0, m - 1) else 1), n, up=(0.31, 0.17, 0.93)) for i, p in enumerate(pts)])


def torus(bm, c, ax, R, r, n=12, m=6, stretch=1.0, along=None):
    """A ring (stretched along `along`: a chain's link)."""
    c = np.asarray(c, float); ax = unit(ax); u = unit(along) if along is not None else unit(np.cross(ax, (1, 0, 0) if abs(ax[0]) < 0.8 else (0, 1, 0))); v = np.cross(ax, u)
    rows = []
    for i in range(n):
        a = math.tau * i / n; d = u * math.cos(a) * stretch + v * math.sin(a); o = unit(u * math.cos(a) + v * math.sin(a))
        rows.append([bm.verts.new(B(c + d * R + (o * math.cos(q) + ax * math.sin(q)) * r)) for q in (math.tau * k / m for k in range(m))])
    loft(bm, rows, closed=True)


def boolean(ob, cutter, op='DIFFERENCE', keep=False):
    modified(ob, 'BOOLEAN', object=cutter, operation=op, solver='EXACT')
    if not keep: bpy.data.objects.remove(cutter)
    return ob


def decimated(ob, tris):
    for _ in range(3):
        ob.data.calc_loop_triangles(); n = len(ob.data.loop_triangles)
        if n <= tris * 1.05: break
        modified(ob, 'DECIMATE', ratio=tris / n, use_collapse_triangulate=True)
    return ob


def tree(ob):
    bm = bmesh.new(); bm.from_mesh(ob.data); t = BVHTree.FromBMesh(bm); bm.free(); return t


def inside(t, p, eps=1e-5):
    """Whether p is inside the closed skin of `t` (most of three rays say so)."""
    votes = 0
    for d in (Vector((0.13, 0.27, 0.95)), Vector((0.9, -0.31, 0.2)), Vector((-0.4, 0.85, -0.33))):
        d = d.normalized(); n = 0; o = p.copy()
        while n < 40:
            h = t.ray_cast(o, d)
            if h[0] is None: break
            n += 1; o = h[0] + d * eps
        votes += n % 2
    return votes >= 2


def drop_hidden(ob, others, deep=0.5):
    """Leaves out the faces of `ob` buried deeper than `deep` in the closed pieces `others`."""
    trees = [tree(o) for o in others]; bm = bmesh.new(); bm.from_mesh(ob.data); gone = []
    for f in bm.faces:
        pts = [v.co for v in f.verts] + [f.calc_center_median()]
        for t in trees:
            if all(inside(t, p) and t.find_nearest(p)[3] > deep * U for p in pts): gone.append(f); break
    bmesh.ops.delete(bm, geom=gone, context='FACES'); bm.to_mesh(ob.data); bm.free()
    return ob


def twin(ob):
    c = ob.copy(); c.data = ob.data.copy(); bpy.context.collection.objects.link(c); return c


def trim(ob, over, lap=0.2):
    """Cuts `ob` off along the line where the closed piece `over` covers it, `lap` under its edge: no poking through (the game has no depth buffer)."""
    c = twin(over)
    for v, n in [(v, v.normal.copy()) for v in c.data.vertices]: v.co -= n * lap * U
    c.data.update(); modified(c, 'REMESH', mode='VOXEL', voxel_size=0.3 * U); t = tree(c); boolean(ob, c); bm = bmesh.new(); bm.from_mesh(ob.data)
    walls = [f for f in bm.faces if t.find_nearest(f.calc_center_median())[3] < 0.02 * U or inside(t, f.calc_center_median())]
    bmesh.ops.delete(bm, geom=walls, context='FACES'); bm.to_mesh(ob.data); bm.free(); return ob


def drop_where(ob, pick):
    """Leaves out the faces whose every corner `pick`s (a place in the body frame)."""
    bm = bmesh.new(); bm.from_mesh(ob.data); bmesh.ops.delete(bm, geom=[f for f in bm.faces if all(pick(G(v.co)) for v in f.verts)], context='FACES')
    bm.to_mesh(ob.data); bm.free(); return ob


def material(name, rgb, rough=0.6, metal=0.0, glow=0.0):
    m = bpy.data.materials.get(name)
    if m: return m
    m = bpy.data.materials.new(name); m.diffuse_color = (*rgb, 1); m.roughness = rough; m.metallic = metal
    m.use_nodes = True; nt = m.node_tree; p = nt.nodes['Principled BSDF']
    p.inputs['Roughness'].default_value = rough; p.inputs['Metallic'].default_value = metal
    shade = nt.nodes.new('ShaderNodeVertexColor'); shade.layer_name = 'Shade'
    mix = nt.nodes.new('ShaderNodeMix'); mix.data_type = 'RGBA'; mix.blend_type = 'MULTIPLY'; mix.inputs['Factor'].default_value = 1
    ins = [i for i in mix.inputs if i.type == 'RGBA']; ins[0].default_value = (*rgb, 1)
    nt.links.new(shade.outputs['Color'], ins[1]); nt.links.new([o for o in mix.outputs if o.type == 'RGBA'][0], p.inputs['Base Color'])
    if glow:
        p.inputs['Emission Color'].default_value = (*rgb, 1); p.inputs['Emission Strength'].default_value = glow
    return m


def paint(ob, pick, names):
    """Each face its material: pick(centre in the body frame, face) -> a name."""
    me = ob.data; me.materials.clear(); slot = {}
    for f in me.polygons:
        n = pick(G(f.center), f) if callable(pick) else pick
        if n not in slot: slot[n] = len(slot); me.materials.append(names[n])
        f.material_index = slot[n]


def cut(ob, planes, only=None):
    """New edges where planes (point, normal) cross the faces that only(centre) picks: crisp borders for paint."""
    bm = bmesh.new(); bm.from_mesh(ob.data)
    for p, n in planes:
        fs = [f for f in bm.faces if only is None or only(G(f.calc_center_median()))]
        geom = list({v for f in fs for v in f.verts}) + list({e for f in fs for e in f.edges}) + fs
        bmesh.ops.bisect_plane(bm, geom=geom, plane_co=B(p), plane_no=(B(V(*p) + unit(n)) - B(p)).normalized(), dist=1e-5)
    bmesh.ops.triangulate(bm, faces=[f for f in bm.faces if len(f.verts) > 4]); bm.to_mesh(ob.data); bm.free()


def weigh(ob, rule):
    """Each vertex to at most two bones: rule(place) -> {bone: weight}."""
    groups = {}
    for v in ob.data.vertices:
        w = rule(G(v.co)) if callable(rule) else {rule: 1.0}
        top = sorted(w.items(), key=lambda q: -q[1])[:2]; s = sum(q[1] for q in top)
        for b, k in top:
            if k / s > 0.004:
                if b not in groups: groups[b] = ob.vertex_groups.new(name=b)
                groups[b].add([v.index], k / s, 'REPLACE')


def occlusion(obs, rays=40, far=13.0, floor=0.34, over=()):
    """Baked soft shade: how much sky each corner sees (`over`: what else is in its way), times what `obs` were hand shaded (attribute 'Paint'), into 'Shade'."""
    bm = bmesh.new()
    for o in (*obs, *over): bm.from_mesh(o.data)
    t = BVHTree.FromBMesh(bm); bm.free(); g = (1 + 5 ** 0.5) / 2
    dirs = [Vector((math.cos(math.tau * i / g) * math.sqrt(1 - z * z), math.sin(math.tau * i / g) * math.sqrt(1 - z * z), z)) for i in range(rays) for z in [1 - 2 * (i + 0.5) / rays]]
    for o in obs:
        me = o.data; me.update(); at = me.color_attributes.get('Shade') or me.color_attributes.new('Shade', 'FLOAT_COLOR', 'POINT'); own = me.attributes.get('Paint'); dark = []
        for v in me.vertices:
            n = v.normal; p = v.co + n * 0.35 * U; sky = hit = 0.0
            for d in dirs:
                k = d.dot(n)
                if k <= 0.05: continue
                sky += k; h = t.ray_cast(p, d, far * U)
                if h[0] is not None: hit += k * (1 - h[3] / (far * U)) ** 0.6
            dark.append(max(floor, 1 - hit / max(sky, 1e-6)))
        near = [[] for _ in dark]
        for e in me.edges: a, b = e.vertices; near[a].append(b); near[b].append(a)
        for _ in range(3): dark = [max(s, 0.85 * float(np.median([dark[i] for i in q]))) if q else s for s, q in zip(dark, near)]  # no lone dark corner (one under a sleeve's edge, in a dent)
        for v, s in zip(me.vertices, dark): s *= own.data[v.index].value if own else 1; at.data[v.index].color = (s, s, s, 1)


def shaded(ob, rule):
    """Hand shading: rule(place) -> 1 as it is, less darker."""
    at = ob.data.attributes.new('Paint', 'FLOAT', 'POINT')
    for v in ob.data.vertices: at.data[v.index].value = rule(G(v.co))
