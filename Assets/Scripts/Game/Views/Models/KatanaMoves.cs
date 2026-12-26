using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace Arena
{
    /// Mockup, off unless picked (F1, World, "Katana moves"): three sets of moves for the Katana in the 3D view, where the whole body does the cut and the
    /// blade goes up, down and round it instead of flat (Docs/KatanaMoves3D.md). The game is as it was: the same steps, hits and timing.
    ///   1 Quick draw   the blade lives in its scabbard: each cut is drawn from it, one-handed, and the Burst is the click of it going home
    ///   2 Swallow      off the ground: a corkscrew dive, a tornado, a plunge from above; the blade held backward in Hayate
    ///   3 Two hands    weight: wind-ups from behind the hip and over the head, deep lunges, the Burst split into the floor
    /// A move is a few poses in time (KtMoves, one line a step: channel, then "time values" after each other), run through smoothly (KtEval), each step
    /// starting from where the last left you. The body takes it in BmHero and HeroLean, the sword in DrawKatanaIdle; the light behind the blade
    /// (KtTrails) is its real path through the air: 0 moonlight, 1 ink, 2 petals.
    public partial class ArenaApp
    {
        static int katanaMoves = -1, katanaTrail = -1;

        internal static int KatanaMoves
        {
            get => katanaMoves >= 0 ? katanaMoves : katanaMoves = Mathf.Clamp(PlayerPrefs.GetInt("katana_moves", 0), 0, 3);
            set { katanaMoves = value; PlayerPrefs.SetInt("katana_moves", value); PlayerPrefs.Save(); }
        }

        internal static int KatanaTrail
        {
            get => katanaTrail >= 0 ? katanaTrail : katanaTrail = Mathf.Clamp(PlayerPrefs.GetInt("katana_trail", 0), 0, 2);
            set { katanaTrail = value; PlayerPrefs.SetInt("katana_trail", value); PlayerPrefs.Save(); }
        }

        static readonly string[] KatanaMoveNames = { "as now", "quick draw", "swallow", "two hands" }, KatanaTrailNames = { "moonlight", "ink", "petals" };

        // --- The channels of a pose --------------------------------------------------------------------------------------------
        // In the figure's frame, its units: x ahead, y to its right, z up. Degrees.

        const int KtHand = 0,    // h: the right hand
            KtBlade = 3,         // b: the way the blade points: round (0 ahead, 90 to its right), up
            KtGrip = 5,          // g: the left hand is on the grip too
            KtLeft = 6,          // l: where the left hand is otherwise
            KtYaw = 9,           // y: the whole body turned (to its right)
            KtPitch = 10,        // p: tipped forward
            KtRoll = 11,         // r: tipped to its right
            KtUp = 12,           // u: off the floor
            KtCrouch = 13,       // c: the hips down
            KtLean = 14,         // n: the chest forward
            KtTwist = 15,        // w: the chest and hips turned to its right
            KtSide = 16,         // s: the chest leaning to its right
            KtFootR = 17,        // R: its right foot (x, y, up)
            KtFootL = 20,        // L: its left
            KtCut = 23,          // e: how much light the blade leaves
            KtN = 24;
        const string KtNames = "hhhbbglllyprucnwsRRRLLLe";
        const float KtHips = 20f;     // the body turns round this height
        const float KtLong = 42f;     // the blade
        const float KtIn = 0.045f, KtOut = 0.3f;  // s: from the last step's pose into this one's; back to the guard

        sealed class KtClip
        {
            public readonly List<float>[] T = new List<float>[KtN], V = new List<float>[KtN];
            public float End;

            public KtClip(string s)
            {
                foreach (var part in s.Split('|'))
                {
                    string q = part.Trim();
                    if (q.Length == 0)
                        continue;
                    int at = KtNames.IndexOf(q[0]), wide = KtNames.LastIndexOf(q[0]) - at + 1;
                    foreach (var key in q.Substring(1).Split(','))
                    {
                        var n = key.Trim().Split(' ');
                        float t = float.Parse(n[0], CultureInfo.InvariantCulture);
                        End = Mathf.Max(End, t);
                        for (int i = 0; i < wide; i++)
                        {
                            if (T[at + i] == null)
                            {
                                T[at + i] = new List<float>();
                                V[at + i] = new List<float>();
                            }
                            T[at + i].Add(t);
                            V[at + i].Add(i + 1 < n.Length ? float.Parse(n[i + 1], CultureInfo.InvariantCulture) : 0f);
                        }
                    }
                }
            }

            /// Channel `k` at `t`: through its poses without swinging past any of them.
            public float At(int k, float t, float rest)
            {
                var ts = T[k];
                if (ts == null)
                    return rest;
                var vs = V[k];
                int n = ts.Count;
                if (t <= ts[0])
                    return vs[0];
                if (t >= ts[n - 1])
                    return vs[n - 1];
                int i = 0;
                while (t >= ts[i + 1])
                    i++;
                float h = ts[i + 1] - ts[i], u = (t - ts[i]) / h, d = (vs[i + 1] - vs[i]) / h;
                float a = i > 0 ? Slope((vs[i] - vs[i - 1]) / (ts[i] - ts[i - 1]), d) : 0f, b = i + 2 < n ? Slope(d, (vs[i + 2] - vs[i + 1]) / (ts[i + 2] - ts[i + 1])) : 0f;
                float u2 = u * u, u3 = u2 * u;
                return (2f * u3 - 3f * u2 + 1f) * vs[i] + (u3 - 2f * u2 + u) * h * a + (3f * u2 - 2f * u3) * vs[i + 1] + (u3 - u2) * h * b;
            }

            static float Slope(float a, float b) => a * b <= 0f ? 0f : 2f * a * b / (a + b);
        }

        // --- The moves ---------------------------------------------------------------------------------------------------------

        /// A style's two guards, then its nine steps in the order of Game.KatanaStep: Kiri, Kaeshi, Tsumuji, Burst; Agari, Kaeshi, Engetsu, Senbon, Caltrops.
        static readonly string[][] KtMoves =
        {
            new[]  // 1 Quick draw
            {
                "h 0 11 -9 20.5|b 0 -171 -19|l 0 5 -9.5 19|c 0 3.5|n 0 16|w 0 -20|R 0 8 5|L 0 -8 -6",
                "h 0 15 6 22|b 0 -10 20|l 0 -2 -11 20|c 0 2|n 0 8|w 0 -24|R 0 8 4|L 0 -7 -6",
                // Kiri: out of the scabbard and past you, the arm flung wide; then home
                "h 0 11 -9 20.5,.02 14 -9 21,.05 24 1 24,.08 17 18 25,.13 7 23 25,.25 6 23 23,.32 18 2 27,.38 16 -8 23,.46 11 -9 20.5"
                    + "|b 0 -171 -19,.02 -150 -12,.075 55 6,.13 116 10,.25 124 2,.32 20 32,.38 -140 8,.43 -171 -19|l 0 5 -9.5 19,.08 -7 -12 18,.25 -8 -13 19,.36 5 -9.5 19"
                    + "|c 0 4,.03 8,.1 8.5,.25 6,.46 3.5|n 0 18,.03 34,.1 36,.25 22,.46 16|w 0 -26,.03 -40,.09 32,.25 38,.36 -10,.46 -20|s .03 -6,.1 8,.25 4,.46 0"
                    + "|R 0 8 5,.04 15 5,.25 13 5,.46 8 5|L 0 -8 -6,.04 -14 -6,.25 -12 -6,.46 -8 -6|e .02 0,.035 1,.1 1,.15 0",
                // Kaeshi: the backhand, from where the draw ended
                "h 0 7 23 25,.02 8 23 20,.05 24 7 24,.08 18 -9 28,.13 9 -13 28,.25 8 -13 26,.33 16 -9 24,.42 11 -9 20.5"
                    + "|b 0 120 4,.02 132 -6,.08 -70 18,.13 -120 18,.25 -128 10,.34 -155 -6,.42 -171 -19|l 0 -6 -12 18,.3 5 -9.5 19"
                    + "|c .03 8,.1 8,.25 6,.42 3.5|n .03 32,.1 34,.25 22,.42 16|w 0 36,.02 42,.09 -32,.25 -38,.42 -20|s .03 8,.1 -8,.25 -4,.42 0"
                    + "|R 0 -10 6,.04 -14 6,.25 -12 6,.42 8 5|L 0 10 -5,.04 15 -5,.25 13 -5,.42 -8 -6|e .02 0,.035 1,.1 1,.15 0",
                // Tsumuji: low, one knee nearly down, the blade out at arm's length all the way round
                "h 0 9 -13 26,.05 20 -8 20,.1 15 20 19,.26 13 22 20,.36 7 23 23|b 0 -125 10,.05 -70 -4,.1 70 -4,.26 84 -2,.36 105 6|l 0 -4 -14 22,.1 -9 -20 24,.3 -8 -14 20"
                    + "|y .05 0,.1 70,.2 300,.27 360|c 0 6,.06 9,.24 9,.36 6|n .05 30,.24 26,.36 18|w 0 -34,.1 24,.26 26,.36 34|R 0 9 8,.06 12 10,.28 11 9|L 0 -9 -8,.06 -13 -10,.28 -11 -8"
                    + "|e .07 0,.09 1,.24 1,.31 0",
                // the Burst: the blade home in its scabbard; the click is the shockwave
                "h 0 7 23 23,.03 20 6 30,.07 25 -9 24,.12 10 -9 18,.36 10 -9 18|b 0 105 6,.03 30 48,.065 -130 18,.09 -171 -14,.12 -171 -19,.36 -171 -19|l 0 -6 -13 20,.05 5 -9.5 19"
                    + "|c 0 6,.07 5,.12 10.5,.36 10|n 0 18,.07 8,.12 42,.36 36|w 0 30,.05 6,.12 -34,.36 -30|R 0 11 8,.1 14 7|L 0 -11 -8,.1 -12 -9|e 0 0,.02 .7,.06 .7,.08 0",
                // Agari: from low at its left up across to high at its right
                "h 0 15 6 22,.04 7 -11 15,.08 24 2 25,.125 15 18 36,.18 9 21 39,.3 9 20 37|b 0 -10 20,.04 -128 -30,.08 -20 6,.125 68 42,.18 96 52,.3 100 50"
                    + "|c 0 3,.04 8,.13 0,.3 1|n .04 26,.13 -4,.3 2|w .04 -40,.13 28,.3 30|s .04 -12,.13 12,.3 8|l .05 -2 -11 20,.13 -9 -18 22|R .05 13 5|L .05 -10 -6|e .03 0,.05 1,.13 1,.18 0",
                // Kaeshi: its back to them, right round, and the backhand out of the turn
                "h 0 9 20 37,.04 12 20 30,.09 15 21 24,.16 15 21 22,.22 12 20 26,.3 10 18 32|b 0 100 50,.04 92 30,.08 96 2,.16 108 -2,.24 100 20,.3 60 30|l 0 -9 -18 22,.08 -6 -20 26,.2 -6 -20 26"
                    + "|y .015 0,.05 -30,.125 -172,.2 -330,.24 -360|c .03 2,.1 9,.2 8,.3 4|n .03 4,.1 24,.2 20,.3 8|w .03 36,.1 14,.3 24|s 0 8,.08 0|R 0 13 5,.06 11 9,.24 12 7|L 0 -10 -6,.06 -10 -9,.24 -11 -7"
                    + "|e .025 0,.045 1,.16 1,.22 0",
                // Engetsu: a step, and the full moon round its knees
                "h 0 9 -13 17,.05 21 9 18,.2 13 22 21,.3 9 22 27|b 0 -114 -28,.05 30 -8,.2 84 4,.3 100 20|l 0 -9 -16 24,.25 -9 -20 26"
                    + "|y .02 0,.07 85,.18 300,.25 360|c 0 7,.07 10,.2 8,.3 3|n .05 28,.2 22,.3 8|w .05 14,.3 28|R .05 13 10|L .05 -13 -9|e .03 0,.05 1,.2 1,.27 0",
                // Senbon: home, and six draws too quick to follow
                "h 0 13 14 34,.045 25 1 27,.07 14 -12 18,.095 25 1 23,.12 13 15 24,.145 25 1 27,.17 14 -10 35,.195 25 1 27,.22 13 14 18,.245 25 1 22,.27 14 -12 24,.295 25 1 26,.32 12 18 34,.36 9 21 34"
                    + "|b 0 80 45,.02 84 45,.07 -80 -26,.12 82 4,.17 -78 46,.22 82 -28,.27 -80 4,.32 84 44,.4 100 40|l 0 5 -9.5 19"
                    + "|c 0 5,.05 6,.3 6,.4 2|n 0 16,.05 22,.3 20,.4 4|w 0 28,.07 -28,.12 28,.17 -28,.22 28,.27 -28,.32 30,.4 26|R .05 14 6|L .05 -12 -7|e .01 0,.025 1,.31 1,.36 0",
                // Caltrops: out of its sleeve, turning
                "h 0 9 21 30,.05 -5 18 21,.3 -4 20 21|b 0 100 30,.05 140 -16,.3 135 -16|l 0 0 -10 22,.05 9 7 23,.11 23 -7 26,.17 9 -27 28,.32 6 -26 27"
                    + "|y .04 0,.1 60,.2 280,.3 360|c 0 3,.05 6,.2 6,.32 4|n .05 24,.14 8,.32 12|w .05 32,.14 -30,.32 -24|R .06 10 8|L .06 -10 -8|e 0 0",
            },
            new[]  // 2 Swallow
            {
                "h 0 9 12 22|b 0 168 -8|l 0 15 -5 26|c 0 4|n 0 16|w 0 10|R 0 -8 6|L 0 8 -5",
                "h 0 3 13 36|b 0 -14 -6|l 0 17 5 33|c 0 3.5|n 0 6|w 0 24|R 0 -8 7|L 0 9 -5",
                // Kiri: a dive, turning over like a drill, the blade out: a corkscrew of light
                "h 0 9 12 22,.03 12 19 28,.2 12 19 28,.32 9 14 23|b 0 168 -8,.03 95 10,.2 92 8,.32 160 -4|l .04 14 -5 40,.2 14 -7 36,.3 15 -6 26"
                    + "|y .015 0,.2 360|p 0 10,.045 74,.12 70,.22 0|u .015 0,.05 9,.13 11,.22 0|c 0 6,.05 0,.16 0,.23 9,.34 5|n .05 4,.18 6,.24 34,.34 18"
                    + "|R 0 2 4 2,.06 -4 3 -2,.16 0 4 2,.23 13 7 0|L 0 -4 -3 2,.06 -5 -3 -1,.16 -4 -3 2,.23 -11 -7 0|e .015 0,.03 1,.19 1,.25 0",
                // Kaeshi: up and round the other way, flat as a skater
                "h 0 9 14 23,.04 13 -8 30,.2 11 -11 28,.32 9 10 24|b 0 160 -4,.04 -92 6,.2 -96 -4,.3 -170 -8,.31 190 -8|l .04 -2 -20 30,.2 2 -17 30,.3 15 -6 26"
                    + "|y .015 0,.2 -360|p .05 24,.14 18,.22 0|r .05 -26,.14 -20,.22 0|u .015 0,.07 13,.14 13,.23 0|c 0 7,.05 0,.17 0,.24 8,.34 4|n .05 8,.24 30,.34 16"
                    + "|R 0 6 5 1,.07 5 4 9,.17 5 4 6,.23 -11 7 0|L 0 -6 -5 1,.07 -5 -3 -1,.17 -5 -3 1,.23 13 -6 0|e .015 0,.035 1,.18 1,.24 0",
                // Tsumuji: the tornado: twice round in the air
                "h 0 9 11 23,.06 13 21 25,.26 13 21 23,.36 12 14 26|b 0 170 -8,.06 90 -6,.26 86 -4,.36 60 20|l .06 -4 -23 31,.26 0 -22 30"
                    + "|y .03 0,.3 720|r .07 16,.18 -14,.28 0|p .07 12,.28 0|u .02 0,.1 17,.2 19,.36 6|c 0 6,.07 0,.36 0|n .07 6,.36 4"
                    + "|R .07 6 5 9,.3 5 5 6|L .07 -4 -3 -1,.3 -4 -4 0|e .06 0,.08 1,.27 1,.33 0",
                // the Burst: down from the top of it, point first
                "h 0 12 10 30,.05 6 2 52,.085 8 1 48,.12 13 0 30,.36 13 0 30|b 0 60 40,.03 10 -60,.05 0 -84,.12 0 -78,.36 0 -78|g .02 0,.04 1,.36 1"
                    + "|u 0 8,.055 27,.12 0|c 0 0,.09 0,.125 11,.36 10|n .05 -18,.12 38,.36 32|w 0 8,.05 0|R .05 -4 5 6,.12 12 7 0|L .05 -8 -4 8,.12 -13 -7 0|e .03 0,.06 1,.12 1,.15 0",
                // Agari: a leaping cut upward, right round after it
                "h 0 5 12 34,.04 6 -11 14,.08 24 2 26,.125 14 15 42,.24 10 17 40|b 0 -14 0,.04 -126 -38,.08 -20 6,.125 66 52,.24 88 48|g 0 0|l .04 2 -14 22,.13 -9 -17 21"
                    + "|y .075 0,.24 360|u .05 0,.12 12,.17 13,.25 1|c 0 4,.04 10,.09 0,.25 3|n .04 30,.13 -14,.25 0|w .04 -36,.13 24|s .04 -10,.13 14|R .05 10 5 0,.12 8 5 10,.25 4 6 0|L .05 -9 -6 0,.12 -4 -4 -2,.25 -8 -6 0"
                    + "|e .03 0,.05 1,.15 1,.24 0",
                // Kaeshi: and down out of the air
                "h 0 10 17 40,.03 5 17 45,.08 24 2 30,.125 15 -11 16,.25 10 -13 18|b 0 88 48,.03 100 66,.08 12 18,.125 -78 -30,.25 -112 -24|l .03 14 -6 36,.13 -8 -18 26"
                    + "|u 0 4,.03 9,.08 8,.13 0|c .06 0,.135 10,.25 7|n .03 -14,.13 36,.25 24|w .03 32,.13 -34,.25 -30|s .03 12,.13 -8|R 0 4 6 4,.05 -4 5 7,.13 -12 7 0|L 0 -6 -5 4,.05 6 -4 6,.13 14 -6 0"
                    + "|e .02 0,.045 1,.13 1,.18 0",
                // Engetsu: the full moon tipped on its side, over it all
                "h 0 10 -12 20,.05 14 20 25,.22 14 21 26,.34 9 15 32|b 0 -112 -20,.05 80 0,.22 88 2,.34 20 20|l .05 -4 -23 30,.22 -4 -22 32"
                    + "|y .015 0,.22 360|r .06 30,.13 -4,.2 -30,.28 0|u .02 0,.1 17,.16 17,.27 0|c 0 7,.05 0,.2 0,.28 7,.36 4|n .05 4,.28 18|R .06 5 5 9,.2 6 5 6,.28 -10 7 0|L .06 -5 -3 0,.2 -5 -4 3,.28 11 -6 0"
                    + "|e .03 0,.05 1,.21 1,.27 0",
                // Senbon: a whirl of cuts, high and low, twice round
                "h 0 12 16 32,.04 15 20 34,.09 15 20 17,.14 15 20 35,.19 15 20 18,.24 15 20 34,.29 15 20 18,.36 9 17 32|b 0 40 20,.03 78 42,.09 82 -30,.14 78 44,.19 82 -30,.24 78 42,.29 82 -28,.36 40 20"
                    + "|l .04 -4 -21 30,.3 -2 -19 30|y .01 0,.32 720|u .02 0,.08 7,.26 8,.36 0|r .05 10,.12 -10,.19 10,.26 -10,.33 0|c 0 4,.05 1,.3 1,.37 6|n .05 8,.36 16"
                    + "|R .05 5 5 5,.3 5 5 4,.36 -9 7 0|L .05 -4 -4 0,.3 -4 -4 1,.36 10 -6 0|e .01 0,.03 1,.31 1,.36 0",
                // Caltrops: over backward, both hands open
                "h 0 9 15 32,.05 10 10 20,.12 3 26 32,.26 4 24 30,.36 5 14 34|b 0 30 10,.05 60 -30,.12 110 10,.26 100 10,.36 -10 0|l .05 10 -9 20,.12 3 -26 32,.26 4 -24 30"
                    + "|p .04 0,.1 -80,.2 -290,.28 -360|u .03 0,.1 19,.2 19,.3 0|c 0 5,.04 9,.08 -1,.2 1,.3 9,.4 4|n .04 26,.1 -16,.2 10,.3 26,.4 8"
                    + "|R .05 4 6 0,.12 4 4 8,.22 4 4 8,.29 -8 7 0|L .05 -2 -6 0,.12 4 -4 8,.22 4 -4 8,.29 9 -6 0|e 0 0",
            },
            new[]  // 3 Two hands
            {
                "h 0 -1 12 19|b 0 155 -14|g 0 1|c 0 4|n 0 12|w 0 34|R 0 -9 7|L 0 9 -5",
                "h 0 15 2 22|b 0 -3 26|g 0 1|c 0 2|n 0 6|w 0 4|R 0 8 4|L 0 -8 -5",
                // Kiri: from behind the hip, up through everything in the way, over the far shoulder
                "h 0 -1 12 19,.025 -4 13 17,.06 22 7 22,.09 22 -5 31,.14 12 -9 37,.28 8 -10 38|b 0 155 -14,.025 168 -24,.06 42 -2,.09 -40 28,.14 -98 46,.28 -112 48|g 0 1"
                    + "|c 0 4,.03 9,.1 7,.28 3|n 0 14,.03 28,.1 28,.28 6|w 0 36,.025 46,.09 -22,.16 -34,.28 -36|s .03 10,.1 -10,.28 -6|R 0 -9 7,.05 16 6,.28 13 6|L 0 9 -5,.05 -14 -7,.28 -11 -7"
                    + "|e .015 0,.035 1,.12 1,.17 0",
                // Kaeshi: back down off the shoulder with the whole back in it
                "h 0 8 -10 38,.02 6 -11 41,.06 22 -4 33,.09 22 9 22,.14 9 15 16,.28 5 15 17|b 0 -112 48,.02 -122 58,.06 -30 32,.09 48 0,.14 108 -24,.28 122 -22|g 0 1"
                    + "|c .02 2,.1 9,.28 6|n .02 0,.1 38,.28 24|w 0 -36,.02 -42,.1 24,.16 36,.28 38|s .02 -12,.1 10,.28 6|L 0 -11 -7,.05 16 -6,.28 13 -6|R 0 13 6,.05 -14 7,.28 -11 7|e .015 0,.03 1,.12 1,.17 0",
                // Tsumuji: planted, and all of it turns, the blade at the end of both arms
                "h 0 5 15 17,.05 20 12 20,.09 24 5 23,.26 24 4 24,.36 14 8 34|b 0 120 -22,.05 74 -8,.09 34 -2,.26 22 0,.36 40 48|g 0 1"
                    + "|y .045 0,.1 75,.2 300,.28 360|c 0 7,.06 9.5,.25 9,.36 3|n .06 16,.25 14,.36 0|w 0 36,.09 12,.26 8,.36 14|s .08 8,.25 6,.36 0|R .06 12 10|L .06 -12 -10|e .06 0,.085 1,.25 1,.31 0",
                // the Burst: over the head, and into the floor
                "h 0 13 7 36,.055 0 0 53,.085 14 0 46,.12 22 0 18,.38 22 0 18|b 0 30 60,.05 0 138,.08 0 80,.12 0 -40,.38 0 -40|g 0 1"
                    + "|u 0 0,.05 5,.085 5,.12 0|c 0 3,.06 -1,.12 11.5,.38 11|n 0 0,.055 -24,.12 50,.38 44|w 0 12,.05 0|R 0 11 8 0,.06 8 6 5,.12 15 7 0|L 0 -11 -8,.12 -14 -7|e .04 0,.07 1,.12 1,.16 0",
                // Agari: from the floor, up through them and over its head
                "h 0 15 2 22,.04 4 -9 13,.08 23 -3 24,.125 17 6 42,.19 7 8 50,.3 7 8 49|b 0 -3 26,.04 -112 -50,.08 -26 -8,.125 42 58,.19 68 98,.3 72 94|g 0 1"
                    + "|c .04 11,.13 0,.3 0|n .04 34,.13 -6,.3 -8|w .04 -44,.13 22,.3 26|s .04 -14,.13 8,.3 4|R .06 14 5|L .06 -11 -6|e .03 0,.05 1,.14 1,.19 0",
                // Kaeshi: the great cut down, to the floor
                "h 0 7 8 49,.03 0 8 52,.08 22 3 34,.125 22 -5 17,.19 21 -7 15,.3 20 -7 16|b 0 72 94,.03 84 116,.08 16 34,.125 -36 -34,.19 -46 -42,.3 -48 -38|g 0 1"
                    + "|c .03 -1,.13 11.5,.3 9|n .03 -16,.13 46,.3 34|w .03 32,.13 -30,.3 -32|s .03 10,.13 -10,.3 -6|R 0 14 5,.07 -13 7|L 0 -11 -6,.07 16 -5|e .02 0,.045 1,.13 1,.19 0",
                // Engetsu: a step, and round with it, level
                "h 0 6 -11 17,.05 20 -4 23,.1 24 4 26,.21 24 3 28,.32 10 8 40|b 0 -114 -28,.05 -36 -2,.1 24 2,.21 24 4,.32 60 56|g 0 1"
                    + "|y .02 0,.07 75,.18 295,.26 360|c 0 7,.06 7,.2 5,.32 1|n .06 16,.2 10,.32 -4|w .05 -10,.2 8,.32 20|s .08 -8,.2 -6,.32 0|R .05 13 9|L .05 -12 -9|e .03 0,.05 1,.21 1,.27 0",
                // Senbon: six, cross on cross, and a thrust to finish
                "h 0 12 9 38,.045 23 1 29,.07 15 -9 18,.095 23 0 22,.12 14 10 25,.145 23 0 29,.17 14 -8 38,.195 23 0 29,.22 14 10 18,.245 23 0 23,.27 13 -8 25,.31 8 2 25,.35 27 0 28,.44 24 1 26"
                    + "|b 0 66 52,.02 72 52,.07 -72 -30,.12 74 4,.17 -70 52,.22 72 -32,.27 -72 4,.31 -14 4,.35 0 2,.44 0 6|g 0 1"
                    + "|c 0 3,.05 6,.28 5,.35 9,.44 6|n .05 18,.28 14,.35 32,.44 20|w 0 24,.07 -24,.12 24,.17 -24,.22 24,.27 -24,.31 26,.35 -14,.44 -6|R .05 11 5,.3 8 5,.35 18 5|L .05 -10 -6,.35 -14 -6|e .01 0,.025 1,.36 1,.41 0",
                // Caltrops: a hand off the grip, sown in a wide throw
                "h 0 13 3 27,.05 -4 17 22,.32 -2 17 23|b 0 0 12,.05 130 6,.32 126 8|g 0 1,.02 0,.36 0,.5 1|l 0 9 2 24,.05 8 9 22,.11 23 -8 27,.18 6 -28 30,.36 6 -26 28"
                    + "|c .05 7,.18 5,.36 4|n .05 28,.14 14,.36 10|w .05 42,.15 -42,.36 -30|s .05 10,.15 -8,.36 0|R .06 -9 7|L .06 13 -6|e 0 0",
            },
        };
        static readonly KtClip[][] ktClips = new KtClip[4][];
        static readonly float[] KtReach = { 0f, 0f, 85f, 0f, 120f, 120f, 105f, 0f, 0f };  // px: how far each step's cut goes (its light reaches it)

        static KtClip KtClipOf(int style, int i)
        {
            var c = ktClips[style] ?? (ktClips[style] = new KtClip[11]);
            return c[i] ?? (c[i] = new KtClip(KtMoves[style - 1][i]));
        }

        /// A step's code (Game.KatanaStep) as its place in KtMoves.
        static int KtStepAt(int code) => 2 + (code < 8 ? code & 3 : 4 + Mathf.Min(code - 8, 4));

        // --- A player's pose now ----------------------------------------------------------------------------------------------

        struct KtPath { public Vector3 In, Tip, Far; public float T, E; public int Col; }
        struct KtPetal { public Vector3 At, V; public float T, Life, Size, Spin; public int Col; }

        sealed class KtBody
        {
            public readonly float[] From = new float[KtN], Now = new float[KtN], Was = new float[KtN];
            public int Code = -1, Dashes, Stance, Style;
            public float At, Fire, Clock = -99f, Aim;
            public V2 Disp;
            public bool Stepped;  // it is in (or just out of) a step
            public readonly List<KtPath> Path = new List<KtPath>();
            public readonly List<KtPetal> Petals = new List<KtPetal>();
        }
        readonly Dictionary<int, KtBody> ktBodies = new Dictionary<int, KtBody>();

        /// Moving this way: the 3D view, the Katana in hand.
        bool KtHas(Player p) => KatanaMoves > 0 && In3D && fxOn && p != null && p.Weapon != null && p.Weapon.Id == WeaponId.Katana && !p.Downed;

        bool KtOn(Player p) => KtHas(p) && WpReady && pwSalt == 0;

        /// Its pose this frame (the body, then the sword, ask); null: the Katana as it was.
        KtBody KtOf(Player p) => !KtOn(p) ? null : ktBodies.TryGetValue(p.Id, out var b) && b.Style == KatanaMoves ? b : KtTick(p);

        /// In the middle of a cut (you don't blink then, though nothing can hit you: the move is what's to see).
        bool KtCutting(Player p) => KtHas(p) && ktBodies.TryGetValue(p.Id, out var b) && b.Stepped && juiceClock - b.At < 0.3f;

        /// UpdateJuice, before anything is drawn (a dash's ghosts move `Disp` about as they draw).
        void KtTickAll()
        {
            if (KatanaMoves > 0)
                foreach (var p in game.Players.Values)
                    if (KtHas(p))
                        KtTick(p);
        }

        KtBody KtTick(Player p)
        {
            if (!ktBodies.TryGetValue(p.Id, out var b))
                ktBodies[p.Id] = b = new KtBody();
            float now = juiceClock;
            if (b.Style != KatanaMoves || now - b.Clock > 0.2f || now < b.Clock)
            {
                b.Style = KatanaMoves; b.Stepped = false; b.Code = p.KatanaStep; b.Dashes = p.KatanaDashes; b.Stance = p.KatanaStance;
                b.Clock = now; b.Aim = p.Aim; b.Disp = p.Disp; b.At = now - 9f;
                b.Path.Clear(); b.Petals.Clear();
                KtGuard(b, now, b.Now);
            }
            bool step = p.KatanaStep != b.Code || p.KatanaDashes != b.Dashes || p.KatanaStance == b.Stance && p.FireCd > b.Fire + 0.06f && p.KatanaIdle < 0.05f;  // (the switch waits a moment too)
            if (step || p.KatanaStance != b.Stance)
            {
                System.Array.Copy(b.Now, b.From, KtN);
                b.At = Mathf.Max(b.Clock, now - 0.02f);
                b.Stepped = step;
                b.Code = p.KatanaStep; b.Dashes = p.KatanaDashes; b.Stance = p.KatanaStance;
                if (step)
                {
                    var c = KtClipOf(b.Style, KtStepAt(b.Code));
                    foreach (int k in KtRound)
                        b.From[k] -= 360f * Mathf.Round((b.From[k] - (c.T[k] == null ? 0f : c.V[k][0])) / 360f);
                }
                else
                    foreach (int k in KtRound)
                        b.From[k] -= 360f * Mathf.Round(b.From[k] / 360f);
            }
            b.Fire = p.FireCd;

            // From the last frame to this one in small steps, for the blade's path through the air
            float dt = Mathf.Clamp(now - b.Clock, 0f, 0.05f), u = p.Def.BodyR / 18f * MsHeroU;
            int n = b.Stepped && now - b.At < 0.5f ? Mathf.Clamp(Mathf.CeilToInt(dt / 0.0021f), 1, 20) : 1;
            float turn = MathX.WrapPi(p.Aim - b.Aim), reach = b.Stepped ? KtReach[KtStepAt(b.Code) - 2] : 0f;
            for (int i = 1; i <= n; i++)
            {
                float f = (float)i / n, t = now - dt * (1f - f);
                KtShown(b, t, b.Now);
                float e = b.Now[KtCut];
                if (e <= 0.01f && (b.Path.Count == 0 || b.Path[b.Path.Count - 1].E <= 0f))
                    continue;
                V2 at = b.Disp + (p.Disp - b.Disp) * f;
                float aim = b.Aim + turn * f;
                Vector3 hand = KtV(b.Now, KtHand), way = KtWay(b.Now[KtBlade], b.Now[KtBlade + 1]);
                b.Path.Add(new KtPath
                {
                    In = KtAt(b.Now, at, aim, u, hand + way * 14f), Tip = KtAt(b.Now, at, aim, u, hand + way * (8f + KtLong)), T = t, E = Mathf.Max(0f, e), Col = b.Stance,
                    Far = KtAt(b.Now, at, aim, u, hand + way * (reach > 0f ? Mathf.Max(8f + KtLong, reach / u - 16f) : 8f + KtLong + 7f)),
                });
                if (KatanaTrail == 2 && e > 0.5f && b.Petals.Count < 90 && b.Path.Count % 3 == 0)
                    KtShed(b, t);
            }
            b.Clock = now; b.Disp = p.Disp; b.Aim = p.Aim;
            while (b.Path.Count > 0 && now - b.Path[0].T > KtLife)
                b.Path.RemoveAt(0);
            for (int i = b.Petals.Count - 1; i >= 0; i--)
            {
                var q = b.Petals[i];
                if (now - q.T > q.Life)
                {
                    b.Petals.RemoveAt(i);
                    continue;
                }
                float s = Mathf.Exp(-dt * 5f);
                q.V = new Vector3(q.V.x * s, q.V.y * s, q.V.z * s - 26f * dt);
                q.At += q.V * dt;
                q.At.z = Mathf.Max(1.2f, q.At.z);
                b.Petals[i] = q;
            }
            return b;
        }
        static readonly int[] KtRound = { KtYaw, KtPitch, KtRoll };

        /// The guard: breathing.
        void KtGuard(KtBody b, float t, float[] v)
        {
            var c = KtClipOf(b.Style, b.Stance & 1);
            for (int k = 0; k < KtN; k++)
                v[k] = c.At(k, 0f, 0f);
            float breath = Mathf.Sin(t * 2.6f);
            v[KtHand + 2] += 0.35f * breath; v[KtCrouch] += 0.35f * breath; v[KtLeft + 2] += 0.35f * breath;
        }

        /// The pose at `t`: the step's, out of the last one and back into the guard.
        void KtShown(KtBody b, float t, float[] v)
        {
            KtGuard(b, t, v);
            float s = t - b.At;
            if (b.Stepped)
            {
                var c = KtClipOf(b.Style, KtStepAt(b.Code));
                float back = KtSoft((s - c.End) / KtOut);
                if (back < 1f)
                    for (int k = 0; k < KtN; k++)
                    {
                        float at = c.At(k, s, v[k]), rest = v[k];
                        if (k == KtYaw || k == KtPitch || k == KtRoll)
                            rest += 360f * Mathf.Round((at - rest) / 360f);
                        v[k] = at + (rest - at) * back;
                    }
            }
            float into = KtSoft(s / (b.Stepped ? KtIn : 0.22f));
            if (into < 1f)
                for (int k = 0; k < KtN; k++)
                    v[k] = b.From[k] + (v[k] - b.From[k]) * into;
        }

        static float KtSoft(float u)
        {
            u = Mathf.Clamp01(u);
            return u * u * (3f - 2f * u);
        }

        static Vector3 KtV(float[] v, int k) => new Vector3(v[k], v[k + 1], v[k + 2]);

        static Vector3 KtWay(float round, float up)
        {
            round *= Mathf.Deg2Rad; up *= Mathf.Deg2Rad;
            return new Vector3(Mathf.Cos(up) * Mathf.Cos(round), Mathf.Cos(up) * Mathf.Sin(round), Mathf.Sin(up));
        }

        /// A way in the figure's frame, turned with its whole body.
        static Vector3 KtTurn(float[] v, Vector3 d)
        {
            float c = Mathf.Cos(v[KtYaw] * Mathf.Deg2Rad), s = Mathf.Sin(v[KtYaw] * Mathf.Deg2Rad);
            d = new Vector3(d.x * c - d.y * s, d.x * s + d.y * c, d.z);
            c = Mathf.Cos(v[KtRoll] * Mathf.Deg2Rad); s = Mathf.Sin(v[KtRoll] * Mathf.Deg2Rad);
            d = new Vector3(d.x, d.y * c + d.z * s, d.z * c - d.y * s);
            c = Mathf.Cos(v[KtPitch] * Mathf.Deg2Rad); s = Mathf.Sin(v[KtPitch] * Mathf.Deg2Rad);
            return new Vector3(d.x * c + d.z * s, d.y, d.z * c - d.x * s);
        }

        static Vector3 KtUnturn(float[] v, Vector3 d) =>
            new Vector3(Vector3.Dot(d, KtTurn(v, Vector3.right)), Vector3.Dot(d, KtTurn(v, Vector3.up)), Vector3.Dot(d, KtTurn(v, Vector3.forward)));

        /// A place in the figure's frame, in the arena (z up).
        static Vector3 KtAt(float[] v, V2 at, float aim, float u, Vector3 p)
        {
            V2.Axes(aim, out V2 dir, out V2 side);
            Vector3 d = KtTurn(v, p - new Vector3(0f, 0f, KtHips));
            float z = (d.z + KtHips + v[KtUp]) * u;
            return new Vector3(at.X + (dir.X * d.x + side.X * d.y) * u, at.Y + (dir.Y * d.x + side.Y * d.y) * u, 0.5f * (z + Mathf.Sqrt(z * z + 60f)));  // (never under the floor)
        }

        /// HeroLean: the whole figure (and again its sword) turned, tipped and lifted by the move. False: not one of these.
        bool KtBodyLean(Player p)
        {
            var b = KtOf(p);
            if (b == null || !(b.Stepped && juiceClock - b.At < 0.3f) && DodgeK(p, out _, out _))
                return false;  // (a Dodge has its own move)
            var v = b.Now;
            float u = p.Def.BodyR / 18f * MsHeroU;
            V2.Axes(p.Aim, out V2 dir, out V2 side);
            Vector3 up = KtTurn(v, Vector3.forward);
            Vector3 z = KtArena(up, dir, side);
            M3Lean(KtArena(KtTurn(v, new Vector3(dir.X, side.X, 0f)), dir, side), KtArena(KtTurn(v, new Vector3(dir.Y, side.Y, 0f)), dir, side), z,
                new Vector3(0f, 0f, (KtHips + v[KtUp]) * u) - z * (KtHips * u));
            return true;
        }

        static Vector3 KtArena(Vector3 d, V2 dir, V2 side) => new Vector3(dir.X * d.x + side.X * d.y, dir.Y * d.x + side.Y * d.y, d.z);

        /// The sword and both arms, to WpFlush: false: the Katana as it was.
        bool KtSword(Player p, Rgba col)
        {
            var b = KtOf(p);
            if (b == null || !WpPose(p.Disp, 1f, "Katana", p))
                return false;
            var v = b.Now;
            float u = p.Def.BodyR / 18f * MsHeroU;
            V2.Axes(p.Aim, out V2 dir, out V2 side);
            Vector3 hand = KtV(v, KtHand), x = KtWay(v[KtBlade], v[KtBlade + 1]), o = hand - x * 4.5f, left = Vector3.Lerp(KtV(v, KtLeft), hand - x * 7f, v[KtGrip]);
            // its edge the way it cuts; at rest, down
            var was = b.Was;
            float t = juiceClock;
            KtShown(b, t - 0.012f, was);
            Vector3 cut = KtUnturn(v, KtTurn(v, hand + x * KtLong) - KtTurn(was, KtV(was, KtHand) + KtWay(was[KtBlade], was[KtBlade + 1]) * KtLong));
            Vector3 edge = Vector3.Lerp(new Vector3(0f, 0f, -1f), cut.normalized, Mathf.Clamp01(cut.magnitude / 5f));
            Vector3 y = Vector3.Cross(Vector3.forward, x).normalized, z = Vector3.Cross(x, y);
            float roll = Mathf.Atan2(-Vector3.Dot(edge, z), -Vector3.Dot(edge, y));
            float lit = Mathf.Clamp01(v[KtCut]);
            wpHot = lit > 0.4f ? col.Mix(Rgba.White, 0.35f).WithAlpha(1f) : default(Rgba);
            KtPart("KatanaBlade", o + x * 12.5f, x, roll, KtLong / 100f, u, dir, side);
            wpHot = default(Rgba);
            KtPart("Katana", o, x, roll, 1f, u, dir, side);
            KtArm(1, hand, x, u, dir, side);
            KtArm(-1, left, v[KtGrip] > 0.5f ? x : Vector3.Lerp(new Vector3(-0.93f, -0.15f, -0.33f), x, v[KtGrip]).normalized, u, dir, side);
            ktSaya = p.Id;
            WpDone();
            return true;
        }
        int ktSaya = -1;  // whose scabbard goes with the parts waiting (WpFlush)

        void KtPart(string part, Vector3 at, Vector3 x, float roll, float sx, float u, V2 dir, V2 side)
        {
            var g = WpFind(part, wpP.Kit);
            if (g != null)
                wpItems.Add(new WpItem { G = g, At = KtArena(new Vector3(at.x, at.y, at.z - MsHeldZ), dir, side) * u, X = KtArena(x, dir, side), Roll = roll, Px = u, Sx = sx, A = 1f, Tint = Rgba.White, Hot = wpHot });
        }

        void KtArm(int s, Vector3 at, Vector3 x, float u, V2 dir, V2 side) =>
            wpItems.Add(new WpItem { Arm = s, At = KtArena(new Vector3(at.x, at.y, at.z - MsHeldZ), dir, side) * u, X = KtArena(x, dir, side), A = 1f, Px = 1f, Sx = 1f, Tint = Rgba.White });

        /// WpFlush, among the figure's parts: the scabbard through its belt, lacquer with a gold mouth and tip.
        void KtScabbard(Player p)
        {
            if (ktSaya != p.Id)
                return;
            ktSaya = -1;
            var b = KtOf(p);
            if (b == null)
                return;
            float down = b.Now[KtCrouch] * 0.6f, w = b.Now[KtTwist] * 0.4f * Mathf.Deg2Rad;
            Vector3 d = new Vector3(-0.93f, -0.15f, -0.33f), m = new Vector3(6f, -9.5f, 19f - (b.Style == 1 ? 0f : down));
            if (b.Style != 1)
            {
                d = new Vector3(-0.8f * Mathf.Cos(w), -0.3f - 0.4f * Mathf.Sin(w), -0.42f).normalized;
                m = new Vector3(3f, -9f, 19f - down);
            }
            Rgba lacquer = new Rgba(0.1f, 0.1f, 0.15f), gold = new Rgba(0.84f, 0.65f, 0.32f);
            msGloss = 0.9f;
            MsLimb(m, m + d * (KtLong - 2f), 2.1f, 1.5f, lacquer, 8);
            MsLimb(m - d * 0.6f, m + d * 1.6f, 2.5f, 2.5f, gold, 8);
            MsLimb(m + d * (KtLong - 5f), m + d * (KtLong - 1.4f), 1.9f, 1.6f, gold, 8);
            MsLimb(m + d * 8f, m + d * 11f, 2.5f, 2.4f, p.Def.Color.Darkened(0.2f), 8);  // (its cord, in the role's colour)
            msGloss = 0.25f;
        }

        // --- The light behind the blade -------------------------------------------------------------------------------------------

        const float KtLife = 0.24f;
        static readonly Rgba KtInkCol = new Rgba(0.035f, 0.04f, 0.075f);

        void KtShed(KtBody b, float t)
        {
            int n = b.Path.Count;
            if (n < 3)
                return;
            var q = b.Path[n - 1];
            Vector3 v = (q.Tip - b.Path[n - 3].Tip) / Mathf.Max(0.002f, q.T - b.Path[n - 3].T);
            float r = Hash01(n * 1.7f + t * 91f), r2 = Hash01(n * 3.1f + t * 57f), r3 = Hash01(n * 5.3f + t * 23f);
            if (v.magnitude > 900f)
                v = v.normalized * 900f;
            b.Petals.Add(new KtPetal
            {
                At = Vector3.Lerp(q.In, q.Tip, 0.35f + 0.75f * r), V = v * (0.12f + 0.22f * r2) + new Vector3((r - 0.5f) * 60f, (r2 - 0.5f) * 60f, 20f + 50f * r3),
                T = t, Life = 0.5f + 0.5f * r3, Size = 2.9f + 2f * r2, Spin = r * 6f, Col = q.Col,
            });
        }

        /// Every swordsman's trails: `glow`: the additive pass (what shines), else the world's (what covers).
        void KtTrails(bool glow)
        {
            if (KatanaMoves == 0 || !Ef3D)
                return;
            foreach (var p in game.Players.Values)
            {
                var b = KtOf(p);
                if (b != null && b.Path.Count + b.Petals.Count > 1)
                {
                    EfBegin(p.Disp);
                    if (KatanaTrail == 1)
                        KtInk(b, glow);
                    else
                        KtMoon(b, glow, KatanaTrail == 2 ? 0.55f : 1f);
                    if (!glow)
                        KtPetals(b);
                    EfEnd();
                }
            }
        }

        /// How much of a point of the path is left: bright at the blade, gone at the tail.
        float KtLeft01(KtPath q, float life) => q.E * Mathf.Clamp01(1f - (juiceClock - q.T) / life);

        /// Moonlight: a clear film the blade leaves, brightest at its point, and beyond it a thin wind out to where the cut reaches.
        void KtMoon(KtBody b, bool glow, float much)
        {
            for (int i = 1; i < b.Path.Count; i++)
            {
                KtPath p = b.Path[i - 1], q = b.Path[i];
                float a = KtLeft01(p, KtLife), c = KtLeft01(q, KtLife);
                if (a + c < 0.01f || (q.Tip - p.Tip).sqrMagnitude < 0.01f)
                    continue;
                Rgba col = KatanaStanceCol(q.Col), hot = col.Mix(Rgba.White, 0.6f);
                Vector3 pi = Vector3.Lerp(p.Tip, p.In, 0.1f + 0.9f * a), qi = Vector3.Lerp(q.Tip, q.In, 0.1f + 0.9f * c);  // (thinner as it goes)
                Vector3 pm = Vector3.Lerp(pi, p.Tip, 0.76f), qm = Vector3.Lerp(qi, q.Tip, 0.76f);
                KtSlice(p, q);
                Vector3 P0 = EfCam(pi), Q0 = EfCam(qi), P1 = EfCam(pm), Q1 = EfCam(qm), P2 = EfCam(p.Tip), Q2 = EfCam(q.Tip);
                if (!glow)
                {
                    float k = 0.36f * much;
                    EfQuadCam(P0, Q0, Q1, P1, EfInk(col.WithAlpha(0f)), EfInk(col.WithAlpha(0f)), EfInk(col.WithAlpha(k * c)), EfInk(col.WithAlpha(k * a)));
                    EfQuadCam(P1, Q1, Q2, P2, EfInk(col.WithAlpha(k * a)), EfInk(col.WithAlpha(k * c)), EfInk(hot.WithAlpha(0.95f * much * c)), EfInk(hot.WithAlpha(0.95f * much * a)));
                    continue;
                }
                float g = 0.55f * much;
                EfQuadCam(P1, Q1, Q2, P2, EfInk(col.WithAlpha(0f)), EfInk(col.WithAlpha(0f)), EfInk(Rgba.White.WithAlpha(g * c * c)), EfInk(Rgba.White.WithAlpha(g * a * a)));
                Vector3 P3 = EfCam(p.Far), Q3 = EfCam(q.Far);
                EfQuadCam(P2, Q2, Q3, P3, EfInk(col.WithAlpha(0.18f * much * a * a)), EfInk(col.WithAlpha(0.18f * much * c * c)), EfInk(col.WithAlpha(0f)), EfInk(col.WithAlpha(0f)));
                Vector3 P4 = Vector3.Lerp(P2, P3, 0.93f), Q4 = Vector3.Lerp(Q2, Q3, 0.93f);  // (the wind's edge: how far it cuts)
                if ((q.Far - q.Tip).magnitude > 12f)
                    EfQuadCam(P4, Q4, Q3, P3, EfInk(hot.WithAlpha(0.6f * much * a * a)), EfInk(hot.WithAlpha(0.6f * much * c * c)), EfInk(col.WithAlpha(0f)), EfInk(col.WithAlpha(0f)));
            }
        }

        const int KtHairs = 9;

        /// Ink: a loaded brush: solid at the blade, its hairs parting as it dries, a line of the stance's light along its edge.
        void KtInk(KtBody b, bool glow)
        {
            const float life = KtLife * 0.8f, from = 0.48f;  // (a stroke of its outer half: what's under it still shows)
            for (int i = 1; i < b.Path.Count; i++)
            {
                KtPath p = b.Path[i - 1], q = b.Path[i];
                float a = KtLeft01(p, life), c = KtLeft01(q, life);
                if (a + c < 0.01f || (q.Tip - p.Tip).sqrMagnitude < 0.01f)
                    continue;
                Rgba col = KatanaStanceCol(q.Col);
                bool wide = (q.Far - q.Tip).magnitude > 12f;
                Vector3 pf = wide ? Vector3.Lerp(p.Tip, p.Far, 0.3f) : p.Far, qf = wide ? Vector3.Lerp(q.Tip, q.Far, 0.3f) : q.Far;
                KtSlice(p, q);
                if (!glow)
                {
                    for (int k = 0; k < KtHairs; k++)
                    {
                        float dry = Hash01(k * 7.31f + q.Col * 3.3f) * 0.45f + 0.5f * (1f - (float)k / KtHairs), pa = Mathf.Clamp01((a - dry) * 5f), qa = Mathf.Clamp01((c - dry) * 5f);
                        if (pa + qa < 0.02f)
                            continue;
                        float u0 = from + (1f - from) * k / KtHairs, u1 = from + (1f - from) * (k + 1.06f) / KtHairs;
                        EfQuadCam(EfCam(Vector3.Lerp(p.In, pf, u0)), EfCam(Vector3.Lerp(q.In, qf, u0)), EfCam(Vector3.Lerp(q.In, qf, u1)), EfCam(Vector3.Lerp(p.In, pf, u1)),
                            EfInk(KtInkCol.WithAlpha(0.94f * pa)), EfInk(KtInkCol.WithAlpha(0.94f * qa)), EfInk(KtInkCol.WithAlpha(0.94f * qa)), EfInk(KtInkCol.WithAlpha(0.94f * pa)));
                    }
                    Vector3 p1 = Vector3.Lerp(p.In, pf, 0.93f), q1 = Vector3.Lerp(q.In, qf, 0.93f);
                    Rgba rim = col.Mix(Rgba.White, 0.5f);
                    EfQuadCam(EfCam(p1), EfCam(q1), EfCam(qf), EfCam(pf), EfInk(rim.WithAlpha(a)), EfInk(rim.WithAlpha(c)), EfInk(rim.WithAlpha(c)), EfInk(rim.WithAlpha(a)));
                    continue;
                }
                Vector3 g0 = Vector3.Lerp(p.In, pf, 0.86f), g1 = Vector3.Lerp(q.In, qf, 0.86f), h0 = Vector3.Lerp(p.In, pf, 1.05f), h1 = Vector3.Lerp(q.In, qf, 1.05f);
                EfQuadCam(EfCam(g0), EfCam(g1), EfCam(h1), EfCam(h0), EfInk(col.WithAlpha(0f)), EfInk(col.WithAlpha(0f)), EfInk(col.WithAlpha(0.5f * c)), EfInk(col.WithAlpha(0.5f * a)));
            }
        }

        void KtSlice(KtPath p, KtPath q)
        {
            Vector3 m = (p.Tip + q.Tip + p.In + q.In) * 0.25f;
            EfSliceAt(new V2(m.x, m.y));
        }

        /// The petals it sheds: cherry in Senbon, frost in Hayate, turning over as they fall.
        void KtPetals(KtBody b)
        {
            foreach (var q in b.Petals)
            {
                float age = juiceClock - q.T, a = Mathf.Clamp01((q.Life - age) / 0.2f), s = q.Spin + age * (6f + q.Spin);
                Rgba col = KatanaStanceCol(q.Col).Mix(Rgba.White, 0.1f + 0.4f * Mathf.Abs(Mathf.Sin(s)));
                Vector3 x = new Vector3(Mathf.Cos(s), Mathf.Sin(s * 0.7f), 0.5f * Mathf.Sin(s)).normalized * q.Size, y = Vector3.Cross(x.normalized, new Vector3(Mathf.Sin(s * 1.3f), 0.4f, 0.8f)).normalized * (q.Size * 0.7f);
                EfSliceAt(new V2(q.At.x, q.At.y));
                Color ink = EfInk(col.WithAlpha(a)), tip = EfInk(col.Mix(Rgba.White, 0.5f).WithAlpha(a));
                Vector3 l = EfCam(q.At - x), r = EfCam(q.At + x * 0.62f);  // (its stem, and the notch between its two lobes)
                for (int m = -1; m <= 1; m += 2)
                {
                    Vector3 wide = EfCam(q.At + x * 0.2f + y * m), lobe = EfCam(q.At + x + y * (0.55f * m));
                    EfTriCam(l, wide, lobe, ink, tip, tip);
                    EfTriCam(l, lobe, r, ink, tip, tip);
                }
            }
        }

        /// One of Senbon's slashes, standing in the air: aslant, one end high, a thin bowed cut that opens and goes.
        void KtSlash(Effect fx)
        {
            float al = 1f - Mathf.Clamp01((fx.T - 0.05f) / Mathf.Max(0.01f, fx.Dur - 0.05f)), grow = EaseOut3(Mathf.Clamp01(fx.T / 0.06f));
            if (al <= 0f)
                return;
            float slope = Hash01(fx.Pos.X * 0.37f + fx.Pos.Y * 0.19f) < 0.5f ? 1f : -1f, z = 24f + 8f * (Hash01(fx.Pos2.X * 0.53f) - 0.5f), high = 15f * slope;
            Vector3 a = EfV(fx.Pos, z - high), b = EfV(fx.Pos2, z + high);
            EfBegin((fx.Pos + fx.Pos2) * 0.5f);
            EfSliceAt((fx.Pos + fx.Pos2) * 0.5f);
            Vector3 w = EfAcross(b - a);
            const int n = 14;
            float bow = 9f * slope, wide = 3.4f * al * al + 0.5f, w0 = 0f;
            Vector3 p0 = Vector3.zero;
            for (int i = 0; i <= n; i++)
            {
                float u = (float)i / n * grow, s = Mathf.Sin(u * MathX.Pi), w1 = wide * Mathf.Pow(s, 1.4f);
                Vector3 p1 = EfCam(Vector3.Lerp(a, b, u)) + w * (bow * s);
                if (i > 0)
                {
                    Color hot = EfInk(Rgba.White.WithAlpha(al)), rose = EfInk(fx.Color.WithAlpha(0.8f * al)), none = EfInk(fx.Color.WithAlpha(0f));
                    EfQuadCam(p0 - w * (w0 * 3f), p1 - w * (w1 * 3f), p1, p0, none, none, rose, rose);
                    EfQuadCam(p0, p1, p1 + w * (w1 * 3f), p0 + w * (w0 * 3f), rose, rose, none, none);
                    EfQuadCam(p0 - w * (w0 * 0.5f), p1 - w * (w1 * 0.5f), p1 + w * (w1 * 0.5f), p0 + w * (w0 * 0.5f), hot, hot, hot, hot);
                }
                p0 = p1; w0 = w1;
            }
            EfEnd();
        }
    }
}
