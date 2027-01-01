// The physics of the "Heart Flail real physics" mockup, kept as the reference for Docs/HeartFlail.md. The owner's picks: feel = 'brutal', on.momentum = false,
// the rest on. Not in it: Rupture (Alt again), bosses and Heavies glancing.
// The Heart Flail as a real flail: a heavy heart on a chain of light links, pulled by the hand. No drawing in here.
// Units are the game's: arena px and seconds; x right, y down the screen, z up. Angles turn from +x toward +y.
export const G = 900, HEART_R = 12.5, HEART_K = 1.364, HERO_U = 0.809;
const RING = 9.4 * 0.93, SHACKLE = 14 * HEART_K, N = 14, TAU = Math.PI * 2;
export const REST_L = 40, FULL_L = 84, THROW_R = 360;
// mass: against a Grunt's 1. push: how hard the arm drives it, px/s2. Speeds in px/s.
export const FEEL = {
  light:  { mass: 1.0, push: 26000, swing: 1050, smash: 1350, spin: 1200, spinUp: 0.5, wind: 0.10 },
  heavy:  { mass: 1.7, push: 15500, swing: 1150, smash: 1550, spin: 1320, spinUp: 0.9, wind: 0.17 },
  brutal: { mass: 3.2, push: 9500,  swing: 1200, smash: 1750, spin: 1450, spinUp: 1.5, wind: 0.26 },
};
const clamp = (x, a, b) => x < a ? a : x > b ? b : x, wrapPi = a => { a = (a + Math.PI) % TAU; return a < 0 ? a + Math.PI : a - Math.PI; };
const ease3 = x => 1 - (1 - clamp(x, 0, 1)) ** 3, mix = (a, b, k) => a + (b - a) * k;
const smooth = (x, a, b) => { x = clamp((x - a) / (b - a), 0, 1); return x * x * (3 - 2 * x); };

export function grunt(x, y) { return foe('Grunt', x, y, 10, 32, 1); }
export function riot(x, y) { return foe('RiotShield', x, y, 10, 34, 2.6); }
function foe(kind, x, y, r, h, mass) {
  return { kind, x, y, vx: 0, vy: 0, hx: x, hy: y, r, h, mass, face: Math.PI, tx: 0, ty: 0, tvx: 0, tvy: 0, cool: 0, clang: 0, stun: 0, bound: 0, free: 0, flash: 0, touch: 0, walk: 0 };
}

export class Flail {
  constructor() {
    this.on = { momentum: true, bounce: true, wrap: true, smash: true, sling: true };
    this.feel = 'heavy'; this.today = false; this.walkers = false;
    this.pillars = []; this.foes = []; this.events = [];
    this.reset();
  }
  get F() { return FEEL[this.feel]; }

  reset(x = 0, y = 0, aim = 0) {
    this.x = x; this.y = y; this.vx = this.vy = 0; this.aim = aim; this.t = 0; this.jar = -9;
    this.p = new Float64Array((N + 1) * 3); this.q = new Float64Array((N + 1) * 3);
    this.L = REST_L; this.mode = 'rest'; this.mt = 0; this.phase = ''; this.side = 1; this.combo = 0; this.idle = 9; this.queued = 0;
    this.hold = 0; this.was = false; this.spinDir = 1; this.power = 0; this.stuck = 0; this.latched = null; this.unlatch = 0;
    this.hand = { x: 0, y: 0, z: 15 }; this.rod = { x: 0.6, y: 0.3, z: -0.7 }; this.anchor = { x: 0, y: 0, z: 0 }; this.load = 0;
    this.bpm = 60; this.beat = 0; this.beatAge = 9; this.primed = false; this.speed = 0; this.dir = 0; this.ax = { x: 1, y: 0, z: 0 };
    const H = this.handGoal(); Object.assign(this.hand, H); this.setAnchor();
    const a = aim + 2.05, c = [x + Math.cos(a) * 27, y + Math.sin(a) * 27, HEART_R];
    for (let i = 0; i <= N; i++) for (let k = 0; k < 3; k++) {
      const s = [this.anchor.x, this.anchor.y, this.anchor.z][k]; this.p[i * 3 + k] = this.q[i * 3 + k] = s + (c[k] - s) * i / N;
    }
    this.vh = [0, 0, 0]; this.throwCd = 0;
  }
  heart() { const i = N * 3; return { x: this.p[i], y: this.p[i + 1], z: this.p[i + 2] }; }
  say(type, o = {}) { this.events.push(Object.assign({ type }, o)); }

  // ---- the player's hand: where the arm wants it, from where the heart is (it always leads the heart round)
  handGoal() {
    const l = (f, r, z) => { const c = Math.cos(this.aim), s = Math.sin(this.aim); return { x: this.x + c * f - s * r, y: this.y + s * f + c * r, z }; };
    if (!this.p) return l(7, 9, 15);
    const h = this.heart(), rel = wrapPi(Math.atan2(h.y - this.y, h.x - this.x) - this.aim), F = this.F;
    const round = (a, rad, z) => l(Math.cos(a) * rad, Math.sin(a) * rad + 2.5, z);
    switch (this.mode) {
      case 'swing': {
        const d = this.side, a = clamp(rel + d * (this.phase === 'wind' ? -0.35 : 0.65), -1.45, 2.1), up = smooth(Math.abs(rel), 1.0, 1.9);
        return round(a, 18, mix(21, 32, up));
      }
      case 'smash': {
        if (this.phase === 'wind') return l(-4, 9, 37);
        if (this.phase === 'stuck') return l(16, 5, 19);
        const u = (h.x - this.x) * Math.cos(this.aim) + (h.y - this.y) * Math.sin(this.aim), e = Math.atan2(h.z - 40, u) - 0.5;
        return l(clamp(Math.cos(e) * 15, -6, 18), 6, clamp(36 + Math.sin(e) * 9, 24, 45));
      }
      case 'spin': case 'aimthrow': { const a = Math.atan2(h.y - this.y, h.x - this.x) - this.aim + this.spinDir * 0.8; return l(3 + Math.cos(a) * 10, 4 + Math.sin(a) * 10, 34); }
      case 'fly': return l(19, 4, 25);
      case 'root': return l(13, 5, 21);
      case 'reel': { const k = 0.5 + 0.5 * Math.sin(this.mt * 22); return l(8 + 9 * k, 7, 21); }
      case 'bound': return this.phase === 'yank' ? l(-3, 11, 22) : l(15, 7, 22);
      default: return l(7, 9.5, 15 + 0.5 * Math.sin(this.t * 2.2));
    }
  }
  moveHand(h) {
    const g = this.handGoal(), quick = this.mode === 'rest' ? 12 : 34, k = 1 - Math.exp(-quick * h);
    this.hand.x += (g.x - this.hand.x) * k + this.vx * h * (1 - k); this.hand.y += (g.y - this.hand.y) * k + this.vy * h * (1 - k); this.hand.z += (g.z - this.hand.z) * k;
    // the haft turns after the chain that pulls it, held a little up
    let dx = this.p[6] - this.hand.x, dy = this.p[7] - this.hand.y, dz = this.p[8] - this.hand.z; const d = Math.hypot(dx, dy, dz) || 1;
    dx /= d; dy /= d; dz = dz / d + (this.mode === 'rest' ? 0.1 : 0.45); const e = Math.hypot(dx, dy, dz) || 1, j = 1 - Math.exp(-22 * h), r = this.rod;
    r.x += (dx / e - r.x) * j; r.y += (dy / e - r.y) * j; r.z += (dz / e - r.z) * j; const m = Math.hypot(r.x, r.y, r.z) || 1; r.x /= m; r.y /= m; r.z /= m;
    this.setAnchor();
  }
  setAnchor() { const a = this.anchor, h = this.hand, r = this.rod; a.x = h.x + r.x * RING; a.y = h.y + r.y * RING; a.z = h.z + r.z * RING; }

  // ---- the trigger, once a frame: a click swings, holding spins, Alt throws
  input(dt, fire, alt) {
    this.idle += dt; this.throwCd = Math.max(0, this.throwCd - dt);
    if (this.today) return this.todayInput(dt, fire, alt);
    const free = this.mode === 'rest' || this.mode === 'swing' || this.mode === 'smash' || this.mode === 'spin';
    if (this.mode === 'bound' && (alt || (fire && this.hold > 0.2 && this.mt > 0.3))) this.yank();  // (still holding: rip them loose and spin on)
    if (alt && free && this.throwCd <= 0) { this.startThrow(); this.hold = 0; this.was = fire; return; }
    if (fire) {
      this.hold += dt;
      if (this.hold > 0.2 && (this.mode === 'rest' || (this.mode === 'swing' && this.phase === 'follow'))) this.startSpin();
    } else {
      if (this.was && this.hold <= 0.2) { if (this.mode === 'bound') this.yank(); else this.queued = 0.4; }
      if (this.mode === 'spin') this.go('rest', 'coast');
      this.hold = 0;
    }
    this.was = fire; this.queued = Math.max(0, this.queued - dt);
    if (this.queued > 0 && (this.mode === 'rest' || this.phase === 'follow' || (this.phase === 'stuck' && this.mt > 0.16))) { this.queued = 0; this.startSwing(); }
  }
  go(mode, phase = '') { this.mode = mode; this.phase = phase; this.mt = 0; }
  startSwing() {
    if (this.idle > 0.9) this.combo = 0;
    const h = this.heart(), rel = wrapPi(Math.atan2(h.y - this.y, h.x - this.x) - this.aim);
    if (this.on.smash && this.combo === 2) { this.combo = 0; this.go('smash', 'wind'); this.say('whoosh', { big: 1 }); }
    else { this.side = Math.abs(rel) < 0.45 ? -this.side : rel > 0 ? -1 : 1; this.combo++; this.go('swing', 'wind'); }
    this.idle = 0; this.hits = 0;
  }
  startSpin() { this.go('spin'); const h = this.heart(), v = this.vh, c = (h.x - this.x) * v[1] - (h.y - this.y) * v[0]; this.spinDir = Math.abs(c) > 4000 ? Math.sign(c) : -this.side || 1; this.combo = 0; }
  startThrow() {
    const c = (this.heart().x - this.x) * this.vh[1] - (this.heart().y - this.y) * this.vh[0];
    this.fromSpin = this.mode === 'spin' && this.speed > 600; if (this.mode !== 'spin') this.spinDir = Math.abs(c) > 6000 ? Math.sign(c) : 1;
    this.go('aimthrow'); this.throwCd = 1;
  }
  yank() { if (this.phase === 'yank' || !this.latched) return; this.phase = 'yank'; this.mt = 0; this.say('yank', { x: this.latched.x, y: this.latched.y }); }

  arm() { return this.on.bounce && this.t - this.jar < 0.14 ? 0.3 : 1; }  // (a hit jars the arm: for a moment it can't push the heart back up to speed)

  // ---- what the arm puts into the heart, as an acceleration
  drive(h) {
    const F = this.F, i = N * 3, p = this.p, v = this.vh, a = [0, 0, 0], X = p[i] - this.x, Y = p[i + 1] - this.y, r = Math.hypot(X, Y) || 1, ang = Math.atan2(Y, X), rel = wrapPi(ang - this.aim);
    const tx = -Y / r, ty = X / r, nx = X / r, ny = Y / r, vt = v[0] * tx + v[1] * ty, vr = v[0] * nx + v[1] * ny, z = p[i + 2];
    const add = (at, ar, az) => { a[0] += tx * at + nx * ar; a[1] += ty * at + ny * ar; a[2] += az; }, lim = (x, m) => clamp(x, -m, m);
    const hold = (zt, m) => lim((zt - z) * 420 - v[2] * 34, m) + G;
    if (this.mode === 'swing') {
      const d = this.side, on = d * rel;  // on: how far through, 0 straight ahead
      if (this.phase === 'wind') {
        const back = on < -1.25 && this.mt > F.wind * 0.6;
        if (back || this.mt > F.wind * 2.2) { this.phase = 'strike'; this.mt = 0; this.say('whoosh', {}); }
        else { let to = -1.75 - on; if (to > Math.PI) to -= TAU; add(lim(d * to * r * 150 - vt * 16, F.push), lim((62 - r) * 160 - vr * 18, F.push * 0.6), hold(30, F.push * 0.6)); }
      }
      if (this.phase === 'strike') {
        if (on > 0.95 && on < 2.6) { this.phase = 'follow'; this.mt = 0; }
        else if (this.grip >= 2) this.phase = this.mt > 0.75 ? 'follow' : 'strike';  // (the chain has caught on something: the whip does the rest)
        else {
          add(lim((d * F.swing - vt) * 45, F.push * this.arm()), lim((104 - r) * 60 - vr * 6, F.push * 0.3), hold(mix(17, 30, smooth(Math.abs(rel), 0.5, 1.7)), F.push * 0.5));
          if (this.mt > 0.8) { this.phase = 'follow'; this.mt = 0; }
        }
      } else if (this.phase === 'follow') {
        if (this.grip < 2) add(-vt * 2.2, 0, hold(26, 9000) * (1 - smooth(this.mt, 0.12, 0.3)));
        if (this.mt > 0.3) this.go('rest', 'coast');
      }
    } else if (this.mode === 'smash') {
      const c = Math.cos(this.aim), s = Math.sin(this.aim), u = X * c + Y * s, w = -X * s + Y * c, vu = v[0] * c + v[1] * s, vw = -v[0] * s + v[1] * c;
      const cart = (au, aw, az) => { a[0] += au * c - aw * s; a[1] += au * s + aw * c; a[2] += az; };
      if (this.phase === 'wind') {
        const to = Math.PI - Math.abs(rel), sg = rel >= 0 ? 1 : -1;
        if ((to < 0.5 && this.mt > F.wind * 0.8) || this.mt > F.wind * 2.6) { this.phase = 'strike'; this.mt = 0; }
        else add(lim(sg * to * r * 150 - vt * 15, F.push * 1.2), lim((58 - r) * 160 - vr * 18, F.push * 0.6), hold(20, F.push * 0.6));
      }
      if (this.phase === 'strike') {
        const e = Math.atan2(z - 42, u), tu = Math.sin(e), tz = -Math.cos(e), vv = vu * tu + v[2] * tz, k = lim((F.smash - vv) * 45, F.push * 1.35);
        cart(tu * k, lim(-w * 260 - vw * 26, F.push), tz * k);
        if (this.mt > 1) this.go('rest', 'coast');
      } else if (this.phase === 'stuck') { cart(-vu * 30, -vw * 30, 0); if (this.mt > 0.3) this.go('rest', 'coast'); }
    } else if (this.mode === 'spin' || this.mode === 'aimthrow') {
      const quick = this.mode === 'aimthrow' && !this.fromSpin, up = quick ? 0.2 : F.spinUp, top = quick ? 820 : F.spin, d = this.spinDir;
      if (this.grip < 2) add(lim((d * top - vt) * 30, top / up * this.arm()), 0, quick ? hold(32, 9000) : -v[2] * 7);
      this.power = clamp(Math.abs(vt) / F.spin, 0, 1);
    } else if (this.mode === 'rest') {
      const k = this.phase === 'coast' ? 3.2 : 1.2; a[0] -= v[0] * k; a[1] -= v[1] * k;
      if (this.phase !== 'coast') {  // (drawn in beside and behind you, slowly: its weight still drags)
        const sx = this.x + Math.cos(this.aim + 2.05) * 27 - p[i], sy = this.y + Math.sin(this.aim + 2.05) * 27 - p[i + 1], l = Math.hypot(sx, sy) || 1, m = Math.min(l * 160, 2600);
        a[0] += sx / l * m - v[0] * 9; a[1] += sy / l * m - v[1] * 9;
      }
      if (this.phase === 'coast' && (this.mt > 0.7 || this.speed < 120)) this.phase = '';
    }
    return a;
  }

  // ---- the chain: every link's length solved at once, so a heavy heart can't stretch it
  solveRope(w) {
    const p = this.p, s = this.seg, last = SHACKLE, A = this._A ||= new Float64Array(N), B = this._B ||= new Float64Array(N), C = this._C ||= new Float64Array(N), D = this._D ||= new Float64Array(N * 3), lam = this._l ||= new Float64Array(N);
    for (let j = 0; j < N; j++) {
      const a = j * 3, b = a + 3, x = p[b] - p[a], y = p[b + 1] - p[a + 1], z = p[b + 2] - p[a + 2], l = Math.hypot(x, y, z) || 1e-6;
      D[a] = x / l; D[a + 1] = y / l; D[a + 2] = z / l; C[j] = l - (j === N - 1 ? last : s);
    }
    for (let j = 0; j < N; j++) {
      if (C[j] <= 0) { A[j] = 1; B[j] = 0; lam[j] = 0; continue; }  // (slack: only a taut link pulls)
      let d = w[j] + w[j + 1] + 1e-7, r = C[j];
      if (j > 0 && C[j - 1] > 0) { const dot = D[j * 3] * D[j * 3 - 3] + D[j * 3 + 1] * D[j * 3 - 2] + D[j * 3 + 2] * D[j * 3 - 1], off = -w[j] * dot; d -= off * B[j - 1]; r -= off * lam[j - 1]; }
      const next = j < N - 1 && C[j + 1] > 0 ? -w[j + 1] * (D[j * 3] * D[j * 3 + 3] + D[j * 3 + 1] * D[j * 3 + 4] + D[j * 3 + 2] * D[j * 3 + 5]) : 0;
      A[j] = d; B[j] = next / d; lam[j] = r / d;
    }
    for (let j = N - 2; j >= 0; j--) if (C[j] > 0) lam[j] -= B[j] * lam[j + 1];
    for (let j = 0; j < N; j++) {
      const l = Math.max(0, lam[j]); if (!l) continue; const a = j * 3, b = a + 3;
      for (let k = 0; k < 3; k++) { p[a + k] += D[a + k] * l * w[j]; p[b + k] -= D[a + k] * l * w[j + 1]; }
    }
    return lam[0];
  }

  /// Push a link out of a foe, a shield or the pillar; what it leans on
  linkHits(i, h) {
    const p = this.p, q = this.q, a = i * 3, R = 1.6; let on = 0;
    if (p[a + 2] < R) { p[a + 2] = R; const m = 0.12; q[a] += (p[a] - q[a]) * m; q[a + 1] += (p[a + 1] - q[a + 1]) * m; }
    if (this.unlatch > 0) return 0;
    for (const b of this.pillars) {
      const x = p[a] - b.x, y = p[a + 1] - b.y, e = b.s + R; if (Math.abs(x) >= e || Math.abs(y) >= e || p[a + 2] > b.h) continue;
      if (e - Math.abs(x) < e - Math.abs(y)) p[a] = b.x + Math.sign(x) * e; else p[a + 1] = b.y + Math.sign(y) * e;
      this.drag(a, 0.35); on = 1;
    }
    if (!this.on.wrap || this.mode === 'fly' || this.mode === 'reel' || this.mode === 'root') return on;
    for (const f of this.foes) {
      if (f.free > 0) continue;
      const x = p[a] - f.x, y = p[a + 1] - f.y, d = Math.hypot(x, y), r = f.r + R;
      if (d < r && p[a + 2] < f.h) {
        const k = (r - d) / (d || 1); p[a] += x * k; p[a + 1] += y * k; this.drag(a, 0.55); on = 1; f.touch++;
        const s = 5 * h * (this.speed / 1000); f.vx -= x / (d || 1) * s * 60; f.vy -= y / (d || 1) * s * 60;
      }
      if (f.kind === 'RiotShield' && this.shieldPush(f, a, R)) { this.drag(a, 0.3); on = 1; f.touch++; }
    }
    return on;
  }
  drag(a, m) { const p = this.p, q = this.q; for (let k = 0; k < 3; k++) q[a + k] += (p[a + k] - q[a + k]) * m; }
  shieldPush(f, a, R) {
    const p = this.p, c = Math.cos(f.face), s = Math.sin(f.face), x = p[a] - f.x, y = p[a + 1] - f.y; let u = x * c + y * s - 17, w = -x * s + y * c;
    const eu = 4 + R, ew = 25 + R; if (Math.abs(u) >= eu || Math.abs(w) >= ew || p[a + 2] > 31) return false;
    if (eu - Math.abs(u) < ew - Math.abs(w)) u = Math.sign(u) * eu; else w = Math.sign(w) * ew;
    u += 17; p[a] = f.x + u * c - w * s; p[a + 1] = f.y + u * s + w * c; return true;
  }

  // ---- the heart against bodies, the shield, the pillar and the floor: real knocks between two weights
  heartHits(h) {
    const p = this.p, q = this.q, i = N * 3, v = this.vh, F = this.F, wh = 1 / F.mass, solid = this.on.bounce;
    const shift = (n, d) => { for (let k = 0; k < 3; k++) { p[i + k] += n[k] * d; q[i + k] += n[k] * d; } };
    const speed = Math.hypot(v[0], v[1], v[2]);
    if (p[i + 2] < HEART_R) {
      const vz = v[2]; shift([0, 0, 1], HEART_R - p[i + 2]);
      if (vz < -260 && this.mode === 'smash' && this.phase === 'strike') { this.land(speed); return; }
      if (this.mode === 'fly' && this.mt > 0.05) { this.rootNow(speed); return; }
      if (vz < 0) v[2] = vz < -200 ? -vz * 0.22 : 0;
      const vh = Math.hypot(v[0], v[1]), g = 1 - Math.min(1, (this.mode === 'reel' ? 0.5 : 1.0) * G * h / (vh || 1) * (this.mode === 'spin' ? 0.35 : 1)); v[0] *= g; v[1] *= g;
      if (vh > 60) this.say('smear', { x: p[i], y: p[i + 1], v: vh });
    }
    for (const b of this.pillars) {
      if (this.unlatch > 0) break;
      const cx = clamp(p[i], b.x - b.s, b.x + b.s), cy = clamp(p[i + 1], b.y - b.s, b.y + b.s), cz = clamp(p[i + 2], 0, b.h), n = [p[i] - cx, p[i + 1] - cy, p[i + 2] - cz], d = Math.hypot(...n);
      if (d >= HEART_R || d < 1e-6) continue; for (let k = 0; k < 3; k++) n[k] /= d; shift(n, HEART_R - d);
      const vn = v[0] * n[0] + v[1] * n[1] + v[2] * n[2]; if (vn < 0) { const j = -(1.4) * vn; for (let k = 0; k < 3; k++) v[k] += n[k] * j; if (vn < -250) this.say('clang', { x: cx, y: cy, z: p[i + 2], v: -vn }); }
    }
    for (const f of this.foes) {
      if (f.free > 0.35) continue;
      if (f.kind === 'RiotShield' && !(this.mode === 'smash' && this.phase === 'strike')) {  // (a smash comes down behind the shield)
        const c = Math.cos(f.face), s = Math.sin(f.face), x = p[i] - f.x, y = p[i + 1] - f.y, u = x * c + y * s, w = -x * s + y * c;
        const cu = clamp(u, 13, 21), cw = clamp(w, -25, 25), cz = clamp(p[i + 2], 0, 31), a = u - cu, b = w - cw, e = p[i + 2] - cz, d = Math.hypot(a, b, e);
        if (d < HEART_R && d > 1e-6) {
          const n = [(a * c - b * s) / d, (a * s + b * c) / d, e / d]; shift(n, HEART_R - d);
          const vn = (v[0] - f.vx) * n[0] + (v[1] - f.vy) * n[1] + v[2] * n[2];
          if (vn < 0) { const M = f.mass * 2.5, j = -1.55 * vn / (wh + 1 / M); for (let k = 0; k < 3; k++) v[k] += n[k] * j * wh; f.vx -= n[0] * j / M; f.vy -= n[1] * j / M;  // (braced behind it)
            if (vn < -350) { this.jar = this.t; if (this.mode === 'swing' && this.phase === 'strike') { this.phase = 'follow'; this.mt = 0; } }  // (it's thrown back: that swing is over)
            f.tvx -= n[0] * j * 0.004; f.tvy -= n[1] * j * 0.004;
            if (vn < -160 && f.clang <= 0) { f.clang = 0.2; this.say('clang', { x: p[i] - n[0] * 12, y: p[i + 1] - n[1] * 12, z: p[i + 2], v: -vn, shield: 1 }); } }
          continue;
        }
      }
      const cz = clamp(p[i + 2], f.r, f.h - f.r), n = [p[i] - f.x, p[i + 1] - f.y, p[i + 2] - cz], d = Math.hypot(...n), R = HEART_R + f.r; if (d >= R) continue;
      const l = d || 1; n[0] /= l; n[1] /= l; n[2] /= l;
      const rx = v[0] - f.vx, ry = v[1] - f.vy, vn = rx * n[0] + ry * n[1] + v[2] * n[2], hit = Math.hypot(rx, ry, v[2]);
      if (f.cool <= 0 && hit > 170 && vn < 0) this.hurt(f, hit, n, v);
      if (!solid || f === this.latched) continue;
      shift(n, (R - d) * 0.7); f.x -= n[0] * (R - d) * 0.3; f.y -= n[1] * (R - d) * 0.3;
      if (vn < 0) { const j = -1.3 * vn / (wh + 1 / f.mass); for (let k = 0; k < 3; k++) v[k] += n[k] * j * wh; f.vx -= n[0] * j / f.mass; f.vy -= n[1] * j / f.mass; }
    }
  }
  damage(speed) { return this.on.momentum ? Math.max(1, Math.round(18 * (speed / 1000) ** 1.35 * (0.75 + 0.25 * this.F.mass / 1.7))) : this.mode === 'spin' ? 9 : this.mode === 'fly' ? 23 : 18; }
  hurt(f, speed, n, v, dmg = this.damage(speed)) {
    this.jar = this.t; f.cool = this.mode === 'spin' ? 0.35 : 0.3; f.flash = 1; f.stun = Math.max(f.stun, 0.25 + speed / 4000); this.hits = (this.hits || 0) + 1;
    const l = Math.hypot(v[0], v[1]) || 1, k = this.on.bounce ? 0.0035 * speed : 0.004 * speed; f.tvx += v[0] / l * k; f.tvy += v[1] / l * k;
    if (!this.on.bounce) { f.vx += v[0] / l * 420; f.vy += v[1] / l * 420; }
    this.bpm = Math.min(180, this.bpm + (this.mode === 'spin' ? 5 : 10));
    this.say('hit', { x: f.x, y: f.y, z: 22, dmg, speed, foe: f, dx: v[0] / l, dy: v[1] / l });
  }
  land(speed) {
    const h = this.heart(); this.phase = 'stuck'; this.mt = 0; this.vh = [0, 0, 0]; this.stopHeart();
    this.say('slam', { x: h.x, y: h.y, r: 58, speed }); this.around(h, 58, speed);
  }
  around(h, r, speed) {
    for (const f of this.foes) {
      const x = f.x - h.x, y = f.y - h.y, d = Math.hypot(x, y); if (d > r + f.r) continue; const n = [x / (d || 1), y / (d || 1), 0], k = 1 - 0.45 * d / (r + f.r);
      if (f.cool <= 0.18) { f.cool = 0; this.hurt(f, speed * k, n, [n[0] * speed, n[1] * speed, 0]); }  // (not twice: the heart itself may just have hit them)
      f.vx += n[0] * 460 * k; f.vy += n[1] * 460 * k; f.stun = 0.9;
    }
  }
  rootNow(speed) { const h = this.heart(); this.go('root'); this.vh = [0, 0, 0]; this.stopHeart(); this.say('slam', { x: h.x, y: h.y, r: 50, speed, root: 1 }); this.around(h, 46, speed); }
  stopHeart() { const i = N * 3; for (let k = 0; k < 3; k++) this.q[i + k] = this.p[i + k]; }

  release(aimX, aimY) {
    const h = this.heart(), v = this.vh; let dx = aimX - this.x, dy = aimY - this.y; const far = Math.hypot(dx, dy) || 1, k = Math.min(1, THROW_R / far); dx = this.x + dx * k - h.x; dy = this.y + dy * k - h.y;
    const d = Math.hypot(dx, dy) || 1, sp = this.on.sling ? Math.max(700, this.speed) : 900, T = clamp(d / sp, 0.1, 0.7);
    v[0] = dx / T; v[1] = dy / T; v[2] = (HEART_R - h.z) / T + G * T / 2; this.go('fly'); this.say('throw', { v: d / T, x: h.x, y: h.y }); this.setQ();
  }
  setQ() { const i = N * 3; for (let k = 0; k < 3; k++) this.q[i + k] = this.p[i + k] - this.vh[k] * this.dtq; }

  // ---- a frame
  step(dt, fire, alt, aimX, aimY) {
    this.t += dt; this.aim = Math.atan2(aimY - this.y, aimX - this.x); this.aimX = aimX; this.aimY = aimY;
    this.input(dt, fire, alt);
    this.x += this.vx * dt; this.y += this.vy * dt;
    for (const b of this.pillars) { const e = b.s + 12, x = this.x - b.x, y = this.y - b.y; if (Math.abs(x) < e && Math.abs(y) < e) { if (Math.abs(x) > Math.abs(y)) this.x = b.x + Math.sign(x) * e; else this.y = b.y + Math.sign(y) * e; } }
    if (this.today) this.todayStep(dt); else { const n = Math.max(1, Math.round(dt * 960)); for (let i = 0; i < n; i++) this.sub(dt / n); }
    this.foeStep(dt);
    const i = N * 3, a = this.today ? this.anchor : { x: this.p[i - 3], y: this.p[i - 2], z: this.p[i - 1] }, h = this.heart(), k = 1 - Math.exp(-dt * 26);
    let x = h.x - a.x, y = h.y - a.y, z = h.z - a.z; const l = Math.hypot(x, y, z) || 1; if (l > 3) { x /= l; y /= l; z /= l; this.ax.x += (x - this.ax.x) * k; this.ax.y += (y - this.ax.y) * k; this.ax.z += (z - this.ax.z) * k; }
    // the beat
    if (this.bpm >= 179.9) this.primed = true; else if (!this.primed) this.bpm = Math.max(60, this.bpm - (this.mode === 'spin' ? 6 : 15) * dt);
    this.beat += dt * this.bpm / 60; this.beatAge += dt; if (this.beat >= 1) { this.beat -= 1; this.beatAge = 0; if (this.primed) { this.primed = false; this.bpm = 60; this.say('burst', { x: this.x, y: this.y }); } }
  }
  sub(h) {
    this.dtq = h; this.mt += h; this.unlatch = Math.max(0, this.unlatch - h);
    const p = this.p, q = this.q, F = this.F, i = N * 3;
    const wantL = { rest: REST_L, fly: 1e3, aimthrow: FULL_L, bound: FULL_L }[this.mode] ?? FULL_L;
    const h0 = this.heart(), out = Math.hypot(h0.x - this.anchor.x, h0.y - this.anchor.y, h0.z - this.anchor.z);
    if (this.mode === 'fly') this.L = Math.max(this.L, out * 1.02 + 6);
    else if (this.mode === 'root') this.L = Math.max(FULL_L, Math.min(this.L, out * 1.05 + 4));
    else if (this.mode === 'reel') this.L = Math.max(REST_L + 10, this.L - (500 + 1100 * smooth(this.mt, 0, 0.25)) * h);
    else this.L += clamp(wantL - this.L, -190 * h, 700 * h);
    this.seg = Math.max(1, (this.L - SHACKLE) / (N - 1));
    this.moveHand(h);
    const a = this.drive(h), v = this.vh, w = this._w ||= new Float64Array(N + 1); w.fill(1 / 0.03); w[0] = 0; w[N] = 1 / F.mass;
    // the links fall and drag on the air; the heart is driven
    for (let j = 1; j < N; j++) { const b = j * 3, k = Math.exp(-3.5 * h); for (let c = 0; c < 3; c++) { const u = (p[b + c] - q[b + c]) * k; q[b + c] = p[b + c]; p[b + c] += u - (c === 2 ? G * h * h : 0); } }
    for (let c = 0; c < 3; c++) { v[c] += (a[c] - (c === 2 ? G : 0)) * h; }
    this.heartHits(h);
    for (let c = 0; c < 3; c++) { q[i + c] = p[i + c]; p[i + c] += v[c] * h; }
    p[0] = q[0] = this.anchor.x; p[1] = q[1] = this.anchor.y; p[2] = q[2] = this.anchor.z;
    let grip = 0, ten = 0; for (const f of this.foes) f.touch = 0;
    for (let it = 0; it < 4; it++) { ten += this.solveRope(w); grip = 0; for (let j = 1; j < N; j++) grip += this.linkHits(j, h); }
    this.grip = grip; const far = Math.max(1, Math.hypot(p[i] - this.x, p[i + 1] - this.y));
    for (let c = 0; c < 3; c++) v[c] = (p[i + c] - q[i + c]) / h;
    const top = 2600, s = Math.hypot(v[0], v[1], v[2]); if (s > top) { for (let c = 0; c < 3; c++) v[c] *= top / s; }
    this.speed = Math.min(s, top); this.load += ((this.speed * this.speed / far * F.mass / 26000) - this.load) * Math.min(1, h * 14); this.pull = Math.atan2(p[i + 1] - this.y, p[i] - this.x);
    if (this.mode === 'rest') this.keepOff(h);
    if (this.mode === 'aimthrow') {
      const dx = this.aimX - p[i], dy = this.aimY - p[i + 1], d = Math.hypot(dx, dy) || 1, vh = Math.hypot(v[0], v[1]) || 1;
      if ((v[0] * dx + v[1] * dy) / (d * vh) > 0.975 && vh > (this.fromSpin ? 500 : 620) || this.mt > 1.1) this.release(this.aimX, this.aimY);
    } else if (this.mode === 'fly' && this.mt > 1.2) this.rootNow(300);
    else if (this.mode === 'root' && this.mt > 1.5) { this.go('reel'); this.say('reel'); }
    else if (this.mode === 'reel' && (out < 58 || this.mt > 1.6)) { this.go('rest', 'coast'); this.throwCd = 0.2; }
    this.wrapCheck(h);
    // caught behind something for too long: let it through
    this.stuck = this.mode === 'rest' && out > this.L + 14 ? this.stuck + h : 0; if (this.stuck > 0.6) { this.unlatch = 0.8; this.stuck = 0; }
  }
  /// At rest the heart doesn't lie inside you.
  keepOff() { const p = this.p, q = this.q, i = N * 3, x = p[i] - this.x, y = p[i + 1] - this.y, d = Math.hypot(x, y) || 1, r = 21; if (d < r) { const k = (r - d) / d * 0.2; p[i] += x * k; p[i + 1] += y * k; q[i] += x * k; q[i + 1] += y * k; } }

  /// The chain round an enemy: more than half a turn holds it, till you yank it or it slips.
  wrapCheck(h) {
    const p = this.p;
    if (this.latched) {
      const f = this.latched, i = N * 3, x = p[i] - f.x, y = p[i + 1] - f.y, d = Math.hypot(x, y) || 1, v = this.vh, r = f.r + HEART_R * 0.8;
      v[0] += (-(x / d) * (d - r) * 900 - (v[0] - f.vx) * 30) * h; v[1] += (-(y / d) * (d - r) * 900 - (v[1] - f.vy) * 30) * h; v[2] += ((17 - p[i + 2]) * 500 - v[2] * 30 + G) * h;
      f.bound = 0.2; f.stun = Math.max(f.stun, 0.3); f.tvx += Math.sin(this.t * 40) * 0.6 * h;
      const px = this.x - f.x, py = this.y - f.y, far = Math.hypot(px, py) || 1;
      if (this.phase === 'yank') {
        const s = 760 / Math.sqrt(f.mass); f.vx = px / far * s; f.vy = py / far * s; f.tvx += px / far * 26 * h; f.tvy += py / far * 26 * h;
        if (far < 46 || this.mt > 0.4) { f.vx *= 0.25; f.vy *= 0.25; this.letGo(f, true); }
      } else if (this.mt > 1.6 || this.mode !== 'bound') this.letGo(f, false);
      return;
    }
    if (!this.on.wrap || this.grip < 2 || (this.mode !== 'swing' && this.mode !== 'spin')) return;
    for (const f of this.foes) {
      if (!f.touch) continue; let turn = 0;
      for (let j = 1; j < N; j++) {  // (how far the chain bends where it lies against them)
        const a = j * 3, x0 = p[a] - p[a - 3], y0 = p[a + 1] - p[a - 2], x1 = p[a + 3] - p[a], y1 = p[a + 4] - p[a + 1];
        if (Math.hypot(p[a] - f.x, p[a + 1] - f.y) < (f.kind === 'RiotShield' ? 34 : f.r + 9)) turn += Math.atan2(x0 * y1 - y0 * x1, x0 * x1 + y0 * y1);
      }
      if (Math.abs(turn) > (Math.hypot(p[N * 3] - f.x, p[N * 3 + 1] - f.y) < (f.kind === 'RiotShield' ? 46 : HEART_R + f.r + 6) ? 1.6 : 2.5)) { this.latched = f; this.go('bound', 'held'); f.cool = 0; this.hurt(f, Math.max(500, this.speed), [0, 0, 0], this.vh.slice()); this.say('wrap', { x: f.x, y: f.y, foe: f }); return; }
    }
  }
  letGo(f, pulled) { if (pulled) { f.cool = 0; this.hurt(f, 900, [0, 0, 0], [this.x - f.x, this.y - f.y, 0]); f.stun = 1.1; } f.free = 0.7; this.latched = null; this.go('rest', 'coast'); this.combo = 0; }

  foeStep(dt) {
    for (const f of this.foes) {
      for (const k of ['cool', 'clang', 'stun', 'bound', 'free']) f[k] = Math.max(0, f[k] - dt); f.flash = Math.max(0, f.flash - dt * 7);
      const slow = Math.exp(-13 * dt); f.vx *= slow; f.vy *= slow; f.x += f.vx * dt; f.y += f.vy * dt;
      const dx = this.x - f.x, dy = this.y - f.y, d = Math.hypot(dx, dy) || 1, able = f.stun <= 0 && f !== this.latched; f.walk = 0;
      if (able) {
        f.face += wrapPi(Math.atan2(dy, dx) - f.face) * Math.min(1, dt * (f.kind === 'RiotShield' ? 5 : 8));
        let gx = f.hx - f.x, gy = f.hy - f.y, g = Math.hypot(gx, gy), s = 60;
        if (this.walkers) { gx = dx; gy = dy; g = Math.max(0, d - 42); s = f.kind === 'RiotShield' ? 38 : 52; }
        if (g > 1.5) { const l = Math.hypot(gx, gy) || 1, m = Math.min(s * dt, g); f.x += gx / l * m; f.y += gy / l * m; f.walk = 1; }
      }
      if (d < 24 && !this.latched) { f.x -= dx / d * (24 - d); f.y -= dy / d * (24 - d); }
      for (const o of this.foes) if (o !== f) { const x = f.x - o.x, y = f.y - o.y, e = Math.hypot(x, y) || 1, r = 23; if (e < r) { f.x += x / e * (r - e) * 0.5; f.y += y / e * (r - e) * 0.5; } }
      for (const b of this.pillars) { const e = b.s + f.r, x = f.x - b.x, y = f.y - b.y; if (Math.abs(x) < e && Math.abs(y) < e) { if (Math.abs(x) > Math.abs(y)) f.x = b.x + Math.sign(x) * e; else f.y = b.y + Math.sign(y) * e; } }
      // rocked by a hit, it swings back upright
      f.tvx += (-f.tx * 190 - f.tvx * 13) * dt; f.tvy += (-f.ty * 190 - f.tvy * 13) * dt; f.tx = clamp(f.tx + f.tvx * dt, -0.9, 0.9); f.ty = clamp(f.ty + f.tvy * dt, -0.9, 0.9);
    }
  }

  // ---- today's flail, as Core/HeartFlail.cs moves it: the heart runs on a set path, the chain is a line to it
  todayInput(dt, fire, alt) {
    if (alt && this.throwCd <= 0 && !['fly', 'root', 'reel'].includes(this.mode)) { const d = Math.hypot(this.aimX - this.x, this.aimY - this.y) || 1, k = Math.min(1, THROW_R / d); this.from = this.heart(); this.to = { x: this.x + (this.aimX - this.x) * k, y: this.y + (this.aimY - this.y) * k }; this.go('fly'); this.throwCd = 1; }
    this.fireCd = Math.max(0, (this.fireCd || 0) - dt); const out = ['fly', 'root', 'reel'].includes(this.mode);
    if (!out && fire) { this.hold += dt; if (this.hold >= 0.22 && this.mode === 'rest') { this.go('spin'); const h = this.heart(); this.ta = Math.atan2(h.y - this.y, h.x - this.x); } }
    else if (!out) { if (this.was && this.hold < 0.22 && this.mode !== 'swing' && this.fireCd <= 0) { this.side = -this.side; this.aim0 = this.aim; this.go('swing'); this.seen = new Set(); this.fireCd = 0.45; this.say('whoosh', {}); } if (this.mode === 'spin') this.go('rest'); this.hold = 0; }
    this.was = fire;
  }
  todayStep(dt) {
    this.mt += dt; const i = N * 3, p = this.p, was = this.heart(); let t = { x: this.x, y: this.y }, z = 17; const at = (a, r) => ({ x: this.x + Math.cos(a) * r, y: this.y + Math.sin(a) * r });
    const strike = (r, dmg) => { for (const f of this.foes) if (Math.hypot(f.x - t.x, f.y - t.y) < r + f.r && f.cool <= 0 && !(this.seen && this.mode === 'swing' && this.seen.has(f))) { this.seen?.add(f); const x = f.x - t.x, y = f.y - t.y, l = Math.hypot(x, y) || 1; f.cool = this.mode === 'spin' ? 0.4 : 0; f.flash = 1; if (this.mode !== 'spin') { f.vx += x / l * 520; f.vy += y / l * 520; } this.say('hit', { x: f.x, y: f.y, z: 22, dmg, foe: f, dx: x / l, dy: y / l, speed: this.speed }); this.bpm = Math.min(180, this.bpm + (this.mode === 'spin' ? 5 : 10)); } };
    if (this.mode === 'swing') { const a = this.aim0 + this.side * (-1.309 + 2.618 * ease3(this.mt / 0.3)); t = at(a, 105); strike(20, 18); if (this.mt >= 0.3) this.go(this.hold >= 0.22 ? 'spin' : 'rest'), this.ta = a; }
    else if (this.mode === 'spin') { this.ta += 11 * dt; t = at(this.ta, 115); strike(20, 9); }
    else if (this.mode === 'fly') { const k = ease3(this.mt / 0.25); t = { x: mix(this.from.x, this.to.x, k), y: mix(this.from.y, this.to.y, k) }; if (this.mt >= 0.25) { this.go('root'); this.say('slam', { x: t.x, y: t.y, r: 70, root: 1 }); this.seen = new Set(); strike(70, 23); } }
    else if (this.mode === 'root') { t = this.to; if (this.mt > 1.5) this.go('reel'); }
    else if (this.mode === 'reel') { const r = at(this.aim + 2.3, 24), k = ease3(this.mt / 0.3); t = { x: mix(this.to.x, r.x, k), y: mix(this.to.y, r.y, k) }; if (this.mt >= 0.3) { this.go('rest'); this.throwCd = 0.2; } }
    else { const r = at(this.aim + 2.3, 24), k = Math.min(1, dt * 14); t = { x: mix(was.x, r.x, k), y: mix(was.y, r.y, k) }; z = 13; }
    const c = Math.cos(this.aim), s = Math.sin(this.aim); this.hand.x = this.x + c * 11 - s * 8; this.hand.y = this.y + s * 11 + c * 8; this.hand.z = 19;
    const dx = t.x - this.hand.x, dy = t.y - this.hand.y, l = Math.hypot(dx, dy) || 1; this.rod = { x: dx / l, y: dy / l, z: 0 }; this.setAnchor(); this.load = 0;
    for (let j = 0; j <= N; j++) { const k = j / N; p[j * 3] = mix(this.anchor.x, t.x, k); p[j * 3 + 1] = mix(this.anchor.y, t.y, k); p[j * 3 + 2] = mix(this.anchor.z, z, k); }
    this.q.set(p); this.speed = Math.hypot(t.x - was.x, t.y - was.y) / dt; this.vh = [(t.x - was.x) / dt, (t.y - was.y) / dt, 0]; this.L = FULL_L; this.power = this.mode === 'spin' ? 1 : 0;
  }
}
export const LINKS = N;
