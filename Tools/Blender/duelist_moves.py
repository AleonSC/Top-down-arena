"""The Duelist's moves, animated in Blender: every attack from its wind-up to its follow-through, his cape and his coat's tails simulated as cloth, the cape
in his hand when he takes hold of it. `Tools/Blender/build.sh duelistmoves` writes Assets/Resources/Models/DuelistMoves.bytes, played by
Game/Views/Models/DuelMoves.cs on the parts of duelist.py; his decoys play them too. BLEND=<file.blend> saves the rig, its keys and the cloth, to look at.

An attack lands on a set frame, and the game plays each clip so that frame falls on it (DuelMoves.cs has the same times):
  Thrust, Fan, Flick at 0 (= the end: they go round)   Coil, CrossUp, Salute at their end (the dash starts)   Land, Skid, Rake at 0 (it ends)
  Flurry at 0, 0.2, 0.4, 0.6, 0.8, then 2.0 and on (ten slashes, a whole turn)   Vanish at its end, Unveil at 0 (he's gone, he's there)

The controls (the figure frame: x ahead, y to his left, z up; his sword is in his right hand; angles as BmBone.Turn has them):
  at (x, y, z off his place), hip (forward, to his left, tipped to his right), chest (the same, on the hips), head (down, left, tipped: its own, whatever his back does)
  R, L: his hands (they go along with `at`); pt: the blade in degrees: which way it points (0 ahead, 90 to his left) and how far up; palm, pup: which way his
  left hand's fingers and its palm face; eR, eL: which way the elbows go
  fR, fL: the feet (x, y, z of the ankle, toes down, toes to his left)
  hold: how firmly his left hand has the cape's edge; gone: the cape is off his shoulders; mask: lifted aside; walk: how much of his own steps show in the legs
  whirl: how far round he has spun, to his left; hot: light along the blade"""
import math, os, sys
import numpy as np
from moves_kit import *
from duelist import cape_at, tail_at

pi = math.pi; tau = 2 * pi; W = lambda *a: np.array(a, float)
HIPS, WAIST, SHOULDER, HIPJOINT, NECK = W(0, 0, 17), W(0, 0, 18.5), W(0.2, 10.8, 33.2), W(0, 4.4, 17.4), W(0.4, 0, 37.4)  # (DuelistBlender.cs)
UPPER, FORE, THIGH, SHIN, BLADE = 10.4, 12.6, 9.6, 8.6, 52.0
SIZES = dict(at=3, hip=3, chest=3, head=3, R=3, pt=2, eR=3, L=3, palm=3, pup=3, eL=3, fR=5, fL=5, hold=1, gone=1, mask=1, walk=1, whirl=1, hot=1)
CHANNELS = ('at', 'hip', 'chest', 'head', 'R', 'rod', 'eR', 'L', 'palm', 'pup', 'eL', 'fR', 'fL', 'mask', 'walk', 'hot', 'way')
CR, TR, NC = 13, 7, 25                                       # the cape's rows and the tails', and the columns of both, as simulated
KEEP = [0, 2, 4, 6, 8, 10, 12] + [CR + r for r in (2, 4, 6)]    # the rows that are kept (DuelMoves.cs, DlSpotOf), and every other column
GRIP = [5 * NC + NC - 1, 6 * NC + NC - 1, 6 * NC + NC - 2]   # where his left hand takes hold of it: its edge, half way down


def turned(pitch, yaw, roll):
    """BmBone.Turn's axes as columns, a matrix a frame."""
    cp, sp, cy, sy, cr, sr = np.cos(pitch), np.sin(pitch), np.cos(yaw), np.sin(yaw), np.cos(roll), np.sin(roll)
    return np.stack([np.stack([cy * cp, sy * cp, -sp], -1), np.stack([-sy * cr + cy * sp * sr, cy * cr + sy * sp * sr, cp * sr], -1), np.stack([sy * sr + cy * sp * cr, -cy * sr + sy * sp * cr, cp * cr], -1)], -1)


norm = lambda d: d / np.maximum(1e-9, np.linalg.norm(d, axis=1, keepdims=True))


def knee(a, b, la, lb, bend):
    """The joint of a limb from `a` to `b` (BmKnee, BmLimb), and where it ends: stretched no more than a tenth."""
    d = b - a; far = np.linalg.norm(d, axis=1, keepdims=True); b = a + d * np.minimum(1.0, (la + lb) * 1.1 / np.maximum(1e-6, far)); d = b - a; far = np.linalg.norm(d, axis=1, keepdims=True); u = d / far
    l = np.clip(far, abs(la - lb) + 0.01, la + lb); along = np.where(far >= la + lb, far * la / (la + lb), (l * l + la * la - lb * lb) / (2 * l)); off = norm(bend - u * (bend * u).sum(1, keepdims=True))
    return a + u * along + off * np.sqrt(np.maximum(0, la * la - along * along)) * (far < la + lb), b


class Fencer(Rig):
    def __init__(self, rest):
        super().__init__('Duelist', rest); self.obs = {}
        for c, n in SIZES.items():
            for q in range((n + 2) // 3): self.obs[c, q] = self.empty('%s%d' % (c, q), self.world)
    def where(self, chan): return [(self.obs[chan, i // 3], 'location', i % 3) for i in range(SIZES[chan])]

    def pose(self):
        """Every control on every frame, his hands no further than his arms reach."""
        v = self.v = {c: self.every(c) for c in SIZES}; n = self.last; to = lambda M, o, p: np.einsum('nij,j->ni', M, p) + o
        self.Mh = turned(*v['hip'].T); self.oh = v['at'] + HIPS; self.Mc = self.Mh @ turned(*v['chest'].T); self.oc = to(self.Mh, self.oh, WAIST - HIPS)
        az, el = np.radians(v['pt']).T; v['rod'] = np.stack([np.cos(az) * np.cos(el), np.sin(az) * np.cos(el), np.sin(el)], 1); v['way'] = np.stack([np.cos(v['whirl'][:, 0]), np.sin(v['whirl'][:, 0])], 1)
        for c in ('palm', 'pup', 'eR', 'eL'): v[c] = norm(v[c])
        self.stretch = {}; self.bones = {}
        for s, side in (('R', -1), ('L', 1)):
            sh = to(self.Mc, self.oc, SHOULDER * W(1, side, 1) - WAIST); hand = v[s] + v['at']; self.stretch[s + ' arm'] = np.linalg.norm(hand - sh, axis=1) / (UPPER + FORE); el, v[s] = knee(sh, hand, UPPER, FORE, v['e' + s]); self.bones['arm' + s] = (sh, el, v[s])
            hj = to(self.Mh, self.oh, HIPJOINT * W(1, side, 1) - HIPS); f = v['f' + s]; self.stretch[s + ' leg'] = np.linalg.norm(f[:, :3] - hj, axis=1) / (THIGH + SHIN)
            kn, ft = knee(hj, f[:, :3], THIGH, SHIN, np.stack([np.cos(f[:, 4]), np.sin(f[:, 4]), 0 * f[:, 4] + 0.1], 1)); self.bones['leg' + s] = (hj, kn, ft)
        tip = v['R'] + v['rod'] * BLADE; self.low = np.minimum(tip[:, 2], v['L'][:, 2]); return v

    # --- The cloth ---
    def cloth(self, cape, tails):
        """The cape on his chest and the tails on his hips, one sheet to Blender: hooks carry each to its place, the pinned rows held there, the cape's edge to his hand while he has
        hold of it; let go at his shoulders when it's off. How far each corner is from its place in his chest's or his hips' frame."""
        n = self.last; v = self.v; one = np.vstack([cape.reshape(-1, 3), tails.reshape(-1, 3)]); base = CR * NC; faces = []
        for off, rows in ((0, CR), (base, TR)): faces += [(off + i * NC + j, off + i * NC + j + 1, off + (i + 1) * NC + j + 1, off + (i + 1) * NC + j) for i in range(rows - 1) for j in range(NC - 1)]
        # his bones as Blender has them: the hips, the chest, the hand's hold on the cape
        hips = self.empty('hips', self.world); chest = self.empty('ribs', hips); hand = self.empty('hold', self.world); turns = lambda a: a[:, [2, 0, 1]]
        for o, path, val in ((hips, 'location', v['at'] + HIPS), (chest, 'rotation_euler', turns(v['chest'])), (hips, 'rotation_euler', turns(v['hip']))): self.lay_all(o, path, val)
        chest.location = WAIST - HIPS; held = np.clip(v['hold'][:, 0], 0, 1); near = np.einsum('nij,j->ni', self.Mc, one[GRIP].mean(0) - WAIST) + self.oc; k = np.clip(held * 3, 0, 1)[:, None]; k = k * k * (3 - 2 * k)
        self.lay_all(hand, 'location', near + (v['L'] + v['palm'] * 2.0 - near) * k)
        me = bpy.data.meshes.new('cape'); me.from_pydata([tuple(p) for p in one], [], faces); ob = bpy.data.objects.new('cape', me); self.scene.collection.objects.link(ob); ob.parent = self.world; ob.shape_key_add(name='Basis')
        group = lambda name, ids, w=1.0: (ob.vertex_groups.get(name) or ob.vertex_groups.new(name=name)).add([int(i) for i in ids], w, 'REPLACE'); row = lambda r, off=0: range(off + r * NC, off + (r + 1) * NC)
        group('cape', [i for i in range(base) if i not in GRIP]); group('tails', range(base, len(one))); group('hand', GRIP)
        for r, w in ((0, 1.0), (1, 0.5), (2, 0.12)): group('pin', row(r), w); group('shoulders', row(r), w)
        for r, w in ((0, 1.0), (1, 0.35)): group('pin', row(r, base), w)
        for name, to, joint in (('cape', chest, WAIST), ('tails', hips, HIPS), ('hand', hand, one[GRIP].mean(0))):
            h = ob.modifiers.new(name, 'HOOK'); h.object = to; h.vertex_group = name; h.falloff_type = 'NONE'; h.strength = 1; h.matrix_inverse = Matrix.Translation(-Vector(joint))
        for name, b, mode, val in (('gone', 'shoulders', 'SUB', np.clip(v['gone'][:, 0], 0, 1)), ('hold', 'hand', 'ADD', held)):
            x = ob.modifiers.new(name, 'VERTEX_WEIGHT_MIX'); x.vertex_group_a = 'pin'; x.vertex_group_b = b; x.mix_set = 'B'; x.mix_mode = mode; self.lay_dense(ob, ('modifiers["%s"].mask_constant' % name, 0), val)
        # what it hangs round: his hips, ribs, head, arms and legs, and the floor
        for name, to, at, size in (('seat', hips, W(-0.3, 0, 16.0) - HIPS, (7.0, 8.2, 5.2)), ('back', chest, W(0.0, 0, 27.0) - WAIST, (8.0, 10.6, 11.2)), ('head', chest, W(0.6, 0, 43.5) - WAIST, (6.4, 5.8, 7.0))):
            bpy.ops.mesh.primitive_uv_sphere_add(segments=20, ring_count=12, radius=1); o = bpy.context.object; o.name = name; o.parent = to; o.location = at; o.scale = size; self.solid(o, 1)
        for name, (a, b, c) in self.bones.items():
            leg = name.startswith('leg'); self.capsule(name + '1', 3.9 if leg else 2.8, np.stack([a if leg else a + (b - a) * 0.45, b], 1)); self.capsule(name + '2', 3.4 if leg else 2.4, np.stack([b, c if leg else b + (c - b) * 0.7], 1))
        bpy.ops.mesh.primitive_plane_add(size=900); floor = bpy.context.object; floor.name = 'floor'; self.solid(floor, 1)
        for kind, strength, size in (('TURBULENCE', 1.0, 1.0), ('WIND', 0.20, 0)):
            bpy.ops.object.effector_add(type=kind, location=(-4, 0, 1)); f = bpy.context.object; f.field.strength = strength; f.field.flow = 0.2
            if kind == 'TURBULENCE': f.field.size = size; f.field.noise = 2.0; self.lay_dense(f, ('location', 2), 1 + np.arange(n) / FPS * 0.8)
            else: f.rotation_euler = (0, -1.2, 0.3)
        md = ob.modifiers.new('Cloth', 'CLOTH'); s = md.settings; s.vertex_group_mass = 'pin'; s.rest_shape_key = me.shape_keys.key_blocks['Basis']
        for k, val in dict(quality=7, mass=0.24, air_damping=1.2, tension_stiffness=22, compression_stiffness=22, shear_stiffness=6, bending_stiffness=0.5, tension_damping=7, compression_damping=7, shear_damping=5, bending_damping=0.5, pin_stiffness=8).items(): setattr(s, k, val)
        s.effector_weights.gravity = 0.8; md.collision_settings.use_collision = True; md.collision_settings.distance_min = 0.008; md.collision_settings.collision_quality = 2
        P = self.simulate(ob, md, len(one)); local = lambda M, o, joint, p: np.einsum('nji,nkj->nki', M, p - o[:, None]) + joint
        return local(self.Mc, self.oc, WAIST, P[:, :base]).reshape(n, CR, NC, 3), local(self.Mh, self.oh, HIPS, P[:, base:]).reshape(n, TR, NC, 3)

    def lay_all(self, o, path, val):
        for i in range(3): self.lay_dense(o, (path, i), val[:, i])

    def warn(self, a, b):
        out = ['  %s %.2f at %.2f' % (s, x[a:b].max(), x[a:b].argmax() / FPS) for s, x in self.stretch.items() if x[a:b].max() > 1.08]
        return ''.join(out + (['  low %.1f at %.2f' % (self.low[a:b].min(), self.low[a:b].argmin() / FPS)] if self.low[a:b].min() < 0.5 else []))


def pattern(u, w):
    """The cape cut to hang straight: from the same shoulders, a little flared, its hem a hand off the floor."""
    a = pi + w * (1.25 - 0.10 * u); return (-1.2 + (6.6 + 8.0 * u) * math.cos(a), -(11.0 + 10.5 * u) * math.sin(a), 36.6 - 1.6 * (1 - u) * abs(w) - 30.5 * u)


def foot(side, x, y, up=0.0, toes=0.0, out=None): return (x, side * y, 4.2 + up, toes, (-0.05 if side < 0 else 0.75) if out is None else out)
def fr(*a, **k): return foot(-1, *a, **k)
def fl(*a, **k): return foot(1, *a, **k)


# On guard: side on behind his sword, his free hand up behind him
REST = dict(at=(0, 0, -0.6), hip=(0.02, 0.17, 0), chest=(0.05, 0.25, 0), head=(0.02, 0.05, 0), R=(17, -10.5, 30), pt=(4, 6), eR=(-0.5, -1, -0.9), L=(-10, 17, 45.5), palm=(0.75, -0.35, 0.55), pup=(-0.35, -0.75, 0.1), eL=(-0.5, 1, -0.9),
            fR=fr(7.6, 6.8), fL=fl(-8.4, 9.4), hold=0, gone=0, mask=0, walk=1, whirl=0, hot=0)
BACK = dict(eR=REST['eR'], eL=REST['eL'], palm=REST['palm'], pup=REST['pup'], fR=REST['fR'], fL=REST['fL'], walk=1, hot=0)
# Coiled over his back leg, the hilt by his ear, his left hand laid along the line
COIL = dict(at=(-6.2, 0, -6.8), hip=(-0.08, 0.34, 0), chest=(-0.16, 0.54, 0.08), head=(-0.04, 0.03, 0), R=(-0.5, -15.5, 40.5), pt=(5, -4), eR=(-0.7, -1, 0.3), L=(17, 6.5, 38), palm=(0.95, -0.1, 0.3), pup=(-0.3, 0.1, 0.9), eL=(-0.1, 1, -0.7), fR=fr(8.8, 6.4), fL=fl(-10, 9.2, out=0.9), walk=0, hot=0.6)
# Full length on it
LUNGE = dict(at=(6, 0, -6.2), hip=(0.16, 0.34, 0), chest=(0.30, 0.46, -0.04), head=(-0.24, 0.02, 0), R=(27, -4, 33), pt=(0, 0), eR=(0, -0.6, -1), L=(-18, 13, 35), palm=(-0.85, 0.25, 0.30), pup=(0, 0.3, 0.95), eL=(-0.3, 0.7, 0.6), fR=fr(19, 4.6, out=0), fL=fl(-11, 8.4, 0.7, 0.35, 0.55), walk=0, hot=1)
FLIGHT = dict(LUNGE, at=(7, 0, -3.5), hip=(0.52, 0.30, 0), chest=(0.34, 0.50, 0), head=(-0.52, 0.04, 0), R=(29, -3.5, 27.5), pt=(0, 1), L=(-20, 11, 33), palm=(-0.9, 0.1, 0.4), fR=fr(22.5, 4.6, 3.2, -0.40, 0.0), fL=fl(-11.5, 6.6, 4.8, 0.95, 0.35))
# Behind his cape: his left arm across him with its edge, all of him turned in after it
WRAPPED = dict(hold=1, at=(-1, 0, -5.4), hip=(0.10, -0.45, 0), chest=(0.20, -0.66, 0), head=(0.14, -0.12, 0), L=(14.5, -4.5, 40), palm=(0.1, -0.9, 0.4), pup=(-0.9, 0, 0.3), eL=(0.8, 0.8, 0.1), R=(1, -16, 20), pt=(-20, -10), eR=(-0.6, -0.9, -0.3), fR=fr(-1.5, 6.5, out=-0.6), fL=fl(3.5, 6.5, out=0.0), walk=0.3)
# The cape drawn across him for a shield, the blade over it
GUARD = dict(hold=1, at=(-1, 0, -3.6), hip=(0.05, -0.22, 0), chest=(0.12, -0.42, 0), head=(0.0, 0.06, 0), L=(15.5, 6.5, 37.5), palm=(0.5, -0.85, 0.1), pup=(-0.8, -0.4, 0.3), eL=(-0.1, 1, -0.2), R=(14, -13.5, 30.5), pt=(48, 30), eR=(-0.4, -1, -0.7), fR=fr(4.5, 8.0, out=-0.25), fL=fl(-5.5, 9.5), walk=0.8)


def in_hand(c, pose):
    """The way into a clip that starts with the cape in his hand: he reaches back for its edge and brings it round, as he does to get there in the game."""
    c(-0.6, None, L=(-3.0, 16.0, 23), palm=(0.1, 0.2, -1), pup=(-0.5, -0.8, 0), eL=(-0.9, 0.6, 0.1), hold=0); c(-0.55, None, hold=1); c(-0.48, None, L=(1, 21, 27)); c(-0.34, None, L=(14, 15, 36), palm=(0.7, -0.6, 0.2)); c(-0.2, None, **pose)
    return c


def clips(m):
    # --- Between attacks: on guard, the point never still, a stamp of his front foot ---
    c = m.clip('Stand', 3.2, True)
    c(0.0, **REST); c(0.55, None, pt=(9, 3)); c(0.80, None, at=(0.7, 0.3, -1.7), R=(17.6, -10.2, 29), pt=(5, 1), L=(-10.5, 17.5, 44.4), chest=(0.07, 0.29, 0), head=(0.03, 0.0, 0)); c(1.15, 'kick', pt=(-8, 9), R=(16.4, -11.4, 30.6)); c(1.32, None, pt=(6, 5))
    c(1.65, None, at=(-0.6, -0.3, -0.2), R=(16.4, -10.8, 31), pt=(1, 13), L=(-9.6, 16.6, 47), chest=(0.03, 0.22, 0), head=(0.0, 0.10, 0.03)); c(2.1, None, pt=(10, 8)); c(2.45, None, at=(-0.2, 0, -1.4), pt=(12, 3), R=(16.8, -10.6, 29.6), fR=REST['fR'])
    c(2.58, None, fR=fr(8.6, 6.8, 2.6, -0.30), pt=(4, 10)); c(2.68, 'kick', fR=fr(9.0, 6.8), at=(0.8, 0, -1.9), R=(18.2, -10.2, 29.2), pt=(3, 2)); c(2.95, None, fR=REST['fR'], at=(0.1, 0, -0.8))

    # --- A red volley: drawn back, the point laid on the line, and the thrust (0) with all of him behind it ---
    c = m.clip('Thrust', 0.9, True)
    c(0.0, 'kick', **LUNGE); c(0.05, None, at=(7.2, 0, -7.0), R=(27.6, -4, 33.4), pt=(0, -2)); c(0.13, None, at=(6.4, 0, -6.4), pt=(0, 3), chest=(0.26, 0.42, -0.02)); c(0.22, None, R=(24, -7, 33), pt=(-10, 26), at=(4, 0, -5), hot=0.2, L=(-16, 16, 40))
    c(0.42, None, **dict(REST, at=(0, 0, -2.4), R=(17, -11, 32), pt=(6, 14))); c(0.58, None, at=(-3.4, 0, -4.2), hip=(0.0, 0.28, 0), chest=(-0.04, 0.46, 0.04), R=(5, -15, 40), pt=(10, 8), eR=(-0.7, -1, 0.1), L=(9, 13, 42), palm=(0.9, 0, 0.45), pup=COIL['pup'], fR=fr(8.4, 6.5, 1.6, -0.2), hot=0.3)
    c(0.78, None, **COIL); c(0.835, 'hit', at=(-6.8, 0, -7.2), R=(-1.2, -15.6, 40.5), pt=(4, -3), hot=0.8); c.shake(0.62, 0.84, 'R', (0.2, 0.2, 0.2), 0.05)

    # --- Every third a fan: the blade wound round to his left shoulder and swept wide open, from left to right, the shots off its edge (0 as it's ahead) ---
    c = m.clip('Fan', 0.9, True)
    c(0.0, 'line', at=(3.5, 0, -4.4), hip=(0.08, -0.02, 0), chest=(0.12, -0.04, 0), head=(-0.10, 0, 0), R=(24, -7, 33.5), pt=(2, 2), eR=(0, -0.8, -0.8), L=(-9, 19, 38), palm=(-0.4, 0.8, 0.3), pup=(0.1, -0.2, 0.95), eL=(-0.5, 0.7, -0.4), fR=fr(12, 6.6), fL=fl(-9.5, 9), hot=1, walk=0)
    c(0.055, 'out', R=(18.5, -20, 34), pt=(-62, 6), chest=(0.08, -0.26, -0.06)); c(0.15, None, at=(2.5, -1, -3.6), hip=(0.04, -0.24, 0), chest=(0.0, -0.50, -0.10), head=(-0.08, 0.05, 0), R=(4, -25.5, 38), pt=(-122, 16), L=(-7, 21, 36), hot=0.4)
    c(0.32, None, at=(1, 0, -2), R=(8, -22, 36), pt=(-84, 30), chest=(0.02, -0.28, -0.05), hot=0); c(0.44, None, **dict(REST, at=(0, 0, -1.6), R=(15, -13, 33), pt=(-10, 28)))
    c(0.60, None, R=(16, -2, 38), pt=(60, 34), eR=(0.2, -1, -0.2), chest=(0.06, 0.45, 0.05), at=(-2, 0, -3), L=(-4, 19, 38), walk=0); c(0.74, None, at=(-3.5, 0.5, -4.4), hip=(0.02, 0.44, 0), chest=(0.04, 0.72, 0.10), head=(0.0, -0.05, 0), R=(9.5, 8.5, 38), pt=(128, 8), eR=(0.7, -0.6, 0.1), L=(-6, 20, 33), palm=(-0.5, 0.7, -0.2), fR=fr(8, 6.6, 1.4, -0.2), hot=0.5)
    c(0.835, 'hit', at=(-4, 0.5, -4.8), R=(8.5, 9.4, 38), pt=(138, 6), hot=0.9)

    # --- The lunge: a flourish, down over his back leg (0.6: he's off), all of it stretched out flat, and the landing ---
    c = m.clip('Coil', 0.6)
    c(0.0); c(0.14, None, at=(0.5, 0, 0.2), R=(12, -15, 37), pt=(-30, 48), chest=(0.0, 0.18, 0), head=(-0.04, 0.05, 0), walk=0); c(0.27, None, at=(-2.5, 0, -2.4), R=(3, -17, 42), pt=(-70, 30), L=(10, 13, 42), palm=(0.9, 0, 0.45), pup=COIL['pup'], eL=COIL['eL'], fR=fr(8.4, 6.5, 2.0, -0.25), eR=COIL['eR'])
    c(0.42, None, **COIL); c(0.55, 'hit', at=(-7.4, 0, -7.8), R=(-1.4, -15.6, 40.5), pt=(4, -4), chest=(-0.16, 0.60, 0.10), hot=1); c(0.6, None, **dict(COIL, at=(-3, 0, -6.8), hip=(0.14, 0.34, 0), chest=(0.08, 0.52, 0.04), R=(6, -13, 38), pt=(2, -2), hot=1)); c.shake(0.36, 0.56, 'R', (0.25, 0.25, 0.25), 0.05); c.shake(0.36, 0.56, 'at', (0.2, 0.2, 0.1), 0.05)
    fast = lambda t: 400.0
    c = m.clip('Flight', 0.3, True, run=fast); c(0.0, **FLIGHT); c(0.15, None, at=(7, 0, -3.0), L=(-20, 11.6, 34), fL=fl(-11.5, 6.6, 5.6, 1.0, 0.35)); c.shake(0.0, 0.3, 'R', (0.15, 0.25, 0.25), 0.04); c.shake(0, 0.3, 'at', (0.15, 0.2, 0.2), 0.05)
    c = m.clip('Land', 0.65, run=lambda t: 400.0 * max(0.0, 1 - t / 0.10))
    c(0.0, 'kick', **FLIGHT); c(0.06, None, **dict(LUNGE, at=(8.2, 0, -7.6), chest=(0.36, 0.50, 0), fR=fr(21, 4.6, out=0), L=(-18, 13, 38))); c(0.18, None, **dict(LUNGE, at=(6.8, 0, -6.6), hot=0.5)); c(0.32, None, at=(4.4, 0, -5.2), R=(23, -9, 34), pt=(-24, 30), hip=(0.10, 0.28, 0), chest=(0.14, 0.36, 0), head=(-0.08, 0.04, 0), L=(-14, 16, 42), fR=fr(15, 5.4, 0.8, -0.15), hot=0)
    c(0.46, None, at=(1.4, 0, -2.6), R=(17, -12, 34), pt=(-8, 34), fR=fr(8.6, 6.6)); c(0.65, None, **REST)

    # --- Gone: he sweeps his cape up and round himself, and isn't there (0.5); `Unveil`: elsewhere, it's flung open ---
    c = m.clip('Vanish', 0.5)
    c(0.0); c(0.09, None, L=(-3.0, 16.0, 23), palm=(0.1, 0.2, -1), pup=(-0.5, -0.8, 0), eL=(-0.9, 0.6, 0.1), chest=(0.10, 0.36, 0.05), at=(0, 0, -1.4), walk=0.3, fL=REST['fL']); c(0.12, None, hold=0); c(0.15, None, hold=1, whirl=0); c(0.17, None, L=(3, 21, 28), palm=(0.4, 0.8, -0.1))
    c(0.28, 'fall', L=(15.5, 13, 34), palm=(0.8, -0.5, 0.3), pup=(-0.5, -0.8, 0.2), eL=(0.1, 1, 0.2), at=(0, 0, 0.8), R=(8, -16, 25), pt=(-10, -8), chest=(0.0, -0.20, 0), hip=(0.02, -0.15, 0), fR=fr(3.5, 5.5, 0.8, 0.3), fL=fl(-3, 5.5, 1.4, 0.4, 0.3)); c(0.40, None, L=(16, 3, 37)); c(0.5, 'line', **dict(WRAPPED, L=(14.5, -4.5, 38), whirl=tau))
    c = in_hand(m.clip('Unveil', 0.65), dict(WRAPPED, whirl=-2.6))
    c(0.0, 'over', **dict(WRAPPED, whirl=-2.6)); c(0.22, None, whirl=0); c(0.16, None, at=(1, 0, 1.0), hip=(-0.04, 0.12, 0), chest=(-0.14, 0.10, 0), head=(-0.14, 0.0, 0), L=(2, 28, 40), palm=(0.1, 0.9, 0.3), pup=(0.1, -0.3, 0.9), eL=(-0.5, 0.3, -0.8), R=(9, -24, 36), pt=(-58, 34), eR=(-0.4, -0.5, -0.9), fR=fr(5, 6.6), fL=fl(-4.5, 9.4))
    c(0.26, None, hold=1, L=(-3, 27, 42)); c(0.32, None, hold=0); c(0.65, None, **REST)

    # --- The crossing: out of the cape into a sprinter's crouch (0.5), across the floor with his blade trailing, and the skid ---
    TRAIL = dict(R=(-9, -18, 25), pt=(196, 4), eR=(-0.8, -0.8, 0.2), hot=1)
    SET = dict(TRAIL, at=(-3.5, 0, -6.2), hip=(0.42, -0.10, 0), chest=(0.36, -0.22, 0), head=(-0.52, 0.12, 0), L=(17.5, 6.5, 17.5), palm=(0.6, -0.2, -0.75), pup=(-0.7, -0.2, -0.5), eL=(-0.2, 1, 0.1), fR=fr(-12, 5.4, 1.8, 0.75, 0.0), fL=fl(8.5, 6.4, out=0.05), walk=0)
    c = in_hand(m.clip('CrossUp', 0.5), dict(WRAPPED, whirl=-2.6))
    c(0.0, 'over', **dict(WRAPPED, whirl=-2.6)); c(0.18, None, whirl=0); c(0.13, None, at=(0, 0, 0.4), chest=(-0.05, 0.05, 0), hip=(0.0, 0.0, 0), head=(-0.08, 0, 0), L=(2, 27.5, 38), palm=(0.1, 0.9, 0.3), pup=(0.1, -0.3, 0.9), eL=(-0.5, 0.3, -0.8), R=(4, -24, 34), pt=(-80, 26), hold=1); c(0.17, None, hold=0); c(0.31, None, **SET); c(0.45, 'hit', **dict(SET, at=(-5.2, 0, -6.8), hip=(0.46, -0.10, 0)))
    c(0.5, None, **dict(SET, at=(-1, 0, -5), hip=(0.52, 0, 0), chest=(0.30, 0, 0))); c.shake(0.31, 0.47, 'at', (0.3, 0.2, 0.15), 0.05)
    def runs(s, t, gait, reach, lift):
        """A running boot at its place in the round: down and back, kicked up behind, through."""
        q = (t / gait + (0 if s > 0 else 0.5)) % 1.0
        if q < 0.4: k = q / 0.4; return (reach * (1 - 2 * k), s * 4.2, 4.2 + 2.0 * max(0, k - 0.7) / 0.3, 0.9 * max(0, k - 0.55), s * 0.06)
        k = (q - 0.4) / 0.6; e = k * k * (3 - 2 * k); return (reach * (-1 + 2 * e), s * 4.2, 6.2 + lift * math.sin(pi * k) - 2 * k, 0.9 * (1 - k) - 0.5 * math.sin(pi * k) * k, s * 0.06)
    c = m.clip('Cross', 0.32, True, run=fast); c(0.0, **dict(TRAIL, at=(3, 0, -4.0), hip=(0.56, 0.10, 0), chest=(0.32, 0.10, 0), head=(-0.62, -0.05, 0), L=(4, 17, 24), palm=(0.2, 0.3, -0.9), pup=(-0.7, -0.6, 0), eL=(-0.9, 0.6, 0.2), walk=0))
    for i in range(16): t = i * 0.02; c(t, 'line', fR=runs(-1, t, 0.32, 13, 9), fL=runs(1, t, 0.32, 13, 9))
    for i, s in ((0, 1), (1, -1)): c(0.16 * i, None, hip=(0.56, 0.16 * s, 0.05 * s), chest=(0.32, -0.26 * s, 0), L=(4 + 9 * s, 16, 26 + 3 * s), R=(-9 - 1.5 * s, -18, 25.5 + s), at=(3, 0, -4.6)); c(0.16 * i + 0.08, None, at=(3, 0, -2.8))
    c = m.clip('Skid', 0.75, run=lambda t: 400.0 * max(0.0, 1 - t / 0.26) ** 1.5)
    c(0.0, 'kick', **dict(TRAIL, at=(3, 0, -4.0), hip=(0.56, 0, 0), chest=(0.32, 0, 0), head=(-0.62, 0, 0), L=(4, 17, 24), palm=(0.2, 0.3, -0.9), pup=(-0.7, -0.6, 0), eL=(-0.9, 0.6, 0.2), fR=fr(9, 4.2, 1, -0.2), fL=fl(-9, 4.2, 3, 0.5, 0.1), walk=0))
    c(0.10, None, at=(-3.5, 0, -6.6), hip=(-0.16, 0.55, 0.12), chest=(-0.02, 0.45, 0.10), head=(-0.10, -0.55, 0), fR=fr(15.5, 5.0, 0.5, -0.30, 0.35), fL=fl(-6.5, 8.5, out=1.0), L=(-11, 19, 30), palm=(-0.6, 0.6, -0.4), R=(2, -21, 27), pt=(-130, 2)); c(0.26, None, at=(-3, 0, -5.8), R=(16, -18, 33), pt=(-55, 26), hot=0.4)
    c(0.42, None, at=(-1, 0, -2.4), hip=(0, 0.3, 0), chest=(-0.04, 0.2, 0), head=(-0.06, -0.1, 0), R=(17, -9, 40), pt=(30, 55), L=(-9, 19, 40), palm=REST['palm'], hot=0); c(0.75, None, **REST)

    # --- On guard behind his cape, and a beat of the blade for whatever comes: from his right, from ahead, from his left ---
    c = m.clip('GuardUp', 0.4)
    c(0.0); c(0.09, None, L=(-3.0, 16.0, 23), palm=(0.1, 0.2, -1), pup=(-0.5, -0.8, 0), eL=(-0.9, 0.6, 0.1), at=(0, 0, -1.8), R=(16, -13, 34), pt=(-20, 30)); c(0.11, None, hold=0); c(0.16, None, hold=1, L=(1, 21, 27)); c(0.28, 'over', L=(14, 15, 41), palm=(0.7, -0.6, 0.2), R=(17, -14, 34), pt=(20, 45), hold=1); c(0.4, None, **GUARD)
    c = in_hand(m.clip('Guard', 2.4, True), GUARD); c(0.0, **GUARD); c(0.6, None, at=(-1.2, 0.4, -4.0), R=(14.6, -13, 29.8), pt=(54, 26), L=(15.8, 6, 36.8)); c(1.2, None, at=(-0.6, 0, -3.0), pt=(42, 34), R=(13.6, -14, 31.2), head=(0.02, -0.08, 0)); c(1.8, None, at=(-1.2, -0.4, -3.8), pt=(50, 24), L=(15.2, 7, 38.2), head=(0.0, 0.12, 0.03))
    c = in_hand(m.clip('ParryR', 0.36), GUARD); c(0.0, 'kick', **GUARD); c(0.05, None, R=(18.5, -20, 33), pt=(-38, 34), chest=(0.08, -0.58, 0), at=(-2.4, 0.6, -3.8), hot=0.9); c(0.13, None, R=(17, -20, 34), pt=(-50, 40), hot=0.3); c(0.36, None, **GUARD)
    c = in_hand(m.clip('ParryC', 0.36), GUARD); c(0.0, 'kick', **GUARD); c(0.05, None, R=(19, -9, 37), pt=(80, 52), chest=(0.02, -0.44, 0), at=(-3.0, 0, -4.6), L=(14.5, 6, 39.5), hot=0.9); c(0.14, None, R=(17.5, -10, 38), pt=(64, 66), hot=0.3); c(0.36, None, **GUARD)
    c = in_hand(m.clip('ParryL', 0.36), GUARD); c(0.0, 'kick', **GUARD); c(0.05, None, R=(18, 0, 36), pt=(104, 18), chest=(0.12, -0.18, 0), at=(-2.2, -0.6, -4.2), L=(13, 11, 35.5), eR=(0.3, -1, -0.4), hot=0.9); c(0.14, None, R=(18, -1, 37), pt=(116, 24), hot=0.3); c(0.36, None, **GUARD)

    # --- The Masquerade: once round with his arms flung wide, and there are four; then each in turn whips his blade over his head and out (0) ---
    c = m.clip('Split', 0.7)
    c(0.0); c(0.12, None, at=(0, 0, -4.2), hip=(0.14, -0.3, 0), chest=(0.22, -0.5, 0), head=(0.2, 0, 0), L=(12, 3, 28), palm=(0.3, -0.9, 0), R=(12, 2, 24), pt=(110, 0), eR=(0.5, -0.8, 0), eL=(0.3, 1, -0.3), walk=0, whirl=0.25)
    c(0.13, None, fR=fr(5, 6), fL=fl(-5, 6)); c(0.34, None, at=(0, 0, 2.6), hip=(-0.02, 0, 0), chest=(-0.12, 0, 0), head=(-0.16, 0, 0), L=(0, 28.5, 38), palm=(0, 1, 0.1), pup=(0, -0.1, 1), eL=(-0.5, 0, -0.9), R=(0, -28.5, 38), pt=(-88, 4), eR=(-0.5, 0, -0.9), whirl=-2.9, fR=fr(1.5, 4, 1.5, 0.8), fL=fl(-1.5, 4, 1.5, 0.8), hot=0.6)
    c(0.54, None, at=(0, 0, 0.5), whirl=-tau, L=(-4, 25, 41), R=(12, -21, 35), pt=(-40, 20)); c(0.7, None, **dict(REST, whirl=-tau))
    c = m.clip('Flick', 2.0, True)
    c(0.0, 'kick', at=(4, 0, -4.6), hip=(0.10, 0.30, 0), chest=(0.20, 0.40, 0), head=(-0.14, 0.03, 0), R=(25, -7, 32), pt=(0, -2), eR=(0, -0.7, -0.9), L=(-15, 17, 36), palm=(-0.6, 0.5, 0.4), pup=(0.1, -0.1, 0.9), eL=(-0.4, 0.9, 0), fR=fr(13, 6.4), fL=REST['fL'], hot=1, walk=0.3)
    c(0.06, None, R=(24, -8, 29.5), pt=(-4, -16), at=(4.6, 0, -5.4)); c(0.20, None, R=(23, -9, 32), pt=(0, 4), at=(3.4, 0, -4.4), hot=0.2); c(0.6, None, **REST); c(1.0, None, at=(-0.4, 0, -1.4), pt=(10, 3), R=(17, -10, 29)); c(1.36, None, at=(-0.6, 0, -0.4), R=(12, -14, 37), pt=(-20, 40), eR=(-0.3, -1, -0.3))
    az = [(1.46, -90, 26), (1.56, -190, 14), (1.65, -290, 14), (1.73, -385, 18), (1.81, -490, 22), (1.88, -560, 40)]
    for t, a, e in az: c(t, 'line', pt=(a, e))
    c(1.36, None, pt=(-20, 40)); c(1.56, None, R=(4, -13, 51), at=(-1.8, 0, 0.6), chest=(-0.06, 0.2, 0.06), hip=(0, 0.17, 0), head=(-0.08, 0.04, 0), eR=(0.1, -1, 0.1), L=(6, 17, 38), palm=(0.7, 0.4, 0.4), walk=0.6); c(1.80, None, R=(2, -13, 52), at=(-3.6, 0, -1.0), chest=(-0.14, 0.36, 0.10), L=(12, 12, 38), fR=fr(8.4, 6.5, 2.2, -0.3), hot=0.5)
    c(1.90, 'hit', R=(-1, -14, 49), at=(-4.2, 0, -2.0), pt=(-545, 54), hot=0.8); c(1.999, None, pt=(-360, -2), R=(25, -7, 32), at=(4, 0, -4.6), chest=(0.20, 0.40, 0), hip=(0.10, 0.30, 0))

    # --- The salute: heels together, the blade before his face, swished down, and he drops into the strike (0.8) ---
    PRESENT = dict(at=(0, 0, 1.6), hip=(0, 0.05, 0), chest=(-0.05, 0.08, 0), head=(-0.02, 0.0, 0), R=(11.5, -3.6, 30), pt=(-60, 87), eR=(0.1, -1, -0.7), L=(-5, 13, 16.5), palm=(-0.2, 0.1, -1), pup=(-0.3, 0.9, 0), eL=(-0.9, 0.6, -0.2), fR=fr(3, 3.6, out=-0.25), fL=fl(-2.4, 3.8, out=0.45), walk=0, hot=0.7)
    c = m.clip('Salute', 0.8)
    c(0.0); c(0.10, None, R=(16, -9, 27), pt=(-20, 40), at=(0, 0, -0.5), L=(-8, 17, 30)); c(0.22, 'over', **PRESENT); c(0.36, None, R=(11.5, -3.4, 33.5), pt=(-60, 86), at=(0, 0, 2.0), head=(-0.08, 0, 0)); c(0.47, 'hit', R=(11.5, -3.6, 33), pt=(-60, 88), head=(0.10, 0, 0))
    c(0.565, None, R=(15, -22, 24), pt=(-62, -14), eR=(-0.3, -0.9, -0.5), at=(-0.5, 0, 0), chest=(0.0, -0.12, 0), head=(-0.04, 0.05, 0), hot=1); c(0.58, None, fR=PRESENT['fR'], fL=PRESENT['fL']); c(0.72, 'hit', **dict(COIL, hot=1)); c(0.8, None, **dict(COIL, at=(-2.5, 0, -5.6), hip=(0.16, 0.34, 0), chest=(0.10, 0.52, 0.04), R=(7, -13, 37), pt=(2, -2), hot=1))
    # dodged: he turns on them and rakes the spot (0)
    c = m.clip('Rake', 0.8, run=lambda t: 400.0 * max(0.0, 1 - t / 0.16))
    c(0.0, 'out', **dict(FLIGHT, at=(5, 0, -6), hip=(0.14, 0.10, 0), chest=(0.26, 0.10, 0), head=(-0.24, 0, 0), R=(24, -10, 28), pt=(-14, 0), fR=fr(16, 5.5, out=-0.1), fL=fl(-9, 9, 0.6, 0.3, 0.7), hot=1)); c(0.05, 'out', R=(23, 0, 30), pt=(46, 2), chest=(0.24, 0.42, 0.05))
    c(0.15, None, at=(4.4, 0, -6), hip=(0.10, 0.40, 0), chest=(0.18, 0.80, 0.12), head=(-0.16, -0.05, 0), R=(9, 12, 36), pt=(136, 12), eR=(0.7, -0.6, 0.1), L=(-13, 17, 28), palm=(-0.6, 0.6, 0.1), hot=0.5); c(0.34, None, at=(2.6, 0, -4.8), R=(12, 9, 37), pt=(112, 30), hot=0); c(0.54, None, at=(0.6, 0, -2), R=(18, -8, 36), pt=(20, 44), chest=(0.06, 0.3, 0), hip=(0.02, 0.2, 0), fR=fr(9, 6.7), eR=REST['eR']); c(0.8, None, **REST)
    # parried: knocked wide open, he reels, props himself on his sword with a hand to his mask, and shakes it off
    c = m.clip('Reel', 2.5, run=lambda t: -150.0 * max(0.0, 1 - t / 0.22))
    c(0.0, 'kick', **dict(LUNGE, hot=1)); c(0.09, None, at=(-3, 0, 0.5), hip=(-0.24, -0.10, 0.08), chest=(-0.34, -0.40, 0.14), head=(-0.42, 0.25, 0.15), R=(-3, -22, 50), pt=(-118, 42), eR=(-0.4, -0.7, 0), L=(4, 27, 44), palm=(0, 0.7, 0.7), pup=(0.9, 0, 0.1), eL=(-0.4, 0.5, -0.7), fR=fr(7, 7, 4.5, -0.45), fL=fl(-6, 9, out=0.8), hot=0, walk=0)
    c(0.26, None, at=(-6, 0.5, -2.2), fR=fr(-3, 8.5, out=-0.3), fL=fl(-12.5, 7, 1.0, 0.3), R=(-4, -24, 44), pt=(-100, 20), L=(9, 24, 36), chest=(-0.16, -0.3, 0.2), head=(-0.1, 0.35, 0.2)); c(0.42, None, at=(-5, -1, -4.6), fL=fl(-9, 9.5, out=0.8), fR=fr(3, 9.5, out=-0.35), hip=(0.16, -0.1, -0.05), chest=(0.30, -0.10, -0.12), head=(0.36, 0.0, -0.1), R=(15, -16, 30.5), pt=(-25, -28), L=(12, 18, 26))
    SAG = dict(at=(-3, -0.8, -6.0), hip=(0.24, -0.06, 0.04), chest=(0.38, -0.14, 0.06), head=(0.50, 0.05, 0.10), R=(17.5, -13, 31), pt=(-14, -29), eR=(-0.4, -1, -0.2), L=(15.5, 4.5, 43.5), palm=(-0.35, -0.5, 0.8), pup=(-0.9, 0.1, -0.3), eL=(0.3, 0.9, -0.6), fR=fr(3, 9.5, out=-0.35), fL=fl(-9, 9.5, out=0.8))
    c(0.72, None, **SAG); c(1.05, None, **dict(SAG, at=(-2.6, 1.2, -5.4), hip=(0.22, -0.02, -0.08), chest=(0.34, 0.0, -0.10), head=(0.44, 0.15, -0.10), L=(15.4, 6, 43.8), R=(17.5, -15, 30.4))); c(1.45, None, **dict(SAG, at=(-3.2, -1.4, -6.4), chest=(0.42, -0.2, 0.12), head=(0.56, -0.1, 0.14)))
    c(1.80, None, **dict(SAG, at=(-2.4, 0.4, -5.2), chest=(0.32, -0.05, -0.04), head=(0.40, 0.05, 0))); c(1.95, None, head=(0.34, 0.32, 0.05)); c(2.05, None, head=(0.30, -0.34, -0.05), L=(13, 12, 38)); c(2.15, None, head=(0.20, 0.22, 0), at=(-1.5, 0, -4)); c(2.32, None, at=(-0.5, 0, -1.4), R=(17, -15, 33), pt=(-20, 24), chest=(0.06, 0.1, 0), hip=(0.03, 0.1, 0), head=(0.02, 0.05, 0), L=(-3, 19, 40), palm=REST['palm'], pup=REST['pup']); c(2.5, None, **REST)

    # --- The flurry: five slashes, one side then the other, a stamp with each; a breath; and five more ---
    c = m.clip('Flurry', 4.0, True); SLASHES = [i * 0.2 for i in range(5)] + [2.0 + i * 0.2 for i in range(5)]
    for i, t in enumerate(SLASHES):
        s = 1 if i % 2 == 0 else -1; last = i % 5 == 4; hi = 14 if i % 4 < 2 else -8; stamp = i % 5 % 2 == 0  # (s 1: cut to his left, its shots off to there)
        c(t, 'out', at=(3.5, 0.6 * s, -5.0), hip=(0.12, 0.12 * s + 0.1, 0), chest=(0.20, 0.20 * s + 0.08, 0), head=(-0.18, 0.02, 0), R=(22, -6 + 7 * s, 31), pt=(26 * s, -hi * 0.3), eR=(0.1 + 0.2 * s, -0.8, -0.6), hot=1, L=(-13, 16, 36), palm=(-0.6, 0.6, 0.3), pup=(0.1, 0, 0.95), eL=(-0.4, 0.8, 0), walk=0)
        c(t + 0.085, None if last else 'hit', at=(3.0, 1.4 * s, -4.4), chest=(0.14, 0.52 * s + 0.1, 0.10 * s), hip=(0.08, 0.28 * s + 0.06, 0), R=(12.5, 5, 36 + hi * 0.3) if s > 0 else (11, -24, 35 + hi * 0.3), pt=(118, hi) if s > 0 else (-112, hi), eR=(0.6, -0.7, 0) if s > 0 else (-0.5, -0.8, -0.3), hot=0.8)
        c(t, None, fR=fr(13 if stamp else 9, 6.4)); c(t + 0.10, None, fR=fr(11, 6.4, 0 if stamp else 2.4, 0 if stamp else -0.25), fL=fl(-9 + (1.5 if stamp else 0), 9.2, 0.4 if stamp else 0, 0.2 if stamp else 0))
    for t0, s in ((0.8, 1), (2.8, -1)):  # (the breath: let down, then wound up for the next five; they start to the other side)
        c(t0 + 0.36, None, at=(0.5, 0, -2.4), chest=(0.06, 0.24, 0), hip=(0.02, 0.17, 0), head=(0, 0.05, 0), R=(17, -10, 33), pt=(10, 24), eR=REST['eR'], L=(-10, 17, 42), palm=REST['palm'], pup=REST['pup'], eL=REST['eL'], hot=0, fR=REST['fR'], fL=REST['fL'], walk=0.6)
        c(t0 + 0.72, None, at=(0, 0, -1.6), R=(16.5, -11, 31), pt=(4, 10)); w = -s  # (the next cut's way: +1 to his left, so wound up to his right)
        c(t0 + 1.06, None, at=(-3, -1.5 * w, -4.2), chest=(0.0, -0.5 * w + 0.1, 0), hip=(0.02, -0.25 * w + 0.05, 0), R=(4, -24, 38) if w > 0 else (11, 7, 38), pt=(-128, 16) if w > 0 else (124, 14), eR=(-0.6, -0.8, 0) if w > 0 else (0.6, -0.7, 0.1), hot=0.5, fR=fr(8, 6.6, 2.0, -0.25), walk=0)
        c(t0 + 1.13, 'hit', at=(-3.4, -1.5 * w, -4.6), hot=0.8)

    # --- The last stand: his blade out along one arm of the spiral, his free hand out behind, round and round on his toes ---
    OUT = dict(at=(0, 0, -4.4), hip=(0.06, -0.22, 0), chest=(0.10, -0.40, 0), head=(0.02, -0.45, 0), R=(6, -25.5, 32), pt=(-80, -2), eR=(-0.6, -0.3, -0.8), L=(-9, 24, 39), palm=(-0.4, 0.8, 0.4), pup=(0.2, -0.3, 0.9), eL=(-0.6, 0.2, -0.7), walk=0, hot=1, gone=1)
    turn = tau / 3.6; steps = 6; c = m.clip('Whirl', turn, True, spin=-6.0); c(0.0, **OUT)
    for i in range(steps):
        t = turn * i / steps; k = (-1) ** i; c(t, 'fall', at=(0.6 * k, 0.8 * k, -3.0), hip=(0.06, -0.22, 0.05 * k), chest=(0.08, -0.40, 0.04 * k), R=(6, -25.5, 33.2), pt=(-80, 1)); c(t + turn / steps * 0.45, None, at=(0, 0, -5.4), hip=(0.08, -0.22, 0), chest=(0.14, -0.42, 0), R=(6, -25.5, 31.4), pt=(-80, -4))
    for i in range(48):  # (each boot planted on the turning floor, then lifted round ahead of him)
        t = turn * i / 48; row = {}
        for s, name in ((-1, 'fR'), (1, 'fL')):
            q = (t / turn * steps / 2 + (0.0 if s > 0 else 0.5)) % 1.0; reach = tau / (steps / 2) * 0.60
            if q < 0.60: a = reach * (q / 0.60 - 0.5); up = 0.0
            else: k = (q - 0.60) / 0.40; k = k * k * (3 - 2 * k); a = reach * (0.5 - k); up = 3.6 * math.sin(pi * (q - 0.60) / 0.40)
            b = s * pi / 2 + a; row[name] = (7.6 * math.cos(b), 7.6 * math.sin(b), 4.2 + up, 0.25 if up == 0 else 0.4, a + s * 0.3)
        c(t, 'line', **row)
    # into it: the cape torn off his shoulders and flung over his head, half his mask going with it, and away he goes
    c = m.clip('Throw', 1.7, run=lambda t: 110.0 * min(1.0, max(0.0, (t - 0.28) / 0.15)))
    c(0.0); c(0.10, None, L=(-3.0, 16.0, 23), palm=(0.1, 0.2, -1), pup=(-0.5, -0.8, 0), eL=(-0.9, 0.6, 0.1), at=(0, 0, -3), chest=(0.20, 0.42, 0.05), hip=(0.08, 0.22, 0), head=(0.25, 0.1, 0), R=(12, -14, 24), pt=(20, 0), walk=0); c(0.13, None, hold=0); c(0.17, None, hold=1, L=(2, 22, 27))
    c(0.30, 'over', L=(6, 31, 39), palm=(0.2, 1, 0.1), pup=(-0.4, 0, 0.9), eL=(-0.4, 0.4, -0.8), at=(0, 0, -1), chest=(0.0, -0.10, -0.05), hip=(0, 0, 0), head=(-0.05, 0.4, 0)); c(0.31, None, gone=0); c(0.36, None, gone=1); c(0.43, 'fall', L=(8, 20, 51), palm=(0.1, 0.6, 0.8), pup=(-0.8, 0, 0.5), at=(0, 0, 1.2), chest=(-0.16, -0.25, 0.05), head=(-0.28, 0.2, 0.05), R=(8, -24, 30), pt=(-60, 10))
    c(0.50, None, hold=1); c(0.53, 'line', L=(-10, 28, 43), palm=(-0.6, 0.8, 0.1), pup=(-0.2, -0.1, 0.9), chest=(0.0, 0.30, -0.06), hip=(0, 0.15, 0), head=(-0.10, 0.45, 0)); c(0.55, None, hold=0); c(0.60, None, L=(-12, 27, 34), palm=(-0.6, 0.7, -0.2), at=(0, 0, -1), eL=(-0.5, 0.4, -0.7)); c(0.76, None, **OUT); c(1.7, None, **OUT)

    # --- His phase changes, 2 seconds each: he runs to the middle, and ---
    def run_in(c, until):
        for i in range(int(until / 0.04) + 1): t = i * 0.04; c(t, 'line', fR=runs(-1, t, 0.40, 9, 6), fL=runs(1, t, 0.40, 9, 6))
        c(0.0, None, walk=0, at=(1.5, 0, -2.4), hip=(0.22, 0, 0), chest=(0.18, 0, 0), head=(-0.28, 0, 0), R=(-3, -19, 24), pt=(-160, -8), eR=(-0.8, -0.8, 0), L=(12, 13, 27), palm=(0.7, -0.4, 0.4), pup=(-0.4, -0.7, 0.4), eL=(-0.6, 0.9, -0.4)); c(0.20, None, chest=(0.18, 0.2, 0), L=(-3, 17, 25)); c(0.40, None, chest=(0.18, -0.2, 0), L=(12, 13, 28))
    # sweeps a deep bow, then lifts his mask aside (1.2 to 1.9)
    c = m.clip('ToMask', 2.0, run=lambda t: 190.0 * max(0.0, 1 - max(0.0, t - 0.3) / 0.25)); run_in(c, 0.44)
    c(0.58, None, at=(0, 0, 0.8), hip=(0, 0, 0), chest=(-0.10, -0.1, 0), head=(-0.10, 0, 0), R=(12, -21, 36), pt=(-40, 40), eR=REST['eR'], L=(6, 24, 38), palm=(0.3, 0.8, 0.4), pup=(-0.2, -0.3, 0.9), eL=(-0.5, 0.5, -0.8), fR=fr(9.0, 5), fL=fl(-5.5, 6))
    c(0.90, None, at=(-2.8, 0, -2.0), hip=(0.32, 0, 0), chest=(0.56, 0, 0), head=(0.98, 0, 0), R=(-5, -21, 31), pt=(-150, 16), eR=(-0.6, -0.8, 0.2), L=(16.5, 1.0, 27.5), palm=(0.0, -1, 0.1), pup=(-0.9, 0, -0.4), eL=(0.2, 1, 0.1)); c(1.05, None, chest=(0.60, 0, 0), head=(1.02, 0, 0), R=(-6, -21, 32))
    c(1.22, None, at=(0, 0, 0.6), hip=(0.0, 0.08, 0), chest=(-0.04, 0.10, 0), head=(0.12, 0, 0), R=(10, -21, 25), pt=(-50, -16), L=(14, 5.5, 41.5), palm=(-0.1, -0.5, 0.85), pup=(-0.95, 0, -0.1), eL=(0.2, 1, -0.4), fR=fr(6, 5.5), fL=fl(-5.5, 7), mask=0)
    c(1.42, None, mask=1, L=(14.5, 15.5, 42), head=(-0.08, -0.08, 0), chest=(-0.08, 0.05, 0), at=(0, 0, 1.2), R=(9, -24, 28), pt=(-60, 4)); c(1.74, None, mask=1, L=(14.5, 15.5, 42), head=(-0.04, 0.10, 0)); c(1.88, 'kick', mask=0, L=(14, 5.5, 41.5), head=(0.06, 0, 0)); c(1.93, None, L=(13, 9, 40)); c(2.0, None, **{k: v for k, v in REST.items()})
    # draws his circle on the floor with his point (0.6 to 1.4: once round), lifts the blade to his face and cuts down (1.66)
    c = m.clip('ToDeath', 2.0, run=lambda t: 190.0 * max(0.0, 1 - max(0.0, t - 0.3) / 0.25)); run_in(c, 0.44)
    LOW = dict(at=(0, 0, -5.2), hip=(0.16, -0.10, 0.10), chest=(0.30, -0.25, 0.12), head=(0.24, 0.05, 0), R=(15.5, -9, 31.2), pt=(11.5, -29.5), eR=(-0.3, -1, -0.2), L=(-14, 19, 37), palm=(-0.7, 0.6, 0.4), pup=(0.2, 0, 0.95), eL=(-0.5, 0.7, -0.3), hot=1)
    c(0.58, None, fR=fr(9, 7), fL=fl(-7.5, 8), whirl=0, **LOW); c(0.60, 'line', whirl=0); c(1.40, None, whirl=-tau)
    for i in range(1, 9): t = 0.6 + 0.1 * i; a = 0.45 * math.sin(pi * i); c(t, None, fR=fr(9, 7, 1.8 if i % 2 else 0, 0, 0.25 if i % 2 else -0.3), fL=fl(-7.5, 8, 0 if i % 2 else 1.8, 0.2, 0.9 if i % 2 else 0.5))
    c(1.40, None, **LOW); c(1.52, None, **dict(PRESENT, whirl=-tau, at=(0, 0, 1.0), hot=1)); c(1.60, 'hit', at=(0, 0, 2.2), R=(9.5, -4, 37), head=(-0.12, 0, 0), chest=(-0.14, 0.1, 0)); c(1.66, 'kick', at=(3, 0, -4.6), hip=(0.16, 0, 0), chest=(0.30, -0.24, 0), head=(-0.16, 0, 0), R=(20, -14, 22), pt=(-34, -20), eR=(-0.2, -0.9, -0.5), L=(-10, 20, 34), palm=(-0.6, 0.7, 0.3), eL=(-0.5, 0.7, -0.4), fR=fr(12, 6), fL=fl(-8, 8), hot=1)
    c(1.72, None, at=(3.4, 0, -5.2), R=(17, -18, 20), pt=(-52, -14)); c(2.0, None, **dict(REST, whirl=-tau))
    shows(m)


def shows(m):
    """How he comes (3 s, BossShow.cs: dropped into the light at 0.72, on the floor at 1.1, a deep bow, his salute at 2.5) and how he goes (3.1 s: a knee down on his sword at 0.9, a last salute at 1.5,
    gone in petals at 2.35)."""
    PRESENT = dict(at=(0, 0, 1.6), hip=(0, 0.05, 0), chest=(-0.05, 0.08, 0), head=(-0.02, 0.0, 0), R=(11.5, -3.6, 30), pt=(-60, 87), eR=(0.1, -1, -0.7), L=(-5, 13, 16.5), palm=(-0.2, 0.1, -1), pup=(-0.3, 0.9, 0), eL=(-0.9, 0.6, -0.2), fR=fr(3, 3.6, out=-0.25), fL=fl(-2.4, 3.8, out=0.45), walk=0, hot=0.7)
    KNELT = dict(fR=fr(-12, 5.4, 1.8, 0.75, 0.0), fL=fl(8.5, 6.4, out=0.05), walk=0)
    c = m.clip('Spawn', 3.0); FALL = dict(at=(0, 0, 0), hip=(0.10, 0.1, 0), chest=(-0.10, 0.2, 0), head=(0.35, 0, 0), R=(4, -24, 45), pt=(-100, 40), eR=(-0.5, -0.6, -0.6), L=(4, 25, 42), palm=(0.1, 0.8, 0.5), pup=(-0.4, 0, 0.9), eL=(-0.5, 0.5, -0.7), fR=fr(5, 6, 5, 0.6), fL=fl(-7, 6, 8, 0.8), walk=0, hot=1)
    c(0.0, **FALL); c(0.72, None, **FALL); c(1.02, None, hip=(0.0, 0.1, 0), head=(0.40, 0, 0), fR=fr(6, 6.5, 2.5, 0.3), fL=fl(-6, 7.5, 4, 0.5)); c.shake(0.7, 1.05, 'L', (0.2, 0.3, 0.3), 0.04)
    c(1.10, 'kick', at=(0, 0, -8.4), hip=(0.42, 0.0, 0), chest=(0.50, -0.05, 0), head=(0.35, 0, 0), R=(-2, -26, 36), pt=(-130, 24), L=(18, 8, 8.5), palm=(0.7, 0.2, -0.7), pup=(-0.7, 0, -0.6), eL=(-0.2, 1, 0.1), **KNELT); c(1.18, None, at=(0, 0, -9.4), chest=(0.58, -0.05, 0)); c(1.44, None, head=(-0.35, 0, 0), chest=(0.42, 0, 0), hot=0.3)      # (down on a hand and a knee; his eyes come up)
    c(1.70, None, at=(0, 0, 0.8), hip=(0, 0, 0), chest=(-0.10, -0.1, 0), head=(-0.12, 0, 0), R=(12, -21, 38), pt=(-40, 46), eR=REST['eR'], L=(6, 25, 38), palm=(0.3, 0.8, 0.4), pup=(-0.2, -0.3, 0.9), eL=(-0.5, 0.5, -0.8), fR=fr(8.0, 5), fL=fl(-5.5, 6))
    c(1.96, None, at=(-2.8, 0, -2.0), hip=(0.32, 0, 0), chest=(0.56, 0, 0), head=(0.95, 0, 0), R=(-5, -21, 31), pt=(-150, 16), eR=(-0.6, -0.8, 0.2), L=(16.5, 1.0, 27.5), palm=(0.0, -1, 0.1), pup=(-0.9, 0, -0.4), eL=(0.2, 1, 0.1)); c(2.12, None, chest=(0.60, 0, 0), head=(1.0, 0, 0), R=(-6, -21, 32))       # (the bow)
    c(2.36, None, **PRESENT); c(2.44, 'hit', at=(0, 0, 2.2), R=(9.5, -4, 37), head=(-0.12, 0, 0), hot=1); c(2.50, 'kick', at=(1, 0, 0), chest=(0.02, 0.30, 0), head=(-0.05, -0.1, 0), R=(18, -17, 35), pt=(-24, 34), eR=(-0.3, -1, -0.6), L=(-10, 18, 42), palm=(-0.4, 0.7, 0.5), pup=(-0.3, -0.5, 0.7), eL=(-0.5, 0.7, -0.6), fR=fr(9, 5.5), fL=fl(-7, 7))
    c(2.64, None, R=(16.5, -20, 32), pt=(-40, 22)); c(3.0, None, **REST)

    c = m.clip('Death', 3.1)
    c(0.0, 'kick', walk=0); c(0.10, None, at=(-6, 0, 0), hip=(-0.14, -0.1, 0), chest=(-0.36, -0.30, 0.12), head=(-0.45, -0.3, 0.15), R=(4, -25, 41), pt=(-100, 30), eR=(-0.5, -0.8, -0.3), L=(0, 25, 42), palm=(-0.2, 0.7, 0.7), pup=(0.3, 0, 0.8), eL=(-0.5, 0.5, -0.7), fR=fr(-4, 6), fL=fl(-12, 8), hot=1)
    STUCK = dict(at=(-1, 0, -7.6), hip=(0.24, -0.06, 0.03), chest=(0.40, -0.14, 0.05), head=(0.50, 0.05, 0.10), R=(19, -7, 35), pt=(-10, -52), eR=(-0.2, -1, -0.1), L=(16, 2.5, 31), palm=(-0.2, -0.9, 0.3), pup=(-0.9, 0, -0.3), eL=(0.2, 1, 0.1), **KNELT)
    c(0.36, None, at=(-5, 1, -2.4), hip=(0.16, 0.05, 0.06), chest=(0.30, 0.10, 0.05), head=(0.30, 0.1, 0.1), L=(13, 1, 30), palm=(-0.2, -0.9, 0.3), pup=(-0.9, 0, -0.3), eL=(0.2, 1, 0.1), R=(12, -20, 26), pt=(-40, -14), fR=fr(3, 7), fL=fl(-10, 8), hot=0.2); c(0.62, None, at=(-3, -1, -2.8), R=(17, -10, 45), pt=(-10, -40), fR=fr(-6, 6, 2, 0.4), fL=fl(5, 7))
    c(0.90, 'kick', **STUCK); c(0.98, None, at=(-1, 0, -8.8), chest=(0.50, -0.14, 0.05), head=(0.62, 0.05, 0.10)); c(1.18, None, at=(-1, 0, -7.6), head=(0.30, 0, 0), chest=(0.32, 0, 0)); c(1.30, None, R=(20, -8, 42), pt=(-10, -20))
    c(1.50, 'hit', at=(-1, 0, -7.0), hip=(0.06, 0, 0), chest=(0.02, 0.1, 0), head=(-0.10, 0, 0), R=(11, -4, 36), pt=(-60, 87), eR=(0.1, -1, -0.7), hot=1); c(1.86, None, head=(-0.16, 0, 0), R=(10.5, -4, 37)); c(1.95, None, mask=0)
    c(2.10, None, R=(16, -20, 34), pt=(-60, 10), chest=(-0.10, -0.05, 0), head=(-0.40, 0.05, 0.1), L=(4, 22, 34), palm=(0.2, 0.6, 0.8), pup=(-0.4, -0.2, 0.8), eL=(-0.5, 0.6, -0.6), mask=1, hot=0.6)                          # (the mask lifted; an arm out to each side)
    c(2.44, 'fall', at=(-4, 0, -9.0), hip=(-0.20, 0, 0), chest=(-0.45, 0, 0.05), head=(-0.70, 0.1, 0.15), R=(0, -24, 20), pt=(-90, -14), L=(-2, 24, 22), hot=0); c(3.1, None, at=(-5, 0, -9.4))


def main(out):
    m = Fencer(REST); clips(m); m.lay(); m.pose(); m.travel(m.v['whirl'][:, 0]); n = m.last; w = np.linspace(-1, 1, NC); a = np.linspace(0.62, tau - 0.62, NC)
    grid = lambda f, rows, across: np.array([[f(u, x) for x in across] for u in np.linspace(0, 1, rows)], float); cape, tails = grid(lambda u, x: cape_at(u, x, 0), CR, w), grid(lambda u, x: tail_at(u, x, 0), TR, a)
    if os.environ.get('CLOTH') == '0': c, t = np.repeat(grid(pattern, CR, w)[None], n, 0), np.repeat(tails[None], n, 0)
    else: c, t = m.cloth(grid(pattern, CR, w), tails)
    if os.environ.get('BLEND'): bpy.ops.wm.save_as_mainfile(filepath=os.path.abspath(os.environ['BLEND']))
    rest = np.concatenate([cape, tails])[KEEP][:, ::2]; loose = np.concatenate([c, t], 1)[:, KEEP][:, :, ::2] - rest
    v = m.v; m.save(out, np.hstack([v[k] for k in CHANNELS]), np.zeros(n, np.uint8), loose, rest)
    print('  %d numbers a pose; the cape goes at most %.1f units from its place on him, the tails %.1f' % (sum(v[k].shape[1] for k in CHANNELS), np.abs(c - cape).max(), np.abs(t - tails).max()))


if __name__ == '__main__': main(sys.argv[1])
