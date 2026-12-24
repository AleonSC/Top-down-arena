"""The desk mockup's Blender kit: the game's desk frame (DeskScene.cs: x right, y up, z away from you) turned to Blender's, materials,
and the solids the parts are built from (rounded boxes, plates with holes, lofts, tubes, text)."""
import bpy, bmesh, math, os
from mathutils import Matrix, Vector

LEDS = []   # the LED light's colours (desk.py's own tuples): what's lit by them follows the picker in the game, so bake.py renders it apart
HERE = os.path.dirname(os.path.abspath(__file__))
FONTS = os.path.join(HERE, '..', '..', '..', 'Assets', 'Resources', 'Fonts')


def P(x, y, z):
    """A point of the game's desk, in Blender."""
    return Vector((x, z, y))


def lin(c):
    return tuple(v / 12.92 if v <= .04045 else ((v + .055) / 1.055) ** 2.4 for v in c)


def add(name, data, mat=None, M=None):
    o = bpy.data.objects.new(name, data)
    bpy.context.scene.collection.objects.link(o)
    if mat is not None:
        o.data.materials.append(mat)
    if M is not None:
        o.matrix_world = M
    return o


# --- materials ------------------------------------------------------------------------------------------------------------------

class Mat:
    """A Principled material being put together; .m is Blender's."""
    def __init__(self, name, color=(.5, .5, .5), rough=.5, metal=0., coat=0., spec=.5, srgb=True):
        self.m = bpy.data.materials.new(name)
        self.m.use_nodes = True
        self.t = self.m.node_tree
        self.t.nodes.clear()
        self.out = self.t.nodes.new('ShaderNodeOutputMaterial')
        self.b = self.t.nodes.new('ShaderNodeBsdfPrincipled')
        self.t.links.new(self.b.outputs[0], self.out.inputs[0])
        self.set('Base Color', (*(lin(color) if srgb else color), 1))
        self.set('Roughness', rough)
        self.set('Metallic', metal)
        self.set('Specular IOR Level', spec)
        if coat:
            self.set('Coat Weight', coat)
            self.set('Coat Roughness', .06)

    def set(self, k, v):
        self.b.inputs[k].default_value = v
        return self

    def n(self, kind, **kw):
        x = self.t.nodes.new(kind)
        for k, v in kw.items():
            if k in x.inputs:
                x.inputs[k].default_value = v
            else:
                setattr(x, k, v)
        return x

    def link(self, a, b):
        self.t.links.new(a, self.b.inputs[b] if isinstance(b, str) else b)
        return self

    def coords(self, which='Object'):
        return self.n('ShaderNodeTexCoord').outputs[which]

    def grain(self, scale=260., strength=.06, smudge=.1):
        """Moulded plastic's fine texture, and smudges in its shine."""
        c = self.coords()
        f = self.n('ShaderNodeTexNoise', Scale=scale, Detail=2.)
        self.link(c, f.inputs['Vector'])
        b = self.n('ShaderNodeBump', Strength=strength, Distance=.01)
        self.link(f.outputs[0], b.inputs['Height'])
        self.link(b.outputs[0], 'Normal')
        if smudge:
            s = self.n('ShaderNodeTexNoise', Scale=3.2, Detail=6., Roughness=.65)
            self.link(c, s.inputs['Vector'])
            r = self.n('ShaderNodeMapRange')
            lo = self.b.inputs['Roughness'].default_value
            for i, v in enumerate((.3, .7, max(.03, lo - smudge), lo + smudge)):
                r.inputs[i + 1].default_value = v
            self.link(s.outputs[0], r.inputs[0])
            self.link(r.outputs[0], 'Roughness')
        return self

    def brushed(self, axis=0, strength=.12):
        c = self.coords()
        m = self.n('ShaderNodeMapping')
        sc = [260., 260., 260.]
        sc[axis] = 3.
        m.inputs['Scale'].default_value = sc
        self.link(c, m.inputs[0])
        f = self.n('ShaderNodeTexNoise', Scale=1., Detail=3.)
        self.link(m.outputs[0], f.inputs['Vector'])
        b = self.n('ShaderNodeBump', Strength=strength, Distance=.01)
        self.link(f.outputs[0], b.inputs['Height'])
        self.link(b.outputs[0], 'Normal')
        return self

    def dirt(self, color, dist=.25, amount=.6):
        """Grime gathered in the corners (ambient occlusion)."""
        ao = self.n('ShaderNodeAmbientOcclusion', samples=8, Distance=dist)
        r = self.n('ShaderNodeMapRange')
        for i, v in enumerate((.35, .95, amount, 0.)):
            r.inputs[i + 1].default_value = v
        self.link(ao.outputs['AO'], r.inputs[0])
        x = self.n('ShaderNodeMix', data_type='RGBA')
        old = self.b.inputs['Base Color']
        if old.is_linked:
            self.link(old.links[0].from_socket, x.inputs[6])
        else:
            x.inputs[6].default_value = old.default_value
        x.inputs[7].default_value = (*lin(color), 1)
        self.link(r.outputs[0], x.inputs[0])
        self.link(x.outputs[2], 'Base Color')
        return self

    def picture(self, path, uv='UV', srgb=True, interp='Linear'):
        i = self.n('ShaderNodeTexImage')
        i.image = bpy.data.images.load(path, check_existing=True)
        i.image.colorspace_settings.name = 'sRGB' if srgb else 'Non-Color'
        i.interpolation = interp
        i.extension = 'EXTEND'
        self.link(self.coords(uv), i.inputs[0])
        return i


def glow(name, color, strength, srgb=True, camera=None, sample=True):
    """A light's face. camera: how bright the camera sees it (its light on things stays `strength`)."""
    m = bpy.data.materials.new(name)
    m['led'] = any(color is c for c in LEDS)
    m.use_nodes = True
    t = m.node_tree
    t.nodes.clear()
    o = t.nodes.new('ShaderNodeOutputMaterial')
    e = t.nodes.new('ShaderNodeEmission')
    e.inputs[0].default_value = (*(lin(color) if srgb else color), 1)
    e.inputs[1].default_value = strength
    if camera is not None:
        lp = t.nodes.new('ShaderNodeLightPath')
        x = t.nodes.new('ShaderNodeMix')
        x.inputs[2].default_value = strength
        x.inputs[3].default_value = camera
        t.links.new(lp.outputs['Is Camera Ray'], x.inputs[0])
        t.links.new(x.outputs[0], e.inputs[1])
    t.links.new(e.outputs[0], o.inputs[0])
    if not sample:
        m.cycles.emission_sampling = 'NONE'
    return m


def clear(name, tint=(1, 1, 1), rough=.03, amount=.9, edge=.5, milk=0.):
    """Thin clear plastic or glass, cheap to render: see-through, tinted, a shine that grows at a glancing angle; milk: how cloudy."""
    m = bpy.data.materials.new(name)
    m.use_nodes = True
    t = m.node_tree
    t.nodes.clear()
    o = t.nodes.new('ShaderNodeOutputMaterial')
    x = t.nodes.new('ShaderNodeMixShader')
    a = t.nodes.new('ShaderNodeBsdfTransparent')
    a.inputs[0].default_value = (*[v * amount for v in tint], 1)
    g = t.nodes.new('ShaderNodeBsdfGlossy')
    g.inputs['Roughness'].default_value = rough
    f = t.nodes.new('ShaderNodeLayerWeight')
    f.inputs[0].default_value = edge
    k = t.nodes.new('ShaderNodeMath')
    k.operation = 'MULTIPLY_ADD'
    k.inputs[1].default_value = .85
    k.inputs[2].default_value = .035
    t.links.new(f.outputs['Fresnel'], k.inputs[0])
    t.links.new(k.outputs[0], x.inputs[0])
    if milk:
        d, y = t.nodes.new('ShaderNodeBsdfDiffuse'), t.nodes.new('ShaderNodeMixShader')
        d.inputs[0].default_value = (*lin((.62, .74, .84)), 1)
        y.inputs[0].default_value = milk
        t.links.new(a.outputs[0], y.inputs[1])
        t.links.new(d.outputs[0], y.inputs[2])
        a = y
    t.links.new(a.outputs[0], x.inputs[1])
    t.links.new(g.outputs[0], x.inputs[2])
    t.links.new(x.outputs[0], o.inputs[0])
    return m


# --- solids ----------------------------------------------------------------------------------------------------------------------

def smooth(o, angle=35.):
    for p in o.data.polygons:
        p.use_smooth = True
    m = o.modifiers.new('sharp', 'EDGE_SPLIT')
    m.split_angle = math.radians(angle)
    m.use_edge_sharp = False
    return o


def box(name, c, h, mat, r=0., seg=3):
    """The game's DeskBox(c, h), its edges rounded by r."""
    me = bpy.data.meshes.new(name)
    bm = bmesh.new()
    bmesh.ops.create_cube(bm, size=2.)
    bmesh.ops.scale(bm, vec=(h[0], h[2], h[1]), verts=bm.verts)
    if r > 0:
        r = min(r, .98 * min(h))
        bmesh.ops.bevel(bm, geom=bm.edges[:], offset=r, segments=seg, profile=.5, affect='EDGES', clamp_overlap=True)
    bm.to_mesh(me)
    bm.free()
    o = add(name, me, mat)
    o.location = P(*c)
    if r > 0:
        for p in me.polygons:
            p.use_smooth = True
        w = o.modifiers.new('normals', 'WEIGHTED_NORMAL')
        w.keep_sharp = False
        w.weight = 100
    return o


def rrect(hx, hy, r, n=6, cx=0., cy=0.):
    """A rounded rectangle's outline, counter-clockwise."""
    r = min(r, hx, hy)
    pts = []
    for k, (sx, sy) in enumerate(((1, 1), (-1, 1), (-1, -1), (1, -1))):
        for i in range(n + 1):
            a = math.pi / 2 * (k + i / n)
            pts.append((cx + sx * (hx - r) + r * math.cos(a), cy + sy * (hy - r) + r * math.sin(a)))
    return pts


FRONT = Matrix(((1, 0, 0, 0), (0, 0, -1, 0), (0, 1, 0, 0), (0, 0, 0, 1)))  # a drawing's x right, y up, facing you


def front(x, y, z):
    return Matrix.Translation(P(x, y, z)) @ FRONT


def flat(x, y, z):
    """A drawing lying on the desk: its x right, its y away from you, facing up."""
    return Matrix.Translation(P(x, y, z))


def plate(name, outer, holes, depth, bevel, mat, M):
    """A flat shape with holes, `depth` thick (its face at the matrix's origin, its back behind it), its edges rounded."""
    c = bpy.data.curves.new(name, 'CURVE')
    c.dimensions = '2D'
    c.fill_mode = 'BOTH'
    c.extrude = max(1e-4, depth / 2 - bevel)
    c.bevel_depth = bevel
    c.bevel_resolution = 3
    c.offset = -bevel
    for pts in [outer] + list(holes):
        s = c.splines.new('POLY')
        s.points.add(len(pts) - 1)
        for q, (x, y) in zip(s.points, pts):
            q.co = (x, y, 0, 1)
        s.use_cyclic_u = True
    return add(name, c, mat, M @ Matrix.Translation((0, 0, -depth / 2)))


def loft(name, rings, mat, caps=(True, True), angle=35., uv=None):
    """A skin over rings of as many points each (Blender points)."""
    me = bpy.data.meshes.new(name)
    bm = bmesh.new()
    vs = [[bm.verts.new(p) for p in r] for r in rings]
    n = len(rings[0])
    for a, b in zip(vs, vs[1:]):
        for i in range(n):
            bm.faces.new((a[i], a[(i + 1) % n], b[(i + 1) % n], b[i]))
    if caps[0]:
        bm.faces.new(vs[0][::-1])
    if caps[1]:
        bm.faces.new(vs[-1])
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    if uv:
        l = bm.loops.layers.uv.new('UVMap')
        for f in bm.faces:
            for q in f.loops:
                q[l].uv = uv(q.vert.co)
    bm.to_mesh(me)
    bm.free()
    return smooth(add(name, me, mat), angle)


def fring(hx, y0, y1, r, z, n=8, cx=0.):
    """A rounded ring facing you: half width hx, from y0 to y1, at depth z."""
    return [P(x, y, z) for x, y in rrect(hx, (y1 - y0) / 2, r, n, cx, (y0 + y1) / 2)]


def tube(name, pts, r, mat, cyclic=False, res=4, smooth_=True):
    c = bpy.data.curves.new(name, 'CURVE')
    c.dimensions = '3D'
    c.bevel_depth = r
    c.bevel_resolution = res
    c.use_fill_caps = True
    s = c.splines.new('NURBS' if smooth_ else 'POLY')
    s.points.add(len(pts) - 1)
    for q, p in zip(s.points, pts):
        q.co = (*P(*p), 1)
    s.use_cyclic_u = cyclic
    if smooth_:
        s.order_u = 4
        s.use_endpoint_u = True
        c.resolution_u = 6
    return add(name, c, mat)


def rod(name, a, b, r, mat, bevel=0., seg=32):
    """A cylinder from a to b (the game's points)."""
    a, b = P(*a), P(*b)
    d = b - a
    me = bpy.data.meshes.new(name)
    bm = bmesh.new()
    bmesh.ops.create_cone(bm, cap_ends=True, segments=seg, radius1=r, radius2=r, depth=d.length)
    if bevel:
        e = [e for e in bm.edges if abs(e.verts[0].co.z - e.verts[1].co.z) < 1e-6]
        bmesh.ops.bevel(bm, geom=e, offset=bevel, segments=3, profile=.5, affect='EDGES')
    bm.to_mesh(me)
    bm.free()
    o = add(name, me, mat, Matrix.Translation((a + b) / 2) @ d.to_track_quat('Z', 'Y').to_matrix().to_4x4())
    return smooth(o, 40)


def text(name, s, size, mat, M, font='Rajdhani-Bold', depth=.004, align='LEFT'):
    c = bpy.data.curves.new(name, 'FONT')
    c.body = s
    c.size = size
    c.font = bpy.data.fonts.load(os.path.join(FONTS, font + '.ttf'), check_existing=True)
    c.extrude = depth
    c.bevel_depth = depth * .3
    c.align_x = align
    c.align_y = 'CENTER'
    return add(name, c, mat, M)


def quad(name, pts, mat):
    """A picture's face: its corners bottom left, bottom right, top right, top left (the game's points)."""
    me = bpy.data.meshes.new(name)
    me.from_pydata([P(*p) for p in pts], [], [(0, 1, 2, 3)])
    l = me.uv_layers.new(name='UVMap')
    for i, uv in enumerate(((0, 0), (1, 0), (1, 1), (0, 1))):
        l.data[i].uv = uv
    return add(name, me, mat)


def copy(o, name, M):
    c = bpy.data.objects.new(name, o.data)
    for m in o.modifiers:
        k = c.modifiers.new(m.name, m.type)
        for a in ('split_angle', 'use_edge_sharp', 'keep_sharp', 'weight'):
            if hasattr(m, a):
                setattr(k, a, getattr(m, a))
    bpy.context.scene.collection.objects.link(c)
    c.matrix_world = M
    return c


def light(name, kind, pos, at, color, power, size=1., size_y=None, angle=60., blend=.5, camera=False, glossy=True):
    d = bpy.data.lights.new(name, kind)
    d['led'] = any(color is c for c in LEDS)
    d.color = color
    d.energy = power
    if kind == 'AREA':
        d.shape = 'RECTANGLE' if size_y else 'SQUARE'
        d.size = size
        if size_y:
            d.size_y = size_y
    elif kind == 'SPOT':
        d.spot_size = math.radians(angle)
        d.spot_blend = blend
        d.shadow_soft_size = size
    elif kind == 'POINT':
        d.shadow_soft_size = size
    o = add(name, d)
    o.matrix_world = Matrix.Translation(P(*pos)) @ (P(*at) - P(*pos)).to_track_quat('-Z', 'Y').to_matrix().to_4x4()
    o.visible_camera = camera
    o.visible_glossy = glossy
    return o


def boxes(name, parts, mats, r=.01, seg=2):
    """Many rounded boxes in one mesh: parts are (centre, half size, material's index[, its own rounding])."""
    me = bpy.data.meshes.new(name)
    bm = bmesh.new()
    for p in parts:
        c, h, mi = p[:3]
        rr = p[3] if len(p) > 3 else r
        g = bmesh.ops.create_cube(bm, size=2.)['verts']
        for v in g:
            v.co = Vector((v.co.x * h[0], v.co.y * h[2], v.co.z * h[1])) + P(*c)
        fs = {f for v in g for f in v.link_faces}
        for f in fs:
            f.material_index = mi
        if rr > 0:
            es = {e for v in g for e in v.link_edges}
            bmesh.ops.bevel(bm, geom=list(es), offset=min(rr, .95 * min(h)), segments=seg, profile=.5, affect='EDGES', clamp_overlap=True, material=-1)
    bm.to_mesh(me)
    bm.free()
    o = add(name, me)
    for m in mats:
        me.materials.append(m)
    for p in me.polygons:
        p.use_smooth = True
    w = o.modifiers.new('normals', 'WEIGHTED_NORMAL')
    w.keep_sharp = False
    w.weight = 100
    return o


def torus(name, c, R, r, mat, n=64, k=12, squash=1.):
    """A ring facing you round c."""
    rings = []
    for i in range(n + 1):
        a = i * 2 * math.pi / n
        rings.append([P(c[0] + (R + r * math.cos(b)) * math.cos(a), c[1] + (R + r * math.cos(b)) * math.sin(a), c[2] + squash * r * math.sin(b)) for b in (j * 2 * math.pi / k for j in range(k))])
    return loft(name, rings, mat, (False, False), 60)
