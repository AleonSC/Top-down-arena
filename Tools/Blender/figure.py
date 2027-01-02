"""What every figure's script shares: posing its skeleton (two-bone arms and legs that reach for where the hands and feet go), and putting
the pieces, the rig and the clips into a .blend. A skeleton: name -> (parent, head, tail), at rest, in the body frame (kit.py)."""
import os
import sys
from kit import *


def smooth(a, b, x):  # (kit's, for one number, either way round)
    x = min(1.0, max(0.0, (x - a) / (b - a))); return x * x * (3 - 2 * x)


def ball(p, r): return (*p, r)


# --- laid over a surface, or a slab ---
def strap(bm, t, pts, half, off=0.1, thick=0.6, closed=False, steps=3):
    """A flat strap laid over the surface t along pts (near it)."""
    pts = [V(*p) for p in pts]; m = len(pts); path = []
    for i in range(m if closed else m - 1): path += [lerp(pts[i], pts[(i + 1) % m], u / steps) for u in range(steps)]
    if not closed: path.append(pts[-1])
    hits = [t.find_nearest(B(p)) for p in path]; c = [G(h[0]) for h in hits]; nr = [unit(G(h[1])) for h in hits]; m = len(c); rows = []
    for i in range(m):
        a, b = (c[i - 1], c[(i + 1) % m]) if closed else (c[max(0, i - 1)], c[min(m - 1, i + 1)]); w = unit(np.cross(nr[i], b - a)) * half
        rows.append([bm.verts.new(B(c[i] + w * s + nr[i] * o)) for s, o in ((-1, off - 0.3), (-1, off + thick), (1, off + thick), (1, off - 0.3))])
    loft(bm, rows, closed=closed)


def shell(bm, place, us, vs, thick, skip=lambda i, j: False):
    """A curved slab: place(u, v, r) over the grid us x vs, `thick` deep, its open edges walled."""
    f = [[bm.verts.new(B(place(u, v, 0))) for v in vs] for u in us]; b = [[bm.verts.new(B(place(u, v, -thick))) for v in vs] for u in us]; edge = {}
    for i in range(len(us) - 1):
        for j in range(len(vs) - 1):
            if skip(i, j): continue
            q = [(i, j), (i + 1, j), (i + 1, j + 1), (i, j + 1)]
            bm.faces.new([f[x][y] for x, y in q]); bm.faces.new([b[x][y] for x, y in reversed(q)])
            for a, c in zip(q, q[1:] + q[:1]): edge[(a, c)] = 1
    for a, c in list(edge):
        if (c, a) not in edge: bm.faces.new((f[c[0]][c[1]], f[a[0]][a[1]], b[a[0]][a[1]], b[c[0]][c[1]]))
    bmesh.ops.delete(bm, geom=[v for r in f + b for v in r if not v.link_faces], context='VERTS')


# --- the poses, in the body frame ---
def turn(pitch=0.0, yaw=0.0, roll=0.0):
    """Nose down +, toward its left +, leaning to its left +: as a matrix of the body frame."""
    cp, sp, cy, sy, cr, sr = math.cos(pitch), math.sin(pitch), math.cos(yaw), math.sin(yaw), math.cos(roll), math.sin(roll)
    return np.array([[cy, -sy, 0], [sy, cy, 0], [0, 0, 1]]) @ np.array([[cp, 0, sp], [0, 1, 0], [-sp, 0, cp]]) @ np.array([[1, 0, 0], [0, cr, sr], [0, -sr, cr]])


def frame(d, hint):
    d = unit(d); h = unit(np.asarray(hint, float) - d * np.dot(hint, d)); return np.stack([d, h, np.cross(d, h)], 1)


class Pose:
    """Each bone's turn from its rest and where its head is."""
    def __init__(self, bones): self.bones = bones; self.rot = {}; self.at = {}; self.slide = {}
    def set(self, b, rot, slide=(0, 0, 0)):
        par, head, _ = self.bones[b]; self.rot[b] = rot; self.slide[b] = np.asarray(slide, float)
        self.at[b] = (head if par is None else self.at[par] + self.rot[par] @ (head - self.bones[par][1])) + self.slide[b]
    def spot(self, b, p): return self.at[b] + self.rot[b] @ (p - self.bones[b][1])


def limb(P, up, lo, to, hint, rest_hint, slide=(0, 0, 0)):
    """Bends the two bones up, lo so that lo's tail is at `to`, the joint pushed toward hint; slide: a shoulder shrugged or thrust forward."""
    B_ = P.bones; P.set(up, np.eye(3), slide); a = P.at[up]; l1 = np.linalg.norm(B_[up][2] - B_[up][1]); l2 = np.linalg.norm(B_[lo][2] - B_[lo][1])
    d = np.asarray(to, float) - a; n = min(np.linalg.norm(d), (l1 + l2) * 0.998); d = unit(d); hint = unit(np.asarray(hint, float) - d * np.dot(hint, d))
    c = (l1 * l1 + n * n - l2 * l2) / (2 * l1 * n); j = a + d * l1 * c + hint * l1 * math.sqrt(max(0, 1 - c * c)); e = a + d * n
    for b, u, q in ((up, j - a, slide), (lo, e - j, (0, 0, 0))): P.set(b, frame(u, hint) @ frame(B_[b][2] - B_[b][1], rest_hint).T, q)
    return unit(e - j)


class Arm:
    """An arm at rest: the left shoulder, the way along it, the back of the hand; the lengths of upper arm, forearm, and wrist to the middle
    of the fist; the glove's size. k in its methods: its left (1) or right (-1)."""
    def __init__(self, shoulder, along, back, up, fore, hand, size): self.sh, self.ad, self.an, self.up, self.fore, self.hand, self.size = shoulder, unit(along), unit(back), up, fore, hand, size
    def at(self, s, x=0.0, n=0.0, k=1):
        """A place on it: s along it, x ahead, n out from the back of the hand."""
        p = self.sh + self.ad * s + self.an * n + V(x, 0, 0); return V(p[0], p[1] * k, p[2])
    def along(self, p): return float(np.dot(V(p[0], abs(p[1]), p[2]) - self.sh, self.ad))
    def fist(self, k):
        """The parts of a gloved hand closed on a bar that runs ahead (x) through it."""
        w = self.up + self.fore; z = self.size; q = lambda s, x, n: self.at(w + 1 + (s - 1) * z, x * z, n * z, k); r = z / 0.86
        h = [[ball(q(s, x, n), 2.3 * r) for s in (0.8, 6.6) for x in (-3.8, 3.8) for n in (-1.5, 1.3)], [ball(self.at(w - 4.5 * r, k=k), 3.5 * r), ball(self.at(w + 1, k=k), 3.3 * r)]]
        for i in range(4):
            x = (i - 1.5) * 3.3; o = 0.55 if i in (0, 3) else 0; pts = [(6.4 - o, 2.4, 2.1), (10.3 - o, 1.7, 1.9), (10 - o, -2.6, 1.8), (6, -3.9, 1.7)]
            for a, b in zip(pts, pts[1:]): h.append([ball(q(a[0], x, a[1]), a[2] * r), ball(q(b[0], x, b[1]), b[2] * r)])
        th = [(1.8, 5.2, -0.6, 2.1), (5.6, 7, -2.2, 1.95), (9, 4.8, -5, 1.8), (9.2, 1.6, -5.6, 1.6)]
        for a, b in zip(th, th[1:]): h.append([ball(q(*a[:3]), a[3] * r), ball(q(*b[:3]), b[3] * r)])
        return h


def person(bones, arm, hold, root, hips, lean, yaw, roll, head, fists, elbows, bars, grips, feet, guard, aim, foot=7.8, ankle=4.4):
    """A person behind a shield. fists: where the bar in each hand (left, right) is; bars: which way it points out of the thumb's side; grips:
    how far each hand is on the shield's grip (hold: where those are, at rest) instead; feet: each one's step from its place, up, and its
    pitch; guard: the shield's slide and turn; aim: how far the left wrist bends to level what it holds, and where at. foot: how far apart
    its feet are, ankle: how high (as in the skeleton)."""
    P = Pose(bones); P.set('pelvis', turn(*hips), root); P.set('spine', turn(lerp(hips[0], lean, 0.55), lerp(hips[1], yaw, 0.5), roll * 0.5)); P.set('chest', turn(lean, yaw, roll)); P.set('head', turn(*head))
    P.set('shield', turn(*guard[3:]), guard[:3]); toe = bones['footL'][2][0] - 2.4
    for k, t in ((1, 'L'), (-1, 'R')):
        i = 0 if k > 0 else 1; f = lerp(fists[i], P.spot('shield', hold[i]), grips[i]); bar = unit(lerp(bars[i], P.rot['shield'] @ V(0, 0, 1), grips[i])); d = unit(f - P.spot('chest', arm.at(0, k=k)))
        for _ in range(4):
            to = unit(lerp(d, unit(V(*aim[1])), aim[0])) if k > 0 else d; h = np.cross(bar, to) * k
            d = limb(P, 'uarm' + t, 'farm' + t, f - to * arm.hand + unit(h - to * np.dot(h, to)), V(*elbows[i]), V(-1, 0, 0))
        d = unit(lerp(d, unit(V(*aim[1])), aim[0])) if k > 0 else d
        P.set('fist' + t, frame(d, np.cross(bar, d) * k) @ frame(arm.ad * V(1, k, 1), arm.an * V(1, k, 1)).T)
        x, y, z, pitch = feet[i]; at = V(x, k * foot + y, ankle + z) + (turn(pitch) @ V(-toe, 0, 0) + V(toe, 0, 0)) * (1 if pitch > 0 else 0)
        limb(P, 'thigh' + t, 'shin' + t, at, V(1, k * 0.16, 0.1), V(1, 0, 0)); P.set('foot' + t, turn(pitch, k * 0.12))
    return P


def mix(a, b, t):
    if isinstance(a, (list, tuple)): return [mix(p, q, t) for p, q in zip(a, b)]
    return a + (b - a) * t
def blend(a, b, t): return {k: mix(a[k], b[k], t) for k in a}


def stride(u, half, lift, push):
    """A foot at u of its step: down and back with the ground, then lifted through."""
    u %= 1.0
    if u < 0.5: return (half - 4 * half * u, 0, 0, push * smooth(0.3, 0.5, u) - 0.25 * smooth(0.1, 0, u))
    v = (u - 0.5) * 2; return (-half * math.cos(math.pi * v), 0, lift * math.sin(math.pi * v), push * (1 - smooth(0, 0.55, v)) - 0.25 * smooth(0.6, 1, v))


def eased(u, keys, loops=True):
    """A curve through keys (when, a number or several), round a cycle that starts over if it `loops`: smooth, and still where two neighbours are alike."""
    t = [k[0] for k in keys]; v = [np.asarray(k[1], float) for k in keys]; n = len(keys); u = u % 1.0 if loops else u; i = max([j for j in range(n) if t[j] <= u], default=n - 1); at = lambda j: t[j % n] + j // n
    if i == n - 1 and not loops: return v[-1]
    if i == n - 1 and u < t[0]: u += 1
    a, b, c, d = (v[(i + j) % n] for j in (-1, 0, 1, 2)); ta, tb, tc, td = (at(i + j) for j in (-1, 0, 1, 2)); h = tc - tb; x = (u - tb) / h; slope = lambda p, q, r, tp, tq, tr: np.where((q - p) * (r - q) > 0, (r - p) / (tr - tp), 0.0)
    return b * (1 + 2 * x) * (1 - x) ** 2 + c * x * x * (3 - 2 * x) + h * (slope(a, b, c, ta, tb, tc) * x * (1 - x) ** 2 - slope(b, c, d, tb, tc, td) * x * x * (1 - x))


# --- into Blender ---
def rig(name, bones):
    data = bpy.data.armatures.new(name + 'Bones'); ob = bpy.data.objects.new(name + 'Rig', data); bpy.context.scene.collection.objects.link(ob); bpy.context.view_layer.objects.active = ob
    bpy.ops.object.mode_set(mode='EDIT')
    for n, (par, h, t) in bones.items():
        b = data.edit_bones.new(n); b.head = B(h); b.tail = B(t); b.parent = data.edit_bones[par] if par else None
    bpy.ops.object.mode_set(mode='OBJECT'); data.display_type = 'STICK'; ob.show_in_front = True
    for b in ob.pose.bones: b.rotation_mode = 'QUATERNION'
    return ob


def key(ob, P, frame_no):
    world = {}
    for n in P.bones:
        b = ob.data.bones[n]; rest = b.matrix_local; r = Matrix((GB @ P.rot[n] @ GB.T).tolist()).to_4x4(); m = Matrix.Translation(B(P.at[n])) @ r @ rest.to_3x3().to_4x4(); world[n] = m
        base = world[b.parent.name] @ (b.parent.matrix_local.inverted() @ rest) if b.parent else rest
        pb = ob.pose.bones[n]; pb.matrix_basis = base.inverted() @ m; pb.keyframe_insert('rotation_quaternion', frame=frame_no); pb.keyframe_insert('location', frame=frame_no)


def animate(ob, clips, pose):
    """Every clip (name, its pose's numbers at 0-1, frames, whether it loops) on one timeline, its first and last frames marked: Walk 21 to 37
    and so on (export.py reads the markers)."""
    f = 1
    for name, fn, n, loops in clips:
        for i in range(n + (1 if loops else 0)): key(ob, pose(**fn(i / n if loops else i / (n - 1))), f + i)
        last = f + n - (0 if loops else 1); sc = bpy.context.scene; sc.timeline_markers.new(name + (' loop' if loops else ''), frame=f); sc.timeline_markers.new(name + ' end', frame=last); f = last + 4
    bpy.context.scene.frame_start = 1; bpy.context.scene.frame_end = f


def make(name, bones, build, clips, pose, levels=(0, 1, 2)):
    """The whole .blend: build(level) -> name -> object, for each level of detail (1.5: those pieces that have one of their own between 1 and 2;
    export.py thins the rest). Saved beside this script, or where the last argument says."""
    out = sys.argv[-1] if sys.argv[-1].endswith('.blend') else os.path.join(os.path.dirname(os.path.abspath(__file__)), name + '.blend')
    bpy.ops.wm.read_factory_settings(use_empty=True); sc = bpy.context.scene; ob = rig(name, bones)
    for level in levels[:1 if 'quick' in sys.argv else None]:  # ('quick': only the close-up one, to look at while working)
        col = bpy.data.collections.new(f'{name} LOD{level}'); sc.collection.children.link(col); pieces = build(level); count = 0
        for piece, o in pieces.items():
            o.name = o.data.name = piece if level == 0 else f'{piece}.{level}'
            for c in list(o.users_collection): c.objects.unlink(o)
            col.objects.link(o); o.parent = ob; m = o.modifiers.new('Bones', 'ARMATURE'); m.object = ob
            o.data.calc_loop_triangles(); count += len(o.data.loop_triangles)
        print(f'LOD{level}: {count} triangles', {n: len(o.data.loop_triangles) for n, o in pieces.items()})
        if level: bpy.context.view_layer.layer_collection.children[col.name].exclude = True
    animate(ob, clips, pose); sc.frame_set(1); sc.render.fps = 20
    bpy.ops.outliner.orphans_purge(do_recursive=True); bpy.ops.wm.save_as_mainfile(filepath=out, compress=True); print('saved', out)
