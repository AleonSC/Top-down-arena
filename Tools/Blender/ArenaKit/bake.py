"""Takes the pieces of an arena kit for the game's 3D view (Assets/Scripts/Game/Views/Arena/): each built on its own, seen straight on with its own
relief, dirt and soft shade, all on one picture. A kit's script (cellblock.py, comb.py, ...) says how each is built and calls kit(); one that
paints its pictures itself (horizon.py) gives them with their margin.
Settings:  ONLY=door0,slab1  just those, nothing written     FROM=<kit file>  with ONLY: the rest as they are in there, and the kit written     SHEET=<file.png>  the picture to look at (and <file>-relief.png)     BLENDONLY=1  only its .blend again, nothing baked     SPP  samples (48)     JOBS  at once (4)
File: "KIT1"; the picture's size; a count, each piece: name (a length byte, ASCII), its place in the picture x y w h (shorts, from the top left), its middle
colour r g b (bytes), its kind (PICTURE; PAINT, the picture is how much of it there is; CUT, cut out: how much is below it, by the height of the
piece named "cut"); then the picture (a length and a JPEG), and its relief the same way, half as big: which way each place faces (red: right, green: up, a
half: straight out) and how bright it is under a hard moon against the soft light of the picture (blue, a half: the same); a kit that's all painted has none."""
import io, math, os, struct, subprocess, sys, tempfile
HERE = os.path.dirname(os.path.abspath(__file__))
sys.path[:0] = [os.path.join(HERE, '..', 'ArenaMockup'), os.path.join(HERE, '..', 'Desk'), os.path.join(HERE, '..')]
import OpenEXR
import bpy
bpy.ops.wm.read_factory_settings(use_empty=True)
import numpy as np
from PIL import Image
from mathutils import Matrix, Vector
from solids import B, U, W

E = os.environ.get
PX, EDGE, WIDE = 4, 8, 2048    # pixels a unit, what each piece carries on past its edge, the picture's width
HALF = 2                       # pixels of the picture to one of its relief, each way
SOFT, HARD = (2.3, .62, 14.), (4.3, .12, 2.5)  # the picture's light and the relief's moon: the sun's strength, the sky's, how wide the sun is
BLUISH = .919                  # how bright the sky's colour is
M = 72.                        # a panel and a slab, in the game's units
PICTURE, PAINT, CUT, LIT = 0, 1, 2, 3  # LIT: only what shines by itself, and what it throws on the rest; in the file a cut-out, as much of it as it shines
S = bpy.context.scene


# --- where from -----------------------------------------------------------------------------------------------------------------------------

def look(at, way, up):
    cam = bpy.data.objects.get('Eye')
    if cam is None:
        cam = bpy.data.objects.new('Eye', bpy.data.cameras.new('Eye'))
        S.collection.objects.link(cam)
        S.camera = cam
        cam.data.type = 'ORTHO'
        cam.data.clip_end = 100.
    z = -Vector(way).normalized()
    x = Vector(up).cross(z).normalized()
    cam.matrix_world = Matrix.Translation(at) @ Matrix((x, z.cross(x), z)).transposed().to_4x4()
    return cam


def front(e, s, z, w, h):
    look(e.at(s, 60, z), -e.n.to_3d(), (0, 0, 1))
    light((.55, 1., -.8) if w > 20 else (.3, 1., -.5))


def above(x, y, w, h):
    look(W(x, y, 60), (0, 0, -1), (0, 1, 0))
    light((.5, .35, -1.1))


def light(way):
    """Soft daylight from the upper left, so a white board comes out just short of white: the place's own light is the game's to add (relief: a hard
    moon from the same place, for how dark a place is that it doesn't reach)."""
    o = bpy.data.objects.get('Sun')
    if o is None:
        d = bpy.data.lights.new('Sun', 'SUN')
        d.color = 1., .985, .96
        o = bpy.data.objects.new('Sun', d)
        S.collection.objects.link(o)
        w = bpy.data.worlds.new('Sky')
        S.world = w
        w.use_nodes = True
        b = next(n for n in w.node_tree.nodes if n.type == 'BACKGROUND')
        b.inputs[0].default_value = .86, .93, 1., 1
    shine(SOFT)
    o.matrix_world = Vector(way).to_track_quat('-Z', 'Y').to_matrix().to_4x4()


def shine(how):
    o = bpy.data.objects['Sun']
    o.data.energy, o.data.angle = how[0], math.radians(how[2])
    S.world.node_tree.nodes['Background'].inputs[1].default_value = how[1]


# --- taking them ----------------------------------------------------------------------------------------------------------------------------

def bake(name, piece):
    """The piece's picture; a cut-out's, and how much of it there is under it."""
    build, w, h, px, kind = piece
    for o in list(bpy.data.objects):
        if o.name not in ('Eye', 'Sun'):
            bpy.data.objects.remove(o, do_unlink=True)
    aim = build()
    if isinstance(aim, np.ndarray):
        return aim, np.full((*aim.shape[:2], 3), 128, np.uint8)  # (painted, not modelled: horizon.py)
    B.done(name)
    aim()
    r = S.render
    r.engine = 'CYCLES'
    r.resolution_x, r.resolution_y, r.resolution_percentage = round(w * px) + 2 * EDGE, round(h * px) + 2 * EDGE, 100
    S.camera.data.ortho_scale = max(r.resolution_x, r.resolution_y) / px * U
    c = S.cycles
    c.device, c.samples, c.use_denoising, c.denoiser = 'CPU', int(E('SPP', '48')), True, 'OPENIMAGEDENOISE'
    c.max_bounces, c.diffuse_bounces, c.glossy_bounces, c.transparent_max_bounces = 4, 2, 1, 8
    S.view_settings.view_transform = 'Standard'
    if kind in (PAINT, LIT):
        S.world.node_tree.nodes['Background'].inputs[1].default_value = 0.
    bpy.data.objects['Sun'].hide_render = kind in (PAINT, LIT)
    r.image_settings.file_format = 'PNG'
    r.image_settings.color_mode = 'RGBA' if kind == CUT else 'RGB'
    r.film_transparent = kind == CUT
    p = os.path.join(tempfile.gettempdir(), 'kit_%d.png' % os.getpid())
    r.filepath = p
    v = bpy.context.view_layer
    v.use_pass_normal = v.use_pass_diffuse_color = v.use_pass_glossy_color = True
    bpy.ops.render.render(write_still=True)
    a = np.asarray(Image.open(p).convert('RGBA' if kind == CUT else 'RGB')).copy()
    os.remove(p)
    bumps = relief(a) if kind in (PICTURE, CUT) else np.full((*a.shape[:2], 3), 128, np.uint8)
    if kind == LIT:
        k = a.max(2, keepdims=True)
        a = np.concatenate((np.clip(a / np.maximum(k, 1) * 255., 0, 255).round().astype(np.uint8), k), 2)
    if kind in (CUT, LIT):
        bumps = np.concatenate((spread(np.concatenate((bumps, a[..., 3:]), 2)), np.zeros_like(bumps)))
        a = np.concatenate((spread(a), a[..., 3:].repeat(3, 2)))
    return a, bumps


def layers():
    """What was just rendered, before it became a picture: its colours, which way each place faces, and its own colour as far as it's dull and as far as it shines."""
    p = os.path.join(tempfile.gettempdir(), 'kit_%d.exr' % os.getpid())
    f = S.render.image_settings
    was = f.color_mode
    f.media_type = 'MULTI_LAYER_IMAGE'
    f.color_depth = '32'
    bpy.data.images['Render Result'].save_render(p, scene=S)
    f.media_type = 'IMAGE'
    f.file_format, f.color_mode, f.color_depth = 'PNG', was, '8'
    with OpenEXR.File(p, separate_channels=True) as x:
        c = {n.split('.', 1)[1]: v.pixels for part in x.parts for n, v in part.channels.items()}
    os.remove(p)
    return [np.stack([c[k + '.' + z] for z in of], 2) for k, of in (('Combined', 'RGBA'), ('Normal', 'XYZ'), ('Diffuse Color', 'RGB'), ('Glossy Color', 'RGB'))]


def relief(a):
    """Which way each place of the piece just rendered faces, and how bright it is under a hard moon against the picture's soft light."""
    soft, faces, dull, shiny = layers()
    c = S.cycles
    c.samples = max(4, c.samples // 2)
    shine(HARD)
    bpy.ops.render.render()
    hard = layers()[0]
    shine(SOFT)
    there = np.maximum(soft[..., 3:], 1e-3)
    m = S.camera.matrix_world.to_3x3()
    x, out = m.col[0].copy(), m.col[2].copy()
    if abs(out.z) < .9:  # (a wall, maybe seen a little from above: up is up)
        out = Vector((out.x, out.y, 0)).normalized()
    up = out.cross(x)
    n = faces / there @ np.array((x, up, out), np.float32).T
    n /= np.maximum(np.linalg.norm(n, axis=2, keepdims=True), 1e-3)
    see = lambda v: np.where(v < .0031308, v * 12.92, 1.055 * np.maximum(v, .0031308) ** (1 / 2.4) - .055)  # (as the picture is: the game multiplies those)
    lum = lambda v: np.clip(v[..., :3] / there @ np.array((.2126, .7152, .0722), np.float32), 0, 4)
    way = -bpy.data.objects['Sun'].matrix_world.to_3x3().col[2]
    flat = [k[0] * max(.05, -way.dot(m.col[2])) / math.pi + k[1] * BLUISH for k in (HARD, SOFT)]  # (straight on, a white one)
    k = (see(lum(hard)) + .01) / (see(lum(soft)) + .01) * (flat[1] / flat[0]) ** (1 / 2.2)
    # metal has next to nothing to mirror under a moon alone, and would go black: it's as bright as the way it faces says
    turn = np.maximum(0, n @ np.array([-way.dot(v) for v in (x, up, out)], np.float32))
    by = [s[0] * turn / math.pi + s[1] * BLUISH for s in (HARD, SOFT)]
    metal = np.clip((lum(shiny) / np.maximum(lum(shiny) + lum(dull), 1e-3) - .3) / .4, 0, 1)
    k += (see(by[0]) / see(by[1]) * (flat[1] / flat[0]) ** (1 / 2.2) - k) * metal
    return np.clip(np.dstack((n[..., :2] * 127 + 128, k * 128)), 0, 255).round().astype(np.uint8)


def near(v, r):
    """The mean of what's within r pixels, across and down."""
    for ax in (0, 1):
        t = np.cumsum(np.pad(v, [(r + 1, r) if i == ax else (0, 0) for i in range(3)]), ax, np.float64)
        n = t.shape[ax]
        v = (np.take(t, range(2 * r + 1, n), ax) - np.take(t, range(n - 2 * r - 1), ax)) / (2 * r + 1)
    return v


def spread(a):
    """A cut-out's colours carried on past its edge, so it has no dark rim."""
    k = a[..., 3:].astype(np.float32) / 255
    rgb, sure = a[..., :3].astype(np.float32), np.clip(k * 4 - 1, 0, 1)
    out, have = rgb * sure, sure
    for r in (1, 2, 4, 8, 16, 64):
        c, n = near(rgb * sure, r), near(sure, r)
        add = (1 - have) * np.clip(n * 20, 0, 1)
        out, have = out + add * c / np.maximum(n, 1e-4), have + add
    return np.clip(out + (1 - have) * 128, 0, 255).round().astype(np.uint8)


def many(pieces, names, jobs):
    """The pieces' pictures, made by a few of this script at once."""
    with tempfile.TemporaryDirectory() as d:
        runs = [(names[k::jobs], os.path.join(d, '%d.npz' % k)) for k in range(jobs)]
        going = [subprocess.Popen([sys.executable] + sys.argv, env=dict(os.environ, ONLY=','.join(n), PART=p), stdout=subprocess.DEVNULL) for n, p in runs if n]
        if any([g.wait() for g in going]):
            sys.exit('a part of it failed')
        made = {}
        for n, p in runs:
            if n:
                made.update(np.load(p))
    return {n: (made[n], made[n + '~']) for n in names}


def taken(path, pieces, but):
    """A finished kit's pieces and their relief, as bake() gives them, all but those named."""
    b = open(path, 'rb').read()
    w, h, n = struct.unpack_from('<3i', b, 4)
    at, place, end, sheets = 16, {}, 0, []
    for _ in range(n):
        name = b[at + 1:at + 1 + b[at]].decode('ascii')
        x, y, pw, ph = struct.unpack_from('<4h', b, at + 1 + b[at])
        at += 13 + b[at]
        if name == 'cut':
            end = ph
        elif name in pieces and name not in but:
            place[name] = x - EDGE, y - EDGE, pw + 2 * EDGE, ph + 2 * EDGE
    while at < len(b):
        size, = struct.unpack_from('<i', b, at)
        sheets.append(np.asarray(Image.open(io.BytesIO(b[at + 4:at + 4 + size])).convert('RGB').resize((w, h), Image.NEAREST)))
        at += 4 + size
    if len(sheets) < 2:
        sheets.append(np.full((h, w, 3), 128, np.uint8))
    cut = lambda a, x, y, pw, ph, two: np.concatenate((a[y:y + ph, x:x + pw], a[y + end:y + end + ph, x:x + pw])) if two else a[y:y + ph, x:x + pw]
    return {k: tuple(cut(a, *v, pieces[k][4] in (CUT, LIT)) for a in sheets) for k, v in place.items()}


def packed(names, made, y, kinds):
    """Each piece's place in the picture from `y` down, tall ones first, each as high up as it fits; and where they end."""
    top, place = np.full(WIDE, y), {}  # (how far down each column of the picture is taken)
    for n in sorted((n for n in names if n in kinds), key=lambda n: (-kinds[n], -made[n].shape[1], names.index(n))):
        w, h = made[n].shape[1], kinds[n]
        down = [top[x:x + w].max() for x in range(0, WIDE - w + 1, 2)]
        k = int(np.argmin(down))
        place[n] = (2 * k, int(down[k]))
        top[2 * k:2 * k + w] = down[k] + h
    return place, int(top.max())


def shelf(pieces, out):
    """The kit's pieces as they are modelled, as a .blend to open and look at (../blend_file.py): each in a collection of its own, standing as in the
    arena (a wall's upright, the floor's flat) in rows, next to nothing of it baked. One that's painted, not modelled, is a picture on a board."""
    import blend_file
    path = blend_file.target(out)
    if path is None:
        return
    for o in list(bpy.data.objects):
        bpy.data.objects.remove(o, do_unlink=True)
    home = bpy.data.collections.new(os.path.splitext(os.path.basename(out))[0])
    S.collection.children.link(home)
    gap, wide, x, y, deep = 14 * U, 1500 * U, 0., 0., 0.
    for name, (build, w, h, px, kind) in pieces.items():
        aim = build()
        if isinstance(aim, np.ndarray):
            board(name, aim, w * U, h * U, kind)
            turn = Matrix()
        else:
            B.done(name)
            aim()
            right = S.camera.matrix_world.col[0]
            turn = Matrix.Rotation(-math.atan2(right.y, right.x), 4, 'Z')  # (what the kit's camera sees from in front is seen from the front here)
        its = [o for o in S.collection.objects if o.name not in ('Eye', 'Sun')]
        bpy.context.view_layer.update()
        far = [turn @ o.matrix_world @ Vector(c) for o in its if o.type in ('MESH', 'FONT', 'CURVE') for c in o.bound_box]
        lo, hi = (Vector([f(v[i] for v in far) for i in range(3)]) for f in (min, max))
        c = bpy.data.collections.new(name)
        home.children.link(c)
        stand = bpy.data.objects.new(name + ' place', None)
        stand.empty_display_size = .2
        c.objects.link(stand)
        for o in its:
            for k in list(o.users_collection):
                k.objects.unlink(o)
            c.objects.link(o)
            o.parent = stand
        if x and x + hi.x - lo.x > wide:
            x, y, deep = 0., y - deep - gap, 0.
        stand.matrix_world = Matrix.Translation((x - lo.x, y - hi.y, -lo.z)) @ turn
        # (what stands hides what's behind it, seen from in front and above: as much room as it's tall)
        x, deep = x + hi.x - lo.x + gap, max(deep, hi.y - lo.y + min(hi.z - lo.z, 80 * U))
    look(Vector((wide / 2, y / 2 - 20., 20.)), (0, 1, -1), (0, 0, 1))
    light((.55, 1., -1.1))
    for space in (v for screen in bpy.data.screens for area in screen.areas for v in area.spaces if v.type == 'VIEW_3D'):
        space.shading.type, space.clip_end = 'MATERIAL', 1000.
        space.region_3d.view_location, space.region_3d.view_distance = (wide / 2, y / 2, 0.), wide * 1.2
    blend_file.close(path, out, 'ArenaKit/' + os.path.basename(sys.argv[0]), blend_file.ARENA)


def board(name, a, w, h, kind):
    """A painted piece: its picture on a flat board, lit by itself; a cut-out's or a paint's with how much of it there is."""
    me = bpy.data.meshes.new(name)
    me.from_pydata([(-w / 2, -h / 2, 0), (w / 2, -h / 2, 0), (w / 2, h / 2, 0), (-w / 2, h / 2, 0)], [], [(0, 1, 2, 3)])
    me.uv_layers.new(name='UV').data.foreach_set('uv', [0, 0, 1, 0, 1, 1, 0, 1])
    half = len(a) // 2 if kind in (CUT, LIT) else 0
    pic, much = (a[:half], a[half:]) if half else (np.full_like(a, 255), a) if kind == PAINT else (a, np.full_like(a, 255))
    pic, k = (v[EDGE:-EDGE, EDGE:-EDGE].astype(np.float32) / 255 for v in (pic[..., :3], much[..., :1]))
    i = bpy.data.images.new(name, pic.shape[1], pic.shape[0], alpha=True)
    i.pixels.foreach_set(np.concatenate((pic, k), 2)[::-1].ravel())
    i.pack()
    m = bpy.data.materials.new(name)
    m.use_nodes = True
    t = m.node_tree
    face = next(n for n in t.nodes if n.type == 'BSDF_PRINCIPLED')
    tex = t.nodes.new('ShaderNodeTexImage')
    tex.image = i
    tex.location = -400, 200
    face.inputs['Base Color'].default_value = 0, 0, 0, 1
    face.inputs['Emission Strength'].default_value = 1.
    t.links.new(tex.outputs['Color'], face.inputs['Emission Color'])
    t.links.new(tex.outputs['Alpha'], face.inputs['Alpha'])
    me.materials.append(m)
    S.collection.objects.link(bpy.data.objects.new(name, me))


def kit(pieces, out):
    """pieces: {name: (how it's built, a function that builds it and gives back the one that sets the camera; w, h in units; pixels a unit; its kind)}."""
    if E('BLENDONLY'):
        return shelf(pieces, out)
    only = E('ONLY')
    names = [n for n in pieces if not only or n in only.split(',')]
    jobs = min(int(E('JOBS', '4')), len(names)) if not E('PART') else 1
    made = many(pieces, names, jobs) if jobs > 1 else {n: bake(n, pieces[n]) for n in names}
    if E('PART'):
        np.savez(E('PART'), **{n: v[0] for n, v in made.items()}, **{n + '~': v[1] for n, v in made.items()})
        return
    if only and E('FROM'):
        made.update(taken(E('FROM'), pieces, names))
        only, names = None, [n for n in pieces if n in made]
    made, bumps = {n: v[0] for n, v in made.items()}, {n: v[1] for n, v in made.items()}
    # the cut-outs first, and right under them all how much of each there is
    cuts, end = packed(names, made, 0, {n: made[n].shape[0] // 2 for n in names if pieces[n][4] in (CUT, LIT)})
    place, tall = packed(names, made, 2 * end, {n: made[n].shape[0] for n in names if pieces[n][4] not in (CUT, LIT)})
    place.update(cuts)
    tall = -(-tall // 256) * 256
    sheet, under = (np.zeros((tall, WIDE, 3), np.uint8) for _ in range(2))
    for n, (x, y) in place.items():
        for a, to in ((made[n], sheet), (bumps[n], under)):
            for part, at in ((a[:len(a) // 2], y), (a[len(a) // 2:], y + end)) if n in cuts else ((a, y),):
                to[at:at + len(part), x:x + part.shape[1]] = part
    under = under.reshape(tall // HALF, HALF, WIDE // HALF, HALF, 3).astype(np.float32).mean((1, 3)).round().astype(np.uint8)
    print(len(names), 'pieces,', WIDE, 'x', tall)
    if E('SHEET'):
        Image.fromarray(sheet).save(E('SHEET'))
        Image.fromarray(under).save(os.path.splitext(E('SHEET'))[0] + '-relief.png')
    if only:
        return
    say = lambda n, x, y, w, h, mid, kind: struct.pack('B', len(n)) + n.encode('ascii') + struct.pack('<4h4B', x, y, w, h, *mid, kind)
    b = [b'KIT1', struct.pack('<3i', WIDE, tall, len(names) + bool(cuts))]
    if cuts:
        b.append(say('cut', 0, 0, 0, end, (0, 0, 0), PICTURE))
    for n in names:
        a, how = made[n], None
        if n in cuts:
            a, how = a[:len(a) // 2], a[len(a) // 2:][EDGE:-EDGE, EDGE:-EDGE, 0].reshape(-1) + 1e-3
        a = a[EDGE:-EDGE, EDGE:-EDGE]
        mid = np.average(a.reshape(-1, 3), 0, how).round().astype(int)
        b.append(say(n, place[n][0] + EDGE, place[n][1] + EDGE, a.shape[1], a.shape[0], mid, min(pieces[n][4], CUT)))
    for a, q in ((sheet, 92), (under, 90)) if any((v != 128).any() for v in bumps.values()) else ((sheet, 92),):
        jpg = io.BytesIO()
        Image.fromarray(a).save(jpg, 'JPEG', quality=q, subsampling=0, optimize=True)
        b += [struct.pack('<i', len(jpg.getvalue())), jpg.getvalue()]
    os.makedirs(os.path.dirname(out), exist_ok=True)
    open(out, 'wb').write(b''.join(b))
    print(out, len(b''.join(b)) // 1024, 'KB')
    shelf(pieces, out)


def file(name):
    """Where a kit goes: the script's own argument, or the game's folder."""
    return sys.argv[1] if len(sys.argv) > 1 else os.path.join(HERE, '..', '..', '..', 'Assets', 'Resources', 'Arena', name + '.bytes')
