using System;
using System.IO;

namespace Arena
{
    /// A laser beam, as a segment in world px with a half width at its thickest (a set laser's red line, RoomTraps.LaserBeam). It tapers to a
    /// point at both ends (`Lasers.Taper`). Live: it's on and hurts; off, Since is how long ago it went out and Warm (0-1) its flicker back on.
    public struct TrapBeam
    {
        public V2 A, B;
        public float Half;
        public bool Live;
        public float Since, Warm;
    }

    /// The set lasers' timing and shape (the Cell Editor's LASER, RoomTraps.cs): each goes off every so often (`Cycle`), sweeps over
    /// `SweepPeriod` or spins over `SpinPeriod`, and tapers at its ends. Look: Game/LaserLook.cs.
    public static class Lasers
    {
        public const float SweepPeriod = 4.4f, SpinPeriod = 7f;  // a sweeping laser's there-and-back, a spinning one's full turn (s)
        public const float BeamHalf = 6f;
        public const float HurtEvery = 0.7f;                     // a player touched by a beam is hurt at most this often
        public const float Cycle = 7f, Off = 2f, Warm = 0.7f;    // on for 5 s, off for 2 s (its last 0.7 s a harmless flicker)
        public const float TaperEnd = 0.3f;                      // the share of a beam's half length (from each end) that narrows to a point
        public static float Damage(int wave) => 10f + 0.6f * Math.Max(0, wave);

        /// A triangle wave, 0 to 1 and back over `period`.
        public static float Tri(float t, float period)
        {
            float k = MathX.Fmod(t, period) / period;
            return k < 0.5f ? k * 2f : 2f - k * 2f;
        }

        /// A beam's on/off state at clock time t, `phase` seconds ahead.
        public static TrapBeam Power(TrapBeam b, float t, float phase)
        {
            float k = MathX.Fmod(t + phase, Cycle), on = Cycle - Off;
            b.Live = k < on;
            b.Since = b.Live ? 0f : k - on;
            b.Warm = k > Cycle - Warm ? (k - (Cycle - Warm)) / Warm : 0f;
            return b;
        }

        /// A beam's width along it (s 0-1 from A to B) as a share of its thickest: full in the middle, curving to a point at each end.
        public static float Taper(float s)
        {
            float e = Math.Min(s, 1f - s) * 2f / TaperEnd;  // 0 at an end, 1 where the taper starts
            if (e >= 1f)
                return 1f;
            float u = 1f - Math.Max(0f, e);
            return 1f - u * u;
        }

        /// Whether a body of radius rad at p touches a live beam (its tapered shape: the thin tips hurt less far out).
        public static bool Touches(TrapBeam b, V2 p, float rad)
        {
            if (!b.Live)
                return false;
            V2 ab = b.B - b.A;
            float len2 = ab.X * ab.X + ab.Y * ab.Y;
            float s = len2 > 0f ? Math.Max(0f, Math.Min(1f, ((p.X - b.A.X) * ab.X + (p.Y - b.A.Y) * ab.Y) / len2)) : 0f;
            return p.DistanceToSegment(b.A, b.B) < b.Half * Taper(s) + rad;
        }
    }

    public partial class Game
    {
        float trapClockOffset;  // a client's clock minus the host's (set from the snapshot and Msg.ExpandState)

        /// The room traps' clock (spike plates, set lasers): the host's, kept on every machine (a client's own clock plus the offset the
        /// last snapshot or map message gave it).
        public float TrapClock => IsHost ? hostClock : AnimT + trapClockOffset;

        void WriteTrapClock(BinaryWriter w) => w.Write(hostClock);

        void ReadTrapClock(BinaryReader r)
        {
            float host = r.ReadSingle();
            if (!IsHost)
                trapClockOffset = host - AnimT;
        }
    }
}
