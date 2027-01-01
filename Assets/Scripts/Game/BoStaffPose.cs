using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace Arena
{
    /// How the Bo Staff and the body holding it go through each move, on the times of Core/BoStaffMotion.cs (Docs/BoStaffRework.md).
    ///   Staff: "time round up x y z off gap" one after another: the way it points (0 ahead, 90 to the right; up), the place between the two
    ///     hands, how far the staff's middle is from there along it, and half the way between the hands (the left one in front); in the figure's
    ///     units, turned with its body. Planted: the same on the arena, from where it was pressed, along its aim.
    ///   Body: the figure, in KatanaMoves.cs's language. Long: how long and how thick it grows. Slide: px the figure is drawn off its place.
    public static class BoPoses
    {
        public sealed class Move
        {
            public int Code;            // BoMotion's, or less than 0: no strike (the stance turned, or the guard taken up again)
            public int From, To;        // the stance it begins and ends in
            public float Dur, Next;
            public string Body;
            public KeyTrack Staff, Planted, Long, Slide;
            public float[] Fixed;       // from, to, ease: held to Planted
            public Func<float, Vector3, Vector3> Way;
            public bool Middle;         // it grows both ways from its middle
            public readonly List<float[]> Lit = new List<float[]>();  // from, to, px: when the ends' wake shines, and how far past them
            public BoMotion.Step Step => Code < 0 ? null : BoMotion.StepOf(Code);
        }

        static readonly string[] GuardBody =
        {
            "c 7|n 8|w 30|s 0|R -11 11 0|L 12 -7 0|u 0|p 0|r 0|y 0|h -6 20 30|l 14 -14 30",
            "c 10|n 17|w 46|s -4|R -16 9 0|L 15 -6 0|u 0|p 0|r 0|y 0|h -6 20 30|l 14 -14 30",
        };
        static readonly string[] GuardStaff = { "-34 24 13 3 26 0 11", "-5 7 5 5 23 38 12" };

        /// By slot: River's four and the Floodgate, Mountain's four and the Pole Kick, then the stance turned (into River, into Mountain) and each guard taken up again.
        public static readonly Move[] Moves;
        public static int Slot(int code) => BoMotion.StanceOf(code) * 5 + (code & 7);
        public static int Turn(int to) => 10 + to;
        public static int Settle(int stance) => 12 + stance;

        static Move New(int code, string staff, string body)
        {
            var s = BoMotion.StepOf(code);
            int to = BoMotion.StanceOf(code), from = BoMotion.IsChange(code) ? to ^ 1 : to;
            var m = new Move { Code = code, From = from, To = to, Dur = s.Dur, Next = s.Next, Staff = StaffOf(staff, from, to, s.Dur), Body = BodyOf(body, from, to, s.Dur) };
            if (!BoMotion.IsChange(code) || to == 0)
                foreach (var h in s.Hits)
                    m.Lit.Add(h.Arc ? new[] { h.T0 - 0.03f, h.T1 + 0.05f, h.Reach } : new[] { h.T0 - 0.06f, h.T0 + 0.05f, 0f });
            return m;
        }

        static Move Plain(int from, int to, float dur) =>
            new Move { Code = -1, From = from, To = to, Dur = dur, Next = dur, Staff = StaffOf(null, from, to, dur), Body = BodyOf("", from, to, dur) };

        static BoPoses()
        {
            var tap = New(0, ".07 66 22 9 9 31 0 10,.12 24 8 16 3 29 4 9,.17 -56 -8 18 -4 24 4 9,.235 -124 -14 13 0 23 0 7,.29 -178 -2 19 2 27 -5 9,.35 -240 10 16 -5 29 -4 9,.44 -325 26 13 0 28 0 8",
                "c .06 9,.15 5,.22 9,.30 5,.42 8|n .06 2,.15 20,.22 12,.30 22,.42 10|w .07 52,.17 -38,.22 -10,.34 44,.44 34|s .07 6,.17 -6,.30 6,.42 0|R .1 -11 11 0,.24 -8 11 0,.29 8 11 4,.35 15 10 0,.44 2 11 3|L .05 13 -8 3,.13 20 -8 0,.27 18 -8 0,.42 13 -7 0");
            var reap = New(1, ".10 40 0 12 10 17 10 9,.16 14 -6 18 4 11 30 9,.38 10 -6 18 4 11 30 9,.48 -10 10 14 2 20 8 10",
                "y .11 0,.15 -14,.38 -360|c .1 13,.38 13.5,.5 10|n .1 24,.2 20,.38 24,.5 12|w .1 46,.17 10,.38 6|s .12 6,.38 -6|R .12 -4 16 0,.18 4 23 0,.36 4 23 0,.46 -8 13 0|L .12 4 -6 0,.38 4 -6 0");
            var mill = New(2, ".08 -60 30 17 2 31 0 5,.14 -90 0 20 0 34 0 3,.68 -90 0 20 0 34 0 3,.78 -60 30 15 2 30 0 8",
                "c .1 9,.3 7,.66 7,.8 8|n .1 12,.3 2,.66 2,.8 10|w .1 20,.3 0,.66 0|R .12 -14 12 0,.7 -14 12 0|L .1 16 -9 4,.16 19 -9 0,.7 19 -9 0");
            mill.Way = Wheel(new Vector3(0f, -1f, 0f), new Vector3(-0.72f, 0f, 0.7f), 0.06f, 0.70f, 1440f, 0.06f, 0.78f);
            mill.Long = new KeyTrack(".06 1 1,.14 .86 1,.68 .86 1,.78 1 1");
            mill.Middle = true;
            foreach (var l in mill.Lit)
                l[2] = 0f;
            var pool = New(3, ".10 -20 12 8 4 42 0 6,.18 0 0 2 1 53 0 3,.56 0 0 2 1 53 0 3,.64 84 4 6 8 40 24 8,.70 40 -2 15 4 27 38 9,.92 30 -4 15 4 24 38 9,1.04 -10 12 13 3 25 8 10",
                "y .62 0,.68 -20,.92 -360|c .12 9,.2 3,.54 2,.64 9,.72 11,.92 11,1.04 8|n .2 -4,.54 -8,.64 6,.74 18,.92 18|w .2 0,.54 0,.64 48,.72 6,.92 0|R .16 -10 12 0,.56 -10 12 0,.66 -8 13 0,.92 -10 14 0|L .16 11 -11 0,.56 11 -11 0,.66 12 -11 0,.92 12 -11 0|u .6 0,.68 3,.74 0");
            pool.Way = Wheel(new Vector3(1f, 0f, 0.06f), new Vector3(0f, -1f, 0.06f), 0.1f, 0.52f, 1080f, 0.10f, 0.64f);
            pool.Lit.Add(new[] { 0.14f, 0.62f, 0f });
            var gate = New(4, ".10 60 4 0 2 26 10 14,.17 88 2 -2 0 25 0 17,.23 90 0 22 0 26 0 17,.50 90 0 22 0 26 0 17,.58 120 4 18 2 30 0 9,.66 210 10 14 2 31 0 5,.78 300 26 13 2 29 0 7",
                "c .1 11,.17 14,.26 11,.5 12.5,.62 8|n .1 0,.17 -14,.25 44,.48 38,.62 8|w .1 20,.17 0,.5 0,.64 20|s .17 0|R .1 -14 10 0,.17 -16 11 0,.24 -18 10 0,.3 8 9 5,.36 20 9 0,.42 -4 9 4,.5 -20 10 0|L .1 13 -8 0,.17 8 -9 4,.24 20 -9 0,.3 4 -9 0,.36 -14 -9 0,.42 8 -9 5,.5 21 -9 0");
            var ram = New(8, ".09 0 3 -10 8 24 32 13,.13 0 1 -7 7 24 36 13,.18 0 -1 20 1 26 56 9,.28 0 -1 20 1 26 56 9,.42 -3 5 7 4 23 42 12",
                "c .1 12,.18 13,.28 12.5|n .1 0,.18 42,.28 36|w .1 60,.18 -8,.28 -4|s .1 -6,.18 0|R .12 -15 9 0,.18 -21 8 0,.3 -21 8 0|L .09 11 -7 5,.17 24 -7 0,.3 24 -7 0");
            ram.Slide = new KeyTrack("0 0 0,.12 -4 0,.18 22 0,.28 22 0,.5 0 0");
            var sweep = New(9, ".12 92 6 2 12 27 40 9,.18 76 2 8 10 27 48 8,.28 10 0 17 2 26 56 8,.48 4 0 17 2 26 56 8,.60 -20 8 10 4 25 46 11",
                "y .14 0,.20 -26,.48 -360|c .12 11,.2 8,.34 5,.48 11,.6 10.5|n .12 8,.22 2,.36 0,.5 16|w .12 66,.24 30,.34 8,.5 -14,.62 20|s .12 8,.3 -8,.5 0|u .17 0,.28 6,.38 6,.46 0|R .16 -14 11 0,.3 -6 9 7,.4 -8 10 4,.48 -15 11 0|L .16 13 -9 0,.24 10 -9 3,.34 6 -8 8,.48 15 -9 0");
            var falls = New(10, ".09 0 70 0 4 40 38 11,.14 0 112 -2 3 46 38 11,.20 0 -8 17 0 21 44 11,.27 0 -9 17 0 20 44 11,.36 0 -96 12 4 30 30 9,.44 0 -200 6 6 42 26 9,.50 0 -236 0 3 48 40 11,.56 0 -250 -2 2 48 42 11,.62 0 -370 18 0 18 48 11,.76 0 -370 17 0 19 46 11",
                "c .08 7,.14 3,.2 13,.28 12,.44 5,.54 0,.62 14,.76 13|n .08 6,.14 -16,.2 38,.28 32,.44 4,.54 -24,.62 50,.76 42|w .14 10,.2 0,.44 20,.54 6,.62 0,.76 4|u .44 0,.54 11,.58 9,.62 0|R .12 -14 9 0,.22 -17 9 0,.44 -14 9 0,.53 -8 8 8,.62 -19 9 0,.78 -19 9 0|L .07 14 -7 0,.13 15 -7 6,.2 19 -7 0,.44 17 -7 0,.53 12 -7 12,.62 22 -8 0,.78 22 -8 0");
            var pillar = New(11, ".12 0 60 10 4 28 44 10,.20 0 90 12 0 34 48 8,.56 0 92 11 0 36 48 8,.68 0 99 8 0 40 48 9,.84 0 -4 17 0 23 50 9,1.14 0 -4 17 0 23 50 9,1.34 -2 6 8 3 23 42 11",
                "c .14 9,.24 11,.5 9,.66 2,.84 14,1.14 13,1.34 10|n .14 8,.24 12,.5 -4,.68 -16,.84 46,1.14 40,1.34 20|w .16 10,.26 0,1.14 0|u .6 0,.7 7,.78 5,.84 0|R .14 -12 12 0,.56 -12 12 0,.7 -12 10 5,.84 -20 10 0,1.16 -20 10 0|L .14 13 -11 0,.56 13 -11 0,.7 12 -10 7,.84 22 -10 0,1.16 22 -10 0");
            pillar.Long = new KeyTrack(".20 1 1,.50 1.35 1.7,.66 1.4 1.75,.84 2.4 2,1.10 2.4 2,1.30 1 1");
            pillar.Lit[0][0] = 0.68f;
            var kick = New(12, ".10 0 66 20 2 32 28 9,.80 0 60 8 4 30 36 10,.90 -4 16 6 5 25 38 12",
                "y .16 0,.64 -360|p .12 0,.22 74,.56 74,.68 0|u .10 0,.20 12,.56 12,.68 0|c .1 8,.2 0,.58 0,.70 12,.84 11|n .1 12,.2 0,.58 0,.72 24|w .1 10,.2 0,.72 30|R .1 -4 9 0,.18 -4 6 -2,.24 1 5 -9,.56 1 5 -9,.66 -14 9 0|L .1 12 -7 0,.18 0 -5 0,.24 1 -5 -9,.56 1 -5 -9,.66 13 -7 0");
            kick.Planted = new KeyTrack("0 0 90 34 0 37 27.4 7,2 0 90 34 0 37 27.4 7");
            kick.Fixed = new[] { 0.10f, 0.74f, 0.07f };
            kick.Slide = new KeyTrack(RoundPole());
            Moves = new[] { tap, reap, mill, pool, gate, ram, sweep, falls, pillar, kick, Plain(1, 0, 0.3f), Plain(0, 1, 0.3f), Plain(0, 0, 0.22f), Plain(1, 1, 0.22f) };
        }

        /// The Pole Kick's way round the staff, and back onto its feet where it began.
        static string RoundPole()
        {
            var k = new List<string> { "0 0 0", ".14 8 0" };
            for (int i = 0; i <= 24; i++)
            {
                float u = i / 24f, g = -MathX.Tau * BoMotion.Round(u), r = Mathf.Lerp(27f, 31f, Mathf.Sin(Mathf.PI * u));
                k.Add(string.Format(CultureInfo.InvariantCulture, "{0:0.####} {1:0.##} {2:0.##}", BoMotion.KickFrom + BoMotion.KickTime * u, BoMotion.Pole - r * Mathf.Cos(g), -r * Mathf.Sin(g)));
            }
            k.Add(".8 0 0");
            return string.Join(",", k.ToArray());
        }

        /// The staff going round in the plane of `a` and `b` between `t0` and `t1`, over the keys' way: `deg` in all, from `from` on, over `time` s.
        static Func<float, Vector3, Vector3> Wheel(Vector3 a, Vector3 b, float from, float time, float deg, float t0, float t1)
        {
            a = a.normalized;
            b = b.normalized;
            const float ease = 0.07f;
            return (t, d) =>
            {
                float on = Mathf.Clamp01((t - t0) / ease) * Mathf.Clamp01((t1 - t) / ease);
                if (on <= 0f)
                    return d;
                on = on * on * (3f - 2f * on);
                float g = Mathf.Clamp01((t - from) / time) * deg * Mathf.Deg2Rad;
                Vector3 w = a * Mathf.Cos(g) + b * Mathf.Sin(g), r = Vector3.Lerp(d, w, on);
                return r.sqrMagnitude < 0.02f ? w : r.normalized;
            };
        }

        static Dictionary<char, string> Parts(string s, int skip)
        {
            var d = new Dictionary<char, string>();
            foreach (var x in s.Split('|'))
                if (x.Length > 1)
                    d[x[0]] = x.Substring(skip).Trim();
            return d;
        }

        /// A guard's body, held.
        public static string Guard(int stance)
        {
            var all = new List<string>();
            foreach (var x in Parts(GuardBody[stance], 2))
                all.Add(x.Key + " 0 " + x.Value);
            return string.Join("|", all.ToArray());
        }

        /// A move's body: the guard it begins in before its own keys, the one it ends in after them.
        static string BodyOf(string body, int from, int to, float dur)
        {
            var a = Parts(GuardBody[from], 2);
            var b = Parts(GuardBody[to], 2);
            var own = Parts(body, 1);
            var all = new List<string>();
            foreach (var x in a)
            {
                own.TryGetValue(x.Key, out string keys);
                string end = b[x.Key];
                if (x.Key == 'y' && keys != null)
                    end = keys.Substring(keys.LastIndexOf(' ') + 1);  // (a whole turn stays made)
                all.Add(x.Key + " 0 " + x.Value + (keys == null ? "" : "," + keys) + "," + dur.ToString(CultureInfo.InvariantCulture) + " " + end);
            }
            return string.Join("|", all.ToArray()) + "|e 0 0|B 0 0 0|E 0 0|g 0 0";
        }

        static KeyTrack StaffOf(string keys, int from, int to, float dur)
        {
            var end = Array.ConvertAll(GuardStaff[to].Split(' '), x => float.Parse(x, CultureInfo.InvariantCulture));
            var last = Array.ConvertAll((keys == null ? "0 " + GuardStaff[from] : keys.Substring(keys.LastIndexOf(',') + 1)).Split(' '), x => float.Parse(x, CultureInfo.InvariantCulture));
            for (int i = 0; i < 2; i++)  // (the near way round to it)
                end[i] += 360f * Mathf.Round((last[i + 1] - end[i]) / 360f);
            return new KeyTrack("0 " + GuardStaff[from] + "," + (keys == null ? "" : keys + ",") + dur.ToString(CultureInfo.InvariantCulture) + " " + string.Join(" ", Array.ConvertAll(end, x => x.ToString(CultureInfo.InvariantCulture))));
        }
    }
}
