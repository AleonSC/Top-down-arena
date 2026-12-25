"""The 3D view as the graphics card draws it, without Unity: ShotGpu.cs's recordings through OpenGL (Mesa's software renderer, or a real card),
with the game's own Assets/Resources/Shaders/View.shader and Figures.shader compiled by glslang and spirv-cross.
  gpu.py <name>       out/<name>.gpu (the shaders) against out/<name>.cpu (the camera on the CPU): how far apart, and <name>-gpu.png, <name>-cpu.png
  gpu.py <name> -o    only the first
Needs: apt-get install glslang-tools spirv-cross libegl1 libgl1-mesa-dri; pip install moderngl numpy pillow. SS=<n>: n x n samples a pixel; BIG=1: a picture twice the size (SS even)."""
import json, os, re, struct, subprocess, sys, tempfile
import numpy as np, moderngl

HERE = os.path.dirname(os.path.abspath(__file__))
SHADERS = os.path.join(HERE, '../../Assets/Resources/Shaders')
NAMES = ['_PvLens', '_PvShake', '_PvHaze', '_PvFar', '_PvLow', '_PvBody', '_PvHole', '_PvRun', '_PvTint', '_PvGhost', '_GmRight', '_GmUp', '_GmAhead', '_GmLight', '_GmRim', '_PvArtCut', '_PvWorldX', '_PvWorldY', '_PvWorldZ']
UNITY = 'float4x4 UNITY_MATRIX_VP, unity_ObjectToWorld;\n'  # what the shaders use of UnityCG.cginc
SHEET = [x for n in ('_PvArtBumps', '_PvArt') for x in (('sampler2D %s;' % n, 'Texture2D %s; SamplerState %sHow;' % (n, n)), ('tex2D(%s, ' % n, '%s.Sample(%sHow, ' % (n, n)))]  # (glslang knows only the newer way to say it)
PLAIN = ('#version 330\nin vec4 a0; in vec4 a1; uniform vec2 size; out vec4 c; void main(){ gl_Position = vec4(a0.xy / size * 2. - 1., 0., 1.); c = a1; }',
         '#version 330\nin vec4 c; out vec4 o; void main(){ o = c; }')
CORNER = 22  # numbers a corner: its place, colour, first four more, way out, second four more, where on the arena's sheet and the lamps' light on it
LAYOUT = {'View': ('3f 4f 4f 44x', 3), 'Art': ('3f 4f 4f 28x 4f', 4), 'Figures': ('3f 4f 4f 3f 4f 16x', 5)}
ORDER = {'View': (0, 1, 2), 'Art': (0, 1, 2, 3), 'Figures': (0, 2, 3, 1, 4)}  # the recording's columns as the shader's inputs (Figures.shader: place, way, color, on, edge)

def shader(name, art=False):
    """The shader's two stages as OpenGL 4.2 (art: View.shader with the arena's own pictures, its PV_ART), and where each setting stands in their settings block."""
    src = open(os.path.join(SHADERS, name + '.shader')).read()
    code = src[src.index('CGINCLUDE') + 9:src.index('ENDCG')].replace('#include "View.cginc"', open(os.path.join(SHADERS, 'View.cginc')).read()).replace('#include "UnityCG.cginc"', UNITY)
    for a, b in SHEET: code = code.replace(a, b)
    if art: code = '#define PV_ART\n' + code
    out = []
    with tempfile.TemporaryDirectory() as d:
        open(d + '/v.hlsl', 'w').write(code)
        for stage, entry in (('vert', 'Vert'), ('frag', 'Frag')):
            for c in (['glslangValidator', '-D', '-V', '-S', stage, '-e', entry, '--auto-map-bindings', '-o', d + '/' + stage, d + '/v.hlsl'],
                      ['spirv-cross', d + '/' + stage, '--version', '420', '--no-es', '--output', d + '/' + stage + '.glsl'],
                      ['spirv-cross', d + '/' + stage, '--reflect', '--output', d + '/' + stage + '.json']):
                r = subprocess.run(c, capture_output=True, text=True)
                if r.returncode:
                    sys.exit(' '.join(c[:2]) + '\n' + r.stdout + r.stderr)
            out.append((open(d + '/' + stage + '.glsl').read(), json.load(open(d + '/' + stage + '.json'))))
    return out

def read(path):
    b, at, meshes, draws = open(path, 'rb').read(), 0, [], []
    while at < len(b):
        kind = b[at:at + 1]
        if kind == b'M':
            v, n = struct.unpack_from('<ii', b, at + 1); at += 9
            corners = b[at:at + v * CORNER * 4]; at += v * CORNER * 4
            meshes.append((corners, b[at:at + n * 4])); at += n * 4
        elif kind == b'T':
            w, h = struct.unpack_from('<ii', b, at + 1); at += 9
            draws.append(('pose', w, h, b[at:at + w * h * 16])); at += w * h * 16
        elif kind == b'C':
            draws.append(('clear',)); at += 1
        else:
            mesh, start, n, add, own, art = struct.unpack_from('<iiiBBB', b, at + 1); at += 16
            sets = struct.unpack_from('<%df' % (len(NAMES) * 4 + 16), b, at) if own else None  # its matrix, then the settings
            at += len(NAMES) * 16 + 64 if own else 0
            draws.append(('draw', mesh, start, n, add, own, art, sets))
    return meshes, draws

class Program:
    def __init__(self, gl, name, art=False):
        (v, vj), (f, fj) = shader(name, art); name = 'Art' if art else name
        self.prog = gl.program(vertex_shader=v, fragment_shader=f)
        self.blocks = []  # each stage's settings: a buffer and the offsets in it
        for i, (code, j) in enumerate(((v, vj), (f, fj))):
            u = j['ubos'][0]; mem = {m['name']: m for m in j['types'][u['type']]['members']}
            block = next(l.split()[-1] for l in code.splitlines() if 'uniform' in l and u['name'].strip('$').strip('_') in l)
            self.blocks.append([mem, gl.buffer(reserve=u['block_size']), bytearray(u['block_size'])])
            self.prog[block].binding = i
        inputs = {int(i): n for i, n in re.findall(r'layout\(location = (\d+)\) in \w+ (\w+);', v)}
        self.fmt = LAYOUT[name][0]
        self.inputs = [inputs[i] for i in ORDER[name]]
        for n in self.prog:
            if 'GmPose' in n: self.prog[n].value = 0
            if 'PvArt' in n and isinstance(self.prog[n], moderngl.Uniform): self.prog[n].value = 4 if 'Bumps' in n else 3  # the sheet, its relief

    def set(self, sets, w, h):
        for i, (mem, buf, data) in enumerate(self.blocks):
            for k, name in enumerate(NAMES):
                if name in mem: struct.pack_into('<4f', data, mem[name]['offset'], *sets[k * 4 + 16:k * 4 + 20])
            for name, m in (('unity_ObjectToWorld', np.array(sets[:16], np.float32).reshape(4, 4)), ('UNITY_MATRIX_VP', np.array([[2 / w, 0, 0, -1], [0, 2 / h, 0, -1], [0, 0, -0.02, -0.98], [0, 0, 0, 1]], np.float32))):  # GL.LoadPixelMatrix
                if name in mem: struct.pack_into('<16f', data, mem[name]['offset'], *m.T.flatten())  # (column by column, as Unity sends it)
            buf.write(data); buf.bind_to_uniform_block(i)

class Card:
    def __init__(self, w, h, ss):
        self.w, self.h, self.ss, self.big = w, h, ss, 2 if os.environ.get('BIG') and ss % 2 == 0 else 1
        self.gl = moderngl.create_standalone_context(backend='egl', require=420)
        self.own = {'View': Program(self.gl, 'View'), 'Art': Program(self.gl, 'View', True), 'Figures': Program(self.gl, 'Figures')}
        self.plain = self.gl.program(vertex_shader=PLAIN[0], fragment_shader=PLAIN[1]); self.plain['size'] = (w, h)
        deep = self.gl.depth_texture((w * ss, h * ss))
        self.fbo = self.gl.framebuffer(self.gl.texture((w * ss, h * ss), 4), deep)
        self.deep = self.gl.framebuffer([], deep)  # (to clear the depth alone)

    def sheet(self, path, at):  # (at: the texture unit; bossclip.py has its own)
        from PIL import Image
        im = Image.open(path).convert('RGB').transpose(Image.FLIP_TOP_BOTTOM); t = self.gl.texture(im.size, 3, im.tobytes()); t.build_mipmaps()
        t.filter = (moderngl.LINEAR_MIPMAP_LINEAR, moderngl.LINEAR); t.anisotropy = 8.; t.repeat_x = t.repeat_y = False; t.use(at)

    def draw(self, path, back=(10, 12, 18)):
        """The recording as a picture (H x W x 3)."""
        gl = self.gl; self.fbo.use(); self.fbo.clear(*[c / 255 for c in back], 1); gl.enable(moderngl.BLEND); gl.disable(moderngl.CULL_FACE)
        meshes, draws = read(path); made = {}; pose = None
        for end, at in (('.sheet', 3), ('.bumps', 4)):
            if os.path.exists(path[:-4] + end): self.sheet(path[:-4] + end, at)
        for d in draws:
            if d[0] == 'pose':
                if pose: pose.release()
                pose = gl.texture(d[1:3], 4, d[3], dtype='f4'); pose.filter = (moderngl.NEAREST, moderngl.NEAREST); pose.use(0)
                continue
            if d[0] == 'clear':
                self.fbo.depth_mask = True; self.deep.use(); self.deep.clear(depth=1.0); self.fbo.use()
                continue
            _, mesh, start, n, add, own, art, sets = d
            if n == 0: continue
            gl.blend_func = (moderngl.ONE, moderngl.ONE_MINUS_SRC_ALPHA) if own else (moderngl.SRC_ALPHA, moderngl.ONE if add else moderngl.ONE_MINUS_SRC_ALPHA)
            if own > 1:  # hidden by the depth buffer; Figures.shader's first pass (2) writes it, its second (3) and View.shader (9) don't
                gl.enable(moderngl.DEPTH_TEST); gl.depth_func = '<=' if own == 9 else '<'; self.fbo.depth_mask = own == 2
            else:
                gl.disable(moderngl.DEPTH_TEST); self.fbo.depth_mask = False
            kind = 'Figures' if 1 < own < 9 else 'Art' if art else 'View' if own else ''
            key = (mesh, kind)
            if key not in made:
                vb, ib = gl.buffer(meshes[mesh][0]), gl.buffer(meshes[mesh][1])
                p = self.own.get(kind)
                made[key] = gl.vertex_array(p.prog, [(vb, p.fmt, *p.inputs)], ib) if p else gl.vertex_array(self.plain, [(vb, '3f 4f 60x', 'a0', 'a1')], ib)
            if own:
                self.own[kind].set(sets, self.w, self.h)
            made[key].render(moderngl.TRIANGLES, vertices=n, first=start)
        self.fbo.depth_mask = True
        px = np.frombuffer(self.fbo.read(components=3), np.uint8).reshape(self.h * self.big, self.ss // self.big, self.w * self.big, self.ss // self.big, 3)[::-1].astype(np.float32).mean((1, 3))
        for vao in made.values(): vao.release()
        return (px + 0.5).astype(np.uint8)

if __name__ == '__main__':
    from PIL import Image
    ss = int(os.environ.get('SS', '2')); card = Card(1280, 720, ss)
    names = [a for a in sys.argv[1:] if a != '-o']
    for name in names:
        p = os.path.join(HERE, 'out', name)
        a = card.draw(p + '.gpu'); Image.fromarray(a).save(p + '-gpu.png')
        if '-o' in sys.argv: continue
        b = card.draw(p + '.cpu'); Image.fromarray(b).save(p + '-cpu.png')
        d = np.abs(a.astype(int) - b).max(2); ys, xs = np.where(d > 24)
        print('%s: graphics card against CPU: most off by %d, off by > 8: %d, > 24: %d pixels%s' % (name, d.max(), (d > 8).sum(), len(xs),
              ' in %d,%d..%d,%d' % (xs.min(), ys.min(), xs.max(), ys.max()) if len(xs) else ''))
