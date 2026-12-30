using UnityEngine;

namespace Arena
{
    /// The shock grenade of the Scattergun's Skeet (Alt, Core/Scattergun.cs) as a Tesla canister from above: its flight, its burst and the shot at the muzzle
    /// (in the 3D view only the brackets on the floor are drawn here: the grenade and its lightning are ScatterMoves.cs's; the grenade pips behind you are TankAltLook.cs).
    public partial class ArenaApp
    {
        static readonly Rgba ShockDeep = new Rgba(0.15f, 0.45f, 1f), ShockHot = new Rgba(0.85f, 0.97f, 1f);

        static float SgHash(int n)
        {
            uint x = (uint)n * 2654435761u;
            x ^= x >> 13;
            x *= 1274126177u;
            x ^= x >> 16;
            return (x & 0xffffff) / 16777216f;
        }

        static float SgEase(float x) => 1f - (1f - x) * (1f - x) * (1f - x);

        /// A jagged electric line from a to b: glow passes, a blue body and a white-hot core. Returns the point at `mark` (0-1) along it.
        V2 Zig(V2 a, V2 b, int segs, float amp, int seed, float w, float alpha, float mark = -1f)
        {
            V2 n = (b - a).Normalized().Orthogonal(), prev = a, marked = a;
            for (int k = 1; k <= segs; k++)
            {
                float u = k / (float)segs;
                V2 pt = k == segs ? b : V2.Lerp(a, b, u) + n * ((SgHash(seed * 17 + k) - 0.5f) * 2f * amp * Mathf.Sin(u * MathX.Pi));
                if (fxOn)
                    Line(prev, pt, w + 6f, ShockDeep.WithAlpha(0.1f * alpha));
                Line(prev, pt, w + 2f, ShockBlue.WithAlpha(0.45f * alpha));
                Line(prev, pt, w * 0.5f, ShockHot.WithAlpha(alpha));
                if (mark >= 0f && Mathf.Abs(u - mark) < 0.5f / segs)
                    marked = pt;
                prev = pt;
            }
            return marked;
        }

        /// The grenade's arc in: a dotted trail of where it was, a shadow that shrinks as it rises.
        void SgTrail(Zone z, float k, int dots)
        {
            for (int i = 1; i <= dots; i++)
            {
                float kk = k - i * 0.035f;
                if (kk <= 0f)
                    break;
                V2 at = LobbedAt(z, kk, out float l);
                Circle(at + new V2(0f, -l), 3.2f * (1f - i / (float)(dots + 1)), ShockBlue.WithAlpha(0.5f * (1f - i / (float)(dots + 1))), 8);
            }
        }

        /// A Shock Grenade: a spinning two-prong canister arcing in over its trail while brackets close on where it lands and a ring
        /// fills its fuse; then a white-hot pop, a jagged shockwave racing out to the rim, branching forks, crackle hopping
        /// round the edge and sparks flung out over a scorch (ScatShockLinger). The bolts to each enemy are FxKind.Bolt.
        void DrawShockGrenade(Zone z, float t)
        {
            float age = z.Duration - z.T, R = z.Radius;
            int fr = (int)(t * 30f);
            if (Ef3D && fxOn)
            {
                if (age < Game.ScatFlight)
                    TeslaMarker(z.Pos, R, age / Game.ScatFlight, t);
                return;
            }
            if (age < Game.ScatFlight)
            {
                float k = age / Game.ScatFlight, lift;
                V2 at = LobbedAt(z, k, out lift);
                TeslaMarker(z.Pos, R, k, t);
                Circle(at, 5f - 2f * lift / 50f, new Rgba(0f, 0f, 0f, 0.3f), 10);  // the shadow
                if (fxOn)
                    SgTrail(z, k, 6);
                TeslaCanister(at + new V2(0f, -lift), t, fr);
                return;
            }
            TeslaBurst(z.Pos, R, Mathf.Clamp01((age - Game.ScatFlight) / Game.ScatShockLinger), fr, z.Id);
        }

        void TeslaMarker(V2 c, float R, float k, float t)
        {
            ZnWarnDisc(c, R, k, ZnLate(k), t, 0.85f, -1, ShockBlue);  // (ZoneLook.cs)
            float r = R * (1.35f - 0.35f * SgEase(k)), rot = t * 1.5f;
            for (int i = 0; i < 4; i++)  // four corner brackets closing in
            {
                float a = rot + i * MathX.Pi / 2f;
                Arc(c, r, 2.4f, ShockBlue.WithAlpha(0.35f + 0.5f * k), 8, a - 0.32f, 0.64f);
                V2 d = V2.FromAngle(a - 0.32f), e = V2.FromAngle(a + 0.32f);
                Line(c + d * r, c + d * (r - 9f), 2.4f, ShockBlue.WithAlpha(0.35f + 0.5f * k));
                Line(c + e * r, c + e * (r - 9f), 2.4f, ShockBlue.WithAlpha(0.35f + 0.5f * k));
            }
            IndClock(c, 12f, 2f, ShockBlue.WithAlpha(0.8f), k, 20);  // the fuse filling
            Line(c + new V2(-5f, 0f), c + new V2(5f, 0f), 1.5f, ShockHot.WithAlpha(0.7f));
            Line(c + new V2(0f, -5f), c + new V2(0f, 5f), 1.5f, ShockHot.WithAlpha(0.7f));
        }

        void TeslaCanister(V2 g, float t, int fr)
        {
            float a = t * 13f;
            V2 ax = V2.FromAngle(a), n = ax.Orthogonal();
            if (fxOn)
                GlowDisc(g, 22f, ShockBlue, 0.45f);
            V2 p0 = g - ax * 7f, p1 = g + ax * 7f;
            Quad(p0 + n * 4.5f, p1 + n * 4.5f, p1 - n * 4.5f, p0 - n * 4.5f, GrenadeBody);   // the canister
            Quad(g - ax * 2f + n * 4.8f, g + ax * 2f + n * 4.8f, g + ax * 2f - n * 4.8f, g - ax * 2f - n * 4.8f, ShockBlue);  // its glowing coil
            Line(p0, p0 - ax * 3f + n * 3f, 1.6f, new Rgba(0.75f, 0.78f, 0.82f));             // the two prongs
            Line(p1, p1 + ax * 3f + n * 3f, 1.6f, new Rgba(0.75f, 0.78f, 0.82f));
            Zig(p0 - ax * 3f + n * 3f, p1 + ax * 3f + n * 3f + n * 0.01f, 4, 4f, fr, 1.2f, 0.9f);  // a spark leaping between them
        }

        void TeslaBurst(V2 c, float R, float f, int fr, int id)
        {
            float fade = 1f - f;
            Circle(c, 30f, new Rgba(0.02f, 0.04f, 0.08f, 0.45f * Mathf.Min(1f, fade * 2f)), 18);  // a scorch
            Circle(c, R, ShockBlue.WithAlpha(0.08f * fade), 40);
            if (f < 0.18f)  // the white-hot pop
            {
                float p = 1f - f / 0.18f;
                if (fxOn)
                    GlowDisc(c, R * 1.3f, ShockBlue, 0.9f * p);
                Circle(c, 16f + 40f * (1f - p), ShockHot.WithAlpha(0.9f * p), 24);
            }
            // the shockwave: a jagged ring racing out to the rim
            float wr = R * (0.25f + 0.85f * SgEase(Mathf.Min(1f, f / 0.55f))), wa = Mathf.Clamp01(1.4f - f * 1.6f);
            int segs = 36;
            V2 prev = c + new V2(wr, 0f);
            for (int i = 1; i <= segs; i++)
            {
                float ang = i * MathX.Tau / segs, jr = wr + (i == segs ? 0f : (SgHash(fr * 7 + i + id * 131) - 0.5f) * 9f);
                V2 pt = c + V2.FromAngle(ang) * (i == segs ? wr : jr);
                if (fxOn)
                    Line(prev, pt, 9f * fade + 3f, ShockDeep.WithAlpha(0.15f * wa));
                Line(prev, pt, 3f * fade + 1.5f, ShockBlue.WithAlpha(0.8f * wa));
                Line(prev, pt, 1.2f, ShockHot.WithAlpha(wa));
                prev = pt;
            }
            Arc(c, wr * 0.82f, 1.5f, ShockBlue.WithAlpha(0.35f * wa), 36);
            // branching forks from the middle
            int forks = fxOn ? 8 : 5;
            int seed = fr / 2 + id * 53;
            for (int k = 0; k < forks; k++)
            {
                float a = k * MathX.Tau / forks + SgHash(seed * 3 + k) * 0.6f, len = R * (0.65f + 0.4f * SgHash(seed * 5 + k)) * (0.55f + 0.45f * SgEase(Mathf.Min(1f, f * 4f)));
                float al = fade * (0.6f + 0.4f * SgHash(seed * 11 + k));
                V2 end = c + V2.FromAngle(a) * len;
                V2 mid = Zig(c, end, 7, 10f, seed * 13 + k, 2.2f, al, 0.45f);
                float ba = a + (SgHash(seed * 19 + k) < 0.5f ? -0.7f : 0.7f);
                Zig(mid, mid + V2.FromAngle(ba) * len * 0.4f, 4, 6f, seed * 23 + k, 1.4f, al * 0.8f);
            }
            // rim crackle: short arcs hopping along the edge
            for (int k = 0; k < 5; k++)
            {
                float a = SgHash(fr * 29 + k + id) * MathX.Tau;
                Zig(c + V2.FromAngle(a) * R, c + V2.FromAngle(a + 0.45f) * R, 4, 6f, fr * 31 + k, 1.2f, 0.8f * fade);
            }
            // sparks flung out
            if (fxOn)
                for (int k = 0; k < 14; k++)
                {
                    float a = SgHash(id * 41 + k) * MathX.Tau, d = R * (0.3f + 1.0f * SgEase(f)) * (0.7f + 0.4f * SgHash(id * 43 + k));
                    V2 s = c + V2.FromAngle(a) * d;
                    Line(s, s - V2.FromAngle(a) * 8f * fade, 1.6f, ShockHot.WithAlpha(fade));
                }
            Circle(c, 7f * fade + 2f, ShockHot.WithAlpha(fade), 14);
        }

        /// The grenade shot, from above: a blue flash, a shock ring, sparks and a crackle at the muzzle, a puff of smoke.
        void DrawSkeetShot(Effect fx)
        {
            float f = Mathf.Clamp01(fx.T / Mathf.Max(0.01f, fx.Dur)), fade = 1f - f;
            V2 dir = (fx.Pos2 - fx.Pos).Normalized(), m = fx.Pos + dir * 8f;
            if (f < 0.35f)
            {
                float p = 1f - f / 0.35f;
                if (fxOn)
                    GlowDisc(m, 30f, ShockBlue, 0.8f * p);
                Circle(m, 5f + 5f * p, ShockHot.WithAlpha(0.9f * p), 12);
            }
            Arc(m + dir * 10f * f, 8f + 22f * SgEase(f), 2.5f * fade + 0.5f, ShockBlue.WithAlpha(0.8f * fade), 20);
            for (int k = 0; k < 5; k++)
            {
                float a = dir.Angle + (k - 2f) * 0.35f, d = 10f + 34f * SgEase(f);
                V2 s = m + V2.FromAngle(a) * d;
                Line(s, s - V2.FromAngle(a) * 7f * fade, 1.5f, ShockHot.WithAlpha(fade));
            }
            if (f < 0.5f)
                Zig(m, m + dir * 26f, 4, 5f, (int)(fx.T * 30f), 1.2f, 1f - f * 2f);
            if (!fxOn)
                return;
            for (int k = 0; k < 3; k++)
            {
                float a = (k - 1f) * 0.5f, d = 14f + 30f * f * (0.6f + 0.2f * k);
                Circle(m + V2.FromAngle(dir.Angle + a) * d + new V2(0f, -8f * f), 4f + 8f * f, new Rgba(0.6f, 0.65f, 0.72f, 0.2f * fade), 12);
            }
        }
    }
}
