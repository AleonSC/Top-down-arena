using System; using System.Collections.Generic; using System.Globalization; using System.IO; using System.Linq; using System.Reflection; using Arena; using UnityEngine;
// The Blood Brawler as the game has it, and the mockups its rework was picked from (Docs/BloodBrawler.md), drawn with the real 3D draw code and shown by brawlermock.sh.
//   BWMOCK=<show>[,<every>[,<from>,<to>]] (GPU=1 VIEW=3d). Shows: today (the string as the game draws it), todayflail, todayhammer (its Alt, the Puppet Flail; on a heavy one), then the mockups: heavy, boxer (the same string,
//   the real Fire, the real hits), grip, flail, barrage, falling, clap (new Alts, from their own clock: BwAlts has who is where, who is hit and when).
// The game has its own of `boxer` and `flail` (BloodBoxer3D.cs): brawlermock.sh compiles copies of WorldRenderer.cs and WorldEffects.cs that ask BwDraw first. The hands and the boxer are Tools/Blender/weapon_brawler.py's.
namespace Arena {
  public partial class ArenaApp {
    public static string bwLook, bwAlt; public static float bwT; public static V2 bwHome; public static readonly List<Enemy> bwFoes = new List<Enemy>(); public static readonly List<V2> bwFrom = new List<V2>();
    static readonly Rgba BwMid = Hx(0xb3162c), BwDust = Hx(0x8a6a62);
    static float BwH(int i) => Hash01(i * 7 + 5);
    static float BwTurn(float a, float b) => MathX.Fmod(b - a + 540f, 360f) - 180f;
    static float BwOut(float x) { x = Mathf.Clamp01(x); return 1f - (1f - x) * (1f - x) * (1f - x); }
    static float BwIn(float x) { x = Mathf.Clamp01(x); return x * x * x; }
    static float BwSoft(float x) { x = Mathf.Clamp01(x); return x * x * (3f - 2f * x); }
    static Vector3 Bw3(V2 p, float z) => new Vector3(p.X, p.Y, Mathf.Max(0.5f, z));
    static V2 BwXY(Vector3 v) => new V2(v.x, v.y);

    // --- A hand: where it is, how it's turned, what shape it makes ----------------------------------------------------------------
    public struct BwHand {
      public Vector3 P; public float Yaw, Pitch, Roll, S, A; public char Shape;  // (degrees; S its size; A how solid; Shape f fist, p open palm, c claw)
      public Vector3 Way { get { float c = Mathf.Cos(Pitch * Mathf.Deg2Rad); return new Vector3(Mathf.Cos(Yaw * Mathf.Deg2Rad) * c, Mathf.Sin(Yaw * Mathf.Deg2Rad) * c, Mathf.Sin(Pitch * Mathf.Deg2Rad)); } }
      public Vector3 Wrist => P - Way * (15f * S);
      public BwHand Toward(BwHand b, float k) => new BwHand { P = Vector3.Lerp(P, b.P, k), Yaw = Yaw + (b.Yaw - Yaw) * k, Pitch = Pitch + (b.Pitch - Pitch) * k, Roll = Roll + (b.Roll - Roll) * k, S = S + (b.S - S) * k, A = A + (b.A - A) * k, Shape = k < 0.5f ? Shape : b.Shape };
      public BwHand Less(BwHand b) => new BwHand { P = P - b.P, Yaw = BwTurn(b.Yaw, Yaw), Pitch = Pitch - b.Pitch, Roll = BwTurn(b.Roll, Roll), S = S - b.S };
      public BwHand Plus(BwHand b, float k) { var r = this; r.P += b.P * k; r.Yaw += b.Yaw * k; r.Pitch += b.Pitch * k; r.Roll += b.Roll * k; r.S += b.S * k; return r; }
    }

    /// A hand's way through a move: "t x y z yaw pitch roll size shape,..." (x ahead, y to the right, z off the floor), through its poses without swinging past any.
    public sealed class BwTrack {
      readonly float[] T; readonly float[][] V; readonly char[] Sh;
      public BwTrack(string s) {
        var keys = s.Split(','); T = new float[keys.Length]; V = new float[keys.Length][]; Sh = new char[keys.Length];
        for (int i = 0; i < keys.Length; i++) { var q = keys[i].Trim().Split(' '); T[i] = float.Parse(q[0], CultureInfo.InvariantCulture); V[i] = Enumerable.Range(1, 7).Select(k => float.Parse(q[k], CultureInfo.InvariantCulture)).ToArray(); Sh[i] = q.Length > 8 ? q[8][0] : i > 0 ? Sh[i - 1] : 'f'; }
      }
      static float Slope(float a, float b) => a * b <= 0f ? 0f : 2f * a * b / (a + b);
      float At(int k, float t) {
        int n = T.Length, i = 0; if (t <= T[0]) return V[0][k]; if (t >= T[n - 1]) return V[n - 1][k]; while (t >= T[i + 1]) i++;
        float h = T[i + 1] - T[i], u = (t - T[i]) / h, d = (V[i + 1][k] - V[i][k]) / h, a = i > 0 ? Slope((V[i][k] - V[i - 1][k]) / (T[i] - T[i - 1]), d) : 0f, b = i + 2 < n ? Slope(d, (V[i + 2][k] - V[i + 1][k]) / (T[i + 2] - T[i + 1])) : 0f, u2 = u * u, u3 = u2 * u;
        return (2f * u3 - 3f * u2 + 1f) * V[i][k] + (u3 - 2f * u2 + u) * h * a + (3f * u2 - 2f * u3) * V[i + 1][k] + (u3 - u2) * h * b;
      }
      public BwHand At(float t) { int i = 0; while (i + 1 < T.Length && t >= T[i + 1]) i++; return new BwHand { P = new Vector3(At(0, t), At(1, t), At(2, t)), Yaw = At(3, t), Pitch = At(4, t), Roll = At(5, t), S = At(6, t), A = 1f, Shape = Sh[i] }; }
    }

    static BwHand BwSet(V2 o, float ang, float z, BwHand h) {  // out of a frame: round `o`, ahead along `ang`
      V2 d = V2.FromAngle(ang), n = BsRight(d), p = o + d * h.P.x + n * h.P.y; h.P = new Vector3(p.X, p.Y, Mathf.Max(3f, h.P.z + z)); h.Yaw += ang * Mathf.Rad2Deg; return h;
    }

    // --- The string -----------------------------------------------------------------------------------------------------------------
    // [move][0 left, 1 right], in its target's frame, in the move's own seconds (Game.BfMoves has when each lands). Every wind-up starts while the other hand is still landing.
    static readonly BwTrack[][] BwMoves = {
      new[] { new BwTrack("0 -62 -25 30 8 0 25 1"), new BwTrack("0 -72 28 27 -10 0 -25 1") },  // the guard
      new[] { new BwTrack("0 -66 -22 30 6 0 20 1,.026 -80 -24 31 6 0 10 .95,.077 -15 -3 27 0 0 95 1.3,.105 -11 -2 27 0 0 100 1.28,.2 -62 -26 32 8 0 25 1"), new BwTrack("0 -76 30 28 -10 0 -25 1,.1 -88 40 32 -18 0 -45 1,.22 -98 46 36 -24 6 -70 1.05") },
      new[] { new BwTrack("0 -60 -25 31 8 0 25 1,.126 -84 -30 34 12 0 35 1,.28 -70 -28 26 8 -6 30 1"), new BwTrack("0 -98 46 36 -24 6 -70 1.05,.05 -112 50 38 -26 6 -80 1.1,.126 -13 3 27 -4 -4 -170 1.55,.165 -4 -2 25 8 -5 -178 1.5,.28 -52 26 14 -6 -10 -80 1.05") },
      new[] { new BwTrack("0 -66 -27 28 8 0 25 1,.16 -56 -30 36 14 0 35 1,.36 -44 -26 16 8 10 20 1"), new BwTrack("0 -60 28 12 -14 -8 -60 1.05,.07 -66 26 5 -16 4 -60 1.15,.125 -36 14 5 -14 26 -80 1.3,.162 -9 2 20 0 74 -90 1.7,.21 -4 0 74 0 80 -90 1.75,.27 -8 2 84 0 74 -90 1.5,.36 -44 24 30 -10 20 -50 1.05") },
      new[] { new BwTrack("0 -40 -26 0 12 14 40 1,.085 -40 -24 -12 14 30 60 1.15,.147 -9 -4 -2 4 76 90 1.6,.19 -5 -4 34 0 80 90 1.6,.3 -30 -22 30 10 40 60 1.1,.42 -58 -26 6 10 0 25 1"), new BwTrack("0 -48 26 6 -12 0 -40 1,.16 -52 32 -12 -20 20 -60 1.1,.2 -34 20 -14 -14 40 -80 1.3,.252 -8 3 0 -2 78 -90 1.9,.3 -3 2 44 0 80 -90 1.9,.36 -14 6 48 -4 66 -80 1.5,.42 -60 28 12 -10 0 -30 1.05") },
      null,  // the Flurry: BwFlurry
      new[] { new BwTrack("0 -52 -40 28 24 4 60 1.05 p,.07 -34 -56 32 62 4 85 1.35 p,.132 -3 -19 25 58 -4 90 1.3 c,.2 -6 -18 27 40 10 90 1.25 c,.33 -12 -18 30 30 18 90 1.2 c,.44 -44 -30 30 14 0 50 1.05 p"), new BwTrack("0 -52 40 28 -24 4 -60 1.05 p,.07 -34 56 32 -62 4 -85 1.35 p,.132 -3 19 25 -58 -4 -90 1.3 c,.2 -6 18 27 -40 10 -90 1.25 c,.33 -12 18 30 -30 18 -90 1.2 c,.44 -56 34 32 -14 0 -50 1.05 c") },
      new[] { new BwTrack("0 -44 -30 30 14 0 50 1.05 p,.1 -26 -34 44 40 -10 70 1.25 p,.15 -4 -18 34 48 -28 84 1.25 c,.42 -5 -18 34 48 -28 84 1.25 c,.47 -14 -34 36 40 0 70 1.2 p,.6 -60 -30 32 10 0 25 1 f"), new BwTrack("0 -64 34 32 -14 4 -50 1.1 c,.13 -104 44 46 -20 -8 -40 1.3 c,.17 -108 42 46 -18 -10 -30 1.35 c,.21 -9 3 26 -2 -6 -90 1.4 c,.3 -4 1 25 0 -4 -190 1.3 c,.385 -4 1 25 0 0 -270 1.3 c,.45 -66 22 58 -4 38 -200 1.45 c,.56 -74 20 62 -4 62 -180 1.45 c,.62 -74 20 61 -4 66 -180 1.6 f,.8 -72 26 34 -8 10 -60 1.05 f") },
    };
    const float BwRipCrush = 0.6f;

    /// The Flurry: six straights from wherever each hand was drawn back to, higher and lower, the last from behind your ear.
    static void BwFlurry(float t, out BwHand l, out BwHand r) {
      var hits = Game.BfMoves[5].HitAt; float dur = Game.BfMoves[5].Dur; BwHand[] h = { BwMoves[0][0].At(0f), BwMoves[0][1].At(0f) };
      for (int s = 0; s < 2; s++) { float side = s == 0 ? -1f : 1f; h[s].P = new Vector3(-70f, side * 26f, 30f); h[s].Roll = -side * 25f;
        for (int i = s; i < 6; i += 2) { float a = t - hits[i] * dur, was = i < 2 ? -0.075f : -0.1f; if (a < was || a > 0.075f) continue; bool last = i == 5; float k = a < 0f ? BwIn(1f - a / was) : 1f - BwSoft(a / 0.075f); h[s] = h[s].Toward(BwFlurryAt(i), k); if (last && a < 0f) { float w = Mathf.Sin(Mathf.Clamp01(1f - a / was) * MathX.Pi) * (1f - k); h[s].P += new Vector3(-34f * w, 12f * w, 10f * w); } } }
      l = h[0]; r = h[1];
    }
    static BwHand BwFlurryAt(int i) { float side = i % 2 == 0 ? -1f : 1f; return new BwHand { P = new Vector3(i == 5 ? -10f : -15f, new[] { -9f, 8f, -3f, 11f, -11f, 2f }[i], new[] { 32f, 22f, 38f, 30f, 19f, 28f }[i]), Yaw = side * -5f, Pitch = 0f, Roll = -side * 95f, S = i == 5 ? 1.75f : 1.2f, A = 1f, Shape = 'f' }; }

    sealed class BwState { public BwHand L, R, OffL, OffR; public Effect Move; public float At = -1f, Clock; public readonly List<Vector3> TL = new List<Vector3>(), TR = new List<Vector3>(); public Vector3 Body; public float BodyYaw, Twist, Lean; }
    BwState bw = new BwState();

    // --- Drawing them ---------------------------------------------------------------------------------------------------------------
    void BwDrawHand(BwHand h, bool left, float a = 1f) {
      a *= h.A; if (a <= 0.03f || h.S < 0.05f) return; float pitch = Mathf.Clamp(h.Pitch, -80f, 80f);
      wpMirror = left; wpTint = Rgba.White; string part = h.Shape == 'p' ? "PhantomPalm" : h.Shape == 'c' ? "PhantomClaw" : "PhantomFist";
      WpLoose(part, BwXY(h.P), h.Yaw * Mathf.Deg2Rad, h.P.z, a, 1.05f * h.S, h.Roll * Mathf.Deg2Rad, Mathf.Tan(pitch * Mathf.Deg2Rad), null, 0f, a < 0.9f ? new Rgba(1f, 0.3f, 0.4f) : new Rgba(1f, 0.55f, 0.6f), null, "WeaponsBrawler"); wpMirror = false;
    }

    /// The blood a fast hand leaves in the air: wide at the fist, torn into strands at its tail.
    void BwTrail(List<Vector3> tr, float s, float a = 1f) {
      if (tr.Count < 3) return; float len = 0f; for (int i = 1; i < tr.Count; i++) len += (tr[i] - tr[i - 1]).magnitude; float k = Mathf.Clamp01((len - 14f) / 50f) * a; if (k <= 0.02f) return; int n = tr.Count - 1;
      for (int i = 1; i <= n; i++) { float u0 = (i - 1f) / n, u1 = i / (float)n; EfStick(tr[i - 1], tr[i], 20f * s * (1f - u0), 20f * s * (1f - u1), BwMid.WithAlpha(0.6f * k * (1f - u0)), BsDark.WithAlpha(0.6f * k * (1f - u1)));
        for (int j = -1; j <= 1; j++) { Vector3 o0 = new Vector3(0f, 0f, j * 7f * s * (1f + 0.4f * u0)), o1 = new Vector3(0f, 0f, j * 7f * s * (1f + 0.4f * u1)); EfStick(tr[i - 1] + o0, tr[i] + o1, 3.4f * s * (1f - u0), 3.4f * s * (1f - u1), (j == 0 ? BsHot : BsBright).WithAlpha(0.8f * k * (1f - u0)), BsRedC.WithAlpha(0.5f * k * (1f - u1))); } }
    }

    /// A cord of two veins wound round each other from your hand to `b`; `pulse` 0-1: a beat of blood on its way to the fist; `taut` 0-1.
    void BwCord(Vector3 a, Vector3 b, float t, float pulse, float taut, float w = 1f) {
      Vector3 d = b - a; float len = d.magnitude; if (len < 6f) return; Vector3 f = d / len, s = Vector3.Cross(f, new Vector3(0f, 0f, 1f)).normalized, u = Vector3.Cross(s, f); int n = Mathf.Clamp((int)(len / 9f), 5, 30); float sag = (1f - taut) * Mathf.Min(16f, len * 0.12f);
      Func<float, Vector3> mid = q => { Vector3 p = a + d * q - new Vector3(0f, 0f, sag * 4f * q * (1f - q)); p.z = Mathf.Max(p.z, 2f); return p; };
      for (int k = 0; k < 2; k++) { Vector3 p = a; float w0 = 1f;
        for (int i = 1; i <= n; i++) { float q = i / (float)n, an = q * len * 0.11f - t * 5f + k * MathX.Pi, r = 2.5f * w * Mathf.Sin(q * MathX.Pi), g = pulse > 0f && pulse < 1f ? Mathf.Exp(-(q - pulse) * (q - pulse) * 160f) : 0f; Vector3 at = mid(q) + (s * Mathf.Cos(an) + u * Mathf.Sin(an)) * (r + 1.6f * g); float wide = (2.6f + 0.8f * Mathf.Sin(q * 40f)) * w * (1f + 1.6f * g);
          Rgba c = (k == 0 ? BsRedC : BwMid).Mix(BsHot, g * 0.8f); EfStick(p, at, w0, wide, c, c); p = at; w0 = wide; } }
      if (pulse > 0f && pulse < 1f) { Vector3 p = mid(pulse); EfPuff(BwXY(p), p.z, 8f * w, BsBright.WithAlpha(0.6f)); }
    }

    void BwHoop(Vector3 c, Vector3 way, float r, float w, Rgba col) {
      Vector3 s = Vector3.Cross(way, Mathf.Abs(way.z) > 0.9f ? new Vector3(1f, 0f, 0f) : new Vector3(0f, 0f, 1f)).normalized, u = Vector3.Cross(s, way); Vector3 p = c + s * r;
      for (int i = 1; i <= 24; i++) { float a = MathX.Tau * i / 24f; Vector3 q = c + s * (Mathf.Cos(a) * r) + u * (Mathf.Sin(a) * r); if (q.z > 0.5f && p.z > 0.5f) EfStick(p, q, w, w, col, col); p = q; }
    }

    /// A blow landing: a small white heart, a hoop standing across the way it went, the blood knocked out the far side.
    void BwImpact(Vector3 at, Vector3 way, float a, float size, int seed) {
      const float life = 0.34f; if (a < 0f || a > life) return; way = way.normalized; float k = a / life, e = BwOut(k * 1.3f), f = 1f - k; Vector3 s = Vector3.Cross(way, Mathf.Abs(way.z) > 0.9f ? new Vector3(1f, 0f, 0f) : new Vector3(0f, 0f, 1f)).normalized, u = Vector3.Cross(s, way);
      if (a < 0.07f) { float q = 1f - a / 0.07f; EfBall(BwXY(at), at.z, 7f * size * q, Rgba.White); for (int i = 0; i < 6; i++) { float an = i * MathX.Tau / 6f + seed; Vector3 o = s * Mathf.Cos(an) + u * Mathf.Sin(an) - way * 0.25f; EfStick(at + o * (6f * size), at + o * ((12f + 16f * BwH(seed + i)) * size), 3.2f * size * q, 0.4f, Rgba.White, BsHot.WithAlpha(0.2f)); } }
      BwHoop(at + way * (10f * size * e), way, (8f + 24f * e) * size, 4.6f * size * f * f + 0.4f, BsBright.WithAlpha(f)); BwHoop(at + way * (24f * size * e), way, (5f + 15f * e) * size, 2.6f * size * f * f + 0.3f, BsHot.WithAlpha(f * 0.8f));
      int n = (int)(8 + 5 * size); for (int i = 0; i < n; i++) { float an = i * 2.4f + seed, open = 0.18f + 0.5f * BwH(seed + i * 3), l = (24f + 44f * BwH(seed + i)) * size; Vector3 d = (way + (s * Mathf.Cos(an) + u * Mathf.Sin(an)) * open).normalized, h = at + d * (l * e + 6f), b = at + d * (l * BwOut(k * 0.8f - 0.12f) * 0.8f + 2f); float drop = 60f * a * a * (1f + BwH(i)); h.z = Mathf.Max(1f, h.z - drop); b.z = Mathf.Max(1f, b.z - drop * 0.6f); EfStick(h, b, (4.2f + 2.4f * BwH(i + 9)) * size * f + 0.3f, 0.5f, BsRedC.Mix(BsHot, 0.5f * f * BwH(i + 4)), BsDark.WithAlpha(0.5f * f)); if (i % 2 == 0) EfBall(BwXY(h), h.z, (1.6f + 1.8f * BwH(i + 2)) * size * f + 0.3f, BsRedC); }
    }

    /// The floor broken: a dent, cracks run out of it with blood in them, the dust and the wave.
    void BwCrater(V2 at, float R, float a, int seed) {
      if (a < 0f || a > 1.6f) return; float e = BwOut(a / 0.18f), fade = Mathf.Clamp01((1.6f - a) / 0.6f);
      EfDown(); Circle(at, R * 0.62f * e, BsDark.WithAlpha(0.55f * fade), 30); Circle(at, R * 0.36f * e, new Rgba(0.06f, 0f, 0.02f).WithAlpha(0.7f * fade), 26);
      for (int i = 0; i < 11; i++) { float an = i * MathX.Tau / 11f + 0.3f * BwH(seed + i); V2 p = at + V2.FromAngle(an) * (R * 0.2f); for (int j = 0; j < 4; j++) { an += (BwH(seed + i * 5 + j) - 0.5f) * 0.9f; V2 q = p + V2.FromAngle(an) * (R * (0.17f + 0.12f * BwH(i + j)) * e); Line(p, q, (6f - 1.4f * j) * R / 90f, new Rgba(0.05f, 0f, 0.02f).WithAlpha(0.85f * fade)); Line(p, q, (2.6f - 0.6f * j) * R / 90f, BsRedC.Mix(BsBright, Mathf.Clamp01(1f - a * 2f)).WithAlpha(0.9f * fade)); p = q; } } EfUp(EfHand);
      float w = Mathf.Clamp01(1f - a / 0.45f); if (w > 0f) { EfWave(at, R * (0.35f + 0.75f * BwOut(a / 0.4f)), R * 0.42f * w, BsRedC.WithAlpha(0.95f * w), 44); EfWave(at, R * (0.2f + 0.6f * BwOut(a / 0.4f)), R * 0.7f * w * (1f - w * 0.4f), BsBright.WithAlpha(0.6f * w), 40, 0.3f); EfHoop(at, 3f, R * (0.4f + 0.85f * BwOut(a / 0.35f)), 5f * w, BsHot.WithAlpha(w), 44); }
      for (int i = 0; i < 26; i++) { V2 d = V2.FromAngle(i * 2.4f + seed); float v = R * (0.5f + 1.6f * BwH(seed + i + 11)), up = 90f + 190f * BwH(seed + i + 23); Func<float, Vector3> way = q => Bw3(at + d * (R * 0.25f + v * q), 6f + up * q - 330f * q * q); if (6f + up * a - 330f * a * a < 0f) continue; EfStick(way(a), way(Mathf.Max(0f, a - 0.055f)), 5.4f * R / 90f, 0.6f, BsRedC.Mix(BsHot, 0.3f * BwH(i)), BsDark.WithAlpha(0.3f)); }
      for (int i = 0; i < 9; i++) { float s = Mathf.Clamp01(a / 0.8f); if (s >= 1f) break; V2 q = at + V2.FromAngle(i * 0.7f) * (R * (0.45f + 0.7f * BwOut(s))); EfPuff(q, 7f + 12f * s, (11f + 13f * s) * R / 90f, BwDust.WithAlpha(0.42f * (1f - s))); }
    }

    /// The heart he tears out, beating in the claw until it closes.
    void BwHeart(BwHand h, float t, float crush) {
      Vector3 at = h.P + h.Way * (17f * h.S); float beat = Mathf.Max(0f, Mathf.Sin(t * 21f)), s = 11f * (1f + 0.16f * beat) * (1f - 0.55f * crush); if (crush < 0.98f) MsHeartForm(7300, BwXY(at), s, at.z - s * 0.9f, BsRedC.Mix(BsHot, 0.2f * beat + 0.5f * crush), beat * 0.6f, t, 1f);
      for (int i = 0; i < 5; i++) { float an = i * 1.25f + t; Vector3 p = at + new Vector3(Mathf.Cos(an) * 6f, Mathf.Sin(an) * 6f, -4f), q = p + new Vector3(Mathf.Cos(an) * 5f, Mathf.Sin(an) * 5f, -12f - 8f * BwH(i)); EfStick(p, q, 2.4f, 0.5f, BwMid, BsDark.WithAlpha(0.4f)); }
    }

    // --- The boxer ------------------------------------------------------------------------------------------------------------------
    void BwPart(string part, Vector3 at, Vector3 way, float px, float sx, float a, float roll = 0f) {
      var g = WpFind(part, Kit.Knight, "WeaponsBrawler"); if (g == null || !WpReady) return; WpBegin(BwXY(at), 0f, MsHeroU, new Rgba(1f, 0.55f, 0.6f), out var keep); mAlpha = a;
      WpDraw(new WpItem { G = g, Px = px, Sx = sx, Tint = Rgba.White, Roll = roll }, V3(0f, 0f, at.z / mU), way, px / mU); MsEnd(MsHeroIds - 4500000 - bwPart++, 0f, 0); WpEnd(keep);
    }
    int bwPart;

    /// Him behind his fists: his chest square to `c`, turned with whichever hand is further on, his shoulders carried after them; an arm to each fist, your cords in his back.
    void BwBoxer(BwState st, Vector3 c, float ang, float dt, Vector3 handL, Vector3 handR, float t, float pulse, bool first, float a = 1f) {
      V2 f2d = V2.FromAngle(ang), n2 = BsRight(f2d); Vector3 f = new Vector3(f2d.X, f2d.Y, 0f), n = new Vector3(n2.X, n2.Y, 0f); float fl = Vector3.Dot(st.L.P - c, f), fr = Vector3.Dot(st.R.P - c, f), lead = Mathf.Max(fl, fr);
      Vector3 want = c + f * Mathf.Clamp(lead - 48f, -86f, -36f) + n * Mathf.Clamp(Vector3.Dot((st.L.P + st.R.P) * 0.5f - c, n) * 0.6f, -16f, 16f); float low = Mathf.Min(st.L.P.z, st.R.P.z), high = Mathf.Max(st.L.P.z, st.R.P.z); want.z = 47f - Mathf.Clamp(24f - low, 0f, 16f) * 0.8f + Mathf.Clamp(high - 52f, 0f, 40f) * 0.55f + 1.6f * Mathf.Sin(t * 3f);
      float twist = Mathf.Clamp((fl - fr) * 0.62f, -52f, 52f), lean = Mathf.Clamp((lead + 40f) * 0.55f, -10f, 26f) - Mathf.Clamp(high - 60f, 0f, 30f) * 0.9f, k = first ? 1f : 1f - Mathf.Exp(-26f * dt);
      st.Body = first ? want : Vector3.Lerp(st.Body, want, k); st.Twist += (twist - st.Twist) * k; st.Lean += (lean - st.Lean) * k; st.BodyYaw = ang;
      float yw = ang + st.Twist * Mathf.Deg2Rad, le = st.Lean * Mathf.Deg2Rad; V2 b2 = V2.FromAngle(yw), s2 = BsRight(b2); Vector3 fwd = new Vector3(b2.X, b2.Y, 0f), side = new Vector3(s2.X, s2.Y, 0f), up = new Vector3(0f, 0f, 1f), bx = fwd * Mathf.Cos(le) - up * Mathf.Sin(le), bz = fwd * Mathf.Sin(le) + up * Mathf.Cos(le); const float S = 1.02f;
      Func<float, float, float, Vector3> on = (x, y, z) => st.Body + (bx * x + side * y + bz * z) * S;
      Circle(BwXY(st.Body), 17f, new Rgba(0f, 0f, 0f, 0.35f), 18);
      BwCord(handL, on(-11f, -8f, 8f), t, pulse, 0.7f, 0.8f); BwCord(handR, on(-11f, 8f, 8f), t, pulse, 0.7f, 0.8f);
      BwPart("BoxerBust", st.Body, bx, S, 1f, a); Vector3 look = (c - on(0f, 0f, 24f)); look.z *= 0.5f; BwPart("BoxerHead", on(2f, 0f, 14.5f), Vector3.Lerp(bx, look.normalized, 0.6f), S * 1.05f, 1f, a);
      for (int j = -1; j <= 1; j += 2) { var h = j < 0 ? st.L : st.R; Vector3 sh = on(0f, j * 20f, 6f), wr = h.Wrist, d = wr - sh; float len = d.magnitude, r = Mathf.Max(23f, len * 0.5f + 0.6f), bend = Mathf.Sqrt(Mathf.Max(0f, r * r - len * len * 0.25f)); Vector3 way = d / Mathf.Max(1f, len), pole = side * (j * 0.75f) - up * 0.8f - fwd * 0.2f; pole = (pole - way * Vector3.Dot(pole, way)).normalized; Vector3 el = (sh + wr) * 0.5f + pole * bend;
        BwPart("BoxerUpper", sh, el - sh, S, (el - sh).magnitude / (20f * S), a); BwPart("BoxerFore", el, wr - el, S * (0.85f + 0.15f * h.S), (wr - el).magnitude / (20f * S * (0.85f + 0.15f * h.S)), a); EfBall(BwXY(el), el.z, 5.4f, BwMid); }
    }

    // --- The string, played -----------------------------------------------------------------------------------------------------------
    /// brawlermock.sh's copy of WorldRenderer.cs asks this first. False: draw it as the game does.
    bool BwDraw(Player p, float t) {
      if (bwLook == null || bwLook == "today") return false; bwPart = 0; EfEnd(); EfAir();
      Vector3 hl = BwRoot(p, -1), hr = BwRoot(p, 1); if (bwAlt != null) BwAltDraw(p, t, hl, hr); else BwString(p, t, hl, hr); EfEnd(); EfZone(p.Disp); return true;
    }
    Vector3 BwRoot(Player p, int s) { V2 at = HmFrom(p, s, BsHand(p), out float z); return Bw3(at, z); }

    void BwString(Player p, float t, Vector3 hl, Vector3 hr) {
      var st = bw; float dt = st.At < 0f ? 0f : Mathf.Clamp(t - st.At, 0f, 0.1f); bool first = st.At < 0f; st.At = t; V2 aim = V2.FromAngle(p.Aim); Enemy on = null; var move = BfLatest(p, 1, Game.BfSteps); int step = 0; float tm = 0f;
      if (move != null) { step = BfCode(move); tm = move.T * BfSpeed(move, step); if (tm > Game.BsStepTime(step) + (step == 7 ? 0.2f : 0.02f) || !game.Enemies.TryGetValue((int)move.Pos2.X, out on)) move = null; }
      if (on == null && p.BsTarget != 0 && p.BsT > 0f) game.Enemies.TryGetValue(p.BsTarget, out on);
      BwHand l, r; float ang; Vector3 c;
      if (on != null) { V2 d = on.Disp - p.Disp; ang = d.Angle; float lift = LiftOf(on); c = Bw3(on.Disp, 24f + lift);
        if (move != null) { if (step == 5) BwFlurry(tm, out l, out r); else { l = BwMoves[step][0].At(tm); r = BwMoves[step][1].At(tm); } if (step == 3) lift = 0f; }
        else { l = BwMoves[0][0].At(0f); r = BwMoves[0][1].At(0f); float w = t * 7f; l.P += new Vector3(4f * Mathf.Cos(w), 3f * Mathf.Sin(w), 3f * Mathf.Sin(w * 2f)); r.P += new Vector3(-4f * Mathf.Cos(w), 3f * Mathf.Sin(w), 3f * Mathf.Sin(w * 2f + 1f)); }
        l = BwSet(on.Disp, ang, lift, l); r = BwSet(on.Disp, ang, lift, r); }
      else { ang = p.Aim; c = Bw3(p.Disp + aim * 120f, 24f); float b = Mathf.Sin(t * 3f) * 2.5f; l = BwSet(p.Disp, ang, 0f, new BwHand { P = new Vector3(40f, -26f, 31f + b), Yaw = 6f, Roll = 25f, S = 1f, A = 1f, Shape = 'f' }); r = BwSet(p.Disp, ang, 0f, new BwHand { P = new Vector3(34f, 27f, 29f - b), Yaw = -8f, Roll = -25f, S = 1f, A = 1f, Shape = 'f' }); }
      if (move != null) {  // out of wherever they were
        if (move != st.Move) { st.Move = move; BwHand zl, zr; if (step == 5) BwFlurry(0f, out zl, out zr); else { zl = BwMoves[step][0].At(0f); zr = BwMoves[step][1].At(0f); } float lift = step == 3 ? 0f : LiftOf(on); st.OffL = st.L.Less(BwSet(on.Disp, ang, lift, zl)); st.OffR = st.R.Less(BwSet(on.Disp, ang, lift, zr)); }
        float k = 1f - BwSoft(tm / (Game.BsHitDelay(step) * 0.92f)); l = l.Plus(st.OffL, k); r = r.Plus(st.OffR, k); }
      else { st.Move = null; float k = first ? 1f : 1f - Mathf.Exp(-13f * dt); if (!first) { l = st.L.Plus(l.Less(st.L), k); r = st.R.Plus(r.Less(st.R), k); l.Shape = r.Shape = 'f'; } }
      st.L = l; st.R = r; if (dt > 0f || first) { st.TL.Insert(0, l.P); st.TR.Insert(0, r.P); if (st.TL.Count > 7) { st.TL.RemoveAt(7); st.TR.RemoveAt(7); } }

      float pL = 0f, pR = 0f; if (move != null) { var m = Game.BfMoves[step]; for (int i = 0; i < m.HitAt.Length; i++) { float q = (tm - m.HitAt[i] * m.Dur) / 0.13f + 1f; if (q <= 0f || q >= 1f) continue; bool left = step == 1 || (step == 4 || step == 5) && i % 2 == 0, both = step == 6; if (left || both) pL = q; if (!left || both) pR = q; } }
      if (bwLook == "boxer") BwBoxer(st, c, ang, dt, hl, hr, t, Mathf.Max(pL, pR), first); else { BwCord(hl, l.Wrist, t, pL, Mathf.Clamp01((l.P - hl).magnitude / 150f)); BwCord(hr, r.Wrist, t + 1f, pR, Mathf.Clamp01((r.P - hr).magnitude / 150f)); }
      BwTrail(st.TL, l.S); BwTrail(st.TR, r.S);
      if (move != null && step == 5) for (int i = 0; i < 6; i++) { float a = tm - Game.BsHitDelay(5, i); if (a <= 0.012f || a > 0.17f) continue; BwDrawHand(BwSet(on.Disp, ang, LiftOf(on), BwFlurryAt(i)), i % 2 == 0, 0.55f * (1f - a / 0.17f)); }  // the storm of them
      foreach (var g in new[] { l, r }) Circle(BwXY(g.P), 10f * g.S, new Rgba(0f, 0f, 0f, 0.32f * Mathf.Clamp01(1.4f - g.P.z / 80f)), 14);
      BwDrawHand(l, true); BwDrawHand(r, false);
      if (move == null || on == null) return;
      V2 dir = V2.FromAngle(ang); Vector3 fw = new Vector3(dir.X, dir.Y, 0f), body = Bw3(on.Disp, 25f + LiftOf(on)), rt = new Vector3(-dir.Y, dir.X, 0f), upw = new Vector3(0f, 0f, 1f); var mv = Game.BfMoves[step];
      for (int i = 0; i < mv.HitAt.Length; i++) { float a = tm - mv.HitAt[i] * mv.Dur; if (a < 0f) continue; int seed = step * 11 + i;
        if (step == 6) { BwImpact(body - rt * 13f, rt, a, 0.75f, seed); BwImpact(body + rt * 13f, rt * -1f, a, 0.75f, seed + 1); }
        else if (step == 7 && i == 1) BwImpact(body - fw * 8f, fw * -1f + upw * 0.6f, a, 1.7f, seed);
        else BwImpact(step == 5 ? BwSet(on.Disp, ang, LiftOf(on), BwFlurryAt(i)).P + fw * 10f : body - fw * 9f, step == 3 || step == 4 ? upw + fw * 0.25f : fw, a, step == 2 ? 1.35f : step == 3 ? 1.45f : step == 4 ? 1.2f + 0.3f * i : step == 5 ? (i == 5 ? 1.5f : 0.7f) : step == 7 ? 1.3f : 0.95f, seed); }
      if (step == 3 && tm > 0.05f) { float a = tm - 0.05f, k = Mathf.Clamp01(1f - (a - 0.12f) / 0.3f); V2 rr = BsRight(dir), p0 = on.Disp - dir * 66f + rr * 26f, p1 = on.Disp - dir * 12f + rr * 3f; float g = Mathf.Clamp01(a / 0.1f); EfDown(); Line(p0, V2.Lerp(p0, p1, g), 9f, new Rgba(0.08f, 0f, 0.02f).WithAlpha(0.7f * k)); Line(p0, V2.Lerp(p0, p1, g), 3.4f, BsRedC.WithAlpha(0.9f * k)); EfUp(EfHand);  // its furrow
        for (int i = 0; i < 9; i++) { float q = i / 9f; if (q > g) break; float b = a - q * 0.1f; Vector3 at = Bw3(V2.Lerp(p0, p1, q) + rr * ((BwH(i) - 0.5f) * 50f * b * 3f) - dir * (60f * b * BwH(i + 3)), 3f + (150f + 90f * BwH(i + 7)) * b - 520f * b * b); if (at.z > 1f && b < 0.45f) EfBall(BwXY(at), at.z, 2.6f * (1f - b * 1.6f), i % 2 == 0 ? BsRedC : BwDust); } EfWave(on.Disp, 14f + 40f * BwOut((tm - 0.162f) / 0.25f), tm > 0.162f ? 22f * Mathf.Clamp01(1f - (tm - 0.162f) / 0.28f) : 0f, BsRedC.WithAlpha(0.8f), 30); }
      if (step == 7) { if (tm > 0.24f && tm < 0.42f) for (int i = 0; i < 6; i++) { float an = i * 1.05f + tm * 30f; Vector3 q = body - fw * 9f; EfStick(q, q + (rt * Mathf.Cos(an) + upw * Mathf.Sin(an)) * (12f + 9f * BwH(i + (int)(tm * 60f))) - fw * 8f, 3f, 0.5f, BsBright, BsDark.WithAlpha(0.3f)); }  // it digs
        if (tm > 0.405f && tm < BwRipCrush + 0.1f) { float cr = BwSoft((tm - 0.57f) / 0.06f); BwHeart(r, tm, cr); if (tm < 0.56f) for (int i = -1; i <= 1; i++) BwCord(body, r.P + rt * (i * 4f), t + i, 0f, 1f - 0.5f * Mathf.Abs(i), Mathf.Clamp01((0.56f - tm) / 0.12f)); }  // the strings it leaves
        BwImpact(r.P + r.Way * 14f, new Vector3(0f, 0f, 1f), tm - BwRipCrush, 1.25f, 91); }
    }

    // --- The Alts: who is where, and when they are hit ------------------------------------------------------------------------------
    public const float BwGripSwing = 2.62f, BwFlailSlam = 1.62f, BwBarEnd = 2.7f, BwFall = 0.95f, BwClap = 0.66f;
    public static readonly V2[] BwCrowd = { new V2(188f, 0f), new V2(214f, -34f), new V2(214f, 34f), new V2(172f, -52f), new V2(172f, 50f), new V2(250f, 4f) };
    static readonly float[] BwRingAt = { 0f, 62f, 128f, 196f, 250f, 312f };
    /// Where each stands before it starts.
    public static V2 BwPlace(int i) => bwAlt == "flail" ? i == 0 ? new V2(112f, 0f) : V2.FromAngle(BwRingAt[i] * Mathf.Deg2Rad) * (i % 2 == 0 ? 104f : 116f) : bwAlt == "grip" ? new[] { new V2(180f, 0f), new V2(206f, -38f), new V2(206f, 38f) }[i % 3] : BwCrowd[i];
    public static int BwCount => bwAlt == "grip" ? 3 : 6;
    static float BwHookAt(int i) => 0.66f + 0.19f * i; const int BwHooks = 8;

    static float BwFlailTurn(float t) { float u = Mathf.Clamp01((t - 0.32f) / 0.98f); return MathX.Tau * 2f * (0.22f * u * u + 0.78f * u) * 1f; }  // two rounds
    static float BwRingHit(int i) { float a = BwRingAt[i] * Mathf.Deg2Rad; for (float t = 0.3f; t < 1.4f; t += 0.004f) if (BwFlailTurn(t) >= a) return t; return 9f; }

    /// Enemy `i` at `t`: from you, x ahead, y right, z off the floor.
    public static Vector3 BwFoeAt(int i, float t) {
      V2 h = BwPlace(i); Vector3 at = new Vector3(h.X, h.Y, 0f); if (t <= 0f) return at;
      if (bwAlt == "grip") {
        Vector3 clump = new Vector3(188f + (i == 0 ? -7f : 8f), i == 0 ? 0f : i == 1 ? -13f : 13f, 0f); Vector3 q = Vector3.Lerp(at, clump, BwIn((t - 0.16f) / 0.14f)); float y = BwSoft((t - 0.34f) / 0.2f); q += new Vector3(-88f, 0f, 0f) * y; q.z = 24f * y;
        for (int k = 0; k < BwHooks; k++) { float a = t - BwHookAt(k); if (a > 0f && a < 0.4f) { float s = k % 2 == 0 ? 1f : -1f; q.y += s * 15f * Mathf.Sin(Mathf.Min(1f, a / 0.2f) * MathX.Pi) * Mathf.Exp(-a * 5f); q.z += 5f * Mathf.Sin(Mathf.Clamp01(a / 0.18f) * MathX.Pi); } }
        float f = t - BwGripSwing; if (f > 0f) { float u = Mathf.Clamp01(f / 0.62f); q += new Vector3(220f * BwOut(u * 0.8f) / BwOut(0.8f), (i == 0 ? -10f : i == 1 ? -74f : 48f) * u, 0f); q.z = 24f * (1f - u) + 170f * u * (1f - u); }
        return q;
      }
      if (bwAlt == "flail") {
        if (i == 0) { if (t < 0.32f) { at.z = 30f * BwSoft((t - 0.17f) / 0.15f); return at; } float a = BwFlailTurn(t), r = 112f; if (t < 1.3f) { V2 q = V2.FromAngle(a) * r; return new Vector3(q.X, q.Y, 30f); }
          float o = Mathf.Clamp01((t - 1.3f) / (BwFlailSlam - 1.3f)), oo = BwIn(o) * 0.55f + o * 0.45f, an = MathX.Pi * oo; Vector3 top = new Vector3(112f - 112f * Mathf.Sin(an) * 1.0f + 48f * oo, 0f, 30f + 66f * Mathf.Sin(an)); if (o >= 1f) { float b = t - BwFlailSlam; return new Vector3(160f, 0f, 26f * Mathf.Max(0f, Mathf.Sin(Mathf.Clamp01(b / 0.3f) * MathX.Pi))); } top.z *= o > 0.5f ? 1f - BwIn((o - 0.5f) * 2f) : 1f; return top; }
        V2 d = V2.FromAngle(BwRingAt[i] * Mathf.Deg2Rad), side = BsRight(d); float hit = BwRingHit(i), g = t - hit; if (g > 0f) { float u = Mathf.Clamp01(g / 0.4f); h += d * (46f * BwOut(u)) + side * (34f * BwOut(u)); at = new Vector3(h.X, h.Y, 60f * u * (1f - u)); } return at;
      }
      if (bwAlt == "barrage") { for (int k = 0; k < BwBarN; k++) { float a = t - BwBarHit(k); if (a <= 0f || BwBarFoe(k) != i) continue; at.x += 2.1f; at.y += (k % 2 == 0 ? 1f : -1f) * 5f * Mathf.Exp(-a * 14f); at.x += 6f * Mathf.Exp(-a * 12f); } float f = t - BwBarEnd; if (f > 0f) { float u = Mathf.Clamp01(f / 0.55f); at += new Vector3(130f * BwOut(u), (h.Y == 0f ? 0f : Mathf.Sign(h.Y) * 38f) * BwOut(u), 0f); at.z = 130f * u * (1f - u); } return at; }
      if (bwAlt == "falling") { float f = t - BwFall; if (f > 0f) { V2 o = h - new V2(200f, 0f); V2 d = o.Length < 14f ? new V2(1f, 0f) : o.Normalized(); float u = Mathf.Clamp01(f / 0.72f); V2 q = h + d * (62f * BwOut(u)); at = new Vector3(q.X, q.Y, 4f * (54f + 22f * BwH(i)) * u * (1f - u)); } return at; }
      { float f = t - BwClap; float g = BwIn((t - (BwClap - 0.13f)) / 0.13f); Vector3 mid = new Vector3(200f + (h.X - 200f) * 0.35f, h.Y * 0.16f, 0f); at = Vector3.Lerp(at, mid, g); if (f > 0f) at.z = 34f * Mathf.Sin(Mathf.Clamp01(f / 0.34f) * MathX.Pi); Vector3 loose = new Vector3(200f + (h.X - 200f) * 0.8f, h.Y * 0.62f, 0f); float lo = BwSoft((f - 0.45f) / 0.5f); at.x += (loose.x - at.x) * lo; at.y += (loose.y - at.y) * lo; return at; }
    }

    static float BwBarHit(int k) => 0.42f + k * 0.04f; const int BwBarN = 44; static int BwBarFoe(int k) => new[] { 3, 4, 0, 1, 2, 0, 5, 3, 4, 1, 0, 2 }[k % 12];
    /// The blows of the Alt that's on: when, on whom (-1: all of them), how much.
    public static List<KeyValuePair<float, KeyValuePair<int, float>>> BwBlows() {
      var l = new List<KeyValuePair<float, KeyValuePair<int, float>>>(); Action<float, int, float> add = (t, i, d) => l.Add(new KeyValuePair<float, KeyValuePair<int, float>>(t, new KeyValuePair<int, float>(i, d)));
      if (bwAlt == "grip") { for (int k = 0; k < BwHooks; k++) add(BwHookAt(k), -1, 8f); add(BwGripSwing, -1, 20f + 3f * BwHooks); }
      if (bwAlt == "flail") { for (int i = 1; i < 6; i++) { add(BwRingHit(i), i, 30f); add(BwRingHit(i) + 0.012f, 0, 12f); } add(BwFlailSlam, 0, 90f); }
      if (bwAlt == "barrage") { for (int k = 0; k < BwBarN; k++) add(BwBarHit(k), BwBarFoe(k), 6f); add(BwBarEnd, -1, 45f); }
      if (bwAlt == "falling") add(BwFall, -1, 85f); if (bwAlt == "clap") add(BwClap, -1, 55f); return l.OrderBy(x => x.Key).ToList();
    }

    static readonly Dictionary<string, BwTrack[]> BwHands = new Dictionary<string, BwTrack[]> {
      // (from you: x ahead, y right, z off the floor)
      ["flail"] = new[] { new BwTrack("0 40 -26 31 6 0 25 1 f,.1 84 -34 34 30 0 70 1.3 p,.17 110 -14 25 52 -6 90 1.35 c,.32 110 -13 54 52 0 90 1.35 c"), new BwTrack("0 34 27 29 -8 0 -25 1 f,.1 84 34 34 -30 0 -70 1.3 p,.17 110 14 25 -52 -6 -90 1.35 c,.32 110 13 54 -52 0 -90 1.35 c") },
      ["clap"] = new[] { new BwTrack("0 40 -26 31 6 0 25 1 f,.12 96 -74 44 20 20 50 1.8 p,.32 176 -132 44 36 34 90 3 p,.52 172 -150 46 30 34 90 3.3 p,.66 190 -21 40 8 34 90 3.3 p,.86 190 -20 40 6 34 90 3.25 p,1.15 178 -74 44 20 30 80 2.8 p,1.5 80 -44 34 10 10 40 1.4 p,1.7 40 -26 31 6 0 25 1 f"),
                         new BwTrack("0 34 27 29 -8 0 -25 1 f,.12 96 74 44 -20 20 -50 1.8 p,.32 176 132 44 -36 34 -90 3 p,.52 172 150 46 -30 34 -90 3.3 p,.66 190 21 40 -8 34 -90 3.3 p,.86 190 20 40 -6 34 -90 3.25 p,1.15 178 74 44 -20 30 -80 2.8 p,1.5 80 44 34 -10 10 -40 1.4 p,1.7 34 27 29 -8 0 -25 1 f") },
      ["falling"] = new[] { new BwTrack("0 40 -26 31 6 0 25 1 f,.18 110 -30 96 10 40 40 1.3 p,.34 192 -16 134 40 -20 70 1.7 c,.44 198 -4 140 0 -60 60 2 f"), new BwTrack("0 34 27 29 -8 0 -25 1 f,.18 110 30 96 -10 40 -40 1.3 p,.34 192 16 134 -40 -20 -70 1.7 c,.44 198 4 140 0 -60 -60 2 f") },
      ["grip"] = new[] { new BwTrack("0 40 -26 31 6 0 25 1 f,.09 120 -84 34 30 0 80 1.3 p,.17 196 -76 26 74 -4 90 1.6 p,.3 188 -24 24 70 -4 90 1.6 c,.36 184 -22 26 66 0 90 1.55 c,.54 98 -21 48 60 0 90 1.45 c,.6 70 -66 48 50 0 90 1.3 f"), new BwTrack("0 34 27 29 -8 0 -25 1 f,.09 120 84 34 -30 0 -80 1.3 p,.17 196 76 26 -74 -4 -90 1.6 p,.3 188 24 24 -70 -4 -90 1.6 c,.36 184 22 26 -66 0 -90 1.55 c,.54 98 21 48 -60 0 -90 1.45 c,.6 70 66 48 -50 0 -90 1.3 f") },
    };
    Vector3 BwAt(Vector3 q) => new Vector3(bwHome.X + q.x, bwHome.Y + q.y, q.z);

    void BwAltDraw(Player p, float t, Vector3 hl, Vector3 hr) {
      var st = bw; float dt = st.At < 0f ? 0f : Mathf.Clamp(bwT - st.Clock, 0f, 0.1f); st.Clock = bwT; bool first = st.At < 0f; st.At = t; float q = bwT; BwHand l, r; var more = new List<KeyValuePair<BwHand, bool>>(); bool cords = true; float pL = 0f, pR = 0f; Vector3 fx = new Vector3(1f, 0f, 0f), up = new Vector3(0f, 0f, 1f), rt = new Vector3(0f, 1f, 0f);
      Func<int, float, Vector3> foe = (i, z) => BwAt(BwFoeAt(i, q) + new Vector3(0f, 0f, z)); float b = Mathf.Sin(t * 3f) * 2.5f; var restL = new BwHand { P = new Vector3(40f, -26f, 31f + b), Yaw = 6f, Roll = 25f, S = 1f, A = 1f, Shape = 'f' }; var restR = new BwHand { P = new Vector3(34f, 27f, 29f - b), Yaw = -8f, Roll = -25f, S = 1f, A = 1f, Shape = 'f' }; l = restL; r = restR;
      BwTrack[] tr; if (q > 0f && BwHands.TryGetValue(bwAlt, out tr)) { l = tr[0].At(q); r = tr[1].At(q); }
      if (q > 0f && bwAlt == "grip") {
        Vector3 c = new Vector3(100f, 0f, 50f);
        if (q > 0.54f && q < BwHookAt(BwHooks - 1) + 0.12f) for (int s = 0; s < 2; s++) {  // wide hooks, one side then the other
          float sd = s == 0 ? -1f : 1f; var h = new BwHand { P = c + new Vector3(-34f, sd * 58f, 0f), Yaw = -sd * 40f, Roll = -sd * 90f, S = 1.3f, A = 1f, Shape = 'f' }; float bend = 0f;
          for (int k = s; k < BwHooks; k += 2) { float a = q - BwHookAt(k); if (a < -0.2f || a > 0.17f) continue; float w = a < 0f ? 1f - BwIn(1f + a / 0.2f) : BwSoft(a / 0.17f), an = w * 1.75f; h.P = c + new Vector3(8f - 44f * Mathf.Sin(an * 0.62f), sd * (17f + 62f * Mathf.Sin(an * 0.9f)), (k % 4 < 2 ? 3f : -6f) - 6f * w); h.Yaw = -sd * (92f - 62f * w); h.Roll = -sd * 92f; h.S = 1.35f + 0.35f * (1f - w); bend = w; if (a < 0f) { if (s == 0) pL = 1f + a / 0.14f; else pR = 1f + a / 0.14f; } }
          if (q < 0.62f) h = (s == 0 ? l : r).Toward(h, BwSoft((q - 0.54f) / 0.08f)); if (s == 0) l = h; else r = h; }
        else if (q >= 0.54f) {  // both hands locked together: back behind your shoulder, then clean through them
          float u = q - BwHookAt(BwHooks - 1) - 0.12f, go = BwGripSwing - 0.13f; float an = q < go ? Mathf.Lerp(50f, 128f, BwSoft(u / 0.16f)) + 10f * Mathf.Clamp01((q - go + 0.14f) / 0.14f) : Mathf.Lerp(138f, -76f, BwSoft((q - go) / 0.23f)), rad = q < go ? 70f : 70f + 36f * Mathf.Sin(Mathf.Clamp01((q - go) / 0.23f) * MathX.Pi); V2 d = V2.FromAngle(an * Mathf.Deg2Rad); float low = q < go ? 60f : Mathf.Lerp(60f, 44f, BwSoft((q - go) / 0.12f)) + 30f * BwSoft((q - go - 0.13f) / 0.12f);
          var h = new BwHand { P = new Vector3(d.X * rad, d.Y * rad, low), Yaw = q < go ? an + 10f : an - 40f * Mathf.Sin(Mathf.Clamp01((q - go) / 0.23f) * MathX.Pi), Roll = -90f, Pitch = 0f, S = 1.5f + 0.9f * BwSoft(u / 0.2f), A = 1f, Shape = 'f' }; var h2 = h; h2.P.z += 11f; h2.Roll = 90f; h2.P += new Vector3(-d.Y, d.X, 0f) * 3f; float home = BwSoft((q - BwGripSwing - 0.32f) / 0.3f), join = BwSoft(u / 0.14f);
          l = l.Toward(h2, 1f); if (join < 1f) { var a0 = new BwHand { P = c + new Vector3(-34f, -58f, 0f), Yaw = 40f, Roll = 90f, S = 1.3f, A = 1f, Shape = 'f' }; var a1 = new BwHand { P = c + new Vector3(-34f, 58f, 0f), Yaw = -40f, Roll = -90f, S = 1.3f, A = 1f, Shape = 'f' }; l = a0.Toward(h2, join); r = a1.Toward(h, join); } else { l = h2; r = h; } if (home > 0f) { l = l.Toward(restL, home); r = r.Toward(restR, home); } }
      }
      if (q > 0f && bwAlt == "flail" && q >= 0.17f) {
        Vector3 e = BwFoeAt(0, q); float off = BwSoft((q - BwFlailSlam - 0.16f) / 0.3f); V2 o = new V2(e.x, e.y); float yaw = q < 1.3f ? o.Angle * Mathf.Rad2Deg : 0f, pit = q < 1.3f ? 0f : Mathf.Lerp(0f, 60f, Mathf.Sin(Mathf.Clamp01((q - 1.3f) / (BwFlailSlam - 1.3f)) * MathX.Pi)); V2 d = V2.FromAngle(yaw * Mathf.Deg2Rad), n = BsRight(d); if (q < 0.32f) yaw = 0f;
        for (int s = 0; s < 2; s++) { float sd = s == 0 ? -1f : 1f; var h = new BwHand { P = new Vector3(e.x + n.X * sd * 15f - d.X * 7f, e.y + n.Y * sd * 15f - d.Y * 7f, e.z + 25f), Yaw = yaw - sd * 46f, Pitch = pit, Roll = -sd * 90f, S = 1.4f, A = 1f, Shape = 'c' }; if (off > 0f) h = h.Toward(s == 0 ? restL : restR, off); if (s == 0) l = h; else r = h; }
      }
      if (q > 0f && bwAlt == "barrage") BwBarrage(q, restL, restR, out l, out r, more, ref cords);
      if (q > 0f && bwAlt == "falling" && q > 0.4f) {
        float grow = BwOut((q - 0.38f) / 0.36f), back = BwSoft((q - BwFall - 0.42f) / 0.3f); bool falls = q > BwFall - 0.13f; float z = falls ? Mathf.Lerp(152f, 50f, BwIn((q - BwFall + 0.13f) / 0.13f)) : 140f + 12f * grow; var big = new BwHand { P = new Vector3(200f, 0f, z), Yaw = 0f, Pitch = -80f, Roll = -90f + (falls ? 0f : 14f * Mathf.Sin(q * 50f) * grow * 0.12f), S = 1.9f + 2.1f * grow, A = 1f - back, Shape = 'f' };
        l = restL; r = restR; l.S = r.S = back; if (back <= 0f) l.A = r.A = 0f; if (big.A > 0.03f) more.Add(new KeyValuePair<BwHand, bool>(big, false)); cords = false; Vector3 top = big.P + new Vector3(0f, 0f, 14f * big.S); if (back <= 0f) { for (int j = 0; j < 2; j++) BwCord(j == 0 ? hl : hr, BwAt(top + rt * (j == 0 ? -10f : 10f)), t + j, MathX.Fmod(q * 4f + j * 0.5f, 1f), 1f, 1.7f); }
        for (int i = 0; i < 16 && q < BwFall - 0.12f; i++) { float u = MathX.Fmod(BwH(i) + q * 2.6f, 1f), an = BwH(i + 30) * MathX.Tau + u * 2f, w = (1f - u) * 90f + 20f; Vector3 c = BwAt(big.P), o = new Vector3(Mathf.Cos(an), Mathf.Sin(an) * 0.8f, 0.5f - BwH(i + 9)), o2 = new Vector3(Mathf.Cos(an - 0.3f), Mathf.Sin(an - 0.3f) * 0.8f, 0.5f - BwH(i + 9)); EfStick(c + o * w, c + o2 * (w * 1.2f), 4f * u + 0.6f, 0.5f, BsRedC.WithAlpha(u), BsDark.WithAlpha(0f)); }
        if (back > 0f) for (int i = 0; i < 14; i++) { Vector3 c = BwAt(new Vector3(200f + 50f * (BwH(i) - 0.5f), 70f * (BwH(i + 5) - 0.5f), 80f * BwH(i + 9) * (1f - back))); EfBall(BwXY(c), c.z, 5f * (1f - back), BsRedC); }
      }
      l = BwSet(bwHome, 0f, 0f, l); r = BwSet(bwHome, 0f, 0f, r); st.L = l; st.R = r; if (dt > 0f || first) { st.TL.Insert(0, l.P); st.TR.Insert(0, r.P); if (st.TL.Count > 8) { st.TL.RemoveAt(8); st.TR.RemoveAt(8); } }

      // under them
      if (bwAlt == "falling" && q > 0.15f && q < BwFall) { V2 c = BwXY(BwAt(new Vector3(200f, 0f, 0f))); float g = BwOut((q - 0.15f) / 0.5f); EfDown(); Circle(c, 95f, BsDark.WithAlpha(0.2f * g), 44); Circle(c, 80f * g, new Rgba(0f, 0f, 0f, 0.5f * g), 40); Arc(c, 95f, 3f, BsBright.WithAlpha(0.9f * g), 52); Arc(c, 95f * (1f - Mathf.Clamp01((q - 0.15f) / (BwFall - 0.15f))), 2.5f, BsHot.WithAlpha(0.8f), 44); EfUp(EfHand); }
      if (bwAlt == "clap" && q > 0.1f && q < BwClap) { float g = BwOut((q - 0.1f) / 0.2f); EfDown(); for (int j = -1; j <= 1; j += 2) { V2 c = BwXY(BwAt(new Vector3(200f, 0f, 0f))); Line(c + new V2(-62f, j * 100f), c + new V2(62f, j * 100f), 3f, BsBright.WithAlpha(0.8f * g)); for (int i = -2; i <= 2; i++) { float u = MathX.Fmod(q * 3f, 1f); V2 a = c + new V2(i * 26f, j * (96f - 34f * u)); Line(a + new V2(-6f, j * 7f), a, 2.5f, BsHot.WithAlpha(0.7f * g * (1f - u))); Line(a + new V2(6f, j * 7f), a, 2.5f, BsHot.WithAlpha(0.7f * g * (1f - u))); } } EfUp(EfHand); }
      if (bwAlt == "falling") BwCrater(BwXY(BwAt(new Vector3(200f, 0f, 0f))), 100f, q - BwFall, 3);
      if (bwAlt == "flail") BwCrater(BwXY(BwAt(new Vector3(160f, 0f, 0f))), 80f, q - BwFlailSlam, 5);

      if (bwAlt == "grip" && q > 0.3f && q < BwGripSwing) { Vector3 c = (foe(0, 26f) + foe(1, 26f) + foe(2, 26f)) / 3f; float g = BwOut((q - 0.3f) / 0.15f); for (int j = 0; j < 2; j++) { float a = q * 3f + j * 2.6f; BwHoop(c - up * (2f + j * 9f), (up + new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f) * 0.22f).normalized, 27f + 30f * (1f - g), j == 0 ? 3f : 2f, (j == 0 ? BsRedC : BwMid).WithAlpha(0.95f * g)); }  // the noose they hang in
        for (int j = 0; j < 4; j++) { float a = j * MathX.Tau / 4f + 0.6f; Vector3 o = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f); BwCord(Bw3(BwXY(c + o * 46f), 1f), c + o * 27f, t + j, 0f, 1f, 0.55f * g); } }
      if (bwAlt == "flail" && q > 0.36f && q < 1.36f) { float a1 = BwFlailTurn(Mathf.Min(q, 1.3f)), a0 = Mathf.Max(0f, a1 - 2.3f), k = Mathf.Clamp01((1.36f - q) / 0.06f); EfSweep(bwHome, 84f, 138f, a0, a1, 40f, 48f, BwMid.WithAlpha(0.6f * k), BsBright.WithAlpha(0.95f * k), 8f, 34); EfSweep(bwHome, 40f, 82f, a0 + 0.7f, a1, 36f, 44f, BsDark.WithAlpha(0.35f * k), BsRedC.WithAlpha(0.6f * k), 4f, 28); for (int i = 0; i < 18; i++) { float u = BwH(i), a = a1 - u * 2.4f; V2 at = bwHome + V2.FromAngle(a) * (128f + 46f * u * BwH(i + 5)); if (a > 0f) EfBall(at, 42f - 40f * u * u, 3.4f * (1f - u), BsRedC); } }
      if (cords) { BwCord(hl, l.Wrist, t, pL, Mathf.Clamp01((l.P - hl).magnitude / 130f), 0.7f + 0.3f * l.S); BwCord(hr, r.Wrist, t + 1f, pR, Mathf.Clamp01((r.P - hr).magnitude / 130f), 0.7f + 0.3f * r.S); }
      BwTrail(st.TL, l.S, l.A); BwTrail(st.TR, r.S, r.A);
      foreach (var g in new[] { l, r }) if (g.A > 0.1f) Circle(BwXY(g.P), 10f * g.S, new Rgba(0f, 0f, 0f, 0.3f), 16);
      BwDrawHand(l, true); BwDrawHand(r, false); foreach (var m in more) BwDrawHand(BwSet(bwHome, 0f, 0f, m.Key), m.Value);

      // the blows
      if (bwAlt == "grip") { for (int i = 0; i < 3; i++) { BwImpact(foe(i, 26f), i == 1 ? rt : rt * -1f, q - 0.3f, 0.6f, i); } for (int k = 0; k < BwHooks; k++) { float sd = k % 2 == 0 ? 1f : -1f; BwImpact(BwAt(new Vector3(100f, -sd * 20f, 51f)), rt * sd, q - BwHookAt(k), 1.25f, k + 3); } BwImpact(BwAt(new Vector3(108f, 6f, 52f)), fx + up * 0.3f, q - BwGripSwing, 2.6f, 40); }
      if (bwAlt == "flail") for (int i = 1; i < 6; i++) { float h = BwRingHit(i); V2 d = V2.FromAngle(BwRingAt[i] * Mathf.Deg2Rad), s = BsRight(d); BwImpact(BwAt(new Vector3(d.X * 112f, d.Y * 112f, 34f)), new Vector3(s.X + d.X * 0.6f, s.Y + d.Y * 0.6f, 0.2f), q - h, 1.3f, i * 5); }
      if (bwAlt == "barrage") { for (int k = 0; k < BwBarN; k++) BwImpact(BwBarAt(k).P + new Vector3(bwHome.X + 11f, bwHome.Y, 0f), fx, q - BwBarHit(k), 0.62f, k); BwImpact(BwAt(new Vector3(196f, 0f, 42f)), fx, q - BwBarEnd, 3.1f, 50); }
      if (bwAlt == "clap") { float a = q - BwClap; Vector3 c = BwAt(new Vector3(200f, 0f, 46f)); if (a >= 0f) { BwImpact(c, fx, a, 2.2f, 7); BwImpact(c, fx * -1f, a, 1.8f, 17); BwImpact(c, up, a, 2.4f, 27); float w = Mathf.Clamp01(1f - a / 0.4f); BwHoop(c, rt, 30f + 120f * BwOut(a / 0.4f), 9f * w * w + 0.3f, BsHot.WithAlpha(w)); EfWave(BwXY(c), 20f + 100f * BwOut(a / 0.4f), 34f * w, BsRedC.WithAlpha(0.85f * w), 40); }
        if (q > 0.9f && q < 1.4f) for (int i = 0; i < 7; i++) { float k = Mathf.Clamp01((1.4f - q) / 0.35f); Vector3 o = new Vector3((BwH(i) - 0.5f) * 60f, 0f, (BwH(i + 4) - 0.5f) * 60f); BwCord(l.P + o, r.P + o, t + i, 0f, 0.4f, 1.2f * k); } }
    }

    /// The Barrage's `k`th fist, where it lands.
    static BwHand BwBarAt(int k) { Vector3 e = BwFoeAt(BwBarFoe(k), BwBarHit(k) - 0.004f); return new BwHand { P = new Vector3(e.x - 21f, e.y * 0.94f + 6f * (BwH(k) - 0.5f), 18f + 24f * BwH(k + 60)), Yaw = Mathf.Atan2(e.y, e.x + 60f) * Mathf.Rad2Deg, Roll = k % 2 == 0 ? 90f : -90f, S = 1.2f + 0.3f * BwH(k + 20), A = 1f, Shape = 'f' }; }
    static BwHand BwBarSlot(int k, float q) { int j = k % 8; float a = (j / 7f - 0.5f) * 2f; return new BwHand { P = new Vector3(-12f - 16f * Mathf.Abs(a), a * 80f, 44f + 40f * (1f - a * a) + 2f * Mathf.Sin(q * 9f + j)), Yaw = -a * 14f, Roll = k % 2 == 0 ? 40f : -40f, S = 1.1f, A = 1f, Shape = 'f' }; }
    void BwBarrage(float q, BwHand restL, BwHand restR, out BwHand l, out BwHand r, List<KeyValuePair<BwHand, bool>> more, ref bool cords) {
      l = restL; r = restR; cords = q < 0.12f || q > BwBarEnd + 0.4f; float stop = BwBarHit(BwBarN);
      if (q < stop + 0.12f) { float open = BwOut(q / 0.24f); l.A = r.A = q < 0.1f ? 1f : 0f;
        for (int j = 0; j < 8; j++) { var h = BwBarSlot(j, q); h = (j % 2 == 0 ? restL : restR).Toward(h, open); h.A = open; float reach = 0f; BwHand to = h; for (int k = j; k < BwBarN; k += 8) { float a = q - BwBarHit(k); if (a < -0.1f || a > 0.16f) continue; reach = a < 0f ? BwIn(1f + a / 0.1f) : 1f - BwSoft(a / 0.16f); to = BwBarAt(k); if (a < 0f) for (int g = 1; g <= 2; g++) { var gh = h.Toward(to, BwIn(1f + (a - 0.014f * g) / 0.1f)); gh.A = 0.3f / g; more.Add(new KeyValuePair<BwHand, bool>(gh, j % 2 == 0)); } }
          h = h.Toward(to, reach); more.Add(new KeyValuePair<BwHand, bool>(h, j % 2 == 0)); BwCord(BwAt(new Vector3(6f, (j % 2 == 0 ? -8f : 8f), 32f)), BwAt(h.Wrist), q + j, 0f, 0.9f, 0.75f); if (reach > 0.05f) EfStick(BwAt(h.P), BwAt(h.P - h.Way * (58f * reach)), 15f, 1f, BwMid.WithAlpha(0.55f), BsDark.WithAlpha(0f)); } }
      else {  // all of them into one
        float u = q - stop - 0.12f, go = BwBarEnd - 0.11f; var big = new BwHand { P = new Vector3(-26f, 24f, 62f), Yaw = -4f, Roll = -60f, S = 1.6f + 1.7f * BwOut(u / 0.16f), A = 1f, Shape = 'f' }; if (q > go) { float k = BwIn((q - go) / 0.11f); big = big.Toward(new BwHand { P = new Vector3(166f + 40f * BwOut((q - BwBarEnd) / 0.2f), 0f, 44f), Yaw = 0f, Roll = -170f, S = 3.5f, A = 1f, Shape = 'f' }, k); EfStick(BwAt(big.P), BwAt(big.P - big.Way * (150f * k)), 62f, 4f, BwMid.WithAlpha(0.6f * (1f - BwSoft((q - BwBarEnd) / 0.25f))), BsDark.WithAlpha(0f)); }
        float back = BwSoft((q - BwBarEnd - 0.3f) / 0.3f); big.A = 1f - back; if (big.A > 0.03f) { more.Add(new KeyValuePair<BwHand, bool>(big, false)); BwCord(BwAt(new Vector3(8f, 8f, 32f)), BwAt(big.Wrist), q, 0f, 1f, 2f * big.A); }
        for (int j = 0; j < 8 && u < 0.14f; j++) { var h = BwBarSlot(j, q).Toward(big, BwIn(u / 0.14f)); h.S = 1.1f * (1f - 0.4f * u / 0.14f); h.A = 0.8f; more.Add(new KeyValuePair<BwHand, bool>(h, j % 2 == 0)); } l.S = r.S = Mathf.Max(0.01f, back); l.A = r.A = back; }
    }

    // --- Your body in the Alts --------------------------------------------------------------------------------------------------------
    public static void BwClips() {
      HmClipOf(HmMove.Jab);
      hmClips[HmMove.Ravager] = Hm("h 0 24 8 34,.12 26 4 38,.3 24 4 38,1.3 24 4 38,1.42 4 7 52,1.5 0 6 54,1.62 24 5 16,1.9 23 5 14,2.2 12 8 24|l 0 24 -8 34,.12 26 -4 38,.3 24 -4 38,1.3 24 -4 38,1.42 4 -5 52,1.5 0 -5 54,1.62 24 -5 16,1.9 23 -5 14,2.2 12 -8 24|y 0 0,.32 0,.5 -44,.7 -165,1 -430,1.3 -720,2.2 -720|n 0 10,.17 26,.32 -12,1.3 -14,1.46 -26,1.62 42,1.9 38,2.2 10|c 0 4,.17 7,.32 6,1.3 6,1.46 1,1.62 9.5,1.9 9,2.2 4|u 1.38 0,1.5 6,1.62 0|R 0 -7 8,.3 -6 9,1.4 -8 9,1.62 -12 9,2.2 -12 9|L 0 8 -6,.3 6 -9,1.4 6 -7,1.62 15 -7,2.2 12 -7|e 0 .5,.1 1,1.7 1,1.9 0|E 0 .5,.1 1,1.7 1,1.9 0", 3f);
      hmClips[HmMove.Boil] = Hm("h 0 10 12 28,.2 10 14 46,.4 4 9 54,.78 1 8 56,.95 24 7 14,1.3 23 7 13,1.7 12 9 26|l 0 10 -12 28,.2 10 -14 46,.4 4 -9 54,.78 1 -8 56,.95 24 -7 14,1.3 23 -7 13,1.7 12 -9 26|n 0 4,.2 -10,.6 -20,.8 -26,.95 44,1.3 38,1.7 8|c 0 4,.4 1,.8 0,.95 10,1.3 9,1.7 4|u .7 0,.84 7,.95 0|L 0 6 -6,.8 6 -7,.95 15 -7,1.7 13 -7|R 0 -6 7,.8 -8 8,.95 -12 9,1.7 -10 8|g .1 0,.7 1,.95 0|e .1 0,.2 1,1.1 1,1.3 0|E .1 0,.2 1,1.1 1,1.3 0", 3f);
      hmClips[HmMove.Ritual] = Hm("h 0 10 12 28,.14 14 22 32,.34 6 27 34,.52 0 28 35,.66 25 2 32,.86 25 2 32,1.15 18 16 32,1.5 11 11 28|l 0 10 -12 28,.14 14 -22 32,.34 6 -27 34,.52 0 -28 35,.66 25 -2 32,.86 25 -2 32,1.15 18 -16 32,1.5 11 -11 28|n 0 6,.34 -10,.52 -18,.66 30,.86 26,1.5 6|c 0 4,.4 3,.52 5,.66 8,1.5 4|L 0 6 -6,.52 6 -7,.66 14 -7,1.5 13 -7|R 0 -6 7,.52 -8 9,.66 -11 9,1.5 -9 8|e 0 1,.9 1,1.2 0|E 0 1,.9 1,1.2 0|g 0 0,.5 1,.66 0", 3f);
      hmClips[HmMove.Harvest] = Hm("h 0 10 12 30,.09 2 18 34,.24 1 18 40,.31 28 2 32,.5 28 2 32,.9 12 9 28|l 0 12 -8 30,.1 20 -8 34,.24 22 -8 34,.31 4 -14 24,.9 9 -9 28|w 0 10,.24 48,.31 -44,.5 -40,.9 0|n 0 10,.24 -12,.31 38,.5 34,.9 8|c 0 5,.24 6,.31 9,.9 4|L 0 7 -6,.31 17 -6,.9 14 -6|R 0 -8 8,.31 -9 8,.9 -8 8|e 0 1,.5 1,.6 0|g 0 0,.22 1,.31 0", 3f);
      hmClips[HmMove.HarvestThrow] = Hm("h 0 10 10 32,.16 -6 20 36,.24 -8 21 38,.32 -9 21 38,.45 26 4 34,.56 12 -18 44,.72 8 -18 44,1 12 8 28|l 0 14 -8 32,.16 0 16 38,.24 -3 17 40,.32 -4 17 40,.45 25 0 36,.56 6 -20 46,.72 4 -20 45,1 11 -8 28|w 0 0,.16 50,.32 62,.45 -18,.56 -56,.72 -50,1 0|n 0 8,.24 4,.45 28,.56 10,1 8|c 0 5,.3 8,.45 6,1 4|L 0 7 -6,.3 5 -6,.42 15 -6,1 13 -6|R 0 -8 8,.3 -9 9,.45 -8 9,1 -8 8|e .3 0,.34 1,.6 1,.7 0|E .3 0,.34 1,.6 1,.7 0", 3f);
    }
    /// The body's moves for the Alt that's on, as the clock passes each.
    public void BwBody(Player p, float was, float now) {
      Action<float, HmMove, float> at = (t, m, pace) => { if (was < t && now >= t) HmPlay(p, m, now - t, pace, false); };
      if (bwAlt == "grip") { at(0f, HmMove.Reel, 0.62f); for (int k = 0; k < BwHooks; k++) at(BwHookAt(k) - 0.05f, k % 2 == 0 ? HmMove.Jab : HmMove.Cross, 1f); at(BwGripSwing - 0.45f, HmMove.HarvestThrow, 1f); }
      if (bwAlt == "flail") at(0f, HmMove.Ravager, 1f); if (bwAlt == "falling") at(0f, HmMove.Boil, 1f); if (bwAlt == "clap") at(0f, HmMove.Ritual, 1f);
      if (bwAlt == "barrage") { at(0f, HmMove.Reel, 1f); for (int k = 0; k < 4; k++) at(0.34f + 0.47f * k, HmMove.Flurry, 1.08f); at(BwBarEnd - 0.31f, HmMove.Harvest, 1f); }
    }
  }
}
static partial class Shot {
  static bool BrawlerClip(string name, Action frame) {
    var env = Environment.GetEnvironmentVariable("BWMOCK"); if (env == null) return false; var inv = CultureInfo.InvariantCulture; Func<string, string, string> var_ = (k, no) => Environment.GetEnvironmentVariable(k) ?? no;
    var q = env.Split(','); string show = q[0]; int every = q.Length > 1 ? int.Parse(q[1]) : 1; bool str = show == "today" || show == "heavy" || show == "boxer", now = show.StartsWith("today");
    const BindingFlags inst = BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance; var g = host.Game; g.Bot = false; g.Enemies.Clear(); g.Bullets.Clear(); g.Zones.Clear(); g.Orbs.Clear(); g.Coins.Clear(); g.Loots.Clear(); g.Patches.Clear(); g.Props.Clear(); g.Minions.Clear(); g.Effects.Clear(); g.RoomsUp = false; g.Layout = LayoutId.Open; g.LayoutAge = 5f; typeof(Game).GetField("rng", inst).SetValue(g, new System.Random(4));
    V2 home = new V2(700f, 450f); foreach (var p in g.Players.Values) { p.Stats = new Stats(); if (p != me) p.Pos = p.Disp = new V2(150f, 820f); } var w = Defs.WeaponOf(WeaponId.BloodBrawler); me.Kit = Kit.Hemomancer; me.Role = w.Role; me.Def = Defs.Get(w.Role); me.Weapon = w; me.MaxHp = me.Hp = 500f; me.Pos = me.Disp = home; me.Aim = 0f; me.FireCd = 0f; foreach (var sl in me.Slots) sl.Id = AbilityId.None;
    ArenaApp.bwLook = now ? "today" : str ? show : "heavy"; ArenaApp.bwAlt = str || now ? null : show; ArenaApp.bwHome = home; ArenaApp.BwClips();
    var foes = ArenaApp.bwFoes; Action<V2, EnemyType> put = (at, type) => { var e = (Enemy)typeof(Game).GetMethod("SpawnEnemyAt", inst).Invoke(g, new object[] { type, home + at, 0f, 0, false }); e.SpawnT = 0f; e.Spawning = false; e.Pos = e.Disp = home + at; e.Speed = 0f; e.Hp = e.MaxHp = 1e6f; e.Ang = MathX.Pi; foes.Add(e); ArenaApp.bwFrom.Add(home + at); };
    if (str) put(new V2(150f, 0f), EnemyType.Grunt); else if (show == "todayhammer") { put(new V2(190f, 0f), EnemyType.RiotCaptain); put(new V2(215f, -52f), EnemyType.Grunt); put(new V2(215f, 52f), EnemyType.Grunt); } else if (now) { ArenaApp.bwAlt = "flail"; for (int i = 0; i < 6; i++) put(i == 0 ? new V2(190f, 0f) : ArenaApp.BwPlace(i), EnemyType.Grunt); ArenaApp.bwAlt = null; } else for (int i = 0; i < ArenaApp.BwCount; i++) put(ArenaApp.BwPlace(i), EnemyType.Grunt);
    if (now && !str) { me.PuppetCd = 0f; me.Stats.PuppetRounds = int.Parse(var_("BWROUNDS", "0")); } var far = new List<Enemy>(foes); put(new V2(800f, -370f), EnemyType.Brute); var blows = ArenaApp.bwAlt == null ? null : ArenaApp.BwBlows();
    float lead = str ? 0.25f : 0.4f, len = str ? 4.15f : now ? 2.8f : show == "grip" ? 3.8f : show == "flail" ? 2.8f : show == "barrage" ? 3.9f : show == "falling" ? 2.6f : 2.5f; int from = q.Length > 2 ? int.Parse(q[2]) : 0, to = q.Length > 3 ? int.Parse(q[3]) : (int)(len * 60f), n = 0, done = 0;
    float zoom = float.Parse(var_("BWZOOM", str ? "3.6" : show.EndsWith("flail") ? "2.6" : show == "falling" ? "2.3" : show == "clap" ? "2.45" : show == "barrage" ? "2.6" : "2.9"), inv); V2 look = str ? new V2(82f, -20f) : show.EndsWith("flail") ? new V2(24f, -14f) : show == "falling" ? new V2(126f, -56f) : show == "grip" ? new V2(120f, -14f) : show == "barrage" ? new V2(142f, -14f) : new V2(126f, -14f); Input.mousePosition = new Vector3(1275f, 5f, 0f);
    var set = new Action<string, object>((k, v) => typeof(ArenaApp).GetField(k, f2).SetValue(app, v)); var hurt = typeof(Game).GetMethod("HurtEnemy", inst, null, new[] { typeof(Enemy), typeof(float), typeof(int) }, null); var steps = new List<string>(); float clock = -lead - 1f / 60f;
    for (int i = -40; i < to; i++) {
      float t = i / 60f - lead; g.State = MatchState.Fighting; me.InvulnT = Math.Min(me.InvulnT, 0.2f); me.Hp = me.MaxHp; me.Flash = 0f; foreach (var id in g.Enemies.Keys.ToList()) if (!foes.Contains(g.Enemies[id])) g.Enemies.Remove(id);
      foreach (var e in foes) { e.FireT = 99f; e.Hp = e.MaxHp; if (e.Type == EnemyType.RiotCaptain) { e.StunT = Math.Max(e.StunT, 0.1f); e.Pos = e.Disp = home + new V2(190f, 0f); } }
      bool fire = str ? t >= 0f && t < 2.75f : false, alt = now && !str && t >= 0f && t < 0.1f; V2 aimAt = home + (str ? new V2(150f, 0f) : now && t > 0.15f ? new V2(160f, show == "todayhammer" ? 0f : 10f) : new V2(190f, 0f));
      HostInput = () => new PlayerInput { AimAt = aimAt, Fire = fire, WeaponAction = alt }; Step(host); g.Orbs.Clear(); g.Coins.Clear(); g.Loots.Clear(); me.Pos = me.Disp = home; me.Aim = 0f;
      Time.time += 1f / 60f; Time.unscaledTime += 1f / 60f; Time.deltaTime = Time.unscaledDeltaTime = 1f / 60f; Time.frameCount++;
      if (str) { var e = foes[0]; if (t > 3f || t < 0f) e.Pos += (home + new V2(150f, 0f) - e.Pos) * 0.05f; e.Disp = e.Pos; }
      else if (!now) { ArenaApp.bwT = t; for (int k = 0; k < far.Count; k++) { Vector3 v = ArenaApp.BwFoeAt(k, t); far[k].Pos = far[k].Disp = home + new V2(v.x, v.y); far[k].AirT = far[k].AirMax = v.z > 0.5f ? 1f : 0f; far[k].AirFrom = v.z; if (show == "grip" && t > 0.3f && t < 3.1f || show == "clap" && t > ArenaApp.BwClap && t < ArenaApp.BwClap + 1f || show == "flail" && k == 0 && t > 0.17f) far[k].StunT = 0.2f; far[k].Ang = show == "flail" ? (home - far[k].Pos).Angle : MathX.Pi; }
        while (done < blows.Count && blows[done].Key <= t) { var b = blows[done++]; for (int k = 0; k < far.Count; k++) if (b.Value.Key < 0 || b.Value.Key == k) hurt.Invoke(g, new object[] { far[k], b.Value.Value, me.Id }); }
        app.BwBody(me, clock, t); }
      foes[foes.Count - 1].Pos = foes[foes.Count - 1].Disp = home + new V2(800f, -370f); clock = t; set("camZoom", zoom); set("camFocus", home + look); set("tdLean", V2.Zero); set("aimLine", false); set("trauma", 0f);
      if (i >= from && (i - from) % every == 0) { GpuRecord(name + "-" + n++.ToString("0000"), true, frame); steps.Add((i / 60f).ToString("0.00", inv)); } else { Graphics.Card = (m, x, y, z) => { }; frame(); Graphics.Card = null; }
      GL.Tris.Clear(); GUI.Log.Clear();
    }
    File.WriteAllLines(name + ".steps", steps); Console.Error.WriteLine("{0} frames", n); Environment.Exit(0); return true;
  }
}
