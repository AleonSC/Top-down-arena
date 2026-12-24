"""The Warden's cellblock kit for the game's 3D view (Assets/Scripts/Game/Views/Arena/): concrete wall panels, cell doors, floor slabs, wall
tops, crate boards and stencilled lettering, each baked flat in Blender with its own relief, dirt and soft shade, all in one picture.
The game lays them by rule along whatever walls a map has, and adds the light that depends on the place (sides, lamps, corners).
Usage: ../.venv/bin/python cellblock.py [out file]     (../build.sh cellblock runs it; about 3 minutes)
  ONLY=door0,slab1  just those, as <SHEET>.png           SHEET=<file.png>  the picture to look at           SPP  samples (48)
File: "KIT1"; the picture's size; a count, each piece: name (a length byte, ASCII), its place in the picture x y w h (shorts, from the top left), its middle
colour r g b (bytes), 1 if it's paint (the picture is how much of it there is); then the picture (a length and a JPEG)."""
import io, math, os, struct, sys, tempfile
HERE = os.path.dirname(os.path.abspath(__file__))
sys.path[:0] = [os.path.join(HERE, '..', 'ArenaMockup'), os.path.join(HERE, '..', 'Desk')]
import bpy
bpy.ops.wm.read_factory_settings(use_empty=True)
import numpy as np
from PIL import Image
from kit import Mat, glow, lin
from materials import concrete, painted, stencil, text, wood
from mathutils import Matrix, Vector
from solids import Build, Edge, U, W, dice

E = os.environ.get
OUT = sys.argv[1] if len(sys.argv) > 1 else os.path.join(HERE, '..', '..', '..', 'Assets', 'Resources', 'Arena', 'Cellblock.bytes')
PX, EDGE, WIDE = 4, 8, 2048    # pixels a unit, what each piece carries on past its edge, the picture's width
M = 72.                        # a panel and a slab, in the game's units
S = bpy.context.scene
B = Build()

raw = concrete('Concrete', (.44, .44, .42), stain=.55)
dado = concrete('Painted concrete', (.17, .33, .345), stain=.45, rough=.6)
cope = concrete('Coping', (.52, .515, .49), stain=.55)
joint = Mat('Joint', (.05, .05, .052), .9).m
iron = painted('Iron', (.12, .125, .13), .5, .3, .14, (.36, .24, .16))
bare = Mat('Steel', (.55, .57, .6), .35, .6).m
steel = painted('Crate steel', (.33, .39, .41), .42, .35, .14, (.45, .32, .23))
door = painted('Door', (.27, .335, .35), .45, .25, .16, (.45, .32, .23))
orange, white = stencil('Orange band', (.95, .42, .08), .45), stencil('White stencil', (.84, .83, .78), .5)
inside, dim, lamp = glow('Cell light', (1., .66, .30), 1.5), Mat('Dark cell', (.03, .035, .045), .4).m, glow('Lamp', (1., .84, .58), 2.4)
slabs = [concrete('Slab', (.335, .345, .35), .0, .4, .8), concrete('Slab, paler', (.375, .38, .375), .0, .4, .8), concrete('Slab, darker', (.285, .295, .305), .0, .45, .76)]
boards = [wood('Pine', (.56, .39, .22)), wood('Pine, darker', (.45, .30, .165)), wood('Pine, paler', (.62, .45, .27))]
paint = Mat('Paint', (0, 0, 0), 1.)
paint.set('Emission Color', (1, 1, 1, 1)).set('Emission Strength', 1.)


def worn(wear):
    """Paint as light on black, worn like the mockup's stencils."""
    m = stencil('Paint %.2f' % wear, (0, 0, 0), wear)
    b = next(n for n in m.node_tree.nodes if n.type == 'BSDF_PRINCIPLED')
    b.inputs['Emission Color'].default_value, b.inputs['Emission Strength'].default_value = (1, 1, 1, 1), 1.
    return m


# --- the pieces: each builds round its own place, `k` (so no two share their dirt), and says what the camera takes ---------------------------

def wall(k):
    """Three panels' length of wall somewhere of its own; the middle one is the piece."""
    y = 450. + k * 260.
    return Edge(Vector((0., -y)), Vector((3 * M, -y)))


def shell(e, pick):
    """Foot, joints and coping along it, and each panel's own dressing."""
    B.on(joint, e, -4, 3 * M + 4, -9, -1.4, -2, 72)
    B.on(iron, e, -4, 3 * M + 4, -2, 1.1, -2, 5.6, .5)
    B.on(cope, e, -4, 3 * M + 4, -9, 2.4, 63.6, 73, 1.1)
    for q in range(3):
        pick(e, q * M)
    B.box(slabs[0], -40, -e.a.y - 20, -4, 3 * M + 40, -e.a.y + 120, 0)
    return lambda: front(e, 1.5 * M, M / 2, M, M)


def panel(k):
    def dress(e, s):
        B.on(dado, e, s + .4, s + M - .4, -1.4, 0, 5.8, 35.6, .6)
        B.on(raw, e, s + .4, s + M - .4, -1.4, 0, 35.9, 63.4, .6)
        B.on(orange, e, s + .6, s + M - .6, 0, .1, 34, 37.8)
        for u in (s + M * .25, s + M * .75):
            for z in (43, 57):
                B.lathe(joint, e.at(u, -.2, z), e.n.to_3d(), [(1.6, .3), (.01, .3)], 12)
        for u in (s + M * .33, s + M * .66):
            B.on(joint, e, u - .3, u + .3, -.05, .06, 5.8, 34)
    return shell(wall(k), dress)


def celldoor(k, number, lit):
    def dress(e, s):
        B.on(raw, e, s + .4, s + 13, -1.4, 0, 5.8, 63.4, .6)
        B.on(raw, e, s + M - 13, s + M - .4, -1.4, 0, 5.8, 63.4, .6)
        B.on(iron, e, s + 13.4, s + M - 13.4, -1.4, 1.6, 5.8, 62.6, .8)
        B.on(joint, e, s + 16.6, s + M - 16.6, 1.5, 1.7, 5.8, 59.4)
        B.on(door, e, s + 17.4, s + M - 17.4, 0, 2.6, 6.2, 58.8, .9)
        B.on(iron, e, s + 24, s + M - 24, 2.4, 3.2, 41.4, 54.6, .6)
        B.on(inside if lit else dim, e, s + 26, s + M - 26, 3.1, 3.3, 43, 53)
        for q in range(5):
            B.tube(iron, [e.at(s + 28.4 + q * 3.8, 3.9, 42), e.at(s + 28.4 + q * 3.8, 3.9, 54)], .62, 8)
        B.on(iron, e, s + 26, s + M - 26, 2.5, 3.5, 29, 35.4, .6)
        B.on(joint, e, s + 28, s + M - 28, 3.4, 3.6, 31.6, 33)
        B.on(bare, e, s + M - 23, s + M - 20.4, 2.5, 4.8, 27, 37, .5)
        for z in (12, 52):
            B.on(iron, e, s + 15.6, s + 20, 1.6, 3.8, z, z + 6, .5)
        text(str(number), 8, white, e.frame(s + M / 2, 2.7, 19.6))
    return shell(wall(k), dress)


def sign(k, letter):
    base = panel(k)
    e = wall(k)
    text('BLOCK', 9, white, e.frame(1.5 * M, .2, 55))
    text(letter, 15, white, e.frame(1.5 * M, .2, 45))
    return base


def lampface(k):
    e = wall(k)
    B.on(iron, e, 1.5 * M - 9, 1.5 * M + 9, 0, 1.4, 27, 45, 1.4)
    B.on(iron, e, 1.5 * M - 7, 1.5 * M + 7, 1, 2.6, 29, 43, .8)
    B.lathe(lamp, e.at(1.5 * M, 2.4, 36), e.n.to_3d(), [(5.4, 0), (5.2, 1.6), (3.6, 3.2), (.01, 4)], 28)
    for u in (-3, 0, 3):
        B.tube(iron, [e.at(1.5 * M + u, 7, 29.6), e.at(1.5 * M + u, 7, 42.4)], .5, 6)
    B.tube(iron, [e.at(1.5 * M - 6.4, 7, 36), e.at(1.5 * M + 6.4, 7, 36)], .5, 6)
    return lambda: front(e, 1.5 * M, 36, 14, 14)


def slab(k, tone, drain=False):
    x, y = k * 220. + 13., 6000.
    B.box(joint, x - 90, y - 90, -4, x + M + 90, y + M + 90, -2.2)
    for i in (-1, 0, 1):
        for j in (-1, 0, 1):
            a, b = x + i * M, y + j * M
            B.box(slabs[tone], a + .8, b + .8, -4, a + M - .8, b + M - .8, 0, .9)
            if drain:
                B.box(iron, a + 21, b + 21, -1, a + 51, b + 51, .4, .7)
                for q in range(6):
                    B.box(joint, a + 24, b + 24.2 + q * 4.2, .3, a + 48, b + 26.4 + q * 4.2, .5)
    return lambda: above(x + M / 2, y + M / 2, M, M)


def top(k):
    x, y = k * 220. + 13., 7000.
    B.box(joint, x - 90, y - 90, -4, x + M + 90, y + M + 90, -1.4)
    for i in (-1, 0, 1):
        for j in (-1, 0, 1):
            B.box(cope, x + i * M + .5, y + j * M + .5, -4, x + (i + 1) * M - .5, y + (j + 1) * M - .5, 0, .7)
    return lambda: above(x + M / 2, y + M / 2, M, M)


def plank(k, lie, x0, y0, x1, y1, z, d=.8):
    B.box(boards[int(dice(k, lie, 8) * 3)], x0, y0, z - 3, x1, y1, z, d)


def crate_top(k, words):
    x, y, h = k * 220. + 13., 8000., 36.
    B.box(joint, x + 1, y + 1, -8, x + M - 1, y + M - 1, -4)
    for q in range(5):
        plank(k, q, x + 1 + q * 14, y + 1, x + 14.4 + q * 14, y + M - 1, -.6)
    for a in ((x, y, x + M, y + 10), (x, y + M - 10, x + M, y + M)):
        B.box(boards[1], a[0], a[1], -3, a[2], a[3], 2., .9)
    for a in ((x, y + 10.4, x + 10, y + M - 10.4), (x + M - 10, y + 10.4, x + M, y + M - 10.4)):
        B.box(boards[1], a[0], a[1], -3, a[2], a[3], 1.6, .9)
    for sx in (0, 1):
        for sy in (0, 1):
            cx, cy = x + sx * M, y + sy * M
            B.box(iron, cx, cy, -2, cx + (12 if sx == 0 else -12), cy + (12 if sy == 0 else -12), 3, .7)
            B.lathe(bare, W(cx + (6 if sx == 0 else -6), cy + (6 if sy == 0 else -6), 3), (0, 0, 1), [(1.5, 0), (1.1, .7), (.01, .9)], 10)
    text(words, 11, white, Matrix.Translation(W(x + M / 2, y + M / 2, -.3)))
    return lambda: above(x + M / 2, y + M / 2, M, M)


def crate_side(k):
    e = wall(k)
    s = M
    B.on(joint, e, s + 1, s + M - 1, -8, -4, 0, M)
    for q in range(5):
        B.on(boards[int(dice(k, q, 8) * 3)], e, s + 1, s + M - 1, -4, -.6, 1 + q * 14, 14.4 + q * 14, .8)
    for z in (0, M - 11):
        B.on(boards[1], e, s, s + M, -3, 1.8, z, z + 11, .9)
    for u in (0, M - 11):
        B.on(boards[1], e, s + u, s + u + 11, -3, 1.4, 11.4, M - 11.4, .9)
    for u in (0, M - 12):
        for z in (0, M - 12):
            B.on(iron, e, s + u, s + u + 12, -2, 2.8, z, z + 12, .7)
            B.lathe(bare, e.at(s + u + 6, 2.8, z + 6), e.n.to_3d(), [(1.5, 0), (1.1, .7), (.01, .9)], 10)
    return lambda: front(e, 1.5 * M, M / 2, M, M)


def locker_top(k):
    """A heavy crate's: painted steel, ribbed."""
    x, y = k * 220. + 13., 8500.
    B.box(steel, x, y, -6, x + M, y + M, 0, 1.2)
    B.box(joint, x + 7, y + 7, -1, x + M - 7, y + M - 7, .1)
    B.box(steel, x + 8, y + 8, -1, x + M - 8, y + M - 8, 1.2, 1.)
    for q in range(4):
        B.box(steel, x + 14 + q * 12.6, y + 13, 0, x + 20 + q * 12.6, y + 24, 2.6, 1.1)
        B.box(steel, x + 14 + q * 12.6, y + M - 24, 0, x + 20 + q * 12.6, y + M - 13, 2.6, 1.1)
    for sx in (0, 1):
        for sy in (0, 1):
            B.lathe(bare, W(x + 4 + sx * (M - 8), y + 4 + sy * (M - 8), 0), (0, 0, 1), [(1.7, 0), (1.3, .8), (.01, 1.)], 6)
    B.box(orange, x + 8.6, y + 26.4, 1.2, x + M - 8.6, y + 28.4, 1.3)
    B.box(orange, x + 8.6, y + M - 28.4, 1.2, x + M - 8.6, y + M - 26.4, 1.3)
    text('HEAVY', 11, white, Matrix.Translation(W(x + M / 2, y + M / 2, 1.3)))
    return lambda: above(x + M / 2, y + M / 2, M, M)


def locker_side(k):
    e = wall(k)
    s = M
    B.on(steel, e, s, s + M, -6, 0, 0, M, 1.2)
    B.on(joint, e, s + 7, s + M - 7, -1, .1, 7, M - 7)
    B.on(steel, e, s + 8, s + M - 8, -1, 1.2, 8, M - 8, 1.)
    for q in range(4):
        B.on(steel, e, s + 14 + q * 12.6, s + 20 + q * 12.6, 0, 2.6, 13, M - 13, 1.1)
    B.on(orange, e, s, s + M, 0, .2, M - 6, M - 2)
    for u in (4, M - 4):
        for z in (4, M / 2, M - 10):
            B.lathe(bare, e.at(s + u, 0, z), e.n.to_3d(), [(1.7, 0), (1.3, .8), (.01, 1.)], 6)
    return lambda: front(e, 1.5 * M, M / 2, M, M)


def wire(k):
    """Razor wire, a coil seen from the side: how much of it there is."""
    e = wall(k)
    turns, n = 5, 26
    pts = [e.at(M * t / (turns * n), 9 * math.sin(2 * math.pi * t / n), 11 + 9 * math.cos(2 * math.pi * t / n)) for t in range(3 * turns * n + 1)]
    B.tube(paint.m, pts, .42, 6)
    for i, p in enumerate(pts[::4]):
        B.lathe(paint.m, p, (math.sin(i * 2.4), .5, math.cos(i * 2.4)), [(.01, -2.1), (.62, 0), (.01, 2.1)], 4)
    return lambda: front(e, 1.5 * M, 11, M, 22)


def letters(k, words, size, w, h):
    x, y = k * 400., 9000.
    text(words, size, worn(.8), Matrix.Translation(W(x, y, 0)))
    return lambda: above(x, y, w, h)


def line(k, w, h):
    x, y = k * 400., 9000.
    B.box(worn(.85), x - 120, y - h / 2, -1, x + 120, y + h / 2, 0)
    return lambda: above(x, y, w, h)


# name: how it's built, its size in units, pixels a unit, is it paint
PIECES = {}
for i in range(4):
    PIECES['panel%d' % i] = (lambda i=i: panel(i), M, M, PX, 0)
for i, (n, lit) in enumerate(((101, 1), (114, 0), (123, 1), (137, 1), (142, 0), (158, 1))):
    PIECES['door%d' % i] = (lambda i=i, n=n, lit=lit: celldoor(8 + i, n, lit), M, M, PX, 0)
for i, c in enumerate('AC'):
    PIECES['sign%d' % i] = (lambda i=i, c=c: sign(16 + i, c), M, M, PX, 0)
for i, tone in enumerate((0, 0, 1, 1, 2, 2)):
    PIECES['slab%d' % i] = (lambda i=i, tone=tone: slab(i, tone), M, M, PX, 0)
PIECES['drain'] = (lambda: slab(7, 0, True), M, M, PX, 0)
for i in range(2):
    PIECES['top%d' % i] = (lambda i=i: top(i), M, M, PX, 0)
for i, w in enumerate(('FRAGILE', 'C-12', 'MESS')):
    PIECES['cratetop%d' % i] = (lambda i=i, w=w: crate_top(i, w), M, M, 3, 0)
for i in range(2):
    PIECES['crateside%d' % i] = (lambda i=i: crate_side(20 + i), M, M, 3, 0)
PIECES['steeltop'] = (lambda: locker_top(5), M, M, 3, 0)
PIECES['steelside'] = (lambda: locker_side(25), M, M, 3, 0)
for i, c in enumerate('ABCD'):
    PIECES['block%d' % i] = (lambda i=i, c=c: letters(i, 'BLOCK ' + c, 36, 156, 40), 156, 40, 3, 1)
PIECES['noentry'] = (lambda: letters(5, 'NO ENTRY', 36, 176, 40), 176, 40, 3, 1)
PIECES['line'] = (lambda: line(8, M, 4), M, 4, PX, 1)
PIECES['wire'] = (lambda: wire(40), M, 22, 7, 1)
PIECES['lamp'] = (lambda: lampface(30), 14, 14, 9, 0)


# --- taking them ----------------------------------------------------------------------------------------------------------------------------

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


def bake(name):
    build, w, h, px, flat = PIECES[name]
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
    S.world.node_tree.nodes['Background'].inputs[1].default_value = 0. if flat else .62
    bpy.data.objects['Sun'].hide_render = bool(flat)
    r.image_settings.file_format = 'PNG'
    r.film_transparent = False
    p = os.path.join(tempfile.gettempdir(), 'kit_%d.png' % os.getpid())
    r.filepath = p
    bpy.ops.render.render(write_still=True)
    a = np.asarray(Image.open(p).convert('RGB')).copy()
    os.remove(p)
    return a


names = [n for n in PIECES if not E('ONLY') or n in E('ONLY').split(',')]
made = {n: bake(n) for n in names}
# shelves, tall ones first
x = y = high = 0
place = {}
for n in sorted(names, key=lambda n: (-made[n].shape[0], names.index(n))):
    h, w = made[n].shape[:2]
    if x + w > WIDE:
        x, y, high = 0, y + high, 0
    place[n] = (x, y)
    x, high = x + w, max(high, h)
tall = -(-(y + high) // 256) * 256
sheet = np.zeros((tall, WIDE, 3), np.uint8)
for n, (x, y) in place.items():
    sheet[y:y + made[n].shape[0], x:x + made[n].shape[1]] = made[n]
print(len(names), 'pieces,', WIDE, 'x', tall)
if E('SHEET'):
    Image.fromarray(sheet).save(E('SHEET'))
if not E('ONLY'):
    jpg = io.BytesIO()
    Image.fromarray(sheet).save(jpg, 'JPEG', quality=92, subsampling=0, optimize=True)
    out = [b'KIT1', struct.pack('<3i', WIDE, tall, len(names))]
    for n in names:
        a = made[n][EDGE:-EDGE, EDGE:-EDGE]
        mid = a.reshape(-1, 3).mean(0).round().astype(int)
        out.append(struct.pack('B', len(n)) + n.encode('ascii') + struct.pack('<4h4B', place[n][0] + EDGE, place[n][1] + EDGE, a.shape[1], a.shape[0], *mid, PIECES[n][4]))
    out += [struct.pack('<i', len(jpg.getvalue())), jpg.getvalue()]
    os.makedirs(os.path.dirname(OUT), exist_ok=True)
    open(OUT, 'wb').write(b''.join(out))
    print(OUT, len(b''.join(out)) // 1024, 'KB')
