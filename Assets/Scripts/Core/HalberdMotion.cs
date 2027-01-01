using System;
using System.Collections.Generic;
using System.Globalization;

namespace Arena
{
    /// The Halberd's moves (Halberd.cs); the numbers go in the step's effect and Player.HbMove.
    public enum HbMove : byte { None, Sweep, ReturnSweep, LowReap, ReapingWheel, Thrust, SecondThrust, ButtStroke, GroundRend, Hook, Whirl }

    /// The Halberd's moves as poses in time (Docs/HalberdRework.md): one line a move, which the figure plays (Game/Views/Models/KnightClips.cs: its letters)
    /// and the host times the hits from, so the blade is where the hit says it is. A line has no poses at 0: a move goes on from wherever the last one left off.
    ///   y the body turned, b the pole (round from the body, up), g how much of it is behind the hands, h the hands, E the head rolled about the pole.
    /// Times are s of the move at the base fire rate, lengths px at the base reach (BaseReach), bearings off the aim, clockwise from above.
    public static class HalberdMotion
    {
        public const float BaseReach = 200f, Pole = 194f;
        const float D2R = MathX.Pi / 180f;

        /// Everyone the edge crosses between From and To. Push px, Up how high it throws them (px), Stun s, Dmg against the weapon's 30.
        public class Cut { public float From, To, Reach, Push, Up, Stun, Dmg; }

        /// A strike along the aim: a box Half px either side, out to Reach.
        public class Line { public float At, Reach, Half, Push, Up, Stun, Dmg; }

        public class Move
        {
            public HbMove Id;
            public string Name, Body;
            public int Stance, To;            // the stance it belongs to (0 Reaper, 1 Pike), and the one it ends in
            public float Len;                 // s until the next may take over
            public Cut[] Cuts = new Cut[0];
            public Line Strike;
            public float StepAt, StepTime, StepIn;  // the step in: when, how long, how far (your own game, standing still)
            public Sfx Sound;
            public readonly Dictionary<char, List<float[]>> Keys = new Dictionary<char, List<float[]>>();

            /// Channel `c`'s value `k` at `t` (through its poses without swinging past any of them: as KtClip plays them).
            public float At(char c, int k, float t, float rest)
            {
                List<float[]> keys;
                if (!Keys.TryGetValue(c, out keys))
                    return rest;
                int n = keys.Count, i = 0;
                if (t <= keys[0][0]) return V(keys[0], k);
                if (t >= keys[n - 1][0]) return V(keys[n - 1], k);
                while (t >= keys[i + 1][0])
                    i++;
                float h = keys[i + 1][0] - keys[i][0], u = (t - keys[i][0]) / h, d = Rate(keys, i, k);
                float a = i > 0 ? Slope(Rate(keys, i - 1, k), d) : 0f, b = i + 2 < n ? Slope(d, Rate(keys, i + 1, k)) : 0f, u2 = u * u, u3 = u2 * u;
                return (2f * u3 - 3f * u2 + 1f) * V(keys[i], k) + (u3 - 2f * u2 + u) * h * a + (3f * u2 - 2f * u3) * V(keys[i + 1], k) + (u3 - u2) * h * b;
            }

            static float V(float[] key, int k) => k + 1 < key.Length ? key[k + 1] : 0f;
            static float Rate(List<float[]> keys, int i, int k) => (V(keys[i + 1], k) - V(keys[i], k)) / (keys[i + 1][0] - keys[i][0]);
            static float Slope(float a, float b) => a * b <= 0f ? 0f : 2f * a * b / (a + b);

            /// The way the pole points, off the aim (radians; it runs on past a full turn).
            public float Bearing(float t) => (At('y', 0, t, 0f) + At('b', 0, t, 0f)) * D2R;

            /// How far out its head is at `t`, seen from above (px).
            public float Out(float t) => Math.Max(20f, At('h', 0, t, 10f) + (Pole - At('g', 0, t, 34f)) * (float)Math.Cos(At('b', 1, t, 0f) * D2R));
        }

        /// One slice of a cut: the edge passes Mid (Half either side of it) at T.
        public struct Slice { public float T, Mid, Half; }

        const float SliceWide = 36f * D2R;

        /// A cut as slices in the order the edge gets to them. `wider`: this much more at each end (radians: Long Haft).
        public static List<Slice> Slices(Move m, Cut c, float wider = 0f)
        {
            var o = new List<Slice>();
            float from = m.Bearing(c.From), way = Math.Sign(m.Bearing(c.To) - from);
            float a = from - way * wider, at = from, mid = c.From;
            for (int i = 0; i <= 200; i++)
            {
                float t = c.From + (c.To - c.From) * i / 200f, b = m.Bearing(t);
                if ((b - at) * way > 0f)
                    at = b;
                if ((at - a) * way < SliceWide * 0.5f)
                    mid = t;
                if ((at - a) * way < SliceWide)
                    continue;
                o.Add(new Slice { T = mid, Mid = (a + at) * 0.5f, Half = Math.Abs(at - a) * 0.5f });
                a = at; mid = t;
            }
            at += way * wider;
            if ((at - a) * way > 0.02f)
                o.Add(new Slice { T = Math.Min(c.To, mid + 0.01f), Mid = (a + at) * 0.5f, Half = Math.Abs(at - a) * 0.5f });
            return o;
        }

        // The stances' guards. The Reaper trails the blade low behind its right; the Pike levels the point, hands far up the pole.
        public static readonly string[] Guards =
        {
            "h 0 -2 13 22|b 0 112 -5|g 0 34|y 0 38|c 0 6|n 0 8|w 0 16|s 0 2|u 0 0|p 0 0|r 0 0|R 0 -10 10 0|L 0 11 -7 0|E 0 180|e 0 0",
            "h 0 3 11 25|b 0 -22 0|g 0 88|y 0 22|c 0 7|n 0 6|w 0 14|s 0 0|u 0 0|p 0 0|r 0 0|R 0 -15 8 0|L 0 14 -4 0|E 0 270|e 0 0",
        };
        public static readonly Move[] Rest = { Parsed(new Move { Body = Guards[0] }), Parsed(new Move { Body = Guards[1], Stance = 1, To = 1 }) };

        // When the blow is struck, the floor bursts and the hooked are hauled in (Halberd.cs; drawn: Game/Views/Models/HalberdMoves.cs).
        public const float RendBlowAt = 0.29f, HookPullAt = 0.42f, HookPullTime = 0.2f, WheelBurstAt = 0.72f, WhirlBurstAt = 0.72f;

        static readonly Move[] Moves =
        {
            null,
            // ---- Stance 1, Reaper: the whole pole's length, everyone in front or round you ----
            new Move { Id = HbMove.Sweep, Name = "Sweep", Len = 0.42f, StepAt = 0.1f, StepTime = 0.14f, StepIn = 7f, Sound = Sfx.HalberdSweep,
                Cuts = new[] { new Cut { From = 0.09f, To = 0.3f, Reach = 205f, Push = 9f, Dmg = 30f } },
                Body = "y .07 50,.17 6,.27 -32,.36 -42|b .07 118 2,.17 8 -2,.27 -38 2,.36 -50 9|h .07 -6 14 24,.15 15 8 22,.27 15 -6 23,.36 8 -10 25|g .07 34,.15 16,.27 14,.4 26"
                     + "|w .07 30,.17 4,.27 -24,.42 -24|n .07 2,.17 27,.27 26,.42 15|c .07 5,.17 10,.27 9,.42 6|s .07 7,.27 -8,.42 -4|R .07 -11 10 0,.13 2 12 5,.2 13 9 0|L .07 11 -7 0,.2 -9 -9 0|e .08 0,.1 1,.28 1,.34 0" },
            new Move { Id = HbMove.ReturnSweep, Name = "Return Sweep", Len = 0.42f, StepAt = 0.1f, StepTime = 0.14f, StepIn = 6f, Sound = Sfx.HalberdSweep,
                Cuts = new[] { new Cut { From = 0.09f, To = 0.3f, Reach = 205f, Push = 9f, Dmg = 24f } },
                Body = "E .08 360|y .08 -50,.18 -4,.28 36,.36 46|b .08 -56 12,.18 2 2,.28 42 -1,.38 70 -2|h .08 6 -12 27,.17 15 -2 24,.28 13 10 22,.38 3 13 22|g .08 26,.17 16,.28 14,.4 26"
                     + "|w .08 -32,.18 4,.28 28,.42 28|n .08 8,.18 26,.28 26,.42 16|c .08 7,.18 9,.28 10,.42 8|s .08 -7,.28 9,.42 4|R .1 11 9 0,.22 -8 10 0|L .08 -9 -9 0,.14 2 -12 5,.22 13 -8 0|e .09 0,.11 1,.29 1,.35 0" },
            new Move { Id = HbMove.LowReap, Name = "Low Reap", Len = 0.6f, StepAt = 0.12f, StepTime = 0.2f, StepIn = 5f, Sound = Sfx.HalberdSweep,
                Cuts = new[] { new Cut { From = 0.13f, To = 0.48f, Reach = 198f, Push = 5f, Up = 24f, Stun = 0.9f, Dmg = 24f } },
                Body = "E .09 180|y .09 60,.2 -6,.3 -140,.4 -285,.48 -372,.6 -388|b .09 88 -2,.2 12 -7,.4 2 -8,.48 -18 -4,.6 -46 6|h .09 2 13 18,.2 17 2 13,.4 17 0 13,.6 7 -10 23|g .09 32,.2 12,.42 12,.6 26"
                     + "|w .09 24,.2 0,.4 -8,.6 -24|n .09 14,.2 28,.42 26,.6 14|c .09 12,.2 19,.42 18,.6 7|s .1 6,.4 -6,.6 -3|R .1 -9 10 0,.2 6 20 2,.34 2 21 2,.48 12 9 0|L .1 10 -7 0,.2 -2 -7 0,.48 -8 -9 0|e .12 0,.14 1,.46 1,.52 0" },
            new Move { Id = HbMove.ReapingWheel, Name = "Reaping Wheel", Len = 1f, StepAt = 0.18f, StepTime = 0.4f, StepIn = 10f, Sound = Sfx.HalberdWheel,
                Cuts = new[] { new Cut { From = 0.18f, To = 0.45f, Reach = 210f, Push = 5f, Dmg = 12f }, new Cut { From = 0.47f, To = 0.78f, Reach = 210f, Push = 34f, Up = 20f, Stun = 0.9f, Dmg = 28f } },
                Body = "E .09 360,.78 360,1 540|y .1 -62,.24 10,.4 250,.56 500,.68 690,.76 742,1 758|b .1 -70 12,.24 -6 4,.4 0 3,.56 0 2,.68 8 -2,.8 58 -5,1 112 -5|h .1 0 -12 27,.24 18 0 29,.56 18 0 27,.68 16 6 18,.8 6 12 19,1 -2 13 22|g .1 30,.24 14,.68 10,.85 24,1 34"
                     + "|w .1 -40,.24 -14,.6 18,.76 30,1 16|n .1 12,.24 16,.56 18,.7 30,.8 24,1 8|c .1 12,.22 4,.5 2,.68 16,.82 14,1 6|u .17 0,.32 10,.54 10,.66 0|s .1 -8,.3 -12,.7 8,1 2|R .1 -8 9 0,.3 -6 12 6,.52 -4 12 6,.67 13 12 0,.85 13 12 0,1 -10 10 0|L .1 8 -8 0,.3 7 -8 5,.52 7 -8 5,.67 -9 -11 0,1 11 -7 0|e .14 0,.18 1,.72 1,.8 0" },

            // ---- Stance 2, Pike: the pole slid through the hands, all of it down one line ----
            new Move { Id = HbMove.Thrust, Name = "Thrust", Stance = 1, To = 1, Len = 0.32f, StepAt = 0.07f, StepTime = 0.06f, StepIn = 8f, Sound = Sfx.RapierThrust,
                Strike = new Line { At = 0.11f, Reach = 232f, Half = 17f, Push = 7f, Dmg = 20f },
                Body = "h .07 -8 13 26,.12 27 2 27,.19 26 2 27,.32 5 10 25|g .07 104,.12 28,.19 28,.32 84|y .07 36,.12 -16,.19 -14,.32 18|b .07 -36 1,.12 16 -1,.19 14 -1,.32 -18 0"
                     + "|w .07 30,.12 -20,.19 -18,.32 12|n .07 -2,.12 30,.19 28,.32 8|c .07 9,.12 12,.19 11,.32 7|R .07 -16 8 0,.12 -18 8 0,.32 -14 8 0|L .05 14 -4 0,.09 20 -4 4,.13 25 -3 0,.2 25 -3 0,.32 15 -4 0" },
            new Move { Id = HbMove.SecondThrust, Name = "Second Thrust", Stance = 1, To = 1, Len = 0.34f, StepAt = 0.08f, StepTime = 0.06f, StepIn = 10f, Sound = Sfx.RapierThrust,
                Strike = new Line { At = 0.12f, Reach = 240f, Half = 17f, Push = 9f, Dmg = 24f },
                Body = "h .08 -9 12 18,.13 28 2 31,.2 27 2 31,.34 5 10 26|g .08 104,.13 24,.2 24,.34 84|y .08 40,.13 -24,.2 -22,.34 16|b .08 -40 -4,.13 24 1,.2 22 1,.34 -16 0|E .12 450,.34 450"
                     + "|w .08 34,.13 -26,.2 -24,.34 10|n .08 14,.13 32,.2 28,.34 8|c .08 14,.13 9,.2 9,.34 7|R .07 -14 8 0,.11 6 9 5,.14 22 7 0,.22 22 7 0,.3 2 9 4,.34 -12 8 0|L .08 12 -5 0,.14 -14 -6 0,.24 -14 -6 0,.34 12 -5 0" },
            new Move { Id = HbMove.ButtStroke, Name = "Butt Stroke", Stance = 1, To = 1, Len = 0.5f, StepAt = 0.1f, StepTime = 0.12f, StepIn = 12f, Sound = Sfx.HalberdSweep,
                Strike = new Line { At = 0.235f, Reach = 128f, Half = 30f, Push = 12f, Up = 30f, Stun = 1.1f, Dmg = 18f },
                Body = "E .14 270|h .08 2 11 22,.16 12 6 26,.24 21 3 36,.3 20 2 40,.38 19 2 40,.5 4 4 48|g .08 88,.16 76,.24 88,.4 88,.5 50|y .08 26,.16 6,.24 -14,.38 -12,.5 0|b .08 -20 22,.16 -4 92,.24 14 172,.3 12 204,.38 12 202,.5 0 128"
                     + "|w .08 20,.24 -18,.38 -14,.5 0|n .08 14,.16 16,.24 4,.3 -8,.38 -6,.5 -16|c .08 13,.16 10,.25 1,.38 3,.5 1|u .17 0,.26 5,.36 0|R .1 -14 8 0,.17 4 10 5,.24 18 7 0,.5 16 7 0|L .1 13 -5 0,.24 -8 -7 0,.5 -9 -7 0|e .14 0,.15 0,.5 0" },
            new Move { Id = HbMove.GroundRend, Name = "Ground Rend", Stance = 1, To = 1, Len = 1.05f, StepAt = 0.16f, StepTime = 0.12f, StepIn = 10f, Sound = Sfx.HalberdChop,
                Body = "E .12 270|h .1 2 6 46,.19 -5 2 55,.23 -3 2 57,.26 16 1 48,.29 26 1 20,.56 25 1 20,.68 12 5 30,.85 3 11 25|g .1 50,.2 30,.29 20,.56 20,.7 52,.85 88|y .1 12,.18 0,.56 0,.85 22|b .1 -6 78,.19 0 124,.23 0 132,.26 -2 62,.29 -4 -13,.56 -4 -13,.66 -2 18,.85 -22 0"
                     + "|w .18 2,.29 0,.56 0,.85 14|n .1 -6,.22 -28,.29 50,.56 42,.7 10,.85 6|p .08 0,.22 -14,.29 10,.42 5,.56 0|c .09 11,.2 -3,.3 17,.56 14,.7 8,.85 7|u .1 0,.2 14,.29 0|R .1 -10 9 0,.2 9 8 11,.29 18 8 0,.56 18 8 0,.72 2 9 4,.85 -15 8 0|L .1 10 -6 0,.2 -9 -8 7,.29 -14 -9 0,.56 -14 -9 0,.72 4 -7 3,.85 14 -4 0|e .22 0,.23 1,.29 1,.35 0" },

            // ---- The switches: each does its own move and leaves everyone where the next stance wants them ----
            new Move { Id = HbMove.Hook, Name = "Hook", To = 1, Len = 0.82f, Sound = Sfx.HalberdSweep,
                Cuts = new[] { new Cut { From = 0.14f, To = 0.37f, Reach = 245f, Dmg = 14f } },
                Body = "E .3 180,.4 270|y .1 54,.24 12,.34 -22,.4 -24,.5 34,.64 26,.8 22|b .1 112 8,.24 26 5,.34 -26 1,.4 -30 -1,.5 -32 2,.64 -26 0,.8 -22 0|h .1 -6 14 27,.22 18 7 27,.34 21 -3 25,.4 20 -4 22,.5 -9 13 26,.62 -4 12 26,.8 3 11 25|g .1 34,.2 10,.38 8,.5 96,.62 98,.8 88"
                     + "|w .1 32,.24 6,.34 -22,.5 30,.8 14|n .1 2,.24 28,.38 32,.5 -18,.62 -10,.8 6|p .4 4,.5 -7,.66 0|c .1 5,.24 11,.38 14,.5 13,.64 11,.8 7|s .1 7,.34 -8,.5 5,.7 0|R .1 -11 10 0,.18 4 12 5,.24 14 9 0,.42 14 9 0,.47 0 10 5,.53 -19 8 0,.8 -15 8 0|L .1 11 -7 0,.24 -8 -9 0,.42 -8 -9 0,.5 12 -6 0,.8 14 -4 0|e .1 0,.13 1,.36 1,.44 0" },
            new Move { Id = HbMove.Whirl, Name = "Whirl", Stance = 1, Len = 0.95f, Sound = Sfx.HalberdWheel,
                Cuts = new[] { new Cut { From = 0.34f, To = 0.76f, Reach = 208f, Up = 18f, Stun = 0.6f, Dmg = 18f } },
                Body = "E .1 360,.76 360,.95 540|y .09 36,.24 190,.38 410,.5 600,.62 720,.74 752,.95 758|b .09 -10 16,.24 0 17,.38 0 9,.5 2 2,.62 12 -2,.76 64 -5,.95 112 -5|h .09 3 7 46,.24 5 2 55,.36 10 0 46,.5 18 0 27,.62 16 5 21,.76 5 12 20,.95 -2 13 22|g .09 94,.3 94,.5 16,.64 12,.78 26,.95 34"
                     + "|w .09 20,.3 0,.62 20,.76 30,.95 16|n .09 2,.24 -4,.5 20,.64 28,.78 22,.95 8|c .09 10,.22 1,.38 4,.55 13,.72 15,.95 6|u .12 0,.24 6,.38 0|R .1 -14 8 0,.24 -3 10 3,.4 -2 12 2,.6 12 11 0,.8 12 11 0,.95 -10 10 0|L .1 12 -6 0,.24 5 -8 2,.4 0 -8 0,.62 -9 -10 0,.95 11 -7 0|e .12 0,.18 1,.72 1,.8 0" },
        };

        public const int Count = (int)HbMove.Whirl;

        static HalberdMotion()
        {
            foreach (var m in Moves)
                if (m != null)
                    Parsed(m);
        }

        public static Move Of(HbMove id) => Of((int)id);
        public static Move Of(int id) => id > 0 && id < Moves.Length ? Moves[id] : null;

        static Move Parsed(Move m)
        {
            foreach (var part in m.Body.Split('|'))
            {
                var keys = m.Keys[part[0]] = new List<float[]>();
                foreach (var key in part.Substring(1).Split(','))
                {
                    var n = key.Trim().Split(' ');
                    var v = new float[n.Length];
                    for (int i = 0; i < n.Length; i++)
                        v[i] = float.Parse(n[i], CultureInfo.InvariantCulture);
                    keys.Add(v);
                }
            }
            return m;
        }

        // Where Hook lines everyone up (px ahead, to the right), nearest first, and where Whirl leaves those in front of you: the crowd each stance wants.
        public static readonly V2[] Row = { new V2(84f, -4f), new V2(112f, 7f), new V2(140f, -7f), new V2(168f, 6f), new V2(196f, -4f), new V2(224f, 7f) };
        public static readonly V2[] Crowd = { new V2(104f, -56f), new V2(150f, 6f), new V2(98f, 54f), new V2(176f, -44f), new V2(170f, 62f), new V2(84f, -4f) };
    }
}
