using UnityEngine;

namespace Arena
{
    /// A set laser's beam (Core/Lasers.cs, RoomTrapLook.cs): red with a white core, tapering to points at both ends. Off, it snaps thin and
    /// leaves a faint ghost of its path, then flickers back as a thread before it's live again.
    public partial class ArenaApp
    {
        static readonly Rgba LaserRed = new Rgba(1f, 0.23f, 0.31f);

        const float BeamCollapse = 0.18f;  // how long a beam takes to snap thin when it goes off (s)

        void DrawLaserBeam(TrapBeam b, float t, int i, float pulse)
        {
            if (b.Live)
            {
                DrawTaperedBeam(b, b.Half * 2.1f, LaserRed.WithAlpha(0.16f * pulse));
                DrawTaperedBeam(b, b.Half * 1.1f, LaserRed.WithAlpha(0.5f * pulse));
                DrawTaperedBeam(b, b.Half * 0.45f, new Rgba(1f, 0.92f, 0.94f, 0.95f));
                return;
            }
            Line(b.A, b.B, 1.5f, LaserRed.WithAlpha(0.13f));  // the ghost of its path while it's off
            if (b.Since < BeamCollapse)
            {
                float k = 1f - b.Since / BeamCollapse;
                DrawTaperedBeam(b, b.Half * 1.1f * k, LaserRed.WithAlpha(0.5f * k));
                DrawTaperedBeam(b, b.Half * 0.45f * k, new Rgba(1f, 0.92f, 0.94f, k));
            }
            else if (b.Warm > 0f)
            {
                // warming up: a thread that flickers on more and more often, a hint of glow round it
                float flick = Mathf.Sin(t * 47f + i * 2.3f) + Mathf.Sin(t * 29f + i * 1.1f);
                if (flick > 1.6f - 2.6f * b.Warm)
                {
                    DrawTaperedBeam(b, b.Half * 0.9f * b.Warm, LaserRed.WithAlpha(0.25f * b.Warm));
                    DrawTaperedBeam(b, 1.2f + 0.8f * b.Warm, new Rgba(1f, 0.85f, 0.88f, 0.4f + 0.5f * b.Warm));
                }
            }
        }

        /// One layer of a beam: a spindle half-width `half` at its thickest, narrowing to a point at each end (Lasers.Taper).
        void DrawTaperedBeam(TrapBeam b, float half, Rgba col)
        {
            if (half <= 0.05f)
                return;
            const int Steps = 14;
            V2 d = b.B - b.A;
            float len = d.Length;
            if (len < 1f)
                return;
            V2 n = new V2(-d.Y / len, d.X / len);
            SetColor(col);
            V2 p0 = b.A;
            float w0 = 0f;
            for (int k = 1; k <= Steps; k++)
            {
                float s = k / (float)Steps;
                V2 p1 = b.A + d * s;
                float w1 = half * Lasers.Taper(s);
                Quad(p0 + n * w0, p1 + n * w1, p1 - n * w1, p0 - n * w0);
                p0 = p1;
                w0 = w1;
            }
        }
    }
}
