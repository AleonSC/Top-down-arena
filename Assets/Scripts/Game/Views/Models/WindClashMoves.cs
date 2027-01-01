using System.Collections.Generic;
using UnityEngine;

namespace Arena
{
    /// Wind Clash's moves on the figure (Docs/WindClashRework.md), played by the casting figure (SpellMoves.cs; its letters: SpellClips.cs). Each line is timed to
    /// Core/WindClashMotion.cs's blows and has no poses at 0: a move goes on from wherever the last one left off (WgLay), so the chains run without a seam.
    public partial class ArenaApp
    {
        /// How it stands in each stance: Gust tall and side on, one palm out ahead; Whirl low and wide, a ball of air between the hands.
        static readonly KtClip[] WgGuards =
        {
            new KtClip("h 7 11 27|l 20 -5 35|b -8 40|B 1 1|w 20|y 0|p 0|r 0|u 0|c 3|n 3|s 0|g 2|R -8 8 0|L 9 -6 0|e .25|E .25"),
            new KtClip("h 14 3 37|l 14 -2 19|b -8 40|B 2 0|w -8|y 0|p 0|r 0|u 0|c 9|n 10|s 0|g 2|R 2 11 0|L 1 -11 0|e .5|E .5"),
        };

        static readonly Dictionary<WcMove, string> WgBodies = new Dictionary<WcMove, string>
        {
            // both palms in turn, the left behind the right
            [WcMove.TwinPalms] = "h .05 0 12 27,.085 28 3 32,.16 26 3 32,.23 2 12 26,.46 7 11 27|l .05 20 -6 34,.09 2 -12 27,.19 2 -12 27,.24 28 -3 32,.33 27 -3 32,.46 20 -5 35|B .05 1 1,.1 1 3,.18 1 3,.23 3 1,.46 1 1"
                + "|w .05 34,.09 -36,.17 -32,.24 36,.34 32,.46 20|n .05 -2,.09 22,.17 12,.24 24,.34 18,.46 3|c .05 5,.09 9,.17 6,.24 10,.46 3|s .09 -4,.24 4,.46 0"
                + "|R .03 -8 8 0,.07 4 9 5,.1 13 8 0,.19 13 8 0,.3 -7 8 0|L .05 8 -6 0,.18 -8 -7 0,.22 4 -8 5,.25 13 -7 0,.46 9 -6 0|e .03 .3,.07 1,.13 1,.2 .2|E .17 .2,.21 1,.3 1,.42 .25",
            // right round on one foot, the other leg the blade
            [WcMove.ScytheKick] = "y .07 54,.13 30,.2 -60,.29 -190,.4 -330,.54 -360|h .07 4 20 30,.17 -6 20 34,.3 -2 22 30,.54 7 11 27|l .07 16 -12 32,.17 4 -22 36,.3 10 -18 32,.54 20 -5 35|F .07 2,.45 2,.54 1"
                + "|w .07 24,.18 -20,.32 -8,.54 20|n .07 8,.17 -14,.3 4,.54 3|r .07 0,.17 -10,.3 0|s .16 -6,.34 0|c .07 9,.14 2,.3 7,.54 3|u .07 0,.15 7,.25 6,.33 0"
                + "|R .07 -10 9 0,.12 8 12 14,.17 27 5 23,.23 26 2 20,.3 8 8 8,.37 -6 9 0,.54 -8 8 0|L .1 6 -5 0,.34 -2 -6 0,.54 9 -6 0|Q .05 .3,.12 1,.3 1,.44 .25",
            // scooped up off the floor
            [WcMove.Updraft] = "H .09 14 11 10,.14 20 11 9,.2 22 11 36,.27 12 15 57,.42 10 16 58,.64 10 11 32|l .09 14 -11 10,.14 20 -11 9,.2 22 -11 36,.27 12 -15 57,.42 10 -16 58,.64 20 -5 35|F .1 0,.45 0,.64 1"
                + "|w .1 0,.45 0,.64 20|n .1 36,.15 34,.25 -12,.42 -12,.64 3|c .1 13,.15 13,.24 0,.42 0,.64 3|g .1 -6,.26 24,.44 20,.64 2|u .16 0,.27 6,.36 5,.44 0|R .1 -2 9 0,.64 -8 8 0|L .1 8 -8 0,.64 9 -6 0"
                + "|Q .08 .5,.14 1,.4 1,.58 .25",
            // wound up at the hip, both palms at once, then rocked back
            [WcMove.PointBlank] = "h .12 2 15 24,.2 -7 17 23,.33 -8 17 23,.39 27 5 32,.62 26 5 32,1 7 11 27|l .12 8 6 30,.2 -4 9 32,.33 -5 9 32,.39 27 -5 32,.62 26 -5 32,1 20 -5 35|F .12 3,.34 3,.38 1,1 1"
                + "|w .12 34,.2 50,.33 54,.4 -6,.62 -4,1 20|n .12 2,.33 -4,.4 38,.62 32,1 3|c .12 9,.33 12,.4 12,.62 11,1 3|s .2 7,.33 8,.4 0|g .4 6,1 2"
                + "|R .2 -12 9 0,.34 -14 9 0,.4 -15 9 0,.66 -14 9 0,.84 -8 8 0|L .2 6 -7 0,.33 5 -7 0,.37 12 -7 5,.4 18 -7 0,.66 15 -7 0,.84 9 -6 0|Q .1 .5,.2 1,.56 1,.8 .25",
            // thrown out, and hauled in past its hips
            [WcMove.DragWind] = "h .09 27 11 33,.15 27 9 33,.24 8 17 28,.31 -8 19 25,.4 -6 18 26,.56 14 3 37|l .09 26 -12 32,.15 27 -10 32,.24 12 -14 30,.31 -4 -17 26,.4 -2 -16 26,.56 14 -2 19|F .1 1,.16 -1,.38 -1,.5 2"
                + "|w .09 -6,.16 0,.31 10,.56 -8|n .09 30,.15 32,.3 -14,.4 -10,.56 10|c .09 7,.16 9,.3 13,.4 12,.56 9|R .2 0 11 0,.3 -11 11 0,.4 -11 11 0,.54 2 11 0|L .08 12 -9 0,.4 12 -9 0,.54 1 -11 0"
                + "|Q .08 1,.34 1,.48 .5",
            // twice round with the arms out
            [WcMove.WindWheel] = "y .08 -36,.2 60,.34 280,.48 480,.62 690,.76 720|h .08 10 -6 30,.18 4 30 30,.6 4 30 26,.76 14 3 37|l .08 10 8 24,.18 2 -30 24,.6 2 -30 30,.76 14 -2 19|F .08 3,.18 2,.6 2"
                + "|w .08 -22,.2 8,.6 8,.76 -8|n .08 16,.2 4,.6 6,.76 10|c .08 13,.2 6,.45 8,.62 12,.76 9|u .14 0,.26 4,.5 4,.6 0|R .1 4 11 0,.2 2 8 4,.4 2 7 4,.6 4 12 0"
                + "|L .1 -2 -11 0,.2 -4 -8 3,.4 -4 -7 3,.6 -2 -12 0|Q .08 .6,.14 1,.6 1,.72 .5",
            // wound between the hands, thrown down, and stirred from above
            [WcMove.Twister] = "h .07 20 -2 24,.13 16 5 40,.19 27 4 26,.27 24 6 40,.36 12 14 55,.46 6 20 54,.56 14 12 57,.66 7 20 54,.76 14 12 57,.84 20 10 34,1 14 3 37"
                + "|l .07 16 5 42,.13 20 -3 22,.19 27 -4 24,.27 24 -8 30,.4 20 -14 28,.8 20 -14 26,1 14 -2 19|B .07 3 3,.19 1 1,.36 0 1,.78 0 1,.88 2 0|w .07 -14,.13 14,.19 0,.36 12,.5 4,.64 14,.8 -6,1 -8"
                + "|n .1 14,.19 26,.36 -2,.76 -2,.86 18,1 10|c .1 12,.19 11,.36 5,.76 5,.86 11,1 9|g .19 0,.38 12,.76 12,.88 0|s .46 4,.56 -3,.66 4,.76 -3,.88 0|R .19 -6 10 0,.8 -6 10 0,.98 2 11 0"
                + "|L .19 9 -9 0,.8 9 -9 0,.98 1 -11 0|e .05 .7,.14 1,.84 1,.96 .5|E .05 .7,.14 1,.34 .4",
            // up on its own wind, and down on both palms
            [WcMove.Downburst] = "h .1 8 18 8,.16 4 22 10,.27 6 24 44,.42 2 20 60,.5 2 20 60,.57 21 12 8,.78 20 12 8,1.12 14 3 37"
                + "|l .1 8 -18 8,.16 4 -22 10,.27 6 -24 44,.42 2 -20 60,.5 2 -20 60,.57 21 -12 8,.78 20 -12 8,1.12 14 -2 19|F .1 2,.3 0,.5 0,.56 2,.8 2|w .1 0,.9 0|y .16 0,.5 360"
                + "|n .1 24,.2 -4,.42 -14,.5 -18,.58 44,.78 40,1.12 10|c .1 14,.2 2,.42 2,.5 0,.58 14,.78 13,1.12 9|g .2 14,.5 20,.58 -6,1 2|u .14 0,.24 24,.36 39,.48 40,.565 0"
                + "|R .14 2 10 0,.28 -4 8 4,.46 2 8 9,.57 8 11 0,.8 8 11 0,1.05 2 11 0|L .14 1 -10 0,.28 3 -8 2,.46 -3 -8 8,.57 -9 -11 0,.8 -9 -11 0,1.05 1 -11 0|Q .08 1,.74 1,1 .5",
            // a run and a spin through them
            [WcMove.Tailwind] = "h .12 -6 15 22,.19 10 20 30,.38 6 26 32,.5 -8 22 30,.66 10 10 36,.84 14 3 37|l .12 2 -12 22,.19 -8 -24 32,.38 2 -28 32,.5 16 -14 26,.66 16 -6 20,.84 14 -2 19|F .12 2,.5 2"
                + "|B .12 2 2,.56 2 2,.8 2 0|y .16 0,.24 60,.42 540,.56 720,.84 720|w .12 24,.24 0,.84 -8|n .12 20,.2 26,.42 6,.84 10|c .12 13,.2 3,.38 4,.48 13,.84 9|u .14 0,.24 15,.34 14,.44 0"
                + "|R .14 -10 8 0,.22 -12 5 8,.38 4 6 7,.46 4 11 0,.84 2 11 0|L .14 10 -6 0,.22 6 -5 9,.38 -4 -6 7,.46 -3 -11 0,.84 1 -11 0|Q .1 1,.6 1,.78 .5",
            // the arms flung wide, and together
            [WcMove.Thunderclap] = "h .1 8 26 30,.2 -8 32 38,.27 -8 33 39,.31 25 1.5 34,.5 24 2 34,.62 18 12 32,.86 7 11 27|l .1 8 -26 30,.2 -8 -32 38,.27 -8 -33 39,.31 25 -1.5 34,.5 24 -2 34,.62 22 -9 34,.86 20 -5 35"
                + "|F .1 1,.27 1,.3 3,.5 3,.66 1|w .1 0,.5 0,.86 20|n .1 2,.2 -16,.27 -20,.32 32,.5 26,.86 3|c .1 6,.2 1,.27 0,.32 11,.5 10,.86 3|g .2 18,.28 20,.32 -2|u .1 0,.22 8,.27 7,.32 0"
                + "|R .2 -2 10 0,.32 -10 10 0,.5 -10 10 0,.7 -8 8 0|L .1 2 -10 0,.24 8 -9 7,.32 13 -9 0,.5 13 -9 0,.7 9 -6 0|Q .08 1,.5 1,.7 .25",
        };
        static readonly Dictionary<WcMove, KtClip> wgClips = new Dictionary<WcMove, KtClip>();

        static KtClip WgClip(WcMove m)
        {
            if (!wgClips.TryGetValue(m, out var c))
                wgClips[m] = c = new KtClip(CmBoth(WgBodies[m]));
            return c;
        }

        const float WgEase = 0.14f;  // s: what a move has nothing for, back to the guard

        /// `c` laid on from where the figure is: what it has nothing for eases to the guard `g`.
        static KtClip WgLay(float[] now, KtClip c, KtClip g)
        {
            var lay = new KtClip("") { End = c.End };
            for (int i = 0; i < KtN; i++)
            {
                var from = c.T[i] != null ? c : g;
                if (from.T[i] == null)
                    continue;
                float at = now[i];
                if (i == KtYaw || i == KtPitch || i == KtRoll)
                    at -= 360f * Mathf.Round((at - from.V[i][0]) / 360f);
                lay.T[i] = new List<float> { 0f };
                lay.V[i] = new List<float> { at };
                if (from == c)
                {
                    lay.T[i].AddRange(c.T[i]);
                    lay.V[i].AddRange(c.V[i]);
                }
                else
                {
                    lay.T[i].Add(WgEase);
                    lay.V[i].Add(g.V[i][0]);
                }
            }
            return lay;
        }

        /// CmWatch: the move `p` has just begun, or is taken back by the parry.
        void WgWatch(Player p, CmBody b, bool fresh)
        {
            var fx = WgPlaying(p, out var m);
            if (fx == null && p.Parrying && b.Wind != null && !b.Cast)
                b.Clip = null;
            if (fx == null || fx == b.Wind)
                return;
            bool first = b.Wind == null && fresh;  // (it has only just come on screen)
            b.Wind = fx;
            if (first && fx.T > 0.1f)
                return;
            CmPlay(b, WgLay(b.Now, WgClip(m.Id), WgGuards[m.Stance]), CmEl.Wind, CmMove.None, fx.T, false, 0.2f);
            if (b.Wind == fx && b.Clip != null && !b.Cast)
                b.Rate = WgRate(fx, m);
        }

        /// Standing still it has the stance's feet, too.
        static bool WgStands(Player p, V2 walked, float dt) => p.Weapon.Id == WeaponId.WindClash && walked.Length < 12f * Mathf.Max(dt, 0.001f);
    }
}
