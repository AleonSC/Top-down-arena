using System;
using System.Collections.Generic;
using System.Globalization;

namespace Arena
{
    /// The Censer's moves (Censer.cs): the chain's four steps, then the Alt. The number goes in the step's effect.
    public enum CnMove : byte { None, Sweep, ReturnSweep, RisingSwing, Benediction, Lifeline }

    /// The Censer's moves as poses in time (Docs/CenserRework.md): the knight's body (PosedMove's letters, played by Game/Views/Models/CenserMoves.cs) and, in
    /// its own line, the head on the end of the chain. The host times every hit, heal and puff of incense from them, so the head is where the hit says it is.
    public static class CenserMotion
    {
        public const float BaseReach = 104f;  // the sweeps' reach, px: what the head's distances were drawn at
        const float D2R = MathX.Pi / 180f;

        /// Where the head is: degrees off the aim (to the right is more; it runs on past a full turn), px out from the knight, px off the floor.
        public struct Ball { public float Deg, Out, Up; }

        public class Move : PosedMove
        {
            public CnMove Id;
            public string Name;
            public string Head;      // <s> <degrees> <px out> <px up>, ...
            public float Len;        // s until the next may take over
            public float From, To;   // when the head can hit; the same twice: everyone within Half degrees of the aim at once
            public float Half, Reach, Push, Up, Stun, Dmg;  // ... px, px, how high it throws them (px), s, and its damage at the weapon's base
            public float Heal, HealAt, HealR;       // what it heals everyone near you, when, and how far (px)
            public float SmokeAt;                   // when it leaves its incense
            public float StepAt, StepTime, StepIn;  // the step in: when, how long, how far (your own game, standing still)
            public Sfx Sound;

            public Ball HeadAt(float t) => new Ball { Deg = At('H', 0, t, 0f), Out = At('H', 1, t, 0f), Up = At('H', 2, t, 0f) };

            /// The head's bearing off the aim is what the slices of a cut go by.
            public override float Bearing(float t) => At('H', 0, t, 0f) * D2R;
        }

        // The guard: upright, the chain short, the left hand raised in blessing.
        public const string Guard = "h 0 13 11 34|l 0 15 -9 13|g 0 0|y 0 0|c 0 1.5|n 0 2|w 0 8|s 0 0|u 0 0|p 0 0|r 0 0|R 0 -5 8 0|L 0 7 -6 0";
        public static readonly Ball Rest = new Ball { Deg = 62f, Out = 34f, Up = 14f };

        // Lifeline: the head reaches the ally (or the spot), it's hauled in, and lands by you; then the wave goes out.
        public const float LineLand = 0.26f, LinePull = 0.4f, LineHome = 0.72f, LineWave = 0.75f, LineBack = 0.92f;

        static readonly Move[] Moves =
        {
            null,
            new Move { Id = CnMove.Sweep, Name = "Sweep", Len = 0.42f, Dmg = 18f, Heal = 4f, HealAt = 0.2f, HealR = 140f, SmokeAt = 0.3f, StepAt = 0.1f, StepTime = 0.14f, StepIn = 5f, Sound = Sfx.CenserSweep1,
                From = 0.11f, To = 0.3f, Reach = 104f, Push = 9f,
                Head = ".1 128 52 46,.16 66 84 30,.2 4 90 25,.25 -72 88 23,.33 -112 62 28,.42 -118 50 22",
                Body = "h .1 2 17 35,.16 16 11 31,.2 20 2 28,.25 14 -9 26,.42 8 -11 28|l .1 8 -12 4,.2 -4 -15 -2,.42 -2 -14 2|y .1 44,.17 6,.25 -40,.42 -46|w .1 34,.25 -28,.42 -28"
                    + "|c .1 0,.17 5,.25 8,.42 5|n .1 -6,.18 16,.25 20,.42 10|s .1 8,.25 -9,.42 -4|R .1 -6 9 4,.19 13 8 0|L .1 9 -7 0,.19 -8 -8 0" },
            new Move { Id = CnMove.ReturnSweep, Name = "Return Sweep", Len = 0.42f, Dmg = 18f, Heal = 4f, HealAt = 0.2f, HealR = 140f, SmokeAt = 0.3f, StepAt = 0.1f, StepTime = 0.14f, StepIn = 5f, Sound = Sfx.CenserSweep2,
                From = 0.11f, To = 0.3f, Reach = 104f, Push = 9f,
                Head = ".1 -128 54 20,.16 -66 84 22,.2 -4 90 26,.25 72 88 34,.33 114 62 44,.42 122 50 34",
                Body = "h .1 4 -13 27,.16 16 -4 28,.2 20 5 31,.25 15 13 35,.42 5 17 36|l .1 -2 -17 0,.2 2 -18 2,.42 15 -9 8|y .1 -52,.17 -6,.25 40,.42 46|w .1 -34,.25 30,.42 28"
                    + "|c .1 9,.17 6,.25 1,.42 3|n .1 20,.25 2,.42 2|s .1 -8,.25 9,.42 5|R .1 12 8 0,.22 -8 9 0|L .1 -7 -8 4,.19 14 -7 0" },
            new Move { Id = CnMove.RisingSwing, Name = "Rising Swing", Len = 0.52f, Dmg = 22f, Heal = 5f, HealAt = 0.22f, HealR = 140f, SmokeAt = 0.24f, StepAt = 0.13f, StepTime = 0.1f, StepIn = 8f, Sound = Sfx.CenserRise,
                From = 0.2f, To = 0.2f, Half = 62f, Reach = 112f, Push = 12f, Up = 48f, Stun = 0.8f,
                Head = ".1 168 58 22,.15 92 44 13,.2 8 84 16,.25 2 90 44,.31 -6 66 84,.4 -40 34 98,.52 -110 32 96",
                Body = "h .1 -9 15 27,.15 4 15 20,.2 17 8 22,.25 20 4 36,.31 13 3 50,.4 6 3 56,.52 3 2 56|l .1 14 -8 6,.2 2 -14 -2,.31 12 -8 12,.52 12 -8 14"
                    + "|y .1 50,.15 36,.2 4,.28 -18,.52 -10|w .1 30,.2 2,.31 -16,.52 -6|c .1 9,.18 12,.28 -1,.4 -2,.52 1|n .1 18,.19 24,.3 -14,.52 -6|p .17 3,.3 -8,.52 0|u .17 0,.28 5,.4 0"
                    + "|R .1 -10 9 0,.2 10 9 3,.28 12 9 0|L .1 9 -7 0,.24 -7 -7 0" },
            new Move { Id = CnMove.Benediction, Name = "Benediction", Len = 1f, Dmg = 26f, Heal = 8f, HealAt = 0.63f, HealR = 170f, SmokeAt = 0.6f, Sound = Sfx.CenserWhirl,
                From = 0.34f, To = 0.62f, Reach = 136f, Push = 30f, Up = 12f, Stun = 0.5f,
                Head = ".08 -170 46 84,.2 -310 60 88,.34 -500 74 76,.44 -640 112 44,.54 -770 120 24,.62 -850 112 18,.74 -930 66 16,.86 -996 44 15,1 -1018 34 14",
                Body = "h .1 2 2 57,.3 3 2 57,.4 12 4 44,.5 18 3 31,.62 16 4 26,.8 14 9 28,1 13 11 34|l .1 8 -8 16,.34 12 -9 10,.62 14 -13 14,.8 15 -11 15,1 15 -9 13"
                    + "|y .1 10,.34 -20,.44 -160,.54 -300,.64 -378,.8 -364,1 -360|w .1 12,.34 24,.6 -14,1 8|u .22 0,.34 9,.44 7,.54 0|c .1 4,.2 8,.34 -2,.5 2,.64 14,.8 12,1 1.5"
                    + "|n .1 -6,.34 -10,.62 22,.8 16,1 2|R .1 -4 8 0,.34 2 6 6,.5 6 8 5,.6 12 9 0,.82 12 9 0,1 -5 8 0|L .1 6 -7 0,.34 -2 -6 8,.5 -6 -6 5,.6 -13 -7 0,.82 -13 -7 0,1 7 -6 0" },
            new Move { Id = CnMove.Lifeline, Name = "Lifeline", Len = 1.25f, Sound = Sfx.CenserThrow,
                Head = ".09 158 48 52,.14 84 44 74,.185 10 66 62,.26 -2 196 30,.72 -50 60 30,.86 -20 50 30,1.25 62 34 14",
                Body = "h .09 -11 13 42,.14 -3 11 54,.2 16 7 48,.26 25 4 38,.38 25 4 36,.5 2 9 36,.66 -12 12 38,.9 8 11 34,1.25 13 11 34|g .28 0,.36 1,.66 1,.8 0"
                    + "|l .09 16 -8 8,.2 2 -13 0,.34 20 0 6,.8 16 -13 12,1.25 15 -9 13|y .09 50,.15 30,.22 -26,.38 -20,.5 24,.68 40,.9 0|w .09 34,.22 -22,.4 -14,.6 34,.9 8"
                    + "|c .09 4,.22 9,.38 11,.52 15,.7 12,1 2|n .09 -12,.22 34,.38 30,.52 -16,.68 -18,.9 6,1.25 2|p .4 0,.55 -8,.75 0"
                    + "|R .09 -11 9 0,.2 5 8 5,.26 18 8 0,.38 18 8 0,.48 -2 10 5,.56 -13 11 0,1 -5 8 0|L .09 10 -7 0,.26 -10 -8 0,.38 -10 -8 0,.52 13 -8 0,1 7 -6 0" },
        };

        public const int Count = (int)CnMove.Lifeline, Chain = (int)CnMove.Benediction;

        static CenserMotion()
        {
            foreach (var m in Moves)
            {
                if (m == null)
                    continue;
                m.Parse();
                var keys = m.Keys['H'] = new List<float[]>();
                foreach (var key in m.Head.Split(','))
                {
                    var n = key.Trim().Split(' ');
                    var v = new float[n.Length];
                    for (int i = 0; i < n.Length; i++)
                        v[i] = float.Parse(n[i], CultureInfo.InvariantCulture);
                    keys.Add(v);
                }
            }
        }

        public static Move Of(CnMove id) => Of((int)id);
        public static Move Of(int id) => id > 0 && id < Moves.Length ? Moves[id] : null;

        /// The chain step (1 to 4) out of a player's replicated Combo byte (the high bits count steps).
        public static int StepOf(int combo) => combo & 7;
    }
}
