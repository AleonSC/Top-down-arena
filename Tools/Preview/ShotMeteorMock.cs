using System; using System.Collections.Generic; using System.IO; using System.Linq; using System.Reflection; using Arena; using UnityEngine;
// METEORMOCK=<look>[,<every>] (GPU=1 VIEW=3d; meteormock.sh runs it): reworks of the Elementalist's Meteor acted out by the real figure and enemies in the real arena, with the game's
// 3D draw code and its Blender rock (Docs/MeteorRework.md says what each is). A mockup: no rules are played. Looks: now (the game's own drawing), grow, core, skip, roll.
// The game has only grow (Core/Meteor.cs, Game/MeteorLook.cs), and now is that: meteormock.sh compiles copies of WorldRenderer.cs and SpellMoves.cs that call DrawMeteorMock and MmPlay. The small helpers (Ro...) are ShotOrbMock.cs's.
namespace Arena {
  public partial class ArenaApp {
    public static string mmLook; public static float mmT; public static V2 mmHome; static KtClip mmClip;
    static readonly Rgba MmWhite = new Rgba(1f, 0.96f, 0.8f), MmGold = new Rgba(1f, 0.74f, 0.28f), MmFire = new Rgba(1f, 0.45f, 0.1f), MmEmber = new Rgba(0.85f, 0.2f, 0.04f), MmSoot = new Rgba(0.07f, 0.045f, 0.04f);
    static readonly Rgba MmDark = new Rgba(0.12f, 0.07f, 0.055f), MmCrust = new Rgba(0.33f, 0.2f, 0.15f), MmLite = new Rgba(0.6f, 0.4f, 0.28f), MmShotC = new Rgba(1f, 0.3f, 0.4f);

    // ---- what the body does (SpellClips.cs's language)
    static readonly Dictionary<string, string> MmClips = new Dictionary<string, string> {
      // both arms up under the weight of it, sinking and shaking, then the whole of it dragged down
      ["grow"] = "H 0 9 12 32,.16 5 16 52,.6 4 18 56,1.0 5 17 53,1.4 4 19 56,1.72 2 20 58,1.86 23 9 26,1.94 20 9 9,2.45 18 10 11,2.9 13 9 26|F 0 0,1.72 0,1.84 2,2.45 2,2.9 0|n 0 6,.16 -12,1.0 -8,1.72 -22,1.9 42,2.45 34,2.9 3"
        + "|c 0 3,.16 0,.6 3,1.2 6,1.6 7,1.72 -1,1.94 12,2.45 10,2.9 2|g .16 26,1.72 34,1.9 -8,2.9 0|s .5 -2,.8 2,1.1 -3,1.4 3,1.6 0|R .2 -4 9,1.72 -4 9,1.94 9 9,2.45 9 9|L .2 5 -8,1.72 5 -8,1.94 -9 -8,2.45 -9 -8|u 1.7 0,1.8 6,1.92 0|Q 0 .4,.2 1,1.94 1,2.4 .2",
      // the game's own call; then the hands close on it from afar, and are thrown apart
      ["core"] = "H 0 9 12 32,.14 5 16 53,.44 4 17 55,.6 22 9 26,.68 19 9 14,1 17 10 15,1.35 13 9 26,2.3 13 9 26,2.42 25 13 34,2.56 22 3 30,2.68 4 34 38,3.05 6 30 34,3.5 13 9 26|F 0 0,.4 0,.56 2,1.35 0,2.34 1,2.46 3,2.58 3,2.68 1,3.1 0|n 0 6,.14 -14,.44 -18,.62 30,1 22,1.35 3,2.3 3,2.56 22,2.7 -16,3.1 -8,3.5 2"
        + "|c 0 3,.14 -1.5,.44 -1,.64 8,1 6,1.35 2,2.56 8,2.7 -1,3.5 2|g .14 26,.44 32,.62 -4,2.56 -8,2.7 18,3.2 0|R .44 -4 7,.6 8 8,1.3 0 7,2.6 -7 8,3.2 -7 8|L .44 5 -6,.6 -8 -7,1.3 0 -7,2.6 8 -7,3.2 8 -7|u .44 0,.52 2.5,.62 0|Q 0 .3,.1 1,.66 1,1 0,2.32 0,2.44 1,2.9 1,3.3 0",
      // caught high behind it and slung low past its side, like a stone over water
      ["skip"] = "h 0 12 10 28,.14 -10 18 46,.3 -18 17 52,.42 6 24 26,.5 25 4 18,.62 17 -16 22,1.2 16 -14 24,1.8 14 7 26|l 0 12 -10 26,.14 20 -8 40,.3 22 -6 40,.46 2 -24 26,.62 -8 -22 26,1.2 -6 -20 26,1.8 12 -10 24|w 0 0,.14 34,.3 44,.5 -28,.62 -46,1.2 -40,1.8 0"
        + "|n 0 4,.3 -12,.5 26,.62 24,1.2 16,1.8 3|c 0 3,.3 3,.5 10,.62 9,1.2 6,1.8 2|s .3 10,.5 -10,1.2 -5,1.8 0|g .3 18,.5 -4|R .14 -4 8,.3 -9 8,.5 -8 8,1.2 -8 8|L .14 3 -6,.3 5 -7,.44 13 -7,1.2 13 -7|B 0 1 0,.4 1 0,.55 2 0|e 0 .4,.12 1,.5 1,.9 0|E 0 .2,.5 .2",
      // called down as now; then pushed about from afar, a palm each side of it
      ["roll"] = "H 0 9 12 32,.14 5 16 53,.44 4 17 55,.6 22 9 26,.68 19 9 14,.95 17 10 16|h .95 17 10 16,1.12 27 5 32,1.6 24 12 33,2.1 27 2 31,2.6 24 12 33,2.95 26 6 32,3.06 14 26 44,3.6 14 7 26|l .95 17 -10 16,1.12 24 -8 30,1.6 27 0 31,2.1 22 -13 32,2.6 27 -2 31,2.95 25 -7 31,3.06 12 -26 44,3.6 12 -10 24"
        + "|F 0 0,.4 0,.56 2,1 2,1.12 1,2.95 1,3.1 0|w 1 0,1.6 14,2.1 -14,2.6 12,3 0|n 0 6,.14 -14,.44 -18,.62 30,1 22,1.15 14,2.9 14,3.06 -10,3.6 2|c 0 3,.14 -1.5,.44 -1,.64 8,1 7,1.15 6,2.9 6,3.06 0,3.6 2|g .14 26,.44 32,.62 -4,3.06 12|R .44 -4 7,.6 8 8,1.12 -8 8,3 -8 8|L .44 5 -6,.6 -8 -7,1.12 9 -7,3 9 -7|u .44 0,.52 2.5,.62 0|Q 0 .3,.1 1,3.05 1,3.4 0" };

    /// SpellMoves.cs, in place of CmWatch: this look's move, at its own time.
    bool MmPlay(Player p, CmBody b, float now) {
      if (mmLook == null || p.Id != game.MyId) return false;
      if (mmClip == null) mmClip = mmLook == "now" ? CmCasts[AbilityId.Meteor].Clip : new KtClip(CmBoth(MmClips[mmLook]));
      float end = mmLook == "now" ? 1.25f : MmEnd - 0.4f; b.Clip = mmClip; b.El = CmEl.Fire; b.Cast = false; b.At = now - mmT; b.Out = 0.3f; b.Hold = CmHold.None; Array.Copy(b.Rest, b.From, KtN); b.Gone = mmT > end ? now - (mmT - end) : now; return true;
    }

    // ---- when and where
    public static float MmEnd => mmLook == "now" ? 2.3f : mmLook == "grow" ? 3.3f : mmLook == "core" ? 3.9f : mmLook == "skip" ? 2.7f : 4f;
    const float MmDrop = 1.96f, MmLand = 0.9f, MmBlow = 2.68f, MmDone = 3.06f; const float MmBig = 170f;
    static readonly float[] MmHop = { 0.64f, 0.88f, 1.16f }, MmHopX = { 100f, 196f, 302f }, MmHopR = { 60f, 75f, 100f };
    public static V2 MmAt => mmLook == "grow" ? new V2(225f, 0f) : mmLook == "core" ? new V2(170f, 0f) : mmLook == "roll" ? new V2(135f, -52f) : new V2(200f, 0f);
    public static float[] MmStops => mmLook == "grow" ? new[] { MmDrop, 0.1f } : mmLook == "core" ? new[] { MmLand, 0.05f, MmBlow, 0.08f } : mmLook == "skip" ? new[] { MmHop[0], 0.03f, MmHop[1], 0.04f, MmHop[2], 0.08f } : mmLook == "roll" ? new[] { MmLand, 0.05f, MmDone, 0.05f } : new float[0];
    public static float[] MmShakes => mmLook == "grow" ? new[] { MmDrop, 15f } : mmLook == "core" ? new[] { MmLand, 8f, MmBlow, 11f } : mmLook == "skip" ? new[] { MmHop[0], 4f, MmHop[1], 6f, MmHop[2], 10f } : mmLook == "roll" ? new[] { MmLand, 8f, MmDone, 7f } : new[] { MmLand, 7f };
    public static readonly Dictionary<string, V2> MmLookAt = new Dictionary<string, V2> { ["now"] = new V2(140f, -14f), ["grow"] = new V2(170f, -32f), ["core"] = new V2(150f, -12f), ["skip"] = new V2(165f, -12f), ["roll"] = new V2(150f, -8f) };
    public static readonly Dictionary<string, float> MmZoom = new Dictionary<string, float> { ["now"] = 2.35f, ["grow"] = 2.05f, ["core"] = 2.35f, ["skip"] = 2.35f, ["roll"] = 2.35f };
    public static readonly Dictionary<string, V2[]> MmFoes = new Dictionary<string, V2[]> {
      ["now"] = new[] { new V2(150f, -50f), new V2(225f, -8f), new V2(262f, 52f), new V2(172f, 58f) },
      ["grow"] = new[] { new V2(118f, -66f), new V2(300f, -84f), new V2(372f, 22f), new V2(182f, 98f), new V2(300f, 84f), new V2(228f, -22f) },
      ["core"] = new[] { new V2(128f, -62f), new V2(222f, 58f), new V2(296f, -46f), new V2(302f, 34f) },
      ["skip"] = new[] { new V2(108f, -28f), new V2(196f, 32f), new V2(222f, -36f), new V2(300f, -42f), new V2(338f, 14f), new V2(284f, 48f) },
      ["roll"] = new[] { new V2(160f, -84f), new V2(238f, -46f), new V2(306f, -4f), new V2(262f, 62f), new V2(172f, 74f), new V2(330f, 56f) } };
    static readonly V2[] MmWay = { new V2(135f, -52f), new V2(178f, -58f), new V2(240f, -44f), new V2(302f, -6f), new V2(300f, 42f), new V2(252f, 66f), new V2(190f, 68f), new V2(150f, 34f), new V2(196f, 4f) };
    /// Where the rolling rock is, from mmHome.
    public static V2 MmRoll(float t) {
      float u = RoL(t, MmLand + 0.12f, MmDone); u = u * (0.55f + 0.45f * Mathf.Min(1f, u * 3f)); u = Mathf.Clamp01(u) * (MmWay.Length - 1); int i = Mathf.Min(MmWay.Length - 2, (int)u); float f = u - i; Func<int, V2> p = k => MmWay[Mathf.Clamp(k, 0, MmWay.Length - 1)];
      return (p(i) * 2f + (p(i + 1) - p(i - 1)) * f + (p(i - 1) * 2f - p(i) * 5f + p(i + 1) * 4f - p(i + 2)) * (f * f) + (p(i) * 3f - p(i - 1) - p(i + 1) * 3f + p(i + 2)) * (f * f * f)) * 0.5f;
    }
    static float MmRollR(float t) => 30f - 9f * RoL(t, MmLand, MmDone);
    static float[] mmMet;  // when the rolling rock runs into each of them
    static float MmMeets(int k) {
      if (mmMet == null) { mmMet = new float[MmFoes["roll"].Length]; for (int i = 0; i < mmMet.Length; i++) { mmMet[i] = 99f; for (float q = MmLand + 0.14f; q < MmDone; q += 0.01f) if ((MmRoll(q) - MmFoes["roll"][i]).Length < MmRollR(q) + 13f) { mmMet[i] = q; break; } } } return mmMet[k];
    }
    /// How far along the big one is (0 to 1), and its reach.
    static float MmGrown(float t) => RoL(t, 0.2f, 1.72f);
    static float MmReach(float t) => Mathf.Lerp(80f, MmBig, MmGrown(t));

    /// Where foe k is (z: off the floor), and whether it has just been hit.
    public static Vector3 MmFoe(int k, float t, out bool flash, out bool stun) {
      V2 s = MmFoes[mmLook][k], c = MmAt; var p = new Vector3(s.X, s.Y, 0f); float fl = 99f; stun = false; Func<V2, V2, V2> from = (a, o) => { var d = a - o; return d.Length < 1f ? new V2(1f, 0f) : d.Normalized(); }; Action<float> hit = at => { if (t >= at) fl = Mathf.Min(fl, t - at); };
      switch (mmLook) {
        case "now": hit(MmLand); break;
        case "grow": { float pull = 0.5f * RoS(t, 0.35f, 1.8f); V2 d = s - c; if (d.Length > 60f || pull > 0f) d = d * (1f - pull); p = new Vector3(c.X + d.X, c.Y + d.Y, 0f); if (t > 0.5f && t < 1.9f) { p.x += 0.8f * Mathf.Sin(t * 41f + k); } hit(MmDrop); stun = t > MmDrop; p = RoFly(p, from(c + d, c) * 78f, t, MmDrop, 66f, 0.7f); break; }
        case "core": { bool near = k < 2; if (near) { hit(MmLand); p = RoFly(p, from(s, c) * 34f, t, MmLand, 40f, 0.5f); for (float q = 1.5f; q < 2.6f; q += 0.4f) if (k == 1) hit(q); } hit(MmBlow); stun = t > MmBlow; p = RoFly(p, from(s, c) * 52f, t, MmBlow, 52f, 0.6f); break; }
        case "skip": for (int i = 0; i < 3; i++) { V2 o = new V2(MmHopX[i], 0f); if ((new V2(p.x, p.y) - o).Length > MmHopR[i] - 4f || p.z > 24f) continue; hit(MmHop[i]); if (t >= MmHop[i]) { p = RoFly(p, i == 2 ? from(s, o) * 46f + new V2(16f, 0f) : new V2(18f, s.Y * 0.4f), t, MmHop[i], 34f + 14f * i, 0.55f); break; } } stun = t > MmHop[2]; break;
        case "roll": { float at = MmMeets(k); if (t < at && (s - c).Length < 60f) { hit(MmLand); } if (t >= at) { hit(at); V2 way = (MmRoll(at + 0.03f) - MmRoll(at - 0.03f)).Normalized(), side = from(s, MmRoll(at)); p = RoFly(p, (way * 0.55f + side * 0.8f) * 58f, t, at, 44f, 0.6f); stun = t < at + 0.8f; }
          V2 e = MmRoll(MmDone); if ((new V2(p.x, p.y) - e).Length < 90f) { hit(MmDone); if (t > MmDone) p = RoFly(p, from(new V2(p.x, p.y), e) * 40f, t, MmDone, 40f, 0.5f); } break; }
      }
      flash = fl < 0.1f; return p;
    }

    // ---- pieces
    /// The rock itself, in the air with its fire behind it.
    void MmFall(int id, V2 at, float z, float r, Vector3 wake, float t) {
      float L = wake.magnitude; Vector3 w = L < 0.01f ? new Vector3(0f, 0f, 1f) : wake / L; Vector3 p = Ro(at, z);
      for (int q = 7; q >= 1; q--) { Vector3 o = p + w * (r * (0.8f + q * 0.62f)); EfBillow(o + new Vector3(RoH(q + id) - 0.5f, RoH(q + id + 9) - 0.5f, 0f) * (r * 0.5f), r * (1.0f - 0.07f * q), Mathf.Clamp01(0.95f - q * 0.15f), 0.9f - q * 0.1f, t * 2f + q, q * 1.7f + id); }
      EfPuff(at, z, r * 2.2f, MmFire.WithAlpha(0.35f)); AbMeteor(id, at, z, new V2(w.x, w.y) / Mathf.Max(0.12f, w.z), r, t);
    }
    /// The rock with no fire, turned `roll` along `face`; `hot` lights its cracks.
    void MmStone(int id, V2 at, float z, float r, float face, float roll, float hot, float t, float white = 0f) {
      int mode = pvMode; if (MsThingBegin(id, at, face, r / 21f, new Rgba(1f, 0.62f, 0.24f), 62f, FormPose(t), 1f, white, z)) { if (BmAb("Meteor")) { bmHot = AbMagma.WithAlpha(hot); BmHang("rock", BmBone.Root.Turn(Vector3.zero, roll, 0.3f, 0.2f)); bmHot = default(Rgba); } MsThingEnd(); } FormDone(at, mode);
    }
    /// Jagged cracks out from `c`: `heat` 1 white hot to 0 cold, `open` how far they have run.
    void MmCracks(V2 c, float r0, float R, float heat, float open, float a, int seed, int n = 11) {
      if (a <= 0.01f || open <= 0.01f) return; Rgba glow = MmEmber.Mix(MmFire, RoL(heat, 0f, 0.4f)).Mix(MmGold, RoL(heat, 0.35f, 0.75f)).Mix(MmWhite, RoL(heat, 0.75f, 1f));
      for (int i = 0; i < n; i++) {
        float an = (i + 0.7f * RoH(i + seed)) * MathX.Tau / n, len = R * (0.72f + 0.4f * RoH(i + seed + 20)) * open; V2 q = c + V2.FromAngle(an) * r0; const int J = 6;
        for (int j = 1; j <= J; j++) { float u = j / (float)J, d = r0 + (len - r0) * u; if (d < r0) break; V2 e = c + V2.FromAngle(an + 0.26f * (RoH(i * 9 + j + seed) - 0.5f)) * d; float w = (R * 0.055f + 1.5f) * (1.08f - u); Line(q, e, w + 2.4f, MmSoot.WithAlpha(0.85f * a)); if (heat > 0.03f) { Line(q, e, w, glow.WithAlpha(a * Mathf.Min(1f, heat * 2f) * (1f - 0.35f * u))); Line(q, e, w * 0.4f, glow.Mix(MmWhite, 0.5f).WithAlpha(a * Mathf.Min(1f, heat * 1.6f) * (1f - 0.5f * u))); }
          if (j == 3 && i % 2 == 0) { V2 f = e + V2.FromAngle(an + (RoH(i + seed + 3) > 0.5f ? 0.8f : -0.8f)) * (len * 0.24f); Line(e, f, w * 0.7f + 1.6f, MmSoot.WithAlpha(0.8f * a)); if (heat > 0.03f) Line(e, f, w * 0.6f, glow.WithAlpha(0.85f * a * Mathf.Min(1f, heat * 2f))); } q = e; }
      }
    }
    /// The warning on the floor: its shadow, a rim at its reach, a ring closing on the moment (`f` 0 to 1), the floor starting to glow.
    void MmMark(V2 c, float R, float f, float t, float a = 1f) {
      EfBegin(c); EfDown(); FanGradient(c, R * (0.45f + 0.5f * f), new Rgba(0f, 0f, 0f, (0.2f + 0.45f * f) * a), new Rgba(0f, 0f, 0f, 0f), 40); FanGradient(c, R, MmFire.WithAlpha(0.1f * a), MmFire.WithAlpha((0.16f + 0.16f * f) * a), 48); MmCracks(c, 4f, R * 0.7f, 0.35f + 0.5f * f, f * f, 0.8f * a, 5, 9);
      Arc(c, R, 6f, MmEmber.WithAlpha(0.35f * a), 64); Arc(c, R, 2.6f, MmGold.WithAlpha(0.95f * a), 64); if (f < 1f) Arc(c, R * (1f - f), 2.2f, MmWhite.WithAlpha(0.75f * a), 56);
      for (int k = 0; k < 4; k++) { V2 d = V2.FromAngle(k * MathX.Tau / 4f + MathX.Pi / 4f); Line(c + d * (R - 9f), c + d * (R + 7f), 3.4f, MmGold.WithAlpha(a)); } EfUp(); EfEnd();
    }
    void MmSpark(Vector3 p, Vector3 tail, float w, float a) { if (a > 0.02f && p.z > 0f) EfStick(p - tail, p, 0.3f, w, MmFire.WithAlpha(0f), MmGold.Mix(MmWhite, 0.4f).WithAlpha(a)); }
    /// What's left on the floor: a burnt bowl, cracks cooling from white to black, broken floor pushed up round its lip.
    void MmCrater(V2 c, float R, float age, float gone, int seed) {
      float a = 1f - gone, heat = Mathf.Exp(-age * 1.15f), open = RoOut(age, 0f, 0.12f); if (age < 0f || a <= 0.01f) return;
      EfBegin(c); EfDown(); FanGradient(c, R * 0.95f, MmSoot.WithAlpha(0.88f * a), MmSoot.WithAlpha(0f), 44); FanGradient(c, R * 0.42f, MmFire.Mix(MmGold, heat).WithAlpha(0.9f * heat * a), MmEmber.WithAlpha(0f), 32); MmCracks(c, R * 0.12f, R * 0.98f, heat, open, a, seed); EfUp(); EfEnd();
      int n = 19; for (int i = 0; i < n; i++) { float an = (i + 0.9f * RoH(i + seed + 4)) * MathX.Tau / n, up = RoOut(age, 0f, 0.1f), s = R * (0.028f + 0.055f * RoH(i + seed + 8) * RoH(i + seed + 15)) * up; V2 d = V2.FromAngle(an), at = c + d * (R * (0.4f + 0.14f * RoH(i + seed + 2)));
        EfCrystal(Ro(at - d * (s * 0.6f), 0f), Ro(at + d * (s * 1.5f), s * (1.1f + 1.2f * RoH(i + seed + 17))), s * 1.25f, MmDark.Mix(MmFire, 0.7f * heat).WithAlpha(a), MmCrust.Mix(MmLite, RoH(i + seed) * 0.7f).WithAlpha(a), 0.45f, 0.9f, 0.1f, 5); }
    }
    /// It lands: flash, shock, broken floor flung up and out, fire rolling off it, a column of smoke.
    void MmHit(V2 c, float R, float age, int seed, float power = 1f) {
      if (age < 0f || age > 1.7f) return; float e = RoOut(age, 0f, 0.3f), k = RoL(age, 0f, 0.4f);
      if (k < 1f) { EfBegin(c); EfDown(); FanGradient(c, R * 1.25f, MmGold.WithAlpha(0.8f * (1f - k)), MmFire.WithAlpha(0f), 44); Arc(c, R * e, 7f * (1f - k) + 1f, MmWhite.WithAlpha(1f - k), 60); EfUp(); EfWave(c, R * e, (20f + 0.34f * R) * (1f - k), MmGold.WithAlpha(0.85f * (1f - k)), 52); EfWave(c, R * 0.6f * e, (30f + 0.5f * R) * (1f - k), MmFire.WithAlpha(0.8f * (1f - k)), 44); EfEnd(); }
      for (int i = 0; i < 24; i++) { float an = (i + 1.4f * RoH(i + seed)) * MathX.Tau / 24f, go = RoOut(age, 0f, 0.75f), life = 0.75f + 0.3f * RoH(i + seed + 6); if (age > life) continue; float u = age / life; V2 at = c + V2.FromAngle(an) * (R * (0.2f + (0.45f + 0.4f * RoH(i + seed + 3)) * go)); EfBillow(Ro(at, 6f + 30f * u * (0.4f + 1.2f * RoH(i + seed + 1))), R * (0.07f + (0.05f + 0.1f * RoH(i + seed + 9)) * go), Mathf.Clamp01(1.05f - u * 2.1f), 0.85f * (1f - u * u), age + i, i + seed); }  // fire and dust rolling out
      for (int i = 0; i < 8; i++) { float late = 0.05f * i, q = age - late, life = 0.75f + 0.08f * i; if (q < 0f || q > life) continue; float u = q / life, z = (24f + R * 0.9f * power * (0.35f + 0.09f * i)) * RoOut(u, 0f, 1f); EfBillow(Ro(c + new V2(RoH(i + seed + 30) - 0.5f, RoH(i + seed + 40) - 0.5f) * (R * 0.2f), z), R * (0.17f + 0.12f * u), Mathf.Clamp01(1.1f - u * 1.9f - 0.05f * i), 0.9f * (1f - u * u), age + i, i * 2 + seed); }  // the column
      if (age < 0.16f) { float q = age / 0.16f; EfPuff(c, 16f, R * (0.55f + 0.4f * q), MmWhite.WithAlpha(1f - q)); EfDome(c, R * (0.4f + 0.55f * q), R * (0.35f + 0.4f * q), MmGold.WithAlpha(0.7f * (1f - q))); }
      int n = (int)(15 * power); for (int i = 0; i < n; i++) {  // the floor, in pieces
        float an = RoH(i + seed + 50) * MathX.Tau, vz = (110f + 210f * RoH(i + seed + 60)) * (0.6f + 0.4f * R / 110f), air = 2f * vz / 620f, sp = R * (0.7f + 0.75f * RoH(i + seed + 70)) / air, q = Mathf.Min(age, air), s = 2.6f + 4.6f * RoH(i + seed + 80) * power, a = 1f - RoL(age, 1.25f, 1.65f); V2 at = c + V2.FromAngle(an) * (R * 0.12f + sp * q); float z = Mathf.Max(0f, vz * q - 310f * q * q), hot = Mathf.Clamp01(1f - age * 1.4f);
        EfBegin(at, z + s * 0.5f); EfRock(at, s, i + seed + 0.37f * (age < air ? (int)(age * 24f) : 0), MmDark, MmCrust.Mix(MmFire, 0.55f * hot), MmLite, MmGold.WithAlpha(hot), a); EfEnd(); if (age < air && i % 2 == 0) { Vector3 v = new Vector3(Mathf.Cos(an) * sp, Mathf.Sin(an) * sp, vz - 620f * q); MmSpark(Ro(at, z + s * 0.5f), v * 0.05f, s * 1.1f, 0.8f * hot); } }
      for (int i = 0; i < 30; i++) { float an = RoH(i + seed + 90) * MathX.Tau, life = 0.35f + 0.6f * RoH(i + seed + 95), vz = 90f + 230f * RoH(i + seed + 99), sp = R * (0.9f + 1.5f * RoH(i + seed + 12)); if (age > life) continue; V2 d = V2.FromAngle(an); Vector3 v = new Vector3(d.X * sp, d.Y * sp, vz - 420f * age); MmSpark(Ro(c + d * (sp * age), 8f + vz * age - 210f * age * age), v * 0.045f, 2.6f, 1f - age / life); }
    }
    void MmBurn(V2 at, float w, float h, float a, float t, int seed) { if (a <= 0.02f) return; EfBegin(at); EfDown(); FanGradient(at, w * 1.5f, MmFire.WithAlpha(0.4f * a), MmEmber.WithAlpha(0f), 22); EfUp(); EfEnd(); EfFire(at, 0f, w, h * (0.6f + 0.4f * a), a, t, seed); }
    /// An enemy's shot, as the arena draws one: a red ball, a pale heart.
    void MmFoeShot(V2 at, V2 dir) { Vector3 p = Ro(at, 22f); EfPuff(at, 22f, 11f, MmShotC.WithAlpha(0.35f)); EfStick(p - new Vector3(dir.X, dir.Y, 0f) * 16f, p, 0.4f, 6f, MmShotC.WithAlpha(0f), MmShotC.WithAlpha(0.7f)); RoDisc(p, 5.4f, new Rgba(1f, 0.95f, 0.95f), MmShotC.Mix(MmWhite, 0.25f), MmShotC); }

    // ---- the big one: held, it hangs over them and grows, and its weight drags them in; let go, it drops
    void MmGrow(float t) {
      V2 c = mmHome + MmAt; float g = MmGrown(t), R = MmReach(t), r = Mathf.Lerp(12f, 47f, RoS(g, 0f, 1f)), hang = 128f, fall = RoL(t, 1.78f, MmDrop);
      if (t < MmDrop) {
        MmMark(c, R, g, t); EfBegin(c); EfDown(); for (int i = 0; i < 4; i++) { float u = MathX.Fmod(t * 1.3f + i * 0.25f, 1f); if (g > 0.05f) Arc(c, R * (1f - u), 1.8f, MmGold.WithAlpha(0.5f * u * (1f - u) * 4f), 56); } EfUp(); EfEnd();
        Vector3 rock = Ro(c, Mathf.Lerp(hang + r * 0.35f + 90f * (1f - RoOut(t, 0.08f, 0.4f)), r * 0.7f, fall * fall)); float sh = fall > 0f ? 0f : 1.4f * g; V2 at = c + new V2(Mathf.Sin(t * 57f), Mathf.Cos(t * 49f)) * sh;
        for (int i = 0; i < 26; i++) { float u = MathX.Fmod(RoH(i) + t * (0.75f + 0.4f * RoH(i + 9)), 1f), an = RoH(i + 40) * MathX.Tau + 1.1f * u, d = R * (0.35f + 0.6f * RoH(i + 70)) * (1f - 0.75f * u * u), s = 1.8f + 3.2f * RoH(i + 25), a = Mathf.Min(1f, g * 6f) * Mathf.Min(1f, 5f * (1f - u)) * (1f - fall), z = rock.z * u * u; V2 p = c + V2.FromAngle(an) * d; if (a < 0.05f) continue; EfBegin(p, z + s); EfRock(p, s, i + 3f, MmDark, MmCrust, MmLite, MmGold.WithAlpha(0.8f * u), a); EfEnd(); }  // the floor's loose stones go up to it
        for (int i = 0; i < 18; i++) { float u = MathX.Fmod(RoH(i + 5) + t * 1.7f, 1f), an = RoH(i + 15) * MathX.Tau, d = R * (1f - u); V2 dir = V2.FromAngle(an); EfStick(Ro(c + dir * (d + 16f), 3f), Ro(c + dir * d, 3f + 10f * u), 0.4f, 2.8f * g, MmFire.WithAlpha(0f), MmGold.WithAlpha(0.8f * u * (1f - u) * 4f * Mathf.Min(1f, g * 4f))); }  // embers dragged in
        if (t > 0.08f) { MmFall(9001, at, rock.z, r, new Vector3(0.12f * (1f - fall), -0.05f, 1f), t * (0.45f + 0.55f * fall)); }
        if (g >= 1f) { float q = RoL(t, 1.72f, 1.8f); EfPuff(at, rock.z, r * (1.4f + q), MmWhite.WithAlpha(0.7f * (1f - q))); }  // full: a flare
      }
      float age = t - MmDrop, gone = RoL(t, MmEnd - 0.3f, MmEnd); MmCrater(c, MmBig * 0.92f, age, gone, 21); MmHit(c, MmBig, age, 21, 1.6f); if (age > 0.25f) for (int i = 0; i < 7; i++) MmBurn(c + V2.FromAngle(i * 2.4f) * (18f + 9f * i), 15f, 30f, RoL(age, 0.25f, 0.5f) * (1f - RoL(age, 0.95f, 1.3f)), t, i);
    }

    // ---- buried core: it stays where it lands, stops shots and burns whoever stands by it; press again and it goes off
    void MmCore(float t) {
      V2 c = mmHome + MmAt; const float R = 105f, r = 31f; float f = RoL(t, 0.08f, MmLand), age = t - MmLand, blow = t - MmBlow, gone = RoL(t, MmEnd - 0.3f, MmEnd);
      if (t < MmLand) { MmMark(c, R, f, t); float z = 14f + 560f * (1f - f * f); V2 lean = new V2(0.45f, -0.14f); MmFall(9002, c + lean * (z - 14f), z, 18f + 13f * f, new Vector3(lean.X, lean.Y, 1f), t); return; }
      MmCrater(c, R * 0.8f, blow > 0f ? blow * 0.8f : age * 0.55f, gone, 31); MmHit(c, R, age, 31);
      if (blow < 0f) {
        float charge = RoS(t, 2.36f, MmBlow), beat = Mathf.Pow(0.5f + 0.5f * Mathf.Sin(t * (7f + 16f * charge)), 2f), sw = 1f + 0.12f * charge + 0.02f * beat; EfBegin(c); EfDown(); FanGradient(c, 74f, MmFire.WithAlpha(0.28f + 0.14f * beat), MmEmber.WithAlpha(0f), 40); Arc(c, 74f, 1.8f, MmFire.WithAlpha(0.55f), 48); if (charge > 0f) { Arc(c, 150f, 2.4f, MmGold.WithAlpha(charge), 60); Arc(c, 150f * (1f - charge), 2.2f, MmWhite.WithAlpha(charge), 50); } EfUp(); EfEnd();
        V2 sh = new V2(Mathf.Sin(t * 91f), Mathf.Cos(t * 83f)) * (1.6f * charge); MmStone(9003, c + sh, r * 0.42f * sw, r * sw, 0.7f, 0.5f, 0.25f + 0.3f * beat + 0.6f * charge, t, 0.45f * charge * beat); EfPuff(c, r * 0.6f, r * (1.5f + 0.2f * beat + charge), MmFire.WithAlpha(0.16f + 0.2f * charge));
        for (int i = 0; i < 6; i++) { float an = i * MathX.Tau / 6f + 0.4f; MmBurn(c + V2.FromAngle(an) * (r * 1.12f), 10f, 17f + 5f * RoH(i), RoL(age, 0.2f, 0.45f), t, i + 7); } for (int i = 0; i < 9; i++) { float u = MathX.Fmod(RoH(i) + t * 0.6f, 1f); RoMote(Ro(c + V2.FromAngle(RoH(i + 7) * MathX.Tau) * (r * (0.5f + 0.6f * RoH(i + 3))), 20f + 60f * u), 2f, Mathf.Sin(u * MathX.Pi)); }
        for (int s = 0; s < 6; s++) { int k = 2 + s % 2; V2 a = mmHome + MmFoes["core"][k], d = (mmHome + new V2(0f, 0f) - a).Normalized(); float go = 1.42f + 0.2f * s, stop = (a - c).Length - r - 4f, x = 14f + (t - go) * 330f; if (t < go) continue; V2 end = a + d * stop; V2 n = (end - c).Normalized(); end = c + n * (r + 3f); float far = (end - a).Length; V2 dd = (end - a).Normalized(); if (x < far) MmFoeShot(a + dd * x, dd); else { float q = (x - far) / 330f / 0.2f; if (q < 1f) { Vector3 e = Ro(end, 20f); EfPuff(end, 20f, 15f * (1f - q), MmGold.WithAlpha(0.9f)); for (int i = 0; i < 7; i++) { V2 o = V2.FromAngle(n.Angle + (i - 3) * 0.42f); MmSpark(e + new Vector3(o.X, o.Y, 0.5f * (RoH(i + s) - 0.3f)) * (26f * RoOut(q, 0f, 1f)), new Vector3(o.X, o.Y, 0f) * 9f, 2.6f, 1f - q); } } } }  // their shots die on it
      }
      MmHit(c, 150f, blow, 61, 1.15f);
      if (blow >= 0f && blow < 0.5f) for (int i = 0; i < 12; i++) { V2 d = V2.FromAngle((i + 0.5f) * MathX.Tau / 12f); float x = 20f + 520f * blow, z = 20f, a = 1f - RoL(blow, 0.3f, 0.5f); V2 at = c + d * x; Vector3 p = Ro(at, z), v = new Vector3(d.X, d.Y, 0f); EfStick(p - v * Mathf.Min(x, 46f), p, 0.5f, 8f, MmEmber.WithAlpha(0f), MmGold.WithAlpha(0.85f * a)); EfCrystal(p - v * 9f, p + v * 14f, 5.4f, MmGold.WithAlpha(a), MmCrust.Mix(MmFire, 0.5f).WithAlpha(a), 0.45f, 0.4f, 0.3f, 5); }  // its shell, in twelve shards
    }

    // ---- skipping stone: in low over your shoulder, three bounces along your aim, each harder; the floor between them burns
    static Vector3 MmSkipAt(float t) {
      if (t < MmHop[0]) { float u = RoL(t, 0.3f, MmHop[0]); return new Vector3(Mathf.Lerp(-190f, MmHopX[0], u), -40f * (1f - u), 14f + 150f * (1f - u * u)); }
      for (int i = 0; i < 2; i++) if (t < MmHop[i + 1]) { float u = RoL(t, MmHop[i], MmHop[i + 1]); return new Vector3(Mathf.Lerp(MmHopX[i], MmHopX[i + 1], u), 0f, 14f + (40f + 14f * i) * 4f * u * (1f - u)); } return new Vector3(MmHopX[2], 0f, 14f);
    }
    void MmSkip(float t) {
      V2 h = mmHome; float gone = RoL(t, MmEnd - 0.3f, MmEnd);
      if (t < MmHop[2]) for (int i = 0; i < 3; i++) if (t < MmHop[i]) MmMark(h + new V2(MmHopX[i], 0f), MmHopR[i], RoL(t, 0.05f + 0.1f * i, MmHop[i]), t, RoL(t, 0.02f + 0.07f * i, 0.12f + 0.07f * i));
      for (int i = 0; i < 2; i++) { float x0 = MmHopX[i], x1 = MmHopX[i + 1]; for (int j = 0; j < 6; j++) { float u = (j + 0.5f) / 6f, on = t - Mathf.Lerp(MmHop[i], MmHop[i + 1], u); if (on < 0f) continue; V2 at = h + new V2(Mathf.Lerp(x0, x1, u), 20f * (RoH(i * 6 + j) - 0.5f)); EfBegin(at); EfDown(); FanGradient(at, 20f, MmSoot.WithAlpha(0.75f * (1f - gone)), MmSoot.WithAlpha(0f), 18); EfUp(); EfEnd(); MmBurn(at, 12f + 9f * RoH(i * 6 + j + 2), 18f + 22f * RoH(i * 6 + j + 4), RoL(on, 0f, 0.15f) * (1f - gone), t, i * 6 + j); } }
      for (int i = 0; i < 3; i++) { V2 c = h + new V2(MmHopX[i], 0f); float age = t - MmHop[i]; MmCrater(c, MmHopR[i] * 0.85f, age, gone, 41 + i * 13); MmHit(c, MmHopR[i], age, 41 + i * 13, 0.7f + 0.25f * i); }
      if (t >= 0.3f && t < MmHop[2]) { Vector3 p = MmSkipAt(t), b = MmSkipAt(t - 0.02f), v = p - b; if (v.x < 0.5f) v = new Vector3(1f, 0f, 0f); MmFall(9004, h + new V2(p.x, p.y), p.z, 23f, v.normalized * -1f, t); }
    }

    // ---- wrecking ball: it lands, and then it rolls where your cursor leads it
    void MmRollOn(float t) {
      V2 c = mmHome + MmAt; const float R = 90f; float f = RoL(t, 0.08f, MmLand), gone = RoL(t, MmEnd - 0.3f, MmEnd);
      if (t < MmLand) { MmMark(c, R, f, t); float z = 14f + 560f * (1f - f * f); V2 lean = new V2(0.45f, -0.14f); MmFall(9005, c + lean * (z - 14f), z, 18f + 12f * f, new Vector3(lean.X, lean.Y, 1f), t); return; }
      MmCrater(c, R * 0.8f, t - MmLand, gone, 71); const int N = 34; float from = MmLand + 0.14f;
      EfBegin(c); EfDown(); V2 was = MmRoll(from); for (int i = 1; i <= N; i++) { float q = from + (MmDone - from) * i / N; if (q > t) q = t; V2 p = MmRoll(q); float hot = Mathf.Exp(-(t - q) * 1.5f), a = 1f - gone; if ((p - was).Length > 0.3f) { for (int j = 0; j < 3; j++) { V2 m = mmHome + V2.Lerp(was, p, j / 3f); FanGradient(m, MmRollR(q) * 0.72f, MmSoot.WithAlpha(0.42f * a), MmSoot.WithAlpha(0f), 16); } if (hot > 0.04f) Line(mmHome + was, mmHome + p, MmRollR(q) * 0.42f, MmEmber.Mix(MmGold, hot).WithAlpha(0.85f * hot * a)); } was = p; if (q >= t) break; } EfUp(); EfEnd();  // the rut it leaves, cooling
      for (int i = 0; i < N; i += 2) { float q = from + (MmDone - from) * i / N, on = t - q - 0.08f; if (on < 0f) continue; MmBurn(mmHome + MmRoll(q) + new V2(RoH(i) - 0.5f, RoH(i + 6) - 0.5f) * 14f, 12f, 22f, RoL(on, 0f, 0.12f) * (1f - RoL(on, 0.7f, 1.2f)), t, i); }
      MmHit(c, R, t - MmLand, 71);
      if (t < MmDone) {
        V2 p = MmRoll(t), d = MmRoll(t + 0.02f) - MmRoll(t - 0.02f), to = MmRoll(Mathf.Min(MmDone, t + 0.34f)); if (d.Length < 0.05f) d = new V2(1f, 0f); d = d.Normalized(); float r = MmRollR(t), far = 0f; for (float q = from; q < t; q += 0.02f) far += (MmRoll(q + 0.02f) - MmRoll(q)).Length; V2 at = mmHome + p;
        float hop = 5f * Mathf.Abs(Mathf.Sin(far * 0.045f)); EfBegin(mmHome + to); EfDown(); V2 cu = mmHome + to; Arc(cu, 11f, 2.2f, MmGold.WithAlpha(0.95f), 24); for (int k = 0; k < 4; k++) { V2 e = V2.FromAngle(k * MathX.Pi / 2f); Line(cu + e * 7f, cu + e * 16f, 2.2f, MmGold.WithAlpha(0.95f)); } FanGradient(at, r * 1.5f, new Rgba(0f, 0f, 0f, 0.55f), new Rgba(0f, 0f, 0f, 0f), 26); EfUp(); EfEnd();
        for (int q = 6; q >= 1; q--) { float w = Mathf.Max(from, t - q * 0.045f); EfBillow(Ro(mmHome + MmRoll(w) + new V2(RoH(q) - 0.5f, RoH(q + 3) - 0.5f) * 9f, r * (0.5f + 0.16f * q)), r * (0.92f - 0.07f * q), 0.95f - 0.14f * q, 0.85f - 0.09f * q, t * 2f + q, q); }
        EfPuff(at, r, r * 1.8f, MmFire.WithAlpha(0.28f)); MmStone(9006, at, r * 0.92f + hop, r, d.Angle, far / r, 0.5f + 0.15f * Mathf.Sin(t * 20f), t);
        for (int i = 0; i < 10; i++) { float u = MathX.Fmod(RoH(i) + t * 3f, 1f); V2 o = d.Orthogonal() * ((RoH(i + 4) - 0.5f) * r * 1.6f) - d * (r * 0.5f + 40f * u); MmSpark(Ro(at + o, 3f + 40f * u * (1f - u) * 2f * RoH(i + 8)), new Vector3(-d.X, -d.Y, 0.3f) * 9f, 2.6f, 1f - u); }
        for (int k = 0; k < mmMetN; k++) { float q = t - MmMeets(k); if (q >= 0f && q < 0.3f) RoPop(Ro(mmHome + MmFoes["roll"][k], 24f), 32f, q); }
      }
      V2 end = mmHome + MmRoll(MmDone); MmCrater(end, R * 0.8f, t - MmDone, gone, 83); MmHit(end, R, t - MmDone, 83, 1.1f);
    }
    int mmMetN => MmFoes["roll"].Length;

    void DrawMeteorMock(float t0) { if (mmLook == null) return; float t = mmT; switch (mmLook) { case "grow": MmGrow(t); break; case "core": MmCore(t); break; case "skip": MmSkip(t); break; case "roll": MmRollOn(t); break; } }
  }
}
static partial class Shot {
  static bool MeteorClip(string name, Action frame) {
    var env = Environment.GetEnvironmentVariable("METEORMOCK"); if (env == null) return false;
    var q = env.Split(','); string look = q[0]; int every = q.Length > 1 ? int.Parse(q[1]) : 1, n = 0; var inv = System.Globalization.CultureInfo.InvariantCulture; const BindingFlags inst = BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance; var g = host.Game; g.Bot = false;
    g.Enemies.Clear(); g.Bullets.Clear(); g.Zones.Clear(); g.Orbs.Clear(); g.Coins.Clear(); g.Loots.Clear(); g.Patches.Clear(); g.Props.Clear(); g.Minions.Clear(); g.Effects.Clear(); g.RoomsUp = false; g.Layout = LayoutId.Open; g.LayoutAge = 5f;
    V2 home = new V2(640f, 460f); foreach (var p in g.Players.Values) { p.Stats = new Stats(); p.AegisT = 0f; foreach (var sl in p.Slots) sl.Id = AbilityId.None; if (p != me) p.Pos = p.Disp = new V2(150f, 820f); }
    me.Kit = Kit.Elementalist; me.Role = Role.Dps; me.Def = Defs.Get(Role.Dps); me.Weapon = Defs.Weapon(Role.Dps, Kit.Elementalist, 0); me.MaxHp = me.Hp = me.Def.Hp; me.Pos = me.Disp = home; me.Aim = 0f;
    ArenaApp.mmLook = look; ArenaApp.mmHome = home; var spots = ArenaApp.MmFoes[look]; var foes = new List<Enemy>(); V2 mark = home + ArenaApp.MmAt;
    foreach (var s in spots) { var e = (Enemy)typeof(Game).GetMethod("SpawnEnemyAt", inst).Invoke(g, new object[] { EnemyType.Grunt, home + s, 0f, 0, false }); e.SpawnT = 0f; e.Spawning = false; e.Pos = e.Disp = home + s; e.Ang = MathX.Pi; e.Hp = e.MaxHp = 1e6f; foes.Add(e); }
    var set = new Action<string, object>((k, v) => typeof(ArenaApp).GetField(k, f2).SetValue(app, v)); V2 cam = home + ArenaApp.MmLookAt[look]; Input.mousePosition = new Vector3(-400f, 360f, 0f); float zoom = float.Parse(Environment.GetEnvironmentVariable("METEORZOOM") ?? ArenaApp.MmZoom[look].ToString(inv), inv);
    Zone met = null; if (look == "now") { met = g.AddZone(ZoneKind.Meteor, me, mark, 120f, 0.9f); g.Zones.Clear(); }
    var stops = ArenaApp.MmStops; Func<float, float> script = real => { float t = real; for (int i = 0; i < stops.Length; i += 2) if (t > stops[i]) t = Mathf.Max(stops[i], t - stops[i + 1]); return t; }; float len = ArenaApp.MmEnd; for (int i = 1; i < stops.Length; i += 2) len += stops[i]; var steps = new List<string>(); float was = 0f;
    var only = Environment.GetEnvironmentVariable("METEORAT") == null ? null : Environment.GetEnvironmentVariable("METEORAT").Split(',').Select(v => (int)Math.Round(float.Parse(v, inv) * 60f)).ToList();
    for (int i = -60; i < len * 60f; i++) {
      float real = Mathf.Max(0f, i / 60f), t = script(real), dt = i <= 0 ? 1f / 60f : Mathf.Max(0f, t - was); was = t; ArenaApp.mmT = t; g.State = MatchState.Fighting; g.Effects.Clear(); me.InvulnT = 0f; me.Flash = 0f; me.Hp = me.MaxHp; me.Pos = me.Disp = home; me.Aim = 0f; if (look == "roll" && t > 1f) me.Aim = ArenaApp.MmRoll(Mathf.Min(t, 3.06f)).Angle * 0.85f; me.AimAt = me.Pos + V2.FromAngle(me.Aim) * 220f;
      if (met != null) { g.Zones.Clear(); if (i >= 0 && t < 0.9f) { met.T = 0.9f - t; g.Zones[met.Id] = met; } else if (t >= 0.9f) g.Effects.Add(new Effect { Kind = FxKind.Meteor, Pos = mark, Radius = 120f, Color = met.Def.Color, T = t - 0.9f, Dur = 2.8f }); }
      for (int k = 0; k < foes.Count; k++) { var e = foes[k]; bool fl, st; Vector3 at = ArenaApp.MmFoe(k, t, out fl, out st);
        e.Pos = e.Disp = home + new V2(at.x, at.y); e.Ang = look == "core" ? (home - e.Pos).Angle : MathX.Pi; e.StunT = st ? 0.3f : 0f; e.FireT = 99f; e.AirFrom = 0f; e.AirMax = 0.96f; e.AirT = at.z <= 0.3f ? 0f : 0.96f * (1f - Mathf.Asin(Mathf.Clamp01(at.z / 60.8f)) / MathX.Pi); e.Flash = fl ? 0.1f : 0f; }
      Time.time += dt; Time.unscaledTime += dt; Time.deltaTime = Time.unscaledDeltaTime = dt; Time.frameCount++; V2 shake = V2.Zero; var sh = ArenaApp.MmShakes; for (int k = 0; k < sh.Length; k += 2) { float a = t - sh[k]; if (a >= 0f && a < 0.3f) shake += V2.FromAngle(real * 95f + k) * (sh[k + 1] * (1f - a / 0.3f) * 0.6f); }
      set("camZoom", zoom); set("camFocus", (Environment.GetEnvironmentVariable("METEORBODY") == "1" ? me.Pos + new V2(6f, -10f) : cam) + shake); set("tdLean", V2.Zero); set("aimLine", false); set("trauma", 0f);
      if (i >= 0 && (only != null ? only.Contains(i) : i % every == 0)) { GpuRecord(name + "-" + n++.ToString("000"), true, frame); steps.Add(Environment.GetEnvironmentVariable("METEORLABEL") == "1" ? t.ToString("0.00", inv) : ""); } else { Graphics.Card = (m, x, y, z) => { }; frame(); Graphics.Card = null; }
      GL.Tris.Clear(); GUI.Log.Clear();
    }
    File.WriteAllLines(name + ".steps", steps); Console.Error.WriteLine("{0} frames", n); Environment.Exit(0); return true;
  }
}
