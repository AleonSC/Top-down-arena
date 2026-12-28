using System; using System.Collections.Generic; using System.IO; using System.Linq; using System.Reflection; using Arena; using UnityEngine;
// Mockups for the Fireball rework (Docs/FireballThrow.md): looks the game doesn't have yet, drawn with its real 3D draw code and shown by ballmock.sh.
//   BALLMOCK=<look>:<element>[,<every>] (GPU=1 VIEW=3d). Looks: comet, orbit, beast (the primary: four taps, then a full charge),
//   reach, swing, cursor (the Alt's throw: the indicator, the lob, the blast). Elements: 0 fire, 1 water, 2 earth.
// Everything follows from the clip's own clock, so a frame is the same every time. The game has none of this: ballmock.sh compiles a copy of WorldRenderer.cs that calls DrawBallMock.
namespace Arena {
  public partial class ArenaApp {
    public static string bkLook; public static int bkKind; public static float bkT; public static V2 bkHome;
    public const float BkR = 70f, BkMin = 90f, BkMax = 380f, BkFlight = 0.55f;          // the throw: blast, distances, time in the air
    public static readonly float[] BkTaps = { 0.15f, 0.4f, 0.65f, 0.9f }; public const float BkHold0 = 1.25f, BkHold1 = 2.25f, BkLife = 0.62f, BkEnd = 3.5f;
    public static float BkLet => bkLook == "reach" ? 1.05f : bkLook == "swing" ? 1.6f : 1.5f;   // when Alt is let go
    static readonly V2 BkSpot = new V2(270f, 12f);
    Rgba BkCore => bkKind == 0 ? new Rgba(1f, 0.97f, 0.82f) : bkKind == 1 ? new Rgba(0.93f, 0.99f, 1f) : new Rgba(1f, 0.85f, 0.5f);
    Rgba BkHot => bkKind == 0 ? new Rgba(1f, 0.8f, 0.32f) : bkKind == 1 ? new Rgba(0.5f, 0.86f, 1f) : new Rgba(1f, 0.62f, 0.24f);
    Rgba BkMid => bkKind == 0 ? new Rgba(1f, 0.5f, 0.12f) : bkKind == 1 ? new Rgba(0.2f, 0.6f, 0.98f) : new Rgba(0.72f, 0.5f, 0.3f);
    Rgba BkEdge => bkKind == 0 ? new Rgba(0.95f, 0.2f, 0.06f) : bkKind == 1 ? new Rgba(0.1f, 0.33f, 0.85f) : new Rgba(0.42f, 0.29f, 0.17f);
    static float BkH(int i) => Hash01(i * 7 + 3);
    static float BkOut(float x) { x = Mathf.Clamp01(x); return 1f - (1f - x) * (1f - x) * (1f - x); }
    static Vector3 Bk3(V2 p, float z) => new Vector3(p.X, p.Y, Mathf.Max(0.5f, z));
    static V2 BkXY(Vector3 v) => new V2(v.x, v.y);

    void BkBallAt(Vector3 p, float r, Rgba c) => EfBall(BkXY(p), p.z, r, c, 14);
    void BkPuff(Vector3 p, float r, Rgba c) => EfPuff(BkXY(p), p.z, r, c);

    /// A ribbon through points, wide and hot at its head (0), gone at its tail.
    void BkRibbon(Func<float, Vector3> at, int n, float w, Rgba head, Rgba tail, float a = 1f) {
      Vector3 p = at(0f);
      for (int i = 1; i <= n; i++) {
        float u0 = (i - 1f) / n, u1 = i / (float)n; Vector3 q = at(u1);
        EfStick(p, q, w * (1f - u0) + 0.4f, w * (1f - u1) + 0.4f, head.Mix(tail, u0).WithAlpha(a * (1f - u0 * u0)), head.Mix(tail, u1).WithAlpha(a * (1f - u1 * u1)));
        p = q;
      }
    }

    static readonly int[] BkIco = { 0,11,5, 0,5,1, 0,1,7, 0,7,10, 0,10,11, 1,5,9, 5,11,4, 11,10,2, 10,7,6, 7,1,8, 3,9,4, 3,4,2, 3,2,6, 3,6,8, 3,8,9, 4,9,5, 2,4,11, 6,2,10, 8,6,7, 9,8,1 };
    /// A tumbling rock: twenty uneven faces, some of its edges molten (`hot` 0-1).
    void BkRock(Vector3 c, float r, V2 dir, float spin, float hot, int seed) {
      const float g = 0.5257f, h = 0.8507f; var v = new Vector3[] { new Vector3(-g, h, 0), new Vector3(g, h, 0), new Vector3(-g, -h, 0), new Vector3(g, -h, 0), new Vector3(0, -g, h), new Vector3(0, g, h), new Vector3(0, -g, -h), new Vector3(0, g, -h), new Vector3(h, 0, -g), new Vector3(h, 0, g), new Vector3(-h, 0, -g), new Vector3(-h, 0, g) };
      float cs = Mathf.Cos(spin), sn = Mathf.Sin(spin); V2 side = dir.Orthogonal();
      for (int i = 0; i < 12; i++) {  // turned about the way across, as something rolling along `dir`
        Vector3 q = v[i] * (r * (0.86f + 0.3f * BkH(seed * 13 + i))); float f = q.x * cs + q.z * sn, z = -q.x * sn + q.z * cs;
        v[i] = c + new Vector3(dir.X * f + side.X * q.y, dir.Y * f + side.Y * q.y, z);
      }
      EfSolidAt(BkXY(c));
      for (int i = 0; i < 60; i += 3) EfFacet(v[BkIco[i]], v[BkIco[i + 1]], v[BkIco[i + 2]], c, new Rgba(0.6f, 0.43f, 0.27f).Mix(new Rgba(0.42f, 0.29f, 0.17f), BkH(seed + i)), 0.35f);
      EfSolidDone();
      if (hot > 0.02f) for (int i = 0; i < 60; i += 6) {
        Vector3 a = v[BkIco[i]], b = v[BkIco[i + 1]], m = (a + b) * 0.5f - c; if (Vector3.Dot(m, -pvFwd) < r * 0.15f) continue;
        EfStick(a, b, r * 0.13f, r * 0.13f, new Rgba(1f, 0.55f, 0.16f, hot), new Rgba(1f, 0.82f, 0.4f, hot));
      }
    }

    /// The element's ball itself.
    void BkOrb(Vector3 p, float r, V2 dir, float t, float charge, int seed) {
      Circle(BkXY(p), r * 0.9f, new Rgba(0f, 0f, 0f, 0.3f), 14);
      if (bkKind == 2) { BkPuff(p, r * 1.7f, BkHot.WithAlpha(0.22f * charge)); BkRock(p, r, dir, t * 9f + seed, 0.25f + 0.75f * charge, seed); return; }
      if (bkKind == 1) {
        BkPuff(p, r * 1.7f, BkMid.WithAlpha(0.3f)); float w = 1f + 0.07f * Mathf.Sin(t * 19f + seed);
        BkBallAt(p, r * w, BkMid); BkBallAt(p + pvUp * (r * 0.2f), r * 0.66f * w, BkHot.WithAlpha(0.75f));
        for (int i = 0; i < 3; i++) { float a = t * 7f + i * 2.09f + seed; Vector3 o = pvRight * Mathf.Cos(a) + pvUp * Mathf.Sin(a), o2 = pvRight * Mathf.Cos(a + 0.8f) + pvUp * Mathf.Sin(a + 0.8f); EfStick(p + o * (r * 0.78f), p + o2 * (r * 0.7f), r * 0.16f, 0.5f, BkCore.WithAlpha(0.8f), BkCore.WithAlpha(0.1f)); }
        BkBallAt(p + pvUp * (r * 0.45f) - pvRight * (r * 0.4f), r * 0.2f, BkCore); return;
      }
      BkPuff(p, r * (1.9f + 0.15f * Mathf.Sin(t * 31f + seed)), BkEdge.WithAlpha(0.5f)); BkPuff(p, r * 1.3f, BkMid.WithAlpha(0.95f)); BkPuff(p, r * 0.95f, BkHot); BkPuff(p, r * 0.55f, BkCore);
      for (int i = 0; i < 7; i++) {  // tongues licking off it
        float a = i * 0.9f + t * 5f + seed, l = r * (0.7f + 0.5f * Mathf.Sin(t * 21f + i * 2.4f)); Vector3 o = pvRight * Mathf.Cos(a) + pvUp * Mathf.Sin(a), back = new Vector3(-dir.X, -dir.Y, 0.3f) * l;
        EfStick(p + o * (r * 0.7f), p + o * (r * 1.05f) + back, r * 0.42f, 0.5f, BkHot.WithAlpha(0.5f), BkEdge.WithAlpha(0f));
      }
    }

    /// Bits shed behind something flying: embers, drops or grit.
    void BkShed(Vector3 p, V2 dir, float r, float len, float t, int n, int seed) {
      for (int i = 0; i < n; i++) {
        float u = MathX.Fmod(BkH(seed + i * 5) + t * (1.6f + BkH(i)), 1f); V2 s = dir.Orthogonal() * ((BkH(seed + i * 3) - 0.5f) * 2f * r * (0.6f + 1.2f * u)); Vector3 at = Bk3(BkXY(p) - dir * (r * 0.6f + len * u) + s, p.z + (BkH(i + seed) - 0.4f) * r * 1.4f + (bkKind == 0 ? 16f * u : -14f * u * u));
        BkBallAt(at, (bkKind == 2 ? 2.4f : 1.7f) * (1f - u * 0.7f), (bkKind == 2 ? BkMid : BkHot.Mix(BkMid, u)).WithAlpha(1f - u * 0.6f));
      }
    }

    /// A hoop standing across the way `dir` points.
    void BkHoop(Vector3 c, V2 dir, float r, float w, Rgba col) {
      V2 s = dir.Orthogonal(); Vector3 p = c + new Vector3(s.X, s.Y, 0f) * r;
      for (int i = 1; i <= 20; i++) { float a = MathX.Tau * i / 20f; Vector3 q = c + new Vector3(s.X, s.Y, 0f) * (Mathf.Cos(a) * r) + new Vector3(0f, 0f, Mathf.Sin(a) * r); if (q.z > 0.5f || p.z > 0.5f) EfStick(p, q, w, w, col, col); p = q; }
    }

    // --- The three primaries ---
    V2 BkAim(int i) => V2.FromAngle(i == 4 ? 0.04f : new[] { -0.17f, 0.1f, -0.05f, 0.2f }[i]);
    Vector3 BkMuzzle(V2 dir, float r) => Bk3(bkHome + dir * (18f + r), 20f);

    /// The comet: two strands twine round its tail, wider and longer with the charge; a full one drops hoops behind it.
    void BkComet(Vector3 p, V2 dir, float r, float t, float charge, float flown, int seed) {
      float len = Mathf.Min(flown, r * 8f); V2 s = dir.Orthogonal(); int strands = charge > 0.5f ? 3 : 2;
      if (len > 3f) {
        BkRibbon(u => p - new Vector3(dir.X, dir.Y, 0f) * (len * 0.8f * u) + new Vector3(0f, 0f, Mathf.Sin(t * 16f - u * 7f) * r * 0.15f), 10, r * 1.7f, BkMid, BkEdge, 0.75f);
        BkRibbon(u => p - new Vector3(dir.X, dir.Y, 0f) * (len * 0.5f * u), 6, r * 0.9f, BkCore, BkHot, 0.8f);
        for (int k = 0; k < strands; k++) { float a0 = t * 18f + k * MathX.Tau / strands;
          BkRibbon(u => { float a = a0 - u * 9f, w = r * (0.95f + 0.5f * u); return p - new Vector3(dir.X, dir.Y, 0f) * (len * u) + new Vector3(s.X, s.Y, 0f) * (Mathf.Cos(a) * w) + new Vector3(0f, 0f, Mathf.Sin(a) * w); }, 22, r * 0.34f, BkCore, BkHot, 0.95f); }
      }
      BkOrb(p, r, dir, t, charge, seed); BkShed(p, dir, r, len, t, (int)(6 + 16 * charge), seed);
    }

    /// The beast: a phoenix, a water serpent, a stone bull. `k` how far it has unfolded.
    void BkBeast(Vector3 p, V2 dir, float r, float t, float charge, float k, int seed) {
      Vector3 d = new Vector3(dir.X, dir.Y, 0f), s = new Vector3(-dir.Y, dir.X, 0f), up = new Vector3(0f, 0f, 1f);
      Circle(BkXY(p), r * (1f + k), new Rgba(0f, 0f, 0f, 0.28f), 16);
      if (bkKind == 0) {
        float flap = Mathf.Sin(t * 15f + seed); BkPuff(p, r * 2.6f, BkEdge.WithAlpha(0.35f));
        for (int j = -1; j <= 1; j++) BkRibbon(u => p - d * (r * 4.2f * k * u) + s * (j * r * 0.9f * u + Mathf.Sin(t * 12f - u * 5f + j) * r * 0.35f * u) + up * (Mathf.Sin(t * 9f - u * 4f) * r * 0.3f * u), 9, r * 0.7f, BkHot, BkEdge, 0.95f);
        for (int side = -1; side <= 1; side += 2) {
          Func<float, Vector3> bone = u => p + d * (r * (0.5f * Mathf.Sin(u * 2.4f) - 0.7f * u * u)) + s * (side * r * 3.1f * u * k) + up * (r * k * (0.5f * Mathf.Sin(u * MathX.Pi) + flap * 1.7f * u * u));
          for (int f = 0; f < 9; f++) { float u = 0.12f + 0.88f * f / 8f; Vector3 a = bone(u), b = a - d * (r * k * (2.1f - 0.9f * u)) + s * (side * r * 0.75f * u * k) - up * (flap * r * 0.5f * u); EfStick(a, b, r * 0.62f, r * 0.08f, BkHot.WithAlpha(0.95f), BkEdge.WithAlpha(0.35f)); EfStick(a, Vector3.Lerp(a, b, 0.5f), r * 0.26f, 0.6f, BkCore, BkHot.WithAlpha(0.4f)); }
          Vector3 q = bone(0f); for (int f = 1; f <= 7; f++) { Vector3 n = bone(f / 7f); EfStick(q, n, r * 0.42f, r * 0.34f, BkCore, BkHot); q = n; }
        }
        EfStick(p - d * r, p + d * (r * 0.7f), r * 0.7f, r * 1.05f, BkMid, BkHot); BkBallAt(p, r * 0.66f, BkHot);
        Vector3 head = p + d * (r * 1.45f) + up * (r * 0.4f); EfStick(p + d * (r * 0.3f), head, r * 0.75f, r * 0.55f, BkHot, BkHot); BkBallAt(head, r * 0.42f, BkCore); EfStick(head, head + d * (r * 0.85f) - up * (r * 0.12f), r * 0.36f, 0.5f, new Rgba(1f, 0.62f, 0.15f), new Rgba(1f, 0.4f, 0.1f));
        for (int j = 0; j < 3; j++) EfStick(head, head - d * (r * 0.75f) + up * (r * (0.35f + 0.3f * j)), r * 0.2f, 0.4f, BkHot, BkEdge.WithAlpha(0.3f));
      } else if (bkKind == 1) {
        const int n = 20; Func<int, Vector3> at = i => p - d * (r * 0.36f * i * k) + s * (Mathf.Sin(t * 11f - i * 0.55f) * r * 0.95f * k * Mathf.Min(1f, i / 6f)) + up * (Mathf.Sin(t * 8f - i * 0.4f) * r * 0.5f * k);
        for (int i = n; i >= 1; i--) { float u = i / (float)n, w = r * (0.82f - 0.68f * u); Vector3 a = at(i); a.z = Mathf.Max(a.z, w); EfStick(a, at(i - 1), w * 2f, w * 2f, BkMid.Mix(BkEdge, u), BkMid.Mix(BkEdge, u)); BkBallAt(a, w, BkMid.Mix(BkEdge, u * 0.8f)); if (i % 2 == 0 && i < 17) EfStick(a + up * (w * 0.7f), a + up * (w * 2.1f) - d * (w * 0.9f), w * 0.8f, 0.5f, BkHot, BkCore.WithAlpha(0.6f)); }
        Vector3 h = p + d * (r * 0.35f) + up * (r * 0.25f); BkPuff(h, r * 1.6f, BkMid.WithAlpha(0.3f)); BkBallAt(h, r * 0.95f, BkMid); EfStick(h, h + d * (r * 1.35f) - up * (r * 0.1f), r * 1.2f, r * 0.6f, BkMid, BkHot); BkBallAt(h + d * (r * 1.3f), r * 0.32f, BkHot);
        for (int j = -1; j <= 1; j += 2) { EfStick(h + s * (j * r * 0.45f) + up * (r * 0.5f), h - d * (r * 1.3f) + s * (j * r * 1.0f) + up * (r * 1.2f), r * 0.3f, 0.5f, BkCore, BkHot); BkRibbon(u => h + d * (r * (1.3f - 2.2f * u)) + s * (j * r * (0.35f + 1.1f * u + 0.2f * Mathf.Sin(t * 13f - u * 5f))) , 7, r * 0.16f, BkCore, BkHot); BkBallAt(h + d * (r * 0.5f) + s * (j * r * 0.5f) + up * (r * 0.5f), r * 0.17f, new Rgba(1f, 1f, 0.75f)); }
      } else {
        float gal = Mathf.Sin(t * 20f + seed); Vector3 b = p + up * (r * 0.25f + Mathf.Abs(gal) * r * 0.3f);
        for (int f = -1; f <= 1; f += 2) for (int j = -1; j <= 1; j += 2) { float sw = Mathf.Sin(t * 20f + (f > 0 ? 0f : 2.2f) + j * 0.4f); Vector3 hip = b + d * (f * r * 0.85f) + s * (j * r * 0.5f) - up * (r * 0.3f); Vector3 foot = hip + d * (sw * r * 0.8f * k); foot.z = 1f + Mathf.Max(0f, Mathf.Cos(t * 20f + f)) * r * 0.25f; EfStick(hip, foot, r * 0.5f, r * 0.38f, BkMid, BkEdge); }
        BkRock(b - d * (r * 0.75f * k), r * 0.85f, dir, 0.4f + gal * 0.1f, 0.4f + 0.6f * charge, seed + 5); BkRock(b + d * (r * 0.35f) + up * (r * 0.2f), r * 1.05f, dir, 1.1f + gal * 0.1f, 0.4f + 0.6f * charge, seed);
        Vector3 h = b + d * (r * 1.4f) + up * (r * (0.1f - 0.1f * gal)); BkRock(h, r * 0.62f, dir, 0.7f, 0.5f, seed + 9);
        for (int j = -1; j <= 1; j += 2) { Vector3 e = h + s * (j * r * 0.95f) + up * (r * 0.45f); EfStick(h + s * (j * r * 0.4f) + up * (r * 0.25f), e, r * 0.36f, r * 0.28f, new Rgba(0.95f, 0.88f, 0.72f), new Rgba(0.95f, 0.88f, 0.72f)); EfStick(e, e + d * (r * 0.95f) + up * (r * 0.35f), r * 0.28f, 0.5f, new Rgba(0.95f, 0.88f, 0.72f), new Rgba(1f, 0.97f, 0.88f)); BkBallAt(h + d * (r * 0.42f) + s * (j * r * 0.28f) + up * (r * 0.3f), r * 0.15f, new Rgba(1f, 0.75f, 0.3f)); }
        for (int i = 0; i < 6; i++) { float u = MathX.Fmod(BkH(i) + t * 2f, 1f); BkPuff(Bk3(BkXY(p) - dir * (r * (1f + 3f * u) * k) + dir.Orthogonal() * ((BkH(i + 9) - 0.5f) * r * 1.6f), 4f + 10f * u), r * (0.4f + 0.5f * u), new Rgba(0.68f, 0.56f, 0.4f, 0.45f * (1f - u) * k)); }
        return;
      }
      BkShed(p, dir, r * 1.3f, r * 5f * k, t, (int)(6 + 14 * charge), seed);
    }

    /// The burst of light a cast leaves at the hand, and the sweep of the arm (`left`: which one).
    void BkCast(V2 dir, float a, bool left, float big) {
      if (a < 0f || a > 0.28f) return; float k = a / 0.28f, e = BkOut(k); Vector3 m = BkMuzzle(dir, 4f);
      float side = left ? -1f : 1f, a1 = dir.Angle + side * (1.7f - 2.3f * e), a0 = a1 + side * 1.5f * (1f - k * 0.5f);
      EfSweep(bkHome, 17f, 27f + 12f * big, Mathf.Min(a0, a1), Mathf.Max(a0, a1), 15f, 20f, BkMid.WithAlpha(0.65f * (1f - k)), BkCore.WithAlpha(0.95f * (1f - k)), 3f);
      BkHoop(m + new Vector3(dir.X, dir.Y, 0f) * (14f * e), dir, (7f + 15f * e) * (1f + big), 3.2f * (1f - k) + 0.6f, BkHot.WithAlpha(1f - k));
      BkPuff(m, (15f + 10f * big) * (1f - k * 0.5f), BkCore.WithAlpha(0.8f * (1f - k)));
      for (int i = -3; i <= 3; i++) { V2 d = dir.Rotated(i * 0.22f); float l = (20f + 14f * BkH(i + 9)) * (1f + big); EfStick(m + new Vector3(d.X, d.Y, 0f) * (l * e * 0.5f), m + new Vector3(d.X, d.Y, 0.1f) * (l * (0.5f + e)), 3f * (1f - k), 0.4f, BkHot.WithAlpha(1f - k), BkEdge.WithAlpha(0f)); }
    }

    Vector3 BkSlot(int i, float t) { float a = t * 3.4f + i * MathX.Tau / 3f; return Bk3(bkHome + V2.FromAngle(a) * 32f, 22f + 4f * Mathf.Sin(t * 4f + i * 2f)); }

    void BkPrimary(float t) {
      float hold = Mathf.Clamp01((t - BkHold0) / 0.85f); bool holding = t >= BkHold0 && t < BkHold1; V2 aim = BkAim(4);
      for (int i = 0; i < 4; i++) {
        float a = t - BkTaps[i]; V2 dir = BkAim(i); const float r = 9f, wind = 0.1f;
        BkCast(dir, a - (bkLook == "orbit" ? wind : 0f), i % 2 == 1, 0f);
        if (a < 0f || a > 0.85f) continue; Vector3 m = BkMuzzle(dir, r); float fly = (bkLook == "orbit" ? a - wind : a) * 560f; Vector3 p = m + new Vector3(dir.X, dir.Y, 0f) * Mathf.Max(0f, fly);
        if (bkLook == "comet") BkComet(p, dir, r, t, 0f, fly, i * 7);
        else if (bkLook == "beast") BkBeast(p, dir, r * 0.8f, t, 0f, BkOut(a / 0.12f), i * 7);
        else {  // off its orbit: whipped round you, then away
          Vector3 from = BkSlot(i % 3, BkTaps[i]); Func<float, Vector3> way = q => { if (q >= wind) return m + new Vector3(dir.X, dir.Y, 0f) * ((q - wind) * 560f); if (q <= 0f) return from; float u = q / wind, a0 = (BkXY(from) - bkHome).Angle, d = MathX.Fmod(dir.Angle - a0 + 2f * MathX.Tau, MathX.Tau); return Bk3(bkHome + V2.FromAngle(a0 + d * u) * Mathf.Lerp(32f, 27f, u), Mathf.Lerp(from.z, m.z, u)); };
          BkRibbon(u => way(a - u * 0.13f), 16, r * 1.3f, BkHot, BkEdge, 0.9f); BkRibbon(u => way(a - u * 0.08f), 10, r * 0.6f, BkCore, BkHot); BkOrb(way(a), r, dir, t, 0f, i * 7); if (fly > 0f) BkShed(p, dir, r, 60f, t, 6, i);
        }
      }
      if (bkLook == "orbit") {
        Rgba ring = BkHot.WithAlpha(0.28f); Arc(bkHome, 32f, 1.5f, ring, 40);
        for (int i = 0; i < 3; i++) {
          float grow = 1f; foreach (int n in new[] { 0, 1, 2, 3 }) if (n % 3 == i && t > BkTaps[n]) grow = BkOut((t - BkTaps[n] - 0.12f) / 0.3f); if (t >= BkHold1) grow = BkOut((t - BkHold1 - 0.3f) / 0.4f);
          if (grow <= 0.02f) continue; float inn = holding ? BkOut(hold * 1.5f) : 0f; Vector3 hand = BkMuzzle(aim, 14f), p = BkSlot(i, t);
          if (holding) { float a = t * (3.4f + 9f * hold) + i * 2.09f; V2 s = aim.Orthogonal(); float w = Mathf.Lerp(30f, 26f, hold); p = Vector3.Lerp(p, hand + new Vector3(s.X, s.Y, 0f) * (Mathf.Cos(a) * w) + new Vector3(0f, 0f, Mathf.Sin(a) * w * 0.8f), inn); float t0 = t;
            Vector3 q = p; Vector3 was = hand + new Vector3(s.X, s.Y, 0f) * (Mathf.Cos(a - 0.9f) * w) + new Vector3(0f, 0f, Mathf.Sin(a - 0.9f) * w * 0.8f); if (inn > 0.8f) EfStick(q, was, 8f, 1f, BkHot, BkEdge.WithAlpha(0.1f)); }
          else { int k = i; BkRibbon(u => BkSlot(k, t - u * 0.22f), 8, 8f * grow, BkHot, BkEdge, 0.7f); }
          BkOrb(p, 7.5f * grow, V2.FromAngle(t * 3.4f + i), t, holding ? hold : 0f, i * 3);
        }
      }
      if (holding) {
        float r = 8f + 16f * hold; Vector3 h = BkMuzzle(aim, r); h.z = 20f + r * 0.3f;
        for (int i = 0; i < 14; i++) { float u = MathX.Fmod(BkH(i) + t * 1.9f, 1f), a = BkH(i + 40) * MathX.Tau + u * 2.2f, w = (1f - u) * (34f + r); Vector3 o = pvRight * Mathf.Cos(a) + pvUp * Mathf.Sin(a), o2 = pvRight * Mathf.Cos(a - 0.35f) + pvUp * Mathf.Sin(a - 0.35f); EfStick(h + o * (w + r * 0.6f), h + o2 * (w * 1.18f + r * 0.7f), 2.8f * u + 0.6f, 0.4f, BkHot.WithAlpha(u), BkMid.WithAlpha(0f)); }
        if (bkLook == "beast") {
          if (bkKind == 1) { for (int j = 0; j < 26; j++) { float u = j / 26f, a = t * 5f - u * 5.4f * hold; Vector3 q = Bk3(bkHome + V2.FromAngle(a) * (34f + 4f * Mathf.Sin(t * 6f - j)), 20f + 6f * Mathf.Sin(a * 2f)); BkBallAt(q, (8f - 6f * u) * (0.4f + 0.6f * hold), BkMid.Mix(BkEdge, u)); } BkOrb(h, r * 0.8f, aim, t, hold, 1); }
          else { if (hold > 0.3f && bkKind == 0) BkBeast(h, aim, r * 0.75f, t * 0.55f, hold, (hold - 0.3f) / 0.7f * 0.75f, 1); else BkOrb(h, r, aim, t * 0.4f, hold, 1); if (bkKind == 2 && hold > 0.4f) for (int j = -1; j <= 1; j += 2) { V2 s = aim.Orthogonal(); float w = r * (hold - 0.4f) / 0.6f; Vector3 e = h + new Vector3(s.X, s.Y, 0f) * (j * (r + w * 0.4f)) + new Vector3(0f, 0f, r * 0.4f); EfStick(h + new Vector3(s.X, s.Y, 0f) * (j * r * 0.7f), e, 8f, 6f, new Rgba(0.95f, 0.88f, 0.72f), new Rgba(0.95f, 0.88f, 0.72f)); EfStick(e, e + new Vector3(aim.X, aim.Y, 0.3f) * w, 6f, 0.5f, new Rgba(0.95f, 0.88f, 0.72f), Rgba.White); } }
        } else BkOrb(h, r, aim, t, hold, 1);
        if (bkLook == "comet") for (int k = 0; k < 3; k++) { float a0 = t * 8f + k * 2.09f; BkRibbon(u => { float a = a0 - u * 2.4f; return h + pvRight * (Mathf.Cos(a) * (r * 1.5f + 5f)) + pvUp * (Mathf.Sin(a) * (r * 1.5f + 5f) * (k == 1 ? 0.45f : 1f)); }, 14, 3f + 2f * hold, BkCore, BkMid, 0.5f + 0.5f * hold); }
        IndRing(bkHome, 27f, 3f, new Rgba(0.81f, 0.88f, 1f, 0.15f), 3f, hold >= 1f ? new Rgba(1f, 0.8f, 0.35f) : BkMid, hold, 32);
        float full = t - BkHold0 - 0.85f; if (full > 0f && full < 0.2f) { BkPuff(h, r * 2f, new Rgba(1f, 1f, 1f, 0.8f * (1f - full / 0.2f))); BkHoop(h, aim, r + 60f * full / 0.2f * 0.5f, 3f, Rgba.White.WithAlpha(1f - full / 0.2f)); }
      }
      BkCast(aim, t - BkHold1, false, 1f);
      float f0 = t - BkHold1; if (f0 >= 0f && f0 < BkLife) {
        const float r = 24f; float fly = f0 * 400f; Vector3 dv = new Vector3(aim.X, aim.Y, 0f), p = BkMuzzle(aim, r) + dv * fly; p.z = 27f;
        if (bkLook == "beast") BkBeast(p, aim, r * 0.8f, t, 1f, BkOut(f0 / 0.18f), 1); else BkComet(p, aim, r, t, 1f, fly, 1);
        if (bkLook == "comet") for (int k = 1; k <= 4; k++) { float born = k * 0.12f, age = f0 - born; if (age < 0f || age > 0.32f) continue; Vector3 c = BkMuzzle(aim, r) + dv * (born * 400f); c.z = 27f; BkHoop(c, aim, 22f + 26f * BkOut(age / 0.32f), 4f * (1f - age / 0.32f) + 0.5f, BkHot.WithAlpha(1f - age / 0.32f)); }
        if (bkLook == "orbit") for (int i = 0; i < 3; i++) { float a0 = t * 12f + i * 2.09f; V2 s = aim.Orthogonal(); Func<float, Vector3> o = q => p - dv * (q * 34f) + new Vector3(s.X, s.Y, 0f) * (Mathf.Cos(a0 - q * 2.4f) * 38f) + new Vector3(0f, 0f, Mathf.Sin(a0 - q * 2.4f) * 24f); BkRibbon(u => o(u), 10, 8f, BkHot, BkEdge); BkOrb(o(0f), 7f, aim, t, 0.6f, i); }
      }
      BkBlast(BkXY(BkMuzzle(aim, 24f)) + aim * (BkLife * 400f), 80f, f0 - BkLife, t);
    }

    // --- The throw ---
    void BkBlast(V2 at, float R, float a, float t) {
      if (a < 0f || a > 1f) return; float e = BkOut(a / 0.22f), fade = Mathf.Clamp01(1f - (a - 0.25f) / 0.6f);
      Circle(at, R * e * 0.92f, (bkKind == 1 ? new Rgba(0.1f, 0.35f, 0.7f) : new Rgba(0.04f, 0.03f, 0.03f)).WithAlpha(0.5f * fade), 36);
      Arc(at, R, 2f, BkHot.WithAlpha(0.8f * fade), 44);
      float w = Mathf.Clamp01(1f - a / 0.42f); if (w > 0f) { EfWave(at, R * e, 34f * w + 4f, BkHot.WithAlpha(0.9f * w), 44); EfDome(at, R * e * 0.95f, R * 0.62f * e, BkMid.WithAlpha(0.5f * w)); }
      if (a < 0.16f) { BkPuff(Bk3(at, 24f), R * (0.7f + 2f * a), BkCore.WithAlpha(0.95f * (1f - a / 0.16f))); EfPillar(at, R * 0.9f, 120f, BkHot.WithAlpha(0.6f * (1f - a / 0.16f))); }
      for (int i = 0; i < 26; i++) {  // what it throws
        V2 d = V2.FromAngle(i * 2.4f + BkH(i)); float v = 60f + 170f * BkH(i + 11), up = 90f + 190f * BkH(i + 23); Func<float, Vector3> way = q => Bk3(at + d * (v * q), 10f + up * q - 330f * q * q); Vector3 p = way(a); if (10f + up * a - 330f * a * a < 0f) continue;
        if (bkKind == 2 && i % 2 == 0) BkRock(p, 3f + 4f * BkH(i + 5), d, a * 14f + i, 0.6f, i); else EfStick(p, way(Mathf.Max(0f, a - 0.05f)), bkKind == 1 ? 5f : 3.4f, 0.6f, BkCore.WithAlpha(Mathf.Clamp01(1.3f - a)), BkMid.WithAlpha(0.1f));
      }
      if (bkKind == 0) {
        for (int i = 0; i < 9 && a < 0.45f; i++) { float s = a / 0.45f; V2 d = V2.FromAngle(i * 0.7f); BkPuff(Bk3(at + d * (R * 0.55f * e), 14f + 34f * s), (20f + 12f * BkH(i)) * (1f - 0.4f * s), BkEdge.Mix(BkMid, 1f - s).WithAlpha(0.8f * (1f - s))); BkPuff(Bk3(at + d * (R * 0.42f * e), 18f + 30f * s), 13f * (1f - s), BkHot.WithAlpha(0.95f * (1f - s))); }  // the fireball rolling up
        for (int i = 0; i < 26; i++) { float ang = i * MathX.Tau / 26f, h = (44f + 34f * BkH(i)) * fade * Mathf.Clamp01(a / 0.08f); if (h < 2f) continue; int ii = i; V2 foot = at + V2.FromAngle(ang) * (R * (i % 2 == 0 ? 0.93f : 0.35f + 0.35f * BkH(i + 2)) * e);
          for (int k = 0; k < 2; k++) { float tall = k == 0 ? h : h * 0.6f, wide = k == 0 ? 20f : 11f; BkRibbon(u => Bk3(foot + new V2(Mathf.Sin(t * 13f + ii * 2.1f - u * 3.5f) * 9f * u, 0f), 2f + tall * u), 12, wide * (0.4f + 0.6f * fade), k == 0 ? BkMid : BkHot, k == 0 ? BkEdge : BkMid, (k == 0 ? 0.6f : 0.7f) * fade); } }  // tongues of flame
        for (int i = 0; i < 6; i++) { float s = Mathf.Clamp01((a - 0.1f) / 0.8f); if (s > 0f) BkPuff(Bk3(at + V2.FromAngle(i * 1.05f) * (R * 0.4f), 16f + 60f * s), 13f + 15f * s, new Rgba(0.2f, 0.17f, 0.18f, 0.4f * (1f - s))); }
      } else if (bkKind == 1) {
        for (int i = 0; i < 18; i++) { V2 d = V2.FromAngle(i * MathX.Tau / 18f); float u = Mathf.Clamp01(a / 0.55f), h = 60f * 4f * u * (1f - u) * (0.7f + 0.5f * BkH(i)); if (h < 2f) continue; V2 foot = at + d * (R * (0.35f + 0.5f * e)); Vector3 top = Bk3(foot + d * (16f * e), h); EfStick(Bk3(foot, 1f), Vector3.Lerp(Bk3(foot, 1f), top, 0.6f), 17f, 8f, BkMid.WithAlpha(0.55f), BkHot.WithAlpha(0.8f)); EfStick(Vector3.Lerp(Bk3(foot, 1f), top, 0.6f), top, 8f, 3f, BkHot.WithAlpha(0.8f), BkCore); BkBallAt(top, 2.5f + 2.5f * BkH(i + 6), BkCore); }
        for (int k = 0; k < 3; k++) { float q = a - 0.12f * k; if (q > 0f) Arc(at, R * Mathf.Min(1f, q * 1.8f), 2f, BkCore.WithAlpha(0.6f * fade * (1f - Mathf.Min(1f, q * 1.2f))), 40); }
      } else {
        for (int i = 0; i < 15; i++) { V2 d = V2.FromAngle(i * MathX.Tau / 15f * 2f + BkH(i) * 0.3f); float q = i % 3 == 0 ? 0.35f : 0.78f, k = BkOut((a - q * 0.08f) / 0.09f) * Mathf.Clamp01((0.95f - a) / 0.3f), h = (24f + 26f * BkH(i + 3)) * k; if (h < 1f) continue; V2 foot = at + d * (R * q); EfCrystal(Bk3(foot, 0f), Bk3(foot + d * (h * 0.35f), h), 7f, new Rgba(0.36f, 0.24f, 0.14f), new Rgba(0.75f, 0.54f, 0.34f), 0.4f, 1f, 0.3f); EfFlame(foot, 0f, 7f * k, 9f * k, BkHot.WithAlpha(0.7f), BkEdge.WithAlpha(0.2f), t, i); }
        for (int i = 0; i < 9; i++) { float s = Mathf.Clamp01(a / 0.9f); BkPuff(Bk3(at + V2.FromAngle(i * 0.7f) * (R * (0.4f + 0.7f * BkOut(s))), 8f + 14f * s), 13f + 14f * s, new Rgba(0.66f, 0.54f, 0.38f, 0.5f * (1f - s))); }
      }
    }

    /// Where the throw would land `t` into the clip.
    V2 BkLand(float t) {
      V2 dir = BkSpot.Normalized(); float h = Mathf.Max(0f, Mathf.Min(t, BkLet) - 0.3f);
      if (bkLook == "reach") return bkHome + dir * Mathf.Min(BkMax, BkMin + (BkMax - BkMin) * h / 1.2f);
      if (bkLook == "swing") { float u = MathX.Fmod(h / 0.93f, 2f); return bkHome + dir * (BkMin + (BkMax - BkMin) * (u > 1f ? 2f - u : u)); }
      float k = BkOut((h - 0.15f) / 0.75f); V2 cur = V2.Lerp(new V2(150f, 78f), BkSpot, k) + new V2(0f, -34f * Mathf.Sin(k * MathX.Pi)); float reach = BkMin + (BkMax - BkMin) * BkOut(h / 0.6f); return bkHome + (cur.Length > reach ? cur.Normalized() * reach : cur);
    }

    void BkThrow(float t) {
      V2 land = BkLand(t), dir = (land - bkHome).Normalized(); float dist = (land - bkHome).Length, k01 = (dist - BkMin) / (BkMax - BkMin), rise = 46f + 0.17f * dist; bool holding = t >= 0.3f && t < BkLet; Vector3 hand = Bk3(bkHome + dir * 16f, 30f);
      Func<float, Vector3> arc = u => Bk3(V2.Lerp(BkXY(hand), land, u), EfArcUp(u, 30f, rise));
      if (holding) {
        float on = Mathf.Clamp01((t - 0.3f) / 0.1f), pulse = 0.5f + 0.5f * Mathf.Sin(t * 14f);
        // where it lands: the blast's size, filled, its edge standing
        Circle(land, BkR, BkMid.WithAlpha(0.16f * on), 40); Arc(land, BkR, 2.5f, BkHot.WithAlpha(0.95f * on), 48); IndWall(land, BkR, 15f, BkMid.WithAlpha(0.45f * on));
        for (int i = 0; i < 4; i++) { V2 d = V2.FromAngle(t * 1.6f + i * MathX.Pi / 2f); Line(land + d * (BkR * 0.72f), land + d * (BkR * 0.92f), 3f, BkCore.WithAlpha(0.9f * on)); }
        if (bkLook == "reach") {
          IndLob(BkXY(hand), 30f, land, rise, 13, 2f, 3.6f, BkHot.WithAlpha(0.95f), MathX.Fmod(t * 1.8f, 1f) - 0.5f);
          V2 s = dir.Orthogonal(); Line(bkHome + dir * 24f, bkHome + dir * BkMax, 1.5f, BkMid.WithAlpha(0.22f)); Line(bkHome + dir * 24f, land, 3f, BkMid.WithAlpha(0.7f));
          for (int i = 0; i <= 5; i++) { float d = BkMin + (BkMax - BkMin) * i / 5f; bool lit = dist >= d; float pop = lit ? Mathf.Clamp01(1f - (dist - d) / 30f) : 0f, w = (i == 5 ? 13f : 8f) + 7f * pop; V2 m = bkHome + dir * d; if (lit) EfSheet(m - s * w, m + s * w, 0f, 7f + 9f * pop, BkHot.WithAlpha(0.9f), BkHot.WithAlpha(0.15f)); Line(m - s * w, m + s * w, 2.5f, lit ? BkCore.WithAlpha(0.95f) : BkMid.WithAlpha(0.35f)); }  // the marks it has passed
          IndRing(land, 12f + 3f * pulse, 2f, BkCore.WithAlpha(0.3f), 2.5f, BkCore, 1f, 20);
        } else if (bkLook == "swing") {
          Vector3 p = arc(0f); for (int i = 1; i <= 26; i++) { float u = i / 26f, w = 0.5f + 0.5f * Mathf.Sin(u * 22f - t * 20f); Vector3 q = arc(u); EfStick(p, q, 5f + 5f * u, 5f + 5f * u, BkEdge.Mix(BkHot, w).WithAlpha(0.75f * on), BkEdge.Mix(BkHot, w).WithAlpha(0.75f * on)); EfStick(p, q, 1.8f, 1.8f, BkCore, BkCore); p = q; }  // a burning fuse
          V2 s = dir.Orthogonal(); for (int i = 0; i < 20; i++) { float d0 = BkMin + (BkMax - BkMin) * i / 20f, d1 = BkMin + (BkMax - BkMin) * (i + 0.8f) / 20f; bool lit = d0 <= dist; for (int j = -1; j <= 1; j += 2) Line(bkHome + dir * d0 + s * (j * 13f), bkHome + dir * d1 + s * (j * 13f), 3f, lit ? BkMid.Mix(BkCore, i / 20f).WithAlpha(0.95f) : BkMid.WithAlpha(0.2f)); }  // the rail it slides along
          for (int j = -1; j <= 1; j += 2) { V2 m = bkHome + dir * dist + s * (j * 13f); EfCrystal(Bk3(m, 2f), Bk3(m, 24f), 4f, BkHot, BkCore, 0.7f, 0.2f); }
        } else {
          float reach = BkMin + (BkMax - BkMin) * BkOut((t - 0.3f) / 0.6f); Circle(bkHome, reach, BkMid.WithAlpha(0.05f), 64); for (int i = 0; i < 72; i++) Arc(bkHome, reach, 2.2f, BkHot.WithAlpha(0.6f), 3, i * MathX.Tau / 72f + t * 0.1f, 0.055f);  // how far you can throw
          for (int i = 0; i < 12; i++) { float u = MathX.Fmod((i + t * 14f) / 12f, 1f); V2 m = V2.Lerp(BkXY(hand), land, u); if (u > 0.95f) continue; Vector3 a = arc(u), b = arc(Mathf.Min(1f, u + 0.05f)); EfStick(a, b, 7f, 0.8f, BkHot.WithAlpha(0.95f), BkCore); Circle(m, 2f, new Rgba(0f, 0f, 0f, 0.25f), 6); }  // darts running up the arc
          EfDome(land, BkR, 30f, BkMid.WithAlpha(0.28f + 0.14f * pulse)); float bob = 30f + 4f * Mathf.Sin(t * 9f); BkOrb(Bk3(land, bob), 6f, dir, t, 0.5f, 3); EfStick(Bk3(land, 2f), Bk3(land, bob - 8f), 0.5f, 6f, BkHot.WithAlpha(0.9f), BkHot.WithAlpha(0.2f));  // a ghost of it over the spot
          V2 c = land; for (int i = 0; i < 4; i++) { V2 d = V2.FromAngle(i * MathX.Pi / 2f); Line(c + d * 5f, c + d * 12f, 2.2f, Rgba.White); }
        }
        float r = 9f + 4f * on; BkOrb(hand + new Vector3(-dir.X, -dir.Y, 0f) * 12f + new Vector3(0f, 0f, 12f), r, dir, t, k01, 1);  // held up over the shoulder
      }
      float f = (t - BkLet) / BkFlight; V2 to = BkLand(BkLet);
      BkCast(dir, t - BkLet, false, 0.5f);
      if (f >= 0f && f < 1f) {
        Circle(to, BkR, BkMid.WithAlpha(0.12f + 0.12f * f), 40); Arc(to, BkR, 2.5f, BkHot.WithAlpha(0.9f), 48); Arc(to, BkR * (1f - f), 2.5f, BkCore, 40);  // closing as it comes down
        V2 g = V2.Lerp(BkXY(hand), to, f); Circle(g, 10f, new Rgba(0f, 0f, 0f, 0.4f), 14);
        BkRibbon(u => arc(Mathf.Max(0f, f - u * 0.34f)), 16, 17f, BkMid, BkEdge, 0.85f); BkRibbon(u => arc(Mathf.Max(0f, f - u * 0.2f)), 10, 8f, BkCore, BkHot);
        for (int k = 0; k < 2; k++) { int kk = k; BkRibbon(u => { float q = Mathf.Max(0f, f - u * 0.36f), a = q * 32f + kk * MathX.Pi; V2 s = dir.Orthogonal(); return arc(q) + new Vector3(s.X, s.Y, 0f) * (Mathf.Cos(a) * 13f) + new Vector3(0f, 0f, Mathf.Sin(a) * 13f); }, 18, 4f, BkCore, BkHot, 0.9f); }
        Vector3 p = arc(f); BkOrb(p, 14f, dir, t, 1f, 1);
      }
      BkBlast(to, BkR, t - BkLet - BkFlight, t);
    }

    void DrawBallMock(float t0) { if (bkLook == null) return; if (bkLook == "comet" || bkLook == "orbit" || bkLook == "beast") BkPrimary(bkT); else BkThrow(bkT); }
  }
}
static partial class Shot {
  static bool BallClip(string name, Action frame) {
    var env = Environment.GetEnvironmentVariable("BALLMOCK"); if (env == null) return false;
    var q = env.Split(':', ','); int kind = int.Parse(q[1]), every = q.Length > 2 ? int.Parse(q[2]) : 2; bool throwing = q[0] == "reach" || q[0] == "swing" || q[0] == "cursor";
    var inv = System.Globalization.CultureInfo.InvariantCulture; string only = Environment.GetEnvironmentVariable("BALLAT"); float[] at = only == null ? null : only.Split(',').Select(x => float.Parse(x, inv)).ToArray();
    const BindingFlags inst = BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance; var g = host.Game; g.Bot = false; var w = Defs.WeaponOf(new[] { WeaponId.Fireball, WeaponId.Waterball, WeaponId.Earthball }[kind]);
    g.Enemies.Clear(); g.Bullets.Clear(); g.Zones.Clear(); g.Orbs.Clear(); g.Coins.Clear(); g.Loots.Clear(); g.Patches.Clear(); g.Props.Clear(); g.Minions.Clear(); g.Effects.Clear(); g.RoomsUp = false; g.Layout = LayoutId.Open; g.LayoutAge = 5f;
    V2 home = new V2(640f, 460f); foreach (var p in g.Players.Values) if (p != me) p.Pos = p.Disp = new V2(150f, 820f);
    me.Kit = Kit.Elementalist; me.Role = Role.Dps; me.Def = Defs.Get(Role.Dps); me.Weapon = w; me.Pos = me.Disp = home;
    var foes = new List<Enemy>(); foreach (var s in new[] { new V2(255f, -38f), new V2(300f, 14f), new V2(248f, 56f) }) { var e = (Enemy)typeof(Game).GetMethod("SpawnEnemyAt", inst).Invoke(g, new object[] { EnemyType.Grunt, home + s, 0f, 0, false }); e.SpawnT = 0f; e.Spawning = false; e.Pos = e.Disp = home + s; e.Ang = MathX.Pi; e.Hp = e.MaxHp = 1e6f; foes.Add(e); }
    ArenaApp.bkLook = q[0]; ArenaApp.bkKind = kind; ArenaApp.bkHome = home; var set = new Action<string, object>((k, v) => typeof(ArenaApp).GetField(k, f2).SetValue(app, v));
    float end = throwing ? ArenaApp.BkLet + ArenaApp.BkFlight + 1f : ArenaApp.BkEnd, boom = throwing ? ArenaApp.BkLet + ArenaApp.BkFlight : ArenaApp.BkHold1 + ArenaApp.BkLife; Input.mousePosition = new Vector3(-400f, 360f, 0f); Graphics.Card = (m, x, y, z) => { }; for (int i = 0; i < 100; i++) { Time.time += 0.05f; Time.unscaledTime += 0.05f; Time.deltaTime = Time.unscaledDeltaTime = 0.05f; Time.frameCount++; set("camFocus", home); frame(); GL.Tris.Clear(); GUI.Log.Clear(); } Graphics.Card = null; float t0 = Time.time; int n = 0;
    float zoom = float.Parse(Environment.GetEnvironmentVariable("BALLZOOM") ?? "2.1", inv);
    for (int i = 0; i / 60f < end; i++) {
      float t = i / 60f; if (at != null ? !at.Any(x => Mathf.Abs(x - t) < 1f / 120f) : i % every != 0) continue;
      g.State = MatchState.Fighting; ArenaApp.bkT = t; float turn = 0.04f; foreach (float tap in ArenaApp.BkTaps) if (!throwing && t >= tap - 0.05f && t < tap + 0.22f) { int k = Array.IndexOf(ArenaApp.BkTaps, tap); turn = (k % 2 == 1 ? 1f : -1f) * 0.75f * Mathf.Cos(Mathf.Clamp01((t - tap + 0.05f) / 0.16f) * MathX.Pi) * (1f - Mathf.Clamp01((t - tap) / 0.22f) * 0.6f); }  // the body swings with each throw
      float let = throwing ? ArenaApp.BkLet : ArenaApp.BkHold1, since = t - let; bool wind = t > (throwing ? 0.3f : ArenaApp.BkHold0) && since < 0f; if (wind) turn = 0.5f; else if (since >= 0f && since < 0.4f) turn = Mathf.Lerp(-0.7f, 0.04f, since / 0.4f); me.Aim = turn;
      me.InvulnT = 0f; me.Flash = 0f; me.Disp = me.Pos = home; foreach (var e in foes) { float h = t - boom; e.Flash = h >= 0f && h < 0.12f ? 0.12f - h : 0f; }
      Time.time = Time.unscaledTime = t0 + t; Time.deltaTime = Time.unscaledDeltaTime = every / 60f; Time.frameCount++; set("camZoom", zoom); set("camFocus", home + new V2(185f, 0f)); set("tdLean", V2.Zero); set("aimLine", false); set("trauma", 0f);
      GpuRecord(name + "-" + n++.ToString("000"), true, frame); GL.Tris.Clear(); GUI.Log.Clear();
    }
    Console.Error.WriteLine("{0} frames", n); Environment.Exit(0); return true;
  }
}
