"""Animating in Blender for the game (Docs/BlenderModels.md, "The Warden's moves"): a figure whose parts the game places (warden_kit.py) gets a rig of
controls keyed on one timeline, clip after clip, with Blender's curves, noise and cloth; `Moves.save` writes every frame of them as one small file
(played by Assets/Scripts/Game/Views/Models/WardenMoves.cs). warden_moves.py has the clips.

The controls (the figure frame of warden_kit.py: x ahead, y to his right in the game, z up; a unit is 4 cm):
  hips (x, y, z off their place), yaw (turned to his right), roll (tipped to his right), lean (bent forward from the waist): the body
  head (pitch: down, yaw: right, roll: right), its own whatever the back does
  gun, aim, gup / bat, dir: where the shotgun's grip and the baton's are, which way each points (gup: the gun's top)
  R, L: the hands; Rh, Lh: what each holds on to (below); Ro, Lo: open; eR, eL: which way the elbow goes
  prop, pdir, held: the radio, gas cans, net or keys (PROPS), where and which way
  fR, fL: the feet (x, y, z of the ankle, toes down, toes out)
  pump (0 home, 1 racked), glow (the baton's head), walk (how much of his own steps show in the legs), lift (the shield off the floor)
Places and ways are in the chest's frame, as if he stood at rest, so they go along as he bends and turns; `F(x, y, z)` gives one in the figure's instead."""
import math, os, struct, subprocess, sys, tempfile
import numpy as np
import bpy
from mathutils import Vector

FPS = 60; UNIT = 0.04; WAIST = 19.0
FREE, GUN, PUMP, BATON, POMMEL = 0, 1, 2, 3, 4          # Rh, Lh: nothing, the shotgun's grip, its pump, the baton, the baton below the other hand
PROPS = {None: 0, 'radio': 1, 'cans': 2, 'net': 3, 'keys': 4}
SHOULDER = {'R': np.array([0, 13.0, 32.0]), 'L': np.array([0, -13.0, 32.0])}; ARM = 24.0

BODY = [('hips', 3), ('yaw', 1), ('roll', 1), ('lean', 1)]
WAYS = {'aim': 'gun', 'gup': 'gun', 'dir': 'bat', 'pdir': 'prop'}      # a way: keyed as a place 20 along it from what it belongs to
PLACES = ['gun', 'bat', 'R', 'L', 'prop']
HINTS = ['eR', 'eL']
PLAIN = [('head', 3), ('fR', 5), ('fL', 5), ('pump', 1), ('glow', 1), ('walk', 1), ('lift', 1)]
STEPS = ['Rh', 'Lh', 'Ro', 'Lo', 'held']
EASES = {None: ('BEZIER', 'AUTO'), 'hit': ('EXPO', 'EASE_IN'), 'fall': ('QUAD', 'EASE_IN'), 'out': ('CUBIC', 'EASE_OUT'), 'kick': ('EXPO', 'EASE_OUT'), 'over': ('BACK', 'EASE_OUT'), 'line': ('LINEAR', 'AUTO'), 'hold': ('CONSTANT', 'AUTO')}


class F(tuple):
    """A place or way in the figure's own frame."""
    def __new__(cls, x, y, z): return super().__new__(cls, (x, y, z))


def rot(yaw=0.0, roll=0.0, lean=0.0):
    cy, sy, cr, sr, cl, sl = math.cos(yaw), math.sin(yaw), math.cos(roll), math.sin(roll), math.cos(lean), math.sin(lean)
    return np.array([[cy, -sy, 0], [sy, cy, 0], [0, 0, 1]]) @ np.array([[1, 0, 0], [0, cr, -sr], [0, sr, cr]]) @ np.array([[cl, 0, sl], [0, 1, 0], [-sl, 0, cl]])


def unit(v): v = np.asarray(v, float); return v / max(1e-9, np.linalg.norm(v))


class Clip:
    def __init__(self, name, length, loops=False, spin=0.0, run=None):
        self.name = name; self.length = length; self.loops = loops; self.keys = []; self.shakes = []; self.spin = spin; self.run = run
    def __call__(self, t, ease=None, **kw): self.keys.append((t, ease, kw)); return self
    def shake(self, t0, t1, chan, amp, period=0.09):
        """Trembling: Blender's noise on a control between two times."""
        self.shakes.append((t0, t1, chan, amp, period)); return self


class Moves:
    def __init__(self, rest):
        self.rest = rest; self.clips = []; s = self.scene = bpy.context.scene
        s.render.fps = FPS; s.gravity = (0, 0, -9.81); s.unit_settings.system = 'METRIC'
        for o in list(bpy.data.objects): bpy.data.objects.remove(o)
        self.world = self.empty('Warden', None); self.world.scale = (UNIT,) * 3
        self.hips = self.empty('hips', self.world); self.chest = self.empty('chest', self.hips); self.curves = {}; self.obs = {}
        for n in PLACES + list(WAYS) + HINTS: self.obs[n] = self.empty(n, self.chest)
        for n in ('fR', 'fL', 'head', 'dials', 'steps', 'more'): self.obs[n] = self.empty(n, self.world)

    def empty(self, name, parent):
        o = bpy.data.objects.new(name, None); o.empty_display_size = 1.5; self.scene.collection.objects.link(o); o.parent = parent; o.rotation_mode = 'XYZ'; return o

    def clip(self, *a, **kw): c = Clip(*a, **kw); self.clips.append(c); return c

    # --- Curves ---
    def curve(self, o, path, i):
        k = (o.name, path, i)
        if k not in self.curves:
            if not o.animation_data: o.animation_data_create(); o.animation_data.action = bpy.data.actions.new(o.name)
            self.curves[k] = o.animation_data.action.fcurve_ensure_for_datablock(o, path, index=i)
        return self.curves[k]
    def where(self, chan):
        """The curves a control's numbers are on."""
        if chan == 'hips': return [(self.hips, 'location', i) for i in range(3)]
        if chan == 'yaw': return [(self.hips, 'rotation_euler', 2)]
        if chan == 'roll': return [(self.hips, 'rotation_euler', 0)]
        if chan == 'lean': return [(self.chest, 'rotation_euler', 1)]
        if chan == 'head': return [(self.obs['head'], 'location', i) for i in range(3)]
        if chan in ('fR', 'fL'): return [(self.obs[chan], 'location', i) for i in range(3)] + [(self.obs[chan], 'rotation_euler', i) for i in (1, 2)]
        if chan in ('pump', 'glow', 'walk'): return [(self.obs['dials'], 'location', ('pump', 'glow', 'walk').index(chan))]
        if chan == 'lift': return [(self.obs['dials'], 'rotation_euler', 0)]
        if chan in STEPS: i = STEPS.index(chan); return [(self.obs['steps'] if i < 3 else self.obs['more'], 'location', i % 3)]
        return [(self.obs[chan], 'location', i) for i in range(3)]
    def key(self, chan, frame, val, ease):
        val = np.atleast_1d(np.asarray(val, float)); val = val + np.array([0, 0, WAIST]) if chan == 'hips' else val
        for (o, p, i), v in zip(self.where(chan), val):
            k = self.curve(o, p, i).keyframe_points.insert(frame, float(v), options={'FAST'}); k.interpolation, k.easing = EASES['hold'] if chan in STEPS else EASES[ease]
            k.handle_left_type = k.handle_right_type = 'AUTO_CLAMPED'
    def at(self, chan, frame):
        v = np.array([self.curve(*w).evaluate(frame) for w in self.where(chan)]); return v - np.array([0, 0, WAIST]) if chan == 'hips' else v

    def frame(self, f):
        """The chest's turn and place at a frame (a place at rest p goes to M (p - waist) + o)."""
        return rot(self.at('yaw', f)[0], self.at('roll', f)[0], self.at('lean', f)[0]), self.at('hips', f) + np.array([0, 0, WAIST])

    def lay(self):
        """Every clip's keys on the timeline: a moment to come into it from rest, then it (a loop: once before and once after too, so it runs on and its
        cloth is in its swing). What a clip doesn't key is at rest."""
        at = 1; marks = []; body = [b for b, _ in BODY]
        for c in self.clips:
            marks.append((at, None, self.rest)); n = int(round(c.length * FPS)); c.lead = at; c.start = start = at + 40 + (n if c.loops else 0); c.end = start + n; c.frames = n if c.loops else n + 1
            at = c.end + 6 + (n if c.loops else 0); c.keys.sort(key=lambda k: k[0]); used = set(k for _, _, kw in c.keys for k in kw)
            if c.loops:
                for off in (-n, 0, n): marks.append((start + off, None, {k: v for k, v in self.rest.items() if k not in used})); marks += [(start + off + t * FPS, ease, kw) for t, ease, kw in c.keys if t < c.length]
            else:
                first = dict(self.rest)
                for t, _, kw in c.keys:
                    if t <= 0: first.update(kw)
                marks += [(c.lead + 20, None, first), (start, None, first)] + [(start + t * FPS, ease, kw) for t, ease, kw in c.keys]
        for fr, ease, kw in marks:
            for k in body:
                if k in kw: self.key(k, fr, kw[k], ease)
        for fc in self.curves.values(): fc.update()
        for fr, ease, kw in marks:  # (the body first: a place given in the figure's frame needs it)
            M, o = self.frame(fr); W = np.array([0, 0, WAIST])
            for k, v in kw.items():
                if k in body: continue
                if k in HINTS or k in WAYS: v = unit(M.T @ np.array(v) if isinstance(v, F) else v) * 20
                elif k in PLACES: v = M.T @ (np.array(v) - o) + W if isinstance(v, F) else v
                elif k == 'held': v = PROPS[v]
                self.key(k, fr, v, ease)
        for fc in self.curves.values(): fc.update()
        for c in self.clips:
            for t0, t1, chan, amp, period in c.shakes:
                for j, w in enumerate(self.where(chan)):
                    a = np.broadcast_to(np.atleast_1d(amp), (len(self.where(chan)),))[j]
                    if a == 0: continue
                    m = self.curve(*w).modifiers.new('NOISE'); m.scale = period * FPS; m.strength = 2 * a; m.phase = 7.3 * j + 1.7 * t0; m.use_restricted_range = True
                    m.frame_start = c.start + t0 * FPS; m.frame_end = c.start + t1 * FPS; m.blend_in = m.blend_out = 3
        self.scene.frame_start = 1; self.scene.frame_end = self.last = at
        for c in self.clips: self.scene.timeline_markers.new(c.name, frame=c.start); self.scene.timeline_markers.new(c.name + ' end', frame=c.end)

    # --- What each frame has ---
    def pose(self):
        """Every control on every frame, places resolved into the figure's frame."""
        fr = np.arange(1, self.last + 1); n = len(fr)
        def get(chan): return np.array([[self.curve(*w).evaluate(float(f)) for f in fr] for w in self.where(chan)]).T
        v = {c: get(c) for c, _ in BODY + PLAIN}; v['hips'] = v['hips'] - np.array([0, 0, WAIST]); step = {c: np.round(get(c)[:, 0]).astype(int) for c in STEPS}
        M = np.array([rot(v['yaw'][i, 0], v['roll'][i, 0], v['lean'][i, 0]) for i in range(n)]); o = v['hips'] + np.array([0, 0, WAIST])
        to = lambda p: np.einsum('nij,nj->ni', M, p - np.array([0, 0, WAIST])) + o
        turn = lambda d: np.einsum('nij,nj->ni', M, d); norm = lambda d: d / np.maximum(1e-9, np.linalg.norm(d, axis=1, keepdims=True))
        for p in PLACES: v[p] = to(get(p))
        for w in list(WAYS) + HINTS: v[w] = norm(turn(get(w)))
        v['gup'] = norm(v['gup'] - v['aim'] * (v['gup'] * v['aim']).sum(1, keepdims=True))
        self.stretch = {}
        for s in 'RL':
            free = v[s]; h = step[s + 'h']
            spots = [free, v['gun'], v['gun'] + v['aim'] * (18.4 - 5.2 * v['pump']) - v['gup'] * 1.2, v['bat'], v['bat'] - v['dir'] * 4.4]
            up = turn(np.tile([0.0, 0.0, 1.0], (n, 1)))
            grips = [up, norm(v['gup'] - 0.35 * v['aim']), v['aim'], v['dir'], v['dir']]
            hand = np.choose(h[:, None], spots); rod = np.choose(h[:, None], grips)
            for i in range(1, n):  # (taking hold and letting go: over a few frames)
                if h[i] != h[i - 1]:
                    for j in range(5):
                        if i + j < n: k = (j + 1) / 6; k = k * k * (3 - 2 * k); hand[i + j] = spots[h[i - 1]][i + j] * (1 - k) + hand[i + j] * k; rod[i + j] = grips[h[i - 1]][i + j] * (1 - k) + rod[i + j] * k
            sh = to(np.tile(SHOULDER[s], (n, 1))); d = hand - sh; far = np.linalg.norm(d, axis=1, keepdims=True); self.stretch[s] = far[:, 0] / ARM
            v[s] = sh + d * np.minimum(1.0, ARM * 1.04 / np.maximum(1e-6, far)); v[s + 'rod'] = norm(rod)
        v['step'] = step; self.v = v; self.M = M; self.o = o
        return v

    # --- The coat ---
    def travel(self):
        """How the figure goes over the ground (a clip's `run`, units a second over its time) and turns (`spin`, radians a second): what makes the coat stream."""
        n = self.last; go = np.zeros(n); spin = np.zeros(n)
        for c in self.clips:
            a = c.lead - 1; b = c.start - 1; e = min(n, c.end)
            if c.run is not None:
                for i in range(a, e): t = (i - b) / FPS; go[i] = c.run((t % c.length) if c.loops else max(0.0, t)) * min(1.0, (i - a) / 25)
            for i in range(a, e): spin[i] = c.spin * min(1.0, (i - a) / 25)
        x = np.cumsum(go) / FPS; z = np.cumsum(spin) / FPS
        for chan, val in ((('location', 0), x * UNIT), (('rotation_euler', 2), z)): self.lay_dense(self.world, chan, val)

    def lay_dense(self, o, chan, val):
        fc = self.curve(o, *chan); fc.keyframe_points.add(len(val)); co = np.empty(2 * len(val)); co[0::2] = np.arange(1, len(val) + 1); co[1::2] = val
        fc.keyframe_points.foreach_set('co', co); fc.keyframe_points.foreach_set('interpolation', [1] * len(val)); fc.update()

    def coat(self, sheet, cols, rows, legs, **settings):
        """`sheet`: the coat's corners at rest, (rows + 1) x (cols + 1); its top row stays on the belt. `legs`: [(name, radius, [(from, to)] a frame)] it must
        hang round. Simulated as Blender's cloth, each clip from rest; the clips are shared out among a few Blenders at once (this script again, with PART)."""
        n = self.last; W = np.array([0, 0, WAIST])
        me = bpy.data.meshes.new('coat'); wide = cols + 1
        faces = [(r * wide + c, r * wide + c + 1, (r + 1) * wide + c + 1, (r + 1) * wide + c) for r in range(rows) for c in range(cols)]
        me.from_pydata([tuple(p - W) for p in sheet.reshape(-1, 3)], [], faces); coat = self.cloth = bpy.data.objects.new('coat', me); self.scene.collection.objects.link(coat); coat.parent = self.hips
        for name, radius, line in legs:
            line = np.asarray(line); mid = line.mean(1); d = line[:, 1] - line[:, 0]; far = np.linalg.norm(d, axis=1)
            bpy.ops.mesh.primitive_uv_sphere_add(segments=12, ring_count=8, radius=1); leg = bpy.context.object; leg.name = name; leg.parent = self.world; leg.rotation_mode = 'QUATERNION'
            q = np.array([Vector(k).to_track_quat('Z', 'Y')[:] for k in d]); 
            for i in range(1, len(q)):
                if q[i] @ q[i - 1] < 0: q[i] = -q[i]
            for i in range(3): self.lay_dense(leg, ('location', i), mid[:, i])
            for i in range(4): self.lay_dense(leg, ('rotation_quaternion', i), q[:, i])
            for i in range(3): self.lay_dense(leg, ('scale', i), np.full(n, radius) if i < 2 else far / 2 + radius)
            leg.modifiers.new('Collision', 'COLLISION'); leg.collision.thickness_outer = 0.01; leg.collision.cloth_friction = 2; leg.display_type = 'WIRE'
        bpy.ops.mesh.primitive_plane_add(size=600); floor = bpy.context.object; floor.name = 'floor'; floor.modifiers.new('Collision', 'COLLISION'); floor.collision.thickness_outer = 0.01; floor.display_type = 'WIRE'
        g = coat.vertex_groups.new(name='belt'); g.add(list(range(wide)), 1.0, 'REPLACE'); g.add(list(range(wide, 2 * wide)), 0.35, 'REPLACE')
        md = coat.modifiers.new('Cloth', 'CLOTH'); s = md.settings; s.vertex_group_mass = 'belt'
        for k, val in dict(dict(quality=6, mass=0.35, air_damping=1.0, tension_stiffness=25, compression_stiffness=25, shear_stiffness=8, bending_stiffness=1.2, tension_damping=8, compression_damping=8, shear_damping=6, bending_damping=1.0, pin_stiffness=6), **settings).items(): setattr(s, k, val)
        md.collision_settings.use_collision = True; md.collision_settings.distance_min = 0.008; md.collision_settings.collision_quality = 2
        part = os.environ.get('PART'); parts = 4; keep = lambda i: os.path.join(tempfile.gettempdir(), 'coat-%d-%d.npy' % (os.getppid() if part else os.getpid(), i)); out = np.zeros((n, (rows + 1) * wide, 3))
        if part is None:
            crew = [subprocess.Popen([sys.executable] + sys.argv, env=dict(os.environ, PART=str(i)), stdout=subprocess.DEVNULL) for i in range(parts)]
            for i, one in enumerate(crew):
                if one.wait() != 0: raise SystemExit('the coat: part %d failed' % i)
                out += np.load(keep(i)); os.remove(keep(i))
        else:
            load = [0] * parts; dg = bpy.context.evaluated_depsgraph_get(); ends = [c.lead for c in self.clips[1:]] + [n + 1]
            for c, end in sorted(zip(self.clips, ends), key=lambda k: k[0].lead - k[1]):
                i = int(np.argmin(load)); load[i] += end - c.lead
                if i != int(part): continue
                md.point_cache.frame_start = c.lead; md.point_cache.frame_end = end
                for f in range(c.lead, end):
                    self.scene.frame_set(f); m2 = coat.evaluated_get(dg).data; co = np.empty(len(m2.vertices) * 3); m2.vertices.foreach_get('co', co)
                    out[f - 1] = co.reshape(-1, 3) - (sheet.reshape(-1, 3) - W)  # (on his hips: how far each corner is from where it hangs at rest)
            np.save(keep(int(part)), out); sys.exit(0)
        md.point_cache.frame_start = 1; md.point_cache.frame_end = n
        return out.reshape(n, rows + 1, wide, 3)

    # --- Out ---
    CHANNELS = [('hips', 3), ('yaw', 1), ('roll', 1), ('lean', 1), ('head', 3), ('R', 3), ('Rrod', 3), ('eR', 3), ('L', 3), ('Lrod', 3), ('eL', 3), ('fR', 5), ('fL', 5), ('gun', 3), ('aim', 3), ('gup', 3), ('bat', 3), ('dir', 3),
                ('prop', 3), ('pdir', 3), ('pump', 1), ('glow', 1), ('walk', 1), ('lift', 1)]

    def save(self, path, cloth, cols, downs):
        """`cloth` thinned to `cols` columns and the rows `downs`; 30 of its frames a second, 60 of the pose's."""
        v = self.v; P = np.hstack([v[c].reshape(len(v[c]), -1) for c, _ in self.CHANNELS]); st = v['step']; bits = (st['Ro'] | st['Lo'] << 1 | st['held'] << 2 | (st['Rh'] == GUN) << 5 | (st['Lh'] == PUMP) << 6).astype(np.uint8)
        pick = np.round(np.linspace(0, cloth.shape[2] - 1, cols)).astype(int); D = cloth[:, downs][:, :, pick]
        for _ in range(2): D = np.concatenate([D[:1], (D[:-2] + 2 * D[1:-1] + D[2:]) / 4, D[-1:]])  # (its flutter faster than its 30 frames a second can show)
        blob = b'WMV1' + struct.pack('<BBBB', P.shape[1], cols, len(downs), len(self.clips)); q = lambda a: np.clip(np.round(a * 256), -32767, 32767).astype('<i2').tobytes()
        for c in self.clips:
            a = c.start - 1; f = c.frames; name = c.name.encode(); rows = np.arange(0, f, 2)
            D1 = D[a:a + f].copy()
            if c.loops:  # (its cloth's last frames eased into its first)
                for i in range(min(12, f // 3)): k = (i + 1) / (min(12, f // 3) + 1); j = f - min(12, f // 3) + i; D1[j] = D1[j] * (1 - k) + D[a - (f - j)] * k
            blob += struct.pack('<B', len(name)) + name + struct.pack('<fBHH', c.length, 1 if c.loops else 0, f, len(rows)) + q(P[a:a + f]) + bits[a:a + f].tobytes() + q(D1[rows])
            over = {s: self.stretch[s][a:a + f].max() for s in 'RL'}; print('  %-13s %.2f s%s%s' % (c.name, c.length, ' loop' if c.loops else '', ''.join('  %s arm %.2f at %.2f' % (s, x, self.stretch[s][a:a + f].argmax() / FPS) for s, x in over.items() if x > 1.04)))
        open(path, 'wb').write(blob); print('%s: %d KB, %d clips, %.1f s' % (path.split('/')[-1], len(blob) // 1024, len(self.clips), sum(c.length for c in self.clips)))
