using System;
using System.Globalization;
using System.Text;

namespace Arena
{
    /// The Rapier's moves (Rapier.cs); the numbers go in the move's effect and Player.RapierMove.
    public enum RpMove : byte { None, Thrust, HighLow, Envelop, Heartseeker, CrossingCut, Moulinet, Pirouette, Flourish, Passata, Riposte }

    /// How a hit of the Rapier's lands: a stab down the line; the edge swept round; a crescent thrown; a mark on everyone it slips past, all of them opening at once.
    public enum RpHit : byte { Line, Cut, Wave, Marks }

    /// The Rapier's moves as poses in time (PosedMove.cs, Docs/RapierRework.md): the figure plays them (Game/Views/Models/KnightClips.cs: its letters) and the host
    /// times the hits from them. Here g is how long the blade is (1: its whole length), l the free hand and B the way it points.
    /// Times are s of the move at the base fire rate, lengths px at the base reach.
    public static class RapierMotion
    {
        public const float WaveSpeed = 760f, WaveFrom = 34f;                                  // a crescent: px/s, and how far ahead of you it starts
        public const float WheelFrom = 0.1f, WheelTo = 0.47f;                                 // the Riposte's blade going round: shots that meet it go back
        public const float EdgeAt = 0.12f, PointAt = 0.5f;                                    // into Passata and into Riposte, when the blade's light turns

        /// A step: `X` px along the aim over `Time`. A Lunge always goes (the host carries you); the others only while you stand still.
        public class Step { public float At, Time, X; public bool Lunge; }

        /// One hit: what it does (Dmg against the weapon's 18, Push px, Up how high it throws them, Stun s) and how it feels (Stop: the picture held, s; Shake, px).
        public class Hit
        {
            public RpHit Kind;
            public float At, To, Lands;       // when; a Cut and the Marks last until To, and the Marks open at Lands
            public float Reach, Half;         // px; a Line's and a Wave's half width
            public float Lean, Tilt;          // a Wave: off the aim, and how far it's tipped over (radians)
            public float Dmg, Push, Up, Stun, Stop, Shake;
            public bool Through;              // a Line: everyone on it, thrown a little to the side; else the nearest
        }

        public class Move : PosedMove
        {
            public RpMove Id;
            public string Name;
            public int Stance, To;            // the stance it belongs to (0 Point, 1 Edge), and the one it ends in
            public float Len;                 // s until the next may take over
            public Step[] Steps;
            public Hit[] Hits;
            public float GlintFrom, GlintTo;  // a held breath: the light running to the point before it's let go
        }

        /// The point drawn round in a circle: keys for b.
        static string Ring(float a, float b, float turns, float wide, float high, float up, float from = 0f)
        {
            int n = (int)Math.Round(Math.Abs(turns) * 10f);
            var s = new StringBuilder();
            for (int i = 0; i <= n; i++)
            {
                float u = i / (float)n, g = from + turns * u * MathX.Tau;
                s.AppendFormat(CultureInfo.InvariantCulture, "{0}{1:0.###} {2:0.#} {3:0.#}", i > 0 ? "," : "", a + (b - a) * u, wide * Math.Sin(g), up + high * Math.Cos(g));
            }
            return s.ToString();
        }

        /// The Flourish's small crescents, leaning left and right by turns.
        static Hit Crescent(int i)
        {
            float side = i % 2 == 0 ? 1f : -1f;
            return new Hit { Kind = RpHit.Wave, At = 0.1f + 0.105f * i, Reach = 250f, Half = 23f, Lean = -0.16f * side, Tilt = 0.35f * side, Dmg = 7f, Push = 7f, Up = 2f, Stop = 0.014f, Shake = 2f };
        }

        // The stances' guards. Point: side on, the blade level at them, the free hand up behind. Edge: open to them, the blade high behind its shoulder, the free hand out in front.
        public static readonly string[] Guards =
        {
            "h 0 15 6 27|b 0 0 3|g 0 0.5|l 0 -18 -13 43|B 0 200 60|y 0 0|p 0 0|r 0 0|u 0 0|c 0 5|n 0 3|w 0 -38|s 0 0|R 0 12 4 0|L 0 -12 -5 0|E 0 0|e 0 0",
            "h 0 3 17 43|b 0 128 38|g 0 0.8|l 0 17 -11 31|B 0 0 10|y 0 0|p 0 0|r 0 0|u 0 0|c 0 2|n 0 -2|w 0 22|s 0 0|R 0 -11 7 0|L 0 11 -5 0|E 0 0|e 0 0",
        };

        static readonly PosedMove[] GuardPoses = { new PosedMove { Body = Guards[0] }, new PosedMove { Body = Guards[1] } };

        static readonly Move[] Moves =
        {
            null,
            // ---- Stance 1, Point: one foe, down one line ----
            new Move { Id = RpMove.Thrust, Name = "Thrust", Len = 0.36f,
                Steps = new[] { new Step { At = 0.07f, Time = 0.05f, X = 8f } },
                Hits = new[]
                {
                    new Hit { At = 0.11f, Reach = 138f, Half = 17f, Dmg = 18f, Push = 6f, Up = 2f, Stop = 0.035f, Shake = 3.5f },
                },
                Body = "h .07 7 10 27,.12 26 3 30,.2 25 3 30,.36 15 6 27|b .07 4 1,.12 0 -1,.2 0 -1,.36 0 3|g .06 .62,.115 1.06,.2 1.06,.34 .5|l .07 -10 -13 44,.12 -23 -12 30,.2 -22 -12 30,.36 -18 -13 43|B .12 185 0,.2 185 0,.36 200 60"
                     + "|c .07 6,.12 11,.2 10,.36 5|n .07 -4,.12 26,.2 23,.36 3|w .07 -20,.12 -58,.2 -56,.36 -38|R .07 13 4 4,.12 25 3 0,.22 25 3 0,.36 12 4 0|L .12 -17 -6 0,.22 -17 -6 0,.36 -12 -5 0" },
            new Move { Id = RpMove.HighLow, Name = "High and Low", Len = 0.48f,
                Steps = new[] { new Step { At = 0.05f, Time = 0.18f, X = 8f } },
                Hits = new[]
                {
                    new Hit { At = 0.1f, Reach = 138f, Half = 17f, Dmg = 10f, Push = 3f, Stop = 0.025f, Shake = 2.5f },
                    new Hit { At = 0.225f, Reach = 142f, Half = 17f, Dmg = 12f, Push = 8f, Up = 3f, Stop = 0.04f, Shake = 4f },
                },
                Body = "h .05 6 10 32,.1 25 3 37,.155 6 9 27,.225 26 4 20,.31 25 4 20,.48 15 6 27|b .05 2 5,.1 0 3,.155 3 -2,.225 0 -4,.31 0 -4,.48 0 3|g .05 .62,.1 1.03,.155 .66,.225 1.07,.31 1.07,.46 .5|l .1 -22 -13 37,.225 -23 -12 24,.31 -22 -12 24,.48 -18 -13 43|B .1 190 20,.225 180 -10,.31 180 -10,.48 200 60"
                     + "|c .05 4,.1 3,.155 9,.225 15,.31 15,.48 5|n .05 -2,.1 18,.155 8,.225 34,.31 31,.48 3|w .05 -20,.1 -54,.155 -28,.225 -60,.31 -58,.48 -38|R .05 13 4 3,.1 18 4 0,.17 19 4 3,.225 28 4 0,.32 28 4 0,.48 12 4 0|L .1 -13 -5 0,.225 -19 -6 0,.32 -19 -6 0,.48 -12 -5 0" },
            new Move { Id = RpMove.Envelop, Name = "Envelop", Len = 0.58f,
                Steps = new[] { new Step { At = 0.05f, Time = 0.1f, X = 6f } },
                Hits = new[]
                {
                    new Hit { At = 0.2f, Reach = 100f, Half = 17f, Dmg = 4f, Stop = 0.012f, Shake = 1.5f },
                    new Hit { At = 0.385f, Reach = 104f, Half = 17f, Dmg = 14f, Push = 16f, Up = 26f, Stun = 1f, Stop = 0.07f, Shake = 6f },
                },
                Body = "h .06 20 6 28,.33 23 4 27,.36 24 4 21,.41 20 3 37,.5 19 3 38,.58 15 6 30|b .05 0 6," + Ring(0.07f, 0.33f, 2.2f, 15f, 13f, 2f) + ",.36 4 -13,.41 -4 44,.5 -5 50,.58 0 14|g .06 .86,.33 .92,.42 .92,.58 .5|l .1 -20 -13 40,.36 -22 -12 32,.42 -16 -15 46,.58 -18 -13 43"
                     + "|c .08 8,.34 11,.41 4,.5 4,.58 5|n .08 10,.34 18,.41 -4,.5 -4,.58 3|w .08 -46,.34 -52,.41 -40,.58 -38|u .36 0,.42 3,.49 0|R .08 18 4 0,.36 19 4 0,.58 12 4 0|L .08 -12 -5 0,.36 -14 -6 0,.58 -12 -5 0|e .345 0,.36 1,.42 1,.47 0" },
            new Move { Id = RpMove.Heartseeker, Name = "Heartseeker", Len = 1.06f, GlintFrom = 0.16f, GlintTo = 0.36f,
                Steps = new[] { new Step { At = 0.355f, Time = 0.055f, X = 60f, Lunge = true }, new Step { At = 0.66f, Time = 0.2f, X = -40f } },
                Hits = new[]
                {
                    new Hit { At = 0.4f, Reach = 182f, Half = 19f, Dmg = 44f, Push = 26f, Up = 7f, Stun = 0.5f, Through = true, Stop = 0.12f, Shake = 9f },
                },
                Body = "h .16 -7 13 35,.34 -10 13 36,.385 27 2 33,.56 26 2 33,.72 22 4 30,.9 15 6 27|b .16 2 0,.34 0 0,.385 0 -1,.62 0 -1,.9 0 3|g .16 .95,.34 .95,.385 1.3,.6 1.3,.84 .5|l .16 18 -6 35,.34 20 -5 35,.395 -25 -10 32,.6 -24 -10 32,.9 -18 -13 43|B .16 0 0,.34 0 0,.395 180 0,.6 180 0,.9 200 60"
                     + "|c .16 12,.34 16,.385 9,.42 15,.6 14,.9 5|n .16 -6,.34 -10,.385 48,.42 45,.6 39,.9 3|w .16 16,.34 20,.385 -64,.6 -62,.9 -38|u .345 0,.375 5,.415 0|R .16 9 5 0,.34 8 5 0,.37 20 4 6,.415 31 3 0,.62 31 3 0,.74 20 4 4,.9 12 4 0|L .16 -17 -6 0,.36 -19 -6 0,.415 -26 -6 0,.62 -26 -6 0,.76 -18 -6 3,.9 -12 -5 0" },

            // ---- Stance 2, Edge: everyone round you, on the move ----
            new Move { Id = RpMove.CrossingCut, Name = "Crossing Cut", Stance = 1, To = 1, Len = 0.4f,
                Steps = new[] { new Step { At = 0.09f, Time = 0.12f, X = 10f } },
                Hits = new[]
                {
                    new Hit { Kind = RpHit.Cut, At = 0.08f, To = 0.27f, Reach = 128f, Dmg = 14f, Push = 9f, Up = 3f, Stop = 0.035f, Shake = 3.5f },
                },
                Body = "h .08 4 18 42,.15 23 8 31,.21 21 -9 23,.28 12 -16 22,.4 8 -16 25|b .08 126 32,.15 34 6,.21 -44 -8,.28 -76 -10,.4 -84 6|g .08 .86,.14 1.06,.25 1.06,.4 .86|l .08 19 -11 32,.2 -6 -17 29,.28 -10 -17 30,.4 -8 -17 32|B .2 190 0,.4 200 20"
                     + "|y .08 22,.16 0,.25 -22,.4 -24|w .08 32,.15 0,.24 -32,.4 -28|n .08 -2,.16 20,.27 18,.4 8|c .08 3,.16 8,.27 8,.4 5|s .08 5,.24 -7,.4 -2|R .08 -11 7 0,.13 4 8 5,.19 16 6 0|L .1 11 -5 0,.22 -11 -7 0|e .08 0,.1 1,.23 1,.3 0" },
            new Move { Id = RpMove.Moulinet, Name = "Moulinet", Stance = 1, To = 1, Len = 0.62f,
                Steps = new[] { new Step { At = 0.09f, Time = 0.1f, X = 6f }, new Step { At = 0.37f, Time = 0.1f, X = 8f } },
                Hits = new[]
                {
                    new Hit { Kind = RpHit.Cut, At = 0.07f, To = 0.25f, Reach = 126f, Dmg = 10f, Push = 6f, Up = 3f, Stop = 0.035f, Shake = 3.5f },
                    new Hit { Kind = RpHit.Cut, At = 0.36f, To = 0.52f, Reach = 130f, Dmg = 14f, Push = 6f, Up = 16f, Stun = 0.3f, Stop = 0.035f, Shake = 3.5f },
                },
                Body = "h .07 8 -17 27,.15 24 0 28,.22 15 17 29,.29 3 12 49,.36 6 -9 49,.43 25 1 27,.5 15 18 27,.62 3 17 42|b .07 -98 10,.15 0 2,.22 84 6,.29 182 36,.36 288 22,.43 366 -4,.5 446 2,.62 488 38|g .07 .9,.14 1.06,.25 1,.36 .96,.42 1.08,.52 1.06,.62 .8"
                     + "|l .07 4 -16 30,.15 -10 -16 30,.25 14 -10 34,.36 16 -10 34,.43 -10 -16 30,.52 -10 -17 32,.62 17 -11 31|B .15 190 0,.28 0 10,.36 0 10,.43 190 0,.52 200 10,.62 360 10|y .07 -28,.15 0,.23 18,.36 -20,.43 0,.51 24,.62 0|w .07 -34,.15 0,.23 30,.36 -26,.43 0,.51 34,.62 22"
                     + "|n .07 6,.15 18,.24 8,.33 -6,.43 24,.52 18,.62 -2|c .07 6,.15 8,.28 3,.36 3,.43 10,.52 8,.62 2|s .07 -6,.23 6,.36 -5,.51 7,.62 0|u .27 0,.33 4,.41 0|R .15 15 6 0,.3 10 6 3,.43 -10 8 0|L .1 -11 -7 0,.3 2 -7 4,.43 17 -6 0,.54 16 -6 0,.62 11 -5 0|e .07 0,.09 1,.22 1,.27 .25,.35 .25,.38 1,.49 1,.55 0" },
            new Move { Id = RpMove.Pirouette, Name = "Pirouette", Stance = 1, To = 1, Len = 0.78f,
                Steps = new[] { new Step { At = 0.16f, Time = 0.42f, X = 26f } },
                Hits = new[]
                {
                    new Hit { Kind = RpHit.Cut, At = 0.15f, To = 0.35f, Reach = 130f, Dmg = 10f, Push = 4f, Up = 3f, Stop = 0.035f, Shake = 3.5f },
                    new Hit { Kind = RpHit.Cut, At = 0.36f, To = 0.6f, Reach = 134f, Dmg = 14f, Push = 16f, Up = 14f, Stun = 0.5f, Stop = 0.06f, Shake = 6f },
                },
                Body = "h .1 2 18 32,.18 8 24 32,.5 8 24 32,.62 14 17 27,.78 3 17 43|b .1 112 8,.18 70 3,.5 68 1,.62 62 -4,.78 128 38|g .1 .9,.18 1.1,.56 1.1,.78 .8|l .1 14 -12 30,.19 7 -7 53,.5 6 -7 54,.62 -6 -19 36,.78 17 -11 31|B .1 0 0,.19 20 80,.5 20 80,.62 -70 20,.78 0 10"
                     + "|y .1 34,.18 -60,.27 -230,.36 -400,.45 -560,.54 -680,.62 -724,.78 -720|w .1 34,.2 14,.5 12,.62 -6,.78 22|n .1 10,.2 -3,.5 -3,.62 14,.78 -2|c .1 10,.19 -3,.5 -3,.62 12,.78 2|u .14 0,.2 4,.48 4,.57 0|s .2 2,.5 2,.78 0|R .1 -9 9 0,.19 5 4 15,.5 5 5 15,.6 16 11 0,.7 8 9 2,.78 -11 7 0"
                     + "|L .1 9 -5 0,.19 1 -2 0,.5 1 -2 0,.6 -9 -7 0,.7 2 -6 2,.78 11 -5 0|e .12 0,.16 1,.55 1,.63 0" },
            new Move { Id = RpMove.Flourish, Name = "Flourish", Stance = 1, To = 1, Len = 1.2f,
                Steps = new[] { new Step { At = 0.58f, Time = 0.08f, X = 16f } },
                Hits = new[]
                {
                    Crescent(0), Crescent(1), Crescent(2), Crescent(3),
                    new Hit { Kind = RpHit.Wave, At = 0.655f, Reach = 300f, Half = 42f, Dmg = 26f, Push = 34f, Up = 20f, Stun = 0.5f, Stop = 0.06f, Shake = 7f },
                },
                Body = "h .06 10 16 36,.1 24 2 31,.145 16 -13 26,.205 24 0 30,.25 17 14 34,.31 24 2 31,.355 16 -13 27,.415 24 0 28,.46 16 15 31,.55 -2 16 48,.6 -2 16 49,.655 24 4 30,.71 18 -14 20,.84 6 24 30,1.04 6 25 31,1.2 3 17 43"
                     + "|b .06 78 28,.1 0 4,.145 -66 -8,.205 0 4,.25 66 18,.31 0 4,.355 -66 -6,.415 0 2,.46 66 10,.55 138 50,.6 140 50,.655 0 0,.71 -84 -14,.84 74 -12,1.04 78 -14,1.2 128 38|g .06 .86,.5 .92,.6 1,.65 1.15,.73 1.1,.86 .8,1.2 .8"
                     + "|l .06 10 -14 30,.1 -10 -15 30,.5 -12 -14 32,.58 18 -8 36,.67 -18 -13 32,.84 4 -6 27,1.04 5 -5 27,1.2 17 -11 31|B .1 190 0,.5 180 10,.58 0 10,.67 190 0,.84 60 -10,1.04 60 -10,1.2 0 10|y .06 16,.145 -14,.25 14,.355 -14,.46 16,.58 34,.66 0,.72 -24,.84 0,1.2 0"
                     + "|w .06 26,.145 -24,.25 24,.355 -24,.46 26,.58 38,.66 0,.72 -36,.84 6,1.04 6,1.2 22|n .1 12,.46 14,.58 -10,.66 30,.73 28,.86 30,1.04 34,1.2 -2|c .1 6,.46 7,.56 3,.66 12,.74 11,.86 5,1.04 7,1.2 2|u .55 0,.6 5,.655 0|s .145 -4,.25 4,.355 -4,.46 4,.58 6,.72 -6,.86 0"
                     + "|R .56 -10 7 0,.61 6 8 6,.66 20 6 0,.76 20 6 0,.9 -10 6 0|L .56 11 -5 0,.66 -14 -7 0,.78 -14 -7 0,.92 13 -4 0|e .06 0,.08 .9,.45 .9,.5 .2,.61 .2,.63 1,.7 1,.77 0" },

            // ---- The stance changes: a tap of Alt, each a move of its own ----
            new Move { Id = RpMove.Passata, Name = "Passata", To = 1, Len = 0.94f,
                Steps = new[] { new Step { At = 0.14f, Time = 0.2f, X = 118f, Lunge = true } },
                Hits = new[]
                {
                    new Hit { Kind = RpHit.Marks, At = 0.15f, To = 0.34f, Lands = 0.56f, Reach = 84f, Dmg = 24f, Push = 30f, Up = 12f, Stun = 0.3f, Stop = 0.05f, Shake = 8f },
                },
                Body = "h .11 8 14 20,.18 10 23 26,.34 10 23 26,.42 16 16 24,.5 17 13 25,.56 15 14 31,.64 5 18 44,.94 3 17 43|b .11 60 -6,.18 84 0,.34 84 -2,.42 64 -12,.5 40 -12,.56 58 20,.64 122 52,.94 128 38|g .11 .8,.17 1.1,.38 1.1,.5 .95,.94 .8|l .11 8 -12 26,.18 -4 -19 30,.34 -4 -19 30,.46 -12 -18 30,.56 -12 -18 32,.7 17 -11 32|B .18 250 0,.46 220 0,.56 220 0,.72 360 10"
                     + "|y .11 26,.15 0,.22 -150,.3 -320,.36 -380,.42 -370,.56 -360,.94 -360|w .11 18,.18 14,.36 0,.46 -20,.56 0,.7 24,.94 22|n .11 24,.16 30,.34 24,.42 20,.52 16,.64 -4,.94 -2|c .11 17,.16 11,.34 12,.42 17,.52 16,.64 3,.94 2|u .15 0,.24 4,.34 0"
                     + "|R .11 14 6 0,.17 10 7 4,.3 6 9 4,.37 18 8 0,.56 18 8 0,.7 -4 8 4,.82 -11 7 0|L .11 -14 -6 0,.2 -12 -7 5,.3 -4 -7 2,.37 -15 -8 0,.58 -15 -8 0,.76 9 -6 2,.84 11 -5 0|e .13 0,.155 1,.35 1,.43 0,.54 0,.57 .9,.62 .9,.68 0" },
            new Move { Id = RpMove.Riposte, Name = "Riposte", Stance = 1, Len = 1.16f, GlintFrom = 0.5f, GlintTo = 0.6f,
                Steps = new[] { new Step { At = 0.6f, Time = 0.06f, X = 50f, Lunge = true } },
                Hits = new[]
                {
                    new Hit { At = 0.645f, Reach = 176f, Half = 22f, Dmg = 30f, Push = 64f, Up = 12f, Stun = 0.3f, Through = true, Stop = 0.1f, Shake = 8f },
                },
                Body = "h .08 17 8 30,.14 20 5 29,.46 20 5 29,.54 -5 13 34,.59 -8 13 35,.63 27 2 32,.8 26 2 32,.98 20 4 29,1.16 15 6 27|b .07 30 50," + Ring(0.1f, 0.47f, 3f, 64f, 58f, 8f, 0.2f) + ",.54 2 0,.59 0 0,.63 0 -1,.85 0 -1,1.16 0 3|g .08 .8,.14 .78,.46 .78,.54 .95,.59 .95,.63 1.28,.82 1.28,1.02 .5"
                     + "|l .1 -16 -14 38,.46 -16 -14 40,.54 18 -6 35,.59 20 -5 35,.64 -25 -10 32,.82 -24 -10 32,1.02 -18 -13 43|B .1 200 40,.46 200 40,.54 360 0,.59 360 0,.64 540 0,.82 540 0,1.02 560 60|y .1 -6,.46 -6,.6 0|w .1 -30,.46 -32,.54 14,.59 18,.63 -62,.82 -60,1.02 -38"
                     + "|n .1 -4,.46 -2,.54 -6,.59 -8,.63 46,.68 43,.82 38,1.04 3|c .1 7,.46 8,.54 13,.59 16,.63 9,.67 15,.82 14,1.04 5|u .595 0,.62 5,.66 0|R .1 10 5 0,.5 9 5 0,.59 8 5 0,.62 20 4 6,.66 31 3 0,.86 31 3 0,1 18 4 4,1.12 12 4 0|L .1 -13 -6 0,.5 -15 -6 0,.6 -18 -6 0,.66 -26 -6 0,.86 -26 -6 0,1.02 -14 -5 3,1.12 -12 -5 0|e 0 0" },
        };

        public const int Count = (int)RpMove.Riposte;

        static RapierMotion()
        {
            foreach (var m in Moves)
                if (m != null)
                    m.Parse();
            foreach (var g in GuardPoses)
                g.Parse();
        }

        public static Move Of(RpMove id) => Of((int)id);
        public static Move Of(int id) => id > 0 && id < Moves.Length ? Moves[id] : null;

        /// A stance's guard, as a pose that stands still.
        public static PosedMove Guard(int stance) => GuardPoses[stance == 1 ? 1 : 0];

        /// The `step`th move (1 to 4) of a stance's chain.
        public static Move Of(int stance, int step) => Of((stance == 1 ? (int)RpMove.CrossingCut : (int)RpMove.Thrust) + step - 1);
    }
}
