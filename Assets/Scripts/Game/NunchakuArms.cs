using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace Arena
{
    /// One chuck of the Nunchaku: where its hand is (X ahead, Y out to its own side, Z up; the figure's units) and how its handle points: A degrees round in a
    /// plane that Q turns out to its side and P tips up (0 flat, 90 a wheel standing along the aim; A 0: ahead, 90: out or up).
    public struct NunArm
    {
        public float X, Y, Z, A, P, Q;
        public float Chain;  // how much of it is out
        public float Stiff;  // 1: the loose stick stays in line with the held one

        /// The way a stick at `a` points, for the right hand (`side` 1) or the left (-1).
        public Vector3 Way(float side, float a)
        {
            float c = Mathf.Cos(Q * Mathf.Deg2Rad), s = Mathf.Sin(Q * Mathf.Deg2Rad), cp = Mathf.Cos(P * Mathf.Deg2Rad), sp = Mathf.Sin(P * Mathf.Deg2Rad), ca = Mathf.Cos(a * Mathf.Deg2Rad), sa = Mathf.Sin(a * Mathf.Deg2Rad);
            return new Vector3(ca * c - sa * cp * s, side * (ca * s + sa * cp * c), sa * sp);
        }

        /// This one and `k` of another on top.
        public NunArm Plus(NunArm r, float k) => new NunArm { X = X + r.X * k, Y = Y + r.Y * k, Z = Z + r.Z * k, A = A + r.A * k, P = P + r.P * k, Q = Q + r.Q * k, Chain = Chain + r.Chain * k, Stiff = Stiff + r.Stiff * k };
    }

    /// Both arms through a move, one line: a letter a channel, then its keys (s, values): h the hand (x y z), a the handle's angle, p its plane (tip, turn),
    /// n the chain, k stiff; capitals for the left hand, or `=<s>`: the left does what the right does, that much later. On NunchakuMotion.cs's seconds.
    public sealed class NunArms
    {
        const string Names = "hhhappnkHHHAPPNK";  // (the channels: 8 a hand)
        readonly List<float>[] times = new List<float>[16], values = new List<float>[16];
        readonly float late = -1f;

        public NunArms(string line)
        {
            foreach (var part in line.Split('|'))
            {
                string q = part.Trim();
                if (q[0] == '=')
                {
                    late = float.Parse(q.Substring(1), CultureInfo.InvariantCulture);
                    continue;
                }
                int at = Names.IndexOf(q[0]), wide = Names.LastIndexOf(q[0]) - at + 1;
                foreach (var key in q.Substring(1).Split(','))
                {
                    var n = key.Trim().Split(' ');
                    for (int i = 0; i < wide; i++)
                    {
                        if (times[at + i] == null)
                        {
                            times[at + i] = new List<float>(); values[at + i] = new List<float>();
                        }
                        times[at + i].Add(float.Parse(n[0], CultureInfo.InvariantCulture));
                        values[at + i].Add(float.Parse(n[i + 1], CultureInfo.InvariantCulture));
                    }
                }
            }
        }

        /// A channel at `t`: through its keys without swinging past any of them.
        float At(int k, float t, float rest)
        {
            var ts = times[k];
            if (ts == null)
                return rest;
            var vs = values[k];
            int n = ts.Count, i = 0;
            if (t <= ts[0]) return vs[0];
            if (t >= ts[n - 1]) return vs[n - 1];
            while (t >= ts[i + 1])
                i++;
            float h = ts[i + 1] - ts[i], u = (t - ts[i]) / h, d = (vs[i + 1] - vs[i]) / h, u2 = u * u, u3 = u2 * u;
            float a = i > 0 ? Slope((vs[i] - vs[i - 1]) / (ts[i] - ts[i - 1]), d) : 0f, b = i + 2 < n ? Slope(d, (vs[i + 2] - vs[i + 1]) / (ts[i + 2] - ts[i + 1])) : 0f;
            return (2f * u3 - 3f * u2 + 1f) * vs[i] + (u3 - 2f * u2 + u) * h * a + (3f * u2 - 2f * u3) * vs[i + 1] + (u3 - u2) * h * b;
        }

        static float Slope(float a, float b) => a * b <= 0f ? 0f : 2f * a * b / (a + b);

        /// A hand's chuck (0 the right, 1 the left) `t` s into the move.
        public NunArm Of(int hand, float t)
        {
            int o = hand == 0 || late >= 0f ? 0 : 8;
            if (hand == 1 && late >= 0f)
                t -= late;
            return new NunArm { X = At(o, t, 14f), Y = At(o + 1, t, 10f), Z = At(o + 2, t, 28f), A = At(o + 3, t, 60f), P = At(o + 4, t, 84f), Q = At(o + 5, t, 0f), Chain = At(o + 6, t, 10f), Stiff = At(o + 7, t, 0f) };
        }

        public const float Spin = 1500f;  // the wheels at rest, degrees a second

        /// At rest. Storm: a stick up in each fist, the other hanging from it. Windmill: a wheel spinning at each side, tipped back to the front.
        public static NunArm Rest(int stance, int hand, float t)
        {
            if (stance == 1)
                return new NunArm { X = 21f, Y = 14f, Z = 31f, A = -Spin * t + 180f * hand, P = 66f, Q = 30f, Chain = 12f };
            float b = Mathf.Sin(t * 3f + hand);
            return hand == 0 ? new NunArm { X = 17f, Y = 8f, Z = 31f + 0.8f * b, A = 62f + 5f * b, P = 84f, Chain = 10f } : new NunArm { X = 9f, Y = 13f, Z = 27f + 0.8f * b, A = 74f + 5f * b, P = 84f, Chain = 10f };
        }

        /// Long Link: both chucks are one, `t` s into it.
        public static bool Linked(int code, float t) => code == 11 && t > 0.1f && t < 1.04f;

        /// The move a code plays (NunchakuMotion.StepOf).
        public static NunArms ByCode(int code) => All[code >= 8 ? code - 3 : code];

        static readonly NunArms[] All =
        {
            // Double Snap
            new NunArms("h 0 14 10 31,.06 3 14 38,.13 27 5 30,.19 26 5 29,.34 15 9 30|a 0 70,.06 196,.13 -4,.2 -8,.36 62|p 0 84 0|n 0 10,.08 12,.155 50,.2 44,.3 10|=0.14"),
            // Coil
            new NunArms("h 0 14 10 31,.15 15 -7 36,.25 19 12 31,.36 21 18 30,.5 18 18 30,.68 15 10 30|a 0 -50,.15 -172,.25 -60,.36 84,.5 104,.7 62|p 0 30 0,.12 0 0,.5 0 0,.7 84 0"
                + "|n 0 10,.18 10,.31 58,.44 54,.58 10|H 0 10 12 26,.15 14 -5 24,.25 18 12 24,.36 21 18 25,.5 18 18 25,.68 11 12 28|A 0 -50,.15 -166,.25 -60,.36 84,.5 104,.7 72"
                + "|P 0 30 0,.12 0 0,.5 0 0,.7 84 0|N 0 10,.18 10,.31 58,.44 54,.58 10"),
            // Drumroll
            new NunArms("h 0 14 10 31,.08 8 9 43,.17 26 7 25,.27 14 9 42,.37 27 7 25,.47 14 9 42,.57 27 7 25,.7 15 9 31|a 0 70,.08 160,.17 0,.27 -190,.37 -360,.47 -550,.57 -720,.63 -738,.8 -658"
                + "|p 0 88 0|n 0 10,.15 26,.62 26,.74 10|=0.1"),
            // Thunderclap
            new NunArms("h 0 14 10 31,.14 2 20 33,.26 -4 24 35,.34 12 20 32,.4 26 4 30,.66 25 4 29,.9 15 9 30|a 0 40,.14 130,.26 168,.34 84,.4 2,.44 -4,.66 -4,.92 62"
                + "|p 0 40 0,.12 6 0,.7 6 0,.92 84 0|n 0 10,.24 14,.38 58,.64 52,.8 10|k .32 0,.42 1,.6 1,.7 0|=0"),
            // Hammerfall
            new NunArms("h 0 21 14 31,.14 14 12 20,.3 4 9 54,.44 -8 8 50,.54 26 5 22,.8 25 5 22,1.04 16 9 31|a 0 0,.16 -500,.3 -620,.44 -520,.54 -726,.8 -728,1.06 -658|p 0 66 30,.16 88 0"
                + "|n 0 12,.3 20,.46 24,.56 32,.78 28,.92 10|k .5 0,.56 1,.76 1,.86 0|=0"),
            // Buzzsaw
            new NunArms("h 0 21 14 31,.09 8 18 33,.18 27 6 25,.42 28 5 24,.62 21 14 31|a 0 0,0.62 -1548|p 0 66 30,.14 90 0,.44 90 0,.62 66 30|n 0 12,.18 30,.42 30,.56 12"
                + "|H 0 21 14 31,.18 13 16 33,.42 13 16 33,.62 21 14 31|A 0 0,.62 -930|P 0 66 30|N 0 12"),
            // Gate
            new NunArms("h 0 21 14 31,.13 21 -3 31,.24 19 18 30,.4 16 21 30,.62 21 14 31|a 0 -20,.13 -150,.24 -20,.34 88,.44 96,.64 -240|p 0 66 30,.1 14 0,.42 10 0,.6 66 30"
                + "|n 0 12,.14 10,.27 52,.4 46,.52 12|=0"),
            // Crosswind
            new NunArms("h 0 21 14 31,.16 4 25 33,.78 4 25 33,1 21 14 31|a 0 0,1 -1800|p 0 66 30,.16 6 0,.76 6 0,1 66 30|n 0 12,.22 38,.7 38,.88 12|=0"),
            // Long Link
            new NunArms("h 0 21 10 31,.14 8 4 46,.34 2 5 53,.48 -6 4 50,.58 25 1 24,.94 24 1 22,1.24 21 14 31|a 0 0,.14 150,.3 20,.4 -110,.5 -222,.6 -366,.94 -366,1.24 -640"
                + "|p 0 66 30,.14 8 0,.38 10 0,.5 88 0,1 88 0,1.24 66 30|n 0 12,.3 22,.5 24,.6 34,.94 34,1.08 12|k 0 1,.96 1,1.1 0"
                + "|H 0 21 14 31,.14 9 2 41,.34 3 1 47,.48 -5 2 45,.58 20 3 24,.94 19 3 22,1.24 21 14 31|A 0 0,.14 150,.3 20,.4 -110,.5 -222,.6 -366,.94 -366,1.24 -640"
                + "|P 0 66 30,.14 8 0,.38 10 0,.5 88 0,1 88 0,1.24 66 30|N 0 12"),
            // Rotor
            new NunArms("h 0 14 10 31,.14 8 9 50,.3 5 8 56,.66 5 8 56,.78 14 15 36,1.04 21 14 31|a 0 60,.1 20,.72 -1500,1.04 -2200|p 0 84 0,.16 4 0,.66 4 0,.84 66 30|n 0 10,.2 34,.66 34,.8 12"
                + "|H 0 9 13 27,.14 2 9 46,.3 0 8 50,.66 0 8 50,.78 14 15 36,1.04 21 14 31|A 0 74,.1 200,.72 -1320,1.04 -2020|P 0 84 0,.16 4 0,.66 4 0,.84 66 30|N 0 10,.2 34,.66 34,.8 12"),
        };
    }
}
