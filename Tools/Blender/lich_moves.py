"""The Lich's moves, animated in Blender: every attack from its wind-up to its follow-through, his robe and mantle and the Wraith's shroud simulated as cloth.
`Tools/Blender/build.sh lichmoves` writes Assets/Resources/Models/LichMoves.bytes, played by Game/Views/Models/LichMoves.cs on the parts of lich.py. The clips whose
names start with a W are the Wraith's. BLEND=<file.blend> saves the rig, its keys and the cloth too, to look at.

An attack lands on a set frame, and the game plays each clip so that frame falls on it (LichMoves.cs has the same times):
  Fans at 0 and halfway (one throw, then the backhand)   Rings, Appear at 0 (the ring bursts out)   Raise at 0.8 (the dead stir; up at 1.8)
  Sweep at 0.3 (the line shows), 1.1 (the beam), 2.82 (it stops)   Prison at 0 (the spikes stir), 1.2 (they close)   Gather at 0.35 (the souls fly out)
  Fling at 0 and halfway (a soul dives)   Vanish at its end   Hands at 0 and halfway (they stir), 0.8 and 0.9 later (they burst up)   Unfold at its end
  WRite at 0 (a ring), 0.3 and 1.3 (a fan)   WRise at 0.5 (the dead stir)

The controls (the figure frame: x ahead, y to his left, z up; angles as BmBone.Turn has them):
  at (x, y, z off his place), hip (forward, to his left, tipped to his right): what is under the robe; flare: how wide that is
  chest (forward, left, right: on the hips), head (down, left, tipped to his right: its own, whatever his back does)
  st: his staff in degrees: which way it points (0 ahead, 90 to his left), how far up, and how far out along it from c his right hand is
  free, palm, pup: his left hand, which way its fingers and its palm face; on: what it holds (OPEN, SHAFT: `slide` up the staff, FIST: closed)
  c, rp, ru: the Wraith's right claw, the same
  eG, eF: which way the elbows go (staff arm, free arm); jaw, orb (the flame over his palm), lit (the light at the staff's head), glow (his eyes: below 0 they gutter)
  whirl: how far round he has spun, to his left"""
import math, os, sys
import numpy as np
from moves_kit import *
from reaper_moves import turned

pi = math.pi; W = lambda *a: np.array(a, float)
HIPS, WAIST, SHOULDER = W(0, 0, 24), W(0, 0, 26), W(0, 13.2, 38.5)         # (LichBlender.cs)
FIST = 3.6; ARM = 24.0
OPEN, SHAFT, CLOSED = 0, 1, 2
SIZES = dict(at=3, hip=3, chest=3, head=3, st=3, c=3, rp=3, ru=3, free=3, palm=3, pup=3, slide=1, eG=3, eF=3, jaw=1, orb=1, lit=1, glow=1, whirl=1, flare=1, on=1)
CHANNELS = ('at', 'hip', 'chest', 'head', 'grip', 'rod', 'ru', 'free', 'palm', 'pup', 'eG', 'eF', 'jaw', 'orb', 'lit', 'glow', 'whirl')
norm = lambda d: d / np.maximum(1e-9, np.linalg.norm(d, axis=1, keepdims=True))


class Lich(Rig):
    STEPS = ('on',)
    def __init__(self, rest):
        super().__init__('Lich', rest); self.obs = {c: self.empty(c, self.world) for c in SIZES}
        self.hips = self.empty('hips', self.world); self.chest = self.empty('ribs', self.hips)
    def where(self, chan): return [(self.obs[chan], 'location', i) for i in range(SIZES[chan])]

    def pose(self):
        self.v = v = {c: self.every(c) for c in SIZES}; n = self.last; to = lambda M, o, p: np.einsum('nij,j->ni', M, p) + o
        self.wraith = np.zeros(n, bool)
        for c, end in zip(self.clips, [c.lead for c in self.clips[1:]] + [n + 1]): self.wraith[c.lead - 1:end - 1] = c.name[0] == 'W'
        self.Mh = turned(*v['hip'].T); self.oh = v['at'] + HIPS; self.Mc = self.Mh @ turned(*v['chest'].T); self.oc = to(self.Mh, self.oh, WAIST - HIPS)
        az, el = np.radians(v['st'][:, :2]).T; rod = np.stack([np.cos(az) * np.cos(el), np.sin(az) * np.cos(el), np.sin(el)], 1)
        v['rod'] = np.where(self.wraith[:, None], norm(v['rp']), rod); v['ru'] = norm(v['ru']); v['grip'] = v['at'] + v['c'] + np.where(self.wraith[:, None], 0, rod * v['st'][:, 2:])
        on = np.round(v['on'][:, 0]).astype(int); free = v['at'] + v['free']; palm = norm(v['palm']); spots = [free, v['grip'] + rod * v['slide'], free]; ways = [palm, rod, palm]
        v['free'] = np.choose(on[:, None], spots); v['palm'] = np.choose(on[:, None], ways)
        for i in range(1, n):  # (taking hold and letting go: over a few frames)
            if on[i] != on[i - 1]:
                for j in range(min(5, n - i)):
                    k = (j + 1) / 6; k = k * k * (3 - 2 * k)
                    for out, of in ((v['free'], spots), (v['palm'], ways)): out[i + j] = of[on[i - 1]][i + j] * (1 - k) + out[i + j] * k
        self.stretch = {}; self.arms = {}
        for name, s, hand, fist, bend in (('staff', -1, v['grip'], ~self.wraith, v['eG']), ('free', 1, v['free'], on > 0, v['eF'])):
            sh = to(self.Mc, self.oc, SHOULDER * W(1, s, 1) - WAIST); d = hand - sh; far = np.linalg.norm(d, axis=1); self.stretch[name] = far / (np.where(self.wraith, 27.5, ARM) + FIST * fist)
            u = d / far[:, None]; out = norm(bend - u * (bend * u).sum(1, keepdims=True)); half = np.where(self.wraith, 13.7, 12.0 + FIST / 2 * fist); self.arms[name] = np.stack([sh, sh + u * np.minimum(far / 2, half)[:, None] + out * np.sqrt(np.maximum(0, half ** 2 - (far / 2) ** 2))[:, None]], 1)
        tip = v['grip'] + rod * -26; self.low = np.where(self.wraith, 9, tip[:, 2]); self.on = on; return v

    # --- The cloth ---
    ROBE = [(0, 31, 7.4, 8.4, -0.4), (0.2, 26, 7.2, 8.4, -0.3), (0.5, 17, 9.8, 11.2, -0.8), (0.8, 7, 13.0, 14.0, -2.0), (1, 0.6, 16.2, 16.4, -3.6)]    # (lich.py)
    MANTLE = [(0, 44.0, 4.8, 5.8, -0.4), (0.25, 41.6, 9.2, 12.6, -0.7), (0.6, 36.0, 12.8, 17.8, -1.4), (1, 27.5, 14.6, 19.6, -2.6)]
    SHROUD = [(0, 43.4, 5.0, 7.0, -2.2), (0.16, 40.6, 8.0, 14.4, -2.6), (0.45, 27, 10.6, 15.0, -3.4), (0.75, 12, 13.0, 16.0, -5.0), (1, -3.0, 15.0, 17.0, -8.0)]
    def sheet(self, prof, z0, z1, rows, angles):
        """Rings of it at rest from `z0` down to `z1`, without its folds."""
        P = np.array(prof)[::-1]; z = np.linspace(z0, z1, rows + 1); rx, ry, cx = (np.interp(z, P[:, 1], P[:, k]) for k in (2, 3, 4))
        return np.stack([cx[:, None] + rx[:, None] * np.cos(angles), ry[:, None] * np.sin(angles), np.repeat(z[:, None], len(angles), 1)], 2)

    def cloth(self, sheets):
        """Each (its places, whether it goes all the way round, how firmly its first rows are held) hung on his chest, over a cone turned with his hips and over his ribs and
        arms; Blender's cloth in a restless air. How far each corner is from its place, in his chest's frame."""
        n = self.last; v = self.v; one = np.vstack([s.reshape(-1, 3) for s, _, _ in sheets]); faces = []; pins = []; base = 0
        for s, ring, held in sheets:
            r, m = s.shape[:2]; faces += [tuple(base + q for q in (i * m + j, i * m + (j + 1) % m, (i + 1) * m + (j + 1) % m, (i + 1) * m + j)) for i in range(r - 1) for j in range(m if ring else m - 1)]
            pins += [(range(base + i * m, base + (i + 1) * m), w) for i, w in enumerate(held)]; base += r * m
        self.lay_all(self.hips, 'location', v['at'] + HIPS); self.lay_all(self.hips, 'rotation_euler', v['hip'][:, [2, 0, 1]]); self.chest.location = WAIST - HIPS; self.lay_all(self.chest, 'rotation_euler', v['chest'][:, [2, 0, 1]])
        me = bpy.data.meshes.new('robes'); me.from_pydata([tuple(p - WAIST) for p in one], [], faces); ob = bpy.data.objects.new('robes', me); self.scene.collection.objects.link(ob); ob.parent = self.chest
        # what it hangs round: a cone under his waist, his ribs and shoulders, his upper arms
        a = np.linspace(0, 2 * pi, 20, endpoint=False); cone = [(27.5, 5.0, 5.9, -0.3), (24.0, 5.6, 6.6, -0.3), (17.0, 7.6, 8.8, -0.8), (9.0, 10.0, 10.6, -1.8), (3.5, 11.2, 11.5, -2.8), (2.0, 7.0, 7.0, -2.8)]
        P = [(cx + rx * math.cos(t), ry * math.sin(t), z - HIPS[2]) for z, rx, ry, cx in cone for t in a]; F = [(i * 20 + j, (i + 1) * 20 + j, (i + 1) * 20 + (j + 1) % 20, i * 20 + (j + 1) % 20) for i in range(len(cone) - 1) for j in range(20)] + [tuple(range(19, -1, -1))[::-1], tuple(range((len(cone) - 1) * 20, len(cone) * 20))[::-1]]
        m2 = bpy.data.meshes.new('under'); m2.from_pydata(P, [], F); under = bpy.data.objects.new('under', m2); self.scene.collection.objects.link(under); under.parent = self.hips
        for i in (0, 1): self.lay_dense(under, ('scale', i), v['flare'][:, 0])
        bpy.ops.mesh.primitive_uv_sphere_add(segments=20, ring_count=12, radius=1); ribs = bpy.context.object; ribs.name = 'chest'; ribs.parent = self.chest; ribs.location = (-0.2, 0, 34.5 - WAIST[2]); ribs.scale = (8.8, 14.6, 7.8)
        bpy.ops.mesh.primitive_plane_add(size=900); floor = bpy.context.object; floor.name = 'floor'
        for o in (under, ribs, floor): self.solid(o, 1)
        for name, line in self.arms.items(): self.capsule('arm ' + name, 2.6, np.stack([line[:, 0] + (line[:, 1] - line[:, 0]) * 0.35, line[:, 1]], 1))
        for kind, strength, size in (('TURBULENCE', 0.9, 1.1), ('WIND', 0.12, 0)):
            bpy.ops.object.effector_add(type=kind, location=(-4, 0, 1)); f = bpy.context.object; f.field.strength = strength; f.field.flow = 0.2
            if kind == 'TURBULENCE': f.field.size = size; f.field.noise = 2.0; self.lay_dense(f, ('location', 2), 1 + np.arange(n) / FPS * 0.8)
            else: f.rotation_euler = (0, -1.2, 0)
        g = ob.vertex_groups.new(name='pin')
        for ids, w in pins: g.add(list(ids), w, 'REPLACE')
        md = ob.modifiers.new('Cloth', 'CLOTH'); s = md.settings; s.vertex_group_mass = 'pin'
        for k, val in dict(quality=6, mass=0.22, air_damping=1.3, tension_stiffness=18, compression_stiffness=18, shear_stiffness=5, bending_stiffness=0.7, tension_damping=6, compression_damping=6, shear_damping=4, bending_damping=0.7, pin_stiffness=5).items(): setattr(s, k, val)
        s.effector_weights.gravity = 0.55; md.collision_settings.use_collision = True; md.collision_settings.distance_min = 0.008; md.collision_settings.collision_quality = 2
        off = self.simulate(ob, md, len(one)) - (one - WAIST); out = []; base = 0
        for s, _, _ in sheets: k = s.size // 3; out.append(off[:, base:base + k].reshape(n, *s.shape)); base += k
        return out

    def lay_all(self, o, path, val):
        for i in range(3): self.lay_dense(o, (path, i), val[:, i])

    def warn(self, a, b):
        out = ['  %s arm %.2f at %.2f' % (s, x[a:b].max(), x[a:b].argmax() / FPS) for s, x in self.stretch.items() if x[a:b].max() > 1.08]
        return ''.join(out + (['  staff %.1f under the floor at %.2f' % (-self.low[a:b].min(), self.low[a:b].argmin() / FPS)] if self.low[a:b].min() < -1.5 else []))


UP = dict(st=(-60, 85, 0), c=(10, -16.5, 24.5), eG=(-0.6, -0.7, -1))                      # his staff upright at his side
PALM = dict(on=OPEN, free=(11, 15.5, 32), palm=(0.5, 0.3, 0.75), pup=(-0.7, 0, 0.5), eF=(-0.6, 0.7, -1), orb=1)
REST = dict(at=(0, 0, 2.6), hip=(0.02, 0, 0), chest=(0.04, 0, 0), head=(0.0, 0, 0), slide=8, jaw=0.10, lit=0.25, glow=0, whirl=0, flare=1, rp=(0.9, 0.1, 0.25), ru=(-0.3, 0.35, -1), **UP, **PALM)
BOTH = dict(on=SHAFT, orb=0)
# All of him thrown open, howling; and drawn in on himself
WIDE = dict(on=OPEN, at=(-1, 0, 9), hip=(-0.08, 0, 0), chest=(-0.26, 0, 0), head=(-0.34, 0, 0), free=(4, 32, 44), palm=(0.25, 0.8, 0.5), pup=(0.4, -0.4, 0.8), eF=(-0.7, 0.2, -0.8), st=(-90, 66, 0), c=(4, -28, 37), eG=(-0.7, -0.2, -0.8), jaw=0.95, orb=1.7, lit=1.2, glow=1, flare=1.3)
SHUT = dict(on=OPEN, at=(0, 0, 0), hip=(0.22, 0, 0), chest=(0.38, -0.1, 0), head=(0.30, 0, 0), free=(13, -4, 33), palm=(0.25, -0.85, 0.45), pup=(-0.95, -0.1, 0.1), eF=(0.3, 0.8, -0.8), st=(-20, 86, 0), c=(14.5, -9, 26), eG=(-0.2, -1, -0.6), jaw=0.05, orb=0.3, lit=0.3, glow=0.3, flare=0.82)
WREST = dict(at=(0, 0, 6), hip=(0.06, 0, 0), chest=(0.12, 0, 0), head=(-0.06, 0, 0), free=(19, 16, 28), palm=(0.85, -0.1, 0.35), pup=(-0.35, -0.35, -0.9), eF=(-0.4, 1, -0.4), c=(19, -16, 28), rp=(0.85, 0.1, 0.35), ru=(-0.35, 0.35, -0.9), eG=(-0.4, -1, -0.4), jaw=0.2, glow=0.4, orb=0, lit=0, flare=0.3, on=OPEN)


def claws(**k):
    """The Wraith's two claws at once, given as his left one's (free, palm, pup, eF): the right the same, mirrored."""
    m = lambda p: (p[0], -p[1], p[2]); return dict(k, **{b: m(k[a]) for a, b in (('free', 'c'), ('palm', 'rp'), ('pup', 'ru'), ('eF', 'eG')) if a in k})


def clips(m):
    # --- Between attacks: afloat, the flame turned over in his palm ---
    c = m.clip('Stand', 4.0, True)
    c(0.0, **REST); c(1.0, None, at=(0.4, -0.6, 4.0), hip=(0.05, -0.05, -0.02), chest=(0.02, -0.06, 0.02), head=(0.04, -0.16, -0.04), st=(-70, 83, 0), c=(10.2, -16.8, 24.6), free=(12, 15, 31), palm=(0.55, 0.25, 0.65))
    c(2.0, None, at=(0, 0, 5.2), hip=(0.0, 0, 0), chest=(0.08, 0, 0), head=(-0.04, -0.05, 0), st=(-60, 86, 0), c=(10.4, -16.4, 23.6), free=(11, 14, 33.5), jaw=0.17, orb=1.15)
    c(3.0, None, at=(-0.4, 0.6, 4.0), hip=(0.04, 0.05, 0.02), chest=(0.01, 0.07, -0.02), head=(0.05, 0.19, 0.05), st=(-50, 82, 0), c=(9.8, -16.2, 24.8), free=(11.6, 16.5, 32), palm=(0.5, 0.4, 0.6))

    # --- Fans: a soul swells over his palm and is hurled overhand (0); the next is swept out backhand (0.85). Their lanes show 0.3 before ---
    c = m.clip('Fans', 1.7, True)
    c(0.0, 'kick', on=OPEN, free=(23, 5, 36.5), palm=(1, -0.12, -0.1), pup=(0.1, 0, 1), orb=0, at=(6, 0, 1.4), hip=(0.18, -0.26, 0), chest=(0.26, -0.46, 0), head=(-0.12, -0.02, 0), st=(-150, 64, 0), c=(-3, -20, 26), eF=(-0.1, 1, -0.2), eG=(-0.7, -0.6, -0.8), jaw=0.75, lit=0.3, glow=1)
    c(0.13, None, free=(18, -9, 21), palm=(0.6, -0.7, -0.5), pup=(0.6, 0.3, 0.6), at=(7, 0, 0.8), hip=(0.24, -0.42, -0.05), chest=(0.42, -0.62, -0.06), head=(-0.10, 0.12, 0), st=(-158, 56, 0), c=(-5, -19.5, 25))
    c(0.30, None, free=(12, -11, 25), palm=(0.2, -0.8, 0.45), pup=(-0.7, 0, 0.6), at=(2, 0, 2.2), hip=(0.10, -0.44, 0), chest=(0.26, -0.66, 0), orb=0.5, st=(-150, 66, 0), c=(-5, -20, 27), jaw=0.3, glow=0.4)
    c(0.56, None, free=(5, -11, 34), palm=(-0.3, -0.75, 0.6), pup=(-0.9, 0.1, 0.2), orb=1.5, at=(-4, 0, 2.6), hip=(-0.06, -0.45, 0.04), chest=(0.02, -0.72, 0.06), head=(0.02, 0.04, 0), eF=(0.3, 0.9, -0.3), st=(-140, 70, 0), c=(-6, -20, 28), jaw=0.15, glow=0.8)
    c(0.76, 'hit', free=(3.5, -12, 35), orb=1.7, at=(-5, 0, 2.2), chest=(0.0, -0.78, 0.06)); c.shake(0.60, 0.77, 'free', 0.3, 0.05)
    c(0.85, 'kick', free=(20, 17, 36), palm=(0.85, 0.45, 0.2), pup=(0.1, -0.1, 1), orb=0, at=(5, 0, 1.4), hip=(0.14, 0.22, 0), chest=(0.18, 0.34, 0), head=(-0.12, 0, 0), eF=(-0.5, 0.6, -0.8), st=(-70, 70, 0), c=(9, -18, 25), jaw=0.75, glow=1)
    c(0.98, None, free=(7, 27, 41), palm=(0.2, 0.9, 0.4), pup=(0.3, -0.3, 0.9), at=(6, 0, 1.0), hip=(0.18, 0.36, 0.05), chest=(0.20, 0.52, 0.06), head=(-0.08, -0.10, 0), st=(-50, 66, 0), c=(12, -15, 25))
    c(1.16, None, free=(8, 22, 34), palm=(0.4, 0.4, 0.7), pup=(-0.7, 0, 0.5), orb=0.5, at=(2, 0, 2.4), hip=(0.05, 0.30, 0), chest=(0.06, 0.45, 0), jaw=0.3, glow=0.4)
    c(1.42, None, free=(-7, 21, 47), palm=(-0.35, 0.2, 0.9), pup=(-0.9, 0, -0.35), orb=1.6, at=(-5, 0, 3), hip=(-0.14, 0.34, 0), chest=(-0.18, 0.62, -0.08), head=(0.0, -0.08, 0), eF=(-0.3, 1, 0.1), st=(-30, 62, 0), c=(15, -13, 27), jaw=0.15, glow=0.8)
    c(1.61, 'hit', free=(-9, 20, 48), orb=1.8, at=(-6, 0, 2.6), chest=(-0.22, 0.70, -0.08)); c.shake(1.45, 1.61, 'free', 0.3, 0.05)

    # --- Rings: the staff lifted over his head in both hands and slammed on the floor (0) ---
    SLAM = dict(BOTH, slide=8, st=(0, 88, 0), c=(16, -5, 25.2), at=(3, 0, 0.6), hip=(0.24, 0, 0), chest=(0.26, -0.06, 0), head=(0.14, 0, 0), jaw=0.8, lit=1.8, glow=1, eG=(0, -1, -0.4), eF=(0, 1, 0.1), flare=1.25)
    c = m.clip('Rings', 1.5, True)
    c(0.0, 'kick', **SLAM); c(0.06, None, at=(3.6, 0, -0.8), c=(16.4, -5, 26.4), hip=(0.32, 0, 0), chest=(0.34, -0.06, 0), head=(0.24, 0, 0), flare=1.4); c(0.24, None, at=(3, 0, 0.6), c=(16.2, -5, 25.6), hip=(0.24, 0, 0), chest=(0.26, -0.05, 0), head=(0.08, 0, 0), jaw=0.4, lit=0.6, glow=0.4, flare=1.1)
    c(0.52, None, at=(1, 0, 3), st=(-10, 78, 0), c=(14, -7, 31), hip=(0.10, 0.05, 0), chest=(0.12, 0.02, 0), head=(0, 0, 0), jaw=0.15, lit=0.3, flare=1); c(0.92, None, at=(-2, 0, 7), st=(170, 74, 0), c=(9, -4, 43), hip=(-0.06, 0, 0), chest=(-0.16, 0, 0), head=(-0.20, 0, 0), lit=0.9, glow=0.6, eG=(0.2, -1, 0.2), eF=(0.2, 1, 0.3), flare=0.92)
    c(1.18, None, at=(-3, 0, 9), st=(172, 66, 0), c=(7, -4, 45), chest=(-0.24, 0, 0), head=(-0.26, 0, 0), jaw=0.4, lit=1.5, glow=1, flare=0.88); c(1.34, 'hit', at=(-3, 0, 9.4), st=(173, 63, 0), c=(6.6, -4, 45.4)); c.shake(1.05, 1.34, 'c', 0.3, 0.05)

    # --- Raise: his claw driven at the ground (0.8), the dead hauled up out of it (to 1.8), and sent at them with the staff ---
    c = m.clip('Raise', 3.7)
    c(0.0); c(0.42, None, at=(-2, 0, 6), hip=(-0.05, 0.12, 0), chest=(-0.14, 0.20, 0), head=(-0.05, -0.1, 0), free=(8, 19, 46), palm=(0.2, 0.2, 0.95), pup=(0.5, -0.2, 0.3), orb=1.5, st=(-90, 80, 0), c=(6, -20, 25), jaw=0.3, glow=0.5); c(0.62, 'hit', at=(-2, 0, 6.6), free=(7, 19, 48))
    SEIZE = dict(at=(4, 0, -1.4), hip=(0.48, -0.18, 0), chest=(0.62, -0.24, 0), head=(0.10, 0.10, 0), free=(23, 9, 11), palm=(0.45, 0, -0.9), pup=(-0.9, 0, -0.45), eF=(-0.5, 0.9, 0.4), orb=0.0, st=(-100, 80, 0), c=(6, -20, 25.5), jaw=0.15, glow=1, flare=1.2)
    c(0.80, 'kick', **SEIZE); c(0.92, None, at=(4, 0, -2.0), free=(23, 9, 9.6), head=(0.16, 0.1, 0)); c(1.25, None, at=(3, 0, 1), hip=(0.32, -0.12, 0), chest=(0.42, -0.16, 0), free=(22, 11, 17), palm=(0.7, 0, -0.6), pup=(-0.3, 0, 0.9), jaw=0.35, flare=1.05)
    c(1.58, 'fall', at=(1, 0, 3), hip=(0.14, -0.05, 0), chest=(0.20, -0.05, 0), head=(-0.05, 0.05, 0), free=(20, 13, 26), palm=(0.9, 0.1, 0.1), pup=(-0.1, 0, 1), orb=0.4, eF=(-0.4, 1, -0.4), jaw=0.55, c=(8, -20, 27)); c.shake(0.92, 1.72, 'free', (0.5, 0.5, 0.4), 0.05); c.shake(0.92, 1.70, 'chest', (0.02, 0.02, 0.02), 0.06)
    c(1.80, 'kick', at=(-2, 0, 9), hip=(-0.08, 0.05, 0), chest=(-0.24, 0.10, 0), head=(-0.32, 0, 0), free=(9, 20, 54), palm=(0.25, 0.1, 0.95), pup=(-0.7, 0, 0.3), orb=2.0, st=(-90, 76, 0), c=(7, -21, 35), jaw=0.95, lit=1.2, flare=1.3)
    c(2.10, None, at=(-2, 0, 8), free=(10, 20, 52), st=(-95, 70, 0), c=(5, -21, 38), jaw=0.7, flare=1.05); c(2.36, 'hit', at=(-4, 0, 7), hip=(-0.05, -0.25, 0), chest=(-0.14, -0.45, 0.04), head=(-0.08, 0.05, 0), free=(13, 16, 44), orb=1.2, st=(-120, 62, 0), c=(-3, -20, 42), eG=(-0.6, -0.9, 0.1), jaw=0.3)
    c(2.52, 'kick', at=(6, 0, 2.6), hip=(0.16, 0.22, 0), chest=(0.20, 0.40, 0), head=(-0.12, 0, 0), free=(4, 23, 31), palm=(0.3, 0.8, 0.3), orb=0.6, st=(-4, 10, 0), c=(20, -9, 32), eG=(-0.2, -1, -0.6), jaw=0.85, lit=1.6, glow=1); c(2.72, None, at=(6.6, 0, 2.2), st=(-2, 4, 0), c=(20.6, -8, 31))
    c(3.02, None, at=(4, 0, 2.8), hip=(0.10, 0.14, 0), chest=(0.12, 0.25, 0), st=(-6, 16, 0), c=(18, -11, 30), jaw=0.3, lit=0.6, glow=0.4); c(3.7, None, **REST)

    # --- The sweep: the staff thrown down in both hands, its head low before him (its line shows at 0.3), braced, the beam (1.1) heaved round to his right or his left (until 2.82) ---
    LEVEL = dict(BOTH, slide=7, st=(8, -25, 0), c=(7, -9, 25.6), at=(-3, 0, 1.6), hip=(0.06, -0.28, 0), chest=(0.16, -0.42, 0), head=(-0.04, 0.05, 0), eG=(-0.8, -0.7, -0.2), eF=(0.3, 0.6, -0.8), jaw=0.2, flare=1.1)
    for name, s in (('SweepR', 1), ('SweepL', -1)):
        c = m.clip(name, 3.0, True, spin=0.0)
        c(0.0, None, **BOTH, slide=7, st=(-20, 58, 0), c=(11, -11, 28), at=(-2, 0, 5), hip=(-0.05, -0.12, 0), chest=(-0.06, -0.20, 0), head=(-0.06, 0.02, 0), eG=(-0.4, -1, -0.4), eF=(0.2, 1, -0.5), jaw=0.3, lit=0.3, glow=0.5, flare=0.98)
        c(0.16, 'hit', st=(-10, 66, 0), c=(9, -11, 31), at=(-3, 0, 6)); c(0.34, 'out', **dict(LEVEL, at=(2, 0, 0.8), st=(8, -29, 0)), lit=0.5, glow=0.8); c(0.52, None, **dict(LEVEL, at=(-3, 0, 1.6)), lit=0.7)
        c(1.00, 'hit', at=(-6, 0, 0.8), hip=(0.10, -0.28 + 0.20 * s, 0.04 * s), chest=(0.22, -0.42 + 0.10 * s, 0), c=(4, -9.5, 25.8), lit=1.9, glow=1, jaw=0.35); c.shake(0.60, 1.08, 'c', 0.28, 0.05); c.shake(0.60, 1.08, 'chest', (0.012, 0.012, 0.01), 0.06)
        c(1.10, 'kick', at=(-8, 0, 1.6), hip=(-0.10, -0.28 + 0.16 * s, 0.04 * s), chest=(0.02, -0.42 + 0.08 * s, 0.04 * s), head=(-0.16, 0.05, 0), st=(8, -22, 0), c=(2, -9.5, 26.6), jaw=0.95, lit=2.3, flare=1.2)
        c(1.40, None, at=(-6, 1.5 * s, 1.4), hip=(0.06, -0.28 - 0.10 * s, 0.14 * s), chest=(0.14, -0.42 - 0.10 * s, 0.10 * s), head=(-0.08, 0.05 - 0.10 * s, 0.05 * s), st=(8, -26, 0), c=(5, -9.5, 25.6), jaw=0.8)
        c(1.95, None, at=(-6, 2.0 * s, 1.0), hip=(0.08, -0.28 - 0.18 * s, 0.17 * s), chest=(0.16, -0.42 - 0.14 * s, 0.12 * s), c=(4.4, -9.5, 25.4)); c(2.50, None, at=(-6.5, 1.5 * s, 1.4), hip=(0.05, -0.28 - 0.08 * s, 0.10 * s), chest=(0.12, -0.42 - 0.05 * s, 0.06 * s), c=(4, -9.5, 25.8), jaw=0.9)
        c.shake(1.12, 2.80, 'c', (0.5, 0.35, 0.35), 0.05); c.shake(1.12, 2.80, 'at', (0.45, 0.45, 0.15), 0.06); c.shake(1.12, 2.80, 'chest', (0.015, 0.015, 0.015), 0.07)
        c(2.82, 'out', lit=2.2, head=(-0.08, 0.05, 0), st=(8, -20, 0), at=(-5, 0, 1.6), jaw=0.7); c(2.92, None, st=(-8, 38, 0), c=(7, -11, 28), at=(-1, 0, 3.6), lit=0.7, hip=(0.0, -0.18, 0), chest=(0.02, -0.26, 0))

    # --- The prison: his hand sown low and open (0), raised with the spikes, shut on them and wrenched down (1.2) ---
    SOWN = dict(on=OPEN, free=(24, 9, 17), palm=(0.9, -0.1, -0.35), pup=(0.1, 0, 1), eF=(-0.2, 1, -0.5), at=(5, 0, 1), hip=(0.24, -0.20, 0), chest=(0.34, -0.34, 0), head=(-0.06, 0.05, 0), st=(-120, 74, 0), c=(1, -20.5, 25.5), orb=0.2, jaw=0.35, glow=0.6)
    c = m.clip('Prison', 2.5, True)
    c(0.0, 'kick', **SOWN); c(0.12, None, free=(24, 9, 15), at=(5.4, 0, 0.6)); c(0.60, None, free=(22, 9, 28), palm=(0.75, -0.1, 0.55), pup=(-0.5, 0, 0.8), at=(3, 0, 2.4), hip=(0.12, -0.20, 0), chest=(0.18, -0.34, 0), head=(-0.08, 0.05, 0), jaw=0.3, glow=0.8)
    c(1.02, None, free=(19, 9, 41), palm=(0.4, -0.1, 0.9), pup=(-0.85, 0, 0.4), at=(1, 0, 5), hip=(0.02, -0.18, 0), chest=(-0.02, -0.32, 0), head=(-0.16, 0.05, 0), orb=0.5, jaw=0.5, glow=1); c(1.11, 'hit', free=(18.6, 9, 43), at=(0.6, 0, 5.6)); c.shake(0.15, 1.10, 'free', (0.5, 0.5, 0.4), 0.05)
    c(1.17, 'hold', on=CLOSED); c(1.20, 'kick', palm=(0.1, -1, 0.1), free=(18.5, 5, 35), eF=(0.1, 0.7, -1), at=(-1, 0, 1), hip=(0.18, 0.12, 0), chest=(0.30, 0.18, 0), head=(0.02, 0, 0), orb=0, jaw=0.95, st=(-70, 76, 0), c=(9, -19, 27), flare=1.2)
    c(1.32, None, free=(16, 5, 31.5), at=(-1.6, 0, 0.4), hip=(0.24, 0.20, 0), chest=(0.38, 0.26, 0), head=(0.06, 0, 0)); c(1.58, None, free=(16.6, 5.4, 33), at=(-1, 0, 1), jaw=0.5, flare=1); c.shake(1.24, 1.58, 'free', 0.35, 0.05)
    c(1.72, None, on=OPEN, palm=(0.8, 0.3, 0.2)); c(1.90, None, free=(14, 14, 31), eF=(-0.4, 0.8, -1), palm=(0.6, 0.3, 0.6), pup=(-0.6, 0, 0.6), at=(0, 0, 3), hip=(0.05, 0.05, 0), chest=(0.08, 0.08, 0), head=(0, 0, 0), jaw=0.15, glow=0.3, orb=0.6, st=(-90, 80, 0), c=(7, -18.5, 25))
    c(2.28, None, free=(3, 21, 47), palm=(-0.1, 0.1, 1), pup=(0.7, 0, 0.2), at=(-3, 0, 5), hip=(-0.06, 0.20, 0), chest=(-0.14, 0.38, -0.05), head=(-0.02, -0.05, 0), st=(-60, 74, 0), c=(11, -16.5, 26), glow=0.5); c(2.38, 'hit', free=(2, 21, 48))

    # --- The spirits: souls drawn in, flung out of him (0.35), stirred round with the staff; then each sent off, by staff, by hand, by staff ---
    c = m.clip('Gather', 1.65)
    c(0.0); c(0.19, None, **SHUT); c(0.27, 'fall', **dict(SHUT, at=(0, 0, -1.2), chest=(0.44, -0.1, 0))); c(0.385, 'kick', **WIDE); c(0.80, None, at=(-1, 0, 8), free=(5, 32, 43), c=(5, -28, 36), jaw=0.8, flare=1.1); c.shake(0.42, 0.95, 'free', 0.35, 0.05); c.shake(0.42, 0.95, 'c', 0.3, 0.05); c.shake(0.42, 0.95, 'head', 0.03, 0.05)
    c(1.00, None, st=(-60, 62, 0), c=(7, -20, 43), at=(0, 0, 6.6), chest=(-0.14, 0.05, 0.05), hip=(-0.02, 0, 0.03), head=(-0.18, 0, 0), free=(8, 27, 38), orb=1, jaw=0.4, lit=1.0); c(1.16, None, st=(60, 58, 0), c=(11, -11, 45), chest=(-0.10, 0, 0.06)); c(1.30, None, st=(180, 60, 0), c=(5, -9, 46), chest=(-0.18, -0.08, 0))
    c(1.46, None, st=(236, 60, 0), c=(-3, -17, 45), at=(-4, 0, 6), hip=(-0.08, -0.22, 0), chest=(-0.18, -0.42, 0.04), head=(-0.06, 0.05, 0), eG=(-0.6, -0.9, 0.1), free=(16, 16, 40), palm=(0.7, 0.2, 0.6), lit=1.4); c(1.55, 'hit', st=(238, 58, 0), c=(-4, -17.4, 45.4))
    BYSTAFF = dict(on=OPEN, st=(-3, 14, 0), c=(20, -9, 34), eG=(-0.2, -1, -0.5), at=(5, 0, 3.4), hip=(0.12, 0.24, 0), chest=(0.16, 0.42, 0), head=(-0.12, 0, 0), free=(-5, 22, 45), palm=(-0.3, 0.3, 0.9), pup=(-0.9, 0, -0.3), eF=(-0.3, 1, 0.1), orb=1.5, lit=1.7, jaw=0.8, glow=1, flare=1.1)
    BYHAND = dict(on=OPEN, st=(-124, 60, 0), c=(-4, -18, 44), eG=(-0.6, -0.9, 0.1), at=(5, 0, 3.4), hip=(0.12, -0.24, 0), chest=(0.16, -0.44, 0), head=(-0.12, 0, 0), free=(23.5, 4, 38), palm=(1, -0.1, 0), pup=(0.1, 0, 1), eF=(-0.1, 1, -0.2), orb=0, lit=0.9, jaw=0.8, glow=1, flare=1.1)
    c(1.65, None, **BYSTAFF)
    c = m.clip('Fling', 0.8, True)
    c(0.0, 'out', **BYSTAFF); c(0.09, None, at=(6, 0, 3), st=(0, 6, 0), c=(20.5, -8, 33)); c(0.27, 'hit', at=(-1, 0, 5), hip=(0.0, 0.18, 0), chest=(-0.02, 0.42, 0), st=(-50, 58, 0), c=(10, -17, 38), free=(-7, 21, 46), orb=1.6, jaw=0.35, lit=0.8)
    c(0.40, 'out', **BYHAND); c(0.49, None, at=(6, 0, 3), free=(21, -3, 31), palm=(0.8, -0.5, -0.3)); c(0.67, 'hit', at=(-1, 0, 5), hip=(0.0, -0.18, 0), chest=(-0.02, -0.42, 0), st=(-128, 56, 0), c=(-5, -18, 45), free=(10, 17, 38), palm=(0.4, 0.3, 0.8), pup=(-0.7, 0, 0.3), orb=0.8, jaw=0.35, lit=1.4)

    # --- The blink: flung up and out, then whirled down into his own cloak (gone at 0.75); burst open out of it (0, a ring) ---
    BUNDLE = dict(on=OPEN, at=(0, 0, -3), hip=(0.20, 0, 0), chest=(0.42, 0, 0), head=(0.42, 0, 0), free=(12, -5, 33), palm=(0.2, -0.9, 0.35), pup=(-0.95, -0.1, 0.1), eF=(0.3, 0.9, -0.5), st=(0, 89, 0), c=(12.5, -3, 28), eG=(-0.1, -1, -0.5), jaw=0.05, orb=0, lit=0.2, glow=1, flare=0.62)
    c = m.clip('Vanish', 0.75)
    c(0.0); c(0.22, None, at=(-1, 0, 7), hip=(-0.05, 0.10, 0), chest=(-0.16, 0.25, 0), head=(-0.18, 0, 0), free=(3, 30, 43), palm=(0.2, 0.8, 0.5), st=(-90, 72, 0), c=(4, -26, 34), jaw=0.5, orb=1.2, whirl=0.5, flare=1.15); c(0.29, 'line', whirl=0.2)
    c(0.52, None, **dict(BUNDLE, at=(0, 0, 3), hip=(0.05, -0.15, 0), chest=(0.20, -0.35, 0), head=(0.15, 0, 0)), whirl=-3.6); c(0.75, None, **BUNDLE, whirl=-2 * pi - 1.0)
    c = m.clip('Appear', 0.95)
    c(0.0, 'kick', **dict(WIDE, at=(0, 0, 3), hip=(0.05, 0, 0), chest=(0.10, 0, 0), head=(0.05, 0, 0), free=(12, 21, 38), c=(12, -18, 32), jaw=0.6), whirl=1.3); c(0.14, None, **dict(WIDE, free=(7, 32, 40), at=(1, 0, 8)), whirl=0.15); c(0.30, None, at=(0, 0, 8.4), whirl=0, jaw=0.9, flare=1.2)
    c(0.52, None, at=(0, 0, 5.6), hip=(0, 0, 0), chest=(-0.06, 0, 0), head=(-0.10, 0, 0), free=(9, 25, 36), palm=(0.4, 0.6, 0.6), st=(-80, 76, 0), c=(8, -21, 29), jaw=0.35, orb=1.1, lit=0.5, glow=0.4, flare=1); c(0.95, None, **REST)

    # --- The dead hands: his claw plunged (0) and dragged up through the ground, torn free as they burst (0.8); then the staff's turn (0.9 to 1.7) ---
    c = m.clip('Hands', 1.8, True)
    c(0.0, 'kick', on=OPEN, at=(3, 0, 0), hip=(0.34, -0.20, -0.04), chest=(0.54, -0.32, -0.08), head=(0.02, 0.12, 0), free=(22, 10, 12.5), palm=(0.45, 0, -0.9), pup=(-0.9, 0, -0.45), eF=(-0.5, 0.9, 0.4), orb=0, st=(-100, 72, 0), c=(3, -19, 40), eG=(-0.6, -0.9, 0), jaw=0.3, lit=0.9, glow=0.8, flare=1.12)
    c(0.10, None, free=(22, 10, 11), at=(3, 0, -0.6)); c(0.40, None, free=(21.5, 12, 18), palm=(0.7, 0, -0.55), pup=(-0.3, 0, 0.9), hip=(0.22, -0.14, -0.02), chest=(0.32, -0.22, -0.04), st=(-90, 76, 0), c=(5, -19, 40), orb=0, jaw=0.45, flare=1); c(0.68, 'hit', orb=0, free=(20, 13, 24), palm=(0.9, 0, 0.1), pup=(0, 0, 1), hip=(0.16, -0.10, 0), chest=(0.22, -0.15, 0), at=(1, 0, 2.6), st=(-80, 80, 0), c=(8, -17, 42), lit=1.2)
    c.shake(0.08, 0.70, 'free', (0.5, 0.5, 0.4), 0.05); c.shake(0.08, 0.70, 'chest', (0.02, 0.02, 0.02), 0.06)
    c(0.80, 'out', at=(1, 0, 3.4), hip=(0.05, 0.12, 0.04), chest=(0.02, 0.26, 0.10), head=(-0.14, 0, 0), free=(10, 20, 53), palm=(0.25, 0.1, 0.95), pup=(-0.7, 0, 0.3), eF=(-0.4, 1, -0.4), orb=1.6, st=(-40, 82, 0), c=(13, -14, 34), jaw=0.95, glow=1)
    c(0.90, 'kick', at=(3, 0, 1), hip=(0.24, 0.20, 0.04), chest=(0.26, 0.34, 0.08), head=(0.02, -0.12, 0), free=(8, 22, 49), orb=1.2, st=(-10, 87, 0), c=(16.5, -11, 25), eG=(-0.2, -1, -0.4), jaw=0.6, lit=2.0, flare=1.12)
    c(1.00, None, at=(3, 0, 0.4), c=(16.5, -11, 25.6), free=(6, 23, 44)); c(1.30, None, st=(-8, 82, 0), c=(16, -11, 28.5), at=(2, 0, 1.4), hip=(0.18, 0.16, 0.02), chest=(0.20, 0.28, 0.04), free=(6, 22, 42), palm=(0.2, 0.4, 0.85), jaw=0.45, lit=1.0, flare=1); c(1.58, 'hit', st=(-6, 78, 0), c=(15, -11.5, 32), at=(1, 0, 2.4), hip=(0.12, 0.12, 0), chest=(0.14, 0.20, 0), free=(4, 21, 47), lit=1.3)
    c.shake(0.98, 1.60, 'c', (0.4, 0.4, 0.35), 0.05); c.shake(0.98, 1.60, 'chest', (0.02, 0.02, 0.02), 0.06)
    c(1.70, 'out', at=(1, 0, 3.4), hip=(0.05, -0.12, -0.04), chest=(0.02, -0.26, -0.08), head=(-0.14, 0, 0), st=(-150, 80, 0), c=(9, -16, 45), eG=(-0.2, -1, 0.1), free=(16, 15, 36), palm=(0.6, 0, -0.1), pup=(-0.6, 0, -0.6), orb=0.4, jaw=0.95, lit=1.9, glow=1)

    # --- The storm: the staff out along one of its two streams, his arm along the other, turning with them; it reverses half way ---
    SPUN = dict(on=OPEN, st=(-90, 4, 0), c=(3, -26, 35), free=(3, 35, 37), palm=(0.05, 0.98, 0.15), pup=(-0.1, 0, 1), at=(0, 0, 8), hip=(0, 0, 0), chest=(-0.10, 0, 0), head=(-0.22, 0, 0), eG=(-0.7, -0.3, -0.8), eF=(-0.7, 0.3, -0.8), orb=1.8, lit=1.8, jaw=0.85, glow=1, flare=1.35)
    c = m.clip('Unfold', 0.6)
    c(0.0); c(0.26, None, **dict(SHUT, at=(0, 0, 0.4), hip=(0.14, 0.2, 0), chest=(0.30, 0.3, 0))); c(0.33, 'hit'); c(0.50, 'out', **dict(SPUN, at=(0, 0, 9.4), chest=(-0.22, 0, 0), jaw=0.95)); c(0.6, None, **SPUN)
    for name, s in (('StormR', -1), ('StormL', 1)):
        c = m.clip(name, 2.4, True, spin=3.4 * s); c(0.0, **SPUN)
        for i in range(6): a = 2 * pi * i / 6; c(2.4 * i / 6, None, hip=(0.07 * math.cos(a), 0, 0.07 * math.sin(a) - 0.05 * s), chest=(-0.10 - 0.08 * math.cos(a), 0.12 * s, -0.10 * math.sin(a) - 0.05 * s), at=(0, 0, 8 + 1.4 * math.cos(2 * a)), head=(-0.22 + 0.05 * math.cos(a), 0.10 * s, 0.07 * math.sin(a)), st=(-90, 4 + 5 * math.sin(a), 0), free=(3, 35, 37 - 2.4 * math.sin(a)), c=(3, -26, 35 + 1.6 * math.sin(a)))

    # --- His phylacteries broken: struck through the heart, he reels, catches himself on the staff, and hangs there; what he casts he casts from it ---
    BOWED = dict(on=OPEN, free=(14.5, 4, 27.5), palm=(-0.35, -0.8, 0.35), pup=(-0.9, 0.3, 0), eF=(0.1, 0.9, -0.6), st=(-10, 84, 0), c=(18, -12, 27), eG=(-0.3, -0.9, -0.5), at=(0, 0, -0.6), hip=(0.20, 0, 0.04), chest=(0.42, -0.06, 0.05), head=(0.26, 0.05, 0.06), jaw=0.4, orb=0, lit=0.05, glow=-1, flare=1)
    c = m.clip('Broken', 1.25)
    c(0.0, 'kick', jaw=0.6, glow=-1, orb=0.6); c(0.10, None, at=(-7, 0, 4), hip=(-0.22, 0.10, 0.08), chest=(-0.36, 0.22, 0.10), head=(-0.46, 0.15, 0.1), free=(2, 28, 38), palm=(0.4, 0.7, 0.5), pup=(0.3, -0.2, 0.9), orb=0, st=(-104, 58, 0), c=(1, -25, 34), jaw=1.0, lit=0.4, flare=1.2)
    c(0.30, None, at=(-8, 1.5, 2), hip=(-0.18, 0.02, -0.08), chest=(-0.26, 0.10, -0.12), head=(-0.30, 0, -0.1), free=(2, 27, 36), st=(-96, 64, 0), c=(4, -23, 32), jaw=0.8); c(0.50, None, at=(-2, 0, 0), hip=(0.20, 0, 0.06), chest=(0.25, -0.05, 0.05), head=(0.10, 0, 0.08), free=(15, 17, 25), palm=(0.7, 0, -0.4), pup=(0, 0, -1), st=(-30, 74, 0), c=(15, -14, 30), flare=0.95)
    c(0.68, 'out', at=(3, 0, -3.4), hip=(0.38, 0, 0.05), chest=(0.55, -0.05, 0.08), head=(0.42, 0, 0.1), free=(18, 6, 22), st=(-5, 85, 0), c=(20, -11, 29.6), flare=1.25, lit=0.1); c(0.90, None, at=(2, 0, -2.6), free=(16, 5, 24), palm=(0.1, -0.7, 0.3), pup=(-0.7, 0.2, 0)); c(1.25, None, **BOWED)
    c = m.clip('Bowed', 2.6, True)
    c(0.0, **BOWED); c(0.65, None, at=(0.4, 0.3, -1.6), hip=(0.25, 0, 0.06), chest=(0.52, -0.05, 0.07), head=(0.36, 0.02, 0.10), free=(15, 4, 26), jaw=0.2); c(1.3, None, at=(0, 0, -0.8), hip=(0.20, 0, 0.02), chest=(0.42, -0.07, 0.02), head=(0.24, -0.04, 0.02), jaw=0.45); c(1.95, None, at=(-0.4, -0.3, -1.8), hip=(0.25, 0, 0.0), chest=(0.52, -0.06, 0.0), head=(0.34, 0.04, 0.0), free=(15, 4, 26), jaw=0.2); c.shake(0.0, 2.6, 'c', (0.12, 0.12, 0.05), 0.08)

    # --- His phase changes (2 s): he gorges on souls and bursts with them; his body dies on him and what's left is drawn up out of it ---
    c = m.clip('ToHarvest', 2.0)
    c(0.0); c(0.22, None, **SHUT); c(0.80, None, at=(0, 0, 4), hip=(0.14, 0.06, 0.03), chest=(0.40, 0.10, 0.04), head=(0.34, 0, 0.05), free=(14, -3, 35), orb=1.2, lit=1.2, glow=0.8, flare=0.74); c(0.96, 'hit', at=(0, 0, 3), chest=(0.48, 0, 0), flare=0.70); c.shake(0.30, 1.0, 'chest', (0.03, 0.04, 0.03), 0.06); c.shake(0.30, 1.0, 'at', (0.5, 0.5, 0.2), 0.05)
    c(1.08, 'kick', **dict(WIDE, at=(-1, 0, 14), chest=(-0.34, 0, 0), head=(-0.44, 0, 0), orb=2.4, lit=2.4, flare=1.45)); c(1.66, None, at=(-1, 0, 12), free=(5, 32, 45), c=(5, -28, 38), jaw=0.85, flare=1.15); c.shake(1.08, 1.66, 'free', 0.45, 0.05); c.shake(1.08, 1.66, 'c', 0.4, 0.05); c.shake(1.08, 1.66, 'head', 0.03, 0.05); c(2.0, None, **REST)
    c = m.clip('ToUndeath', 2.0)
    c(0.0, 'kick'); c(0.10, None, on=OPEN, free=(12, 2, 32), palm=(-0.3, -0.85, 0.3), pup=(-0.9, 0.3, 0), eF=(0.1, 0.9, -0.6), orb=0, at=(-3, 0, 3), hip=(-0.08, 0, 0.08), chest=(-0.12, 0.1, 0.10), head=(-0.3, 0, 0.1), jaw=0.9, glow=-1, st=(-80, 76, 0), c=(8, -19, 27)); c(0.34, None, at=(1, 0, 0), hip=(0.25, 0, -0.10), chest=(0.45, -0.1, -0.12), head=(0.35, 0, -0.1), jaw=0.4)
    c(0.56, None, at=(0, 1, 1), hip=(0.10, 0, 0.10), chest=(0.25, 0.1, 0.14), head=(0.0, 0.1, 0.15), jaw=0.8); c(0.84, None, at=(3, 0, -5), hip=(0.45, 0, 0.0), chest=(0.62, 0, 0), head=(0.55, 0, 0), free=(17, 8, 21), palm=(0.4, 0, -0.9), pup=(-0.9, 0, -0.3), st=(-20, 82, 0), c=(18, -13, 33), jaw=0.1, flare=1.2); c(0.98, 'fall', at=(3, 0, -5.6), lit=0.1)
    c(1.42, None, at=(-3, 0, 14), hip=(-0.12, 0, 0), chest=(-0.42, 0, 0), head=(-0.60, 0, 0.12), free=(-4, 23, 22), palm=(0.0, 0.2, -0.95), pup=(-0.5, -0.8, 0), eF=(0.6, 0.8, 0), st=(-120, 70, 0), c=(-2, -21, 22), jaw=1.0, glow=0.2, flare=0.72); c(1.62, 'hit', at=(-3, 0, 15), head=(-0.62, 0, -0.10)); c.shake(1.2, 1.64, 'head', 0.05, 0.05); c.shake(1.2, 1.64, 'at', (0.5, 0.5, 0.2), 0.05)
    c(1.70, 'kick', at=(2, 0, 9), hip=(0.12, 0, 0), chest=(0.18, 0, 0), head=(-0.14, 0, 0), free=(20, 17, 35), palm=(0.9, 0.1, 0.2), pup=(-0.2, -0.3, -0.9), eF=(-0.4, 1, -0.4), st=(-60, 76, 0), c=(14, -18, 29), jaw=0.9, glow=1, lit=1.4, orb=0.5, flare=1.2); c(2.0, None, **REST)

    # --- His last stand: he strains against his own cloak and tears it off (0.33); the Wraith, up out of it with a howl ---
    c = m.clip('Shed', 0.36)
    c(0.0, 'kick'); c(0.10, None, **dict(SHUT, glow=1, lit=1.2)); c(0.22, 'hit', **dict(SHUT, at=(0, 0, -2), chest=(0.52, 0, 0), flare=0.7, glow=1, lit=2)); c(0.33, None, **dict(WIDE, at=(0, 0, 6), jaw=1.0)); c.shake(0.05, 0.30, 'chest', (0.05, 0.06, 0.05), 0.05); c.shake(0.05, 0.30, 'free', 0.8, 0.05)
    WREACH = claws(**dict(WREST, free=(6, 27, 58), palm=(0.2, 0.5, 0.85), pup=(0.3, -0.7, 0.5), eF=(-0.6, 0.6, -0.6)))
    c = m.clip('WBorn', 1.3)
    c(0.0, 'kick', **claws(**dict(WREST, free=(17, 8, 30), palm=(0.4, -0.7, 0.5), pup=(-0.9, -0.4, 0), at=(0, 0, 2), hip=(0.2, 0, 0), chest=(0.4, 0, 0), head=(0.2, 0, 0))))
    c(0.16, None, **dict(WREACH, at=(-3, 0, 16), hip=(-0.12, 0, 0), chest=(-0.40, 0, 0), head=(-0.50, 0, 0), jaw=1.0, glow=1)); c(0.70, None, at=(-3, 0, 14), **claws(free=(7, 29, 54), palm=(0.3, 0.6, 0.7), pup=(0.2, -0.7, 0.6)), jaw=0.9); c.shake(0.12, 0.75, 'head', 0.05, 0.05); c.shake(0.12, 0.75, 'free', 0.5, 0.05); c.shake(0.12, 0.75, 'c', 0.5, 0.05)
    c(0.95, None, at=(1, 0, 6), hip=(0.14, 0, 0), chest=(0.24, 0, 0), head=(-0.10, 0, 0), **claws(free=(20, 20, 27), palm=(0.8, 0.0, 0.1), pup=(-0.1, -0.3, -0.95)), jaw=0.4); c(1.3, None, **WREST)
    c = m.clip('WStand', 3.0, True)
    c(0.0, **WREST); c(0.75, None, at=(0.6, 0.8, 7.6), chest=(0.16, 0.10, 0.05), head=(-0.02, 0.14, 0.10), free=(21, 17, 30), palm=(0.8, -0.2, 0.55), c=(17, -17, 26), rp=(0.9, 0.0, 0.1), jaw=0.35); c(1.5, None, at=(0, 0, 8.4), chest=(0.08, 0, 0), head=(-0.16, 0, 0), free=(19, 15, 27), c=(19, -15, 29), jaw=0.15); c(2.25, None, at=(-0.6, -0.8, 7.2), chest=(0.16, -0.10, -0.05), head=(-0.02, -0.14, -0.10), free=(17, 17, 26), palm=(0.9, 0.0, 0.1), c=(21, -17, 30), rp=(0.8, 0.2, 0.55), jaw=0.35)

    # --- The Final Rite: both claws beaten down (0, a ring), a rake of the left (0.3, a fan), a rake of the right (1.3), and up again ---
    c = m.clip('WRite', 2.0, True)
    c(0.0, 'out', **claws(**dict(WREST, free=(19, 20, 10), palm=(0.7, 0.35, -0.6), pup=(-0.5, -0.2, -0.8), eF=(-0.5, 1, 0.3), at=(3, 0, 1), hip=(0.24, 0, 0), chest=(0.42, 0, 0), head=(-0.16, 0, 0), jaw=1.0, glow=1)))
    c(0.12, 'hit', at=(3, 0, 1.4), chest=(0.32, 0.28, 0), hip=(0.18, 0.12, 0), free=(8, 27, 34), palm=(0.4, 0.6, 0.7), pup=(0.4, -0.5, -0.5), eF=(-0.6, 0.8, 0), c=(17, -22, 14), jaw=0.7)
    c(0.30, 'kick', at=(6, 0, 3), hip=(0.14, -0.22, -0.04), chest=(0.22, -0.46, -0.08), head=(-0.16, 0, 0), free=(27, 3, 32), palm=(0.95, -0.3, -0.05), pup=(-0.1, -0.9, -0.4), eF=(-0.2, 1, 0), c=(6, -25, 24), rp=(0.6, -0.5, 0.4), ru=(-0.3, 0.6, -0.7), jaw=1.0)
    c(0.43, None, at=(6.6, 0, 2.6), hip=(0.16, -0.32, -0.06), chest=(0.30, -0.62, -0.10), free=(17, -10, 21), palm=(0.5, -0.8, -0.35), pup=(-0.4, -0.5, -0.7)); c(0.70, None, at=(2, 0, 4.4), hip=(0.06, -0.26, 0), chest=(0.14, -0.50, 0), head=(-0.08, 0.05, 0), free=(18, 6, 26), palm=(0.8, -0.3, 0.2), pup=(-0.3, -0.4, -0.85), c=(2, -26, 36), jaw=0.4, glow=0.5)
    c(1.05, None, at=(-4, 0, 5.6), hip=(-0.05, -0.30, 0), chest=(-0.06, -0.62, 0.05), head=(-0.04, 0.05, 0), c=(-5, -23, 50), rp=(-0.2, -0.3, 0.95), ru=(0.9, 0.2, 0.2), eG=(-0.4, -1, 0.2), free=(20, 9, 31), jaw=0.2, glow=0.9); c(1.20, 'hit', at=(-5, 0, 5.4), c=(-7, -22, 51)); c.shake(1.02, 1.20, 'c', 0.35, 0.05)
    c(1.30, 'kick', at=(6, 0, 3), hip=(0.14, 0.22, 0.04), chest=(0.22, 0.46, 0.08), head=(-0.16, 0, 0), c=(27, -3, 32), rp=(0.95, 0.3, -0.05), ru=(-0.1, 0.9, -0.4), eG=(-0.2, -1, 0), free=(6, 25, 26), palm=(0.6, 0.5, 0.4), pup=(-0.3, -0.6, -0.7), eF=(-0.6, 0.8, 0), jaw=1.0, glow=1)
    c(1.43, None, at=(6.4, 0, 2.8), chest=(0.28, 0.58, 0.10), c=(17, 9, 22), rp=(0.5, 0.8, -0.35), ru=(-0.4, 0.5, -0.7)); c(1.78, None, **claws(free=(5, 17, 60), palm=(-0.1, 0.1, 0.98), pup=(0.9, 0, 0.1), eF=(-0.3, 1, 0.3)), at=(-3, 0, 12), hip=(-0.08, 0, 0), chest=(-0.26, 0, 0), head=(-0.34, 0, 0), jaw=0.6); c(1.88, 'hit', at=(-3, 0, 12.6), **claws(free=(3, 17, 61)))
    # the dead of every grave at once: both claws sunk (0.5), all of them torn up out of the ground
    c = m.clip('WRise', 1.5)
    c(0.0, **WREST); c(0.24, None, at=(-1, 0, 10), hip=(-0.04, 0, 0), chest=(-0.12, 0, 0), head=(-0.10, 0, 0), **claws(free=(9, 27, 46), palm=(0.3, 0.5, 0.8), pup=(0.4, -0.6, -0.4)), jaw=0.4); c(0.36, 'hit'); c(0.50, 'kick', at=(2, 0, 1.6), hip=(0.26, 0, 0), chest=(0.44, 0, 0), head=(0.10, 0, 0), **claws(free=(16, 25, 12), palm=(0.4, 0.3, -0.85), pup=(-0.8, -0.3, -0.4), eF=(-0.5, 1, 0.4)), jaw=0.2, glow=1)
    c(0.66, 'fall', at=(2, 0, 2.6), hip=(0.20, 0, 0), chest=(0.36, 0, 0), **claws(free=(17, 26, 14), palm=(0.8, 0.3, -0.3), pup=(-0.2, -0.2, 0.9)), jaw=0.5); c.shake(0.52, 0.86, 'free', 0.6, 0.05); c.shake(0.52, 0.86, 'c', 0.6, 0.05); c(0.92, 'out', at=(-3, 0, 15), hip=(-0.12, 0, 0), chest=(-0.40, 0, 0), head=(-0.52, 0, 0), **claws(free=(7, 23, 62), palm=(0.2, 0.2, 0.95), pup=(-0.7, -0.4, 0.3), eF=(-0.4, 1, -0.3)), jaw=1.0)
    c(1.16, None, at=(-3, 0, 14)); c.shake(0.92, 1.18, 'head', 0.04, 0.05); c(1.5, None, **WREST)


    # --- How he comes (3.2 s, BossShow.cs: a hand out of the grave at 0.95, on his feet at 1.95, his staff brought down at 2.3) ---
    c = m.clip('Spawn', 3.2); GRAVE = dict(on=OPEN, at=(0, 0, 0), hip=(0.05, 0, 0), chest=(-0.05, 0.25, -0.12), head=(-0.55, 0, 0), free=(6, 13, 60), palm=(0.2, 0.1, 0.98), pup=(0.9, 0, -0.2), eF=(-0.3, 1, 0.2), st=(-90, 88, 12), c=(3, -17, 14), jaw=0.3, orb=0, lit=0, glow=0.2, flare=0.7)
    c(0.0, **GRAVE); c(1.05, None, **GRAVE); c.shake(0.8, 1.2, 'free', (0.8, 0.8, 1.2), 0.06); c(1.24, None, free=(17, 19, 50), palm=(0.7, 0.1, -0.7), pup=(-0.7, 0, -0.7), glow=1)           # (the hand finds the edge)
    c(1.52, 'fall', free=(19, 19, 16), palm=(0.6, 0.1, -0.8), chest=(0.42, 0.10, 0), hip=(0.28, 0, 0), head=(-0.10, 0, 0), eF=(-0.5, 1, 0.4), jaw=0.6, c=(8, -18, 20), st=(-70, 84, 4)); c(1.84, None, at=(0, 0, 0.5), chest=(0.46, 0, 0), head=(0.40, 0, 0), flare=1.1, lit=0.2)
    c(2.00, None, on=OPEN, at=(-1, 0, 8), hip=(-0.05, 0, 0), chest=(-0.20, 0, 0), head=(-0.30, 0, 0), free=(12, 2, 46), palm=(0, -0.8, 0.5), pup=(-0.9, 0, 0), eF=(0.1, 1, -0.2), st=(-20, 86, 0), c=(13, -8, 42), eG=(-0.2, -1, -0.4), jaw=0.9, lit=1); c(2.04, None, on=SHAFT, slide=8)
    c(2.18, 'hit', at=(-1, 0, 10), st=(0, 88, 0), c=(13, -5, 47), chest=(-0.24, 0, 0), lit=1.6); SLAM = dict(BOTH, slide=8, st=(0, 88, 0), c=(16, -5, 25.2), at=(3, 0, 0.6), hip=(0.24, 0, 0), chest=(0.26, -0.06, 0), head=(0.14, 0, 0), jaw=0.8, lit=1.8, glow=1, eG=(0, -1, -0.4), eF=(0, 1, 0.1), flare=1.25)
    c(2.30, 'fall', **dict(SLAM, lit=2.4, flare=1.5)); c(2.38, None, at=(3, 0, -1), chest=(0.34, 0, 0)); c(2.52, None, on=OPEN); c(2.74, None, **dict(WIDE, at=(-1, 0, 7), orb=2.0)); c.shake(2.6, 2.95, 'head', 0.04, 0.05); c(3.2, None, at=(0, 0, 5), jaw=0.5, free=(8, 27, 40), c=(7, -22, 31), st=(-75, 74, 0), chest=(-0.12, 0, 0), head=(-0.16, 0, 0), orb=1.3)

    # --- How he goes (3.2 s: struck, held up by his staff at 0.9, drawn up as the souls leave him from 1.5, the green fire at 2.2); `WDeath`: as the Wraith, which is how it mostly ends ---
    c = m.clip('Death', 3.2)
    c(0.0, 'kick', orb=0); c(0.10, None, on=OPEN, at=(-8, 0, 5), hip=(-0.24, 0.10, 0.08), chest=(-0.42, 0.22, 0.12), head=(-0.55, 0.15, 0.15), free=(0, 28, 42), palm=(0.4, 0.7, 0.5), pup=(0.3, -0.2, 0.9), st=(-104, 58, 0), c=(1, -25, 35), jaw=1, glow=1, lit=1.6, flare=1.2); c(0.36, None, at=(-7, 1.5, 2), hip=(-0.10, 0, -0.08), chest=(-0.15, 0.10, -0.12), head=(-0.2, 0, -0.1), st=(-90, 66, 0), c=(5, -22, 32), jaw=0.7, lit=0.5)
    c(0.64, None, at=(0, 0, 0), hip=(0.25, 0, 0.05), chest=(0.32, 0, 0.05), head=(0.2, 0, 0.1), free=(15, 2, 28), palm=(-0.3, -0.85, 0.3), pup=(-0.9, 0.3, 0), eF=(0.1, 0.9, -0.6), st=(-10, 84, 0), c=(18, -11, 30)); c(0.90, 'fall', **dict(BOWED, at=(2, 0, -6), chest=(0.60, 0, 0.05), glow=0.1)); c(0.98, None, at=(2, 0, -7), chest=(0.66, 0, 0.05), head=(0.5, 0, 0.1)); c(1.30, None, at=(1, 0, -4), chest=(0.40, 0, 0), head=(0.1, 0, 0), jaw=0.5, glow=-1)
    c(1.52, 'kick', at=(-2, 0, 4), hip=(-0.10, 0, 0), chest=(-0.40, 0, 0), head=(-0.62, 0, 0.08), free=(-3, 27, 46), palm=(0.1, 0.5, 0.85), pup=(0.9, 0, -0.1), eF=(-0.6, 0.6, -0.6), st=(-100, 62, 0), c=(-1, -25, 40), eG=(-0.6, -0.6, -0.6), jaw=1, glow=1, lit=2.2, flare=0.8); c(2.05, None, at=(-3, 0, 12), chest=(-0.50, 0, 0), head=(-0.72, 0, -0.08), free=(-4, 26, 49), c=(-2, -24, 43), flare=0.55)
    c.shake(1.5, 2.2, 'at', (0.7, 0.7, 0.4), 0.045); c.shake(1.5, 2.2, 'free', 0.7, 0.05); c.shake(1.5, 2.2, 'head', 0.05, 0.05); c(2.30, None, at=(-3, 0, 16), flare=0.3, glow=1.5, lit=3); c(3.2, None, at=(-3, 0, 18))
    c = m.clip('WDeath', 3.2); c(0.0, 'kick', **WREST)
    c(0.10, None, at=(-8, 0, 10), hip=(-0.20, 0.10, 0.08), chest=(-0.45, 0.2, 0.12), head=(-0.55, 0.1, 0.15), **claws(free=(0, 30, 46), palm=(0.2, 0.6, 0.7), pup=(0.3, -0.7, 0.5), eF=(-0.6, 0.6, -0.6)), jaw=1, glow=1, orb=0); c.shake(0.05, 0.5, 'head', 0.07, 0.05)
    c(0.52, None, at=(1, 0, 3), hip=(0.20, 0, -0.05), chest=(0.42, 0, -0.08), head=(0.15, 0, 0), **claws(free=(15, 7, 30), palm=(-0.3, -0.85, 0.3), pup=(-0.9, 0.3, 0), eF=(0.1, 1, -0.5)), jaw=0.6); c(0.76, None, at=(0, 0, 7), chest=(0.20, 0, 0.05), head=(-0.1, 0, 0), **claws(free=(18, 21, 40), palm=(0.6, 0.2, 0.7), pup=(-0.3, -0.6, 0.6), eF=(-0.4, 1, 0)))      # (both claws on its soul)
    c(0.92, 'fall', at=(3, 0, -3), hip=(0.34, 0, 0), chest=(0.52, 0, 0), head=(-0.20, 0, 0), **claws(free=(19, 23, 7), palm=(0.5, 0.2, -0.85), pup=(-0.8, -0.3, -0.4), eF=(-0.5, 1, 0.5)), jaw=0.9); c(1.30, None, at=(2, 0, 0), chest=(0.42, 0, 0), head=(-0.45, 0, 0.1)); c.shake(1.0, 1.55, 'at', (0.6, 0.6, 0.4), 0.05)      # (dug into the floor, holding on)
    c(1.66, 'fall', at=(-2, 0, 15), hip=(-0.10, 0, 0), chest=(-0.10, 0, 0), head=(-0.62, 0, -0.1), **claws(free=(10, 22, 16), palm=(0.3, 0.2, -0.9), pup=(-0.8, -0.3, -0.3), eF=(-0.6, 0.9, 0.2)), jaw=1); c(1.94, None, at=(-3, 0, 20), chest=(-0.52, 0, 0), head=(-0.80, 0, 0.08), **claws(free=(-4, 31, 50), palm=(-0.1, 0.6, 0.75), pup=(0.5, -0.6, 0.4), eF=(-0.6, 0.4, -0.7)))
    c.shake(1.66, 2.3, 'free', 0.8, 0.05); c.shake(1.66, 2.3, 'c', 0.8, 0.05); c.shake(1.66, 2.3, 'head', 0.06, 0.05); c(2.30, None, at=(-3, 0, 26)); c(3.2, None, at=(-3, 0, 28))


def main(out):
    m = Lich(REST); clips(m); m.lay(); v = m.pose(); m.travel(v['whirl'][:, 0]); n = m.last
    COLS = 24; robe = m.sheet(m.ROBE, 29.0, 1.0, 9, np.arange(COLS) * 2 * pi / COLS); mantle = m.sheet(m.MANTLE, 37.0, 27.5, 3, np.linspace(0.52, 2 * pi - 0.52, 25)); shroud = m.sheet(m.SHROUD, 40.0, -3.0, 12, np.linspace(1.10, 2 * pi - 1.10, 25))
    hung = [(robe, True, (1.0, 0.25)), (mantle, False, (1.0, 0.45, 0.12)), (shroud, False, (1.0, 0.4, 0.08))]
    r, c, w = [np.zeros((n,) + s.shape) for s, _, _ in hung] if os.environ.get('CLOTH') == '0' else m.cloth(hung)
    if os.environ.get('BLEND'): bpy.ops.wm.save_as_mainfile(filepath=os.path.abspath(os.environ['BLEND']))
    # six rows of 13 columns: the robe's four (round to its first column again), then the mantle's two; for the Wraith all six are the shroud's
    loose = np.concatenate([np.concatenate([r, r[:, :, :1]], 2)[:, [2, 4, 6, 9]][:, :, ::2], c[:, [2, 3]][:, :, ::2]], 1); loose[m.wraith] = w[m.wraith][:, 2::2, ::2]
    m.save(out, np.hstack([v[k] for k in CHANNELS]), (m.on > 0).astype(np.uint8), loose)
    s = ~m.wraith; print('  the robe goes at most %.1f units from its place on him, the mantle %.1f, the shroud %.1f' % (np.abs(r[s]).max(initial=0), np.abs(c[s]).max(initial=0), np.abs(w[~s]).max(initial=0)))


if __name__ == '__main__': main(sys.argv[1])
