using System; using System.Collections.Generic; using System.IO; using System.Linq; using System.Reflection; using Arena; using UnityEngine;
// SWARMMOCK=<look>[,<every>] (GPU=1 VIEW=3d; swarmmock.sh runs it): the Needle Swarm's rework acted out by the real figure and enemies in the real arena, with the game's 3D draw code
// (Docs/NeedleSwarmRework.md says what each look is). A mockup: no rules are played, but for today and today-alt, which are the game itself.
// Fire: wings, screw, flock. Alt: storm, lance, maiden, maw, lotus. The game has none of it: swarmmock.sh compiles copies of a few files that ask NwBody, NwFx and SwarmClip first.
// Every needle is flown: a look only says where each should be now (NwSpot), and springs take it there, so one shape pours into the next.
// The small helpers are other mockups': Ro... ShotOrbMock.cs, An... ShotNeedleMock.cs, Bw... ShotBrawlerMock.cs.
namespace Arena {
  public partial class ArenaApp {
    public static string nwLook; public static float nwT, nwDt; public static V2 nwHome; static HmClip nwClip;
    public static bool NwOn => nwLook != null && !nwLook.StartsWith("today");
    static readonly Rgba NwRed = new Rgba(0.84f, 0.05f, 0.14f), NwHot = new Rgba(1f, 0.3f, 0.36f), NwPale = new Rgba(1f, 0.82f, 0.82f), NwDark = new Rgba(0.34f, 0.01f, 0.05f), NwBlack = new Rgba(0.1f, 0f, 0.015f);
    static Vector3 Nw(float x, float y, float z) => new Vector3(nwHome.X + x, nwHome.Y + y, Mathf.Max(0.5f, z));
    static Vector3 NwUp => new Vector3(0f, 0f, 1f);

    // ---- what the body does (HemoClips.cs's language)
    static readonly Dictionary<string, string> NwClips = new Dictionary<string, string> {
      // arms thrown open, a swipe from each side, up off the floor with both wings high, and both brought together
      ["wings"] = "h 0 14 9 25,.12 11 6 30,.26 4 22 38,.34 -2 23 36,.42 25 1 28,.5 18 -13 24,.62 7 13 30,.76 4 20 34,.95 5 17 40,1.08 2 20 58,1.17 2 18 59,1.25 27 4 27,1.5 25 5 25,1.9 14 9 25"
        + "|l 0 9 -11 22,.12 11 -6 28,.26 4 -22 38,.42 -3 -18 30,.54 -2 -23 36,.62 2 -23 36,.7 25 -1 28,.78 18 13 24,.95 5 -17 38,1.08 2 -20 58,1.17 2 -18 59,1.25 27 -4 27,1.5 25 -5 25,1.9 9 -11 22"
        + "|w 0 9,.34 42,.42 -36,.54 -38,.62 -44,.7 36,.84 24,1.0 0,1.5 0,1.9 9|n 0 7,.26 -8,.34 -4,.42 24,.6 8,.7 26,.95 10,1.12 -24,1.25 38,1.5 30,1.9 7|c 0 2,.34 5,.42 7.5,.6 5,.7 8,.95 9.5,1.1 0,1.25 10.5,1.5 8,1.9 2|u .95 0,1.06 15,1.16 18,1.24 0"
        + "|R 0 -5 6.5 0,.34 -9 8 0,.42 9 8 0,.62 9 8 0,.7 -9 8 0,.95 -8 8 0,1.1 -10 8 6,1.24 -13 9 0,1.5 -13 9 0,1.9 -5 6.5 0|L 0 5.5 -6 0,.34 8 -7 0,.42 -8 -7 0,.62 -8 -7 0,.7 13 -7 0,.95 8 -7 0,1.1 2 -7 11,1.24 15 -8 0,1.5 15 -8 0,1.9 5.5 -6 0"
        + "|e .32 0,.35 1,.48 1,.54 0,1.15 0,1.18 1,1.35 1,1.45 0|E .6 0,.63 1,.76 1,.82 0,1.15 0,1.18 1,1.35 1,1.45 0|g .9 0,1.08 1,1.2 0",
      // both hands wound back at the hip, and driven out; leaning into it while it bores; the last shove
      ["screw"] = "h 0 14 9 25,.14 -4 13 24,.22 -5 13 24,.34 24 5 29,.8 25 5 29,1.2 23 5 29,1.3 12 8 27,1.38 29 3 30,1.6 27 4 30,2.1 14 9 25|l 0 9 -11 22,.14 0 3 22,.22 -1 3 22,.34 24 -5 27,.8 25 -5 27,1.2 23 -5 27,1.3 12 -8 25,1.38 29 -3 28,1.6 27 -4 28,2.1 9 -11 22"
        + "|w 0 9,.16 46,.22 48,.34 -6,.6 6,.9 -6,1.2 6,1.38 0,2.1 9|n 0 7,.16 -6,.34 24,1.2 26,1.3 4,1.38 40,1.6 34,2.1 7|c 0 2,.16 7,.34 8,1.2 9,1.38 10.5,1.6 9,2.1 2|R 0 -5 6.5,.16 -9 8,.34 -12 9,1.6 -13 9,2.1 -5 6.5|L 0 5.5 -6,.16 6 -6,.34 13 -7,1.6 15 -7,2.1 5.5 -6"
        + "|g .02 0,.2 1,.3 0,1.2 .6,1.36 0|e .22 0,.25 1,.38 1,.45 0,1.3 0,1.33 1,1.46 1,1.55 0|E .22 0,.25 1,.38 1,.45 0,1.3 0,1.33 1,1.46 1,1.55 0",
      // one hand leads it, like a conductor's: out, over, back through, down
      ["flock"] = "h 0 14 9 25,.14 4 18 46,.24 2 16 52,.36 27 4 30,.5 24 -10 26,.66 14 16 50,.8 20 12 46,.96 26 -6 26,1.1 8 -12 34,1.24 4 10 56,1.4 27 4 26,1.55 24 12 30,1.75 8 16 40,2.05 14 9 25|l 0 9 -11 22,.2 -4 -18 28,.4 -2 -16 24,.66 -6 -18 34,.96 0 -16 22,1.24 -6 -18 36,1.4 2 -16 22,2.05 9 -11 22"
        + "|w 0 9,.22 32,.38 -16,.5 -30,.68 22,.96 -26,1.24 26,1.4 -18,1.6 -6,2.05 9|n 0 7,.22 -10,.38 22,.66 -4,.96 22,1.24 -14,1.4 28,2.05 7|c 0 2,.22 1,.38 7,.66 2,.96 7,1.24 1,1.4 8.5,1.7 4,2.05 2|s .3 0,.5 -6,.68 6,.96 -6,1.24 5,1.5 0|R 0 -5 6.5,.36 -9 8,1.7 -9 8,2.05 -5 6.5|L 0 5.5 -6,.36 12 -7,1.7 12 -7,2.05 5.5 -6"
        + "|e .1 0,.16 1,1.7 1,1.85 0|g .05 0,.2 .5,1.7 .5,1.9 0",
      // both arms hauled up at the sky, held there; dropped; then a fist closed on it and torn back
      ["storm"] = "h 0 14 9 25,.12 13 8 14,.36 8 12 56,.6 7 14 58,.72 6 14 58,.82 24 9 20,1.3 23 10 20,1.4 27 4 28,1.48 27 3 29,1.6 -8 17 30,1.85 -7 17 30,2.2 14 9 25|l 0 9 -11 22,.12 13 -8 14,.36 8 -12 56,.6 7 -14 58,.72 6 -14 58,.82 22 -12 18,1.3 20 -13 18,1.48 18 -8 28,1.6 2 -18 26,1.85 2 -18 26,2.2 9 -11 22"
        + "|w 0 9,.3 0,.72 0,1.3 -6,1.48 -18,1.6 44,1.85 40,2.2 9|n 0 7,.12 28,.36 -14,.72 -22,.82 34,1.3 26,1.48 30,1.6 -22,1.85 -14,2.2 7|c 0 2,.12 9,.36 0,.72 -1,.82 10,1.3 8,1.48 9,1.6 9,1.85 7,2.2 2|u .2 0,.5 4,.72 6,.8 0|g .06 0,.3 1,.7 1,.8 0,1.3 0,1.45 1,1.62 0"
        + "|R 0 -5 6.5,.8 -10 9,1.5 -10 9,1.6 -14 9,1.85 -14 9,2.2 -5 6.5|L 0 5.5 -6,.8 12 -8,1.5 12 -8,1.6 9 -7,1.85 9 -7,2.2 5.5 -6|e .1 0,.14 1,.4 1,.5 0,.72 0,.75 1,.9 1,1 0,1.48 0,1.51 1,1.7 1,1.8 0|E .1 0,.14 1,.4 1,.5 0,.72 0,.75 1,.9 1,1 0",
      // a hand raised under it as it's made; drawn back with the whole side; hurled; then the fingers snapped shut
      ["lance"] = "h 0 14 9 25,.12 16 10 30,.34 6 13 52,.5 -6 14 50,.62 -10 15 48,.7 28 2 38,.78 24 -8 20,1.0 16 6 28,1.1 24 7 34,1.18 22 7 33,1.5 20 8 30,2.1 14 9 25|l 0 9 -11 22,.2 12 -12 30,.5 22 -8 36,.62 22 -8 36,.72 -6 -16 24,1.0 2 -15 24,1.5 4 -14 24,2.1 9 -11 22"
        + "|w 0 9,.34 30,.62 52,.7 -36,.8 -42,1.1 -6,1.5 0,2.1 9|n 0 7,.34 -8,.62 -20,.7 30,.8 40,1.1 10,1.5 10,2.1 7|c 0 2,.34 3,.62 6,.7 6,.8 10,1.1 4,2.1 2|u .62 0,.68 4,.75 0|s .4 0,.62 9,.7 -9,.95 0|R 0 -5 6.5 0,.5 -12 8 0,.62 -12 8 0,.72 -2 8 6,.84 10 8 0,1.5 10 8 0,2.1 -5 6.5 0|L 0 5.5 -6 0,.5 9 -6 4,.66 15 -7 0,1.5 15 -7 0,2.1 5.5 -6 0"
        + "|g .05 0,.3 1,.6 1,.68 0,1.0 0,1.1 1,1.2 0|e .58 0,.62 1,.85 1,.95 0|E .6 0,.64 1,.74 1,.82 0",
      // flung out with both hands; the hands closed by main force, shaking; wrung over; thrown open
      ["maiden"] = "h 0 14 9 25,.1 6 14 28,.2 26 10 32,.34 22 20 34,.55 21 19 33,.9 19 12 31,1.0 18 2 29,1.25 17 2 30,1.36 15 2 26,1.5 14 2 26,1.62 16 22 42,1.85 15 20 38,2.2 14 9 25|l 0 9 -11 22,.1 6 -14 26,.2 26 -10 32,.34 22 -20 34,.55 21 -19 33,.9 19 -12 31,1.0 18 -2 29,1.25 17 -2 28,1.36 15 -2 31,1.5 14 -2 31,1.62 16 -22 42,1.85 15 -20 38,2.2 9 -11 22"
        + "|w 0 9,.3 0,1.2 0,1.36 26,1.5 26,1.62 0,2.2 9|n 0 7,.1 -4,.2 24,.5 8,.9 16,1.0 30,1.3 24,1.5 30,1.62 -16,1.85 -10,2.2 7|c 0 2,.2 6,.55 4,.95 8,1.0 10,1.5 10.5,1.62 1,1.85 2,2.2 2|u 1.5 0,1.62 4,1.72 0|R 0 -5 6.5,.2 -9 8,1.85 -9 8,2.2 -5 6.5|L 0 5.5 -6,.2 12 -7,1.85 12 -7,2.2 5.5 -6"
        + "|g .3 0,.6 .6,.95 1,1.5 1,1.6 0|e .08 0,.12 1,.3 1,.4 0,.95 0,.97 1,1.08 1,1.15 0,1.5 0,1.54 1,1.7 1,1.8 0|E .08 0,.12 1,.3 1,.4 0,.95 0,.97 1,1.08 1,1.15 0,1.5 0,1.54 1,1.7 1,1.8 0",
      // a palm driven to the floor; the arms opened like a jaw, one over the other; snapped shut twice; worried; let go
      ["maw"] = "h 0 14 9 25,.1 8 11 44,.2 20 5 8,.36 20 6 7,.5 18 8 30,.64 15 9 54,.73 25 1 31,.84 22 4 38,.94 17 8 50,1.03 26 1 30,1.12 25 6 29,1.2 25 -4 30,1.28 25 5 29,1.36 25 -2 30,1.46 22 4 16,1.62 20 8 22,2.1 14 9 25"
        + "|l 0 9 -11 22,.2 4 -16 26,.36 6 -15 24,.5 18 -6 20,.64 16 -6 12,.73 25 -1 26,.84 22 -3 20,.94 18 -6 13,1.03 26 -1 25,1.12 25 4 24,1.2 25 -6 25,1.28 25 3 24,1.36 25 -4 25,1.46 21 -4 12,1.62 18 -9 20,2.1 9 -11 22"
        + "|w 0 9,.1 24,.2 -16,.5 0,1.06 0,1.14 14,1.22 -14,1.3 14,1.38 -10,1.5 0,2.1 9|n 0 7,.1 -8,.2 44,.36 44,.5 14,.64 -10,.73 24,.94 2,1.03 32,1.36 28,1.46 42,1.62 24,2.1 7|c 0 2,.1 1,.2 11,.36 11,.64 3,.73 8,.94 4,1.03 10,1.36 9,1.46 11.5,1.62 8,2.1 2"
        + "|R 0 -5 6.5,.2 -11 9,1.62 -11 9,2.1 -5 6.5|L 0 5.5 -6,.2 13 -7,1.62 13 -7,2.1 5.5 -6|g .25 0,.5 .8,1.4 .8,1.5 0|e .08 0,.12 1,.26 1,.34 0,.62 0,.66 1,.8 1,.86 0,.94 0,.97 1,1.1 1,1.18 0|E .62 0,.66 1,.8 1,.86 0,.94 0,.97 1,1.1 1,1.18 0",
      // both hands into the floor; drawn up together over the head, the bud closing round it; thrown wide on one leg; and a whirl that scatters it
      ["lotus"] = "h 0 14 9 25,.1 10 8 42,.2 14 12 7,.32 14 12 7,.5 9 3 30,.72 7 2 56,.8 7 2 57,.9 9 24 40,1.1 8 25 34,1.3 9 20 30,1.42 12 24 30,1.7 12 22 28,2.2 14 9 25|l 0 9 -11 22,.1 10 -8 42,.2 14 -12 7,.32 14 -12 7,.5 9 -3 30,.72 7 -2 56,.8 7 -2 57,.9 9 -24 40,1.1 8 -25 34,1.3 9 -20 30,1.42 12 -24 30,1.7 12 -22 28,2.2 9 -11 22"
        + "|w 0 9,.2 0,1.8 0,2.2 9|n 0 7,.2 40,.32 42,.5 10,.72 -12,.8 -14,.9 -4,1.2 2,1.3 14,1.42 4,1.7 6,2.2 7|c 0 2,.1 0,.2 11,.32 11.5,.72 0,.8 -1,.9 3,1.3 8,1.42 3,1.7 4,2.2 2|u .7 0,.8 6,.9 0,1.3 0,1.4 7,1.56 0|y 1.28 0,1.4 -190,1.56 -360|R 0 -5 7,.2 -7 9,1.7 -7 9,2.2 -5 6.5|L 0 5.5 -7,.2 8 -9,1.7 8 -9,2.2 5.5 -6"
        + "|g .1 0,.3 .8,.78 1,.88 0|e .08 0,.1 1,.24 1,.3 0,.82 0,.85 1,1.05 1,1.15 0,1.28 0,1.31 1,1.56 1,1.66 0|E .08 0,.1 1,.24 1,.3 0,.82 0,.85 1,1.05 1,1.15 0,1.28 0,1.31 1,1.56 1,1.66 0" };

    /// HemoMoves.cs, as its pose is made: this look's move, at its own time.
    static HmClip NwBody(Player p, HmBody b, float now) {
      if (!NwOn || p.Weapon.Id != WeaponId.NeedleSwarm) return null; if (nwClip == null) nwClip = new HmClip(NwClips[nwLook], 9f);
      b.At = now - nwT; b.Began = now - 1f; b.Pace = 1f; return nwClip;
    }

    // ---- when and where
    public static readonly Dictionary<string, float> NwEnds = new Dictionary<string, float> { ["wings"] = 2.3f, ["screw"] = 2.5f, ["flock"] = 2.45f, ["storm"] = 2.5f, ["lance"] = 2.4f, ["maiden"] = 2.5f, ["maw"] = 2.5f, ["lotus"] = 2.5f, ["today"] = 3f, ["today-alt"] = 2.4f };
    public static readonly Dictionary<string, float[]> NwStops = new Dictionary<string, float[]> { ["wings"] = new[] { 0.42f, 0.04f, 0.7f, 0.04f, 1.27f, 0.08f }, ["screw"] = new[] { 1.38f, 0.05f, 1.6f, 0.06f }, ["flock"] = new[] { 0.5f, 0.02f, 1.0f, 0.02f, 1.42f, 0.04f }, ["storm"] = new[] { 0.84f, 0.04f, 1.55f, 0.08f },
      ["lance"] = new[] { 0.72f, 0.02f, 0.78f, 0.07f, 1.12f, 0.07f }, ["maiden"] = new[] { 1.0f, 0.09f, 1.38f, 0.06f }, ["maw"] = new[] { 0.72f, 0.07f, 1.03f, 0.09f }, ["lotus"] = new[] { 0.86f, 0.04f, 0.96f, 0.03f, 1.36f, 0.05f }, ["today"] = new float[0], ["today-alt"] = new float[0] };
    public static readonly Dictionary<string, float[]> NwShakes = new Dictionary<string, float[]> { ["wings"] = new[] { 0.42f, 5f, 0.7f, 5f, 1.27f, 10f }, ["screw"] = new[] { 0.5f, 2f, 0.7f, 2f, 0.9f, 2.5f, 1.1f, 3f, 1.38f, 6f, 1.6f, 9f }, ["flock"] = new[] { 0.5f, 3f, 1.0f, 3f, 1.42f, 6f }, ["storm"] = new[] { 0.84f, 7f, 1.02f, 6f, 1.19f, 6f, 1.55f, 9f },
      ["lance"] = new[] { 0.72f, 6f, 0.79f, 9f, 1.12f, 10f }, ["maiden"] = new[] { 1.0f, 10f, 1.38f, 8f }, ["maw"] = new[] { 0.44f, 4f, 0.72f, 9f, 1.03f, 11f, 1.5f, 6f }, ["lotus"] = new[] { 0.38f, 4f, 0.86f, 8f, 0.96f, 7f, 1.06f, 7f, 1.36f, 6f }, ["today"] = new float[0], ["today-alt"] = new float[0] };
    /// Where the camera looks, and how close.
    public static readonly Dictionary<string, float[]> NwCam = new Dictionary<string, float[]> { ["wings"] = new[] { 104f, -82f, 2.4f }, ["screw"] = new[] { 142f, 0f, 2.75f }, ["flock"] = new[] { 138f, -8f, 2.8f }, ["storm"] = new[] { 124f, -56f, 2.5f }, ["lance"] = new[] { 128f, -10f, 2.75f }, ["maiden"] = new[] { 126f, -22f, 2.75f }, ["maw"] = new[] { 122f, -10f, 2.85f }, ["lotus"] = new[] { 4f, -14f, 2.85f }, ["today"] = new[] { 92f, 4f, 2.8f }, ["today-alt"] = new[] { 128f, 0f, 2.8f } };
    /// The body's own way.
    public static V2 NwWay(float t) => new V2(nwLook == "wings" ? 10f * RoOut(t, 0.36f, 0.46f) + 10f * RoOut(t, 0.64f, 0.74f) - 6f * RoS(t, 0.95f, 1.1f) + 22f * RoS(t, 1.14f, 1.25f) - 36f * RoS(t, 1.6f, 2.1f) : nwLook == "screw" ? -7f * RoS(t, 0.4f, 1.3f) + 20f * RoOut(t, 1.33f, 1.45f) - 13f * RoS(t, 1.8f, 2.2f)
      : nwLook == "lance" ? 24f * RoOut(t, 0.64f, 0.82f) - 24f * RoS(t, 1.4f, 2f) : nwLook == "storm" ? -12f * RoOut(t, 1.5f, 1.64f) + 12f * RoS(t, 1.9f, 2.2f) : 0f, 0f);
    public static readonly Dictionary<string, V2[]> NwFoes = new Dictionary<string, V2[]> {
      ["wings"] = new[] { new V2(92f, -36f), new V2(104f, 30f), new V2(140f, -4f), new V2(206f, -38f), new V2(214f, 32f) }, ["screw"] = new[] { new V2(104f, 5f), new V2(150f, -8f), new V2(198f, 7f), new V2(166f, -64f), new V2(212f, 62f) },
      ["flock"] = new[] { new V2(128f, -46f), new V2(176f, -6f), new V2(232f, 34f), new V2(238f, -48f), new V2(140f, 52f) }, ["storm"] = new[] { new V2(152f, -40f), new V2(232f, -42f), new V2(194f, 4f), new V2(150f, 46f), new V2(244f, 40f) },
      ["lance"] = new[] { new V2(108f, 2f), new V2(160f, -6f), new V2(212f, 5f), new V2(214f, -66f), new V2(222f, 66f) }, ["maiden"] = new[] { new V2(150f, -34f), new V2(238f, -36f), new V2(196f, 0f), new V2(160f, 42f), new V2(232f, 40f) },
      ["maw"] = new[] { new V2(150f, -22f), new V2(214f, -26f), new V2(184f, 6f), new V2(150f, 38f), new V2(220f, 34f) }, ["lotus"] = new[] { new V2(66f, -22f), new V2(52f, 48f), new V2(-44f, 54f), new V2(-70f, -12f), new V2(-8f, -72f), new V2(112f, 22f), new V2(-112f, 34f), new V2(92f, -68f) },
      ["today"] = new[] { new V2(150f, -12f), new V2(96f, 84f), new V2(176f, -84f) }, ["today-alt"] = new[] { new V2(170f, -34f), new V2(182f, 30f), new V2(236f, -2f) } };
    static V2 NwF(int k) => NwFoes[nwLook][k];
    static readonly V2 NwSky = new V2(194f, 2f), NwCage = new V2(194f, 2f), NwBite = new V2(184f, 4f);
    static readonly float[] NwFall = { 0.84f, 1.02f, 1.19f }, NwBloom = { 0.86f, 0.96f, 1.06f };
    const float NwRip = 1.55f, NwThrow = 0.68f, NwPlant = 0.79f, NwBlow = 1.12f, NwShut = 1.0f, NwBack = 1.38f, NwScatter = 1.36f, NwLoose = 1.38f, NwEnd = 1.6f;
    /// When the lance goes through foe k.
    static float NwSkewer(int k) => NwThrow + (NwF(k).X - 40f) / 2300f;

    /// Where foe k is (z: off the floor), and what of it is lit.
    public static Vector3 NwFoe(int k, float t, out bool flash, out bool stun) {
      V2 s = NwF(k); var p = new Vector3(s.X, s.Y, 0f); float fl = 99f; stun = false; Func<V2, V2> from = c => { var d = s - c; return d.Length < 1f ? new V2(1f, 0f) : d.Normalized(); }; Action<float> hit = at => { if (t >= at) fl = Mathf.Min(fl, t - at); };
      switch (nwLook) {
        case "wings": if (k < 3) { hit(0.42f); hit(0.7f); p.x += 8f * RoOut(t, 0.42f, 0.54f) + 8f * RoOut(t, 0.7f, 0.82f); p.y += -12f * RoOut(t, 0.42f, 0.54f) + 12f * RoOut(t, 0.7f, 0.82f); p.z = 6f * Mathf.Sin(MathX.Pi * RoL(t, 0.42f, 0.56f)) + 6f * Mathf.Sin(MathX.Pi * RoL(t, 0.7f, 0.84f)); } stun = t > 0.42f && k < 3; { float h = 1.25f + s.X / 2200f; hit(h); hit(h + 0.05f); p = RoFly(p, new V2(70f, s.Y * 0.35f), t, h, 42f, 0.6f); } break;
        case "screw": {
          float at = 0.34f + (s.X - 80f) / 420f; if (k > 2) at = 0.72f; float pull = RoS(t, at, at + 0.3f); stun = t > at; if (k > 2) { p.y = Mathf.Lerp(s.Y, s.Y > 0f ? 13f : -13f, RoS(t, 0.56f, 0.9f)); p.x += 12f * pull; } else { p.x = Mathf.Lerp(s.X, 168f + 22f * k, 0.75f * pull); p.y = s.Y * (1f - 0.5f * pull); }
          if (t > at && t < NwLoose) { p.x += 1.8f * Mathf.Sin(t * 71f + k); p.y += 2.2f * Mathf.Sin(t * 53f + k * 2f); p.z = 9f * pull + 2f * Mathf.Sin(t * 47f + k); if (MathX.Fmod(t + k * 0.05f, 0.16f) < 0.06f) fl = 0f; } else if (t >= NwLoose) { p.z = 9f * (1f - RoS(t, NwLoose, NwLoose + 0.3f)); float g = NwLoose + 0.01f * k; hit(g); p = RoFly(p, new V2(58f, (s.Y > 0f ? 1f : -1f) * (16f + 9f * k)), t, g, 52f, 0.65f); } break; }
        case "flock": { float[] h = k == 0 ? new[] { 0.44f, 1.3f } : k == 1 ? new[] { 0.5f, 1.0f, 1.38f } : k == 2 ? new[] { 0.58f, 0.92f, 1.44f } : k == 3 ? new[] { 0.72f, 1.42f } : new[] { 0.84f, 1.08f }; for (int i = 0; i < h.Length; i++) { bool last = i == h.Length - 1; hit(h[i]); hit(h[i] + 0.09f); float sgn = i % 2 == 0 ? 1f : -1f; if (!last) { p.x += 9f * sgn * RoOut(t, h[i], h[i] + 0.14f); p.z += 9f * Mathf.Sin(MathX.Pi * RoL(t, h[i], h[i] + 0.2f)); } else p = RoFly(p, new V2(k == 0 || k == 4 ? -16f : 34f, 16f * (s.Y > 0f ? 1f : -1f)), t, h[i], 40f, 0.6f); } stun = t > h[0]; break; }
        case "storm": { for (int i = 0; i < 3; i++) { float h = NwFall[i] + 0.02f * RoH(k + i); hit(h); hit(h + 0.07f); } stun = t > 0.84f; float h2 = NwRip + 0.05f + 0.00018f * s.X; hit(h2); p = RoFly(p, new V2(-62f, -s.Y * 0.35f), t, h2, 40f, 0.55f); break; }
        case "lance": if (k < 3) {  // run through, carried off on it, pinned in the air, blown off it
            float h = NwSkewer(k); stun = t > h; hit(h); hit(NwPlant); if (t > h) { Vector3 on = NwStrung(k, t); float u = RoS(t, h, h + 0.05f); p = Vector3.Lerp(p, on, u); if (t > NwPlant && t < NwBlow) { p.x += 1.3f * Mathf.Sin(t * 38f + k * 2f); p.z += 1.6f * Mathf.Sin(t * 31f + k); } } if (t > NwBlow) { hit(NwBlow); Vector3 q = NwStrung(k, NwBlow); p = new Vector3(q.x, q.y, q.z * (1f - RoS(t, NwBlow, NwBlow + 0.45f))); p = RoFly(p, new V2(-26f + 40f * k, k == 1 ? -44f : 34f), t, NwBlow, 54f, 0.65f); } }
          else { float h = NwBlow + 0.05f; hit(h); hit(h + 0.06f); stun = t > h; p = RoFly(p, from(new V2(228f, 0f)) * 34f, t, h, 30f); } break;
        case "maiden": { V2 d = s - NwCage; float close = 0.16f * RoS(t, 0.55f, 0.95f) + 0.5f * RoOut(t, NwShut, NwShut + 0.07f); p.x = NwCage.X + d.X * (1f - close); p.y = NwCage.Y + d.Y * (1f - close); stun = t > 0.5f; hit(NwShut + 0.01f); hit(NwShut + 0.09f); hit(NwBack); hit(NwBack + 0.07f); if (t > NwShut && t < NwBack) { float a = RoOut(t, NwShut, NwShut + 0.15f); p.z = 15f * a; p.x += 1.5f * Mathf.Sin(t * 44f + k); p.y += 1.5f * Mathf.Sin(t * 37f + k * 2f); } if (t >= NwBack) { p.z = 15f * (1f - RoS(t, NwBack, NwBack + 0.4f)); p = RoFly(p, from(NwCage) * 46f, t, NwBack, 56f, 0.7f); } break; }
        case "maw": { V2 d = s - NwBite; float close = 0.4f * RoOut(t, 0.72f, 0.8f) + 0.22f * RoOut(t, 1.03f, 1.1f); stun = t > 0.46f; hit(0.72f); hit(0.8f); hit(1.03f); hit(1.11f); V2 w = NwWorry(t); p.x = NwBite.X + d.X * (1f - close) + w.X; p.y = NwBite.Y + d.Y * (1f - close * 0.5f); p.z = 12f * RoS(t, 0.66f, 0.74f) * (1f - 0.6f * RoS(t, 0.84f, 0.94f)) + 10f * RoS(t, 0.98f, 1.05f);
            if (t > 1.06f && t < 1.44f && MathX.Fmod(t + k * 0.05f, 0.16f) < 0.06f) fl = 0f; if (t > 1.44f) { p.z *= 1f - RoS(t, 1.44f, 1.5f); hit(1.5f); p = RoFly(p, from(NwBite) * 58f, t, 1.5f, 78f, 0.72f); } break; }
        case "lotus": { float r = s.Length; int ring = r < 74f && k % 2 == 0 ? 0 : r < 78f ? 1 : 2; float h = NwBloom[ring]; hit(h); stun = t > h; p = RoFly(p, s.Normalized() * (ring == 2 ? 20f : 34f), t, h, ring == 2 ? 22f : 34f, 0.42f); float h2 = NwScatter + 0.02f + r / 1500f; hit(h2); if (t > h2) p = RoFly(p, s.Normalized() * 30f, t, h2, 38f, 0.6f); break; }
      }
      flash = fl < 0.09f; return p;
    }
    static Vector3 NwFoeAt(int k, float t, float z = 20f) { bool a, b; var p = NwFoe(k, t, out a, out b); return Nw(p.x, p.y, p.z + z); }
    static V2 NwWorry(float t) { float on = RoS(t, 1.08f, 1.14f) * (1f - RoS(t, 1.38f, 1.44f)); return new V2(15f * on * Mathf.Sin((t - 1.08f) * 38f), 0f); }

    // ---- the needles
    struct NwN { public Vector3 P, V, D, Was; public float S, Hot, A; public bool On; }
    /// Where a needle should be: P, pointing along D as far as Aim says (else the way it flies), K how hard it's drawn there, Hold how nailed to it; S its size, Hot how lit.
    struct NwAt { public Vector3 P, D; public float K, Aim, Hold, S, Hot, A; }
    public const int NwMany = 200; static readonly NwN[] nwN = new NwN[NwMany]; int nwFrame = -1;
    static NwAt NwTo(Vector3 p, Vector3 d, float k, float aim, float hold = 0f, float s = 1.25f, float hot = 0f, float a = 1f) => new NwAt { P = p, D = d, K = k, Aim = aim, Hold = hold, S = s, Hot = hot, A = a };
    static NwAt NwMix(NwAt a, NwAt b, float u) => u <= 0f ? a : u >= 1f ? b : new NwAt { P = Vector3.Lerp(a.P, b.P, u), D = Vector3.Lerp(a.D, b.D, u), K = Mathf.Lerp(a.K, b.K, u), Aim = Mathf.Lerp(a.Aim, b.Aim, u), Hold = Mathf.Lerp(a.Hold, b.Hold, u), S = Mathf.Lerp(a.S, b.S, u), Hot = Mathf.Lerp(a.Hot, b.Hot, u), A = Mathf.Lerp(a.A, b.A, u) };
    static Vector3 NwMe(float t, float z) { V2 b = NwWay(t); return Nw(b.X, b.Y, z); }
    /// The ring, as the game flies it (NeedleSwarmLook.cs), a little deeper.
    static NwAt NwRing(int i, float t, float k = 62f) {
      float r = 24f + 50f * (RoH(i) + RoH(i + 211) + RoH(i + 431)) / 3f, w = 2.4f * Mathf.Sqrt(48f / r) * (0.88f + 0.24f * RoH(i + 617)), a = RoH(i + 809) * MathX.Tau + t * w; V2 d = V2.FromAngle(a) * (r + 5f * Mathf.Sin(t * 1.7f + i)); Vector3 me = NwMe(t, 0f);
      return NwTo(new Vector3(me.x + d.X, me.y + d.Y, 20f + 12f * (RoH(i + 1013) - 0.5f) + 7f * Mathf.Sin(a + t * 0.8f + i * 0.01f)), new Vector3(-d.Y, d.X, 0f), k, 0.2f);
    }
    /// Spent needles: gone at t0, then siphoned back out of you, one after the other, into the ring.
    static NwAt NwSiphon(int i, float t, float t0, float over = 0.5f) { float at = t0 + over * RoH(i + 77), age = t - at; if (age < 0f) return NwTo(NwMe(t, 24f) + RoFace(i * 2.4f) * 3f, RoFace(i * 2.4f), 60f, 0f, 1f, 1f, 1f, 0f); var n = NwRing(i, t, 14f + 120f * age); n.A = Mathf.Min(1f, age * 9f); n.Hot = 1f - RoL(age, 0f, 0.3f); return n; }

    /// A run of values: t v, t v, ... eased from one to the next.
    static float NwKey(float t, params float[] q) { if (t <= q[0]) return q[1]; for (int i = 2; i < q.Length; i += 2) if (t < q[i]) return Mathf.Lerp(q[i - 1], q[i + 1], RoS(t, q[i - 2], q[i])); return q[q.Length - 1]; }
    static Vector3 NwDir(float az, float el) => new Vector3(Mathf.Cos(az) * Mathf.Cos(el), Mathf.Sin(az) * Mathf.Cos(el), Mathf.Sin(el));

    // wings: where a wing is rooted, where it reaches, which way its feathers hang
    static void NwWing(float t, int side, out Vector3 root, out Vector3 to, out Vector3 hang, out float len) {
      float az, el, flat; if (side > 0) { az = NwKey(t, 0.1f, 150f, 0.27f, 112f, 0.35f, 138f, 0.47f, -46f, 0.56f, -52f, 0.74f, 105f, 0.95f, 112f, 1.12f, 88f, 1.17f, 84f, 1.26f, 10f, 1.5f, 8f); el = NwKey(t, 0.1f, 60f, 0.27f, 34f, 0.35f, 20f, 0.42f, 1f, 0.5f, 2f, 0.74f, 40f, 0.95f, 24f, 1.12f, 66f, 1.17f, 64f, 1.26f, -4f); flat = NwKey(t, 0.27f, 0f, 0.37f, 1f, 0.52f, 1f, 0.72f, 0f, 1.16f, 0f, 1.25f, 0.8f); }
      else { az = -NwKey(t, 0.1f, 150f, 0.27f, 112f, 0.45f, 120f, 0.63f, 138f, 0.75f, -46f, 0.84f, -50f, 1.0f, 70f, 1.12f, 88f, 1.17f, 84f, 1.26f, 10f, 1.5f, 8f); el = NwKey(t, 0.1f, 60f, 0.27f, 34f, 0.5f, 38f, 0.63f, 20f, 0.7f, 1f, 0.8f, 2f, 1.0f, 36f, 1.12f, 66f, 1.17f, 64f, 1.26f, -4f); flat = NwKey(t, 0.55f, 0f, 0.65f, 1f, 0.82f, 1f, 0.98f, 0f, 1.16f, 0f, 1.25f, 0.8f); }
      len = NwKey(t, 0.1f, 30f, 0.3f, 92f, 0.36f, 88f, 0.44f, 122f) ; az *= Mathf.Deg2Rad; el *= Mathf.Deg2Rad; Vector3 b = NwMe(t, 0f); float lift = nwClip == null ? 0f : nwClip.C.At(KtUp, t, 0f) * 0.9f;
      root = new Vector3(b.x - 7f, b.y + side * 6f, 31f + lift); to = NwDir(az, el); Vector3 behind = new Vector3(-Mathf.Sin(az) * side, Mathf.Cos(az) * side, 0f); hang = (behind * (0.45f + 0.55f * flat) + NwUp * (-0.9f * (1f - 0.86f * flat))).normalized;
    }
    static Vector3 NwArm(Vector3 root, Vector3 to, float len, float u) => root + to * (len * u) + NwUp * (13f * Mathf.Sin(MathX.Pi * Mathf.Pow(u, 0.7f)));
    static Vector3 NwFeather(Vector3 to, Vector3 hang, float u) => Vector3.Lerp(hang, to, 0.12f + 0.8f * u * u).normalized;
    static NwAt NwWings(int i, float t) {
      const float clap = 1.22f; var ring = NwRing(i, t); if (t < 0.06f) return ring; int side = i % 2 == 0 ? 1 : -1, j = i / 2, row = j % 4, col = j / 4; float u = (col + 0.3f + 0.25f * row) / 25.6f, go = clap + 0.09f * RoH(i + 31); Vector3 root, to, hang; float len;
      if (t > go) {  // thrown off as they clap: a storm of feathers
        float age = t - go; NwWing(go, side, out root, out to, out hang, out len); Vector3 a = NwArm(root, to, len * 0.6f, u); float an = (RoH(i + 5) - 0.5f) * 0.62f; Vector3 d = new Vector3(Mathf.Cos(an), Mathf.Sin(an), -0.05f - 0.05f * RoH(i)); if (age < 0.26f) return NwTo(a + d * (age * (900f + 300f * RoH(i + 9))), d, 900f, 1f, 1f, 1.7f, 0.9f * (1f - age * 2f), 1f - RoL(age, 0.19f, 0.26f)); return NwSiphon(i, t, 1.55f, 0.45f); }
      NwWing(t, side, out root, out to, out hang, out len); Vector3 f = NwFeather(to, hang, u); float reach = (7f + 12.5f * row) * (0.62f + 0.55f * Mathf.Sin(MathX.Pi * (0.2f + 0.72f * u))); float on = RoS(t, 0.06f + 0.1f * u, 0.24f + 0.1f * u), swing = side > 0 ? RoL(t, 0.35f, 0.4f) * (1f - RoL(t, 0.5f, 0.58f)) : RoL(t, 0.63f, 0.68f) * (1f - RoL(t, 0.78f, 0.86f));
      var w = NwTo(NwArm(root, to, len, u) + f * reach, f, 700f, 1f, 0.85f, 1.55f + 0.5f * (row / 3f) + 0.25f * swing, 0.15f + 0.6f * swing + 0.5f * RoS(t, 1.02f, 1.16f)); return NwMix(ring, w, on);
    }

    // screw: the cone it bores with
    static float NwBore(float t) => 62f + 168f * RoS(t, 0.3f, 0.95f) + 8f * Mathf.Sin(t * 23f) * RoL(t, 0.6f, 0.8f);
    static Vector3 NwBoreAt(float t) { Vector3 m = NwMe(t, 27f); m.x += 26f + 330f * RoL(t, NwLoose, NwEnd + 0.05f) * (t > NwLoose ? 1f : 0f); return m; }
    static float NwGirth(float u, float t) => (3f + 31f * Mathf.Pow(1f - u, 0.8f)) * (0.55f + 0.45f * RoS(t, 0.3f, 0.6f)) * (1f + 0.3f * RoOut(t, NwLoose, NwLoose + 0.12f));
    static NwAt NwScrew(int i, float t) {
      var ring = NwRing(i, t); if (t < 0.05f) return ring; int flute = i % 5; float u = (i / 5 + 0.5f) / 40f; 
      if (t > NwEnd) { float age = t - NwEnd; Vector3 c = NwBoreAt(NwEnd) + new Vector3(NwBore(NwEnd) * 0.72f, 0f, 0f), d = new Vector3(0.45f + 0.5f * RoH(i), Mathf.Cos(i * 2.4f), 0.15f + 0.9f * Mathf.Abs(Mathf.Sin(i * 2.4f)) * RoH(i + 3)).normalized; if (age < 0.25f) return NwTo(c + d * (14f + 640f * age * (0.5f + 0.7f * RoH(i + 8))), d, 900f, 1f, 1f, 1.6f, 1f - age * 3f, 1f - RoL(age, 0.14f, 0.25f)); return NwSiphon(i, t, 1.86f, 0.42f); }
      float ang = flute * MathX.Tau / 5f + u * 8.2f - t * 17f, r = NwGirth(u, t), len = NwBore(t); Vector3 o = NwBoreAt(t) + new Vector3(u * len, Mathf.Cos(ang) * r, Mathf.Sin(ang) * r * 0.86f), dir = new Vector3(0.8f, Mathf.Sin(ang) * 0.62f, -Mathf.Cos(ang) * 0.62f); float on = RoS(t, 0.06f + 0.14f * (1f - u), 0.24f + 0.16f * u);
      // gathered first round both hands at the hip
      if (t < 0.24f) { Vector3 h = NwMe(t, 24f) + new Vector3(-4f, 12f, 0f); float a = i * 2.4f + t * 24f, rr = 7f + 15f * RoH(i); return NwMix(ring, NwTo(h + RoFace(a) * rr, RoFace(a + 1.57f), 420f, 0.5f, 0f, 1.3f, 0.5f), RoS(t, 0.04f, 0.18f)); }
      return NwTo(o, dir, 900f, 1f, 0.94f * on, 1.55f, 0.25f + 0.35f * u);
    }

    // flock: the way its head goes; the rest stream after it
    static readonly float[][] NwPath = { new[] { 0.06f, 20f, -20f, 40f }, new[] { 0.28f, 62f, -74f, 74f }, new[] { 0.44f, 122f, -44f, 25f }, new[] { 0.5f, 172f, -8f, 20f }, new[] { 0.58f, 226f, 32f, 24f }, new[] { 0.67f, 276f, 6f, 64f }, new[] { 0.73f, 246f, -46f, 28f }, new[] { 0.8f, 190f, -20f, 56f }, new[] { 0.85f, 144f, 48f, 26f }, new[] { 0.93f, 216f, 44f, 24f }, new[] { 1.0f, 180f, -2f, 22f }, new[] { 1.08f, 132f, 44f, 26f }, new[] { 1.18f, 92f, -30f, 74f }, new[] { 1.3f, 126f, -50f, 30f }, new[] { 1.38f, 176f, -8f, 19f }, new[] { 1.45f, 238f, 12f, 22f }, new[] { 1.56f, 282f, 58f, 52f }, new[] { 1.74f, 190f, 78f, 72f }, new[] { 1.95f, 60f, 40f, 44f }, new[] { 2.15f, 0f, 10f, 26f } };
    static Vector3 NwLead(float t) {
      var k = NwPath; int n = k.Length, i = 0; t = Mathf.Clamp(t, k[0][0], k[n - 1][0]); while (i < n - 2 && t >= k[i + 1][0]) i++; float u = (t - k[i][0]) / (k[i + 1][0] - k[i][0]), h = k[i + 1][0] - k[i][0]; Vector3 v = default(Vector3); var q = new float[3];
      for (int c = 0; c < 3; c++) { float a = k[i][c + 1], b = k[i + 1][c + 1], ma = i > 0 ? (b - k[i - 1][c + 1]) / (k[i + 1][0] - k[i - 1][0]) * h : b - a, mb = i < n - 2 ? (k[i + 2][c + 1] - a) / (k[i + 2][0] - k[i][0]) * h : b - a, u2 = u * u, u3 = u2 * u; q[c] = (2f * u3 - 3f * u2 + 1f) * a + (u3 - 2f * u2 + u) * ma + (3f * u2 - 2f * u3) * b + (u3 - u2) * mb; }
      v = Nw(q[0], q[1], Mathf.Max(12f, q[2])); return v;
    }
    static NwAt NwFlock(int i, float t) {
      var ring = NwRing(i, t); float lag = 0.21f * Mathf.Pow(RoH(i + 3), 1.3f), at = t - lag; Vector3 c = NwLead(at), v = NwLead(at + 0.012f) - NwLead(at - 0.012f); float sp = v.magnitude / 0.024f, tight = Mathf.Lerp(1.5f, 0.72f, RoL(sp, 120f, 620f)), body = Mathf.Sin(MathX.Pi * Mathf.Clamp01(0.16f + lag / 0.21f * 0.8f)); Vector3 f = v.normalized, s = new Vector3(-f.y, f.x, 0f), up = Vector3.Cross(f, s);
      float a = i * 2.4f + t * (5f + 3f * RoH(i + 40)), r = (7f + 24f * Mathf.Sqrt(RoH(i + 50))) * tight * (0.45f + 0.7f * body); Vector3 p = c + s * (Mathf.Cos(a) * r) + up * (Mathf.Sin(a) * r * 0.7f); p.z = Mathf.Max(5f, p.z); float on = RoS(t, 0.05f + 0.16f * RoH(i + 3), 0.24f + 0.16f * RoH(i + 3)) * (1f - RoS(t, 1.86f + 0.2f * RoH(i + 3), 2.1f + 0.2f * RoH(i + 3)));
      return NwMix(ring, NwTo(p, f, 560f, 0.65f, 0.3f, 1.5f, 0.15f + 0.5f * RoL(sp, 300f, 800f)), on);
    }

    // storm: a wheel of them in the sky, down in three falls, ripped out of the floor
    static V2 NwLand(int i) => NwSky + V2.FromAngle(i * 2.39996f) * (92f * Mathf.Sqrt((i + 0.5f) / NwMany));
    static float NwDrop(int i) => NwFall[i % 3] - 0.03f + 0.08f * RoH(i + 15);
    static float NwOutOf(int i) => NwRip + 0.05f * RoH(i + 25) + 0.00022f * NwLand(i).X;
    static NwAt NwStorm(int i, float t) {
      var ring = NwRing(i, t); float fall = NwDrop(i), rip = NwOutOf(i); V2 land = NwLand(i); Vector3 down = new Vector3(0.16f * (RoH(i) - 0.5f) + 0.1f, 0.2f * (RoH(i + 1) - 0.5f), -1f).normalized, floor = Nw(land.X, land.Y, 9f);
      if (t < fall) { V2 d = land - NwSky; float r = d.Length, a = d.Angle + (fall - t) * -(3.4f + 4.6f * (1f - r / 92f)); Vector3 sky = Nw(NwSky.X + Mathf.Cos(a) * r, NwSky.Y + Mathf.Sin(a) * r, 128f + 11f * Mathf.Sin(a * 3f + t * 3f) + 16f * (1f - r / 92f) + 14f * RoS(t, fall - 0.14f, fall)); float up = RoS(t, 0.1f + 0.14f * RoH(i + 5), 0.5f + 0.1f * RoH(i + 5)), turn = RoS(t, 0.56f, 0.72f); Vector3 way = Vector3.Lerp(new Vector3(-Mathf.Sin(a), Mathf.Cos(a), 0f), down, turn);
        float twist = i * 2.4f + t * 11f; Vector3 col = NwMe(t, 20f + 90f * up) + new Vector3(Mathf.Cos(twist), Mathf.Sin(twist), 0f) * (30f * (1f - 0.5f * up)); var rise = NwMix(ring, NwTo(col, NwUp, 300f, 0.4f, 0f, 1.4f, 0.3f), RoS(t, 0.06f, 0.22f)); return NwMix(rise, NwTo(sky, way, 420f, 0.3f + 0.7f * turn, 0.8f * RoS(t, 0.5f, 0.68f), 1.65f, 0.2f + 0.5f * turn), up); }
      if (t < rip) { float u = RoL(t, fall, fall + 0.065f); Vector3 from = Nw(land.X, land.Y, 142f) - down * 4f; float q = t - fall - 0.065f, shiver = q > 0f && q < 0.2f ? 0.1f * Mathf.Sin(q * 130f) * (1f - q / 0.2f) : 0f; return NwTo(Vector3.Lerp(from, floor, u * u), down + new Vector3(shiver, 0f, 0f), 900f, 1f, 1f, 1.75f, 1f - 0.75f * RoL(q, 0f, 0.2f) + 0.9f * RoS(t, 1.38f, 1.5f)); }
      float g = t - rip, k = RoL(g, 0f, 0.2f); Vector3 me = NwMe(t, 30f), h = Vector3.Lerp(floor + new Vector3(0f, 0f, 8f), me + RoFace(i * 2.4f) * 16f, k * k); h.z += 20f * Mathf.Sin(MathX.Pi * k); var back = NwTo(h, me - floor, 900f, 1f, 1f, 1.6f, 0.9f * (1f - k)); return NwMix(back, NwRing(i, t, 50f), RoS(g, 0.18f, 0.24f));
    }

    // lance: one needle out of all of them. Its middle, and which way it points
    const float NwHalf = 104f;
    static void NwShaft(float t, out Vector3 c, out Vector3 d) {
      float back = RoS(t, 0.42f, 0.62f), fly = RoL(t, NwThrow, NwPlant), bob = 2f * Mathf.Sin(t * 9f) * (1f - fly); Vector3 me = NwMe(Mathf.Min(t, NwThrow), 0f), held = new Vector3(me.x + 24f - 40f * back, me.y + 13f, 60f + bob + 4f * back); d = new Vector3(1f, -0.03f * back, 0.1f - 0.16f * back);
      Vector3 end = Nw(208f, 0f, 30f), de = new Vector3(1f, 0f, -0.3f); c = Vector3.Lerp(held, end, fly); d = Vector3.Lerp(d, de, fly * fly).normalized; if (t > NwPlant) { float q = t - NwPlant; d = (d + new Vector3(0f, 0f, 0.055f * Mathf.Sin(q * 62f) * Mathf.Max(0f, 1f - q / 0.26f))).normalized; }
    }
    /// Foe k on it: how far along, hanging off it.
    static Vector3 NwStrung(int k, float t) { Vector3 c, d; NwShaft(t, out c, out d); Vector3 p = c + d * (k == 0 ? -26f : k == 1 ? 12f : 48f); return new Vector3(p.x - nwHome.X, p.y - nwHome.Y, Mathf.Max(0f, p.z - 20f)); }
    static float NwThick(float v) => 11f * Mathf.Pow(Mathf.Clamp01((1f - v) * 0.62f), 0.72f) * (0.72f + 0.28f * RoS(-v, -1f, 0.1f));  // (v: -1 its eye, 1 its point)
    static NwAt NwLance(int i, float t) {
      var ring = NwRing(i, t); if (t < 0.04f) return ring; float v = -0.97f + 1.9f * ((i * 0.61803f) % 1f), a = Mathf.Floor(i * 0.61803f * 9f) * (MathX.Tau / 9f) + t * 5f; Vector3 c, d;
      if (t > NwBlow) { float age = t - NwBlow; a = MathX.Tau * RoH(i + 11); NwShaft(NwBlow, out c, out d); Vector3 s0 = new Vector3(-d.y, d.x, 0f).normalized, u0 = Vector3.Cross(s0, d), o0 = (s0 * Mathf.Cos(a) + u0 * (Mathf.Abs(Mathf.Sin(a)) * 0.9f + 0.05f) + d * (0.5f * v)).normalized; if (age < 0.27f) return NwTo(c + d * (v * NwHalf) + o0 * (8f + 560f * age * (0.55f + 0.6f * RoH(i + 3))), o0, 900f, 1f, 1f, 1.75f, 1f - age * 3f, 1f - RoL(age, 0.17f, 0.27f)); return NwSiphon(i, t, 1.5f, 0.55f); }
      NwShaft(t, out c, out d); Vector3 s = new Vector3(-d.y, d.x, 0f).normalized, up = Vector3.Cross(s, d); float r = NwThick(v) + 1.5f; Vector3 o = s * Mathf.Cos(a) + up * Mathf.Sin(a); if (v < -0.66f) { float e = Mathf.Sin(MathX.Pi * RoL(v, -0.97f, -0.66f)); o = up * (i % 2 == 0 ? 1f : -1f) * (0.25f + 0.75f * e) + s * (0.3f * Mathf.Cos(a)); r = 9f; }  // its eye: two strands round a gap
      float on = RoS(t, 0.06f + 0.16f * RoH(i + 8), 0.3f + 0.14f * RoH(i + 8)); Vector3 tw = (d + (up * Mathf.Cos(a) - s * Mathf.Sin(a)) * 0.05f).normalized; if (v > 0.55f) { v -= 0.5f; r = NwThick(v) + 1.5f; } return NwMix(ring, NwTo(c + d * (v * NwHalf) + o * r, tw, 520f, 1f, RoS(t, 0.4f, 0.5f), 1.15f, 0.15f + 0.4f * RoS(t, 0.5f, 0.66f), v < -0.66f ? 1f : 1f - RoS(t, 0.44f, 0.6f)), on);
    }

    // maiden: a cage of them, points in
    static NwAt NwMaiden(int i, float t) {
      var ring = NwRing(i, t); float el = Mathf.Asin(0.06f + 0.92f * ((i + 0.5f) / NwMany)), lay = i % 2 == 0 ? 1f : -1f, az = i * 2.39996f + lay * t * 1.1f; Vector3 dir = NwDir(az, el), c = Nw(NwCage.X, NwCage.Y, 10f); float R = NwKey(t, 0.5f, 104f, 0.94f, 78f) + (i % 2 == 0 ? 0f : 13f) + 1.6f * Mathf.Sin(t * 60f + i) * RoS(t, 0.6f, 0.95f), on = RoS(t, 0.12f + 0.2f * RoH(i + 6), 0.36f + 0.2f * RoH(i + 6));
      float arch = Mathf.Sin(MathX.Pi * on); 
      if (t < NwShut - 0.02f) { var w = NwTo(c + dir * R + NwUp * (22f * arch), dir * -1f, 360f, RoS(t, 0.3f, 0.5f), 0.9f * RoS(t, 0.44f, 0.6f), 1.75f, 0.1f + 0.75f * RoS(t, 0.6f, 0.98f)); return NwMix(ring, w, on); }
      // through them and out the other side; held there; and through again
      float k1 = RoL(t, NwShut - 0.02f, NwShut + 0.05f), k2 = RoL(t, NwBack - 0.03f, NwBack + 0.04f); Vector3 far = new Vector3(-dir.x, -dir.y, dir.z * 0.75f + 0.08f); Vector3 a = c + dir * R, b = c + far * 74f; Vector3 heart = c + NwUp * 16f; Func<float, Vector3> way = k => k < 0.5f ? Vector3.Lerp(a, heart, k * 2f) : Vector3.Lerp(heart, b, k * 2f - 1f); Vector3 turnd = Vector3.Lerp(far, far * -1f, RoS(t, 1.16f, 1.28f));
      if (t < NwBack - 0.03f) return NwTo(way(k1) + far * (4f * RoS(t, 1.1f, 1.3f)), k1 < 1f ? (b - a) : turnd + new Vector3(0.001f, 0f, 0f), 900f, 1f, 1f, 1.75f, 1f - 0.6f * RoL(t, NwShut, 1.15f) + 0.5f * RoS(t, 1.2f, 1.36f));
      if (t < NwBack + 0.12f) { Vector3 a2 = b + far * 4f, b2 = c + dir * 92f; return NwTo(k2 < 0.5f ? Vector3.Lerp(a2, heart, k2 * 2f) : Vector3.Lerp(heart, b2, k2 * 2f - 1f) + dir * (150f * Mathf.Max(0f, t - NwBack - 0.04f)), k2 < 0.5f ? heart - a2 : dir, 900f, 1f, 1f, 1.75f, 1f); }
      return NwMix(NwTo(c + dir * 110f, dir, 40f, 0.5f, 0f, 1.5f, 0.5f), NwRing(i, t, 46f), RoS(t, NwBack + 0.14f + 0.2f * RoH(i + 2), NwBack + 0.5f + 0.2f * RoH(i + 2)));
    }

    // maw: two jaws hinged at either end, lying open on the floor, fangs up
    const float NwGape = 78f; const int NwFangs = 11;
    static float NwJaw(float t) => NwKey(t, 0.4f, 26f, 0.5f, 6f, 0.64f, -12f, 0.725f, 80f, 0.8f, 78f, 0.93f, 22f, 0.97f, 18f, 1.035f, 86f);
    static float NwSunk(float t) => 74f * (1f - RoOut(t, 0.4f, 0.54f)) + 96f * RoS(t, 1.4f, 1.52f);
    static Vector3 NwGum(int side, float phi, float t, out Vector3 up) { float th = NwJaw(t) * Mathf.Deg2Rad, out_ = Mathf.Sin(phi) * NwGape; V2 w = NwWorry(t); up = new Vector3(-side * Mathf.Sin(th), 0f, Mathf.Cos(th)); return new Vector3(nwHome.X + NwBite.X + w.X + side * (Mathf.Cos(th) * out_ + 3f), nwHome.Y + NwBite.Y - Mathf.Cos(phi) * NwGape * 0.94f, 4f + Mathf.Sin(th) * out_ - NwSunk(t)); }
    static float NwPhi(int side, int f) => MathX.Pi * (f + (side > 0 ? 0.28f : 0.72f)) / NwFangs;
    static float NwFang(float phi) => 20f + 24f * Mathf.Sin(phi);
    static NwAt NwMaw(int i, float t) {
      var ring = NwRing(i, t); Vector3 me = NwMe(t, 0f), hole = Nw(NwBite.X, NwBite.Y, 1f); float lag = RoH(i + 12) * 0.14f; 
      if (t < 0.42f) { float u = RoS(t, 0.12f + lag, 0.3f + lag); V2 way = V2.Lerp(nwHome + V2.FromAngle(i * 2.4f) * 16f, RoXY(hole) + V2.FromAngle(i * 2.4f) * (54f * RoH(i + 4)), u); way += new V2(0f, 1f) * (16f * Mathf.Sin(u * 9f + i) * (1f - u)); return NwMix(ring, NwTo(Ro(way, 5f - 3f * u), new Vector3(1f, 0.1f, 0f), 700f, 0.4f, 0.3f, 1.4f, 0.6f, 1f - RoL(t, 0.28f + lag, 0.34f + lag)), RoS(t, 0.08f, 0.16f)); }
      if (t > 1.5f) { float u = RoS(t, 1.55f + lag * 2f, 1.78f + lag * 2f); V2 way = V2.Lerp(RoXY(hole) + V2.FromAngle(i * 2.4f) * (40f * RoH(i + 4)), RoXY(me) + V2.FromAngle(i * 2.4f) * 20f, u); return NwMix(NwTo(Ro(way, 4f + 14f * u), new Vector3(-1f, 0.1f * Mathf.Sin(i), 0f), 700f, 0.5f, 1f - u, 1.4f, 0.8f * (1f - u), RoL(t, 1.55f + lag * 2f, 1.6f + lag * 2f)), NwRing(i, t, 60f), RoS(t, 1.78f + lag * 2f, 1.96f + lag * 2f)); }
      Vector3 up; int side = i % 2 == 0 ? 1 : -1, j = i / 2; if (j >= NwFangs * 8) { float ph = MathX.Pi * (j - NwFangs * 8 + 0.5f) / (NwMany / 2 - NwFangs * 8); Vector3 g0 = NwGum(side, ph, t, out up); return NwTo(g0 + up * 3f, new Vector3(0f, 1f, 0f), 900f, 1f, 1f, 1.5f, 0.1f, g0.z > 0f ? 1f : 0f); }
      int f = j / 8, n = j % 8; float phi = NwPhi(side, f), tall = NwFang(phi); Vector3 g = NwGum(side, phi, t, out up), x = new Vector3(0f, 1f, 0f), y = Vector3.Cross(up, x); float a = n * 2.4f, lv = n / 8f, rad = 6.5f * (1f - lv); Vector3 p = g + up * (tall * (0.22f + 0.66f * lv)) + (x * Mathf.Cos(a) + y * Mathf.Sin(a)) * rad, tip = g + up * (tall * 1.25f);
      return NwTo(p, tip - p, 900f, 1f, 1f, 1.75f, 0.15f + 0.55f * lv, p.z > 1f ? 1f : 0f);
    }

    // lotus: three rings of petals round you: which ring, which petal
    static readonly int[] NwPet = { 6, 8, 10 }; static readonly float[] NwPetR = { 20f, 30f, 40f }, NwPetL = { 50f, 66f, 84f }, NwPetOpen = { 46f, 64f, 78f };
    static void NwPetal(int ring, int k, float t, out Vector3 root, out Vector3 up, out Vector3 side, out float len) {
      float az = (k + 0.5f * (ring % 2)) * MathX.Tau / NwPet[ring] + 0.5f * RoS(t, 0.4f, 0.84f) * (ring % 2 == 0 ? 1f : -1f) + 0.3f, h = NwBloom[ring], grow = RoOut(t, 0.34f + 0.05f * ring, 0.52f + 0.05f * ring), lean = Mathf.Lerp(-13f - 2f * ring, NwPetOpen[ring], RoOut(t, h - 0.07f, h + 0.03f)) + 9f * Mathf.Sin(Mathf.Max(0f, t - h) * 26f) * Mathf.Exp(-9f * Mathf.Max(0f, t - h)) * (t > h ? 1f : 0f) - 30f * RoS(t, NwScatter - 0.1f, NwScatter); lean *= Mathf.Deg2Rad;
      V2 d = V2.FromAngle(az), s = d.Orthogonal(); Vector3 me = NwMe(t, 0f); root = new Vector3(me.x + d.X * NwPetR[ring], me.y + d.Y * NwPetR[ring], 1f); up = new Vector3(d.X * Mathf.Sin(lean), d.Y * Mathf.Sin(lean), Mathf.Cos(lean)); side = new Vector3(s.X, s.Y, 0f); len = NwPetL[ring] * grow * (1f + 0.22f * RoOut(t, h - 0.05f, h + 0.02f));
    }
    static readonly float[][] NwLeaf = { new[] { 0.16f, -1f }, new[] { 0.16f, 1f }, new[] { 0.42f, -1f }, new[] { 0.42f, 1f }, new[] { 0.68f, -1f }, new[] { 0.68f, 1f }, new[] { 0.5f, 0f }, new[] { 0.9f, 0f } };
    static float NwLeafW(float s) => 13f * Mathf.Pow(Mathf.Sin(MathX.Pi * Mathf.Pow(Mathf.Clamp01(s), 0.85f)), 0.8f);
    static Vector3 NwLeafAt(Vector3 root, Vector3 up, Vector3 side, float len, float s, float w) { Vector3 curl = Vector3.Cross(side, up); return root + up * (len * s) + side * (w * NwLeafW(s) * (0.6f + len / 130f)) + NwUp * (-0.12f * len * s * s); }
    static NwAt NwLotus(int i, float t) {
      var ring = NwRing(i, t); float lag = 0.06f * RoH(i + 9); 
      if (t < 0.36f) { float u = RoS(t, 0.1f + lag, 0.24f + lag); V2 d = V2.FromAngle(i * 2.4f + t * 5f) * (30f + 14f * RoH(i)); Vector3 me = NwMe(t, 0f); return NwMix(ring, NwTo(new Vector3(me.x + d.X, me.y + d.Y, 40f * (1f - u) - 6f * u + 1f), NwUp * -1f, 800f, 1f, 0.6f, 1.5f, 0.6f, 1f - RoL(t, 0.2f + lag, 0.26f + lag)), RoS(t, 0.05f, 0.14f)); }
      if (i >= 192) { Vector3 m = NwMe(t, 44f + 8f * Mathf.Sin(t * 6f + i)); float a = i * 0.785f + t * 9f; var st = NwTo(m + new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f) * 15f, NwUp, 300f, 0.6f, 0f, 1.4f, 0.8f, RoL(t, 0.4f, 0.5f)); return NwMix(st, ring, RoS(t, 1.3f, 1.6f)); }
      int q = i / 8, rg = q < 6 ? 0 : q < 14 ? 1 : 2, k = q - (rg == 0 ? 0 : rg == 1 ? 6 : 14); Vector3 root, up, side; float len; var lf = NwLeaf[i % 8]; float go = NwScatter + 0.04f * RoH(i + 21);
      if (t > go) { float age = t - go; NwPetal(rg, k, go, out root, out up, out side, out len); Vector3 from = NwLeafAt(root, up, side, len, lf[0], lf[1]); float an = (RoXY(root) - nwHome).Angle + (RoH(i + 2) - 0.5f) * 1.1f + age * 1.6f; Vector3 d = new Vector3(Mathf.Cos(an), Mathf.Sin(an), 0.02f); if (age < 0.27f) { Vector3 w = from + d * (age * (560f + 260f * RoH(i + 7))); w.z = Mathf.Lerp(from.z, 20f, RoL(age, 0f, 0.08f)); return NwTo(w, d, 900f, 1f, 1f, 1.7f, 1f - 2f * age, 1f - RoL(age, 0.18f, 0.27f)); } return NwSiphon(i, t, 1.7f, 0.5f); }
      NwPetal(rg, k, t, out root, out up, out side, out len); Vector3 p = NwLeafAt(root, up, side, len, lf[0], lf[1] * 0.92f), n2 = NwLeafAt(root, up, side, len, Mathf.Min(1f, lf[0] + 0.14f), lf[1] * 0.92f); if (lf[1] == 0f) n2 = NwLeafAt(root, up, side, len, lf[0] + 0.1f, 0f); return NwTo(p, n2 - p + up * 0.01f, 900f, 1f, 1f, (1.35f + 0.25f * rg) * Mathf.Min(1f, 0.3f + len / 50f), 0.15f + 0.5f * lf[0], len > 6f ? 1f : 0f);
    }

    static NwAt NwSpot(int i, float t) { switch (nwLook) { case "wings": return NwWings(i, t); case "screw": return NwScrew(i, t); case "flock": return NwFlock(i, t); case "storm": return NwStorm(i, t); case "lance": return NwLance(i, t); case "maiden": return NwMaiden(i, t); case "maw": return NwMaw(i, t); case "lotus": return NwLotus(i, t); } return NwRing(i, t); }

    void NwFly(float t, float dt) {
      for (int i = 0; i < NwMany; i++) {
        var n = nwN[i]; var to = NwSpot(i, t); if (!n.On) { n.On = true; n.P = to.P; n.D = to.D.normalized; n.Was = to.P; }
        bool born = n.A <= 0.01f && to.A > 0.01f; Vector3 before = n.P;
        if (dt > 0f) { int sub = Mathf.Max(1, Mathf.CeilToInt(dt * 240f)); float h = dt / sub, c = 2f * Mathf.Sqrt(to.K) * 0.82f; for (int q = 0; q < sub; q++) { n.V += ((to.P - n.P) * to.K - n.V * c) * h; n.P += n.V * h; }
          if (to.Hold > 0f) { n.P = Vector3.Lerp(n.P, to.P, to.Hold); n.V = Vector3.Lerp(n.V, HmCap((to.P - n.Was) / dt, 2600f), to.Hold); }
          float v = n.V.magnitude; Vector3 want = to.D.normalized * to.Aim + (v > 15f ? n.V / v : n.D) * (1f - to.Aim); if (want.sqrMagnitude > 1e-4f) n.D = Vector3.Lerp(n.D, want.normalized, to.Hold > 0.5f ? 1f : 1f - Mathf.Exp(-26f * dt)).normalized; if (n.D.sqrMagnitude < 0.5f) n.D = want.normalized; }
        if (born) { n.P = to.P; n.V = (i % 3 == 0 ? RoFace(i * 2.4f) : NwDir(i * 2.4f, 0.5f)) * 120f; }
        n.S = to.S; n.Hot = Mathf.Clamp01(to.Hot); n.A = Mathf.Clamp01(to.A); n.Was = to.P; if (n.P.z < 0.6f) n.P.z = 0.6f; nwN[i] = n;
      }
    }

    // ---- pieces
    /// A needle of blood: a dark tail, a wet shoulder, a pale point; a streak behind it when it's fast.
    void NwNeedle(Vector3 p, Vector3 d, float s, float a, float hot, float speed) {
      if (a <= 0.02f || s < 0.1f) return; Vector3 tail = p - d * (9f * s), sh = p - d * (1.5f * s), tip = p + d * (6f * s); Rgba body = NwRed.Mix(NwHot, 0.15f + 0.7f * hot), dark = NwDark.Mix(NwRed, 0.35f + 0.5f * hot);
      if (speed > 220f) { float l = Mathf.Min(46f, (speed - 180f) * 0.03f); EfStick(tail - d * l, tail + d * (3f * s), 0.3f, 2.5f * s, NwRed.WithAlpha(0f), NwHot.WithAlpha(0.5f * a)); }
      EfStick(tail, tip, 1.6f * s, 4.4f * s, NwRed.WithAlpha(0f), NwHot.WithAlpha((0.1f + 0.3f * hot) * a)); EfStick(tail, sh, 0.7f * s, 2.3f * s, dark.WithAlpha(a), body.WithAlpha(a)); EfStick(sh, tip, 2.3f * s, 0.35f * s, body.WithAlpha(a), NwPale.WithAlpha(a)); EfStick(Vector3.Lerp(tail, sh, 0.5f), Vector3.Lerp(sh, tip, 0.4f), 0.3f * s, 0.75f * s, NwHot.WithAlpha(0.5f * a), NwPale.WithAlpha(a));
    }
    void NwSkin(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Rgba ca, Rgba cb, Rgba cc, Rgba cd) { Vector3 m = (a + b + c + d) * 0.25f; EfSolidAt(RoXY(m)); EfQuadCam(EfCam(a), EfCam(b), EfCam(c), EfCam(d), EfInk(ca), EfInk(cb), EfInk(cc), EfInk(cd)); EfSolidDone(); }
    void NwGush(Vector3 at, Vector3 way, float age, float size, int seed) { if (age < 0f || age > 0.34f) return; EfBegin(RoXY(at)); BwImpact(at, way, age, size, seed); EfEnd(); }
    void NwPit(V2 at, float R, float age, int seed) { if (age < 0f || age > 1.6f) return; EfBegin(at); BwCrater(at, R, age, seed); EfEnd(); }
    /// Blood on the floor: a pool with a wet edge.
    void NwPool(V2 c, float r, float a, float t, int seed) {
      if (a <= 0.01f || r < 1f) return; EfBegin(c); EfDown(); const int n = 34; Func<int, V2> rim = i => { float an = i * MathX.Tau / n; return c + V2.FromAngle(an) * (r * (1f + 0.07f * Mathf.Sin(an * 5f + seed + t * 2f) + 0.05f * Mathf.Sin(an * 9f - t * 3f + seed * 2f))); };
      for (int i = 0; i < n; i++) { V2 p = rim(i), q = rim(i + 1); VTri(c, NwBlack.WithAlpha(0.95f * a), p, NwDark.WithAlpha(0.92f * a), q, NwDark.WithAlpha(0.92f * a)); Line(p, q, 4f, NwRed.WithAlpha(0.95f * a)); Line(p, q, 1.4f, NwHot.WithAlpha(0.9f * a)); } for (int k = 0; k < 3; k++) { float u = MathX.Fmod(t * 1.3f + k / 3f, 1f); Arc(c, r * (1f - 0.9f * u), 1.8f, NwRed.WithAlpha(0.6f * a * u), 36); } EfUp(); EfEnd();
    }
    void NwAimRing(V2 c, float r, float a, float t) { if (a <= 0f) return; AnMark(c, r, a, t, NwHot); }
    /// A string of blood from a to b, sagging.
    void NwVein(Vector3 a, Vector3 b, float w, float al, float sag, float t, int seed) { Vector3 q = a; const int n = 12; for (int i = 1; i <= n; i++) { float u = i / (float)n, s = Mathf.Sin(MathX.Pi * u); Vector3 p = Vector3.Lerp(a, b, u) + new Vector3(0f, 2.4f * Mathf.Sin(u * 11f - t * 14f + seed) * s, -sag * s + 1.6f * Mathf.Sin(u * 9f + t * 11f + seed) * s); p.z = Mathf.Max(1f, p.z); EfStick(q, p, w * 2.3f, w * 2.3f, NwRed.WithAlpha(0.35f * al), NwRed.WithAlpha(0.35f * al)); EfStick(q, p, w, w, NwHot.WithAlpha(al), NwHot.WithAlpha(al)); q = p; } }
    /// Drops thrown up out of `at`.
    void NwSpout(V2 at, float R, float h, float age, int n, int seed) { if (age < 0f || age > 0.9f) return; for (int i = 0; i < n; i++) { float an = RoH(i + seed) * MathX.Tau, v = R * (0.3f + 1.1f * RoH(i + seed + 19)), up = h * (2.2f + 2.6f * RoH(i + seed + 41)); Func<float, Vector3> w = q => Ro(at + V2.FromAngle(an) * (4f + v * q * 1.5f), 4f + up * q - h * 5.4f * q * q); if (4f + up * age - h * 5.4f * age * age < 0f) continue; float s = 1f + 1.4f * RoH(i + seed + 3); EfStick(w(Mathf.Max(0f, age - 0.05f)), w(age), 0.5f, 2.8f * s, NwDark.WithAlpha(0.5f), NwRed.Mix(NwHot, 0.4f * RoH(i))); } }

    // ---- what goes with each
    void NwWingsFx(float t) {
      for (int k = 0; k < 2; k++) { int side = k == 0 ? 1 : -1; float shown = RoS(t, 0.14f, 0.3f) * (1f - RoL(t, 1.24f, 1.32f)); if (shown <= 0f) continue; Vector3 root, to, hang; float len; NwWing(t, side, out root, out to, out hang, out len); const int n = 16; float hot = RoS(t, 1.02f, 1.18f);
        for (int i = 0; i < n; i++) { float a = i / (float)n, b = (i + 1f) / n; Vector3 p = NwArm(root, to, len, a), q = NwArm(root, to, len, b); Vector3 fp = p + NwFeather(to, hang, a) * (46f * (0.62f + 0.55f * Mathf.Sin(MathX.Pi * (0.2f + 0.72f * a)))), fq = q + NwFeather(to, hang, b) * (46f * (0.62f + 0.55f * Mathf.Sin(MathX.Pi * (0.2f + 0.72f * b)))); Rgba hi = NwRed.Mix(NwHot, 0.3f + 0.5f * hot).WithAlpha(0.55f * shown), lo = NwDark.WithAlpha(0.05f * shown); NwSkin(p, q, fq, fp, hi, hi, lo, lo); float w0 = 7f * (1f - 0.75f * a), w1 = 7f * (1f - 0.75f * b); EfStick(p, q, w0, w1, NwDark.WithAlpha(shown), NwDark.WithAlpha(shown)); EfStick(p, q, w0 * 0.5f, w1 * 0.5f, NwHot.WithAlpha(shown), NwRed.WithAlpha(shown)); } }
      foreach (int side in new[] { 1, -1 }) { float at = side > 0 ? 0.36f : 0.64f, g = t - at; if (g < 0f || g > 0.3f) continue; Vector3 root, to, hang; float len, from = side * 130f * Mathf.Deg2Rad; NwWing(t, side, out root, out to, out hang, out len); float a1 = Mathf.Atan2(to.y, to.x), f = 1f - RoL(g, 0.13f, 0.3f); V2 o = RoXY(root); EfSweep(o, 52f, 128f, Mathf.Lerp(from, a1, RoL(g, 0.06f, 0.3f)), a1, 24f, 26f, NwRed.WithAlpha(0.5f * f), NwPale.WithAlpha(0.95f * f), 5f, 30); EfSweep(o, 30f, 100f, Mathf.Lerp(from, a1, RoL(g, 0.09f, 0.3f)), a1, 34f, 36f, NwDark.WithAlpha(0.4f * f), NwHot.WithAlpha(0.7f * f), 3f, 26); }
      for (int k = 0; k < 3; k++) { NwGush(NwFoeAt(k, t, 22f), new Vector3(0.5f, -1f, 0.2f), t - 0.42f, 0.9f, k * 5 + 1); NwGush(NwFoeAt(k, t, 22f), new Vector3(0.5f, 1f, 0.2f), t - 0.7f, 0.9f, k * 5 + 2); } for (int k = 0; k < 5; k++) NwGush(NwFoeAt(k, t, 22f), new Vector3(1f, 0.1f * (k - 2), 0.3f), t - 1.26f - NwF(k).X / 2200f, 1.3f, k * 7 + 3);
      float c = t - 1.24f; if (c > 0f && c < 0.5f) { Vector3 h = NwMe(t, 28f) + new Vector3(30f, 0f, 0f); for (int i = 0; i < 4; i++) { float u = RoL(c, 0.03f * i, 0.18f + 0.05f * i); if (u > 0f && u < 1f) RoHoop(h + new Vector3(170f * u, 0f, 0f), 12f + 52f * u, MathX.Pi / 2f, MathX.Pi / 2f, 5f * (1f - u), (i % 2 == 0 ? NwPale : NwHot).WithAlpha(1f - u), 30); } float f = 1f - RoL(c, 0.05f, 0.4f); V2 m = RoXY(h); EfBegin(m); EfDown(); VQuad(m + new V2(-14f, -12f), NwHot.WithAlpha(0.6f * f), m + new V2(-14f, 12f), NwHot.WithAlpha(0.6f * f), m + new V2(230f, 88f), NwRed.WithAlpha(0f), m + new V2(230f, -88f), NwRed.WithAlpha(0f)); EfUp(); EfEnd(); EfPuff(m, h.z, 30f * f, NwPale.WithAlpha(0.8f * f)); }
      if (t > 1.02f && t < 1.24f) { float k = RoL(t, 1.02f, 1.18f); AnGlow(RoXY(NwMe(t, 0f)), 86f, NwRed.WithAlpha(0.5f * k)); }
    }
    void NwScrewFx(float t) {
      float on = RoL(t, 0.3f, 0.45f) * (1f - RoL(t, NwEnd - 0.01f, NwEnd + 0.04f)); Vector3 b = NwBoreAt(t); float len = NwBore(t); if (t < 0.32f) { Vector3 h = NwMe(t, 24f) + new Vector3(-4f, 12f, 0f); float k = RoS(t, 0.06f, 0.2f) * (1f - RoL(t, 0.24f, 0.3f)); EfPuff(RoXY(h), h.z, 16f * k, NwRed.WithAlpha(0.7f * k)); EfPuff(RoXY(h), h.z, 7f * k, NwPale.WithAlpha(0.9f * k)); }
      if (on > 0f) {
        EfCrystal(b, b + new Vector3(len * 1.05f, 0f, 0f), 15f * on * NwGirth(0f, t) / 34f, NwDark, NwRed, 0.2f, 0.6f, 0.8f, 9);  // its heart
        V2 g = RoXY(b); EfBegin(g); EfDown(); VQuad(g + new V2(0f, -34f), NwRed.WithAlpha(0.5f * on), g + new V2(0f, 34f), NwRed.WithAlpha(0.5f * on), g + new V2(len, 7f), NwHot.WithAlpha(0.6f * on), g + new V2(len, -7f), NwHot.WithAlpha(0.6f * on)); EfUp(); EfEnd();
        for (int f = 0; f < 5; f++) { Vector3 p = default(Vector3); for (int i = 0; i <= 26; i++) { float u = i / 26f, a = f * MathX.Tau / 5f + u * 8.2f - t * 17f - 0.35f, r = NwGirth(u, t) + 1f; Vector3 q = b + new Vector3(u * len, Mathf.Cos(a) * r, Mathf.Sin(a) * r * 0.86f); if (i > 0) { EfStick(p, q, 7f * (1f - u) + 1.5f, 7f * (1f - u) + 1.2f, NwDark.WithAlpha(0.85f * on), NwRed.WithAlpha(0.85f * on)); EfStick(p, q, 2f * (1f - u) + 0.6f, 2f * (1f - u) + 0.5f, NwHot.WithAlpha(0.9f * on), NwPale.WithAlpha(0.9f * on)); } p = q; } }
        for (int i = 0; i < 46; i++) { float u = MathX.Fmod(RoH(i) + t * 3.1f, 1f), v = 0.25f + 0.75f * RoH(i + 9), a = RoH(i + 30) * MathX.Tau - t * 17f; Vector3 r0 = new Vector3(-0.35f, Mathf.Cos(a), Mathf.Sin(a) * 0.9f), p = b + new Vector3(v * len, 0f, 0f) + r0 * (NwGirth(v, t) + 46f * u); p.z -= 30f * u * u; if (p.z < 1f) continue; EfStick(p - r0 * 9f, p, 0.4f, 3.4f * (1f - u), NwDark.WithAlpha(0.4f * on), NwRed.Mix(NwHot, 0.5f * RoH(i)).WithAlpha(on * (1f - u))); }
        for (int i = 0; i < 12; i++) { float u = MathX.Fmod(RoH(i + 60) + t * 2.4f, 1f), a = RoH(i + 70) * MathX.Tau - u * 4f; V2 c = RoXY(b) + new V2(len * (0.5f + 0.4f * RoH(i + 80)), 0f), p = c + V2.FromAngle(a) * (88f * (1f - u) + 8f), q = c + V2.FromAngle(a - 0.16f) * (88f * (1f - u) + 20f); EfStick(Ro(q, 10f), Ro(p, 12f + 10f * u), 0.4f, 2.4f, NwHot.WithAlpha(0f), NwPale.WithAlpha(0.6f * on * u * (1f - u) * 4f * RoL(t, 0.5f, 0.7f))); }
      }
      for (int k = 0; k < 5; k++) { float at = k > 2 ? 0.72f : 0.34f + (NwF(k).X - 80f) / 420f; for (int j = 0; j < 7; j++) { float h = at + 0.16f * j; if (h < NwLoose) NwGush(NwFoeAt(k, t, 20f), new Vector3(0.3f, j % 2 == 0 ? 1f : -1f, 0.5f), t - h, 0.6f, k * 9 + j); } NwGush(NwFoeAt(k, t, 22f), new Vector3(1f, 0.1f * (k - 2), 0.4f), t - NwLoose - 0.01f * k, 1.35f, k * 3 + 70); }
      float s = t - NwLoose; if (s > 0f && s < 0.35f) { for (int i = 0; i < 3; i++) { float u = RoL(s, 0.03f * i, 0.2f + 0.05f * i); if (u > 0f && u < 1f) RoHoop(NwMe(t, 27f) + new Vector3(30f + 60f * u, 0f, 0f), 12f + 46f * u, MathX.Pi / 2f, MathX.Pi / 2f, 5f * (1f - u), NwPale.WithAlpha(1f - u), 30); } }
      V2 e = RoXY(NwBoreAt(NwEnd)) + new V2(NwBore(NwEnd) * 0.72f, 0f); if (t > NwEnd) { EfBegin(e); EfEnd(); NwPit(e, 74f, t - NwEnd, 5); AnBurst(e, 84f, t - NwEnd, 23, NwPale, NwRed); }
    }
    void NwFlockFx(float t) {
      float on = RoS(t, 0.1f, 0.25f) * (1f - RoS(t, 1.8f, 2f)); Vector3 c = NwLead(t); if (on > 0f) { V2 g = RoXY(c); EfBegin(g); EfDown(); FanGradient(g, 40f, NwBlack.WithAlpha(0.5f * on), NwBlack.WithAlpha(0f), 26); Arc(g, 15f, 2.2f, NwPale.WithAlpha(0.95f * on), 28); for (int i = 0; i < 4; i++) { V2 d = V2.FromAngle(i * MathX.Pi / 2f); Line(g + d * 11f, g + d * 21f, 2.2f, NwPale.WithAlpha(0.95f * on)); } EfUp(); EfEnd();
        Vector3 q = c; for (int i = 1; i <= 26; i++) { float u = i / 26f; Vector3 p = NwLead(t - 0.21f * u); float w0 = 30f * Mathf.Sin(MathX.Pi * Mathf.Min(1f, 0.15f + u * 0.85f)); EfStick(q, p, w0, w0, NwRed.WithAlpha(0.2f * on * (1f - 0.6f * u)), NwRed.WithAlpha(0.2f * on * (1f - 0.6f * u))); EfStick(q, p, w0 * 0.4f, w0 * 0.4f, NwDark.WithAlpha(0.5f * on * (1f - u)), NwDark.WithAlpha(0.5f * on * (1f - u))); q = p; } Vector3 hand = HmHand(nwMe, HmBodyOf(nwMe), 1); EfPuff(RoXY(hand), hand.z, 8f, NwHot.WithAlpha(0.6f * on)); }
      float[][] hits = { new[] { 0.44f, 1.3f }, new[] { 0.5f, 1.0f, 1.38f }, new[] { 0.58f, 0.92f, 1.44f }, new[] { 0.72f, 1.42f }, new[] { 0.84f, 1.08f } }; for (int k = 0; k < 5; k++) for (int j = 0; j < hits[k].Length; j++) { bool last = j == hits[k].Length - 1; Vector3 v = NwLead(hits[k][j] + 0.02f) - NwLead(hits[k][j] - 0.02f); v.z = 6f; for (int m = 0; m < (last ? 1 : 2); m++) NwGush(NwFoeAt(k, t, 20f), v + new Vector3(0f, m * 14f, 0f), t - hits[k][j] - 0.07f * m, last ? 1.35f : 0.7f, k * 11 + j * 3 + m); }
    }
    void NwStormFx(float t) {
      V2 c = nwHome + NwSky; float shade = RoS(t, 0.3f, 0.7f) * (1f - RoL(t, 1.2f, 1.4f)), up = RoS(t, 0.36f, 0.66f) * (1f - RoL(t, 1.14f, 1.28f)); if (shade > 0f) { EfBegin(c); EfDown(); FanGradient(c, 104f, NwBlack.WithAlpha(0.6f * shade), NwDark.WithAlpha(0.2f * shade), 44); Arc(c, 98f, 3f, NwHot.WithAlpha(0.95f * shade), 60); for (int i = 0; i < 12; i++) { V2 d = V2.FromAngle(i * MathX.Tau / 12f - t * 1.5f); Line(c + d * 88f, c + d * 98f, 2.6f, NwPale.WithAlpha(0.8f * shade)); } EfUp(); EfEnd(); }
      if (up > 0f) { Vector3 h = Ro(c, 132f); for (int k = 0; k < 4; k++) { float r = 30f + 24f * k, a0 = t * (6f - 0.9f * k) * 1f + k * 1.7f; Vector3 q = default(Vector3); for (int i = 0; i <= 22; i++) { float a = a0 - i * 0.19f, u = i / 22f; Vector3 p = h + new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, 14f * (1f - r / 102f)); if (i > 0) { EfStick(q, p, 15f * (1f - u), 15f * (1f - u - 1f / 22f) + 0.2f, NwDark.WithAlpha(0.6f * up * (1f - u)), NwDark.WithAlpha(0.6f * up * (1f - u))); EfStick(q, p, 3f * (1f - u), 3f * (1f - u), NwHot.WithAlpha(0.7f * up * (1f - u)), NwRed.WithAlpha(0.7f * up * (1f - u))); } q = p; } } EfPuff(c, 146f, 30f, NwRed.WithAlpha(0.6f * up)); EfPuff(c, 146f, 12f, NwPale.WithAlpha(0.7f * up)); }
      if (t > 0.1f && t < 0.56f) { float k = Mathf.Sin(MathX.Pi * RoL(t, 0.1f, 0.56f)); RoShaft(RoXY(NwMe(t, 0f)), 54f, 110f, NwRed.WithAlpha(0.34f * k), 0.2f); }
      for (int w = 0; w < 3; w++) { float g = t - NwFall[w]; if (g > -0.05f && g < 0.5f) { for (int i = w; i < NwMany; i += 6) { float a = t - NwDrop(i) - 0.06f; if (a < 0f || a > 0.2f) continue; V2 p = nwHome + NwLand(i); float k = a / 0.2f; EfBegin(p); EfDown(); Arc(p, 3f + 11f * k, 2.4f * (1f - k), NwHot.WithAlpha(1f - k), 14); EfUp(); EfEnd(); } if (g > 0f) { float u = RoL(g, 0f, 0.35f); EfBegin(c); EfWave(c, 40f + 74f * RoOut(u, 0f, 1f), 26f * (1f - u), NwRed.WithAlpha(0.7f * (1f - u)), 50); EfEnd(); } } for (int k = 0; k < 5; k++) NwGush(NwFoeAt(k, t, 24f), new Vector3(0.1f, 0.2f * (k % 2 == 0 ? 1f : -1f), -0.6f), t - NwFall[w] - 0.02f * RoH(k + w), 0.95f, k * 5 + w); }
      float held = RoS(t, 1.3f, 1.46f), rip = t - NwRip; if (held > 0f && rip < 0.24f) { Vector3 hand = HmHand(nwMe, HmBodyOf(nwMe), 1); float a = held * (1f - RoL(rip, 0.08f, 0.24f)); for (int i = 3; i < NwMany; i += 15) { var n = nwN[i]; NwVein(hand, n.P - n.D * 13f, 1.5f, 0.85f * a, 14f * (1f - held), t, i); } EfPuff(RoXY(hand), hand.z, 12f, NwHot.WithAlpha(0.8f * a)); }
      if (rip > 0f) { for (int k = 0; k < 5; k++) NwGush(NwFoeAt(k, t, 22f), new Vector3(-1f, 0.05f * (k - 2), 0.25f), rip - 0.05f - 0.00018f * NwF(k).X, 1.4f, k * 3 + 40); NwSpout(c, 92f, 62f, rip, 46, 7); float u = RoL(rip, 0f, 0.4f); if (u < 1f) { EfBegin(c); EfWave(c, 96f * (1f - 0.5f * u), 34f * (1f - u), NwHot.WithAlpha(0.8f * (1f - u)), 50); EfEnd(); } }
      if (t > 0.9f) { float a = RoL(t, 0.86f, 1.2f) * (1f - RoL(t, 2f, 2.45f)); for (int i = 0; i < 9; i++) { V2 p = c + V2.FromAngle(i * 2.4f) * (74f * Mathf.Sqrt((i + 0.5f) / 9f)); EfBegin(p); EfDown(); FanGradient(p, 15f + 9f * RoH(i), NwDark.WithAlpha(0.75f * a), NwDark.WithAlpha(0.1f * a), 18); EfUp(); EfEnd(); } }
    }
    void NwLanceFx(float t) {
      Vector3 c, d; NwShaft(t, out c, out d); float on = RoS(t, 0.26f, 0.48f) * (t < NwBlow + 0.005f ? 1f : 0f), hot = RoS(t, 0.5f, 0.66f) * (1f - RoL(t, 0.85f, 1f)) + RoS(t, 0.98f, NwBlow); if (on > 0f) {
        EfCrystal(c - d * (NwHalf * 0.64f), c + d * (NwHalf * 1.12f), 7.2f * on, NwDark, NwRed.Mix(NwHot, 0.5f * hot), 0.3f, 0.5f, 0.9f, 7); Vector3 s = new Vector3(-d.y, d.x, 0f).normalized, up = Vector3.Cross(s, d); foreach (float k in new[] { 1f, -1f }) { Vector3 q = default(Vector3); for (int i = 0; i <= 12; i++) { float u = i / 12f; Vector3 p = c - d * (NwHalf * (0.6f + 0.44f * u)) + up * (k * (1.5f + 8f * Mathf.Sin(MathX.Pi * u))); if (i > 0) { EfStick(q, p, 5f * on, 5f * on, NwDark, NwRed); EfStick(q, p, 1.6f * on, 1.6f * on, NwHot, NwPale); } q = p; } }
        // a thread of blood through its eye
        Vector3 eye = c - d * (NwHalf * 0.82f), last = eye; float trail = t > NwThrow ? 1f : 0.6f; Vector3 hand = HmHand(nwMe, HmBodyOf(nwMe), 1); NwVein(eye, hand, 2f, 0.95f * on, t > NwThrow ? 10f : 22f, t, 3); // one smooth spindle once they've fused, a line of light down its back, a wound collar under the eye, a star on the tip
        float fuse = RoS(t, 0.42f, 0.6f); Vector3 tip0 = c + d * (NwHalf * 1.25f), butt = c - d * (NwHalf * 0.62f), lit = (up * 0.8f - s * 0.25f).normalized; EfCrystal(butt, tip0, 11.5f * on, NwRed.Mix(NwDark, 0.35f), NwRed.Mix(NwHot, 0.25f + 0.5f * hot), 0.34f, 0.62f, 0.55f, 14);
        Vector3 mid0 = Vector3.Lerp(butt, tip0, 0.34f); EfStick(butt + lit * 7f, mid0 + lit * 10.6f, 1.2f, 3.4f, NwHot.WithAlpha(0f), NwPale.WithAlpha(fuse)); EfStick(mid0 + lit * 10.6f, tip0, 3.4f, 0.3f, NwPale.WithAlpha(fuse), Rgba.White.WithAlpha(fuse));
        for (int k = 0; k < 5; k++) RoHoop(c - d * (NwHalf * (0.6f - 0.035f * k)), 9.4f + 0.3f * k, Mathf.Atan2(d.y, d.x) + MathX.Pi / 2f, MathX.Pi / 2f, 3f * fuse, k % 2 == 0 ? NwPale : NwDark, 18);
        float st = (0.35f + 0.65f * hot) * on, sp = t * 3f; for (int i = 0; i < 4; i++) { Vector3 o = s * Mathf.Cos(sp + i * MathX.Pi / 2f) + up * Mathf.Sin(sp + i * MathX.Pi / 2f); EfStick(tip0, tip0 + o * ((i % 2 == 0 ? 26f : 13f) * st), 2.6f * st, 0.2f, Rgba.White, NwHot.WithAlpha(0f)); } }
      if (t > 0.08f && t < 0.66f) { float k = RoS(t, 0.1f, 0.3f) * (1f - RoL(t, 0.56f, 0.66f)); for (int j = 0; j < 3; j++) { float u = MathX.Fmod(t * 2.6f + j / 3f, 1f); Vector3 p = c + d * (NwHalf * (1f - 2f * u)); Vector3 a = new Vector3(d.x, d.y, 0f); RoHoop(p, 12f + 12f * (1f - Mathf.Abs(2f * u - 1f)), Mathf.Atan2(a.y, a.x) + MathX.Pi / 2f, MathX.Pi / 2f, 2.2f, NwHot.WithAlpha(0.8f * k * Mathf.Sin(MathX.Pi * u)), 24); } }
      float fl = t - NwThrow; if (fl > 0f && fl < 0.34f) { float f = 1f - RoL(fl, 0.1f, 0.34f); Vector3 a = NwMe(NwThrow, 58f), b = c; for (int i = 0; i < 9; i++) { float an = i * MathX.Tau / 9f; Vector3 o = new Vector3(0f, Mathf.Cos(an), Mathf.Sin(an)) * (13f + 8f * RoH(i)); EfStick(Vector3.Lerp(a, b, RoL(fl, 0.05f + 0.06f * RoH(i), 0.34f)) + o, b + o, 0.5f, (i % 3 == 0 ? 8f : 3.4f) * f, NwRed.WithAlpha(0f), (i % 2 == 0 ? NwPale : NwHot).WithAlpha(0.8f * f)); } for (int i = 0; i < 4; i++) { float u = RoL(fl, 0.025f * i, 0.16f + 0.05f * i); if (u > 0f && u < 1f) RoHoop(Vector3.Lerp(a, Nw(208f, 0f, 34f), 0.16f + 0.24f * i), 12f + 40f * u, MathX.Pi / 2f, MathX.Pi / 2f, 5f * (1f - u), NwPale.WithAlpha(1f - u), 30); } }
      for (int k = 0; k < 3; k++) { NwGush(NwFoeAt(k, Mathf.Max(t, NwSkewer(k)), 22f), new Vector3(1f, 0.15f * (k - 1), 0.1f), t - NwSkewer(k), 1.5f, k * 7 + 1); NwGush(NwFoeAt(k, t, 22f), new Vector3(-0.4f, k == 1 ? -1f : 1f, 0.5f), t - NwPlant, 0.9f, k * 7 + 2); if (t > NwPlant && t < NwBlow) for (int i = 0; i < 4; i++) { float u = MathX.Fmod(RoH(i + k * 9) + t * 2.6f, 1f); Vector3 p = NwFoeAt(k, t, 14f) + new Vector3(7f * (RoH(i + k) - 0.5f), 4f, 0f); p.z = Mathf.Max(1f, p.z * (1f - u * u)); EfStick(p, p + NwUp * 6f, 2.6f, 0.4f, NwRed, NwDark.WithAlpha(0.5f)); } }
      V2 tip = nwHome + new V2(290f, 0f), mid = nwHome + new V2(222f, 0f); NwPit(tip, 46f, t - NwPlant, 3); float g = t - NwBlow; if (g > 0f) { AnBurst(mid, 98f, g, 31, NwPale, NwRed); NwPit(mid, 88f, g, 9); NwSpout(mid, 96f, 74f, g, 50, 11); for (int k = 0; k < 5; k++) NwGush(NwFoeAt(k, t, 22f), k < 3 ? new Vector3(0.2f * (k - 1), k == 1 ? -0.6f : 0.6f, 1f) : new Vector3(0.1f, k == 3 ? -1f : 1f, 0.3f), g - (k < 3 ? 0f : 0.05f), 1.4f, k * 5 + 60); }
      if (t > 0.98f && t < NwBlow) AnMark(mid, 92f, RoL(t, 0.98f, 1.06f), t, NwHot);
    }
    void NwMaidenFx(float t) {
      V2 c = nwHome + NwCage; float on = RoS(t, 0.3f, 0.55f) * (1f - RoL(t, NwShut, NwShut + 0.1f)), near = RoS(t, 0.6f, 0.98f); if (on > 0f) { float r = NwKey(t, 0.5f, 104f, 0.94f, 80f); EfBegin(c); EfDown(); FanGradient(c, r, NwBlack.WithAlpha(0.62f * on), NwDark.WithAlpha(0.35f * on), 44); Arc(c, r, 3.4f, NwHot.WithAlpha(0.95f * on), 60); EfUp(); EfDome(c, r, r * 0.95f, NwRed.WithAlpha((0.08f + 0.1f * near) * on)); EfEnd(); for (int k = 0; k < 4; k++) RoHoop(Ro(c, 12f + r * 0.24f * k), r * Mathf.Sqrt(1f - 0.055f * k * k), 0f, 0f, 1.6f + 1.2f * near, NwRed.Mix(NwHot, near).WithAlpha(0.65f * on), 46); }
      Vector3 hr = HmHand(nwMe, HmBodyOf(nwMe), 1), hl = HmHand(nwMe, HmBodyOf(nwMe), -1); float str = RoS(t, 0.4f, 0.6f) * (1f - RoL(t, 1.38f, 1.5f)); if (str > 0f) { for (int k = 0; k < 6; k++) { float an = MathX.Pi * (0.72f + 0.11f * k); Vector3 to = Ro(c + V2.FromAngle(an) * (t < NwShut ? NwKey(t, 0.5f, 104f, 0.94f, 80f) : 60f), 16f + 10f * (k % 3)); NwVein(k < 3 ? hr : hl, to, 1.1f, 0.6f * str, 12f * (1f - near), t, k * 3); } EfPuff(RoXY(hr), hr.z, 6f + 6f * near, NwHot.WithAlpha(0.7f * str)); EfPuff(RoXY(hl), hl.z, 6f + 6f * near, NwHot.WithAlpha(0.7f * str)); }
      for (int b = 0; b < 2; b++) { float g = t - (b == 0 ? NwShut : NwBack); if (g < 0f || g > 1.2f) continue; if (g < 0.16f) { float f = 1f - g / 0.16f; for (int i = 0; i < 26; i++) { Vector3 d = NwDir(i * 2.4f, Mathf.Asin((i + 0.5f) / 26f)); Vector3 h = Ro(c, 24f); EfStick(h - d * 20f, h + d * (100f * (0.6f + 0.5f * RoH(i))), 5f * f, 0.3f, NwPale.WithAlpha(f), NwHot.WithAlpha(0.3f * f)); } EfPuff(c, 26f, 54f * f, NwPale.WithAlpha(0.9f * f)); } if (b == 0) { NwPit(c, 78f, g, 5); } else { AnBurst(c, 104f, g, 17, NwPale, NwRed, 120f); NwSpout(c, 90f, 82f, g, 54, 13); } for (int k = 0; k < 5; k++) NwGush(NwFoeAt(k, t, 22f), new Vector3((k % 2 == 0 ? 1f : -1f) * 0.8f, 0.5f * (k - 2), 0.5f), g - 0.01f * k, b == 0 ? 1.3f : 1.5f, k * 5 + 30 * b); }
      if (t > NwShut + 0.05f && t < NwBack) { float a = RoL(t, NwShut + 0.05f, NwShut + 0.15f); for (int k = 0; k < 5; k++) for (int i = 0; i < 3; i++) { Vector3 o = NwFoeAt(k, t, 20f); var n = nwN[(k * 37 + i * 61) % NwMany]; NwVein(o, n.P - n.D * 10f, 1.2f, 0.75f * a, 5f, t, k * 7 + i); } }
    }
    void NwMawFx(float t) {
      V2 c = nwHome + NwBite; Vector3 up; if (t > 0.1f && t < 0.42f) { float u = RoL(t, 0.14f, 0.36f); Vector3 q = NwMe(t, 1f); for (int i = 1; i <= 20; i++) { float k = i / 20f; if (k > u) break; V2 p2 = V2.Lerp(nwHome, c, k) + new V2(0f, 9f * Mathf.Sin(k * 14f)); EfBegin(p2); EfDown(); Line(RoXY(q), p2, 13f, NwDark.WithAlpha(0.9f)); Line(RoXY(q), p2, 4.5f, NwHot.WithAlpha(0.9f)); EfUp(); EfEnd(); q = Ro(p2, 1f); } }
      float pool = RoOut(t, 0.26f, 0.5f) * (1f - RoS(t, 1.66f, 2f)); NwPool(c, 88f * pool, Mathf.Min(1f, pool * 3f), t, 3);
      if (t > 0.38f && t < 1.53f) { const int n = 22; float gape = Mathf.Clamp01(NwJaw(t) / 84f);
        for (int s = -1; s <= 1; s += 2) { Vector3 q = default(Vector3), qi = default(Vector3); for (int i = 0; i <= n; i++) { float phi = MathX.Pi * i / n; Vector3 g = NwGum(s, phi, t, out up); Vector3 inner = Ro(c + NwWorry(t) + new V2(s * 6f, -Mathf.Cos(phi) * NwGape * 0.8f), 2f); if (i > 0 && g.z > -3f && q.z > -3f) { NwSkin(q, g, inner, qi, NwRed.WithAlpha(0.9f), NwRed.WithAlpha(0.9f), NwBlack.WithAlpha(0.92f), NwBlack.WithAlpha(0.92f)); Vector3 z0 = new Vector3(q.x, q.y, Mathf.Max(1f, q.z)), z1 = new Vector3(g.x, g.y, Mathf.Max(1f, g.z)); EfStick(z0, z1, 15f, 15f, NwDark, NwDark); EfStick(z0 + NwUp * 2f, z1 + NwUp * 2f, 9f, 9f, NwRed, NwRed); EfStick(z0 + NwUp * 4.5f, z1 + NwUp * 4.5f, 2.4f, 2.4f, NwHot, NwPale); } q = g; qi = inner; }
          for (int f = 0; f < NwFangs; f++) { float phi = NwPhi(s, f), tall = NwFang(phi) * 1.18f; Vector3 g = NwGum(s, phi, t, out up), tip = g + up * tall; if (tip.z < 1f) continue; if (g.z < 0.5f) g = Vector3.Lerp(g, tip, Mathf.Clamp01((0.5f - g.z) / Mathf.Max(0.1f, tip.z - g.z))); EfCrystal(g, tip, 6.4f * (0.7f + tall / 90f), NwDark, NwRed.Mix(NwPale, 0.35f), 0.2f, 0.9f, 0.9f, 6); } } }
      foreach (float s in new[] { 0.42f, 0.725f, 1.035f, 1.5f }) { float g = t - s; if (g < 0f || g > 1f) continue; NwSpout(c, s == 1.5f ? 96f : 74f, s == 1.5f ? 92f : s == 0.42f ? 40f : 60f, g, s == 1.5f ? 60 : 34, (int)(s * 50f)); if (s > 0.5f && s < 1.4f) { float u = RoL(g, 0f, 0.3f); if (u < 1f) { Vector3 h = Ro(c, 54f); EfPuff(c, 50f, 44f * (1f - u), NwPale.WithAlpha(0.85f * (1f - u))); for (int i = 0; i < 2; i++) RoHoop(h, (30f + 84f * RoOut(u, 0f, 1f)) * (1f - 0.25f * i), 0f, 0f, 5f * (1f - u), (i == 0 ? NwPale : NwHot).WithAlpha(1f - u), 40); EfBegin(c); EfWave(c, 70f + 60f * RoOut(u, 0f, 1f), 30f * (1f - u), NwRed.WithAlpha(0.85f * (1f - u)), 50); EfEnd(); } } for (int k = 0; k < 5 && s > 0.5f; k++) NwGush(NwFoeAt(k, t, 24f), new Vector3((k % 2 == 0 ? 1f : -1f) * 0.6f, 0.4f * (k - 2), 0.7f), g, s == 1.5f ? 1.2f : 1.4f, k * 5 + (int)(s * 30f)); }
      if (t > 1.5f) AnBurst(c, 92f, t - 1.5f, 19, NwPale, NwRed, 130f);
    }
    void NwLotusFx(float t) {
      V2 me = RoXY(NwMe(t, 0f)); float pool = RoOut(t, 0.16f, 0.4f) * (1f - RoS(t, 1.6f, 2f)); NwPool(me, 50f * pool, 0.9f * Mathf.Min(1f, pool * 3f), t, 5);
      if (t > 0.36f && t < NwScatter + 0.06f) for (int r = 2; r >= 0; r--) for (int k = 0; k < NwPet[r]; k++) {
        Vector3 root, up, side; float len; NwPetal(r, k, t, out root, out up, out side, out len); if (len < 4f) continue; float a = 1f - RoL(t, NwScatter, NwScatter + 0.06f), lit = RoL(t, NwBloom[r] - 0.04f, NwBloom[r]) * (1f - RoL(t, NwBloom[r], NwBloom[r] + 0.25f)); const int n = 7; Vector3 pl = default(Vector3), pr = default(Vector3), pm = default(Vector3);
        for (int i = 0; i <= n; i++) { float s = i / (float)n; Vector3 m = NwLeafAt(root, up, side, len, s, 0f), l = NwLeafAt(root, up, side, len, s, -1f), q = NwLeafAt(root, up, side, len, s, 1f); if (i > 0) { Rgba c0 = NwDark.Mix(NwRed, (s - 1f / n) * 1.1f + lit).WithAlpha(0.86f * a), c1 = NwDark.Mix(NwRed, s * 1.1f + lit).WithAlpha(0.86f * a), e0 = NwRed.Mix(NwHot, 0.35f + lit * 0.6f).WithAlpha(0.72f * a); NwSkin(pm, m, l, pl, c0, c1, e0, e0); NwSkin(pm, m, q, pr, EfShade(c0, 0.7f), EfShade(c1, 0.7f), e0, e0); EfStick(pl, l, 1.7f, 1.7f, NwHot.WithAlpha(a), NwPale.WithAlpha(a)); EfStick(pr, q, 1.7f, 1.7f, NwHot.WithAlpha(a), NwPale.WithAlpha(a)); } pl = l; pr = q; pm = m; } }
      if (t > 0.42f && t < 0.9f) { float k = RoS(t, 0.44f, 0.8f) * (1f - RoL(t, 0.84f, 0.9f)); EfPuff(me, 48f, 12f + 24f * k, NwHot.WithAlpha(0.7f * k)); RoShaft(me, 34f * k, 120f, NwRed.WithAlpha(0.4f * k), 0.2f); for (int i = 0; i < 20; i++) { float u = MathX.Fmod(RoH(i) + t * 1.8f, 1f); V2 d = V2.FromAngle(RoH(i + 20) * MathX.Tau + u * 2f); Vector3 p = Ro(me + d * (96f * (1f - u) + 10f), 2f + 30f * u * u); EfStick(p, p + new Vector3(d.X, d.Y, 0f) * 10f, 2.6f, 0.4f, NwHot.WithAlpha(k * u), NwRed.WithAlpha(0f)); } }
      for (int r = 0; r < 3; r++) { float g = t - NwBloom[r] + 0.02f; if (g < 0f || g > 0.4f) continue; float u = RoL(g, 0f, 0.36f), R = NwPetR[r] + NwPetL[r]; EfBegin(me); EfWave(me, R * (0.5f + 0.55f * RoOut(u, 0f, 1f)), 34f * (1f - u), NwRed.WithAlpha(0.85f * (1f - u)), 52); EfWave(me, R * (0.35f + 0.5f * RoOut(u, 0f, 1f)), 46f * (1f - u), NwHot.WithAlpha(0.5f * (1f - u)), 46); EfEnd(); if (r == 0) EfPuff(me, 40f, 60f * (1f - u), NwPale.WithAlpha(0.8f * (1f - u))); NwSpout(me, R, 44f, g, 20, 9 + r * 20); }
      for (int k = 0; k < 8; k++) { V2 s = NwF(k); float rr = s.Length; int ring = rr < 74f && k % 2 == 0 ? 0 : rr < 78f ? 1 : 2; var w = new Vector3(s.X, s.Y, rr * 0.4f); NwGush(NwFoeAt(k, t, 22f), w, t - NwBloom[ring], 1.25f, k * 3 + 1); NwGush(NwFoeAt(k, t, 22f), w, t - NwScatter - 0.02f - rr / 1500f, 1.2f, k * 3 + 50); }
      float x = t - NwScatter; if (x > 0f && x < 0.45f) { for (int i = 0; i < 3; i++) { float u = RoL(x, 0.03f * i, 0.26f + 0.05f * i); if (u > 0f && u < 1f) RoHoop(Ro(me, 20f + 6f * i), 40f + 110f * RoOut(u, 0f, 1f), 0f, 0f, 4.4f * (1f - u), (i == 1 ? NwPale : NwHot).WithAlpha(1f - u), 54); } float f = 1f - RoL(x, 0.06f, 0.3f); EfSweep(me, 46f, 96f, t * 14f, t * 14f + 4.4f, 20f, 22f, NwRed.WithAlpha(0.4f * f), NwPale.WithAlpha(0.9f * f), 3f, 34); }
    }

    public static Player nwMe;
    void NwFx(float t0) {
      if (!NwOn) return; float t = nwT; HmBodyOf(nwMe); if (Time.frameCount != nwFrame) { nwFrame = Time.frameCount; NwFly(t, nwDt); }
      switch (nwLook) { case "wings": NwWingsFx(t); break; case "screw": NwScrewFx(t); break; case "flock": NwFlockFx(t); break; case "storm": NwStormFx(t); break; case "lance": NwLanceFx(t); break; case "maiden": NwMaidenFx(t); break; case "maw": NwMawFx(t); break; case "lotus": NwLotusFx(t); break; }
      V2 me = RoXY(NwMe(t, 0f)); float around = 0f; foreach (var n in nwN) if (n.A > 0.5f && (RoXY(n.P) - me).Length < 84f) around += 1f / NwMany; AnGlow(me, 92f, NwRed.WithAlpha(0.3f * around)); foreach (var n in nwN) NwNeedle(n.P, n.D, n.S, n.A, n.Hot, n.V.magnitude);
      if (t > 1.5f && nwLook != "flock" && nwLook != "maiden" && nwLook != "storm") for (int i = 0; i < 16; i++) { float a0 = 1.55f + 0.7f * RoH(i + 300), g = (t - a0) / 0.35f; if (g < 0f || g > 1f) continue; V2 d = V2.FromAngle(i * 2.4f + g * 2f); Vector3 p = NwMe(t, 24f) + new Vector3(d.X, d.Y, 0.3f) * (6f + 34f * g); EfStick(p - new Vector3(d.X, d.Y, 0f) * 7f, p, 0.5f, 3.2f * (1f - g), NwDark.WithAlpha(0.4f), NwHot.WithAlpha(1f - g)); }  // what the siphon takes out of you
    }
  }
}
static partial class Shot {
  static bool SwarmClip(string name, Action frame) {
    var env = Environment.GetEnvironmentVariable("SWARMMOCK"); if (env == null) return false;
    var q = env.Split(','); string look = q[0]; int every = q.Length > 1 ? int.Parse(q[1]) : 1, n = 0; var inv = System.Globalization.CultureInfo.InvariantCulture; const BindingFlags inst = BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance; var g = host.Game; g.Bot = false; bool today = look.StartsWith("today");
    float lo = q.Length > 3 ? float.Parse(q[2], inv) : -9f, hi = q.Length > 3 ? float.Parse(q[3], inv) : 99f;
    g.Enemies.Clear(); g.Bullets.Clear(); g.Zones.Clear(); g.Orbs.Clear(); g.Coins.Clear(); g.Loots.Clear(); g.Patches.Clear(); g.Props.Clear(); g.Minions.Clear(); g.Effects.Clear(); g.RoomsUp = false; g.Layout = LayoutId.Open; g.LayoutAge = 5f;
    V2 home = new V2(look == "lotus" ? 800f : 640f, 460f); foreach (var p in g.Players.Values) { p.Stats = new Stats(); p.AegisT = 0f; foreach (var sl in p.Slots) sl.Id = AbilityId.None; if (p != me) p.Pos = p.Disp = new V2(150f, 820f); }
    me.Kit = Kit.Hemomancer; me.IsBot = false; me.ShieldHp = me.IronCap = 0f; me.Role = Role.Dps; me.Def = Defs.Get(Role.Dps); me.Weapon = Defs.WeaponOf(WeaponId.NeedleSwarm); me.MaxHp = me.Hp = me.Def.Hp; me.Pos = me.Disp = home; me.Aim = 0f; ArenaApp.nwLook = look; ArenaApp.nwHome = home; ArenaApp.nwMe = me;
    var spots = ArenaApp.NwFoes[look]; var foes = new List<Enemy>(); foreach (var s in spots) { var e = (Enemy)typeof(Game).GetMethod("SpawnEnemyAt", inst).Invoke(g, new object[] { EnemyType.Grunt, home + s, 0f, 0, false }); e.SpawnT = 0f; e.Spawning = false; e.Pos = e.Disp = home + s; e.Ang = (s * -1f).Angle; e.Hp = e.MaxHp = 1e6f; foes.Add(e); }
    var set = new Action<string, object>((k, v) => typeof(ArenaApp).GetField(k, f2).SetValue(app, v)); var cm = ArenaApp.NwCam[look]; V2 cam = home + new V2(cm[0], cm[1]); Input.mousePosition = new Vector3(-400f, 360f, 0f); float zoom = float.Parse(Environment.GetEnvironmentVariable("SWZOOM") ?? cm[2].ToString(inv), inv);
    var stops = ArenaApp.NwStops[look]; Func<float, float> script = real => { float t = real; for (int i = 0; i < stops.Length; i += 2) if (t > stops[i]) t = Mathf.Max(stops[i], t - stops[i + 1]); return t; }; float len = ArenaApp.NwEnds[look]; for (int i = 1; i < stops.Length; i += 2) len += stops[i]; var steps = new List<string>(); float was = 0f;
    for (int i = -60; i < len * 60f; i++) {
      float real = Mathf.Max(0f, i / 60f), t = script(real), dt = i <= 0 ? 1f / 60f : Mathf.Max(0f, t - was); was = t; ArenaApp.nwT = t; ArenaApp.nwDt = dt; g.State = MatchState.Fighting; me.InvulnT = 0f; me.Flash = 0f; me.Hp = me.MaxHp; me.Pos = me.Disp = home + (today ? V2.Zero : ArenaApp.NwWay(t)); me.Aim = 0f; me.AimAt = me.Pos + new V2(220f, 0f);
      if (today) {  // the game itself: Fire held on them, or two presses of the Alt
        bool alt = look == "today-alt" && (i == 12 || i == 13), fire = look == "today" && i >= 4; V2 aim = look == "today" ? foes[0].Pos : home + new V2(220f, 0f); for (int k = 0; k < foes.Count; k++) { foes[k].Pos = foes[k].Disp = home + spots[k]; foes[k].FireT = 99f; foes[k].Speed = 0f; }
        host.Poll(); g.FixedStep(1f / 60f, new PlayerInput { AimAt = aim, Fire = fire, WeaponAction = alt }); g.Update(1f / 60f); me.Pos = me.Disp = home; me.AimAt = aim; me.Aim = (aim - home).Angle; for (int k = 0; k < foes.Count; k++) foes[k].Pos = foes[k].Disp = home + spots[k]; foreach (var p in g.Players.Values) p.Disp = p.Pos;
      } else { g.Effects.Clear(); for (int k = 0; k < foes.Count; k++) { var e = foes[k]; bool fl, st; Vector3 at = ArenaApp.NwFoe(k, t, out fl, out st); e.Pos = e.Disp = home + new V2(at.x, at.y); e.Ang = (spots[k] * -1f).Angle; e.StunT = st ? 0.3f : 0f; e.FireT = 99f; e.AirFrom = 0f; e.AirMax = 0.96f; e.AirT = at.z <= 0.3f ? 0f : 0.96f * (1f - Mathf.Asin(Mathf.Clamp01(at.z / 60.8f)) / MathX.Pi); e.Flash = fl ? 0.1f : 0f; } }
      Time.time += dt; Time.unscaledTime += dt; Time.deltaTime = Time.unscaledDeltaTime = dt; Time.frameCount++; V2 shake = V2.Zero; var sh = ArenaApp.NwShakes[look]; for (int k = 0; k < sh.Length; k += 2) { float a = t - sh[k]; if (a >= 0f && a < 0.25f) shake += V2.FromAngle(real * 95f + k) * (sh[k + 1] * (1f - a / 0.25f) * 0.6f); }
      set("camZoom", zoom); set("camFocus", (Environment.GetEnvironmentVariable("SWBODY") == "1" ? me.Pos + new V2(6f, -10f) : cam) + shake); set("tdLean", V2.Zero); set("aimLine", false); set("trauma", 0f);
      if (i >= 0 && i % every == 0 && t >= lo && t <= hi) { GpuRecord(name + "-" + n++.ToString("000"), true, frame); steps.Add(Environment.GetEnvironmentVariable("SWLABEL") == "1" ? t.ToString("0.00", inv) : ""); } else { Graphics.Card = (m, x, y, z) => { }; frame(); Graphics.Card = null; }
      GL.Tris.Clear(); GUI.Log.Clear();
    }
    File.WriteAllLines(name + ".steps", steps); Console.Error.WriteLine("{0} frames", n); Environment.Exit(0); return true;
  }
}
