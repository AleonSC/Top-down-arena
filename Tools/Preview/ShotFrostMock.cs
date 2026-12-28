using System; using System.Collections.Generic; using System.Linq; using System.Reflection; using Arena; using UnityEngine;
// Mockups for the Frost Lance rework (Docs/FrostLanceRework.md): attacks the game doesn't have yet, drawn with its real 3D draw code and shown by frostmock.sh.
//   FROSTMOCK=<look>[,<every>] (GPU=1 VIEW=3d). Fire: today, skewer, garden, vault. Alt: zero (today's), charge, hurl, rampart.
// Everything follows from the clip's own clock, so a frame is the same every time. The game has none of this: frostmock.sh compiles copies of
// WorldRenderer.cs and FrostLanceLook.cs that call DrawFrostMock, FmPose and FmUp.
namespace Arena {
  public partial class ArenaApp {
    public static string fmLook; public static float fmT; public static V2 fmHome;
    static readonly V2 X = new V2(1f, 0f);
    static readonly Rgba FmShot = new Rgba(1f, 0.42f, 0.2f);
    static Vector3 Fm3(V2 p, float z) => new Vector3(p.X, p.Y, Mathf.Max(0.5f, z));
    static float FmH(int i) => Hash01(i * 7 + 3);
    static float Fm01(float t, float a, float b) => Mathf.Clamp01((t - a) / (b - a));

    // ---- the script: what the body and the lance do, and when what is hit
    /// t, angle, along, length, frost past the point, height, slope: the lance's moments; it eases from one to the next.
    static float[] FmK(params float[] k) => k;
    static float[][] FmKeys() {
      var rest = FmK(0f, 0.28f, -18f, 1f, 0f, 0f, 0f);
      switch (fmLook) {
        case "skewer": return new[] { rest, FmK(0.14f, 0.05f, -46f, 1f, 0, 0, 0), FmK(0.2f, -0.05f, 26f, 1f, 95f, 0, 0), FmK(0.3f, -0.05f, 22f, 1f, 60f, 0, 0), FmK(0.48f, 0.2f, -40f, 1f, 0, 0, 0),
          FmK(0.55f, 0.2f, 26f, 1f, 95f, 0, 0), FmK(0.63f, 0.12f, -34f, 1f, 0, 0, 0), FmK(0.7f, -0.16f, 28f, 1f, 105f, 0, 0), FmK(0.82f, -0.1f, 12f, 1f, 20f, 0, 0), FmK(0.95f, 1.42f, -4f, 1f, 20f, 0, 0), FmK(1.12f, -1.55f, -4f, 1f, 48f, 0, 0), FmK(1.24f, -1.4f, -8f, 1f, 0, 0, 0),
          FmK(1.5f, 0f, -62f, 1f, 0, 0, 0), FmK(1.7f, 0f, -66f, 1f, 6f, 0, 0), FmK(1.8f, 0f, 34f, 1f, 90f, 0, 0), FmK(2.15f, 0f, 32f, 1f, 40f, 0, 0), FmK(2.6f, 0.28f, -18f, 1f, 0, 0, 0) };
        case "garden": return new[] { rest, FmK(0.15f, -1.45f, -4f, 1f, 10f, 0, 0), FmK(0.33f, 1.4f, -4f, 1f, 52f, 0, 0), FmK(0.5f, 1.42f, -4f, 1f, 0, 0, 0), FmK(0.68f, -1.55f, -4f, 1f, 48f, 0, 0), FmK(0.8f, -1.2f, -4f, 1f, 0, 0, 0),
          FmK(0.94f, 0f, -14f, 1f, 0, 8f, -0.2f), FmK(1.02f, 0f, 18f, 0.85f, 0, 4f, -0.45f), FmK(1.24f, 0f, 16f, 0.85f, 0, 4f, -0.45f), FmK(1.42f, 0.1f, 14f, 0.75f, 0, 16f, 1.6f), FmK(1.56f, 0.1f, 14f, 0.75f, 0, 40f, 2.4f), FmK(1.66f, 0.1f, 14f, 0.75f, 0, -6f, 2.4f), FmK(2.1f, 0.1f, 14f, 0.75f, 0, -6f, 2.4f), FmK(2.5f, 0.28f, -18f, 1f, 0, 0, 0) };
        case "vault": return new[] { rest, FmK(0.15f, -1.45f, -4f, 1f, 10f, 0, 0), FmK(0.33f, 1.4f, -4f, 1f, 52f, 0, 0), FmK(0.5f, 1.6f, -40f, 1f, 0, 0, 0), FmK(1.02f, 1.6f + MathX.Tau * 2.75f, -40f, 1f, 0, 0, 0), FmK(1.12f, 1.6f + MathX.Tau * 2.75f - 0.03f, 8f, 1f, 0, 6f, -0.5f),
          FmK(1.24f, MathX.Tau * 3f, 8f, 1f, 0, 14f, -1.1f), FmK(1.4f, MathX.Tau * 3f, -30f, 1f, 0, 22f, 1.2f), FmK(1.52f, MathX.Tau * 3f, -10f, 1f, 24f, 24f, 1.0f), FmK(1.62f, MathX.Tau * 3f, 12f, 0.92f, 0, 0f, -0.5f), FmK(2.1f, MathX.Tau * 3f, 12f, 0.92f, 0, 0f, -0.5f), FmK(2.5f, MathX.Tau * 3f + 0.28f, -18f, 1f, 0, 0, 0) };
        case "charge": return new[] { rest, FmK(0.4f, 0f, -52f, 1f, 0, 0, 0), FmK(0.5f, 0f, 4f, 1f, 0, 0, 0), FmK(1.08f, 0f, 4f, 1f, 0, 0, 0), FmK(1.16f, 0f, 34f, 1f, 60f, 0, 0), FmK(1.4f, 0f, 28f, 1f, 0, 0, 0), FmK(1.9f, 0.28f, -18f, 1f, 0, 0, 0) };
        case "hurl": return new[] { rest, FmK(0.42f, 0.1f, -78f, 1f, 0, 26f, 0.12f), FmK(0.56f, 0.1f, -82f, 1f, 0, 26f, 0.12f), FmK(0.62f, 0f, 10f, 1f, 0, 22f, 0f), FmK(0.625f, 0.2f, -10f, 0.02f, 0, 0, 0), FmK(0.75f, 0.2f, -14f, 0.02f, 0, 0, 0), FmK(1.05f, 0.28f, -18f, 1f, 0, 0, 0), FmK(1.6f, 0.28f, -18f, 1f, 0, 0, 0), FmK(1.75f, 0.2f, -30f, 1f, 0, 6f, 0.4f), FmK(2.02f, 0.1f, -40f, 1f, 0, 8f, 0.5f), FmK(2.4f, 0.28f, -18f, 1f, 0, 0, 0) };
        case "rampart": return new[] { rest, FmK(0.3f, 0f, -14f, 0.8f, 0, 34f, 1.2f), FmK(0.42f, 0f, 16f, 0.85f, 0, 2f, -0.6f), FmK(0.75f, 0f, 16f, 0.85f, 0, 2f, -0.6f), FmK(1.05f, 0.28f, -18f, 1f, 0, 0, 0), FmK(1.75f, 0.28f, -18f, 1f, 0, 0, 0), FmK(1.92f, -1.45f, -4f, 1f, 10f, 0, 0), FmK(2.1f, 1.4f, -4f, 1f, 52f, 0, 0), FmK(2.35f, 1.3f, -8f, 1f, 0, 0, 0), FmK(2.7f, 0.28f, -18f, 1f, 0, 0, 0) };
        default: return null;
      }
    }
    FlPose FmPose(out float z, out float slope) {
      var k = FmKeys(); int i = 0; while (i < k.Length - 2 && fmT >= k[i + 1][0]) i++;
      float u = Fm01(fmT, k[i][0], k[i + 1][0]); if (!(fmLook == "vault" && i == 3)) u = u * u * (3f - 2f * u); var a = k[i]; var b = k[i + 1]; Func<int, float> m = j => Mathf.Lerp(a[j], b[j], u);
      z = m(5); slope = m(6); return new FlPose { A = m(1), Bx = m(2), Len = m(3), Ext = m(4), Glow = 0.8f };
    }
    public static bool FmOwnPose => fmLook != null && fmLook != "today" && fmLook != "zero";
    /// Where the body is, how high, and where it faces.
    public static V2 FmBody(float t) => fmHome + X * (fmLook == "skewer" ? 14f * Fm01(t, 0.14f, 0.2f) + 14f * Fm01(t, 0.63f, 0.7f) + 92f * FlEo(Fm01(t, 1.7f, 1.88f)) : fmLook == "vault" ? 185f * Fm01(t, 1.16f, 1.6f) : fmLook == "charge" ? 300f * FmRun(t) : 0f);
    static float FmRun(float t) { float u = Fm01(t, 0.45f, 1.1f); return u * u * (1.6f - 0.6f * u); }
    public static float FmUp => fmLook == "vault" ? 92f * 4f * Fm01(fmT, 1.16f, 1.6f) * (1f - Fm01(fmT, 1.16f, 1.6f)) : 0f;
    public static float FmAim(float t) => fmLook == "skewer" && t > 1.5f && t < 1.72f ? 0.35f : 0f;

    /// Foes: base spot; hits: when, who, what (1 chill, 2 freeze, 3 shatter), shove.
    public static readonly Dictionary<string, V2[]> FmFoes = new Dictionary<string, V2[]> {
      ["today"] = new[] { new V2(120f, -60f), new V2(150f, 40f), new V2(200f, -10f) }, ["zero"] = new[] { new V2(130f, -60f), new V2(200f, 40f), new V2(-90f, -70f), new V2(90f, 100f) },
      ["skewer"] = new[] { new V2(165f, 6f), new V2(225f, 34f), new V2(240f, -36f), new V2(300f, 4f) }, ["garden"] = new[] { new V2(120f, -62f), new V2(140f, 48f), new V2(195f, -8f), new V2(235f, 60f) },
      ["vault"] = new[] { new V2(140f, -44f), new V2(150f, 40f), new V2(245f, -30f), new V2(250f, 44f) }, ["charge"] = new[] { new V2(150f, -20f), new V2(205f, 22f), new V2(262f, -4f) },
      ["hurl"] = new[] { new V2(225f, -44f), new V2(310f, -30f), new V2(290f, 48f), new V2(215f, 40f) }, ["rampart"] = new[] { new V2(270f, -80f), new V2(300f, 0f), new V2(265f, 84f) } };
    public static readonly Dictionary<string, float[][]> FmHits = new Dictionary<string, float[][]> {
      ["today"] = new[] { Fh(0.3f, 0, 1), Fh(0.3f, 1, 1), Fh(0.3f, 2, 1), Fh(0.64f, 0, 1), Fh(0.64f, 1, 1), Fh(0.64f, 2, 1), Fh(1.06f, 0, 2), Fh(1.06f, 1, 2), Fh(1.75f + 0.2f, 0, 3), Fh(1.95f, 1, 3), Fh(1.95f, 2, 3) },
      ["zero"] = Enumerable.Range(0, 4).SelectMany(i => new[] { Fh(1.0f, i, 2), Fh(1.7f, i, 3) }).ToArray(),
      ["skewer"] = new[] { Fh(0.2f, 0, 1, 12f), Fh(0.55f, 1, 1, 12f), Fh(0.7f, 2, 1, 12f), Fh(0.55f, 0, 1, 6f), Fh(1.02f, 1, 1), Fh(1.05f, 0, 2), Fh(1.08f, 2, 1), Fh(1.8f, 0, 3), Fh(1.83f, 1, 2, 10f, 26f), Fh(1.83f, 2, 2, 10f, -26f), Fh(1.86f, 3, 2, 30f) },
      ["garden"] = new[] { Fh(0.24f, 0, 1), Fh(0.27f, 2, 1), Fh(0.3f, 1, 1), Fh(0.55f, 1, 1), Fh(0.58f, 2, 1), Fh(0.6f, 0, 1), Fh(0.56f, 3, 1), Fh(1.05f, 2, 2), Fh(1.05f, 1, 2), Fh(1.07f, 0, 2), Fh(1.1f, 3, 2), Fh(1.83f, 0, 3), Fh(1.86f, 1, 3), Fh(1.94f, 2, 3), Fh(2.02f, 3, 3) },
      ["vault"] = new[] { Fh(0.24f, 0, 1), Fh(0.3f, 1, 1), Fh(0.66f, 0, 1, 14f), Fh(0.76f, 1, 1, 14f), Fh(0.86f, 0, 2), Fh(0.92f, 1, 2), Fh(1.62f, 0, 3), Fh(1.62f, 1, 3), Fh(1.62f, 2, 2, 34f, -16f), Fh(1.62f, 3, 2, 34f, 18f) },
      ["charge"] = new[] { Fh(1.12f, 0, 2), Fh(1.12f, 1, 2), Fh(1.12f, 2, 2), Fh(1.42f, 0, 3), Fh(1.45f, 1, 3), Fh(1.48f, 2, 3) },
      ["hurl"] = Enumerable.Range(0, 4).SelectMany(i => new[] { Fh(0.95f, i, 2), Fh(1.78f, i, 3) }).ToArray(),
      ["rampart"] = new[] { Fh(2.2f, 0, 2, 34f, -12f), Fh(2.2f, 1, 2, 38f), Fh(2.2f, 2, 2, 34f, 12f) } };
    static float[] Fh(float t, int foe, int what, float dx = 0f, float dy = 0f) => new[] { t, foe, what, dx, dy };
    public static float FmEnd => fmLook == "today" ? 2.9f : fmLook == "zero" ? 2.7f : fmLook == "charge" ? 2.2f : 3f;

    // ---- pieces
    void FmHoop(Vector3 c, V2 dir, float r, float w, Rgba col) {
      V2 s = dir.Orthogonal(); Vector3 p = c + new Vector3(s.X, s.Y, 0f) * r;
      for (int i = 1; i <= 20; i++) { float a = MathX.Tau * i / 20f; Vector3 q = c + new Vector3(s.X, s.Y, 0f) * (Mathf.Cos(a) * r) + new Vector3(0f, 0f, Mathf.Sin(a) * r); if (q.z > 0.5f || p.z > 0.5f) EfStick(p, q, w, w, col, col); p = q; }
    }
    /// Two strands of frost wound round a line, from x0 to x1 along `d`.
    void FmTwine(V2 o, V2 d, float x0, float x1, float z, float r, float spin, float a) {
      V2 s = d.Orthogonal(); for (int k = 0; k < 2; k++) { Vector3 p = default(Vector3); for (int i = 0; i <= 26; i++) { float u = i / 26f, an = spin + k * MathX.Pi + u * 9f, w = r * (1.15f - 0.9f * u); Vector3 q = Fm3(o + d * Mathf.Lerp(x0, x1, u) + s * (Mathf.Cos(an) * w), z + Mathf.Sin(an) * w); if (i > 0) EfStick(p, q, 2.6f * (0.3f + u), 2.6f * (0.3f + u), FlRim.WithAlpha(a * u), FlIce.WithAlpha(a * u)); p = q; } }
    }
    /// A thrust: a spear of ice shot out along `d`, hoops off its point, frost on the floor under it.
    void FmThrust(V2 o, V2 d, float reach, float age, float half, int seed) {
      if (age < 0f || age > 0.6f) return; float k = FlEo(age / 0.07f), a = 1f - Fm01(age, 0.12f, 0.3f); V2 n = d.Orthogonal();
      EfBegin(o); EfDown(); float fa = 1f - Fm01(age, 0.2f, 0.6f); VQuad(o + d * 30f - n * half, FlIce.WithAlpha(0f), o + d * 30f + n * half, FlIce.WithAlpha(0f), o + d * (reach * k) + n * (half * 0.5f), FlRim.WithAlpha(0.5f * fa), o + d * (reach * k) - n * (half * 0.5f), FlRim.WithAlpha(0.5f * fa)); EfUp(); EfEnd();
      if (a > 0f) { EfCrystal(Fm3(o + d * 50f, 20f), Fm3(o + d * (reach * k), 20f), half * (0.5f + 0.5f * a), FlDeep.Mix(FlMid, 0.5f).WithAlpha(a), FlMid.Mix(FlTip, 0.4f).WithAlpha(a), 0.72f, 0.3f); FmTwine(o, d, 40f, reach * k, 20f, half * 2.1f, age * 26f + seed, a);
        for (int i = 0; i < 2; i++) FmHoop(Fm3(o + d * (reach * k * (0.62f + 0.24f * i)), 20f), d, (half * 1.3f + 60f * age) * (1f - 0.25f * i), 2.6f * a, FlRim.WithAlpha(a * 0.9f)); }
      EfBegin(o); for (int i = 0; i < 6; i++) FlShards(o + d * (reach * (0.45f + 0.1f * i)), age - 0.05f, 2, 150f, seed * 31f + i * 5f, 3.4f, d.Angle, 1.6f); EfEnd();
    }
    void FmSpike(V2 at, float h, float ang, int seed, float a = 1f) { EfBegin(at); EfIceSpike(at, h, ang, a, seed, FlDeep, FlMid); EfEnd(); }
    /// A burst of ice on the floor: a flash, two rings standing up, shards.
    void FmBurst(V2 at, float R, float age, int seed, int shards) {
      if (age < 0f || age > 1f) return; float k = Fm01(age, 0f, 0.34f), e = FlEo(k); EfBegin(at); EfDown();
      FanGradient(at, R, new Rgba(0.85f, 0.97f, 1f, 0.5f * (1f - Fm01(age, 0f, 0.9f))), new Rgba(0.5f, 0.8f, 1f, 0.05f * (1f - Fm01(age, 0f, 0.9f))), 32); if (k < 1f) Arc(at, R * e, 4f * (1f - k) + 1f, FlRim.WithAlpha(1f - k), 48); EfUp();
      if (k < 1f) { EfWave(at, R * e, 34f * (1f - k) + 6f, FlRim.WithAlpha(0.8f * (1f - k)), 48); EfWave(at, R * 0.6f * e, 50f * (1f - k), FlIce.WithAlpha(0.55f * (1f - k)), 40); }
      FlShards(at, age, shards, R * 3.2f, seed * 3f, 5.5f); EfEnd(); if (age < 0.16f) EfPuff(at, 18f, R * 0.4f * (0.5f + age * 4f), new Rgba(0.95f, 1f, 1f, 0.8f * (1f - age / 0.16f)));
    }
    void FmRimeOn(V2 at, float r, float a, int seed) { EfBegin(at); FlRime(at, r, a, seed); EfEnd(); }
    /// A lance of its own in the world, tail to tip.
    void FmLance(Vector3 tail, Vector3 tip, float a = 1f) {
      Vector3 d = tip - tail, g = tail + d * 0.42f; EfStick(tail, g, 6f, 6f, FlHaft.WithAlpha(a), FlHaft.Mix(FlRim, 0.3f).WithAlpha(a)); EfStick(g - d * 0.02f, g + d * 0.05f, 15f, 9f, FlRim.WithAlpha(a), FlIce.WithAlpha(a)); EfCrystal(g, tip, 8.5f, FlDeep.Mix(FlMid, 0.4f).WithAlpha(a), FlMid.Mix(FlTip, 0.4f).WithAlpha(a), 0.6f, 0.6f);
    }
    /// An enemy shot flying in from the right, stopped at `x` at time `hit`.
    void FmShotIn(V2 stop, V2 from, float hit, float t, int seed) {
      float a = t - hit; V2 d = (stop - from).Normalized(); if (a < 0f && a > -0.7f) { V2 p = stop + d * (a * 330f); EfPuff(p, 20f, 12f, FmShot.WithAlpha(0.35f)); EfBall(p, 20f, 6f, FmShot); EfBall(p, 21f, 3f, new Rgba(1f, 0.9f, 0.7f)); }
      if (a >= 0f && a < 0.3f) { float k = a / 0.3f; EfPuff(stop, 20f, 10f + 16f * k, FlRim.WithAlpha(0.8f * (1f - k))); for (int i = 0; i < 6; i++) { V2 q = V2.FromAngle(FmH(seed + i) * 3f - 1.5f); EfStick(Fm3(stop + q * (30f * k), 20f + 14f * FmH(i + seed)), Fm3(stop + q * (30f * k + 9f), 20f + 18f * FmH(i + seed)), 2.4f * (1f - k), 0.4f, FmShot, FlRim); } }
    }

    // ---- the looks
    void FmSkewer(float t) {
      FmThrust(FmBody(0.2f), V2.FromAngle(-0.05f), 232f, t - 0.15f, 8f, 1); FmThrust(FmBody(0.55f), V2.FromAngle(0.2f), 232f, t - 0.5f, 7f, 2); FmThrust(FmBody(0.7f), V2.FromAngle(-0.16f), 245f, t - 0.65f, 7f, 3);
      V2 b = fmHome + X * 28f; float c = t - 0.95f; if (c > 0f && c < 0.55f) { EfBegin(b); FlFrostArc(b, 30f, 176f, 1.42f, Mathf.Lerp(1.42f, -1.55f, FlEio(c / 0.17f)), 1f - FlSeg(c, 0.2f, 0.54f)); FlSweepShards(b, 0f, 1.42f, -1.55f, c, 0.17f, 1f, 7f, -1f); EfEnd(); }
      float w = Fm01(t, 1.3f, 1.7f); if (w > 0f && t < 1.72f) for (int i = 0; i < 16; i++) { float u = MathX.Fmod(FmH(i) + t * 2.6f, 1f); V2 p = b + X * (30f + 10f * u) + V2.FromAngle(FmH(i + 20) * MathX.Tau) * (70f * (1f - u)); EfShard(Fm3(p, 20f + 26f * (FmH(i + 40) - 0.4f) * (1f - u)), 3.6f, t * 9f + i, FlRim.WithAlpha(w * u)); }  // frost drawn to the point
      float d = t - 1.74f; if (d < 0f) return; V2 o = fmHome + X * 40f; const float L = 370f;
      float fade = 1f - Fm01(t, 2.6f, 3f), run = FlEo(d / 0.14f) * L;
      EfBegin(o); EfDown(); VQuad(o + new V2(20f, -8f), FlRim.WithAlpha(0.2f * fade), o + new V2(20f, 8f), FlRim.WithAlpha(0.2f * fade), o + new V2(run, 26f), FlRim.WithAlpha(0.55f * fade), o + new V2(run, -26f), FlRim.WithAlpha(0.55f * fade)); EfUp(); EfEnd();
      if (d < 0.34f) { float a = 1f - Fm01(d, 0.14f, 0.34f); for (int j = -2; j <= 2; j++) { float y = j * 11f, back = Mathf.Abs(j) * 0.17f; EfCrystal(Fm3(o + new V2(Mathf.Min(run, 105f + 14f * Mathf.Abs(j)), y * 0.4f), 20f), Fm3(o + new V2(run * (1f - back), y), 22f + (j == 0 ? 6f : 0f)), (j == 0 ? 14f : 8f) * (0.4f + 0.6f * a), FlDeep.WithAlpha(a), FlMid.Mix(FlTip, j == 0 ? 0.25f : 0f).WithAlpha(a), 0.5f, 0.3f); } FmTwine(o, X, Mathf.Min(run, 110f), run, 22f, 34f, d * 30f, a); for (int i = 0; i < 4; i++) FmHoop(Fm3(o + X * (run * (0.42f + 0.16f * i)), 22f), X, (20f + 130f * d) * (1f - 0.12f * i), 3.4f * a, FlRim.WithAlpha(a)); }
      for (int i = 0; i < 11; i++) for (int s = -1; s <= 1; s += 2) { float x = 60f + i * 30f, at = 0.03f + i * 0.012f, up = TombBack(Fm01(d, at, at + 0.12f)) * (1f - Fm01(d, 0.78f + i * 0.012f, 0.84f + i * 0.012f)); if (up > 0f) FmSpike(o + new V2(x, s * (15f + 9f * FmH(i * 2 + s + 1))), (26f + 3.4f * i + 10f * FmH(i + 50 * s + 50)) * up, s * (1.15f + 0.3f * FmH(i)), i * 2 + s + 1); EfBegin(o + X * x); FlShards(o + new V2(x, s * 18f), d - 0.8f - i * 0.012f, 3, 130f, i * 9f + s, 4f); FlShards(o + new V2(x, s * 10f), d - at, 2, 220f, i * 5f + s, 4f, s * 1.5f, 1f); EfEnd(); }
      FmBurst(o + X * L, 60f, d - 0.1f, 5, 18);
    }

    static readonly V2[] FmPlants = { V2.FromAngle(-0.95f) * 112f, V2.FromAngle(-0.05f) * 118f, V2.FromAngle(0.85f) * 112f, V2.FromAngle(0.52f) * 188f, V2.FromAngle(-0.42f) * 186f, new V2(150f, 0f), new V2(200f, 22f), new V2(250f, 6f), new V2(262f, 74f) };
    static readonly float[] FmPlantAt = { 0.24f, 0.28f, 0.33f, 0.57f, 0.64f, 1.03f, 1.06f, 1.1f, 1.13f };
    void FmGarden(float t) {
      V2 b = fmHome; float wave = Mathf.Max(0f, t - 1.66f) * 820f, glow = Fm01(t, 1.35f, 1.64f);
      for (int i = 0; i < FmPlants.Length; i++) {
        V2 p = b + FmPlants[i]; float boom = 1.66f + FmPlants[i].Length / 820f, a = t - boom; float up = TombBack(Fm01(t, FmPlantAt[i], FmPlantAt[i] + 0.16f));
        if (t < FmPlantAt[i]) continue; FmRimeOn(p, 34f, a < 0f ? 1f : 1f - Fm01(a, 0f, 0.9f), i);
        if (a < 0f) { FmSpike(p, (40f + 9f * (i % 3)) * up * (1f + 0.12f * glow * Mathf.Sin(t * 60f + i)), FmPlants[i].Angle, i); if (glow > 0f) EfPuff(p, 22f, 26f, FlRim.WithAlpha(0.5f * glow)); }
        else FmBurst(p, 70f, a, i, 16);
      }
      float c0 = t - 0.15f, c1 = t - 0.5f; EfBegin(b);
      if (c0 > 0f && c0 < 0.52f) { FlFrostArc(b, 26f, 178f, -1.45f, Mathf.Lerp(-1.45f, 1.4f, FlEio(c0 / 0.18f)), 1f - FlSeg(c0, 0.2f, 0.52f)); FlSweepShards(b, 0f, -1.45f, 1.4f, c0, 0.18f, 1f, 3f, 1f); }
      if (c1 > 0f && c1 < 0.54f) { FlFrostArc(b, 30f, 200f, 1.42f, Mathf.Lerp(1.42f, -1.55f, FlEio(c1 / 0.17f)), 1f - FlSeg(c1, 0.2f, 0.54f)); FlSweepShards(b, 0f, 1.42f, -1.55f, c1, 0.17f, 1f, 5f, -1f); }
      FlShards(b + X * 60f, t - 1.02f, 12, 200f, 9f, 4f, 0f, 1.6f);
      if (wave > 0f && wave < 330f) { float a = 1f - wave / 330f; EfDown(); Arc(b, wave, 4f, Rgba.White.WithAlpha(a), 64); EfUp(); EfWave(b, wave, 26f * a + 6f, FlRim.WithAlpha(0.8f * a), 56); }
      if (glow > 0f && t < 1.66f) { EfDown(); foreach (V2 p in FmPlants) Line(b + X * 20f, b + p, 2f, FlRim.WithAlpha(0.55f * glow)); EfUp(); FlRune(b, 46f * glow, glow * 0.9f, t); } EfEnd(); FmBurst(b + X * 16f, 46f, t - 1.66f, 41, 8);
    }

    void FmVault(float t) {
      V2 b = fmHome; float c0 = t - 0.15f; if (c0 > 0f && c0 < 0.52f) { EfBegin(b); FlFrostArc(b, 26f, 178f, -1.45f, Mathf.Lerp(-1.45f, 1.4f, FlEio(c0 / 0.18f)), 1f - FlSeg(c0, 0.2f, 0.52f)); FlSweepShards(b, 0f, -1.45f, 1.4f, c0, 0.18f, 1f, 3f, 1f); EfEnd(); }
      float k = Fm01(t, 0.5f, 1.02f); if (k > 0f && t < 1.2f) {  // the windmill: a wheel of frost whirled ahead of you
        float a = Mathf.Min(1f, k * 6f) * (1f - Fm01(t, 1f, 1.2f)), an = 1.6f + MathX.Tau * 2.75f * k; EfBegin(b); for (int j = 0; j < 2; j++) FlFrostArc(b + X * 12f, 30f, 122f, an + j * MathX.Pi - 2.2f, an + j * MathX.Pi, a * 0.9f); EfEnd();
        for (int i = 0; i < 14; i++) { float u = MathX.Fmod(FmH(i) + t * 3f, 1f); EfShard(Fm3(b + X * 12f + V2.FromAngle(an - 0.5f - i) * (60f + 90f * u), 18f + 30f * u), 3.6f, t * 12f + i, FlRim.WithAlpha(a * (1f - u))); } }
      FmShotIn(b + new V2(126f, -4f), b + new V2(420f, -20f), 0.68f, t, 3); FmShotIn(b + new V2(120f, 30f), b + new V2(420f, 80f), 0.84f, t, 9); FmShotIn(b + new V2(118f, -34f), b + new V2(420f, -90f), 0.96f, t, 15);
      float p = Fm01(t, 1.16f, 1.6f); if (t > 1.14f) { FmBurst(b + X * 62f, 36f, t - 1.14f, 21, 8); }
      if (p > 0f && p < 1f) { Vector3 q = default(Vector3); for (int i = 0; i <= 14; i++) { float u = Mathf.Max(0f, p - i * 0.035f); Vector3 r = Fm3(b + X * (185f * u + 24f), 26f + 92f * 4f * u * (1f - u)); if (i > 0) EfStick(q, r, 11f * (1f - i / 15f), 11f * (1f - i / 14f), FlRim.WithAlpha(0.75f * (1f - i / 15f)), FlIce.WithAlpha(0.6f * (1f - i / 14f))); q = r; }
        V2 m = b + X * 185f; EfBegin(m); EfDown(); Circle(m, 130f, FlMid.WithAlpha(0.12f), 48); Arc(m, 130f, 2.5f, FlRim.WithAlpha(0.8f), 56); Arc(m, 130f * (1f - p), 2.5f, Rgba.White, 40); EfUp(); EfEnd(); }
      float d = t - 1.6f; if (d < 0f) return; V2 o = b + X * 185f; FmRimeOn(o, 140f, 1f - Fm01(d, 0.9f, 1.4f), 4); FmBurst(o, 130f, d, 8, 34);
      for (int ring = 0; ring < 2; ring++) for (int i = 0; i < 9 + ring * 6; i++) { int n = 9 + ring * 6; float an = (i + 0.3f * FmH(i + ring * 30)) * MathX.Tau / n + ring * 0.2f, at = 0.02f + ring * 0.07f, up = TombBack(Fm01(d, at, at + 0.13f)) * (1f - Fm01(d, 0.8f + 0.06f * ring, 0.88f + 0.06f * ring)); V2 s = o + V2.FromAngle(an) * (60f + 52f * ring); if (up > 0f) FmSpike(s, (30f + 18f * ring + 9f * FmH(i + 9)) * up, an, i + ring * 20); EfBegin(s); FlShards(s, d - 0.82f - 0.06f * ring, 3, 130f, i * 7f + ring, 4f); EfEnd(); }
    }

    void FmCharge(float t) {
      V2 b = FmBody(t); float g = Fm01(t, 0.3f, 0.9f), off = t - 1.12f; int n = (int)((b.X - fmHome.X) / 20f);
      for (int i = 0; i <= n; i++) { V2 p = fmHome + X * (i * 20f); float born = 0f; for (float q = 0.45f; q < 1.1f; q += 0.02f) if (300f * FmRun(q) >= i * 20f) { born = q; break; } float a = 1f - Fm01(t - born, 0.7f, 1.1f); if (a <= 0f || born == 0f && i > 0) continue; FmRimeOn(p, 30f, a * 0.8f, i); for (int s = -1; s <= 1; s += 2) FmSpike(p + new V2(0f, s * (30f + 8f * FmH(i * 2 + s + 1))), (15f + 0.9f * i + 8f * FmH(i + 30)) * TombBack(Fm01(t, born + 0.04f, born + 0.16f)) * Mathf.Min(1f, a * 3f), s * 1.9f, i * 2 + s + 1); }
      if (off < 0f && g > 0f) {  // the ram: a prow of ice grown on the lance
        Vector3 c = Fm3(b + X * 40f, 22f); float s = 0.35f + 0.65f * FlEo(g); Rgba lo = FlDeep, hi = FlMid.Mix(FlTip, 0.1f);
        for (int j = 0; j < 7; j++) { float y = (j - 3) / 3f; V2 d = V2.FromAngle(y * 0.5f); Vector3 tip = Fm3(b + X * (40f + (92f - 46f * y * y) * s) + new V2(0f, y * 46f * s), 24f + 8f * (1f - y * y)), foot = Fm3(b + new V2(26f - 16f * y * y, y * 30f * s), 6f + 8f * (1f - Mathf.Abs(y))); EfCrystal(foot, tip, (15f - 4f * Mathf.Abs(y)) * s, lo, hi, 0.5f, 0.75f); }
        if (t > 0.45f) { for (int j = 0; j < 3; j++) { float u = MathX.Fmod(t * 4f + j / 3f, 1f); FmHoop(Fm3(b + X * (130f - 150f * u), 24f), X, 18f + 46f * u, 3f * (1f - u), FlRim.WithAlpha(0.8f * (1f - u))); }
          for (int i = 0; i < 18; i++) { float u = MathX.Fmod(FmH(i) + t * 3.4f, 1f), y = (FmH(i + 60) - 0.5f) * 80f; Vector3 q = Fm3(b + new V2(110f - 190f * u, y * (0.4f + u)), 10f + 40f * FmH(i + 20)); EfStick(q, q - new Vector3(26f, 0f, 0f), 2.6f * (1f - u), 0.3f, FlRim.WithAlpha(1f - u), FlIce.WithAlpha(0f)); } } }
      FmShotIn(fmHome + new V2(210f, 4f), fmHome + new V2(520f, 10f), 0.8f, t, 4); FmShotIn(fmHome + new V2(300f, -20f), fmHome + new V2(560f, -40f), 0.95f, t, 11);
      if (off >= 0f) { V2 o = fmHome + X * 385f; FmBurst(o, 125f, off, 3, 30); for (int i = 0; i < 13; i++) { float an = -1.25f + 2.5f * i / 12f, up = TombBack(Fm01(off, 0.02f, 0.14f)) * (1f - Fm01(off, 0.62f, 0.7f)); if (up > 0f) FmSpike(o + V2.FromAngle(an) * 78f - X * 30f, (34f + 18f * FmH(i)) * up, an, i); } }
    }

    void FmHurl(float t) {
      V2 at = fmHome + X * 268f; Vector3 hand = Fm3(fmHome + X * 40f, 40f); float f = Fm01(t, 0.6f, 0.86f); Func<float, Vector3> way = u => Fm3(V2.Lerp(fmHome + X * 40f, at, u), Mathf.Lerp(40f, 10f, u) + 34f * 4f * u * (1f - u) * 0.6f);
      if (t < 0.6f) { float w = Fm01(t, 0.2f, 0.5f); EfBegin(at); EfDown(); Circle(at, 110f, FlMid.WithAlpha(0.12f * w), 40); Arc(at, 110f, 2.5f, FlRim.WithAlpha(0.8f * w), 48); EfUp(); EfEnd(); EfPuff(Fm3(fmHome, 0f).x < 0f ? at : fmHome + X * 30f, 44f, 18f * w, FlRim.WithAlpha(0.4f * w)); return; }
      float hit = t - 0.86f, back = t - 1.75f;
      if (hit < 0f) { Vector3 p = way(f), q = way(Mathf.Min(1f, f + 0.05f)) - way(Mathf.Max(0f, f - 0.05f)); q = q.normalized; FmLance(p - q * 95f, p + q * 15f); Vector3 o = p; for (int i = 1; i <= 14; i++) { Vector3 r = way(Mathf.Max(0f, f - i * 0.04f)) - q * 60f; if (i > 1) EfStick(o, r, 14f * (1f - i / 15f), 13f * (1f - i / 14f), FlRim.WithAlpha(0.7f * (1f - i / 15f)), FlIce.WithAlpha(0.5f * (1f - i / 14f))); o = r; } FmHoop(p, X, 16f + 14f * f, 2.6f, FlRim.WithAlpha(0.9f)); return; }
      if (back < 0f) {
        float sink = 1f - FlEo(hit / 0.12f), sh = Mathf.Sin(hit * 70f) * 5f * Mathf.Max(0f, 1f - hit * 4f), pull = Fm01(t, 1.6f, 1.75f); FmRimeOn(at, 118f, 1f, 6); EfBegin(at); FlRune(at, 104f * FlEo(hit / 0.25f), 0.85f, t * 0.7f); EfDown(); Arc(at, 110f, 2.5f, FlRim.WithAlpha(0.7f), 48); EfUp(); EfEnd();
        FmLance(Fm3(at + new V2(-52f, sh - 8f), 92f + 10f * pull + 10f * sink), Fm3(at, 1f)); if (pull > 0f) EfPuff(at, 50f, 60f * pull, FlRim.WithAlpha(0.6f * pull));
        for (int i = 0; i < 22; i++) { float u = MathX.Fmod(FmH(i) + t * 0.8f, 1f), an = i * 2.4f + t * 3.2f; EfShard(Fm3(at + V2.FromAngle(an) * (40f + 62f * FmH(i + 40)), 4f + 60f * u), 3.2f, t * 6f + i, FlRim.WithAlpha(Mathf.Sin(u * MathX.Pi) * Mathf.Min(1f, hit * 5f))); }
      }
      for (int i = 0; i < 14; i++) { float an = i * MathX.Tau / 14f + 0.25f * FmH(i), up = TombBack(Fm01(hit, 0.03f, 0.18f)) * (1f - Fm01(back, 0f, 0.05f)); if (up > 0f) FmSpike(at + V2.FromAngle(an) * 100f, (22f + 16f * FmH(i + 5)) * up, an, i); EfBegin(at); FlShards(at + V2.FromAngle(an) * 95f, back, 3, 170f, i * 7f, 4f); EfEnd(); }
      FmBurst(at, 110f, hit, 2, 18); FmBurst(at, 118f, back, 7, 36);
      float r01 = Fm01(back, 0.02f, 0.27f); if (back > 0f && r01 < 1f) { V2 p = V2.Lerp(at, fmHome + X * 30f, r01 * r01 * 0.5f + r01 * 0.5f); float a = -t * 30f; Vector3 c = Fm3(p, 30f), s = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0.1f) * 50f; FmLance(c - s, c + s); EfBegin(p); FlFrostArc(p, 14f, 54f, a + 2.4f, a, 0.9f); FlFrostArc(p, 14f, 54f, a + 2.4f + MathX.Pi, a + MathX.Pi, 0.7f); EfDown(); Line(at, p, 10f, FlRim.WithAlpha(0.35f)); EfUp(); EfEnd(); }
      if (back > 0.25f) FmBurst(fmHome + X * 26f, 34f, back - 0.27f, 12, 6);
      if (t > 0.72f && t < 1.1f) for (int i = 0; i < 12; i++) { float u = MathX.Fmod(FmH(i) + t * 3f, 1f); EfShard(Fm3(fmHome + X * (20f + 60f * FmH(i + 8)) + V2.FromAngle(FmH(i + 3) * MathX.Tau) * (34f * (1f - u)), 22f), 3f, t * 8f + i, FlRim.WithAlpha(u)); }  // a new one grows in your hands
    }

    void FmRampart(float t) {
      V2 b = fmHome; float go = t - 2.0f; const float R = 112f; const int n = 13; FmBurst(b + X * 78f, 40f, t - 0.42f, 5, 10);
      if (t < 0.42f) return; float fly = go < 0f ? 0f : FlEo(go / 0.45f) * 235f, fa = 1f - Fm01(go, 0.3f, 0.5f), hum = Fm01(t, 1.75f, 2f);
      float[] hits = { 0.95f, 1.15f, 1.32f, 1.5f, 1.68f }, ys = { -0.35f, 0.3f, -0.05f, 0.75f, -0.8f }; float A = 1.2f;
      if (go < 0f) { EfBegin(b); EfDown(); for (int i = 0; i < n; i++) { float an = -A + 2f * A * i / (n - 1); FlRime(b + V2.FromAngle(an) * R, 30f, Fm01(t, 0.5f, 0.7f), i, i % 3 == 0); } EfUp(); EfEnd(); }
      if (fa > 0f) for (int i = 0; i < n; i++) {
        float y = (i - (n - 1) / 2f) / ((n - 1) / 2f), an = y * A, born = 0.44f + 0.2f * Mathf.Abs(y), up = TombBack(Fm01(t, born, born + 0.16f)); if (up <= 0f) continue; V2 d = V2.FromAngle(an), p = b + d * (R + fly); float h = (62f + 16f * FmH(i + 3)) * up, flash = 0f;
        for (int j = 0; j < hits.Length; j++) { float a = t - hits[j]; if (a >= 0f && a < 0.25f) flash = Mathf.Max(flash, (1f - a / 0.25f) * Mathf.Max(0f, 1f - Mathf.Abs(an - ys[j]) * 3.2f)); }
        Rgba lo = FlDeep.Mix(FlMid, 0.35f + 0.6f * Mathf.Max(flash, hum * 0.6f)).WithAlpha(fa), hi = FlMid.Mix(FlTip, 0.3f + 0.7f * Mathf.Max(flash, hum * 0.7f)).WithAlpha(fa); V2 s = d.Orthogonal();
        if (go < 0f) { EfCrystal(Fm3(p, 0f), Fm3(p + d * (9f + 6f * FmH(i)) + s * (5f * (FmH(i + 9) - 0.5f)), h), 14.5f, lo, hi, 0.72f, 0.95f, 0.75f, 6); if (i % 2 == 0) EfCrystal(Fm3(p + d * 13f + s * 9f, 0f), Fm3(p + d * 28f + s * 14f, h * 0.45f), 7f, lo, hi); }
        else { EfCrystal(Fm3(p - d * 32f, 22f), Fm3(p + d * 32f, 22f), 10f, lo, hi, 0.6f, 0.4f); EfStick(Fm3(p - d * 30f, 22f), Fm3(p - d * (30f + 70f * fa), 22f), 9f, 0.5f, FlRim.WithAlpha(0.7f * fa), FlIce.WithAlpha(0f)); }
        if (go >= 0f && i % 2 == 0) { EfBegin(b + d * R); FlShards(b + d * R, go, 4, 220f, i * 5f, 5f, an, 1.4f); EfEnd(); }
      }
      if (go < 0f) for (int j = 0; j < hits.Length; j++) { V2 d = V2.FromAngle(ys[j]); FmShotIn(b + d * (R + 20f), b + d * (R + 20f) + new V2(300f, -60f + 26f * j), hits[j], t, j * 11); }
      float c = t - 1.92f; if (c > 0f && c < 0.52f) { EfBegin(b); FlFrostArc(b, 26f, 178f, -1.45f, Mathf.Lerp(-1.45f, 1.4f, FlEio(c / 0.18f)), 1f - FlSeg(c, 0.2f, 0.52f)); EfEnd(); } if (go > 0f && go < 0.4f) { EfBegin(b); EfWave(b, R + fly, 30f * (1f - go / 0.4f), FlRim.WithAlpha(0.8f * (1f - go / 0.4f)), 40, -A, 2f * A); EfEnd(); }
    }

    void DrawFrostMock(float t0) {
      switch (fmLook) { case "skewer": FmSkewer(fmT); break; case "garden": FmGarden(fmT); break; case "vault": FmVault(fmT); break; case "charge": FmCharge(fmT); break; case "hurl": FmHurl(fmT); break; case "rampart": FmRampart(fmT); break; }
    }
  }
}
static partial class Shot {
  static bool FrostClip(string name, Action frame) {
    var env = Environment.GetEnvironmentVariable("FROSTMOCK"); if (env == null) return false;
    var q = env.Split(','); string look = q[0]; int every = q.Length > 1 ? int.Parse(q[1]) : 2; var inv = System.Globalization.CultureInfo.InvariantCulture;
    string only = Environment.GetEnvironmentVariable("BALLAT"); float[] at = only == null ? null : only.Split(',').Select(x => float.Parse(x, inv)).ToArray();
    const BindingFlags inst = BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance; var g = host.Game; g.Bot = false;
    g.Enemies.Clear(); g.Bullets.Clear(); g.Zones.Clear(); g.Orbs.Clear(); g.Coins.Clear(); g.Loots.Clear(); g.Patches.Clear(); g.Props.Clear(); g.Minions.Clear(); g.Effects.Clear(); g.RoomsUp = false; g.Layout = LayoutId.Open; g.LayoutAge = 5f;
    V2 home = new V2(640f, 460f), gone = new V2(150f, 820f); foreach (var p in g.Players.Values) if (p != me) p.Pos = p.Disp = gone;
    me.Kit = Kit.Elementalist; me.Role = Role.Tank; me.Def = Defs.Get(Role.Tank); me.Weapon = Defs.WeaponOf(WeaponId.FrostLance); me.MaxHp = me.Hp = me.Def.Hp; me.Pos = me.Disp = home; foreach (var sl in me.Slots) sl.Id = AbilityId.None;
    var spots = ArenaApp.FmFoes[look]; var hits = ArenaApp.FmHits[look]; var foes = new List<Enemy>();
    foreach (var s in spots) { var e = (Enemy)typeof(Game).GetMethod("SpawnEnemyAt", inst).Invoke(g, new object[] { EnemyType.Grunt, home + s, 0f, 0, false }); e.SpawnT = 0f; e.Spawning = false; e.Pos = e.Disp = home + s; e.Ang = MathX.Pi; e.Hp = e.MaxHp = 1e6f; foes.Add(e); }
    ArenaApp.fmLook = look; ArenaApp.fmHome = home; var set = new Action<string, object>((k, v) => typeof(ArenaApp).GetField(k, f2).SetValue(app, v)); V2 cam = home + new V2(look == "zero" ? 30f : look == "charge" ? 210f : 165f, 0f);
    Input.mousePosition = new Vector3(-400f, 360f, 0f); Graphics.Card = (m, x, y, z) => { }; for (int i = 0; i < 100; i++) { Time.time += 0.05f; Time.unscaledTime += 0.05f; Time.deltaTime = Time.unscaledDeltaTime = 0.05f; Time.frameCount++; set("camFocus", cam); frame(); GL.Tris.Clear(); GUI.Log.Clear(); } Graphics.Card = null; float t0 = Time.time; int n = 0;
    float zoom = float.Parse(Environment.GetEnvironmentVariable("BALLZOOM") ?? (look == "zero" ? "1.6" : "2.1"), inv); float[] steps = { 0.2f, 0.54f, 0.88f, 1.28f, 1.7f };
    for (int i = 0; i / 60f < ArenaApp.FmEnd; i++) {
      float t = i / 60f; bool shown = at != null ? at.Any(x => Mathf.Abs(x - t) < 1f / 120f) : i % every == 0; if (!shown && i % every != 0) continue;
      g.State = MatchState.Fighting; ArenaApp.fmT = t; me.Aim = ArenaApp.FmAim(t); me.InvulnT = 0f; me.Flash = 0f; me.Pos = me.Disp = ArenaApp.FmBody(t); g.Effects.Clear();
      Action<FxKind, V2, V2, float, float, float> fx = (k, p, p2, r, age, dur) => { if (age >= 0f && age < dur) g.Effects.Add(new Effect { Kind = k, Pos = p, Pos2 = p2, Color = Game.FlColor, Radius = r, T = age, Dur = dur, Juiced = true, Heard = true }); };
      if (look == "today") for (int k = 0; k < 5; k++) fx(FxKind.FrostStep, home, new V2(0f, me.Id * 8 + k), 1f, t - steps[k], Game.FlLife[k]);
      if (look == "zero") { fx(FxKind.AbsoluteZero, home, new V2(me.Id, 0f), Game.ZeroR, t - 0.2f, Game.ZeroDur); me.FlZeroT = t < 0.2f ? 0f : Mathf.Max(0f, Game.ZeroDur - (t - 0.2f)); }
      for (int k = 0; k < foes.Count; k++) {
        var e = foes[k]; V2 pos = home + spots[k]; int chill = 0; bool ice = false, dead = false; float flash = 0f; if (look == "charge") pos.X = Mathf.Max(pos.X, Mathf.Min(ArenaApp.FmBody(t).X, home.X + 300f) + 104f + 16f * k - (k == 2 ? 4f : 0f));
        foreach (var h in hits) { if ((int)h[1] != k || t < h[0]) continue; float a = t - h[0], u = Mathf.Clamp01(a / 0.16f); pos += new V2(h[3], h[4]) * (1f - (1f - u) * (1f - u)); if (a < 0.1f) flash = 0.12f - a; int what = (int)h[2]; if (what == 1) chill++; if (what == 2) { ice = true; fx(FxKind.FrostBurst, pos, V2.Zero, 0f, a, 0.9f); } if (what == 3) { dead = true; fx(FxKind.FrostBurst, pos, V2.Zero, 1f, a, 0.9f); } }
        e.Pos = e.Disp = dead ? gone + new V2(30f * k, 0f) : pos; e.Flash = flash; e.FrostChill = (byte)(ice ? 0 : Math.Min(chill, 2)); e.Frozen = ice && !dead; e.FrozenT = e.Frozen ? 1f : 0f;
      }
      Time.time = Time.unscaledTime = t0 + t; Time.deltaTime = Time.unscaledDeltaTime = every / 60f; Time.frameCount++; set("camZoom", zoom); set("camFocus", cam); set("tdLean", V2.Zero); set("aimLine", false); set("trauma", 0f);
      if (shown) GpuRecord(name + "-" + n++.ToString("000"), true, frame); else frame(); GL.Tris.Clear(); GUI.Log.Clear();
    }
    Console.Error.WriteLine("{0} frames", n); Environment.Exit(0); return true;
  }
}
