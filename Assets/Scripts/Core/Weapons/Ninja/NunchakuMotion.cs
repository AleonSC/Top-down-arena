using System;

namespace Arena
{
    /// The Nunchaku's moves in time (Docs/NunchakuRework.md): when each one's hits land, how far it carries you, when you're off the floor, where its wheels turn
    /// shots round. The host lands the hits from it (Nunchaku.cs) and your own game moves you by it; both chucks' poses are Game/NunchakuArms.cs, on the same seconds.
    ///   Storm (stance 0): Double Snap, Coil, Drumroll, Thunderclap (finisher): up close and fast.
    ///   Windmill (stance 1): Buzzsaw, Gate, Crosswind, Long Link (finisher): both chucks spin as wheels, and small enemy shots that meet one go back.
    ///   The stance change's own move (Change, the step after a chain's last): Rotor into the Windmill, Hammerfall into the Storm.
    public static class NunchakuMotion
    {
        public enum Kind : byte { Line, Arc, Ring }

        /// One hit, `At` s after the press. Line: Reach long, Wide to either side. Arc: Reach out, Wide degrees across. Ring: Reach round a point Ahead of you.
        public struct Hit
        {
            public Kind K;
            public float At, Reach, Wide, Ahead;
            public float Mult;                 // damage against the weapon's Damage
            public float Knock, Stun, Launch;  // px shoved, s stunned (not bosses), s thrown up (Launch.cs)
            public bool Heavy;
        }

        /// Where shots are turned round: a circle X ahead of you and Y to your right.
        public struct Wheel { public float X, Y, R; }
        /// The wheels of a stretch of a move, until `To` s.
        public struct Guard { public float To; public Wheel[] Wheels; }

        public class Step
        {
            public string Name;
            public float Dur, Next;              // s it plays; when the next press counts
            public bool Finisher;
            public Hit[] Hits;
            public float WalkFrom, WalkTo, Walk; // it carries you this far along the aim, between these
            public float AirFrom, AirTo;         // off the floor: nothing touches you
            public float PullFrom, PullTo;       // it drags them in
            public Guard[] Bats = new Guard[0];  // the Windmill's: its wheels, one stretch after another (the resting pair after the last)
            public float Tail = 0.5f;            // s its effect is seen past its end
        }

        static Hit Line(float at, float reach, float half, float mult, float knock = 0f, float stun = 0f, bool heavy = false) =>
            new Hit { K = Kind.Line, At = at, Reach = reach, Wide = half, Mult = mult, Knock = knock, Stun = stun, Heavy = heavy };
        static Hit Arc(float at, float reach, float deg, float mult, float knock = 0f, float stun = 0f, float launch = 0f, bool heavy = false) =>
            new Hit { K = Kind.Arc, At = at, Reach = reach, Wide = deg, Mult = mult, Knock = knock, Stun = stun, Launch = launch, Heavy = heavy };
        static Hit Ring(float at, float ahead, float r, float mult, float knock = 0f, float stun = 0f, float launch = 0f, bool heavy = false) =>
            new Hit { K = Kind.Ring, At = at, Ahead = ahead, Reach = r, Mult = mult, Knock = knock, Stun = stun, Launch = launch, Heavy = heavy };
        static Wheel W(float x, float y, float r) => new Wheel { X = x, Y = y, R = r };
        static Guard G(float to, params Wheel[] wheels) => new Guard { To = to, Wheels = wheels };

        static readonly Wheel RestR = W(20f, 15f, 46f), RestL = W(20f, -15f, 46f);
        /// The pair at rest, one at each side in front of you.
        public static readonly Wheel[] Rest = { RestR, RestL };

        public static readonly Step[] Storm =
        {
            // right, left, each cracked straight out on its chain
            new Step { Name = "Double Snap", Dur = 0.54f, Next = 0.36f, WalkFrom = 0.05f, WalkTo = 0.14f, Walk = 10f, Hits = new[] { Line(0.16f, 118f, 22f, 1f), Line(0.30f, 118f, 22f, 1f) } },
            // wrapped round your own body, and all of it unwound
            new Step { Name = "Coil", Dur = 0.7f, Next = 0.48f, Hits = new[] { Arc(0.31f, 128f, 360f, 1.8f, 30f) } },
            // overhand, six beats down, walking over them
            new Step { Name = "Drumroll", Dur = 0.92f, Next = 0.76f, WalkFrom = 0.1f, WalkTo = 0.7f, Walk = 46f, Hits = new[]
            {
                Line(0.2f, 105f, 28f, 0.5f, 2f), Line(0.3f, 105f, 28f, 0.5f, 2f), Line(0.4f, 105f, 28f, 0.5f, 2f), Line(0.5f, 105f, 28f, 0.5f, 2f), Line(0.6f, 105f, 28f, 0.5f, 2f),
                Line(0.7f, 105f, 30f, 1.1f, 24f, heavy: true),
            } },
            // both brought together from the sides on whoever is between them
            new Step { Name = "Thunderclap", Dur = 1.04f, Next = 0.86f, Finisher = true, WalkFrom = 0.16f, WalkTo = 0.4f, Walk = 22f, Hits = new[] { Arc(0.41f, 175f, 96f, 4.1f, 34f, 0.8f, 0.45f, true) } },
        };

        public static readonly Step[] Windmill =
        {
            // the right wheel stood up and leaned into them; the left keeps its side
            new Step { Name = "Buzzsaw", Dur = 0.62f, Next = 0.44f, WalkFrom = 0.06f, WalkTo = 0.2f, Walk = 34f,
                Hits = new[] { Line(0.2f, 112f, 24f, 0.5f, 2f), Line(0.27f, 112f, 24f, 0.5f, 2f), Line(0.34f, 112f, 24f, 0.5f, 2f), Line(0.42f, 112f, 24f, 0.7f, 26f) },
                Bats = new[] { G(0.14f, RestR, RestL), G(0.48f, W(44f, 6f, 46f), RestL) } },
            // the wheels run into each other, and burst apart
            new Step { Name = "Gate", Dur = 0.64f, Next = 0.44f, Hits = new[] { Arc(0.25f, 122f, 170f, 1f, 92f) }, Bats = new[] { G(0.22f, W(22f, 0f, 48f)), G(0.42f, W(50f, 0f, 74f)) } },
            // laid flat and twice round: the wind drags them in
            new Step { Name = "Crosswind", Dur = 1f, Next = 0.8f, PullFrom = 0.2f, PullTo = 0.74f, Hits = new[] { Ring(0.28f, 0f, 145f, 0.6f, 0.1f), Ring(0.5f, 0f, 145f, 0.6f, 0.1f), Ring(0.72f, 0f, 145f, 0.7f, 0.1f) },
                Bats = new[] { G(0.12f, RestR, RestL), G(0.84f, W(0f, 0f, 78f)) } },
            // hooked end to end, once round overhead, and the whole length brought down: the one opening in the guard
            new Step { Name = "Long Link", Dur = 1.24f, Next = 1.02f, Finisher = true, Hits = new[] { Line(0.63f, 262f, 30f, 3f, 20f, 0.8f, true) }, Bats = new[] { G(0.54f, W(0f, 0f, 84f)), G(1f) } },
        };

        /// What changing stance does, by the stance it goes to.
        public static readonly Step[] Change =
        {
            // straight up off the wheels, and both brought down out of it
            new Step { Name = "Hammerfall", Dur = 1.06f, Next = 0.82f, WalkFrom = 0.3f, WalkTo = 0.54f, Walk = 30f, AirFrom = 0.14f, AirTo = 0.56f, Hits = new[] { Ring(0.56f, 52f, 122f, 1.8f, 40f, 0.6f, 0.3f, true) } },
            // both overhead like a helicopter's blades: up, over them, and down on the other side
            new Step { Name = "Rotor", Dur = 1.04f, Next = 0.82f, WalkFrom = 0.14f, WalkTo = 0.72f, Walk = 112f, AirFrom = 0.12f, AirTo = 0.76f, Hits = new[] { Ring(0.74f, 0f, 116f, 1.1f, 42f, heavy: true) },
                Bats = new[] { G(0.74f, W(0f, 0f, 78f)) } },
        };

        public const int Steps = 4;  // a chain's length, in both stances; the code after its last is the change into that stance
        public static int Code(int stance, int idx) => stance * 8 + idx;
        public static int StanceOf(int code) => code >= 8 ? 1 : 0;
        public static bool IsChange(int code) => (code & 7) == Steps;

        /// The step a code (stance * 8 + index) plays, or null.
        public static Step StepOf(int code)
        {
            int i = code & 7, stance = StanceOf(code);
            if (code < 0 || code > 15 || i > Steps)
                return null;
            return i == Steps ? Change[stance] : (stance == 1 ? Windmill : Storm)[i];
        }

        /// The wheels `c` s into a step (null: the pair at rest): none of them while the guard is open.
        public static Wheel[] WheelsAt(Step s, float c)
        {
            if (s != null)
                foreach (var g in s.Bats)
                    if (c < g.To)
                        return g.Wheels;
            return Rest;
        }

        public static bool InAir(Step s, float c) => c >= s.AirFrom && c < s.AirTo;
    }
}
