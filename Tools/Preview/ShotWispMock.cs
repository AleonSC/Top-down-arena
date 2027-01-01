using System; using System.Collections.Generic; using System.IO; using System.Linq; using System.Reflection; using Arena; using UnityEngine;
// WISPMOCK=<look>[,<every>] (GPU=1 VIEW=3d; wispmock.sh runs it): the Wisp Lantern's rework acted out by the real figure, wisps and enemies in the real arena, with the game's
// 3D draw code (Docs/WispLanternRework.md says what each look is). A mockup: no rules are played, but `today` and `today-alt`, which the game plays itself.
// Fire (three presses each): lights, lamp, haunt. Alt: gulp, out, away, cage.
// The game has none of it: wispmock.sh compiles copies of WorldRenderer.cs, SummonerMoves.cs and HeldWeaponsBlender.cs that call DrawWispMock, WlPlay and WlOff.
namespace Arena {
  public partial class ArenaApp {
    public static string wlLook; public static float wlT; public static V2 wlHome; static KtClip wlClip; float wlNow;
    static readonly Rgba WlCore = new Rgba(0.92f, 1f, 1f), WlHot = new Rgba(0.6f, 1f, 0.92f), WlMid = new Rgba(0.2f, 0.85f, 0.95f), WlDeep = new Rgba(0.12f, 0.4f, 0.95f);

    Player Me => game.Me;

    // ---- what the body does (KatanaMoves.cs's language: h the lantern's hand, b where the lantern points, l the other hand, y to the right)
    static readonly Dictionary<string, string> WlClips = new Dictionary<string, string> {
      // a wisp waved off, two with both arms crossed and flung open, then the lantern hoisted and all three thrown over the top
      ["lights"] = "h 0 14 12 30,.1 12 12 34,.2 17 11 38,.45 15 12 32,.56 20 -4 32,.68 12 21 36,.95 13 15 32,1.14 2 11 54,1.36 -3 10 57,1.44 20 7 44,1.54 24 5 24,1.95 20 8 24,2.3 14 12 30|b 0 -6 12,.45 -6 12,.56 -40 20,.68 50 24,.95 0 16,1.14 0 70,1.36 0 110,1.44 0 30,1.54 0 -24,1.95 -2 -10,2.3 -6 12"
        + "|l 0 7 -13 23,.06 12 6 30,.13 23 -8 34,.22 18 -20 34,.45 12 -6 30,.56 20 6 30,.68 12 -23 36,.95 10 -15 30,1.14 4 -14 50,1.36 0 -13 54,1.44 20 -7 42,1.54 23 -8 24,1.95 18 -11 24,2.3 7 -13 23"
        + "|w 0 8,.06 -22,.14 26,.45 0,.56 -4,.68 6,1.14 0,2.3 8|n 0 4,.06 -2,.14 18,.45 6,.56 20,.68 -8,.95 2,1.14 -8,1.36 -18,1.46 30,1.6 34,1.95 24,2.3 4|c 0 1,.14 4,.45 2,.56 7,.68 1,1.14 2,1.36 -1,1.46 6,1.6 9,1.95 7,2.3 1|u 1.24 0,1.36 7,1.46 0"
        + "|B 0 0 0,1.14 0 18,1.36 0 24,1.5 0 -6,2.3 0 0|R 0 -3 6,.14 -5 6,.56 -4 7,1.14 -6 7,1.36 -5 7,1.5 -10 8,1.95 -9 8,2.3 -3 6|L 0 4 -6,.14 9 -6,.56 8 -7,1.14 5 -7,1.36 4 -7,1.5 12 -7,1.95 11 -7,2.3 4 -6|e 0 .2,.12 .8,.4 .2,.56 1,.8 .2,1.14 1,1.6 1,1.95 0|E 0 0,.08 1,.24 1,.4 0,.56 1,.76 1,.95 0,1.2 1,1.6 1,1.9 0",
      // the lantern let out on its chain: across, back across, round overhead and down
      ["lamp"] = "h 0 14 12 30,.14 -2 20 32,.22 14 14 32,.3 23 0 32,.4 14 -12 32,.54 6 -12 33,.66 14 2 32,.74 23 8 32,.84 10 21 32,1.02 8 16 40,1.12 4 10 56,1.4 2 9 57,1.5 18 7 48,1.58 23 5 20,2 20 7 20,2.4 14 12 30|b 0 -6 12,.14 110 10,.22 60 8,.3 0 6,.4 -75 4,.54 -110 8,.66 -45 8,.74 0 6,.84 80 4,1.02 60 40,1.12 0 80,1.4 0 80,1.5 0 20,1.58 0 -30,2 0 -20,2.4 -6 12"
        + "|l 0 7 -13 23,.14 16 -4 30,.3 -2 -18 28,.4 -6 -18 28,.54 2 -18 28,.74 4 -20 28,.84 15 -14 30,1.12 10 -14 34,1.4 10 -14 36,1.5 12 -12 34,1.58 14 -14 16,2 13 -14 17,2.4 7 -13 23"
        + "|w 0 8,.14 52,.3 -10,.4 -44,.54 -50,.74 10,.84 44,1.02 24,1.12 0,1.58 0,2.4 8|n 0 4,.14 4,.3 20,.4 14,.54 6,.74 20,.84 14,1.12 -6,1.4 -14,1.58 38,2 30,2.4 4|c 0 1,.14 4,.3 7,.54 5,.74 7,1.12 1,1.4 -1,1.58 11,2 9,2.4 1|u 1.28 0,1.44 9,1.58 0"
        + "|y 1.04 0,1.1 0,1.4 0|B 0 0 0,1.12 0 16,1.4 0 16,1.58 0 -8,2.4 0 0|R 0 -3 6,.14 -9 8,.3 -4 8,.54 6 7,.74 -4 7,.84 -9 8,1.12 -5 7,1.58 -10 9,2 -10 9,2.4 -3 6|L 0 4 -6,.14 7 -7,.3 9 -7,.54 -7 -8,.74 7 -7,1.12 5 -7,1.58 12 -8,2 12 -8,2.4 4 -6|e 0 .2,.14 1,1.9 1,2.3 .2|E 0 0",
      // one sent into an enemy with a pointed finger, two more, then the lantern held out and everything in them torn out by the chain
      ["haunt"] = "h 0 14 12 30,.1 15 12 34,.5 14 12 31,.62 10 14 30,.72 15 12 34,1 14 11 32,1.16 20 9 38,1.5 22 8 40,1.62 2 16 34,1.72 -4 18 33,2 2 15 32,2.3 14 12 30|b 0 -6 12,1 -6 12,1.16 0 24,1.5 0 28,1.62 30 40,1.72 40 46,2.3 -6 12"
        + "|l 0 7 -13 23,.05 8 -6 42,.12 26 0 34,.3 26 0 33,.5 10 -12 28,.6 4 -16 40,.72 24 -12 36,.9 23 -12 35,1.04 12 -12 30,1.16 23 -6 32,1.5 24 -5 34,1.62 -2 -19 30,1.72 -7 -20 30,2 2 -16 26,2.3 7 -13 23"
        + "|w 0 8,.05 -14,.12 22,.3 20,.5 4,.6 -20,.72 24,.9 20,1.16 0,1.5 0,1.62 26,1.72 30,2.3 8|n 0 4,.05 -8,.12 18,.3 16,.5 4,.6 -8,.72 18,.9 16,1.16 14,1.5 22,1.62 -18,1.72 -22,2 -6,2.3 4|c 0 1,.12 4,.5 2,.72 4,1.16 4,1.5 7,1.62 6,1.72 8,2 4,2.3 1"
        + "|B 0 0 0,1.16 0 4,1.62 0 20,2 0 0|R 0 -3 6,.12 -8 7,.5 -3 6,.72 -8 7,1.16 -9 8,1.5 -10 8,1.62 -13 8,2 -10 7,2.3 -3 6|L 0 4 -6,.12 11 -6,.5 4 -6,.72 11 -6,1.16 12 -7,1.5 12 -7,1.62 8 -7,2 6 -7,2.3 4 -6|e 0 .2,1 .3,1.16 1,1.8 1,2.1 .2|E 0 0,.08 1,.3 1,.45 0,.62 1,.9 1,1 0,1.16 1,1.8 1,2 0",
      ["gulp"] = "h 0 14 12 30,.12 12 11 22,.3 4 10 55,.5 4 10 57,.6 8 14 48,.7 24 6 36,1.1 24 6 35,1.34 18 9 38,1.42 8 16 40,1.8 12 13 32,2.2 14 12 30|b 0 -6 12,.3 0 70,.5 0 74,.6 20 60,.7 0 4,1.1 0 2,1.34 0 20,1.42 20 40,2.2 -6 12"
        + "|l 0 7 -13 23,.12 12 -11 20,.3 4 -14 52,.5 3 -14 54,.6 0 -17 44,.7 23 -7 34,1.1 23 -7 33,1.22 17 -4 30,1.34 15 -3 30,1.42 12 -23 38,1.8 10 -18 30,2.2 7 -13 23|w 0 8,.3 0,.6 14,.7 -6,1.34 0,2.2 8|n 0 4,.12 20,.3 -10,.5 -14,.7 26,1.1 22,1.34 12,1.42 -10,2.2 4"
        + "|c 0 1,.12 9,.3 0,.5 1,.7 7,1.34 6,1.42 2,2.2 1|u .2 0,.3 4,.42 0|B 0 0 0,.3 0 24,.6 0 16,.7 0 0|R 0 -3 6,.6 -5 7,.7 -11 8,1.3 -10 8,2.2 -3 6|L 0 4 -6,.6 5 -7,.7 12 -7,1.3 12 -7,2.2 4 -6|e 0 .3,.2 1,1.5 1,2 .2|E 0 0,.2 1,1.5 1,1.9 0",
      ["out"] = "h 0 14 12 30,.1 16 6 34,.22 15 4 30,.34 10 9 20,1.1 9 9 19,1.18 8 9 18,1.28 10 12 54,1.6 10 12 53,2.1 14 12 30|b 0 -6 12,.22 -10 6,.34 -8 -4,1.18 -8 -6,1.28 0 60,1.6 0 56,2.1 -6 12"
        + "|l 0 7 -13 23,.1 24 0 40,.2 25 2 30,.25 23 1 29,.34 14 -6 22,1.1 13 -6 20,1.18 13 -5 18,1.28 8 -23 40,1.6 8 -22 38,2.1 7 -13 23|w 0 8,.2 14,.34 0,1.18 0,1.28 0,2.1 8|n 0 4,.2 12,.34 30,1.18 36,1.28 -12,1.6 -8,2.1 4|c 0 1,.2 3,.34 13,1.18 15,1.28 0,1.6 1,2.1 1"
        + "|u 1.18 0,1.3 6,1.42 0|B 0 0 0,.2 0 -8,.34 0 -14,1.18 0 -16,1.28 0 20,1.6 0 14,2.1 0 0|R 0 -3 6,.34 -8 8,1.18 -8 8,1.28 -4 9,2.1 -3 6|L 0 4 -6,.34 8 -7,1.18 8 -7,1.28 4 -10,2.1 4 -6|e 0 .4,.2 .4,.25 0,1.18 0,1.26 1,1.7 1,2.1 .2|E 0 0,1.2 0,1.28 1,1.5 0",
      ["away"] = "h 0 14 12 30,.1 12 12 22,.24 8 14 56,.84 9 14 57,.92 20 12 22,1.3 18 12 20,1.8 14 12 30|b 0 -6 12,.24 0 80,.84 0 84,.92 0 -10,1.3 0 -6,1.8 -6 12|l 0 7 -13 23,.1 10 -12 18,.24 6 -17 56,.84 7 -17 57,.92 6 -24 34,1.3 9 -20 28,1.8 7 -13 23"
        + "|w 0 8,.24 0,.92 0,1.8 8|n 0 4,.1 24,.24 -4,.5 14,.7 10,.84 -10,.94 36,1.3 26,1.8 4|p .24 0,.5 12,.84 -8,.94 0|c 0 1,.1 10,.24 -3,.84 -3,.94 13,1.3 10,1.8 1|u .1 0,.26 12,.5 54,.68 52,.84 24,.9 0|s .3 0,.45 5,.6 -5,.75 3,.9 0"
        + "|B 0 0 0,.24 0 20,.5 0 -4,.94 0 -6,1.8 0 0|R 0 -3 6,.1 -3 6,.3 -7 5,.5 -12 5 2,.7 -9 5 4,.84 2 6,.94 -10 9,1.3 -10 9,1.8 -3 6|L 0 4 -6,.1 4 -6,.3 -3 -5,.5 -6 -5 5,.7 -12 -5 2,.84 6 -6,.94 11 -8,1.3 11 -8,1.8 4 -6|e 0 .3,.2 1,1.2 1,1.6 .2|E 0 0,.2 1,1 1,1.3 0",
      ["cage"] = "h 0 14 12 30,.1 2 18 24,.16 4 17 26,.24 22 8 54,.34 20 9 50,.5 14 11 55,.58 16 10 56,.68 24 7 22,1.1 23 8 22,1.46 22 8 26,1.54 10 18 42,1.9 20 8 40,2 16 11 32,2.3 14 12 30|b 0 -6 12,.1 20 -40,.24 0 60,.34 0 50,.58 0 70,.68 0 0,1.54 30 40,1.9 0 20,2 -6 4,2.3 -6 12"
        + "|l 0 7 -13 23,.1 14 -6 28,.24 2 -17 30,.5 12 -13 54,.58 13 -12 56,.68 23 -9 22,1.1 22 -9 22,1.46 21 -9 26,1.54 9 -23 42,1.9 8 -14 28,2.3 7 -13 23|w 0 8,.1 40,.24 -18,.5 0,1.54 0,2.3 8|n 0 4,.1 10,.24 -6,.58 -12,.68 34,1.46 28,1.54 -12,1.9 2,2.3 4"
        + "|c 0 1,.1 8,.24 -1,.58 0,.68 11,1.46 9,1.54 1,1.9 1,2.3 1|u .16 0,.25 5,.34 0|B 0 0 0,.24 0 26,.58 0 26,.68 0 0|R 0 -3 6,.1 -8 8,.24 6 7,.58 -4 7,.68 -10 9,1.46 -10 9,2.3 -3 6|L 0 4 -6,.1 7 -7,.24 -6 -7,.58 5 -7,.68 12 -8,1.46 12 -8,2.3 4 -6|e 0 .2,.1 1,.3 0,2 .2|E 0 0,.58 1,1.6 1,1.8 0" };

    /// SummonerMoves.cs, in place of SmWatch: this look's move, at its own time.
    bool WlPlay(SmBody b, float now) {
      if (wlLook == null || b.Weapon != WeaponId.WispLantern) return false;
      if (wlClip == null) wlClip = new KtClip(WlClips[wlLook]);
      b.Clip = wlClip; b.Move = SmMove.Alt; b.Pace = 1f; b.At = now - wlT; b.ActedAt = now; return true;
    }
    /// HeldWeaponsBlender.cs: the lantern is off its stick (out on its chain, or thrown).
    static bool WlOff => wlLook == "lamp" ? wlT > 0.1f && wlT < 2.16f : wlLook == "cage" && wlT > 0.2f && wlT < 1.92f;

    // ---- when and where
    static float WlS(float t, float a, float b) { float u = Mathf.Clamp01((t - a) / (b - a)); return u * u * (3f - 2f * u); }
    static float WlL(float t, float a, float b) => Mathf.Clamp01((t - a) / (b - a));
    static float WlE(float t, float a, float b) { float u = 1f - WlL(t, a, b); return 1f - u * u * u; }
    static float WlH(int i) => Hash01(i * 7 + 5);
    static V2 WlXY(Vector3 v) => new V2(v.x, v.y);
    static Vector3 WlV(V2 p, float z) => new Vector3(p.X, p.Y, Mathf.Max(0.5f, z));
    static Vector3 WlAt(float x, float y, float z) => WlV(wlHome + new V2(x, y), z);
    static Vector3 WlFace(float a) => new Vector3(Mathf.Cos(a), -0.6f * Mathf.Sin(a), 0.8f * Mathf.Sin(a));
    public static float WlEnd => wlLook == "lights" ? 2.45f : wlLook == "lamp" ? 2.5f : wlLook == "haunt" ? 2.45f : wlLook == "gulp" ? 2.3f : wlLook == "out" ? 2.2f : wlLook == "away" ? 2.1f : 2.4f;
    /// Hit-stops: when, how long.
    public static float[] WlStops => wlLook == "lights" ? new[] { 0.24f, 0.03f, 0.84f, 0.04f, 1.64f, 0.08f } : wlLook == "lamp" ? new[] { 0.3f, 0.03f, 0.74f, 0.03f, 1.58f, 0.09f } : wlLook == "haunt" ? new[] { 0.26f, 0.03f, 0.84f, 0.03f, 1.62f, 0.09f } :
      wlLook == "gulp" ? new[] { 1.36f, 0.08f } : wlLook == "out" ? new[] { 1.26f, 0.09f } : wlLook == "away" ? new[] { 0.9f, 0.08f } : new[] { 0.64f, 0.06f, 1.5f, 0.07f };
    public static float[] WlShakes => wlLook == "lights" ? new[] { 0.24f, 2f, 0.84f, 3f, 1.64f, 9f } : wlLook == "lamp" ? new[] { 0.3f, 3f, 0.74f, 3f, 1.58f, 10f } : wlLook == "haunt" ? new[] { 0.26f, 2f, 0.84f, 3f, 1.62f, 8f } :
      wlLook == "gulp" ? new[] { 0.44f, 3f, 1.36f, 11f } : wlLook == "out" ? new[] { 1.26f, 10f } : wlLook == "away" ? new[] { 0.9f, 9f } : new[] { 0.64f, 9f, 1.5f, 10f };
    public static V2 WlBody(float t) => new V2(wlLook == "away" ? 285f * WlS(t, 0.26f, 0.88f) : wlLook == "lights" ? 10f * WlS(t, 1.3f, 1.48f) * (1f - WlS(t, 1.95f, 2.3f)) : wlLook == "haunt" ? -8f * WlE(t, 1.6f, 1.72f) * (1f - WlS(t, 1.95f, 2.3f)) : 0f, 0f);
    public static V2 WlLookAt => wlLook == "out" ? new V2(135f, -6f) : wlLook == "away" ? new V2(150f, -20f) : wlLook == "gulp" ? new V2(165f, -52f) : wlLook == "cage" ? new V2(135f, -62f) : new V2(150f, -16f);
    public static float WlZoom => wlLook == "gulp" || wlLook == "cage" ? 2.6f : wlLook == "away" ? 2.65f : 2.9f;
    static readonly V2[] WlThree = { new V2(165f, -42f), new V2(235f, 36f), new V2(292f, -24f) };
    public static V2[] WlFoes => wlLook == "gulp" ? new[] { new V2(140f, -34f), new V2(176f, 26f), new V2(214f, -18f), new V2(252f, 30f) } : wlLook == "out" ? new[] { new V2(120f, -62f), new V2(196f, 44f), new V2(246f, -44f), new V2(70f, 62f) } :
      wlLook == "away" ? new[] { new V2(120f, -22f), new V2(190f, 24f), new V2(312f, -48f), new V2(330f, 40f) } : wlLook == "cage" ? new[] { new V2(170f, -48f), new V2(262f, -44f), new V2(276f, 30f), new V2(186f, 46f) } : WlThree;

    static Vector3 WlFly(Vector3 at, V2 by, float t, float t0, float high, float over = 0.55f) => at + new Vector3(by.X, by.Y, 0f) * WlE(t, t0, t0 + over) + new Vector3(0f, 0f, high * Mathf.Sin(MathX.Pi * WlL(t, t0, t0 + over * 0.9f)));
    /// A knock it takes a step back from and comes back to where it stood.
    static float WlNudge(float t, float at) => t < at ? 0f : WlE(t, at, at + 0.1f) * (1f - WlS(t, at + 0.14f, at + 0.34f));
    public static Vector3 WlFoe(int k, float t, out bool flash, out bool stun) {
      V2 s = WlFoes[k]; var p = new Vector3(s.X, s.Y, 0f); float fl = 99f; stun = false;
      Func<V2, V2> from = c => { var d = s - c; return d.Length < 1f ? new V2(1f, 0f) : d.Normalized(); }; Action<float> hit = at => { if (t >= at) fl = Mathf.Min(fl, t - at); };
      switch (wlLook) {
        case "lights": { float[][] on = { new[] { 0.24f, 0.84f }, new[] { 0.32f, 0.84f }, new[] { 0.95f } }; foreach (float h in on[k]) { hit(h); p.x += 12f * WlNudge(t, h); } hit(1.64f); p = WlFly(p, from(new V2(230f, -2f)) * 52f, t, 1.64f, 54f); break; }
        case "lamp": { float d = s.Length, w1 = 0.3f + Mathf.Max(0f, d - 150f) / 900f, w2 = 0.74f + Mathf.Max(0f, d - 150f) / 900f; hit(w1); hit(w2); p.x += 13f * WlNudge(t, w1) + 13f * WlNudge(t, w2); p.y += -9f * WlNudge(t, w1) + 9f * WlNudge(t, w2); float b = 1.58f + Mathf.Max(0f, d - 210f) / 700f; hit(b); stun = t > b; p = WlFly(p, from(new V2(130f, 0f)) * 44f, t, b, 58f); break; }
        case "haunt": { float at = k == 0 ? 0.26f : 0.84f; hit(at); p.x += 9f * WlNudge(t, at); if (t > at && t < 1.16f) { p.x += 0.9f * Mathf.Sin(t * 47f + k); if (MathX.Fmod(t + k * 0.07f, 0.25f) < 0.05f) fl = 0f; }
          float up = WlS(t, 1.16f, 1.46f); if (t >= 1.16f && t < 1.62f) { p.z = 20f * up; p.x += 1.8f * up * Mathf.Sin(t * 61f + k * 2f); p.y += 1.5f * up * Mathf.Cos(t * 53f + k); stun = true; } hit(1.62f); if (t >= 1.62f) { stun = true; p.z = 20f * (1f - WlL(t, 1.62f, 1.9f)); p = WlFly(p, new V2(-34f, 0f), t, 1.62f, 34f); } break; }
        case "gulp": { V2 g = WlGiant(t); float at = WlGulpAt(s.X); if (t >= at && t < 1.36f) { float u = WlL(t, at, at + 0.08f); V2 inb = g + V2.FromAngle(k * 1.7f + t * 9f) * 9f; p = new Vector3(Mathf.Lerp(s.X, inb.X, u), Mathf.Lerp(s.Y, inb.Y, u), 18f * u); stun = true; } if (t >= 1.36f) { hit(1.36f); stun = true; V2 a = WlGiant(1.36f), d = V2.FromAngle(k * MathX.Tau / 4f + 0.6f); p = WlFly(new Vector3(a.X, a.Y, 0f), d * 84f, t, 1.36f, 66f, 0.65f); } break; }
        case "out": { foreach (var c in WlCuts) if (c.X == k) { hit(c.Y); p.x += 5f * WlNudge(t, c.Y); } hit(1.26f); p = WlFly(p, from(V2.Zero) * 30f, t, 1.26f, 40f); stun = t > 1.26f; break; }
        case "away": if (k < 2) { float at = k == 0 ? 0.5f : 0.63f; hit(at); for (int i = 1; i < 5; i++) hit(at + 0.25f * i); p.x += 7f * WlNudge(t, at); p.y += (s.Y < 0f ? -12f : 12f) * WlE(t, at, at + 0.2f); } else { hit(0.9f); p = WlFly(p, from(new V2(285f, 0f)) * 56f, t, 0.9f, 46f); } break;
        case "cage": { V2 c = new V2(222f, 0f), d = s - c; float pull = WlS(t, 0.5f, 0.66f) * 0.42f; p = new Vector3(c.X + d.X * (1f - pull), c.Y + d.Y * (1f - pull), 0f); stun = t > 0.64f; hit(0.64f); if (t > 0.72f && t < 1.48f) { if (MathX.Fmod(t + k * 0.05f, 0.2f) < 0.06f) fl = 0f; p.x += 1.3f * Mathf.Sin(t * 43f + k); p.z = 5f * Mathf.Abs(Mathf.Sin(t * 11f + k * 1.9f)); } hit(1.5f); if (t >= 1.5f) { p.z = 0f; p = WlFly(p, from(c) * 78f, t, 1.5f, 58f, 0.6f); } break; }
      }
      flash = fl < 0.1f; return p;
    }

    // ---- pieces
    void WlGlow(V2 c, float r, float a) { EfBegin(c); EfDown(); FanGradient(c, r, WlMid.WithAlpha(a), WlMid.WithAlpha(0f), 32); EfUp(); EfEnd(); }
    void WlMote(Vector3 p, float s, float a) { if (a <= 0f || s < 0.2f) return; p.z = Mathf.Max(1f, p.z); for (int k = 0; k < 2; k++) { Vector3 d = WlFace(k * MathX.Pi / 2f + p.x) * (s * 1.7f); EfStick(p - d, p + d, s * 0.7f, s * 0.7f, WlCore.WithAlpha(a), WlHot.WithAlpha(a)); } }
    void WlRay(Vector3 a, Vector3 b, float w, float al) { EfStick(a, b, w * 2.6f, w * 2.6f, WlDeep.WithAlpha(0.35f * al), WlDeep.WithAlpha(0.35f * al)); EfStick(a, b, w, w, WlHot.WithAlpha(0.95f * al), WlHot.WithAlpha(0.95f * al)); EfStick(a, b, w * 0.4f, w * 0.4f, Rgba.White.WithAlpha(al), Rgba.White.WithAlpha(al)); }
    void WlHoop(Vector3 p, float r, float tip, float w, Rgba col, int segs) { float ct = Mathf.Cos(tip), st = Mathf.Sin(tip); Vector3 q = default(Vector3); for (int i = 0; i <= segs; i++) { float a = MathX.Tau * i / segs; Vector3 n = p + new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r * ct, Mathf.Sin(a) * r * st); n.z = Mathf.Max(0.6f, n.z); if (i > 0) EfStick(q, n, w, w, col, col); q = n; } }
    /// Ghost fire standing on the floor: a few tongues, hot at the foot.
    void WlFire(V2 at, float w, float h, float a, float t, int seed) { if (a <= 0.02f) return; for (int i = 0; i < 3; i++) { float s = seed + i * 1.7f; EfFlame(at + new V2((i - 1) * w * 0.36f, (i == 1 ? 1f : -1f) * w * 0.08f), 0.5f, w * (i == 1 ? 0.8f : 0.55f), h * (i == 1 ? 1f : 0.66f), (i == 1 ? WlCore : WlHot).WithAlpha(0.9f * a), WlDeep.WithAlpha(0.9f * a), t, s); } }
    /// A wisp's wake: fire torn off it, `len` s of where it's been; only while it's fast.
    void WlWake(Func<float, Vector3> way, float t, float len, float w, float a = 1f) {
      const int n = 18; var at = new Vector3[n + 1]; var hot = new float[n + 1]; int m = n; for (int i = 0; i <= n; i++) { at[i] = way(Mathf.Max(0f, t - len * i / n)); if (i > 0 && (at[i] - at[i - 1]).magnitude > 140f) { m = i - 1; break; } }
      if (m < 2) return; for (int i = 0; i <= m; i++) { float gone = (at[Mathf.Min(m, i + 1)] - at[Mathf.Max(0, i - 1)]).magnitude / (Mathf.Min(m, i + 1) - Mathf.Max(0, i - 1)); hot[i] = Mathf.Clamp01(gone / (len / n) / 420f - 0.3f) * a * (1f - i / (float)m); }
      Func<int, Vector3> across = i => EfAcross(at[Mathf.Max(0, i - 1)] - at[Mathf.Min(m, i + 1)]);  // (shared by the two pieces that meet there, or the ribbon breaks at every joint)
      for (int lay = 0; lay < 2; lay++) for (int i = 0; i < m; i++) { if (hot[i] <= 0.01f || (at[i] - at[i + 1]).magnitude < 0.3f) continue; float wi = w * (lay == 0 ? 1f : 0.42f) * (1f - i / (float)m) * 0.5f, wj = w * (lay == 0 ? 1f : 0.42f) * (1f - (i + 1f) / m) * 0.5f; EfSolidAt(WlXY((at[i] + at[i + 1]) * 0.5f));
        EfStroke(EfCam(at[i]), EfCam(at[i + 1]), across(i) * wi, across(i + 1) * wj, (lay == 0 ? WlMid : WlCore).WithAlpha((lay == 0 ? 0.55f : 0.95f) * hot[i]), (lay == 0 ? WlMid : WlCore).WithAlpha((lay == 0 ? 0.55f : 0.95f) * hot[i + 1])); EfSolidDone(); }
      Vector3 v = way(t) - way(Mathf.Max(0f, t - 0.02f)); if (v.magnitude < 5f || v.magnitude > 90f) return;
      for (int i = 0; i < 9; i++) { float u = WlH(i + 70), back = t - 0.34f * u; if (back < 0f) continue; Vector3 p = way(back); V2 d = V2.FromAngle(WlH(i + 20) * MathX.Tau); WlMote(p + new Vector3(d.X, d.Y, WlH(i) + 0.3f) * (4f + 18f * u), 2.1f * (1f - u), (1f - u) * a); }
    }
    /// Ghost fire going off on the floor.
    void WlBurst(V2 at, float R, float age, int seed, float pillar = 0f) {
      if (age < 0f || age > 0.95f) return; float e = WlE(age, 0f, 0.32f), k = WlL(age, 0f, 0.42f), f = 1f - WlL(age, 0.1f, 0.95f);
      EfBegin(at); EfDown(); FanGradient(at, R, WlHot.WithAlpha(0.7f * f), WlDeep.WithAlpha(0.14f * f), 40); if (k < 1f) Arc(at, R * e, 6f * (1f - k) + 1.5f, WlCore.WithAlpha(1f - k), 56); Arc(at, R, 2f, WlMid.WithAlpha(0.8f * f), 56); EfUp();
      if (k < 1f) { EfWave(at, R * e, 46f * (1f - k) + 5f, WlHot.WithAlpha(0.85f * (1f - k)), 52); EfWave(at, R * 0.62f * e, 70f * (1f - k), WlMid.WithAlpha(0.7f * (1f - k)), 44); } EfEnd();
      if (age < 0.22f) { float q = age / 0.22f; EfDome(at, R * (0.35f + 0.6f * WlE(q, 0f, 1f)), R * (0.3f + 0.45f * WlE(q, 0f, 1f)), WlHot.WithAlpha(0.6f * (1f - q))); EfPuff(at, 20f, R * 0.5f * (0.6f + 0.6f * q), WlCore.WithAlpha(0.95f * (1f - q))); }
      for (int i = 0; i < 12; i++) { float an = (i + 0.6f * WlH(i + seed)) * MathX.Tau / 12f, far = R * (0.3f + 0.6f * WlH(i + seed + 40)) * (0.5f + 0.5f * e); WlFire(at + V2.FromAngle(an) * far, 15f + 9f * WlH(i + seed + 9), (40f + 34f * WlH(i + seed + 60)) * (1f - 0.5f * k), f * f * WlL(age, 0f, 0.05f), age + i, seed + i); }
      for (int i = 0; i < 14; i++) { if (k >= 1f) break; float an = (i + 0.7f * WlH(i + seed)) * MathX.Tau / 14f, up = 0.15f + 0.75f * WlH(i + seed + 40), far = R * (0.75f + 0.5f * WlH(i + seed + 80)); V2 d = V2.FromAngle(an); Func<float, Vector3> o = u => WlV(at + d * (far * u), 12f + far * 0.55f * up * u); EfStick(o(e * (0.2f + 0.75f * k)), o(e), 5f * (1f - k), 0.6f, WlCore.WithAlpha(1f - k), WlMid.WithAlpha(0.8f * (1f - k))); }
      for (int i = 0; i < 24; i++) { float an = WlH(i + seed + 9) * MathX.Tau, sp = R * (0.5f + 1.1f * WlH(i + seed + 31)), life = 0.45f + 0.5f * WlH(i + seed + 57); if (age > life) continue; float u = age / life; WlMote(WlV(at + V2.FromAngle(an) * (sp * (1f - (1f - u) * (1f - u))), 14f + 90f * WlH(i + seed + 77) * u * (1.5f - u)), 2.8f * (1f - 0.6f * u), 1f - u); }
      if (pillar > 0f && age < 0.6f) { float q = 1f - WlL(age, 0.08f, 0.6f); for (int j = 0; j < 5; j++) EfFlame(at + new V2((j - 2) * R * 0.16f, 0f), 1f, R * 0.5f * q, pillar * (1f - 0.18f * Mathf.Abs(j - 2)) * q, WlCore.WithAlpha(0.85f * q), WlDeep.WithAlpha(0.8f * q), age, j * 2.2f); }
    }
    /// What a wisp does to an enemy it goes through.
    void WlPop(Vector3 p, float r, float age) {
      if (age < 0f || age > 0.22f) return; float k = age / 0.22f; EfPuff(WlXY(p), p.z, r * 0.9f * (1f - k), WlHot.WithAlpha(0.95f)); WlHoop(p, r * (0.5f + 1.3f * WlE(k, 0f, 1f)), MathX.Pi / 2f - 0.64f, 3f * (1f - k) + 0.4f, WlHot.WithAlpha(1f - k), 20);
      for (int i = 0; i < 9; i++) { Vector3 d = WlFace(i * MathX.Tau / 9f + p.x); EfStick(p + d * (r * (0.5f + 1.2f * k)), p + d * (r * (0.9f + 1.9f * WlE(k, 0f, 1f))), 3f * (1f - k), 0.4f, WlCore.WithAlpha(1f - k), WlMid.WithAlpha(1f - k)); }
    }

    // ---- the game's own models: the wisps, the lantern off its stick, its chain
    static readonly Minion[] wlWisps = new Minion[5];
    void WlWisp(int i, Vector3 at, float scale, float t) {
      var m = wlWisps[i] ?? (wlWisps[i] = new Minion { Id = 9100 + i, Kind = MinionKind.Wisp, Owner = Me.Id, Companion = true }); m.Pos = m.Disp = WlXY(at); m.Scale = scale; if (scale < 0.05f) return; WlGlow(m.Disp, 26f * Mathf.Min(scale, 2f), 0.3f); MsMinion(m, wlNow, 1f, 1f, at.z - 15f * scale);
    }
    /// WeaponsSummoner.bytes' lantern in two: what hangs (`WlLamp`, its hook at 0) and the stick (`WlStick`).
    public static bool WlSplit() {
      var model = BmModel.Get("WeaponsSummoner"); if (model == null || !model.Has("WispLantern")) return false; if (model.Has("WlLamp")) return true;
      var all = (Dictionary<string, BmPart[]>)typeof(BmModel).GetField("parts", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(model); var full = all["WispLantern"];
      Func<BmPart, bool[]> hangs = p => {  // (by whole pieces, or the roof would lose the side by the hook)
        var root = new int[p.V.Length]; var seen = new Dictionary<Vector3, int>(); for (int i = 0; i < root.Length; i++) { Vector3 k = new Vector3(Mathf.Round(p.V[i].x * 50f), Mathf.Round(p.V[i].y * 50f), Mathf.Round(p.V[i].z * 50f)); int at; if (!seen.TryGetValue(k, out at)) seen[k] = at = i; root[i] = at; }
        Func<int, int> of = i => { while (root[i] != i) i = root[i]; return i; }; for (int i = 0; i < p.T.Length; i += 3) { root[of(p.T[i + 1])] = of(p.T[i]); root[of(p.T[i + 2])] = of(p.T[i]); }
        var low = new Dictionary<int, Vector3>(); foreach (int i in p.T) { int r = of(i); Vector3 v; low[r] = low.TryGetValue(r, out v) ? new Vector3(Mathf.Min(v.x, p.V[i].x), 0f, Mathf.Min(v.z, p.V[i].z)) : p.V[i]; }
        return Enumerable.Range(0, p.T.Length / 3).Select(i => low[of(p.T[i * 3])]).Select(v => v.x > 13.5f || v.x > 9.3f && v.z < -3f).ToArray(); };
      Func<BmPart, bool, BmPart> cut = (p, lamp) => {
        var q = p.Dyed(c => c); var t = new List<ushort>(); var bias = new List<float>(); int n = p.T.Length / 3; var now = new int[n]; int made = 0; var hung = hangs(p);
        for (int i = 0; i < n; i++) { bool on = hung[i]; now[i] = -1; if (on != lamp) continue; now[i] = made++; for (int j = 0; j < 3; j++) t.Add(p.T[i * 3 + j]); if (p.Bias != null && p.Bias.Length == n) bias.Add(p.Bias[i]); }
        var e = new List<ushort>(); for (int i = 0; i + 3 < p.E.Length; i += 4) { int a = p.E[i + 2] == 65535 ? -1 : now[p.E[i + 2]], b = p.E[i + 3] == 65535 ? -1 : now[p.E[i + 3]]; if (a < 0 && b < 0) continue; e.Add(p.E[i]); e.Add(p.E[i + 1]); e.Add((ushort)(a < 0 ? b : a)); e.Add(a < 0 || b < 0 ? (ushort)65535 : (ushort)b); }
        q.T = t.ToArray(); q.E = e.ToArray(); if (p.Bias != null && p.Bias.Length == n) q.Bias = bias.ToArray(); if (lamp) { q.V = Array.ConvertAll(p.V, v => v - new Vector3(15f, 0f, 0.4f)); } return q; };
      all["WlLamp"] = Array.ConvertAll(full, p => cut(p, true)); all["WlStick"] = Array.ConvertAll(full, p => cut(p, false)); return true;
    }
    /// The lantern by itself, its top at `top`, hanging along -`up`; `flat`: how tall it is for its width; `fire`: how big its flame is.
    void WlLamp(int id, V2 stand, Vector3 top, Vector3 up, float size, float turn, float fire, float flat = 1f) {
      var model = BmModel.Get("WeaponsSummoner"); if (model == null || !PvModelBegin(stand)) return; MsBegin(stand, 0f, 1f, WlHot, Mathf.Max(20f, 15f * size));
      Vector3 d = top - new Vector3(stand.X, stand.Y, 0f), at = V3(d.x * mDir.X + d.y * mDir.Y, d.x * mSide.X + d.y * mSide.Y, d.z), z = V3(up.x * mDir.X + up.y * mDir.Y, up.x * mSide.X + up.y * mSide.Y, up.z).normalized, x = Vector3.Cross(Mathf.Abs(z.y) < 0.9f ? Vector3.up : Vector3.right, z).normalized, y = Vector3.Cross(z, x);
      bmM = model; bmLv = BmLevel; bmTint = Rgba.White; bmHot = default(Rgba); bmRoot = BmBone.Root; float c = Mathf.Cos(turn), s = Mathf.Sin(turn); Vector3 x1 = x * c + y * s, y1 = y * c - x * s;
      BmHang("WlLamp", new BmBone { O = at, X = x1, Y = y1, Z = z * flat }, 0f, size); if (fire > 0f) BmHang("WispFlame", new BmBone { O = at - z * (7.8f * size * flat), X = x1, Y = y1, Z = z * flat }, 0f, size * fire);
      MsEnd(9200 + id, 0f, 0); PvModelEnd();
    }
    void WlChain(int id, Vector3 a, Vector3 b, float sag) {
      float len = (b - a).magnitude; if (len < 4f) return; const float link = 8f; int n = Mathf.Clamp(Mathf.RoundToInt(len / link), 1, 30); Func<float, Vector3> at = u => { var p = Vector3.Lerp(a, b, u); p.z = Mathf.Max(1.5f, p.z - sag * 4f * u * (1f - u)); return p; };
      for (int i = 0; i < n; i++) { Vector3 p = at(i / (float)n), q = at((i + 1f) / n); V2 o = WlXY((p + q) * 0.5f); if (!BmAb("LanternWisp") || !PvModelBegin(o)) return; MsBegin(o, 0f, 1f, WlHot, 20f); Vector3 d = p - new Vector3(o.X, o.Y, 0f), w = (q - p); Vector3 l = V3(d.x * mDir.X + d.y * mDir.Y, d.x * mSide.X + d.y * mSide.Y, d.z), x = V3(w.x * mDir.X + w.y * mDir.Y, w.x * mSide.X + w.y * mSide.Y, w.z); BmAb("LanternWisp"); BmHang("link", BmBone.Along(l, x, Vector3.forward), 0f, 1.35f, w.magnitude / (6.3f * 1.35f)); MsEnd(9300 + id * 40 + i, 0f, 0); PvModelEnd(); }
    }

    // ---- where the wisps are
    static Vector3 WlRing(int i, float t) { float a = 2.5f * t + i * MathX.Tau / 3f + 0.5f; return WlV(wlHome + WlBody(t) + V2.FromAngle(a) * 40f, 17f + 3f * Mathf.Sin(t * 5f + i * 2f)); }
    /// Along `k`: when, x, y, z (x 999: its place in the ring), how high it arcs and how far to its right it swings on the way there, and 1 to ease.
    static Vector3 WlGo(float[][] k, int i, float t) {
      if (t <= k[0][0]) return WlRing(i, t); int j = 0; while (j < k.Length - 1 && t >= k[j + 1][0]) j++; if (j == k.Length - 1) return k[j][1] > 900f ? WlRing(i, t) : WlAt(k[j][1], k[j][2], k[j][3]);
      var a = k[j]; var b = k[j + 1]; float u = WlL(t, a[0], b[0]); if (b.Length > 6) u = u * u * (3f - 2f * u); Vector3 p = a[1] > 900f ? WlRing(i, t) : WlAt(a[1], a[2], a[3]), q = b[1] > 900f ? WlRing(i, t) : WlAt(b[1], b[2], b[3]); V2 side = (WlXY(q) - WlXY(p)).Normalized().Orthogonal(); float h = 4f * u * (1f - u);
      Vector3 r = Vector3.Lerp(p, q, u); return new Vector3(r.x + side.X * b[5] * h, r.y + side.Y * b[5] * h, Mathf.Max(1f, r.z + b[4] * h));
    }
    static readonly float[][][] WlLightsWay = {
      new[] { new[] { 0.1f, 999f, 0f, 0f, 0f, 0f }, new[] { 0.24f, 165f, -42f, 20f, 8f, -12f }, new[] { 0.32f, 235f, 36f, 20f, 0f, -10f }, new[] { 0.6f, 999f, 0f, 0f, 14f, 70f } },
      new[] { new[] { 0.64f, 999f, 0f, 0f, 0f, 0f }, new[] { 0.84f, 165f, -42f, 20f, 20f, 56f }, new[] { 0.95f, 292f, -24f, 20f, 0f, 20f }, new[] { 1.18f, 999f, 0f, 0f, 20f, -60f } },
      new[] { new[] { 0.64f, 999f, 0f, 0f, 0f, 0f }, new[] { 0.84f, 235f, 36f, 20f, 20f, -80f }, new[] { 1.16f, 999f, 0f, 0f, 24f, 70f } } };
    static readonly float[][][] WlHauntWay = {
      new[] { new[] { 0.1f, 999f, 0f, 0f, 0f, 0f }, new[] { 0.26f, 165f, -42f, 20f, 16f, -14f } },
      new[] { new[] { 0.66f, 999f, 0f, 0f, 0f, 0f }, new[] { 0.84f, 235f, 36f, 20f, 16f, 30f } },
      new[] { new[] { 0.66f, 999f, 0f, 0f, 0f, 0f }, new[] { 0.84f, 292f, -24f, 20f, 16f, -34f } } };
    static Vector3 WlThreeAt(int i, float t) {  // all three: wound over the lantern, thrown as one, sprung out of the burst
      const float cast = 1.44f, land = 1.64f; float a = 11f * (t - 1.1f) + 14f * Mathf.Max(0f, t - 1.1f) * (t - 1.1f) + i * MathX.Tau / 3f;
      if (t < 1.1f) return WlGo(WlLightsWay[i], i, t); V2 b = wlHome + WlBody(t); Vector3 over = WlV(b + new V2(2f, 8f), 70f);
      if (t < cast) { float u = WlS(t, 1.1f, 1.3f), r = Mathf.Lerp(40f, 13f, WlS(t, 1.12f, 1.42f)); Vector3 w = over + new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, 2f * Mathf.Sin(a)); return Vector3.Lerp(WlGo(WlLightsWay[i], i, t), w, u); }
      if (t < land) { float u = WlL(t, cast, land); Vector3 c = Vector3.Lerp(over, WlAt(232f, -2f, 14f), u); float r = 13f * (1f - 0.4f * u), q = a * 1.0f; return c + new Vector3(0.3f * r * Mathf.Sin(q), r * Mathf.Cos(q), r * Mathf.Sin(q)); }
      float back = WlL(t, land + 0.04f + 0.05f * i, 2.14f + 0.05f * i); back = back * back * (3f - 2f * back); V2 d = V2.FromAngle(i * MathX.Tau / 3f + 2.6f); Vector3 from = WlAt(232f, -2f, 14f); float o = 4f * back * (1f - back); return Vector3.Lerp(from, WlRing(i, t), back) + new Vector3(d.X * 60f * o, d.Y * 60f * o, 62f * o);
    }

    // ---- Fire
    void WlLights(float t) {
      const float land = 1.64f; V2 at = wlHome + new V2(232f, -2f);
      for (int i = 0; i < 3; i++) { int k = i; Func<float, Vector3> way = q => WlThreeAt(k, q); WlWake(way, t, 0.17f, 15f); WlWisp(i, way(t), 1.1f + 0.3f * WlS(t, 1.2f, 1.4f) * (1f - WlS(t, land, 1.9f)), t); }
      foreach (var h in new[] { new V2(0f, 0.24f), new V2(1f, 0.32f), new V2(0f, 0.84f), new V2(1f, 0.84f), new V2(2f, 0.95f) }) WlPop(WlV(wlHome + WlThree[(int)h.X], 22f), 24f, t - h.Y);
      if (t > 1.12f && t < 1.46f) { float k = WlS(t, 1.12f, 1.42f); V2 b = wlHome + WlBody(t) + new V2(2f, 8f); WlGlow(b, 90f * k, 0.4f * k); EfPuff(b, 70f, 26f * k, WlMid.WithAlpha(0.5f * k)); for (int j = 0; j < 2; j++) WlHoop(WlV(b, 70f), 26f - 12f * k + 9f * j, 0.25f, 2f, WlHot.WithAlpha(0.7f * k), 24); }
      if (t > 1.2f && t < land) { EfBegin(at); EfDown(); Circle(at, 85f, WlMid.WithAlpha(0.14f), 44); Arc(at, 85f, 2.2f, WlHot.WithAlpha(0.85f), 52); EfUp(); EfEnd(); }
      if (t > 1.44f && t < land) { Vector3 h = (WlThreeAt(0, t) + WlThreeAt(1, t) + WlThreeAt(2, t)) / 3f, q = (WlThreeAt(0, t - 0.05f) + WlThreeAt(1, t - 0.05f) + WlThreeAt(2, t - 0.05f)) / 3f; EfPuff(WlXY(h), h.z, 26f, WlHot.WithAlpha(0.7f)); if (t > 1.5f) EfStick(h, q, 30f, 4f, WlHot.WithAlpha(0.6f), WlDeep.WithAlpha(0f)); }
      WlBurst(at, 85f, t - land, 3, 120f);
    }

    /// The lantern on its chain: where its top is.
    static Vector3 WlHead(float t, Vector3 tip) {
      Func<float, float, float, Vector3> arc = (an, r, z) => WlAt(Mathf.Cos(an) * r, Mathf.Sin(an) * r, z); float d = MathX.Pi / 180f;
      if (t < 0.56f) { float u = WlS(t, 0.1f, 0.18f), a = Mathf.Lerp(118f, -74f, WlS(t, 0.16f, 0.42f)) * d, r = Mathf.Lerp(38f, 148f, Mathf.Sin(MathX.Pi * Mathf.Clamp01(WlL(t, 0.14f, 0.48f) * 0.62f))); return Vector3.Lerp(tip, arc(a, r, 36f), u); }
      if (t < 1.02f) { Vector3 from = arc(-74f * d, 148f * Mathf.Sin(MathX.Pi * 0.62f), 36f); float a = Mathf.Lerp(-100f, 78f, WlS(t, 0.6f, 0.86f)) * d, r = Mathf.Lerp(50f, 148f, Mathf.Sin(MathX.Pi * Mathf.Clamp01(WlL(t, 0.56f, 0.92f) * 0.62f))); return Vector3.Lerp(from, arc(a, r, 36f), WlS(t, 0.56f, 0.64f)); }
      if (t < 1.44f) { Vector3 from = arc(78f * d, 140f, 36f); float a = 78f * d + 2.1f * MathX.Tau * (WlL(t, 1.02f, 1.44f) * (0.6f + 0.4f * WlL(t, 1.02f, 1.44f))); return Vector3.Lerp(from, arc(a, 42f, 84f), WlS(t, 1.02f, 1.16f)); }
      if (t < 1.58f) { float u = WlL(t, 1.44f, 1.58f); float a0 = 78f * d + 2.1f * MathX.Tau; Vector3 from = arc(a0, 42f, 84f); return Vector3.Lerp(from, WlAt(165f, 0f, 24f), u * u) + new Vector3(0f, 0f, 58f * Mathf.Sin(MathX.Pi * u)); }
      if (t < 1.86f) return WlAt(165f, 0f, 24f); return Vector3.Lerp(WlAt(165f, 0f, 24f), tip, WlS(t, 1.86f, 2.14f)) + new Vector3(0f, 0f, 40f * Mathf.Sin(MathX.Pi * WlL(t, 1.86f, 2.14f)));
    }
    /// A crescent of ghost fire thrown off the lantern's swing.
    void WlCrescent(float age, int way) {
      if (age < 0f || age > 0.34f) return; V2 h = wlHome; float r = 128f + 620f * age, a = 1f - WlL(age, 0.16f, 0.34f); const int n = 18; const float half = 0.66f; Func<int, V2> edge = i => { float u = -1f + 2f * i / n; return h + V2.FromAngle(u * half) * (r - 26f * u * u); };
      EfBegin(h); EfDown(); for (int i = 0; i < n; i++) { V2 p = edge(i), q = edge(i + 1), pb = h + (p - h) * 0.72f, qb = h + (q - h) * 0.72f; VQuad(pb, WlDeep.WithAlpha(0f), qb, WlDeep.WithAlpha(0f), q, WlHot.WithAlpha(0.6f * a), p, WlHot.WithAlpha(0.6f * a)); } EfUp(); EfEnd();
      for (int j = 0; j < 2; j++) for (int i = 0; i < n; i++) { float u = Mathf.Abs(-1f + (2f * i + 1f) / n); V2 b = V2.FromAngle(0f) * (-16f * j); EfSheet(edge(i) + b, edge(i + 1) + b, 0.5f, (46f - 12f * j) * (1f - 0.75f * u * u) * (0.8f + 0.2f * Mathf.Sin(age * 60f + i * 2.1f + j)), (j == 0 ? WlCore : WlMid).WithAlpha(0.85f * a), WlDeep.WithAlpha(0f), new V2(-12f, 0f)); }
      for (int i = 1; i < n; i += 2) WlFire(edge(i), 15f, 38f * (1f - 0.6f * Mathf.Pow(-1f + 2f * i / n, 2f)), a, age * way + i, i);
    }
    void WlLampSwing(float t) {
      var v = SmBodyOf(Me).K.Now; Vector3 hand = KtV(v, KtHand), rod = KtWay(v[KtBlade], v[KtBlade + 1]); Vector3 tip = KtAt(v, Me.Disp, Me.Aim, HeroUnit(Me), hand + rod * 15f); Func<float, Vector3> way = q => WlHead(q, tip); Vector3 top = way(t);
      if (WlOff) {
        V2 st = WlXY(top); Vector3 pull = (tip - top).normalized, up = Vector3.Lerp(new Vector3(0f, 0f, 1f), pull, t > 1.58f && t < 1.86f ? 0f : 0.75f).normalized; float big = 1.2f + 0.9f * WlS(t, 0.1f, 0.24f) * (1f - WlS(t, 1.9f, 2.14f)) + 0.5f * WlS(t, 1.1f, 1.4f) * (1f - WlS(t, 1.9f, 2.1f));
        if (t > 0.16f && t < 1.58f) { WlWake(q => way(Mathf.Max(0.16f, q)) - up * (8f * big), t, 0.2f, 30f * big * 0.5f); } WlGlow(st, 62f * big * 0.6f, 0.45f); WlChain(0, tip, top, t > 1.58f && t < 1.86f ? 6f : 2f); WlLamp(0, st, top, up, big, t * 7f, 1.5f); EfPuff(WlXY(top - up * (8f * big)), (top - up * (8f * big)).z, 13f * big, WlHot.WithAlpha(0.28f));
      }
      WlCrescent(t - 0.28f, 1); WlCrescent(t - 0.72f, -1);
      for (int k = 0; k < 3; k++) { float d = WlThree[k].Length, a = Mathf.Max(0f, d - 150f) / 900f; WlPop(WlV(wlHome + WlThree[k], 22f), 26f, t - 0.3f - a); WlPop(WlV(wlHome + WlThree[k], 22f), 26f, t - 0.74f - a); }
      const float land = 1.58f; V2 c = wlHome + new V2(165f, 0f); if (t > 1.16f && t < land) { EfBegin(c); EfDown(); Circle(c, 70f, WlMid.WithAlpha(0.14f), 44); Arc(c, 70f, 2.2f, WlHot.WithAlpha(0.85f), 48); for (int j = -1; j <= 1; j++) { V2 w = V2.FromAngle(j * 0.36f); Line(c + w * 70f, c + w * 190f, 2f, WlHot.WithAlpha(0.6f)); } EfUp(); EfEnd(); }
      float g = t - land; WlBurst(c, 70f, g, 17, 110f);
      if (g > 0f) for (int j = -1; j <= 1; j++) for (int i = 0; i < 9; i++) { float d = 34f + 18f * i, at = d / 700f; if (g < at) continue; float a = (1f - WlL(g, at + 0.3f, at + 0.62f)); V2 p = c + V2.FromAngle(j * 0.36f) * d; EfBegin(p); EfDown(); Circle(p, 11f, WlDeep.WithAlpha(0.5f * a), 12); EfUp(); EfEnd(); WlFire(p, 19f, (52f - 2.5f * i) * WlE(g, at, at + 0.07f) * (0.5f + 0.5f * a), a, t + i, i + j * 5); }  // the three of them running on along the floor
      for (int i = 0; i < 3; i++) { int k = i; Func<float, Vector3> w = q => { float u = WlL(q, land, land + 0.26f), b = WlS(q, land + 0.3f, 2.3f); Vector3 p = WlV(c + V2.FromAngle((k - 1) * 0.36f) * (190f * u), 16f); return Vector3.Lerp(p, WlRing(k, q), b) + new Vector3(0f, 0f, 46f * Mathf.Sin(MathX.Pi * b)); }; if (t < 0.12f) WlWisp(i, Vector3.Lerp(WlRing(i, t), tip, WlS(t, 0f, 0.12f)), 1.1f * (1f - WlS(t, 0.04f, 0.12f)), t); else if (t > land) { WlWake(w, t, 0.14f, 15f); WlWisp(i, w(t), 1.15f, t); } }  // (they're what burns in it till then)
    }

    static Vector3 WlHauntAt(int i, float t, V2 foe, float lift) {
      float inT = i == 0 ? 0.26f : 0.84f; if (t < inT) return WlGo(WlHauntWay[i], i, t); Vector3 f = WlV(wlHome + foe, 38f + lift + 3f * Mathf.Sin(t * 7f + i)); if (t < 1.62f) return Vector3.Lerp(WlAt(WlThree[i].X, WlThree[i].Y, 20f), f, WlS(t, inT, inT + 0.14f));
      float u = WlL(t, 1.62f, 1.86f + 0.04f * i); u = 1f - (1f - u) * (1f - u); Vector3 rip = WlV(wlHome + WlThree[i], 46f), home = WlV(wlHome + WlBody(t) + new V2(0f, 10f), 52f); float b = WlS(t, 1.84f + 0.04f * i, 2.2f); return Vector3.Lerp(Vector3.Lerp(rip, home, u), WlRing(i, t), b) + new Vector3(0f, (i - 1) * 26f * Mathf.Sin(MathX.Pi * u), 18f * Mathf.Sin(MathX.Pi * u));
    }
    void WlHaunt(float t) {
      const float rip = 1.62f; var v = SmBodyOf(Me).K.Now; Vector3 lamp = KtAt(v, Me.Disp, Me.Aim, HeroUnit(Me), KtV(v, KtHand) + KtWay(v[KtBlade], v[KtBlade + 1]) * 15f) - new Vector3(0f, 0f, 7f);
      for (int i = 0; i < 3; i++) {
        float inT = i == 0 ? 0.26f : 0.84f; bool fl, st; Vector3 f = WlFoe(i, t, out fl, out st); V2 at = wlHome + new V2(f.x, f.y); int k = i; bool inside = t >= inT && t < rip;
        WlPop(WlV(wlHome + WlThree[i], 22f), 26f, t - inT);
        if (inside) {  // it burns from inside
          float a = WlL(t, inT, inT + 0.1f), pull = WlS(t, 1.16f, 1.5f), p = 0.5f + 0.5f * Mathf.Sin(t * 25f + i); WlGlow(at, 40f + 22f * pull, (0.5f + 0.2f * p) * a); EfPuff(at, 20f + f.z, 19f + 6f * p + 8f * pull, WlMid.WithAlpha((0.42f + 0.2f * pull) * a));
          for (int j = 0; j < 7; j++) { V2 o = V2.FromAngle(j * MathX.Tau / 7f + t * 1.3f) * (15f + 3f * pull); EfFlame(at + o, 2f + f.z, 11f, (26f + 9f * WlH(j + i * 9) + 16f * pull) * a, WlHot.WithAlpha(0.85f * a), WlDeep.WithAlpha(0.8f * a), t, j + i * 3.1f); }
          if (pull > 0f) { Vector3 q = lamp, e = WlV(at, 26f + f.z); for (int j = 1; j <= 14; j++) { float u = j / 14f; Vector3 n = Vector3.Lerp(lamp, e, u) + new Vector3(0f, 7f * pull * Mathf.Sin(u * 15f - t * 30f + i) * Mathf.Sin(u * MathX.Pi), 14f * Mathf.Sin(u * MathX.Pi)); WlRay(q, n, 1.6f + 1.6f * pull, pull); q = n; } for (int j = 0; j < 4; j++) { float u = 1f - MathX.Fmod(t * 2.6f + j * 0.25f, 1f); WlMote(Vector3.Lerp(lamp, e, u) + new Vector3(0f, 0f, 14f * Mathf.Sin(u * MathX.Pi)), 3f, pull); } }  // their souls on the line
        }
        Func<float, Vector3> way = q => WlHauntAt(k, q, new V2(f.x, f.y), q < rip ? f.z : 0f); if (t < inT || t > rip) WlWake(way, t, t > rip ? 0.24f : 0.17f, t > rip ? 30f : 15f);
        float size = t < inT ? 1.1f : t < rip ? Mathf.Lerp(0.85f, 1.5f, WlS(t, 1.16f, 1.58f)) * (0.4f + 0.6f * WlS(t, inT + 0.02f, inT + 0.16f)) : Mathf.Lerp(1.9f, 1.1f, WlS(t, rip + 0.05f, 2.05f)); WlWisp(i, way(t), size, t);
        float g = t - rip; if (g > 0f) WlBurst(wlHome + WlThree[i], 46f, g, 31 + i * 7);
      }
      if (t > 1.16f && t < 1.9f) { float a = WlL(t, 1.16f, 1.3f) * (1f - WlL(t, 1.75f, 1.9f)); EfPuff(WlXY(lamp), lamp.z, 13f + 7f * WlS(t, 1.2f, 1.6f), WlHot.WithAlpha(0.5f * a)); WlGlow(WlXY(lamp), 74f, 0.45f * a); }
      WlPop(lamp, 20f, t - 1.84f);
    }

    // ---- Alt
    static V2 WlGiant(float t) => new V2(52f - 12f * WlS(t, 0.5f, 0.6f) + 250f * WlS(t, 0.6f, 1.06f), 0f);
    static float WlGulpAt(float x) { for (float q = 0.6f; q < 1.1f; q += 0.005f) if (WlGiant(q).X > x - 30f) return q; return 1.1f; }
    void WlGulp(float t) {
      const float boom = 1.36f, made = 0.4f; V2 g = wlHome + WlGiant(t), end = wlHome + WlGiant(boom);
      for (int i = 0; i < 3; i++) { int k = i; Func<float, Vector3> way = q => { if (q < made) { float u = WlS(q, 0.06f, made - 0.02f), a = 2.5f * q + k * MathX.Tau / 3f + 0.5f + 9f * u; return WlV(wlHome + new V2(52f * u, 0f) + V2.FromAngle(a) * (40f * (1f - 0.9f * u)), 17f + 40f * u); } float b = WlS(q, boom + 0.03f * k, 2f + 0.05f * k), o = 4f * b * (1f - b); V2 d = V2.FromAngle(k * MathX.Tau / 3f + 2.2f); return Vector3.Lerp(WlV(end, 40f), WlRing(k, q), b) + new Vector3(d.X * 64f * o, d.Y * 64f * o, 66f * o); }; if (t < made || t > boom) { WlWake(way, t, 0.16f, 15f); WlWisp(i, way(t), 1.1f, t); } }
      if (t >= made - 0.04f && t < boom) {
        float pop = WlL(t, made - 0.04f, made + 0.16f), spring = 1f + 0.35f * Mathf.Sin(pop * MathX.Pi) * (1f - pop) - (1f - pop) * (1f - pop) * 0.9f, full = 0f; foreach (var s in WlFoes) full += WlS(t, WlGulpAt(s.X), WlGulpAt(s.X) + 0.1f) * 0.25f; float swell = WlL(t, 1.06f, boom), shake = 4f * swell * Mathf.Sin(t * 75f);
        float size = (4.3f + 1.0f * full + 1.3f * swell * swell + 0.3f * full * Mathf.Sin(t * 27f)) * Mathf.Max(0.05f, spring), run = WlL(t, 0.58f, 0.66f) * (1f - WlL(t, 1.02f, 1.1f)); WlGlow(g, 40f + 12f * size, 0.5f);
        WlWisp(3, WlV(g + new V2(shake, 0f), 15f * size + (8f + 5f * Mathf.Sin(t * 9f)) * (1f - run) - 3f * size), size, t);
        if (swell > 0f) { EfBegin(end); EfDown(); Circle(end, 110f, WlMid.WithAlpha(0.14f), 48); Arc(end, 110f, 2.4f, WlHot.WithAlpha(0.9f), 56); Arc(end, 110f * (1f - swell), 2.4f, WlCore, 40); EfUp(); EfEnd(); for (int i = 0; i < 9; i++) { float u = MathX.Fmod(WlH(i) + t * 3f, 1f); Vector3 d = WlFace(WlH(i + 9) * MathX.Tau); Vector3 p = WlV(g, 48f) + d * (42f + 40f * u); EfStick(p, p + d * 12f, 3f * (1f - u), 0.5f, WlCore.WithAlpha(swell * (1f - u)), WlHot.WithAlpha(0f)); } }
      }
      WlPop(WlV(wlHome + new V2(52f, 0f), 46f), 46f, t - made);
      for (int i = 0; i < 16; i++) { float x = 60f + 15f * i, at = 0.6f; while (at < 1.1f && WlGiant(at).X < x) at += 0.005f; if (t < at) continue; float a = 1f - WlL(t, at + 0.35f, at + 0.8f); for (int s = -1; s <= 1; s += 2) WlFire(wlHome + new V2(x, s * (34f + 5f * WlH(i + 4))), 15f, 34f * WlE(t, at, at + 0.08f), a, t + i, i + s * 3); }  // what its skirts leave
      foreach (var s in WlFoes) WlPop(WlV(wlHome + s, 26f), 32f, t - WlGulpAt(s.X));
      WlBurst(end, 110f, t - boom, 41, 190f);
    }

    /// Which enemy each dart cuts (X), when (Y); one wisp a third of them.
    static readonly V2[] WlCuts = { new V2(0, 0.4f), new V2(1, 0.43f), new V2(2, 0.46f), new V2(2, 0.55f), new V2(3, 0.58f), new V2(1, 0.61f), new V2(1, 0.7f), new V2(0, 0.73f), new V2(3, 0.76f), new V2(3, 0.85f), new V2(2, 0.88f), new V2(0, 0.91f), new V2(0, 1.0f), new V2(1, 1.03f), new V2(2, 1.06f) };
    static Vector3 WlDart(int i, float t) {
      if (t < 0.24f) return WlRing(i, t); Vector3 a = WlRing(i, 0.24f); float t0 = 0.24f;
      for (int j = i; j < WlCuts.Length; j += 3) { V2 foe = WlFoes[(int)WlCuts[j].X], prev = WlXY(a) - wlHome, d = (foe - prev).Normalized(); Vector3 b = WlV(wlHome + foe + d * 34f, 20f + 6f * (j % 2)); float t1 = WlCuts[j].Y + 0.02f; if (t < t1) { float u = WlL(t, Mathf.Max(t0, t1 - 0.1f), t1); return Vector3.Lerp(a, b, u); } a = b; t0 = t1; }
      float h = WlS(t, t0 + 0.02f, 1.22f); return Vector3.Lerp(a, WlRing(i, t), h);
    }
    void WlOutDark(float t) { float dark = WlS(t, 0.2f, 0.26f) * (1f - WlL(t, 1.24f, 1.34f)); if (dark <= 0f) return; V2 c = wlHome; EfBegin(c); EfDown(); Circle(c, 1500f, new Rgba(0f, 0.01f, 0.05f, 0.86f * dark), 48); EfUp(); EfEnd(); }
    void WlOut(float t) {
      const float lit = 1.26f; WlOutDark(t); var v = SmBodyOf(Me).K.Now; Vector3 lamp = KtAt(v, Me.Disp, Me.Aim, HeroUnit(Me), KtV(v, KtHand) + KtWay(v[KtBlade], v[KtBlade + 1]) * 15f) - new Vector3(0f, 0f, 7f);
      if (t > 0.2f && t < 0.62f) for (int i = 0; i < 6; i++) { float u = WlL(t, 0.2f + 0.03f * i, 0.5f + 0.03f * i); if (u > 0f && u < 1f) EfPuff(WlXY(lamp) + new V2(5f * Mathf.Sin(i + u * 5f), 0f), lamp.z + 44f * u, 4f + 8f * u, new Rgba(0.6f, 0.68f, 0.75f, 0.5f * (1f - u))); }  // pinched out: smoke off the wick
      float gone = 1f - WlL(t, lit + 0.05f, lit + 0.3f), flash = WlL(t, lit - 0.02f, lit) * gone;
      for (int i = 0; i < 3; i++) { int k = i; Vector3 a = WlRing(i, 0.24f); for (int j = i; j < WlCuts.Length; j += 3) { float t1 = WlCuts[j].Y + 0.02f; Vector3 b = WlDart(k, t1); if (t > t1 - 0.1f && gone > 0f) { float u = WlL(t, t1 - 0.1f, t1), age = t - t1, still = Mathf.Lerp(1f, 0.3f, WlL(age, 0f, 0.16f)); Vector3 e = Vector3.Lerp(a, b, u); WlRay(a, e, (1.5f + 2.6f * (1f - WlL(age, 0f, 0.14f)) + 5f * flash) * gone, Mathf.Max(still, flash)); } a = b; } }  // every cut hangs in the dark till the light comes back
      for (int i = 0; i < 3; i++) { int k = i; WlWake(q => WlDart(k, q), t, 0.1f, 17f); WlWisp(i, WlDart(i, t), 1.15f, t); }
      foreach (var c in WlCuts) WlPop(WlV(wlHome + WlFoes[(int)c.X], 22f), 22f, t - c.Y);
      if (t > 0.3f && t < lit) foreach (var s in WlFoes) WlGlow(wlHome + s, 32f, 0.3f);
      float g = t - lit; WlBurst(wlHome, 90f, g, 51, 120f); if (g > 0f) { for (int k = 0; k < 4; k++) WlBurst(wlHome + WlFoes[k], 40f, g - 0.02f, 60 + k * 5); EfPuff(WlXY(lamp), lamp.z, 24f * (1f - WlL(g, 0f, 0.35f)), WlCore.WithAlpha(0.9f * (1f - WlL(g, 0f, 0.35f)))); }
    }

    void WlAway(float t) {
      const float land = 0.9f; var v = SmBodyOf(Me).K.Now; float up = v[KtUp] * HeroUnit(Me); V2 b = wlHome + WlBody(t), to = wlHome + new V2(285f, 0f);
      Func<int, float, Vector3> hold = (i, q) => { float h = 54f * WlS(q, 0.14f, 0.5f) * (1f - WlS(q, 0.68f, land)); V2 o = wlHome + WlBody(q); return i == 0 ? WlV(o + new V2(9f, 15f), 64f + h) : i == 1 ? WlV(o + new V2(9f, -18f), 64f + h) : WlV(o + new V2(-20f, 0f), 34f + h); };
      for (int i = 0; i < 3; i++) { int k = i; Func<float, Vector3> way = q => { float on = WlS(q, 0.06f, 0.22f), off = WlS(q, land - 0.02f, land + 0.5f); return Vector3.Lerp(Vector3.Lerp(WlRing(k, q), hold(k, q), on), WlRing(k, q), off); }; WlWake(way, t, 0.24f, 20f); WlWisp(i, way(t), 1.1f + 0.35f * WlS(t, 0.1f, 0.24f) * (1f - WlS(t, 1f, 1.3f)), t); }
      for (int i = 0; i < 17; i++) { float x = 10f + 15.5f * i, at = 0.26f; while (at < land && WlBody(at).X < x) at += 0.005f; at += 0.05f; if (t < at) continue; float a = WlE(t, at, at + 0.1f) * (1f - WlL(t, 1.8f, 2.1f)); V2 p = wlHome + new V2(x, 5f * Mathf.Sin(i * 2.4f)); EfBegin(p); EfDown(); FanGradient(p, 25f, WlMid.WithAlpha(0.5f * a), WlDeep.WithAlpha(0f), 20); EfUp(); EfEnd(); WlFire(p + new V2(0f, -8f), 17f, 34f * a, a, t + i * 0.7f, i); WlFire(p + new V2(6f, 9f), 15f, 27f * a, a, t + i * 1.1f, i + 40); if (t < at + 0.02f) WlMote(WlV(p, 30f), 3f, 1f); }
      if (t > 0.28f && t < land) { for (int i = 0; i < 7; i++) { float u = MathX.Fmod(WlH(i) + t * 3.4f, 1f); V2 p = b + new V2(-22f * WlH(i + 5), 16f * (WlH(i + 9) - 0.5f)); EfFlame(p, Mathf.Max(1f, (up + 14f) * (1f - u)), 9f, 20f, WlHot.WithAlpha(1f - u), WlDeep.WithAlpha(1f - u), t, i); } EfBegin(to); EfDown(); Circle(to, 90f, WlMid.WithAlpha(0.14f), 44); Arc(to, 90f, 2.2f, WlHot.WithAlpha(0.9f), 48); EfUp(); EfEnd(); }
      foreach (var h in new[] { new V2(0f, 0.5f), new V2(1f, 0.63f) }) WlPop(WlV(wlHome + WlFoes[(int)h.X], 22f), 24f, t - h.Y); WlBurst(to, 90f, t - land, 71, 130f);
    }

    void WlCage(float t) {
      const float fall = 0.64f, blow = 1.5f; V2 c = wlHome + new V2(222f, 0f); var v = SmBodyOf(Me).K.Now; Vector3 tip = KtAt(v, Me.Disp, Me.Aim, HeroUnit(Me), KtV(v, KtHand) + KtWay(v[KtBlade], v[KtBlade + 1]) * 15f);
      const float big = 14.5f, flat = 0.56f, high = 14.9f * big * flat; float trapped = WlL(t, fall, fall + 0.1f) * (1f - WlL(t, blow, blow + 0.06f));
      if (t > 0.3f && t < fall) { float k = WlL(t, 0.3f, fall); EfBegin(c); EfDown(); Circle(c, 78f, new Rgba(0f, 0.03f, 0.1f, 0.5f * k), 44); Arc(c, 78f, 2.4f, WlHot.WithAlpha(0.9f), 52); EfUp(); EfEnd(); }
      if (trapped > 0f) {
        float fill = WlS(t, 0.7f, 1.45f); EfBegin(c); EfDown(); FanGradient(c, 76f, WlHot.WithAlpha((0.35f + 0.4f * fill) * trapped), WlDeep.WithAlpha(0.3f * trapped), 40); EfUp(); EfEnd();
        for (int i = 0; i < 16; i++) { V2 p = c + V2.FromAngle(i * 2.4f) * (62f * Mathf.Sqrt((i + 0.5f) / 16f)); WlFire(p, 19f, (26f + 44f * fill) * (0.7f + 0.5f * WlH(i)), trapped * WlL(t, 0.7f, 0.85f), t + i * 0.4f, i); } EfPuff(c, 46f, 56f, WlMid.WithAlpha((0.12f + 0.3f * fill) * trapped));
      }
      for (int i = 0; i < 3; i++) { int k = i; Func<float, Vector3> way = q => { float a = 10f * (q - fall) + k * MathX.Tau / 3f; Vector3 w = WlV(c + V2.FromAngle(a) * 46f, 34f + 14f * Mathf.Sin(a * 0.7f + k)); float on = WlS(q, 0.5f + 0.03f * k, 0.78f + 0.03f * k), off = WlS(q, blow + 0.04f * k, 2.1f + 0.04f * k); Vector3 r = Vector3.Lerp(WlRing(k, q), w, on) + new Vector3(0f, 0f, 44f * Mathf.Sin(MathX.Pi * on)); return Vector3.Lerp(r, WlRing(k, q), off) + new Vector3(0f, 0f, 60f * Mathf.Sin(MathX.Pi * off)); }; WlWake(way, t, 0.16f, 17f); WlWisp(i, way(t), 1.2f, t); }
      if (WlOff) {
        float fly = WlE(t, 0.2f, 0.46f), down = WlL(t, 0.46f, fall); down *= down; float back = WlS(t, blow, 1.9f), rattle = trapped * (1.2f + 2.4f * WlL(t, 1f, blow));
        Vector3 top; float size, f; if (t < fall) { top = Vector3.Lerp(tip, WlV(c, 200f), fly); top.z = Mathf.Lerp(top.z + 20f * Mathf.Sin(MathX.Pi * fly), high, down); size = Mathf.Lerp(1.2f, 6f, fly) + (big - 6f) * WlS(t, 0.44f, 0.6f); f = Mathf.Lerp(1f, flat, down); }
        else { float sq = 1f - 0.16f * Mathf.Sin(MathX.Pi * WlL(t, fall, fall + 0.16f)); top = Vector3.Lerp(WlV(c, high * sq), tip, back); top.z += 70f * Mathf.Sin(MathX.Pi * back); size = Mathf.Lerp(big, 1.2f, WlE(t, blow, 1.78f)); f = Mathf.Lerp(flat * sq, 1f, back); }
        Vector3 lean = new Vector3(0.02f * rattle * Mathf.Sin(t * 41f), 0.02f * rattle * Mathf.Cos(t * 37f), 1f); V2 at = WlXY(top); WlLamp(1, at, top, lean, size, t < fall ? 6f * (1f - fly) : back * 9f, t < 0.5f || back > 0.4f ? 1.3f : 0f, f); if (t < fall || back > 0f) WlGlow(at, 40f + 5f * size, 0.4f);
      }
      float l = t - fall; if (l > 0f && l < 0.5f) { float k = l / 0.5f; EfWave(c, 76f + 60f * WlE(k, 0f, 1f), 34f * (1f - k), WlHot.WithAlpha(0.85f * (1f - k)), 48); for (int i = 0; i < 16; i++) { V2 d = V2.FromAngle(i * MathX.Tau / 16f); EfPuff(c + d * (80f + 46f * WlE(k, 0f, 1f)), 7f + 10f * k, 13f * (1f - 0.4f * k), new Rgba(0.6f, 0.68f, 0.78f, 0.5f * (1f - k))); } }
      WlBurst(c, 115f, t - blow, 81, 210f);
    }

    void DrawWispMock(float t0) {
      wlNow = Time.time; if (wlLook == null) return; float t = wlT; if (wlLook == "today" || wlLook == "today-alt") return;
      switch (wlLook) { case "lights": WlLights(t); break; case "lamp": WlLampSwing(t); break; case "haunt": WlHaunt(t); break; case "gulp": WlGulp(t); break; case "out": WlOut(t); break; case "away": WlAway(t); break; case "cage": WlCage(t); break; }
    }
  }
}
static partial class Shot {
  static bool WispClip(string name, Action frame) {
    var env = Environment.GetEnvironmentVariable("WISPMOCK"); if (env == null) return false; NetPeer.PeerTimeout = 1e9;
    var q = env.Split(','); string look = q[0]; bool today = look.StartsWith("today"); int every = q.Length > 1 ? int.Parse(q[1]) : 1, n = 0; var inv = System.Globalization.CultureInfo.InvariantCulture; const BindingFlags inst = BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance; var g = host.Game; g.Bot = false;
    g.Enemies.Clear(); g.Bullets.Clear(); g.Zones.Clear(); g.Orbs.Clear(); g.Coins.Clear(); g.Loots.Clear(); g.Patches.Clear(); g.Props.Clear(); g.Minions.Clear(); g.Effects.Clear(); g.RoomsUp = false; g.Layout = LayoutId.Open; g.LayoutAge = 5f;
    V2 home = new V2(640f, 460f); foreach (var p in g.Players.Values) { p.Stats = new Stats(); p.AegisT = 0f; foreach (var sl in p.Slots) sl.Id = AbilityId.None; if (p != me) p.Pos = p.Disp = new V2(150f, 820f); }
    me.Kit = Kit.Summoner; me.Role = Role.Dps; me.Def = Defs.Get(Role.Dps); me.Weapon = Defs.WeaponOf(WeaponId.WispLantern); me.MaxHp = me.Hp = me.Def.Hp; me.Pos = me.Disp = home; me.Aim = 0f;
    ArenaApp.wlLook = today ? null : look; ArenaApp.wlHome = home; if (!ArenaApp.WlSplit()) { Console.Error.WriteLine("no lantern model"); Environment.Exit(1); }
    var spots = ArenaApp.WlFoes; if (look == "today-alt") spots = new[] { new V2(120f, -62f), new V2(150f, 40f), new V2(-90f, -30f), new V2(70f, 80f), new V2(200f, -10f) }; var foes = new List<Enemy>(); var spawn = typeof(Game).GetMethod("SpawnEnemyAt", inst);
    foreach (var s in spots) { var e = (Enemy)spawn.Invoke(g, new object[] { EnemyType.Grunt, home + s, 0f, 0, false }); e.SpawnT = 0f; e.Spawning = false; e.Pos = e.Disp = home + s; e.Ang = MathX.Pi; e.Hp = e.MaxHp = 1e6f; foes.Add(e); }
    var set = new Action<string, object>((k, v) => typeof(ArenaApp).GetField(k, f2).SetValue(app, v)); V2 cam = home + (today ? look == "today" ? new V2(150f, -16f) : new V2(70f, -6f) : ArenaApp.WlLookAt); Input.mousePosition = new Vector3(-400f, 360f, 0f); float zoom = float.Parse(Environment.GetEnvironmentVariable("WISPZOOM") ?? (today ? look == "today" ? "2.9" : "1.7" : ArenaApp.WlZoom.ToString(inv)), inv);
    var stops = today ? new float[0] : ArenaApp.WlStops; Func<float, float> script = real => { float t = real; for (int i = 0; i < stops.Length; i += 2) if (t > stops[i]) t = Mathf.Max(stops[i], t - stops[i + 1]); return t; }; float len = today ? 2.2f : ArenaApp.WlEnd; for (int i = 1; i < stops.Length; i += 2) len += stops[i]; var steps = new List<string>(); float was = 0f;
    for (int i = -60; i < len * 60f; i++) {
      float real = Mathf.Max(0f, i / 60f), t = script(real), dt = i <= 0 ? 1f / 60f : Mathf.Max(0f, t - was); was = t; ArenaApp.wlT = t; g.State = MatchState.Fighting; me.Flash = 0f; me.Hp = me.MaxHp;
      if (today) {  // the game's own, played by the game
        foreach (var o in g.Players.Values) if (o != me) { o.Downed = true; o.Pos = o.Disp = new V2(60f, 880f); }
        bool fire = look == "today" && i >= 6 && i < 110; HostInput = () => new PlayerInput { AimAt = me.Pos + new V2(235f, 0f), Fire = fire }; if (look == "today-alt" && i == 20) { me.LockUpReadyAt = 0; typeof(Game).GetMethod("HostLockUp", inst).Invoke(g, new object[] { me, me.Pos + new V2(150f, 0f) }); }
        foreach (var id in g.Enemies.Keys.ToList()) if (!foes.Contains(g.Enemies[id])) g.Enemies.Remove(id); foreach (var e in foes) { e.FireT = 99f; e.Hp = e.MaxHp; } g.Orbs.Clear(); g.Coins.Clear(); g.Loots.Clear();
        me.InvulnT = 9f; me.Pos = me.Disp = home; Step(host); me.Pos = me.Disp = home; me.InvulnT = 0f; for (int k = 0; k < foes.Count; k++) { foes[k].Pos = foes[k].Disp = home + spots[k]; foes[k].Ang = MathX.Pi; }
      } else {
        g.Effects.Clear(); g.Minions.Clear(); me.InvulnT = 0f; me.Pos = me.Disp = home + ArenaApp.WlBody(t); me.Aim = 0f; me.AimAt = me.Pos + new V2(220f, 0f);
        for (int k = 0; k < foes.Count; k++) { var e = foes[k]; bool fl, st; Vector3 at = ArenaApp.WlFoe(k, t, out fl, out st); e.Pos = e.Disp = home + new V2(at.x, at.y); e.Ang = MathX.Pi; e.StunT = st ? 0.3f : 0f; e.FireT = 99f; e.AirFrom = 0f; e.AirMax = 0.96f; e.AirT = at.z <= 0.3f ? 0f : 0.96f * (1f - Mathf.Asin(Mathf.Clamp01(at.z / 60.8f)) / MathX.Pi); e.Flash = fl ? 0.1f : 0f; }
      }
      Time.time += dt; Time.unscaledTime += dt; Time.deltaTime = Time.unscaledDeltaTime = dt; Time.frameCount++;
      V2 shake = V2.Zero; var sh = today ? new float[0] : ArenaApp.WlShakes; for (int k = 0; k < sh.Length; k += 2) { float a = t - sh[k]; if (a >= 0f && a < 0.25f) shake += V2.FromAngle(real * 95f + k) * (sh[k + 1] * (1f - a / 0.25f) * 0.6f); }
      set("camZoom", zoom); set("camFocus", (Environment.GetEnvironmentVariable("WISPBODY") == "1" ? me.Pos + new V2(6f, -10f) : cam) + shake); set("tdLean", V2.Zero); set("aimLine", false); set("trauma", 0f);
      if (i >= 0 && i % every == 0) { GpuRecord(name + "-" + n++.ToString("000"), true, frame); steps.Add(Environment.GetEnvironmentVariable("WISPLABEL") == "1" ? t.ToString("0.00", inv) : ""); } else { Graphics.Card = (m, x, y, z) => { }; frame(); Graphics.Card = null; }
      GL.Tris.Clear(); GUI.Log.Clear();
    }
    File.WriteAllLines(name + ".steps", steps); Console.Error.WriteLine("{0} frames", n); Environment.Exit(0); return true;
  }
}
