using System.Collections.Generic;
using UnityEngine;

namespace Arena
{
    /// What a boss's entrance and fall are made of (BossShow.cs): lights, rocks, sparks, bolts and pillars in the air, rings, cracks and pools on the floor, each worked
    /// out from how far in the show is, so nothing is kept. Places are in the arena's units off the boss's own, z up. In the 3D view they are the kit's
    /// solids and lights; from above height goes up the screen.
    public partial class ArenaApp
    {
        const int ShowThings = 52000000;  // (the kit's ids for them: past the Devourer's)
        struct ShowGlow { public Vector3 At; public float R, A; public Rgba Col; }
        readonly List<ShowGlow> bsGlows = new List<ShowGlow>(), bsPuffs = new List<ShowGlow>();  // soft light and dust round what's been drawn, over it at the end (BsEnd)
        V2 bsAt;
        bool bsSolid;

        static float Hop(float k) => 4f * k * (1f - k);  // up and down again over 0 to 1
        static float Smooth(float t, float a, float b) { float k = Mathf.Clamp01((t - a) / (b - a)); return k * k * (3f - 2f * k); }
        static float Fall2(float k) => k * k;

        /// Things in the air round `at`: draw them, then BsEnd. False: out of sight, or already drawn this frame.
        bool BsBegin(V2 at, int slot, Rgba edge)
        {
            bsAt = at;
            bsSolid = MsThings;
            bsGlows.Clear(); bsPuffs.Clear();
            if (!bsSolid)
                return true;
            if (PvOffScreen(at.X - 380f, at.Y - 380f, 0f, at.X + 380f, at.Y + 380f, 420f) || !PvModelBegin(at))
                return false;
            MsBegin(at, 0f, 1f, edge, 46f);
            msThing = MsThingIds + ShowThings + slot; msThingFace = 0f; msThingPose = Time.frameCount;  // (another shape every frame)
            if (!MsAgain(msThing, 0f, msThingPose))
                return true;
            MsThingDone();
            return false;
        }

        void BsEnd()
        {
            if (bsSolid)
                MsThingEnd();
            foreach (var g in bsPuffs)
                BsSoft(g, 10, 0.45f, 0.55f);
            SwitchToGlow(true);
            foreach (var g in bsGlows)
                BsSoft(g, g.R > 60f ? 24 : 10, 0.3f, 0.34f);
            SwitchToGlow(false);
            if (bsSolid)
                PvFloor();
            bsSolid = false;
        }

        /// A soft disc facing you: `mid` of its strength left `at` of the way out, none at its rim.
        void BsSoft(ShowGlow g, int segs, float at, float mid)
        {
            V2 c = bsSolid ? bsAt + new V2(g.At.x, -g.At.y) : BsAbove(g.At);  // (in a model y runs up the arena, as the light's own solid has it)
            if (bsSolid)
            {
                PvStandSprite(c, 0f, g.At.z);
                pvReach2 = Mathf.Max(pvReach2, g.R * g.R * 1.1f);  // (all of it stands, however wide)
            }
            Rgba core = g.Col.WithAlpha(g.A), half = g.Col.WithAlpha(g.A * mid), low = g.Col.WithAlpha(g.A * mid * 0.3f), none = g.Col.WithAlpha(0f);
            for (int i = 0; i < segs; i++)
            {
                V2 d0 = V2.FromAngle(MathX.Tau * i / segs) * g.R, d1 = V2.FromAngle(MathX.Tau * (i + 1) / segs) * g.R;
                float far = 0.5f + at * 0.5f;
                VTri(c + d0 * at, half, c + d1 * at, half, c, core);
                VTri(c + d0 * far, low, c + d1 * far, low, c + d1 * at, half); VTri(c + d0 * far, low, c + d1 * at, half, c + d0 * at, half);
                VTri(c + d0, none, c + d1, none, c + d1 * far, low); VTri(c + d0, none, c + d1 * far, low, c + d0 * far, low);
            }
        }

        V2 BsAbove(Vector3 p) => bsAt + new V2(p.x, p.y - p.z);

        /// Soft light in the air round p, `r` wide.
        void BsGlow(Vector3 p, float r, Rgba col, float a)
        {
            if (a > 0.02f && r > 1f)
                bsGlows.Add(new ShowGlow { At = p, R = r, Col = col, A = a });
        }

        /// A light: a hot middle in a soft halo.
        void BsLight(Vector3 p, float r, Rgba col, float a)
        {
            if (a <= 0.02f || r <= 0.2f)
                return;
            if (r > 3.4f)
                BsGlow(p, r * 3f, col, 0.55f * a);
            if (bsSolid)
            {
                MsGlow(p.x, p.y, p.z, r * 0.55f, r * 0.55f, r * 0.55f, col.Mix(Rgba.White, 0.6f).WithAlpha(a));
                MsGlow(p.x, p.y, p.z, r, r, r, col.WithAlpha(a * 0.35f));
                return;
            }
            V2 q = BsAbove(p);
            Circle(q, r, col.WithAlpha(a * 0.4f), r > 14f ? 20 : 10);
            Circle(q, r * 0.55f, col.Mix(Rgba.White, 0.6f).WithAlpha(a), r > 14f ? 16 : 8);
        }

        /// A plain ball (dark: a hole, smoke, a drop).
        void BsBall(Vector3 p, float r, Rgba col)
        {
            if (col.A <= 0.02f || r <= 0.2f)
                return;
            if (!bsSolid)
                Circle(BsAbove(p), r, col, r > 14f ? 22 : 10);
            else
                MsGlow(p.x, p.y, p.z, r, r, r, col);
        }

        /// A streak from a to b.
        void BsStreak(Vector3 a, Vector3 b, float w, Rgba col)
        {
            if (col.A <= 0.02f || (b - a).sqrMagnitude < 0.05f)
                return;
            if (bsSolid)
                MsVein(a, b, w * 0.5f, col);
            else
                Line(BsAbove(a), BsAbove(b), w, col);
        }

        /// A chunk (stone, bone, chitin) tumbling.
        void BsRock(Vector3 p, float r, float turn, Rgba col)
        {
            if (r <= 0.3f || col.A <= 0.02f)
                return;
            if (bsSolid)
            {
                float c = Mathf.Cos(turn), s = Mathf.Sin(turn);
                Vector3 x = V3(c, s * 0.7f, s * 0.7f).normalized, z = Vector3.Cross(x, V3(-s, c, 0.3f)).normalized;
                MsBox(p, x, Vector3.Cross(z, x), z, V3(r, r * 0.72f, r * 0.6f), r * 0.3f, col);
                return;
            }
            Polygon(BsAbove(p), r * 1.15f, 5, turn, col.Mix(ShowBlack, 0.45f));
            Polygon(BsAbove(p) - new V2(0f, r * 0.18f), r * 0.82f, 5, turn, col);
        }

        /// Lightning from a to b, two strands and a branch; `seed` new every few frames.
        void BsBolt(Vector3 a, Vector3 b, float w, Rgba col, int seed, float a0 = 1f)
        {
            if (a0 <= 0.02f)
                return;
            Vector3 was = a, d = b - a;
            float j = Mathf.Min(38f, d.magnitude * 0.11f);
            const int N = 9;
            for (int i = 1; i <= N; i++)
            {
                Vector3 p = i == N ? b : a + d * (i / (float)N) + V3(HHash(seed + i * 3) - 0.5f, HHash(seed + i * 5) - 0.5f, (HHash(seed + i * 7) - 0.5f) * 0.5f) * (2f * j);
                BsStreak(was, p, w * 3.2f, col.WithAlpha(0.28f * a0));
                BsStreak(was, p, w, col.Mix(Rgba.White, 0.75f).WithAlpha(a0));
                if (i == 3 || i == 6)
                    BsStreak(p, p + V3(HHash(seed + i) - 0.5f, HHash(seed - i) - 0.5f, -0.5f) * (j * 3.4f), w * 0.6f, col.Mix(Rgba.White, 0.4f).WithAlpha(a0 * 0.8f));
                was = p;
            }
        }

        /// A pillar of light on the floor, `high` tall, fading toward its top.
        void BsPillar(float x, float y, float r, float high, Rgba col, float a)
        {
            if (a <= 0.02f || r <= 0.3f)
                return;
            if (bsSolid)
            {
                for (int k = 0; k < 3; k++)
                {
                    float w = r * (k == 0 ? 0.4f : k == 1 ? 0.75f : 1.15f), h = high * (k == 0 ? 1f : k == 1 ? 0.82f : 0.6f);
                    MsO(x, 0.5f, w, w); MsO(x, h * 0.5f, w * 0.95f, w * 0.95f); MsO(x, h, w * 0.5f, w * 0.5f);
                    MsPart(V3(0f, y, 0f), 0f);
                    MsLathe((k == 0 ? col.Mix(Rgba.White, 0.7f) : col).WithAlpha(a * (k == 0 ? 0.55f : k == 1 ? 0.28f : 0.14f)), 14, 0, 0f, 0f, 0f, false);
                    MsWhole();
                }
                return;
            }
            V2 at = bsAt + new V2(x, y);
            for (int k = 0; k < 3; k++)
            {
                float w = r * (k == 0 ? 0.4f : k == 1 ? 0.75f : 1.15f);
                Rgba c = (k == 0 ? col.Mix(Rgba.White, 0.7f) : col).WithAlpha(a * (k == 0 ? 0.6f : k == 1 ? 0.3f : 0.16f));
                V2 up = new V2(0f, -high), l = at - new V2(w, 0f), q = at + new V2(w, 0f);
                VQuad(l, c, q, c, q + up, c.WithAlpha(0f), l + up, c.WithAlpha(0f));
                Circle(at, w, c, 24);
            }
        }

        // --- Many at once -------------------------------------------------------------------------------------------------------------

        /// Lights drawn in from `far` round it to `to`, swirling, over a to b.
        void BsGather(float s, float a, float b, int n, float far, float high, Vector3 to, Rgba col, float r, int seed)
        {
            if (s < a || s > b)
                return;
            for (int i = 0; i < n; i++)
            {
                float k = (s - a) / (b - a) * 1.6f - 0.6f * TH(i * 3.7f + seed);
                if (k <= 0f || k >= 1f)
                    continue;
                float e = k * k, an = MathX.Tau * TH(i * 1.9f + seed) + 2.6f * e, d = far * (0.55f + 0.45f * TH(i * 7.1f + seed)) * (1f - e), z = high * TH(i * 5.3f + seed);
                Vector3 p = V3(to.x + Mathf.Cos(an) * d, to.y + Mathf.Sin(an) * d, Mathf.Lerp(z, to.z, e)), back = V3(Mathf.Cos(an) * d * 0.16f, Mathf.Sin(an) * d * 0.16f, (z - to.z) * 0.1f * (1f - e));
                float al = Mathf.Min(1f, k * 5f);
                BsStreak(p + back, p, r * 0.9f, col.WithAlpha(0.6f * al));
                BsLight(p, r, col, al);
            }
        }

        /// Chunks (or lights) thrown out of `from` at `at`: up, over and down again; the chunks lie where they land and sink away by `gone`.
        void BsBurst(float s, float at, float gone, int n, float speed, float up, Vector3 from, float r, Rgba col, bool rocks, int seed, float grav = 620f)
        {
            float t = s - at;
            if (t < 0f || s > gone)
                return;
            float fade = Mathf.Clamp01((gone - s) / 0.4f);
            for (int i = 0; i < n; i++)
            {
                float an = MathX.Tau * (i + TH(i * 2.3f + seed)) / n, v = speed * (0.35f + 0.65f * TH(i * 4.1f + seed)), vz = up * (0.4f + 0.6f * TH(i * 6.7f + seed)), size = r * (0.55f + 0.6f * TH(i * 8.9f + seed));
                float land = (vz + Mathf.Sqrt(vz * vz + 2f * grav * Mathf.Max(0f, from.z))) / grav, q = Mathf.Min(t, land);
                Vector3 p = from + V3(Mathf.Cos(an) * v * q, Mathf.Sin(an) * v * q, vz * q - 0.5f * grav * q * q);
                if (rocks)
                {
                    p.z = Mathf.Max(p.z, size * 0.5f) - (1f - fade) * size;
                    BsRock(p, size, i * 1.7f + (q < land ? 7f * (TH(i * 3.3f) - 0.3f) * q : 7f * (TH(i * 3.3f) - 0.3f) * land), col.Mix(ShowBlack, 0.3f * TH(i * 5.9f)).WithAlpha(col.A * Mathf.Min(1f, fade * 1.5f)));
                }
                else if (t < land)
                {
                    float w = Mathf.Min(1f, (land - t) * 5f) * fade;
                    Vector3 vel = V3(Mathf.Cos(an) * v, Mathf.Sin(an) * v, vz - grav * q);
                    BsStreak(p - vel * 0.03f, p, size, col.WithAlpha(0.8f * w));
                    BsLight(p, size * 0.8f, col, w);
                }
            }
        }

        /// Lights going up off it, winding round as they rise (souls, embers), over a to b. `tail`: how long each one's is.
        void BsRise(float s, float a, float b, int n, float wide, float high, Rgba col, float r, float tail, int seed, float spin = 3f)
        {
            if (s < a || s > b)
                return;
            float run = (b - a) * 0.6f;
            for (int i = 0; i < n; i++)
            {
                float k = (s - a - (b - a - run) * TH(i * 2.9f + seed)) / run;
                if (k <= 0f || k >= 1f)
                    continue;
                float al = Mathf.Min(1f, k * 6f) * Mathf.Min(1f, (1f - k) * 3f);
                Vector3 was = BsRiseAt(i, k, wide, high, seed, spin);
                for (int q = 1; q <= (tail > 0f ? 3 : 0); q++)
                {
                    float kq = k - tail * q / 3f;
                    if (kq <= 0f)
                        break;
                    Vector3 p = BsRiseAt(i, kq, wide, high, seed, spin);
                    BsStreak(p, was, r * (1.3f - 0.3f * q), col.WithAlpha(al * (0.75f - 0.2f * q)));
                    was = p;
                }
                BsLight(BsRiseAt(i, k, wide, high, seed, spin), r, col, al);
            }
        }

        static Vector3 BsRiseAt(int i, float k, float wide, float high, int seed, float spin)
        {
            float an = MathX.Tau * TH(i * 1.3f + seed) + spin * k * (i % 2 == 0 ? 1f : -1f), d = wide * (0.25f + 0.75f * TH(i * 4.7f + seed)) * (0.5f + 0.9f * k);
            return V3(Mathf.Cos(an) * d, Mathf.Sin(an) * d, high * k * (0.6f + 0.4f * TH(i * 6.1f + seed)) + 4f);
        }

        /// Dust rolling out along the floor from `at`, over `len` seconds.
        void BsDust(float s, float at, float len, float wide, int n, Rgba col, int seed)
        {
            float k = (s - at) / len;
            if (k <= 0f || k >= 1f)
                return;
            float go = TEase(k);
            for (int i = 0; i < n; i++)
            {
                float an = MathX.Tau * (i + 0.7f * TH(i * 2.1f + seed)) / n, d = wide * (0.25f + 0.75f * go) * (0.75f + 0.4f * TH(i * 3.9f + seed)), r = wide * (0.12f + 0.16f * go) * (0.7f + 0.6f * TH(i * 5.7f + seed));
                bsPuffs.Add(new ShowGlow { At = V3(Mathf.Cos(an) * d, Mathf.Sin(an) * d, r * 0.4f + 14f * k), R = r * 1.5f * (1f + 0.3f * k), Col = col, A = col.A * (1f - k) * (1f - k) });
            }
        }

        /// Small things (bees, petals, bats) flying round it: `far` and `high` off it, `n` of them, each `r` big.
        void BsSwarm(float t, int n, float far, float high, float speed, float r, Rgba col, float a, int seed, bool petals)
        {
            if (a <= 0.02f)
                return;
            for (int i = 0; i < n; i++)
            {
                float an = MathX.Tau * TH(i * 1.7f + seed) + t * speed * (0.7f + 0.6f * TH(i * 2.7f + seed)), d = far * (0.55f + 0.55f * TH(i * 3.1f + seed)) * (1f + 0.12f * Mathf.Sin(t * 5f + i)), z = high * (0.1f + 0.9f * TH(i * 4.3f + seed)) + 5f * Mathf.Sin(t * 7f + i * 2f);
                Vector3 p = V3(Mathf.Cos(an) * d, Mathf.Sin(an) * d, Mathf.Max(2f, z)), on = V3(-Mathf.Sin(an), Mathf.Cos(an), 0.3f * Mathf.Sin(t * 7f + i)) * (speed < 0f ? -1f : 1f);
                if (petals)
                    BsPetal(p, r, t * 4f + i, col.Mix(Rgba.White, 0.35f * TH(i * 5.1f)).WithAlpha(a));
                else
                {
                    BsStreak(p - on * r * 1.2f, p + on * r * 1.2f, r * 1.5f, col.WithAlpha(a));
                    BsStreak(p - on * r * 0.3f, p + on * r * 0.2f, r * 1.7f, new Rgba(0.12f, 0.08f, 0.04f, a));
                    float w = Mathf.Abs(Mathf.Sin(t * 40f + i));
                    BsStreak(p + V3(0f, 0f, r * 0.6f), p + V3(-on.y * r * 1.6f, on.x * r * 1.6f, r * (0.6f + 1.4f * w)), r * 0.5f, new Rgba(1f, 1f, 1f, 0.45f * a));
                    BsStreak(p + V3(0f, 0f, r * 0.6f), p + V3(on.y * r * 1.6f, -on.x * r * 1.6f, r * (0.6f + 1.4f * w)), r * 0.5f, new Rgba(1f, 1f, 1f, 0.45f * a));
                }
            }
        }

        void BsPetal(Vector3 p, float r, float turn, Rgba col)
        {
            Vector3 d = V3(Mathf.Cos(turn) * r, Mathf.Sin(turn) * r * 0.8f, Mathf.Sin(turn * 1.7f) * r * 0.7f);
            BsStreak(p - d, p + d, r * 1.1f, col);
        }

        // --- On the floor -------------------------------------------------------------------------------------------------------------

        /// A ring running out from r0 to r1 over `len` from `at`.
        void BsShock(V2 c, float s, float at, float len, float r0, float r1, float w, Rgba col)
        {
            float k = (s - at) / len;
            if (k <= 0f || k >= 1f)
                return;
            float r = Mathf.Lerp(r0, r1, TEase(k)), a = (1f - k) * (1f - k);
            Arc(c, r, w * 2.6f * (1f - 0.6f * k), col.WithAlpha(col.A * a * 0.25f), 56);
            Arc(c, r, w * (1f - 0.7f * k) + 1f, col.Mix(Rgba.White, 0.5f * (1f - k)).WithAlpha(col.A * a), 56);
        }

        /// The floor cracked round c, `run` of the way out (0 to 1), its cracks `reach` long; `lit`: what glows in them.
        void BsCracks(V2 c, float run, float reach, int n, Rgba lit, float a, int seed)
        {
            if (run <= 0f || a <= 0.02f)
                return;
            var dark = new Rgba(0.05f, 0.03f, 0.04f, 0.9f * a);
            for (int i = 0; i < n; i++)
            {
                float an = MathX.Tau * (i + 0.6f * TH(i * 2.7f + seed)) / n, len = reach * (0.55f + 0.45f * TH(i * 5.1f + seed)) * run;
                V2 was = c;
                for (int k = 1; k <= 4; k++)
                {
                    an += 0.55f * (TH(i * 9.7f + k * 3.1f + seed) - 0.5f);
                    V2 p = was + V2.FromAngle(an) * (len / 4f);
                    float w = 7f * (1f - k / 4.6f);
                    Line(was, p, w, dark);
                    if (lit.A > 0f)
                        Line(was, p, w * 0.45f, lit.WithAlpha(lit.A * a));
                    if (k == 2 && i % 2 == 0)
                    {
                        V2 side = p + V2.FromAngle(an + (i % 4 == 0 ? 0.9f : -0.9f)) * (len * 0.22f);
                        Line(p, side, w * 0.6f, dark);
                        if (lit.A > 0f)
                            Line(p, side, w * 0.25f, lit.WithAlpha(lit.A * a));
                    }
                    was = p;
                }
            }
        }

        /// A pool on the floor (a hole, a shadow, blood): dark in the middle, a lit lip round it.
        void BsPool(V2 c, float r, Rgba deep, Rgba lip, float a)
        {
            if (r <= 1f || a <= 0.02f)
                return;
            FanGradient(c, r * 1.35f, lip.WithAlpha(0.42f * a), lip.WithAlpha(0f), 32);
            Circle(c, r, deep.WithAlpha(deep.A * a), 32);
            Arc(c, r, 2.5f, lip.WithAlpha(0.85f * a), 40);
        }

        /// Light lying on the floor round c.
        void BsShine(V2 c, float r, Rgba col, float a)
        {
            if (a > 0.02f && r > 1f)
                FanGradient(c, r, col.WithAlpha(a), col.WithAlpha(0f), 36);
        }

        /// Rays along the floor out of c, turning.
        void BsRays(V2 c, int n, float len, float turn, float wide, Rgba col, float a)
        {
            if (a <= 0.02f || len <= 1f)
                return;
            for (int i = 0; i < n; i++)
            {
                float an = turn + MathX.Tau * i / n, w = wide * (0.6f + 0.8f * TH(i * 3.3f)), l = len * (0.6f + 0.4f * TH(i * 7.7f));
                VTri(c + V2.FromAngle(an - w) * l, col.WithAlpha(0f), c + V2.FromAngle(an + w) * l, col.WithAlpha(0f), c, col.WithAlpha(a));
            }
        }

        /// A ritual circle: two rings, a star of `points` between them, marks round its rim, turning.
        void BsSigil(V2 c, float r, int points, int skip, float turn, float drawn, Rgba col, float a)
        {
            if (a <= 0.02f || drawn <= 0f)
                return;
            Arc(c, r, 3f, col.WithAlpha(a), 48, turn, MathX.Tau * drawn); Arc(c, r * 0.8f, 1.6f, col.WithAlpha(0.8f * a), 48, -turn, MathX.Tau * drawn);
            for (int i = 0; i < points; i++)
            {
                float k = Mathf.Clamp01(drawn * points - i);
                if (k <= 0f)
                    break;
                V2 p = c + V2.FromAngle(turn + MathX.Tau * i / points) * (r * 0.8f), q = c + V2.FromAngle(turn + MathX.Tau * (i + skip) / points) * (r * 0.8f);
                Line(p, V2.Lerp(p, q, k), 2f, col.WithAlpha(0.8f * a));
                float m = turn + MathX.Tau * (i + 0.5f) / points;
                Line(c + V2.FromAngle(m) * (r * 0.86f), c + V2.FromAngle(m) * (r * 0.95f), 3f, col.WithAlpha(a * k));
            }
        }
    }
}
