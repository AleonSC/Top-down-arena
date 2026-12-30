using System; using System.Collections.Generic; using System.IO; using System.Linq; using System.Reflection; using Arena; using UnityEngine;
// GALEMOCK=<look>[,<every>] (GPU=1 VIEW=3d; galemock.sh runs it): new looks for Gale Wall (Core/GaleWall.cs) in the 3D view, played through the real ability: the wall is cast,
// real shots are caught, and it is let go on real enemies. Looks: now (the game's: GaleWall3D.cs), twisters, slipstream, eye, wings. Only the drawing is a mockup; the rules are the game's.
// Slipstream was picked (Dec 30) and is in the game, so `now` and `slipstream` look the same.
// The game has none of it: galemock.sh compiles a copy of GaleWallLook.cs that asks GmWall, GmCatch and GmBlast first.
namespace Arena {
  public partial class ArenaApp {
    public static string gmLook; public static int gmCap = 40;
    static readonly Rgba GmDeep = new Rgba(0.1f, 0.4f, 0.5f), GmMid = new Rgba(0.36f, 0.82f, 0.86f), GmPale = new Rgba(0.74f, 0.98f, 0.97f), GmWhite = new Rgba(0.97f, 1f, 1f), GmEmber = new Rgba(1f, 0.36f, 0.45f);
    static V2 gwC; static float gmAim, gmSpan, gmK, gmPh, gwLast = -1f, gmT; static readonly List<float> gmAt = new List<float>(); static readonly List<Vector2> gmDot = new List<Vector2>();
    static float GmS(float t, float a, float b) { float u = Mathf.Clamp01((t - a) / (b - a)); return u * u * (3f - 2f * u); }
    static float GmL(float t, float a, float b) => Mathf.Clamp01((t - a) / (b - a));
    static float GmO(float u) { u = 1f - Mathf.Clamp01(u); return 1f - u * u * u; }
    static float GmH(int i) => GaleHash(i * 3 + 11);
    static V2 GmXY(Vector3 v) => new V2(v.x, v.y);
    static Vector3 GmV(V2 p, float z) => new Vector3(p.X, p.Y, Mathf.Max(0.6f, z));
    /// A spot of the wall: `u` -1..1 along it, `d` px out from its line, `z` up.
    static Vector3 GmP(float u, float d, float z) => GmV(gwC + V2.FromAngle(gmAim + u * gmSpan) * (Game.GaleRadius + d), z);
    static float GmWide => gmSpan * Game.GaleRadius;  // px from its middle to an end

    // ---- pieces
    void GmQuad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Rgba ca, Rgba cb, Rgba cc, Rgba cd) {
      if (ca.A + cb.A + cc.A + cd.A < 0.02f) return; EfSolidAt(new V2((a.x + c.x) * 0.5f, (a.y + c.y) * 0.5f)); EfQuadCam(EfCam(a), EfCam(b), EfCam(c), EfCam(d), EfInk(ca), EfInk(cb), EfInk(cc), EfInk(cd)); EfSolidDone();
    }
    /// A streak of wind along `at` (0..1): thin at both ends, thickest `peak` of the way; `ink` colours it along the way.
    void GmStreak(Func<float, Vector3> at, int n, float w, float peak, Func<float, Rgba> ink) {
      Vector3 q = at(0f), qh = Vector3.zero; Rgba qc = ink(0f).WithAlpha(0f); Vector3 cq = EfCam(q);
      for (int i = 1; i <= n; i++) {
        float u = i / (float)n; Vector3 p = at(u), cp = EfCam(p), along = p - q; if (along.sqrMagnitude < 0.01f) continue;
        float s = u < peak ? u / peak : (1f - u) / (1f - peak); s = Mathf.Sqrt(Mathf.Clamp01(s)); Rgba c = ink(u); c = c.WithAlpha(c.A * s); Vector3 h = EfAcross(along) * (w * 0.5f * s);
        if (i == 1) qh = EfAcross(along) * 0.05f;
        if (c.A + qc.A > 0.01f) { EfSolidAt(new V2((p.x + q.x) * 0.5f, (p.y + q.y) * 0.5f)); Color a = EfInk(qc), b = EfInk(c); EfQuadCam(cq + qh, cp + h, cp - h, cq - qh, a, b, b, a); EfSolidDone(); }
        q = p; cq = cp; qh = h; qc = c;
      }
    }
    /// The same with a bright thread down its middle.
    void GmWind(Func<float, Vector3> at, int n, float w, float peak, Rgba col, float a) { if (a <= 0.01f) return; GmStreak(at, n, w * 2.1f, peak, u => col.WithAlpha(0.26f * a)); GmStreak(at, n, w, peak, u => col.Mix(GmWhite, 0.25f).WithAlpha(0.75f * a)); GmStreak(at, n, w * 0.4f, peak, u => GmWhite.WithAlpha(a)); }
    /// A caught shot: hot as it comes in, cooling to the wind's own colour, with a short wake.
    void GmShot(Vector3 p, Vector3 was, float age, float r, float a = 1f) {
      float hot = 1f - GmS(age, 0.1f, 0.9f); Rgba c = GmPale.Mix(GmEmber, hot); V2 at = GmXY(p); p.z = Mathf.Max(p.z, r);
      EfPuff(at, p.z, r * 2.6f, c.WithAlpha(0.4f * a)); if ((p - was).sqrMagnitude > 1f) EfStick(was, p, 0.4f, r * 1.5f, c.WithAlpha(0f), c.WithAlpha(0.75f * a)); GmDisc(p, r, GmWhite.WithAlpha(a), c.Mix(GmWhite, 0.15f).WithAlpha(a));
    }
    /// A ball that shines by itself.
    void GmDisc(Vector3 p, float r, Rgba mid, Rgba rim) {
      EfSolidAt(GmXY(p)); Vector3 at = EfCam(p); Color a = EfInk(mid), b = EfInk(rim), z = EfInk(rim.WithAlpha(0f)); int n = r > 6f ? 20 : 10;
      for (int i = 0; i < n; i++) { V2 u = V2.FromAngle(i * MathX.Tau / n), v = V2.FromAngle((i + 1) * MathX.Tau / n); Vector3 u3 = new Vector3(u.X, u.Y, 0f) * r, v3 = new Vector3(v.X, v.Y, 0f) * r; EfTriCam(at, at + u3 * 0.5f, at + v3 * 0.5f, a, a, a); EfQuadCam(at + u3 * 0.5f, at + u3, at + v3, at + v3 * 0.5f, a, b, b, a); EfQuadCam(at + u3, at + u3 * 1.2f, at + v3 * 1.2f, at + v3, b, z, z, b); }
      EfSolidDone();
    }
    /// Each caught shot, drawn from where it came in to the place `at` gives it (its number, a time).
    void GmShots(Func<int, float, Vector3> at, float r, float ease = 0.45f, Func<int, float> alpha = null) {
      for (int i = 0; i < gmDot.Count; i++) { float age = gmT - gmAt[i], a = alpha == null ? 1f : alpha(i); if (a <= 0.02f) continue; Vector3 from = GmP(gmDot[i].x, gmDot[i].y * 12f, PvShotLift); Func<float, Vector3> way = t => Vector3.Lerp(from, at(i, t), GmS(t - gmAt[i], 0f, ease)); GmShot(way(gmT), way(gmT - 0.07f), age, r, a); }
    }
    void GmDust(V2 at, float r, float age, float life, int seed, int n, float a) { for (int i = 0; i < n; i++) { float an = GmH(seed + i) * MathX.Tau, u = Mathf.Repeat(age / life + GmH(seed + i + 40), 1f); EfPuff(at + V2.FromAngle(an + u * 2f) * (r * (0.5f + 1.1f * u)), 2f + 9f * u, 3f + 6f * u, new Rgba(0.62f, 0.78f, 0.8f).WithAlpha(a * u * (1f - u) * 4f)); } }

    // ---- what every look shares: the time left along its foot, the charge under the caster, the reach of the blast
    void GmMarks(Player p, float boot, float a) {
      float left = Mathf.Clamp01(p.GaleT / Game.GaleTime), R = Game.GaleRadius; IndBand(gwC, R - 20f, 1.2f, gmAim - gmSpan * left * boot, gmSpan * 2f * left * boot, 0.5f, 1.5f, GmMid.WithAlpha(0.5f * a), GmPale.WithAlpha(0.55f * a));
      if (p.Downed) return; V2 under = p.Disp + new V2(0f, p.Def.BodyR + 14f); const float bw = 54f; V2 l = under - new V2(bw * 0.5f, 0f);
      Line(l, l + new V2(bw, 0f), 5f, new Rgba(0.1f, 0.12f, 0.16f, 0.85f)); if (gmK > 0.01f) Line(l, l + new V2(bw * gmK, 0f), 3.4f, GaleTint(gmK).Mix(Rgba.White, 0.3f)); if (gmK >= 0.99f) Line(l, l + new V2(bw, 0f), 3.4f, Rgba.White.WithAlpha(0.5f + 0.5f * Mathf.Sin(gmT * 16f)));
      if (p.Id != game.MyId) return; float face = p.Aim, half = Game.GaleConeHalf, far = Game.GaleReach; var edge = GmMid.WithAlpha(0.2f * a);
      for (int s = -1; s <= 1; s += 2) Line(p.Disp + V2.FromAngle(face + s * half) * 95f, p.Disp + V2.FromAngle(face + s * half) * far, 1.4f, edge); Arc(p.Disp, far, 1.4f, edge, 24, face - half, half * 2f);
    }
    /// The gust along the floor as it goes: streaks running out to its reach.
    void GmGust(V2 o, float face, float reach, float q, float a) {
      float half = Game.GaleConeHalf; for (int i = 0; i < 26; i++) {
        float an = face + (i + 0.5f - 13f) / 13f * half * 0.98f, late = 0.1f * GmH(i), u = GmO((q - late) / 0.34f), tail = GmO((q - late - 0.13f) / 0.4f); if (u <= tail + 0.01f) continue; float z = 2f + 26f * GmH(i + 60), sw = (GmH(i + 90) - 0.5f) * 0.1f; V2 far = V2.FromAngle(an);
        GmStreak(v => { float x = 50f + (reach - 55f) * (tail + (u - tail) * v); return GmV(o + V2.FromAngle(an + sw * Mathf.Sin(x * 0.03f + i)) * x, z); }, 12, 2.6f, 0.75f, v => GmPale.WithAlpha(0.55f * a)); }
      float r = reach * GmO(q / 0.32f), f = 1f - GmL(q, 0.05f, 0.42f); if (f > 0f) { EfWave(o, r, 30f * f + 6f, GmPale.WithAlpha(0.42f * f * a), 36, face - half, half * 2f, 0.6f); }
    }

    // ---- twisters: five of them shoulder to shoulder, the shots whirling up inside
    const int GmTw = 4;
    static float GmTwR(float f, float top) => 4f + top * (0.25f * f + 0.75f * f * f);
    static Vector3 GmTwAt(V2 foot, float H, float top, float f, float an, int j, float grow = 1f) { float sway = 7f * f * grow; V2 c = foot + new V2(Mathf.Sin(gmT * 2.4f + j * 1.9f + f * 2.6f), Mathf.Cos(gmT * 1.9f + j * 2.7f + f * 2.6f)) * sway; return GmV(c + V2.FromAngle(an) * GmTwR(f, top), 1f + H * f); }
    void GmTwister(V2 foot, float H, float top, int j, float a, float k) {
      if (a <= 0.01f || H < 2f) return; const int S = 16, L = 7; float spin = gmPh * 7f + j * 1.3f; Rgba skin = GmDeep.Mix(GmMid, 0.55f + 0.45f * k); Vector3 fw = pvFwd; float fl = Mathf.Max(0.1f, Mathf.Sqrt(fw.x * fw.x + fw.y * fw.y));
      Func<float, float> back = an => (Mathf.Cos(an) * fw.x + Mathf.Sin(an) * fw.y) / fl;  // 1 its far side, -1 its near one
      for (int l = 0; l < L; l++) for (int s = 0; s < S; s++) {
        float f0 = l / (float)L, f1 = (l + 1f) / L, a0 = s * MathX.Tau / S, a1 = (s + 1) * MathX.Tau / S, b0 = back((a0 + a1) * 0.5f), side = 1f - Mathf.Abs(b0), al = (0.2f + 0.34f * side * side) * a, t0 = 1f - 0.35f * f0, t1 = l == L - 1 ? 0.12f : 1f - 0.35f * f1; Rgba c = skin.Mix(GmPale, 0.5f * side * side);
        GmQuad(GmTwAt(foot, H, top, f0, a0, j), GmTwAt(foot, H, top, f0, a1, j), GmTwAt(foot, H, top, f1, a1, j), GmTwAt(foot, H, top, f1, a0, j), c.WithAlpha(al * t0), c.WithAlpha(al * t0), c.WithAlpha(al * t1), c.WithAlpha(al * t1)); }
      for (int i = 0; i < 2; i++) {  // two coils climbing it from foot to lip
        float off = i * MathX.Pi; GmStreak(v => GmTwAt(foot, H, top, v, off + spin + v * 21f, j), 72, 3.4f, 0.72f, v => { float b = back(off + spin + v * 21f), n = 0.5f - 0.5f * b; return GmMid.Mix(GmWhite, 0.25f + 0.75f * n).WithAlpha((0.18f + 0.8f * n) * a); }); }
      for (int i = 0; i < 3; i++) { float off = i * MathX.Tau / 3f + spin * 0.8f; GmStreak(v => { Vector3 e = GmTwAt(foot, H, top * (1.15f - 0.3f * v), 0.93f + 0.12f * (1f - v), off + v * 2.3f, j); return e; }, 16, 3f, 0.7f, v => GmPale.Mix(GmWhite, v).WithAlpha(0.8f * a)); }  // its ragged lip
      EfPuff(foot, 3f, 12f, GmPale.WithAlpha(0.22f * a)); GmDust(foot, 9f + top * 0.4f, gmT, 0.55f, j * 9, 5, 0.3f * a);
    }
    static float GmTwU(int j) => (j - (GmTw - 1) * 0.5f) / (GmTw * 0.5f);
    static float GmTwH => 56f + 26f * gmK;
    static float GmTwT => 19f + 5f * gmK;
    void GmTwisters(float age, float a) {
      for (int j = 0; j < GmTw; j++) { float b = GmO((age - 0.07f * Mathf.Abs(j - 1.5f)) / 0.4f); GmTwister(GmXY(GmP(GmTwU(j), 0f, 0f)), GmTwH * b, GmTwT * b, j, a, gmK); }
      GmShots((i, t) => { int j = Mathf.Clamp((int)((gmDot[i].x + 1f) * 0.5f * GmTw), 0, GmTw - 1); float f = 0.25f + 0.7f * GmH(i); return GmTwAt(GmXY(GmP(GmTwU(j), 0f, 0f)), GmTwH, GmTwT + 3f, f, i * 2.4f + (gmPh + (t - gmT) * (1f + 1.4f * gmK)) * (4.5f + 2f * GmH(i + 9)), j); }, 2.6f);
    }
    void GmTwistersGo(V2 o, float face, float reach, float q, int n) {
      float e = GmO(q / 0.5f), a = 1f - GmL(q, 0.46f, 0.8f);
      for (int j = 0; j < GmTw; j++) { V2 from = GmXY(GmP(GmTwU(j), 0f, 0f)), to = o + V2.FromAngle(face + GmTwU(j) * Game.GaleConeHalf * 0.95f) * (reach * 0.9f), at = V2.Lerp(from, to, e); GmTwister(at, (82f + 22f * e) * (1f - 0.3f * (1f - a)), 24f + 16f * e, j, a, 1f);
        for (int i = j; i < n; i += GmTw) { float an = i * 2.4f + gmPh * 7f, f = 0.2f + 0.75f * GmH(i), r = 1f + 1.3f * GmL(q, 0.3f, 0.75f); V2 c = at; int jj = j; Func<float, Vector3> way = b => { Vector3 v = GmTwAt(c, 95f, 36f, f, an + b, jj); return GmV(c + (GmXY(v) - c) * r, v.z); }; GmShot(way(0f), way(-0.5f), 2f, 2.6f, a); } }
    }

    // ---- slipstream: one belt of wind racing round the wall, the shots carried along in its lanes
    static Vector3 GmLoop(float s, float z, float deep, float wide) {  // s: 0..1 round it, out along its front and home along its back
      float L = GmWide * wide * 2f, C = MathX.Pi * deep, x = Mathf.Repeat(s, 1f) * 2f * (L + C), e = deep / GmWide;
      if (x < L) return GmP((x / L * 2f - 1f) * wide, deep, z); x -= L; if (x < C) { float b = x / deep; return GmP(wide + e * Mathf.Sin(b), deep * Mathf.Cos(b), z); } x -= C;
      if (x < L) return GmP((1f - x / L * 2f) * wide, -deep, z); x -= L; { float b = x / deep; return GmP(-wide - e * Mathf.Sin(b), -deep * Mathf.Cos(b), z); }
    }
    const int GmLanes = 9;
    static float GmLaneZ(int l) => 5f + l * (52f + 22f * gmK) / (GmLanes - 1f);
    static float GmLaneV(int l) => 0.75f + 0.5f * GmH(l + 200);
    void GmSlip(float age, float a) {
      float b = GmO(age / 0.34f), top = GmLaneZ(GmLanes - 1) + 3f;
      for (int i = 0; i < 24; i++) { float u0 = -1f + i / 12f, u1 = u0 + 1f / 12f; for (int s = -1; s <= 1; s += 2) { Rgba c = (s > 0 ? GmDeep : GmMid).Mix(GmPale, 0.35f * gmK); float al = (s > 0 ? 0.3f : 0.13f) * a * b; Vector3 p = GmP(u0 * b, 9f * s, 1f), q = GmP(u1 * b, 9f * s, 1f), r = GmP(u1 * b, 9f * s, top), t = GmP(u0 * b, 9f * s, top); GmQuad(p, q, r, t, c.WithAlpha(al), c.WithAlpha(al), c.WithAlpha(al * 0.35f), c.WithAlpha(al * 0.35f)); } }
      for (int l = 0; l < GmLanes; l++) for (int m = 0; m < 3; m++) {
        float z = GmLaneZ(l), len = 0.2f + 0.1f * GmH(l * 3 + m), s0 = gmPh * 0.62f * GmLaneV(l) + m / 3f + GmH(l) * 1f, w = l % 3 == 0 ? 4.2f : l % 3 == 1 ? 2.4f : 3f; int ll = l; Func<float, Vector3> way = v => GmLoop(s0 + len * v, z + 1.8f * Mathf.Sin(v * 6f + ll + gmPh * 3f), 9f + (ll % 3) * 1.6f, b); GmWind(way, 30, w, 0.8f, l % 2 == 0 ? GmMid.Mix(GmPale, gmK) : GmPale, a * (l % 3 == 1 ? 0.6f : 0.9f)); }
      for (int s = -1; s <= 1; s += 2) for (int m = 0; m < 3; m++) {  // the curls it throws off at its ends
        float ph = Mathf.Repeat(gmPh * 0.8f + m / 3f + (s > 0 ? 0f : 0.17f), 1f), z = GmLaneZ(2 + m * 3), r = 9f + 9f * ph; Vector3 c = GmP(s * b, 0f, z); V2 along = V2.FromAngle(gmAim + s * gmSpan).Orthogonal() * s, o2 = GmXY(c) + along * (10f + 16f * ph); GmWind(v => { float an = v * 5.2f; V2 d = along * Mathf.Cos(an) + V2.FromAngle(gmAim) * (s * Mathf.Sin(an)); return GmV(o2 + d * (r * (1f - 0.7f * v)), z + 3f * v); }, 16, 2f, 0.35f, GmPale, a * b * Mathf.Sin(ph * MathX.Pi) * 0.9f); }
      GmDust(GmXY(GmP(0.8f, 0f, 0f)), 12f, gmT, 0.5f, 3, 5, 0.25f * a * b); GmDust(GmXY(GmP(-0.8f, 0f, 0f)), 12f, gmT, 0.5f, 31, 5, 0.25f * a * b);
      GmShots((i, t) => { int l = (int)(GmH(i) * GmLanes); return GmLoop((gmPh + (t - gmT) * (1f + 1.4f * gmK)) * 0.62f * GmLaneV(l) + GmH(i + 77), GmLaneZ(l), 10f, 1f); }, 2.8f);
    }
    void GmSlipGo(V2 o, float face, float reach, float q, int n) {
      const int N = 34; float half = Game.GaleConeHalf;
      for (int i = 0; i < N; i++) {
        float u = (i + 0.5f) / N * 2f - 1f, z = 5f + 64f * GmH(i + 5), late = 0.12f * GmH(i + 17), h = GmO((q - late) / 0.42f), tail = GmS(q - late, 0.1f, 0.55f); if (h <= tail + 0.01f) continue; V2 s0 = GmXY(GmP(u * 0.9f - 0.55f, 4f, z)), s1 = GmXY(GmP(u * 0.9f + 0.12f, 16f, z)), to = o + V2.FromAngle(face + u * half * 0.95f) * (reach * (0.86f + 0.14f * GmH(i + 33)));
        Func<float, Vector3> way = x => { V2 p = V2.Lerp(V2.Lerp(s0, s1, x), V2.Lerp(s1, to, x), x); return GmV(p, Mathf.Lerp(z, 9f + 16f * GmH(i), x) + 5f * Mathf.Sin(x * 9f + i)); };
        float a = 1f - GmL(q, 0.5f, 0.82f); GmWind(v => way(tail + (h - tail) * v), 20, i % 3 == 0 ? 6f : 3.4f, 0.85f, i % 2 == 0 ? GmMid : GmPale, a); if (i < n) GmShot(way(h), way(Mathf.Max(0f, h - 0.05f)), 2f, 3f, a); }
    }

    // ---- eye: one whirlpool stood on its edge; the shots spiral in and pack round its eye
    static Vector3 GmEyeAt(float rad, float an, float b = 1f) { float x = Mathf.Cos(an) * rad, y = Mathf.Sin(an) * rad, H = 39f + 5f * gmK; return GmP(x * b, 8f - 34f * Mathf.Pow(1f - Mathf.Min(1f, rad), 1.6f), 2f + H + y * H * b); }
    void GmEye(float age, float a) {
      float b = GmO(age / 0.36f), spin = -gmPh * 3.1f; const int S = 30, L = 5;
      for (int l = 0; l < L; l++) for (int s = 0; s < S; s++) { float r0 = l / (float)L, r1 = (l + 1f) / L, a0 = s * MathX.Tau / S, a1 = (s + 1) * MathX.Tau / S; Func<float, Rgba> c = r => GmDeep.Mix(GmMid, r * r).Mix(GmPale, 0.3f * gmK).WithAlpha((r > 0.99f ? 0.1f : 0.42f - 0.14f * r) * a); GmQuad(GmEyeAt(r0, a0, b), GmEyeAt(r0, a1, b), GmEyeAt(r1, a1, b), GmEyeAt(r1, a0, b), c(r0), c(r0), c(r1), c(r1)); }
      for (int i = 0; i < 14; i++) { float off = i * MathX.Tau / 14f, w = i % 2 == 0 ? 5f : 2.4f, r1 = i % 2 == 0 ? 1.02f : 0.9f; GmWind(v => { float r = r1 + (0.13f - r1) * v; return GmEyeAt(r, off + spin * (i % 2 == 0 ? 1f : 1.25f) - 2.9f * Mathf.Pow(1f - r / 1.05f, 0.85f), b); }, 24, w * b, 0.25f, i % 2 == 0 ? GmMid.Mix(GmPale, 0.6f * gmK) : GmPale, a * (i % 2 == 0 ? 0.85f : 0.7f)); }
      for (int i = 0; i < 5; i++) { float off = i * MathX.Tau / 5f + spin * 1.5f; GmWind(v => GmEyeAt(1.03f + 0.03f * Mathf.Sin(v * 7f + i), off + v * 1.0f, b), 18, 3.4f, 0.75f, GmPale, a); }
      Vector3 eye = GmEyeAt(0f, 0f); float R = (4f + 11f * gmK) * b * (1f + 0.06f * Mathf.Sin(gmT * 21f)); V2 e = GmXY(eye); EfPuff(e, eye.z, R * 3f, GmMid.WithAlpha(0.45f * a)); EfPuff(e, eye.z, R * 1.7f, GmPale.WithAlpha(0.7f * a)); GmDisc(eye, R * 0.95f, GmWhite.WithAlpha(a), GmPale.WithAlpha(0.8f * a));
      GmDust(GmXY(GmP(0f, 0f, 0f)), 24f, gmT, 0.6f, 3, 7, 0.22f * a * b);
      GmShots((i, t) => { float g = t - gmAt[i], r = Mathf.Lerp(0.95f, 0.17f + 0.2f * GmH(i), GmS(g, 0f, 1.5f)); return GmEyeAt(r, i * 2.4f - g * (3.2f + 3.5f * (1f - r))); }, 2.6f, 0.35f);
    }
    void GmEyeGo(V2 o, float face, float reach, float q, int n) {
      Vector3 s = GmEyeAt(0f, 0f); V2 d = V2.FromAngle(face), side = d.Orthogonal(); float a = 1f - GmL(q, 0.44f, 0.8f), h = GmO(q / 0.42f), tail = GmS(q, 0.14f, 0.7f), x0 = 30f, spin = gmPh * 9f;
      Func<float, float, Vector3> skin = (x, an) => { float r = 8f + (x - x0) * Mathf.Tan(Game.GaleConeHalf) * 0.92f, rz = Mathf.Min(58f, 8f + (x - x0) * 0.28f), z = Mathf.Lerp(s.z, rz + 6f, GmL(x, 30f, 190f)); return GmV(o + d * x + side * (Mathf.Cos(an) * r), z + Mathf.Sin(an) * rz); };
      for (int i = 0; i < 8; i++) { float off = i * MathX.Tau / 8f, late = (i % 4) * 0.05f; GmWind(v => { float x = Mathf.Lerp(x0, reach * 0.95f, tail + (GmO((q - late) / 0.42f) - tail) * v); return skin(x, off + spin + x * 0.014f); }, 26, i % 2 == 0 ? 7f : 3.6f, 0.82f, i % 2 == 0 ? GmMid : GmPale, a); }
      for (int i = 0; i < 4; i++) { float x = Mathf.Lerp(x0, reach * 0.95f, h * (1f - 0.17f * i)); if (x < x0 + 4f) continue; GmStreak(v => skin(x, spin * 0.7f + i + v * 5.6f), 30, 5f - i, 0.7f, v => GmWhite.WithAlpha((0.85f - 0.18f * i) * a * (1f - 0.7f * GmL(q, 0.2f, 0.5f)))); }
      float p0 = GmL(q, 0f, 0.2f); if (p0 < 1f) { V2 e = GmXY(s); EfPuff(e, s.z, 22f + 60f * p0, GmPale.WithAlpha(0.8f * (1f - p0))); EfPuff(e, s.z, 16f * (1f - p0) + 4f, GmWhite.WithAlpha(1f - p0)); }  // the heart letting go
      for (int i = 0; i < n; i++) { float late = 0.1f * GmH(i + 3); Func<float, Vector3> way = t => { float x = Mathf.Lerp(x0, reach * (0.6f + 0.38f * GmH(i + 8)), GmO((t - late) / 0.5f)); return skin(x, i * 2.4f + spin + x * 0.014f); }; GmShot(way(q), way(q - 0.03f), 2f, 2.8f, a); }
    }

    // ---- wings: a pair of them spread before you, a feather lit for each few shots; the blast is one beat
    const int GmPrim = 10, GmCov = 8;
    /// A wing's arm: from the middle out and up (0 the shoulder, 1 the wrist), as x px along the wall and z.
    static Vector2 GmArm(float f, float open) { float x = (3f + 50f * f) * (0.35f + 0.65f * open), z = 40f + 40f * Mathf.Sin(f * 1.35f) * (0.5f + 0.5f * open); return new Vector2(x, z); }
    static void GmFeather(int j, bool cov, float open, float flap, out Vector2 root, out Vector2 dir, out float len, out float wide) {
      int n = cov ? GmCov : GmPrim; float f = j / (n - 1f); root = GmArm(cov ? f * 0.96f : 0.08f + 0.92f * f, open); float down = -MathX.Pi / 2f + 0.06f, outw = 0.2f + flap, an = Mathf.Lerp(down, outw, Mathf.Pow(f, 1.5f) * (0.3f + 0.7f * open)); dir = new Vector2(Mathf.Cos(an), Mathf.Sin(an)); len = (cov ? 20f + 7f * f : 40f + 17f * Mathf.Sin(f * 1.9f)) * (0.55f + 0.45f * open); wide = cov ? 5.8f : 6.8f;
    }
    /// One feather of light: a leaf along `ax`, `si` across it, with its quill and a bright edge.
    void GmLeaf(Vector3 root, Vector3 ax, Vector3 si, float len, float wide, float lit, float a) {
      const int N = 7; Func<float, float> w = v => wide * Mathf.Pow(Mathf.Sin(MathX.Pi * Mathf.Clamp01(0.1f + 0.9f * Mathf.Pow(v, 0.8f))), 0.6f); Rgba lo = GmDeep.Mix(GmPale, 0.65f * lit), hi = GmMid.Mix(GmWhite, 0.85f * lit); float al = (0.42f + 0.42f * lit) * a;
      for (int i = 0; i < N; i++) { float v0 = i / (float)N, v1 = (i + 1f) / N; Vector3 p = root + ax * (len * v0), q = root + ax * (len * v1), s0 = si * w(v0), s1 = si * w(v1); Rgba c0 = lo.Mix(hi, v0), c1 = lo.Mix(hi, v1); GmQuad(p, q, q + s1, p + s0, c0.WithAlpha(al), c1.WithAlpha(al), c1.WithAlpha(al * 0.75f), c0.WithAlpha(al * 0.75f)); GmQuad(p, q, q - s1, p - s0, c0.WithAlpha(al * 0.7f), c1.WithAlpha(al * 0.7f), c1.WithAlpha(al * 0.35f), c0.WithAlpha(al * 0.35f)); }
      GmStreak(v => root + ax * (len * v) + si * w(v), 10, 1.5f, 0.6f, v => GmPale.Mix(GmWhite, lit).WithAlpha((0.7f + 0.3f * lit) * a)); GmStreak(v => root + ax * (len * 0.97f * v), 6, 1.1f, 0.3f, v => GmWhite.WithAlpha((0.45f + 0.55f * lit) * a));
    }
    static Vector3 GmWingAt(int s, float x, float z, float d, float beat) { float X = x * (1f - 0.32f * Mathf.Max(0f, beat)); return GmP(s * X / GmWide, d + beat * x * 0.75f, z); }
    /// Both wings: `open` 0 folded to 1 spread, `beat` -1 drawn back to 1 swept forward.
    void GmWings(float open, float beat, float lit, float a, bool prims) {
      float breathe = 0.05f * Mathf.Sin(gmT * 3.2f); int all = GmPrim + GmCov;
      for (int s = -1; s <= 1; s += 2) {
        for (int pass = 0; pass < 2; pass++) { bool cov = pass == 1; int n = cov ? GmCov : GmPrim; if (!cov && !prims) continue;
          for (int j = 0; j < n; j++) { Vector2 r, d; float len, wide; GmFeather(j, cov, open, breathe + 0.02f * Mathf.Sin(gmT * 9f + j), out r, out d, out len, out wide); float no = cov ? j : GmCov + j, l = Mathf.Clamp01(lit * all - no), dd = (cov ? -4f : 0f) - j * 0.5f;
            Vector3 root = GmWingAt(s, r.x, r.y, dd, beat), tip = GmWingAt(s, r.x + d.x * len, r.y + d.y * len, dd, beat), off = GmWingAt(s, r.x + d.y, r.y - d.x, dd, beat), ax = tip - root, si = (off - root).normalized * -1f; float L = ax.magnitude; if (L > 1f) GmLeaf(root, ax / L, si, L, wide, l, a); } }
        int ss = s; GmWind(v => { Vector2 q = GmArm(v, open); return GmWingAt(ss, q.x, q.y + 1.5f, -6f, beat); }, 14, 6f, 0.45f, GmPale, a);  // the arm along its top
        for (int m = 0; m < 3; m++) { float ph = Mathf.Repeat(gmPh * 0.5f + m / 3f, 1f); GmStreak(v => { Vector2 q = GmArm(Mathf.Clamp01(ph * 1.3f - 0.3f * (1f - v)), open); return GmWingAt(ss, q.x, q.y - 9f - 9f * m, -9f, beat); }, 10, 2f, 0.7f, v => GmWhite.WithAlpha(0.8f * a * Mathf.Sin(ph * MathX.Pi))); }
      }
      Vector3 h = GmP(0f, -6f, 42f); EfPuff(GmXY(h), h.z, 9f + 8f * lit, GmPale.WithAlpha((0.4f + 0.3f * lit) * a));
    }
    void GmWingsUp(float age, float a) {
      float open = GmO(age / 0.42f); open += 0.08f * Mathf.Sin(GmL(age, 0.25f, 0.6f) * MathX.Pi); GmWings(open, 0f, gmK, a, true);
      GmDust(GmXY(GmP(0f, 0f, 0f)), 40f, gmT, 0.7f, 3, 8, 0.2f * a);
      GmShots((i, t) => { float x = gmDot[i].x, top = 72f - 26f * Mathf.Pow(Mathf.Abs(x), 3f); return GmP(x * 0.92f, 3f, 12f + (top - 14f) * GmH(i) + 0.9f * Mathf.Sin(t * 19f + i)); }, 2.6f, 0.3f, i => 1f);
    }
    void GmWingsGo(V2 o, float face, float reach, float q0, int n) {
      float q = q0 + 0.05f, beat = q < 0.09f ? -0.6f * GmS(q, 0f, 0.09f) : Mathf.Lerp(-0.6f, 1.15f, GmO((q - 0.09f) / 0.16f)), a = 1f - GmL(q, 0.24f, 0.5f); GmWings(1.05f, beat, 1f, a, q < 0.15f); float half = Game.GaleConeHalf; const int N = 40;
      for (int i = 0; i < N; i++) { float u = ((i * 0.618f) % 1f) * 2f - 1f, go = 0.12f + 0.09f * GmH(i + 21), e = GmO((q - go) / (0.42f + 0.12f * GmH(i))); if (q < go) continue; float z0 = 14f + 46f * GmH(i + 2), fa = 1f - GmL(q, 0.5f, 0.86f); Vector3 s = GmP(u * 0.9f, 14f, z0); V2 to = o + V2.FromAngle(face + u * half * 0.96f) * (reach * (0.7f + 0.3f * GmH(i + 44))), way = (to - GmXY(s)).Normalized();
        Func<float, Vector3> at = x => GmV(V2.Lerp(GmXY(s), to, x), Mathf.Lerp(z0, 10f + 18f * GmH(i + 7), x)); Vector3 p = at(e), ax = new Vector3(way.X, way.Y, 0.02f).normalized; float roll = i + q * 9f * (GmH(i + 12) - 0.5f); V2 or = way.Orthogonal(); Vector3 si = new Vector3(or.X * Mathf.Cos(roll), or.Y * Mathf.Cos(roll), Mathf.Sin(roll)); GmStreak(v => at(Mathf.Max(0f, e - 0.32f * (1f - e * 0.6f) * (1f - v))), 10, 3.4f, 0.9f, v => GmPale.WithAlpha(0.55f * fa)); GmLeaf(p - ax * 16f, ax, si, 34f, 5.6f, 1f, fa); if (i < n && i % 2 == 0) GmShot(p + ax * 14f, p, 2f, 2.4f, fa); }
    }

    // ---- the hooks
    bool GmWall(Player p, float t) {
      if (gmLook == null || gmLook == "now") return false; if (p.GaleT <= 0f) return true; gwC = Game.GaleCentre(p); gmAim = p.GaleAim; gmSpan = Game.GaleSpan(p); gmT = t; float dt = Mathf.Clamp(t - gwLast, 0f, 0.05f); if (gwLast < 0f) dt = 0f; gwLast = t;
      if (p.GaleDots.Count == 0) { gmDot.Clear(); gmAt.Clear(); gmK = 0f; } for (int i = gmDot.Count; i < p.GaleDots.Count; i++) { float la, ra; Game.GaleDot(p, i, out la, out ra); gmDot.Add(new Vector2(la, ra)); gmAt.Add(t); }
      gmK += (Mathf.Clamp01(p.GaleDots.Count / (float)Game.GaleCapOf(p)) - gmK) * Mathf.Min(1f, dt * 8f); gmPh += dt * (1f + 1.4f * gmK); float age = Game.GaleTime - p.GaleT, a = Mathf.Clamp01(p.GaleT / 0.1f + 0.4f);
      GmMarks(p, GmO(age / 0.35f), a); EfBegin(GmXY(GmP(0f, 0f, 0f)), 20f); EfDown(); FanGradient(GmXY(GmP(0f, 0f, 0f)), 110f + 40f * gmK, GmMid.WithAlpha((0.13f + 0.17f * gmK) * a), GmMid.WithAlpha(0f), 28); EfUp();
      switch (gmLook) { case "twisters": GmTwisters(age, a); break; case "slipstream": GmSlip(age, a); break; case "eye": GmEye(age, a); break; case "wings": GmWingsUp(age, a); break; } EfEnd(); return true;
    }
    bool GmCatch(Effect fx) {
      if (gmLook == null || gmLook == "now") return false; float f = Mathf.Clamp01(fx.T / Mathf.Max(0.01f, fx.Dur)); Vector3 c = GmV(fx.Pos, PvShotLift); V2 s = V2.FromAngle(gmAim + MathX.Pi / 2f); float r = 4f + 15f * GmO(f);  // a ripple of wind opening where it struck, facing it
      for (int i = 0; i < 2; i++) { int k = i; GmStreak(v => { float an = v * 2.7f + k * MathX.Pi + f * 4f; return c + new Vector3(s.X * Mathf.Cos(an) * r, s.Y * Mathf.Cos(an) * r, Mathf.Sin(an) * r); }, 14, 2.4f, 0.6f, v => GmWhite.WithAlpha(0.95f * (1f - f))); } return true;
    }
    bool GmBlast(Effect fx) {
      if (gmLook == null || gmLook == "now") return false; V2 o = fx.Pos, far = fx.Pos2 - fx.Pos; float face = far.Angle, reach = far.Length, q = fx.T; gmT = gwLast + q; gmPh += Time.deltaTime * 2.6f; int n = Mathf.Min(60, (int)fx.Radius); EfDown(); float f = 1f - GmL(q, 0.05f, 0.7f); FanGradient(o, reach * GmO(q / 0.3f), GmPale.WithAlpha(0.34f * f), GmMid.WithAlpha(0.03f * f), 24, face - Game.GaleConeHalf, Game.GaleConeHalf * 2f); EfUp(); GmGust(o, face, reach, q, 0.6f);
      switch (gmLook) { case "twisters": GmTwistersGo(o, face, reach, q, n); break; case "slipstream": GmSlipGo(o, face, reach, q, n); break; case "eye": GmEyeGo(o, face, reach, q, n); break; case "wings": GmWingsGo(o, face, reach, q, n); break; } return true;
    }
  }
}
static partial class Shot {
  static bool GaleClip(string name, Action frame) {
    var env = Environment.GetEnvironmentVariable("GALEMOCK"); if (env == null) return false; var inv = System.Globalization.CultureInfo.InvariantCulture; Func<string, string, string> var_ = (k, no) => Environment.GetEnvironmentVariable(k) ?? no;
    var q = env.Split(','); ArenaApp.gmLook = q[0]; int every = q.Length > 1 ? int.Parse(q[1]) : 1, n = 0; const BindingFlags inst = BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance; var g = host.Game; g.Bot = false;
    g.Enemies.Clear(); g.Bullets.Clear(); g.Zones.Clear(); g.Orbs.Clear(); g.Coins.Clear(); g.Loots.Clear(); g.Patches.Clear(); g.Props.Clear(); g.Minions.Clear(); g.Effects.Clear(); g.RoomsUp = false; g.Layout = LayoutId.Open; g.LayoutAge = 5f; typeof(Game).GetField("rng", inst).SetValue(g, new System.Random(4));
    float turn = float.Parse(var_("GMAIM", "-82"), inv) * Mathf.Deg2Rad; V2 home = new V2(640f, 640f), aim = home + V2.FromAngle(turn) * 300f;
    foreach (var p in g.Players.Values) { p.Stats = new Stats(); p.AegisT = 0f; foreach (var sl in p.Slots) sl.Id = AbilityId.None; if (p != me) p.Pos = p.Disp = new V2(150f, 820f); }
    me.Kit = Kit.Elementalist; me.Role = Role.Dps; me.Def = Defs.Get(Role.Dps); me.Weapon = Defs.WeaponOf(WeaponId.WindClash); me.MaxHp = me.Hp = me.Def.Hp; me.Pos = me.Disp = home; me.Aim = turn; me.Slots[0].Id = AbilityId.GaleWall; me.Slots[0].Charges = 1; me.Slots[0].Timer = 0f; if (var_("GALECAP", "") == "1") me.MasteryXp[AbilityId.GaleWall] = 99999f;
    var spots = new[] { new V2(238f, -120f), new V2(285f, -52f), new V2(232f, 8f), new V2(292f, 70f), new V2(226f, 132f) }; var foes = new List<Enemy>(); var at = new List<V2>();
    foreach (var s in spots) { V2 w = home + s.Rotated(turn); var e = (Enemy)typeof(Game).GetMethod("SpawnEnemyAt", inst).Invoke(g, new object[] { EnemyType.Grunt, w, 0f, 0, false }); e.SpawnT = 0f; e.Spawning = false; e.Speed = 0f; e.Pos = e.Disp = w; e.Hp = e.MaxHp = 1e6f; foes.Add(e); at.Add(w); }
    var set = new Action<string, object>((k, v) => typeof(ArenaApp).GetField(k, f2).SetValue(app, v)); Input.mousePosition = new Vector3(-400f, 360f, 0f); float zoom = float.Parse(var_("GMZOOM", "2.0"), inv), cast = 0.4f, go = 3.5f, end = 4.7f; float from = float.Parse(var_("GMFROM", "0"), inv), to = float.Parse(var_("GMTO", "99"), inv); var steps = new List<string>(); var shoot = typeof(Game).GetMethod("SpawnBullet", inst); var rng = new System.Random(5); var camAt = home + V2.FromAngle(turn) * float.Parse(var_("GMAHEAD", "192"), inv);
    var stops = var_("GMAT", "").Split(',').Where(x => x != "").Select(x => (int)Mathf.Round(float.Parse(x, inv) * 60f)).ToList();  // GMAT=<s>,<s>: only those moments
    for (int i = -60; i < end * 60f && i <= to * 60f; i++) {
      float t = i / 60f; const float dt = 1f / 60f; int f = i; bool press = f == (int)(cast * 60f) || f == (int)(cast * 60f) + 1 || f == (int)(go * 60f) || f == (int)(go * 60f) + 1;
      foreach (int id in new List<int>(g.Enemies.Keys)) if (!foes.Contains(g.Enemies[id])) g.Enemies.Remove(id);
      for (int k = 0; k < foes.Count; k++) { var e = foes[k]; e.FireT = 99f; e.Hp = 1e6f; if (t < go) { e.Pos = at[k]; e.Ang = turn + MathX.Pi; } } g.State = MatchState.Fighting; me.InvulnT = 0f; me.Flash = 0f; me.Hp = me.MaxHp;
      if (f >= -10 && t < go - 1.05f && f % 12 < 2) for (int k = 0; k < (f % 12 == 0 ? 2 : 1); k++) { var e = foes[rng.Next(foes.Count)]; V2 hit = home + new V2(60f, (float)(rng.NextDouble() * 2 - 1) * 66f).Rotated(turn); shoot.Invoke(g, new object[] { Defs.SmallShot, e.Pos, (hit - e.Pos).Normalized() * 215f, 0f, 6f, 5f, 0, false, 0f }); }
      foreach (var c in others) c.Poll(); HostInput = () => new PlayerInput { AimAt = aim, Ability = press }; Step(host); g.Orbs.Clear(); g.Coins.Clear(); g.Loots.Clear(); me.Disp = me.Pos = home; foreach (var e in foes) e.Disp = e.Pos;
      Time.time += dt; Time.unscaledTime += dt; Time.deltaTime = Time.unscaledDeltaTime = dt; Time.frameCount++;
      set("camZoom", zoom); set("camFocus", camAt); set("tdLean", V2.Zero); set("aimLine", false); set("trauma", 0f); if (var_("REDUCED", "") != "") set("fxReduced", true); if (var_("GMFEEL", "") != "" && t >= go) Console.Error.WriteLine("{0:0.00} s: the camera is {1} px off", t, ((V2)typeof(ArenaApp).GetMethod("JoltNow", inst).Invoke(app, null)).Length);
      if (i >= 0 && t >= from - 1e-4f && (stops.Count > 0 ? stops.Contains(i) : i % every == 0)) { GpuRecord(name + "-" + n++.ToString("000"), true, frame); steps.Add(var_("GMLABEL", "") == "1" ? t.ToString("0.00", inv) + "  " + me.GaleDots.Count : ""); } else { Graphics.Card = (m, x, y, z) => { }; frame(); Graphics.Card = null; }
      GL.Tris.Clear(); GUI.Log.Clear();
    }
    File.WriteAllLines(name + ".steps", steps); Console.Error.WriteLine("{0} frames, charge {1}", n, me.GaleDots.Count); Environment.Exit(0); return true;
  }
}
