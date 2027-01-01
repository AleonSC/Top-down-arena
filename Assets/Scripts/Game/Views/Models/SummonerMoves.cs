using System.Collections.Generic;
using UnityEngine;

namespace Arena
{
    /// The Summoner's moves in the 3D view (Docs/SummonerMoves3D.md): the body throws every shot, coils while it charges or pours, calls its Alt, and
    /// each ability and ultimate has a gesture of its own, whatever weapon is in hand (the Bear Totem: BearMoves.cs, the casts laid over it).
    /// A move is a few poses in time in the Katana's words (KtClip, KatanaMoves.cs): h the right hand, b the way what it holds points, l the left
    /// hand (g: on the shaft too), B the head (round, up), e and E how much light the weapon's head and the left hand give. h, l and y are to its
    /// right. Three layers: the guard, what a held button does (Ready, by its charge or its time), and the move (SmKits, SmCasts).
    /// What starts one is seen in what every screen already gets: a slot's charge spent, a bullet or bee leaving, an effect (SmSee). Nothing is
    /// sent for it. The body takes the pose in BmHero and HeroLean (KtOf), the hands in PvFigureArms, what they hold in WpHeld (SmPlace).
    public partial class ArenaApp
    {
        // --- The weapons' poses ------------------------------------------------------------------------------------------------

        sealed class SmKit
        {
            public string Guard, Ready, Shot, Alt, Idle;
            public string Spray, Snap;    // (the Imp Caller: its Alt while it's held, Alt the letting go; the finger snap)
            public string[] Combo;        // (the Bone Guard, the Wisp Lantern: a clip a step)
            public float Head = 28f;      // from the hand to what shines on it
            public float Grip = 10f;      // from the hand to where the left one takes the shaft
            public bool Charged;          // its ready pose goes by its charge, not by time
            public Rgba Glow;             // its light
            public KtClip GuardC, ReadyC, ShotC, AltC, IdleC, SprayC, SnapC;
            public KtClip[] ComboC;
        }

        static readonly Dictionary<WeaponId, SmKit> SmKits = new Dictionary<WeaponId, SmKit>
        {
            // Golem Staff: heavy, planted. Drawn: hauled back over the shoulder, a hand out at the mark; let go: heaved over the top.
            [WeaponId.GolemStaff] = new SmKit
            {
                Glow = new Rgba(1f, 0.66f, 0.3f), Head = 31f, Grip = -9f, Charged = true,
                Guard = "h 0 13 13 21|b 0 -6 56|l 0 9 -13 21|c 0 2|n 0 7|w 0 10|R 0 -4 8|L 0 5 -8",
                Ready = "h 0 12 14 30,.25 5 15 40,1 0 14 43|b 0 -6 70,.25 -8 112,1 -10 142|l 0 14 -11 26,.25 19 -8 31,1 22 -5 34|c 0 2,1 6|n 0 5,1 -10|w 0 14,1 40|s 0 0,1 6|R 0 -5 8,1 -10 9|L 0 6 -8,1 9 -8|B 0 0 0,1 0 6|e 0 0,1 .55",
                Shot = "h 0 6 13 47,.05 19 7 41,.1 24 3 23,.2 23 3 21,.36 17 9 24|b 0 -6 108,.05 -4 40,.1 0 -16,.2 0 -20,.36 -4 24|l 0 18 -6 33,.1 -2 -15 25,.24 -4 -15 24,.36 6 -13 22"
                    + "|c 0 1,.1 9,.2 8,.36 3|n 0 -8,.05 14,.1 38,.2 34,.36 10|w 0 34,.05 0,.1 -30,.2 -28,.36 4|u 0 0,.04 4,.1 0|R 0 -9 9,.1 13 7,.22 12 7,.36 -4 8|L 0 8 -8,.1 -9 -9,.22 -9 -9,.36 5 -8|e 0 1,.12 1,.3 0",
                // Rally: struck on the floor, then flung at the spot
                Alt = "h 0 12 11 34,.07 11 10 42,.14 16 9 17,.24 16 9 17,.34 23 6 34,.5 21 7 32|b 0 -4 74,.14 0 80,.24 0 78,.34 0 12,.5 0 14|l 0 14 -11 28,.14 6 -14 40,.24 4 -13 44,.34 24 -7 33,.5 23 -8 32"
                    + "|c 0 0,.07 -1,.15 10,.24 8,.34 4|n 0 -4,.07 -8,.15 28,.24 18,.34 26,.5 18|w 0 10,.15 0,.24 -16,.34 18|R 0 -5 8,.34 -9 9|L 0 6 -8,.34 13 -7|e .08 0,.15 1,.5 .5,.6 0|E .24 0,.32 1,.5 0",
                Idle = "h 0 13 13 21,.4 14 12 25,1 14 12 25,1.3 14 12 19,1.7 13 13 21|b 0 -6 56,.4 -4 84,1.7 -4 84,2.1 -6 56|l 0 9 -13 21,.4 14 6 38,1 14 6 39,1.5 9 -13 21|B .3 0 0,.5 14 10,1 14 10,1.4 0 -8,1.8 0 0|c 0 2,1.2 1,1.32 4,1.7 2|e .3 0,.6 .6,1.2 .8,1.7 0",
            },
            // Wyvern Staff: a falconer, the left arm out for it to come back to. Breathing: the staff levelled, the arm thrown at them.
            [WeaponId.WyvernStaff] = new SmKit
            {
                Glow = new Rgba(1f, 0.5f, 0.24f), Head = 32f, Grip = -9f,
                Guard = "h 0 12 14 23|b 0 -4 54|l 0 15 -12 31|c 0 1.5|n 0 5|w 0 14|R 0 -4 7|L 0 6 -7",
                Ready = "h 0 14 13 30,.12 20 8 29|b 0 -4 40,.12 -2 9|l 0 18 -10 36,.12 23 -9 34|c 0 2,.12 4|n 0 0,.12 18|w 0 20,.12 6|R 0 -6 8,.12 -9 8|L 0 8 -7,.12 12 -7|e 0 .3,.12 .8",
                // Wyrm Slam: the arm goes up with it, and comes down
                Alt = "l 0 18 -10 36,.09 6 -10 56,.2 6 -10 57,.3 24 -7 17,.46 24 -7 16|h 0 13 13 30,.09 8 14 36,.2 8 14 38,.3 15 13 19,.46 15 13 19|b 0 -4 60,.2 -6 80,.3 -2 66,.46 -2 64"
                    + "|n 0 6,.1 -14,.2 -16,.3 36,.46 28|c 0 2,.1 0,.2 -1,.3 11,.46 8|u .1 0,.18 4,.24 5,.3 0|w 0 14,.2 -6,.3 26,.46 20|B 0 0 0,.1 0 30,.2 0 30,.3 0 -6|R 0 -5 7,.3 -10 8|L 0 7 -7,.3 12 -8|e .2 0,.3 1,.5 0|E 0 0,.09 1,.3 1,.5 0",
                Idle = "l 0 15 -12 31,.35 11 -9 39,.6 12 -9 38,.85 11 -9 39,1.3 15 -12 31|B .2 0 0,.4 -22 8,1.1 -22 8,1.4 0 0|n 0 5,.4 1,1.3 5|w 0 14,.4 18,1.3 14|e 0 0|E .3 0,.5 .4,1 .4,1.3 0",
            },
            // Sprite Staff: light on its feet, a flick from the toes.
            [WeaponId.SpriteStaff] = new SmKit
            {
                Glow = new Rgba(0.55f, 1f, 0.62f), Head = 28f, Grip = -8f,
                Guard = "h 0 12 13 23|b 0 -8 52|l 0 12 -7 28|c 0 .5|n 0 4|w 0 6|R 0 -3 5|L 0 4 -5",
                Ready = "h 0 9 14 31|b 0 14 76|l 0 16 -8 31|c 0 1|n 0 0|w 0 20|R 0 -5 6|L 0 7 -5|e 0 .35",
                Shot = "h 0 10 14 36,.05 20 9 34,.1 24 5 32,.19 21 5 27,.32 12 13 28|b 0 20 80,.05 0 28,.1 -16 4,.19 -30 -4,.32 6 58|l 0 14 -8 32,.1 -5 -17 27,.2 -6 -18 30,.34 12 -9 29"
                    + "|u 0 0,.06 3,.14 2,.24 0|c 0 2,.08 -2,.24 1|n 0 0,.1 16,.2 12,.34 3|w 0 26,.1 -24,.2 -26,.34 4|s 0 0,.1 -7,.3 0|R 0 -5 6,.1 9 5,.24 8 5,.34 -3 5|L 0 6 -5,.1 -9 -6,.24 -9 -6,.34 4 -5|e 0 1,.1 1,.26 0",
                // Bloom: up on the toes and once round, the staff over the head
                Alt = "h 0 12 10 34,.12 5 9 54,.42 5 9 55,.6 16 16 30|b 0 -8 80,.12 0 88,.42 0 88,.6 30 40|l 0 12 -9 26,.12 6 -13 50,.3 0 -20 46,.42 2 -20 44,.6 15 -16 27|y .04 0,.14 -40,.4 -330,.5 -360"
                    + "|u .02 0,.14 5,.34 5,.46 0|c 0 7,.12 -2,.42 0,.5 4,.6 1|n 0 16,.12 -8,.42 -10,.52 10|B .06 0 0,.14 0 22,.42 0 22,.56 0 0|e 0 .3,.12 1,.44 1,.66 0|E .1 0,.16 .8,.5 0",
                Idle = "l 0 12 -7 28,.3 16 -4 36,1.2 16 -4 37,1.5 12 -7 28|B .2 0 0,.4 -8 12,.7 -4 14,1.1 -10 10,1.4 0 0|s 0 0,.4 -4,.8 3,1.4 0|w 0 6,.4 0,1.4 6|e 0 0|E .3 0,.5 .7,1.2 .7,1.5 0",
            },
            // Treant Rod: a walking staff; the root is a whip crack.
            [WeaponId.TreantRod] = new SmKit
            {
                Glow = new Rgba(0.5f, 0.95f, 0.42f), Head = 29f, Grip = -9f,
                Guard = "h 0 14 12 24|b 0 2 74|l 0 6 -13 21|c 0 1.5|n 0 6|w 0 8|R 0 -3 6|L 0 4 -6",
                Ready = "h 0 5 15 38|b 0 10 112|l 0 18 -9 29|c 0 2|n 0 -6|w 0 26|R 0 -7 7|L 0 8 -7|e 0 .3",
                Shot = "h 0 6 14 46,.05 21 7 38,.09 25 4 25,.2 24 4 24,.27 14 10 34,.36 11 13 30|b 0 8 120,.05 0 34,.09 -6 -10,.2 -6 -8,.27 4 62,.36 6 84|l 0 16 -9 30,.09 -5 -15 26,.22 -5 -16 27,.36 12 -11 26"
                    + "|c 0 1,.09 8,.2 7,.28 2|n 0 -8,.05 12,.09 34,.2 30,.28 -4,.36 2|w 0 26,.09 -28,.2 -26,.28 10|R 0 -7 7,.09 13 6,.22 12 6,.36 -4 6|L 0 7 -7,.09 -9 -7,.22 -9 -7,.36 5 -6|e 0 .8,.09 1,.24 .6,.34 0",
                // (the chain's and Uproot's own clips: TreantRodMoves.cs; these two are its stand-ins)
                Alt = "h 0 14 8 46,.08 14 7 48,.16 18 3 19,.34 18 3 19,.52 14 13 36,.7 14 13 33|b 0 0 84,.7 2 82|g 0 0,.06 1,.36 1,.44 0|l 0 14 -8 40,.36 16 -6 20,.54 17 -11 45,.7 17 -11 43"
                    + "|u 0 0,.07 5,.16 0|c 0 0,.08 -2,.17 13,.34 11,.54 -1|n 0 -6,.08 -10,.17 30,.34 24,.54 -10,.7 -4|w 0 6,.17 0,.54 -8|R 0 -4 7,.17 -8 8|L 0 5 -7,.17 9 -8|B .3 0 -6,.54 0 18|e .1 0,.17 1,.6 .4,.75 0|E .36 0,.54 1,.75 0",
                Idle = "h 0 14 12 24,.3 14 12 24,.5 15 10 30,.68 15 10 22,.9 15 10 30,1.08 15 10 22,1.5 14 12 24|b 0 2 74,.5 0 84,1.1 0 84,1.5 2 74|c 0 1.5,.5 1,.7 4,.9 1,1.1 4,1.5 1.5|n 0 6,.7 12,.9 5,1.1 12,1.5 6|B .5 0 0,.7 0 -10,.9 0 0,1.1 0 -10,1.4 0 0|e .6 0,.7 .8,.86 0,1.1 .8,1.4 0",
            },
            // Spirit Chalk: a brush as long as an arm. Drawing: stooped over the line, its tip on the floor.
            [WeaponId.SpiritChalk] = new SmKit
            {
                Glow = new Rgba(0.72f, 0.92f, 1f), Head = 21f, Grip = -7f,
                Guard = "h 0 12 13 24|b 0 10 46|l 0 7 -13 24|c 0 1|n 0 5|w 0 8|R 0 -3 6|L 0 4 -6",
                Ready = "h 0 16 11 30,.12 19 9 21|b 0 0 0,.12 -4 -44|l 0 0 -15 28,.12 -5 -17 31|c 0 2,.12 7|n 0 12,.12 30|w 0 0,.12 -16|R 0 -5 7,.12 -8 8|L 0 6 -6,.12 11 -7|B 0 0 0,.12 0 -8|e 0 .3,.12 .9",
                // Ignite: struck across the air like a match
                Alt = "h 0 14 -7 18,.05 16 -8 17,.12 22 8 33,.18 13 19 44,.34 12 19 43|b 0 -60 -24,.05 -64 -30,.12 0 14,.18 50 62,.34 52 60|l 0 12 -10 26,.12 -2 -16 24,.22 17 -8 40,.27 20 -7 38,.36 20 -7 38"
                    + "|c 0 6,.12 3,.18 0|n 0 24,.12 10,.18 -8,.34 -4|w 0 -34,.12 0,.18 28,.34 22|R 0 7 7,.18 8 7|L 0 -6 -7,.18 -7 -7|e 0 .4,.08 1,.3 .7,.45 0|E .2 0,.25 1,.42 0",
                Idle = "h 0 12 13 24,.3 17 6 33,.5 18 0 37,.7 17 -5 32,.9 18 0 27,1.1 17 6 33,1.5 12 13 24|b 0 10 46,.3 -10 30,1.1 -10 30,1.5 10 46|B .3 0 0,.5 -6 8,.9 -6 -4,1.4 0 0|e .2 0,.35 1,1.1 1,1.3 0",
            },
            // Hive Censer: swung round and round as it pours, a hand leading the swarm.
            [WeaponId.HiveCenser] = new SmKit
            {
                Glow = new Rgba(1f, 0.82f, 0.34f), Head = 16f, Grip = -7f,
                Guard = "h 0 13 13 27|b 0 -4 26|l 0 9 -12 25|c 0 1|n 0 5|w 0 8|R 0 -3 6|L 0 4 -6",
                Ready = "h 0 16 11 31,.14 19 9 31|b 0 -4 20,.14 -4 12|l 0 16 -10 30,.14 22 -9 31|c 0 1,.14 2|n 0 6,.14 11|w 0 0,.14 4|R 0 -5 7,.14 -7 7|L 0 6 -6,.14 10 -7|e 0 .3,.14 .8|E 0 .2,.2 .6",
                // Hive Call: hoisted over the head, round it, and cast at them
                Alt = "h 0 10 13 40,.08 0 14 52,.18 6 0 54,.26 24 5 38,.42 23 6 34|b 0 0 50,.08 130 30,.18 270 26,.26 360 6,.42 360 4|l 0 14 -11 34,.12 6 -14 44,.26 23 -10 34,.42 23 -10 33"
                    + "|c 0 2,.1 -1,.27 6,.42 4|n 0 0,.1 -10,.27 28,.42 20|w 0 16,.1 26,.27 -18,.42 -12|u .04 0,.12 3,.24 0|R 0 -5 7,.27 11 6|L 0 6 -6,.27 -9 -7|e 0 .4,.1 1,.34 1,.5 0|E .2 0,.27 1,.48 0",
                Idle = "h 0 13 13 27,.3 14 9 34,1.1 14 9 34,1.4 13 13 27|b 0 -4 26,1.4 -4 26|l 0 9 -12 25,.35 19 -3 29,1.1 19 -3 30,1.4 9 -12 25|B .2 0 0,.4 0 -12,1.1 6 -12,1.3 0 0|n 0 5,.4 10,1.1 10,1.4 5|e .2 0,.5 .5,1 .5,1.3 0",
            },
            // Wolf Whistle: two fingers at the lips and the other hand leading it over them; let go, a breath and a blast, and the pack is sent.
            [WeaponId.WolfWhistle] = new SmKit
            {
                Glow = new Rgba(0.95f, 0.88f, 0.72f), Head = 9f, Grip = 0f,
                Guard = "h 0 12 9 27|b 0 -16 24|l 0 5 -14 21|c 0 2|n 0 8|w 0 6|R 0 -4 6|L 0 6 -6",
                Ready = "h 0 12 7 34,.1 13 4 40|b 0 -12 12,.1 -6 -2|l 0 12 -12 28,.1 20 -10 36,.3 25 -5 36|n 0 8,.12 12,.94 14|c 0 2,.12 7,.94 9|w 0 6,.3 10|R 0 -4 6,.12 -9 8|L 0 6 -6,.12 11 -7|e 0 0,.12 .8,.94 1",
                Shot = "h 0 13 4 40,.03 10 5 42,.08 16 3 39,.22 9 13 34,.48 9 14 28,1.05 12 9 27|b 0 -6 -2,.03 -6 12,.08 -6 -8,.48 -16 24|l 0 25 -5 36,.04 -4 -17 48,.1 26 -3 30,.38 25 -4 28,1.05 5 -14 21|n 0 14,.03 -10,.09 32,.38 26,1.05 8"
                    + "|c 0 9,.03 1,.1 8,.48 6,1.05 2|w 0 10,.03 -24,.1 22,.48 16,1.05 6|u 0 0,.05 3,.09 0|R 0 -9 8,.1 -11 8,1.05 -4 6|L 0 11 -7,.1 13 -7,1.05 6 -6|e 0 1,.1 1,.2 0",
                // Moon Howl: a deep breath, bent double, and up on the toes, head back: the howl; then the arm flung out after the pack
                Alt = "h 0 12 9 27,.1 13 4 37,.3 12 4 32,.46 7 4 50,1.2 7 4 50,1.38 9 14 36,1.5 8 15 30,1.75 8 15 30,2.05 12 9 27|b 0 -16 24,.1 -6 0,.3 -6 -22,.46 -6 46,1.2 -6 48,1.5 -16 24|l 0 5 -14 21,.1 12 -8 35,.3 11 -9 28,.48 -7 -22 36,1.2 -8 -22 38,1.34 -2 -18 50,1.46 25 -4 30,1.7 24 -5 28,2.05 5 -14 21"
                    + "|n 0 8,.1 14,.3 38,.46 -24,1.2 -27,1.46 28,1.7 18,2.05 8|c 0 2,.3 13,.46 0,1.2 -1,1.46 8,1.7 5,2.05 2|u .36 0,.5 4,.7 2,1.2 3,1.3 0|B 0 0 0,.3 0 -18,.46 0 36,1.2 0 38,1.46 0 0|w 0 6,1.34 -18,1.46 18,1.7 12,2.05 6"
                    + "|R 0 -4 6,.3 -5 8,.5 -9 9,1.46 -10 8,2.05 -4 6|L 0 6 -6,.3 7 -8,.5 9 -9,1.46 12 -7,2.05 6 -6|e .2 0,.44 1,1.25 1,1.5 .4,1.9 0",
                Idle = "h 0 12 9 27,.25 14 9 24,.4 15 8 33,.62 15 8 33,.8 14 9 25,1.1 12 9 27|b 0 -16 24,.25 -16 10,.4 -16 60,.6 344 60,.8 344 20,1.1 344 24|l 0 5 -14 21,1.1 5 -14 21|B .3 0 0,.45 8 16,.6 8 12,.85 0 0|c 0 2,.3 3,.45 1,.8 3,1.1 2",
            },
            // Wisp Lantern: held up to see by; the other hand sends the wisps, a clip for each step of the chain (Core/WispLantern.cs).
            [WeaponId.WispLantern] = new SmKit
            {
                Glow = new Rgba(0.5f, 0.82f, 1f), Head = 15f, Grip = -6f,
                Guard = "h 0 14 12 30|b 0 -6 12|l 0 7 -13 23|c 0 1|n 0 4|w 0 8|R 0 -3 6|L 0 4 -6",
                Ready = "h 0 14 12 30|b 0 -6 12|l 0 10 -10 27|c 0 1.5|n 0 6|w 0 2|R 0 -4 6|L 0 6 -6|e 0 .3|E 0 .2",
                Combo = new[]
                {
                    // Flick: waved off across it
                    "h 0 14 12 30,.1 12 12 34,.2 17 11 38,.45 15 12 32,.56 20 -4 32,.6 17.9 2.5 33|b 0 -6 12,.45 -6 12,.56 -40 20,.6 -16.7 21.8"
                        + "|l 0 7 -13 23,.06 12 6 30,.13 23 -8 34,.22 18 -20 34,.45 12 -6 30,.56 20 6 30,.6 18 -1.5 31.6|w 0 8,.06 -22,.14 26,.45 0,.56 -4,.6 -1.4|n 0 4,.06 -2,.14 18,.45 6,.56 20,.6 12.7"
                        + "|c 0 1,.14 4,.45 2,.56 7,.6 5.4|B 0 0 0,.6 0 6.7|R 0 -3 6,.14 -5 6,.56 -4 7,.6 -4 7|L 0 4 -6,.14 9 -6,.56 8 -7,.6 7.9 -7|e 0 0.2,.12 0.8,.4 0.2,.56 1,.6 0.9|E 0 0,.08 1,.24 1,.4 0,.56 1",
                    // Cross: both arms thrown open
                    "h 0 17.9 2.5 33,.08 12 21 36,.35 13 15 32|b 0 -16.7 21.8,.08 50 24,.35 0 16|l 0 18 -1.5 31.6,.08 12 -23 36,.35 10 -15 30|w 0 -1.4,.08 6,.35 2.2|n 0 12.7,.08 -8,.35 2|c 0 5.4,.08 1,.35 1.6"
                        + "|B 0 0 6.7,.35 0 14|R 0 -4 7,.35 -5.5 7|L 0 7.9 -7,.35 6 -7|e 0 0.9,.2 0.2,.35 0.5|E 0 1,.16 1,.35 0",
                    // Haunt: pushed at one of them
                    "h 0 14 12 30,.1 15 12 34,.5 14 12 31|b 0 -6 12|l 0 7 -13 23,.05 8 -6 42,.12 26 0 34,.3 26 0 33,.5 10 -12 28|w 0 8,.05 -14,.12 22,.3 20,.5 4|n 0 4,.05 -8,.12 18,.3 16,.5 4|c 0 1,.12 4,.5 2"
                        + "|B 0 0 0,.5 0 0.8|R 0 -3 6,.12 -8 7,.5 -3 6|L 0 4 -6,.12 11 -6,.5 4 -6|e 0 0.2,.5 0.2|E 0 0,.08 1,.3 1,.45 0,.5 0.2",
                    // Haunt again: two more
                    "h 0 11 13.5 30.2,.04 10 14 30,.14 15 12 34,.44 14.2 10.8 32.2|b 0 -6 12,.44 -5.7 12.5|l 0 4.4 -15.7 38.8,.14 24 -12 36,.32 23 -12 35,.44 12.6 -12 30.3|w 0 -17.9,.14 24,.32 20,.44 10"
                        + "|n 0 -7,.14 18,.32 16,.44 14.8|c 0 2.6,.14 4|B 0 0 1.1,.44 0 3.2|R 0 -4.4 6.2,.14 -8 7,.44 -8.7 7.9|L 0 6 -6,.14 11 -6,.44 11.9 -6.8|e 0 0.2,.44 0.3|E 0 0.9,.04 1,.32 1,.44 0",
                    // Tear out: the lantern held out on the line, then hauled back
                    "h 0 19.2 9.3 37.2,.03 20 9 38,.37 22 8 40,.49 2 16 34,.59 -4 18 33,.87 2 15 32,1.17 14 12 30|b 0 -0.6 22.5,.03 0 24,.37 0 28,.49 30 40,.59 40 46,1.17 -6 12"
                        + "|l 0 21.2 -7 31.5,.03 23 -6 32,.37 24 -5 34,.49 -2 -19 30,.59 -7 -20 30,.87 2 -16 26,1.17 7 -13 23|w 0 0.6,.03 0,.37 0,.49 26,.59 30,1.17 8|n 0 14,.03 14,.37 22,.49 -18,.59 -22,.87 -6,1.17 4"
                        + "|c 0 4,.03 4,.37 7,.49 6,.59 8,.87 4,1.17 1|B 0 0 3.8,.03 0 4,.49 0 20,.87 0 0|R 0 -8.9 8,.03 -9 8,.37 -10 8,.49 -13 8,.87 -10 7,1.17 -3 6"
                        + "|L 0 12 -7,.03 12 -7,.37 12 -7,.49 8 -7,.87 6 -7,1.17 4 -6|e 0 0.9,.03 1,.67 1,.97 0.2|E 0 0.9,.03 1,.67 1,.87 0",
                },
                // Lock-Up: swung round and thrown, a hand up over it, and slammed down; caught again
                Alt = "h 0 14 12 30,.1 2 18 24,.16 4 17 26,.24 22 8 54,.34 20 9 50,.5 14 11 55,.58 16 10 56,.68 24 7 22,1.1 23 8 22,1.46 22 8 26,1.54 10 18 42,1.9 20 8 40,2 16 11 32,2.3 14 12 30"
                    + "|b 0 -6 12,.1 20 -40,.24 0 60,.34 0 50,.58 0 70,.68 0 0,1.54 30 40,1.9 0 20,2 -6 4,2.3 -6 12"
                    + "|l 0 7 -13 23,.1 14 -6 28,.24 2 -17 30,.5 12 -13 54,.58 13 -12 56,.68 23 -9 22,1.1 22 -9 22,1.46 21 -9 26,1.54 9 -23 42,1.9 8 -14 28,2.3 7 -13 23|w 0 8,.1 40,.24 -18,.5 0,1.54 0,2.3 8"
                    + "|n 0 4,.1 10,.24 -6,.58 -12,.68 34,1.46 28,1.54 -12,1.9 2,2.3 4|c 0 1,.1 8,.24 -1,.58 0,.68 11,1.46 9,1.54 1,1.9 1,2.3 1|u .16 0,.25 5,.34 0|B 0 0 0,.24 0 26,.58 0 26,.68 0 0"
                    + "|R 0 -3 6,.1 -8 8,.24 6 7,.58 -4 7,.68 -10 9,1.46 -10 9,2.3 -3 6|L 0 4 -6,.1 7 -7,.24 -6 -7,.58 5 -7,.68 12 -8,1.46 12 -8,2.3 4 -6|e 0 .2,.1 1,.3 0,2 .2|E 0 0,.58 1,1.6 1,1.8 0",
                Idle = "h 0 14 12 30,.4 17 8 40,1.1 17 5 40,1.5 14 12 30|b 0 -6 12,1.5 -6 12|B .2 0 0,.45 -20 12,.8 20 12,1.1 14 10,1.4 0 0|w 0 8,.45 -4,.8 16,1.5 8|e .2 0,.5 .8,1.1 .8,1.4 0|n 0 4,.5 8,1.5 4",
            },
            // Imp Caller: one slung off the left hand with a tap; held, that hand goes up for the finger snap.
            [WeaponId.ImpCaller] = new SmKit
            {
                Glow = new Rgba(1f, 0.36f, 0.3f), Head = 14f, Grip = -5f, Charged = true,
                Guard = "h 0 13 12 25|b 0 -10 38|l 0 12 -11 27|c 0 2.5|n 0 10|w 0 4|R 0 -4 7|L 0 5 -7",
                Ready = "h 0 11 14 28,.4 10 15 24,1 9 15 22|b 0 10 50,1 20 30|l 0 -5 -16 34,.35 6 -14 44,1 12 -10 51|c 0 2.5,1 1|n 0 2,1 0|w 0 -26,.4 -12,1 -8|R 0 -4 7,1 -7 8|L 0 5 -7|B 0 0 0,1 0 8|e 0 .2,1 .4|E 0 .8,.4 .3,1 1",
                Shot = "l 0 -5 -16 34,.06 23 -5 39,.15 14 -10 30,.3 12 -11 27|h 0 11 14 28,.3 13 12 25|b 0 10 50,.3 -10 38|n 0 2,.06 22,.15 9,.3 10|w 0 -26,.06 24,.15 4,.3 4|c 0 2.5,.06 5,.15 3,.3 2.5|R 0 -4 7,.3 -4 7|L 0 5 -7,.06 8 -7,.3 5 -7|e 0 .2,.3 0|E 0 1,.08 1,.22 0",
                // the snap, a wiggle of the fingers after it
                Snap = "l 0 12 -10 51,.04 13 -9 54,.1 11 -10 50,.35 11 -10 48,.55 12 -11 27|h 0 9 15 22,.35 9 15 22,.55 13 12 25|b 0 20 30,.35 20 30,.55 -10 38|n 0 0,.04 10,.12 -10,.35 -12,.55 10|w 0 -8,.04 6,.55 4|c 0 1,.04 4,.16 1,.55 2.5"
                    + "|s .1 0,.18 4,.26 -4,.34 3,.42 0|R 0 -7 8,.35 -7 8,.55 -4 7|L 0 5 -7|B 0 0 8,.16 0 14,.35 0 14,.5 0 0|e 0 .3,.4 0|E 0 1,.14 1,.4 0",
                // Ring Dance, held: both arms up, conducting
                Spray = "h 0 13 12 25,.1 9 15 34,.24 4 10 54|b 0 -10 38,.24 0 88|l 0 12 -11 27,.1 12 -14 20,.24 4 -20 30|n 0 10,.24 -4|c 0 2.5,.1 6,.24 1|w 0 4,.24 0|R 0 -4 7|L 0 5 -7|B .1 0 0,.24 0 12|e 0 .2,.24 1|E 0 0",
                // and let go: flung open at them
                Alt = "h 0 4 10 55,.06 10 -6 38,.14 5 25 40,.4 4 25 38,.7 13 12 25|b 0 0 88,.06 -60 60,.14 76 30,.4 76 26,.7 -10 38|l 0 2 -20 30,.06 12 6 36,.14 5 -25 40,.4 4 -25 38,.7 12 -11 27|n 0 -6,.06 22,.14 -18,.4 -14,.7 10"
                    + "|c 0 2,.06 9,.14 0,.7 2.5|u .06 0,.16 7,.32 0|B 0 0 12,.14 0 18,.6 0 0|R 0 -4 7,.14 -3 11,.4 -3 11,.7 -4 7|L 0 5 -7,.14 3 -11,.4 3 -11,.7 5 -7|e 0 1,.2 1,.5 0|E 0 0,.1 1,.4 0",
                Idle = "h 0 13 12 25,1.4 13 12 25|b 0 -10 38,1.4 -10 38|l 0 12 -11 27,.3 14 -7 36,.45 14 -5 38,.6 14 -7 35,.75 14 -5 38,1 14 -7 36,1.4 12 -11 27|B .2 0 0,.4 -12 6,1 -12 6,1.3 0 0|n 0 10,.4 4,1.4 10|s 0 0,.4 -5,1 -5,1.4 0|E .2 0,.4 .8,1 .8,1.3 0",
            },
            // Honeybee Staff: a stir and a tap for each bee; the spray is a hose, held down with both hands.
            [WeaponId.HoneybeeStaff] = new SmKit
            {
                Glow = new Rgba(1f, 0.78f, 0.24f), Head = 20f, Grip = 11f,
                Guard = "h 0 12 13 23|b 0 -8 46|l 0 8 -13 25|c 0 1|n 0 5|w 0 8|R 0 -3 6|L 0 4 -6",
                Ready = "h 0 13 12 30|b 0 -4 66|l 0 15 -9 31|c 0 1|n 0 3|w 0 12|R 0 -4 6|L 0 6 -6|e 0 .3",
                Shot = "h 0 14 13 36,.04 15 15 39,.09 22 9 33,.14 23 6 28,.22 20 9 31,.34 13 12 30|b 0 10 84,.04 24 74,.09 -2 20,.14 -12 -4,.22 -8 24,.34 -4 62|l 0 14 -9 32,.09 13 -13 42,.13 14 -13 38,.24 13 -12 38,.34 14 -9 30"
                    + "|c 0 0,.04 -1,.12 4,.24 1|n 0 0,.04 -4,.12 17,.22 10,.34 3|w 0 16,.12 -14,.24 -8,.34 10|B 0 0 4,.12 0 -4,.24 0 4|e 0 .6,.08 1,.24 0|E .06 0,.12 1,.26 0",
                Alt = "g 0 0,.08 1|h 0 11 8 24,.08 8 6 23|b 0 -6 20,.08 2 2|l 0 16 -6 26|c 0 3,.08 6|n 0 8,.08 -4,.14 8|w 0 0,.08 -8|R 0 -7 8,.08 -10 9|L 0 7 -8,.08 10 -9|e 0 .4,.08 1",
                Idle = "l 0 8 -13 25,.3 17 -4 34,1.2 17 -3 35,1.5 8 -13 25|h 0 12 13 23,1.5 12 13 23|b 0 -8 46,1.5 -8 46|B .2 0 0,.4 -6 6,.8 2 10,1.2 -6 6,1.4 0 0|n 0 5,.4 9,1.2 9,1.5 5|E .3 0,.5 .5,1.2 .5,1.4 0",
            },
            // Bone Guard: a club that takes the hips with it (its steps: Core/BoneGuard.cs BoneStepDur, each landing at BoneStepLand)
            [WeaponId.BoneGuard] = new SmKit
            {
                Glow = new Rgba(0.62f, 0.95f, 0.84f), Head = 36f, Grip = -7f,
                Guard = "h 0 7 15 20|b 0 58 4|l 0 13 -10 25|c 0 4|n 0 12|w 0 16|R 0 -6 8|L 0 7 -7",
                Ready = "h 0 5 16 24|b 0 74 14|l 0 14 -10 27|c 0 5|n 0 12|w 0 24|R 0 -7 8|L 0 8 -7",
                Combo = new[]
                {
                    // the Sweep, from behind the hip and flat across
                    "h 0 5 17 25,.07 -2 20 28,.135 22 9 24,.2 14 -12 22,.3 11 -13 23,.42 10 6 24,.52 7 15 20|b 0 70 14,.07 122 18,.135 4 0,.2 -88 -6,.3 -100 -2,.42 -10 24,.52 58 4|l 0 15 -10 27,.07 17 -9 28,.2 -5 -15 26,.32 -4 -15 26,.52 13 -10 25"
                        + "|w 0 26,.07 46,.2 -38,.3 -34,.52 16|n 0 10,.07 6,.14 26,.3 20,.52 12|c 0 5,.07 6,.15 9,.3 7,.52 4|s .07 4,.16 -6,.4 0|R 0 -7 8,.07 -9 9,.15 11 7,.36 10 7,.52 -6 8|L 0 8 -7,.07 9 -7,.15 -8 -8,.36 -8 -8,.52 7 -7|e .06 0,.09 1,.2 1,.27 0",
                    // the Backhand, up off the far shoulder and back through
                    "h 0 11 -13 24,.06 8 -14 30,.135 23 2 27,.2 12 18 24,.3 8 19 23,.5 7 15 20|b 0 -100 4,.06 -126 26,.135 -10 6,.2 82 -4,.3 98 0,.5 58 4|l 0 -3 -15 26,.06 6 -15 24,.2 14 -13 30,.34 13 -12 28,.5 13 -10 25"
                        + "|w 0 -34,.06 -46,.2 36,.3 34,.5 16|n 0 18,.06 12,.14 26,.3 18,.5 12|c 0 6,.06 8,.15 8,.3 5,.5 4|s .06 -5,.16 6,.4 0|R 0 9 7,.15 -8 8,.5 -6 8|L 0 -8 -8,.15 11 -7,.36 10 -7,.5 7 -7|e .05 0,.08 1,.2 1,.27 0",
                    // the Crush: both hands, off the floor, and through it
                    "h 0 11 10 32,.09 7 6 46,.19 1 3 52,.225 14 1 47,.26 23 1 18,.42 23 1 16,.54 14 10 21,.64 7 15 20|b 0 50 40,.09 10 104,.19 0 146,.225 0 78,.26 0 -34,.42 0 -36,.54 30 -10,.64 58 4|g 0 0,.07 1,.44 1,.52 0|l 0 14 -8 28,.52 14 -8 22,.64 13 -10 25"
                        + "|u 0 0,.1 1,.2 9,.23 7,.26 0|c 0 5,.08 8,.19 -2,.27 14,.42 12,.64 4|n 0 12,.1 -4,.19 -28,.26 48,.42 42,.64 12|w 0 18,.1 6,.26 -4,.42 0,.64 16|B 0 0 0,.19 0 14,.26 0 -8,.5 0 0|R 0 -6 8,.12 -5 8 0,.2 -2 7 6,.26 13 8 0,.46 12 8 0,.64 -6 8 0"
                        + "|L 0 7 -7,.12 6 -7 0,.2 -8 -6 5,.26 -11 -8 0,.46 -10 -8 0,.64 7 -7 0|e .16 0,.2 1,.29 1,.36 0",
                },
                // the bones called together: the club raised like a sceptre, a fist hauling them up out of the floor
                Alt = "l 0 21 -8 15,.1 23 -7 9,.34 14 -9 46,.44 11 -9 44,.7 11 -9 44|h 0 8 15 28,.1 6 15 36,.34 6 13 50,.7 6 13 50|b 0 50 40,.1 30 70,.34 8 86,.7 8 86|c 0 6,.1 12,.34 0,.7 1|n 0 26,.1 38,.34 -14,.7 -10|w 0 22,.1 26,.34 0"
                    + "|B 0 0 0,.1 0 -14,.34 0 18,.7 0 18|R 0 -7 8,.1 -9 8|L 0 8 -7,.1 11 -7|e .1 0,.3 1,.7 1,.85 0|E 0 .2,.1 1,.7 1,.85 0",
                Idle = "h 0 7 15 20,.3 10 13 30,.5 9 13 33,.65 9 12 30,.8 9 13 33,.95 9 12 30,1.4 7 15 20|b 0 58 4,.3 100 64,.5 110 78,.65 116 62,.8 110 78,.95 116 62,1.4 58 4|B .4 0 0,.6 14 0,1 -12 0,1.3 0 0|c 0 4,.5 3,1.4 4",
            },
        };

        /// The abilities and ultimates, each called its own way.
        static readonly Dictionary<AbilityId, string> SmCasts = new Dictionary<AbilityId, string>
        {
            // --- Tank
            // stooped to the floor, and the wall heaved up out of it
            [AbilityId.GolemWall] = "h 0 16 11 18,.1 19 9 9,.26 14 14 47,.44 14 14 45|b 0 0 30,.1 0 8,.26 -4 74,.44 -4 72|l 0 16 -11 18,.1 19 -9 8,.26 15 -13 48,.44 15 -13 46|c 0 6,.1 13,.26 -1,.44 1|n 0 24,.1 44,.26 -14,.44 -8|w 0 4|u .1 0,.24 3,.36 0"
                + "|B .1 0 -10,.26 0 16|R 0 -6 8|L 0 8 -8|e 0 .2,.1 .6,.26 1,.5 0|E 0 .2,.1 .8,.26 1,.5 0",
            // leapt, and stamped: staff and both feet
            [AbilityId.Earthquake] = "h 0 13 9 38,.1 12 6 49,.2 18 3 17,.42 18 3 17|b 0 0 80,.1 0 84,.42 0 84|g 0 0,.06 1,.42 1,.5 0|l 0 14 -8 34,.5 14 -10 26|u 0 0,.1 7,.15 6,.2 0|c 0 3,.08 -2,.21 14,.42 11|n 0 0,.1 -14,.21 32,.42 24|w 0 6,.2 0"
                + "|B .1 0 12,.21 0 -8|R 0 -5 8 0,.1 -3 7 6,.2 -7 10 0|L 0 6 -8 0,.1 3 -7 6,.2 8 -10 0|e .1 .3,.2 1,.5 0",
            // a claw reaches in, closes, and hauls the soul out
            [AbilityId.ForcePact] = "l 0 13 -11 32,.09 26 -4 33,.24 26 -3 32,.36 8 -7 30,.6 9 -7 31|h 0 9 15 25,.24 3 17 27,.36 9 14 42,.6 9 14 42|b 0 20 50,.24 40 40,.36 10 84,.6 10 84|n 0 6,.1 26,.24 28,.36 -14,.6 -8|w 0 0,.1 32,.24 34,.36 -12,.6 -8|c 0 2,.1 6,.24 7,.36 1"
                + "|B .24 0 0,.4 0 10|R 0 -5 7,.1 -11 8,.5 -8 8|L 0 6 -7,.1 14 -6,.5 9 -7|e .24 0,.36 1,.6 .4,.75 0|E 0 .4,.1 1,.6 1,.75 0",
            // whirled round the head, and: charge!
            [AbilityId.Stampede] = "h 0 11 13 42,.1 1 14 52,.2 3 0 54,.29 24 6 34,.55 23 7 32|b 0 30 50,.1 150 24,.2 280 24,.29 360 2,.55 360 4|l 0 12 -11 34,.12 3 -14 44,.29 -5 -16 27,.55 -4 -16 27|c 0 2,.12 -1,.3 8,.55 6|n 0 2,.12 -12,.3 36,.55 28|w 0 14,.12 26,.3 -30,.55 -24"
                + "|u .02 0,.12 3,.26 0|B .06 0 12,.3 0 0|R 0 -5 8,.3 15 6|L 0 6 -7,.3 -12 -8|e 0 .3,.1 1,.45 1,.6 0",
            // --- Healer
            // thread between the fingers, drawn wide and thrown
            [AbilityId.MendingWeb] = "h 0 14 3 31,.13 9 18 38,.22 23 8 33,.42 21 9 31|b 0 -30 60,.13 40 64,.22 4 18,.42 4 22|l 0 14 -2 31,.13 9 -18 38,.22 24 -7 34,.42 22 -9 32|c 0 3,.13 0,.23 4|n 0 14,.13 -10,.23 20,.42 14|w 0 0|B .13 0 8,.23 0 0|e 0 .3,.13 .8,.24 1,.45 0|E 0 1,.24 1,.45 0",
            // folded low, then wings
            [AbilityId.Phoenix] = "h 0 12 8 20,.12 9 6 15,.28 1 24 40,.42 4 13 55,.7 4 14 55|b 0 -20 30,.12 -30 10,.28 80 30,.42 10 84,.7 10 84|l 0 12 -8 20,.12 9 -6 15,.28 1 -24 40,.42 4 -13 55,.7 4 -14 55|c 0 5,.12 12,.28 0,.42 -2|n 0 20,.12 40,.28 -10,.42 -18,.7 -14"
                + "|u .12 0,.3 7,.48 9,.62 7,.74 0|B .12 0 -16,.3 0 20,.7 0 26|e 0 .2,.3 1,.7 1,.85 0|E 0 .2,.3 1,.7 1,.85 0",
            // a soul cupped in the palm and lifted off it
            [AbilityId.SoulLantern] = "l 0 13 -7 23,.16 17 -3 23,.42 20 -4 43,.66 20 -5 43|h 0 12 13 24,.42 7 16 25,.66 7 16 25|b 0 -4 58,.42 14 66|c 0 3,.16 7,.42 0|n 0 12,.16 22,.42 -4,.66 0|w 0 8,.16 16,.42 14|B .16 -4 -14,.44 -6 18|e 0 .1,.4 .5,.75 0|E 0 .5,.2 1,.6 1,.8 0",
            // eight arms' worth of waving
            [AbilityId.OctopusFamiliar] = "h 0 13 14 26,.12 13 21 40,.26 16 13 23,.4 13 21 40,.54 16 13 25|l 0 12 -14 38,.12 16 -13 23,.26 12 -21 40,.4 16 -13 23,.54 12 -20 38|b 0 0 50,.12 34 66,.26 -10 30,.4 34 66,.54 -4 40|s 0 0,.12 -11,.26 11,.4 -11,.54 0|w 0 0,.12 16,.26 -16,.4 16,.54 0"
                + "|c 0 2,.06 5,.12 1,.19 5,.26 1,.33 5,.4 1,.54 2|n 0 4|B .12 10 6,.26 -10 6,.4 10 6,.54 0 0|e 0 .3,.12 .9,.5 .7,.65 0|E 0 .3,.2 .9,.5 .7,.65 0",
            // --- DPS
            // wrapped in the cloak, then flung open
            [AbilityId.BatSwarm] = "h 0 14 -4 31,.1 13 -7 32,.19 3 24 40,.46 1 24 38|b 0 -70 50,.1 -76 56,.19 74 30,.46 78 26|l 0 14 4 29,.1 13 7 29,.19 3 -24 40,.46 1 -24 38|c 0 5,.1 11,.2 0,.46 2|n 0 24,.1 38,.2 -18,.46 -12|u .1 0,.2 5,.34 0|w 0 0|B 0 0 -10,.1 0 -20,.2 0 18"
                + "|e 0 0,.18 1,.5 0|E 0 0,.18 1,.5 0",
            // planted like a banner; then hauled up, neck by neck
            [AbilityId.Hydra] = "h 0 14 8 42,.1 19 3 17,.22 19 3 17,.36 12 13 41,.5 12 13 46,.66 12 13 47|b 0 0 82,.36 -2 80,.66 -4 80|g 0 0,.05 1,.22 1,.3 0|l 0 14 -9 36,.24 18 -8 16,.36 16 -12 38,.42 16 -12 33,.52 14 -13 47,.66 14 -13 47|c 0 0,.11 14,.22 13,.36 4,.42 6,.52 0"
                + "|n 0 -4,.11 34,.22 32,.36 4,.42 10,.52 -14,.66 -10|u 0 0,.05 3,.1 0|B .1 0 -10,.5 0 18|R 0 -5 7,.11 -9 8|L 0 6 -7,.11 11 -8|e .06 0,.11 1,.6 .8,.8 0|E .24 0,.36 1,.6 1,.8 0",
            // a hand to the mouth, and a howl
            [AbilityId.AlphaCall] = "l 0 12 -7 32,.1 14 -4 37,.24 8 -4 47,.62 8 -4 47|h 0 10 15 23,.24 -3 20 26,.62 -3 20 28|b 0 20 50,.24 60 56,.62 60 54|n 0 12,.1 28,.24 -24,.62 -22|c 0 3,.1 10,.24 0|B .1 0 -12,.24 0 34,.62 0 34|u .1 0,.22 2,.6 2,.7 0|R 0 -5 7,.24 -8 8|L 0 6 -7,.24 9 -8"
                + "|e .14 0,.24 .7,.62 .7,.8 0|E .14 0,.24 1,.62 1,.8 0",
            // a fin cut through the floor
            [AbilityId.LandShark] = "l 0 4 -16 36,.09 -3 -14 47,.2 25 -4 13,.42 27 -5 15|h 0 9 16 28,.2 -5 19 30,.42 -5 19 30|b 0 30 50,.2 74 24,.42 74 24|n 0 0,.09 -14,.2 44,.42 34|w 0 -10,.09 -30,.2 34,.42 30|c 0 1,.09 0,.2 12,.42 10|R 0 -5 7,.2 -12 8|L 0 5 -7,.2 17 -5|B .2 0 6"
                + "|e 0 0|E .06 .3,.2 1,.42 1,.6 0",
            // --- the ultimates: Tank
            // a mountain lifted off its roots
            [AbilityId.Titan] = "h 0 14 10 22,.18 18 8 8,.34 17 9 11,.66 5 13 55,1.05 4 14 56|b 0 0 40,.18 0 6,.34 0 10,.66 -2 84,1.05 -2 86|l 0 14 -10 22,.18 18 -8 8,.34 17 -9 11,.66 5 -13 55,1.05 4 -14 56|c 0 5,.18 15,.34 14,.5 8,.66 -2|n 0 22,.18 50,.34 46,.66 -20,1.05 -16"
                + "|u .4 0,.66 5,.9 4,1.05 0|B .18 0 -14,.34 0 -8,.7 0 30,1.05 0 30|R 0 -4 9,.18 -5 11|L 0 4 -9,.18 5 -11|e 0 .2,.34 .8,.66 1,1.05 1,1.2 0|E 0 .2,.34 .8,.66 1,1.05 1,1.2 0",
            // the ranks called to attention, and sent
            [AbilityId.BonePhalanx] = "h 0 14 13 34,.12 14 13 40,.22 15 13 18,1 15 13 18|b 0 0 84,1 0 84|l 0 10 -9 30,.22 9 5 33,.44 9 5 34,.58 23 -9 38,1 23 -9 37|c 0 0,.12 -2,.23 5,.44 1,.6 5|n 0 0,.12 -6,.23 14,.44 -6,.6 18,1 14|w 0 6,.23 -8,.44 -14,.6 24,1 20"
                + "|B .23 0 -6,.44 0 12,.6 0 4|R 0 -4 7,.6 -8 8|L 0 4 -7,.6 11 -7|e .12 0,.22 1,1 .7,1.15 0|E .44 0,.58 1,1 .8,1.15 0",
            // a wave gathered low on one side, over the top, and broken on them
            [AbilityId.TidalTusker] = "h 0 9 6 14,.2 -2 22 18,.42 6 13 54,.6 24 5 30,.95 23 6 27|b 0 20 6,.2 110 10,.42 40 74,.6 0 4,.95 0 6|l 0 12 -8 14,.2 11 9 15,.42 10 -7 54,.6 24 -7 30,.95 23 -8 27|w 0 0,.2 46,.42 14,.6 -10|s 0 0,.2 10,.42 0|n 0 24,.2 34,.42 -20,.6 38,.95 28"
                + "|c 0 6,.2 12,.42 -2,.6 11,.95 8|u .24 0,.42 6,.54 4,.6 0|B .2 14 -8,.42 0 24,.6 0 0|R 0 -4 9,.6 12 8|L 0 6 -8,.6 -11 -9|e 0 .4,.42 1,.8 1,1 0|E 0 .4,.42 1,.8 1,1 0",
            // --- Healer
            // a seed set in the floor on one knee, and the whole tree out of it
            [AbilityId.WorldTree] = "h 0 14 6 38,.16 18 2 17,.54 18 2 18,.86 3 21 50,1.25 1 22 49|b 0 0 84,.54 0 86,.86 26 80,1.25 28 78|g 0 0,.1 1,.54 1,.62 0|l 0 14 -7 34,.6 17 -8 20,.86 3 -21 50,1.25 1 -22 49|c 0 2,.17 16,.54 15,.86 -2|n 0 10,.17 30,.54 32,.86 -16,1.25 -12"
                + "|B .17 0 -12,.54 0 -14,.9 0 32,1.25 0 32|u .6 0,.86 5,1.1 6,1.25 0|R 0 -4 7,.17 -11 7|L 0 5 -7,.17 10 -8|e .1 0,.2 .8,.86 1,1.25 1,1.4 0|E .54 0,.8 1,1.25 1,1.4 0",
            // the swarm stirred up overhead, and pointed
            [AbilityId.HoneyRaid] = "h 0 11 13 44,.12 14 12 51,.24 1 17 53,.36 -4 6 55,.48 9 0 53,.62 24 6 36,.95 24 6 35|b 0 10 66,.12 50 50,.24 140 50,.36 230 50,.48 310 50,.62 360 6,.95 360 6|l 0 14 -10 32,.24 12 -14 40,.48 10 -14 44,.62 23 -10 38,.95 23 -10 36"
                + "|c 0 1,.12 3,.24 0,.36 3,.48 0,.63 6|n 0 0,.3 -10,.48 -8,.63 28,.95 20|w 0 10,.24 24,.48 0,.63 -14|s .12 -5,.24 5,.36 5,.48 -4,.6 0|B .1 0 14,.5 0 14,.64 0 0|u .5 0,.56 3,.63 0|e 0 .4,.2 1,.95 .8,1.1 0|E .5 0,.62 1,.95 .6,1.1 0",
            // a deep, slow bow to something very old
            [AbilityId.TortoiseOracle] = "h 0 12 4 30,.18 11 3 33,.5 15 3 23,.72 15 3 23,.98 15 17 27,1.2 15 17 27|b 0 -14 72,.72 -10 78,.98 24 72|l 0 12 -4 30,.18 11 -3 33,.5 15 -3 23,.72 15 -3 23,.98 16 -17 27,1.2 16 -17 27|n 0 4,.18 0,.5 44,.72 44,.98 8|c 0 1,.18 0,.5 9,.72 9,.98 3"
                + "|B .18 0 6,.5 0 -16,.72 0 -16,1 0 8|w 0 0|R 0 -3 6|L 0 3 -6|e 0 .2,.5 .5,.98 1,1.2 0|E 0 .2,.5 .8,.98 1,1.2 0",
            // the longest stretch there is
            [AbilityId.SleepyCat] = "h 0 13 14 28,.32 1 14 56,.8 -2 16 56,1 12 14 28|b 0 0 50,.32 24 104,.8 28 110,1 0 50|l 0 13 -12 28,.32 2 -12 56,.55 -1 -17 55,.8 -2 -15 57,1 11 -12 28|n 0 8,.32 -18,.8 -26,1 6|c 0 4,.32 -2,.8 -2,1 4|u .2 0,.36 3,.76 3,.86 0"
                + "|s .2 0,.42 9,.56 -8,.68 7,.8 0|B 0 0 0,.34 0 26,.8 0 34,1 0 0|w 0 0|e .2 0,.4 .6,.8 .6,1 0|E .2 0,.4 .8,.8 .8,1 0",
            // --- DPS
            // drawn in, and roared out
            [AbilityId.Legion] = "h 0 15 -2 32,.16 13 -6 26,.3 3 25 38,.62 2 25 41,.95 1 24 40|b 0 -60 60,.16 -70 40,.3 70 44,.95 74 48|l 0 15 2 30,.16 13 6 24,.3 3 -25 38,.62 2 -25 41,.95 1 -24 40|c 0 6,.16 15,.3 2,.95 3|n 0 26,.16 46,.3 -22,.62 -26,.95 -18"
                + "|u .16 0,.28 7,.44 0|B 0 0 0,.16 0 -20,.3 0 32,.95 0 28|R 0 -4 8,.3 -4 11|L 0 4 -8,.3 4 -11|e 0 .1,.3 1,.95 1,1.1 0|E 0 .1,.3 1,.95 1,1.1 0",
            // over here, over here... and open up
            [AbilityId.RodentMinigun] = "l 0 13 -13 44,.12 7 -14 50,.24 15 -13 44,.36 7 -14 50,.5 24 -6 27,1 23 -6 27|h 0 11 14 26,.36 9 15 28,.5 21 8 27,1 20 8 27|b 0 0 50,.36 10 60,.5 0 4,1 0 6|n 0 2,.12 -6,.24 2,.36 -8,.52 26,1 20|c 0 1,.36 -1,.52 10,1 8|w 0 10,.36 -8,.52 4"
                + "|B .1 -16 6,.36 -16 6,.52 0 0|R 0 -4 7,.52 -11 9|L 0 5 -7,.52 11 -9|e .4 0,.52 1,1 .8,1.1 0|E 0 .5,.52 1,1 .6,1.1 0",
            // a finger to the sky; and down it comes
            [AbilityId.MammothFall] = "l 0 14 -9 36,.16 6 -7 58,.5 6 -7 59,.62 25 -5 13,.95 25 -5 13|h 0 11 14 26,.16 7 15 26,.5 5 16 28,.62 1 19 28,.95 1 19 28|b 0 0 56,.5 20 64,.62 60 30,.95 60 30|n 0 4,.16 -14,.5 -18,.62 44,.95 34|c 0 2,.16 0,.5 -2,.62 14,.95 11"
                + "|w 0 0,.5 -14,.62 28,.95 24|u .4 0,.5 5,.56 5,.62 0|B .16 0 34,.5 0 36,.62 0 -4|R 0 -5 7,.62 -12 9|L 0 5 -7,.62 14 -7|e .5 0,.62 .8,.95 .4,1.1 0|E 0 .4,.16 1,.95 1,1.1 0",
            // her thread, hauled down hand over hand
            [AbilityId.BroodQueen] = "h 0 13 9 40,.12 13 6 57,.3 15 7 25,.46 13 6 57,.64 15 7 25,.95 12 15 34|b 0 10 70,.95 10 74|l 0 13 -7 30,.12 14 -6 27,.3 12 -5 57,.46 14 -6 25,.64 12 -5 56,.8 15 -6 24,.95 12 -15 34|c 0 2,.12 -1,.3 5,.46 -1,.64 5,.8 9,.95 1"
                + "|n 0 0,.12 -10,.3 6,.46 -10,.64 6,.8 20,.95 -4|w 0 0,.12 -16,.3 16,.46 -16,.64 16,.8 0|B .1 0 30,.7 0 30,.95 0 8|e 0 .3,.64 .8,.95 1,1.1 0|E 0 1,.95 1,1.1 0",
        };
        /// Anyone else's ability with a Summoner's weapon in hand.
        const string SmAnyCast = "h 0 12 12 30,.08 9 13 42,.18 22 7 33,.32 20 8 31|b 0 -4 64,.08 0 90,.18 0 18,.32 0 24|l 0 12 -10 30,.18 -3 -15 27|n 0 0,.08 -6,.18 20,.32 10|c 0 1,.18 4|w 0 12,.18 -18|e 0 .2,.18 1,.36 0";

        static readonly Dictionary<AbilityId, KtClip> smCastClips = new Dictionary<AbilityId, KtClip>();
        static KtClip SmCastOf(AbilityId id)
        {
            if (!smCastClips.TryGetValue(id, out var c))
                smCastClips[id] = c = id == AbilityId.IronArmadillo ? null : new KtClip(SmCasts.TryGetValue(id, out string s) ? s : SmAnyCast);  // (its ball hides you)
            return c;
        }

        static SmKit SmKitOf(WeaponId id)
        {
            if (!SmKits.TryGetValue(id, out var k) || k.GuardC != null)
                return k;
            k.GuardC = new KtClip(k.Guard);
            k.ReadyC = new KtClip(k.Ready);
            k.AltC = new KtClip(k.Alt);
            k.IdleC = new KtClip(k.Idle);
            k.SprayC = k.Spray != null ? new KtClip(k.Spray) : k.AltC;
            k.SnapC = k.Snap != null ? new KtClip(k.Snap) : null;
            if (k.Shot != null)
                k.ShotC = new KtClip(k.Shot);
            if (k.Combo != null)
                k.ComboC = System.Array.ConvertAll(k.Combo, s => new KtClip(s));
            return k;
        }

        static readonly int[] SmRound = { KtYaw, KtPitch, KtRoll, KtBlade };
        const float SmBack = 0.26f;     // s: out of a move, back to what's under it
        const float SmIdleEvery = 7.5f; // s between two fidgets, standing
        const float SmTrailLife = 0.2f;

        // --- A player's pose now ----------------------------------------------------------------------------------------------

        enum SmMove : byte { None, Shot, Alt, Cast, Idle }

        /// Where something that shines was (arena px, z up), and how much.
        struct SmLight { public Vector3 At; public float T, E; }

        sealed class SmBody
        {
            public readonly KtBody K = new KtBody();
            public WeaponId Weapon;
            public Player Who;
            public KtClip Clip;
            public SmMove Move;
            public float At = -99f, Pace = 1f, Clock = -99f, ShotAt = -99f, Aim, FiredAt = -99f, ActedAt;
            public float Ready, ReadyT, Draw;       // how far it's in the held pose (0-1), for how long, its charge
            public bool Spray;                      // (the Honeybee Staff's Alt, held)
            public float SprayK, SprayT;            // how far it's in that; for how long
            public float DrawT, Lit, Spin, Walk;    // its raw draw; how bright the weapon's head is; its orbits' own time; 0-1 walking
            public V2 Disp, Sway;                   // (Sway: how fast its aim goes round, smoothed: the chalk leans into its line)
            public int Slot0 = -1;
            public readonly int[] Charges = new int[Upgrades.SlotCount];
            public readonly AbilityId[] Ids = new AbilityId[Upgrades.SlotCount];
            public readonly Vector2[] CastAt = new Vector2[Upgrades.SlotCount]; public Effect Called;  // (SmBegan); the newest callout seen
            public int Bee, Seen;                   // the newest bee; how many ticks it's been watched
            public float Wind;                      // its wyvern's state
            public Rgba Glow, CastGlow;
            public readonly List<SmLight> Head = new List<SmLight>(), Left = new List<SmLight>();
        }
        readonly Dictionary<int, SmBody> smBodies = new Dictionary<int, SmBody>();

        bool SmHas(Player p) => In3D && fxOn && p != null && p.Weapon != null && !p.Downed && SmKits.ContainsKey(p.Weapon.Id) && !Game.RocketOn(p) && !Game.FoamOn(p);
        bool SmOn(Player p) => SmHas(p) && WpReady;
        SmBody SmBodyOf(Player p) => smBodies.TryGetValue(unchecked(p.Id + pwSalt), out var b) && b.Clock == KtClock && b.Weapon == p.Weapon.Id ? b : SmTick(p);

        SmBody SmFor(Player p, float now)
        {
            int key = unchecked(p.Id + pwSalt);
            if (smBodies.TryGetValue(key, out var b) && b.Weapon == p.Weapon.Id && now - b.Clock <= 0.2f && now >= b.Clock)
                return b;
            smBodies[key] = b = new SmBody { Weapon = p.Weapon.Id, Who = p, Clock = now, Aim = p.Aim, Disp = p.Disp, ActedAt = now };
            b.K.Heads = true;
            b.K.Loose = 1f;
            for (int i = 0; i < b.CastAt.Length; i++)
                b.CastAt[i] = SmNoCast;
            return b;
        }

        SmBody SmTick(Player p)
        {
            float now = KtClock;
            var b = SmFor(p, now);
            var kit = SmKitOf(p.Weapon.Id);
            float dt = Mathf.Clamp(now - b.Clock, 0f, 0.1f);
            b.Glow = kit.Glow;
            SmHold(p, b, dt);
            if (!PwLone)
                SmWatch(p, b, now);
            SmFidget(p, b, kit, now);
            if (b.Seen++ == 0)
                SmUnder(p, b, kit, now, b.K.Now);

            // from the last frame to this one in small steps, for the light its head leaves in the air
            float turn = MathX.WrapPi(p.Aim - b.Aim), u = HeroUnit(p), top = 0f;
            bool busy = b.Move != SmMove.None && now - b.At < 1.6f;
            int n = busy ? Mathf.Clamp(Mathf.CeilToInt(dt / 0.006f), 1, 8) : 1;
            for (int i = 1; i <= n; i++)
            {
                float f = (float)i / n, t = now - dt * (1f - f);
                SmShown(p, b, kit, t, b.K.Now);
                CshSummonerBody(p, b.K.Now);  // behind its parry shield (ParryShields.cs)
                var v = b.K.Now;
                V2 at = b.Disp + (p.Disp - b.Disp) * f;
                float aim = b.Aim + turn * f;
                top = Mathf.Clamp01(v[KtCut]);
                Vector3 hand = KtV(v, KtHand), way = KtWay(v[KtBlade], v[KtBlade + 1]);
                SmPathOf(b.Head, busy ? top : 0f, t, KtAt(v, at, aim, u, hand + way * kit.Head));
                SmPathOf(b.Left, busy ? Mathf.Clamp01(v[TmCut]) : 0f, t, KtAt(v, at, aim, u, SmLeft(v, kit, hand, way)));
            }
            SmForget(b, now);
            b.Lit = Mathf.Max(top, b.Lit - dt * 4f);
            b.Spin += dt * 5f * b.Lit;
            SmStand(p, b);
            b.Clock = now; b.Disp = p.Disp; b.Aim = p.Aim;
            return b;
        }

        static void SmPathOf(List<SmLight> path, float e, float t, Vector3 at)
        {
            if (e > 0.02f || path.Count > 0 && path[path.Count - 1].E > 0f)
                path.Add(new SmLight { At = at, T = t, E = e > 0.02f ? e : 0f });
        }

        static void SmForget(SmBody b, float now)
        {
            while (b.Head.Count > 0 && now - b.Head[0].T > SmTrailLife)
                b.Head.RemoveAt(0);
            while (b.Left.Count > 0 && now - b.Left[0].T > SmTrailLife)
                b.Left.RemoveAt(0);
        }

        /// Its feet are the move's while it stands; on the move they go on walking.
        void SmStand(Player p, SmBody b)
        {
            var k = b.K;
            bool own = b.Move != SmMove.None && b.Move != SmMove.Idle && b.Clip != null && b.Clip.T[KtFootR] != null;
            k.Stepped = own; k.At = b.At; k.Legs = own ? b.Clip.End / b.Pace : 0f; k.LegsOn = 1f - b.Walk;
        }

        /// Where its feet stand in its guard (Footsteps.cs).
        static void SmFeet(Player p, out V2 right, out V2 left)
        {
            var c = SmKitOf(p.Weapon.Id).GuardC;
            right = new V2(c.At(KtFootR, 0f, 0f), c.At(KtFootR + 1, 0f, 0f)); left = new V2(c.At(KtFootL, 0f, 0f), c.At(KtFootL + 1, 0f, 0f));
        }

        /// What a held button does to it: a boulder or an imp drawn, fire breathed, chalk, insects or honey poured.
        void SmHold(Player p, SmBody b, float dt)
        {
            bool fires = !PwLone && p.StunT <= 0f && (p.FiringSeen || p.Firing);
            float draw = PwLone ? 0f : p.DrawT, charge = 0f;
            bool held;
            b.Spray = !PwLone && (p.Weapon.Id == WeaponId.HoneybeeStaff && p.HoneyOn || game.RingDancing(p));
            b.SprayT = b.Spray ? b.SprayT + dt : b.SprayK <= 0f ? 0f : b.SprayT;
            switch (p.Weapon.Id)
            {
                case WeaponId.GolemStaff: case WeaponId.ImpCaller:
                    held = draw > 0f;
                    charge = held ? game.BowCharge(p, draw) : b.Draw;
                    held |= b.Spray;  // (the Imp Caller's Ring Dance)
                    break;
                case WeaponId.WolfWhistle: held = draw > 0f && !PwLone && HwWhistles(p); charge = held ? game.BowCharge(p, draw) : b.Draw; break;
                case WeaponId.HiveCenser: held = fires && p.HiveOn; break;
                case WeaponId.WyvernStaff: case WeaponId.SpiritChalk: held = fires; break;
                default: held = fires || b.Spray; break;
            }
            if (fires || held)
                b.FiredAt = b.ActedAt = KtClock;
            if (!held && b.DrawT > 0f && draw <= 0f && p.Weapon.Charge)
            {
                var kit = SmKitOf(p.Weapon.Id);
                SmBegin(b, kit.SnapC != null && b.Draw > 0.8f ? kit.SnapC : kit.ShotC, SmMove.Shot);  // (let go)
            }
            b.DrawT = draw;
            b.Draw = held ? charge : b.Draw * Mathf.Exp(-dt * 12f);
            b.ReadyT = held ? b.ReadyT + dt : b.Ready < 0.02f ? 0f : b.ReadyT;
            b.SprayK = b.Ready <= 0f ? b.Spray ? 1f : 0f : Mathf.MoveTowards(b.SprayK, b.Spray ? 1f : 0f, dt / 0.14f);
            b.Ready = Mathf.MoveTowards(b.Ready, held ? 1f : 0f, dt * (held ? 9f : p.Weapon.Charge ? 14f : 5f));

            float pace = 0f;
            var walk = WalkOf(p);
            if (walk != null)
                pace = Mathf.Clamp01(walk.Pace * HeroUnit(p) / FeelWalkRef * 1.6f - 0.15f);
            b.Walk = Mathf.MoveTowards(b.Walk, pace, dt * 8f);
            if (b.Walk > 0.3f)
                b.ActedAt = KtClock;
            float round = dt > 0f ? Mathf.Clamp(MathX.WrapPi(p.Aim - b.Aim) / dt, -6f, 6f) : 0f;
            b.Sway += (new V2(round, 0f) - b.Sway) * Mathf.Clamp01(dt * 10f);
        }

        // --- What starts a move ------------------------------------------------------------------------------------------------

        void SmBegin(SmBody b, KtClip clip, SmMove move, float fit = 0f)
        {
            float now = KtClock;
            if (clip == null)
                return;
            if (move == SmMove.Shot && (b.Move == SmMove.Cast || b.Move == SmMove.Alt) && now - b.At < b.Clip.End * 0.7f)
                return;  // (it has its hands full)
            System.Array.Copy(b.K.Now, b.K.From, KtN);
            foreach (int k in SmRound)
                if (clip.T[k] != null)
                    b.K.From[k] -= 360f * Mathf.Round((b.K.From[k] - clip.V[k][0]) / 360f);
            b.Pace = 1f;
            if (move == SmMove.Shot)
            {
                float gap = now - b.ShotAt;  // (as fast as you shoot)
                if (gap < clip.End && gap > 0.05f)
                    b.Pace = Mathf.Min(2.4f, clip.End / gap);
                b.ShotAt = now;
            }
            if (fit > 0f)
                b.Pace = fit;
            b.Clip = clip; b.Move = move; b.At = now;
            if (move != SmMove.Idle)
                b.ActedAt = now;
            if (move == SmMove.Shot && b.Who != null && b.Weapon == WeaponId.SpriteStaff)
                MnCue(b.Who, MinionKind.Sprite);  // (its companion answers: MinionMoves.cs)
        }

        /// What this player's own things tell: a charge spent, a bee out, the wyvern diving.
        void SmWatch(Player p, SmBody b, float now)
        {
            SmSlots(p, b);
            var kit = SmKitOf(p.Weapon.Id);
            var id = p.Weapon.Id;
            if (id == WeaponId.HoneybeeStaff || id == WeaponId.WyvernStaff)
            {
                bool shot = false, called = false;
                int bee = b.Bee;
                float wind = 0f;
                foreach (var m in game.Minions.Values)
                {
                    if (m.Owner != p.Id)
                        continue;
                    if (m.Kind == MinionKind.Bee && id == WeaponId.HoneybeeStaff && m.Id > b.Bee)
                    {
                        bee = Mathf.Max(bee, m.Id);
                        shot |= now - b.FiredAt < 0.25f && !b.Spray;
                    }
                    else if (m.Kind == MinionKind.Wyvern && id == WeaponId.WyvernStaff)
                        wind = m.Wind;
                }
                called = b.Seen > 1 && wind == 2f && b.Wind != 2f;
                b.Bee = bee; b.Wind = wind;
                if (called)
                    SmBegin(b, kit.AltC, SmMove.Alt);
                else if (shot && b.Seen > 1)
                    SmBegin(b, kit.ShotC, SmMove.Shot);
            }
        }

        /// Nothing doing for a while: a small thing of its own, dropped as soon as there is something to do.
        void SmFidget(Player p, SmBody b, SmKit kit, float now)
        {
            if (now - b.ActedAt > SmIdleEvery && b.Ready <= 0f && !FxCalm)
            {
                SmBegin(b, kit.IdleC, SmMove.Idle);
                b.ActedAt = now + 1.5f * EfNoise((int)(now * 7f) + p.Id * 31);
            }
            else if (b.Move == SmMove.Idle && (b.Walk > 0.3f || b.Ready > 0f))
            {
                b.Move = SmMove.None;
                b.Clip = null;
            }
        }

        /// An ability of its was cast: a charge went since the last frame (your own at once, without the round trip), or its callout is new (a cast in the
        /// Hangout has its charge back in the same step, and one a little early never had it). Whichever is second is the same cast.
        bool SmSlots(Player p, SmBody b)
        {
            bool cast = false;
            float now = KtClock;
            var call = CalloutOf(p);
            var called = call != null && call != b.Called && call.T <= 0.15f ? (AbilityId)(int)call.Pos2.Y : AbilityId.None;
            b.Called = call ?? b.Called;
            for (int k = 0; k < p.Slots.Length && k < b.Charges.Length; k++)
            {
                var s = p.Slots[k];
                if (b.Slot0 >= 0 && s.Id == b.Ids[k] && s.Id != AbilityId.None && SmBegan(ref b.CastAt[k], s.Charges < b.Charges[k], s.Id == called, now))
                {
                    SmBegin(b, SmCastOf(s.Id), SmMove.Cast);
                    b.CastGlow = SmGlowOf(p, s.Id);
                    if (p.Kit == Kit.Summoner && s.Id != AbilityId.IronArmadillo)
                        SmNote(p, k == Upgrades.UltSlot ? 1.5f : 1f, b.CastGlow);
                    cast = true;
                }
                b.Charges[k] = s.Charges;
                b.Ids[k] = s.Id;
            }
            b.Slot0 = 0;
            return cast;
        }

        /// Whether a cast begins now. `at`: when one began of which only one sign was seen: x its charge gone, y its callout.
        static bool SmBegan(ref Vector2 at, bool spent, bool called, float now)
        {
            const float twin = 1.5f;  // s: how far behind the second sign may be
            if (spent == called)
                return spent;
            if (spent ? now - at.y < twin : now - at.x < twin)
            {
                at = SmNoCast;
                return false;
            }
            at = spent ? new Vector2(now, -99f) : new Vector2(-99f, now);
            return true;
        }
        static readonly Vector2 SmNoCast = new Vector2(-99f, -99f);

        /// JuiceNewEffects, each new effect: the ones that are a Summoner's shot or Alt.
        void SmSee(Effect fx)
        {
            if (!In3D)
                return;
            switch (fx.Kind)
            {
                case FxKind.TreantStep: TnSee(fx); break;  // (TreantRodMoves.cs)
                case FxKind.GolemRally:
                    if (fx.Radius > 0f)  // (the first golem's: one call for them all)
                        SmFrom(SmOwner(MinionKind.Golem, fx.Pos2, fx.Pos), SmMove.Alt);
                    break;
                case FxKind.SeedBloom:
                    if (fx.Radius < 0f)
                        SmFrom(SmNear(fx.Pos, WeaponId.SpriteStaff, 60f), SmMove.Alt);
                    break;
                case FxKind.WispStep: SmLanternStep(fx); break;
                case FxKind.LockUp: SmFrom(game.Players.TryGetValue((int)fx.Radius / 1000, out var thrower) ? thrower : null, SmMove.Alt); break;
                case FxKind.MoonHowl: SmFrom(game.Players.TryGetValue((int)fx.Pos2.X, out var howler) ? howler : null, SmMove.Alt); break;
                case FxKind.RingDanceEnd: SmFrom(SmNear(fx.Pos, WeaponId.ImpCaller, 60f), SmMove.Alt); break;
                case FxKind.HiveCall: SmFrom(game.Players.TryGetValue(Mathf.RoundToInt(fx.Pos2.X), out var q) ? q : null, SmMove.Alt); break;
                case FxKind.BoneFuse:
                    if (fx.Radius > 0f)
                        SmFrom(SmNear(fx.Pos, WeaponId.BoneGuard, Game.BoneFuseReach + 40f), SmMove.Alt);
                    break;
                case FxKind.BoneSwing: SmClubStep(fx); break;
                case FxKind.Ring:  // (a loop of chalk going up)
                    if (fx.Color.R > 0.98f && Mathf.Abs(fx.Color.G - 0.55f) < 0.01f && Mathf.Abs(fx.Color.B - 0.15f) < 0.01f)
                        SmFrom(SmNear(fx.Pos, WeaponId.SpiritChalk, 700f), SmMove.Alt);
                    break;
            }
        }

        void SmClubStep(Effect fx)
        {
            int id = Mathf.RoundToInt(fx.Radius) / 10, step = Mathf.Clamp(Mathf.RoundToInt(fx.Radius) % 10, 1, 3);
            if (!game.Players.TryGetValue(id, out var p) || !SmHas(p) || p.Weapon.Id != WeaponId.BoneGuard)
                return;
            var b = SmBodyOf(p);
            SmBegin(b, SmKitOf(WeaponId.BoneGuard).ComboC[step - 1], SmMove.Shot, 1f);
        }

        /// A step of the Wisp Lantern's chain starting, or dropped for a parry.
        void SmLanternStep(Effect fx)
        {
            if (!game.Players.TryGetValue(Mathf.RoundToInt(fx.Pos2.X), out var p) || !SmHas(p) || p.Weapon.Id != WeaponId.WispLantern)
                return;
            var b = SmBodyOf(p);
            int step = Mathf.RoundToInt(fx.Pos2.Y);
            if (step < Game.WispSteps)
                SmBegin(b, SmKitOf(WeaponId.WispLantern).ComboC[step], SmMove.Shot, fx.Radius);
            else if (b.Move == SmMove.Shot && b.Clip != null)
                b.At = Mathf.Min(b.At, KtClock - b.Clip.End / b.Pace);  // (back to what's under it)
        }

        /// SeeShot: a new bullet that left a Summoner's weapon.
        void SmShot(Player p, Bullet shot)
        {
            if (SmHas(p) && p.Weapon.Id == WeaponId.SpriteStaff && shot.Kind == Defs.FireflyShot)
                SmBegin(SmBodyOf(p), SmKitOf(p.Weapon.Id).ShotC, SmMove.Shot);
        }

        void SmFrom(Player p, SmMove move)
        {
            if (!SmHas(p))
                return;
            var kit = SmKitOf(p.Weapon.Id);
            SmBegin(SmBodyOf(p), move == SmMove.Alt ? kit.AltC : kit.ShotC, move);
        }

        Player SmNear(V2 at, WeaponId id, float reach)
        {
            Player best = null;
            foreach (var p in game.Players.Values)
                if (p.Weapon != null && p.Weapon.Id == id && p.Disp.DistanceTo(at) < reach)
                {
                    reach = p.Disp.DistanceTo(at);
                    best = p;
                }
            return best;
        }

        /// Whose minion of that kind is nearest either spot.
        Player SmOwner(MinionKind kind, V2 a, V2 b)
        {
            Minion best = null;
            float near = 220f;
            foreach (var m in game.Minions.Values)
            {
                float d = m.Kind != kind ? 1e9f : Mathf.Min(m.Disp.DistanceTo(a), m.Disp.DistanceTo(b));
                if (d < near)
                {
                    near = d;
                    best = m;
                }
            }
            return best != null && game.Players.TryGetValue(best.Owner, out var p) ? p : null;
        }

        // --- The pose ------------------------------------------------------------------------------------------------------------

        /// What's under a move: the guard, breathing and walking, into the held pose by how far it's held.
        void SmUnder(Player p, SmBody b, SmKit kit, float t, float[] v)
        {
            var g = kit.GuardC;
            for (int k = 0; k < KtN; k++)
                v[k] = g.At(k, 0f, 0f);
            float breath = Mathf.Sin(t * 2.3f + p.Id * 1.7f), slow = Mathf.Sin(t * 1.1f + p.Id);
            v[KtHand + 2] += 0.45f * breath; v[KtLeft + 2] += 0.7f * breath; v[KtLeft] += 0.5f * slow;
            v[KtCrouch] -= 0.35f * breath; v[KtLean] += 0.8f * breath; v[KtBlade + 1] += 1.4f * slow; v[TmBlade + 1] += 1.2f * breath;
            var walk = b.Walk > 0f ? WalkOf(p) : null;
            if (walk != null)  // the free arm swings, what's held rides each step
            {
                float s = walk.Swing * b.Walk;
                v[KtLeft] -= 5f * s; v[KtLeft + 2] += 2f * Mathf.Abs(s);
                v[KtHand] += 1.6f * s; v[KtBlade + 1] += 3.5f * s; v[KtBlade] += 3f * s;
            }
            float on = KtSoft(b.Ready);
            if (on <= 0f)
                return;
            float at = kit.Charged ? b.Draw : b.ReadyT, live = on, spray = KtSoft(b.SprayK);
            for (int k = 0; k < KtN; k++)
            {
                float held = spray < 1f ? kit.ReadyC.At(k, at, v[k]) : 0f;
                if (spray > 0f)
                    held += (kit.SprayC.At(k, kit.Charged ? b.SprayT : at, v[k]) - held) * spray;
                v[k] = Mathf.Lerp(v[k], held, on);
            }
            switch (b.Weapon)
            {
                case WeaponId.GolemStaff: case WeaponId.ImpCaller:  // the Golem's: straining, the harder the fuller
                {
                    if (spray > 0f)  // (conducting the dance)
                    {
                        v[KtSide] += 3f * spray * live * Mathf.Sin(t * 10f); v[KtHand + 1] += 3f * spray * live * Mathf.Sin(t * 10f); v[KtHand] += 3f * spray * live * Mathf.Cos(t * 10f);
                        v[KtLeft + 2] += 3f * spray * live * Mathf.Abs(Mathf.Sin(t * 10f));
                    }
                    if (b.Weapon == WeaponId.ImpCaller)
                        break;
                    float q = b.Draw * b.Draw * live;
                    v[KtHand + 2] += 0.7f * q * Mathf.Sin(t * 47f); v[KtHand + 1] += 0.6f * q * Mathf.Sin(t * 39f); v[KtLeft + 2] += 0.8f * q * Mathf.Sin(t * 43f + 1f);
                    break;
                }
                case WeaponId.WyvernStaff:  // the staff bucks, the arm follows the fire about
                    v[KtHand + 2] += 0.6f * live * Mathf.Sin(t * 41f); v[KtBlade + 1] += 1.8f * live * Mathf.Sin(t * 33f);
                    v[KtLeft + 1] += 2.6f * live * Mathf.Sin(t * 3.1f); v[KtLeft + 2] += 1.6f * live * Mathf.Sin(t * 4.3f); v[KtTwist] += 4f * live * Mathf.Sin(t * 3.1f);
                    break;
                case WeaponId.SpiritChalk:  // led by the line it draws
                {
                    float way = Mathf.Clamp(b.Sway.X * 0.35f, -1f, 1f), s = Mathf.Sin(t * 9f);
                    v[KtHand + 1] += live * (7f * way + 1.8f * s); v[KtBlade] += live * (16f * way + 5f * s); v[KtTwist] += live * (14f * way + 2f * s);
                    v[KtSide] += live * 7f * way; v[KtLeft + 1] -= live * 5f * way; v[KtHand] += live * 1.2f * Mathf.Cos(t * 7f);
                    break;
                }
                case WeaponId.HiveCenser:  // round and round
                {
                    float a = t * 6.5f;
                    v[KtHand] += live * 3.4f * Mathf.Cos(a); v[KtHand + 1] += live * 5f * Mathf.Sin(a); v[KtHand + 2] += live * 2.2f * Mathf.Sin(a * 2f);
                    v[KtBlade] += live * 20f * Mathf.Sin(a + 0.6f); v[KtBlade + 1] += live * 8f * Mathf.Cos(a); v[KtTwist] += live * 7f * Mathf.Sin(a - 0.7f); v[KtSide] += live * 3f * Mathf.Sin(a);
                    v[KtLeft + 2] += live * 2.5f * Mathf.Sin(a * 0.5f); v[KtLeft + 1] += live * 3f * Mathf.Cos(a * 0.5f);
                    break;
                }
                case WeaponId.HoneybeeStaff:
                    if (b.Spray)  // it kicks, and it's swept
                    {
                        v[KtHand] += live * 0.9f * Mathf.Sin(t * 44f); v[KtHand + 2] += live * 0.7f * Mathf.Sin(t * 37f);
                        v[KtBlade] += live * 9f * Mathf.Sin(t * 5f); v[KtTwist] += live * 6f * Mathf.Sin(t * 5f); v[KtLean] += live * 2f * Mathf.Sin(t * 22f);
                    }
                    break;
            }
        }

        /// The pose at `t`: the move's, out of the last one and back into what's under it.
        void SmShown(Player p, SmBody b, SmKit kit, float t, float[] v)
        {
            SmUnder(p, b, kit, t, v);
            if (b.Move == SmMove.None || b.Clip == null)
                return;
            float s = (t - b.At) * b.Pace, into = KtSoft((t - b.At) / (b.Move == SmMove.Idle ? 0.3f : KtIn)), back = KtSoft((s - b.Clip.End) / SmBack);
            if (back >= 1f)
                return;
            for (int k = 0; k < KtN; k++)
            {
                float rest = v[k], at = b.Clip.At(k, s, rest);
                if (System.Array.IndexOf(SmRound, k) >= 0)
                    rest += 360f * Mathf.Round((at - rest) / 360f);
                at += (rest - at) * back;
                v[k] = into >= 1f ? at : b.K.From[k] + (at - b.K.From[k]) * into;
            }
        }

        /// The left hand, on the shaft or off it.
        static Vector3 SmLeft(float[] v, SmKit kit, Vector3 hand, Vector3 way) => Vector3.Lerp(KtV(v, KtLeft), hand + way * kit.Grip, Mathf.Clamp01(v[KtGrip]));

        /// PvFigureArms: the model's own hands as the move has them. False: not one of these.
        bool SmArms()
        {
            if (!SmOn(figP) || LookDrawsArms(figP))
                return false;
            var v = SmBodyOf(figP).K.Now;
            Vector3 way = KtWay(v[KtBlade], v[KtBlade + 1]);
            figR = KtV(v, KtHand);
            figL = SmLeft(v, SmKitOf(figP.Weapon.Id), figR, way);
            heroRodR = way;
            heroRodL = Vector3.Lerp(Vector3.right, way, v[KtGrip]).normalized;
            return true;
        }

        /// WpHeld: what its look laid flat in the hand, turned the way the move points it. False: held as its stance has it.
        bool SmPlace(Player p)
        {
            if (!SmOn(p) || LookDrawsArms(p))
                return false;
            var v = SmBodyOf(p).K.Now;
            float px = mU * MsHeroU, yaw = v[KtBlade] * Mathf.Deg2Rad;
            V2 dir = V2.FromAngle(mAim), side = new V2(-dir.Y, dir.X);  // (its right)
            V2 g = MW(0f, 0f) - wpO;
            Vector3 from = new Vector3(g.X, g.Y, wpItems[0].At.z), to = WpStancePx(KtV(v, KtHand), mAim, px);
            Vector3 x0 = new Vector3(dir.X, dir.Y, 0f), y0 = new Vector3(side.X, side.Y, 0f);
            Vector3 x1 = KtArena(KtWay(v[KtBlade], v[KtBlade + 1]), dir, side), y1 = KtArena(new Vector3(-Mathf.Sin(yaw), Mathf.Cos(yaw), 0f), dir, side), z1 = Vector3.Cross(x1, y1);
            for (int i = 0; i < wpItems.Count; i++)
            {
                var w = wpItems[i];
                Vector3 d = w.At - from, x = w.X;
                w.At = to + x1 * Vector3.Dot(d, x0) + y1 * Vector3.Dot(d, y0) + z1 * d.z;
                w.X = x1 * Vector3.Dot(x, x0) + y1 * Vector3.Dot(x, y0) + z1 * x.z;
                // (WpDraw stands every part upright: past straight up, it's the other way round)
                if (Vector3.Dot(Vector3.Cross(Vector3.forward, w.X), y1) < 0f && Vector3.Dot(x, x0) > 0.7f)
                    w.Roll += MathX.Pi;
                wpItems[i] = w;
            }
            return true;
        }

        /// DrawBoneGuard: the club in its move's pose, both arms on it or one. False: as its look has it.
        bool SmClub(Player p)
        {
            if (!SmOn(p) || !WpPose(p.Disp, 1f, "FemurClub", p))
                return false;
            var b = SmBodyOf(p);
            var v = b.K.Now;
            var kit = SmKitOf(p.Weapon.Id);
            float u = HeroUnit(p), roll = Mathf.Cos(v[KtBlade + 1] * Mathf.Deg2Rad) < 0f ? MathX.Pi : 0f;
            KtAxes(p.Aim, out V2 dir, out V2 side);
            Vector3 hand = KtV(v, KtHand), way = KtWay(v[KtBlade], v[KtBlade + 1]);
            KtPart("FemurClub", hand, way, roll, 1f, u, dir, side, 1.12f);
            wpHot = OssuSoul.WithAlpha(0.35f + 0.65f * b.Lit);
            KtPart("FemurRunes", hand, way, roll, 1f, u, dir, side, 1.12f);
            wpHot = default(Rgba);
            KtArm(1, hand, way, u, dir, side);
            KtArm(-1, SmLeft(v, kit, hand, way), Vector3.Lerp(Vector3.right, way, v[KtGrip]).normalized, u, dir, side);
            WpDone();
            return true;
        }

        /// How brightly what it holds is working (0-1), and its orbits' own time: faster while it does (HeldWeaponsBlender.cs).
        float SmLit(Player p, ref float t)
        {
            if (!SmOn(p))
                return 0f;
            var b = SmBodyOf(p);
            t += b.Spin;
            return b.Lit;
        }

        /// How far its boulder or its imps are drawn (0-1), easing off once they're gone.
        float SmDrawn(Player p) => SmOn(p) ? SmBodyOf(p).Draw * SmBodyOf(p).Ready : 0f;

        // --- The casts over another weapon's moves -------------------------------------------------------------------------------

        static readonly int[] SmOver = { KtPitch, KtRoll, KtUp, KtCrouch, KtLean, KtTwist, KtSide, TmBlade, TmBlade + 1,
            KtFootR, KtFootR + 1, KtFootR + 2, KtFootL, KtFootL + 1, KtFootL + 2 };

        /// BearTick: the Bear Totem's casts, its paws free for them (`free`: it's in no move of its own).
        void SmCastOver(Player p, KtBody k, bool free, float now)
        {
            var b = SmFor(p, now);
            b.Seen++;
            if (!PwLone && SmSlots(p, b) && !free)
                b.Clip = null;
            k.Heads = true;
            float dt = Mathf.Clamp(now - b.Clock, 0f, 0.1f), glow = 0f;
            if (b.Move == SmMove.Cast && b.Clip != null)
            {
                float s = now - b.At, w = KtSoft(s / 0.08f) * (1f - KtSoft((s - b.Clip.End) / SmBack));
                if (!free && s < b.Clip.End)
                    b.At = now - b.Clip.End;  // (a paw comes first)
                if (w > 0f)
                {
                    foreach (int c in SmOver)
                        k.Now[c] = Mathf.Lerp(k.Now[c], b.Clip.At(c, s, k.Now[c]), w);
                    for (int i = 0; i < 3; i++)
                    {
                        k.Now[KtHand + i] = Mathf.Lerp(k.Now[KtHand + i], b.Clip.At(KtHand + i, s, k.Now[KtHand + i]), w);
                        k.Now[KtLeft + i] = Mathf.Lerp(k.Now[KtLeft + i], b.Clip.At(KtLeft + i, s, k.Now[KtLeft + i]), w);
                    }
                    glow = Mathf.Max(b.Clip.At(KtCut, s, 0f), b.Clip.At(TmCut, s, 0f)) * w;
                }
            }
            float u = HeroUnit(p);
            b.Glow = b.CastGlow;
            SmPathOf(b.Head, glow, now, KtAt(k.Now, p.Disp, p.Aim, u, KtV(k.Now, KtHand)));
            SmPathOf(b.Left, glow, now, KtAt(k.Now, p.Disp, p.Aim, u, KtV(k.Now, KtLeft)));
            SmForget(b, now);
            b.Lit = Mathf.Max(glow, b.Lit - dt * 4f);
            b.Clock = now; b.Disp = p.Disp; b.Aim = p.Aim;
        }

        // --- The light it works with ---------------------------------------------------------------------------------------------

        /// An ability's own light: green for what mends, gold and earth for what guards, red and violet for what hunts.
        static Rgba SmGlowOf(Player p, AbilityId id)
        {
            switch (id)
            {
                case AbilityId.GolemWall: case AbilityId.Titan: case AbilityId.Earthquake: return new Rgba(1f, 0.62f, 0.28f);
                case AbilityId.ForcePact: return new Rgba(0.72f, 0.45f, 1f);
                case AbilityId.Stampede: case AbilityId.MammothFall: return new Rgba(1f, 0.76f, 0.42f);
                case AbilityId.BonePhalanx: return new Rgba(0.62f, 0.95f, 0.84f);
                case AbilityId.TidalTusker: case AbilityId.OctopusFamiliar: return new Rgba(0.36f, 0.78f, 1f);
                case AbilityId.MendingWeb: case AbilityId.SleepyCat: return new Rgba(0.86f, 0.94f, 1f);
                case AbilityId.Phoenix: return new Rgba(1f, 0.52f, 0.2f);
                case AbilityId.SoulLantern: return new Rgba(0.45f, 0.95f, 0.9f);
                case AbilityId.WorldTree: case AbilityId.TortoiseOracle: return new Rgba(0.5f, 1f, 0.52f);
                case AbilityId.HoneyRaid: return new Rgba(1f, 0.8f, 0.28f);
                case AbilityId.Hydra: return new Rgba(0.62f, 0.95f, 0.3f);
                case AbilityId.BatSwarm: case AbilityId.BroodQueen: return new Rgba(0.75f, 0.35f, 0.95f);
                case AbilityId.Legion: case AbilityId.AlphaCall: return new Rgba(1f, 0.34f, 0.3f);
                case AbilityId.LandShark: case AbilityId.RodentMinigun: return new Rgba(0.95f, 0.72f, 0.45f);
                default: return p.Def.Color;
            }
        }

        /// The circle a cast draws round its feet.
        struct SmSeal { public int Who; public float T, Size, Turn; public Rgba Col; }
        readonly List<SmSeal> smSeals = new List<SmSeal>();
        const float SmSealLife = 0.85f;

        void SmNote(Player p, float size, Rgba col)
        {
            if (smSeals.Count > 12)
                smSeals.RemoveAt(0);
            smSeals.Add(new SmSeal { Who = p.Id, T = juiceClock, Size = size, Turn = p.Aim, Col = col });
        }

        /// With the Katana's trails (KtTrails): the light the weapon's head and the left hand draw through the air, and the circles on the floor.
        void SmDraw(bool glow)
        {
            foreach (var p in game.Players.Values)
            {
                if (!smBodies.TryGetValue(unchecked(p.Id + pwSalt), out var b) || p.Downed || KtClock - b.Clock > 0.05f || !(SmOn(p) || BearOn(p)))
                    continue;
                bool cast = b.Move == SmMove.Cast;
                Rgba c = cast ? b.CastGlow.Mix(b.Glow, 0.25f) : b.Glow;
                float wide = b.Weapon == WeaponId.BoneGuard ? 15f : cast ? 9f : 7f;
                if (b.Head.Count < 2 && b.Left.Count < 2)
                    continue;
                EfBegin(p.Disp);
                SmRibbon(b.Head, wide, c, glow);
                SmRibbon(b.Left, 7f, c, glow);
                if (glow)
                {
                    SmSpark(b.Head, c, cast ? 11f : 8f, p.Id * 7);
                    SmSpark(b.Left, c, 9f, p.Id * 7 + 3);
                }
                EfEnd();
            }
            for (int i = smSeals.Count - 1; i >= 0; i--)
            {
                var s = smSeals[i];
                float a = juiceClock - s.T;
                if (a < 0f || a > SmSealLife * s.Size)
                    smSeals.RemoveAt(i);
                else if (glow && game.Players.TryGetValue(s.Who, out var p))
                    SmCircle(p.Disp, s, a / (SmSealLife * s.Size), HeroUnit(p));
            }
        }

        /// A light's path: soft and wide in the glow's pass, a bright thread in the world's.
        void SmRibbon(List<SmLight> path, float wide, Rgba col, bool glow)
        {
            if (path.Count < 2)
                return;
            EfSliceAt(new V2(path[path.Count - 1].At.x, path[path.Count - 1].At.y));
            Vector3 l = Vector3.zero, r = l, across = l;
            float before = 0f;
            bool on = false;
            for (int i = 0; i < path.Count; i++)
            {
                var q = path[i];
                float k = 1f - (KtClock - q.T) / SmTrailLife;
                if (k <= 0f)
                    continue;
                var o = path[i + 1 < path.Count ? i + 1 : i - 1];
                Vector3 d = (o.At - q.At) * (i + 1 < path.Count ? 1f : -1f);
                if (d.sqrMagnitude > 1e-4f)
                {
                    Vector3 x = EfAcross(d);
                    across = Vector3.Dot(x, across) < 0f ? -x : x;
                }
                float a = q.E * k * (glow ? 0.34f : 0.75f), w = wide * (glow ? 1f : 0.3f) * (0.15f + 0.85f * k);
                Vector3 c = EfCam(q.At), h = across * w;
                if (on && a + before > 0.01f)
                {
                    Color ca = EfInk(col.WithAlpha(before)), cb = EfInk(col.WithAlpha(a));
                    EfQuadCam(l, c + h, c - h, r, ca, cb, cb, ca);
                }
                l = c + h; r = c - h; before = a; on = true;
            }
        }

        /// What shines at the end of a path: a soft light with a few motes about it.
        void SmSpark(List<SmLight> path, Rgba col, float size, int seed)
        {
            if (path.Count == 0)
                return;
            var q = path[path.Count - 1];
            if (q.E <= 0.02f || KtClock - q.T > 0.05f)
                return;
            V2 at = new V2(q.At.x, q.At.y);
            EfPuff(at, q.At.z, size * (0.7f + 0.3f * q.E), col.WithAlpha(0.4f * q.E));
            for (int i = 0; i < 4 && !FxCalm; i++)
            {
                float a = KtClock * (6f + i) + seed + i * 1.57f, d = size * (0.8f + 0.35f * Mathf.Sin(KtClock * 9f + i * 2f));
                EfBall(at + V2.FromAngle(a) * d, q.At.z + d * 0.7f * Mathf.Sin(a * 1.3f + i), 1.5f, col.Mix(Rgba.White, 0.4f).WithAlpha(0.8f * q.E), 6);
            }
        }

        /// The circle: two rings turning against each other, a star between them, its points going out one by one.
        void SmCircle(V2 at, SmSeal s, float f, float u)
        {
            float grow = KnUp(f / 0.22f), fade = f < 0.45f ? 1f : 1f - KtSoft((f - 0.45f) / 0.55f), r = 30f * s.Size * u * (0.45f + 0.55f * grow), turn = s.Turn + (1f - grow) * 2.4f + f * 0.9f;
            Rgba c = s.Col.WithAlpha(0.4f * fade), dim = s.Col.WithAlpha(0.2f * fade);
            EfBegin(at);
            EfDown();
            Arc(at, r, 1.8f, c, 40);
            Arc(at, r * 0.8f, 1f, dim, 36);
            int n = s.Size > 1.2f ? 7 : 5;
            for (int i = 0; i < n; i++)  // the star, and a mark over each of its points
            {
                float a = turn + i * MathX.Tau / n, b = turn + (i + 2) * MathX.Tau / n;
                Line(at + V2.FromAngle(a) * (r * 0.8f), at + V2.FromAngle(b) * (r * 0.8f), 1.1f, dim);
                float m = -turn * 1.4f + i * MathX.Tau / n;
                Arc(at, r * 0.9f, 3.4f, c, 6, m, 0.26f);
            }
            EfUp();
            for (int i = 0; i < n && !FxCalm; i++)  // light coming up off it
            {
                float v = Mathf.Repeat(f * 1.6f + i * 0.37f, 1f), a = turn * 0.6f + i * MathX.Tau / n;
                EfBall(at + V2.FromAngle(a) * (r * 0.92f), 3f + 34f * v * s.Size, 1.7f * (1f - v), s.Col.Mix(Rgba.White, 0.35f).WithAlpha(0.8f * fade * (1f - v)), 6);
            }
            EfEnd();
        }
    }
}
