using System;

namespace Arena
{
    /// The Fuma Shuriken's moves (FumaShuriken.cs); the numbers go in Player.FumaMove.
    public enum FumaMove : byte { None, Windmill, Ripsaw, Split, Buzzsaw, Lash, Backlash, Wheel, Cyclone, ReelIn, FlingOff }

    /// The Fuma Shuriken's moves as poses in time (Docs/FumaRework.md): one line for the body, which the figure plays (Game/Views/Models/NinjaMoves.cs: its
    /// letters), and one for the star, which every screen draws and the host cuts with, so the star is where the hit says it is.
    /// The star's letters:
    ///   h where it flies (px from you: along the aim, to its right, up), y c the circle round that (degrees from the aim, px), e in the hand (1) or not,
    ///   n w its disc tipped (forward, to its right), p turns a second, g come apart into two halves (1), the other one flying the mirrored way, u its size.
    /// Times are s of the move at the base fire rate, lengths px at the base reach. An Orbit move begins and ends with the star right behind you (180).
    public static class FumaMotion
    {
        /// The star cuts everyone it passes between From and To, once: Reach px round it (to their edge), knocked Push px, thrown Up px, stunned Stun s.
        /// Wire: so does the wire it is on.
        public class Pass { public float From, To, Reach = 28f, Dmg, Push, Up, Stun; public bool Wire; }

        /// A blow all round the star, At s in, out to Reach.
        public class Blow { public float At, Reach, Dmg, Push, Up, Stun; }

        public class Move : PosedMove
        {
            public FumaMove Id;
            public string Name, Path;
            public int Stance, To;            // the stance it belongs to (0 Throw, 1 Orbit), and the one it ends in
            public float Len;                 // s until the next may take over
            public float Leave, Turn, Home;   // it leaves the hand for a spot on the ground, turns back, and is home (0: it goes with you all the way)
            public Pass[] Passes = new Pass[0];
            public Blow[] Blows = new Blow[0];
            public Sfx Sound;
            public readonly PosedMove Star = new PosedMove();
        }

        // Buzzsaw Drop's grind: it drags everyone within GrindReach in, and cuts them every GrindEvery s.
        public const float GrindFrom = 0.46f, GrindTo = 0.84f, GrindEvery = 0.085f, GrindReach = 116f, GrindDmg = 10f;
        // Reel In's haul and Fling Off's blast.
        public const float HaulStun = 0.5f, HaulUp = 16f, BlastUp = 30f, BlastStun = 0.4f;
        public const float HaulAt = 0.5f, HaulTime = 0.26f, HaulDmg = 26f, HaulReach = 330f, HaulHalf = 110f, BlastAt = 0.45f, BlastReach = 150f, BlastDmg = 30f;

        static readonly Move[] Moves =
        {
            null,
            // ---- Throw: it leaves the hand, and cuts on the way out and on the way back ----
            new Move { Id = FumaMove.Windmill, Name = "Windmill Throw", Len = 0.62f, Leave = 0.16f, Turn = 0.36f, Home = 0.55f, Sound = Sfx.FumaThrow,
                Passes = new[] { new Pass { From = 0.16f, To = 0.365f, Reach = 30f, Dmg = 34f, Push = 12f }, new Pass { From = 0.365f, To = 0.56f, Reach = 30f, Dmg = 34f, Push = 10f } },
                Body = "h .07 -17 20 24,.12 -6 25 26,.17 26 7 28,.25 14 -16 33,.42 15 0 35,.55 27 7 31,.62 -6 22 27|b .07 130 -5,.17 0 0,.25 -70 15,.5 10 10,.62 130 10|l .07 20 -4 27,.17 -8 -20 26,.3 -12 -17 24,.5 10 -12 28,.62 18 -5 26"
                    + "|y .06 24,.17 -14,.28 -24,.5 0|c .07 11,.17 11,.3 8,.5 5,.62 8|n .07 20,.17 34,.3 22,.5 4,.62 13|w .07 52,.17 -36,.3 -30,.5 -6,.62 44|s .07 10,.17 -10,.5 0|R .07 -12 12 0,.17 -15 11 0,.5 -14 9 0|L .07 9 -11 4,.16 16 -11 0,.5 15 -9 0,.62 12 -6 0",
                Path = "h .15 22 14 29,.17 34 15 29,.265 190 42 27,.36 304 2 25,.46 190 -42 27,.56 34 6 31|e .15 1,.18 0,.54 0,.57 1|w .12 8,.5 0,.62 60|n .16 -6,.36 0|p .12 4,.55 4,.62 0.8" },
            new Move { Id = FumaMove.Ripsaw, Name = "Floor Ripsaw", Len = 0.66f, Leave = 0.17f, Turn = 0.4f, Home = 0.59f, Sound = Sfx.FumaThrow,
                Passes = new[] { new Pass { From = 0.18f, To = 0.41f, Reach = 30f, Dmg = 36f, Push = 20f, Up = 40f, Stun = 0.3f }, new Pass { From = 0.41f, To = 0.59f, Reach = 30f, Dmg = 36f, Push = 8f } },
                Body = "h .07 -9 13 45,.13 2 9 47,.18 25 6 19,.28 20 -8 15,.46 20 6 24,.59 25 9 25,.66 -6 21 25|b .07 120 50,.18 0 -20,.46 0 10,.66 140 10|l .07 21 -6 32,.18 -9 -18 24,.46 6 -14 27,.66 19 -5 26"
                    + "|y .07 0|c .07 3,.13 1,.18 13,.34 12,.5 7,.66 7|n .07 -12,.13 -16,.18 46,.34 38,.5 16,.66 12|w .07 34,.18 -24,.34 -20,.5 4,.66 44|s .1 0|R .07 -11 8 0,.18 -17 9 0,.5 -15 9 0|L .07 9 -7 7,.12 12 -7 7,.18 19 -8 0,.45 18 -8 0,.66 12 -6 0",
                Path = "h .16 26 6 40,.19 42 4 27,.3 190 2 27,.4 312 0 27,.48 232 0 27,.6 32 9 27|e .15 1,.18 0,.585 0,.61 1|w .12 88,.6 88,.66 66|n .1 0|p .14 5,.6 5,.66 0.8" },
            new Move { Id = FumaMove.Split, Name = "Split Stars", Len = 0.68f, Leave = 0.14f, Turn = 0.38f, Home = 0.585f, Sound = Sfx.FumaThrow,
                Passes = new[] { new Pass { From = 0.15f, To = 0.385f, Dmg = 34f, Push = 10f }, new Pass { From = 0.385f, To = 0.59f, Dmg = 34f, Push = 12f } },
                Body = "h .08 6 -13 30,.13 8 -12 30,.18 20 21 30,.27 4 27 30,.46 12 17 33,.58 23 12 31,.68 -6 22 26|b .08 -60 0,.18 50 0,.46 20 0,.68 140 10|l .08 8 13 30,.13 9 12 30,.18 20 -21 30,.27 4 -27 30,.46 12 -17 33,.58 23 -12 31,.68 18 -5 26"
                    + "|y .06 0|c .08 11,.18 6,.3 5,.5 4,.68 7|n .08 26,.13 28,.18 6,.27 -6,.5 2,.68 12|w .08 0,.5 0,.68 44|s .08 0|u .12 0,.2 5,.28 0|R .08 -12 10 0,.5 -13 10 0|L .08 9 -9 0,.18 13 -9 0,.5 13 -9 0,.68 12 -6 0",
                Path = "h .12 12 3 31,.17 26 17 30,.27 160 64 28,.38 296 0 26,.48 160 -58 28,.58 28 -9 31|e .11 1,.15 0,.585 0,.62 1|g .1 0,.12 1,.59 1,.62 0|w .1 0,.58 0,.68 60|p .1 4,.58 4,.68 0.8" },
            new Move { Id = FumaMove.Buzzsaw, Name = "Buzzsaw Drop", Len = 1.16f, Leave = 0.33f, Turn = 0.9f, Home = 1.05f, Sound = Sfx.FumaCyclone,
                Blows = new[] { new Blow { At = 0.4f, Reach = 96f, Dmg = 10f, Push = 8f, Up = 14f, Stun = 0.4f }, new Blow { At = 0.88f, Reach = 112f, Dmg = 70f, Push = 54f, Up = 30f, Stun = 0.5f } },
                Body = "h .1 -10 17 32,.2 -12 9 50,.27 -10 5 55,.34 25 3 27,.44 20 8 22,.6 21 9 30,.8 24 8 32,.9 -9 19 34,1.0 14 12 38,1.06 24 9 34,1.16 -8 22 26|b .1 130 20,.24 180 60,.34 0 -40,.6 0 20,.9 120 20,1.06 10 10,1.16 140 10"
                    + "|l .1 17 -7 29,.2 4 -12 48,.27 1 -9 52,.34 -6 -19 26,.44 -11 -18 22,.6 9 -8 33,.8 10 -7 33,.9 20 -8 28,1.16 19 -5 26|g .5 0,.56 1,.84 1,.9 0|y .1 0|c .1 13,.2 0,.3 -2,.4 4,.46 14,.58 9,.8 9,.9 11,1.06 5,1.16 7"
                    + "|n .1 22,.2 -12,.27 -24,.34 48,.46 34,.6 14,.8 16,.9 -12,1.06 2,1.16 12|w .1 36,.27 12,.34 -14,.46 0,.6 10,.8 6,.9 44,1.06 10,1.16 44|s .1 0|u .12 0,.24 30,.3 33,.36 22,.45 0|R .12 -12 11 0,.24 -13 9 10,.34 -15 9 8,.45 -15 12 0,1.16 -14 8 0|L .12 11 -9 0,.24 7 -7 15,.34 14 -8 8,.45 15 -10 0,1.16 12 -6 0",
                Path = "h .31 24 4 62,.33 44 2 64,.4 190 0 15,.86 190 0 15,.93 150 -8 52,1.06 32 9 34|e .31 1,.34 0,1.05 0,1.08 1|w .2 0,.86 0,1.06 10,1.16 62|n .28 20,.34 34,.4 0,.86 0,.93 -20,1.06 0|p .26 4,.4 6,.86 6,1.06 4,1.16 0.8|u .36 1,.44 1.2,.86 1.25,1.0 1" },

            // ---- Orbit: on a wire round you; what the wire crosses is cut too ----
            new Move { Id = FumaMove.Lash, Name = "Lash", Stance = 1, To = 1, Len = 0.46f, Sound = Sfx.FumaLash,
                Passes = new[] { new Pass { From = 0.06f, To = 0.42f, Dmg = 40f, Push = 16f, Wire = true } },
                Body = "h .09 4 -18 30,.17 20 -14 28,.25 26 9 28,.33 8 23 31,.46 13 13 36|b .09 -100 0,.25 10 0,.33 90 10,.46 20 60|l .1 14 -10 30,.25 -6 -18 28,.46 9 -7 32|g .06 0,.36 0,.46 1|y .08 0|c .09 9,.25 10,.46 7|n .09 14,.25 28,.46 5|w .09 -38,.17 -26,.27 36,.34 40,.46 8|s .25 0|R .1 -13 10 0|L .1 9 -8 3,.2 15 -8 0,.46 11 -7 0",
                Path = "y .0 180,.09 262,.17 318,.28 408,.46 540|c .05 84,.1 120,.17 196,.25 206,.33 138,.46 80|h .24 0 0 27,.46 0 0 30|w .1 -8,.25 0,.46 0|p .1 5,.46 4" },
            new Move { Id = FumaMove.Backlash, Name = "Backlash", Stance = 1, To = 1, Len = 0.48f, Sound = Sfx.FumaLash,
                Passes = new[] { new Pass { From = 0.07f, To = 0.44f, Dmg = 40f, Push = 20f, Stun = 0.25f, Wire = true } },
                Body = "h .1 -4 24 30,.18 18 18 28,.27 25 -8 26,.35 8 -17 30,.48 13 13 36|b .1 120 0,.27 -20 0,.35 -90 10,.48 20 60|l .1 20 -6 28,.27 -8 -17 24,.48 9 -7 32|g .06 0,.38 0,.48 1|y .08 0|c .1 11,.27 12,.48 7|n .1 18,.27 36,.48 5|w .1 48,.18 36,.29 -36,.36 -38,.48 8|s .27 0|R .1 -14 11 0|L .1 10 -8 4,.22 18 -9 0,.48 11 -7 0",
                Path = "y .0 180,.1 92,.18 40,.3 -52,.48 -180|c .05 84,.1 124,.18 206,.27 216,.35 142,.48 80|h .24 0 0 22,.48 0 0 30|w .1 8,.27 0|p .1 5,.48 4" },
            new Move { Id = FumaMove.Wheel, Name = "Falling Wheel", Stance = 1, To = 1, Len = 0.62f, Sound = Sfx.FumaThrow,
                Blows = new[] { new Blow { At = 0.28f, Reach = 78f, Dmg = 70f, Push = 26f, Up = 44f, Stun = 0.6f } },
                Body = "h .09 -12 14 30,.16 -8 9 50,.22 8 5 54,.28 26 3 20,.4 24 4 18,.5 12 10 30,.62 13 13 36|b .16 180 60,.22 0 80,.28 0 -40,.5 20 40,.62 20 60|l .09 -6 -14 30,.16 -4 -9 50,.22 6 -5 54,.28 20 -4 19,.4 20 -4 18,.62 9 -7 32|g .06 0,.5 0,.62 1|y .08 0|c .09 11,.18 -1,.28 14,.4 13,.62 7"
                    + "|n .09 10,.18 -22,.28 54,.4 44,.62 5|w .1 0,.5 0,.62 8|s .1 0|u .1 0,.18 9,.27 0|R .1 -12 10 0,.28 -14 10 0|L .1 9 -8 0,.18 8 -7 9,.28 17 -8 0,.45 16 -8 0,.62 11 -7 0",
                Path = "h .07 6 0 20,.13 34 0 78,.2 100 0 116,.245 162 0 92,.28 206 0 27,.34 222 0 27,.44 120 30 27,.53 30 22 28,.62 0 0 30|y .1 180,.62 180|c .1 80,.62 80|w .08 88,.44 88,.58 0|n .1 0|p .1 5,.62 4|u .2 1.2,.34 1.2,.5 1" },
            new Move { Id = FumaMove.Cyclone, Name = "Cyclone", Stance = 1, To = 1, Len = 1.12f, Sound = Sfx.FumaCyclone,
                Passes = new[] { new Pass { From = 0.14f, To = 0.4f, Dmg = 33f, Push = 5f, Wire = true }, new Pass { From = 0.4f, To = 0.63f, Dmg = 33f, Push = 5f, Wire = true }, new Pass { From = 0.63f, To = 0.92f, Dmg = 34f, Push = 46f, Up = 26f, Stun = 0.8f, Wire = true } },  // (a lap each)
                Body = "h .1 -8 -6 24,.2 20 16 34,.84 22 17 36,.96 10 18 44,1.12 13 13 36|b .1 90 0,.2 40 0,.96 40 40,1.12 20 60|l .1 10 9 24,.2 -12 -22 34,.84 -14 -23 36,.96 10 -14 40,1.12 9 -7 32|g .06 0,1.0 0,1.12 1|y .1 -50,.3 200,.5 560,.7 900,.86 1120,.96 1092,1.06 1080"
                    + "|c .1 14,.24 4,.6 2,.86 6,.96 12,1.12 7|n .1 26,.24 4,.6 -6,.86 4,.96 12,1.12 5|w .1 0,.9 0,1.12 8|s .1 0,.3 -10,.84 -10,.96 0|u .1 0,.28 9,.5 15,.72 11,.88 0|R .1 -9 9 0,.28 -4 8 5,.72 -4 8 5,.88 -14 12 0,1.12 -12 9 0|L .1 9 -9 0,.28 9 -4 13,.72 9 -4 13,.88 14 -10 0,1.12 11 -7 0",
                Path = "y .0 180,.14 238,.3 440,.52 790,.7 1060,.88 1290,1.12 1620|c .1 64,.24 92,.5 108,.7 160,.84 180,.96 146,1.12 80|h .3 0 0 24,.62 22 0 28,.84 38 0 30,1.12 0 0 30|w .3 0|n .3 0|p .1 5,1.12 4|u .2 1,.6 1.25,.9 1.25,1.1 1" },

            // ---- The changes: each does its own move and leaves everyone where the next stance wants them ----
            new Move { Id = FumaMove.ReelIn, Name = "Reel In", To = 1, Len = 0.92f, Leave = 0.2f, Turn = 0.44f, Home = 0.66f, Sound = Sfx.FumaThrow,
                Passes = new[] { new Pass { From = 0.2f, To = 0.47f, Reach = 30f, Dmg = 14f } },
                Body = "h .09 -16 21 25,.14 -4 25 26,.2 26 4 28,.28 12 -17 32,.42 24 2 33,.49 24 4 32,.58 -11 14 29,.7 -8 16 30,.84 10 14 36,.92 13 13 36|b .09 130 -5,.2 0 0,.28 -70 10,.49 10 20,.58 130 30,.92 20 60|l .09 20 -4 27,.2 -8 -20 26,.38 17 -6 32,.49 21 -2 32,.58 -5 -2 28,.7 -3 -4 29,.92 9 -7 32"
                    + "|y .07 20,.2 -16,.36 0,.58 0|c .09 11,.2 10,.38 3,.49 3,.58 14,.7 12,.92 7|n .09 20,.2 32,.38 6,.49 16,.58 -22,.7 -14,.92 5|w .09 50,.2 -36,.38 0,.49 -6,.58 34,.7 26,.92 8|s .2 -6,.4 0|g .78 0,.9 1|R .09 -12 11 0,.2 -15 10 0,.58 -18 11 0,.76 -16 10 0,.92 -12 9 0|L .1 9 -10 4,.19 16 -10 0,.5 14 -9 0,.58 13 -9 0,.92 11 -7 0",
                Path = "h .19 24 6 29,.21 40 -10 29,.31 190 -80 28,.4 318 -40 26,.47 318 44 26,.56 210 78 27,.68 62 66 29,.76 30 42 30,.92 0 0 30|y .05 180|c .68 0,.76 30,.92 80|e .18 1,.21 0|w .14 0,.3 -8,.5 8,.7 0|n .2 0|p .15 5,.92 4" },
            new Move { Id = FumaMove.FlingOff, Name = "Fling Off", Stance = 1, Len = 1f, Leave = 0.465f, Turn = 0.68f, Home = 0.89f, Sound = Sfx.FumaCyclone,
                Passes = new[] { new Pass { From = 0.08f, To = 0.42f, Dmg = 10f, Push = 3f, Wire = true }, new Pass { From = 0.47f, To = 0.68f, Reach = 32f, Dmg = 12f, Push = 20f, Up = 10f, Stun = 0.2f }, new Pass { From = 0.68f, To = 0.89f, Dmg = 8f, Push = 6f } },
                Body = "h .1 2 12 27,.3 -2 12 28,.4 -12 16 34,.46 -14 18 36,.58 -6 20 32,.76 16 6 36,.9 26 7 31,1.0 -10 21 26|b .1 60 30,.46 140 30,.76 10 20,1 145 10|l .1 2 -12 27,.3 -2 -12 28,.4 4 -18 36,.46 2 -20 38,.58 12 -14 30,.76 10 -12 30,1 19 -5 26|g .06 0|y .1 60,.3 -240,.4 -345,.46 -372,.6 -366,.74 -360"
                    + "|c .1 13,.3 4,.4 1,.46 3,.58 10,.76 5,1 8|n .1 18,.3 0,.4 -12,.46 -26,.58 10,.76 4,1 12|w .1 0,.4 -10,.46 24,.6 20,.76 0,1 44|s .1 0|u .1 0,.26 9,.4 13,.47 10,.56 0|R .1 -8 9 0,.26 -2 7 5,.38 8 6 14,.44 29 2 24,.5 27 2 20,.58 12 8 0,.74 -4 9 4,.82 -14 9 0|L .1 8 -9 0,.26 4 -5 6,.44 -4 -4 2,.56 -8 -8 0,.76 4 -8 0,.86 13 -8 0,1 12 -6 0",
                Path = "y .0 180,.1 260,.44 720,1.0 720|c .1 66,.38 62,.44 62,.47 62,.66 0|h .2 0 0 27,.44 -6 0 30,.465 6 0 30,.57 200 0 28,.68 330 0 27,.78 210 -22 28,.9 34 8 31|e .89 0,.92 1|w .44 0,.9 0,1 62|n .1 0|p .2 6,.9 5,1 0.8|u .44 1.1,.6 1.25,.85 1" },
        };

        public const int Count = (int)FumaMove.FlingOff;

        static FumaMotion()
        {
            foreach (var m in Moves)
                if (m != null)
                {
                    m.Parse();
                    m.Star.Body = m.Path;
                    m.Star.Parse();
                }
        }

        public static Move Of(FumaMove id) => Of((int)id);
        public static Move Of(int id) => id > 0 && id < Moves.Length ? Moves[id] : null;

        /// Where the star is `t` s into a move, px from you along the aim (X) and to its right (Y), `far` times as far out as the base; `z` its height.
        /// `turn`, `wide`: that much further round (radians) and out on its circle (it comes into the move from wherever it was).
        public static V2 StarAt(Move m, float t, float far, float turn, float wide, out float z)
        {
            float a = m.Star.At('y', 0, t, 180f) * (MathX.Pi / 180f) + turn, r = m.Star.At('c', 0, t, 0f) * far + wide;
            z = m.Star.At('h', 2, t, 27f);
            return new V2(m.Star.At('h', 0, t, 0f) * far + r * (float)Math.Cos(a), m.Star.At('h', 1, t, 0f) * far + r * (float)Math.Sin(a));
        }

        /// Which way a move takes the star round you: 1, -1, or 0 (it doesn't).
        public static int Way(Move m) => m.Stance == 0 ? 0 : Math.Sign(m.Star.At('y', 0, 0.1f, 180f) - m.Star.At('y', 0, 0f, 180f));

        /// The stance's chain, a step from 1 to 4.
        public static FumaMove Step(int stance, int step) => (FumaMove)((stance == 1 ? (int)FumaMove.Lash : (int)FumaMove.Windmill) + step - 1);

        /// How far it is through [from, to] (0 to 1), easing at both ends.
        public static float Ease(float t, float from, float to) { float k = MathX.Clamp01((t - from) / (to - from)); return k * k * (3f - 2f * k); }

        // Where Reel In leaves those it caught (px along the aim, to its right), and where Fling Off lands those round you: the crowd each stance wants.
        public static readonly V2[] Ring = { new V2(84f, -8f), new V2(64f, 58f), new V2(58f, -64f), new V2(112f, 34f), new V2(-10f, 90f), new V2(-14f, -88f) };
        public static readonly V2[] Crowd = { new V2(118f, -34f), new V2(128f, 32f), new V2(168f, -4f), new V2(212f, -42f), new V2(214f, 40f), new V2(262f, 2f) };
    }
}
