"""Finds surfaces of the 3D view's models that fight over the same place (they flicker as the camera or the model moves): draws ShotFlicker.cs's recordings
with the game's own Figures.shader twice, the second time without the face that won each pixel, and counts the pixels where the two are as good as equally
far away and don't look the same.
  zfight.py <out.tsv> <recording.gpu> ...   (flicker.sh runs it)   ZFPIC=<dir>: a picture of each, its fights in magenta
Needs what gpu.py needs."""
import os, sys, struct
import numpy as np, moderngl
import gpu

FULL = int(os.environ.get('ZFFULL', '160'))  # figures on the screen in a full fight, each with its slice of the depth buffer
STEPS = 4                                    # steps of the depth buffer (2^-24) between two surfaces under which they fight: what the card's sums are off by
APART = 26                                   # of 255: colours this far apart are seen to flicker

def patch(code):
    """Figures.shader telling, beside each pixel's colour, which face it is and how far away it's ordered."""
    code = code.replace('float4 mid : TEXCOORD5;', 'float4 mid : TEXCOORD5; float2 far : TEXCOORD6; nointerpolation float2 of : TEXCOORD7;')
    code = code.replace('Dot d = PvDot(c1, color,', 'o.far = float2(far1, 1); o.of = float2(v.on.x, mode); Dot d = PvDot(c1, color,')
    code = code.replace('float4 Frag(Lit i) : SV_Target\n', 'float4 _ZfDraw; Texture2D<float4> _ZfWon;\nstruct Two { float4 c : SV_Target0; float4 of : SV_Target1; };\nfloat4 FragOne(Lit i)\n')
    return code + '''
    Two FragZf(Lit i, uint prim : SV_PrimitiveID)
    {
        Two t;
        clip(i.of.y > 0.5 ? -1 : 1);  // (an edge, drawn with what it's the edge of: not a surface)
        if (_ZfDraw.y > 0) { float4 w = _ZfWon.Load(int3(i.pos.xy, 0)); clip(abs(w.x - _ZfDraw.x) < 0.5 && abs(w.y - (float)prim) < 0.5 ? -1 : 1); }
        t.c = FragOne(i); t.of = float4(_ZfDraw.x, (float)prim, i.far.x, i.of.x); return t;
    }
'''

class Peel(gpu.Program):
    def __init__(self, gl):
        src = open(os.path.join(gpu.SHADERS, 'Figures.shader')).read()
        code = src[src.index('CGINCLUDE') + 9:src.index('ENDCG')].replace('#include "View.cginc"', open(os.path.join(gpu.SHADERS, 'View.cginc')).read()).replace('#include "UnityCG.cginc"', gpu.UNITY)
        real = gpu.shader; gpu.shader = lambda name, art=False, entry='Vert': gpu.compile_stages(patch(code), (('vert', 'Vert'), ('frag', 'FragZf')))
        try: super().__init__(gl, 'Figures')
        finally: gpu.shader = real
        for n in self.prog:
            if 'ZfWon' in n: self.prog[n].value = 5
    def zf(self, draw, second):
        for i, (mem, buf, data) in enumerate(self.blocks):
            if '_ZfDraw' in mem: struct.pack_into('<4f', data, mem['_ZfDraw']['offset'], draw, second, 0, 0); buf.write(data); buf.bind_to_uniform_block(i)

class Finder:
    def __init__(self, w=1280, h=720):
        self.w, self.h = w, h; self.gl = gl = moderngl.create_standalone_context(backend='egl', require=420); self.prog = Peel(gl)
        self.side = [(gl.texture((w, h), 4, dtype='f4'), gl.texture((w, h), 4, dtype='f4')) for _ in range(2)]
        self.fbo = [gl.framebuffer(list(t), gl.depth_texture((w, h))) for t in self.side]
        for t in self.side: t[1].filter = (moderngl.NEAREST, moderngl.NEAREST)

    def layers(self, path):
        """The nearest two solid surfaces at each pixel: ((colour, which), (colour, which)), which: its draw, face, distance and group."""
        gl = self.gl; meshes, draws = gpu.read(path); made = {}; pose = None; out = []
        for d in draws:
            if d[0] == 'pose': pose = gl.texture(d[1:3], 4, d[3], dtype='f4'); pose.filter = (moderngl.NEAREST, moderngl.NEAREST)
        for second in (0, 1):
            f = self.fbo[second]; f.use(); f.clear(0, 0, 0, 0, depth=1.0); gl.disable(moderngl.BLEND | moderngl.CULL_FACE); gl.enable(moderngl.DEPTH_TEST); gl.depth_func = '<'
            if pose: pose.use(0)
            self.side[0][1].use(5)
            for i, d in enumerate(draws):
                if d[0] != 'draw' or d[5] != 2 or d[3] == 0 or d[7][3] != 0: continue  # (only the solid models themselves: no edges)
                _, mesh, start, n, _, _, _, sets = d
                if mesh not in made: made[mesh] = gl.vertex_array(self.prog.prog, [(gl.buffer(meshes[mesh][0]), self.prog.fmt, *self.prog.inputs)], gl.buffer(meshes[mesh][1]))
                self.prog.set(sets, self.w, self.h); self.prog.zf(i + 1, second); made[mesh].render(moderngl.TRIANGLES, vertices=n, first=start)
            out.append(tuple(np.frombuffer(f.read(components=4, attachment=k, dtype='f4'), np.float32).reshape(self.h, self.w, 4)[::-1] for k in (0, 1)))
        for v in made.values(): v.release()
        if pose: pose.release()
        return out, draws

    def fights(self, path):
        ((c0, a), (c1, b)), draws = self.layers(path)
        slot = np.zeros(len(draws) + 2, np.float32); fine = np.zeros(len(draws) + 2, np.float32)  # each draw's slice; how much of it one over a distance is
        for i, d in enumerate(draws):
            if d[0] == 'draw' and d[5] == 2: slot[i + 1] = d[7][6]; fine[i + 1] = d[7][10]
        both = (a[..., 0] > 0) & (b[..., 0] > 0) & (np.abs(slot[a[..., 0].astype(int)] - slot[b[..., 0].astype(int)]) < 1e-6)
        gap = np.abs(1 / np.maximum(1, b[..., 2]) - 1 / np.maximum(1, a[..., 2])) * fine[a[..., 0].astype(int)] * 0.94 / FULL * 2 ** 24; off = np.abs(np.clip(c0[..., :3], 0, 1) - np.clip(c1[..., :3], 0, 1)).max(2) * 255
        return both & (gap < STEPS) & (off > APART), a, b, c0, (a[..., 0] > 0).sum()

if __name__ == '__main__':
    from PIL import Image
    find = Finder(); rows = []; pics = os.environ.get('ZFPIC')
    for p in sys.argv[2:]:
        bad, a, b, c0, body = find.fights(p); name = os.path.basename(p)[:-4]
        pair = {}
        for q in zip(a[bad][:, 0].astype(int), a[bad][:, 3].astype(int), b[bad][:, 0].astype(int), b[bad][:, 3].astype(int)):
            k = tuple(sorted((q[:2], q[2:]))); pair[k] = pair.get(k, 0) + 1
        most = ' '.join('%d.%d/%d.%d:%d' % (*k[0], *k[1], n) for k, n in sorted(pair.items(), key=lambda e: -e[1])[:5])
        rows.append((int(bad.sum()), int(body), name, most))
        if pics:
            im = (np.clip(c0[..., :3], 0, 1) * 255).astype(np.uint8).copy(); im[bad] = (255, 0, 255); Image.fromarray(im[120:600, 340:940]).save(os.path.join(pics, name + '.png'))
    rows.sort(reverse=True)
    with open(sys.argv[1], 'w') as f:
        for r in rows: f.write('%d\t%d\t%s\t%s\n' % r)
