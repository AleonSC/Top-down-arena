using System; using System.Collections.Generic; using System.IO; using System.Linq; using System.Reflection; using Arena; using UnityEngine;
// CHALKMOCK=<look>[,<every>] (GPU=1 VIEW=3d; chalkmock.sh runs it): the Spirit Chalk's rework acted out by the real figure, ally and enemies in the real arena, with the game's 3D
// draw code (Docs/SpiritChalkRework.md says what each look is). A mockup: no rules are played. Fire: draw, snap, rise. Alt: whale, door, dust. today and today-alt are the game's own, played by the game.
// The game has none of it: chalkmock.sh compiles copies of WorldRenderer.cs and SummonerMoves.cs that call DrawChalkMock and ScPlay. The small helpers (RoS, RoL, RoOut, RoPop, RoHealed...) are ShotOrbMock.cs's.
namespace Arena {
  public partial class ArenaApp {
    public static bool scQuiet = true; public static string scLook; public static float scT; public static V2 scHome; static KtClip scMove;
    static readonly Rgba ScCore = new Rgba(0.93f, 0.98f, 1f), ScGlow = new Rgba(0.42f, 0.72f, 1f), ScDeep = new Rgba(0.2f, 0.42f, 0.95f), ScFill = new Rgba(0.13f, 0.27f, 0.62f), ScDust = new Rgba(0.8f, 0.89f, 1f);
    static Vector3 Sc(V2 p, float z) => new Vector3(scHome.X + p.X, scHome.Y + p.Y, z);
    static Vector3 ScV(float x, float y, float z) => new Vector3(x, y, z);

    // ---- what the body does (SummonerMoves.cs's language)
    static readonly Dictionary<string, string> ScClips = new Dictionary<string, string> {
      ["draw"] = "h 0 12 13 24,.09 17 -9 20,.19 23 8 19,.26 19 15 40,.44 18 14 35,.62 15 17 24,.7 15 17 20,.8 23 -2 19,.87 16 -13 40,1.06 16 -9 34,1.22 17 13 20,1.45 23 -6 18,1.52 15 3 26,1.6 5 8 54,1.96 5 8 52,2.05 12 8 46,2.45 12 13 24"
        + "|b 0 10 46,.09 -46 -40,.19 18 -38,.26 34 52,.44 30 44,.62 50 -20,.7 52 -40,.8 -4 -40,.87 -44 52,1.06 -32 44,1.22 38 -50,1.45 -34 -46,1.52 0 10,1.6 0 86,1.96 0 82,2.45 10 46"
        + "|l 0 7 -13 24,.09 12 -13 30,.26 -6 -17 28,.5 0 -15 26,.7 14 -12 30,.87 -2 -17 30,1.06 2 -16 28,1.22 14 4 26,1.6 3 -4 44,1.96 3 -6 42,2.45 7 -13 24|g 1.12 0,1.22 1,2 1,2.2 0"
        + "|c 0 1,.09 7,.19 8,.26 0,.5 2,.7 8,.8 8,.87 0,1.06 2,1.22 10,1.45 12,1.6 -2,1.96 1,2.45 1|n 0 5,.09 24,.19 26,.26 -6,.5 4,.7 26,.8 26,.87 -6,1.06 4,1.22 30,1.45 34,1.6 -16,1.96 -8,2.06 10,2.45 5|w 0 8,.09 -32,.26 28,.5 24,.7 34,.87 -30,1.06 -16,1.22 30,1.45 -28,1.6 0,2.45 8"
        + "|u .2 0,.28 4,.38 0,.81 0,.89 4,.99 0,1.5 0,1.62 8,1.78 0|R 0 -3 6,.09 -6 7,.26 6 7,.7 8 8,.87 -5 7,1.22 -9 9,1.6 -6 8,2 -6 8,2.45 -3 6|L 0 4 -6,.09 8 -7,.26 -6 -7,.7 -6 -7,.87 7 -7,1.22 11 -8,1.6 7 -8,2 7 -8,2.45 4 -6|e 0 .5,.09 1,1.7 1,2.3 .2|E 1.5 0,1.6 1,1.8 0",
      ["snap"] = "h 0 12 13 24,.08 24 -12 22,.2 14 18 24,.28 4 16 46,.34 22 8 20,.5 19 10 24,.6 22 14 22,.72 14 -14 24,.8 4 -9 46,.86 22 2 20,1.02 18 6 24,1.14 15 16 22,1.5 15 16 22,1.58 6 6 56,1.66 21 3 20,1.95 20 4 20,2.4 12 13 24"
        + "|b 0 10 46,.08 -38 -30,.2 48 -20,.28 20 70,.34 4 -30,.5 8 10,.6 40 -30,.72 -46 -20,.8 -20 70,.86 0 -30,1.02 6 20,1.14 70 -36,1.5 70 -36,1.58 0 88,1.66 0 84,1.95 0 84,2.4 10 46"
        + "|l 0 7 -13 24,.08 20 -10 22,.2 23 -13 20,.34 0 -16 28,.6 21 10 20,.72 23 12 19,.86 0 -16 28,1.14 -4 -18 34,1.5 -4 -18 34,1.58 4 -2 46,1.66 19 -4 24,1.95 18 -5 24,2.4 7 -13 24|g 1.52 0,1.58 1,1.95 1,2.1 0"
        + "|c 0 1,.08 7,.2 6,.28 1,.34 9,.5 3,.6 7,.72 6,.8 1,.86 9,1.02 3,1.14 9,1.5 9,1.58 -3,1.66 13,1.95 10,2.4 1|n 0 5,.08 24,.2 8,.28 -10,.34 26,.5 10,.6 24,.72 8,.8 -10,.86 26,1.02 10,1.14 18,1.5 18,1.58 -16,1.66 32,1.95 24,2.4 5|w 0 8,.08 -30,.2 34,.34 -12,.6 28,.72 -34,.86 12,1.14 26,1.5 26,1.6 0,2.4 8"
        + "|y 1.1 0,1.2 -60,1.44 -320,1.52 -360|u 1.5 0,1.58 10,1.66 0|R 0 -3 6,.2 -9 8,.34 7 7,.72 8 8,.86 -6 7,1.14 -4 9,1.66 -7 9,2 -7 9,2.4 -3 6|L 0 4 -6,.2 9 -7,.34 -6 -7,.72 -8 -7,.86 8 -7,1.14 4 -9,1.66 9 -9,2 9 -9,2.4 4 -6|e 0 .5,.08 1,1.9 1,2.3 .2",
      ["rise"] = "h 0 12 13 24,.1 20 12 20,.28 23 0 19,.45 24 -10 20,.62 23 0 19,.8 22 12 19,1.0 25 6 20,1.15 25 -8 20,1.3 24 2 20,1.42 21 8 18,1.5 18 8 15,1.6 4 8 55,2.1 4 8 54,2.55 12 13 24"
        + "|b 0 10 46,.1 24 -42,.45 -26 -40,.8 28 -42,1.15 -20 -38,1.42 8 -44,1.5 6 -50,1.6 0 84,2.1 0 82,2.55 10 46|l 0 7 -13 24,.1 -5 -17 31,.45 2 -18 30,.8 -7 -17 32,1.15 2 -18 30,1.42 12 -2 24,1.6 2 -4 46,2.1 2 -5 46,2.55 7 -13 24|g 1.38 0,1.46 1,2.1 1,2.3 0"
        + "|c 0 1,.1 7,1.4 8,1.5 13,1.6 -2,2.1 0,2.55 1|n 0 5,.1 28,1.4 30,1.5 40,1.6 -18,2.1 -10,2.55 5|w 0 8,.1 14,.45 -20,.8 18,1.15 -14,1.42 6,1.6 0,2.55 8|s .1 3,.45 -5,.8 5,1.15 -4,1.42 0|u 1.5 0,1.62 9,1.8 0|R 0 -3 6,.1 -8 8,2.1 -8 8,2.55 -3 6|L 0 4 -6,.1 11 -7,2.1 11 -7,2.55 4 -6|e 0 .5,.1 1,2.1 1,2.5 .2|E 1.5 0,1.6 1,2 0",
      ["whale"] = "h 0 12 13 24,.1 17 15 20,.46 17 15 20,.56 5 8 56,.64 21 4 19,.76 20 5 20,.9 4 9 55,1.34 4 9 57,1.42 21 6 26,1.75 18 9 24,2.3 12 13 24|b 0 10 46,.1 60 -34,.46 60 -34,.56 0 88,.64 0 86,.76 0 84,.9 10 88,1.34 10 96,1.42 4 6,1.75 8 24,2.3 10 46"
        + "|l 0 7 -13 24,.1 -4 -18 34,.46 -4 -18 34,.56 4 -3 46,.64 18 -4 24,.76 16 -6 26,.9 4 -14 55,1.34 4 -14 58,1.42 22 -9 22,1.75 16 -11 24,2.3 7 -13 24|g .48 0,.56 1,.72 1,.8 0|y .06 0,.14 -50,.4 -320,.48 -360"
        + "|c 0 1,.1 9,.46 9,.56 -3,.64 13,.76 9,.9 -1,1.34 -2,1.42 10,1.75 6,2.3 1|n 0 5,.1 18,.46 18,.56 -14,.64 32,.76 18,.9 -16,1.34 -20,1.42 30,1.75 14,2.3 5|w 0 8,.1 24,.46 24,.56 0,2.3 8|u .48 0,.56 10,.64 0,.84 0,.95 5,1.3 5,1.42 0|R 0 -3 6,.64 -7 9,1.75 -7 9,2.3 -3 6|L 0 4 -6,.64 9 -9,1.75 9 -9,2.3 4 -6|e 0 .5,.1 1,1.5 1,2 .2|E .8 0,.9 1,1.42 1,1.6 0",
      ["door"] = "h 0 12 13 24,.08 20 -10 18,.18 18 -8 48,.27 18 10 48,.36 20 12 18,.44 10 12 26,.58 10 12 26,.66 -2 15 30,.9 4 14 28,1.5 10 13 25,2.1 12 13 24|b 0 10 46,.08 -24 -34,.18 -20 42,.27 20 42,.36 24 -34,.44 40 20,.66 70 30,1 30 40,2.1 10 46"
        + "|l 0 7 -13 24,.1 2 -17 28,.36 0 -16 28,.44 23 -5 30,.52 24 -3 30,.58 10 -12 34,.66 -8 -18 34,1 2 -16 28,2.1 7 -13 24|c 0 1,.08 8,.18 -1,.27 -1,.36 8,.44 2,.58 3,.66 2,.9 6,2.1 1|n 0 5,.08 22,.18 -2,.27 -2,.36 24,.44 20,.58 4,.66 -24,.78 -20,1 12,2.1 5|w 0 8,.08 -18,.27 16,.36 20,.44 -10,.66 24,2.1 8"
        + "|R 0 -3 6,.36 -4 7,.44 9 5,.58 2 5 8,.65 24 3 24,.74 24 3 24,.9 12 7 0,1.5 8 7,2.1 -3 6|L 0 4 -6,.36 6 -7,.44 -9 -6,.58 -5 -6,.65 -7 -6,.9 -9 -7,1.5 -7 -7,2.1 4 -6|u .62 0,.67 4,.78 0|e 0 .5,.08 1,.5 1,1 .2",
      ["dust"] = "h 0 12 13 24,.08 20 -14 20,.2 25 2 20,.3 18 20 20,.4 6 15 34,.47 2 15 36,.53 23 3 31,.8 22 5 30,1.2 15 11 26,1.6 12 13 24|b 0 10 46,.08 -66 -36,.2 0 -36,.3 66 -34,.4 80 40,.47 86 50,.53 62 62,.8 56 60,1.6 10 46"
        + "|l 0 7 -13 24,.08 2 -18 30,.3 16 -8 30,.4 2 -18 36,.47 -1 -19 37,.53 23 -2 31,.8 22 -5 31,1.2 12 -12 27,1.6 7 -13 24|c 0 1,.08 8,.3 8,.47 1,.53 7,.8 5,1.6 1|n 0 5,.08 26,.3 24,.47 -12,.53 26,.8 20,1.6 5|w 0 8,.08 -40,.3 42,.47 20,.53 -4,1.6 8|u .44 0,.5 4,.55 0|R 0 -3 6,.3 -7 8,.53 9 7,.8 9 7,1.6 -3 6|L 0 4 -6,.3 8 -7,.53 -8 -7,.8 -8 -7,1.6 4 -6|e 0 .5,.08 1,.5 1,1 .2|E .3 0,.45 1,.56 1,.9 0" };

    /// SummonerMoves.cs, after SmWatch: this look's move, at its own time.
    void ScPlay(Player p, SmBody b, float now) {
      if (scLook == null || p.Weapon.Id != WeaponId.SpiritChalk || !ScClips.ContainsKey(scLook)) return;
      if (scMove == null) scMove = new KtClip(ScClips[scLook]);
      if (b.Disp.DistanceTo(p.Disp) > 100f) { b.Disp = p.Disp; b.Head.Clear(); b.Left.Clear(); }
      SmUnder(p, b, SmKitOf(p.Weapon.Id), now, b.K.From); b.Clip = scMove; b.Move = SmMove.Alt; b.Pace = 1f; b.At = now - scT; b.ActedAt = now;
    }
    /// Where the brush's tip is.
    Vector3 ScTip() { var p = game.Me; if (!SmOn(p)) return Sc(V2.Zero, 30f); var v = SmBodyOf(p).K.Now; return KtAt(v, p.Disp, p.Aim, HeroUnit(p), KtV(v, KtHand) + KtWay(v[KtBlade], v[KtBlade + 1]) * 21f); }

    // ---- when and where
    public static float ScEnd => scLook == "draw" ? 2.75f : scLook == "snap" ? 2.5f : scLook == "rise" ? 2.75f : scLook == "whale" ? 2.45f : scLook == "door" ? 2.25f : 1.95f;
    public static float[] ScStops => scLook == "draw" ? new[] { 0.42f, 0.03f, 1.0f, 0.03f, 1.98f, 0.09f } : scLook == "snap" ? new[] { 0.35f, 0.05f, 0.87f, 0.05f, 1.67f, 0.09f } : scLook == "rise" ? new[] { 1.6f, 0.04f, 2.0f, 0.07f } : scLook == "whale" ? new[] { 0.67f, 0.04f, 1.43f, 0.1f } : scLook == "door" ? new[] { 0.66f, 0.08f } : new[] { 0.53f, 0.07f };
    public static float[] ScShakes => scLook == "draw" ? new[] { 0.42f, 2f, 1.0f, 2f, 1.62f, 4f, 1.98f, 10f } : scLook == "snap" ? new[] { 0.35f, 4f, 0.87f, 4f, 1.67f, 10f } : scLook == "rise" ? new[] { 1.6f, 4f, 2.0f, 9f } : scLook == "whale" ? new[] { 0.67f, 6f, 1.43f, 13f } : scLook == "door" ? new[] { 0.66f, 8f } : new[] { 0.53f, 7f };
    public static bool ScHidden(float t) => scLook == "door" && t > 0.53f && t < 0.62f;
    public static V2 ScBody(float t) => scLook == "door" ? new V2(t < 0.56f ? 34f * RoS(t, 0.42f, 0.54f) : 258f + 26f * RoOut(t, 0.6f, 0.86f), 0f) : scLook == "dust" ? new V2(10f * RoOut(t, 0.47f, 0.56f), 0f) : V2.Zero;
    public static readonly Dictionary<string, V2> ScLookAt = new Dictionary<string, V2> { ["draw"] = new V2(160f, -6f), ["snap"] = new V2(140f, -4f), ["rise"] = new V2(155f, -4f), ["whale"] = new V2(140f, -24f), ["door"] = new V2(150f, 0f), ["dust"] = new V2(130f, 0f) };
    static V2 ScMateAt => scLook == "draw" ? new V2(112f, 96f) : scLook == "snap" ? new V2(106f, 70f) : scLook == "rise" ? new V2(70f, 56f) : scLook == "whale" ? new V2(64f, 76f) : scLook == "door" ? new V2(-34f, 44f) : new V2(84f, 78f);
    public static V2 ScMate(float t) { if (scLook != "door") return ScMateAt; if (t < 1.3f) return V2.Lerp(ScMateAt, new V2(32f, 2f), RoS(t, 0.85f, 1.3f)); return V2.Lerp(new V2(250f, 2f), new V2(262f, 52f), RoS(t, 1.3f, 1.65f)); }
    public static float[] ScHeals => scLook == "draw" ? new[] { 1.06f } : scLook == "snap" ? new[] { 0.9f, 1.3f, 1.7f } : scLook == "rise" ? new[] { 0.5f, 1.0f, 1.64f } : scLook == "whale" ? new[] { 1.55f, 1.95f } : scLook == "door" ? new[] { 1.36f } : new[] { 0.68f };
    public static readonly Dictionary<string, V2[]> ScFoes = new Dictionary<string, V2[]> {
      ["draw"] = new[] { new V2(158f, -40f), new V2(226f, 24f), new V2(290f, -22f) }, ["snap"] = new[] { new V2(148f, -42f), new V2(200f, -3f), new V2(252f, 34f), new V2(254f, -40f) },
      ["rise"] = new[] { new V2(150f, -46f), new V2(200f, 26f), new V2(262f, -24f), new V2(284f, 8f) }, ["whale"] = new[] { new V2(160f, -52f), new V2(246f, -48f), new V2(262f, 34f), new V2(176f, 50f) },
      ["door"] = new[] { new V2(196f, -48f), new V2(312f, -36f), new V2(322f, 8f), new V2(306f, 48f) }, ["dust"] = new[] { new V2(134f, -54f), new V2(178f, 2f), new V2(160f, 56f), new V2(232f, -34f) } };
    static Vector3 ScFly(Vector3 at, V2 by, float t, float t0, float high, float over = 0.55f) => at + new Vector3(by.X, by.Y, 0f) * RoOut(t, t0, t0 + over) + new Vector3(0f, 0f, high * Mathf.Sin(MathX.Pi * RoL(t, t0, t0 + over * 0.95f)));
    /// Where foe k is (z: off the floor), and what of it is lit.
    public static Vector3 ScFoe(int k, float t, out bool flash, out bool stun) {
      V2 s = ScFoes[scLook][k]; var p = new Vector3(s.X, s.Y, 0f); float fl = 99f; stun = false; Func<V2, V2> from = c => { var d = s - c; return d.Length < 1f ? new V2(1f, 0f) : d.Normalized(); };
      Action<float> hit = at => { if (t >= at) fl = Mathf.Min(fl, t - at); };
      switch (scLook) {
        case "draw": { if (k < 2) { float h = k == 0 ? 0.42f : 0.54f; hit(h); p.x += 9f * RoOut(t, h, h + 0.15f); } float b = 1.0f + 0.14f * k; hit(b); p.x += 8f * RoOut(t, b, b + 0.15f); hit(1.98f); p = ScFly(p, from(new V2(206f, 0f)) * 52f, t, 1.98f, 54f); break; }
        case "snap": { bool a = k <= 2, b = k == 1 || k == 3; if (a) { hit(0.35f); p = ScFly(p, V2.Zero, t, 0.35f, 15f, 0.26f); } if (b) { hit(0.87f); p = ScFly(p, V2.Zero, t, 0.87f, 15f, 0.26f); } stun = t > 0.4f && a && t < 1.67f; hit(1.67f); p = ScFly(p, V2.Zero, t, 1.67f, 62f, 0.62f); break; }
        case "rise": { float on = ScRiseAt(k < 2 ? ScNear(s) : 0.8f); if (k < 2 && t > on && t < 1.5f && MathX.Fmod(t + k * 0.07f, 0.2f) < 0.06f) fl = 0f; float up = k < 2 ? ScRiseUp(ScNear(s)) : 2.0f; hit(up); p = ScFly(p, k < 2 ? V2.Zero : from(new V2(272f, -8f)) * 20f, t, up, k < 2 ? 40f : 66f, 0.58f); stun = k >= 2 && t > 1.42f && t < 2f; break; }
        case "whale": { V2 c = ScSea; hit(0.72f); var d = s - c; if (t < 1.43f) { p.z = 58f * Mathf.Sin(MathX.Pi * RoL(t, 0.72f, 1.34f)); p.x = c.X + d.X * (1f - 0.18f * RoL(t, 0.72f, 1.3f)); p.y = c.Y + d.Y * (1f - 0.18f * RoL(t, 0.72f, 1.3f)); } else { p.x = c.X + d.X * 0.82f; p.y = c.Y + d.Y * 0.82f; p = ScFly(p, d.Normalized() * 66f, t, 1.43f, 34f, 0.5f); } hit(1.43f); stun = t > 0.72f; break; }
        case "door": if (k > 0) { hit(0.66f + 0.03f * k); p = ScFly(p, new V2(62f, (s.Y) * 0.5f), t, 0.66f + 0.02f * k, 30f, 0.5f); } break;
        case "dust": { float at = 0.53f + (s.X - 20f) / 900f; hit(at); p.x += 20f * RoOut(t, at, at + 0.3f); stun = t > at; if (t > at) p.y += 1.3f * Mathf.Sin(t * 16f + k); break; }
      }
      flash = fl < 0.1f; return p;
    }

    // ---- pieces
    /// A hand redraws it eight times a second: how far this point is off just now.
    static float ScBoil(int i, float by) => (Hash01(i * 31 + 17 * (int)(scT * 8f) + 5) - 0.5f) * 2f * by;
    /// A line of chalk in the air.
    void ScLine(Vector3 a, Vector3 b, float w, float al, Rgba col) { if (al <= 0.01f) return; EfStick(a, b, w * 3.4f, w * 3.4f, ScGlow.WithAlpha(0.2f * al), ScGlow.WithAlpha(0.2f * al)); EfStick(a, b, w, w, col.WithAlpha(0.96f * al), col.WithAlpha(0.96f * al)); }
    /// A stroke on the floor, along `way` from u0 to u1.
    void ScStroke(Func<float, V2> way, float u0, float u1, int n, float w, float al, Rgba core, int seed = 0) {
      if (u1 <= u0 || al <= 0.01f) return; V2 mid = scHome + way((u0 + u1) * 0.5f); EfBegin(mid); EfDown(); n = Mathf.Max(2, Mathf.CeilToInt(n * (u1 - u0)));
      for (int pass = 0; pass < 2; pass++) { V2 q = scHome + way(u0); for (int i = 1; i <= n; i++) { V2 p = scHome + way(Mathf.Lerp(u0, u1, i / (float)n)) + new V2(ScBoil(i + seed, 0.7f), ScBoil(i + seed + 90, 0.7f)); Line(q, p, pass == 0 ? w * 3.6f : w * (0.8f + 0.35f * Hash01(i * 7 + seed)), pass == 0 ? ScGlow.WithAlpha(0.2f * al) : core.WithAlpha(0.95f * al)); q = p; } }
      EfUp(); EfEnd();
    }
    /// A grain of chalk.
    void ScChip(Vector3 p, float s, float a, int i) { if (a <= 0.02f || s < 0.2f) return; p.z = Mathf.Max(1f, p.z); Vector3 d = RoFace(i * 1.9f + scT * 5f) * s; EfStick(p - d, p + d, s, s * 0.7f, ScCore.WithAlpha(a), ScDust.WithAlpha(a)); }
    /// The chalk where it draws.
    void ScPen(Vector3 p) { EfPuff(RoXY(p), p.z, 9f, ScGlow.WithAlpha(0.45f)); EfPuff(RoXY(p), p.z, 3.6f, ScCore); for (int i = 0; i < 5; i++) { float u = MathX.Fmod(scT * 5f + RoH(i), 1f); V2 d = V2.FromAngle(RoH(i + (int)(scT * 5f + RoH(i)) * 7) * MathX.Tau); ScChip(p + new Vector3(d.X * 16f * u, d.Y * 14f * u, 22f * u * (1.2f - u)), 1.8f, 1f - u, i); } }
    /// A wall of it between two places, its two ends as high as they are.
    void ScWall(V2 a, V2 b, float za, float zb, Rgba low, Rgba high) { EfSolidAt((a + b) * 0.5f); Color l = EfInk(low), h = EfInk(high); EfQuadCam(EfCam(Ro(a, 0.5f)), EfCam(Ro(b, 0.5f)), EfCam(Ro(b, zb)), EfCam(Ro(a, za)), l, l, h, h); EfSolidDone(); }
    void ScPuffs(Vector3 at, float r, float age, int n, int seed, float life = 0.55f) { if (age < 0f || age > life) return; float k = age / life; for (int i = 0; i < n; i++) { V2 d = V2.FromAngle(RoH(i + seed) * MathX.Tau); float far = r * (0.35f + 0.8f * RoH(i + seed + 20)) * RoOut(k, 0f, 1f); EfPuff(new V2(at.x + d.X * far, at.y + d.Y * far), at.z + 5f + 22f * RoH(i + seed + 40) * k, r * (0.2f + 0.3f * k), ScDust.WithAlpha(0.34f * (1f - k))); ScChip(at + new Vector3(d.X, d.Y, 0f) * (far * 1.5f) + new Vector3(0f, 0f, 6f + 70f * RoH(i + seed + 60) * k * (1.4f - k)), 2f * (1f - 0.5f * k), 1f - k, i); } }
    /// A hit: a burst of chalk strokes.
    void ScHit(Vector3 p, float r, float age) {
      if (age < 0f || age > 0.24f) return; float k = age / 0.24f; EfPuff(RoXY(p), p.z, r * 0.8f * (1f - k), ScCore.WithAlpha(0.8f)); RoHoop(p, r * (0.5f + 1.2f * RoOut(k, 0f, 1f)), 0f, MathX.Pi / 2f - 0.64f, 2.6f * (1f - k) + 0.3f, ScGlow.WithAlpha(1f - k), 20);
      for (int i = 0; i < 9; i++) { Vector3 d = RoFace(i * MathX.Tau / 9f + p.x); EfStick(p + d * (r * (0.5f + 1.2f * k)), p + d * (r * (0.9f + 1.9f * RoOut(k, 0f, 1f))), 3.2f * (1f - k), 0.6f, ScCore.WithAlpha(1f - k), ScGlow.WithAlpha(1f - k)); }
    }
    /// A big one landing on the floor.
    void ScBurst(V2 c, float R, float age, int seed, float high = 1f) {
      if (age < 0f || age > 1f) return; V2 at = scHome + c; float e = RoOut(age, 0f, 0.32f), k = RoL(age, 0f, 0.46f), f = 1f - RoL(age, 0.1f, 1f);
      EfBegin(at); EfDown(); FanGradient(at, R, ScCore.WithAlpha(0.5f * f), ScDeep.WithAlpha(0.14f * f), 40); Arc(at, R, 2.4f, ScCore.WithAlpha(0.85f * f), 56); if (k < 1f) Arc(at, R * e, 7f * (1f - k) + 1.5f, ScCore.WithAlpha(1f - k), 56);
      for (int i = 0; i < 20; i++) { V2 d = V2.FromAngle((i + 0.6f * RoH(i + seed)) * MathX.Tau / 20f); float a = R * (0.3f + 0.2f * RoH(i + seed + 9)), b = R * (0.6f + 0.5f * RoH(i + seed + 19)) * e; if (b > a) Line(at + d * a, at + d * b, 3f, ScCore.WithAlpha(0.8f * f)); } EfUp();
      if (k < 1f) { EfWave(at, R * e, 58f * high * (1f - k) + 4f, ScCore.WithAlpha(0.85f * (1f - k)), 52); EfWave(at, R * 0.6f * e, 84f * high * (1f - k), ScGlow.WithAlpha(0.7f * (1f - k)), 44); } EfEnd();
      ScPuffs(Sc(c, 4f), R * 0.8f, age, 16, seed, 0.95f);
      for (int i = 0; i < 24; i++) { float an = RoH(i + seed + 9) * MathX.Tau, life = 0.5f + 0.5f * RoH(i + seed + 57); if (age > life) continue; float u = age / life; ScChip(Sc(c + V2.FromAngle(an) * (R * (0.3f + 0.9f * RoH(i + seed + 31)) * RoOut(u, 0f, 1f)), 8f + (190f * high * RoH(i + seed + 77)) * u * (1f - u) * 2f), 3.2f * (1f - 0.5f * u), 1f - u * u, i); }
    }

    // ---- the drawings: strokes, each point (ahead, to its right, up), the first ones filled in
    sealed class ScArt { public readonly List<Vector3[]> Lines = new List<Vector3[]>(); public readonly List<bool> Fill = new List<bool>(); public readonly List<float> W = new List<float>(); public void Add(bool fill, float w, params float[] q) { var v = new Vector3[q.Length / 3]; for (int i = 0; i < v.Length; i++) v[i] = new Vector3(q[i * 3], q[i * 3 + 1], q[i * 3 + 2]); Lines.Add(v); Fill.Add(fill); W.Add(w); } }

    static ScArt ScCrane(float flap) {
      var a = new ScArt(); float c = Mathf.Cos(flap), s = Mathf.Sin(flap), c2 = Mathf.Cos(flap * 1.35f - 0.15f), s2 = Mathf.Sin(flap * 1.35f - 0.15f);
      a.Add(false, 1.8f, -14, 2, -1, -28, 2, -3, -42, 2, -1); a.Add(false, 1.8f, -14, -2, 0, -28, -2, -1, -41, -2, 2);
      for (int k = -1; k <= 1; k += 2) { a.Add(true, 2.2f, 8, 0, 5, 9, k * 18 * c, 5 + 18 * s, -3, k * 46 * c2, 5 + 46 * s2, -12, k * 34 * c2, 3 + 33 * s2, -13, k * 20 * c, 3 + 18 * s, -12, 0, 4, 8, 0, 5); a.Add(false, 1.3f, 4, k * 16 * c, 5 + 16 * s, -9, k * 34 * c2, 4 + 34 * s2); a.Add(false, 1.3f, 0, k * 10 * c, 5 + 10 * s, -11, k * 24 * c, 4 + 22 * s); }
      a.Add(true, 2.2f, 38, 0, 15, 27, 0, 19, 20, 0, 15, 12, 0, 8, 0, 0, 6, -14, 0, 6, -28, 0, 11, -16, 0, 0, 0, 0, -5, 11, 0, 1, 20, 0, 9, 26, 0, 14, 38, 0, 15); a.Add(false, 2.6f, 25, 0, 17, 26.5f, 0, 17);
      return a;
    }
    /// A four-legged one: run -1 gathered, 1 stretched; cat: a tiger, or a fox; jaw 0-1 open.
    static ScArt ScBeast(float run, bool cat, float jaw) {
      var a = new ScArt(); float ar = -run * 3f, th = cat ? 4.2f : 2.6f, deep = cat ? 3f : 1f;
      for (int k = -1; k <= 1; k += 2) {  // (the far legs first)
        float r = Mathf.Clamp(run + k * 0.25f, -1.2f, 1.2f), y = k * 4.5f, lift = 6f * Mathf.Abs(r), fx = 16 + 17 * r, bx = -15 - 19 * r, kx = 17 + 9 * r, hx = -19 - 6 * r, w = cat ? 2.3f : 1.9f;
        a.Add(true, w, 11, y, 3, kx - th, y, -6 + lift * 0.5f, fx - th * 0.7f, y, -15 + lift, fx - 1, y, -19 + lift, fx + 8, y, -19 + lift, fx + 8, y, -16 + lift, fx + th * 0.8f, y, -14 + lift, kx + th, y, -5 + lift * 0.5f, 21, y, 6);
        a.Add(true, w, -22, y, 9, hx - th, y, -3 + lift * 0.3f, hx - 1 - th * 0.4f, y, -9 + lift * 0.6f, bx - th * 0.5f, y, -16 + lift, bx, y, -19 + lift, bx + 8, y, -19 + lift, bx + 8, y, -16 + lift, bx + th, y, -13 + lift, hx + th + 1, y, -7 + lift * 0.5f, -10, y, 0);
      }
      if (cat) a.Add(false, 3.4f, -22, 0, 10, -32, 0, 7, -41, 0, 12, -46, 0, 22, -42, 0, 30, -36, 0, 29); else a.Add(true, 2f, -17, 0, 9, -27, 0, 17, -41, 0, 20, -55, 0, 13, -42, 0, 7, -28, 0, 4, -18, 0, 4);
      if (cat) a.Add(true, 2.6f, 38, 0, 13, 35, 0, 19, 29, 0, 23, 26, 0, 29, 21, 0, 24, 12, 0, 18 + ar, -4, 0, 14 + ar, -19, 0, 14, -24, 0, 7, -19, 0, 0, -6, 0, -deep, 9, 0, -deep, 19, 0, 1, 27, 0, 6, 33, 0, 9, 38, 0, 13);
      else a.Add(true, 2f, 42, 0, 9, 31, 0, 16, 28, 0, 19, 26, 0, 30, 20, 0, 19, 11, 0, 13 + ar, -4, 0, 10 + ar, -17, 0, 11, -20, 0, 4, -8, 0, -deep, 8, 0, -deep, 18, 0, 2, 28, 0, 5, 42, 0, 9);
      if (cat) { a.Add(true, 2.2f, 25, 0, 7, 31, 0, 5 - 6 * jaw, 37, 0, 8 - 9 * jaw, 33, 0, 9 - 3 * jaw, 27, 0, 10); for (int i = 0; i < 6; i++) { float x = 13 - 6 * i; a.Add(false, 2f, x, 0, 16 + ar - (i > 1 ? 2f : 0f), x - 2.5f, 0, 10 + ar * 0.6f, x - 1.5f, 0, 5); } a.Add(false, 1.8f, 24, 0, 24, 21, 0, 17); }
      a.Add(false, cat ? 3f : 2.4f, cat ? 30.5f : 30f, 0, cat ? 18.5f : 13f, cat ? 32f : 31.5f, 0, cat ? 18.5f : 13f); return a;
    }
    static ScArt ScWhale(float wag) {
      var a = new ScArt(); float f = 8f * wag;
      for (int k = -1; k <= 1; k += 2) a.Add(true, 2.4f, -58, 0, 7 + f * 0.6f, -72, k * 9, 12 + f, -86, k * 27, 17 + f * 1.3f, -74, k * 13, 7 + f, -66, 0, 5 + f * 0.8f);
      a.Add(true, 2.4f, 18, -12, -8, 2, -24, -19, -12, -30, -22, -8, -18, -14, 6, -12, -9);
      a.Add(true, 3f, 64, 0, 3, 58, 0, 14, 38, 0, 24, 8, 0, 27, -22, 0, 20, -48, 0, 9 + f * 0.4f, -64, 0, 8 + f * 0.7f, -62, 0, 3 + f * 0.7f, -44, 0, 0 + f * 0.3f, -18, 0, -11, 14, 0, -18, 42, 0, -15, 58, 0, -7, 64, 0, 3);
      for (int i = 0; i < 4; i++) a.Add(false, 1.5f, 57 - 3 * i, 0, -5 - 2.6f * i, 34 - 2 * i, 0, -8 - 2.6f * i, 6 + 2 * i, 0, -9 - 2.4f * i); a.Add(false, 2f, 63, 0, 1, 48, 0, 0, 36, 0, 3, 31, 0, 0);
      a.Add(true, 2.6f, 18, 12, -8, 2, 24, -19, -12, 30, -22, -8, 18, -14, 6, 12, -9); a.Add(false, 3.4f, 36, 0, 8, 38, 0, 8); a.Add(false, 1.3f, 32, 0, 11, 37, 0, 13, 42, 0, 11); return a;
    }
    /// A drawing at `at`, heading `to`, its nose up by `tilt`; stand 0 flat on the floor, 1 upright; shown 0-1 how much of it is drawn; gone 0-1 crumbling.
    void ScShow(ScArt art, Vector3 at, V2 to, float tilt, float size, float stand, float shown, float gone, int seed) {
      float al = 1f - gone; if (al <= 0.02f || shown <= 0f) return; to = to.Length < 0.01f ? new V2(1f, 0f) : to.Normalized(); V2 sd = to.Orthogonal(); if (sd.Y < 0f) sd = sd * -1f; float ct = Mathf.Cos(tilt), st = Mathf.Sin(tilt), cs = Mathf.Cos(stand * MathX.Pi / 2f), ss = Mathf.Sin(stand * MathX.Pi / 2f); int id = seed;
      Func<Vector3, int, Vector3> put = (q, i) => { float f = (q.x * ct - q.z * st) * size + ScBoil(i + seed, 0.55f + 7f * gone), u = (q.x * st + q.z * ct) * size + ScBoil(i + seed + 400, 0.55f + 7f * gone) + 14f * gone * RoH(i); return new Vector3(at.x + to.X * f + sd.X * q.y * size, at.y + to.Y * f + sd.Y * q.y * size - u * cs, at.z + u * ss + 1f * (1f - stand)); };
      for (int n = 0; n < art.Lines.Count; n++) {
        float q = Mathf.Clamp01(shown * (art.Lines.Count * 0.35f + 1f) - n * 0.35f); if (q <= 0f) continue; var src = art.Lines[n]; int m = src.Length; bool shut = art.Fill[n]; var way = new List<Vector3>(); int segs = m - 1;
        for (int i = 0; i < segs; i++) for (int j = 0; j < 3; j++) { Vector3 p0 = src[i > 0 ? i - 1 : shut ? m - 2 : 0], p1 = src[i], p2 = src[i + 1], p3 = src[i + 2 < m ? i + 2 : shut ? 1 : m - 1]; float u = j / 3f, u2 = u * u, u3 = u2 * u; way.Add((p1 * 2f + (p2 - p0) * u + (p0 * 2f - p1 * 5f + p2 * 4f - p3) * u2 + (p1 * 3f - p0 - p2 * 3f + p3) * u3) * 0.5f); }
        way.Add(src[m - 1]); var w = new List<Vector3>(); for (int i = 0; i < way.Count; i++) w.Add(put(way[i], shut && i == way.Count - 1 ? n * 50 : n * 50 + i)); int upto = Mathf.Max(1, Mathf.CeilToInt((w.Count - 1) * q));
        if (shut && q > 0.95f) { Vector3 mid = Vector3.zero; for (int i = 0; i < w.Count - 1; i++) mid += w[i] / (w.Count - 1f); EfSolidAt(new V2(mid.x, mid.y - 0.6f)); Color ink = EfInk(ScFill.WithAlpha(0.62f * al)), mi = EfInk(ScDeep.WithAlpha(0.55f * al)); for (int i = 0; i < w.Count - 1; i++) { if (w[i].z < 0f && w[i + 1].z < 0f) continue; EfTriCam(EfCam(ScOn(mid)), EfCam(ScOn(w[i])), EfCam(ScOn(w[i + 1])), mi, ink, ink); } EfSolidDone(); }
        for (int i = 0; i < upto; i++) { if (w[i].z < 0f || w[i + 1].z < 0f) continue; ScLine(w[i], w[i + 1], art.W[n] * Mathf.Min(1.25f, 0.6f + 0.4f * size) * (0.8f + 0.4f * Hash01(i * 13 + n)), al, ScCore); }
      }
      if (gone > 0f) for (int i = 0; i < 26; i++) { V2 d = V2.FromAngle(RoH(i + seed) * MathX.Tau); ScChip(at + new Vector3(to.X * (RoH(i + seed + 30) - 0.5f) * 80f * size + d.X * 16f * gone, to.Y * (RoH(i + seed + 30) - 0.5f) * 80f * size + d.Y * 10f * gone, (RoH(i + seed + 50) * 26f - 8f) * size + 10f - 34f * gone * gone), 2.4f * (1f - 0.5f * gone), Mathf.Sin(MathX.Pi * Mathf.Min(1f, gone + 0.1f)), i); }
    }
    static Vector3 ScOn(Vector3 v) { v.z = Mathf.Max(0.3f, v.z); return v; }
    /// What it sheds as it goes.
    void ScWake(Func<float, Vector3> way, float t, float t0, float t1, float len, int seed) { for (int i = 0; i < 20; i++) { float at = t - len * RoH(i + seed); if (at < t0 || at > t1) continue; float age = (t - at) / len; Vector3 p = way(at); ScChip(new Vector3(p.x + 12f * (RoH(i + seed + 9) - 0.5f), p.y + 10f * (RoH(i + seed + 19) - 0.5f), p.z + 16f * (RoH(i + seed + 29) - 0.4f) - 16f * age), 2.3f * (1f - age), 1f - age, i); } }
    static Vector3 ScThrough(float[][] k, float t) { int i = 0; while (i < k.Length - 2 && t >= k[i + 1][0]) i++; float u = RoL(t, k[i][0], k[i + 1][0]), u2 = u * u, u3 = u2 * u; Func<int, Vector3> at = j => { var q = k[Mathf.Clamp(j, 0, k.Length - 1)]; return Sc(new V2(q[1], q[2]), q[3]); }; Vector3 p0 = at(i - 1), p1 = at(i), p2 = at(i + 1), p3 = at(i + 2); return (p1 * 2f + (p2 - p0) * u + (p0 * 2f - p1 * 5f + p2 * 4f - p3) * u2 + (p1 * 3f - p0 - p2 * 3f + p3) * u3) * 0.5f; }

    // ---- Fire
    static readonly float[][] ScCraneWay = { new[] { 0.24f, 54f, 2f, 8f }, new[] { 0.32f, 96f, -22f, 40f }, new[] { 0.42f, 158f, -40f, 30f }, new[] { 0.54f, 226f, 22f, 32f }, new[] { 0.66f, 292f, 26f, 46f }, new[] { 0.78f, 280f, 74f, 52f }, new[] { 0.92f, 196f, 104f, 44f }, new[] { 1.06f, 112f, 96f, 36f } };
    static readonly V2[] ScFoxAt = { new V2(62f, -2f), new V2(158f, -40f), new V2(232f, 24f), new V2(296f, -22f), new V2(352f, 12f) };
    static Vector3 ScFoxWay(float t) { float u = (t - 0.86f) / 0.14f; int i = Mathf.Clamp((int)Mathf.Floor(u), 0, 3); float q = Mathf.Clamp01(u - i); V2 p = V2.Lerp(ScFoxAt[i], ScFoxAt[i + 1], q); return Sc(p, 24f + 32f * Mathf.Sin(MathX.Pi * q)); }
    void ScLiving(float t) {
      // one: a crane
      if (t > 0.08f && t < 0.3f) ScShow(ScCrane(0.5f), Sc(new V2(54f, 4f), 1f), new V2(1f, 0f), 0f, 0.95f, RoS(t, 0.2f, 0.28f) * 0.8f, RoL(t, 0.08f, 0.2f), t > 0.27f ? 0.5f : 0f, 3);
      if (t >= 0.24f && t < 1.3f) { Func<float, Vector3> way = q => ScThrough(ScCraneWay, q); float q0 = Mathf.Min(t, 1.06f); Vector3 p = way(q0), d = way(q0 + 0.02f) - way(q0 - 0.02f); ScWake(way, t, 0.24f, 1.06f, 0.35f, 4); ScShow(ScCrane(0.25f + 0.75f * Mathf.Sin((t - 0.24f) * 22f)), p, new V2(d.x, d.y), Mathf.Clamp(d.z * 0.03f, -0.4f, 0.5f), 1.05f, 1f, 1f, RoL(t, 1.06f, 1.28f), 3); }
      ScHit(Sc(new V2(158f, -40f), 26f), 20f, t - 0.42f); ScHit(Sc(new V2(226f, 24f), 26f), 20f, t - 0.54f);
      // two: a fox
      if (t > 0.68f && t < 0.9f) ScShow(ScBeast(0.2f, false, 0f), Sc(new V2(62f, 2f), 1f + 14f * RoS(t, 0.8f, 0.86f)), new V2(1f, 0f), 0f, 1.25f, RoS(t, 0.8f, 0.87f), RoL(t, 0.68f, 0.8f), 0f, 40);
      if (t >= 0.86f && t < 1.66f) { float q0 = Mathf.Min(t, 1.42f), u = MathX.Fmod((q0 - 0.86f) / 0.14f, 1f); Vector3 p = ScFoxWay(q0), d = ScFoxWay(q0 + 0.004f) - ScFoxWay(q0 - 0.004f); if (q0 >= 1.42f) d = ScV(1f, 0.25f, 0f); ScWake(ScFoxWay, t, 0.86f, 1.42f, 0.3f, 44); ScShow(ScBeast(Mathf.Sin(MathX.Pi * u) * 2f - 1f, false, 0f), p, new V2(d.x, d.y), Mathf.Clamp(0.6f - 1.2f * u, -0.6f, 0.6f), 1.3f, 1f, 1f, RoL(t, 1.42f, 1.64f), 40); }
      for (int k = 0; k < 3; k++) ScHit(Sc(ScFoxAt[k + 1], 24f), 21f, t - 1.0f - 0.14f * k);
      // three: a tiger
      if (t > 1.24f && t < 1.62f) ScShow(ScBeast(0.1f, true, 0f), Sc(new V2(92f, 8f), 1f), new V2(1f, 0f), 0f, 1.55f, 0f, RoL(t, 1.24f, 1.5f), 0f, 80);
      if (t > 1.3f && t < 1.98f) { V2 m = scHome + new V2(206f, 0f); float k = RoL(t, 1.5f, 1.98f); EfBegin(m); EfDown(); Arc(m, 110f, 2.2f, ScCore.WithAlpha(0.8f * RoL(t, 1.3f, 1.45f)), 56); if (k > 0f) Arc(m, 110f * (1f - k), 2f, ScGlow.WithAlpha(0.8f), 40); EfUp(); EfEnd(); }
      if (t >= 1.56f && t < 2.72f) {
        float rear = RoS(t, 1.56f, 1.72f), go = RoL(t, 1.76f, 1.98f), down = RoS(t, 1.98f, 2.06f); Func<float, Vector3> way = q => { float g = RoL(q, 1.76f, 1.98f); return Sc(new V2(92f + 114f * g, 2f), Mathf.Lerp(8f, 32f, RoS(q, 1.56f, 1.72f)) + 46f * Mathf.Sin(MathX.Pi * g)); };
        ScWake(way, t, 1.56f, 1.98f, 0.3f, 90); ScPuffs(Sc(new V2(92f, 6f), 4f), 44f, t - 1.58f, 8, 95);
        ScShow(ScBeast(t < 1.76f ? -0.5f * rear : t < 1.98f ? -0.5f + 1.5f * RoS(go, 0f, 0.5f) - 0.9f * RoS(go, 0.7f, 1f) : 0.15f - 0.25f * down, true, 0.25f + 0.75f * RoS(t, 1.66f, 1.8f) * (1f - 0.3f * RoL(t, 2.3f, 2.5f))), way(t), new V2(1f, 0f), t < 1.76f ? 0.75f * rear : t < 1.98f ? 0.75f - 1.2f * go : -0.45f * (1f - down) + 0.1f * down, 1.7f, Mathf.Clamp01(0.15f + rear), 1f, RoL(t, 2.38f, 2.7f), 80);
      }
      ScBurst(new V2(206f, 0f), 110f, t - 1.98f, 7); if (t > 2.06f && t < 2.4f) for (int k = 0; k < 3; k++) { float u = RoL(t, 2.06f + 0.07f * k, 2.24f + 0.07f * k); if (u > 0f && u < 1f) RoHoop(Sc(new V2(276f + 34f * u, 2f), 50f), 7f + 20f * u, 0f, MathX.Pi / 2f - 0.64f, 2.2f, ScCore.WithAlpha(1f - u), 20); }  // (its roar)
    }

    static readonly V2[] ScEnds = { new V2(96f, -82f), new V2(304f, 74f), new V2(96f, 76f), new V2(304f, -80f) }; static readonly V2 ScCross = new V2(200f, -3f);
    void ScSnap(float t) {
      const float R = 128f, boom = 1.67f; float[] at = { 0.06f, 0.58f };
      for (int k = 0; k < 2; k++) {
        V2 a = ScEnds[k * 2], b = ScEnds[k * 2 + 1]; float s = at[k], hit = s + 0.29f, out_ = RoOut(t, s, s + 0.12f); if (t < s) continue;
        if (t < hit) {  // the string, pulled tight across them, drawn up and let go
          float pull = RoS(t, s + 0.12f, s + 0.24f) * (1f - RoL(t, hit - 0.03f, hit)); Vector3 q = Sc(a, 9f); for (int i = 1; i <= 16; i++) { float u = i / 16f * out_; Vector3 n = Sc(V2.Lerp(a, b, u), 9f + 62f * pull * Mathf.Pow(Mathf.Sin(MathX.Pi * u), 0.8f) + 2f * Mathf.Sin(t * 90f + u * 20f) * (1f - pull)); ScLine(q, n, 2.2f, 1f, ScCore); q = n; }
          for (int e = 0; e < 2; e++) { V2 m = e == 0 ? a : V2.Lerp(a, b, out_); EfStick(Sc(m, 0f), Sc(m, 15f), 3.4f, 3.4f, ScCore, ScCore); EfPuff(scHome + m, 12f, 9f, ScGlow.WithAlpha(0.7f)); } ScLine(ScTip(), Sc(V2.Lerp(a, b, t < s + 0.14f ? out_ : 0.5f), 9f + 62f * pull), 1.1f, 0.6f, ScGlow);
        } else {
          float age = t - hit, f = t < boom ? 1f : 1f - RoL(t, boom + 0.3f, boom + 0.8f); int kk = k; ScStroke(u => V2.Lerp(ScEnds[kk * 2], ScEnds[kk * 2 + 1], u), 0f, 1f, 26, 5f, f, ScCore, k * 40);
          if (age < 0.4f) { float h = 54f * (1f - RoL(age, 0.02f, 0.4f)); for (int i = 0; i < 20; i++) { V2 p = scHome + V2.Lerp(a, b, i / 20f), q = scHome + V2.Lerp(a, b, (i + 1) / 20f); float z = h * (0.7f + 0.5f * RoH(i + k * 20 + (int)(t * 20f))); EfSheet(p, q, 0.5f, z, ScCore.WithAlpha(0.8f * (1f - age / 0.4f)), ScGlow.WithAlpha(0f)); } for (int i = 0; i < 9; i++) ScPuffs(Sc(V2.Lerp(a, b, (i + 0.5f) / 9f), 3f), 20f, age, 2, i * 7 + k * 80, 0.5f); }
        }
      }
      for (int i = 0; i < 4; i++) { if (i <= 2) ScHit(Sc(ScFoes["snap"][i], 20f), 20f, t - 0.35f); if (i == 1 || i == 3) ScHit(Sc(ScFoes["snap"][i], 20f), 20f, t - 0.87f); }
      // the ring round both, and up it goes
      float ring = RoS(t, 1.16f, 1.48f), fade = 1f - RoL(t, boom + 0.3f, boom + 0.8f); Func<float, V2> round = u => ScCross + V2.FromAngle(MathX.Pi + u * MathX.Tau) * R; if (ring > 0f) { ScStroke(round, 0f, ring, 56, 5f, fade, InkSealed, 200); if (ring < 1f) { V2 m = round(ring); ScPen(Sc(m, 6f)); ScPuffs(Sc(m, 2f), 18f, 0.1f, 4, (int)(t * 30f)); } }
      if (t > 1.48f && t < boom) { V2 c = scHome + ScCross; float k = RoL(t, 1.48f, boom); EfBegin(c); EfDown(); FanGradient(c, R, InkSealed.WithAlpha(0.45f * k), InkSealed.WithAlpha(0.1f * k), 44); EfUp(); EfEnd(); }
      float g = t - boom; if (g >= 0f && g < 0.7f) {
        float h = 104f * RoOut(g, 0f, 0.1f) * (1f - RoS(g, 0.16f, 0.66f)), al = 1f - RoL(g, 0.1f, 0.66f); Action<V2, V2, int> wall = (p, q, i) => { float z = h * (0.72f + 0.45f * RoH(i + (int)(t * 24f))); EfSheet(scHome + p, scHome + q, 0.5f, z, InkSealed.Mix(ScCore, 0.4f).WithAlpha(0.85f * al), ScGlow.WithAlpha(0.05f)); if (i % 2 == 0) EfStick(Sc(p, 2f), Sc(p, z * 1.25f), 3.4f * al, 0.6f, ScCore.WithAlpha(al), ScGlow.WithAlpha(0.2f * al)); };
        for (int k = 0; k < 2; k++) for (int i = 0; i < 18; i++) wall(V2.Lerp(ScEnds[k * 2], ScEnds[k * 2 + 1], i / 18f), V2.Lerp(ScEnds[k * 2], ScEnds[k * 2 + 1], (i + 1) / 18f), i + k * 30); for (int i = 0; i < 44; i++) wall(round(i / 44f), round((i + 1) / 44f), i + 70);
      }
      ScBurst(ScCross, R, g, 21, 1.2f);
    }

    static readonly float[][] ScRiseWay = { new[] { 0f, 62f, 56f, 0f }, new[] { 1f, 92f, 20f, 0f }, new[] { 2f, 120f, -26f, 0f }, new[] { 3f, 156f, -48f, 0f }, new[] { 4f, 186f, -14f, 0f }, new[] { 5f, 200f, 30f, 0f }, new[] { 6f, 232f, 46f, 0f }, new[] { 7f, 282f, 50f, 0f }, new[] { 8f, 324f, 18f, 0f }, new[] { 9f, 322f, -38f, 0f }, new[] { 10f, 276f, -64f, 0f }, new[] { 11f, 230f, -36f, 0f }, new[] { 12f, 222f, 14f, 0f }, new[] { 13f, 240f, 50f, 0f } };
    static V2 ScRiseP(float u) { Vector3 v = ScThrough(ScRiseWay, u * 13f); return new V2(v.x - scHome.X, v.y - scHome.Y); }
    static float ScNear(V2 s) { float best = 0f, d = 1e9f; for (int i = 0; i <= 60; i++) { float q = (ScRiseP(i / 60f) - s).Length; if (q < d) { d = q; best = i / 60f; } } return best; }
    static float ScRiseAt(float u) => 0.12f + 1.28f * u;
    static float ScRiseUp(float u) => 1.6f + 0.4f * Mathf.Min(1f, u / 0.5f);
    void ScRise(float t) {
      float drawn = RoL(t, 0.12f, 1.4f); const float loop = 6f / 13f; bool shut = t > 1.4f; float fade = 1f - RoL(t, 2.1f, 2.6f); if (drawn <= 0f) return;
      ScStroke(ScRiseP, 0f, Mathf.Min(drawn, loop), 110, 6f, fade, ScCore, 10); if (drawn > loop) ScStroke(ScRiseP, loop, drawn, 110, 6f, fade, shut ? InkSealed : ScCore, 300);
      V2 c = scHome + new V2(274f, -6f); if (shut && t < 2.3f) { float k = RoL(t, 1.4f, 1.5f) * (1f - RoL(t, 2f, 2.3f)); EfBegin(c); EfDown(); FanGradient(c, 50f, InkSealed.WithAlpha(0.36f * k), InkSealed.WithAlpha(0.14f * k), 36); EfUp(); EfEnd(); }
      if (drawn < 1f) { V2 p = ScRiseP(drawn); ScPen(Sc(p, 6f)); ScWake(q => Sc(ScRiseP(RoL(q, 0.12f, 1.4f)), 4f), t, 0.12f, 1.4f, 0.4f, 60); ScLine(ScTip(), Sc(p, 5f), 0.9f, 0.35f, ScGlow); }
      if (t > 1.42f && t < 1.62f) { float k = RoL(t, 1.42f, 1.6f); ScLine(ScTip(), Sc(ScRiseP(0f), 2f + 8f * k), 2f, 0.9f, ScCore); }  // (it comes up by its end)
      const int n = 84; Func<float, float> high = u => { float age = t - ScRiseUp(u); return age < 0f ? 0f : Mathf.Lerp(62f, 108f, RoS(u, loop - 0.05f, loop + 0.05f)) * RoOut(age, 0f, 0.09f) * (1f - RoS(age, 0.14f, 0.58f)); };
      for (int i = 0; i < n; i++) {
        float u0 = i / (float)n, u1 = (i + 1f) / n, age = t - ScRiseUp(u0), h0 = high(u0), h1 = high(u1); if (age < 0f || age > 0.6f) continue; bool ring = u0 > loop; float al = 1f - RoL(age, 0.12f, 0.58f); V2 a = scHome + ScRiseP(u0), b = scHome + ScRiseP(u1);
        ScWall(a, b, h0, h1, (ring ? InkSealed.Mix(ScCore, 0.35f) : ScCore).WithAlpha(0.9f * al), ScGlow.WithAlpha(0.22f * al)); ScLine(Ro(a, h0), Ro(b, h1), 2.2f, al, ScCore); if (i % 3 == 0) { EfStick(Ro(a, 2f), Ro(a + new V2(4f * (RoH(i) - 0.5f), 0f), h0 * (1.1f + 0.35f * RoH(i + 31 * (int)(t * 22f)))), 4.4f * al, 0.5f, ScCore.WithAlpha(al), ScGlow.WithAlpha(0.3f * al)); ScChip(Ro(a + V2.FromAngle(RoH(i + 7) * MathX.Tau) * (26f * age), h0 + 30f * age), 2.6f * al, al, i); } if (i % 7 == 0) ScPuffs(Ro(a, 2f), 22f, age, 2, i, 0.6f);
      }
      foreach (var s in new[] { ScFoes["rise"][0], ScFoes["rise"][1] }) ScHit(Sc(s, 24f), 24f, t - ScRiseUp(ScNear(s)));
      float g = t - 2f; if (g >= 0f) { if (g < 0.5f) { float k = 1f - RoL(g, 0.05f, 0.5f); RoShaft(c, 92f * k, 170f, InkSealed.Mix(ScCore, 0.5f).WithAlpha(0.55f * k)); RoShaft(c, 40f * k, 190f, ScCore.WithAlpha(0.75f * k)); } ScBurst(new V2(274f, -6f), 62f, g, 33, 1.3f); }
    }

    // ---- Alt
    static readonly V2 ScSea = new V2(212f, -2f);
    void ScBreach(float t) {
      const float R = 116f, up = 0.67f, down = 1.43f; V2 c = scHome + ScSea; float ring = RoS(t, 0.1f, 0.46f), sea = RoL(t, 0.5f, 0.66f) * (1f - RoL(t, 2.1f, 2.4f)); Func<float, V2> round = u => ScSea + V2.FromAngle(MathX.Pi + u * MathX.Tau) * R;
      if (sea > 0f) {  // the circle is deep water now
        EfBegin(c); EfDown(); Circle(c, R - 1f, new Rgba(0.03f, 0.08f, 0.22f, 0.85f * sea), 52); FanGradient(c, R, ScDeep.WithAlpha(0.15f * sea), ScDeep.WithAlpha(0.6f * sea), 48); for (int k = 0; k < 4; k++) { float u = MathX.Fmod(t * 0.9f + k / 4f, 1f); Arc(c, R * u, 2.4f, ScCore.WithAlpha(0.65f * sea * (1f - u)), 48); }
        for (int i = 0; i < 9; i++) { V2 p = c + V2.FromAngle(RoH(i + 3) * MathX.Tau) * (R * 0.85f * Mathf.Sqrt(RoH(i + 23))); float w = 7f + 6f * RoH(i); Line(p + new V2(-w, 1.5f * Mathf.Sin(t * 6f + i)), p + new V2(0f, -2f), 1.8f, ScCore.WithAlpha(0.6f * sea)); Line(p + new V2(0f, -2f), p + new V2(w, 1.5f * Mathf.Sin(t * 6f + i)), 1.8f, ScCore.WithAlpha(0.6f * sea)); } EfUp(); EfEnd();
      }
      if (ring > 0f) { ScStroke(round, 0f, ring, 60, 6f, 1f - RoL(t, 2.1f, 2.4f), ScCore, 10); if (ring < 1f) { V2 m = round(ring); ScPen(Sc(m, 6f)); } }
      if (t > 0.5f && t < up) { float k = RoL(t, 0.5f, up); EfBegin(c); EfDown(); FanGradient(c, 76f * k, new Rgba(0.01f, 0.02f, 0.08f, 0.9f * k), ScDeep.WithAlpha(0f), 36); EfUp(); EfEnd(); }  // (its shadow coming up)
      Func<float, Vector3> way = q => { float u = RoL(q, up, down); return Sc(ScSea + new V2(-46f + 62f * u, 6f), u >= 1f ? 36f : -80f + 600f * u * (1f - u) + 116f * u); };
      if (t >= up && t < 2.3f) { float u = RoL(t, up, down), after = t - down; Vector3 p = way(t); if (after > 0f) p.z = 36f + 7f * Mathf.Sin(after * 16f) * (1f - RoL(after, 0f, 0.35f)) - 82f * RoS(after, 0.28f, 0.75f); ScWake(way, t, up, down, 0.3f, 50); ScShow(ScWhale(Mathf.Sin(t * 9f)), p, new V2(1f, 0f), after > 0f ? 0.12f * Mathf.Sin(after * 14f) * (1f - RoL(after, 0f, 0.4f)) : Mathf.Lerp(1.15f, -0.22f, RoS(u, 0.1f, 0.95f)), 1.55f, 1f, 1f, RoL(after, 0.5f, 0.8f), 120); }
      float s = t - up; if (s >= 0f && s < 0.6f) { float k = s / 0.6f; EfWave(c, 30f + 72f * RoOut(k, 0f, 1f), 78f * (1f - k), ScCore.WithAlpha(0.8f * (1f - k)), 44); for (int i = 0; i < 26; i++) { V2 d = V2.FromAngle(RoH(i) * MathX.Tau); ScChip(Ro(c + d * (24f + 90f * RoH(i + 9) * k), 6f + 320f * (0.4f + RoH(i + 19)) * k * (1f - k)), 3.2f, 1f - k, i); } }
      ScBurst(ScSea, 134f, t - down, 61, 1.9f);
      if (t > 1.5f && t < 2.4f) { float a = RoL(t, 1.5f, 1.6f) * (1f - RoL(t, 2.1f, 2.4f)); for (int i = 0; i < 46; i++) { float u = MathX.Fmod(RoH(i) + t * 1.7f, 1f); V2 p = scHome + new V2(138f, 20f) + V2.FromAngle(RoH(i + 50) * MathX.Tau) * (150f * Mathf.Sqrt(RoH(i + 90))); EfStick(Ro(p, 120f * (1f - u)), Ro(p, 120f * (1f - u) + 15f), 1.7f, 0.5f, ScCore.Mix(RoHeal, 0.45f).WithAlpha(a * 0.9f), RoHeal.WithAlpha(0.2f * a)); if (u > 0.9f) { EfBegin(p); EfDown(); Arc(p, 30f * (u - 0.9f) * 4f, 1.4f, RoHeal.WithAlpha(0.7f * a), 14); EfUp(); EfEnd(); } } }  // (what it threw up comes down as rain that heals)
    }

    /// A door drawn on the air, its foot's middle at `f`, across `d`: drawn 0-1 in, open 0-1.
    void ScFrame(V2 f, V2 d, float drawn, float open, float al, bool slab) {
      const float w = 21f, h = 74f; if (al <= 0f || drawn <= 0f) return; Vector3 a = Sc(f - d * w, 1f), b = Sc(f - d * w, h), c = Sc(f + d * w, h), e = Sc(f + d * w, 1f); Vector3[] q = { a, b, c, e }; float all = h * 2f + w * 2f, left = drawn * all;
      if (drawn >= 1f) { float k = 0.25f + 0.75f * open; EfSolidAt(scHome + f); Color lo = EfInk(ScCore.WithAlpha(0.95f * k * al)), hi = EfInk(ScGlow.WithAlpha(0.8f * k * al)); EfQuadCam(EfCam(a), EfCam(b), EfCam(c), EfCam(e), lo, hi, hi, lo); EfSolidDone(); for (int i = 0; i < 3; i++) { float u = MathX.Fmod(scT * 0.9f + i / 3f, 1f); Vector3 m = (a + b + c + e) * 0.25f; Func<Vector3, Vector3> g = v => Vector3.Lerp(v, m, u); for (int j = 0; j < 4; j++) EfStick(g(q[j]), g(q[(j + 1) % 4]), 1.4f, 1.4f, ScDeep.WithAlpha(0.7f * open * al * (1f - u)), ScDeep.WithAlpha(0.7f * open * al * (1f - u))); }
        V2 o = scHome + f; EfBegin(o); EfDown(); FanGradient(o, 48f, ScGlow.WithAlpha(0.6f * open * al), ScGlow.WithAlpha(0f), 32); EfUp(); EfEnd(); }
      for (int j = 0; j < 3; j++) { float len = (q[j + 1] - q[j]).magnitude, u = Mathf.Clamp01(left / len); left -= len; if (u <= 0f) break; Vector3 p = q[j]; for (int i = 1; i <= 6; i++) { Vector3 n = Vector3.Lerp(q[j], q[j + 1], u * i / 6f) + ScV(ScBoil(i + j * 9, 0.7f), 0f, ScBoil(i + j * 9 + 50, 0.7f)); ScLine(p, n, 3.6f, al, ScCore); p = n; } if (u < 1f) ScPen(p); }
      if (slab && drawn >= 1f && open < 1f) { Vector3 v = ScV(d.X, d.Y, 0f); Vector3 m = (a + e) * 0.5f; ScLine(m - v * 13f + ScV(0, 0, 12), m - v * 13f + ScV(0, 0, 34), 1.6f, al, ScCore); ScLine(m + v * 13f + ScV(0, 0, 12), m + v * 13f + ScV(0, 0, 34), 1.6f, al, ScCore); EfPuff(RoXY(m + v * 14f), 37f, 5f, InkSealed.WithAlpha(al)); }
    }
    void ScDoor(float t) {
      V2 d = new V2(0.62f, 0.78f).Normalized(), one = new V2(38f, 0f), two = new V2(256f, 0f); float fade = 1f - RoL(t, 1.85f, 2.2f); float step1 = 1f - RoL(Mathf.Abs(t - 0.53f), 0f, 0.14f), step2 = 1f - RoL(Mathf.Abs(t - 1.3f), 0f, 0.14f);
      ScFrame(one, d, RoL(t, 0.07f, 0.37f), RoS(t, 0.38f, 0.48f), fade, true); ScFrame(two, d, RoL(t, 0.38f, 0.56f), RoS(t, 0.64f, 0.67f), fade, true);
      foreach (V2 f in new[] { one, two }) { float k = f.X < 100f ? Mathf.Max(step1, step2) : Mathf.Max(1f - RoL(Mathf.Abs(t - 0.64f), 0f, 0.14f), step2); if (k > 0f) EfPuff(scHome + f, 32f, 34f * k, ScCore.WithAlpha(0.85f * k)); }
      // the slab, kicked off its hinges
      float g = t - 0.66f; if (g >= 0f && g < 0.55f) { V2 m = two + new V2(20f + 110f * RoOut(g, 0f, 0.5f), 0f); float an = g * 7f, al = 1f - RoL(g, 0.3f, 0.55f), z = 38f + 16f * Mathf.Sin(MathX.Pi * g / 0.55f); Vector3 v = ScV(d.X, d.Y, 0f) * 21f, u = ScV(Mathf.Sin(an), 0f, Mathf.Cos(an)) * 36f, o = Sc(m, z); Vector3[] q = { o - v - u, o - v + u, o + v + u, o + v - u }; EfSolidAt(RoXY(o)); Color f = EfInk(ScDeep.WithAlpha(0.65f * al)); EfQuadCam(EfCam(ScOn(q[0])), EfCam(ScOn(q[1])), EfCam(ScOn(q[2])), EfCam(ScOn(q[3])), f, f, f, f); EfSolidDone(); for (int j = 0; j < 4; j++) ScLine(ScOn(q[j]), ScOn(q[(j + 1) % 4]), 3.2f, al, ScCore); }
      ScHit(Sc(two + new V2(24f, 2f), 36f), 44f, g); if (g >= 0f && g < 0.4f) { float k = g / 0.4f; V2 o = scHome + two; EfWave(o, 30f + 96f * RoOut(k, 0f, 1f), 52f * (1f - k), ScCore.WithAlpha(0.9f * (1f - k)), 30, -1.0f, 2.0f); ScPuffs(Sc(two + new V2(40f, 0f), 6f), 64f, g, 14, 9, 0.4f); }
      for (int k = 1; k < 4; k++) ScHit(Sc(ScFoes["door"][k], 24f), 22f, t - 0.66f - 0.03f * k);
    }

    void ScDustClap(float t) {
      // the ink that lay there, swept up
      float sweep = RoS(t, 0.1f, 0.32f), gather = RoS(t, 0.3f, 0.48f); V2 me_ = new V2(20f, 0f); Vector3 tip = ScTip();
      if (gather < 1f) { Func<float, V2> was = u => V2.Lerp(new V2(56f + 120f * u, 62f * Mathf.Sin(u * 7f)), me_, gather * (0.7f + 0.3f * u)), ring = u => V2.Lerp(new V2(196f, -6f) + V2.FromAngle(u * MathX.Tau) * 46f, me_, gather); ScStroke(was, 0f, 1f, 60, 6f * (1f - 0.5f * gather), 1f - 0.5f * sweep, ScCore, 4); ScStroke(ring, 0f, 1f, 44, 6f * (1f - 0.5f * gather), 1f - 0.5f * sweep, InkSealed, 90); }
      if (t > 0.1f && t < 0.5f) for (int i = 0; i < 44; i++) { float u = RoL(t, 0.12f + 0.18f * RoH(i), 0.34f + 0.16f * RoH(i)); if (u <= 0f || u >= 1f) continue; V2 a = new V2(56f + 170f * RoH(i + 50), 116f * (RoH(i + 90) - 0.5f)); Vector3 f = Sc(a, 2f), q = Vector3.Lerp(f, Sc(new V2(22f, 0f), 32f), u * u); ScChip(q + ScV(0f, 0f, 26f * Mathf.Sin(MathX.Pi * u)), 3f, 1f, i); if (i % 4 == 0) EfPuff(RoXY(q), q.z, 12f, ScDust.WithAlpha(0.35f)); }
      if (gather > 0f && t < 0.54f) EfPuff(scHome + new V2(22f, 0f), 32f, 8f + 15f * gather, ScCore.WithAlpha(0.85f));
      float g = t - 0.53f; if (g < 0f) return; RoHoop(Sc(new V2(32f, 0f), 31f), 10f + 60f * RoOut(g, 0f, 0.3f), 0f, MathX.Pi / 2f - 0.64f, 4f * (1f - RoL(g, 0f, 0.3f)), ScCore.WithAlpha(1f - RoL(g, 0f, 0.3f)), 28); ScHit(Sc(new V2(34f, 0f), 31f), 30f, g);
      V2 o = scHome + new V2(20f, 0f); const float half = 0.85f; float reach = 236f * RoOut(g, 0f, 0.5f), thin = 1f - RoL(g, 0.35f, 1.15f); EfBegin(o); EfDown(); for (int i = 0; i < 16; i++) { V2 a = V2.FromAngle(-half + 2f * half * i / 16f), b = V2.FromAngle(-half + 2f * half * (i + 1) / 16f); VTri(o, ScCore.WithAlpha(0.3f * thin), o + a * reach, ScDust.WithAlpha(0.16f * thin), o + b * reach, ScDust.WithAlpha(0.16f * thin)); } Arc(o, reach, 2.4f, ScCore.WithAlpha(0.8f * thin), 30, -half, 2f * half); EfUp(); EfEnd();
      for (int i = 0; i < 64; i++) { float far = 0.15f + 0.85f * Mathf.Sqrt(RoH(i + 7)), an = half * 1.9f * (RoH(i + 77) - 0.5f), at = reach * far; V2 p = o + V2.FromAngle(an + 0.1f * Mathf.Sin(t * 2f + i)) * at; float r = (12f + 30f * far * RoH(i + 31) + 20f * RoL(g, 0f, 0.9f)) * (0.4f + 0.6f * RoOut(g, 0f, 0.25f)); EfPuff(p, 5f + 16f * RoH(i + 131) + 8f * g, r * 0.72f, ScDust.WithAlpha(0.2f * thin)); }
      for (int i = 0; i < 40; i++) { float an = half * 1.9f * (RoH(i + 177) - 0.5f), v = 0.3f + 0.9f * RoH(i + 207); ScChip(Ro(o + V2.FromAngle(an) * (reach * v), 24f + 34f * RoH(i + 237) - 26f * RoL(g, 0.3f, 1.2f)), 2.6f * thin, thin, i); }
      for (int k = 0; k < 4; k++) ScHit(Sc(ScFoes["dust"][k], 26f), 22f, g - (ScFoes["dust"][k].X - 20f) / 900f);
    }

    static readonly Rgba InkSealed = new Rgba(1f, 0.9f, 0.6f);
    void DrawChalkMock(float t0) {
      if (scLook == null) return; float t = scT; switch (scLook) { case "draw": ScLiving(t); break; case "snap": ScSnap(t); break; case "rise": ScRise(t); break; case "whale": ScBreach(t); break; case "door": ScDoor(t); break; case "dust": ScDustClap(t); break; default: return; }
      int n = 0; foreach (float h in ScHeals) RoHealed(scHome + ScMate(t), t - h, 13 * n++);
    }
  }
}
static partial class Shot {
  /// What the drawing remembers of a player's body: a jump is no movement, so it leaves no trail.
  static void Forget(int id) { foreach (var f in typeof(ArenaApp).GetFields(BindingFlags.NonPublic | BindingFlags.Instance)) { var t = f.FieldType; if (t.IsGenericType && t.GetGenericTypeDefinition() == typeof(Dictionary<,>) && t.GetGenericArguments()[0] == typeof(int) && t.GetGenericArguments()[1].IsNested && t.GetGenericArguments()[1].IsClass) { var d = f.GetValue(app) as System.Collections.IDictionary; if (d != null) d.Remove(id); } } }
  static bool ChalkClip(string name, Action frame) {
    var env = Environment.GetEnvironmentVariable("CHALKMOCK"); if (env == null) return false;
    var q = env.Split(','); string look = q[0]; int every = q.Length > 1 ? int.Parse(q[1]) : 1, n = 0; var inv = System.Globalization.CultureInfo.InvariantCulture; const BindingFlags inst = BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance; var g = host.Game; g.Bot = false; NetPeer.PeerTimeout = 1e9;
    g.Enemies.Clear(); g.Bullets.Clear(); g.Zones.Clear(); g.Orbs.Clear(); g.Coins.Clear(); g.Loots.Clear(); g.Patches.Clear(); g.Props.Clear(); g.Minions.Clear(); g.Effects.Clear(); g.RoomsUp = false; g.Layout = LayoutId.Open; g.LayoutAge = 5f;
    bool today = look.StartsWith("today"), alt = look == "today-alt";
    V2 home = new V2(640f, 460f); foreach (var p in g.Players.Values) { p.Stats = new Stats(); p.AegisT = 0f; foreach (var sl in p.Slots) sl.Id = AbilityId.None; if (p != me) p.Pos = p.Disp = new V2(150f, 820f); }
    me.Kit = Kit.Summoner; me.Role = Role.Healer; me.Def = Defs.Get(Role.Healer); me.Weapon = Defs.WeaponOf(WeaponId.SpiritChalk); me.MaxHp = me.Hp = me.Def.Hp; me.Pos = me.Disp = home; me.Aim = 0f;
    var ally = g.Players.Values.First(p => p != me); ally.Kit = Kit.Soldier; ally.Role = Role.Dps; ally.Def = Defs.Get(Role.Dps); ally.Weapon = Defs.Weapon(Role.Dps, Kit.Soldier, 0); ally.MaxHp = ally.Def.Hp;
    if (!today) ArenaApp.scLook = look; ArenaApp.scHome = home; V2 ring = new V2(240f, -4f);
    var spots = !today ? ArenaApp.ScFoes[look] : alt ? new[] { new V2(216f, -30f), new V2(262f, -14f), new V2(236f, 26f) } : new[] { new V2(140f, -32f), new V2(214f, 16f), new V2(266f, -20f) }; var foes = new List<Enemy>();
    foreach (var s in spots) { var e = (Enemy)typeof(Game).GetMethod("SpawnEnemyAt", inst).Invoke(g, new object[] { EnemyType.Grunt, home + s, 0f, 0, false }); e.SpawnT = 0f; e.Spawning = false; e.Pos = e.Disp = home + s; e.Ang = MathX.Pi; e.Hp = e.MaxHp = 1e6f; foes.Add(e); }
    var set = new Action<string, object>((k, v) => typeof(ArenaApp).GetField(k, f2).SetValue(app, v)); V2 cam = home + (today ? new V2(150f, -4f) : ArenaApp.ScLookAt[look]); Input.mousePosition = new Vector3(-400f, 360f, 0f); float zoom = float.Parse(Environment.GetEnvironmentVariable("CHALKZOOM") ?? (look == "door" ? "2.6" : look == "whale" ? "2.75" : "2.85"), inv);
    var stops = today ? new float[0] : ArenaApp.ScStops; Func<float, float> script = real => { float t = real; for (int i = 0; i < stops.Length; i += 2) if (t > stops[i]) t = Mathf.Max(stops[i], t - stops[i + 1]); return t; }; float len = today ? (alt ? 3.1f : 2.75f) : ArenaApp.ScEnd; for (int i = 1; i < stops.Length; i += 2) len += stops[i]; var steps = new List<string>(); float was = 0f;
    var rattle = typeof(ArenaApp).GetMethod("Rattle", f2); int rattled = 0; string only = Environment.GetEnvironmentVariable("CHALKAT"); var want = only == null ? null : only.Split(',').Select(x => Mathf.RoundToInt(float.Parse(x, inv) * 60f)).ToList();
    for (int i = -60; i < len * 60f; i++) {
      float real = Mathf.Max(0f, i / 60f), t = script(real), dt = i <= 0 ? 1f / 60f : Mathf.Max(0f, t - was); was = t; g.State = MatchState.Fighting; me.InvulnT = 0f; me.Flash = 0f; me.Hp = me.MaxHp; ally.Aim = 0f; ally.InvulnT = 0f; ally.Flash = 0f;
      if (today) {
        float a = t * 5.2f; V2 aim = alt ? ring + V2.FromAngle(MathX.Pi + Mathf.Min(a, MathX.Tau + 0.5f)) * 64f : new V2(70f + 88f * t, 62f * Mathf.Sin(t * 5f) * (1f - 0.2f * t)); bool fire = i >= 0 && (alt ? a < MathX.Tau + 0.5f : t < 2.5f);
        foreach (var e in foes) { e.Hp = e.MaxHp; e.FireT = 99f; e.Pos = e.Disp = home + spots[foes.IndexOf(e)]; } ally.Pos = ally.Disp = new V2(150f, 820f); ally.Hp = ally.MaxHp * 0.5f; me.Pos = me.Disp = home;
        host.Poll(); g.FixedStep(1f / 60f, new PlayerInput { Fire = fire, AimAt = home + aim, WeaponAction = alt && t > 1.55f && t < 1.62f }); g.Update(1f / 60f); foreach (var e in foes) { e.Pos = e.Disp = home + spots[foes.IndexOf(e)]; e.Ang = MathX.Pi; } g.Bullets.Clear(); foreach (var id in g.Enemies.Keys.ToList()) if (!foes.Contains(g.Enemies[id])) g.Enemies.Remove(id); me.Pos = me.Disp = home; me.InvulnT = 0f; ally.InvulnT = 0f; ally.Pos = ally.Disp = new V2(150f, 820f);
      } else {
        ArenaApp.scT = t; g.Effects.Clear(); me.Pos = me.Disp = ArenaApp.ScHidden(t) ? new V2(1500f, 850f) : home + ArenaApp.ScBody(t); me.Aim = 0f; me.AimAt = me.Pos + new V2(220f, 0f);
        V2 m0 = ally.Pos, mate = home + ArenaApp.ScMate(t); if (m0.DistanceTo(mate) > 100f) Forget(ally.Id); ally.Pos = ally.Disp = mate; ally.Hp = ally.MaxHp * (0.35f + 0.2f * ArenaApp.ScHeals.Count(h => t > h));
        for (int k = 0; k < foes.Count; k++) { var e = foes[k]; bool fl, st; Vector3 at = ArenaApp.ScFoe(k, t, out fl, out st);
          e.Pos = e.Disp = home + new V2(at.x, at.y); e.Ang = MathX.Pi; e.StunT = st ? 0.3f : 0f; e.FireT = 99f; e.AirFrom = 0f; e.AirMax = 0.96f; e.AirT = at.z <= 0.3f ? 0f : 0.96f * (1f - Mathf.Asin(Mathf.Clamp01(at.z / 60.8f)) / MathX.Pi); e.Flash = fl ? 0.1f : 0f; }
      }
      Time.time += dt; Time.unscaledTime += dt; Time.deltaTime = Time.unscaledDeltaTime = dt; Time.frameCount++;
      Time.unscaledTime += 1f / 60f - dt; Time.unscaledDeltaTime = 1f / 60f;  // (the shake is ClipFeel.cs's and runs on while the picture holds)
      if (!today) { var sh = ArenaApp.ScShakes; for (int k = 0; k < sh.Length; k += 2) if (t >= sh[k] && rattled < k + 1) { rattled = k + 1; rattle.Invoke(app, new object[] { sh[k + 1], 0.22f }); } }
      set("camZoom", zoom); set("camFocus", (Environment.GetEnvironmentVariable("CHALKBODY") == "1" ? home + new V2(20f, -10f) : cam)); set("tdLean", V2.Zero); set("aimLine", false); set("trauma", 0f);
      if (i >= 0 && (want != null ? want.Contains(i) : i % every == 0)) { GpuRecord(name + "-" + n++.ToString("000"), true, frame); steps.Add(Environment.GetEnvironmentVariable("CHALKLABEL") == "1" ? t.ToString("0.00", inv) : ""); } else { Graphics.Card = (m, x, y, z) => { }; frame(); Graphics.Card = null; }
      GL.Tris.Clear(); GUI.Log.Clear();
    }
    File.WriteAllLines(name + ".steps", steps); Console.Error.WriteLine("{0} frames", n); Environment.Exit(0); return true;
  }
}
