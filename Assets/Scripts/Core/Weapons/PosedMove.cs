using System;
using System.Collections.Generic;
using System.Globalization;

namespace Arena
{
    /// A weapon's move written as poses in time, one line of them (HalberdMotion.cs, RapierMotion.cs): a letter a channel, then its keys (s, values). The figure plays
    /// it (Game/Views/Models/KnightClips.cs: what the letters are) and the host times the hits from it, so the blade is where the hit says it is. A line has no
    /// poses at 0: a move goes on from wherever the last one left off.
    public class PosedMove
    {
        const float D2R = MathX.Pi / 180f;

        public string Body;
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
        public virtual float Bearing(float t) => (At('y', 0, t, 0f) + At('b', 0, t, 0f)) * D2R;

        /// One slice of a cut: the edge passes Mid (Half either side of it) at T.
        public struct Slice { public float T, Mid, Half; }

        const float SliceWide = 36f * D2R;

        /// A cut from `start` to `end` (s) as slices in the order the edge gets to them. `wider`: this much more at each end (radians).
        public List<Slice> Slices(float start, float end, float wider = 0f)
        {
            var o = new List<Slice>();
            float from = Bearing(start), way = Math.Sign(Bearing(end) - from);
            float a = from - way * wider, at = from, mid = start;
            for (int i = 0; i <= 200; i++)
            {
                float t = start + (end - start) * i / 200f, b = Bearing(t);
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
                o.Add(new Slice { T = Math.Min(end, mid + 0.01f), Mid = (a + at) * 0.5f, Half = Math.Abs(at - a) * 0.5f });
            return o;
        }

        /// Reads Body into Keys.
        public void Parse()
        {
            foreach (var part in Body.Split('|'))
            {
                var keys = Keys[part[0]] = new List<float[]>();
                foreach (var key in part.Substring(1).Split(','))
                {
                    var n = key.Trim().Split(' ');
                    var v = new float[n.Length];
                    for (int i = 0; i < n.Length; i++)
                        v[i] = float.Parse(n[i], CultureInfo.InvariantCulture);
                    keys.Add(v);
                }
            }
        }
    }
}
