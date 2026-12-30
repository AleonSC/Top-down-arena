using System; using System.Collections.Generic; using System.IO; using System.Linq; using System.Reflection; using Arena; using UnityEngine;
// SMGMOCK=<look>[,<every>] (GPU=1 VIEW=3d; smgmock.sh runs it): the Burst SMG's rework acted out by the real figure, ally and enemies in the real arena, with the game's 3D
// draw code (Docs/BurstSmgRework.md says what each look is). A mockup: no rules are played. Fire: stitch, boil, round. Alt: flip, slide, dog, swat, dump. now: as it is in the game.
// smgmock.sh compiles copies of WorldRenderer.cs, SoldierPose3D.cs, Soldier3D.cs and GunsBlender.cs that ask the functions here first. Its small helpers (RoS, RoOut, RoHoop, ...) are ShotOrbMock.cs's.
namespace Arena {
  public partial class ArenaApp {
    public static string zsLook; public static float smT; public static V2 zsHome; static KtClip zsClip;
    static readonly Rgba ZsG = new Rgba(0.42f, 1f, 0.6f), ZsPale = new Rgba(0.9f, 1f, 0.93f), ZsHot = new Rgba(1f, 0.62f, 0.22f), ZsFire = new Rgba(1f, 0.9f, 0.62f), ZsRed = new Rgba(1f, 0.28f, 0.3f), ZsDust = new Rgba(0.72f, 0.7f, 0.68f), ZsBrass = new Rgba(1f, 0.78f, 0.32f), ZsInk = new Rgba(0.1f, 0.11f, 0.14f);

    // ---- what the body does (ScatterMoves.cs's language: h the grip, b the barrels' way, g the left hand on the gun, l where it is otherwise, w n c the body, R L the feet, E a magazine in the left hand)
    const string ZsFR = "-7 6.6 0", ZsFL = "6.8 -4.6 0";
    static readonly Dictionary<string, string> ZsClips = new Dictionary<string, string> {
      ["now"] = "h 0 9 7 29|b 0 0 0|g 0 1|w 0 38|n 0 3|c 0 1|R 0 " + ZsFR + "|L 0 " + ZsFL,
      ["stitch"] = "h 0 9 8 25,.09 8 10.5 18,.33 6 10.5 18,.5 10 7 29.5,.78 8.5 7 29.5,.9 4 10 20,.98 11 7 19,1.28 13 5 34,1.4 7 7.5 40,1.75 7 8 34,2.15 9 7 28|b 0 0 0,.09 0 -6,.33 0 -4,.5 0 0,.78 0 0,.9 0 -24,.98 0 -15,1.28 0 24,1.4 0 62,1.75 0 48,2.15 0 0|g 0 1"
        + "|w 0 24,.09 8,.33 4,.5 42,.78 38,.9 0,.98 40,1.28 44,1.4 12,1.75 16,2.15 36|n 0 4,.09 14,.33 10,.5 9,.78 6,.9 24,.98 20,1.28 -2,1.4 -18,1.75 -8,2.15 4|c 0 2,.09 7,.33 7,.5 2,.78 2,.9 9,.98 7,1.28 0,1.4 0,2.15 2"
        + "|R 0 " + ZsFR + ",.84 " + ZsFR + ",.97 -13 8 0,1.85 -13 8 0,2.0 -10 7 4,2.15 " + ZsFR + "|L 0 " + ZsFL + ",.36 " + ZsFL + ",.43 11 -5 6,.5 9 -5 0,.84 9 -5 0,.9 14 -6 7,.97 15 -7 0,1.95 15 -7 0,2.15 " + ZsFL,
      ["boil"] = "h 0 9 7 28,.1 10 8 25,1.2 8 9 23,2.18 6 10 21,2.3 7 9 25,2.42 8 8 31,3.0 8 8 30,3.35 9 7 28|b 0 0 0,2.18 0 -2,2.3 -24 50,2.42 -30 66,3.0 -30 62,3.35 0 0|g 0 1,2.16 1,2.22 0,3.05 0,3.2 1|l 0 14 -4 24,2.2 6 -10 28,2.28 -2 -14 42,2.36 13 0 32,2.5 6 -14 34,3.0 8 -12 28"
        + "|w 0 30,1.2 26,2.18 22,2.28 46,2.38 8,3.0 14,3.35 34|n 0 4,.1 8,1.2 14,2.18 21,2.3 4,2.42 -10,3.0 -4,3.35 4|c 0 2,.1 4,1.2 7,2.18 10,2.3 6,2.42 1,3.35 2|R 0 " + ZsFR + ",.1 -10 8 0,1.2 -14 9 0,2.18 -17 10 0,2.9 -14 9 0,3.2 " + ZsFR + "|L 0 " + ZsFL + ",.1 9 -6 0,1.2 12 -7 0,2.9 12 -7 0,3.2 " + ZsFL,
      ["round"] = "h 0 10 9 27,.1 27 8 31,.45 27 8 31,.55 27 8 31,.95 27 8 31,1.06 12 12 26,1.18 20 11 30,1.26 31 5 32,1.78 31 5 32,1.95 14 9 40,2.4 9 7 28|b 0 0 0,1.78 0 0,1.95 0 66,2.1 0 60,2.4 0 0|g 0 1,.05 0,2.2 0,2.35 1|l 0 14 -8 22,.1 -9 -11 27,.95 -9 -11 27,1.06 10 -10 24,1.26 -20 -16 33,1.78 -20 -16 33,1.95 -6 -12 22,2.4 12 -6 24"
        + "|w 0 24,.1 -38,.45 -46,.95 -34,1.06 10,1.26 -62,1.78 -62,1.95 -20,2.4 34|n 0 3,.1 6,.95 6,1.06 16,1.26 4,1.78 4,1.95 -8,2.4 3|c 0 2,.1 4,.95 4,1.06 9,1.26 5,1.78 5,1.95 1,2.4 2|R 0 " + ZsFR + ",.1 8 7 0,1.05 8 7 0,1.2 3 2 0,1.8 3 2 0,1.95 9 6 0,2.4 " + ZsFR + "|L 0 " + ZsFL + ",.1 -8 -7 0,1.05 -8 -7 0,1.2 -10 -4 13,1.75 -12 -4 12,1.88 -9 -8 0,2.25 -9 -8 0,2.4 " + ZsFL,
      ["flip"] = "h 0 9 7 28,.1 10 8 29,.48 9 8 29,.54 10 8 26,.6 9 7.5 30,.7 9 7 29,1.95 8 7 29,2.3 9 7 28|b 0 0 0,.1 -26 26,.48 -26 28,.54 -22 16,.68 0 0|g 0 1,.05 1,.09 0,.55 0,.64 1|l 0 13 -2 23,.1 12 2 21,.17 13 -8 12,.25 17 -10 34,.36 15 -12 25,.45 17 -9 37,.5 13 -6 13,.54 12 2 21,.6 14 -2 23"
        + "|w 0 30,.1 14,.25 -4,.48 0,.54 22,.7 38,1.95 36,2.3 34|n 0 4,.1 10,.25 2,.48 0,.54 14,.7 5,2.3 4|c 0 2,.1 4,.25 1,.48 1,.54 5,.7 2,2.3 2|R 0 " + ZsFR + "|L 0 " + ZsFL + "|E 0 0,.1 0,.101 1,.25 1,.251 0,.445 0,.446 1,.55 1,.551 0",
      ["slide"] = "h 0 9 8 26,.12 8 9 22,.26 13 9 25,.6 13 6 26,.95 13 8 26,1.12 12 9 24,1.3 9 7 29,1.9 9 7 28|b 0 0 0,.12 0 -10,.24 -52 16,.4 -56 18,.5 48 16,.64 54 18,.74 -50 18,.92 -56 16,1.1 0 10,1.3 0 0|g 0 1,.16 1,.24 .4,1.0 .4,1.2 1|l 0 14 -6 24,.24 4 -16 30,.9 4 -16 30,1.2 14 -6 24"
        + "|w 0 30,.12 40,.24 -10,.4 -16,.5 34,.64 40,.74 -10,.92 -14,1.1 20,1.3 34|n 0 4,.12 30,.22 6,.34 -24,.85 -26,1.0 -2,1.12 18,1.3 4,1.9 3|c 0 2,.12 9,.24 13,.95 13,1.12 9,1.3 2|R 0 " + ZsFR + ",.12 8 6 5,.2 -4 7 1,.26 -13 7 1,.95 -13 7 1,1.06 -8 7 5,1.16 " + ZsFR + "|L 0 " + ZsFL + ",.12 -8 -6 0,.2 -6 -7 2,.26 -12 -8 1,.92 -12 -8 1,1.0 6 -6 6,1.08 10 -5 0,1.4 " + ZsFL,
      ["dog"] = "h 0 9 8 28,.1 -10 15 36,.2 27 6 35,.32 27 5 31,1.3 26 5 31,1.36 29 4 31,1.46 -4 14 27,1.58 11 10 32,1.68 9 8 34,2.0 9 7 28|b 0 0 0,1.5 0 0,1.58 0 60,1.68 0 50,2.0 0 0|g 0 1,.04 0,1.7 0,1.9 1|l 0 14 -8 22,.1 16 -8 34,.2 -8 -12 24,.32 -4 -13 22,1.3 -4 -13 22,1.36 10 -8 28,1.46 -6 -13 24,1.7 4 -12 24,2.0 13 -4 24"
        + "|w 0 28,.1 62,.2 -44,.32 -34,1.3 -34,1.36 -44,1.46 50,1.58 24,2.0 34|n 0 4,.1 -12,.2 22,.32 9,1.3 9,1.36 16,1.46 -10,1.58 0,2.0 3|c 0 2,.1 5,.2 6,.32 4,1.36 7,1.46 5,2.0 2|R 0 " + ZsFR + ",.12 " + ZsFR + ",.17 4 7 6,.23 11 6 0,1.4 11 6 0,1.47 0 8 5,1.54 -8 8 0,2.0 " + ZsFR + "|L 0 " + ZsFL + ",.23 -6 -6 0,1.4 -6 -6 0,1.54 8 -6 0,2.0 " + ZsFL,
      ["swat"] = "h 0 9 7 28,.14 11 8 27,1.5 11 8 27,1.62 8 8 34,2.1 9 7 28|b 0 0 0,1.5 0 0,1.62 0 50,1.85 0 44,2.1 0 0|g 0 1|w 0 32,.14 12,1.5 12,1.62 16,2.1 34|n 0 4,.14 13,1.5 13,1.62 -6,2.1 4|c 0 2,.14 10,1.5 10,1.62 2,2.1 2|R 0 " + ZsFR + ",.06 -6 8 3,.14 -8 12 0,1.7 -8 12 0,1.95 " + ZsFR + "|L 0 " + ZsFL + ",.06 9 -8 4,.14 9 -11 0,1.7 9 -11 0,1.95 " + ZsFL,
      ["dump"] = "h 0 9 8 26,.1 -2 12 20,.22 11 8 21,.28 12 7 22,.8 12 7 26,.88 6 9 25,1.0 4 11 24,1.2 7 9 34,1.7 9 7 28|b 0 0 0,.1 0 -10,.22 0 14,.8 0 24,.88 0 10,1.0 0 6,1.2 0 60,1.4 0 52,1.7 0 0|g 0 1,.05 1,.1 0,1.4 0,1.6 1|l 0 14 -6 24,.1 16 -8 32,.2 34 -5 35,.8 35 -4 39,.88 22 -8 38,1.0 -10 -13 30,1.2 -6 -12 24,1.7 13 -5 24"
        + "|w 0 28,.1 44,.22 -6,.8 -4,.88 20,.98 -30,1.2 0,1.7 34|n 0 4,.1 10,.22 16,.8 6,.88 2,.98 -22,1.1 -16,1.25 4,1.7 3|c 0 2,.1 6,.22 7,.8 4,.88 3,.98 1,1.2 3,1.7 2|R 0 " + ZsFR + ",.8 -11 7 0,.88 2 7 17,.97 31 3 25,1.07 30 3 24,1.18 8 6 8,1.28 5 7 0,1.6 " + ZsFR + "|L 0 " + ZsFL + ",.1 7 -5 7,.2 11 -6 0,.85 4 -5 0,1.3 0 -5 0,1.6 " + ZsFL };

    // ---- when and where
    public static readonly Dictionary<string, float> ZsEnds = new Dictionary<string, float> { ["now"] = 2.2f, ["stitch"] = 2.5f, ["boil"] = 3.7f, ["round"] = 2.7f, ["flip"] = 2.7f, ["slide"] = 2.1f, ["dog"] = 2.3f, ["swat"] = 2.5f, ["dump"] = 2.1f };
    public static readonly Dictionary<string, V2> ZsLookAt = new Dictionary<string, V2> { ["now"] = new V2(125f, 0f), ["stitch"] = new V2(125f, -10f), ["boil"] = new V2(105f, -8f), ["round"] = new V2(50f, -4f), ["flip"] = new V2(125f, 0f), ["slide"] = new V2(140f, 0f), ["dog"] = new V2(142f, -2f), ["swat"] = new V2(125f, 0f), ["dump"] = new V2(140f, 0f) };
    public static readonly Dictionary<string, V2> ZsAlly = new Dictionary<string, V2> { ["now"] = new V2(30f, 74f), ["stitch"] = new V2(62f, 72f), ["boil"] = new V2(46f, 66f), ["round"] = new V2(-60f, 88f), ["flip"] = new V2(92f, 14f), ["slide"] = new V2(296f, 46f), ["dog"] = new V2(26f, 76f), ["swat"] = new V2(-30f, 48f), ["dump"] = new V2(34f, 78f) };
    public static readonly Dictionary<string, V2[]> ZsFoes = new Dictionary<string, V2[]> {
      ["now"] = new[] { new V2(186f, -10f), new V2(236f, 34f) }, ["stitch"] = new[] { new V2(182f, 0f), new V2(262f, -56f), new V2(258f, 54f) }, ["boil"] = new[] { new V2(196f, -34f), new V2(226f, 18f), new V2(186f, 58f) }, ["round"] = new[] { new V2(150f, -64f), new V2(182f, 12f), new V2(138f, 78f), new V2(-112f, -26f) },
      ["flip"] = new[] { new V2(210f, -38f), new V2(248f, 16f), new V2(214f, 66f) }, ["slide"] = new[] { new V2(84f, -46f), new V2(152f, 48f), new V2(218f, -44f) }, ["dog"] = new[] { new V2(140f, -66f), new V2(246f, -58f), new V2(262f, 40f), new V2(150f, 66f) }, ["swat"] = new[] { new V2(292f, -74f), new V2(312f, 0f), new V2(292f, 74f) }, ["dump"] = new[] { new V2(96f, 0f), new V2(228f, -26f), new V2(246f, 32f) } };
    static float ZsPick(float none, params object[] by) { for (int i = 0; i < by.Length; i += 2) if ((string)by[i] == zsLook) return (float)by[i + 1]; return none; }
    public static float[] ZsStops => zsLook == "stitch" ? new[] { 1.3f, 0.05f } : zsLook == "boil" ? new[] { 2.37f, 0.06f } : zsLook == "flip" ? new[] { 0.55f, 0.04f } : zsLook == "dump" ? new[] { 0.97f, 0.09f } : new float[0];
    public static float[] ZsShakes => zsLook == "stitch" ? new[] { 1.3f, 6f } : zsLook == "boil" ? new[] { 1.9f, 2f, 2.1f, 3f, 2.37f, 8f } : zsLook == "round" ? new[] { 1.3f, 3f, 1.55f, 3f } : zsLook == "slide" ? new[] { 0.24f, 4f } : zsLook == "dog" ? new[] { 1.4f, 3f } : zsLook == "dump" ? new[] { 0.22f, 3f, 0.5f, 2f, 0.97f, 10f, 1.16f, 5f } : new float[0];
    public static V2 ZsBody(float t) {
      switch (zsLook) { case "stitch": return new V2(12f * RoS(t, 0.38f, 0.5f) + 18f * RoS(t, 0.85f, 0.97f), 0f); case "boil": return new V2(-26f * RoS(t, 0.7f, 2.3f), 0f); case "slide": return new V2(14f * RoS(t, 0.05f, 0.2f) + 236f * RoOut(t, 0.17f, 1.05f), 0f);
        case "dump": return new V2(50f * RoS(t, 0.08f, 0.22f), 0f); } return V2.Zero;
    }
    /// The way the body faces.
    public static float ZsAim(float t) {
      const float D = Mathf.Deg2Rad;
      if (zsLook == "round") { float a = Mathf.Lerp(0f, 42f, RoS(t, 0f, 0.1f)); a = Mathf.Lerp(a, -42f, RoS(t, 0.12f, 0.46f)); a = Mathf.Lerp(a, 44f, RoS(t, 0.6f, 0.94f)); a = Mathf.Lerp(a, 70f, RoS(t, 1.0f, 1.14f)); a = Mathf.Lerp(a, -360f, t < 1.18f ? 0f : 0.35f * RoL(t, 1.18f, 1.82f) + 0.65f * RoS(t, 1.18f, 1.82f)); return a * D; }
      if (zsLook == "boil") return 0.2f * Mathf.Sin(t * 2.6f) * (1f - RoS(t, 2.1f, 2.3f));
      if (zsLook == "flip") return t < 0.62f ? 0f : 0.16f * Mathf.Sin((t - 0.62f) * 5f) * (1f - RoS(t, 1.8f, 2f));
      if (zsLook == "swat") { float a = 0f; foreach (var s in ZsShots()) a = Mathf.Lerp(a, s.Dir, RoS(t, s.T - 0.05f, s.T - 0.005f)); return Mathf.Lerp(a, 0f, RoS(t, 1.5f, 1.65f)); }
      return 0f;
    }

    // ---- its rounds
    public struct ZsShot { public float T, Dir, Far, Z; public int Foe; public bool Green; }  // Far: how far it goes from its muzzle; Z: how high it ends; Foe: who it hits (-1: nobody)
    static List<ZsShot> zsShots; static readonly Dictionary<int, Vector3> zsFrom = new Dictionary<int, Vector3>(); const float ZsSpeed = 1050f;
    static V2 ZsGunAt(float t) => new V2(Mathf.Lerp(30f, 196f, RoOut(t, 0.17f, 0.36f)) - 170f * RoS(t, 1.38f, 1.54f), 0f);  // Walk the Dog: where the gun is
    static float ZsGunTurn(float t) => 24f * Mathf.Max(0f, t - 0.17f);
    public static List<ZsShot> ZsShots() {
      if (zsShots != null) return zsShots; var l = zsShots = new List<ZsShot>(); var foes = ZsFoes[zsLook];
      Action<float, float, float, int, bool> add = (at, dir, far, foe, green) => l.Add(new ZsShot { T = at, Dir = dir, Far = far, Foe = foe, Green = green, Z = 24f });
      Action<float, V2, float, float, float> seek = (at, from, dir, wide, miss) => { int on = -1; float best = 1e9f; for (int k = 0; k < foes.Length; k++) { V2 d = foes[k] - from; float off = Mathf.Abs(MathX.WrapPi(d.Angle - dir)); if (off < wide && d.Length < miss + 12f && d.Length < best) { best = d.Length; on = k; } } add(at, on < 0 ? dir : (foes[on] - from).Angle * 0.6f + (dir + MathX.Tau * Mathf.Round(((foes[on] - from).Angle - dir) / MathX.Tau)) * 0.4f, on < 0 ? miss : best - 38f, on, false); };
      switch (zsLook) {
        case "now": for (int b = 0; b < 4; b++) for (int i = 0; i < 5; i++) seek(0.1f + b * 0.4f + i * 0.045f, V2.Zero, 0.14f * (2f * RoH(b * 5 + i) - 1f), 0.1f, 330f); break;
        case "stitch": for (int i = 0; i < 18; i++) { int b = i < 5 ? 0 : i < 10 ? 1 : 2; float at = b == 0 ? 0.12f + 0.045f * i : b == 1 ? 0.55f + 0.045f * (i - 5) : 0.98f + 0.04f * (i - 10), z = b == 0 ? 9f : b == 1 ? 27f : 8f + 8.5f * (i - 10); l.Add(new ZsShot { T = at, Dir = 0.02f * (RoH(i) - 0.5f), Far = b == 0 ? 126f : b == 1 ? 118f : 98f, Foe = 0, Z = z }); } break;
        case "boil": for (float at = 0.14f; at < 2.16f; at += Mathf.Lerp(0.125f, 0.045f, RoL(at, 0.14f, 2f))) seek(at, V2.Zero, ZsAim(at) + 0.05f * (2f * RoH(l.Count) - 1f), 0.13f, 330f); break;
        case "round": for (int i = 0; i < 7; i++) { float a1 = 0.14f + 0.045f * i, a2 = 0.62f + 0.045f * i; seek(a1, V2.Zero, ZsAim(a1), 0.17f, 250f); } for (int i = 0; i < 7; i++) seek(0.62f + 0.045f * i, V2.Zero, ZsAim(0.62f + 0.045f * i), 0.17f, 250f); for (int i = 0; i < 20; i++) { float at = 1.24f + 0.027f * i; seek(at, V2.Zero, ZsAim(at), 0.2f, 210f); } break;
        case "flip": for (int i = 0; i < 20; i++) { float at = 0.72f + 0.06f * i, dir = ZsAim(at) + 0.03f; seek(at, V2.Zero, dir, 0.16f, 330f); var s = l[i]; s.Green = true; l[i] = s; } break;
        case "slide": for (int i = 0; i < 17; i++) { float at = 0.26f + 0.041f * i; V2 b = ZsBody(at); int k = b.X < 70f ? 0 : b.X < 150f ? 1 : 2; V2 d = foes[k] - b; l.Add(new ZsShot { T = at, Dir = d.Angle, Far = Mathf.Max(14f, d.Length - 34f), Foe = k, Z = 30f }); } break;
        case "dog": for (int i = 0; i < 30; i++) { float at = 0.38f + 0.033f * i; seek(at, new V2(196f, 0f), ZsGunTurn(at), 0.34f, 128f); } break;
        case "swat": for (int i = 0; i < 20; i++) { float at = 0.3f + 0.06f * i, dir = 0.85f * Mathf.Sin(i * 2.37f + 0.6f); l.Add(new ZsShot { T = at, Dir = dir, Far = 62f + 66f * RoH(i + 3), Foe = -1, Z = 24f }); } break;
        case "dump": for (int i = 0; i < 14; i++) l.Add(new ZsShot { T = 0.28f + 0.037f * i, Dir = 0.12f * (2f * RoH(i) - 1f), Far = 95f, Foe = 0, Z = 30f + 20f * RoH(i + 9) }); break;
      }
      return l;
    }
    static float ZsLands(ZsShot s) => s.T + (zsLook == "dump" ? 0f : s.Far / ZsSpeed);
    static float ZsHeat(float t) => zsLook == "boil" ? t < 2.3f ? RoS(t, 0.3f, 2f) : 1f - RoL(t, 2.4f, 2.9f) : zsLook == "swat" ? 0.4f * RoS(t, 0.2f, 1f) * (1f - RoL(t, 1.6f, 2f)) : zsLook == "dog" ? 0.6f * RoS(t, 0.3f, 1.2f) * (1f - RoL(t, 1.6f, 2f)) : 0f;

    // ---- the copies' hooks
    KtClip ZsClipOf(Player p, out float at) { at = smT; if (zsLook == null || p.Weapon.Id != WeaponId.BurstSmg) return ScClipOf(p, out at); return zsClip ?? (zsClip = new KtClip(ZsClips[zsLook])); }
    void ZsStand(Player p, bool on) { if (zsLook == null || p.Weapon.Id != WeaponId.BurstSmg) ScStand(p, on); else scFeet = 1f; }
    SdPose ZsPose(Player p, KtClip c, float t) {
      if (zsLook == null || c != zsClip) return ScPose(p, c, t);
      Func<int, Vector3> V = k => new Vector3(c.At(k, t, 0f), c.At(k + 1, t, 0f), c.At(k + 2, t, 0f)); float bend = c.At(KtLean, t, 0f) * Mathf.Deg2Rad;
      var q = new SdPose { R = V(KtHand), L = V(KtLeft), Yaw = c.At(KtBlade, t, 0f) * Mathf.Deg2Rad, Pitch = c.At(KtBlade + 1, t, 0f) * Mathf.Deg2Rad, On = c.At(KtGrip, t, 0f), Twist = c.At(KtTwist, t, 0f) * Mathf.Deg2Rad, Lean = bend / 1.35f, Nod = -0.5f * Mathf.Min(0f, bend) + 0.1f * bend, Crouch = c.At(KtCrouch, t, 0f) };
      float kick = 0f; if (zsLook != "dog") foreach (var s in ZsShots()) { float a = t - s.T; if (a >= 0f && a < 0.1f) kick += (1f - a / 0.1f) * (1f - a / 0.1f); } kick = Mathf.Min(1.5f, kick);
      float sh = ZsHeat(t) * (t < 2.2f ? 1f : 0f) * (zsLook == "boil" ? 0.7f : 0f); q.R += SdWay(q.Yaw, q.Pitch) * (-3.4f * kick) + new Vector3(0f, sh * Mathf.Sin(t * 131f), sh * Mathf.Cos(t * 157f)); q.Pitch += 0.09f * kick; q.Twist += 0.07f * kick; q.Lean -= 0.05f * kick;
      if (zsLook == "slide" && t > 0.2f && t < 1f) q.Look = 0.5f * q.Yaw; scFootR = V(KtFootR); scFootL = V(KtFootL); return q;
    }
    /// The gun, its barrels turning as fast as it fires; Walk the Dog: out on its strap.
    void ZsGun(float t0) {
      if (zsLook == null) { GnPut("BurstSmg"); GnPut("SmgBarrels", 14.8f, 0f, 2.2f, mSpinPhase + t0 * 0.5f); return; }
      float t = smT, heat = ZsHeat(t);
      if (zsLook == "dog" && t > 0.17f && t < 1.54f) { V2 d = ZsGunAt(t); float a = ZsGunTurn(t); gO = new Vector3(d.X, d.Y, 34f) / mU; gF = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f); gO -= gF * 7f; gS = new Vector3(-gF.y, gF.x, 0f); gU = Vector3.forward; }
      if (zsLook == "flip" && t > 0.55f) wpHot = ZsG.WithAlpha(0.55f * (1f - RoL(t, 2f, 2.4f)) * (t < 0.7f ? 1f : 0.55f)); GnPut("BurstSmg");
      if (heat > 0.02f) wpHot = ZsHot.Mix(Rgba.White, 0.5f * RoL(heat, 0.6f, 1f)).WithAlpha(0.95f * heat); GnPut("SmgBarrels", 14.8f, 0f, 2.2f, t * (zsLook == "boil" ? 8f + 22f * RoL(t, 0.2f, 2f) : 22f)); WpPlain();
    }
    void ZsHeld(Player p, Vector3 at) {
      if (zsLook == null || p.Weapon.Id != WeaponId.BurstSmg) { ScHeld(p, at); return; } if (zsClip == null || zsClip.At(TmCut, smT, 0f) < 0.5f) return; msGloss = 0.8f; bool up = smT > 0.3f;
      Vector3 m = at + new Vector3(2f, 1f, 1f), d = new Vector3(0.1f, 0f, 1f).normalized; MsLimb(m - d * 7f, m, 2.6f, 2.6f, up ? ZsRed : ZsG, 8); MsLimb(m, m + d * 7f, 2.6f, 2.6f, up ? ZsG : ZsRed, 8); MsLimb(m - d * 1.6f, m + d * 1.6f, 3.2f, 3.2f, ZsInk, 8);
    }

    // ---- the enemies
    /// Where foe k is (z: off the floor), and what of it is lit.
    public static Vector3 ZsFoe(int k, float t, out bool flash, out bool stun) {
      V2 s = ZsFoes[zsLook][k]; var p = new Vector3(s.X, s.Y, 0f); float fl = 99f; stun = false; Action<float> hit = at => { if (t >= at) fl = Mathf.Min(fl, t - at); };
      V2 push = V2.Zero; if (zsLook != "dump") foreach (var q in ZsShots()) if (q.Foe == k) { float h = ZsLands(q); hit(h); push += V2.FromAngle(q.Dir) * (1.7f * RoOut(t, h, h + 0.12f)); } p.x += push.X; p.y += push.Y;
      switch (zsLook) {
        case "stitch": if (k == 0) { p = new Vector3(p.x + 40f * RoOut(t, 1.3f, 1.75f), p.y, 30f * RoS(t, 1.06f, 1.34f) + 24f * RoOut(t, 1.32f, 1.46f) - 54f * RoS(t, 1.46f, 1.76f)); stun = t > 1.3f; } break;
        case "boil": { float h = 2.42f; V2 d = s.Normalized(); p.x += d.X * 26f * RoOut(t, h, h + 0.4f); p.y += d.Y * 26f * RoOut(t, h, h + 0.4f); break; }
        case "round": { float[] at = { 1.40f, 1.31f, 1.27f, 1.62f }; float h = at[k]; V2 d = s.Normalized(); if (t > h) p = RoFly(p, d * 44f, t, h + 0.02f, 26f, 0.45f); break; }
        case "slide": { float h = 0.27f + 0.2f * k; if (t > h) { p.z = 52f * Mathf.Sin(MathX.Pi * RoL(t, h + 0.05f, h + 0.65f)); p.x += 26f * RoL(t, h, h + 0.6f); p.y += (s.Y > 0f ? 22f : -22f) * RoOut(t, h, h + 0.6f); } stun = t > h + 0.65f; break; }
        case "dog": { float h = 1.42f; V2 d = (s - new V2(196f, 0f)).Normalized(); p.x += d.X * 12f * RoS(t, 0.4f, 1.3f); p.y += d.Y * 12f * RoS(t, 0.4f, 1.3f); stun = t > h; break; }
        case "dump": {
          float lift = 15f * RoS(t, 0.26f, 0.8f), jolt = 0f; foreach (var q in ZsShots()) if (t >= q.T && t < 0.9f) { jolt = 1f - RoL(t, q.T, q.T + 0.05f); if (k == 0) hit(q.T); }
          if (k == 0) { p.x += 3f * RoS(t, 0.2f, 0.26f) + 2.5f * jolt; p.z = lift * (1f - RoS(t, 0.97f, 1.2f)); hit(0.97f); p.x += 168f * RoOut(t, 0.97f, 1.5f); if (t > 0.97f) p.z += 30f * Mathf.Sin(MathX.Pi * RoL(t, 0.97f, 1.36f)); stun = t > 0.26f; }
          else { float h = 1.14f; hit(h); if (t > h) p = RoFly(p, new V2(58f, k == 1 ? -40f : 42f), t, h, 46f, 0.55f); stun = t > h; } break; }
      }
      flash = fl < 0.05f; return p;
    }

    // ---- health orbs knocked loose: when, from where, by whom picked up (0 you, 1 the ally), when
    public static float[][] ZsOrbs => zsLook == "now" ? new[] { new[] { 0.62f, 186f, -10f, 0f, 1.5f } } : zsLook == "stitch" ? new[] { new[] { 1.34f, 200f, 0f, 1f, 2.0f } } : zsLook == "round" ? new[] { new[] { 1.33f, 182f, 12f, 0f, 2.05f }, new[] { 1.64f, -112f, -26f, 1f, 2.2f } } : zsLook == "flip" ? new[] { new[] { 1.1f, 210f, -38f, 0f, 1.8f }, new[] { 1.6f, 248f, 16f, 1f, 2.1f } }
      : zsLook == "slide" ? new[] { new[] { 0.32f, 84f, -46f, 0f, 0.72f }, new[] { 0.52f, 152f, 48f, 0f, 0.95f }, new[] { 0.72f, 218f, -44f, 0f, 1.2f } } : zsLook == "dog" ? new[] { new[] { 0.7f, 140f, -66f, 1f, 1.5f }, new[] { 1.0f, 246f, -58f, 0f, 1.7f }, new[] { 1.2f, 150f, 66f, 1f, 1.8f } } : zsLook == "dump" ? new[] { new[] { 0.97f, 100f, -6f, 0f, 1.45f }, new[] { 0.98f, 104f, 8f, 1f, 1.55f }, new[] { 0.99f, 108f, 0f, 0f, 1.65f } } : new float[0][];
    public static V2 ZsOrbAt(int i, float t) { var o = ZsOrbs[i]; V2 a = new V2(o[1], o[2]), side = V2.FromAngle(RoH(i + 5) * MathX.Tau) * 24f; V2 lie = a + side * RoOut(t, o[0], o[0] + 0.3f), to = o[3] > 0.5f ? ZsAlly[zsLook] : ZsBody(t); return V2.Lerp(lie, to, Mathf.Pow(RoL(t, o[4] - 0.34f, o[4]), 2f)); }
    /// Everyone's heals: when, who (0 you, 1 the ally).
    public static float[] ZsHeals { get { var l = new List<float>(); foreach (var o in ZsOrbs) { l.Add(o[4]); l.Add(o[3]); } if (zsLook == "boil") l.AddRange(new[] { 2.42f, 0f, 2.46f, 1f }); if (zsLook == "flip") l.AddRange(new[] { 0.84f, 1f, 1.16f, 1f, 1.5f, 1f, 1.8f, 1f }); if (zsLook == "swat") l.AddRange(new[] { 0.95f, 1f, 1.3f, 0f, 1.75f, 1f }); return l.ToArray(); } }

    // ---- pieces
    static Rgba ZsMix(Rgba a, float al) => a.WithAlpha(Mathf.Clamp01(al));
    void ZsBall(Vector3 p, float r, Rgba c, float a) { if (r < 0.4f || a <= 0f) return; EfPuff(RoXY(p), p.z, r * 2.6f, ZsMix(c, 0.45f * a)); RoDisc(p, r, Rgba.White.WithAlpha(a), c.Mix(Rgba.White, 0.45f).WithAlpha(a), c.WithAlpha(a)); }
    void ZsTracer(Vector3 a, Vector3 b, float w, Rgba c) { EfStick(a, b, 0.6f, w * 2.3f, ZsMix(c, 0f), ZsMix(c, 0.4f)); EfStick(a, b, 0.4f, w, ZsMix(c, 0.15f), c); EfStick(Vector3.Lerp(a, b, 0.45f), b, 0.3f, w * 0.55f, ZsMix(ZsPale, 0f), Rgba.White); }
    void ZsFlash(Vector3 at, Vector3 d, float a, float big, Rgba tint) {
      if (a < 0f || a > 0.05f) return; float f = 1f - a / 0.05f; Vector3 x = new Vector3(-d.y, d.x, 0f); EfPuff(RoXY(at), at.z, 11f * big * (0.5f + 0.5f * f), ZsMix(tint, 0.6f * f + 0.2f)); EfStick(at, at + d * (19f * big), 6f * big * f + 1f, 0.5f, ZsFire, ZsMix(tint, 0.3f));
      for (int k = -1; k <= 1; k += 2) { EfStick(at, at + (d * 0.5f + x * (0.8f * k)) * (11f * big), 3.4f * big * f, 0.4f, ZsFire, ZsMix(tint, 0.2f)); EfStick(at, at + (d * 0.5f + new Vector3(0f, 0f, 0.7f * k)) * (10f * big), 3f * big * f, 0.4f, ZsFire, ZsMix(tint, 0.2f)); }
    }
    void ZsSpark(Vector3 at, Vector3 d, float a, int seed, Rgba c, float big = 1f) {
      if (a < 0f || a > 0.16f) return; float k = a / 0.16f, f = 1f - k; ZsBall(at, 4.5f * big * f, c, f);
      for (int i = 0; i < 6; i++) { Vector3 e = (RoFace(RoH(seed + i) * MathX.Tau) - d * 0.5f).normalized; float far = (9f + 17f * RoH(seed + i + 40)) * big * RoOut(k, 0f, 1f); Vector3 p = at + e * far, q = at + e * (far * 0.45f); p.z = Mathf.Max(1f, p.z); q.z = Mathf.Max(1f, q.z); EfStick(q, p, 0.4f, 2.4f * big * f, ZsMix(c, 0.2f), i % 2 == 0 ? ZsPale : c); }
    }
    void ZsBrassAt(Vector3 at, float aim, float a, int seed) {
      if (a < 0f || a > 0.55f) return; V2 side = V2.FromAngle(aim + 1.3f + 0.7f * RoH(seed)); float far = (46f + 30f * RoH(seed + 3)) * a / 0.55f, z = at.z + 95f * a - 420f * a * a; if (z < 1f) z = 1f + Mathf.Abs(4f * Mathf.Sin(a * 20f)); float g = seed + a * 26f; Vector3 p = new Vector3(at.x - 14f * Mathf.Cos(aim) + side.X * far, at.y - 14f * Mathf.Sin(aim) + side.Y * far, z), d = RoFace(g) * 2.4f; EfStick(p - d, p + d, 2f, 2f, ZsMix(ZsBrass, 1f - RoL(a, 0.4f, 0.55f)), ZsMix(ZsFire, 1f - RoL(a, 0.4f, 0.55f)));
    }
    void ZsPuffs(V2 c, float r, float a, float life, int seed, Rgba col, float z, float up, int n = 14) { if (a < 0f || a > life) return; float k = a / life; for (int i = 0; i < n; i++) { V2 d = V2.FromAngle((i + 0.6f * RoH(seed + i)) * MathX.Tau / n); EfPuff(c + d * (r * (0.25f + 0.75f * RoOut(k, 0f, 1f)) * (0.75f + 0.4f * RoH(seed + i + 30))), z + up * k * RoH(seed + i + 60), r * (0.1f + 0.13f * k) * (0.8f + 0.5f * RoH(seed + i + 90)), ZsMix(col, col.A * (1f - k))); } }
    void ZsMagAt(Vector3 w, float over) { float g = over; Vector3 u = RoFace(g); EfStick(w - u * 8f, w, 5.4f, 5.4f, ZsRed, ZsRed); EfStick(w, w + u * 8f, 5.4f, 5.4f, ZsG, ZsG); EfStick(w - u * 1.8f, w + u * 1.8f, 6.6f, 6.6f, ZsInk, ZsInk); }

    void DrawSmgMock(float t0) {
      if (zsLook == null) return; float t = smT; Player me = game.Me; var shots = ZsShots(); V2 body = zsHome + ZsBody(t);
      if (zsLook == "boil") ZsBoil(t); if (zsLook == "round") ZsRound(t); if (zsLook == "slide") ZsSlide(t); if (zsLook == "dog") ZsDog(t); if (zsLook == "swat") ZsSwat(t); if (zsLook == "dump") ZsDump(t); if (zsLook == "flip") ZsFlip(t); if (zsLook == "stitch") ZsStitch(t);
      for (int i = 0; i < shots.Count; i++) {
        var s = shots[i]; float a = t - s.T; if (a < 0f) continue; Vector3 at;
        if (!zsFrom.TryGetValue(i, out at)) { V2 tip; float z; if (zsLook == "dog") { V2 g = zsHome + ZsGunAt(s.T) + V2.FromAngle(ZsGunTurn(s.T)) * 22f; at = new Vector3(g.X, g.Y, 37f); } else if (GunTipOf(me, 1, out tip, out z)) at = new Vector3(tip.X, tip.Y, z); else at = new Vector3(body.X + 30f * Mathf.Cos(s.Dir), body.Y + 30f * Mathf.Sin(s.Dir), 28f); zsFrom[i] = at; }
        Rgba c = ZsG; Vector3 to = new Vector3(at.x + s.Far * Mathf.Cos(s.Dir), at.y + s.Far * Mathf.Sin(s.Dir), s.Z); if (s.Foe < 0) to.z = zsLook == "swat" ? 24f : at.z; else { bool f0, f1; Vector3 e = ZsFoe(s.Foe, ZsLands(s), out f0, out f1); V2 on = zsHome + new V2(e.x, e.y); on -= (on - RoXY(at)).Normalized() * 8f; to = new Vector3(on.X, on.Y, zsLook == "stitch" && i < 10 ? s.Z : e.z + (zsLook == "stitch" ? 8f + 3.6f * (i - 10) : 24f)); } Vector3 d = (to - at).normalized; float far = (to - at).magnitude, run = a * ZsSpeed + 10f, len = s.Green ? 74f : 48f, w = s.Green ? 4.6f : 3.4f;
        if (run - len < far && zsLook != "dump") { Vector3 h = at + d * Mathf.Min(run, far), b = at + d * Mathf.Clamp(run - len, 0f, far); if ((h - b).magnitude > 1f) ZsTracer(b, h, w, c); }
        ZsFlash(at, d, a, zsLook == "boil" ? 0.8f + 0.7f * ZsHeat(t) : 0.9f, s.Green ? ZsG : ZsHot); if (zsLook != "dog" || i % 2 == 0) ZsBrassAt(at, s.Dir, a, i);
        if (s.Foe >= 0 || zsLook == "swat") ZsSpark(to, d, a - far / ZsSpeed, i * 11, s.Green || zsLook == "swat" ? ZsG : ZsFire, zsLook == "stitch" && i >= 10 ? 1.5f : 1f);
      }
      var hl = ZsHeals; for (int i = 0; i < hl.Length; i += 2) RoHealed(hl[i + 1] > 0.5f ? zsHome + ZsAlly[zsLook] : body, t - hl[i], 13 * i);
    }

    // ---- Fire
    void ZsStitch(float t) {
      bool f0, f1; Vector3 e = ZsFoe(0, t, out f0, out f1); V2 f = zsHome + new V2(e.x - 11f, e.y); for (int i = 0; i < 8; i++) { float a = t - (1.07f + 0.04f * i); if (a < 0f || a > 0.55f) continue; float k = 1f - RoL(a, 0.3f, 0.55f); Vector3 p = Ro(f, e.z + 7f + 4.4f * i); EfStick(p + new Vector3(0f, -6f, -2f), p + new Vector3(0f, 6f, 2f), 2.6f, 2.6f, ZsMix(ZsG, k), ZsMix(ZsPale, k)); if (i > 0) EfStick(p, p - new Vector3(0f, 0f, 4.4f), 1.6f, 1.6f, ZsMix(ZsPale, k), ZsMix(ZsG, k)); }  // the seam up its front
      ZsPop(zsHome + new V2(182f, 0f), 58f, 46f, t - 1.31f, 3);
    }
    /// Green light going off, off the floor.
    void ZsPop(V2 c, float z, float r, float a, int seed) {
      if (a < 0f || a > 0.4f) return; float k = a / 0.4f, f = 1f - k; EfPuff(c, z, r * 0.75f * f, ZsMix(ZsG, 0.55f * f)); ZsBall(Ro(c, z), r * 0.3f * f, ZsG, f); RoHoop(Ro(c, z), r * RoOut(k, 0f, 1f), 0f, MathX.Pi / 2f - 0.64f, 4f * f + 0.4f, ZsMix(ZsG, f), 28); for (int i = 0; i < 14; i++) { Vector3 d = RoFace((i + RoH(seed + i)) * MathX.Tau / 14f); float o = RoOut(k, 0f, 1f); EfStick(Ro(c, z) + d * (r * 0.7f * o), Ro(c, z) + d * (r * (0.9f + 0.6f * RoH(seed + i + 20)) * o), 3f * f, 0.4f, ZsPale, ZsMix(ZsG, f)); }
    }
    void ZsBoil(float t) {
      V2 b = zsHome + ZsBody(t); float heat = ZsHeat(t); V2 tip; float z; if (!GunTipOf(game.Me, 1, out tip, out z)) { tip = b; z = 30f; }
      if (t < 2.3f) { for (int s = -1; s <= 1; s += 2) ZsSkid(b + new V2(s > 0 ? -14f : 12f, s * 8f), 26f * RoS(t, 0.7f, 2.3f), 1f); for (int i = 0; i < 7; i++) { float u = MathX.Fmod(RoH(i) + t * 1.7f, 1f); if (heat > 0.25f) EfPuff(tip + new V2(-14f + 9f * RoH(i + 9), 6f * RoH(i + 4) - 3f), z + 4f + 34f * u, 3f + 7f * u, new Rgba(0.85f, 0.95f, 0.88f, 0.5f * heat * Mathf.Sin(u * MathX.Pi))); } }
      if (heat > 0.05f && t < 2.9f) EfPuff(tip, z, 13f * heat, ZsMix(ZsHot, 0.35f * heat));
      float g = t - 2.37f; if (g < 0f) return; float life = 0.95f, k = Mathf.Clamp01(g / life), f = 1f - k, e = RoOut(g, 0f, 0.4f); const float R = 115f;
      if (f > 0f) {
        EfBegin(b); EfDown(); FanGradient(b, R * e, ZsMix(ZsG, 0.5f * f), ZsMix(ZsG, 0.14f * f), 44); Arc(b, R * e, 3.4f, ZsMix(ZsPale, 0.95f * f), 56); EfUp(); EfWave(b, R * e, 30f * (1f - RoL(g, 0f, 0.5f)) + 3f, ZsMix(ZsG, 0.85f * f), 48); EfEnd();
        ZsPuffs(b, R, g, 1.0f, 7, new Rgba(0.82f, 1f, 0.88f, 0.6f), 10f, 30f, 20); ZsPuffs(b, R * 0.62f, g - 0.04f, 0.9f, 77, new Rgba(0.92f, 1f, 0.94f, 0.6f), 22f, 50f, 14);
      }
      for (int i = 0; i < 16 && g < 0.7f; i++) { float u = RoH(i + 3) * 0.14f, a = g - u * 2.6f; if (a < 0f || a > 0.36f) continue; float q = a / 0.36f; V2 d = V2.FromAngle(RoH(i + 50) * MathX.Tau); Vector3 o = Ro(tip, z), p = o + new Vector3(d.X * 34f * q, d.Y * 34f * q, 78f * RoOut(q, 0f, 1f)); EfPuff(RoXY(p), p.z, 6f + 16f * q, new Rgba(0.9f, 1f, 0.94f, 0.75f * (1f - q))); }  // the whistle of steam off the barrels
      if (g < 0.2f) { EfPuff(tip, z, 34f * (1f - g / 0.2f), ZsMix(ZsPale, 0.95f)); }
    }
    void ZsSkid(V2 to, float len, float a) { if (len < 1f) return; EfBegin(to); EfDown(); Line(to, to + new V2(len, 0f), 3.4f, ZsInk.WithAlpha(0.5f * a)); EfUp(); EfEnd(); EfPuff(to, 3f, 5f, ZsDust.WithAlpha(0.3f * a)); }
    void ZsRound(float t) {
      V2 b = zsHome; for (int j = 0; j < 3; j++) { float from = j == 0 ? 0.14f : j == 1 ? 0.62f : 1.2f, to = j == 0 ? 0.44f : j == 1 ? 0.92f : 1.8f, end = Mathf.Min(t, to), f = 1f - RoL(t, to, to + 0.22f); if (t < from || f <= 0f) continue; float r = 46f, keep = j == 2 ? 0.2f : 0.16f, s0 = Mathf.Max(from, end - keep); Vector3 q = default(Vector3); for (int i = 0; i <= 16; i++) { float u = i / 16f, a = ZsAim(Mathf.Lerp(s0, end, u)); Vector3 n = Ro(b + V2.FromAngle(a) * (r + 14f), 33f); if (i > 0) { EfStick(q, n, 11f * u * f, 11f * u * f, ZsMix(ZsG, 0.35f * u * f), ZsMix(ZsG, 0.35f * u * f)); EfStick(q, n, 3f * u * f, 3f * u * f, ZsMix(ZsPale, u * f), ZsMix(ZsPale, u * f)); } q = n; } }  // the muzzle's way round
      float g = t - 1.2f; if (g > 0f && g < 0.95f) { float f = 1f - RoL(g, 0.6f, 0.95f); EfBegin(b); EfDown(); Arc(b, 210f * RoOut(g, 0f, 0.25f), 2.6f, ZsMix(ZsG, 0.75f * f), 64); Circle(b, 210f * RoOut(g, 0f, 0.25f), ZsMix(ZsG, 0.07f * f), 56); EfUp(); EfEnd(); ZsPuffs(b, 44f, g, 0.8f, 5, ZsDust.WithAlpha(0.5f), 4f, 10f, 12); }
    }

    // ---- Alt
    void ZsFlip(float t) {
      V2 b = zsHome; if (t > 0.25f && t < 0.446f) { float u = RoL(t, 0.25f, 0.446f); Vector3 p = new Vector3(b.X + 19f, b.Y - 10f, 35f + 17f * Mathf.Sin(MathX.Pi * u)); ZsMagAt(p, MathX.Pi / 2f + MathX.Pi * 3f * u); }
      ZsPop(b + new V2(20f, 4f), 27f, 24f, t - 0.55f, 9); V2 al = zsHome + ZsAlly["flip"]; foreach (var s in ZsShots()) { float a = t - (s.T + 0.075f); if (a < 0f || a > 0.22f) continue; float k = a / 0.22f; RoHoop(Ro(al, 26f), 16f + 12f * k, MathX.Pi / 2f, MathX.Pi / 2f, 2.6f * (1f - k), ZsMix(ZsG, 0.9f * (1f - k)), 20); }  // each round through them
    }
    void ZsSlide(float t) {
      V2 b = zsHome + ZsBody(t); float on = RoL(t, 0.22f, 0.3f) * (1f - RoL(t, 1.5f, 1.9f)); float x0 = 40f, x1 = Mathf.Min(ZsBody(t).X, 246f); if (on > 0f && x1 > x0) { V2 m = zsHome + new V2(x0, 0f), n = zsHome + new V2(x1, 0f); EfBegin(b); EfDown(); for (int s = -1; s <= 1; s += 2) { V2 o = new V2(0f, s * 7f); VQuad(m + o - new V2(0f, 3f), ZsMix(ZsG, 0f), m + o + new V2(0f, 3f), ZsMix(ZsG, 0f), n + o + new V2(0f, 3f), ZsMix(ZsG, 0.75f * on), n + o - new V2(0f, 3f), ZsMix(ZsG, 0.75f * on)); } EfUp(); EfEnd(); }
      if (t > 0.24f && t < 1.05f) { float v = 1f - RoL(t, 0.6f, 1.05f); for (int i = 0; i < 16; i++) { float u = MathX.Fmod(RoH(i) + t * 3.2f, 1f), s = i % 2 == 0 ? 1f : -1f; Vector3 p = Ro(b + new V2(-12f - 46f * u * v, s * (8f + 16f * u * RoH(i + 8))), 2f + 22f * u * (1f - u) * 2f * RoH(i + 20)); EfStick(p + new Vector3(12f * v, 0f, -1f), p, 2.4f * (1f - u), 0.4f, ZsFire, ZsMix(ZsHot, 0.4f)); } for (int i = 0; i < 9; i++) { float u = MathX.Fmod(RoH(i + 60) + t * 1.9f, 1f); EfPuff(b + new V2(-16f - 60f * u * v, 26f * (RoH(i + 70) - 0.5f)), 4f + 9f * u, 5f + 9f * u, ZsDust.WithAlpha(0.4f * (1f - u) * v)); } }
    }
    void ZsDog(float t) {
      if (t < 0.17f || t > 1.56f) return; Player me = game.Me; V2 g = zsHome + ZsGunAt(t); Vector3 hand = new Vector3(zsHome.X + zsClip.At(KtHand, t, 0f) * HeroUnit(me), zsHome.Y + zsClip.At(KtHand + 1, t, 0f) * HeroUnit(me), zsClip.At(KtHand + 2, t, 0f) * HeroUnit(me)), e = Ro(g, 40f), q = hand; float tight = t < 0.36f || t > 1.34f ? 0f : 1f, on = RoL(t, 0.34f, 0.44f) * (1f - RoL(t, 1.34f, 1.44f));
      for (int i = 1; i <= 18; i++) { float u = i / 18f; Vector3 n = Vector3.Lerp(hand, e, u) + new Vector3(0f, 4f * tight * Mathf.Sin(u * 9f - t * 24f) * Mathf.Sin(u * MathX.Pi), (-9f * tight + 3f * tight * Mathf.Sin(u * 12f - t * 30f)) * Mathf.Sin(u * MathX.Pi)); EfStick(q, n, 3.2f, 3.2f, ZsInk, ZsInk); EfStick(q + new Vector3(0f, 0f, 0.6f), n + new Vector3(0f, 0f, 0.6f), 1.3f, 1.3f, ZsMix(ZsG, 0.9f), ZsMix(ZsG, 0.9f)); q = n; }  // the strap
      EfBegin(g); EfDown(); Circle(g, 24f, ZsInk.WithAlpha(0.35f), 24); if (on > 0f) { Circle(g, 125f, ZsMix(ZsG, 0.08f * on), 48); Arc(g, 125f, 2.6f, ZsMix(ZsG, 0.85f * on), 60); } EfUp(); EfEnd();
      if (on > 0f) for (int k = 0; k < 2; k++) RoHoop(Ro(g, 36f), 27f + 5f * k, ZsGunTurn(t) + k * 2f, 0f, 3.4f - k, ZsMix(k == 0 ? ZsPale : ZsG, 0.75f * on), 24, 0.6f);
      if (t > 1.38f) EfStick(Ro(g + new V2(60f * (1f - RoL(t, 1.5f, 1.56f)), 0f), 36f), Ro(g, 36f), 0.6f, 12f, ZsMix(ZsG, 0f), ZsMix(ZsG, 0.7f));
    }
    void ZsSwat(float t) {
      V2 b = zsHome; float on = RoL(t, 0.12f, 0.26f) * (1f - RoL(t, 1.5f, 1.75f)); if (on > 0f) { EfBegin(b); EfDown(); FanGradient(b, 190f, ZsMix(ZsG, 0.2f * on), ZsMix(ZsG, 0.05f * on), 32, -1.05f, 2.1f); Arc(b, 190f, 3f, ZsMix(ZsG, 0.9f * on), 40, -1.05f, 2.1f); for (int s = -1; s <= 1; s += 2) Line(b + V2.FromAngle(1.05f * s) * 24f, b + V2.FromAngle(1.05f * s) * 190f, 2f, ZsMix(ZsG, 0.6f * on)); EfUp(); EfEnd(); }
      var shots = ZsShots(); for (int i = 0; i < shots.Count; i++) { var s = shots[i]; float at = ZsLands(s) + 0.01f, a = t - at; V2 meet = b + V2.FromAngle(s.Dir) * (s.Far + 32f); if (a < 0f) continue; if (a < 0.26f) { float k = a / 0.26f; ZsBall(Ro(meet, 24f), 7f * (1f - k), k < 0.35f ? ZsRed : ZsG, 1f); RoHoop(Ro(meet, 24f), 6f + 17f * RoOut(k, 0f, 1f), 0f, MathX.Pi / 2f - 0.64f, 3f * (1f - k), ZsMix(k < 0.35f ? ZsRed : ZsG, 1f - k), 18); }
        V2 who = i % 3 == 0 ? b : b + ZsAlly["swat"]; float u = RoL(a, 0.12f, 0.62f); if (u <= 0f || u >= 1f) continue; Func<float, Vector3> way = q => { float v = Mathf.Pow(Mathf.Clamp01(q), 1.7f); V2 p = V2.Lerp(meet, who, v); return Ro(p, 24f + 26f * Mathf.Sin(MathX.Pi * v) * (0.5f + RoH(i))); }; for (int j = 0; j < 5; j++) EfStick(way(u - 0.045f * (j + 1)), way(u - 0.045f * j), 4f - 0.75f * (j + 1), 4f - 0.75f * j, ZsMix(ZsG, 0.8f - 0.16f * (j + 1)), ZsMix(ZsG, 0.8f - 0.16f * j)); ZsBall(way(u), 3.6f, ZsG, 1f); }  // what's left of it, a drop of health
    }
    /// Swat's enemy shots: where shot i is, false once it's shot down.
    public static bool ZsIn(int i, float t, out V2 at, out V2 vel) { var s = ZsShots()[i]; float meet = ZsLands(s) + 0.01f; V2 to = V2.FromAngle(s.Dir) * (s.Far + 32f); int k = s.Dir < -0.35f ? 0 : s.Dir > 0.35f ? 2 : 1; V2 from = ZsFoes["swat"][k] - new V2(22f, 0f); vel = (to - from).Normalized() * 260f; at = to - vel * (meet - t); return t < meet && (at - from).Dot(vel) > 0f; }
    void ZsDump(float t) {
      if (t > 0.28f && t < 0.9f) foreach (var s in ZsShots()) { float a = t - s.T; if (a < 0f || a > 0.14f) continue; bool f, st; Vector3 at = ZsFoe(0, s.T, out f, out st); V2 c = zsHome + new V2(at.x + 12f, at.y); Vector3 o = Ro(c, 26f + at.z), d = new Vector3(Mathf.Cos(s.Dir * 2.4f), Mathf.Sin(s.Dir * 2.4f), 0.3f * (RoH((int)(s.T * 999f)) - 0.3f)); ZsTracer(o + d * (900f * Mathf.Max(0f, a - 0.05f)), o + d * (900f * a + 8f), 3.4f * (1f - a / 0.14f) + 1f, ZsG); }  // out of its back
      ZsPop(zsHome + new V2(104f, 0f), 34f, 30f, t - 0.97f, 31); float g = t - 0.97f; if (g > 0f && g < 0.4f) { bool f, st; Vector3 at = ZsFoe(0, t, out f, out st), was = ZsFoe(0, Mathf.Max(0.97f, t - 0.09f), out f, out st); for (int i = 0; i < 6; i++) { float y = 9f * (RoH(i) - 0.5f) * 3f, z = 10f + 34f * RoH(i + 7); EfStick(Ro(zsHome + new V2(was.x, y), was.z + z), Ro(zsHome + new V2(at.x - 10f, y), at.z + z), 0.5f, 5f * (1f - g / 0.4f), ZsMix(ZsPale, 0f), ZsMix(ZsPale, 0.7f)); } }
      RoPop(Ro(zsHome + new V2(222f, 0f), 30f), 40f, t - 1.14f); ZsPuffs(zsHome + new V2(222f, 0f), 60f, t - 1.14f, 0.7f, 15, ZsDust.WithAlpha(0.5f), 5f, 20f);
    }
  }
}
static partial class Shot {
  static bool SmgClip(string name, Action frame) {
    var env = Environment.GetEnvironmentVariable("SMGMOCK"); if (env == null) return false;
    var q = env.Split(','); string look = q[0]; int every = q.Length > 1 ? int.Parse(q[1]) : 1, n = 0; var inv = System.Globalization.CultureInfo.InvariantCulture; const BindingFlags inst = BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance; var g = host.Game; g.Bot = false;
    g.Enemies.Clear(); g.Bullets.Clear(); g.Zones.Clear(); g.Orbs.Clear(); g.Coins.Clear(); g.Loots.Clear(); g.Patches.Clear(); g.Props.Clear(); g.Minions.Clear(); g.Effects.Clear(); g.RoomsUp = false; g.Layout = LayoutId.Open; g.LayoutAge = 5f;
    V2 home = new V2(640f, 460f); foreach (var p in g.Players.Values) { p.Stats = new Stats(); p.AegisT = 0f; foreach (var sl in p.Slots) sl.Id = AbilityId.None; if (p != me) p.Pos = p.Disp = new V2(150f, 820f); }
    me.Kit = Kit.Soldier; me.Role = Role.Healer; me.Def = Defs.Get(Role.Healer); me.Weapon = Defs.WeaponOf(WeaponId.BurstSmg); me.MaxHp = me.Def.Hp; me.Pos = me.Disp = home; me.Aim = 0f; me.SmgBurst = true;
    var ally = g.Players.Values.First(p => p != me); ally.Kit = Kit.Elementalist; ally.Role = Role.Dps; ally.Def = Defs.Get(Role.Dps); ally.Weapon = Defs.WeaponOf(WeaponId.ArcLightning); ally.MaxHp = ally.Def.Hp;
    ArenaApp.zsLook = look; ArenaApp.zsHome = home; var spots = ArenaApp.ZsFoes[look]; var foes = new List<Enemy>(); V2 mate = home + ArenaApp.ZsAlly[look]; var spawn = typeof(Game).GetMethod("SpawnBullet", inst);
    foreach (var s in spots) { var e = (Enemy)typeof(Game).GetMethod("SpawnEnemyAt", inst).Invoke(g, new object[] { EnemyType.Grunt, home + s, 0f, 0, false }); e.SpawnT = 0f; e.Spawning = false; e.Pos = e.Disp = home + s; e.Facing = MathX.Pi; e.Hp = e.MaxHp = 1e6f; foes.Add(e); }
    var set = new Action<string, object>((k, v) => typeof(ArenaApp).GetField(k, f2).SetValue(app, v)); V2 cam = home + ArenaApp.ZsLookAt[look]; Input.mousePosition = new Vector3(-400f, 360f, 0f); float zoom = float.Parse(Environment.GetEnvironmentVariable("SMGZOOM") ?? (look == "round" ? "3.1" : look == "swat" ? "3.1" : look == "slide" || look == "dog" ? "3.3" : "3.6"), inv);
    var stops = ArenaApp.ZsStops; Func<float, float> script = real => { float t = real; for (int i = 0; i < stops.Length; i += 2) if (t > stops[i]) t = Mathf.Max(stops[i], t - stops[i + 1]); return t; }; float len = ArenaApp.ZsEnds[look]; for (int i = 1; i < stops.Length; i += 2) len += stops[i]; var steps = new List<string>(); float was = 0f; var heals = ArenaApp.ZsHeals; var reds = new Dictionary<int, Bullet>();
    for (int i = -60; i < len * 60f; i++) {
      float real = Mathf.Max(0f, i / 60f), t = script(real), dt = i <= 0 ? 1f / 60f : Mathf.Max(0f, t - was); was = t; ArenaApp.smT = t; g.State = MatchState.Fighting; g.Effects.Clear(); me.InvulnT = 0f; me.Flash = 0f; me.Pos = me.Disp = home + ArenaApp.ZsBody(t); me.Aim = ArenaApp.ZsAim(t); me.AimAt = me.Pos + V2.FromAngle(me.Aim) * 220f;
      ally.Pos = ally.Disp = mate; ally.Aim = 0f; ally.InvulnT = 0f; ally.Flash = 0f; int mine = 0, theirs = 0; for (int k = 0; k < heals.Length; k += 2) if (t > heals[k]) { if (heals[k + 1] > 0.5f) theirs++; else mine++; } ally.Hp = ally.MaxHp * Mathf.Min(1f, 0.4f + 0.15f * theirs); me.Hp = me.MaxHp * Mathf.Min(1f, 0.55f + 0.15f * mine);
      for (int k = 0; k < foes.Count; k++) { var e = foes[k]; bool fl, st; Vector3 at = ArenaApp.ZsFoe(k, t, out fl, out st);
        e.Pos = e.Disp = home + new V2(at.x, at.y); e.Facing = look == "round" && k == 3 ? 0f : MathX.Pi; e.StunT = st ? 0.3f : 0f; e.FireT = 99f; e.AirFrom = 0f; e.AirMax = 0.96f; e.AirT = at.z <= 0.3f ? 0f : 0.96f * (1f - Mathf.Asin(Mathf.Clamp01(at.z / 60.8f)) / MathX.Pi); e.Flash = fl ? 0.1f : 0f; }
      g.Orbs.Clear(); var orbs = ArenaApp.ZsOrbs; for (int k = 0; k < orbs.Length; k++) if (t >= orbs[k][0] && t < orbs[k][4]) { V2 at = home + ArenaApp.ZsOrbAt(k, t); g.Orbs[900 + k] = new Orb { Id = 900 + k, Pos = at, Disp = at, Life = 6f }; }
      if (look == "swat") for (int k = 0; k < ArenaApp.ZsShots().Count; k++) { V2 at, vel; bool on = ArenaApp.ZsIn(k, t, out at, out vel); Bullet b; if (on && !reds.TryGetValue(k, out b)) reds[k] = b = (Bullet)spawn.Invoke(g, new object[] { Defs.SmallShot, home + at, vel, 0f, 9f, 5f, 0, false, 0f }); if (reds.TryGetValue(k, out b)) { if (on) { b.Pos = home + at; b.Vel = vel; } else g.Bullets.Remove(b.Id); } }
      Time.time += dt; Time.unscaledTime += dt; Time.deltaTime = Time.unscaledDeltaTime = dt; Time.frameCount++; V2 shake = V2.Zero; var sh = ArenaApp.ZsShakes; for (int k = 0; k < sh.Length; k += 2) { float a = t - sh[k]; if (a >= 0f && a < 0.25f) shake += V2.FromAngle(real * 95f + k) * (sh[k + 1] * (1f - a / 0.25f) * 0.6f); }
      set("camZoom", zoom); set("camFocus", (Environment.GetEnvironmentVariable("SMGBODY") == "1" ? me.Pos + new V2(6f, -10f) : cam) + shake); set("tdLean", V2.Zero); set("aimLine", false); set("trauma", 0f);
      if (i >= 0 && i % every == 0) { GpuRecord(name + "-" + n++.ToString("000"), true, frame); steps.Add(Environment.GetEnvironmentVariable("SMGLABEL") == "1" ? t.ToString("0.00", inv) : ""); } else { Graphics.Card = (m, x, y, z) => { }; frame(); Graphics.Card = null; }
      GL.Tris.Clear(); GUI.Log.Clear();
    }
    File.WriteAllLines(name + ".steps", steps); Console.Error.WriteLine("{0} frames", n); Environment.Exit(0); return true;
  }
}
