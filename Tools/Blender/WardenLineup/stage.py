"""Blender's side: the figures' meshes, their materials, the light, the camera and the pictures.

The game's frame (x ahead, y toward the viewer's right as the figure faces them, z up) is turned to Blender's: a figure faces -Y, its y
along +X, at `S` metres a unit.
"""
import bpy, bmesh, math
import numpy as np
from clay import *

S = 0.04


def lin(c):
    c = np.asarray(c, np.float32)
    return np.where(c <= .04045, c / 12.92, ((c + .055) / 1.055) ** 2.4)


def to_blender(P):
    return np.stack([P[:, 1], -P[:, 0], P[:, 2]], 1) * S


def wipe():
    bpy.ops.wm.read_factory_settings(use_empty=True)


# ---------------------------------------------------------------- materials

def nodes(m):
    m.use_nodes = True
    t = m.node_tree
    t.nodes.clear()
    out = t.nodes.new('ShaderNodeOutputMaterial')
    b = t.nodes.new('ShaderNodeBsdfPrincipled')
    t.links.new(b.outputs[0], out.inputs[0])
    a = t.nodes.new('ShaderNodeVertexColor')
    a.layer_name = 'Col'
    t.links.new(a.outputs[0], b.inputs['Base Color'])
    return t, b, a


def bump(t, b, height, strength, dist=.02):
    n = t.nodes.new('ShaderNodeBump')
    n.inputs['Strength'].default_value = strength
    n.inputs['Distance'].default_value = dist
    t.links.new(height, n.inputs['Height'])
    t.links.new(n.outputs[0], b.inputs['Normal'])


def tex(t, kind, scale, **kw):
    c = t.nodes.new('ShaderNodeTexCoord')
    n = t.nodes.new(kind)
    n.inputs['Scale'].default_value = scale
    for k, v in kw.items():
        n.inputs[k].default_value = v
    t.links.new(c.outputs['Object'], n.inputs['Vector'])
    return n


def rough(t, b, lo, hi, scale=9.):
    n = tex(t, 'ShaderNodeTexNoise', scale, Detail=5.)
    r = t.nodes.new('ShaderNodeMapRange')
    r.inputs['From Min'].default_value, r.inputs['From Max'].default_value = .3, .7
    r.inputs['To Min'].default_value, r.inputs['To Max'].default_value = lo, hi
    t.links.new(n.outputs[0], r.inputs[0])
    t.links.new(r.outputs[0], b.inputs['Roughness'])
    return n


def material(kind):
    """What a part is made of; its colour is its corners'. `glow:<strength>` shines."""
    name = 'W.' + kind
    m = bpy.data.materials.get(name)
    if m:
        return m
    m = bpy.data.materials.new(name)
    t, b, a = nodes(m)
    k, _, arg = kind.partition(':')
    I = b.inputs
    if k == 'cloth':
        rough(t, b, .68, .9)
        I['Sheen Weight'].default_value = .35
        I['Sheen Roughness'].default_value = .45
        n = tex(t, 'ShaderNodeTexNoise', 60., Detail=3.)
        bump(t, b, n.outputs[0], .2, .01)
    elif k == 'skin':
        rough(t, b, .42, .58)
        I['Subsurface Weight'].default_value = .16
        I['Subsurface Radius'].default_value = (1., .32, .16)
        I['Subsurface Scale'].default_value = .05
        n = tex(t, 'ShaderNodeTexNoise', 75., Detail=2.)
        bump(t, b, n.outputs[0], .08, .008)
    elif k == 'leather':
        rough(t, b, .42, .62)
        n = tex(t, 'ShaderNodeTexVoronoi', 55.)
        bump(t, b, n.outputs[0], .16, .008)
        I['Coat Weight'].default_value = .06
    elif k == 'polish':      # patent leather, a cap's peak
        I['Roughness'].default_value = .16
        I['Coat Weight'].default_value = .8
        I['Coat Roughness'].default_value = .06
    elif k == 'metal':
        I['Metallic'].default_value = .92
        rough(t, b, .24, .42, 14.)
    elif k == 'gold':
        I['Metallic'].default_value = .85
        rough(t, b, .2, .34, 14.)
        t.links.new(a.outputs[0], I['Emission Color'])
        I['Emission Strength'].default_value = .06
    elif k == 'paint':       # painted steel, hard plastic
        rough(t, b, .3, .46, 10.)
        I['Coat Weight'].default_value = .3
        I['Coat Roughness'].default_value = .2
    elif k == 'steel':       # bright painted plate: the colour first, a hard shine over it
        I['Metallic'].default_value = .35
        rough(t, b, .3, .42, 6.)
        I['Coat Weight'].default_value = .35
        I['Coat Roughness'].default_value = .18
    elif k == 'rubber':
        rough(t, b, .5, .68)
    elif k == 'eye':
        I['Roughness'].default_value = .08
        I['Coat Weight'].default_value = 1.
    elif k == 'glass':       # a visor or a lens: dark and shiny, lit from inside
        I['Roughness'].default_value = .07
        I['Coat Weight'].default_value = 1.
        t.links.new(a.outputs[0], I['Emission Color'])
        I['Emission Strength'].default_value = float(arg or .6)
    elif k == 'clear':       # see-through
        I['Roughness'].default_value = .05
        I['Transmission Weight'].default_value = .0
        I['Alpha'].default_value = float(arg or .35)
        I['Coat Weight'].default_value = 1.
    elif k == 'glow':
        t.links.new(a.outputs[0], I['Emission Color'])
        I['Emission Strength'].default_value = float(arg or 3.)
        I['Roughness'].default_value = .4
    else:
        raise ValueError(kind)
    return m


# ---------------------------------------------------------------- a figure

class Fig:
    """One figure: its parts, each a mesh of one material, under one empty."""
    draft = 1.   # over 1: a coarser grain, for a quick look

    def __init__(self, name, edge=(1, 1, 1)):
        self.name = name
        self.edge = edge
        self.col = bpy.data.collections.new(name)
        bpy.context.scene.collection.children.link(self.col)
        self.root = bpy.data.objects.new(name, None)
        self.root['edge'] = list(edge)
        self.col.objects.link(self.root)

    def put(self, name, m, mat, col=None):
        """A mesh into the scene; `col` where it has no colours of its own."""
        P = to_blender(m.P)
        T = m.T
        me = bpy.data.meshes.new(f'{self.name}.{name}')
        me.vertices.add(len(P))
        me.vertices.foreach_set('co', P.astype(np.float32).ravel())
        me.loops.add(len(T) * 3)
        me.loops.foreach_set('vertex_index', T.astype(np.int32).ravel())
        me.polygons.add(len(T))
        me.polygons.foreach_set('loop_start', np.arange(0, len(T) * 3, 3, dtype=np.int32))
        me.update()
        me.validate()
        me.polygons.foreach_set('use_smooth', np.ones(len(me.polygons), bool))
        C = m.C if m.C is not None else np.tile(np.asarray(col, np.float32)[:3], (len(P), 1))
        at = me.color_attributes.new('Col', 'FLOAT_COLOR', 'POINT')
        at.data.foreach_set('color', np.concatenate([lin(C), np.ones((len(C), 1))], 1).astype(np.float32).ravel())
        me.color_attributes.active_color = at
        if m.N is not None and len(me.vertices) == len(P):
            n = np.stack([m.N[:, 1], -m.N[:, 0], m.N[:, 2]], 1)
            me.normals_split_custom_set_from_vertices(n.astype(np.float32).tolist())
        else:
            me.set_sharp_from_angle(angle=math.radians(38))
        me.materials.append(material(mat))
        o = bpy.data.objects.new(f'{self.name}.{name}', me)
        o.parent = self.root
        self.col.objects.link(o)
        return o

    def clay(self, name, f, mat, col, h=.2, paint=None, cav=1., lit=1.):
        h = h * self.draft
        return self.put(name, shade(mesh(f, h), f, col, cav, lit, paint), mat)

    def strap(self, name, f, pts, w, mat, col, th=.25, lift=.0, n=None, nv=9, closed=False, side=None, paint=None):
        """A strap laid on the surface f along a line of points; `w` its half-width, one number or a function of 0-1."""
        n = n or max(12, len(pts) * 14)
        p, N = settle(f, curve(pts, n, closed))
        t = np.roll(p, -1, 0) - np.roll(p, 1, 0) if closed else np.gradient(p, axis=0)
        t /= np.maximum(np.linalg.norm(t, axis=1), 1e-6)[:, None]
        s = np.cross(N, t) if side is None else np.tile(unit(side), (n, 1))
        s /= np.maximum(np.linalg.norm(s, axis=1), 1e-6)[:, None]
        ww = np.array([w(i / (n - 1)) for i in range(n)]) if callable(w) else np.full(n, w)
        v = np.linspace(-1, 1, nv)
        G = (p[:, None] + s[:, None] * (v[None, :, None] * ww[:, None, None])).reshape(-1, 3)
        G, NN = settle(f, G, 6)
        m = shell(G, NN, n, nv, th, lift, wrap=closed)
        if paint is not None:
            m.C = paint(m.P, None, np.tile(np.asarray(col, F)[:3], (len(m.P), 1)))
        return self.put(name, m, mat, col)

    def patch(self, name, f, fr, w, h, mat, col, th=.3, lift=0., corner=.4, nu=17, nv=17, shape=None, far=12.):
        """A patch laid on f, seen from outside along fr's x (y its width, z its height); `shape(u, v)` bends its outline."""
        u, v = np.meshgrid(np.linspace(-1, 1, nu), np.linspace(-1, 1, nv), indexing='ij')
        u, v = u.ravel(), v.ravel()
        if corner:       # rounded corners
            u, v = u * (1 - corner * .5 * np.abs(v) ** 6 * np.abs(u) ** 2 * min(1, h / w)), v * (1 - corner * .5 * np.abs(u) ** 6 * np.abs(v) ** 2 * min(1, w / h))
        if shape is not None:
            u, v = shape(u, v)
        P = np.stack([np.full(len(u), far), u * w, v * h], 1)
        G = cast(f, fr.o + P * fr.s @ fr.R.T, -fr.R[:, 0], far=far * 3)
        G, N = settle(f, G, 3)
        m = shell(G, N, nu, nv, th, lift)
        return self.put(name, m, mat, col)

    def text(self, name, s, f, fr, size, mat, col, lift=.12, font=None, space=1.):
        """Lettering laid on f, read from outside along fr's x."""
        c = bpy.data.curves.new('t', 'FONT')
        c.body = s
        c.align_x, c.align_y = 'CENTER', 'CENTER'
        c.space_character = space
        c.resolution_u = 4
        if font:
            c.font = bpy.data.fonts.load(font, check_existing=True)
        o = bpy.data.objects.new('t', c)
        bpy.context.scene.collection.objects.link(o)
        me = o.evaluated_get(bpy.context.evaluated_depsgraph_get()).to_mesh()
        bm = bmesh.new()
        bm.from_mesh(me)
        bmesh.ops.triangulate(bm, faces=bm.faces)
        for _ in range(3):
            long = [e for e in bm.edges if e.calc_length() * size > .7]
            if not long:
                break
            bmesh.ops.subdivide_edges(bm, edges=long, cuts=1)
            bmesh.ops.triangulate(bm, faces=bm.faces)
        bm.verts.ensure_lookup_table()
        q = np.array([v.co[:] for v in bm.verts], F) * size
        T = np.array([[v.index for v in f_.verts] for f_ in bm.faces])
        bm.free()
        bpy.data.objects.remove(o)
        P = np.stack([np.full(len(q), 12.), q[:, 0], q[:, 1]], 1)
        G = cast(f, fr.o + P * fr.s @ fr.R.T, -fr.R[:, 0], far=36.)
        G, N = settle(f, G, 2)
        m = Mesh(G + N * lift, T, N)
        fn = np.cross(m.P[T[:, 1]] - m.P[T[:, 0]], m.P[T[:, 2]] - m.P[T[:, 0]])
        if (fn * N[T[:, 0]]).sum() < 0:
            m.T = T[:, ::-1]
        return self.put(name, m, mat, col)


# ---------------------------------------------------------------- pictures

def lamp(name, at, to, power, size, col=(1, 1, 1), kind='AREA'):
    d = bpy.data.lights.new(name, kind)
    d.energy = power
    d.color = col
    if kind == 'AREA':
        d.shape = 'DISK'
        d.size = size
    elif kind == 'POINT':
        d.shadow_soft_size = size
    o = bpy.data.objects.new(name, d)
    o.location = at
    look(o, to)
    bpy.context.scene.collection.objects.link(o)
    return o


def only(l, col):
    """A lamp that lights only the figures in a collection (the rims: not the floor)."""
    l.light_linking.receiver_collection = col


def look(o, to):
    from mathutils import Vector
    o.rotation_euler = (Vector(to) - o.location).to_track_quat('-Z', 'Y').to_euler()


def floor(size=80., tile=1.9, fade=(2.5, 11.)):
    """The arena's floor: dark tiles, faint lines."""
    me = bpy.data.meshes.new('Floor')
    s = size
    me.from_pydata([(-s, -s, 0), (s, -s, 0), (s, s, 0), (-s, s, 0)], [], [(0, 1, 2, 3)])
    o = bpy.data.objects.new('Floor', me)
    bpy.context.scene.collection.objects.link(o)
    m = bpy.data.materials.new('W.Floor')
    m.use_nodes = True
    t = m.node_tree
    b = t.nodes['Principled BSDF']
    c = t.nodes.new('ShaderNodeTexCoord')
    n = t.nodes.new('ShaderNodeTexBrick')
    n.offset = 0
    n.squash = 1
    n.inputs['Scale'].default_value = 1
    n.inputs['Brick Width'].default_value = n.inputs['Row Height'].default_value = tile
    n.inputs['Mortar Size'].default_value = .018
    n.inputs['Mortar Smooth'].default_value = .3
    n.inputs['Color1'].default_value = (*lin((.075, .095, .135)), 1)
    n.inputs['Color2'].default_value = (*lin((.09, .115, .16)), 1)
    n.inputs['Mortar'].default_value = (*lin((.15, .25, .31)), 1)
    t.links.new(c.outputs['Object'], n.inputs['Vector'])
    t.links.new(n.outputs[0], b.inputs['Base Color'])
    b.inputs['Roughness'].default_value = .5
    b.inputs['Specular IOR Level'].default_value = .35
    # it fades into the dark away from the middle
    g = t.nodes.new('ShaderNodeVectorMath')
    g.operation = 'LENGTH'
    t.links.new(c.outputs['Object'], g.inputs[0])
    r = t.nodes.new('ShaderNodeMapRange')
    r.interpolation_type = 'SMOOTHSTEP'
    r.inputs['From Min'].default_value, r.inputs['From Max'].default_value = fade
    t.links.new(g.outputs['Value'], r.inputs[0])
    e = t.nodes.new('ShaderNodeEmission')
    e.inputs[0].default_value = (*DEEP, 1)
    x = t.nodes.new('ShaderNodeMixShader')
    t.links.new(r.outputs[0], x.inputs[0])
    t.links.new(b.outputs[0], x.inputs[1])
    t.links.new(e.outputs[0], x.inputs[2])
    t.links.new(x.outputs[0], t.nodes['Material Output'].inputs[0])
    me.materials.append(m)
    return o


DEEP = (.0062, .0088, .0165)


def world(col=(.075, .085, .11), power=1.):
    """Soft grey light all round; seen, only the dark."""
    w = bpy.data.worlds.new('W')
    bpy.context.scene.world = w
    w.use_nodes = True
    t = w.node_tree
    t.nodes.clear()
    o = t.nodes.new('ShaderNodeOutputWorld')
    m = t.nodes.new('ShaderNodeMixShader')
    p = t.nodes.new('ShaderNodeLightPath')
    for i, c in enumerate((col, DEEP)):
        b = t.nodes.new('ShaderNodeBackground')
        b.inputs[0].default_value = (*c, 1)
        b.inputs[1].default_value = power if i == 0 else 1.
        t.links.new(b.outputs[0], m.inputs[1 + i])
    t.links.new(p.outputs['Is Camera Ray'], m.inputs[0])
    t.links.new(m.outputs[0], o.inputs[0])


def camera(at, to, lens=70.):
    d = bpy.data.cameras.new('Camera')
    d.lens = lens
    d.clip_end = 500
    o = bpy.data.objects.new('Camera', d)
    o.location = at
    look(o, to)
    bpy.context.scene.collection.objects.link(o)
    bpy.context.scene.camera = o
    return o


def render(path, w, h, samples=48, clear=False):
    s = bpy.context.scene
    s.render.engine = 'CYCLES'
    c = s.cycles
    c.device = 'CPU'
    c.samples = samples
    c.use_adaptive_sampling = True
    c.adaptive_threshold = .02
    c.use_denoising = True
    c.denoiser = 'OPENIMAGEDENOISE'
    c.max_bounces = 6
    c.diffuse_bounces = 3
    c.glossy_bounces = 3
    c.transparent_max_bounces = 12
    c.caustics_reflective = c.caustics_refractive = False
    s.render.resolution_x, s.render.resolution_y = w, h
    s.render.resolution_percentage = 100
    s.render.film_transparent = clear
    s.render.image_settings.file_format = 'PNG'
    s.render.image_settings.color_mode = 'RGBA' if clear else 'RGB'
    try:
        s.view_settings.view_transform = 'Khronos PBR Neutral'
    except TypeError:
        s.view_settings.view_transform = 'Standard'
    s.view_settings.look = 'None'
    s.render.filepath = path
    s.render.use_persistent_data = True
    bpy.ops.render.render(write_still=True)


def masks(path, w, h, roots):
    """Each figure's own outline as a flat colour, for the neon edge drawn under it (glow.py): its number in the red channel, /32."""
    s = bpy.context.scene
    keep = {}
    for k, r in enumerate(roots):
        m = bpy.data.materials.new('mask')
        m.use_nodes = True
        t = m.node_tree
        t.nodes.clear()
        e = t.nodes.new('ShaderNodeEmission')
        e.inputs[0].default_value = ((k + 1) / 32, 0, 0, 1)
        o = t.nodes.new('ShaderNodeOutputMaterial')
        t.links.new(e.outputs[0], o.inputs[0])
        for q in r.children_recursive:
            if q.type == 'MESH':
                keep[q] = list(q.data.materials)
                q.data.materials.clear()
                q.data.materials.append(m)
    hid = [o for o in s.objects if o.type == 'MESH' and o not in keep and not o.hide_render]
    for o in hid:
        o.hide_render = True
    c = s.cycles
    old = c.samples, c.use_denoising, s.view_settings.view_transform, c.use_adaptive_sampling, s.cycles.pixel_filter_type
    c.samples, c.use_denoising, s.view_settings.view_transform, c.use_adaptive_sampling = 1, False, 'Raw', False
    s.cycles.pixel_filter_type = 'BOX'
    s.cycles.filter_width = .01
    s.render.film_transparent = True
    s.render.image_settings.color_mode = 'RGBA'
    s.render.resolution_x, s.render.resolution_y = w * 2, h * 2
    s.render.filepath = path
    c.max_bounces = 0
    bpy.ops.render.render(write_still=True)
    c.max_bounces = 6
    c.samples, c.use_denoising, s.view_settings.view_transform, c.use_adaptive_sampling, s.cycles.pixel_filter_type = old
    s.cycles.filter_width = 1.5
    s.render.film_transparent = False
    for q, ms in keep.items():
        q.data.materials.clear()
        for x in ms:
            q.data.materials.append(x)
    for o in hid:
        o.hide_render = False
