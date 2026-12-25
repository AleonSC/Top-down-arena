"""The arena mockup's stage: what every look shares. The game's walls, figures, shots and camera (scene.py), the materials, lamps and
lettering. Settings are arena.py's."""
import json, math, os, sys, time
import numpy as np

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path[:0] = [HERE, os.path.join(HERE, '..', 'Desk')]
import bpy
bpy.ops.wm.read_factory_settings(use_empty=True)
from kit import Mat, glow, clear, lin, FONTS
from solids import B, Edge, W as at, U, MID, dice, grown, outline
from materials import bump, concrete, mix, noise, painted, ramp, stencil, text, wood
from mathutils import Matrix, Vector

E = os.environ.get
WORK, OUT = os.path.abspath(sys.argv[1]), os.path.abspath(sys.argv[2]) if len(sys.argv) > 2 else 'out.exr'
LOOK, SHOT, PW, SPP = E('LOOK', 'steel'), E('SHOT', 'play'), int(E('W', '960')), int(E('SPP', '24'))
D = json.load(open(os.path.join(WORK, ('wide' if SHOT == 'wide' else 'play') + '.json')))
S = bpy.context.scene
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


# --- the game's own: figures, shots, camera --------------------------------------------------------------------------------------------

def figures():
    t = np.fromfile(os.path.join(WORK, 'play.tri'), np.float32).reshape(-1, 3, 8)
    who = t[:, 0, 0].astype(int) % 1000000
    where = t[:, :, 1:4].mean(1)
    fixture = np.zeros(len(t), bool)  # (the turrets, drawn with the crates before any figure)
    for q in D['traps']:
        fixture |= (np.abs(where[:, 0] - q['pos'][0]) < 34) & (np.abs(where[:, 1] - q['pos'][1]) < 40)
    sun_ = [b['id'] for b in D['bodies'] if b['what'] == 'Eclipse']  # (its painted glow: the look lights the arena from it instead)
    keep = ((t[:, 0, 0] != 0) | fixture) & ~(np.isin(who, sun_) & (t[:, 0, 4] < 9) & (t[:, 0, 7] < .19))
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
    """The shots, each in the game's own colour for its kind, white hot in the middle."""
    core, hues = glow('Shot core', (1., .97, .88), 60.), {}
    for s in D['shots']:
        v, hue = Vector((s['vel'][0], -s['vel'][1], 0)).normalized(), tuple(s['col'][:3])
        mine = math.hypot(*s['vel']) > 500
        if hue not in hues:
            hues[hue] = glow('Shot %02x%02x%02x' % tuple(int(255 * c) for c in hue), hue, 24.)
        p, r = at(*s['pos'], 22), s['r'] * (.62 if mine else .92)
        n = 7
        long = 3.6 if mine else 1.
        ball = [(r * math.sin(math.pi * k / n), r * long * -math.cos(math.pi * k / n)) for k in range(n + 1)]
        B.lathe(hues[hue], p, v, ball, 14)
        B.lathe(core, p + v * r * U * 1.4 if mine else p + Vector((0, -.6, .8)) * r * U * .55, v, [(a * .55, b * .6) for a, b in ball], 10)
        L = bpy.data.lights.new('Shot', 'POINT')
        L.energy, L.color, L.shadow_soft_size = (30 if mine else 24), lin(hue), .12
        o = bpy.data.objects.new('Shot light', L)
        o.location = p
        o.visible_camera = False
        S.collection.objects.link(o)


def strikes():
    """The rings lightning is about to land in (WorldRenderer.cs, DrawHazard): a line round each, its middle filling."""
    def film(name, hue, power, much):
        m = bpy.data.materials.new(name)
        m.use_nodes = True
        n = m.node_tree
        n.nodes.clear()
        o, e, tr, mx = (n.nodes.new('ShaderNode' + x) for x in ('OutputMaterial', 'Emission', 'BsdfTransparent', 'MixShader'))
        e.inputs[0].default_value, e.inputs[1].default_value, mx.inputs[0].default_value = (*lin(hue), 1), power, much
        for a, b in ((tr.outputs[0], mx.inputs[1]), (e.outputs[0], mx.inputs[2]), (mx.outputs[0], o.inputs[0])):
            n.links.new(a, b)
        return m
    hues = {}
    for q in D.get('strikes', []):
        hue = tuple(q['col'][:3])
        if hue not in hues:
            hues[hue] = film('Strike ring', hue, 1.5, .9), film('Strike filling', hue, .8, .3)
        line, fill = hues[hue]
        B.lathe(line, at(*q['pos'], .6), (0, 0, 1), [(q['r'] - 1.3, 0), (q['r'] + 1.3, 0)], 64)
        B.lathe(fill, at(*q['pos'], .5), (0, 0, 1), [(.01, 0), (q['r'] * q['done'], 0)], 48)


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
        c.dof.use_dof, c.dof.focus_distance, c.dof.aperture_fstop = True, (at(*[float(v) for v in E('FOCUS', '760,455,20').split(',')]) - eye).length, 1.1
        c.clip_end = 400
        return
    k = D['cam']
    flip = lambda v: Vector((v[0], -v[1], v[2]))
    r, u, f = flip(k['right']), flip(k['up']), flip(k['fwd'])
    o.matrix_world = Matrix.Translation(at(*k['at'])) @ Matrix((r, u, -f)).transposed().to_4x4()
    c.angle = 2 * math.atan(k['h'] / 2 / k['focal'])
    c.clip_start, c.clip_end = 5, 600


# --- shared bits ----------------------------------------------------------------------------------------------------------------------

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
