using System;
using System.Globalization;
using System.Text;
using UnityEngine;

namespace Arena
{
    /// How the Twin Tessen's fans and the body holding them go through each move, on the times of Core/TwinTessenMotion.cs (Docs/TessenRework.md).
    ///   Right, Left: "time ahead right up round up roll open" one after another: the fan's hand in the figure's units, the way it points (round, up; degrees),
    ///     how far it's rolled about that, and how open it is. Left is null where it's the right's, mirrored.
    ///   Body: the figure, in KatanaMoves.cs's language. Lit: from when to when a fan leaves a wake, and how far past its rim it reaches.
    public static class TessenPoses
    {
        public const int Dance = 6, Channels = 7;
        public const float Back = 0.14f;  // s: a move's last pose back to the stance
        public static readonly float[] RestR = { 8f, 11.5f, 24.5f, 55f, 0f, 0f, 0.2f }, RestL = { 8f, -11.5f, 24.5f, -55f, 0f, 0f, 0.2f };

        public sealed class Move
        {
            public int Step;              // TessenMotion's, or Dance
            public float Dur, Next, First, LitFrom, LitTo, Reach, Big = 1.35f;  // First: its first pose; Big: how much its fans grow
            public string Body;
            public KeyTrack Right, Left;

            /// One channel of a fan's pose (`side` 1 the right, -1 the left), `t` s into it, out of `from`.
            public float Fan(int side, int c, float t, float from)
            {
                bool mirror = side < 0 && Left == null && (c == 1 || c == 3 || c == 5);
                var k = side < 0 && Left != null ? Left : Right;
                float to = k.At(c, Mathf.Max(t, First));
                to = mirror ? -to : to;
                if (t < First)
                    to = Mathf.Lerp(from, to, Soft(t / First));
                return Mathf.Lerp(to, (side > 0 ? RestR : RestL)[c], Soft((t - Dur) / Back));
            }
        }

        public static float Soft(float u)
        {
            u = Mathf.Clamp01(u);
            return u * u * (3f - 2f * u);
        }

        static Move New(int step, float first, float litFrom, float litTo, float reach, string right, string left, string body)
        {
            var s = TessenMotion.Of(step);
            return new Move { Step = step, Dur = s.Dur, Next = s.Next, First = first, LitFrom = litFrom, LitTo = litTo, Reach = reach, Right = new KeyTrack(right), Left = left == null ? null : new KeyTrack(left), Body = body };
        }

        /// The Paper Crane, by step (1 to 5).
        public static readonly Move[] Moves =
        {
            null,
            // Great Unfurl: in on a turn, and the giant fan led open across them
            New(1, 0.07f, 0.06f, 0.34f, 20f,
                ".07 -8 22 24 130 -6 0 .3,.16 10 25 32 70 4 10 1.1,.27 23 10 36 10 14 0 1.25,.4 24 4 36 -14 12 0 1.25,.56 21 2 38 -30 24 0 1.1,.74 9 12 26 55 0 0 .25",
                ".07 8 -18 26 -20 0 0 .3,.16 -4 -26 32 -90 6 -10 1.1,.27 -15 -21 42 -142 26 0 1.2,.4 -16 -20 44 -146 32 0 1.2,.56 -12 -22 38 -130 20 0 1,.74 9 -12 26 -55 0 0 .25",
                "y 0 0,.07 -30,.26 360|c 0 4,.07 12,.17 1,.28 11,.44 12,.74 1|n 0 8,.07 20,.17 2,.28 16,.44 14,.74 3|w 0 0,.07 20,.28 -14,.44 -18,.74 0|s 0 0|u .07 0,.17 16,.27 0"
                + "|R 0 -4 4 0,.07 -8 7 0,.17 -2 4 9,.28 14 7 0,.5 14 7 0,.74 0 1.5 0|L 0 5 -4 4,.07 7 -6 0,.17 2 -4 12,.28 -16 -7 0,.5 -16 -7 0,.74 5 -4 10.5"),
            // Silk Whirl: up and round three times, a silk off each fan
            New(2, 0.08f, 0.1f, 0.76f, 12f,
                ".08 -4 -12 24 -60 -10 0 .6,.2 2 27 33 90 8 0 1.15,.66 2 27 33 90 8 0 1.15,.76 20 18 26 40 -8 0 1.2,.96 9 12 26 55 0 0 .25",
                ".08 -4 12 24 60 -10 0 .6,.2 2 -27 33 -90 8 0 1.15,.66 2 -27 33 -90 8 0 1.15,.76 20 -18 26 -40 -8 0 1.2,.96 9 -12 26 -55 0 0 .25",
                "y 0 0,.08 -50,.2 120,.66 980,.78 1080|c 0 4,.08 14,.2 0,.62 0,.76 14,.84 11,.96 0|n 0 6,.08 22,.2 -4,.6 -6,.76 22,.96 3|r .1 0,.26 12,.44 -12,.62 8,.74 0|w 0 0|s 0 0|u .08 0,.24 40,.44 52,.62 36,.74 0"
                + "|R 0 -4 4 0,.08 -6 8 0,.24 -3 1 0,.62 -3 1 0,.76 -12 10 0,.96 0 1.5 0|L 0 5 -4 4,.08 6 -8 0,.24 4 -2 9,.62 4 -2 9,.76 12 -10 0,.96 5 -4 10.5"),
            // Lotus: over in a somersault, both fans into the floor
            New(3, 0.1f, 0.3f, 0.5f, 20f,
                ".1 -8 18 22 130 -30 0 .8,.24 4 20 46 60 60 0 1.1,.38 12 16 50 30 60 0 1.1,.46 22 9 9 16 -40 0 1.2,.68 22 10 10 20 -36 0 1.2,.84 10 22 46 70 40 0 1.2,1.14 9 12 26 55 0 0 .25", null,
                "c 0 3,.1 13,.2 0,.4 0,.47 16,.68 15,.84 1,1.14 0|n 0 8,.1 28,.22 20,.4 30,.47 42,.68 38,.84 -8,1.14 3|p .1 0,.16 20,.4 350,.44 360,1.14 360|w 0 0|s 0 0|u .1 0,.26 54,.34 52,.46 0"
                + "|R 0 -4 4 0,.1 -7 7 0,.24 0 3 9,.38 -4 5 6,.47 -13 9 0,.7 -13 9 0,.86 -6 6 0,1.14 0 1.5 0|L 0 5 -4 4,.1 7 -7 0,.24 3 -3 11,.38 4 -5 8,.47 12 -9 0,.7 12 -9 0,.86 6 -5 0,1.14 5 -4 10.5"),
            // Thousand Cranes: folded out of the fans, and sent down one after another
            New(4, 0.08f, 0.1f, 0.9f, 10f,
                ".08 10 -8 24 -60 -10 0 .2,.2 4 25 44 80 40 0 1.2,.34 -4 24 52 100 62 0 1.2,.5 22 10 36 8 14 0 1.2,.62 10 22 46 50 40 0 1.1,.74 23 6 34 0 6 0 1.2,.92 20 12 32 20 4 0 1,1.16 9 12 26 55 0 0 .25",
                ".08 10 8 24 60 -10 0 .2,.2 4 -25 44 -80 40 0 1.2,.34 -4 -24 52 -100 62 0 1.2,.5 10 -22 46 -50 40 0 1.1,.62 23 -8 36 -6 10 0 1.2,.74 10 -22 44 -50 36 0 1.1,.86 23 -8 34 -4 6 0 1.2,1.16 9 -12 26 -55 0 0 .25",
                "y 0 0,.08 -30,.34 360|c 0 3,.08 11,.2 0,.34 -2,.5 6,.74 7,1.16 0|n 0 6,.08 22,.2 -6,.34 -14,.5 12,.74 15,1.16 3|w 0 0,.34 0,.5 -24,.62 24,.74 -24,.86 20,1.16 0|s 0 0|u .08 0,.2 14,.32 16,.42 0"
                + "|R 0 -4 4 0,.08 -6 7 0,.2 -2 3 3,.42 -11 7 0,.92 -11 7 0,1.16 0 1.5 0|L 0 5 -4 4,.08 6 -7 0,.2 4 -4 10,.42 11 -7 0,.92 11 -7 0,1.16 5 -4 10.5"),
            // Great Crane: up, the fans its wings, and one beat of them
            New(5, 0.12f, 0.14f, 0.84f, 22f,
                ".12 8 -12 20 -70 -20 0 .3,.28 2 26 34 88 -10 0 1.2,.48 -3 25 54 96 52 0 1.25,.58 -3 25 54 96 54 0 1.25,.68 6 26 16 84 -34 0 1.25,.8 24 8 32 8 2 0 1.25,1.24 24 9 33 10 6 0 1.2,1.44 14 7 30 12 10 60 .08,1.72 9 12 26 55 0 0 .25", null,
                "c 0 3,.12 15,.26 0,.56 -2,.68 2,.8 13,1.24 11,1.72 0|n 0 6,.12 32,.28 -10,.56 -16,.68 14,.8 34,1.24 26,1.72 3|w 0 0|s 0 0|u .12 0,.34 62,.5 74,.6 72,.68 50,.8 0"
                + "|R 0 -4 4 0,.12 -7 7 0,.3 -6 3 -3,.58 -10 3 2,.8 -17 8 0,1.3 -17 8 0,1.72 0 1.5 0|L 0 5 -4 4,.12 7 -7 0,.3 5 -3 8,.58 2 -4 12,.8 13 -9 0,1.3 13 -9 0,1.72 5 -4 10.5"),
        };

        static TessenPoses() { Moves[5].Big = 1.5f; }

        /// The Swallow Dance past `n` of them along `route`: wings out on each dash and one cut across at its end, home, and both fans shut.
        public static Move DanceOf(V2[] route, int n, float aim)
        {
            StringBuilder fan = new StringBuilder(), turn = new StringBuilder("y 0 0");
            float round = 0f, shut = TessenMotion.DanceShut(n), dur = TessenMotion.DanceDur(n);
            for (int i = 0; i <= n; i++)
            {
                float a = TessenMotion.DanceFrom + TessenMotion.DanceEach * i, b = a + TessenMotion.DanceDash, to = ((route[i == n ? 0 : i + 1] - route[i]).Angle - aim) * Mathf.Rad2Deg;
                while (to < round - 40f)
                    to += 360f;
                while (to > round + 320f)
                    to -= 360f;
                round = to;
                Key(turn, a - 0.01f, to);
                Key(turn, b + 0.01f, to);
                Key(fan, a + 0.02f, -12f, 22f, 34f, 130f, 8f, 20f, 1.1f);
                Key(fan, b - 0.02f, -6f, 25f, 32f, 100f, 4f, 20f, 1.1f);
                Key(fan, b + 0.03f, 21f, 4f, 27f, -25f, -4f, 20f, 1.1f);
            }
            Key(turn, shut - 0.06f, Mathf.Ceil(round / 360f) * 360f);
            Key(fan, shut - 0.07f, 2f, 20f, 46f, 60f, 50f, 0f, 1.1f);
            Key(fan, shut, 14f, 7f, 30f, 12f, 10f, 60f, 0.08f);
            Key(fan, shut + 0.14f, 14f, 7f, 29f, 12f, 8f, 60f, 0.08f);
            Key(fan, dur, 9f, 11f, 25f, 55f, 0f, 0f, 0.2f);
            string s0 = S(shut - 0.26f), s1 = S(shut - 0.12f), s2 = S(shut - 0.06f), s3 = S(shut + 0.01f), s4 = S(shut + 0.14f), s5 = S(dur), s6 = S(shut - 0.16f), s7 = S(shut - 0.24f), s8 = S(shut - 0.14f);
            string body = turn + "|c 0 3,.08 8,.15 4," + s0 + " 4," + s1 + " 2," + s2 + " -1," + s3 + " 7," + s4 + " 6," + s5 + " 0|n 0 10,.08 34," + s0 + " 34," + s1 + " 10," + s2 + " -6," + s3 + " 14," + s4 + " 10," + s5 + " 3|w 0 0|s 0 0|u .06 0,.12 6," + s0 + " 6," + s6 + " 0"
                + "|R 0 -4 4 0,.08 -10 5 0,.14 -18 3 5," + s7 + " -18 3 5," + s8 + " -6 7 0," + s4 + " -6 7 0," + s5 + " 0 1.5 0|L 0 6 -4 2,.08 9 -5 3,.14 8 -4 8," + s7 + " 8 -4 8," + s8 + " 9 -6 0," + s4 + " 9 -6 0," + s5 + " 5 -4 10.5";
            return new Move { Step = Dance, Dur = dur, Next = TessenMotion.DanceNext(n), First = TessenMotion.DanceFrom + 0.02f, LitFrom = 0.06f, LitTo = shut - 0.12f, Reach = 22f, Big = 1f, Right = new KeyTrack(fan.ToString()), Body = body };
        }

        static string S(float v) => v.ToString("0.###", CultureInfo.InvariantCulture);

        static void Key(StringBuilder to, params float[] v)
        {
            if (to.Length > 0)
                to.Append(',');
            for (int i = 0; i < v.Length; i++)
                to.Append(i > 0 ? " " : "").Append(S(v[i]));
        }
    }
}
