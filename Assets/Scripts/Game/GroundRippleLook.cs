using UnityEngine;

namespace Arena
{
    /// The ground rippling where a blow lands: the Katana's Momentum Burst (KatanaLook.cs). The arena is a program (Views/Arena/ArenaGlitch.cs), so one
    /// ring of its floor turns to the hologram under it (dark, thin lines, lit squares) and runs out past the blow's reach like a shockwave, dying away from there, the floor whole
    /// again behind it. In the 3D view the squares heave as it passes. In the walls' colour: the coming boss's faction's (`Ink`, LayoutLook.cs). Drawing only.
    public partial class ArenaApp
    {
        const float GrCell = 12f, GrHeave = 18f;  // a square of the floor; how high the ring lifts it
        const int GrLine = 3;                     // the hologram's lines: every third square (ArHalf)
        const float GrRun = 0.75f, GrWide = 60f;  // seconds to run out; how wide the ring starts
        const float GrPast = 1.7f;                // how far it runs, in the blow's reaches: at full strength to its reach, dying away past it

        /// On the floor, under everyone (DrawArenaContents).
        void DrawGroundRipples()
        {
            foreach (var fx in FxOf(FxKind.KatanaBurst))
                if (fx.Kind == FxKind.KatanaBurst && fx.T < fx.Dur)
                    GroundRipple(fx.Pos, fx.Radius, fx.T, fx.Dur);
        }

        /// How far into the ring a place `d` from the blow is: 0 at its back, 1 at its front; below 0: not in it.
        static float GrAt(float d, float reach, float age, bool calm)
        {
            float k = calm ? 1f : age / GrRun;
            if (k > 1f)
                return -1f;
            float front = calm ? reach : reach * GrPast * k * (1.5f - 0.5f * k), wide = GrWide * (1f - 0.55f * k * k);
            return d <= front && d > front - wide ? (d - front + wide) / wide : -1f;
        }

        /// Its strength, 1 to the blow's reach, then dying away.
        static float GrStrength(float age) => 1f - ArSmooth(0.45f, 1f, age / GrRun);

        void GroundRipple(V2 at, float reach, float age, float life)
        {
            bool calm = FxCalm;
            if (!calm && age > GrRun)
                return;
            bool lifts = pvProject && !calm;  // (Reduced effects: a still ring, fading)
            Rgba ink = Ink.WithAlpha(1f), dark = new Rgba(0.03f, 0.045f, 0.06f).Mix(ink, 0.05f), lit = dark.Mix(ink, 0.24f), side = dark.Mix(ink, 0.18f), fringe = ink.Mix(GgPink, 0.7f);
            int n = Mathf.CeilToInt(reach * (calm ? 1f : GrPast) / GrCell), cx = Mathf.FloorToInt(at.X / GrCell), cy = Mathf.FloorToInt(at.Y / GrCell), beat = calm ? 0 : (int)(age * 8f);
            for (int y = cy - n; y <= cy + n; y++)  // (far to near: a lifted square covers those behind it)
                for (int x = cx - n; x <= cx + n; x++)
                {
                    float u = GrOf(x, y, at, reach, age, calm);
                    if (u < 0f)
                        continue;
                    float x0 = x * GrCell, y0 = y * GrCell, z = lifts ? GrLift(u, age) : 0f, fade = calm ? 1f - age / life : GrStrength(age);
                    int bx = Mathf.FloorToInt(x / (float)GrLine), by = Mathf.FloorToInt(y / (float)GrLine);
                    bool on = Hash01(bx * 73 + by * 419 + beat * 13, 5) < 0.24f;
                    GrRect(x0, y0, GrCell, GrCell, z, (on ? lit : dark).WithAlpha(0.97f * fade));
                    if (x == bx * GrLine) GrRect(x0, y0, 1.3f, GrCell, z, ink.WithAlpha(0.42f * fade));
                    if (y == by * GrLine) GrRect(x0, y0, GrCell, 1.3f, z, ink.WithAlpha(0.42f * fade));
                    if (u > 0.72f && !calm)  // the front lights up as it comes
                        GrRect(x0, y0, GrCell, GrCell, z, ink.Mix(Rgba.White, 0.3f).WithAlpha(0.55f * fade * (u - 0.72f) / 0.28f));

                    // Its edges, where it ends.
                    var edge = ink.WithAlpha(0.85f * fade);
                    if (GrOf(x, y - 1, at, reach, age, calm) < 0f) GrRect(x0, y0, GrCell, 1.7f, z, edge);
                    if (GrOf(x - 1, y, at, reach, age, calm) < 0f) GrRect(x0, y0, 1.7f, GrCell, z, edge);
                    if (GrOf(x + 1, y, at, reach, age, calm) < 0f) GrRect(x0 + GrCell - 1.7f, y0, 1.7f, GrCell, z, edge);
                    float v = GrOf(x, y + 1, at, reach, age, calm);
                    if (v < 0f) GrRect(x0, y0 + GrCell - 1.7f, GrCell, 1.7f, z, edge);

                    // Lifted over the square nearer you: its side, like the hologram's walls.
                    float low = v < 0f ? 0f : GrLift(v, age);
                    if (!lifts || z - low < 0.4f)
                        continue;
                    V2 p = new V2(x0, y0 + GrCell), q = new V2(x0 + GrCell, y0 + GrCell);
                    PvWallQuad(p, q, low, z, side.WithAlpha(fade).ToColor());
                    if (z - low > 4f)
                        PvWallQuad(p, q, z - 3.6f, z - 2.4f, fringe.WithAlpha(0.5f * fade).ToColor());
                    PvWallQuad(p, q, Mathf.Max(low, z - 1.4f), z, ink.WithAlpha((v < 0f ? 0.9f : 0.5f) * fade).ToColor());
                }
        }

        /// GrAt for a square of the floor; none over a pit or a trap.
        float GrOf(int x, int y, V2 at, float reach, float age, bool calm)
        {
            V2 mid = new V2((x + 0.5f) * GrCell, (y + 0.5f) * GrCell);
            float u = GrAt((mid - at).Length, reach, age, calm);
            return u >= 0f && FloorTileOnHole(mid.X, mid.Y, GrCell * 0.5f) ? -1f : u;
        }

        static float GrLift(float u, float age) => GrHeave * GrStrength(age) * Mathf.Sin(u * Mathf.PI);

        /// A flat box on the floor, or lifted `z` off it.
        void GrRect(float x, float y, float w, float h, float z, Rgba c)
        {
            if (z > 0f)
                ArFlat(x, y, x + w, y + h, z, c.ToColor());
            else
                FillRect(x, y, w, h, c);
        }
    }
}
