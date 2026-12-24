// Draws the 3D desk ShotDesk.cs wrote down (<name>.desk.json) into a PNG: the game's own shaders (Assets/Resources/Shaders/Desk*.shader)
// turned from HLSL into WebGL's language (glslangValidator, spirv-cross) and run in Chromium, so a mistake in them shows here. Unity's own
// two (Unlit, Standard) are stood in for simply: no shadows.   node desk3d.js <name> <out.png> [width]
const fs = require('fs'), path = require('path'), { execFileSync } = require('child_process');
const { chromium } = require('playwright');
const [name, out, width] = [process.argv[2], process.argv[3], +(process.argv[4] || 1920)];
const root = path.join(__dirname, '../..'), tmp = fs.mkdtempSync(path.join(require('os').tmpdir(), 'desk'));

const SHIM = `
#define UNITY_COLORSPACE_GAMMA
#define sampler2D Texture2D
#define tex2D(t, at) t.Sample(_smp, at)
SamplerState _smp;
float4 _o0, _o1, _o2, _o3, _v0, _v1, _v2, _v3;
float4 UnityObjectToClipPos(float4 p) { p.w = 1.0; float4 w = float4(dot(_o0, p), dot(_o1, p), dot(_o2, p), 1.0); return float4(dot(_v0, w), dot(_v1, w), dot(_v2, w), dot(_v3, w)); }
float3 GammaToLinearSpace(float3 c) { return pow(c, 2.2); }
`;

function convert(file) {
  const src = fs.readFileSync(path.join(root, 'Assets/Resources', file + '.shader'), 'utf8');
  const code = /CGPROGRAM([\s\S]*?)ENDCG/.exec(src)[1].replace('#include "UnityCG.cginc"', SHIM);
  const r = { blend: /Blend One One\b/.test(src) ? [1, 1, 0] : null };
  for (const [stage, kind] of [['vertex', 'vert'], ['fragment', 'frag']]) {
    const entry = new RegExp('#pragma ' + stage + ' (\\w+)').exec(code)[1], base = path.join(tmp, path.basename(file) + '.' + kind);
    fs.writeFileSync(base + '.hlsl', code.replace(/#pragma \w+ \w+/g, ''));
    try { execFileSync('glslangValidator', ['-D', '-V', '-S', kind, '-e', entry, '--auto-map-bindings', '--auto-map-locations', '-o', base + '.spv', base + '.hlsl'], { stdio: 'pipe' }); }
    catch (e) { console.error(file + ' ' + stage + ':\n' + e.stdout); process.exit(1); }
    r[kind] = execFileSync('spirv-cross', [base + '.spv', '--version', '300', '--es', '--combined-samplers-inherit-bindings']).toString()
      .replace(kind === 'vert' ? /\b_entryPointOutput_(\w+)/g : /\bi_(\w+)/g, 'pass_$1');  // (what the vertices hand on: one name on both sides)
  }
  return r;
}

(async () => {
  const scene = JSON.parse(fs.readFileSync(name + '.desk.json'));
  const shaders = {};
  for (const s of new Set(scene.draws.map(d => d.shader))) if (s.startsWith('Shaders/')) shaders[s] = convert(s);
  const bin = fs.readFileSync(name + '.desk.bin').toString('base64');
  const rts = {};
  scene.textures.forEach(t => { if ('rt' in t) rts[t.rt] = fs.readFileSync(name + '.rt' + t.rt + '.png').toString('base64'); });
  const browser = await chromium.launch();
  const page = await browser.newPage({ viewport: { width, height: Math.round(width * 9 / 16) } });
  const errors = [];
  page.on('console', m => errors.push(m.text())); page.on('pageerror', e => errors.push(String(e)));
  await page.setContent('<style>body{margin:0;background:#000}canvas{display:block}</style><canvas></canvas>');
  await page.evaluate(async ({ scene, shaders, bin, rts, width }) => {
    const raw = Uint8Array.from(atob(bin), c => c.charCodeAt(0)), F = ([at, n]) => new Float32Array(raw.buffer.slice(at, at + n * 4));
    const c = document.querySelector('canvas'); c.width = width; c.height = Math.round(width * 9 / 16);
    const gl = c.getContext('webgl2', { antialias: true, alpha: false, preserveDrawingBuffer: true });
    const aniso = gl.getExtension('EXT_texture_filter_anisotropic');
    const make = (vs, fs) => {
      const p = gl.createProgram();
      for (const [k, s] of [[gl.VERTEX_SHADER, vs], [gl.FRAGMENT_SHADER, fs]]) { const o = gl.createShader(k); gl.shaderSource(o, s); gl.compileShader(o); if (!gl.getShaderParameter(o, gl.COMPILE_STATUS)) throw gl.getShaderInfoLog(o) + s; gl.attachShader(p, o); }
      gl.linkProgram(p); if (!gl.getProgramParameter(p, gl.LINK_STATUS)) throw gl.getProgramInfoLog(p); return p;
    };
    // Unity's own two, simply
    const VS = `#version 300 es
      in vec3 at; in vec2 uv; uniform mat4 M, VP; out vec3 w; out vec2 t; void main() { vec4 p = M * vec4(at, 1.); w = p.xyz; t = uv; gl_Position = VP * p; }`;
    const plain = {
      'Unlit/Texture': make(VS, `#version 300 es
        precision highp float; in vec3 w; in vec2 t; uniform sampler2D map; uniform vec4 st; out vec4 o; void main() { o = vec4(texture(map, t * st.xy + st.zw).rgb, 1.); }`),
      'Standard': make(VS, `#version 300 es
        precision highp float; in vec3 w; in vec2 t; uniform sampler2D map, glowMap; uniform vec4 color, glow, st; uniform vec3 eye, ambient; uniform float gloss, metal; uniform int n; uniform vec4 L[96]; out vec4 o;
        void main() {
          vec3 N = normalize(cross(dFdx(w), dFdy(w))), V = normalize(eye - w); if (dot(N, V) < 0.) N = -N;
          vec3 base = color.rgb * texture(map, t * st.xy + st.zw).rgb, c = base * ambient;
          for (int i = 0; i < n; i++) {
            vec4 a = L[i * 3], d = L[i * 3 + 1], k = L[i * 3 + 2]; vec3 l = a.w == 1. ? -d.xyz : a.xyz - w; float r = length(l), f = 1.; l /= r;
            if (a.w != 1.) { f = max(0., 1. - r / d.w); f *= f; if (a.w == 0.) f *= smoothstep(k.w, mix(k.w, 1., .3), dot(-l, d.xyz)); }
            float s = pow(max(dot(N, normalize(l + V)), 0.), 2. + 120. * gloss * gloss) * gloss * .5;
            c += k.rgb * f * max(dot(N, l), 0.) * (base * (1. - .7 * metal) + s * mix(vec3(.2), base * 3., metal));
          }
          o = vec4(c + glow.rgb * texture(glowMap, t * st.xy + st.zw).rgb, 1.);
        }`),
    };
    const own = {}; for (const k in shaders) own[k] = make(shaders[k].vert, shaders[k].frag);
    const load = async (t, i) => {
      const g = gl.createTexture(); let src;
      if ('rt' in t || t.file) {
        const b = t.file ? raw.slice(t.file[0], t.file[0] + t.file[1]) : Uint8Array.from(atob(rts[t.rt]), c => c.charCodeAt(0));
        src = await createImageBitmap(new Blob([b]), { imageOrientation: 'flipY', premultiplyAlpha: 'none', colorSpaceConversion: 'none' });
      }
      gl.bindTexture(gl.TEXTURE_2D, g);
      if (src) gl.texImage2D(gl.TEXTURE_2D, 0, gl.RGBA, gl.RGBA, gl.UNSIGNED_BYTE, src);
      else gl.texImage2D(gl.TEXTURE_2D, 0, gl.RGBA, t.raw[1], t.raw[2], 0, gl.RGBA, gl.UNSIGNED_BYTE, raw.subarray(t.raw[0], t.raw[0] + t.raw[1] * t.raw[2] * 4));
      gl.generateMipmap(gl.TEXTURE_2D);
      gl.texParameteri(gl.TEXTURE_2D, gl.TEXTURE_MIN_FILTER, gl.LINEAR_MIPMAP_LINEAR);
      if (aniso) gl.texParameterf(gl.TEXTURE_2D, aniso.TEXTURE_MAX_ANISOTROPY_EXT, 4);
      for (const w of [gl.TEXTURE_WRAP_S, gl.TEXTURE_WRAP_T]) gl.texParameteri(gl.TEXTURE_2D, w, t.repeat ? gl.REPEAT : gl.CLAMP_TO_EDGE);
      return g;
    };
    const maps = []; for (let i = 0; i < scene.textures.length; i++) maps.push(await load(scene.textures[i], i));
    const white = gl.createTexture(); gl.bindTexture(gl.TEXTURE_2D, white); gl.texImage2D(gl.TEXTURE_2D, 0, gl.RGBA, 1, 1, 0, gl.RGBA, gl.UNSIGNED_BYTE, new Uint8Array([255, 255, 255, 255])); gl.generateMipmap(gl.TEXTURE_2D);
    // the camera (left-handed: z ahead)
    const k = scene.cam, dot = (a, b) => a[0] * b[0] + a[1] * b[1] + a[2] * b[2], tv = Math.tan(k.fov[0] * Math.PI / 360), n = k.near[0], f = k.far[0];
    const row = (a, s) => [a[0] * s, a[1] * s, a[2] * s, -dot(a, k.at) * s];
    const z = row(k.z, 1), A = (f + n) / (f - n), B = -2 * f * n / (f - n);
    const VP = [row(k.x, c.height / c.width / tv), row(k.y, 1 / tv), [z[0] * A, z[1] * A, z[2] * A, z[3] * A + B], z];
    const cols = [0, 1, 2, 3].flatMap(i => VP.map(r => r[i]));
    gl.viewport(0, 0, c.width, c.height); gl.clearColor(...k.clear, 1); gl.clear(gl.COLOR_BUFFER_BIT | gl.DEPTH_BUFFER_BIT); gl.enable(gl.DEPTH_TEST); gl.depthFunc(gl.LEQUAL);
    const draws = scene.draws.map((d, i) => ({ ...d, i, q: d.queue >= 0 ? d.queue : d.shader.endsWith('Lights') ? 3000 : 2000 })).sort((a, b) => a.q - b.q || a.i - b.i);
    const blends = { 0: gl.ZERO, 1: gl.ONE, 3: gl.SRC_COLOR, 10: gl.ONE_MINUS_SRC_ALPHA };
    for (const d of draws) {
      const p = own[d.shader] || plain[d.shader] || plain.Standard, u = s => gl.getUniformLocation(p, s);
      gl.useProgram(p); gl.bindVertexArray(gl.createVertexArray());
      const attr = {}; for (let i = 0; i < gl.getProgramParameter(p, gl.ACTIVE_ATTRIBUTES); i++) { const a = gl.getActiveAttrib(p, i).name; attr[a.replace(/^.*[._]/, '')] = gl.getAttribLocation(p, a); }
      const names = { at: [d.pos, 3], uv: [d.uv, 2], off: [d.uv, 2], bar: [d.uv2, 2], beat: [d.uv3, 2], color: [d.colors, 4] };
      for (const a in attr) { const [q, size] = names[a] || []; if (!q || attr[a] < 0) continue; gl.bindBuffer(gl.ARRAY_BUFFER, gl.createBuffer()); gl.bufferData(gl.ARRAY_BUFFER, F(q), gl.STATIC_DRAW); gl.enableVertexAttribArray(attr[a]); gl.vertexAttribPointer(attr[a], size, gl.FLOAT, false, 0, 0); }
      gl.bindBuffer(gl.ELEMENT_ARRAY_BUFFER, gl.createBuffer()); gl.bufferData(gl.ELEMENT_ARRAY_BUFFER, Uint32Array.from(F(d.tris)), gl.STATIC_DRAW);
      let unit = 0; const bind = (loc, t) => { gl.activeTexture(gl.TEXTURE0 + unit); gl.bindTexture(gl.TEXTURE_2D, t); gl.uniform1i(loc, unit++); };
      let blend = shaders[d.shader] && shaders[d.shader].blend;
      if (own[d.shader]) {
        if (d.props._Src) blend = [d.props._Src[0], d.props._Dst[0], d.props._Write[0]];
        const vals = { ...scene.globals, ...d.props }; [0, 1, 2, 3].forEach(i => { vals['_o' + i] = [d.m[i], d.m[4 + i], d.m[8 + i], d.m[12 + i]]; vals['_v' + i] = VP[i]; });
        for (let b = 0; b < gl.getProgramParameter(p, gl.ACTIVE_UNIFORM_BLOCKS); b++) {
          const data = new Float32Array(gl.getActiveUniformBlockParameter(p, b, gl.UNIFORM_BLOCK_DATA_SIZE) / 4), idx = [...gl.getActiveUniformBlockParameter(p, b, gl.UNIFORM_BLOCK_ACTIVE_UNIFORM_INDICES)];
          const offs = gl.getActiveUniforms(p, idx, gl.UNIFORM_OFFSET);
          idx.forEach((q, j) => { const nm = gl.getActiveUniform(p, q).name.replace(/^.*\./, ''); if (!vals[nm]) throw d.name + ': nothing sets ' + nm; data.set(vals[nm], offs[j] / 4); });
          const buf = gl.createBuffer(); gl.bindBufferBase(gl.UNIFORM_BUFFER, b, buf); gl.bufferData(gl.UNIFORM_BUFFER, data, gl.STATIC_DRAW); gl.uniformBlockBinding(p, b, b);
        }
        for (let i = 0; i < gl.getProgramParameter(p, gl.ACTIVE_UNIFORMS); i++) { const a = gl.getActiveUniform(p, i); if (a.type === gl.SAMPLER_2D) { const t = Object.keys(d.tex).find(t => a.name.includes(t)); if (!t) throw d.name + ': no texture for ' + a.name; bind(u(a.name), maps[d.tex[t]]); } }
      } else {
        gl.uniformMatrix4fv(u('M'), false, d.m); gl.uniformMatrix4fv(u('VP'), false, cols); gl.uniform4fv(u('st'), d.st);
        bind(u('map'), d.main >= 0 ? maps[d.main] : white);
        if (p === plain.Standard) {
          bind(u('glowMap'), '_EmissionMap' in d.tex ? maps[d.tex._EmissionMap] : white);
          gl.uniform4fv(u('color'), d.color); gl.uniform4fv(u('glow'), d.props._EmissionColor || [0, 0, 0, 0]); gl.uniform3fv(u('eye'), k.at); gl.uniform3fv(u('ambient'), scene.ambient);
          gl.uniform1f(u('gloss'), (d.props._Glossiness || [0])[0]); gl.uniform1f(u('metal'), (d.props._Metallic || [0])[0]);
          gl.uniform1i(u('n'), Math.min(32, scene.lights.length));
          gl.uniform4fv(u('L'), scene.lights.slice(0, 32).flatMap(l => [...l.at, l.type, ...l.dir, l.range[0], ...l.color, Math.cos(l.angle[0] * Math.PI / 360)]));
        }
      }
      if (blend) { gl.enable(gl.BLEND); gl.blendFunc(blends[blend[0]], blends[blend[1]]); gl.depthMask(!!blend[2]); if (blend[0] === 1 && blend[1] === 0) gl.disable(gl.BLEND); } else { gl.disable(gl.BLEND); gl.depthMask(true); }
      gl.drawElements(gl.TRIANGLES, d.tris[1], gl.UNSIGNED_INT, 0);
    }
    const e = gl.getError(); if (e) throw 'gl ' + e;
  }, { scene, shaders, bin, rts, width }).catch(e => errors.push(String(e)));
  const real = errors.filter(e => !/GPU stall|GL Driver/.test(e));
  if (real.length) { console.error(real.join('\n').slice(0, 3000)); process.exit(1); }
  fs.writeFileSync(out, Buffer.from((await page.evaluate(() => document.querySelector('canvas').toDataURL('image/png'))).split(',')[1], 'base64'));
  await browser.close();
  fs.rmSync(tmp, { recursive: true });
})();
