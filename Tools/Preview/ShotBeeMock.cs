using System; using System.Collections.Generic; using System.IO; using System.Linq; using System.Reflection; using Arena; using UnityEngine;
// BEEMOCK=<look>[,<every>] (GPU=1 VIEW=3d; beemock.sh runs it): the Honeybee Staff's rework acted out by the real figure, bees and enemies in the real arena (Docs/HoneybeeRework.md says what each look is).
// A mockup: no rules are played. Fire, a click at a time: squad, giant, comb, lift. What the bees do with your honey: gild, wax, boil. today is the game's own, played by the game: clicks, then the spray.
// The game has none of it: beemock.sh compiles copies of four files that call DrawBeeMock, QbPlay and QbLift. The honey is ShotBeeHoney.cs, the small helpers (RoS, RoL, RoOut, RoH...) ShotMockKit.cs.
namespace Arena {
  public partial class ArenaApp {
    public static string qbLook; public static float qbT; public static V2 qbHome; static KtClip qbClip; static bool qbBegun; static readonly V2 QbC = new V2(196f, 0f);

    // ---- what the body does (SummonerMoves.cs's language), from QbFrom on
    static readonly Dictionary<string, string> QbClips = new Dictionary<string, string> {
      // a rapier's two cuts, each sending a wing of three; then once round on the toes, the staff up, and brought down
      ["squad"] = "h 0 12 13 23,.12 3 19 36,.22 22 3 30,.34 20 -10 27,.56 15 -8 28,.68 4 -14 40,.78 22 6 30,.9 17 17 27,1.1 11 13 36,1.24 5 8 54,1.34 6 5 59,1.56 5 4 60,1.7 1 7 56,1.84 23 5 15,2.1 22 5 16,2.14 21 7 22,2.5 14 12 26,3 12 13 23"
        + "|b 0 -8 46,.12 64 66,.22 -4 10,.34 -72 4,.56 -76 26,.68 -110 58,.78 4 10,.9 74 6,1.1 40 70,1.24 0 88,1.56 0 90,1.7 0 118,1.84 0 -24,2.1 0 -22,2.5 -4 40,3 -8 46|l 0 8 -13 25,.12 16 -8 34,.22 -4 -16 27,.5 -5 -16 27,.68 14 -2 32,.78 -4 -15 25,1.1 10 -14 34,1.24 4 -10 54,1.7 2 -9 54,1.84 20 -8 18,2.1 20 -8 18,2.16 8 -20 32,2.6 8 -14 26,3 8 -13 25"
        + "|w 0 8,.12 34,.22 -12,.34 -30,.56 -24,.68 -38,.78 12,.9 32,1.1 10,1.34 0,1.7 10,1.84 -8,2.14 6,3 8|n 0 5,.12 -6,.22 20,.34 14,.68 0,.78 20,.9 14,1.24 -8,1.7 -18,1.84 42,2.1 40,2.16 20,3 5|c 0 1,.12 4,.22 7,.56 4,.78 7,1.1 5,1.24 0,1.7 -2,1.84 13,2.1 12,3 1"
        + "|R 0 -3 6,.12 -7 8,.22 -10 8,.68 -8 8,.78 10 7,1.1 -3 6,1.7 -6 7,1.84 -12 9,2.4 -11 9,3 -3 6|L 0 4 -6,.12 6 -7,.22 12 -7,.68 10 -7,.78 -7 -8,1.1 4 -5,1.7 5 -6,1.84 14 -7,2.4 13 -7,3 4 -6|y 1.1 0,1.2 -100,1.36 -290,1.44 -360|u 1.1 0,1.24 3,1.5 4,1.7 9,1.84 0|e 0 .4,.22 1,.5 .3,.78 1,1.1 .5,1.34 1,2.1 1,2.5 .3|E 0 .2,1.24 1,1.84 1,2.2 0",
      // stirred up round the head, a stir a click, higher each time; then the whole thing hauled down with both hands
      ["giant"] = "h 0 12 13 23,.1 10 15 30,.18 17 10 36,.28 12 15 38,.36 7 17 42,.43 16 9 45,.53 10 15 46,.61 5 15 49,.68 14 8 52,.78 8 13 53,.86 3 12 55,.93 11 7 57,1.1 7 9 59,1.4 5 9 60,1.5 0 9 58,1.62 23 5 13,1.9 22 5 14,2.3 14 12 24,2.8 12 13 23"
        + "|b 0 -8 46,.18 -20 40,.28 60 60,.36 130 60,.43 340 46,.53 420 66,.61 490 66,.68 700 54,.78 780 74,.86 850 72,.93 1070 66,1.1 1080 86,1.4 1080 88,1.5 1080 122,1.62 1080 -30,1.9 1080 -26,2.3 1076 40,2.8 1072 46"
        + "|l 0 8 -13 25,.18 18 -8 24,.36 15 -11 32,.43 19 -9 32,.68 16 -11 42,.93 12 -11 52,1.1 9 -12 58,1.4 8 -12 60,1.5 3 -11 58,1.62 22 -7 15,1.9 21 -7 15,2.3 10 -14 26,2.8 8 -13 25|w 0 8,.1 20,.18 -12,.34 18,.43 -12,.6 18,.68 -12,.84 14,.93 -8,1.2 0,1.62 0,2.8 8|n 0 5,.18 10,.34 0,.43 8,.6 -2,.68 4,.93 -4,1.2 -10,1.4 -14,1.5 -22,1.62 46,1.9 42,2.3 12,2.8 5"
        + "|c 0 1,.18 4,.34 1,.43 4,.6 1,.68 3,.93 0,1.4 -1,1.5 -2,1.62 15,1.9 13,2.8 1|B 0 0 0,.43 0 12,.93 0 24,1.4 0 30,1.5 0 30,1.62 0 -14,2 0 0|R 0 -3 6,.3 -6 8,1.5 -7 8,1.62 -13 9,2.2 -12 9,2.8 -3 6|L 0 4 -6,.3 8 -7,1.5 7 -7,1.62 14 -7,2.2 13 -7,2.8 4 -6|u .9 0,1.1 2,1.42 3,1.5 11,1.62 0|e 0 .3,.18 1,.3 .5,.43 1,.55 .5,.68 1,.8 .5,.93 1,1.9 1,2.3 .3|E 0 .2,.9 1,1.62 1,2 0|s 0 0,.36 4,.5 -4,.68 4,.86 -3,1 0",
      // a bell ringer's dance: tapped down for every cell, the hips with it, and the last one stamped
      ["comb"] = "h 0 12 13 23,.12 14 12 34,.2 20 9 20,.28 17 12 30,.37 20 2 20,.45 17 8 31,.54 20 -6 21,.62 16 2 32,.71 20 -5 21,.79 17 3 32,.88 20 4 20,.96 17 9 31,1.05 20 10 20,1.14 9 10 48,1.28 4 7 58,1.36 3 6 59,1.46 22 4 12,1.72 22 4 12,1.84 15 11 34,2.06 8 15 52,2.5 11 14 40,2.9 12 13 23"
        + "|b 0 -8 46,.12 -4 74,.2 14 -6,.28 6 44,.37 0 -8,.45 0 48,.54 -22 -6,.62 -10 48,.71 -24 -6,.79 -8 46,.88 -4 -8,.96 4 46,1.05 16 -6,1.14 10 84,1.36 0 104,1.46 0 -32,1.72 0 -32,1.84 10 40,2.06 20 84,2.9 -8 46|l 0 8 -13 25,.2 6 -17 30,.28 9 -16 36,.37 5 -17 28,.54 2 -17 30,.62 7 -17 38,.71 2 -17 30,.88 6 -17 30,.96 9 -16 37,1.05 6 -17 29,1.14 10 -12 48,1.36 5 -8 58,1.46 21 -6 13,1.72 21 -6 13,1.84 6 -19 32,2.06 4 -20 50,2.9 8 -13 25"
        + "|w 0 8,.2 -8,.37 -14,.54 -26,.71 -24,.88 -12,1.05 -4,1.2 6,1.46 0,2.9 8|n 0 5,.12 -2,.2 20,.28 6,.37 21,.45 6,.54 22,.62 6,.71 22,.79 6,.88 21,.96 6,1.05 21,1.14 -4,1.36 -18,1.46 46,1.72 44,1.84 6,2.06 -10,2.9 5|c 0 1,.2 7,.28 1,.37 7,.45 1,.54 7,.62 1,.71 7,.79 1,.88 7,.96 1,1.05 7,1.14 0,1.36 -2,1.46 15,1.72 15,1.84 3,2.06 -1,2.9 1|s 0 0,.2 4,.37 -5,.54 5,.71 -5,.88 5,1.05 -4,1.2 0"
        + "|R 0 -3 6,.28 -6 8,1.36 -6 8,1.46 -13 9,1.9 -12 9,2.9 -3 6|L 0 4 -6,.28 8 -7,1.36 7 -7,1.46 14 -7,1.9 13 -7,2.9 4 -6|u 1.1 0,1.26 7,1.36 9,1.46 0|e 0 .3,.2 1,.27 .3,.37 1,.44 .3,.54 1,.6 .3,.71 1,.78 .3,.88 1,.94 .3,1.05 1,1.36 1,1.9 1,2.3 .3|E 1.1 0,1.3 1,1.9 1,2.4 0",
      // a hand out for each pair; then a heavy thing hauled up on a line, walked over, and let go
      ["lift"] = "h 0 12 13 23,.1 9 15 33,.18 22 9 28,.28 12 14 33,.36 22 6 30,.46 12 13 35,.54 22 4 32,.64 12 12 36,.72 22 5 33,.86 24 6 14,.98 22 7 20,1.16 12 9 50,1.34 5 9 58,1.5 5 -2 58,1.66 9 -6 57,1.78 4 2 60,1.9 22 2 14,2.1 21 3 15,2.4 14 11 27,2.9 12 13 23"
        + "|b 0 -8 46,.1 20 72,.18 -4 8,.28 10 60,.36 -8 10,.46 6 62,.54 -12 12,.64 4 62,.72 -8 12,.86 0 -12,.98 0 6,1.16 0 66,1.34 0 84,1.5 -24 70,1.66 -20 58,1.78 0 104,1.9 0 -28,2.1 0 -24,2.4 -4 36,2.9 -8 46|l 0 8 -13 25,.1 14 -10 30,.18 2 -16 30,.28 20 -10 30,.36 4 -16 32,.46 20 -10 32,.54 5 -16 34,.64 20 -10 34,.72 6 -15 32,.86 22 -5 12,.98 20 -6 18,1.16 12 -8 46,1.34 6 -12 56,1.5 12 -16 52,1.66 18 -14 50,1.78 6 -12 58,1.9 20 -10 16,2.1 19 -10 17,2.4 10 -15 27,2.9 8 -13 25"
        + "|w 0 8,.1 24,.18 -10,.28 16,.36 -14,.46 14,.54 -16,.64 14,.72 -12,.86 0,1.16 8,1.34 14,1.5 -16,1.66 -26,1.78 4,1.9 -6,2.9 8|n 0 5,.18 14,.28 2,.36 14,.46 2,.54 14,.64 2,.72 14,.86 36,.98 26,1.16 -12,1.34 -20,1.5 -14,1.66 -8,1.78 -18,1.9 42,2.1 38,2.9 5|c 0 1,.18 5,.28 2,.36 5,.46 2,.54 5,.64 2,.72 5,.86 12,.98 11,1.16 3,1.34 0,1.66 1,1.78 -2,1.9 14,2.1 12,2.9 1"
        + "|R 0 -3 6,.2 -8 8,.9 -10 9,1.34 -11 9,1.66 -9 9,1.9 -13 9,2.3 -12 9,2.9 -3 6|L 0 4 -6,.2 8 -7,.9 10 -7,1.34 8 -7,1.66 11 -7,1.9 15 -7,2.3 14 -7,2.9 4 -6|B .9 0 -10,1.2 0 20,1.7 -10 26,1.9 0 -12,2.2 0 0|u 1.7 0,1.79 6,1.9 0|e 0 .3,.18 1,.28 .4,.36 1,.46 .4,.54 1,.64 .4,.72 1,2.1 1,2.5 .3|E .9 0,1.1 1,1.9 1,2.2 0",
      // off the hose: three quick flicks, each from a little lower
      ["gild"] = "h 0 10 7 24,.14 3 18 36,.24 23 5 30,.34 19 -8 27,.44 5 -13 38,.54 23 5 31,.64 18 15 28,.74 4 16 44,.86 24 3 24,1.1 22 4 24,1.6 13 12 28,2.2 12 13 23|b 0 0 6,.14 60 70,.24 -4 8,.34 -66 4,.44 -100 54,.54 2 10,.64 66 8,.74 30 92,.86 0 -6,1.1 0 -2,1.6 -4 40,2.2 -8 46"
        + "|l 0 16 -6 26,.14 15 -9 34,.24 -3 -16 28,.44 14 -4 32,.54 -4 -16 27,.74 14 -12 42,.86 -5 -17 28,1.2 -2 -16 28,1.6 10 -13 28,2.2 8 -13 25|w 0 -4,.14 32,.24 -12,.34 -28,.44 -34,.54 12,.64 28,.74 30,.86 -14,1.2 -8,2.2 8|n 0 4,.14 -6,.24 20,.44 0,.54 21,.74 -12,.86 30,1.1 24,2.2 5|c 0 5,.14 3,.24 7,.44 4,.54 7,.74 1,.86 11,1.1 8,2.2 1"
        + "|R 0 -10 9,.14 -8 8,.24 -11 8,.44 -8 8,.54 -11 8,.86 -14 9,1.3 -12 9,2.2 -3 6|L 0 10 -9,.24 12 -7,.86 15 -7,1.3 13 -7,2.2 4 -6|u .7 0,.8 5,.88 0|e 0 1,1 1,1.5 .3",
      ["wax"] = "h 0 10 7 24,.1 4 17 35,.18 22 5 31,.28 17 -7 28,.34 8 -11 34,.42 22 4 30,.52 17 13 28,.58 8 15 34,.66 22 5 30,.74 9 13 40,.82 23 4 29,.96 18 9 30,1.08 4 9 54,1.18 0 9 56,1.28 24 3 20,1.5 23 4 20,1.9 14 12 27,2.3 12 13 23|b 0 0 6,.1 56 68,.18 -4 8,.28 -60 6,.34 -90 46,.42 2 8,.52 60 8,.58 84 46,.66 -2 8,.74 20 76,.82 0 4,.96 0 30,1.08 0 92,1.18 0 116,1.28 0 -14,1.5 0 -10,1.9 -4 40,2.3 -8 46"
        + "|l 0 16 -6 26,.1 15 -9 32,.18 -3 -16 28,.34 14 -4 32,.42 -4 -16 27,.58 15 -9 32,.66 -4 -16 28,.82 -3 -16 30,1.08 20 -9 36,1.18 21 -8 36,1.28 -6 -16 27,1.5 -4 -16 27,1.9 10 -13 27,2.3 8 -13 25|w 0 -4,.1 28,.18 -12,.34 -30,.42 10,.58 28,.66 -10,.74 20,.82 -12,1.08 26,1.18 32,1.28 -16,1.5 -12,2.3 8|n 0 4,.1 -4,.18 18,.34 2,.42 18,.58 2,.66 18,.74 -2,.82 20,1.08 -10,1.18 -18,1.28 36,1.5 30,2.3 5"
        + "|c 0 5,.18 7,.34 4,.42 7,.58 4,.66 7,.82 8,1.08 1,1.18 0,1.28 13,1.5 11,2.3 1|R 0 -10 9,.18 -11 8,1.18 -9 8,1.28 -15 9,1.7 -13 9,2.3 -3 6|L 0 10 -9,.18 12 -7,1.18 8 -7,1.28 16 -7,1.7 14 -7,2.3 4 -6|u 1 0,1.18 5,1.28 0|e 0 1,1.5 1,1.9 .3",
      // stabbed into the floor and hauled up, and it all comes up with it
      ["boil"] = "h 0 10 7 24,.12 11 10 44,.2 10 9 48,.3 21 3 11,.5 21 3 11,.62 14 9 40,.78 6 12 58,1 5 12 59,1.1 1 11 57,1.2 23 5 22,1.4 22 6 22,1.8 14 12 27,2.3 12 13 23|b 0 0 6,.12 0 76,.2 0 88,.3 0 -30,.5 0 -34,.62 0 50,.78 10 86,1 10 88,1.1 0 118,1.2 0 -12,1.4 0 -8,1.8 -4 40,2.3 -8 46"
        + "|l 0 16 -6 26,.2 14 -8 44,.3 20 -6 11,.5 20 -6 11,.62 14 -12 38,.78 6 -14 57,1 5 -14 59,1.1 2 -13 57,1.2 20 -12 24,1.4 18 -13 24,1.8 10 -14 27,2.3 8 -13 25|w 0 -4,.2 6,.3 0,1.1 0,1.2 -4,2.3 8|n 0 4,.2 -8,.3 44,.5 46,.62 4,.78 -14,1 -14,1.1 -20,1.2 34,1.4 28,2.3 5|c 0 5,.2 0,.3 15,.5 16,.62 3,.78 -1,1.1 -2,1.2 12,1.4 10,2.3 1|B .3 0 -12,.62 0 10,.78 0 28,1.1 0 28,1.2 0 -6,1.6 0 0"
        + "|R 0 -10 9,.3 -13 9,.78 -8 8,1.2 -14 9,1.7 -12 9,2.3 -3 6|L 0 10 -9,.3 14 -7,.78 8 -8,1.2 15 -7,1.7 13 -7,2.3 4 -6|u .12 0,.2 4,.3 0,.6 0,.78 4,1.08 5,1.2 0|e 0 1,1.4 1,1.9 .3|E .3 1,1.2 1,1.5 0" };
    public static bool QbSprays(float t) => QbWithHoney && t > 0.04f && t < 0.56f;
    public static bool QbWithHoney => qbLook == "gild" || qbLook == "wax" || qbLook == "boil";
    static float QbFrom => QbWithHoney ? 0.6f : 0f;

    /// SummonerMoves.cs, after SmWatch: this look's move, at its own time.
    void QbPlay(Player p, SmBody b, float now) {
      if (qbLook == null || p.Weapon.Id != WeaponId.HoneybeeStaff) return; b.ActedAt = now; if (qbT < QbFrom || p != game.Me) return;
      if (qbClip == null) qbClip = new KtClip(QbClips[qbLook]) { End = 99f };
      if (!qbBegun) { qbBegun = true; Array.Copy(b.K.Now, b.K.From, KtN); } b.Clip = qbClip; b.Move = SmMove.Alt; b.Pace = 1f; b.At = now - (qbT - QbFrom);
    }
    /// The staff's hive.
    Vector3 QbTip() { var p = game.Me; if (!SmHas(p)) return Qb(20f, 0f, 40f); var v = SmBodyOf(p).K.Now; return KtAt(v, p.Disp, p.Aim, HeroUnit(p), KtV(v, KtHand) + KtWay(v[KtBlade], v[KtBlade + 1]) * 20f); }

    // ---- when and where
    public static float QbEnd => qbLook == "squad" ? 2.9f : qbLook == "giant" ? 2.75f : qbLook == "comb" ? 2.75f : qbLook == "lift" ? 3.0f : qbLook == "gild" ? 2.6f : qbLook == "wax" ? 2.75f : 2.85f;
    public static float[] QbStops => qbLook == "squad" ? new[] { 0.5f, 0.025f, 1.06f, 0.025f, 1.84f, 0.05f, 2.12f, 0.1f } : qbLook == "giant" ? new[] { 1.62f, 0.12f } : qbLook == "comb" ? new[] { 1.46f, 0.05f, 1.78f, 0.09f } :
      qbLook == "lift" ? new[] { 0.86f, 0.03f, 1.92f, 0.11f } : qbLook == "gild" ? new[] { 1.08f, 0.03f, 1.38f, 0.03f, 1.7f, 0.07f } : qbLook == "wax" ? new[] { 1.52f, 0.04f, 1.96f, 0.11f } : new[] { 1.1f, 0.06f, 1.84f, 0.08f };
    public static float[] QbShakes => qbLook == "squad" ? new[] { 0.5f, 3f, 1.06f, 3f, 1.84f, 7f, 1.96f, 4f, 2.12f, 13f } : qbLook == "giant" ? new[] { 1.1f, 3f, 1.62f, 15f } : qbLook == "comb" ? new[] { 1.05f, 2f, 1.46f, 6f, 1.56f, 4f, 1.68f, 4f, 1.78f, 13f } :
      qbLook == "lift" ? new[] { 0.9f, 4f, 1.92f, 14f, 2.3f, 3f } : qbLook == "gild" ? new[] { 1.08f, 4f, 1.38f, 4f, 1.7f, 9f } : qbLook == "wax" ? new[] { 1.52f, 4f, 1.96f, 13f } : new[] { 1.1f, 9f, 1.84f, 10f };
    public static readonly Dictionary<string, V2> QbLookAt = new Dictionary<string, V2> { ["squad"] = new V2(136f, -40f), ["giant"] = new V2(132f, -46f), ["comb"] = new V2(128f, -24f), ["lift"] = new V2(150f, -40f), ["gild"] = new V2(150f, -24f), ["wax"] = new V2(126f, -24f), ["boil"] = new V2(126f, -34f) };
    public static readonly Dictionary<string, V2[]> QbFoes = new Dictionary<string, V2[]> {
      ["squad"] = new[] { new V2(170f, -28f), new V2(222f, 28f), new V2(222f, -28f), new V2(168f, 30f) }, ["giant"] = new[] { new V2(172f, -28f), new V2(226f, 24f), new V2(232f, -26f), new V2(178f, 34f), new V2(200f, 2f) },
      ["comb"] = new[] { new V2(196f, 0f), new V2(236f, 24f), new V2(196f, -47f), new V2(155f, 24f) }, ["lift"] = new[] { new V2(140f, 4f), new V2(244f, -30f), new V2(286f, 2f), new V2(246f, 34f) },
      ["gild"] = new[] { new V2(238f, -52f), new V2(246f, 42f), new V2(292f, -6f), new V2(270f, -66f), new V2(284f, 52f) }, ["wax"] = new[] { new V2(184f, 0f), new V2(238f, -36f), new V2(246f, 28f), new V2(168f, 62f) },
      ["boil"] = new[] { new V2(152f, -24f), new V2(206f, -30f), new V2(216f, 22f), new V2(164f, 28f) } };
    static V2 QbOut(V2 s, V2 c) { var d = s - c; return d.Length < 1f ? new V2(1f, 0f) : d.Normalized(); }
    /// Where foe k is (z: off the floor), and what of it is lit.
    public static Vector3 QbFoe(int k, float t, out bool flash, out bool stun) {
      V2 s = QbFoes[qbLook][k]; var p = new Vector3(s.X, s.Y, 0f); float fl = 99f; stun = false; Action<float> hit = at => { if (t >= at) fl = Mathf.Min(fl, t - at); };
      switch (qbLook) {
        case "squad": {
          float on = k < 2 ? 0.46f + 0.07f * k : 1.02f + 0.07f * (k - 2); for (int i = 0; i < 3; i++) hit(on + 0.045f * i); p = QbFly(p, new V2(0f, k < 2 ? 7f : -7f), t, on, 16f, 0.34f);
          float pull = 0.4f * RoS(t, 1.84f, 2.08f); p.x = Mathf.Lerp(p.x, QbC.X, pull); p.y = Mathf.Lerp(p.y, QbC.Y, pull); stun = t > 1.84f && t < 2.12f; for (int i = 0; i < 5; i++) hit(1.84f + 0.056f * i); if (stun) p.x += 1.6f * Mathf.Sin(t * 60f + k);
          hit(2.12f); p = QbFly(p, QbOut(s, QbC) * 62f, t, 2.12f, 64f, 0.62f); break; }
        case "giant": hit(1.62f); p = QbFly(p, QbOut(s, QbC) * (k == 4 ? 30f : 64f), t, 1.62f, k == 4 ? 88f : 62f, 0.62f); hit(QbScatterHits(k)); break;
        case "comb": { int c = k == 0 ? 6 : k == 1 ? 1 : k == 2 ? 4 : 2; float on = QbCellAt(c); hit(on + 0.06f); if (t < QbCellBlow(c)) p.z = 11f * RoOut(t, on, on + 0.1f) + 12f * Mathf.Sin(MathX.Pi * RoL(t, on + 0.05f, on + 0.3f)); stun = t > on + 0.2f && t < QbCellBlow(c);
          float up = QbCellBlow(c); if (t >= up) { hit(up); hit(1.78f); p.z = 11f * (1f - RoL(t, up, up + 0.3f)); p = QbFly(p, c == 6 ? new V2(6f, 0f) : QbOut(s, QbC) * 46f, t, up, c == 6 ? 84f : 66f, 0.66f); } break; }
        case "lift": if (k == 0) { for (int i = 0; i < 4; i++) { hit(QbGrip(i)); p.x += 2.4f * Mathf.Sin(MathX.Pi * RoL(t, QbGrip(i), QbGrip(i) + 0.1f)) * (i % 2 == 0 ? 1f : -1f); } Vector3 c = QbHung(t); p = t < 0.9f ? p : c; stun = t > 0.5f && t < 2.5f; hit(1.92f); if (t > 1.92f) p = QbFly(c, new V2(-8f, 0f), t, 1.92f, 20f, 0.36f); }
          else { hit(1.92f); p = QbFly(p, QbOut(s, QbDrop) * 52f, t, 1.92f, 56f, 0.56f); hit(2.3f + 0.05f * k); stun = t > 2.4f; } break;
        case "gild": { int b = k < 3 ? k : k - 3; float on = QbGildHit(b); hit(on); p = QbFly(p, k < 3 ? new V2(16f, 0f) : QbOut(s, QbFoes["gild"][b]) * 22f, t, on, k < 3 ? 34f : 24f, 0.5f); stun = t > on + 0.45f; if (k != 2) { hit(QbGildHit(2)); } break; }
        case "wax": if (k == 0) { for (int i = 0; i < 4; i++) { hit(QbWaxHit(i)); p.x += 3f * Mathf.Sin(MathX.Pi * RoL(t, QbWaxHit(i), QbWaxHit(i) + 0.1f)); } stun = t > 1.1f && t < 1.96f; hit(1.96f); p = QbFly(p, new V2(40f, 0f), t, 1.96f, 46f, 0.6f); } else { float on = 1.98f + 0.0006f * (s - QbFoes["wax"][0]).Length; hit(on); p = QbFly(p, QbOut(s, QbFoes["wax"][0]) * 40f, t, on, 40f, 0.5f); } break;
        case "boil": { stun = t > 0.7f && t < 1.1f; hit(1.1f); if (t > 0.86f && t < 1.1f) p.z = 7f * RoS(t, 0.9f, 1.1f) + 1.6f * Mathf.Sin(t * 60f + k * 2f); if (t >= 1.1f) { float on = QbBoilHit(k), hi = 62f * Mathf.Sin(MathX.Pi * 0.5f * RoOut(t, 1.1f, 1.42f)); p.z = t < on ? hi + 3f * Mathf.Sin(t * 9f + k) : 0f; hit(on); if (t >= on) { float d = RoL(t, on, on + 0.1f); p.z = hi * (1f - d * d); p = QbFly(p, QbOut(s, QbPool) * 34f, t, on + 0.1f, 22f, 0.4f); } } break; }
      }
      flash = fl < 0.09f; return p;
    }
    public static readonly V2 QbPool = new V2(184f, 0f);
    /// The honey on the floor now: x, y, radius, age, how long it lasts.
    public static List<float[]> QbPools(float t) {
      var all = new List<float[]>(); Action<V2, float, float, float> add = (c, r, t0, over) => { if (t >= t0 && t < over && r > 2f) all.Add(new[] { c.X, c.Y, r, t - t0, over - t0 }); };
      if (QbWithHoney) { V2 c = qbLook == "gild" ? QbGildPool : QbPool; float big = qbLook == "boil" ? 1.22f : 1f, left = qbLook == "boil" ? 1f - 0.5f * RoS(t, 1.1f, 1.3f) : 1f; for (int i = 0; i < 7; i++) { V2 o = i == 0 ? V2.Zero : V2.FromAngle(i * MathX.Tau / 6f + 0.25f) * (32f * big); float t0 = 0.18f + 0.05f * ((i * 3) % 7); add(c + o, (i == 0 ? 36f : 27f + 4f * RoH(i)) * big * RoOut(t, t0, t0 + 0.2f) * left, t0, 9f); } }
      switch (qbLook) {
        case "squad": add(QbC, 74f, 2.14f, 9f); break; case "giant": add(QbC, 88f, 1.66f, 9f); break; case "comb": add(QbC, 84f, 1.8f, 9f); break; case "lift": add(QbDrop, 64f, 1.95f, 9f); break;
        case "gild": for (int i = 0; i < 3; i++) add(QbFoes["gild"][i], i == 2 ? 56f : 46f, QbGildHit(i) + 0.03f, 9f); break; case "wax": add(QbFoes["wax"][0], 74f, 1.99f, 9f); break;
      }
      return all;
    }

    // ---- bees
    /// One bee (the game's model) at `at`, flying `way`, k its size, rolled over by `roll`, its tail tucked under by `tuck` (1: stinger first); gild 0-1: wet with honey.
    void QbBee(int id, Vector3 at, Vector3 way, float k = 1f, float roll = 0f, float tuck = 0f, float gild = 0f, float alpha = 1f, float dark = 0f) {
      V2 o = RoXY(at); if (k < 0.05f || !PvModelBegin(o)) return; MsBegin(o, 0f, 1f, BeeGold, 18f); m3Rise = at.z; mAlpha = alpha;
      if (BmAb("Bee")) {
        if (way.sqrMagnitude < 1e-4f) way = Vector3.right; way = way.normalized; float beat = Mathf.Sin(qbT * 190f + id * 1.7f); var flat = BmBone.Along(Vector3.zero, way, Vector3.forward); Vector3 up = flat.Z * Mathf.Cos(roll) + flat.Y * Mathf.Sin(roll); var body = BmBone.Along(Vector3.zero, way, up).Turn(Vector3.zero, -1.5f * tuck);
        bmTint = Rgba.White.Mix(new Rgba(1.7f, 1.25f, 0.5f), gild).Mix(new Rgba(0.42f, 0.28f, 0.16f), dark); bmHot = gild > 0f ? QbGold.WithAlpha(0.35f * gild) : default(Rgba);
        AbPut("body", body.O, body.X * k, body.Y * k, body.Z * k); bmTint = Rgba.White; bmHot = default(Rgba);
        for (int s = -1; s <= 1; s += 2) { AbVane("wingF", body, V3(2.4f, 1.4f, 3.6f), s, 0.52f + beat * 0.5f, 0.34f, k); AbVane("wingH", body, V3(0.4f, 1.4f, 3.4f), s, 0.34f + beat * 0.44f, 0.66f, k); }
      }
      MsEnd(950000 + id, 0f, 0); m3Bias = 0f; m3Rise = 0f; mAlpha = 1f; PvModelEnd(); PvFloor();
    }
    /// A bee on its way along `p`, leaning into its turns, a streak of light behind it.
    void QbFlies(int id, Func<float, Vector3> p, float t, float k = 1f, float streak = 1f, float gild = 0f, float from = 0f, float dark = 0f) {
      Vector3 a = p(t), v = (p(t + 0.006f) - p(t - 0.006f)) / 0.012f, was = (p(t - 0.02f) - p(t - 0.032f)) / 0.012f; float sp = v.magnitude; if (sp < 30f) v = Vector3.Lerp(Vector3.right * 30f, v, sp / 30f);
      float turn = was.x * v.y - was.y * v.x, lean = sp > 30f ? Mathf.Clamp(turn / (sp * sp + 400f) * 5f, -1.2f, 1.2f) : 0f; float fast = Mathf.Clamp01((sp - 60f) / 260f) * streak;
      if (fast > 0.02f) { Rgba hot = gild > 0.1f ? QbHoney : QbGold; Vector3 q = a; for (int i = 1; i <= 9; i++) { float b = t - 0.011f * i; if (b < from) break; Vector3 n = p(b); float f = 1f - i / 9.5f; EfStick(q, n, 6.5f * k * f, 6.5f * k * (f - 0.1f), hot.WithAlpha(0.62f * f * fast), hot.WithAlpha(0.55f * (f - 0.1f) * fast)); EfStick(q, n, 2.4f * k * f, 2.2f * k * f, QbLight.WithAlpha(0.9f * f * fast), QbLight.WithAlpha(0.8f * f * fast)); q = n; } }
      if (gild > 0.1f) for (int i = 0; i < 5; i++) { float age = MathX.Fmod(t * 3.3f + RoH(id + i * 3), 1f) * 0.3f, b = t - age; if (b < from) continue; Vector3 q = p(b); q.z = Mathf.Max(1f, q.z - 230f * age * age); EfStick(q, q + QbV(0f, 0f, 4f + 12f * age), 3.6f * (1f - age * 2f), 0.8f, QbHoney, QbDeep); }
      QbShade(a, 5f * k); QbBee(id, a, v, k, lean, 0f, gild, 1f, dark);
    }
    void QbShade(Vector3 at, float r) { float hi = Mathf.Clamp01(at.z / 130f); V2 g = RoXY(at); EfBegin(g); EfDown(); Ellipse(g, r * (1.3f - 0.4f * hi), r * (0.9f - 0.3f * hi), 0f, new Rgba(0f, 0f, 0f, 0.4f - 0.28f * hi), 12); EfUp(); EfEnd(); }
    /// A smooth way through places in time: t,x,y,z, t,x,y,z... (from the mockup's own home).
    static Vector3 QbWay(float t, params float[] q) {
      int n = q.Length / 4, i = 0; Func<int, Vector3> at = j => { j = Mathf.Clamp(j, 0, n - 1); return new Vector3(q[j * 4 + 1], q[j * 4 + 2], q[j * 4 + 3]); }; Func<int, float> w = j => q[Mathf.Clamp(j, 0, n - 1) * 4];
      if (t <= w(0)) return Qb(at(0).x, at(0).y, at(0).z); if (t >= w(n - 1)) return Qb(at(n - 1).x, at(n - 1).y, at(n - 1).z); while (i < n - 2 && t > w(i + 1)) i++;
      float h = w(i + 1) - w(i), u = (t - w(i)) / h; Vector3 p0 = at(i), p1 = at(i + 1), m0 = i == 0 ? (p1 - p0) / h : (p1 - at(i - 1)) / (w(i + 1) - w(i - 1)), m1 = i + 2 > n - 1 ? (p1 - p0) / h : (at(i + 2) - p0) / (w(i + 2) - w(i)); float u2 = u * u, u3 = u2 * u;
      Vector3 p = p0 * (2f * u3 - 3f * u2 + 1f) + m0 * (h * (u3 - 2f * u2 + u)) + p1 * (3f * u2 - 2f * u3) + m1 * (h * (u3 - u2)); return Qb(p.x, p.y, p.z);
    }
    /// A sting going in: a white star, a wax hexagon flung open round it, honey out of the far side.
    void QbSting(Vector3 at, Vector3 way, float age, int seed, float size = 1f) {
      if (age < 0f || age > 0.5f) return; way = way.normalized; float k = RoL(age, 0f, 0.26f), f = 1f - k; V2 o = RoXY(at);
      if (k < 1f) {
        EfPuff(o, at.z, 15f * size * f, QbLight.WithAlpha(0.9f * f)); Vector3 s = Vector3.Cross(way, Mathf.Abs(way.z) > 0.9f ? Vector3.right : Vector3.forward).normalized, u = Vector3.Cross(s, way); float r = (7f + 21f * RoOut(k, 0f, 1f)) * size;
        for (int i = 0; i < 6; i++) { float a = i * MathX.Tau / 6f, b = (i + 1) * MathX.Tau / 6f; Vector3 p = at + (s * Mathf.Cos(a) + u * Mathf.Sin(a)) * r, q = at + (s * Mathf.Cos(b) + u * Mathf.Sin(b)) * r; p.z = Mathf.Max(0.6f, p.z); q.z = Mathf.Max(0.6f, q.z); EfStick(p, q, 4f * size * f, 4f * size * f, QbLight.Mix(QbGold, k).WithAlpha(f), QbLight.Mix(QbGold, k).WithAlpha(f)); }
        for (int i = 0; i < 7; i++) { float a = i * 2.4f + seed; Vector3 d = (way * 0.9f + (s * Mathf.Cos(a) + u * Mathf.Sin(a)) * (0.3f + 0.6f * RoH(i + seed))).normalized; float l = (12f + 30f * RoH(i + seed + 4)) * size * RoOut(k, 0f, 1f); EfStick(at + d * (l * 0.45f), at + d * l, 1f, 4.6f * size * f, QbHoney, QbLight); }
      }
      QbSpray(at, 60f * size, 90f, age, (int)(6 * size), 900 + seed * 11, new V2(way.x, way.y) * 70f, 0.62f * size);
    }
    /// A wax cell: six walls round a pool of honey (fill 0-1 of its depth), h high, glowing by `lit`; lying at c, or in the air at z with its mouth up.
    void QbCell(int id, V2 c, float z, float R, float h, float fill, float lit = 0f, float alpha = 1f, float turn = 0f) {
      if (h < 0.4f || R < 1f) return; QbModel(id, Qb(c.X, c.Y, z), Mathf.Max(20f, R), () => {
        Vector3 u = QbV(Mathf.Cos(turn), Mathf.Sin(turn), 0f), v = QbV(-Mathf.Sin(turn), Mathf.Cos(turn), 0f), n = Vector3.forward; msGloss = 0.35f; Rgba wax = QbWax.Mix(QbAmber, 0.3f).Mix(QbLight, lit * 0.7f);
        for (int i = 0; i < 6; i++) { float a = i * MathX.Tau / 6f, b = (i + 1) * MathX.Tau / 6f, m = (a + b) * 0.5f; Vector3 w = u * Mathf.Cos(m) + v * Mathf.Sin(m), l = Vector3.Cross(n, w); MsBox(w * (R * 0.8f) + n * (h * 0.5f), l, w, n, new Vector3(R * 0.5f, R * 0.075f, h * 0.5f), R * 0.03f, wax); }
        if (fill > 0.02f) { msGloss = 1f; int k = 0; Rgba hon = QbAmber.Mix(QbHoney, 0.4f + 0.5f * lit).Mix(QbLight, lit * 0.55f); Vector3 top = n * (h * (0.1f + 0.78f * fill)); MsRing(ref k, 6, top - n * 0.6f, u, v, R * 0.84f, n, 0.5f); MsRing(ref k, 6, top, u, v, R * 0.78f, n, 1f); MsRing(ref k, 6, top + n * (1.6f * fill), u, v, 0.01f, n, 1f); m3Bias = 1f; MsSkin(k, 6, hon, Vector3.zero); m3Bias = 2f; MsBlob(top - u * (R * 0.25f) - v * (R * 0.22f) + n * 1.6f, u, v, n, R * 0.2f, R * 0.1f, 0.8f, QbLight); m3Bias = 0f; }
      }, 1f, alpha);
    }
    /// A click: your cursor, and the wax cell that opens at it in the air, a flash, and its walls thrown off as the bee leaves it.
    void QbHatch(int id, V2 c, float z, float age, float R = 11f) {
      if (age < 0f || age > 0.42f) return; float up = RoOut(age, 0f, 0.07f), gone = RoL(age, 0.13f, 0.34f); Vector3 at = Qb(c.X, c.Y, z); V2 o = RoXY(at);
      if (gone <= 0f) QbCell(id, c, z - 4f, R * (1.25f * up - 0.25f * RoL(age, 0.07f, 0.13f)), 8f * up, 1f - RoL(age, 0.05f, 0.13f), 1f - RoL(age, 0f, 0.13f), 1f, age * 3f);
      else for (int i = 0; i < 6; i++) { float a = i * MathX.Tau / 6f + id, r = R * (0.9f + 1.9f * RoOut(gone, 0f, 1f)); Vector3 p = at + QbV(Mathf.Cos(a) * r, Mathf.Sin(a) * r, 12f * gone - 30f * gone * gone), d = QbV(-Mathf.Sin(a + gone * 5f), Mathf.Cos(a + gone * 5f), 0.5f * Mathf.Sin(gone * 9f + i)).normalized * (5f * (1f - gone)); p.z = Mathf.Max(1f, p.z); EfStick(p - d, p + d, 4.6f * (1f - gone), 4.6f * (1f - gone), QbWax, QbGold); }
      if (age < 0.16f) EfPuff(o, at.z, 20f * (1f - age / 0.16f), QbLight.WithAlpha(0.8f * (1f - age / 0.16f)));
    }
    /// Your cursor on the floor: a gold hexagon with a dot, that jumps with every click.
    void QbCursor(V2 c, params float[] clicks) {
      float last = 9f; foreach (float q in clicks) if (qbT >= q) last = Mathf.Min(last, qbT - q); V2 o = qbHome + c; float k = Mathf.Clamp01(last / 0.24f), R = 13f - 5f * (1f - k) * (k > 0f ? 1f : 0f); EfBegin(o); EfDown(); HexOutline(o, R + 1.2f, 3.4f, new Rgba(0.1f, 0.05f, 0f, 0.7f)); HexOutline(o, R, 2f, Rgba.White); Circle(o, 2.4f, Rgba.White, 10); if (k < 1f) { HexOutline(o, 13f + 30f * RoOut(k, 0f, 1f), 3.4f * (1f - k) + 0.3f, QbLight.WithAlpha(1f - k)); FanGradient(o, 26f * (1f - k) + 6f, QbLight.WithAlpha(0.7f * (1f - k)), QbGold.WithAlpha(0f), 20); } EfUp(); EfEnd();
    }
    /// A blast of honey: the flash, a crown, a spout, hexagons of light run out over the floor.
    void QbBlast(int id, V2 c, float R, float age, float high = 1.3f, float spout = 90f) {
      if (age < 0f) return; QbCrown(c, R, age, id * 7, high); QbCracks(c, R * 0.85f, age); if (spout > 0f) QbSpout(600 + id, c, R * 0.3f, spout * QbUp(age, 0.08f, 0.08f, 0.28f), id); float k = RoL(age, 0f, 0.42f); V2 o = qbHome + c;
      if (k < 1f) { EfWave(o, R * 1.1f * RoOut(k, 0f, 1f) + 12f, 46f * (1f - k), QbHoney.Mix(QbLight, 0.5f).WithAlpha(0.75f * (1f - k)), 54); if (age < 0.07f) EfPuff(o, 22f, R * 0.5f * (1f - age / 0.07f), QbLight.WithAlpha(0.95f)); EfBegin(o); EfDown(); for (int i = 0; i < 3; i++) { float q = RoL(age, 0.05f * i, 0.34f + 0.05f * i); if (q > 0f && q < 1f) HexOutline(o, R * (0.3f + 1.15f * RoOut(q, 0f, 1f)), 6f * (1f - q) + 0.4f, QbLight.WithAlpha(0.85f * (1f - q))); } EfUp(); EfEnd(); }
    }

    // ---- Fire: Stinger Squadron
    static readonly float[] QbSquadClicks = { 0.22f, 0.78f, 1.34f };
    /// Where bee i of the first two wings is before the drill: out of its cell, through them in a V, up and round, over the top.
    static Vector3 QbWing(int i, float t) {
      int w = i / 3, n = i % 3; float s = w == 0 ? 1f : -1f, t0 = QbSquadClicks[w], late = n == 0 ? 0f : 0.045f * (n == 1 ? 1f : 1.5f), a = t0 + late; V2 d = new V2(0.56f, 0.83f * s), o = new V2(-d.Y, d.X) * (n == 0 ? 0f : n == 1 ? 21f : -21f); V2 b = QbC - d * 104f + o;
      Vector3 p = QbWay(t, a, b.X, b.Y, 34f, a + 0.12f, b.X - 5f * d.X, b.Y - 5f * d.Y, 46f, a + 0.28f, QbC.X + o.X * 0.8f, QbC.Y + o.Y * 0.8f, 19f, a + 0.4f, QbC.X + d.X * 84f + o.X, QbC.Y + d.Y * 84f + o.Y, 42f, a + 0.56f, QbC.X + d.X * 92f + 26f, QbC.Y + d.Y * 40f + o.Y, 104f, a + 0.76f, QbC.X - 10f, QbC.Y - d.Y * 46f + o.Y * 0.5f, 122f, a + 1f, QbC.X - 52f, QbC.Y + 10f * s, 112f, a + 1.2f, QbC.X, QbC.Y + 40f * s, 108f);
      return p;
    }
    static float QbDrillZ(float t) => t < 1.72f ? 64f + 16f * RoS(t, 1.5f, 1.72f) : Mathf.Lerp(80f, -7f, Mathf.Pow(RoL(t, 1.72f, 1.84f), 1.8f));
    /// Bee j of 18 in the drill: wound round a cone, its point down.
    static Vector3 QbDrillAt(int j, float t) { float u = (j + 0.6f) / 18f, tight = 1f - 0.35f * RoS(t, 1.5f, 1.8f), a = j * 2.39996f + 9f * t + 26f * Mathf.Max(0f, t - 1.5f), r = (3f + 34f * Mathf.Pow(u, 1.15f)) * tight * (t > 1.84f ? 1f + 0.05f * Mathf.Sin(t * 90f + j) : 1f); return Qb(QbC.X + Mathf.Cos(a) * r, QbC.Y + Mathf.Sin(a) * r, QbDrillZ(t) + 2f + u * 74f); }
    void QbSquad(float t) {
      QbCursor(QbC, QbSquadClicks); for (int w = 0; w < 2; w++) for (int n = 0; n < 3; n++) { int i = w * 3 + n; Vector3 a = QbWing(i, 0f); float late = n == 0 ? 0f : n == 1 ? 0.045f : 0.0675f; QbHatch(40 + i, new V2(a.x - qbHome.X, a.y - qbHome.Y), 34f, t - QbSquadClicks[w] - late); }
      for (int n = 0; n < 12; n++) { float a = n * MathX.Tau / 12f + 0.3f; if (n % 2 == 0) QbHatch(50 + n, QbC + new V2(Mathf.Cos(a), Mathf.Sin(a)) * 52f, 96f, t - 1.34f - 0.012f * n); }
      for (int j = 0; j < 18; j++) {
        bool old = j < 6; int q = j; float t0 = old ? QbSquadClicks[j / 3] + (j % 3) * 0.03f : 1.36f + 0.012f * (j - 6); if (t < t0 + 0.05f) continue; float a0 = (j - 6) * MathX.Tau / 12f + 0.3f; int slot = (j * 7) % 18;
        Func<float, Vector3> way = s => { float into = RoS(s, 1.4f, 1.62f); Vector3 from = old ? QbWing(q, s) : Qb(QbC.X + Mathf.Cos(a0 + (s - t0) * 4f) * 52f, QbC.Y + Mathf.Sin(a0 + (s - t0) * 4f) * 52f, 96f + 20f * RoOut(s, t0, t0 + 0.2f)); Vector3 p = into <= 0f ? from : Vector3.Lerp(from, QbDrillAt(slot, s), into);
          if (s > 2.12f) { Vector3 was = Vector3.Lerp(from, QbDrillAt(slot, 2.12f), 1f); float e = s - 2.12f, an = q * 2.39996f; was.z = Mathf.Max(8f, was.z); p = was + QbV(Mathf.Cos(an) * 250f * e, Mathf.Sin(an) * 200f * e, 120f * e + 70f * Mathf.Sin(e * 7f + q) * e + 160f * e * e); } return p; };
        float fade = 1f - RoL(t, 2.55f, 2.85f); if (fade > 0f) QbFlies(j, way, t, (0.95f + 0.12f * (j % 3)) * (fade < 1f ? fade : 1f), 1f, 0f, t0);
      }
      foreach (int k in new[] { 0, 1, 2, 3 }) { float on = k < 2 ? 0.46f + 0.07f * k : 1.02f + 0.07f * (k - 2); V2 f = QbFoes["squad"][k]; for (int i = 0; i < 3; i++) QbSting(Qb(f.X + (i - 1) * 6f, f.Y + (i - 1) * 3f, 20f + 5f * i), QbV(0.5f, k < 2 ? 0.8f : -0.8f, 0.1f), t - on - 0.045f * i, k * 3 + i, 0.95f); }
      // the drill: a spiral of light wound round it, the air it drags, the floor it chews
      QbMark(QbC, 78f, RoL(t, 1.4f, 1.55f) * (1f - RoL(t, 2.08f, 2.14f))); if (t > 1.5f && t < 2.14f) {
        float on = RoL(t, 1.5f, 1.66f), z0 = QbDrillZ(t); for (int s = 0; s < 3; s++) { Vector3 q = default(Vector3); for (int i = 0; i <= 22; i++) { float u = i / 22f, a = s * MathX.Tau / 3f + u * 8.5f - t * 30f, r = 2f + 31f * Mathf.Pow(u, 1.1f); Vector3 p = Qb(QbC.X + Mathf.Cos(a) * r, QbC.Y + Mathf.Sin(a) * r, z0 + u * 84f); if (i > 0 && p.z > 1f) EfStick(q, p, 1f + 5f * u, 1f + 5f * u, QbHoney.Mix(QbLight, 0.5f).WithAlpha(0.75f * on * (1f - 0.55f * u)), QbHoney.Mix(QbLight, 0.5f).WithAlpha(0.75f * on * (1f - 0.55f * u))); q = p; } }
        if (t > 1.84f) { QbCrown(QbC, 44f, (t - 1.84f) * 0.8f, 5, 0.8f); for (int i = 0; i < 6; i++) { float b = 1.84f + 0.046f * i; QbSpray(Qb(QbC.X, QbC.Y, 4f), 150f, 190f, t - b, 8, 300 + i * 20, V2.Zero, 0.85f); } EfPuff(qbHome + QbC, 8f, 20f + 5f * Mathf.Sin(t * 80f), QbLight.WithAlpha(0.7f)); for (int i = 0; i < 14; i++) { float a = RoH(i + (int)(t * 40f) * 3) * MathX.Tau; Vector3 p = Qb(QbC.X + Mathf.Cos(a) * 10f, QbC.Y + Mathf.Sin(a) * 10f, 3f), d = QbV(Mathf.Cos(a), Mathf.Sin(a), 0.5f + RoH(i) * 0.9f) * (16f + 30f * RoH(i + 9)); EfStick(p + d * 0.3f, p + d, 3.6f, 0.5f, QbLight, QbHoney); } for (int k = 0; k < 4; k++) QbPulse(QbC, 74f, t - 1.86f - 0.06f * k); }
      }
      QbBlast(1, QbC, 96f, t - 2.12f);
    }

    // ---- Fire: The Big Bee
    static readonly float[] QbGiantClicks = { 0.18f, 0.43f, 0.68f, 0.93f, 1.5f }; const int QbMany = 52;
    /// Where bee j sits in the big bee, in its own frame (x ahead, y to its right, z up), and whether it's in a dark band.
    static Vector3 QbSeat(int j, out bool dark) {
      dark = false; if (j < 26) { float u = (j + 0.5f) / 26f, x = Mathf.Lerp(-4f, -46f, u), fat = Mathf.Sin(MathX.Pi * (0.16f + 0.8f * u)), a = j * 2.39996f; dark = Mathf.FloorToInt(u * 5f) % 2 == 1; return new Vector3(x, Mathf.Cos(a) * 17f * fat, Mathf.Sin(a) * 15f * fat - 3f - 8f * u * u); }
      if (j < 38) { Vector3 b = QbBall(j - 26, 12); return new Vector3(11f + b.x * 11f, b.y * 12.5f, 2f + b.z * 11.5f); } if (j < 46) { Vector3 b = QbBall(j - 38, 8); dark = true; return new Vector3(29f + b.x * 7f, b.y * 8.5f, 0f + b.z * 8f); }
      float w = (j - 46) / 6f; return new Vector3(-50f - 20f * w, (j % 2 == 0 ? 1f : -1f) * 4.5f * (1f - w), -13f - 7f * w);
    }
    static BmBone QbBigAt(float t) {
      float born = RoOut(t, 0.2f, 1.1f), rear = RoS(t, 1.16f, 1.36f) * (1f - RoL(t, 1.5f, 1.56f)), tip = RoS(t, 1.46f, 1.57f), fall = Mathf.Pow(RoL(t, 1.53f, 1.62f), 1.7f); float z = Mathf.Lerp(64f, 86f, born) + 5f * Mathf.Sin(t * 8f) * (1f - tip) + 26f * RoS(t, 1.16f, 1.5f) - 92f * fall;
      float face = Mathf.Lerp(-0.5f, MathX.Pi * 0.74f, RoS(t, 0.2f, 1.05f)); var b = BmBone.Root.Turn(Vector3.zero, 0f, face, 0f, Qb(QbC.X + 6f * (1f - fall), QbC.Y, z)); return b.Turn(Vector3.zero, -0.42f * rear - 1.45f * tip, 0f, 0.1f * Mathf.Sin(t * 6f) * (1f - tip));
    }
    static float QbScatterHits(int k) => 1.98f + 0.05f * k;
    void QbGiant(float t) {
      QbCursor(QbC, QbGiantClicks); var big = QbBigAt(Mathf.Min(t, 1.62f)); float full = RoS(t, 0.95f, 1.12f);
      for (int c = 0; c < 4; c++) { float age = t - QbGiantClicks[c]; for (int i = 0; i < 3; i++) QbHatch(60 + c * 3 + i, QbC + V2.FromAngle(i * 2.094f + c) * 17f, 8f, age - 0.015f * i, 13f); QbSpray(Qb(QbC.X, QbC.Y, 6f), 50f, 150f, age, 10, 1200 + c * 30, V2.Zero, 0.7f); if (age > 0f && age < 0.35f) { Vector3 q = default(Vector3); for (int s = 0; s < 2; s++) for (int i = 0; i <= 14; i++) { float u = i / 14f, a = s * MathX.Pi + u * 7f + age * 14f, r = 26f * (1f - 0.5f * u); Vector3 p = Qb(QbC.X + Mathf.Cos(a) * r, QbC.Y + Mathf.Sin(a) * r, 4f + 66f * u * RoOut(age, 0f, 0.14f)); if (i > 0) EfStick(q, p, 3.4f * (1f - u) + 0.6f, 3.4f * (1f - u) + 0.6f, QbLight.WithAlpha(0.7f * (1f - age / 0.35f)), QbLight.WithAlpha(0.6f * (1f - age / 0.35f))); q = p; } } }
      if (t < 1.62f) { Vector3 g = big.O; QbShade(g, 34f * (0.4f + 0.6f * RoL(t, 0.3f, 1f))); QbMark(QbC, 100f, RoL(t, 1.05f, 1.2f) * (1f - RoL(t, 1.56f, 1.62f)));
        // the light it's all held together by, and the wings
        EfPuff(RoXY(big.At(V3(-20f, 0f, -4f))), big.At(V3(-20f, 0f, -4f)).z, 26f * RoL(t, 0.3f, 0.95f), QbHoney.WithAlpha(0.5f)); EfPuff(RoXY(big.At(V3(12f, 0f, 2f))), big.At(V3(12f, 0f, 2f)).z, 20f * RoL(t, 0.5f, 1f), QbHoney.WithAlpha(0.5f));
        float wing = RoOut(t, 0.9f, 1.12f); if (wing > 0.02f) QbModel(700, big.O, 70f, () => { float beat = Mathf.Sin(t * 74f); for (int s = -1; s <= 1; s += 2) for (int w = 0; w < 2; w++) { float up = 1.02f + 0.42f * beat - w * 0.22f, len = (w == 0 ? 74f : 50f) * wing; Vector3 o = big.Way(V3((s < 0 ? -0.15f : -0.5f) - w * 0.5f, s * Mathf.Cos(up), Mathf.Sin(up)).normalized), x = big.Way(Vector3.right) * s, r = big.Way(V3(14f - w * 9f, s * 9f, 11f)); float[] wide = { 2f, 9f, 14f, 15f, 11f, 1f }; for (int i = 0; i < 6; i++) { float u = i / 5f; MsE(r + o * (len * u) - x * (wide[i] * (1f - 0.25f * w)), r + o * (len * u) + x * (wide[i] * 0.7f)); } MsSheet(new Rgba(1f, 0.93f, 0.7f, 0.62f)); m3Bias = 0.5f; for (int v = 0; v < 3; v++) MsVein(r, r + o * (len * (0.95f - 0.12f * v)) + x * ((v - 1) * 9f), 0.9f, QbGold); m3Bias = 0f; } });
        if (t > 1.0f) for (int s = -1; s <= 1; s += 2) { Vector3 a = big.At(V3(34f, s * 4f, 7f)), b = big.At(V3(44f, s * 11f, 20f)), c = big.At(V3(54f, s * 14f, 17f)); EfStick(a, b, 2.6f, 2.2f, QbDeep, QbDeep); EfStick(b, c, 2.2f, 3.4f, QbDeep, QbDeep); Vector3 e = big.At(V3(36f, s * 5.5f, 3f)); EfBall(RoXY(e), e.z, 4.6f * full, Rgba.White, 10); EfBall(RoXY(e), e.z + 0.5f, 2.6f * full, new Rgba(1f, 0.35f, 0.1f), 8); }
        if (full > 0f && t > 1f) { Vector3 a = big.At(V3(-62f, 0f, -17f)), b = big.At(V3(-96f, 0f, -24f)); EfStick(a, b, 11f * full, 0.6f, QbDeep, QbLight); EfStick(a, Vector3.Lerp(a, b, 0.9f), 4f * full, 0.5f, QbLight, Rgba.White); }
        if (t > 1.53f) for (int i = 0; i < 16; i++) { float a = i * 2.4f, r = 10f + 32f * RoH(i); Vector3 p = Qb(QbC.X + Mathf.Cos(a) * r, QbC.Y + Mathf.Sin(a) * r, big.O.z + 30f + 30f * RoH(i + 5)); EfStick(p, p + QbV(0f, 0f, 60f), 3.4f, 0.4f, QbLight.WithAlpha(0.8f), QbGold.WithAlpha(0f)); }
        float roar = RoL(t, 0.98f, 1.3f); if (roar > 0f && roar < 1f) { RoHoop(big.O, 30f + 74f * RoOut(roar, 0f, 1f), 0f, 1.1f, 5f * (1f - roar), QbLight.WithAlpha(1f - roar), 36); EfPuff(RoXY(big.O), big.O.z, 66f * (1f - roar), QbLight.WithAlpha(0.55f * (1f - roar))); } }
      for (int j = 0; j < QbMany; j++) {
        int q = (j * 29) % QbMany, c = j / 13; bool dark; Vector3 seat = QbSeat(q, out dark); float t0 = QbGiantClicks[c] + 0.07f + 0.012f * (j % 13), t1 = t0 + 0.3f, a0 = j * 2.39996f; if (t < t0) continue;
        Func<float, Vector3> way = s => { float u = RoL(s, t0, t1), e = u * u * (3f - 2f * u); var b = QbBigAt(Mathf.Min(s, 1.62f)); Vector3 home = b.At(seat) + QbV(0f, 0f, 0.9f * Mathf.Sin(s * 30f + q)); float a = a0 + 9f * u, r = 20f + 26f * Mathf.Sin(MathX.Pi * u); Vector3 up = Qb(QbC.X + Mathf.Cos(a) * r, QbC.Y + Mathf.Sin(a) * r, 8f + 84f * u), p = Vector3.Lerp(up, home, Mathf.Pow(e, 1.6f));
          if (s > 1.62f) { float g = s - 1.62f, an = a0, v = 230f + 190f * RoH(j + 3); p.z = Mathf.Max(6f, p.z); Vector3 o = p + QbV(Mathf.Cos(an) * v * g, Mathf.Sin(an) * v * 0.8f * g, (150f + 130f * RoH(j)) * g + 14f * Mathf.Sin(g * 15f + j)); if (j % 3 != 0) { int k = j % 5; float on = QbScatterHits(k) + 0.012f * (j % 7); bool fl, st; Vector3 f0 = QbFoe(k, on, out fl, out st), hit = Qb(f0.x, f0.y, f0.z + 20f); float u2 = Mathf.Pow(RoL(s, 1.7f, on), 1.8f); o = Vector3.Lerp(o, hit, u2); if (s > on) { float h = s - on; o = hit + QbV(Mathf.Cos(an * 1.7f) * 330f * h, Mathf.Sin(an * 1.7f) * 260f * h, 230f * h); } } p = o; } return p; };
        float fade = 1f - RoL(t, 2.3f, 2.7f); if (fade <= 0f) continue; Vector3 at = way(t); bool set = t >= t1 && t < 1.62f; if (set) QbBee(j, at, big.Way(Vector3.right) + big.Way(new Vector3(0f, seat.y, seat.z)) * 0.016f, 1.08f, 0f, 0f, 0.15f, 1f, dark ? 0.85f : 0f); else QbFlies(j, way, t, 1.0f * fade, t > 1.62f ? 1f : 0.8f, 0f, t0, 0f);
      }
      QbBlast(2, QbC, 118f, t - 1.62f, 1.5f, 116f); for (int k = 0; k < 5; k++) { bool fl, st; Vector3 f = QbFoe(k, t, out fl, out st); for (int i = 0; i < 2; i++) QbSting(Qb(f.x, f.y, f.z + 18f + 7f * i), QbV(i == 0 ? 1f : -1f, 0.3f, -0.4f), t - QbScatterHits(k) - 0.04f * i, 40 + k * 2 + i, 0.9f); }
    }

    // ---- Fire: Honeycomb
    static float QbCellAt(int i) => 0.2f + 0.17f * i + (i == 6 ? 0.24f : 0f); static float QbCellBlow(int i) => i == 6 ? 1.78f : 1.54f + 0.036f * i; static readonly int[] QbRound = { 0, 1, 5, 4, 3, 2 };
    /// Cell i: six round the middle, in the order you click them; 6 the middle.
    static V2 QbCellC(int i) { if (i == 6) return QbC; int n = i == 0 ? 1 : i == 1 ? 0 : i == 2 ? 2 : i == 3 ? 3 : i == 4 ? 4 : 5; float a = MathX.Pi / 6f + n * MathX.Pi / 3f; if (i == 1) a = MathX.Pi / 6f; if (i == 0) a = MathX.Pi / 2f; if (i == 2) a = 5f * MathX.Pi / 6f; if (i == 3) a = 7f * MathX.Pi / 6f; if (i == 4) a = 3f * MathX.Pi / 2f; if (i == 5) a = 11f * MathX.Pi / 6f; return QbC + V2.FromAngle(a) * 47f; }
    void QbComb(float t) {
      var clicks = new float[7]; for (int i = 0; i < 7; i++) clicks[i] = QbCellAt(i); V2 cur = QbCellC(0); for (int i = 1; i < 7; i++) cur = V2.Lerp(cur, QbCellC(i), RoS(t, clicks[i - 1] + 0.05f, clicks[i] - 0.01f)); QbCursor(cur, clicks);
      float shut = RoL(t, 1.46f, 1.54f); for (int i = 0; i < 7; i++) {
        float age = t - clicks[i], blow = t - QbCellBlow(i); V2 c = QbCellC(i); if (age < 0f) continue; float pop = RoOut(age, 0f, 0.09f) * (1f + 0.45f * Mathf.Exp(-age * 16f) * Mathf.Sin(age * 46f));
        float pulse = Mathf.Clamp01(Mathf.Exp(-age * 7f) + (t > 1.28f ? 0.5f * Mathf.Max(0f, Mathf.Sin((t - 1.28f) * 26f - i * 1.05f)) : 0f) + shut), lit = blow < 0f ? pulse : 0f, left = 1f - RoS(blow, 0.5f, 0.9f);
        if (blow < 0f || left > 0f) QbCell(100 + i, c, 0.4f, 29.5f, (blow < 0f ? 15f * pop + 3f * shut : 7f * left), blow < 0f ? RoL(age, 0.02f, 0.12f) : 0.3f, lit, 1f);
        if (age < 0.4f) { QbSpray(Qb(c.X, c.Y, 12f), 42f, 130f, age, 9, 1500 + i * 20, V2.Zero, 0.7f); QbDust(Qb(c.X, c.Y, 1f), 32f, age); }
        if (blow < 0f && lit > 0.5f) { EfWave(qbHome + c, 22f, 30f * (lit - 0.4f), QbLight.WithAlpha(0.5f * lit), 6, 0f, MathX.Tau, 0.05f, 12f); }
        // the bees out of it: one as it opens, straight up through whoever's on it, round over the comb, and three more as it blows
        int q = i; float a0 = (c - QbC).IsZero ? 0f : (c - QbC).Angle, tb = clicks[i] + 0.04f; if (t > tb) { Func<float, Vector3> way = s => { float e = s - tb, u = RoS(e, 0.1f, 0.3f), a = a0 + 7f * Mathf.Max(0f, e - 0.1f), r = Mathf.Lerp(i == 6 ? 2f : 47f, 40f + 5f * (q % 3), u); Vector3 p = Qb(QbC.X + Mathf.Cos(a) * r, QbC.Y + Mathf.Sin(a) * r, 8f + 62f * RoOut(e, 0f, 0.16f) + 8f * Mathf.Sin(e * 9f + q)); if (s > 1.4f) { float g = s - 1.4f; p.z += 60f * g; } if (s > 1.78f) { float g = s - 1.78f; p += QbV(Mathf.Cos(a0) * 300f * g, Mathf.Sin(a0) * 220f * g, 130f * g); } return p; }; float fade = 1f - RoL(t, 2.3f, 2.65f); if (fade > 0f) QbFlies(120 + i, way, t, 1.2f * fade, 1f, 0f, tb); }
        if (blow > 0f) for (int b = 0; b < 3; b++) { int w = b; float an = a0 + (b - 1) * 1.1f + i * 0.7f; Func<float, Vector3> way = s => { float e = s - QbCellBlow(q); return Qb(c.X + Mathf.Cos(an) * 190f * e, c.Y + Mathf.Sin(an) * 150f * e, 10f + 190f * RoOut(e, 0f, 0.7f) * (0.55f + 0.2f * w) + 16f * Mathf.Sin(e * 15f + w + q)); }; float fade = 1f - RoL(blow, 0.5f, 0.85f); if (fade > 0f) QbFlies(130 + i * 3 + b, way, t, fade, 1f, 0f, QbCellBlow(i)); }
        QbSting(Qb(c.X, c.Y, 24f), QbV(0f, 0f, 1f), t - clicks[i] - 0.06f, 60 + i, 1.1f);
        if (blow >= 0f && i < 6) { QbCrown(c, 40f, blow, 30 + i, 1.3f); QbSpout(620 + i, c, 15f, 74f * QbUp(blow, 0.07f, 0.06f, 0.26f), i); if (blow < 0.12f) EfPuff(qbHome + c, 16f, 36f * (1f - blow / 0.12f), QbLight.WithAlpha(0.9f)); }
      }
      // the light run round the walls once it's whole
      if (t > 1.28f && t < 1.78f) { float on = RoL(t, 1.28f, 1.4f); EfBegin(qbHome + QbC); EfDown(); for (int i = 0; i < 3; i++) { float u = MathX.Fmod(t * 3.4f + i / 3f, 1f); HexOutline(qbHome + QbC, 84f + 44f * (1f - u), 1f + 4f * u, QbLight.Mix(QbHoney, 1f - u).WithAlpha(0.85f * on * u)); } EfUp(); EfEnd(); }
      QbBlast(3, QbC, 112f, t - 1.78f, 1.45f, 124f);
    }

    // ---- Fire: Airlift
    static readonly float[] QbLiftClicks = { 0.18f, 0.36f, 0.54f, 0.72f }; static float QbGrip(int i) => QbLiftClicks[i] + 0.15f; static readonly V2 QbDrop = new V2(258f, 2f);
    /// The one they've got hold of: hauled up, swung over, let go.
    static Vector3 QbHung(float t) {
      V2 s = QbFoes["lift"][0]; float up = RoS(t, 0.94f, 1.3f), over = RoS(t, 1.18f, 1.72f), swing = RoS(t, 1.24f, 1.68f); float x = Mathf.Lerp(s.X, QbDrop.X, over), fall = Mathf.Pow(RoL(t, 1.82f, 1.92f), 1.7f); return new Vector3(x - 14f * Mathf.Sin(MathX.Pi * swing), Mathf.Lerp(s.Y, QbDrop.Y, over) - 16f * Mathf.Sin(MathX.Pi * swing), (60f * up + 18f * RoS(t, 1.66f, 1.82f) + 3f * Mathf.Sin(t * 15f) * up) * (1f - fall)); }
    /// Carrier i of 8 over it, on its line.
    static Vector3 QbCarrier(int i, float t) { Vector3 h = QbHung(Mathf.Min(t, 1.82f)), lead = QbHung(Mathf.Min(t + 0.07f, 1.82f)); float a = i * MathX.Tau / 8f + 0.35f + 0.5f * Mathf.Sin(t * 2f), r = 33f + 7f * (i % 2); return Qb(lead.x + Mathf.Cos(a) * r, lead.y + Mathf.Sin(a) * r * 0.9f, h.z + 62f + 8f * (i % 3) + 3f * Mathf.Sin(t * 13f + i * 2f)); }
    void QbAir(float t) {
      V2 s = QbFoes["lift"][0], cur = V2.Lerp(s, QbDrop, RoS(t, 1.06f, 1.5f)); QbCursor(cur, 0.18f, 0.36f, 0.54f, 0.72f, 1.8f); Vector3 h = QbHung(t); QbMark(QbDrop, 86f, RoL(t, 1.3f, 1.5f) * (1f - RoL(t, 1.86f, 1.92f))); if (t > 0.94f && t < 1.92f) QbShade(Qb(h.x, h.y, h.z), 24f);
      for (int i = 0; i < 8; i++) {
        int c = i / 2, q = i; float t0 = QbLiftClicks[c] + 0.02f * (i % 2), g = QbGrip(c), a0 = i * MathX.Tau / 8f + 0.35f; V2 hatch = s + V2.FromAngle(a0 + 0.5f) * 44f; QbHatch(80 + i, hatch, 30f, t - t0); if (t < t0 + 0.05f) continue; int prey = 1 + i % 3; float sting = 2.3f + 0.05f * prey + 0.03f * (i / 3);
        // in to its sleeve, then up over it with the line in its feet; after the drop, down on the rest
        Func<float, Vector3> way = k => { Vector3 grip = Qb(s.X + Mathf.Cos(a0) * 15f, s.Y + Mathf.Sin(a0) * 15f, 26f), from = Qb(hatch.X, hatch.Y, 34f + 10f * RoOut(k, t0, t0 + 0.08f)); Vector3 p = Vector3.Lerp(from, grip, Mathf.Pow(RoL(k, t0 + 0.07f, g), 1.5f)); p = Vector3.Lerp(p, QbCarrier(q, k), RoS(k, g + 0.04f, g + 0.24f));
          if (k > 1.82f) { bool fl, st; Vector3 e = QbFoe(prey, sting, out fl, out st), up = p + QbV((e.x + qbHome.X - p.x) * 0.3f, (e.y + qbHome.Y - p.y) * 0.3f, 22f); Vector3 to = Qb(e.x, e.y, 20f); float u = RoL(k, 1.82f, sting); p = Vector3.Lerp(Vector3.Lerp(p, up, RoOut(k, 1.82f, 2.05f)), to, Mathf.Pow(u, 3f)); if (k > sting) p = to + QbV(0f, 0f, 140f * (k - sting)) + QbV(Mathf.Cos(a0), Mathf.Sin(a0), 0f) * (120f * (k - sting)); } return p; };
        float fade = 1f - RoL(t, 2.65f, 2.95f); if (fade <= 0f) continue; QbFlies(200 + i, way, t, 1.3f * fade, t > g && t < 1.82f ? 0.3f : 1f, 0f, t0); QbSting(Qb(s.X + Mathf.Cos(a0) * 12f, s.Y + Mathf.Sin(a0) * 12f, 24f), QbV(-Mathf.Cos(a0), -Mathf.Sin(a0), 0f), t - g - 0.01f * (i % 2), 80 + i, 0.9f);
        if (t > g && t < 1.86f) { Vector3 b = way(t) - QbV(0f, 0f, 3f), e = Qb(h.x + Mathf.Cos(a0) * 11f, h.y + Mathf.Sin(a0) * 9f, (t < 0.94f ? 0f : h.z) + 25f); if (t < 1.82f) { QbRope(e, b, 2.4f, -3f * (1f - RoL(t, 0.9f, 1f)), RoL(t, g, g + 0.05f), i); EfBall(RoXY(e), e.z, 4.4f, QbHoney, 9); } }
        if (t >= 1.82f && t < 2.0f) { Vector3 b = way(t); float u = RoL(t, 1.82f, 2.0f); EfStick(b - QbV(0f, 0f, 3f), b - QbV(2f, 0f, 24f * (1f - u)), 2.2f, 4f * (1f - u), QbHoney, QbHoney); }
        if (t > sting) { bool fl, st; Vector3 e = QbFoe(prey, sting, out fl, out st); QbSting(Qb(e.x, e.y, 20f), QbV(0f, 0f, -1f), t - sting, 90 + i, 0.95f); }
      }
      if (t > 1.82f && t < 1.92f) for (int i = 0; i < 9; i++) { float a = i * 2.4f; Vector3 p = Qb(h.x + Mathf.Cos(a) * 14f, h.y + Mathf.Sin(a) * 12f, h.z + 30f); EfStick(p, p + QbV(0f, 0f, 56f), 4f, 0.4f, QbLight.WithAlpha(0.8f), QbGold.WithAlpha(0f)); }
      QbBlast(4, QbDrop, 96f, t - 1.92f, 1.2f, 0f);
    }

    // ---- your honey: what every look with it starts with, the spray landing
    static readonly V2 QbGildPool = new V2(150f, -2f);
    void QbRain(V2 c, float R) {
      for (int i = 0; i < 46; i++) { float t0 = 0.06f + 0.011f * i, t1 = t0 + 0.24f; if (qbT < t0 || qbT > t1 + 0.35f) continue; V2 e = c + V2.FromAngle(i * 2.39996f) * (R * 0.9f * Mathf.Sqrt(RoH(i + 3))); Vector3 a = Qb(34f, 3f, 27f), b = Qb(e.X, e.Y, 1f); Func<float, Vector3> way = u => Vector3.Lerp(a, b, u) + QbV(0f, 0f, (26f + 22f * RoH(i)) * 4f * u * (1f - u)); float k = RoL(qbT, t0, t1), fat = 4.6f + 3.6f * RoH(i + 9); if (k < 1f) { Vector3 p = way(k), q = way(Mathf.Max(0f, k - 0.13f)); EfStick(p, q, fat, 1.4f, QbHoney, QbAmber); EfBall(RoXY(p), p.z, fat * 0.55f, QbHoney, 9); EfStick(p + QbV(0f, 0f, fat * 0.2f), Vector3.Lerp(p, q, 0.5f) + QbV(0f, 0f, fat * 0.2f), fat * 0.25f, 0.4f, QbLight, QbLight); } else if (i % 2 == 0) QbSpray(b, 40f, 90f, qbT - t1, 3, 2000 + i * 5, V2.Zero, 0.6f); }
    }

    // ---- honey: Dipped in Gold
    static readonly float[] QbGildClicks = { 0.72f, 1.02f, 1.32f }; static float QbGildHit(int i) => QbGildClicks[i] + (i == 2 ? 0.38f : 0.36f);
    void QbGild(float t) {
      V2 cur = V2.Lerp(new V2(104f, -46f), new V2(104f, 46f), RoS(t, 0.78f, 0.98f)); cur = V2.Lerp(cur, new V2(92f, 0f), RoS(t, 1.08f, 1.28f)); if (t > 0.5f) QbCursor(cur, QbGildClicks);
      for (int b = 0; b < 3; b++) for (int w = 0; w < (b == 2 ? 3 : 2); w++) {
        int id = b * 3 + w; float t0 = QbGildClicks[b] + 0.02f * w, off = b == 2 ? (w - 1) * 17f : (w - 0.5f) * 20f, dip = t0 + 0.21f, on = QbGildHit(b) + 0.012f * w; V2 h = b == 0 ? new V2(104f, -46f) : b == 1 ? new V2(104f, 46f) : new V2(92f, 0f), f = QbFoes["gild"][b], d = (QbGildPool - h).Normalized(), sd = d.Orthogonal(); V2 hh = h + sd * off, mid = QbGildPool + sd * (off * 0.7f) + new V2(12f, 0f); QbHatch(150 + id, hh, 30f, t - t0);
        if (t < t0 + 0.05f) continue; Func<float, Vector3> way = s => { Vector3 p = QbWay(s, t0, hh.X, hh.Y, 32f, t0 + 0.09f, hh.X - 5f, hh.Y, 46f, dip, mid.X, mid.Y, 5f, dip + 0.07f, (mid.X + f.X) * 0.5f, (mid.Y + f.Y) * 0.5f + off * 0.5f, 30f, on, f.X, f.Y, 20f); return p; }; float wet = RoL(t, dip - 0.01f, dip + 0.02f);
        if (t < on) QbFlies(160 + id, way, t, 1.15f + 0.35f * wet, 1f, wet, t0); Vector3 at = Qb(mid.X, mid.Y, 2f); float age = t - dip; if (age > 0f) { QbCrown(mid, 24f, age, 40 + id, 1.2f); QbSpray(at, 40f, 130f, age, 9, 2600 + id * 12, new V2(f.X - mid.X, f.Y - mid.Y) * 0.9f, 0.85f); }
        if (t > dip && t < on) { Vector3 p = way(t); EfPuff(RoXY(p), p.z, 15f, QbGold.WithAlpha(0.5f)); }
        QbSting(Qb(f.X, f.Y, 20f), QbV(1f, b == 0 ? -0.3f : 0.3f, 0f), t - on, 110 + id, 1.5f);
      }
      for (int b = 0; b < 3; b++) { V2 f = QbFoes["gild"][b]; QbBlast(10 + b, f, b == 2 ? 72f : 54f, t - QbGildHit(b), b == 2 ? 1.4f : 1.2f, b == 2 ? 80f : 50f); }
    }

    // ---- honey: Sealed in Wax
    static readonly float[] QbWaxClicks = { 0.7f, 0.94f, 1.18f, 1.34f, 1.8f }; static float QbWaxHit(int i) => QbWaxClicks[i] + (i == 4 ? 0.16f : 0.18f);
    void QbSeal(float t) {
      V2 f = QbFoes["wax"][0]; if (t > 0.5f) QbCursor(f, QbWaxClicks); const int rows = 5, n = 9; bool whole = t < 1.96f; bool fl, st; Vector3 foe = QbFoe(0, Mathf.Min(t, 1.959f), out fl, out st); float seal = RoL(t, 1.52f, 1.6f);
      for (int b = 0; b < 5; b++) for (int w = 0; w < (b == 4 ? 1 : 2); w++) {
        int id = b * 2 + w; float t0 = QbWaxClicks[b] + 0.018f * w, on = QbWaxHit(b) + 0.018f * w, a = b == 4 ? MathX.Pi : 2.2f + b * 1.9f + w * 2.6f; V2 h = f + V2.FromAngle(a) * (b == 4 ? 70f : 56f); float hz = b == 4 ? 74f : 42f; QbHatch(230 + id, h, hz, t - t0, b == 4 ? 17f : 11f); if (t < t0 + 0.05f) continue; Vector3 o = Qb(h.X, h.Y, hz), e = Qb(f.X + Mathf.Cos(a) * 14f, f.Y + Mathf.Sin(a) * 14f, 12f + 6f * b);
        Func<float, Vector3> way = s => { Vector3 p = Vector3.Lerp(o + (o - e).normalized * (9f * Mathf.Sin(MathX.Pi * RoL(s, t0, t0 + 0.12f))), e, Mathf.Pow(RoL(s, t0 + 0.09f, on), 1.6f)); if (s > on) { float g = s - on; p = e + QbV(Mathf.Cos(a + 1.2f) * 130f, Mathf.Sin(a + 1.2f) * 110f, 150f) * g; } return p; }; float fade = 1f - RoL(t, on + 0.3f, on + 0.5f); if (fade > 0f) QbFlies(240 + id, way, t, (b == 4 ? 2.1f : 1.25f) * fade, 1f, b == 4 ? 0.7f : 0f, t0); QbSting(e, e * -1f + Qb(f.X, f.Y, 20f), t - on, 130 + id, b == 4 ? 2.2f : 1.1f);
      }
      // the wax: cells climbing it, a ring a sting, then lids; it flares as it shuts, and it's all thrown out as it breaks
      float R = 21f; for (int r = 0; r < rows; r++) for (int i = 0; i < n; i++) {
        float t0 = QbWaxHit(Mathf.Min(r, 3)) + 0.02f * ((i * 4) % n) * 0.6f + (r == 4 ? 0.06f : 0f), on = RoOut(t, t0, t0 + 0.09f); if (on <= 0f) continue; float a = (i + 0.5f * (r % 2)) * MathX.Tau / n, fat = R * (r == 0 ? 1.08f : r == 3 ? 0.86f : r == 4 ? 0.48f : 1f), z = 6f + 11f * r - (r == 4 ? 1.5f : 0f); Vector3 w = QbV(Mathf.Cos(a), Mathf.Sin(a), 0f), nrm = (w * (r == 4 ? 0.5f : 1f) + QbV(0f, 0f, r == 3 ? 0.35f : r == 4 ? 1f : 0f)).normalized, side = QbV(-Mathf.Sin(a), Mathf.Cos(a), 0f), up = Vector3.Cross(nrm, side); Vector3 at = Qb(foe.x, foe.y, 0f) + w * fat + QbV(0f, 0f, z); float turn = 0f, big = 1f, al = 1f;
        if (!whole) { float g = t - 1.96f, v = 190f + 190f * RoH(r * n + i); at += w * (v * RoOut(g, 0f, 0.6f) * 0.45f) + QbV(20f * g, 0f, (90f + 150f * RoH(i + r * 3)) * g - 420f * g * g); turn = g * (8f + 9f * RoH(i * 3 + r)); if (at.z < 2f) { at.z = 2f; turn = 1.57f; } al = 1f - RoL(g, 0.5f, 0.75f); if (al <= 0f) continue; big = 1f; }
        float glow = Mathf.Clamp01(Mathf.Exp(-(t - t0) * 9f) + seal * (1f - RoL(t, 1.6f, 1.78f)) + (whole ? RoL(t, 1.9f, 1.96f) : 0.4f)); Vector3 nn = nrm * Mathf.Cos(turn) + up * Mathf.Sin(turn), uu = up * Mathf.Cos(turn) - nrm * Mathf.Sin(turn); int q = r * n + i; float s = 8.6f * on * big; if (at.z < 1f) at.z = 1f;
        QbModel(300 + q, at, 20f, () => { msGloss = 0.9f; int k = 0; Rgba col = QbWax.Mix(QbHoney, 0.35f + 0.25f * RoH(q)).Mix(QbLight, glow * 0.75f); MsRing(ref k, 6, nn * -1.4f, side, uu, s, -nn, 0.3f); MsRing(ref k, 6, nn * 1.2f, side, uu, s * 0.98f, nn, 0.3f); MsRing(ref k, 6, nn * 2f, side, uu, s * 0.72f, nn, 0.8f); MsRing(ref k, 6, nn * 0.9f, side, uu, s * 0.62f, nn, 0.9f); MsRing(ref k, 6, nn * 0.9f, side, uu, 0.01f, nn, 1f); MsSkin(k, 6, col, Vector3.zero, true, true); }, 1f, al);
      }
      if (t > 1.52f && whole) { float k = RoL(t, 1.52f, 1.8f); if (k < 1f) { RoHoop(Qb(foe.x, foe.y, 6f + 50f * k), 30f, 0f, 0f, 4f * (1f - k), QbLight.WithAlpha(1f - k), 30); EfPuff(qbHome + f, 28f, 46f * (1f - k), QbLight.WithAlpha(0.5f * (1f - k))); } }
      for (int k = 1; k < 4; k++) { V2 s = QbFoes["wax"][k]; QbSting(Qb(s.X, s.Y, 20f), QbV(s.X - f.X, s.Y - f.Y, 0f), t - 1.98f - 0.0006f * (s - f).Length, 150 + k, 1.2f); } QbBlast(20, f, 100f, t - 1.96f, 1.25f, 70f);
    }

    // ---- honey: Boil Over
    static float QbBoilHit(int k) => 1.84f + 0.03f * k;
    void QbBoil(float t) {
      V2 c = QbPool; if (t > 0.5f) QbCursor(c, 0.9f, 1.72f); QbSpray(Qb(c.X, c.Y, 4f), 90f, 120f, t - 0.9f, 20, 3200, V2.Zero, 0.9f); float heave = RoS(t, 0.9f, 1.1f) * (1f - RoL(t, 1.1f, 1.16f)), R = 76f;
      // the whole pool lifts under its skin, bubbles swelling out of it
      if (t > 0.88f && t < 1.16f) { QbModel(400, Qb(c.X, c.Y, 0f), 260f, () => { msGloss = 1f; for (int i = 0; i < 44; i++) { float a = i * 2.39996f, far = Mathf.Sqrt((i + 0.5f) / 44f), r = R * 0.94f * far, g = (0.72f + 0.34f * Mathf.Sin(t * (20f + 9f * RoH(i)) + i * 1.9f)) * (0.35f + 0.65f * heave), b = (10f + 9f * RoH(i + 4)) * g * (1.25f - 0.45f * far), z = 20f * heave * Mathf.Sqrt(Mathf.Max(0f, 1f - far * far * 0.9f)) - b * 0.25f; m3Bias = 0.5f; QbEgg(QbV(Mathf.Cos(a) * r, Mathf.Sin(a) * r * 0.86f, z), b, QbAmber.Mix(QbHoney, 0.35f + 0.6f * RoH(i + 9)).Mix(QbLight, 0.25f * heave * RoH(i + 2)), 0.92f); } m3Bias = 0f; });
        for (int i = 0; i < 12; i++) { float u = MathX.Fmod(t * 7f + RoH(i), 1f), a = i * 2.4f + (int)(t * 7f + RoH(i)), r = R * 0.8f * RoH(i + 7); Vector3 p = Qb(c.X + Mathf.Cos(a) * r, c.Y + Mathf.Sin(a) * r * 0.86f, 16f * heave + 10f + 22f * u); if (u > 0.6f) RoHoop(p, 5f + 9f * (u - 0.6f) * 2.5f, 0f, 0f, 2.4f * (1f - u), QbLight.WithAlpha(1f - u), 14); } }
      QbBlast(30, c, 100f, t - 1.1f, 1.7f, 0f); for (int i = 0; i < 6; i++) { V2 o = c + V2.FromAngle(i * 1.047f + 0.3f) * 50f; QbSpout(640 + i, o, 13f, (58f + 22f * RoH(i)) * QbUp(t - 1.1f - 0.018f * i, 0.09f, 0.14f, 0.3f), i + 3); }
      // twelve of them come up with it, in a ring, each with a line on whoever it threw; then down, all at once
      for (int i = 0; i < 12; i++) {
        int k = i % 4, q = i; float t0 = 1.11f + 0.012f * i, on = QbBoilHit(k) + 0.012f * (i / 4), a0 = i * MathX.Tau / 12f; if (t < t0) continue; V2 f0 = QbFoes["boil"][k]; Func<float, Vector3> way = s => { float e = s - t0, a = a0 + 5.4f * e, r = Mathf.Lerp(34f, 74f, RoOut(e, 0f, 0.3f)); Vector3 p = Qb(c.X + Mathf.Cos(a) * r, c.Y + Mathf.Sin(a) * r * 0.86f, 4f + 112f * RoOut(e, 0f, 0.42f) + 5f * Mathf.Sin(s * 11f + q)); Vector3 to = Qb(f0.X, f0.Y, 78f); float u = Mathf.Pow(RoL(s, 1.64f, on), 2.2f); p = Vector3.Lerp(p, to, u); if (s > on) { float g = s - on; p = to + QbV(Mathf.Cos(a0) * 190f * g, Mathf.Sin(a0) * 150f * g, -260f * g * (1f - Mathf.Min(1f, g * 1.6f)) + 40f * g); p.z = Mathf.Max(10f, p.z); } return p; };
        float fade = 1f - RoL(t, 2.35f, 2.7f); if (fade > 0f) QbFlies(420 + i, way, t, 1.25f * fade, 1f, 0.8f * (1f - RoL(t, 1.5f, 1.8f)) + 0.2f, t0); QbSting(Qb(f0.X, f0.Y, 78f), QbV(0f, 0f, -1f), t - on, 170 + i, 1.2f);
      }
      for (int k = 0; k < 4; k++) { float age = t - QbBoilHit(k) - 0.1f; if (age > 0f) { V2 s = QbFoes["boil"][k]; QbCrown(s, 46f, age, 60 + k, 1f); QbCracks(s, 34f, age); } bool fl, st; Vector3 f = QbFoe(k, t, out fl, out st); if (t > 1.1f && t < QbBoilHit(k)) { QbShade(Qb(f.x, f.y, f.z), 17f); for (int i = 0; i < 4; i++) { float u = MathX.Fmod(t * 2.6f + RoH(i + k * 5), 1f); Vector3 p = Qb(f.x + 11f * Mathf.Cos(i * 1.7f + k), f.y + 8f * Mathf.Sin(i * 1.7f + k), Mathf.Max(1f, f.z + 8f - 74f * u * u)); EfStick(p, p + QbV(0f, 0f, 6f + 14f * u), 4f, 0.8f, QbHoney, QbAmber); } } }
    }

    /// WorldRenderer.cs, before DrawHelis.
    void DrawBeeMock(float t0) {
      if (qbLook == null) return; float t = qbT; QbStains.Clear(); if (QbWithHoney) QbRain(qbLook == "gild" ? QbGildPool : QbPool, qbLook == "boil" ? 78f : 62f);
      switch (qbLook) { case "squad": QbSquad(t); break; case "giant": QbGiant(t); break; case "comb": QbComb(t); break; case "lift": QbAir(t); break; case "gild": QbGild(t); break; case "wax": QbSeal(t); break; case "boil": QbBoil(t); break; } QbFloor();
    }
    /// LaunchLook.cs, LiftOf: how high an enemy is held here.
    static readonly Dictionary<int, float> qbLifts = new Dictionary<int, float>(); public static void QbLiftSet(int id, float z) => qbLifts[id] = z;
    static bool QbLift(Enemy e, out float z) { z = 0f; return qbLook != null && qbLifts.TryGetValue(e.Id, out z); }
  }
}
static partial class Shot {
  static bool BeeClip(string name, Action frame) {
    var env = Environment.GetEnvironmentVariable("BEEMOCK"); if (env == null) return false;
    var q = env.Split(','); string look = q[0]; int every = q.Length > 1 ? int.Parse(q[1]) : 1, n = 0; var inv = System.Globalization.CultureInfo.InvariantCulture; const BindingFlags inst = BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance; var g = host.Game; g.Bot = false; NetPeer.PeerTimeout = 1e9;
    g.Enemies.Clear(); g.Bullets.Clear(); g.Zones.Clear(); g.Orbs.Clear(); g.Coins.Clear(); g.Loots.Clear(); g.Patches.Clear(); g.Props.Clear(); g.Minions.Clear(); g.Effects.Clear(); g.RoomsUp = false; g.Layout = LayoutId.Open; g.LayoutAge = 5f; bool today = look == "today";
    V2 home = new V2(640f, 460f); foreach (var p in g.Players.Values) { p.Stats = new Stats(); p.AegisT = 0f; foreach (var sl in p.Slots) sl.Id = AbilityId.None; if (p != me) p.Pos = p.Disp = new V2(150f, 820f); }
    me.Kit = Kit.Summoner; me.Role = Role.Dps; me.Def = Defs.Get(Role.Dps); me.Weapon = Defs.WeaponOf(WeaponId.HoneybeeStaff); me.MaxHp = me.Hp = me.Def.Hp; me.Pos = me.Disp = home; me.Aim = 0f; me.HoneyFill = Game.HoneyMax;
    if (!today) ArenaApp.qbLook = look; ArenaApp.qbHome = home;
    var spots = !today ? ArenaApp.QbFoes[look] : new[] { new V2(142f, -30f), new V2(176f, 18f), new V2(214f, -24f) }; var foes = new List<Enemy>();
    foreach (var s in spots) { var e = (Enemy)typeof(Game).GetMethod("SpawnEnemyAt", inst).Invoke(g, new object[] { EnemyType.Grunt, home + s, 0f, 0, false }); e.SpawnT = 0f; e.Spawning = false; e.Pos = e.Disp = home + s; e.Ang = MathX.Pi; e.Hp = e.MaxHp = 1e6f; foes.Add(e); }
    var set = new Action<string, object>((k, v) => typeof(ArenaApp).GetField(k, f2).SetValue(app, v)); V2 cam = home + (today ? new V2(118f, -18f) : ArenaApp.QbLookAt[look]); Input.mousePosition = new Vector3(-400f, 360f, 0f); float zoom = float.Parse(Environment.GetEnvironmentVariable("BEEZOOM") ?? (today ? "2.8" : look == "gild" ? "2.5" : look == "lift" ? "2.45" : look == "giant" ? "2.5" : look == "squad" ? "2.55" : look == "boil" ? "2.6" : "2.7"), inv);
    var stops = today ? new float[0] : ArenaApp.QbStops; Func<float, float> script = real => { float t = real; for (int i = 0; i < stops.Length; i += 2) if (t > stops[i]) t = Mathf.Max(stops[i], t - stops[i + 1]); return t; }; float len = today ? 3.6f : ArenaApp.QbEnd; for (int i = 1; i < stops.Length; i += 2) len += stops[i]; var steps = new List<string>(); float was = 0f;
    var rattle = typeof(ArenaApp).GetMethod("Rattle", f2); int rattled = 0; string only = Environment.GetEnvironmentVariable("BEEAT"); var want = only == null ? null : only.Split(',').Select(x => float.Parse(x, inv)).ToList(); int asked = 0;
    for (int i = -60; i < len * 60f; i++) {
      float real = Mathf.Max(0f, i / 60f), t = script(real), dt = i <= 0 ? 1f / 60f : Mathf.Max(0f, t - was); was = t; g.State = MatchState.Fighting; me.InvulnT = 0f; me.Flash = 0f; me.Hp = me.MaxHp;
      if (today || i < -4) {
        bool fire = i >= 0 && t < 1.9f && MathX.Fmod(t, 0.4f) < 0.05f, spray = i >= 0 && t > 2.2f && t < 3.2f; V2 aim = home + spots[((int)(t / 0.4f)) % 3] * 0.94f; if (!today) aim = home + new V2(190f, 0f); if (spray) aim = home + new V2(170f, 30f * Mathf.Sin((t - 2.2f) * 6f));
        foreach (var e in foes) { e.Hp = e.MaxHp; e.FireT = 99f; e.Pos = e.Disp = home + spots[foes.IndexOf(e)]; } me.Pos = me.Disp = home;
        if (spray && !me.HoneyOn) typeof(Game).GetMethod("HostHoney", inst).Invoke(g, new object[] { me, true }); if (!spray && me.HoneyOn) typeof(Game).GetMethod("HostHoney", inst).Invoke(g, new object[] { me, false });
        host.Poll(); g.FixedStep(1f / 60f, new PlayerInput { Fire = fire, AimAt = aim }); g.Update(1f / 60f); foreach (var e in foes) { e.Pos = e.Disp = home + spots[foes.IndexOf(e)]; e.Ang = MathX.Pi; } foreach (var id in g.Enemies.Keys.ToList()) if (!foes.Contains(g.Enemies[id])) g.Enemies.Remove(id); foreach (var id in g.Bullets.Keys.ToList()) if (g.Bullets[id].Kind != Defs.HoneyGlob) g.Bullets.Remove(id); me.Pos = me.Disp = home; me.InvulnT = 0f;
      } else {
        ArenaApp.qbT = t; g.Effects.Clear(); me.Pos = me.Disp = home; me.Aim = 0f; me.AimAt = me.Pos + new V2(190f, 0f); me.HoneyOn = ArenaApp.QbSprays(t); me.HoneyFill = Game.HoneyMax;
        g.Zones.Clear(); int zn = 0; foreach (var z in ArenaApp.QbPools(t)) { zn++; int id = 9100 + (int)(z[0] * 7f); while (g.Zones.ContainsKey(id)) id++; g.Zones[id] = new Zone { Id = id, Owner = me.Id, Kind = ZoneKind.HoneyPuddle, Pos = home + new V2(z[0], z[1]), Radius = z[2], Duration = z[4], T = z[4] - z[3] }; }
        for (int k = 0; k < foes.Count; k++) { var e = foes[k]; bool fl, st; Vector3 at = ArenaApp.QbFoe(k, t, out fl, out st); ArenaApp.QbLiftSet(e.Id, at.z);
          e.Pos = e.Disp = home + new V2(at.x, at.y); e.Ang = MathX.Pi; e.StunT = st ? 0.3f : 0f; e.FireT = 99f; e.AirFrom = 0f; e.AirMax = 0.96f; e.AirT = at.z <= 0.3f ? 0f : 0.96f * (1f - Mathf.Asin(Mathf.Clamp01(at.z / 60.8f)) / MathX.Pi); e.Flash = fl ? 0.1f : 0f; }
      }
      Time.time += dt; Time.unscaledTime += dt; Time.deltaTime = Time.unscaledDeltaTime = dt; Time.frameCount++;
      Time.unscaledTime += 1f / 60f - dt; Time.unscaledDeltaTime = 1f / 60f;  // (the shake is ClipFeel.cs's and runs on while the picture holds)
      if (!today) typeof(ArenaApp).GetMethod("ClearAirTrails", f2).Invoke(app, null);  // (they move by a script here: the streaks would lie on the floor)
      if (!today) { var sh = ArenaApp.QbShakes; for (int k = 0; k < sh.Length; k += 2) if (t >= sh[k] && rattled < k + 1) { rattled = k + 1; rattle.Invoke(app, new object[] { sh[k + 1], 0.22f }); } }
      set("camZoom", zoom); set("camFocus", Environment.GetEnvironmentVariable("BEEBODY") == "1" ? home + new V2(20f, -16f) : cam); set("tdLean", V2.Zero); set("aimLine", false); set("trauma", 0f);
      bool take = i >= 0 && (want != null ? asked < want.Count && t >= want[asked] - 0.001f : i % every == 0); if (take && want != null) asked++;
      if (take) { GpuRecord(name + "-" + n++.ToString("000"), true, frame); steps.Add(Environment.GetEnvironmentVariable("BEELABEL") == "1" ? t.ToString("0.00", inv) : ""); } else { Graphics.Card = (m, x, y, z) => { }; frame(); Graphics.Card = null; }
      GL.Tris.Clear(); GUI.Log.Clear();
    }
    File.WriteAllLines(name + ".steps", steps); Console.Error.WriteLine("{0} frames", n); Environment.Exit(0); return true;
  }
}
