using System; using System.Collections.Generic; using System.IO; using System.Linq; using System.Reflection; using Arena; using UnityEngine;
// IMPMOCK=<look>[,<every>] (GPU=1 VIEW=3d; impmock.sh runs it): the Imp Caller's rework acted out by the real figure, imps and enemies in the real arena, with the game's 3D draw code
// (Docs/ImpCallerRework.md says what each look is). A mockup: no rules are played. Today: now, nowalt. Fire: kick, cling, tower. Alt: pit, swap, ring, brute.
// The game has none of it: impmock.sh compiles copies of WorldRenderer.cs and SummonerMoves.cs that call DrawImpMock and IcPlay. The small helpers (Ro..., Mm...) are ShotOrbMock.cs's and ShotMeteorMock.cs's.
namespace Arena {
  public partial class ArenaApp {
    public static string icLook; public static float icT; public static V2 icHome; static KtClip icClip;
    static readonly Rgba IcHot = new Rgba(1f, 0.85f, 0.45f), IcRed = new Rgba(1f, 0.35f, 0.2f), IcDeep = new Rgba(0.45f, 0.04f, 0.05f), IcPink = new Rgba(0.95f, 0.3f, 0.5f), IcBlack = new Rgba(0.05f, 0.015f, 0.025f);

    // ---- what the body does (SummonerMoves.cs's language: h the staff's hand, b the way it points, l the free hand)
    static readonly Dictionary<string, string> IcClips = new Dictionary<string, string> {
      ["kick"] = "h 0 13 12 25,.13 2 18 30,.26 -6 20 32,.44 4 17 28,.6 10 14 26,.74 12 14 24,1 6 17 24,1.1 2 18 26,1.28 14 9 16,1.44 2 10 50,1.56 -5 9 57,1.65 23 6 40,1.73 21 7 13,2.1 19 8 14,2.5 13 12 25|b 0 -10 38,.13 30 60,.26 70 40,.44 30 50,.74 0 30,1.1 50 30,1.28 0 10,1.44 -6 96,1.56 0 130,1.65 0 10,1.73 0 -28,2.1 0 -24,2.5 -10 38"
        + "|l 0 12 -11 27,.13 16 -13 34,.26 2 -18 34,.44 12 -13 28,.58 -6 -15 14,.68 -2 -14 40,.74 8 -12 54,.8 13 -2 55,.86 4 6 54,.92 -4 -6 54,.97 -4 -14 50,1.04 24 -6 40,1.14 20 2 30,1.28 15 -9 14,1.44 2 -10 50,1.56 -5 -9 57,1.65 23 -5 40,1.73 21 -6 13,2.1 19 -7 14,2.5 12 -11 27"
        + "|n 0 10,.13 16,.26 -14,.44 -4,.58 20,.74 -4,.97 -8,1.04 26,1.14 20,1.28 26,1.44 -12,1.56 -24,1.65 30,1.73 44,2.1 36,2.5 10|w 0 4,.13 -16,.26 22,.44 8,.58 -30,.97 -36,1.04 30,1.14 32,1.28 0,2.5 4|c 0 2.5,.13 5,.26 1,.58 8,.74 1,1.04 6,1.28 11,1.44 0,1.56 -1,1.73 12,2.1 10,2.5 2.5|u 1.38 0,1.52 20,1.6 20,1.73 0"
        + "|R 0 -4 7 0,.13 -13 7 5,.2 2 6 2,.26 17 4 13,.38 16 4 12,.52 2 7 0,.97 -5 8 0,1.04 -9 8 0,1.28 -3 8 0,1.56 -8 7 4,1.73 8 9 0,2.1 8 9 0,2.5 -4 7 0|L 0 5 -7 0,.13 4 -4 0,.38 2 -4 0,.97 -4 -7 0,1.04 11 -7 0,1.28 5 -8 0,1.56 -3 -7 4,1.73 -8 -8 0,2.1 -8 -8 0,2.5 5 -7 0|e 0 .2,1.5 1,1.73 1,2 0|E .7 0,.8 .9,1.06 1,1.2 0,1.44 1,1.8 0",
      ["cling"] = "h 0 13 12 25,.5 11 14 28,1.5 11 14 27,1.68 9 15 22,2.3 12 13 25|b 0 -10 38,.5 10 50,1.68 20 30,2.3 -10 38|l 0 12 -11 27,.05 -5 -16 34,.13 23 -5 39,.22 14 -10 30,.3 -5 -17 35,.38 24 -4 39,.47 14 -10 30,.55 -5 -17 35,.63 24 -6 40,.72 14 -10 30,.8 -6 -17 36,.89 24 -3 42,1.02 13 -11 28,1.5 13 -11 30,1.66 12 -10 50,1.76 13 -9 53,1.82 11 -10 50,2.1 11 -10 48,2.4 12 -11 27"
        + "|n 0 10,.05 2,.13 22,.22 8,.3 2,.38 22,.47 8,.55 2,.63 22,.72 8,.8 0,.89 26,1.1 8,1.66 0,1.76 10,1.84 -10,2.1 -12,2.4 10|w 0 4,.05 -26,.13 24,.22 0,.3 -28,.38 24,.47 0,.55 -28,.63 24,.72 0,.8 -32,.89 28,1.1 0,1.66 -8,1.76 6,2.4 4|c 0 2.5,.13 5,.22 3,.38 5,.47 3,.63 5,.72 3,.89 7,1.1 2,1.7 1,1.78 4,1.9 1,2.4 2.5"
        + "|s 0 0,1.84 0,1.94 4,2.04 -4,2.14 4,2.24 0|R 0 -4 7,.89 -7 8,2.4 -4 7|L 0 5 -7,.13 8 -7,.3 5 -7,.38 8 -7,.55 5 -7,.63 8 -7,.8 4 -7,.89 11 -7,1.1 5 -7|B 1.7 0 0,1.9 0 14,2.1 0 14,2.3 0 0|E 0 .2,.1 1,.9 1,1.1 0,1.6 0,1.74 1,1.84 1,2.1 0",
      ["tower"] = "h 0 13 12 25,.12 17 12 20,.24 15 13 30,.34 16 13 27,.44 14 14 37,.54 15 14 34,.64 12 14 44,.74 13 14 41,.84 10 14 51,.94 11 14 48,1.04 8 13 57,1.18 8 13 55,1.27 -4 15 30,1.36 25 7 33,1.55 24 7 32,1.72 16 12 30,2.3 13 12 25|b 0 -10 38,1.04 -10 80,1.18 -10 78,1.27 30 60,1.36 10 74,1.72 -6 46,2.3 -10 38"
        + "|l 0 12 -11 27,.12 17 -12 20,.24 15 -13 30,.34 16 -13 27,.44 14 -14 37,.54 15 -14 34,.64 12 -14 44,.74 13 -14 41,.84 10 -14 51,.94 11 -14 48,1.04 8 -13 57,1.18 8 -13 55,1.27 -4 -15 30,1.36 26 -6 31,1.55 25 -6 31,1.72 8 -18 26,2.3 12 -11 27"
        + "|n 0 10,.24 2,1.04 -14,1.18 -12,1.27 -6,1.36 36,1.55 32,1.76 -10,2 -10,2.3 10|c 0 2.5,.12 6,.24 1,.34 4,.44 1,.54 4,.64 1,.74 4,.84 1,.94 3,1.04 -1,1.27 5,1.36 8,1.55 7,1.76 0,2.3 2.5|B 0 0 0,.3 0 6,1.04 0 26,1.18 0 26,1.36 0 0|u 1.02 0,1.08 2,1.2 0"
        + "|R 0 -4 7,1.27 -9 8,1.36 -12 8,1.55 -12 8,1.9 -4 7|L 0 5 -7,1.27 2 -7,1.36 14 -7,1.55 14 -7,1.9 5 -7|e 0 .2,1.04 1,1.5 .6,1.8 0|E 0 .2,1.04 1,1.5 .6,1.8 0",
      ["pit"] = "h 0 13 12 30,.1 14 8 50,.2 18 4 20,1.38 18 4 20,1.5 16 9 26,1.9 13 12 25|b 0 -10 50,.1 0 86,1.38 0 82,1.5 0 66,1.9 -10 38|l 0 12 -11 27,.1 13 -8 44,.2 15 -7 23,.42 14 -8 24,.58 25 -9 36,.74 26 -9 37,.9 17 -11 31,1 19 -11 32,1.14 13 -12 29,1.24 14 -12 30,1.34 10 -14 27,1.44 7 -14 56,1.5 8 -14 56,1.57 18 -7 12,1.85 17 -8 13,2.3 12 -11 27"
        + "|n 0 6,.1 -12,.2 30,.42 24,.58 18,.74 16,1.14 0,1.34 -4,1.48 -14,1.57 40,1.85 34,2.3 10|c 0 2,.1 -1,.2 10,.42 7,.74 4,1.34 8,1.48 0,1.57 12,1.85 10,2.3 2.5|w 0 4,.58 18,.74 16,1.34 -14,1.48 -18,1.57 16,2.3 4|u .04 0,.1 6,.2 0|R 0 -4 7,.2 -8 8,1.57 -9 9,2.3 -4 7|L 0 5 -7,.2 8 -8,1.57 10 -8,2.3 5 -7"
        + "|e .1 0,.2 1,1.4 .8,1.6 0|E .5 0,.6 1,1.57 1,1.9 0",
      ["swap"] = "h 0 13 12 25,.14 23 8 36,.24 14 -5 31,.33 14 -7 32,.37 13 14 20,.5 12 15 20,.72 6 21 36,.86 -2 24 42,.97 9 4 24,1.3 9 4 23,1.6 13 12 25|b 0 -10 38,.14 -4 20,.24 -60 60,.33 -70 64,.37 30 40,.72 60 30,.86 80 50,.97 -70 10,1.3 -70 8,1.6 -10 38|l 0 12 -11 27,.24 14 5 29,.33 14 7 28,.37 12 -16 10,.5 12 -16 9,.72 6 -20 34,.97 -4 -20 40,1.3 -4 -20 42,1.6 12 -11 27"
        + "|n 0 10,.14 16,.24 24,.33 32,.37 30,.5 24,.72 0,.86 -6,.97 40,1.3 44,1.6 10|c 0 2.5,.24 7,.33 11,.37 12,.5 9,.72 1,.97 4,1.3 5,1.6 2.5|R 0 -4 7,.37 -9 8,.72 -4 7,.97 -11 5,1.3 -11 5,1.6 -4 7|L 0 5 -7,.37 8 -9,.72 5 -7,.97 7 -4,1.3 7 -4,1.6 5 -7|B 0 0 0,.33 0 -16,.5 0 0,.97 0 -12,1.3 0 -12,1.6 0 0|e 0 .2,.3 1,.5 .6,.7 0|E 0 .2,.3 1,.5 .6,.7 0",
      ["ring"] = "h 0 13 12 25,.1 9 15 34,.24 4 10 54,1.56 4 10 55,1.66 10 -6 38,1.74 5 25 40,2 4 25 38,2.4 13 12 25|b 0 -10 38,.24 0 88,1.56 0 88,1.66 -60 60,1.74 76 30,2 76 26,2.4 -10 38|l 0 12 -11 27,.1 12 -14 20,.24 4 -20 30,.7 -2 -20 30,1.1 4 -20 33,1.56 2 -20 30,1.66 12 6 36,1.74 5 -25 40,2 4 -25 38,2.4 12 -11 27"
        + "|n 0 10,.24 -4,1.56 -6,1.66 22,1.74 -18,2 -14,2.4 10|c 0 2.5,.1 6,.24 1,1.56 2,1.66 9,1.74 0,2.4 2.5|s .3 0,.6 3,.9 -3,1.2 3,1.5 0|u 1.66 0,1.76 7,1.92 0|B .1 0 0,.24 0 12,1.56 0 12,1.74 0 18,2.2 0 0|R 0 -4 7,1.74 -3 11,2 -3 11,2.4 -4 7|L 0 5 -7,1.74 3 -11,2 3 -11,2.4 5 -7|e 0 .2,.24 1,1.8 1,2.1 0|E 1.5 0,1.7 1,2 0",
      ["brute"] = "h 0 13 12 25,.1 14 -5 31,.24 14 -7 30,.42 5 20 50,.66 5 20 52,.8 2 18 42,.92 25 5 36,1.2 24 5 34,1.4 16 20 30,1.54 20 -8 28,1.72 18 -8 28,1.86 14 20 32,2.1 13 16 30,2.5 13 12 25|b 0 -10 38,.24 -70 60,.42 50 70,.66 50 74,.8 20 80,.92 -4 4,1.2 -4 2,1.4 70 20,1.54 -50 10,1.72 -60 16,1.86 60 20,2.5 -10 38"
        + "|l 0 12 -11 27,.1 14 5 29,.24 14 7 27,.42 5 -20 50,.66 5 -20 52,.92 -4 -16 24,1.2 -2 -16 24,1.54 2 -18 28,1.86 6 -18 24,2.1 14 -13 30,2.3 20 -8 32,2.5 12 -11 27|n 0 10,.24 30,.42 -16,.66 -18,.8 -8,.92 24,1.2 20,1.54 18,1.86 14,2.5 10|c 0 2.5,.24 11,.42 0,.66 -1,.92 6,1.2 5,1.54 6,1.86 5,2.5 2.5|w 0 4,.66 0,.92 -18,1.2 -16,1.4 24,1.54 -28,1.72 -28,1.86 26,2.1 20,2.5 4"
        + "|u .3 0,.44 5,.58 0|B 0 0 0,.24 0 -18,.42 0 22,.66 0 24,.92 0 0|R 0 -4 7,.42 -3 10,.92 -9 8,1.86 -6 9,2.5 -4 7|L 0 5 -7,.42 3 -10,.92 11 -7,1.86 8 -8,2.5 5 -7|e 0 .3,.2 1,1 1,1.3 .4,2.2 0|E 0 .3,.2 1,.7 1,.9 0" };

    /// SummonerMoves.cs, after SmFidget: this look's move, at its own time (now: the game's own, by its own charge).
    void IcPlay(Player p, SmBody b, SmKit kit, float now) {
      if (icLook == null || icLook == "now" || p.Id != game.MyId) return;
      if (icT <= 0f) { Array.Copy(b.K.Now, b.K.From, KtN); b.Move = SmMove.None; b.Clip = null; b.ActedAt = now; return; }
      if (icClip == null && icLook != "nowalt") icClip = new KtClip(IcClips[icLook]);
      float from = icLook == "nowalt" ? 0.35f : 0f; if (icT < from) return; b.Clip = icLook == "nowalt" ? kit.AltC : icClip; b.Move = SmMove.Alt; b.Pace = 1f; b.At = now - (icT - from); b.ActedAt = now;
    }

    // ---- when and where
    public static float IcEnd => icLook == "now" ? 3.4f : icLook == "nowalt" ? 1.5f : icLook == "kick" ? 2.75f : icLook == "cling" ? 2.75f : icLook == "tower" ? 2.55f : icLook == "pit" ? 2.5f : icLook == "swap" ? 1.9f : icLook == "ring" ? 2.65f : 2.95f;
    public static readonly Dictionary<string, float[]> IcStops = new Dictionary<string, float[]> { ["now"] = new float[0], ["nowalt"] = new float[0], ["kick"] = new[] { 0.26f, 0.03f, 0.46f, 0.03f, 1.24f, 0.03f, 1.78f, 0.08f }, ["cling"] = new[] { 1.86f, 0.03f, 2.08f, 0.06f }, ["tower"] = new[] { 1.36f, 0.04f, 1.74f, 0.03f, 1.95f, 0.05f }, ["pit"] = new[] { 0.2f, 0.04f, 1.57f, 0.09f }, ["swap"] = new[] { 0.35f, 0.05f, 0.94f, 0.07f }, ["ring"] = new[] { 1.74f, 0.05f }, ["brute"] = new[] { 1.1f, 0.08f, 1.5f, 0.04f, 1.84f, 0.04f } };
    public static readonly Dictionary<string, float[]> IcShakes = new Dictionary<string, float[]> { ["now"] = new[] { 1.05f, 2f, 2.93f, 5f }, ["nowalt"] = new[] { 0.35f, 5f }, ["kick"] = new[] { 0.26f, 3f, 0.46f, 2f, 0.6f, 4f, 1.24f, 4f, 1.78f, 11f }, ["cling"] = new[] { 1.76f, 1.5f, 1.86f, 4f, 1.96f, 4f, 2.08f, 8f }, ["tower"] = new[] { 1.36f, 3f, 1.74f, 4f, 1.79f, 4f, 1.84f, 5f, 1.89f, 5f, 1.95f, 9f }, ["pit"] = new[] { 0.2f, 5f, 1.57f, 13f }, ["swap"] = new[] { 0.35f, 4f, 0.94f, 10f }, ["ring"] = new[] { 1.74f, 4f, 1.98f, 7f }, ["brute"] = new[] { 0.46f, 5f, 1.1f, 13f, 1.5f, 6f, 1.84f, 6f } };
    public static readonly Dictionary<string, V2> IcLookAt = new Dictionary<string, V2> { ["now"] = new V2(110f, -8f), ["nowalt"] = new V2(30f, -8f), ["kick"] = new V2(135f, -18f), ["cling"] = new V2(135f, -12f), ["tower"] = new V2(160f, -30f), ["pit"] = new V2(135f, -14f), ["swap"] = new V2(115f, -10f), ["ring"] = new V2(20f, -8f), ["brute"] = new V2(165f, -30f) };
    public static readonly Dictionary<string, float> IcZoom = new Dictionary<string, float> { ["now"] = 2.6f, ["nowalt"] = 2.8f, ["kick"] = 2.7f, ["cling"] = 2.8f, ["tower"] = 2.35f, ["pit"] = 2.5f, ["swap"] = 2.55f, ["ring"] = 2.4f, ["brute"] = 2.25f };
    public static readonly Dictionary<string, V2[]> IcFoes = new Dictionary<string, V2[]> {
      ["now"] = new[] { new V2(165f, -35f), new V2(240f, 22f), new V2(200f, 62f), new V2(276f, -34f) }, ["nowalt"] = new[] { new V2(84f, -44f), new V2(96f, 30f), new V2(-20f, 82f), new V2(-74f, -46f) },
      ["kick"] = new[] { new V2(165f, -34f), new V2(238f, 34f), new V2(282f, -40f), new V2(206f, 4f) }, ["cling"] = new[] { new V2(160f, -38f), new V2(222f, 40f), new V2(278f, -30f) },
      ["tower"] = new[] { new V2(112f, -18f), new V2(178f, 20f), new V2(236f, -16f), new V2(300f, 18f), new V2(334f, -20f) }, ["pit"] = new[] { new V2(122f, -74f), new V2(322f, -58f), new V2(322f, 48f), new V2(160f, 80f), new V2(232f, -100f) },
      ["swap"] = new[] { new V2(104f, -56f), new V2(112f, 44f), new V2(-88f, -40f), new V2(-70f, 54f) }, ["ring"] = new[] { new V2(150f, -62f), new V2(152f, 58f), new V2(-112f, -60f), new V2(-120f, 52f), new V2(4f, 108f) },
      ["brute"] = new[] { new V2(188f, -52f), new V2(252f, 6f), new V2(196f, 52f), new V2(306f, -48f), new V2(296f, 56f) } };
    static readonly V2 IcPit = new V2(218f, -4f), IcTo = new V2(232f, 0f), IcKickAt = new V2(236f, 0f), IcSlam = new V2(212f, 0f);
    /// The body's own way.
    public static V2 IcBody(float t) => icLook == "swap" ? (t >= 0.35f ? IcTo : V2.Zero) : icLook == "kick" ? new V2(14f * RoS(t, 1.4f, 1.7f), 0f) : icLook == "tower" ? new V2(8f * RoS(t, 1.28f, 1.38f), 0f) : V2.Zero;
    public static float IcAim(float t) => icLook == "swap" && t >= 0.35f ? MathX.Pi + 0.25f * (1f - RoS(t, 0.5f, 0.7f)) : 0f;

    static readonly float[] IcLatch = { 0.38f, 0.63f, 0.88f, 1.16f }, IcOff = { 0.13f, 0.38f, 0.63f, 0.89f }, IcPops = { 2.08f, 1.86f, 1.96f }; static readonly int[] IcRides = { 0, 1, 2, 0 };
    static readonly float[] IcGrab = { 0.78f, 0.82f, 0.86f, 0.9f, 0.94f };
    static float IcSpin(float t) { float u = Mathf.Max(0f, t - 0.25f); return 1.1f + 2.2f * u + 3.1f * u * u; }
    const float IcRingR = 44f;
    static float IcLand(int k) => 1.74f + 0.0525f * k;  // the tower's blasts, near to far
    static V2 IcFrom(V2 a, V2 b) { var d = a - b; return d.Length < 1f ? new V2(1f, 0f) : d.Normalized(); }

    /// Where foe k is (z: off the floor), which way it looks, and what of it is lit.
    public static Vector3 IcFoe(int k, float t, out bool flash, out bool stun, out float ang) {
      V2 s = IcFoes[icLook][k]; var p = new Vector3(s.X, s.Y, 0f); float fl = 99f; stun = false; ang = MathX.Pi; Action<float> hit = at => { if (t >= at) fl = Mathf.Min(fl, t - at); };
      switch (icLook) {
        case "now": if (k == 0) { hit(1.05f); } if (k > 0) hit(2.93f); break;
        case "nowalt": ang = (s * -1f).Angle; hit(0.35f); { V2 d = s.Normalized() * (80f * RoOut(t, 0.35f, 0.7f)); p.x += d.X; p.y += d.Y; } break;
        case "kick":
          if (k == 0) { hit(0.46f); p = RoFly(p, new V2(16f, -12f), t, 0.46f, 16f, 0.4f); } if (k == 1) { hit(0.6f); p = RoFly(p, new V2(14f, 10f), t, 0.6f, 30f, 0.5f); } if (k == 2) { hit(1.24f); p = RoFly(p, new V2(-26f, 14f), t, 1.24f, 34f, 0.45f); }
          hit(1.78f); stun = t > 1.78f; p = RoFly(p, IcFrom(s, IcKickAt) * 54f, t, 1.78f, 62f, 0.65f); break;
        case "cling": {
          float on = IcLatch[k], off = IcPops[k], a = (t - on) * (5.5f + k) + k; if (t > on) { float r = 20f * RoL(t, on, on + 0.25f) * (t < off ? 1f : 0f); float q = Mathf.Min(t, off); a = (q - on) * (5.5f + k) + k; r = 20f * RoL(q, on, on + 0.25f); p.x += Mathf.Cos(a) * r + 2f * Mathf.Sin(q * 37f); p.y += Mathf.Sin(a) * r * 0.8f; ang = a + 1.57f + 0.7f * Mathf.Sin(q * 13f); hit(on); for (float b = on + 0.3f; b < off; b += 0.3f) hit(b); }
          hit(off); stun = t > off; if (t > off) { ang = MathX.Pi; p = RoFly(p, k == 0 ? new V2(-10f, -34f) : k == 1 ? new V2(20f, 30f) : new V2(40f, -8f), t, off, k == 0 ? 74f : 48f, 0.6f); } break; }
        case "tower": { float at = IcLand(Mathf.Clamp(Mathf.RoundToInt((s.X - 62f) / 66f), 0, 4)); hit(at); stun = t > at; ang = MathX.Pi; if (t < at && t > 1.4f) p.x += 5f * RoL(t, 1.42f, 1.6f); p = RoFly(p, new V2(14f, s.Y > 0f ? 46f : -46f), t, at, 54f, 0.62f); break; }
        case "pit": { float g = IcGrab[k]; V2 to = IcPit + (s - IcPit).Normalized() * 30f; float pull = RoS(t, g + 0.06f, g + 0.52f); V2 q = V2.Lerp(s, to, pull); p = new Vector3(q.X + (pull > 0f && pull < 1f ? 1.5f * Mathf.Sin(t * 50f + k) : 0f), q.Y, 0f); hit(g); stun = t > g; if (pull > 0f) ang = (s - IcPit).Angle; if (pull >= 1f && t < 1.57f) { p.x += 1.6f * Mathf.Sin(t * 43f + k * 2f); } hit(1.57f); if (t > 1.57f) p = RoFly(p, IcFrom(s, IcPit) * 62f, t, 1.57f, 88f, 0.7f); break; }
        case "swap": { V2 near = s.Normalized() * 42f, q = V2.Lerp(s, near, RoL(t, 0f, 0.6f)); p = new Vector3(q.X, q.Y, 0f); ang = (q * -1f).Angle; if (t > 0.6f && t < 0.94f) { float j = Mathf.Max(0f, Mathf.Sin((t - 0.6f) * 20f + k * 1.5f)) * 7f; p.x -= near.Normalized().X * j; p.y -= near.Normalized().Y * j; } hit(0.94f); stun = t > 0.94f; p = RoFly(p, near.Normalized() * 74f, t, 0.94f, 64f, 0.65f); break; }
        case "ring": {
          ang = (s * -1f).Angle; if (k < 4 && k != 1) { float reach = IcRingR + 26f; V2 d = s.Normalized(); float walk = Mathf.Max(reach, s.Length - 70f * Mathf.Min(t, 1.72f)); if (walk <= reach + 0.1f) { float first = (s.Length - reach) / 70f; for (float b = first; b < 1.7f; b += 0.25f) { hit(b); } walk += 9f * Mathf.Abs(Mathf.Sin((t - first) * 12.6f)) * (t < 1.72f ? 1f : 0f); } p = new Vector3(d.X * walk, d.Y * walk, 0f); }
          hit(1.98f); stun = t > 1.98f; p = RoFly(p, s.Normalized() * 44f, t, 1.98f, 50f, 0.6f); break; }
        case "brute": {
          V2 o = IcFrom(s, IcSlam); hit(1.1f); stun = t > 1.1f; p = RoFly(p, o * 14f, t, 1.1f, 42f, 0.36f); hit(1.5f + 0.0006f * (s.Y + 60f)); if (t > 1.5f) { p = new Vector3(s.X + o.X * 14f, s.Y + o.Y * 14f, 0f); p = RoFly(p, new V2(22f, -16f), t, 1.5f, 24f, 0.3f); } hit(1.84f); if (t > 1.84f) { p = new Vector3(s.X + o.X * 14f + 22f, s.Y + o.Y * 14f - 16f, 0f); p = RoFly(p, new V2(58f, 22f), t, 1.84f, 46f, 0.55f); } break; }
      }
      flash = fl < 0.1f; return p;
    }
    /// Foe k's middle, from icHome, `z` up it.
    Vector3 IcOn(int k, float t, float z) { bool a, b; float c; Vector3 p = IcFoe(k, t, out a, out b, out c); return RoAt(p.x, p.y, p.z + z); }

    // ---- the imps
    enum IcP { Wait, Cheer, Trail, Hug, Ride, Hands, Reach, Lift }
    void IcShade(V2 at, float r, float a) { EfBegin(at); EfDown(); FanGradient(at, r, new Rgba(0f, 0f, 0f, 0.5f * a), new Rgba(0f, 0f, 0f, 0f), 18); EfUp(); EfEnd(); }
    /// One of its imps (the game's own model) with its middle at `at`: nodded by `pitch`, tipped by `roll`, `k` its size, its claws as `pose` has them.
    void IcImp(int id, Vector3 at, float face, float t, IcP pose = IcP.Wait, float k = 1f, float pitch = 0.12f, float roll = 0f, float hot = 0f, float flap = 1f) {
      V2 g = RoXY(at); if (k < 0.05f) return; IcShade(g, 15f * k * Mathf.Clamp01(1.3f - at.z / 130f), 1f); int mode = pvMode; Rgba c = Kits.Get(MinionKind.Imp).Color;
      if (MsThingBegin(8800 + id, g, face, 1.5f * k, c.Mix(Rgba.White, 0.15f).WithAlpha(1f), 20f, FormPose(t) + id * 7919, 1f, 0f, at.z)) {
        if (BmAb("Imp")) {
          float w = t * 26f + id * 1.9f, beat = Mathf.Sin(w) * flap, tail = Mathf.Sin(t * 9f + id); bool hug = pose == IcP.Hug; bmHot = new Rgba(1f, 0.45f, 0.2f, hot);
          var body = BmBone.Root.Turn(Vector3.zero, pitch, pose == IcP.Wait ? 0.4f * MnGlance(t, id, 1.4f) : 0f, roll); BmHang("body", body);
          for (int s = -1; s <= 1; s += 2) {
            if (hug) AbWing(body, V3(-1.4f, 1.6f, 2.4f), s, 13.5f, -0.5f, 1.35f, 0f, 0.5f); else AbWing(body, V3(-1.4f, 1.6f, 2.4f), s, 13.5f, 0.42f + 0.62f * beat, pose == IcP.Trail ? 0.75f : 0.35f, 0.5f * Mathf.Cos(w) * flap, 0.25f);
            float q = Mathf.Sin(t * 20f + s + id); Vector3 hand = pose == IcP.Wait ? V3(7.4f + 1.1f * s * Mathf.Sin(t * 15f + id), s * 1.1f, 0.4f) : pose == IcP.Cheer ? V3(3.5f, s * 6.8f, 7.5f + 1.6f * q) : pose == IcP.Trail ? V3(-3.6f, s * 5.2f, 0.6f) : hug ? V3(5.4f, s * 1.2f, -5.5f) : pose == IcP.Ride ? V3(7.6f, s * 3.4f + 0.8f * q, -5f + 1.4f * q) : pose == IcP.Hands ? V3(0.5f, s * 11f, 0.6f) : pose == IcP.Reach ? V3(9.6f, s * 2.6f, 1.4f) : V3(1f, s * 4.2f, 10.5f);
            BmLimb("armU", "armL", 4.2f, 5.2f, body.At(V3(1.2f, s * 3.2f, 2.2f)), body.At(hand), body.Way(V3(-0.5f, s * 0.9f, -0.4f)), out _, 0.4f);
          }
          abC[0] = body.At(V3(-2f, 0f, -4.4f)); if (hug) { abC[1] = body.At(V3(-4f, 0f, -7.5f)); abC[2] = body.At(V3(0.5f, 1.4f, -10.5f)); abC[3] = body.At(V3(5.5f, 1f, -9f)); } else { abC[1] = body.At(V3(-5.6f, tail * 1.2f, -6f)); abC[2] = body.At(V3(-9f, tail * 2.6f, -3.8f)); abC[3] = body.At(V3(-11.6f, tail * 3.4f, 0f)); } AbAlong("tail", 4, 14.6f, Vector3.up); bmHot = default(Rgba);
        }
        MsThingEnd();
      }
      FormDone(g, mode);
    }
    /// Where imp k waits by you.
    static V2 IcSeat(int k) => V2.FromAngle(MathX.Pi + (k - 2) * 0.62f) * (k % 2 == 0 ? 42f : 56f);
    static float IcHop(float t, int k) => 20f + 5f * Mathf.Abs(Mathf.Sin(t * 7f + k * 1.9f));
    void IcWait(int k, float t, V2 by = default(V2), float k0 = 1f, IcP pose = IcP.Wait) { V2 s = IcSeat(k) + by; IcImp(k, RoAt(s.X, s.Y, IcHop(t, k)), IcAim(0f), t, pose, k0); }
    static Vector3 IcArc(Vector3 a, Vector3 b, float u, float high) { Vector3 p = Vector3.Lerp(a, b, u); p.z += high * 4f * u * (1f - u); return p; }
    Vector3 IcSeat3(int k, float t) { V2 s = IcSeat(k); return RoAt(s.X, s.Y, IcHop(t, k)); }
    /// A fresh one, up out of the floor with a puff.
    void IcFresh(int k, float t, float at) { float age = t - at; if (age < 0f) return; V2 s = IcSeat(k); float u = RoL(age, 0f, 0.3f); IcImp(k, RoAt(s.X, s.Y, IcHop(t, k) + 20f * Mathf.Sin(MathX.Pi * u)), 0f, t, u < 1f ? IcP.Cheer : IcP.Wait, Mathf.Max(0.06f, MnSpring(u))); IcPuff(RoAt(s.X, s.Y, 8f), 14f, age, k); }

    // ---- fire and smoke
    void IcPuff(Vector3 p, float r, float age, int seed) {
      if (age < 0f || age > 0.45f) return; float u = age / 0.45f; for (int i = 0; i < 7; i++) { V2 d = V2.FromAngle(i * MathX.Tau / 7f + seed); EfBillow(p + new Vector3(d.X, d.Y, 0f) * (r * 0.9f * RoOut(u, 0f, 1f)) + new Vector3(0f, 0f, r * u * (0.5f + RoH(i + seed))), r * (0.45f + 0.3f * u), 0.85f - 1.5f * u, 0.8f * (1f - u), age, i + seed); }
      if (u < 0.3f) EfPuff(RoXY(p), p.z, r * 1.4f, IcPink.WithAlpha(0.7f * (1f - u / 0.3f)));
    }
    /// An imp going off: fire thrown out, a ring, embers, and a pair of smoking horns standing up out of it.
    void IcBoom(V2 c, float z, float R, float age, int seed, float power = 1f) {
      if (age < 0f || age > 1.1f) return; float e = RoOut(age, 0f, 0.24f), k = RoL(age, 0f, 0.34f);
      EfBegin(c); EfDown(); FanGradient(c, R * 0.85f, IcBlack.WithAlpha(0.6f * (1f - RoL(age, 0.6f, 1.1f))), IcBlack.WithAlpha(0f), 32); if (k < 1f) { FanGradient(c, R * 1.15f, IcHot.WithAlpha(0.8f * (1f - k)), IcRed.WithAlpha(0f), 36); Arc(c, R * e, 6f * (1f - k) + 1f, MmWhite.WithAlpha(1f - k), 52); } EfUp(); if (k < 1f) { EfWave(c, R * e, (12f + 0.3f * R) * (1f - k), IcHot.WithAlpha(0.9f * (1f - k)), 44); EfWave(c, R * 0.6f * e, (18f + 0.45f * R) * (1f - k), IcPink.WithAlpha(0.75f * (1f - k)), 36); } EfEnd();
      int n = R > 80f ? 20 : 12; for (int i = 0; i < n; i++) { float an = (i + 1.3f * RoH(i + seed)) * MathX.Tau / n, life = 0.5f + 0.3f * RoH(i + seed + 6); if (age > life) continue; float u = age / life, go = RoOut(u, 0f, 0.8f); V2 at = c + V2.FromAngle(an) * (R * (0.12f + (0.35f + 0.4f * RoH(i + seed + 3)) * go)); EfBillow(Ro(at, z * (1f - 0.5f * u) + 6f + R * 0.32f * u * (0.4f + RoH(i + seed + 1))), R * (0.1f + 0.14f * go * (0.6f + 0.6f * RoH(i + seed + 9))), Mathf.Clamp01(1.1f - u * 1.7f), 0.9f * (1f - u * u), age + i, i + seed); }
      for (int i = 0; i < 4; i++) { float q = age - 0.03f * i, life = 0.6f + 0.06f * i; if (q < 0f || q > life) continue; float u = q / life; EfBillow(Ro(c, z + 8f + R * (0.25f + 0.2f * i) * power * RoOut(u, 0f, 1f)), R * (0.2f + 0.08f * u), Mathf.Clamp01(1.15f - u * 1.7f), 0.9f * (1f - u * u), age + i, i * 2 + seed); }
      if (age < 0.13f) { float q = age / 0.13f; EfPuff(c, z + 10f, R * (0.5f + 0.35f * q), MmWhite.WithAlpha(1f - q)); }
      float h = RoOut(age, 0.02f, 0.22f), ha = 1f - RoL(age, 0.28f, 0.62f); if (age > 0.02f && ha > 0f) for (int s = -1; s <= 1; s += 2) { Vector3 w = Ro(c, z + R * 0.3f); for (int i = 1; i <= 7; i++) { float u = i / 7f; Vector3 q = Ro(c + new V2(s * R * (0.16f + 0.3f * Mathf.Sin(u * 2.5f)) * h, 0f), z + R * (0.3f + 0.85f * u * h)); EfStick(w, q, R * 0.15f * (1.12f - u), R * 0.15f * (1.05f - u), IcRed.Mix(IcHot, 0.5f - 0.4f * u).WithAlpha(0.9f * ha), IcRed.Mix(IcHot, 0.4f - 0.4f * u).WithAlpha(0.85f * ha)); w = q; } }  // the horns
      for (int i = 0; i < n; i++) { float an = RoH(i + seed + 90) * MathX.Tau, life = 0.3f + 0.5f * RoH(i + seed + 95), vz = 70f + 170f * RoH(i + seed + 99), sp = R * (0.9f + 1.4f * RoH(i + seed + 12)); if (age > life) continue; V2 d = V2.FromAngle(an); MmSpark(Ro(c + d * (sp * age), z + 8f + vz * age - 210f * age * age), new Vector3(d.X * sp, d.Y * sp, vz - 420f * age) * 0.045f, 2.6f, 1f - age / life); }
    }
    /// The fire behind something thrown: where it was, `len` s of it.
    void IcTail(Func<float, Vector3> way, float t, float t0, float len, float w, float a = 1f) { float from = Mathf.Max(t0, t - len); if (t - from < 0.01f) return; Vector3 p = way(t); EfPuff(RoXY(p), p.z, w * 1.1f, IcRed.WithAlpha(0.3f * a)); EfTrail(u => way(Mathf.Lerp(t, from, u)), 12, w, 0.85f, 0.95f * a, t); EfTrail(u => way(Mathf.Lerp(t, from, u * 0.7f)), 10, w * 0.5f, 1f, a, t); }
    void IcMark(V2 c, float R, float f, float a = 1f) { EfBegin(c); EfDown(); FanGradient(c, R, IcRed.WithAlpha(0.06f * a), IcRed.WithAlpha(0.2f * a), 44); Arc(c, R, 2.4f, IcHot.WithAlpha(0.9f * a), 56); if (f > 0f && f < 1f) Arc(c, R * (1f - f), 2f, MmWhite.WithAlpha(0.7f * a), 48); EfUp(); EfEnd(); }
    static Vector3 IcWay(float[][] k, float t) { int i = 0; while (i < k.Length - 2 && t >= k[i + 1][0]) i++; float u = RoL(t, k[i][0], k[i + 1][0]); var a = k[i]; var b = k[i + 1]; return RoAt(Mathf.Lerp(a[1], b[1], u), Mathf.Lerp(a[2], b[2], u), Mathf.Lerp(a[3], b[3], u) + b[4] * 4f * u * (1f - u)); }

    // ---- today
    readonly List<Minion> icOwn = new List<Minion>();
    /// The game's own imps, moved as the rules move them; drawn by the game.
    public void IcToday(Player me, float t) {
      var g = game; if (icOwn.Count == 0) for (int k = 0; k < 5; k++) { var m = new Minion { Id = 700 + k, Kind = MinionKind.Imp, Owner = me.Id, T = -1f, Companion = true, Scale = 1f, Power = 1f }; icOwn.Add(m); }
      g.Minions.Clear(); g.Effects.Clear(); V2 h = icHome; bool alt = icLook == "nowalt";
      Func<int, V2> seat = k => h + V2.FromAngle(MathX.Pi + (k - 2) * 0.5f) * 36f; Action<V2, float, float> boom = (at, r, t0) => { if (t >= t0 && t < t0 + 0.35f) g.Effects.Add(new Effect { Kind = FxKind.Boom, Pos = at, Radius = r, Color = Kits.Get(MinionKind.Imp).Color, T = t - t0, Dur = 0.35f }); };
      if (alt) { if (t < 0.35f) for (int k = 0; k < 5; k++) { icOwn[k].Pos = icOwn[k].Disp = seat(k); g.Minions[icOwn[k].Id] = icOwn[k]; } else { for (int k = 0; k < 5; k++) boom(seat(k), 34f, 0.35f); if (t < 1.15f) g.Effects.Add(new Effect { Kind = FxKind.ImpSacrifice, Pos = h, Pos2 = new V2(5f, 0f), Radius = 120f, Color = Game.SacrificeColor, T = t - 0.35f, Dur = 0.8f }); } return; }
      V2 a0 = seat(0), to0 = h + IcFoes["now"][0], a1 = seat(1), to1 = h + IcFoes["now"][1]; const float go = 0.35f, hold = 0.95f, let = 2f; me.DrawT = t >= go - 0.1f && t < go ? 0.1f : t >= hold && t < let ? t - hold : 0f; me.Firing = me.DrawT > 0f;
      for (int k = 0; k < 5; k++) { var m = icOwn[k]; m.Scale = 1f; m.Sent = false; V2 p = seat(k); m.Aim = 0f; if (k == 0 && t >= go) { float x = (t - go) * 300f, far = (to0 - a0).Length - 20f; if (x >= far) { continue; } p = a0 + (to0 - a0).Normalized() * x; m.Aim = (to0 - a0).Angle; m.Sent = true; } if (k >= 1 && t >= let) { if (k > 1) continue; float x = (t - let) * 300f, far = (to1 - a1).Length - 24f; if (x >= far) continue; p = a1 + (to1 - a1).Normalized() * x; m.Scale = 1.75f; m.Aim = (to1 - a1).Angle; m.Sent = true; } m.Pos = m.Disp = p; g.Minions[m.Id] = m; }
      boom(to0 - (to0 - a0).Normalized() * 20f, 70f, go + ((to0 - a0).Length - 20f) / 300f); boom(to1 - (to1 - a1).Normalized() * 24f, 122f, let + ((to1 - a1).Length - 24f) / 300f); if (t >= let && t < let + 0.3f) g.Effects.Add(new Effect { Kind = FxKind.Ring, Pos = a1, Radius = 52f, Color = Kits.Get(MinionKind.Imp).Color, T = t - let, Dur = 0.3f });
    }

    // ---- kick off: one punted into them, one swung round by its tail, the other three balled up and spiked
    static readonly float[][] IcPunt = { new[] { 0.26f, 20f, 4f, 13f, 0f }, new[] { 0.46f, 165f, -34f, 26f, 8f }, new[] { 0.6f, 238f, 34f, 26f, 16f } }, IcSling = { new[] { 1.02f, 26f, -8f, 42f, 0f }, new[] { 1.24f, 282f, -40f, 28f, 10f } }, IcSpike = { new[] { 1.63f, 40f, 0f, 62f, 0f }, new[] { 1.78f, 236f, 0f, 10f, 0f } };
    static Vector3 IcTailHand(float t) => RoAt(Mathf.Lerp(-6f, 4f, RoL(t, 0.58f, 0.74f)), Mathf.Lerp(-15f, -4f, RoL(t, 0.58f, 0.74f)), Mathf.Lerp(16f, 56f, RoS(t, 0.58f, 0.74f)));
    static Vector3 IcWhirl(float t) { float a = -2.2f + (t - 0.66f) * 24f; Vector3 h = IcTailHand(t); float r = 27f * RoS(t, 0.64f, 0.78f); return h + new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, 3f); }
    void IcKick(float t) {
      const float punt = 0.26f, out1 = 0.6f, sling = 1.02f, out2 = 1.24f, spike = 1.63f, out3 = 1.78f;
      for (int k = 2; k < 5; k++) { Vector3 seat = IcSeat3(k, t); float u = RoS(t, 1.24f + 0.03f * k, 1.42f + 0.02f * k); if (u <= 0f) IcImp(k, seat, 0f, t, t > 0.3f && t < 0.9f || t > 1.24f ? IcP.Cheer : IcP.Wait); else if (t < 1.5f) { Vector3 to = RoAt(6f, 0f, 76f); IcImp(k, IcArc(seat, to, u, 12f), 0f, t, IcP.Hug, 1f - 0.3f * u, u * 9f, 0f, 0.6f * u); } }
      // the punt
      if (t < out1) { if (t < punt) { float u = RoS(t, 0f, 0.16f); IcImp(0, IcArc(IcSeat3(0, t), RoAt(19f, 4f, 11f), u, 20f), 0f, t, u > 0.6f ? IcP.Hug : IcP.Cheer, 1f, u * 6.28f); } else { Func<float, Vector3> w = q => IcWay(IcPunt, q); IcTail(w, t, punt, 0.1f, 26f); IcImp(0, w(t), 0f, t, IcP.Hug, 1f, (t - punt) * 34f, 0f, 0.5f); } }
      RoPop(RoAt(20f, 4f, 14f), 20f, t - punt); RoPop(RoAt(165f, -34f, 26f), 26f, t - 0.46f); IcBoom(icHome + new V2(238f, 34f), 12f, 52f, t - out1, 5);
      // the sling
      if (t < out2) { if (t < 0.58f) { float u = RoS(t, 0.42f, 0.58f); IcImp(1, Vector3.Lerp(IcSeat3(1, t), RoAt(-14f, -20f, 14f), u), 0f, t, u > 0.1f ? IcP.Cheer : IcP.Wait); } else if (t < sling) { Vector3 h = IcTailHand(t), p = IcWhirl(t); float a = (RoXY(p) - RoXY(h)).Angle; if (t > 0.68f) IcTail(IcWhirl, t, 0.68f, 0.13f, 15f, 0.8f); EfStick(h, p, 1.6f, 1.6f, IcPink.Darkened(0.3f), IcPink.Darkened(0.2f)); IcImp(1, p, a, t, IcP.Cheer, 1f, 0.3f, 0f, 0.3f); } else { Func<float, Vector3> w = q => IcWay(IcSling, q); IcTail(w, t, sling, 0.09f, 24f); IcImp(1, w(t), -0.13f, t, IcP.Reach, 1.05f, 1.1f, (t - sling) * 22f, 0.5f); } }
      IcBoom(icHome + new V2(282f, -40f), 14f, 52f, t - out2, 25);
      // the spike
      if (t > 1.3f && t < out3) { float g = RoS(t, 1.42f, 1.58f); if (t < spike) { V2 b = IcBody(t); float up = 20f * RoS(t, 1.4f, 1.52f); Vector3 p = RoAt(b.X + Mathf.Lerp(8f, 2f, g), 0f, 58f + up + 9f * g); if (g > 0f) { EfFireball(p, 9f + 13f * g, new Vector3(0f, 0f, 24f), g, t, 3f); for (int k = 0; k < 3; k++) { float a = t * 16f + k * 2.1f; IcImp(2 + k, p + new Vector3(Mathf.Cos(a) * 11f, Mathf.Sin(a) * 7f, 5f * Mathf.Sin(a + 1f)), a, t, IcP.Hug, 0.72f, a, 0f, 0.7f); } } IcMark(icHome + IcKickAt, 110f, RoL(t, 1.4f, out3), RoL(t, 1.36f, 1.5f)); } else { Func<float, Vector3> w = q => IcWay(IcSpike, q); Vector3 p = w(t); IcMark(icHome + IcKickAt, 110f, 0.98f); IcTail(w, t, spike, 0.1f, 48f); EfFireball(p, 22f, new Vector3(-40f, 0f, 14f), 1f, t, 3f); for (int k = 0; k < 3; k++) { float a = t * 30f + k * 2.1f; IcImp(2 + k, p + new Vector3(Mathf.Cos(a) * 11f, Mathf.Sin(a) * 8f, 5f), a, t, IcP.Hug, 0.72f, a, 0f, 0.7f); } } }
      IcBoom(icHome + IcKickAt, 6f, 110f, t - out3, 45, 1.3f); MmCrater(icHome + IcKickAt, 62f, t - out3, RoL(t, IcEnd - 0.3f, IcEnd), 9);
    }

    // ---- clingers: they jump on a back and hold on; a snap of the fingers sets them all off
    void IcCling(float t) {
      for (int k = 0; k < 4; k++) { Vector3 seat = IcSeat3(k, t); float off = IcOff[k], on = IcLatch[k], pop = IcPops[IcRides[k]]; if (t >= pop) continue;
        if (t < off - 0.16f) { IcImp(k, seat, 0f, t); continue; } if (t < off) { float u = RoL(t, off - 0.16f, off); IcImp(k, IcArc(seat, RoAt(20f, -6f, 46f), u, 16f), 0f, t, IcP.Cheer, 1f, 0f, 0f, 0.2f); continue; }
        int f = IcRides[k]; if (t < on) { Func<float, Vector3> w = q => IcArc(RoAt(22f, -5f, 42f), IcOn(f, on, 42f), RoL(q, off, on), 26f); IcTail(w, t, off, 0.08f, 15f, 0.7f); Vector3 e = IcOn(f, on, 0f); IcImp(k, w(t), (RoXY(e) - icHome).Angle, t, IcP.Reach, 1f, 0.5f, 0f, 0.2f); continue; }
        bool fl, st; float an; IcFoe(f, t, out fl, out st, out an); float hot = RoS(t, 1.76f, pop), jig = Mathf.Abs(Mathf.Sin(t * 17f + k * 2f)); Vector3 p = IcOn(f, t, k == 3 ? 60f : 42f) + new Vector3(Mathf.Cos(an), Mathf.Sin(an), 0f) * (k == 3 ? 2f : -9f); p.z += 4f * jig; IcImp(k, p, an, t, k == 3 || t > 1.76f ? IcP.Cheer : IcP.Ride, 1f + 0.22f * hot * (0.5f + 0.5f * Mathf.Sin(t * 60f)), 0.2f + 0.3f * jig, 0.25f * Mathf.Sin(t * 11f + k), 0.1f + 0.8f * hot);
        if (hot > 0f) EfPuff(RoXY(p), p.z, 24f * hot, IcHot.WithAlpha(0.55f * hot)); for (float b = on + 0.3f; b < pop; b += 0.3f) if (t >= b) RoPop(IcOn(f, b, 46f), 11f, t - b); RoPop(IcOn(f, on, 42f), 18f, t - on); }
      IcWait(4, t, default(V2), 1f, t > 1.8f ? IcP.Cheer : IcP.Wait); float s = t - 1.76f; Vector3 finger = RoAt(13f, -9f, 62f); RoPop(finger, 15f, s);
      if (s > 0f && s < 0.3f) { float u = s / 0.3f; for (int k = 0; k < 3; k++) { Vector3 to = IcOn(k, IcPops[k], 44f); EfBolt(finger, Vector3.Lerp(finger, to, RoOut(u, 0f, 0.5f)), 3f * (1f - u), 5f, IcRed.WithAlpha(0.8f * (1f - u)), IcHot.WithAlpha(1f - u), 7 + k + (int)(t * 30f)); } }  // the snap runs to every one of them
      for (int k = 0; k < 3; k++) { Vector3 at = IcOn(k, IcPops[k], 0f); IcBoom(RoXY(at), 24f, k == 0 ? 84f : 56f, t - IcPops[k], 60 + k * 9, k == 0 ? 1.3f : 1f); }
      for (int k = 0; k < 4; k++) IcFresh(k, t, 2.2f + 0.1f * k);
    }

    // ---- timber: they climb on each other's shoulders while you hold; let go and the lot of them comes down along your aim
    void IcTower(float t) {
      const float push = 1.36f, down = 1.72f; float u = RoL(t, push, down), th = u * u * MathX.Pi * 0.5f; int up = 0; V2 foot = new V2(46f, 0f); float gap = Mathf.Lerp(25f, 66f, u * u);
      for (int k = 0; k < 5; k++) if (t > 0.1f + 0.2f * k) up++;
      if (t < IcLand(4)) { V2 h = icHome; float far = 62f + 66f * (up - 1) + 48f, a = Mathf.Min(1f, t * 5f); EfBegin(h + new V2(160f, 0f)); EfDown(); if (up > 0) { VQuad(h + new V2(26f, -46f), IcRed.WithAlpha(0.22f * a), h + new V2(26f, 46f), IcRed.WithAlpha(0.22f * a), h + new V2(far, 46f), IcRed.WithAlpha(0.1f * a), h + new V2(far, -46f), IcRed.WithAlpha(0.1f * a)); for (int s = -1; s <= 1; s += 2) Line(h + new V2(26f, 46f * s), h + new V2(far, 46f * s), 2.2f, IcHot.WithAlpha(0.8f * a)); Line(h + new V2(far, -46f), h + new V2(far, 46f), 3f, IcHot.WithAlpha(0.95f * a)); for (int k = 0; k < up; k++) Arc(h + new V2(62f + 66f * k, 0f), 17f, 1.8f, IcHot.WithAlpha(0.6f), 24); } FanGradient(h + foot, 26f, new Rgba(0f, 0f, 0f, 0.5f), new Rgba(0f, 0f, 0f, 0f), 20); if (u > 0f) VQuad(h + foot + new V2(0f, -10f), new Rgba(0f, 0f, 0f, 0.4f * u), h + foot + new V2(0f, 10f), new Rgba(0f, 0f, 0f, 0.4f * u), h + new V2(far - 40f, 12f), new Rgba(0f, 0f, 0f, 0.4f * u), h + new V2(far - 40f, -12f), new Rgba(0f, 0f, 0f, 0.4f * u)); EfUp(); EfEnd(); }
      for (int k = 0; k < 5; k++) { if (t >= IcLand(k)) continue; float hop = 0.1f + 0.2f * k, go = RoL(t, hop - 0.02f, hop + 0.16f); Vector3 seat = IcSeat3(k, t); if (go <= 0f) { IcImp(k, seat, 0f, t, IcP.Cheer); continue; }
        float d = 15f + k * gap, settle = 0f; for (int j = k + 1; j < 5; j++) { float q = t - (0.26f + 0.2f * j); if (q > 0f) settle += 4f * Mathf.Exp(-q * 9f) * Mathf.Cos(q * 30f); }  // (each one that lands shakes those under it)
        float sway = (1f - u) * (0.045f * Mathf.Sin(t * 5.2f) * Mathf.Min(up, 5)) * 0.5f, ang = th + sway * (0.4f + 0.25f * k); Vector3 to = RoAt(foot.X + Mathf.Sin(ang) * d, 2.5f * Mathf.Sin(t * 6.3f + k * 0.9f) * (1f - u) * k * 0.5f, Mathf.Max(11f, Mathf.Cos(ang) * d - settle * (1f - u)));
        bool top = k == up - 1; Func<float, Vector3> w = q => { float uu = RoL(q, push, down), aa = uu * uu * MathX.Pi * 0.5f, gg = 15f + k * Mathf.Lerp(25f, 66f, uu * uu); return RoAt(foot.X + Mathf.Sin(aa) * gg, 0f, Mathf.Max(11f, Mathf.Cos(aa) * gg)); }; if (u > 0.3f) IcTail(w, t, push, 0.08f, 10f + 4f * k, 0.8f);
        IcImp(k, go < 1f ? IcArc(seat, to, go, 26f) : to, 0f, t, go < 1f || top || u > 0.1f && k == 4 ? IcP.Cheer : IcP.Lift, 1f, go < 1f ? 0.2f : th * 0.9f + 0.05f, 0.1f * Mathf.Sin(t * 8f + k) * (1f - u), 0.5f * u, go < 1f || top || u > 0.1f ? 1f : 0.25f); if (go >= 1f) IcPuffSmall(to - new Vector3(0f, 0f, 14f), t - hop - 0.16f, k); }
      RoPop(RoAt(34f, 0f, 32f), 22f, t - push); for (int k = 0; k < 5; k++) { V2 c = icHome + new V2(62f + 66f * k, 0f); IcBoom(c, 6f, 54f + 5f * k, t - IcLand(k), 70 + 11 * k, 1f + 0.08f * k); MmCrater(c, 34f, t - IcLand(k), RoL(t, IcEnd - 0.3f, IcEnd), 13 + k); }
    }
    void IcPuffSmall(Vector3 p, float age, int seed) { if (age < 0f || age > 0.25f) return; float u = age / 0.25f; for (int i = 0; i < 6; i++) { Vector3 d = RoFace(i * 1.05f + seed); EfStick(p + d * (6f + 12f * u), p + d * (10f + 18f * u), 2.4f * (1f - u), 0.4f, IcHot.WithAlpha(1f - u), IcRed.WithAlpha(1f - u)); } }

    // ---- drag to hell: a hole opens, the imps go down it and come up for them, and it slams shut
    void IcHole(V2 c, float r, float t, float a) {
      if (r < 2f) return; EfBegin(c); EfDown(); FanGradient(c, r * 2f, IcRed.WithAlpha(0.45f * a), IcRed.WithAlpha(0f), 44); const int n = 30; V2 deep = c + new V2(0f, r * 0.16f); Func<int, V2> rim = i => { int q = i % n; return c + V2.FromAngle(q * MathX.Tau / n) * (r * (1.02f + 0.13f * (RoH(q + 11) - 0.5f) + (q % 2 == 0 ? 0.07f : -0.05f))); }; Func<int, V2> low = i => deep + V2.FromAngle((i % n) * MathX.Tau / n) * (r * 0.78f);
      for (int i = 0; i < n; i++) VTri(c, IcBlack.WithAlpha(a), rim(i), IcDeep.WithAlpha(a), rim(i + 1), IcDeep.WithAlpha(a));  // the sides of it
      for (int i = 0; i < n; i++) { float w = 0.75f + 0.25f * Mathf.Sin(t * 9f + i * 1.7f); VTri(deep, MmGold.WithAlpha(a), low(i), IcRed.Darkened(1f - w).WithAlpha(a), low(i + 1), IcRed.Darkened(1f - w).WithAlpha(a)); }  // the fire down there
      for (int i = 0; i < 5; i++) { float an = i * 1.3f + t * (i % 2 == 0 ? 1.1f : -0.8f); V2 q = deep + V2.FromAngle(an) * (r * 0.42f); FanGradient(q, r * 0.3f, MmWhite.WithAlpha(0.6f * a), MmGold.WithAlpha(0f), 14); } for (int i = 0; i < n; i++) { Line(rim(i), rim(i + 1), 3.4f, IcHot.WithAlpha(a)); } EfUp(); EfEnd(); MmCracks(c, r * 1.02f, r * 1.75f, 0.75f, 1f, a, 17, 9);
      for (int i = 0; i < 17; i++) { float an = (i + 0.8f * RoH(i + 4)) * MathX.Tau / 17f, s = r * (0.07f + 0.07f * RoH(i + 8)); V2 d = V2.FromAngle(an), q = c + d * (r * 1.1f); EfCrystal(Ro(q - d * (s * 0.3f), 0f), Ro(q + d * (s * 0.9f), s * (1.8f + 1.5f * RoH(i + 17))), s * 1.1f, IcDeep.WithAlpha(a), MmCrust.WithAlpha(a), 0.45f, 0.9f, 0.1f, 5); }  // broken floor round it
      for (int i = 0; i < 9; i++) { float an = i * MathX.Tau / 9f + 0.3f; EfFire(c + V2.FromAngle(an) * (r * 0.86f), 0f, 11f, (15f + 12f * RoH(i)) * a, 0.85f * a, t, i); } for (int i = 0; i < 16; i++) { float u = MathX.Fmod(RoH(i) + t * 1.1f, 1f); V2 q = c + V2.FromAngle(RoH(i + 20) * MathX.Tau) * (r * 0.8f * RoH(i + 40)); MmSpark(Ro(q, 90f * u), new Vector3(0f, 0f, 9f), 2.6f, a * Mathf.Sin(u * MathX.Pi)); }
      EfPillar(c, r * 1.7f, 110f, IcRed.WithAlpha(0.28f * a));
    }
    void IcChain(Vector3 a, Vector3 b, float t, float al) { float L = (b - a).magnitude; int n = Mathf.Max(2, (int)(L / 7f)); Vector3 q = a; for (int i = 1; i <= n; i++) { float u = i / (float)n; Vector3 p = Vector3.Lerp(a, b, u); p.z = Mathf.Max(2f, p.z + 3f * Mathf.Sin(u * 14f - t * 30f) * Mathf.Sin(u * MathX.Pi)); bool fat = i % 2 == 0; EfStick(q, p, fat ? 5f : 2.6f, fat ? 5f : 2.6f, IcDeep.WithAlpha(al), IcDeep.WithAlpha(al)); EfStick(q, p, fat ? 2.6f : 1.4f, fat ? 2.6f : 1.4f, IcHot.WithAlpha(al), IcRed.Mix(IcHot, 0.5f).WithAlpha(al)); q = p; } }
    void IcDrag(float t) {
      const float open = 0.2f, shut = 1.57f; V2 c = icHome + IcPit; float r = 60f * RoOut(t, open, open + 0.2f) * (1f - RoL(t, shut - 0.05f, shut)); RoPop(RoAt(20f, 4f, 4f), 26f, t - open);
      if (t > open && t < open + 0.2f) { float u = RoL(t, open, open + 0.14f); EfBegin(c); EfDown(); V2 q = icHome + new V2(22f, 3f), to = c; for (int i = 1; i <= 9; i++) { V2 p = V2.Lerp(icHome + new V2(22f, 3f), to, i / 9f * u) + new V2(0f, (RoH(i) - 0.5f) * 16f); Line(q, p, 6f, IcRed); Line(q, p, 2.4f, IcHot); q = p; } EfUp(); EfEnd(); }  // the crack that runs there
      if (r > 2f) { EfBegin(c); EfDown(); Arc(c, 170f, 1.8f, IcRed.WithAlpha(0.45f * (1f - RoL(t, 1.3f, 1.5f))), 72); EfUp(); EfEnd(); IcHole(c, r, t, 1f); }
      for (int k = 0; k < 5; k++) { float g = IcGrab[k], dive = RoL(t, 0.1f + 0.05f * k, 0.34f + 0.05f * k), rise = RoL(t, g - 0.2f, g); Vector3 seat = IcSeat3(k, t), mid = RoAt(IcPit.X, IcPit.Y, 6f);
        if (dive < 1f) { Vector3 p = dive <= 0f ? seat : IcArc(seat, mid, dive, 60f); IcImp(k, p, dive <= 0f ? 0f : (c - RoXY(seat)).Angle, t, dive <= 0f ? IcP.Cheer : IcP.Reach, 1f - 0.45f * RoL(dive, 0.8f, 1f), 0.2f + 1.3f * dive); continue; }
        if (rise <= 0f || t >= shut - 0.03f) continue; Vector3 foe = IcOn(k, t, 12f); V2 way = (RoXY(foe) - c).Normalized(); Vector3 at = rise < 1f ? IcArc(mid, IcOn(k, g, 12f) - new Vector3(way.X, way.Y, 0f) * 14f, rise, 22f) : foe - new Vector3(way.X, way.Y, 0f) * 15f; at.z = Mathf.Max(13f, at.z); Vector3 lip = Ro(c + way * (r * 0.5f), 3f); IcChain(lip, at, t, 1f); IcImp(k, at, rise < 1f ? way.Angle : way.Angle, t, IcP.Reach, 1f, rise < 1f ? 0.7f : -0.35f, 0f, 0.25f); RoPop(IcOn(k, g, 14f), 16f, t - g); }
      float b = t - shut; IcBoom(c, 4f, 118f, b, 91, 1.9f); MmCrater(c, 78f, b, RoL(t, IcEnd - 0.3f, IcEnd), 19); if (b >= 0f && b < 0.6f) { float q = 1f - RoL(b, 0.1f, 0.6f); RoShaft(c, 88f * q + 4f, 260f, IcRed.WithAlpha(0.6f * q)); RoShaft(c, 40f * q + 2f, 300f, IcHot.WithAlpha(0.9f * q)); for (int i = 0; i < 9; i++) EfBillow(Ro(c + V2.FromAngle(i * 2.1f) * (8f * RoH(i)), 20f + (40f + 20f * i) * RoOut(b, 0f, 0.35f)), 20f + 24f * b, 1.1f - b * 1.8f - 0.05f * i, 0.9f * q, t, i); }
      for (int k = 0; k < 5; k++) IcFresh(k, t, 1.9f + 0.09f * k);
    }

    // ---- trick switch: you and an imp change places, and the crowd round it gets the rest of them
    void IcSwap(float t) {
      const float swap = 0.35f, boom = 0.94f; V2 h = icHome, d = icHome + IcTo; float run = RoS(t, 0.02f, 0.28f);
      if (t < swap) { V2 a = IcSeat(0), p = V2.Lerp(a, IcTo, run); IcImp(0, RoAt(p.X, p.Y, 20f + 6f * Mathf.Abs(Mathf.Sin(t * 30f))), run < 1f ? 0f : MathX.Pi, t, run < 1f ? IcP.Trail : IcP.Cheer, 1f, run < 1f ? 0.5f : 0f); IcMark(d, 20f, RoL(t, 0.1f, swap), 0.9f); for (int k = 1; k < 5; k++) IcWait(k, t); }
      float s = t - swap; if (s >= 0f) { IcPuff(Ro(h, 24f), 34f, s, 3); IcPuff(Ro(d, 24f), 34f, s, 8); for (int i = 0; i < 2; i++) { V2 c = i == 0 ? h : d; if (s < 0.5f) { EfBegin(c); EfDown(); float q = 1f - s / 0.5f; Arc(c, 30f, 3f, IcHot.WithAlpha(q), 36); for (int k = 0; k < 5; k++) { V2 u = V2.FromAngle(k * MathX.Tau / 5f - 1.57f) * 30f, v = V2.FromAngle((k + 2) * MathX.Tau / 5f - 1.57f) * 30f; Line(c + u, c + v, 2.4f, IcRed.WithAlpha(q)); } EfUp(); EfEnd(); } }
        if (s < 0.22f) { float q = 1f - s / 0.22f; for (int i = 0; i < 3; i++) { Func<float, Vector3> w = u => Ro(V2.Lerp(h, d, u) + new V2(0f, (i - 1) * 16f * Mathf.Sin(u * MathX.Pi)), 24f + 20f * Mathf.Sin(u * MathX.Pi)); Vector3 p = w(0f); for (int j = 1; j <= 12; j++) { Vector3 e = w(j / 12f); EfStick(p, e, 7f * q, 7f * q, IcRed.WithAlpha(0.5f * q), IcRed.WithAlpha(0.5f * q)); EfStick(p, e, 2.6f * q, 2.6f * q, IcHot.WithAlpha(q), IcHot.WithAlpha(q)); p = e; } } } }
      if (s >= 0f && t < boom) { float hot = RoS(t, 0.68f, boom), pulse = 0.5f + 0.5f * Mathf.Sin(t * (20f + 40f * hot)); IcMark(h, 110f, RoL(t, 0.5f, boom), RoL(t, 0.45f, 0.55f)); for (int k = 0; k < 5; k++) { float a = k * MathX.Tau / 4f + 0.4f, join = RoS(t, swap, swap + 0.2f); V2 at = k == 0 ? V2.Zero : V2.Lerp(IcSeat(k), V2.FromAngle(a) * 19f, join); IcImp(k, RoAt(at.X, at.Y, 20f + 9f * Mathf.Abs(Mathf.Sin(t * 13f + k * 1.3f)) + (k == 0 ? 12f : 0f)), k == 0 ? t * 9f : a, t, IcP.Cheer, (k == 0 ? 1.25f : 1f) + 0.18f * hot * pulse, 0f, 0.2f * Mathf.Sin(t * 14f + k), 0.1f + 0.8f * hot * pulse); } EfPuff(h, 26f, 50f * hot, IcHot.WithAlpha(0.35f * hot * pulse)); }
      IcBoom(h, 8f, 112f, t - boom, 33, 1.4f); MmCrater(h, 62f, t - boom, RoL(t, IcEnd - 0.3f, IcEnd), 23);
    }

    // ---- ring dance: hand in hand round you, faster and faster, batting shots away; let go and they fly off at whoever is near
    void IcRing(float t) {
      const float go = 1.74f, hit = 1.98f; V2 h = icHome; float on = RoS(t, 0.1f, 0.32f), spin = IcSpin(Mathf.Min(t, go)), fast = RoL(t, 0.3f, 1.6f), R = IcRingR;
      if (t < go && on > 0f) { EfBegin(h); EfDown(); FanGradient(h, R * 1.5f, IcRed.WithAlpha(0.1f * on), IcRed.WithAlpha(0f), 40); Arc(h, R, 9f, IcRed.WithAlpha(0.35f * on), 56); Arc(h, R, 3f, IcHot.WithAlpha(0.85f * on), 56); EfUp(); EfEnd(); for (int i = 0; i < 10; i++) EfWave(h, R + 4f, (10f + 20f * fast) * (0.7f + 0.3f * Mathf.Sin(t * 21f + i * 2f)), (i % 2 == 0 ? IcRed : IcHot).WithAlpha(0.55f * on * (0.3f + 0.7f * fast)), 8, spin + i * MathX.Tau / 10f, MathX.Tau / 10f * 1.05f, 0.1f);
        for (int i = 0; i < 20; i++) { float u = MathX.Fmod(RoH(i) + t * 1.8f, 1f), a = spin + i * 0.9f - u * 1.2f; V2 d = V2.FromAngle(a), v = d.Orthogonal(); MmSpark(Ro(h + d * (R + 14f * u), 8f + 46f * u), new Vector3(v.X, v.Y, 0.3f) * (12f + 10f * fast), 2.6f, fast * (1f - u)); } }
      for (int k = 0; k < 5; k++) { float a = spin + k * MathX.Tau / 5f; Vector3 ring = Ro(h + V2.FromAngle(a) * R, 21f + 7f * Mathf.Abs(Mathf.Sin(t * 9f + k))); if (t < go) { if (on < 1f) { IcImp(k, IcArc(IcSeat3(k, t), ring, on, 12f), a + 1.57f * (1f - on), t, IcP.Cheer); continue; } IcImp(k, ring, a + MathX.Pi, t, IcP.Hands, 1f, 0.1f - 0.55f * fast, 0f, 0.35f * fast, 0.6f); Vector3 next = Ro(h + V2.FromAngle(a + MathX.Tau / 5f) * R, 23f); Vector3 q = ring; for (int j = 1; j <= 6; j++) { float u = j / 6f; Vector3 p = Ro(h + V2.FromAngle(a + u * MathX.Tau / 5f) * R, Mathf.Lerp(ring.z, next.z, u) + 2f); EfStick(q, p, 3f, 3f, IcHot.WithAlpha(0.9f), IcHot.WithAlpha(0.9f)); q = p; } continue; } }
      if (t >= go) { var used = new bool[5]; for (int f = 0; f < 5; f++) { V2 at = RoXY(IcOn(f, hit - 0.001f, 0f)); float want = (at - h).Angle; int k = -1; float best = 9f; for (int j = 0; j < 5; j++) { float off = Mathf.Abs(MathX.WrapPi(IcSpin(go) + j * MathX.Tau / 5f - want)); if (!used[j] && off < best) { best = off; k = j; } } used[k] = true; if (t < hit) { V2 a0 = h + V2.FromAngle(IcSpin(go) + k * MathX.Tau / 5f) * R; Func<float, Vector3> w = q => IcArc(Ro(a0, 24f), Ro(at, 24f), RoL(q, go, hit), 14f); IcTail(w, t, go, 0.1f, 24f); IcImp(k, w(t), (at - a0).Angle, t, IcP.Reach, 1f, 1.1f, t * 26f, 0.5f); } IcBoom(at, 12f, 56f, t - hit, 20 + 7 * f); } float s = t - go; if (s < 0.3f) EfWave(h, R + 70f * RoOut(s, 0f, 0.3f), 30f * (1f - s / 0.3f), IcHot.WithAlpha(1f - s / 0.3f), 48); }
      for (int i = 0; i < 9; i++) {  // what's shot at you: off the ring and back out
        int f = i % 3 == 0 ? 1 : i % 3 == 1 ? 4 : 1; V2 a = h + IcFoes["ring"][f] * (f == 1 ? 1.05f : 0.95f), dir = (h - a).Normalized(), side = dir.Orthogonal(); float from = 0.1f + 0.15f * i, v = 300f, reach = (a - h).Length - R - 9f, x = (t - from) * v; if (t < from || t > go && x < reach) continue; if (x < reach) { MmFoeShot(a + dir * x, dir); continue; } V2 at = a + dir * reach, back = (dir * -1f + side * (i % 2 == 0 ? 0.9f : -1.1f)).Normalized(); float y = x - reach; RoPop(Ro(at, 24f), 15f, y / v); if (y < 130f) MmFoeShot(at + back * y, back); }
      for (int k = 0; k < 5; k++) IcFresh(k, t, 2.2f + 0.07f * k);
    }

    // ---- big brother: all of them in a heap, and out of it a brute that does as you point
    void IcDemon(Vector3 at, float face, float k, float t, Vector3 right, Vector3 left, float pitch, float turn, float beat, float rage) {
      V2 g = RoXY(at); IcShade(g, 34f * k / 2.1f, Mathf.Clamp01(1.2f - at.z / 120f)); int mode = pvMode; if (MsThingBegin(8890, g, face, k, IcRed.Mix(Rgba.White, 0.2f).WithAlpha(1f), 46f, FormPose(t) + 31, 1f, 0f, at.z)) {
        if (BmAb("Demon")) {
          float w = t * 9f, breath = Mathf.Sin(t * 5f); bmTint = Rgba.White.Mix(new Rgba(1.35f, 0.95f, 0.7f), rage); bmHot = AbWhite.WithAlpha(0.3f * rage); var body = BmBone.Root.Turn(V3(0f, 0f, -8f), pitch, turn, 0f, V3(0f, 0f, 19f)); BmHang("body", body); var head = body.Turn(V3(0f, 0f, 10f), -0.5f * pitch - 0.2f * rage, -0.5f * turn); BmHang("head", head, 0.5f);
          for (int s = -1; s <= 1; s += 2) { AbWing(body, V3(-3.8f, 2.6f, 6.4f), s, 27f, 0.35f + 0.65f * beat * Mathf.Sin(w * 2f) + 0.35f * (1f - beat), 0.28f, 0.42f * Mathf.Cos(w * 2f) * beat, 0.16f); BmLimb("armU", "armL", 8.4f, 8f, body.At(V3(0.2f, s * 7.2f, 6.6f)), body.At(s > 0 ? left : right), body.Way(V3(-0.6f, s * 0.8f, -0.4f)), out _, 0.4f); var leg = body.Turn(V3(0f, s * 2.6f, -8f), -0.7f * pitch + s * 0.22f, 0f, 0f); leg.O = body.At(V3(0f, s * 2.6f, -8f)); BmHang("leg", s > 0 ? leg : leg.Mirror()); }
          abC[0] = body.At(V3(-2f, 0f, -7f)); abC[1] = abC[0] + V3(-6f, 1.6f * breath, -3f); abC[2] = abC[0] + V3(-12.5f, 3.4f * Mathf.Sin(w - 1f), -1f); abC[3] = abC[0] + V3(-17f, 4.4f * Mathf.Sin(w - 1.8f), 6f); AbAlong("tail", 4, 25f, Vector3.up); bmTint = Rgba.White; bmHot = default(Rgba);
          for (int i = -1; i <= 1; i++) { float q = (0.7f + 0.3f * Mathf.Abs(Mathf.Sin(t * 10f + i * 2.1f))) * (1f + rage) * (i == 0 ? 1.15f : 0.85f); AbPut("flame", head.At(V3(-0.6f - 0.5f * Mathf.Abs(i), i * 1.9f, 17f)), head.X * 0.9f, head.Y * 0.9f, head.Way(V3(-0.35f, i * 0.12f, 0.93f)) * q); }
        }
        MsThingEnd(); } FormDone(g, mode);
    }
    void IcBrute(float t) {
      const float born = 0.46f, off = 0.9f, slam = 1.1f, s1 = 1.5f, s2 = 1.84f, end = 2.28f; V2 a = icHome + new V2(52f, 0f), c = icHome + IcSlam, stand = c - new V2(42f, 0f);
      for (int k = 0; k < 5; k++) { float u = RoL(t, 0.06f + 0.05f * k, 0.26f + 0.05f * k); if (t < born) IcImp(k, u <= 0f ? IcSeat3(k, t) : IcArc(IcSeat3(k, t), Ro(a, 16f + 7f * k), u, 30f), 0f, t, u <= 0f ? IcP.Cheer : u < 1f ? IcP.Reach : IcP.Hug, 1f, u < 1f ? 0.3f : t * 12f + k, 0f, 0.7f * RoL(t, 0.3f, born)); }
      if (t < born) EfPuff(a, 30f, 52f * RoS(t, 0.25f, born), IcHot.WithAlpha(0.8f * RoS(t, 0.25f, born)));
      if (t >= born && t < end) {
        float leap = RoL(t, off, slam), big = 2.1f * Mathf.Max(0.1f, MnSpring(RoL(t, born, born + 0.24f))) * (1f - 0.25f * RoL(t, end - 0.1f, end)), roar = RoS(t, 0.55f, 0.66f) * (1f - RoS(t, 0.78f, off)); V2 p = V2.Lerp(a, stand, leap); float z = 74f * 4f * leap * (1f - leap) * 0.8f;
        Vector3 hr = V3(9.6f, -9.4f, -2.4f), hl = V3(9.6f, 9.4f, -2.4f); float pitch = 0.14f, turn = 0f; hr = Vector3.Lerp(hr, V3(2f, -15f, 9f), roar); hl = Vector3.Lerp(hl, V3(2f, 15f, 9f), roar); pitch -= 0.35f * roar;
        float raise = RoS(t, 0.84f, 1.0f) * (1f - RoS(t, 1.03f, slam)), down = RoS(t, 1.03f, slam) * (1f - RoS(t, 1.24f, 1.4f)); hr = Vector3.Lerp(hr, V3(3f, -4f, 21f), raise); hl = Vector3.Lerp(hl, V3(3f, 4f, 21f), raise); pitch -= 0.3f * raise; hr = Vector3.Lerp(hr, V3(15f, -3f, -4f), down); hl = Vector3.Lerp(hl, V3(15f, 3f, -4f), down); pitch += 0.55f * down;
        float w1 = RoS(t, 1.32f, 1.43f) * (1f - RoS(t, 1.43f, 1.56f)), o1 = RoS(t, 1.43f, 1.56f) * (1f - RoS(t, 1.64f, 1.78f)), w2 = RoS(t, 1.64f, 1.77f) * (1f - RoS(t, 1.77f, 1.9f)), o2 = RoS(t, 1.77f, 1.9f) * (1f - RoS(t, 2.02f, 2.18f));
        hl = Vector3.Lerp(hl, V3(-2f, 17f, 4f), w1); hl = Vector3.Lerp(hl, V3(13f, -7f, 0f), o1); turn += 0.7f * w1 - 0.8f * o1; hr = Vector3.Lerp(hr, V3(-2f, -17f, 4f), w2); hr = Vector3.Lerp(hr, V3(13f, 7f, 0f), o2); turn += -0.7f * w2 + 0.8f * o2; pitch += 0.2f * (o1 + o2);
        IcDemon(Ro(p, Mathf.Max(0f, z)), 0f, big, t, hr, hl, pitch, turn, leap > 0f && leap < 1f ? 1f : 0.35f, 0.35f + 0.5f * roar + 0.3f * down); if (roar > 0f) { for (int i = 0; i < 2; i++) { float u = MathX.Fmod((t - 0.55f) * 5f + i * 0.5f, 1f); RoHoop(Ro(p + new V2(26f, 0f), 74f), 14f + 46f * u, 0f, MathX.Pi / 2f - 0.64f, 3f * (1f - u), IcHot.WithAlpha(roar * (1f - u)), 26); } }
        for (int i = 0; i < 2; i++) { float s = i == 0 ? 1.43f : 1.77f, u = RoL(t, s, s + 0.13f), f = 1f - RoL(t, s + 0.1f, s + 0.3f); if (u <= 0f || f <= 0f) continue; float st = i == 0 ? 1.15f : -1.15f, sw = (i == 0 ? -2.3f : 2.3f) * u; for (int j = 0; j < 3; j++) EfWave(p + new V2(4f, 0f), 62f + 13f * j, 13f * f, (j == 1 ? MmWhite : j == 0 ? IcHot : IcRed).WithAlpha(0.9f * f), 22, st, sw, 0.1f, 34f - 4f * j); }  // the claws' three rakes
      }
      IcPuff(Ro(a, 34f), 40f, t - born, 4); if (t > born && t < born + 0.3f) { float u = (t - born) / 0.3f; EfWave(a, 20f + 60f * RoOut(u, 0f, 1f), 40f * (1f - u), IcHot.WithAlpha(1f - u), 40); } if (t > 0.66f && t < slam) IcMark(c, 100f, RoL(t, 0.7f, slam), RoL(t, 0.66f, 0.76f)); MmHit(c, 100f, t - slam, 51, 1.1f); MmCrater(c, 82f, t - slam, RoL(t, IcEnd - 0.3f, IcEnd), 29);
      for (int i = 0; i < 2; i++) { float s = i == 0 ? s1 : s2; for (int k = 0; k < 5; k++) RoPop(IcOn(k, s, 24f), 20f, t - s); }
      IcPuff(Ro(stand, 40f), 46f, t - end, 9); if (t >= end) for (int k = 0; k < 5; k++) { float u = RoS(t, end + 0.02f * k, end + 0.4f + 0.02f * k); IcImp(k, u >= 1f ? IcSeat3(k, t) : IcArc(Ro(stand, 20f + 12f * k), IcSeat3(k, t), u, 46f), u < 1f ? MathX.Pi : 0f, t, u < 1f ? IcP.Cheer : IcP.Wait, 1f, u < 1f ? u * 6.28f : 0.12f); }  // and it's the five of them again
    }

    void DrawImpMock(float t0) { if (icLook == null) return; float t = icT; switch (icLook) { case "kick": IcKick(t); break; case "cling": IcCling(t); break; case "tower": IcTower(t); break; case "pit": IcDrag(t); break; case "swap": IcSwap(t); break; case "ring": IcRing(t); break; case "brute": IcBrute(t); break; default: foreach (var m in icOwn) if (game.Minions.ContainsKey(m.Id)) IcImp(m.Id - 700, Ro(m.Pos, IcHop(t, m.Id) * (m.Scale > 1f ? 1.4f : 1f)), m.Aim, t, m.Sent ? IcP.Reach : IcP.Wait, m.Scale, m.Sent ? 0.5f : 0.12f); break; } }
  }
}
static partial class Shot {
  static bool ImpClip(string name, Action frame) {
    var env = Environment.GetEnvironmentVariable("IMPMOCK"); if (env == null) return false;
    var q = env.Split(','); string look = q[0]; int every = q.Length > 1 ? int.Parse(q[1]) : 1, n = 0; var inv = System.Globalization.CultureInfo.InvariantCulture; const BindingFlags inst = BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance; var g = host.Game; g.Bot = false;
    g.Enemies.Clear(); g.Bullets.Clear(); g.Zones.Clear(); g.Orbs.Clear(); g.Coins.Clear(); g.Loots.Clear(); g.Patches.Clear(); g.Props.Clear(); g.Minions.Clear(); g.Effects.Clear(); g.RoomsUp = false; g.Layout = LayoutId.Open; g.LayoutAge = 5f;
    V2 home = new V2(640f, 460f); foreach (var p in g.Players.Values) { p.Stats = new Stats(); p.AegisT = 0f; foreach (var sl in p.Slots) sl.Id = AbilityId.None; if (p != me) p.Pos = p.Disp = new V2(150f, 820f); }
    me.Kit = Kit.Summoner; me.Role = Role.Dps; me.Def = Defs.Get(Role.Dps); me.Weapon = Defs.WeaponOf(WeaponId.ImpCaller); me.MaxHp = me.Hp = me.Def.Hp; me.Pos = me.Disp = home; me.Aim = 0f; bool today = look.StartsWith("now");
    ArenaApp.icLook = look; ArenaApp.icHome = ArenaApp.roHome = home; var spots = ArenaApp.IcFoes[look]; var foes = new List<Enemy>();
    foreach (var s in spots) { var e = (Enemy)typeof(Game).GetMethod("SpawnEnemyAt", inst).Invoke(g, new object[] { EnemyType.Grunt, home + s, 0f, 0, false }); e.SpawnT = 0f; e.Spawning = false; e.Pos = e.Disp = home + s; e.Ang = e.Facing = MathX.Pi; e.Hp = e.MaxHp = 1e6f; foes.Add(e); }
    var set = new Action<string, object>((k, v) => typeof(ArenaApp).GetField(k, f2).SetValue(app, v)); V2 cam = home + ArenaApp.IcLookAt[look]; Input.mousePosition = new Vector3(-400f, 360f, 0f); float zoom = float.Parse(Environment.GetEnvironmentVariable("IMPZOOM") ?? ArenaApp.IcZoom[look].ToString(inv), inv);
    var stops = ArenaApp.IcStops[look]; Func<float, float> script = real => { float t = real; for (int i = 0; i < stops.Length; i += 2) if (t > stops[i]) t = Mathf.Max(stops[i], t - stops[i + 1]); return t; }; float len = ArenaApp.IcEnd; for (int i = 1; i < stops.Length; i += 2) len += stops[i]; var steps = new List<string>(); float was = 0f;
    var only = Environment.GetEnvironmentVariable("IMPAT") == null ? null : Environment.GetEnvironmentVariable("IMPAT").Split(',').Select(v => (int)Math.Round(float.Parse(v, inv) * 60f)).ToList();
    for (int i = -60; i < len * 60f; i++) {
      float real = Mathf.Max(0f, i / 60f), t = script(real), dt = i <= 0 ? 1f / 60f : Mathf.Max(0f, t - was); was = t; ArenaApp.icT = t; g.State = MatchState.Fighting; g.Effects.Clear(); me.InvulnT = 0f; me.Flash = 0f; me.Hp = me.MaxHp; me.Pos = me.Disp = home + ArenaApp.IcBody(t); me.Aim = ArenaApp.IcAim(t); me.AimAt = me.Pos + V2.FromAngle(me.Aim) * 220f;
      if (today) app.IcToday(me, t);
      for (int k = 0; k < foes.Count; k++) { var e = foes[k]; bool fl, st; float an; Vector3 at = ArenaApp.IcFoe(k, t, out fl, out st, out an);
        e.Pos = e.Disp = home + new V2(at.x, at.y); e.Ang = e.Facing = an; e.StunT = st ? 0.3f : 0f; e.FireT = 99f; e.AirFrom = 0f; e.AirMax = 0.96f; e.AirT = at.z <= 0.3f ? 0f : 0.96f * (1f - Mathf.Asin(Mathf.Clamp01(at.z / 60.8f)) / MathX.Pi); e.Flash = fl ? 0.1f : 0f; }
      Time.time += dt; Time.unscaledTime += dt; Time.deltaTime = Time.unscaledDeltaTime = dt; Time.frameCount++; V2 shake = V2.Zero; var sh = ArenaApp.IcShakes[look]; for (int k = 0; k < sh.Length; k += 2) { float a = t - sh[k]; if (a >= 0f && a < 0.25f) shake += V2.FromAngle(real * 95f + k) * (sh[k + 1] * (1f - a / 0.25f) * 0.6f); }
      set("camZoom", zoom); set("camFocus", (Environment.GetEnvironmentVariable("IMPBODY") == "1" ? me.Pos + new V2(6f, -10f) : cam) + shake); set("tdLean", V2.Zero); set("aimLine", false); set("trauma", 0f);
      if (i >= 0 && (only != null ? only.Contains(i) : i % every == 0)) { GpuRecord(name + "-" + n++.ToString("000"), true, frame); steps.Add(Environment.GetEnvironmentVariable("IMPLABEL") == "1" ? t.ToString("0.00", inv) : ""); } else { Graphics.Card = (m, x, y, z) => { }; frame(); Graphics.Card = null; }
      GL.Tris.Clear(); GUI.Log.Clear();
    }
    File.WriteAllLines(name + ".steps", steps); Console.Error.WriteLine("{0} frames", n); Environment.Exit(0); return true;
  }
}
