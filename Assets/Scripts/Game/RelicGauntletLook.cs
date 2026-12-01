using UnityEngine;

namespace Arena
{
    /// The Relic Gauntlet's lasers (RelicGauntlet.cs, Docs/MysteryDoors.md): red beams with a white core tapering to points at both ends, the rail slots
    /// they sweep along the walls with their emitters, and the spinner's hub. Off, a beam snaps thin and leaves a faint ghost of its path, then
    /// flickers back as a thread before it's live again. Pits and turrets are drawn by their own looks. Hidden while the room is dark.
    public partial class ArenaApp
    {
        static readonly Rgba LaserRed = new Rgba(1f, 0.23f, 0.31f);
        readonly System.Collections.Generic.List<RelicBeam> laserBuf = new System.Collections.Generic.List<RelicBeam>();

        void DrawRelicGauntlets(float t)
        {
            if (!game.ExpandingOn)
                return;
            foreach (var r in game.RelicGauntletRooms())
            {
                V2 mid = new V2((r.X + r.X1) * 0.5f, (r.Y + r.Y1) * 0.5f);
                if (game.FogHidesStill(mid))
                    continue;
                // rail slots along both walls of the near cell, and the hazard cells' warning chevrons at the floor's seams
                for (int side = 0; side < 2; side++)
                    Line(RelicGauntlet.ToWorld(r, 90f, side * 600f + (side == 0 ? 3f : -3f)), RelicGauntlet.ToWorld(r, 510f, side * 600f + (side == 0 ? 3f : -3f)), 3f, LaserRed.WithAlpha(0.35f));
                laserBuf.Clear();
                RelicGauntlet.Beams(r, game.RelicGauntletClock, laserBuf);
                bool spinLive = laserBuf.Count > 2 && laserBuf[2].Live;
                V2 hub = RelicGauntlet.Hub(r);
                Circle(hub, 22f, new Rgba(0.08f, 0.1f, 0.14f, 0.95f), 20);
                Arc(hub, 24f, 3f, LaserRed.WithAlpha(spinLive ? 0.9f : 0.35f), 20);
                Arc(hub, RelicGauntlet.SpinArm, 2f, LaserRed.WithAlpha(0.08f), 48);
                float pulse = 0.85f + 0.15f * Mathf.Sin(t * 18f);
                for (int i = 0; i < laserBuf.Count; i++)
                    DrawGauntletBeam(laserBuf[i], t, i, pulse);
            }
        }

        const float BeamCollapse = 0.18f;  // how long a beam takes to snap thin when it goes off (s)

        void DrawGauntletBeam(RelicBeam b, float t, int i, float pulse)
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

        /// One layer of a beam: a spindle half-width `half` at its thickest, narrowing to a point at each end (RelicGauntlet.Taper).
        void DrawTaperedBeam(RelicBeam b, float half, Rgba col)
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
                float w1 = half * RelicGauntlet.Taper(s);
                Quad(p0 + n * w0, p1 + n * w1, p1 - n * w1, p0 - n * w0);
                p0 = p1;
                w0 = w1;
            }
        }
    }
}
