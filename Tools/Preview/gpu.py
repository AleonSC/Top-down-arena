"""The 3D view as the graphics card draws it, without Unity: ShotGpu.cs's recordings through OpenGL (Mesa's software renderer, or a real card),
with the game's own Assets/Resources/Shaders/View.shader compiled by glslang and spirv-cross.
  gpu.py <name>   out/<name>.gpu (the shader) against out/<name>.cpu (the camera on the CPU): how far apart, and <name>-gpu.png, <name>-cpu.png
Needs: apt-get install glslang-tools spirv-cross libegl1 libgl1-mesa-dri; pip install moderngl numpy pillow. SS=<n>: n x n samples a pixel."""
import json, os, struct, subprocess, sys, tempfile
import numpy as np, moderngl

HERE = os.path.dirname(os.path.abspath(__file__))
NAMES = ['_PvLens', '_PvShake', '_PvHaze', '_PvFar', '_PvLow', '_PvBody', '_PvHole', '_PvRun', '_PvTint', '_PvGhost']
UNITY = 'float4x4 UNITY_MATRIX_VP, unity_ObjectToWorld;\n'  # what View.shader uses of UnityCG.cginc
PLAIN = ('#version 330\nin vec4 a0; in vec4 a1; uniform vec2 size; out vec4 c; void main(){ gl_Position = vec4(a0.xy / size * 2. - 1., 0., 1.); c = a1; }',
         '#version 330\nin vec4 c; out vec4 o; void main(){ o = c; }')

def shader():
    """View.shader's two stages as OpenGL 4.2, and where each setting stands in their settings block."""
    src = open(os.path.join(HERE, '../../Assets/Resources/Shaders/View.shader')).read()
    code = src[src.index('CGINCLUDE') + 9:src.index('ENDCG')].replace('#include "UnityCG.cginc"', UNITY)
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
        if b[at:at + 1] == b'M':
            v, n = struct.unpack_from('<ii', b, at + 1); at += 9
            corners = b[at:at + v * 44]; at += v * 44
            meshes.append((corners, b[at:at + n * 4])); at += n * 4
        else:
            mesh, start, n, add, own = struct.unpack_from('<iiiBB', b, at + 1); at += 15
            sets = struct.unpack_from('<%df' % (len(NAMES) * 4 + 16), b, at) if own else None  # its matrix, then the settings
            at += len(NAMES) * 16 + 64 if own else 0
            draws.append((mesh, start, n, add, sets))
    return meshes, draws

class Card:
    def __init__(self, w, h, ss):
        self.w, self.h, self.ss = w, h, ss
        self.gl = moderngl.create_standalone_context(backend='egl', require=420)
        (v, vj), (f, fj) = shader()
        self.view = self.gl.program(vertex_shader=v, fragment_shader=f)
        self.plain = self.gl.program(vertex_shader=PLAIN[0], fragment_shader=PLAIN[1]); self.plain['size'] = (w, h)
        self.blocks = []  # each stage's settings: a buffer and the offsets in it
        for i, (code, j) in enumerate(((v, vj), (f, fj))):
            u = j['ubos'][0]; mem = {m['name']: m for m in j['types'][u['type']]['members']}
            name = next(l.split()[-1] for l in code.splitlines() if 'uniform' in l and u['name'].strip('$').strip('_') in l)
            self.blocks.append([name, mem, self.gl.buffer(reserve=u['block_size']), bytearray(u['block_size'])])
            self.view[name].binding = i
        self.inputs = [next(l for l in v.splitlines() if 'layout(location = %d) in' % i in l).split()[-1].strip(';') for i in range(3)]
        self.fbo = self.gl.simple_framebuffer((w * ss, h * ss), 4)

    def draw(self, path, back=(10, 12, 18)):
        """The recording as a picture (H x W x 3)."""
        gl = self.gl; self.fbo.use(); self.fbo.clear(*[c / 255 for c in back], 1); gl.enable(moderngl.BLEND); gl.disable(moderngl.DEPTH_TEST | moderngl.CULL_FACE)
        meshes, draws = read(path); made = {}
        for mesh, start, n, add, sets in draws:
            gl.blend_func = (moderngl.ONE, moderngl.ONE_MINUS_SRC_ALPHA) if sets else (moderngl.SRC_ALPHA, moderngl.ONE if add else moderngl.ONE_MINUS_SRC_ALPHA)
            key = (mesh, sets is not None)
            if n == 0: continue
            if key not in made:
                vb, ib = gl.buffer(meshes[mesh][0]), gl.buffer(meshes[mesh][1])
                made[key] = gl.vertex_array(self.view, [(vb, '3f 4f 4f', *self.inputs)], ib) if sets else gl.vertex_array(self.plain, [(vb, '3f 4f 16x', 'a0', 'a1')], ib)
            if sets:
                for i, (_, mem, buf, data) in enumerate(self.blocks):
                    for k, name in enumerate(NAMES):
                        if name in mem: struct.pack_into('<4f', data, mem[name]['offset'], *sets[k * 4 + 16:k * 4 + 20])
                    for name, m in (('unity_ObjectToWorld', np.array(sets[:16], np.float32).reshape(4, 4)), ('UNITY_MATRIX_VP', np.array([[2 / self.w, 0, 0, -1], [0, 2 / self.h, 0, -1], [0, 0, -0.02, -0.98], [0, 0, 0, 1]], np.float32))):  # GL.LoadPixelMatrix
                        if name in mem: struct.pack_into('<16f', data, mem[name]['offset'], *m.T.flatten())  # (column by column, as Unity sends it)
                    buf.write(data); buf.bind_to_uniform_block(i)
            made[key].render(moderngl.TRIANGLES, vertices=n, first=start)
        px = np.frombuffer(self.fbo.read(components=3), np.uint8).reshape(self.h, self.ss, self.w, self.ss, 3)[::-1].astype(np.float32).mean((1, 3))
        for vao in made.values(): vao.release()
        return (px + 0.5).astype(np.uint8)

if __name__ == '__main__':
    from PIL import Image
    ss = int(os.environ.get('SS', '2')); card = Card(1280, 720, ss)
    for name in sys.argv[1:]:
        p = os.path.join(HERE, 'out', name)
        a, b = (card.draw(p + e) for e in ('.gpu', '.cpu'))
        Image.fromarray(a).save(p + '-gpu.png'); Image.fromarray(b).save(p + '-cpu.png')
        d = np.abs(a.astype(int) - b).max(2); ys, xs = np.where(d > 24)
        print('%s: graphics card against CPU: most off by %d, off by > 8: %d, > 24: %d pixels%s' % (name, d.max(), (d > 8).sum(), len(xs),
              ' in %d,%d..%d,%d' % (xs.min(), ys.min(), xs.max(), ys.max()) if len(xs) else ''))
