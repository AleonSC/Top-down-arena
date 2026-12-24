"""What every figure's script shares: posing its skeleton (two-bone arms and legs that reach for where the hands and feet go), and putting
the pieces, the rig and the clips into a .blend. A skeleton: name -> (parent, head, tail), at rest, in the body frame (kit.py)."""
import os
import sys
from kit import *


def smooth(a, b, x):  # (kit's, for one number, either way round)
    x = min(1.0, max(0.0, (x - a) / (b - a))); return x * x * (3 - 2 * x)


def ball(p, r): return (*p, r)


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


def limb(P, up, lo, to, hint, rest_hint):
    """Bends the two bones up, lo so that lo's tail is at `to`, the joint pushed toward hint."""
    B_ = P.bones; P.set(up, np.eye(3)); a = P.at[up]; l1 = np.linalg.norm(B_[up][2] - B_[up][1]); l2 = np.linalg.norm(B_[lo][2] - B_[lo][1])
    d = np.asarray(to, float) - a; n = min(np.linalg.norm(d), (l1 + l2) * 0.998); d = unit(d); hint = unit(np.asarray(hint, float) - d * np.dot(hint, d))
    c = (l1 * l1 + n * n - l2 * l2) / (2 * l1 * n); j = a + d * l1 * c + hint * l1 * math.sqrt(max(0, 1 - c * c)); e = a + d * n
    for b, u in ((up, j - a), (lo, e - j)): P.set(b, frame(u, hint) @ frame(B_[b][2] - B_[b][1], rest_hint).T)
    return unit(e - j)


def mix(a, b, t):
    if isinstance(a, (list, tuple)): return [mix(p, q, t) for p, q in zip(a, b)]
    return a + (b - a) * t
def blend(a, b, t): return {k: mix(a[k], b[k], t) for k in a}


def stride(u, half, lift, push):
    """A foot at u of its step: down and back with the ground, then lifted through."""
    u %= 1.0
    if u < 0.5: return (half - 4 * half * u, 0, 0, push * smooth(0.3, 0.5, u) - 0.25 * smooth(0.1, 0, u))
    v = (u - 0.5) * 2; return (-half * math.cos(math.pi * v), 0, lift * math.sin(math.pi * v), push * (1 - smooth(0, 0.55, v)) - 0.25 * smooth(0.6, 1, v))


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


def make(name, bones, build, clips, pose):
    """The whole .blend: build(level) -> name -> object, for each level of detail. Saved beside this script, or where the last argument says."""
    out = sys.argv[-1] if sys.argv[-1].endswith('.blend') else os.path.join(os.path.dirname(os.path.abspath(__file__)), name + '.blend')
    bpy.ops.wm.read_factory_settings(use_empty=True); sc = bpy.context.scene; ob = rig(name, bones)
    for level in range(1 if 'quick' in sys.argv else 3):  # ('quick': only the close-up one, to look at while working)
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
