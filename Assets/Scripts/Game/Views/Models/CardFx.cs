using System;
using System.Collections.Generic;
using UnityEngine;

namespace Arena
{
    /// The pieces the card abilities' 3D looks are made of (CardPlainMoves.cs, CardBossMoves.cs; Docs/CardAbilityRework.md): strokes, flashes, sparks, lightning,
    /// waves and smoke, and `CfThing` for solid things. Everything is placed in a frame of its own: `CfFrame(at, turn)` puts its origin on the floor and turns its x
    /// along `turn`, and a place in it is a Vector3 (x ahead, y right, z up, px). Most take `a`, the seconds since they began, and `glow`, the additive pass.
    /// A blow on the floor cracks nothing: `CfSlam` sends the floor's ripple out (GroundRippleLook.cs). Drawing only.
    public partial class ArenaApp
    {
        static readonly Rgba CfVolt = new Rgba(0.45f, 0.82f, 1f), CfViolet = new Rgba(0.68f, 0.45f, 1f), CfLilac = new Rgba(0.93f, 0.78f, 1f), CfHoney = new Rgba(1f, 0.66f, 0.12f),
            CfBone = new Rgba(0.9f, 0.87f, 0.76f), CfSoul = new Rgba(0.35f, 1f, 0.72f), CfBile = new Rgba(0.66f, 0.95f, 0.2f), CfRose = new Rgba(1f, 0.3f, 0.5f), CfBlue = new Rgba(0.4f, 0.65f, 1f),
            CfLava = new Rgba(1f, 0.45f, 0.1f), CfNight = new Rgba(0.03f, 0.02f, 0.07f), CfCrimson = new Rgba(0.95f, 0.12f, 0.22f), CfSteel = new Rgba(0.62f, 0.67f, 0.74f),
            CfIron = new Rgba(0.2f, 0.22f, 0.25f), CfWhite = new Rgba(0.95f, 0.96f, 0.95f), CfGold = new Rgba(1f, 0.78f, 0.35f), CfPale = new Rgba(1f, 0.95f, 0.72f),
            CfDust = new Rgba(0.62f, 0.6f, 0.58f), CfInk = new Rgba(0.05f, 0.06f, 0.1f);

        V2 cfAt;            // the frame's origin
        float cfTurn, cfCos = 1f, cfSin;
        int cfPose;         // (a new pose each time: these move every frame)
        float CfNow => game.AnimT;

        void CfFrame(V2 at, float turn = 0f)
        {
            cfAt = at;
            cfTurn = turn;
            cfCos = Mathf.Cos(turn);
            cfSin = Mathf.Sin(turn);
        }

        /// A direction of the frame in the arena, and a place.
        Vector3 CfWay(Vector3 d) => new Vector3(d.x * cfCos - d.y * cfSin, d.x * cfSin + d.y * cfCos, d.z);
        Vector3 CfPut(Vector3 p)
        {
            Vector3 w = CfWay(p);
            return new Vector3(cfAt.X + w.x, cfAt.Y + w.y, Mathf.Max(0.5f, p.z));
        }

        /// A place in the arena (z up), in the frame.
        Vector3 CfOf(Vector3 w)
        {
            float x = w.x - cfAt.X, y = w.y - cfAt.Y;
            return new Vector3(x * cfCos + y * cfSin, -x * cfSin + y * cfCos, w.z);
        }
        Vector3 CfOf(V2 p, float z = 0f) => CfOf(new Vector3(p.X, p.Y, z));

        static V2 CfFlat(Vector3 w) => new V2(w.x, w.y);
        static Vector3 CfPolar(float g, float r, float z = 0f) => new Vector3(Mathf.Cos(g) * r, Mathf.Sin(g) * r, z);
        static float CfRnd(int i) => 0.5f + 0.5f * EfNoise(i);
        static float CfStep(float t, float a, float b) { float u = Mathf.Clamp01((t - a) / (b - a)); return u * u * (3f - 2f * u); }
        /// Up to 1 from `t0` on, past it and back, as a spring (`how`: how fast).
        static float CfSpring(float t, float t0, float how) => t <= t0 ? 0f : 1f - Mathf.Exp(-(t - t0) * how) * Mathf.Cos((t - t0) * how * 1.35f);
        static bool CfOn(float t, float a, float b) => t >= a && t < b;

        /// Something solid (the kit: Docs/ViewGpu.md), built by `build` in its own frame.
        void CfThing(int id, Vector3 at, float face, float size, float tall, Action build, Rgba edge, float alpha = 1f, float white = 0f)
        {
            Vector3 w = CfPut(at);
            if (!MsThingBegin(950000 + id, CfFlat(w), cfTurn + face, size, edge, tall, ++cfPose & 0xffffff, alpha, white, at.z))
                return;
            msGloss = 0.5f;
            build();
            bmTint = Rgba.White;
            bmHot = default(Rgba);
            MsThingEnd();
        }

        // --- Light in the air ------------------------------------------------------------------------------------------------------

        void CfGlow(Vector3 px, float r, Rgba col, float k, bool glow)
        {
            if (k <= 0.02f || r < 0.5f)
                return;
            Vector3 p = CfPut(px);
            EfBegin(CfFlat(p), Mathf.Max(3f, p.z));
            EfPuff(CfFlat(p), p.z, r * (glow ? 1.7f : 1f), (glow ? col : Rgba.White.Mix(col, 0.35f)).WithAlpha(k * (glow ? 0.8f : 1f)));
            EfEnd();
        }

        /// A straight streak, thin at `a` and wide at `b`.
        void CfStreak(Vector3 a, Vector3 b, float w, Rgba col, float k)
        {
            if (k <= 0.02f || w < 0.3f)
                return;
            Vector3 A = CfPut(a), B = CfPut(b);
            EfBegin(CfFlat(A), A.z);
            EfStick(A, B, 0.4f, w, col.WithAlpha(0f), col.WithAlpha(k));
            EfEnd();
        }

        /// A stroke through the air from way(0) to its head at way(1): thin at its tail.
        void CfStroke(Func<float, Vector3> way, float w, Rgba col, float k, bool glow, int n = 22, float heart = 0.4f)
        {
            if (k <= 0.02f)
                return;
            EfAir(26f);
            Vector3 p = CfPut(way(0f));
            Rgba hot = Rgba.White.Mix(col, 0.12f);
            for (int i = 1; i <= n; i++)
            {
                float u = i / (float)n, v = (i - 1f) / n;
                Vector3 q = CfPut(way(u));
                if (glow)
                {
                    if (i % 2 == 0)
                        EfPuff(CfFlat(q), q.z, w * 1.5f * u + 2f, col.WithAlpha(0.3f * u * k));
                }
                else
                {
                    EfStick(p, q, w * v, w * u, col.WithAlpha(0.85f * v * k), col.WithAlpha(0.85f * u * k));
                    if (heart > 0f)
                        EfStick(p, q, w * heart * v, w * heart * u, hot.WithAlpha(v * k), hot.WithAlpha(u * k));
                }
                p = q;
            }
            EfEnd();
        }

        /// A cut left in the air at `px`, `len` long, lying along `g` (facing the camera): there at once, then thinning away.
        void CfCut(Vector3 px, float a, float len, float g, float w, Rgba col, bool glow)
        {
            if (a < 0f || a > 0.32f)
                return;
            float u = a / 0.32f, f = 1f - u, l = len * (0.55f + 0.45f * KnUp(Mathf.Min(1f, a / 0.06f)));
            Vector3 c = CfPut(px), d = MdcFace(g);
            EfBegin(CfFlat(c), c.z);
            if (glow)
                for (int i = -2; i <= 2; i++)
                {
                    Vector3 q = c + d * (l * i / 5f);
                    EfPuff(CfFlat(q), Mathf.Max(1f, q.z), w * 2.4f * f + 2f, col.WithAlpha(0.45f * f));
                }
            else
                for (int s = -1; s <= 1; s += 2)
                {
                    EfStick(c, c + d * (s * l * 0.5f), w * f, 0.3f, col.WithAlpha(f), col.WithAlpha(0.2f * f));
                    EfStick(c, c + d * (s * l * 0.42f), w * 0.45f * f, 0.2f, Rgba.White.WithAlpha(f), Rgba.White.WithAlpha(0.3f * f));
                }
            EfEnd();
        }

        /// A ball that shines by itself: no shadow side, brightest in its middle. Inside EfBegin, in the arena.
        void CfDisc(Vector3 p, float r, Rgba mid, Rgba body, Rgba rim)
        {
            EfSolidAt(CfFlat(p));
            Vector3 at = EfCam(p);
            Color a = EfInk(mid), b = EfInk(body), c = EfInk(rim);
            const int n = 20;
            for (int i = 0; i < n; i++)
            {
                V2 u = V2.FromAngle(i * MathX.Tau / n) * r, v = V2.FromAngle((i + 1) * MathX.Tau / n) * r;
                Vector3 u3 = new Vector3(u.X, u.Y, 0f), v3 = new Vector3(v.X, v.Y, 0f);
                EfTriCam(at, at + u3 * 0.45f, at + v3 * 0.45f, a, a, a);
                EfQuadCam(at + u3 * 0.45f, at + u3 * 0.8f, at + v3 * 0.8f, at + v3 * 0.45f, a, b, b, a);
                EfQuadCam(at + u3 * 0.8f, at + u3, at + v3, at + v3 * 0.8f, b, c, c, b);
            }
            EfSolidDone();
        }

        /// A ring standing in the air across `way` (turned some to the camera: edge on, it would be a bar). Inside EfBegin, in the arena.
        void CfHoop(Vector3 c, Vector3 way, float r, float w, Rgba col, int n = 30)
        {
            way = (way.normalized + new Vector3(0f, 0.55f, 0.62f)).normalized;
            Vector3 s = Vector3.Cross(way, Mathf.Abs(way.z) > 0.9f ? Vector3.right : Vector3.forward).normalized, u = Vector3.Cross(s, way), p = c + s * r;
            for (int i = 1; i <= n; i++)
            {
                float a = MathX.Tau * i / n;
                Vector3 q = c + s * (Mathf.Cos(a) * r) + u * (Mathf.Sin(a) * r);
                if (q.z > 0.5f && p.z > 0.5f)
                    EfStick(p, q, w, w, col, col);
                p = q;
            }
        }

        /// A blow landing: a white heart, a ring standing across `way`, a star of rays.
        void CfFlash(Vector3 px, float a, float r, Vector3 way, Rgba col, bool glow)
        {
            if (a < 0f || a > 0.3f)
                return;
            Vector3 c = CfPut(px);
            V2 at = CfFlat(c);
            float u = a / 0.3f, f = 1f - u;
            EfBegin(at, c.z);
            if (glow)
                EfPuff(at, c.z, r * 1.2f, col.WithAlpha(0.7f * f * f));
            else
            {
                if (a < 0.1f)
                    EfPuff(at, c.z, r * 0.6f * (1f - a / 0.14f), Rgba.White);
                CfHoop(c, CfWay(way), r * (0.35f + 0.75f * KnUp(u)), 4.5f * f + 0.6f, col.WithAlpha(f));
                for (int i = 0; i < 8; i++)
                {
                    Vector3 d = MdcFace(i * MathX.Tau / 8f + 0.4f + c.x);
                    float b = r * (0.3f + 0.9f * KnUp(u));
                    EfStick(c + d * b * 0.7f, c + d * (b + r * 0.45f * f), 4f * f, 0.4f, Rgba.White.Mix(col, u).WithAlpha(f), col.WithAlpha(0f));
                }
            }
            EfEnd();
        }

        /// Sparks thrown out, falling; `dir`, `wide`: which way, and how far to each side.
        void CfSparks(Vector3 px, float a, float life, int n, float speed, float up, Rgba col, int seed, float dir = 0f, float wide = MathX.Pi, float w = 2.4f)
        {
            if (a < 0f || a >= life)
                return;
            Vector3 c = CfPut(px);
            EfBegin(CfFlat(c), Mathf.Max(4f, c.z));
            float was = Mathf.Max(0f, a - 0.045f), u = a / life;
            for (int i = 0; i < (fxReduced ? n / 2 : n); i++)
            {
                float g = cfTurn + dir + wide * EfNoise(seed + i * 3), sp = speed * (0.55f + 0.45f * EfNoise(seed + i * 5)), vz = up * (0.7f + 0.5f * EfNoise(seed + i * 7));
                Vector3 d = new Vector3(Mathf.Cos(g) * sp, Mathf.Sin(g) * sp, 0f), p = c + d * a, q = c + d * was;
                p.z = c.z + vz * a - 380f * a * a;
                q.z = Mathf.Max(0.6f, c.z + vz * was - 380f * was * was);
                if (p.z < 0.6f)
                    continue;
                EfStick(p, q, w * (1f - u * 0.7f), 0.3f, Rgba.White.Mix(col, Mathf.Clamp01(u * 3f)).WithAlpha(1f - u * u), col.WithAlpha(0f));
            }
            EfEnd();
        }

        /// Lightning from a to b, jumping about.
        void CfZap(Vector3 a, Vector3 b, float w, float k, Rgba col, int seed, bool glow, float jag = 9f)
        {
            if (k <= 0.02f)
                return;
            Vector3 A = CfPut(a), B = CfPut(b);
            int s = seed * 31 + (int)(CfNow * 30f);
            EfBegin(CfFlat((A + B) * 0.5f), Mathf.Max(6f, (A.z + B.z) * 0.5f));
            if (glow)
                for (int i = 0; i <= 4; i++)
                {
                    Vector3 p = Vector3.Lerp(A, B, i / 4f);
                    EfPuff(CfFlat(p), p.z, 4.5f * w + 7f, col.WithAlpha(0.35f * k));
                }
            else
            {
                float len = (B - A).magnitude;
                EfBolt(A, B, w, jag, col.WithAlpha(0.75f * k), Rgba.White.WithAlpha(k), s, Mathf.Clamp((int)(len / 8f), 6, 16));
                EfBolt(A, B, w * 0.5f, jag * 1.7f, col.WithAlpha(0.5f * k), col.Mix(Rgba.White, 0.6f).WithAlpha(0.8f * k), s + 7, Mathf.Clamp((int)(len / 7f), 6, 16));
            }
            EfEnd();
        }

        /// Lightning crawling over somebody, `r` round `px`.
        void CfCrackle(Vector3 px, float r, float k, Rgba col, int seed)
        {
            int f = (int)(CfNow * 24f) * 13 + seed;
            for (int i = 0; i < 3; i++)
            {
                float a = MathX.Tau * CfRnd(f + i * 7), b = a + 1.3f + 1.4f * CfRnd(f + i * 11);
                CfZap(px + CfPolar(a, r, r * 0.9f * EfNoise(f + i * 3)), px + CfPolar(b, r, r * EfNoise(f + i * 5)), 2.3f, k, col, seed + i, false, 6f);
            }
        }

        /// Fire out of a muzzle.
        void CfMuzzle(Vector3 px, float aim, float k, int seed, Rgba col, bool glow)
        {
            Vector3 p = CfPut(px);
            EfBegin(CfFlat(p), p.z);
            if (glow)
                EfPuff(CfFlat(p), p.z, 13f * k, col.WithAlpha(0.6f * k));
            else
            {
                for (int i = 0; i < 5; i++)
                {
                    float g = cfTurn + aim + (i == 0 ? 0f : 0.9f * EfNoise(seed + i * 3));
                    Vector3 q = p + new Vector3(Mathf.Cos(g), Mathf.Sin(g), 0.35f * EfNoise(seed + i * 5)) * ((i == 0 ? 24f : 13f) * k);
                    EfStick(p, q, (i == 0 ? 8f : 5f) * k, 0.4f, Rgba.White.Mix(col, 0.25f), col.WithAlpha(0f));
                }
                EfBall(CfFlat(p), p.z, 3.2f * k, Rgba.White, 8);
            }
            EfEnd();
        }

        // --- On and off the floor ----------------------------------------------------------------------------------------------------

        /// Smoke going up, for as long as it's asked for.
        void CfSmoke(Vector3 px, float a, int seed, float k = 1f)
        {
            if (a < 0f || k <= 0.02f)
                return;
            Vector3 p = CfPut(px);
            EfBegin(CfFlat(p), p.z);
            for (int i = 0; i < 5; i++)
            {
                float u = Mathf.Repeat(a * 1.5f + i / 5f, 1f);
                if (a * 1.5f >= u)
                    EfPuff(CfFlat(p) + new V2(5f * EfNoise(seed + i) * u + 6f * u, 0f), p.z + 26f * u, 3f + 6f * u, CfDust.Mix(Rgba.White, 0.4f).WithAlpha(0.45f * k * (1f - u)));
            }
            EfEnd();
        }

        /// A puff of dust rolling out.
        void CfPuff(Vector3 px, float a, float r, int seed, bool glow)
        {
            if (glow || a < 0f || a > 0.6f)
                return;
            Vector3 w = CfPut(px);
            V2 c = CfFlat(w);
            float u = a / 0.6f;
            EfBegin(c, Mathf.Max(5f, w.z));
            for (int i = 0; i < 10; i++)
            {
                float g = i * MathX.Tau / 10f + 0.4f * EfNoise(seed + i);
                EfPuff(c + V2.FromAngle(g) * (r * (0.25f + 0.75f * KnUp(u))), w.z + 4f + 12f * u * (1f + 0.5f * EfNoise(seed + i * 3)), r * (0.16f + 0.2f * u),
                    CfDust.Mix(Rgba.White, 0.25f).WithAlpha(0.42f * (1f - u)));
            }
            EfEnd();
        }

        /// The floor struck, in `col`: waves standing on it, dust, and (`ripple`) the floor's own ripple running out. Nothing cracks.
        void CfSlam(Vector3 px, float r, float a, Rgba col, int seed, bool glow, bool ripple = true)
        {
            if (a < 0f || a > 1.3f)
                return;
            Vector3 w = CfPut(px);
            V2 at = CfFlat(w);
            if (ripple && !glow)
                GrRing(at, r, a);
            float u = Mathf.Clamp01(a / 0.38f), grow = KnUp(u), fade = 1f - u, v = a / 0.8f;
            EfBegin(at, 6f);
            if (glow)
            {
                if (u < 1f)
                {
                    EfPuff(at, 8f, r * (0.3f + 0.3f * grow), col.WithAlpha(0.65f * fade * fade));
                    EfWave(at, r * grow, 26f * fade + 4f, col.WithAlpha(0.45f * fade));
                }
                EfEnd();
                return;
            }
            if (u < 1f)
            {
                EfWave(at, r * grow, 30f * fade + 5f, col.WithAlpha(0.85f * fade));
                EfWave(at, r * grow * 0.96f, 13f * fade + 3f, Rgba.White.Mix(col, 0.25f).WithAlpha(fade));
                EfWave(at, r * 0.62f * grow, 17f * fade + 2f, col.WithAlpha(0.5f * fade));
            }
            if (v < 1f)
                for (int i = 0; i < 12; i++)
                {
                    float g = i * MathX.Tau / 12f + 0.4f * EfNoise(seed + i * 5);
                    EfPuff(at + V2.FromAngle(g) * (r * (0.25f + 0.6f * KnUp(v))), 5f + 14f * v, Mathf.Min(r, 110f) * (0.1f + 0.11f * v), CfDust.WithAlpha(0.3f * (1f - v)));
                }
            EfEnd();
        }

        /// A wave standing round `px`, rolling out to `r` in `life` s (`r` under 0: in from that far).
        void CfWave(Vector3 px, float a, float r, float life, float tall, Rgba col, float k, bool glow)
        {
            if (a < 0f || a >= life)
                return;
            V2 c = CfFlat(CfPut(px));
            bool inward = r < 0f;
            r = Mathf.Abs(r);
            float u = a / life, f = inward ? Mathf.Min(1f, u * 3f) * (1f - 0.5f * u) : 1f - u, q = inward ? Mathf.Lerp(r, 6f, u * u) : 8f + (r - 8f) * KnUp(u);
            EfBegin(c, 6f);
            if (glow)
            {
                EfWave(c, q, tall * f + 6f, col.WithAlpha(0.45f * f * k));
                EfEnd();
                return;
            }
            EfDown();
            Circle(c, q, col.WithAlpha(0.1f * f * k), 52);
            EfUp();
            EfWave(c, q, tall * f + 3f, col.WithAlpha(0.85f * f * k), 52);
            EfWave(c, q * 0.97f, tall * 0.42f * f + 2f, Rgba.White.Mix(col, 0.25f).WithAlpha(f * k), 52);
            EfEnd();
        }

        /// A shade over the floor out to `r`.
        void CfShade(Vector3 px, float r, Rgba col, float k)
        {
            if (k <= 0.01f || r < 2f)
                return;
            V2 c = CfFlat(CfPut(px));
            EfBegin(c, 2f);
            EfDown();
            Circle(c, r, col.WithAlpha(k), 64);
            EfUp();
            EfEnd();
        }

        /// Where something will land: `u` how near it is (0 to 1).
        void CfMark(Vector3 px, float r, float u, Rgba col, bool glow)
        {
            if (glow)
                return;
            V2 c = CfFlat(CfPut(px));
            u = Mathf.Clamp01(u);
            float on = 0.9f * Mathf.Min(1f, u * 4f);
            EfBegin(c, 2f);
            EfDown();
            Circle(c, r, col.WithAlpha(0.06f + 0.12f * u), 48);
            Arc(c, r, 2.4f, col.WithAlpha(on), 52);
            Arc(c, r * (1f - u) + 4f, 1.8f, col.WithAlpha(0.8f), 44);
            for (int i = 0; i < 4; i++)
            {
                V2 d = V2.FromAngle(i * MathX.Pi * 0.5f + CfNow * 2f);
                Line(c + d * (r * 0.86f), c + d * (r * 1.1f), 3f, col.WithAlpha(on));
            }
            EfUp();
            EfEnd();
        }

        /// Strength going in: a shaft of light, a ring over the floor, two coils of light up round them, embers.
        void CfPower(Vector3 px, float a, Rgba col, Rgba hot, int seed, bool glow)
        {
            if (a < 0f || a > 0.8f)
                return;
            V2 at = CfFlat(CfPut(px));
            float u = a / 0.8f, f = 1f - u;
            if (glow)
            {
                EfBegin(at, 26f);
                EfPuff(at, 28f, 46f, col.WithAlpha(0.6f * f * f));
                EfEnd();
                return;
            }
            EfBegin(at, 30f);
            for (int i = 0; i < 3; i++)  // the shaft
            {
                float w = 34f * (0.5f + 0.5f * f) * (1f - 0.3f * i);
                EfStick(EfV(at, 2f), EfV(at, 120f), w, w * 0.8f, col.WithAlpha(0.2f * f * f), col.WithAlpha(0f));
            }
            if (a < 0.36f)
            {
                float v = a / 0.36f;
                EfWave(at, 12f + 46f * KnUp(v), 22f * (1f - v) + 2f, col.WithAlpha(0.9f * (1f - v)));
                EfWave(at, 8f + 34f * KnUp(v), 12f * (1f - v) + 2f, Rgba.White.WithAlpha(0.8f * (1f - v)));
            }
            for (int k = 0; k < 2; k++)
            {
                Vector3 was = Vector3.zero;
                for (int i = 0; i <= 18; i++)
                {
                    float q = i / 18f, z = Mathf.Min(62f, 88f * Mathf.Max(0f, u * 1.5f - 0.5f * q)), g = a * 15f - q * 3.6f + k * MathX.Pi, w = 4.6f * (1f - q) + 0.4f, al = (1f - q) * f * (1f - u * u);
                    Vector3 p = new Vector3(at.X + Mathf.Cos(g) * 20f, at.Y + Mathf.Sin(g) * 20f, 3f + z);
                    if (i > 0)
                        EfStick(was, p, w, w, hot.Mix(col, q).WithAlpha(al), col.WithAlpha(al));
                    was = p;
                }
            }
            EfEnd();
            CfSparks(px + new Vector3(0f, 0f, 18f), a, 0.6f, 16, 90f, 190f, hot, seed);
        }

        /// Fire standing off somebody, its tongues licking up past the head.
        void CfFlames(Vector3 px, float on, Rgba col, Rgba hot, int seed, bool glow)
        {
            if (on < 0.02f)
                return;
            V2 at = CfFlat(CfPut(px));
            float t = CfNow;
            EfBegin(at, 26f);
            if (glow)
            {
                EfPuff(at, 22f, 30f, col.WithAlpha(0.42f * on));
                EfPuff(at, 46f, 20f, hot.WithAlpha(0.22f * on));
                EfEnd();
                return;
            }
            for (int i = 0; i < (fxReduced ? 14 : 30); i++)
            {
                float u = Mathf.Repeat(t * (1.7f + 0.4f * CfRnd(seed + i * 3)) + CfRnd(seed + i * 7), 1f), g = i * 2.4f + 0.5f * t, r = 17f - 9f * u * u, sway = 3f * Mathf.Sin(t * 9f + i);
                float w = 4.6f * Mathf.Sin(MathX.Pi * Mathf.Min(1f, 0.18f + u)) * on;
                if (w < 0.3f)
                    continue;
                Vector3 p = new Vector3(at.X + Mathf.Cos(g) * r + sway * u, at.Y + Mathf.Sin(g) * r, 3f + 58f * u), q = p + new Vector3(sway * 0.5f, 0f, 15f * (1f - 0.4f * u));
                Rgba c = (u < 0.35f ? CfPale.Mix(hot, u / 0.35f) : hot.Mix(col, (u - 0.35f) / 0.65f)).WithAlpha(0.62f * on * (1f - u * u));
                EfStick(p - new Vector3(0f, 0f, 6f * (1f - 0.5f * u)), p, 0.4f, w, hot.WithAlpha(0f), c);
                EfStick(p, q, w, 0.3f, c, col.WithAlpha(0f));
            }
            EfEnd();
        }
    }
}
