"""The cream desk's shapes for the game (see bake.py): what the baked pictures are laid on. Flat details (print, vents, stitches) are only
in the pictures. A group's corners: x, y, z as the game has them, and how much each follows the group's move (the mouse's lead: all the way
at the mouse, not at all by the drive). Also where the servers' little lights are. Writes shapes.npz.   Usage: python shapes.py <textures> <work folder>"""
import os, sys
os.environ.update(SCENE='1', LOOK='cream', SHOT='main')
HERE = os.path.dirname(os.path.abspath(__file__))
WORK = os.path.abspath(sys.argv[2])
exec(compile(open(os.path.join(HERE, 'desk.py')).read(), 'desk.py', 'exec'))
import numpy as np

EYE = np.array(POS0)
END = np.array([0, GY, F + .12 - GH / 2 / TV])                          # where the zoom into the glass ends
EYES = [EYE + [x, y, 0] for x in (-.45, 0, .45) for y in (-.25, .25)] + [EYE * .4 + END * .6, EYE * .15 + END * .85, END, EYE * 1.55]
FLAT = ('Stitches', 'Grille', 'Stripe', 'Top vents', 'Seam', 'Ladder', 'Screw', 'Knob mark', 'Power light', 'Read light', 'Ready light', 'Drive power', 'Key light', 'Under strip', 'Mouse stripe',
        'Desk face', 'Keyboard board', 'Slot lip', 'Light pipe', 'Drive dark', 'Lip light')


def grab(o, deps):
    e = o.evaluated_get(deps)
    me = e.to_mesh()
    me.calc_loop_triangles()
    v = np.empty(len(me.vertices) * 3, np.float64)
    me.vertices.foreach_get('co', v)
    t = np.empty(len(me.loop_triangles) * 3, np.int64)
    me.loop_triangles.foreach_get('vertices', t)
    M = np.array(o.matrix_world)
    v = v.reshape(-1, 3) @ M[:3, :3].T + M[:3, 3]
    e.to_mesh_clear()
    return v[:, [0, 2, 1]], t.reshape(-1, 3)


def join(objs, deps, weight=None):
    """One shape: corners at the same place made one, faces no camera ever sees left out."""
    vs, ts, n = [], [], 0
    for o in objs:
        v, t = grab(o, deps)
        vs.append(v)
        ts.append(t + n)
        n += len(v)
    v, t = np.concatenate(vs), np.concatenate(ts)
    a, b, c_ = (v[t[:, i]] for i in range(3))
    nrm = np.cross(c_ - a, b - a)                                      # (y and z swapped turned them round)
    size = np.linalg.norm(nrm, axis=1)
    mid = (a + b + c_) / 3
    seen = np.zeros(len(t), bool)
    for q in EYES:
        d = q - mid
        seen |= (nrm * d).sum(1) > -.03 * size * np.linalg.norm(d, axis=1)
    t = t[seen & (size > 1e-9)]
    key = np.round(v / .0005).astype(np.int64)
    u, back = np.unique(key, axis=0, return_inverse=True)
    t = back.reshape(-1)[t]
    t = t[(t[:, 0] != t[:, 1]) & (t[:, 1] != t[:, 2]) & (t[:, 0] != t[:, 2])]
    used, back = np.unique(t, return_inverse=True)
    v = u[used] * .0005
    return v, back.reshape(-1, 3), (np.zeros(len(v)) if weight is None else weight(v))


for o in bpy.data.objects:                                             # rounder than the picture needs is only weight
    if o.type == 'CURVE':
        o.data.bevel_resolution = min(o.data.bevel_resolution, 1 if o.data.dimensions == '2D' else 2)
        o.data.resolution_u = min(o.data.resolution_u, 4)
deps = bpy.context.evaluated_depsgraph_get()
OB = [o for o in bpy.data.objects if o.type in ('MESH', 'CURVE') and not o.name.startswith(FLAT + ('Beam', 'Ray', 'Card', 'Rack disk', 'Phone screen', 'Bar sleeve'))]
n = lambda o, *a: o.name.startswith(a)
out = {}


def put(name, objs, weight=None):
    v, t, w = join(objs, deps, weight)
    out[name + '.v'], out[name + '.t'], out[name + '.w'] = v.astype(np.float32), t.astype(np.int32), w.astype(np.float32)
    print('%-12s %6d corners %6d faces' % (name, len(v), len(t)))


full = lambda v: np.ones(len(v))


def lead(v):
    k = np.clip((-1.05 - v[:, 2]) / 1.05, 0, 1)
    return k * k * (3 - 2 * k)


KEYS = json.load(open(T('keys.json')))
G = lambda g, *skip: [o for o in OB if o['group'] == g and not (skip and n(o, *skip))]
put('stand', G('stand'))
put('things', G('monitor') + G('drive') + [o for o in G('keyboard') if n(o, 'Lead')] + G('extras', 'Rack side', 'Rack back', 'Rack front'))
put('keyboard', [o for o in G('keyboard', 'Lead') if 'key' not in o])
for o in OB:
    if 'key' in o:
        k = KEYS[o['key']]
        put('key%d_%d' % (k['row'], round(k['col'] * 4)), [o], full)     # (DeskCream.cs finds it by its row and place)
put('mouse', G('mouse', 'Mouse lead', 'Mouse left'), full)
put('button', [o for o in G('mouse') if n(o, 'Mouse left')], full)
put('lead', [o for o in G('mouse') if n(o, 'Mouse lead')], lead)
put('panes', [o for o in G('extras') if n(o, 'Rack side', 'Rack back')])
put('front', [o for o in G('extras') if n(o, 'Rack front')])
put('glass', G('glass'))
# the servers' lights: middle, half size, which (0 LED colour, 1 green, 2 amber)
spots = []
for o in bpy.data.objects:
    if n(o, 'Rack lights'):
        c_ = [0, 1, 2][['led', 'led.001', 'led.002'].index(o.data.materials[0].name)]
        v = np.array([o.matrix_world @ x.co for x in o.data.vertices]).reshape(-1, 8, 3)[:, :, [0, 2, 1]]
        for b in v:
            lo, hi = b.min(0), b.max(0)
            spots.append([(lo[0] + hi[0]) / 2, (lo[1] + hi[1]) / 2, lo[2] - .004, (hi[0] - lo[0]) / 2, (hi[1] - lo[1]) / 2, c_])
out['spots'] = np.array(spots, np.float32)
print('lights', len(spots))
np.savez(os.path.join(WORK, 'shapes.npz'), **out)
