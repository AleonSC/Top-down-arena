using System; using System.Collections.Generic; using System.IO; using System.Linq; using System.Reflection; using Arena; using UnityEngine;
// WOLFMOCK=<look>[,<every>] (GPU=1 VIEW=3d; wolfmock.sh runs it): the Wolf Whistle's rework acted out by the real figure, wolves and enemies in the real arena, with the game's
// 3D draw code (Docs/WolfWhistleRework.md says what each look is). A mockup: no rules are played, but `today`, which is the game itself. Fire: notes, point, run. Alt: ride, ring, howl, fetch.
// The game has none of it: wolfmock.sh compiles copies of a few of its files that ask DrawWolfMock, WmPlay, WmLift, WmJaw, WmHowl and WmPitch.
namespace Arena {
  /// A look: who stands where, and everything that happens, on one clock. Places are px from you; you look along x, y is down the screen.
  public sealed class WolfMock {
    public string Body; public float Len, Zoom = 3.6f; public V2 Look = new V2(112f, -8f); public V2[] Foes;
    public float[][][] Packs;                                   // each wolf's way: { t, x, y, hop on the way to the next, 1 eased }
    public float[][] Big;                                       // the alpha's way (ride), while it's there
    public float BigFrom = 99f, BigTo = 99f, BigScale = 1.45f;  // (in between, the small ones are it)
    public Func<float, V2> Base = t => V2.Zero; public Func<float, float> Aim = t => 0f;
    public List<float[]> Bites = new List<float[]>();           // wolf (4: the alpha), t
    public List<float[]> Blows = new List<float[]>();           // foe, t, dx, dy, up, s
    public List<float[]> Stuns = new List<float[]>();           // foe, from, to
    public List<float[]> Faces = new List<float[]>();           // wolf, from, to, x, y: looks there, whichever way it goes
    public Func<int, float, V2, V2> Herd = (k, t, p) => p;      // where a foe is made to go, before the blows
    public Func<int, float, float> Howl = (k, t) => 0f, Held = (k, t) => 0f;  // a wolf's muzzle up; its jaws shut on something
    public List<float> Stops = new List<float>(), Shakes = new List<float>(); // t, s; t, px
    public Action<ArenaApp, float> Draw = (a, t) => { };

    public void Hit(int foe, float t, float dx, float dy, float up = 6f, float dur = 0.28f) => Blows.Add(new[] { foe, t, dx, dy, up, dur });
    public void Bite(int wolf, float t) => Bites.Add(new[] { wolf, t });
    public void Stop(float t, float s, float shake) { Stops.Add(t); Stops.Add(s); Shakes.Add(t); Shakes.Add(shake); }
    public static Vector3 Way(float[][] k, float t) {
      int i = 0; while (i < k.Length - 2 && t >= k[i + 1][0]) i++;
      if (k.Length == 1) return new Vector3(k[0][1], k[0][2], 0f);
      float[] a = k[i], b = k[i + 1]; float u = Mathf.Clamp01((t - a[0]) / (b[0] - a[0])), e = a.Length > 4 && a[4] > 0f ? u * u * (3f - 2f * u) : u, hop = a.Length > 3 ? a[3] : 0f;
      return new Vector3(Mathf.Lerp(a[1], b[1], e), Mathf.Lerp(a[2], b[2], e), hop * 4f * u * (1f - u));
    }
    public Vector3 Wolf(int k, float t) => Way(k == 4 ? Big : Packs[k], t);
    public Vector3 Foe(int k, float t, out bool flash, out bool stun) {
      V2 p = Herd(k, t, Foes[k]); float up = 0f; flash = stun = false;
      foreach (var b in Blows) if ((int)b[0] == k && t >= b[1]) { float u = Mathf.Clamp01((t - b[1]) / b[5]), o = 1f - (1f - u) * (1f - u); p += new V2(b[2], b[3]) * o; up = Mathf.Max(up, b[4] * Mathf.Sin(MathX.Pi * u)); flash |= t - b[1] < 0.09f; }
      foreach (var s in Stuns) stun |= (int)s[0] == k && t >= s[1] && t < s[2];
      return new Vector3(p.X, p.Y, up);
    }
  }

  public partial class ArenaApp {
    public static WolfMock wmNow; public static float wmT; public static V2 wmHome; public static int[] wmIds = new int[0]; static KtClip wmClip;
    static readonly Rgba WmIvory = new Rgba(1f, 0.95f, 0.82f), WmMoon = new Rgba(0.6f, 0.8f, 1f), WmDeep = new Rgba(0.28f, 0.45f, 0.95f), WmEmber = new Rgba(1f, 0.46f, 0.16f), WmRed = new Rgba(1f, 0.2f, 0.16f), WmDust = new Rgba(0.62f, 0.66f, 0.74f);

    // ---- what the game's copies ask
    static int WmOf(Minion m) => wmNow == null ? -1 : Array.IndexOf(wmIds, m.Id);
    float WmLift(Minion m) { int k = WmOf(m); if (k < 0) return 0f; MnOf(m, game.AnimT).Born = -99f; return wmNow.Wolf(k, wmT).z; }  // (never "coming in")
    float WmPitch(Minion m) { int k = WmOf(m); if (k < 0) return 0f; float v = (wmNow.Wolf(k, wmT + 0.012f).z - wmNow.Wolf(k, wmT - 0.012f).z) / 0.024f; return -Mathf.Clamp(v / 620f, -0.75f, 0.75f); }
    float WmHowl(Minion m) { int k = WmOf(m); return k < 0 ? 0f : wmNow.Howl(k, wmT); }
    void WmJaw(Minion m, ref float jaw, ref float lunge) {
      int k = WmOf(m); if (k < 0) return; jaw = wmNow.Held(k, wmT); lunge = 0f;
      foreach (var b in wmNow.Bites) if ((int)b[0] == k) { float a = wmT - b[1]; if (a >= -0.2f && a < 0f) jaw = Mathf.Max(jaw, KtSoft((a + 0.2f) / 0.12f)); else if (a >= 0f && a < 0.07f) jaw = Mathf.Max(jaw, 1f - a / 0.07f); if (a >= -0.1f && a < 0.2f) lunge = 8f * Mathf.Sin(MathX.Pi * (a + 0.1f) / 0.3f); }
    }
    bool WmPlay(Player p, SmBody b, float now) {
      if (wmNow == null || p.Weapon.Id != WeaponId.WolfWhistle) return false;
      if (wmClip == null) wmClip = new KtClip(wmNow.Body);
      b.Clip = wmClip; b.Move = SmMove.Alt; b.Pace = 1f; b.At = now - Mathf.Min(wmT, wmClip.End - 0.001f) - 0.06f; b.ActedAt = now; b.Ready = 0f; Array.Copy(b.K.Now, b.K.From, KtN); return true;
    }

    // ---- pieces
    static Vector3 WmV(V2 p, float z) => Ro(wmHome + p, z);
    void WmGlow(V2 p, float r, Rgba c) { V2 o = wmHome + p; EfBegin(o); EfDown(); FanGradient(o, r, c, c.WithAlpha(0f), 36); EfUp(); EfEnd(); }
    void WmZone(V2 p, float r, float a, Rgba c, float fill = -1f) { V2 o = wmHome + p; EfBegin(o); EfDown(); FanGradient(o, r, c.WithAlpha(0.05f * a), c.WithAlpha(0.26f * a), 48); Arc(o, r, 2.4f, c.WithAlpha(0.9f * a), 60); if (fill >= 0f) Arc(o, r * (1f - fill), 2f, WmIvory.WithAlpha(a), 48); EfUp(); EfEnd(); }
    /// A hoop standing across `dir`, leaning back a little so it reads as one from the side: sound, on its way.
    void WmHoop(Vector3 p, V2 dir, float r, float w, Rgba c) { V2 s = dir.Orthogonal(); Vector3 q = default(Vector3); const int n = 26; for (int i = 0; i <= n; i++) { float a = i * MathX.Tau / n; V2 f = s * (Mathf.Cos(a) * r) - dir * (Mathf.Sin(a) * r * 0.42f); Vector3 e = p + new Vector3(f.X, f.Y, Mathf.Sin(a) * r * 0.85f); e.z = Mathf.Max(0.6f, e.z); if (i > 0) EfStick(q, e, w, w, c, c); q = e; } }
    /// The whistle blown: hoops of sound leaving the lips along `aim`, and a flash there.
    void WmBlow(float t0, float aim, float far, float size, Rgba c, int hoops = 3) {
      float g = wmT - t0; if (g < 0f || g > 0.62f) return; V2 d = V2.FromAngle(aim), o = wmNow.Base(wmT) + d * 21f;
      for (int i = 0; i < hoops; i++) { float a = (g - i * 0.055f) / 0.36f; if (a <= 0f || a >= 1f) continue; float e = 1f - (1f - a) * (1f - a); WmHoop(WmV(o + d * (far * e), 37f - 8f * e), d, size * (0.22f + 0.78f * e), (3.6f - i * 0.6f) * (1f - a) + 0.5f, c.WithAlpha(0.95f * (1f - a))); }
      if (g < 0.14f) { float k = g / 0.14f; EfPuff(wmHome + o, 37f, 13f * (1f - k) * size / 30f + 2f, WmIvory.WithAlpha(0.9f * (1f - k))); for (int i = 0; i < 7; i++) { float a = aim + (i - 3) * 0.2f; V2 u = V2.FromAngle(a); EfStick(WmV(o + u * (8f + 26f * k), 37f), WmV(o + u * (15f + 46f * k), 37f), 2.6f * (1f - k), 0.4f, WmIvory.WithAlpha(1f - k), c.WithAlpha(0f)); } }
    }
    /// Light where something has just been: a few thin streaks along its flanks and back.
    void WmTrail(Func<float, Vector3> way, float t, float from, float len, float w, Rgba c, float a = 1f) {
      const int n = 14; for (int j = 0; j < 5; j++) {
        float off = (j - 2) * 0.42f * w, high = (j % 2 == 0 ? 0.25f : -0.35f) * w, l = len * (0.62f + 0.38f * RoH(j + 3)), b = w * (j == 2 ? 0.26f : 0.15f); Vector3 q = default(Vector3); bool any = false;
        for (int i = 0; i <= n; i++) { float u = i / (float)n, at = Mathf.Max(from, t - l * u); Vector3 p = way(at), d = way(at + 0.01f) - way(at - 0.01f); V2 s = new V2(d.x, d.y); if (s.Length < 1.2f) { any = false; q = p; continue; } s = s.Normalized().Orthogonal(); p += new Vector3(s.X * off, s.Y * off, high); p.z = Mathf.Max(1f, p.z);
          if (any && (p - q).sqrMagnitude > 0.2f) EfStick(q, p, b * (1f - u + 1f / n), b * (1f - u), c.Mix(WmIvory, 0.45f * (1f - u)).WithAlpha(0.7f * a * (1f - u + 1f / n) * Mathf.Min(1f, u * 5f)), c.WithAlpha(0.7f * a * (1f - u))); q = p; any = true; }
      }
    }
    void WmRun(int k, float from, float to, Rgba c, float w = 9f) { float t = wmT; if (t < from || t > to + 0.22f) return; float a = 1f - RoL(t, to, to + 0.22f), high = k == 4 ? 20f : 13f; WmTrail(q => { var p = wmNow.Wolf(k, q); return WmV(new V2(p.x, p.y), high + p.z); }, Mathf.Min(t, to + 0.02f), from, 0.17f, w, c, a); }
    void WmPuffs(V2 at, float t0, int seed, float size = 1f, int n = 7) { float g = wmT - t0; if (g < 0f || g > 0.5f) return; float k = g / 0.5f; for (int i = 0; i < n; i++) { V2 d = V2.FromAngle(RoH(i + seed) * MathX.Tau); EfPuff(wmHome + at + d * (size * (5f + 24f * RoOut(k, 0f, 1f) * (0.5f + RoH(i + seed + 9)))), 3f + 9f * k * size, size * (3.5f + 5f * k), WmDust.WithAlpha(0.34f * (1f - k))); } }
    /// Three claws raked across something, in the plane that faces you.
    void WmClaws(V2 at, float z, float t0, float ang, float size, Rgba c) {
      float g = wmT - t0; if (g < 0f || g > 0.34f) return; float open = RoOut(g, 0f, 0.07f), k = RoL(g, 0.06f, 0.34f); Vector3 o = WmV(at, z) + new Vector3(0f, 6f, 4f), u = RoFace(ang), v = RoFace(ang + MathX.Pi / 2f);
      for (int j = -1; j <= 1; j++) { Vector3 q = default(Vector3); const int n = 9; for (int i = 0; i <= n; i++) { float s = -1f + 2f * i / n; if ((s + 1f) / 2f > open) break; Vector3 p = o + u * (s * size * (1f - 0.14f * Mathf.Abs(j))) + v * (j * size * 0.36f + size * 0.3f * (1f - s * s)); float w = size * 0.2f * (1f - s * s) * (1f - k) + 0.3f; if (i > 0) { EfStick(q, p, w * 1.9f, w * 1.9f, c.WithAlpha(0.6f * (1f - k)), c.WithAlpha(0.6f * (1f - k))); EfStick(q, p, w * 0.8f, w * 0.8f, Rgba.White.WithAlpha(1f - k), WmIvory.WithAlpha(1f - k)); } q = p; } }
    }
    void WmSparks(V2 at, float z, float t0, float R, int seed, Rgba c, int n = 12) { float g = wmT - t0; if (g < 0f || g > 0.42f) return; float k = g / 0.42f, e = RoOut(k, 0f, 1f); for (int i = 0; i < n; i++) { V2 d = V2.FromAngle(RoH(i + seed) * MathX.Tau); float far = R * (0.4f + 0.9f * RoH(i + seed + 20)), up = 34f * RoH(i + seed + 40); Func<float, Vector3> o = u => WmV(at + d * (far * u), z + up * u * (1.6f - 1.7f * u)); EfStick(o(Mathf.Max(0f, e - 0.16f)), o(e), 0.5f, 2.8f * (1f - k), c.WithAlpha(0f), WmIvory.WithAlpha(1f - k)); } }
    void WmNip(V2 at, float t0, float ang, int seed, Rgba c, float size = 20f) { WmClaws(at, 22f, t0, ang, size, c); WmSparks(at, 22f, t0, 34f, seed, c); float g = wmT - t0; if (g >= 0f && g < 0.1f) EfPuff(wmHome + at, 24f, 17f * (1f - g / 0.1f), WmIvory.WithAlpha(0.85f * (1f - g / 0.1f))); }
    /// A ring of force over the floor, with a flash in it.
    void WmBurst(V2 at, float R, float t0, int seed, Rgba c) {
      float g = wmT - t0; if (g < 0f || g > 0.75f) return; V2 o = wmHome + at; float e = RoOut(g, 0f, 0.28f), k = RoL(g, 0f, 0.4f), f = 1f - RoL(g, 0.08f, 0.75f);
      EfBegin(o); EfDown(); FanGradient(o, R, c.WithAlpha(0.6f * f), c.WithAlpha(0.08f * f), 44); Arc(o, R, 2f, c.WithAlpha(0.7f * f), 56); if (k < 1f) Arc(o, R * e, 6f * (1f - k) + 1f, WmIvory.WithAlpha(1f - k), 56);
      for (int i = 0; i < 11; i++) { float a = (i + 0.6f * RoH(i + seed)) * MathX.Tau / 11f; V2 d = V2.FromAngle(a), s = d.Orthogonal(); float r0 = R * 0.2f, r1 = R * (0.55f + 0.5f * RoH(i + seed + 5)) * e; VTri(o + d * r0 + s * 3f, new Rgba(0.03f, 0.03f, 0.06f, 0.75f * f), o + d * r0 - s * 3f, new Rgba(0.03f, 0.03f, 0.06f, 0.75f * f), o + d * r1, new Rgba(0.03f, 0.03f, 0.06f, 0f)); } EfUp();
      if (k < 1f) { EfWave(o, R * e, 36f * (1f - k) + 3f, c.WithAlpha(0.85f * (1f - k)), 50); EfWave(o, R * 0.6f * e, 54f * (1f - k), WmIvory.WithAlpha(0.5f * (1f - k)), 40); } EfEnd();
      if (g < 0.16f) { float q = g / 0.16f; EfPuff(o, 20f, R * 0.5f * (0.6f + 0.5f * q), WmIvory.WithAlpha(0.8f * (1f - q))); } WmSparks(at, 16f, t0, R * 1.15f, seed + 60, c, 24); WmPuffs(at, t0, seed + 3, R / 36f, 12);
    }
    /// The pack's jaws, made of light, closing round `at` at `snap`: two rows of fangs in the plane that faces you.
    void WmJaws(V2 at, float snap, float R, Rgba c, float early = 0.2f) {
      float t = wmT, on = RoL(t, snap - early, snap - early + 0.08f), gone = RoL(t, snap + 0.05f, snap + 0.26f); if (on <= 0f || gone >= 1f) return;
      float shut = RoL(t, snap - 0.09f, snap); shut *= shut; float gape = Mathf.Lerp(0.95f, 0.03f, shut) + 0.5f * gone * gone, a = on * (1f - gone); Vector3 o = WmV(at, 30f) + new Vector3(0f, 10f, 8f); V2 floor = wmHome + at;
      EfSolidAt(floor + new V2(0f, R * 0.5f)); Func<float, float, Vector3> P = (x, y) => { var q = o + RoFace(0f) * x + RoFace(MathX.Pi / 2f) * y; q.z = Mathf.Max(0.5f, q.z); return EfCam(q); };
      for (int s = -1; s <= 1; s += 2) {
        const int n = 16; Func<float, float> gum = x => s * (R * gape * 0.62f + R * 0.52f * (1f - 0.55f * x * x)), lip = x => s * (R * gape * 0.62f + R * 0.3f * (1f - 0.3f * x * x));
        for (int i = 0; i < n; i++) { float x0 = -1f + 2f * i / n, x1 = -1f + 2f * (i + 1) / n; Color hi = EfInk(c.WithAlpha(0.06f * a)), lo = EfInk(c.WithAlpha(0.85f * a)); EfQuadCam(P(x0 * R, gum(x0)), P(x1 * R, gum(x1)), P(x1 * R, lip(x1)), P(x0 * R, lip(x0)), hi, hi, lo, lo); }
        const int teeth = 8; for (int i = 0; i < teeth; i++) {  // curved in, hot where they leave the gum
          float x = -0.92f + 1.84f * i / (teeth - 1), big = (i == 1 || i == teeth - 2 ? 0.58f : i == 0 || i == teeth - 1 ? 0.2f : 0.34f), w = i == 1 || i == teeth - 2 ? 0.085f : 0.06f, y = lip(x) + s * 0.05f * R, bend = -0.16f * x * big / 0.34f; const int cut = 6;
          for (int q = 0; q < cut; q++) { float u = q / (float)cut, v = (q + 1f) / cut; Func<float, float> mid = z => (x + bend * z * z) * R, half = z => w * R * Mathf.Sqrt(1f - z); Func<float, Color> ink = z => EfInk(c.Mix(WmIvory, Mathf.Min(1f, 0.25f + 1.3f * z)).WithAlpha(0.92f * a * Mathf.Min(1f, 0.35f + 1.6f * z)));
            EfQuadCam(P(mid(u) - half(u), y - s * big * R * u), P(mid(u) + half(u), y - s * big * R * u), P(mid(v) + half(v), y - s * big * R * v), P(mid(v) - half(v), y - s * big * R * v), ink(u), ink(u), ink(v), ink(v)); } }
      }
      EfSolidDone(); float g = t - snap; if (g >= 0f && g < 0.16f) for (int i = 0; i < 2; i++) { Vector3 d = RoFace(i * MathX.Pi) * (R * (1f + 2.2f * g / 0.16f)); EfStick(WmV(at, 32f), WmV(at, 32f) + d, 7f * (1f - g / 0.16f), 0.4f, Rgba.White.WithAlpha(1f - g / 0.16f), c.WithAlpha(0f)); }
    }
    /// A paw print of light over what is marked.
    void WmPaw(V2 at, float z, float s, Rgba c, float a) { if (a <= 0f) return; Vector3 o = WmV(at, z); V2 f = wmHome + at; for (int pass = 0; pass < 2; pass++) { float g = pass == 0 ? 1.5f : 1f; Rgba k = pass == 0 ? c.WithAlpha(0.3f * a) : c.Mix(Rgba.White, 0.35f).WithAlpha(a); RoDisc(o, 5.2f * s * g, k, k, k); for (int i = -1; i <= 1; i++) RoDisc(o + RoFace(MathX.Pi / 2f - i * 0.62f) * (8.6f * s), 2.5f * s * g, k, k, k); } }
    void WmMotes(V2 at, float R, float high, Rgba c, float a, int n, float pace = 1f) { if (a <= 0f) return; for (int i = 0; i < n; i++) { float u = MathX.Fmod(RoH(i) + wmT * pace, 1f); Vector3 p = WmV(at + V2.FromAngle(RoH(i + 20) * MathX.Tau) * (R * Mathf.Sqrt(RoH(i + 40))), 3f + high * u); float s = 1.8f; Rgba k = c.WithAlpha(a * Mathf.Sin(u * MathX.Pi)); EfStick(p - RoFace(0f) * s, p + RoFace(0f) * s, s, s, k, k); } }

    void DrawWolfMock(float t0) { if (wmNow != null) wmNow.Draw(this, wmT); }

    // ---- the looks
    static float[] WmK(params float[] v) => v;
    const float Gx0 = -4f, Gy0 = 46f, Gx1 = -42f, Gy1 = 30f;  // where the four stand by you
    static float[] WmStand(int k, float t, float x = 0f) => WmK(t, x + (k < 2 ? Gx0 : Gx1), (k % 2 == 0 ? -1f : 1f) * (k < 2 ? Gy0 : Gy1), 0f, 1f);

    void WmDisc(Vector3 p, float r, Rgba mid, Rgba rim) { EfSolidAt(RoXY(p)); Vector3 at = EfCam(p); Color a = EfInk(mid), b = EfInk(rim); const int n = 64; for (int i = 0; i < n; i++) { V2 u = V2.FromAngle(i * MathX.Tau / n) * r, v = V2.FromAngle((i + 1) * MathX.Tau / n) * r; EfTriCam(at, at + new Vector3(u.X, u.Y, 0f), at + new Vector3(v.X, v.Y, 0f), a, b, b); } EfSolidDone(); }
    public static WolfMock WmMake(string id) {
      WolfMock m;
      switch (id) {
        // Fire: Three Notes. A note, a wolf; a note, another; a long one, and the whole pack is on it from every side
        case "notes": {
          V2 A = new V2(188f, 0f); m = new WolfMock { Len = 2.75f, Foes = new[] { A, new V2(232f, -46f), new V2(240f, 44f) } };
          m.Body = "h 0 12 9 27,.07 13 4 40,.12 16 3 40,.22 13 4 40,.46 12 5 39,.54 16 3 40,.64 13 4 40,.88 10 4 36,1 13 4 43,1.36 13 4 44,1.46 9 13 36,1.6 8 15 30,1.95 9 14 28,2.3 12 9 27|b 0 -16 24,.07 -6 -2,.9 -6 -12,1.02 -6 26,1.36 -6 30,1.6 -14 24"
            + "|l 0 5 -14 21,.08 0 -19 38,.15 26 -4 38,.34 25 -4 35,.46 4 20 40,.57 26 3 38,.74 25 2 35,.9 11 -8 34,1.02 13 -7 42,1.36 13 -7 43,1.44 -2 -18 52,1.56 25 -3 20,1.8 23 -5 20,2.3 5 -14 21"
            + "|n 0 8,.07 -4,.13 18,.34 9,.48 -2,.55 18,.74 9,.9 30,1.02 -12,1.36 -18,1.56 34,1.8 26,2.3 8|c 0 2,.13 4,.48 1,.55 5,.9 10,1.02 0,1.36 0,1.56 9,1.8 7,2.3 2|w 0 6,.08 -18,.15 20,.34 14,.46 24,.57 -14,.74 -8,1.02 0,1.44 -24,1.56 22,2.3 6|u 1 0,1.1 2,1.36 3,1.5 0"
            + "|R 0 -4 6,.13 -8 7,.46 -7 7,.56 9 7,.9 8 7,1.02 -5 7,1.5 -9 8,2.3 -4 6|L 0 6 -6,.13 10 -6,.46 9 -6,.56 -7 -7,.9 -6 -7,1.02 6 -7,1.5 12 -7,2.3 6 -6|B 0 0 0,.9 0 -14,1.02 0 30,1.36 0 32,1.56 0 0|e .1 0,.13 1,.3 0,.52 0,.55 1,.72 0,1 0,1.04 1,1.4 1,1.6 0";
          m.Packs = new[] {
            new[] { WmK(0f, Gx0, -Gy0), WmK(0.14f, Gx0, -Gy0, 0f, 0f), WmK(0.28f, 96f, -42f, 34f), WmK(0.42f, 180f, -6f, 14f), WmK(0.54f, 244f, 24f), WmK(0.7f, 292f, 62f, 0f, 1f), WmK(1.0f, 268f, 92f, 0f, 1f), WmK(1.4f, 244f, 84f, 0f, 1f), WmK(1.48f, 240f, 78f, 40f), WmK(1.62f, 198f, 10f, 20f), WmK(1.78f, 128f, -58f), WmK(2.45f, Gx0, -Gy0, 0f, 1f), WmK(3f, Gx0, -Gy0) },
            new[] { WmK(0f, Gx0, Gy0), WmK(0.56f, Gx0, Gy0, 0f, 0f), WmK(0.7f, 96f, 42f, 34f), WmK(0.84f, 180f, 6f, 14f), WmK(0.96f, 244f, -22f), WmK(1.14f, 284f, -66f, 0f, 1f), WmK(1.4f, 246f, -84f, 0f, 1f), WmK(1.48f, 240f, -78f, 40f), WmK(1.62f, 198f, -10f, 20f), WmK(1.78f, 128f, 58f), WmK(2.45f, Gx0, Gy0, 0f, 1f), WmK(3f, Gx0, Gy0) },
            new[] { WmK(0f, Gx1, -Gy1), WmK(1.02f, Gx1, -Gy1, 0f, 0f), WmK(1.4f, 118f, -66f, 0f, 1f), WmK(1.48f, 124f, -62f, 40f), WmK(1.62f, 176f, -8f, 20f), WmK(1.8f, 246f, 52f), WmK(2.5f, Gx1, -Gy1, 0f, 1f), WmK(3f, Gx1, -Gy1) },
            new[] { WmK(0f, Gx1, Gy1), WmK(1.02f, Gx1, Gy1, 0f, 0f), WmK(1.4f, 118f, 66f, 0f, 1f), WmK(1.48f, 124f, 62f, 40f), WmK(1.62f, 176f, 8f, 20f), WmK(1.8f, 246f, -52f), WmK(2.5f, Gx1, Gy1, 0f, 1f), WmK(3f, Gx1, Gy1) } };
          m.Bite(0, 0.42f); m.Bite(1, 0.84f); for (int k = 0; k < 4; k++) { m.Bite(k, 1.62f); m.Faces.Add(WmK(k, k == 0 ? 0.9f : k == 1 ? 1.2f : 1.34f, 1.5f, 188f, 0f)); }
          m.Hit(0, 0.42f, 7f, 5f); m.Hit(0, 0.84f, 7f, -5f); m.Hit(0, 1.62f, 0f, 0f, 30f, 0.4f); m.Hit(1, 1.64f, 34f, -36f, 24f, 0.42f); m.Hit(2, 1.64f, 36f, 34f, 24f, 0.42f); m.Stuns.Add(WmK(0, 1.64f, 2.5f));
          m.Stop(0.42f, 0.035f, 3f); m.Stop(0.84f, 0.035f, 3f); m.Stop(1.62f, 0.1f, 9f);
          m.Draw = (a, t) => {
            V2 c = new V2(202f, 0f); if (t > 1.02f && t < 1.62f) a.WmZone(c, 80f, RoL(t, 1.02f, 1.14f), WmEmber, RoL(t, 1.02f, 1.62f));
            a.WmBlow(0.12f, 0f, 150f, 30f, WmMoon); a.WmBlow(0.54f, 0f, 150f, 30f, WmMoon); for (int i = 0; i < 3; i++) a.WmBlow(1.02f + 0.12f * i, 0f, 190f, 46f, WmEmber);
            a.WmRun(0, 0.16f, 0.54f, WmMoon); a.WmRun(1, 0.58f, 0.96f, WmMoon); for (int k = 0; k < 4; k++) a.WmRun(k, 1.47f, 1.78f, WmEmber, 11f);
            a.WmPuffs(new V2(96f, -42f), 0.28f, 3); a.WmPuffs(new V2(244f, 24f), 0.54f, 7); a.WmPuffs(new V2(96f, 42f), 0.7f, 13); a.WmPuffs(new V2(244f, -22f), 0.96f, 17);
            a.WmNip(new V2(190f, 0f), 0.42f, 0.7f, 31, WmMoon, 24f); a.WmNip(new V2(197f, 3f), 0.84f, 2.4f, 47, WmMoon, 24f); a.WmJaws(c, 1.62f, 44f, WmEmber, 0.26f); a.WmBurst(c, 80f, 1.62f, 5, WmEmber); };
          return m; }

        // Fire: Point and Pounce. Hold: what the sound passes over is marked; let go, and every wolf has one of its own
        case "point": {
          V2[] f = { new V2(182f, -96f), new V2(238f, -36f), new V2(240f, 36f), new V2(184f, 94f) }; m = new WolfMock { Len = 2.6f, Foes = f, Zoom = 3.4f, Look = new V2(118f, -18f) };
          float[] mark = { 0.26f, 0.46f, 0.66f, 0.86f }, land = { 1.34f, 1.38f, 1.42f, 1.46f };
          m.Aim = t => Mathf.Lerp(Mathf.Lerp(0f, -0.5f, RoS(t, 0f, 0.2f)), 0.5f, RoL(t, 0.22f, 0.92f)) * (1f - RoS(t, 0.98f, 1.1f));
          m.Body = "h 0 12 9 27,.1 13 4 40,.94 13 4 40,1.02 10 5 42,1.1 16 3 39,1.24 9 13 34,1.5 9 14 28,2.1 12 9 27|b 0 -16 24,.1 -6 -2,1.02 -6 12,1.1 -6 -8,1.5 -16 24|l 0 5 -14 21,.1 20 -10 36,.3 25 -5 36,.94 25 -5 36,1.04 -4 -17 48,1.12 26 -3 30,1.4 25 -4 28,2.1 5 -14 21"
            + "|n 0 8,.12 12,.94 14,1.03 -10,1.11 32,1.4 26,2.1 8|c 0 2,.12 7,.94 9,1.03 1,1.12 8,1.5 6,2.1 2|w 0 6,.3 10,.94 10,1.03 -24,1.12 22,1.5 16,2.1 6|u 1 0,1.05 3,1.1 0|R 0 -4 6,.12 -9 8,.94 -9 8,1.1 -11 8,2.1 -4 6|L 0 6 -6,.12 11 -7,.94 11 -7,1.1 13 -7,2.1 6 -6|e 0 0,.12 .8,.94 1,1.1 1,1.2 0";
          float[][] go = { WmK(70f, -66f), WmK(86f, -22f), WmK(86f, 22f), WmK(70f, 66f) }; int[] who = { 2, 0, 1, 3 }; m.Packs = new float[4][][];
          for (int i = 0; i < 4; i++) { int k = who[i]; V2 d = (f[i] - new V2(go[i][0], go[i][1])).Normalized(), p = f[i] + d * 6f, q = f[i] + d * 62f; var s = WmStand(k, 0f); float y = land[i];
            m.Packs[k] = new[] { s, WmK(0.12f, s[1], s[2], 0f, 1f), WmK(0.9f, go[i][0], go[i][1], 0f, 1f), WmK(1.1f, go[i][0] - 5f, go[i][1], 0f, 0f), WmK(y - 0.16f, go[i][0] + d.X * 30f, go[i][1] + d.Y * 30f, 36f), WmK(y, p.X, p.Y, 12f), WmK(y + 0.14f, q.X, q.Y), WmK(y + 0.3f, q.X + d.X * 18f, q.Y + d.Y * 14f, 0f, 1f), WmK(2.5f, s[1], s[2], 0f, 1f), WmK(3f, s[1], s[2]) };
            m.Bite(k, y); m.Faces.Add(WmK(k, 0.3f, 1.12f, f[i].X, f[i].Y)); m.Hit(i, y, d.X * 46f, d.Y * 40f, 22f, 0.4f); m.Stop(y, 0.018f, 4f); }
          m.Draw = (a, t) => {
            float on = RoS(t, 0.1f, 0.2f) * (1f - RoL(t, 0.94f, 1.04f)), aim = m.Aim(t); V2 d = V2.FromAngle(aim), o = wmHome + d * 18f;
            if (on > 0f) { a.EfBegin(o); a.EfDown(); for (int i = 0; i < 12; i++) { float a0 = aim - 0.24f + 0.04f * i, a1 = a0 + 0.04f, e = 1f - Mathf.Abs(i - 5.5f) / 7f; a.VTri(o, WmMoon.WithAlpha(0.5f * on), o + V2.FromAngle(a0) * 270f, WmMoon.WithAlpha(0.12f * on * e), o + V2.FromAngle(a1) * 270f, WmMoon.WithAlpha(0.12f * on * e)); } for (int s = -1; s <= 1; s += 2) a.Line(o, o + V2.FromAngle(aim + s * 0.24f) * 270f, 2f, WmMoon.WithAlpha(0.8f * on)); a.EfUp(); a.EfEnd();
              for (int i = 0; i < 6; i++) { float u = MathX.Fmod(t * 2.6f + i / 6f, 1f); a.WmHoop(WmV(d * (22f + 245f * u), 36f - 8f * u), d, 5f + 56f * u, 3.2f * (1f - 0.6f * u), WmMoon.WithAlpha(0.85f * on * (1f - u) * Mathf.Min(1f, u * 8f))); } }
            a.WmBlow(1.1f, 0f, 170f, 52f, WmEmber);
            for (int i = 0; i < 4; i++) { float g = t - mark[i]; if (g > 0f && t < land[i]) { float pop = 1f + 1.1f * (1f - RoOut(g, 0f, 0.16f)), hot = RoL(t, 1.1f, 1.2f); Rgba c = WmMoon.Mix(WmEmber, hot); a.WmPaw(f[i], 52f + 2f * Mathf.Sin(t * 7f + i), 1.15f * pop, c, Mathf.Min(1f, g * 12f)); V2 p = wmHome + f[i]; a.EfBegin(p); a.EfDown(); a.Arc(p, 21f * pop, 2.4f, c.WithAlpha(0.9f), 30); a.EfUp(); a.EfEnd(); }
              a.WmRun(who[i], land[i] - 0.2f, land[i] + 0.14f, WmEmber, 11f); a.WmPuffs(new V2(go[i][0], go[i][1]), land[i] - 0.16f, 11 * i); a.WmNip(f[i], land[i], i < 2 ? 0.7f : 2.4f, 30 + 13 * i, WmEmber, 28f); } };
          return m; }

        // Fire: Running Pack. Hold: they run a loop between you and the cursor, faster and faster, and bite whatever stands on it
        case "run": {
          m = new WolfMock { Len = 3.1f, Foes = new[] { new V2(150f, -46f), new V2(222f, -18f), new V2(206f, 52f), new V2(128f, 62f) }, Zoom = 3.8f };
          Func<float, float> turn = t => Mathf.Lerp(-0.16f, 0.2f, RoS(t, 1.0f, 1.7f)); m.Aim = t => turn(t) * (1f - RoL(t, 2.5f, 2.8f));
          Func<float, float> round = t => { float q = Mathf.Clamp(t - 0.2f, 0f, 2.3f); return MathX.Tau * (1.0f * q + 0.16f * q * q); };
          Func<int, float, V2> track = (k, t) => { float p = round(t) + k * MathX.Tau / 4f - 2.2f; V2 d = V2.FromAngle(turn(t)); return d * (122f + 112f * Mathf.Cos(p)) + d.Orthogonal() * (38f * Mathf.Sin(p)); };
          m.Body = "h 0 12 9 27,.1 13 4 40,2.44 13 4 40,2.6 12 9 30,2.9 12 9 27|b 0 -16 24,.1 -6 -2,2.44 -6 -2,2.8 -16 24|c 0 2,.12 6,.5 4,.8 6,1.1 4,1.4 6,1.7 4,2 6,2.44 5,2.8 2|n 0 8,.12 12,2.44 14,2.8 8|u 0 0|R 0 -4 6,.12 -9 8,2.44 -9 8,2.8 -4 6|L 0 6 -6,.12 11 -7,2.44 11 -7,2.8 6 -6|e 0 .3,.2 .7,2.4 1,2.6 0|w 0 6,.12 4,2.44 4,2.8 6";
          var hand = new System.Text.StringBuilder("|l 0 5 -14 21"); for (int i = 0; i <= 46; i++) { float t = 0.14f + 0.05f * i, a = round(t) * 1f; hand.Append(string.Format(System.Globalization.CultureInfo.InvariantCulture, ",{0:0.00} {1:0.0} {2:0.0} {3:0.0}", t, 17f + 7f * Mathf.Cos(a), -10f + 7f * Mathf.Sin(a), 44f + 3f * Mathf.Sin(a))); } m.Body += hand + ",2.8 5 -14 21";
          m.Packs = new float[4][][];
          for (int k = 0; k < 4; k++) { var w = new List<float[]> { WmStand(k, 0f), WmStand(k, 0.12f) }; w[1][4] = 0f; for (float t = 0.42f + 0.02f * k; t < 2.46f; t += 0.03f) { V2 p = track(k, t); w.Add(WmK(t, p.X, p.Y)); } w[w.Count - 1] = WmK(w[w.Count - 1][0], w[w.Count - 1][1], w[w.Count - 1][2], 0f, 1f); w.Add(WmStand(k, 3.0f)); w.Add(WmStand(k, 3.3f)); m.Packs[k] = w.ToArray(); }
          var nips = new List<float[]>(); float[] last = { -9f, -9f, -9f, -9f };
          for (float t = 0.5f; t < 2.44f; t += 0.01f) for (int k = 0; k < 4; k++) for (int e = 0; e < 4; e++) { V2 p = track(k, t); if (p.DistanceTo(m.Foes[e]) < 21f + 4f && t - last[e] > 0.15f) { last[e] = t; V2 v = (track(k, t + 0.02f) - p).Normalized(); nips.Add(WmK(e, t, v.Angle, k)); m.Hit(e, t, v.X * 1.2f, v.Y * 1.2f, 4f, 0.14f); m.Bite(k, t); m.Shakes.Add(t); m.Shakes.Add(1.6f); } }
          m.Draw = (a, t) => {
            float on = RoS(t, 0.2f, 0.5f) * (1f - RoL(t, 2.44f, 2.7f)), hot = RoL(t, 0.9f, 2.2f); Rgba c = WmMoon.Mix(WmEmber, hot); V2 d = V2.FromAngle(turn(t)), s = d.Orthogonal(), mid = wmHome + d * 122f;
            if (on > 0f) { a.EfBegin(mid); a.EfDown(); V2 q = default(V2), q1 = default(V2); for (int i = 0; i <= 44; i++) { float p = i * MathX.Tau / 44f; V2 u = d * Mathf.Cos(p) * 112f + s * Mathf.Sin(p) * 38f, lo = mid + u * 0.9f, hi = mid + d * Mathf.Cos(p) * 126f + s * Mathf.Sin(p) * 52f; if (i > 0) a.VQuad(q, c.WithAlpha(0.04f * on), q1, c.WithAlpha(0.3f * on), hi, c.WithAlpha(0.3f * on), lo, c.WithAlpha(0.04f * on)); q = lo; q1 = hi; } a.EfUp(); a.EfEnd();
              for (int i = 0; i < 3; i++) { float u = MathX.Fmod(t * 2.2f + i / 3f, 1f); a.WmHoop(WmV(d * (22f + 90f * u), 37f), d, 4f + 22f * u, 2.6f * (1f - u), c.WithAlpha(0.8f * on * (1f - u))); } }
            for (int k = 0; k < 4; k++) { int w = k; if (on > 0f && t > 0.4f) a.WmTrail(z => { var p = m.Wolf(w, z); return WmV(new V2(p.x, p.y), 13f); }, t, 0.3f, 0.2f + 0.08f * hot, 9f + 3f * hot, c, on); }
            foreach (var n in nips) if (t >= n[1] && t < n[1] + 0.45f) a.WmNip(m.Foes[(int)n[0]], n[1], -n[2] + 0.5f, (int)(n[1] * 100f) % 50, c, 17f + 5f * hot); };
          return m; }

        // Alt: Ride the Alpha. The pack becomes one wolf under you, and runs through them with you on its back
        case "ride": {
          V2[] f = { new V2(150f, -14f), new V2(196f, 20f), new V2(244f, -18f), new V2(338f, -4f), new V2(366f, 44f), new V2(372f, -46f) }; m = new WolfMock { Len = 2.75f, Foes = f, Zoom = 2.85f, Look = new V2(190f, -6f), BigFrom = 0.44f, BigTo = 1.68f, BigScale = 1.45f };
          const float up = 0.66f, charge = 0.74f, leap = 1.2f, land = 1.44f; Func<float, float> back = t => 11f + 23f * 1f;
          m.Big = new[] { WmK(0f, 34f, 0f), WmK(0.44f, 34f, 0f), WmK(charge, 28f, 0f, 0f, 0f), WmK(leap, 268f, 0f, 62f), WmK(land, 344f, 0f), WmK(1.7f, 358f, 0f, 0f, 1f), WmK(3f, 358f, 0f) };
          m.Base = t => { if (t < 0.5f) return V2.Zero; if (t < up) return V2.Lerp(V2.Zero, new V2(26f, 0f), RoS(t, 0.5f, up)); if (t < 1.5f) { var b = m.Wolf(4, t); return new V2(b.x - 5f, 0f); } return V2.Lerp(new V2(345f, 0f), new V2(282f, 0f), RoL(t, 1.5f, 1.8f)); };
          m.Body = "h 0 12 9 27,.08 13 4 40,.14 14 4 42,.38 13 4 43,.48 10 12 24,.58 12 10 48,.66 14 9 36,.9 16 10 34,1.18 15 12 36,1.28 2 16 54,1.4 4 14 54,1.46 22 7 26,1.52 20 8 28,1.64 6 18 42,1.8 10 14 22,2.1 9 14 24,2.5 12 9 27|b 0 -16 24,.08 -6 -2,.14 -6 24,.38 -6 30,.5 -12 20,1.28 -20 70,1.46 -10 -20,1.8 -16 24"
            + "|l 0 5 -14 21,.08 12 -8 38,.14 13 -7 41,.38 13 -7 42,.48 14 -12 20,.58 17 -7 34,.66 16 -6 25,1.18 17 -6 26,1.28 15 -7 30,1.46 18 -6 20,1.64 2 -20 42,1.8 12 -14 14,2.1 10 -14 20,2.5 5 -14 21|n 0 8,.1 24,.16 -10,.38 -14,.48 24,.6 10,.74 -6,.86 34,1.18 32,1.26 -4,1.38 -2,1.46 36,1.56 6,1.8 30,2.1 18,2.5 8"
            + "|c 0 2,.1 7,.16 0,.38 0,.49 12,.56 0,.66 3,1.5 3,1.62 0,1.82 13,2.1 7,2.5 2|u .49 0,.58 46,.66 34,.74 33,.8 35,.9 32,.98 35,1.08 32,1.18 34,1.2 34,1.26 80,1.32 95,1.38 80,1.44 33,1.5 35,1.65 52,1.8 0|p 1.5 0,1.8 -360,2.9 -360"
            + "|R 0 -4 6,.49 -6 7 0,.58 -2 13 20,.66 3 13 12,1.18 -4 13 14,1.32 -4 14 16,1.44 4 13 12,1.52 2 13 14,1.66 0 9 8,1.8 -7 9 0,2.5 -4 6 0|L 0 6 -6,.49 8 -7 0,.58 6 -11 14,.66 3 -13 12,1.18 -4 -13 14,1.32 -4 -14 16,1.44 4 -13 12,1.52 2 -13 14,1.66 4 -9 8,1.8 10 -8 0,2.5 6 -6 0|B .1 0 0,.16 0 30,.38 0 32,.5 0 0|e .12 0,.16 1,.4 1,.6 .4,1.3 1,1.5 0";
          m.Packs = new float[4][][]; for (int k = 0; k < 4; k++) { float y = k % 2 == 0 ? -1f : 1f; var s = WmStand(k, 0f); var z = WmStand(k, 2.5f, 282f); m.Packs[k] = new[] { s, WmK(0.16f, s[1], s[2], 0f, 0f), WmK(0.3f, k < 2 ? 46f : -6f, y * (k < 2 ? 40f : 30f), 26f), WmK(0.44f, 34f, 0f), WmK(1.68f, 352f, 0f, 30f), WmK(1.92f, 352f + (k < 2 ? 46f : -18f), y * (k < 2 ? 40f : 60f), 0f, 1f), z, WmK(3f, z[1], z[2]) }; }
          for (int i = 0; i < 3; i++) { float t = charge + (f[i].X - 62f) / (240f / (leap - charge)); float y = f[i].Y > 0f ? 1f : -1f; m.Bite(4, t); m.Hit(i, t, 40f, y * 74f, 42f, 0.55f); m.Stop(t, 0.03f, 5f); m.Stuns.Add(WmK(i, t + 0.5f, 2.6f)); }
          m.Bite(4, land); m.Hit(3, land, 26f, -6f, 40f, 0.5f); m.Hit(4, land + 0.02f, 40f, 46f, 36f, 0.5f); m.Hit(5, land + 0.02f, 40f, -46f, 36f, 0.5f); for (int i = 3; i < 6; i++) m.Stuns.Add(WmK(i, land + 0.4f, 2.7f)); m.Stop(land, 0.09f, 12f); m.Howl = (k, t) => k == 4 ? RoS(t, 0.44f, 0.5f) * (1f - RoS(t, 0.62f, 0.72f)) * 0.8f : 0f;
          m.Draw = (a, t) => {
            V2 end = new V2(350f, 0f); if (t > 0.5f && t < land) a.WmZone(end, 95f, RoL(t, 0.5f, 0.66f), WmEmber, RoL(t, 0.7f, land)); if (t > 0.5f && t < leap) { float k = RoL(t, 0.5f, 0.66f), x = Mathf.Max(40f, m.Wolf(4, t).x); V2 o = wmHome + new V2(x, 0f); a.EfBegin(o); a.EfDown(); a.VQuad(o + new V2(0f, -34f), WmEmber.WithAlpha(0.1f * k), o + new V2(0f, 34f), WmEmber.WithAlpha(0.1f * k), wmHome + new V2(262f, 34f), WmEmber.WithAlpha(0.3f * k), wmHome + new V2(262f, -34f), WmEmber.WithAlpha(0.3f * k)); for (int s = -1; s <= 1; s += 2) a.Line(o + new V2(0f, 34f * s), wmHome + new V2(262f, 34f * s), 2.2f, WmEmber.WithAlpha(0.8f * k)); a.EfUp(); a.EfEnd(); }
            for (int i = 0; i < 2; i++) a.WmBlow(0.14f + 0.12f * i, 0f, 70f, 46f, WmEmber); for (int k = 0; k < 4; k++) { a.WmRun(k, 0.18f, 0.44f, WmEmber, 11f); a.WmRun(k, 1.68f, 1.92f, WmMoon); }
            float g = t - 0.44f; if (g > 0f && g < 0.4f) { float k = g / 0.4f; V2 o = wmHome + new V2(34f, 0f); a.EfBegin(o); a.EfWave(o, 20f + 52f * RoOut(k, 0f, 1f), 62f * (1f - k), WmEmber.WithAlpha(0.9f * (1f - k)), 40); a.EfEnd(); a.EfPuff(o, 26f, 44f * (1f - k), WmIvory.WithAlpha(0.85f * (1f - k) * (1f - k))); } a.WmSparks(new V2(34f, 0f), 22f, 0.44f, 90f, 8, WmEmber, 22);
            a.WmRun(4, charge, land, WmEmber, 20f); if (t > charge && t < land) { V2 h = new V2(m.Wolf(4, t).x, 0f); float z = m.Wolf(4, t).z; for (int i = 0; i < 10; i++) { float y = (RoH(i) - 0.5f) * 62f, u = MathX.Fmod(RoH(i + 30) + t * 5f, 1f); a.EfStick(WmV(h + new V2(-20f - 110f * u, y), 8f + 40f * RoH(i + 7) + z), WmV(h + new V2(20f - 110f * u, y), 8f + 40f * RoH(i + 7) + z), 0.3f, 1.3f, WmIvory.WithAlpha(0f), WmIvory.WithAlpha(0.55f * (1f - u))); } }
            for (int i = 0; i < 9; i++) { float at = charge + 0.055f * i; if (at < leap) a.WmPuffs(new V2(m.Wolf(4, at).x - 14f, i % 2 == 0 ? -9f : 9f), at, 9 * i, 1.3f, 5); }
            for (int i = 0; i < 3; i++) a.WmNip(f[i], m.Blows[i][1], f[i].Y > 0f ? 2.4f : 0.7f, 12 * i + 5, WmEmber, 32f); a.WmJaws(new V2(354f, 0f), land, 54f, WmEmber, 0.18f); a.WmBurst(end, 95f, land, 41, WmEmber); g = t - 1.68f; if (g > 0f && g < 0.25f) a.EfPuff(wmHome + new V2(354f, 0f), 24f, 46f * (1f - g / 0.25f), WmMoon.WithAlpha(0.8f * (1f - g / 0.25f))); };
          return m; }

        // Alt: Close In. The pack runs a shrinking ring round them, drives them together, and goes in all at once
        case "ring": {
          V2 c = new V2(196f, 0f); V2[] f = { new V2(118f, -34f), new V2(188f, -84f), new V2(268f, -44f), new V2(276f, 46f), new V2(196f, 82f), new V2(126f, 52f) }; m = new WolfMock { Len = 2.85f, Foes = f, Zoom = 3.35f, Look = new V2(122f, -6f) };
          const float go = 0.44f, shut = 1.34f, snap = 1.56f; Func<float, float> R = t => Mathf.Lerp(128f, 62f, RoS(t, 0.5f, shut)), W = t => { float q = Mathf.Clamp(t - go, 0f, shut - go); return 5.6f * q + 3.2f * q * q; };
          Func<int, float, V2> track = (k, t) => c + V2.FromAngle((k == 0 ? -2.25f : k == 2 ? -2.25f - MathX.Pi / 2f : k == 1 ? -2.25f + MathX.Pi : -2.25f + MathX.Pi / 2f) + W(t)) * R(t);
          m.Body = "h 0 12 9 27,.08 13 4 40,.16 15 3 41,1.3 13 4 41,1.38 11 5 44,1.44 9 13 36,1.7 8 15 30,2.3 12 9 27|b 0 -16 24,.08 -6 -2,1.3 -6 -2,1.44 -12 20,2.3 -16 24|n 0 8,.16 12,1.3 10,1.38 -14,1.5 32,1.8 26,2.3 8|c 0 2,.16 5,1.3 5,1.38 0,1.5 10,1.8 7,2.3 2|w 0 6,.16 0,1.3 0,1.38 -22,1.5 20,2.3 6|u 1.3 0,1.4 5,1.48 0|R 0 -4 6,.16 -8 8,1.3 -8 8,1.5 -11 8,2.3 -4 6|L 0 6 -6,.16 9 -7,1.3 9 -7,1.5 13 -7,2.3 6 -6|e 0 .3,.2 .8,1.3 1,1.5 1,1.7 0";
          var hand = new System.Text.StringBuilder("|l 0 5 -14 21"); for (int i = 0; i <= 22; i++) { float t = 0.14f + 0.05f * i, a = 1.2f * W(t) + t * 5f, r = Mathf.Lerp(8f, 4f, RoL(t, 0.5f, 1.25f)); hand.Append(string.Format(System.Globalization.CultureInfo.InvariantCulture, ",{0:0.00} {1:0.0} {2:0.0} {3:0.0}", t, 12f + r * Mathf.Cos(a), -11f + r * Mathf.Sin(a), 53f)); } m.Body += hand + ",1.38 0 -16 55,1.5 25 -4 20,1.8 23 -5 20,2.3 5 -14 21";
          m.Packs = new float[4][][];
          for (int k = 0; k < 4; k++) { var s = WmStand(k, 0f); var w = new List<float[]> { s, WmK(0.12f, s[1], s[2], 0f, 0f) }; if (k == 1) w.Add(WmK(0.3f, 130f, 124f)); if (k == 3) w.Add(WmK(0.3f, 60f, 92f)); for (float t = go; t <= shut; t += 0.03f) { V2 p = track(k, t); w.Add(WmK(t, p.X, p.Y)); } V2 e = track(k, shut), d = (c - e).Normalized(), o = c + d * 74f; w.Add(WmK(1.42f, e.X - d.X * 6f, e.Y - d.Y * 6f, 46f)); w.Add(WmK(snap, c.X - d.X * 12f, c.Y - d.Y * 12f, 20f)); w.Add(WmK(snap + 0.17f, o.X, o.Y, 0f, 1f)); w.Add(WmStand(k, 2.65f)); w.Add(WmStand(k, 3f)); m.Packs[k] = w.ToArray(); m.Bite(k, snap); m.Faces.Add(WmK(k, shut, 1.45f, c.X, c.Y)); }
          m.Herd = (k, t, p) => { float u = RoS(t, 0.56f, shut) * 0.74f; V2 q = V2.Lerp(p, c, u); float on = RoL(t, 0.5f, 0.6f) * (1f - RoL(t, snap - 0.05f, snap)); return q + new V2(Mathf.Sin(t * 23f + k * 2f), Mathf.Cos(t * 19f + k)) * (1.6f * on); };
          for (int i = 0; i < 6; i++) { V2 d = (f[i] - c).Normalized(); m.Hit(i, snap, d.X * 58f, d.Y * 52f, 48f, 0.55f); m.Stuns.Add(WmK(i, snap + 0.45f, 2.7f)); } m.Stop(snap, 0.11f, 12f);
          m.Draw = (a, t) => {
            a.WmBlow(0.16f, 0f, 150f, 34f, WmMoon); a.WmBlow(1.44f, 0f, 170f, 52f, WmEmber); for (int k = 0; k < 4; k++) a.WmRun(k, 0.14f, go + 0.05f, WmMoon);
            float on = RoS(t, go, go + 0.16f) * (1f - RoL(t, snap - 0.02f, snap + 0.06f)), hot = RoL(t, 0.8f, shut), r = R(Mathf.Min(t, shut)); Rgba col = WmMoon.Mix(WmEmber, hot); V2 o = wmHome + c;
            if (on > 0f) { a.EfBegin(o); a.EfDown(); a.FanGradient(o, r, col.WithAlpha(0.06f * on), col.WithAlpha(0.3f * on), 56); a.Arc(o, r, 3f, col.WithAlpha(0.95f * on), 64); a.EfUp(); a.EfWave(o, r, 20f + 12f * hot, col.WithAlpha(0.5f * on), 60); a.EfEnd(); a.WmMotes(c, r, 44f, col, on, 18, 1.3f); }
            if (t > go && t < shut + 0.2f) for (int k = 0; k < 4; k++) { int w = k; a.WmTrail(q => { var p = m.Wolf(w, q); return WmV(new V2(p.x, p.y), 13f); }, Mathf.Min(t, shut), go, 0.2f, 12f, col, 1f - RoL(t, shut, shut + 0.2f)); } for (int k = 0; k < 4; k++) a.WmRun(k, 1.42f, snap + 0.15f, WmEmber, 13f);
            for (int i = 0; i < 16; i++) { float at = go + 0.055f * i; V2 p = track(i % 4, at); if (at < shut) a.WmPuffs(p, at, 5 * i, 0.9f, 4); }
            a.WmJaws(c, snap, 66f, WmEmber, 0.22f); a.WmBurst(c, 100f, snap, 23, WmEmber); for (int i = 0; i < 4; i++) a.WmClaws(c + V2.FromAngle(i * 1.57f + 0.5f) * 26f, 24f, snap + 0.02f * i, 0.5f + i * 0.9f, 30f, WmEmber); };
          return m; }

        // Alt: Moon Howl. You all howl: whoever is close is struck still, and the pack hunts in the moon's light for a while
        case "howl": {
          V2[] f = { new V2(104f, -52f), new V2(150f, 8f), new V2(92f, 64f), new V2(196f, -58f), new V2(202f, 58f) }; m = new WolfMock { Len = 3.3f, Foes = f, Zoom = 3.15f, Look = new V2(82f, -36f) };
          m.Body = "h 0 12 9 27,.1 13 4 37,.3 12 4 32,.46 7 4 50,1.2 7 4 50,1.38 9 14 36,1.5 8 15 30,2.8 8 15 30,3.1 12 9 27|b 0 -16 24,.1 -6 0,.3 -6 -22,.46 -6 46,1.2 -6 48,1.5 -16 24|l 0 5 -14 21,.1 12 -8 35,.3 11 -9 28,.48 -7 -22 36,1.2 -8 -22 38,1.34 -2 -18 50,1.46 25 -4 30,2.7 24 -5 28,3.1 5 -14 21"
            + "|n 0 8,.1 14,.3 38,.46 -24,1.2 -27,1.46 28,1.8 18,2.7 16,3.1 8|c 0 2,.3 13,.46 0,1.2 -1,1.46 8,2.7 5,3.1 2|u .36 0,.5 4,.7 2,1.2 3,1.3 0|B 0 0 0,.3 0 -18,.46 0 36,1.2 0 38,1.46 0 0|w 0 6,1.34 -18,1.46 18,2.7 12,3.1 6|R 0 -4 6,.3 -5 8,.5 -9 9,1.46 -10 8,3.1 -4 6|L 0 6 -6,.3 7 -8,.5 9 -9,1.46 12 -7,3.1 6 -6|e .2 0,.44 1,1.25 1,1.5 .4,2.8 0";
          float[][] spot = { WmK(40f, -44f), WmK(40f, 44f), WmK(-16f, -58f), WmK(-16f, 58f) }; int[][] prey = { new[] { 0, 3 }, new[] { 2, 4 }, new[] { 3, 1 }, new[] { 4, 1 } }; m.Packs = new float[4][][];
          for (int k = 0; k < 4; k++) { var s = WmStand(k, 0f); var w = new List<float[]> { s, WmK(0.06f, s[1], s[2], 0f, 1f), WmK(0.4f, spot[k][0], spot[k][1]), WmK(1.34f + 0.03f * k, spot[k][0], spot[k][1]) }; V2 at = new V2(spot[k][0], spot[k][1]); float t = 1.34f + 0.03f * k;
            for (int j = 0; j < 4; j++) { int e = prey[k][j % 2]; V2 p = f[e], d = (p - at).Normalized(), past = p + d * 42f; t += 0.08f + at.DistanceTo(p) / 900f; V2 pre = p - d * 30f; w.Add(WmK(t - 0.05f, pre.X, pre.Y, 16f)); w.Add(WmK(t, p.X - d.X * 4f, p.Y - d.Y * 4f, 10f)); m.Bite(k, t); m.Hit(e, t, d.X * 5f, d.Y * 5f, 7f, 0.2f); m.Shakes.Add(t); m.Shakes.Add(2.5f); t += 0.07f; w.Add(WmK(t, past.X, past.Y)); t += 0.05f; w.Add(WmK(t, past.X + d.X * 8f, past.Y + d.Y * 8f)); at = past + d * 8f; if (t > 2.35f) break; }
            w[w.Count - 1] = WmK(t, at.X, at.Y, 0f, 1f); w.Add(WmStand(k, 3.1f)); w.Add(WmStand(k, 3.5f)); m.Packs[k] = w.ToArray(); m.Faces.Add(WmK(k, 0.36f, 1.34f, spot[k][0] + 60f, spot[k][1] * (k < 2 ? 0.7f : 1.1f))); }
          m.Howl = (k, t) => RoS(t, 0.44f + 0.05f * k, 0.6f + 0.05f * k) * (1f - RoS(t, 1.18f, 1.32f)); m.Shakes.AddRange(new[] { 0.5f, 7f, 0.74f, 4f, 0.98f, 4f }); m.Stops.AddRange(new[] { 0.5f, 0.05f });
          for (int i = 0; i < 5; i++) { float at = 0.5f + f[i].Length / 900f; V2 d = f[i].Normalized(); m.Hit(i, at, d.X * 16f, d.Y * 16f, 10f, 0.3f); m.Stuns.Add(WmK(i, at, 2.9f)); }
          var all = m;
          m.Draw = (a, t) => {
            float up = RoS(t, 0.12f, 0.52f), on = up * (1f - RoL(t, 2.7f, 3.1f)), lit = RoL(t, 0.46f, 0.6f) * (1f - RoL(t, 2.7f, 3.1f));
            if (on > 0f) { V2 b = new V2(-6f, -104f); Vector3 o = WmV(b, 14f + 46f * up); a.WmDisc(o, 84f, WmMoon.WithAlpha(0.34f * on), WmMoon.WithAlpha(0f)); a.WmDisc(o, 34f, new Rgba(0.74f, 0.82f, 0.95f, on), new Rgba(0.56f, 0.68f, 0.9f, on)); foreach (var q in new[] { WmK(-12f, 9f, 7f), WmK(8f, 14f, 4.5f), WmK(12f, -6f, 8f), WmK(-6f, -12f, 5f), WmK(-21f, -5f, 3.5f) }) { Rgba s = new Rgba(0.42f, 0.53f, 0.76f, 0.8f * on); a.WmDisc(o + RoFace(0f) * q[0] + RoFace(MathX.Pi / 2f) * q[1] + new Vector3(0f, 0.8f, 0.6f), q[2], s, s); } }
            if (lit > 0f) { a.WmGlow(V2.Zero, 210f, WmMoon.WithAlpha(0.3f * lit)); a.WmMotes(new V2(60f, 0f), 170f, 60f, WmMoon, 0.8f * lit, 30, 0.7f); }
            foreach (float h in new[] { 0.5f, 0.74f, 0.98f }) { float g = t - h; if (g < 0f || g > 0.5f) continue; float k = g / 0.5f, e = RoOut(k, 0f, 1f), q = h < 0.6f ? 1f : 0.6f; V2 o = wmHome; a.EfBegin(o); a.EfDown(); a.Arc(o, 230f * e, 7f * (1f - k) + 1f, WmIvory.WithAlpha(q * (1f - k)), 64); a.EfUp(); a.EfWave(o, 230f * e, 52f * (1f - k) + 4f, WmMoon.WithAlpha(0.8f * q * (1f - k)), 60); a.EfEnd(); for (int j = 0; j < 3; j++) { float z = 44f + 80f * RoOut(k - 0.1f * j, 0f, 1f); a.RoHoop(WmV(V2.Zero, z), 10f + 34f * RoOut(k - 0.1f * j, 0f, 1f), 0f, 0f, 2.6f * (1f - k), WmIvory.WithAlpha(q * (1f - k)), 26); } }
            for (int k = 0; k < 4; k++) { var p = all.Wolf(k, t); V2 w = new V2(p.x, p.y); if (lit > 0f) { a.WmGlow(w, 30f, WmMoon.WithAlpha(0.5f * lit)); a.EfPuff(wmHome + w, 14f + p.z, 21f, WmMoon.WithAlpha(0.16f * lit)); } int one = k; if (t > 1.34f && t < 2.9f) a.WmTrail(q => { var v = all.Wolf(one, q); return WmV(new V2(v.x, v.y), 13f + v.z); }, t, 1.3f, 0.2f, 13f, WmMoon, lit); }
            foreach (var b in all.Blows) if (b[1] > 1.3f && t >= b[1] && t < b[1] + 0.45f) a.WmNip(f[(int)b[0]] * (1f + 16f / f[(int)b[0]].Length), b[1], b[3] * b[2] > 0f ? 2.4f : 0.7f, (int)(b[1] * 90f) % 50, WmMoon, 25f); };
          return m; }

        // Alt: Fetch. Two of them to a foe, a good hold, and back with it to your feet
        case "fetch": {
          V2 A = new V2(252f, -58f), B = new V2(262f, 56f), a1 = new V2(66f, -30f), b1 = new V2(66f, 30f); m = new WolfMock { Len = 2.7f, Foes = new[] { A, B, new V2(160f, 4f), new V2(304f, 2f) }, Zoom = 3.5f, Look = new V2(128f, -8f) };
          const float grip = 0.52f, pull = 0.62f, home = 1.16f, drop = 1.32f; Func<int, float, V2> drag = (k, t) => { float u = RoL(t, pull, home); u = u * u * (1.6f - 0.6f * u); V2 p = V2.Lerp(k == 0 ? A : B, k == 0 ? a1 : b1, u); return p + new V2(0f, 3.5f * Mathf.Sin(t * 40f + k) * (u > 0f && u < 1f ? 1f : 0f)); };
          m.Herd = (k, t, p) => k < 2 ? drag(k, t) : p;
          m.Body = "h 0 12 9 27,.07 13 4 40,.12 16 3 40,.18 13 4 40,.24 16 3 40,.4 13 4 40,.6 10 12 30,1.1 10 13 30,1.28 2 15 50,1.36 22 9 18,1.55 20 9 18,2 12 9 27|b 0 -16 24,.07 -6 -2,.4 -6 -2,.6 -16 24,1.28 -14 60,1.36 -10 -10,2 -16 24"
            + "|l 0 5 -14 21,.1 24 -7 36,.2 20 -10 36,.26 26 -5 36,.5 25 -6 34,.62 24 -8 28,.72 4 -18 20,.84 22 -10 28,.96 4 -18 20,1.08 20 -10 28,1.28 4 -16 50,1.36 23 -8 16,1.55 21 -8 16,2 5 -14 21|n 0 8,.12 18,.18 10,.25 20,.5 12,.62 22,.74 -2,.86 18,.98 -2,1.1 14,1.28 -12,1.36 40,1.55 32,2 8"
            + "|c 0 2,.12 5,.25 6,.62 8,.74 4,.86 8,.98 4,1.28 0,1.36 13,1.55 10,2 2|w 0 6,.12 10,.62 12,.74 -16,.86 10,.98 -16,1.1 6,1.36 0,2 6|u 1.18 0,1.28 9,1.35 0|R 0 -4 6,.62 -9 8,1.28 -4 8 6,1.36 9 9 0,2 -4 6 0|L 0 6 -6,.62 11 -7,1.28 2 -8 6,1.36 11 -8 0,2 6 -6 0|e .1 0,.13 1,.3 1,.4 0,1.2 0,1.3 1,1.5 0";
          m.Packs = new float[4][][];
          for (int k = 0; k < 4; k++) { int e = k % 2; float y = e == 0 ? -1f : 1f; V2 o = k < 2 ? new V2(-22f, -15f * y) : new V2(-16f, 18f * y); var s = WmStand(k, 0f); V2 p = (e == 0 ? A : B) + o; var w = new List<float[]> { s, WmK(0.14f, s[1], s[2], 0f, 0f), WmK(grip - 0.13f, p.X - 62f, p.Y * 0.84f, 24f), WmK(grip, p.X, p.Y) };
            for (float t = pull; t <= home; t += 0.03f) { V2 q = drag(e, t) + o; w.Add(WmK(t, q.X, q.Y)); } V2 z = drag(e, 3f) + o; w.Add(WmK(1.2f, z.X, z.Y, 10f, 1f)); w.Add(WmK(1.3f, z.X - 24f, z.Y + y * 22f, 0f, 1f)); w.Add(WmStand(k, 1.8f)); w.Add(WmStand(k, 3f)); m.Packs[k] = w.ToArray(); m.Bite(k, grip); m.Bite(k, 1.2f); m.Faces.Add(WmK(k, grip - 0.02f, 1.5f, e == 0 ? -1f : -2f, 0f)); }
          m.Held = (k, t) => t > grip && t < 1.2f ? 0.28f : 0f; m.Hit(0, grip, 0f, 0f, 9f, 0.16f); m.Hit(1, grip, 0f, 0f, 9f, 0.16f); m.Hit(2, 0.99f, 26f, 2f, 34f, 0.5f); m.Stuns.Add(WmK(2, 1.4f, 2.6f)); for (int i = 0; i < 2; i++) { m.Hit(i, drop + 0.03f, 20f, i == 0 ? -8f : 8f, 30f, 0.45f); m.Stuns.Add(WmK(i, grip, 2.7f)); } m.Stop(grip, 0.04f, 4f); m.Stop(0.99f, 0.02f, 4f); m.Stop(1.36f, 0.08f, 9f);
          m.Draw = (a, t) => {
            a.WmBlow(0.12f, -0.16f, 210f, 30f, WmMoon); a.WmBlow(0.24f, 0.16f, 210f, 30f, WmMoon); for (int k = 0; k < 4; k++) a.WmRun(k, 0.16f, grip, WmMoon, 10f);
            for (int e = 0; e < 2; e++) { V2 p = e == 0 ? A : B; if (t > 0.14f && t < grip) { V2 o = wmHome + p; float z = 1f + 1.2f * (1f - RoOut(t, 0.14f, 0.32f)); a.EfBegin(o); a.EfDown(); a.Arc(o, 22f * z, 2.6f, WmEmber.WithAlpha(0.95f), 30); a.EfUp(); a.EfEnd(); a.WmPaw(p, 58f, 1.1f * z, WmEmber, RoL(t, 0.14f, 0.2f)); } a.WmJaws(p, grip, 24f, WmMoon, 0.12f); a.WmNip(p, grip, e == 0 ? 0.7f : 2.4f, 21 + e, WmMoon, 22f);
              if (t > pull) { float gone = 1f - RoL(t, 1.5f, 2.2f); V2 o = wmHome + p; a.EfBegin(o); a.EfDown(); for (int s = -1; s <= 1; s += 2) { V2 q = p; const int n = 14; for (int i = 1; i <= n; i++) { float at = Mathf.Lerp(pull, Mathf.Min(t, home), i / (float)n); V2 v = drag(e, at); a.Line(wmHome + q + new V2(4f, 6f * s), wmHome + v + new V2(4f, 6f * s), 3.4f, WmMoon.WithAlpha(0.5f * gone * (0.25f + 0.75f * i / n))); q = v; } } a.EfUp(); a.EfEnd(); }  // the marks its heels leave
              for (int i = 0; i < 8; i++) { float at = pull + 0.065f * i; if (at < home) a.WmPuffs(drag(e, at), at, 7 * i + e, 1f, 5); } }
            a.WmNip(new V2(160f, 4f), 0.99f, 1.2f, 66, WmIvory, 18f); V2 c = new V2(66f, 0f); if (t > pull && t < 1.36f) a.WmZone(c, 62f, RoL(t, pull, pull + 0.1f), WmEmber, RoL(t, pull, 1.36f)); a.WmBurst(c, 62f, 1.36f, 71, WmEmber); };
          return m; }
      }
      throw new Exception("no look " + id);
    }
  }
}
static partial class Shot {
  static bool WolfClip(string name, Action frame) {
    var env = Environment.GetEnvironmentVariable("WOLFMOCK"); if (env == null) return false;
    var q = env.Split(','); string look = q[0]; int every = q.Length > 1 ? int.Parse(q[1]) : 1, n = 0; var inv = System.Globalization.CultureInfo.InvariantCulture; const BindingFlags inst = BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance; var g = host.Game; g.Bot = false;
    g.Enemies.Clear(); g.Bullets.Clear(); g.Zones.Clear(); g.Orbs.Clear(); g.Coins.Clear(); g.Loots.Clear(); g.Patches.Clear(); g.Props.Clear(); g.Minions.Clear(); g.Effects.Clear(); g.RoomsUp = false; g.Layout = LayoutId.Open; g.LayoutAge = 5f;
    V2 home = new V2(560f, 460f); foreach (var p in g.Players.Values) { p.Stats = new Stats(); p.AegisT = 0f; foreach (var sl in p.Slots) sl.Id = AbilityId.None; if (p != me) p.Pos = p.Disp = new V2(150f, 820f); }
    me.Kit = Kit.Summoner; me.Role = Role.Dps; me.Def = Defs.Get(Role.Dps); me.Weapon = Defs.WeaponOf(WeaponId.WolfWhistle); me.MaxHp = me.Hp = me.Def.Hp; me.Pos = me.Disp = home; me.Aim = 0f; me.PackStarted = true; me.PackKills = 4; me.LevelFlash = 0f;
    bool today = look == "today"; var m = today ? null : ArenaApp.WmMake(look); V2[] spots = today ? new[] { new V2(188f, 0f), new V2(232f, -46f), new V2(240f, 44f) } : m.Foes;
    var spawn = typeof(Game).GetMethod("SpawnEnemyAt", inst); var foes = new List<Enemy>(); foreach (var s in spots) { var e = (Enemy)spawn.Invoke(g, new object[] { EnemyType.Grunt, home + s, 0f, 0, false }); e.SpawnT = 0f; e.Spawning = false; e.Pos = e.Disp = home + s; e.Ang = e.Facing = MathX.Pi; e.Hp = e.MaxHp = 1e6f; foes.Add(e); }
    var addWolf = typeof(Game).GetMethod("AddWolf", inst); var pack = new List<Minion>(); float[][] stand = { new[] { -4f, -46f }, new[] { -4f, 46f }, new[] { -42f, -30f }, new[] { -42f, 30f } };
    foreach (var s in stand) { var w = (Minion)addWolf.Invoke(g, new object[] { me, (V2?)(home + new V2(s[0], s[1])) }); w.Aim = 0f; w.Disp = w.Pos; pack.Add(w); }
    Minion big = null; if (!today && m.Big != null) { big = (Minion)addWolf.Invoke(g, new object[] { me, (V2?)home }); big.Alpha = 4; big.Scale = m.BigScale; g.Minions.Remove(big.Id); }
    ArenaApp.wmNow = m; ArenaApp.wmHome = home; ArenaApp.wmIds = pack.Select(w => w.Id).Concat(big != null ? new[] { big.Id } : new int[0]).ToArray();
    var set = new Action<string, object>((k, v) => typeof(ArenaApp).GetField(k, f2).SetValue(app, v)); Input.mousePosition = new Vector3(-400f, 360f, 0f); set("aimLine", false); var clearAir = typeof(ArenaApp).GetMethod("ClearAirTrails", f2); float zoom = float.Parse(Environment.GetEnvironmentVariable("WMZOOM") ?? (today ? "3.6" : m.Zoom.ToString(inv)), inv); V2 cam = today ? new V2(112f, -8f) : m.Look;
    var stops = today ? new List<float[]>() : Enumerable.Range(0, m.Stops.Count / 2).Select(i => new[] { m.Stops[2 * i], m.Stops[2 * i + 1] }).OrderBy(s => s[0]).ToList(); Func<float, float> script = real => { float t = real; foreach (var s in stops) if (t > s[0]) t = Mathf.Max(s[0], t - s[1]); return t; };
    float len = today ? 3.4f : m.Len + stops.Sum(s => s[1]), was = 0f; var steps = new List<string>(); var aims = new float[5]; var alt = typeof(Game).GetMethod("HostWeaponDash", inst); bool merged = false;
    for (int i = -60; i < len * 60f; i++) {
      float real = Mathf.Max(0f, i / 60f), t = script(real), dt = i <= 0 ? 1f / 60f : Mathf.Max(0f, t - was); was = t; ArenaApp.wmT = t; g.State = MatchState.Fighting; me.InvulnT = 0f; me.Flash = 0f; me.Hp = me.MaxHp; V2 shake = V2.Zero; string say = "";
      if (today) {  // the game itself: darts at the one in the middle, then Alt
        if (i >= 0) { me.Pos = home; me.InvulnT = 1f; if (!merged && t >= 2.1f) { merged = true; alt.Invoke(g, new object[] { me.Id, 31, home }); } HostInput = () => new PlayerInput { AimAt = home + spots[0], Fire = t < 2f };
          host.Poll(); g.FixedStep(1f / 60f, new PlayerInput { AimAt = home + spots[0], Fire = t < 2f }); g.Update(1f / 60f); g.Orbs.Clear(); g.Coins.Clear(); me.InvulnT = 0f; foreach (var id in g.Enemies.Keys.ToList()) if (!foes.Contains(g.Enemies[id])) g.Enemies.Remove(id);
          for (int k = 0; k < foes.Count; k++) { var e = foes[k]; e.Hp = e.MaxHp; e.FireT = 99f; e.Pos = e.Disp = home + spots[k]; e.KnockLeft = V2.Zero; } me.Pos = me.Disp = home; foreach (var w in g.Minions.Values) w.Disp = w.Pos; }
        say = t < 2f ? "HOLD FIRE" : "ALT";
      } else {
        g.Effects.Clear(); me.Pos = me.Disp = home + m.Base(t); me.Aim = m.Aim(t); me.AimAt = me.Pos + V2.FromAngle(me.Aim) * 220f;
        for (int k = 0; k < foes.Count; k++) { var e = foes[k]; bool fl, st; Vector3 at = m.Foe(k, t, out fl, out st); e.Pos = e.Disp = home + new V2(at.x, at.y); e.Ang = e.Facing = MathX.Pi; e.StunT = st ? 0.3f : 0f; e.FireT = 99f; e.AirFrom = 0f; e.AirMax = 0.96f; e.AirT = at.z <= 0.3f ? 0f : 0.96f * (1f - Mathf.Asin(Mathf.Clamp01(at.z / 60.8f)) / MathX.Pi); e.Flash = fl ? 0.1f : 0f; }
        bool one = big != null && t >= m.BigFrom && t < m.BigTo;
        for (int k = 0; k < (big != null ? 5 : 4); k++) {
          var w = k == 4 ? big : pack[k]; bool here = k == 4 ? one : !one; if (!here) { g.Minions.Remove(w.Id); continue; } bool fresh = !g.Minions.ContainsKey(w.Id); g.Minions[w.Id] = w;
          Vector3 at = m.Wolf(k, t), a0 = m.Wolf(k, t - 0.02f), a1 = m.Wolf(k, t + 0.02f); V2 v = new V2(a1.x - a0.x, a1.y - a0.y) * 25f; float want = v.Length > 45f ? v.Angle : me.Aim;
          foreach (var f in m.Faces) if ((int)f[0] == k && t >= f[1] && t < f[2]) { V2 to = f[3] < 0f ? foes[(int)(-f[3]) - 1].Pos - home : new V2(f[3], f[4]); want = (to - new V2(at.x, at.y)).Angle; }
          float d = MathX.WrapPi(want - aims[k]); aims[k] = fresh || i <= 0 ? want : aims[k] + Mathf.Clamp(d, -16f * dt - Mathf.Abs(d) * 0.16f, 16f * dt + Mathf.Abs(d) * 0.16f); w.Pos = w.Disp = home + new V2(at.x, at.y); w.Aim = aims[k]; w.T = -1f; w.Hp = w.MaxHp; w.GuardFrac = 1f;
        }
        var sh = m.Shakes; for (int k = 0; k < sh.Count; k += 2) { float a = t - sh[k]; if (a >= 0f && a < 0.22f) shake += V2.FromAngle(real * 95f + k) * (sh[k + 1] * (1f - a / 0.22f) * 0.55f); }
      }
      g.AnimT += today ? 0f : dt; Time.time += dt; Time.unscaledTime += dt; Time.deltaTime = Time.unscaledDeltaTime = dt; Time.frameCount++; set("camZoom", zoom); set("camFocus", home + cam + shake); set("tdLean", V2.Zero); set("trauma", 0f);
      if (i >= 0 && i % every == 0) { GpuRecord(name + "-" + n++.ToString("000"), true, frame); steps.Add(Environment.GetEnvironmentVariable("WMLABEL") == "1" ? t.ToString("0.00", inv) : say); } else { Graphics.Card = (a, x, y, z) => { }; frame(); Graphics.Card = null; }
      if (!today) clearAir.Invoke(app, null);  // (their light here is the move's own)
      GL.Tris.Clear(); GUI.Log.Clear();
    }
    File.WriteAllLines(name + ".steps", steps); Console.Error.WriteLine("{0} frames", n); Environment.Exit(0); return true;
  }
}
