using System; using System.Collections.Generic; using System.IO; using System.Linq; using System.Reflection; using Arena; using UnityEngine;
// FANMOCK=<look>[,<every>[,<from>,<to>]] (GPU=1 VIEW=3d; fanmock.sh runs it): the Spirit Fan's rework acted out by the real figure, ally and enemies in the real arena, with the
// game's 3D draw code (Docs/SpiritFanRework.md says what each look is). A mockup: no rules are played. Fire: updraft, weasel, flock. Alt: great, screen, glide, crane.
// `today` and `today-alt` are the weapon as it is, played by the game on the same spots. The game has none of the rest: fanmock.sh compiles copies of a few of its files that call
// DrawFanMock and FnPlay. The eases, hoops, shafts and the healed ally are the Radiant Orb mockup's (ShotOrbMock.cs, Ro...).
namespace Arena {
  public partial class ArenaApp {
    public static string fnLook; public static bool fnStage; public static float fnT; public static V2 fnHome; static KtClip fnClip; static float fnU = 1f;
    static readonly Rgba FnCore = new Rgba(0.93f, 1f, 0.97f), FnHot = new Rgba(0.6f, 1f, 0.82f), FnMid = new Rgba(0.2f, 0.84f, 0.62f), FnDeep = new Rgba(0.04f, 0.42f, 0.36f), FnGold = new Rgba(1f, 0.85f, 0.46f), FnDust = new Rgba(0.55f, 0.66f, 0.62f),
      FnPaper = new Rgba(0.98f, 0.95f, 0.86f), FnInk = new Rgba(0.06f, 0.13f, 0.13f), FnRed = new Rgba(1f, 0.3f, 0.22f), FnSteel = new Rgba(0.9f, 0.97f, 1f), FnSky = new Rgba(0.42f, 0.82f, 1f);
    static Vector3 FnAt(float x, float y, float z) => new Vector3(fnHome.X + x, fnHome.Y + y, Mathf.Max(0.5f, z));
    static Vector3 FnAt(Vector3 p) => FnAt(p.x, p.y, p.z);

    // ---- what the body does (NinjaMoves.cs's language: h the fan hand, b the way the fan points, l the left, y the turn, u off the floor, c down, n bowed, w twisted, R L the feet)
    static readonly Dictionary<string, string> FnClips = new Dictionary<string, string> {
      ["updraft"] = "h 0 13 15 33,.07 24 6 31,.13 28 0 28,.24 6 20 34,.34 -9 22 42,.46 -6 20 30,.54 -6 17 12,.6 6 14 8,.68 22 6 24,.76 12 3 54,.86 5 5 60,1.06 4 6 59,1.16 -2 10 52,1.28 -7 6 60,1.36 10 1 58,1.42 27 1 12,1.62 26 1 11,1.95 15 12 28"
        + "|b 0 -10 20,.07 0 10,.13 0 -4,.24 80 20,.34 150 50,.46 150 0,.54 140 -40,.6 60 -50,.68 0 -5,.76 0 60,.86 0 88,1.06 0 84,1.16 0 96,1.28 0 130,1.36 0 70,1.42 0 -16,1.62 0 -16,1.95 -5 12"
        + "|l 0 -2 -25 33,.13 -10 -18 32,.34 20 -6 34,.54 16 -12 20,.68 -8 -20 24,.86 -6 -22 30,1.16 4 -10 46,1.28 -5 -5 60,1.36 10 -3 58,1.42 25 -4 13,1.62 24 -4 12,1.95 -2 -22 30"
        + "|y 0 0,.13 -18,.34 42,.54 48,.68 -24,.9 -360,1.42 -360|u .5 0,.68 5,.86 3,1.1 0,1.18 4,1.3 30,1.36 28,1.42 0|c 0 0,.13 4,.34 6,.54 12,.68 1,.86 -3,1.06 -2,1.16 9,1.28 -3,1.42 13,1.62 12,1.95 2|n 0 4,.13 18,.34 -10,.54 30,.68 6,.86 -12,1.16 10,1.28 -18,1.42 44,1.62 38,1.95 6"
        + "|w 0 0,.13 -20,.34 36,.54 30,.68 -24,.86 0|R 0 0 1.5 0,.13 -8 6 0,.34 -10 8 0,.54 -8 9 0,.68 -3 4 0,.86 0 3 0,1.16 -4 6 0,1.3 -10 6 8,1.42 -10 8 0,1.62 -10 8 0,1.95 0 2 0|L 0 5 -4 10,.13 12 -6 0,.34 8 -8 0,.54 9 -8 0,.68 5 -5 2,.86 4 -4 12,1.06 4 -4 12,1.16 5 -6 0,1.3 6 -7 10,1.42 14 -9 0,1.62 14 -9 0,1.95 6 -4 6",
      ["weasel"] = "h 0 13 15 33,.06 -8 20 16,.12 20 10 10,.17 25 -4 14,.28 14 -16 24,.5 2 -18 26,.56 -2 -19 22,.63 18 -4 34,.7 16 16 48,.82 2 24 46,1 -2 22 40,1.08 4 -12 30,1.18 26 0 30,1.3 26 4 30,1.6 24 6 30,2 24 8 34,2.14 26 2 34,2.24 6 12 44,2.35 12 14 36"
        + "|b 0 -10 20,.06 140 -10,.12 30 -10,.17 -20 -5,.28 -80 10,.5 -100 10,.56 -120 -10,.63 -10 10,.7 70 40,.82 120 60,1 120 50,1.08 -90 10,1.18 0 0,1.6 0 5,2 0 10,2.14 0 30,2.24 60 70,2.35 20 30"
        + "|l 0 -2 -25 33,.12 -10 -18 30,.28 -6 -20 26,.56 8 -16 30,.63 -10 -16 26,.82 4 -20 34,1.08 -6 -16 30,1.18 -10 -20 28,1.6 -8 -22 34,2.14 -2 -24 34|y 0 0,.06 30,.12 0,.2 -24,.5 -30,.56 -40,.63 0,.72 36,1 30,1.18 -360,2.35 -360|u .52 0,.63 8,.74 0,1 0,1.08 6,1.18 0"
        + "|c 0 0,.06 9,.12 12,.28 10,.5 6,.63 0,.74 4,1 3,1.18 7,1.6 5,2.14 2,2.35 0|n 0 4,.06 22,.12 32,.28 22,.5 16,.63 -4,.74 4,1.18 20,1.6 12,2.14 4|w 0 0,.06 30,.12 -14,.28 -26,.56 -34,.63 8,.74 30,1 24,1.18 -16,1.6 -10,2.14 0"
        + "|R 0 0 1.5 0,.06 -6 8 0,.12 -12 9 0,.5 -8 7 0,.63 -4 5 6,.74 -6 7 0,1.18 -11 6 0,1.6 -10 6 0,2.35 0 1.5 0|L 0 5 -4 10,.06 8 -7 4,.12 14 -8 0,.5 10 -6 0,.63 6 -6 8,.74 10 -7 0,1.18 13 -6 0,1.6 12 -6 0,2.2 8 -5 0,2.35 5 -4 9",
      ["flock"] = "h 0 13 15 33,.06 2 -14 30,.13 22 4 32,.24 16 20 40,.42 6 20 36,.5 -2 18 26,.58 22 2 30,.7 14 -16 36,.88 8 -14 34,.98 12 -8 18,1.12 16 8 52,1.24 4 24 50,1.6 2 25 44,1.9 12 16 34"
        + "|b 0 -10 20,.06 -100 20,.13 0 10,.24 70 40,.42 90 30,.5 130 0,.58 0 5,.7 -70 30,.88 -80 10,.98 -60 -30,1.12 20 60,1.24 90 50,1.6 95 30,1.9 0 20|l 0 -2 -25 33,.13 -8 -20 36,.24 -4 -24 42,.58 -8 -18 30,.7 -6 -22 44,.98 12 6 18,1.12 8 -10 50,1.24 4 -25 50,1.6 2 -26 44,1.9 -2 -25 33"
        + "|y 0 0,.06 -24,.13 0,.24 20,.5 26,.58 0,.7 -22,.88 -10,.98 30,1.3 -360,1.9 -360|u .08 0,.16 5,.28 0,.5 0,.6 5,.72 0,.98 0,1.14 20,1.28 15,1.42 0|c 0 0,.06 5,.13 0,.24 -1,.5 5,.58 0,.7 -1,.98 11,1.12 -3,1.3 0,1.42 6,1.9 0|n 0 4,.06 14,.13 6,.24 -4,.5 14,.58 8,.7 -2,.98 26,1.12 -10,1.42 8,1.9 4|w 0 0,.06 -24,.13 6,.24 26,.5 24,.58 -4,.7 -26,.98 -20,1.12 10,1.6 0"
        + "|R 0 0 1.5 0,.98 -4 4 0,1.14 -2 4 6,1.42 -3 4 0,1.9 0 1.5 0|L 0 5 -4 10,.24 -7 -4 12,.5 4 -4 4,.7 -7 -4 12,.98 6 -5 0,1.14 7 -6 14,1.3 -6 -5 12,1.42 5 -5 2,1.9 5 -4 10",
      ["great"] = "h 0 13 15 33,.12 8 16 20,.26 2 12 56,.44 -2 14 57,.56 -12 20 38,.64 14 16 30,.72 22 -6 28,.82 4 -20 28,1.2 0 -20 28,1.5 12 6 32|b 0 -10 20,.12 40 -10,.26 60 70,.44 80 74,.56 130 32,.64 50 24,.72 -30 20,.82 -110 18,1.2 -116 10,1.5 -10 20"
        + "|l 0 -2 -25 33,.12 10 -12 20,.26 4 -4 50,.44 0 4 52,.56 -4 12 36,.64 12 8 28,.72 16 -12 27,.82 0 -22 30,1.2 -4 -24 32,1.5 -2 -25 33|y 0 0,.12 10,.44 24,.56 54,.72 -30,.82 -58,1.2 -54,1.5 0|u .12 0,.26 3,.44 3,.52 0"
        + "|c 0 0,.12 10,.26 -2,.44 -2,.56 9,.72 12,.82 11,1.2 9,1.5 0|n 0 4,.12 16,.26 -12,.44 -14,.56 -4,.72 30,.82 22,1.2 16,1.5 4|w 0 0,.44 14,.56 32,.72 -18,.82 -34,1.2 -30,1.5 0|R 0 0 1.5 0,.12 -4 7 0,.44 -4 7 0,.56 -13 9 0,.66 -2 13 4,.74 9 11 0,1.2 9 11 0,1.5 0 1.5 0|L 0 5 -4 10,.12 6 -7 0,.44 7 -7 0,.56 13 -8 0,.74 -4 -11 0,1.2 -4 -11 0,1.5 5 -4 9",
      ["screen"] = "h 0 13 15 33,.07 4 -10 30,.14 24 2 26,.3 18 2 26,1.3 18 2 26,1.4 15 2 32,1.52 9 3 34,1.6 -6 20 42,1.68 24 6 30,1.78 18 -14 28,2 14 -12 28,2.2 13 12 33|b 0 -10 20,.07 -90 30,.14 0 10,.3 0 30,1.3 0 30,1.52 0 70,1.6 130 50,1.68 0 0,1.78 -70 0,2 -70 5,2.2 -10 20"
        + "|l 0 -2 -25 33,.07 6 -18 30,.14 22 -6 22,.3 17 -7 22,1.3 17 -7 22,1.4 15 -3 32,1.52 9 -2 34,1.6 14 -12 32,1.68 -8 -18 26,2 -8 -20 28,2.2 -2 -25 33|y 0 0,.07 -20,.14 0,1.52 0,1.6 40,1.68 -10,1.78 -34,2 -28,2.2 0|u .07 0,.1 3,.14 0"
        + "|c 0 0,.14 12,.3 11,1.3 11,1.4 6,1.52 2,1.6 4,1.68 10,2 7,2.2 0|n 0 4,.14 26,.3 20,1.3 20,1.52 0,1.6 -10,1.68 30,2 18,2.2 4|w 0 0,1.52 0,1.6 30,1.68 -16,1.78 -30,2.2 0|R 0 0 1.5 0,.14 -14 8 0,1.3 -14 8 0,1.52 -4 5 0,1.6 -10 7 0,1.68 -14 8 0,2.2 0 1.5 0|L 0 5 -4 10,.14 11 -8 0,1.3 11 -8 0,1.52 5 -5 0,1.68 14 -7 0,2 12 -6 0,2.2 5 -4 9",
      ["glide"] = "h 0 13 15 33,.07 0 18 40,.14 25 4 9,.24 6 20 40,.32 -4 25 38,.5 2 26 44,.7 -4 25 36,.86 4 20 46,.98 0 20 54,1.1 22 8 12,1.35 20 8 14,1.7 13 15 33|b 0 -10 20,.07 90 60,.14 0 -40,.98 90 60,1.1 0 -10,1.35 0 -6,1.7 -10 20|e .13 0,.15 1,.96 1,.98 0"
        + "|l 0 -2 -25 33,.14 -12 -16 30,.24 6 -20 42,.32 4 -25 42,.5 -3 -26 36,.7 4 -25 44,.86 2 -20 46,1.1 -12 -18 28,1.35 -8 -20 28,1.7 -2 -25 33|y .14 0,.26 62,.5 50,.7 72,.84 60,1.08 360,1.7 360|u .14 0,.2 17,.28 8,.5 10,.66 8,.84 9,.94 34,1.02 24,1.1 0"
        + "|c 0 0,.07 4,.14 11,.2 -2,.28 11,.5 8,.7 11,.84 12,.94 -3,1.1 13,1.35 11,1.7 0|n 0 4,.14 34,.2 10,.3 12,.5 6,.7 16,.84 20,.94 0,1.1 36,1.35 28,1.7 4|s .26 0,.4 -12,.62 12,.84 0|w .14 0,.3 -26,.84 -26,1 0|R 0 0 1.5 0,.14 -10 7 0,.28 -11 4 0,.84 -11 4 0,.94 -5 5 8,1.1 -12 8 0,1.35 -12 8 0,1.7 0 1.5 0|L 0 5 -4 10,.14 12 -6 0,.28 12 -4 0,.84 12 -4 0,.94 7 -5 11,1.1 14 -8 0,1.35 13 -8 0,1.7 5 -4 9",
      ["crane"] = "h 0 13 15 33,.1 9 -8 34,.24 7 -10 36,.33 20 2 30,.42 8 17 59,.54 0 26 50,.7 -2 27 38,.86 0 26 52,1.02 -2 27 40,1.2 0 26 50,1.6 11 17 35|b 0 -10 20,.1 -60 60,.24 -70 70,.33 0 20,.42 20 84,.54 90 40,.7 90 0,.86 90 40,1.02 90 5,1.2 90 40,1.6 0 25"
        + "|l 0 -2 -25 33,.1 11 6 24,.24 9 8 20,.33 16 -6 30,.42 8 -17 59,.54 0 -26 50,.7 -2 -27 38,.86 0 -26 52,1.02 -2 -27 40,1.2 0 -26 50,1.6 -2 -25 33|y 0 0,.24 -24,.36 0|u .26 0,.4 13,.54 5,.7 2,.86 5,1.02 2,1.2 3,1.4 0"
        + "|c 0 0,.1 8,.24 14,.34 0,.42 -4,.7 1,.86 -2,1.02 1,1.6 0|n 0 4,.24 30,.34 6,.42 -16,.7 2,.86 -6,1.02 2,1.6 4|w 0 0,.24 -24,.36 0|R 0 0 1.5 0,.1 -8 7 0,.24 -10 7 0,.4 0 1.5 0|L 0 5 -4 10,.1 9 -7 0,.24 11 -7 0,.42 6 -3 15,1.2 6 -3 15,1.6 5 -4 10" };

    /// NinjaMoves.cs, before it works out the pose: this look's move, at its own time.
    bool FnPlay(NjBody b, float now) {
      if (fnLook == null || b.Weapon != WeaponId.SpiritFan) return false;
      if (fnClip == null) fnClip = new KtClip(FnClips[fnLook]);
      b.Kind = 1; b.Clip = fnClip; b.At = now - fnT; b.Set = now - 9f; b.Into = 0.035f; b.Alt = false; b.Run = 0f; return true;
    }

    // ---- when and where
    public static float FnEnd => fnLook == "updraft" ? 2.3f : fnLook == "weasel" ? 2.65f : fnLook == "flock" ? 2.5f : fnLook == "great" ? 1.9f : fnLook == "screen" ? 2.55f : fnLook == "glide" ? 2.1f : 2.1f;
    /// Hit-stops and shakes: when, how much.
    public static float[] FnStops => fnLook == "updraft" ? new[] { 0.16f, 0.02f, 0.68f, 0.03f, 1.42f, 0.09f } : fnLook == "weasel" ? new[] { 0.74f, 0.03f, 0.85f, 0.025f, 0.96f, 0.025f, 1.07f, 0.025f } : fnLook == "great" ? new[] { 0.68f, 0.09f } : fnLook == "screen" ? new[] { 1.69f, 0.07f } :
      fnLook == "glide" ? new[] { 1.1f, 0.07f } : fnLook == "crane" ? new[] { 0.38f, 0.05f } : new float[0];
    public static float[] FnShakes => fnLook == "updraft" ? new[] { 0.16f, 2f, 0.68f, 4f, 1.42f, 11f } : fnLook == "weasel" ? new[] { 0.74f, 3f, 0.85f, 3f, 0.96f, 3f, 1.07f, 3f, 1.18f, 3f } : fnLook == "flock" ? new[] { 1.66f, 3f } : fnLook == "great" ? new[] { 0.44f, 3f, 0.68f, 11f } :
      fnLook == "screen" ? new[] { 0.14f, 4f, 1.69f, 8f } : fnLook == "glide" ? new[] { 0.14f, 3f, 1.1f, 8f } : fnLook == "crane" ? new[] { 0.38f, 6f } : new float[0];
    public static readonly Dictionary<string, V2> FnLookAt = new Dictionary<string, V2> { ["updraft"] = new V2(112f, -22f), ["weasel"] = new V2(112f, -22f), ["flock"] = new V2(112f, -22f), ["great"] = new V2(110f, -16f), ["screen"] = new V2(110f, -10f), ["glide"] = new V2(150f, -10f), ["crane"] = new V2(190f, -26f) };
    public static readonly Dictionary<string, V2> FnAllyAt = new Dictionary<string, V2> { ["updraft"] = new V2(66f, 76f), ["weasel"] = new V2(66f, 76f), ["flock"] = new V2(66f, 76f), ["great"] = new V2(64f, 78f), ["screen"] = new V2(-42f, 34f), ["glide"] = new V2(118f, 74f), ["crane"] = new V2(128f, 66f) };
    public static float[] FnHeals => fnLook == "updraft" ? new[] { 1.48f } : fnLook == "weasel" ? new[] { 1.62f } : fnLook == "flock" ? new[] { 0.62f, 1.08f, 1.72f } : fnLook == "great" ? new[] { 0.72f } : fnLook == "screen" ? new[] { 0.5f, 0.9f, 1.3f } : fnLook == "glide" ? new[] { 0.55f, 0.95f } : fnLook == "crane" ? new[] { 0.66f } : new float[0];
    /// The body's own way: surfing its fan, and blown back by the big ones.
    public static V2 FnBody(float t) => fnLook == "glide" ? FnSurf(t) : new V2(fnLook == "great" ? -9f * RoOut(t, 0.68f, 0.95f) : fnLook == "crane" ? -6f * RoOut(t, 0.36f, 0.6f) : fnLook == "screen" ? 10f * RoS(t, 1.6f, 1.68f) : fnLook == "updraft" ? 10f * RoS(t, 1.2f, 1.42f) : 0f, 0f);
    static V2 FnSurf(float t) { float u = Mathf.Lerp(RoL(t, 0.16f, 0.9f), RoS(t, 0.16f, 0.9f), 0.5f), x = 268f * u + 26f * RoL(t, 0.9f, 1.1f); return new V2(x, -26f * Mathf.Sin(u * MathX.Tau) * (1f - 0.15f * u)); }
    static readonly V2[] FnPack = { new V2(118f, -44f), new V2(168f, 6f), new V2(126f, 44f), new V2(212f, -34f), new V2(222f, 40f) };
    public static readonly Dictionary<string, V2[]> FnFoes = new Dictionary<string, V2[]> {
      ["updraft"] = FnPack, ["weasel"] = FnPack, ["flock"] = FnPack, ["great"] = new[] { new V2(92f, -62f), new V2(140f, 2f), new V2(112f, 54f), new V2(178f, -46f), new V2(30f, -92f) }, ["screen"] = new[] { new V2(258f, -60f), new V2(290f, 0f), new V2(262f, 56f) },
      ["glide"] = new[] { new V2(96f, -30f), new V2(158f, -8f), new V2(206f, 30f), new V2(262f, -34f), new V2(300f, 32f) }, ["crane"] = new[] { new V2(130f, -46f), new V2(196f, 4f), new V2(258f, -36f), new V2(306f, 30f) } };
    static Vector3 FnFly(Vector3 at, V2 by, float t, float t0, float high, float over = 0.5f) => at + new Vector3(by.X, by.Y, 0f) * RoOut(t, t0, t0 + over) + new Vector3(0f, 0f, high * Mathf.Sin(MathX.Pi * RoL(t, t0, t0 + over * 0.9f)));
    static readonly V2 FnEye = new V2(150f, 2f);  // where the Updraft's whirlwind stands
    /// Where enemy k is (z: off the floor), and what of it is lit.
    public static Vector3 FnFoe(int k, float t, out bool flash, out bool stun) {
      V2 s = FnFoes[fnLook][k]; var p = new Vector3(s.X, s.Y, 0f); float fl = 99f; stun = false; Action<float> hit = at => { if (t >= at) fl = Mathf.Min(fl, t - at); };
      switch (fnLook) {
        case "updraft": {
          V2 d = s - FnEye; float pull = RoS(t, 0.14f, 0.4f), a0 = d.Angle, up = RoOut(t, 0.66f, 0.94f), turn = 7.5f * Mathf.Max(0f, Mathf.Min(t, 1.36f) - 0.66f), r = Mathf.Lerp(d.Length, 20f + 3f * k, pull); hit(0.16f + d.Length * 0.0006f);
          V2 o = FnEye + V2.FromAngle(a0 + turn * 1.0f) * (r + 8f * up); p = new Vector3(o.X, o.Y, 0f); if (t > 0.66f) { hit(0.68f); p.z = (46f + 7f * (k % 3)) * up + 3f * Mathf.Sin(t * 9f + k * 2f) * up; }
          stun = t > 0.66f; if (t > 1.37f) p.z *= 1f - RoL(t, 1.37f, 1.42f); hit(1.42f); if (t > 1.42f) { p.z = 0f; V2 w = V2.FromAngle(a0 + turn); p = FnFly(p, w * 44f, t, 1.42f, 16f, 0.42f); } break; }
        case "weasel": {
          p = FnFly(p, new V2(5f, 0f), t, FnTrip[k], 15f, 0.3f); hit(FnTrip[k]); stun = t > FnTrip[k] + 0.1f; float c = FnCutAt[k]; hit(c); p = FnFly(p, new V2(16f, k % 2 == 0 ? -9f : 9f), t, c, 12f, 0.3f); float n = FnNip(k); hit(n); p = FnFly(p, new V2(12f, 0f), t, n, 8f, 0.28f); break; }
        case "flock": foreach (var f in FnFlock) if (f.Foe == k) { hit(f.To); p = FnFly(p, new V2(5f + 7f * (f.Wave == 2 ? 1f : 0f), 0f), t, f.To, f.Wave == 2 ? 9f : 3f, 0.24f); } break;
        case "great": { float at = 0.64f + 0.1f * Mathf.Clamp01((1.3f - s.Angle) / 2.9f); hit(at); V2 d = s.Normalized(); p = FnFly(p, d * 104f, t, at, 46f, 0.62f); stun = t > at + 0.3f; break; }
        case "screen": { float at = 1.69f + (s.Length - 30f) / 760f; hit(at); p = FnFly(p, s.Normalized() * 58f, t, at, 30f, 0.5f); stun = t > at; p.x -= 3f * Mathf.Sin(MathX.Pi * RoL(t, FnShotAt(k) - 0.36f, FnShotAt(k) - 0.2f)); break; }
        case "glide": { float at = FnPass(s.X); hit(at); if (t > at) p = FnFly(p, new V2(40f, (s.Y > FnSurf(at).Y ? 1f : -1f) * 46f), t, at, 38f, 0.5f); stun = t > at; if ((s - FnSurf(1.1f)).Length < 74f) hit(1.1f); break; }
        case "crane": { float at = FnCraneAtX(s.X); hit(at); float e = RoOut(t, at, at + 0.55f); p.x += 74f * e; p.y += (s.Y >= 0f ? 9f : -9f) * e; p.z = 50f * Mathf.Sin(MathX.Pi * RoL(t, at, at + 0.55f)); stun = t > at; break; }
      }
      flash = fl < 0.1f; return p;
    }

    // ---- pieces
    void FnGlow(V2 c, float r, float a, Rgba col) { if (a <= 0.01f) return; EfBegin(c); EfDown(); FanGradient(c, r, col.WithAlpha(a), col.WithAlpha(0f), 32); EfUp(); EfEnd(); }
    /// A ribbon of wind along a way from `a` to `b` of it: thin ends, a bright heart.
    void FnRib(Func<float, Vector3> way, float a, float b, int n, float w, float al, Rgba col) {
      if (al <= 0.01f || b - a < 0.001f) return; Vector3 q = way(a); for (int i = 1; i <= n; i++) { float u0 = (i - 1f) / n, u1 = i / (float)n; Vector3 p = way(Mathf.Lerp(a, b, u1)); float s0 = Mathf.Sin(MathX.Pi * Mathf.Pow(u0, 1.5f)), s1 = Mathf.Sin(MathX.Pi * Mathf.Pow(u1, 1.5f));
        q.z = Mathf.Max(0.6f, q.z); p.z = Mathf.Max(0.6f, p.z); EfStick(q, p, w * s0 + 0.3f, w * s1 + 0.3f, col.WithAlpha(0.55f * al * s0), col.WithAlpha(0.55f * al * s1)); EfStick(q, p, w * 0.36f * s0 + 0.2f, w * 0.36f * s1 + 0.2f, FnCore.WithAlpha(0.95f * al * s0), FnCore.WithAlpha(0.95f * al * s1)); q = p; }
    }
    void FnMote(Vector3 p, float s, float a, Rgba col) { if (a <= 0.01f || s < 0.2f) return; p.z = Mathf.Max(1f, p.z); for (int k = 0; k < 2; k++) { Vector3 d = RoFace(k * MathX.Pi / 2f + p.x * 0.3f) * (s * 1.7f); EfStick(p - d, p + d, s * 0.7f, s * 0.7f, FnCore.WithAlpha(a), col.WithAlpha(a)); } }
    /// A feather or a leaf: two thin halves, turning.
    void FnLeaf(Vector3 p, float way, float s, float a, Rgba col) { if (a <= 0.01f) return; p.z = Mathf.Max(1f, p.z); Vector3 d = RoFace(way) * s, n = RoFace(way + MathX.Pi / 2f) * (s * 0.34f); EfSolidAt(RoXY(p)); Color c = EfInk(col.WithAlpha(a)), e = EfInk(FnCore.WithAlpha(a)); EfTriCam(EfCam(p - d), EfCam(p + n), EfCam(p + d), c, e, c); EfTriCam(EfCam(p - d), EfCam(p - n), EfCam(p + d), c, c, e); EfSolidDone(); }
    void FnPuff(V2 c, float z, float r, float a) { if (a > 0.01f) EfPuff(c, z, r, FnDust.WithAlpha(a)); }
    /// A hit: a clap of jade light and the air thrown off it.
    void FnHit(Vector3 p, float r, float age, Rgba col) {
      if (age < 0f || age > 0.2f) return; float k = age / 0.2f; EfPuff(RoXY(p), p.z, r * 0.8f * (1f - k), col.WithAlpha(0.9f)); RoHoop(p, r * (0.4f + 1.1f * RoOut(k, 0f, 1f)), 0f, MathX.Pi / 2f - 0.64f, 2.8f * (1f - k) + 0.4f, FnCore.WithAlpha(1f - k), 18);
      for (int i = 0; i < 7; i++) { Vector3 d = RoFace(i * MathX.Tau / 7f + p.x); EfStick(p + d * (r * (0.5f + 1.1f * k)), p + d * (r * (0.8f + 1.7f * RoOut(k, 0f, 1f))), 2.8f * (1f - k), 0.4f, FnCore.WithAlpha(1f - k), col.WithAlpha(1f - k)); }
    }
    /// A cut of wind: a crescent through `p`, along the way `a` in the plane that faces the camera.
    void FnSlash(Vector3 p, float a, float r, float age, Rgba col) {
      if (age < 0f || age > 0.22f) return; float k = age / 0.22f, f = 1f - k * k; Vector3 x = RoFace(a), y = RoFace(a + MathX.Pi / 2f); const int n = 14; float grow = RoOut(k, 0f, 0.45f); EfSolidAt(RoXY(p)); Color rim = EfInk(FnCore.WithAlpha(f)), mid = EfInk(col.WithAlpha(0.95f * f)), none = EfInk(col.WithAlpha(0f));
      Func<float, float, Vector3> at = (u, w) => { float g = (u - 0.5f) * 2.5f; return EfCam(p + x * (Mathf.Sin(g) * r * 1.15f) + y * ((Mathf.Cos(g) - 0.62f) * r * 0.9f - w * r * 0.42f * Mathf.Cos((u - 0.5f) * MathX.Pi))); };
      for (int i = 0; i < n; i++) { float u0 = i / (float)n * grow, u1 = (i + 1f) / n * grow; EfQuadCam(at(u0, 0f), at(u1, 0f), at(u1, 0.45f), at(u0, 0.45f), rim, rim, mid, mid); EfQuadCam(at(u0, 0.45f), at(u1, 0.45f), at(u1, 1f), at(u0, 1f), mid, mid, none, none); } EfSolidDone();
    }
    /// Air let go on the floor: rings, dust, streaks, and the print of an open fan where it lands.
    void FnBurst(V2 at, float R, float age, int seed, bool print = false) {
      if (age < 0f || age > 0.95f) return; float e = RoOut(age, 0f, 0.32f), k = RoL(age, 0f, 0.42f), f = 1f - RoL(age, 0.12f, 0.95f);
      EfBegin(at); EfDown(); FanGradient(at, R * Mathf.Min(1f, e * 1.3f), FnHot.WithAlpha(0.55f * f), FnMid.WithAlpha(0.1f * f), 44);
      if (print) { const int n = 24; for (int i = 0; i < n; i++) { V2 d = V2.FromAngle(i * MathX.Tau / n), d1 = V2.FromAngle((i + 1) * MathX.Tau / n); float r1 = R * e; if (i % 2 == 0) VQuad(at + d * (r1 * 0.3f), FnCore.WithAlpha(0.3f * f), at + d1 * (r1 * 0.3f), FnCore.WithAlpha(0.3f * f), at + d1 * (r1 * 0.94f), FnHot.WithAlpha(0.26f * f), at + d * (r1 * 0.94f), FnHot.WithAlpha(0.26f * f)); Line(at + d * (r1 * 0.3f), at + d * (r1 * 0.97f), 1.6f, FnCore.WithAlpha(0.75f * f)); } Arc(at, R * 0.3f * e, 2.4f, FnGold.WithAlpha(0.9f * f), 40); Arc(at, R * 0.72f * e, 1.4f, FnCore.WithAlpha(0.6f * f), 48); }
      Arc(at, R * e, 3f, (print ? FnGold : FnCore).WithAlpha(0.9f * f), 56); EfUp();
      if (k < 1f) { EfWave(at, R * e, 44f * (1f - k) + 4f, FnHot.WithAlpha(0.85f * (1f - k)), 52, 0f, MathX.Tau, 0.7f); EfWave(at, R * 0.6f * e, 62f * (1f - k), FnMid.WithAlpha(0.55f * (1f - k)), 44, 0f, MathX.Tau, 0.5f); } EfEnd();
      for (int i = 0; i < 18; i++) { float an = (i + 0.6f * RoH(i + seed)) * MathX.Tau / 18f, v = RoL(age, 0f, 0.55f + 0.3f * RoH(i + seed + 3)); FnPuff(at + V2.FromAngle(an) * (R * (0.45f + 0.75f * RoOut(v, 0f, 1f))), 5f + 16f * v, 8f + 15f * v, 0.34f * (1f - v)); }
      for (int i = 0; i < 16; i++) { float an = (i + 0.7f * RoH(i + seed + 9)) * MathX.Tau / 16f, far = R * (0.8f + 0.5f * RoH(i + seed + 80)); if (k >= 1f) break; V2 d = V2.FromAngle(an), s = d.Orthogonal(); Func<float, Vector3> o = u => Ro(at + d * (far * u) + s * (22f * u * u), 6f + 20f * RoH(i + seed + 40) * u); FnRib(o, e * (0.15f + 0.75f * k), e, 5, 5f * (1f - k), 1f - k, FnHot); }
    }
    /// The fan, big: pleats of spirit paper round `o`, out along `along` and `side`, open `half` radians each way.
    void FnFan(Vector3 o, Vector3 along, Vector3 side, float R, float half, float al, bool solid = false, int n = 14, float floor = 0.6f) {
      if (al <= 0.01f || R < 1f) return; Vector3 up = Vector3.Cross(along, side).normalized; Func<int, float, Vector3> at = (i, r) => { float a = -half + 2f * half * i / n; Vector3 p = o + (along * Mathf.Cos(a) + side * Mathf.Sin(a)) * (R * r) + up * ((i % 2 == 0 ? 1f : -1f) * R * 0.035f * r); p.z = Mathf.Max(floor, p.z); return p; };
      float op = solid ? 0.96f : 0.78f; Rgba lite = FnPaper.Mix(FnHot, solid ? 0.25f : 0.5f), dark = FnHot.Mix(FnMid, solid ? 0.25f : 0.5f);
      for (int i = 0; i < n; i++) {
        Rgba c = i % 2 == 0 ? lite : dark, c0 = c.Mix(FnMid, 0.45f); float m = (i + 0.5f) / n * 2f - 1f; Vector3 mid = (at(i, 0.7f) + at(i + 1, 0.7f)) * 0.5f; EfSolidAt(RoXY(mid)); Color a0 = EfInk(c0.WithAlpha(op * 0.75f * al)), a1 = EfInk(c.WithAlpha(op * al));
        EfQuadCam(EfCam(at(i, 0.3f)), EfCam(at(i + 1, 0.3f)), EfCam(at(i + 1, 1f)), EfCam(at(i, 1f)), a0, a0, a1, a1);
        float sun = 0.05f - m * m * 0.55f; if (sun > 0f) { float h = Mathf.Sqrt(sun) * 1.05f; Color s = EfInk((solid ? FnRed.Mix(FnPaper, 0.12f) : FnGold).WithAlpha(0.8f * al)); EfQuadCam(EfCam(at(i, 0.68f - h)), EfCam(at(i + 1, 0.68f - h)), EfCam(at(i + 1, 0.68f + h)), EfCam(at(i, 0.68f + h)), s, s, s, s); }  // a sun painted on it
        EfSolidDone(); EfStick(at(i, 1f), at(i + 1, 1f), R * 0.035f, R * 0.035f, FnGold.WithAlpha(al), FnGold.WithAlpha(al)); EfStick(at(i, 0.3f), at(i + 1, 0.3f), R * 0.02f, R * 0.02f, FnDeep.WithAlpha(al), FnDeep.WithAlpha(al));
      }
      for (int i = 0; i <= n; i += 2) EfStick(o, at(i, 0.99f), R * (i == 0 || i == n ? 0.045f : 0.022f), R * 0.014f, FnDeep.WithAlpha(al), (i == 0 || i == n ? FnDeep : FnMid).WithAlpha(0.9f * al)); EfBall(RoXY(o), o.z, R * 0.04f, FnGold.WithAlpha(al), 8);
    }
    /// An enemy's shot, and one that's yours now.
    void FnShot(Vector3 p, float r = 6.5f) { EfPuff(RoXY(p), p.z, r * 2f, FnRed.WithAlpha(0.45f)); EfBall(RoXY(p), p.z, r, FnRed, 12); EfBall(RoXY(p), p.z, r * 0.55f, new Rgba(1f, 0.86f, 0.7f), 10); }
    void FnDart(Vector3 p, V2 d, float a) { if (a <= 0.01f) return; Vector3 w = new Vector3(d.X, d.Y, 0f); EfStick(p - w * 40f, p, 0.5f, 7f, FnMid.WithAlpha(0f), FnHot.WithAlpha(0.7f * a)); EfStick(p - w * 22f, p + w * 5f, 0.5f, 4f, FnHot.WithAlpha(0f), FnCore.WithAlpha(a)); EfStick(p + w * 4f, p + w * 13f, 6f, 0.4f, FnCore.WithAlpha(a), FnHot.WithAlpha(a)); EfPuff(RoXY(p), p.z, 9f, FnHot.WithAlpha(0.4f * a)); }

    // ---- the fan in its hand: the air it drags behind it
    /// Where along the fan in hand (0 its pivot, 1 its edge) a point is at t.
    static Vector3 FnInHand(float t, float along) {
      Vector3 h = new Vector3(fnClip.At(KtHand, t, 0f), fnClip.At(KtHand + 1, t, 0f), fnClip.At(KtHand + 2, t, 0f)) + KtWay(fnClip.At(KtBlade, t, 0f), fnClip.At(KtBlade + 1, t, 0f)) * (17f * along); V2 o = new V2(h.x, h.y).Rotated(fnClip.At(KtYaw, t, 0f) * Mathf.Deg2Rad) * fnU + fnHome + FnBody(t); return new Vector3(o.X, o.Y, Mathf.Max(1f, (h.z + fnClip.At(KtUp, t, 0f)) * fnU));
    }
    void FnSwish(float t) {
      if (t < 0.02f || fnClip == null || fnClip.At(KtCut, t, 0f) > 0.5f && fnLook == "glide") return; const int n = 12; const float len = 0.1f;
      for (int i = 0; i < n; i++) { float a = t - len * i / n, b = t - len * (i + 1f) / n; if (b < 0f) break; Vector3 p0 = FnInHand(a, 1.25f), p1 = FnInHand(b, 1.25f), q0 = FnInHand(a, 0.35f), q1 = FnInHand(b, 0.35f); float v = (p0 - p1).magnitude / (len / n), al = Mathf.Clamp01((v - 260f) / 500f); if (al <= 0.02f) continue; float f0 = (1f - i / (float)n) * al, f1 = (1f - (i + 1f) / n) * al;
        EfSolidAt(RoXY(p0)); EfQuadCam(EfCam(q0), EfCam(p0), EfCam(p1), EfCam(q1), EfInk(FnMid.WithAlpha(0f)), EfInk(FnHot.WithAlpha(0.75f * f0)), EfInk(FnHot.WithAlpha(0.75f * f1)), EfInk(FnMid.WithAlpha(0f))); EfSolidDone(); EfStick(p0, p1, 3.4f * f0, 3.4f * f1, FnCore.WithAlpha(f0), FnCore.WithAlpha(f1)); }
    }

    // ---- Fire: Updraft
    void FnUpdraft(float t) {
      V2 c = fnHome + FnEye; const float slam = 1.42f;
      float d0 = RoL(t, 0.1f, 0.42f); if (d0 > 0f && d0 < 1f) {  // drawn in: the air of a whole cone runs back to the fan
        float f = Mathf.Sin(MathX.Pi * Mathf.Pow(d0, 0.7f)); EfBegin(fnHome); EfDown(); for (int i = 0; i < 12; i++) { float a0 = -0.62f + 1.24f * i / 12f, a1 = -0.62f + 1.24f * (i + 1) / 12f; VTri(fnHome + new V2(16f, 0f), FnHot.WithAlpha(0.3f * f), fnHome + V2.FromAngle(a0) * 262f, FnMid.WithAlpha(0.04f * f), fnHome + V2.FromAngle(a1) * 262f, FnMid.WithAlpha(0.04f * f)); } for (int s = -1; s <= 1; s += 2) Line(fnHome + V2.FromAngle(0.62f * s) * 30f, fnHome + V2.FromAngle(0.62f * s) * 262f, 2f, FnHot.WithAlpha(0.5f * f)); EfUp();
        for (int j = 0; j < 3; j++) { float r = Mathf.Lerp(262f, 44f, RoL(d0, 0.1f * j, 0.75f + 0.1f * j)); EfWave(fnHome, r, 30f, FnHot.WithAlpha(0.6f * f), 26, -0.6f, 1.2f, -0.5f); } EfEnd();
        for (int i = 0; i < 26; i++) { float a = -0.6f + 1.2f * RoH(i), z = 5f + 52f * RoH(i + 30), late = 0.3f * RoH(i + 60), u = RoL(d0, late, late + 0.7f), bend = (RoH(i + 90) - 0.5f) * 50f; Func<float, Vector3> way = q => { float r = Mathf.Lerp(255f - 60f * RoH(i + 12), 24f, q); V2 w = V2.FromAngle(a * (1f - 0.35f * q)); return Ro(fnHome + w * r + w.Orthogonal() * (bend * Mathf.Sin(MathX.Pi * q)), Mathf.Lerp(z, 32f, q)); }; FnRib(way, Mathf.Max(0f, u - 0.3f), u, 7, 5f, Mathf.Min(1f, 5f * (1f - u)), FnHot); } }
      float on = RoS(t, 0.64f, 0.78f) * (1f - RoL(t, 1.36f, 1.44f));
      if (t > 0.58f && t < 0.9f) { float u = RoL(t, 0.6f, 0.74f), f = 1f - RoL(t, 0.74f, 0.9f); for (int i = 0; i < 9; i++) { float y = (i - 4) * 6f; Func<float, Vector3> way = q => Ro(V2.Lerp(fnHome + new V2(18f, y * 0.5f), c + new V2(0f, y * 1.3f), q), 4f + 44f * q * q * q + 5f * RoH(i)); FnRib(way, 0f, u, 9, 6f, f, FnHot); } }  // scooped along the floor
      if (on > 0f) {  // the whirlwind
        EfBegin(c); EfDown(); FanGradient(c, 66f, FnMid.WithAlpha(0.4f * on), FnDeep.WithAlpha(0f), 36); for (int k = 0; k < 5; k++) Arc(c, 20f + 9f * k, 3f - 0.35f * k, FnHot.WithAlpha((0.9f - 0.14f * k) * on), 30, t * (15f - 1.6f * k) + k * 1.9f, 3.6f); EfUp(); EfEnd();
        float H = 128f * RoOut(t, 0.66f, 0.9f); Func<float, float> wide = u => 15f + 34f * u * u + 6f * Mathf.Sin(u * 5f - t * 9f);
        for (int k = 0; k < 9; k++) { float a = k * MathX.Tau / 9f, lo = MathX.Fmod(RoH(k) + t * 1.5f, 1f) * 1.3f - 0.3f; Func<float, Vector3> way = u => Ro(c + new V2(7f * Mathf.Sin(t * 6f + u * 3f) * u, 0f) + V2.FromAngle(a + u * 7.5f + t * 15f) * wide(u), 2f + H * u); FnRib(way, Mathf.Max(0f, lo), Mathf.Min(1f, lo + 0.5f), 11, 8f, on, k % 3 == 0 ? FnGold : FnHot); }
        for (int k = 0; k < 5; k++) { float u = MathX.Fmod(k / 5f + t * 1.7f, 1f); RoHoop(Ro(c + new V2(7f * Mathf.Sin(t * 6f + u * 3f) * u, 0f), 2f + H * u), wide(u), t * 15f + k, 0.12f, 2.6f, FnCore.WithAlpha(0.7f * on * Mathf.Sin(MathX.Pi * u)), 24, 0.7f); }
        for (int i = 0; i < 14; i++) { float u = MathX.Fmod(RoH(i) + t * 0.9f, 1f), a = RoH(i + 20) * MathX.Tau + t * 13f; FnLeaf(Ro(c + V2.FromAngle(a) * (wide(u) + 10f), 4f + H * u), a * 1.3f + i, 4.6f, on * Mathf.Sin(MathX.Pi * u), i % 3 == 0 ? FnGold : FnMid); FnPuff(c + V2.FromAngle(a * 0.8f + 1f) * (26f + 16f * RoH(i + 5)), 5f, 11f, 0.16f * on); } }
      float fall = RoL(t, 1.3f, slam); if (fall > 0f && t < slam + 0.16f) {  // and brought down: a column of air, and the fan's shape on top of it
        float f = 1f - RoL(t, slam, slam + 0.16f), z = Mathf.Lerp(150f, 4f, fall * fall); EfBegin(c); EfDown(); Arc(c, 110f, 2.4f, FnHot.WithAlpha(0.9f * f), 52); Arc(c, 110f * (1f - fall * 0.9f), 2f, FnCore.WithAlpha(f), 44); EfUp(); EfEnd();
        for (int i = 0; i < 22; i++) { V2 p = c + V2.FromAngle(RoH(i) * MathX.Tau) * (88f * Mathf.Sqrt(RoH(i + 30))); float top = z + 30f + 60f * RoH(i + 50); EfStick(Ro(p, z), Ro(p, top), 4.4f, 0.4f, FnCore.WithAlpha(0.9f * f), FnHot.WithAlpha(0f)); } FnFan(Ro(c, z + 8f), new Vector3(0.1f, 1f, 0f), new Vector3(-1f, 0.1f, 0f), 104f, MathX.Pi * 0.999f, 0.75f * f * RoL(fall, 0f, 0.3f), false, 24); }
      FnBurst(c, 110f, t - slam, 5, true); for (int k = 0; k < 5; k++) { bool a, b; if (t > 0.1f) { Vector3 p = FnFoe(k, 0.68f, out a, out b); FnHit(FnAt(p.x, p.y, 20f), 15f, t - 0.68f, FnHot); } }
    }

    // ---- Fire: Kamaitachi
    static readonly float[] FnTrip = { 0.24f, 0.42f, 0.33f, 0.52f, 0.6f }, FnCutAt = { 0.74f, 0.96f, 0.85f, 1.18f, 1.07f };
    static float FnNip(int k) => k == 2 ? 1.34f : k == 1 ? 1.42f : 99f;
    static readonly float[][][] FnRuns = {
      new[] { new[] { 0.12f, 20f, 6f, 9f }, new[] { 0.18f, 66f, -26f, 9f }, new[] { 0.24f, 118f, -36f, 9f }, new[] { 0.29f, 130f, 8f, 9f }, new[] { 0.33f, 128f, 38f, 9f }, new[] { 0.38f, 150f, 30f, 9f }, new[] { 0.42f, 168f, 0f, 9f }, new[] { 0.47f, 188f, -36f, 9f }, new[] { 0.52f, 214f, -30f, 9f }, new[] { 0.56f, 226f, 6f, 9f }, new[] { 0.6f, 224f, 36f, 9f }, new[] { 0.67f, 262f, 42f, 11f }, new[] { 0.76f, 322f, 10f, 20f }, new[] { 0.84f, 366f, -18f, 34f } },
      new[] { new[] { 0.62f, 20f, -2f, 32f }, new[] { 0.68f, 72f, -28f, 62f }, new[] { 0.74f, 118f, -44f, 26f }, new[] { 0.795f, 124f, 0f, 62f }, new[] { 0.85f, 128f, 44f, 26f }, new[] { 0.905f, 150f, 28f, 62f }, new[] { 0.96f, 170f, 4f, 26f }, new[] { 1.015f, 198f, 24f, 62f }, new[] { 1.07f, 226f, 42f, 26f }, new[] { 1.125f, 222f, 2f, 62f }, new[] { 1.18f, 216f, -36f, 26f }, new[] { 1.28f, 268f, -52f, 60f }, new[] { 1.4f, 336f, -40f, 88f } },
      new[] { new[] { 1.18f, 24f, 0f, 28f }, new[] { 1.26f, 76f, -6f, 22f }, new[] { 1.34f, 130f, 34f, 20f }, new[] { 1.42f, 168f, 14f, 20f }, new[] { 1.49f, 150f, 62f, 16f }, new[] { 1.56f, 100f, 96f, 12f }, new[] { 1.62f, 62f, 104f, 14f }, new[] { 1.67f, 36f, 78f, 18f }, new[] { 1.72f, 64f, 50f, 22f }, new[] { 1.77f, 94f, 74f, 27f }, new[] { 1.82f, 68f, 102f, 32f }, new[] { 1.87f, 38f, 76f, 38f }, new[] { 1.93f, 50f, 40f, 44f }, new[] { 2.0f, 14f, 30f, 30f }, new[] { 2.06f, -24f, 4f, 24f }, new[] { 2.12f, -4f, -28f, 30f }, new[] { 2.17f, 26f, -12f, 38f }, new[] { 2.22f, 26f, 2f, 42f } } };
    static Vector3 FnRun(int w, float t) { var k = FnRuns[w]; int n = k.Length; if (t <= k[0][0]) return FnAt(k[0][1], k[0][2], k[0][3]); if (t >= k[n - 1][0]) return FnAt(k[n - 1][1], k[n - 1][2], k[n - 1][3]); int i = 0; while (t >= k[i + 1][0]) i++; float u = (t - k[i][0]) / (k[i + 1][0] - k[i][0]); var a = k[Math.Max(0, i - 1)]; var b = k[i]; var c = k[i + 1]; var d = k[Math.Min(n - 1, i + 2)];
      Func<int, float> v = q => 0.5f * (2f * b[q] + (c[q] - a[q]) * u + (2f * a[q] - 5f * b[q] + 4f * c[q] - d[q]) * u * u + (3f * b[q] - a[q] - 3f * c[q] + d[q]) * u * u * u); return FnAt(v(1), v(2), Mathf.Max(6f, v(3))); }
    /// A weasel of wind, its long back along the way it has just run. What: 0 trips, 1 has sickles, 2 carries the salve.
    void FnWeasel(int w, float t) {
      var k = FnRuns[w]; float t0 = k[0][0], t1 = k[k.Length - 1][0]; if (t < t0 || t > t1 + 0.22f) return; float al = 1f - RoL(t, t1 - 0.02f, t1 + 0.2f), born = RoL(t, t0, t0 + 0.07f); Rgba body = w == 0 ? FnHot : w == 1 ? FnSteel.Mix(FnSky, 0.35f) : new Rgba(0.62f, 1f, 0.55f), back = w == 0 ? FnMid : w == 1 ? FnSky.Mix(FnDeep, 0.25f) : new Rgba(0.22f, 0.78f, 0.32f);
      const int N = 15; const float gap = 4.7f; var pts = new List<Vector3> { FnRun(w, t) }; float run = 0f; Vector3 q = pts[0]; for (float a = t; a > t0 - 0.001f && pts.Count < N * 3; a -= 0.002f) { Vector3 p = FnRun(w, a); run += (p - q).magnitude; q = p; if (run >= gap) { run -= gap; pts.Add(p); } }
      for (int i = pts.Count - 1; i > N; i--) { float u = 1f - (i - N) / (float)(N * 2); EfStick(pts[i], pts[i - 1], 9f * u * u, 9f * u * u, body.WithAlpha(0.3f * u * al), body.WithAlpha(0.3f * u * al)); }  // the wind it came on
      for (int s = -1; s <= 1; s++) { int off = s; Func<float, Vector3> way = u => { float f = Mathf.Lerp(pts.Count - 1, 3f, u); int i = Mathf.Clamp((int)f, 0, Math.Max(0, pts.Count - 2)); if (pts.Count < 2) return pts[0]; Vector3 p = Vector3.Lerp(pts[i], pts[i + 1], f - i); float g = u * 9f + off * 2.1f - t * 22f; return p + new Vector3(0f, 7f * Mathf.Sin(g), 7f * Mathf.Cos(g)); }; if (pts.Count > 8) FnRib(way, 0f, 1f, 14, 3.4f, 0.8f * al, body); }
      int len = Math.Min(N, pts.Count - 1); if (len < 2) return; Func<int, float> fat = i => { float u = i / (float)N; return (u < 0.2f ? Mathf.Lerp(6.6f, 8.4f, u / 0.2f) : u < 0.6f ? 8.4f + 2f * Mathf.Sin((u - 0.2f) / 0.4f * MathX.Pi) : Mathf.Lerp(8.4f, 1.4f, (u - 0.6f) / 0.4f)) * born; };
      Func<int, Vector3> at = i => pts[i] + new Vector3(0f, 0f, 3.2f * Mathf.Sin(i * 0.75f - t * 34f) * Mathf.Min(1f, i * 0.25f)); Vector3 dir = (pts[0] - pts[2]).normalized, side = new Vector3(-dir.y, dir.x, 0f).normalized, tall = Vector3.Cross(dir, side); if (tall.z < 0f) tall = -tall;
      FnGlow(RoXY(pts[3 < pts.Count ? 3 : 0]), 46f, 0.32f * al, body);
      for (int i = len; i > 0; i--) { Vector3 a = at(i), b = at(i - 1); EfStick(a, b, fat(i) + 2.6f, fat(i - 1) + 2.6f, FnDeep.WithAlpha(0.75f * al), FnDeep.WithAlpha(0.75f * al)); }
      for (int i = len; i > 0; i--) { Vector3 a = at(i), b = at(i - 1); bool band = w != 2 && i > 9 && i % 2 == 0; EfStick(a, b, fat(i), fat(i - 1), (band ? back : body).WithAlpha(al), (band ? back : body).WithAlpha(al)); EfStick(a + tall * (fat(i) * 0.22f), b + tall * (fat(i - 1) * 0.22f), fat(i) * 0.4f, fat(i - 1) * 0.4f, FnCore.WithAlpha(0.95f * al), FnCore.WithAlpha(0.95f * al)); }
      foreach (int i in new[] { 3, 9 }) for (int s = -1; s <= 1 && i < len; s += 2) { float g = Mathf.Sin(t * 46f + i + (s > 0 ? 1.5f : 0f)) * 5f; Vector3 h = at(i) + side * (3.4f * s), f = h + dir * g + new Vector3(0f, 0f, -7.5f); f.z = Mathf.Max(0.7f, f.z); EfStick(h, f, 3.6f * born, 2f * born, body.WithAlpha(al), back.WithAlpha(al)); }
      Vector3 hd = at(0) + dir * 4.5f + tall * 2f; float R = 5.6f * born; for (int s = -1; s <= 1; s += 2) { Vector3 e = hd + side * (3.1f * s) + tall * 4.4f - dir * 1.5f; EfStick(e - tall * 2f, e + tall * 2.3f, 4.2f * born, 1.4f, back.WithAlpha(al), back.WithAlpha(al)); }
      EfBall(RoXY(hd), hd.z, R, body.WithAlpha(al), 12); Vector3 sn = hd + dir * 4.6f - tall * 0.9f; EfBall(RoXY(sn), sn.z, R * 0.58f, FnCore.WithAlpha(al), 10); Vector3 ns = sn + dir * 2.9f; EfBall(RoXY(ns), ns.z, 1.1f, FnInk.WithAlpha(al), 6); for (int s = -1; s <= 1; s += 2) { Vector3 e = hd + dir * 2.7f + side * (2.9f * s) + tall * 2f; EfBall(RoXY(e), e.z, 1.25f, FnInk.WithAlpha(al), 6); }
      if (w == 1) for (int s = -1; s <= 1; s += 2) { Vector3 o = at(Math.Min(2, len)) + side * (4f * s), p0 = o; float sw = 0.9f + 0.7f * Mathf.Sin(t * 28.6f - 2.1f); for (int i = 1; i <= 7; i++) { float u = i / 7f, a = -0.5f + 2.5f * u + sw * 0.6f; Vector3 p1 = o + side * (s * 20f * Mathf.Sin(Mathf.Min(u * 1.7f, 1.57f))) + dir * (20f * Mathf.Sin(a) * u) + tall * (9f * (1f - u)); EfStick(p0, p1, 5.4f * (1.15f - u) + 0.8f, 5.4f * (1.15f - u - 0.14f) + 0.6f, FnSteel.WithAlpha(al), Rgba.White.WithAlpha(al)); p0 = p1; } }  // its sickles
      if (w == 2) { Vector3 j = at(Math.Min(5, len)) + tall * 7.5f; EfBall(RoXY(j), j.z, 4.6f, FnGold.WithAlpha(al), 10); EfStick(j + tall * 3f, j + tall * 6f, 4f, 4f, FnRed.WithAlpha(al), FnRed.WithAlpha(al)); for (int i = 0; i < 10; i++) { int n = 2 + i * 3; if (n < pts.Count) FnMote(pts[n] + new Vector3(0f, 0f, 6f + 8f * RoH(i + 3)), 2.2f * (1f - i / 11f), al * (1f - i / 11f), FnGold); } }  // the salve jar
    }
    void FnWeasels(float t) {
      for (int w = 0; w < 3; w++) FnWeasel(w, t); foreach (float h in new[] { 0.12f, 0.63f, 1.18f }) { float a = t - h; if (a >= 0f && a < 0.26f) { float k = a / 0.26f; V2 o = fnHome + new V2(18f, 0f); EfBegin(o); EfWave(o, 14f + 62f * RoOut(k, 0f, 1f), 26f * (1f - k), FnHot.WithAlpha(0.8f * (1f - k)), 22, -0.7f, 1.4f, 0.5f); EfEnd(); FnHit(Ro(o, h < 0.2f ? 12f : 30f), 14f, a, FnHot); } }
      for (int k = 0; k < 5; k++) { V2 s = FnPack[k]; FnHit(FnAt(s.X, s.Y, 8f), 13f, t - FnTrip[k], FnHot); for (int i = 0; i < 5; i++) { float v = RoL(t, FnTrip[k], FnTrip[k] + 0.45f); if (v > 0f && v < 1f) FnPuff(fnHome + s + V2.FromAngle(i * 1.3f + k) * (8f + 18f * v), 4f + 8f * v, 6f + 9f * v, 0.3f * (1f - v)); }
        float c = FnCutAt[k]; Vector3 p = FnAt(s.X + 6f, s.Y, 26f); FnSlash(p, k % 2 == 0 ? 0.7f : 2.5f, 40f, t - c, FnSky); FnSlash(p, k % 2 == 0 ? 2.4f : 0.9f, 30f, t - c - 0.03f, FnHot); FnHit(p, 17f, t - c, FnSky); FnHit(FnAt(s.X + 20f, s.Y, 22f), 15f, t - FnNip(k), FnHot); }
      V2 al = fnHome + FnAllyAt["weasel"]; float ring = RoL(t, 1.6f, 1.95f); if (ring > 0f && ring < 1f) { for (int i = 0; i < 3; i++) RoHoop(Ro(al, 6f + 40f * ring * (0.5f + 0.25f * i)), 26f, t * 9f + i, 0.1f, 2.6f, RoHeal.WithAlpha((1f - ring) * 0.9f), 24, 0.6f); }
      FnHit(FnAt(26f, 2f, 42f), 24f, t - 2.2f, FnGold); RoHealed(fnHome, t - 2.24f, 91);
    }

    // ---- Fire: Butterflies
    struct FnBug { public int Wave, Foe; public float From, To, Side; }  // (Foe -1: the ally)
    static readonly FnBug[] FnFlock = FnFlockOf();
    static FnBug[] FnFlockOf() {
      var l = new List<FnBug>(); int[][] aim = { new[] { 0, 2, -1, 1 }, new[] { 3, 1, -1, 4 }, new[] { 0, 1, 2, 3, 4, -1, 1, 3 } }; float[] go = { 0.13f, 0.58f, 1.13f }; int n = 0;
      for (int w = 0; w < 3; w++) for (int i = 0; i < aim[w].Length; i++) { int k = aim[w][i]; float far = k < 0 ? 100f : FnPack[k].Length; l.Add(new FnBug { Wave = w, Foe = k, From = go[w] + 0.018f * i, To = go[w] + 0.018f * i + 0.24f + far * 0.00125f + 0.03f * (i % 3), Side = (i % 2 == 0 ? -1f : 1f) * (26f + 20f * RoH(n++)) }); } return l.ToArray();
    }
    static Vector3 FnBugAt(FnBug b, float t) { float u = RoL(t, b.From, b.To), e = Mathf.Lerp(u, u * u * (3f - 2f * u), 0.5f); V2 o = new V2(24f, 0f), to = b.Foe < 0 ? FnAllyAt["flock"] : FnPack[b.Foe]; V2 d = (to - o).Normalized(), p = V2.Lerp(o, to, e) + d.Orthogonal() * (b.Side * Mathf.Sin(MathX.Pi * e) + 7f * Mathf.Sin(t * 15f + b.Side) * Mathf.Sin(MathX.Pi * u)); return FnAt(p.X, p.Y, Mathf.Lerp(b.Wave == 2 ? 54f : 34f, 24f, e) + (20f + 0.4f * Mathf.Abs(b.Side)) * Mathf.Sin(MathX.Pi * e) + 5f * Mathf.Sin(t * 21f + b.Side)); }
    void FnBugDraw(Vector3 p, V2 way, float flap, float s, float al, bool heal) {
      if (al <= 0.01f) return; Vector3 f = new Vector3(way.X, way.Y, 0.15f).normalized, n = new Vector3(-way.Y, way.X, 0f); Rgba hot = heal ? new Rgba(0.75f, 1f, 0.5f) : FnHot, edge = heal ? new Rgba(0.1f, 0.5f, 0.16f) : new Rgba(0.03f, 0.3f, 0.42f); EfPuff(RoXY(p), p.z, s * 1.5f, hot.WithAlpha(0.28f * al));
      float a = 0.35f + 0.85f * flap; for (int d = -1; d <= 1; d += 2) { Vector3 o = n * (d * Mathf.Cos(a)) + new Vector3(0f, 0f, Mathf.Sin(a)); Func<float, float, Vector3> at = (x, y) => p + f * (x * s) + o * (y * s);
        foreach (var w in new[] { new[] { 0.12f, 0.05f, 0.72f, 0.5f, 0.86f, 1.02f, 0.42f, 1.18f, 0.02f, 0.86f, -0.08f, 0.05f }, new[] { 0f, 0.05f, 0.02f, 0.7f, -0.42f, 0.88f, -0.86f, 0.66f, -0.72f, 0.28f, -0.22f, 0.04f } }) {
          Vector3 m = Vector3.zero; int c = w.Length / 2; for (int i = 0; i < c; i++) m += at(w[2 * i], w[2 * i + 1]) / c; EfSolidAt(RoXY(p)); Color mid = EfInk(FnCore.WithAlpha(al)), body = EfInk(hot.WithAlpha(al)), rim = EfInk(edge.WithAlpha(al));
          for (int i = 0; i < c; i++) { int j = (i + 1) % c; Vector3 u = at(w[2 * i], w[2 * i + 1]), v = at(w[2 * j], w[2 * j + 1]), u0 = Vector3.Lerp(m, u, 0.72f), v0 = Vector3.Lerp(m, v, 0.72f); EfTriCam(EfCam(m), EfCam(u0), EfCam(v0), mid, body, body); EfQuadCam(EfCam(u0), EfCam(u), EfCam(v), EfCam(v0), rim, rim, rim, rim); } EfSolidDone(); } }
      EfStick(p - f * (s * 0.6f), p + f * (s * 0.5f), s * 0.1f, s * 0.2f, FnInk.WithAlpha(al), FnInk.WithAlpha(al)); for (int d = -1; d <= 1; d += 2) EfStick(p + f * (s * 0.5f), p + f * (s * 0.95f) + n * (d * s * 0.25f) + new Vector3(0f, 0f, s * 0.2f), s * 0.05f, s * 0.05f, FnInk.WithAlpha(al), FnInk.WithAlpha(al));
    }
    void FnFlocks(float t) {
      foreach (float h in new[] { 0.13f, 0.58f, 1.13f }) { float a = t - h; if (a < 0f || a > 0.35f) continue; float k = a / 0.35f; V2 o = fnHome + new V2(h > 1f ? 0f : 18f, 0f); EfBegin(o); EfWave(o, 16f + (h > 1f ? 74f : 52f) * RoOut(k, 0f, 1f), 24f * (1f - k), FnHot.WithAlpha(0.75f * (1f - k)), 30, h > 1f ? 0f : -0.8f, h > 1f ? MathX.Tau : 1.6f, 0.6f); EfEnd(); }
      int i = 0; foreach (var b in FnFlock) { i++; if (t < b.From) continue; float age = t - b.To; bool heal = b.Foe < 0; Rgba col = heal ? RoHeal : b.Wave == 2 ? FnGold : FnHot;
        for (int j = 0; j < 11; j++) { float at = t - 0.028f * (j + RoH(i * 11 + j)); if (at < b.From || at > b.To) continue; float u = (t - at) / 0.31f; if (u < 1f) FnMote(FnBugAt(b, at) + new Vector3(3f * RoH(i + j) - 1.5f, 3f * RoH(i * 3 + j) - 1.5f, -16f * u), 1.7f * (1f - u), 0.9f * (1f - u), col); }  // the dust off its wings
        if (age < 0f) { Vector3 p = FnBugAt(b, t), q = FnBugAt(b, t + 0.012f); V2 w = new V2(q.x - p.x, q.y - p.y); FnBugDraw(p, w.Length < 0.01f ? new V2(1f, 0f) : w.Normalized(), 0.5f + 0.5f * Mathf.Sin(t * 42f + i * 1.7f), (b.Wave == 2 ? 15.5f : 14.5f) * RoL(t, b.From, b.From + 0.08f), 1f, heal); }
        else { Vector3 p = FnBugAt(b, b.To); FnHit(p, b.Wave == 2 ? 17f : 13f, age, col); if (age < 0.5f) for (int j = 0; j < 7; j++) { float u = age / 0.5f, an = j * 0.9f + i; FnLeaf(p + RoFace(an) * (6f + 26f * RoOut(u, 0f, 1f)) + new Vector3(0f, 0f, -14f * u * u), an * 2f + t * 6f, 3.4f * (1f - 0.5f * u), 1f - u, j % 2 == 0 ? col : FnCore); } } }
    }

    // ---- Alt: the Great Fan
    static readonly V2[] FnHail = { new V2(74f, -96f), new V2(128f, -74f), new V2(96f, -26f), new V2(150f, -34f), new V2(112f, 20f), new V2(170f, 26f), new V2(84f, 62f), new V2(134f, 78f), new V2(40f, 112f) };
    void FnGreat(float t) {
      const float cut = 0.68f; float open = RoOut(t, 0.16f, 0.44f), al = RoL(t, 0.12f, 0.2f) * (1f - RoL(t, 0.94f, 1.2f)), R = 26f + 104f * RoOut(t, 0.18f, 0.42f); Vector3 o = FnInHand(t, 0f), tip = FnInHand(t, 1f), along = (tip - o).normalized, m = new Vector3(-along.y, along.x, 0f); if (m.sqrMagnitude < 0.01f) m = new Vector3(0f, 1f, 0f); m = m.normalized;
      Vector3 tall = Vector3.Cross(along, m).normalized; if (tall.z < 0f) tall = -tall; float lay = RoS(t, 0.46f, 0.6f); Vector3 side = (m * Mathf.Lerp(0.95f, 0.62f, lay) + tall * Mathf.Lerp(0.3f, 0.78f, lay)).normalized; if (t < 0.46f) { along = Vector3.Lerp(along, new Vector3(0.1f, -0.25f, 1f).normalized, 0.7f).normalized; side = new Vector3(1f, 0f, -along.x / Mathf.Max(0.2f, along.z)).normalized; }
      if (al > 0f) {
        for (int g = 3; g >= 1 && t > 0.56f && t < 0.9f; g--) { float b = t - 0.016f * g; Vector3 o1 = FnInHand(b, 0f), a1 = (FnInHand(b, 1f) - o1).normalized, m1 = new Vector3(-a1.y, a1.x, 0f).normalized, t1 = Vector3.Cross(a1, m1).normalized; if (t1.z < 0f) t1 = -t1; FnFan(o1, a1, (m1 * 0.62f + t1 * 0.78f).normalized, R * 0.98f, 1f * open, 0.16f * al * (4 - g) / 3f, false, 10); }
        FnFan(o, along, side, R, 1.02f * open + 0.04f, al); FnGlow(RoXY(o), 90f, 0.35f * al, FnMid);
        if (t < 0.56f) for (int i = 0; i < 16; i++) { float u = MathX.Fmod(RoH(i) + t * 2f, 1f), an = RoH(i + 20) * MathX.Tau; Func<float, Vector3> way = q => Ro(fnHome + V2.FromAngle(an + 2f * q) * (92f * (1f - q)), 6f + 90f * q * RoH(i + 40)); FnRib(way, Mathf.Max(0f, u - 0.25f), u, 6, 4f, al * (1f - u), FnHot); } }  // the air drawn up into it
      FnHit(FnAt(0f, 10f, 110f), 34f, t - 0.44f, FnGold);
      float k0 = RoL(t, 0.6f, 1.15f); if (k0 > 0f && k0 < 1f) {
        const float half = 1.75f; float f = 1f - k0 * k0, r = 30f + 290f * RoOut(k0, 0f, 0.8f); EfBegin(fnHome); EfDown(); for (int i = 0; i < 20; i++) { float a0 = -half + 2f * half * i / 20f, a1 = a0 + 2f * half / 20f; VQuad(fnHome + V2.FromAngle(a0) * (r * 0.4f), FnMid.WithAlpha(0f), fnHome + V2.FromAngle(a1) * (r * 0.4f), FnMid.WithAlpha(0f), fnHome + V2.FromAngle(a1) * r, FnHot.WithAlpha(0.42f * f), fnHome + V2.FromAngle(a0) * r, FnHot.WithAlpha(0.42f * f)); } EfUp();
        EfWave(fnHome, r, 74f * f, FnHot.WithAlpha(0.9f * f), 48, -half, 2f * half, 0.8f); EfWave(fnHome, r * 0.82f, 52f * f, FnMid.WithAlpha(0.65f * f), 42, -half, 2f * half, 0.8f); EfWave(fnHome, r * 0.6f, 34f * f, FnHot.WithAlpha(0.4f * f), 36, -half, 2f * half, 0.8f); EfEnd();
        for (int i = 0; i < 40; i++) { float a = -half + 2f * half * (i + RoH(i)) / 40f, sp = 0.72f + 0.34f * RoH(i + 7), z = 6f + 62f * RoH(i + 14), u = RoOut(k0, 0f, 0.85f) * sp; V2 d = V2.FromAngle(a); Func<float, Vector3> way = q => Ro(fnHome + d * (24f + 300f * q) + d.Orthogonal() * (-34f * Mathf.Sin(q * 4f + i)) * 0.5f, z * (0.5f + 0.7f * q)); FnRib(way, Mathf.Max(0f, u - 0.34f), u, 7, i % 4 == 0 ? 8f : 4.6f, f, i % 5 == 0 ? FnGold : FnHot); if (i % 2 == 0) { V2 lp = fnHome + d * (20f + 300f * RoOut(k0, 0f, 1f) * sp); FnLeaf(Ro(lp, z + 20f * Mathf.Sin(k0 * 5f + i)), i + t * 12f, 5f, f, i % 4 == 0 ? FnGold : FnMid); FnPuff(lp, 7f + 12f * k0, 12f + 14f * k0, 0.24f * f); } } }
      for (int i = 0; i < FnHail.Length; i++) { V2 s = FnHail[i], d = s.Normalized(); float at = 0.63f + 0.1f * Mathf.Clamp01((1.4f - s.Angle) / 2.8f); if (t < at) { V2 p = s + d * (150f * (at - t)); FnShot(FnAt(p.X, p.Y, 24f)); } else { float a = t - at; FnDart(FnAt(s.X + d.X * 620f * a, s.Y + d.Y * 620f * a, 24f), d, 1f - RoL(a, 0.45f, 0.65f)); FnHit(FnAt(s.X, s.Y, 24f), 13f, a, FnGold); } }
      for (int k = 0; k < 5; k++) { V2 s = FnFoes["great"][k]; FnHit(FnAt(s.X, s.Y, 24f), 24f, t - 0.64f - 0.1f * Mathf.Clamp01((1.3f - s.Angle) / 2.9f), FnHot); }
    }

    // ---- Alt: Paper Screen
    const int FnCaught = 11;
    static float FnShotAt(int i) => 0.36f + 0.088f * i;
    static float FnShotWay(int i) => (RoH(i * 5 + 2) - 0.5f) * 1.9f;
    static float FnShotUp(int i) => 16f + 32f * RoH(i * 3 + 8);
    void FnScreens(float t) {
      const float fold = 1.34f, back = 1.68f; float open = RoOut(t, 0.12f, 0.24f) * (1f - RoS(t, fold, fold + 0.17f)), al = 1f - RoL(t, fold + 0.15f, fold + 0.2f); const float H = 66f, half = 1.16f; const int n = 15, rows = 6;
      if (t > 0.12f && al > 0f) {
        float r = Mathf.Lerp(26f, 62f, open), w = half * (0.03f + 0.97f * open), h = H * Mathf.Lerp(0.5f, 1f, open); V2 c = fnHome + FnBody(t); Func<int, float, Vector3> at = (i, v) => { V2 d = V2.FromAngle(-w + 2f * w * i / n); return Ro(c + d * (r + (i % 2 == 0 ? 4f : -4f) * (1f - 0.3f * open) + 7f * v), 1f + h * v); };
        FnGlow(c + new V2(r, 0f), 80f, 0.25f * open, FnHot);
        for (int i = 0; i < n; i++) {
          float m = (i + 0.5f) / n * 2f - 1f; Vector3 mid = (at(i, 0.5f) + at(i + 1, 0.5f)) * 0.5f; EfSolidAt(RoXY(mid)); float shade = i % 2 == 0 ? 1f : 0.84f;
          for (int j = 0; j < rows * 2; j++) { float v0 = j / (rows * 2f), v1 = (j + 1f) / (rows * 2f), v = (v0 + v1) * 0.5f, x = m * 1.5f, y = (v - 0.62f) * 1.15f; Rgba p = EfShade(FnPaper, shade); bool sun = x * x + y * y < 0.075f; float hill = 0.3f + 0.12f * Mathf.Sin(m * 7f + 1f) + 0.06f * Mathf.Sin(m * 17f), far = 0.42f + 0.1f * Mathf.Sin(m * 5f + 4f); if (sun) p = EfShade(FnRed, shade); if (v < far) p = EfShade(FnHot.Mix(FnPaper, 0.35f), shade); if (v < hill) p = EfShade(FnMid.Mix(FnDeep, 0.25f), shade); Color k = EfInk(p.WithAlpha(0.95f * al)); EfQuadCam(EfCam(at(i, v0)), EfCam(at(i + 1, v0)), EfCam(at(i + 1, v1)), EfCam(at(i, v1)), k, k, k, k); } EfSolidDone();
          EfStick(at(i, 1f), at(i + 1, 1f), 3f, 3f, FnGold.WithAlpha(al), FnGold.WithAlpha(al)); EfStick(at(i, 0.02f), at(i + 1, 0.02f), 2.4f, 2.4f, FnDeep.WithAlpha(al), FnDeep.WithAlpha(al)); }
        for (int i = 0; i <= n; i++) EfStick(at(i, 0f), at(i, 1f), i == 0 || i == n ? 3.6f : 1.5f, i == 0 || i == n ? 3.6f : 1.5f, FnDeep.WithAlpha(al), FnDeep.WithAlpha(al));
        for (int i = 0; i < FnCaught; i++) { float a = t - FnShotAt(i); if (a < 0f) continue; float q = (FnShotWay(i) * 0.96f / half * 0.5f + 0.5f) * n; int g = Mathf.Clamp((int)q, 0, n - 1); float v = FnShotUp(i) / H; Vector3 p = Vector3.Lerp(at(g, v), at(g + 1, v), q - g); V2 d = (RoXY(p) - c).Normalized(); p += new Vector3(d.X, d.Y, 0.3f) * 2.4f;
          float s = 7.4f * RoOut(a, 0f, 0.1f); for (int j = 0; j < 7; j++) { Vector3 e = RoFace(j * 0.9f + i) * (s * (0.9f + 0.7f * RoH(i * 7 + j))); EfStick(p, p + e, s * 0.6f, s * 0.14f, FnInk.WithAlpha(al), FnInk.WithAlpha(al)); } EfBall(RoXY(p), p.z, s * 0.62f, FnInk.WithAlpha(al), 10); EfBall(RoXY(p), p.z, s * 0.36f, FnRed.Mix(FnGold, 0.3f + 0.3f * Mathf.Sin(t * 20f + i)).WithAlpha(al), 8); } }  // caught: a blot of ink, still hot inside
      for (int i = 0; i < FnCaught; i++) {
        float at = FnShotAt(i); V2 d = V2.FromAngle(FnShotWay(i)); Vector3 hit = FnAt(d.X * 70f, d.Y * 70f, FnShotUp(i)); if (t < at) { float a = at - t; if (a < 0.62f) { V2 f = FnFoes["screen"][i % 3]; Vector3 from = FnAt(f.X - 12f, f.Y, 26f); FnShot(Vector3.Lerp(hit, from, Mathf.Clamp01(a / 0.52f)), 6.2f * RoL(0.62f - a, 0f, 0.08f)); } } else { FnHit(hit, 13f, t - at, FnHot); float a = t - at; if (a < 0.18f) RoHoop(hit, 6f + 90f * a, 0f, MathX.Pi / 2f - 0.5f, 2.4f * (1f - a / 0.18f), FnCore.WithAlpha(1f - a / 0.18f), 16); } }
      FnHit(FnAt(50f, 0f, 34f), 30f, t - 0.14f, FnGold); FnHit(FnAt(16f, 2f, 40f), 26f, t - fold - 0.17f, FnGold); float ch = RoL(t, fold + 0.14f, back) * (1f - RoL(t, back, back + 0.03f)); if (ch > 0f) { Vector3 o = FnInHand(t, 0.8f); EfPuff(RoXY(o), o.z, 20f * ch, FnGold.WithAlpha(0.8f)); EfPuff(RoXY(o), o.z, 11f * ch, FnCore); }
      float g0 = t - back; if (g0 > 0f && g0 < 0.75f) {  // all of it, back
        float k = g0 / 0.75f, f = 1f - k, r = 26f + 420f * RoOut(k, 0f, 1f); EfBegin(fnHome); EfWave(fnHome, r * 0.9f, 52f * f, FnHot.WithAlpha(0.85f * f), 34, -0.72f, 1.44f, 0.5f); EfWave(fnHome, r * 0.66f, 34f * f, FnMid.WithAlpha(0.5f * f), 30, -0.66f, 1.32f, 0.5f); EfEnd();
        for (int i = 0; i < FnCaught; i++) { V2 d = V2.FromAngle(-0.66f + 1.32f * i / (FnCaught - 1f)); float q = 34f + 640f * g0 - 18f * Mathf.Abs(i - 5f) * 0.4f; Vector3 p = FnAt(d.X * q, d.Y * q, 26f); float e = 1f - RoL(k, 0.7f, 1f); FnDart(p, d, e); EfPuff(RoXY(p), p.z, 12f, FnGold.WithAlpha(0.5f * e)); FnSlash(p, 1.57f - d.Angle * 0.6f, 15f, Mathf.Min(g0, 0.1f), FnHot); } }
      for (int k = 0; k < 3; k++) { V2 s = FnFoes["screen"][k]; float a = t - 1.69f - (s.Length - 30f) / 760f; FnHit(FnAt(s.X, s.Y, 26f), 26f, a, FnGold); FnHit(FnAt(s.X + 8f, s.Y - 8f, 32f), 18f, a - 0.06f, FnHot); }
      V2 mate = FnAllyAt["screen"]; for (int i = 0; i < FnCaught; i++) { float u = RoL(t, FnShotAt(i) + 0.04f, FnShotAt(i) + 0.4f); if (u <= 0f || u >= 1f) continue; V2 d = V2.FromAngle(FnShotWay(i)) * 60f; Func<float, Vector3> way = q => { V2 p = V2.Lerp(d, mate, q); return FnAt(p.X, p.Y, 30f + 40f * Mathf.Sin(MathX.Pi * q)); }; FnRib(way, Mathf.Max(0f, u - 0.3f), u, 6, 4f, 0.9f, RoHeal); }  // each one caught sends a little health behind it
    }

    // ---- Alt: Ride the Wind
    static float FnPass(float x) { for (float t = 0.16f; t < 1.1f; t += 0.004f) if (FnSurf(t).X + 26f >= x) return t; return 1.1f; }
    void FnGlide(float t) {
      const float land = 1.1f; V2 at = FnSurf(t); float ride = RoL(t, 0.13f, 0.2f) * (1f - RoL(t, 0.9f, 1f));
      if (t > 0.13f && ride > 0f) {
        V2 v = FnSurf(t + 0.01f) - FnSurf(t - 0.01f), d = v.Length < 0.01f ? new V2(1f, 0f) : v.Normalized(), n = d.Orthogonal(); float lean = Mathf.Clamp(d.Y * 0.7f, -0.5f, 0.5f), R = 74f * RoOut(t, 0.13f, 0.26f), z = 9f + 1.5f * Mathf.Sin(t * 16f); Vector3 al = new Vector3(d.X, d.Y, 0.1f).normalized, sd = new Vector3(n.X, n.Y, -lean).normalized; V2 tail = fnHome + at - d * 42f;
        EfBegin(tail); EfDown(); Circle(fnHome + at, 36f, new Rgba(0f, 0.02f, 0.02f, 0.4f * ride), 28); EfUp(); EfEnd(); FnFan(Ro(tail, z), al, sd, R, 0.86f, ride, true, 12, 2f); FnGlow(fnHome + at, 86f, 0.4f * ride, FnHot); for (int s = -1; s <= 1; s += 2) for (int j = 0; j < 3; j++) { float y = s * (32f + 9f * j); Func<float, Vector3> way = q => { float b = t - 0.24f * (1f - q) * (1f - 0.15f * j); V2 p = FnSurf(Mathf.Max(0.16f, b)), e = (FnSurf(Mathf.Max(0.17f, b) + 0.01f) - FnSurf(Mathf.Max(0.16f, b - 0.01f))); e = e.Length < 0.01f ? d : e.Normalized(); return Ro(fnHome + p + e * 12f + e.Orthogonal() * (y * (1.5f - 0.5f * q)), 5f + 9f * j + 16f * (1f - q)); }; FnRib(way, 0f, 1f, 9, 7f - 1.4f * j, ride, j == 1 ? FnGold : FnHot); }  // the wake off its edges
        V2 bow = fnHome + at + d * 34f; EfBegin(bow); EfWave(bow - d * 18f, 44f, 26f * ride, FnHot.WithAlpha(0.7f * ride), 20, d.Angle - 0.95f, 1.9f, 0.7f); EfEnd(); }
      for (int i = 0; i < 46; i++) { float b = 0.18f + 0.72f * i / 46f; if (t < b) break; float a = t - b, f = Mathf.Min(1f, a * 9f) * (1f - RoL(t, 1.5f, 2.05f)); V2 p = fnHome + FnSurf(b); if (i % 2 == 0) FnGlow(p, 40f, 0.13f * f, RoHeal); if (i % 3 == 0) { float u = MathX.Fmod(a * 1.1f + RoH(i), 1f); FnMote(Ro(p + new V2(0f, 50f * (RoH(i + 4) - 0.5f)), 4f + 42f * u), 2.3f, f * Mathf.Sin(MathX.Pi * u), RoHeal); } float v = RoL(a, 0f, 0.5f); if (v < 1f) FnPuff(p + new V2(0f, (i % 2 == 0 ? 1f : -1f) * (20f + 24f * v)), 5f + 8f * v, 8f + 9f * v, 0.26f * (1f - v)); }  // the healing wind it leaves
      for (int s = -1; s <= 1; s += 2) { Func<float, Vector3> way = q => { V2 p = FnSurf(Mathf.Lerp(0.18f, Mathf.Min(t, 0.9f), q)); return Ro(fnHome + p + new V2(0f, s * 26f), 2f); }; if (t > 0.2f) FnRib(way, 0f, 1f, 20, 4f, 0.8f * (1f - RoL(t, 1.5f, 2.05f)), RoHeal); }
      if (t > 0.9f && t < land) { float u = RoL(t, 0.92f, 1.02f); Vector3 o = Vector3.Lerp(Ro(fnHome + FnSurf(0.9f), 12f), FnInHand(t, 0.5f), u); float a = t * 30f; FnFan(o, RoFace(a), RoFace(a + 1.57f), Mathf.Lerp(60f, 18f, u), 0.9f, 1f - RoL(t, 1.02f, 1.06f), true, 10); }  // flipped back up into the hand
      FnHit(FnAt(20f, 2f, 8f), 24f, t - 0.14f, FnHot); for (int k = 0; k < 5; k++) { V2 s = FnFoes["glide"][k]; FnHit(FnAt(s.X, s.Y, 20f), 24f, t - FnPass(s.X), FnHot); } FnBurst(fnHome + FnSurf(land), 84f, t - land, 41, true);
    }

    // ---- Alt: the Spirit Crane
    static Vector3 FnCraneWay(float t) { float u = t - 0.36f, x = 26f + 300f * u + 130f * u * u; return new Vector3(x, -6f + 10f * Mathf.Sin(u * 3f), 44f + 26f * RoS(u, 0f, 0.3f) - 14f * Mathf.Sin(MathX.Pi * RoL(u, 0.1f, 0.9f)) + 150f * Mathf.Pow(RoL(u, 0.8f, 1.5f), 2f)); }
    static float FnCraneAtX(float x) { for (float t = 0.36f; t < 2f; t += 0.004f) if (FnCraneWay(t).x + 14f >= x) return t; return 2f; }
    void FnCraneDraw(Vector3 at, float beat, float s, float al, float climb) {
      if (al <= 0.01f) return; Vector3 f = new Vector3(Mathf.Cos(climb), 0f, Mathf.Sin(climb)), up = new Vector3(-Mathf.Sin(climb), 0f, Mathf.Cos(climb)); Func<float, float, float, Vector3> P = (x, y, z) => { Vector3 p = at + (f * x + up * z) * s + new Vector3(0f, y * s, 0f); p.z = Mathf.Max(1f, p.z); return p; };
      Rgba white = FnCore.Mix(FnHot, 0.16f), shade = FnHot.Mix(FnMid, 0.3f), black = new Rgba(0.05f, 0.16f, 0.17f); EfPuff(RoXY(at), at.z, 62f * s, FnHot.WithAlpha(0.26f * al));
      for (int d = -1; d <= 1; d += 2) {
        float a = 0.25f + 0.75f * beat, b = -0.1f + 0.95f * Mathf.Sin(Mathf.Asin(Mathf.Clamp(beat, -1f, 1f)) - 0.5f); Vector3 sh = P(12f, 5f * d, 4f), el = P(18f, (5f + 36f * Mathf.Cos(a)) * d, 4f + 36f * Mathf.Sin(a)), wr = P(8f, (5f + 36f * Mathf.Cos(a) + 42f * Mathf.Cos(b)) * d, 4f + 36f * Mathf.Sin(a) + 42f * Mathf.Sin(b)); const int N = 15;
        Func<float, Vector3> lead = u => u < 0.48f ? Vector3.Lerp(sh, el, u / 0.48f) : Vector3.Lerp(el, wr, (u - 0.48f) / 0.52f); Vector3 o = (wr - el).normalized;
        for (int i = 0; i < N; i++) { float u0 = i / (float)N, u1 = (i + 1.12f) / N, um = (u0 + u1) * 0.5f; bool tip = um > 0.62f; Vector3 a0 = lead(u0), a1 = lead(Mathf.Min(1f, u1)), back = Vector3.Lerp(-f, (-f * 0.55f + o * 0.9f).normalized, Mathf.Clamp01((um - 0.45f) / 0.55f)); float len = (25f + 9f * Mathf.Sin(um * 2.6f) + (tip ? 7f : 0f)) * s; Vector3 b0 = a0 + back * len, b1 = a1 + back * (len * 0.97f); b0.z = Mathf.Max(1f, b0.z); b1.z = Mathf.Max(1f, b1.z);
          Vector3 m0 = Vector3.Lerp(a0, b0, 0.55f), m1 = Vector3.Lerp(a1, b1, 0.55f), e = Vector3.Lerp(b0, b1, 0.5f) + back * (5f * s); EfSolidAt(RoXY((m0 + m1) * 0.5f)); Color c0 = EfInk(white.WithAlpha(0.97f * al)), c1 = EfInk((i % 2 == 0 ? white : shade).WithAlpha(0.95f * al)), c2 = EfInk((tip ? black : i % 2 == 0 ? shade : white).WithAlpha(0.95f * al)); EfQuadCam(EfCam(a0), EfCam(a1), EfCam(m1), EfCam(m0), c0, c0, c1, c1); EfQuadCam(EfCam(m0), EfCam(m1), EfCam(b1), EfCam(b0), c1, c1, c2, c2); EfTriCam(EfCam(b0), EfCam(b1), EfCam(e), c2, c2, c2); EfSolidDone(); }
        EfStick(sh, el, 5.5f * s, 4f * s, white.WithAlpha(al), white.WithAlpha(al)); EfStick(el, wr, 4f * s, 2f * s, white.WithAlpha(al), FnGold.WithAlpha(al)); EfStick(P(-24f, 2.5f * d, -2f), P(-70f, 2f * d, -5f + 2f * beat), 2.2f * s, 1.4f * s, black.WithAlpha(al), black.WithAlpha(al)); }
      for (int i = -2; i <= 2; i++) EfStick(P(-22f, i * 2f, 1f), P(-45f, i * 6f, 0f), 6f * s, 1.6f * s, (i % 2 == 0 ? black : white).WithAlpha(al), black.WithAlpha(al));
      float[][] b0_ = { new[] { -30f, 0f, 3f }, new[] { -14f, 1f, 13f }, new[] { 6f, 1f, 16f }, new[] { 20f, 3f, 11f }, new[] { 32f, 9f, 6.4f }, new[] { 42f, 15f, 5f }, new[] { 53f, 18f, 4.6f }, new[] { 62f, 18f, 5f } }; for (int i = 1; i < b0_.Length; i++) { var p = b0_[i - 1]; var q = b0_[i]; EfStick(P(p[0], 0f, p[1]), P(q[0], 0f, q[1]), p[2] * s, q[2] * s, (i >= 5 && i < 7 ? black : white).WithAlpha(al), (i >= 4 && i < 7 ? black : white).WithAlpha(al)); }
      Vector3 h = P(64f, 0f, 18.5f), cr = P(64f, 0f, 21.4f); EfBall(RoXY(h), h.z, 4.6f * s, white.WithAlpha(al), 12); EfBall(RoXY(cr), cr.z, 2.9f * s, FnRed.WithAlpha(al), 10); EfStick(P(67f, 0f, 18f), P(84f, 0f, 15.5f), 3f * s, 0.5f, FnGold.WithAlpha(al), FnGold.WithAlpha(al)); Vector3 ey = P(66f, 3.4f, 19f); EfBall(RoXY(ey), ey.z, 0.9f * s, FnInk.WithAlpha(al), 6);
    }
    void FnCranes(float t) {
      const float go = 0.36f; if (t > 0.06f && t < go) { float u = RoL(t, 0.06f, go); for (int i = 0; i < 20; i++) { float q0 = MathX.Fmod(RoH(i) + t * 2.6f, 1f), an = RoH(i + 20) * MathX.Tau; Func<float, Vector3> way = q => Ro(fnHome + V2.FromAngle(an + 2.6f * q) * (78f * (1f - q) + 8f), 5f + 36f * q); FnRib(way, Mathf.Max(0f, q0 - 0.25f), q0, 6, 4f, u * (1f - q0), i % 4 == 0 ? FnGold : FnHot); } EfBegin(fnHome); EfDown(); Arc(fnHome, 62f * (1f - 0.5f * u), 2.4f, FnHot.WithAlpha(0.8f * u), 40); EfUp(); EfEnd(); }
      float age = t - go; if (age >= 0f) {
        Vector3 w = FnCraneWay(t); float al = RoL(age, 0f, 0.05f) * (1f - RoL(age, 1.1f, 1.4f)), s = Mathf.Lerp(0.25f, 1.28f, RoOut(age, 0f, 0.3f)), beat = Mathf.Cos(age * 11f); V2 g = fnHome + new V2(w.x, w.y); float low = 1f - RoL(w.z, 60f, 150f);
        if (age < 0.5f) FnBurst(fnHome + new V2(14f, 0f), 62f, age, 17);
        float from = 20f, f2 = 1f - RoL(age, 0.95f, 1.5f); EfBegin(fnHome); EfDown(); const int n = 16; for (int i = 0; i < n; i++) { float u0 = i / (float)n, u1 = (i + 1f) / n, x0 = Mathf.Lerp(from, w.x, u0), x1 = Mathf.Lerp(from, w.x, u1); Rgba c0 = FnHot.WithAlpha(0.34f * u0 * f2), c1 = FnHot.WithAlpha(0.34f * u1 * f2); V2 h = fnHome; VQuad(h + new V2(x0, -68f * Mathf.Min(1f, 0.35f + x0 / 150f)), c0.WithAlpha(0f), h + new V2(x1, -68f * Mathf.Min(1f, 0.35f + x1 / 150f)), c1.WithAlpha(0f), h + new V2(x1, 0f), c1, h + new V2(x0, 0f), c0); VQuad(h + new V2(x0, 0f), c0, h + new V2(x1, 0f), c1, h + new V2(x1, 68f * Mathf.Min(1f, 0.35f + x1 / 150f)), c1.WithAlpha(0f), h + new V2(x0, 68f * Mathf.Min(1f, 0.35f + x0 / 150f)), c0.WithAlpha(0f)); } Circle(g, 40f * s, new Rgba(0f, 0.03f, 0.03f, 0.3f * al * low), 30); EfUp(); EfEnd();
        for (int d = -1; d <= 1; d += 2) for (int j = 0; j < 4; j++) { float y = d * (82f - 17f * j) * s; Func<float, Vector3> way = q => { Vector3 p = FnCraneWay(Mathf.Max(go, t - 0.34f * (1f - q))); return FnAt(p.x - 16f, p.y + y * (0.8f + 0.2f * q), p.z + 26f * Mathf.Sin(-1f + 2f * q + age * 4f) * (1f - 0.2f * j)); }; FnRib(way, 0f, 1f, 9, 6f - j, al * Mathf.Min(1f, age * 6f), j == 1 ? FnGold : FnHot); }  // off its wing tips
        for (int k = 0; k < 7; k++) { float b = go + MathX.Tau / 11f * (k + 0.5f), a = t - b; if (a < 0f || a > 0.34f) continue; V2 c = fnHome + new V2(FnCraneWay(b).x, 0f); float e = a / 0.34f; EfBegin(c); EfWave(c, 26f + 66f * RoOut(e, 0f, 1f), 28f * (1f - e), FnHot.WithAlpha(0.6f * (1f - e)), 36, 0f, MathX.Tau, 0.7f); EfEnd(); for (int i = 0; i < 8; i++) FnPuff(c + V2.FromAngle(i * 0.79f + k) * (30f + 56f * e), 5f + 9f * e, 9f + 9f * e, 0.26f * (1f - e)); }  // each beat of them, on the floor
        FnCraneDraw(FnAt(w), beat, s, al, 0.1f + 0.75f * RoL(age, 0.75f, 1.3f) + 0.35f * (1f - RoL(age, 0f, 0.25f)));
        for (int i = 0; i < 30; i++) { float b = go + 0.1f + 1.15f * i / 30f, a = t - b, life = 0.7f + 0.3f * RoH(i); if (a < 0f || a > life) continue; float u = a / life; Vector3 p = FnCraneWay(b); FnLeaf(FnAt(p.x - 12f + 9f * Mathf.Sin(a * 7f + i), p.y + 130f * (RoH(i + 9) - 0.5f), (p.z + 10f) * (1f - u) + 3f), 0.6f * Mathf.Sin(a * 6f + i) + i, 6f, Mathf.Min(1f, 4f * (1f - u)), i % 3 == 0 ? RoHeal : FnHot); } }  // feathers, the green ones healing
      for (int k = 0; k < 4; k++) { V2 s = FnFoes["crane"][k]; FnHit(FnAt(s.X, s.Y, 24f), 24f, t - FnCraneAtX(s.X), FnHot); }
    }

    void DrawFanMock() {
      if (fnLook == null || fnClip == null) return; float t = fnT; foreach (var p in game.Players.Values) if (p.Weapon != null && p.Weapon.Id == WeaponId.SpiritFan) fnU = HeroUnit(p);
      switch (fnLook) { case "updraft": FnUpdraft(t); break; case "weasel": FnWeasels(t); break; case "flock": FnFlocks(t); break; case "great": FnGreat(t); break; case "screen": FnScreens(t); break; case "glide": FnGlide(t); break; case "crane": FnCranes(t); break; }
      FnSwish(t); int n = 0; foreach (float h in FnHeals) RoHealed(fnHome + FnAllyAt[fnLook], t - h, 13 * n++);
    }
  }
}
static partial class Shot {
  static bool FanClip(string name, Action frame) {
    var env = Environment.GetEnvironmentVariable("FANMOCK"); if (env == null) return false;
    var q = env.Split(','); string look = q[0]; bool today = look.StartsWith("today"), alt = look == "today-alt"; int every = q.Length > 1 ? int.Parse(q[1]) : 1, n = 0; var inv = System.Globalization.CultureInfo.InvariantCulture; const BindingFlags inst = BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance; var g = host.Game; g.Bot = false; foreach (var o in others) o.Game.Bot = false; NetPeer.PeerTimeout = 1e9;
    g.Enemies.Clear(); g.Bullets.Clear(); g.Zones.Clear(); g.Orbs.Clear(); g.Coins.Clear(); g.Loots.Clear(); g.Patches.Clear(); g.Props.Clear(); g.Minions.Clear(); g.Effects.Clear(); g.RoomsUp = false; g.Layout = LayoutId.Open; g.LayoutAge = 5f; typeof(Game).GetField("rng", inst).SetValue(g, new System.Random(4));
    V2 home = new V2(640f, 460f); foreach (var p in g.Players.Values) { p.Stats = new Stats(); p.AegisT = 0f; foreach (var sl in p.Slots) sl.Id = AbilityId.None; if (p != me) p.Pos = p.Disp = new V2(150f, 820f); }
    me.Kit = Kit.Ninja; me.Role = Role.Healer; me.Def = Defs.Get(Role.Healer); me.Weapon = Defs.WeaponOf(WeaponId.SpiritFan); me.MaxHp = me.Hp = me.Def.Hp; me.Pos = me.Disp = home; me.Aim = 0f;
    var ally = g.Players.Values.First(p => p != me); ally.Kit = Kit.Soldier; ally.Role = Role.Tank; ally.Def = Defs.Get(Role.Tank); ally.Weapon = Defs.Weapon(Role.Tank, Kit.Soldier, 0); ally.MaxHp = ally.Def.Hp;
    ArenaApp.fnStage = true; ArenaApp.fnLook = today ? null : look; ArenaApp.fnHome = home; string set0 = alt ? "great" : today ? "updraft" : look; var spots = ArenaApp.FnFoes[set0]; var foes = new List<Enemy>(); V2 mate = home + ArenaApp.FnAllyAt[set0];
    foreach (var s in spots) { var e = (Enemy)typeof(Game).GetMethod("SpawnEnemyAt", inst).Invoke(g, new object[] { EnemyType.Grunt, home + s, 0f, 0, false }); e.SpawnT = 0f; e.Spawning = false; e.Pos = e.Disp = home + s; e.Ang = MathX.Pi; e.Hp = e.MaxHp = 1e6f; e.Speed = today ? 0f : e.Speed; foes.Add(e); }
    var set = new Action<string, object>((k, v) => typeof(ArenaApp).GetField(k, f2).SetValue(app, v)); V2 cam = home + ArenaApp.FnLookAt[set0]; Input.mousePosition = new Vector3(-400f, 360f, 0f); float zoom = float.Parse(Environment.GetEnvironmentVariable("FANZOOM") ?? (set0 == "crane" ? "2.25" : set0 == "glide" ? "2.5" : set0 == "screen" || set0 == "great" ? "2.6" : "2.9"), inv);
    var stops = today ? new float[0] : ArenaApp.FnStops; Func<float, float> script = real => { float t = real; for (int i = 0; i < stops.Length; i += 2) if (t > stops[i]) t = Mathf.Max(stops[i], t - stops[i + 1]); return t; }; float len = today ? alt ? 1.9f : 2.2f : ArenaApp.FnEnd; for (int i = 1; i < stops.Length; i += 2) len += stops[i]; var steps = new List<string>(); float was = 0f;
    int from = q.Length > 2 ? int.Parse(q[2]) : 0, to = q.Length > 3 ? int.Parse(q[3]) : Mathf.RoundToInt(len * 60f); float hp = 0.4f * ally.MaxHp;
    if (!today) Console.WriteLine("real times: " + string.Join(" ", new[] { 0.5f, 0.52f, 1f, 1.05f, 1.12f }.Select(x => { float r = x; for (int i = 0; i < stops.Length; i += 2) if (x > stops[i]) r += stops[i + 1]; return x + ">" + r.ToString("0.000", inv); }).ToArray()));
    for (int i = -60; i < to; i++) {
      float real = Mathf.Max(0f, i / 60f), t = script(real), dt = today || i <= 0 ? 1f / 60f : Mathf.Max(0f, t - was); was = t; ArenaApp.fnT = t; g.State = MatchState.Fighting; me.InvulnT = today ? 9f : 0f; me.Flash = 0f; me.Hp = me.MaxHp; V2 shake = V2.Zero;
      if (today) {
        int at = i; ally.FireCd = 9f; g.Orbs.Clear(); g.Coins.Clear(); g.Loots.Clear(); foreach (var id in g.Enemies.Keys.ToList()) if (!foes.Contains(g.Enemies[id])) g.Enemies.Remove(id); foreach (var e in foes) { e.FireT = 99f; e.Hp = e.MaxHp; e.SlowT = 0f; }
        HostInput = () => new PlayerInput { AimAt = home + new V2(220f, 0f), Fire = !alt && at >= 4 && at < 104, WeaponAction = alt && at >= 14 && at < 18 }; me.Pos = me.Disp = home; if (i < 0) ally.Hp = hp; ally.Pos = ally.Disp = mate; Step(host); me.InvulnT = 0f; me.Flash = 0f; me.Pos = me.Disp = home; me.Aim = 0f; foreach (var e in foes) e.Disp = e.Pos;
      } else {
        g.Effects.Clear(); me.Pos = me.Disp = home + ArenaApp.FnBody(t); me.Aim = 0f; me.AimAt = me.Pos + new V2(220f, 0f); ally.Hp = ally.MaxHp * (0.35f + 0.5f * ArenaApp.FnHeals.Count(h => t > h) / ArenaApp.FnHeals.Length);
        for (int k = 0; k < foes.Count; k++) { var e = foes[k]; bool fl, st; Vector3 at = ArenaApp.FnFoe(k, t, out fl, out st); e.Pos = e.Disp = home + new V2(at.x, at.y); e.Ang = MathX.Pi; e.StunT = st ? 0.3f : 0f; e.FireT = 99f; e.AirFrom = 0f; e.AirMax = 0.96f; e.AirT = at.z <= 0.3f ? 0f : 0.96f * (1f - Mathf.Asin(Mathf.Clamp01(at.z / 60.8f)) / MathX.Pi); e.Flash = fl ? 0.1f : 0f; }
        var sh = ArenaApp.FnShakes; for (int k = 0; k < sh.Length; k += 2) { float a = t - sh[k]; if (a >= 0f && a < 0.25f) shake += V2.FromAngle(real * 95f + k) * (sh[k + 1] * (1f - a / 0.25f) * 0.6f); } }
      ally.Pos = ally.Disp = mate; ally.Aim = 0f; ally.InvulnT = 0f; ally.Flash = 0f;
      Time.time += dt; Time.unscaledTime += dt; Time.deltaTime = Time.unscaledDeltaTime = dt; Time.frameCount++;
      set("camZoom", zoom); set("camFocus", (Environment.GetEnvironmentVariable("FANBODY") == "1" ? me.Pos + new V2(6f, -10f) : cam) + shake); set("tdLean", V2.Zero); set("aimLine", false); set("trauma", 0f);
      if (i >= from && (i - from) % every == 0) { GpuRecord(name + "-" + n++.ToString("000"), true, frame); steps.Add(Environment.GetEnvironmentVariable("FANLABEL") == "1" ? t.ToString("0.00", inv) : ""); } else { Graphics.Card = (m, x, y, z) => { }; frame(); Graphics.Card = null; }
      GL.Tris.Clear(); GUI.Log.Clear();
    }
    File.WriteAllLines(name + ".steps", steps); Console.Error.WriteLine("{0} frames", n); Environment.Exit(0); return true;
  }
}
