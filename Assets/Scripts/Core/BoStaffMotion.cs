using System;
using System.Collections.Generic;

namespace Arena
{
    /// Values over time, written out ("time value value ...", comma after comma) and read smoothly: each one passes through its keys without
    /// swinging past them.
    public sealed class KeyTrack
    {
        readonly List<float[]> k = new List<float[]>();

        public KeyTrack(string s)
        {
            foreach (var q in s.Split(','))
                k.Add(Array.ConvertAll(q.Trim().Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries), x => float.Parse(x, System.Globalization.CultureInfo.InvariantCulture)));
        }

        public float At(int c, float t)
        {
            c++;
            int n = k.Count;
            if (t <= k[0][0])
                return V(0, c);
            if (t >= k[n - 1][0])
                return V(n - 1, c);
            int i = 0;
            while (t >= k[i + 1][0])
                i++;
            float h = k[i + 1][0] - k[i][0], u = (t - k[i][0]) / h, d = (V(i + 1, c) - V(i, c)) / h;
            float a = i > 0 ? Slope((V(i, c) - V(i - 1, c)) / (k[i][0] - k[i - 1][0]), d) : 0f;
            float b = i + 2 < n ? Slope(d, (V(i + 2, c) - V(i + 1, c)) / (k[i + 2][0] - k[i + 1][0])) : 0f;
            float u2 = u * u, u3 = u2 * u;
            return (2f * u3 - 3f * u2 + 1f) * V(i, c) + (u3 - 2f * u2 + u) * h * a + (3f * u2 - 2f * u3) * V(i + 1, c) + (u3 - u2) * h * b;
        }

        float V(int i, int c) => c < k[i].Length ? k[i][c] : 0f;
        static float Slope(float a, float b) => a * b <= 0f ? 0f : 2f * a * b / (a + b);
    }

    /// The Bo Staff's moves as the host lands them (Docs/BoStaffRework.md): what each strikes, when, and where it takes you. How the staff and
    /// the body go is Game/BoStaffPose.cs, on the same times.
    ///   River (stance 0), held in the middle, both ends: Twin Tap, Ankle Reap, Water Wheel, Whirlpool (finisher).
    ///   Mountain (stance 1), held by its end, all its length: Ram, Long Sweep, Double Fall, Heaven Pillar (finisher).
    ///   The stance change's own move (Change, the step after a chain's last): Pole Kick into Mountain, Floodgate into River.
    public static class BoMotion
    {
        /// One strike: an arc the staff sweeps, or a line ahead (Half its half width).
        public sealed class Hit
        {
            public bool Arc;
            public float T0, T1;       // seconds after the press; a line lands at T0
            public float A0, A1;       // an arc's sweep, degrees off the aim (positive turns to the right hand)
            public float Reach, Half;
            public float Dmg;          // against the weapon's Damage
            public float Push, Stun, Launch;  // px shoved (a line straight ahead, an arc outward); seconds stunned, and in the air (not bosses)
        }

        public sealed class Step
        {
            public string Name;
            public float Dur, Next;            // seconds it plays; when the next press counts
            public bool Finisher;
            public float Tail = 0.9f;          // seconds its effect is seen past its end
            public Hit[] Hits;
            public float Pole;                 // > 0: struck from this far ahead of where you pressed it (the planted staff)
            public float[] Bats, Pull, Plow;   // from, to: small shots in front go back; all near drawn in, to [2] px; what's in front carried along, [2] px each side, [3] px ahead
            public float[] Holds;              // from, to: you don't walk (your feet are off the floor, or it runs you ahead)
            public float Air;                  // untouchable until this long after the press
            public KeyTrack Path;              // px ahead: the way it runs you
            public float Reach;                // how far it strikes ahead (the bots, the ring round you)
        }

        public const int Steps = 4;  // a chain's length, in both stances; the code after its last is the change into that stance
        public const float Pole = 35f, KickFrom = 0.16f, KickTime = 0.48f;  // the Pole Kick: how far ahead the staff is planted, when the feet go round it
        const float Base = 16f;  // the weapon's Damage, which the strikes below are written against

        static Hit Arc(float t0, float t1, float a0, float a1, float reach, float dmg, float push, float launch = 0f, float stun = 0f) =>
            new Hit { Arc = true, T0 = t0, T1 = t1, A0 = a0, A1 = a1, Reach = reach, Dmg = dmg / Base, Push = push, Launch = launch, Stun = stun };
        static Hit Line(float t, float reach, float half, float dmg, float push, float launch = 0f, float stun = 0f) =>
            new Hit { T0 = t, T1 = t, Reach = reach, Half = half, Dmg = dmg / Base, Push = push, Launch = launch, Stun = stun };

        public static readonly Step[] River =
        {
            new Step { Name = "Twin Tap", Dur = 0.54f, Next = 0.48f, Hits = new[] { Arc(0.10f, 0.175f, 66f, -60f, 122f, 13f, 8f), Arc(0.26f, 0.345f, 70f, -60f, 122f, 13f, 18f) } },
            // down on one heel and right round, the staff along the floor: their feet go
            new Step { Name = "Ankle Reap", Dur = 0.64f, Next = 0.56f, Hits = new[] { Arc(0.15f, 0.36f, 40f, -320f, 128f, 18f, 10f, 0.3f, 0.35f) } },
            // a wheel in front of it: everyone it touches is hit again and again, and small shots go back
            new Step { Name = "Water Wheel", Dur = 0.90f, Next = 0.82f, Bats = new[] { 0.08f, 0.74f },
                Hits = new[] { Wheel(0, 4f), Wheel(1, 4f), Wheel(2, 4f), Wheel(3, 26f) } },
            // whirled over the head: they're drawn in, and the last turn comes down round them all
            new Step { Name = "Whirlpool", Dur = 1.16f, Next = 1.04f, Finisher = true, Pull = new[] { 0.18f, 0.62f, 74f }, Hits = new[] { Arc(0.70f, 0.90f, 30f, -330f, 148f, 44f, 62f, 0f, 0.6f) } },
        };
        static Hit Wheel(int i, float push) => Arc(0.16f + 0.14f * i, 0.17f + 0.14f * i, 30f, -30f, 126f, 9f, push);

        public static readonly Step[] Mountain =
        {
            // drawn back like a cue, and the whole body behind the end of it
            new Step { Name = "Ram", Dur = 0.56f, Next = 0.48f, Hits = new[] { Line(0.17f, 196f, 26f, 22f, 46f) } },
            // round the back and let out to its end
            new Step { Name = "Long Sweep", Dur = 0.78f, Next = 0.68f, Hits = new[] { Arc(0.20f, 0.46f, 50f, -310f, 172f, 30f, 34f) } },
            // over the head and down, and round and down again
            new Step { Name = "Double Fall", Dur = 0.94f, Next = 0.84f, Hits = new[] { Line(0.195f, 150f, 30f, 22f, 8f), Line(0.615f, 158f, 34f, 30f, 20f, 0f, 0.7f) } },
            // stood on its end, it grows as tall as a house; then it falls on them
            new Step { Name = "Heaven Pillar", Dur = 1.62f, Next = 1.44f, Finisher = true, Hits = new[] { Line(0.845f, 330f, 40f, 70f, 14f, 0.5f, 1f) } },
        };

        /// What changing stance does, by the stance it goes to: Floodgate into River, Pole Kick into Mountain.
        public static readonly Step[] Change =
        {
            // the staff turned across the body and run into them: the whole front goes back with it
            new Step { Name = "Floodgate", Dur = 0.94f, Next = 0.82f, Path = new KeyTrack("0 0,.17 -10,.24 30,.44 104,.52 110"), Holds = new[] { 0.06f, 0.52f }, Plow = new[] { 0.19f, 0.50f, 74f, 42f },
                Hits = new[] { Line(0.22f, 84f, 66f, 16f, 30f, 0f, 0.5f), Line(0.47f, 96f, 70f, 10f, 58f) } },
            // the staff planted, and both feet swung right round it
            new Step { Name = "Pole Kick", Dur = 1.04f, Next = 0.92f, Pole = Pole, Holds = new[] { 0.06f, 0.70f }, Air = 0.70f, Hits = new[] { Arc(KickFrom, KickFrom + KickTime, 180f, -180f, 126f, 30f, 64f, 0f, 0.4f) } },
        };

        public static int Code(int stance, int idx) => stance * 8 + idx;
        public static int StanceOf(int code) => code >= 8 ? 1 : 0;
        /// The step is the move of a stance change.
        public static bool IsChange(int code) => (code & 7) == Steps;

        /// The step a code (stance * 8 + index) plays, or null.
        public static Step StepOf(int code)
        {
            int i = code & 7, stance = StanceOf(code);
            if (code < 0 || code > 15 || i > Steps)
                return null;
            return i == Steps ? Change[stance] : (stance == 1 ? Mountain : River)[i];
        }

        /// How far round the pole (0-1) the Pole Kick's feet are, `u` of the way through its swing: slow, fast, slow.
        public static float Round(float u) => u * u * (3f - 2f * u);

        static BoMotion()
        {
            foreach (var all in new[] { River, Mountain, Change })
                foreach (var s in all)
                    foreach (var h in s.Hits)
                        s.Reach = Math.Max(s.Reach, h.Reach + s.Pole);
        }
    }
}
