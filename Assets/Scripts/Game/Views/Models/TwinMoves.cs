using System.Collections.Generic;
using UnityEngine;

namespace Arena
{
    /// MOCKUP (preview only, Docs/TwinBlades3D.md): moves for the Twin Blades in the 3D view, for the owner to build a new chain from. Each is a line of
    /// poses in time like the Katana's (KatanaMoves.cs), with a sabre in each hand; Tools/Preview/ShotTwin.cs sets `tmMove` and lands the hits.
    /// Nothing in the game sets it, so the Twin Blades play as they did.
    public partial class ArenaApp
    {
        internal static int tmMove = -1;      // the move shown (TmMoves; 0 the guard), -1: off
        internal static float tmAt = -99f;    // when it began (juiceClock)
        internal static float TmSpin = 1f;    // Twin Fang's spin against today's
        const float TmLong = 50f;             // the sabre, from the hand
        const float TmLife = 0.2f;            // how long its light lasts

        const string TmGuard = "|R 0 8 6|L 0 -9 -7";
        /// The guard, then the moves (names and numbers: Tools/Preview/ShotTwin.cs).
        static readonly string[] TmMoves =
        {
            "h 0 15 13 23|b 0 8 28|l 0 9 -14 21|B 0 -34 34|c 0 3.5|n 0 14|w 0 -12|R 0 8 6|L 0 -9 -7",
            // 1 Cross Draw: both out of a cross at the hips, one rising, one falling
            "h 0 15 13 23,.06 9 -11 17,.095 24 2 24,.13 10 21 35,.24 8 21 36,.38 15 13 23|b 0 8 28,.06 -140 -22,.095 0 2,.13 118 34,.24 124 38,.38 8 28|l 0 9 -14 21,.06 7 11 33,.095 23 -2 27,.13 9 -21 16,.24 7 -21 15,.38 9 -14 21"
                + "|B 0 -34 34,.06 140 34,.095 0 4,.13 -118 -22,.24 -124 -24,.38 -34 34|c 0 3.5,.06 7,.12 5,.38 3.5|n 0 14,.06 30,.12 12,.24 10,.38 14|w 0 -12,.06 -4,.12 6,.38 -12|R 0 8 6,.06 14 6,.24 14 6,.38 8 6|L 0 -9 -7,.06 -12 -8,.24 -12 -8,.38 -9 -7"
                + "|e .06 0,.075 1,.13 1,.16 0|E .06 0,.075 1,.13 1,.16 0",
            // 2 Rise and Fall: the left from the floor up through them, the right down after it
            "l 0 15 -13 23,.055 7 -18 14,.09 24 -5 25,.125 14 6 43,.3 6 -10 40,.5 15 -13 23|B 0 -8 28,.055 -125 -38,.09 -14 6,.125 58 62,.3 20 78,.5 -8 28|h 0 9 14 21,.125 2 16 40,.2 0 13 47,.24 23 4 28,.275 13 -10 14,.38 12 -11 14,.5 9 14 21"
                + "|b 0 34 34,.125 110 60,.2 140 74,.24 10 12,.275 -62 -34,.38 -66 -36,.5 34 34|u .05 0,.12 5,.2 4,.27 0|c 0 3.5,.055 8.5,.12 0,.2 0,.275 8,.38 7,.5 3.5|n 0 14,.055 32,.12 -8,.2 -12,.275 34,.38 30,.5 14|w 0 12,.055 -34,.125 26,.2 34,.275 -30,.38 -30,.5 12|L 0 8 -6,.12 10 -6,.27 6 -7,.5 8 -6|R 0 -9 7,.12 -10 7,.2 2 7 4,.27 14 7,.38 14 7,.5 -9 7|E .055 0,.07 1,.125 1,.155 0|e .2 0,.215 1,.275 1,.305 0",
            // 3 Low Reaper: down on one leg, once round at the ankles, both blades out the same side
            "h 0 15 13 23,.07 10 16 14,.12 13 20 11,.3 13 20 11,.42 15 13 20,.56 15 13 23|b 0 8 28,.07 100 -10,.12 62 -7,.3 62 -7,.42 40 10,.56 8 28|l 0 9 -14 21,.07 15 9 16,.12 20 7 13,.3 20 7 13,.42 12 -8 18,.56 9 -14 21"
                + "|B 0 -34 34,.07 74 -8,.12 34 -6,.3 34 -6,.42 -10 14,.56 -34 34|y .06 0,.09 24,.29 -330,.34 -360|c 0 3.5,.08 10.5,.32 10.5,.44 8,.56 3.5|n 0 14,.08 34,.32 32,.56 14|w 0 -12,.08 20,.14 -14,.32 -14,.56 -12"
                + "|R 0 8 6,.1 3 5,.32 3 5,.56 8 6|L 0 -9 -7,.1 -4 -21 1,.32 -4 -21 1,.46 -9 -10,.56 -9 -7|e .09 0,.11 1,.3 1,.34 0|E .09 0,.11 1,.3 1,.34 0",
            // 4 Needle Rush: both points straight through them, and open on the way out
            "h 0 15 13 23,.07 -4 13 24,.11 29 6 27,.2 29 6 27,.25 12 21 28,.34 10 21 27,.5 15 13 23|b 0 8 28,.07 4 2,.11 0 -1,.2 0 -1,.25 104 4,.34 112 6,.5 8 28|l 0 9 -14 21,.07 -4 -13 24,.11 29 -6 25,.2 29 -6 25,.25 12 -21 26,.34 10 -21 25,.5 9 -14 21"
                + "|B 0 -34 34,.07 -4 2,.11 0 -1,.2 0 -1,.25 -104 4,.34 -112 6,.5 -34 34|c 0 3.5,.07 8,.12 7,.26 7,.5 3.5|n 0 14,.07 24,.11 50,.2 50,.26 24,.34 20,.5 14|w 0 -12,.07 0,.34 0,.5 -12"
                + "|R 0 8 6,.07 2 6,.11 19 6,.34 17 6,.5 8 6|L 0 -9 -7,.11 -19 -7,.34 -16 -7,.5 -9 -7|e .07 0,.085 1,.25 1,.29 0|E .07 0,.085 1,.25 1,.29 0",
            // 5 Scissor: arms flung wide, then shut on them
            "h 0 15 13 23,.1 2 28 29,.14 18 18 27,.175 22 -5 25,.32 20 -6 24,.48 15 13 23|b 0 8 28,.1 116 14,.14 44 2,.175 -62 -4,.32 -66 -4,.48 8 28|l 0 9 -14 21,.1 2 -28 29,.14 18 -18 29,.175 21 5 29,.32 19 6 29,.48 9 -14 21"
                + "|B 0 -34 34,.1 -116 14,.14 -44 6,.175 62 4,.32 66 4,.48 -34 34|c 0 3.5,.1 1,.175 7,.32 6.5,.48 3.5|n 0 14,.1 -14,.175 32,.32 28,.48 14|w 0 -12,.1 0,.32 0,.48 -12|R 0 8 6,.1 6 7,.16 15 7,.32 15 7,.48 8 6|L 0 -9 -7,.16 -11 -8,.32 -11 -8,.48 -9 -7"
                + "|e .1 0,.115 1,.175 1,.21 0|E .1 0,.115 1,.175 1,.21 0",
            // 6 Butterfly: off the floor, tipped on its side, twice round
            "h 0 15 13 23,.08 8 18 20,.13 3 26 29,.42 3 26 29,.5 12 18 22,.64 15 13 23|b 0 8 28,.08 80 -8,.13 84 0,.42 84 0,.5 50 0,.64 8 28|l 0 9 -14 21,.08 12 4 22,.13 3 -26 29,.42 3 -26 29,.5 12 -18 20,.64 9 -14 21"
                + "|B 0 -34 34,.08 40 0,.13 -96 0,.42 -96 0,.5 -60 -10,.64 -34 34|y .07 0,.1 26,.24 -330,.42 -690,.48 -720|r .08 0,.17 34,.3 -30,.44 0|p .08 0,.16 18,.36 14,.46 0|u .08 0,.17 15,.3 17,.45 0"
                + "|c 0 3.5,.08 9.5,.16 0,.42 0,.48 9.5,.64 3.5|n 0 14,.08 28,.16 10,.42 10,.48 30,.64 14|w 0 -12,.12 0,.42 0,.64 -12|R 0 8 6,.13 4 9 3,.2 -4 14 8,.36 -4 14 8,.46 10 8,.64 8 6|L 0 -9 -7,.13 -8 -10 4,.2 -13 -9 11,.36 -13 -9 11,.46 -10 -8,.64 -9 -7"
                + "|e .1 0,.13 1,.42 1,.47 0|E .1 0,.13 1,.42 1,.47 0",
            // 7 Saw Wheel: a somersault over them behind both blades
            "h 0 15 13 23,.08 12 10 38,.13 22 9 32,.38 22 9 32,.46 22 8 17,.58 21 8 17,.72 15 13 23|b 0 8 28,.08 10 100,.13 0 20,.38 0 10,.46 6 -30,.58 6 -30,.72 8 28|l 0 9 -14 21,.08 12 -10 38,.13 22 -9 32,.38 22 -9 32,.46 22 -8 17,.58 21 -8 17,.72 9 -14 21"
                + "|B 0 -34 34,.08 -10 100,.13 0 20,.38 0 10,.46 -6 -30,.58 -6 -30,.72 -34 34|p .09 0,.14 30,.36 330,.42 360|u .08 0,.18 21,.3 23,.42 0|c 0 3.5,.08 9,.14 0,.38 0,.45 10,.58 9,.72 3.5|n 0 14,.08 10,.16 40,.36 40,.45 34,.58 30,.72 14|w 0 -12,.1 0,.58 0,.72 -12"
                + "|R 0 8 6,.1 8 6,.16 8 6 11,.34 8 6 11,.42 12 7,.58 12 7,.72 8 6|L 0 -9 -7,.1 -9 -7,.16 5 -6 10,.34 5 -6 10,.42 -9 -7,.72 -9 -7|e .1 0,.13 1,.42 1,.48 0|E .1 0,.13 1,.42 1,.48 0",
            // 8 Rising Spiral: up out of a crouch, twice round, the blades climbing
            "h 0 15 13 23,.09 8 18 12,.14 8 25 16,.28 6 24 33,.4 3 15 49,.5 3 15 49,.66 15 13 23|b 0 8 28,.09 110 -26,.14 84 -14,.28 84 8,.4 70 44,.5 60 60,.66 8 28|l 0 9 -14 21,.09 13 5 12,.14 8 -25 12,.28 6 -24 28,.4 3 -15 47,.5 3 -15 48,.66 9 -14 21"
                + "|B 0 -34 34,.09 70 -20,.14 -96 -18,.28 -96 0,.4 -80 40,.5 -70 60,.66 -34 34|y .08 0,.11 24,.42 -700,.47 -720|u .1 0,.22 12,.38 27,.46 24,.58 0|c 0 3.5,.09 11,.18 2,.5 0,.58 8,.66 3.5|n 0 14,.09 34,.2 4,.4 -8,.58 20,.66 14|w 0 -12,.12 0,.5 0,.66 -12"
                + "|R 0 8 6,.14 5 6,.24 3 4 -1,.5 3 5 -1,.58 8 6|L 0 -9 -7,.14 -5 -6,.24 -2 -4 3,.5 -3 -5 4,.58 -9 -7|e .1 0,.13 1,.42 1,.47 0|E .1 0,.13 1,.42 1,.47 0",
            // 9 Crescent Shear: a hop back into it, both over the shoulders, and down across each other
            "h 0 15 13 23,.12 -2 17 44,.2 -5 15 49,.245 22 6 32,.28 17 -11 15,.46 16 -11 15,.62 15 13 23|b 0 8 28,.12 130 60,.2 160 40,.245 8 14,.28 -74 -28,.46 -78 -28,.62 8 28|l 0 9 -14 21,.12 -2 -17 44,.2 -5 -15 49,.245 22 -6 34,.28 17 11 18,.46 16 11 18,.62 9 -14 21"
                + "|B 0 -34 34,.12 -130 60,.2 -160 40,.245 -8 16,.28 74 -24,.46 78 -24,.62 -34 34|u .06 0,.16 13,.21 13,.27 0|c 0 3.5,.06 7,.16 0,.28 11,.46 10,.62 3.5|n 0 14,.12 -20,.2 -30,.28 46,.46 40,.62 14|w 0 -12,.1 0,.46 0,.62 -12"
                + "|R 0 8 6,.16 6 7 6,.21 8 7 6,.27 17 7,.46 17 7,.62 8 6|L 0 -9 -7,.16 -10 -7 3,.27 -13 -8,.46 -13 -8,.62 -9 -7|e .2 0,.215 1,.28 1,.33 0|E .2 0,.215 1,.28 1,.33 0",
            // 10 Moonfall: high over them, turning over, both points down into the floor
            "h 0 15 13 23,.1 12 14 18,.2 8 10 50,.42 6 8 52,.5 19 6 24,.7 19 6 22,.9 15 13 23|b 0 8 28,.1 60 -20,.2 20 80,.42 0 96,.5 0 -72,.7 0 -72,.9 8 28|l 0 9 -14 21,.1 12 -14 18,.2 8 -10 50,.42 6 -8 52,.5 19 -6 24,.7 19 -6 22,.9 9 -14 21"
                + "|B 0 -34 34,.1 -60 -20,.2 -20 80,.42 0 96,.5 0 -72,.7 0 -72,.9 -34 34|p .13 0,.2 50,.36 350,.41 360|u .1 0,.22 34,.34 46,.42 44,.5 0|c 0 3.5,.1 11,.18 0,.44 0,.51 13,.7 12,.9 3.5|n 0 14,.1 30,.2 24,.42 -16,.5 44,.7 40,.9 14|w 0 -12,.15 0,.7 0,.9 -12"
                + "|R 0 8 6,.13 6 6,.2 6 6 10,.4 6 7 9,.5 11 9,.7 11 9,.9 8 6|L 0 -9 -7,.13 -6 -6,.2 4 -6 11,.4 -5 -7 10,.5 -10 -9,.7 -10 -9,.9 -9 -7|e .42 0,.44 1,.5 1,.56 0|E .42 0,.44 1,.5 1,.56 0",
            TmFlurry(),
            // 12 Tempest: three turns, faster, one blade high and one low, then flung open
            "h 0 15 13 23,.1 8 20 26,.16 5 24 36,.6 5 24 40,.7 8 24 28,.86 9 24 28,1.02 15 13 23|b 0 8 28,.1 120 20,.16 84 12,.6 84 16,.7 96 2,.86 100 2,1.02 8 28|l 0 9 -14 21,.1 14 6 18,.16 6 -24 17,.6 6 -24 15,.7 8 -24 28,.86 9 -24 28,1.02 9 -14 21"
                + "|B 0 -34 34,.1 60 -6,.16 -96 -10,.6 -96 -12,.7 -96 2,.86 -100 2,1.02 -34 34|y .08 0,.12 28,.3 -300,.48 -720,.64 -1040,.7 -1080|c 0 3.5,.1 8,.2 4,.6 3,.7 9,.86 8,1.02 3.5|n 0 14,.1 26,.2 4,.6 4,.7 26,.86 24,1.02 14|w 0 -12,.14 0,.86 0,1.02 -12"
                + "|R 0 8 6,.14 6 5,.3 5 4 2,.6 5 4 2,.7 14 8,.86 14 8,1.02 8 6|L 0 -9 -7,.14 -6 -5,.3 -5 -4 1,.6 -5 -4 1,.7 -13 -9,.86 -13 -9,1.02 -9 -7|e .12 0,.15 .7,.4 .8,.66 1,.73 0|E .12 0,.15 .7,.4 .8,.66 1,.73 0",
        };

        /// 11 Thousand Cuts: eight, right and left by turns, high and low, then both across.
        static string TmFlurry()
        {
            string h = "h 0 15 13 23", b = "|b 0 8 28", l = "|l 0 9 -14 21", B = "|B 0 -34 34", w = "|w 0 -12", e = "|e .05 0", E = "|E .05 0", s = "|s 0 0";
            const float gap = 0.065f;
            for (int i = 0; i < 8; i++)
            {
                bool right = i % 2 == 0, down = right, flat = i / 2 % 2 == 1;  // (down from its right, up from its left: the way the camera sees whole)
                float t0 = 0.06f + i * gap, m = right ? 1f : -1f;
                string from = T(t0) + " 6 " + T(17 * m) + (flat ? down ? " 32" : " 22" : down ? " 42" : " 15"), mid = T(t0 + 0.025f) + " 24 " + T(4 * m) + " 28", to = T(t0 + 0.05f) + " 14 " + T(-9 * m) + (flat ? down ? " 23" : " 31" : down ? " 16" : " 41");
                string a = T(t0) + " " + T(115 * m) + (flat ? down ? " 16" : " -12" : down ? " 52" : " -36"), c = T(t0 + 0.025f) + " " + T(12 * m) + " 4", d = T(t0 + 0.05f) + " " + T(-66 * m) + (flat ? down ? " -8" : " 18" : down ? " -32" : " 52");
                string on = "," + T(t0) + " 0," + T(t0 + 0.012f) + " 1," + T(t0 + 0.05f) + " 1," + T(t0 + 0.064f) + " 0";
                if (right) { h += "," + from + "," + mid + "," + to; b += "," + a + "," + c + "," + d; e += on; }
                else { l += "," + from + "," + mid + "," + to; B += "," + a + "," + c + "," + d; E += on; }
                w += "," + T(t0 + 0.05f) + " " + T(-24 * m); s += "," + T(t0 + 0.05f) + " " + T(-5 * m);
            }
            h += ",.66 0 22 38,.7 24 5 28,.735 16 -12 18,.92 16 -12 18,1.08 15 13 23"; b += ",.66 130 40,.7 10 4,.735 -80 -20,.92 -84 -20,1.08 8 28";
            l += ",.66 0 -22 38,.7 24 -5 30,.735 16 12 21,.92 16 12 21,1.08 9 -14 21"; B += ",.66 -130 40,.7 -10 6,.735 80 -18,.92 84 -18,1.08 -34 34";
            return h + b + l + B + w + ",.66 0,.92 0,1.08 -12" + s + ",.66 0" + e + ",.66 0,.675 1,.735 1,.78 0" + E + ",.66 0,.675 1,.735 1,.78 0"
                + "|c 0 3.5,.06 6,.6 6,.66 1,.735 9,.92 8,1.08 3.5|n 0 14,.06 24,.6 24,.66 -12,.735 40,.92 34,1.08 14|R 0 8 6,.06 12 7,.62 12 7,.72 17 7,.92 17 7,1.08 8 6|L 0 -9 -7,.06 -10 -8,.92 -12 -8,1.08 -9 -7";
        }
        static string T(float v) => v.ToString("0.####", System.Globalization.CultureInfo.InvariantCulture);

        static readonly KtClip[] tmClips = new KtClip[TmMoves.Length];
        static KtClip TmClipOf(int i) => tmClips[i] ?? (tmClips[i] = new KtClip(TmMoves[i]));

        static bool TmHas(Player p) => tmMove >= 0 && p != null && p.Weapon != null && p.Weapon.Id == WeaponId.TwinBlades;

        /// Its pose at `t`: the move's, and back into the guard.
        static void TmShown(float t, float[] v)
        {
            var g = TmClipOf(0);
            var c = tmMove > 0 && t >= tmAt ? TmClipOf(tmMove) : g;
            float s = t - tmAt, back = c == g ? 0f : KtSoft((s - c.End) / 0.2f), breath = Mathf.Sin(t * 2.6f) * (c == g ? 1f : back);
            for (int k = 0; k < KtN; k++)
            {
                float rest = g.At(k, 0f, 0f), at = c.At(k, s, rest);
                if (k == KtYaw || k == KtPitch || k == KtRoll)
                    rest += 360f * Mathf.Round((at - rest) / 360f);
                v[k] = at + (rest - at) * back;
            }
            float into = c == g ? 1f : KtSoft(s / KtIn);
            for (int k = 0; into < 1f && k < KtN; k++)
                v[k] = Mathf.Lerp(g.At(k, 0f, 0f), v[k], into);
            v[KtHand + 2] += 0.4f * breath; v[KtLeft + 2] += 0.4f * breath; v[KtCrouch] += 0.35f * breath;
        }

        /// How far the cuts' light goes, px (0: the blades' own length).
        internal static float tmReach;

        KtBody TmTick(Player p)
        {
            if (!ktBodies.TryGetValue(p.Id, out var b))
                ktBodies[p.Id] = b = new KtBody();
            float now = juiceClock;
            if (b.Count < 0 || now - b.Clock > 0.2f || now < b.Clock)
            {
                b.Count = 0; b.Clock = now; b.Aim = p.Aim; b.Disp = p.Disp;
                b.Path.Clear(); b.Path2.Clear();
            }
            b.Stepped = tmMove > 0 && now >= tmAt;
            b.At = tmAt; b.Legs = TmClipOf(Mathf.Max(tmMove, 0)).End;
            float dt = Mathf.Clamp(now - b.Clock, 0f, 0.05f), u = p.Def.BodyR / 18f * MsHeroU, turn = MathX.WrapPi(p.Aim - b.Aim);
            int n = b.Stepped && now - b.At < b.Legs ? Mathf.Clamp(Mathf.CeilToInt(dt / 0.0021f), 1, 20) : 1;
            for (int i = 1; i <= n; i++)
            {
                float f = (float)i / n, t = now - dt * (1f - f);
                TmShown(t, b.Now);
                V2 at = b.Disp + (p.Disp - b.Disp) * f;
                TmLeave(b.Path, b.Now, KtHand, KtBlade, KtCut, at, b.Aim + turn * f, u, t);
                TmLeave(b.Path2, b.Now, KtLeft, TmBlade, TmCut, at, b.Aim + turn * f, u, t);
            }
            b.Clock = now; b.Disp = p.Disp; b.Aim = p.Aim;
            foreach (var path in new[] { b.Path, b.Path2 })
                while (path.Count > 0 && now - path[0].T > TmLife)
                    path.RemoveAt(0);
            return b;
        }

        static void TmLeave(List<KtPath> path, float[] v, int hand, int blade, int cut, V2 at, float aim, float u, float t)
        {
            float e = v[cut];
            if (e <= 0.01f && (path.Count == 0 || path[path.Count - 1].E <= 0f))
                return;
            Vector3 h = KtV(v, hand), way = KtWay(v[blade], v[blade + 1]);
            path.Add(new KtPath
            {
                In = KtAt(v, at, aim, u, h + way * 20f), Tip = KtAt(v, at, aim, u, h + way * TmLong), T = t, E = Mathf.Max(0f, e),
                Far = KtAt(v, at, aim, u, h + way * Mathf.Max(TmLong + 4f, tmReach / u - 20f)),
            });
        }

        /// The sabres and both arms, to WpFlush. False: drawn as they are today.
        bool TmSabres(Player p)
        {
            if (!TmHas(p) || !KtOn(p))
                return false;
            var b = KtOf(p);
            if (b == null || !WpPose(p.Disp, 1f, "Sabre", p))
                return false;
            var v = b.Now;
            var was = b.Was;
            TmShown(juiceClock - 0.012f, was);
            float u = p.Def.BodyR / 18f * MsHeroU;
            V2.Axes(p.Aim, out V2 dir, out V2 side);
            for (int s = 1; s >= -1; s -= 2)
            {
                int h = s > 0 ? KtHand : KtLeft, bl = s > 0 ? KtBlade : TmBlade;
                Vector3 hand = KtV(v, h), x = KtWay(v[bl], v[bl + 1]);
                // its edge the way it cuts; at rest, down
                Vector3 cut = KtUnturn(v, KtTurn(v, hand + x * TmLong) - KtTurn(was, KtV(was, h) + KtWay(was[bl], was[bl + 1]) * TmLong));
                Vector3 edge = Vector3.Lerp(new Vector3(0f, 0f, -1f), cut.normalized, Mathf.Clamp01(cut.magnitude / 5f));
                Vector3 y = Vector3.Cross(Vector3.forward, x).normalized, z = Vector3.Cross(x, y);
                wpHot = v[s > 0 ? KtCut : TmCut] > 0.4f ? TwinTrail.Mix(Rgba.White, 0.4f).WithAlpha(1f) : default(Rgba);
                KtPart("Sabre", hand, x, Mathf.Atan2(Vector3.Dot(edge, z), Vector3.Dot(edge, y)), 1f, u, dir, side);
                wpHot = default(Rgba);
                KtArm(s, hand, x, u, dir, side);
            }
            WpDone();
            return true;
        }

        /// Moonlight: a clear film behind each blade, brighter to its edge.
        void TmTrails(KtBody b, bool glow)
        {
            foreach (var path in new[] { b.Path, b.Path2 })
                for (int i = 1; i < path.Count; i++)
                {
                    KtPath p = path[i - 1], q = path[i];
                    float a = p.E * Mathf.Clamp01(1f - (juiceClock - p.T) / TmLife), c = q.E * Mathf.Clamp01(1f - (juiceClock - q.T) / TmLife);
                    if (a + c < 0.01f || (q.Tip - p.Tip).sqrMagnitude < 0.01f)
                        continue;
                    a *= a; c *= c;
                    KtSlice(p, q);
                    Rgba moon = TwinTrail, deep = new Rgba(0.2f, 0.36f, 0.72f), white = new Rgba(0.94f, 0.98f, 1f);
                    Vector3 p1 = Vector3.Lerp(p.In, p.Far, 0.93f), q1 = Vector3.Lerp(q.In, q.Far, 0.93f);
                    if (!glow)
                    {
                        TmStrip(p.In, q.In, q.Far, p.Far, deep.WithAlpha(0f), deep.WithAlpha(0f), deep.Mix(moon, 0.4f).WithAlpha(0.62f * c), deep.Mix(moon, 0.4f).WithAlpha(0.62f * a));
                        TmStrip(p1, q1, q.Far, p.Far, moon.WithAlpha(0f), moon.WithAlpha(0f), white.WithAlpha(0.95f * c), white.WithAlpha(0.95f * a));
                    }
                    else
                        TmStrip(Vector3.Lerp(p.In, p.Far, 0.4f), Vector3.Lerp(q.In, q.Far, 0.4f), q.Far, p.Far, moon.WithAlpha(0f), moon.WithAlpha(0f), moon.WithAlpha(0.34f * c), moon.WithAlpha(0.34f * a));
                }
        }

        void TmStrip(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Rgba ca, Rgba cb, Rgba cc, Rgba cd) =>
            EfQuadCam(EfCam(a), EfCam(b), EfCam(c), EfCam(d), EfInk(ca), EfInk(cb), EfInk(cc), EfInk(cd));
    }
}
