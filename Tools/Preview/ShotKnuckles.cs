using System; using System.Collections.Generic; using System.IO; using System.Linq; using System.Reflection; using Arena; using UnityEngine;
// KNCLIP=<show>[,<every>[,<slow only 1>]] (GPU=1 VIEW=3d; knuckles.sh runs it): a mockup moveset for the Arc Knuckles (Views/Models/KnuckleMoves.cs) played on five
// grunts, scripted here: at the game's speed, then slowed (KNSLOW, default 0.35). Shows: skybreaker, shortcircuit, faultline (the combos), drop, chainfist, slam, storm (the
// Alts). Each frame as it goes to the graphics card (x-000.gpu, ...), and x.steps: the move each shows. KNZOOM (3.6).
static partial class Shot {
  sealed class KnStep {
    public string Name, Pose, You; public float Dur; public string[] Foes = new string[5]; public List<KeyValuePair<float, Action>> Do = new List<KeyValuePair<float, Action>>();
    public KnStep At(float t, Action a) { Do.Add(new KeyValuePair<float, Action>(t, a)); return this; }
    public KnStep Foe(int i, string keys) { Foes[i] = keys; return this; }  // "t dx dy z turn, ...": on from where it is; turn in degrees, away from you
  }
  const float KnU = 0.693f;  // px a unit of a DPS figure: the poses, and the heights given here
  static ArenaApp.KnShow knS; static int knHold; static float knShake; static V2 knYou; static V2[] knFoe = new V2[5]; static float[] knZ = new float[5], knTurn = new float[5]; static List<Enemy> knE = new List<Enemy>();
  static ArenaApp.KnMark KnAdd(ArenaApp.KnLook look, float x, float y, float z, float size, float dir = 0f, bool gold = false, float a = 0f, float b = 0f, float c = 0f) {
    var m = new ArenaApp.KnMark { Look = look, At = new Vector3(knYou.X + x, knYou.Y + y, z * KnU), To = new Vector3(a, b, c), T = knS.T, Size = size, Dir = dir * MathX.Pi / 180f, Gold = gold }; knS.Marks.Add(m); return m;
  }
  static void KnHurt(int i, float n = 30f) { knE[i].Flash = 0.12f; }
  /// A blow on foe `i`: its mark at the fist's height, the frames held, the shake.
  static void KnBlow(int i, float z, float size, int hold, float dir = 0f, float up = 0f, bool gold = false) {
    V2 d = knFoe[i] - knYou; KnAdd(ArenaApp.KnLook.Hit, d.X - 13f, d.Y, z, size, dir, gold, 0f, 0f, up); KnHurt(i); knHold = Math.Max(knHold, hold); knShake = Math.Max(knShake, size * 2f);
  }
  static void KnShocked(int i, float s = 0.5f) { V2 d = knFoe[i] - knYou; KnAdd(ArenaApp.KnLook.Shock, d.X, d.Y, 18f, s, 0f, false, 22f); KnHurt(i, 12f); }

  const string KnGuard = "h 0 13 7 35|l 0 20 -6 34|b 0 0 0|g 0 0|c 0 4|n 0 11|w 0 20|R 0 -7 7|L 0 8 -6";
  static List<KnStep> KnMoves(string show) {
    var s = new List<KnStep>(); Func<string, float, string, string, KnStep> add = (name, dur, you, pose) => { var q = new KnStep { Name = name, Dur = dur, You = you, Pose = pose }; s.Add(q); return q; };
    const string gR = "13 7 35", gL = "20 -6 34";
    Action jab = () => add("1  Jab", 0.2f, "0 0 0,.05 7 0",
        "h 0 " + gR + "|l 0 " + gL + ",.025 15 -8 33,.06 41 -1 33,.1 41 -1 33,.2 " + gL + "|b 0 0 0,.03 0 1,.09 0 1,.12 0 0|n 0 11,.06 20,.1 20,.2 12|w 0 20,.03 14,.06 40,.1 40,.2 20|c 0 4,.06 7,.2 5|R 0 -7 7,.06 -9 7|L 0 8 -6,.05 15 -5,.2 12 -6")
      .Foe(0, "0 0 0 0 0,.06 0 0 0 0,.09 5 0 0 14,.2 6 0 0 3").At(0.06f, () => KnBlow(0, 33f, 0.75f, 2));
    Action cross = () => add("2  Cross", 0.24f, "0 0 0,.08 8 0",
        "h 0 " + gR + ",.035 6 12 33,.08 42 2 33,.13 42 2 33,.24 " + gR + "|l 0 " + gL + ",.08 13 -9 35|b 0 0 0,.045 1 0,.11 1 0,.14 0 0|n 0 12,.08 26,.13 26,.24 12|w 0 24,.035 34,.08 -42,.13 -42,.24 10|c 0 5,.08 8,.24 5|R 0 -9 7,.08 -5 5,.24 -6 7|L 0 12 -6,.08 16 -6")
      .Foe(0, "0 0 0 0 3,.08 0 0 0 3,.12 7 0 0 24,.24 8 0 0 6").At(0.08f, () => KnBlow(0, 33f, 1f, 3));
    if (show == "skybreaker") {
      jab(); cross();
      add("3  Rising Uppercut", 0.42f, "0 0 0,.12 10 0,.3 20 0",
        "h 0 13 7 33,.1 6 13 13,.15 24 5 30,.2 13 5 58,.34 12 6 58,.42 14 8 44|l 0 16 -9 35,.12 14 -12 30,.24 4 -15 22,.42 16 -10 36|b 0 0 0,.11 1 0,.22 1 0,.28 0 0|g 0 0,.1 .8,.2 .8,.35 .2|c 0 5,.1 13,.15 6,.2 -2,.42 1|n 0 14,.1 30,.17 4,.24 -14,.42 6|w 0 14,.1 44,.17 -22,.24 -34,.42 0"
        + "|u 0 0,.13 0,.28 34,.42 38|y 0 0,.17 0,.4 -360|R 0 -6 7 0,.12 -6 8 0,.24 6 6 11,.42 0 6 8|L 0 12 -6 0,.12 14 -7 0,.24 -3 -5 0,.42 6 -5 4")
        .Foe(0, "0 0 0 0 6,.15 0 0 0 6,.22 12 0 26 -20,.42 20 0 50 -42").Foe(1, "0 0 0 0 0,.16 0 0 0 0,.26 6 4 20 -14,.42 10 8 38 -32").Foe(2, "0 0 0 0 0,.16 0 0 0 0,.26 6 -4 18 -14,.42 10 -8 34 -30")
        .At(0.15f, () => { KnBlow(0, 30f, 1.35f, 5, 0f, 2.2f); KnHurt(1); KnHurt(2); KnAdd(ArenaApp.KnLook.Leap, 6f, 0f, 0f, 64f); });
      var air = add("4  Air Flurry", 0.4f, "0 0 0,.05 6 0,.4 12 0",
        "h 0 14 8 44,.04 40 3 40,.08 18 9 37,.13 8 11 36,.2 41 2 35,.25 18 9 37,.3 6 13 36,.36 43 0 36,.4 43 0 36|l 0 16 -10 36,.05 14 -10 36,.12 41 -2 37,.17 18 -9 36,.28 41 -3 34,.33 15 -10 36,.4 12 -12 36|b 0 1 0,.05 1 1,.13 1 1,.38 1 1,.4 1 0|g 0 .4,.4 .8"
        + "|u 0 38,.2 42,.4 41|n 0 8,.06 22,.4 26|w 0 0,.04 -34,.12 36,.2 -34,.28 36,.36 -44,.4 -44|c 0 1|p 0 4,.2 10,.4 6|R 0 0 6 8,.4 -9 7 9|L 0 6 -5 4,.4 5 -5 10")
        .Foe(0, "0 0 0 50 -42,.1 4 0 54 -30,.2 6 0 55 -44,.3 8 0 53 -30,.36 8 0 52 -30,.4 12 0 50 -52").Foe(1, "0 0 0 38 -32,.2 2 0 42 -40,.4 4 0 34 -50").Foe(2, "0 0 0 34 -30,.2 2 0 38 -40,.4 4 0 32 -50");
      foreach (var hit in new[] { 0.04f, 0.12f, 0.2f, 0.28f, 0.36f }) { float h = hit; air.At(h, () => { KnBlow(0, 72f, h > 0.3f ? 1.1f : 0.65f, h > 0.3f ? 3 : 1); }); }
      add("5  Meteor Hammer", 0.75f, "0 0 0,.12 6 0,.2 16 0",
        "h 0 38 3 38,.1 -2 3 56,.15 2 3 55,.2 25 4 10,.4 25 4 10,.75 " + gR + "|l 0 14 -10 38,.1 -2 -3 56,.15 2 -3 55,.2 25 -4 10,.4 25 -4 10,.75 " + gL + "|b 0 0 0,.13 1 1,.21 1 1,.24 0 0|g 0 .8,.12 1,.3 1,.5 0"
        + "|u 0 41,.1 56,.15 52,.2 0|p 0 6,.05 0,.15 360|n 0 20,.1 -18,.15 0,.2 52,.4 48,.75 11|c 0 1,.15 0,.2 14,.4 13,.75 4|w 0 -44,.1 0,.4 0,.75 20|R 0 -9 7 9,.1 -4 6 8,.2 -13 8 0,.75 -7 7 0|L 0 5 -5 10,.1 -2 -6 8,.2 9 -8 0,.75 8 -6 0")
        .Foe(0, "0 0 0 50 -52,.1 2 0 54 -70,.15 2 0 52 -80,.2 6 0 0 -90,.3 14 0 16 -120,.42 22 0 0 -90,.75 22 0 0 -90").Foe(1, "0 0 0 34 -50,.18 2 0 20 -70,.21 4 -4 0 -90,.32 18 -14 14 -120,.46 28 -22 0 -90,.75 28 -22 0 -90").Foe(2, "0 0 0 32 -50,.18 2 0 20 -70,.21 4 4 0 -90,.32 18 14 14 -120,.46 28 22 0 -90,.75 28 22 0 -90")
        .Foe(3, "0 0 0 0 0,.22 0 0 0 0,.36 26 -8 18 60,.5 40 -12 0 90,.75 40 -12 0 90").Foe(4, "0 0 0 0 0,.22 0 0 0 0,.36 26 8 18 60,.5 40 12 0 90,.75 40 12 0 90")
        .At(0.2f, () => { KnAdd(ArenaApp.KnLook.Wave, 34f, 0f, 0f, 118f, 0f, true); KnAdd(ArenaApp.KnLook.Hit, 34f, 0f, 12f, 1.6f, 0f, true, 0f, 0f, 1f); for (int i = 0; i < 5; i++) KnHurt(i, 60f); knHold = 8; knShake = 9f; });
    }
    if (show == "shortcircuit") {
      add("1  Body Hook", 0.24f, "0 0 0,.08 14 0",
        "h 0 " + gR + ",.09 12 9 37|l 0 " + gL + ",.04 5 -22 24,.075 25 -17 25,.1 33 4 26,.13 28 12 27,.24 16 -10 32|b 0 0 0,.045 0 1,.12 0 1,.15 0 0|n 0 14,.05 30,.1 28,.24 18|w 0 20,.045 -34,.1 48,.14 52,.24 30|s .045 -16,.1 6,.24 6|c 0 5,.05 11,.1 10,.24 8|R 0 -7 7,.08 -9 8|L 0 8 -6,.07 15 -9")
        .Foe(0, "0 0 0 0 0,.1 0 0 0 0,.13 4 5 0 16,.24 6 7 0 8").At(0.095f, () => { KnBlow(0, 25f, 0.95f, 3, 70f); });
      add("2  Body Hook", 0.24f, "0 0 0,.08 9 3",
        "l 0 16 -10 32,.09 13 -9 37|h 0 13 9 34,.04 4 22 24,.075 25 17 25,.1 34 -3 26,.13 28 -12 27,.24 15 6 34|b 0 0 0,.045 1 0,.12 1 0,.15 0 0|n 0 18,.05 30,.1 28,.24 16|w 0 40,.045 54,.1 -44,.14 -48,.24 -40|s .045 16,.1 -6,.24 0|c 0 8,.05 11,.1 10,.24 7|R 0 -9 8,.07 13 10|L 0 15 -9,.07 -6 -8")
        .Foe(0, "0 0 0 0 8,.1 0 0 0 8,.13 5 -6 0 22,.24 7 -8 0 8").At(0.095f, () => { KnBlow(0, 25f, 1.1f, 3, -70f); });
      add("3  Spinning Backfist", 0.36f, "0 0 0,.14 12 0",
        "h 0 14 6 34,.06 2 15 32,.12 2 32 33,.23 1 33 33,.36 " + gR + "|l 0 15 -9 35,.1 9 -6 32,.36 " + gL + "|b 0 0 0,.09 1 0,.24 1 0,.28 0 0|g 0 0,.12 .5,.36 .2|y 0 0,.05 -20,.17 -270,.22 -285,.36 -360|n 0 16,.12 8,.36 12|w 0 -40,.1 -20,.17 30,.22 30,.36 20|c 0 7,.1 5,.17 7,.36 5|R 0 13 9,.12 6 10,.36 -7 7|L 0 -6 -8,.12 -3 -9,.36 8 -6")
        .Foe(0, "0 0 0 0 8,.17 0 0 0 8,.22 12 8 0 34,.36 14 10 0 10").Foe(1, "0 0 0 0 0,.19 0 0 0 0,.24 16 -12 0 30,.36 20 -16 0 5").Foe(2, "0 0 0 0 0,.155 0 0 0 0,.2 14 12 0 30,.36 20 17 0 5")
        .At(0.155f, () => { KnBlow(2, 33f, 0.8f, 0, -40f); }).At(0.175f, () => { KnBlow(0, 33f, 1.25f, 4, -60f); KnBlow(1, 33f, 0.8f, 0, -80f); });
      add("4  Superman Punch", 0.4f, "0 0 0,.08 2 0,.2 42 0",
        "h 0 " + gR + ",.09 -6 16 36,.13 -4 14 38,.2 43 2 34,.28 42 2 32,.4 20 6 33|l 0 " + gL + ",.09 26 -7 35,.2 6 -14 30,.4 16 -8 34|b 0 0 0,.13 1 0,.25 1 0,.3 0 0|g 0 .2,.12 .9,.3 .5|u 0 0,.06 0,.14 19,.2 15,.28 0|p 0 0,.12 -4,.2 24,.3 4,.4 0|n 0 12,.06 26,.13 -6,.2 24,.3 26,.4 14|w 0 20,.12 48,.2 -44,.28 -40,.4 0"
        + "|c 0 5,.06 12,.12 -1,.2 0,.29 11,.4 7|R 0 -7 7 0,.06 -5 7 0,.13 9 6 14,.2 -17 6 7,.29 -10 8 0|L 0 8 -6 0,.06 8 -6 0,.13 -2 -6 0,.2 -4 -6 1,.29 13 -7 0")
        .Foe(0, "0 0 0 0 10,.2 0 0 0 10,.26 22 -4 6 50,.4 30 -6 0 16").At(0.07f, () => KnAdd(ArenaApp.KnLook.Leap, 0f, 0f, 0f, 34f)).At(0.2f, () => { KnBlow(0, 38f, 1.45f, 5); });
      add("5  Short Circuit", 1.0f, "0 0 0,.1 16 -2",
        "h 0 20 6 33,.1 27 5 29,.34 25 5 29,.375 36 4 30,.6 34 5 30,1 " + gR + "|l 0 16 -8 34,.1 27 -5 29,.34 25 -5 29,.375 36 -4 30,.6 34 -5 30,1 " + gL + "|b 0 0 0,.35 0 0,.36 1 1,.42 1 1,.45 0 0|g 0 .2,.12 .4,.34 1,.5 1,.8 0"
        + "|n 0 14,.1 20,.33 10,.375 34,.6 30,1 11|w 0 0,1 20|c 0 7,.1 9,.33 11,.375 9,.6 8,1 4|R 0 -10 8,.1 -11 8,1 -7 7|L 0 13 -7,.1 14 -7,1 8 -6")
        .Foe(0, "0 0 0 0 16,.1 0 0 0 0,.36 0 0 2 0,.5 70 0 24 60,.66 112 0 0 90,1 116 0 0 90").Foe(1, "0 0 0 0 5,.38 0 0 0 0,.54 60 -24 20 60,.7 94 -36 0 90,1 96 -36 0 90").Foe(2, "0 0 0 0 5,.38 0 0 0 0,.54 60 24 20 60,.7 94 36 0 90,1 96 36 0 90")
        .Foe(3, "0 0 0 0 0,.4 0 0 0 0,.56 50 -10 18 60,.72 78 -16 0 90,1 80 -16 0 90").Foe(4, "0 0 0 0 0,.4 0 0 0 0,.56 50 10 18 60,.72 78 16 0 90,1 80 16 0 90")
        .At(0.12f, () => KnShocked(0, 0.24f)).At(0.365f, () => { KnAdd(ArenaApp.KnLook.Cone, 40f, 0f, 30f, 190f, 0f, false, 1.25f); KnAdd(ArenaApp.KnLook.Hit, 46f, 0f, 30f, 1.9f); for (int i = 0; i < 5; i++) KnHurt(i, 60f); knHold = 8; knShake = 9f; })
        .At(0.62f, () => { for (int i = 0; i < 5; i++) KnShocked(i, 0.7f); });
    }
    if (show == "faultline") {
      add("1  Overhand", 0.42f, "0 0 0,.12 2 0,.2 18 0",
        "h 0 " + gR + ",.12 -5 13 54,.16 4 11 57,.2 30 3 26,.24 26 1 13,.32 26 1 13,.42 18 6 26|l 0 " + gL + ",.12 28 -8 34,.22 4 -15 26,.42 12 -14 22|b 0 0 0,.14 1 0,.24 1 0,.28 0 0|g 0 0,.14 .7,.4 .2|n 0 11,.12 -10,.2 38,.32 40,.42 24|w 0 20,.12 48,.2 -36,.32 -38,.42 -20|c 0 4,.12 2,.22 12,.32 12,.42 9|R 0 -7 7,.2 -8 7|L 0 8 -6 0,.1 10 -6 7,.17 17 -7 0,.42 17 -7")
        .Foe(0, "0 0 0 0 0,.2 0 0 0 0,.26 6 0 0 58,.42 8 0 0 40").At(0.2f, () => { KnBlow(0, 34f, 1.3f, 5, 0f, -1f); }).At(0.235f, () => { KnAdd(ArenaApp.KnLook.Wave, 40f, 0f, 0f, 48f); knShake = 5f; });
      add("2  Ripper", 0.46f, "0 0 0,.2 12 0",
        "l 0 12 -14 22,.1 -4 -20 7,.15 12 -16 5,.2 30 -4 22,.26 20 4 50,.34 16 6 52,.46 " + gL + "|h 0 18 6 26,.12 16 10 30,.26 2 15 24,.46 " + gR + "|b 0 0 0,.12 0 1,.27 0 1,.31 0 0|g 0 .2,.15 .8,.4 .2|n 0 24,.11 40,.2 20,.27 -10,.34 -8,.46 10|w 0 -20,.11 -46,.2 30,.27 46,.46 24|s .11 -12,.22 8,.46 0|c 0 9,.11 15,.2 8,.27 1,.46 5|R 0 -8 7,.18 -10 8|L 0 17 -7,.2 18 -7")
        .Foe(0, "0 0 0 0 40,.2 0 0 0 30,.3 12 0 34 -40,.46 18 0 20 -120").Foe(1, "0 0 0 0 0,.21 0 0 0 0,.32 10 -5 22 -30,.46 14 -8 12 -30").Foe(2, "0 0 0 0 0,.21 0 0 0 0,.32 10 5 22 -30,.46 14 8 12 -30")
        .At(0.14f, () => { KnAdd(ArenaApp.KnLook.Fault, -26f, -6f, 0f, 66f, 6f); }).At(0.2f, () => { KnBlow(0, 30f, 1.4f, 5, 0f, 2.5f); KnHurt(1); KnHurt(2); });
      add("3  Thunderclap", 0.5f, "0 0 0,.16 10 0",
        "h 0 14 9 34,.13 1 34 36,.17 8 30 35,.2 28 4 32,.36 28 4 32,.5 " + gR + "|l 0 18 -8 36,.13 1 -34 36,.17 8 -30 35,.2 28 -4 32,.36 28 -4 32,.5 " + gL + "|b 0 0 0,.14 1 1,.22 1 1,.25 0 0|g 0 .2,.13 1,.3 1,.5 .3|n 0 10,.13 -16,.2 30,.36 26,.5 14|w 0 20,.1 0,.36 0,.5 20|c 0 5,.13 1,.2 10,.36 9,.5 5|R 0 -10 8,.18 -9 9|L 0 18 -7,.18 17 -9,.5 12 -7")
        .Foe(0, "0 0 0 20 -120,.12 2 0 4 -90,.21 2 0 0 -80,.32 26 0 14 -30,.5 36 0 0 20").Foe(1, "0 0 0 12 -30,.14 1 0 0 -5,.22 1 0 0 0,.32 24 -8 5 34,.5 30 -10 0 14").Foe(2, "0 0 0 12 -30,.14 1 0 0 -5,.22 1 0 0 0,.32 24 8 5 34,.5 30 10 0 14")
        .Foe(3, "0 0 0 0 0,.24 0 0 0 0,.34 16 -3 0 30,.5 18 -4 0 12").Foe(4, "0 0 0 0 0,.24 0 0 0 0,.34 16 4 0 30,.5 18 5 0 12")
        .At(0.2f, () => { KnAdd(ArenaApp.KnLook.Clap, 38f, 0f, 33f, 120f); for (int i = 0; i < 5; i++) KnHurt(i, 40f); knHold = 6; knShake = 6f; }).At(0.36f, () => { for (int i = 0; i < 5; i++) KnShocked(i, 0.5f); });
      add("4  Fault Line", 1.2f, "0 0 0,.14 6 0,.28 22 0",
        "h 0 " + gR + ",.15 -3 12 56,.23 0 11 58,.29 25 4 6,.7 25 4 6,1.1 " + gR + "|l 0 " + gL + ",.15 22 -12 40,.29 -8 -17 34,.7 -8 -17 32,1.1 " + gL + "|b 0 0 0,.22 1 0,.3 1 0,.34 0 0|g 0 .3,.2 1,.6 1,.9 0|u 0 0,.07 0,.18 26,.23 24,.29 0|n 0 14,.06 28,.18 -20,.23 -10,.29 50,.7 46,1.1 11|w 0 20,.18 46,.29 -30,.7 -28,1.1 20"
        + "|c 0 5,.06 13,.16 0,.29 16,.7 15,1.1 4|R 0 -9 9 0,.07 -8 8 0,.18 -8 7 9,.29 -15 8 0,1.1 -7 7 0|L 0 12 -7 0,.07 11 -7 0,.18 7 -6 12,.29 12 -9 0,1.1 8 -6 0")
        .Foe(0, "0 0 0 0 20,.31 0 0 0 10,.45 8 -14 58 -50,.68 14 -26 0 -90,1.2 14 -26 0 -90").Foe(1, "0 0 0 0 14,.34 0 0 0 0,.48 6 -14 48 40,.7 10 -26 0 90,1.2 10 -26 0 90").Foe(2, "0 0 0 0 14,.34 0 0 0 0,.48 6 14 46 40,.7 10 26 0 90,1.2 10 26 0 90")
        .Foe(3, "0 0 0 0 12,.38 0 0 0 0,.54 6 -12 60 -60,.78 12 -22 0 -90,1.2 12 -22 0 -90").Foe(4, "0 0 0 0 12,.38 0 0 0 0,.54 6 12 60 50,.78 12 22 0 90,1.2 12 22 0 90")
        .At(0.29f, () => { KnAdd(ArenaApp.KnLook.Fault, 14f, 0f, 0f, 215f, 0f, true); KnAdd(ArenaApp.KnLook.Wave, 30f, 0f, 0f, 60f, 0f, true); KnHurt(0, 60f); knHold = 7; knShake = 9f; }).At(0.34f, () => { KnHurt(1, 60f); KnHurt(2, 60f); }).At(0.4f, () => { KnHurt(3, 60f); KnHurt(4, 60f); knShake = 6f; });
    }
    if (show == "drop") {
      add("Alt  Meteor Drop: up", 0.52f, "0 0 0,.12 0 0,.5 70 0",
        "h 0 " + gR + ",.12 6 14 14,.18 6 14 10,.3 2 14 26,.44 -2 12 54,.52 -2 11 56|l 0 " + gL + ",.12 6 -14 14,.18 6 -14 10,.3 4 -15 24,.44 24 -10 40,.52 24 -10 38|b 0 0 0,.13 1 1,.26 1 1,.32 0 0|g 0 0,.1 1,.52 1|c 0 4,.12 15,.18 -2,.4 1|n 0 11,.12 34,.2 -4,.4 -18,.52 -14|w 0 20,.12 0,.3 0,.46 44,.52 46|u 0 0,.13 0,.24 60,.38 104,.52 108|p 0 0,.2 12,.52 20"
        + "|R 0 -7 7 0,.13 -5 8 0,.2 -6 5 -4,.4 -6 6 12,.52 -8 6 10|L 0 8 -6 0,.13 6 -8 0,.2 -4 -5 -4,.4 7 -6 14,.52 7 -6 13").At(0.135f, () => { KnAdd(ArenaApp.KnLook.Leap, 0f, 0f, 0f, 110f); KnAdd(ArenaApp.KnLook.Wave, 0f, 0f, 0f, 40f); knShake = 3f; });
      add("Alt  Meteor Drop: down", 1.25f, "0 0 0,.12 14 0",
        "h 0 -2 11 56,.05 0 11 57,.11 25 4 6,.7 25 4 6,1.1 " + gR + "|l 0 24 -10 38,.11 -10 -19 38,.7 -9 -18 35,1.1 " + gL + "|b 0 1 0,.12 1 0,.16 0 0|g 0 1,.5 1,.9 0|u 0 108,.03 104,.11 0|p 0 20,.06 40,.11 0|n 0 -14,.11 50,.7 47,1.1 11|w 0 46,.11 -30,.7 -28,1.1 20|c 0 0,.11 16,.7 15,1.1 4"
        + "|R 0 -8 6 10,.11 -16 8 0,1.1 -7 7 0|L 0 7 -6 13,.11 12 -9 0,1.1 8 -6 0")
        .Foe(0, "0 0 0 0 0,.12 0 0 0 0,.26 -36 4 46 -50,.46 -52 8 0 -90,1.2 -52 8 0 -90").Foe(1, "0 0 0 0 0,.13 0 0 0 0,.28 -14 -34 48 -40,.48 -22 -50 0 -90,1.2 -22 -50 0 -90").Foe(2, "0 0 0 0 0,.13 0 0 0 0,.28 -14 34 48 -40,.48 -22 50 0 -90,1.2 -22 50 0 -90")
        .Foe(3, "0 0 0 0 0,.12 0 0 0 0,.27 32 -20 52 50,.47 50 -30 0 90,1.2 50 -30 0 90").Foe(4, "0 0 0 0 0,.12 0 0 0 0,.27 32 24 50 50,.47 50 36 0 90,1.2 50 36 0 90")
        .At(0.105f, () => { KnAdd(ArenaApp.KnLook.SkyBolt, 24f, 0f, 6f, 1.6f); KnAdd(ArenaApp.KnLook.Wave, 24f, 0f, 0f, 135f, 0f, true); KnAdd(ArenaApp.KnLook.Hit, 24f, 0f, 8f, 1.8f, 0f, true, 0f, 0f, 1f); for (int i = 0; i < 5; i++) KnHurt(i, 60f); knHold = 9; knShake = 11f; });
    }
    if (show == "chainfist") {
      add("Alt  Chain Fist: fire", 0.42f, "0 0 0,.14 4 0",
        "h 0 " + gR + ",.1 -4 15 33,.14 34 5 31,.42 34 5 31|l 0 " + gL + ",.1 25 -8 34,.16 8 -14 32|e 0 0,.135 0,.14 4,.3 158,.42 158|b 0 0 0,.12 1 0,.31 1 0,.34 0 0|g 0 0,.1 1,.42 .7|n 0 11,.1 2,.15 26,.42 24|w 0 20,.1 46,.15 -40,.42 -38|c 0 4,.1 6,.15 10|R 0 -7 7,.14 -10 8|L 0 8 -6,.13 14 -6")
        .Foe(0, "0 0 0 0 0,.3 0 0 0 0,.34 4 0 0 20,.42 3 0 0 8").At(0.14f, () => KnAdd(ArenaApp.KnLook.Hit, 40f, 5f, 32f, 0.8f)).At(0.3f, () => { KnBlow(0, 31f, 1.1f, 4); }).At(0.33f, () => { KnShocked(0, 0.5f); foreach (int i in new[] { 1, 2 }) { V2 a = knFoe[0] - knYou, b = knFoe[i] - knYou; var m = KnAdd(ArenaApp.KnLook.Link, a.X, a.Y, 28f, 1f); m.To = new Vector3(knYou.X + b.X, knYou.Y + b.Y, 16f); KnHurt(i, 20f); } });
      add("Alt  Chain Fist: reel in", 0.24f, "0 0 0",
        "h 0 34 5 31,.06 30 6 31,.22 4 15 30|e 0 158,.05 161,.21 18,.24 0|l 0 8 -14 32,.2 -6 -18 32|b 0 0 0,.05 1 0,.2 1 0|g 0 .7,.24 1|n 0 24,.1 -6,.24 2|w 0 -38,.08 -20,.24 -46|c 0 10,.1 13,.24 9|R 0 -10 8,.2 -12 8|L 0 14 -6,.2 14 -7")
        .Foe(0, "0 0 0 0 0,.05 0 0 0 0,.12 -44 -2 10 -30,.24 -98 -5 7 -46").Foe(1, "0 0 0 0 0,.08 0 0 0 0,.24 -18 6 0 -16").Foe(2, "0 0 0 0 0,.08 0 0 0 0,.24 -18 -6 0 -16");
      add("Fire  Haymaker", 1.0f, "0 0 0,.07 9 0",
        "l 0 -6 -18 32,.03 -5 -19 33,.075 38 0 34,.3 35 4 32,.8 " + gL + "|h 0 4 15 30,.075 4 14 32,.8 " + gR + "|b 0 0 0,.03 0 1,.12 0 1,.16 0 0|g 0 1,.3 .9,.6 0|n 0 2,.075 30,.3 26,.8 11|w 0 -46,.075 46,.3 50,.8 20|c 0 9,.075 10,.8 4|R 0 -12 8,.8 -7 7|L 0 14 -7,.07 19 -6,.8 8 -6")
        .Foe(0, "0 0 0 7 -46,.08 0 0 8 -30,.2 72 0 24 80,.36 138 0 0 90,1 142 0 0 90").Foe(1, "0 0 0 0 -16,.12 0 0 0 0,.24 34 -20 12 60,.36 50 -30 0 90,1 50 -30 0 90").Foe(2, "0 0 0 0 -16,.12 0 0 0 0,.24 34 20 12 60,.36 50 30 0 90,1 50 30 0 90")
        .Foe(3, "0 0 0 0 0,.2 0 0 0 0,.32 30 -14 14 60,.44 46 -20 0 90,1 46 -20 0 90").At(0.08f, () => { KnBlow(0, 34f, 1.9f, 8, 0f, 0.3f, true); KnAdd(ArenaApp.KnLook.Clap, 44f, 0f, 34f, 90f, 0f, true); knShake = 9f; }).At(0.13f, () => { KnHurt(1); KnHurt(2); }).At(0.2f, () => KnHurt(3));
    }
    if (show == "slam") {
      add("Alt  Rocket Slam: grab", 0.3f, "0 0 0,.12 22 0",
        "h 0 " + gR + ",.05 6 13 34,.11 35 4 33,.3 32 4 40|l 0 " + gL + ",.11 8 -14 28|b 0 0 0,.06 1 0,.13 1 0,.16 0 0|g 0 .3,.11 1,.3 1|n 0 11,.11 24,.22 10,.3 24|w 0 20,.05 36,.11 -40,.3 -34|c 0 4,.11 9,.2 4,.3 14|R 0 -7 7,.12 -12 7|L 0 8 -6,.1 15 -6")
        .Foe(0, "0 0 0 0 0,.11 0 0 0 0,.15 3 3 0 14,.24 0 4 13 -14,.3 -1 4 9 -16").At(0.11f, () => { KnBlow(0, 34f, 0.9f, 4); KnShocked(0, 0.25f); });
      add("Alt  Rocket Slam: up", 0.42f, "0 0 0,.4 26 0",
        "h 0 32 4 40,.1 21 5 50,.42 17 5 53|l 0 8 -14 28,.08 6 -16 12,.42 2 -18 28|b 0 0 0,.02 1 0,.4 1 1|g 0 1|u 0 0,.02 0,.2 58,.36 78,.42 78|y 0 0,.06 0,.4 -360|n 0 24,.08 -4,.42 -14|w 0 -34,.1 -20,.42 20|c 0 14,.06 -2,.42 1|R 0 -12 7 0,.04 -10 7 0,.12 -8 6 -3,.42 -7 6 12|L 0 15 -6 0,.04 13 -6 0,.12 -3 -5 -3,.42 6 -6 13")
        .At(0.02f, () => { KnAdd(ArenaApp.KnLook.Leap, 0f, 0f, 0f, 90f); KnAdd(ArenaApp.KnLook.Wave, 0f, 0f, 0f, 42f); });
      add("Alt  Rocket Slam: down", 1.2f, "0 0 0,.11 12 0",
        "h 0 17 5 53,.04 12 7 54,.11 27 4 9,.55 27 4 9,1.05 " + gR + "|l 0 2 -18 28,.11 -10 -18 38,.55 -9 -17 35,1.05 " + gL + "|b 0 1 1,.12 1 0,.16 0 0|g 0 1,.45 1,.8 0|u 0 78,.03 76,.11 0|n 0 -14,.04 -20,.11 50,.55 46,1.05 11|w 0 20,.11 -30,.55 -28,1.05 20|c 0 1,.11 16,.55 15,1.05 4|R 0 -7 6 12,.11 -15 8 0,1.05 -7 7 0|L 0 6 -6 13,.11 11 -9 0,1.05 8 -6 0")
        .Foe(1, "0 0 0 0 0,.12 0 0 0 0,.26 12 -30 34 50,.42 20 -44 0 90,1.2 20 -44 0 90").Foe(2, "0 0 0 0 0,.12 0 0 0 0,.26 12 30 34 50,.42 20 44 0 90,1.2 20 44 0 90").Foe(3, "0 0 0 0 0,.12 0 0 0 0,.27 34 -10 34 50,.43 52 -14 0 90,1.2 52 -14 0 90").Foe(4, "0 0 0 0 0,.12 0 0 0 0,.27 34 14 34 50,.43 52 20 0 90,1.2 52 20 0 90")
        .At(0.11f, () => { KnAdd(ArenaApp.KnLook.Wave, 32f, 0f, 0f, 112f, 0f, true); KnAdd(ArenaApp.KnLook.Hit, 32f, 0f, 10f, 1.9f, 0f, true, 0f, 0f, 1f); for (int i = 0; i < 5; i++) KnHurt(i, i == 0 ? 150f : 45f); knHold = 9; knShake = 11f; });
    }
    if (show == "storm") {
      add("Alt  Call the Storm", 0.85f, "0 0 0",
        "h 0 " + gR + ",.09 13 5 28,.16 26 5 32,.2 26 4 32,.34 6 8 56,.6 5 8 58,.85 " + gR + "|l 0 " + gL + ",.09 13 -5 28,.16 26 -5 32,.2 26 -4 32,.34 6 -14 20,.6 5 -15 19,.85 " + gL + "|b 0 0 0,.22 1 0,.33 1 0,.36 0 0|g 0 0,.17 .6,.36 .7,.41 1,.85 1|n 0 11,.16 20,.34 -12,.6 -14,.85 12|w 0 20,.1 0,.6 0,.85 20|c 0 4,.16 8,.34 0,.44 7,.6 3,.85 5|R 0 -7 7,.3 -5 9|L 0 8 -6,.3 6 -9,.85 9 -6")
        .At(0.18f, () => KnAdd(ArenaApp.KnLook.Hit, 28f, 0f, 32f, 0.8f)).At(0.42f, () => { KnAdd(ArenaApp.KnLook.SkyBolt, 6f, 8f, 66f, 1.8f); KnAdd(ArenaApp.KnLook.Wave, 0f, 0f, 0f, 70f); knHold = 6; knShake = 8f; });
      Action<int, float> chain = (n, z) => { int[] order = { 0, 1, 3, 4, 2 }; for (int i = 0; i < n; i++) { V2 a = knFoe[order[i]] - knYou, b = knFoe[order[i + 1]] - knYou; var m = KnAdd(ArenaApp.KnLook.Link, a.X, a.Y, z, 1f); m.To = new Vector3(knYou.X + b.X, knYou.Y + b.Y, 16f); KnHurt(order[i + 1], 20f); } };
      string g1 = "|g 0 1";
      jab(); s[s.Count - 1].Name = "Fire  charged Jab"; s[s.Count - 1].Pose += g1; s[s.Count - 1].At(0.075f, () => chain(3, 28f)).Foe(1, "0 0 0 0 0,.08 0 0 0 0,.12 4 -2 0 20,.2 5 -2 0 4").Foe(3, "0 0 0 0 0,.08 0 0 0 0,.12 4 -2 0 20,.2 5 -2 0 4");
      cross(); s[s.Count - 1].Name = "Fire  charged Cross"; s[s.Count - 1].Pose += g1; s[s.Count - 1].At(0.095f, () => chain(4, 28f)).Foe(1, "0 0 0 0 4,.1 0 0 0 4,.14 5 -3 0 26,.24 6 -3 0 6").Foe(2, "0 0 0 0 4,.1 0 0 0 4,.14 5 3 0 26,.24 6 3 0 6").Foe(3, "0 0 0 0 4,.1 0 0 0 4,.14 5 -3 0 26,.24 6 -3 0 6").Foe(4, "0 0 0 0 4,.1 0 0 0 4,.14 5 3 0 26,.24 6 3 0 6");
      add("Fire  Discharge (the last charge)", 1.0f, "0 0 0,.16 14 0",
        "h 0 " + gR + ",.12 -5 15 40,.16 -3 14 42,.21 42 2 32,.5 40 2 31,.9 " + gR + "|l 0 " + gL + ",.12 26 -7 35,.21 6 -15 30,.9 " + gL + "|b 0 0 0,.15 1 0,.26 1 0,.3 0 0|g 0 1,.3 1,.6 0|n 0 11,.12 -4,.21 32,.5 28,.9 11|w 0 20,.12 50,.21 -46,.5 -42,.9 20|c 0 5,.12 4,.21 11,.5 10,.9 4|R 0 -7 7,.2 -11 7,.9 -7 7|L 0 8 -6 0,.1 9 -6 6,.18 17 -6 0,.9 8 -6 0")
        .Foe(0, "0 0 0 0 6,.21 0 0 0 0,.34 60 0 22 60,.5 92 0 0 90,1 94 0 0 90").Foe(1, "0 0 0 0 6,.23 0 0 0 0,.36 40 -18 18 60,.52 60 -26 0 90,1 60 -26 0 90").Foe(2, "0 0 0 0 6,.23 0 0 0 0,.36 40 18 18 60,.52 60 26 0 90,1 60 26 0 90").Foe(3, "0 0 0 0 6,.26 0 0 0 0,.38 40 -10 18 60,.54 60 -14 0 90,1 60 -14 0 90").Foe(4, "0 0 0 0 6,.26 0 0 0 0,.38 40 10 18 60,.54 60 14 0 90,1 60 14 0 90")
        .At(0.21f, () => { KnBlow(0, 32f, 1.8f, 7, 0f, 0f, true); KnAdd(ArenaApp.KnLook.Cone, 42f, 0f, 31f, 170f, 0f, true, 1f); for (int i = 1; i < 5; i++) KnHurt(i, 50f); knShake = 9f; });
    }
    if (s.Count == 0) throw new Exception("KNCLIP: no show \"" + show + "\"");
    return s;
  }

  static bool KnuckleClip(string name, Action frame) {
    var env = Environment.GetEnvironmentVariable("KNCLIP"); if (env == null) return false;
    var q = env.Split(','); int every = q.Length > 1 ? int.Parse(q[1]) : 1; bool slowOnly = q.Length > 2 && q[2] == "1"; var inv = System.Globalization.CultureInfo.InvariantCulture;
    bool wide = q[0] == "drop" || q[0] == "slam" || q[0] == "chainfist"; float zoom = float.Parse(Environment.GetEnvironmentVariable("KNZOOM") ?? (wide ? "3.2" : "3.6"), inv), slow = float.Parse(Environment.GetEnvironmentVariable("KNSLOW") ?? "0.35", inv);
    const BindingFlags inst = BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance; var g = host.Game; g.Bot = false; var w = Defs.WeaponOf(WeaponId.ArcKnuckles);
    g.Enemies.Clear(); g.Bullets.Clear(); g.Zones.Clear(); g.Orbs.Clear(); g.Coins.Clear(); g.Loots.Clear(); g.Patches.Clear(); g.Props.Clear(); g.Minions.Clear(); g.Effects.Clear();
    g.RoomsUp = false; g.Layout = LayoutId.Open; g.LayoutAge = 5f; typeof(Game).GetField("rng", inst).SetValue(g, new System.Random(4));
    V2 home = new V2(700f, 450f); foreach (var p in g.Players.Values) if (p != me) p.Pos = p.Disp = new V2(150f, 820f);
    me.Kit = w.Kit; me.Role = w.Role; me.Def = Defs.Get(w.Role); me.Weapon = w; me.MaxHp = me.Hp = 500f; me.Pos = me.Disp = home; me.Aim = 0f;
    bool far = q[0] == "chainfist"; V2[] spots = far ? new[] { new V2(150f, 4f), new V2(174f, -34f), new V2(174f, 40f), new V2(206f, 4f), new V2(330f, 160f) } : q[0] == "drop" ? new[] { new V2(100f, 6f), new V2(124f, -32f), new V2(120f, 44f), new V2(156f, -14f), new V2(152f, 24f) }
      : q[0] == "slam" ? new[] { new V2(74f, 0f), new V2(100f, -38f), new V2(100f, 40f), new V2(144f, -14f), new V2(144f, 24f) } : new[] { new V2(57f, 0f), new V2(80f, -36f), new V2(80f, 36f), new V2(124f, -16f), new V2(126f, 22f) };
    var spawn = typeof(Game).GetMethod("SpawnEnemyAt", inst);
    Func<V2, EnemyType, Enemy> put = (at, type) => { var e = (Enemy)spawn.Invoke(g, new object[] { type, at, 0f, 0, false }); e.SpawnT = 0f; e.Spawning = false; e.Pos = e.Disp = at; e.Speed = 0f; e.Hp = e.MaxHp = 1e6f; return e; };
    foreach (var s in spots) knE.Add(put(home + s, EnemyType.Grunt)); var other = put(new V2(1500f, 80f), EnemyType.Brute); var keep = new HashSet<Enemy>(knE) { other };
    var set = new Action<string, object>((k, v) => typeof(ArenaApp).GetField(k, f2).SetValue(app, v)); Input.mousePosition = new Vector3(1270f, 360f, 0f); HostInput = () => new PlayerInput { AimAt = me.Pos + new V2(220f, 0f) };
    knS = new ArenaApp.KnShow { Who = me.Id }; set("knPlay", knS); var steps = new List<string>(); int n = 0, count = 0; var guard = new ArenaApp.KtClip(KnGuard);
    foreach (float speed in slowOnly ? new[] { slow } : new[] { 1f, slow }) {
      var moves = KnMoves(q[0]); var clips = moves.Select(m => new ArenaApp.KtClip(m.Pose)).ToList(); var tracks = moves.Select(m => m.Foes.Select(f => f == null ? null : new ArenaApp.KtClip("h " + string.Join(",", f.Split(',').Select(k => string.Join(" ", k.Trim().Split(' ').Take(4)))) + "|g " + string.Join(",", f.Split(',').Select(k => { var z = k.Trim().Split(' '); return z[0] + " " + z[4]; })))).ToArray()).ToList();
      var you = moves.Select(m => new ArenaApp.KtClip("h " + string.Join(",", m.You.Split(',').Select(k => k.Trim() + " 0")))).ToList();
      V2 youFrom = home, disp = home; V2[] foeFrom = spots.Select(s => home + s).ToArray(); float[] from = new float[24], now = knS.Now; for (int k = 0; k < 24; k++) now[k] = guard.At(k, 0f, 0f);
      knS.Marks.Clear(); knHold = 0; knShake = 0f; for (int i = 0; i < 5; i++) { knFoe[i] = foeFrom[i]; knZ[i] = knTurn[i] = 0f; }
      float lead = 0.35f, t = -lead - 1.5f * speed, total = moves.Sum(m => m.Dur) + 0.12f, starts = 0f; int at = -1; float owed = 0f, st = 0f;
      for (int k = 0; k < 24; k++) from[k] = now[k];
      while (t < total) {
        bool held = knHold > 0; float dt = held ? 0f : speed / 60f; if (held) knHold--; t += dt; knS.T += dt;
        while (at + 1 < moves.Count && t >= starts) {  // the next move
          if (at >= 0) { youFrom = disp; for (int i = 0; i < 5; i++) foeFrom[i] = knFoe[i]; }
          at++; st = starts; starts += moves[at].Dur; Array.Copy(now, from, 24); foreach (int k in new[] { 9, 10, 11 }) from[k] -= 360f * (float)Math.Round(from[k] / 360f);
        }
        if (at >= 0) {
          float s = t - st; var c = clips[at];
          disp = youFrom + new V2(you[at].At(0, s, 0f), you[at].At(1, s, 0f)); knYou = disp;
          for (int k = 0; k < 24; k++) {
            float rest = guard.At(k, 0f, 0f), v = c.At(k, s, rest); if (c.T[k] == null && at > 0 && k != 9 && k != 10 && k != 11 && k != 12) v = Mathf.Lerp(from[k], rest, Mathf.Clamp01(s / 0.12f));
            float into = Mathf.Clamp01(s / 0.045f); into = into * into * (3f - 2f * into); now[k] = from[k] + (v - from[k]) * into;
          }
          for (int i = 0; i < 5; i++) if (tracks[at][i] != null) { var f = tracks[at][i]; knFoe[i] = foeFrom[i] + new V2(f.At(0, s, 0f), f.At(1, s, 0f)); knZ[i] = f.At(2, s, 0f) * 0.75f; knTurn[i] = f.At(5, s, 0f); }
          if (q[0] == "slam" && at >= 1) {  // held by the neck
            Vector3 hand = new Vector3(now[0], now[1], now[2]); float yaw = now[9] * Mathf.Deg2Rad, s2 = t - st; V2 o = new V2(hand.x * KnU + 9f, hand.y * KnU); float up = (now[12] + hand.z) * KnU - 21f;
            if (at == 1 || s2 < 0.11f) { knFoe[0] = disp + new V2(o.X * Mathf.Cos(yaw) - o.Y * Mathf.Sin(yaw), o.X * Mathf.Sin(yaw) + o.Y * Mathf.Cos(yaw)); knZ[0] = Math.Max(2f, up); knTurn[0] = at == 1 ? -16f - 20f * Mathf.Clamp01(s2 / 0.4f) : Mathf.Lerp(-36f, 90f, Mathf.Clamp01(s2 / 0.1f)); foeFrom[0] = knFoe[0]; }
            else { knFoe[0] = foeFrom[0]; knZ[0] = 26f * Math.Max(0f, Mathf.Sin(Mathf.Clamp01((s2 - 0.13f) / 0.26f) * Mathf.PI)); knTurn[0] = 90f; }
          }
          foreach (var d in moves[at].Do.Where(d => s >= d.Key).ToList()) { moves[at].Do.Remove(d); d.Value(); }
        }
        g.State = MatchState.Fighting; me.InvulnT = 0f; me.Hp = me.MaxHp; me.Flash = 0f; owed += held ? 0f : speed; if (owed >= 1f) { owed -= 1f; Step(host); }
        foreach (var id in g.Enemies.Keys.ToList()) if (!keep.Contains(g.Enemies[id])) g.Enemies.Remove(id);
        g.Orbs.Clear(); g.Coins.Clear(); g.Loots.Clear(); g.Bullets.Clear(); me.Pos = me.Disp = disp; me.Aim = 0f; me.Flash = 0f;
        for (int i = 0; i < 5; i++) {
          var e = knE[i]; e.Pos = e.Disp = knFoe[i]; e.FireT = 99f; e.Flash = Math.Max(0f, e.Flash - dt); V2 way = V2.FromAngle(q[0] == "slam" && i == 0 && at == 1 ? now[9] * Mathf.Deg2Rad : 0f); float z = knZ[i];
          e.StunT = 0f; e.Hp = e.MaxHp; if (z > 0.5f) { e.AirMax = 1f; e.AirT = 0.5f; e.AirFrom = 2f * (z - Game.LaunchHigh * 1.6f); } else { e.AirT = 0f; e.AirFrom = 0f; }
          knS.Turned[e.Id] = new Vector3(way.X, way.Y, knTurn[i] * Mathf.Deg2Rad);
        }
        Time.time += dt; Time.unscaledTime += dt; Time.deltaTime = Time.unscaledDeltaTime = dt; Time.frameCount++; knShake *= held ? 0.9f : (float)Math.Pow(0.86, speed);
        set("camZoom", zoom); set("camFocus", home + new V2(far ? 30f : wide ? 20f : 14f, q[0] == "drop" || q[0] == "slam" || q[0] == "storm" ? -26f : -8f) + new V2(knShake * (float)Math.Sin(count * 2.1), knShake * (float)Math.Cos(count * 1.7)) * 0.45f); set("trauma", 0f); set("holdT", 0f);
        if (t >= -lead && count++ % every == 0) { GpuRecord(name + "-" + n++.ToString("0000"), true, frame); steps.Add((at < 0 || t > starts - 0.15f && at == moves.Count - 1 ? "" : moves[at].Name) + (speed < 1f ? "   (slowed)" : "")); }
        else { Graphics.Card = (m, x, y, z) => { }; frame(); Graphics.Card = null; }
        GL.Tris.Clear(); GUI.Log.Clear();
      }
    }
    File.WriteAllLines(name + ".steps", steps); Console.Error.WriteLine("{0} frames", n); Environment.Exit(0); return true;
  }
}
