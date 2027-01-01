using System; using System.Collections.Generic; using System.IO; using System.Linq; using System.Reflection; using Arena; using UnityEngine;
// NEEDLEMOCK=<look>[,<every>] (GPU=1 VIEW=3d; needlemock.sh runs it): the Acupuncture Needles' rework acted out by the real figure, ally and enemies in the real arena, with the
// game's 3D draw code (Docs/NeedlesRework.md says what each look is). A mockup: no rules are played, but for today and today-alt, which are the game itself.
// Fire: pin, stitch, moxa. Alt: gates, doll, cup, vein, shadow. The game has none of it: needlemock.sh compiles copies of a few files that ask AnPlay, AnFx and NeedleClip first.
// The small helpers (Ro...) are ShotOrbMock.cs's.
namespace Arena {
  public partial class ArenaApp {
    public static string anLook; public static float anT; public static V2 anHome; static KtClip anClip;
    static bool AnOn => anLook != null;
    static readonly Rgba AnJade = new Rgba(0.3f, 0.95f, 0.6f), AnPale = new Rgba(0.8f, 1f, 0.9f), AnDeep = new Rgba(0.04f, 0.5f, 0.34f), AnGold = new Rgba(1f, 0.8f, 0.36f), AnBlood = new Rgba(1f, 0.22f, 0.3f), AnRose = new Rgba(1f, 0.72f, 0.74f);
    static readonly Rgba AnSteel = new Rgba(0.78f, 0.84f, 0.88f), AnEmber = new Rgba(1f, 0.48f, 0.12f), AnHot = new Rgba(1f, 0.86f, 0.5f), AnInk = new Rgba(0.5f, 0.26f, 0.95f), AnLilac = new Rgba(0.84f, 0.74f, 1f), AnHerb = new Rgba(0.36f, 0.42f, 0.24f);
    static Vector3 An(float x, float y, float z) => new Vector3(anHome.X + x, anHome.Y + y, Mathf.Max(0.5f, z));

    // ---- what the body does (KatanaMoves.cs's language, as NinjaMoves.cs reads it)
    static readonly Dictionary<string, string> AnClips = new Dictionary<string, string> {
      // one off the ear, one back across, a turn in the air and five out of it; both hands drawn in to a seal, and a palm thrust from the floor up
      ["pin"] = "h 0 13 15 33,.08 -9 15 42,.12 -12 14 42,.17 26 4 32,.25 24 0 29,.36 4 18 30,.5 2 24 34,.58 -6 24 40,.66 25 9 32,.8 24 11 31,.93 11 2 32,1.08 11 2 33,1.17 -7 11 29,1.24 29 2 31,1.5 28 2 31,1.9 13 15 33|b 0 -10 20,.12 150 55,.17 0 0,.36 60 10,.58 120 50,.66 0 0,1.9 -10 20"
        + "|l 0 -2 -25 33,.16 -8 -18 26,.26 8 10 36,.32 5 13 38,.38 26 -4 32,.46 22 -14 30,.58 -6 -24 40,.66 25 -9 32,.8 24 -11 31,.93 11 -1.5 34,1.08 11 -1.5 34,1.17 14 -5 32,1.24 -9 -12 25,1.5 -9 -12 25,1.9 -2 -25 33|g .88 0,.93 2,1.1 2,1.14 0|e 0 0,.86 0,.92 1,1.6 1,1.85 0"
        + "|w 0 14,.12 42,.17 -28,.3 -36,.38 26,.5 10,.58 0,.93 0,1.17 36,1.24 -38,1.5 -32,1.9 14|n 0 3,.12 -8,.17 24,.3 10,.38 24,.5 4,.58 -14,.66 30,.8 22,.93 4,1.17 -8,1.24 42,1.5 36,1.9 3|c 0 -1.5,.17 5,.3 4,.38 5,.5 6,.58 -2,.66 7,.8 6,.93 4,1.17 9,1.24 11.5,1.5 10.5,1.9 -1.5|y .46 0,.65 -360"
        + "|u 0 .6,.17 0,.48 0,.57 11,.66 0,1.9 .6|R 0 0 1.5 0,.12 -8 6 0,.17 -10 7 0,.34 8 7 0,.56 -4 5 9,.66 -10 8 0,.93 -7 8 0,1.17 -10 9 0,1.24 -18 8 0,1.5 -18 8 0,1.9 0 1.5 0|L 0 5 -4 10.5,.12 8 -5 4,.17 13 -5 0,.34 -9 -7 0,.56 4 -5 11,.66 12 -7 0,.93 8 -7 0,1.13 9 -7 7,1.24 20 -7 0,1.5 20 -7 0,1.9 5 -4 10.5",
      // thrown low from the right, low from the left; then both ends over the shoulder, and hauled with all its weight
      ["stitch"] = "h 0 13 15 33,.08 -10 18 22,.16 26 6 24,.3 22 12 34,.44 16 14 30,.62 14 12 32,.9 20 7 30,1.06 23 6 32,1.14 20 6 30,1.28 -12 14 26,1.5 -13 15 24,1.9 13 15 33|b 0 -10 20,.1 150 -10,.16 0 5,.4 20 60,1.9 -10 20"
        + "|l 0 -2 -25 33,.4 2 -20 26,.5 -10 -19 22,.58 26 -6 24,.72 22 -12 34,.9 20 -7 30,1.06 23 -2 31,1.14 20 -3 29,1.28 -8 2 30,1.5 -9 3 28,1.9 -2 -25 33|e 0 0,.6 0,.66 1,1.5 1,1.75 0"
        + "|w 0 14,.1 44,.16 -26,.36 -20,.5 -44,.58 26,.8 0,1.06 -10,1.28 56,1.5 52,1.9 14|n 0 3,.1 14,.16 30,.36 16,.5 16,.58 30,.8 12,1.06 26,1.28 -26,1.5 -22,1.9 3|c 0 -1.5,.1 7,.16 8,.36 5,.5 8,.58 8,.8 5,1.06 7,1.28 11,1.5 10,1.9 -1.5|u 0 .6,.1 0,1.5 0,1.9 .6"
        + "|R 0 0 1.5 0,.1 -9 7 0,.36 -9 7 0,.58 9 7 0,1.06 8 7 0,1.2 -6 9 4,1.28 -16 9 0,1.5 -16 9 0,1.9 0 1.5 0|L 0 5 -4 10.5,.1 8 -6 4,.16 15 -7 0,.36 13 -7 0,.5 2 -7 4,.58 -10 -7 0,1.06 -8 -7 0,1.16 6 -7 5,1.28 12 -8 0,1.5 12 -8 0,1.9 5 -4 10.5",
      // flicked lit off the right hand, three off the left; a breath right up onto the toes, two fingers at the lips, and blown
      ["moxa"] = "h 0 13 15 33,.08 -8 15 43,.12 -12 14 43,.17 26 4 30,.3 20 14 30,.46 8 20 30,.66 6 16 32,.9 -10 24 46,1.08 -8 23 47,1.18 11 3 44,1.7 11 3 41,2.05 13 15 33|b 0 -10 20,.12 150 55,.17 0 0,.5 30 20,1.1 90 60,1.2 60 84,1.9 -10 20"
        + "|l 0 -2 -25 33,.3 6 10 34,.38 4 14 36,.44 26 -6 28,.6 20 -16 30,.9 -10 -24 46,1.08 -8 -23 47,1.18 -8 -18 24,1.7 -7 -18 25,2.05 -2 -25 33|e 0 0,.6 0,.8 1,1.75 1,1.95 0"
        + "|w 0 14,.12 42,.17 -28,.34 -36,.44 28,.7 0,1.08 0,1.18 -16,1.44 8,1.7 -12,2.05 14|n 0 3,.12 -8,.17 24,.34 10,.44 26,.7 0,1.08 -28,1.18 30,1.7 34,2.05 3|c 0 -1.5,.17 5,.34 4,.44 7,.7 0,1.08 -2,1.18 8,1.7 9,2.05 -1.5|u 0 .6,.17 0,.7 0,1.0 4,1.1 4,1.18 0,2.05 .6"
        + "|R 0 0 1.5 0,.12 -8 6 0,.17 -10 7 0,.34 8 7 0,.66 -3 7 0,1.08 -3 7 0,1.18 -14 8 0,1.7 -14 8 0,2.05 0 1.5 0|L 0 5 -4 10.5,.12 8 -5 4,.17 13 -5 0,.34 -9 -7 0,.66 3 -6 0,1.08 3 -6 0,1.18 15 -7 0,1.7 15 -7 0,2.05 5 -4 10.5",
      // gone low along the floor, five presses up the body, hand over hand; its back turned, up on one leg, and the fingers snapped
      ["gates"] = "h 0 13 15 33,.1 -12 14 20,.17 -14 12 18,.27 4 12 20,.33 25 3 13,.38 8 12 24,.48 7 13 28,.52 27 2 29,.57 9 11 36,.66 0 13 44,.72 26 3 43,.86 25 3 43,1.04 11 14 28,1.16 11 17 53,1.22 9 16 51,1.6 10 16 47,1.95 13 15 33|b 0 -10 20,.17 170 0,.3 0 0,.9 0 20,1.95 -10 20"
        + "|l 0 -2 -25 33,.1 -10 -16 22,.17 -14 -13 18,.3 5 -12 22,.37 5 -12 20,.42 26 -3 21,.47 9 -11 28,.57 8 -11 32,.62 27 -3 37,.66 2 -13 44,.72 26 -3 43,.86 25 -3 43,1.04 -4 -16 24,1.22 -8 -14 25,1.6 -8 -15 26,1.95 -2 -25 33|e 0 0,.84 0,.94 1,1.7 1,1.9 0"
        + "|y .84 0,1.06 180,1.62 180,1.88 360|w 0 14,.1 30,.17 10,.33 -30,.42 30,.52 -28,.62 28,.66 0,.86 0,1.1 10,1.95 14|n 0 3,.1 26,.17 62,.27 40,.33 34,.42 24,.52 16,.62 10,.72 22,.86 18,1.06 -2,1.22 -6,1.6 -4,1.95 3|c 0 -1.5,.1 9,.17 11,.27 12,.33 11,.42 7,.52 4,.62 1,.72 3,.9 2,1.1 -1.5,1.95 -1.5|u 0 .6,.1 0,.66 0,.7 3,.74 0,1.06 .6,1.95 .6"
        + "|R 0 0 1.5 0,.1 -12 6 0,.17 -18 5 4,.27 -12 7 0,.86 -10 7 0,1.06 0 1.5 0,1.95 0 1.5 0|L 0 5 -4 10.5,.1 9 -6 0,.17 14 -5 4,.27 13 -6 0,.86 12 -6 0,1.06 5 -4 10.5,1.95 5 -4 10.5",
      // a doll out of the sleeve, held up; three jabs, then it's slammed down and the nail driven through it
      ["doll"] = "h 0 13 15 33,.14 4 6 26,.3 6 16 40,.42 -5 17 52,.5 17 1 41,.56 15 3 41,.64 -6 17 52,.72 17 1 39,.78 15 3 40,.86 -7 17 54,.94 18 0 40,1.0 15 4 40,1.18 -6 9 57,1.27 -7 8 58,1.36 20 1 13,1.66 20 1 13,2.05 13 15 33|b 0 -10 20,.3 60 60,.42 60 90,.5 -60 -10,.64 60 90,.72 -60 -10,.86 60 90,.94 -60 -10,1.18 0 120,1.27 0 130,1.36 -6 -72,1.66 -6 -72,2.05 -10 20"
        + "|l 0 -2 -25 33,.14 2 -6 26,.28 18 -9 40,.5 17 -8 38,.56 18 -9 40,.72 17 -8 37,.78 18 -9 40,.94 17 -8 37,1.0 18 -9 40,1.18 17 -5 26,1.28 20 -4 5,1.66 20 -4 5,2.05 -2 -25 33"
        + "|w 0 14,.14 -16,.42 26,.5 -14,.64 26,.72 -14,.86 30,.94 -16,1.2 20,1.36 -10,1.66 -8,2.05 14|n 0 3,.14 14,.3 2,.42 -6,.5 14,.64 -6,.72 14,.86 -8,.94 16,1.27 4,1.36 52,1.66 48,2.05 3|c 0 -1.5,.14 5,.3 2,.5 4,.64 2,.72 4,.86 1,.94 5,1.18 4,1.28 7,1.36 13,1.66 12.5,2.05 -1.5|u 0 .6,.14 0,1.12 0,1.24 8,1.36 0,2.05 .6"
        + "|R 0 0 1.5 0,.14 -7 7 0,1.1 -7 7 0,1.24 -6 6 7,1.36 -14 8 0,1.66 -14 8 0,2.05 0 1.5 0|L 0 5 -4 10.5,.14 8 -6 0,1.1 8 -6 0,1.24 6 -6 8,1.36 7 -10 0,1.66 7 -10 0,2.05 5 -4 10.5",
      // the torch swung round overhead, both palms brought down on it and leant on; then wrenched up off them
      ["cup"] = "h 0 13 15 33,.12 -8 18 46,.24 6 12 57,.36 2 14 58,.46 24 9 16,1.0 23 9 14,1.16 21 8 13,1.28 4 15 57,1.5 6 15 56,1.95 13 15 33|b 0 -10 20,.24 0 90,.46 0 -20,1.2 0 -20,1.3 0 90,1.95 -10 20|l 0 -2 -25 33,.12 2 -18 40,.24 6 -12 57,.36 2 -14 58,.46 24 -9 16,1.0 23 -9 14,1.16 21 -8 13,1.28 4 -15 57,1.5 6 -15 56,1.95 -2 -25 33"
        + "|e 0 0,.1 1,1.6 1,1.85 0|w 0 14,.12 34,.3 0,1.95 14|n 0 3,.12 -6,.36 -18,.46 40,1.0 36,1.16 42,1.28 -22,1.5 -16,1.95 3|c 0 -1.5,.12 4,.36 -2,.46 12,1.0 11,1.16 13,1.28 -2,1.5 0,1.95 -1.5|u 0 .6,.12 0,.26 0,.36 9,.46 0,1.18 0,1.3 11,1.44 0,1.95 .6"
        + "|R 0 0 1.5 0,.12 -7 7 0,.36 -5 6 7,.46 -12 9 0,1.18 -12 9 0,1.3 -5 7 9,1.44 -7 9 0,1.95 0 1.5 0|L 0 5 -4 10.5,.12 7 -7 0,.36 4 -6 9,.46 10 -9 0,1.18 10 -9 0,1.3 3 -7 10,1.44 8 -9 0,1.95 5 -4 10.5",
      // up off the floor with a needle as long as itself in both hands, and straight down into it
      ["vein"] = "h 0 13 15 33,.1 8 8 20,.26 4 3 56,.46 -2 2 60,.54 6 2 58,.62 23 2 27,1.0 23 2 27,1.2 21 8 32,1.45 13 15 33|l 0 -2 -25 33,.1 8 -8 20,.26 4 -2 50,.46 -2 -2 54,.54 6 -2 52,.62 23 -2 20,1.0 23 -2 20,1.2 6 -20 32,1.45 -2 -25 33"
        + "|e 0 0,.05 1,1.35 1,1.55 0|w 0 14,.1 0,1.2 0,1.45 14|n 0 3,.1 30,.26 0,.46 -28,.54 -10,.62 48,1.0 42,1.45 3|c 0 -1.5,.1 11,.2 3,.46 -3,.62 13.5,1.0 12,1.45 -1.5|u 0 .6,.1 0,.3 24,.44 30,.52 26,.62 0,1.45 .6"
        + "|R 0 0 1.5 0,.1 -6 8 0,.3 -9 5 7,.46 -12 5 12,.62 -13 9 0,1.0 -13 9 0,1.45 0 1.5 0|L 0 5 -4 10.5,.1 6 -8 0,.3 -2 -5 9,.46 2 -5 15,.62 9 -9 0,1.0 9 -9 0,1.45 5 -4 10.5",
      // low, arms crossed, and a whole fan out of a spin along the floor; two fingers up, straining; the fist closed and torn back
      ["shadow"] = "h 0 13 15 33,.08 8 -12 24,.16 4 -14 22,.27 24 14 17,.38 20 20 19,.56 -8 21 22,1.12 -7 21 22,1.24 20 6 28,1.3 24 4 28,1.4 -10 17 30,1.7 -10 17 30,2.0 13 15 33|b 0 -10 20,.12 -100 10,.27 0 -10,.4 50 0,.6 150 0,2.0 -10 20"
        + "|l 0 -2 -25 33,.08 8 11 20,.16 4 13 20,.27 22 -16 18,.38 16 -20 20,.56 14 -2 38,1.12 14 -2 39,1.24 20 -4 28,1.3 24 -3 27,1.4 -8 -12 30,1.7 -8 -12 30,2.0 -2 -25 33|g .5 0,.56 1,1.14 1,1.18 0|e 0 0,1.1 0,1.18 1,1.75 1,1.95 0"
        + "|y .1 0,.3 360,2.0 360|w 0 14,.1 -40,.27 30,.4 24,.56 20,1.12 22,1.26 0,1.4 30,1.7 26,2.0 14|n 0 3,.1 26,.27 40,.4 34,.56 12,1.12 16,1.26 32,1.4 -22,1.7 -16,2.0 3|c 0 -1.5,.1 11,.27 13,.4 12,.56 9,1.12 10,1.26 8,1.4 7,1.7 6,2.0 -1.5|u 0 .6,.1 0,2.0 .6"
        + "|R 0 0 1.5 0,.1 -6 8 0,.27 -17 9 0,.56 -13 9 0,1.3 -13 9 0,1.4 -15 9 0,1.7 -15 9 0,2.0 0 1.5 0|L 0 5 -4 10.5,.1 8 -7 0,.27 15 -9 0,.56 12 -7 0,1.3 12 -7 0,1.4 9 -7 0,1.7 9 -7 0,2.0 5 -4 10.5" };

    /// NinjaMoves.cs, as its pose is made: this look's move, at its own time.
    void AnPlay(Player p, NjBody b, float now) {
      if (anLook == null || anLook.StartsWith("today") || p.Weapon.Id != WeaponId.AcupunctureNeedles) return; if (anClip == null) anClip = new KtClip(AnClips[anLook]);
      b.Kind = 1; b.Clip = anClip; b.At = now - anT; b.Set = now - 1f; b.Run = 0f; b.Alt = false;
    }
    /// A hand of the body, in the arena: 0 the right, 1 the left.
    static Vector3 AnHand(int left, float t) {
      int k = left == 1 ? KtLeft : KtHand; float u = Defs.Get(Role.Healer).BodyR / 18f * MsHeroU, yaw = anClip == null ? 0f : anClip.At(KtYaw, t, 0f) * Mathf.Deg2Rad, c = Mathf.Cos(yaw), s = Mathf.Sin(yaw);
      if (anClip == null) return An(12f, 0f, 30f); float x = anClip.At(k, t, 0f) * u, y = anClip.At(k + 1, t, 0f) * u; V2 b = AnBody(t); return An(b.X + x * c - y * s, b.Y + x * s + y * c, (anClip.At(k + 2, t, 0f) + anClip.At(KtUp, t, 0f) - 0.4f * anClip.At(KtCrouch, t, 0f)) * u);
    }

    // ---- when and where
    public static float AnEnd => anLook == "pin" ? 2.2f : anLook == "stitch" ? 2.3f : anLook == "moxa" ? 2.5f : anLook == "gates" ? 2.3f : anLook == "doll" ? 2.4f : anLook == "cup" ? 2.3f : anLook == "vein" ? 2.1f : anLook == "shadow" ? 2.3f : anLook == "today" ? 2.4f : 2.9f;
    public static float[] AnStops => anLook == "pin" ? new[] { 0.24f, 0.02f, 0.45f, 0.02f, 0.73f, 0.04f, 1.27f, 0.1f } : anLook == "stitch" ? new[] { 1.3f, 0.09f } : anLook == "moxa" ? new[] { 0.24f, 0.02f, 1.32f, 0.05f } : anLook == "gates" ? new[] { 0.33f, 0.03f, 0.42f, 0.03f, 0.52f, 0.03f, 0.62f, 0.03f, 0.72f, 0.07f, 1.26f, 0.09f } :
      anLook == "doll" ? new[] { 0.52f, 0.04f, 0.74f, 0.04f, 0.96f, 0.05f, 1.37f, 0.11f } : anLook == "cup" ? new[] { 0.47f, 0.05f, 1.28f, 0.07f } : anLook == "vein" ? new[] { 0.63f, 0.09f } : anLook == "shadow" ? new[] { 1.4f, 0.09f } : new float[0];
    public static float[] AnShakes => anLook == "pin" ? new[] { 0.24f, 1.5f, 0.45f, 1.5f, 0.73f, 3f, 1.27f, 9f } : anLook == "stitch" ? new[] { 1.3f, 8f } : anLook == "moxa" ? new[] { 1.3f, 5f, 1.45f, 4f } : anLook == "gates" ? new[] { 0.33f, 2f, 0.42f, 2f, 0.52f, 2f, 0.62f, 2f, 0.72f, 5f, 1.26f, 10f } :
      anLook == "doll" ? new[] { 0.52f, 4f, 0.74f, 4f, 0.96f, 5f, 1.37f, 11f } : anLook == "cup" ? new[] { 0.47f, 7f, 1.28f, 9f } : anLook == "vein" ? new[] { 0.63f, 10f, 0.95f, 5f } : anLook == "shadow" ? new[] { 0.38f, 3f, 1.4f, 9f } : new float[0];
    /// The body's own way.
    public static V2 AnBody(float t) => new V2(anLook == "gates" ? 152f * RoS(t, 0.15f, 0.26f) + 4f * RoL(t, 0.3f, 0.72f) : anLook == "pin" ? 14f * RoOut(t, 1.18f, 1.28f) : anLook == "stitch" ? -12f * RoOut(t, 1.14f, 1.32f) : anLook == "shadow" ? -8f * RoOut(t, 1.33f, 1.45f) : 0f, 0f);
    public static readonly Dictionary<string, V2> AnLookAt = new Dictionary<string, V2> { ["pin"] = new V2(138f, 2f), ["stitch"] = new V2(148f, 2f), ["moxa"] = new V2(132f, 0f), ["gates"] = new V2(142f, -4f), ["doll"] = new V2(120f, -24f), ["cup"] = new V2(118f, -20f), ["vein"] = new V2(118f, 0f), ["shadow"] = new V2(138f, 0f), ["today"] = new V2(120f, 10f), ["today-alt"] = new V2(120f, 10f) };
    public static readonly Dictionary<string, V2> AnAlly = new Dictionary<string, V2> { ["pin"] = new V2(128f, 74f), ["stitch"] = new V2(118f, 76f), ["moxa"] = new V2(118f, 78f), ["gates"] = new V2(122f, 76f), ["doll"] = new V2(70f, 74f), ["cup"] = new V2(66f, 78f), ["vein"] = new V2(88f, 74f), ["shadow"] = new V2(98f, 78f), ["today"] = new V2(190f, 52f), ["today-alt"] = new V2(70f, 76f) };
    /// When the ally is healed.
    public static float[] AnHeals => anLook == "pin" ? new[] { 0.8f, 1.3f } : anLook == "stitch" ? new[] { 0.7f, 1.34f } : anLook == "moxa" ? new[] { 0.8f, 1.5f } : anLook == "gates" ? new[] { 1.34f } : anLook == "doll" ? new[] { 0.62f, 0.84f, 1.5f } : anLook == "cup" ? new[] { 1.4f } : anLook == "vein" ? new[] { 0.8f, 1.2f } : anLook == "shadow" ? new[] { 1.68f } : new float[0];
    public static readonly Dictionary<string, V2[]> AnFoes = new Dictionary<string, V2[]> {
      ["pin"] = new[] { new V2(178f, -34f), new V2(240f, 24f), new V2(262f, -52f) }, ["stitch"] = new[] { new V2(150f, -46f), new V2(214f, 26f), new V2(272f, -44f), new V2(286f, 52f) }, ["moxa"] = new[] { new V2(168f, -40f), new V2(226f, 30f), new V2(246f, -46f) },
      ["gates"] = new[] { new V2(184f, 0f), new V2(236f, -52f), new V2(252f, 38f), new V2(190f, 70f) }, ["doll"] = new[] { new V2(168f, -60f), new V2(224f, 4f), new V2(262f, -62f), new V2(180f, 62f) }, ["cup"] = new[] { new V2(160f, -44f), new V2(262f, -40f), new V2(252f, 42f), new V2(166f, 46f), new V2(222f, -4f) },
      ["vein"] = new[] { new V2(150f, -74f), new V2(226f, -30f), new V2(244f, 34f), new V2(160f, 92f) }, ["shadow"] = new[] { new V2(162f, -44f), new V2(226f, 2f), new V2(262f, -58f), new V2(210f, 64f) }, ["today"] = new[] { new V2(110f, 26f), new V2(200f, -50f) }, ["today-alt"] = new[] { new V2(170f, -24f), new V2(214f, 40f) } };
    static readonly float[] AnGate = { 0.33f, 0.42f, 0.52f, 0.62f, 0.72f }, AnStab = { 0.52f, 0.74f, 0.96f, 1.37f };
    static readonly V2 AnCup = new V2(212f, 0f), AnKnot = new V2(214f, 2f);
    static V2 AnF(int k) => AnFoes[anLook][k];
    /// Where foe k is (z: off the floor), and what of it is lit.
    public static Vector3 AnFoe(int k, float t, out bool flash, out bool stun) {
      V2 s = AnF(k); var p = new Vector3(s.X, s.Y, 0f); float fl = 99f; stun = false; Func<V2, V2> from = c => { var d = s - c; return d.Length < 1f ? new V2(1f, 0f) : d.Normalized(); }; Action<float> hit = at => { if (t >= at) fl = Mathf.Min(fl, t - at); };
      switch (anLook) {
        case "pin": { foreach (float h in k == 0 ? new[] { 0.24f, 0.73f } : k == 1 ? new[] { 0.45f, 0.74f } : new[] { 0.75f }) { hit(h); p.x += 7f * RoOut(t, h, h + 0.14f); } stun = t > 0.95f; hit(1.27f); p = RoFly(p, new V2(66f, (s.Y) * 0.3f), t, 1.27f, 44f); break; }
        case "stitch": { foreach (float h in k == 0 ? new[] { 0.24f } : k == 1 ? new[] { 0.31f, 0.75f } : k == 2 ? new[] { 0.38f } : new[] { 0.82f }) hit(h); V2 d = s - AnKnot; float pull = RoS(t, 1.16f, 1.3f) * 0.78f; p.x = AnKnot.X + d.X * (1f - pull); p.y = AnKnot.Y + d.Y * (1f - pull); p.z = 16f * Mathf.Sin(MathX.Pi * RoL(t, 1.14f, 1.3f)); stun = t > 0.9f; hit(1.3f); if (t > 1.3f) p = RoFly(p, d.Normalized() * 30f, t, 1.3f, 34f, 0.45f); break; }
        case "moxa": { foreach (float h in k == 0 ? new[] { 0.24f } : k == 1 ? new[] { 0.52f } : new[] { 0.54f }) hit(h); float fire = AnLit(k); if (t > fire && t < 1.9f && MathX.Fmod(t + k * 0.06f, 0.18f) < 0.07f) fl = 0f; p = RoFly(p, new V2(44f, s.Y * 0.2f), t, fire, 26f, 0.4f); break; }
        case "gates": if (k == 0) { foreach (float h in AnGate) { hit(h); p.x += 2.5f * RoOut(t, h, h + 0.08f); } p.z = 7f * RoS(t, 0.6f, 0.74f) * (1f - RoS(t, 0.9f, 1.05f)); stun = t > 0.72f; hit(1.26f); p = RoFly(p, new V2(40f, -6f), t, 1.26f, 74f, 0.7f); } else { hit(1.28f); p = RoFly(p, from(AnF(0)) * 52f, t, 1.28f, 40f); } break;
        case "doll": { for (int i = 0; i < 4; i++) { hit(AnStab[i]); float a = t - AnStab[i]; if (i < 3 && a > 0f && a < 0.16f) p.z = 9f * Mathf.Sin(MathX.Pi * a / 0.16f); } stun = t > 0.52f; p = RoFly(p, V2.Zero, t, 1.37f, 46f, 0.6f); break; }
        case "cup": { V2 d = s - AnCup; float pull = RoS(t, 0.56f, 0.95f) * 0.62f; p.x = AnCup.X + d.X * (1f - pull); p.y = AnCup.Y + d.Y * (1f - pull); hit(0.47f); float up = RoS(t, 0.58f, 1f) * (30f + 5f * k); if (t > 0.95f && t < 1.28f) { p.x += 1.4f * Mathf.Sin(t * 34f + k * 2f); up += 1.5f * Mathf.Sin(t * 27f + k); } if (t > 0.6f && t < 1.25f && MathX.Fmod(t + k * 0.05f, 0.2f) < 0.06f) fl = 0f; stun = t > 0.5f; p.z = up; hit(1.28f); if (t > 1.28f) { p.z = up * (1f - RoS(t, 1.28f, 1.6f)); p = RoFly(p, from(AnCup) * 74f, t, 1.28f, 44f, 0.6f); } break; }
        case "vein": { float at = AnRise(k); hit(at); stun = t > at; p = RoFly(p, from(V2.Zero) * 22f, t, at, 60f, 0.75f); break; }
        case "shadow": { hit(0.4f); stun = t > 0.4f; if (t > 0.45f && t < 1.3f) { float tug = Mathf.Max(0f, Mathf.Sin(t * 9f + k * 1.7f)); p.x -= 7f * tug; p.y += 1.3f * Mathf.Sin(t * 41f + k); } hit(1.4f); p = RoFly(p, new V2(-26f, 0f), t, 1.4f, 50f, 0.6f); break; }
      }
      flash = fl < 0.1f; return p;
    }
    static Vector3 AnFoeAt(int k, float t, float z = 20f) { bool a, b; var p = AnFoe(k, t, out a, out b); return An(p.x, p.y, p.z + z); }
    static Vector3 AnBodyOf(int k, float t, float z = 20f) => k == 9 ? An(AnAlly[anLook].X, AnAlly[anLook].Y, z) : AnFoeAt(k, t, z);

    // ---- pieces
    void AnGlow(V2 c, float r, Rgba col) { if (col.A <= 0.01f) return; EfBegin(c); EfDown(); FanGradient(c, r, col, col.WithAlpha(0f), 32); EfUp(); EfEnd(); }
    /// An acupuncture needle: a fine steel shaft, a wound handle and a bead on it. `dir`: the way it points.
    void AnNeedle(Vector3 tip, Vector3 dir, float len, Rgba bead, float a = 1f, float k = 1f) {
      if (a <= 0.01f) return; dir = dir.normalized; Vector3 end = tip - dir * len, mid = tip - dir * (len * 0.56f); Rgba dark = EfShade(bead, 0.45f).WithAlpha(a), lit = bead.Mix(Rgba.White, 0.55f).WithAlpha(a);
      EfStick(mid, tip, 2.1f * k, 0.5f * k, AnSteel.WithAlpha(a), Rgba.White.WithAlpha(a)); EfStick(end, mid, 3.3f * k, 2.9f * k, dark, bead.WithAlpha(a));
      for (int i = 0; i < 4; i++) { Vector3 p = Vector3.Lerp(end, mid, (i + 0.35f) / 4f); EfStick(p, p + dir * (len * 0.045f), 3.9f * k, 3.9f * k, lit, lit); }
      EfBall(RoXY(end), end.z, 2.7f * k, bead.Mix(Rgba.White, 0.15f).WithAlpha(a), 10);
    }
    void AnMote(Vector3 p, float s, float a, Rgba col) { if (a <= 0f || s < 0.2f) return; p.z = Mathf.Max(1f, p.z); Rgba core = col.Mix(Rgba.White, 0.65f); for (int k = 0; k < 2; k++) { Vector3 d = RoFace(k * MathX.Pi / 2f + p.x) * (s * 1.7f); EfStick(p - d, p + d, s * 0.7f, s * 0.7f, core.WithAlpha(a), col.WithAlpha(a)); } }
    /// One in the air from `a` to `b`, from t0 to t1, its streak behind it. True while it's on its way.
    bool AnFly(Vector3 a, Vector3 b, float t, float t0, float t1, Rgba col, float len = 20f, float k = 1f) {
      if (t < t0 || t >= t1 + 0.07f) return false; Vector3 d = (b - a).normalized; float u = RoL(t, t0, t1), v = RoL(t, t0 + 0.05f, t1 + 0.07f); Vector3 tip = Vector3.Lerp(a, b, u), tail = Vector3.Lerp(a, b, v), h = t < t1 ? tip - d * (len * 0.8f) : tip;
      EfStick(tail, h, 0.6f, 5f * k, col.WithAlpha(0f), col.WithAlpha(0.55f)); EfStick(tail, h, 0.4f, 2f * k, AnPale.WithAlpha(0f), Rgba.White.WithAlpha(0.9f)); if (t < t1) AnNeedle(tip, d, len, col, 1f, k); return t < t1;
    }
    /// Where needle `i` in a body stands, and which way it points.
    static Vector3 AnIn(Vector3 body, int i, out Vector3 dir) { float an = MathX.Pi + (new[] { 0.1f, -0.75f, -1.25f, 0.5f, -0.35f, 0.9f })[i % 6], up = (new[] { 0.35f, 0.15f, 0.5f, 0.6f, 0.8f, 0.2f })[i % 6]; var o = new Vector3(Mathf.Cos(an), Mathf.Sin(an), up).normalized; dir = -o; return body + new Vector3(o.x * 6f, o.y * 6f, (new[] { 2f, 9f, -5f, 12f, 5f, -2f })[i % 6]); }
    /// A hit: a flat ring facing you and a few sparks.
    void AnPop(Vector3 p, float r, float age, Rgba col) {
      if (age < 0f || age > 0.2f) return; float k = age / 0.2f; EfPuff(RoXY(p), p.z, r * 0.8f * (1f - k), col.Mix(Rgba.White, 0.5f).WithAlpha(0.9f)); RoHoop(p, r * (0.4f + 1.1f * RoOut(k, 0f, 1f)), 0f, MathX.Pi / 2f - 0.64f, 2.6f * (1f - k) + 0.4f, col.WithAlpha(1f - k), 20);
      for (int i = 0; i < 8; i++) { Vector3 d = RoFace(i * MathX.Tau / 8f + p.x); EfStick(p + d * (r * (0.5f + 1.2f * k)), p + d * (r * (0.9f + 1.8f * RoOut(k, 0f, 1f))), 2.6f * (1f - k), 0.4f, Rgba.White.WithAlpha(1f - k), col.WithAlpha(1f - k)); }
    }
    /// It goes off on the floor at `at`: `hot` its heart, `col` the rest.
    void AnBurst(V2 at, float R, float age, int seed, Rgba hot, Rgba col, float pillar = 0f) {
      if (age < 0f || age > 0.95f) return; float e = RoOut(age, 0f, 0.3f), k = RoL(age, 0f, 0.42f), f = 1f - RoL(age, 0.08f, 0.8f);
      EfBegin(at); EfDown(); FanGradient(at, R, hot.WithAlpha(0.6f * f), col.WithAlpha(0.1f * f), 40); if (k < 1f) Arc(at, R * e, 6f * (1f - k) + 1.5f, hot.WithAlpha(1f - k), 56); EfUp(); if (k < 1f) { EfWave(at, R * e, 44f * (1f - k) + 4f, col.WithAlpha(0.85f * (1f - k)), 52); EfWave(at, R * 0.6f * e, 60f * (1f - k), hot.WithAlpha(0.6f * (1f - k)), 44); } EfEnd();
      if (age < 0.2f) { float q = age / 0.2f; EfDome(at, R * (0.35f + 0.55f * RoOut(q, 0f, 1f)), R * (0.3f + 0.4f * RoOut(q, 0f, 1f)), col.WithAlpha(0.55f * (1f - q))); EfPuff(at, 20f, R * 0.42f * (0.6f + 0.6f * q), hot.WithAlpha(0.95f * (1f - q))); }
      for (int i = 0; i < 14 && k < 1f; i++) { float an = (i + 0.7f * RoH(i + seed)) * MathX.Tau / 14f, up = 0.15f + 0.75f * RoH(i + seed + 40), far = R * (0.75f + 0.5f * RoH(i + seed + 80)); V2 d = V2.FromAngle(an); Func<float, Vector3> o = u => Ro(at + d * (far * u), 12f + far * 0.55f * up * u); EfStick(o(e * (0.2f + 0.75f * k)), o(e), 4.5f * (1f - k), 0.6f, Rgba.White.WithAlpha(1f - k), col.WithAlpha(0.8f * (1f - k))); }
      for (int i = 0; i < 20; i++) { float an = RoH(i + seed + 9) * MathX.Tau, sp = R * (0.5f + 0.9f * RoH(i + seed + 31)), life = 0.45f + 0.5f * RoH(i + seed + 57); if (age > life) continue; float u = age / life; AnMote(Ro(at + V2.FromAngle(an) * (sp * (1f - (1f - u) * (1f - u))), 14f + (80f * RoH(i + seed + 77)) * u * (1.5f - u)), 2.6f * (1f - 0.6f * u), 1f - u, col); }
      if (pillar > 0f && age < 0.55f) { float q = 1f - RoL(age, 0.06f, 0.55f); RoShaft(at, R * 0.9f * q + 6f, pillar, col.WithAlpha(0.6f * q)); RoShaft(at, R * 0.4f * q + 3f, pillar * 1.2f, hot.WithAlpha(0.9f * q)); }
    }
    /// A wisp of healing from `a` to the ally.
    void AnWisp(Vector3 a, float t, float t0, int seed, Rgba col) {
      float t1 = t0 + 0.32f; if (t < t0 || t > t1 + 0.12f) return; Vector3 b = An(AnAlly[anLook].X, AnAlly[anLook].Y, 24f); V2 side = (RoXY(b) - RoXY(a)).Normalized().Orthogonal() * ((RoH(seed) - 0.5f) * 90f); Func<float, Vector3> way = q => { float u = RoS(q, t0, t1); var p = Vector3.Lerp(a, b, u); float h = Mathf.Sin(MathX.Pi * u); return new Vector3(p.x + side.X * h, p.y + side.Y * h, p.z + 42f * h); };
      Vector3 w = way(t); for (int i = 1; i <= 9; i++) { Vector3 n = way(Mathf.Max(t0, t - 0.014f * i)); if ((n - w).sqrMagnitude > 0.3f) EfStick(w, n, 5f * (1f - (i - 1) / 9f), 5f * (1f - i / 9f), col.WithAlpha(0.8f * (1f - (i - 1) / 9f)), col.WithAlpha(0.8f * (1f - i / 9f))); w = n; } if (t < t1) EfPuff(RoXY(way(t)), way(t).z, 7f, AnPale);
    }
    /// A ring closing on a body: it's marked.
    void AnMark(V2 c, float r, float a, float t, Rgba col) { if (a <= 0f) return; EfBegin(c); EfDown(); FanGradient(c, r, col.WithAlpha(0.3f * a), col.WithAlpha(0.06f * a), 28); Arc(c, r, 2.2f, col.WithAlpha(0.9f * a), 32); for (int i = 0; i < 5; i++) { V2 d = V2.FromAngle(t * 1.6f + i * MathX.Tau / 5f); Line(c + d * (r - 5f), c + d * (r + 5f), 2.4f, col.Mix(Rgba.White, 0.4f).WithAlpha(a)); } EfUp(); EfEnd(); }

    // ---- Fire
    // thrown at, the hand, the body (9 the ally), which of the needles in it
    static readonly float[][] AnPins = { new[] { 0.17f, 0f, 0f, 0f }, new[] { 0.38f, 1f, 1f, 0f }, new[] { 0.655f, 0f, 0f, 1f }, new[] { 0.66f, 1f, 2f, 0f }, new[] { 0.655f, 0f, 2f, 2f }, new[] { 0.66f, 1f, 1f, 1f }, new[] { 0.655f, 0f, 9f, 0f } };
    void AnPin(float t) {
      const float drive = 1.27f; float charge = RoS(t, 0.92f, 1.1f), gone = t - drive; Vector3 r = AnHand(0, t), l = AnHand(1, t); V2 me = anHome + AnBody(t);
      if (t > 0.86f && gone < 0f) for (int k = 0; k < 3; k++) AnMark(RoXY(AnFoeAt(k, t)), 30f - 10f * charge, RoL(t, 0.88f, 1f), t, AnJade);
      foreach (var n in AnPins) { int who = (int)n[2]; Vector3 a = AnHand((int)n[1], n[0]), dir, into = AnIn(AnBodyOf(who, t), (int)n[3], out dir); float at = n[0] + 0.02f + (into - a).magnitude / 3600f; AnFly(a, into, t, n[0], at, AnJade, 21f); AnPop(into, 13f, t - at, AnJade);
        if (t >= at && gone < 0f) { AnNeedle(into, dir, 20f, AnJade.Mix(Rgba.White, 0.5f * charge)); Vector3 bead = into - dir * 20f; if (t < 0.94f) continue; EfPuff(RoXY(bead), bead.z, 4f + 6f * charge, AnJade.WithAlpha(0.8f * charge)); Vector3 h = Vector3.Lerp(r, l, 0.5f); RoRay(h, bead, 0.9f, 0.5f * charge * (0.7f + 0.3f * Mathf.Sin(t * 50f + who)), AnJade); }  // a thread of breath from the seal to each
        if (gone >= 0f && who != 9) { Vector3 w = new Vector3(1f, 0.35f * (n[3] - 1f) * (who == 1 ? -1f : 1f), 0.12f).normalized, s = AnFoeAt(who, drive, 18f + 5f * n[3]); AnFly(s, s + w * 120f, t, drive, drive + 0.11f, AnJade, 20f, 1.15f); } }  // driven right through, and out of the back
      if (charge > 0f && gone < 0f) { Vector3 m = Vector3.Lerp(r, l, 0.5f); EfPuff(RoXY(m), m.z, 9f + 7f * charge, AnJade.WithAlpha(0.7f * charge)); AnGlow(me, 60f, AnJade.WithAlpha(0.4f * charge)); for (int i = 0; i < 14; i++) { float u = MathX.Fmod(RoH(i) + t * 2.6f, 1f); Vector3 d = RoFace(RoH(i + 30) * MathX.Tau); EfStick(m + d * (42f * (1f - u)), m + d * (42f * (1f - u) + 9f), 2f, 0.3f, AnPale.WithAlpha(u * charge), AnJade.WithAlpha(0f)); } }
      if (gone >= -0.03f && gone < 0.4f) {  // the palm: rings of breath shot forward
        float g = gone + 0.03f; AnPop(r, 26f, g, AnJade); for (int i = 0; i < 4; i++) { float u = RoL(g, 0.03f * i, 0.16f + 0.05f * i); if (u <= 0f || u >= 1f) continue; Vector3 c = r + new Vector3(18f + 190f * u, 0f, -6f * u); RoHoop(c, 10f + 34f * u, 0.75f, 1.02f, 4.4f * (1f - u) + 0.6f, AnPale.WithAlpha(0.95f * (1f - u)), 26); }
        float f = 1f - RoL(g, 0.05f, 0.35f); EfBegin(me); EfDown(); VQuad(me + new V2(16f, -10f), AnPale.WithAlpha(0.6f * f), me + new V2(16f, 10f), AnPale.WithAlpha(0.6f * f), me + new V2(250f, 70f), AnJade.WithAlpha(0f), me + new V2(250f, -70f), AnJade.WithAlpha(0f)); EfUp(); EfEnd(); }
      for (int k = 0; k < 3; k++) AnBurst(anHome + AnF(k) + new V2(8f, 0f), 46f, gone, 11 + k * 7, AnPale, AnJade, 110f);
    }

    /// The thread's way between two bodies: in and out of the floor as it goes.
    Vector3 AnSew(Vector3 a, Vector3 b, float u, float deep) { Vector3 p = Vector3.Lerp(a, b, u); p.z = Mathf.Lerp(a.z, b.z, u) * Mathf.Lerp(1f, Mathf.Cos(MathX.Tau * u), deep); return p; }
    void AnStitch(float t) {
      const float knot = 1.3f; float taut = RoS(t, 1.06f, 1.18f), gone = t - knot, a = 1f - RoL(gone, 0f, 0.1f); int[][] on = { new[] { 0, 1, 2 }, new[] { 9, 1, 3 } }; float[][] at = { new[] { 0.16f, 0.24f, 0.31f, 0.38f }, new[] { 0.58f, 0.68f, 0.75f, 0.82f } };
      for (int s = 0; s < 2; s++) {
        Vector3 from = AnHand(s, Mathf.Max(t, at[s][0])); if (t < at[s][0]) continue; Vector3 q0 = from;
        for (int i = 0; i < 3; i++) {
          Vector3 to = AnBodyOf(on[s][i], t, 21f); float u1 = RoL(t, at[s][i], at[s][i + 1]), deep = (i == 0 ? 0f : 1f) * (1f - taut); if (u1 <= 0f) break; const int n = 16; Vector3 p = AnSew(q0, to, 0f, deep), bow = new Vector3(0f, 0f, i == 0 ? 12f * (1f - taut) : 0f);
          for (int j = 1; j <= n; j++) { float u = j / (float)n * u1; Vector3 q = AnSew(q0, to, u, deep) + bow * Mathf.Sin(MathX.Pi * u); bool over = p.z > 0.6f && q.z > 0.6f; if (over && a > 0f) { EfStick(p, q, 4.6f, 4.6f, AnJade.WithAlpha(0.3f * a), AnJade.WithAlpha(0.3f * a)); EfStick(p, q, 1.9f + taut, 1.9f + taut, AnPale.WithAlpha(a), AnPale.WithAlpha(a)); } else if (p.z > 0.6f != q.z > 0.6f && a > 0f && deep > 0.3f) { V2 h = RoXY(Vector3.Lerp(p, q, 0.5f)); EfBegin(h); EfDown(); Circle(h, 5f, new Rgba(0.01f, 0.05f, 0.04f, 0.8f * a), 12); Arc(h, 6.5f, 1.8f, AnJade.WithAlpha(0.9f * a), 16); EfUp(); EfEnd(); } p = q; }
          if (u1 < 1f || i == 2 && t < at[s][3] + 0.04f) { float ub = Mathf.Max(0f, u1 - 0.06f); Vector3 h = AnSew(q0, to, u1, deep) + bow * Mathf.Sin(MathX.Pi * u1), b = AnSew(q0, to, ub, deep) + bow * Mathf.Sin(MathX.Pi * ub); if (h.z > 0f) AnNeedle(h, (h - b).sqrMagnitude < 0.01f ? new Vector3(1f, 0f, 0f) : h - b, 23f, s == 0 ? AnJade : AnGold, 1f, 1.15f); }
          if (i == 2 && t > at[s][3] + 0.04f && a > 0f) { Vector3 d, e = AnIn(to, 1, out d); AnNeedle(e, d, 22f, s == 0 ? AnJade : AnGold, a, 1.15f); }
          AnPop(to, 15f, t - at[s][i + 1], s == 0 ? AnJade : AnGold); q0 = to;
        }
        if (t > 0.9f && gone < 0f) { float u = MathX.Fmod(t * 3.2f + s * 0.5f, 1f); Vector3 p = Vector3.Lerp(from, AnBodyOf(on[s][0], t, 21f), 1f - u); p.z += 12f * (1f - taut) * Mathf.Sin(MathX.Pi * u); EfPuff(RoXY(p), p.z, 5f, AnPale.WithAlpha(0.9f)); }
      }
      if (taut > 0f && gone < 0f) { V2 c = anHome + AnKnot; AnMark(c, 76f - 26f * RoL(t, 1.14f, knot), taut, t, AnJade); for (int k = 0; k < 4; k++) { Vector3 b = AnFoeAt(k, t, 8f), o = AnFoeAt(k, t - 0.05f, 8f); EfStick(o, b, 1f, 9f, AnJade.WithAlpha(0f), AnJade.WithAlpha(0.4f * taut)); } }
      AnBurst(anHome + AnKnot, 74f, gone, 5, AnPale, AnJade, 130f); if (gone > 0f && gone < 0.5f) for (int i = 0; i < 16; i++) { float u = gone / 0.5f, an = RoH(i + 7) * MathX.Tau; Vector3 c = Ro(anHome + AnKnot + V2.FromAngle(an) * (20f + 70f * RoOut(u, 0f, 1f) * (0.5f + RoH(i))), 26f + 46f * u * (1.2f - u) * RoH(i + 20)), d = RoFace(an * 3f + u * 6f) * 8f; EfStick(c - d, c + d, 1.8f, 0.5f, AnPale.WithAlpha(1f - u), AnJade.WithAlpha(1f - u)); }  // ends of thread
    }

    static float AnLit(int k) => 1.22f + (AnF(k).X - 40f) / 1500f;
    /// A needle with a cone of herb smouldering on its handle.
    void AnMoxa(Vector3 tip, Vector3 dir, float t, float burn, int seed, float a) {
      dir = dir.normalized; AnNeedle(tip, dir, 19f, AnGold, a); Vector3 h = tip - dir * 19f, e = h - dir * (11f * (1f - 0.55f * burn)); EfStick(h + dir * 2f, e, 8.5f, 4.5f, AnHerb.WithAlpha(a), EfShade(AnHerb, 1.25f).WithAlpha(a)); EfStick(Vector3.Lerp(h, e, 0.72f), e, 5.8f, 4.4f, AnEmber.WithAlpha(a), AnHot.WithAlpha(a)); float g = 0.75f + 0.25f * Mathf.Sin(t * 15f + seed); EfPuff(RoXY(e), e.z, 7f * g, AnEmber.WithAlpha(0.75f * a));
      for (int i = 0; i < 7; i++) { float u = MathX.Fmod(RoH(i + seed) + t * 0.75f, 1f); EfPuff(RoXY(e) + new V2(7f * Mathf.Sin(u * 7f + seed + i) * u + 5f * u, 0f), e.z + 4f + 52f * u, 4f + 10f * u, new Rgba(0.72f, 0.9f, 0.78f, 0.3f * a * Mathf.Sin(MathX.Pi * u))); }
    }
    void AnMoxas(float t) {
      const float blow = 1.2f; float out_ = RoL(t, blow, blow + 0.5f), on = RoL(t, blow, blow + 0.06f) * (1f - RoL(t, 1.58f, 1.72f)); V2 ally = anHome + AnAlly["moxa"];
      float[][] set = { new[] { 0.17f, 0f, 0f }, new[] { 0.44f, 1f, 1f }, new[] { 0.445f, 1f, 2f }, new[] { 0.44f, 1f, 8f }, new[] { 0.445f, 1f, 7f } };  // (7, 8: in the floor, either side of the ally)
      float smoke = RoS(t, 0.55f, 0.85f) * (1f - RoL(t, 2.1f, 2.45f)), flare = RoL(t, 1.32f, 1.42f); EfBegin(ally); EfDown(); FanGradient(ally, 52f, AnJade.WithAlpha((0.24f + 0.2f * flare) * smoke), AnJade.WithAlpha(0.06f * smoke), 36); Arc(ally, 52f, 2.2f, AnJade.WithAlpha(0.75f * smoke), 44); EfUp(); EfEnd();
      for (int i = 0; i < 18; i++) { float u = MathX.Fmod(RoH(i + 3) + t * 0.5f, 1f); V2 p = ally + V2.FromAngle(RoH(i + 13) * MathX.Tau + t * 0.6f) * (46f * Mathf.Sqrt(RoH(i + 23))); EfPuff(p, 5f + 44f * u, 9f + 8f * u, new Rgba(0.6f, 0.95f, 0.74f, 0.2f * smoke * Mathf.Sin(MathX.Pi * u))); }
      foreach (var n in set) { int who = (int)n[2], seed = who * 11 + 2; Vector3 a = AnHand((int)n[1], n[0]), dir, into; float lit;
        if (who > 6) { V2 p = ally + new V2(who == 8 ? 34f : -32f, who == 8 ? -16f : 20f); into = Ro(p, 1f); dir = new Vector3(0.25f, 0f, -1f).normalized; lit = 9f; } else { into = AnIn(AnFoeAt(who, t), who == 1 ? 4 : 0, out dir); lit = AnLit(who); }
        float at = n[0] + 0.02f + (into - a).magnitude / 3200f; AnFly(a, into, t, n[0], at, AnEmber, 21f, 1.2f); AnPop(into, 13f, t - at, AnEmber); if (t >= at && t < lit + 0.55f) AnMoxa(into, dir, t, RoL(t, at, 2.2f), seed, 1f - RoL(t, Mathf.Min(lit + 0.3f, 2.1f), Mathf.Min(lit + 0.55f, 2.4f)));
        if (who > 6) continue; float g = t - lit; if (g > 0f) { V2 f = RoXY(AnFoeAt(who, t)); float al = Mathf.Min(1f, g * 14f) * (1f - RoL(g, 0.5f, 0.95f)); EfFire(f, AnFoeAt(who, t, 0f).z, 34f, 74f * (0.5f + 0.5f * RoOut(g, 0f, 0.12f)), al, t, seed); AnBurst(anHome + AnF(who), 50f, g, seed, AnHot, AnEmber); } }
      if (t > 0.72f && t < blow) { Vector3 m = An(8f, 0f, 46f); float k = RoL(t, 0.75f, 1.1f); for (int i = 0; i < 16; i++) { float u = MathX.Fmod(RoH(i) + t * 2f, 1f); Vector3 d = RoFace((RoH(i + 30) - 0.5f) * 2.4f); EfStick(m + d * (54f * (1f - u)), m + d * (54f * (1f - u) + 12f), 2.2f, 0.3f, AnPale.WithAlpha(0.8f * u * k), AnPale.WithAlpha(0f)); } }  // the breath drawn in
      if (on > 0f) {
        Vector3 m = An(14f, 2f, 42f); V2 o = anHome; EfBegin(o); EfDown(); for (int i = 0; i < 6; i++) { float x = 40f + 44f * i, w = 22f + 15f * i, k = on * RoL(out_ * 3.4f, i / 6f, i / 6f + 0.3f); FanGradient(o + new V2(x, 2f), w * 1.5f, AnEmber.WithAlpha(0.34f * k * (1f - i / 8f)), AnEmber.WithAlpha(0f), 28); } EfUp(); EfEnd();
        for (int i = 0; i < 9; i++) { float an = (i - 4) * 0.075f + 0.03f * Mathf.Sin(t * 11f + i * 2f), far = (190f + 70f * RoH(i + 50)) * Mathf.Min(1f, out_ * 3.4f) * (0.9f + 0.1f * Mathf.Sin(t * 17f + i * 3f)); Vector3 dd = new Vector3(Mathf.Cos(an), Mathf.Sin(an), 0f); EfSolidAt(RoXY(m)); EfTongue(EfCam(m), EfCam(m + dd * far + new Vector3(0f, 0f, -24f)) - EfCam(m), 46f, 0f, 1f - 0.05f * Mathf.Abs(i - 4), 0.5f * on, t, i, 14, true); EfSolidDone(); }
        for (int i = 0; i < 110; i++) { float u = MathX.Fmod(RoH(i) + t * 2.1f, 1f); if (u > out_ * 3.4f) continue; float an = (RoH(i + 70) - 0.5f) * 0.66f, far = 16f + 262f * u; V2 p = o + new V2(14f, 2f) + V2.FromAngle(an + 0.05f * Mathf.Sin(t * 8f + i)) * far; float z = Mathf.Lerp(42f, 16f + 26f * (RoH(i + 40) - 0.4f), Mathf.Min(1f, u * 1.6f)), al = on * (1f - u) * Mathf.Min(1f, u * 9f + 0.35f), rr = 7f + 24f * u; EfPuff(p, z, rr, (u < 0.34f ? AnHot : u < 0.68f ? AnEmber : new Rgba(0.75f, 0.2f, 0.05f)).WithAlpha(0.75f * al)); }
        for (int i = 0; i < 26; i++) { float u = MathX.Fmod(RoH(i + 5) + t * 3f, 1f); if (u > out_ * 3.4f) continue; V2 d = V2.FromAngle((RoH(i + 90) - 0.5f) * 0.7f); Vector3 p = Ro(o + d * (20f + 270f * u), Mathf.Lerp(42f, 8f + 44f * RoH(i + 60), u)); EfStick(p, p + new Vector3(d.X, d.Y, 0f) * 15f, 0.4f, 2.6f, AnEmber.WithAlpha(0f), AnHot.WithAlpha(on * (1f - u))); } EfPuff(RoXY(m), m.z, 9f, AnHot.WithAlpha(on)); }
    }

    // ---- Alt
    static readonly float[] AnGateZ = { 5f, 11f, 17f, 23f, 29f };
    void AnGates(float t) {
      const float boom = 1.26f; V2 foe = anHome + AnF(0), me = anHome + AnBody(t); float dash = RoL(t, 0.14f, 0.26f);
      if (dash > 0f && t < 0.5f) { float a = 1f - RoL(t, 0.26f, 0.5f); for (int i = 0; i < 9; i++) { float y = (i - 4) * 3.6f, z = 7f + 26f * RoH(i + 3); V2 s = anHome + new V2(150f * RoL(t, 0.2f + 0.1f * RoH(i), 0.5f), y); EfStick(Ro(s, z), Ro(me + new V2(-6f, y * 0.6f), z), 0.5f, (i % 3 == 0 ? 6f : 3f) * a, AnJade.WithAlpha(0f), (i % 2 == 0 ? AnPale : AnJade).WithAlpha(0.9f * a)); } }
      int lit = 0; while (lit < 5 && t >= AnGate[lit]) lit++; bool b0, b1; Vector3 f = AnFoe(0, t, out b0, out b1); Func<int, Vector3> gate = i => An(f.x - 5f, f.y + 5f, f.z + AnGateZ[i]);
      if (t < boom) { float beat = t > 1.0f ? 0.5f + 0.5f * Mathf.Sin(t * 60f) : 0f; for (int i = 0; i < lit; i++) { Vector3 g = gate(i); float age = t - AnGate[i]; if (i > 0) RoRay(gate(i - 1), g, 1.8f, 1f, AnJade); EfPuff(RoXY(g), g.z, 6f + 3f * beat, AnJade.WithAlpha(0.9f)); EfPuff(RoXY(g), g.z, 2.8f, Rgba.White); RoHoop(g, 4.5f + 2f * beat, 0f, MathX.Pi / 2f - 0.64f, 1.4f, AnPale.WithAlpha(0.95f), 16); AnPop(g, i == 4 ? 30f : 18f, age, AnJade);
          Vector3 dir = new Vector3(1f, -0.2f, 0.05f * (i - 2)); if (age > 0.05f) AnNeedle(g, dir, 15f, AnGold); if (age < 0.12f) { Vector3 h = AnHand(i % 2, t); EfStick(h - new Vector3(26f, 0f, 0f), h, 0.5f, 7f * (1f - age / 0.12f), AnJade.WithAlpha(0f), AnPale.WithAlpha(0.9f)); } } }
      if (t > 1.0f && t < boom) AnMark(foe, 100f, RoL(t, 1.0f, 1.12f), t, AnJade); if (t > 1.2f) { Vector3 h = AnHand(0, 1.22f); AnPop(h, 15f, t - 1.22f, AnGold); }
      AnBurst(foe, 100f, t - boom, 17, AnPale, AnJade, 190f); float go = t - boom; if (go > 0f && go < 0.5f) for (int i = 0; i < 5; i++) { float u = RoL(go, 0.02f * i, 0.22f + 0.05f * i); if (u > 0f && u < 1f) RoHoop(Ro(foe, 10f + 24f * i), 14f + (70f - 8f * i) * RoOut(u, 0f, 1f), i, 0.12f * (i - 2), 4f * (1f - u), AnPale.WithAlpha(1f - u), 34); }  // the five gates opening, one over the other
      AnWisp(Ro(foe, 40f), t, 1.3f, 3, AnJade); AnWisp(Ro(foe, 30f), t, 1.34f, 8, AnJade);
    }

    int anDoll;
    /// The straw doll: its feet at `at`, standing `tall` (1: as it's held).
    void AnStraw(Vector3 at, float face, float size, int stuck, float lie) {
      Rgba straw = new Rgba(0.86f, 0.7f, 0.36f), dark = new Rgba(0.62f, 0.45f, 0.2f), tie = new Rgba(0.8f, 0.12f, 0.16f); MsBegin(new V2(at.x, at.y), face, size, new Rgba(0.2f, 0.1f, 0.04f), 26f); float z = at.z / size; Func<float, float, float, Vector3> v = (x, y, h) => lie > 0.5f ? new Vector3(h - 11f, y, z + 2.5f + x) : new Vector3(x, y, z + h);
      MsLimb(v(0f, 0f, 9f), v(0f, 0f, 16f), 3.3f, 3f, straw); MsLimb(v(0f, -9f, 15.5f), v(0f, 9f, 15.5f), 1.9f, 1.9f, straw); MsLimb(v(0f, -1.6f, 9f), v(0f, -3.6f, 1f), 2f, 1.7f, straw); MsLimb(v(0f, 1.6f, 9f), v(0f, 3.6f, 1f), 2f, 1.7f, straw); MsBlob(v(0f, 0f, 22f), Vector3.right, Vector3.up, Vector3.forward, 4.2f, 4.2f, 4.4f, straw);
      for (int s = -1; s <= 1; s += 2) { MsLimb(v(0f, s * 7.2f, 15.5f), v(0f, s * 8f, 15.5f), 2.4f, 2.4f, tie); MsLimb(v(0f, s * 3.2f, 2.4f), v(0f, s * 3.4f, 1.6f), 2.3f, 2.3f, tie); for (int i = 0; i < 3; i++) MsLimb(v(0f, s * 9f, 15.5f), v((i - 1) * 1.6f, s * 12.5f, 15.5f + (i - 1) * 1.2f), 0.5f, 0.2f, dark); }
      MsLimb(v(0f, 0f, 18.2f), v(0f, 0f, 19f), 2.7f, 2.7f, tie); MsLimb(v(0f, 0f, 11.4f), v(0f, 0f, 12.6f), 3.7f, 3.7f, tie); MsLimb(v(3.6f, -1.6f, 22.6f), v(3.8f, -1.6f, 22.6f), 0.8f, 0.8f, dark); MsLimb(v(3.6f, 1.6f, 22.6f), v(3.8f, 1.6f, 22.6f), 0.8f, 0.8f, dark); MsEnd(MsHeroIds - 4600000 - anDoll++ % 2, face, 0);
      for (int i = 0; i < stuck; i++) { Vector3 tip = at + new Vector3(1f, (i - 1) * 3f, (12f + 2.5f * i) * size); AnNeedle(tip, new Vector3(-0.5f, -0.5f + 0.5f * i, -0.3f), 15f, AnBlood, 1f, 0.8f); }
    }
    void AnDoll(float t) {
      const float last = 1.37f; float bound = RoS(t, 0.26f, 0.44f), end = 1f - RoL(t, last + 0.05f, last + 0.35f); int n = 0; while (n < 3 && t >= AnStab[n]) n++; Vector3 hand = AnHand(1, t); float down = RoL(t, 1.18f, 1.3f);
      if (t > 0.14f && t < 1.9f) { float j = 0f; foreach (float s in AnStab) if (t > s && t < s + 0.14f) j = 2.4f * Mathf.Sin((t - s) * 90f) * (1f - (t - s) / 0.14f); AnStraw(down >= 1f ? An(23f, -1f, 1f) : hand + new Vector3(3f + j, 0f, -11f), down >= 1f ? 0.25f : -0.35f, (down >= 1f ? 1.15f : 1f) * RoL(t, 0.14f, 0.24f) * (1f - RoL(t, 1.75f, 1.9f)) + 0.02f, down >= 1f ? 0 : n, down); }
      Vector3 heart = down >= 1f ? An(23f, -1f, 6f) : hand + new Vector3(3f, 0f, 4f); if (t > last - 0.02f && t < 1.9f) AnNeedle(An(23f, -1f, 2f), new Vector3(0.1f, 0f, -1f), 34f, AnBlood, 1f - RoL(t, 1.75f, 1.9f), 1.5f);
      foreach (float s in AnStab) AnPop(heart, s == last ? 34f : 17f, t - s, AnBlood);
      for (int k = 0; k < 4; k++) {
        V2 c = RoXY(AnFoeAt(k, t)); Vector3 b = AnFoeAt(k, t, 24f); AnMark(anHome + AnF(k), 24f, bound * end, -t, AnBlood); float fl = 0f; foreach (float s in AnStab) if (t >= s && t < s + 0.15f) fl = 1f - (t - s) / 0.15f;
        if (bound > 0f && end > 0f) { Vector3 q = heart; for (int i = 1; i <= 14; i++) { float u = i / 14f; if (u > bound) break; Vector3 p = Vector3.Lerp(heart, b, u) + new Vector3(0f, 0f, (16f + 3f * Mathf.Sin(t * 6f + k)) * Mathf.Sin(MathX.Pi * u)); EfStick(q, p, 1.3f + 2.6f * fl, 1.3f + 2.6f * fl, AnBlood.Mix(Rgba.White, 0.75f * fl).WithAlpha(0.85f * end), AnBlood.Mix(Rgba.White, 0.75f * fl).WithAlpha(0.85f * end)); q = p; } }
        for (int i = 0; i < 4; i++) {  // what the doll feels: a needle as long as a spear, out of the air
          float s = AnStab[i], big = i == 3 ? 1.9f : 1.15f, fall = RoL(t, s - 0.09f, s), a = (t < s - 0.09f ? 0f : 1f) * (1f - RoL(t, s + (i == 3 ? 0.35f : 0.1f), s + (i == 3 ? 0.6f : 0.24f))); if (a <= 0f) continue; Vector3 dir = new Vector3(0.28f * (i == 3 ? 0f : i - 1), 0.1f, -1f).normalized, tip = Ro(anHome + AnF(k), 3f) + new Vector3(0f, 0f, i == 3 ? 0f : 10f); tip -= dir * (150f * (1f - fall * fall)); AnNeedle(tip, dir, 62f * big, AnBlood.Mix(AnRose, 0.25f), 0.92f * a, 2.1f * big); if (fall < 1f) EfStick(tip - dir * (62f * big + 70f), tip - dir * (40f * big), 0.5f, 9f * big, AnBlood.WithAlpha(0f), AnRose.WithAlpha(0.6f)); AnPop(Ro(anHome + AnF(k), i == 3 ? 8f : 22f), 20f * big, t - s, AnBlood); }
        AnBurst(anHome + AnF(k), 44f, t - last, 31 + 9 * k, AnRose, AnBlood); if (k < 2) foreach (float s in new[] { 0.54f, 0.76f }) AnWisp(AnFoeAt(k, s, 26f), t, s, k * 7 + 1, AnJade); AnWisp(AnFoeAt(k, last, 26f), t, last + 0.04f + 0.03f * k, k * 5 + 2, AnJade);
      }
    }

    /// The glass: how far out its side is, `u` of the way up it.
    static float AnBell(float u) => u < 0.06f ? 1.05f - u : Mathf.Sqrt(Mathf.Max(0f, 1f - Mathf.Pow((u - 0.06f) / 0.94f, 2.7f))) * (0.99f + 0.07f * Mathf.Sin(MathX.Pi * u));
    void AnGlass(V2 c, float R, float H, float z0, float a, float fog) {
      if (a <= 0.01f) return; EfBegin(c); const int bands = 9, segs = 32; Vector3 toCam = -pvFwd;
      for (int k = 0; k < bands; k++) { float u0 = k / (float)bands, u1 = (k + 1) / (float)bands, r0 = R * AnBell(u0), r1 = R * AnBell(u1), za = z0 + H * u0, zb = z0 + H * u1, sl = Mathf.Atan2(r0 - r1, H / bands);
        for (int i = 0; i < segs; i++) { V2 u = V2.FromAngle(i * MathX.Tau / segs), v = V2.FromAngle((i + 1) * MathX.Tau / segs), m = (u + v) * 0.5f; var n = new Vector3(m.X * Mathf.Cos(sl), m.Y * Mathf.Cos(sl), Mathf.Sin(sl)); float face = Mathf.Abs(Vector3.Dot(n, toCam)), lit = Mathf.Max(0f, Vector3.Dot(n, EfToLight)); lit = lit * lit * lit * lit; Rgba col = new Rgba(0.62f, 0.95f, 0.86f).Mix(Rgba.White, 0.4f * lit + 0.4f * fog); Color ink = EfInk(col.WithAlpha(a * (0.07f + 0.55f * (1f - face) * (1f - face) + 0.3f * lit + 0.16f * fog * (1f - u0)))); EfSliceAt(c + m * r0); EfQuadCam(EfCam(EfV(c + u * r0, za)), EfCam(EfV(c + v * r0, za)), EfCam(EfV(c + v * r1, zb)), EfCam(EfV(c + u * r1, zb)), ink, ink, ink, ink); } } EfEnd();
      RoHoop(Ro(c, z0 + 3f), R * 1.04f, 0f, 0f, 6.5f, new Rgba(0.75f, 1f, 0.92f, 0.85f * a), 44); RoHoop(Ro(c, z0 + 7f), R * 1.0f, 0f, 0f, 2f, Rgba.White.WithAlpha(0.8f * a), 44);
      foreach (float an in new[] { 2.5f, 2.72f, 0.5f }) { Vector3 q = default(Vector3); for (int i = 0; i <= 8; i++) { float u = 0.2f + 0.62f * i / 8f; V2 d = V2.FromAngle(an); Vector3 p = EfV(c + d * (R * AnBell(u)), z0 + H * u); if (i > 0) EfStick(q, p, an == 2.5f ? 7f : 3f, an == 2.5f ? 7f : 3f, Rgba.White.WithAlpha(0.6f * a), Rgba.White.WithAlpha(0.6f * a)); q = p; } }
      EfStick(Ro(c, z0 + H - 2f), Ro(c, z0 + H + 9f), 13f, 9f, new Rgba(0.7f, 1f, 0.9f, 0.9f * a), Rgba.White.WithAlpha(0.9f * a)); EfBall(c, z0 + H + 14f, 9f, new Rgba(0.75f, 1f, 0.92f, 0.95f * a), 14);
    }
    void AnCups(float t) {
      const float shut = 0.47f, pop = 1.28f, R = 92f, H = 112f; V2 c = anHome + AnCup; float drop = RoL(t, 0.38f, shut), up = RoL(t, pop, pop + 0.34f), a = RoL(t, 0.1f, 0.24f) * (1f - RoL(t, pop + 0.12f, pop + 0.42f)), suck = RoS(t, 0.54f, 1f) * (t < pop ? 1f : 0f), z0 = t < pop ? 96f * (1f - drop * drop) + 10f * RoS(t, 0.12f, 0.34f) * (1f - drop) : 130f * RoOut(up, 0f, 1f), squash = t > shut && t < shut + 0.2f ? 0.08f * Mathf.Sin((t - shut) * 31f) * (1f - (t - shut) / 0.2f) : 0f; squash -= 0.07f * suck;
      if (t > 0.12f && t < shut) { float k = RoL(t, 0.12f, 0.3f); EfBegin(c); EfDown(); Circle(c, R, AnJade.WithAlpha(0.13f * k), 48); Arc(c, R, 2.4f, AnPale.WithAlpha(0.9f * k), 56); EfUp(); EfEnd(); }
      float burn = RoL(t, 0.14f, 0.26f) * (1f - RoL(t, 0.5f, 0.6f));  // the flame that empties it
      if (burn > 0f) { EfFire(c, z0 + 26f, 46f, 74f * burn, burn, t, 3f); EfPuff(c, z0 + 46f, 40f, AnEmber.WithAlpha(0.4f * burn)); AnGlow(c, 110f, AnEmber.WithAlpha(0.4f * burn)); } Vector3 h0 = Vector3.Lerp(AnHand(0, t), AnHand(1, t), 0.5f); if (t > 0.08f && t < 0.24f) { Vector3 to = Ro(c, z0 + 30f); float u = RoL(t, 0.12f, 0.22f); Vector3 p = Vector3.Lerp(h0, to, u) + new Vector3(0f, 0f, 40f * Mathf.Sin(MathX.Pi * u)); EfPuff(RoXY(p), p.z, 9f, AnHot); EfPuff(RoXY(p), p.z, 16f, AnEmber.WithAlpha(0.6f)); }
      if (suck > 0f) { EfBegin(c); EfDown(); FanGradient(c, R, new Rgba(0.5f, 0.03f, 0.1f, 0.55f * suck), new Rgba(0.9f, 0.2f, 0.28f, 0.3f * suck), 44); for (int k = 0; k < 3; k++) { float u = MathX.Fmod(t * 2.2f + k / 3f, 1f); Arc(c, R * (1f - u), 2.2f, AnRose.WithAlpha(0.8f * u * suck), 48); } EfUp(); EfEnd();
        for (int i = 0; i < 26; i++) { float u = MathX.Fmod(RoH(i) + t * 1.7f, 1f), an = RoH(i + 40) * MathX.Tau; Func<float, Vector3> way = q => Ro(c + V2.FromAngle(an + 2.6f * q) * (R * 0.88f * (1f - 0.8f * q)), 4f + 88f * q * q); EfStick(way(Mathf.Max(0f, u - 0.12f)), way(u), 0.4f, 3f, AnPale.WithAlpha(0f), AnPale.WithAlpha(0.8f * suck * Mathf.Min(1f, 4f * u) * (1f - u * 0.5f))); } }
      AnGlass(c, R * (1f - squash * 0.6f), H * (1f + squash), z0, a, suck);
      if (t < pop && t > shut) { V2 l = RoXY(AnHand(0, t)), r = RoXY(AnHand(1, t)); V2 m = (l + r) * 0.5f; float k = 0.5f + 0.5f * Mathf.Sin(t * 40f); for (int i = 0; i < 3; i++) EfWave(m + new V2(10f, 0f), 12f + 9f * i + 3f * k, 9f, AnPale.WithAlpha(0.5f - 0.12f * i), 20); }
      float s0 = t - shut; if (s0 > 0f && s0 < 0.35f) { float k = s0 / 0.35f; EfBegin(c); EfWave(c, R + 46f * RoOut(k, 0f, 1f), 30f * (1f - k), AnPale.WithAlpha(0.9f * (1f - k)), 52); EfEnd(); for (int i = 0; i < 18; i++) { V2 d = V2.FromAngle(i * MathX.Tau / 18f); EfPuff(c + d * (R + 10f + 40f * RoOut(k, 0f, 1f)), 5f + 8f * k, 11f * (1f - 0.4f * k), new Rgba(0.6f, 0.62f, 0.6f, 0.5f * (1f - k))); } }
      float g = t - pop; if (g > 0f) { float f = 1f - RoL(g, 0.5f, 1f); EfBegin(c); EfDown(); Circle(c, R * 0.97f, new Rgba(0.85f, 0.16f, 0.26f, 0.35f * f), 48); Arc(c, R * 0.97f, 7f, new Rgba(0.95f, 0.25f, 0.34f, 0.75f * f), 56); EfUp(); EfEnd(); AnBurst(c, R + 14f, g, 41, AnPale, AnJade, 150f);  // the round mark it leaves
        for (int i = 0; i < 5; i++) AnWisp(Ro(c + V2.FromAngle(i * 1.3f) * 30f, 50f), t, pop + 0.03f + 0.03f * i, i * 3 + 4, AnJade); }
    }

    // the veins: which way, how far
    static readonly float[][] AnVeins = { new[] { -0.46f, 205f }, new[] { -0.13f, 262f }, new[] { 0.14f, 285f }, new[] { 0.52f, 215f }, new[] { 0.9f, 132f }, new[] { -1.05f, 140f }, new[] { 2.5f, 90f }, new[] { 3.7f, 95f } };
    const float AnPlant = 0.63f, AnRun = 680f;
    static float AnRise(int k) => AnPlant + 0.05f + (AnF(k) - new V2(24f, 0f)).Length / AnRun;
    static V2 AnVeinAt(int i, float d) { var v = AnVeins[i]; V2 w = V2.FromAngle(v[0]); return anHome + new V2(24f, 0f) + w * d + w.Orthogonal() * (11f * Mathf.Sin(d * 0.045f + i * 2f) * Mathf.Min(1f, d / 50f)); }
    void AnVein(float t) {
      V2 at = anHome + new V2(24f, 0f); float g = t - AnPlant, a = 1f - RoL(t, 1.6f, 2.05f); Vector3 dir; Vector3 tip; const float len = 78f;
      if (t < AnPlant) { Vector3 h = AnHand(0, t); float turn = RoS(t, 0.16f, 0.46f); dir = Vector3.Lerp(new Vector3(0.7f, 0f, -0.5f), new Vector3(0.12f, 0f, -1f), turn).normalized; tip = h + dir * (len * 0.6f); if (t > 0.06f) AnNeedle(tip, dir, len * RoL(t, 0.06f, 0.2f) + 4f, AnGold, 1f, 2.5f); if (t > 0.5f) EfStick(tip - dir * (len + 50f), tip - dir * (len * 0.7f), 0.5f, 12f, AnGold.WithAlpha(0f), AnHot.WithAlpha(0.7f)); for (int i = 0; i < 12; i++) { float u = MathX.Fmod(RoH(i) + t * 1.9f, 1f); AnMote(h + RoFace(RoH(i + 9) * MathX.Tau) * (34f * (1f - u)), 2f, RoL(t, 0.15f, 0.3f) * u, AnGold); } return; }
      for (int i = 0; i < AnVeins.Length; i++) {  // the earth's own meridians, lit from where it's pricked
        float far = Mathf.Min(AnVeins[i][1], g * AnRun); V2 mid = AnVeinAt(i, far * 0.5f); EfBegin(mid); EfDown(); V2 p = at; for (float d = 8f; d <= far; d += 8f) { V2 q = AnVeinAt(i, d); float w = (1f - 0.6f * d / AnVeins[i][1]), pulse = 0.7f + 0.3f * Mathf.Sin(d * 0.07f - t * 16f); Line(p, q, 17f * w, AnDeep.WithAlpha(0.55f * a)); Line(p, q, 7f * w, AnJade.WithAlpha(0.95f * a * pulse)); Line(p, q, 2.6f * w, AnPale.WithAlpha(a)); if (((int)(d / 8f)) % 5 == 3) { V2 n = (q - p).Normalized().Orthogonal() * ((int)(d / 8f) % 2 == 0 ? 1f : -1f); Line(q, q + (n + (q - p).Normalized()) * (15f * w), 3.4f * w, AnJade.WithAlpha(0.85f * a)); } p = q; } EfUp(); EfEnd();
        if (far < AnVeins[i][1] || g < AnVeins[i][1] / AnRun + 0.12f) for (int j = 0; j < 7; j++) { float d = far - 11f * j; if (d < 8f) break; V2 q = AnVeinAt(i, d), n = (q - AnVeinAt(i, d - 4f)).Normalized(); float h = (26f - 3.2f * j) * (far >= AnVeins[i][1] ? 1f - RoL(g, AnVeins[i][1] / AnRun, AnVeins[i][1] / AnRun + 0.12f) : 1f); if (h > 1f) EfCrystal(Ro(q, 0f), Ro(q - n * (h * 0.45f), h), 4.4f - 0.4f * j, AnDeep, AnPale, 0.4f, 0.8f); }  // (a dragon's back, breaking the floor as it runs)
      }
      for (int k = 0; k < 4; k++) { float e = t - AnRise(k); if (e < 0f) continue; V2 c = anHome + AnF(k); float f = 1f - RoL(e, 0.1f, 0.6f); AnBurst(c, 42f, e, 51 + 8 * k, AnPale, AnJade); if (f > 0f) { float h = 130f * RoOut(e, 0f, 0.2f); RoShaft(c, 34f * f, h, AnJade.WithAlpha(0.75f * f)); RoShaft(c, 15f * f, h * 1.1f, AnPale.WithAlpha(0.95f * f)); for (int i = 0; i < 10; i++) { float u = MathX.Fmod(RoH(i + k) + e * 2.2f, 1f); Vector3 d = Ro(c + V2.FromAngle(RoH(i + 30 + k) * MathX.Tau) * (8f + 16f * u), h * u); EfStick(d, d + new Vector3(0f, 0f, 14f), 3f, 0.4f, AnPale.WithAlpha(f), AnJade.WithAlpha(0f)); } } }
      V2 al = anHome + AnAlly["vein"]; float on = RoL(g, 0.1f, 0.25f) * a; if (on > 0f) { RoShaft(al, 44f, 74f, AnJade.WithAlpha(0.28f * on)); AnMark(al, 28f, on, t, AnJade); }
      dir = new Vector3(0.12f, 0f, -1f).normalized; tip = Ro(at, 0f) + dir * 4f; float shake = g < 0.3f ? 1.6f * Mathf.Sin(g * 120f) * (1f - g / 0.3f) : 0f; AnNeedle(tip + new Vector3(shake, 0f, 0f), dir, len, AnGold, 1f - RoL(t, 1.8f, 2.05f), 2.5f); Vector3 bead = tip - dir * len; EfPuff(RoXY(bead), bead.z, 15f, AnHot.WithAlpha(0.6f * a * (0.8f + 0.2f * Mathf.Sin(t * 20f)))); AnBurst(at, 62f, g, 9, AnHot, AnGold, 170f);
    }

    static readonly V2 AnCast = new V2(34f, 9f);  // (where their shadows lie)
    void AnShade(V2 c, float a, float grow, float wob) {
      V2 d = AnCast.Normalized(), n = d.Orthogonal(), m = c + AnCast * (0.5f * grow); float len = 10f + 24f * grow; EfBegin(c); EfDown(); V2 q = V2.Zero; for (int i = 0; i <= 26; i++) { float an = i * MathX.Tau / 26f, r = 1f + 0.1f * Mathf.Sin(an * 5f + wob) * grow; V2 p = m + d * (Mathf.Cos(an) * len * r) + n * (Mathf.Sin(an) * 13f * r * (1f - 0.25f * Mathf.Cos(an))); if (i > 0) { VTri(m, new Rgba(0.03f, 0f, 0.08f, 0.95f * a), q, new Rgba(0.06f, 0.01f, 0.14f, 0.88f * a), p, new Rgba(0.06f, 0.01f, 0.14f, 0.88f * a)); Line(q, p, 2.2f, AnInk.WithAlpha(0.95f * a)); } q = p; } EfUp(); EfEnd();
    }
    void AnShadow(float t) {
      const float rip = 1.4f; float held = RoL(t, 0.36f, 0.46f), gone = t - rip, a = held * (1f - RoL(gone, 0.3f, 0.7f));
      for (int k = 0; k < 4; k++) {
        V2 home = anHome + AnF(k), pin = home + AnCast; Vector3 to = Ro(pin, 1f), from = AnHand(k % 2, 0.27f); float t0 = 0.255f + 0.012f * k, t1 = t0 + 0.02f + (to - from).magnitude / 2600f; AnShade(home, a, 0.4f + 0.6f * held, t * 5f + k); AnFly(from, to, t, t0, t1, AnInk, 24f, 1.25f); AnPop(to, 16f, t - t1, AnInk);
        Vector3 dir = new Vector3(0.35f, 0.05f, -1f).normalized; if (t >= t1 && gone < 0f) { float q = t - t1 < 0.25f ? 2f * Mathf.Sin((t - t1) * 110f) * (1f - (t - t1) / 0.25f) : 0f; AnNeedle(to + new Vector3(q, 0f, 0f), dir, 27f, AnInk.Mix(Rgba.White, 0.15f), 1f, 1.35f); Vector3 f = AnFoeAt(k, t, 3f); for (int i = -1; i <= 1; i++) { Vector3 s = Ro(pin, 1.5f); V2 n = AnCast.Orthogonal().Normalized() * (7f * i); EfStick(s, new Vector3(f.x + n.X, f.y + n.Y, 6f + 9f * (1 + i)), 2.2f, 1.1f, AnInk.WithAlpha(0.95f * held), AnLilac.WithAlpha(0.95f * held)); } }  // the shadow's strands, holding on
        if (gone >= 0f) { float u = RoOut(gone, 0f, 0.09f) * (1f - RoS(gone, 0.28f, 0.5f)); if (u > 0.02f) for (int i = 0; i < 6; i++) { V2 s = home + AnCast * (-0.25f + 0.24f * i) + AnCast.Orthogonal().Normalized() * (9f * (i % 2 == 0 ? 1f : -1f)); float h = (38f + 30f * RoH(i + k * 7)) * u; EfCrystal(Ro(s, 0f), Ro(s + new V2(-13f, 3f * (i % 3 - 1)), h), 6.5f, new Rgba(0.05f, 0.01f, 0.12f), AnInk, 0.45f, 0.9f, 0.5f); } AnBurst(home + AnCast * 0.3f, 48f, gone, 61 + 9 * k, AnLilac, AnInk);
          Vector3 back = AnHand(0, rip + 0.04f); AnFly(to + new Vector3(0f, 0f, 8f), back, t, rip, rip + 0.13f, AnInk, 24f, 1.2f); AnWisp(Ro(home, 30f), t, rip + 0.06f + 0.03f * k, k * 4 + 6, AnJade); }
      }
      if (t > 0.1f && t < 0.42f) { float u = RoL(t, 0.12f, 0.3f), f = 1f - RoL(t, 0.28f, 0.42f); V2 me = anHome; EfSweep(me, 20f, 40f, -4.2f + 4.4f * u - 2.4f, -4.2f + 4.4f * u, 16f, 18f, AnInk.WithAlpha(0.45f * f), AnLilac.WithAlpha(0.95f * f), 3f); }
      if (t > 0.5f && gone < 0f) { Vector3 h = AnHand(1, t) + new Vector3(0f, 0f, 7f); float k = RoL(t, 0.5f, 0.7f), b = 0.5f + 0.5f * Mathf.Sin(t * 30f); EfPuff(RoXY(h), h.z, 7f + 3f * b, AnInk.WithAlpha(0.8f * k)); AnGlow(anHome, 46f, AnInk.WithAlpha(0.4f * k)); for (int i = 0; i < 4; i++) { Vector3 s = Ro(anHome + AnF(i) + AnCast, 2f); EfStick(h, s, 0.9f, 0.9f, AnLilac.WithAlpha(0.35f * k), AnInk.WithAlpha(0.35f * k)); } }
    }

    void AnFx(float t0) {
      if (anLook == null || anLook.StartsWith("today")) return; if (anClip == null) anClip = new KtClip(AnClips[anLook]); float t = anT;
      switch (anLook) { case "pin": AnPin(t); break; case "stitch": AnStitch(t); break; case "moxa": AnMoxas(t); break; case "gates": AnGates(t); break; case "doll": AnDoll(t); break; case "cup": AnCups(t); break; case "vein": AnVein(t); break; case "shadow": AnShadow(t); break; }
      int n = 0; foreach (float h in AnHeals) RoHealed(anHome + AnAlly[anLook], t - h, 13 * n++);
    }
  }
}
static partial class Shot {
  static bool NeedleClip(string name, Action frame) {
    var env = Environment.GetEnvironmentVariable("NEEDLEMOCK"); if (env == null) return false;
    var q = env.Split(','); string look = q[0]; int every = q.Length > 1 ? int.Parse(q[1]) : 1, n = 0; var inv = System.Globalization.CultureInfo.InvariantCulture; const BindingFlags inst = BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance; var g = host.Game; g.Bot = false; bool today = look.StartsWith("today");
    g.Enemies.Clear(); g.Bullets.Clear(); g.Zones.Clear(); g.Orbs.Clear(); g.Coins.Clear(); g.Loots.Clear(); g.Patches.Clear(); g.Props.Clear(); g.Minions.Clear(); g.Effects.Clear(); g.RoomsUp = false; g.Layout = LayoutId.Open; g.LayoutAge = 5f;
    V2 home = new V2(640f, 460f); foreach (var p in g.Players.Values) { p.Stats = new Stats(); p.AegisT = 0f; foreach (var sl in p.Slots) sl.Id = AbilityId.None; if (p != me) p.Pos = p.Disp = new V2(150f, 820f); }
    me.Kit = Kit.Ninja; me.Role = Role.Healer; me.Def = Defs.Get(Role.Healer); me.Weapon = Defs.WeaponOf(WeaponId.AcupunctureNeedles); me.MaxHp = me.Hp = me.Def.Hp; me.Pos = me.Disp = home; me.Aim = 0f;
    var ally = g.Players.Values.First(p => p != me); ally.Kit = Kit.Soldier; ally.Role = Role.Dps; ally.Def = Defs.Get(Role.Dps); ally.Weapon = Defs.Weapon(Role.Dps, Kit.Soldier, 0); ally.MaxHp = ally.Def.Hp; ally.Hp = ally.MaxHp * 0.35f;
    ArenaApp.anLook = look; ArenaApp.anHome = home; var spots = ArenaApp.AnFoes[look]; var foes = new List<Enemy>(); V2 mate = home + ArenaApp.AnAlly[look];
    foreach (var s in spots) { var e = (Enemy)typeof(Game).GetMethod("SpawnEnemyAt", inst).Invoke(g, new object[] { EnemyType.Grunt, home + s, 0f, 0, false }); e.SpawnT = 0f; e.Spawning = false; e.Pos = e.Disp = home + s; e.Ang = MathX.Pi; e.Hp = e.MaxHp = 1e6f; foes.Add(e); }
    var set = new Action<string, object>((k, v) => typeof(ArenaApp).GetField(k, f2).SetValue(app, v)); V2 cam = home + ArenaApp.AnLookAt[look]; Input.mousePosition = new Vector3(-400f, 360f, 0f); float zoom = float.Parse(Environment.GetEnvironmentVariable("NMZOOM") ?? "3", inv);
    var stops = ArenaApp.AnStops; Func<float, float> script = real => { float t = real; for (int i = 0; i < stops.Length; i += 2) if (t > stops[i]) t = Mathf.Max(stops[i], t - stops[i + 1]); return t; }; float len = ArenaApp.AnEnd; for (int i = 1; i < stops.Length; i += 2) len += stops[i]; var steps = new List<string>(); float was = 0f;
    for (int i = -60; i < len * 60f; i++) {
      float real = Mathf.Max(0f, i / 60f), t = script(real), dt = i <= 0 ? 1f / 60f : Mathf.Max(0f, t - was); was = t; ArenaApp.anT = t; g.State = MatchState.Fighting; me.InvulnT = 0f; me.Flash = 0f; me.Hp = me.MaxHp; me.Pos = me.Disp = home + (today ? V2.Zero : ArenaApp.AnBody(t)); me.Aim = 0f; me.AimAt = me.Pos + new V2(220f, 0f);
      ally.Pos = ally.Disp = mate; ally.Aim = 0f; ally.InvulnT = 0f; ally.Flash = 0f; Vector3[] spot = new Vector3[foes.Count];
      if (today) {  // the game itself: Fire held at the ally with an enemy in the way, or three presses of the Alt
        if (i < 0) ally.Hp = ally.MaxHp * 0.35f; bool alt = look == "today-alt" && i >= 0 && (i % 57) < 3 && i < 130, fire = look == "today" && i >= 6 && i < 108; V2 aim = look == "today" ? mate : foes[i < 114 ? 0 : 1].Pos; for (int k = 0; k < foes.Count; k++) { foes[k].Pos = foes[k].Disp = home + spots[k]; foes[k].FireT = 99f; foes[k].Speed = 0f; }
        host.Poll(); g.FixedStep(1f / 60f, new PlayerInput { AimAt = aim, Fire = fire, WeaponAction = alt }); g.Update(1f / 60f); me.Pos = me.Disp = home; me.AimAt = aim; me.Aim = (aim - home).Angle; for (int k = 0; k < foes.Count; k++) foes[k].Pos = foes[k].Disp = home + spots[k]; foreach (var p in g.Players.Values) p.Disp = p.Pos;
      } else { g.Effects.Clear(); ally.Hp = ally.MaxHp * (0.35f + 0.2f * ArenaApp.AnHeals.Count(h => t > h)); }
      for (int k = 0; k < foes.Count && !today; k++) { var e = foes[k]; bool fl, st; Vector3 at = ArenaApp.AnFoe(k, t, out fl, out st);
        e.Pos = e.Disp = home + new V2(at.x, at.y); e.Ang = MathX.Pi; e.StunT = st ? 0.3f : 0f; e.FireT = 99f; e.AirFrom = 0f; e.AirMax = 0.96f; e.AirT = at.z <= 0.3f ? 0f : 0.96f * (1f - Mathf.Asin(Mathf.Clamp01(at.z / 60.8f)) / MathX.Pi); e.Flash = fl ? 0.1f : 0f; }
      Time.time += dt; Time.unscaledTime += dt; Time.deltaTime = Time.unscaledDeltaTime = dt; Time.frameCount++; V2 shake = V2.Zero; var sh = ArenaApp.AnShakes; for (int k = 0; k < sh.Length; k += 2) { float a = t - sh[k]; if (a >= 0f && a < 0.25f) shake += V2.FromAngle(real * 95f + k) * (sh[k + 1] * (1f - a / 0.25f) * 0.6f); }
      set("camZoom", zoom); set("camFocus", (Environment.GetEnvironmentVariable("NMBODY") == "1" ? me.Pos + new V2(6f, -10f) : cam) + shake); set("tdLean", V2.Zero); set("aimLine", false); set("trauma", 0f);
      if (i >= 0 && i % every == 0) { GpuRecord(name + "-" + n++.ToString("000"), true, frame); steps.Add(Environment.GetEnvironmentVariable("NMLABEL") == "1" ? t.ToString("0.00", inv) : ""); } else { Graphics.Card = (m, x, y, z) => { }; frame(); Graphics.Card = null; }
      GL.Tris.Clear(); GUI.Log.Clear();
    }
    File.WriteAllLines(name + ".steps", steps); Console.Error.WriteLine("{0} frames", n); Environment.Exit(0); return true;
  }
}
