namespace Arena
{
    /// The Blood Lash's moves (BloodLash.cs): the chain's five steps in order, then the Alt. The number goes in the step's effect.
    public enum LashMove : byte { None, Flay, Viper, Crossfang, Undertow, SpineSplitter, ThousandLashes }

    /// The Blood Lash's moves as poses in time (Docs/BloodLashRework.md): the body (PosedMove's letters, played by Game/Views/Models/LashMoves.cs) and, in a line of
    /// its own, the whip. The host times every hit from them. Neither has poses at 0: a move goes on from wherever the last one left off, and ends in the guard.
    public static class BloodLashMotion
    {
        public class Move : PosedMove
        {
            public LashMove Id;
            public string Name;
            /// h: how long the whip is (px), how long its tip lags the grip (s), how slack it is (0 none); p: how thick; e: how much it leaves in the air; r: how hot it is.
            public string Whip;
            public float Len;            // s until the next may take over
            public float Dmg, Reach;     // at the weapon's base damage; px
            public float From, To;       // a sweep: while the grip goes round
            public float Half;           // a crack: everyone within this many degrees of the aim
            public float Wide;           // a line: px either side of it
            public float[] Cracks;       // ... when each lands (s)
            public float Push, Up, Stun; // px, how high it throws them (px), s
            public int Links;            // blood links on each enemy it hits
            public float StepAt, StepTime, StepIn;  // the step in: when, how long, how far (your own game, standing still)
        }

        public const string Guard = "h 0 11 12 21|b 0 30 -20|g 0 0|l 0 9 -12 23|y 0 0|c 0 3|n 0 8|w 0 14|s 0 0|u 0 0|p 0 0|r 0 0|R 0 -6 8 0|L 0 7 -7 0|e 0 0";
        public const string WhipGuard = "h 0 105 .05 1|p 0 1|e 0 0|r 0 0";

        /// How far behind the grip the part of the whip that hits is (s).
        public const float Lag = 0.045f;

        // Viper: its bites. Thousand Lashes: the ten, then the one from overhead (landing that far ahead, that wide).
        public const int Bites = 6, Lashes = 10;
        public const float BiteAt = 0.14f, BiteEvery = 0.085f;
        public const float LashesAt = 0.16f, LashesEvery = 0.088f, FinaleAt = 1.41f, FinaleAhead = 120f, FinaleR = 115f, FinaleDmg = 80f, FinalePush = 40f, FinaleUp = 44f, FinaleStun = 0.6f;
        /// The Spine Splitter rips the chains out.
        public const float RipAt = 0.47f;

        static readonly Move[] Moves =
        {
            null,
            new Move { Id = LashMove.Flay, Name = "Flay", Len = 0.62f, Dmg = 52f, Reach = 185f, From = 0.16f, To = 0.295f, Push = 16f, Stun = 0.2f, Links = 1, StepAt = 0.1f, StepTime = 0.12f, StepIn = 10f,
                Body = "h .1 -7 17 27,.15 8 18 29,.2 26 3 28,.27 15 -16 29,.42 10 -16 27,.62 11 12 21"
                      + "|b .1 158 14,.15 118 8,.2 16 2,.27 -84 2,.34 -122 8,.44 -96 0,.62 30 -20|l .1 15 -9 27,.2 -4 -17 24,.42 -5 -16 23,.62 9 -12 23"
                      + "|w .1 46,.2 -10,.28 -40,.42 -28,.62 14|n .1 -2,.2 27,.3 20,.62 8|c .1 6,.2 9,.42 6,.62 3|s .1 9,.25 -9,.62 0"
                      + "|R .1 -9 9 0,.62 -6 8 0|L .1 4 -7 4,.19 17 -7 0,.44 16 -7 0,.62 7 -7 0",
                Whip = "h .1 150 .045 .2,.15 180 .045 0,.3 186 .04 0,.42 150 .07 .5,.62 105 .05 1|e .13 0,.15 1,.32 1,.38 0|p .1 1.2,.3 1.2,.62 1" },
            new Move { Id = LashMove.Viper, Name = "Viper", Len = 0.98f, Dmg = 30f, Reach = 185f, Half = 75f, Push = 12f, Stun = 0.3f, Links = 1,
                Body = "h .09 -5 16 34,.14 25 9 29,.2 20 11 33,.225 26 5 29,.28 20 7 34,.31 27 1 29,.37 20 3 34,.395 27 2 29,.45 20 6 34,.48 27 6 29,.53 20 2 34,.565 28 -3 29,.72 20 2 30,.98 11 12 21"
                      + "|b .09 120 30,.14 20 0,.2 30 24,.225 4 0,.28 10 24,.31 -16 0,.37 -10 24,.395 -4 0,.45 0 24,.48 12 0,.53 0 24,.565 -24 0,.72 0 -10,.98 30 -20"
                      + "|l .09 14 -10 28,.14 -5 -16 24,.565 -7 -17 25,.72 0 -16 23,.98 9 -12 23"
                      + "|w .09 42,.14 -10,.2 2,.225 -14,.28 -2,.31 -20,.37 -6,.395 -18,.45 -2,.48 -14,.53 -6,.565 -30,.74 -14,.98 14"
                      + "|n .09 -6,.14 24,.2 16,.225 26,.28 18,.31 28,.37 18,.395 28,.45 18,.48 28,.53 18,.565 34,.74 18,.98 8"
                      + "|c .09 4,.14 7,.565 10,.74 6,.98 3|R .1 -10 9 0,.7 -10 9 0,.98 -6 8 0|L .1 14 -7 0,.7 15 -7 0,.98 7 -7 0",
                Whip = "h .09 150 .05 .2,.14 180 .04 0,.58 180 .04 0,.74 140 .06 .6,.98 105 .05 1|e .1 0,.13 1,.58 1,.66 0|p .09 1.15,.98 1"
                      + "|r .12 0,.14 1,.56 1,.66 0" },
            new Move { Id = LashMove.Crossfang, Name = "Crossfang", Len = 0.86f, Dmg = 40f, Reach = 185f, Half = 46f, Cracks = new[] { 0.215f, 0.485f }, Push = 12f, Up = 12f, Stun = 0.2f, Links = 1,
                Body = "h .1 -4 15 50,.16 12 10 52,.21 26 0 32,.26 16 -13 18,.33 3 -16 34,.38 -2 -11 51,.43 12 -7 53,.48 26 3 32,.54 16 16 17,.66 12 17 20,.86 11 12 21"
                      + "|b .1 156 44,.16 58 76,.21 6 2,.26 -58 -34,.33 -150 4,.38 -150 52,.43 -56 76,.48 -4 2,.54 62 -34,.66 70 -20,.86 30 -20"
                      + "|l .1 16 -8 32,.21 -6 -16 24,.33 -4 -14 24,.43 16 -4 34,.5 -8 -15 22,.66 -4 -16 22,.86 9 -12 23"
                      + "|w .1 36,.21 -4,.27 -36,.38 -32,.48 8,.55 38,.86 14|n .1 -14,.21 24,.27 32,.38 -12,.48 26,.55 36,.86 8"
                      + "|c .1 1,.21 7,.27 10,.38 0,.48 8,.55 11,.86 3|u .34 0,.41 8,.48 0"
                      + "|R .1 -8 8 0,.34 -8 8 0,.42 4 8 8,.48 16 8 0,.7 14 8 0,.86 -6 8 0"
                      + "|L .1 6 -7 3,.2 16 -7 0,.36 14 -7 0,.44 2 -8 5,.5 -9 -8 0,.72 -7 -8 0,.86 7 -7 0",
                Whip = "h .1 150 .05 .2,.17 190 .05 0,.54 194 .05 0,.68 150 .07 .5,.86 105 .05 1|e .12 0,.15 1,.27 1,.31 0,.39 0,.42 1,.55 1,.62 0"
                      + "|p .1 1.25,.54 1.25,.86 1|r .16 0,.21 1,.27 0,.43 0,.48 1,.55 0" },
            new Move { Id = LashMove.Undertow, Name = "Undertow", Len = 0.8f, Dmg = 52f, Reach = 180f, From = 0.15f, To = 0.44f, Up = 34f, Stun = 0.3f, Links = 1,
                Body = "y .12 -46,.19 20,.3 170,.42 318,.5 366,.6 360,.8 360|h .12 8 -15 20,.2 23 4 14,.42 23 10 14,.52 12 18 20,.8 11 12 21"
                      + "|b .12 -116 0,.2 -20 -7,.42 12 -7,.52 72 -2,.64 60 -12,.8 30 -20"
                      + "|l .12 4 -4 22,.2 -8 -15 20,.42 -8 -15 20,.56 2 -16 24,.8 9 -12 23|c .12 8,.2 14,.42 13,.56 6,.8 3|n .12 14,.2 30,.42 24,.56 8"
                      + "|w .12 -36,.2 4,.42 8,.52 28,.8 14|s .2 -8,.42 -6,.56 0|R .14 -8 9 0,.24 -4 13 3,.34 -2 14 0,.5 -13 10 0,.66 -12 9 0,.8 -6 8 0"
                      + "|L .14 9 -8 0,.3 9 -9 0,.38 12 -6 5,.5 12 -9 0,.8 7 -7 0",
                Whip = "h .12 140 .05 .3,.2 176 .05 0,.46 182 .045 0,.62 140 .06 .6,.8 105 .05 1|e .15 0,.18 1,.5 1,.58 0|p .12 1.2,.46 1.2,.8 1" },
            new Move { Id = LashMove.SpineSplitter, Name = "Spine Splitter", Len = 1.04f, Dmg = 90f, Reach = 230f, Wide = 30f, Cracks = new[] { 0.415f }, Push = 14f, Up = 46f, Stun = 0.5f, Links = 2,
                Body = "h .12 8 9 18,.2 2 7 46,.27 -6 3 57,.31 8 2 54,.36 25 2 20,.66 24 2 18,.84 14 10 24,1.04 11 12 21"
                      + "|b .12 30 -20,.2 20 60,.27 0 142,.31 0 92,.36 0 -8,.66 0 -8,.84 30 -10,1.04 30 -20"
                      + "|l .12 9 -8 18,.2 3 -2 42,.27 -6 -1 53,.31 8 -1 50,.36 23 -2 16,.66 22 -2 14,.84 12 -12 22,1.04 9 -12 23"
                      + "|u .12 0,.2 20,.28 26,.36 0|n .12 28,.2 0,.28 -28,.36 48,.66 42,1.04 8|c .12 12,.2 1,.3 -1,.36 14,.66 12,1.04 3"
                      + "|w .12 10,.28 0,.66 0,1.04 14|p .28 -12,.36 12,.6 5,.8 0|R .12 -7 8 0,.24 -8 8 9,.36 -12 9 0,.7 -12 9 0,1.04 -6 8 0"
                      + "|L .12 7 -8 0,.24 2 -7 12,.36 15 -9 0,.76 15 -9 0,1.04 7 -7 0",
                Whip = "h .12 110 .05 .6,.2 170 .06 .1,.3 236 .03 0,.66 236 .03 0,.84 150 .06 .6,1.04 105 .05 1|e .26 0,.29 1,.38 1,.46 0"
                      + "|p .2 1.4,.66 1.4,1.04 1|r .28 0,.34 1,.5 0" },
            new Move { Id = LashMove.ThousandLashes, Name = "Thousand Lashes", Len = 1.94f, Dmg = 14f, Reach = 190f, Half = 50f, Push = 4f,
                Body = "h .1 -5 16 36,0.138 17 13 40,0.16 27 0 34,0.186 17 -13 31,0.226 17 -13 36,0.248 27 0 30,0.274 17 13 27,0.314 17 13 28"
                      + ",0.336 27 0 22,0.362 17 -13 19,0.402 17 -13 46,0.424 27 0 40,0.45 17 13 37,0.49 17 13 32,0.512 27 0 26,0.538 17 -13 23"
                      + ",0.578 17 -13 42,0.6 27 0 36,0.626 17 13 33,0.666 17 13 26,0.688 27 0 20,0.714 17 -13 17,0.754 17 -13 48,0.776 27 0 42"
                      + ",0.802 17 13 39,0.842 17 13 34,0.864 27 0 28,0.89 17 -13 25,0.93 17 -13 38,0.952 27 0 32,0.978 17 13 29,1.12 4 6 48"
                      + ",1.24 -7 3 58,1.3 4 2 56,1.36 25 1 16,1.62 24 1 16,1.78 13 10 22,1.94 11 12 21|b .1 130 26,0.138 74 20,0.16 0 0,0.186 -74 -12"
                      + ",0.226 -74 0,0.248 0 0,0.274 74 0,0.314 74 -16,0.336 0 0,0.362 -74 9.6,0.402 -74 34,0.424 0 0,0.45 74 -20.4,0.49 74 -8"
                      + ",0.512 0 0,0.538 -74 4.8,0.578 -74 24,0.6 0 0,0.626 74 -14.4,0.666 74 -18,0.688 0 0,0.714 -74 10.8,0.754 -74 36,0.776 0 0"
                      + ",0.802 74 -21.6,0.842 74 4,0.864 0 0,0.89 -74 -2.4,0.93 -74 10,0.952 0 0,0.978 74 -6,1.12 -90 50,1.24 0 140,1.3 0 90,1.36 0 -8"
                      + ",1.62 0 -8,1.94 30 -20|w .1 40,0.138 24,0.186 -26,0.226 -24,0.274 26,0.314 24,0.362 -26,0.402 -24,0.45 26,0.49 24,0.538 -26"
                      + ",0.578 -24,0.626 26,0.666 24,0.714 -26,0.754 -24,0.802 26,0.842 24,0.89 -26,0.93 -24,0.978 26,1.16 0,1.62 0,1.94 14|n .1 2"
                      + ",0.138 10,0.16 20,0.226 11,0.248 21,0.314 12,0.336 22,0.402 13,0.424 23,0.49 14,0.512 24,0.578 15,0.6 25,0.666 16,0.688 26"
                      + ",0.754 17,0.776 27,0.842 18,0.864 28,0.93 19,0.952 29,1.12 10,1.24 -30,1.36 52,1.62 44,1.94 8|s .1 0,0.16 6,0.248 -6,0.336 6"
                      + ",0.424 -6,0.512 6,0.6 -6,0.688 6,0.776 -6,0.864 6,0.952 -6,1.12 0|l .1 14 -10 28,0.16 -5 -13 27,0.248 -5 -17 23"
                      + ",0.336 -5 -13 27,0.424 -5 -17 23,0.512 -5 -13 27,0.6 -5 -17 23,0.688 -5 -13 27,0.776 -5 -17 23,0.864 -5 -13 27,0.952 -5 -17 23"
                      + ",1.12 4 -4 46,1.24 -6 -2 54,1.3 4 -2 52,1.36 22 -3 12,1.62 21 -3 12,1.94 9 -12 23|c .1 5,.16 8,1.04 10,1.14 12,1.24 -1,1.36 15"
                      + ",1.62 13,1.94 3|u 1.14 0,1.22 14,1.29 16,1.36 0|R .12 -12 9 0,1.14 -12 9 0,1.25 -6 8 9,1.36 -14 10 0,1.66 -14 10 0,1.94 -6 8 0"
                      + "|L .12 15 -8 0,1.14 15 -8 0,1.25 4 -8 12,1.36 15 -9 0,1.66 15 -9 0,1.94 7 -7 0|g 1.06 0,1.22 1,1.32 0",
                Whip = "h .1 150 .04 .1,.16 178 .03 0,1.04 182 .03 0,1.2 200 .05 0,1.62 205 .03 0,1.78 140 .06 .6,1.94 105 .05 1|e .11 0,.14 1,1.02 1"
                      + ",1.08 0,1.22 0,1.26 1,1.38 1,1.48 0|p .1 1.15,1.04 1.15,1.24 1.5,1.62 1.4,1.94 1|r .14 .3,1.04 .9,1.3 1,1.5 0" },
        };

        public const int Count = (int)LashMove.ThousandLashes, Chain = (int)LashMove.SpineSplitter;

        static BloodLashMotion()
        {
            foreach (var m in Moves)
                m?.Parse();
        }

        public static Move Of(LashMove id) => Of((int)id);
        public static Move Of(int id) => id > 0 && id < Moves.Length ? Moves[id] : null;

        /// The chain step (1 to 5) out of a player's replicated Combo byte (the high bits count steps).
        public static int StepOf(int combo) => combo & 7;
    }
}
