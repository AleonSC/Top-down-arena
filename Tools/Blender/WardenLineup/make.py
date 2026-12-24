"""Builds the lineup.  <python with bpy> make.py build Guard,Thug | shot Guard [w h samples] | ...  (see README.md)"""
import sys, os, time
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import numpy as np
import bpy
import lineup, glow
from stage import *

OUT = os.environ.get('OUT', os.path.join(os.path.dirname(os.path.abspath(__file__)), 'out'))


def build(name):
    fn, edge, scale = lineup.ROSTER[name]
    f = Fig(name, edge)
    f.root['scale'] = scale
    t = time.time()
    fn(f)
    n = sum(len(o.data.polygons) for o in f.root.children_recursive if o.type == 'MESH')
    print(f'{name}: {len(f.root.children_recursive)} parts, {n} faces, {time.time() - t:.1f} s', flush=True)
    return f


def studio(edge, h=2.1, k=1.):
    world()
    floor()
    figs = bpy.data.collections.new('Lit')
    for q in bpy.data.objects:
        if q.type == 'MESH' and q.name != 'Floor':
            figs.objects.link(q)
    top = (0, 0, h * .55)
    lamp('Key', (3.2 * k, -4.8 * k, 5. * k), top, 860 * k * k, 2.4 * k, (1, .95, .88))
    lamp('Fill', (-4.8 * k, -4. * k, 2. * k), top, 330 * k * k, 3.5 * k, (.8, .88, 1))
    only(lamp('RimL', (-3.4 * k, 3.2 * k, 3.4 * k), (0, 0, h * .7), 200 * k * k, 1. * k, tuple(mix3(edge, .45))), figs)
    only(lamp('RimR', (3.4 * k, 3.4 * k, 3.2 * k), (0, 0, h * .7), 230 * k * k, 1. * k, tuple(mix3(edge, .3))), figs)
    lamp('Pool', (0, 0, 5 * k), (0, 0, 0), 60 * k * k, 2.5 * k, tuple(mix3(edge, .05)))


def mix3(c, w):
    c = lin(np.asarray(c, np.float32))
    return c * (1 - w) + w


def shot(name, w=700, h=900, samples=24, yaw=None, pitch=None, tag='', zoom=1., at=None):
    _, edge, k = lineup.ROSTER[name]
    yaw, pitch = lineup.VIEW[name].get('yaw', -.42) if yaw is None else yaw, lineup.VIEW[name].get('pitch', .1) if pitch is None else pitch
    studio(edge, 2.1 * k, k)
    lens = 85
    d = np.array([np.sin(yaw) * np.cos(pitch), -np.cos(yaw) * np.cos(pitch), np.sin(pitch)])
    eye, c = fit([name], d, lens, w, h, 1.07) if at is None else (np.asarray(at, float) * k + d * 12 * k / zoom, np.asarray(at, float) * k)
    camera(tuple(eye), tuple(c), lens)
    p = os.path.join(OUT, f'{name}{tag}.png')
    t = time.time()
    render(p, w, h, samples)
    masks(p.replace('.png', '.mask.png'), w, h, [bpy.data.objects[name]])
    glow.edge(p, p.replace('.png', '.mask.png'), [edge])
    os.remove(p.replace('.png', '.mask.png'))
    print(f'{p} {time.time() - t:.1f} s', flush=True)


def load(name, folder=None):
    """A built figure, out of its own file."""
    with bpy.data.libraries.load(os.path.join(folder or OUT, name + '.blend')) as (src, dst):
        dst.collections = [name]
    bpy.context.scene.collection.children.link(dst.collections[0])
    return bpy.data.objects[name]


def group(w=2400, h=900, samples=32, yaw=0., pitch=.33, tag='', zoom=1., at=None, shift=.012):
    """The whole faction together: prisoners to one side, officers to the other, their rulers behind."""
    ns = [n for n in lineup.PLACES if os.path.exists(os.path.join(OUT, n + '.blend'))]
    for n in ns:
        x, y, turn = lineup.PLACES[n]
        r = load(n)
        r.location = (x, y, 0)
        r.rotation_euler[2] = turn
    world((.06, .07, .1))
    floor(fade=(8., 17.))
    lit = bpy.data.collections.new('Lit')
    for q in bpy.data.objects:
        if q.type == 'MESH' and q.name != 'Floor':
            lit.objects.link(q)
    lamp('Key', (7, -13, 13), (0, 0, 1.2), 6700, 7., (1, .95, .88))
    lamp('Fill', (-13, -10, 5), (0, 0, 1.2), 2600, 9., (.8, .88, 1))
    only(lamp('RimL', (-9, 10, 9), (0, 0, 1.6), 2600, 3., (1, .62, .5)), lit)
    only(lamp('RimR', (9, 10, 9), (0, 0, 1.6), 2800, 3., (.6, .76, 1)), lit)
    lamp('Pool', (0, 7.5, 6), (0, 6, 0), 260, 4., (1, .2, .32))
    d = np.array([np.sin(yaw) * np.cos(pitch), -np.cos(yaw) * np.cos(pitch), np.sin(pitch)])
    lens = 70
    eye, c = fit(ns, d, lens, w, h, 1.05)
    if at is not None:
        eye, c = np.asarray(at, float) + (eye - c) / zoom, np.asarray(at, float)
    camera(tuple(eye), tuple(c), lens)
    bpy.context.scene.camera.data.shift_y = shift
    p = os.path.join(OUT, f'Lineup{tag}.png')
    render(p, w, h, samples)
    ns.sort(key=lambda n: np.dot(np.array(lineup.PLACES[n][:2]), d[:2]))
    masks(p.replace('.png', '.mask.png'), w, h, [bpy.data.objects[n] for n in ns])
    glow.edge(p, p.replace('.png', '.mask.png'), [lineup.ROSTER[n][1] for n in ns], 1.5, .4)
    os.remove(p.replace('.png', '.mask.png'))
    print(p, flush=True)


GRADE = {'cloth': (0, .82), 'skin': (0, .55), 'leather': (0, .45), 'polish': (0, .16), 'metal': (1, .34), 'steel': (.4, .34), 'gold': (1, .26), 'paint': (0, .4), 'rubber': (0, .7), 'eye': (0, .08), 'glass': (0, .06), 'clear': (0, .05), 'glow': (0, .5)}


def borders(me, step=.04):
    """The vertices where a part's colour changes sharply: its hem."""
    c, e = np.empty(len(me.vertices) * 4, np.float32), np.empty(len(me.edges) * 2, np.int32)
    me.color_attributes['Col'].data.foreach_get('color', c)
    me.edges.foreach_get('vertices', e)
    c, e = c.reshape(-1, 4)[:, :3], e.reshape(-1, 2)
    return np.unique(e[np.abs(c[e[:, 0]] - c[e[:, 1]]).max(1) > step]).tolist()


def even(me, cell):
    """A mesh with its vertices merged on a grid of cells: even triangles, so paint on a flat plate stays put."""
    me.calc_loop_triangles()
    P, C, T = np.empty(len(me.vertices) * 3, np.float32), np.empty(len(me.vertices) * 4, np.float32), np.empty(len(me.loop_triangles) * 3, np.int32)
    me.vertices.foreach_get('co', P)
    me.color_attributes['Col'].data.foreach_get('color', C)
    me.loop_triangles.foreach_get('vertices', T)
    P, C = P.reshape(-1, 3), C.reshape(-1, 4)
    _, k, n = np.unique(np.floor(P / cell + .37).astype(int), axis=0, return_inverse=True, return_counts=True)
    k = k.reshape(-1)
    mean = lambda v: np.stack([np.bincount(k, v[:, i]) / n for i in range(v.shape[1])], 1)
    T = k[T.reshape(-1, 3)]
    T = T[(T[:, 0] != T[:, 1]) & (T[:, 1] != T[:, 2]) & (T[:, 2] != T[:, 0])]
    T = T[np.unique(np.sort(T, 1), axis=0, return_index=True)[1]]
    m = bpy.data.meshes.new(me.name)
    m.from_pydata(mean(P).tolist(), [], T.tolist())
    m.color_attributes.new('Col', 'FLOAT_COLOR', 'POINT').data.foreach_set('color', mean(C).astype(np.float32).ravel())
    m.shade_smooth()
    m.materials.append(me.materials[0])
    return m


def export(name, tris=60000):
    """The figure as a light GLB for a viewer or an engine: each part thinned to its share of `tris`, its colours and shade in the vertices."""
    from mathutils.bvhtree import BVHTree
    r = load(name)
    r.location = (0, 0, 0)
    bpy.context.view_layer.update()
    parts = [o for o in r.children_recursive if o.type == 'MESH']
    n = np.array([len(o.data.polygons) for o in parts], float)
    a = np.array([sum(p.area for p in o.data.polygons) if len(o.data.polygons) < 3000 else 0 for o in parts])
    for i, o in enumerate(parts):
        if not a[i]:
            f = np.empty(len(o.data.polygons), np.float32)
            o.data.polygons.foreach_get('area', f)
            a[i] = f.sum()
    fine = {'Head': 3., 'Body': 3.5, 'HandL': 1.6, 'HandR': 1.6, 'SkirtL': 3., 'SkirtR': 3.}      # where the colours carry the detail
    least = {'EyeL': 900, 'EyeR': 900, 'Shield': 40000, 'ShieldGlass': 5000}
    w = a ** .62 * np.array([fine.get(o.name.split('.')[1], 1.) for o in parts])
    want = np.minimum(np.maximum(w / w.sum() * tris, [least.get(o.name.split('.')[1], 60) for o in parts]), n)
    area = dict(zip(parts, a))
    for o, k, m in zip(parts, want, n):
        me = o.data
        if o.name.split('.')[1] in ('Shield', 'ShieldGlass'):
            o.data = even(me, (2.2 * area[o] / k) ** .5)
            continue
        me.attributes.remove(me.attributes['custom_normal']) if 'custom_normal' in me.attributes else None
        q = o.modifiers.new('Thin', 'DECIMATE')
        q.ratio = min(1., k / m)
        rim = borders(me) if '.Skirt' in o.name or '.Cuff' in o.name else []
        if len(rim):                                          # where two colours meet, keep more triangles
            o.vertex_groups.new(name='Keep').add(rim, .5, 'REPLACE')
            q.vertex_group, q.invert_vertex_group, q.vertex_group_factor = 'Keep', True, .5
    dg = bpy.context.evaluated_depsgraph_get()
    V_, F_, at = [], [], 0
    for o in parts:
        kind, _, arg = o.data.materials[0].name.split('.', 1)[1].partition(':')
        me = bpy.data.meshes.new_from_object(o.evaluated_get(dg), depsgraph=dg)
        o.modifiers.clear()
        o.data = me
        me.set_sharp_from_angle(angle=1.05)
        co = np.empty(len(me.vertices) * 3, np.float32)
        me.vertices.foreach_get('co', co)
        V_.append(co.reshape(-1, 3))
        F_.append(np.array([p.vertices[:] for p in me.polygons]) + at)
        at += len(me.vertices)
        c = np.empty(len(me.vertices) * 4, np.float32)
        me.color_attributes['Col'].data.foreach_get('color', c)
        m = bpy.data.materials.new(f'{name}.{o.name.split(".")[1]}')
        m.use_nodes = True
        b = m.node_tree.nodes['Principled BSDF']
        b.inputs['Metallic'].default_value, b.inputs['Roughness'].default_value = GRADE[kind]
        v = m.node_tree.nodes.new('ShaderNodeVertexColor')
        v.layer_name = 'Col'
        m.node_tree.links.new(v.outputs[0], b.inputs['Base Color'])
        if kind in ('glow', 'glass'):
            b.inputs['Emission Color'].default_value = (*c.reshape(-1, 4)[:, :3].mean(0), 1)
            b.inputs['Emission Strength'].default_value = min(float(arg or 1), 3.) * (1 if kind == 'glow' else .5)
        me.materials.clear()
        me.materials.append(m)
    # the shade each part casts on the others
    P, T = np.concatenate(V_), np.concatenate(F_)
    tree = BVHTree.FromPolygons(P.tolist(), T.tolist())
    rs = np.random.RandomState(1)
    dirs = rs.randn(28, 3)
    dirs /= np.linalg.norm(dirs, axis=1)[:, None]
    for o in parts:
        me = o.data
        nv = len(me.vertices)
        N, co, c = np.empty(nv * 3, np.float32), np.empty(nv * 3, np.float32), np.empty(nv * 4, np.float32)
        me.vertices.foreach_get('normal', N)
        me.vertices.foreach_get('co', co)
        me.color_attributes['Col'].data.foreach_get('color', c)
        N, co, c = N.reshape(-1, 3), co.reshape(-1, 3), c.reshape(-1, 4)
        if '.Eye' not in o.name:
            for i in range(nv):
                d = dirs * np.where(dirs @ N[i] < 0, -1, 1)[:, None]
                p = co[i] + N[i] * .012
                hit = sum(1 for x in d if tree.ray_cast(p, x, .5)[0] is not None)
                c[i, :3] *= 1 - .62 * (hit / len(d)) ** 1.2
        me.color_attributes['Col'].data.foreach_set('color', c.ravel())
    for o in bpy.data.objects:
        o.select_set(o == r or o in parts)
    p = os.path.join(OUT, name + '.glb')
    r['scale_beside_guard'] = lineup.ROSTER[name][2]
    bpy.ops.export_scene.gltf(filepath=p, export_format='GLB', use_selection=True, export_extras=True, export_yup=True, export_vertex_color='MATERIAL', export_animations=False)
    print(p, len(T), 'tris', os.path.getsize(p) // 1024, 'KB', flush=True)


def fit(names, d, lens, w, h, margin=1.1):
    """Where the camera stands, and looks, to hold these figures whole from direction d."""
    P = []
    bpy.context.view_layer.update()
    for n in names:
        for o in bpy.data.objects[n].children_recursive:
            if o.type == 'MESH':
                co = np.empty(len(o.data.vertices) * 3, np.float32)
                o.data.vertices.foreach_get('co', co)
                M = np.array(o.matrix_world)
                P.append(co.reshape(-1, 3)[::23] @ M[:3, :3].T + M[:3, 3])
    P = np.concatenate(P)
    r = np.cross((0, 0, 1), d)
    r /= np.linalg.norm(r)
    u = np.cross(d, r)
    tx, ty = 18 / lens * min(1, w / h), 18 / lens * min(1, h / w)
    c = P.mean(0)
    dist = 10.
    for _ in range(12):
        q = P - (c + d * dist)
        z = -(q @ d)
        x, y = q @ r / z / tx, q @ u / z / ty
        c = c + r * (x.max() + x.min()) / 2 * dist * tx + u * (y.max() + y.min()) / 2 * dist * ty
        dist *= max((x.max() - x.min()) / 2, (y.max() - y.min()) / 2) * margin
    return c + d * dist, c


if __name__ == '__main__':
    os.makedirs(OUT, exist_ok=True)
    what, names, *rest = sys.argv[1:]
    Fig.draft = float(os.environ.get('DRAFT', 1))
    kw = {k.lower(): float(os.environ[k]) for k in ('YAW', 'PITCH', 'ZOOM') if k in os.environ}
    if 'AT' in os.environ:
        kw['at'] = [float(q) for q in os.environ['AT'].split(',')]
    if what == 'group':
        wipe()
        group(*[int(q) for q in [names] + rest], tag=os.environ.get('TAG', ''), **kw)
        sys.exit()
    for n in names.split(','):
        wipe()
        if what == 'export':
            export(n)
        elif what == 'build':
            build(n)
            bpy.ops.wm.save_as_mainfile(filepath=os.path.join(OUT, n + '.blend'), compress=True)
        else:   # shot
            f = os.path.join(OUT, n + '.blend')
            if os.environ.get('FRESH', '1') == '1':
                build(n)
                bpy.ops.wm.save_as_mainfile(filepath=f, compress=True)
            else:
                bpy.ops.wm.open_mainfile(filepath=f)
            a = [int(q) for q in rest]
            shot(n, *a, tag=os.environ.get('TAG', ''), **kw)
