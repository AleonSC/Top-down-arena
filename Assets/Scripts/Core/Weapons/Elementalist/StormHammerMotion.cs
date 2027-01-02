using System;

namespace Arena
{
    /// The Storm Hammer's moves (Docs/StormHammerRework.md): the four throws of the chain, in order, then the Alt.
    public enum HammerMove : byte { None, Hurl, Crescent, Ricochet, Skyfall, Slam }

    /// A flight of the hammer (FxKind.HammerFly): out along the aim, the Crescent's loop, a bounce from enemy to enemy, up into the clouds and down, back to the hand, and
    /// back out of the floor.
    public enum HammerLeg : byte { None, Out, Loop, Hop, Fall, Back, Pull }

    /// Each move as poses in time, which the figure plays (Game/Views/Models/StormMoves.cs; the letters: KnightMoves.cs), and the moments the host goes by: a line
    /// has no poses at 0, since a move goes on from wherever the last one left off. Times are s of the move at the base fire rate.
    public static class StormHammerMotion
    {
        public class Move
        {
            public HammerMove Id;
            public string Name, Body;
            public float Len;           // until the next may take over
            public float Leave, Catch;  // the hammer leaves the hand, and is back in it
        }

        // Skyfall: thrown, gone into the clouds, down on the floor, and pulled out of it. The Slam: its three bolts, and the blow.
        public const float FallLeave = 0.24f, FallUp = 0.24f, FallDrop = 0.1f, FallLand = 0.86f, FallPull = 1.16f;
        public const float SlamFirst = 0.28f, SlamEvery = 0.12f, SlamLand = 0.78f;
        public const int SlamBolts = 3;

        /// The guard: the hammer on the right shoulder, the left hand out at them.
        public const string Guard = "h 0 3 13 32|b 0 158 38|g 0 0|l 0 8 -2 4|y 0 22|B 0 22 0|c 0 4|n 0 4|w 0 16|s 0 0|u 0 0|p 0 0|r 0 0|R 0 -9 9 0|L 0 10 -6 0|E 0 90|e 0 0";

        static readonly Move[] moves =
        {
            null,
            new Move { Id = HammerMove.Hurl, Name = "Hurl", Len = 0.74f, Leave = 0.2f, Catch = 0.66f,
                Body = "h .1 -3 13 41,.15 2 11 50,.2 19 5 42,.28 17 -3 24,.46 14 6 34,.66 9 12 38,.74 3 13 32|b .1 172 30,.15 172 82,.2 0 50,.28 -18 -40,.5 10 60,.66 12 76,.74 158 38|l .1 12 2 8,.2 -4 -2 0,.3 -10 -4 -2,.56 4 0 2,.74 8 -2 4"
                    + "|w .1 40,.15 24,.2 -24,.3 -34,.5 -10,.74 16|y .1 34,.2 -8,.3 -18,.5 0,.74 22|n .1 -14,.15 -8,.2 24,.3 32,.5 8,.74 4|c .1 7,.2 8,.3 10,.5 4,.74 4|u .1 0,.16 4,.22 0"
                    + "|R .1 -11 9 0,.18 4 9 6,.24 14 8 0,.5 12 8 0,.62 0 9 4,.74 -9 9 0|L .1 12 -6 0,.24 -8 -8 0,.5 -6 -8 0,.64 4 -7 3,.74 10 -6 0|e .1 0,.14 1,.2 1,.22 0" },
            new Move { Id = HammerMove.Crescent, Name = "Crescent", Len = 0.98f, Leave = 0.19f, Catch = 0.84f,
                Body = "h .09 -2 16 26,.14 8 16 25,.19 22 4 26,.27 16 -14 30,.5 12 -10 30,.7 12 -12 32,.84 13 -14 32,.9 6 -15 34,.98 4 -14 34|b .09 138 4,.14 92 2,.19 26 2,.27 -70 10,.7 -50 30,.84 -20 20,.9 -112 26,.98 -132 30|E .1 0,.98 0"
                    + "|l .09 10 0 4,.19 -2 -4 0,.3 -12 -2 2,.7 -8 0 4,.98 -10 4 -2|w .09 42,.14 24,.19 -6,.27 -36,.5 -22,.84 -26,.98 -40|y .09 44,.19 -6,.27 -36,.6 -16,.84 -18,.98 -36|n .09 8,.19 18,.27 16,.6 4,.98 8"
                    + "|c .09 9,.19 9,.3 7,.6 3,.98 6|s .09 10,.2 -8,.5 -2,.98 -4|R .09 -11 10 0,.17 6 11 4,.24 12 8 0,.98 12 8 0|L .09 11 -7 0,.24 -8 -9 0,.98 -9 -8 0|e .1 0,.12 1,.2 1,.24 0" },
            new Move { Id = HammerMove.Ricochet, Name = "Ricochet", Len = 1.14f, Leave = 0.2f, Catch = 0.99f,
                Body = "h .09 2 -15 32,.14 10 -14 30,.2 22 4 27,.27 15 17 30,.5 12 12 34,.8 12 8 42,.99 8 11 44,1.06 1 13 38,1.14 3 13 32|b .09 -140 20,.14 -100 8,.2 -14 2,.27 66 12,.6 50 50,.99 20 76,1.06 150 60,1.14 158 38|E .2 0,.9 90"
                    + "|l .09 -8 6 0,.2 -6 -2 0,.3 -12 -4 0,.7 6 0 4,1.14 8 -2 4|w .09 -44,.14 -26,.2 8,.27 34,.6 10,.99 8,1.14 16|y .09 -44,.2 10,.27 34,.6 8,.99 4,1.14 22|n .09 10,.2 20,.3 14,.6 2,.99 -8,1.06 2,1.14 4"
                    + "|c .09 9,.2 9,.3 7,.6 3,.99 2,1.06 7,1.14 4|s .09 -9,.2 8,.5 0|R .09 11 8 0,.24 -8 10 0,.9 -8 10 0,1.14 -9 9 0|L .09 -9 -8 0,.16 6 -8 4,.24 13 -7 0,.9 13 -7 0,1.14 10 -6 0|e .1 0,.13 1,.21 1,.25 0" },
            new Move { Id = HammerMove.Skyfall, Name = "Skyfall", Len = 1.6f, Leave = FallLeave, Catch = 1.44f,
                Body = "h .12 4 12 14,.18 15 8 20,.24 15 7 46,.34 9 9 54,.74 8 9 55,.86 19 7 24,1.0 18 7 26,1.1 20 6 34,1.18 6 13 34,1.3 10 11 40,1.44 8 12 42,1.52 0 13 38,1.6 3 13 32|b .12 120 -34,.18 30 -10,.24 0 84,.34 0 88,1.44 10 78,1.52 150 60,1.6 158 38"
                    + "|l .12 6 2 -4,.24 -4 -2 -2,.4 4 -2 2,.74 2 -2 2,.86 -12 -4 -2,1.1 0 0 2,1.6 8 -2 4|w .12 28,.24 -6,.4 0,.74 6,.86 -22,1.1 -20,1.2 22,1.6 16|y .12 26,.24 0,.74 6,.86 -18,1.1 -16,1.22 22,1.6 22"
                    + "|n .12 26,.24 -8,.34 -18,.74 -20,.86 32,1.02 26,1.12 20,1.22 -10,1.44 -4,1.6 4|c .12 15,.24 2,.34 0,.74 0,.86 13,1.06 10,1.2 6,1.6 4|u .14 0,.24 9,.34 0,.72 0,.79 5,.86 0"
                    + "|R .12 -9 10 0,.24 6 8 4,.34 6 8 0,.76 4 8 3,.86 14 8 0,1.1 14 8 0,1.3 -8 9 0,1.6 -9 9 0|L .12 10 -7 0,.24 -2 -6 3,.34 -5 -7 0,.86 -11 -8 0,1.1 -11 -8 0,1.26 6 -7 3,1.36 10 -6 0|e .12 0,.15 1,.24 1,.27 0" },
            new Move { Id = HammerMove.Slam, Name = "Charged Slam", Len = 1.62f,
                Body = "E .16 90|g .1 0,.2 1,1.24 1,1.4 0|h .12 2 12 38,.22 4 5 54,.56 2 5 55,.64 -3 2 55,.72 16 1 50,.78 25 1 17,1.16 24 1 17,1.3 12 8 26,1.48 1 13 32,1.62 3 13 32"
                    + "|b .12 60 62,.22 10 94,.56 0 92,.64 0 130,.72 0 70,.78 0 -24,1.16 0 -24,1.3 50 10,1.48 150 36,1.62 158 38|l .12 6 -2 6,.22 0 0 0,1.24 0 0 0,1.44 6 -4 0,1.62 8 -2 4"
                    + "|y .12 14,.22 0,1.16 0,1.48 22|w .12 10,.22 2,.78 0,1.16 0,1.48 16|n .12 4,.22 -12,.56 -16,.64 -30,.78 50,1.16 42,1.36 14,1.62 4|p .53 0,.64 -14,.78 12,.96 6,1.26 0"
                    + "|c .12 8,.22 1,.5 5,.56 11,.62 0,.78 18,1.16 15,1.48 4|u .52 0,.61 28,.69 30,.78 0|R .14 -4 9 0,.5 -4 9 0,.62 4 8 9,.78 17 9 0,1.16 17 9 0,1.36 2 10 4,1.48 -9 9 0"
                    + "|L .14 8 -7 0,.5 8 -7 0,.62 -6 -8 10,.78 -12 -9 0,1.16 -12 -9 0,1.4 0 -8 3,1.52 10 -6 0|e .66 0,.68 1,.78 1,.86 0" },
        };

        /// How many moves there are, the Alt with them (their ids: 1 to Count).
        public static int Count => moves.Length - 1;

        /// A move by its id; null for none.
        public static Move Of(int id) => id > 0 && id < moves.Length ? moves[id] : null;
        public static Move Of(HammerMove id) => Of((int)id);

        /// The Crescent's loop, `u` of the way round it (0 to 1), from its thrower: px along the aim and to its right (at 1 x its reach).
        public static V2 Loop(float u) =>
            new V2(40f + 200f * (float)Math.Sin(Math.PI * Math.Pow(MathX.Clamp01(u), 0.86)), 66f * (float)Math.Cos(Math.PI * MathX.Clamp01(u)));
        public const float LoopFar = 240f;  // px: its furthest
    }
}
