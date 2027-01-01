using System; using System.Collections.Generic; using System.IO; using System.Linq; using System.Reflection; using Arena; using UnityEngine;
// GOREMOCK=<look>[,<every>] (GPU=1 VIEW=3d; goremock.sh runs it): the Gore Mortar's rework acted out by the real figure and enemies in the real arena, with the game's 3D
// draw code (Docs/GoreMortarRework.md says what each look is). A mockup: no rules are played. Fire: shells, jaws, drum. Alt: hand, leap, roll. today and today-alt are the game's own, played by the game.
// The game has none of it: goremock.sh compiles copies of five files that call DrawGoreMock, GbPlay and GbLift. The small helpers (RoS, RoL, RoOut, RoH, RoHoop...) are ShotOrbMock.cs's.
namespace Arena {
  public partial class ArenaApp {
    public static string gbLook; public static float gbT; public static V2 gbHome; static HmClip gbMove; static readonly Dictionary<int, Vector3> gbMouths = new Dictionary<int, Vector3>();
    static readonly Rgba GbWet = new Rgba(0.8f, 0.05f, 0.11f), GbDeep = new Rgba(0.33f, 0.012f, 0.05f), GbFoam = new Rgba(1f, 0.5f, 0.48f), GbFlesh = new Rgba(0.44f, 0.035f, 0.075f), GbMeat = new Rgba(0.64f, 0.075f, 0.11f), GbGum = new Rgba(0.28f, 0.015f, 0.05f),
      GbBone = new Rgba(0.95f, 0.89f, 0.76f), GbBoneOld = new Rgba(0.74f, 0.6f, 0.45f), GbEdge = new Rgba(0.95f, 0.2f, 0.22f, 0.7f);
    static Vector3 Gb(float x, float y, float z) => new Vector3(gbHome.X + x, gbHome.Y + y, Mathf.Max(0.4f, z));
    static Vector3 GbV(float x, float y, float z) => new Vector3(x, y, z);

    // ---- what the body does (HemoClips.cs's language)
    static readonly Dictionary<string, string> GbClips = new Dictionary<string, string> {
      ["shells"] = "h 0 14 6 24,.1 7 9 21,.24 2 10 18,.28 20 6 30,.35 10 8 37,.5 9 10 27,.62 6 13 23,.84 8 9 21,.94 4 10 18,.98 15 7 36,1.05 8 9 41,1.2 8 11 28,1.45 5 13 22,1.72 6 9 21,1.86 1 9 17,1.96 -1 9 16,2.0 22 4 32,2.08 9 8 43,2.3 6 11 31,2.9 10 9 26,3.3 14 9 30,3.8 13 8 25"
        + "|b 0 0 6,.1 -2 20,.24 -4 46,.28 0 30,.35 0 72,.5 8 30,.84 0 30,.94 0 66,.98 0 52,1.05 0 86,1.2 10 34,1.72 0 26,1.86 -4 42,1.96 -4 46,2.0 0 24,2.08 0 80,2.3 6 40,2.9 0 14,3.8 0 4"
        + "|l 0 17 -5 24,.1 18 -3 26,.24 14 -2 27,.28 25 -3 33,.35 19 -6 38,.48 8 -9 27,.56 4 -3 20,.62 5 -2 21,.7 13 -15 36,.78 21 -6 36,.84 17 4 30,.94 14 0 27,.98 22 -3 38,1.05 15 -6 42,1.2 9 -9 30,1.3 4 -3 25,1.4 5 -2 26,1.48 14 -15 40,1.6 15 -14 47,1.66 20 -6 40,1.72 16 3 30,1.86 13 0 26,2.0 26 -3 34,2.08 18 -8 42,2.3 14 -10 32,2.5 17 -14 36,2.72 17 -14 36,2.84 15 -12 30,2.95 20 -17 40,3.3 12 -12 28,3.8 15 -7 25"
        + "|n 0 6,.1 8,.24 -11,.28 24,.35 -20,.5 2,.6 16,.7 -8,.84 8,.94 -12,.98 14,1.05 -24,1.2 0,1.34 18,1.48 -10,1.62 -12,1.72 6,1.86 -12,1.96 -15,2.0 32,2.08 -28,2.3 -6,2.6 8,2.94 -8,3.3 6,3.8 6"
        + "|c 0 3,.1 6,.24 8,.28 2,.35 8,.5 4,.6 5,.84 5,.94 9,.98 2,1.05 9,1.2 4,1.34 5,1.6 1,1.72 6,1.86 10,1.96 11,2.0 1,2.08 11,2.3 6,2.9 5,3.8 3|w 0 10,.1 20,.24 32,.28 -10,.35 8,.5 16,.6 -12,.7 26,.84 12,.94 30,.98 -8,1.05 10,1.34 -14,1.48 26,1.62 30,1.86 36,1.96 38,2.0 -14,2.08 10,2.9 10,3.8 10"
        + "|R 0 -5 7,.24 -10 8,.35 -13 9,.84 -10 8,1.05 -13 9,1.72 -11 9,1.96 -12 9,2.08 -18 10,3.1 -12 9,3.8 -5 7|L 0 6 -6,.24 8 -6,.28 13 -6,.84 10 -6,.98 11 -6,1.72 9 -6,2.0 15 -6,3.1 11 -6,3.8 6 -6|u .26 0,.31 2.5,.38 0,.96 0,1.01 2,1.08 0,1.98 0,2.04 5,2.14 0|e .2 1,.36 1,.42 0,1.9 1,2.1 1,2.2 0|E .6 0,.64 1,.74 1,.8 0,1.4 0,1.44 1,1.56 1,1.64 0|g .1 .6,.26 1,.3 0",
      ["jaws"] = "h 0 14 6 24,.12 9 9 21,.38 2 10 18,.42 21 6 31,.5 8 8 39,.66 8 11 30,.84 8 11 28,1.0 15 12 20,1.16 17 14 14,1.3 21 6 42,1.38 21 5 41,1.52 19 8 32,1.62 21 5 42,1.74 18 6 38,1.84 17 18 27,2.1 13 12 26,2.8 14 7 24"
        + "|b 0 0 5,.12 -2 30,.38 -4 50,.42 0 30,.5 0 76,.66 6 40,1 0 20,1.16 0 14,1.3 -90 -10,1.74 -84 -6,1.84 20 10,2.8 0 5"
        + "|l 0 18 -4 24,.12 18 -3 25,.38 14 -2 27,.42 25 -3 34,.5 18 -6 40,.66 13 -11 30,.84 12 -13 24,1 15 -13 13,1.16 17 -14 8,1.24 18 -13 10,1.3 21 -2 30,1.38 21 -2 31,1.52 19 -6 18,1.62 21 -2 30,1.74 19 -4 28,1.84 17 -20 24,2.1 14 -10 24,2.8 18 -4 24"
        + "|n 0 6,.38 -12,.42 28,.5 -24,.66 2,1 12,1.16 18,1.3 22,1.52 14,1.62 26,1.74 14,1.84 -14,2.1 -4,2.8 6|c 0 3,.12 6,.38 9,.42 2,.5 9,.84 5,1.16 9,1.3 3,1.52 7,1.62 4,1.84 2,2.8 3|w 0 10,.38 34,.42 -12,.5 8,1 0,1.84 0,2.8 10|R 0 -5 7,.38 -11 9,.5 -14 9,1.3 -11 9,2.1 -11 9,2.8 -5 7|L 0 6 -6,.38 9 -6,.42 14 -6,1.3 12 -8,2.1 12 -8,2.8 6 -6"
        + "|u .4 0,.45 3,.54 0,1.24 0,1.3 3,1.38 0|e .3 1,.5 1,.56 0,1.2 0,1.24 1,1.36 1,1.44 0|E 1.2 0,1.24 1,1.36 1,1.44 0,1.56 0,1.6 1,1.68 0|g .1 .5,.4 1,.45 0",
      ["drum"] = "h 0 14 6 24,.14 3 11 18,.3 1 11 17,.33 17 8 27,.38 7 10 24,.45 18 8 29,.52 5 10 24,.8 1 11 17,.9 0 11 16,.93 17 8 28,.98 7 10 25,1.05 18 8 30,1.12 5 10 25,1.4 0 11 17,1.5 -1 11 16,1.53 18 8 29,1.58 7 10 26,1.65 19 8 31,1.72 5 11 27,1.95 6 16 30,2.08 2 17 48,2.16 1 17 50,2.24 19 10 14,2.34 20 10 12,2.7 18 10 15,3.1 14 7 24"
        + "|b 0 0 5,.14 -2 34,.3 -2 40,.33 0 34,.38 0 50,.45 0 36,.52 0 52,.9 0 46,.93 0 38,.98 0 54,1.05 0 40,1.12 0 56,1.5 0 50,1.53 0 42,1.58 0 58,1.65 0 44,1.72 0 64,1.95 0 50,2.16 20 80,2.24 0 -30,2.7 0 -26,3.1 0 5"
        + "|l 0 18 -4 24,.14 16 0 25,.3 14 0 25,.33 24 -2 30,.38 17 -2 29,.45 25 -2 32,.52 15 -2 28,.9 14 0 25,.93 24 -2 31,.98 17 -2 30,1.05 25 -2 33,1.12 15 -2 29,1.5 14 0 25,1.53 24 -2 32,1.58 17 -2 31,1.65 25 -2 34,1.72 12 -10 32,1.95 6 -16 34,2.08 4 -14 54,2.16 3 -12 57,2.24 20 -9 9,2.34 21 -9 7,2.7 19 -10 10,3.1 18 -4 24"
        + "|n 0 6,.3 -6,.33 14,.38 -4,.45 16,.52 -8,.9 -8,.93 14,.98 -6,1.05 16,1.12 -10,1.5 -10,1.53 14,1.58 -8,1.65 18,1.72 -14,1.95 -4,2.16 -24,2.24 42,2.34 46,2.7 34,3.1 6|c 0 3,.14 7,.3 8,.45 5,.52 8,.9 9,1.05 5,1.12 9,1.5 9,1.65 4,1.72 9,1.95 4,2.16 -2,2.24 11,2.7 9,3.1 3|w 0 10,.3 26,.33 8,.38 20,.45 4,.52 24,.9 26,.93 8,1.05 4,1.12 24,1.5 28,1.53 8,1.65 2,1.72 20,2.16 0,2.24 0,3.1 10"
        + "|R 0 -5 7,.2 -12 10,1.72 -14 10,2.0 -8 8,2.24 -12 9,2.7 -12 9,3.1 -5 7|L 0 6 -6,.2 11 -7,1.72 11 -7,2.0 6 -7,2.24 14 -7,2.7 14 -7,3.1 6 -6|u 2.0 0,2.14 9,2.24 0|e .3 1,.48 1,.54 0,.9 1,1.08 1,1.14 0,1.5 1,1.68 1,1.74 0,2.14 0,2.18 1,2.3 1,2.36 0|E 2.14 0,2.18 1,2.3 1,2.36 0|g .1 .6,1.7 .6,1.95 1,2.2 1,2.26 0",
      ["hand"] = "h 0 14 6 24,.1 9 12 36,.18 6 12 44,.26 18 8 13,.29 17 8 11,.34 16 9 20,.5 9 14 23,.7 5 16 25,1.1 0 17 24,1.3 -2 18 24,1.42 6 16 20,1.7 8 15 20,2.2 12 10 23,2.7 14 6 24"
        + "|b 0 0 5,.1 0 60,.18 0 72,.26 6 -66,.3 6 -72,.36 4 -40,.5 12 10,.7 16 30,1.3 24 34,1.42 10 -20,2.7 0 5"
        + "|l 0 18 -4 24,.1 14 -4 36,.18 10 -6 43,.26 21 -2 17,.34 20 -3 16,.44 17 -9 8,.49 17 -9 7,.56 21 -8 36,.64 21 -9 48,.74 22 -8 50,.82 20 -7 46,.9 20 -8 47,1.08 4 -12 57,1.16 2 -12 59,1.3 1 -12 59,1.38 20 -8 40,1.44 24 -7 9,1.56 23 -7 7,1.75 22 -9 9,2.0 18 -14 20,2.7 18 -4 24"
        + "|n 0 6,.1 -8,.18 -16,.26 34,.3 36,.44 30,.56 -8,.64 -14,.82 2,1.08 -18,1.3 -24,1.38 20,1.44 44,1.56 44,1.75 38,2.1 12,2.7 6|c 0 3,.1 1,.18 -1,.26 9,.3 10,.44 11,.56 1,.64 -1,.82 4,1.08 2,1.3 0,1.44 11,1.75 10,2.7 3|w 0 10,.18 4,.26 0,.44 22,.56 26,.82 30,1.08 -18,1.3 -28,1.38 14,1.44 30,1.75 26,2.7 10"
        + "|R 0 -5 7,.26 -9 8,.56 -8 8,1.3 -10 9,1.44 -14 9,1.9 -14 9,2.7 -5 7|L 0 6 -6,.26 10 -7,.56 9 -7,1.2 7 -7,1.38 11 -7 3,1.44 17 -7,1.9 17 -7,2.7 6 -6|u .08 0,.18 4,.26 0,.54 0,.62 4,.72 0,1.3 0,1.37 5,1.44 0|e .1 1,.3 1,.36 0|E .48 0,.52 1,.68 1,.76 0,1.32 0,1.34 1,1.5 1,1.58 0|g .4 0,.5 1,1.3 1,1.46 0",
      ["leap"] = "h 0 14 6 24,.14 12 8 32,.24 8 8 34,.3 11 7 11,.35 10 7 9,.42 4 12 26,.56 2 18 34,.74 6 13 40,.82 10 9 42,.86 12 7 24,.94 6 10 34,1.04 0 9 56,1.12 -2 8 58,1.2 20 6 16,1.26 21 6 10,1.6 20 7 11,2.0 16 12 22,2.6 14 6 24"
        + "|b 0 0 5,.14 0 40,.24 0 10,.3 0 -84,.36 0 -86,.46 30 -60,.56 30 -20,.74 0 10,.84 0 -76,.9 0 -80,.98 0 10,1.06 0 100,1.12 0 110,1.2 0 -40,1.26 0 -70,1.6 0 -66,2.0 10 0,2.6 0 5"
        + "|l 0 18 -4 24,.14 16 -2 32,.24 12 -2 30,.3 13 -3 13,.36 12 -3 12,.46 2 -18 30,.58 -4 -22 38,.74 8 -6 40,.84 13 -3 28,.94 4 -12 40,1.04 1 -6 58,1.12 -1 -5 60,1.2 20 -4 18,1.26 21 -5 12,1.6 19 -8 13,1.72 2 -20 30,2.0 2 -20 30,2.6 18 -4 24"
        + "|n 0 6,.14 -4,.24 20,.3 30,.36 24,.46 -8,.58 -4,.74 20,.84 34,.94 0,1.04 -22,1.12 -28,1.2 42,1.26 50,1.6 42,1.8 8,2.6 6|c 0 3,.14 2,.24 9,.3 12,.36 2,.5 -2,.7 2,.84 2,1.12 -2,1.2 10,1.28 14,1.6 11,1.8 4,2.6 3|w 0 10,.3 0,.5 40,.74 0,1.12 0,1.26 0,1.72 -20,2 -20,2.6 10|y .36 0,.44 -40,.6 -250,.7 -360"
        + "|u .32 0,.36 14,.46 44,.58 64,.7 74,.8 78,.9 80,.98 78,1.06 66,1.14 36,1.2 0|R 0 -5 7,.3 -8 9,.4 -8 8 2,.6 -2 8 8,.84 -8 8 6,1.1 -10 9 8,1.2 -10 11 0,1.7 -10 11 0,2.6 -5 7|L 0 6 -6,.3 8 -8,.4 4 -6 2,.6 7 -6 9,.84 6 -6 10,1.1 8 -7 12,1.2 14 -9 0,1.7 14 -9 0,2.6 6 -6"
        + "|e .2 1,.5 1,.56 0,1.02 0,1.06 1,1.3 1,1.4 0|E .36 0,.4 1,.64 1,.7 0,1.02 0,1.06 1,1.3 1,1.4 0|g .8 0,1.0 1,1.18 1,1.22 0",
      ["roll"] = "h 0 14 6 24,.14 7 10 22,.3 0 13 20,.42 -3 14 20,.46 22 5 21,.53 6 10 27,.66 7 12 25,.9 12 11 26,1.3 16 9 30,1.5 20 7 34,1.56 22 6 30,1.62 18 15 36,1.9 14 12 28,2.6 14 6 24"
        + "|b 0 0 5,.14 -2 4,.42 -2 -2,.46 0 -6,.53 0 36,.66 4 16,.9 0 4,1.5 0 20,1.62 20 40,2.6 0 5"
        + "|l 0 18 -4 24,.14 17 -3 24,.3 12 -2 21,.42 9 -2 20,.46 26 -4 22,.53 18 -8 29,.66 12 -12 27,.9 20 -12 30,1.3 24 -11 33,1.5 26 -8 34,1.56 22 -5 31,1.62 20 -19 38,1.9 15 -16 30,2.6 18 -4 24"
        + "|n 0 6,.14 2,.42 -16,.46 32,.53 -18,.66 -4,.9 10,1.5 20,1.56 24,1.62 -14,1.9 -2,2.6 6|c 0 3,.14 6,.42 11,.46 5,.53 9,.66 5,1.5 6,1.56 7,1.62 1,2.6 3|w 0 10,.3 36,.42 46,.46 -14,.53 12,.9 2,1.5 -6,1.62 10,2.6 10|R 0 -5 7,.42 -13 10,.53 -18 10,.9 -12 9,1.9 -11 9,2.6 -5 7|L 0 6 -6,.42 8 -7,.46 16 -6,1.9 12 -7,2.6 6 -6"
        + "|u .44 0,.48 2,.54 0|e .4 1,.52 1,.58 0|E 1.5 0,1.54 1,1.66 1,1.74 0|g .1 .4,.42 1,.46 0" };

    /// HemoMoves.cs, after HmWatch: this look's move, at its own time (it takes the place of Burst Pool's).
    void GbPlay(Player p, HmBody b, float now) {
      if (gbLook == null || p.Weapon.Id != WeaponId.GoreMortar) return;
      if (gbMove == null) { HmClipOf(HmMove.PoolBurst); hmClips[HmMove.PoolBurst] = gbMove = new HmClip(GbClips[gbLook], 99f); }
      b.Move = HmMove.PoolBurst; b.Pace = 1f; b.At = now - gbT; b.Began = now - 9f;
    }
    /// A hand of the figure, and the mortar's mouth.
    Vector3 GbHandAt(int s, float ahead) { var p = game.Me; return HmHas(p) ? HmHand(p, HmBodyOf(p), s, ahead) : Gb(20f, 0f, 30f); }
    /// Where the mouth was at shot `i`, fired at t0.
    Vector3 GbMouth(int i, float t0) { Vector3 at; if (gbT < t0) return GbHandAt(1, 19f); if (!gbMouths.TryGetValue(i, out at)) gbMouths[i] = at = GbHandAt(1, 19f); return at; }

    // ---- when and where
    public static float GbEnd => gbLook == "shells" ? 3.85f : gbLook == "jaws" ? 2.9f : gbLook == "drum" ? 3.2f : gbLook == "hand" ? 2.75f : gbLook == "leap" ? 2.6f : 2.6f;
    public static float[] GbStops => gbLook == "shells" ? new[] { 0.63f, 0.03f, 1.42f, 0.03f, 2.97f, 0.1f } : gbLook == "jaws" ? new[] { 1.31f, 0.1f, 1.62f, 0.05f } : gbLook == "drum" ? new[] { 2.25f, 0.04f, 2.55f, 0.05f } : gbLook == "hand" ? new[] { 0.52f, 0.04f, 0.88f, 0.04f, 1.44f, 0.11f } : gbLook == "leap" ? new[] { 0.33f, 0.05f, 0.95f, 0.04f, 1.21f, 0.1f } : new[] { 0.46f, 0.04f, 1.56f, 0.1f };
    public static float[] GbShakes => gbLook == "shells" ? new[] { 0.28f, 3f, 0.63f, 6f, 0.98f, 3f, 1.42f, 5f, 2.0f, 4f, 2.34f, 5f, 2.52f, 3f, 2.74f, 4f, 2.97f, 13f } : gbLook == "jaws" ? new[] { 0.42f, 4f, 0.8f, 6f, 1.31f, 12f, 1.62f, 8f, 1.84f, 5f } :
      gbLook == "drum" ? new[] { 0.33f, 2f, 0.45f, 2f, 0.72f, 4f, 0.84f, 4f, 0.93f, 2f, 1.05f, 2f, 1.36f, 5f, 1.48f, 5f, 1.53f, 2f, 1.65f, 2f, 2.0f, 5f, 2.12f, 5f, 2.25f, 7f, 2.4f, 7f, 2.55f, 10f } : gbLook == "hand" ? new[] { 0.28f, 5f, 0.52f, 8f, 0.88f, 5f, 1.18f, 4f, 1.44f, 15f } :
      gbLook == "leap" ? new[] { 0.33f, 9f, 0.95f, 8f, 1.21f, 14f } : new[] { 0.46f, 6f, 0.8f, 3f, 1.05f, 4f, 1.25f, 4f, 1.56f, 14f };
    public static V2 GbBody(float t) => gbLook == "leap" ? new V2(232f * RoS(t, 0.33f, 1.2f), -4f * RoS(t, 0.33f, 1.2f)) : gbLook == "roll" ? new V2(-10f * RoOut(t, 0.46f, 0.7f), 0f) : gbLook == "shells" ? new V2(-7f * RoOut(t, 2.0f, 2.25f), 0f) : V2.Zero;
    public static readonly Dictionary<string, V2> GbLookAt = new Dictionary<string, V2> { ["shells"] = new V2(140f, -20f), ["jaws"] = new V2(146f, -16f), ["drum"] = new V2(178f, -26f), ["hand"] = new V2(160f, -36f), ["leap"] = new V2(140f, -32f), ["roll"] = new V2(194f, -26f) };
    public static readonly Dictionary<string, V2[]> GbFoes = new Dictionary<string, V2[]> {
      ["shells"] = new[] { new V2(172f, -34f), new V2(226f, 30f), new V2(246f, -38f), new V2(190f, 46f) }, ["jaws"] = new[] { new V2(182f, -32f), new V2(236f, -14f), new V2(200f, 30f), new V2(320f, 30f) },
      ["drum"] = new[] { new V2(128f, -26f), new V2(206f, 24f), new V2(276f, -26f), new V2(312f, 22f) }, ["hand"] = new[] { new V2(184f, -30f), new V2(232f, 16f), new V2(196f, 34f), new V2(300f, -34f), new V2(318f, 26f) },
      ["leap"] = new[] { new V2(206f, -50f), new V2(282f, -30f), new V2(268f, 44f), new V2(190f, 40f) }, ["roll"] = new[] { new V2(128f, 6f), new V2(190f, -10f), new V2(246f, 12f), new V2(318f, -40f), new V2(326f, 34f) } };
    static Vector3 GbFly(Vector3 at, V2 by, float t, float t0, float high, float over = 0.55f) => at + new Vector3(by.X, by.Y, 0f) * RoOut(t, t0, t0 + over) + new Vector3(0f, 0f, high * Mathf.Sin(MathX.Pi * RoL(t, t0, t0 + over * 0.95f)));
    /// Where foe k is (z: off the floor), and what of it is lit.
    public static Vector3 GbFoe(int k, float t, out bool flash, out bool stun) {
      V2 s = GbFoes[gbLook][k]; var p = new Vector3(s.X, s.Y, 0f); float fl = 99f; stun = false; Func<V2, V2> from = c => { var d = s - c; return d.Length < 1f ? new V2(1f, 0f) : d.Normalized(); };
      Action<float> hit = at => { if (t >= at) fl = Mathf.Min(fl, t - at); };
      switch (gbLook) {
        case "shells": {
          hit(0.63f); p = GbFly(p, from(GbGlobAt) * (k == 0 || k == 3 ? 12f : 4f), t, 0.63f, k == 0 || k == 3 ? 22f : 0f, 0.32f);
          float r = 1.4f + 0.05f * k; hit(r); hit(r + 0.1f); stun = t > r && t < 2.97f;
          foreach (float beat in new[] { 2.52f, 2.74f }) { hit(beat); var d = GbHeartAt - new V2(p.x, p.y); p.x += d.X * 0.2f * RoOut(t, beat, beat + 0.16f); p.y += d.Y * 0.2f * RoOut(t, beat, beat + 0.16f); }
          hit(2.97f); p = GbFly(p, from(GbHeartAt) * 74f, t, 2.97f, 62f, 0.62f); break; }
        case "jaws": if (k < 3) {
          V2 c = GbJawAt; hit(0.8f); stun = t > 0.9f && t < 1.9f; float pull = 0.42f * RoS(t, 0.9f, 1.28f); p.x = Mathf.Lerp(s.X, c.X, pull); p.y = Mathf.Lerp(s.Y, c.Y, pull); hit(1.31f); hit(1.62f); if (t > 1.0f && t < 1.84f) p.x += 1.4f * Mathf.Sin(t * 50f + k * 2f);
          hit(1.84f); p = GbFly(p, from(c) * 66f, t, 1.84f, 52f, 0.55f); } break;
        case "drum": {
          for (int i = 0; i < 6; i++) if ((GbDrumAt(i) - s).Length < 58f) { hit(GbDrumLand(i)); p = GbFly(p, V2.Zero, t, GbDrumLand(i), 10f, 0.2f); }
          for (int i = 0; i < 3; i++) if (i == (k == 0 ? 0 : k == 1 ? 1 : 2)) { float up = 2.25f + 0.15f * i; hit(up); p = GbFly(p, new V2(k == 3 ? 34f : 14f, s.Y * 0.3f), t, up, 62f, 0.62f); } break; }
        case "hand": if (k < 3) {
          hit(0.53f); Vector3 up = GbFly(p, V2.Zero, t, 0.53f, 100f, 0.7f); float held = RoS(t, 0.7f, 0.86f); Vector3 w, d, n; GbHandPose(t, out w, out d, out n); Vector3 side = Vector3.Cross(d, n).normalized, grip = w + d * 58f + n * 26f + side * ((k - 1) * 19f) + d * (k == 1 ? 8f : 0f);
          p = Vector3.Lerp(up, grip - new Vector3(0f, 0f, 14f), held); hit(0.88f); hit(1.18f); stun = t > 0.6f && t < 2.2f; p.z = Mathf.Max(0f, p.z);
          if (t >= 1.44f) { Vector3 w1, d1, n1; GbHandPose(1.44f, out w1, out d1, out n1); Vector3 side1 = Vector3.Cross(d1, n1).normalized; p = w1 + d1 * 30f + side1 * ((k - 1) * 30f); p.z = 0f; var q = new V2(p.x, p.y) - GbSlamAt; p = GbFly(p, (q.Length < 1f ? new V2(1f, 0f) : q.Normalized()) * 44f, t, 1.6f, 14f, 0.4f); } hit(1.44f); }
          else { hit(1.44f); p = GbFly(p, from(GbSlamAt) * 46f, t, 1.44f, 54f, 0.6f); } break;
        case "leap": { V2 c = GbStomp; float pull = 0.3f * RoS(t, 0.98f, 1.18f); hit(0.95f); stun = t > 0.95f && t < 1.21f; p.x = Mathf.Lerp(s.X, c.X, pull); p.y = Mathf.Lerp(s.Y, c.Y, pull); hit(1.21f); p = GbFly(p, from(c) * 62f, t, 1.21f, 60f, 0.6f); break; }
        case "roll": { float on = GbRollMeets(k); if (k < 3 && t > on) { hit(on); float R = GbRollR(Mathf.Min(t, 1.56f)), x = GbRollX(Mathf.Min(t, 1.56f)), a = (GbRollTurn(Mathf.Min(t, 1.56f)) - GbRollTurn(on)) - 0.2f + k * 0.2f, side = (k - 1) * 0.55f; float rr = R * 1.02f;
            p = new Vector3(x + Mathf.Cos(a) * rr * Mathf.Cos(side), Mathf.Sin(side) * rr * 1.2f, Mathf.Max(0f, R - 15f - Mathf.Sin(a) * rr)); stun = t < 1.56f; if (t > 1.56f) { Vector3 q = p; var d = new V2(Mathf.Cos(k * 2.1f + 0.4f), Mathf.Sin(k * 2.1f + 0.4f)); q.z *= 1f - RoS(t, 1.56f, 1.9f); p = GbFly(q, d * 74f, t, 1.56f, 50f, 0.62f); } }
          hit(1.56f); if (k >= 3) p = GbFly(p, from(new V2(GbRollX(1.56f), 0f)) * 50f, t, 1.56f, 48f, 0.58f); break; }
      }
      flash = fl < 0.1f; return p;
    }
    /// The pools on the floor now: x, y, radius, age, how long they last.
    public static List<float[]> GbPools(float t) {
      var all = new List<float[]>(); Action<V2, float, float, float> add = (c, r, t0, over) => { if (t >= t0 && t < over) all.Add(new[] { c.X, c.Y, r, t - t0, over - t0 }); };
      switch (gbLook) {
        case "shells": add(GbGlobAt, 74f * (1f - 0.55f * RoS(t, 2.5f, 2.95f)), 0.63f, 3.0f); add(GbHeartAt, 104f, 2.98f, 9f); break;
        case "jaws": add(GbJawAt, 86f, 0.8f, 9f); break;
        case "drum": for (int i = 0; i < 6; i++) add(GbDrumAt(i), 50f, GbDrumLand(i), 9f); break;
        case "hand": add(GbHandFrom, 54f, 0.42f, 2.6f); add(GbSlamAt, 96f, 1.46f, 9f); break;
        case "leap": add(V2.Zero, 46f, 0.34f, 9f); add(GbStomp, 64f, 0.95f, 1.24f); add(GbStomp, 104f, 1.22f, 9f); break;
        case "roll": add(new V2(GbRollX(1.56f), 0f), 100f, 1.58f, 9f); break;
      }
      return all;
    }

    // ---- pieces
    /// A solid thing at `at`, built round its own place (x ahead, y toward the camera, z up); below the floor is cut off.
    bool GbModel(int id, Vector3 at, float tall, Action build, float size = 1f, float alpha = 1f, Rgba? edge = null) {
      V2 o = RoXY(at); if (size < 0.03f || !PvModelBegin(o)) return false; MsBegin(o, 0f, size, edge ?? GbEdge, tall); m3Rise = at.z; mAlpha = alpha; msGloss = 0.75f; build(); MsWhole(); MsEnd(930000 + id, 0f, 0); m3Bias = 0f; m3Rise = 0f; mAlpha = 1f; PvModelEnd(); PvFloor(); return true;
    }
    static Vector3 GbBall(int i, int n) { float z = 1f - 2f * (i + 0.5f) / n, r = Mathf.Sqrt(1f - z * z), a = i * 2.39996f; return new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, z); }
    void GbEgg(Vector3 c, float r, Rgba col, float flat = 1f) => MsBlob(c, Vector3.right, Vector3.up, Vector3.forward, r, r, r * flat, col);
    /// A lump of gore round the model's own place, r across, turned over by `turn`; bones stick out of it if it has any.
    void GbLump(float r, float turn, float t, int bones, int seed) {
      MsPart(Vector3.zero, turn, 0f); GbEgg(Vector3.zero, r * 0.9f, GbFlesh); int n = r > 20f ? 34 : 15; float fat = r > 20f ? 0.27f : 0.38f;
      for (int i = 0; i < n; i++) { Vector3 d = GbBall(i, n); float w = 1f + 0.09f * Mathf.Sin(t * 11f + i * 1.9f + seed), q = fat * (0.75f + 0.75f * RoH(i + seed)); m3Bias = 1f; Vector3 x = Vector3.Cross(d, Mathf.Abs(d.z) > 0.9f ? Vector3.right : Vector3.forward).normalized, y = Vector3.Cross(d, x), x1 = (x * Mathf.Cos(i) + y * Mathf.Sin(i)); MsBlob(d * (r * (0.94f - q * 0.5f) * w), x1, Vector3.Cross(d, x1), d, r * q * 1.5f, r * q * 0.8f, r * q * 0.8f, i % 5 == 0 ? GbWet : i % 5 == 1 ? GbMeat : i % 5 == 2 ? GbFlesh : i % 5 == 3 ? GbGum : GbDeep.Mix(GbWet, 0.5f)); }
      for (int i = 0; i < (r > 20f ? 7 : 3); i++) { Vector3 a = GbBall(i * 3 + 1, 22), b = Vector3.Cross(a, GbBall(i * 5 + 2, 37)).normalized; int q = i; m3Bias = 2f; GbTube(u => (a * Mathf.Cos(u * 2.2f) + b * Mathf.Sin(u * 2.2f)) * (r * (1.0f + 0.03f * Mathf.Sin(u * 15f + q))), u => r * 0.05f * (0.3f + Mathf.Sin(MathX.Pi * u)), i % 2 == 0 ? GbMeat.Mix(GbFoam, 0.25f) : GbGum, 9, 6); }
      for (int i = 0; i < bones; i++) { Vector3 d = GbBall(i, bones), side = Vector3.Cross(d, Mathf.Abs(d.z) > 0.9f ? Vector3.right : Vector3.forward).normalized; if (i % 2 == 1) side = Vector3.Cross(d, side); float far = 1.35f + 0.4f * RoH(i + seed + 2); m3Bias = 3f; GbRib(d * (r * 0.6f), d * (r * far) - side * (r * 0.16f), d * (r * far) + side * (r * 0.42f), r * 0.13f, i % 3 == 0 ? GbBoneOld : GbBone); }
      m3Bias = 0f; MsWhole();
    }
    /// A heart (the Blood Heart's model), s its size, squeezed by sq, its point at `at`.
    void GbHeart(int id, Vector3 at, float s, float sq, float tilt = 0f) {
      if (!MsThingBegin(FormThings + 870000 + id, RoXY(at), 1.2f, s, GbEdge, 34f, 0, 1f, 0f, at.z)) return; if (BmAb("BloodHeart")) BmHeart(Game.HbBlood, sq, gbT); MsThingEnd();
    }
    /// One smooth skin along a way (0-1), `rad` its half width there, closed at both ends.
    void GbTube(Func<float, Vector3> way, Func<float, float> rad, Rgba col, int rings = 9, int sides = 8) {
      int n = MsN(sides), k = 0; Vector3 was = (way(0.02f) - way(0f)).normalized, u = Vector3.Cross(was, Mathf.Abs(was.z) > 0.9f ? Vector3.right : Vector3.forward).normalized; MsRing(ref k, n, way(0f) - was * (rad(0f) * 0.6f), u, Vector3.Cross(was, u), 0.01f, -was, 1f);
      for (int i = 0; i < rings; i++) { float q = i / (rings - 1f); Vector3 ax = (way(Mathf.Min(1f, q + 0.02f)) - way(Mathf.Max(0f, q - 0.02f))).normalized; u = (u - ax * Vector3.Dot(u, ax)).normalized; MsRing(ref k, n, way(q), u, Vector3.Cross(ax, u), Mathf.Max(0.02f, rad(q)), ax, 0f); }
      MsSkin(k, n, col, way(0.5f));
    }
    /// A curved bone from a by m to b, w thick at its foot, a point at its end.
    void GbRib(Vector3 a, Vector3 m, Vector3 b, float w, Rgba col, int n = 6) => GbTube(u => a * ((1f - u) * (1f - u)) + m * (2f * u * (1f - u)) + b * (u * u), u => w * Mathf.Pow(1f - u, 0.62f), col, n + 3);
    /// Drops thrown out of `at` at t0: up and out, falling, each leaving a stain where it lands.
    void GbSpray(Vector3 at, float out0, float up, float age, int n, int seed, V2 way, float size = 1f, float life = 99f) {
      if (age < 0f || age > 2.2f) return; const float g = 520f;
      for (int i = 0; i < n; i++) {
        float a = RoH(i + seed) * MathX.Tau, sp = out0 * (0.25f + 0.85f * RoH(i + seed + 31)), vz = up * (0.35f + 0.75f * RoH(i + seed + 57)), s = size * (1.6f + 3f * RoH(i + seed + 83)); V2 d = V2.FromAngle(a) * sp + way * (0.5f + 0.7f * RoH(i + seed + 11));
        float land = (vz + Mathf.Sqrt(vz * vz + 2f * g * Mathf.Max(0f, at.z))) / g; if (age < land) { Vector3 v = new Vector3(d.X, d.Y, vz - g * age), p = at + new Vector3(d.X, d.Y, vz - 0.5f * g * age) * age; Vector3 tail = v * 0.034f; if (tail.magnitude > s * 4f) tail = tail.normalized * (s * 4f); EfStick(p, p - tail, s * 1.7f, s * 0.4f, GbWet, GbDeep); if (s > 1.9f) EfBall(RoXY(p), p.z, s * 0.95f, GbWet, 7); EfStick(p + GbV(-0.3f * s, 0f, 0.5f * s), p + GbV(-0.3f * s, 0f, 0.5f * s) - tail * 0.3f, s * 0.55f, 0.3f, GbFoam, GbFoam); }
        else { float k = age - land; V2 f = RoXY(at) + d * land; if (k < 0.14f) { float u = k / 0.14f; for (int j = -1; j <= 1; j += 2) EfStick(Ro(f, 1f), Ro(f + new V2(j * 5f * s * 0.5f * u, 0f), 4f * s * u * (1.6f - u)), s * 0.8f * (1f - u), 0.3f, GbWet, GbWet); } GbStains.Add(new Vector4(f.X, f.Y, s * 1.5f, Mathf.Clamp01(1.6f - k * 0.9f))); }
      }
    }
    static readonly List<Vector4> GbStains = new List<Vector4>();
    /// What the drops left, all at once, on the floor.
    void GbFloor() {
      if (GbStains.Count == 0) return; EfBegin(gbHome + new V2(160f, 0f)); EfDown(); foreach (var q in GbStains) { float a = Mathf.Min(1f, q.w); Ellipse(new V2(q.x, q.y), q.z * 1.25f, q.z * 0.95f, q.x, GbDeep.Mix(GbWet, 0.35f * a).WithAlpha(0.85f * a), 10); Circle(new V2(q.x + q.z * 1.6f * Mathf.Cos(q.x * 3f), q.y + q.z * 1.3f * Mathf.Sin(q.x * 3f)), q.z * 0.35f, GbDeep.Mix(GbWet, 0.35f).WithAlpha(0.8f * a), 6); } EfUp(); EfEnd(); GbStains.Clear();
    }
    void GbMist(Vector3 at, float r, float age, int n, int seed, float life = 0.6f) { if (age < 0f || age > life) return; float k = age / life; for (int i = 0; i < n; i++) { V2 d = V2.FromAngle(RoH(i + seed) * MathX.Tau); float far = r * (0.3f + 0.75f * RoH(i + seed + 20)) * RoOut(k, 0f, 1f); EfPuff(new V2(at.x + d.X * far, at.y + d.Y * far), at.z + 4f + 30f * RoH(i + seed + 40) * k, r * (0.2f + 0.26f * k), new Rgba(0.66f, 0.05f, 0.1f, 0.34f * (1f - k))); } }
    /// A crown of blood standing up off the floor: a torn sheet, its points, the drops off them; streaks out over the floor.
    void GbCrown(V2 c, float R, float age, int seed, float high = 1f) {
      if (age < 0f || age > 2.2f) return; V2 at = gbHome + c; float k = RoL(age, 0f, 0.46f), e = RoOut(age, 0f, 0.3f), f = 1f - RoL(age, 0.5f, 1.9f);
      EfBegin(at); EfDown(); for (int i = 0; i < 26; i++) { V2 d = V2.FromAngle((i + 0.7f * RoH(i + seed)) * MathX.Tau / 26f), w = d.Orthogonal(); float r0 = R * 0.3f, r1 = R * (0.62f + 0.62f * RoH(i + seed + 9)) * e, wide = R * (0.035f + 0.05f * RoH(i + seed + 19)); if (r1 > r0) { var col = GbDeep.Mix(GbWet, 0.5f).WithAlpha(0.9f * f); Quad(at + d * r0 + w * wide, at + d * r1 + w * (wide * 0.5f), at + d * r1 - w * (wide * 0.5f), at + d * r0 - w * wide, col); Circle(at + d * r1, wide * 1.3f, col, 8); } }
      if (k < 1f) { FanGradient(at, R * (0.5f + 0.6f * e), GbFoam.WithAlpha(0.6f * (1f - k)), GbWet.WithAlpha(0f), 40); Arc(at, R * 1.15f * e, 4f * (1f - k) + 0.5f, GbFoam.WithAlpha(0.6f * (1f - k)), 56); } EfUp();
      if (k < 1f) {
        // a torn sheet, its folds dark and its lips wet, each tip pulled out into a strand that lets its drop go
        const int n = 54; float rise = Mathf.Sin(MathX.Pi * Mathf.Pow(k, 0.55f)), r = R * (0.3f + 0.4f * e), thin = 1f - RoL(k, 0.6f, 1f);
        Func<int, float> tall = j => { float a = j * MathX.Tau / n, tear = 0.5f + 0.5f * Mathf.Cos(a * 11f + seed + 1.3f * Mathf.Sin(a * 2f + seed)); return R * 0.5f * high * rise * (0.26f + 0.92f * tear * tear * tear * (0.65f + 0.5f * RoH(j / 6 + seed))) * (0.8f - 0.3f * Mathf.Sin(a)); };
        for (int i = 0; i < n; i++) {
          int j = (i + 1) % n; V2 d0 = V2.FromAngle(i * MathX.Tau / n), d1 = V2.FromAngle(j * MathX.Tau / n); float h0 = tall(i), h1 = tall(j), l0 = 0.25f + 0.5f * k; Vector3 f0 = Ro(at + d0 * r, 0.5f), f1 = Ro(at + d1 * r, 0.5f), m0 = Ro(at + d0 * (r + h0 * l0 * 0.35f), h0 * 0.55f), m1 = Ro(at + d1 * (r + h1 * l0 * 0.35f), h1 * 0.55f), t0 = Ro(at + d0 * (r + h0 * l0 * 1.1f), h0), t1 = Ro(at + d1 * (r + h1 * l0 * 1.1f), h1);
          float al = 0.97f * (1f - RoL(k, 0.8f, 1f)); EfSliceAt(RoXY((f0 + f1) * 0.5f)); Func<int, float, Color> ink = (q, up) => { float fold = 0.5f + 0.5f * Mathf.Sin(q * MathX.Tau * 15f / n + seed); return EfInk(GbDeep.Mix(GbWet, Mathf.Clamp01(0.12f + 0.55f * up + 0.35f * fold)).Mix(GbFoam, up > 0.9f ? 0.25f * fold : 0f).WithAlpha(al)); };
          EfQuadCam(EfCam(f0), EfCam(f1), EfCam(m1), EfCam(m0), ink(i, 0f), ink(j, 0f), ink(j, 0.5f), ink(i, 0.5f)); EfQuadCam(EfCam(m0), EfCam(m1), EfCam(t1), EfCam(t0), ink(i, 0.5f), ink(j, 0.5f), ink(j, 1f), ink(i, 1f));
          int w = (i + n - 1) % n; if (h0 >= tall(w) && h0 > h1 && h0 > R * 0.12f) { Vector3 o = new Vector3(d0.X, d0.Y, 1.5f - 1.6f * k).normalized, tip = t0 + o * (h0 * (0.25f + 0.5f * k)); EfStick(t0 - o * (h0 * 0.28f), t0 + o * (h0 * 0.1f), R * 0.1f * thin, R * 0.05f * thin, GbWet.WithAlpha(al), GbWet.WithAlpha(al)); EfStick(t0, tip, R * 0.055f * thin, R * 0.018f, GbWet.WithAlpha(al), GbWet.WithAlpha(al)); tip += o * (h0 * 0.35f * k); EfStick(tip, tip + o * (R * 0.06f), R * 0.06f, R * 0.02f, GbWet, GbWet); EfStick(t0 - o * (h0 * 0.2f) + GbV(-1f, 0f, 0.6f), t0 + GbV(-1f, 0f, 0.6f), R * 0.016f, 0.3f, GbFoam.WithAlpha(0.8f * al), GbFoam.WithAlpha(0.5f * al)); }
        }
      }
      EfEnd(); GbMist(Ro(at, 4f), R, age, 12, seed + 300, 0.7f); GbSpray(Ro(at, 6f), R * 2.1f, 250f * Mathf.Sqrt(high), age, 34, seed + 100, V2.Zero, Mathf.Clamp(R / 80f, 0.7f, 1.25f));
    }
    /// The mortar going off: a cone of blood and a ring out of its mouth.
    void GbFire(int i, float t0, V2 way, float tilt, float size = 1f) {
      float age = gbT - t0; if (age < 0f || age > 1.6f) return; Vector3 m = GbMouth(i, t0), d = new Vector3(way.X * Mathf.Cos(tilt), way.Y * Mathf.Cos(tilt), Mathf.Sin(tilt)); float k = age / 0.2f;
      if (k < 1f) { EfPuff(RoXY(m + d * 6f), m.z + d.z * 6f, 17f * size * (1f - 0.5f * k), GbFoam.WithAlpha(0.85f * (1f - k))); for (int j = 0; j < 11; j++) { Vector3 q = (d + new Vector3(EfNoise(j * 3 + i), EfNoise(j * 5 + i), EfNoise(j * 7 + i)) * 0.42f).normalized; float a = 4f + 34f * RoOut(k, 0f, 1f) * size * (0.5f + 0.7f * RoH(j + i)); EfStick(m + q * (a * 0.25f), m + q * a, 7f * size * (1f - k), 0.6f, GbWet, GbWet.Mix(GbFoam, 0.4f)); } RoHoop(m + d * (8f + 16f * k), (7f + 20f * RoOut(k, 0f, 1f)) * size, way.Angle + MathX.Pi / 2f, MathX.Pi / 2f - tilt * 0.6f, 3.4f * (1f - k) + 0.3f, GbFoam.WithAlpha(0.9f * (1f - k)), 22); }
      GbMist(m, 24f * size, age, 7, i * 17, 0.5f); GbSpray(m, 46f * size, 110f, age, 14, 700 + i * 40, way * (150f * size * Mathf.Cos(tilt)), 0.62f);
    }
    /// A shell on its way from the mouth to `to`: where it is, its shadow and the drops it trails. False before it's fired and after it's down.
    bool GbShell(int i, V2 to, float t0, float t1, float apex, float z1, out Vector3 at, float r = 12f) {
      float u = RoL(gbT, t0, t1); Vector3 m = GbMouth(i, t0); V2 end = gbHome + to; Func<float, Vector3> way = q => { V2 f = V2.Lerp(RoXY(m), end, q); return new Vector3(f.X, f.Y, Mathf.Lerp(m.z, z1, q) + 4f * apex * q * (1f - q)); }; at = way(u); if (gbT < t0) return false; float over = t1 - t0;
      for (int j = 0; j < 16; j++) { float b = t0 + (j + 0.5f) / 16f * over; float age = gbT - b; if (age < 0f || age > 0.9f) continue; GbSpray(way((b - t0) / over), 22f, 26f, age, 2, 2000 + i * 90 + j * 5, (end - RoXY(m)) * (0.25f / over), 0.6f); }
      if (gbT >= t1) return false; V2 g = RoXY(at); float hi = Mathf.Clamp01(at.z / 150f); EfBegin(g); EfDown(); Ellipse(g, r * (1.25f - 0.4f * hi), r * (0.95f - 0.3f * hi), 0f, new Rgba(0f, 0f, 0f, 0.5f - 0.25f * hi), 16); EfUp(); EfEnd();
      for (int j = 6; j > 0; j--) { float q = u - j * 0.028f / over * 0.5f; if (q <= 0f) continue; Vector3 a = way(q), b = way(Mathf.Min(u, q + 0.016f / over)); EfStick(a, b, r * 1.5f * (1f - j / 7.5f), r * 1.7f * (1f - (j - 1) / 7.5f), GbDeep.Mix(GbWet, 0.5f).WithAlpha(0.5f), GbWet.WithAlpha(0.6f)); } return true;
    }
    /// The ring where it will land.
    void GbMark(V2 c, float R, float k) { if (k <= 0f) return; V2 at = gbHome + c; EfBegin(at); EfDown(); for (int i = 0; i < 40; i += 2) { float a0 = i * MathX.Tau / 40f + gbT * 0.5f, a1 = (i + 1.2f) * MathX.Tau / 40f + gbT * 0.5f; Line(at + V2.FromAngle(a0) * R, at + V2.FromAngle(a1) * R, 2.4f, GbEdge.WithAlpha(0.75f * k)); } FanGradient(at, R, GbWet.WithAlpha(0.03f * k), GbWet.WithAlpha(0.2f * k), 36); EfUp(); EfEnd(); }
    /// A rope of blood between two places, sagging or arched by `arch`, with a pulse running along it.
    void GbRope(Vector3 a, Vector3 b, float w, float arch, float al, int seed, float run = 2.4f) { Vector3 q = a; const int n = 12; for (int i = 1; i <= n; i++) { float u = i / (float)n; Vector3 p = Vector3.Lerp(a, b, u) + GbV(0f, 2.4f * Mathf.Sin(gbT * 13f + u * 8f + seed), arch * 4f * u * (1f - u) + 1.6f * Mathf.Sin(gbT * 17f + u * 11f + seed)); float fat = w * (1f + 0.55f * Mathf.Max(0f, Mathf.Sin(u * 12f - gbT * run * 6f + seed))); EfStick(q, p, fat * 1.5f, fat * 1.5f, GbDeep.WithAlpha(al), GbDeep.WithAlpha(al)); EfStick(q, p, fat, fat, GbWet.WithAlpha(al), GbWet.WithAlpha(al)); EfStick(q + GbV(0f, 0f, fat * 0.25f), p + GbV(0f, 0f, fat * 0.25f), fat * 0.25f, fat * 0.25f, GbFoam.WithAlpha(0.8f * al), GbFoam.WithAlpha(0.8f * al)); q = p; } }
    /// A spout of blood out of the floor, h high: strands thrown up and out, each bending over to a torn point that lets its drops go.
    void GbSpout(int id, V2 c, float R, float h, int seed) {
      if (h < 3f) return; float t = gbT; const int n = 13; Func<int, float, Vector3> way = (j, u) => { float a = j * 2.39996f + seed, far = R * (0.16f + 0.34f * RoH(j + seed)), hi = h * (0.5f + 0.55f * RoH(j + seed + 7)) * (j < 4 ? 1.12f : 0.84f), fling = R * (j < 4 ? 0.5f : 1.15f) * (0.6f + 0.7f * RoH(j + seed + 3)), tw = a + 0.9f * u + 0.16f * Mathf.Sin(u * 7f - t * 21f + j); float r = far * (1f - 0.4f * u) + fling * u * u; return GbV(Mathf.Cos(tw) * r, Mathf.Sin(tw) * r, hi * (1.5f * u - 0.5f * u * u * u) - 4f); };
      GbModel(id, Gb(c.X, c.Y, 0.4f), Mathf.Max(40f, h), () => { for (int j = 0; j < n; j++) { int q = j; float w = R * (j < 4 ? 0.25f : 0.17f); GbTube(u => way(q, u), u => w * Mathf.Pow(1f - u, 0.75f) * (1f + 0.22f * Mathf.Sin(u * 17f - t * 30f + q)), j % 3 == 0 ? GbWet : j % 3 == 1 ? GbDeep.Mix(GbWet, 0.55f) : GbMeat, 11, 8); } });
      for (int j = 0; j < n; j++) for (int i = 0; i < 3; i++) { Vector3 v = way(j, 1f), o = (v - way(j, 0.9f)).normalized; float ph = MathX.Fmod(t * 5f + RoH(j + i * 9), 1f); Vector3 p = v + o * (4f + 26f * (ph + i) / 3f) - GbV(0f, 0f, 9f * ph * ph); p = new Vector3(gbHome.X + c.X + p.x, gbHome.Y + c.Y + p.y, Mathf.Max(1f, p.z)); EfBall(RoXY(p), p.z, (2.7f - 0.6f * i) * (1f - 0.4f * ph), GbWet, 8); }
    }

    // ---- Fire: Three Shells
    static readonly V2 GbGlobAt = new V2(182f, 2f), GbBoneAt = new V2(212f, 0f), GbHeartAt = new V2(210f, 2f);
    void GbShells(float t) {
      Vector3 at; GbMark(GbGlobAt, 74f, RoL(t, 0.1f, 0.2f) * (1f - RoL(t, 0.55f, 0.63f))); GbFire(0, 0.28f, new V2(1f, 0f), 0.75f); if (GbShell(0, GbGlobAt, 0.28f, 0.63f, 58f, 6f, out at, 14f)) GbModel(1, at, 34f, () => GbLump(14f, t * 9f, t, 0, 0)); GbCrown(GbGlobAt, 76f, t - 0.63f, 10);
      // the second: a rib of his own, lobbed high; it bursts over them and comes down as spikes
      if (t > 0.6f && t < 0.86f) { Vector3 h = GbHandAt(-1, 2f); GbModel(2, h, 30f, () => { for (int i = 0; i < 3; i++) { m3Bias = i; GbRib(GbV(0f, -5f + 4f * i, -7f), GbV(9f, -6f + 5f * i, 4f), GbV(2f, -6f + 6f * i, 17f), 2.1f, GbBone); } }, 1f, 1f, GbBone); GbSpray(h, 30f, 70f, t - 0.64f, 14, 4000, new V2(20f, -20f), 0.6f); }
      GbMark(GbBoneAt, 82f, RoL(t, 0.86f, 0.95f) * (1f - RoL(t, 1.34f, 1.42f))); GbFire(1, 0.98f, new V2(1f, 0f), 1.15f); if (GbShell(1, GbBoneAt, 0.98f, 1.24f, 30f, 104f, out at, 13f)) GbModel(3, at, 40f, () => GbLump(12f, t * 12f, t, 11, 3), 1f, 1f, GbBone);
      float pop = t - 1.24f; if (pop >= 0f) { Vector3 m = Gb(GbBoneAt.X, GbBoneAt.Y, 104f); if (pop < 0.3f) { float k = pop / 0.3f; EfPuff(RoXY(m), m.z, 44f * (1f - k), GbFoam.WithAlpha(0.9f * (1f - k))); for (int i = 0; i < 22 && k < 0.7f; i++) { Vector3 d = GbBall(i, 22); float far = 14f + 62f * RoOut(k, 0f, 1f) * (0.6f + 0.6f * RoH(i)); EfStick(m + d * far, m + d * (far * (0.35f + 0.6f * k)), 8f * (1f - k), 1f, GbWet, GbDeep); EfBall(RoXY(m + d * far), (m + d * far).z, 4.2f * (1f - k), GbWet, 7); } } GbMist(m, 50f, pop, 12, 4100); GbSpray(m, 130f, 60f, pop, 26, 4200, V2.Zero, 0.9f); }
      for (int i = 0; i < 13 && t < 3.02f; i++) { V2 f = GbSpikeAt(i); float t0 = 1.25f + 0.012f * i, t1 = 1.4f + 0.014f * i, u = RoL(t, t0, t1); if (t < t0) break; Vector3 a = Gb(GbBoneAt.X + f.X * 0.2f, GbBoneAt.Y + f.Y * 0.2f, 104f), b = Gb(GbBoneAt.X + f.X, GbBoneAt.Y + f.Y, 0f); b.z = 0f; Vector3 p = Vector3.Lerp(a, b, u * u), lean = (a - b).normalized; float drawn = RoS(t, 2.5f, 2.95f), shiver = t > t1 ? 2.4f * Mathf.Exp(-(t - t1) * 9f) * Mathf.Sin(t * 70f) : 0f; int q = i; p.z -= 6f + 22f * drawn;
        GbModel(10 + i, p, 60f, () => { Vector3 top = lean * 50f + GbV(shiver, 0f, 0f), x = Vector3.Cross(lean, Vector3.up).normalized; MsSpike(lean * 15f, GbV(0f, 0f, 0f), 3.9f, GbBone, 8); MsLimb(lean * 14f, top, 3.9f, 3.1f, GbBone, 9); m3Bias = 1f; GbEgg(top + x * 2.8f, 4.3f, GbBone); GbEgg(top - x * 2.8f, 4.3f, GbBone); MsLimb(lean * 22f, lean * 26f, 4.4f, 4.3f, GbWet, 9); MsLimb(lean * 39f, lean * 41f, 3.8f, 3.7f, GbBoneOld, 9); }, 1f, 1f, GbBone);
        if (u < 1f) { EfStick(p + lean * 46f, p + lean * 92f, 5f, 0.4f, GbWet.WithAlpha(0.7f), GbWet.WithAlpha(0f)); } GbSpray(b, 62f, 130f, t - t1, 7, 4300 + i * 9, V2.Zero, 0.7f); GbDust(b, 18f, t - t1); }
      // the third: his own heart
      if (t > 1.42f && t < 1.74f) { Vector3 h = GbHandAt(-1, 3f); GbHeart(1, h - GbV(0f, 0f, 2f), 0.8f, GbBeat(t, 1.5f) + GbBeat(t, 1.64f)); GbSpray(h, 40f, 90f, t - 1.44f, 20, 4500, new V2(20f, -16f), 0.7f); for (int i = 0; i < 3; i++) GbRope(GbHandAt(-1, 0f), Gb(4f, -2f + 3f * i, 27f), 1.5f, -3f, 1f - RoL(t, 1.6f, 1.72f), i * 3); }
      GbMark(GbHeartAt, 108f, RoL(t, 1.78f, 1.9f) * (1f - RoL(t, 2.9f, 2.97f))); GbFire(2, 2.0f, new V2(1f, 0f), 0.7f, 1.4f); if (GbShell(2, GbHeartAt, 2.0f, 2.34f, 60f, 4f, out at, 15f)) GbHeart(2, at, 1.25f, GbBeat(t, 2.1f) + GbBeat(t, 2.24f));
      GbCrown(GbHeartAt, 46f, t - 2.34f, 50, 0.8f);
      if (t > 2.34f && t < 2.97f) { float b = GbBeat(t, 2.52f) + GbBeat(t, 2.74f), full = RoS(t, 2.5f, 2.95f), sq = Mathf.Max(0f, 1f - (t - 2.34f) / 0.12f); GbHeart(3, Gb(GbHeartAt.X, GbHeartAt.Y, 1f), (1.9f + 0.9f * full) * (1f + 0.16f * b) + 0.03f * full * Mathf.Sin(t * 90f), b + sq);
        for (int i = 0; i < 13; i += 2) { V2 f = GbSpikeAt(i); GbRope(Gb(GbBoneAt.X + f.X, GbBoneAt.Y + f.Y, 5f), Gb(GbHeartAt.X, GbHeartAt.Y, 20f + 10f * full), 2.4f + 1.6f * full, 10f, RoL(t, 2.44f, 2.56f), i); } foreach (float h in new[] { 2.52f, 2.74f }) GbPulse(GbHeartAt, 112f, t - h); }
      if (t >= 2.97f) { GbCrown(GbHeartAt, 118f, t - 2.97f, 70, 1.5f); GbSpout(40, GbHeartAt, 34f, 108f * GbUp(t - 2.97f, 0.1f, 0.14f, 0.3f), 5); }
    }
    static V2 GbSpikeAt(int i) { float a = i * 2.39996f, r = 12f + 62f * Mathf.Sqrt((i + 0.5f) / 13f); return new V2(Mathf.Cos(a) * r, Mathf.Sin(a) * r * 0.9f); }
    static float GbBeat(float t, float at) { float u = t - at; return u < 0f || u > 0.3f ? 0f : Mathf.Sin(MathX.Pi * Mathf.Min(1f, u / 0.22f)) * (1f - u / 0.3f); }
    static float GbUp(float age, float rise, float hold, float fall) => age < 0f ? 0f : age < rise ? RoOut(age, 0f, rise) : 1f - RoS(age, rise + hold, rise + hold + fall);
    void GbDust(Vector3 at, float r, float age) { if (age < 0f || age > 0.35f) return; float k = age / 0.35f; for (int i = 0; i < 5; i++) { V2 d = V2.FromAngle(i * 1.257f + at.x); EfPuff(RoXY(at) + d * (r * RoOut(k, 0f, 1f)), 4f + 5f * k, r * (0.3f + 0.2f * k), new Rgba(0.6f, 0.42f, 0.38f, 0.4f * (1f - k))); } }
    /// A ring drawn in to c.
    void GbPulse(V2 c, float R, float age) {
      if (age < 0f || age > 0.3f) return; float k = age / 0.3f, r = R * (1f - 0.8f * k); V2 at = gbHome + c; EfWave(at, r + 4f, 15f * Mathf.Sin(MathX.Pi * k) + 1.5f, GbDeep.Mix(GbWet, 0.75f).WithAlpha(0.8f * (1f - k * 0.5f)), 48, 0f, MathX.Tau, -0.5f);
      EfBegin(at); EfDown(); for (int i = 0; i < 30; i++) { V2 d = V2.FromAngle((i + 0.6f * RoH(i)) * MathX.Tau / 30f); float a = r * (0.9f + 0.3f * RoH(i + 40)), b = a + R * (0.14f + 0.3f * RoH(i + 80)) * (1f - k); Line(at + d * a, at + d * b, 2f + 2.6f * RoH(i + 20), GbWet.Mix(GbFoam, 0.3f).WithAlpha(0.85f * (1f - k))); } EfUp(); EfEnd();
    }

    // ---- Fire: Jaws
    static readonly V2 GbJawAt = new V2(206f, -2f);
    void GbJaws(float t) {
      Vector3 at; GbMark(GbJawAt, 86f, RoL(t, 0.1f, 0.25f) * (1f - RoL(t, 0.72f, 0.8f))); if (t < 0.42f) GbSwell(RoL(t, 0.05f, 0.38f)); GbFire(0, 0.42f, new V2(1f, 0f), 0.75f, 1.2f); if (GbShell(0, GbJawAt, 0.42f, 0.8f, 74f, 6f, out at, 17f)) GbModel(1, at, 40f, () => GbLump(17f, t * 8f, t, 6, 1)); GbCrown(GbJawAt, 84f, t - 0.8f, 20);
      float up = RoOut(t, 0.92f, 1.12f) * (1f - RoS(t, 1.94f, 2.3f)); if (up > 0.02f) {
        float shut = t < 1.2f ? 0.2f + 0.12f * RoS(t, 1.0f, 1.2f) : t < 1.31f ? Mathf.Lerp(0.14f, 1f, Mathf.Pow(RoL(t, 1.22f, 1.31f), 1.6f)) : t < 1.62f ? 1f - 0.34f * Mathf.Sin(MathX.Pi * RoL(t, 1.42f, 1.62f)) : t < 1.78f ? 1f + 0.015f * Mathf.Sin(t * 95f) : Mathf.Lerp(1f, 0.12f, RoOut(t, 1.78f, 1.94f));
        for (int s = -1; s <= 1; s += 2) GbJaw(2 + (s + 1) / 2, s, shut, up);
        if (t < 1.24f) for (int i = 0; i < 5; i++) { float a = i * 1.257f + 0.4f; GbRope(Gb(GbJawAt.X + 62f * Mathf.Cos(a), GbJawAt.Y + 54f * Mathf.Sin(a), 2f), Gb(GbJawAt.X + 20f * Mathf.Cos(a + 0.6f), GbJawAt.Y + 18f * Mathf.Sin(a + 0.6f), 16f), 2.6f, 8f, RoL(t, 1.0f, 1.1f), i * 2); } }
      foreach (float b in new[] { 1.31f, 1.62f }) { float age = t - b; if (age < 0f) continue; Vector3 m = Gb(GbJawAt.X, GbJawAt.Y, 62f); if (age < 0.26f) { float k = age / 0.26f; EfPuff(RoXY(m), m.z, 30f * (1f - k), GbFoam.WithAlpha(0.8f * (1f - k))); for (int i = 0; i < 16; i++) { float a = i * MathX.Tau / 16f; Vector3 d = GbV(0.25f * Mathf.Cos(a), Mathf.Sin(a), 0.9f * Mathf.Cos(a)).normalized; float r = 50f; if (k < 0.75f) EfStick(m + d * (r * (0.6f + 0.5f * k)), m + d * (r + 46f * RoOut(k, 0f, 1f)), 7f * (1f - k), 1.5f * (1f - k), GbDeep.Mix(GbWet, 0.7f), GbWet); } } GbSpray(m, 120f, 150f, age, 34, 5000 + (int)(b * 100f), V2.Zero, 1f); GbPulse(GbJawAt, 120f, age); }
      if (t >= 1.84f) { GbCrown(GbJawAt, 80f, t - 1.84f, 60, 1.25f); GbSpout(8, GbJawAt, 28f, 86f * GbUp(t - 1.84f, 0.1f, 0.06f, 0.26f), 3);
        for (int i = 0; i < 9; i++) { float t0 = 1.9f + 0.028f * i, u = RoL(t, t0, t0 + 0.4f); if (u <= 0f || u >= 1f) continue; Vector3 a = Gb(GbJawAt.X - 20f, GbJawAt.Y + 16f * Mathf.Sin(i * 2f), 50f), b = Gb(8f, 0f, 26f); Func<float, Vector3> way = q => Vector3.Lerp(a, b, q * q) + GbV(0f, 20f * Mathf.Sin(i * 2.4f) * Mathf.Sin(MathX.Pi * q), 34f * Mathf.Sin(MathX.Pi * q)); Vector3 p = way(u); EfStick(p, way(Mathf.Max(0f, u - 0.1f)), 9f, 1f, GbWet, GbDeep); EfBall(RoXY(p), p.z, 5f, GbWet, 12); EfBall(RoXY(p) + new V2(-1f, 0f), p.z + 1.8f, 1.9f, GbFoam, 8); }
        float eat = t - 2.28f; if (eat > 0f && eat < 0.5f) { float k = eat / 0.5f; RoHoop(Gb(0f, 0f, 24f), 14f + 20f * RoOut(k, 0f, 1f), 0f, 0.15f, 3.4f * (1f - k), GbFoam.WithAlpha(1f - k), 28); } }
    }
    /// The mortar filling: blood winding in to its mouth, the lump in it swelling.
    void GbSwell(float k) { if (k <= 0f) return; Vector3 m = GbHandAt(1, 20f); float t = gbT; GbModel(90, m, 30f, () => GbLump(5f + 9f * k, t * 3f, t, 0, 7)); for (int i = 0; i < 12; i++) { float u = MathX.Fmod(t * 2.4f + RoH(i), 1f), a = i * 2.4f + u * 4f, r = 46f * (1f - u) * (1f - u) + 5f; Vector3 p = m + GbV(Mathf.Cos(a) * r, Mathf.Sin(a) * r, 0.6f * r * Mathf.Sin(a * 1.7f)), q = m + GbV(Mathf.Cos(a - 0.22f) * r * 1.25f, Mathf.Sin(a - 0.22f) * r * 1.25f, 0.75f * r * Mathf.Sin((a - 0.22f) * 1.7f)); p.z = Mathf.Max(1f, p.z); q.z = Mathf.Max(1f, q.z); EfStick(p, q, 3.4f * u + 0.6f, 0.4f, GbWet, GbDeep); } }
    /// One half of the mouth, s -1 the near side's or 1 the far side's of it along the arena: shut 0 flat on the floor, 1 upright against the other; up 0-1 how far it's out.
    void GbJaw(int id, int s, float shut, float up) {
      float phi = Mathf.Lerp(0.1f, 1.5f, shut), R = 76f * up, t = gbT; float cq = Mathf.Cos(0.5f), sq = Mathf.Sin(0.5f); Vector3 f = GbV(cq, sq, 0f), d = f * (s * Mathf.Cos(phi)) + GbV(0f, 0f, Mathf.Sin(phi)), y = GbV(-sq, cq, 0f), inw = f * (-s * Mathf.Sin(phi)) + GbV(0f, 0f, Mathf.Cos(phi)); float back = 10f * (1f - shut), cheek = (8f + 30f * shut) * up;
      GbModel(id, Gb(GbJawAt.X, GbJawAt.Y, 1f), 90f, () => {
        Func<float, float, Vector3> gum = (a, r) => { float q = R < 1f ? 1f : r / R; return f * (s * back) + d * (Mathf.Cos(a) * r) + y * (Mathf.Sin(a) * r * 0.9f) - inw * (cheek * (1f - q * q)); }; const int n = 14;
        for (int i = 0; i < n; i++) { float a0 = -1.5f + 3f * i / n, a1 = -1.5f + 3f * (i + 1) / n, w = 8.5f + 1.4f * Mathf.Sin(i * 2.1f + t * 9f); m3Bias = 1f; MsLimb(gum(a0, R), gum(a1, R), w * up, w * up, i % 2 == 0 ? GbMeat : GbMeat.Mix(GbFoam, 0.18f), 10); m3Bias = 0f; MsLimb(gum(a0, R * 0.82f) - inw * (6f * up), gum(a1, R * 0.82f) - inw * (6f * up), 11f * up, 11f * up, GbFlesh, 9); MsLimb(gum(a0, R * 0.56f) - inw * (9f * up), gum(a1, R * 0.56f) - inw * (9f * up), 13f * up, 13f * up, GbGum, 8); MsLimb(gum(a0, R * 0.3f) - inw * (8f * up), gum(a1, R * 0.3f) - inw * (8f * up), 12f * up, 12f * up, GbFlesh, 8); }
        for (int i = 0; i < 7; i++) { float a = -1.3f + 2.6f * i / 6f; m3Bias = 2f; Vector3 p0 = gum(a * 0.7f, R * 0.2f) - inw * 16f * up, p1 = gum(a, R * 0.6f) - inw * 20f * up, p2 = gum(a, R) - inw * 6f * up; MsLimb(p0, p1, 3.6f * up, 4.4f * up, GbMeat, 7); MsLimb(p1, p2, 4.4f * up, 2.6f * up, GbMeat.Mix(GbFoam, 0.25f), 7); }
        for (int i = 0; i < 11; i++) { float a = -1.36f + 2.72f * (i + (s > 0 ? 0f : 0.5f)) / 10.5f, big = (i % 2 == 0 ? 1f : 0.7f) * (0.75f + 0.35f * Mathf.Cos(a)); Vector3 root = gum(a, R * 1.0f) + inw * 4f, o = (gum(a, 1f) - gum(a, 0f)).normalized; m3Bias = 3f; GbRib(root, root + inw * (20f * big * up) + o * (9f * big * up), root + inw * (37f * big * up) - o * (4f * up), 5.2f * big * up, GbBone, 5); m3Bias = 2f; GbEgg(root, 6.4f * big * up, GbWet); }
      });
    }

    // ---- Fire: Drumfire
    static V2 GbDrumAt(int i) => new V2(122f + 84f * (i / 2) + 30f * (i % 2), i % 2 == 0 ? -20f : 18f); static float GbDrumShot(int i) => 0.33f + 0.6f * (i / 2) + 0.12f * (i % 2); static float GbDrumLand(int i) => GbDrumShot(i) + 0.39f + 0.04f * (i / 2);
    void GbDrum(float t) {
      for (int i = 0; i < 6; i++) { Vector3 at; int q = i; GbMark(GbDrumAt(i), 48f, RoL(t, GbDrumShot(i) - 0.14f, GbDrumShot(i)) * (1f - RoL(t, GbDrumLand(i) - 0.06f, GbDrumLand(i)))); GbFire(i, GbDrumShot(i), new V2(1f, 0f), 0.8f, 0.85f); if (GbShell(i, GbDrumAt(i), GbDrumShot(i), GbDrumLand(i), 52f + 14f * (i / 2), 5f, out at, 11f)) GbModel(1 + i, at, 30f, () => GbLump(11f, t * 10f + q, t, 0, q)); GbCrown(GbDrumAt(i), 54f, t - GbDrumLand(i), 30 + i * 13); }
      // his heart in the mortar: it drums
      if (t < 2.24f) { float b = 0f; for (int i = 0; i < 6; i++) b += GbBeat(t, GbDrumShot(i) - 0.05f); float fill = 0.5f + 0.09f * Mathf.Min(6f, t / 0.3f); Vector3 h = Gb(-1f, 0f, 52f); GbHeart(6, h, fill * (1f + 0.24f * b), b); for (int i = 0; i < 2; i++) GbRope(h + GbV(0f, 3f - 6f * i, 5f), GbHandAt(1, 4f), 1.7f + 1.3f * b, -6f, 1f, i * 4, 4f); GbSpray(h + GbV(0f, 0f, 8f), 34f, 70f, 0.05f + 0.12f * MathX.Fmod(t * 5f, 1f), b > 0.1f ? 7 : 0, 900 + (int)(t * 5f) * 7, V2.Zero, 0.55f); }
      // let go: he brings both fists down, and every pool goes up in turn
      if (t > 1.85f && t < 2.24f) { float k = RoL(t, 1.85f, 2.2f); for (int i = 0; i < 6; i++) GbRope(Gb(GbDrumAt(i).X, GbDrumAt(i).Y, 3f), (GbHandAt(1, 0f) + GbHandAt(-1, 0f)) * 0.5f, 1.8f + 1.5f * k, 20f * (1f - k), k, i * 2, 4f); }
      if (t > 2.24f) { GbCrown(new V2(24f, 0f), 34f, t - 2.24f, 88, 0.8f); float run = RoL(t, 2.24f, 2.56f); if (run < 1f) { Vector3 f = Gb(30f + 300f * run, 0f, 4f); for (int i = 0; i < 6; i++) EfPuff(RoXY(f) + new V2(-10f * i, 14f * Mathf.Sin(i * 2f)), 6f, 13f, GbWet.WithAlpha(0.7f)); } }
      for (int i = 0; i < 6; i++) { float up = 2.25f + 0.15f * (i / 2) + 0.05f * (i % 2), age = t - up; if (age < 0f) continue; float h = GbUp(age, 0.09f, 0.16f, 0.32f), big = 1f + 0.14f * (i / 2); GbSpout(20 + i, GbDrumAt(i), 30f * big, 104f * big * h, i * 5); GbCrown(GbDrumAt(i), 62f * big, age, 400 + i * 17, 1.35f); GbShards(30 + i, GbDrumAt(i), 34f * big, h, i); }
    }
    /// Bones thrust up round a place.
    void GbShards(int id, V2 c, float R, float h, int seed) { if (h < 0.05f) return; GbModel(id, Gb(c.X, c.Y, -66f * (1f - h)), 66f, () => { for (int i = 0; i < 9; i++) { float a = i * 0.698f + seed + 0.3f * RoH(i + seed + 4), hi = 30f + 38f * RoH(i + seed), lean = 1.5f + 0.5f * RoH(i + seed + 8); Vector3 o = GbV(Mathf.Cos(a), Mathf.Sin(a) * 0.9f, 0f), w = GbV(-o.y, o.x, 0f) * (6f * (RoH(i + seed + 6) - 0.5f)), foot = o * (R * 0.72f) - GbV(0f, 0f, 8f); float fat = 3.1f + 1.6f * RoH(i + seed + 2); GbRib(foot, o * (R * lean) + GbV(0f, 0f, hi * 0.45f) + w, o * (R * (lean - 0.55f)) + GbV(0f, 0f, hi), fat, i % 3 == 0 ? GbBoneOld : GbBone); m3Bias = 1f; GbEgg(foot + GbV(0f, 0f, 7f), fat * 1.7f, GbDeep.Mix(GbWet, 0.4f), 0.6f); m3Bias = 0f; } }, 1f, 1f, GbBone); }

    // ---- Alt: Red Hand
    static readonly V2 GbHandFrom = new V2(206f, 2f), GbSlamAt = new V2(262f, 2f);
    /// The wrist (from the arena's own place), the way the fingers go and the way the palm looks.
    static void GbHandPose(float t, out Vector3 w, out Vector3 d, out Vector3 n) {
      float rise = RoOut(t, 0.52f, 0.66f), cock = RoS(t, 0.92f, 1.14f), slam = Mathf.Pow(RoL(t, 1.33f, 1.44f), 1.5f); Vector3 f = new Vector3(GbHandFrom.X, GbHandFrom.Y, 0f);
      Vector3 w0 = f + GbV(0f, 0f, Mathf.Lerp(-70f, 62f, rise)), w1 = f + GbV(-16f, 2f, 92f), w2 = new Vector3(GbSlamAt.X - 34f, GbSlamAt.Y, 20f), d0 = GbV(0.04f, 0.1f, 1f), d1 = GbV(-0.42f, 0.1f, 1f), d2 = GbV(1f, 0f, -0.12f), n0 = GbV(0.25f, 1f, 0f), n1 = GbV(0.75f, 0.8f, 0.2f), n2 = GbV(-0.1f, 0.1f, -1f);
      w = Vector3.Lerp(w0, w1, cock); d = Vector3.Lerp(d0, d1, cock); n = Vector3.Lerp(n0, n1, cock);
      if (slam > 0f) { w = Vector3.Lerp(w, w2, slam) + GbV(0f, 0f, 34f * Mathf.Sin(MathX.Pi * slam)); d = Vector3.Lerp(d, d2, slam) + GbV(0.5f, 0f, 0.3f) * Mathf.Sin(MathX.Pi * slam); n = Vector3.Lerp(n, n2, slam) + GbV(0.5f, 0f, 0f) * Mathf.Sin(MathX.Pi * slam); }
      if (t > 1.14f && t < 1.33f) w += GbV(1.6f * Mathf.Sin(t * 90f), 0f, 1.2f * Mathf.Sin(t * 110f)); d = d.normalized; n = (n - d * Vector3.Dot(n, d)).normalized;
    }
    void GbRedHand(float t) {
      GbFire(0, 0.28f, new V2(1f, 0f), -1.1f, 1.1f); GbCrown(new V2(24f, 6f), 34f, t - 0.28f, 11);
      if (t > 0.28f && t < 0.52f) { float u = RoL(t, 0.28f, 0.5f); for (int i = 0; i < 7; i++) { float q = u - 0.07f * i; if (q <= 0f) continue; Vector3 f = Gb(Mathf.Lerp(30f, GbHandFrom.X, q), 2f + 5f * Mathf.Sin(q * 14f), 0f); float r = 17f * (1f - 0.11f * i); int k = i; f.z = -r * 0.35f; GbModel(60 + i, f, 30f, () => { GbEgg(Vector3.zero, r, GbFlesh); GbEgg(GbV(-r * 0.2f, r * 0.3f, r * 0.45f), r * 0.6f, GbMeat); }); GbSpray(Gb(f.x - gbHome.X, 2f, 6f), 40f, 90f, 0.06f * i, 3, 6000 + i * 7 + (int)(t * 30f) * 3, V2.Zero, 0.6f); } }
      GbMark(GbHandFrom, 62f, RoL(t, 0.1f, 0.2f) * (1f - RoL(t, 0.44f, 0.52f))); GbCrown(GbHandFrom, 74f, t - 0.52f, 23, 1.3f);
      if (t > 0.52f && t < 2.25f) { Vector3 w, d, n; GbHandPose(t, out w, out d, out n); float curl = t < 0.7f ? 0.08f - 0.14f * RoS(t, 0.58f, 0.68f) : t < 1.33f ? Mathf.Lerp(-0.06f, 0.78f, RoS(t, 0.72f, 0.88f)) + 0.1f * RoS(t, 1.14f, 1.2f) : Mathf.Lerp(0.88f, 0.12f, RoS(t, 1.37f, 1.46f)), melt = RoS(t, 1.7f, 2.2f); GbHandModel(w, d, n, curl, melt); }
      float grab = t - 0.88f, crush = t - 1.18f; foreach (float g in new[] { grab, crush }) if (g > 0f && g < 1.2f) { Vector3 w, d, n; GbHandPose(Mathf.Min(t, g == grab ? 0.88f : 1.18f), out w, out d, out n); Vector3 m = w + d * 32f + n * 20f; m = new Vector3(gbHome.X + m.x, gbHome.Y + m.y, m.z); if (g < 0.22f) { float k = g / 0.22f; EfPuff(RoXY(m), m.z, 30f * (1f - k), GbFoam.WithAlpha(0.6f * (1f - k))); Vector3 sd = Vector3.Cross(d, n).normalized; for (int i = 0; i < 12 && k < 0.8f; i++) { Vector3 o = (n * (0.3f + RoH(i)) + sd * (2.6f * (RoH(i + 5) - 0.5f)) + d * (1.8f * (RoH(i + 9) - 0.35f))).normalized; EfStick(m + o * (20f + 20f * k), m + o * (30f + 62f * RoOut(k, 0f, 1f)), 7f * (1f - k), 1f, GbDeep.Mix(GbWet, 0.6f), GbWet); } } GbSpray(m, 110f, 90f, g, 26, g == grab ? 6200 : 6300, V2.Zero, 0.95f); }
      if (t >= 1.44f) { GbCrown(GbSlamAt, 116f, t - 1.44f, 41, 1.25f); GbCracks(GbSlamAt, 104f, t - 1.44f); float k = RoL(t, 1.44f, 1.8f); if (k < 1f) EfWave(gbHome + GbSlamAt, 120f * RoOut(k, 0f, 1f) + 20f, 54f * (1f - k), GbWet.Mix(GbFoam, 0.3f).WithAlpha(0.8f * (1f - k)), 54); }
    }
    /// The floor broken under a blow.
    void GbCracks(V2 c, float R, float age) { if (age < 0f) return; V2 at = gbHome + c; float e = RoOut(age, 0f, 0.14f), f = 1f - RoL(age, 0.8f, 1.3f); if (f <= 0f) return; EfBegin(at); EfDown(); for (int i = 0; i < 11; i++) { float a = i * MathX.Tau / 11f + 0.3f * RoH(i); V2 q = at; for (int j = 1; j <= 5; j++) { a += 0.5f * (RoH(i * 7 + j) - 0.5f); V2 p = at + V2.FromAngle(a) * (R * 1.15f * e * j / 5f); Line(q, p, 5.5f * (1f - j / 6.5f), new Rgba(0.05f, 0f, 0.01f, 0.9f * f)); q = p; } } EfUp(); EfEnd(); }
    void GbHandModel(Vector3 w, Vector3 d, Vector3 n, float curl, float melt) {
      float t = gbT, z = 1.55f; Vector3 root = new Vector3(GbHandFrom.X, GbHandFrom.Y, 0f), side = Vector3.Cross(d, n).normalized; V2 mid = new V2(w.x, w.y);
      GbModel(70, Gb(mid.X, mid.Y, 0.4f - 46f * melt), 110f, () => {
        Func<Vector3, Vector3> o = v => new Vector3(v.x - mid.X, v.y - mid.Y, v.z); Vector3 a = o(root) - GbV(0f, 0f, 14f), b = o(w), m = (a + b) * 0.5f + GbV(0f, 0f, 30f * Mathf.Clamp01((w - root).magnitude / 90f - 0.6f)) - n * 7f; if (w.z > 30f) m = (a + b) * 0.5f - n * 8f - GbV(Mathf.Clamp(w.x - root.x, -20f, 20f) * 0.3f, 0f, 0f);
        Func<float, Vector3> arm = u => a * ((1f - u) * (1f - u)) + m * (2f * u * (1f - u)) + b * (u * u); const int k = 8; Vector3 ax = (b - a).normalized, s1 = Vector3.Cross(ax, n).normalized; if (s1.sqrMagnitude < 0.5f) s1 = Vector3.up; Vector3 s2 = Vector3.Cross(ax, s1).normalized;
        for (int i = 0; i < k; i++) { float u0 = i / (float)k, u1 = (i + 1f) / k, r0 = Mathf.Lerp(25f, 15.5f, u0) + 2f * Mathf.Sin(u0 * 9f - t * 12f), r1 = Mathf.Lerp(25f, 15.5f, u1) + 2f * Mathf.Sin(u1 * 9f - t * 12f); MsLimb(arm(u0), arm(u1), r0, r1, i % 2 == 0 ? GbFlesh : GbFlesh.Mix(GbGum, 0.3f), 13);
          for (int j = 0; j < 5; j++) { float q0 = j * 1.257f + u0 * 1.7f, q1 = j * 1.257f + u1 * 1.7f; m3Bias = 1f; MsLimb(arm(u0) + (s1 * Mathf.Cos(q0) + s2 * Mathf.Sin(q0)) * (r0 * 0.86f), arm(u1) + (s1 * Mathf.Cos(q1) + s2 * Mathf.Sin(q1)) * (r1 * 0.86f), 5f, 4.6f, j % 2 == 0 ? GbMeat : GbWet, 7); m3Bias = 0f; } }
        for (int i = 0; i < 3; i++) { float u = 0.62f + 0.13f * i; m3Bias = 2f; GbRib(arm(u) + s1 * 12f, arm(u) + s1 * 26f + ax * 6f, arm(u) + s1 * 27f - ax * 12f, 3.2f, GbBone); GbRib(arm(u) - s1 * 12f, arm(u) - s1 * 26f + ax * 6f, arm(u) - s1 * 27f - ax * 12f, 3.2f, GbBone); } m3Bias = 0f;
        Vector3 c = b + d * (17f * z); MsBlob(c, d, side, n, 20f * z, 19f * z, 9f * z, GbFlesh); MsBlob(c + n * 5f * z - side * 9f * z - d * 5f * z, d, side, n, 11f * z, 7.5f * z, 6f * z, GbMeat); MsBlob(c + n * 5f * z + side * 10f * z - d * 3f * z, d, side, n, 12f * z, 6f * z, 5f * z, GbMeat); MsBlob(b + d * 3f * z, d, side, n, 11f * z, 13f * z, 9f * z, GbFlesh.Mix(GbMeat, 0.4f));
        for (int i = 0; i < 4; i++) { float off = i - 1.5f, fan = off * 0.16f * (1f - 0.8f * Mathf.Clamp01(curl)), len = (i == 0 ? 13.5f : i == 1 ? 16f : i == 2 ? 15f : 12f) * z; Vector3 f = (d * Mathf.Cos(fan) + side * Mathf.Sin(fan)).normalized, p = b + d * (33f * z) + side * (off * 9.2f * z); float ang = 0f; m3Bias = 1f; MsLimb(b + d * (12f * z) + side * (off * 6f * z) - n * 6f * z, p - n * 3f * z, 2.6f * z, 3.2f * z, GbMeat.Mix(GbFoam, 0.2f), 7); GbEgg(p, 6.6f * z, GbMeat);
          for (int j = 0; j < 3; j++) { ang += curl * (j == 0 ? 1.25f : j == 1 ? 1.5f : 1.0f) + (curl < 0f ? -0.05f : 0.06f); Vector3 v = f * Mathf.Cos(ang) + n * Mathf.Sin(ang), q = p + v * (len * (1f - 0.18f * j)); float r0 = (5.9f - 0.9f * j) * z, r1 = (5.1f - 0.9f * j) * z; MsLimb(p, q, r0, r1, j % 2 == 0 ? GbFlesh.Mix(GbMeat, 0.35f) : GbMeat, 10); m3Bias = 2f; GbEgg(q, r1 * 1.12f, GbMeat.Mix(GbFoam, 0.12f)); if (j == 2) { Vector3 nail = f * Mathf.Cos(ang + 0.4f) + n * Mathf.Sin(ang + 0.4f); GbRib(q, q + v * 8f * z, q + nail * 15f * z, 3.6f * z, GbBone, 4); } p = q; m3Bias = 1f; } }
        { Vector3 p = b + d * (9f * z) - side * (15f * z) + n * 2f * z, v = (d * 0.75f - side * 0.8f + n * 0.25f).normalized, to = (d * 0.55f + side * 0.35f + n * 0.95f).normalized; float cu = Mathf.Clamp01(curl); for (int j = 0; j < 2; j++) { Vector3 q = p + Vector3.Lerp(v, to, cu * (0.55f + 0.45f * j)).normalized * (15f - 3f * j) * z; MsLimb(p, q, (6.4f - j) * z, (5.4f - j) * z, j == 0 ? GbFlesh.Mix(GbMeat, 0.35f) : GbMeat, 10); GbEgg(q, 5f * z, GbMeat); if (j == 1) GbRib(q, q + (q - p) * 0.5f, q + (q - p) * 0.7f + n * 5f * z, 3.6f * z, GbBone, 4); p = q; } } m3Bias = 0f;
      });
      if (melt < 0.6f) for (int i = 0; i < 9; i++) { float u = MathX.Fmod(t * 1.7f + RoH(i + 3), 1f); Vector3 p = new Vector3(gbHome.X + w.x, gbHome.Y + w.y, w.z) + d * (RoH(i) * 60f) + side * ((RoH(i + 9) - 0.5f) * 60f); p.z = Mathf.Max(1f, p.z - 170f * u * u); EfStick(p, p + GbV(0f, 0f, 10f * u + 3f), 4f, 0.8f, GbWet, GbDeep); }
    }

    // ---- Alt: Red Leap
    static readonly V2 GbStomp = new V2(238f, -4f);
    void GbLeap(float t) {
      if (t < 0.33f) GbSwell(RoL(t, 0.05f, 0.28f)); GbFire(0, 0.33f, new V2(1f, 0f), -1.4f, 1.3f); GbCrown(new V2(10f, 2f), 78f, t - 0.33f, 12, 1.25f); GbCracks(new V2(10f, 2f), 50f, t - 0.33f);
      // he rides a spout of it up, and it trails off him over the arc
      float ride = GbUp(t - 0.33f, 0.16f, 0.06f, 0.34f); Func<float, Vector3> way = q => { float z = gbMove == null ? 0f : gbMove.C.At(KtUp, q, 0f); V2 b = GbBody(q); return Gb(b.X, b.Y, 14f + z * 1.28f); };
      GbSpout(5, new V2(8f, 0f), 20f, 74f * ride, 9);
      if (t > 0.35f && t < 1.24f) for (int s = -1; s <= 1; s++) { float len = 0.3f; Vector3 q = way(t); for (int i = 1; i <= 14; i++) { float b = t - len * i / 14f; if (b < 0.34f) break; Vector3 p = way(b) + GbV(0f, s * (5f + i * 0.9f) + 3f * Mathf.Sin(i * 0.9f + t * 20f + s), s * 3f); float w = (s == 0 ? 11f : 7f) * (1f - i / 15f); EfStick(q, p, w * 1.1f, w, GbDeep.Mix(GbWet, s == 0 ? 0.3f : 0.9f), GbDeep.Mix(GbWet, s == 0 ? 0.2f : 0.8f)); if (s != 0) EfStick(q + GbV(0f, 0f, w * 0.3f), p + GbV(0f, 0f, w * 0.3f), w * 0.25f, w * 0.2f, GbFoam, GbFoam); q = p; } }
      for (int i = 0; i < 12; i++) GbSpray(way(0.38f + 0.045f * i), 26f, 20f, t - 0.38f - 0.045f * i, 3, 7000 + i * 7, new V2(70f, 0f), 0.75f);
      // straight down from the top of it, then after it himself
      GbMark(GbStomp, 104f, RoL(t, 0.55f, 0.7f) * (1f - RoL(t, 1.14f, 1.21f))); if (t > 0.84f) { float u = RoL(t, 0.84f, 0.95f); Vector3 m = GbMouth(1, 0.84f); GbFire(1, 0.84f, new V2(1f, 0f), -1.3f, 1f); if (u < 1f) { Vector3 b = Gb(GbStomp.X, GbStomp.Y, 6f), p = Vector3.Lerp(m, b, u * u); GbModel(3, p, 40f, () => GbLump(15f, t * 9f, t, 8, 2)); EfStick(p, Vector3.Lerp(m, b, Mathf.Max(0f, u * u - 0.4f)), 20f, 2f, GbWet, GbDeep.WithAlpha(0.3f)); } }
      GbCrown(GbStomp, 78f, t - 0.95f, 33, 1.1f); if (t > 0.97f && t < 1.21f) for (int k = 0; k < 4; k++) { bool fl, st; Vector3 f = GbFoe(k, t, out fl, out st); GbRope(Gb(f.x, f.y, 14f), Gb(GbStomp.X, GbStomp.Y, 6f), 3.2f, 8f, RoL(t, 0.97f, 1.04f), k * 3); }
      if (t >= 1.21f) { float age = t - 1.21f, k = RoL(age, 0f, 0.4f); GbCrown(GbStomp, 124f, age, 54, 1.45f); GbCracks(GbStomp, 110f, age); GbShards(9, GbStomp, 62f, GbUp(age, 0.08f, 0.3f, 0.35f), 3); if (k < 1f) { EfWave(gbHome + GbStomp, 130f * RoOut(k, 0f, 1f) + 16f, 64f * (1f - k), GbWet.Mix(GbFoam, 0.35f).WithAlpha(0.85f * (1f - k)), 54); } for (int i = 0; i < 2; i++) { float q = RoL(age, 0.06f + 0.1f * i, 0.5f + 0.1f * i); if (q > 0f && q < 1f) RoHoop(Gb(GbStomp.X, GbStomp.Y, 3f), 40f + 110f * RoOut(q, 0f, 1f), 0f, 0f, 4f * (1f - q), GbFoam.WithAlpha(0.9f * (1f - q)), 44); } }
    }

    // ---- Alt: Rolling Clot
    static float GbRollX(float t) => 34f + 292f * Mathf.Pow(RoL(t, 0.46f, 1.56f), 0.92f); static float GbRollR(float t) => 13f + 33f * RoS(t, 0.46f, 1.4f) + (t > 1.42f ? 5f * RoL(t, 1.42f, 1.56f) : 0f); static float GbRollMeets(int k) { float t = 0.46f; while (t < 1.5f && GbRollX(t) + GbRollR(t) * 0.8f < GbFoes["roll"][k].X) t += 0.01f; return t; } static float GbRollTurn(float t) => (GbRollX(t) - 34f) / 30f;
    void GbRoll(float t) {
      if (t < 0.46f) GbSwell(1.15f * RoL(t, 0.05f, 0.42f)); GbFire(0, 0.46f, new V2(1f, 0f), 0f, 1.5f); GbCrown(new V2(30f, 0f), 34f, t - 0.48f, 15, 0.9f);
      // the track it leaves
      if (t > 0.46f) { float end = Mathf.Min(t, 1.56f); EfBegin(gbHome + new V2(150f, 0f)); EfDown(); V2 a = gbHome + new V2(34f, 0f); float ra = 9f; for (int i = 1; i <= 26; i++) { float b = 0.46f + (end - 0.46f) * i / 26f; V2 p = gbHome + new V2(GbRollX(b), 3f * Mathf.Sin(i * 1.3f)); float r = GbRollR(b) * (0.6f + 0.16f * RoH(i)); Quad(a + new V2(0f, ra), p + new V2(0f, r), p - new V2(0f, r), a - new V2(0f, ra), GbDeep.Mix(GbWet, 0.3f).WithAlpha(0.92f)); Quad(a + new V2(0f, ra * 0.5f), p + new V2(0f, r * 0.5f), p - new V2(0f, r * 0.5f), a - new V2(0f, ra * 0.5f), GbWet.WithAlpha(0.6f)); Circle(p + new V2(0f, (i % 2 == 0 ? 1f : -1f) * r * 1.15f), 2f + 3f * RoH(i + 5), GbDeep.Mix(GbWet, 0.35f).WithAlpha(0.9f), 8); a = p; ra = r; } EfUp(); EfEnd(); }
      if (t > 0.46f && t < 1.56f) {
        float R = GbRollR(t), x = GbRollX(t), hop = 7f * Mathf.Abs(Mathf.Sin(GbRollTurn(t) * 0.9f)), swell = RoL(t, 1.42f, 1.56f); V2 g = gbHome + new V2(x, 0f); EfBegin(g); EfDown(); Ellipse(g, R * 1.15f, R * 0.95f, 0f, new Rgba(0f, 0f, 0f, 0.5f), 20); EfUp(); EfEnd();
        GbModel(1, Gb(x, 0f, R + hop * 0.5f), R * 2.4f, () => GbLump(R * (1f + 0.05f * swell * Mathf.Sin(t * 80f)), GbRollTurn(t), t, 13, 4));
        for (int i = 0; i < 10; i++) { float b = t - 0.03f * i; if (b > 0.48f) GbSpray(Gb(GbRollX(b) - 4f, (i % 2 == 0 ? 1f : -1f) * GbRollR(b) * 0.6f, 6f), 44f, 110f, t - b, 3, 8000 + (int)(b * 33f) * 5, new V2(-30f, 0f), 0.85f); }
        for (int i = 0; i < 8; i++) { float a = GbRollTurn(t) + i * 0.785f, s = Mathf.Sin(a); Vector3 m = Gb(x + Mathf.Cos(a) * R * 1.1f, (RoH(i) - 0.5f) * R * 1.4f, R - s * R * 1.1f); EfStick(m, m + GbV(-Mathf.Sin(a) * 14f - 8f, 0f, -Mathf.Cos(a) * 14f), 5f, 0.6f, GbWet, GbDeep); }
      }
      for (int k = 0; k < 3; k++) { float age = t - GbRollMeets(k); V2 f = GbFoes["roll"][k]; if (age > 0f) { Vector3 m = Gb(f.X, f.Y, 20f); if (age < 0.2f) { float q = age / 0.2f; EfPuff(RoXY(m), m.z, 24f * (1f - q), GbFoam.WithAlpha(0.9f * (1f - q))); RoHoop(m, 14f + 32f * RoOut(q, 0f, 1f), 0f, 1.1f, 4f * (1f - q), GbFoam.WithAlpha(1f - q), 26); } GbSpray(m, 110f, 150f, age, 18, 8600 + k * 30, new V2(60f, 0f), 0.9f); } }
      GbMark(new V2(GbRollX(1.56f), 0f), 108f, RoL(t, 0.7f, 0.9f) * (1f - RoL(t, 1.5f, 1.56f)));
      if (t >= 1.56f) { V2 c = new V2(GbRollX(1.56f), 0f); float age = t - 1.56f; GbCrown(c, 122f, age, 64, 1.45f); GbSpout(7, c, 36f, 96f * GbUp(age, 0.08f, 0.1f, 0.28f), 8); GbCracks(c, 90f, age); for (int i = 0; i < 9; i++) { Vector3 d = GbBall(i, 9); float u = age; Vector3 p = Gb(c.X + d.x * 190f * u, d.y * 170f * u, 40f + (130f + 90f * d.z) * u - 300f * u * u); if (40f + (130f + 90f * d.z) * u - 300f * u * u < 2f) continue; int q = i; GbModel(20 + i, p, 24f, () => { if (q % 2 == 0) GbLump(9f, t * 11f + q, t, 0, q); else { MsPart(Vector3.zero, t * 13f + q, q); MsLimb(GbV(-11f, 0f, 0f), GbV(11f, 0f, 0f), 2.6f, 2.6f, GbBone, 8); GbEgg(GbV(-12f, 2f, 0f), 3.4f, GbBone); GbEgg(GbV(-12f, -2f, 0f), 3.4f, GbBone); GbEgg(GbV(12f, 2f, 0f), 3.4f, GbBone); GbEgg(GbV(12f, -2f, 0f), 3.4f, GbBone); } }); } }
    }

    /// WorldRenderer.cs, before DrawHelis.
    void DrawGoreMock(float t0) {
      if (gbLook == null) return; float t = gbT; GbStains.Clear(); switch (gbLook) { case "shells": GbShells(t); break; case "jaws": GbJaws(t); break; case "drum": GbDrum(t); break; case "hand": GbRedHand(t); break; case "leap": GbLeap(t); break; case "roll": GbRoll(t); break; } GbFloor();
    }
    /// LaunchLook.cs, LiftOf: how high an enemy is held here.
    static readonly Dictionary<int, float> gbLifts = new Dictionary<int, float>(); public static void GbLiftSet(int id, float z) => gbLifts[id] = z;
    static bool GbLift(Enemy e, out float z) { z = 0f; return gbLook != null && gbLifts.TryGetValue(e.Id, out z); }
  }
}
static partial class Shot {
  static bool GoreClip(string name, Action frame) {
    var env = Environment.GetEnvironmentVariable("GOREMOCK"); if (env == null) return false;
    var q = env.Split(','); string look = q[0]; int every = q.Length > 1 ? int.Parse(q[1]) : 1, n = 0; var inv = System.Globalization.CultureInfo.InvariantCulture; const BindingFlags inst = BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance; var g = host.Game; g.Bot = false; NetPeer.PeerTimeout = 1e9;
    g.Enemies.Clear(); g.Bullets.Clear(); g.Zones.Clear(); g.Orbs.Clear(); g.Coins.Clear(); g.Loots.Clear(); g.Patches.Clear(); g.Props.Clear(); g.Minions.Clear(); g.Effects.Clear(); g.RoomsUp = false; g.Layout = LayoutId.Open; g.LayoutAge = 5f;
    bool today = look.StartsWith("today"), alt = look == "today-alt";
    V2 home = new V2(640f, 460f); foreach (var p in g.Players.Values) { p.Stats = new Stats(); p.AegisT = 0f; foreach (var sl in p.Slots) sl.Id = AbilityId.None; if (p != me) p.Pos = p.Disp = new V2(150f, 820f); }
    me.Kit = Kit.Hemomancer; me.Role = Role.Tank; me.Def = Defs.Get(Role.Tank); me.Weapon = Defs.WeaponOf(WeaponId.GoreMortar); me.MaxHp = me.Hp = me.Def.Hp; me.Pos = me.Disp = home; me.Aim = 0f;
    if (!today) ArenaApp.gbLook = look; ArenaApp.gbHome = home;
    var spots = !today ? ArenaApp.GbFoes[look] : new[] { new V2(196f, -34f), new V2(250f, 16f), new V2(206f, 40f) }; var foes = new List<Enemy>();
    foreach (var s in spots) { var e = (Enemy)typeof(Game).GetMethod("SpawnEnemyAt", inst).Invoke(g, new object[] { EnemyType.Grunt, home + s, 0f, 0, false }); e.SpawnT = 0f; e.Spawning = false; e.Pos = e.Disp = home + s; e.Ang = MathX.Pi; e.Hp = e.MaxHp = 1e6f; foes.Add(e); }
    var set = new Action<string, object>((k, v) => typeof(ArenaApp).GetField(k, f2).SetValue(app, v)); V2 cam = home + (today ? new V2(176f, -14f) : ArenaApp.GbLookAt[look]); Input.mousePosition = new Vector3(-400f, 360f, 0f); float zoom = float.Parse(Environment.GetEnvironmentVariable("GOREZOOM") ?? (today ? "2.3" : look == "roll" ? "2.45" : look == "hand" || look == "leap" || look == "drum" ? "2.6" : "2.85"), inv);
    var stops = today ? new float[0] : ArenaApp.GbStops; Func<float, float> script = real => { float t = real; for (int i = 0; i < stops.Length; i += 2) if (t > stops[i]) t = Mathf.Max(stops[i], t - stops[i + 1]); return t; }; float len = today ? (alt ? 2.9f : 3.1f) : ArenaApp.GbEnd; for (int i = 1; i < stops.Length; i += 2) len += stops[i]; var steps = new List<string>(); float was = 0f;
    var rattle = typeof(ArenaApp).GetMethod("Rattle", f2); int rattled = 0; string only = Environment.GetEnvironmentVariable("GOREAT"); var want = only == null ? null : only.Split(',').Select(x => float.Parse(x, inv)).ToList(); int asked = 0;
    for (int i = -60; i < len * 60f; i++) {
      float real = Mathf.Max(0f, i / 60f), t = script(real), dt = i <= 0 ? 1f / 60f : Mathf.Max(0f, t - was); was = t; g.State = MatchState.Fighting; me.InvulnT = 0f; me.Flash = 0f; me.Hp = me.MaxHp;
      if (today) {
        bool fire = i >= 0 && (alt ? t < 0.36f : t < 0.36f || t > 1.5f && t < 1.9f);
        foreach (var e in foes) { e.Hp = e.MaxHp; e.FireT = 99f; e.Pos = e.Disp = home + spots[foes.IndexOf(e)]; } me.Pos = me.Disp = home;
        host.Poll(); g.FixedStep(1f / 60f, new PlayerInput { Fire = fire, AimAt = home + new V2(260f, 0f), WeaponAction = alt && t > 1.55f && t < 1.62f }); g.Update(1f / 60f); foreach (var e in foes) { e.Pos = e.Disp = home + spots[foes.IndexOf(e)]; e.Ang = MathX.Pi; } foreach (var id in g.Enemies.Keys.ToList()) if (!foes.Contains(g.Enemies[id])) g.Enemies.Remove(id); foreach (var id in g.Bullets.Keys.ToList()) if (g.Bullets[id].Kind != Defs.ClotShot) g.Bullets.Remove(id); me.Pos = me.Disp = home; me.InvulnT = 0f;
      } else {
        ArenaApp.gbT = t; g.Effects.Clear(); me.Pos = me.Disp = home + ArenaApp.GbBody(t); me.Aim = 0f; me.AimAt = me.Pos + new V2(220f, 0f);
        g.Zones.Clear(); int zn = 0; foreach (var z in ArenaApp.GbPools(t)) { zn++; int id = 9100 + (int)(z[0] * 7f) + zn; g.Zones[id] = new Zone { Id = id, Owner = me.Id, Kind = ZoneKind.BloodPool, Pos = home + new V2(z[0], z[1]), Radius = z[2], Duration = z[4], T = z[4] - z[3] }; }
        for (int k = 0; k < foes.Count; k++) { var e = foes[k]; bool fl, st; Vector3 at = ArenaApp.GbFoe(k, t, out fl, out st); ArenaApp.GbLiftSet(e.Id, at.z);
          e.Pos = e.Disp = home + new V2(at.x, at.y); e.Ang = MathX.Pi; e.StunT = st ? 0.3f : 0f; e.FireT = 99f; e.AirFrom = 0f; e.AirMax = 0.96f; e.AirT = at.z <= 0.3f ? 0f : 0.96f * (1f - Mathf.Asin(Mathf.Clamp01(at.z / 60.8f)) / MathX.Pi); e.Flash = fl ? 0.1f : 0f; }
      }
      Time.time += dt; Time.unscaledTime += dt; Time.deltaTime = Time.unscaledDeltaTime = dt; Time.frameCount++;
      Time.unscaledTime += 1f / 60f - dt; Time.unscaledDeltaTime = 1f / 60f;  // (the shake is ClipFeel.cs's and runs on while the picture holds)
      if (!today) typeof(ArenaApp).GetMethod("ClearAirTrails", f2).Invoke(app, null);  // (they move by a script here: the streaks would lie on the floor)
      if (!today) { var sh = ArenaApp.GbShakes; for (int k = 0; k < sh.Length; k += 2) if (t >= sh[k] && rattled < k + 1) { rattled = k + 1; rattle.Invoke(app, new object[] { sh[k + 1], 0.22f }); } }
      set("camZoom", zoom); set("camFocus", Environment.GetEnvironmentVariable("GOREBODY") == "1" ? home + ArenaApp.GbBody(t) + new V2(20f, -16f) : cam); set("tdLean", V2.Zero); set("aimLine", false); set("trauma", 0f);
      bool take = i >= 0 && (want != null ? asked < want.Count && t >= want[asked] - 0.001f : i % every == 0); if (take && want != null) asked++;
      if (take) { GpuRecord(name + "-" + n++.ToString("000"), true, frame); steps.Add(Environment.GetEnvironmentVariable("GORELABEL") == "1" ? t.ToString("0.00", inv) : ""); } else { Graphics.Card = (m, x, y, z) => { }; frame(); Graphics.Card = null; }
      GL.Tris.Clear(); GUI.Log.Clear();
    }
    File.WriteAllLines(name + ".steps", steps); Console.Error.WriteLine("{0} frames", n); Environment.Exit(0); return true;
  }
}
