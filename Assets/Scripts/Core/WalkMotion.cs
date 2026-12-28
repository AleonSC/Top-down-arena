using System;

namespace Arena
{
    /// How a figure on two legs walks: each foot is put down, stays exactly where it landed while the body goes over it, then is picked up behind and
    /// swung ahead to the next place. The steps go by the ground covered, so a foot on the floor never slides, whichever way it goes and faces:
    ///   moving    the longer its steps the faster it goes (StepLength); from a walk's pace up both feet leave the floor between steps
    ///   sideways  its legs turn part of the way toward where it's going (Legs), backward the other way round
    ///   stopping  the foot in the air comes down and the feet step back under it, one after the other
    ///   turning   standing, the feet stay as they are until it has turned well past them, then step round after it
    ///   dashing   both feet are off the floor (`flying`)
    ///   floating  no steps at all: Pace and Heading follow its drift, which picks up and dies away softly (Float, in place of Update)
    /// Drawing only: each screen keeps its own, a player each (Game/Footsteps.cs), and the step's sound, dust and floor pulse go with Landed.
    /// Lengths are in the figure's units (about 50 tall), but for the feet's places: px from the body, along the arena's axes.
    public sealed class WalkMotion
    {
        public const float Ahead = 9f, Behind = 14f;             // a foot lands this far ahead of the hips and is picked up this far behind them
        public const float StepShort = 14f, StepTime = 0.167f;   // a step covers StepShort and StepTime s of its pace
        public const float LegsTurn = 0.6f, LegsMost = 1.05f;    // how much of the way its legs turn toward where it's going, and at most (radians)
        public const float Splay = 0.1f;                         // each foot's toes, outward
        const float RunFrom = 70f, RunFull = 270f;               // a pace (units a second) that begins to be a run, and a full one
        const float StandOff = 3.5f, StandTurn = 0.5f, StandHop = 1.15f;  // standing, a foot this far off its place, or turned this much from it, steps back to it; this much, both at once
        const float StopTime = 0.045f, SetTime = 0.12f, StandTime = 0.16f;  // s: still for so long is standing; a foot in the air then comes down; a step on the spot

        public readonly V2[] Foot = new V2[2];        // each foot's place, px from the body: 0 its left, 1 its right
        public readonly float[] Toes = new float[2];  // the way each points (radians)
        public readonly float[] Up = new float[2];    // how high its ankle is above where it stands
        public readonly float[] Heel = new float[2];  // its toes down by this much (radians), its heel up
        public readonly bool[] Down = { true, true };
        public readonly V2[] Stand = { new V2(-0.4f, -5.8f), new V2(-0.4f, 5.8f) };  // where each stands (ahead, to its right)
        public readonly float[] Turn = new float[2];  // and how far each is turned from the way it faces, standing (radians, to its right)

        public float Pace;         // units a second
        public float Heading;      // the way it's going (radians)
        public float Legs;         // how far its legs are turned from the way it faces
        public float Swing, Rise;  // -1 to 1, 1 with its right foot furthest ahead; 0 to 1, 1 between two steps, 0 with its weight on a foot
        public float Run;          // 0 a walk, 1 a full run
        public float Going;        // 0 standing, 1 moving
        public bool Moving;
        public float Glide;        // 0 its own stride, 1 short, low, quick steps (a gun kept steady on the move)
        public int Landed;         // the feet (bits) whose step ended in the last Update; none of those on the spot

        readonly V2[] from = new V2[2];
        readonly float[] u = new float[2], span = new float[2], fromUp = new float[2], fromHeel = new float[2], fromToes = new float[2], time = new float[2];
        float cycle, still = 9f;
        bool started, flew, back, floated;
        V2 drift;                                // floating: the way it goes, units a second
        const float FloatEase = 7f;

        public static float StepLength(float pace) => StepShort + StepTime * pace;

        /// How much of its two steps a foot spends on the floor.
        public static float Share(float pace) => Math.Min(0.6f, (Ahead + Behind) / (2f * StepLength(pace)));

        float Stride(float pace) => StepLength(pace) * (1f - 0.34f * Glide);
        float OnFloor(float pace) => Glide <= 0f ? Share(pace) : Math.Min(0.6f, (Ahead + Behind) / (2f * Stride(pace)));

        static float C01(float v) => v < 0f ? 0f : v > 1f ? 1f : v;
        static float Sin(float v) => (float)Math.Sin(v);
        static float Cos(float v) => (float)Math.Cos(v);
        static float Soft(float v) { v = C01(v); return v * v * (3f - 2f * v); }
        static float Ease(float rate, float dt) => 1f - (float)Math.Exp(-rate * dt);
        static float Part(float v) => v - (float)Math.Floor(v);

        /// How far foot `i` is through its two steps: on the floor up to Share, then in the air.
        float At(int i) => Part(cycle + i * 0.5f);

        /// Its place in its two steps (Swing is this turn's sine), and the ground they cover, in units.
        public float Cycle => cycle - OnFloor(Pace) * 0.5f;
        public float Round => 2f * Stride(Pace);

        /// Standing, facing `face`, its feet in their places.
        public void Reset(float face, float unit)
        {
            for (int i = 0; i < 2; i++)
            {
                Foot[i] = Place(i, face, 1f, 1f) * unit;
                Toes[i] = face + (i == 0 ? -Splay : Splay) + Turn[i];
                Up[i] = Heel[i] = 0f;
                Down[i] = true;
            }
            Pace = Legs = Swing = Rise = Run = Going = 0f;
            Moving = flew = back = false;
            still = 9f;
            Landed = 0;
            started = true;
        }

        /// A foot's place under a body whose legs face `way`: how far ahead and to the side it stands, times `far` and `wide`.
        V2 Place(int i, float way, float far, float wide)
        {
            V2 ahead = V2.FromAngle(way), side = new V2(-ahead.Y, ahead.X);
            return ahead * (Stand[i].X * far) + side * (Stand[i].Y * wide);
        }

        /// One frame: the body went `d` px (`dt` s), faces `face`, a unit is `unit` px. `flying`: dashing, its feet off the floor.
        public void Update(V2 d, float face, float unit, float dt, bool flying = false)
        {
            Landed = 0;
            floated = false;
            if (!started)
                Reset(face, unit);
            if (dt <= 0f || unit <= 0f)
                return;
            float went = d.Length / unit, pace = went / dt;
            Pace += (pace - Pace) * Ease(20f, dt);
            still = pace < 8f ? still + dt : 0f;
            bool was = Moving;
            Moving = !flying && still < StopTime && Pace > 10f;
            if (Moving && pace >= 8f)
            {
                float way = d.Angle, turn = MathX.WrapPi(way - Heading);
                if (!was || flew || Math.Abs(turn) > 1.9f)  // (setting off, or right round)
                {
                    Heading = way;
                    if (Down[0] || Down[1])
                        SetOff(FirstFoot(V2.FromAngle(way), unit, face));
                    else
                        Regroup();
                }
                else
                    Heading += turn * Ease(16f, dt);
            }
            flew = flying;
            Going += ((Moving ? 1f : 0f) - Going) * Ease(20f, dt);
            Run = C01((Pace - RunFrom) / (RunFull - RunFrom));

            // The legs turn toward where it's going, or away from it going backward; standing, they stay with the feet
            float legs;
            if (Moving || flying)
            {
                float off = MathX.WrapPi((flying && pace > 8f ? d.Angle : Heading) - face);
                back = Math.Abs(off) > (back ? 1.45f : 1.9f);
                legs = (back ? MathX.WrapPi(off - MathX.Pi) : off) * LegsTurn;
                legs = Math.Max(-LegsMost, Math.Min(LegsMost, legs));
            }
            else
            {
                float off = 0.5f * (MathX.WrapPi(Toes[0] + Splay - face) + MathX.WrapPi(Toes[1] - Splay - face));
                legs = Math.Max(-0.8f, Math.Min(0.8f, off));
            }
            Legs += (legs - Legs) * Ease(Moving ? 12f : 25f, dt);

            float share = OnFloor(Pace), round = 2f * Stride(Pace), more = Moving ? went / round : 0f, ground = share * round, wide = 1f - 0.3f * Run * Going;
            cycle = Part(cycle + more);
            V2 dir = V2.FromAngle(Heading);
            for (int i = 0; i < 2; i++)
            {
                float s = i == 0 ? -1f : 1f, facing = Moving || flying ? face + Legs : face, toes = facing + s * Splay + (Moving || flying ? 0f : Turn[i]);
                V2 stand = Place(i, face, 1f, 1f), run = Place(i, face + Legs, 0.2f, wide), to = stand + (run - stand) * Going;
                if (Down[i])
                {
                    Foot[i] -= d;
                    V2 off = Foot[i] * (1f / unit) - to;
                    float at = At(i), turned = Math.Abs(MathX.WrapPi(Toes[i] - toes));
                    if (flying)
                        PickUp(i, SetTime);
                    else if (Moving)
                    {
                        float c = Math.Max(0f, Cos(Heading - Toes[i]));  // (going forward its heel comes up as it pushes off)
                        Heel[i] = Math.Max(Heel[i] * (1f - Ease(20f, dt)), (0.45f + 0.4f * Run) * (1f - 0.6f * Glide) * c * Soft((at / share - 0.5f) * 2f));
                        if (at < 0.9f && at >= share * (1f - 0.28f * Math.Max(0f, -Cos(Heading - Toes[i]))))  // (sooner going backward: it isn't left out in front)
                            PickUp(i, SetTime);
                        else if (off.Length > Behind * 1.4f && off.Dot(dir) < 0f)
                            SetOff(i);  // (left behind)
                    }
                    else
                    {
                        Heel[i] *= 1f - Ease(20f, dt);
                        bool worst = off.Length + 6f * turned >= (Foot[1 - i] * (1f / unit) - Place(1 - i, face, 1f, 1f)).Length + 6f * Math.Abs(MathX.WrapPi(Toes[1 - i] - face - Turn[1 - i] + s * Splay)) - 0.01f;
                        if ((off.Length > StandOff || turned > StandTurn) && (turned > StandHop || Down[1 - i] && worst))
                            PickUp(i, StandTime);
                    }
                    if (Down[i] || !flying)
                        continue;  // (picked up this frame, it moves from the next)
                }
                if (flying)
                {
                    V2 trail = (to - dir * 3f + V2.FromAngle(face + Legs) * (s * 5f)) * unit;  // (one knee ahead, one behind)
                    Foot[i] += (trail - Foot[i]) * Ease(25f, dt);
                    Up[i] += (5f - Up[i]) * Ease(25f, dt);
                    Heel[i] += (0.3f - Heel[i]) * Ease(25f, dt);
                    Toes[i] += MathX.WrapPi(toes - Toes[i]) * Ease(25f, dt);
                    PickUp(i, SetTime);
                    continue;
                }
                u[i] = Math.Min(1f, u[i] + (Moving ? Math.Min(more / span[i], dt / 0.06f) : dt / time[i]));
                float k = u[i], left = 1f - k;
                if (Moving)
                    to += dir * (ground * Ahead / (Ahead + Behind) * Going);
                // Along the floor: its own speed to begin and end with, a little past its place and back onto it. On the spot: round with the body.
                float e = k * k * (3f - 2f * k) - 0.8f * Going * (1f - 0.5f * Math.Max(0f, -Cos(Heading - toes))) * (k * (1f - k) * (1f - 2f * k)), round2 = MathX.WrapPi(toes - fromToes[i]) * (1f - Going);
                V2 a = from[i] * (1f / unit), b = to.Rotated(-round2);
                V2 rel = (a + (b - a) * e).Rotated(round2 * e);
                float cross = dir.Dot(V2.FromAngle(face + Legs + s * MathX.Pi * 0.5f));  // (its own side's way: less than 0, it has to pass the other foot)
                if (cross < 0f)
                    rel += V2.FromAngle(face + Legs) * (4f * cross * Going * Sin(MathX.Pi * k));
                Foot[i] = rel * unit;
                float fwd = Cos(Heading - toes) * Going, high = Going > 0.5f ? (3.4f + 4.6f * Run) * (1f - 0.55f * Glide) * (1f - 0.45f * Math.Max(0f, -fwd)) : 1.6f + 0.12f * (b - a).Length;  // (backward it isn't kicked up)
                Up[i] = fromUp[i] * left * left + high * Sin(MathX.Pi * (float)Math.Pow(k, 0.72f));
                Heel[i] = fromHeel[i] * Cos(MathX.Pi * 0.5f * Math.Min(1f, k / 0.7f)) + Math.Max(0f, fwd) * (0.35f * Run * (1f - 0.7f * Glide) * Sin(MathX.Pi * Math.Min(1f, k / 0.55f)) - 0.26f * Sin(MathX.Pi * C01((k - 0.6f) / 0.4f)))
                    + Math.Max(0f, -fwd) * 0.25f * Sin(MathX.Pi * k);
                Toes[i] = fromToes[i] + MathX.WrapPi(toes - fromToes[i]) * Soft(k * 1.25f);
                if (k < 1f)
                    continue;
                Down[i] = true;
                Up[i] = Heel[i] = 0f;
                if (Moving)
                    Landed |= 1 << i;
            }

            float on = MathX.Tau * (cycle - share * 0.5f), ease = Ease(60f, dt);
            Swing += (Sin(on) * Going - Swing) * ease;
            Rise += ((0.5f - 0.5f * Cos(2f * on)) * Going - Rise) * ease;
        }

        /// One frame of a body that floats (as Update's): its feet hang off the floor under it and never land.
        public void Float(V2 d, float face, float unit, float dt)
        {
            Landed = 0;
            if (!started)
                Reset(face, unit);
            if (dt <= 0f || unit <= 0f)
                return;
            if (!floated)
                drift = V2.FromAngle(Heading) * Pace;
            floated = flew = true;
            drift += (d * (1f / (unit * dt)) - drift) * Ease(FloatEase, dt);
            Pace = drift.Length;
            if (Pace > 1f)
                Heading = drift.Angle;
            Moving = false;
            Run = 0f;
            float soft = Ease(25f, dt);
            Legs -= Legs * soft; Swing -= Swing * soft; Rise -= Rise * soft; Going -= Going * soft;
            for (int i = 0; i < 2; i++)
            {
                Foot[i] += (Place(i, face, 1f, 1f) * unit - Foot[i]) * soft;
                Up[i] += (5f - Up[i]) * soft;
                Heel[i] += (0.3f - Heel[i]) * soft;
                Toes[i] += MathX.WrapPi(face + (i == 0 ? -Splay : Splay) - Toes[i]) * soft;
                PickUp(i, SetTime);  // (walking again, it steps down from here)
            }
        }

        void PickUp(int i, float s)
        {
            Down[i] = false;
            u[i] = 0f;
            span[i] = Math.Max(0.08f, 1f - At(i));
            from[i] = Foot[i];
            fromUp[i] = Up[i];
            fromHeel[i] = Heel[i];
            fromToes[i] = Toes[i];
            time[i] = s;
        }

        /// Foot `i` steps out now, the other one under the body.
        void SetOff(int i)
        {
            cycle = Part(OnFloor(Pace) * 0.5f + 0.5f - i * 0.5f);
            PickUp(i, SetTime);
        }

        /// Both feet are in the air and go another way from here: the one nearer the floor lands soon, the other steps on.
        void Regroup()
        {
            int i = u[0] < u[1] ? 0 : 1;
            cycle = Part(0.35f - i * 0.5f);
            PickUp(i, SetTime);
            PickUp(1 - i, SetTime);
        }

        /// The foot to set off with: one already in the air, the one on that side going sideways, or the one behind.
        int FirstFoot(V2 way, float unit, float face)
        {
            if (Down[0] != Down[1])
                return Down[0] ? 1 : 0;
            float side = way.Dot(V2.FromAngle(face + MathX.Pi * 0.5f));
            if (Math.Abs(side) > 0.7f)
                return side > 0f ? 1 : 0;
            return Foot[0].Dot(way) - Foot[1].Dot(way) < -1f * unit ? 0 : 1;
        }
    }
}
