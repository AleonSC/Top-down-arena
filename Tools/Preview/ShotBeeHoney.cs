using System; using System.Collections.Generic; using Arena; using UnityEngine;
// The honey the Honeybee Staff's rework mockups are made of (ShotBeeMock.cs): drops, a crown, a spout, ropes, cracks, the ring where a move will land. Ported from the Gore Mortar's mockups. Nothing here is a mockup by itself.
namespace Arena {
  public partial class ArenaApp {
    static readonly Rgba QbHoney = new Rgba(1f, 0.62f, 0.07f), QbDeep = new Rgba(0.56f, 0.25f, 0.015f), QbLight = new Rgba(1f, 0.93f, 0.62f), QbGold = new Rgba(1f, 0.78f, 0.24f), QbAmber = new Rgba(0.86f, 0.46f, 0.04f), QbRim = new Rgba(1f, 0.84f, 0.4f, 0.8f), QbWax = new Rgba(1f, 0.86f, 0.5f);
    static Vector3 Qb(float x, float y, float z) => new Vector3(qbHome.X + x, qbHome.Y + y, Mathf.Max(0.4f, z));
    static Vector3 QbV(float x, float y, float z) => new Vector3(x, y, z);
    static Vector3 QbFly(Vector3 at, V2 by, float t, float t0, float high, float over = 0.55f) => at + new Vector3(by.X, by.Y, 0f) * RoOut(t, t0, t0 + over) + new Vector3(0f, 0f, high * Mathf.Sin(MathX.Pi * RoL(t, t0, t0 + over * 0.95f)));
    /// A solid thing at `at`, built round its own place (x ahead, y toward the camera, z up); below the floor is cut off.
    bool QbModel(int id, Vector3 at, float tall, Action build, float size = 1f, float alpha = 1f, Rgba? edge = null) {
      V2 o = RoXY(at); if (size < 0.03f || !PvModelBegin(o)) return false; MsBegin(o, 0f, size, edge ?? QbRim, tall); m3Rise = at.z; mAlpha = alpha; msGloss = 0.75f; build(); MsWhole(); MsEnd(930000 + id, 0f, 0); m3Bias = 0f; m3Rise = 0f; mAlpha = 1f; PvModelEnd(); PvFloor(); return true;
    }
    static Vector3 QbBall(int i, int n) { float z = 1f - 2f * (i + 0.5f) / n, r = Mathf.Sqrt(1f - z * z), a = i * 2.39996f; return new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, z); }
    void QbEgg(Vector3 c, float r, Rgba col, float flat = 1f) => MsBlob(c, Vector3.right, Vector3.up, Vector3.forward, r, r, r * flat, col);
    /// One smooth skin along a way (0-1), `rad` its half width there, closed at both ends.
    void QbTube(Func<float, Vector3> way, Func<float, float> rad, Rgba col, int rings = 9, int sides = 8) {
      int n = MsN(sides), k = 0; Vector3 was = (way(0.02f) - way(0f)).normalized, u = Vector3.Cross(was, Mathf.Abs(was.z) > 0.9f ? Vector3.right : Vector3.forward).normalized; MsRing(ref k, n, way(0f) - was * (rad(0f) * 0.6f), u, Vector3.Cross(was, u), 0.01f, -was, 1f);
      for (int i = 0; i < rings; i++) { float q = i / (rings - 1f); Vector3 ax = (way(Mathf.Min(1f, q + 0.02f)) - way(Mathf.Max(0f, q - 0.02f))).normalized; u = (u - ax * Vector3.Dot(u, ax)).normalized; MsRing(ref k, n, way(q), u, Vector3.Cross(ax, u), Mathf.Max(0.02f, rad(q)), ax, 0f); }
      MsSkin(k, n, col, way(0.5f));
    }
    /// Drops thrown out of `at` at t0: up and out, falling, each leaving a stain where it lands.
    void QbSpray(Vector3 at, float out0, float up, float age, int n, int seed, V2 way, float size = 1f, float life = 99f) {
      if (age < 0f || age > 2.2f) return; const float g = 520f;
      for (int i = 0; i < n; i++) {
        float a = RoH(i + seed) * MathX.Tau, sp = out0 * (0.25f + 0.85f * RoH(i + seed + 31)), vz = up * (0.35f + 0.75f * RoH(i + seed + 57)), s = size * (1.6f + 3f * RoH(i + seed + 83)); V2 d = V2.FromAngle(a) * sp + way * (0.5f + 0.7f * RoH(i + seed + 11));
        float land = (vz + Mathf.Sqrt(vz * vz + 2f * g * Mathf.Max(0f, at.z))) / g; if (age < land) { Vector3 v = new Vector3(d.X, d.Y, vz - g * age), p = at + new Vector3(d.X, d.Y, vz - 0.5f * g * age) * age; Vector3 tail = v * 0.034f; if (tail.magnitude > s * 4f) tail = tail.normalized * (s * 4f); EfStick(p, p - tail, s * 1.7f, s * 0.4f, QbHoney, QbDeep); if (s > 1.9f) EfBall(RoXY(p), p.z, s * 0.95f, QbHoney, 7); EfStick(p + QbV(-0.3f * s, 0f, 0.5f * s), p + QbV(-0.3f * s, 0f, 0.5f * s) - tail * 0.3f, s * 0.55f, 0.3f, QbLight, QbLight); }
        else { float k = age - land; V2 f = RoXY(at) + d * land; if (k < 0.14f) { float u = k / 0.14f; for (int j = -1; j <= 1; j += 2) EfStick(Ro(f, 1f), Ro(f + new V2(j * 5f * s * 0.5f * u, 0f), 4f * s * u * (1.6f - u)), s * 0.8f * (1f - u), 0.3f, QbHoney, QbHoney); } QbStains.Add(new Vector4(f.X, f.Y, s * 1.5f, Mathf.Clamp01(1.6f - k * 0.9f))); }
      }
    }
    static readonly List<Vector4> QbStains = new List<Vector4>();
    /// What the drops left, all at once, on the floor.
    void QbFloor() {
      if (QbStains.Count == 0) return; EfBegin(qbHome + new V2(160f, 0f)); EfDown(); foreach (var q in QbStains) { float a = Mathf.Min(1f, q.w); Ellipse(new V2(q.x, q.y), q.z * 1.25f, q.z * 0.95f, q.x, QbDeep.Mix(QbHoney, 0.35f * a).WithAlpha(0.85f * a), 10); Circle(new V2(q.x + q.z * 1.6f * Mathf.Cos(q.x * 3f), q.y + q.z * 1.3f * Mathf.Sin(q.x * 3f)), q.z * 0.35f, QbDeep.Mix(QbHoney, 0.35f).WithAlpha(0.8f * a), 6); } EfUp(); EfEnd(); QbStains.Clear();
    }
    void QbMist(Vector3 at, float r, float age, int n, int seed, float life = 0.6f) { if (age < 0f || age > life) return; float k = age / life; for (int i = 0; i < n; i++) { V2 d = V2.FromAngle(RoH(i + seed) * MathX.Tau); float far = r * (0.3f + 0.75f * RoH(i + seed + 20)) * RoOut(k, 0f, 1f); EfPuff(new V2(at.x + d.X * far, at.y + d.Y * far), at.z + 4f + 30f * RoH(i + seed + 40) * k, r * (0.2f + 0.26f * k), new Rgba(1f, 0.78f, 0.3f, 0.3f * (1f - k))); } }
    void QbCrown(V2 c, float R, float age, int seed, float high = 1f) {
      if (age < 0f || age > 2.2f) return; V2 at = qbHome + c; float k = RoL(age, 0f, 0.46f), e = RoOut(age, 0f, 0.3f), f = 1f - RoL(age, 0.5f, 1.9f);
      EfBegin(at); EfDown(); for (int i = 0; i < 26; i++) { V2 d = V2.FromAngle((i + 0.7f * RoH(i + seed)) * MathX.Tau / 26f), w = d.Orthogonal(); float r0 = R * 0.3f, r1 = R * (0.62f + 0.62f * RoH(i + seed + 9)) * e, wide = R * (0.035f + 0.05f * RoH(i + seed + 19)); if (r1 > r0) { var col = QbDeep.Mix(QbHoney, 0.5f).WithAlpha(0.9f * f); Quad(at + d * r0 + w * wide, at + d * r1 + w * (wide * 0.5f), at + d * r1 - w * (wide * 0.5f), at + d * r0 - w * wide, col); Circle(at + d * r1, wide * 1.3f, col, 8); } }
      if (k < 1f) { FanGradient(at, R * (0.5f + 0.6f * e), QbLight.WithAlpha(0.6f * (1f - k)), QbHoney.WithAlpha(0f), 40); Arc(at, R * 1.15f * e, 4f * (1f - k) + 0.5f, QbLight.WithAlpha(0.6f * (1f - k)), 56); } EfUp();
      if (k < 1f) {
        // a torn sheet, its folds dark and its lips wet, each tip pulled out into a strand that lets its drop go
        const int n = 54; float rise = Mathf.Sin(MathX.Pi * Mathf.Pow(k, 0.55f)), r = R * (0.3f + 0.4f * e), thin = 1f - RoL(k, 0.6f, 1f);
        Func<int, float> tall = j => { float a = j * MathX.Tau / n, tear = 0.5f + 0.5f * Mathf.Cos(a * 11f + seed + 1.3f * Mathf.Sin(a * 2f + seed)); return R * 0.5f * high * rise * (0.26f + 0.92f * tear * tear * tear * (0.65f + 0.5f * RoH(j / 6 + seed))) * (0.8f - 0.3f * Mathf.Sin(a)); };
        for (int i = 0; i < n; i++) {
          int j = (i + 1) % n; V2 d0 = V2.FromAngle(i * MathX.Tau / n), d1 = V2.FromAngle(j * MathX.Tau / n); float h0 = tall(i), h1 = tall(j), l0 = 0.25f + 0.5f * k; Vector3 f0 = Ro(at + d0 * r, 0.5f), f1 = Ro(at + d1 * r, 0.5f), m0 = Ro(at + d0 * (r + h0 * l0 * 0.35f), h0 * 0.55f), m1 = Ro(at + d1 * (r + h1 * l0 * 0.35f), h1 * 0.55f), t0 = Ro(at + d0 * (r + h0 * l0 * 1.1f), h0), t1 = Ro(at + d1 * (r + h1 * l0 * 1.1f), h1);
          float al = 0.97f * (1f - RoL(k, 0.8f, 1f)); EfSliceAt(RoXY((f0 + f1) * 0.5f)); Func<int, float, Color> ink = (q, up) => { float fold = 0.5f + 0.5f * Mathf.Sin(q * MathX.Tau * 15f / n + seed); return EfInk(QbDeep.Mix(QbHoney, Mathf.Clamp01(0.12f + 0.55f * up + 0.35f * fold)).Mix(QbLight, up > 0.9f ? 0.25f * fold : 0f).WithAlpha(al)); };
          EfQuadCam(EfCam(f0), EfCam(f1), EfCam(m1), EfCam(m0), ink(i, 0f), ink(j, 0f), ink(j, 0.5f), ink(i, 0.5f)); EfQuadCam(EfCam(m0), EfCam(m1), EfCam(t1), EfCam(t0), ink(i, 0.5f), ink(j, 0.5f), ink(j, 1f), ink(i, 1f));
          int w = (i + n - 1) % n; if (h0 >= tall(w) && h0 > h1 && h0 > R * 0.12f) { Vector3 o = new Vector3(d0.X, d0.Y, 1.5f - 1.6f * k).normalized, tip = t0 + o * (h0 * (0.25f + 0.5f * k)); EfStick(t0 - o * (h0 * 0.28f), t0 + o * (h0 * 0.1f), R * 0.1f * thin, R * 0.05f * thin, QbHoney.WithAlpha(al), QbHoney.WithAlpha(al)); EfStick(t0, tip, R * 0.075f * thin, R * 0.036f, QbHoney.WithAlpha(al), QbHoney.WithAlpha(al)); tip += o * (h0 * 0.35f * k); EfBall(RoXY(tip), tip.z, R * 0.05f, QbHoney, 12); EfBall(RoXY(tip) - new V2(R * 0.012f, 0f), tip.z + R * 0.018f, R * 0.018f, QbLight, 7); EfStick(t0 - o * (h0 * 0.2f) + QbV(-1f, 0f, 0.6f), t0 + QbV(-1f, 0f, 0.6f), R * 0.016f, 0.3f, QbLight.WithAlpha(0.8f * al), QbLight.WithAlpha(0.5f * al)); }
        }
      }
      EfEnd(); QbMist(Ro(at, 4f), R, age, 12, seed + 300, 0.7f); QbSpray(Ro(at, 6f), R * 2.1f, 250f * Mathf.Sqrt(high), age, 34, seed + 100, V2.Zero, Mathf.Clamp(R / 80f, 0.7f, 1.25f));
    }
    void QbMark(V2 c, float R, float k) { if (k <= 0f) return; V2 at = qbHome + c; EfBegin(at); EfDown(); for (int i = 0; i < 40; i += 2) { float a0 = i * MathX.Tau / 40f + qbT * 0.5f, a1 = (i + 1.2f) * MathX.Tau / 40f + qbT * 0.5f; Line(at + V2.FromAngle(a0) * R, at + V2.FromAngle(a1) * R, 2.4f, QbRim.WithAlpha(0.75f * k)); } FanGradient(at, R, QbHoney.WithAlpha(0.03f * k), QbHoney.WithAlpha(0.2f * k), 36); EfUp(); EfEnd(); }
    void QbRope(Vector3 a, Vector3 b, float w, float arch, float al, int seed, float run = 2.4f) { Vector3 q = a; const int n = 12; for (int i = 1; i <= n; i++) { float u = i / (float)n; Vector3 p = Vector3.Lerp(a, b, u) + QbV(0f, 2.4f * Mathf.Sin(qbT * 13f + u * 8f + seed), arch * 4f * u * (1f - u) + 1.6f * Mathf.Sin(qbT * 17f + u * 11f + seed)); float fat = w * (1f + 0.55f * Mathf.Max(0f, Mathf.Sin(u * 12f - qbT * run * 6f + seed))); EfStick(q, p, fat * 1.5f, fat * 1.5f, QbDeep.WithAlpha(al), QbDeep.WithAlpha(al)); EfStick(q, p, fat, fat, QbHoney.WithAlpha(al), QbHoney.WithAlpha(al)); EfStick(q + QbV(0f, 0f, fat * 0.25f), p + QbV(0f, 0f, fat * 0.25f), fat * 0.25f, fat * 0.25f, QbLight.WithAlpha(0.8f * al), QbLight.WithAlpha(0.8f * al)); q = p; } }
    void QbSpout(int id, V2 c, float R, float h, int seed) {
      if (h < 3f) return; float t = qbT; const int n = 13; Func<int, float, Vector3> way = (j, u) => { float a = j * 2.39996f + seed, far = R * (0.16f + 0.34f * RoH(j + seed)), hi = h * (0.5f + 0.55f * RoH(j + seed + 7)) * (j < 4 ? 1.12f : 0.84f), fling = R * (j < 4 ? 0.5f : 1.15f) * (0.6f + 0.7f * RoH(j + seed + 3)), tw = a + 0.9f * u + 0.16f * Mathf.Sin(u * 7f - t * 21f + j); float r = far * (1f - 0.4f * u) + fling * u * u; return QbV(Mathf.Cos(tw) * r, Mathf.Sin(tw) * r, hi * (1.5f * u - 0.5f * u * u * u) - 4f); };
      QbModel(id, Qb(c.X, c.Y, 0.4f), Mathf.Max(40f, h), () => { for (int j = 0; j < n; j++) { int q = j; float w = R * (j < 4 ? 0.25f : 0.17f); QbTube(u => way(q, u), u => w * Mathf.Pow(1f - u, 0.75f) * (1f + 0.22f * Mathf.Sin(u * 17f - t * 30f + q)), j % 3 == 0 ? QbHoney : j % 3 == 1 ? QbDeep.Mix(QbHoney, 0.55f) : QbGold, 11, 8); } });
      for (int j = 0; j < n; j++) for (int i = 0; i < 3; i++) { Vector3 v = way(j, 1f), o = (v - way(j, 0.9f)).normalized; float ph = MathX.Fmod(t * 5f + RoH(j + i * 9), 1f); Vector3 p = v + o * (4f + 26f * (ph + i) / 3f) - QbV(0f, 0f, 9f * ph * ph); p = new Vector3(qbHome.X + c.X + p.x, qbHome.Y + c.Y + p.y, Mathf.Max(1f, p.z)); EfBall(RoXY(p), p.z, (2.7f - 0.6f * i) * (1f - 0.4f * ph), QbHoney, 8); }
    }
    static float QbUp(float age, float rise, float hold, float fall) => age < 0f ? 0f : age < rise ? RoOut(age, 0f, rise) : 1f - RoS(age, rise + hold, rise + hold + fall);
    void QbDust(Vector3 at, float r, float age) { if (age < 0f || age > 0.35f) return; float k = age / 0.35f; for (int i = 0; i < 5; i++) { V2 d = V2.FromAngle(i * 1.257f + at.x); EfPuff(RoXY(at) + d * (r * RoOut(k, 0f, 1f)), 4f + 5f * k, r * (0.3f + 0.2f * k), new Rgba(0.6f, 0.42f, 0.38f, 0.4f * (1f - k))); } }
    void QbPulse(V2 c, float R, float age) {
      if (age < 0f || age > 0.3f) return; float k = age / 0.3f, r = R * (1f - 0.8f * k); V2 at = qbHome + c; EfWave(at, r + 4f, 15f * Mathf.Sin(MathX.Pi * k) + 1.5f, QbDeep.Mix(QbHoney, 0.75f).WithAlpha(0.8f * (1f - k * 0.5f)), 48, 0f, MathX.Tau, -0.5f);
      EfBegin(at); EfDown(); for (int i = 0; i < 30; i++) { V2 d = V2.FromAngle((i + 0.6f * RoH(i)) * MathX.Tau / 30f); float a = r * (0.9f + 0.3f * RoH(i + 40)), b = a + R * (0.14f + 0.3f * RoH(i + 80)) * (1f - k); Line(at + d * a, at + d * b, 2f + 2.6f * RoH(i + 20), QbHoney.Mix(QbLight, 0.3f).WithAlpha(0.85f * (1f - k))); } EfUp(); EfEnd();
    }
    /// Comb pressed into the floor by a blow: cells of light running out from its middle, honey left in some.
    void QbCracks(V2 c, float R, float age) {
      if (age < 0f) return; float f = 1f - RoL(age, 0.55f, 1.2f); if (f <= 0f) return; V2 at = qbHome + c; EfBegin(at); EfDown(); const float cell = 15f;
      for (int q = -6; q <= 6; q++) for (int r = -6; r <= 6; r++) { V2 o = new V2(cell * 1.5f * q, cell * 1.732f * (r + q * 0.5f)); float d = o.Length; if (d > R) continue; float on = RoL(age, 0.16f * d / R, 0.16f * d / R + 0.07f), hot = Mathf.Exp(-Mathf.Max(0f, age - 0.16f * d / R) * 6f); if (on <= 0f) continue; if (RoH(q * 13 + r * 7 + 90) > 0.45f) Polygon(at + o, cell * 0.86f * on, 6, 0f, QbDeep.Mix(QbHoney, 0.45f + 0.5f * hot).WithAlpha(0.6f * f)); HexOutline(at + o, cell * 0.94f * on, 1.6f + 1.8f * hot, QbHoney.Mix(QbLight, 0.35f + 0.6f * hot).WithAlpha((0.5f + 0.5f * hot) * f * (1f - 0.5f * d / R))); }
      EfUp(); EfEnd();
    }
  }
}
