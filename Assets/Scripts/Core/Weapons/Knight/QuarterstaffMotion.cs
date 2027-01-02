using System;

namespace Arena
{
    /// The Quarterstaff's moves as poses in time (Docs/QuarterstaffRework.md), one line a move as the Halberd's are (PosedMove; the letters: HalberdMotion.cs). The figure
    /// plays them (Game/Views/Models/StaffMoves.cs) and the host times the hits from them (Quarterstaff.cs), so the lantern is where the hit says it is.
    /// Times are s of the move at the base fire rate, lengths px at the base reach (BaseReach), bearings off the aim, clockwise from above.
    public static class QuarterstaffMotion
    {
        public const float BaseReach = 145f, Length = 158f;  // the weapon's base reach; the staff, rear tip to lantern
        public const int Sweep = 1, Return = 2, Halo = 3, Slam = 4, Gather = 5;

        public class Move : PosedMove
        {
            public string Name;
            public float Len, Next = 0.9f;              // s it lasts; the share of it after which the next press counts
            public float CutFrom, CutTo;                // s: the lantern hits what it passes between them
            public float Land;                          // s: the Slam strikes the floor
            public float StepAt, StepTime, StepIn;      // the step in: when, how long, how far (your own game, standing still)

            /// How far out its lantern is at `t`, seen from above (px).
            public float Out(float t) => Math.Max(20f, At('h', 0, t, 8f) + (Length - At('g', 0, t, 44f)) * (float)Math.Cos(At('b', 1, t, 0f) * MathX.Pi / 180f));
        }

        public const string Guard = "h 0 8 5 27|b 0 8 12|g 0 44|y 0 14|c 0 3|n 0 6|w 0 12|s 0 0|u 0 0|p 0 0|r 0 0|R 0 -9 9 0|L 0 9 -7 0|E 0 0|e 0 0";
        public static readonly Move Rest = Parsed(new Move { Body = Guard });

        static readonly Move[] Moves =
        {
            null,
            Parsed(new Move { Name = "Sweep", Len = 0.42f, CutFrom = 0.09f, CutTo = 0.3f, StepAt = 0.1f, StepTime = 0.14f, StepIn = 6f,
                Body = "y .07 50,.17 6,.27 -32,.36 -42|b .07 118 6,.17 8 0,.27 -38 0,.36 -50 8|h .07 4 7 22,.15 18 11 25,.27 15 -6 25,.36 11 -5 27|g .07 46,.15 34,.27 32,.4 40"
                     + "|w .07 30,.17 4,.27 -24,.42 -24|n .07 2,.17 24,.27 22,.42 12|c .07 4,.17 8,.27 7,.42 5|s .07 7,.27 -8,.42 -4|R .07 -11 10 0,.13 2 12 5,.2 13 9 0|L .07 11 -7 0,.2 -9 -9 0|e .08 0,.1 1,.28 1,.34 0" }),
            Parsed(new Move { Name = "Return Sweep", Len = 0.42f, CutFrom = 0.09f, CutTo = 0.3f, StepAt = 0.1f, StepTime = 0.14f, StepIn = 6f,
                Body = "y .08 -50,.18 -4,.28 36,.36 46|b .08 -56 10,.18 2 0,.28 42 0,.38 66 2|h .08 6 -12 28,.17 18 -2 25,.28 21 13 30,.38 11 15 23|g .08 42,.17 33,.28 31,.4 40"
                     + "|w .08 -32,.18 4,.28 28,.42 28|n .08 8,.18 24,.28 22,.42 14|c .08 6,.18 8,.28 8,.42 6|s .08 -7,.28 9,.42 4|R .1 11 9 0,.22 -8 10 0|L .08 -9 -9 0,.14 2 -12 5,.22 13 -8 0|e .09 0,.11 1,.29 1,.35 0" }),
            // round on its toes, the lantern drawing a ring on the floor that flares as it closes (CutTo)
            Parsed(new Move { Name = "Halo", Len = 0.82f, CutFrom = 0.13f, CutTo = 0.5f, StepAt = 0.14f, StepTime = 0.2f, StepIn = 4f,
                Body = "y .08 62,.16 90,.28 240,.38 330,.5 402,.64 420,.82 400|b .08 76 -2,.16 56 -10,.28 20 -11,.38 4 -11,.5 -10 -9,.64 -12 14,.82 -18 34|h .08 2 13 24,.18 20 7 21,.4 23 -8 24,.52 19.5 -5 19,.66 15 -8 41,.82 13 -3 45|g .08 42,.18 32,.5 32,.66 44,.82 50"
                     + "|w .08 34,.18 10,.4 -6,.54 -16,.82 0|n .08 12,.2 28,.42 26,.56 8,.82 -2|c .08 9,.2 15,.42 14,.58 5,.82 2|s .1 6,.3 -6,.5 -4,.82 0|R .1 -9 10 0,.22 4 18 3,.36 2 18 3,.5 11 9 0|L .1 10 -7 0,.22 0 -8 0,.5 -9 -9 0|e .11 0,.14 1,.5 1,.56 0" }),
            Parsed(new Move { Name = "Lantern Slam", Len = 0.8f, Next = 1f, Land = 0.448f, StepAt = 0.3f, StepTime = 0.15f, StepIn = 8f,
                Body = "h .14 6 9 42,.28 0 6 55,.4 -7.5 5 58,.425 15 5 50,.448 28 9 24,.64 25.5 7 20,.8 19 9 22|b .14 34 52,.28 4 108,.4 -2 124,.425 -3 58,.448 -6 -12,.64 -6 -12,.8 0 2|g .14 74,.28 60,.4 52,.448 70,.64 70,.8 50"
                     + "|y .14 16,.28 0,.8 4|w .28 4,.448 0,.64 0,.8 8|u .2 0,.33 15,.405 14,.448 0|p .16 0,.39 -14,.448 11,.62 6,.76 0|c .16 9,.28 -2,.39 0,.45 15,.64 13,.8 5|n .16 12,.39 -26,.448 48,.64 42,.8 14"
                     + "|R .2 -6 8 0,.36 5 8 16,.448 16 9 0,.66 16 9 0,.8 0 9 0|L .2 4 -7 0,.36 -7 -7 9,.448 -13 -9 0,.66 -13 -9 0,.8 0 -8 0|e .39 0,.402 1,.45 1,.52 0" }),
            // the Alt: the staff upright, the lantern over it, until all it has drawn is let go (Game.GatherBurst)
            Parsed(new Move { Name = "Gathering Light", Len = 2.05f,
                Body = "h .14 4 6 24,.27 14 2 48,1.42 14 2 49,1.52 18 2 40,1.7 14 4 30,2.05 8 5 27|b .14 10 -6,.27 0 82,1.42 0 86,1.52 0 40,1.7 4 10,2.05 8 12|g .14 46,.27 46,1.52 44,2.05 44|y .14 20,.27 0,1.7 0,2.05 14|w .14 16,.27 0,1.7 0,2.05 12"
                     + "|n .14 18,.27 -12,.7 -8,1.42 -16,1.54 22,1.75 12,2.05 6|c .14 9,.27 1,1.42 0,1.54 11,1.75 8,2.05 3|R .18 -6 9 0,.27 -5 12 0,1.46 -5 12 0,1.54 10 9 0,1.75 10 9 0,1.95 -9 9 0|L .18 2 -8 0,.27 2 -12 0,1.46 2 -12 0,1.54 -9 -8 0,1.75 -9 -8 0,2.05 9 -7 0|e 2 0" }),
        };

        public const int Count = Gather;
        public static Move Of(int id) => id > 0 && id < Moves.Length ? Moves[id] : null;

        static Move Parsed(Move m)
        {
            m.Parse();
            return m;
        }

        /// The chain step (1 to 4) out of a player's replicated Combo byte (the high bits count swings).
        public static int StepOf(int combo) => combo & 7;
    }
}
