using System; using System.Collections.Generic; using System.IO; using System.Linq; using System.Reflection; using Arena; using UnityEngine;
// ORBMOCK=<look>[,<every>] (GPU=1 VIEW=3d; orbmock.sh runs it): the Radiant Orb's rework acted out by the real figure, ally and enemies in the real arena, with the game's 3D
// draw code (Docs/RadiantOrbRework.md says what each look is). A mockup: no rules are played. Fire: today, keep, noon, stars. Alt: flare (today's), nova, step, lasso, split, rise.
// The game has none of this: orbmock.sh compiles copies of WorldRenderer.cs and SpellMoves.cs that call DrawOrbMock and RoPlay.
namespace Arena {
  public partial class ArenaApp {
    public static string roLook; public static float roT; public static V2 roHome; static KtClip roClip;
    static readonly Rgba RoCore = new Rgba(1f, 1f, 0.9f), RoHot = new Rgba(1f, 0.87f, 0.42f), RoMid = new Rgba(1f, 0.68f, 0.18f), RoDeep = new Rgba(1f, 0.42f, 0.08f), RoHeal = new Rgba(0.45f, 1f, 0.55f);
    static float RoS(float t, float a, float b) { float u = Mathf.Clamp01((t - a) / (b - a)); return u * u * (3f - 2f * u); }
    static float RoL(float t, float a, float b) => Mathf.Clamp01((t - a) / (b - a));
    static float RoOut(float t, float a, float b) { float u = 1f - RoL(t, a, b); return 1f - u * u * u; }
    static float RoH(int i) => Hash01(i * 7 + 3);
    static V2 RoXY(Vector3 v) => new V2(v.x, v.y);
    static Vector3 Ro(V2 p, float z) => new Vector3(p.X, p.Y, Mathf.Max(0.5f, z));
    static Vector3 RoAt(float x, float y, float z) => new Vector3(roHome.X + x, roHome.Y + y, Mathf.Max(0.5f, z));
    /// A way in the plane that faces the camera.
    static Vector3 RoFace(float a) => new Vector3(Mathf.Cos(a), -0.6f * Mathf.Sin(a), 0.8f * Mathf.Sin(a));

    // ---- what the body does (SpellClips.cs's language)
    static readonly Dictionary<string, string> RoClips = new Dictionary<string, string> {
      ["keep"] = "h 0 14 7 28,.1 6 16 32,.17 -7 19 42,.24 24 4 46,.32 24 -8 28,.48 10 12 26,.6 10 16 26,.7 2 22 24,.95 8 16 26,1.12 4 15 24,1.28 -5 10 57,1.36 -6 9 57,1.43 23 5 46,1.5 21 7 13,1.95 19 8 14,2.3 14 7 27"
        + "|l 0 12 -10 24,.14 17 -10 42,.24 2 -20 24,.48 6 -14 26,.6 0 8 28,.65 4 3 30,.71 25 -12 34,.8 12 -28 38,1 8 -16 28,1.12 4 -16 24,1.28 -5 -8 57,1.36 -6 -7 57,1.43 23 -4 46,1.5 21 -6 13,1.95 19 -7 14,2.3 12 -10 24"
        + "|w 0 0,.16 34,.25 -30,.45 -10,.6 -42,.71 32,.88 20,1.12 0|n 0 4,.16 -9,.25 20,.5 4,.71 15,1 2,1.12 14,1.3 -22,1.36 -22,1.48 42,1.95 34,2.3 3|c 0 2,.16 4,.25 5,.6 6,.71 3,.95 3,1.12 9,1.24 0,1.48 11,1.95 9,2.3 2"
        + "|u 1.12 0,1.3 25,1.38 25,1.48 0|F 0 0,.16 0,.24 1,1.2 0,1.36 1,1.5 2,1.95 2,2.3 0|g .16 10,.3 0,1.15 8,1.32 16,1.48 -8|R .1 0 6,.16 -7 8,.25 7 7,.6 -3 7,.71 -8 8,1.1 -4 7,1.3 -8 6,1.5 8 9,1.95 8 9|L .1 5 -6,.16 8 -6,.25 -6 -7,.6 2 -7,.71 10 -6,1.1 5 -6,1.3 -3 -6,1.5 -8 -8,1.95 -8 -8|Q 0 .3,.22 1,1.6 1,2 .2",
      ["noon"] = "h 0 14 6 26,.12 13 6 15,.32 14 8 50,.6 14 11 53,1.1 15 5 55,1.5 14 13 53,1.86 11 9 57,1.98 -1 10 59,2.07 22 8 32,2.14 20 9 11,2.6 18 9 13,2.95 14 7 26|l 0 12 -8 24,.12 13 -6 15,.32 13 -8 50,.6 12 -11 53,1.1 12 -15 53,1.5 13 -7 55,1.86 9 -9 57,1.98 -2 -9 59,2.07 22 -7 32,2.14 20 -8 11,2.6 18 -8 13,2.95 11 -10 24"
        + "|F 0 0,1.86 0,1.94 -1,2.08 -1,2.14 2,2.6 2,2.95 0|c 0 2,.12 9,.32 -1,1.86 0,1.98 -2,2.14 12,2.6 9,2.95 2|n 0 4,.12 22,.32 -12,1.86 -12,1.98 -20,2.14 42,2.6 34,2.95 3|g .12 -8,.35 24,1.9 26,2.14 -8|u .2 0,.32 5,.44 0,1.9 0,1.99 7,2.13 0|w .4 0,.8 -8,1.2 10,1.7 -5"
        + "|R .1 5 8,.5 -4 8,1.95 -4 8,2.14 8 9,2.6 8 9|L .1 -4 -7,.5 4 -8,1.95 4 -8,2.14 -8 -8,2.6 -8 -8|Q 0 .4,.2 1,2.3 1,2.7 .2",
      ["stars"] = "h 0 14 7 28,.08 2 20 34,.18 25 -4 34,.32 14 8 28,.62 0 20 24,.72 26 4 30,.9 8 14 26,1.1 -4 18 46,1.22 25 2 40,1.36 6 33 34,1.44 4 34 34,1.55 22 2 32,1.9 22 2 32,2.05 6 31 42,2.5 6 28 38,2.9 14 7 26"
        + "|l 0 12 -10 24,.3 2 -20 34,.4 -2 -20 38,.46 25 0 34,.62 12 -12 28,.86 0 -20 22,.98 25 -8 30,1.15 10 -12 26,1.36 6 -33 34,1.44 4 -34 34,1.55 22 -2 32,1.9 22 -2 32,2.05 6 -31 42,2.5 6 -28 38,2.9 11 -10 24"
        + "|w 0 0,.08 24,.18 -26,.38 -34,.47 26,.62 28,.73 -24,.86 -28,.98 24,1.1 26,1.22 -20,1.4 0|n 0 3,.18 12,.46 12,.72 14,.98 14,1.22 18,1.4 -8,1.55 16,1.9 18,2.05 -14,2.9 2|c 0 2,.18 4,.46 4,.72 6,.98 5,1.22 6,1.4 1,1.55 7,1.9 8,2.05 -1,2.9 2"
        + "|F 0 1,1.4 3,1.95 3,2.05 1,2.6 0|s .18 -5,.46 5,.72 -6,.98 6,1.22 -5,1.45 0|u 1.94 0,2.06 6,2.2 0|g 1.5 0,2.05 16|R 0 0 6,.2 7 7,.46 -6 7,.72 7 8,.98 -6 7,1.22 8 7,1.55 -4 9|L 0 4 -6,.2 -6 -6,.46 7 -7,.72 -7 -7,.98 7 -7,1.22 -7 -7,1.55 5 -9|Q 0 .6,.1 1,2.3 1,2.7 .2",
      ["nova"] = "h 0 22 6 32,.12 27 10 34,.24 14 14 32,.5 10 6 26,.86 9 4 24,.93 4 36 42,1.4 4 34 40,1.8 14 7 26|l 0 22 -6 32,.12 27 -10 34,.24 14 -14 32,.5 10 -6 26,.86 9 -4 24,.93 4 -36 42,1.4 4 -34 40,1.8 11 -10 24"
        + "|F 0 1,.12 1,.22 -1,.86 -1,.93 1,1.8 0|n 0 10,.12 14,.24 4,.5 28,.86 36,.94 -20,1.4 -12,1.8 2|c 0 3,.24 5,.86 11,.94 -2,1.4 0,1.8 2|g .5 -12,.86 -14,.94 22,1.4 14|u .88 0,.97 8,1.12 0|w .24 0,.5 -10,.86 -16,.94 0|R .1 6 7,.25 -9 8,1.4 -8 9|L .1 -6 -7,.25 8 -7,1.4 7 -9|Q 0 1,1.3 1,1.7 .2",
      ["step"] = "h 0 14 7 28,.07 -8 17 34,.16 26 2 36,.3 20 6 32,.38 6 14 24,.46 27 6 32,.54 27 6 32,.62 6 34 24,.95 4 33 26,1.4 14 7 26|l 0 12 -10 24,.07 18 -10 34,.16 0 -20 24,.3 8 -14 24,.38 -4 -16 22,.46 -10 -14 22,.54 -10 -14 22,.62 14 -8 8,.95 14 -8 8,1.4 11 -10 24"
        + "|w 0 0,.07 32,.16 -30,.3 0,.46 -20,.54 -20,.62 24,.95 20,1.4 0|n 0 3,.07 -8,.16 18,.38 28,.46 40,.54 40,.62 34,.95 26,1.4 2|c 0 2,.16 5,.38 10,.46 2,.54 2,.62 12,.95 9,1.4 2|p .38 0,.46 30,.54 30,.62 0|u .4 0,.46 12,.54 12,.62 0|F 0 1,.6 2,1.2 0"
        + "|R 0 0 6,.07 -7 7,.16 7 7,.38 9 6,.46 -14 4 5,.54 -14 4 5,.62 -9 9 0,.95 -9 9 0|L 0 4 -6,.07 8 -6,.16 -6 -7,.38 -9 -6,.46 -16 -4 8,.54 -16 -4 8,.62 10 -8 0,.95 10 -8 0|g .46 14,.62 -4,1 6|Q 0 .4,.1 1,1 1,1.4 .2",
      ["lasso"] = "h 0 14 7 28,.1 8 14 52,.2 -4 10 56,.3 4 0 57,.4 9 12 56,.5 -8 16 52,.6 27 2 36,.78 26 4 26,.92 24 5 26,1.0 4 14 24,1.5 6 13 22,1.68 24 4 28,1.8 -8 18 34,1.9 -8 20 36,2.3 14 7 26|l 0 12 -10 24,.2 12 -16 28,.5 18 -10 34,.6 0 -20 22,.85 20 -2 26,1.0 8 6 23,1.5 9 5 21,1.68 20 0 26,1.8 -4 6 30,1.9 -5 6 31,2.3 11 -10 24"
        + "|w 0 0,.2 -12,.35 12,.5 34,.6 -30,.92 -10,1.02 34,1.5 38,1.68 -6,1.8 56,1.95 54,2.3 0|n 0 2,.3 -6,.5 -12,.6 24,.92 16,1.02 -10,1.5 -8,1.68 18,1.82 -14,2.3 2|c 0 2,.5 1,.6 6,1.02 8,1.5 9,1.68 5,1.82 9,2.3 2|F 0 -1,2 -1,2.3 0|s .2 6,.35 -6,.5 4,.6 0"
        + "|R .5 -8 7,.6 8 7,1.02 -9 9,1.8 -12 8|L .5 7 -7,.6 -7 -7,1.02 9 -7,1.8 8 -8|g .3 18,.6 0|e 0 1,1.9 1,2.2 .2|E 0 .3,1 1,1.9 1,2.2 .2",
      ["split"] = "h 0 14 7 28,.16 -10 16 30,.28 -11 17 30,.36 27 4 30,1.4 26 4 30,1.8 14 7 26|l 0 12 -10 24,.12 24 -6 32,.28 24 -6 32,.36 -2 -18 24,.5 18 -3 27,1.4 18 -3 27,1.8 11 -10 24|w 0 0,.16 40,.28 44,.36 -28,1.4 -20,1.8 0|n 0 3,.28 -6,.36 24,.6 18,1.4 20,1.8 2|c 0 2,.28 6,.36 7,1.4 8,1.8 2"
        + "|F 0 1,1.4 1,1.8 0|R .16 -9 8,.36 -10 9,1.4 -10 9|L .16 7 -7,.36 11 -7,1.4 11 -7|e 0 .3,.28 1,1.4 1,1.7 .2|E 0 1,.3 .4,.5 1,1.4 1,1.7 .2",
      ["rise"] = "h 0 14 7 26,.14 14 12 7,.26 14 12 6,.56 6 22 50,.74 2 20 57,.8 0 18 57,.92 27 8 34,1.4 26 9 32,1.9 14 7 26|l 0 12 -10 24,.14 14 -12 7,.26 14 -12 6,.56 6 -22 50,.74 2 -20 57,.8 0 -18 57,.92 27 -8 34,1.4 26 -9 32,1.9 11 -10 24"
        + "|F 0 0,.74 0,.88 1,1.5 1,1.9 0|c 0 2,.14 11,.26 11,.6 -1,.78 -1,.92 7,1.4 6,1.9 2|n 0 4,.14 34,.26 34,.56 -8,.78 -20,.92 28,1.4 20,1.9 2|g .14 -10,.6 24,.78 26,.92 2|u .5 0,.72 9,.8 9,.9 0|R .2 6 8,.8 -5 8,.92 -10 9,1.4 -10 9|L .2 -4 -8,.8 4 -8,.92 11 -8,1.4 11 -8|Q 0 .3,.14 1,1.4 1,1.8 .2" };

    /// SpellMoves.cs, in place of CmWatch: this look's move, at its own time; the orb is over its palm only while the look says so.
    bool RoPlay(Player p, CmBody b, float now) {
      if (roLook == null || roLook == "today" || roLook == "flare") return false;
      if (roClip == null) roClip = new KtClip(CmBoth(RoClips[roLook]));
      if (p.Weapon.Id != WeaponId.RadiantOrb) return false;
      b.Clip = roClip; b.El = CmEl.Light; b.Move = CmMove.Flare; b.Cast = false; b.At = now - roT; b.Out = 0.3f; b.Hold = CmHold.None; Array.Copy(b.Rest, b.From, KtN);
      b.Gone = roT > RoEnd - 0.45f ? now - (roT - (RoEnd - 0.45f)) : now; return true;
    }

    // ---- when and where
    public static float RoEnd => roLook == "today" ? 2.6f : roLook == "flare" ? 1.9f : roLook == "keep" ? 2.7f : roLook == "noon" ? 3.3f : roLook == "stars" ? 3.2f : roLook == "nova" ? 2.1f : roLook == "step" ? 2.2f : roLook == "lasso" ? 2.7f : roLook == "split" ? 2.3f : 2.6f;
    public static float[] RoStops => roLook == "keep" ? new[] { 0.24f, 0.03f, 0.36f, 0.03f, 0.71f, 0.04f, 0.84f, 0.03f, 1.5f, 0.08f } : roLook == "noon" ? new[] { 2.14f, 0.09f } : roLook == "stars" ? new[] { 1.96f, 0.05f } : roLook == "nova" ? new[] { 0.92f, 0.09f } :
      roLook == "step" ? new[] { 0.6f, 0.08f } : roLook == "lasso" ? new[] { 1.0f, 0.05f, 1.86f, 0.06f } : roLook == "split" ? new[] { 0.36f, 0.05f } : roLook == "rise" ? new[] { 0.92f, 0.05f } : new float[0];
    public static float[] RoShakes => roLook == "keep" ? new[] { 0.24f, 2f, 0.36f, 2f, 0.71f, 3f, 0.84f, 2f, 1.5f, 8f } : roLook == "noon" ? new[] { 2.14f, 10f } : roLook == "stars" ? new[] { 1.96f, 6f } : roLook == "nova" ? new[] { 0.94f, 11f } : roLook == "step" ? new[] { 0.6f, 7f } :
      roLook == "lasso" ? new[] { 1.0f, 4f, 1.86f, 7f } : roLook == "split" ? new[] { 0.36f, 5f } : roLook == "rise" ? new[] { 0.92f, 7f } : new float[0];
    /// The body's own way.
    public static V2 RoBody(float t) => new V2(roLook == "step" ? 255f * RoS(t, 0.44f, 0.58f) : roLook == "keep" ? 16f * RoS(t, 1.14f, 1.46f) : roLook == "lasso" ? -14f * RoS(t, 1.7f, 1.84f) : roLook == "nova" ? -10f * RoOut(t, 0.92f, 1.15f) : roLook == "split" ? -8f * RoL(t, 0.36f, 1.4f) : 0f, 0f);
    public static readonly Dictionary<string, V2> RoLookAt = new Dictionary<string, V2> { ["today"] = new V2(140f, 0f), ["flare"] = new V2(125f, 0f), ["keep"] = new V2(150f, -14f), ["noon"] = new V2(118f, -34f), ["stars"] = new V2(140f, 0f), ["nova"] = new V2(120f, -8f), ["step"] = new V2(130f, 0f), ["lasso"] = new V2(125f, -8f), ["split"] = new V2(172f, 0f), ["rise"] = new V2(150f, -14f) };
    public static readonly Dictionary<string, V2> RoAlly = new Dictionary<string, V2> { ["today"] = new V2(150f, 74f), ["flare"] = new V2(120f, 72f), ["keep"] = new V2(118f, 76f), ["noon"] = new V2(128f, 74f), ["stars"] = new V2(186f, 34f), ["nova"] = new V2(112f, 84f), ["step"] = new V2(-26f, 50f), ["lasso"] = new V2(70f, 80f), ["split"] = new V2(205f, 78f), ["rise"] = new V2(116f, 62f) };
    /// When the ally is healed.
    public static float[] RoHeals => roLook == "keep" ? new[] { 1.1f, 1.52f } : roLook == "noon" ? new[] { 1.3f, 1.6f, 2.16f } : roLook == "stars" ? new[] { 1.4f, 1.7f, 1.98f } : roLook == "nova" ? new[] { 1f } : roLook == "step" ? new[] { 0.5f, 0.9f, 1.3f } : roLook == "lasso" ? new[] { 1.95f } : roLook == "split" ? new[] { 0.45f, 0.8f, 1.15f } : roLook == "rise" ? new[] { 1.03f } : new float[0];
    public static readonly Dictionary<string, V2[]> RoFoes = new Dictionary<string, V2[]> {
      ["today"] = new[] { new V2(200f, -44f), new V2(262f, -8f), new V2(214f, 26f) }, ["flare"] = new[] { new V2(175f, -44f), new V2(235f, -6f), new V2(188f, 34f) }, ["keep"] = new[] { new V2(170f, -42f), new V2(236f, 32f), new V2(292f, -22f) },
      ["noon"] = new[] { new V2(160f, -46f), new V2(214f, 2f), new V2(262f, 48f), new V2(236f, -52f) }, ["stars"] = new[] { new V2(210f, -36f), new V2(262f, 4f), new V2(228f, 58f), new V2(140f, -30f) }, ["nova"] = new[] { new V2(150f, -74f), new V2(285f, -50f), new V2(300f, 46f), new V2(200f, 78f) },
      ["step"] = new[] { new V2(225f, -62f), new V2(312f, -26f), new V2(290f, 58f), new V2(196f, 40f) }, ["lasso"] = new[] { new V2(170f, -52f), new V2(268f, -40f), new V2(280f, 34f), new V2(188f, 50f) },
      ["split"] = new[] { new V2(230f, -92f), new V2(285f, -34f), new V2(300f, 36f) }, ["rise"] = new[] { new V2(180f, -70f), new V2(230f, -6f), new V2(286f, -52f), new V2(262f, 62f) } };
    static Vector3 RoFly(Vector3 at, V2 by, float t, float t0, float high, float over = 0.5f) => at + new Vector3(by.X, by.Y, 0f) * RoOut(t, t0, t0 + over) + new Vector3(0f, 0f, high * Mathf.Sin(MathX.Pi * RoL(t, t0, t0 + over * 0.9f)));
    /// Where foe k is (z: off the floor), and what of it is lit.
    public static Vector3 RoFoe(int k, float t, out bool flash, out bool stun) {
      V2 s = RoFoes[roLook][k]; var p = new Vector3(s.X, s.Y, 0f); float fl = 99f; stun = false; Func<V2, V2> from = c => { var d = s - c; return d.Length < 1f ? new V2(1f, 0f) : d.Normalized(); };
      Action<float> hit = at => { if (t >= at) fl = Mathf.Min(fl, t - at); };
      switch (roLook) {
        case "keep": { float[][] on = { new[] { 0.36f }, new[] { 0.46f, 0.84f }, new[] { 0.94f } }; foreach (float h in on[k]) { hit(h); p.x += 11f * RoOut(t, h, h + 0.15f); } hit(1.5f); p = RoFly(p, from(new V2(236f, 0f)) * 50f, t, 1.5f, 48f); break; }
        case "noon": { V2 c = RoPool(t); float R = RoPoolR(t); if (t > 0.62f && t < 2f && (s - c).Length < R + 8f && MathX.Fmod(t + k * 0.05f, 0.2f) < 0.06f) fl = 0f; hit(2.14f); p = RoFly(p, from(RoPool(2.14f)) * 56f, t, 2.14f, 56f); break; }
        case "stars": { for (int i = 0; i < 5; i++) if ((RoStar[i] - s).Length < 48f) hit(RoStarAt[i] + 0.12f); if (t > 1.42f && t < 1.9f && MathX.Fmod(t + k * 0.04f, 0.16f) < 0.05f && k < 3) fl = 0f; if (k < 3) { hit(1.96f); p = RoFly(p, V2.Zero, t, 1.96f, 58f, 0.6f); } else { hit(0.42f); p.x -= 26f * RoOut(t, 1.42f, 1.7f); } break; }
        case "nova": { V2 c = new V2(210f, 0f), d = s - c; float pull = RoS(t, 0.26f, 0.86f) * 0.68f; p = new Vector3(c.X + d.X * (1f - pull), c.Y + d.Y * (1f - pull), 5f * RoS(t, 0.3f, 0.8f) * (t < 0.94f ? 1f : 0f)); stun = t > 0.4f && t < 0.94f; hit(0.94f); if (t >= 0.94f) { p.z = 0f; p = RoFly(p, from(c) * 96f, t, 0.94f, 60f, 0.6f); } break; }
        case "step": hit(0.6f); p = RoFly(p, from(new V2(262f, 0f)) * 54f, t, 0.6f, 40f); break;
        case "lasso": { V2 c = new V2(226f, 0f), d = s - c; float pull = RoS(t, 0.9f, 1.02f) * 0.6f; p = new Vector3(c.X + d.X * (1f - pull), c.Y + d.Y * (1f - pull), 0f); if (t > 1.02f && t < 1.72f) { p.x += 1.6f * Mathf.Sin(t * 31f + k * 2f); p.y += 1.4f * Mathf.Cos(t * 27f + k); } hit(1.0f); stun = t > 1.0f; p.x -= 92f * RoS(t, 1.7f, 1.86f); p.z = 26f * Mathf.Sin(MathX.Pi * RoL(t, 1.7f, 1.86f)); hit(1.86f); if (t > 1.86f) p = RoFly(p, d.Normalized() * 34f, t, 1.86f, 22f, 0.4f); break; }
        case "split": if (t > 0.42f && t < 1.36f) { if (MathX.Fmod(t + k * 0.05f, 0.16f) < 0.05f) fl = 0f; } p.x += 34f * RoL(t, 0.42f, 1.36f); p.y += (s.Y > 0f ? 10f : -10f) * RoL(t, 0.42f, 1.36f); break;
        case "rise": { float at = 0.92f + (s.X - 20f) / 620f; hit(at); stun = t > at; p = RoFly(p, new V2(70f, 0f), t, at, 52f, 0.6f); break; }
      }
      flash = fl < 0.1f; return p;
    }

    // ---- pieces
    void RoGlow(V2 c, float r, float a) { EfBegin(c); EfDown(); FanGradient(c, r, RoMid.WithAlpha(a), RoMid.WithAlpha(0f), 32); EfUp(); EfEnd(); }
    /// The orb: a small sun with a corona of rays and two turning hoops.
    void RoSun(Vector3 p, float r, float t, float a = 1f, bool hoops = true) { if (t < 0.12f) r *= 0.45f + 0.55f * t / 0.12f;
      if (r < 0.6f || a <= 0f) return; V2 c = RoXY(p); RoGlow(c, r * 4.2f + 16f, 0.42f * a * Mathf.Clamp01(1.3f - p.z / 150f));
      EfPuff(c, p.z, r * 2.5f, RoMid.WithAlpha(0.34f * a)); EfPuff(c, p.z, r * 1.6f, RoHot.WithAlpha(0.6f * a));
      for (int i = 0; i < 12; i++) { float an = i * MathX.Tau / 12f + t * 1.3f, len = r * (1.5f + (i % 2 == 0 ? 0.55f : 0.15f) + 0.18f * Mathf.Sin(t * 11f + i * 2f)); Vector3 d = RoFace(an); EfStick(p + d * (r * 0.8f), p + d * len, r * 0.34f, 0.4f, RoHot.WithAlpha(a), RoMid.WithAlpha(0.5f * a)); }
      RoDisc(p, r * 1.05f, new Rgba(1f, 0.97f, 0.78f, a), RoHot.WithAlpha(a), new Rgba(1f, 0.74f, 0.24f, a));
      if (hoops) for (int k = 0; k < 2; k++) RoHoop(p, r * (1.75f + 0.3f * k), t * (2.6f - k * 4.4f), 0.5f + 0.35f * k, 1.7f, RoCore.WithAlpha(0.85f * a), 22);
    }
    /// A ball that shines by itself: no shadow side, brightest in its middle.
    void RoDisc(Vector3 p, float r, Rgba mid, Rgba body, Rgba rim) {
      EfSolidAt(RoXY(p)); Vector3 at = EfCam(p); Color a = EfInk(mid), b = EfInk(body), c = EfInk(rim); const int n = 20;
      for (int i = 0; i < n; i++) { V2 u = V2.FromAngle(i * MathX.Tau / n), v = V2.FromAngle((i + 1) * MathX.Tau / n); Vector3 u3 = new Vector3(u.X, u.Y, 0f) * r, v3 = new Vector3(v.X, v.Y, 0f) * r; EfTriCam(at, at + u3 * 0.45f, at + v3 * 0.45f, a, a, a); EfQuadCam(at + u3 * 0.45f, at + u3 * 0.8f, at + v3 * 0.8f, at + v3 * 0.45f, a, b, b, a); EfQuadCam(at + u3 * 0.8f, at + u3, at + v3, at + v3 * 0.8f, b, c, c, b); }
      EfSolidDone();
    }
    /// A shaft of light: soft sides, and a round foot that fades into the floor.
    void RoShaft(V2 at, float w, float h, Rgba col, float top = 0f, float z0 = 0f) {
      if (col.A <= 0.01f) return; EfSolidAt(at); const int n = 12; Color none = EfInk(col.WithAlpha(0f)); Vector3 hi0 = EfCam(Ro(at, z0 + h)) - EfCam(Ro(at, z0));
      for (int i = 0; i < n; i++) {
        float a = -1f + 2f * i / n, b = -1f + 2f * (i + 1) / n, sa = Mathf.Sqrt(1f - a * a), sb = Mathf.Sqrt(1f - b * b); Color ca = EfInk(col.WithAlpha(col.A * sa * sa * sa)), cb = EfInk(col.WithAlpha(col.A * sb * sb * sb)), ta = EfInk(col.WithAlpha(col.A * top * sa)), tb = EfInk(col.WithAlpha(col.A * top * sb));
        Vector3 la = EfCam(Ro(at + new V2(a * w * 0.5f, 0f), z0 + 1f)), lb = EfCam(Ro(at + new V2(b * w * 0.5f, 0f), z0 + 1f)), fa = EfCam(Ro(at + new V2(a * w * 0.5f, sa * w * 0.5f), z0 + 1f)), fb = EfCam(Ro(at + new V2(b * w * 0.5f, sb * w * 0.5f), z0 + 1f));
        EfQuadCam(la, la + hi0, lb + hi0, lb, ca, ta, tb, cb); EfQuadCam(la, fa, fb, lb, ca, none, none, cb);
      }
      EfSolidDone();
    }
    /// A hoop round `p`, tipped by `tip` (0 level), turned by `turn`.
    void RoHoop(Vector3 p, float r, float turn, float tip, float w, Rgba col, int segs, float part = 1f) {
      V2 u = V2.FromAngle(turn), v = u.Orthogonal(); float ct = Mathf.Cos(tip), st = Mathf.Sin(tip); Vector3 q = default(Vector3);
      for (int i = 0; i <= segs; i++) { float a = MathX.Tau * part * i / segs; V2 f = u * (Mathf.Cos(a) * r) + v * (Mathf.Sin(a) * r * ct); Vector3 n = p + new Vector3(f.X, f.Y, Mathf.Sin(a) * r * st); n.z = Mathf.Max(0.6f, n.z); if (i > 0) EfStick(q, n, w, w, col, col); q = n; }
    }
    /// Where it has just been, `len` s of it.
    void RoTrail(Func<float, Vector3> way, float t, float t0, float len, float w) {
      Vector3 q = way(t); const int n = 14; for (int i = 1; i <= n; i++) { float u = i / (float)n, at = Mathf.Max(t0, t - len * u); Vector3 p = way(at); if ((p - q).sqrMagnitude > 0.5f) { EfStick(q, p, w * (1f - u + 1f / n), w * (1f - u), RoMid.WithAlpha(0.6f * (1f - u + 1f / n)), RoDeep.WithAlpha(0.5f * (1f - u))); EfStick(q, p, w * 0.45f * (1f - u + 1f / n), w * 0.45f * (1f - u), RoCore.WithAlpha(0.9f * (1f - u)), RoHot.WithAlpha(0.7f * (1f - u))); } q = p; }
      for (int i = 0; i < 16; i++) { float u = RoH(i + 70), at = t - 0.45f * u; if (at < t0) continue; Vector3 p = way(at); V2 d = V2.FromAngle(RoH(i + 20) * MathX.Tau); RoMote(p + new Vector3(d.X, d.Y, RoH(i) - 0.7f) * (5f + 26f * u), 2.3f * (1f - u), 1f - u); }
    }
    void RoMote(Vector3 p, float s, float a) { if (a <= 0f || s < 0.2f) return; p.z = Mathf.Max(1f, p.z); for (int k = 0; k < 2; k++) { Vector3 d = RoFace(k * MathX.Pi / 2f + p.x) * (s * 1.7f); EfStick(p - d, p + d, s * 0.7f, s * 0.7f, RoCore.WithAlpha(a), RoHot.WithAlpha(a)); } }
    /// Light going off on the floor.
    void RoBurst(V2 at, float R, float age, int seed, float pillar = 0f) {
      if (age < 0f || age > 0.95f) return; float e = RoOut(age, 0f, 0.32f), k = RoL(age, 0f, 0.42f), f = 1f - RoL(age, 0.1f, 0.95f);
      EfBegin(at); EfDown(); FanGradient(at, R, RoHot.WithAlpha(0.75f * f), RoMid.WithAlpha(0.12f * f), 40); if (k < 1f) Arc(at, R * e, 6f * (1f - k) + 1.5f, RoCore.WithAlpha(1f - k), 56); Arc(at, R, 2f, RoHot.WithAlpha(0.8f * f), 56); EfUp();
      if (k < 1f) { EfWave(at, R * e, 46f * (1f - k) + 5f, RoHot.WithAlpha(0.9f * (1f - k)), 52); EfWave(at, R * 0.62f * e, 70f * (1f - k), RoMid.WithAlpha(0.7f * (1f - k)), 44); } EfEnd();
      if (age < 0.22f) { float q = age / 0.22f; EfDome(at, R * (0.35f + 0.6f * RoOut(q, 0f, 1f)), R * (0.3f + 0.45f * RoOut(q, 0f, 1f)), RoHot.WithAlpha(0.65f * (1f - q))); EfPuff(at, 20f, R * 0.5f * (0.6f + 0.6f * q), RoCore.WithAlpha(0.95f * (1f - q))); }
      for (int i = 0; i < 16; i++) { float an = (i + 0.7f * RoH(i + seed)) * MathX.Tau / 16f, up = 0.15f + 0.75f * RoH(i + seed + 40), far = R * (0.75f + 0.5f * RoH(i + seed + 80)); if (k >= 1f) break; V2 d = V2.FromAngle(an); Func<float, Vector3> o = u => Ro(at + d * (far * u), 12f + far * 0.55f * up * u); EfStick(o(e * (0.2f + 0.75f * k)), o(e), 5f * (1f - k), 0.6f, RoCore.WithAlpha(1f - k), RoMid.WithAlpha(0.8f * (1f - k))); }
      for (int i = 0; i < 26; i++) { float an = RoH(i + seed + 9) * MathX.Tau, sp = R * (0.5f + 1.1f * RoH(i + seed + 31)), life = 0.45f + 0.5f * RoH(i + seed + 57); if (age > life) continue; float u = age / life; RoMote(Ro(at + V2.FromAngle(an) * (sp * (1f - (1f - u) * (1f - u))), 14f + (90f * RoH(i + seed + 77)) * u * (1.5f - u)), 2.8f * (1f - 0.6f * u), 1f - u); }
      if (pillar > 0f && age < 0.6f) { float q = 1f - RoL(age, 0.08f, 0.6f); RoShaft(at, R * 1.1f * q + 6f, pillar, RoHot.WithAlpha(0.6f * q)); RoShaft(at, R * 0.5f * q + 3f, pillar * 1.2f, RoCore.WithAlpha(0.9f * q)); }
    }
    /// The ally healed: a green ring climbing it, crosses rising.
    void RoHealed(V2 at, float age, int seed) {
      if (age < 0f || age > 0.9f) return; float k = age / 0.9f, a = 1f - RoL(k, 0.5f, 1f); EfBegin(at); EfDown(); Circle(at, 26f, RoHeal.WithAlpha(0.28f * a), 24); Arc(at, 26f, 2.4f, RoHeal.WithAlpha(0.9f * a), 32); EfUp(); EfEnd(); EfWave(at, 23f, 30f, RoHeal.WithAlpha(0.45f * a), 26, 0f, MathX.Tau, 0f); RoHoop(Ro(at, 4f + 46f * RoOut(k, 0f, 1f)), 21f, 0f, 0f, 2.2f, RoHeal.WithAlpha(a * (1f - k)), 22);
      for (int i = 0; i < 6; i++) { float an = RoH(i + seed) * MathX.Tau; Vector3 p = Ro(at + V2.FromAngle(an) * (13f + 9f * RoH(i + seed + 5)), 8f + (40f + 26f * RoH(i + seed + 11)) * k); float s = 4.2f; EfStick(p - RoFace(0f) * s, p + RoFace(0f) * s, 2.6f, 2.6f, RoHeal.WithAlpha(a), RoHeal.WithAlpha(a)); EfStick(p - RoFace(MathX.Pi / 2f) * s, p + RoFace(MathX.Pi / 2f) * s, 2.6f, 2.6f, RoHeal.WithAlpha(a), RoHeal.WithAlpha(a)); }
    }
    /// A clap of light where a hand meets the orb, or the orb an enemy.
    void RoPop(Vector3 p, float r, float age) {
      if (age < 0f || age > 0.2f) return; float k = age / 0.2f; EfPuff(RoXY(p), p.z, r * 0.9f * (1f - k), RoHot.WithAlpha(0.95f)); RoHoop(p, r * (0.5f + 1.3f * RoOut(k, 0f, 1f)), 0f, MathX.Pi / 2f - 0.64f, 3f * (1f - k) + 0.4f, RoHot.WithAlpha(1f - k), 20);
      for (int i = 0; i < 9; i++) { Vector3 d = RoFace(i * MathX.Tau / 9f + p.x); EfStick(p + d * (r * (0.5f + 1.2f * k)), p + d * (r * (0.9f + 1.9f * RoOut(k, 0f, 1f))), 3f * (1f - k), 0.4f, RoCore.WithAlpha(1f - k), RoMid.WithAlpha(1f - k)); }
    }
    /// A rod of light, glow and core.
    void RoRay(Vector3 a, Vector3 b, float w, float al, Rgba col) { EfStick(a, b, w * 2.4f, w * 2.4f, col.WithAlpha(0.3f * al), col.WithAlpha(0.3f * al)); EfStick(a, b, w, w, col.Mix(Rgba.White, 0.25f).WithAlpha(0.95f * al), col.Mix(Rgba.White, 0.25f).WithAlpha(0.95f * al)); EfStick(a, b, w * 0.4f, w * 0.4f, Rgba.White.WithAlpha(al), Rgba.White.WithAlpha(al)); }

    // ---- Fire
    static readonly float[][] RoKeepWay = { new[] { 0f, 12f, 6f, 30f, 0f }, new[] { 0.16f, 12f, 6f, 52f, 8f }, new[] { 0.24f, 21f, 4f, 40f, 0f }, new[] { 0.36f, 170f, -42f, 24f, 0f }, new[] { 0.46f, 238f, 32f, 26f, 12f }, new[] { 0.67f, 23f, -9f, 30f, 34f }, new[] { 0.71f, 23f, -9f, 28f, 0f }, new[] { 0.84f, 238f, 32f, 24f, 0f }, new[] { 0.94f, 292f, -22f, 26f, 12f }, new[] { 1.1f, 118f, 76f, 34f, 22f }, new[] { 1.36f, 30f, 0f, 74f, 26f }, new[] { 1.42f, 36f, 0f, 66f, 0f }, new[] { 1.5f, 236f, 0f, 8f, 0f } };
    static Vector3 RoKeepAt(float t) { var k = RoKeepWay; int i = 0; while (i < k.Length - 2 && t >= k[i + 1][0]) i++; float u = RoL(t, k[i][0], k[i + 1][0]); var a = k[i]; var b = k[i + 1]; return RoAt(Mathf.Lerp(a[1], b[1], u), Mathf.Lerp(a[2], b[2], u), Mathf.Lerp(a[3], b[3], u) + b[4] * 4f * u * (1f - u)); }
    void RoKeep(float t) {
      float r = 8f + 3.5f * RoS(t, 0.7f, 0.76f) + 6f * RoS(t, 1.3f, 1.42f);
      if (t < 1.5f) { if (t > 0.24f) RoTrail(RoKeepAt, t, 0.24f, 0.16f, r * 1.7f); RoSun(RoKeepAt(t), r, t); }
      foreach (float h in new[] { 0.24f, 0.36f, 0.46f, 0.71f, 0.84f, 0.94f, 1.42f }) RoPop(RoKeepAt(h), h > 1.3f ? 34f : h > 0.6f ? 26f : 20f, t - h);
      if (t > 1.2f && t < 1.5f) { V2 m = roHome + new V2(236f, 0f); float k = RoL(t, 1.2f, 1.5f); EfBegin(m); EfDown(); Circle(m, 110f, RoMid.WithAlpha(0.16f), 48); Arc(m, 110f, 2.4f, RoHot.WithAlpha(0.9f), 56); Arc(m, 110f * (1f - k), 2.4f, RoCore, 40); EfUp(); EfEnd(); }
      RoBurst(roHome + new V2(236f, 0f), 110f, t - 1.5f, 5, 120f);
    }

    static V2 RoPool(float t) => t < 1.25f ? V2.Lerp(new V2(172f, -34f), new V2(232f, 30f), RoS(t, 0.6f, 1.25f)) : V2.Lerp(new V2(232f, 30f), new V2(196f, 22f), RoS(t, 1.25f, 1.8f));
    static float RoPoolR(float t) => 46f + 16f * RoS(t, 0.95f, 1.05f) + 18f * RoS(t, 1.45f, 1.55f);
    void RoNoon(float t) {
      V2 c = roHome + RoPool(t); float R = RoPoolR(t), r = 9f + 5f * RoS(t, 0.95f, 1.05f) + 6f * RoS(t, 1.45f, 1.55f), bob = 3f * Mathf.Sin(t * 5f); const float top = 118f;
      Func<float, Vector3> up = q => { float u = RoS(q, 0.24f, 0.56f); V2 p = V2.Lerp(roHome + new V2(13f, 0f), roHome + RoPool(q), u); return Ro(p, Mathf.Lerp(26f + 20f * RoL(q, 0.12f, 0.26f), top, u) + 14f * Mathf.Sin(MathX.Pi * u)); };
      Vector3 sun = t < 0.56f ? up(t) : Ro(c, top + bob + 12f * RoS(t, 1.86f, 2f)); if (t >= 2.02f) { float u = RoL(t, 2.02f, 2.14f); sun = Ro(c, Mathf.Lerp(top + 12f, 6f, u * u)); }
      float on = RoS(t, 0.54f, 0.66f) * (1f - RoL(t, 2.02f, 2.08f));
      if (on > 0f) {
        EfBegin(c); EfDown(); FanGradient(c, R, RoCore.WithAlpha(0.6f * on), RoMid.WithAlpha(0.3f * on), 44); Arc(c, R, 3f, RoCore.WithAlpha(0.95f * on), 56); Arc(c, R - 7f, 1.2f, RoHot.WithAlpha(0.6f * on), 48); for (int i = 0; i < 12; i++) { V2 d = V2.FromAngle(i * MathX.Tau / 12f + t * 0.8f); Line(c + d * (R * 0.8f), c + d * (R * 1.1f), 3f, RoHot.WithAlpha(0.9f * on)); } EfUp();  // a sundial on the floor
        const int n = 28; for (int i = 0; i < n; i++) { V2 d0 = V2.FromAngle(i * MathX.Tau / n), d1 = V2.FromAngle((i + 1) * MathX.Tau / n), m = (d0 + d1) * 0.5f; float side = Mathf.Abs(m.X), al = on * (0.1f + 0.34f * side * side * side) * (0.85f + 0.15f * Mathf.Sin(t * 13f + i * 1.7f)); Color lo = EfInk(RoHot.WithAlpha(al * 0.75f)), hi = EfInk(RoCore.WithAlpha(al * 1.5f)); EfSliceAt(c + m * R); EfQuadCam(EfCam(Ro(c + d0 * (r * 0.8f), sun.z)), EfCam(Ro(c + d1 * (r * 0.8f), sun.z)), EfCam(Ro(c + d1 * R, 1f)), EfCam(Ro(c + d0 * R, 1f)), hi, hi, lo, lo); } EfEnd();
        for (int i = 0; i < 20; i++) { float u = MathX.Fmod(RoH(i) + t * (0.9f + 0.5f * RoH(i + 4)), 1f); V2 p = c + V2.FromAngle(RoH(i + 20) * MathX.Tau) * (R * 0.9f * Mathf.Sqrt(RoH(i + 40))); RoMote(Ro(p, 4f + 60f * u), 2.2f, on * Mathf.Sin(u * MathX.Pi)); }
      }
      foreach (float h in new[] { 1.0f, 1.5f }) { RoPop(Ro(roHome + RoPool(h), top), 34f, t - h); float a = t - h; if (a > 0f && a < 0.3f) { EfBegin(c); EfWave(c, R, 34f * (1f - a / 0.3f), RoHot.WithAlpha(0.9f * (1f - a / 0.3f)), 48); EfEnd(); } }
      if (t < 2.14f) { if (t < 0.6f && t > 0.24f) RoTrail(up, t, 0.24f, 0.12f, r * 1.4f); if (t > 2.02f) EfStick(sun, Ro(c, top + 30f), r * 1.8f, 1f, RoHot.WithAlpha(0.8f), RoMid.WithAlpha(0f)); RoSun(sun, r, t); }
      RoBurst(roHome + RoPool(2.14f), 120f, t - 2.14f, 3, 170f);
    }

    static readonly V2[] RoStar = { new V2(118f, -62f), new V2(218f, -92f), new V2(310f, -14f), new V2(262f, 88f), new V2(142f, 72f) }; static readonly float[] RoStarAt = { 0.16f, 0.44f, 0.7f, 0.96f, 1.2f };
    void RoStars(float t) {
      const float shut = 1.42f, boom = 1.96f; float on = RoS(t, shut, shut + 0.16f) * (1f - RoL(t, boom, boom + 0.5f)), pulse = 0.5f + 0.5f * Mathf.Sin(t * 26f);
      Func<int, float, Vector3> star = (i, q) => { float u = RoOut(q, RoStarAt[i], RoStarAt[i] + 0.16f); V2 p = V2.Lerp(roHome + new V2(22f, i % 2 == 0 ? 0f : -2f), roHome + RoStar[i], u); return Ro(p, Mathf.Lerp(30f, 30f + 3f * Mathf.Sin(q * 5f + i * 1.3f), u) + 16f * Mathf.Sin(MathX.Pi * u)); };
      if (on > 0f) { V2 m = V2.Zero; for (int i = 0; i < 5; i++) m += (roHome + RoStar[i]) * 0.2f; EfBegin(m); EfDown(); for (int i = 0; i < 5; i++) { V2 a = roHome + RoStar[i], b = roHome + RoStar[(i + 1) % 5]; VTri(m, RoCore.WithAlpha((0.4f + 0.12f * pulse) * on), a, RoMid.WithAlpha(0.42f * on), b, RoMid.WithAlpha(0.42f * on)); Line(m, a, 2f, RoHot.WithAlpha(0.55f * on)); Line(a, b, 4f, RoCore.WithAlpha(0.9f * on)); } EfUp(); EfEnd();
        for (int i = 0; i < 5; i++) { V2 a = roHome + RoStar[i], b = roHome + RoStar[(i + 1) % 5]; for (int j = 0; j < 6; j++) EfSheet(V2.Lerp(a, b, j / 6f), V2.Lerp(a, b, (j + 1) / 6f), 1f, 34f + 90f * RoOut(t, boom, boom + 0.2f), RoHot.WithAlpha(0.42f * on), RoHot.WithAlpha(0.02f)); }
        for (int i = 0; i < 22; i++) { float u = MathX.Fmod(RoH(i) + t * 1.1f, 1f); int k = i % 5; V2 p = V2.Lerp(m, V2.Lerp(roHome + RoStar[k], roHome + RoStar[(k + 1) % 5], RoH(i + 30)), Mathf.Sqrt(RoH(i + 50)) * 0.92f); RoMote(Ro(p, 3f + 52f * u), 2.3f, on * Mathf.Sin(u * MathX.Pi)); } }
      float gone = 1f - RoL(t, boom, boom + 0.12f);
      if (gone > 0f) for (int i = 0; i < 5; i++) { int n = (i + 1) % 5; float s = n == 0 ? shut - 0.08f : RoStarAt[n] + 0.12f; if (t < s) continue; RoRay(star(i, t), Vector3.Lerp(star(i, t), star(n, t), RoOut(t, s, s + 0.12f)), 3.2f + 1.2f * pulse, gone, RoHot); }  // the threads
      for (int i = 0; i < 5; i++) { if (t < RoStarAt[i] || gone <= 0f) continue; int k = i; Func<float, Vector3> w = q => star(k, q); if (t < RoStarAt[i] + 0.3f) RoTrail(w, t, RoStarAt[i], 0.1f, 11f); RoSun(star(i, t), 7.5f + 3f * on, t + i, gone, false); RoPop(star(i, RoStarAt[i] + 0.16f), 22f, t - RoStarAt[i] - 0.14f); }
      if (t < shut) { int next = 0; while (next < 5 && t >= RoStarAt[next]) next++; if (next < 5) { V2 b = roHome + RoStar[next]; EfBegin(b); EfDown(); Arc(b, 12f, 2f, RoHot.WithAlpha(0.8f), 20); EfUp(); EfEnd(); } }
      RoPop(RoAt(20f, 0f, 27f), 26f, t - 1.55f);
      float g = t - boom; if (g >= 0f) { for (int i = 0; i < 5; i++) { float k = 1f - RoL(g, 0.05f, 0.5f); RoShaft(roHome + RoStar[i], 34f * k, 130f, RoHot.WithAlpha(0.7f * k)); RoShaft(roHome + RoStar[i], 13f * k, 150f, RoCore.WithAlpha(0.95f * k)); RoPop(star(i, boom), 30f, g); } RoBurst(roHome + new V2(210f, 0f), 105f, g, 77, 190f); }
    }

    // ---- Alt
    void RoNova(float t) {
      V2 c = roHome + new V2(210f, 0f); const float boom = 0.94f; float fly = RoOut(t, 0.02f, 0.2f), pull = RoL(t, 0.24f, 0.88f); Vector3 p = Ro(V2.Lerp(roHome + new V2(24f, 0f), c, fly), 34f + 8f * pull);
      if (t < boom) {
        float sw = 15f * (1f + 0.5f * RoS(t, 0.1f, 0.3f)) * (1f - 0.86f * RoS(t, 0.55f, 0.9f)), sh = t > 0.6f ? 2.5f * Mathf.Sin(t * 130f) : 0f; if (t < 0.24f) RoTrail(q => Ro(V2.Lerp(roHome + new V2(24f, 0f), c, RoOut(q, 0.02f, 0.2f)), 34f), t, 0.02f, 0.12f, 18f);
        EfBegin(c); EfDown(); if (pull > 0f) { Circle(c, 130f, RoDeep.WithAlpha(0.14f * pull), 48); FanGradient(c, 130f * (1f - 0.55f * pull), new Rgba(0.1f, 0.03f, 0f, 0.6f * pull), RoDeep.WithAlpha(0f), 40); for (int k = 0; k < 3; k++) { float u = MathX.Fmod(t * 2.4f + k / 3f, 1f); Arc(c, 130f * (1f - u), 2.5f, RoHot.WithAlpha(0.8f * u * Mathf.Min(1f, pull * 5f)), 48); } Arc(c, 130f, 2.4f, RoHot.WithAlpha(0.9f * RoL(t, 0.2f, 0.32f)), 56); } EfUp(); EfEnd();
        if (pull > 0f) for (int i = 0; i < 34; i++) { float u = MathX.Fmod(RoH(i) + t * 1.9f, 1f), an = RoH(i + 40) * MathX.Tau; Func<float, Vector3> way = q => { float d = 128f * (1f - q), a = an + 2.2f * q; return Ro(c + V2.FromAngle(a) * d, Mathf.Lerp(4f + 60f * RoH(i + 80), p.z, q)); }; EfStick(way(Mathf.Max(0f, u - 0.14f)), way(u), 0.5f, 3.4f * (0.4f + u), RoMid.WithAlpha(0f), RoHot.WithAlpha(Mathf.Min(1f, 4f * u) * Mathf.Min(1f, pull * 6f))); }  // light dragged in, spiralling
        for (int k = 0; k < 3; k++) RoHoop(p, (18f + 9f * k) * (1f - 0.5f * pull) + 6f, t * (5f + 3f * k), 0.4f + 0.5f * k + t * 2f, 2.2f, RoHot.WithAlpha(0.9f * Mathf.Min(1f, pull * 6f)), 24, 0.8f);
        RoSun(p + new Vector3(sh, 0f, 0f), Mathf.Max(3.5f, sw), t * 2f, 1f, false); if (t > 0.78f) { float k = RoL(t, 0.78f, boom); EfStick(p - RoFace(0f) * (70f * k), p + RoFace(0f) * (70f * k), 2.6f, 2.6f, RoCore, RoCore); EfStick(p - RoFace(1.57f) * (44f * k), p + RoFace(1.57f) * (44f * k), 2.6f, 2.6f, RoCore, RoCore); }  // the glint before it goes
      }
      float g = t - boom; RoBurst(c, 130f, g, 11, 230f); if (g > 0f && g < 0.5f) { float k = g / 0.5f; RoHoop(Ro(c, 40f), 40f + 160f * RoOut(k, 0f, 1f), 0.4f, 0.35f, 5f * (1f - k), RoCore.WithAlpha(1f - k), 40); RoHoop(Ro(c, 40f), 30f + 130f * RoOut(k, 0f, 1f), -0.6f, -0.45f, 4f * (1f - k), RoHot.WithAlpha(1f - k), 40); }
    }

    void RoStep(float t) {
      V2 to = roHome + new V2(262f, 0f); const float land = 0.6f; Func<float, Vector3> way = q => Ro(V2.Lerp(roHome + new V2(22f, 0f), to, RoOut(q, 0.16f, 0.36f)), 32f + 6f * Mathf.Sin(MathX.Pi * RoL(q, 0.16f, 0.36f)));
      if (t < 0.56f) { if (t < 0.16f) RoSun(Ro(roHome + new V2(Mathf.Lerp(11f, 22f, RoL(t, 0.07f, 0.16f)), Mathf.Lerp(12f, 2f, RoL(t, 0.07f, 0.16f))), 30f), 8f, t); else { RoTrail(way, t, 0.16f, 0.12f, 14f); RoSun(way(t), 9f + 5f * RoS(t, 0.36f, 0.5f), t); } }
      float d = RoL(t, 0.42f, 0.58f); if (d > 0f && t < 0.86f) { float a = 1f - RoL(t, 0.58f, 0.86f); V2 head = roHome + RoBody(t); for (int i = 0; i < 9; i++) { float y = (i - 4) * 4.5f, z = 10f + 40f * RoH(i + 3), lag = 0.55f * RoH(i + 9) * RoL(t, 0.58f, 0.86f); V2 s = V2.Lerp(roHome, head, lag); EfStick(Ro(s + new V2(0f, y), z), Ro(head + new V2(0f, y * 0.5f), z), 0.6f, (i % 3 == 0 ? 9f : 4.5f) * a, RoMid.WithAlpha(0f), (i % 2 == 0 ? RoCore : RoHot).WithAlpha(0.95f * a)); } EfPuff(head, 24f, 30f, RoCore.WithAlpha(0.9f * a * (t < 0.58f ? 1f : 0.3f))); }  // you, as light
      float g = t - 0.46f; if (g > 0f) { V2 o = roHome; float a = Mathf.Min(1f, g * 6f) * (1f - RoL(t, 1.8f, 2.2f)); EfBegin(o); EfDown(); FanGradient(o, 74f, RoHeal.Mix(RoHot, 0.35f).WithAlpha(0.5f * a), RoHeal.WithAlpha(0.14f * a), 40); Arc(o, 74f * RoOut(g, 0f, 0.25f), 2.6f, RoHeal.Mix(RoCore, 0.4f).WithAlpha(0.95f * a), 48); EfUp(); EfEnd(); RoShaft(o, 60f * a, 120f, RoHeal.Mix(RoHot, 0.5f).WithAlpha(0.35f * a)); for (int i = 0; i < 14; i++) { float u = MathX.Fmod(RoH(i) + t * 0.9f, 1f); RoMote(Ro(o + V2.FromAngle(RoH(i + 20) * MathX.Tau) * (66f * Mathf.Sqrt(RoH(i + 40))), 3f + 50f * u), 2.2f, a * Mathf.Sin(u * MathX.Pi)); } }  // the light you left
      if (t > 0.3f && t < land) { EfBegin(to); EfDown(); Circle(to, 95f, RoMid.WithAlpha(0.15f), 44); Arc(to, 95f, 2.2f, RoHot.WithAlpha(0.9f), 48); EfUp(); EfEnd(); }
      RoBurst(to, 95f, t - land, 21, 150f);
    }

    void RoLasso(float t) {
      V2 c = roHome + new V2(226f, 0f), body = roHome + RoBody(t); const float snap = 1.0f; Vector3 hand = Ro(body + new V2(t < 0.55f ? 4f : t < 0.95f ? 20f : t < 1.7f ? 5f : -5f, t < 0.55f ? 6f : t < 0.95f ? 3f : 11f), t < 0.55f ? 46f : t < 0.95f ? 25f : 19f + 9f * RoS(t, 1.7f, 1.8f));
      float whirl = t * 17f, fly = RoS(t, 0.56f, 0.8f), drop = RoS(t, 0.76f, 0.9f), shut = RoS(t, 0.9f, 1.02f), yank = RoS(t, 1.7f, 1.86f), a = 1f - RoL(t, 1.86f, 2f);
      V2 at = V2.Lerp(V2.Lerp(roHome + new V2(4f, 4f), c, fly), c - new V2(92f, 0f), yank); float r = Mathf.Lerp(Mathf.Lerp(12f + 22f * RoS(t, 0.05f, 0.45f), 98f, fly), 46f, shut) + (shut >= 1f ? 1.5f * Mathf.Sin(t * 30f) : 0f), z = Mathf.Lerp(62f + 26f * Mathf.Sin(MathX.Pi * fly), 14f, drop), tip = 0.28f * (1f - fly);
      if (a > 0f) {
        if (t > 0.6f) { EfBegin(at); EfDown(); FanGradient(at, r, RoMid.WithAlpha(0.1f * a), RoHot.WithAlpha(0.4f * a), 40); Arc(at, r, 3f, RoHot.WithAlpha(0.9f * a), 52); EfUp(); EfEnd(); }
        int bands = shut > 0.5f ? 3 : 1; for (int k = 0; k < bands; k++) { Vector3 m = Ro(at, z + k * 11f + 26f * Mathf.Sin(MathX.Pi * yank) * (yank < 1f ? 1f : 0f)); RoHoop(m, r + 2f, whirl, tip, 8f, RoMid.WithAlpha(0.4f * a), 36); RoHoop(m, r, whirl, tip, 4.4f, RoHot.WithAlpha(a), 40); RoHoop(m, r, whirl, tip, 1.9f, Rgba.White.WithAlpha(a), 40); }
        for (int i = 0; i < 4; i++) { V2 d = V2.FromAngle(whirl * 0.6f + i * MathX.Tau / 4f); RoSun(Ro(at + d * r, z), 4.6f, t + i, a, false); }  // what's left of the orb runs round it
        if (t > 0.05f) { V2 near = at + (RoXY(hand) - at).Normalized() * r; Vector3 e = t < 0.56f ? Ro(at + V2.FromAngle(whirl) * r, z) : Ro(near, z + 8f), q = hand; float slack = t < 0.56f ? 0f : 26f * (1f - shut); for (int i = 1; i <= 16; i++) { float u = i / 16f; Vector3 n = Vector3.Lerp(hand, e, u) + new Vector3(0f, (slack * 0.4f + (shut >= 1f ? 1.4f : 0f)) * Mathf.Sin(u * 12f - t * 34f) * Mathf.Sin(u * MathX.Pi), -slack * Mathf.Sin(u * MathX.Pi) * 0.5f); n.z = Mathf.Max(2f, n.z); RoRay(q, n, 2.2f, a, RoHot); q = n; } }
      }
      if (t > snap && t < snap + 0.35f) { float k = (t - snap) / 0.35f; EfWave(c, 46f + 60f * RoOut(k, 0f, 1f), 40f * (1f - k), RoHot.WithAlpha(0.9f * (1f - k)), 44); } RoPop(Ro(c, 26f), 60f, t - snap);
      RoBurst(c - new V2(92f, 0f), 84f, t - 1.86f, 31, 110f);
    }

    static readonly Rgba[] RoRain = { new Rgba(1f, 0.25f, 0.25f), new Rgba(1f, 0.55f, 0.15f), new Rgba(1f, 0.9f, 0.25f), new Rgba(0.35f, 1f, 0.4f), new Rgba(0.25f, 0.9f, 1f), new Rgba(0.35f, 0.5f, 1f), new Rgba(0.8f, 0.4f, 1f) };
    void RoSplit(float t) {
      V2 o = roHome + new V2(86f, 0f); Vector3 p = Ro(V2.Lerp(roHome + new V2(22f, -4f), o, RoOut(t, 0.06f, 0.24f)), 28f + 2f * Mathf.Sin(t * 7f)); float on = RoS(t, 0.36f, 0.42f) * (1f - RoS(t, 1.34f, 1.46f)), fl = 0.9f + 0.1f * Mathf.Sin(t * 60f), grow = RoOut(t, 0.37f, 0.5f), open = 0.5f + 0.5f * RoOut(t, 0.37f, 0.75f);
      if (on > 0f) {
        Vector3 hand = Ro(roHome + RoBody(t) + new V2(24f, 3f), 25f); RoRay(hand, p, 9f * on * fl, 1f, RoCore.Mix(RoHot, 0.3f)); RoPop(hand, 9f, MathX.Fmod(t, 0.16f)); EfPuff(RoXY(hand), hand.z, 11f, new Rgba(1f, 0.93f, 0.55f, on));
        for (int i = 0; i < 7; i++) { float an = (i - 3) * 0.185f * open + 0.035f * Mathf.Sin(t * 5f), len = 330f * grow; V2 d = V2.FromAngle(an), n = d.Orthogonal(); Rgba c = RoRain[i]; EfBegin(o); EfDown(); V2 a = o + d * 14f, b = o + d * len; float w = len * 0.07f; VQuad(a - n * 2f, c.WithAlpha(0.55f * on), a + n * 2f, c.WithAlpha(0.55f * on), b + n * w, c.WithAlpha(0.12f * on), b - n * w, c.WithAlpha(0.12f * on)); EfUp(); EfEnd();
          RoRay(p, Ro(b, 24f), 5.5f * on * fl, on, c); EfPuff(b, 22f, 15f, c.WithAlpha(0.6f * on)); for (int j = 0; j < 4; j++) { float u = MathX.Fmod(RoH(i * 5 + j) + t * 2.6f, 1f); V2 m = o + d * (20f + (len - 20f) * u) + n * (12f * (RoH(i * 5 + j + 50) - 0.5f)); EfStick(Ro(m, 26f), Ro(m + d * 18f, 26f), 0.6f, 3f, c.WithAlpha(0f), Rgba.White.WithAlpha(on * (1f - u))); } }
        for (int k = 0; k < 2; k++) { float u = MathX.Fmod(t * 3f + k * 0.5f, 1f); RoHoop(p, 20f + 26f * u, 0f, MathX.Pi / 2f - 0.64f, 2.6f * (1f - u), RoCore.WithAlpha(on * (1f - u)), 24); }
      }
      if (t < 0.3f) RoTrail(q => Ro(V2.Lerp(roHome + new V2(22f, -4f), o, RoOut(q, 0.06f, 0.24f)), 28f), t, 0.06f, 0.1f, 12f); float end = 1f - RoL(t, 1.46f, 1.75f); RoSun(p, (10f + 4f * on * fl) * end, t * (1f + 2f * on), end); RoPop(p, 24f, t - 0.37f);
    }

    void RoRise(float t) {
      const float push = 0.92f; float up = RoS(t, 0.22f, 0.76f), go = t - push; V2 b = roHome + new V2(-26f, -6f);
      if (go < 0.55f && up > 0f) {  // the sun coming up behind you
        float a = 1f - RoL(go, 0.02f, 0.4f), R = 62f; Vector3 c = Ro(b, -52f + 104f * up); Vector3 q = default(Vector3); EfBegin(b); EfDown(); FanGradient(b, 150f, RoMid.WithAlpha(0.5f * up * a), RoMid.WithAlpha(0f), 44); EfUp(); EfEnd();
        c = new Vector3(b.X, b.Y, -52f + 104f * up); Func<float, float, Vector3> rim = (an, k) => new Vector3(c.x + Mathf.Cos(an) * k, c.y, c.z + Mathf.Sin(an) * k);
        for (int i = 0; i < 18; i++) { float an = i * MathX.Tau / 18f + t * 0.5f; Vector3 p0 = rim(an, R * 1.08f), p1 = rim(an, R * (i % 2 == 0 ? 1.75f : 1.4f) * (0.9f + 0.1f * Mathf.Sin(t * 9f + i))); if (p1.z < 1f || p0.z < 1f) continue; EfStick(p0, p1, 13f, 1f, RoHot.WithAlpha(0.85f * a), RoMid.WithAlpha(0.15f * a)); }
        EfBegin(b); const int n = 44; for (int i = 0; i < n; i++) { Vector3 e0 = rim(i * MathX.Tau / n, R), e1 = rim((i + 1) * MathX.Tau / n, R), m0 = rim(i * MathX.Tau / n, R * 0.7f), m1 = rim((i + 1) * MathX.Tau / n, R * 0.7f), cc = c; Func<Vector3, Vector3> f = v => { v.z = Mathf.Max(0f, v.z); return EfCam(v); }; EfSliceAt(b); Color k0 = EfInk(RoCore.WithAlpha(0.95f * a)), k1 = EfInk(RoHot.WithAlpha(0.95f * a)), k2 = EfInk(RoMid.WithAlpha(0.9f * a)); EfTriCam(f(cc), f(m0), f(m1), k0, k1, k1); EfQuadCam(f(m0), f(e0), f(e1), f(m1), k1, k2, k2, k1); } EfEnd();
      }
      if (t > 0.1f && t < 0.8f) for (int i = 0; i < 20; i++) { float u = MathX.Fmod(RoH(i) + t * 1.8f, 1f); float s = i % 2 == 0 ? 1f : -1f; RoMote(Ro(roHome + new V2(10f + 14f * RoH(i + 9), s * (10f + 22f * RoH(i + 5))), 4f + 70f * u), 2.6f, Mathf.Sin(u * MathX.Pi) * RoL(t, 0.1f, 0.2f)); }
      if (go < 0f) { float k = RoS(t, 0.45f, 0.8f); if (k > 0f) { V2 m = roHome; EfBegin(m); EfDown(); VQuad(m + new V2(20f, -118f), RoMid.WithAlpha(0.2f * k), m + new V2(20f, 118f), RoMid.WithAlpha(0.2f * k), m + new V2(420f, 118f), RoMid.WithAlpha(0f), m + new V2(420f, -118f), RoMid.WithAlpha(0f)); for (int s = -1; s <= 1; s += 2) Line(m + new V2(20f, s * 118f), m + new V2(420f, s * 118f), 2.2f, RoHot.WithAlpha(0.8f * k)); EfUp(); EfEnd(); } return; }
      RoPop(RoAt(24f, 0f, 28f), 24f, go); float x = 20f + 620f * go, f1 = 1f - RoL(go, 0.5f, 0.85f); if (f1 > 0f) {  // the light rolling out over the floor
        V2 h = roHome; const float W = 118f; EfBegin(h + new V2(x, 0f)); EfDown(); for (int i = 0; i < 18; i++) { float y0 = -1f + i / 9f, y1 = -1f + (i + 1) / 9f, tail = Mathf.Max(16f, x - 260f); Func<float, float> lip = y => Mathf.Max(tail, x - 60f * y * y), al = y => 0.7f * f1 * (1f - 0.6f * y * y); VQuad(h + new V2(tail, y0 * W), RoMid.WithAlpha(0f), h + new V2(tail, y1 * W), RoMid.WithAlpha(0f), h + new V2(lip(y1), y1 * W), RoHot.WithAlpha(al(y1)), h + new V2(lip(y0), y0 * W), RoHot.WithAlpha(al(y0))); } EfUp(); EfEnd();
        for (int j = 0; j < 3; j++) { float back = j * 26f, hi = (74f - 20f * j) * f1; const int n = 18; for (int i = 0; i < n; i++) { Func<int, V2> edge = q => { float y = -1f + 2f * q / n; return h + new V2(x - back - 60f * y * y, y * W); }; if (x - back < 20f) continue; EfSheet(edge(i), edge(i + 1), 0.5f, hi * (1f - 0.6f * Mathf.Pow((2f * i + 1f) / n - 1f, 2f)) * (0.86f + 0.14f * Mathf.Sin(t * 24f + i * 1.9f + j)), (j == 0 ? RoCore : RoHot).WithAlpha(0.85f * f1), RoMid.WithAlpha(0f), new V2(16f, 0f)); } }
        for (int i = 0; i < 26; i++) { float y = (RoH(i) * 2f - 1f) * W, u = RoH(i + 30); Vector3 p = Ro(h + new V2(x - 10f - 120f * u, y), 6f + 60f * RoH(i + 60) * (0.4f + u)); EfStick(p - new Vector3(26f, 0f, 0f), p, 0.5f, 3.2f, RoMid.WithAlpha(0f), RoCore.WithAlpha(f1 * (1f - u))); } }
    }

    void DrawOrbMock(float t0) {
      if (roLook == null) return; float t = roT; switch (roLook) { case "keep": RoKeep(t); break; case "noon": RoNoon(t); break; case "stars": RoStars(t); break; case "nova": RoNova(t); break; case "step": RoStep(t); break; case "lasso": RoLasso(t); break; case "split": RoSplit(t); break; case "rise": RoRise(t); break; }
      int n = 0; foreach (float h in RoHeals) RoHealed(roHome + RoAlly[roLook], t - h, 13 * n++);
    }
  }
}
static partial class Shot {
  static bool OrbClip(string name, Action frame) {
    var env = Environment.GetEnvironmentVariable("ORBMOCK"); if (env == null) return false;
    var q = env.Split(','); string look = q[0]; int every = q.Length > 1 ? int.Parse(q[1]) : 1, n = 0; var inv = System.Globalization.CultureInfo.InvariantCulture; const BindingFlags inst = BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance; var g = host.Game; g.Bot = false;
    g.Enemies.Clear(); g.Bullets.Clear(); g.Zones.Clear(); g.Orbs.Clear(); g.Coins.Clear(); g.Loots.Clear(); g.Patches.Clear(); g.Props.Clear(); g.Minions.Clear(); g.Effects.Clear(); g.RoomsUp = false; g.Layout = LayoutId.Open; g.LayoutAge = 5f;
    V2 home = new V2(640f, 460f); foreach (var p in g.Players.Values) { p.Stats = new Stats(); p.AegisT = 0f; foreach (var sl in p.Slots) sl.Id = AbilityId.None; if (p != me) p.Pos = p.Disp = new V2(150f, 820f); }
    me.Kit = Kit.Elementalist; me.Role = Role.Healer; me.Def = Defs.Get(Role.Healer); me.Weapon = Defs.WeaponOf(WeaponId.RadiantOrb); me.MaxHp = me.Hp = me.Def.Hp; me.Pos = me.Disp = home; me.Aim = 0f;
    var ally = g.Players.Values.First(p => p != me); ally.Kit = Kit.Soldier; ally.Role = Role.Dps; ally.Def = Defs.Get(Role.Dps); ally.Weapon = Defs.Weapon(Role.Dps, Kit.Soldier, 0); ally.MaxHp = ally.Def.Hp;
    ArenaApp.roLook = look; ArenaApp.roHome = home; var spots = ArenaApp.RoFoes[look]; var foes = new List<Enemy>(); V2 mate = home + ArenaApp.RoAlly[look];
    foreach (var s in spots) { var e = (Enemy)typeof(Game).GetMethod("SpawnEnemyAt", inst).Invoke(g, new object[] { EnemyType.Grunt, home + s, 0f, 0, false }); e.SpawnT = 0f; e.Spawning = false; e.Pos = e.Disp = home + s; e.Ang = MathX.Pi; e.Hp = e.MaxHp = 1e6f; foes.Add(e); }
    var set = new Action<string, object>((k, v) => typeof(ArenaApp).GetField(k, f2).SetValue(app, v)); V2 cam = home + ArenaApp.RoLookAt[look]; Input.mousePosition = new Vector3(-400f, 360f, 0f); float zoom = float.Parse(Environment.GetEnvironmentVariable("ORBZOOM") ?? (look == "step" ? "2.7" : look == "rise" ? "2.6" : "2.95"), inv);
    var stops = ArenaApp.RoStops; Func<float, float> script = real => { float t = real; for (int i = 0; i < stops.Length; i += 2) if (t > stops[i]) t = Mathf.Max(stops[i], t - stops[i + 1]); return t; }; float len = ArenaApp.RoEnd; for (int i = 1; i < stops.Length; i += 2) len += stops[i]; var steps = new List<string>(); float was = 0f;
    for (int i = -60; i < len * 60f; i++) {
      float real = Mathf.Max(0f, i / 60f), t = script(real), dt = i <= 0 ? 1f / 60f : Mathf.Max(0f, t - was); was = t; ArenaApp.roT = t; g.State = MatchState.Fighting; g.Effects.Clear(); me.InvulnT = 0f; me.Flash = 0f; me.Hp = me.MaxHp; me.Pos = me.Disp = home + ArenaApp.RoBody(t); me.Aim = 0f; me.AimAt = me.Pos + new V2(220f, 0f);
      ally.Pos = ally.Disp = mate; ally.Aim = 0f; ally.InvulnT = 0f; ally.Flash = 0f; ally.Hp = ally.MaxHp * (0.35f + 0.2f * ArenaApp.RoHeals.Count(h => t > h));
      if (look == "today" || look == "flare") { V2 to = look == "flare" ? new V2(200f, -4f) : t < 0.9f ? spots[0] + new V2(0f, 4f) : t < 1.5f ? V2.Lerp(spots[0], spots[2], Mathf.Clamp01((t - 0.9f) / 0.35f)) : V2.Lerp(spots[2], ArenaApp.RoAlly[look], Mathf.Clamp01((t - 1.5f) / 0.3f)); float from = 0.15f, cut = look == "flare" ? 0.7f : 2.3f; me.RadiantOn = t > from && t < cut; me.RadiantPos = me.RadiantDisp = home + to * Mathf.Clamp01((t - from) / 0.28f);
        if (look == "flare" && t >= cut && t < cut + Game.FlareFxTime) g.Effects.Add(new Effect { Kind = FxKind.RadiantFlare, Pos = home + to, Pos2 = home, Color = Defs.BulletColor(Defs.HolyShot), Radius = Game.FlareRadius, T = t - cut, Dur = Game.FlareFxTime, Juiced = true, Heard = true }); }
      for (int k = 0; k < foes.Count; k++) { var e = foes[k]; bool fl, st; Vector3 at = ArenaApp.RoFoe(k, t, out fl, out st); if (look == "today") fl = me.RadiantOn && (me.RadiantPos - home - spots[k]).Length < 34f && MathX.Fmod(t, 0.2f) < 0.06f; if (look == "flare") { fl = t >= 0.7f && t < 0.8f; st = t > 0.7f && t < 1.3f; }
        e.Pos = e.Disp = home + new V2(at.x, at.y); e.Ang = MathX.Pi; e.StunT = st ? 0.3f : 0f; e.FireT = 99f; e.AirFrom = 0f; e.AirMax = 0.96f; e.AirT = at.z <= 0.3f ? 0f : 0.96f * (1f - Mathf.Asin(Mathf.Clamp01(at.z / 60.8f)) / MathX.Pi); e.Flash = fl ? 0.1f : 0f; }
      Time.time += dt; Time.unscaledTime += dt; Time.deltaTime = Time.unscaledDeltaTime = dt; Time.frameCount++; V2 shake = V2.Zero; var sh = ArenaApp.RoShakes; for (int k = 0; k < sh.Length; k += 2) { float a = t - sh[k]; if (a >= 0f && a < 0.25f) shake += V2.FromAngle(real * 95f + k) * (sh[k + 1] * (1f - a / 0.25f) * 0.6f); }
      set("camZoom", zoom); set("camFocus", (Environment.GetEnvironmentVariable("ORBBODY") == "1" ? me.Pos + new V2(6f, -10f) : cam) + shake); set("tdLean", V2.Zero); set("aimLine", false); set("trauma", 0f);
      if (i >= 0 && i % every == 0) { GpuRecord(name + "-" + n++.ToString("000"), true, frame); steps.Add(Environment.GetEnvironmentVariable("ORBLABEL") == "1" ? t.ToString("0.00", inv) : ""); } else { Graphics.Card = (m, x, y, z) => { }; frame(); Graphics.Card = null; }
      GL.Tris.Clear(); GUI.Log.Clear();
    }
    File.WriteAllLines(name + ".steps", steps); Console.Error.WriteLine("{0} frames", n); Environment.Exit(0); return true;
  }
}
