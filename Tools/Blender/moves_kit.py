"""Animating in Blender for the game (Docs/BlenderModels.md, "Moves made in Blender"): a boss whose parts the game places gets a rig of controls keyed on
one timeline, clip after clip, with Blender's curves and noise, and something loose on it (a coat, an egg sac) simulated; `Rig.save` writes every frame of
it as one small file, played by Assets/Scripts/Game/Views/Models/BossMoves.cs. warden_moves.py and queen_moves.py have the bosses' own rigs and clips."""
import math, os, struct, subprocess, sys, tempfile
import numpy as np
import bpy
from mathutils import Matrix, Vector

FPS = 60; UNIT = 0.04
EASES = {None: ('BEZIER', 'AUTO'), 'hit': ('EXPO', 'EASE_IN'), 'fall': ('QUAD', 'EASE_IN'), 'out': ('CUBIC', 'EASE_OUT'), 'kick': ('EXPO', 'EASE_OUT'), 'over': ('BACK', 'EASE_OUT'), 'line': ('LINEAR', 'AUTO'), 'hold': ('CONSTANT', 'AUTO')}


class F(tuple):
    """A place or way in the figure's own frame."""
    def __new__(cls, x, y, z): return super().__new__(cls, (x, y, z))


def unit(v): v = np.asarray(v, float); return v / max(1e-9, np.linalg.norm(v))


class Clip:
    def __init__(self, name, length, loops=False, spin=0.0, run=None):
        self.name = name; self.length = length; self.loops = loops; self.keys = []; self.shakes = []; self.spin = spin; self.run = run; self.round = {}  # (a loop's controls that have gone on by this much each time round)
    def __call__(self, t, ease=None, **kw): self.keys.append((t, ease, kw)); return self
    def shake(self, t0, t1, chan, amp, period=0.09):
        """Trembling: Blender's noise on a control between two times."""
        self.shakes.append((t0, t1, chan, amp, period)); return self


class Rig:
    """A boss's controls. Its own class says where each one's curves are (`where`), which are keyed first (`FIRST`), which jump (`STEPS`) and what a key's
    value comes to there (`place`)."""
    FIRST = (); STEPS = ()
    def __init__(self, name, rest):
        self.rest = rest; self.clips = []; s = self.scene = bpy.context.scene
        s.render.fps = FPS; s.gravity = (0, 0, -9.81); s.unit_settings.system = 'METRIC'
        for o in list(bpy.data.objects): bpy.data.objects.remove(o)
        self.world = self.empty(name, None); self.world.scale = (UNIT,) * 3; self.curves = {}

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
        raise NotImplementedError
    def place(self, chan, val, frame): return val
    def key(self, chan, frame, val, ease):
        for (o, p, i), v in zip(self.where(chan), np.atleast_1d(np.asarray(val, float))):
            k = self.curve(o, p, i).keyframe_points.insert(frame, float(v), options={'FAST'}); k.interpolation, k.easing = EASES['hold'] if chan in self.STEPS else EASES[ease]
            k.handle_left_type = k.handle_right_type = 'AUTO_CLAMPED'
    def at(self, chan, frame): return np.array([self.curve(*w).evaluate(frame) for w in self.where(chan)])
    def every(self, chan):
        """A control on every frame."""
        return np.array([[self.curve(*w).evaluate(float(f)) for f in range(1, self.last + 1)] for w in self.where(chan)]).T

    def lay(self):
        """Every clip's keys on the timeline: a moment to come into it from rest, then it (a loop: once before and once after too, so it runs on and its
        cloth is in its swing). What a clip doesn't key is at rest; a key before 0 (to -0.6) is on the way in. ONLY=<names> keeps just those clips, to work on them."""
        at = 1; marks = []
        if os.environ.get('ONLY'): self.clips = [c for c in self.clips if c.name in os.environ['ONLY'].split(',')]
        for c in self.clips:
            marks.append((at, None, self.rest)); n = int(round(c.length * FPS)); c.lead = at; c.start = start = at + 40 + (n if c.loops else 0); c.end = start + n; c.frames = n if c.loops else n + 1
            at = c.end + 6 + (n if c.loops else 0); c.keys.sort(key=lambda k: k[0]); used = set(k for _, _, kw in c.keys for k in kw)
            into = [k for k in c.keys if k[0] < 0]; c.keys = c.keys[len(into):]; marks += [(c.lead + 40 + t * FPS, ease, kw) for t, ease, kw in into]
            if c.loops:
                for off in (-n, 0, n): marks.append((start + off, None, {k: v for k, v in self.rest.items() if k not in used})); marks += [(start + off + t * FPS, ease, {k: tuple(np.add(v, np.multiply(c.round[k], off // n))) if k in c.round else v for k, v in kw.items()}) for t, ease, kw in c.keys if t < c.length]
            else:
                first = dict(self.rest)
                for t, _, kw in c.keys:
                    if t <= 0: first.update(kw)
                marks += ([] if into else [(c.lead + 20, None, first)]) + [(start, None, first)] + [(start + t * FPS, ease, kw) for t, ease, kw in c.keys]
        for fr, ease, kw in marks:
            for k in self.FIRST:
                if k in kw: self.key(k, fr, kw[k], ease)
        for fc in self.curves.values(): fc.update()
        for fr, ease, kw in marks:  # (the body first: a place given in another frame needs it)
            for k, v in kw.items():
                if k not in self.FIRST: self.key(k, fr, self.place(k, v, fr), ease)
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

    def travel(self, turn=0.0):
        """How the figure goes over the ground (a clip's `run`, units a second over its time) and turns (`spin`, radians a second; `turn`: how far on every frame,
        besides): what makes the coat stream."""
        n = self.last; go = np.zeros(n); spin = np.zeros(n)
        for c in self.clips:
            a = c.lead - 1; b = c.start - 1; e = min(n, c.end)
            if c.run is not None:
                for i in range(a, e): t = (i - b) / FPS; go[i] = c.run((t % c.length) if c.loops else max(0.0, t)) * min(1.0, (i - a) / 25)
            for i in range(a, e): spin[i] = c.spin * min(1.0, (i - a) / 25)
        x = np.cumsum(go) / FPS; z = np.cumsum(spin) / FPS + turn
        for chan, val in ((('location', 0), x * UNIT), (('rotation_euler', 2), z)): self.lay_dense(self.world, chan, val)

    def lay_dense(self, o, chan, val):
        fc = self.curve(o, *chan); fc.keyframe_points.add(len(val)); co = np.empty(2 * len(val)); co[0::2] = np.arange(1, len(val) + 1); co[1::2] = val
        fc.keyframe_points.foreach_set('co', co); fc.keyframe_points.foreach_set('interpolation', [1] * len(val)); fc.update()

    def capsule(self, name, radius, line):
        """Something round for a cloth to hang over (a leg, an arm): `line`: where it runs from and to in the figure's frame, every frame."""
        line = np.asarray(line); mid = line.mean(1); d = line[:, 1] - line[:, 0]; far = np.linalg.norm(d, axis=1)
        bpy.ops.mesh.primitive_uv_sphere_add(segments=12, ring_count=8, radius=1); o = bpy.context.object; o.name = name; o.parent = self.world; o.rotation_mode = 'QUATERNION'
        q = np.array([Vector(k).to_track_quat('Z', 'Y')[:] for k in d])
        for i in range(1, len(q)):
            if q[i] @ q[i - 1] < 0: q[i] = -q[i]
        for i in range(3): self.lay_dense(o, ('location', i), mid[:, i])
        for i in range(4): self.lay_dense(o, ('rotation_quaternion', i), q[:, i])
        for i in range(3): self.lay_dense(o, ('scale', i), np.full(len(d), radius) if i < 2 else far / 2 + radius)
        self.solid(o); return o

    def solid(self, o, friction=2):
        """What cloth can't go through."""
        o.modifiers.new('Collision', 'COLLISION'); o.collision.thickness_outer = 0.01; o.collision.cloth_friction = friction; o.display_type = 'WIRE'

    def simulate(self, ob, md, count):
        """Every frame's corners of `ob` (`count` of them, in its own frame) as its modifier `md` simulates them, each clip from rest; the clips are shared out
        among a few Blenders at once (this script again, with PART)."""
        return self.simulate_all([(ob, md, count)])[0]

    def simulate_all(self, cloths):
        """The same for several at once: [(ob, md, count)], on whatever each hangs on. Once in a script."""
        n = self.last; ends = np.cumsum([0] + [k for _, _, k in cloths])
        part = os.environ.get('PART'); parts = 4; keep = lambda i: os.path.join(tempfile.gettempdir(), 'moves-%d-%d.npy' % (os.getppid() if part else os.getpid(), i)); out = np.zeros((n, ends[-1], 3))
        if part is None:
            crew = [subprocess.Popen([sys.executable] + sys.argv, env=dict(os.environ, PART=str(i)), stdout=subprocess.DEVNULL) for i in range(parts)]
            for i, one in enumerate(crew):
                if one.wait() != 0: raise SystemExit('the simulation: part %d failed' % i)
                out += np.load(keep(i)); os.remove(keep(i))
        else:
            load = [0] * parts; dg = bpy.context.evaluated_depsgraph_get(); stops = [c.lead for c in self.clips[1:]] + [n + 1]
            for c, end in sorted(zip(self.clips, stops), key=lambda k: k[0].lead - k[1]):
                i = int(np.argmin(load)); load[i] += end - c.lead
                if i != int(part): continue
                for _, md, _ in cloths: md.point_cache.frame_start = c.lead; md.point_cache.frame_end = end
                for f in range(c.lead, end):
                    self.scene.frame_set(f)
                    for j, (ob, _, k) in enumerate(cloths): m2 = ob.evaluated_get(dg).data; co = np.empty(len(m2.vertices) * 3); m2.vertices.foreach_get('co', co); out[f - 1, ends[j]:ends[j + 1]] = co.reshape(-1, 3)
            np.save(keep(int(part)), out); sys.exit(0)
        for _, md, _ in cloths: md.point_cache.frame_start = 1; md.point_cache.frame_end = n
        return [out[:, ends[j]:ends[j + 1]] for j in range(len(cloths))]

    # --- Out ---
    def save(self, path, pose, bits, loose, rest=None):
        """`pose`: every frame's numbers; `bits`: its byte of what jumps; `loose`: how far each spot of what's simulated is from its place (frames x rows x columns
        x 3), 30 of its frames a second, 60 of the pose's; `rest`: those places, if the game needs them."""
        D = loose
        for _ in range(2): D = np.concatenate([D[:1], (D[:-2] + 2 * D[1:-1] + D[2:]) / 4, D[-1:]])  # (its flutter faster than its 30 frames a second can show)
        q = lambda a: np.clip(np.round(a * 256), -32767, 32767).astype('<i2').tobytes()
        blob = (b'WMV1' if rest is None else b'WMV2') + struct.pack('<BBBB', pose.shape[1], D.shape[2], D.shape[1], len(self.clips)) + (b'' if rest is None else q(rest))
        head = len(blob); kept = self.kept(path, blob) if os.environ.get('KEEP') else {}
        for c in self.clips:
            blob = blob[:head]; a = c.start - 1; f = c.frames; name = c.name.encode(); rows = np.arange(0, f, 2)
            D1 = D[a:a + f].copy()
            if c.loops:  # (its last frames eased into its first)
                for i in range(min(12, f // 3)): k = (i + 1) / (min(12, f // 3) + 1); j = f - min(12, f // 3) + i; D1[j] = D1[j] * (1 - k) + D[a - (f - j)] * k
            kept[c.name] = struct.pack('<B', len(name)) + name + struct.pack('<fBHH', c.length, 1 if c.loops else 0, f, len(rows)) + q(pose[a:a + f]) + bits[a:a + f].tobytes() + q(D1[rows])
            print('  %-13s %.2f s%s%s' % (c.name, c.length, ' loop' if c.loops else '', self.warn(a, a + f)))
        blob = blob[:7] + struct.pack('<B', len(kept)) + blob[8:head] + b''.join(kept.values())
        open(path, 'wb').write(blob); print('%s: %d KB, %d clips (%d written now)' % (path.split('/')[-1], len(blob) // 1024, len(kept), len(self.clips)))
    def kept(self, path, head):
        """The clips the file has, byte for byte. KEEP=1 with ONLY=<names>: just those are made anew (or added), the rest stay as they are."""
        old = open(path, 'rb').read(); at = len(head); numbers, cols, rows, n = struct.unpack('<BBBB', old[4:8]); out = {}
        if old[:7] != head[:7] or old[8:at] != head[8:]: raise SystemExit('KEEP: the numbers of a pose have changed: make every clip anew')
        for _ in range(n):
            a = at; k = old[at]; name = old[at + 1:at + 1 + k].decode(); f, r = struct.unpack('<HH', old[at + k + 6:at + k + 10]); at += k + 10 + f * (2 * numbers + 1) + r * rows * cols * 6; out[name] = old[a:at]
        if at != len(old): raise SystemExit('KEEP: the file is not as expected')
        return out
    def warn(self, a, b): return ''
