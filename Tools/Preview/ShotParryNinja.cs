using System; using System.Collections.Generic; using Arena; using UnityEngine;
// MOCKUPS: four more parry shields for the Ninja (the War Fan was turned down), in the 3D view, on the game's own class shields (Game/ParryShields.cs); ShotParryMock.cs plays them, parrymock.sh runs it.
//   tatami (Tatami Flip), ink (Ink Stroke), blades (Blade Fence), seals (Paper Seals), warfan
namespace Arena {
  public partial class ArenaApp {
    static string pnLook;  // which; null: the game's own
    static bool PnIs(string look) => look == "warfan" || look == "tatami" || look == "ink" || look == "blades" || look == "seals";
    static readonly Rgba PnStraw = new Rgba(0.8f, 0.76f, 0.46f), PnMoss = new Rgba(0.12f, 0.26f, 0.2f), PnInk = new Rgba(0.05f, 0.04f, 0.1f), PnRed = new Rgba(0.95f, 0.18f, 0.16f), PnPaper = new Rgba(0.98f, 0.94f, 0.82f), PnOrange = new Rgba(1f, 0.56f, 0.18f);

    static Rgba PnSpark() => pnLook == "tatami" ? PnStraw : pnLook == "ink" ? CshStorm : pnLook == "blades" ? Rgba.White : pnLook == "seals" ? PnRed : CshGold;
    void PnShield(in CshAt s) { switch (pnLook) { case "tatami": PnTatami(s); break; case "ink": PnInkStroke(s); break; case "blades": PnBlades(s); break; case "seals": PnSeals(s); break; default: PnWarFan(s); break; } }

    // --- War Fan (turned down). Pleated black leaves swept open, a red sun on them, gold ribs; the spent leaves are torn. ---
    void PnWarFan(in CshAt s) {
      int n = Mathf.Max(8, Mathf.RoundToInt(s.Half * 2f / 0.17f)); Rgba ink = new Rgba(0.09f, 0.08f, 0.16f), ink2 = new Rgba(0.2f, 0.17f, 0.32f), red = new Rgba(0.93f, 0.16f, 0.18f), gold = CshWorn(s, CshGold); V2 c = s.C; float snap = s.Perfect < 0.32f ? Mathf.Sin(Mathf.Clamp01(s.Perfect / 0.32f) * MathX.Pi) : 0f;
      if (s.Broke < 90f) { float g = s.Broke / 0.62f; for (int i = 0; i < n; i++) CshPiece(s, s.Aim - s.Half + 2f * s.Half * (i + 0.5f) / n, 28f, 3.2f, 8f, i % 3 == 0 ? red : ink2, CshGold, i * 3, g); CshRail(s, CshGold); return; }
      float open = s.Down < 90f ? 1f - CshOut(s.Down / 0.13f) : CshOut(s.Up / 0.16f), wide = s.Half * (1f + 0.3f * snap), R = s.R + 7f + 11f * snap, from = s.Aim - wide, r0 = 12f; if (open <= 0.03f) return;
      Func<float, float, float, Vector3> at = (u, r, fold) => CshOn(c, from + 2f * wide * open * u, r, 17f + 8f * (r - r0) / (R - r0) + fold);
      for (int i = 0; i < n; i++) {
        float u0 = (float)i / n, u1 = (i + 1f) / n, a = s.Aim - s.Half + 2f * s.Half * (i + 0.5f) / n, hot = Mathf.Max(Mathf.Max(CshHeat(s, a, 0.17f), s.White), s.Down > 90f && s.Up < 0.22f ? 0.7f * (1f - s.Up / 0.22f) : 0f), e0 = i % 2 == 0 ? 0f : 3f, e1 = 3f - e0; bool on = CshWhole(i, n, s.Hp); Rgba lo = (i % 2 == 0 ? ink : ink2).Mix(Rgba.White, 0.8f * hot).WithAlpha(0.95f), hi = (i % 2 == 0 ? ink2 : ink2.Mix(CshStorm, 0.25f)).Mix(Rgba.White, 0.85f * hot).WithAlpha(0.95f);
        float reach = on ? R : Mathf.Lerp(r0, R, 0.42f + 0.16f * CshHash(i)), reach2 = on ? R : Mathf.Lerp(r0, R, 0.4f + 0.18f * CshHash(i + 4)); EfSolidAt(CshXY(at((u0 + u1) * 0.5f, (r0 + R) * 0.5f, 0f))); CshQuad(at(u0, 17f, e0 * 0.4f), at(u1, 17f, e1 * 0.4f), at(u1, reach2, e1), at(u0, reach, e0), lo, hi);
        if (on) { float sun0 = R - 9f, sun1 = R - 27f; Func<float, float> half = u => { float d = MathX.WrapPi(from + 2f * wide * open * u - s_Aim(s, open, wide)) * (sun0 + sun1) * 0.5f; return Mathf.Sqrt(Mathf.Max(0f, 81f - d * d)); }; float h0 = half(u0), h1 = half(u1), m = (sun0 + sun1) * 0.5f; if (h0 + h1 > 0.5f) { Rgba sun = red.Mix(Rgba.White, 0.7f * hot); CshQuad(at(u0, m - h0, e0 * 0.7f + 0.5f), at(u1, m - h1, e1 * 0.7f + 0.5f), at(u1, m + h1, e1 * 0.8f + 0.5f), at(u0, m + h0, e0 * 0.8f + 0.5f), sun, sun.Mix(CshFire, 0.3f)); } } EfSolidDone();
        if (on) { Rgba t = gold.Mix(Rgba.White, 0.25f + 0.7f * hot); EfStick(at(u0, R, e0), at(u1, R, e1), 2.6f, 2.6f, t, t); }
      }
      for (int i = 0; i <= n; i++) { bool end = i == 0 || i == n; if (!end && i % 2 != 0) continue; Rgba t = gold.Mix(Rgba.White, 0.15f); EfStick(at((float)i / n, r0, 0f), at((float)i / n, R + (end ? 2f : 0f), i % 2 == 0 ? 0.4f : 3.4f), end ? 3.4f : 1.5f, end ? 2.6f : 1.1f, t, t); }
      if (s.Perfect < 0.34f) { float g = s.Perfect / 0.34f, e = CshOut(s.Perfect / 0.17f); EfSweep(c, R - 8f, R + 30f + 12f * g, s.Aim - 1.8f, s.Aim - 1.8f + 3.6f * e, 24f, 32f, red.WithAlpha(0.7f * (1f - g)), Rgba.White.WithAlpha(1f - g), 7f, 30); for (int i = 0; i < 12; i++) { float a = s.Aim + 1.5f * (CshHash(i) - 0.5f) * 2f; EfShard(CshOn(c, a, R + 46f * CshHash(i + 3) * CshOut(g), 26f + 18f * CshHash(i + 6)), 4.4f * (1f - g), i + 6f * g, i % 2 == 0 ? red : CshGold); } }
    }
    static float s_Aim(in CshAt s, float open, float wide) => s.Aim - wide + wide * open;  // (the middle of what's open so far)

    // --- Tatami Flip: floor mats kicked up on edge. Worn: they tear down from the top, the ends first. Perfect: they slam forward. ---
    void PnTatami(in CshAt s) {
      int n = Mathf.Max(3, Mathf.RoundToInt(s.Half * 2f / 0.6f)); const int J = 5; float w = s.Half * 2f / n; Vector3 up = new Vector3(0f, 0f, 1f);
      if (s.Broke < 90f) { float g = s.Broke / 0.66f; for (int i = 0; i < n * 3; i++) CshPiece(s, s.Aim - s.Half + 2f * s.Half * (i + 0.5f) / (n * 3), 10f + 10f * (i % 3), 5.5f, 7f, PnStraw.Mix(PnMoss, 0.15f * (i % 3)), i % 3 == 1 ? PnStraw : PnMoss, i * 5, g); if (g < 1f) for (int i = 0; i < 26; i++) { float a = s.Aim - s.Half + 2f * s.Half * CshHash(i + 90), t = s.Broke; Vector3 m = CshOn(s.C, a, s.R + 46f * CshHash(i + 7) * CshOut(g), 12f + 20f * CshHash(i) + 70f * CshHash(i + 3) * t - 230f * t * t), d = new Vector3(Mathf.Cos(i + t * 9f), Mathf.Sin(i + t * 9f), Mathf.Sin(i * 2f + t * 7f)); EfStick(m - d * 3.5f, m + d * 3.5f, 1.2f * (1f - g), 0.6f, PnStraw, PnStraw.WithAlpha(1f - g)); } CshRail(s, PnStraw); return; }
      float slam = CshPunch(s, 0.3f);
      for (int i = 0; i < n; i++) {
        float a = s.Aim - s.Half + w * (i + 0.5f), mid = Mathf.Abs(i - (n - 1) * 0.5f), k = CshGrow(s, 0.03f * mid, 0.15f); if (k <= 0.03f) continue; float th = k * MathX.Pi / 2f, r = s.R - 1f + 15f * slam, hw = Mathf.Tan(w * 0.5f) * (s.R + 1f) - 0.6f, H = 37f;
        Vector3 o = CshAhead(a), sd = CshSide(a), rise = o * (Mathf.Cos(th) + 0.1f) + up * Mathf.Sin(th), face = o * Mathf.Sin(th) - up * Mathf.Cos(th), foot = CshOn(s.C, a, r, 0.6f); float thick = 1.7f;
        for (int j = 0; j < J; j++) {
          float x0 = PnMat(j, J) * hw, x1 = PnMat(j + 1, J) * hw; bool on = CshWhole(i * J + j, n * J, s.Hp); float hot = Mathf.Max(CshHeat(s, a + (x0 + x1) * 0.5f / s.R, 0.2f), s.White), h0 = on ? H : H * (0.3f + 0.22f * CshHash(i * 9 + j)), h1 = on ? H : H * (0.3f + 0.22f * CshHash(i * 9 + j + 1)); bool hem = j == 0 || j == J - 1;
          Rgba col = CshWorn(s, hem ? PnMoss : PnStraw), lo = col.Mix(PnInk, 0.28f).Mix(Rgba.White, 0.7f * hot), hi = CshBright(col, 1.12f).Mix(Rgba.White, 0.75f * hot);
          EfSolidAt(CshXY(foot)); foreach (float f in new[] { -thick, thick }) CshQuad(foot + sd * x0 + face * f, foot + sd * x1 + face * f, foot + sd * x1 + rise * h1 + face * f, foot + sd * x0 + rise * h0 + face * f, lo, hi);
          CshQuad(foot + sd * x0 + rise * h0 - face * thick, foot + sd * x1 + rise * h1 - face * thick, foot + sd * x1 + rise * h1 + face * thick, foot + sd * x0 + rise * h0 + face * thick, hi.Mix(Rgba.White, 0.25f), hi.Mix(Rgba.White, 0.25f)); if (j == 0) CshQuad(foot + sd * x0 - face * thick, foot + sd * x0 + face * thick, foot + sd * x0 + rise * h0 + face * thick, foot + sd * x0 + rise * h0 - face * thick, lo, hi); if (j == J - 1) CshQuad(foot + sd * x1 - face * thick, foot + sd * x1 + face * thick, foot + sd * x1 + rise * h1 + face * thick, foot + sd * x1 + rise * h1 - face * thick, lo, hi); EfSolidDone();
          foreach (float f in new[] { -thick - 0.4f, thick + 0.4f }) {
            if (!hem) for (int q = 1; q < 9; q++) { float z = H * q / 9f; if (z > Mathf.Min(h0, h1) - 1f) break; Rgba c = PnStraw.Mix(new Rgba(0.5f, 0.42f, 0.16f), 0.65f).Mix(Rgba.White, 0.7f * hot); EfStick(foot + sd * x0 + rise * z + face * f, foot + sd * x1 + rise * z + face * f, 0.7f, 0.7f, c, c); }  // the weave
            else for (int q = 0; q < 4; q++) { float z = H * (q + 0.6f) / 4f; if (z > Mathf.Min(h0, h1) - 3f) break; Vector3 m = foot + sd * ((x0 + x1) * 0.5f) + rise * z + face * f; EfStick(m - rise * 1.1f, m + rise * 1.1f, 1.3f, 1.3f, CshGold.Mix(Rgba.White, 0.6f * hot), CshGold); }  // the cloth hem's crests
          }
          if (!on) for (int q = 0; q < 3; q++) { Vector3 b = foot + sd * Mathf.Lerp(x0, x1, 0.2f + 0.3f * q) + rise * Mathf.Lerp(h0, h1, 0.2f + 0.3f * q); EfStick(b, b + rise * (3f + 4f * CshHash(q + j * 3 + i)) + sd * (3f * (CshHash(q + j) - 0.5f)), 1.1f, 0.4f, PnStraw, PnStraw); }  // loose straw where it tore
        }
      }
      if (s.Down > 90f && s.Up < 0.4f || s.Perfect < 0.4f) { float g = Mathf.Min(s.Up, s.Perfect) / 0.4f; EfZone(s.C); for (int i = 0; i < 9; i++) { float a = s.Aim - s.Half * 1.05f + 2.1f * s.Half * (i + 0.5f) / 9f; EfBall(s.C + V2.FromAngle(a) * (s.R + 6f + 24f * CshOut(g) * (0.6f + 0.6f * CshHash(i))), 3f + 5f * g, (4f + 4f * CshHash(i + 5)) * (1f - g), new Rgba(0.76f, 0.7f, 0.56f, 0.5f * (1f - g)), 8); } EfEnd(); }  // dust
      if (s.Perfect < 0.4f) { CshRing(s, 56f, 22f, PnStraw); CshRing(s, 38f, 13f, Rgba.White, 0.24f); }
    }

    static float PnMat(int j, int n) => j <= 0 ? -1f : j >= n ? 1f : -0.8f + 1.6f * (j - 1f) / (n - 2f);  // (the first and last strip are the hem)

    // --- Ink Stroke: one wet brush stroke painted across the air. Worn: it dries to bristle lines from the ends in. Perfect: a second stroke cuts out. ---
    void PnInkStroke(in CshAt s) {
      const int K = 34; Rgba glow = CshWorn(s, CshStorm);
      if (s.Broke < 90f) {
        float g = s.Broke / 0.6f; if (g < 1f) for (int i = 0; i < 34; i++) { float a = s.Aim - s.Half + 2f * s.Half * CshHash(i), t = s.Broke; Vector3 m = CshOn(s.C, a, s.R + 44f * CshHash(i + 9) * CshOut(g), 12f + 26f * CshHash(i + 40) + 50f * CshHash(i + 7) * t - 250f * t * t); if (m.z > 1f) { EfStick(m, m + CshAhead(a, 0.6f) * (3f + 6f * CshHash(i + 2)), 4.6f * (1f - 0.5f * g), 1f, PnInk, CshStorm.Mix(PnInk, 0.5f)); } }
        EfZone(s.C); EfDown(); float dry = Mathf.Clamp01(s.Broke / 0.2f) * (1f - Mathf.Clamp01((s.Broke - 0.9f) / 1.2f)); for (int i = 0; i < 12; i++) Circle(s.C + V2.FromAngle(s.Aim - s.Half + 2f * s.Half * CshHash(i + 3)) * (s.R + 34f * CshHash(i + 20)), 2f + 5f * CshHash(i + 6), PnInk.WithAlpha(0.8f * dry), 12); EfEnd(); CshRail(s, CshStorm); return;
      }
      float drawn = s.Down < 90f ? 1f : CshOut(s.Up / 0.18f), al = s.Down < 90f ? 1f - CshOut(s.Down / 0.14f) : 1f, punch = CshPunch(s, 0.3f); if (al <= 0.02f) return; var cs = s;
      Func<float, float, Vector3> at = (u, v) => CshOn(cs.C, cs.Aim + cs.Half * 1.04f * (2f * u - 1f), cs.R + 2f * Mathf.Sin(u * 5f + 0.6f) + 9f * punch, 20f + 7f * (u - 0.5f) + 3f * Mathf.Sin(u * 4.4f) + v * PnFat(u));
      const int M = 13; for (int j = 0; j < M; j++) {  // the bristles: each its own lane across the stroke
        float v0 = -1f + 2f * j / M, v1 = -1f + 2f * (j + 1f) / M, start = 0.07f * CshHash(j + 2), stop = 1f - 0.3f * CshHash(j * 3 + 1) * (j % 2 == 0 ? 1f : 0.45f), split = 0.62f + 0.3f * CshHash(j + 31); bool dryLane = j % 3 == 1;
        for (int i = 0; i < K; i++) {
          float u0 = (float)i / K, u1 = (i + 1f) / K, um = (u0 + u1) * 0.5f; if (um < start || um > stop || um > drawn) continue; bool on = CshWhole(i, K, s.Hp); if (!on && !dryLane) continue;
          float a = s.Aim + s.Half * (2f * um - 1f), hot = Mathf.Max(Mathf.Max(CshHeat(s, a, 0.18f), s.White), s.Down > 90f ? 0.8f * Mathf.Clamp01(1f - (drawn - um) / 0.16f) * (drawn < 1f ? 1f : 0f) : 0f), wet = 0.5f + 0.5f * Mathf.Sin(u0 * 26f + j * 1.9f - s.Now * 3f), thin = on ? 0.075f * Mathf.Clamp01((um - split) / 0.2f) : 0.05f, g0 = v0 + thin * 0.6f, g1 = v1 - thin;
          Rgba ink = PnInk.Mix(new Rgba(0.2f, 0.13f, 0.4f), 0.05f + 0.3f * wet * wet * (j % 2)).Mix(CshRune, 0.75f * hot).Mix(Rgba.White, 0.5f * hot).WithAlpha((on ? 0.97f : 0.6f) * al);
          EfSolidAt(CshXY(at(um, 0f))); CshQuad(at(u0, g0), at(u1, g0), at(u1, g1), at(u0, g1), ink, ink); EfSolidDone();
        }
      }
      for (int i = 0; i < K; i++) { float u0 = (float)i / K, u1 = (i + 1f) / K; if (u1 > drawn) break; bool on = CshWhole(i, K, s.Hp); if (!on || u0 > 0.8f) continue; float hot = Mathf.Max(CshHeat(s, s.Aim + s.Half * (2f * u0 - 1f), 0.18f), s.White); foreach (float v in new[] { -1.02f, 1.02f }) { Rgba c = glow.Mix(Rgba.White, 0.3f + 0.6f * hot).WithAlpha((v > 0f ? 0.9f : 0.4f) * al); float lw = (v > 0f ? 1.3f : 0.8f) + hot; EfStick(at(u0, v), at(u1, v), lw, lw, c, c); } }  // the wet edge catches the light
      for (int i = 0; i < 7; i++) { float u = 0.08f + 0.84f * CshHash(i + 60), t = MathX.Fmod(s.Now * 0.8f + CshHash(i), 1f); if (u > drawn || !CshWhole((int)(u * K), K, s.Hp)) continue; Vector3 e = at(u, -1f); float z = e.z - 20f * t * t; if (z > 1f) EfStick(new Vector3(e.x, e.y, z), new Vector3(e.x, e.y, z + 4f * (1f - t) + 1f), 2.4f, 0.6f, PnInk.WithAlpha(al), PnInk.Mix(CshStorm, 0.5f).WithAlpha(al)); }  // drips
      if (drawn > 0.9f) {  // the painter's red seal, stamped at the end of it
        Vector3 m = at(0.86f, 0f) + CshAhead(s.Aim + s.Half * 0.72f) * 1.4f, sd = CshSide(s.Aim + s.Half * 0.72f), up = new Vector3(0f, 0f, 1f); foreach (float f in new[] { 0f, -2.8f }) { Vector3 q = m + CshAhead(s.Aim + s.Half * 0.72f) * f; EfSolidAt(CshXY(q)); CshQuad(q - sd * 3f - up * 3f, q + sd * 3f - up * 3f, q + sd * 3f + up * 3f, q - sd * 3f + up * 3f, PnRed.WithAlpha(al), PnRed.Mix(PnOrange, 0.3f).WithAlpha(al)); EfSolidDone(); Vector3 e = CshAhead(s.Aim + s.Half * 0.72f) * (f == 0f ? 0.5f : -0.5f); EfStick(q + e - up * 1.9f, q + e + up * 1.9f, 0.8f, 0.8f, PnPaper, PnPaper); EfStick(q + e - sd * 1.9f + up, q + e + sd * 1.9f + up, 0.8f, 0.8f, PnPaper, PnPaper); EfStick(q + e - sd * 1.5f - up * 1.2f, q + e + sd * 1.5f - up * 1.2f, 0.8f, 0.8f, PnPaper, PnPaper); }
      }
      if (s.Perfect < 0.4f) { float g = s.Perfect / 0.4f, e = CshOut(s.Perfect / 0.15f), f = 1f - g; EfSweep(s.C, s.R + 22f + 16f * g, s.R + 48f + 18f * g, s.Aim - 1.5f + 0.7f * g, s.Aim - 1.5f + 3f * e, 10f, 40f, PnInk.WithAlpha(0.95f * f), CshStorm.Mix(Rgba.White, 0.5f).WithAlpha(f), 9f * f + 1f, 32); for (int i = 0; i < 14; i++) { float a = s.Aim + 1.4f * (2f * CshHash(i) - 1f); Vector3 m = CshOn(s.C, a, s.R + 22f + 52f * CshHash(i + 3) * CshOut(g), 16f + 24f * CshHash(i + 6) - 14f * g * g); EfStick(m, m + CshAhead(a) * (7f * f), 4f * f, 0.8f, PnInk, PnInk.Mix(CshStorm, 0.6f)); } }
    }
    static float PnFat(float u) => 13.5f * (0.55f + 0.45f * Mathf.Sin(Mathf.Clamp01(u * 1.15f + 0.12f) * MathX.Pi)) * (0.9f + 0.1f * Mathf.Sin(u * 21f));

    // --- Blade Fence: katanas dropped point down, crossing each other. Worn: they snap to stumps from the ends in. Perfect: every blade flashes and a cross cut goes out. ---
    void PnBlades(in CshAt s) {
      int n = Mathf.Max(8, Mathf.RoundToInt(s.Half * 2f / 0.24f)); n += n % 2; Rgba steel = new Rgba(0.76f, 0.82f, 0.9f), back = new Rgba(0.34f, 0.38f, 0.48f), wrap = new Rgba(0.2f, 0.13f, 0.32f);
      if (s.Broke < 90f) { float g = s.Broke / 0.66f; if (g < 1f) for (int i = 0; i < n * 2; i++) { float a = s.Aim - s.Half + 2f * s.Half * (i + 0.5f) / (n * 2), t = s.Broke, tn = t * (7f + 8f * CshHash(i)) + i; Vector3 m = CshOn(s.C, a, s.R + 44f * CshHash(i + 5) * CshOut(g), 18f + 14f * (i % 2) + 70f * CshHash(i + 8) * t - 240f * t * t), d = CshSide(a) * Mathf.Cos(tn) + new Vector3(0f, 0f, Mathf.Sin(tn)); bool hilt = i % 2 == 1; EfStick(m - d * 8f, m + d * 8f, 3.6f, hilt ? 3.6f : 0.6f, (hilt ? wrap : steel).WithAlpha(1f - g * g), (hilt ? PnOrange : Rgba.White).WithAlpha(1f - g * g)); } CshRail(s, steel); return; }
      float hum = 0.5f + 0.5f * Mathf.Sin(s.Now * 5f), k0 = CshGrow(s, 0.06f), punch = CshPunch(s, 0.26f);
      EfShield(s.C, s.R - 1f, s.Aim - s.Half, s.Half * 2f, 2f, 27f, CshWorn(s, PnOrange).WithAlpha((0.1f + 0.05f * hum + 0.4f * s.White) * Mathf.Clamp01(k0)), PnOrange.WithAlpha(0f), 0.4f, 16);
      for (int i = 0; i < n; i++) {
        float side = i % 2 == 0 ? 1f : -1f, mid = Mathf.Abs(i - (n - 1) * 0.5f), a = s.Aim - s.Half + 2f * s.Half * (i + 0.5f) / n, late = 0.012f * mid + (i % 2) * 0.03f, fall = s.Down < 90f ? 1f - CshOut(s.Down / 0.14f) : Mathf.Clamp01((s.Up - late) / 0.1f); if (fall <= 0.02f) continue; bool on = CshWhole(i, n, s.Hp);
        float hot = Mathf.Max(Mathf.Max(CshHeat(s, a, 0.17f), s.White), s.Down > 90f ? Mathf.Clamp01(1f - (s.Up - late - 0.1f) / 0.12f) * (fall >= 1f ? 0.8f : 0f) : 0f), lift = s.Down < 90f ? 0f : 34f * (1f - fall) * (1f - fall), al = Mathf.Clamp01(fall * 2f), r = s.R + side * 1.6f + 8f * punch, lean = 0.42f * side;
        Vector3 foot = CshOn(s.C, a - lean * 0.55f, r, 0.5f + lift), top = CshOn(s.C, a + lean * 0.55f, r + 2f, 43f * (s.Down < 90f ? fall : 1f) + lift), d = (top - foot).normalized, x = Vector3.Cross(d, CshAhead(a)).normalized; float len = (top - foot).magnitude, guard = len * 0.7f, cut = on ? guard : len * (0.22f + 0.14f * CshHash(i));
        Rgba b0 = back.Mix(Rgba.White, 0.8f * hot).WithAlpha(al), b1 = steel.Mix(Rgba.White, 0.8f * hot).WithAlpha(al), edge = Rgba.White.WithAlpha(al); EfSolidAt(CshXY(foot));
        const int Q = 5; for (int q = 0; q < Q; q++) { float f0 = q / (float)Q, f1 = (q + 1f) / Q; Func<float, Vector3> mid_ = f => foot + d * (cut * f) + x * (side * 2.2f * f * (1f - f) * 2f); float h0 = q == 0 ? 0.5f : 2.3f, h1 = 2.3f; CshQuad(mid_(f0) - x * h0, mid_(f0), mid_(f1), mid_(f1) - x * h1, b0, b0); CshQuad(mid_(f0), mid_(f0) + x * h0, mid_(f1) + x * h1, mid_(f1), b1, b1); }  // a curved blade: dull back, bright belly
        EfSolidDone(); EfStick(foot + x * 1.8f, foot + d * cut + x * 2.4f, 0.9f + hot, 0.9f + hot, edge, edge);
        if (!on) { EfStick(foot + d * cut - x * 2f, foot + d * (cut + 3f) + x * 1.5f, 1.4f, 0.4f, b1, edge); continue; }
        Vector3 g0 = foot + d * guard; EfStick(g0 - x * 4f, g0 + x * 4f, 2.6f, 2.6f, CshGold.WithAlpha(al), CshGold.WithAlpha(al)); EfStick(g0, top, 3.1f, 2.8f, wrap.WithAlpha(al), wrap.WithAlpha(al)); for (int q = 1; q < 4; q++) { Vector3 m = g0 + (top - g0) * (q / 4f); EfStick(m - x * 1.9f - d, m + x * 1.9f + d, 1.3f, 1.3f, PnOrange.Mix(Rgba.White, 0.5f * hot).WithAlpha(al), PnOrange.WithAlpha(al)); } EfBall(CshXY(top), top.z, 1.7f, CshGold.WithAlpha(al), 8);
      }
      if (s.Perfect < 0.4f) { float g = s.Perfect / 0.4f, f = 1f - g; Vector3 m = CshOn(s.C, s.Aim, s.R + 10f + 58f * CshOut(g), 25f), sd = CshSide(s.Aim), up = new Vector3(0f, 0f, 1f); foreach (float q in new[] { -1f, 1f }) { Vector3 d = (sd * q + up * 0.62f) * (38f * (0.5f + 0.5f * CshOut(g * 3f))); EfStick(m, m + d, 7f * f, 0.4f, PnOrange.WithAlpha(0.8f * f), PnOrange.WithAlpha(0f)); EfStick(m, m - d, 7f * f, 0.4f, PnOrange.WithAlpha(0.8f * f), PnOrange.WithAlpha(0f)); EfStick(m, m + d * 0.95f, 3f * f, 0.2f, Rgba.White.WithAlpha(f), Rgba.White.WithAlpha(0f)); EfStick(m, m - d * 0.95f, 3f * f, 0.2f, Rgba.White.WithAlpha(f), Rgba.White.WithAlpha(0f)); } CshRing(s, 48f, 16f, Rgba.White.Mix(PnOrange, 0.3f)); }
    }

    // --- Paper Seals: talismans on a red thread, a thin ward between them. Worn: they burn to ash from the ends in. Perfect: all flare, and a seal goes out. ---
    void PnTag(Vector3 m, Vector3 x, Vector3 y, Vector3 n, float w, float h, int seed, float hot, float al, float burnt) {
      Rgba paper = PnPaper.Mix(new Rgba(0.16f, 0.1f, 0.08f), burnt).Mix(Rgba.White, 0.6f * hot), low = PnPaper.Mix(PnOrange, 0.18f).Mix(new Rgba(0.1f, 0.06f, 0.05f), burnt).Mix(Rgba.White, 0.6f * hot), red = PnRed.Mix(PnOrange, 0.5f * hot).Mix(PnInk, 0.7f * burnt).WithAlpha(al); paper = paper.WithAlpha(al); low = low.WithAlpha(al); h *= 1f - 0.45f * burnt; Vector3 bend = n * (1.6f + 0.6f * Mathf.Sin(KtClock * 4f + seed));
      Vector3 a = m - x * w - y * h + bend, b = m + x * w - y * h + bend, c = m + x * w, d = m - x * w, e = m + x * w + y * h, f = m - x * w + y * h; EfSolidAt(CshXY(m)); CshQuad(a, b, c, d, low, paper); CshQuad(d, c, e, f, paper, paper); EfSolidDone();
      foreach (float o in new[] { 0.5f, -0.5f }) { Vector3 q = n * o; EfStick(m + y * (h * 0.82f) - x * (w * 0.6f) + q, m + y * (h * 0.82f) + x * (w * 0.6f) + q, 1.2f, 1.2f, red, red); CshGlyph(m + y * (h * 0.38f) + q, x, y, seed * 3 + 1, 0f, h * 0.55f, 1.5f, red); CshGlyph(m - y * (h * 0.28f) + q + bend * 0.3f, x, y, seed * 5 + 2, 0f, h * 0.55f, 1.5f, red); EfStick(m - y * (h * 0.8f) - x * (w * 0.5f) + q + bend * 0.8f, m - y * (h * 0.8f) + x * (w * 0.5f) + q + bend * 0.8f, 1f, 1f, red, red); }
      if (burnt > 0f) EfStick(a, b, 1.6f, 1.6f, PnOrange.WithAlpha(0.8f * al), PnOrange.WithAlpha(0.8f * al));
    }
    void PnSeals(in CshAt s) {
      int n = Mathf.Max(5, Mathf.RoundToInt(s.Half * 2f / 0.27f)) | 1; Vector3 up = new Vector3(0f, 0f, 1f); Rgba ward = CshWorn(s, PnRed);
      if (s.Broke < 90f) { float g = s.Broke / 0.7f; if (g < 1f) for (int i = 0; i < n * 2; i++) { float a = s.Aim - s.Half + 2f * s.Half * (i + 0.5f) / (n * 2), t = s.Broke, tn = t * 7f * (CshHash(i + 2) - 0.5f) + i; Vector3 m = CshOn(s.C, a, s.R + 40f * CshHash(i + 5) * CshOut(g), 24f + 34f * CshHash(i) * t - 90f * t * t), x = CshSide(a) * Mathf.Cos(tn) + CshAhead(a) * Mathf.Sin(tn); PnTag(m, x, (up + CshAhead(a) * Mathf.Sin(tn * 1.7f)).normalized, Vector3.Cross(x, up), 3.6f * (1f - g), 8f * (1f - g), i, 0f, 1f - g * g, Mathf.Clamp01(g * 2f)); if (i % 2 == 0) EfFlame(CshXY(m), m.z - 4f, 4f * (1f - g), 12f * (1f - g), new Rgba(1f, 0.86f, 0.4f, 1f - g), PnRed.WithAlpha(1f - g), s.Now, i); } CshRail(s, PnRed); return; }
      float k = s.Down < 90f ? 1f - CshOut(s.Down / 0.14f) : CshOut(s.Up / 0.16f), punch = CshPunch(s, 0.3f); if (k <= 0.03f) return;
      EfShield(s.C, s.R - 1f, s.Aim - s.Half * k, s.Half * 2f * k, 3f, 40f, ward.WithAlpha((0.14f + 0.35f * s.White) * k), ward.WithAlpha(0.04f), 0.4f, 20);
      var cs = s; Func<float, float> bob = u => 1.6f * Mathf.Sin(s.Now * 2.4f + u * 6f); Vector3 pr = Vector3.zero, pl = pr; for (int i = 0; i <= 24; i++) { float u = -1f + i / 12f; Vector3 q = CshOn(s.C, s.Aim + s.Half * k * u, s.R, 38.5f + bob(u) - 2.4f * Mathf.Abs(Mathf.Sin(u * n * MathX.Pi / 2f)) ), l = CshOn(s.C, s.Aim + s.Half * k * u, s.R, 6f + bob(u + 0.4f)); Rgba c = ward.Mix(Rgba.White, 0.2f + 0.7f * s.White); if (i > 0) { EfStick(pr, q, 2f, 2f, c, c); EfStick(pl, l, 1.6f, 1.6f, c.WithAlpha(0.8f), c.WithAlpha(0.8f)); } pr = q; pl = l; }  // the thread
      for (int i = 0; i < n; i++) {
        float u = n == 1 ? 0f : -1f + 2f * (i + 0.5f) / n, a = s.Aim + s.Half * k * u; bool on = CshWhole(i, n, s.Hp); float hot = Mathf.Max(CshHeat(s, a, 0.18f), s.White), spin = s.Down > 90f ? (1f - CshOut(s.Up / 0.24f)) * 5f : 0f; Vector3 o = CshAhead(a), x = CshSide(a) * Mathf.Cos(spin) + o * Mathf.Sin(spin), m = CshOn(s.C, a, s.R + 1.5f + 10f * punch, 23f + bob(u) + (i % 2 == 0 ? 1.5f : -1.5f));
        PnTag(m, x, up, Vector3.Cross(x, up) * -1f, 4.3f, 13f, i, hot, Mathf.Clamp01(k * 1.5f), on ? 0f : 1f); if (!on) { float t = MathX.Fmod(s.Now * 0.9f + CshHash(i), 1f); EfBall(CshXY(m), m.z + 10f + 14f * t, 1.6f * (1f - t), PnOrange.WithAlpha(1f - t), 6); }
      }
      if (s.Perfect < 0.44f) { float g = s.Perfect / 0.44f, f = 1f - g; Vector3 w = CshAhead(s.Aim, 0.12f).normalized, m = CshOn(s.C, s.Aim, s.R + 8f + 60f * CshOut(g), 27f); float r = 18f + 8f * CshOut(g); Rgba c = PnRed.Mix(Rgba.White, 0.4f * f).WithAlpha(f); CshAxes(w, out var x, out var y); CshHoop(m, w, r, 5f * f + 0.4f, c, 0f, 1f, 28); for (int i = 0; i < 4; i++) { Vector3 p0 = m + (x * Mathf.Cos(i * MathX.Pi / 2f + 0.785f) + y * Mathf.Sin(i * MathX.Pi / 2f + 0.785f)) * (r * 0.92f), p1 = m + (x * Mathf.Cos((i + 1) * MathX.Pi / 2f + 0.785f) + y * Mathf.Sin((i + 1) * MathX.Pi / 2f + 0.785f)) * (r * 0.92f); EfStick(p0, p1, 3f * f + 0.3f, 3f * f + 0.3f, c, c); } CshGlyph(m, x, y, 1, 0f, r * 1.1f, 4f * f + 0.3f, c); CshGlyph(m + x * 3f, y, x, 4, 0f, r, 3.4f * f + 0.3f, c); for (int i = 0; i < n; i++) { float a = s.Aim + s.Half * (-1f + 2f * (i + 0.5f) / n); EfFlame(s.C + V2.FromAngle(a) * (s.R + 12f + 26f * CshOut(g)), 6f, 7f * f + 1f, 24f * f + 2f, new Rgba(1f, 0.86f, 0.4f, f), PnRed.WithAlpha(f), s.Now, i); } }
    }
  }
}
