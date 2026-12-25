"""The arena looks' materials: concrete, painted steel, stencilled paint, wood, and letters cut from the game's fonts. Used by the mockup's looks
(looks.py) and by the kit the game itself draws with (../ArenaKit)."""
import math, os, sys
HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, os.path.join(HERE, '..', 'Desk'))
import bpy
from kit import FONTS, Mat, lin
from solids import U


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


FACES = []  # each wall material's dial (rounded): turned a little for another panel, its ends stay the same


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


def concrete(name, color, wet=0., stain=.5, rough=.86, pool_=.58):
    """Poured concrete, stained; wet: puddles, `pool_` as bright as the rest (they mirror the night on top of it)."""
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
        c = mix(m, pool, c, tuple(v * pool_ for v in color))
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


def text(s, size, mat, M, font='Rajdhani-Bold', depth=.002):
    """Letters `size` units high at the matrix M (Edge.frame, or floor())."""
    c = bpy.data.curves.new('Text', 'FONT')
    c.body, c.size, c.extrude, c.align_x, c.align_y = s, size * U * 1.42, depth, 'CENTER', 'CENTER'
    c.font = bpy.data.fonts.load(os.path.join(FONTS, font + '.ttf'), check_existing=True)
    c.materials.append(mat)
    o = bpy.data.objects.new('Text ' + s, c)
    o.matrix_world = M
    bpy.context.scene.collection.objects.link(o)
