"""Bakes the cream desk for the game (Assets/Scripts/Game/DeskCream.cs): desk.py's scene seen from the game's own camera, in layers. The
camera there hardly moves (a little sway, the first look's ease in), so each part keeps the picture this camera has of it, laid back onto
its real shape from where the camera stood: Cycles' light at full detail for the price of a texture. Each layer is rendered with everything
else still casting its light and shadow but not seen, so what a part hides is there when the view shifts; and twice, the lamps' light and
the LEDs' (in white: the game colours them from the phone's picker). The parts' shapes are written too. pack.py makes the one file.
Usage: PART=lamp|led [SCALE=.25] [SPP=24] [ONLY=keys,kb] python bake.py <textures> <work folder>"""
import os, sys, time
os.environ.update(SCENE='1', LOOK='cream', SHOT='main')
HERE = os.path.dirname(os.path.abspath(__file__))
WORK = os.path.abspath(sys.argv[2])
exec(compile(open(os.path.join(HERE, 'desk.py')).read(), 'desk.py', 'exec'))
import numpy as np
SCALE, ONLY = float(E('SCALE', '1')), E('ONLY')
os.makedirs(WORK, exist_ok=True)

# --- which layer each thing is in ----------------------------------------------------------------------------------------------------
for o in list(bpy.data.objects):
    if o.name.startswith(('Rack disk', 'Phone screen')):  # the game's own, live
        bpy.data.objects.remove(o)
n = lambda o, *a: o.name.startswith(a)
for name, s_ in (('read', .06), ('ready', .06)):  # the drive's two lights are off (the game lights them)
    for m in bpy.data.materials:
        if m.name == name:
            q = next(x for x in m.node_tree.nodes if x.type == 'EMISSION').inputs[1]
            q.default_value *= s_
for o in bpy.data.objects:
    g = o['group']
    k = ''
    if o.type in ('LIGHT', 'CAMERA'):
        pass
    elif g == 'room':
        k = '' if n(o, 'Rack lights') else 'room'   # (the servers' little lights blink: their places are written for the game)
    elif g in ('stand', 'glass'):
        k = g
    elif g in ('monitor', 'drive') or n(o, 'Lead'):
        k = 'things'
    elif g == 'keyboard':
        k = 'keys' if 'key' in o else 'kb'
    elif g == 'mouse':
        k = 'kb'
    elif g == 'extras':
        k = '' if n(o, 'Bar sleeve') else 'things'
    if n(o, 'Beam'):
        k = 'air'
    if n(o, 'Ray'):
        k = 'ray'
    o['layer'] = k
OF = {}
for o in bpy.data.objects:
    OF.setdefault(o['layer'], []).append(o)

# --- the camera's window on each layer, on the picture plane one unit in front of it: x right, y up ----------------------------------
cam = S.camera
inv = cam.matrix_world.inverted()
deps = bpy.context.evaluated_depsgraph_get()


def span(objs, pad):
    lo, hi = [9, 9], [-9, -9]
    for o in objs:
        for c in o.bound_box:
            p = inv @ (o.matrix_world @ Vector(c))
            for i in (0, 1):
                v = p[i] / -p.z
                lo[i], hi[i] = min(lo[i], v), max(hi[i], v)
    return [lo[0] - pad, hi[0] + pad, lo[1] - pad, hi[1] + pad]


mouse_ = [o for o in OF['kb'] if o['group'] == 'mouse']
b = span([o for o in mouse_ if not n(o, 'Mouse lead')], .035)
# layer: (seen, gone, window, dots a unit, samples x, sees through)
LAYERS = {
    'room': (['room', 'air'], [], [-.95, .95, -.56, .56], 1300, .6),
    'stand': (['stand', 'air', 'ray'], ['mouse'], span(OF['stand'], .012), 2000, 1.),
    'shade': (['stand'], [], b, 1200, 1.),
    'bare': (['stand'], ['mouse'], b, 1200, 1.),
    'things': (['things', 'air', 'ray'], [], span(OF['things'], .012), 2700, 1.),
    'kb': (['kb', 'air', 'ray'], [], span(OF['kb'], .012), 3000, 1.),
    'keys': (['keys', 'air', 'ray'], [], span(OF['keys'], .012), 3200, 1.),
    'glass': (['glass', 'air'], [], span(OF['glass'], .004), 1400, 1.),
}
F0 = cam.data.lens / cam.data.dof.aperture_fstop
S.render.film_transparent = True
S.render.use_border = False
S.cycles.adaptive_threshold = .012
meta = {}
for name, (seen, gone, w_, dots, spp) in LAYERS.items():
    iw, ih = [max(16, round((w_[i + 1] - w_[i]) * dots * SCALE / 8) * 8) for i in (0, 2)]
    w_ = [(w_[0] + w_[1]) / 2 - iw / dots / SCALE / 2, (w_[0] + w_[1]) / 2 + iw / dots / SCALE / 2, (w_[2] + w_[3]) / 2 - ih / dots / SCALE / 2, (w_[2] + w_[3]) / 2 + ih / dots / SCALE / 2]
    meta[name] = dict(window=w_, size=[iw, ih])
    if ONLY and name not in ONLY.split(','):
        continue
    t1 = time.time()
    for o in bpy.data.objects:
        o.hide_render = o['group'] in gone
        if o.type not in ('LIGHT', 'CAMERA'):
            o.visible_camera = o['layer'] in seen
            o.visible_transmission = o['layer'] != ''  # (nor through the servers' glass doors)
    if name == 'glass':  # its reflections, and the lamp's beam coming down in front of it
        for m in OF['glass'][0].data.materials:
            q = next(x for x in m.node_tree.nodes if x.type == 'BSDF_PRINCIPLED').inputs['Emission Strength']
            keep, q.default_value = q.default_value, 0.
        for m in bpy.data.materials:  # (the beam thinner there: the screen stays dark enough to read)
            if m.name.startswith('beam'):
                for x in m.node_tree.nodes:
                    if x.type == 'EMISSION':
                        x.inputs[0].default_value = [v * .22 for v in x.inputs[0].default_value[:3]] + [1]
    d = cam.data
    d.angle = 2 * math.atan((w_[3] - w_[2]) / 2)
    d.shift_x, d.shift_y = (w_[0] + w_[1]) / 2 / (w_[3] - w_[2]), (w_[2] + w_[3]) / 2 / (w_[3] - w_[2])
    d.dof.use_dof = name == 'room'
    d.dof.aperture_fstop = d.lens / F0
    r.resolution_x, r.resolution_y = iw, ih
    c.samples = int(SPP * spp)
    r.filepath = os.path.join(WORK, '%s_%s.exr' % (name, PART))
    bpy.ops.render.render(write_still=True)
    if name == 'glass':  # (the last one: the beam stays thin)
        q.default_value = keep
    print('baked', name, PART, iw, 'x', ih, round(time.time() - t1), 's', flush=True)
json.dump(meta, open(os.path.join(WORK, 'layers.json'), 'w'), indent=1)
