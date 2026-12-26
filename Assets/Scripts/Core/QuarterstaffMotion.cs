using System;

namespace Arena
{
    /// The Quarterstaff's chain and Lighthouse as motion (Docs/Mockups/quarterstaff-combo.html): key poses for the lantern head,
    /// timed from the click. The host times each step's hit from these numbers (Quarterstaff.cs) and each screen draws the pose
    /// from them (Game/QuarterstaffLook.cs), so the lantern is where the hits say.
    ///   1 Sweep          a wide swing across the front, right to left (clockwise side to anticlockwise side)
    ///   2 Return Sweep   back the other way, a little wider and further out
    ///   3 Lantern Slam   the staff heaved overhead, held a beat, then brought down lantern first in front of you
    /// A pose is the lantern's angle off the aim (positive turns clockwise on screen), its distance from the body's centre in px
    /// at the base reach (ReachBase), Lift (0 level, 1 raised overhead: the shaft foreshortens and the lantern rises off the
    /// floor) and the shoulders' twist.
    public static class QuarterstaffMotion
    {
        public struct Pose { public float Ha, Hr, Lift, Tw; }

        internal struct Key { public float T; public Pose P; public byte E; }  // E: 0 ease in-out, 1 ease out, 2 linear, 3 ease in (the slam's fall)

        public class Step
        {
            public string Name;
            public float Dur;          // seconds the move plays
            public float Next;         // the share of Dur after which the next press counts (1: the chain ends here)
            public float Hot0, Hot1;   // the shares of Dur when the lantern can hit (its trail is drawn)
            public float Land;         // the share of Dur when the host's swing lands: as the staff crosses the aim
            internal Key[] Keys;
            internal Pose Entry, Exit;
        }

        public const float ReachBase = 120f, Recover = 0.32f, Length = 158f;  // the weapon's base reach; back to the ready pose over Recover; the shaft, rear tip to lantern

        public static readonly Pose Ready = P(0.38f, 104f);

        static Pose P(float ha, float hr, float lift = 0f, float tw = 0f) => new Pose { Ha = ha, Hr = hr, Lift = lift, Tw = tw };
        static Key K(float t, Pose p, byte e = 0) => new Key { T = t, P = p, E = e };

        public static readonly Step[] Steps =
        {
            new Step { Name = "Sweep", Dur = 0.4f, Next = 0.9f, Hot0 = 0.24f, Hot1 = 0.66f, Land = 0.3f, Keys = new[] {
                K(0.22f, P(1.4f, 92f, 0.08f, 0.34f)), K(0.64f, P(-1.18f, 124f, 0f, -0.3f), 1), K(1f, P(-1.32f, 112f, 0f, -0.24f), 1) } },
            new Step { Name = "Return Sweep", Dur = 0.4f, Next = 0.9f, Hot0 = 0.22f, Hot1 = 0.66f, Land = 0.28f, Keys = new[] {
                K(0.2f, P(-1.48f, 98f, 0.08f, -0.36f)), K(0.64f, P(1.32f, 134f, 0f, 0.32f), 1), K(1f, P(1.44f, 118f, 0f, 0.26f), 1) } },
            new Step { Name = "Lantern Slam", Dur = 0.8f, Next = 1f, Hot0 = 0.5f, Hot1 = 0.62f, Land = 0.56f, Keys = new[] {
                K(0.2f, P(0.95f, 84f, 0.45f, 0.24f)), K(0.44f, P(0.04f, 60f, 1f, -0.06f), 1), K(0.5f, P(0f, 58f, 1f, -0.08f)),
                K(0.56f, P(0f, 100f, 0f, 0.04f), 3), K(0.78f, P(0f, 100f, 0f, 0.02f), 1), K(1f, P(0.1f, 102f, 0f, 0f), 1) } },
        };

        /// The Lighthouse: the staff swung up and planted upright, the lantern held high and turned along the beam.
        public static readonly Pose Planted = P(0f, 34f, 1f, 0f);

        static QuarterstaffMotion()
        {
            Pose prev = Ready;
            foreach (var s in Steps)
            {
                s.Entry = prev;
                s.Exit = s.Keys[s.Keys.Length - 1].P;
                prev = s.Exit;
            }
            Steps[0].Entry = Ready;
        }

        static float C01(float v) => v < 0f ? 0f : (v > 1f ? 1f : v);
        public static float Ease(byte e, float t)
        {
            t = C01(t);
            if (e == 1) { float m = 1f - t; return 1f - m * m * m; }
            if (e == 2) return t;
            if (e == 3) return t * t * t;
            return t < 0.5f ? 2f * t * t : 1f - (float)Math.Pow(-2f * t + 2f, 2) / 2f;
        }

        public static Pose Mix(Pose a, Pose b, float t) => new Pose
        {
            Ha = MathX.Lerp(a.Ha, b.Ha, t), Hr = MathX.Lerp(a.Hr, b.Hr, t), Lift = MathX.Lerp(a.Lift, b.Lift, t), Tw = MathX.Lerp(a.Tw, b.Tw, t)
        };

        /// The pose `c` seconds into a step: its keys, then back to the ready over Recover once it ends.
        public static Pose At(Step s, float c)
        {
            if (c >= s.Dur)
                return Mix(s.Exit, Ready, Ease(0, (c - s.Dur) / Recover));
            float k = C01(c / s.Dur), t0 = 0f;
            Pose from = s.Entry;
            foreach (var key in s.Keys)
            {
                if (k <= key.T)
                    return Mix(from, key.P, Ease(key.E, (k - t0) / Math.Max(0.0001f, key.T - t0)));
                t0 = key.T;
                from = key.P;
            }
            return from;
        }

        /// The Lighthouse's pose `c` seconds in: the swing up to the plant, held while the beam burns, back to the ready.
        public static Pose BeamAt(float c, float plant, float hold, float recover)
        {
            if (c < plant)
                return Mix(Ready, Planted, Ease(1, c / plant));
            if (c < plant + hold)
                return Planted;
            return Mix(Planted, Ready, Ease(0, (c - plant - hold) / recover));
        }

        /// Where the lantern is for a pose, around `o` facing `aim`, for a swing reaching `reach` px (on the floor: the look
        /// lifts it by Lift).
        public static V2 Head(V2 o, float aim, Pose m, float reach) => o + V2.FromAngle(aim + m.Ha) * (m.Hr * reach / ReachBase);

        /// The chain step (1 to 3) out of a player's replicated Combo byte (the high bits count swings).
        public static int StepOf(int combo) => combo & 7;
    }
}
