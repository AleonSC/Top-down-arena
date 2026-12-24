"""The 3D view as the graphics card draws it, without Unity: ShotGpu.cs's recordings through OpenGL (Mesa's software renderer, or a real card),
with the game's own Assets/Resources/Shaders/View.shader compiled by glslang and spirv-cross.
  gpu.py <name>   out/<name>.gpu (the shader) against out/<name>.cpu (the camera on the CPU): how far apart, and <name>-gpu.png, <name>-cpu.png
Needs: apt-get install glslang-tools spirv-cross libegl1 libgl1-mesa-dri; pip install moderngl numpy pillow. SS=<n>: n x n samples a pixel."""
import json, os, struct, subprocess, sys, tempfile
import numpy as np, moderngl

HERE = os.path.dirname(os.path.abspath(__file__))
NAMES = ['_PvLens', '_PvShake', '_PvHaze', '_PvFar', '_PvLow', '_PvBody', '_PvHole', '_PvRun', '_PvTint', '_PvGhost']
UNITY = 'float4x4 UNITY_MATRIX_VP, unity_ObjectToWorld;\n'  # what View.shader uses of UnityCG.cginc
SHEET = [('sampler2D _PvArt;', 'Texture2D _PvArt; SamplerState _PvArtHow;'), ('tex2D(_PvArt, ', '_PvArt.Sample(_PvArtHow, ')]  # (glslang knows only the newer way to say it)
PLAIN = ('#version 330\nin vec4 a0; in vec4 a1; uniform vec2 size; out vec4 c; void main(){ gl_Position = vec4(a0.xy / size * 2. - 1., 0., 1.); c = a1; }',
         '#version 330\nin vec4 c; out vec4 o; void main(){ o = c; }')

def shader(art):
    """View.shader's two stages as OpenGL 4.2 (art: with the arena's own pictures, its PV_ART), and where each setting stands in their settings block."""
    src = open(os.path.join(HERE, '../../Assets/Resources/Shaders/View.shader')).read()
    code = src[src.index('CGINCLUDE') + 9:src.index('ENDCG')].replace('#include "UnityCG.cginc"', UNITY)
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
        if b[at:at + 1] == b'M':
            v, n = struct.unpack_from('<ii', b, at + 1); at += 9
            corners = b[at:at + v * 52]; at += v * 52
            meshes.append((corners, b[at:at + n * 4])); at += n * 4
        else:
            mesh, start, n, add, own = struct.unpack_from('<iiiBB', b, at + 1); at += 15
            sets = struct.unpack_from('<%df' % (len(NAMES) * 4 + 16), b, at) if own else None  # its matrix, then the settings
            at += len(NAMES) * 16 + 64 if own else 0
            draws.append((mesh, start, n, add, sets, own == 2))
    return meshes, draws

class Card:
    def __init__(self, w, h, ss):
        self.w, self.h, self.ss = w, h, ss
        self.gl = moderngl.create_standalone_context(backend='egl', require=420)
        self.looks = [self.look(*shader(art)) for art in (False, True)]
        self.plain = self.gl.program(vertex_shader=PLAIN[0], fragment_shader=PLAIN[1]); self.plain['size'] = (w, h)
        self.fbo = self.gl.simple_framebuffer((w * ss, h * ss), 4)

    def look(self, vert, frag):
        """The shader one way: its program, each stage's settings (a buffer and the offsets in it), its corners' parts."""
        (v, vj), (f, fj) = vert, frag; view = self.gl.program(vertex_shader=v, fragment_shader=f); blocks = []
        for i, (code, j) in enumerate(((v, vj), (f, fj))):
            u = j['ubos'][0]; mem = {m['name']: m for m in j['types'][u['type']]['members']}
            name = next(l.split()[-1] for l in code.splitlines() if 'uniform' in l and u['name'].strip('$').strip('_') in l)
            blocks.append([name, mem, self.gl.buffer(reserve=u['block_size']), bytearray(u['block_size'])])
            view[name].binding = i
        inputs = [l.split()[-1].strip(';') for l in sorted(l for l in v.splitlines() if l.startswith('layout(location') and ' in ' in l)]
        for name in view:
            if isinstance(view[name], moderngl.Uniform) and view[name].gl_type == 0x8B5E: view[name].value = 3  # the sheet
        return view, blocks, inputs

    def sheet(self, path):
        from PIL import Image
        im = Image.open(path).convert('RGB').transpose(Image.FLIP_TOP_BOTTOM); t = self.gl.texture(im.size, 3, im.tobytes()); t.build_mipmaps()
        t.filter = (moderngl.LINEAR_MIPMAP_LINEAR, moderngl.LINEAR); t.anisotropy = 8.; t.repeat_x = t.repeat_y = False; t.use(3)

    def draw(self, path, back=(10, 12, 18)):
        """The recording as a picture (H x W x 3)."""
        gl = self.gl; self.fbo.use(); self.fbo.clear(*[c / 255 for c in back], 1); gl.enable(moderngl.BLEND); gl.disable(moderngl.DEPTH_TEST | moderngl.CULL_FACE)
        meshes, draws = read(path); made = {}
        if os.path.exists(path[:-4] + '.sheet'): self.sheet(path[:-4] + '.sheet')
        for mesh, start, n, add, sets, art in draws:
            gl.blend_func = (moderngl.ONE, moderngl.ONE_MINUS_SRC_ALPHA) if sets else (moderngl.SRC_ALPHA, moderngl.ONE if add else moderngl.ONE_MINUS_SRC_ALPHA)
            view, blocks, inputs = self.looks[art]; key = (mesh, sets is not None, art)
            if n == 0: continue
            if key not in made:
                vb, ib = gl.buffer(meshes[mesh][0]), gl.buffer(meshes[mesh][1])
                made[key] = gl.vertex_array(view, [(vb, '3f 4f 4f 2f' if art else '3f 4f 4f 8x', *inputs)], ib) if sets else gl.vertex_array(self.plain, [(vb, '3f 4f 24x', 'a0', 'a1')], ib)
            if sets:
                for i, (_, mem, buf, data) in enumerate(blocks):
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
