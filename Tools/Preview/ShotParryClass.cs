using System; using System.Collections.Generic; using Arena; using UnityEngine;
// MOCKUPS of a parry shield of its own for each class, drawn with the real 3D draw code; ShotParryMock.cs plays them through the real parry, parrymock.sh runs it.
//   soldier (Breach Shield), elementalist (Prism Wall), summoner (Spirit Maw), knight (Oathshield), ninja (War Fan), hemomancer (Blood Veil), engineer (Hex Ward), arcanist (Rune Circle)
// The player holds one still pose behind it and the shield stays where it is: a shot only lights the place it lands on. Every shield is its own gauge, and follows the parry's arc and reach.
namespace Arena {
  public partial class ArenaApp {
    /// A shield this frame: where it stands, how whole it is, and how long since it went up, went down, broke or sent shots back (big: not now).
    struct PcAt { public V2 C; public float Aim, Half, R, Hp, Up, Down, Broke, Pf, White; public PkHit Ph; public Rgba Spark; }

    static readonly Rgba PcSteel = new Rgba(0.42f, 0.47f, 0.5f), PcAmber = new Rgba(1f, 0.72f, 0.24f), PcFire = new Rgba(1f, 0.46f, 0.16f), PcFrost = new Rgba(0.5f, 0.88f, 1f), PcStorm = new Rgba(0.7f, 0.46f, 1f),
      PcSpirit = new Rgba(0.4f, 1f, 0.72f), PcGold = new Rgba(1f, 0.8f, 0.36f), PcRoyal = new Rgba(0.16f, 0.27f, 0.62f), PcBlood = new Rgba(0.82f, 0.06f, 0.12f), PcRune = new Rgba(0.72f, 0.5f, 1f);

    static bool PcIs(string look) => look == "soldier" || look == "elementalist" || look == "summoner" || look == "knight" || look == "ninja" || look == "hemomancer" || look == "engineer" || look == "arcanist";

    bool PcShield(Player p, float hp, float up, float down, float broke) {
      if (!PcIs(pkLook)) return false;
      var s = new PcAt { C = p.Disp, Aim = p.Aim, Half = Game.ParryArc(p), R = p.Def.BodyR + Game.ParryReachOf(p), Hp = hp, Up = up, Down = down, Broke = broke, Spark = PkIce }; s.Pf = PkPerfect(out s.Ph); s.White = s.Pf < 0.22f ? 1f - s.Pf / 0.22f : 0f;
      if (broke > 90f && down < 90f && down > 0.16f) return true;
      switch (pkLook) {
        case "soldier": s.Spark = PcAmber; PcSoldier(s); break;
        case "elementalist": s.Spark = PcFrost; PcElementalist(s); break;
        case "summoner": s.Spark = PcSpirit; PcSummoner(s); break;
        case "knight": s.Spark = PcGold; PcKnight(s); break;
        case "ninja": s.Spark = PcGold; PcNinja(s); break;
        case "hemomancer": s.Spark = new Rgba(1f, 0.25f, 0.28f); PcHemomancer(s); break;
        case "engineer": PcEngineer(s, p); return true;
        default: s.Spark = PcRune; PcArcanist(s); break;
      }
      if (broke > 90f) PcHits(s);
      return true;
    }

    /// What every shield shares: sparks where a shot lands; one glint for a perfect parry, small ones for the rest of its burst.
    void PcHits(in PcAt s) {
      foreach (var h in pkHits) if (!h.Perfect) { float g = PkSince(h.At); Vector3 q = PkAt(s.C, h.Ang, s.R + 5f, h.Z); PkSparks(q, h.Ang, g, h.Lead ? 7 : 4, 40f, s.Spark, h.N * 11); }
      if (s.Pf < 0.4f) { PkGlints(s.C, s.R + 6f, s.Ph); Vector3 q = PkAt(s.C, s.Ph.Ang, s.R + 7f, 26f); PkGlint(q, s.Ph.Ang, s.Pf, 22f); PkSparks(q, s.Ph.Ang, s.Pf, 12, 90f, s.Spark, 5); }
    }
    /// How bright a place on it is from the shots landing round it, 0-1.
    static float PcHeat(float ang, float near) { float hot = 0f; foreach (var h in pkHits) { float g = PkSince(h.At); if (h.Perfect || g < 0f || g > 0.24f) continue; float d = MathX.WrapPi(h.Ang - ang) / near; hot = Mathf.Max(hot, Mathf.Exp(-d * d) * (1f - g / 0.24f)); } return 0.75f * hot; }
    /// How far up it is, 0-1 and a little past: `late` s behind the rest.
    static float PcGrow(in PcAt s, float late, float time = 0.13f) => s.Down < 90f ? 1f - PkOut(s.Down / 0.14f) : PkBack((s.Up - late) / time);
    /// Which of n pieces are spent: from the ends in.
    static bool PcLit(int i, int n, float hp) { int mid = Math.Abs(i * 2 - (n - 1)) - (i * 2 < n - 1 ? 1 : 0); return mid < Mathf.CeilToInt(hp * n) || mid <= 0 && hp > 0f; }
    static Rgba PcWorn(Rgba c, float hp) => hp > 0.35f || MathX.Fmod(pkNow, 0.2f) > 0.1f ? c : PkWarn;  // (nearly broken: it blinks red, as the game's own gauge does)
    static float PcPunch(in PcAt s, float time) => s.Pf < time ? Mathf.Sin(PkOut(s.Pf / time) * MathX.Pi) : 0f;
    static Vector3 PcOut(float a, float z = 0f) => new Vector3(Mathf.Cos(a), Mathf.Sin(a), z);
    static Rgba PcBright(Rgba c, float k) => new Rgba(c.R * k, c.G * k, c.B * k, c.A);  // (over 1: a lit side doesn't go dull)
    static Vector3 PcSide(float a) => new Vector3(-Mathf.Sin(a), Mathf.Cos(a), 0f);
    /// A torn piece in the air: a flat four-cornered plate, tumbling and falling, `g` 0-1 through its flight.
    void PcPiece(in PcAt s, float ang, float z, float w, float h, Rgba face, Rgba rim, int seed, float g) {
      if (g >= 1f) return; float t = s.Broke, a = ang + (PkH(seed) - 0.5f) * 0.5f * g, r = s.R + (22f + 40f * PkH(seed + 1)) * PkOut(g), up = Mathf.Max(2f, z + (70f * PkH(seed + 2)) * t - 210f * t * t), turn = t * (4f + 7f * PkH(seed + 3)) * (PkH(seed + 4) > 0.5f ? 1f : -1f);
      Vector3 m = PkAt(s.C, a, r, up), x = PcSide(a) * Mathf.Cos(turn) + PcOut(a) * (Mathf.Sin(turn) * 0.6f) + new Vector3(0f, 0f, Mathf.Sin(turn) * 0.8f), y = Vector3.Cross(x, PcOut(a + 0.4f * turn, 0.2f)).normalized; x = x.normalized; float k = 1f - 0.35f * g, al = 1f - g * g;
      Vector3 p0 = m - x * (w * k) - y * (h * k), p1 = m + x * (w * k) - y * (h * k), p2 = m + x * (w * k) + y * (h * k), p3 = m - x * (w * k) + y * (h * k); EfSolidAt(PkXY(m)); PkQuad(p0, p1, p2, p3, face.WithAlpha(face.A * al), face.Mix(Rgba.White, 0.2f).WithAlpha(face.A * al)); EfSolidDone();
      Rgba e = rim.WithAlpha(rim.A * al); EfStick(p0, p1, 1.4f, 1.4f, e, e); EfStick(p1, p2, 1.4f, 1.4f, e, e); EfStick(p2, p3, 1.4f, 1.4f, e, e); EfStick(p3, p0, 1.4f, 1.4f, e, e);
    }
    /// Broken, on the floor until it's back: a thin rail that fills.
    void PcBack(in PcAt s, Rgba col) { if (s.Broke < 0.45f) return; float back = Mathf.Clamp01(s.Broke / 3f); IndBand(s.C, s.R + 1f, 2f, s.Aim - s.Half, s.Half * 2f, 1.5f, 3f, PkWarn.WithAlpha(0.2f), PkWarn.WithAlpha(0.3f)); IndBand(s.C, s.R + 1f, 2f, s.Aim - s.Half * back, s.Half * 2f * back, 1.5f, 5f, PkWarn.Mix(col, back).WithAlpha(0.7f), PkHot.WithAlpha(0.6f)); }
    /// A blast ring off the shield's face.
    void PcRing(in PcAt s, float far, float tall, Rgba col, float time = 0.34f, float wide = 1.15f) { float g = s.Pf / time; if (g < 1f) EfWave(s.C, s.R + far * PkOut(g), tall * (1f - g), col.WithAlpha(0.75f * (1f - g)), 34, s.Aim - s.Half * wide, s.Half * 2f * wide); }

    // --- Soldier: Breach Shield. Steel plates that jack up from the floor, a glass slit to look through, a row of lamps along the top that go out as it wears. ---
    void PcSoldier(in PcAt s) {
      int n = Mathf.Max(3, Mathf.RoundToInt(s.Half * 2f / 0.4f)); float w = s.Half * 2f / n; Rgba dark = new Rgba(0.2f, 0.23f, 0.25f), lamp = PcWorn(PcAmber, s.Hp);
      if (s.Broke < 90f) { float g = s.Broke / 0.62f; for (int i = 0; i < n; i++) { float a = s.Aim - s.Half + w * (i + 0.5f); PcPiece(s, a, 13f, 5.8f, 10f, PcSteel, PcAmber, i * 5, g); PcPiece(s, a, 32f, 5.4f, 3.6f, dark.Mix(PcSteel, 0.4f), PcSteel, i * 5 + 60, g); } PcBack(s, PcAmber); return; }
      float punch = PcPunch(s, 0.24f);
      for (int i = 0; i < n; i++) {
        float mid = Mathf.Abs(i - (n - 1) * 0.5f), a = s.Aim - s.Half + w * (i + 0.5f), k = PcGrow(s, 0.03f * mid), hot = Mathf.Max(PcHeat(a, w * 0.7f), s.White); if (k <= 0.03f) continue;
        float r = s.R + 9f * punch, hw = Mathf.Tan(w * 0.5f) * r - 0.5f; V2 m = s.C + V2.FromAngle(a) * r, side = V2.FromAngle(a + MathX.Pi / 2f), l = m - side * hw, q = m + side * hw; Rgba face = PcSteel.Mix(Rgba.White, 0.8f * hot), rim = PcSteel.Mix(Rgba.White, 0.35f + 0.6f * hot);
        EfSlab(l, q, 2.8f, 1f, 21f * k, face, rim); EfSlab(l, q, 2.2f, 21f * k, 28.5f * k, PcAmber.Mix(PkHot, 0.55f).WithAlpha(0.26f + 0.5f * hot), PcAmber.WithAlpha(0.3f)); EfSlab(l, q, 2.8f, 28.5f * k, 37f * k, face, rim);
        V2 o = V2.FromAngle(a); foreach (float f in new[] { 1.55f, -1.55f }) for (int j = 0; j < 3; j++) { float x = (-0.62f + 0.62f * j) * hw; V2 b = m + o * f + side * x; EfStick(new Vector3(b.X - side.X * 1.8f, b.Y - side.Y * 1.8f, 4f * k), new Vector3(b.X + side.X * 1.8f, b.Y + side.Y * 1.8f, 11f * k), 2.6f, 2.6f, PcAmber.Mix(Rgba.White, hot).WithAlpha(0.9f), PcAmber.Mix(Rgba.White, hot).WithAlpha(0.9f)); }  // hazard stripes, both faces
        for (int j = 0; j < 3; j++) { bool on = PcLit(i * 3 + j, n * 3, s.Hp); V2 b = m + side * ((j - 1) * hw * 0.62f); V2 b0 = b - side * (hw * 0.24f), b1 = b + side * (hw * 0.24f); Rgba c = on ? lamp.Mix(Rgba.White, 0.25f + 0.6f * hot) : dark; EfStick(new Vector3(b0.X, b0.Y, 38.6f * k), new Vector3(b1.X, b1.Y, 38.6f * k), on ? 3.4f : 2.2f, on ? 3.4f : 2.2f, c, c); }
      }
      if (s.Pf < 0.4f) { PcRing(s, 58f, 26f, PcAmber); PcRing(s, 40f, 16f, Rgba.White, 0.24f); }
    }

    // --- Elementalist: Prism Wall. Crystals shot up out of the floor, fire at one end, frost in the middle, storm at the other; the spent ones are stumps. ---
    static Rgba PcElement(float u) => u < 0.5f ? PcFire.Mix(PcFrost, GlSmooth(Mathf.Clamp01((u - 0.2f) / 0.22f))) : PcFrost.Mix(PcStorm, GlSmooth(Mathf.Clamp01((u - 0.58f) / 0.22f)));
    void PcElementalist(in PcAt s) {
      int n = Mathf.Max(5, Mathf.RoundToInt(s.Half * 2f / 0.2f)) | 1; float w = s.Half * 2f / n;
      if (s.Broke < 90f) { float g = s.Broke / 0.6f; if (g < 1f) for (int i = 0; i < n * 3; i++) { float u = (i / 3 + 0.5f) / n, a = s.Aim - s.Half + 2f * s.Half * u; EfShard(PkAt(s.C, a + 0.2f * (PkH(i) - 0.5f), s.R + 50f * PkH(i + 9) * PkOut(g), 8f + 9f * (i % 3) + 60f * PkH(i + 4) * s.Broke - 190f * s.Broke * s.Broke), 7f * (1f - g), i + s.Broke * 9f, PcElement(u).Mix(Rgba.White, 0.2f), 0.34f); } PcBack(s, PcFrost); return; }
      float burst = PcPunch(s, 0.36f);
      for (int i = 0; i < n; i++) {
        float mid = Mathf.Abs(i - (n - 1) * 0.5f), u = (i + 0.5f) / n, a = s.Aim - s.Half + 2f * s.Half * u, k = PcGrow(s, 0.014f * mid, 0.14f); if (k <= 0.03f) continue; bool on = PcLit(i, n, s.Hp);
        float hot = Mathf.Max(PcHeat(a, w * 1.1f), s.White), tall = (on ? i % 2 == 0 ? 40f : 30f : 8f + 3f * PkH(i)) * k * (0.92f + 0.12f * PkH(i + 3)); Rgba c = PcElement(u), top = c.Mix(Rgba.White, 0.22f + 0.7f * hot), low = c.Mix(new Rgba(0.05f, 0.06f, 0.16f), 0.22f).Mix(Rgba.White, 0.6f * hot);
        if (!on) { low = low.Mix(PkDeep, 0.4f); top = c.Mix(new Rgba(0.1f, 0.12f, 0.2f), 0.55f).Mix(Rgba.White, hot); }
        float r = s.R + (i % 2 == 0 ? 1f : -3f), wide = Mathf.Min(6.4f, w * s.R * 0.62f); EfCrystal(PkAt(s.C, a, r - 2f, 0.6f), PkAt(s.C, a + 0.05f * (PkH(i + 6) - 0.5f), r + 4f + 24f * burst, tall * (1f - 0.12f * burst)), wide * (on ? 1f : 0.8f), PcBright(low, 1.35f).WithAlpha(0.94f), PcBright(top, 1.35f).WithAlpha(0.94f), 0.62f, 0.8f, 0.8f, 6); if (on) { Vector3 g0 = PkAt(s.C, a, r + wide * 0.75f, tall * 0.14f), g1 = PkAt(s.C, a, r + 3f + wide * 0.8f + 15f * burst, tall * 0.6f); EfStick(g0, g1, 0.4f, 1.2f, top.WithAlpha(0.1f), Rgba.White.WithAlpha(0.45f)); }  // (a light in it)
       
        if (on && k > 0.9f) EfShard(PkAt(s.C, a, r + 3f, tall + 6f + 1.6f * Mathf.Sin(pkNow * 3f + i * 1.7f)), 2.3f, pkNow * 1.6f + i, c.Mix(Rgba.White, 0.5f), 0.4f);
      }
      if (s.Pf < 0.42f) {  // each end's own element goes out after the shots
        float g = s.Pf / 0.42f, f = 1f - g, r = s.R + 10f + 54f * PkOut(g); for (int i = 0; i < 9; i++) { float u = (i + 0.5f) / 9f, a = s.Aim - s.Half + 2f * s.Half * u; Vector3 m = PkAt(s.C, a, r * (0.94f + 0.12f * PkH(i)), 14f + 14f * PkH(i + 2)); if (u < 0.36f) EfFlame(PkXY(m), 4f, 9f * f + 2f, 26f * f + 4f, new Rgba(1f, 0.86f, 0.4f, f), PcFire.WithAlpha(f), pkNow, i); else if (u < 0.66f) { EfShard(m, 11f * f + 1f, a + i, PcFrost.Mix(Rgba.White, 0.35f).WithAlpha(f), 0.22f); EfShard(PkAt(s.C, a + 0.07f, r * 0.86f, 22f), 7f * f, a * 2f + i, PcFrost.WithAlpha(f), 0.25f); } else EfBolt(PkAt(s.C, a, s.R + 6f, 24f), m, 1.5f * f + 0.3f, 4f, PcStorm.WithAlpha(f), Rgba.White.WithAlpha(f), i * 7 + (int)(pkNow * 30f)); }
        for (int i = 0; i < 3; i++) EfWave(s.C, r, 15f * f, PcElement(i * 0.5f).WithAlpha(0.6f * f), 12, s.Aim - s.Half + 2f * s.Half * i / 3f, 2f * s.Half / 3f);
      }
    }

    // --- Summoner: Spirit Maw. A ghost beast's jaws snapped shut in front of you, its eyes above; it loses its teeth as it wears. ---
    void PcSummoner(in PcAt s) {
      int n = Mathf.Max(5, Mathf.RoundToInt(s.Half * 2f / 0.24f)) | 1; float w = s.Half * 2f / n; Rgba bone = new Rgba(0.88f, 1f, 0.93f), ghost = PcWorn(PcSpirit, s.Hp), deep = new Rgba(0.04f, 0.32f, 0.3f);
      if (s.Broke < 90f) {
        float g = s.Broke / 0.62f; if (g < 1f) { for (int i = 0; i < n * 2 - 1; i++) { float a = s.Aim - s.Half + w * (i + 1f) * 0.5f, z = (i % 2 == 0 ? 11f : 32f) + 40f * PkH(i) * s.Broke - 200f * s.Broke * s.Broke, tn = s.Broke * 9f * (PkH(i + 2) - 0.5f); Vector3 m = PkAt(s.C, a, s.R + 34f * PkH(i + 5) * PkOut(g), z), d = PcSide(a) * Mathf.Sin(tn) + new Vector3(0f, 0f, i % 2 == 0 ? 1f : -1f) * Mathf.Cos(tn); EfCrystal(m - d * 7f, m + d * 9f, 3f * (1f - g), bone.WithAlpha(1f - g), bone.WithAlpha(1f - g), 0.2f, 0.9f, 0.4f); }
          PcEyes(s, 43f + 14f * g, 1f - g, PkWarn); } PcBack(s, PcSpirit); return;
      }
      float shut = s.Down < 90f ? 1f - PkOut(s.Down / 0.14f) : PkBack(Mathf.Clamp01((s.Up - 0.05f) / 0.12f)), seen = s.Down < 90f ? shut : Mathf.Clamp01(s.Up / 0.06f), bite = s.Pf < 0.3f ? Mathf.Sin(PkOut(s.Pf / 0.3f) * MathX.Pi) : 0f, gape = 15f * (1f - Mathf.Min(1.1f, shut)) + (s.Pf < 0.12f ? 9f * Mathf.Sin(s.Pf / 0.12f * MathX.Pi) : 0f), r = s.R + 13f * bite; if (seen <= 0.02f) return;
      float top = 34f + gape, foot = 3f - 0.12f * gape; EfShield(s.C, r - 3f, s.Aim - s.Half, s.Half * 2f, 3f, top, ghost.Mix(deep, 0.3f).WithAlpha((0.13f + 0.35f * s.White) * seen), ghost.WithAlpha(0f), 0.4f, 16);
      Vector3 pu = Vector3.zero, pl = pu; const int K = 22; for (int i = 0; i <= K; i++) { float u = i / (float)K, a = s.Aim - s.Half + 2f * s.Half * u, arch = 1f - (2f * u - 1f) * (2f * u - 1f), hot = Mathf.Max(PcHeat(a, 0.2f), s.White); Vector3 qu = PkAt(s.C, a, r + 5f * arch, top + 3f * arch), ql = PkAt(s.C, a, r + 3f * arch, foot); Rgba c = ghost.Mix(deep, 0.35f).Mix(Rgba.White, 0.8f * hot).WithAlpha(0.92f * seen); if (i > 0) { EfStick(pu, qu, 7f, 7f, c, c); EfStick(pu + new Vector3(0f, 0f, 2.6f), qu + new Vector3(0f, 0f, 2.6f), 1.8f, 1.8f, ghost.Mix(Rgba.White, 0.5f).WithAlpha(seen), ghost.Mix(Rgba.White, 0.5f).WithAlpha(seen)); EfStick(pl, ql, 5f, 5f, c, c); } pu = qu; pl = ql; }  // the jaws
      for (int i = 0; i < n * 2 - 1; i++) {  // the teeth: the lower ones between the upper
        bool upper = i % 2 != 0; if (!PcLit(i, n * 2 - 1, s.Hp)) continue; float u = (i + 1f) / (n * 2f), a = s.Aim - s.Half + 2f * s.Half * u, arch = 1f - (2f * u - 1f) * (2f * u - 1f), hot = Mathf.Max(PcHeat(a, 0.16f), s.White); bool fang = Mathf.Abs(Mathf.Abs(2f * u - 1f) - 0.4f) < 0.9f / n; float len = fang ? 23f : 17f; Rgba lo = bone.Mix(ghost, 0.55f).Mix(Rgba.White, hot).WithAlpha(0.96f * seen), hi = bone.Mix(Rgba.White, hot).WithAlpha(0.96f * seen);
        Vector3 at = PkAt(s.C, a, r + 4f * arch, upper ? top + 1f : foot), tip = PkAt(s.C, a, r + 4f * arch - 2f, upper ? top - len : foot + len); EfCrystal(at, tip, fang ? 4.3f : 3.5f, lo, hi, 0.22f, 0.85f, 0.5f, 5);
      }
      PcEyes(s, top + 12f, seen, PcWorn(PcSpirit, s.Hp).Mix(Rgba.White, 0.3f + 0.7f * s.White));
      if (s.Pf < 0.5f) for (int i = 0; i < 3; i++) { float g = (s.Pf - 0.05f - 0.06f * i) / 0.32f; if (g > 0f && g < 1f) EfWave(s.C, s.R + 8f + 62f * PkOut(g), 24f * (1f - g), PcSpirit.WithAlpha(0.6f * (1f - g)), 30, s.Aim - s.Half * 0.9f, s.Half * 1.8f, 0.35f, 6f); }  // the roar
    }
    void PcEyes(in PcAt s, float z, float al, Rgba col) {
      foreach (float f in new[] { -1f, 1f }) {  // a slanted eye, burning, and its brow
        float a = s.Aim + f * 0.3f; Vector3 d = PcSide(a) * f, o = PcOut(a), m = PkAt(s.C, a, s.R + 4f, z), up = new Vector3(0f, 0f, 1f); Rgba lit = col.WithAlpha(al), hot = Rgba.White.WithAlpha(al), dim = new Rgba(0.04f, 0.32f, 0.3f, 0.9f * al);
        Action<float, Vector3, Rgba, Rgba> almond = (k, by, inner, outer) => { Vector3 q = m + by, i0 = q - d * (8f * k) - up * (2.6f * k), o0 = q + d * (8.5f * k) + up * (4.6f * k), lo = q + d * (1.5f * k) - up * (2.6f * k), hi = q - d * (0.5f * k) + up * (2.4f * k); PkTri(i0, lo, hi, inner, inner, inner); PkTri(lo, o0, hi, inner, outer, inner); };
        EfSolidAt(PkXY(m)); foreach (float by in new[] { -0.8f, 0.8f }) { almond(1.45f, o * by, dim, dim); almond(1f, o * (by * 1.6f), lit, lit.Mix(PcSpirit, 0.3f).WithAlpha(al)); almond(0.5f, o * (by * 2.2f), hot, hot); } EfSolidDone();
        for (int i = 0; i < 3; i++) { float t = MathX.Fmod(pkNow * 1.1f + i / 3f, 1f); EfStick(m + d * (7f + 9f * t) + up * (4f + 10f * t), m + d * (4f + 7f * t) + up * (2f + 7f * t), 3.4f * (1f - t), 0.5f, col.WithAlpha(0.6f * al * (1f - t)), col.WithAlpha(0f)); }
      }
    }

    // --- Knight: Oathshield. One great curved heater shield, quartered blue and silver, a gold cross and rim; the gold leaves the rim as it wears. ---
    static float PcHeaterTop(float u) => 34f + 4f * Mathf.Max(0f, 1f - Mathf.Abs(u) * 3f) + 3f * u * u;
    static float PcHeaterLow(float u) => 1.5f + 22f * Mathf.Pow(Mathf.Abs(u), 2.6f);
    void PcKnight(in PcAt s) {
      Rgba silver = new Rgba(0.78f, 0.83f, 0.9f), iron = new Rgba(0.24f, 0.24f, 0.29f), gold = PcWorn(PcGold, s.Hp); const int K = 24; const float bar = 22f;
      if (s.Broke < 90f) { float g = s.Broke / 0.66f; for (int i = 0; i < 12; i++) { float u = -0.9f + 1.8f * (i % 6 + 0.5f) / 6f; PcPiece(s, s.Aim + s.Half * u, i < 6 ? 34f : 16f, 8f, 7f, (u < 0f) == (i < 6) ? PcRoyal.Mix(Rgba.White, 0.1f) : silver, PcGold, i * 7, g); } PcBack(s, PcGold); return; }
      float k = PcGrow(s, 0f, 0.15f), punch = PcPunch(s, 0.28f), r = s.R + 10f * punch - 3f; if (k <= 0.03f) return; float drop = 26f * (1f - Mathf.Min(1f, k)), wide = Mathf.Lerp(0.55f, 1f, Mathf.Min(1f, k)), al = Mathf.Clamp01(k * 1.6f);
      Func<float, float, float, Vector3> at = null; var cs = s; at = (u, z, o) => PkAt(cs.C, cs.Aim + cs.Half * wide * u, r + o - 5f * u * u, z + drop);
      for (int i = 0; i < K; i++) {
        float u0 = -1f + 2f * i / K, u1 = -1f + 2f * (i + 1) / K, um = (u0 + u1) * 0.5f, a = s.Aim + s.Half * um, hot = Mathf.Max(PcHeat(a, 0.2f), s.White), lit = 0.82f + 0.18f * Mathf.Cos(a - 2.2f); Rgba f0 = (um < 0f ? PcRoyal : silver), f1 = (um < 0f ? silver : PcRoyal); Func<Rgba, float, Rgba> c = (q, d) => new Rgba(q.R * lit * d, q.G * lit * d, q.B * lit * d, 0.95f * al).Mix(Rgba.White, 0.75f * hot).WithAlpha(0.95f * al);
        float l0 = PcHeaterLow(u0), l1 = PcHeaterLow(u1), b0 = Mathf.Max(bar, l0), b1 = Mathf.Max(bar, l1); EfSolidAt(PkXY(at(um, 20f, 0f))); PkQuad(at(u0, b0, 0f), at(u1, b1, 0f), at(u1, PcHeaterTop(u1), 0f), at(u0, PcHeaterTop(u0), 0f), c(f0, 0.88f), c(f0, 1.08f)); if (l0 < bar || l1 < bar) PkQuad(at(u0, l0, 0f), at(u1, l1, 0f), at(u1, b1, 0f), at(u0, b0, 0f), c(f1, 0.72f), c(f1, 0.95f));
        Rgba g0 = c(PcGold, 0.78f), g1 = c(PcGold.Mix(Rgba.White, 0.35f), 1.1f); foreach (float o in new[] { -0.7f, 0.7f }) { if (Mathf.Abs(um) < 1.9f / K) { PkQuad(at(u0, l0, o), at(u1, l1, o), at(u1, PcHeaterTop(u1), o), at(u0, PcHeaterTop(u0), o), g0, g1); } else if (l0 < bar - 4f && l1 < bar - 4f) PkQuad(at(u0, bar - 4f, o), at(u1, bar - 4f, o), at(u1, bar + 3f, o), at(u0, bar + 3f, o), g0, g1); }  // the cross, both faces
        EfSolidDone();
      }
      Action<Vector3, Vector3, float, Rgba> rod = (p0, p1, w, c) => { EfStick(p0, p1, w, w, c, c); EfStick(p0 + new Vector3(0f, 0f, w * 0.2f), p1 + new Vector3(0f, 0f, w * 0.2f), w * 0.3f, w * 0.3f, c.Mix(Rgba.White, 0.6f), c.Mix(Rgba.White, 0.6f)); };
      EfBall(PkXY(at(0f, bar, 1f)), bar + drop, 6f, PcGold.Mix(Rgba.White, 0.3f).WithAlpha(al), 12);
      for (int i = 0; i < K; i++) { float u0 = -1f + 2f * i / K, u1 = -1f + 2f * (i + 1) / K; bool on = PcLit(i, K, s.Hp); Rgba c = (on ? gold : iron).Mix(Rgba.White, 0.7f * s.White).WithAlpha(al); float w = on ? 4.2f : 3f; rod(at(u0, PcHeaterTop(u0), 0f), at(u1, PcHeaterTop(u1), 0f), w, c); rod(at(u0, PcHeaterLow(u0), 0f), at(u1, PcHeaterLow(u1), 0f), w * 0.9f, c); if (i == 0) rod(at(-1f, PcHeaterLow(-1f), 0f), at(-1f, PcHeaterTop(-1f), 0f), w, c); if (i == K - 1) rod(at(1f, PcHeaterLow(1f), 0f), at(1f, PcHeaterTop(1f), 0f), w, c); }
      if (s.Pf < 0.45f) {  // the cross goes out as light
        float g = s.Pf / 0.45f, f = 1f - g; Vector3 m = PkAt(s.C, s.Aim, s.R + 8f + 66f * PkOut(g), 27f), x = PcSide(s.Aim), y = new Vector3(0f, 0f, 1f); float z = 0.8f + 0.7f * PkOut(g); foreach (var d in new[] { x * 20f, x * -20f, y * 15f, y * -22f }) { EfStick(m, m + d * z, 9f * f + 0.5f, 5f * f, PcGold.WithAlpha(0.9f * f), PcGold.WithAlpha(0.3f * f)); EfStick(m, m + d * (z * 0.92f), 3.6f * f + 0.3f, 1.4f * f, Rgba.White.WithAlpha(f), Rgba.White.WithAlpha(0.6f * f)); } PcRing(s, 50f, 24f, PcGold);
      }
    }

    // --- Ninja: War Fan. Pleated black leaves swept open, a red sun on them, gold ribs; the spent leaves are torn. ---
    void PcNinja(in PcAt s) {
      int n = Mathf.Max(8, Mathf.RoundToInt(s.Half * 2f / 0.17f)); Rgba ink = new Rgba(0.09f, 0.08f, 0.16f), ink2 = new Rgba(0.2f, 0.17f, 0.32f), red = new Rgba(0.93f, 0.16f, 0.18f), gold = PcWorn(PcGold, s.Hp); V2 c = s.C; float snap = s.Pf < 0.32f ? Mathf.Sin(Mathf.Clamp01(s.Pf / 0.32f) * MathX.Pi) : 0f;
      if (s.Broke < 90f) { float g = s.Broke / 0.62f; for (int i = 0; i < n; i++) PcPiece(s, s.Aim - s.Half + 2f * s.Half * (i + 0.5f) / n, 28f, 3.2f, 8f, i % 3 == 0 ? red : ink2, PcGold, i * 3, g); PcBack(s, PcGold); return; }
      float open = s.Down < 90f ? 1f - PkOut(s.Down / 0.13f) : PkOut(s.Up / 0.16f), wide = s.Half * (1f + 0.3f * snap), R = s.R + 7f + 11f * snap, from = s.Aim - wide, r0 = 12f; if (open <= 0.03f) return;
      Func<float, float, float, Vector3> at = (u, r, fold) => PkAt(c, from + 2f * wide * open * u, r, 17f + 8f * (r - r0) / (R - r0) + fold);
      for (int i = 0; i < n; i++) {
        float u0 = (float)i / n, u1 = (i + 1f) / n, a = s.Aim - s.Half + 2f * s.Half * (i + 0.5f) / n, hot = Mathf.Max(Mathf.Max(PcHeat(a, 0.17f), s.White), s.Down > 90f && s.Up < 0.22f ? 0.7f * (1f - s.Up / 0.22f) : 0f), e0 = i % 2 == 0 ? 0f : 3f, e1 = 3f - e0; bool on = PcLit(i, n, s.Hp); Rgba lo = (i % 2 == 0 ? ink : ink2).Mix(Rgba.White, 0.8f * hot).WithAlpha(0.95f), hi = (i % 2 == 0 ? ink2 : ink2.Mix(PcStorm, 0.25f)).Mix(Rgba.White, 0.85f * hot).WithAlpha(0.95f);
        float reach = on ? R : Mathf.Lerp(r0, R, 0.42f + 0.16f * PkH(i)), reach2 = on ? R : Mathf.Lerp(r0, R, 0.4f + 0.18f * PkH(i + 4)); EfSolidAt(PkXY(at((u0 + u1) * 0.5f, (r0 + R) * 0.5f, 0f))); PkQuad(at(u0, 17f, e0 * 0.4f), at(u1, 17f, e1 * 0.4f), at(u1, reach2, e1), at(u0, reach, e0), lo, hi);
        if (on) { float sun0 = R - 9f, sun1 = R - 27f; Func<float, float> half = u => { float d = MathX.WrapPi(from + 2f * wide * open * u - s_Aim(s, open, wide)) * (sun0 + sun1) * 0.5f; return Mathf.Sqrt(Mathf.Max(0f, 81f - d * d)); }; float h0 = half(u0), h1 = half(u1), m = (sun0 + sun1) * 0.5f; if (h0 + h1 > 0.5f) { Rgba sun = red.Mix(Rgba.White, 0.7f * hot); PkQuad(at(u0, m - h0, e0 * 0.7f + 0.5f), at(u1, m - h1, e1 * 0.7f + 0.5f), at(u1, m + h1, e1 * 0.8f + 0.5f), at(u0, m + h0, e0 * 0.8f + 0.5f), sun, sun.Mix(PcFire, 0.3f)); } } EfSolidDone();
        if (on) { Rgba t = gold.Mix(Rgba.White, 0.25f + 0.7f * hot); EfStick(at(u0, R, e0), at(u1, R, e1), 2.6f, 2.6f, t, t); }
      }
      for (int i = 0; i <= n; i++) { bool end = i == 0 || i == n; if (!end && i % 2 != 0) continue; Rgba t = gold.Mix(Rgba.White, 0.15f); EfStick(at((float)i / n, r0, 0f), at((float)i / n, R + (end ? 2f : 0f), i % 2 == 0 ? 0.4f : 3.4f), end ? 3.4f : 1.5f, end ? 2.6f : 1.1f, t, t); }
      if (s.Pf < 0.34f) { float g = s.Pf / 0.34f, e = PkOut(s.Pf / 0.17f); EfSweep(c, R - 8f, R + 30f + 12f * g, s.Aim - 1.8f, s.Aim - 1.8f + 3.6f * e, 24f, 32f, red.WithAlpha(0.7f * (1f - g)), Rgba.White.WithAlpha(1f - g), 7f, 30); for (int i = 0; i < 12; i++) { float a = s.Aim + 1.5f * (PkH(i) - 0.5f) * 2f; EfShard(PkAt(c, a, R + 46f * PkH(i + 3) * PkOut(g), 26f + 18f * PkH(i + 6)), 4.4f * (1f - g), i + 6f * g, i % 2 == 0 ? red : PcGold); } }
    }
    static float s_Aim(in PcAt s, float open, float wide) => s.Aim - wide + wide * open;  // (the middle of what's open so far)

    // --- Hemomancer: Blood Veil. A sheet of blood pouring from a rope in the air, dripping; it runs dry from the bottom up. ---
    void PcHemomancer(in PcAt s) {
      const int K = 30; Rgba hi = PcBlood.Mix(new Rgba(1f, 0.3f, 0.3f), 0.25f), dark = new Rgba(0.3f, 0f, 0.05f);
      if (s.Broke < 90f) {
        float g = s.Broke / 0.6f; if (g < 1f) { for (int i = 0; i < 34; i++) { float a = s.Aim - s.Half + 2f * s.Half * PkH(i), t = s.Broke, z = 6f + 32f * PkH(i + 40) + 30f * PkH(i + 7) * t - 260f * t * t, r = s.R + 26f * (PkH(i + 9) - 0.2f) * PkOut(g); if (z > 1f) { Vector3 m = PkAt(s.C, a, r, z); EfStick(m, m + new Vector3(0f, 0f, 5f + 6f * g), 4.4f * (1f - 0.4f * g), 0.8f, hi, PcBlood.WithAlpha(0.5f)); } } }
        EfZone(s.C); EfDown(); float dry = Mathf.Clamp01((s.Broke - 0.1f) / 0.15f) * (1f - Mathf.Clamp01((s.Broke - 0.8f) / 1.2f)); for (int i = 0; i < 9; i++) Circle(s.C + V2.FromAngle(s.Aim - s.Half + 2f * s.Half * (i + 0.5f) / 9f) * (s.R + 7f * (PkH(i) - 0.3f)), 4f + 5f * PkH(i + 3), dark.Mix(PcBlood, 0.4f).WithAlpha(0.75f * dry), 14); EfEnd(); PcBack(s, PcBlood.Mix(Rgba.White, 0.2f)); return;
      }
      float wideK = s.Down < 90f ? 1f - 0.4f * PkOut(s.Down / 0.14f) : PkOut(s.Up / 0.11f), pour = s.Down < 90f ? 1f - PkOut(s.Down / 0.14f) : PkOut((s.Up - 0.05f) / 0.16f), burst = PcPunch(s, 0.34f); Vector3 pt = Vector3.zero; float full = 33f * (0.2f + 0.8f * s.Hp) * pour, th = pkNow; var cs = s;
      Func<float, float> top = u => 37f + 1.6f * Mathf.Sin(u * 9f + th * 2.6f) + 2f * (1f - u * u), end = u => full * (0.9f + 0.1f * Mathf.Sin(u * 17f + th * 3.7f) + 0.07f * Mathf.Sin(u * 31f - th * 5f)) * (1f - 0.22f * u * u * (1f - 0.6f * cs.Hp));
      Func<float, float, Vector3> at = (u, f) => PkAt(cs.C, cs.Aim + cs.Half * wideK * u, cs.R - 1f + 2.4f * Mathf.Sin(u * 11f + f * 2.4f - th * 3.4f) * f + 5f * burst * f, top(u) - end(u) * f);
      Func<float, float, Rgba> ink = (u, f) => { float hot = Mathf.Max(PcHeat(cs.Aim + cs.Half * u, 0.17f), cs.White), run = 0.5f + 0.5f * Mathf.Sin(u * 23f + 3f * Mathf.Sin(u * 7f) + f * 3f - th * 7f); return PcBlood.Mix(dark, 0.62f * f).Mix(hi, 0.45f * run * run).Mix(new Rgba(1f, 0.55f, 0.5f), 0.85f * hot).WithAlpha(0.86f - 0.16f * f); };
      for (int i = 0; i < K; i++) {
        float u0 = -1f + 2f * i / K, u1 = -1f + 2f * (i + 1) / K; EfSolidAt(PkXY(at((u0 + u1) * 0.5f, 0.5f))); const int M = 4; for (int j = 0; j < M; j++) { float f0 = j / (float)M, f1 = (j + 1f) / M; Vector3 a = at(u0, f0), b = at(u1, f0), d = at(u1, f1), e = at(u0, f1); Rgba ca = ink(u0, f0), cb = ink(u1, f0), cd = ink(u1, f1), ce = ink(u0, f1); PkTri(a, b, d, ca, cb, cd); PkTri(a, d, e, ca, cd, ce); } EfSolidDone();
        if (i % 2 == 0) { float len = 3f + 6f * PkH(i), t = MathX.Fmod(th * (0.9f + 0.5f * PkH(i + 2)) + PkH(i + 5), 1f); Vector3 e = at(u0, 1f); EfStick(e, new Vector3(e.x, e.y, Mathf.Max(0.8f, e.z - len)), 2.8f, 0.7f, PcBlood, hi); float z = e.z - len - 34f * t * t; if (z > 1.4f && pour > 0.9f) EfStick(new Vector3(e.x, e.y, z), new Vector3(e.x, e.y, z + 3.4f), 2.3f, 0.5f, hi, PcBlood); }  // drips
      }
      Vector3 pr = at(-1f, 0f); for (int i = 1; i <= K; i++) { float u = -1f + 2f * i / K; Vector3 q = at(u, 0f); float hot = Mathf.Max(PcHeat(s.Aim + s.Half * u, 0.17f), s.White), w = 5.4f + 1.4f * Mathf.Sin(u * 13f - th * 5f); Rgba c = PcBlood.Mix(dark, 0.2f).Mix(Rgba.White, 0.7f * hot); EfStick(pr, q, w, w, c, c); EfStick(pr + new Vector3(0f, 0f, 1.5f), q + new Vector3(0f, 0f, 1.5f), 1.4f, 1.4f, new Rgba(1f, 0.62f, 0.6f, 0.9f), new Rgba(1f, 0.62f, 0.6f, 0.9f)); pr = q; }  // the rope
      if (s.Pf < 0.4f) { for (int i = 0; i < 11; i++) { float a = s.Aim + s.Half * (-0.92f + 1.84f * i / 10f), len = (26f + 20f * PkH(i)) * burst, z = 15f + 14f * PkH(i + 3); if (len > 1f) EfCrystal(PkAt(s.C, a, s.R, z), PkAt(s.C, a, s.R + 4f + len, z + 3f), 4f, PcBlood.Mix(dark, 0.3f), hi.Mix(Rgba.White, 0.25f), 0.25f, 1f, 0.9f, 5); } PcRing(s, 46f, 18f, hi); }  // it stands out in spikes
    }

    // --- Engineer: Hex Ward. Cells projected from a rail on the floor (PkHex, ShotParryMock.cs, without the give). ---
    void PcEngineer(in PcAt s, Player p) {
      PkHex(p, s.Hp, s.Up, s.Down, s.Broke); if (s.Broke < 90f) return; float k = s.Down < 90f ? 1f - PkOut(s.Down / 0.14f) : PkOut(s.Up / 0.1f); Rgba tone = PkTone(s.Hp);
      IndBand(s.C, s.R, 3.4f, s.Aim - s.Half * k, s.Half * 2f * k, 0.5f, 3f, new Rgba(0.16f, 0.22f, 0.3f), tone.Mix(Rgba.White, 0.3f)); int n = 5; for (int i = 0; i < n; i++) { float a = s.Aim + s.Half * k * (-1f + 2f * i / (n - 1f)); V2 o = V2.FromAngle(a), sd = V2.FromAngle(a + MathX.Pi / 2f), m = s.C + o * s.R; EfSlab(m - sd * 3f, m + sd * 3f, 5f, 0.5f, 5f, new Rgba(0.95f, 0.72f, 0.2f), new Rgba(1f, 0.9f, 0.55f)); EfSheet(m - sd * 2.4f, m + sd * 2.4f, 5f, 17f, tone.WithAlpha(0.55f * k), tone.WithAlpha(0f)); }
    }

    // --- Arcanist: Rune Circle. A great circle written in the air and a smaller one on each side, turning; their runes go out one by one. ---
    void PcArcanist(in PcAt s) {
      float share = s.Half / 0.95f; int sides = Mathf.Max(1, Mathf.RoundToInt(share)); var cs = s; Rgba tone = PcWorn(PcRune, s.Hp); int runes = 14 + sides * 2 * 8, lit = Mathf.CeilToInt(s.Hp * runes), at = 0;
      if (s.Broke < 90f) {
        float g = s.Broke / 0.62f; if (g < 1f) for (int i = 0; i < 18; i++) { float b = i * MathX.Tau / 18f, a = s.Aim + 0.55f * Mathf.Cos(b) * (1f + 0.7f * PkOut(g)), z = 25f + 18f * Mathf.Sin(b) + 40f * PkH(i) * s.Broke - 170f * s.Broke * s.Broke; Vector3 m = PkAt(s.C, a, s.R + 40f * PkH(i + 4) * PkOut(g), z); PcGlyph(m, PcSide(a), new Vector3(0f, 0f, 1f), i, s.Broke * 7f * (PkH(i + 2) - 0.5f), 4.6f * (1f - 0.4f * g), 1.8f * (1f - g), PcGold.Mix(PkWarn, 0.4f).WithAlpha(1f - g)); Vector3 d = PcSide(a) * -Mathf.Sin(b) + new Vector3(0f, 0f, Mathf.Cos(b)); EfStick(m - d * 5f, m + d * 5f, 2.4f * (1f - g), 1f, Rgba.White.Mix(PkWarn, g).WithAlpha(1f - g), PcRune.WithAlpha(1f - g)); } PcBack(s, PcRune); return;
      }
      float punch = PcPunch(s, 0.3f);
      PcCircle(s, 0f, 20f, 24.5f, 14, 0f, 1f, punch, tone, ref at, lit); for (int k = 1; k <= sides; k++) foreach (float f in new[] { -1f, 1f }) PcCircle(s, f * s.Half * (0.3f + 0.42f * k / sides), 12.5f, 20f, 8, 0.05f * k, -f, punch, tone, ref at, lit);
      for (int e = 0; e < 3; e++) { float g = (s.Pf - 0.05f * e) / 0.36f; if (g <= 0f || g >= 1f) continue; Vector3 n = PcOut(s.Aim, 0.12f).normalized, m = PkAt(s.C, s.Aim, s.R + 10f + (68f - 12f * e) * PkOut(g), 26f); float r = 20f + 5f * PkOut(g) - 3f * e; Rgba c = (e == 0 ? PcGold : PcRune).Mix(Rgba.White, 0.5f * (1f - g)).WithAlpha(1f - g); PkHoop(m, n, r, 4f * (1f - g) + 0.3f, c); PcStar(m, n, r * 0.94f, 3, 1.5f + 5f * g, 2.2f * (1f - g) + 0.2f, c); PcStar(m, n, r * 0.94f, 3, 1.5f + 5f * g + MathX.Pi, 2.2f * (1f - g) + 0.2f, c); }  // it goes out after the shots
    }
    static void PcAxes(Vector3 n, out Vector3 x, out Vector3 y) { x = Vector3.Cross(new Vector3(0f, 0f, 1f), n).normalized; y = Vector3.Cross(n, x); }
    void PcStar(Vector3 m, Vector3 n, float r, int k, float turn, float w, Rgba c) { PcAxes(n, out var x, out var y); for (int i = 0; i < k; i++) { float a = turn + i * MathX.Tau / k, b = a + MathX.Tau / k; EfStick(m + x * (Mathf.Cos(a) * r) + y * (Mathf.Sin(a) * r), m + x * (Mathf.Cos(b) * r) + y * (Mathf.Sin(b) * r), w, w, c, c); } }
    void PcGlyph(Vector3 m, Vector3 x, Vector3 y, int seed, float turn, float size, float w, Rgba c) {
      Vector3 u = x * Mathf.Cos(turn) + y * Mathf.Sin(turn), v = y * Mathf.Cos(turn) - x * Mathf.Sin(turn); int k = (int)(PkH(seed) * 4f); EfStick(m - v * (size * 0.5f), m + v * (size * 0.5f), w, w, c, c);
      if (k == 0) { EfStick(m + v * (size * 0.5f), m + u * (size * 0.42f), w, w, c, c); EfStick(m + u * (size * 0.42f), m, w, w, c, c); } else if (k == 1) { EfStick(m + v * (size * 0.4f), m + u * (size * 0.4f) + v * (size * 0.1f), w, w, c, c); EfStick(m, m + u * (size * 0.4f) - v * (size * 0.3f), w, w, c, c); } else if (k == 2) { EfStick(m - u * (size * 0.36f), m + u * (size * 0.36f), w, w, c, c); } else { EfStick(m + v * (size * 0.5f), m + u * (size * 0.36f) + v * (size * 0.15f), w, w, c, c); EfStick(m + v * (size * 0.5f), m - u * (size * 0.36f) + v * (size * 0.15f), w, w, c, c); }
    }
    void PcCircle(in PcAt s, float off, float r, float z, int runes, float late, float way, float punch, Rgba tone, ref int at, int lit) {
      float drawn = s.Down < 90f ? 1f - PkOut(s.Down / 0.14f) : PkOut((s.Up - late) / 0.17f), a = s.Aim + off, hot = Mathf.Max(PcHeat(a, r / s.R * 0.8f), s.White), size = r * (0.75f + 0.25f * drawn) * (1f + 0.12f * punch), turn = way * (pkNow * 0.8f + 2.4f * (1f - drawn)); if (drawn <= 0.02f) { at += runes; return; }
      Vector3 n = PcOut(a, 0.16f).normalized, m = PkAt(s.C, a, s.R - (off == 0f ? 0f : 2f), z); PcAxes(n, out var x, out var y); Rgba line = tone.Mix(Rgba.White, 0.25f + 0.7f * hot), dim = new Rgba(0.26f, 0.2f, 0.42f);
      EfSolidAt(PkXY(m)); const int K = 24; for (int i = 0; i < K; i++) { float b0 = i * MathX.Tau / K, b1 = (i + 1) * MathX.Tau / K; PkTri(m, m + x * (Mathf.Cos(b0) * size) + y * (Mathf.Sin(b0) * size), m + x * (Mathf.Cos(b1) * size) + y * (Mathf.Sin(b1) * size), tone.WithAlpha((0.1f + 0.5f * hot) * drawn), tone.Mix(PkDeep, 0.3f).WithAlpha((0.36f + 0.4f * hot) * drawn), tone.Mix(PkDeep, 0.3f).WithAlpha((0.36f + 0.4f * hot) * drawn)); } EfSolidDone();
      PkHoop(m, n, size, 2.6f + 1.4f * hot, line, turn, drawn, 34); PkHoop(m, n, size * 0.7f, 1.5f + hot, line, -turn, drawn, 26); if (drawn > 0.6f) { PcStar(m, n, size * 0.68f, 3, turn * 1.4f, 1.5f + 0.8f * hot, line); PcStar(m, n, size * 0.68f, 3, turn * 1.4f + MathX.Pi, 1.5f + 0.8f * hot, line); PkHoop(m, n, size * 0.2f, 1.5f, PcGold, 0f, 1f, 12); }
      for (int i = 0; i < runes; i++) { bool on = PcOrder(at++, lit); if ((float)i / runes > drawn) continue; float b = turn * 0.6f + i * MathX.Tau / runes; Vector3 q = m + (x * Mathf.Cos(b) + y * Mathf.Sin(b)) * (size * 0.85f); PcGlyph(q, x, y, i * 3 + (int)(off * 10f) + 50, b - MathX.Pi / 2f, size * 0.24f, on ? 1.5f + 0.6f * hot : 1f, on ? PcGold.Mix(Rgba.White, 0.25f + 0.7f * hot) : dim); }
    }
    static bool PcOrder(int i, int lit) => i < lit;  // (the big circle's go last)

    // --- The body: one pose a class, held still for as long as the shield is up --------------------------------------------------------
    struct PcPose { public float X, Y, Z, Twist, Lean, Crouch; }
    static PcPose PcPoseOf(Kit k) {
      switch (k) {
        case Kit.Soldier: return new PcPose { X = 19f, Y = -5f, Z = 30f, Twist = 22f, Lean = 15f, Crouch = 7f };        // shoulder in behind the plates
        case Kit.Elementalist: return new PcPose { X = 22f, Y = -4f, Z = 37f, Twist = 26f, Lean = 2f, Crouch = 3f };     // an open palm holding it up
        case Kit.Summoner: return new PcPose { X = 21f, Y = -9f, Z = 41f, Twist = 10f, Lean = 12f, Crouch = 5f };       // a hand on the beast's brow
        case Kit.Knight: return new PcPose { X = 20f, Y = -2f, Z = 27f, Twist = 34f, Lean = 17f, Crouch = 8f };         // the shoulder driven in
        case Kit.Ninja: return new PcPose { X = 15f, Y = -1f, Z = 23f, Twist = 40f, Lean = 7f, Crouch = 9f };           // low, side on, the fan's hub in the hand
        case Kit.Hemomancer: return new PcPose { X = 17f, Y = -11f, Z = 43f, Twist = 6f, Lean = -7f, Crouch = 1f };     // the hand it hangs from, up
        case Kit.Engineer: return new PcPose { X = 22f, Y = -5f, Z = 30f, Twist = 18f, Lean = 11f, Crouch = 5f };       // a fist at the projector
        default: return new PcPose { X = 23f, Y = -2f, Z = 32f, Twist = 30f, Lean = -2f, Crouch = 1f };                  // an arm out at the circle's middle
      }
    }
    /// How far into the pose, 0-1 (it doesn't move for a shot).
    static float PcHold() { float dt = Mathf.Clamp(pkNow - pkOnAt, 0f, 0.05f); pkOnAt = pkNow; pkOn = Mathf.MoveTowards(pkOn, pkIsUp ? 1f : 0f, dt / (pkIsUp ? 0.1f : 0.18f)); return GlSmooth(pkOn); }
    bool PcBody(Player p, CgBody b) {
      if (!PcIs(pkLook)) return false; float k = PcHold(); var q = PcPoseOf(p.Kit); if (k <= 0f) return false;
      Array.Clear(b.Now, 0, KtN); b.Now[KtLeft] = q.X; b.Now[KtLeft + 1] = q.Y; b.Now[KtLeft + 2] = q.Z; b.Now[KtGrip] = k; b.Now[KtTwist] = q.Twist * k; b.Now[KtLean] = q.Lean * k; b.Now[KtCrouch] = q.Crouch * k; return b.On = true;
    }
    /// The Summoner's own engine (SummonerMoves.cs).
    void PcSummonerBody(Player p, float[] v) {
      if (pkLook != "summoner" || p.Id != game.MyId || PwLone) return; float k = PcHold(); if (k <= 0f) return; var q = PcPoseOf(p.Kit);
      v[KtLeft] = Mathf.Lerp(v[KtLeft], q.X, k); v[KtLeft + 1] = Mathf.Lerp(v[KtLeft + 1], q.Y, k); v[KtLeft + 2] = Mathf.Lerp(v[KtLeft + 2], q.Z, k); v[KtGrip] = Mathf.Lerp(v[KtGrip], 0f, k); v[KtTwist] = Mathf.Lerp(v[KtTwist], q.Twist, k); v[KtLean] = Mathf.Lerp(v[KtLean], q.Lean, k); v[KtCrouch] = Mathf.Lerp(v[KtCrouch], q.Crouch, k);
    }
    /// The Soldier's (SoldierPose3D.cs): a move that stays at its held key while the shield is up.
    static SdMove pcSoldier; static float pcSoldierOff = 9f;
    void PcSoldierBody(Player p, SdBody b) {
      if (pkLook != "soldier" || p.Id != game.MyId || PwLone) return; if (pcSoldier == null) { var q = PcPoseOf(Kit.Soldier); Func<float, SdKey> up = t => Sk(t, q.Twist * Mathf.Deg2Rad, q.Lean * Mathf.Deg2Rad, q.Crouch, 0f, q.X, q.Y, q.Z, -1f, 0f); pcSoldier = new SdMove { Keys = new[] { Sk(0f, 0f, 0f, 0f, 0f, 12f, -6f, 24f, -1f, 0f), up(0.11f), up(0.6f), Sk(0.8f, 0f, 0f, 0f, 0f, 12f, -6f, 24f, -1f, 0f) } }; }
      if (pkIsUp) { b.Move = pcSoldier; b.Call = false; b.ActAt = KtClock - Mathf.Min(0.4f, PkSince(pkUpAt)); pcSoldierOff = KtClock; } else if (KtClock - pcSoldierOff < 0.2f) { b.Move = pcSoldier; b.ActAt = KtClock - 0.6f - (KtClock - pcSoldierOff); }
    }
  }
}
