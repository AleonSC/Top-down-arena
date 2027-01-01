using System;
using System.Collections.Generic;
using UnityEngine;

namespace Arena
{
    /// What the Embolus Spears are made of and throw up in the 3D view (EmbolusLook.cs says where and when): the spear, its wake and its cord; blood splashed, a body run through, a
    /// burst, the floor broken, spikes of clot, the wheel's sheet, blood drawn in, the fuse; and on the floor, pools, marks and the trench. `a` is the age of a thing, in s of its
    /// move; nothing is drawn before 0 or once it's over.
    public partial class ArenaApp
    {
        static readonly Rgba EmDark = new Rgba(0.2f, 0.008f, 0.035f), EmDeep = new Rgba(0.42f, 0.02f, 0.07f), EmRed = new Rgba(0.8f, 0.05f, 0.12f), EmWet = new Rgba(1f, 0.24f, 0.3f),
            EmPale = new Rgba(1f, 0.74f, 0.74f), EmGlow = new Rgba(1f, 0.1f, 0.16f), EmVein = Hx(0xb3162c), EmDust = Hx(0x8a6a62), EmPit = new Rgba(0.06f, 0f, 0.02f);

        static V2 EmXY(Vector3 v) => new V2(v.x, v.y);
        static Vector3 EmUp(Vector3 v) => new Vector3(v.x, v.y, Mathf.Max(1f, v.z));
        static float EmHash(int i) => Hash01(i * 7 + 5);

        /// Two ways across `way`, and each other.
        static void EmAcross(Vector3 way, out Vector3 s, out Vector3 u)
        {
            s = Vector3.Cross(way, Mathf.Abs(way.z) > 0.9f ? new Vector3(1f, 0f, 0f) : new Vector3(0f, 0f, 1f)).normalized;
            u = Vector3.Cross(s, way);
        }

        // --- The spear -----------------------------------------------------------------------------------------------------------

        /// One by itself: its middle at `at`, pointing along `way`; `hot` 0-1: about to burst.
        void EmSpear(Vector3 at, Vector3 way, float size, float roll, float hot, int id, bool glow)
        {
            if (at.z > 330f || size < 0.05f)
                return;
            if (glow)
            {
                Vector3 foot = at - way * (22f * size), tip = at + way * (22f * size);
                EfBegin(EmXY(at), at.z);
                for (int i = 0; i < 5; i++)
                {
                    Vector3 q = Vector3.Lerp(foot, tip, 0.1f + 0.2f * i);
                    EfPuff(EmXY(q), Mathf.Max(1f, q.z), (9f + i) * size, EmGlow.WithAlpha(0.07f + 0.02f * i + 0.2f * hot));
                }
                EfEnd();
                return;
            }
            Vector3 o = at - way * (14.3f * size);
            float flat = Mathf.Sqrt(way.x * way.x + way.y * way.y);
            wpTint = Rgba.White.Mix(BloodRim(id), 0.12f);
            if (hot > 0.01f)
                wpHot = EmWet.Mix(EmPale, 0.5f + 0.5f * Mathf.Sin(KtClock * 50f)).WithAlpha(Mathf.Clamp01(hot));
            WpLoose("Embolus", EmXY(o), flat < 0.001f ? 0f : Mathf.Atan2(way.y, way.x), o.z, 1f, size, roll, way.z / Mathf.Max(0.02f, flat), null, 0f, new Rgba(1f, 0.5f, 0.55f));
            wpHot = default(Rgba);
            wpTint = Rgba.White;
        }

        /// The blood it drags: a dark core torn to nothing, two threads wound round it, drops shaken off.
        void EmWake(List<Vector3> path, float s, float t, bool glow)
        {
            if (path.Count < 3 || path[0].z > 330f)
                return;
            float len = 0f;
            for (int i = 1; i < path.Count; i++)
                len += (path[i] - path[i - 1]).magnitude;
            float k = Mathf.Clamp01((len - 12f) / 50f);
            if (k < 0.03f)
                return;
            int n = path.Count - 1;
            EfBegin(EmXY(path[0]), path[0].z);
            for (int i = 1; i <= n; i++)
            {
                Vector3 p = EmUp(path[i - 1]), q = EmUp(path[i]);
                float u0 = (i - 1f) / n, u1 = i / (float)n;
                if (glow)
                {
                    EfPuff(EmXY(q), q.z, 15f * s * (1f - 0.7f * u1), EmGlow.WithAlpha(0.14f * k * (1f - u1)));
                    continue;
                }
                EfBar(p, q, 9f * s * (1f - u0), 9f * s * (1f - u1), EmRed.WithAlpha(0.85f * k * (1f - u0 * u0)), EmDeep.WithAlpha(0.8f * k * (1f - u1)));
                EfBar(p, q, 2.6f * s * (1f - u0), 2.6f * s * (1f - u1), EmPale.WithAlpha(0.8f * k * (1f - u0)), EmWet.WithAlpha(0.5f * k * (1f - u1)));
            }
            for (int j = 0; j < 2 && !glow; j++)
            {
                const int N = 30;
                Vector3 was = Vector3.zero;
                for (int i = 0; i <= N; i++)
                {
                    float u = i / (float)N * n, g = u * 1.5f - t * 46f + j * MathX.Pi, r = (2.5f + 1.3f * u) * s, w = 3f * s * (1f - i / (float)N);
                    int c = Mathf.Min(n - 1, (int)u);
                    Vector3 d = (path[c] - path[c + 1]).normalized, x, y;
                    EmAcross(d, out x, out y);
                    Vector3 q = EmUp(Vector3.Lerp(path[c], path[c + 1], u - c) + x * (Mathf.Cos(g) * r) + y * (Mathf.Sin(g) * r));
                    if (i > 0)
                        EfBar(was, q, w + 0.3f, w, (j == 0 ? EmWet : EmRed).WithAlpha(0.95f * k), (j == 0 ? EmRed : EmDeep).WithAlpha(0.9f * k));
                    was = q;
                }
            }
            for (int i = 1; i <= n && !glow; i++)
            {
                int o = (int)(t * 90f);
                Vector3 p = EmUp(path[i] + new Vector3(EfNoise(i * 7 + o), EfNoise(i * 11 + o), EfNoise(i * 5)) * (5f * s) - new Vector3(0f, 0f, 0.24f * i * i));
                EfBall(EmXY(p), p.z, 1.5f * s * (1f - 0.5f * i / n), i % 3 == 0 ? EmWet : EmRed, 6);
            }
            EfEnd();
        }

        /// Two veins wound round each other from the hand to it, a beat of blood running out along them; `taut` 0-1.
        void EmCord(Vector3 a, Vector3 b, float taut, bool glow)
        {
            a = EmUp(a); b = EmUp(b);
            Vector3 d = b - a;
            float len = d.magnitude;
            if (len < 6f)
                return;
            EfBegin(new V2((a.x + b.x) * 0.5f, (a.y + b.y) * 0.5f), EmOver);
            if (glow)
            {
                EfBar(a, b, 5f, 5f, EmGlow.WithAlpha(0.2f), EmGlow.WithAlpha(0.2f));
                EfEnd();
                return;
            }
            Vector3 f = d / len, s, u;
            EmAcross(f, out s, out u);
            int n = Mathf.Clamp((int)(len / 9f), 5, 30);
            float sag = (1f - taut) * Mathf.Min(16f, len * 0.12f), pulse = MathX.Fmod(KtClock * 3.2f, 1f);
            for (int k = 0; k < 2; k++)
            {
                Vector3 p = a;
                float w0 = 1f;
                for (int i = 1; i <= n; i++)
                {
                    float q = i / (float)n, an = q * len * 0.11f - KtClock * 5f + k * MathX.Pi, beat = Mathf.Exp(-(q - pulse) * (q - pulse) * 160f), r = 2.4f * Mathf.Sin(q * MathX.Pi) + 1.6f * beat;
                    Vector3 at = a + d * q - new Vector3(0f, 0f, sag * 4f * q * (1f - q)) + (s * Mathf.Cos(an) + u * Mathf.Sin(an)) * r;
                    at.z = Mathf.Max(at.z, 2f);
                    float wide = (2.5f + 0.75f * Mathf.Sin(q * 40f)) * (1f + 1.6f * beat);
                    Rgba c = (k == 0 ? BsRedC : EmVein).Mix(BsHot, beat * 0.8f);
                    EfStick(p, at, w0, wide, c, c);
                    p = at; w0 = wide;
                }
            }
            Vector3 on = EmUp(a + d * pulse - new Vector3(0f, 0f, sag * 4f * pulse * (1f - pulse)));
            EfPuff(EmXY(on), on.z, 7.6f, BsBright.WithAlpha(0.6f));
            EfEnd();
        }

        // --- Blows ---------------------------------------------------------------------------------------------------------------

        void EmStandingHoop(Vector3 c, Vector3 way, float r, float w, Rgba col)
        {
            Vector3 s, u;
            EmAcross(way, out s, out u);
            Vector3 p = c + s * r;
            for (int i = 1; i <= 24; i++)
            {
                float a = MathX.Tau * i / 24f;
                Vector3 q = c + s * (Mathf.Cos(a) * r) + u * (Mathf.Sin(a) * r);
                if (q.z > 0.5f && p.z > 0.5f)
                    EfStick(p, q, w, w, col, col);
                p = q;
            }
        }

        /// Where one goes through: a small white heart, a hoop standing across the way it went, the blood knocked out the far side.
        void EmPierce(Vector3 at, Vector3 way, float a, float size, int seed, bool glow)
        {
            if (a < 0f || a > 0.5f)
                return;
            EfBegin(EmXY(at), at.z);
            if (glow)
            {
                float f = Mathf.Clamp01(1f - a / 0.2f);
                EfPuff(EmXY(at), at.z, 24f * size, EmGlow.WithAlpha(0.5f * f * f));
                EfEnd();
                return;
            }
            EmImpact(at, way, a, size * 0.92f, seed);
            for (int i = 0; i < 7; i++)
            {
                float g = i * 2.4f + seed, v = 50f + 70f * Mathf.Abs(EfNoise(seed + i));
                Vector3 q = at + (way * (v * 1.2f) + new Vector3(Mathf.Cos(g), Mathf.Sin(g), 0f) * (v * 0.5f)) * a + new Vector3(0f, 0f, (70f + 50f * EfNoise(seed + i * 3)) * a - 340f * a * a);
                if (q.z > 1f)
                    EfBall(EmXY(q), q.z, 2f * size * (1f - a / 0.5f), i % 3 == 0 ? EmWet : EmRed, 6);
            }
            EfEnd();
        }

        void EmImpact(Vector3 at, Vector3 way, float a, float size, int seed)
        {
            const float life = 0.34f;
            if (a > life)
                return;
            float k = a / life, e = KnUp(k * 1.3f), f = 1f - k;
            Vector3 s, u;
            EmAcross(way, out s, out u);
            if (a < 0.07f)
            {
                float q = 1f - a / 0.07f;
                EfBall(EmXY(at), at.z, 7f * size * q, Rgba.White);
                for (int i = 0; i < 6; i++)
                {
                    float an = i * MathX.Tau / 6f + seed;
                    Vector3 o = s * Mathf.Cos(an) + u * Mathf.Sin(an) - way * 0.25f;
                    EfStick(at + o * (6f * size), at + o * ((12f + 16f * EmHash(seed + i)) * size), 3.2f * size * q, 0.4f, Rgba.White, BsHot.WithAlpha(0.2f));
                }
            }
            EmStandingHoop(at + way * (10f * size * e), way, (8f + 24f * e) * size, 4.6f * size * f * f + 0.4f, BsBright.WithAlpha(f));
            EmStandingHoop(at + way * (24f * size * e), way, (5f + 15f * e) * size, 2.6f * size * f * f + 0.3f, BsHot.WithAlpha(f * 0.8f));
            int n = (int)(8 + 5 * size);
            for (int i = 0; i < n; i++)
            {
                float an = i * 2.4f + seed, open = 0.18f + 0.5f * EmHash(seed + i * 3), l = (24f + 44f * EmHash(seed + i)) * size, drop = 60f * a * a * (1f + EmHash(i));
                Vector3 d = (way + (s * Mathf.Cos(an) + u * Mathf.Sin(an)) * open).normalized, h = at + d * (l * e + 6f), b = at + d * (l * KnUp(k * 0.8f - 0.12f) * 0.8f + 2f);
                h.z = Mathf.Max(1f, h.z - drop);
                b.z = Mathf.Max(1f, b.z - drop * 0.6f);
                EfStick(h, b, (4.2f + 2.4f * EmHash(i + 9)) * size * f + 0.3f, 0.5f, BsRedC.Mix(BsHot, 0.5f * f * EmHash(i + 4)), BsDark.WithAlpha(0.5f * f));
                if (i % 2 == 0)
                    EfBall(EmXY(h), h.z, (1.6f + 1.8f * EmHash(i + 2)) * size * f + 0.3f, BsRedC);
            }
        }

        /// The floor struck: a crown of blood thrown up round it, drops and dust.
        void EmSplash(Vector3 px, float a, float k, bool glow)
        {
            if (a < 0f || a > 0.6f)
                return;
            V2 c = EmXY(px);
            float z0 = px.z > 12f ? px.z : 0f, u = Mathf.Clamp01(a / 0.3f), f = 1f - u, e = KnUp(u);
            int seed = (int)(px.x * 5.17f) + (int)px.y;
            EfBegin(c, z0 + 6f);
            if (glow)
            {
                EfPuff(c, z0 + 8f, 34f * k, EmGlow.WithAlpha(0.45f * f * f));
                EfEnd();
                return;
            }
            if (z0 == 0f && f > 0f)
            {
                EfWave(c, (9f + 32f * e) * k, 20f * k * f + 1f, EmRed.WithAlpha(0.95f * f), 36);
                EfWave(c, (5f + 20f * e) * k, 30f * k * f + 1f, EmWet.WithAlpha(0.6f * f), 30, 0f, MathX.Tau, 0.15f);
            }
            for (int i = 0; i < 12; i++)
            {
                V2 d = V2.FromAngle(i * MathX.Tau / 12f + 0.4f * EfNoise(seed + i));
                float v = (46f + 40f * Mathf.Abs(EfNoise(seed + i * 3))) * k, up = (110f + 80f * EfNoise(seed + i * 5)) * Mathf.Sqrt(k), b = Mathf.Max(0f, a - 0.045f);
                Vector3 p = EfV(c + d * (6f * k + v * a), z0 + 3f + up * a - 420f * a * a);
                if (p.z < 1f)
                    continue;
                EfBar(p, EmUp(EfV(c + d * (6f * k + v * b), z0 + 3f + up * b - 420f * b * b)), 4.4f * k * (1f - a / 0.6f) + 0.5f, 0.6f, i % 3 == 0 ? EmWet : EmRed, EmDeep);
            }
            float w = a / 0.55f;
            for (int i = 0; i < 6 && z0 == 0f && w < 1f; i++)
                EfPuff(c + V2.FromAngle(i * 1.05f + seed) * ((12f + 26f * KnUp(w)) * k), 4f + 9f * w, (6f + 9f * w) * k, EmDust.WithAlpha(0.3f * (1f - w)));
            EfEnd();
        }

        /// It goes off: thorns of clot shot out of a hot heart, blood in sheets, two waves along the floor.
        void EmBurst(Vector3 w, float r, float a, float k, int seed, bool glow)
        {
            if (a < 0f || a > 0.9f)
                return;
            V2 c = EmXY(w);
            float u = Mathf.Clamp01(a / 0.42f), e = KnUp(u), f = 1f - u;
            bool big = r > 60f;
            EfBegin(c, w.z);
            if (glow)
            {
                EfPuff(c, w.z, r * (0.55f + 0.3f * e), EmGlow.WithAlpha(0.6f * f * f));
                if (big)
                    EfWave(c, r * e, 18f * f + 2f, EmGlow.WithAlpha(0.35f * f), 48);
                EfEnd();
                return;
            }
            if (a < 0.07f)
            {
                float q = 1f - a / 0.07f;
                EfBall(c, w.z, r * 0.2f * (0.6f + 0.4f * q), EmPale, 14);
                EfPuff(c, w.z, r * 0.42f, EmPale.WithAlpha(0.8f * q));
            }
            int n = big ? 22 : 9;
            float s = Mathf.Clamp01((a - 0.1f) / 0.34f);
            for (int i = 0; i < n && s < 1f; i++)
            {
                float g = i * 2.4f + seed, h = big ? -0.1f + 1.05f * (i + 0.5f) / n : 0.2f + 0.7f * (i + 0.5f) / n, fl = Mathf.Sqrt(Mathf.Max(0f, 1f - h * h)), l = r * (0.62f + 0.34f * Mathf.Abs(EfNoise(seed + i * 3)));
                Vector3 d = new Vector3(Mathf.Cos(g) * fl, Mathf.Sin(g) * fl, h);
                EfCrystal(EmUp(w + d * (l * (0.1f + 0.75f * s * s))), EmUp(w + d * (l * (0.25f + 0.75f * e))), (big ? 5.2f : 3.4f) * (0.6f + 0.5f * k) * (1f - s), EmDeep, EmRed.Mix(EmWet, 0.35f + 0.4f * f), 0.34f, 0.5f, 0.9f, 4);
            }
            if (big && f > 0f)
            {
                EfWave(c, r * (0.3f + 0.75f * e), r * 0.24f * f + 1f, EmRed.WithAlpha(0.9f * f), 48);
                EfWave(c, r * (0.2f + 0.6f * e), r * 0.34f * f + 1f, EmWet.WithAlpha(0.5f * f), 44, 0f, MathX.Tau, 0.2f);
            }
            int drops = big ? 30 : 9;
            for (int i = 0; i < drops; i++)
            {
                V2 d = V2.FromAngle(i * 2.4f + seed * 0.3f);
                float v = r * (0.7f + 1.3f * Mathf.Abs(EfNoise(seed + i * 5))), up = 60f + 190f * Mathf.Abs(EfNoise(seed + i * 9)), b = Mathf.Max(0f, a - 0.05f);
                Vector3 p = EfV(c + d * (v * a), w.z + up * a - 430f * a * a);
                if (p.z < 1f)
                    continue;
                EfBar(p, EmUp(EfV(c + d * (v * b), w.z + up * b - 430f * b * b)), (big ? 5f : 3f) * (1f - a / 0.9f) + 0.4f, 0.5f, i % 4 == 0 ? EmWet : EmRed, EmDeep.WithAlpha(0.7f));
            }
            float m = a / 0.8f;
            for (int i = 0; i < (big ? 9 : 3) && m < 1f; i++)
                EfPuff(c + V2.FromAngle(i * 0.7f + seed) * (r * (0.2f + 0.5f * KnUp(m))), w.z * (1f - 0.4f * m) + 14f * m, r * (0.13f + 0.12f * m), (i % 2 == 0 ? EmDeep : EmDust).WithAlpha(0.34f * (1f - m)));
            EfEnd();
        }

        /// The floor broken: a dent, cracks run out of it with blood in them, the dust and the wave.
        void EmCrater(V2 at, float R, float a, int seed)
        {
            if (a < 0f || a > 1.6f)
                return;
            float e = KnUp(a / 0.18f), fade = Mathf.Clamp01((1.6f - a) / 0.6f);
            EfBegin(at, 6f);
            EfDown();
            Circle(at, R * 0.62f * e, BsDark.WithAlpha(0.55f * fade), 30);
            Circle(at, R * 0.36f * e, EmPit.WithAlpha(0.7f * fade), 26);
            for (int i = 0; i < 11; i++)
            {
                float an = i * MathX.Tau / 11f + 0.3f * EmHash(seed + i);
                V2 p = at + V2.FromAngle(an) * (R * 0.2f);
                for (int j = 0; j < 4; j++)
                {
                    an += (EmHash(seed + i * 5 + j) - 0.5f) * 0.9f;
                    V2 q = p + V2.FromAngle(an) * (R * (0.17f + 0.12f * EmHash(i + j)) * e);
                    Line(p, q, (6f - 1.4f * j) * R / 90f, EmPit.WithAlpha(0.85f * fade));
                    Line(p, q, (2.6f - 0.6f * j) * R / 90f, BsRedC.Mix(BsBright, Mathf.Clamp01(1f - a * 2f)).WithAlpha(0.9f * fade));
                    p = q;
                }
            }
            EfUp(EfHand);
            float w = Mathf.Clamp01(1f - a / 0.45f);
            if (w > 0f)
            {
                EfWave(at, R * (0.35f + 0.75f * KnUp(a / 0.4f)), R * 0.42f * w, BsRedC.WithAlpha(0.95f * w), 44);
                EfWave(at, R * (0.2f + 0.6f * KnUp(a / 0.4f)), R * 0.7f * w * (1f - w * 0.4f), BsBright.WithAlpha(0.6f * w), 40, 0.3f);
                EfHoop(at, 3f, R * (0.4f + 0.85f * KnUp(a / 0.35f)), 5f * w, BsHot.WithAlpha(w), 44);
            }
            for (int i = 0; i < 26; i++)
            {
                V2 d = V2.FromAngle(i * 2.4f + seed);
                float v = R * (0.5f + 1.6f * EmHash(seed + i + 11)), up = 90f + 190f * EmHash(seed + i + 23), b = Mathf.Max(0f, a - 0.055f);
                if (6f + up * a - 330f * a * a < 0f)
                    continue;
                EfStick(EmUp(EfV(at + d * (R * 0.25f + v * a), 6f + up * a - 330f * a * a)), EmUp(EfV(at + d * (R * 0.25f + v * b), 6f + up * b - 330f * b * b)), 5.4f * R / 90f, 0.6f, BsRedC.Mix(BsHot, 0.3f * EmHash(i)), BsDark.WithAlpha(0.3f));
            }
            float s = a / 0.8f;
            for (int i = 0; i < 9 && s < 1f; i++)
                EfPuff(at + V2.FromAngle(i * 0.7f) * (R * (0.45f + 0.7f * KnUp(s))), 7f + 12f * s, (11f + 13f * s) * R / 90f, EmDust.WithAlpha(0.42f * (1f - s)));
            EfEnd();
        }

        /// A spike of clot out of the floor: up in a blink, past its height and back, a wet light running up it; `stands` s later it cracks to pieces.
        void EmSpike(Vector3 foot, Vector3 way, float len, float half, float a, float stands, int seed, bool glow)
        {
            float b = a - stands;
            if (a < 0f || b > 0.7f)
                return;
            V2 c = EmXY(foot);
            foot.z = 0.5f;
            EfBegin(c, 10f);
            if (b < 0f)
            {
                float u = Mathf.Clamp01(a / 0.08f), g = KnUp(u) * (1f + 0.13f * Mathf.Sin(MathX.Pi * Mathf.Clamp01(a / 0.2f))), near = Mathf.Clamp01((b + 0.22f) / 0.22f);
                Vector3 tip = foot + way * (len * g);
                if (glow)
                {
                    EfBar(foot, tip, half * 3f, half, EmGlow.WithAlpha(0.3f + 0.4f * near), EmGlow.WithAlpha(0.16f + 0.5f * near));
                    EfEnd();
                    return;
                }
                EfCrystal(foot, tip, half * (0.5f + 0.5f * u), EmDark.Mix(EmRed, 0.25f * near), EmRed.Mix(EmWet, 0.12f + 0.5f * near), 0.22f, 1.05f, 0.95f, 6);
                Vector3 side = Vector3.Cross(way, new Vector3(0.3f, 0.95f, 0f)).normalized;
                for (int i = 0; i < 3; i++)  // its barbs
                {
                    Vector3 o = foot + way * (len * g * (0.24f + 0.2f * i)), d = (side * (i % 2 == 0 ? 1f : -1f) + new Vector3(0f, 0.3f * EfNoise(seed + i), 0f) + way * 0.9f).normalized;
                    EfCrystal(o, o + d * (half * 2.4f * u * (1f - 0.2f * i)), half * 0.34f, EmDeep, EmRed, 0.25f, 1f, 0.8f, 4);
                }
                float run = MathX.Fmod(KtClock * 1.9f + EfNoise(seed) + 1f, 1f);
                Vector3 q = foot + way * (len * g * run * 0.8f);
                EfBar(q, q + way * (len * 0.14f), half * 0.5f * (1f - run), 0.4f, EmPale.WithAlpha(0.75f), EmWet.WithAlpha(0.2f));
                if (a < 0.3f)
                    EfWave(c, half * (1.2f + 2.4f * KnUp(a / 0.3f)), 12f * (1f - a / 0.3f), EmRed.WithAlpha(0.9f * (1f - a / 0.3f)), 16);
            }
            else if (!glow)
                for (int i = 0; i < 6; i++)
                {
                    float h = (i + 0.5f) / 6f, g = seed + i * 2.1f;
                    Vector3 p = foot + way * (len * h) + new Vector3(Mathf.Cos(g) * 64f * b, Mathf.Sin(g) * 64f * b, (60f + 60f * h) * b - 420f * b * b);
                    if (p.z >= 1f)
                        EfShard(p, half * (1.5f - 0.9f * h) * (1f - b / 0.7f), g + b * 11f, i % 2 == 0 ? EmRed : EmDeep, 0.5f);
                }
            EfEnd();
        }

        // --- What only one move has ----------------------------------------------------------------------------------------------

        /// Pinwheel: the sheet of blood each spear cuts out of the air, and the floor it scores.
        void EmWheel(Vector3 w, Func<float, float> turn, Func<float, float> rad, float t, float a, float b, bool glow)
        {
            t = Mathf.Min(t, b);
            float r = rad(t) + 20f, back = turn(Mathf.Max(a, t - 0.13f)), now = turn(t), k = Mathf.Clamp01((r - 40f) / 60f);
            V2 o = EmXY(w);
            if (k <= 0f)
                return;
            EfBegin(o, w.z);
            for (int s = 0; s < 2; s++)
            {
                float ph = s * MathX.Pi;
                EfSweep(o, r * 0.52f, r, back + ph, now + ph, w.z - 4f, w.z, (glow ? EmGlow : EmDeep).WithAlpha((glow ? 0.14f : 0.5f) * k), (glow ? EmGlow : EmWet).WithAlpha((glow ? 0.3f : 0.95f) * k), 8f);
                if (!glow)
                    EfSweep(o, r * 0.84f, r + 5f, back + ph + (now - back) * 0.35f, now + ph, w.z + 5f, w.z + 7f, EmRed.WithAlpha(0.7f * k), EmPale.WithAlpha(0.9f * k), 4f);
            }
            for (int i = 0; i < 10 && !glow; i++)
            {
                float q = MathX.Fmod(KtClock * 2.5f + i * 0.1f, 1f), g = now - q * 0.9f + (i % 2) * MathX.Pi;
                EfPuff(o + V2.FromAngle(g) * (r * (0.95f + 0.1f * q)), 4f + 8f * q, 5f + 7f * q, EmDust.WithAlpha(0.24f * (1f - q) * k));
            }
            EfEnd();
        }

        /// Great Embolus: blood drawn in from all round to what's being made, in winding streams.
        void EmGather(Vector3 c, V2 dir, float r, float t, float a, float b, bool glow)
        {
            if (t < a || t > b + 0.1f)
                return;
            float k = Mathf.Clamp01((t - a) / 0.2f) * Mathf.Clamp01((b + 0.1f - t) / 0.1f), u = Mathf.Clamp01((t - a) / (b - a));
            EfBegin(EmXY(c), c.z);
            if (glow)
            {
                EfPuff(EmXY(c), c.z, 26f + 34f * u, EmGlow.WithAlpha(0.34f * k));
                EfEnd();
                return;
            }
            for (int i = 0; i < 20; i++)
            {
                float q = MathX.Fmod(KtClock * 1.5f + i * 0.05f, 1f), on = 76f * u * EfNoise(i * 3);
                Vector3 was = Vector3.zero;
                for (int j = 0; j <= 4; j++)
                {
                    float x = Mathf.Max(0f, q - 0.035f * j), s = 1f - x, d = r * (0.35f + s) * s;
                    Vector3 p = EfV(EmXY(c) + dir * (on * x) + V2.FromAngle(i * 2.4f + x * 3.6f) * d, Mathf.Max(1f, c.z * (1f - s * s) + 4f + 10f * Mathf.Sin(MathX.Pi * x)));
                    if (j > 0)
                        EfBar(was, p, 4.2f * k * (1f - 0.22f * (j - 1)), 4.2f * k * (1f - 0.22f * j), (i % 3 == 0 ? EmWet : EmRed).WithAlpha(k), EmDeep.WithAlpha(0.8f * k));
                    was = p;
                }
            }
            for (int i = 0; i < 2; i++)
            {
                float q = MathX.Fmod(KtClock * 1.8f + i * 0.5f, 1f);
                EmStandingHoop(c, new Vector3(dir.X, dir.Y, 0.05f).normalized, 60f * (1f - q) + 8f, 3.4f * q, EmWet.WithAlpha(0.8f * q * k));
            }
            EfEnd();
        }

        /// ... and stuck in them (its middle at `c`): light running along it, teeth breaking out of it, quicker and quicker (`u` 0-1) until it goes.
        void EmFuse(Vector3 c, V2 dir, float big, float u, bool glow)
        {
            EfBegin(EmXY(c), c.z);
            if (glow)
            {
                EfPuff(EmXY(c), c.z, (40f + 40f * u) * big, EmGlow.WithAlpha(0.2f + 0.5f * u * Mathf.Abs(Mathf.Sin(u * u * 24f))));
                EfEnd();
                return;
            }
            int beat = (int)(KtClock * 14f);
            V2 lat = dir.Orthogonal();
            for (int i = 0; i < 14; i++)
            {
                float g = i * 2.4f + beat * 1.7f, l = (14f + 34f * u) * Mathf.Abs(EfNoise(i + beat * 5));
                Vector3 o = EfV(EmXY(c) + dir * ((-80f + 12f * i) * big), Mathf.Max(2f, c.z + (13f - 1.9f * i) * big));
                V2 d = dir * (0.3f * EfNoise(i)) + lat * Mathf.Cos(g);
                EfCrystal(o, o + new Vector3(d.X, d.Y, Mathf.Abs(Mathf.Sin(g))) * (8f + l), 2.8f, EmDeep, EmWet, 0.3f, 1f, 0.9f, 4);
            }
            for (int i = 0; i < 2; i++)
            {
                float q = MathX.Fmod(u * (2f + 2f * u) + i * 0.5f, 1f);
                EfWave(EmXY(c) + dir * 10f, 120f * big * (1f - q), 12f * q, EmWet.WithAlpha(0.7f * q), 48);
            }
            EfEnd();
        }

        // --- On the floor ----------------------------------------------------------------------------------------------------------

        /// A pool of blood spreading, its edge lobed, light on it; with `left` s to go it dries away.
        void EmPool(V2 c, float r, float a, float left, int seed)
        {
            if (a < 0f || left < 0f)
                return;
            float e = KnUp(a / (0.12f + r * 0.0022f)), k = Mathf.Clamp01(left / 0.4f);
            const int n = 12;
            for (int pass = 0; pass < 2; pass++)
            {
                var col = (pass == 0 ? EmDark : EmDeep).WithAlpha((pass == 0 ? 0.95f : 1f) * k);
                for (int i = 0; i < n; i++)
                    Circle(c + V2.FromAngle(i * MathX.Tau / n + 0.04f * EfNoise(seed + i)) * (r * (0.7f + 0.09f * EfNoise(seed + i * 3)) * e), r * 0.26f * (1f + 0.45f * EfNoise(seed + i * 7)) * e + (pass == 0 ? 2.5f : 0f), col, 14);
                Circle(c, r * (pass == 0 ? 0.8f : 0.78f) * e, col, 28);
            }
            for (int i = 0; i < 4; i++)
            {
                float q = MathX.Fmod(KtClock * 0.9f + i * 0.25f, 1f);
                Arc(c, r * 0.9f * q * e, 1.6f, EmWet.WithAlpha(0.4f * k * (1f - q)), 24);
            }
            for (int i = 0; i < 5; i++)
            {
                V2 o = c + V2.FromAngle(i * 2.4f + seed) * (r * 0.5f * e), d = new V2(r * 0.07f, r * 0.05f);
                Line(o - d, o + d, Mathf.Max(1f, r * 0.03f), EmPale.WithAlpha(0.3f * k));
            }
        }

        /// Where a spear is about to come down (`u` 0-1 of the way there): blood welling up, a ring closing on it.
        void EmMark(V2 c, float u)
        {
            if (u < 0f || u >= 1f)
                return;
            float k = Mathf.Clamp01(u * 5f);
            Circle(c, 3f + 9f * u, EmDark.WithAlpha(0.8f * k), 18);
            Circle(c, 1.5f + 6f * u, EmRed.WithAlpha(0.9f * k), 16);
            Arc(c, 30f - 20f * u, 2.4f, EmWet.WithAlpha(0.85f * k), 28);
            for (int i = 0; i < 4; i++)
            {
                V2 d = V2.FromAngle(i * MathX.Pi / 2f + u * 2.5f);
                Line(c + d * (34f - 20f * u), c + d * (25f - 17f * u), 2.6f, EmWet.WithAlpha(k));
            }
        }

        /// The floor ploughed up under the Great one, `u` 0-1 of the way; with `left` s to go it dries away.
        void EmTrench(V2 p, V2 to, float u, float left)
        {
            if (u < 0f || left < 0f)
                return;
            float k = Mathf.Clamp01(left / 0.4f);
            V2 q = V2.Lerp(p, to, KnUp(u));
            const int N = 40;
            for (int pass = 0; pass < 3; pass++)
                for (int i = 1; i <= N; i++)
                {
                    float w = Mathf.Sqrt(0.06f + 0.94f * i / N) * (1f + 0.13f * Mathf.Sin(i * 0.9f) + 0.09f * Mathf.Sin(i * 2.3f));
                    Line(V2.Lerp(p, q, (i - 1f) / N), V2.Lerp(p, q, i / (float)N), (pass == 0 ? 30f : pass == 1 ? 20f : 6f) * w, (pass == 0 ? EmDark : pass == 1 ? EmDeep : EmWet).WithAlpha((pass == 2 ? 0.7f : 0.9f) * k));
                }
        }
    }
}
