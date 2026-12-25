"""The Colossus's moves, animated in Blender: every attack from its wind-up to its follow-through, its slabs loose on their bolts, and the floor it breaks as rigid
bodies. `Tools/Blender/build.sh colossusmoves` writes Assets/Resources/Models/ColossusMoves.bytes, played by Game/Views/Models/ColMoves.cs on the parts of
colossus.py. BLEND=<file.blend> saves the rig, its keys and the rubble too, to look at.

An attack lands on a set frame, and the game plays each clip so that frame falls on it (ColMoves.cs has the same times):
  FootR, FootL, Slam, Leap, Haul, LastSlam at 0 (= the end: they go round; LastSlam halfway too)   Pound, Wake, Fling at 0 with its right and halfway with its left
  HeaveR, HeaveL: the boulder torn out at 0.35, let go at 1.55   RipR, RipL at 0.55 (the fissure opens)   Brace at its end (it charges)   Crash, Daze at 0.45 (the ring)
  Cave at 0.65 (the roof lets go) and 1.85 (it lands)   Shatter at 0.50   FlickR, FlickL at 0.38 (the rocks leave)

The controls (x ahead, y to its R side, z up; its feet at 0), all in the figure's own frame, so a fist on the floor stays there whatever its body does:
  hips (x, y, z off their place), hip (pitch, yaw, roll there), chest (pitch, yaw, roll at the waist), head (pitch, yaw, roll: its own, most of the back's taken off), jaw
  R, L: its fists' middles; eR, eL: which way each elbow goes; wR, wL: the wrist, bent in; oR, oL: 1 the hand open
  fR, fL: a foot (ahead, out, up, toes down, toes out, off its place)
  rock, big: the boulder's middle and how much of it there is; mR, mL: the molten rock in each hand; heart: its light; heat: its eyes'; walk: how much its own steps show"""
import math, os, sys
import numpy as np
from moves_kit import *

pi = math.pi; W = lambda *a: np.array(a, float)
HIP, WAIST, SHOULDER, SOLE, KNEE, HAUNCH = W(-0.6, 0, 18), W(-1, 0, 20), W(-1, 21.5, 38), W(0.8, 11.2, 1), W(0.8, 11.2, 12), W(-0.6, 9.6, 18.5)      # (ColMoves.cs: the same joints)
ARM = 32.7; SIZES = dict(hips=3, hip=3, chest=3, head=3, jaw=1, R=3, eR=3, wR=1, L=3, eL=3, wL=1, fR=5, fL=5, rock=3, big=1, mR=1, mL=1, heart=1, heat=1, walk=1, oR=1, oL=1)
CHANNELS = [c for c in SIZES if c not in ('oR', 'oL')]; CHIPS = 26


def turned(pitch, yaw, roll):
    """BmBone.Turn's axes as columns, a matrix a frame."""
    cp, sp, cy, sy, cr, sr = np.cos(pitch), np.sin(pitch), np.cos(yaw), np.sin(yaw), np.cos(roll), np.sin(roll)
    return np.stack([np.stack([cy * cp, sy * cp, -sp], -1), np.stack([-sy * cr + cy * sp * sr, cy * cr + sy * sp * sr, cp * sr], -1), np.stack([sy * sr + cy * sp * cr, -cy * sr + sy * sp * cr, cp * cr], -1)], -1)


class Golem(Rig):
    STEPS = ['oR', 'oL']
    def __init__(self, rest):
        super().__init__('Colossus', rest); self.obs = {}
        for c, n in SIZES.items():
            for q in range((n + 2) // 3): self.obs[c, q] = self.empty('%s%d' % (c, q), self.world)
    def where(self, chan): return [(self.obs[chan, i // 3], 'location', i % 3) for i in range(SIZES[chan])]

    def pose(self):
        """Every control on every frame, its fists no further than its arms reach."""
        v = self.v = {c: self.every(c) for c in SIZES}; n = self.last; at = lambda M, p: np.einsum('nij,j->ni', M, p)
        A = turned(*v['hip'].T); o = v['hips'] + HIP; B = np.einsum('nij,njk->nik', A, turned(*v['chest'].T)); mid = o + at(A, WAIST - HIP)
        self.on = lambda p: mid + at(B, p - WAIST); self.B = B; self.stretch = {}; v['head'] = v['head'] - np.stack([0.75 * (v['hip'][:, 0] + v['chest'][:, 0] - 0.05), 0.5 * v['chest'][:, 1], 0 * o[:, 0]], 1)
        for s, k in (('R', 1), ('L', -1)):
            sh = self.on(SHOULDER * W(1, k, 1)); d = v[s] - sh; far = np.linalg.norm(d, axis=1, keepdims=True); self.stretch[s] = far[:, 0] / ARM; v[s] = sh + d * np.minimum(1.0, ARM * 1.07 / np.maximum(1e-6, far)); v['e' + s] = v['e' + s] / np.maximum(1e-6, np.linalg.norm(v['e' + s], axis=1, keepdims=True))
        return v

    def slabs(self):
        """Its two shoulder slabs and its two back slabs, each loose on its bolts: how far each is lifted off its bed, and how far it's tipped. A weight thrown up by what its bed
        does and dropped on it again."""
        n = self.last; out = np.zeros((n, 4, 2)); h = 4; dt = 1 / FPS / h
        for i, (p, up) in enumerate(((W(-0.6, -14, 45), W(0, -0.4, 0.92)), (W(-0.6, 14, 45), W(0, 0.4, 0.92)), (W(-12, -8, 41), W(-0.85, 0, 0.53)), (W(-12, 8, 41), W(-0.85, 0, 0.53)))):
            q = self.on(p); a = np.zeros_like(q); a[1:-1] = (q[2:] - 2 * q[1:-1] + q[:-2]) * FPS ** 2; a = np.concatenate([a[:1], (a[:-2] + a[1:-1] + a[2:]) / 3, a[-1:]]); N = np.einsum('nij,j->ni', self.B, up); side = np.einsum('nij,j->ni', self.B, W(0, 1, 0) if i < 2 else W(0, 0, 1))
            push = -(a * N).sum(1) * 0.55; tip = -(a * side).sum(1) * 0.010; x = u = r = w = 0.0; k = (2 * pi * 4.2) ** 2; kr = (2 * pi * (3.1 + 0.4 * i)) ** 2
            for f in range(n):
                for _ in range(h):
                    u += (push[f] - k * (x + 0.12) - 5.0 * u) * dt; x += u * dt
                    if x < 0: x = 0.0; u = -0.42 * u; w += 0.10 * u * (1 if i % 2 else -1)
                    x = min(x, 3.2); w += (tip[f] * FPS * 0.35 - kr * r - 4.5 * w) * dt; r += w * dt
                out[f, i] = (x, max(-0.22, min(0.22, r)))
        for c in self.clips:
            if c.loops:
                a, e = c.start - 1, c.start - 1 + c.frames
                for i in range(10): q = (i + 1) / 11; out[e - 10 + i] = out[e - 10 + i] * (1 - q) + out[a - 10 + i] * q
        return out

    def warn(self, a, b):
        if self.rubble is not None and self.rubble[a, 0, 0, 0] < 900: return '  rubble'
        out = ['  %s arm %.2f at %.2f' % (s, self.stretch[s][a:b].max(), self.stretch[s][a:b].argmax() / FPS) for s in 'RL' if self.stretch[s][a:b].max() > 1.07]
        out += ['  %s low %.1f at %.2f' % (s, self.v[s][a:b, 2].min(), self.v[s][a:b, 2].argmin() / FPS) for s in 'RL' if self.v[s][a:b, 2].min() < 5.6]
        return ''.join(out)


# --- The floor it breaks: chunks of it as rigid bodies ---
BURSTS = {  # where it is struck (each: place, how much of it there is, how far round), how hard outward and upward, how big the pieces
    'bSlam': dict(at=[((27, 11, 0), 1, 5), ((27, -11, 0), 1, 5)], out=(16, 43), up=(32, 72), size=(1.1, 3.6)),
    'bFoot': dict(at=[((9, 12.4, 0), 1, 8)], out=(18, 47), up=(25, 63), size=(1.0, 3.4)),
    'bPunch': dict(at=[((30, 3, 0), 1, 4)], out=(14, 52), up=(34, 79), size=(1.0, 3.5)),
    'bLeap': dict(at=[((25, 13, 0), 1, 5), ((25, -13, 0), 1, 5), ((2, 14, 0), 0.6, 8), ((2, -14, 0), 0.6, 8)], out=(24, 62), up=(32, 76), size=(1.1, 3.4)),
    'bPound': dict(at=[((26, 14, 0), 1, 4)], out=(12, 35), up=(22, 51), size=(0.8, 2.5)),
    'bTear': dict(at=[((25, 6, 0), 1, 9)], out=(6, 25), up=(28, 74), size=(1.1, 3.7)),
    'bFall': dict(at=[((3, 12, 0), 1, 7), ((3, -12, 0), 1, 7)], out=(16, 42), up=(13, 39), size=(0.9, 2.8)),
}
BIG = 0.10  # (a unit here is 10 cm: it stands 6 m tall, and what it throws up falls as slowly as that)


def rubble(rig, clips):
    """Every burst's pieces, thrown at the first frame of its clip and left to Blender's rigid bodies: (frames, their places and two of their axes, pieces, 3), and how big each is."""
    r = np.random.RandomState(11); sc = rig.scene; n = max(c.frames for c in clips); lead = 4; obs = []; sizes = np.zeros((len(clips), CHIPS)); sc.frame_set(1)
    bpy.ops.rigidbody.world_add(); w = sc.rigidbody_world; w.substeps_per_frame = 12; w.solver_iterations = 20; w.point_cache.frame_start = 1; w.point_cache.frame_end = n + lead + 2; w.collection = bpy.data.collections.new('rubble')
    def body(o, kind, **kw):
        w.collection.objects.link(o); o.rigid_body.type = kind
        for k, x in kw.items(): setattr(o.rigid_body, k, x)
    bpy.ops.mesh.primitive_cube_add(size=1, location=(0, 0, -5)); fl = bpy.context.object; fl.name = 'ground'; fl.scale = (4000, 400, 10); body(fl, 'PASSIVE', collision_shape='BOX', friction=0.9, restitution=0.25, collision_collections=[True] * 20)
    for ci, c in enumerate(clips):
        b = BURSTS[c.name]; x0 = 60.0 * (ci + 1); share = np.array([a[1] for a in b['at']], float); share /= share.sum(); cut = np.cumsum(share); ways = []
        for j in range(CHIPS):
            at, _, wide = b['at'][int(np.searchsorted(cut, (j + 0.5) / CHIPS))]; big = b['size'][0] + (b['size'][1] - b['size'][0]) * r.rand() ** 2.2; a = r.rand() * 2 * pi if j < 19 else ways[j - 19] + pi; big = big if j < 19 else min(big, 1.1); ways.append(a); far = wide * (0.5 + 0.6 * r.rand()); sizes[ci, j] = big
            out = (b['out'][0] + (b['out'][1] - b['out'][0]) * r.rand()) * (1.15 - 0.2 * big / 3); hi = r.rand() ** 1.4; up = b['up'][0] + (b['up'][1] - b['up'][0]) * hi; out *= 1.05 - 0.5 * hi; d = W(math.cos(a), math.sin(a), 0)
            ext = [(1.0, 0.86, 0.62), (0.8, 1.0, 0.5), (0.9, 0.7, 0.82)][j % 3]; pts = r.randn(14, 3); pts /= np.linalg.norm(pts, axis=1, keepdims=True); pts = pts * W(*ext) * big * BIG
            import bmesh
            bm = bmesh.new(); [bm.verts.new(p) for p in pts]; bmesh.ops.convex_hull(bm, input=bm.verts); me = bpy.data.meshes.new('chip'); bm.to_mesh(me); bm.free()
            o = bpy.data.objects.new('%s.%d' % (c.name, j), me); sc.collection.objects.link(o); o.rotation_mode = 'XYZ'; p = (W(*at) + d * far + W(0, 0, big * 0.7)) * BIG + W(x0, 0, 0); vel = (d * out + W(0, 0, up)) * BIG / FPS; spin = (r.rand(3) - 0.5) * 24 / FPS; e0 = r.rand(3) * 6
            body(o, 'ACTIVE', collision_shape='CONVEX_HULL', friction=0.8, restitution=0.3, mass=max(0.05, big ** 3 * 2.4), linear_damping=0.02, angular_damping=0.25, collision_collections=[i == 1 + j % 19 for i in range(20)],  # (they start on top of one another: each only meets the floor)
                  use_margin=True, collision_margin=0.002)
            for f in range(1, lead + 1):  # (carried up to speed, then let go)
                k = f - lead; o.location = p + vel * k; o.rotation_euler = e0 + spin * k; o.keyframe_insert('location', frame=f); o.keyframe_insert('rotation_euler', frame=f)
            o.rigid_body.kinematic = True; o.keyframe_insert('rigid_body.kinematic', frame=1); o.keyframe_insert('rigid_body.kinematic', frame=lead); o.rigid_body.kinematic = False; o.keyframe_insert('rigid_body.kinematic', frame=lead + 1); obs.append((ci, j, x0, o))
    out = np.zeros((len(clips), n, 3, CHIPS, 3)); dg = bpy.context.evaluated_depsgraph_get()
    for f in range(1, n + lead):
        sc.frame_set(f)
        if f < lead: continue
        for ci, j, x0, o in obs:
            m = np.array(o.evaluated_get(dg).matrix_world); out[ci, f - lead, 0, j] = (m[:3, 3] - W(x0, 0, 0)) / BIG; out[ci, f - lead, 1, j] = m[:3, 0]; out[ci, f - lead, 2, j] = m[:3, 2]
    return out, sizes


# --- Poses ---
def flip(p): return (p[0], -p[1], p[2])
def two(R=None, e=None, w=None, o=None, f=None, m=None):
    """Both sides alike: its fists, elbows, wrists, hands and feet."""
    d = {}
    for k, x in (('', R), ('e', e)):
        if x is not None: d[k + 'R'] = x; d[k + 'L'] = flip(x)
    for k, x in (('w', w), ('o', o), ('f', f), ('m', m)):
        if x is not None: d[k + 'R'] = d[k + 'L'] = x
    return d
def on(s, **kw):
    """A pose given for its R side, on side `s`: everything the other way round for its left."""
    if s > 0: return kw
    d = {}
    for k, x in kw.items():
        if k in ('hip', 'chest', 'head'): x = (x[0], -x[1], -x[2])
        elif k in ('hips', 'R', 'L', 'eR', 'eL', 'rock'): x = flip(x)
        d[k[:-1] + 'RL'['RL'.index(k[-1]) - 1] if k[-1] in 'RL' else k] = x
    return d
def swing(c, s, t0, t1, p, **kw):
    """A fist along an arc: from its first place toward its second to its third, the later the faster by the power `p` (under 1: slowing)."""
    n = max(1, int(round((t1 - t0) * FPS)))
    for i in range(n + 1):
        u = (i / n) ** p; c(t0 + i / FPS, 'line', **on(s, **{k: tuple((1 - u) ** 2 * a + 2 * u * (1 - u) * b + u * u * z for a, b, z in zip(*x)) for k, x in kw.items()}))


BACK = (-1, 0.35, -0.2); WIDE = (-0.5, 1, 0.15); KNEEL = (-9.5, 1.2, 4.6, 1.5, 0.1); STAND = (0, 0, 0, 0, 0.06)
REST = dict(hips=(0, 0, 0), hip=(0, 0, 0), chest=(0.05, 0, 0), head=(-0.40, 0, 0), jaw=0, **two(R=(8.2, 27, 9.4), e=BACK, w=0, o=0, f=STAND, m=0), rock=(24, 0, -14), big=0, heart=1, heat=0, walk=1)
DOWN = dict(hips=(3, 0, -7), hip=(0.20, 0, 0), chest=(0.60, 0, 0), head=(-0.62, 0, 0), jaw=0.3)
LOW = dict(hips=(-2, 0, -8.6), **two(f=KNEEL))


def clips(m):
    # --- Between attacks: it breathes, shifts its weight and works a hand; its walk is the game's ---
    c = m.clip('Stand', 3.4, True)
    c(0.0, None, hips=(0, 0, 0), chest=(0.05, 0, 0), head=(-0.40, 0, 0), jaw=0, heart=1, **two(R=(8.2, 27, 9.4)))
    c(0.85, None, hips=(0, 0.8, -0.7), chest=(0.10, 0.03, 0.02), head=(-0.36, 0.16, 0), jaw=0.06, heart=1.10, R=(9.0, 27.4, 8.6), L=(8.4, -26.8, 9.4))
    c(1.7, None, hips=(0, 0, 0.2), chest=(0.03, 0, 0), head=(-0.42, 0.05, 0), jaw=0, heart=1, R=(8.0, 27.4, 10.4), L=(8.4, -27.4, 10.0))
    c(2.55, None, hips=(0, -0.8, -0.7), chest=(0.10, -0.03, -0.02), head=(-0.36, -0.16, 0), jaw=0.06, heart=1.10, R=(8.4, 26.8, 9.4), L=(9.0, -27.4, 8.6))

    # --- Stomps: one great foot, the other, then both fists; the ring runs out as each lands ---
    for name, s in (('FootR', 1), ('FootL', -1)):
        c = m.clip(name, 2.0, True); k = lambda t, ease=None, **kw: c(t, ease, **on(s, **kw))
        k(0.0, 'kick', hips=(4, 3, -6.5), hip=(0.08, 0.10, 0.06), chest=(0.42, 0.16, 0.10), head=(-0.50, 0, 0), jaw=0.45, fR=(9, 1.5, 0, 0, 0.12), fL=(-6, 1, 0, 0, 0.2), R=(13, 34, 14), L=(4, -35, 22), eR=WIDE, eL=flip(WIDE), heart=1.35, walk=0.2)
        k(0.10, None, hips=(4.5, 3.5, -8.2), chest=(0.50, 0.18, 0.10), R=(14, 34, 10.5), L=(6, -35, 17))
        k(0.26, None, hips=(4, 3, -6.6), chest=(0.42, 0.14, 0.08), R=(13, 33.5, 13), L=(6, -34, 19), jaw=0.3)
        k(0.55, None, hips=(3, 2, -5), chest=(0.30, 0.08, 0.05), head=(-0.45, 0, 0), jaw=0.1, fR=(8, 1, 0, 0, 0.1), fL=(-5, 1, 0, 0, 0.2), R=(11, 31, 12), L=(7, -31, 13), heart=1.05)
        k(0.74, None, fR=(5, 0.5, 4, 0.05, 0.08))
        k(1.0, None, hips=(0, 0, 0), hip=(0, 0, 0), chest=(0.05, 0, 0), head=(-0.40, 0, 0), jaw=0, fR=STAND, fL=STAND, R=(8.2, 27, 9.4), L=(8.2, -27, 9.4), eR=BACK, eL=flip(BACK), heart=1)
        k(1.22, None, hips=(0, -5, -2.5), hip=(0, 0, -0.06), chest=(0.16, -0.08, -0.12), R=(4, 30, 12), L=(9, -29, 9), fR=(-3, 0, 2, 0.30, 0.06))
        k(1.62, None, hips=(-2.5, -8, 2.0), hip=(-0.18, 0.05, -0.17), chest=(-0.16, 0.10, -0.12), head=(-0.30, 0.1, 0), jaw=0.25, fR=(13, 0.5, 19, -0.42, 0.1), fL=(-1, 0.5, 0, 0, 0.16), R=(2, 36, 36), L=(10, -36, 27), eR=WIDE, eL=flip(WIDE), heart=1.2)
        k(1.80, 'hit', hips=(-3, -8.4, 3.0), hip=(-0.21, 0.06, -0.19), chest=(-0.21, 0.12, -0.13), head=(-0.24, 0.1, 0), jaw=0.35, fR=(13.5, 0.5, 21.5, -0.46, 0.1), fL=(-1, 0.5, 0, 0, 0.16), R=(0, 36, 40), L=(8, -36.5, 32), heart=1.3)

    c = m.clip('Slam', 2.0, True)
    c(0.0, 'kick', **DOWN, **two(R=(27, 11, 6.6), e=(-0.6, 1, 0.3), f=(-2, 1.4, 0, 0, 0.16)), heart=1.5, walk=0.2)
    c(0.09, None, hips=(3.5, 0, -8.8), chest=(0.68, 0, 0), head=(-0.48, 0, 0), jaw=0.5)
    c(0.24, None, hips=(3, 0, -7.0), chest=(0.61, 0, 0), head=(-0.62, 0, 0), jaw=0.3, **two(R=(27, 11, 7.0)))
    c(0.55, None, hips=(2.5, 0, -6.6), chest=(0.55, 0, 0), jaw=0.12, heart=1.1, **two(R=(26, 11.5, 6.8), e=(-0.7, 0.8, 0.1), f=(-2, 1.4, 0, 0, 0.16)))
    c(1.0, None, hips=(0, 0, -0.6), hip=(0, 0, 0), chest=(0.10, 0, 0), head=(-0.40, 0, 0), jaw=0, heart=1, **two(R=(10, 27, 10.5), e=BACK, f=(-1, 0.8, 0, 0, 0.1)))
    c(1.20, None, hips=(0.5, 0, -4.0), hip=(0.06, 0, 0), chest=(0.26, 0, 0), head=(-0.42, 0, 0), **two(R=(2, 29, 15), e=WIDE, f=(-1, 0.8, 0, 0, 0.1)))
    swing(c, 1, 1.20, 1.62, 0.8, R=((2, 29, 15), (24, 44, 52), (-1, 13, 66)), L=((2, -29, 15), (24, -44, 52), (-1, -13, 66)))
    c(1.62, None, hips=(-2.5, 0, 1.4), hip=(-0.10, 0, 0), chest=(-0.26, 0, 0), head=(-0.62, 0, 0), jaw=0.4, heart=1.3, **two(e=(-0.6, 1, 0.1), f=(-2, 1.4, 0, 0, 0.16)))
    c(1.80, 'hit', hips=(-3.5, 0, 2.2), hip=(-0.13, 0, 0), chest=(-0.34, 0, 0), head=(-0.62, 0, 0), jaw=0.55, heart=1.5, **two(R=(-7, 12, 65), e=(-0.6, 1, 0.1), f=(-2, 1.4, 0, 0, 0.16)))
    swing(c, 1, 1.80, 2.0 - 1 / FPS, 2.4, R=((-7, 12, 65), (44, 14, 74), (27.5, 11, 9)), L=((-7, -12, 65), (44, -14, 74), (27.5, -11, 9)))

    # --- Lava stomps: smaller now, it leaps, and lands on its feet and fists together ---
    c = m.clip('Leap', 1.5, True); air = (-2, 1.6, 0, 0, 0.2)
    c(0.0, 'kick', hips=(2, 0, -8.5), hip=(0.22, 0, 0), chest=(0.62, 0, 0), head=(-0.66, 0, 0), jaw=0.5, **two(R=(25, 13, 6.6), e=(-0.5, 1, 0.3), f=air), heart=1.7, heat=1, walk=0.2)
    c(0.08, None, hips=(2, 0, -10), chest=(0.72, 0, 0), head=(-0.5, 0, 0))
    c(0.24, None, hips=(2, 0, -7.6), chest=(0.60, 0, 0), head=(-0.62, 0, 0), jaw=0.2, heart=1.3, **two(R=(25, 13, 6.8), f=air))
    c(0.50, None, hips=(0, 0, -2.5), hip=(0.05, 0, 0), chest=(0.22, 0, 0), head=(-0.45, 0, 0), jaw=0, heart=1.1, heat=0.2, **two(R=(13, 25, 11), e=BACK, f=air))
    c(0.80, None, hips=(-1, 0, -3.2), hip=(0.08, 0, 0), chest=(0.28, 0, 0), **two(R=(8, 28, 10), f=air))
    c(1.0, 'kick', hips=(0, 0, -9.2), hip=(0.25, 0, 0), chest=(0.52, 0, 0), head=(-0.72, 0, 0), jaw=0.1, heart=1.3, heat=0.6, **two(R=(-9, 28, 17), e=(-1, 0.4, 0.4), f=air))
    swing(c, 1, 1.0, 1.26, 0.8, R=((-9, 28, 17), (30, 42, 50), (0, 11, 88)), L=((-9, -28, 17), (30, -42, 50), (0, -11, 88)))
    c(1.08, 'out', **two(f=air))
    c(1.26, 'hit', hips=(-1, 0, 23), hip=(-0.05, 0, 0), chest=(-0.30, 0, 0), head=(-0.55, 0, 0), jaw=0.6, heart=1.6, heat=1, **two(R=(0, 11, 88), e=(-0.6, 1, 0), f=(-6, 2.5, 20, 0.45, 0.2)))
    c(1.36, 'hit', **two(R=(-4, 11, 88)))
    swing(c, 1, 1.36, 1.5 - 1 / FPS, 1.7, R=((-4, 11, 88), (40, 14, 76), (25.5, 13, 11)), L=((-4, -11, 88), (40, -14, 76), (25.5, -13, 11)))

    # --- Boulders: both hands under the floor, a piece of it torn out, up over its head and hurled with all its weight ---
    for name, s in (('HeaveR', 1), ('HeaveL', -1)):
        c = m.clip(name, 2.25); k = lambda t, ease=None, **kw: c(t, ease, **on(s, **kw)); h = 9.6
        def held(t, ease, at, spread=h, dz=-2.0, **kw): k(t, ease, rock=at, R=(at[0] - 0.5, at[1] + spread, at[2] + dz), L=(at[0] - 0.5, at[1] - spread, at[2] + dz), **kw)
        k(0.0, None, walk=0.4)
        k(0.16, None, hips=(1, 0, -5), hip=(0.10, 0.1, 0), chest=(0.42, 0.10, 0), oR=1, oL=1, R=(24, 24, 18), L=(24, -16, 18), eR=WIDE, eL=flip(WIDE), rock=(25, 5, -7), big=0)
        held(0.31, 'line', (25, 5, 5), spread=11.5, dz=1.5, hips=(3, 1, -9.5), hip=(0.24, 0.10, 0), chest=(0.74, 0.14, 0), head=(-0.62, 0.1, 0), fR=(-4, 2, 0, 0, 0.2), fL=(2, 2, 0, 0, 0.2))
        held(0.35, None, (25, 5, 2), dz=4.4, big=1, jaw=0.2, wR=0.2, wL=0.2, heart=1.2)
        held(0.48, 'fall', (24.5, 5, 4.5), dz=2.2, hips=(2, 1, -10), chest=(0.76, 0.12, 0), jaw=0.45, head=(-0.3, 0, 0))
        held(0.74, None, (24.5, 2, 27), dz=-1.5, hips=(-3, 0, -5.5), hip=(0.02, 0, 0), chest=(0.10, 0.03, 0), head=(-0.55, 0, 0), jaw=0.2, eR=(-0.7, 1, -0.6), eL=(-0.7, -1, -0.6), wR=0, wL=0)
        held(0.86, None, (24, 1, 36), dz=-3.5, spread=9.0, hips=(-2, 0, -6), chest=(0.06, 0, 0))
        held(1.07, None, (3, 1, 75), dz=-7.2, spread=8.2, hips=(0, 0, 1.2), hip=(-0.05, 0, 0), chest=(-0.08, 0, 0), head=(-0.70, 0, 0), jaw=0.3, eR=WIDE, eL=flip(WIDE), wR=-0.3, wL=-0.3, heart=1.3)
        held(1.33, 'fall', (-13, 2.5, 69), dz=-6.2, spread=8.2, hips=(-5, 0.5, -1.5), hip=(-0.12, 0.10, 0), chest=(-0.34, 0.16, 0), head=(-0.52, -0.16, 0), jaw=0.55, fR=(-9, 2, 0, 0, 0.3), fL=(5, 1.5, 0, 0, 0.1), heart=1.5)
        held(1.46, 'line', (2, 1.5, 76), dz=-7.0, spread=8.2, hips=(0, 0, 0), hip=(0, 0, 0), chest=(-0.06, 0.05, 0), head=(-0.55, -0.05, 0))
        held(1.55, 'kick', (24, 0, 66), dz=-6.5, spread=8.2, hips=(5, 0, -2.5), hip=(0.12, -0.10, 0), chest=(0.36, -0.12, 0), head=(-0.62, 0, 0), jaw=0.7, fR=(-8, 2, 1.5, 0.35, 0.3), fL=(6, 1.5, 0, 0, 0.1), wR=0.3, wL=0.3)
        k(1.567, None, big=0)
        k(1.70, None, R=(37, 8, 27), L=(34, -10, 30), hips=(7, 0, -6), hip=(0.22, -0.14, 0), chest=(0.60, -0.16, 0), head=(-0.70, 0, 0), wR=0.6, wL=0.6, jaw=0.4)
        k(1.86, None, R=(28, 15, 9), L=(27, -15, 11), hips=(6, 0, -7), chest=(0.56, -0.10, 0), oR=1, oL=1, wR=0.2, wL=0.2, heart=1.1, fR=(-4, 1.5, 1, 0.2, 0.2))
        k(2.0, None, oR=0, oL=0)
        k(2.25, None, **{a: b for a, b in REST.items() if a not in ('rock', 'big')})

    # --- Fissures: a fist drawn right back and driven through the floor, then wrenched round in it ---
    for name, s in (('RipR', 1), ('RipL', -1)):
        c = m.clip(name, 1.9); k = lambda t, ease=None, **kw: c(t, ease, **on(s, **kw))
        k(0.0, None, walk=0.3)
        k(0.16, None, hips=(0, 0.5, -3), chest=(0.18, 0.18, 0), R=(2, 31, 14), L=(16, -20, 20), eR=(-1, 0.6, 0.3))
        k(0.38, 'hit', hips=(-4.5, 2.5, 0), hip=(-0.10, 0.20, 0.04), chest=(-0.22, 0.50, 0.08), head=(-0.50, -0.34, 0), jaw=0.45, R=(-17, 25, 55), L=(26, -14, 34), eR=(-0.4, 1, 0.5), eL=(-0.3, -1, -0.3), wR=-0.2, fR=(-7, 2, 0, 0, 0.4), fL=(7, 1, 0, 0, 0), heart=1.5)
        swing(c, s, 0.38, 0.55, 2.2, R=((-17, 25, 55), (36, 28, 74), (30, 3, 5.8)))
        k(0.55, 'kick', hips=(6, 0, -9), hip=(0.24, -0.14, 0), chest=(0.74, -0.36, -0.08), head=(-0.75, 0.14, 0), jaw=0.6, L=(-9, -33, 25), eR=(-0.6, 1, 0.5), eL=(-1, -0.4, 0.3), wR=0, fR=(-9, 2, 1.5, 0.35, 0.4), fL=(9, 1, 0, 0, 0), heart=1.7)
        k(0.64, None, hips=(6.5, 0, -10.2), chest=(0.80, -0.40, -0.08), R=(30, 3, 3.4))
        k(0.90, None, hips=(6, 0.5, -9.4), chest=(0.72, -0.20, 0.02), R=(29, 9, 3.6), L=(-6, -33, 22), jaw=0.45); c.shake(0.62, 1.12, 'R', (0.7, 0.7, 0.3), 0.07); c.shake(0.62, 1.12, 'chest', (0.02, 0.03, 0.02), 0.08)
        k(1.12, 'kick', hips=(5, 1.5, -8.4), chest=(0.62, 0.02, 0.05), R=(27, 14, 4.4), jaw=0.5, heart=1.4)
        k(1.26, None, hips=(1, 1.5, -4), hip=(0.05, 0.05, 0), chest=(0.20, 0.24, 0.05), R=(16, 33, 24), L=(2, -31, 15), head=(-0.50, 0, 0), jaw=0.2)
        k(1.9, None, **{a: b for a, b in REST.items() if a not in ('rock', 'big')})

    # The scars wake: it hammers the floor, fist after fist, and each blow sets one off
    for name, long, high, low in (('Wake', 0.9, 30, 1), ('Pound', 1.4, 58, 0)):
        c = m.clip(name, long, True); half = long / 2
        for s, t in ((1, 0.0), (-1, half)):
            at = lambda u: (t + u) % long; k = lambda u, ease=None, **kw: c(at(u), ease, **on(s, **kw))
            k(0.0, None, hips=(2.5, 2, -6.8 - low), hip=(0.14, -0.05, 0.03), chest=(0.52, -0.22, 0.08), head=(-0.62, 0.05, 0), jaw=0.35, heart=1.5, eR=(-0.5, 1, 0.3), eL=(-0.5, -1, 0.2), walk=0.45, R=(26, 14, 6.6), L=(8, -21, high * 0.62 + 10))
            k(0.12 * long, None, hips=(2, 1.6, -5.6 - low), chest=(0.44, -0.16, 0.06), jaw=0.2, heart=1.15, R=(26, 14, 6.8))
            k(0.30 * long, None, hips=(1, -0.5, -4.4 - low), chest=(0.30, 0.10, -0.02), R=(20, 21, 18))
            if name == 'Pound':  # (over its shoulder, then round over the top)
                k(0.34 * long, 'hit', L=(-13, -19, high), eL=(0.3, -1, 0.5)); swing(c, -s, at(0.34 * long), at(0.34 * long) + 0.16 * long - 1 / FPS, 2.0, R=((-13, 19, high), (28, 20, high + 20), (26, 14, 9)))
            else: k(0.36 * long, 'hit', L=(9, -19, high + 8))
        c(0.0, None, **two(f=(-2, 2, 0, 0, 0.2)))

    # --- The charge: down on its knuckles, raking the floor, then at you like a bull ---
    c = m.clip('Brace', 1.0); g = (0, 1, 0, 0, 0.1)
    c(0.0, None, walk=0)
    c(0.20, None, hips=(-2, 0, -6), hip=(0.20, 0, 0), chest=(0.52, 0, 0), head=(-0.80, 0, 0), jaw=0.3, heart=1.2, heat=0.6, **two(R=(22, 19, 6.8), e=(-0.7, 1, 0.1), f=(-5, 1.5, 0, 0, 0.1)))
    c(0.34, 'fall', R=(27, 19, 11), chest=(0.50, -0.10, -0.03)); c(0.52, None, R=(4, 21, 7.0), chest=(0.56, 0.16, 0.03), hips=(-3, 1, -6.5)); c(0.62, None, R=(17, 20, 10))
    c(0.40, None, L=(22, -19, 6.8)); c(0.54, 'fall', L=(27, -19, 11)); c(0.72, None, L=(4, -21, 7.0), chest=(0.56, -0.16, -0.03), hips=(-4, -1, -6.5)); c(0.70, None, R=(20, 19, 6.8))
    c(0.86, None, hips=(-10, 0, -7.5), hip=(0.26, 0, 0), chest=(0.60, 0, 0), head=(-0.34, 0, 0), jaw=0.55, heart=1.6, heat=1, **two(R=(16, 20, 6.8), e=(-0.7, 1, 0.1), f=(-9, 1.5, 0, 0.12, 0.1)))
    c(1.0, None, hips=(-12, 0, -8), hip=(0.26, 0, 0), chest=(0.62, 0, 0), head=(-0.30, 0, 0), jaw=0.6, **two(R=(15, 20, 6.8), f=(-10, 1.5, 0, 0.16, 0.1))); c.shake(0.74, 1.0, 'hips', (0.5, 0.5, 0.3), 0.06); c.shake(0.74, 1.0, 'head', (0.03, 0.05, 0.05), 0.07)

    c = m.clip('Gallop', 0.5, True)
    for s, d in ((1, 0.0), (-1, 0.035)):  # (its fists down ahead and swept back under it, then its feet)
        k = lambda t, ease=None, **kw: c((t + d) % 0.5, ease, **on(s, **kw))
        k(0.0, 'line', R=(33, 18, 7)); k(0.14, None, R=(12, 19, 7)); k(0.24, None, R=(1, 24, 19)); k(0.38, 'fall', R=(26, 22, 24)); k(0.0, None, eR=(-0.7, 1, 0.1), walk=0, wR=0); k(0.24, None, wR=-0.4)
        k(0.25, 'line', fR=(13, 0.5, 0, -0.1, 0.05)); k(0.38, None, fR=(-7, 0.5, 0, 0.25, 0.05)); k(0.46, None, fR=(-11, 1, 6, 0.7, 0.05)); k(0.10, None, fR=(4, 1, 8, 0.2, 0.05))
    c(0.0, None, hips=(-2, 0, 1), hip=(0.30, 0, 0), chest=(0.50, 0, 0), head=(-0.62, 0, 0), jaw=0.5, heart=1.4, heat=1); c(0.13, None, hips=(0, 0, 2.5), hip=(0.42, 0, 0), chest=(0.44, 0, 0), head=(-0.50, 0, 0))
    c(0.28, None, hips=(3, 0, -5), hip=(0.16, 0, 0), chest=(0.62, 0, 0), head=(-0.62, 0, 0)); c(0.40, None, hips=(1, 0, -3), hip=(0.14, 0, 0), chest=(0.34, 0, 0), head=(-0.72, 0, 0))

    c = m.clip('Crash', 1.25); dig = (13, 2, 0, -0.30, 0.2)
    c(0.0, None, hips=(-1, 0, -4), hip=(0.10, 0, 0), chest=(0.30, 0, 0), head=(-0.70, 0, 0), jaw=0.5, heart=1.4, heat=1, walk=0, **two(R=(18, 22, 16), e=(-0.6, 1, 0.1), f=(6, 2, 1, -0.2, 0.2)))
    c(0.12, None, hips=(-6, 0, -7), hip=(-0.16, 0, 0), chest=(0.06, 0, 0), **two(f=dig))
    swing(c, 1, 0.02, 0.27, 0.8, R=((18, 22, 16), (20, 44, 48), (-6, 13, 63)), L=((18, -22, 16), (20, -44, 48), (-6, -13, 63)))
    c(0.28, 'hit', hips=(-5, 0, -3), hip=(-0.16, 0, 0), chest=(-0.26, 0, 0), head=(-0.62, 0, 0), jaw=0.6, **two(R=(-7, 12, 63), f=dig))
    swing(c, 1, 0.28, 0.45, 2.2, R=((-7, 12, 63), (46, 14, 72), (28, 11, 6.6)), L=((-7, -12, 63), (46, -14, 72), (28, -11, 6.6)))
    c(0.45, 'kick', **{**DOWN, 'hips': (4, 0, -8)}, heart=1.6, heat=0.6, **two(f=(9, 2, 0, 0, 0.2)))
    c(0.54, None, hips=(4.5, 0, -9.6), chest=(0.68, 0, 0)); c(0.72, None, hips=(4, 0, -7.8), chest=(0.60, 0, 0), jaw=0.2, **two(R=(27.5, 11.5, 6.8), f=(8, 2, 0, 0, 0.2)))
    c(1.25, None, **{a: b for a, b in REST.items() if a not in ('rock', 'big')})

    c = m.clip('Daze', 1.5)
    c(0.0, 'kick', hips=(4, 0, -3), hip=(0.10, 0, 0), chest=(0.55, 0, 0), head=(0.10, 0, 0), jaw=0.2, walk=0, heat=-1, **two(R=(26, 17, 24), e=(-0.6, 1, 0.1), f=(2, 1, 0, 0, 0.1)))
    c(0.13, None, hips=(-5, 1, 1), hip=(-0.16, 0.05, 0.05), chest=(-0.30, 0.14, 0.10), head=(-0.95, 0.2, 0.2), jaw=0.6, R=(12, 36, 44), L=(16, -35, 38), eR=WIDE, eL=flip(WIDE), fR=(-9, 2, 3, -0.3, 0.2), fL=(-1, 2, 0, -0.15, 0.2), oR=1, oL=1)
    c(0.30, 'hit', hips=(-9, 3, -2), hip=(-0.06, 0.05, 0.12), chest=(-0.10, 0.10, 0.18), head=(-0.50, 0.1, 0.3), R=(13, 34, 30), L=(4, -36, 40), fR=(-10, 2, 0, 0, 0.2), fL=(-8, 2, 4, -0.2, 0.2))
    c(0.45, 'kick', hips=(-4, 2, -8.4), hip=(0.14, 0.05, 0.05), chest=(0.52, 0.12, 0.14), head=(0.06, 0.1, 0.25), jaw=0.4, R=(23, 17, 6.2), L=(16, -26, 22), fR=(-13, 1.5, 4.6, 1.45, 0.1), fL=(2, 1, 0, 0, 0.1), heart=0.7)
    c(0.54, None, hips=(-4, 2, -9.2), chest=(0.60, 0.12, 0.16), head=(0.16, 0.1, 0.25)); c(0.80, None, hips=(-4, 1, -8), chest=(0.46, 0, 0.02), head=(0.0, -0.2, -0.2), jaw=0.2, L=(23, -9, 33), eL=(0.2, -1, -0.5), heart=0.6)
    c(1.02, None, chest=(0.50, 0.06, 0.08), head=(0.08, 0.2, 0.2), L=(23, -8, 32)); c(1.18, None, chest=(0.44, 0, 0), head=(-0.10, -0.3, -0.1), L=(20, -16, 22), oL=0, oR=0, R=(22, 18, 7)); c(1.27, None, head=(-0.20, 0.3, 0.1)); c(1.36, None, head=(-0.30, -0.15, 0), heart=1.2, heat=0)
    c(1.5, None, **{a: b for a, b in REST.items() if a not in ('rock', 'big')}); c(1.499, None, hips=(0, 0, -1.5), walk=0)

    # --- Rockslide: it takes hold of the arena's edge and hauls it down, row after row ---
    c = m.clip('Haul', 1.4, True)
    c(0.0, 'kick', hips=(-5, 0, -7.5), hip=(0.06, 0, 0), chest=(0.42, 0, 0), head=(-0.60, 0, 0), jaw=0.45, heart=1.4, walk=0.4, **two(R=(19, 17, 14), e=(-1, 0.8, 0.1), w=0.3, o=0, f=(-3, 2, 0, 0, 0.2)))
    c(0.10, None, hips=(-6, 0, -9), chest=(0.52, 0, 0), jaw=0.5, **two(R=(15, 20, 10)))
    c(0.36, None, hips=(-4, 0, -6), chest=(0.36, 0, 0), head=(-0.55, 0, 0), jaw=0.15, heart=1.1, **two(R=(14, 23, 12), w=0.1))
    c(0.55, None, hips=(-2, 0, -3), hip=(0, 0, 0), chest=(0.14, 0, 0), head=(-0.50, 0, 0), **two(R=(16, 26, 22), w=0, e=WIDE, f=(-2, 1.5, 0, 0, 0.16)))
    c(0.60, None, oR=1, oL=1)
    swing(c, 1, 0.55, 0.92, 0.8, R=((16, 26, 22), (30, 36, 50), (22, 15, 64)), L=((16, -26, 22), (30, -36, 50), (22, -15, 64)))
    c(0.92, None, hips=(3, 0, 2.2), hip=(-0.02, 0, 0), chest=(0.0, 0, 0), head=(-0.72, 0, 0), jaw=0.2, heart=1.2, **two(w=-0.3, f=(0, 1.5, 0, 0.10, 0.16)))
    c(1.02, None, oR=0, oL=0, **two(w=0.2, R=(23, 15, 64)))
    c(1.15, 'fall', hips=(2, 0, 0.5), hip=(-0.04, 0, 0), chest=(-0.05, 0, 0), jaw=0.45, **two(R=(23, 15, 63), f=(-3, 2, 0, 0, 0.2))); c.shake(1.0, 1.2, 'R', 0.4, 0.05); c.shake(1.0, 1.2, 'L', 0.4, 0.05)
    swing(c, 1, 1.15, 1.4 - 1 / FPS, 2.0, R=((23, 15, 63), (46, 18, 44), (20, 17, 16)), L=((23, -15, 63), (46, -18, 44), (20, -17, 16)))

    # --- Meteors: it digs molten rock out of its own chest and flings it at the sky, hand after hand ---
    c = m.clip('Fling', 1.0, True); c(0.0, None, **two(f=(-2, 2, 0, 0, 0.2)))
    for s, t in ((1, 0.0), (-1, 0.5)):
        k = lambda u, ease=None, **kw: c((t + u) % 1.0, ease, **on(s, **kw))
        k(0.0, 'line', hips=(2, 0.5, 0.8), hip=(-0.02, -0.08, 0), chest=(-0.10, -0.26, -0.10), head=(-0.72, 0, 0), jaw=0.5, heart=1.8, heat=1, walk=0.45, R=(19, 17, 66), eR=WIDE, wR=0.2, oR=1, mR=1); k(1 / FPS, None, mR=0)
        k(0.13, None, R=(35, 6, 44), wR=0.5, oR=1, mR=0); k(0.24, None, R=(27, 9, 27), wR=0.2, eR=(-0.4, 1, -0.3), hips=(0.5, 0, -2.0), chest=(0.16, 0, 0), jaw=0.25)
        k(0.36, None, R=(18.5, 4.5, 30.5), wR=0.4, mR=0, heart=1.3); k(0.52, None, oR=0, mR=0); k(0.64, None, R=(20, 6, 30), mR=0.8); k(0.80, 'fall', R=(4, 26, 40), eR=(-0.7, 1, -0.2), wR=-0.3, mR=1); k(0.90, 'fall', R=(-6, 24, 54), oR=1)

    # --- Cave-in: both fists punched at the roof, held there while it cracks, and brought down with it ---
    c = m.clip('Cave', 2.75)
    c(0.0, None, walk=0.3); c(0.22, None, hips=(0, 0, -6), chest=(0.40, 0, 0), head=(-0.5, 0, 0), **two(R=(6, 28, 12), e=BACK, f=(-1, 2, 0, 0, 0.2)))
    c(0.46, 'hit', hips=(1, 0, -10.2), hip=(0.20, 0, 0), chest=(0.62, 0, 0), head=(-0.62, 0, 0), jaw=0.1, heart=1.3, heat=0.6, **two(R=(9, 21, 8), e=(-1, 0.6, 0.2), f=(-1, 2, 0, 0, 0.2)))
    swing(c, 1, 0.46, 0.65, 1.8, R=((9, 21, 8), (36, 20, 34), (5, 15, 69)), L=((9, -21, 8), (36, -20, 34), (5, -15, 69)))
    c(0.65, 'kick', hips=(0, 0, 3.0), hip=(-0.05, 0, 0), chest=(-0.20, 0, 0), head=(-0.95, 0, 0), jaw=0.9, heart=2.0, heat=1, **two(e=WIDE, f=(-1, 2, 0, 0.12, 0.2))); c(0.74, None, hips=(0, 0, 3.8), chest=(-0.25, 0, 0), **two(R=(4, 15, 70)))
    c(0.95, None, oR=1, oL=1, **two(w=-0.3)); c(1.15, None, hips=(0, 0, 1.0), chest=(-0.20, 0, 0), jaw=0.7, **two(R=(4, 20, 66), f=(-1, 2, 0, 0, 0.2))); c.shake(0.68, 1.62, 'hips', (0.35, 0.35, 0.25), 0.06); c.shake(0.68, 1.62, 'R', 0.6, 0.06); c.shake(0.68, 1.62, 'L', 0.6, 0.06)
    c(1.45, None, oR=0, oL=0); c(1.66, 'hit', hips=(-1, 0, 2.0), hip=(-0.08, 0, 0), chest=(-0.30, 0, 0), head=(-0.80, 0, 0), jaw=0.6, **two(R=(-3, 19, 66), w=0, f=(-1, 2, 0, 0, 0.2)))
    swing(c, 1, 1.66, 1.85, 2.2, R=((-3, 19, 66), (40, 30, 68), (22, 19, 6.6)), L=((-3, -19, 66), (40, -30, 68), (22, -19, 6.6)))
    c(1.85, 'kick', **DOWN, heart=1.7, heat=0.6, **two(e=(-0.5, 1, 0.3), f=(-2, 2, 0, 0, 0.2))); c(1.94, None, hips=(3, 0, -8.8), chest=(0.68, 0, 0)); c(2.15, None, hips=(3, 0, -7), chest=(0.58, 0, 0), jaw=0.2, **two(R=(22, 19, 6.8), f=(-2, 2, 0, 0, 0.2)))
    c(2.75, None, **{a: b for a, b in REST.items() if a not in ('rock', 'big')})
    c = m.clip('Shatter', 1.2)  # (its hands clapped together: the pillars go)
    c(0.0, None, walk=0.3); c(0.32, 'hit', hips=(-1, 0, -1), chest=(-0.16, 0, 0), head=(-0.50, 0, 0), jaw=0.3, heart=1.4, heat=0.6, oR=1, oL=1, **two(R=(7, 37, 36), e=(-0.8, 0.6, 0.4), w=-0.2))
    swing(c, 1, 0.32, 0.50, 2.2, R=((7, 37, 36), (34, 34, 36), (27, 4.2, 33)), L=((7, -37, 36), (34, -34, 36), (27, -4.2, 33)))
    c(0.50, 'kick', hips=(2, 0, -4), chest=(0.32, 0, 0), head=(-0.55, 0, 0), jaw=0.6, heart=1.8, **two(e=(-0.4, 1, 0.1), w=0.1)); c(0.60, None, **two(R=(28, 9, 31))); c(0.78, None, **two(R=(24, 16, 26))); c(0.80, None, oR=0, oL=0)
    c(1.2, None, **{a: b for a, b in REST.items() if a not in ('rock', 'big')})

    # --- Its last stand, on its knees: both fists, then both hands locked and swung over from the side ---
    c = m.clip('LastSlam', 3.2, True); kn = dict(two(f=KNEEL), walk=0)
    c(0.0, 'kick', hips=(-1, 0, -10), hip=(0.10, 0, 0), chest=(0.62, 0, 0), head=(-0.60, 0, 0), jaw=0.6, heart=2.0, heat=1, **two(R=(26, 14, 6.6), e=(-0.6, 1, 0.3)), **kn)
    c(0.09, None, hips=(-1, 0, -10.8), chest=(0.70, 0, 0)); c(0.28, None, hips=(-1.5, 0, -9.6), chest=(0.54, 0, 0), jaw=0.2, heart=1.4, **two(R=(26, 14, 6.8))); c(0.62, None, hips=(-2, 0, -9), chest=(0.44, 0, 0), **two(R=(23, 16, 7)))
    c(0.86, None, hips=(-2, -1, -9), hip=(0, 0, 0), chest=(0.30, -0.24, -0.05), head=(-0.5, 0.1, 0), R=(18, -6, 12), L=(17, -14, 12), eR=(-0.2, 1, 0.3), eL=(-1, -0.6, 0))
    c(1.18, None, hips=(-3, -2, -7), hip=(-0.05, -0.10, -0.06), chest=(-0.02, -0.55, -0.16), head=(-0.55, 0.3, 0), jaw=0.3, heart=1.6, R=(3, -21, 46), L=(-3, -27, 45), eR=(0.4, 0.6, 0.8), eL=(-0.8, -1, 0))
    c(1.38, 'hit', hips=(-3, -1.5, -6), hip=(-0.06, -0.08, -0.05), chest=(-0.14, -0.40, -0.12), jaw=0.6, heart=1.8, R=(4, -8, 58), L=(0, -14, 58))
    swing(c, 1, 1.38, 1.6 - 1 / FPS, 2.2, R=((4, -8, 58), (46, 4, 66), (28, 4.8, 8)), L=((0, -14, 58), (44, -4, 66), (28, -4.8, 8)))
    c(1.6, 'kick', hips=(0, 0, -10), hip=(0.12, 0, 0), chest=(0.66, 0.02, 0), head=(-0.62, 0, 0), jaw=0.7, heart=2.0, **two(R=(28, 4.8, 6.6), e=(-0.4, 1, 0.4)))
    c(1.69, None, hips=(0, 0, -10.8), chest=(0.74, 0, 0)); c(1.90, None, hips=(-1, 0, -9.6), chest=(0.56, 0, 0), jaw=0.2, heart=1.4, **two(R=(27, 6, 6.8))); c(2.25, None, hips=(-2, 0, -9), hip=(0, 0, 0), chest=(0.42, 0, 0), **two(R=(23, 16, 9), e=WIDE))
    swing(c, 1, 2.25, 2.80, 0.8, R=((23, 16, 9), (26, 44, 40), (-1, 14, 57)), L=((23, -16, 9), (26, -44, 40), (-1, -14, 57)))
    c(2.80, None, hips=(-3, 0, -7), hip=(-0.06, 0, 0), chest=(-0.18, 0, 0), head=(-0.62, 0, 0), jaw=0.4, heart=1.7); c(2.99, 'hit', hips=(-3.5, 0, -6), chest=(-0.26, 0, 0), jaw=0.7, heart=1.9, **two(R=(-6, 13, 56), e=(-0.6, 1, 0.1)))
    swing(c, 1, 2.99, 3.2 - 1 / FPS, 2.2, R=((-6, 13, 56), (44, 16, 64), (26.5, 14, 8.5)), L=((-6, -13, 56), (44, -16, 64), (26.5, -14, 8.5)))

    # --- Between turns: a backhand across the floor that sends the rocks on it at you ---
    for name, s in (('FlickR', 1), ('FlickL', -1)):
        c = m.clip(name, 0.95); k = lambda t, ease=None, **kw: c(t, ease, **on(s, **kw))
        k(0.0, None, walk=0.7)
        k(0.22, 'hit', hips=(0, -2, -4), hip=(0.04, -0.12, 0), chest=(0.34, -0.42, -0.04), head=(-0.50, 0.36, 0), jaw=0.15, R=(20, -13, 15), L=(3, -30, 14), eR=(0.3, 1, 0.3), eL=flip(BACK), wR=0.3, heart=1.2)
        swing(c, s, 0.22, 0.38, 1.7, R=((20, -13, 15), (46, -2, 5), (31, 27, 10)))
        k(0.38, 'kick', hips=(2, 1, -5), hip=(0.06, 0.08, 0), chest=(0.34, 0.24, 0.05), head=(-0.55, -0.16, 0), jaw=0.5, wR=-0.3, eR=(-0.3, 1, 0.4), heart=1.5)
        k(0.52, None, R=(6, 43, 27), hips=(1.5, 2, -4), chest=(0.20, 0.46, 0.06), head=(-0.5, -0.34, 0), jaw=0.3, eR=(-0.8, 0.5, 0.4))
        k(0.95, None, **{a: b for a, b in REST.items() if a not in ('rock', 'big')})

    # --- The end of a phase: its legs go, and it kneels there reeling until it's broken ---
    c = m.clip('Buckle', 1.0)
    c(0.0, 'kick', walk=0); c(0.10, None, hips=(-3, 0, 1), hip=(-0.10, 0, 0), chest=(-0.26, 0.10, 0.06), head=(-0.85, 0.2, 0.1), jaw=0.7, heat=-0.4, **two(R=(12, 36, 34), e=WIDE, o=1, f=(-1, 1, 0, 0, 0.1)))
    c(0.24, 'fall', hips=(-3, 1, -2), chest=(-0.05, 0, 0.12), head=(-0.5, 0, 0.2), **two(f=(-4, 1.2, 1, 0.5, 0.1)))
    c(0.42, 'kick', hips=(-2, 0, -9.8), hip=(0.06, 0, 0), chest=(0.32, 0, 0), head=(-0.10, 0, 0), jaw=0.4, heat=-1, heart=0.7, **two(R=(17, 30, 22), f=KNEEL)); c(0.50, None, hips=(-2, 0, -10.6), chest=(0.42, 0, 0), head=(0.05, 0, 0))
    c(0.66, 'kick', hips=(-2, 0, -8.8), hip=(0.10, 0, 0), chest=(0.52, 0, 0), head=(0.02, 0, 0), **two(R=(21, 19, 6.8), e=(-0.6, 1, 0.1), o=0)); c(0.74, None, hips=(-2, 0, -9.6), chest=(0.60, 0, 0), head=(0.12, 0, 0), jaw=0.2)
    c(1.0, None, hips=(-2, 0.8, -8.8), hip=(0.06, 0, 0), chest=(0.42, 0.04, 0.05), head=(-0.02, 0.18, 0.12), jaw=0.25, heart=0.7, **two(R=(20, 19.5, 6.8)))
    c = m.clip('Reel', 2.4, True); c(0.0, None, **LOW, walk=0, hip=(0.06, 0, 0), heat=-1, **two(R=(20, 19.5, 6.8), e=(-0.6, 1, 0.1)))
    for t, s in ((0.0, 1), (1.2, -1)): c(t, None, **on(s, hips=(-2, 0.8, -8.8), chest=(0.42, 0.04, 0.05), head=(-0.02, 0.18, 0.12), jaw=0.25, heart=0.7)); c(t + 0.6, None, **on(s, hips=(-2.4, 0.3, -8.0), chest=(0.32, 0, 0), head=(-0.14, 0.05, 0.02), jaw=0.10, heart=0.85))

    # --- Its shell blown off, it stands up smaller: its plates shrugged off; the lava in it; or it can't stand any more ---
    def wrapped(c, **kw):
        c(0.0, 'kick', walk=0, hips=(-3, 0, -10), hip=(0.20, 0, 0), chest=(0.72, 0, 0), head=(0.25, 0, 0), jaw=0, heat=1, heart=1.6, **two(R=(21, 6, 36), e=(0.2, 1, -0.5), f=KNEEL), **kw)
        c(0.16, None, hips=(-3, 0, -10.6), chest=(0.80, 0, 0)); c.shake(0.0, 0.30, 'hips', (0.8, 0.8, 0.2), 0.05)
    c = m.clip('ToCrumbling', 2.0); wrapped(c)
    c(0.30, 'kick', hips=(-3, 0, -9), chest=(0.66, 0, 0)); c(0.52, None, hips=(0, 0, 1), hip=(-0.08, 0, 0), chest=(-0.28, 0, 0), head=(-0.80, 0, 0), jaw=0.8, heart=1.8, **two(R=(4, 36, 47), e=(-0.6, 0.6, -1), f=(-1, 2.5, 0, 0, 0.2)))
    c(0.74, 'kick', chest=(-0.10, -0.10, -0.10), hips=(0, -1, -1), L=(8, -33, 26), R=(8, 34, 36)); c(0.84, None, chest=(-0.12, 0.16, 0.16), hips=(0, 1, -1), L=(2, -36, 44), jaw=0.4)  # (each back plate, then each shoulder's, jerked off as it goes: ColPlateLaunch)
    c(0.98, None, chest=(-0.10, -0.16, -0.14), hips=(0, -1, -1), R=(2, 36, 44), L=(8, -34, 30)); c(1.16, 'kick', chest=(0.04, 0.10, 0.16), hips=(0, 1.5, -2), R=(10, 32, 24), L=(4, -35, 40)); c(1.28, None, chest=(0.04, -0.10, -0.16), hips=(0, -1.5, -2), R=(4, 35, 40), L=(10, -32, 24))
    c(1.46, 'hit', hips=(-1, 0, 0), chest=(-0.14, 0, 0), head=(-0.62, 0, 0), jaw=0.3, **two(R=(10, 36, 34), e=WIDE)); c(1.56, 'kick', chest=(-0.06, 0, 0), jaw=0.9, heart=2.0, **two(R=(18, 8.5, 33), e=(-0.1, 1, -0.2))); c(1.66, 'hit', **two(R=(20, 27, 33))); c(1.76, 'kick', chest=(-0.04, 0, 0), **two(R=(18, 8.5, 31)))
    c(1.90, None, jaw=0.6, **two(R=(20, 25, 24))); c(2.0, None, hips=(0, 0, -1), hip=(0, 0, 0), chest=(0.05, 0, 0), head=(-0.45, 0, 0), jaw=0.2, heart=1.2, heat=0, **two(R=(14, 27, 14), e=BACK, f=(0, 1, 0, 0, 0.1)))
    c = m.clip('ToMoltenCore', 2.0); wrapped(c)
    c(0.40, None, hips=(-3, 0, -9.5), hip=(0.14, 0, 0), chest=(0.62, 0, 0), head=(-0.10, 0, 0), jaw=0.3, heart=1.4, **two(R=(22, 17, 6.8), e=(-0.6, 1, 0.2)))
    c(0.72, None, hips=(-1, 0, -7), chest=(0.46, 0, 0), head=(-0.36, 0, 0), jaw=0.5, heart=1.9, **two(R=(19, 21, 6.8), f=(-5, 1.6, 2, 0.6, 0.1))); c.shake(0.35, 1.0, 'chest', (0.03, 0.03, 0.03), 0.07); c.shake(0.35, 1.0, 'R', 0.3, 0.06)
    c(1.02, 'kick', hips=(0, 0, -5.5), hip=(0.10, 0, 0), chest=(0.40, 0, 0), head=(-0.40, 0, 0), jaw=0.3, heart=2.0, **two(R=(15, 13, 24), e=(-0.8, 1, 0), f=(-1, 2, 0, 0, 0.2)))
    c(1.24, None, hips=(1, 0, 2.6), hip=(-0.12, 0, 0), chest=(-0.42, 0, 0), head=(-0.95, 0, 0), jaw=1.0, heart=2.4, **two(R=(-4, 36, 42), e=(-0.6, 0.6, -1), f=(-1, 2.5, 0, 0, 0.2))); c.shake(1.2, 1.75, 'chest', (0.02, 0.04, 0.02), 0.06); c.shake(1.2, 1.75, 'R', 0.6, 0.06); c.shake(1.2, 1.75, 'L', 0.6, 0.06)
    c(1.70, None, hips=(1, 0, 1.8), chest=(-0.36, 0, 0), jaw=0.8, heart=2.0, **two(R=(-2, 36, 40))); c(2.0, None, hips=(0, 0, -1.5), hip=(0, 0, 0), chest=(0.12, 0, 0), head=(-0.45, 0, 0), jaw=0.2, heart=1.3, heat=0.4, **two(R=(13, 27, 13), e=BACK, f=(0, 1, 0, 0, 0.1)))
    c = m.clip('ToLastStand', 2.0); wrapped(c)
    c(0.42, None, hips=(-2, 1, -8.5), hip=(0.12, 0, 0), chest=(0.50, 0, 0), head=(-0.30, 0, 0), jaw=0.4, heart=1.5, **two(R=(20, 19, 6.8), e=(-0.6, 1, 0.2)))
    c(0.74, None, hips=(0, 2, -5), chest=(0.34, 0.10, 0.06), fR=(5, 1.5, 0, 0, 0.1), R=(15, 24, 15), L=(17, -20, 7), jaw=0.5); c(0.98, 'fall', hips=(1, 1, -2.5), hip=(0.04, 0, 0), chest=(0.18, 0.05, 0), head=(-0.55, 0, 0), jaw=0.7, heart=1.8, R=(12, 31, 24), L=(12, -30, 18), fL=(-6, 1.5, 1, 0.8, 0.1)); c.shake(0.6, 1.08, 'chest', (0.03, 0.04, 0.04), 0.06)
    c(1.18, 'kick', hips=(-1, -1, -9.8), hip=(0.06, 0, -0.04), chest=(0.36, -0.06, -0.08), head=(-0.15, 0, -0.1), jaw=0.3, R=(17, 28, 18), L=(18, -25, 10), fR=KNEEL, fL=KNEEL, heart=1.0); c(1.28, None, hips=(-1, -1, -10.6), chest=(0.48, -0.06, -0.08))
    c(1.46, 'hit', hips=(-2, 0, -7.5), hip=(0, 0, 0), chest=(0.0, 0, 0), head=(-0.60, 0, 0), jaw=0.6, heart=1.8, **two(R=(2, 25, 50), e=WIDE)); swing(c, 1, 1.46, 1.64, 2.0, R=((2, 25, 50), (38, 26, 58), (25, 15, 6.6)), L=((2, -25, 50), (38, -26, 58), (25, -15, 6.6)))
    c(1.64, 'kick', hips=(-1, 0, -10), hip=(0.10, 0, 0), chest=(0.60, 0, 0), head=(-0.70, 0, 0), jaw=0.9, heart=2.4, **two(e=(-0.6, 1, 0.3))); c(1.74, None, hips=(-1, 0, -10.6), chest=(0.66, 0, 0)); c(2.0, None, hips=(-2, 0, -9), chest=(0.44, 0, 0), jaw=0.3, heart=1.6, heat=0.8, **two(R=(23, 16, 7)))

    # --- How it comes (3.2 s, BossShow.cs: up out of the floor from 0.55 to 1.75, both fists down at 2.62) and how it goes (3.2 s: cracked, a knee down at 0.8, rubble at 2.2) ---
    c = m.clip('Spawn', 3.2); CURLED = dict(hips=(-1, 0, -9), hip=(0.30, 0, 0), chest=(0.85, 0, 0), head=(0.30, 0, 0), jaw=0, heart=0.4, heat=0, walk=0, **two(R=(19, 13, 9), e=(0.1, 1, 0.2), f=(-2, 1.5, 0, 0, 0.1)))
    c(0.0, None, **CURLED); c(0.70, None, **CURLED); c.shake(0.5, 1.7, 'chest', (0.03, 0.03, 0.04), 0.06)
    c(1.10, None, hips=(-1, 1, -7), hip=(0.20, 0, 0.05), chest=(0.62, 0.10, 0.06), head=(0.10, 0, 0), heart=1.0, R=(17, 30, 24), L=(18, -20, 9), eR=WIDE, jaw=0.2); c(1.45, 'fall', hips=(0, -1, -6), chest=(0.52, -0.10, -0.06), R=(24, 22, 7), L=(15, -31, 26), eL=flip(WIDE), jaw=0.4)      # (a hand over the edge, then the other)
    c(1.72, 'fall', hips=(0, 0, -5), hip=(0.12, 0, 0), chest=(0.46, 0, 0), L=(24, -22, 7), head=(-0.20, 0, 0), heart=1.4)
    c(2.06, None, hips=(-1, 0, 1), hip=(-0.08, 0, 0), chest=(-0.22, 0, 0), head=(-0.75, 0, 0), jaw=0.9, heart=2.0, heat=1, **two(R=(6, 37, 34), e=WIDE, f=(-1, 2.5, 0, 0, 0.2))); c(2.30, None, hips=(-2, 0, 2.5), chest=(-0.34, 0, 0), head=(-0.85, 0, 0), **two(R=(2, 28, 52), e=(-0.6, 0.8, -0.2)))
    c(2.44, 'hit', hips=(-2.5, 0, 3), hip=(-0.12, 0, 0), chest=(-0.40, 0, 0), **two(R=(-1, 13, 60))); swing(c, 1, 2.44, 2.62 - 1 / FPS, 2.2, R=((-1, 13, 60), (46, 14, 70), (28, 13, 8)), L=((-1, -13, 60), (46, -14, 70), (28, -13, 8)))
    c(2.62, 'kick', hips=(3, 0, -9.5), hip=(0.20, 0, 0), chest=(0.66, 0, 0), head=(-0.70, 0, 0), jaw=1, heart=2.4, **two(R=(28, 13, 6.6), e=(-0.4, 1, 0.4), f=(1, 3, 0, 0, 0.2))); c(2.71, None, hips=(3, 0, -10.4), chest=(0.74, 0, 0)); c(3.2, None, hips=(1.5, 0, -6), hip=(0.12, 0, 0), chest=(0.42, 0, 0), jaw=0.3, heart=1.4, heat=0, **two(R=(23, 18, 9)))
    c.shake(2.06, 2.42, 'head', (0.03, 0.08, 0.03), 0.05)

    c = m.clip('Death', 3.2)
    c(0.0, 'kick', walk=0, heat=1); c(0.10, None, hips=(-4, 1, 1), hip=(-0.14, 0.05, 0.05), chest=(-0.34, 0.20, 0.10), head=(-0.90, 0.3, 0.15), jaw=1, heart=2.2, R=(8, 38, 40), L=(12, -36, 24), eR=WIDE, eL=flip(WIDE), oR=1, oL=1, fR=(-5, 2, 0, 0, 0.2), fL=(2, 1, 0, 0, 0.1))
    c(0.34, None, hips=(-2, -2, -2), hip=(0.05, -0.05, -0.05), chest=(0.20, -0.25, -0.12), head=(-0.3, -0.2, -0.1), R=(17, 4, 32), L=(6, -36, 30), eR=(0, 1, 0), jaw=0.6); c(0.56, None, hips=(-1, 2, -1), chest=(0.10, 0.10, 0.14), head=(-0.5, 0.1, 0.1), R=(18, 7, 32), L=(14, -32, 22))     # (a hand to the heart that's failing)
    c(0.80, 'kick', hips=(-2, 0, -9.8), hip=(0.08, 0, 0), chest=(0.42, 0, 0), head=(0.0, 0, 0), jaw=0.3, heart=1.2, fR=KNEEL, fL=(5, 2, 0, 0, 0.2), R=(18, 6, 28), L=(23, -20, 6.8), eL=flip((-0.6, 1, 0.1)), oL=0); c(0.89, None, hips=(-2, 0, -10.8), chest=(0.54, 0, 0), head=(0.12, 0, 0))
    c(1.22, None, hips=(-1, 1, -7), chest=(0.30, 0.10, 0.08), head=(-0.30, 0.1, 0), R=(24, 21, 6.8), oR=0, heart=2.0, jaw=0.5); c(1.42, 'fall', hips=(-2, 0, -9.6), hip=(0.10, 0, 0), chest=(0.56, 0, 0), head=(0.1, 0, 0), fL=KNEEL, heart=1.4)                      # (tries to rise, and can't)
    c(1.78, 'hit', hips=(-2, 0, -7.5), hip=(-0.02, 0, 0), chest=(-0.20, 0, 0), head=(-0.95, 0, 0), jaw=1, heart=2.6, heat=1, **two(R=(6, 36, 34), e=WIDE, o=1)); c.shake(1.50, 2.2, 'chest', (0.04, 0.05, 0.05), 0.05); c.shake(1.50, 2.2, 'hips', (0.8, 0.9, 0.4), 0.045)
    c(2.06, None, hips=(-2, 0, -7.5), chest=(-0.26, 0, 0), heart=3.0); c(2.24, 'fall', hips=(0, 0, -13), hip=(0.20, 0, 0), chest=(0.90, 0, 0), head=(0.5, 0, 0), jaw=0.2, heart=0.2, heat=-1, **two(R=(20, 24, 6.8), o=0)); c(3.2, None, hips=(0, 0, -15))


def main(out):
    m = Golem(REST); clips(m); m.lay(); own = list(m.clips); m.rubble = None
    bursts = []; at = m.last + 10
    if not os.environ.get('ONLY'):
        for name in BURSTS:  # (after the rest of the timeline: a clip each of nothing but its pieces)
            c = Clip(name, 1.9); c.lead = at; c.start = at + 3; c.frames = int(round(c.length * FPS)) + 1; c.end = c.start + c.frames - 1; at = c.end + 6; bursts.append(c)
    n = at + 4; m.last = n; v = m.pose(); sl = m.slabs(); P = np.hstack([v[c].reshape(n, -1) for c in CHANNELS] + [sl.reshape(n, -1)]); D = np.zeros((n, 3, CHIPS, 3)); bits = (np.round(v['oR'][:, 0]).astype(int) | np.round(v['oL'][:, 0]).astype(int) << 1).astype(np.uint8)
    if os.environ.get('BLEND'): bpy.ops.wm.save_as_mainfile(filepath=os.path.abspath(os.environ['BLEND']))
    if bursts:
        tracks, sizes = rubble(m, bursts)
        for i, c in enumerate(bursts): a = c.start - 1; D[c.lead - 1:a] = tracks[i, 0]; D[a:a + c.frames] = tracks[i, :c.frames]; D[a + c.frames:c.end + 5] = tracks[i, c.frames - 1]; P[a:a + c.frames] = 0; P[a:a + c.frames, :CHIPS] = sizes[i]
        print('  the rubble goes %.0f up at most, %.0f out' % (D[:, 0, :, 2].max(), np.abs(D[:, 0]).max()))
    m.clips = own + bursts; i = 0
    if not os.environ.get('ONLY'):
        for c in CHANNELS: print('%s = %d' % (c, i), end=', '); i += SIZES[c]
        print('slabs = %d of %d' % (i, P.shape[1]))
    m.save(out, P, bits, D)


if __name__ == '__main__': main(sys.argv[1])
