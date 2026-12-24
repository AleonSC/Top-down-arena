"""The arena mockup's stage: what every look shares. The game's walls, figures, shots and camera (scene.py), the materials, lamps and
lettering. Settings are arena.py's."""
import json, math, os, sys, time
import numpy as np

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path[:0] = [HERE, os.path.join(HERE, '..', 'DeskMockup')]
import bpy
bpy.ops.wm.read_factory_settings(use_empty=True)
from kit import Mat, glow, clear, lin, FONTS
from solids import Build, Edge, W as at, U, MID, dice, grown, outline
from mathutils import Matrix, Vector

E = os.environ.get
WORK, OUT = os.path.abspath(sys.argv[1]), os.path.abspath(sys.argv[2]) if len(sys.argv) > 2 else 'out.exr'
LOOK, SHOT, PW, SPP = E('LOOK', 'steel'), E('SHOT', 'play'), int(E('W', '960')), int(E('SPP', '24'))
D = json.load(open(os.path.join(WORK, ('wide' if SHOT == 'wide' else 'play') + '.json')))
S = bpy.context.scene
B = Build()
H = D['wallH']
LOOPS = outline(D['boxes'])
EDGES = [Edge(l[i - 1], l[i]) for l, _ in LOOPS for i in range(len(l))]
RIM = max(range(len(LOOPS)), key=lambda i: sum(LOOPS[i][0][k - 1].cross(LOOPS[i][0][k]) for k in range(len(LOOPS[i][0]))))  # (the arena's outer face)
CYAN, GOLD, RED = (.30, .88, 1.), (1., .76, .20), (1., .16, .18)
# The walls' own lattice: 36 a side, a seam 36 wide between the two cells of the core
LX = [-118 + 36 * k for k in range(26)] + [818 + 36 * k for k in range(26)]
LY = [-18 + 36 * k for k in range(27)]


def solid(x, y):
    return any(b[0] <= x <= b[2] and b[1] <= y <= b[3] for b in D['boxes'])


WALLCELLS = [(i, j) for i in range(len(LX) - 1) for j in range(len(LY) - 1) if LX[i + 1] - LX[i] <= 36 and all(solid(x, y) for x in (LX[i] + 2, LX[i + 1] - 2) for y in (LY[j] + 2, LY[j + 1] - 2))]
TILES = [(x, y) for x0 in (-82, 818) for x in range(x0, x0 + 864, 72) for y in range(18, 882, 72)]  # the floor's plates, 72 a side


# --- materials ----------------------------------------------------------------------------------------------------------------------

def ramp(m, src, lo, hi, a, b):
    r = m.n('ShaderNodeMapRange')
    for i, v in enumerate((lo, hi, a, b)):
        r.inputs[i + 1].default_value = v
    m.link(src, r.inputs[0])
    return r.outputs[0]


def mix(m, k, a, b):
    """Colour a to b by k: each a colour (sRGB) or a socket."""
    x = m.n('ShaderNodeMix', data_type='RGBA')
    m.link(k, x.inputs[0])
    for i, c in ((6, a), (7, b)):
        if isinstance(c, tuple):
            x.inputs[i].default_value = (*lin(c), 1)
        else:
            m.link(c, x.inputs[i])
    return x.outputs[2]


def noise(m, scale, detail=4., rough=.6, warp=0.):
    f = m.n('ShaderNodeTexNoise', Scale=scale, Detail=detail, Roughness=rough, Distortion=warp)
    m.link(m.coords(), f.inputs['Vector'])
    return f.outputs[0]


def bump(m, *layers):
    """Heights laid over each other: (socket, strength, metres)."""
    last = None
    for h, k, d in layers:
        b = m.n('ShaderNodeBump', Strength=k, Distance=d)
        m.link(h, b.inputs['Height'])
        if last:
            m.link(last, b.inputs['Normal'])
        last = b.outputs[0]
    m.link(last, 'Normal')


def painted(name, color, rough=.42, metal=.35, wear=.12, worn=(.42, .47, .52)):
    """Painted steel: blotchy, scuffed through in places, streaks in its shine."""
    m = Mat(name, color, rough, metal)
    big, fine = noise(m, .9, 5.), noise(m, 9., 6., .7)
    dark, light = tuple(v * .72 for v in color), tuple(min(1, v * 1.22) for v in color)
    c = mix(m, ramp(m, big, .35, .65, 0, 1), dark, light)
    if wear:
        c = mix(m, ramp(m, fine, .66 - wear, .70 - wear * .6, 0, .55), c, worn)
    m.link(c, 'Base Color')
    m.link(ramp(m, fine, .3, .7, max(.05, rough - .14), rough + .16), 'Roughness')
    bump(m, (fine, .12, .01))
    return m.m


def concrete(name, color, wet=0., stain=.5, rough=.86):
    m = Mat(name, color, rough, 0., spec=.35)
    big, mid, fine = noise(m, .45, 5., .62, .4), noise(m, 2.6, 6., .68), noise(m, 34., 3.)
    dark, light = tuple(v * (1 - .42 * stain) for v in color), tuple(min(1, v * 1.13) for v in color)
    c = mix(m, ramp(m, big, .32, .68, 0, 1), dark, light)
    c = mix(m, ramp(m, mid, .52, .74, 0, .5 * stain), c, tuple(v * .5 for v in color))
    pits = m.n('ShaderNodeTexVoronoi', Scale=11.)
    m.link(m.coords(), pits.inputs['Vector'])
    pit = ramp(m, pits.outputs[0], .05, .16, 0, 1)
    if wet:  # puddles where the big blotches run low
        pool = ramp(m, big, .385 - .06 * (1 - wet), .47 - .06 * (1 - wet), 1, 0)
        c = mix(m, pool, c, tuple(v * .58 for v in color))
        r = m.n('ShaderNodeMix')
        r.inputs[2].default_value, r.inputs[3].default_value = rough, .16
        m.link(pool, r.inputs[0])
        m.link(r.outputs[0], 'Roughness')
        dry = m.n('ShaderNodeMath', operation='SUBTRACT')
        dry.inputs[0].default_value = 1.
        m.link(pool, dry.inputs[1])
        for_bump = []
        for h in (mid, fine, pit):
            q = m.n('ShaderNodeMath', operation='MULTIPLY')
            m.link(h, q.inputs[0])
            m.link(dry.outputs[0], q.inputs[1])
            for_bump.append(q.outputs[0])
        mid, fine, pit = for_bump
    m.link(c, 'Base Color')
    bump(m, (mid, .35, .02), (fine, .16, .008), (pit, .25, .01))
    return m.m


def stencil(name, color, wear=.5, emit=0.):
    """Paint on a floor or a wall, worn away in patches."""
    m = Mat(name, color, .7, 0.)
    k = ramp(m, noise(m, 5.5, 8., .72), .60 - .22 * wear, .66 - .10 * wear, .92, 0.)
    m.link(k, 'Alpha')
    if emit:
        m.set('Emission Color', (*lin(color), 1)).set('Emission Strength', emit)
    return m.m


def wood(name, color):
    m = Mat(name, color, .78, 0., spec=.3)
    p = m.n('ShaderNodeMapping')
    p.inputs['Scale'].default_value = (2.2, 14., 14.)
    m.link(m.coords(), p.inputs[0])
    f = m.n('ShaderNodeTexNoise', Scale=1.6, Detail=8., Roughness=.7, Distortion=1.2)
    m.link(p.outputs[0], f.inputs['Vector'])
    m.link(mix(m, ramp(m, f.outputs[0], .3, .7, 0, 1), tuple(v * .5 for v in color), color), 'Base Color')
    bump(m, (f.outputs[0], .3, .01))
    return m.m


# --- the game's own: figures, shots, camera --------------------------------------------------------------------------------------------

def figures():
    t = np.fromfile(os.path.join(WORK, 'play.tri'), np.float32).reshape(-1, 3, 8)
    who = t[:, 0, 0].astype(int) % 1000000
    where = t[:, :, 1:4].mean(1)
    fixture = np.zeros(len(t), bool)  # (the turrets, drawn with the crates before any figure)
    for q in D['traps']:
        fixture |= (np.abs(where[:, 0] - q['pos'][0]) < 34) & (np.abs(where[:, 1] - q['pos'][1]) < 40)
    keep = (t[:, 0, 0] != 0) | fixture
    t, who = t[keep], who[keep]
    lit = t[:, :, 4] >= 9.
    rgb = t[:, :, 4:7].copy()
    rgb[..., 0] -= np.where(lit, 10, 0)
    gloss = np.where(lit, np.floor(rgb[..., 1] / 10 + 1e-4), 0)
    rgb[..., 1] -= gloss * 10
    gloss /= 20
    rgb = np.clip(rgb, 0, 1)
    rgb = np.where(rgb <= .04045, rgb / 12.92, ((rgb + .055) / 1.055) ** 2.4)
    co = t[:, :, 1:4].copy()
    co = np.stack([(co[..., 0] - MID[0]) * U, (MID[1] - co[..., 1]) * U, co[..., 2] * U], -1)

    skin = Mat('Figure', rough=.5)
    a, g = skin.n('ShaderNodeAttribute', attribute_name='Col'), skin.n('ShaderNodeAttribute', attribute_name='Gloss')
    skin.link(a.outputs[0], 'Base Color')
    skin.link(ramp(skin, g.outputs[2], 0, 1, .72, .22), 'Roughness')
    skin.link(ramp(skin, g.outputs[2], .4, 1, 0, .55), 'Metallic')
    rim = skin.n('ShaderNodeLayerWeight')  # (a little of the game's lit edge, in its own colour)
    rim.inputs[0].default_value = .28
    skin.link(a.outputs[0], 'Emission Color')
    skin.link(ramp(skin, rim.outputs['Facing'], .35, 1, .10, .75), 'Emission Strength')
    lamp = bpy.data.materials.new('Figure light')
    lamp.use_nodes = True
    n = lamp.node_tree
    n.nodes.clear()
    o, e, tr, mx, c, k = (n.nodes.new('ShaderNode' + x) for x in ('OutputMaterial', 'Emission', 'BsdfTransparent', 'MixShader', 'Attribute', 'Attribute'))
    c.attribute_name, k.attribute_name, e.inputs[1].default_value = 'Col', 'Gloss', 2.6
    n.links.new(c.outputs[0], e.inputs[0])
    n.links.new(k.outputs[2], mx.inputs[0])
    n.links.new(tr.outputs[0], mx.inputs[1])
    n.links.new(e.outputs[0], mx.inputs[2])
    n.links.new(mx.outputs[0], o.inputs[0])

    names = {b['id']: b['what'] for b in D['bodies']}
    for i in np.unique(who):
        for on, mat in ((True, skin.m), (False, lamp)):
            s = (who == i) & (lit[:, 0] == on)
            if not s.any():
                continue
            p, cols, gl = co[s].reshape(-1, 3), rgb[s].reshape(-1, 3), (gloss[s] if on else t[s][:, :, 7]).reshape(-1)
            key = np.round(p / .0008).astype(np.int64)
            _, first, inv = np.unique(key, axis=0, return_index=True, return_inverse=True)
            f = inv.reshape(-1, 3)
            f = f[(f[:, 0] != f[:, 1]) & (f[:, 1] != f[:, 2]) & (f[:, 0] != f[:, 2])]
            me = bpy.data.meshes.new(names.get(i, 'Turret') + (' light' if not on else ''))
            me.from_pydata(p[first].tolist(), [], f.tolist())
            ca = me.color_attributes.new('Col', 'FLOAT_COLOR', 'POINT')
            ca.data.foreach_set('color', np.c_[cols[first], np.ones(len(first))].astype(np.float32).ravel())
            ga = me.attributes.new('Gloss', 'FLOAT', 'POINT')
            ga.data.foreach_set('value', gl[first].astype(np.float32))
            me.materials.append(mat)
            me.shade_smooth()
            me.set_sharp_from_angle(angle=math.radians(50))
            ob = bpy.data.objects.new(me.name, me)
            S.collection.objects.link(ob)
    # a lit ring under each player, in their colour
    for b in D['bodies']:
        if b['id'] < 0:
            m = glow('Ring ' + b['what'], tuple(b['col'][:3]), 9.)
            B.lathe(m, at(*b['pos'], .5), (0, 0, 1), [(b['r'] + 7, 0), (b['r'] + 8.4, 0)], 48)


def shots():
    own, foe = glow('Shot', (1., .80, .32), 34.), glow('Enemy shot', (1., .23, .13), 26.)
    core = glow('Shot core', (1., .97, .88), 60.)
    for s in D['shots']:
        v = Vector((s['vel'][0], -s['vel'][1], 0)).normalized()
        mine = math.hypot(*s['vel']) > 500
        p, r = at(*s['pos'], 22), s['r'] * (.62 if mine else .92)
        n = 7
        long = 3.6 if mine else 1.
        ball = [(r * math.sin(math.pi * k / n), r * long * -math.cos(math.pi * k / n)) for k in range(n + 1)]
        B.lathe(own if mine else foe, p, v, ball, 14)
        if mine:
            B.lathe(core, p + v * r * U * 1.4, v, [(a * .55, b * .6) for a, b in ball], 10)
        L = bpy.data.lights.new('Shot', 'POINT')
        L.energy, L.color, L.shadow_soft_size = (30 if mine else 24), ((1., .62, .2) if mine else (1., .16, .08)), .12
        o = bpy.data.objects.new('Shot light', L)
        o.location = p
        o.visible_camera = False
        S.collection.objects.link(o)


def camera():
    c = bpy.data.cameras.new('Camera')
    o = bpy.data.objects.new('Camera', c)
    S.collection.objects.link(o)
    S.camera = o
    c.sensor_fit = 'VERTICAL'
    if SHOT == 'close':
        eye, look = at(*[float(v) for v in E('EYE', '452,566,74').split(',')]), at(*[float(v) for v in E('AT', '860,428,14').split(',')])
        o.matrix_world = Matrix.Translation(eye) @ (look - eye).to_track_quat('-Z', 'Y').to_matrix().to_4x4()
        c.angle = math.radians(float(E('FOV', '30')))
        c.dof.use_dof, c.dof.focus_distance, c.dof.aperture_fstop = True, (at(760, 455, 20) - eye).length, 1.1
        c.clip_end = 400
        return
    k = D['cam']
    flip = lambda v: Vector((v[0], -v[1], v[2]))
    r, u, f = flip(k['right']), flip(k['up']), flip(k['fwd'])
    o.matrix_world = Matrix.Translation(at(*k['at'])) @ Matrix((r, u, -f)).transposed().to_4x4()
    c.angle = 2 * math.atan(k['h'] / 2 / k['focal'])
    c.clip_start, c.clip_end = 5, 600


# --- shared bits ----------------------------------------------------------------------------------------------------------------------

def text(s, size, mat, M, font='Rajdhani-Bold', depth=.002):
    """Letters `size` units high at the matrix M (Edge.frame, or floor())."""
    c = bpy.data.curves.new('Text', 'FONT')
    c.body, c.size, c.extrude, c.align_x, c.align_y = s, size * U * 1.42, depth, 'CENTER', 'CENTER'
    c.font = bpy.data.fonts.load(os.path.join(FONTS, font + '.ttf'), check_existing=True)
    c.materials.append(mat)
    o = bpy.data.objects.new('Text ' + s, c)
    o.matrix_world = M
    S.collection.objects.link(o)


def floor(x, y, z=.25, turn=0.):
    return Matrix.Translation(at(x, y, z)) @ Matrix.Rotation(math.radians(turn), 4, 'Z')


def sun(color, power, way, angle=6.):
    d = bpy.data.lights.new('Key', 'SUN')
    d.color, d.energy, d.angle = color, power, math.radians(angle)
    o = bpy.data.objects.new('Key', d)
    o.matrix_world = Vector(way).to_track_quat('-Z', 'Y').to_matrix().to_4x4()
    S.collection.objects.link(o)


def spot(p, to, color, power, angle=100., soft=.25, blend=.8):
    d = bpy.data.lights.new('Lamp', 'SPOT')
    d.color, d.energy, d.spot_size, d.spot_blend, d.shadow_soft_size = color, power, math.radians(angle), blend, soft
    o = bpy.data.objects.new('Lamp', d)
    o.matrix_world = Matrix.Translation(p) @ (to - p).to_track_quat('-Z', 'Y').to_matrix().to_4x4()
    o.visible_camera = False
    S.collection.objects.link(o)


def world(color, power):
    w = bpy.data.worlds.new('World')
    S.world = w
    w.use_nodes = True
    n = w.node_tree
    n.nodes.clear()
    b, o = n.nodes.new('ShaderNodeBackground'), n.nodes.new('ShaderNodeOutputWorld')
    b.inputs[0].default_value, b.inputs[1].default_value = (*lin(color), 1), power
    seen, ray, mix = n.nodes.new('ShaderNodeBackground'), n.nodes.new('ShaderNodeLightPath'), n.nodes.new('ShaderNodeMixShader')
    seen.inputs[0].default_value, seen.inputs[1].default_value = (*lin(color), 1), power * .07     # it lights the arena; the camera sees a dark sky
    n.links.new(ray.outputs['Is Camera Ray'], mix.inputs[0])
    n.links.new(b.outputs[0], mix.inputs[1])
    n.links.new(seen.outputs[0], mix.inputs[2])
    n.links.new(mix.outputs[0], o.inputs[0])
    far = (S.camera.location - at(800, 450)).length
    w.mist_settings.start, w.mist_settings.depth, w.mist_settings.falloff = (far - 18, 60, 'LINEAR') if SHOT != 'close' else (8, 60, 'LINEAR')


def beyond(color, line, z=-10., step=72., bright=1.4):
    """Outside the arena: a dark deck, its grid running on and fading out, as the game's does."""
    m = Mat('Beyond', color, .5, .2)
    sep, tex = m.n('ShaderNodeSeparateXYZ'), m.coords()
    m.link(tex, sep.inputs[0])

    def math_(op, a, b=None, c=None):
        q = m.n('ShaderNodeMath', operation=op)
        for i, v in enumerate((a, b, c)):
            if v is None:
                continue
            if isinstance(v, (int, float)):
                q.inputs[i].default_value = v
            else:
                m.link(v, q.inputs[i])
        return q.outputs[0]
    lines, fall = [], []
    for ax, half in ((0, 37.), (1, 18.7)):
        v = sep.outputs[ax]
        lines.append(math_('LESS_THAN', math_('PINGPONG', math_('ADD', v, 100 * step * U), step * U / 2), .028))
        fall.append(math_('MAXIMUM', math_('SUBTRACT', math_('ABSOLUTE', v), half), 0.))
    d = math_('SQRT', math_('ADD', math_('MULTIPLY', fall[0], fall[0]), math_('MULTIPLY', fall[1], fall[1])))
    k = math_('MULTIPLY', math_('MAXIMUM', lines[0], lines[1]), math_('POWER', 2.718, math_('MULTIPLY', d, -.16)))
    m.set('Emission Color', (*lin(line), 1))
    m.link(math_('MULTIPLY', k, bright), 'Emission Strength')
    B.box(m.m, -4000, -3000, z - 4, 5600, 3900, z)


def turret_mounts(plate, edge, lit):
    """A plate in the wall behind each turret, its rim lit red."""
    for q in D['traps']:
        fx, fy = q['face']
        x, y = q['pos'][0] - fx * 14, q['pos'][1] - fy * 14
        t = Vector((fy, fx))
        e = Edge(Vector((x, -y)) - t * 24, Vector((x, -y)) + t * 24)
        B.on(plate, e, 1, 47, 0, 2.6, 6, 62, 1.2, edge)
        for s0, s1, z0, z1 in ((3, 45, 8, 9.2), (3, 45, 58.8, 60), (3, 4.2, 8, 60), (43.8, 45, 8, 60)):
            B.on(lit, e, s0, s1, 2.5, 3.1, z0, z1)
        L = bpy.data.lights.new('Turret', 'POINT')
        L.energy, L.color, L.shadow_soft_size = 60, (1., .12, .12), .3
        o = bpy.data.objects.new('Turret light', L)
        o.location = e.at(24, 34, 40)
        o.visible_camera = False
        S.collection.objects.link(o)


def crate_bays():
    """The crates' four bays, as floor rectangles."""
    p = [c['pos'] for c in D['props']]
    for left in (True, False):
        for top in (True, False):
            q = [c for c in p if (c[0] < 800) == left and (c[1] < 450) == top]
            if q:
                yield min(c[0] for c in q) - 30, min(c[1] for c in q) - 30, max(c[0] for c in q) + 30, max(c[1] for c in q) + 30
