using System.Collections.Generic;
using UnityEngine;

namespace Arena
{
    /// The Knight weapons' clips (KnightMoves.cs) and which of them is playing. The letters are the Katana's (KatanaMoves.cs, KtNames), laid over the look's
    /// own pose: h the hands moved (along the weapon, to its right, up), b the weapon turned (round, up), g how much of it is behind the hands ('!' only),
    /// l and B the same for the shield, E the weapon rolled about itself. First the guard, then a clip a move.
    public partial class ArenaApp
    {
        static readonly Dictionary<WeaponId, KmSet> KmSets = new Dictionary<WeaponId, KmSet>
        {
            [WeaponId.Halberd] = HbSet(),  // (HalberdMoves.cs)
            [WeaponId.StormHammer] = ShSet(),  // (StormMoves.cs)
            // (No wake on a thrust: its look has a light of its own.)
            [WeaponId.Lance] = LnSet(),  // (LanceMoves.cs)

            [WeaponId.Quarterstaff] = QlSet(),  // (StaffMoves.cs)

            [WeaponId.Lightbringer] = new KmSet(
                "c 0 2|n 0 6|w 0 12|b 0 0 24|R 0 -6 8|L 0 7 -6",
                // 1 Dawn Cut: rising, from low behind its right to high on its left, the point ahead where the shaft falls
                "!h 0 11 9 24,.12 4 14 40,.18 2 14 44,.26 22 -4 18,.34 22 -6 16,.46 18 -7 19|b 0 24 26,.12 130 48,.18 140 52,.26 -30 -22,.34 -36 -18,.46 -30 -6"
                    + "|y 0 0,.18 40,.26 -20,.34 -30,.46 -26|w 0 12,.18 32,.34 -28,.46 -24|c 0 2,.18 7,.34 8,.46 6|n 0 6,.18 -4,.26 30,.34 24,.46 16"
                    + "|R 0 -6 8,.26 10 8 0,.46 10 8 0|L 0 7 -6|e .2 0,.22 1,.32 1,.38 0",
                // 2 Mercy Cut: up off that shoulder and back across to its right
                "!h 0 22 -6 16,.08 8 -14 30,.14 6 -15 34,.22 22 8 18,.3 20 10 16,.44 17 9 19|b 0 -36 -18,.08 -110 30,.14 -130 44,.22 30 -22,.3 36 -18,.44 28 -4"
                    + "|y 0 -30,.14 -40,.22 18,.3 26,.44 22|w 0 -28,.14 -30,.3 26,.44 20|c 0 8,.14 6,.3 8,.44 6|n 0 24,.14 0,.22 28,.3 22,.44 14"
                    + "|R 0 10 8 0,.26 -4 9 0|L 0 7 -6,.14 -6 -8,.22 14 -8,.44 10 -8|e .16 0,.18 1,.28 1,.34 0",
                // 3 Halo Turn: once round on its toes, the blade level all the way, the ring of light off its end
                "!h 0 20 10 16,.1 6 16 28,.2 15 14 29,.44 15 14 29,.62 11 9 25|b 0 36 -18,.1 84 14,.2 66 3,.44 66 3,.52 46 10,.62 30 22|y 0 26,.1 62,.2 0,.32 -160,.44 -300,.52 -350,.62 -360"
                    + "|w 0 26,.1 26,.2 0,.5 0,.62 10|c 0 8,.1 10,.24 0,.44 2,.62 4|n 0 22,.1 8,.2 2,.62 6|u .18 0,.3 13,.44 0|R 0 -4 9 0,.1 -8 10 0,.3 -5 8 4,.46 6 9 0|L 0 14 -8 0,.1 8 -7 0,.3 5 -7 4,.46 -5 -8 0|e .14 0,.16 1,.48 1,.56 0",
                // 4 Noon Sunburst: both hands, raised to the sun, off its feet, and brought down with the column
                "!h 0 11 9 25,.14 12 4 28,.34 2 2 54,.5 0 1 58,.58 -2 0 59,.66 26 0 18,.94 25 0 17,1.27 18 5 22|b 0 30 22,.14 20 40,.34 0 88,.5 0 104,.58 0 120,.66 0 -18,.94 0 -16,1.27 14 6"
                    + "|g 0 0,.2 1,1.1 1,1.27 0|y 0 0|w 0 10,.14 0,1.27 6|c 0 4,.14 7,.34 0,.58 -2,.66 12,.94 10,1.27 5|n 0 6,.22 -6,.58 -26,.66 34,.94 30,1.27 16"
                    + "|u .22 0,.52 14,.58 14,.66 0|e .59 0,.61 1,.72 1,.8 0|R 0 6 9,.2 -4 9,.52 -6 8,.66 16 9 0,1.27 8 9 0|L 0 -5 -8,.34 7 -7,.66 -13 -9 0,1.27 -10 -8",
                // 5 Searing Dawn: the point drawn down, then thrown to the sky in both hands and held there while the sun bursts
                "!h 0 11 9 24,.12 10 6 19,.3 9 3 15,.4 7 0 40,.48 2 0 58,.56 2 0 60,.88 3 0 57,1.15 11 9 24|b 0 24 26,.12 30 -24,.3 6 -40,.4 0 70,.48 0 90,.88 0 90,1 14 60,1.15 24 26"
                    + "|g .08 0,.2 1,.84 1,1 0|y 0 0,.14 6,.4 0|c 0 2,.3 14,.48 -2,.88 0,1.15 2|n 0 6,.3 26,.48 -20,.88 -14,1.15 6|u .38 0,.52 13,.76 10,.92 0|w 0 12,.3 4,.48 0,.9 0,1.15 12"
                    + "|R 0 -6 8 0,.3 -9 10 0,.48 -4 9 4,.92 -6 8 0|L 0 7 -6 0,.3 9 -9 0,.48 5 -8 6,.92 7 -6 0|e .36 0,.38 .7,.5 .7,.58 0")
                { OneHand = true, Slip = 2f, Wide = 46f, Light = new Rgba(1f, 0.93f, 0.68f), Deep = new Rgba(0.95f, 0.62f, 0.18f), Rare = new Rgba(1f, 0.8f, 0.38f) },

            [WeaponId.Censer] = CnSet(),  // (CenserMoves.cs)

            [WeaponId.Vowguard] = new KmSet(
                "c 0 2.5|n 0 10|w 0 10|b 0 0 22|R 0 -7 8|L 0 8 -6",            // Valor
                "c 0 6|n 0 17|w 0 24|b 0 0 14|l 0 0 0 2|R 0 -10 8|L 0 10 -5",  // Sanctuary: down behind the shield
                // Edge Cut
                "b 0 0 22,.084 0 46,.14 0 12,.186 0 -14,.23 0 -12,.38 0 22|h .02 0,.084 0 0 16,.14 4 0 4,.186 3 0 -3,.34 0|y 0 0,.084 36,.14 0,.186 -32,.24 -36,.42 0|w 0 10,.084 36,.186 -30,.24 -34,.42 10|c 0 2.5,.084 0,.186 8,.24 7,.42 2.5|n 0 10,.084 -6,.186 30,.24 26,.42 10"
                    + "|s .084 8,.186 -9,.42 0|R 0 -7 8,.1 -6 9 4,.18 13 8 0,.28 13 8,.42 -7 8|L 0 8 -6,.18 -7 -8,.28 -7 -8,.42 8 -6|e .115 0,.13 1,.22 1,.28 0",
                // Backhand Cut: the Edge Cut the other way, the left foot under it
                "b 0 0 22,.084 0 46,.14 0 12,.186 0 -14,.23 0 -12,.38 0 22|h .02 0,.084 0 0 16,.14 4 0 4,.186 3 0 -3,.34 0|y 0 0,.084 -36,.14 0,.186 32,.24 36,.42 0|w 0 10,.084 -16,.186 50,.24 54,.42 10|c 0 2.5,.084 0,.186 8,.24 7,.42 2.5|n 0 10,.084 -6,.186 30,.24 26,.42 10"
                    + "|s .084 -8,.186 9,.42 0|R 0 -7 8,.18 -7 8,.28 -7 8,.42 -7 8|L 0 8 -6,.1 -6 -9 4,.18 13 -8 0,.28 13 -8,.42 8 -6|e .115 0,.13 1,.22 1,.28 0",
                // Rising Cut: sunk low, then up through them off both feet
                "!h 0 11 9 24,.079 -6 16 10,.14 -8 17 8,.2 24 4 30,.25 16 -4 56,.3 6 -8 60,.42 6 -8 58,.52 11 9 24|b 0 24 26,.079 130 -30,.14 140 -34,.2 0 30,.25 -30 80,.3 -50 100,.42 -50 98,.52 24 26|y 0 0,.14 40,.2 -6,.25 -24,.3 -30,.42 -28,.52 0|B 0 0,.14 0,.2 0,.25 0,.3 0,.42 0,.52 0|w 0 12,.14 30,.2 -10,.3 -26,.52 12|c 0 2,.14 18,.2 4,.3 -4,.42 0,.52 2|n 0 6,.14 22,.2 14,.3 -8,.42 -6,.52 6|e .14 0,.16 1,.3 1,.344 0|R 0 -6 8 0,.14 -8 10 0,.2 12 9 0,.52 -6 8 0|L 0 7 -6,.14 8 -7,.2 -8 -8,.52 7 -6",
                // Shield Toss: wound round, and flung
                "!h 0 14 17 22,.05 10 18 24,.11 6 16 22,.14 16 10 24,.24 12 10 26,.4 11 9 24|b 0 84 -2,.05 96 4,.11 80 20,.14 30 20,.24 14 30,.4 24 26|y 0 10,.05 30,.11 -44,.14 34,.24 18,.4 0|B 0 0,.05 0,.11 0,.14 0,.24 0,.4 0|w 0 14,.05 30,.11 -34,.14 36,.24 20,.4 10|c 0 4.5,.11 10,.14 6,.24 4,.4 2|n 0 18,.11 4,.14 28,.24 18,.4 6|R .11 -4 11 0,.14 14 9 0,.4 -6 8 0|L 0 12 -8 0,.11 -6 -12 0,.14 -10 -10 0,.4 7 -6 0",
                // Vow Lance: drawn right back, and the whole body behind the point
                "!h 0 8 10 30,.14 -4 11 32,.26 -10 11 32,.34 40 5 32,.52 39 5 32,.68 11 9 28,.75 11 9 24|b 0 6 12,.14 4 6,.34 0 0,.52 0 0,.68 14 18,.75 24 26|y 0 -12,.14 -36,.26 -40,.34 22,.52 18,.68 0|B 0 0,.14 0,.26 0,.34 0,.52 0,.68 0|w 0 -8,.14 -22,.34 22,.52 18,.68 8|c 0 10,.14 14,.34 12,.52 11,.68 4|n 0 12,.14 4,.34 32,.52 28,.68 8|e 0 0,.308 0,.324 1,.426 1,.464 0|R 0 -8 8 0,.14 -14 9 0,.34 -18 9 0,.52 -16 9 0,.68 -6 8 0|L 0 10 -7 0,.14 10 -7 0,.34 20 -7 0,.52 20 -7 0,.68 8 -6 0",
                // Halo: the sword to the sky, then down
                "!h 0 11 9 24,.08 6 12 30,.16 4 6 49,.26 4 4 50,.33 18 8 20,.5 16 8 22,.65 11 9 24|b 0 24 26,.08 30 40,.16 0 90,.26 0 94,.33 40 -30,.5 40 -28,.75 24 26|c 0 2,.08 10,.26 -4,.33 20,.5 16,.75 2|n 0 6,.16 -8,.26 -14,.33 24,.5 18,.75 6|e .128 0,.16 1,.459 1,.543 0|R 0 -6 8 0,.33 12 11 0,.75 -6 8 0|L 0 7 -6 0,.33 -10 -11 0,.75 7 -6 0",
                // Rampart: heaved up and driven into the floor
                "!h 0 11 9 24,.09 8 12 36,.17 4 14 46,.25 6 14 30,.29 10 12 26,.4 8 14 30,.68 11 9 24|b 0 24 26,.09 40 40,.17 60 40,.25 90 10,.4 80 16,.68 24 26|y 0 0,.17 -20,.25 16,.4 0|B 0 0,.17 0,.25 0,.4 0|w 0 12,.17 -20,.25 24,.4 10,.68 12|c 0 2,.17 0,.25 16,.4 8,.68 2|n 0 6,.17 -14,.25 34,.4 14,.68 6|u .13 0,.197 14,.25 0|R 0 -6 8 0,.25 14 9 0,.68 -6 8 0|L 0 7 -6 0,.25 -12 -9 0,.68 7 -6 0",
                // Slam (into Sanctuary)
                "!h 0 11 9 24,.05 6 14 30,.08 6 14 34,.12 10 14 22,.3 8 12 28,.45 11 9 24|b 0 24 26,.05 40 40,.12 70 10,.3 10 6,.45 24 26|y 0 0,.3 -8,.45 0|B 0 0,.3 0,.45 0|c 0 0,.05 -2,.08 0,.12 18,.3 10,.45 2|n 0 8,.05 -10,.08 -14,.12 30,.3 14,.45 6|R 0 -6 8 0,.12 14 10 0,.45 -6 8 0|L 0 7 -6,.12 -10 -9,.45 7 -6",
                // Snap (into Valor): flung out and caught
                "!h 0 8 12 28,.06 -4 14 30,.12 4 16 26,.45 8 16 28,.6 11 9 24|b 0 10 6,.06 60 30,.12 80 20,.45 40 30,.6 24 26|y 0 -8,.06 40,.12 -30,.45 -8,.6 0|B 0 0,.06 0,.12 0,.45 0,.6 0|w 0 -6,.06 34,.12 -24,.45 -6,.6 12|c 0 10,.06 6,.12 12,.45 4,.6 2|n 0 14,.06 -8,.12 30,.45 8,.6 6|R 0 14 10 0,.06 -4 10 0,.12 14 9 0,.6 -6 8 0|L 0 -10 -9,.12 -10 -8,.6 7 -6")
                { Guards = 2, Shield = "VowShield", OneHand = true, Slip = 2f, Wide = 40f, Light = new Rgba(1f, 0.92f, 0.66f), Deep = new Rgba(0.78f, 0.52f, 0.16f), Rare = new Rgba(0.66f, 1f, 0.82f) },

            // h: the shield's middle, b: the way its face looks, E: its turn about its face, l and g: the left hand, and how far it is on the shield too (BulwarkMoves.cs)
            [WeaponId.BulwarkBarrier] = new KmSet(
                // the guard: the shield up before it on its right arm, knees bent
                "h 0 17 3 23|b 0 0 6|l 0 8 -13 24|g 0 0|c 0 5"
                    + "|n 0 10|w 0 10|R 0 -10 8 0|L 0 9 -7 0",
                // the Brace: both hands and a shoulder in it, the back leg out
                "h 0 22 0 21|b 0 0 2|l 0 8 -13 24|g 0 1|c 0 12"
                    + "|n 0 16|w 0 -10|R 0 -17 9 0|L 0 11 -8 0",
                // thrown: a hand up for it
                "h 0 14 12 34|b 0 0 84|l 0 -4 -15 24|g 0 0"
                    + "|c 0 6|n 0 8|w 0 8|R 0 -8 9 0|L 0 9 -8 0",
                // 1 Stab: the point of it, driven through them
                "h 0 17 3 23,.08 -6 15 26,.15 30 4 27,.22 28 4 27|b 0 0 6,.08 0 80,.22 0 82|l 0 14.1 -10.8 27.3,.08 19 -9 30,.15 -9 -15 25,.22 -8 -15 25|g 0 0|c 0 7.2,.08 9,.15 10,.22 9"
                    + "|n 0 4.4,.08 0,.15 36,.22 30|w 0 30,.08 46,.15 -36,.22 -32|u 0 0|p 0 0|R 0 -10 8 0,.04 -10 8 0,.09 0 8 5,.15 18 6 0,.24 18 6 0|L 0 9 -7 0,.08 9 -7 0,.15 -14 -8 0",
                // 2 Stab: again, higher, off the other foot
                "h 0 28 4 27,.08 -4 15 32,.15 31 2 36,.22 28 3 36|b 0 0 82,.08 0 96,.22 0 98|l 0 -8 -15 25,.08 18 -8 34,.15 -9 -15 26,.24 0 -12 34|g 0 0,.24 0|c 0 9,.08 8,.15 5,.22 5"
                    + "|n 0 30,.08 -4,.15 26,.22 20|w 0 -32,.08 46,.15 -38,.22 -32|u 0 0|p 0 0|R 0 18 6 0,.02 18 6 0,.08 10 7 0,.15 20 6 0,.24 18 6 0|L 0 -14 -8 0,.22 -14 -8 0",
                // 3 Spike: up in both hands, and down into the floor
                "h 0 28 3 36,.12 6 4 58,.18 8 2 60,.25 22 1 24,.38 21 1 36|b 0 0 98,.12 0 30,.18 0 24,.25 0 0|l 0 -2 -12.7 32.2,.02 0 -12 34|g 0 0,.02 0,.1 1,.38 1|c 0 5,.12 -1,.18 -1,.25 14,.32 13|n 0 20,.12 -20,.18 -24,.25 48,.32 44"
                    + "|w 0 -32,.12 0|u 0 0,.06 0,.16 7,.25 0,.34 0|p 0 0,.34 0|R 0 18.4 6 0,.02 18 6 0,.12 12 7 5,.25 -12 9 0,.34 -14 9 0|L 0 -14 -8 0,.12 -8 -8 5,.25 13 -9 0,.34 13 -9 0|e .12 0,.16 1,.25 1,.3 0",
                // 4 Vault: over the top of it with both boots; the shield comes after
                "h 0 21.2 1 34.2,.02 21 1 36,.1 14 2 40,.22 -4 18 34,.34 -10 16 48,.46 10 14 40,.6 17 3 23|b 0 0 0,.4 0 0,.6 0 6|l 0 10.8 -5.8 38.6,.1 14 -4 40,.22 2 -17 34,.4 10 -15 30,.6 8 -13 24|g 0 1,.02 1,.08 0|c 0 7.9,.03 4,.22 0,.32 4,.4 14,.52 10,.7 5|n 0 35.1,.05 24,.15 10,.22 -6,.34 8,.4 26,.7 10|w 0 0,.4 0,.7 10"
                    + "|u 0 4.7,.1 28,.2 27,.28 20,.39 0|p 0 6,.06 24,.12 0,.19 -58,.25 -56,.39 -4,.46 0|R 0 -11.2 8.6 2,.08 0 7 10,.14 14 6 18,.19 15 5 1,.25 15 5 1,.39 11 9 0,.5 11 9 0,.7 -10 8 0|L 0 11.2 -8.6 2,.08 4 -7 10,.14 13 -6 18,.19 13 -5 -3,.25 13 -5 -3,.39 -12 -9 0,.5 -12 -9 0,.7 9 -7 0|e .25 0,.27 .8,.48 .8,.52 0",
                // 5 Shield Throw: wound round, and flung
                "h 0 17 3 23,.08 -9 20 30,.13 -10 20 29,.17 14 16 32,.2 27 0 33,.31 22 -8 30,.5 14 12 34|b 0 0 6,.08 130 78,.13 135 78,.17 50 82,.2 0 84,.5 0 84|l 0 8 -13 24,.08 19 -9 30,.13 20 -8 31,.2 -12 -16 24,.5 -6 -16 24|g 0 0|c 0 5,.08 13,.2 9,.31 8,.5 6"
                    + "|n 0 10,.08 14,.2 36,.31 28,.5 6|w 0 10,.08 58,.13 60,.2 -40,.31 -44,.5 6|R 0 -10 8 0,.1 -13 11 0,.15 0 10 6,.2 18 7 0,.36 18 7 0,.5 -8 9 0|L 0 9 -7 0,.15 14 -9 0,.2 -12 -9 0,.36 -12 -9 0,.5 9 -8 0|e .12 0,.14 .8,.2 .8,.22 0",
                // 6 caught
                "h 0 20 7 30,.06 9 8 27,.24 17 3 23|b 0 0 70,.09 0 14,.24 0 6|l 0 14 -10 27,.24 8 -13 24|g 0 .6,.04 1,.14 0"
                    + "|c 0 6,.06 10,.24 5|n 0 6,.06 -12,.24 10|w 0 6,.24 10|R 0 -8 9 0,.1 -14 9 0,.24 -10 8 0|L 0 9 -7 0",
                // 7 Repulse: drawn in, and everything let go
                "h 0 22 0 21,.12 17 2 21,.18 29 0 27,.36 27 0 27,.6 17 3 23|b 0 0 2,.12 0 4,.18 0 -2,.36 0 0,.6 0 6|g 0 1,.4 1,.52 0|l 0 8 -13 24|c 0 13,.12 16,.18 8,.36 8,.6 5|n 0 18,.12 4,.18 40,.36 34,.6 10"
                    + "|w 0 -10,.12 14,.18 -8,.6 10|R 0 -17 9 0,.1 -17 9 0,.18 -20 9 0,.42 -20 9 0,.6 -10 8 0|L 0 11 -8 0,.08 11 -8 0,.13 14 -8 5,.18 21 -8 0,.42 21 -8 0,.6 9 -7 0")
                { Guards = 3, Whole = true, Light = Game.BbGlow, Deep = new Rgba(0.12f, 0.3f, 0.75f) },

            [WeaponId.Rapier] = RpSet(),  // (RapierMoves.cs)

            [WeaponId.Warhammer] = new KmSet(
                "c 0 5|n 0 9|w 0 6|R 0 -8 9|L 0 8 -7",
                // 1 the Sweep: wound round its right, then low through their legs
                "!h 0 9 8 25,.15 4 22 20,.22 -1 20 20,.28 25 6 11,.34 14 -12 16,.44 4 -17.5 18,.5 4 -16 17,.86 9 8 25|b 0 -24 44,.15 100 16,.22 122 -2,.28 14 -14,.34 -78 -10,.44 -112 -4,.5 -112 -4,.86 -24 44"
                    + "|g 0 36,.2 20,.44 20,.5 20,.86 36|y 0 0,.22 34,.28 0,.36 -40,.44 -45,.5 -45,.86 0|w 0 6,.22 40,.28 -6,.36 -34,.44 -40,.5 -40,.86 6|c 0 5,.2 9,.28 12,.36 11,.44 11.5,.5 11.5,.86 5"
                    + "|n 0 9,.2 14,.28 30,.36 26,.44 27,.5 27,.86 9|s 0 0,.22 6,.3 -8,.44 -8,.5 -8,.86 0|R 0 -8 9,.2 -11 10,.27 6 9 5,.33 14 9,.44 13 10,.5 13 10,.86 -8 9"
                    + "|L 0 8 -7,.2 10 -8,.36 -10 -8,.44 -9 -8,.5 -9 -8,.86 8 -7|e 0 0,.22 0,.235 1,.34 1,.42 0,.44 0,.5 0,.86 0",
                // 2 the Upswing: from under, the head turned over, up through them
                "!h 0 4 -16 18,.12 -6 -15 17,.19 22 -5 13,.24 26 0 20,.31 14 1 46,.4 8 2 54,.48 5 2 54,.86 9 8 25|b 0 -112 -4,.12 -132 -14,.19 -34 -26,.24 0 -12,.31 4 74,.4 4 116,.48 4 116,.86 -24 44"
                    + "|g 0 20,.26 20,.4 29,.48 29,.86 36|E 0 0,.08 0,.2 90,.4 90,.48 90,.86 0|y 0 -45,.06 -46,.16 -34,.24 0,.36 6,.4 5,.48 5,.86 0|w 0 -40,.12 -44,.22 -6,.31 10,.4 9,.48 9,.86 6"
                    + "|c 0 11.5,.12 13,.2 14,.26 2,.34 -2,.4 2.8,.48 2.8,.86 5|n 0 27,.12 28,.2 26,.28 -14,.4 -20,.48 -20,.86 9|s 0 -8,.12 -8,.24 0,.4 0,.48 0,.86 0|u 0 0,.26 0,.32 5,.4 0,.48 0,.86 0"
                    + "|p 0 0,.26 0,.34 -8,.4 -4,.48 -4,.86 0|R 0 13 10,.1 12 10,.2 -8 10,.34 -6 9 3,.4 -8 9 2,.48 -8 9 2,.86 -8 9|L 0 -9 -8,.08 -8 -8,.18 10 -8 4,.24 14 -8,.4 13 -8,.48 13 -8,.86 8 -7"
                    + "|e 0 0,.14 0,.17 1,.34 1,.4 0,.48 0,.86 0",
                // 3 the Slam: off the feet after them, and all of it down; it's hauled back out
                "!h 0 5 2 54,.16 0 2 56,.24 0 2 57,.3 20 -0.5 46,.35 24 0 18,.71 26 3 22,.94 18 10 22,1.21 9 8 25|b 0 4 116,.16 0 148,.24 0 152,.3 0 58,.35 0 -14,.71 0 -14,.94 6 8,1.21 -24 44"
                    + "|g 0 29,.06 32,.35 32,.76 32,1.21 36|E 0 90,.86 90,1.11 0|y 0 5,.16 0|w 0 9,.16 6,.35 0,1.21 6|c 0 2.8,.04 6,.1 7,.18 -1,.35 17,.66 15,.96 8,1.21 5"
                    + "|n 0 -20,.06 -8,.21 -28,.35 54,.66 48,.96 12,1.21 9|u 0 0,.08 0,.21 30,.27 28,.35 0|p 0 -4,.06 0,.22 -14,.35 13,.56 6,.76 0"
                    + "|R 0 -8 9 2,.06 -10 9,.18 0 8 9,.35 17 9,.76 17 9,.96 4 9 4,1.21 -8 9|L 0 13 -8,.06 12 -8,.18 6 -7 9,.35 -15 -9,.76 -13 -9,1.01 0 -7 3,1.21 8 -7|e 0 0,.02 0,.25 0,.26 1,.35 1,.4 0",
                // 4 Batter Up: up on its toes, wound right round, and through the nearest one
                "!h 0 9 8 25,.16 0 14 31,.24 0 14 33,.32 0 14 31,.42 -6 14 30,.48 8 12 25,.52 23 2 24,.57 14 -14 26,.66 2 -16 34,1.2 2 -15 34,1.6 9 8 25"
                    + "|b 0 -24 44,.16 128 58,.24 140 74,.32 126 56,.42 150 40,.48 96 4,.52 6 -1,.57 -84 8,.66 -150 36,1.2 -152 40,1.6 -24 44,1.62 -24 44|g 0 36,.2 18,.8 18,1.6 36"
                    + "|y 0 0,.2 36,.42 44,.48 26,.52 -6,.6 -50,.7 -58,1.2 -54,1.6 0|w 0 6,.2 26,.42 42,.48 14,.52 -20,.6 -44,1.2 -40,1.6 6|c 0 5,.2 7,.32 6,.42 9,.52 9,.66 5,1.2 4,1.6 5"
                    + "|n 0 9,.2 4,.42 0,.52 16,.66 2,1.2 0,1.6 9|s 0 0,.42 7,.52 -5,.7 -8,1.6 0|R 0 -8 9,.18 -9 9,.46 -9 9,.56 -8 7 3,1.2 -8 7 3,1.6 -8 9"
                    + "|L 0 8 -7,.18 6 -10,.3 6 -10,.38 6 -11 9,.47 18 -10,1.3 18 -10,1.45 12 -8 4,1.6 8 -7|e 0 0,.44 0,.45 1,.58 1,.66 0")
                { Wide = 40f, Light = new Rgba(1f, 0.93f, 0.78f), Deep = new Rgba(0.7f, 0.46f, 0.2f), Rare = Game.HamGold },
        };

        /// What is playing for `p`, by its weapon.
        KmMove KmMoveOf(Player p)
        {
            var o = new KmMove();
            if (ExkOn(p))
            {
                ExkMove(p, ref o);  // (Excalibur: ExcaliburMoves.cs)
                return o;
            }
            switch (p.Weapon.Id)
            {
                case WeaponId.Halberd: KmHalberd(p, ref o); break;
                case WeaponId.Lance: KmLance(p, ref o); break;
                case WeaponId.Lightbringer: KmPlay(ref o, LightFxOf(p.Id), p); break;
                case WeaponId.Quarterstaff: KmStaff(p, ref o); break;
                case WeaponId.Censer: KmCenser(p, ref o); break;
                case WeaponId.Vowguard: KmVow(p, ref o); break;
                case WeaponId.BulwarkBarrier: KmBulwark(p, ref o); break;
                case WeaponId.Rapier: KmRapier(p, ref o); break;
                case WeaponId.Warhammer: KmHammer(p, ref o); break;
                case WeaponId.StormHammer: KmStorm(p, ref o); break;
            }
            return o;
        }

        /// A look's own effect is the move: its Radius says which.
        static void KmPlay(ref KmMove o, Effect fx, Player p)
        {
            if (fx == null || p.Parrying)
                return;
            int code = Mathf.RoundToInt(fx.Radius) % 10;
            switch (fx.Kind)
            {
                case FxKind.SearingDawn: o.Clip = Game.LightNoon + 1; break;
                case FxKind.LightStep: o.Clip = Mathf.Min(code, Game.LightNoon); o.Rare = code == Game.LightRadiantNoon; break;
                default: o.Clip = code; break;
            }
            o.T = fx.T; o.By = fx;
        }

        void KmVow(Player p, ref KmMove o)
        {
            o.Clip = o.Guard = p.VgStance == 1 ? 1 : 0;
            var fx = VgFxOf(p.Id);
            int id = fx == null ? -1 : Mathf.RoundToInt(fx.Radius) % 100;
            var m = VowguardMotion.Of(id);
            if (m == null || m.Stance != p.VgStance)
                return;
            o.Clip = 2 + id; o.T = VgShownAt(fx, m); o.By = fx; o.Rare = p.VgStance == 1;
        }

        void KmBulwark(Player p, ref KmMove o)
        {
            var thrown = BbThrown(p.Id, out var caught);
            o.Clip = o.Guard = thrown != null ? 2 : p.BbBrace ? 1 : 0;
            var st = p.Parrying ? null : BbLatest(FxKind.BulwarkStep, p.Id, 10);
            int step = st == null ? 0 : BbStepOf(st);
            if (step > 0 && !(caught != null && step == 5) && st.T < KmSetOf(p).Clips[step == Game.BbBlastStep ? 9 : 2 + step].End + 0.2f)
            {
                o.Clip = step == Game.BbBlastStep ? 9 : 2 + step; o.T = st.T; o.By = st;
            }
            else if (caught != null)
            {
                o.Clip = 8; o.T = caught.T - BbLegTime(caught); o.By = caught;
            }
        }

        void KmHammer(Player p, ref KmMove o)
        {
            var step = p.Parrying ? null : HamPlaying(p.Id);
            if (step != null && step.T < KmSetOf(p).Clips[HamStepOf(step)].End + 0.2f)
            {
                o.Clip = HamStepOf(step); o.T = step.T; o.By = step;
            }
        }
    }
}
