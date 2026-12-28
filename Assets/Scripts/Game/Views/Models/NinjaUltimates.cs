using System.Collections.Generic;
using UnityEngine;

namespace Arena
{
    /// MOCK-UP, off in the game (NjUltLook null) until the owner has picked: what the Ninja's body does with the nine ultimates that have no move yet
    /// (Docs/NinjaMoves3D.md), two looks each. NinjaMoves.cs plays them; Tools/Preview/ninja.sh shows them (a show ending in @A or @B).
    public partial class ArenaApp
    {
        internal static string NjUltLook;  // null: none; "A" or "B"
        static int NjUltI => NjUltLook == "B" ? 1 : 0;

        /// Each ultimate's cast, looks A and B.
        static readonly Dictionary<AbilityId, NjMove[]> NjUlts = new Dictionary<AbilityId, NjMove[]>
        {
            [AbilityId.HundredPaperCranes] = new NjMove[]
            {
                // folded at the chest, let up out of both palms, turning with them; then an arm sends them
                "e 0 0,.03 1,1.2 1,1.32 0|h 0 12 3 30,.06 13 1.5 32,.12 12 6 28,.18 13 1 33,.24 12 6 28,.3 12 1.5 31,.46 4 20 46,.6 -1 25 42,.9 -2 23 44,1.02 26 3 32,1.18 25 3 32,1.34 -11 15 27|b 0 160 25"
                    + "|l 0 12 -3 28,.06 13 -1 30,.12 12 -5 33,.18 13 -1.5 28,.24 12 -5 33,.3 12 -1.5 29,.46 4 -20 46,.6 -1 -25 42,.9 -2 -23 44,1.02 -10 -16 24,1.18 -10 -15 24,1.34 15 -9 6"
                    + "|y 0 0,.42 0,.95 360|u .4 0,.6 7,.9 7,1.02 0|c 0 4,.3 6,.5 -1,.9 -1,1.02 9,1.34 8|n 0 22,.3 26,.46 -8,.9 -6,1.02 36,1.18 34,1.34 44|w 0 0,.9 10,1.02 -28,1.34 24|s 0 0,1.2 0,1.34 -6"
                    + "|R 0 -6 7 0,.46 -3 4 2,.9 -3 4 2,1.02 -13 7 0,1.2 -12 7 0,1.34 -11 8 0|L 0 6 -6 0,.46 5 -4 6,.9 5 -4 6,1.02 14 -6 0,1.2 13 -6 0,1.34 9 -8 0",
                // a crane itself: on one leg, three beats of its wings, up, and down over them
                "e 0 0,.03 1,1.24 1,1.36 0|h 0 4 22 20,.12 -2 24 48,.26 5 22 18,.4 -2 24 48,.54 5 22 18,.7 -2 24 49,.92 -4 22 53,1.04 12 20 20,1.2 10 19 20,1.38 -11 15 27|b 0 160 25"
                    + "|l 0 4 -22 20,.12 -2 -24 48,.26 5 -22 18,.4 -2 -24 48,.54 5 -22 18,.7 -2 -24 49,.92 -4 -22 53,1.04 12 -20 20,1.2 10 -19 20,1.38 15 -9 6"
                    + "|u 0 0,.12 1,.26 5,.4 2,.54 8,.7 5,.92 14,1.04 0|c 0 2,.12 3,.26 -2,.4 1,.54 -2,.92 -3,1.04 10,1.2 9,1.38 8|n 0 10,.12 -8,.26 16,.4 -8,.54 16,.7 -8,.92 -14,1.04 38,1.2 34,1.38 44|w 0 0,1.2 0,1.38 24|s 0 0,1.2 0,1.38 -6"
                    + "|R 0 0 1.5 0,.7 0 1.5 0,.92 -4 2 0,1.04 -10 7 0,1.2 -10 7 0,1.38 -11 8 0|L 0 6 -4 9,.54 6 -4 11,.92 8 -4 12,1.04 12 -7 0,1.2 12 -7 0,1.38 9 -8 0",
            },
            [AbilityId.OniMask] = new NjMove[]
            {
                // a hand up for the mask, dragged down over the face; then the roar
                "e 0 0,.02 1,.95 1,1.07 0|h 0 4 12 42,.07 8 7 57,.14 10 5 55,.3 15 2 33,.38 15 2 30,.46 5 25 36,.52 4 25 33,.58 5 25 36,.64 4 25 33,.7 5 25 36,.9 4 24 33,1.08 -11 15 27|b 0 160 25"
                    + "|l 0 -6 -14 22,.14 -8 -15 20,.38 -6 -14 18,.46 5 -25 36,.52 4 -25 33,.58 5 -25 36,.64 4 -25 33,.7 5 -25 36,.9 4 -24 33,1.08 15 -9 6"
                    + "|c 0 1,.14 -1,.3 7,.38 10,.46 5,.9 6,1.08 8|n 0 4,.14 -14,.3 32,.38 40,.46 -20,.52 -14,.58 -21,.64 -14,.7 -20,.9 -10,1.08 44|w 0 14,.14 22,.3 -8,.46 0,.9 0,1.08 24|s 0 0,.9 0,1.08 -6"
                    + "|R 0 -7 8 0,.3 -6 9 0,.44 -5 14 0,.9 -5 14 0,1.08 -11 8 0|L 0 6 -7 0,.3 7 -8 0,.44 5 -14 0,.9 5 -14 0,1.08 9 -8 0",
                // on a knee, the face in both hands; then up and out of it, hunched, claws spread
                "e 0 0,.02 1,1.05 1,1.17 0|h 0 11 8 27,.09 14 5 25,.36 14 5 24,.45 16 22 42,.56 21 18 20,.8 20 19 17,1 19 18 18,1.18 -11 15 27|b 0 160 25"
                    + "|l 0 11 -8 27,.09 14 -5 25,.36 14 -5 24,.45 16 -22 42,.56 21 -18 20,.8 20 -19 17,1 19 -18 18,1.18 15 -9 6"
                    + "|u .36 0,.46 9,.56 0|c 0 4,.09 12,.36 12.5,.46 -1,.56 10,1 9,1.18 8|n 0 12,.09 40,.36 48,.46 -14,.56 52,1 48,1.18 44|w 0 0,1 0,1.18 24|s 0 0,.56 0,.68 5,.8 -5,.92 4,1 0,1.18 -6"
                    + "|R 0 -7 6 0,.09 -11 5 0,.36 -11 5 0,.46 -5 8 5,.56 -7 15 0,1 -7 15 0,1.18 -11 8 0|L 0 6 -6 0,.09 7 -6 0,.36 7 -6 0,.46 4 -8 5,.56 8 -14 0,1 8 -14 0,1.18 9 -8 0",
            },
            [AbilityId.ForbiddenPath] = new NjMove[]
            {
                // the seal, then it throws itself down on all fours
                "e 0 0,.02 1|h 0 11 3 32,.05 12 1.5 36,.15 12 1.5 36,.23 8 12 46,.32 20 10 5,.42 21 11 3|b 0 160 25|l 0 11 -3 32,.05 12 -1.5 36,.15 12 -1.5 36,.23 8 -12 46,.32 19 -10 5,.42 20 -11 3|g 0 2,.15 2,.17 0"
                    + "|u .15 0,.23 7,.32 0|c 0 4,.15 7,.23 -2,.32 10,.42 8|n 0 12,.15 20,.23 -18,.32 76,.37 62,.42 70|w 0 0|s 0 0|R 0 -7 7 0,.23 -7 6 2,.32 -14 8 0|L 0 6 -7 0,.23 -4 -6 4,.32 -11 -8 0",
                // folded up on itself; then torn open off the floor, head back
                "e 0 0,.02 1|h 0 11 -4 32,.06 8 -8 31,.2 7 -9 31,.28 14 22 38,.33 5 26 30,.45 1 25 23|b 0 160 25|l 0 11 4 28,.06 8 8 27,.2 7 9 27,.28 14 -22 38,.33 5 -26 30,.45 1 -25 23"
                    + "|u .2 0,.31 8,.45 10|c 0 6,.06 11,.2 12,.28 -1,.45 -2|n 0 26,.06 48,.2 56,.28 -20,.45 -34|w 0 0|s 0 0|R 0 -6 8 0,.2 -6 8 0,.31 -6 4 -1,.45 -8 3 0|L 0 5 -8 0,.2 5 -8 0,.31 -2 -4 1,.45 -5 -4 2",
            },
            [AbilityId.DragonsDogma] = new NjMove[]
            {
                // both hands at the hip, then thrust out as its jaws, braced behind it till the tail is out
                "e 0 0,.02 1,1.12 1,1.25 0|h 0 -6 14 24,.05 -9 13 24,.13 24 3 35,.2 20 4 36,.27 24 3 35,.34 20 4 36,.41 24 3 35,.48 21 4 36,.55 23 3 35,.7 22 4 35,.9 22 3 34,1.08 10 18 26,1.27 -8 19 33|b 0 150 40"
                    + "|l 0 -8 8 17,.05 -10 8 17,.13 24 -3 22,.2 20 -4 21,.27 24 -3 22,.34 20 -4 21,.41 24 -3 22,.48 21 -4 21,.55 23 -3 22,.7 22 -4 22,.9 22 -3 23,1.08 14 -16 24,1.27 20 -4 26"
                    + "|c 0 8,.05 10.5,.13 9,.2 10,.27 9,.34 10,.41 9,.9 8.5,1.27 7|n 0 8,.05 0,.13 30,.2 20,.27 27,.34 19,.41 25,.55 20,.9 18,1.27 12|w 0 40,.05 52,.13 0,.9 0,1.27 44|s 0 0,1.1 0,1.27 -4"
                    + "|R 0 -10 11 0,.13 -15 9 0,.5 -17 9 0,.9 -17 9 0,1.27 -14 8 0|L 0 8 -10 0,.13 13 -9 0,.5 11 -9 0,.9 11 -9 0,1.27 12 -6 0",
                // up with it: a fist from the floor through the roof, turning; down on a knee
                "e 0 0,.02 1,1.2 1,1.32 0|h 0 6 14 14,.06 8 13 9,.16 14 5 44,.24 5 7 58,.58 4 8 58,.72 8 13 38,.8 15 12 5,1.08 15 12 5,1.34 -8 19 33|b 0 150 40|l 0 12 -10 26,.06 14 -8 24,.16 -8 -15 20,.58 -7 -15 18,.8 -12 -20 32,1.08 -11 -20 30,1.34 20 -4 26"
                    + "|y 0 0,.07 -36,.62 360|u .06 0,.2 18,.4 26,.6 18,.79 0|c 0 7,.06 12.5,.16 -1,.6 -2,.7 0,.8 12.5,1.08 12,1.34 7|n 0 30,.06 46,.2 -14,.58 -8,.8 50,1.08 46,1.34 12|w 0 20,.06 36,.2 -24,.58 -14,.8 0,1.08 0,1.34 44|s 0 0,1.1 0,1.34 -4"
                    + "|R 0 -6 11 0,.2 -4 5 1,.58 -4 5 1,.8 -11 9 0,1.08 -11 9 0,1.34 -14 8 0|L 0 7 -10 0,.2 6 -5 9,.58 6 -5 9,.8 9 -9 0,1.08 9 -9 0,1.34 12 -6 0",
            },
            [AbilityId.SpiritAvatar] = new NjMove[]
            {
                // palms to the floor, and the giant hauled up out of it; then hands on a brush of its own (NjKeeps)
                "e 0 0,.03 1|h 0 8 15 16,.1 12 14 8,.28 12 14 9,.5 14 18 26,.72 5 20 52,.86 3 20 54,1.08 17 9 27|b 0 150 40|l 0 8 -15 16,.1 12 -14 8,.28 12 -14 9,.5 14 -18 26,.72 5 -20 52,.86 3 -20 54,1.08 21 1 23"
                    + "|c 0 8,.1 12.5,.28 12.5,.72 3,.86 3,1.08 8|n 0 20,.1 50,.28 48,.5 20,.72 -16,.86 -16,1.08 16|w 0 0,.86 0,1.08 10|s 0 0|R 0 -2 15 0,1.08 -6 14 0|L 0 -2 -15 0,1.08 8 -13 0",
                // hands together, off the floor as it rises round them (NjKeeps)
                "e 0 0,.03 1|h 0 11 4 28,.08 11 1.5 33|b 0 90 80|l 0 11 -4 28,.08 11 -1.5 33|g 0 2|u .15 0,.75 11,1 9|c 0 6,.12 9,.4 0|n 0 14,.15 34,.6 -4,1 8|w 0 0|s 0 0|R 0 -3 7 0,.15 -3 7 0,.6 -3 3 -2|L 0 3 -7 0,.15 3 -7 0,.6 3 -3 3",
            },
            [AbilityId.FiveShadowGong] = new NjMove[]
            {
                // the mallet off its back, wound right round, and a step into it
                "e 0 0,.03 1,1.42 1,1.52 0|h 0 -2 12 40,.16 -7 9 42,.36 8 11 36,.58 -5 18 32,.83 -10 17 33,.95 23 3 29,1.03 16 -13 27,1.12 7 -20 29,1.3 6 -18 32,1.54 -8 19 33|b 0 150 60,.16 150 75,.36 60 85,.58 140 40,.83 172 22,.95 0 6,1.03 -75 4,1.12 -130 12,1.3 -140 40,1.54 -140 60"
                    + "|l 0 12 -8 28,.16 0 3 44,.36 9 5 40,.58 -4 11 33,.83 -4 10 34,.95 21 -3 28,1.03 10 -16 26,1.12 2 -22 27,1.3 2 -21 30,1.54 20 -4 26"
                    + "|c 0 7,.16 4,.36 3,.58 8,.83 11,.95 9,1.12 8,1.54 7|n 0 12,.16 2,.36 6,.83 -4,.95 30,1.12 22,1.54 12|w 0 40,.36 10,.58 48,.83 64,.95 -20,1.03 -50,1.12 -58,1.3 -50,1.54 44|s 0 0,.83 8,.95 -8,1.3 0,1.54 -4"
                    + "|R 0 -14 8 0,.58 -13 10 0,1.12 -12 9 0,1.54 -14 8 0|L 0 12 -6 0,.58 7 -8 0,.76 4 -8 9,.86 9 -8 8,.95 18 -8 0,1.3 17 -8 0,1.54 12 -6 0",
                // the mallet out at arm's length, twice round with it, into the gong and off it again
                "e 0 0,.03 1,1.48 1,1.58 0|h 0 -2 12 40,.16 -7 9 42,.32 14 18 26,.6 18 14 27,.88 21 8 28,.95 23 3 30,1.08 8 9 52,1.3 6 10 50,1.6 -8 19 33|b 0 150 60,.16 150 75,.32 95 -6,.6 70 0,.88 30 0,.95 0 6,1.08 10 95,1.3 20 100,1.6 60 70"
                    + "|l 0 12 -8 28,.16 0 3 44,.32 16 9 25,.6 20 5 26,.88 21 0 27,.95 21 -3 29,1.08 9 1 50,1.3 8 2 48,1.6 20 -4 26"
                    + "|y 0 0,.2 -10,.32 -40,.95 720|u .3 0,.44 6,.58 1,.76 7,.94 0|c 0 7,.3 11,.44 4,.58 8,.76 3,.95 10,1.08 1,1.3 2,1.6 7|n 0 12,.3 20,.76 4,.95 28,1.08 -14,1.3 -10,1.6 12|w 0 40,.3 30,.95 -10,1.3 0,1.6 44|s 0 0,1.3 0,1.6 -4"
                    + "|R 0 -14 8 0,.3 -8 13 0,.44 -4 8 3,.58 -8 12 0,.76 -4 8 4,.95 -13 9 0,1.3 -10 9 0,1.6 -14 8 0|L 0 12 -6 0,.3 9 -12 0,.44 6 -7 5,.58 9 -12 0,.76 6 -7 6,.95 16 -8 0,1.3 10 -8 0,1.6 12 -6 0",
            },
            [AbilityId.AstralProjection] = new NjMove[]
            {
                // up, legs crossed under it: afloat till the spirit is back (NjKeeps)
                "e 0 0,.03 1|h 0 11 3 32,.05 11 1.5 36,.18 11 1.5 36,.32 6 20 34,.5 9 12 20|b 0 90 80|l 0 11 -3 32,.05 11 -1.5 36,.18 11 -1.5 36,.32 6 -20 34,.5 9 -12 20|g 0 2,.18 2,.22 0"
                    + "|u 0 .6,.16 0,.3 13,.5 7|c 0 0,.16 6,.28 0|n 0 6,.16 20,.3 -12,.5 3|w 0 0|s 0 0|R 0 1 2 0,.16 1 3 0,.34 7.5 1.5 11.5|L 0 4 -4 8,.12 2 -3 0,.16 2 -3 0,.34 8.5 -1.5 12.8",
                // down on both knees, and nobody home (NjKeeps)
                "e 0 0,.03 1|h 0 11 3 32,.05 11 1.5 36,.2 11 1.5 36,.3 14 8 30,.5 8 5 13|b 0 90 80|l 0 11 -3 32,.05 11 -1.5 36,.2 11 -1.5 36,.3 14 -8 30,.5 8 -5 13|g 0 2,.2 2,.24 0"
                    + "|u 0 .6,.1 0|c 0 0,.1 10.5|n 0 6,.1 10,.2 8,.27 -20,.5 36,.6 30|w 0 0|s 0 0|R 0 1 2 0,.1 -8 4 0|L 0 4 -4 8,.1 -8 -4 0",
            },
            [AbilityId.PressurePointPress] = new NjMove[]
            {
                // the needles gathered in a wide circle to the hips, low behind them
                "h 0 13 15 33,.12 4 24 44,.24 14 16 22,.34 -5 14 23,.6 -6 14 23|b 0 0 30,.12 40 70,.24 10 -10,.34 5 5|l 0 -2 -25 33,.12 4 -24 44,.24 14 -16 22,.34 14 -8 31,.6 15 -8 31"
                    + "|u 0 .6,.1 0|c 0 0,.12 2,.34 9|n 0 3,.12 -6,.24 20,.34 28|w 0 0,.34 40|s 0 0|R 0 0 1.5 0,.16 -9 7 0,.34 -12 7 0|L 0 5 -4 10,.16 7 -6 0,.34 11 -6 0",
                // open hands, up on one leg behind them, breath held
                "e 0 0,.03 1,.6 1|h 0 13 15 33,.14 16 6 24,.3 8 8 28,.38 6 10 32,.6 6 10 32|b 0 90 60|l 0 -2 -25 33,.14 14 -8 38,.3 18 -3 36,.38 21 -3 35,.6 21 -3 35"
                    + "|u 0 .6|c 0 -1|n 0 3,.14 14,.38 6|w 0 0,.38 30|s 0 0|R 0 0 1.5 0|L 0 5 -4 10,.38 6 -4 12",
            },
            [AbilityId.ShadowCloneMedics] = new NjMove[]
            {
                // seal upon seal at the chest, then both arms show them out
                "e 0 0,.02 1,.66 1,.78 0|g 0 2,.24 2,.28 0|h 0 11 3 30,.04 12 1.5 34,.09 9 7 30,.13 12 1.5 37,.18 9 7 28,.22 11 1.5 34,.31 5 25 34,.6 3 25 31,.78 13 15 33|b 0 0 30|l 0 11 -3 30,.04 12 -1.5 32,.09 9 -7 36,.13 12 -1.5 33,.18 9 -7 36,.22 11 -1.5 32,.31 5 -25 34,.6 3 -25 31,.78 -2 -25 33"
                    + "|u 0 .6,.22 0,.31 6,.44 .6|c 0 0,.22 5,.31 -2,.78 -1.5|n 0 6,.22 18,.31 -12,.6 -6,.78 3|w 0 0,.6 0,.78 14|s 0 0,.78 3|R 0 0 1.5 0|L 0 5 -4 10,.22 5 -4 7,.31 6 -5 13,.78 5 -4 10.5",
                // a pellet from each hand into the floor, and round up out of the smoke
                "e 0 0,.02 1,.66 1,.78 0|h 0 4 15 46,.04 2 15 51,.1 13 14 9,.18 11 16 10,.3 2 24 36,.56 1 25 40,.78 13 15 33|b 0 0 30|l 0 4 -15 46,.04 2 -15 51,.1 13 -14 9,.18 11 -16 10,.3 2 -24 36,.56 1 -25 40,.78 -2 -25 33"
                    + "|y .14 0,.58 360|u 0 .6,.04 3,.1 0,.18 0,.34 13,.56 2,.62 .6|c 0 0,.04 -2,.1 11.5,.18 11.5,.3 -1|n 0 -8,.04 -14,.1 52,.18 48,.3 -6,.78 3|w 0 0,.6 0,.78 14|s 0 0,.78 3"
                    + "|R 0 0 3 0,.1 -5 7 0,.18 -5 7 0,.3 0 1.5 0|L 0 5 -4 6,.1 6 -7 0,.18 6 -7 0,.3 -6 -4 11,.56 -4 -4 12,.78 5 -4 10.5",
            },
        };

        /// What the body keeps to while the ultimate lasts. Astral Projection's: a breath of 4 s, over and over. Spirit Avatar's goes with the giant's brush: 0 at
        /// rest, to 1 drawn back, to 2 swept, to 3 at rest again.
        static readonly Dictionary<AbilityId, NjMove[]> NjKeeps = new Dictionary<AbilityId, NjMove[]>
        {
            [AbilityId.AstralProjection] = new NjMove[]
            {
                "e 0 1|g 0 0|h 0 9 12 20,2 9 12 21,4 9 12 20|l 0 9 -12 20,2 9 -12 21,4 9 -12 20|u 0 6.5,2 9.5,4 6.5|c 0 0|n 0 4,2 0,4 4|w 0 0|s 0 0|R 0 7.5 1.5 11.5|L 0 8.5 -1.5 12.8",
                "e 0 1|g 0 0|h 0 8 5 13|l 0 8 -5 13|u 0 0|c 0 10.5|n 0 32,2 26,4 32|w 0 -4,2 4,4 -4|s 0 -3,2 3,4 -3|R 0 -8 4 0|L 0 -8 -4 0",
            },
            [AbilityId.SpiritAvatar] = new NjMove[]
            {
                "e 0 1|g 0 0|h 0 17 9 27,1 0 -21 33,1.25 19 -15 30,1.6 26 6 26,2 5 26 26,3 17 9 27|l 0 21 1 23,1 -9 -21 31,1.25 9 -23 28,1.6 24 -5 24,2 13 20 22,3 21 1 23|u 0 0|c 0 8,1 9,1.5 11,2 9,3 8"
                    + "|n 0 16,1 2,1.5 32,2 22,3 16|w 0 10,1 -64,1.5 -5,2 60,3 10|s 0 0,1 -6,1.5 0,2 8,3 0|R 0 -6 14 0|L 0 8 -13 0",
                "e 0 1|g 0 2,.3 2,.35 1,2.7 1,2.75 2|h 0 11 1.5 33,1 4 -19 36,1.25 19 -10 33,1.6 25 9 30,2 5 26 33,3 11 1.5 33|l 0 11 -1.5 33,1 12 -4 33,2 10 -5 34,3 11 -1.5 33|u 0 9,1 13,1.6 7,3 9|c 0 0"
                    + "|n 0 8,1 0,1.5 14,2 2,3 8|w 0 0,1 -44,2 44,3 0|s 0 0|R 0 -3 3 -2|L 0 3 -3 3",
            },
        };

        /// Pressure Point Press: each press as it lands, one after the other, and the Seal back where it began.
        static readonly NjMove[][] NjPress =
        {
            new NjMove[]
            {
                // a needle in, off the back foot; the other hand's; both, from above
                "h 0 28 0 31,.05 27 0 31,.18 18 4 30|b 0 0 0|l 0 -8 -15 26,.18 -4 -14 28|c 0 9|n 0 32,.18 26|w 0 -40,.18 -30|s 0 0|y 0 0|u 0 0|R 0 -15 7 0|L 0 14 -6 0",
                "h 0 -8 15 26,.18 -4 14 28|b 0 0 0|l 0 28 0 31,.05 27 0 31,.18 18 -4 30|c 0 9|n 0 32,.18 26|w 0 40,.18 30|s 0 0|y 0 0|u 0 0|R 0 14 6 0|L 0 -15 -7 0",
                "h 0 24 6 26,.05 24 6 22,.18 18 8 26|b 0 -10 -40|l 0 24 -6 26,.05 24 -6 22,.18 18 -8 26|c 0 3,.05 8,.18 8|n 0 44,.18 34|w 0 0|s 0 0|y 0 0|u 0 7,.06 0|R 0 -8 6 4,.06 -9 6 0|L 0 10 -6 4,.06 11 -6 0",
            },
            new NjMove[]
            {
                // the heel of the hand; a turning back hand; the palm up under the chin, off one leg
                "e 0 1|h 0 27 1 34,.05 27 1 34,.18 18 6 32|l 0 4 -10 28|c 0 7|n 0 24,.18 18|w 0 -44,.18 -30|s 0 0|y 0 0|u 0 0|R 0 -13 7 0|L 0 14 -6 0",
                "e 0 1|h 0 4 12 26|l 0 24 -10 34,.05 18 -20 33,.18 8 -23 32|c 0 4|n 0 8|w 0 -10,.05 -34,.18 -30|s 0 0|y 0 -120,.06 0,.18 24|u 0 0|R 0 -6 8 0|L 0 8 -8 0",
                "e 0 1|h 0 20 4 44,.05 18 4 50,.18 14 8 44|l 0 -4 -14 22|c 0 -2|n 0 -4,.18 0|w 0 -30,.18 -18|s 0 0|y 0 0|u 0 5,.07 9,.18 2|R 0 -2 3 -2|L 0 12 -3 12,.18 6 -4 10",
            },
        };
        static readonly NjMove[] NjSeals =
        {
            // both hands thrown wide, needles gone; then two fingers up, and it's done
            "e 0 1,.6 1,.72 0|h 0 0 26 34,.1 -2 25 32,.22 10 3 34,.55 11 2 35,.74 13 15 33|b 0 0 30|l 0 0 -26 34,.1 -2 -25 32,.22 11 -2 32,.55 11 -2 33,.74 -2 -25 33|g .18 0,.22 1,.55 1,.6 0|u 0 0,.6 .6|c 0 9,.1 8,.25 2,.74 -1.5|n 0 24,.1 14,.25 2,.74 3|w 0 0,.55 0,.74 14|s 0 0,.74 3|y 0 0"
                + "|R 0 -10 8 0,.2 -6 5 0,.3 0 1.5 0|L 0 9 -8 0,.2 5 -4 3,.3 5 -4 10.5",
            // round on one foot, the hands closed on each other
            "e 0 1,.6 1,.72 0|h 0 6 24 34,.24 14 4 32,.3 13 1.5 32,.55 13 1.5 32,.74 13 15 33|b 0 0 30|l 0 6 -24 34,.24 14 -4 32,.3 13 -1.5 32,.55 13 -1.5 32,.74 -2 -25 33|g .28 0,.3 2,.55 2,.6 0|u 0 0,.12 7,.28 0,.6 .6|c 0 2,.12 -1,.3 8,.55 7,.74 -1.5|n 0 8,.3 26,.55 20,.74 3|w 0 0,.55 0,.74 14|s 0 0,.74 3|y 0 0,.28 360"
                + "|R 0 0 1.5 0,.3 -6 6 0,.55 -5 6 0,.74 0 1.5 0|L 0 6 -4 10,.12 6 -4 12,.3 8 -6 0,.55 7 -6 0,.74 5 -4 10.5",
        };

        /// Its newest press, or the Seal, as this screen sees it; null: none.
        KtClip NjPressed(Player p, NjBody b, out float age)
        {
            age = 0f;
            if (NjUltLook == null || b.Cast == null || (AbilityId)(int)b.Cast.Pos2.Y != AbilityId.PressurePointPress)
                return null;
            foreach (var fx in FxOf(FxKind.PressurePoint))
            {
                int what = Mathf.RoundToInt(fx.Radius);
                if (fx == b.Step || fx.T > 0.1f || what != Game.PppFxPress && what != Game.PppFxSeal || !(what == Game.PppFxPress ? fx.Pos2 : fx.Pos).CloserThan(p.Pos, 60f) || b.Step != null && b.Step.Kind == fx.Kind && b.Step.T < fx.T)
                    continue;
                b.Step = fx;
                age = fx.T;
                return what == Game.PppFxSeal ? NjSeals[NjUltI].Clip : NjPress[NjUltI][b.Presses++ % 3].Clip;
            }
            return null;
        }

        /// Its rest is what it keeps to while the ultimate lasts; how far it is in it.
        float NjKeep(Player p, NjBody b, float now, float dt, float[] v)
        {
            var id = NjUltLook == null ? AbilityId.None : Game.SpOn(p) ? AbilityId.SpiritAvatar : Game.ApOn(p) ? AbilityId.AstralProjection : AbilityId.None;
            if (id != AbilityId.None)
                b.Keeps = id;
            float to = id == AbilityId.None ? 0f : id == AbilityId.AstralProjection ? 1f - b.Run : 1f;
            b.Keep = Mathf.MoveTowards(b.Keep, to, dt / 0.25f);
            b.K.Knees = 0f;
            if (b.Keep <= 0f || b.Keeps == AbilityId.None)
                return 0f;
            float t = now % 4f, on = KtSoft(b.Keep);
            if (b.Keeps == AbilityId.SpiritAvatar)
            {
                if (p.SpWind > 0f)
                {
                    t = p.SpWind <= 1f ? SpEaseInOut(p.SpWind) : p.SpWind;
                    b.Swept = now;
                }
                else
                    t = Mathf.Clamp01((now - b.Swept) / SpRecoverTime) * 0.999f + 2f;
            }
            else if (NjUltI == 0)
                b.K.Knees = 1.4f * on;
            var c = NjKeeps[b.Keeps][NjUltI].Clip;
            for (int k = 0; k < KtN; k++)
                if (c.T[k] != null)
                    v[k] += (c.At(k, t, v[k]) - v[k]) * on;
            return on;
        }

        /// The Five Shadow Gong's mallet, in its hands (WorldPlayers, on the body).
        void NjGongMallet(Player p, float alpha)
        {
            if (NjUltLook == null || !NjOn(p))
                return;
            var b = NjOf(p);
            float t = b.K.Clock - b.At;
            if (b.Kind != 2 || b.Cast == null || (AbilityId)(int)b.Cast.Pos2.Y != AbilityId.FiveShadowGong || t < 0.14f || t > b.Clip.End - 0.06f)
                return;
            var v = b.K.Now;
            float grow = Mathf.Clamp01((t - 0.14f) / 0.08f) * Mathf.Clamp01((b.Clip.End - 0.06f - t) / 0.08f);
            if (MsThingBegin(FormCopy(), p.Disp, p.Aim, HeroUnit(p), FsgPale.WithAlpha(0.7f), 50f, FormPose(KtClock), alpha))
            {
                if (BmAb("ShadowGong"))
                    BmHang("mallet", KtCarried(v, BmBone.Along(KtV(v, KtHand), KtWay(v[KtBlade], v[KtBlade + 1]), Vector3.forward)), 0f, grow);
                MsThingEnd();
            }
        }
        /// No blinking while it can't be hit: it would hide what it does.
        bool NjSteady(Player p) => NjUltLook != null && NjOn(p) && NjOf(p).Kind == 2;
        bool NjHasMallet(Player p) => NjUltLook != null && NjOn(p);
    }
}
