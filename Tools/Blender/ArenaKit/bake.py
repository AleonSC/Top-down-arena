"""Takes the pieces of an arena kit for the game's 3D view (Assets/Scripts/Game/Views/Arena/): each built on its own, seen straight on with its own
relief, dirt and soft shade, all on one picture. A kit's script (cellblock.py, comb.py) says how each is built and calls kit().
Settings:  ONLY=door0,slab1  just those, nothing written     SHEET=<file.png>  the picture to look at     SPP  samples (48)     JOBS  at once (4)
File: "KIT1"; the picture's size; a count, each piece: name (a length byte, ASCII), its place in the picture x y w h (shorts, from the top left), its middle
colour r g b (bytes), its kind (PICTURE; PAINT, the picture is how much of it there is; CUT, cut out: how much is below it, by the height of the
piece named "cut"); then the picture (a length and a JPEG)."""
import io, math, os, struct, subprocess, sys, tempfile
HERE = os.path.dirname(os.path.abspath(__file__))
sys.path[:0] = [os.path.join(HERE, '..', 'ArenaMockup'), os.path.join(HERE, '..', 'Desk')]
import bpy
bpy.ops.wm.read_factory_settings(use_empty=True)
import numpy as np
from PIL import Image
from mathutils import Matrix, Vector
from solids import B, U, W

E = os.environ.get
PX, EDGE, WIDE = 4, 8, 2048    # pixels a unit, what each piece carries on past its edge, the picture's width
M = 72.                        # a panel and a slab, in the game's units
PICTURE, PAINT, CUT = 0, 1, 2
S = bpy.context.scene
FACES = []                     # each wall material's dial (rounded): turned a little for another panel, its ends stay the same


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
    """Soft daylight from the upper left, so a white board comes out just short of white: the place's own light is the game's to add."""
    o = bpy.data.objects.get('Sun')
    if o is None:
        d = bpy.data.lights.new('Sun', 'SUN')
        d.energy, d.angle, d.color = 2.3, math.radians(14), (1., .985, .96)
        o = bpy.data.objects.new('Sun', d)
        S.collection.objects.link(o)
        w = bpy.data.worlds.new('Sky')
        S.world = w
        w.use_nodes = True
        b = next(n for n in w.node_tree.nodes if n.type == 'BACKGROUND')
        b.inputs[0].default_value, b.inputs[1].default_value = (.86, .93, 1., 1), .62
    o.matrix_world = Vector(way).to_track_quat('-Z', 'Y').to_matrix().to_4x4()


# --- materials that repeat ------------------------------------------------------------------------------------------------------------------

def rounded(m, period, flat):
    """Makes a material's noises repeat every `period` units: looked up round a circle that long instead of along a line. On a wall (not `flat`)
    only along it, each circle through the same place, so all panels are alike at their ends; on the floor both ways (in four dimensions)."""
    t = m.node_tree
    r = period * U / (2 * math.pi)

    def do(op, a, b=None):
        n = t.nodes.new('ShaderNodeMath')
        n.operation = op
        for i, v in enumerate((a, b)):
            if isinstance(v, (int, float)):
                n.inputs[i].default_value = v
            elif v is not None:
                t.links.new(v, n.inputs[i])
        return n.outputs[0]
    xyz, join = t.nodes.new('ShaderNodeSeparateXYZ'), t.nodes.new('ShaderNodeCombineXYZ')
    where = next(n for n in t.nodes if n.type == 'TEX_COORD')
    t.links.new(where.outputs['Object'], xyz.inputs[0])
    a = do('DIVIDE', xyz.outputs[0], r)
    w = None
    if flat:
        b = do('DIVIDE', xyz.outputs[1], r)
        parts = [do('MULTIPLY', do('SINE', a), r), do('MULTIPLY', do('COSINE', a), r), do('MULTIPLY', do('SINE', b), r)]
        w = do('MULTIPLY', do('COSINE', b), r)
    else:
        dial = t.nodes.new('ShaderNodeValue')
        FACES.append(dial.outputs[0])
        a1, a0 = do('ADD', a, dial.outputs[0]), dial.outputs[0]
        parts = [do('MULTIPLY', do('SUBTRACT', do('SINE', a1), do('SINE', a0)), r), do('MULTIPLY', do('SUBTRACT', do('COSINE', a1), do('COSINE', a0)), r), do('ADD', xyz.outputs[2], xyz.outputs[1])]
    for i, v in enumerate(parts):
        t.links.new(v, join.inputs[i])
    for n in [n for n in t.nodes if n.type == 'TEX_NOISE']:
        if w is not None:
            n.noise_dimensions = '4D'
            t.links.new(w, n.inputs['W'])
        t.links.new(join.outputs[0], n.inputs['Vector'])
    return m


# --- taking them ----------------------------------------------------------------------------------------------------------------------------

def bake(name, piece):
    """The piece's picture; a cut-out's, and how much of it there is under it."""
    build, w, h, px, kind = piece
    for o in list(bpy.data.objects):
        if o.name not in ('Eye', 'Sun'):
            bpy.data.objects.remove(o, do_unlink=True)
    aim = build()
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
    S.world.node_tree.nodes['Background'].inputs[1].default_value = 0. if kind == PAINT else .62
    bpy.data.objects['Sun'].hide_render = kind == PAINT
    r.image_settings.file_format = 'PNG'
    r.image_settings.color_mode = 'RGBA' if kind == CUT else 'RGB'
    r.film_transparent = kind == CUT
    p = os.path.join(tempfile.gettempdir(), 'kit_%d.png' % os.getpid())
    r.filepath = p
    bpy.ops.render.render(write_still=True)
    a = np.asarray(Image.open(p).convert('RGBA' if kind == CUT else 'RGB')).copy()
    os.remove(p)
    return a if kind != CUT else np.concatenate((spread(a), a[..., 3:].repeat(3, 2)))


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
    return made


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


def kit(pieces, out):
    """pieces: {name: (how it's built, a function that builds it and gives back the one that sets the camera; w, h in units; pixels a unit; its kind)}."""
    only = E('ONLY')
    names = [n for n in pieces if not only or n in only.split(',')]
    jobs = min(int(E('JOBS', '4')), len(names)) if not E('PART') else 1
    made = many(pieces, names, jobs) if jobs > 1 else {n: bake(n, pieces[n]) for n in names}
    if E('PART'):
        np.savez(E('PART'), **made)
        return
    # the cut-outs first, and right under them all how much of each there is
    cuts, end = packed(names, made, 0, {n: made[n].shape[0] // 2 for n in names if pieces[n][4] == CUT})
    place, tall = packed(names, made, 2 * end, {n: made[n].shape[0] for n in names if pieces[n][4] != CUT})
    place.update(cuts)
    tall = -(-tall // 256) * 256
    sheet = np.zeros((tall, WIDE, 3), np.uint8)
    for n, (x, y) in place.items():
        a = made[n]
        for part, at in ((a[:len(a) // 2], y), (a[len(a) // 2:], y + end)) if n in cuts else ((a, y),):
            sheet[at:at + len(part), x:x + part.shape[1]] = part
    print(len(names), 'pieces,', WIDE, 'x', tall)
    if E('SHEET'):
        Image.fromarray(sheet).save(E('SHEET'))
    if only:
        return
    jpg = io.BytesIO()
    Image.fromarray(sheet).save(jpg, 'JPEG', quality=92, subsampling=0, optimize=True)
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
        b.append(say(n, place[n][0] + EDGE, place[n][1] + EDGE, a.shape[1], a.shape[0], mid, pieces[n][4]))
    b += [struct.pack('<i', len(jpg.getvalue())), jpg.getvalue()]
    os.makedirs(os.path.dirname(out), exist_ok=True)
    open(out, 'wb').write(b''.join(b))
    print(out, len(b''.join(b)) // 1024, 'KB')


def file(name):
    """Where a kit goes: the script's own argument, or the game's folder."""
    return sys.argv[1] if len(sys.argv) > 1 else os.path.join(HERE, '..', '..', '..', 'Assets', 'Resources', 'Arena', name + '.bytes')
