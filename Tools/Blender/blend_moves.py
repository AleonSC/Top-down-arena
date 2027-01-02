"""Each boss's animations as a .blend: Tools/Blender/Models/<Boss>Moves.blend, the boss itself with every part moving as the game draws it, all its clips on one
timeline with a marker at each (Docs/BlenderModels.md "The .blend files"). build.sh runs it after a boss's moves or model are built.

  Tools/Blender/build.sh bossblends [Warden Lich ...]      those, or all ten (needs mono: Tools/Preview/record.sh plays the clips through the game's own drawing)
  blend_moves.py <file.rec> ...                            from a recording

A part that keeps its shape is an object with its place keyed; one that bends (a coat, a sac, flames) has shape keys, few and mixed, that give its corners back
to within a hair. The game's .bytes aren't touched: these are for looking and for trying things out. What's changed in one by hand has to go into the script."""
import os, struct, sys
import numpy as np
import blend_file

FPS = 30; NEAR = 0.12; FAR = 1.2  # a bent part's corners: how far off on average, and at most, in the figure's units (it's about 60 tall)
NOTE = """%s's animations, from Vector Sector: Arena.

Every clip on one timeline, %d frames a second, with a marker where each starts. Press Space to play; the clips:
%s

Recorded from the game's own drawing of %s, so this is how it moves there. The sparks and arcs the game adds on top aren't here.
The script Tools/Blender/%s_moves.py makes the animation; building it again replaces this .blend: a change made here by hand has to be
brought into the script to last.

%s
"""


class Rec:
    """What ShotRecord.cs wrote."""
    def __init__(s, path):
        d = open(path, 'rb').read(); at = 0
        def text():
            nonlocal at
            n = shift = 0
            while True:
                b = d[at]; at += 1; n |= (b & 127) << shift; shift += 7
                if b < 128: break
            at += n; return d[at - n:at].decode()
        def ints(n):
            nonlocal at
            at += 4 * n; return struct.unpack_from('<%di' % n, d, at - 4 * n)
        s.frames, n = ints(2); s.clips = [(q[0], int(q[1]), int(q[2])) for q in (text().split() for _ in range(n))]; s.shapes = []
        for _ in range(ints(1)[0]):
            v, t = ints(2); c = np.frombuffer(d, '<f4', v * 9, at).reshape(v, 9); at += v * 36; f = np.frombuffer(d, '<i4', t * 3, at).reshape(t, 3); at += t * 12; s.shapes.append((c, f))
        s.parts = []
        for _ in range(ints(1)[0]):
            name = text(); shape, n = ints(2); v = len(s.shapes[shape][0]); on = []; bent = []; rows = []
            for _ in range(n):
                f, b = ints(2); k = v * 3 if b else 12; on.append(f); bent.append(b); rows.append(np.frombuffer(d, '<f4', k, at).reshape(-1, 3)); at += k * 4
            s.parts.append((name, shape, np.array(on), np.array(bent, bool), rows))
        assert at == len(d), path


def thin(y, tol):
    """The keys of a curve sampled every frame that straight lines between them keep to within `tol`."""
    n = len(y); keep = np.zeros(n, bool); keep[[0, n - 1]] = True; todo = [(0, n - 1)]
    while todo:
        a, b = todo.pop()
        if b - a < 2: continue
        off = np.abs(y[a:b + 1] - (y[a] + (y[b] - y[a]) * np.arange(b - a + 1) / (b - a))); k = int(off.argmax())
        if off[k] > tol: keep[a + k] = True; todo += [(a, a + k), (a + k, b)]
    return np.flatnonzero(keep)


def turns(m):
    """Rotations (n x 3 x 3) as quaternions, each the nearer of its two to the one before."""
    w = np.empty((len(m), 4)); d = np.stack([1 + m[:, 0, 0] + m[:, 1, 1] + m[:, 2, 2], 1 + m[:, 0, 0] - m[:, 1, 1] - m[:, 2, 2], 1 - m[:, 0, 0] + m[:, 1, 1] - m[:, 2, 2], 1 - m[:, 0, 0] - m[:, 1, 1] + m[:, 2, 2]], 1)
    a, b, c = m[:, 2, 1] - m[:, 1, 2], m[:, 0, 2] - m[:, 2, 0], m[:, 1, 0] - m[:, 0, 1]; e, f, g = m[:, 1, 0] + m[:, 0, 1], m[:, 0, 2] + m[:, 2, 0], m[:, 2, 1] + m[:, 1, 2]
    for i, q in enumerate([(d[:, 0], a, b, c), (a, d[:, 1], e, f), (b, e, d[:, 2], g), (c, f, g, d[:, 3])]):
        on = d.argmax(1) == i; w[on] = np.stack(q, 1)[on]
    w /= np.linalg.norm(w, axis=1, keepdims=True); flip = np.cumprod(np.where((w[1:] * w[:-1]).sum(1) < 0, -1, 1)); w[1:] *= flip[:, None]; return w


def places(rows):
    """A part's frames (n x 4 x 3: its axes as they stand, its origin) as location, rotation, scale; mirrored ones with x turned round."""
    a = np.stack([r[:3] for r in rows]).astype(float); size = np.linalg.norm(a, axis=2); unit = a / np.maximum(size, 1e-9)[:, :, None]
    left = np.linalg.det(unit) < 0; unit[left, 0] *= -1; size[left, 0] *= -1
    unit[(np.abs(size) < 1e-6).any(1)] = np.eye(3); return np.stack([r[3] for r in rows]).astype(float), turns(unit.transpose(0, 2, 1)), size


def mixed(x):
    """Corners by frame (n x v x 3) as a shape at rest, a few shapes off it and how much of each a frame has. Each frame is the sum, to within NEAR and FAR."""
    n = len(x); flat = x.reshape(n, -1).astype(np.float64); rest = np.round(flat.mean(0), 3); off = flat - rest; u = np.linalg.eigh(off @ off.T)[1][:, ::-1]; k = 0; left = off.copy()
    while True:  # (the frames are fewer than the corners: their own products are enough)
        more = u[:, k:k + 8]; left -= more @ (more.T @ left); k = min(n, k + 8); gone = np.linalg.norm(left.reshape(n, -1, 3), axis=2)
        if k >= min(n, 128) or gone.mean() < NEAR and np.quantile(gone, 0.9995) < FAR: break
    mix = u[:, :k]; to = mix.T @ off
    most = np.abs(mix).max(0); most[most == 0] = 1
    shapes = np.round((to * most[:, None]).reshape(k, -1, 3) * 128) / 128  # (round numbers pack far smaller)
    return rest.reshape(-1, 3), shapes, np.round(mix / most, 4), float(gone.mean()), float(gone.max())


def make(path):
    import bpy
    boss = os.path.basename(path)[:-len('Moves.rec')]; rec = Rec(path); assert {p[0].split('.')[0] for p in rec.parts} == set(blend_file.BOSSES[boss]), 'blend_file.py BOSSES says otherwise'; out = blend_file.target(os.path.join(blend_file.GAME, boss + 'Moves.bytes'))
    bpy.ops.wm.read_factory_settings(use_empty=True); scene = bpy.context.scene; scene.render.fps = FPS; scene.frame_start = 1; scene.frame_end = rec.frames; scene.name = boss
    for name, a, b in rec.clips: scene.timeline_markers.new(name, frame=a + 1)
    made = {}; homes = {}; keys = 0; worst = []

    def material(rgba, gloss, glow):
        at = (round(float(rgba[3]), 2), round(float(gloss), 1), bool(glow))
        if at in made: return made[at]
        q = made[at] = bpy.data.materials.new('%s%s, shine %.1f' % ('light' if glow else 'solid', '' if at[0] >= 1 else ' %d%% see-through' % round(100 - 100 * at[0]), at[1])); q.use_nodes = True; tree = q.node_tree
        face = next(n for n in tree.nodes if n.type == 'BSDF_PRINCIPLED'); col = tree.nodes.new('ShaderNodeVertexColor'); col.layer_name = 'Colour'; col.location = (-300, 200)
        tree.links.new(col.outputs['Color'], face.inputs['Base Color']); face.inputs['Roughness'].default_value = 1 - 0.8 * at[1]; face.inputs['Alpha'].default_value = at[0]
        if glow: tree.links.new(col.outputs['Color'], face.inputs['Emission Color']); face.inputs['Emission Strength'].default_value = 1.0
        return q

    def curves(owner, name):
        act = bpy.data.actions.new(name); slot = act.slots.new(owner.id_type, name); owner.animation_data_create(); owner.animation_data.action = act; owner.animation_data.action_slot = slot
        return act.layers.new('Layer').strips.new(type='KEYFRAME').channelbag(slot, ensure=True).fcurves

    def key(fc, way, i, frames, y, tol, step=False):
        """A curve through y at those frames (from 0), with no more keys than it takes."""
        nonlocal keys
        if step: k = np.flatnonzero(np.r_[True, y[1:] != y[:-1]])
        else: k = thin(y, tol)
        if len(k) == 2 and abs(y[k[0]] - y[k[1]]) <= tol: k = k[:1]
        c = fc.new(way, index=i); c.keyframe_points.add(len(k)); at = np.stack([frames[k] + 1.0, np.round(y[k], 4)], 1).astype(np.float32).ravel()
        for its in ('co', 'handle_left', 'handle_right'): c.keyframe_points.foreach_set(its, at)
        c.keyframe_points.foreach_set('interpolation', np.full(len(k), 0 if step else 1, np.int32)); keys += len(k)

    for name, shape, on, bent, rows in rec.parts:
        model, _, short = name.partition('.'); c, faces = rec.shapes[shape]
        if model not in homes: homes[model] = bpy.data.collections.new(model); scene.collection.children.link(homes[model])
        _, first, same = np.unique(np.round(c[:, :3], 4), axis=0, return_index=True, return_inverse=True); same = same.ravel(); tri = same[faces]  # (the game's corners are split where a colour or a normal changes)
        whole = (tri[:, 0] != tri[:, 1]) & (tri[:, 1] != tri[:, 2]) & (tri[:, 0] != tri[:, 2]); tri = tri[whole]; faces = faces[whole]
        me = bpy.data.meshes.new(short); ob = bpy.data.objects.new(short, me); homes[model].objects.link(ob); ob.rotation_mode = 'QUATERNION'
        soft = bent.any()
        if soft:
            x = np.stack([r[first] if b else c[first, :3] @ r[:3] + r[3] for r, b in zip(rows, bent)]); rest, offs, mix, mean, most = mixed(x); worst.append((short, len(offs), mean, most))
        else: rest = c[first, :3]
        me.from_pydata(rest.tolist(), [], tri.tolist()); look = [(round(float(a[6]), 2), round(float(a[7]), 1), bool(a[8] > 0.5)) for a in c[faces[:, 0]]]; kinds = list(dict.fromkeys(look))
        for a in kinds: me.materials.append(material((0, 0, 0, a[0]), a[1], a[2]))
        me.polygons.foreach_set('material_index', [kinds.index(a) for a in look]); me.polygons.foreach_set('use_smooth', [True] * len(tri))
        rgb = np.ones((faces.size, 4), np.float32); rgb[:, :3] = np.clip(c[faces.ravel(), 3:6], 0, 1)
        me.color_attributes.new('Colour', 'BYTE_COLOR', 'CORNER').data.foreach_set('color_srgb', rgb.ravel()); me.color_attributes.active_color_name = 'Colour'
        me.update()
        if soft:
            ob.shape_key_add(name='rest', from_mix=False); fc = curves(me.shape_keys, name + ' shape')
            for i, o in enumerate(offs):
                sk = ob.shape_key_add(name='shape %d' % (i + 1), from_mix=False); sk.data.foreach_set('co', (rest + o).astype(np.float32).ravel()); sk.slider_min = -1; sk.slider_max = 1
                key(fc, 'key_blocks["%s"].value' % sk.name, 0, on, mix[:, i], 0.03 / max(0.03, float(np.linalg.norm(o, axis=1).max())))
            fc = None
        else:
            me.set_sharp_from_angle(angle=0.66); loc, rot, size = places(rows); fc = curves(ob, name)
            for i in range(3): key(fc, 'location', i, on, loc[:, i], 0.02)
            for i in range(4): key(fc, 'rotation_quaternion', i, on, rot[:, i], 0.0006)
            for i in range(3): key(fc, 'scale', i, on, size[:, i], 0.002)
        if len(on) < rec.frames:  # shown only in some
            gone = np.ones(rec.frames); gone[on] = 0; fc = fc or curves(ob, name)
            for way in ('hide_viewport', 'hide_render'): key(fc, way, 0, np.arange(rec.frames), gone, 0, True)

    text = bpy.data.texts.new('Read me')
    text.write(NOTE % (boss, FPS, '\n'.join('  %-14s %5d to %d' % (n, a + 1, b + 1) for n, a, b in rec.clips), boss, boss.lower(), '\n'.join(blend_file.stamps(boss))))
    for screen in bpy.data.screens:
        for area in screen.areas:
            for space in area.spaces:
                if space.type == 'VIEW_3D':
                    space.shading.type = 'SOLID'; space.shading.color_type = 'VERTEX'; space.clip_end = 5000; space.region_3d.view_location = (0, 0, 25); space.region_3d.view_distance = 190
    scene.frame_set(1); os.makedirs(os.path.dirname(out), exist_ok=True)
    bpy.context.preferences.filepaths.save_version = 0; bpy.ops.wm.save_as_mainfile(filepath=out, compress=True, copy=True)
    print('  %s: %d KB, %d clips, %d parts, %d keys%s' % (os.path.relpath(out), os.path.getsize(out) // 1024, len(rec.clips), len(rec.parts), keys,
          ''.join('; %s in %d shapes, off by %.2f (%.1f at most)' % q for q in worst)))


if __name__ == '__main__':
    for p in sys.argv[1:]: make(p)
