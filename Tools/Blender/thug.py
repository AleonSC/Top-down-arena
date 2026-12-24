"""Models, rigs and animates the Thug (the Heavyweight) in Blender: writes Thug.blend, which export.py turns into the game's mesh.
  python -m pip install bpy numpy     (or: blender -b -P Tools/Blender/thug.py)
  python Tools/Blender/thug.py        then  python Tools/Blender/export.py Tools/Blender/Thug.blend
Running it again overwrites Thug.blend: once that has been edited by hand, only export.py is needed."""
import os, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from kit import *

# --- the materials; the game gives them their colours of the moment (Game/Views/Models/ThugModel.cs) ---
MATS = dict(Skin=(0.62, 0.36, 0.24), Lip=(0.4, 0.17, 0.13), Top=(0.42, 0.41, 0.5), Suit=(0.85, 0.3, 0.05), Boot=(0.3, 0.16, 0.08), Sole=(0.06, 0.055, 0.06),
            Tape=(0.66, 0.6, 0.48), TapeP=(0.66, 0.6, 0.48), Knuckle=(0.45, 0.13, 0.1), KnuckleP=(0.45, 0.13, 0.1), Ink=(0.05, 0.09, 0.24), Steel=(0.55, 0.58, 0.64),
            Plate=(0.45, 0.5, 0.58), Trim=(0.13, 0.14, 0.18), Eye=(0.95, 0.95, 0.9), Dark=(0.05, 0.035, 0.04), Rivet=(0.75, 0.78, 0.84), Vein=(0.5, 0.03, 0.03), Number=(0.8, 0.76, 0.68))
SHINE = dict(Rivet=(0.3, 1.0), Steel=(0.3, 1.0), Plate=(0.35, 1.0), Trim=(0.5, 0.6), Boot=(0.5, 0), Sole=(0.7, 0), Skin=(0.5, 0))

SH, AD, AN = V(0, 14, 34.5), unit(V(0, 0.72, -0.694)), unit(V(0, 0.694, 0.72))  # its left arm (y +, the one it punches with) at rest: its shoulder, along it, the back of the hand
UP, FORE = 14.0, 14.0                                                          # upper arm and forearm


def arm(s, x=0.0, n=0.0, k=1):
    """A place on its left (k 1) or right arm at rest: s along it, x ahead, n out from the back of the hand."""
    p = SH + AD * s + AN * n + V(x, 0, 0); return V(p[0], p[1] * k, p[2])


def ball(p, r): return (*p, r)


def body_parts():
    p = [
        [(-0.4, 0, 30, (9.2, 12.6, 8.6))], [(1.2, 0, 23.4, (8.2, 9.8, 6.4))], [(1, 0, 19, (7.4, 8.8, 4))],         # ribs, belly, hips
        [(-3.4, 0, 35, (6.8, 9, 5.4))],                                                                          # the hunch
    ]
    side = [
        [(5.6, 5.2, 32, (4.6, 6.2, 4.7))],                                                                      # chest
        [(-2.4, 9, 29.5, (6, 5, 7.4)), (-0.6, 7.2, 23, (5, 3.4, 3))],                                           # lats
        [(-5.6, 5, 33.2, (4.6, 5.4, 5.4))],                                                                     # upper back
        [(0, 4.4, 39.8, 3.6), (-0.6, 12.6, 36.6, 3.8), (-4, 5, 35.6, 4)],                                        # traps
        [ball(arm(-1.4, 0.2, 0.7), 6.7), ball(arm(2.6, 0, 0.8), 6.1)], [ball(arm(7.4, 0, 1.4), 3.3), ball(arm(1.5, 0, 2.6), 5)],  # shoulder
        [ball(arm(4, 1.5, -0.4), 4.1), ball(arm(7.6, 2.1, -0.2), 4.5), ball(arm(11.6, 0.8, 0), 3.2)],              # biceps
        [ball(arm(3.4, -2, 0), 3.9), ball(arm(7, -2.3, 0.4), 4.3), ball(arm(12.6, -0.9, 0), 3.3)],                 # triceps
        [ball(arm(12.4), 3.7), ball(arm(15), 3.9)],                                                              # elbow
        [ball(arm(15, 1.3, 0.8), 3.7), ball(arm(18, 1.6, 0.9), 4.5), ball(arm(27.6, 0, 0), 3.3)],                  # forearm
        [ball(arm(15.4, -1.4, -0.4), 3.6), ball(arm(18.6, -1.3, -0.6), 4.3), ball(arm(27.6, 0, 0), 3.2)],
    ]
    return p + mirrored(side)


def head_parts():
    return [
        [(-2.4, 0, 36.4, 5.6), (1.6, 0, 41, 5)],                                                                 # the neck, wide as the skull
        [(-1.6, 0, 41.8, 3.4), (-0.2, 0, 43.4, 3.4)],                                                            # its roll
        [(1.8, 0, 46, (5.6, 5.3, 5.2)), (2.6, 0, 44, (5.4, 5.1, 5))],                                            # skull
        [(5.4, 0, 40.8, (3.2, 3.9, 2.2)), (3, 0, 42, (4.6, 5.2, 2.6)), (6.4, 0, 40.4, (2, 2.8, 1.7))],             # jaw
        [(6.8, 0, 42.8, (1.8, 2.6, 1.5))],                                                                     # mouth
        [(7.6, 0, 44.4, (1.7, 1.45, 1.2)), (7, 0, 46.2, 0.9)],                                                   # nose
    ] + mirrored([
        [(6.7, 0.8, 46.6, 1.15), (5.4, 4, 47.4, 1.3)],                                                           # brow
        [(5.6, 3.2, 43.8, 1.5)],                                                                               # cheek
        [(1.4, 5.3, 44.6, (1.3, 0.8, 1.9)), (0.9, 5.7, 45.4, (1.2, 0.7, 1.2))],                                  # ear
    ])


def fist(k):
    h = [[ball(arm(s, x, n, k), 2.7) for s in (28.6, 34.6) for x in (-3.9, 3.9) for n in (-1.7, 1.3)]]              # palm
    for i in range(4):
        x = (i - 1.5) * 3.35; o = 0.55 if i in (0, 3) else 0
        pts = [(34.4 - o, 2.5, 2.45), (38.3 - o, 1.7, 2.15), (38 - o, -2.6, 2.05), (34, -3.9, 1.95)]
        for a, b in zip(pts, pts[1:]): h.append([ball(arm(a[0], x, a[1], k), a[2]), ball(arm(b[0], x, b[1], k), b[2])])
    th = [(29.6, 5.4, -0.6, 2.4), (33.6, 7, -2.2, 2.2), (37, 4.6, -5, 2), (37.2, 1.6, -5.6, 1.8)]
    for a, b in zip(th, th[1:]): h.append([ball(arm(a[0], a[1], a[2], k), a[3]), ball(arm(b[0], b[1], b[2], k), b[3])])
    return h


def build(level):
    """Every piece at rest, name -> object, for one level of detail: 0 close up, 1 at play size, 2 far off."""
    out = {}; k0 = (1, 0.44, 0.17)[level]; fine = level == 0; mid = level < 2; n = lambda full, least=5: max(least, round(full * (1, 0.7, 0.5)[level]))
    few = lambda t: max(16, int(t * k0))
    names = {n: material(n, c, *SHINE.get(n, (0.8, 0)), glow=2.0 if n == 'Eye' else 0.0) for n, c in MATS.items()}

    # the bare body, its tattoo sleeve cut into the right arm
    whole = fused('Body', body_parts(), 0.38, 5)
    top = fused('Top', [[(x, y, z, tuple(q + 0.75 for q in ((r, r, r) if np.isscalar(r) else r))) for x, y, z, r in p] for p in body_parts() if max(abs(b[1]) for b in p) < 12.7], 0.4, 7)
    scoop = solid('c', lambda bm: hull(bm, [(6, 0, 41, (5, 6.6, 6)), (14, 0, 41, (5, 6.6, 7)), (2, 0, 46, (6, 6.8, 6))]))
    boolean(top, scoop)
    boolean(top, solid('c', lambda bm: hull(bm, [(-8, 0, 43, (6, 5.6, 5)), (0, 0, 46, (6, 6, 6)), (-14, 0, 44, (5, 5.6, 4.6))])))
    for k in (-1, 1):
        boolean(top, solid('c', lambda bm: hull(bm, [(0, k * 15.4, 36, (8.4, 5.6, 9.4)), (0, k * 22, 36, (9, 6, 10)), (0, k * 17, 31, (6.4, 4.4, 5))])))
    boolean(top, solid('c', lambda bm: hull(bm, [(0, 0, -12, 30)])))
    body = whole.copy(); body.data = whole.data.copy(); bpy.context.collection.objects.link(body)
    drop_hidden(body, [top], 0.6); drop_where(body, lambda p: np.dot(p * V(1, np.sign(p[1]), 1) - SH, AD) > 21.6 and abs(p[1]) > 16)  # (under the vest and the tape)
    decimated(body, few(1050))
    sleeve = lambda p: p[1] < -16.5
    bands = [(4.6, 5.8), (6.7, 7.2), (8.1, 10), (11, 11.5), (15.4, 15.9), (16.8, 18.4), (19.2, 19.7)] if fine else [(4.6, 6), (8, 10), (16, 18)]
    cut(body, [(arm(s, k=-1), V(0, -AD[1], AD[2])) for q in bands for s in q], sleeve)
    along = lambda p: float(np.dot(p * V(1, -1, 1) - SH, AD))
    paint(body, lambda c, f: 'Ink' if sleeve(c) and any(a < along(c) < b for a, b in bands) else 'Skin', names)
    shaded(body, lambda p: 1.0)
    out['Body'] = body
    drop_hidden(top, [whole], 0.3); cloth = top.copy(); cloth.data = top.data.copy(); decimated(top, few(430)); paint(top, 'Top', names); out['Top'] = top

    skull = fused('Head', head_parts(), 0.24, 4); head = skull.copy(); head.data = skull.data.copy(); bpy.context.collection.objects.link(head)
    drop_hidden(head, [whole], 0.5); decimated(head, few(560)); paint(head, 'Skin', names)
    shaded(head, lambda p: 0.72 if p[2] < 42.6 and p[0] > 1.5 and p[2] > 38.6 else 0.86 if p[2] > 47 - 0.25 * p[0] else 1.0)   # stubble, a shaved scalp
    out['Head'] = head

    def face(bm):
        for k in (-1, 1): hull(bm, [(6.75, k * 1.5, 45.2, (0.55, 0.75, 0.6)), (6.1, k * 3.2, 45.3, (0.55, 0.6, 0.6))], 6)
    def lines(bm):
        for k in (-1, 1): hull(bm, [(7.9, k * 0.8, 46.25, 0.62), (6.4, k * 4.3, 47.6, 0.5)], 5)                        # the scowl
        if fine: hull(bm, [(8.35, -1.9, 42.0, 0.36), (8.6, 0, 42.3, 0.36), (8.35, 1.9, 42.0, 0.36)], 4)            # a hard mouth
    if mid:
        eyes = solid('Eyes', face); paint(eyes, 'Eye', names); out['Eyes'] = eyes
        d = solid('Lines', lines); paint(d, 'Dark', names); out['Lines'] = d
    if fine:
        t = tree(skull); on = lambda x, y: G(t.ray_cast(B((x, y, 60)), Vector((0, 0, -1)))[0])
        scar = solid('Scar', lambda bm: pipe(bm, [on(x, y) for x, y in ((4.8, -2.2), (3, -2.9), (0.8, -3), (-1.4, -3.7))], 0.36)); paint(scar, 'Lip', names); out['Scar'] = scar
    bpy.data.objects.remove(skull)

    # fists, taped to the forearm in overlapping turns
    for k, tag in ((-1, 'R'), (1, 'L')):
        f = fused('Fist' + tag, fist(k), 0.3, 3); wrap = lambda bm: [tube(bm, arm(20.4 + i * 1.9, k=k), arm(23.2 + i * 1.9, k=k), [(0, 4.95 - i * 0.2), (0.92, 4.4 - i * 0.2)], n(12, 6)) for i in range(4)] if mid else [tube(bm, arm(20.4, k=k), arm(29, k=k), [(0, 4.9), (1, 4)], 6)]
        t = solid('Tape' + tag, wrap); drop_hidden(t, [f], 0.4)
        tape, kn = ('Tape', 'Knuckle') if k < 0 else ('TapeP', 'KnuckleP')
        decimated(f, few(400)); paint(f, tape, names); paint(t, tape, names); row = [[ball(arm(34.2, (i - 1.5) * 3.35, 3.2, k), 1.95), ball(arm(37.3, (i - 1.5) * 3.35, 2.7, k), 1.85)] for i in range(4)] if mid else [[ball(arm(35.4, x, 3, k), 2.2) for x in (-5, 5)]]
        pad = solid('Pads' + tag, lambda bm: [hull(bm, p, n(8, 5)) for p in row]); drop_hidden(pad, [f], 0.1); paint(pad, kn, names); out['Pads' + tag] = pad   # knuckles, bloodied
        out['Fist' + tag] = f; out['Tape' + tag] = t
    cuff = solid('Cuff', lambda bm: (tube(bm, arm(18.8), arm(21), [(0, 5.2), (0.18, 5.7), (0.82, 5.6), (1, 5.1)] if fine else [(0, 5.5), (1, 5.5)], n(14, 6)), tube(bm, arm(19.2, 0, 5), arm(20.8, 0, 5), [(0, 1.4), (1, 1.4)], n(6, 3))))
    paint(cuff, 'Steel', names); out['Cuff'] = cuff
    links = lambda bm: [torus(bm, arm(20, 0, 7.4 + i * 2.35), (1, 0, 0) if i % 2 else AD, 1.0, 0.45, n(8, 6), 4 if fine else 3, 1.55, AN) for i in range(5)]
    if mid: c = solid('Chain', links); paint(c, 'Steel', names); out['Chain'] = c

    # the jumpsuit, rolled down and tied, and the boots
    legs = [[(0.6, 0, 18, (7.6, 9.2, 3.6)), (0, 0, 15, (6.8, 8.4, 2.6))]] + mirrored([
        [(0, 5, 16, 5), (0.7, 7.3, 10.6, 4.4)], [(0.7, 7.3, 10.6, 4.3), (-0.2, 7.8, 5.6, 3.7)], [(0.1, 7.7, 5.6, (4.9, 4.8, 1.3)), (0.1, 7.7, 4.6, (4.6, 4.5, 0.9))], [(1.4, 7.3, 9.6, (3.8, 3.9, 1.4))]])
    suit = decimated(fused('Suit', legs, 0.36, 3), few(360)); paint(suit, 'Suit', names); out['Suit'] = suit
    roll = [[(1 + 8.6 * math.cos(a) + 0.3 * math.sin(5 * a), 10.4 * math.sin(a), 20 + 0.5 * math.sin(3 * a), 1.9 + 0.3 * math.sin(7 * a)),
             (1 + 8.6 * math.cos(b) + 0.3 * math.sin(5 * b), 10.4 * math.sin(b), 20 + 0.5 * math.sin(3 * b), 1.9 + 0.3 * math.sin(7 * b))] for a, b in ((math.tau * i / 20, math.tau * (i + 1) / 20) for i in range(20))]
    roll += [[(10.4, 0, 19.8, (1.9, 2.4, 2))], [(10.6, 1, 19.4, 1.5), (11.6, 3.6, 14, 1.7), (11, 4.8, 9.6, 1.3)], [(10.6, -1, 19.4, 1.5), (11.8, -2.6, 14.6, 1.7), (11.4, -3.4, 11, 1.3)]]
    roll = drop_hidden(fused('Roll', roll, 0.34, 2), [whole], 0.5); decimated(roll, few(360)); paint(roll, 'Suit', names); shaded(roll, lambda p: 1.12); out['Roll'] = roll
    for k, tag in ((-1, 'R'), (1, 'L')):
        upper = fused('Boot' + tag, [[(0, k * 7.8, 5, (3.4, 3.3, 2)), (-0.4, k * 7.8, 2.6, (3.6, 3.2, 1.8))], [(-0.6, k * 7.8, 2.6, (3.4, 3.2, 1.8)), (6.4, k * 8.2, 2.2, (3, 3.5, 1.7))], [(6.6, k * 8.2, 2.3, (3, 3.4, 2))],
                                     [(0, k * 7.8, 5.6, (3.2, 3.1, 0.9))]], 0.28, 2)
        decimated(upper, few(180)); paint(upper, 'Boot', names); out['Boot' + tag] = upper
        sole = solid('Sole' + tag, lambda bm: (hull(bm, [(-1.8, k * 7.8, 0.7, (2.9, 3.3, 0.7)), (0.6, k * 7.8, 0.7, (2.9, 3.2, 0.7))], 12), hull(bm, [(3.6, k * 8.1, 0.7, (2.9, 3.7, 0.6)), (7, k * 8.3, 0.7, (3.1, 3.7, 0.6))], 12)))
        decimated(sole, few(80))
        if mid: paint(sole, 'Sole', names); out['Sole' + tag] = sole
        else: bpy.data.objects.remove(sole)

    # the steel it braces with: a ridged shoulder shell, its rim and rivets
    for k, tag in ((-1, 'R'), (1, 'L')):
        c = arm(0.6, 0, 1.4, k); o = unit(V(0, AN[1] * k, AN[2])); al = unit(V(0, AD[1] * k, AD[2]))
        dome = solid('Plate' + tag, lambda bm: hull(bm, [ball(c, 8.6), ball(c + al * 3.4, 7.6)], 20))
        boolean(dome, solid('c', lambda bm: hull(bm, [ball(c - o * 12.6, 14)], 20)))
        boolean(dome, solid('c', lambda bm: hull(bm, [ball(V(0, k * 3, 40), 6.4), ball(V(0, k * 3, 46), 6.4)], 12)))
        decimated(dome, few(130)); paint(dome, 'Plate', names); out['Plate' + tag] = dome
        if not mid: continue
        def trim(bm):
            for s, r in ((-3.2, 7.7), (1.6, 8.7), (6.2, 7.6)):                                                  # three ridges over it
                pts = [c + al * s + (o * math.cos(a) + V(math.sin(a), 0, 0)) * r for a in np.linspace(-1.15, 1.15, n(8))]
                loft(bm, [[bm.verts.new(B(p + al * dx + unit(p - c - al * s) * dz)) for dx, dz in ((-0.7, -0.4), (-0.5, 0.75), (0.5, 0.75), (0.7, -0.4))] for p in pts])
        tr = solid('Trim' + tag, trim); paint(tr, 'Trim', names); out['Trim' + tag] = tr
        if not fine: continue
        rv = solid('Rivets' + tag, lambda bm: [hull(bm, [ball(c + al * s + (o * math.cos(a) + V(math.sin(a), 0, 0)) * r, 0.8)], 5) for s, r in ((-0.8, 8.5), (3.9, 8.3)) for a in (-0.85, 0, 0.85)])
        paint(rv, 'Rivet', names); out['Rivets' + tag] = rv
    if mid: out['Number'] = number(cloth, names, 4 if fine else 2)
    if fine: out['Veins'] = veins(whole, names)
    bpy.data.objects.remove(whole); bpy.data.objects.remove(cloth)
    for o in out.values():
        for f in o.data.polygons: f.use_smooth = True
        o.data.set_sharp_from_angle(angle=math.radians(38))
        weigh(o, bones_of(o.name.split('.')[0]))
    steel = [o for name, o in out.items() if name[:5] in ('Plate', 'TrimL', 'TrimR', 'Rivet')]
    occlusion([o for o in out.values() if o not in steel]); occlusion(steel, floor=0.6)
    return out


def number(top, names, n):
    """Two seven-segment digits lying on the back of the tank top: every bar its own material (N<digit><bar>), so the game lights those it needs."""
    t = tree(top); bm = bmesh.new(); me = bpy.data.meshes.new('Number'); ob = bpy.data.objects.new('Number', me); bpy.context.collection.objects.link(ob)
    hw, hh, th = 2.15, 3.3, 0.72; z0 = 30.2
    bars = [(-hw, hh, hw, hh), (-hw, hh, -hw, 0), (hw, hh, hw, 0), (-hw, 0, hw, 0), (-hw, 0, -hw, -hh), (hw, 0, hw, -hh), (-hw, -hh, hw, -hh)]
    def on(y, z):
        h = t.ray_cast(B((-40, -y, z)), (B((0, -y, z)) - B((-40, -y, z))).normalized()); return bm.verts.new(h[0] + h[1] * 0.22 * U)
    for d in range(2):
        for i, (y0, za, y1, zb) in enumerate(bars):
            m = material(f'N{d}{i}', MATS['Number'], 0.8); me.materials.append(m); flat = za == zb; c = -3.5 if d == 0 else 3.5
            if flat: y0 -= th; y1 += th
            row = [(lerp(y0, y1, u), lerp(za, zb, u)) for u in np.linspace(0, 1, n)]
            vs = [(on(c + y + (0 if flat else -th), z0 + z + (th if flat else 0)), on(c + y + (0 if flat else th), z0 + z - (th if flat else 0))) for y, z in row]
            for a, b in zip(vs, vs[1:]): bm.faces.new((a[0], b[0], b[1], a[1])).material_index = d * 7 + i
    bm.normal_update()
    for f in bm.faces:
        if G(f.normal * U)[0] > 0: f.normal_flip()
    bm.to_mesh(me); bm.free(); return ob


def veins(whole, names):
    """Swollen veins, half sunk in the skin: shown as it enrages."""
    t = tree(whole); bm = bmesh.new()
    def run(pts, r):
        fine = [lerp(a, b, u) for a, b in zip(pts, pts[1:]) for u in (0, 0.5)] + [pts[-1]]
        pipe(bm, [G(t.find_nearest(B(p))[0]) for p in fine], r, 4)
    for k in (-1, 1):
        run([V(3, k * 5.4, 43), V(2.4, k * 8, 42), V(3, k * 11, 41), V(3.4, k * 14, 40)], 0.42)
        run([V(2.4, k * 8, 42), V(-1, k * 10, 42), V(-3.4, k * 12.4, 40)], 0.36)
        run([arm(-1, 4, 6, k), arm(2.4, 3.4, 6, k), arm(5.4, 5, 4, k), arm(9, 6, 2, k), arm(12, 5, 0, k)], 0.42)
        run([arm(2.4, 3.4, 6, k), arm(5, 1, 7, k), arm(8, 0, 7, k)], 0.36)
    ob = mesh_object('Veins', bm); paint(ob, 'Vein', names); return ob


# --- the skeleton: name -> (parent, head, tail), at rest; the arms and legs, a side at a time ---
def skeleton():
    s = dict(pelvis=(None, V(0, 0, 16.5), V(0, 0, 21)), spine=('pelvis', V(0, 0, 21), V(0, 0, 27)), chest=('spine', V(0, 0, 27), V(0, 0, 37)), head=('chest', V(0.4, 0, 38), V(2.4, 0, 47)))
    for k, t in ((1, 'L'), (-1, 'R')):
        s['uarm' + t] = ('chest', arm(0, k=k), arm(UP, k=k)); s['farm' + t] = ('uarm' + t, arm(UP, k=k), arm(UP + FORE, k=k)); s['fist' + t] = ('farm' + t, arm(UP + FORE, k=k), arm(38, k=k))
        s['plate' + t] = ('chest', arm(0, 0, 2, k), arm(0, 0, 9, k))
        s['thigh' + t] = ('pelvis', V(0, k * 5.4, 16), V(0.6, k * 7.2, 9.8)); s['shin' + t] = ('thigh' + t, V(0.6, k * 7.2, 9.8), V(0, k * 7.8, 3.8)); s['foot' + t] = ('shin' + t, V(0, k * 7.8, 3.8), V(7, k * 8.2, 1.2))
    s['chain1'] = ('farmL', arm(20, 0, 6), arm(20, 0, 11)); s['chain2'] = ('chain1', arm(20, 0, 11), arm(20, 0, 18))
    return s


def torso_rule(p):
    a, b = smooth(17.5, 23, p[2]), smooth(24, 31, p[2])
    return dict(pelvis=1 - a, spine=a * (1 - b), chest=a * b)


def body_rule(p):
    t = 'L' if p[1] > 0 else 'R'; q = V(p[0], abs(p[1]), p[2]); w = smooth(-3.5, 3.5, q[1] - 15)
    if w <= 0: return torso_rule(p)
    s = float(np.dot(q - SH, AD)); e, h = smooth(UP - 2.8, UP + 2.8, s), smooth(22, 28.5, s)
    r = {'uarm' + t: w * (1 - e), 'farm' + t: w * e * (1 - h), 'fist' + t: w * e * h}
    if w < 1: r['chest'] = 1 - w
    return r


def leg_rule(p):
    t = 'L' if p[1] > 0 else 'R'; a = smooth(18, 13.4, p[2]) * smooth(0.4, 3, abs(p[1])); b = smooth(11.8, 8, p[2])
    return {'pelvis': 1 - a, 'thigh' + t: a * (1 - b), 'shin' + t: a * b}


def smooth(a, b, x):  # (kit's, either way round)
    x = min(1.0, max(0.0, (x - a) / (b - a))); return x * x * (3 - 2 * x)


def bones_of(piece):
    t = piece[-1]
    if piece in ('Body', 'Veins'): return body_rule
    if piece in ('Top', 'Number'): return torso_rule
    if piece == 'Head': return lambda p: dict(chest=1 - smooth(37.4, 42.4, p[2]), head=smooth(37.4, 42.4, p[2]))
    if piece in ('Eyes', 'Lines', 'Scar'): return 'head'
    if piece[:4] in ('Fist', 'Tape', 'Pads'): return lambda p: (lambda h: {'farm' + t: 1 - h, 'fist' + t: h})(smooth(22, 28.5, float(np.dot(V(p[0], abs(p[1]), p[2]) - SH, AD))))
    if piece == 'Cuff': return 'farmL'
    if piece == 'Chain': return lambda p: (lambda h: dict(chain1=1 - h, chain2=h))(smooth(10.6, 12.4, float(np.dot(p - SH, AN))))
    if piece == 'Suit': return leg_rule
    if piece == 'Roll': return lambda p: dict(pelvis=1 - smooth(19, 23, p[2]) * 0.5, spine=smooth(19, 23, p[2]) * 0.5)
    if piece[:4] in ('Boot', 'Sole'): return lambda p: {'foot' + t: 1 - smooth(5, 6.4, p[2]), 'shin' + t: smooth(5, 6.4, p[2])}
    return 'plate' + t


# --- the poses, in the body frame; two-bone arms and legs reach for where the fists and feet go ---
def turn(pitch=0.0, yaw=0.0, roll=0.0):
    """Nose down +, toward its left +, leaning to its left +: as a matrix of the body frame."""
    cp, sp, cy, sy, cr, sr = math.cos(pitch), math.sin(pitch), math.cos(yaw), math.sin(yaw), math.cos(roll), math.sin(roll)
    return np.array([[cy, -sy, 0], [sy, cy, 0], [0, 0, 1]]) @ np.array([[cp, 0, sp], [0, 1, 0], [-sp, 0, cp]]) @ np.array([[1, 0, 0], [0, cr, sr], [0, -sr, cr]])


def frame(d, hint):
    d = unit(d); h = unit(np.asarray(hint, float) - d * np.dot(hint, d)); return np.stack([d, h, np.cross(d, h)], 1)


BONES = skeleton()


class Pose:
    """Each bone's turn from its rest and where its head is."""
    def __init__(self): self.rot = {}; self.at = {}; self.slide = {}
    def set(self, b, rot, slide=(0, 0, 0)):
        par, head, _ = BONES[b]; self.rot[b] = rot; self.slide[b] = np.asarray(slide, float)
        self.at[b] = (head if par is None else self.at[par] + self.rot[par] @ (head - BONES[par][1])) + self.slide[b]
    def spot(self, b, p): return self.at[b] + self.rot[b] @ (p - BONES[b][1])


def limb(P, up, lo, to, hint, rest_hint):
    """Bends the two bones up, lo so that lo's tail is at `to`, the joint pushed toward hint."""
    P.set(up, np.eye(3)); a = P.at[up]; l1 = np.linalg.norm(BONES[up][2] - BONES[up][1]); l2 = np.linalg.norm(BONES[lo][2] - BONES[lo][1])
    d = np.asarray(to, float) - a; n = min(np.linalg.norm(d), (l1 + l2) * 0.998); d = unit(d); hint = unit(np.asarray(hint, float) - d * np.dot(hint, d))
    c = (l1 * l1 + n * n - l2 * l2) / (2 * l1 * n); j = a + d * l1 * c + hint * l1 * math.sqrt(max(0, 1 - c * c)); e = a + d * n
    for b, u in ((up, j - a), (lo, e - j)): P.set(b, frame(u, hint) @ frame(BONES[b][2] - BONES[b][1], rest_hint).T)
    return unit(e - j)


def pose(root=(0, 0, 0), hips=(0, 0, 0), lean=0.5, yaw=0.0, roll=0.0, head=(0.12, 0), fists=None, elbows=None, backs=None, feet=None, plate=1.0, chain=(0, 0)):
    P = Pose(); P.set('pelvis', turn(*hips), root); P.set('spine', turn(lerp(hips[0], lean, 0.55), lerp(hips[1], yaw, 0.5), roll * 0.5)); P.set('chest', turn(lean, yaw, roll)); P.set('head', turn(head[0], head[1]))
    for k, t in ((1, 'L'), (-1, 'R')):
        i = 0 if k > 0 else 1; f = np.asarray(fists[i], float); h = np.asarray(elbows[i], float); d = unit(f - P.spot('chest', arm(0, k=k)))
        for _ in range(3): d = limb(P, 'uarm' + t, 'farm' + t, f - d * 5, h, V(-1, 0, 0))
        P.set('fist' + t, frame(d, backs[i]) @ frame(AD * V(1, k, 1), AN * V(1, k, 1)).T)
        P.set('plate' + t, P.rot['chest'] @ turn(0, 0, 0), P.rot['chest'] @ V(0, k * 9, 5) * (1 - plate))
        x, y, z, pitch = feet[i]; ankle = V(x, k * 7.8 + y, 3.8 + z) + (turn(pitch) @ V(-5, 0, 0) + V(5, 0, 0)) * (1 if pitch > 0 else 0)
        limb(P, 'thigh' + t, 'shin' + t, ankle, V(1, k * 0.16, 0.1), V(1, 0, 0)); P.set('foot' + t, turn(pitch, k * 0.1))
    down = lambda sway, side: unit(V(-0.12 + sway, 0.3 + side, -1))
    for b, s in (('chain1', 1.0), ('chain2', 1.7)): P.set(b, frame(down(chain[0] * s, chain[1] * s), V(1, 0, 0)) @ frame(AN, V(1, 0, 0)).T)
    return P


HANG = dict(fists=[(10, 22, 10.5), (10, -22, 10.5)], elbows=[(-0.8, 1, 0.1), (-0.8, -1, 0.1)], backs=[(1, 0.7, 0.2), (1, -0.7, 0.2)])


def mix(a, b, t):
    if isinstance(a, (list, tuple)): return [mix(p, q, t) for p, q in zip(a, b)]
    return a + (b - a) * t
def blend(a, b, t): return {k: mix(a[k], b[k], t) for k in a}


STAND = dict(root=(0, 0, -1.6), hips=(0.1, 0, 0), lean=0.52, yaw=0.0, roll=0.0, head=(0.1, 0), feet=[(-1, 0.6, 0, 0), (1, -0.6, 0, 0)], plate=0.0, chain=(0, 0), **HANG)


def idle(u):
    b = math.sin(math.tau * u); p = dict(STAND); p['lean'] += 0.02 * b; p['fists'] = [(10, 22 + 0.5 * b, 10.5 + 0.6 * b), (10, -22 - 0.5 * b, 10.5 + 0.6 * b)]; p['root'] = (0, 0, -1.6 + 0.25 * b); p['chain'] = (0.05 * b, 0); return p


def stride(u, half, lift, push):
    """A foot at u of its step: down and back with the ground, then lifted through."""
    u %= 1.0
    if u < 0.5: return (half - 4 * half * u, 0, 0, push * smooth(0.3, 0.5, u) - 0.25 * smooth(0.1, 0, u))
    v = (u - 0.5) * 2; return (-half * math.cos(math.pi * v), 0, lift * math.sin(math.pi * v), push * (1 - smooth(0, 0.55, v)) - 0.25 * smooth(0.6, 1, v))


def walk(u):
    p = dict(STAND); a = math.tau * u; s = math.cos(a)  # (s 1: the left foot ahead)
    p['feet'] = [stride(u, 8.5, 4.4, 0.6), stride(u + 0.5, 8.5, 4.4, 0.6)]
    p['root'] = (0, 1.3 * math.sin(a), -2.6 - 0.7 * math.cos(2 * a)); p['hips'] = (0.12, -0.16 * s, -0.05 * math.sin(a))
    p['yaw'] = 0.17 * s; p['roll'] = 0.07 * math.sin(a); p['lean'] = 0.55 + 0.03 * math.cos(2 * a); p['head'] = (0.1, 0.03 * s)
    f = lambda k: (10 - 6.5 * k * s, k * (22 - 1.2 * k * s), 11 + 1.6 * max(0, -k * s)); p['fists'] = [f(1), f(-1)]; p['chain'] = (-0.35 * math.sin(a - 0.6), 0.12 * math.cos(2 * a)); return p


WOUND = dict(root=(-2.4, 1, -3.2), hips=(0.05, 0.3, 0), lean=0.3, yaw=0.72, roll=0.1, head=(0.12, 0.05), fists=[(-7, 25, 35), (19, -5, 33)], elbows=[(-1, 0.7, -0.15), (0, -0.9, -0.8)],
             backs=[(-0.2, 1, 0.5), (0.7, -0.9, 0.2)], feet=[(-9, 1.5, 0, 0.35), (7, -1, 0, 0)], plate=0.0, chain=(-0.3, 0.2))
THROWN = dict(root=(6.5, -1.4, -3.8), hips=(0.2, -0.4, 0), lean=0.68, yaw=-0.72, roll=-0.06, head=(0.06, 0), fists=[(52, 2, 29), (3, -23, 25)], elbows=[(0, 1, -0.5), (-1, -0.6, 0)],
              backs=[(0, 0.35, 1), (0.6, -0.9, 0.4)], feet=[(-9, 1.5, 0, 0.75), (8.5, -1, 0, 0)], plate=0.0, chain=(-1.5, 0.1))
BRACED = dict(root=(2, 0, -4), hips=(0.25, 0, 0), lean=0.8, yaw=0.0, roll=0.0, head=(0.26, 0), fists=[(23, 8.4, 33), (23, -8.4, 33)], elbows=[(0.15, 1, -0.9), (0.15, -1, -0.9)],
              backs=[(1, 0.5, 0.2), (1, -0.5, 0.2)], feet=[(-9, 1.4, 0, 0.5), (5, -1.2, 0, 0)], plate=1.0, chain=(0, 0))


def wind(u): p = blend(STAND, WOUND, smooth(0, 1, u)); p['fists'][0] = tuple(np.asarray(p['fists'][0]) + V(-4, 5, 0) * math.sin(math.pi * smooth(0, 1, u))); return p
def jab(u): return blend(blend(WOUND, THROWN, smooth(-0.35, 0.18, u)), STAND, 0.45 * smooth(0.6, 1, u))
def brace(u): return blend(STAND, BRACED, smooth(0, 1, u))


def rush(u):
    p = dict(BRACED); a = math.tau * u; p['feet'] = [stride(u, 9.5, 6, 0.9), stride(u + 0.5, 9.5, 6, 0.9)]; p['root'] = (4, 1.2 * math.sin(a), -4.4 - 0.9 * math.cos(2 * a))
    p['lean'] = 0.98; p['hips'] = (0.4, -0.16 * math.cos(a), 0); p['yaw'] = 0.1 * math.cos(a); p['head'] = (0.3, 0); p['chain'] = (-1.3, 0.3 * math.sin(a)); return p


CLIPS = [('Idle', idle, 8, True), ('Walk', walk, 16, True), ('Wind', wind, 8, False), ('Jab', jab, 7, False), ('Brace', brace, 6, False), ('Rush', rush, 10, True)]  # name, pose(0-1), frames, loops


# --- into Blender ---
def rig():
    data = bpy.data.armatures.new('ThugBones'); ob = bpy.data.objects.new('ThugRig', data); bpy.context.scene.collection.objects.link(ob); bpy.context.view_layer.objects.active = ob
    bpy.ops.object.mode_set(mode='EDIT')
    for n, (par, h, t) in BONES.items():
        b = data.edit_bones.new(n); b.head = B(h); b.tail = B(t); b.parent = data.edit_bones[par] if par else None
    bpy.ops.object.mode_set(mode='OBJECT'); data.display_type = 'STICK'; ob.show_in_front = True
    for b in ob.pose.bones: b.rotation_mode = 'QUATERNION'
    return ob


def key(ob, P, frame_no):
    world = {}
    for n in BONES:
        b = ob.data.bones[n]; rest = b.matrix_local; r = Matrix((GB @ P.rot[n] @ GB.T).tolist()).to_4x4(); m = Matrix.Translation(B(P.at[n])) @ r @ rest.to_3x3().to_4x4(); world[n] = m
        base = world[b.parent.name] @ (b.parent.matrix_local.inverted() @ rest) if b.parent else rest
        pb = ob.pose.bones[n]; pb.matrix_basis = base.inverted() @ m; pb.keyframe_insert('rotation_quaternion', frame=frame_no); pb.keyframe_insert('location', frame=frame_no)


def animate(ob):
    """Every clip on one timeline, its first and last frames marked: Walk 21 to 37 and so on (export.py reads the markers)."""
    f = 1
    for name, fn, n, loops in CLIPS:
        for i in range(n + (1 if loops else 0)): key(ob, pose(**fn(i / n if loops else i / (n - 1))), f + i)
        last = f + n - (0 if loops else 1); sc = bpy.context.scene; sc.timeline_markers.new(name + (' loop' if loops else ''), frame=f); sc.timeline_markers.new(name + ' end', frame=last); f = last + 4
    bpy.context.scene.frame_start = 1; bpy.context.scene.frame_end = f


if __name__ == '__main__':
    out = sys.argv[-1] if sys.argv[-1].endswith('.blend') else os.path.join(os.path.dirname(os.path.abspath(__file__)), 'Thug.blend')
    bpy.ops.wm.read_factory_settings(use_empty=True); sc = bpy.context.scene; ob = rig()
    for level in range(3):
        col = bpy.data.collections.new(f'Thug LOD{level}'); sc.collection.children.link(col); pieces = build(level); count = 0
        for name, o in pieces.items():
            o.name = o.data.name = name if level == 0 else f'{name}.{level}'
            for c in list(o.users_collection): c.objects.unlink(o)
            col.objects.link(o); o.parent = ob; m = o.modifiers.new('Bones', 'ARMATURE'); m.object = ob
            o.data.calc_loop_triangles(); count += len(o.data.loop_triangles)
        print(f'LOD{level}: {count} triangles', {n: len(o.data.loop_triangles) for n, o in pieces.items()})
        if level: bpy.context.view_layer.layer_collection.children[col.name].exclude = True
    animate(ob); sc.frame_set(1); sc.render.fps = 20
    bpy.ops.outliner.orphans_purge(do_recursive=True); bpy.ops.wm.save_as_mainfile(filepath=out, compress=True); print('saved', out)
