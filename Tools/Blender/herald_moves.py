"""The Storm Herald's moves, animated in Blender: every attack from its wind-up to its follow-through, his robe and half cape simulated as cloth, in the Gale's wind too.
`Tools/Blender/build.sh heraldmoves` writes Assets/Resources/Models/HeraldMoves.bytes, played by Game/Views/Models/HeraldMoves.cs on the parts of herald.py. A clip whose
name ends in R or L has the Gale blowing to his right or left (Front: the storm front goes that way). BLEND=<file.blend> saves the rig, its keys and the cloth too, to look at.

An attack lands on a set frame, and the game plays each clip so that frame falls on it (HeraldMoves.cs has the same times):
  Volley at 0 (three shots; their lanes show 0.3 before)   Strikes at 0 (marked), 1.1 (they strike)   Rods at 0.4 (marked), 1.4 (they land)
  Arcs at 0 and halfway (they flicker), 0.6 later (they fire)   Clap at 0 (a ring)   CrossR/L at 0 and halfway (five shots)   BallR/L at 0 (three balls)
  DownR/L at 0 (a row marked), 0.8 (the first strikes), every 0.25 (the next), 2.05 (the sixth)   FrontR/L at 0 and halfway (a column strikes)
  Rain at 0 and halfway (strikes marked)   Cage at 0.4 (rods marked), 1.4 (they land)   Shut at 0 and halfway (the arcs flicker), 0.5 later (they fire)   Eyeborn at 0.3 (strikes marked)
  Eye at 0 (marked), 1.1 (they strike)   and for his left arm alone, over the others: Point at 0 (the Conductor is marked), 3.0 (the charge goes off), Cast at 0 (three shots)

The controls (the figure's frame: x ahead, y to his left, z up; angles as BmBone.Turn has them):
  at (x, y, z off his place), hip (forward, to his left, tipped to his right): what is under the robe; flare: how wide that is
  chest (forward, left, right: on the hips), head (down, left, tipped to his right: its own, whatever his back does)
  st: his staff in degrees: which way it points (0 ahead, 90 to his left), how far up, and how far out along it from c its middle is; wheel: how far round it has spun, about ax
  onR, on: what each hand does: OPEN (at right, free; rp, palm: which way its fingers go; ru, pup: which way its palm faces), SHAFT (closed round the staff, sr, sl along
  it), CLOSED (a fist at the same place, its knuckles across rp, palm); eG, eF: which way the elbows go (right, left)
  orb (the spark over his left palm), knead (the ball of lightning between his hands), web (lightning strung from hand to hand, or off the staff's ends to his coils), lit (the
  light at the staff's head), sky (a bolt from the sky to it), crack (the floor alive round whichever end of the staff is on it, else round him), charge (lightning crawling over
  him), whirl: how far round he has spun, to his left; gale: the wind, 1 to his left, -1 to his right"""
import math, os, sys
import numpy as np
from moves_kit import *
from reaper_moves import turned

pi = math.pi; W = lambda *a: np.array(a, float)
HIPS, WAIST, SHOULDER = W(0, 0, 24), W(0, 0, 26), W(0, 14, 38)         # (HeraldBlender.cs)
FIST = 3.2; ARM = 24.0
OPEN, SHAFT, CLOSED = 0, 1, 2
SIZES = dict(at=3, hip=3, chest=3, head=3, st=3, c=3, ax=3, wheel=1, sr=1, sl=1, onR=1, on=1, right=3, rp=3, ru=3, free=3, palm=3, pup=3, eG=3, eF=3, orb=1, knead=1, web=1, lit=1, sky=1, crack=1, charge=1, whirl=1, flare=1, gale=1)
CHANNELS = ('at', 'hip', 'chest', 'head', 'staff', 'rod', 'right', 'rp', 'ru', 'free', 'palm', 'pup', 'eG', 'eF', 'orb', 'knead', 'web', 'lit', 'sky', 'crack', 'charge', 'whirl')
norm = lambda d: d / np.maximum(1e-9, np.linalg.norm(d, axis=1, keepdims=True))


class Herald(Rig):
    STEPS = ('on', 'onR')
    def __init__(self, rest):
        super().__init__('Herald', rest); self.obs = {c: self.empty(c, self.world) for c in SIZES}
        self.hips = self.empty('hips', self.world); self.chest = self.empty('ribs', self.hips)
    def where(self, chan): return [(self.obs[chan], 'location', i) for i in range(SIZES[chan])]

    def pose(self):
        self.v = v = {c: self.every(c) for c in SIZES}; n = self.last; to = lambda M, o, p: np.einsum('nij,j->ni', M, p) + o
        self.Mh = turned(*v['hip'].T); self.oh = v['at'] + HIPS; self.Mc = self.Mh @ turned(*v['chest'].T); self.oc = to(self.Mh, self.oh, WAIST - HIPS)
        az, el = np.radians(v['st'][:, :2]).T; rod = np.stack([np.cos(az) * np.cos(el), np.sin(az) * np.cos(el), np.sin(el)], 1)
        ax = norm(v['ax']); th = v['wheel']; rod = rod * np.cos(th) + np.cross(ax, rod) * np.sin(th) + ax * (ax * rod).sum(1, keepdims=True) * (1 - np.cos(th))
        v['rod'] = rod; v['staff'] = v['at'] + v['c'] + rod * v['st'][:, 2:]; self.stretch = {}; self.arms = {}; self.on = np.zeros(n, int)
        for bit, (name, s, on, spot, way, face, along, bend) in enumerate((('right', -1, 'onR', 'right', 'rp', 'ru', 'sr', 'eG'), ('left', 1, 'on', 'free', 'palm', 'pup', 'sl', 'eF'))):
            on = np.round(v[on][:, 0]).astype(int); hand = v['at'] + v[spot]; w = norm(v[way]); v[face] = norm(v[face]); spots = [hand, v['staff'] + rod * v[along], hand]; ways = [w, rod, w]
            v[spot] = np.choose(on[:, None], spots); v[way] = np.choose(on[:, None], ways)
            for i in range(1, n):  # (taking hold and letting go: over a few frames)
                if on[i] != on[i - 1]:
                    for j in range(min(5, n - i)):
                        k = (j + 1) / 6; k = k * k * (3 - 2 * k)
                        for out, of in ((v[spot], spots), (v[way], ways)): out[i + j] = of[on[i - 1]][i + j] * (1 - k) + out[i + j] * k
            self.on |= ((on > 0) * 1 + (on == SHAFT) * 4) << bit
            fist = on > 0; sh = to(self.Mc, self.oc, SHOULDER * W(1, s, 1) - WAIST); d = v[spot] - sh; far = np.linalg.norm(d, axis=1); self.stretch[name] = far / (ARM + FIST * fist)
            u = d / far[:, None]; b = v[bend]; out = norm(b - u * (b * u).sum(1, keepdims=True)); half = 12.0 + FIST / 2 * fist; self.arms[name] = np.stack([sh, sh + u * np.minimum(far / 2, half)[:, None] + out * np.sqrt(np.maximum(0, half ** 2 - (far / 2) ** 2))[:, None]], 1)
        self.low = np.minimum(v['staff'][:, 2] - 32 * rod[:, 2], v['staff'][:, 2] + 36 * rod[:, 2]); return v

    # --- The cloth ---
    ROBE = [(0, 31, 7.6, 8.6, -0.2), (0.2, 26, 7.4, 8.6, -0.2), (0.5, 17, 10.0, 11.4, -0.8), (0.8, 7, 13.2, 14.4, -2.2), (1, 0.8, 16.4, 16.8, -4.0)]    # (herald.py)
    CAPE = [(0, 43.6, 5.0, 6.0, -0.6), (0.25, 41.0, 9.4, 13.0, -1.2), (0.6, 34.0, 13.0, 18.0, -3.0), (1, 20.0, 15.6, 20.4, -6.0)]
    def sheet(self, prof, z0, z1, rows, angles):
        """Rings of it at rest from `z0` down to `z1`, without its folds: its corners at those angles round him."""
        P = np.array(prof)[::-1]; z = np.linspace(z0, z1, rows + 1); a = np.linspace(-pi, 3 * pi, 1601); out = []
        for h in z: rx, ry, cx = (np.interp(h, P[:, 1], P[:, k]) for k in (2, 3, 4)); f = np.interp(angles, np.unwrap(np.arctan2(ry * np.sin(a), cx + rx * np.cos(a))), a); out.append(np.stack([cx + rx * np.cos(f), ry * np.sin(f), np.full(len(angles), h)], 1))
        return np.array(out)

    def cloth(self, robe, cape):
        """The robe hung on his hips, over a cone turned with them, and the half cape on his chest, over his ribs and arms; Blender's cloth in a restless air, or the Gale. How far
        each corner is from its place, in the frame of what it hangs on."""
        n = self.last; v = self.v; hung = []
        self.lay_all(self.hips, 'location', v['at'] + HIPS); self.lay_all(self.hips, 'rotation_euler', v['hip'][:, [2, 0, 1]]); self.chest.location = WAIST - HIPS; self.lay_all(self.chest, 'rotation_euler', v['chest'][:, [2, 0, 1]])
        # what they hang round: a cone under his waist, his ribs and shoulders, his arms
        a = np.linspace(0, 2 * pi, 20, endpoint=False); cone = [(27.5, 5.2, 6.1, -0.2), (24.0, 5.8, 6.8, -0.2), (17.0, 7.8, 9.0, -0.8), (9.0, 10.2, 11.0, -1.9), (3.5, 11.4, 11.8, -3.0), (2.0, 7.0, 7.0, -3.0)]
        P = [(cx + rx * math.cos(t), ry * math.sin(t), z - HIPS[2]) for z, rx, ry, cx in cone for t in a]; F = [(i * 20 + j, (i + 1) * 20 + j, (i + 1) * 20 + (j + 1) % 20, i * 20 + (j + 1) % 20) for i in range(len(cone) - 1) for j in range(20)] + [tuple(range(20)), tuple(range((len(cone) - 1) * 20, len(cone) * 20))[::-1]]
        m2 = bpy.data.meshes.new('under'); m2.from_pydata(P, [], F); under = bpy.data.objects.new('under', m2); self.scene.collection.objects.link(under); under.parent = self.hips
        for i in (0, 1): self.lay_dense(under, ('scale', i), v['flare'][:, 0])
        bpy.ops.mesh.primitive_uv_sphere_add(segments=20, ring_count=12, radius=1); ribs = bpy.context.object; ribs.name = 'chest'; ribs.parent = self.chest; ribs.location = (-0.6, 0, 34.0 - WAIST[2]); ribs.scale = (9.6, 14.2, 8.6)
        bpy.ops.mesh.primitive_plane_add(size=900); floor = bpy.context.object; floor.name = 'floor'
        for o in (under, ribs, floor): self.solid(o, 1)
        for name, line in self.arms.items(): self.capsule('arm ' + name, 2.6, np.stack([line[:, 0] + (line[:, 1] - line[:, 0]) * 0.35, line[:, 1]], 1))
        for kind, strength, size in (('TURBULENCE', 1.0, 1.1), ('WIND', 0.12, 0), ('WIND', GALE, 0)):
            bpy.ops.object.effector_add(type=kind, location=(-4, 0, 1)); f = bpy.context.object; f.field.strength = strength; f.field.flow = 0.2
            if kind == 'TURBULENCE': f.field.size = size; f.field.noise = 2.0; self.lay_dense(f, ('location', 2), 1 + np.arange(n) / FPS * 0.8); self.lay_dense(f, ('field.strength', 0), strength * (1 + 5 * np.abs(v['gale'][:, 0])))
            elif strength == GALE: f.rotation_euler = (-pi / 2 + 0.12, 0, 0); f.field.flow = 0.5; gust = 1 + 0.35 * np.sin(np.arange(n) / FPS * 7.1) + 0.25 * np.sin(np.arange(n) / FPS * 12.7 + 1); self.lay_dense(f, ('field.strength', 0), GALE * v['gale'][:, 0] * gust)
            else: f.rotation_euler = (0, -1.2, 0)
        for name, s, ring, held, on, joint in (('robe', robe, True, (1.0, 0.3), self.hips, HIPS), ('cape', cape, False, (1.0, 0.5, 0.15), self.chest, WAIST)):
            r, m = s.shape[:2]; faces = [(i * m + j, i * m + (j + 1) % m, (i + 1) * m + (j + 1) % m, (i + 1) * m + j) for i in range(r - 1) for j in range(m if ring else m - 1)]
            me = bpy.data.meshes.new(name); me.from_pydata([tuple(p - joint) for p in s.reshape(-1, 3)], [], faces); ob = bpy.data.objects.new(name, me); self.scene.collection.objects.link(ob); ob.parent = on
            g = ob.vertex_groups.new(name='pin')
            for i, w in enumerate(held): g.add(list(range(i * m, (i + 1) * m)), w, 'REPLACE')
            if not ring:  # (its two front edges are stiff with trim: they stay open over his chest)
                for i in range(len(held) - 1, r):
                    for j, w in ((0, 0.4), (1, 0.2), (m - 2, 0.2), (m - 1, 0.4)): g.add([i * m + j], w, 'REPLACE')
            md = ob.modifiers.new('Cloth', 'CLOTH'); k = md.settings; k.vertex_group_mass = 'pin'
            for key, val in dict(quality=6, mass=0.24, air_damping=1.3, tension_stiffness=18, compression_stiffness=18, shear_stiffness=5, bending_stiffness=0.7, tension_damping=6, compression_damping=6, shear_damping=4, bending_damping=0.7, pin_stiffness=5).items(): setattr(k, key, val)
            k.effector_weights.gravity = 0.55; md.collision_settings.use_collision = True; md.collision_settings.distance_min = 0.008; md.collision_settings.collision_quality = 2
            hung.append((ob, md, r * m, s, joint))
        return [(out.reshape(n, *s.shape) - (s - joint)) for out, (_, _, _, s, joint) in zip(self.simulate_all([h[:3] for h in hung]), hung)]

    def lay_all(self, o, path, val):
        for i in range(3): self.lay_dense(o, (path, i), val[:, i])

    def warn(self, a, b):
        out = ['  %s arm %.2f at %.2f' % (s, x[a:b].max(), x[a:b].argmax() / FPS) for s, x in self.stretch.items() if x[a:b].max() > 1.08]
        return ''.join(out + (['  staff %.1f under the floor at %.2f' % (-self.low[a:b].min(), self.low[a:b].argmin() / FPS)] if self.low[a:b].min() < -3.5 else []))


GALE = float(os.environ.get('GALE', 4.0))
UP = dict(onR=SHAFT, st=(-40, 84, 0), c=(12, -16.5, 30), sr=0, eG=(-0.6, -0.7, -1))                      # his staff upright at his side
PALM = dict(on=OPEN, free=(12, 14.5, 32), palm=(0.62, -0.25, 0.55), pup=(-0.5, 0, 0.85), eF=(-0.6, 0.7, -1), orb=0.9)
REST = dict(at=(0, 0, 2.6), hip=(0.02, 0, 0), chest=(0.04, 0, 0), head=(0, 0, 0), ax=(1, 0, 0), wheel=0, sl=-10, right=(12, -14.5, 32), rp=(0.62, 0.25, 0.55), ru=(-0.5, 0, 0.85), knead=0, web=0, lit=0.2, sky=0, crack=0, charge=0, whirl=0, flare=1, gale=0, **UP, **PALM)
BOTH = dict(on=SHAFT, orb=0)
FLOAT = dict(onR=OPEN, st=(-90, 87, 0), c=(-9, -32, 37), orb=0)                                          # let go: it hangs on its own lightning behind his shoulder


def hands(**k):
    """Both hands at once, given as the left one's (free, palm, pup, eF): the right the same, mirrored."""
    m = lambda p: (p[0], -p[1], p[2]); return dict(k, **{b: m(k[a]) for a, b in (('free', 'right'), ('palm', 'rp'), ('pup', 'ru'), ('eF', 'eG')) if a in k})


def clips(m):
    # --- Between attacks: the staff at his side, a spark turned over in his palm; in the Gale he leans into it, his robes streaming ---
    c = m.clip('Stand', 4.0, True)
    c(0.0, **REST); c(1.0, None, at=(0.4, -0.5, 3.8), hip=(0.04, -0.05, -0.02), chest=(0.02, -0.06, 0.02), head=(0.05, -0.18, -0.03), st=(-55, 82, 0), c=(12, -16.8, 30.6), free=(13, 14, 30.6), palm=(0.7, -0.1, 0.5))
    c(2.0, None, at=(0, 0, 4.6), hip=(0.0, 0, 0), chest=(0.08, 0, 0), head=(-0.05, -0.05, 0), st=(-40, 85, 0), c=(12.2, -16.4, 29.6), free=(11.5, 14, 34), orb=1.1)
    c(3.0, None, at=(-0.4, 0.5, 3.8), hip=(0.03, 0.05, 0.02), chest=(0.01, 0.07, -0.02), head=(0.04, 0.20, 0.04), st=(-30, 81, 0), c=(11.8, -16.2, 30.8), free=(12, 16, 32), palm=(0.5, 0.1, 0.65))
    for w, g in (('R', -1), ('L', 1)):
        c = m.clip('Stand' + w, 3.0, True); u = -g  # (u: upwind)
        LEAN = dict(gale=g, at=(1, 0, 2.2), hip=(0.10, 0, -0.10 * u), chest=(0.12, 0.06 * u, -0.08 * u), head=(0.06, 0.12 * u, -0.05 * u), st=(90 * u, 78, 0), c=(14, -15, 30), free=(10, 21, 27), palm=(0.6, 0.5, 0.3), pup=(-0.3, 0, 0.95), orb=0.8)
        c(0.0, **LEAN); c(0.8, None, at=(1.6, 0.8 * u, 1.6), hip=(0.13, 0, -0.14 * u), chest=(0.16, 0.10 * u, -0.11 * u), st=(90 * u, 75, 0), free=(10, 22, 29)); c(1.5, None, at=(0.8, 0, 2.8), hip=(0.07, 0, -0.07 * u), chest=(0.08, 0.02 * u, -0.06 * u), head=(0.0, 0.2 * u, -0.03 * u), free=(9, 22.5, 31), orb=1.1); c(2.3, None, at=(1.4, 0.6 * u, 1.8), hip=(0.12, 0, -0.12 * u), chest=(0.14, 0.08 * u, -0.10 * u))

    # --- The volley of a breather: the staff drawn back, its lanes out (-0.3), and thrust at them (0) ---
    for w, g in (('', 0), ('R', -1), ('L', 1)):
        c = m.clip('Volley' + w, 1.0, True); u = -g
        c(0.0, 'kick', gale=g, st=(-3, 5, 0), c=(23, -7, 35.5), eG=(-0.2, -1, -0.5), at=(6, 0, 1.4), hip=(0.16, 0.24, -0.06 * u), chest=(0.20, 0.40, -0.04 * u), head=(-0.12, 0, 0), free=(-6, 23, 31), palm=(-0.5, 0.7, 0.1), pup=(-0.2, -0.3, 0.9), eF=(-0.6, 0.7, -0.6), orb=0, lit=2.2, flare=1.12)
        c(0.10, None, st=(-2, 2, 0), c=(24, -6.6, 34.6), at=(6.8, 0, 1.0), chest=(0.24, 0.46, -0.04 * u)); c(0.32, None, st=(-16, 20, 0), c=(17, -12, 31), at=(3, 0, 2.2), hip=(0.08, 0.08, -0.08 * u), chest=(0.10, 0.12, -0.06 * u), head=(0, 0, 0), free=(8, 19, 30), palm=(0.4, 0.4, 0.5), lit=0.5, flare=1)
        c(0.64, None, st=(-6, 9, 0), c=(0, -19, 32.5), eG=(-0.8, -0.7, 0), at=(-4, 0, 2.2), hip=(-0.05, -0.22, -0.06 * u), chest=(-0.04, -0.46, -0.05 * u), head=(-0.04, 0.06, 0), free=(20, 7, 36), palm=(0.9, -0.15, 0.25), pup=(0.1, -0.2, -1), eF=(-0.2, 1, -0.4), lit=1.0)
        c(0.90, 'hit', st=(-5, 7, 0), c=(-2, -19.4, 32.5), at=(-5, 0, 2.0), chest=(-0.05, -0.54, -0.05 * u), lit=1.7); c.shake(0.62, 0.90, 'c', 0.2, 0.05)

    # --- Strikes: the staff thrust at the sky, which answers (0); the charge drawn down into it, him straining under it; wrenched down as they strike (1.1) ---
    CALL = dict(on=OPEN, st=(-70, 86, 0), c=(6, -14.5, 49), eG=(-0.5, -0.9, 0.1), at=(-1, 0, 6.5), hip=(-0.06, 0, 0), chest=(-0.20, -0.06, 0), head=(-0.40, -0.10, 0), free=(6, 25, 27), palm=(0.4, 0.75, 0.3), pup=(-0.2, 0, 1), eF=(-0.6, 0.5, -0.9), orb=0.5, flare=1.18)
    CHOP = dict(on=CLOSED, st=(6, -14, 0), c=(17, -8, 31), eG=(-0.2, -1, -0.4), at=(3, 0, 0.6), hip=(0.26, 0.06, 0), chest=(0.30, 0.16, 0), head=(0.04, 0, 0), free=(12, 12, 22), palm=(0.2, -0.9, 0.2), eF=(-0.4, 1, -0.3), orb=0, flare=1.28)
    c = m.clip('Strikes', 1.8, True)
    c(0.0, 'kick', **CALL, lit=2.4, sky=1.3); c(0.13, None, sky=0, at=(-1, 0, 7.6), c=(6, -14.5, 50.4)); c(0.55, None, st=(-40, 80, 0), c=(4, -14.5, 49), free=(3, 26, 37), palm=(0.2, 0.6, 0.75), lit=1.3, charge=0.3, flare=1)
    c(0.96, 'hit', on=OPEN, at=(-2, 0, 8.4), hip=(-0.08, 0, 0), chest=(-0.30, -0.10, 0), head=(-0.46, -0.1, 0), st=(-20, 76, 0), c=(2.6, -14.5, 49.6), free=(1, 24, 47), palm=(0, 0.25, 0.95), pup=(0.5, -0.5, 0.2), orb=1.2, lit=2.0, charge=0.7, sky=0); c.shake(0.25, 1.02, 'c', 0.32, 0.05); c.shake(0.25, 1.02, 'chest', (0.012, 0.012, 0.012), 0.06)
    c(1.10, 'kick', **CHOP, lit=2.8, charge=0, sky=0.9); c(1.20, None, st=(4, -24, 0), c=(17.4, -8, 29.4), at=(3.4, 0, 0.2), hip=(0.30, 0.08, 0), chest=(0.36, 0.20, 0), sky=0); c(1.45, None, on=OPEN, st=(-60, 48, 0), c=(13, -15, 28), at=(1, 0, 1.6), hip=(0.12, 0, 0), chest=(0.16, -0.05, 0), head=(0, 0, 0), free=(14, 13, 27), palm=(0.7, -0.1, 0.2), pup=(-0.3, 0, 0.9), lit=0.5, flare=0.95)
    c(1.67, 'hit', st=(-60, 70, 0), c=(11, -17, 29.6), at=(1, 0, -0.6), hip=(0.20, -0.06, 0), chest=(0.30, -0.12, 0), head=(0.10, 0, 0), free=(13, 12, 24))

    # --- The rods: the staff heaved up in both hands as their spots are marked (0.4), held there while they fall, and driven into the floor as they land (1.4) ---
    c = m.clip('Rods', 1.9)
    c(0.0); c(0.22, None, on=SHAFT, sl=-11, orb=0, st=(-20, 80, 0), c=(14, -6, 30.4), at=(0, 0, 0.4), hip=(0.14, 0, 0), chest=(0.24, 0, 0), head=(0.10, 0, 0), eG=(-0.3, -1, -0.5), eF=(-0.2, 1, -0.4)); c(0.28, 'hit')
    c(0.40, 'kick', st=(-6, 87, 0), c=(11, -4, 47), at=(-1, 0, 7), hip=(-0.05, 0, 0), chest=(-0.18, 0, 0), head=(-0.40, 0, 0), eG=(0.1, -1, 0.1), eF=(0.2, 1, 0.1), lit=2.2, sky=1.2, flare=1.12); c(0.53, None, sky=0, c=(11, -4, 48)); c(1.0, None, st=(180, 84, 0), c=(9.5, -4, 48.6), at=(-1.4, 0, 9.4), chest=(-0.22, 0, 0), lit=1.6, charge=0.4, flare=0.96)
    c(1.26, 'hit', at=(-2, 0, 10), c=(8.6, -4, 49), chest=(-0.26, 0, 0), lit=2.0, charge=0.6); c.shake(0.5, 1.26, 'c', 0.28, 0.05)
    c(1.40, 'kick', st=(0, 89, 0), c=(17.5, -4, 28.6), at=(3, 0, 0.2), hip=(0.28, 0, 0), chest=(0.34, 0, 0), head=(0.16, 0, 0), eG=(-0.1, -1, -0.3), eF=(0, 1, -0.1), lit=2.8, crack=1.8, charge=0, flare=1.36); c(1.48, None, c=(17.5, -4, 29.6), at=(3.4, 0, -0.8), hip=(0.32, 0, 0), chest=(0.40, 0, 0), head=(0.24, 0, 0))
    c(1.9, None, c=(16, -4, 30), at=(1, 0, 1.8), hip=(0.14, 0, 0), chest=(0.18, 0, 0), head=(0.02, 0, 0), lit=0.7, crack=0.5, flare=1)

    # --- Their arcs: the staff held level in both hands like the bar of a great switch, lightning off its ends to his coils; strained against (0), thrown over (0.6); then back (2.0) ---
    BAR = dict(onR=SHAFT, on=SHAFT, sr=11, sl=-11, orb=0, eG=(-0.3, -1, -0.5), eF=(-0.3, 1, -0.5))
    c = m.clip('Arcs', 2.8, True); c(0.0, **BAR)
    for t, s in ((0.0, 1), (1.4, -1)):
        c(t, None, st=(-90, -44 * s, 0), c=(15, 0, 34), at=(0, 0, 2.6), hip=(0.03, 0, 0.03 * s), chest=(0.06, 0, 0.05 * s), head=(-0.02, 0, 0), lit=0.5, web=0.5, flare=1)
        c(t + 0.48, 'hit', st=(-90, -58 * s, 0), c=(12.4, 0, 32), at=(-1.4, 0, 1.4), hip=(0.06, 0, 0.05 * s), chest=(0.16, -0.05 * s, 0.13 * s), head=(0.04, 0, 0.05 * s), lit=1.4, web=1.1, flare=0.94)
        c(t + 0.60, 'kick', st=(-90, 40 * s, 0), c=(17.6, 0, 38), at=(2, 0, 5.4), hip=(-0.02, 0, -0.04 * s), chest=(-0.10, 0.08 * s, -0.12 * s), head=(-0.18, 0, 0), lit=2.6, web=2.2, flare=1.24)
        c(t + 0.72, None, st=(-90, 56 * s, 0), web=2.0); c(t + 0.95, None, st=(-90, 47 * s, 0), c=(15.4, 0, 35), at=(0.4, 0, 3), chest=(0.03, 0, -0.06 * s), head=(-0.04, 0, 0), web=0.35, lit=0.6, flare=1)
        c.shake(t + 0.06, t + 0.56, 'c', 0.32, 0.05); c.shake(t + 0.06, t + 0.56, 'chest', (0.012, 0.012, 0.014), 0.06)

    # --- The thunderclap: the staff let go, his arms drawn wide with lightning strung between them, and his iron palms clapped together (0) ---
    c = m.clip('Clap', 1.5, True)
    c(0.0, 'kick', **FLOAT, **hands(free=(19.4, 2.3, 35), palm=(0.72, 0, 0.7), pup=(0, -1, 0), eF=(-0.2, 1, -0.4)), on=OPEN, at=(3, 0, 1), hip=(0.16, 0, 0), chest=(0.24, 0, 0), head=(0.06, 0, 0), web=0, lit=1.6, crack=1.7, flare=1.36)
    c(0.09, None, **hands(free=(19.8, 2.3, 34)), at=(3.6, 0, 0.2), hip=(0.20, 0, 0), chest=(0.30, 0, 0)); c(0.28, None, **hands(free=(20, 7, 36.5), palm=(0.85, 0.1, 0.45), pup=(0.1, -1, 0.1)), at=(1, 0, 2.2), hip=(0.07, 0, 0), chest=(0.10, 0, 0), head=(0, 0, 0), web=0.8, lit=0.6, crack=0.2, flare=1.05)
    c(0.70, None, **hands(free=(13, 26, 40), palm=(0.55, 0.65, 0.5), pup=(0.6, -0.7, 0.1), eF=(-0.7, 0.5, -0.6)), at=(-1, 0, 4.2), hip=(-0.02, 0, 0), chest=(-0.12, 0, 0), head=(-0.12, 0, 0), web=1.1, crack=0, flare=0.98); c(1.14, None, **hands(free=(1, 33, 45), palm=(0.1, 0.85, 0.45), pup=(0.85, -0.2, 0.2), eF=(-0.8, 0.2, -0.5)), at=(-3, 0, 6.6), hip=(-0.08, 0, 0), chest=(-0.30, 0, 0), head=(-0.22, 0, 0), web=1.5, lit=1.1, charge=0.4, flare=0.92)
    c(1.36, 'hit', **hands(free=(-1, 33.4, 46)), at=(-3.6, 0, 7), chest=(-0.34, 0, 0), web=1.7, charge=0.6); c.shake(0.9, 1.36, 'free', 0.35, 0.05); c.shake(0.9, 1.36, 'right', 0.35, 0.05)

    # --- The crosswind: the staff swept into the wind like a scythe, in both hands (0), and back again (0.8), a fan of shots off each ---
    for w, g in (('R', -1), ('L', 1)):
        c = m.clip('Cross' + w, 1.6, True); u = -g; T = -0.10 * u
        c(0.0, 'kick', **BOTH, gale=g, sl=-9, st=(12 * u, 3, 0), c=(17, 1 * u, 33), eG=(-0.2, -1, -0.4), eF=(-0.2, 1, -0.4), at=(4, 1.5 * u, 1.4), hip=(0.14, 0.10 * u, T), chest=(0.18, 0.22 * u, T), head=(-0.10, -0.05 * u, 0), lit=2.2, flare=1.1)
        c(0.12, None, st=(64 * u, 10, 0), c=(13, 6 * u, 33), at=(3, 3 * u, 1.8), hip=(0.11, 0.28 * u, T), chest=(0.12, 0.50 * u, T), head=(-0.08, -0.02 * u, 0)); c(0.34, None, st=(92 * u, 30, 0), c=(10, 7 * u, 36), at=(0, 3 * u, 3), hip=(0.02, 0.30 * u, T), chest=(-0.02, 0.56 * u, T), lit=0.6, flare=1)
        c(0.54, None, st=(88 * u, 38, 0), c=(8.6, 7.4 * u, 38), at=(-2, 2 * u, 3.4), chest=(-0.06, 0.60 * u, T), head=(-0.08, 0.06 * u, 0), lit=1.1); c(0.70, 'hit', st=(94 * u, 36, 0), c=(8, 7.6 * u, 38.4), lit=1.6)
        c(0.80, 'kick', st=(-12 * u, -2, 0), c=(17, -1 * u, 32), at=(4, 0.5 * u, 1.2), hip=(0.16, -0.10 * u, T), chest=(0.20, -0.22 * u, T), head=(-0.10, 0.05 * u, 0), lit=2.2, flare=1.1)
        c(0.92, None, st=(-66 * u, -6, 0), c=(13.6, -6 * u, 31), at=(3, -1 * u, 1.0), hip=(0.14, -0.28 * u, T), chest=(0.18, -0.50 * u, T)); c(1.14, None, st=(-98 * u, 22, 0), c=(10.4, -7 * u, 35), at=(0.4, -1 * u, 2.6), hip=(0.04, -0.30 * u, T), chest=(0.02, -0.56 * u, T), lit=0.6, flare=1)
        c(1.34, None, st=(-94 * u, 36, 0), c=(8.6, -7.4 * u, 37.6), at=(-2, 0, 3.4), chest=(-0.06, -0.60 * u, T), head=(-0.08, -0.06 * u, 0), lit=1.1); c(1.50, 'hit', st=(-100 * u, 34, 0), c=(8, -7.6 * u, 38), lit=1.6)

    # --- The ball lightning: the staff let go; a ball kneaded between his palms, swelling (1.9 to 3.4), torn apart into three (0), which he plays out on their strings ---
    for w, g in (('R', -1), ('L', 1)):
        c = m.clip('Ball' + w, 3.5, True); u = -g; T = -0.09 * u
        c(0.0, 'kick', **FLOAT, **hands(free=(15, 25, 38), palm=(0.6, 0.7, 0.35), pup=(0.7, -0.5, 0.4), eF=(-0.6, 0.6, -0.6)), on=OPEN, gale=g, at=(4, 0, 6), hip=(0.04, 0, T), chest=(-0.14, 0, T), head=(-0.16, 0, 0), knead=0, web=0, lit=2, crack=0, flare=1.26)
        c(0.12, None, **hands(free=(8, 33, 37), palm=(0.3, 0.9, 0.25), pup=(0.7, -0.3, 0.6)), at=(3, 0, 7), chest=(-0.20, 0, T)); c(0.50, None, **hands(free=(14, 26, 35), palm=(0.75, 0.5, 0.1), pup=(0.1, 0, -1), eF=(-0.6, 0.8, 0)), at=(0.6, 0, 4.4), hip=(0.05, 0, T), chest=(0.02, 0, T), head=(-0.04, 0, 0), lit=0.6, flare=1)
        c(0.86, None, free=(16, 22, 42), right=(16, -23, 30), at=(0.6, 0, 3.6), chest=(0.05, 0.10, T + 0.08), head=(0, 0.16, 0)); c(1.22, None, free=(16, 23, 30), right=(16, -22, 42), at=(0.6, 0, 3.8), chest=(0.05, -0.10, T - 0.08), head=(0, -0.16, 0)); c(1.56, None, free=(17, 18, 39), right=(17, -19, 33), palm=(0.8, 0.1, 0.2), rp=(0.8, -0.1, 0.2), chest=(0.06, 0.04, T))
        c(1.90, None, **hands(free=(17, 8.5, 34), palm=(0.85, -0.05, 0.4), pup=(0, -1, 0.1), eF=(-0.4, 1, -0.5)), at=(0, 0, 2.6), hip=(0.06, 0, T), chest=(0.12, 0, T), head=(0.06, 0, 0), knead=0.3)
        c(2.30, None, free=(17, 6, 42), pup=(-0.05, -0.7, -0.75), palm=(0.85, -0.4, 0.3), right=(17, -7, 29), ru=(-0.05, 0.7, 0.75), rp=(0.9, 0.3, 0.1), knead=1.1, chest=(0.10, 0.05, T), charge=0.2); c(2.70, None, free=(17, 8.6, 30), pup=(-0.05, -0.65, 0.75), palm=(0.9, -0.3, 0.1), right=(17, -7.6, 43.6), ru=(-0.05, 0.6, -0.8), rp=(0.85, 0.4, 0.3), knead=1.9, chest=(0.10, -0.05, T), lit=0.9)
        c(3.06, None, **hands(free=(16.4, 10.4, 37.4), pup=(0, -1, 0), palm=(0.9, 0, 0.35)), at=(-0.6, 0, 3.4), chest=(0.05, 0, T), head=(0, 0, 0), knead=2.6, charge=0.5, lit=1.3); c(3.36, 'hit', **hands(free=(13.6, 9.6, 36)), at=(-2, 0, 1), hip=(0.12, 0, T), chest=(0.22, 0, T), head=(0.10, 0, 0), knead=2.9, charge=0.8, flare=0.9); c.shake(2.5, 3.40, 'free', (0.3, 0.45, 0.4), 0.05); c.shake(2.5, 3.40, 'right', (0.3, 0.45, 0.4), 0.05)

    # --- The downburst: the staff swung up over his head as the row is marked (0), hammered down upwind on its first strike (0.8) and dragged downwind through the rest, one thud each ---
    for w, g in (('R', -1), ('L', 1)):
        c = m.clip('Down' + w, 2.0, True); u = -g; low = lambda i: dict(st=((58 - 24 * i) * u, -28, 0), c=(15 - abs(i - 2.5) * 0.5, (6.5 - 2.7 * i) * u, 25), at=(3, (3 - 1.2 * i) * u, 0.4), hip=(0.26, (0.20 - 0.08 * i) * u, 0), chest=(0.32, (0.36 - 0.15 * i) * u, 0), head=(0.02, 0, 0))
        c(0.0, None, **BOTH, gale=g, sl=-10, eG=(-0.2, -1, -0.4), eF=(-0.2, 1, -0.4), **{**low(4.8), 'st': (-58 * u, -22, 0)}, lit=1.4, crack=0.4, flare=1); c(0.05, 'out', **low(5), crack=1.5, lit=1.9)
        c(0.30, None, st=(-52 * u, 58, 0), c=(13, -5 * u, 41), at=(0, -1 * u, 5), hip=(0, -0.12 * u, 0), chest=(-0.08, -0.22 * u, 0), head=(-0.24, 0, 0), eG=(0, -1, 0.1), eF=(0, 1, 0.1), lit=1.0, crack=0); c(0.44, None, st=(0, 76, 0), c=(10.5, -1 * u, 46.5), at=(-1.6, 0, 7.6), chest=(-0.20, 0, 0), head=(-0.30, 0, 0), sky=0.8, lit=1.8); c(0.52, None, sky=0)
        c(0.62, 'hit', st=(100 * u, 72, 0), c=(8.4, 4 * u, 47), at=(-2.4, 1.5 * u, 8), hip=(-0.04, 0.16 * u, 0), chest=(-0.24, 0.30 * u, 0), head=(-0.22, 0, 0), lit=2.2); c(0.80, 'kick', **low(0), eG=(-0.2, -1, -0.4), eF=(-0.2, 1, -0.4), lit=2.8, crack=2.0, flare=1.3)
        for i in range(1, 5):
            a, b = low(i - 0.45), low(i); a.update(st=(a['st'][0], -15, 0), c=(a['c'][0], a['c'][1], 28.5), at=(1.6, a['at'][1], 2.0), chest=(0.22, a['chest'][1], 0))
            c(0.8 + 0.25 * i - 0.10, 'hit', **a, crack=0.3, lit=1.2, flare=1.05); c(0.8 + 0.25 * i, 'kick', **b, crack=1.6, lit=2.1, flare=1.15)
        a = low(4.5); c(1.95, 'hit', **{**a, 'st': (a['st'][0], -15, 0), 'c': (a['c'][0], a['c'][1], 28.5)}, crack=0.3, lit=1.2)

    # --- The storm front: he has turned to where it strikes, and hauls it along by the staff, a heave a column (0 and 0.5), a bolt off each ---
    for w, d in (('R', -1), ('L', 1)):
        c = m.clip('Front' + w, 1.0, True); c(0.0, **BOTH)
        for t, k in ((0.0, 1.0), (0.5, 0.8)):
            c(t, 'kick', sl=-9, sr=5, eG=(-0.1, -1, -0.5), eF=(-0.1, 1, -0.5), st=(90 * d, 52, 0), c=(18, 4.5 * d * k, 32), at=(1.6, 3.4 * d * k, 1.0), hip=(0.16, 0.10 * d, -0.13 * d), chest=(0.14, 0.24 * d * k, -0.17 * d * k), head=(-0.06, 0.05 * d, -0.08 * d), lit=2.4, sky=0.9 * k, crack=1.2 * k, web=0, flare=1.16)
            c(t + 0.09, None, sky=0, st=(90 * d, 47, 0), c=(18, 5.4 * d * k, 31)); c(t + 0.27, None, st=(90 * d, 70, 0), c=(16.4, -1.5 * d, 35), at=(-0.4, 0.4 * d, 2.8), hip=(0.06, 0.02 * d, -0.06 * d), chest=(0.04, 0.04 * d, -0.06 * d), head=(-0.08, 0.10 * d, -0.04 * d), crack=0.2, lit=0.9, flare=1)
            c(t + 0.40, 'hit', st=(90 * d, 78, 0), c=(15.8, -3.4 * d, 36.6), at=(-1, -0.6 * d, 3.6), chest=(0.0, -0.04 * d, -0.02 * d), lit=1.4)

    # --- Strike rain: the staff let go before him, spun like a great wheel by the storm in it, and each volley beaten out of it with a palm: the left (0), the right (0.6) ---
    c = m.clip('Rain', 1.2, True); c.round = dict(wheel=(4 * pi,)); PUSH = dict(palm=(0.1, 0.1, 1), pup=(1, 0, 0.15), eF=(-0.4, 1, -0.5), rp=(0.1, -0.1, 1), ru=(1, 0, 0.15), eG=(-0.4, -1, -0.5))
    for i in range(5): c(0.3 * i - (0.001 if i == 4 else 0), 'line', wheel=pi * i)
    c(0.0, None, onR=OPEN, on=OPEN, orb=0, ax=(0.9, 0, 0.42), st=(90, 0, 0), **PUSH)
    for t, s in ((0.0, 1), (0.6, -1)):
        near, far = ('free', 'right') if s > 0 else ('right', 'free')
        c(t, 'kick', c=(29.5, 0, 42), at=(3, 0, 3.4), hip=(0.10, -0.10 * s, 0), chest=(0.12, -0.26 * s, 0), head=(-0.12, 0.04 * s, 0), lit=2.2, sky=1.0, flare=1.14, **{near: (20.5, 4 * s, 40), far: (8, -13 * s, 36)}); c(t + 0.10, None, sky=0)
        c(t + 0.30, None, c=(27, 0, 40), at=(1, 0, 2.6), hip=(0.06, 0, 0), chest=(0.04, 0, 0), head=(-0.06, 0, 0), lit=1.2, flare=1, **{near: (14, 11 * s, 36), far: (9, -14 * s, 38)}); c(t + 0.47, 'hit', at=(-1, 0, 3), chest=(-0.02, 0.24 * s, 0), hip=(0.02, 0.08 * s, 0), **{near: (9, 13 * s, 36), far: (7, -14 * s, 39)})

    # --- The rod cage: both hands flung up at its rods (0.4), closed on them, and hauled down with them (1.4); then crushed between his two hands (0.5, and 1.7 the other way up), the arcs biting ---
    c = m.clip('Cage', 1.8)
    c(0.0); c(0.24, None, **FLOAT, **hands(free=(14, 12, 25), palm=(0.7, 0.2, -0.4), pup=(0, -0.2, 0.9), eF=(-0.5, 0.9, -0.3)), on=OPEN, at=(0, 0, 0.6), hip=(0.14, 0, 0), chest=(0.24, 0, 0), head=(0.10, 0, 0)); c(0.29, 'hit')
    c(0.40, 'kick', **hands(free=(10, 18, 59), palm=(0.15, 0.1, 1), pup=(0.9, -0.3, 0), eF=(-0.2, 1, 0.2)), at=(-1, 0, 8), hip=(-0.06, 0, 0), chest=(-0.22, 0, 0), head=(-0.42, 0, 0), lit=2.0, sky=1.0, web=0.6, flare=1.15); c(0.53, None, sky=0); c(1.02, None, **hands(free=(9, 17, 60)), at=(-1.4, 0, 10), chest=(-0.26, 0, 0), web=1.2, charge=0.5, flare=0.96); c.shake(0.5, 1.26, 'free', 0.4, 0.05); c.shake(0.5, 1.26, 'right', 0.4, 0.05)
    c(1.20, 'hit', on=CLOSED, onR=CLOSED, **hands(free=(9, 17, 61), palm=(0.1, -1, 0.1)), web=1.4); c(1.40, 'kick', **hands(free=(16, 11, 22), palm=(0.1, -1, 0.1), eF=(-0.4, 1, 0)), at=(3, 0, 0.2), hip=(0.26, 0, 0), chest=(0.36, 0, 0), head=(0.12, 0, 0), web=0, charge=0, crack=2.0, lit=2.2, flare=1.34); c(1.49, None, **hands(free=(16, 11, 20.6)), at=(3.4, 0, -0.6))
    def grip(k, wide, high):
        """His hands out before him, clawed, either side of what they crush: the left one (k 1) or the right (-1) above."""
        u, w = (math.sin(0.6), -math.cos(0.6)); hi = ((17.5, k * wide, 35 + high), (0.72, -0.35 * k, 0.25), (0.1, w * k, -u), (-0.5, k, 0.1)); lo = ((17.5, -k * wide, 35 - high), (0.8, 0.3 * k, 0.2), (0.1, -w * k, u), (-0.5, -k, -0.6))
        l, r = (hi, lo) if k > 0 else (lo, hi); return dict(free=l[0], palm=l[1], pup=l[2], eF=l[3], right=r[0], rp=r[1], ru=r[2], eG=r[3])
    c(1.8, None, on=OPEN, onR=OPEN, **grip(1, 19, 9), at=(0.4, 0, 2.6), hip=(0.06, 0, 0), chest=(0.04, 0.05, -0.05), head=(0, 0, 0), web=0.7, crack=0, lit=0.7, flare=1)
    c = m.clip('Shut', 2.4, True); c(0.0, **{**FLOAT, 'on': OPEN})
    for t, k in ((0.0, 1), (1.2, -1)):
        c(t, None, **grip(k, 19, 9), at=(0.4, 0, 2.6), hip=(0.06, 0, 0), chest=(0.04, 0.05 * k, -0.05 * k), head=(-0.02, 0, 0), web=0.8, lit=0.7, charge=0, crack=0, flare=1); c(t + 0.38, 'hit', **grip(k, 23, 11), at=(-1, 0, 3.6), chest=(-0.06, 0.08 * k, -0.09 * k), web=1.6, charge=0.4, lit=1.5); c.shake(t + 0.05, t + 0.44, 'free', 0.35, 0.05); c.shake(t + 0.05, t + 0.44, 'right', 0.35, 0.05)
        c(t + 0.50, 'kick', **grip(k, 3.4, 3.4), at=(2.4, 0, 0.6), hip=(0.18, 0, 0), chest=(0.24, -0.10 * k, 0.05 * k), head=(0.04, 0, 0), web=2.4, knead=1.1, charge=0, crack=1.3, lit=2.3, flare=1.26); c(t + 0.62, None, **grip(k, 3, 3), knead=0.7); c(t + 0.80, None, web=0.6, knead=0, crack=0.2)
        c.shake(t + 0.52, t + 0.80, 'free', 0.35, 0.05); c.shake(t + 0.52, t + 0.80, 'right', 0.35, 0.05); c(t + 1.02, None, **grip(-k, 16, 7), at=(0, 0, 3), hip=(0.06, 0, 0), chest=(0.05, -0.03 * k, 0.03 * k), head=(-0.02, 0, 0), web=0.6, lit=0.6, flare=1)

    # --- His left arm alone: thrown out at the Conductor (0; the game turns it to where they are), and clenched as the charge goes off (3.0). The last stand's volleys, hurled ---
    c = m.clip('Point', 3.3)
    c(0.0, 'kick', on=OPEN, free=(17, 14, 41), palm=(1, 0, 0.05), pup=(0, -0.2, -1), eF=(-0.3, 0.9, -0.6), orb=0); c(0.10, None, free=(23.4, 14, 41.6)); c(0.30, None, free=(22.6, 14, 41)); c(2.4, None, free=(22.6, 14, 41.6), orb=1.0); c.shake(0.3, 2.9, 'free', 0.25, 0.06)
    c(2.84, 'hit', free=(17, 15, 47), palm=(0.6, 0, 0.8), orb=1.7); c(2.96, 'hold', on=CLOSED); c(3.0, 'kick', free=(15, 12, 27), palm=(0, -1, 0.1), eF=(-0.4, 1, -0.4), orb=0); c(3.10, None, free=(14, 12, 25)); c(3.3, None, free=(13, 13, 27))
    c = m.clip('Cast', 1.0, True)
    c(0.0, 'kick', on=OPEN, free=(23, 8, 39), palm=(1, -0.1, 0.05), pup=(0.1, 0, 1), eF=(-0.1, 1, -0.2), orb=0); c(0.10, None, free=(20, 0, 30), palm=(0.8, -0.5, -0.3)); c(0.30, None, free=(13, 13, 30), palm=(0.4, 0, 0.7), pup=(-0.7, 0, 0.6), orb=0.3); c(0.66, None, free=(-6, 22, 47), palm=(-0.3, 0.3, 0.9), pup=(-0.9, 0, -0.3), eF=(-0.3, 1, 0.1), orb=1.5); c(0.88, 'hit', free=(-7, 21, 48), orb=1.8); c.shake(0.62, 0.88, 'free', 0.3, 0.05)

    # --- His phase changes (2 s): he draws the wind in under his cape until it bursts out of him; he calls the sky down on himself, three bolts of it ---
    WRAP = dict(on=OPEN, at=(0, 0, -0.6), hip=(0.24, 0, 0), chest=(0.44, 0, 0), head=(0.34, 0, 0), free=(14, 0, 30), palm=(0.2, -0.9, 0.4), pup=(-0.95, -0.1, 0.1), eF=(0.2, 1, -0.6), st=(-15, 82, 0), c=(15, -10, 32), eG=(-0.2, -1, -0.5), orb=0, lit=0.3, flare=0.8)
    WIDE = dict(on=OPEN, at=(-1, 0, 11), hip=(-0.08, 0, 0), chest=(-0.30, 0, 0), head=(-0.42, 0, 0), free=(3, 32, 45), palm=(0.2, 0.8, 0.55), pup=(0.4, -0.4, 0.8), eF=(-0.7, 0.2, -0.8), st=(-90, 68, 0), c=(4, -28, 40), eG=(-0.7, -0.2, -0.8), orb=1.5, lit=2.4, sky=1.4, flare=1.35)
    c = m.clip('ToGale', 2.0)
    c(0.0, 'kick'); c(0.10, None, at=(-4, 0, 3.4), hip=(-0.14, 0.05, 0.05), chest=(-0.24, 0.10, 0.06), head=(-0.30, 0, 0.05), free=(4, 26, 38), palm=(0.4, 0.7, 0.4), st=(-100, 66, 0), c=(4, -23, 33), orb=0); c(0.42, None, **WRAP, charge=0.3)
    c(1.00, None, at=(0, 0, -1.4), hip=(0.28, 0.05, 0.04), chest=(0.52, 0.08, 0.05), head=(0.40, 0, 0.05), charge=0.9, flare=0.72, gale=0.15, lit=0.9); c(1.40, None, at=(0, 0, -2), hip=(0.28, -0.05, -0.04), chest=(0.54, -0.08, -0.05), charge=1.3, flare=0.68, lit=1.5); c(1.50, 'hit', gale=0.2, charge=1.4); c.shake(0.4, 1.56, 'chest', (0.03, 0.04, 0.03), 0.06); c.shake(0.4, 1.56, 'at', (0.45, 0.45, 0.2), 0.05)
    c(1.62, 'kick', **WIDE, gale=1.3, charge=0.4); c(1.78, None, sky=0, at=(-1, 0, 12), free=(4, 32, 46), charge=0); c(2.0, None, at=(0, 0, 8), hip=(0.02, 0, 0.06), chest=(-0.12, 0, 0.05), head=(-0.20, 0, 0), free=(8, 27, 38), c=(8, -24, 34), st=(-90, 74, 0), lit=0.8, orb=0.9, flare=1.1, gale=1)
    c = m.clip('ToSupercell', 2.0)
    c(0.0, 'kick'); c(0.05, None, on=SHAFT); c(0.10, None, sl=-11, orb=0, st=(-10, 80, 0), c=(13, -6, 29), at=(-3, 0, 1.4), hip=(-0.06, 0, 0.05), chest=(-0.06, 0, 0.06), head=(0.06, 0, 0.06), eG=(-0.3, -1, -0.5), eF=(-0.2, 1, -0.4)); c(0.42, None, st=(0, 88, 0), c=(11, -4, 47), at=(-1, 0, 8), hip=(-0.05, 0, 0), chest=(-0.16, 0, 0), head=(-0.40, 0, 0), eG=(0.1, -1, 0.1), eF=(0.2, 1, 0.1), lit=1.2, flare=1.1)
    for i, t in enumerate((0.60, 0.95, 1.25)):
        s = 1 - 2 * (i % 2); c(t - 0.05, 'hold', sky=0); c(t, 'out', sky=1.8, lit=3.0, charge=0.6 + 0.4 * i, crack=1.4, at=(1.5, 0, 6 + 2 * i), hip=(0.12, 0.06 * s, 0.06 * s), chest=(0.20, 0.10 * s, 0.10 * s), head=(0.10, 0, 0.10 * s), c=(12, -4, 42), flare=0.86); c(t + 0.10, None, sky=0); c(t + 0.18, None, at=(-1.4, 0, 9 + 2 * i), hip=(-0.08, 0, 0), chest=(-0.26, 0, 0), head=(-0.46, 0, 0), c=(10, -4, 47.6), lit=1.6, crack=0, flare=1.08)
    c.shake(0.56, 1.50, 'c', 0.5, 0.05); c.shake(0.56, 1.50, 'chest', (0.03, 0.03, 0.03), 0.05); c(1.54, 'hit', **{**WRAP, 'at': (0, 0, 5)}, charge=1.4); c(1.68, 'kick', **WIDE, charge=0.5); c(1.80, None, sky=0, at=(-1, 0, 12)); c(2.0, None, at=(0, 0, 8), hip=(0.02, 0, 0), chest=(-0.10, 0, 0), head=(-0.16, 0, 0), free=(8, 26, 36), c=(8, -23, 33), st=(-90, 76, 0), lit=0.8, orb=0.9, charge=0, flare=1.05)

    # --- His last stand: he folds up as the eye forms and flings himself open to it (0.3), a bolt standing on his staff; then the strikes called (0) and wrenched down (1.1) ---
    HUNG = dict(on=OPEN, st=(-80, 86, 0), c=(5, -16, 50), eG=(-0.5, -0.9, 0.1), at=(-1, 0, 13), hip=(-0.05, 0, 0), chest=(-0.20, -0.05, 0), head=(-0.28, 0, 0), free=(5, 28, 36), palm=(0.35, 0.8, 0.4), pup=(0.1, -0.2, 1), orb=1, lit=1.6, sky=0.45, charge=0.4, flare=0.86)
    c = m.clip('Eyeborn', 1.4)
    c(0.0, None, **WRAP, charge=0.8); c(0.17, 'hit', **{**WRAP, 'at': (0, 0, -1.4), 'chest': (0.54, 0, 0)}, charge=1.4); c(0.30, 'kick', **{**HUNG, 'lit': 3.0, 'sky': 1.8, 'flare': 1.3, 'free': (3, 32, 45), 'palm': (0.2, 0.8, 0.55)}); c(0.52, None, sky=0.6, at=(-1, 0, 15), lit=1.8, flare=0.95); c(1.28, 'hit', **{**HUNG, 'at': (-2, 0, 14.6), 'chest': (-0.28, -0.08, 0)}, ); c.shake(0.35, 1.28, 'c', 0.35, 0.05)
    c(1.4, None, st=(-20, 70, 0), c=(13, -13, 38), at=(1, 0, 10), chest=(0.08, 0.05, 0), hip=(0.08, 0, 0), head=(-0.04, 0, 0), sky=1.2, lit=2.6)
    c = m.clip('Eye', 2.0, True)
    c(0.0, 'kick', **{**HUNG, 'lit': 2.8, 'sky': 1.6, 'at': (-1, 0, 14), 'flare': 1.1}); c(0.16, None, sky=0.5, c=(5, -16, 51), at=(-1, 0, 15)); c(0.60, None, at=(-1, 0.8, 14), hip=(-0.05, 0.04, 0.03), chest=(-0.22, 0, 0.04), st=(-60, 82, 0), lit=1.6, flare=0.9); c(0.97, 'hit', at=(-2, 0, 14.6), chest=(-0.30, -0.10, 0), head=(-0.36, 0, 0), st=(-40, 80, 0), c=(3.4, -15.5, 50), lit=2.2, charge=0.7); c.shake(0.2, 1.02, 'c', 0.3, 0.05)
    c(1.10, 'kick', st=(-12, 58, 0), c=(16, -11, 35), eG=(-0.3, -1, -0.4), at=(2, 0, 9), hip=(0.14, 0.05, 0), chest=(0.18, 0.12, 0), head=(-0.02, 0, 0), sky=1.4, lit=3.0, charge=0.2, flare=1.24); c(1.22, None, st=(-10, 52, 0), c=(16.4, -11, 33.6), at=(2.4, 0, 8.2), sky=0.45); c(1.52, None, st=(-40, 74, 0), c=(12, -15, 36), at=(0.6, 0, 9.6), hip=(0.05, 0, 0), chest=(0.06, 0, 0), head=(-0.08, 0, 0), lit=1.2, flare=1); c(1.86, 'hit', st=(-60, 80, 0), c=(10, -16.5, 34), at=(0.4, 0, 8.6), hip=(0.10, -0.04, 0), chest=(0.16, -0.08, 0), head=(0.02, 0, 0), lit=1.4)


    # --- How he comes (2.8 s, BossShow.cs: the bolt that brings him at 0.7, a second to his raised staff at 2.2) and how he goes (2.9 s: his own lightning turns on him, 0.3 and 0.95; it lifts him, and takes him at 2.15) ---
    c = m.clip('Spawn', 2.8); KNEEL = dict(onR=SHAFT, on=OPEN, at=(0, 0, -9), hip=(0.30, -0.05, 0), chest=(0.62, -0.08, 0), head=(0.50, 0, 0), st=(-20, 86, 0), c=(16, -11, 31), eG=(-0.2, -1, -0.4), free=(14, 10, 14), palm=(0.4, 0, -0.9), pup=(-0.9, 0, -0.4), eF=(-0.4, 1, 0.3), orb=0, lit=0.2, flare=1.3)
    c(0.0, **KNEEL); c(0.62, None, **KNEEL); c(0.70, 'kick', **{**KNEEL, 'at': (0, 0, -10.5), 'chest': (0.72, -0.08, 0)}, sky=1.8, crack=1.4, charge=1.4); c(0.86, None, sky=0); c(1.05, None, charge=0.7, crack=0.3); c(1.12, None, at=(0, 0, -9), chest=(0.60, 0, 0), head=(0.30, 0, 0), lit=0.6, crack=0); c.shake(0.72, 1.2, 'chest', (0.02, 0.03, 0.03), 0.05)
    c(1.44, None, at=(0, 0, -7), chest=(0.42, 0, 0), head=(-0.25, 0, 0), charge=0.3, free=(16, 12, 17)); c(1.84, None, at=(0, 0, 3), hip=(0.05, 0, 0), chest=(0.06, 0.05, 0), head=(0.05, 0, 0), st=(-50, 82, 0), c=(12, -17, 32), eG=(-0.6, -0.7, -1), free=(9, 20, 29), palm=(0.5, 0.5, 0.3), pup=(-0.4, 0, 0.9), eF=(-0.6, 0.6, -0.9), flare=1.0, lit=1)
    c(2.06, None, at=(-1, 0, 6), hip=(-0.05, 0, 0), chest=(-0.18, -0.05, 0), head=(-0.40, 0, 0), st=(-70, 86, 0), c=(6, -14.5, 49), eG=(-0.5, -0.9, 0.1)); c(2.18, 'hit', c=(5.6, -14.5, 50.5), lit=1.6); c(2.20, 'kick', **{**WIDE, 'st': (-70, 84, 0), 'c': (5, -16, 50), 'at': (-1, 0, 9)}, charge=0.8, crack=0.8); c(2.36, None, sky=0, crack=0); c.shake(2.2, 2.55, 'c', 0.4, 0.05); c(2.8, None, at=(0, 0, 5), chest=(-0.08, 0, 0), head=(-0.10, 0, 0), free=(9, 25, 36), st=(-80, 80, 0), c=(9, -20, 34), eG=(-0.6, -0.7, -1), lit=0.7, orb=1.1, charge=0.1, flare=1.05)

    c = m.clip('Death', 2.9)
    c(0.0, 'kick', orb=0, knead=0, web=0, gale=0, wheel=0, onR=SHAFT); c(0.10, None, on=OPEN, at=(-7, 0, 4), hip=(-0.20, 0.10, 0.06), chest=(-0.36, 0.2, 0.10), head=(-0.45, 0.15, 0.1), free=(2, 29, 42), palm=(0.4, 0.7, 0.5), pup=(0.3, -0.2, 0.9), st=(-100, 62, 0), c=(3, -24, 34), lit=1, charge=0.4)
    for i, t in enumerate((0.30, 0.95)):
        s = 1 - 2 * i; c(t, 'out', sky=1.8, lit=3.0, charge=1.5, crack=1.4, at=(1 - 2 * i, 0, 1 - 7 * i), hip=(0.20, 0.08 * s, 0.08 * s), chest=(0.36, 0.14 * s, 0.14 * s), head=(0.20, 0, 0.15 * s), free=(13, 14, 24), palm=(0.3, -0.3, -0.8), pup=(-0.9, 0, -0.3), st=(-30, 84, 0), c=(13, -14, 31), flare=0.8); c(t + 0.12, None, sky=0); c(t + 0.24, None, at=(-3, 0, 4 - 6 * i), hip=(-0.08, 0, 0), chest=(-0.28, 0, 0.05 * s), head=(-0.42, 0, 0.1 * s), free=(5, 28, 38), palm=(0.3, 0.8, 0.4), pup=(0.2, -0.3, 0.9), c=(8, -21, 34), crack=0, charge=0.8, flare=1.15)
    c.shake(0.3, 2.15, 'at', (0.8, 0.8, 0.4), 0.045); c.shake(0.3, 2.15, 'head', 0.05, 0.05); c.shake(0.3, 2.15, 'free', 0.6, 0.05); c(1.30, None, onR=SHAFT, st=(-80, 78, 0), c=(6, -22, 34)); c(1.34, 'hold', onR=OPEN, right=(4, -30, 38), rp=(0.2, -0.8, 0.5), ru=(0.3, 0.4, 0.9))      # (the staff's gone from his hand: it hangs beside him)
    c(1.60, None, at=(-3, 0, 6), hip=(-0.12, 0, 0), chest=(-0.45, 0, 0), head=(-0.70, 0, 0.1), free=(-3, 31, 40), palm=(-0.1, 0.9, 0.3), pup=(0.4, 0, 0.9), right=(-3, -31, 40), rp=(-0.1, -0.9, 0.3), ru=(0.4, 0, 0.9), st=(-90, 84, 0), c=(-9, -36, 40), charge=1.4, flare=0.8); c(2.08, None, chest=(-0.55, 0, 0), head=(-0.85, 0, -0.1), st=(-90, 70, 0), c=(-14, -44, 48), charge=2.2, lit=3)
    c(2.15, 'kick', sky=2.2, charge=3, at=(-3, 0, 8), flare=1.3, free=(-2, 33, 46), right=(-2, -33, 46)); c(2.40, None, sky=0, charge=1, lit=0); c(2.9, None, charge=0)


def sudden(m):
    """Lightning comes from nowhere and stands a moment: a bolt from the sky, or the floor's, is held back until its own frame, and full for four more."""
    for c in m.clips:
        for chan in ('sky', 'crack'):
            keys = sorted((t, i, kw[chan]) for i, (t, _, kw) in enumerate(c.keys) if chan in kw); was = [keys[-1] if c.loops and keys else (0, 0, 0)] + keys
            for (t0, _, a), (t, _, b) in zip(was, keys):
                if b > a + 0.1:
                    end = t if t > 0 or not c.loops else c.length; t0 = t0 if t0 < end else 0
                    if end > 0: c(max(end - 0.034, (t0 + end) / 2), 'hold', **{chan: a})
                    c(t + 0.066, None, **{chan: b})


def main(out):
    m = Herald(REST); clips(m); sudden(m); m.lay(); v = m.pose(); m.travel(v['whirl'][:, 0]); n = m.last
    COLS = 24; robe = m.sheet(m.ROBE, 29.0, 1.0, 9, np.arange(COLS) * 2 * pi / COLS); cape = m.sheet(m.CAPE, 39.0, 20.0, 6, np.linspace(EDGE, 2 * pi - EDGE, 25))
    r, c = [np.zeros((n,) + s.shape) for s in (robe, cape)] if os.environ.get('CLOTH') == '0' else m.cloth(robe, cape)
    if os.environ.get('BLEND'): bpy.ops.wm.save_as_mainfile(filepath=os.path.abspath(os.environ['BLEND']))
    # seven rows of 13 columns: the robe's four (round to its first column again), then the cape's three
    loose = np.concatenate([np.concatenate([r, r[:, :, :1]], 2)[:, [2, 4, 6, 9]][:, :, ::2], c[:, [2, 4, 6]][:, :, ::2]], 1)
    m.save(out, np.hstack([v[k] for k in CHANNELS]), m.on.astype(np.uint8), loose)
    print('  the robe goes at most %.1f units from its place on him, the cape %.1f' % (np.abs(r).max(initial=0), np.abs(c).max(initial=0)))


EDGE = 1.25  # (where the cape's two edges are, round him from straight ahead)
if __name__ == '__main__': main(sys.argv[1])
