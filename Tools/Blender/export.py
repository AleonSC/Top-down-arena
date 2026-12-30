"""Turns a rigged figure (.blend) into the game's mesh: Assets/Resources/Figures/<name>.bytes, read by Game/Views/Models/FigureMesh.cs.
  python Tools/Blender/export.py Tools/Blender/Thug.blend     (or: blender -b Tools/Blender/Thug.blend -P Tools/Blender/export.py)
What it reads from the file:
  one armature; its bones by name (a vertex to at most two of them)
  the collections named '... LOD0', 'LOD1', 'LOD2': close up, mid-size, far off; one more goes between the last two (45 to 80 px tall, how most
  screens show a mob): the pieces in 'LOD1.5', if there is one, and the rest made here from LOD1 (`lighter`)
  each face's material by name: the game colours them (its Shade attribute: baked soft shadow)
  the timeline's markers: 'Walk loop' ... 'Walk end' is the clip Walk, played round; without 'loop', once through"""
import os, struct, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from kit import *

src = next((a for a in sys.argv[1:] if a.endswith('.blend')), None)
if src and bpy.data.filepath != os.path.abspath(src): bpy.ops.wm.open_mainfile(filepath=os.path.abspath(src))
name = os.path.splitext(os.path.basename(bpy.data.filepath))[0]
out = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..', 'Assets', 'Resources', 'Figures', name + '.bytes')
if '-o' in sys.argv: out = sys.argv[sys.argv.index('-o') + 1]  # (somewhere else: a mockup's)
sc = bpy.context.scene; rig = next(o for o in sc.collection.all_objects if o.type == 'ARMATURE')
order = []
def walk(b): order.append(b); [walk(c) for c in b.children]
for b in rig.data.bones:
    if not b.parent: walk(b)
index = {b.name: i for i, b in enumerate(order)}; heads = [G(b.head_local) for b in order]
buf = bytearray(b'FIG2')
def put(fmt, *v): buf.extend(struct.pack('<' + fmt, *v))
def text(s): put('B', len(s)); buf.extend(s.encode())
def short(x, k): return max(-32767, min(32767, int(round(x * k))))

put('B', len(order))
for b, h in zip(order, heads): text(b.name); put('b3f', index[b.parent.name] if b.parent else -1, *h)

marks = {m.name: m.frame for m in sc.timeline_markers}; clips = sorted((f, n) for n, f in marks.items() if not n.endswith(' end'))
put('B', len(clips))
for first, n in clips:
    base = n.removesuffix(' loop'); last = marks[base + ' end']; frames = last - first + (0 if n.endswith(' loop') else 1); text(base); put('BB', frames, n.endswith(' loop'))
    for f in range(first, first + frames):
        sc.frame_set(f); pose = rig.evaluated_get(bpy.context.evaluated_depsgraph_get()).pose; rot = []; at = []
        for i, b in enumerate(order):
            m = pose.bones[b.name].matrix @ b.matrix_local.inverted(); r = GB.T @ np.array(m.to_3x3().normalized()) @ GB; rot.append(r); at.append(G(pose.bones[b.name].head))
            par = index[b.parent.name] if b.parent else -1; slide = at[i] - (heads[i] if par < 0 else at[par] + rot[par] @ (heads[i] - heads[par]))
            q = Matrix(r.tolist()).to_quaternion(); put('7h', *(short(x, 32767) for x in (q.x, q.y, q.z, q.w)), *(short(x, 256) for x in slide))

WHOLE = ('Shield', 'Ball')  # as they are: thinned, a shield's panels swallow the stripes and cracks lying on them, and a ball goes lumpy
def lighter(o, big=0.42, small=0.7):
    """a copy of a piece with fewer triangles: a big one to `big` of them, a small one (a badge, a number's bar) hardly less, a tiny one as it is"""
    o.data.calc_loop_triangles(); n = len(o.data.loop_triangles)
    if n <= 24 or o.name.split('.')[0] in WHOLE: return o
    c = o.copy(); c.data = o.data.copy(); sc.collection.objects.link(c); c.modifiers.clear(); c.hide_viewport = False
    d = c.modifiers.new('Lighter', 'DECIMATE'); d.ratio = big if n > 90 else small; d.use_collapse_triangulate = True
    deps = bpy.context.evaluated_depsgraph_get(); deps.update(); me = bpy.data.meshes.new_from_object(c.evaluated_get(deps)); c.modifiers.clear(); c.data = me
    return c

mats = []; levels = []; own = {o.name.split('.')[0]: o for c in bpy.data.collections if c.name.endswith('LOD1.5') for o in c.all_objects}
for level in (0, 1, 1.5, 2):
    col = next(c for c in bpy.data.collections if c.name.endswith(f'LOD{int(level)}')); verts = []; tris = {}; weld = 0
    for o in list(col.all_objects):
        if o.type != 'MESH': continue
        if level == 1.5: o = own.get(o.name.split('.')[0]) or lighter(o)
        me = o.data; me.calc_loop_triangles(); shade = me.color_attributes.get('Shade'); group = {g.index: g.name for g in o.vertex_groups}; seen = {}; co = [G(o.matrix_basis @ v.co) for v in me.vertices]
        for t in me.loop_triangles:
            m = me.materials[t.material_index].name.split('.')[0]
            if m not in mats: mats.append(m)
            ids = []
            for li, vi in zip(t.loops, t.vertices):
                nr = np.asarray(me.corner_normals[li].vector) @ GB; k = (vi, *(int(round(c * 24)) for c in nr))
                if k not in seen:
                    ws = sorted(((g.weight, index[group[g.group]]) for g in me.vertices[vi].groups if group[g.group] in index), reverse=True)[:2]; ws += [(0, ws[0][1])] * (2 - len(ws))
                    s = shade.data[vi].color[0] if shade else 1.0; seen[k] = len(verts)
                    verts.append((*(short(c, 512) for c in co[vi]), *(int(round(c * 127)) for c in nr), min(255, int(s * 200)), ws[0][1], ws[1][1], int(round(255 * ws[0][0] / (ws[0][0] + ws[1][0]))), weld + vi))
                ids.append(seen[k])
            tris.setdefault(m, []).append(ids)
        weld += len(me.vertices)
    assert len(verts) < 65536; levels.append((verts, tris))
put('B', len(mats)); [text(m) for m in mats]
for verts, tris in levels:
    put('HB', len(verts), len(tris))
    for v in verts: put('3h3bBBBBH', *v)
    for m, ts in tris.items():
        put('BH', mats.index(m), len(ts))
        for t in ts: put('3H', *t)
    print(len(verts), 'corners', sum(map(len, tris.values())), 'triangles')
os.makedirs(os.path.dirname(out), exist_ok=True); open(out, 'wb').write(buf); print(os.path.normpath(out), len(buf) // 1024, 'KB', [n for _, n in clips], mats)
