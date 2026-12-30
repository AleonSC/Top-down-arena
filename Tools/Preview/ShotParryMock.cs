using System; using System.Collections.Generic; using System.Globalization; using System.IO; using System.Linq; using System.Reflection; using Arena; using UnityEngine;
// MOCKUPS of a new look for the parry shield (Core/Parry.cs, Game/ParryLook.cs) in the 3D view, drawn with the real 3D draw code and played through the real parry; parrymock.sh runs it.
//   PARRYMOCK=<look>[,<every>[,<from>,<to>]] (GPU=1 VIEW=3d): now (the game's), hex (Hex Ward), fan (War Fan), buckler (Buckler), deflect (Deflect). PMWHO=<WeaponId>, PMAIM=<deg>, PMZOOM, PMFRAMES=<n>,<n>,... (only those).
// One show for all: raised, four shots blocked, lowered, raised again just in time (a perfect parry), then worn through until it breaks; then (whole again)
// two bursts blocked, five shots at once from all round and four on nearly the same spot, and a perfect parry on five at once.
// Those the game doesn't have: parrymock.sh compiles copies of WorldRenderer.cs, WorldEffects.cs, SharedCasts.cs and ParryShields.cs that ask PkShield and PkBody first.
// A class's name (soldier, knight, ...): the game's own shield for it (Game/ParryShields.cs), in a shorter show; tatami, ink, blades, seals: more for the Ninja (ShotParryNinja.cs).
namespace Arena {
  public partial class ArenaApp {
    public static string pkLook;  // null: the game's own
    public static void PmLook(string look) { pkLook = look == "hex" || look == "fan" || look == "buckler" || look == "deflect" ? look : null; pnLook = PnIs(look) ? look : null; }
    public struct PkHit { public float At, Ang, Z; public bool Perfect, Lead, Extra; public int N, G; }  // G: the burst it came in (a lone shot is a burst of one); Lead: its first; Extra: far enough from the others to need a shield of its own (Buckler)
    public static readonly List<PkHit> pkHits = new List<PkHit>();
    public static float pkNow, pkUpAt = -9f, pkDownAt = -9f, pkBreakAt = -9f, pkHpWas = 1f, pkDisc, pkDiscWas; public static bool pkIsUp;
    static readonly Rgba PkIce = new Rgba(0.42f, 0.82f, 1f), PkDeep = new Rgba(0.1f, 0.34f, 0.72f), PkHot = new Rgba(0.86f, 0.97f, 1f), PkWarn = new Rgba(1f, 0.36f, 0.32f);
    static float PkH(int i) => Hash01(i * 7.3f + 1.7f);
    static float PkOut(float x) { x = 1f - Mathf.Clamp01(x); return 1f - x * x * x; }
    static float PkBack(float x) { x = Mathf.Clamp01(x) - 1f; return 1f + 2.7f * x * x * x + 1.7f * x * x; }  // (a little past, and back)
    static Vector3 PkAt(V2 c, float a, float r, float z) => new Vector3(c.X + Mathf.Cos(a) * r, c.Y + Mathf.Sin(a) * r, Mathf.Max(0.5f, z));
    static V2 PkXY(Vector3 v) => new V2(v.x, v.y);
    static float PkSince(float at) => pkNow - at;
    public static int pkCount; static int pkBurst; static float pkBurstAt = -9f;
    /// Shots that met the shield this frame (angles). Ones that land together (0.07 s; a whole perfect parry) are one burst.
    public static void PkNote(List<float> angs, float aim, bool perfect) {
      angs.Sort((x, y) => Math.Abs(MathX.WrapPi(x - aim - pkDisc)).CompareTo(Math.Abs(MathX.WrapPi(y - aim - pkDisc))));  // (the one the Buckler is at leads)
      foreach (float a in angs) {
        bool with = pkHits.Count > 0 && pkHits[pkHits.Count - 1].Perfect == perfect && pkNow - pkBurstAt < (perfect ? 0.35f : 0.07f); if (!with) { pkBurst++; pkBurstAt = pkNow; }
        bool extra = with; if (with) foreach (var h in pkHits) if (h.G == pkBurst && (h.Lead || h.Extra) && Math.Abs(MathX.WrapPi(h.Ang - a)) < 0.3f) extra = false;
        pkHits.Add(new PkHit { At = pkNow, Ang = a, Z = 24f + 5f * ((pkCount * 7) % 3 - 1), Perfect = perfect, Lead = !with, Extra = extra, N = pkCount++, G = pkBurst });
      }
    }
    static void PkSpan(PkHit of, float aim, out float lo, out float hi) { lo = 9f; hi = -9f; foreach (var h in pkHits) if (h.G == of.G) { float d = MathX.WrapPi(h.Ang - aim); lo = Mathf.Min(lo, d); hi = Mathf.Max(hi, d); } lo += aim; hi += aim; }
    void PkTri(Vector3 a, Vector3 b, Vector3 c, Rgba ca, Rgba cb, Rgba cc) { Color x = EfInk(ca), y = EfInk(cb), z = EfInk(cc); EfTriCam(EfCam(a), EfCam(b), EfCam(c), x, y, z); }
    void PkQuad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Rgba lo, Rgba hi) { PkTri(a, b, c, lo, lo, hi); PkTri(a, c, d, lo, hi, hi); }
    static Rgba PkTone(float hp) => hp > 0.35f ? PkIce : PkIce.Mix(PkWarn, 0.45f + 0.45f * Mathf.Sin(pkNow * 26f) * Mathf.Sin(pkNow * 26f));

    /// The perfect parry's instant, shared by every look: age since it (or a big number), and where it met the shield (the middle of a burst: one flourish for all of it).
    static float PkPerfect(out PkHit hit) { hit = default(PkHit); for (int i = pkHits.Count - 1; i >= 0; i--) if (pkHits[i].Perfect && pkHits[i].Lead) { hit = pkHits[i]; float lo, hi; PkSpan(hit, hit.Ang, out lo, out hi); hit.Ang = (lo + hi) * 0.5f; return PkSince(hit.At); } return 99f; }
    /// A small glint on every shot of a burst that a perfect parry sent back.
    void PkGlints(V2 c, float r, PkHit main) { foreach (var h in pkHits) if (h.Perfect && h.G == main.G && Mathf.Abs(MathX.WrapPi(h.Ang - main.Ang)) > 0.12f) { Vector3 at = PkAt(c, h.Ang, r, h.Z + 3f); PkGlint(at, h.Ang, PkSince(h.At), 12f); PkSparks(at, h.Ang, PkSince(h.At), 5, 60f, PkIce, h.N * 11); } }

    /// A four-pointed glint and a hoop standing across the shot's way.
    void PkGlint(Vector3 at, float ang, float a, float size) {
      if (a < 0f || a > 0.32f) return; float k = a / 0.32f, f = 1f - k; Vector3 side = new Vector3(-Mathf.Sin(ang), Mathf.Cos(ang), 0f), up = new Vector3(0f, 0f, 1f), fw = new Vector3(Mathf.Cos(ang), Mathf.Sin(ang), 0f); float l = size * (0.7f + 0.6f * PkOut(k * 2f)) * f;
      if (a < 0.2f) { float w = 4.6f * Mathf.Min(1f, size / 22f) * (1f - a / 0.2f); foreach (var d in new[] { side, side * -1f, up, up * -1f }) EfStick(at, at + d * (l * 1.5f), w, 0.2f, Rgba.White, PkHot.WithAlpha(0.2f)); foreach (var d in new[] { side + up, side - up, up - side, (side + up) * -1f }) EfStick(at, at + d * (l * 0.45f), w * 0.6f, 0.2f, Rgba.White, PkHot.WithAlpha(0.1f)); if (size > 15f) EfBall(PkXY(at), at.z, 5f * (1f - a / 0.2f), Rgba.White); }
      PkHoop(at + fw * (5f * k), fw, 5f + size * 0.9f * PkOut(k * 1.3f), 3.4f * f * f + 0.2f, PkHot.WithAlpha(f));
    }
    void PkHoop(Vector3 c, Vector3 way, float r, float w, Rgba col, float a0 = 0f, float share = 1f, int n = 28) {
      Vector3 s = Vector3.Cross(way, Mathf.Abs(way.z) > 0.9f ? new Vector3(1f, 0f, 0f) : new Vector3(0f, 0f, 1f)).normalized, u = Vector3.Cross(s, way); Vector3 p = c + s * (Mathf.Cos(a0) * r) + u * (Mathf.Sin(a0) * r); n = Mathf.Max(2, (int)(n * share));
      for (int i = 1; i <= n; i++) { float a = a0 + MathX.Tau * share * i / n; Vector3 q = c + s * (Mathf.Cos(a) * r) + u * (Mathf.Sin(a) * r); if (q.z > 0.5f && p.z > 0.5f) EfStick(p, q, w, w, col, col); p = q; }
    }
    /// Sparks off a block, thrown along the shield's face, falling.
    void PkSparks(Vector3 at, float ang, float a, int n, float far, Rgba col, int seed, float lean = 0f) {
      const float life = 0.34f; if (a < 0f || a > life) return; float f = 1f - a / life;
      for (int i = 0; i < n; i++) { float s = lean == 0f ? (i % 2 == 0 ? 1f : -1f) : (i % 4 == 0 ? -lean : lean), an = ang + s * (0.75f + 0.75f * PkH(seed + i)), v = far * (0.4f + 0.9f * PkH(seed + i + 30)), up = 20f + 90f * PkH(seed + i + 60); Func<float, Vector3> way = q => new Vector3(at.x + Mathf.Cos(an) * v * PkOut(q / life) , at.y + Mathf.Sin(an) * v * PkOut(q / life), Mathf.Max(0.6f, at.z + up * q - 380f * q * q)); EfStick(way(a), way(Mathf.Max(0f, a - 0.045f)), 2.6f * f + 0.3f, 0.3f, i % 3 == 0 ? Rgba.White : col.Mix(Rgba.White, 0.3f), col.WithAlpha(0.1f)); }
    }

    /// True: a mocked look is on, and this drew all of it (up, going down, broken).
    bool PkShield(Player p, float t) {
      if (pkLook == null) return false; if (p.Id != game.MyId || p.Downed) return true;
      float hp = Mathf.Clamp01(p.ParryHp / Game.ParryMax(p)), up = PkSince(pkUpAt), down = pkIsUp ? 99f : PkSince(pkDownAt), broke = PkSince(pkBreakAt); bool cracked = broke < 3f && !pkIsUp;
      if (pkLook == "hex") PkHex(p, hp, up, down, cracked ? broke : 99f); else if (pkLook == "fan") PkFan(p, hp, up, down, cracked ? broke : 99f); else if (pkLook == "buckler") PkBuckler(p, hp, up, down, cracked ? broke : 99f); else PkDeflect(p, hp, up, down, cracked ? broke : 99f);
      return true;
    }

    // --- A: Hex Ward ---------------------------------------------------------------------------------------------------------------
    // Cells of light that click together from the middle out; a shot sends a ripple through them, and the ones that are spent go out from the edges in: the wall is its own gauge.
    struct PkCell { public float A, Z, D; public int N; }
    static List<PkCell> PkCells(float half) {
      const float s = 6.3f, R = 34f; float da = 1.5f * s / R; int cols = Mathf.Max(1, (int)((half + 0.06f) / da)); var l = new List<PkCell>();
      for (int k = -cols; k <= cols; k++) { bool odd = (k & 1) != 0; int rows = Mathf.Abs(k) >= cols ? 2 : odd ? 3 : 4; float z0 = Mathf.Abs(k) >= cols ? (odd ? 18.9f : 13.4f) : odd ? 13.4f : 8f; for (int j = 0; j < rows; j++) { float z = z0 + j * 10.9f; l.Add(new PkCell { A = k * da, Z = z, D = Mathf.Abs(k) + Mathf.Abs(z - 24f) / 11f + 0.3f * PkH(k * 9 + j) }); } }
      l.Sort((x, y) => x.D.CompareTo(y.D)); for (int i = 0; i < l.Count; i++) { var q = l[i]; q.N = i; l[i] = q; } return l;
    }
    void PkCellDraw(Vector3 m, float ang, float s, float turn, float w, Rgba fill, Rgba rim) {
      Vector3 side = new Vector3(-Mathf.Sin(ang), Mathf.Cos(ang), 0f), u = new Vector3(0f, 0f, 1f); var v = new Vector3[6];
      for (int i = 0; i < 6; i++) { float a = i * MathX.Tau / 6f + turn; v[i] = m + side * (Mathf.Cos(a) * s) + u * (Mathf.Sin(a) * s); }
      EfSolidAt(PkXY(m)); for (int i = 0; i < 6; i++) PkTri(m, v[i], v[(i + 1) % 6], fill.WithAlpha(fill.A * 0.35f), fill, fill); EfSolidDone();
      for (int i = 0; i < 6; i++) EfStick(v[i], v[(i + 1) % 6], w, w, rim, rim);
    }
    void PkHex(Player p, float hp, float up, float down, float broke) {
      const float R = 34f, S = 6.3f; V2 c = p.Disp; var cells = PkCells(Game.ParryArc(p)); Rgba tone = PkTone(hp); PkHit ph; float pf = PkPerfect(out ph), white = pf < 0.24f ? 1f - pf / 0.24f : 0f; int lit = Mathf.CeilToInt(hp * cells.Count);
      if (broke < 90f) {
        foreach (var q in cells) { float g = broke / 0.6f; if (g >= 1f) break; float a = p.Aim + q.A * (1f + 0.5f * g), v = 26f + 60f * PkH(q.N), z = q.Z + (50f * PkH(q.N + 7) - 10f) * broke - 190f * broke * broke; float e = PkOut(g); Vector3 m = PkAt(c, a, R + v * e, z); float red = Mathf.Clamp01(broke / 0.12f); PkCellDraw(m, a + 5f * broke * (PkH(q.N + 3) - 0.5f) * 3f, S * 0.9f * (1f - 0.75f * g), broke * 7f * (PkH(q.N + 2) - 0.5f), 1.4f, PkHot.Mix(PkWarn, red).WithAlpha(0.5f * (1f - g)), Rgba.White.Mix(PkWarn, red).WithAlpha(1f - g)); }
        if (broke > 0.5f) { float back = Mathf.Clamp01(broke / 3f); for (int i = 0; i < 3; i++) { float on = Mathf.Clamp01(back * 3f - i); PkCellDraw(PkAt(c, p.Aim + (i - 1) * 0.3f, R, 9f), p.Aim, 4.4f, 0f, 1f, PkWarn.Mix(PkIce, on).WithAlpha(0.06f + 0.3f * on), PkWarn.Mix(PkIce, on).WithAlpha(0.45f)); } }  // (coming back)
        return;
      }
      if (down < 90f && down > 0.16f) return;
      foreach (var q in cells) {
        float a = p.Aim + q.A, grow = down < 90f ? 1f - Mathf.Clamp01((down - 0.012f * (6f - q.D)) / 0.09f) : PkBack((up - 0.022f * q.D) / 0.12f); if (grow <= 0.02f) continue;
        float hot = up < 0.3f ? Mathf.Clamp01(1f - (up - 0.022f * q.D - 0.05f) / 0.12f) * 0.7f : 0f, push = 0f; bool on = q.N < lit; float gone = 0f; Vector3 m = PkAt(c, a, R, q.Z);
        foreach (var h in pkHits) { float g = PkSince(h.At); if (g > 0.5f || g < 0f || h.Perfect) continue; float d = (PkAt(c, h.Ang, R, h.Z) - m).magnitude, w = d - g * 190f; hot = Mathf.Max(hot, Mathf.Exp(-w * w / 60f) * (1f - g / 0.5f)); if (d < 11f) hot = Mathf.Max(hot, 1f - g / 0.16f); push += 5f * Mathf.Exp(-d * d / 160f) * Mathf.Clamp01(1f - g / 0.18f); }
        if (!on) { var last = pkHits.Count > 0 ? PkSince(pkHits[pkHits.Count - 1].At) : 9f; int was = Mathf.CeilToInt(pkHpWas * cells.Count); if (q.N < was && last < 0.22f) gone = 1f - last / 0.22f; }
        hot = Mathf.Max(hot, white); push = 8f * (1f - Mathf.Exp(-push / 6f)); float shine = 0.07f * Mathf.Sin(pkNow * 2.4f - q.A * 3f + q.Z * 0.09f); m = PkAt(c, a, R - push + 5f * white, q.Z);
        if (on) PkCellDraw(m, a, S * 0.93f * grow, 0f, 1.5f + 1.1f * hot, tone.Mix(Rgba.White, hot).WithAlpha(0.42f + shine + 0.5f * hot), tone.Mix(Rgba.White, 0.35f + 0.65f * hot));
        else { PkCellDraw(m, a, S * 0.86f * grow, 0f, 0.8f, PkDeep.WithAlpha(0.05f + 0.5f * white), PkDeep.Mix(PkIce, 0.3f).WithAlpha(0.32f + 0.6f * white)); if (gone > 0f) { float g = 1f - gone; for (int j = 0; j < 3; j++) { float n = j * 2.1f + q.N; EfShard(PkAt(c, a + 0.12f * Mathf.Cos(n) * g, R + 14f * g, q.Z + 9f * Mathf.Sin(n) * g - 20f * g * g), 3.4f * gone, n + 9f * g, PkHot); } } }
      }
      if (pf < 0.36f) foreach (var q in cells) { float g = PkOut(pf / 0.36f), a = p.Aim + q.A * (1f + 0.12f * g); PkCellDraw(PkAt(c, a, R + 5f + 44f * g, q.Z + (q.Z - 24f) * 0.45f * g), a, S * (0.95f + 0.5f * g), 0f, 2.2f * (1f - g) + 0.3f, PkHot.WithAlpha(0.35f * (1f - g)), Rgba.White.Mix(PkIce, g).WithAlpha(1f - g)); }  // (the whole wall thrown out after the shot)
      foreach (var h in pkHits) if (!h.Perfect) PkSparks(PkAt(c, h.Ang, R + 3f, h.Z), h.Ang, PkSince(h.At), 7, 40f, PkIce, h.N * 11);
      if (pf < 0.4f) { PkGlints(c, R + 5f, ph); PkGlint(PkAt(c, ph.Ang, R + 5f, ph.Z), ph.Ang, pf, 24f); PkSparks(PkAt(c, ph.Ang, R + 5f, ph.Z), ph.Ang, pf, 16, 90f, PkIce, 5); }
    }

    // --- B: War Fan ----------------------------------------------------------------------------------------------------------------
    // A folding fan of light swept open across you. A blow bends the leaf it lands on; spent leaves tear away from the ends in. Perfect: it snaps wide in one flourish.
    void PkFan(Player p, float hp, float up, float down, float broke) {
      const int N = 9; V2 c = p.Disp; float half = Game.ParryArc(p), aim = p.Aim; Rgba tone = PkTone(hp), gold = new Rgba(1f, 0.86f, 0.55f); PkHit ph; float pf = PkPerfect(out ph), snap = pf < 0.3f ? Mathf.Sin(Mathf.Clamp01(pf / 0.3f) * MathX.Pi) : 0f, white = pf < 0.22f ? 1f - pf / 0.22f : 0f; int lit = Mathf.CeilToInt(hp * N);
      if (broke < 90f) {
        float g = broke / 0.6f; if (g < 1f) for (int i = 0; i <= N; i++) { float a = aim - half + 2f * half * i / N, e = PkOut(g), z = 32f + (60f * PkH(i) - 10f) * broke - 200f * broke * broke; Vector3 m = PkAt(c, a, 28f + (24f + 40f * PkH(i + 5)) * e, z); float tn = broke * (5f + 8f * PkH(i)) + i; Vector3 d = new Vector3(Mathf.Cos(a + tn), Mathf.Sin(a + tn), 0.5f * Mathf.Sin(tn * 1.4f)); EfStick(m - d * 13f, m + d * 13f, 2.6f * (1f - g), 1.4f * (1f - g), Rgba.White.Mix(PkWarn, g), PkWarn.WithAlpha(1f - g)); if (i < N) for (int j = 0; j < 2; j++) EfShard(PkAt(c, a + 0.12f, 34f + (50f * PkH(i * 2 + j)) * e, z + 8f * j), 7f * (1f - g), tn, PkIce.Mix(PkWarn, Mathf.Clamp01(g * 2f)).WithAlpha(0.8f * (1f - g))); }
        if (broke > 0.5f) { float back = Mathf.Clamp01(broke / 3f); EfStick(PkAt(c, aim - 0.5f, 17f, 14f), PkAt(c, aim - 0.5f, 17f + 16f * back, 14f + 14f * back), 2.6f, 2f, PkWarn.Mix(PkIce, back).WithAlpha(0.8f), PkWarn.Mix(PkIce, back).WithAlpha(0.8f)); }  // (the closed fan, growing back)
        return;
      }
      if (down < 90f && down > 0.14f) return;
      float open = down < 90f ? 1f - PkOut(down / 0.13f) : PkOut(up / 0.15f), R = 40f + 12f * snap, wide = half * (1f + 0.35f * snap); float from = aim - wide * (up < 0.2f && down > 90f ? 1f : 1f);
      var tip = new Vector3[N + 1]; var hub = new Vector3[N + 1]; var hot = new float[N + 1];
      for (int i = 0; i <= N; i++) { float a = from + 2f * wide * open * i / N, bend = 0f; foreach (var h in pkHits) { float g = PkSince(h.At); if (g < 0f || g > 0.3f || h.Perfect) continue; float d = MathX.WrapPi(h.Ang - a), near = Mathf.Exp(-d * d / 0.05f); hot[i] = Mathf.Max(hot[i], near * (1f - g / 0.2f)); bend += near * 9f * Mathf.Exp(-g * 9f) * Mathf.Cos(g * 34f); }
        bend = 11f * (float)Math.Tanh(bend / 11f);  // (a burst on one leaf bends it no further than a hard blow)
        hot[i] = Mathf.Max(Mathf.Max(hot[i], white), up < 0.24f && down > 90f ? 1f - up / 0.24f : 0f); hub[i] = PkAt(c, a, 11f, 21f); tip[i] = PkAt(c, a, R - bend, 27f + bend * 0.9f + 0.8f * Mathf.Sin(pkNow * 3f + i)); }
      for (int i = 0; i < N; i++) {  // the leaves
        int fromMid = Math.Abs(i * 2 - (N - 1)) - (i * 2 < N - 1 ? 1 : 0); bool on = fromMid < lit || fromMid == 0; float h = Mathf.Max(hot[i], hot[i + 1]); Vector3 a = Vector3.Lerp(hub[i], tip[i], 0.34f), b = Vector3.Lerp(hub[i + 1], tip[i + 1], 0.34f), m = (tip[i] + tip[i + 1]) * 0.5f; m += (m - (hub[i] + hub[i + 1]) * 0.5f) * 0.06f;
        EfSolidAt(PkXY((a + m) * 0.5f));
        if (on) { Vector3 a2 = Vector3.Lerp(hub[i], tip[i], 0.72f), b2 = Vector3.Lerp(hub[i + 1], tip[i + 1], 0.72f); Rgba lo = PkDeep.Mix(tone, 0.25f).Mix(Rgba.White, h).WithAlpha(0.42f + 0.4f * h), mid = PkDeep.Mix(tone, i % 2 == 0 ? 0.62f : 0.42f).Mix(Rgba.White, h).WithAlpha(0.62f + 0.35f * h), hi = tone.Mix(Rgba.White, 0.2f + 0.8f * h).WithAlpha(0.78f + 0.2f * h); PkQuad(a, b, b2, a2, lo, mid); PkQuad(a2, b2, tip[i + 1], tip[i], mid, hi); PkTri(tip[i], tip[i + 1], m, hi, hi, hi); }
        else { Vector3 a2 = Vector3.Lerp(hub[i], tip[i], 0.44f + 0.12f * PkH(i)), b2 = Vector3.Lerp(hub[i + 1], tip[i + 1], 0.42f + 0.14f * PkH(i + 4)), t2 = Vector3.Lerp((hub[i] + hub[i + 1]) * 0.5f, m, 0.62f); PkQuad(a, b, b2, a2, PkDeep.WithAlpha(0.4f), PkDeep.Mix(tone, 0.3f).WithAlpha(0.4f)); PkTri(a2, b2, t2, PkDeep.WithAlpha(0.4f), PkDeep.WithAlpha(0.4f), tone.WithAlpha(0.3f)); }
        EfSolidDone();
        if (on) { EfStick(tip[i], m, 2f + h, 2f + h, tone.Mix(Rgba.White, 0.55f + 0.45f * h), PkHot); EfStick(m, tip[i + 1], 2f + h, 2f + h, PkHot, tone.Mix(Rgba.White, 0.55f + 0.45f * h)); }
      }
      for (int i = 0; i <= N; i++) { bool end = i == 0 || i == N; EfStick(hub[i], tip[i], end ? 3f : 1.5f, end ? 2.2f : 1f, gold.Mix(Rgba.White, 0.2f + 0.8f * hot[i]), gold.Mix(Rgba.White, 0.4f)); }
      if (pf < 0.3f) { float k = pf / 0.3f, e = PkOut(pf / 0.16f); EfSweep(c, 34f, 70f + 14f * k, aim - 1.7f, aim - 1.7f + 3.4f * e, 26f, 34f, PkIce.WithAlpha(0.55f * (1f - k)), Rgba.White.WithAlpha(1f - k), 7f, 30); for (int i = 0; i < 10; i++) { float a = aim + 1.5f * (PkH(i) - 0.5f) * 2f; EfShard(PkAt(c, a, 44f + 46f * PkH(i + 3) * PkOut(k), 28f + 18f * PkH(i + 6)), 4f * (1f - k), i + 6f * k, i % 2 == 0 ? gold : PkHot); } }
      foreach (var h in pkHits) if (!h.Perfect) PkSparks(PkAt(c, h.Ang, R, 28f), h.Ang, PkSince(h.At), 7, 40f, PkIce, h.N * 11);
      if (pf < 0.4f) { PkGlints(c, 44f, ph); PkGlint(PkAt(c, ph.Ang, 44f, 28f), ph.Ang, pf, 24f); PkSparks(PkAt(c, ph.Ang, 44f, 28f), ph.Ang, pf, 14, 90f, gold, 5); }
    }

    // --- C: Buckler ----------------------------------------------------------------------------------------------------------------
    // One small round shield on the forearm that jumps to meet each shot. Its rim is the gauge. Perfect: it punches out, and rings of force go with it.
    void PkDisc(V2 c, float a, float r, float z, float S, float spin, float hp, Rgba tone, float hot, float al, bool ghost = false) {
      Vector3 n = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0.28f).normalized, s = new Vector3(-Mathf.Sin(a), Mathf.Cos(a), 0f), u = Vector3.Cross(n, s), m = PkAt(c, a, r, z); if (u.z < 0f) u = u * -1f; const int K = 30; Func<float, float, float, Vector3> at = (an, rad, o) => m + s * (Mathf.Cos(an) * rad * S) + u * (Mathf.Sin(an) * rad * S) + n * (o * S);
      if (ghost) { for (int i = 0; i < 18; i++) EfStick(at(i * MathX.Tau / 18f, 17f, 0f), at((i + 1) * MathX.Tau / 18f, 17f, 0f), 2f, 2f, tone.WithAlpha(al), tone.WithAlpha(al)); return; }
      EfSolidAt(PkXY(m)); for (int i = 0; i < K; i++) { float a0 = i * MathX.Tau / K, a1 = (i + 1) * MathX.Tau / K; float lite = 0.5f + 0.5f * Mathf.Sin(a0 + 0.8f); Rgba face = new Rgba(0.05f, 0.13f, 0.27f).Mix(PkDeep, 0.35f + 0.4f * lite).Mix(Rgba.White, hot * 0.85f).WithAlpha(0.86f * al), mid = face.Mix(tone, 0.45f).WithAlpha(0.9f * al); PkQuad(at(a0, 16.5f, 0f), at(a1, 16.5f, 0f), at(a1, 8.5f, 3.4f), at(a0, 8.5f, 3.4f), face, mid); PkQuad(at(a0, 7f, 4f), at(a1, 7f, 4f), at(a1, 0f, 6f), at(a0, 0f, 6f), mid, tone.Mix(Rgba.White, 0.5f + 0.5f * hot).WithAlpha(al)); } EfSolidDone();
      for (int i = 0; i < 6; i++) { float b = spin + i * MathX.Tau / 6f; EfStick(at(b, 9.5f, 3.2f), at(b, 15f, 0.9f), 1.8f, 1.1f, tone.Mix(Rgba.White, 0.3f + 0.7f * hot).WithAlpha(al), tone.WithAlpha(0.6f * al)); }  // the vanes, turning
      for (int i = 0; i < K; i++) { float a0 = MathX.Pi / 2f + i * MathX.Tau / K, a1 = a0 + MathX.Tau / K; bool on = i < hp * K; Rgba rim = (on ? tone.Mix(Rgba.White, 0.35f + 0.65f * hot) : new Rgba(0.12f, 0.2f, 0.36f)).WithAlpha(al); EfStick(at(a0, 17.5f, 0.4f), at(a1, 17.5f, 0.4f), on ? 3.6f + hot : 2.4f, on ? 3.6f + hot : 2.4f, rim, rim); }
      for (int i = 0; i < 20; i++) EfStick(at(i * MathX.Tau / 20f, 8f, 3.8f), at((i + 1) * MathX.Tau / 20f, 8f, 3.8f), 1.7f, 1.7f, PkHot.WithAlpha(al), PkHot.WithAlpha(al));
    }
    void PkBuckler(Player p, float hp, float up, float down, float broke) {
      V2 c = p.Disp; float half = Game.ParryArc(p), aim = p.Aim; Rgba tone = PkTone(hp); PkHit ph; float pf = PkPerfect(out ph), white = pf < 0.24f ? 1f - pf / 0.24f : 0f;
      if (broke < 90f) {
        float g = broke / 0.65f, a = aim + pkDisc; if (g < 1f) { for (int w = 0; w < 6; w++) { float b = w * MathX.Tau / 6f + 0.4f, e = PkOut(g); Vector3 m = PkAt(c, a, 32f + (10f + 40f * PkH(w)) * e, 26f + Mathf.Sin(b) * (9f + 24f * e) - 90f * broke * broke), sd = new Vector3(-Mathf.Sin(a), Mathf.Cos(a), 0f); m += sd * (Mathf.Cos(b) * (9f + 34f * e)); float tn = broke * (6f + 6f * PkH(w + 3)); Vector3 x = new Vector3(Mathf.Cos(b + tn), Mathf.Sin(b + tn), 0.3f), y = Vector3.Cross(x, new Vector3(0.2f, 0.1f, 1f)).normalized; float S = 1f - 0.7f * g; EfSolidAt(PkXY(m)); PkTri(m - x * (9f * S), m + x * (7f * S) + y * (8f * S), m + x * (7f * S) - y * (8f * S), Rgba.White.Mix(PkWarn, g), PkIce.Mix(PkWarn, g), PkIce.Mix(PkDeep, 0.5f)); EfSolidDone(); EfStick(m + x * (7f * S) + y * (8f * S), m + x * (7f * S) - y * (8f * S), 3f * S, 3f * S, Rgba.White.Mix(PkWarn, Mathf.Clamp01(g * 2f)), PkWarn); } PkGlint(PkAt(c, a, 34f, 26f), a, broke, 16f); }
        if (broke > 0.5f) { float back = Mathf.Clamp01(broke / 3f); Vector3 n = new Vector3(Mathf.Cos(aim), Mathf.Sin(aim), 0.28f).normalized; PkHoop(PkAt(c, aim, 28f, 24f), n, 7f, 1f, PkWarn.WithAlpha(0.35f)); PkHoop(PkAt(c, aim, 28f, 24f), n, 7f, 2f, PkWarn.Mix(PkIce, back).WithAlpha(0.85f), MathX.Pi / 2f, back); }
        return;
      }
      if (down < 90f && down > 0.14f) return;
      float grow = down < 90f ? 1f - PkOut(down / 0.13f) : PkBack(up / 0.15f), punch = pf < 0.34f ? Mathf.Sin(PkOut(pf / 0.34f) * MathX.Pi) : 0f, hot = Mathf.Max(white, up < 0.2f && down > 90f ? 1f - up / 0.2f : 0f), kick = 0f, last = 9f;
      foreach (var h in pkHits) { float g = PkSince(h.At); if (g < 0f || g > 0.4f) continue; last = Mathf.Min(last, g); if (!h.Perfect) { hot = Mathf.Max(hot, 1f - g / 0.13f); kick += 7f * Mathf.Exp(-g * 14f) * Mathf.Cos(g * 30f); } } kick = 10f * (float)Math.Tanh(kick / 10f);
      EfZone(c); EfDown(); for (int i = 0; i < 12; i++) if (i % 2 == 0) Arc(c, 36f, 1.8f, tone.WithAlpha(0.5f * Mathf.Clamp01(grow)), 4, aim - half + 2f * half * i / 11f, 2f * half / 11f); EfEnd();  // (how far it reaches round, on the floor)
      float a1 = aim + pkDisc, was = aim + pkDiscWas; if (Mathf.Abs(pkDisc - pkDiscWas) > 0.05f) for (int i = 1; i <= 3; i++) PkDisc(c, a1 + (was - a1) * i / 3f, 32f, 26f, grow, 0f, 1f, tone, 0f, 0.45f - 0.12f * i, true);
      PkDisc(c, a1, 32f - kick + 17f * punch, 26f, grow * (1f + 0.35f * punch), pkNow * 2.2f + (up < 0.5f ? 8f * PkOut(up / 0.5f) : 8f) + 10f * punch, hp, tone, hot, 1f);
      foreach (var h in pkHits) if (h.Extra) {  // (more shots at once than one shield can meet: it splits, and each other shot meets a flash of it)
        float g = PkSince(h.At), life = 0.34f; if (g < 0f || g > life) continue; float k = g / life, out_ = PkOut((g + 0.025f) / 0.07f), f = 1f - k * k; float a = a1 + MathX.WrapPi(h.Ang - a1) * out_, r = 32f - 6f * Mathf.Exp(-g * 14f) + (h.Perfect ? 12f * Mathf.Sin(k * MathX.Pi) : 0f);
        if (g < 0.07f) for (int i = 1; i <= 2; i++) PkDisc(c, a1 + (a - a1) * i / 3f, 32f, 26f, 0.8f, 0f, 1f, tone, 0f, 0.4f, true);
        PkDisc(c, a, r, 26f, 0.86f - 0.25f * k * k, pkNow * 2.2f, 1f, tone, Mathf.Clamp01(1f - g / 0.14f), f);
      }
      if (pf < 0.45f) { Vector3 n = new Vector3(Mathf.Cos(ph.Ang), Mathf.Sin(ph.Ang), 0f); for (int i = 0; i < 3; i++) { float k = Mathf.Clamp01((pf - 0.045f * i) / 0.3f); if (k <= 0f || k >= 1f) continue; PkHoop(PkAt(c, ph.Ang, 46f + (52f + 14f * i) * PkOut(k), 27f), n, 13f + 17f * PkOut(k) - 3f * i, 5f * (1f - k) * (1f - k) + 0.3f, (i == 0 ? Rgba.White : PkIce).WithAlpha(1f - k)); } PkGlints(c, 46f, ph); PkGlint(PkAt(c, ph.Ang, 50f, 27f), ph.Ang, pf, 24f); PkSparks(PkAt(c, ph.Ang, 48f, 27f), ph.Ang, pf, 14, 90f, PkIce, 5); }
      foreach (var h in pkHits) if (!h.Perfect) { float g = PkSince(h.At); Vector3 q = PkAt(c, h.Ang, 39f, 27f); PkSparks(q, h.Ang, g, 9, 46f, PkIce, h.N * 11); if (g >= 0f && g < 0.18f) PkHoop(q, new Vector3(Mathf.Cos(h.Ang), Mathf.Sin(h.Ang), 0.2f).normalized, 6f + 16f * PkOut(g / 0.18f), 3f * (1f - g / 0.18f), PkHot.WithAlpha(1f - g / 0.18f)); }
    }

    // --- D: Deflect ----------------------------------------------------------------------------------------------------------------
    // No shield: a guard line round you, and each shot struck aside with a crescent of light, one way then the other. Perfect: one great cut that sends it home.
    void PkDeflect(Player p, float hp, float up, float down, float broke) {
      V2 c = p.Disp; float half = Game.ParryArc(p), aim = p.Aim; Rgba tone = PkTone(hp); PkHit ph; float pf = PkPerfect(out ph);
      if (broke < 90f) {
        float g = broke / 0.5f; if (g < 1f) { for (int i = 0; i < 12; i++) { float a = aim - half + 2f * half * (i + 0.5f) / 12f, e = PkOut(g); Vector3 m = PkAt(c, a, 34f + 40f * PkH(i) * e, 26f + 40f * PkH(i + 5) * broke - 150f * broke * broke); EfShard(m, 8f * (1f - g), i + broke * 9f, Rgba.White.Mix(PkWarn, Mathf.Clamp01(g * 2.5f)), 0.24f); } EfWave(c, 20f + 26f * PkOut(g), 26f * (1f - g), PkWarn.WithAlpha(0.7f * (1f - g)), 30, aim - half, 2f * half); }
        if (broke > 0.4f) { float back = Mathf.Clamp01(broke / 3f); IndBand(c, 37f, 2f, aim - half, half * 2f, 1.5f, 3f, PkWarn.WithAlpha(0.2f), PkWarn.WithAlpha(0.3f)); IndBand(c, 37f, 2f, aim - half * back, half * 2f * back, 1.5f, 5f, PkWarn.Mix(PkIce, back).WithAlpha(0.7f), PkHot.WithAlpha(0.6f)); }
        return;
      }
      if (down < 90f && down > 0.12f) return;
      float on = down < 90f ? 1f - down / 0.12f : PkOut(up / 0.12f), reach = half * on;
      IndBand(c, 37f, 2f, aim - reach, reach * 2f, 1.5f, 3f, PkDeep.WithAlpha(0.35f * on), PkIce.WithAlpha(0.3f * on)); IndBand(c, 37f, 2.6f, aim - reach * hp, reach * 2f * hp, 1.5f, 7f, tone.WithAlpha(0.9f * on), tone.Mix(Rgba.White, 0.55f).WithAlpha(on));  // what's left of it, at your feet
      if (up < 0.22f && down > 90f) { float k = up / 0.22f; EfSweep(c, 22f, 38f, aim - half, aim - half + 2f * half * PkOut(k * 1.6f), 14f, 40f, PkIce.WithAlpha(0.4f * (1f - k)), PkHot.WithAlpha(1f - k), 4f); }  // (the guard comes up)
      foreach (var h in pkHits) { float g = PkSince(h.At); if (h.Perfect || g < 0f || g > 0.4f) continue; float s = h.G % 2 == 0 ? 1f : -1f, k = Mathf.Clamp01(g / 0.3f), e = PkOut((g + 0.03f) / 0.1f), f = 1f - k; Vector3 at = PkAt(c, h.Ang, 38f, h.Z + 2f);
        if (h.Lead) {  // one crescent a burst, wide enough for all of it
          float lo, hi; PkSpan(h, aim, out lo, out hi); float wide = hi - lo, a0 = (s > 0f ? lo : hi) - s * 0.95f, a1 = a0 + s * (1.8f + wide) * e, big = Mathf.Clamp01(wide); int n = 26 + (int)(12f * wide);
          float low = 9f + 13f * big; EfSweep(c, 17f + 9f * big, 44f + 5f * k + 15f * big, a0 + s * 0.8f * k, a1, s > 0f ? low : 42f, s > 0f ? 42f : low, PkIce.WithAlpha((0.7f + 0.2f * big) * f), Rgba.White.WithAlpha(f), (6f + 4f * big) * f + 1f, n); EfSweep(c, 30f + 10f * big, 41f + 14f * big, a0 + s * 1.1f * k, a1, s > 0f ? low + 5f : 38f, s > 0f ? 38f : low + 5f, PkHot.WithAlpha(0.8f * f * f), Rgba.White.WithAlpha(f * f), 3f + 2f * big, n - 4); }
        PkSparks(at, h.Ang, g, h.Lead ? 12 : 6, 60f, new Rgba(1f, 0.85f, 0.5f), h.N * 11, s); if (g < 0.12f) EfBall(PkXY(at), at.z, 5f * (1f - g / 0.12f), Rgba.White);
        float out_ = h.Ang + s * 1.05f; Vector3 b0 = at + new Vector3(Mathf.Cos(out_), Mathf.Sin(out_), 0.35f) * (300f * g), b1 = at + new Vector3(Mathf.Cos(out_), Mathf.Sin(out_), 0.35f) * (300f * Mathf.Max(0f, g - 0.06f)); EfStick(b0, b1, 4.5f * f, 0.4f, new Rgba(1f, 0.6f, 0.5f).WithAlpha(f), PkWarn.WithAlpha(0f)); }  // (the shot, glancing off)
      if (pf < 0.42f) { float k = Mathf.Clamp01(pf / 0.38f), e = PkOut(pf / 0.13f), f = 1f - k; EfSweep(c, 20f, 62f + 12f * k, aim + 1.75f - 0.9f * k, aim + 1.75f - 3.5f * e, 6f, 50f, PkIce.WithAlpha(0.75f * f), Rgba.White.WithAlpha(f), 9f * f + 1f, 34); EfSweep(c, 42f, 58f + 12f * k, aim + 1.7f - 1.3f * k, aim + 1.7f - 3.4f * e, 10f, 46f, Rgba.White.WithAlpha(0.8f * f * f), Rgba.White.WithAlpha(f * f), 5f, 30);
        PkGlints(c, 44f, ph); PkGlint(PkAt(c, ph.Ang, 44f, ph.Z + 3f), ph.Ang, pf, 30f); PkSparks(PkAt(c, ph.Ang, 42f, ph.Z + 3f), ph.Ang, pf, 18, 100f, new Rgba(1f, 0.85f, 0.5f), 5); }
    }

    // --- The body: braced behind it, giving with each blow --------------------------------------------------------------------------
    static float pkOn; static float pkOnAt;
    bool PkBody(Player p, CgBody b, float now) {
      if (pkLook == null || p.Id != game.MyId) return false; float dt = Mathf.Clamp(pkNow - pkOnAt, 0f, 0.05f); pkOnAt = pkNow; float broke = PkSince(pkBreakAt); pkOn = Mathf.MoveTowards(pkOn, pkIsUp || broke < 0.4f ? 1f : 0f, dt / (pkIsUp ? 0.09f : 0.16f)); if (pkOn <= 0f) return false;
      float k = GlSmooth(pkOn), hit = 0f, way = 0f, side = 0f; PkHit ph; float pf = PkPerfect(out ph), shove = pf < 0.36f ? Mathf.Sin(PkOut(pf / 0.36f) * MathX.Pi) : 0f, reel = broke < 0.5f && !pkIsUp ? Mathf.Sin(Mathf.Clamp01(broke / 0.5f) * MathX.Pi) : 0f, up = PkSince(pkUpAt);
      foreach (var h in pkHits) { float g = PkSince(h.At); if (g < 0f || g > 0.4f || h.Perfect) continue; hit = Mathf.Max(hit, Mathf.Exp(-g * 11f)); side = MathX.WrapPi(h.Ang - p.Aim); way = (h.G % 2 == 0 ? 1f : -1f) * Mathf.Sin(PkOut(g / 0.3f) * MathX.Pi); }
      float x = 22f, y = -4f, z = 32f, tw = 18f, ln = 12f, cr = 5f;
      if (pkLook == "fan") { x = 17f; y = -16f + 17f * PkOut(up / 0.16f); z = 27f; tw = 8f + 26f * (1f - PkOut(up / 0.16f)); }
      if (pkLook == "buckler") { float d = pkDisc; x = 22f * Mathf.Cos(d); y = -3f + 20f * Mathf.Sin(d); z = 30f; tw = 20f - 26f * d; ln = 14f; cr = 6f; }
      if (pkLook == "deflect") { x = 18f; y = -5f + 15f * way; z = 32f + 8f * way; tw = 12f - 38f * way; ln = 9f + 8f * Mathf.Abs(way); cr = 5f; }
      if (pf < 0.36f) { x += 7f * shove; z += 3f * shove; tw += (pkLook == "deflect" ? -70f : pkLook == "fan" ? -34f : 22f) * shove; y += (pkLook == "deflect" ? -18f : 0f) * shove; ln += 14f * shove; cr += 3f * shove; }
      Array.Clear(b.Now, 0, KtN); b.Now[KtLeft] = x - 6f * hit - 10f * reel; b.Now[KtLeft + 1] = y - 8f * reel; b.Now[KtLeft + 2] = z + 8f * reel; b.Now[KtGrip] = k; b.Now[KtTwist] = tw * k - 34f * reel; b.Now[KtLean] = (ln - 9f * hit) * k - 34f * reel; b.Now[KtCrouch] = (cr + 2f * hit) * k; b.On = true; return true;
    }
  }
}
static partial class Shot {
  static readonly Dictionary<string, string> PmWho = new Dictionary<string, string> { ["soldier"] = "Scattergun", ["elementalist"] = "IceShards", ["summoner"] = "WolfWhistle", ["knight"] = "ArcKnuckles", ["ninja"] = "Katana", ["warfan"] = "Katana", ["hemomancer"] = "TransfusionDarts", ["engineer"] = "IronFist", ["arcanist"] = "RiftOrb", ["tatami"] = "Katana", ["ink"] = "Katana", ["blades"] = "Katana", ["seals"] = "Katana" };
  static bool ParryClip(string name, Action frame) {
    var env = Environment.GetEnvironmentVariable("PARRYMOCK"); if (env == null) return false; var inv = CultureInfo.InvariantCulture; Func<string, string, string> var_ = (k, no) => Environment.GetEnvironmentVariable(k) ?? no;
    var q = env.Split(','); string look = q[0]; int every = q.Length > 1 ? int.Parse(q[1]) : 1, from = q.Length > 2 ? int.Parse(q[2]) : 0, to = q.Length > 3 ? int.Parse(q[3]) : PmWho.ContainsKey(look) ? 288 : 510; var only = Environment.GetEnvironmentVariable("PMFRAMES")?.Split(',').Select(int.Parse).ToArray();
    const BindingFlags inst = BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance; var g = host.Game; g.Bot = false; g.Enemies.Clear(); g.Bullets.Clear(); g.Zones.Clear(); g.Orbs.Clear(); g.Coins.Clear(); g.Loots.Clear(); g.Patches.Clear(); g.Props.Clear(); g.Minions.Clear(); g.Effects.Clear(); g.RoomsUp = false; g.Layout = LayoutId.Open; g.LayoutAge = 5f;
    typeof(Game).GetField("rng", inst).SetValue(g, new System.Random(4)); V2 home = new V2(700f, 450f); foreach (var p in g.Players.Values) { p.Stats = new Stats(); if (p != me) p.Pos = p.Disp = new V2(150f, 820f); }
    string held; bool one = PmWho.TryGetValue(look, out held);  // (a class's own shield: its own, shorter show)
    var w = Defs.WeaponOf((WeaponId)Enum.Parse(typeof(WeaponId), var_("PMWHO", held ?? "IronFist"))); me.Kit = w.Kit; me.Role = w.Role; me.Def = Defs.Get(w.Role); me.Weapon = w; me.MaxHp = me.Hp = 500f; me.Pos = me.Disp = home; me.FireCd = 0f; me.ParryHp = Game.ParryMax(me); me.ParryDown = 9f; me.ShieldHp = 0f; foreach (var sl in me.Slots) sl.Id = AbilityId.None;
    float aim = float.Parse(var_("PMAIM", one ? "46" : "18"), inv) * Mathf.Deg2Rad, zoom = float.Parse(var_("PMZOOM", "5"), inv); me.Aim = aim; ArenaApp.PmLook(look);
    var spawn = typeof(Game).GetMethod("SpawnEnemyAt", inst); Enemy foe = null; var foes = new Dictionary<Enemy, V2>();
    Action<V2, EnemyType> put = (at, type) => { var e = (Enemy)spawn.Invoke(g, new object[] { type, at, 0f, 0, false }); e.SpawnT = 0f; e.Spawning = false; e.Pos = e.Disp = at; e.Speed = 0f; e.Hp = e.MaxHp = 1e6f; e.Ang = (home - at).Angle; foes[e] = at; };
    put(home + V2.FromAngle(aim) * 124f, EnemyType.Grunt); foe = foes.Keys.First(); put(new V2(1500f, 80f), EnemyType.Brute);
    // shots: when each lands, from where round the aim, how hard
    var shots = new List<Vector3> { new Vector3(0.85f, -0.5f, 12f), new Vector3(1.12f, 0.36f, 12f), new Vector3(1.34f, -0.08f, 12f), new Vector3(1.62f, 0.62f, 12f), new Vector3(2.68f, 0f, 17f), new Vector3(3.55f, 0.42f, 30f), new Vector3(3.72f, -0.4f, 30f), new Vector3(3.89f, 0.1f, 32f), new Vector3(4.08f, -0.12f, 40f) };
    foreach (float a in new[] { -0.72f, -0.36f, 0f, 0.36f, 0.72f }) shots.Add(new Vector3(5.85f, a, 10f)); for (int k = 0; k < 4; k++) shots.Add(new Vector3(6.4f + 0.017f * k, 0.3f + new[] { 0f, 0.09f, -0.07f, 0.04f }[k], 10f)); foreach (float a in new[] { -0.72f, -0.36f, 0f, 0.36f, 0.72f }) shots.Add(new Vector3(7.6f, a, 15f));  // the bursts
    if (one) { shots.Clear(); shots.Add(new Vector3(0.8f, -0.5f, 12f)); shots.Add(new Vector3(1.05f, 0.36f, 12f)); foreach (float a in new[] { -0.72f, -0.36f, 0f, 0.36f, 0.72f }) shots.Add(new Vector3(1.45f, a, 10f)); foreach (float a in new[] { -0.4f, 0f, 0.4f }) shots.Add(new Vector3(2.6f, a, 15f)); shots.Add(new Vector3(3.35f, 0.42f, 20f)); shots.Add(new Vector3(3.5f, -0.4f, 20f)); shots.Add(new Vector3(3.65f, 0.1f, 20f)); shots.Add(new Vector3(3.85f, -0.12f, 40f)); }
    const float speed = 380f, far = 190f; float hitR = me.Def.BodyR + Game.ParryReachOf(me) + 6f;
    var shoot = typeof(Game).GetMethod("SpawnBullet", inst); var acting = typeof(Game).GetField("actingEnemy", inst); var set = new Action<string, object>((k, v) => typeof(ArenaApp).GetField(k, f2).SetValue(app, v));
    int n = 0, sent = 0, perfects = me.Run.PerfectParries; bool whole = false; float hpWas = me.ParryHp; bool wasUp = false; var steps = new List<string>(); string say = ""; Input.mousePosition = new Vector3(1275f, 5f, 0f);
    for (int i = -36; i < to; i++) {
      float t = i / 60f; g.State = MatchState.Fighting; me.InvulnT = 0f; me.Hp = me.MaxHp; me.Flash = 0f; foreach (var id in g.Enemies.Keys.ToList()) if (!foes.ContainsKey(g.Enemies[id])) g.Enemies.Remove(id);
      foreach (var e in foes.Keys) { e.FireT = 99f; e.Hp = e.MaxHp; e.Pos = e.Disp = foes[e]; }
      while (sent < shots.Count && t >= shots[sent].x - (far - hitR) / speed) { var s = shots[sent++]; V2 d = V2.FromAngle(aim + s.y); acting.SetValue(g, foe); shoot.Invoke(g, new object[] { (byte)10, home + d * far, d * -speed, 0f, 3f, s.z, 0, false, 0f }); acting.SetValue(g, null); }
      bool hold = t >= 0.4f && t < 2f || t >= 2.52f && t < 4.35f || t >= 5.4f && t < 6.9f || t >= 7.44f; HostInput = () => new PlayerInput { AimAt = home + V2.FromAngle(aim) * 220f, Parry = hold };
      if (one) hold = t >= 0.3f && t < 1.85f || t >= 2.45f && t < 4.2f; if (!one && t >= 5.15f && !whole) { whole = true; me.ParryBroken = 0f; me.ParryHp = hpWas = Game.ParryMax(me); ArenaApp.pkBreakAt = -9f; ArenaApp.pkHits.Clear(); say = ""; }  // (whole again, for the bursts)
      var coming = g.Bullets.Values.Where(b => b.Owner == 0 && b.Pos.DistanceTo(home) < 75f).ToDictionary(b => b.Id, b => b.Pos);
      Step(host); g.Orbs.Clear(); g.Coins.Clear(); g.Loots.Clear(); me.Pos = me.Disp = home;
      float now = ArenaApp.pkNow = t; bool isUp = me.ParryActive; if (isUp && !wasUp) { ArenaApp.pkUpAt = now; say = "Raised"; } if (!isUp && wasUp) { ArenaApp.pkDownAt = now; if (me.ParryBroken > 0f) { ArenaApp.pkBreakAt = now; say = "Broken"; } else say = "Lowered"; } ArenaApp.pkIsUp = wasUp = isUp;
      if (me.ParryHp < hpWas - 0.5f || me.Run.PerfectParries > perfects) { bool perfect = me.Run.PerfectParries > perfects; ArenaApp.pkHpWas = hpWas / Game.ParryMax(me); var met = coming.Where(b => !g.Bullets.ContainsKey(b.Key)).Select(b => (b.Value - home).Angle).ToList(); ArenaApp.PkNote(met, aim, perfect); if (say != "Broken") say = (perfect ? "Perfect parry" : "Block") + ((one ? t > 1.3f && t < 3f : t > 5.2f) ? ": a burst" : ""); } hpWas = me.ParryHp; perfects = me.Run.PerfectParries;
      ArenaApp.pkDiscWas = ArenaApp.pkDisc; float want = 0f, nearest = 78f; foreach (var b in g.Bullets.Values) if (b.Owner == 0) nearest = Math.Min(nearest, b.Pos.DistanceTo(home)); float off = 9f; if (nearest < 78f) foreach (var b in g.Bullets.Values) if (b.Owner == 0 && b.Pos.DistanceTo(home) < nearest + 8f) { float w2 = MathX.WrapPi((b.Pos - home).Angle - aim); if (Math.Abs(w2 - ArenaApp.pkDisc) < off) { off = Math.Abs(w2 - ArenaApp.pkDisc); want = w2; } }
      if (nearest >= 78f) foreach (var h in ArenaApp.pkHits) if (h.Lead && now - h.At < 0.13f) want = MathX.WrapPi(h.Ang - aim); ArenaApp.pkDisc += (want - ArenaApp.pkDisc) * (want == 0f ? 0.16f : 0.42f);  // (the Buckler goes to meet the nearest shot)
      Time.time += 1f / 60f; Time.unscaledTime += 1f / 60f; Time.deltaTime = Time.unscaledDeltaTime = 1f / 60f; Time.frameCount++;
      set("camZoom", zoom); set("camFocus", home + V2.FromAngle(aim) * 40f + new V2(0f, -18f)); set("tdLean", V2.Zero); set("aimLine", false); set("trauma", 0f);
      if (only != null ? only.Contains(i) : i >= from && (i - from) % every == 0) { GpuRecord(name + "-" + n++.ToString("0000"), true, frame); steps.Add(say); } else { Graphics.Card = (m, x, y, z) => { }; frame(); Graphics.Card = null; }
      GL.Tris.Clear(); GUI.Log.Clear();
    }
    File.WriteAllLines(name + ".steps", steps); Console.Error.WriteLine("{0} frames, {1} hits", n, ArenaApp.pkCount); Environment.Exit(0); return true;
  }
}
