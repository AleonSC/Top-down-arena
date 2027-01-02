"""The 3D desk of Who's playing? (Docs/DeskMenu3D.md) as Blender could make it. The camera, the places and the sizes are DeskScene.cs's
own (so its clicks, the disk's flight and the zoom would still fit); only the modelling, the materials and the light are new.
  LOOK  today | graphite | clear | cream     SHOT  main | carousel | menu | close     W, SPP, HUE   the picture's width, samples, LED hue
Usage: LOOK=graphite SHOT=main W=960 SPP=32 python desk.py <textures> <out.exr>   (then post.py)"""
import bpy, colorsys, json, math, os, random, sys, time
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from kit import *

TEX, OUT = sys.argv[1], sys.argv[2]
E = os.environ.get
LOOK, SHOT, W, SPP, HUE = E('LOOK', 'graphite'), E('SHOT', 'main'), int(E('W', '960')), int(E('SPP', '32')), float(E('HUE', '.535'))
T = lambda n: os.path.join(TEX, n)
LED = colorsys.hsv_to_rgb(HUE, .72, 1)           # DeskLed()
LEDX = lin(colorsys.hsv_to_rgb(HUE, .86, 1))     # its light on things (linear)
PART, SCENE = E('PART', ''), E('SCENE', '')       # bake.py: only the lamps' light or only the LEDs' (in white); the scene kept, not rendered
if PART == 'led':
    LED, LEDX = (1., 1., 1.), (1., 1., 1. + 1e-9)
LEDS[:] = [LED, LEDX]
GREEN, AMBER, GOLD = (.42, 1., .6), (1., .71, .278), (1., .8, .35)

# DeskScene.cs's layout
GW, GH = 4.2, 4.2 * 720 / 1280
F, DF, DTOP = -1.3, -1.45, .64                   # the bezel's front, the drive's front, the drive's top
GY = DTOP + .32 + GH / 2
YTOP, GTOP, GBOT = GY + GH / 2 + .25, GY + GH / 2, GY - GH / 2
U, KB = .19, (-.3, .03, -2.7)
TW, KD = 18.5 * U, 6.35 * U
FLOOR = -5.

bpy.ops.wm.read_factory_settings(use_empty=True)
S = bpy.context.scene
rnd = random.Random(5)
clearlook, cream = LOOK == 'clear', LOOK == 'cream'


# --- the camera ------------------------------------------------------------------------------------------------------------------

def cam_basis(pos, look):
    f = (Vector(look) - Vector(pos)).normalized()
    r = Vector((0, 1, 0)).cross(f).normalized()
    return f, r, f.cross(r)


TV = math.tan(math.radians(20))
LOOK0 = Vector((0, -.05, -.4))
POS0 = LOOK0 + Vector((0, .5, -1)).normalized() * (4. / TV)


def camera():
    d = bpy.data.cameras.new('cam')
    d.sensor_fit = 'VERTICAL'
    d.angle = math.radians(40)
    d.clip_end = 100
    pos, look = POS0.copy(), LOOK0.copy()
    if SHOT == 'menu':  # on the way into the glass (PlaceDeskCamera)
        k = float(E('ZOOM', '.62'))
        look1 = Vector((0, GY, F + .12))
        pos1 = look1 + Vector((0, 0, -GH / 2 / TV))
        pos, look = pos.lerp(pos1, k), look.lerp(look1, k)
    elif SHOT == 'close':
        pos, look = Vector((-3.9, 2.55, -6.6)), Vector((-.55, .85, -1.75))
        d.angle = math.radians(34)
    o = add('cam', d)
    q = (P(*look) - P(*pos)).to_track_quat('-Z', 'Y')
    o.matrix_world = Matrix.Translation(P(*pos)) @ q.to_matrix().to_4x4()
    if LOOK != 'today' and SHOT in ('main', 'carousel', 'close'):
        d.dof.use_dof = True
        d.dof.focus_distance = {'main': (Vector((0, 1.2, -2.)) - pos).length, 'close': (look - pos).length, 'carousel': 4.6}[SHOT]
        d.dof.aperture_fstop = {'main': 1.1, 'close': 1.6, 'carousel': 4.}[SHOT]
        d.lens_unit = 'FOV'
    S.camera = o
    return pos, look


# --- today: DeskScene.cs's own boxes and colours ------------------------------------------------------------------------------------

def today():
    def M(name, c, gloss, metal, glow_=None):
        m = Mat(name, c, max(.04, (1 - gloss)), metal)
        if glow_:
            m.set('Emission Color', (*lin(glow_[0]), 1)).set('Emission Strength', glow_[1])
        return m.m
    def B(c, h, m):
        return box('b', c, h, m)
    graphite, dark = M('graphite', (.105, .12, .155), .5, .25), M('dark', (.012, .014, .02), .1, 0)
    vent, trim = M('vent', (.02, .022, .03), .1, 0), M('trim', (.3, .42, .7), .8, .6)
    # the room: one flat picture
    b = Mat('back', (0, 0, 0), 1., 0, spec=0)
    p = b.picture(T('server.png'))
    b.link(p.outputs[0], 'Emission Color').set('Emission Strength', 1.)
    quad('Backdrop', [(-12.5, -5.1, 7), (12.5, -5.1, 7), (12.5, 7.5, 7), (-12.5, 7.5, 7)], b.m)
    fl = Mat('floor', (.3, .33, .38), .12, .25)
    br = fl.n('ShaderNodeTexBrick', offset=0., Scale=1.)
    for k, v in (('Mortar Size', .012), ('Brick Width', 1.2), ('Row Height', 1.2)):
        br.inputs[k].default_value = v
    br.inputs['Color1'].default_value = (*lin((.075, .082, .097)), 1)
    br.inputs['Color2'].default_value = (*lin((.09, .098, .115)), 1)
    br.inputs['Mortar'].default_value = (*lin((.02, .02, .024)), 1)
    fl.link(fl.coords(), br.inputs[0]).link(br.outputs[0], 'Base Color')
    B((0, FLOOR - .05, -3.5), (16, .05, 10.5), fl.m)
    # the stand
    dt = Mat('desk', (.09, .11, .13), .38, .55)
    i = dt.picture(T('desk.png'), srgb=False)
    s = dt.n('ShaderNodeSeparateColor')
    dt.link(i.outputs[0], s.inputs[0]).link(s.outputs[1], 'Emission Strength').set('Emission Color', (*lin((.25, .85, 1.)), 1))
    B((0, -.1, -2.2), (3.4, .1, 1.7), M('deskside', (.09, .11, .13), .6, .5))
    quad('Desk face', [(-3.4, .001, -3.9), (3.4, .001, -3.9), (3.4, .001, -.5), (-3.4, .001, -.5)], dt.m)
    metal, body = M('metal', (.07, .08, .1), .55, .75), M('body', (.05, .058, .075), .45, .6)
    B((0, -.34, -3.84), (3.3, .14, .05), metal); B((-3.34, -.34, -2.2), (.05, .14, 1.6), metal); B((3.34, -.34, -2.2), (.05, .14, 1.6), metal)
    B((0, -2.74, -2.05), (3.1, 2.26, 1.55), body)
    for x in (-3.1 + 6.2 / 3, 3.1 - 6.2 / 3):
        B((x, -2.74, -3.604), (.012, 2.26, .004), dark)
    B((0, -.56, -3.604), (3.1, .01, .004), dark)
    for k in range(3):
        B((-3.1 + (k + .5) * 6.2 / 3 + (.42, 0, -.42)[k], -1.23, -3.63), (.025, .32, .025), M('handle', (.3, .36, .45), .85, .9))
    # the mat, drive, monitor
    B((0, .006, -2.175), (2.55, .006, 1.675), M('mat', (.018, .02, .026), .08, 0))
    B((0, DTOP / 2, DF + 1), (1.9, DTOP / 2, 1), M('drive', (.09, .1, .13), .45, .3))
    B((0, .62, DF - .004), (1.85, .006, .004), trim)
    B((0, .4, DF - .01), (.72, .09, .01), M('slotb', (.05, .055, .07), .5, .5))
    B((0, .415, DF - .022), (.64, .025, .004), M('slot', LED, .2, 0, (LED, 1.8)))
    B((.95, .43, DF - .012), (.04, .015, .008), M('read', (.16, .11, .04), .3, 0)); B((1.07, .43, DF - .012), (.04, .015, .008), M('ready', (.05, .1, .07), .3, 0))
    B((1.01, .35, DF - .015), (.1, .03, .015), M('ej', (.16, .18, .22), .6, .6))
    green = M('green', GREEN, .3, 0, (GREEN, 1.5))
    B((1.65, .43, DF - .01), (.025, .025, .01), green)
    for k in range(4):
        B((-1.25, .33 - k * .035, DF - .004), (.45, .007, .006), vent)
    badge = M('badge', (.49, .54, .66), .3, .2)
    text('t', 'ARENA HD-1  ·  DRIVE A:', .085, badge, front(-1.72, .46, DF - .006))
    sw = .125
    B((0, (GTOP + YTOP) / 2, F + .15), (2.35, .125, .15), graphite); B((0, (GBOT + DTOP) / 2, F + .15), (2.35, .16, .15), graphite)
    B((-2.1 - sw, GY, F + .15), (sw, GH / 2, .15), graphite); B((2.1 + sw, GY, F + .15), (sw, GH / 2, .15), graphite)
    B((0, YTOP - .05, F - .004), (2.23, .006, .004), trim)
    B((0, (YTOP + DTOP) / 2, F + .9), (2.2, (YTOP - DTOP) / 2 - .1, .6), M('housing', (.085, .095, .12), .4, .2))
    glass_('standby', 1.)
    text('t', 'ARENA CRT-14', .09, badge, front(-2.1, .8, F - .006))
    for k in range(4):
        B((.9, .85 - k * .035, F - .005), (.45, .007, .006), vent)
    B((2.05, .8, F - .015), (.025, .025, .01), green)
    # the keyboard
    shell = M('shell', (.1, .11, .145), .55, .35)
    B((KB[0], .1, KB[2]), (TW / 2 + .17, .075, KD / 2 + .17), shell)
    B((KB[0], .18, KB[2]), (TW / 2 + .04, .01, KD / 2 + .04), M('well', (.04, .045, .06), .1, 0, (LED, .55)))
    skirt = M('skirt', (.11, .125, .16), .45, .2, (LED, .1))
    cap = Mat('cap', (.15, .17, .21), .55, .1)
    i = cap.picture(T('keys.png'))
    x = cap.n('ShaderNodeMix', data_type='RGBA')
    x.inputs[6].default_value = (*lin((.15, .17, .21)), 1)
    cap.link(i.outputs[1], x.inputs[0]).link(i.outputs[0], x.inputs[7]).link(x.outputs[2], 'Base Color').link(x.outputs[2], 'Emission Color').set('Emission Strength', .3)
    for k in json.load(open(T('keys.json'))):
        x, z = key_at(k)
        w, d = k['w'] * U / 2 - .011, U / 2 - .011
        B((x, .24, z), (w, .05, d), skirt)
        q = quad('face', [(x - w + .015, .292, z - d + .015), (x + w - .015, .292, z - d + .015), (x + w - .015, .292, z + d - .015), (x - w + .015, .292, z + d - .015)], cap.m)
        for l, v in zip(q.data.uv_layers[0].data, q.data.vertices):
            l.uv = key_uv(v.co)
    mx = KB[0] + TW / 2 + .47
    B((mx, .1, KB[2]), (.3, .075, KD / 2 + .17), shell)
    B((mx, .179, KB[2] + .12), (.2, .004, .4), M('pad', (.02, .025, .035), .95, .2))
    rim = M('rim', LED, .9, 0, (LED, .9))
    for s_ in (-1, 1):
        B((mx, .181, KB[2] + .12 + s_ * .408), (.216, .003, .008), rim); B((mx + s_ * .208, .181, KB[2] + .12), (.008, .003, .4), rim)
        B((mx + s_ * .105, .187, KB[2] - KD / 2 - .05), (.095, .012, .06), M('pb', (.16, .18, .22), .6, .3))
    # the disk rack, the light bar, the phone
    r = (-2.95, 0, -1.05)
    smoke = M('smoke', (.04, .05, .065), .92, .4)
    B((r[0], .02, r[2]), (.36, .02, .48), dark)
    for s_ in (-1, 1):
        B((r[0] + s_ * .345, .2, r[2]), (.015, .2, .48), smoke)
    B((r[0], .25, r[2] + .465), (.36, .25, .015), smoke); B((r[0], .09, r[2] - .465), (.36, .09, .015), smoke)
    B((r[0], .185, r[2] - .475), (.35, .006, .008), M('rrim', LED, .9, 0, (LED, .6)))
    for i in range(3):
        o = box('disk', (0, 0, 0), (.29, .29, .012), M('dbody', ((.25, .4, .72), (.33, .36, .43), (.33, .36, .43))[i], .5, .1))
        o.matrix_world = front(r[0], .33, r[2] - .36 + i * .36) @ Matrix.Rotation(math.radians(-9.6), 4, 'X')
        fm = Mat('dface', (0, 0, 0), 1., spec=0)
        fi = fm.picture(T('disk%d.png' % i))
        fm.link(fi.outputs[0], 'Emission Color').set('Emission Strength', 1.)
        q = quad('disk face', [(-.29, -.29, -.014), (.29, -.29, -.014), (.29, .29, -.014), (-.29, .29, -.014)], fm.m)
        q.matrix_world = Matrix.Translation(P(r[0], .33, r[2] - .36 + i * .36)) @ Matrix.Rotation(math.radians(-9.6), 4, 'X')
    b = (2.95, 0, -1.05)
    B((b[0], .03, b[2]), (.17, .03, .17), dark)
    B((b[0], .95, b[2]), (.035, .85, .035), M('bar', LED, .9, 0, (LED, 5)))
    phone_flat(M('phone', (.05, .055, .065), .85, .6))
    lights_today()


def lights_today():
    light('key', 'SPOT', (-4.5, 6, -5), (.8, .3, -2.2), lin((.55, .9, 1.)), 900, size=.15, angle=50)
    light('cone', 'SPOT', (0, 9, -1.9), (0, 0, -1.9), lin((.82, .93, 1.)), 1500, size=.12, angle=42)
    light('screen', 'POINT', (0, GY - .4, F - 1.5), (0, 0, 0), lin((.31, .53, 1.)), 22, size=.2, glossy=False)
    light('bar', 'POINT', (2.7, 1.03, -1.4), (0, 0, 0), LEDX, 30, size=.1, glossy=False)
    light('slot', 'SPOT', (0, .4, DF - .06), (0, 0, -2.35), LEDX, 9, size=.05, angle=80)
    for x in [-2.85 + i * .95 for i in range(7)]:
        light('under', 'SPOT', (x, -.51, -3.76), (x, -1.51, -3.44), LEDX, 110, size=.03, angle=115)
    for s_ in (-1, 1):
        for i in range(4):
            z = -3.3 + i * .83
            light('under', 'SPOT', (s_ * 3.26, -.51, z), (s_ * 2.94, -1.51, z), LEDX, 110, size=.03, angle=115)


# --- shared by every look --------------------------------------------------------------------------------------------------------------

def glass_(pic, strength, rough=.05):
    """The tube's face: DeskCurvedGlass, showing the game's own screen, with a real glass's shine."""
    nx, ny = 48, 28
    v, f, uv = [], [], []
    for j in range(ny + 1):
        for i in range(nx + 1):
            a, b = i / nx, j / ny
            ax, ay = a * 2 - 1, b * 2 - 1
            bulge = .1 * (1 - ax * ax * .9) * (1 - ay * ay * .9)
            v.append(P(-GW / 2 + a * GW, GY - GH / 2 + b * GH, F + .12 - bulge))
            uv.append((a, b))
    for j in range(ny):
        for i in range(nx):
            a = j * (nx + 1) + i
            f.append((a, a + 1, a + nx + 2, a + nx + 1))
    me = bpy.data.meshes.new('Glass')
    me.from_pydata(v, [], f)
    l = me.uv_layers.new(name='UVMap')
    for q in me.loops:
        l.data[q.index].uv = uv[q.vertex_index]
    m = Mat('glass', (.004, .006, .01), rough, 0., spec=.6)
    i = m.picture(T(pic + '_glass.png'), interp='Cubic')
    m.link(i.outputs[0], 'Emission Color').set('Emission Strength', strength)
    return smooth(add('Glass', me, m.m), 60)


def key_at(k):
    z = (0 if k['row'] == 0 else k['row'] + .35) * U
    return KB[0] - TW / 2 + (k['col'] + k['w'] / 2) * U, KB[2] + KD / 2 - z - U / 2


def key_uv(co):
    return ((co.x - (KB[0] - TW / 2)) / TW, (co.y - (KB[2] - KD / 2)) / KD)


def phone_flat(body):
    M_ = Matrix.Translation(P(-2.92, 0, -2.85)) @ Matrix.Rotation(-math.radians(32), 4, 'Z')
    plate('Phone', rrect(.19, .38, .05), [], .026, .008, body, M_ @ Matrix.Translation((0, 0, .026)))
    s = Mat('phonescreen', (.01, .01, .012), .05, 0)
    i = s.picture(T('phone_pink.png' if HUE > .7 else 'phone.png'))
    s.link(i.outputs[0], 'Emission Color').set('Emission Strength', 1.4)
    o = quad('Phone screen', [(-.172, 0, -.352), (.172, 0, -.352), (.172, 0, .352), (-.172, 0, .352)], s.m)
    o.matrix_world = M_ @ Matrix.Translation((0, 0, .0268))


def floppy(name, label, color, M_, glow_=0.):
    """A real 3.5 inch disk, 1.16 across, facing you: notched body, sprung metal shutter, paper label (the game's own art), hub shadow."""
    h = .58
    px = lambda a: (a / 130 - 1) * h
    body = Mat(name + ' body', color, .42).grain(300, .05).m
    steel = Mat('shutter', (.80, .83, .9), .34, .35).brushed(0, .08).m
    dark = Mat('hole', (.01, .01, .014), .6).m
    n = .143
    out = [(-h, -h), (h, -h), (h, h - n), (h - n, h), (-h, h)]
    r = lambda x0, y0, x1, y1, q=.004: rrect((x1 - x0) / 130 * h / 2, (y1 - y0) / 130 * h / 2, q, 3, px((x0 + x1) / 2), -px((y0 + y1) / 2))
    parts = [plate(name, out, [r(12, 229, 30, 247), r(230, 229, 248, 247)], .05, .009, body, M_)]
    parts.append(plate(name + ' back', rrect(h * .97, h * .9, .02, 3, 0, -.03), [], .01, .001, dark, M_ @ Matrix.Translation((0, 0, -.03))))
    parts.append(plate(name + ' shutter', r(58, 0, 202, 78, .01), [r(151, 12, 182, 62, .02)], .012, .003, steel, M_ @ Matrix.Translation((0, 0, .012))))
    parts.append(plate(name + ' slot', r(150, 11, 183, 63), [], .004, .001, dark, M_ @ Matrix.Translation((0, 0, .004))))
    for k in range(2):
        parts.append(plate(name + ' rib', r(74, 28 + k * 11, 122, 31 + k * 11, .003), [], .004, .001, dark, M_ @ Matrix.Translation((0, 0, .0135))))
    paper = Mat('label', (.8, .8, .8), .7)
    i = paper.picture(T(label + '.png'))
    paper.link(i.outputs[0], 'Base Color')
    if glow_:
        paper.link(i.outputs[0], 'Emission Color').set('Emission Strength', glow_)
    x0, x1, y0, y1 = px(20.5), px(238), -px(232), -px(90)
    o = quad(name + ' label', [(x0, y0, 0), (x1, y0, 0), (x1, y1, 0), (x0, y1, 0)], paper.m)
    o.matrix_world = M_ @ Matrix.Translation((0, 0, .0015)) @ Matrix.Rotation(-math.pi / 2, 4, 'X')
    return parts + [o]


# --- the room --------------------------------------------------------------------------------------------------------------------------

def room():
    """The Server room for real: seven cabinets where the picture's were, with servers behind glass doors, on a polished floor."""
    frame = Mat('rack frame', (.17, .19, .22), .4, .5).m
    face = Mat('server face', (.25, .275, .31), .46, .3).m
    bay = Mat('server bay', (.13, .145, .17), .45, .2).m
    silver = Mat('server trim', (.35, .4, .46), .35, .9).m
    hole = Mat('server hole', (.008, .01, .013), .8).m
    strip = glow('rack strip', LED, 16., camera=3.)
    leds = [glow('led', c, 7., sample=False) for c in (LED, GREEN, AMBER)]
    door = clear('door', (.93, .98, 1.), .04, .92, .4)
    # four servers, a switch and a vent, each one mesh, used again and again (face at z 0, x and y about its middle)
    kinds = []
    ear = [((s_ * 1.33, 0, .02), (.035, .16, .03), 2) for s_ in (-1, 1)]
    a = [((0, 0, .06), (1.36, .185, .06), 0)] + ear
    kinds.append(boxes('server drives', a + [((-1.05 + i * .235, .0, -.005), (.1, .13, .02), 1, .012) for i in range(10)]
                       + [((-1.05 + i * .235, -.09, -.028), (.07, .01, .006), 2, .004) for i in range(10)], [face, bay, silver, hole]))
    kinds.append(boxes('server mesh', a + [((-.45 + i * .085, 0, -.002), (.026, .12, .008), 3, .004) for i in range(20)]
                       + [((-1., .03, -.01), (.2, .07, .02), 1, .01)], [face, bay, silver, hole]))
    kinds.append(boxes('server switch', a + [((-.85 + i * .15, s_ * .065, -.004), (.055, .042, .012), 3, .004) for i in range(14) for s_ in (-1, 1)], [face, bay, silver, hole]))
    kinds.append(boxes('server slab', a + [((.1, 0, -.012), (1.02, .1, .016), 1, .012), ((.1, -.055, -.032), (.95, .006, .006), 2, .003)], [face, bay, silver, hole]))
    kinds.append(boxes('server blank', [((0, 0, .1), (1.36, .185, .04), 1)] + [((0, -.13 + i * .065, .055), (1.25, .01, .01), 3, .003) for i in range(5)], [face, bay, silver, hole]))
    lights_ = [[], [], []]
    y0, y1, zf = -4.26, 5.2, 7.
    cables = [Mat('cable %d' % i, c, .5).m for i, c in enumerate(((.12, .3, .42), (.1, .12, .16), (.5, .36, .12)))]
    for i in range(7):
        cx = (100 + 180 * i) / 1280 * 25 - 12.5
        plate('Rack door', rrect(1.525, (y1 - y0) / 2, .05, 4, cx, (y0 + y1) / 2), [rrect(1.44, (y1 - y0) / 2 - .09, .03, 4, cx, (y0 + y1) / 2)], .09, .012, frame, front(0, 0, zf - .05))
        box('Rack side', (cx - 1.49, (y0 + y1) / 2, zf + .75), (.03, (y1 - y0) / 2, .75), frame)
        box('Rack side', (cx + 1.49, (y0 + y1) / 2, zf + .75), (.03, (y1 - y0) / 2, .75), frame)
        quad('Rack glass', [(cx - 1.44, y0 + .09, zf), (cx + 1.44, y0 + .09, zf), (cx + 1.44, y1 - .09, zf), (cx - 1.44, y1 - .09, zf)], door)
        box('Rack handle', (cx + 1.38, .3, zf - .12), (.022, .42, .022), silver, .015)
        for s_ in (-1, 1):
            box('Rack strip', (cx + s_ * 1.415, (y0 + y1) / 2, zf + .1), (.014, (y1 - y0) / 2 - .15, .014), strip)
        for u in range(17):
            y = y0 + .36 + u * .43
            q = i * 97 + u * 7
            k = rnd.choices(range(5), (4, 3, 2, 3, 1.4))[0]
            copy(kinds[k], 'Server', Matrix.Translation(P(cx, y, zf + .34)))
            if k == 4:
                continue
            for l in range(rnd.randrange(5, 14)):
                if rnd.random() < .25:
                    continue
                c = 2 if rnd.random() < .14 else 1 if rnd.random() < .22 else 0
                lights_[c].append(((cx - 1.18 + l * .085, y + .155, zf + .335), (.024, .016, .006), 0, 0))
            if k == 2 and rnd.random() < .8:  # patch leads drooping out of a switch
                for w in range(rnd.randrange(2, 5)):
                    x = cx - .8 + rnd.random() * 1.5
                    x2 = x + rnd.uniform(-.4, .4)
                    d = rnd.uniform(.25, .7)
                    tube('Lead', [(x, y, zf + .3), (x, y - .05, zf + .2), ((x + x2) / 2, y - d, zf + .16), (x2, y - d * .8, zf + .2), (x2, y - .43, zf + .32)], .013, rnd.choice(cables), res=2)
    for k, l in enumerate(lights_):
        boxes('Rack lights', l, [leds[k]], 0)
    for k in kinds:
        bpy.data.objects.remove(k)
    # their base: a lit seam, a vented kick
    box('Rack base', (0, -4.62, zf + .4), (13.5, .34, .45), Mat('rack base', (.13, .15, .175), .4, .4).m, .015)
    box('Rack seam', (0, -4.27, zf - .06), (13.5, .008, .008), glow('seam', LED, 2.2))
    boxes('Rack kick', [((-11.6 + i * .16, -4.55 - j * .15, zf - .052), (.045, .045, .006), 0, 0) for i in range(146) for j in range(3)], [hole])
    box('Wall', (0, 1, 8.7), (14, 7, .05), Mat('wall', (.1, .12, .15), .8).m)
    # the floor: big dark polished tiles, a fine grout, footfall in the shine
    fl = Mat('floor', (.05, .056, .066), .13, 0., spec=.7)
    br = fl.n('ShaderNodeTexBrick', offset=0., Scale=1.)
    for k, v in (('Mortar Size', .01), ('Mortar Smooth', .3), ('Brick Width', 1.6), ('Row Height', 1.6)):
        br.inputs[k].default_value = v
    br.inputs['Color1'].default_value = (*lin((.11, .125, .15)), 1)
    br.inputs['Color2'].default_value = (*lin((.145, .16, .185)), 1)
    br.inputs['Mortar'].default_value = (*lin((.015, .016, .02)), 1)
    c = fl.coords()
    fl.link(c, br.inputs[0]).link(br.outputs[0], 'Base Color')
    b = fl.n('ShaderNodeBump', Strength=.35, Distance=.02, invert=True)
    fl.link(br.outputs['Fac'], b.inputs['Height']).link(b.outputs[0], 'Normal')
    n = fl.n('ShaderNodeTexNoise', Scale=.8, Detail=7., Roughness=.6)
    r = fl.n('ShaderNodeMapRange')
    for i, v in enumerate((.35, .7, .07, .26)):
        r.inputs[i + 1].default_value = v
    fl.link(c, n.inputs['Vector']).link(n.outputs[0], r.inputs[0]).link(r.outputs[0], 'Roughness')
    box('Floor', (0, FLOOR - .05, -3.5), (18, .05, 12.5), fl.m)


# --- the stand and what lies on it -------------------------------------------------------------------------------------------------------

def stand():
    top = Mat('desk top', (.155, .172, .205), .34, .55, coat=.5)
    i = top.picture(T('desk.png'), srgb=False)
    s = top.n('ShaderNodeSeparateColor')
    top.link(i.outputs[0], s.inputs[0])
    r = top.n('ShaderNodeMapRange')
    for k, v in enumerate((.3, .7, .24, .46)):
        r.inputs[k + 1].default_value = v
    top.link(s.outputs[0], r.inputs[0]).link(r.outputs[0], 'Roughness')
    b = top.n('ShaderNodeBump', Strength=.5, Distance=.012)
    top.link(s.outputs[2], b.inputs['Height']).link(b.outputs[0], 'Normal')
    g = top.n('ShaderNodeMath', operation='MULTIPLY')
    g.inputs[1].default_value = 1.1
    top.link(s.outputs[1], g.inputs[0]).link(g.outputs[0], 'Emission Strength').set('Emission Color', (*LEDX, 1))
    top.m['led'] = True
    edge = Mat('desk edge', (.2, .22, .26), .32, .8).brushed(0, .06).m
    alu = Mat('aluminium', (.55, .6, .68), .26, 1.).brushed(0, .08).m
    plate('Desk top', rrect(3.4, 1.7, .1, 6), [], .1, .02, edge, flat(0, 0, -2.2))
    q = quad('Desk face', [(-3.375, .0006, -3.875), (3.375, .0006, -3.875), (3.375, .0006, -.525), (-3.375, .0006, -.525)], top.m)
    plate('Desk inlay', rrect(3.385, 1.685, .09, 6), [], .018, .004, alu, flat(0, -.1, -2.2))
    plate('Desk under', rrect(3.4, 1.7, .1, 6), [], .085, .02, edge, flat(0, -.117, -2.2))
    plate('Apron', rrect(3.3, 1.62, .08, 6), [rrect(3.2, 1.52, .05, 6)], .28, .012, edge, flat(0, -.2, -2.2))
    # the cabinet: three doors with sunk panels, real gaps between them, bar handles on posts
    body = Mat('cabinet', (.19, .21, .255), .36, .3).grain(200, .03, .08).m
    dark = Mat('gap', (.008, .009, .012), .8).m
    box('Cabinet', (0, -2.74, -2.), (3.09, 2.26, 1.5), dark)
    for s_ in (-1, 1):
        box('Cabinet side', (s_ * 3.08, -2.74, -2.05), (.03, 2.26, 1.53), body, .012)
    dw = 6.2 / 3
    for k in range(3):
        cx = -3.1 + (k + .5) * dw
        plate('Door', rrect(dw / 2 - .014, 2.24, .02, 3, cx, -2.76), [rrect(dw / 2 - .15, 2.09, .03, 4, cx, -2.76)], .05, .009, body, front(0, 0, -3.62))
        plate('Door panel', rrect(dw / 2 - .13, 2.1, .02, 3, cx, -2.76), [], .02, .002, body, front(0, 0, -3.592))
        hx = cx + (.42, 0, -.42)[k]
        rod('Handle', (hx, -1.55, -3.72), (hx, -.91, -3.72), .024, alu, .008)
        for y in (-1.45, -1.01):
            rod('Handle post', (hx, y, -3.73), (hx, y, -3.6), .012, alu)
    box('Plinth', (0, FLOOR + .06, -2.05), (3., .06, 1.48), dark)
    # the light under the lip: a strip behind the apron, washing down the doors
    for z, hx in ((-3.73, 3.05),):
        light('under front', 'AREA', (0, -.49, z), (0, -1.6, z + .06), LEDX, 150, size=2 * hx, size_y=.08, glossy=False)
    for s_ in (-1, 1):
        o = light('under side', 'AREA', (s_ * 3.2, -.49, -2.1), (s_ * 3.14, -1.6, -2.1), LEDX, 80, size=.08, size_y=3., glossy=False)
    box('Under strip', (0, -.47, -3.7), (3.05, .006, .012), glow('strip', LED, 3.))
    # the mat: neoprene with a stitched rim
    m = Mat('mat', (.06, .066, .08), .8, 0., spec=.3)
    c = m.coords()
    a = [m.n('ShaderNodeTexWave', Scale=52., wave_type='BANDS', bands_direction=d) for d in 'XY']
    x = m.n('ShaderNodeMath', operation='MULTIPLY')
    for w, i in zip(a, (0, 1)):
        m.link(c, w.inputs['Vector']).link(w.outputs[1], x.inputs[i])
    b = m.n('ShaderNodeBump', Strength=.35, Distance=.006)
    m.link(x.outputs[0], b.inputs['Height']).link(b.outputs[0], 'Normal')
    m.set('Sheen Weight', .03)
    plate('Mat', rrect(2.55, 1.675, .13, 8), [], .018, .007, m.m, flat(0, .018, -2.175))
    st = []
    for i in range(84):
        for z in (-3.78, -.57):
            st.append(((-2.42 + i * .0583, .0185, z), (.019, .003, .0045), 0, .002))
    for i in range(54):
        for s_ in (-1, 1):
            st.append(((s_ * 2.48, .0185, -3.72 + i * .0583), (.0045, .003, .019), 0, .002))
    boxes('Stitches', st, [Mat('thread', (.2, .27, .36) if not cream else (.45, .38, .27), .7).m])


def shells():
    """The computer's plastics, by look."""
    if cream:
        shell = Mat('shell', (.78, .71, .575), .44, 0., spec=.45).grain(340, .09, .07).dirt((.38, .29, .17), .16, .5).m
        inner = Mat('inner', (.33, .295, .24), .5).grain(340, .07, .05).m
        cap, cap2 = (.80, .745, .63), (.53, .50, .45)
        return dict(shell=shell, inner=inner, dark=Mat('recess', (.05, .045, .04), .6).m, trim=Mat('trim', (.45, .4, .32), .4).m, cap=cap, cap2=cap2, badge=Mat('badge', (.17, .15, .13), .4, .2).m)
    if clearlook:
        shell = clear('shell', (.72, .84, .92), .08, .9, .5, .13)
        inner = Mat('inner', (.09, .1, .125), .3, .3).m
        return dict(shell=shell, inner=inner, dark=Mat('recess', (.012, .014, .02), .5).m, trim=Mat('trim', (.6, .66, .74), .22, 1.).m, cap=(.13, .145, .175), cap2=(.09, .1, .125), badge=Mat('badge', (.86, .9, .95), .5, 0.).set('Emission Color', (.7, .85, 1., 1)).set('Emission Strength', .12).m)
    shell = Mat('shell', (.215, .235, .285), .38, .25, coat=.2).grain(300, .06, .07).m
    inner = Mat('inner', (.095, .105, .13), .38, .15).m
    return dict(shell=shell, inner=inner, dark=Mat('recess', (.01, .012, .016), .6).m, trim=Mat('trim', (.45, .55, .75), .22, 1.).m, cap=(.205, .222, .265), cap2=(.125, .138, .17), badge=Mat('badge', (.72, .78, .88), .4, .25).m)


def fillet(hx, y0, y1, r, z0, z1, n=5, corner=.17, out=True):
    """Rings rolling round an edge: from the side at z0 to the face at z1, `r` in."""
    g = []
    for i in range(n + 1):
        a = math.pi / 2 * i / n
        k = r * (1 - math.cos(a)) if out else r * math.sin(a)
        g.append(fring(hx - k, y0 + k, y1 - k, max(.01, corner - k), z0 + (z1 - z0) * math.sin(a)))
    return g


def monitor(s):
    x, y0, y1 = 2.35, DTOP + .012, YTOP
    # the bezel: a rounded frame falling in a soft funnel to the glass
    g = [fring(x, y0, y1, .17, F + .36)] + fillet(x, y0, y1, .055, F + .055, F)
    lip = .1
    for i in range(6):  # over the inner lip
        a = math.pi / 2 * i / 5
        k = lip * (1 - math.sin(a) * .3)
        g.append(fring(GW / 2 + k, GBOT - k, GTOP + k, .17, F + .035 * (1 - math.cos(a))))
    g += [fring(GW / 2 + .004, GBOT - .004, GTOP + .004, .12, F + .115), fring(GW / 2 + .004, GBOT - .004, GTOP + .004, .12, F + .2)]
    loft('Bezel', g, s['shell'], (False, False), 50)
    # the glass's gasket, and a hair of LED light round it (the 2D machine's neon-edged screen)
    funnel = Mat('gasket', (.012, .013, .017), .5).m
    loft('Gasket', [fring(GW / 2 + .012, GBOT - .012, GTOP + .012, .12, F + .098), fring(GW / 2 - .03, GBOT + .03, GTOP - .03, .1, F + .1), fring(GW / 2 - .035, GBOT + .035, GTOP - .035, .1, F + .13)], funnel, (False, False), 30)
    pipe = glow('pipe', LED, 2.2 if not cream else 1.2)
    loft('Light pipe', [fring(GW / 2 + .0625, GBOT - .0625, GTOP + .0625, .152, F + .0365), fring(GW / 2 + .0545, GBOT - .0545, GTOP + .0545, .147, F + .0405)], pipe, (False, False))
    # the housing behind: a seam, then drawn in to the back
    if not clearlook:
        g = [fring(x - .05, y0 + .02, y1 - .05, .15, F + .3), fring(x - .05, y0 + .02, y1 - .05, .15, F + .95)]
        for t in (.25, .5, .75, 1.):
            k = t * t * (3 - 2 * t)
            g.append(fring(x - .05 - .7 * k, y0 + .02 + .25 * k, y1 - .05 - .4 * k, .15 + .1 * k, F + .95 + 1.1 * t))
        loft('Housing', g, s['shell'], (True, True), 40)
        box('Seam', (0, y1 - .045, F + .345), (x - .12, .006, .008), s['dark'])
        boxes('Top vents', [((-1.7 + i * .1, y1 - .052, F + .66), (.028, .006, .2), 0, .004) for i in range(35)], [s['dark']])
    else:
        inside(s)
    # the chin: the badge, a grille, two knobs, the power key
    cy, z = (GBOT + DTOP) / 2 - .035, F
    if cream:
        for i, c in enumerate((GOLD, (.9, .36, .3), (.36, .55, .95), (.3, .75, .8))):
            box('Stripe', (-2.12 + i * .034, cy, z - .002), (.012, .042, .004), Mat('stripe', c, .4).m, .003)
        text('Badge', 'ARENA CRT-14', .098, s['badge'], front(-1.96, cy - .004, z - .003))
    else:
        text('Badge', 'ARENA CRT-14', .1, s['badge'], front(-2.13, cy - .004, z - .003))
    if not clearlook:
        boxes('Grille', [((.35 + i * .048, cy, z + .0015), (.0125, .05, .006), 0, .005) for i in range(20)], [s['dark']])
    for kx in (1.52, 1.72):
        rod('Knob ring', (kx, cy, z + .01), (kx, cy, z - .004), .062, s['dark'], .003)
        rod('Knob', (kx, cy, z + .01), (kx, cy, z - .045), .046, s['trim'] if not cream else s['inner'], .008)
        box('Knob mark', (kx, cy + .026, z - .046), (.005, .014, .002), glow('knob mark', LED, 1.5))
    plate('Power key', rrect(.085, .046, .02, 4), [], .03, .008, s['inner'], front(2.02, cy, z - .022))
    rod('Power light', (2.02, cy, z - .02), (2.02, cy, z - .026), .014, glow('power', GREEN, 6.))
    if not cream and not clearlook:
        box('Chin line', (0, y1 - .055, F - .001), (x - .16, .004, .003), s['trim'], .002)


def inside(s):
    """The clear look's insides: the tube with its steel band and copper yoke, boards with their parts, light along the edges."""
    steel = Mat('steel', (.55, .6, .66), .3, 1.).brushed(0, .1).m
    copper = Mat('copper', (.85, .42, .2), .3, 1.).brushed(0, .3).m
    board = Mat('board', (.05, .36, .36), .42, .05, coat=.3).m
    chip = Mat('chip', (.07, .075, .085), .4).m
    gold = Mat('gold', (.9, .68, .3), .25, 1.).m
    tubeglass = Mat('tube back', (.035, .045, .055), .12, .2, coat=.8).m
    x = GW / 2
    plate('Band', rrect(x + .1, GH / 2 + .1, .16, 8, 0, GY), [rrect(x + .012, GH / 2 + .012, .12, 8, 0, GY)], .1, .012, steel, front(0, 0, F + .14))
    g = [fring(x + .02, GBOT - .02, GTOP + .02, .16, F + .2), fring(x - .1, GBOT + .1, GTOP - .1, .3, F + .5), fring(1.2, GY - .75, GY + .75, .6, F + 1.2), fring(.35, GY - .35, GY + .35, .35, F + 1.7), fring(.18, GY - .18, GY + .18, .18, F + 1.9), fring(.18, GY - .18, GY + .18, .18, F + 2.3)]
    loft('Tube', g, tubeglass, (True, True), 60)
    for i in range(9):
        r = .5 + i * .06
        tube('Yoke', [(r * math.cos(a * math.pi / 12), GY + r * math.sin(a * math.pi / 12), F + 1.66 - i * .045) for a in range(24)], .03, copper, True)
    # the chin's board, seen through the front
    cy = (GBOT + DTOP) / 2
    box('Chin board', (0, cy, F + .16), (2.2, .13, .012), board, .004)
    p = []
    for i in range(46):
        w, h = rnd.choice(((.05, .03), (.03, .05), (.09, .045), (.02, .02)))
        p.append(((rnd.uniform(-2.1, 2.1), cy + rnd.uniform(-.09, .09), F + .14), (w, h * .8, .014), rnd.choice((0, 0, 1)), .004))
    boxes('Chips', p, [chip, gold])
    for i in range(9):
        cx = -1.9 + i * .47 + rnd.uniform(-.1, .1)
        rod('Can', (cx, cy - .02, F + .14), (cx, cy - .02, F + .07), .035, steel if i % 2 else Mat('can', (.05, .1, .2), .35).m, .006)
    traces(cy, F + .147, 2.2, .13, gold)
    boxes('Board lights', [((x_, cy - .1, F + .13), (.012, .008, .008), i % 3 != 1, 0) for i, x_ in enumerate((-1.5, -1.05, -.2, .6, 1.2, 1.9))], [glow('bl', AMBER, 9., sample=False), glow('bl', GREEN, 9., sample=False)])
    light('chin light', 'AREA', (0, GBOT + .02, F + .04), (0, cy - .1, F + .16), lin((.85, .95, 1.)), 7, size=4.2, size_y=.04, glossy=False)
    light('top light', 'AREA', (0, YTOP - .04, F + .06), (0, YTOP - .3, F + .2), lin((.85, .95, 1.)), 4, size=4.2, size_y=.04, glossy=False)
    for s_ in (-1, 1):
        light('side light', 'AREA', (s_ * 2.33, GY, F + .04), (s_ * 2.22, GY, F + .2), lin((.85, .95, 1.)), 3, size=.04, size_y=GH, glossy=False)
    # the side columns: ribbon and coils, and the light running up them
    for s_ in (-1, 1):
        box('Side board', (s_ * 2.27, GY, F + .2), (.05, GH / 2, .01), board, .003)
        boxes('Side parts', [((s_ * 2.27 + rnd.uniform(-.02, .02), GBOT + .1 + i * .115, F + .18), (.022, rnd.uniform(.012, .035), .014), rnd.choice((0, 0, 1)), .003) for i in range(20)], [chip, gold])
        box('Edge light', (s_ * 2.318, GY, F + .1), (.006, GH / 2 + .1, .006), glow('edge', LED, 5., camera=1.6))
    box('Edge light', (0, YTOP - .035, F + .1), (2.2, .006, .006), glow('edge', LED, 5., camera=1.6))
    box('Top board', (0, YTOP - .1, F + .2), (2.2, .05, .01), board, .003)


def traces(cy, z, hx, hy, gold):
    """Gold tracks running along a board."""
    p = []
    for i in range(70):
        w = rnd.uniform(.05, .3)
        p.append(((rnd.uniform(-hx + w, hx - w), cy + rnd.uniform(-hy, hy) * .95, z), (w, .0022, .001), 0, 0))
    boxes('Tracks', p, [gold])


PORT = (-1.675, .235)  # the keyboard's socket on the drive's front (the cream look)


def drive(s):
    x, y1, z0 = 1.9, DTOP, DF
    # the case: a rounded box; its front is a panel with real openings: the disk bay, the grille either side
    if not clearlook:
        loft('Drive', [fring(x, .03, y1, .09, z0 + 2.), fring(x, .03, y1, .09, z0 + .07)] + fillet(x, .03, y1, .03, z0 + .03, z0 + .012, corner=.09), s['shell'], (True, False), 40)
    else:
        box('Drive back', (0, .33, z0 + 1.2), (1.8, .28, .6), Mat('drive back', (.05, .058, .07), .5).m)
        gold, chip = Mat('gold', (.9, .68, .3), .25, 1.).m, Mat('chip', (.07, .075, .085), .4).m
        box('Drive board', (0, .33, z0 + .34), (1.8, .27, .012), Mat('board', (.05, .36, .36), .42, .05, coat=.3).m, .004)
        traces(.33, z0 + .327, 1.8, .26, gold)
        boxes('Drive chips', [((rnd.uniform(-1.7, 1.7), rnd.uniform(.1, .56), z0 + .31), rnd.choice(((.09, .05, .02), (.05, .05, .025), (.03, .04, .02))), rnd.choice((0, 0, 1)), .004) for i in range(26)], [chip, gold])
        light('drive light', 'AREA', (0, .6, z0 + .12), (0, .2, z0 + .34), lin((.85, .95, 1.)), 8, size=3.5, size_y=.06, glossy=False)
        loft('Drive', [fring(x, .03, y1, .09, z0 + 2.), fring(x, .03, y1, .09, z0 + .07)] + fillet(x, .03, y1, .03, z0 + .03, z0 + .012, corner=.09), s['shell'], (False, False), 40)
    bay = rrect(.8, .17, .05, 5, 0, .37)
    vents = []
    if not clearlook:
        for sx in (-1, 1):
            for i in range(5):
                if cream and sx < 0:  # (shorter: the keyboard's port is beside them)
                    vents.append(rrect(.255, .0125, .012, 4, -1.255, .15 + i * .05))
                else:
                    vents.append(rrect(.36, .0125, .012, 4, sx * 1.36, .15 + i * .05))
    front_m = s['shell']
    plate('Drive front', rrect(x - .035, (y1 - .1) / 2, .07, 6, 0, (y1 + .03) / 2), [bay] + vents, .035, .008, front_m, front(0, 0, z0 - .008))
    if not clearlook:
        for sx in (-1, 1):
            box('Drive dark', (sx * 1.36, .26, z0 + .06), (.45, .2, .01), s['dark'])
    # the floppy bay: a sunk face, a chamfered mouth lit from inside, the eject key, the two lights
    sl = .4
    mouth = rrect(.645, .034, .02, 4, -.0, sl + .015)
    plate('Bay', rrect(.795, .165, .046, 5, 0, .37), [mouth], .02, .004, s['inner'], front(0, 0, z0 + .004))
    loft('Mouth', [fring(.645, sl - .019, sl + .049, .02, z0 + .004, 4), fring(.6, sl - .003, sl + .033, .012, z0 + .05, 4), fring(.6, sl - .003, sl + .033, .012, z0 + .3, 4)], s['dark'], (False, False), 30)
    box('Slot light', (0, sl + .015, z0 + .12), (.6, .02, .004), glow('slot', LED, 22., camera=6.))
    light('slot', 'SPOT', (0, sl + .01, z0 - .05), (0, .1, -2.35), LEDX, 16, size=.08, angle=95, blend=.9, glossy=False)
    ray()
    box('Slot lip', (0, sl - .024, z0 - .004), (.62, .004, .008), s['trim'], .003)
    plate('Eject', rrect(.085, .03, .012, 4), [], .03, .006, s['trim'] if not cream else s['shell'], front(.66, .27, z0 - .016))
    rod('Read light', (-.7, .27, z0 + .01), (-.7, .27, z0 - .006), .014, glow('read', AMBER, 1.1), .003)
    rod('Ready light', (-.63, .27, z0 + .01), (-.63, .27, z0 - .006), .014, glow('ready', GREEN, .5), .003)
    text('Bay text', '3.5"  HD', .055, s['badge'], front(-.55, .27, z0 + .002), depth=.0015)
    # either side: the badge, an activity ladder
    ty = .5
    text('Drive badge', 'ARENA HD-1', .1, s['badge'], front(-1.72, ty, z0 - .01))
    text('Drive badge', 'DRIVE A:', .06, s['badge'], front(-1.16, ty - .003, z0 - .01), depth=.002)
    boxes('Ladder', [((1.12 + i * .06, ty, z0 - .008), (.02, .022, .004), 0 if i < 5 else 1, .003) for i in range(8)],
          [glow('ladder on', LED, 3.5), Mat('ladder off', (.03, .05, .06), .3).m])
    rod('Drive power', (1.7, ty, z0 + .01), (1.7, ty, z0 - .012), .022, glow('dpower', GREEN, 5.), .004)
    if cream:  # the keyboard's port: a dark socket in a raised ring, named
        px, py = PORT
        rod('Port ring', (px, py, z0 + .01), (px, py, z0 - .024), .098, s['inner'], .008)
        rod('Port hole', (px, py, z0 + .01), (px, py, z0 - .026), .078, s['dark'], 0)
        text('Port text', 'KEYBOARD', .042, s['badge'], front(px, py + .135, z0 - .01), depth=.0015, align='CENTER')
    for sx in (-1, 1):  # screws
        for sy in (.09, .585):
            if clearlook or sy < .2:
                rod('Screw', (sx * 1.8, sy, z0), (sx * 1.8, sy, z0 - .012), .022, s['trim'], .004)
    if clearlook:  # two fans behind the front, rings lit
        for sx in (-1, 1):
            c = (sx * 1.36, .225, z0 + .1)  # (low and small enough to clear the badge and the ladder)
            torus('Fan ring', c, .145, .01, glow('fan', LED, 7., camera=3.2))
            torus('Fan frame', (c[0], c[1], c[2] + .02), .165, .016, s['inner'])
            rod('Fan hub', (c[0], c[1], c[2] + .02), (c[0], c[1], c[2] - .03), .042, Mat('hub', (.06, .07, .085), .3, .5).m, .008)
            for b in range(7):
                a = b * 2 * math.pi / 7 + .3
                o = box('Blade', (0, 0, 0), (.044, .025, .003), Mat('blade', (.5, .58, .66), .3).m, .002)
                o.matrix_world = Matrix.Translation(P(c[0] + .086 * math.cos(a), c[1] + .086 * math.sin(a), c[2])) @ Matrix.Rotation(-a, 4, 'Y') @ Matrix.Rotation(.6, 4, 'X')
        box('Drive edge light', (0, .055, z0 + .05), (1.75, .005, .005), glow('dedge', LED, 7., camera=3.5))
    for sx in (-1, 1):
        rod('Foot', (sx * 1.6, .018, z0 + .25), (sx * 1.6, .045, z0 + .25), .09, s['dark'], .006)


def keyboard(s):
    cz, hx, hz = KB[2], TW / 2 + .17, KD / 2 + .17
    case = s['shell'] if not clearlook else clear('kb case', (.68, .8, .88), .08, .9, .5, .13)
    q = .022
    X = lambda c: KB[0] - TW / 2 + c * U
    zt = lambda row: KD / 2 - (row + .35 if row else 0) * U + q
    zb = lambda row: zt(row) - U - 2 * q
    hole = [(X(0) - q, zb(5)), (X(18) + q, zb(5)), (X(18) + q, zt(5)), (X(17) + q, zt(5)), (X(17) + q, zt(4)), (X(16) - q, zt(4)), (X(16) - q, zt(5)), (X(15) + q, zt(5)),
            (X(15) + q, zb(1)), (X(16) + q, zb(1)), (X(16) + q, zt(1)), (X(15) + q, zt(1)), (X(15) + q, zt(0)), (X(0) - q, zt(0))]
    plate('Keyboard', rrect(hx, hz, .1, 7, KB[0], 0), [hole], .135, .012, case, flat(0, .178, cz))
    text('Keyboard badge', 'ARENA  KB-1', .075, s['badge'], flat(X(16.05), .1785, cz + zt(0) - .1), depth=.0015)
    for i, c in enumerate((GREEN, None, None)):
        rod('Key light', (X(16.2) + i * .1, .17, cz + zt(2) - .12), (X(16.2) + i * .1, .1815, cz + zt(2) - .12), .014, glow('klight', c, 5.) if c else s['dark'], 0)
    plate('Keyboard foot', rrect(hx - .03, hz - .03, .08, 7, KB[0], 0), [], .03, .006, s['dark'], flat(0, .045, cz))
    # the plate under the keys, lit
    plate('Backlight', hole, [], .006, .001, glow('backlight', LED, 1.5 if not cream else .9), flat(0, .104, cz))
    box('Keyboard board', (KB[0], .07, cz), (hx - .08, .006, hz - .08), Mat('kb board', (.05, .14, .16), .4, .1).m)
    box('Lip light', (KB[0], .03, cz - hz + .03), (hx - .12, .004, .006), glow('lip', LED, 6., camera=3.))
    if clearlook:
        box('Case light', (KB[0], .06, cz - hz + .05), (hx - .1, .004, .004), glow('case light', LED, 8., camera=4.))
    # the caps: drawn in toward the top, dished, their legends shining through (printed, on the cream one)
    mats = []
    for c in (s['cap'], s['cap2']):
        m = Mat('cap', c, .42 if not cream else .5, 0., spec=.45)
        i = m.picture(T('keys.png'))
        x = m.n('ShaderNodeMix', data_type='RGBA')
        x.inputs[6].default_value = (*lin(c), 1)
        m.link(i.outputs[1], x.inputs[0])
        if cream:  # dark print, the lit keys' own colours kept
            hv = m.n('ShaderNodeHueSaturation')
            hv.inputs['Saturation'].default_value = 1.9
            hv.inputs['Value'].default_value = .3
            m.link(i.outputs[0], hv.inputs['Color']).link(hv.outputs[0], x.inputs[7])
        else:
            m.link(i.outputs[0], x.inputs[7])
            m.link(i.outputs[0], 'Emission Color')
            k = m.n('ShaderNodeMath', operation='MULTIPLY')
            k.inputs[1].default_value = 1.7
            m.link(i.outputs[1], k.inputs[0]).link(k.outputs[0], 'Emission Strength')
        m.link(x.outputs[2], 'Base Color')
        c_ = m.coords()
        if clearlook:  # the caps' skirts are milky: they glow toward the foot
            sp, up, ad, mc = m.n('ShaderNodeSeparateXYZ'), m.n('ShaderNodeMapRange', interpolation_type='SMOOTHSTEP'), m.n('ShaderNodeMath', operation='ADD'), m.n('ShaderNodeMix', data_type='RGBA')
            for a, v in enumerate((.25, .15, 0., .85)):
                up.inputs[a + 1].default_value = v
            m.link(c_, sp.inputs[0]).link(sp.outputs[2], up.inputs[0]).link(up.outputs[0], ad.inputs[0]).link(k.outputs[0], ad.inputs[1]).link(ad.outputs[0], 'Emission Strength')
            mc.inputs[6].default_value = (*lin(LED), 1)
            m.link(i.outputs[1], mc.inputs[0]).link(i.outputs[0], mc.inputs[7]).link(mc.outputs[2], 'Emission Color')
        f = m.n('ShaderNodeTexNoise', Scale=420., Detail=2.)
        b = m.n('ShaderNodeBump', Strength=.05, Distance=.01)
        m.link(c_, f.inputs['Vector']).link(f.outputs[0], b.inputs['Height']).link(b.outputs[0], 'Normal')
        mats.append(m.m)
    for number, k in enumerate(json.load(open(T('keys.json')))):
        x, z = key_at(k)
        w, d = k['w'] * U / 2 - .009, U / 2 - .009
        h = .285 + (.012, .012, .006, 0, .004, .01)[k['row']]
        grey = len(k['legend']) > 1 or k['row'] == 0 or k['act']
        def ring(ix, iz, y, r, back=.0):
            return [P(x + a, y, z + b + back) for a, b in rrect(max(.002, w - ix), max(.002, d - iz), r, 4)]
        g = [ring(0, 0, .135, .014), ring(.002, .002, .16, .014)]
        for i in range(5):
            a = math.pi / 2 * i / 4
            g.append(ring(.02 + .009 * (1 - math.cos(a)), .018 + .009 * (1 - math.cos(a)), h - .012 + .012 * math.sin(a), .022, .004))
        full = min(w, d) - .029
        for t in (.35, .7, .97):
            g.append(ring(.029 + full * t, .029 + full * t, h - .0075 * math.sin(t * math.pi / 2), .022 * (1 - t), .004))
        loft('Key ' + k['legend'], g, mats[1 if grey and k['w'] < 6 else 0], (False, True), 50, key_uv)['key'] = number
    if not cream:
        # the trackpad's module on its right
        mx, top = KB[0] + hx + .3, .178
        plate('Trackpad case', rrect(.292, hz, .08, 6, mx, 0), [], .135, .022, case if not clearlook else s['shell'], flat(0, top, cz))
        plate('Pad rim', rrect(.216, .416, .035, 5, mx, .12), [rrect(.2, .4, .03, 5, mx, .12)], .008, .001, glow('padrim', LED, 2.4), flat(0, top + .003, cz))
        plate('Pad', rrect(.204, .404, .03, 5, mx, .12), [], .012, .003, Mat('pad', (.014, .017, .024), .12, 0., coat=.6).m, flat(0, top + .006, cz))
        for sx in (-1, 1):
            plate('Pad button', rrect(.096, .062, .02, 4, mx + sx * .105, -hz + .13), [], .024, .007, s['inner'] if not cream else Mat('pb', s['cap2'], .5).m, flat(0, top + .016, cz))
        rod('Pad dot', (mx + .06, top + .006, cz + .2), (mx + .06, top + .0085, cz + .2), .02, glow('dot', (.8, .97, 1.), 6.), 0)
    if cream:
        coiled_lead(s)
    else:  # its coiled lead, from the back round to the drive
        pts = []
        n = 26
        for i in range(n * 10 + 1):
            t = i / (n * 10)
            a = t * n * 2 * math.pi
            x, z = -1.72 - .42 * math.sin(t * math.pi * .5), -1.87 + .55 * t ** 1.5
            dx, dz = -.42 * .5 * math.pi * math.cos(t * math.pi * .5), .55 * 1.5 * t ** .5
            l = math.hypot(dx, dz)
            nx, nz = -dz / l, dx / l
            r = .036 * min(1, t * 12, (1 - t) * 12)
            pts.append((x + nx * r * math.cos(a), .062 + r * math.sin(a), z + nz * r * math.cos(a)))
        tube('Lead', pts, .0125, s['dark'] if not cream else s['inner'], res=3)
        tube('Lead plug', [(-1.72, .1, -1.98), (-1.72, .08, -1.92), (-1.72, .062, -1.87)], .02, s['dark'])


def coiled_lead(s):
    """The cream keyboard's lead: out of a boot in its back edge, coiled over the mat, up into the plug in the drive's front (PORT)."""
    px, py = PORT
    zb = KB[2] + KD / 2 + .17
    way = [(-2.06, .112, zb + .06), (-2.065, .104, zb + .12), (-2.14, .066, zb + .22), (-2.13, .064, zb + .34), (-2.0, .064, zb + .36), (-1.87, .072, zb + .25),
           (-1.75, .12, zb + .17), (px, .2, zb + .18), (px, py, DF - .23), (px, py, DF - .17)]
    def at(t):  # Catmull-Rom through them
        t = min(max(t, 0), 1) * (len(way) - 1)
        i = min(int(t), len(way) - 2)
        a, b, c, d = (Vector(way[min(max(i + k, 0), len(way) - 1)]) for k in (-1, 0, 1, 2))
        u = t - i
        return .5 * (2 * b + (c - a) * u + (2 * a - 5 * b + 4 * c - d) * u * u + (3 * b - a - 3 * c + d) * u ** 3)
    steps = 1200
    line = [at(i / steps) for i in range(steps + 1)]
    far = [0.]
    for a, b in zip(line, line[1:]):
        far.append(far[-1] + (b - a).length)
    pts, turn, pitch = [], 0., .0265
    for i in range(0, steps + 1, 2):
        d = (line[min(i + 1, steps)] - line[max(i - 1, 0)]).normalized()
        side = d.cross(Vector((0, 1, 0))).normalized()
        up = side.cross(d)
        r = .034 * min(1, max(0, far[i] - .03) * 12, max(0, far[-1] - far[i] - .05) * 12)   # straight where it goes in, both ends
        turn = far[i] / pitch * 2 * math.pi
        pts.append(line[i] + side * (r * math.cos(turn)) + up * (r * math.sin(turn)))
    tube('Lead', pts, .0125, s['inner'], res=3)
    rod('Lead boot', (way[0][0], way[0][1], zb - .01), (way[0][0], way[0][1], zb + .07), .034, s['dark'], .008)
    grey = Mat('plug', s['cap2'], .5, 0., spec=.45).m
    rod('Lead plug', (px, py, DF - .02), (px, py, DF - .125), .07, grey, .012)
    rod('Lead plug', (px, py, DF - .12), (px, py, DF - .165), .045, grey, .01)
    rod('Lead plug', (px, py, DF - .16), (px, py, DF - .2), .027, s['dark'], .006)


MOUSE = (2.1, .02, -2.76)  # its middle, on the mat right of the keyboard (DeskMouse.cs)


def mouse(s):
    """The cream computer's mouse: a boxy two-button one, its buttons cut from the same shell, and its lead round to the back of the drive."""
    hx, hz, low = .28, .5, .1
    x0, y0, z0 = MOUSE
    top = lambda z: .30 + .035 * math.cos((z + .18) * 2.4) - .055 * max(0, z + .1) - .03 * max(0, -.25 - z) * 2   # its back, from palm to buttons
    grey = Mat('mouse grey', s['cap2'], .5, 0., spec=.45).grain(420, .05, .05).m
    def dome(name, mat, cuts, lift=0.):
        """The upper shell, or the piece of it on the kept side of each cut ((point, normal) in x and z)."""
        rings = [[P(a, low + .004, b) for a, b in rrect(hx, hz, .15, 10)], [P(a, .17, b) for a, b in rrect(hx - .004, hz - .006, .15, 10)]]
        for i in range(9):  # over the shoulder
            a = math.pi / 2 * i / 8
            k = .085 * (1 - math.cos(a))
            rings.append([P(q, top(w) - .085 * (1 - math.sin(a)) + lift, w) for q, w in rrect(hx - .006 - k, hz - .01 - k * 1.1, max(.02, .15 - k), 10)])
        for f in (.8, .55, .3, .08):
            rings.append([P(q, top(w) + .016 * (1 - f * f) + lift, w) for q, w in rrect((hx - .091) * f, (hz - .104) * f, .065 * f, 10)])
        o = loft(name, rings, mat, (True, True), 180)
        bm = bmesh.new()
        bm.from_mesh(o.data)
        for (px, pz), (nx, nz) in cuts:
            g = bmesh.ops.bisect_plane(bm, geom=bm.verts[:] + bm.edges[:] + bm.faces[:], plane_co=P(px, 0, pz), plane_no=P(nx, 0, nz), clear_outer=True)
            bmesh.ops.holes_fill(bm, edges=[e for e in g['geom_cut'] if isinstance(e, bmesh.types.BMEdge)])
        bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
        bm.to_mesh(o.data)
        bm.free()
        o.modifiers.clear()
        v = o.modifiers.new('edge', 'BEVEL')
        v.width, v.segments, v.limit_method, v.angle_limit, v.harden_normals = .007, 2, 'ANGLE', math.radians(50), False
        smooth(o, 40)
        o.location = P(*MOUSE)
        return o
    seam, gap = .06, .007
    dome('Mouse body', s['shell'], [((0, seam - gap), (0, 1))])
    dome('Mouse left', grey, [((0, seam), (0, -1)), ((-gap / 2, 0), (1, 0))])
    dome('Mouse right', grey, [((0, seam), (0, -1)), ((gap / 2, 0), (-1, 0))])
    plate('Mouse core', rrect(hx - .03, hz - .03, .13, 8), [], .13, .01, s['dark'], flat(x0, y0 + .2, z0))
    plate('Mouse foot', rrect(hx - .003, hz - .003, .15, 10), [], low, .012, s['shell'], flat(x0, y0 + low, z0))
    for i, c in enumerate((GOLD, (.9, .36, .3), (.36, .55, .95), (.3, .75, .8))):   # the monitor's stripes, small
        o = box('Mouse stripe', (0, 0, 0), (.0085, .0015, .024), Mat('stripe', c, .4).m, .001)
        o.location = P(x0 - .03 + i * .02, y0 + top(-.3) + .0125, z0 - .3)
        o.rotation_euler = (math.radians(-7), 0, 0)
    tube('Mouse boot', [(x0, y0 + .1, z0 + hz - .03), (x0, y0 + .098, z0 + hz + .04), (x0, y0 + .09, z0 + hz + .1)], .026, s['inner'])
    tube('Mouse lead', LEAD, .0165, s['inner'], res=3)


LEAD = [(2.1, .118, -2.25), (2.1, .105, -2.12), (2.12, .05, -1.98), (2.2, .037, -1.8), (2.32, .035, -1.55), (2.33, .035, -1.28), (2.2, .035, -1.0), (2.04, .035, -.8), (1.96, .06, -.62), (1.9, .12, -.45)]


RACK = (-2.95, 0, -1.05)
SLOTS = [-.395 + i * .1035 for i in range(8)]   # where a disk's foot stands, from the rack's middle (DeskRack.cs's RackSlotZ)
LEAN = 9.65                                     # how far the disks and the slots lean back, degrees


def caddy(s):
    """The cream computer's disk box: the same plastic, open in front, its sides rising to the back; eight slots cut by leaning dividers, a disk
    standing in each (the game's own: DeskRack.cs)."""
    x, _, z = RACK
    hx, hz, t, low, high = .36, .48, .022, .165, .35
    def side(y0, y1, n=10):  # a side seen from the right: low in front, a soft rise to the back
        top = [(-hz + 2 * hz * i / n, y0 + (y1 - y0) * (lambda k: k * k * (3 - 2 * k))(min(1, i / n * 1.15))) for i in range(n + 1)]
        return [(-hz, .012), (hz, .012)] + top[::-1]
    for sx in (-1, 1):
        plate('Rack wall', side(low, high), [], t * 2, .009, s['shell'], Matrix.Translation(P(x + sx * (hx - t) + t, 0, z)) @ Matrix.Rotation(math.pi / 2, 4, 'Z') @ Matrix.Rotation(math.pi / 2, 4, 'X'))
    plate('Rack wall', rrect(hx - t, (high - .012) / 2, .012, 3, 0, (high + .012) / 2), [], t * 2, .009, s['shell'], front(x, 0, z + hz - t * 2))
    plate('Rack wall', rrect(hx - t, (low - .012) / 2, .012, 3, 0, (low + .012) / 2), [], t * 2, .009, s['shell'], front(x, 0, z - hz))
    box('Rack floor', (x, .03, z), (hx - t, .013, hz - t), s['dark'])
    box('Rack foot', (x, .007, z), (hx - .03, .007, hz - .03), s['dark'])
    for i, q in enumerate(SLOTS):
        h = .115 + .15 * i / 7
        a = front(x, .042, z + q + .034) @ Matrix.Rotation(math.radians(-LEAN), 4, 'X')
        plate('Rack divider', rrect(hx - t * 2 + .004, h / 2, .02, 4, 0, h / 2), [], .014, .004, s['inner'], a)
    for i, c in enumerate((GOLD, (.9, .36, .3), (.36, .55, .95), (.3, .75, .8))):   # the monitor's stripes, and its name
        box('Rack stripe', (x - .285 + i * .024, .082, z - hz - .001), (.0085, .03, .003), Mat('stripe', c, .4).m, .002)
    text('Rack text', 'DISKS', .075, s['badge'], front(x - .175, .08, z - hz - .002), depth=.0015)
    box('Rack rim', (x, .1375, z - hz - .001), (hx - .05, .0035, .003), glow('rrim', LED, 2.2))
    cols = [(.24, .44, .86), (.33, .36, .44), (.33, .36, .44)]
    for i in range(3):
        floppy('Rack disk', 'label%d' % i, cols[i], front(x, .045, z + SLOTS[i * 3]) @ Matrix.Rotation(math.radians(-LEAN), 4, 'X') @ Matrix.Translation((0, .29, 0)) @ Matrix.Scale(.5, 4))


def extras(s):
    dark = Mat('rack base2', (.02, .024, .03), .3, .4).m
    if cream:
        caddy(s)
    else:  # the disk rack: smoked acrylic you can see through, the profiles' disks standing in it
        r = (-2.95, 0, -1.05)
        smoke = clear('smoke', (.5, .62, .7), .04, .75, .5)
        plate('Rack foot', rrect(.36, .48, .05, 5, 0, 0), [], .035, .008, dark, flat(r[0], .036, r[2]))
        for sx in (-1, 1):
            plate('Rack side', rrect(.47, .19, .05, 5, 0, .19), [], .022, .005, smoke, Matrix.Translation(P(r[0] + sx * .345 + .011, .03, r[2])) @ Matrix.Rotation(math.pi / 2, 4, 'Z') @ Matrix.Rotation(math.pi / 2, 4, 'X'))
        plate('Rack back', rrect(.345, .25, .05, 5, 0, .25), [], .022, .005, smoke, front(r[0], .03, r[2] + .45))
        plate('Rack front', rrect(.345, .085, .03, 5, 0, .085), [], .022, .005, smoke, front(r[0], .03, r[2] - .465))
        box('Rack rim', (r[0], .2, r[2] - .455), (.325, .005, .006), glow('rrim', LED, 4.5))
        box('Rack under', (r[0], .04, r[2]), (.3, .003, .42), glow('runder', LED, 1.1))
        cols = [(.24, .44, .86), (.33, .36, .44), (.33, .36, .44)]
        for i in range(3):
            M_ = front(r[0], .345, r[2] - .33 + i * .33) @ Matrix.Rotation(math.radians(-9.6), 4, 'X') @ Matrix.Scale(.5, 4)
            floppy('Rack disk', 'label%d' % (0, 1, 2)[i], cols[i], M_)
    # the light bar: a lit core in a glass sleeve, turned metal at both ends
    b = (2.95, 0, -1.05)
    metal = Mat('turned', (.3, .34, .4), .24, 1.).m
    rod('Bar foot', (b[0], 0, b[2]), (b[0], .05, b[2]), .18, dark, .015, 48)
    rod('Bar foot', (b[0], .05, b[2]), (b[0], .11, b[2]), .075, metal, .012, 48)
    rod('Bar core', (b[0], .11, b[2]), (b[0], 1.8, b[2]), .022, glow('core', LED, 26., camera=9.))
    rod('Bar sleeve', (b[0], .1, b[2]), (b[0], 1.8, b[2]), .05, clear('sleeve', (.95, 1, 1), .03, .97, .5))
    rod('Bar cap', (b[0], 1.79, b[2]), (b[0], 1.86, b[2]), .058, metal, .012, 48)
    phone_flat(Mat('phone', (.04, .045, .055), .22, .7).m)


def disks():
    """The carousel out of the rack: DeskCarRect's own places, real disks, the outer ones turned a little toward the middle."""
    f, r, u = cam_basis(POS0, LOOK0)
    Mv = Matrix(((r.x, u.x, -f.x, 0), (r.z, u.z, -f.z, 0), (r.y, u.y, -f.y, 0), (0, 0, 0, 1)))
    for off, label, col in ((0, 0, (.24, .44, .86)), (1, 1, (.33, .36, .44)), (-1, 2, (.33, .36, .44)), (2, 2, (.33, .36, .44)), (-2, 1, (.33, .36, .44))):
        a = abs(off)
        k = (1, .6, .4)[a]
        cx, cy = 640 + (0, 265, 440)[a] * (1 if off > 0 else -1), 392 + (1 - k) * 60 + 88
        size, depth = 260 * k * .84, 3.2 + a * .12
        nx, ny = cx / 1280 * 2 - 1, 1 - cy / 720 * 2
        p = POS0 + f * depth + r * (nx * depth * TV * 16 / 9) + u * (ny * depth * TV)
        sc = size / 2 * (2 * depth * TV / 720) / .58
        floppy('Disk', 'label%d' % label, col, Matrix.Translation(P(*p)) @ Mv @ Matrix.Rotation(math.radians(-14. * off), 4, 'Y') @ Matrix.Scale(sc, 4), (.16, .05, .015)[a])
    c = POS0 + f * 2.2
    light('disk light', 'AREA', tuple(c + u * 1.4 - r * .8), tuple(POS0 + f * 3.2 - u * .35), lin((.92, .96, 1.)), 11, size=1.2, glossy=False)


def lights():
    warm = cream
    light('key', 'AREA', (-5.2, 5.6, -7.2), (.2, 1.2, -1.6), lin((1., .87, .7)) if warm else lin((1., .955, .9)), 1250 if not warm else 900, size=2.4)
    light('fill', 'AREA', (6.5, 3., -8.), (.3, 1.4, -1.5), lin((.6, .82, 1.)), 420 if not warm else 260, size=4., glossy=False)
    light('racks', 'AREA', (0, 7.5, 1.5), (0, -1.5, 7.), LEDX, 420, size=16., size_y=1.5, glossy=False)
    light('cone', 'SPOT', (0, 9, -1.9), (0, 0, -1.9), lin((.86, .94, 1.)) if not warm else lin((1., .94, .86)), 900 if not warm else 4600, size=.35, angle=40, blend=.6, glossy=False)
    light('rim', 'AREA', (-1.5, 6.2, 4.2), (0, 2.6, -.6), LEDX, 330, size=5., size_y=1.2)
    light('rim2', 'AREA', (6., 3.4, 1.5), (1.2, 1.8, -1.3), lin((.5, .6, 1.)), 120, size=1.6, glossy=False)
    light('screen', 'AREA', (0, GY - .1, F - .05), (0, GY - 1.2, F - 2.2), lin((.36, .6, 1.)), 20 if SHOT != 'menu' else 34, size=3.6, size_y=1.8, glossy=False)
    # the sheen across the tube's top: a soft card only reflections see
    m = glow('card', (.75, .9, 1.), .3)
    o = quad('Card', [(-3.4, 5.4, -5.6), (-.6, 5.4, -5.6), (-1.2, 7.4, -4.6), (-4., 7.4, -4.6)], m)
    for a in ('visible_camera', 'visible_diffuse', 'visible_shadow', 'visible_transmission'):
        setattr(o, a, False)
    beam()


def ray():
    """The slot's fan of light over the keyboard's back rows (DrawDeskSlotRay), as light in the air."""
    if SHOT not in ('main', 'carousel', 'close'):
        return
    m = bpy.data.materials.new('ray')
    m['led'] = True
    m.use_nodes = True
    t = m.node_tree
    t.nodes.clear()
    N = lambda k, **a: [x := t.nodes.new(k), [setattr(x, i, v) for i, v in a.items()]][0]
    o, a, tr, e, uv, sp = N('ShaderNodeOutputMaterial'), N('ShaderNodeAddShader'), N('ShaderNodeBsdfTransparent'), N('ShaderNodeEmission'), N('ShaderNodeTexCoord'), N('ShaderNodeSeparateXYZ')
    e.inputs[0].default_value = (*lin(LED), 1)
    t.links.new(uv.outputs['UV'], sp.inputs[0])
    far = N('ShaderNodeMath', operation='POWER')      # fades along it
    inv = N('ShaderNodeMath', operation='SUBTRACT')
    inv.inputs[0].default_value = 1.
    t.links.new(sp.outputs[1], inv.inputs[1])
    t.links.new(inv.outputs[0], far.inputs[0])
    far.inputs[1].default_value = 2.2
    mid = N('ShaderNodeMapRange', interpolation_type='SMOOTHSTEP')   # and toward its sides
    ab, su = N('ShaderNodeMath', operation='ABSOLUTE'), N('ShaderNodeMath', operation='SUBTRACT')
    su.inputs[1].default_value = .5
    t.links.new(sp.outputs[0], su.inputs[0])
    t.links.new(su.outputs[0], ab.inputs[0])
    t.links.new(ab.outputs[0], mid.inputs[0])
    for i, v in enumerate((.5, .1, 0., 1.)):
        mid.inputs[i + 1].default_value = v
    mu, st = N('ShaderNodeMath', operation='MULTIPLY'), N('ShaderNodeMath', operation='MULTIPLY')
    t.links.new(far.outputs[0], mu.inputs[0])
    t.links.new(mid.outputs[0], mu.inputs[1])
    t.links.new(mu.outputs[0], st.inputs[0])
    st.inputs[1].default_value = .5
    t.links.new(st.outputs[0], e.inputs[1])
    t.links.new(tr.outputs[0], a.inputs[0])
    t.links.new(e.outputs[0], a.inputs[1])
    t.links.new(a.outputs[0], o.inputs[0])
    m.cycles.emission_sampling = 'NONE'
    n = 12
    v, f, uvs = [], [], []
    for j in range(n + 1):
        for i in range(n + 1):
            q, k = i / n, j / n
            hw = .6 + .5 * k
            v.append(P((q * 2 - 1) * hw, .415 - .1 * k, DF - .02 - .95 * k))
            uvs.append((q, k))
    for j in range(n):
        for i in range(n):
            b = j * (n + 1) + i
            f.append((b, b + 1, b + n + 2, b + n + 1))
    me = bpy.data.meshes.new('Ray')
    me.from_pydata(v, [], f)
    l = me.uv_layers.new(name='UVMap')
    for q in me.loops:
        l.data[q.index].uv = uvs[q.vertex_index]
    c = add('Ray', me, m)
    for k in ('visible_diffuse', 'visible_glossy', 'visible_shadow', 'visible_transmission'):
        setattr(c, k, False)


def beam():
    """The overhead light's haze (DeskLightCone.cs): a cone that adds light, strongest at the top and through its middle."""
    if SHOT not in ('main', 'carousel'):
        return
    H_, n = 9., 96
    r = H_ * math.tan(math.radians(18))
    m = bpy.data.materials.new('beam')
    m.use_nodes = True
    t = m.node_tree
    t.nodes.clear()
    o = t.nodes.new('ShaderNodeOutputMaterial')
    a = t.nodes.new('ShaderNodeAddShader')
    tr, e = t.nodes.new('ShaderNodeBsdfTransparent'), t.nodes.new('ShaderNodeEmission')
    e.inputs[0].default_value = (*lin((.75, .92, 1.) if not cream else (1., .93, .82)), 1)
    g, sp = t.nodes.new('ShaderNodeTexCoord'), t.nodes.new('ShaderNodeSeparateXYZ')
    t.links.new(g.outputs['Object'], sp.inputs[0])
    up = t.nodes.new('ShaderNodeMapRange')
    for i, v in enumerate((0., 6., 0., 1.) if not cream else (.1, 5., 0., 1.)):
        up.inputs[i + 1].default_value = v
    t.links.new(sp.outputs[2], up.inputs[0])
    lw = t.nodes.new('ShaderNodeLayerWeight')
    lw.inputs[0].default_value = .5
    f = t.nodes.new('ShaderNodeMath')
    f.operation = 'SUBTRACT'
    f.inputs[0].default_value = 1.
    t.links.new(lw.outputs['Facing'], f.inputs[1])
    p1, p2, mu, st = (t.nodes.new('ShaderNodeMath') for _ in range(4))
    p1.operation = p2.operation = 'POWER'
    p1.inputs[1].default_value, p2.inputs[1].default_value = (1.6, 2.2) if not cream else (1.25, 1.5)
    t.links.new(up.outputs[0], p1.inputs[0])
    t.links.new(f.outputs[0], p2.inputs[0])
    mu.operation = st.operation = 'MULTIPLY'
    t.links.new(p1.outputs[0], mu.inputs[0])
    t.links.new(p2.outputs[0], mu.inputs[1])
    t.links.new(mu.outputs[0], st.inputs[0])
    st.inputs[1].default_value = .42 if not cream else .19
    t.links.new(st.outputs[0], e.inputs[1])
    t.links.new(tr.outputs[0], a.inputs[0])
    t.links.new(e.outputs[0], a.inputs[1])
    t.links.new(a.outputs[0], o.inputs[0])
    m.cycles.emission_sampling = 'NONE'
    ring = lambda y: [P(r * (1 - y / H_) * math.cos(i * 2 * math.pi / n), y, -1.9 + r * (1 - y / H_) * math.sin(i * 2 * math.pi / n)) for i in range(n)]
    c = loft('Beam', [ring(.0), ring(3.), ring(6.), ring(8.9)], m, (False, False), 90)
    dim = m.copy()  # the half in front of the monitor, much fainter
    for x in dim.node_tree.nodes:
        if x.type == 'MATH' and x.operation == 'MULTIPLY' and not x.inputs[1].is_linked:
            x.inputs[1].default_value *= .16 if not cream else 1.35   # (the cream one's comes down over the computer)
    c.data.materials.append(dim)
    for q in c.data.polygons:
        q.material_index = 1 if q.center.y < -1.2 else 0
    for k in ('visible_diffuse', 'visible_glossy', 'visible_shadow', 'visible_transmission'):
        setattr(c, k, False)


def group(name):
    """Everything built since the last call is this group's (the layers bake.py renders)."""
    for o in bpy.data.objects:
        if 'group' not in o:
            o['group'] = name


# --- build and render -------------------------------------------------------------------------------------------------------------------

t0 = time.time()
camera()
w = bpy.data.worlds.new('w')
S.world = w
w.use_nodes = True
bg = w.node_tree.nodes.get('Background') or w.node_tree.nodes.new('ShaderNodeBackground')
if not bg.outputs[0].is_linked:
    o = w.node_tree.nodes.get('World Output') or w.node_tree.nodes.new('ShaderNodeOutputWorld')
    w.node_tree.links.new(bg.outputs[0], o.inputs[0])
bg.inputs[0].default_value = (*lin((.07, .08, .12)), 1)
bg.inputs[1].default_value = 1. if LOOK == 'today' else .5
w.mist_settings.start, w.mist_settings.depth, w.mist_settings.falloff = 11., 14., 'LINEAR'
if LOOK == 'today':
    today()
else:
    group('')
    for name, make in (('room', room), ('stand', stand), ('glass', lambda: glass_('menu' if SHOT == 'menu' else 'standby', 3.4 if SHOT != 'menu' else 1.2))):
        make()
        group(name)
    s = shells()
    for name, make in (('monitor', monitor), ('drive', drive), ('keyboard', keyboard), ('mouse', mouse if cream else None), ('extras', extras)):
        if make:
            make(s)
            group(name)
    lights()
    group('lights')
if SHOT == 'carousel':
    disks()
if E('HIDE'):
    for o in list(bpy.data.objects):
        if any(o.name.startswith(h) for h in E('HIDE').split(',')):
            bpy.data.objects.remove(o)
if PART:  # one kind of light only
    for l in bpy.data.lights:
        if bool(l.get('led')) != (PART == 'led'):
            l.energy = 0.
    for m in bpy.data.materials:
        if m.node_tree and bool(m.get('led')) != (PART == 'led'):
            for n in m.node_tree.nodes:
                if n.type == 'EMISSION' or n.type == 'BSDF_PRINCIPLED':
                    k = n.inputs['Strength' if n.type == 'EMISSION' else 'Emission Strength']
                    for x in list(k.links):
                        m.node_tree.links.remove(x)
                    k.default_value = 0.
    if PART == 'led':
        bg.inputs[1].default_value = 0.
if E('BLEND'):
    bpy.ops.wm.save_as_mainfile(filepath=os.path.abspath(E('BLEND')))
r = S.render
r.engine = 'CYCLES'
r.resolution_x, r.resolution_y, r.resolution_percentage = W, W * 9 // 16, 100
c = S.cycles
c.device, c.samples, c.use_adaptive_sampling, c.adaptive_threshold = 'CPU', SPP, True, .02
c.use_denoising, c.denoiser = True, 'OPENIMAGEDENOISE'
c.max_bounces, c.diffuse_bounces, c.glossy_bounces, c.transparent_max_bounces, c.transmission_bounces = 8, 3, 4, 16, 4
c.sample_clamp_indirect, c.caustics_reflective, c.caustics_refractive = 6., False, False
c.use_light_tree = True
S.view_layers[0].use_pass_mist = True
r.image_settings.media_type = 'MULTI_LAYER_IMAGE'
r.image_settings.file_format = 'OPEN_EXR_MULTILAYER'
r.image_settings.color_depth = '16'
r.filepath = os.path.abspath(OUT)
if not SCENE:
    if E('BORDER'):  # x0,x1,y0,y1 of the picture, y up
        r.use_border = True
        r.border_min_x, r.border_max_x, r.border_min_y, r.border_max_y = (float(v) for v in E('BORDER').split(','))
    print('built', round(time.time() - t0, 1), 's,', len(bpy.data.objects), 'objects', flush=True)
    bpy.ops.render.render(write_still=True)
    print('rendered', round(time.time() - t0, 1), 's', flush=True)
