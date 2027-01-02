"""Each model's own .blend, to open and look at in Blender: Tools/Blender/Models/<Name>.blend (Docs/BlenderModels.md "The .blend files").
`Model.save` (warden_kit.py) calls `keep` whenever a script writes a model into Assets/Resources/Models, so the two are always made together.

  python3 Tools/Blender/blend_file.py      checks that every model has its .blend, made with the very file the game has (CI; needs the `zstd` command)

The script stays the original: building the model again replaces the .blend, and what was changed in it by hand."""
import hashlib, os, shutil, subprocess, sys
from concurrent.futures import ThreadPoolExecutor

HERE = os.path.dirname(os.path.abspath(__file__)); FOLDER = os.path.join(HERE, 'Models')
GAME = os.path.normpath(os.path.join(HERE, '../../Assets/Resources/Models')); STAMP = 'made with the game file '

NOTE = """%s, from Vector Sector: Arena.

Made by a script (Tools/Blender/%s) together with the file the game draws.
Building the model again replaces this .blend: a change made here by hand has to be brought into the script to last.

What stands together is in its place. The other parts are ones the game's poses place (arms, a weapon's moving pieces): they are set out beside it in
rows, each in its own frame. An object's location is only where it is set out: at 0, 0, 0 it is in the frame the game knows.
Only the finest level is here; the script makes the simpler ones drawn far off.

%s%s
"""


def target(path):
    """Where the .blend of the model written to `path` goes: none for a try-out in another folder or a QUICK one. BLENDS=<folder> puts them there, whatever `path` is."""
    if os.environ.get('QUICK'): return None
    folder = os.environ.get('BLENDS') or (FOLDER if os.path.dirname(os.path.abspath(path)) == GAME else None)
    return folder and os.path.join(os.path.abspath(folder), os.path.splitext(os.path.basename(path))[0] + '.blend')


def spots(boxes, stands):
    """Where each group is set out: {name: (x, y)}. `boxes`: {name: (low corner, high corner)}."""
    at = {n: (0.0, 0.0) for n in stands}; rest = [n for n in boxes if n not in at]
    lo = min([boxes[n][0][1] for n in at], default=0.0); size = sum((boxes[n][1][0] - boxes[n][0][0] + 4) * (boxes[n][1][1] - boxes[n][0][1] + 4) for n in rest)
    wide = max([(size * 1.6) ** 0.5] + [boxes[n][1][0] - boxes[n][0][0] for n in rest]); x = 0.0; y = lo - 8.0 if at else 0.0; deep = 0.0
    for n in rest:  # (rows along x, each below the last: nearer whoever looks from the front of the view)
        a, b = boxes[n]
        if x > 0 and x + b[0] - a[0] > wide: x = 0.0; y -= deep + 4.0; deep = 0.0
        at[n] = (x - a[0] - wide / 2, y - b[1]); x += b[0] - a[0] + 4.0; deep = max(deep, b[1] - a[1])
    return at


def keep(path, groups, near):
    """Saves `groups` ({name: [(Part, weight) a level]}) as a .blend beside the script. `near(name)`: what shades it as it stands (Model.save's)."""
    out = target(path)
    if out is None: return
    import bpy
    import numpy as np
    name = os.path.splitext(os.path.basename(path))[0]; parts = {g: lv[0] for g, lv in groups.items() if lv[0] is not None and len(lv[0][0].f)}
    stands = set()
    for g in parts:
        beside = [o for o in near(g) if o != g and o in parts]
        if beside: stands.update([g] + beside)
    if not stands and len(parts) == 1: stands = set(parts)
    at = spots({g: (p.v.min(0), p.v.max(0)) for g, (p, _) in parts.items()}, [g for g in parts if g in stands])

    for kind in (bpy.data.objects, bpy.data.meshes, bpy.data.materials, bpy.data.cameras, bpy.data.lights, bpy.data.texts):
        bpy.data.batch_remove(list(kind))  # (what Blender starts with, the model before, and what the modifiers left)
    for c in list(bpy.data.collections): bpy.data.collections.remove(c)
    def look(m): return (*(round(min(1.0, max(0.0, float(c))), 4) for c in m.rgb), round(m.gloss, 3), round(m.alpha, 3), m.glow)
    known = {}  # a colour by the name its script gives it
    for mod in list(sys.modules.values()):
        if os.path.dirname(os.path.abspath(getattr(mod, '__file__', None) or '/')) == HERE:
            for n, v in vars(mod).items():
                if n.isupper() and type(v).__name__ == 'Mat': known.setdefault(look(v), n)
    made = {}

    def material(m):
        if look(m) in made: return made[look(m)]
        rgb = look(m)[:3]; q = bpy.data.materials.new(known.get(look(m)) or '#%02x%02x%02x' % tuple(int(round(255 * c)) for c in rgb)); made[look(m)] = q
        q.diffuse_color = (*rgb, m.alpha); q.roughness = 1 - 0.8 * m.gloss; q.metallic = 0.0; q.use_nodes = True; tree = q.node_tree
        face = next(n for n in tree.nodes if n.type == 'BSDF_PRINCIPLED'); col = tree.nodes.new('ShaderNodeVertexColor'); col.layer_name = 'Colour'; col.location = (-300, 200)
        tree.links.new(col.outputs['Color'], face.inputs['Base Color']); face.inputs['Roughness'].default_value = 1 - 0.8 * m.gloss; face.inputs['Alpha'].default_value = m.alpha
        if m.glow: tree.links.new(col.outputs['Color'], face.inputs['Emission Color']); face.inputs['Emission Strength'].default_value = 1.0
        return q

    home = bpy.data.collections.new(name); bpy.context.scene.collection.children.link(home)
    for g, (p, weight) in parts.items():
        mats = list({look(m): m for m in p.m}.values()); slot = {look(m): i for i, m in enumerate(mats)}
        me = bpy.data.meshes.new(g); me.from_pydata([tuple(v) for v in p.v], [], p.f)
        for m in mats: me.materials.append(material(m))
        me.polygons.foreach_set('material_index', [slot[look(m)] for m in p.m]); me.polygons.foreach_set('use_smooth', [True] * len(p.f)); me.set_sharp_from_angle(angle=0.66)
        tones = {id(m): np.asarray(m.tone(p.v, np.array(m.rgb, float))) for m in {id(m): m for m in p.m}.values() if m.tone}; rgb = []
        for f, m in zip(p.f, p.m):
            for i in f:
                c = np.array(tones[id(m)][i] if m.tone else m.ramp(*p.v[i]) if m.ramp else m.rgb, float)[:3]
                rgb.append((*np.clip(c if p.t is None else c * p.t[i, :3], 0, 1), 1.0))
        me.color_attributes.new('Colour', 'BYTE_COLOR', 'CORNER').data.foreach_set('color_srgb', np.array(rgb, np.float32).ravel())
        me.color_attributes.active_color_name = 'Colour'; me.validate(); ob = bpy.data.objects.new(g, me); home.objects.link(ob); ob.location = (*at[g], 0.0)
        if weight is not None or p.t is not None and p.t[:, 3].any():  # how far each corner follows its group's bend
            bend = ob.vertex_groups.new(name='bend')
            for i, v in enumerate(p.v): bend.add([i], min(1.0, max(0.0, float(weight(*v) if weight is not None else p.t[i, 3]))), 'REPLACE')
    script = os.path.basename(sys.argv[0]); text = bpy.data.texts.new('Read me')
    text.write(NOTE % (name, script, STAMP, hashlib.sha256(open(path, 'rb').read()).hexdigest()))
    for screen in bpy.data.screens:
        for area in screen.areas:
            for space in area.spaces:
                if space.type == 'VIEW_3D':
                    space.shading.type = 'SOLID'; space.shading.color_type = 'VERTEX'; space.clip_end = 5000
                    lo = np.min([p.v.min(0) + [*at[g], 0] for g, (p, _) in parts.items()], 0); hi = np.max([p.v.max(0) + [*at[g], 0] for g, (p, _) in parts.items()], 0)
                    space.region_3d.view_location = (lo + hi) / 2; space.region_3d.view_distance = float(np.linalg.norm(hi - lo)) * 1.3
    bpy.ops.outliner.orphans_purge(do_recursive=True); os.makedirs(os.path.dirname(out), exist_ok=True)
    bpy.context.preferences.filepaths.save_version = 0; bpy.ops.wm.save_as_mainfile(filepath=out, compress=True, copy=True)
    print('  %s: %d KB' % (os.path.relpath(out), os.path.getsize(out) // 1024))


def check():
    """What's wrong, a line each."""
    def one(name):
        blend = os.path.join(FOLDER, name + '.blend')
        if not os.path.exists(blend): return '%s has no .blend' % name
        out = subprocess.run(['zstd', '-dcq', blend], capture_output=True)
        want = hashlib.sha256(open(os.path.join(GAME, name + '.bytes'), 'rb').read()).hexdigest()
        if out.returncode != 0: return '%s.blend can\'t be read: %s' % (name, out.stderr.decode().strip()[:120])
        return None if (STAMP + want).encode() in out.stdout else '%s.blend isn\'t from the model the game has' % name
    def is_model(f):
        with open(os.path.join(GAME, f), 'rb') as q: return q.read(4) == b'ABM1'  # (a boss's moves, WMV1 and 2, have none)
    models = sorted(f[:-6] for f in os.listdir(GAME) if f.endswith('.bytes') and is_model(f)); have = {f[:-6] for f in os.listdir(FOLDER) if f.endswith('.blend')} if os.path.isdir(FOLDER) else set()
    with ThreadPoolExecutor(4) as pool: bad = [b for b in pool.map(one, models) if b]
    return models, bad + ['%s.blend has no model in the game' % n for n in sorted(have - set(models))]


if __name__ == '__main__':
    if not shutil.which('zstd'): print("FAILED: the zstd command isn't installed, so nothing was checked: apt-get install -y zstd"); sys.exit(2)
    models, bad = check()
    for b in bad: print(b)
    print('.blend files: %d models, %s' % (len(models), 'OK' if not bad else '%d problems: build those models again (Tools/Blender/build.sh) and commit both files' % len(bad)))
    sys.exit(1 if bad else 0)
