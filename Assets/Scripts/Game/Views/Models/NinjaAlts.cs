using System.Collections.Generic;
using UnityEngine;

namespace Arena
{
    /// MOCK-UP, off in the game (NjAltLook null) until the owner has picked: what the Ninja's body does with its weapons' Alts in the 3D view
    /// (Docs/NinjaMoves3D.md), two looks each. NinjaMoves.cs plays them; Tools/Preview/ninja.sh shows them (alt:<WeaponId>@A or @B).
    public partial class ArenaApp
    {
        internal static string NjAltLook;  // null: none; "A" or "B"
        static int NjAltI => NjAltLook == "B" ? 1 : 0;

        /// One look of an Alt.
        sealed class NjAlt
        {
            public NjMove Go, End;      // as it's pressed (what's held: as it's let go), and as it's switched back or done
            public NjMove Hold;         // what it keeps to while it's on, in the time NjAltTime tells
            public float Leaves;        // s: when what's thrown leaves the hand, in Go
            public float Loose = -1f, Caught;  // s: its hands are off what it swings from here to there (the pose has them)
            public bool Turns;          // it turns with what it whirls
            public float Reach = 999f;  // how far ahead its staff goes at most: as far as its arms
        }

        static readonly Dictionary<WeaponId, NjAlt[]> NjAlts = new Dictionary<WeaponId, NjAlt[]>
        {
            [WeaponId.Kusarigama] = new[]
            {
                // the hammer throw: leaning back against the weight, round and round with it; then it stamps the chain in
                new NjAlt
                {
                    Turns = true,
                    Hold = "l 0 18 -3 36|c 0 8,2 9.5,4 8|n 0 -17|w 0 0|s 0 0|R 0 -2 9 0,1 -2 9 4,2 -2 9 0,4 -2 9 0|L 0 7 -9 0,2 7 -9 0,3 7 -9 4,4 7 -9 0|B 0 -14 0|E 0 3",
                    Go = "y 0 0|l 0 14 -4 50,.09 20 2 20,.3 16 -2 18,.55 8 -10 22|u 0 9,.05 7,.1 0|c 0 1,.1 13,.3 12,.55 7|n 0 -14,.1 42,.3 36,.55 12|w 0 24,.1 -26,.3 -18,.55 34|B 0 -24 0,.1 20 0,.3 14 0,.55 0 0|E 0 8,.1 -4,.55 0"
                        + "|R 0 -6 11 5,.1 -13 12 0,.55 -13 9 0|L 0 9 -8 12,.1 15 -12 0,.55 12 -7 0", Loose = 0f, Caught = 0.45f,
                },
                // rooted: the chain swung round overhead, the hips against it; then it's yanked down onto a knee
                new NjAlt
                {
                    Hold = "l 0 8 -3 57,1 1 5 57,2 -6 -3 57,3 1 -10 57,4 8 -3 57|c 0 9,1 11,2 9,3 11,4 9|n 0 -9,2 15,4 -9|w 0 0,1 -16,2 0,3 16,4 0|s 0 0,1 -12,2 0,3 12,4 0|R 0 -4 15 0|L 0 4 -15 0|B 0 0 0|E 0 -5",
                    Go = "l 0 2 -4 58,.09 4 10 20,.35 0 11 18,.6 8 -10 22|u 0 0|c 0 4,.09 14,.35 13.5,.6 7|n 0 -8,.09 34,.35 30,.6 12|w 0 -30,.09 44,.35 40,.6 34|s 0 -6,.09 8,.6 -4|B 0 0 0,.09 -30 -18,.35 -26 -14,.6 0 0|E 0 0,.09 14,.35 12,.6 0"
                        + "|R 0 -6 15 0,.09 -15 8 0,.6 -13 9 0|L 0 6 -15 6,.09 11 -11 0,.6 12 -7 0", Loose = 0f, Caught = 0.5f,
                },
            },
            [WeaponId.BoStaff] = new[]
            {
                // the gate slammed: sunk back, then the whole body behind the bar, a long low step under it
                new NjAlt
                {
                    Reach = 33f,
                    Go = "c 0 7,.09 11,.17 13,.3 12.5,.5 7|n 0 10,.09 -14,.17 44,.3 40,.5 13|w 0 30,.09 0,.17 0,.3 0,.5 44|s 0 0|B 0 0 0,.09 -8 0,.17 6 0,.5 0 0|E 0 0,.09 3,.17 0"
                        + "|R 0 -10 11 0,.09 -13 10 0,.17 -20 10 0,.3 -20 10 0,.5 -14 8 0|L 0 11 -8 0,.05 9 -8 6,.09 8 -8 6,.17 21 -9 0,.3 21 -9 0,.5 12 -6 0",
                },
                // let go and kicked flat off the chest; it comes back to the hands
                new NjAlt
                {
                    Loose = 0.1f, Caught = 0.36f,
                    Go = "h 0 12 14 32,.1 14 15 32,.17 -8 25 40,.29 2 22 38,.36 18 14 32|l 0 12 -14 32,.1 14 -15 32,.17 -4 -24 36,.29 6 -21 36,.36 18 -14 32|c 0 5,.09 7,.16 0,.27 1,.5 7|n 0 10,.09 16,.16 -30,.27 -26,.4 14,.5 13|w 0 20,.09 0,.16 -24,.27 -20,.5 44|s 0 0"
                        + "|B 0 0 0|E 0 0|R 0 -10 11 0,.05 4 6 12,.09 8 4 20,.15 27 2 27,.25 26 2 26,.36 4 7 8,.44 -12 9 0,.5 -14 8 0|L 0 8 -7 0,.16 -3 -5 0,.36 2 -6 0,.5 12 -6 0",
                },
            },
            [WeaponId.FumaShuriken] = new[]
            {
                // flung up into its circle off a turn; then a hand leads it round, and it's snatched out of the air
                new NjAlt
                {
                    Hold = "g 0 1|h 0 23 9 42,1 7 27 42,2 -15 13 46,3 6 -8 50,4 23 9 42|b 0 0 0|l 0 10 -5 30|c 0 6,2 4,4 6|n 0 14,1 5,2 -9,3 4,4 14|w 0 0,1 48,2 80,3 -36,4 0|s 0 0,1 8,2 0,3 -8,4 0|R 0 -12 9 0|L 0 11 -7 0",
                    Go = "h 0 -14 20 20,.09 -10 24 18,.2 24 12 40,.3 8 10 58,.45 6 12 56|b 0 100 0|l 0 14 -8 26,.2 -8 -18 24,.45 10 -5 30|y 0 0,.09 -26,.36 360|u .08 0,.2 8,.36 0|c 0 9,.09 11,.2 1,.36 9,.5 5|n 0 24,.09 28,.2 0,.3 -14,.5 0|w 0 30,.09 44,.2 -20,.5 0|s 0 0"
                        + "|R 0 -10 12 0,.2 -4 8 8,.36 -12 10 0|L 0 10 -11 0,.2 6 -7 6,.36 12 -9 0",
                    End = "h 0 25 10 44,.07 26 8 42,.16 6 22 34,.28 -14 24 24,.5 -8 19 33|b 0 0 20,.16 60 20,.28 140 0,.5 150 40|l 0 6 -14 30,.28 18 -6 26|c 0 3,.07 2,.28 12,.5 7|n 0 14,.07 20,.28 24,.5 12|w 0 -24,.07 -34,.28 56,.5 44|s 0 0|g 0 0"
                        + "|R 0 -12 9 0,.07 -10 9 4,.16 -18 12 0,.28 -18 12 0,.5 -14 8 0|L 0 13 -7 0,.5 12 -6 0",
                },
                // tossed up, and the hands shut on a sign: it circles on its own; opened, the star slaps back into the palm
                new NjAlt
                {
                    Hold = "g 0 2|h 0 11 1.5 38,2 11 1.5 39,4 11 1.5 38|b 0 90 80|l 0 11 -1.5 38,2 11 -1.5 39,4 11 -1.5 38|c 0 2,2 1,4 2|n 0 4,2 1,4 4|w 0 0|s 0 0|R 0 -1 5 0|L 0 1 -5 0",
                    Go = "h 0 6 18 18,.07 8 18 15,.17 10 13 60,.26 10 10 56,.36 11 1.5 36,.5 11 1.5 38|b 0 90 0|l 0 8 -12 26,.17 6 -16 24,.36 11 -1.5 36|g 0 0,.33 0,.35 2|c 0 8,.07 10,.17 -1,.36 5,.5 2|u .1 0,.18 5,.27 0|n 0 20,.07 26,.17 -18,.28 -10,.36 14,.5 4|w 0 14,.17 0|s 0 0"
                        + "|R 0 -6 9 0,.3 -1 5 0|L 0 6 -9 0,.3 1 -5 0",
                    End = "g 0 0|h 0 14 8 38,.08 22 12 38,.18 2 22 36,.3 -8 24 28,.5 -8 19 33|b 0 0 30,.18 80 30,.5 150 40|l 0 14 -8 36,.08 10 -20 34,.5 20 -4 26|c 0 2,.08 1,.22 9,.5 7|n 0 0,.08 -6,.22 18,.5 12|w 0 0,.08 -14,.22 60,.5 44|s 0 0"
                        + "|R 0 -1 5 0,.18 -14 9 0|L 0 1 -5 0,.12 6 -6 5,.24 12 -6 0",
                },
            },
            [WeaponId.Nodachi] = new[]
            {
                // round with the blade into the guard, light on the front foot; round again, low, into the storm
                new NjAlt
                {
                    Hold = "c 0 5,2 5.8,4 5|n 0 2,2 4,4 2|w 0 -10|s 0 0|B 0 0 0|E 0 4|R 0 -9 6 0|L 0 11 -2 1.6",
                    Go = "y 0 0,.32 -360|u .02 0,.14 6,.28 0|c 0 8,.14 1,.3 8,.46 5|n 0 16,.14 0,.3 10,.46 2|w 0 20,.3 -10|s 0 0|B 0 0 0,.12 -26 0,.3 0 0|E 0 0,.12 8,.3 4|R 0 -8 10 0,.14 -2 6 8,.3 -9 6 0|L 0 8 -10 0,.14 5 -5 7,.3 12 -3 0",
                    End = "y 0 0,.34 360|u 0 0|c 0 6,.12 12,.32 11,.5 7|n 0 10,.12 30,.32 24,.5 12|w 0 0,.32 44|s 0 0|B 0 0 0,.12 14 0,.32 0 0|E 0 0,.12 -6,.32 0|R 0 -9 8 0,.12 -4 14 0,.34 -14 9 0|L 0 11 -4 0,.12 9 -14 0,.34 12 -7 0",
                },
                // the blood flicked off it, and the point brought up by the ear, side on; then over the head and stamped down behind
                new NjAlt
                {
                    Hold = "c 0 8,2 8.8,4 8|n 0 6|w 0 40|s 0 -6|B 0 -2 0|E 0 13,2 13.8,4 13|R 0 -15 7 0|L 0 14 -5 0",
                    Go = "c 0 4,.08 9,.2 5,.34 8|n 0 0,.08 26,.2 0,.34 6|w 0 40,.08 -44,.2 0,.34 40|s 0 -8,.08 10,.34 -6|B 0 -14 0,.08 30 -14,.2 -8 0,.34 -2 0|E 0 4,.08 -8,.34 13|u 0 0|R 0 -8 9 0,.12 -8 9 5,.24 -16 7 0,.34 -15 7 0|L 0 10 -8 0,.34 14 -5 0",
                    End = "c 0 4,.12 -1,.24 12,.36 10,.5 7|n 0 -4,.12 -18,.24 34,.36 26,.5 12|w 0 0,.12 0,.24 48,.5 44|s 0 0|B 0 -20 0,.12 -46 0,.24 12 0,.5 0 0|E 0 10,.12 18,.24 -4,.5 0|u .05 0,.12 5,.2 0|R 0 -12 8 0,.24 -15 10 0,.5 -14 8 0|L 0 12 -5 5,.12 10 -5 13,.22 14 -8 0,.5 12 -6 0",
                },
            },
            [WeaponId.AcupunctureNeedles] = new[]
            {
                // drawn from crossed arms and flung open, dropped into a long low step
                new NjAlt
                {
                    Leaves = 0.1f,
                    Go = "h 0 10 -11 37,.05 10 -12 38,.1 25 4 32,.17 17 25 34,.4 14 27 32,.62 13 15 33|b 0 -80 30,.05 -90 30,.1 0 0,.17 60 0,.4 60 5,.62 -10 20|l 0 10 11 33,.05 10 12 34,.1 25 -4 30,.17 17 -25 34,.4 14 -27 32,.62 -2 -25 33"
                        + "|c 0 2,.1 9,.17 11,.4 10.5,.62 -1|n 0 6,.05 10,.1 30,.17 26,.4 22,.62 3|w 0 0|s 0 0|u 0 0|R 0 -4 4 0,.1 -17 6 0,.4 -17 6 0,.62 0 1.5 0|L 0 8 -4 6,.1 18 -5 0,.4 18 -5 0,.5 12 -5 5,.62 5 -4 10.5",
                },
                // out of the back of the hand, and right round after it on one foot
                new NjAlt
                {
                    Leaves = 0.09f,
                    Go = "h 0 4 -15 34,.04 2 -17 34,.09 26 6 34,.16 14 25 38,.42 4 25 40,.6 13 15 33|b 0 -120 10,.09 0 0,.16 80 10,.42 80 30,.6 -10 20|l 0 6 -12 26,.09 -6 -20 30,.2 -4 -24 42,.42 0 -22 46,.6 -2 -25 33"
                        + "|y 0 0,.04 -34,.09 0,.46 360|c 0 4,.04 6,.09 1,.3 -1.5,.46 3,.6 -1|u .06 0,.2 7,.38 5,.46 .6|n 0 10,.09 14,.2 -6,.46 12,.6 3|w 0 -30,.09 20,.2 10,.6 14|s 0 0,.2 -8,.46 0|R 0 0 1.5 0|L 0 6 -4 8,.12 -6 -7 13,.3 -9 -8 15,.46 4 -5 11,.6 5 -4 10.5",
                },
            },
            [WeaponId.SpiritFan] = new[]
            {
                // the fan swept right across at arm's length, off the ground and round after it; down behind the open fan
                new NjAlt
                {
                    Go = "h 0 9 -20 28,.05 26 -4 30,.1 20 20 36,.2 -4 27 42,.4 12 16 34,.62 14 5 38,.85 14 6 38|b 0 -110 0,.05 -20 0,.1 60 10,.2 110 30,.4 40 30,.62 -70 60,.85 -70 60|l 0 -4 -18 24,.1 -14 -14 30,.2 -8 -22 44,.4 -6 -22 34,.62 -10 -18 30"
                        + "|y .06 0,.46 360|u 0 0,.08 2,.22 12,.36 9,.46 0|c 0 8,.05 6,.12 -1,.34 -1,.5 11,.7 10,1 0|n 0 24,.05 16,.12 -4,.34 0,.5 26,.7 22,1 3|w 0 -44,.05 0,.1 34,.2 30,.5 -20,.85 -10|s 0 -6,.1 8,.5 0|R 0 -8 8 0,.1 -4 4 0,.24 -6 5 7,.46 -14 8 0,.8 -10 7 0,1 0 1.5 0|L 0 12 -6 0,.12 8 -7 9,.24 4 -8 13,.46 13 -9 0,.8 11 -8 0,1 5 -4 10",
                },
                // up, and the fan brought down with both hands and all its weight, onto a knee
                new NjAlt
                {
                    Go = "h 0 4 5 60,.03 6 4 61,.1 25 4 16,.35 24 4 14,.55 16 10 28|b 0 180 50,.03 170 70,.1 0 -24,.35 0 -20,.55 -20 30|l 0 4 -4 58,.03 6 -4 59,.1 22 -3 15,.35 21 -3 13,.55 4 -20 30"
                        + "|u 0 13,.04 12,.1 0|c 0 -1,.04 0,.1 14,.35 13.5,.6 0|n 0 -18,.04 -10,.1 50,.35 46,.6 3|w 0 0|s 0 0|y 0 0|R 0 -6 3 9,.04 -7 4 8,.1 -16 7 0,.35 -16 7 0,.6 0 1.5 0|L 0 10 -4 12,.04 11 -5 10,.1 13 -8 0,.35 13 -8 0,.5 9 -6 6,.6 5 -4 10",
                },
            },
            [WeaponId.Ofuda] = new[]
            {
                // slapped out low; two fingers up till it goes off, and cut down with it
                new NjAlt
                {
                    Leaves = 0.09f,
                    Hold = "g 0 1|h 0 -6 19 22|b 0 120 -10|l 0 13 -2 38,2 13 -2 39,4 13 -2 38|c 0 9,2 8.4,4 9|n 0 12,2 9,4 12|w 0 24|s 0 0|u 0 0|R 0 -14 9 0|L 0 13 -7 0",
                    Go = "h 0 -6 18 16,.04 -4 18 15,.09 27 3 26,.2 26 4 26,.36 -6 19 22|b 0 160 -10,.09 0 -5,.2 0 0,.36 120 -10|l 0 12 -8 34,.09 -10 -16 26,.2 -8 -16 26,.36 13 -2 38|g .3 0,.34 1|c 0 7,.09 12,.2 11,.36 9|n 0 18,.09 38,.2 34,.36 12|w 0 40,.09 -34,.2 -30,.36 24|s 0 0|u 0 0"
                        + "|R 0 -6 6 0,.09 -17 8 0,.36 -14 9 0|L 0 10 -6 5,.09 18 -7 0,.36 13 -7 0",
                    End = "g 0 1,.3 1,.34 0|h 0 -8 20 22,.4 13 14 31|b 0 120 -10,.4 -10 20|l 0 10 -4 48,.03 10 -4 50,.09 20 -10 20,.26 18 -11 19,.45 -4 -22 38|c 0 6,.09 12,.26 11,.45 0|n 0 0,.09 30,.26 26,.45 4|w 0 30,.09 -14,.45 10|s 0 0|u 0 0|R 0 -14 9 0,.3 -12 8 0,.45 0 1.5 0|L 0 13 -7 0,.3 12 -6 0,.45 5 -4 10",
                },
                // flicked away, its back already turned: arms folded, it doesn't look
                new NjAlt
                {
                    Leaves = 0.08f,
                    Hold = "e 0 1|y 0 180|g 0 0|h 0 10 -7 34|b 0 -90 60|l 0 11 7 31|c 0 0,2 -.6,4 0|n 0 -3,2 -5,4 -3|w 0 0|s 0 0|u 0 0|R 0 -1 5 0|L 0 1 -5 0",
                    Go = "e .13 0,.2 1|h 0 6 -14 34,.03 5 -15 35,.08 27 4 34,.14 20 20 34,.34 10 -7 34|b 0 -120 30,.08 0 0,.14 60 0,.34 -90 60|l 0 4 -14 26,.14 -4 -18 26,.34 11 7 31|y .08 0,.32 180|c 0 2,.08 4,.2 1,.34 0|n 0 10,.08 16,.2 4,.34 -3|w 0 -30,.08 20,.2 30,.34 0|s 0 0|u 0 0"
                        + "|R 0 0 3 0,.34 -1 5 0|L 0 6 -4 7,.1 7 -4 5,.22 4 -6 4,.34 1 -5 0",
                    End = "e 0 1,.3 1,.36 0|y 0 180,.16 180,.42 360|h 0 10 -7 32,.05 10 -7 34,.2 12 2 32,.42 13 14 31|b 0 -90 60,.42 -10 20|l 0 11 7 29,.05 11 7 31,.2 4 -12 34,.42 -4 -22 38|c 0 4,.05 5,.16 1,.42 0|n 0 14,.05 16,.16 0,.42 4|w 0 0,.16 -16,.42 10|s 0 0|u 0 0|R 0 -1 5 0,.42 0 1.5 0|L 0 1 -5 0,.3 4 -5 5,.42 5 -4 10",
                },
            },
            [WeaponId.TwinTessen] = new[]
            {
                // the crane rears, a knee drawn up, higher the longer it's held; then the foot comes down and both wings with it
                new NjAlt
                {
                    Hold = "u 0 .6|c 0 0,1 -2|n 0 4,.4 -8,1 -22|w 0 0|s 0 0|B 0 0 0,1 -12 0|E 0 0,1 9|R 0 0 1.5 0|L 0 6 -4 9,.4 9 -3 15,1 12 -2 21",
                    Go = "u 0 5,.05 2,.09 0|c 0 -2,.09 12,.3 11,.6 0|n 0 -20,.09 48,.3 42,.6 3|w 0 0|s 0 0|B 0 -14 0,.09 16 0,.3 10 0,.6 0 0|E 0 9,.09 -5,.3 -3,.6 0|R 0 -4 3 0,.09 -18 6 0,.3 -18 6 0,.6 0 1.5 0|L 0 16 -3 16,.09 20 -6 0,.3 20 -6 0,.48 12 -5 6,.6 5 -4 10.5",
                },
                // wound down and round like a spring; let go, it's up in the air and round
                new NjAlt
                {
                    Hold = "u 0 0|c 0 3,.4 9,1 13|n 0 8,1 30|w 0 0,.4 -40,1 -72|s 0 0,1 -8|B 0 0 0,1 10 -16|E 0 0,1 -4|R 0 -6 9 0|L 0 8 -9 0",
                    Go = "y 0 -40,.42 360|u 0 1,.12 15,.24 15,.4 0|c 0 9,.06 0,.3 -2,.42 11,.7 0|n 0 24,.08 -8,.3 0,.42 26,.7 3|w 0 -40,.1 30,.42 0|s 0 0|B 0 0 0,.12 -10 0,.42 10 0,.7 0 0|E 0 -2,.12 5,.42 -3,.7 0"
                        + "|R 0 -6 9 0,.14 -5 5 6,.3 -8 6 8,.42 -13 9 0,.6 -8 6 0,.7 0 1.5 0|L 0 8 -9 0,.14 8 -8 13,.3 3 -8 12,.42 13 -9 0,.6 9 -6 4,.7 5 -4 10.5",
                },
            },
            [WeaponId.Shuriken] = new[]
            {
                // drawn off the back like a great sword, swung down and round, and laid on the shoulder; and slung back
                new NjAlt
                {
                    Hold = "g 0 0|h 0 5 14 36,2 5 14 37,4 5 14 36|b 0 165 40|l 0 13 -10 21|c 0 4,2 3.2,4 4|n 0 8,2 6,4 8|w 0 26|s 0 6|R 0 -11 8 0|L 0 10 -8 0",
                    Go = "h 0 -8 6 46,.08 -9 5 50,.18 14 6 56,.28 27 8 28,.38 6 24 20,.56 5 14 36|b 0 180 70,.08 180 80,.18 60 70,.28 0 -10,.38 110 -20,.56 165 40|l 0 14 -8 22,.18 12 -10 30,.28 -6 -18 24,.56 13 -10 21|c 0 7,.08 9,.18 1,.28 11,.38 10,.56 4|n 0 20,.08 24,.18 -10,.28 38,.38 24,.56 8"
                        + "|w 0 30,.08 40,.28 -30,.38 34,.56 26|s 0 0,.56 6|u .1 0,.19 5,.28 0|R 0 -11 8 0,.28 -14 9 0|L 0 9 -8 0,.14 10 -8 6,.28 14 -8 0",
                    End = "h 0 10 18 40,.1 16 14 58,.2 -8 7 52,.3 -8 8 44,.5 -11 15 27|b 0 150 40,.1 90 80,.2 180 80,.5 160 25|l 0 13 -10 21,.3 6 -16 30,.5 15 -9 6|c 0 4,.1 1,.24 6,.5 8|n 0 8,.1 -10,.24 24,.5 44|w 0 20,.1 -10,.24 34,.5 24|s 0 0|u 0 0|R 0 -11 8 0|L 0 9 -8 0",
                },
                // spun up on a fingertip and kept turning there, a hand on the hip; and flipped away
                new NjAlt
                {
                    Hold = "g 0 0|h 0 3 10 58|b 0 0 0,4 1440 0|l 0 3 -13 25|c 0 1,1 0,2 1,3 0,4 1|n 0 -3|w 0 12|s 0 -6,2 -4,4 -6|R 0 -5 6 0|L 0 6 -7 0",
                    Go = "h 0 10 16 20,.08 12 17 17,.2 4 11 60,.4 3 10 58|b 0 0 0,.4 720 0|l 0 12 -10 24,.4 3 -13 25|c 0 8,.08 10,.2 -1,.4 1|n 0 26,.08 30,.2 -12,.4 -3|w 0 30,.08 36,.2 0,.4 12|s 0 0,.4 -6|u .1 0,.2 5,.3 0|R 0 -11 8 0,.3 -5 6 0|L 0 9 -8 0,.3 6 -7 0",
                    End = "h 0 3 10 60,.08 5 8 62,.2 12 12 40,.32 0 20 24,.5 -11 15 27|b 0 0 0,.2 360 0,.5 520 25|l 0 3 -13 25,.2 12 -8 34,.5 15 -9 6|c 0 0,.08 -1,.2 5,.5 8|n 0 -4,.08 -8,.2 20,.5 44|w 0 10,.32 34,.5 24|s 0 0|u 0 0,.08 4,.18 0|R 0 -5 6 0,.4 -11 8 0|L 0 6 -7 0,.4 9 -8 0",
                },
            },
            [WeaponId.DragonFangKunai] = new[]
            {
                // out of the air onto the mark, the kunai first, in both hands
                new NjAlt
                {
                    Go = "h 0 10 2 56,.05 14 2 52,.12 20 2 14,.34 19 2 13,.6 -11 15 27|b 0 0 -50,.05 0 -64,.12 0 -74,.34 0 -72,.6 160 25|l 0 9 -2 58,.05 13 -2 54,.12 19 -2 17,.34 18 -2 16,.5 14 -10 14,.6 15 -9 6"
                        + "|u 0 26,.05 18,.12 0|c 0 -2,.05 0,.12 14,.34 13.5,.6 8|n 0 -14,.05 6,.12 52,.34 50,.6 44|w 0 0,.34 0,.6 24|s 0 0|R 0 -9 5 9,.05 -10 5 9,.12 -15 8 0,.6 -11 8 0|L 0 -5 -5 13,.05 4 -6 10,.12 11 -10 0,.6 9 -8 0",
                },
                // in low and spinning, the blade out behind the fist; it slides to a stop on a hand
                new NjAlt
                {
                    Go = "h 0 6 25 24,.2 10 26 22,.32 -12 22 34,.55 -11 15 27|b 0 100 0,.2 110 -5,.32 170 30,.55 160 25|l 0 -4 -20 26,.2 8 -14 6,.32 12 -13 2,.55 15 -9 6|y 0 -350,.24 0|u 0 3,.08 0|c 0 9,.2 13,.34 12.5,.55 8|n 0 24,.2 36,.34 46,.55 44|w 0 30,.2 0,.34 34,.55 24|s 0 0,.2 -10,.55 -6"
                        + "|R 0 -8 12 0,.24 -20 13 0,.4 -19 12 0,.55 -11 8 0|L 0 10 -10 0,.24 9 -9 0,.55 9 -8 0",
                },
            },
            [WeaponId.Nunchaku] = new[]
            {
                // light on its feet: it bounces from one to the other behind the discs; then all of it goes into the lash
                new NjAlt
                {
                    Hold = "u 0 0,.5 4,1 0,1.5 4,2 0|c 0 7,.5 2,1 7,1.5 2,2 7|n 0 14|w 0 16,1 -16,2 16|s 0 -8,1 8,2 -8|B 0 0 0|E 0 0|R 0 -8 8 0,.5 -9 8 3,1 -10 7 0,1.5 -9 8 5,2 -8 8 0|L 0 9 -7 0,.5 9 -7 5,1 8 -8 0,1.5 9 -7 3,2 9 -7 0",
                    Go = "u 0 0,.12 5,.22 0|c 0 7,.1 3,.25 12,.4 11,.6 6|n 0 4,.1 -14,.25 46,.4 42,.6 14|w 0 0|s 0 0|B 0 0 0,.12 -12 0,.25 10 0,.6 0 0|E 0 0,.12 6,.25 0|R 0 -9 8 0,.25 -19 8 0,.4 -19 8 0,.6 -9 8 0|L 0 9 -7 0,.12 11 -7 9,.25 20 -7 0,.4 20 -7 0,.6 9 -7 0",
                },
                // planted wide, the shoulders rolling with them; then it leaps in behind a knee
                new NjAlt
                {
                    Hold = "u 0 0|c 0 11,.5 12,1 11,1.5 12,2 11|n 0 22|w 0 26,1 -26,2 26|s 0 -9,1 9,2 -9|B 0 0 8,1 0 -8,2 0 8|E 0 -3|R 0 -3 16 0|L 0 3 -16 0",
                    Go = "u 0 0,.06 0,.18 15,.25 12,.33 0|c 0 13,.06 14,.18 0,.33 12,.6 11|n 0 26,.06 30,.18 -12,.25 26,.33 40,.6 22|w 0 0|s 0 0|B 0 0 0,.16 -14 0,.27 12 0,.6 0 0|E 0 0,.16 8,.33 -3|R 0 -5 14 0,.18 -9 6 5,.33 -16 10 0,.6 -3 16 0|L 0 5 -14 0,.16 14 -3 20,.24 14 -4 16,.33 14 -10 0,.6 3 -16 0",
                },
            },
        };

        NjAlt NjAltOf(Player p) => NjAltLook != null && NjAlts.TryGetValue(p.Weapon.Id, out var looks) ? looks[NjAltI] : null;

        /// Its Alt is on: held, or its other stance.
        bool NjAltOn(Player p, NjBody b)
        {
            switch (p.Weapon.Id)
            {
                case WeaponId.Kusarigama: return p.KusariWhirl;
                case WeaponId.FumaShuriken: return p.FumaStance == 1;
                case WeaponId.Nodachi: return p.NodStance == 1;
                case WeaponId.Shuriken: return p.StarStance == 1;
                case WeaponId.TwinTessen: return p.TtCharging;
                case WeaponId.Nunchaku: return p.NunGuard;
                case WeaponId.Ofuda: return b.Charm != null && (KtClock - b.CharmAt < 0.95f || game.Zones.ContainsKey(b.Charm.Id));
                default: return false;
            }
        }

        /// Where in its Hold it is: a turn of the weight or the star (0 to 4, from ahead to its right), a charge (0 to 1), or time going round.
        float NjAltTime(Player p, float now)
        {
            switch (p.Weapon.Id)
            {
                case WeaponId.Kusarigama: return Mathf.Repeat((p.KusariAng - p.Aim) / MathX.Tau, 1f) * 4f;
                case WeaponId.FumaShuriken: return Mathf.Repeat((Game.FumaBaseAng(p, p.FumaClock) - p.Aim) / MathX.Tau, 1f) * 4f;
                case WeaponId.TwinTessen: return Mathf.Clamp01(p.TtCharge / Game.TtChargeFull) * (1f - 0.03f * (0.5f + 0.5f * Mathf.Sin(now * 50f)));
                case WeaponId.Nunchaku: return now * 2.6f % 2f;
                default: return now % 4f;
            }
        }

        /// The newest effect of a kind `p` made here.
        Effect NjAltFx(Player p, FxKind kind)
        {
            Effect best = null;
            foreach (var fx in FxOf(kind))
                if (fx.Kind == kind && fx.Pos.CloserThan(p.Pos, 60f) && (best == null || fx.T < best.T))
                    best = fx;
            return best;
        }

        /// Its Alt has just been pressed, let go or switched back: which move, and how long ago. Null: no.
        KtClip NjAltBegan(Player p, NjBody b, float now, bool fresh, out float age)
        {
            age = 0f;
            var a = NjAltOf(p);
            if (a == null)
                return null;
            if (p.Weapon.Id == WeaponId.Ofuda)  // (the charm it threw, once it sticks)
                foreach (var z in game.Zones.Values)
                    if (z.Kind == ZoneKind.BlastOfuda && z.Owner == p.Id && (b.Charm == null || z.Id > b.Charm.Id))
                        b.Charm = z;
            bool on = NjAltOn(p, b), was = fresh ? on : b.AltOn;
            b.AltOn = on;
            NjMove move = null;
            Effect fx = null;
            switch (p.Weapon.Id)
            {
                case WeaponId.Kusarigama:
                    if (was && !on && b.AltFor > Game.KusariSnapMin)
                        move = a.Go;
                    b.AltFor = p.KusariHeld;
                    break;
                case WeaponId.FumaShuriken: case WeaponId.Nodachi: case WeaponId.Shuriken: move = on == was ? null : on ? a.Go : a.End; break;
                case WeaponId.BoStaff: meleeNewest.TryGetValue(p.Id, out fx); fx = fx != null && fx.Kind == FxKind.StaffShove ? fx : null; break;
                case WeaponId.SpiritFan: fx = NjAltFx(p, FxKind.SpiritGale); break;
                case WeaponId.TwinTessen: fx = NjAltFx(p, FxKind.TessenGust); break;
                case WeaponId.Nunchaku: fx = NunFxOf(p.Id); fx = fx != null && Mathf.RoundToInt(fx.Radius) % 10 == 5 ? fx : null; break;
                case WeaponId.AcupunctureNeedles: case WeaponId.Ofuda:
                    if (b.AltThrew && b.Threw > b.Took)
                    {
                        b.Took = b.Threw; b.AltThrew = false;
                        age = now - b.Threw + a.Leaves - NjSnap;
                        if (p.Weapon.Id == WeaponId.Ofuda)
                        {
                            b.Charm = b.Charm ?? new Zone(); b.CharmAt = now; b.AltOn = true;
                        }
                        return a.Go.Clip;
                    }
                    if (was && !on)
                        move = a.End;
                    break;
                case WeaponId.DragonFangKunai:  // (the mark is used up, and it's there)
                    if (!fresh && b.MarkT > 0.1f && p.KunaiMarkT <= 0f && p.Pos.CloserThan(b.Mark, 60f) && !b.MarkBy.CloserThan(b.Mark, 40f))
                        move = a.Go;
                    b.MarkT = p.KunaiMarkT; b.Mark = p.KunaiMarkT > 0f ? p.KunaiMark : b.Mark; b.MarkBy = p.Pos;
                    break;
            }
            if (fx != null && fx != b.AltFx && fx.T < 0.25f)
            {
                b.AltFx = fx; b.Step = p.Weapon.Id == WeaponId.Nunchaku ? fx : b.Step;
                move = a.Go; age = fx.T;
            }
            return move?.Clip;
        }

        /// Its rest is what it keeps to while its Alt is on; how far it is in it.
        float NjAltKeep(Player p, NjBody b, float now, float dt, float[] v)
        {
            var a = NjAltOf(p);
            if (a?.Hold == null)
                return 0f;
            b.AltKeep = Mathf.MoveTowards(b.AltKeep, NjAltOn(p, b) ? 1f : 0f, dt / 0.2f);
            float on = KtSoft(b.AltKeep), t = NjAltTime(p, now);
            if (on <= 0f)
                return 0f;
            var c = a.Hold.Clip;
            for (int k = 0; k < KtN; k++)
                if (c.T[k] != null)
                    v[k] += (c.At(k, t, v[k]) - v[k]) * on * (k >= KtYaw && k < KtFootR ? 1f - 0.5f * b.Run : 1f);
            if (a.Turns)
                v[KtYaw] = (p.KusariWhirl ? t * 90f : 0f) * on;
            return on;
        }

        /// How far its hands are off what it swings, in its Alt.
        float NjAltHands(Player p, NjBody b, float now, float act)
        {
            var a = NjAltOf(p);
            if (a == null || !b.Alt || a.Loose < 0f || b.Kind != 1)
                return 0f;
            float t = now - b.At;
            return act * Mathf.Clamp01((t - a.Loose) / 0.04f + (a.Loose <= 0f ? 1f : 0f)) * Mathf.Clamp01((a.Caught - t) / 0.06f);
        }

        // --- The Kusarigama's whirl: the chain out of the hand that has it, to where the weight really is ----------------------------------------

        Vector3 njChainFrom, njChainTo;
        bool njWhirls;

        /// WpFlush, before its parts: the whirl's two ends, as its look has them.
        void NjAltChain(Player p)
        {
            njWhirls = false;
            if (NjAltOf(p) == null || p.Weapon.Id != WeaponId.Kusarigama || !p.KusariWhirl)
                return;
            float near = 1e9f;
            foreach (var w in wpItems)
            {
                string part = w.G == null ? "" : w.G.Name;
                var at = V3(w.At.x * mDir.X + w.At.y * mDir.Y, w.At.x * mSide.X + w.At.y * mSide.Y, w.At.z) / mU + V3(0f, 0f, MsHeldZ);
                if (part == "KusariWeight")
                {
                    njChainTo = at; njWhirls = true;
                }
                else if (part == "ChainLink" && at.x * at.x + at.y * at.y < near)
                {
                    near = at.x * at.x + at.y * at.y; njChainFrom = at;
                }
            }
        }

        /// NjPlace, a link or the weight of it.
        void NjWhirled(float[] v, ref Vector3 at, ref Vector3 x)
        {
            var hips = new Vector3(0f, 0f, KtHips);
            Vector3 from = KtV(v, KtLeft), to = KtUnturn(v, njChainTo - hips - new Vector3(0f, 0f, v[KtUp])) + hips;
            float f = Mathf.Clamp01((at - njChainFrom).magnitude / Mathf.Max(1f, (njChainTo - njChainFrom).magnitude));
            at = Vector3.Lerp(from, to, f);
            x = (to - from).normalized;
        }
    }
}
