"""The Singularity's moves, animated in Blender: every attack from its wind-up to its follow-through. What is left of its cage are its six arms, its disc of light
is simulated as cloth and its rocks swing on its pull. `Tools/Blender/build.sh singularitymoves` writes Assets/Resources/Models/SingularityMoves.bytes, played by
Game/Views/Models/SingMoves.cs on the parts of singularity.py. BLEND=<file.blend> saves the rig, its keys and the disc too, to look at.

An attack lands on a set frame, and the game plays each clip so that frame falls on it (SingMoves.cs has the same times):
  Collapse, Spit, Boil, Throes at 0 (= the end: they go round; Boil halfway too)   Sling at 0 and 0.8 (one arm, then the other)   Seize at 0.5 (the cages shut)
  Aim, AimTwo at their end (the lasers fire)   White at 1.0 (it turns inside out)   Tear at 0.45 (the shards go)   FallIn at its end (the next phase), then Reborn

The controls (x ahead, y to its left, z up, from its middle; the camera looks from y -0.77, z 0.64):
  at: its middle, off (0, 0, 27); big: the hole; pull: which way it is stretched, and how far; lobes: into three; boil; lens: the light bent over it; flare, white
  n: the disc's pole; wide: how far out it goes; cup: its rim lifted along the pole; spin: how fast it goes round
  on: the pole the rocks go round; far: how far out they mean to be; go: how fast; sink: they fall in, one after another
  a0 .. a5: an arm: where its middle is (degrees round from ahead to its left, degrees up, how far out), which way it lies there (`lay`: 0 round it, 90 upright),
      `rake`: its far end swung out from the hole, 90 pointing straight out of it, and `roll` about its own length"""
import math, os, sys
import numpy as np
from moves_kit import *

pi = math.pi; W = lambda *a: np.array(a, float); ARMS = ['a%d' % i for i in range(6)]
BR, R0, R1 = 19.0, 20.6, 41.0                                                                 # (singularity.py: the hole, the disc's edges)
SIZES = dict(at=3, big=1, pull=3, lobes=1, boil=1, lens=1, flare=1, white=1, n=3, wide=1, cup=1, spin=1, on=3, far=1, go=1, sink=1, **{a: 6 for a in ARMS})
ROCKS = [38.0, 40, 35, 39, 33, 38, 45, 46, 45, 45]; NR = len(ROCKS); COLS, ROWS = 20, 4        # (OmenBlender.cs: SingRockFar; the disc's kept grid)
rnd = np.random.RandomState(4)


def turned(pitch, yaw, roll):
    """BmBone.Turn's axes as columns."""
    cp, sp, cy, sy, cr, sr = math.cos(pitch), math.sin(pitch), math.cos(yaw), math.sin(yaw), math.cos(roll), math.sin(roll)
    return np.array([[cy * cp, sy * cp, -sp], [-sy * cr + cy * sp * sr, cy * cr + sy * sp * sr, cp * sr], [sy * sr + cy * sp * cr, -cy * sr + sy * sp * cr, cp * cr]]).T


TO = W(0, -math.cos(math.radians(40)), math.sin(math.radians(40))); SCREEN = np.array([TO, W(1, 0, 0), np.cross(TO, W(1, 0, 0))]).T   # toward the camera, right, up the screen


def polar(p, along):
    """An arm at `p` lying `along`, flat against the hole, as its six numbers."""
    r = np.linalg.norm(p); u = p / r; az, el = math.atan2(u[1], u[0]), math.asin(u[2]); ea = W(-math.sin(az), math.cos(az), 0); ee = np.cross(u, ea)
    return [math.degrees(az), math.degrees(el), r, math.degrees(math.atan2(along @ ee, along @ ea)), 0, 0]


def hoop(M, a, r): return polar(M @ W(0, r * math.cos(a), r * math.sin(a)), M @ W(0, -math.sin(a), math.cos(a)))


HA = SCREEN @ turned(0.55, 0, 0) @ turned(0, 0, 0.25); HB = SCREEN @ turned(-0.80, 0, 0) @ turned(0, 0, -0.50)
HOME = [hoop(*k) for k in ((HA, 0.79, 32.5), (HA, 1.71, 32.5), (HA, 3.925, 32.5), (HB, 3.25, 38.5), (HB, 0.0, 38.5), (HB, 5.35, 38.5))]
near = lambda h, v, m=360: h + (v - h + m / 2) % m - m / 2


def arms(f, spin=0.0):
    """Six arms from `f(i)`: each number the way round nearest the arm's own at rest (it's the same end over end); then all `spin` degrees round."""
    out = {}
    for i in range(6):
        az, el, r, lay, rake, roll = f(i); lay = near(HOME[i][3], lay, 180 if rake == 0 else 360); out['a%d' % i] = (near(HOME[i][0], az) + spin, el, r, lay, rake, roll)
    return out


def moved(base, i, **kw):
    """One arm of a pose, some of its numbers changed (`d` first: by that much)."""
    v = list(base['a%d' % i]); names = ('az', 'el', 'r', 'lay', 'rake', 'roll')
    for k, x in kw.items():
        if k[0] == 'd' and k[1:] in names: v[names.index(k[1:])] += x
        else: v[names.index(k)] = x
    return tuple(v)


def all_of(base, **kw): return {'a%d' % i: moved(base, i, **kw) for i in range(6)}


class Hole(Rig):
    def __init__(self, rest):
        super().__init__('Singularity', rest); self.obs = {}
        for c, n in SIZES.items():
            for q in range((n + 2) // 3): self.obs[c, q] = self.empty('%s%d' % (c, q), self.world)
    def where(self, chan): return [(self.obs[chan, i // 3], 'location', i % 3) for i in range(SIZES[chan])]

    def pose(self):
        v = self.v = {c: self.every(c) for c in SIZES}; unit_ = lambda d: d / np.maximum(1e-9, np.linalg.norm(d, axis=1, keepdims=True)); v['n'] = unit_(v['n']); v['on'] = unit_(v['on'])
        for a in ARMS:
            az, el, r, lay, rake, roll = v[a].T; az, el, lay, rake, roll = (np.radians(k) for k in (az, el, lay, rake, roll)); z = 0 * az
            u = np.stack([np.cos(az) * np.cos(el), np.sin(az) * np.cos(el), np.sin(el)], 1); ea = np.stack([-np.sin(az), np.cos(az), z], 1); ee = np.cross(u, ea)
            cs = lambda A, B, t: A * np.cos(t)[:, None] + B * np.sin(t)[:, None]
            al = cs(ea, ee, lay); along = cs(al, u, rake); out = cs(u, -al, rake); side = np.cross(out, along); v[a + 'c'] = u * r[:, None]; v[a + 'o'] = cs(out, side, roll); v[a + 'l'] = along
        return v

    def rocks(self):
        """How far out each rock is, how far off its plane and how much of it there is: weights on springs, thrown by what the hole does (a clip's `blasts`)."""
        n = self.last; v = self.v; r0 = W(*ROCKS); w = 2 * pi * (0.9 + 0.8 * rnd.rand(NR)); lag = rnd.rand(NR) * 0.06; pushed = 0.7 + 0.6 * rnd.rand(NR); up = rnd.rand(NR) * 2 - 1; out = np.zeros((n, NR, 3)); r = r0.copy(); vr = np.zeros(NR); z = np.zeros(NR); vz = np.zeros(NR); dt = 1 / FPS
        kicks = {}
        for c in self.clips:
            for t, by in getattr(c, 'blasts', ()):
                for off in ((-c.frames, 0, c.frames) if c.loops else (0,)):
                    for i in range(NR): kicks.setdefault((int(round(c.start + off + (t + lag[i]) * FPS)), i), []).append(by)
        for f in range(n):
            to = r0 * v['far'][f, 0]
            for _ in range(2):
                vr += (w * w * (to - r) - 2 * 0.28 * w * vr) * dt / 2; vz += (-w * w * z - 2 * 0.25 * w * vz) * dt / 2; r += vr * dt / 2; z += vz * dt / 2
            for i in range(NR):
                for by in kicks.get((f + 1, i), ()): vr[i] += by * pushed[i]; vz[i] += abs(by) * 0.35 * up[i]
            r = np.maximum(r, 14.0); out[f] = np.stack([r, z, np.ones(NR)], 1)
        for c in self.clips:  # (a loop's end eased into its start; what sinks goes down once a round, each in its turn)
            a = c.start - 1; k = c.frames
            if c.loops:
                for i in range(18): q = (i + 1) / 19; j = a + k - 18 + i; out[j] = out[j] * (1 - q) + out[a - 18 + i] * q
            for f in range(c.lead - 1, min(n, c.end + 1)):
                s = v['sink'][f, 0]
                if s <= 0.001: continue
                p = (np.arange(NR) * 0.373 + (f - a) / k) % 1.0; down = r0 * v['far'][f, 0] * 1.4 * (1 - p ** 2) + 12 * p ** 2; size = np.clip(p / 0.15, 0, 1) * (1 - p ** 5)
                out[f] = out[f] * (1 - s) + np.stack([down, 0 * p, size], 1) * s
        return out

    def disc(self):
        """The disc: a sheet of light hung on the hole's rim by its inner edge and drawn, softly, to where it means to be; Blender's cloth does the rest, going round
        with it. Its kept grid, off the hole's middle: ROWS from the rim out, COLS round it."""
        n = self.last; v = self.v; rows, cols = 8, 48; A = np.arange(cols) * 2 * pi / cols; U = np.linspace(0, 1, rows); ring = np.stack([np.cos(A), np.sin(A), 0 * A], 1)
        flat = np.concatenate([ring * (R0 + (R1 - R0) * u) for u in U]); us = np.repeat(U, cols); rad = np.tile(ring, (rows, 1))
        faces = [(i * cols + j, i * cols + (j + 1) % cols, (i + 1) * cols + (j + 1) % cols, (i + 1) * cols + j) for i in range(rows - 1) for j in range(cols)]
        me = bpy.data.meshes.new('disc'); me.from_pydata([tuple(p) for p in flat], [], faces); ob = bpy.data.objects.new('disc', me); self.scene.collection.objects.link(ob); ob.parent = self.world; ob.rotation_mode = 'QUATERNION'
        ob.shape_key_add(name='Basis'); keys = {}
        for name, d in (('big', rad * (1 - us)[:, None] * R0), ('wide', rad * us[:, None] * R1), ('cup', np.stack([0 * us, 0 * us, 24 * us ** 1.3], 1) - rad * (9 * us ** 1.5)[:, None])):
            k = keys[name] = ob.shape_key_add(name=name); k.slider_min, k.slider_max = -10, 10; k.data.foreach_set('co', (flat + d).ravel())
        sk = me.shape_keys; self.lay_dense(sk, ('key_blocks["big"].value', 0), v['big'][:, 0] - 1); self.lay_dense(sk, ('key_blocks["wide"].value', 0), v['wide'][:, 0] - 1); self.lay_dense(sk, ('key_blocks["cup"].value', 0), v['cup'][:, 0])
        turn = np.cumsum(v['spin'][:, 0]) / FPS; N = v['n']; X = W(1, 0, 0) - N * N[:, :1]; X /= np.linalg.norm(X, axis=1, keepdims=True); Y = np.cross(N, X); M = np.stack([X, Y, N], 2)
        c, s = np.cos(turn), np.sin(turn); Rz = np.zeros((n, 3, 3)); Rz[:, 0, 0] = c; Rz[:, 0, 1] = -s; Rz[:, 1, 0] = s; Rz[:, 1, 1] = c; Rz[:, 2, 2] = 1; M2 = M @ Rz
        from mathutils import Matrix
        q = np.array([tuple(Matrix(m.tolist()).to_quaternion()) for m in M2])
        for i in range(1, n):
            if q[i] @ q[i - 1] < 0: q[i] = -q[i]
        for i in range(4): self.lay_dense(ob, ('rotation_quaternion', i), q[:, i])
        for i in range(3): self.lay_dense(ob, ('location', i), v['at'][:, i])
        bpy.ops.mesh.primitive_uv_sphere_add(segments=24, ring_count=16, radius=BR * 0.93); ball = bpy.context.object; ball.parent = self.world
        for i in range(3): self.lay_dense(ball, ('location', i), v['at'][:, i]); self.lay_dense(ball, ('scale', i), v['big'][:, 0])
        ball.modifiers.new('Collision', 'COLLISION'); ball.collision.thickness_outer = 0.01; ball.collision.cloth_friction = 0
        bpy.ops.object.effector_add(type='TURBULENCE', location=(0, 0, 1)); f = bpy.context.object; f.field.strength = 1.3; f.field.flow = 0.1; f.field.size = 0.9; f.field.noise = 2.0; self.lay_dense(f, ('location', 2), 1 + np.arange(n) / FPS * 1.1)
        g = ob.vertex_groups.new(name='pin')
        for i, k in enumerate((1.0, 0.75, 0.55, 0.42, 0.32, 0.25, 0.2, 0.16)): g.add(list(range(i * cols, (i + 1) * cols)), k, 'REPLACE')
        md = ob.modifiers.new('Cloth', 'CLOTH'); st = md.settings; st.vertex_group_mass = 'pin'
        for k, val in dict(quality=6, mass=0.16, air_damping=1.0, tension_stiffness=9, compression_stiffness=9, shear_stiffness=3, bending_stiffness=0.25, tension_damping=3, compression_damping=3, shear_damping=2, bending_damping=0.4, pin_stiffness=1.4).items(): setattr(st, k, val)
        st.use_dynamic_mesh = True; st.effector_weights.gravity = 0; md.collision_settings.use_collision = True; md.collision_settings.distance_min = 0.01
        if os.environ.get('CLOTH') == '0': P = flat[None] + (v['big'][:, 0] - 1)[:, None, None] * (rad * (1 - us)[:, None] * R0) + (v['wide'][:, 0] - 1)[:, None, None] * (rad * us[:, None] * R1) + v['cup'][:, 0][:, None, None] * (np.stack([0 * us, 0 * us, 24 * us ** 1.3], 1) - rad * (9 * us ** 1.5)[:, None])
        else: P = self.simulate(ob, md, len(flat))
        P = np.einsum('nij,nkj->nki', M2, P).reshape(n, rows, cols, 3); out = np.zeros((n, ROWS, COLS, 3)); at = np.linspace(0, rows - 1, ROWS); want = np.arange(COLS) * 2 * pi / COLS
        for r in range(ROWS):  # (which corner of the turning sheet is there now)
            i0 = int(min(rows - 2, math.floor(at[r]))); kr = at[r] - i0; row = P[:, i0] * (1 - kr) + P[:, i0 + 1] * kr
            col = ((want[None] - turn[:, None]) % (2 * pi)) / (2 * pi) * cols; j0 = np.floor(col).astype(int) % cols; k = (col - np.floor(col))[:, :, None]; idx = np.arange(n)[:, None]
            out[:, r] = row[idx, j0] * (1 - k) + row[idx, (j0 + 1) % cols] * k
        return out


# --- Poses ---
AZ6 = {4: -30, 5: -90, 2: -150, 3: 150, 1: 90, 0: 30}                                           # each arm's place in a ring of six
FORK = {4: (0, 1), 5: (0, -1), 0: (120, -1), 1: (120, 1), 3: (240, -1), 2: (240, 1)}            # and in three pairs: where, on which side
TWO = {4: (0, 0), 5: (0, -1), 0: (0, 1), 1: (180, -1), 2: (180, 1), 3: (180, 0)}                # and in two threes
FLAT = dict(n=(0, 0, 1), on=(0, 0.1, 1)); up = SCREEN[:, 2]
AFLOAT = dict(n=tuple(up * 0.93 + TO * 0.33 + SCREEN[:, 1] * -0.24), on=tuple(TO * 0.93 + up * 0.3))
ORBIT = {'a%d' % i: tuple(HOME[i]) for i in range(6)}
REST = dict(at=(0, 0, 0), big=1, pull=(0, 0, 0), lobes=0, boil=0, lens=1, flare=0, white=0, wide=1, cup=0, spin=0.7, far=1, go=1, sink=0, **AFLOAT, **ORBIT)
BARS = arms(lambda i: (AZ6[i], 0, 27, 90, 0, 0))                                               # shut round it, upright, like fingers round a ball
HAND = arms(lambda i: (AZ6[i], -4, 47, 90, 48, 0))                                             # the hand open


def rails(way, side, r=37.0, wide=8.5, el=-14, roll=0):
    """An arm beside a beam `way` degrees round, bowed out to that side of it."""
    a = math.degrees(math.atan2(wide, r)); return (way + side * a, el, math.hypot(r, wide), 0, 90, 90 * side + roll)


def clips(m):
    # --- Between attacks: adrift, breathing ---
    c = m.clip('Stand', 5.0, True); sway = [(0, 0), (7, -4), (-5, 6), (6, 5), (-7, -5), (5, -6)]
    c(0.0, **REST); c(1.25, None, at=(0.6, 0, 1.3), big=1.02, n=tuple(up * 0.93 + TO * 0.28 + SCREEN[:, 1] * -0.32), **{a: moved(ORBIT, i, daz=sway[i][0], drake=6) for i, a in enumerate(ARMS)})
    c(2.5, None, at=(0, 0, 2.2), big=1, n=tuple(up * 0.93 + TO * 0.40 + SCREEN[:, 1] * -0.18), wide=1.05, **{a: moved(ORBIT, i, daz=sway[i][0], dlay=sway[i][1], dr=1.5) for i, a in enumerate(ARMS)})
    c(3.75, None, at=(-0.6, 0, 0.8), big=0.985, n=tuple(up * 0.93 + TO * 0.38 + SCREEN[:, 1] * -0.26), wide=1, **{a: moved(ORBIT, i, daz=-sway[i][1], dlay=sway[i][0], drake=-4) for i, a in enumerate(ARMS)})

    # --- The pull: it rears up with every arm wide, slams them down on the floor (0.5) and hauls it in, pair after pair, the disc a whirlpool under it ---
    REACH = arms(lambda i: (FORK[i][0] + 13 * FORK[i][1], -21, 66, 0, 90, 90 * FORK[i][1] - 20)); REAR = arms(lambda i: (FORK[i][0] + 16 * FORK[i][1], 34, 50, 0, 62, 90 * FORK[i][1]))
    MAW = dict(at=(0, 0, -6), big=1.12, lens=0.55, wide=1.32, cup=-0.42, spin=4.2, sink=1, go=2.2, far=1.05, flare=0.15, **FLAT)
    c = m.clip('Open', 0.8); c.blasts = [(0.02, -120), (0.5, 90)]
    c(0.0); c(0.30, None, at=(0, 0, 9), big=0.90, lens=0.8, wide=0.80, cup=0.35, spin=1.5, n=(0, 0.3, 1), on=(0, 0.1, 1), far=0.8, go=1.5, **REAR); c(0.38, None, at=(0, 0, 9.6), big=0.88, **REAR)
    c(0.50, 'fall', at=(0, 0, -8), big=1.22, lens=0.55, wide=1.5, cup=-0.2, spin=3.5, n=(0, 0, 1), flare=0.8, sink=0, **REACH); c(0.80, None, **MAW, **all_of(REACH, dr=-3))
    c = m.clip('Haul', 1.2, True); c(0.0, **MAW)
    for t in (0.2, 0.6, 1.0): c(t, None, big=1.18, at=(0, 0, -7.2), cup=-0.52); c(t + 0.19, None, big=1.10, at=(0, 0, -5.4), cup=-0.34)
    for i in range(6):  # out, down, in, up: three pairs a third of the round apart
        for k, (t, kw) in enumerate(((0.0, dict(r=64, el=-22, drake=0)), (0.36, dict(r=47, el=-30, drake=6)), (0.72, dict(r=33, el=-34, drake=16)), (0.86, dict(r=36, el=2, drake=-30)), (1.04, dict(r=60, el=6, drake=-16)))): c((t + 0.4 * (FORK[i][0] // 120)) % 1.2, 'line' if k == 1 else None, **{'a%d' % i: moved(REACH, i, **kw)})

    # --- The collapse: crushed into itself, then all of it thrown out with the ring (0) ---
    TIGHT = arms(lambda i: (HOME[i][0], HOME[i][1] * 0.8, 23.5, HOME[i][3], 0, 0)); THROWN = arms(lambda i: (HOME[i][0], HOME[i][1] * 0.55, 60, HOME[i][3], 34, 0))
    c = m.clip('Collapse', 0.9, True); c.blasts = [(0.0, 330), (0.42, -160)]
    c(0.0, 'kick', at=(0, 0, 0), big=0.92, flare=1, lens=1, wide=0.80, cup=0.15, spin=3, far=0.75, go=2, **{a: moved(TIGHT, i, dr=4) for i, a in enumerate(ARMS)})
    c(0.10, 'out', big=1.26, lens=1.15, wide=1.62, cup=-0.10, flare=0.75, far=1.35, **THROWN); c(0.24, None, big=1.13, lens=1.05, wide=1.45, cup=0.05, flare=0.3, far=1.3, spin=1.6, **{a: moved(THROWN, i, dr=4, droll=22, drake=6) for i, a in enumerate(ARMS)})
    c(0.45, None, big=1.0, wide=1.12, cup=0.1, flare=0.1, far=1, **{a: moved(THROWN, i, dr=-12, drake=-10, droll=10) for i, a in enumerate(ARMS)}); c(0.76, 'fall', at=(0, 0, 1.5), big=0.74, lens=0.72, wide=0.60, cup=0.45, flare=0.55, far=0.62, spin=4, **TIGHT)
    c(0.86, None, big=0.70, wide=0.58, flare=0.8, **{a: moved(TIGHT, i, dr=-1.5) for i, a in enumerate(ARMS)}); c.shake(0.60, 0.88, 'at', (1.1, 1.1, 0.9), 0.05)

    # --- Before the lasers: it spits its orbs, a gulp and a kick each (0) ---
    c = m.clip('Spit', 0.65, True); c.blasts = [(0.0, 60)]
    c(0.0, 'kick', big=1.0, flare=0.6, wide=1.0); c(0.06, 'out', big=1.15, wide=1.22, flare=0.45, lens=1.08, **all_of(ORBIT, dr=5, drake=10)); c(0.24, None, big=1.03, wide=1.06, flare=0.05, lens=1, **ORBIT); c(0.50, None, big=0.90, wide=0.86, lens=0.93, cup=0.1, spin=2, **all_of(ORBIT, dr=-4.5, drake=-6))

    # --- The lasers: the arms let go, swing down and lock in pairs along the beams (0.8: they fire) ---
    for name, beam, set_, el in (('Aim', 'Beam', FORK, -13), ('AimTwo', 'BeamTwo', TWO, -13)):
        def locked(r=38.0, wide=9.0, roll=0, up_=0):
            return arms(lambda i: rails(set_[i][0], set_[i][1], r, wide, el + up_, roll * set_[i][1]) if set_[i][1] else (set_[i][0], el + 27 + up_, r + 4, 0, 90, 0))
        GUN = dict(at=(0, 0, -5), big=0.94, lens=0.6, wide=1.12, cup=0, spin=5.5, far=1.16, go=1.8, **FLAT)
        c = m.clip(name, 0.8); c(0.0); c(0.22, None, at=(0, 0, 3), big=0.96, lens=0.9, wide=0.92, spin=3, far=1.15, **{a: (h[0] + (12 if i % 2 else -12), h[1] * 0.6 + 14, 50, h[3], 40, 0) for i, (a, h) in enumerate(zip(ARMS, HOME))})
        c(0.46, 'hit', **dict(GUN, spin=4), **locked(43, 13, 0, 3)); c(0.52, None, at=(0, 0, -6.5), **locked(36, 8)); c(0.72, None, **dict(GUN, big=0.80, wide=0.84, flare=0.75), **locked(31, 7)); c(0.80, 'fall', **dict(GUN, big=0.76, wide=0.80, flare=1), **locked(30, 7)); c.shake(0.5, 0.8, 'at', (0.6, 0.6, 0.5), 0.05)
        c = m.clip(beam, 1.0, True); c(0.0, **dict(GUN, big=1.05, flare=0.45), **locked(39, 9.5)); c(0.25, None, big=1.0, flare=0.35, wide=1.16, **locked(37.5, 9)); c(0.5, None, big=1.05, flare=0.5, wide=1.1, **locked(39.5, 9.8, 4)); c(0.75, None, big=1.01, flare=0.38, **locked(38, 9.2, -3))
        for i, a in enumerate(ARMS): c.shake(0.0, 1.0, a, (0.9, 0.9, 0.7, 0, 1.2, 0), 0.05 + 0.007 * i)
        c.shake(0.0, 1.0, 'at', (0.5, 0.5, 0.4), 0.06)

    # --- The cages: a hand opened wide, then shut on nothing (0.5: they shut round everyone) and squeezed; `Sprung`: broken open ---
    CLENCH = dict(at=(0, 0, 0), big=1.02, lens=0.75, wide=0.80, cup=0.30, spin=1.4, far=0.95, go=0.8, n=(0, 0.35, 0.95), on=AFLOAT['on'])
    c = m.clip('Seize', 0.95); c.blasts = [(0.1, 70), (0.5, -230)]
    c(0.0); c(0.34, None, at=(0, 0, -2), big=1.08, lens=0.9, wide=1.15, cup=-0.1, n=(0, 0.35, 0.95), far=1.2, **HAND); c(0.42, None, at=(0, 0, -3), big=1.10, **all_of(HAND, dr=3, drake=8)); c(0.50, 'fall', **dict(CLENCH, at=(0, 0, 3), big=0.80, wide=0.70, cup=0.7, flare=0.9), **all_of(BARS, dr=-5)); c(0.66, None, **dict(CLENCH, big=1.08, flare=0.2), **all_of(BARS, dr=1.5)); c(0.95, None, **CLENCH, **BARS)
    c = m.clip('Grip', 1.6, True); c(0.0, **CLENCH, **BARS); c(0.45, None, big=0.93, cup=0.42, wide=0.74, flare=0.25, **{a: moved(BARS, i, dr=-3, daz=3) for i, a in enumerate(ARMS)}); c(0.62, None, big=0.92, **{a: moved(BARS, i, dr=-3.3, daz=3) for i, a in enumerate(ARMS)}); c(1.0, None, big=1.04, cup=0.26, wide=0.82, flare=0, **all_of(BARS, dr=0.8)); c.shake(0.3, 0.75, 'at', (0.5, 0.5, 0.4), 0.05)
    c = m.clip('Sprung', 0.9); c.blasts = [(0.0, 260)]; c(0.0, **CLENCH, **BARS); c(0.09, 'out', big=1.28, flare=0.8, wide=1.4, cup=-0.1, lens=1.1, **all_of(HAND, dr=12, drake=30)); c(0.30, None, big=0.94, flare=0.15, wide=1.05, cup=0.1, **all_of(HAND, dr=6, drake=14)); c(0.55, None, big=1.03, lens=1, **AFLOAT); c(0.90, 'line', **REST)

    # --- The slingshot: two arms of three, whirled: one lashes past ahead with each throw (0 and 0.8) ---
    c = m.clip('Sling', 1.6, True); c.blasts = [(0.0, 90), (0.8, 90)]; ORDER = {4: (0, 0), 5: (0, 1), 0: (0, 2), 2: (1, 0), 3: (1, 1), 1: (1, 2)}; FAR = (38.0, 74.0, 108.0); FOLD = (32.0, 54.0, 74.0); LAGS = (0.0, 0.03, 0.06); c.round = {a: (360, 0, 0, 0, 0, 0) for a in ARMS}
    beat = [(0.0, 0), (0.12, 50), (0.34, 88), (0.52, 108), (0.68, 137), (0.80, 180)]; T = np.array([a + 0.8 * k for k in range(-2, 5) for a, _ in beat[:-1]]); A = np.array([b + 180 * k for k in range(-2, 5) for _, b in beat[:-1]], float)
    fine = np.arange(-0.8, 2.6, 1 / 60); path = np.interp(fine, T, A)
    for _ in range(3): path[1:-1] = (path[:-2] + 2 * path[1:-1] + path[2:]) / 4
    for i, (arm, k) in ORDER.items():
        for t in np.arange(0, 1.6, 0.04):
            az = np.interp(t - LAGS[k], fine, path); u = (t + 0.4) % 0.8 - 0.4; out_ = math.exp(-(u / (0.10 if u < 0 else 0.17)) ** 2); fast = out_ if arm == (0 if (t + 0.4) % 1.6 < 0.8 else 1) else out_ * 0.35; c(round(t, 3), 'line', **{'a%d' % i: (az + 180 * arm, 2 * k * (1 - fast), FOLD[k] + (FAR[k] - FOLD[k]) * fast, 0, 90 + (1 - fast) * (6 + 4 * k), 60)})
    for t in (0.0, 0.8):
        c(t, 'kick', at=(4, 0, -1), pull=(0.20, 0, 0), big=1.08, n=(-0.34, 0.1, 0.93), wide=1.30, spin=5, flare=0.65, lens=0.8, far=1.15, go=3, on=(-0.2, 0.1, 1)); c(t + 0.14, None, at=(2, 0, 0), pull=(0.05, 0, 0), big=1.0, n=(-0.05, 0.15, 0.98), flare=0.1, wide=1.12, spin=3.5)
        c(t + 0.52, None, at=(-5, 0, 1), pull=(-0.10, 0, 0), big=0.93, n=(0.26, 0.15, 0.95), wide=0.95, spin=3, far=1.0, go=2); c(t + 0.66, None, at=(-6, 0, 1.4), pull=(-0.14, 0, 0), big=0.92, n=(0.30, 0.12, 0.95))

    # --- Hawking: it boils, and jolts with every ring that leaves its horizon (0, and the other three arms at 0.6) ---
    SPINES = arms(lambda i: (HOME[i][0], HOME[i][1] * 0.9, 41, HOME[i][3], 58, 0))
    c = m.clip('Boil', 1.2, True); c.blasts = [(0.0, 130), (0.6, 130)]
    for h, t in enumerate((0.0, 0.6)):
        c(t, 'kick', at=(0, 0, 1), big=1.02, flare=0.95, boil=1.0, wide=0.95, cup=0.25, far=1.1, spin=2, go=1.6, **{a: moved(SPINES, i, dr=-4, drake=-10) for i, a in enumerate(ARMS)})
        c(t + 0.07, 'out', at=(0, 0, 2), big=1.22, lens=1.1, wide=1.55, cup=-0.05, flare=0.8, **{a: moved(SPINES, i, dr=13 if i % 2 == h else 4, drake=16 if i % 2 == h else 0, droll=20 if i % 2 == h else -8) for i, a in enumerate(ARMS)})
        c(t + 0.26, None, at=(0, 0, 0), big=1.08, lens=1, wide=1.24, cup=0.05, flare=0.3, boil=0.6, **SPINES); c(t + 0.48, None, at=(0, 0, -1), big=0.94, lens=0.92, wide=0.92, cup=0.30, flare=0.45, boil=0.9, **{a: moved(SPINES, i, dr=-6, drake=-16) for i, a in enumerate(ARMS)})
    c.shake(0.0, 1.2, 'at', (0.8, 0.8, 0.6), 0.06)

    # --- The white hole: everything drawn in and held, shuddering, then turned inside out (1.0) and pushing (to 2.5); it sags, and is black again ---
    HUG = arms(lambda i: (AZ6[i] + 14, 0, 21.5, 62, 0, 0)); STAR = arms(lambda i: (AZ6[i], HOME[i][1] * 0.35, 74, 0, 90, 90)); BLOWN = dict(at=(0, 0, 3), big=1.22, lens=1.25, wide=1.92, cup=-0.05, spin=-5, white=1, flare=1, far=2.05, go=-2.4, n=(0, 0.25, 0.97), on=AFLOAT['on'])
    c = m.clip('White', 4.0); c.blasts = [(0.05, -160), (1.0, 620)]
    c(0.0); c(0.5, None, big=0.84, lens=0.7, wide=0.66, cup=0.7, spin=3, flare=0.3, far=0.72, go=3, n=(0, 0.3, 0.95), **all_of(HUG, dr=4)); c(0.86, None, at=(0, 0, 1), big=0.66, lens=0.45, wide=0.52, cup=1.0, spin=6, flare=0.9, white=0.22, far=0.5, go=5, **HUG); c(1.0, 'hit', at=(0, 0, 0), big=0.60, wide=0.50, cup=1.05, white=0.45, flare=1, far=0.45, **all_of(HUG, dr=-2)); c.shake(0.35, 1.0, 'at', (1.3, 1.3, 1.0), 0.05)
    c(1.08, 'out', **dict(BLOWN, big=1.42), **all_of(STAR, dr=8)); c(1.30, None, **BLOWN, **STAR)
    for k, t in enumerate((1.6, 1.9, 2.2)): c(t, None, big=1.28 if k % 2 == 0 else 1.20, wide=1.98 if k % 2 == 0 else 1.86, cup=0.05 if k % 2 == 0 else -0.10, **{a: moved(STAR, i, dr=3 if (i + k) % 2 else -3, daz=-9 * (k + 1)) for i, a in enumerate(ARMS)})
    c(2.5, None, **BLOWN, **all_of(STAR, daz=-36)); c.shake(1.1, 2.5, 'at', (0.9, 0.9, 0.7), 0.05)
    for a in ARMS: c.shake(1.15, 2.5, a, (1.2, 1.2, 1.4, 0, 2, 3), 0.06)
    c(2.75, None, at=(0, 0, -6), big=0.72, white=0.15, flare=0.3, lens=0.7, wide=1.1, cup=-0.55, spin=-1, far=1.2, go=-0.4, **{a: (h[0] - 14, -24, 45, h[3], 40, 20) for a, h in zip(ARMS, HOME)}); c(3.0, None, at=(0, 0, -8), big=0.80, white=0, flare=0, cup=-0.7, wide=1.0, spin=0.2, go=0.3, **{a: (h[0] - 8, -30, 41, h[3], 30, 14) for a, h in zip(ARMS, HOME)})
    c(3.45, None, at=(0, 0, 2.5), big=1.07, lens=1, wide=1.06, cup=0.12, spin=0.7, far=1, go=1, **AFLOAT, **all_of(ORBIT, dr=2)); c(3.9, None, at=(0, 0, 0), big=1, cup=0, wide=1, **ORBIT)

    # --- The split: three pairs of arms take hold and pull it apart (0.45: the shards go), what's left a cinder between them; `Mend`: whole again ---
    HOLD = arms(lambda i: rails(FORK[i][0], FORK[i][1], 26, 9, -2)); LEASH = arms(lambda i: rails(FORK[i][0], FORK[i][1], 40, 10, -6)); CINDER = dict(at=(0, 0, 0), big=0.50, lens=0.55, wide=0.50, cup=0, spin=2.2, far=0.80, go=1.8, boil=0.35, n=(0, 0.25, 0.97), on=(0, 0.2, 1))
    c = m.clip('Tear', 1.1); c.blasts = [(0.45, 240)]
    c(0.0); c(0.16, None, big=0.98, lens=0.8, wide=0.9, n=(0, 0.25, 0.97), on=(0, 0.2, 1), **HOLD); c(0.38, None, big=1.0, lobes=0.75, lens=0.6, wide=0.95, cup=0.2, flare=0.6, **all_of(HOLD, dr=7)); c(0.45, 'fall', big=1.02, lobes=1.15, flare=1, lens=0.5, wide=1.05, **all_of(HOLD, dr=16)); c.shake(0.14, 0.45, 'at', (1.0, 1.0, 0.8), 0.05)
    c(0.50, 'kick', **dict(CINDER, big=0.42, lobes=0.25, flare=1, wide=1.0, spin=5), **all_of(LEASH, dr=30)); c(0.72, None, **dict(CINDER, big=0.56, lobes=0, flare=0.2, wide=0.62), **all_of(LEASH, dr=8)); c(1.10, None, **CINDER, **LEASH)
    c = m.clip('Husk', 2.0, True); c(0.0, **CINDER, **LEASH); c(0.5, None, big=0.46, wide=0.46, flare=0.25, **{a: moved(LEASH, i, dr=5 if FORK[i][0] == 0 else 0, daz=2 * FORK[i][1]) for i, a in enumerate(ARMS)}); c(1.0, None, big=0.52, wide=0.54, flare=0, **{a: moved(LEASH, i, dr=5 if FORK[i][0] == 120 else 0, drake=5) for i, a in enumerate(ARMS)}); c(1.5, None, big=0.47, wide=0.48, flare=0.2, **{a: moved(LEASH, i, dr=5 if FORK[i][0] == 240 else 0) for i, a in enumerate(ARMS)}); c.shake(0.0, 2.0, 'at', (0.5, 0.5, 0.4), 0.08)
    c = m.clip('Mend', 0.8); c.blasts = [(0.18, 190)]; c(0.0, **CINDER, **LEASH); c(0.14, None, big=0.44, wide=0.5, flare=0.5, **all_of(HOLD, dr=-1)); c(0.26, 'out', big=1.24, boil=0, wide=1.35, flare=0.6, lens=1.1, **all_of(HOLD, dr=14)); c(0.45, None, big=0.95, wide=1.0, flare=0.1, lens=1, **AFLOAT); c(0.80, 'line', **REST)

    # --- The last stand: thrashing, and torn wide open with each ring of orbs (0) ---
    c = m.clip('Throes', 1.6, True); c.blasts = [(0.0, 300), (0.8, -150)]; WILD = arms(lambda i: (FORK[i][0] + 14 * FORK[i][1], -10, 52, 0, 80, 90 * FORK[i][1]))
    c(0.0, 'kick', at=(0, 0, 0), big=0.98, flare=1, boil=0.6, lens=1, wide=0.85, cup=0.2, spin=5, far=0.8, go=3, sink=0.0, n=(0, 0.2, 0.98), on=(0, 0.3, 1), **all_of(WILD, dr=-14)); c(0.09, 'out', big=1.40, lens=1.3, wide=1.95, cup=-0.15, flare=0.9, far=1.5, **all_of(WILD, dr=20, drake=8)); c(0.30, None, at=(0, 0, 2), big=1.12, wide=1.5, flare=0.35, cup=0.1, **all_of(WILD, dr=10, drake=-14))
    c(0.55, None, at=(4, 2, 4), pull=(0.14, 0.05, 0), big=1.04, n=(-0.25, 0.3, 0.92), wide=1.25, flare=0.5, **{a: moved(WILD, i, dr=(6, -8, 3, -4, 9, -6)[i], droll=25) for i, a in enumerate(ARMS)}); c(0.85, None, at=(-4, -2, 3), pull=(-0.12, 0.08, 0), big=1.10, n=(0.28, 0.1, 0.95), wide=1.3, flare=0.35, **{a: moved(WILD, i, dr=(-7, 6, -5, 8, -4, 5)[i], drake=-12) for i, a in enumerate(ARMS)})
    c(1.15, None, at=(2, -3, 1), pull=(0.02, -0.1, 0), big=0.98, n=(-0.1, 0.3, 0.95), wide=1.05, flare=0.4, far=1.0, **{a: moved(WILD, i, dr=(4, -4, 6, -8, 2, -2)[i]) for i, a in enumerate(ARMS)}); c(1.45, None, at=(0, 0, -1), pull=(0, 0, 0), big=0.80, n=(0, 0.2, 0.98), wide=0.72, cup=0.45, flare=0.8, far=0.7, **all_of(WILD, dr=-22, drake=-20)); c.shake(0.0, 1.6, 'at', (1.2, 1.2, 0.9), 0.06)

    # --- The change of phase: it falls in on itself for two seconds; `Reborn`: out as the next ---
    WOUND = arms(lambda i: (HOME[i][0], HOME[i][1] * 0.6, 20, HOME[i][3], 0, 0)); GONE = dict(big=0.42, lens=0.25, wide=0.40, cup=1.0, spin=11, flare=1, far=0.42, go=7, n=(0, 0.2, 0.98))
    c = m.clip('FallIn', 2.0); c.blasts = [(0.0, 200), (0.5, -120)]
    c(0.0); c(0.14, 'out', at=(0, 0, 4), big=1.24, wide=1.45, flare=0.7, far=1.4, **all_of(ORBIT, dr=16, drake=25)); c(0.55, None, at=(0, 0, 2), big=1.02, wide=1.3, cup=-0.4, spin=4, go=3, flare=0.2, sink=0.3, n=(0, 0.2, 0.98), on=(0, 0.2, 1), **arms(lambda i: (HOME[i][0], -8, 50, HOME[i][3], 20, 0), 60))
    c(1.10, None, big=0.76, wide=0.95, cup=0.1, spin=7, flare=0.4, lens=0.6, far=0.8, sink=0.6, **arms(lambda i: (HOME[i][0], 0, 34, HOME[i][3], 0, 0), 200)); c(1.60, None, at=(0, 0, 1), **dict(GONE, big=0.50, flare=0.8, sink=0.2), **{a: (k[0] + 360, *k[1:]) for a, k in WOUND.items()}); c(2.0, 'fall', at=(0, 0, 0), sink=0, **dict(GONE, big=0.34), **{a: (k[0] + 440, k[1], 17, *k[3:]) for a, k in WOUND.items()}); c.shake(1.2, 2.0, 'at', (1.6, 1.6, 1.2), 0.045)
    c = m.clip('Reborn', 0.9); c.blasts = [(0.0, 420)]; c(0.0, **GONE, **WOUND); c(0.08, 'out', at=(0, 0, 3), big=1.45, lens=1.3, wide=1.95, cup=-0.1, flare=1, spin=5, far=1.7, go=2, **all_of(THROWN, dr=14)); c(0.30, None, big=1.0, lens=1, wide=1.4, cup=0.1, flare=0.25, far=1.2, spin=2, **all_of(THROWN, droll=20)); c(0.55, None, at=(0, 0, 0), big=1.04, wide=1.05, flare=0, far=1, go=1, **AFLOAT); c(0.90, 'line', **REST)

    # --- How it comes (3 s, BossShow.cs: a point of light until it opens at 1.7, its arms after it, a pulse at 2.4) and how it goes (3.2 s: drawn into itself faster and faster, nothing at 2.0) ---
    c = m.clip('Spawn', 3.0); c.blasts = [(1.70, 420), (2.40, 160)]; NEEDLES = arms(lambda i: (HOME[i][0], HOME[i][1] * 0.3, 60, 0, 90, 90)); c(0.0, **GONE, **WOUND)
    c(1.62, None, **dict(GONE, big=0.40), **{a: (k[0] + 300, *k[1:]) for a, k in WOUND.items()}); WIND = lambda base, by: {a: (k[0] + by, *k[1:]) for a, k in base.items()}
    c(1.78, 'out', at=(0, 0, 6), big=1.35, lens=1.35, wide=2.0, cup=-0.15, flare=1, white=0.8, spin=7, far=1.9, go=3, **WIND(all_of(NEEDLES, dr=10), 360)); c(2.02, None, at=(0, 0, 3), big=0.94, lens=0.9, wide=1.45, cup=0.25, flare=0.35, white=0, spin=3, far=1.1, go=2, **WIND(all_of(THROWN, dr=-4, droll=30), 380))
    c(2.30, None, at=(0, 0, 2), big=0.88, wide=0.85, cup=0.4, flare=0.5, far=0.85, **WIND(all_of(ORBIT, dr=-7), 372)); c(2.40, 'out', big=1.20, lens=1.2, wide=1.45, cup=0, flare=0.7, far=1.25, go=1.4, **WIND(all_of(ORBIT, dr=12, drake=24), 360)); c(2.62, None, big=1.02, lens=1, wide=1.05, flare=0.1, spin=1, far=1, **AFLOAT, **WIND(ORBIT, 360)); c(3.0, 'line', **dict(REST, **WIND(ORBIT, 360)))
    c = m.clip('Death', 3.2); c.blasts = [(0.0, 260), (0.45, -140), (1.1, -260)]
    c(0.0); c(0.10, 'out', at=(5, 0, 4), pull=(0.30, 0.1, 0.05), big=1.28, lens=1.3, lobes=0.4, wide=1.7, flare=1, white=0.5, spin=3, far=1.6, go=2, **all_of(THROWN, dr=16, drake=20)); c(0.34, None, at=(-4, 2, 2), pull=(-0.22, 0.12, 0), big=0.95, lobes=0.7, boil=1, white=0, flare=0.4, n=(0.3, 0.2, 0.93), **all_of(WILD, dr=-6, droll=25))
    c(0.60, None, at=(3, -3, 4), pull=(0.12, -0.2, 0), big=1.12, lobes=0.3, wide=1.3, flare=0.6, n=(-0.3, 0.2, 0.93), **all_of(WILD, dr=10, drake=-12)); c(0.90, None, at=(0, 0, 2), pull=(0, 0, 0), lobes=0, big=1.05, wide=1.45, cup=-0.35, spin=6, go=4, sink=0.4, flare=0.3, n=(0, 0.2, 0.98), on=(0, 0.2, 1), **arms(lambda i: (HOME[i][0], -8, 50, HOME[i][3], 20, 0), 60))
    c(1.40, None, big=0.95, boil=0.5, wide=1.15, cup=0.2, spin=11, flare=0.7, lens=0.7, far=0.8, go=7, sink=0.8, **arms(lambda i: (HOME[i][0], 0, 34, HOME[i][3], 0, 0), 260)); c(2.0, 'fall', at=(0, 0, 0), big=0.8, wide=0.8, cup=1.0, spin=16, flare=1, white=1, lens=0.4, far=0.45, go=11, sink=0, **{a: (k[0] + 720, k[1], 17, *k[3:]) for a, k in WOUND.items()}); c.shake(0.1, 2.0, 'at', (1.8, 1.8, 1.3), 0.045); c(3.2, None, big=0.3)


CHANNELS = ['at', 'big', 'pull', 'lobes', 'boil', 'lens', 'flare', 'white', 'spin', 'on', 'go'] + [a + k for a in ARMS for k in 'col'] + ['rocks']


def main(out):
    m = Hole(REST); clips(m); m.lay(); m.pose(); v = m.v; v['rocks'] = m.rocks().reshape(m.last, -1); loose = m.disc()
    if os.environ.get('BLEND'): bpy.ops.wm.save_as_mainfile(filepath=os.path.abspath(os.environ['BLEND']))
    at = 0
    for c in CHANNELS: print('  %s %d' % (c, at), end=''); at += v[c].shape[1]
    print('  = %d numbers; the disc goes %.0f out at most' % (at, np.linalg.norm(loose, axis=3).max())); m.save(out, np.hstack([v[c] for c in CHANNELS]), np.zeros(m.last, np.uint8), loose)


if __name__ == '__main__': main(sys.argv[1])
