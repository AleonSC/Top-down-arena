"""The Twin Reapers' moves, animated in Blender: every attack from its wind-up to its follow-through, robe and cape simulated as cloth. `Tools/Blender/build.sh
reapermoves` writes Assets/Resources/Models/ReaperMoves.bytes, played by Game/Views/Models/ReaperMoves.cs on the parts of reapers.py. One Reaper is animated, his
scythe in his left hand: Dawn; Dusk and both halves of the Dual Reaper are his mirror image. BLEND=<file.blend> saves the rig, its keys and the cloth too, to look at.

An attack lands on a set frame, and the game plays each clip so that frame falls on it (ReaperMoves.cs has the same times):
  Lines, Chase at 0 and halfway (one swing, then the other way)   Cross, Hurl at 0 (= the end: they go round)
  Reap, Back at 0.12 (the dash ends, the scythe goes through)   Haul at 0.6 (the chain is taut)   Warm, Blast at 1.0 (the lasers fire)
  Unfurl at 2.0 (the floor blows)   Leap at its end (it lands)

The controls (the figure frame: x ahead, y to his left, z up; angles as BmBone.Turn has them):
  at (x, y, z off his place), hip (forward, to his left, tipped to his right): what is under the robe; flare: how wide that is
  chest (forward, left, right: on the hips), head (down, left, tipped to his right: its own, whatever his back does)
  sc: the scythe in degrees: which way its shaft points (0 ahead, 90 to his left), how far up, which way its blade is round it (0 leading to his right, 90 up,
      180 leading to his left, -90 down), and how far out along it from c, the middle of its swing, his hand is
  free, palm, pup: the other hand, which way its fingers and its palm face; on: what it holds (OPEN, SHAFT: `slide` along it, CHAIN: along palm)
  eG, eF: which way the elbows go; jaw, orb (the light over his palm), glow (his eyes), whirl (both halves of the Dual Reaper, round their middle)"""
import math, os, sys
import numpy as np
from moves_kit import *

pi = math.pi; W = lambda *a: np.array(a, float)
HIPS, WAIST, NECK, SHOULDER = W(0, 0, 23), W(0, 0, 25), W(0.6, 0, 41), W(0, 11.8, 36.5)         # (ReaperBlender.cs)
FIST = 3.4; ARM = 24.0
OPEN, SHAFT, CHAIN = 0, 1, 2
SIZES = dict(at=3, hip=3, chest=3, head=3, sc=4, c=3, free=3, palm=3, pup=3, slide=1, eG=3, eF=3, jaw=1, orb=1, glow=1, whirl=1, flare=1, on=1)
CHANNELS = ('at', 'hip', 'chest', 'head', 'grip', 'rod', 'blade', 'free', 'palm', 'pup', 'eG', 'eF', 'jaw', 'orb', 'glow', 'whirl')


def turned(pitch, yaw, roll):
    """BmBone.Turn's axes as columns, a frame each."""
    cp, sp, cy, sy, cr, sr = np.cos(pitch), np.sin(pitch), np.cos(yaw), np.sin(yaw), np.cos(roll), np.sin(roll)
    return np.stack([np.stack([cy * cp, sy * cp, -sp], -1), np.stack([-sy * cr + cy * sp * sr, cy * cr + sy * sp * sr, cp * sr], -1), np.stack([sy * sr + cy * sp * cr, -cy * sr + sy * sp * cr, cp * cr], -1)], -1)


class Reaper(Rig):
    STEPS = ('on',)
    def __init__(self, rest):
        super().__init__('Reaper', rest); self.obs = {c: self.empty(c, self.world) for c in SIZES}
        self.hips = self.empty('hips', self.world); self.chest = self.empty('ribs', self.hips)
    def where(self, chan): return [(self.obs[chan], 'location', i) for i in range(SIZES[chan])]

    def pose(self):
        self.v = v = {c: self.every(c) for c in SIZES}; n = self.last; norm = lambda d: d / np.maximum(1e-9, np.linalg.norm(d, axis=1, keepdims=True))
        to = lambda M, o, p: np.einsum('nij,j->ni', M, p) + o
        self.Mh = turned(*v['hip'].T); self.oh = v['at'] + HIPS; self.Mc = self.Mh @ turned(*v['chest'].T); self.oc = to(self.Mh, self.oh, WAIST - HIPS)
        az, el, edge = np.radians(v['sc'][:, :3]).T; zero = 0 * az
        rod = np.stack([np.cos(az) * np.cos(el), np.sin(az) * np.cos(el), np.sin(el)], 1); r = np.stack([np.sin(az), -np.cos(az), zero], 1)
        v['rod'] = rod; v['blade'] = r * np.cos(edge)[:, None] + np.cross(r, rod) * np.sin(edge)[:, None]; v['grip'] = v['at'] + v['c'] + rod * v['sc'][:, 3:]
        on = np.round(v['on'][:, 0]).astype(int); free = v['at'] + v['free']; palm = norm(v['palm']); spots = [free, v['grip'] + rod * v['slide'], free]; ways = [palm, rod, palm]
        v['free'] = np.choose(on[:, None], spots); v['palm'] = np.choose(on[:, None], ways)
        for i in range(1, n):  # (taking hold and letting go: over a few frames)
            if on[i] != on[i - 1]:
                for j in range(min(5, n - i)):
                    k = (j + 1) / 6; k = k * k * (3 - 2 * k)
                    for out, of in ((v['free'], spots), (v['palm'], ways)): out[i + j] = of[on[i - 1]][i + j] * (1 - k) + out[i + j] * k
        self.stretch = {}
        for name, s, hand, fist in (('scythe', 1, v['grip'], np.ones(n)), ('free', -1, v['free'], on > 0)):
            self.stretch[name] = np.linalg.norm(hand - to(self.Mc, self.oc, SHOULDER * W(1, s, 1) - WAIST), axis=1) / (ARM + FIST * fist)
        self.on = on; return v

    # --- The cloth ---
    ROBE = [(0, 30.0, 6.6, 7.6, -0.4), (0.2, 25, 6.4, 7.4, -0.3), (0.45, 18, 8.6, 9.8, -0.6), (0.75, 9, 11.4, 12.2, -1.6), (1, 0.6, 14.2, 14.4, -3.2)]    # (reapers.py)
    CAPE = [(0, 42.4, 4.4, 5.4, -0.4), (0.25, 40.2, 8.4, 11.6, -0.6), (0.6, 35.4, 11.6, 16.4, -1.0), (1, 28.6, 13.0, 18.0, -1.8)]
    def sheet(self, prof, z0, z1, rows, angles):
        """Rings of it at rest from `z0` down to `z1`, without its folds."""
        P = np.array(prof)[::-1]; z = np.linspace(z0, z1, rows + 1); rx, ry, cx = (np.interp(z, P[:, 1], P[:, k]) for k in (2, 3, 4))
        return np.stack([cx[:, None] + rx[:, None] * np.cos(angles), ry[:, None] * np.sin(angles), np.repeat(z[:, None], len(angles), 1)], 2)

    def cloth(self, robe, cape):
        """Both hung on his chest, the robe over a cone turned with his hips; Blender's cloth in a restless air. How far each corner is from its place, in his chest's frame."""
        n = self.last; nr, nc = robe.shape[1], cape.shape[1]; one = np.vstack([robe.reshape(-1, 3), cape.reshape(-1, 3)]); base = robe.size // 3
        faces = [(i * nr + j, i * nr + (j + 1) % nr, (i + 1) * nr + (j + 1) % nr, (i + 1) * nr + j) for i in range(robe.shape[0] - 1) for j in range(nr)] + [tuple(base + q for q in (i * nc + j, i * nc + j + 1, (i + 1) * nc + j + 1, (i + 1) * nc + j)) for i in range(cape.shape[0] - 1) for j in range(nc - 1)]
        v = self.v; self.lay_dense_all(self.hips, 'location', v['at'] + HIPS); self.lay_dense_all(self.hips, 'rotation_euler', v['hip'][:, [2, 0, 1]]); self.chest.location = WAIST - HIPS; self.lay_dense_all(self.chest, 'rotation_euler', v['chest'][:, [2, 0, 1]])
        me = bpy.data.meshes.new('robes'); me.from_pydata([tuple(p - WAIST) for p in one], [], faces); ob = bpy.data.objects.new('robes', me); self.scene.collection.objects.link(ob); ob.parent = self.chest
        # what it hangs round: a cone under his waist, his ribs and shoulders
        a = np.linspace(0, 2 * pi, 20, endpoint=False); cone = [(27.0, 4.6, 5.4, -0.3), (24.0, 5.0, 5.9, -0.3), (18.0, 6.6, 7.6, -0.6), (10.0, 8.6, 9.2, -1.4), (3.5, 9.6, 9.9, -2.4), (2.0, 6.0, 6.0, -2.4)]
        P = [(cx + rx * math.cos(t), ry * math.sin(t), z - HIPS[2]) for z, rx, ry, cx in cone for t in a]; F = [(i * 20 + j, (i + 1) * 20 + j, (i + 1) * 20 + (j + 1) % 20, i * 20 + (j + 1) % 20) for i in range(len(cone) - 1) for j in range(20)] + [tuple(range(19, -1, -1))[::-1], tuple(range((len(cone) - 1) * 20, len(cone) * 20))[::-1]]
        m2 = bpy.data.meshes.new('under'); m2.from_pydata(P, [], F); under = bpy.data.objects.new('under', m2); self.scene.collection.objects.link(under); under.parent = self.hips
        for i in (0, 1): self.lay_dense(under, ('scale', i), v['flare'][:, 0])
        bpy.ops.mesh.primitive_uv_sphere_add(segments=20, ring_count=12, radius=1); ribs = bpy.context.object; ribs.name = 'chest'; ribs.parent = self.chest; ribs.location = (-0.2, 0, 34 - WAIST[2]); ribs.scale = (8.4, 14.0, 7.6)
        bpy.ops.mesh.primitive_plane_add(size=900); floor = bpy.context.object; floor.name = 'floor'
        for o in (under, ribs, floor): o.modifiers.new('Collision', 'COLLISION'); o.collision.thickness_outer = 0.01; o.collision.cloth_friction = 1; o.display_type = 'WIRE'
        for kind, strength, size in (('TURBULENCE', 0.9, 1.1), ('WIND', 0.12, 0)):
            bpy.ops.object.effector_add(type=kind, location=(-4, 0, 1)); f = bpy.context.object; f.field.strength = strength; f.field.flow = 0.2
            if kind == 'TURBULENCE': f.field.size = size; f.field.noise = 2.0; self.lay_dense(f, ('location', 2), 1 + np.arange(n) / FPS * 0.8)
            else: f.rotation_euler = (0, -1.2, 0)
        g = ob.vertex_groups.new(name='pin'); g.add(list(range(nr)) + list(range(base, base + nc)), 1.0, 'REPLACE'); g.add(list(range(nr, 2 * nr)), 0.25, 'REPLACE'); g.add(list(range(base + nc, base + 2 * nc)), 0.45, 'REPLACE'); g.add(list(range(base + 2 * nc, base + 3 * nc)), 0.12, 'REPLACE')
        md = ob.modifiers.new('Cloth', 'CLOTH'); s = md.settings; s.vertex_group_mass = 'pin'
        for k, val in dict(quality=6, mass=0.22, air_damping=1.4, tension_stiffness=18, compression_stiffness=18, shear_stiffness=5, bending_stiffness=0.7, tension_damping=6, compression_damping=6, shear_damping=4, bending_damping=0.7, pin_stiffness=5).items(): setattr(s, k, val)
        s.effector_weights.gravity = 0.55; md.collision_settings.use_collision = True; md.collision_settings.distance_min = 0.008; md.collision_settings.collision_quality = 2
        off = self.simulate(ob, md, len(one)) - (one - WAIST)
        return off[:, :base].reshape(n, *robe.shape), off[:, base:].reshape(n, *cape.shape)

    def lay_dense_all(self, o, path, val):
        for i in range(3): self.lay_dense(o, (path, i), val[:, i])

    def warn(self, a, b): return ''.join('  %s arm %.2f at %.2f' % (s, x[a:b].max(), x[a:b].argmax() / FPS) for s, x in self.stretch.items() if x[a:b].max() > 1.08)


UP = dict(sc=(90, 82, -75, 0), c=(10.5, 15.5, 27))                                      # the scythe upright at his side
PALM = dict(on=OPEN, free=(13, -11, 30.5), palm=(0.75, 0.25, 0.45), pup=(-0.45, 0, 0.9), orb=1)
REST = dict(at=(0, 0, 3), hip=(0.02, 0, 0), chest=(0.05, 0, 0), head=(0.02, 0, 0), slide=-10, eG=(-0.6, 0.7, -1), eF=(-0.6, -0.7, -1), jaw=0.10, glow=0, whirl=0, flare=1, **UP, **PALM)
BOTH = dict(on=SHAFT, slide=-10, orb=0)


def clips(m):
    # --- Between attacks: afloat, the light turned over in his palm ---
    c = m.clip('Stand', 4.0, True)
    c(0.0, **REST); c(1.0, None, at=(0.5, 0.6, 4.2), hip=(0.05, 0.04, 0.02), chest=(0.03, 0.05, -0.02), head=(0.05, 0.16, 0.04), sc=(90, 80, -70, 0), c=(10.5, 15.8, 27.6), free=(13.5, -11, 30), palm=(0.75, 0.2, 0.35))
    c(2.0, None, at=(0, 0, 5.4), hip=(0.0, 0, 0), chest=(0.09, 0, 0), head=(-0.02, 0.05, 0), sc=(90, 83, -76, 0), c=(10.8, 15.4, 26.4), free=(12.5, -10, 32), jaw=0.16)
    c(3.0, None, at=(-0.5, -0.6, 4.2), hip=(0.04, -0.04, -0.02), chest=(0.02, -0.06, 0.02), head=(0.05, -0.18, -0.04), sc=(90, 85, -80, 0), c=(10.4, 15.2, 27.2), free=(13.2, -12, 31), palm=(0.72, 0.35, 0.5))

    # --- The sweep: he takes hold of the chain, hauls it taut (0.6) and hangs his whole weight back on it ---
    HELD = dict(on=CHAIN, palm=(0.82, -0.57, -0.05), eF=(-0.3, -1, -0.4), orb=0)
    TAUT = dict(HELD, at=(-5, 3, 1.5), hip=(-0.30, 0.10, 0.10), chest=(-0.22, -0.30, 0.05), head=(0.12, -0.50, 0.08), free=(15.5, -11.5, 27), sc=(140, 24, 60, 0), c=(-7, 20, 31), eG=(-0.7, 0.5, -0.8), jaw=0.45, flare=1.1, glow=0.6)
    c = m.clip('Haul', 0.8)
    c(0.0); c(0.14, None, at=(3, -2, 1), hip=(0.20, -0.15, -0.05), chest=(0.42, -0.45, -0.10), head=(0.15, -0.5, 0), free=(18, -14, 17), palm=(0.7, -0.5, -0.5), pup=(-0.3, 0.2, 0.9), orb=0, sc=(110, 60, -20, 0), c=(4, 19, 30))
    c(0.17, None, **dict(HELD, free=(17.5, -13.5, 16.5))); c(0.28, 'hit', at=(3, -2, 0), hip=(0.22, -0.15, -0.05), chest=(0.45, -0.35, -0.08), free=(20, -14, 13.5), sc=(100, 45, 10, 0), c=(6, 19, 29))
    c(0.42, None, **dict(TAUT, at=(-8, 4, 1), hip=(-0.42, 0.18, 0.14), chest=(-0.34, 0.05, 0.08), free=(12, -11, 32), sc=(155, 30, 70, 0))); c(0.60, None, **TAUT); c(0.80, None, **TAUT)
    c = m.clip('Taut', 1.2, True)
    c(0.0, **TAUT); c(0.35, None, at=(-6.5, 3.6, 1), hip=(-0.36, 0.14, 0.12), chest=(-0.28, -0.22, 0.06), free=(14.5, -11.2, 28), sc=(147, 27, 66, 0), jaw=0.6); c(0.60, None, at=(-5, 3, 1.8), sc=(138, 20, 58, 0), c=(-7, 20.5, 30))
    c(0.90, None, at=(-6, 3.3, 1.2), hip=(-0.34, 0.12, 0.08), chest=(-0.25, -0.26, 0.03), free=(14.8, -11.2, 27.6), sc=(144, 26, 63, 0)); c.shake(0.0, 1.2, 'free', (0.35, 0.35, 0.3), 0.07); c.shake(0.0, 1.2, 'chest', (0.012, 0.012, 0.01), 0.09)

    # --- Lines: a two-handed cut from his left, then the next volley's back the other way (0 and 1.4); the red lane shows 0.3 before each ---
    FORE = dict(BOTH, sc=(134, 20, -6, 13), c=(0, 4, 29), at=(-5, 3, 3.4), hip=(-0.10, 0.55, 0.06), chest=(-0.04, 0.55, 0.06), head=(0.05, 0.10, 0), eG=(-0.8, 0.8, 0.1), eF=(0.2, -0.6, -0.9), jaw=0.15)
    FOREHIT = dict(sc=(0, 1, 0, 15), c=(2.5, 1.5, 26), at=(5, 0, 1.6), hip=(0.16, 0, 0), chest=(0.26, -0.05, 0), head=(-0.10, 0, 0), eG=(0.2, 0.9, -0.5), eF=(0.2, -0.9, -0.5), jaw=0.75, glow=1)
    FOREEND = dict(sc=(-142, 14, 6, 13), c=(1, -3, 28), at=(4, -3, 2.6), hip=(0.14, -0.62, -0.06), chest=(0.16, -0.70, -0.08), head=(0.02, -0.12, 0), eG=(0.6, 0.5, -0.7), eF=(-0.8, -0.8, -0.2), jaw=0.3, glow=0.2)
    BACK = dict(BOTH, sc=(-136, 18, 180, 13), c=(1, -4, 29), at=(-5, -3, 3.4), hip=(-0.10, -0.58, -0.06), chest=(-0.02, -0.66, -0.06), head=(0.05, -0.10, 0), eG=(0.6, 0.6, -0.6), eF=(-0.8, -0.8, 0.0), jaw=0.15)
    BACKHIT = dict(FOREHIT, sc=(0, 1, 180, 15)); BACKEND = dict(sc=(140, 14, 174, 13), c=(1, 4, 28), at=(4, 3, 2.6), hip=(0.14, 0.60, 0.06), chest=(0.16, 0.60, 0.08), head=(0.02, 0.12, 0), eG=(-0.8, 0.8, -0.2), eF=(0.5, -0.5, -0.8), jaw=0.3, glow=0.2)
    c = m.clip('Lines', 2.8, True); SHOULDERED = lambda s: dict(sc=(-120 * s, 62, 90, 6), c=(3, -6 * s, 31), at=(-1, -1.5 * s, 4.6), hip=(0.02, -0.35 * s, 0), chest=(0.08, -0.30 * s, 0), head=(0.02, -0.02 * s, 0))
    for t0, hit, end, wind, s in ((0.0, FOREHIT, FOREEND, BACK, 1), (1.4, BACKHIT, BACKEND, FORE, -1)):
        c(t0, 'out', **BOTH, **hit); c(t0 + 0.27, None, **end); c(t0 + 0.62, None, **SHOULDERED(s)); c(t0 + 1.02, None, **wind); c(t0 + 1.27, 'fall', **dict(wind, at=tuple(W(*wind['at']) + (-2, 0, -0.6)), sc=tuple(W(*wind['sc']) + (-6 * s, 3, 0, 0)), glow=0.6))
        c.shake(t0 + 1.02, t0 + 1.27, 'c', (0.25, 0.25, 0.25), 0.05)

    # --- The cross: the scythe whirled over his hood, then its butt slammed on the floor and the cross bursts out (0) ---
    c = m.clip('Cross', 0.9, True); SLAM = dict(BOTH, slide=8, sc=(0, 88, 180, 0), c=(15, 6.5, 25), at=(3, 0, 0.6), hip=(0.24, 0, 0), chest=(0.26, 0.06, 0), head=(0.16, 0, 0), jaw=0.7, glow=1, eG=(0, 1, -0.4), eF=(0, -1, 0.1), flare=1.25)
    c(0.0, 'kick', **SLAM); c(0.05, None, at=(3.5, 0, -0.6), hip=(0.30, 0, 0), chest=(0.32, 0.06, 0), head=(0.24, 0, 0), flare=1.35)
    c(0.17, None, at=(2, 0, 2), sc=(0, 84, 186, 0), c=(14.5, 7, 27), hip=(0.12, 0, 0), chest=(0.16, 0.05, 0), head=(0.02, 0, 0), jaw=0.3, glow=0.4, flare=1.1)
    c(0.28, None, on=OPEN, free=(11, -15, 33), palm=(0.5, -0.5, 0.7), pup=(-0.6, 0.3, 0.6), sc=(-50, 30, 330, 2), c=(9, 9, 46), at=(0, 0, 4.5), hip=(0, 0.1, 0), chest=(-0.06, 0.15, 0), eG=(0, 1, 0.2), flare=1)
    c(0.40, 'line', sc=(-165, 8, 360, 2), c=(4, 9, 54), free=(9, -19, 34), chest=(-0.12, 0.2, -0.05), head=(-0.08, 0, 0)); c(0.58, 'line', sc=(-345, 8, 360, 2), c=(4, 9, 56), at=(-1, 0, 6.5), free=(8, -20, 35), hip=(-0.04, -0.1, 0), chest=(-0.14, -0.1, 0.05), flare=0.92)
    c(0.70, None, sc=(-360, 60, 470, 0), c=(11, 8, 47), free=(13, -6, 44), palm=(0.3, 0.7, 0.6), at=(-1, 0, 7.5), chest=(-0.14, 0, 0), head=(-0.12, 0, 0), jaw=0.2)
    c(0.71, None, on=SHAFT, slide=8); c(0.78, 'hit', sc=(-360, 86, 540, 0), c=(13, 6.5, 42), at=(-1, 0, 8.5), hip=(-0.08, 0, 0), chest=(-0.18, 0.05, 0), head=(-0.14, 0, 0), eG=(0, 1, 0.2), eF=(0, -1, 0.3), flare=0.88)
    c(0.899, None, **dict(SLAM, sc=(-360, 88, 540, 0)))

    # --- The spiral: the scythe held out along one of its three streams, the light along another, turning with them ---
    SPUN = dict(on=OPEN, sc=(60, 4, 180, 8), c=(4, 12, 33), free=(12.5, -23, 35), palm=(0.5, -0.86, 0.12), pup=(-0.1, 0, 1), at=(0, 0, 6), hip=(0.02, 0, 0), chest=(-0.06, 0, 0), head=(-0.10, 0, 0), eG=(-0.7, 0.3, -0.8), eF=(-0.7, -0.3, -0.8), orb=1.5, jaw=0.5, glow=0.8, flare=1.35)
    c = m.clip('Unfold', 0.5)
    c(0.0); c(0.16, None, at=(1, 0, 0.6), hip=(0.14, -0.3, 0), chest=(0.30, -0.4, 0), head=(0.12, 0, 0), sc=(10, 40, 120, 2), c=(10, 4, 30), free=(13, 3, 28), palm=(0.4, 0.8, 0.3), eG=(0, 1, -0.4), jaw=0.05, flare=0.8, orb=0.6); c(0.38, None, **dict(SPUN, at=(0, 0, 7.5), chest=(-0.2, 0, 0))); c(0.5, None, **SPUN)
    c = m.clip('Spiral', 2.4, True, spin=5.0); c(0.0, **SPUN)
    for i in range(6): a = 2 * pi * i / 6; c(2.4 * i / 6, None, hip=(0.07 * math.cos(a), 0, 0.07 * math.sin(a)), chest=(-0.06 - 0.08 * math.cos(a), 0, -0.10 * math.sin(a)), at=(0, 0, 6 + 1.3 * math.cos(2 * a)), head=(-0.10 + 0.04 * math.cos(a), 0, 0.06 * math.sin(a)), sc=(60, 4 + 6 * math.sin(a), 180, 8), free=(12.5, -23, 35 - 2.4 * math.sin(a)))

    # --- The crossfire: the light swells in his palm, is drawn back over his shoulder and hurled (0) ---
    c = m.clip('Hurl', 1.2, True)
    c(0.0, 'kick', on=OPEN, free=(24, -6, 37), palm=(1, 0.1, -0.1), pup=(0.1, 0, 1), orb=0, at=(5, 0, 2.4), hip=(0.16, 0.25, 0), chest=(0.26, 0.45, 0), head=(-0.12, 0.05, 0), sc=(150, 62, -40, 0), c=(-3, 19, 28), eG=(-0.7, 0.6, -0.8), eF=(-0.1, -1, -0.2), jaw=0.75, glow=1)
    c(0.12, None, free=(19, 8, 21), palm=(0.6, 0.7, -0.5), pup=(0.6, -0.3, 0.6), at=(6, 0, 1.4), hip=(0.22, 0.40, 0.05), chest=(0.42, 0.60, 0.06), head=(-0.10, -0.12, 0), sc=(158, 54, -40, 0), c=(-5, 18.5, 27)); c(0.30, None, free=(15, 6, 21), at=(3, 0, 2.4), chest=(0.30, 0.42, 0.04), jaw=0.4, glow=0.3)
    c(0.42, 'over', orb=0); c(0.55, None, free=(14, -7, 27), palm=(0.7, 0.35, 0.3), pup=(-0.3, 0, 0.95), orb=0.7, at=(0, 0, 4), hip=(0.05, 0, 0), chest=(0.14, 0.0, 0), head=(0.14, -0.10, 0), sc=(100, 78, -70, 0), c=(9, 16, 28), eF=(-0.6, -0.7, -1))
    c(0.72, None, free=(13, -9, 32), orb=1.3, at=(0, 0, 4.6), head=(0.08, -0.12, 0)); c(1.00, None, free=(-7, -21, 47), palm=(-0.35, -0.2, 0.9), pup=(-0.9, 0, -0.35), orb=1.9, at=(-5, 0, 4), hip=(-0.14, -0.35, 0), chest=(-0.20, -0.70, 0.10), head=(-0.02, 0.10, 0), sc=(30, 60, -90, 0), c=(16, 13, 31), eF=(-0.3, -1, 0.1), eG=(0, 1, -0.4), jaw=0.2, glow=0.7)
    c(1.08, 'hit', free=(-9, -20, 48), orb=2.0, at=(-6, 0, 3.6), chest=(-0.24, -0.78, 0.10)); c.shake(0.95, 1.08, 'free', 0.3, 0.05)

    # --- The reap: down low with the scythe drawn right back, a dash flat over the floor, and through (0.12); the next one back the other way ---
    COILED = dict(BOTH, sc=(158, 14, -4, 13), c=(-2, 6, 24), at=(-8, 4, -1), hip=(0.10, 0.62, 0.10), chest=(0.42, 0.62, 0.14), head=(-0.16, 0.06, 0), eG=(-0.8, 0.8, 0.2), eF=(0.2, -0.5, -0.9), jaw=0.05, glow=1, flare=1.15)
    COILED2 = dict(BOTH, sc=(-158, 14, 180, 9), c=(1, -5, 24), at=(-8, -4, -1), hip=(0.10, -0.62, -0.10), chest=(0.42, -0.66, -0.14), head=(-0.16, -0.06, 0), eG=(0.5, 0.6, -0.7), eF=(-0.8, -0.8, 0.2), jaw=0.05, glow=1, flare=1.15)
    fast = lambda t: 440.0
    for mark, dash, cut, coil, hit, end, s in (('Mark', 'Dash', 'Reap', COILED, FOREHIT, FOREEND, 1), ('MarkBack', 'DashBack', 'ReapBack', COILED2, BACKHIT, BACKEND, -1)):
        FLAT = dict(coil, at=(4, 0, 4), hip=(1.02, 0.12 * s, 0), chest=(0.10, 0.62 * s, 0), head=(-0.18, 0, 0), sc=(150 * s, 10, -4 if s > 0 else 184, 13 if s > 0 else 9), c=(6, 7 * s, 20), jaw=0.6, flare=0.75)
        c = m.clip(mark, 0.6)
        if s < 0: c(0.0, None, **BOTH, **dict(FOREEND, at=(1, -2, 3), hip=(0.05, -0.5, 0), chest=(0.12, -0.55, 0)))
        c(0.20, None, **BOTH, sc=(100 * s, 48, 40 if s > 0 else 140, 9), c=(3, 5 * s, 32), at=(-1, 2 * s, 6), hip=(-0.08, 0.35 * s, 0), chest=(-0.08, 0.35 * s, 0), head=(-0.05, 0, 0), jaw=0.3, eG=coil['eG'], eF=coil['eF'], glow=0.5)
        c(0.42, None, **coil); c(0.56, 'hit', **dict(coil, at=(-10, 4 * s, -1.6), sc=tuple(W(*coil['sc']) + (5 * s, 2, 0, 0)))); c(0.60, None, **dict(coil, at=(-7, 3 * s, 0), hip=(0.40, 0.5 * s, 0)))
        c.shake(0.36, 0.58, 'c', (0.35, 0.35, 0.3), 0.05); c.shake(0.36, 0.58, 'at', (0.3, 0.3, 0.1), 0.05)
        c = m.clip(dash, 0.4, True, run=fast); c(0.0, **FLAT); c(0.10, None, at=(4, 0.4, 4.6), sc=tuple(W(*FLAT['sc']) + (3, 1.5, 0, 0))); c(0.20, None, at=(4, 0, 3.6), hip=(0.98, 0.10 * s, 0.03)); c(0.30, None, at=(4, -0.4, 4.4), sc=tuple(W(*FLAT['sc']) + (-3, -1.5, 0, 0)))
        c = m.clip(cut, 0.75, run=lambda t: 440.0 if t < 0.12 else 440.0 * max(0.0, 1 - (t - 0.12) / 0.05))
        c(0.0, 'fall', **FLAT); c(0.12, 'out', **dict(hit, at=(8, 0, 1), hip=(0.45, 0, 0), chest=(0.42, 0, 0), sc=(0, -4, hit['sc'][2], 16), c=(4, 0, 22), jaw=0.95), **BOTH, flare=1.1)
        c(0.34, None, **dict(end, at=(9, -4 * s, 1.6), hip=(0.10, -0.85 * s, -0.08 * s), chest=(0.30, -0.78 * s, -0.10 * s), sc=(-176 * s, 22, end['sc'][2], 13), c=(0, -5 * s, 28), jaw=0.6, glow=0.8), flare=1.3)
        c(0.75, None, **dict(end, at=(1, -2 * s, 3), hip=(0.05, -0.5 * s, 0), chest=(0.12, -0.55 * s, 0)), flare=1)

    # --- Drawn into each other (1.6 s), and flung apart again (1.3 s) ---
    c = m.clip('Fuse', 1.6); c(0.0)
    c(0.30, None, at=(3, 0, 4), hip=(0.30, 0, 0), chest=(0.18, -0.2, 0), head=(-0.20, 0, 0), free=(23, -8, 37), palm=(1, 0.15, 0.1), pup=(-0.2, 0, 1), orb=1.4, sc=(100, 60, -60, 0), c=(4, 19, 33), eF=(-0.2, -1, -0.4), jaw=0.5)
    c(0.70, None, at=(0, 0, 5), hip=(0.52, 0, 0.06), chest=(0.10, -0.25, 0), free=(24.5, -6, 40), sc=(112, 48, -40, 0), c=(0, 21, 35), jaw=0.7, glow=0.5, flare=0.85); c(0.95, None, at=(1, 1, 5.6), hip=(0.56, 0, -0.06), free=(24, -7, 38.5))
    c(1.25, None, at=(3, 0, 6), hip=(0.62, 0, 0), chest=(0.05, 0, 0), head=(-0.24, 0, 0), free=(24, -3, 42), palm=(0.9, 0.2, 0.4), orb=2.0, sc=(60, 55, -90, 0), c=(9, 15, 42), eG=(0, 1, 0), jaw=0.9, glow=1, flare=0.7); c(1.6, None, at=(8, 0, 6), hip=(0.45, 0, 0), chest=(0.20, 0.1, 0), free=(20, 2, 42), sc=(0, 72, -90, 0), c=(16, 6, 45), orb=2.4)
    c.shake(0.7, 1.6, 'at', (0.35, 0.35, 0.3), 0.06)
    c = m.clip('Flung', 1.3, run=lambda t: -470.0 * min(1.0, max(0.0, (0.46 - t) / 0.12)))
    THROWN = dict(at=(-4, 0, 7), hip=(-0.95, 0.05, 0.10), chest=(0.55, 0.0, -0.10), head=(0.30, 0.1, 0.1), free=(17, -17, 32), palm=(0.9, -0.2, 0.1), pup=(-0.2, 0, 1), orb=0, sc=(35, 30, -60, 0), c=(18, 18, 33), eG=(-0.2, 1, -0.3), eF=(-0.2, -1, -0.3), jaw=0.95, glow=1, flare=0.75)
    c(0.0, **THROWN); c(0.20, None, at=(-4, 1, 8), hip=(-1.05, -0.05, -0.08), free=(15.5, -16, 36), c=(14, 17, 35)); c(0.40, None, hip=(-0.80, 0, 0), chest=(0.50, 0.1, 0), at=(-3, 0, 5), jaw=0.6)
    c(0.56, None, at=(-4, 0, -1.5), hip=(0.28, 0.20, 0), chest=(0.42, 0.10, 0), head=(0.24, 0, 0), free=(15, -18, 17), palm=(0.4, -0.3, -0.85), pup=(0.9, 0, 0.3), sc=(80, 50, -60, 0), c=(9, 20, 24), flare=1.3, jaw=0.3)
    c(0.80, None, at=(0, 0, 3), hip=(0.02, 0, 0), chest=(0.10, 0.1, 0), head=(0.0, 0, 0), sc=(90, 88, -160, 0), c=(11, 16, 31), free=(12, -13, 25), palm=(0.6, 0.2, 0.2), pup=(-0.2, 0, 1), flare=1.05); c(1.0, None, sc=(90, 80, -75, 0), c=(11, 16, 26), orb=0.4, chest=(-0.02, 0, 0), head=(-0.06, 0, 0)); c(1.3, None, **REST)

    dual(m)


def dual(m):
    """The Dual Reaper's: each half of it does the same, back to back with the other."""
    # out of the light folded in, flung wide, drawn up under the ring with both scythes, and down as the floor blows (2.0)
    c = m.clip('Unfurl', 2.9); FOLDED = dict(at=(0, 0, 1), hip=(0.05, 0, 0), chest=(0.52, 0, 0), head=(0.50, 0, 0), on=OPEN, free=(9, 6, 34), palm=(0.1, 0.9, 0.5), pup=(-1, 0, 0), orb=0, sc=(90, 70, 0, 0), c=(11, 2, 32), eG=(0.2, 1, -0.6), eF=(0.2, -1, -0.6), jaw=0.05, flare=0.6)
    c(0.0, **FOLDED); c(0.16, 'kick', **FOLDED); c(0.42, None, at=(1, 0, 6), hip=(-0.02, 0, 0), chest=(-0.26, 0.05, 0), head=(-0.32, 0, 0), free=(5, -27, 45), palm=(0.2, -0.7, 0.6), pup=(0.6, 0, 0.6), sc=(75, 30, -90, 5), c=(3, 17, 40), eG=(-0.4, 0.5, -0.6), eF=(-0.4, -0.5, -0.6), jaw=0.95, glow=1, flare=1.4, orb=0.6)
    c(0.80, None, at=(1, 0, 5), chest=(-0.20, 0, 0), free=(6, -26, 42), sc=(78, 26, -90, 5), c=(3, 17, 38), jaw=0.8, orb=1, flare=1.2); c(1.15, None, at=(1, 0, 2), hip=(0.05, 0, 0), chest=(0.10, 0, 0), head=(0.05, 0, 0), free=(14, -9, 33), palm=(0.7, 0.3, 0.4), pup=(-0.4, 0, 0.9), sc=(60, 60, -120, 0), c=(14, 11, 32), jaw=0.3, flare=1.05)
    c(1.30, None, on=SHAFT, slide=8, orb=0); c(1.78, None, at=(0, 0, 10), hip=(-0.05, 0, 0), chest=(-0.24, 0, 0), head=(-0.30, 0, 0), sc=(0, 86, -180, 0), c=(13.5, 6.5, 47), eG=(0, 1, 0.2), eF=(0, -1, 0.3), jaw=0.5, glow=1, flare=0.85); c(1.90, 'hit', at=(0, 0, 11.5), c=(13, 6.5, 48.5), chest=(-0.28, 0, 0)); c.shake(1.5, 1.92, 'c', 0.35, 0.05)
    c(2.0, 'kick', at=(3, 0, 0), hip=(0.16, 0, 0), chest=(0.34, 0.05, 0), head=(0.10, 0, 0), sc=(0, 88, -180, 0), c=(16, 6.5, 25), eF=(0, -1, 0.1), jaw=0.95, flare=1.45); c(2.08, None, at=(3, 0, -1), chest=(0.40, 0.05, 0), head=(0.20, 0, 0)); c(2.45, None, at=(1, 0, 2), chest=(0.18, 0.05, 0), hip=(0.05, 0, 0), head=(0, 0, 0), c=(14.5, 7.5, 27), jaw=0.3, glow=0.3, flare=1.1)
    c(2.50, None, on=OPEN, free=(16, -1, 32)); c(2.9, None, **REST)

    # the lasers: the light gathered low between his hands' reach, brought up, and thrust out as the beam fires (1.0); then held against it
    BEAM = dict(on=OPEN, free=(23.5, -5, 32), palm=(0.35, 0.1, 0.95), pup=(1, 0, -0.3), orb=1.7, at=(-1.5, 0, 2), hip=(-0.05, 0.05, 0), chest=(0.16, 0.30, 0), head=(-0.04, -0.05, 0), sc=(105, 58, -70, 0), c=(-1, 20, 29), eG=(-0.7, 0.6, -0.8), eF=(-0.2, -1, -0.5), jaw=0.55, glow=1, flare=1.15)
    GATHER = dict(free=(9, -17, 24), palm=(0.4, -0.2, 0.7), pup=(-0.4, 0, 0.9), orb=0.7, at=(-2, 0, 1.4), hip=(0.02, -0.10, 0), chest=(0.10, -0.50, 0.08), head=(0.02, 0.05, 0), sc=(80, 70, -80, 0), c=(9, 17, 29), eF=(-0.7, -0.8, -0.5), jaw=0.15, glow=0.4)
    c = m.clip('Warm', 1.0); c(0.0); c(0.40, None, **GATHER); c(0.82, 'hit', **dict(GATHER, free=(4, -19, 27), palm=(0.2, -0.2, 0.9), pup=(-0.6, 0, 0.8), orb=2.0, chest=(0.04, -0.68, 0.10), at=(-3, 0, 1), glow=0.8, jaw=0.2)); c.shake(0.55, 0.95, 'free', 0.4, 0.05); c(0.99, 'kick', **BEAM); c(1.0, None, **BEAM)
    c = m.clip('Beam', 1.6, True)
    c(0.0, **BEAM); c(0.4, None, at=(-2.6, 0.4, 1.6), chest=(0.12, 0.27, 0.02), free=(22.6, -5.2, 31.4), c=(-1.5, 20.4, 29.6), sc=(107, 56, -70, 0)); c(0.8, None, at=(-1.4, 0, 2.6), chest=(0.18, 0.30, 0), head=(0, -0.05, 0.03)); c(1.2, None, at=(-2.4, -0.4, 1.8), chest=(0.13, 0.33, -0.02), free=(22.8, -4.8, 32.6))
    c.shake(0, 1.6, 'free', (0.45, 0.45, 0.4), 0.05); c.shake(0, 1.6, 'chest', (0.014, 0.014, 0.01), 0.06); c.shake(0, 1.6, 'orb', 0.18, 0.05)

    # the pull: his arms thrown wide, hauling it all in to him, tighter and tighter; then it all goes out again (Blast: a clip into the next lasers)
    c = m.clip('Suck', 2.0); WIDE = dict(on=OPEN, free=(10, -26, 42), palm=(0.7, -0.4, 0.4), pup=(0.5, 0.5, 0.4), orb=0.4, at=(1, 0, 4), hip=(0, 0, 0), chest=(-0.20, 0, 0), head=(-0.34, 0, 0), sc=(70, 40, -90, 0), c=(8, 24, 40), eG=(-0.5, 0.4, -0.7), eF=(-0.5, -0.4, -0.7), jaw=0.9, glow=0.6, flare=1.2)
    c(0.0); c(0.30, None, **WIDE)
    for i, t in enumerate((0.60, 0.95, 1.30, 1.65)):  # (hauled in, hand over hand)
        k = (i + 1) / 4; pull = i % 2 == 0; c(t, None, free=(12 + 3 * k, -23 + 13 * k + (2 if pull else -3), 38 - 7 * k), palm=(0.6, 0.1 + 0.1 * k, 0.4 + 0.3 * k), pup=(0.2 + 0.1 * k, 0.5 + 0.4 * k, 0.4 - 0.4 * k), c=(9 + 3 * k, 22 - 9 * k + (2 if pull else -2), 38 - 5 * k), sc=(70 + 10 * k, 45 + 28 * k, -90, 0), chest=(-0.12 + 0.48 * k, 0.10 * (1 if pull else -1), 0), head=(-0.30 + 0.42 * k, 0, 0), at=(1 - k, 0, 4 - 3.4 * k), orb=0.5 + 1.8 * k, flare=1.15 - 0.45 * k, glow=0.6 + 0.4 * k, jaw=0.9 - 0.7 * k)
    c(1.90, None, at=(-1, 0, 0), chest=(0.40, 0, 0), head=(0.20, 0, 0), orb=2.8); c.shake(0.9, 1.98, 'at', (0.5, 0.5, 0.25), 0.05); c.shake(0.9, 1.98, 'free', 0.4, 0.045)
    c = m.clip('Blast', 1.0); c(0.0, 'kick', at=(-1, 0, 0), chest=(0.40, 0, 0), head=(0.20, 0, 0), free=(15, -10, 31), palm=(0.6, 0.2, 0.7), pup=(0.3, 0.9, 0), orb=2.8, c=(12, 11, 33), sc=(80, 73, -90, 0), jaw=0.2, glow=1, flare=0.7)
    c(0.09, None, **dict(WIDE, at=(2, 0, 8), chest=(-0.34, 0, 0), head=(-0.42, 0, 0), free=(4, -28, 44), c=(3, 25, 42), jaw=1.0, orb=0, glow=1, flare=1.5)); c(0.28, None, at=(1, 0, 5), chest=(-0.24, 0, 0), free=(5, -27, 41), flare=1.25)
    c(0.58, None, **GATHER, flare=1); c(0.84, 'hit', **dict(GATHER, free=(4, -19, 27), palm=(0.2, -0.2, 0.9), pup=(-0.6, 0, 0.8), orb=2.0, chest=(0.04, -0.68, 0.10), glow=0.8)); c(0.99, 'kick', **BEAM); c(1.0, None, **BEAM)

    # the chase: both cut out to their own side at once, the whole of it wheeling round with the blow (0), and back again (1.1)
    c = m.clip('Chase', 2.2, True); BODY = dict(on=SHAFT, slide=-10, orb=0, at=(1, 0, 4), hip=(0.06, 0, 0))
    CUT = [dict(sc=(90, 1, 0, 16), c=(1, 9, 27), chest=(0.16, 0.42, 0.08), head=(0.0, 0.45, 0), whirl=0.0, jaw=0.8, glow=1), dict(sc=(22, 10, 4, 14), c=(3, 6, 28), chest=(0.18, -0.20, 0), head=(0.02, 0.15, 0), whirl=-0.62, jaw=0.35, glow=0.2), dict(sc=(16, 16, 180, 14), c=(3, 5, 30), chest=(0.04, -0.34, 0), head=(0, 0.25, 0), whirl=-0.70, jaw=0.15, glow=0.6),
           dict(sc=(90, 1, 180, 16), c=(1, 9, 27), chest=(0.16, 0.42, 0.08), head=(0.0, 0.45, 0), whirl=0.0, jaw=0.8, glow=1), dict(sc=(150, 10, 176, 14), c=(1, 9, 28), chest=(0.06, 0.85, 0.06), head=(0.02, 0.35, 0), whirl=0.62, jaw=0.35, glow=0.2), dict(sc=(154, 18, 0, 14), c=(0, 9, 30), chest=(-0.04, 0.88, 0.04), head=(0, 0.25, 0), whirl=0.70, jaw=0.15, glow=0.6)]
    for t0, (hit, end, wind), s in ((0.0, CUT[:3], 1), (1.1, CUT[3:], -1)):
        c(t0, 'out', **BODY, **hit, eG=(-0.2, 0.7, -0.7), eF=(0.5, -0.6, -0.7)); c(t0 + 0.24, None, **end); c(t0 + 0.50, None, sc=(50 if s > 0 else 125, 56, 90, 8), c=(5, 9, 31), whirl=end['whirl'] * 0.8, at=(0, 0, 5)); c(t0 + 0.82, None, **wind, at=(0, 0, 3.6)); c(t0 + 0.97, 'fall', **dict(wind, sc=tuple(W(*wind['sc']) + (-6 * s, 2, 0, 0)), whirl=wind['whirl'] * 1.12), at=(0, 0, 3.2))

    # the hole: down it goes, catches itself on both hands' shafts, heaves at it under its shield; the shield breaks and it hangs there open; out again
    c = m.clip('FallIn', 0.7); BRACE = dict(on=SHAFT, slide=9, sc=(0, 84, -170, 0), c=(14.5, 6.5, 27), at=(0, 0, -7), hip=(0.02, 0, 0), chest=(0.30, 0, 0), head=(0.02, 0, 0), eG=(0, 1, -0.2), eF=(0, -1, 0.2), orb=0, jaw=0.35, glow=0.4, flare=1.2)
    c(0.0, 'fall'); c(0.13, 'kick', at=(2, 0, -6), chest=(-0.18, 0.1, 0.1), head=(-0.30, 0.1, 0.1), free=(6, -26, 48), palm=(0.1, -0.5, 0.8), pup=(0.8, 0, 0.3), c=(5, 21, 45), sc=(60, 60, -90, 0), jaw=1, orb=0, eF=(-0.4, -0.5, -0.6), flare=0.8); c(0.24, None, at=(0, 0, -11), chest=(0.30, 0, 0), head=(0.25, 0, 0), free=(17, -12, 28), c=(14, 8, 34), flare=1.3)
    c(0.34, None, on=SHAFT, slide=9); c(0.42, None, **dict(BRACE, at=(0, 0, -9), chest=(0.44, 0, 0), head=(0.2, 0, 0))); c(0.7, None, **BRACE)
    c = m.clip('Braced', 1.4, True); c(0.0, **BRACE); c(0.30, None, at=(0, 0, -8.5), chest=(0.42, 0.04, 0.04), head=(0.14, 0.10, 0), c=(14.5, 6.5, 25.5), jaw=0.2); c(0.62, None, at=(0, 0, -4.5), chest=(0.14, -0.04, -0.04), head=(-0.18, -0.10, 0), c=(14.5, 6.5, 29), jaw=0.8, glow=0.9); c(0.86, None, at=(0, 0, -5), chest=(0.16, -0.02, 0.03), jaw=0.7)
    c(1.08, 'fall', at=(0, 0, -7)); c.shake(0.40, 0.95, 'at', (0.5, 0.5, 0.3), 0.05); c.shake(0.4, 0.95, 'chest', 0.02, 0.06)
    c = m.clip('Broken', 0.8); HUNG = dict(on=OPEN, free=(15, -11, 12), palm=(0.7, -0.1, -0.7), pup=(-0.6, 0, -0.6), orb=0, sc=(70, 40, -90, 0), c=(16, 13, 17), at=(1, 0, -8), hip=(0.05, 0, 0), chest=(0.62, 0.05, 0.04), head=(0.62, 0.05, 0.10), eG=(-0.2, 1, -0.3), eF=(-0.2, -1, -0.3), jaw=0.5, glow=0, flare=1.25)
    c(0.0, 'kick', **dict(BRACE, on=OPEN, free=(14, 4, 33), palm=(0, 0.6, 0.6), pup=(-1, 0, 0))); c(0.12, None, on=OPEN, at=(-1, 0, -5), chest=(-0.32, 0.15, 0.10), head=(-0.50, 0.2, 0.15), free=(4, -27, 42), palm=(0.1, -0.7, 0.6), pup=(0.7, 0, 0.5), sc=(80, 45, -60, 0), c=(4, 25, 38), jaw=1, glow=1, eF=(-0.4, -0.5, -0.7), flare=0.9); c(0.30, 'fall', at=(-1, 0, -5.5), chest=(-0.26, 0.1, 0.1)); c(0.52, None, **dict(HUNG, at=(1, 0, -9.5), chest=(0.72, 0.05, 0.05))); c(0.8, None, **HUNG)
    c = m.clip('Hung', 2.4, True); c(0.0, **HUNG); c(0.6, None, chest=(0.56, 0.08, 0.07), head=(0.52, 0.16, 0.16), at=(1, 0.8, -7.4), jaw=0.65); c(1.2, None, chest=(0.64, 0.0, 0.0), head=(0.66, 0, 0), at=(1, 0, -8.2), jaw=0.45); c(1.8, None, chest=(0.55, -0.06, -0.06), head=(0.54, -0.14, -0.12), at=(1, -0.8, -7.4), jaw=0.6, free=(15, -11.5, 13))
    c = m.clip('Leap', 1.0); c(0.0, 'kick', **HUNG); c(0.07, None, on=OPEN, at=(0, 0, 8), hip=(-0.05, 0, 0), chest=(-0.20, 0, 0), head=(-0.30, 0, 0), free=(8, -22, 26), palm=(0.3, -0.6, -0.6), pup=(0.3, 0.3, 0.8), sc=(80, 20, 90, 0), c=(6, 24, 27), jaw=1, glow=1, flare=0.7); c(0.45, None, at=(0, 0, 38), chest=(-0.12, 0, 0), free=(6, -24, 42), palm=(0.2, -0.7, 0.6), sc=(75, 50, -90, 0), c=(4, 23, 42), flare=0.8, jaw=0.6)
    c(0.62, None, at=(0, 0, 37), free=(13, -5, 47), palm=(0.3, 0.7, 0.6), sc=(10, 80, -150, 0), c=(14, 7, 44)); c(0.64, None, on=SHAFT, slide=9); c(0.80, 'fall', at=(0, 0, 28), hip=(0, 0, 0), chest=(-0.16, 0, 0), sc=(0, 86, -180, 0), c=(13.5, 6.5, 46), head=(0, 0, 0), eG=(0, 1, 0.2), eF=(0, -1, 0.3), jaw=0.3); c(1.0, None, at=(1, 0, -1), hip=(0.12, 0, 0), chest=(0.42, 0, 0), head=(0.20, 0, 0), sc=(0, 88, -180, 0), c=(16, 6.5, 26), flare=1.5, jaw=0.9)

    # tearing in two (1.2 s): each strains to be off, the seam holding them back, and gives
    c = m.clip('Crack', 1.2); c(0.0)
    c(0.25, None, at=(1, 0, 2), hip=(0.05, 0.05, 0), chest=(0.20, 0.10, 0.05), head=(0.25, 0.2, 0.1), free=(12, -21, 32), palm=(0.5, -0.6, 0.4), pup=(0.3, 0, 0.9), orb=0.3, sc=(80, 60, -70, 0), c=(8, 22, 32), jaw=0.5, glow=0.6); c(0.45, None, at=(-1, 0, 2.6), chest=(-0.20, -0.10, -0.05), head=(-0.35, -0.2, -0.1), free=(7, -26, 40), c=(4, 25, 38), jaw=0.9)
    c(0.75, None, at=(4, 0, 2), hip=(0.28, 0, 0), chest=(0.34, 0.08, 0.08), head=(-0.20, 0.1, 0.1), free=(22, -14, 34), palm=(0.9, -0.2, 0.1), sc=(50, 40, -80, 0), c=(16, 17, 32), orb=0, jaw=1, glow=1, eG=(-0.2, 1, -0.3), eF=(-0.2, -1, -0.3)); c(1.05, None, at=(6, 0, 2.4), hip=(0.36, 0, 0), chest=(0.36, -0.08, -0.08), head=(-0.26, -0.1, -0.1), free=(24, -12, 37), c=(18, 16, 34)); c(1.2, None, at=(9, 0, 4), hip=(0.45, 0, 0), chest=(0.30, 0, 0))
    c.shake(0.15, 1.2, 'at', (0.8, 0.8, 0.4), 0.045); c.shake(0.15, 1.2, 'chest', (0.03, 0.04, 0.03), 0.06); c.shake(0.15, 1.2, 'free', 0.5, 0.05)
    shows(m)


def shows(m):
    """How one comes (2.8 s: bowed over his scythe as he rises, 1.15 and 1.6 it goes round over his head, planted at 2.2) and how he goes (3 s: struck, on his knees at 0.9, held up as the souls leave
    him from 1.3, nothing in the robe at 2.15); BossShow.cs."""
    BRACE = dict(on=SHAFT, slide=9, sc=(0, 84, -170, 0), c=(14.5, 6.5, 27), at=(0, 0, -7), hip=(0.02, 0, 0), chest=(0.30, 0, 0), head=(0.02, 0, 0), eG=(0, 1, -0.2), eF=(0, -1, 0.2), orb=0, jaw=0.35, glow=0.4, flare=1.2)
    c = m.clip('Spawn', 2.8); BOWED = dict(BRACE, at=(0, 0, 2), chest=(0.34, 0, 0), head=(0.62, 0, 0), glow=0, jaw=0.05, flare=0.8, c=(14, 6.5, 31))
    c(0.0, **BOWED); c(0.55, None, at=(0, 0, 4), head=(0.52, 0.05, 0.05)); c(0.86, None, on=OPEN); c(0.98, None, at=(0, 0, 3), sc=BOWED['sc'], c=BOWED['c'], chest=(0.20, 0, 0), head=(0.10, 0, 0), glow=0.8, jaw=0.4)                     # (his eyes light)
    WIDE = dict(on=OPEN, free=(5, -27, 40), palm=(0.2, -0.7, 0.6), pup=(0.7, 0, 0.5), eF=(-0.4, -0.5, -0.7), eG=(-0.3, 0.6, -0.4), orb=0.8)
    c(1.15, None, **WIDE, sc=(60, 26, -20, 0), c=(7, 18, 45), chest=(-0.05, 0.25, 0), head=(0, 0, 0), at=(0, 0, 7), flare=1.1); c(1.36, 'line', sc=(250, 12, 0, 0), c=(3, 15, 52), chest=(-0.10, -0.15, 0)); c(1.60, 'line', sc=(450, 22, 0, 0), c=(6, 18, 48), chest=(-0.06, 0.2, 0), at=(0, 0, 9))
    c(1.80, 'line', sc=(640, 12, 0, 0), c=(3, 14, 53), chest=(-0.12, -0.2, 0)); c(1.97, None, sc=(735, 66, -170, 0), c=(11, 7, 48), chest=(-0.22, 0, 0), head=(-0.18, 0, 0), at=(-1, 0, 13), free=(11, -6, 46), palm=(0, 0.7, 0.6), jaw=0.8); c(1.99, None, on=SHAFT, slide=9, orb=0)
    c(2.10, 'hit', at=(-1, 0, 15), sc=(720, 84, -170, 0), c=(13, 6.5, 50)); c(2.20, 'fall', **dict(BRACE, sc=(720, 86, -170, 0), at=(1, 0, -5), chest=(0.46, 0, 0), head=(0.10, 0, 0), jaw=1, glow=1, flare=1.55, c=(15, 6.5, 25)))
    c(2.28, None, at=(1, 0, -8), chest=(0.52, 0, 0)); c(2.52, None, at=(0, 0, 0), chest=(0.08, 0, 0), head=(-0.22, 0, 0), c=(14, 7, 30), flare=0.9, jaw=0.9); c(2.80, None, at=(0, 0, 2), chest=(0.04, 0, 0), head=(-0.10, 0, 0), jaw=0.4)

    c = m.clip('Death', 3.0); KNELT = dict(on=SHAFT, slide=9, sc=(8, 80, -160, 0), c=(15, 7, 21), at=(0, 0, -12), hip=(0.12, 0, 0), chest=(0.55, 0.04, 0.04), head=(0.50, 0.05, 0.08), eG=(0, 1, -0.2), eF=(0, -1, 0.2), orb=0, jaw=0.3, glow=0.2, flare=1.45)
    c(0.0, 'kick', on=OPEN, orb=0); c(0.10, None, at=(-8, 1, 6), hip=(-0.22, 0.1, 0), chest=(-0.42, 0.25, 0.15), head=(-0.55, 0.3, 0.2), free=(0, -27, 44), palm=(0.1, -0.6, 0.7), pup=(0.8, 0, 0.3), sc=(110, 40, -40, 0), c=(-1, 23, 42), jaw=1, glow=1, eF=(-0.4, -0.5, -0.7), flare=0.8); c.shake(0.05, 0.35, 'at', (0.8, 0.8, 0.4), 0.05)
    c(0.42, None, at=(-5, -2, 1), hip=(0.18, -0.05, 0.1), chest=(0.30, -0.2, -0.1), head=(0.35, -0.2, -0.1), free=(13, -14, 26), sc=(60, 62, -90, 0), c=(12, 13, 32), jaw=0.6, glow=0.5, flare=1); c(0.62, None, at=(-3, 1, 2), free=(17, -4, 26), palm=(0, 0.8, 0.4), sc=(20, 76, -150, 0), c=(14, 8, 30)); c(0.66, None, on=SHAFT, slide=9)
    c(0.90, 'fall', **KNELT); c(0.98, None, at=(0, 0, -14), chest=(0.66, 0.04, 0.04), head=(0.66, 0.05, 0.08)); c(1.18, None, at=(0, 0, -11), chest=(0.42, 0, 0), head=(0.34, 0, 0)); c(1.14, None, on=OPEN)
    c(1.36, 'kick', at=(0, 0, -3), hip=(-0.06, 0, 0), chest=(-0.42, 0, 0), head=(-0.62, 0, 0.05), free=(-2, -27, 45), palm=(0.2, -0.5, 0.8), pup=(0.9, 0, 0.3), sc=(95, 50, -60, 0), c=(-1, 24, 41), eF=(-0.4, -0.5, -0.7), eG=(-0.4, 0.6, -0.6), jaw=1, glow=1, flare=0.75)      # (they tear loose of him)
    c(1.98, None, at=(0, 0, 13), chest=(-0.50, 0, 0), head=(-0.70, 0, -0.05), free=(-3, -26, 48), c=(-2, 23, 44), flare=0.45); c.shake(1.36, 2.05, 'at', (0.7, 0.7, 0.4), 0.045); c.shake(1.36, 2.05, 'chest', (0.03, 0.04, 0.03), 0.06); c.shake(1.36, 2.05, 'free', 0.6, 0.05)
    c(2.15, 'fall', at=(0, 0, 0), hip=(0.15, 0, 0), chest=(0.62, 0, 0), head=(0.95, 0, 0.1), free=(12, -11, 12), palm=(0.5, 0, -0.9), pup=(-0.6, 0, -0.5), sc=(85, 14, -90, 0), c=(12, 14, 13), glow=0, jaw=0.5, flare=0.35, eG=(-0.2, 1, -0.3), eF=(-0.2, -1, -0.3)); c(2.45, 'fall', at=(0, 0, -17), chest=(0.85, 0, 0), sc=(88, 2, -90, 0), c=(12, 14, 16)); c(3.0, None, at=(0, 0, -18))


def main(out):
    m = Reaper(REST); clips(m); m.lay(); m.pose(); m.travel(); n = m.last
    COLS = 24; robe = m.sheet(m.ROBE, 28.0, 0.6, 9, np.arange(COLS) * 2 * pi / COLS); cape = m.sheet(m.CAPE, 36.0, 28.6, 3, np.linspace(0.57, 2 * pi - 0.57, 25))
    if os.environ.get('CLOTH') == '0': r, c = np.zeros((n,) + robe.shape), np.zeros((n,) + cape.shape)
    else: r, c = m.cloth(robe, cape)
    if os.environ.get('BLEND'): bpy.ops.wm.save_as_mainfile(filepath=os.path.abspath(os.environ['BLEND']))
    # both as one sheet of 13 columns: the robe's rows (round to its first column again), then the cape's
    loose = np.concatenate([np.concatenate([r, r[:, :, :1]], 2)[:, [2, 4, 6, 9]][:, :, ::2], c[:, [2, 3]][:, :, ::2]], 1)
    v = m.v; m.save(out, np.hstack([v[k] for k in CHANNELS]), (m.on > 0).astype(np.uint8) | (m.on == CHAIN).astype(np.uint8) << 1, loose)
    print('  the robe goes at most %.1f units from its place on him, the cape %.1f' % (np.abs(r).max(), np.abs(c).max()))


if __name__ == '__main__': main(sys.argv[1])
