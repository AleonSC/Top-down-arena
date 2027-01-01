using System;
using UnityEngine;

namespace Arena
{
    /// Wind Clash's wind in the 3D view, piece by piece (Docs/WindClashRework.md): ribbons of pale air with a bright thread down the middle. WindClashLook.cs says which
    /// move throws which. A piece is drawn from its own age: `wgT` is how far into the move it is (s), and WgAt puts px ahead, to the right and up into the arena from
    /// where that blow began (WgFrame). `glow`: the additive pass. Reduced effects: half the pieces.
    public partial class ArenaApp
    {
        static readonly Rgba WgGrit = new Rgba(0.66f, 0.76f, 0.78f);
        V2 wgO, wgDir = new V2(1f, 0f), wgSide = new V2(0f, 1f);
        float wgT;

        void WgFrame(V2 o, float aim)
        {
            wgO = o;
            wgDir = V2.FromAngle(aim);
            wgSide = new V2(-wgDir.Y, wgDir.X);
        }

        Vector3 WgAt(Vector3 px)
        {
            V2 q = wgO + wgDir * px.x + wgSide * px.y;
            return new Vector3(q.X, q.Y, Mathf.Max(0.5f, px.z));
        }

        Vector3 WgAt(float x, float y, float z) => WgAt(new Vector3(x, y, z));
        V2 WgFlat(Vector3 px) => wgO + wgDir * px.x + wgSide * px.y;
        /// A spot `r` px out at bearing `a` off the aim.
        Vector3 WgRound(float a, float r, float z) => WgAt(Mathf.Cos(a) * r, Mathf.Sin(a) * r, z);

        int WgN(int n) => FxCalm ? (n + 1) / 2 : n;
        float WgAge(float t) => wgT < t ? -1f : wgT - t;
        static float WgHash(int i) => Mathf.Repeat(Mathf.Sin(i * 12.9898f + 4.1f) * 43758.5453f, 1f);
        static float WgSoft(float t, float a, float b)
        {
            float u = Mathf.Clamp01((t - a) / (b - a));
            return u * u * (3f - 2f * u);
        }

        /// How much of a ribbon round a line ahead shows at `g` round it: the far side only just.
        float WgNear(float g)
        {
            float back = Mathf.Cos(g) * (wgSide.X * pvFwd.x + wgSide.Y * pvFwd.y) + Mathf.Sin(g) * pvFwd.z;
            return 0.08f + 0.92f * WgSoft(-back, -0.35f, 0.5f);
        }

        void WgBegin(Vector3 px, out Vector3 at)
        {
            at = WgAt(px);
            EfBegin(new V2(at.x, at.y), at.z);
        }

        void WgPuffAt(Vector3 w, float r, Rgba c) => EfPuff(new V2(w.x, w.y), w.z, r, c);

        // --- Strokes, in the arena -------------------------------------------------------------------------------------------

        void WgQuad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Rgba ca, Rgba cb, Rgba cc, Rgba cd)
        {
            if (ca.A + cb.A + cc.A + cd.A < 0.02f)
                return;
            EfSolidAt(new V2((a.x + c.x) * 0.5f, (a.y + c.y) * 0.5f));
            EfQuadCam(EfCam(a), EfCam(b), EfCam(c), EfCam(d), EfInk(ca), EfInk(cb), EfInk(cc), EfInk(cd));
            EfSolidDone();
        }

        /// A streak along `at` (0..1): thin at both ends, thickest `peak` of the way; `ink` colours it along the way.
        void WgStreak(Func<float, Vector3> at, int n, float w, float peak, Func<float, Rgba> ink)
        {
            Vector3 q = at(0f), cq = EfCam(q), qh = Vector3.zero;
            Rgba qc = ink(0f).WithAlpha(0f);
            for (int i = 1; i <= n; i++)
            {
                float u = i / (float)n, s = Mathf.Sqrt(Mathf.Clamp01(u < peak ? u / peak : (1f - u) / (1f - peak)));
                Vector3 p = at(u), cp = EfCam(p), along = p - q;
                if (along.sqrMagnitude < 0.01f)
                    continue;
                Rgba c = ink(u);
                c = c.WithAlpha(c.A * s);
                Vector3 across = EfAcross(along), h = across * (w * 0.5f * s);
                if (i == 1)
                    qh = across * 0.05f;
                if (c.A + qc.A > 0.01f)
                {
                    EfSolidAt(new V2((p.x + q.x) * 0.5f, (p.y + q.y) * 0.5f));
                    Color a = EfInk(qc), b = EfInk(c);
                    EfQuadCam(cq + qh, cp + h, cp - h, cq - qh, a, b, b, a);
                    EfSolidDone();
                }
                q = p; cq = cp; qh = h; qc = c;
            }
        }

        /// A stream of wind: a soft halo, its body, a bright thread down its middle.
        void WgWind(Func<float, Vector3> at, int n, float w, float peak, Rgba col, float a)
        {
            if (a <= 0.01f)
                return;
            if (!FxCalm)
                WgStreak(at, n, w * 2.1f, peak, u => col.WithAlpha(0.26f * a));
            WgStreak(at, n, w, peak, u => col.Mix(GaleWhite, 0.25f).WithAlpha(0.75f * a));
            WgStreak(at, n, w * 0.4f, peak, u => GaleWhite.WithAlpha(a));
        }

        /// A bank of wind standing along a circle, low and thin at its ends (half its width in rad).
        void WgBank(float r, float h, float half, float lean, Rgba low, Rgba high)
        {
            const int n = 34;
            for (int i = 0; i < n; i++)
            {
                float v0 = i / (float)n, v1 = (i + 1f) / n, k0 = Mathf.Pow(Mathf.Max(0f, Mathf.Sin(MathX.Pi * v0)), 0.6f), k1 = Mathf.Pow(Mathf.Max(0f, Mathf.Sin(MathX.Pi * v1)), 0.6f);
                float a0 = half * (2f * v0 - 1f), a1 = half * (2f * v1 - 1f);
                WgQuad(WgRound(a0, r, 1f), WgRound(a1, r, 1f), WgRound(a1, r + h * k1 * lean, 1f + h * k1), WgRound(a0, r + h * k0 * lean, 1f + h * k0),
                    low.WithAlpha(low.A * k0), low.WithAlpha(low.A * k1), high.WithAlpha(high.A * k1), high.WithAlpha(high.A * k0));
            }
        }

        void WgDust(Vector3 px, float r, float age, int seed, int n, float a)
        {
            V2 c = WgFlat(px);
            for (int i = 0; i < WgN(n); i++)
            {
                float g = i * MathX.Tau / n + WgHash(seed + i), v = Mathf.Clamp01(age / (0.4f + 0.25f * WgHash(seed + i * 3)));
                if (v < 1f)
                    EfPuff(c + V2.FromAngle(g) * (r * (0.35f + 0.7f * WindClashMotion.Out(v))), 3f + 12f * v, 5f + 10f * v, WgGrit.WithAlpha(a * (1f - v)));
            }
        }

        // --- Gust: close -----------------------------------------------------------------------------------------------------

        /// Air leaving the hands.
        void WgPuff(Vector3 px, float t, float r, bool glow)
        {
            float a = WgAge(t);
            if (a < 0f || a > 0.22f)
                return;
            float u = a / 0.22f;
            WgBegin(px, out Vector3 at);
            if (glow)
                WgPuffAt(at, r * (0.5f + 0.7f * u), WcMid.WithAlpha(0.5f * (1f - u)));
            else
                for (int i = 0; i < 2; i++)
                {
                    float rr = r * (0.35f + (0.65f + 0.35f * i) * WindClashMotion.Out(u)), k = i;
                    WgStreak(v =>
                    {
                        float g = v * MathX.Tau * 0.98f + k * 2f;
                        return WgAt(px + new Vector3(4f * k, Mathf.Cos(g) * rr, Mathf.Sin(g) * rr));
                    }, 24, (4f - i) * (1f - u), 0.5f, v => WcCore.WithAlpha(0.9f * (1f - u)));
                }
            EfEnd();
        }

        /// A ball of packed air flying out `far`, its wind wound back round it.
        void WgBall(Vector3 from, float turn, float far, float size, float t, float dur, bool glow)
        {
            float age = WgAge(t);
            if (age < 0f || age > dur + 0.14f)
                return;
            Vector3 dir = new Vector3(Mathf.Cos(turn), Mathf.Sin(turn), 0f), side = new Vector3(-dir.y, dir.x, 0f);
            float u = Mathf.Clamp01(age / dur), d = far * WindClashMotion.Out(u), al = 1f - Mathf.Clamp01((age - dur * 0.72f) / (dur * 0.28f + 0.14f)), tail = Mathf.Min(d, 74f * (1f - 0.5f * u));
            Vector3 head = from + dir * d;
            WgBegin(head, out Vector3 at);
            if (glow)
            {
                WgPuffAt(at, size * 2f, WcMid.WithAlpha(0.55f * al));
                EfEnd();
                return;
            }
            WgPuffAt(at, size * 1.15f, WcMid.WithAlpha(0.4f * al));
            WgPuffAt(at, size * 0.6f, WcCore.WithAlpha(0.85f * al));
            for (int i = 0; i < WgN(4); i++)  // wound round it
            {
                float off = i * MathX.Tau / 4f + age * 30f;
                WgStreak(v =>
                {
                    float q = size * (0.3f + 0.85f * Mathf.Sin(MathX.Pi * Mathf.Clamp01(0.1f + 0.62f * v))), g = off - (1f - v) * 4.2f;
                    return WgAt(head - dir * (tail * (1f - v) - size * 0.5f * v) + side * (Mathf.Cos(g) * q) + new Vector3(0f, 0f, Mathf.Sin(g) * q));
                }, 18, 5f, 0.8f, v => WcMid.Mix(WcCore, v * v).WithAlpha(0.95f * al * WgNear(off - (1f - v) * 4.2f)));
            }
            for (int s = 0; s < 2; s++)  // pressed up before it
            {
                float rr = size * (1.15f + 0.4f * s), k = s;
                WgStreak(v =>
                {
                    float g = (v - 0.5f) * 2.5f;
                    return WgAt(head + dir * (Mathf.Cos(g) * rr - k * 9f) + side * (Mathf.Sin(g) * rr * 1.1f));
                }, 12, 4f - s * 1.4f, 0.5f, v => WcCore.WithAlpha((0.95f - 0.35f * k) * al));
            }
            EfEnd();
        }

        /// A blade of wind flying out flat at `z`, drawn on from one end to the other (`way`: which).
        void WgBlade(float t, float dur, float r0, float r1, float half, float way, float z, float thick, bool glow)
        {
            float age = WgAge(t);
            if (age < 0f || age > dur)
                return;
            float u = age / dur, r = r0 + (r1 - r0) * WindClashMotion.Out(u), sweep = WindClashMotion.Out(u / 0.34f), al = u < 0.55f ? 1f : 1f - (u - 0.55f) / 0.45f;
            Func<float, float, float, Vector3> on = (v, back, lift) => WgRound(way * half * (1f - 2f * v * sweep), Mathf.Max(4f, r - back), Mathf.Max(3f, z + lift));
            WgBegin(new Vector3(r * 0.6f, 0f, z), out _);
            if (glow)
            {
                for (int i = 0; i < 6; i++)
                    WgPuffAt(on((i + 0.5f) / 6f, 2f, 0f), 17f, WcMid.WithAlpha(0.28f * al));
                EfEnd();
                return;
            }
            const int n = 22;
            float deep = 34f * (0.5f + 0.5f * (1f - u));
            for (int i = 0; i < n; i++)
            {
                float v0 = i / (float)n, v1 = (i + 1f) / n, w0 = Mathf.Sin(MathX.Pi * v0), w1 = Mathf.Sin(MathX.Pi * v1);
                WgQuad(on(v0, 0f, 0f), on(v1, 0f, 0f), on(v1, deep * w1, 2f), on(v0, deep * w0, 2f), WcMid.WithAlpha(0.6f * al * w0), WcMid.WithAlpha(0.6f * al * w1), WcDeep.WithAlpha(0f), WcDeep.WithAlpha(0f));
            }
            WgWind(v => on(v, 0f, 0f), 26, thick, 0.55f, WcMid, al);
            for (int i = 1; i <= WgN(4); i++)
            {
                int k = i;
                WgStreak(v => on(0.06f * k + v * (1f - 0.14f * k), 7f * k + 3f, k % 2 == 0 ? 4f : -4f), 20, 3f - 0.4f * k, 0.6f, v => (k % 2 == 0 ? WcCore : WcMid).WithAlpha((0.8f - 0.14f * k) * al));
            }
            for (int i = 0; i < WgN(9); i++)  // sparks of air thrown off its edge
            {
                float v = WgHash(i + 7), len = 16f + 20f * WgHash(i + 31), g = way * half * (1f - 2f * v * sweep), zz = z + 4f * (WgHash(i) - 0.5f);
                if (v <= sweep)
                    EfStick(WgRound(g, r - len * 0.3f, zz), WgRound(g, r + len * u, zz), 0.3f, 1.8f * al, WcCore.WithAlpha(0f), WcCore.WithAlpha(0.7f * al));
            }
            EfEnd();
        }

        static float WgFunnelR(float f, float top) => 4f + top * (0.25f * f + 0.75f * f * f);

        Vector3 WgFunnelAt(V2 foot, float h, float top, float f, float an, int j)
        {
            V2 c = foot + new V2(Mathf.Sin(wgT * 2.4f + j * 1.9f + f * 2.6f), Mathf.Cos(wgT * 1.9f + j * 2.7f + f * 2.6f)) * (7f * f);
            return EfV(c + V2.FromAngle(an) * WgFunnelR(f, top), Mathf.Max(0.6f, 1f + h * f));
        }

        /// A funnel of wind standing at `foot`: its skin, two coils climbing it, a ragged lip.
        void WgFunnel(V2 foot, float h, float top, int j, float a, float k)
        {
            if (a <= 0.01f || h < 2f)
                return;
            const int segs = 16, rows = 7;
            float spin = wgT * 21f + j * 1.3f;
            Rgba skin = GaleDeep.Mix(GaleMid, 0.55f + 0.45f * k);
            Vector3 fw = pvFwd;
            float fl = Mathf.Max(0.1f, Mathf.Sqrt(fw.x * fw.x + fw.y * fw.y));
            Func<float, float> back = an => (Mathf.Cos(an) * fw.x + Mathf.Sin(an) * fw.y) / fl;  // 1 its far side, -1 its near one
            for (int l = 0; l < rows; l++)
                for (int s = 0; s < segs; s++)
                {
                    float f0 = l / (float)rows, f1 = (l + 1f) / rows, a0 = s * MathX.Tau / segs, a1 = (s + 1) * MathX.Tau / segs, side = 1f - Mathf.Abs(back((a0 + a1) * 0.5f));
                    float al = (0.2f + 0.34f * side * side) * a, t0 = al * (1f - 0.35f * f0), t1 = al * (l == rows - 1 ? 0.12f : 1f - 0.35f * f1);
                    Rgba c = skin.Mix(GalePale, 0.5f * side * side);
                    WgQuad(WgFunnelAt(foot, h, top, f0, a0, j), WgFunnelAt(foot, h, top, f0, a1, j), WgFunnelAt(foot, h, top, f1, a1, j), WgFunnelAt(foot, h, top, f1, a0, j), c.WithAlpha(t0), c.WithAlpha(t0), c.WithAlpha(t1), c.WithAlpha(t1));
                }
            for (int i = 0; i < 2; i++)
            {
                float off = i * MathX.Pi + spin;
                WgStreak(v => WgFunnelAt(foot, h, top, v, off + v * 21f, j), 72, 3.4f, 0.72f, v =>
                {
                    float near = 0.5f - 0.5f * back(off + v * 21f);
                    return GaleMid.Mix(GaleWhite, 0.25f + 0.75f * near).WithAlpha((0.18f + 0.8f * near) * a);
                });
            }
            for (int i = 0; i < 3; i++)
            {
                float off = i * MathX.Tau / 3f + spin * 0.8f;
                WgStreak(v => WgFunnelAt(foot, h, top * (1.15f - 0.3f * v), 0.93f + 0.12f * (1f - v), off + v * 2.3f, j), 16, 3f, 0.7f, v => GalePale.Mix(GaleWhite, v).WithAlpha(0.8f * a));
            }
            EfPuff(foot, 3f, 12f, GalePale.WithAlpha(0.22f * a));
            float r = 9f + top * 0.4f;
            for (int i = 0; i < 5; i++)
            {
                float u = Mathf.Repeat(wgT / 0.55f + WgHash(j * 9 + i + 40), 1f), an = WgHash(j * 9 + i) * MathX.Tau + u * 2f;
                EfPuff(foot + V2.FromAngle(an) * (r * (0.5f + 1.1f * u)), 2f + 9f * u, 3f + 6f * u, GaleGrit.WithAlpha(1.2f * a * u * (1f - u)));
            }
        }

        /// A spout of air out of the floor.
        void WgGeyser(Vector3 px, float t, float r, float h, bool glow)
        {
            float age = WgAge(t);
            if (age < 0f || age > 0.56f)
                return;
            float u = age / 0.56f, up = WindClashMotion.Out(age / 0.16f), foot = WgSoft(u, 0.35f, 1f), al = 1f - WgSoft(u, 0.45f, 1f);
            V2 c = WgFlat(px);
            WgBegin(px, out _);
            if (glow)
            {
                EfPuff(c, 10f, r * 1.1f, WcMid.WithAlpha(0.34f * al));
                EfPuff(c, h * 0.5f * up, r * 0.9f, WcMid.WithAlpha(0.22f * al));
                EfEnd();
                return;
            }
            if (u < 0.5f)
                EfWave(c, r * (0.5f + 0.9f * WindClashMotion.Out(u * 2f)), 12f * (1f - u * 2f) + 1f, WcCore.WithAlpha(0.7f * (1f - u * 2f)), 24);
            WgFunnel(c, h * up * (1f + 0.25f * foot), r * (0.62f + 0.5f * foot) * (0.5f + 0.5f * up), 3, al, 0.8f);
            for (int i = 0; i < 5; i++)
            {
                float g = i * 2.4f, q = r * 0.5f * WgHash(i * 9), rise = Mathf.Repeat(age * 3.4f + WgHash(i * 4), 1f), x = Mathf.Cos(g) * q, y = Mathf.Sin(g) * q;
                EfStick(WgAt(px + new Vector3(x, y, h * rise)), WgAt(px + new Vector3(x * 1.3f, y * 1.3f, h * rise + 34f)), 0.4f, 3f, WcMid.WithAlpha(0f), WcCore.WithAlpha(0.8f * al * Mathf.Sin(MathX.Pi * rise)));
            }
            WgDust(px, r * 1.3f, age, 31, 7, 0.34f);
            EfEnd();
        }

        /// The air wound up between the hands, from `a` to `b`.
        void WgGather(Vector3 c, float a, float b, bool glow)
        {
            if (wgT < a || wgT > b)
                return;
            float u = (wgT - a) / (b - a), size = 4f + 15f * u, s = wgT;
            WgBegin(c, out Vector3 at);
            if (glow)
            {
                WgPuffAt(at, size * 2f, WcMid.WithAlpha(0.3f + 0.4f * u));
                EfEnd();
                return;
            }
            WgPuffAt(at, size * 0.8f, WcCore.WithAlpha(0.75f));
            for (int i = 0; i < WgN(9); i++)
            {
                float ph = Mathf.Repeat(s * 4.2f + i / 9f, 1f), g = i * 2.4f + s * 16f, tilt = WgHash(i) * 2f - 1f;
                int k = i;
                WgWind(v =>
                {
                    float q = Mathf.Max(0f, ph - 0.35f * (1f - v)), rr = Mathf.Lerp(size + 46f, size * 0.7f, WindClashMotion.Out(q)), h = g + q * 4f;
                    return WgAt(c + new Vector3(Mathf.Cos(h) * rr, Mathf.Sin(h) * rr, Mathf.Max(-24f, Mathf.Sin(h + k) * rr * 0.5f * tilt)));
                }, 12, 3f, 0.75f, WcMid, Mathf.Sin(ph * MathX.Pi) * Mathf.Min(1f, u * 4f));
            }
            EfEnd();
        }

        /// Point Blank: a blunt head of packed wind as wide as a door, its stream still coming off your palms.
        void WgRam(Vector3 from, float far, float half, float t, float dur, bool glow)
        {
            float age = WgAge(t);
            if (age < 0f || age > dur + 0.3f)
                return;
            float u = Mathf.Clamp01(age / dur), d = far * WindClashMotion.Out(u), al = 1f - WgSoft(age, dur * 0.66f, dur + 0.24f), root = d * WgSoft(age, 0.08f, dur + 0.05f) * 0.9f;
            float grow = 0.5f + 0.5f * WindClashMotion.Out(age / 0.14f), w = half * grow, tall = 30f * grow;
            Vector3 head = from + new Vector3(d, 0f, 0f);
            WgBegin(head, out Vector3 at);
            if (glow)
            {
                WgPuffAt(at, w * 1.25f, WcMid.WithAlpha(0.42f * al));
                WgPuffAt(WgAt(head - new Vector3(50f, 0f, 0f)), w * 0.8f, WcMid.WithAlpha(0.22f * al));
                EfEnd();
                return;
            }
            Func<float, float, float, Vector3> skin = (x, g, k) =>  // its outline: `x` ahead of the palms, `g` round it
            {
                float nose = 1f - Mathf.Clamp01((d + 20f - x) / 46f), body = Mathf.Sqrt(Mathf.Clamp01(1f - nose * nose)), thin = 0.3f + 0.7f * WgSoft(x, root - 30f, d);
                return WgAt(from + new Vector3(x, Mathf.Cos(g) * w * body * thin * k, Mathf.Max(3f - from.z, Mathf.Sin(g) * tall * body * thin * k)));
            };
            const int segs = 18, rows = 6;
            for (int l = 0; l < rows; l++)
                for (int s = 0; s < segs; s++)
                {
                    float x0 = d + 20f - 78f * Mathf.Pow(l / (float)rows, 1.5f), x1 = d + 20f - 78f * Mathf.Pow((l + 1f) / rows, 1.5f), a0 = s * MathX.Tau / segs, a1 = (s + 1) * MathX.Tau / segs;
                    float near = WgNear((a0 + a1) * 0.5f) * al * 0.62f, c0 = near * (1f - l / (float)rows), c1 = near * (1f - (l + 1f) / rows);
                    WgQuad(skin(x0, a0, 1f), skin(x0, a1, 1f), skin(x1, a1, 1f), skin(x1, a0, 1f), WcCore.WithAlpha(c0), WcCore.WithAlpha(c0), WcMid.WithAlpha(c1), WcMid.WithAlpha(c1));
                }
            for (int i = 0; i < WgN(9); i++)  // its stream
            {
                float g = i * MathX.Tau / WgN(9) + age * 10f;
                Rgba c = i % 2 == 0 ? WcMid : WcDeep.Mix(WcMid, 0.6f);
                WgStreak(v => skin(Mathf.Lerp(Mathf.Max(0f, root - 20f), d + 17f, v), g + v * 1.5f, 1f), 24, i % 3 == 0 ? 9f : 5.5f, 0.84f, v => c.Mix(WcCore, v * v * 0.8f).WithAlpha(0.9f * al * WgNear(g + v * 1.5f)));
            }
            for (int i = 0; i < 3; i++)  // rings round its nose
            {
                float x = d + 14f - 13f * i, k = i;
                WgStreak(v => skin(x, v * MathX.Tau + 1.5f, 1.04f + 0.08f * k), 30, 6f - 1.3f * i, 0.5f, v => WcCore.WithAlpha((0.95f - 0.25f * k) * al * WgNear(v * MathX.Tau + 1.5f)));
            }
            for (int s = -1; s <= 1; s += 2)  // the air thrown aside
                for (int i = 0; i < 2; i++)
                {
                    float q = s, o = 8f + 12f * i, k = i;
                    WgStreak(v => WgAt(from.x + d + 16f - 110f * (1f - v), q * (w + o + 26f * (1f - v)), 5f + 9f * (1f - v)), 12, 3.4f - i, 0.8f, v => WcCore.WithAlpha((0.7f - 0.25f * k) * al));
                }
            for (int i = 0; i < WgN(9); i++)
            {
                float x = 0.15f + 0.1f * i, v = age - dur * (1f - Mathf.Pow(Mathf.Max(0f, 1f - x), 0.33f));
                if (v > 0f && v < 0.5f)
                    EfPuff(WgFlat(from + new Vector3(d * x, (i % 2 == 0 ? 1f : -1f) * (w * 0.6f + 50f * v), 0f)), 4f + 20f * v, 6f + 18f * v, WgGrit.WithAlpha(0.34f * (1f - v / 0.5f)));
            }
            EfEnd();
        }

        /// A ring of wind standing on the floor, running out from you.
        void WgRing(float t, float r, float h, bool glow)
        {
            float age = WgAge(t);
            if (age < 0f || age > 0.5f)
                return;
            float u = age / 0.5f, al = (1f - u) * (1f - u * 0.4f), rr = r * (0.16f + 0.84f * WindClashMotion.Out(u * 1.15f));
            WgBegin(Vector3.zero, out _);
            if (glow)
            {
                EfWave(wgO, rr, h * 0.8f, WcMid.WithAlpha(0.34f * al));
                EfEnd();
                return;
            }
            EfWave(wgO, rr, h * (1f - 0.5f * u), WcMid.WithAlpha(0.75f * al), 48, 0f, MathX.Tau, 0.55f);
            EfWave(wgO, rr * 0.93f, h * 0.5f * (1f - u), WcCore.WithAlpha(0.85f * al), 48, 0f, MathX.Tau, 0.4f);
            for (int i = 0; i < WgN(9); i++)
            {
                float g = i * MathX.Tau / WgN(9) + age * 3f, z = 4f + h * 0.7f * WgHash(17 + i);
                WgWind(v => WgRound(g + v * 0.9f, rr * (0.9f + 0.1f * v), z), 12, 4f, 0.7f, i % 2 == 0 ? WcMid : WcCore, al);
            }
            WgDust(Vector3.zero, r * 0.95f, age, 17, 14, 0.4f);
            EfEnd();
        }

        // --- Whirl: round you ------------------------------------------------------------------------------------------------

        /// Wind drawn in to you from all round.
        void WgSuck(float t, float dur, float r, int n, bool glow)
        {
            float age = wgT - t + 0.08f;
            if (age < 0f || age > dur + 0.26f)
                return;
            WgBegin(new Vector3(20f, 0f, 24f), out Vector3 at);
            if (glow)
            {
                WgPuffAt(at, 34f, WcMid.WithAlpha(0.4f * Mathf.Sin(MathX.Pi * Mathf.Clamp01(age / (dur + 0.26f)))));
                EfEnd();
                return;
            }
            n = WgN(n);
            for (int i = 0; i < n; i++)
            {
                float g = MathX.Tau * (i + 0.5f) / n, q = (age - 0.13f * WgHash(i + 3)) / (dur + 0.05f);
                if (q <= 0f || q > 1.2f)
                    continue;
                float r0 = r * (0.55f + 0.45f * WgHash(i + 9)), z = 5f + 34f * WgHash(i + 21);
                WgWind(v =>
                {
                    float s = Mathf.Clamp01(q * 1.05f - 0.34f * (1f - v));
                    s = s * s * (1.6f - 0.6f * s);
                    return WgRound(g + 1.5f * s, Mathf.Lerp(r0, 16f, s), Mathf.Lerp(z, 28f, s));
                }, 16, i % 3 == 0 ? 6f : 3.4f, 0.82f, i % 3 == 0 ? WcMid : i % 3 == 1 ? WcDeep.Mix(WcMid, 0.5f) : WcCore, Mathf.Sin(MathX.Pi * Mathf.Clamp01(q / 1.2f)));
            }
            for (int k = 0; k < 2; k++)
            {
                float q = Mathf.Clamp01((age - 0.07f * k) / (dur + 0.06f));
                EfWave(wgO, Mathf.Lerp(r * 0.95f, 24f, q * q), 15f, WcCore.WithAlpha(0.45f * Mathf.Sin(MathX.Pi * q)), 40, 0f, MathX.Tau, -0.5f);
            }
            EfEnd();
        }

        /// Ribbons of wind going round you, from `a` to `b`.
        void WgTurn(float a, float b, float r, bool glow)
        {
            if (wgT < a || wgT > b + 0.14f)
                return;
            float age = wgT - a, al = WgSoft(age, 0f, 0.08f) * (1f - WgSoft(wgT, b - 0.06f, b + 0.14f)), far = r * (0.35f + 0.65f * WindClashMotion.Out(age / 0.2f)) * (1f + 0.25f * WgSoft(wgT, b - 0.05f, b + 0.14f));
            WgBegin(Vector3.zero, out _);
            if (glow)
            {
                EfWave(wgO, far, 18f, WcMid.WithAlpha(0.3f * al));
                EfEnd();
                return;
            }
            EfWave(wgO, far, 20f, WcMid.WithAlpha(0.5f * al), 44, 0f, MathX.Tau, 0.5f);
            for (int i = 0; i < WgN(15); i++)
            {
                int band = i % 3;
                float rr = far * (0.52f + 0.24f * band + 0.04f * WgHash(i)), z = 6f + 15f * band + 9f * WgHash(i + 40), g = i * 1.9f + age * (15f - 2.4f * band), len = 1.2f + 0.9f * WgHash(i + 11), tilt = 0.1f * (WgHash(i + 3) - 0.5f);
                WgWind(v =>
                {
                    float h = g - len * (1f - v);
                    return WgRound(h, rr, Mathf.Max(3f, z + tilt * rr * Mathf.Cos(h)));
                }, 16, band == 2 ? 6f : 3.6f, 0.78f, band == 1 ? WcDeep.Mix(WcMid, 0.55f) : band == 2 ? WcMid : WcCore, al * (0.95f - 0.15f * band));
            }
            WgDust(Vector3.zero, far, Mathf.Repeat(age, 0.5f), 17 + (int)(age / 0.5f), 7, 0.24f * al);
            EfEnd();
        }

        /// The Twister: thrown down `x` px ahead, it stands and turns from `a` to `b`.
        void WgTwister(float x, float size, float a, float b, bool glow)
        {
            if (wgT < a || wgT > b + 0.16f)
                return;
            float age = wgT - a, up = WindClashMotion.Out((age - 0.02f) / 0.24f), al = 1f - WgSoft(wgT, b - 0.08f, b + 0.16f);
            Vector3 c = new Vector3(Mathf.Lerp(26f, x, WindClashMotion.Out(age / 0.14f)), 0f, 0f);
            V2 foot = WgFlat(c);
            WgBegin(c, out _);
            if (glow)
            {
                EfPuff(foot, 30f, 40f * size, WcMid.WithAlpha(0.32f * al));
                EfPuff(foot, 70f, 44f * size, WcMid.WithAlpha(0.22f * al));
                EfEnd();
                return;
            }
            WgFunnel(foot, 104f * up, 46f * size * up * (1f + 0.7f * (1f - al)), 1, al, 0.55f);
            EfWave(foot, 74f * size * up, 10f, WcCore.WithAlpha(0.4f * al), 40, 0f, MathX.Tau, 0.5f);
            for (int i = 0; i < WgN(7); i++)
            {
                float g = i * 0.9f + age * 13f, rr = (40f + 34f * WgHash(i)) * size * up, z = 5f + 20f * WgHash(i + 5);
                WgWind(v =>
                {
                    float h = g - 1.5f * (1f - v), q = rr * (1f + 0.25f * (1f - v));
                    return WgAt(c + new Vector3(Mathf.Cos(h) * q, Mathf.Sin(h) * q, z));
                }, 14, 3.6f, 0.8f, i % 2 == 0 ? WcMid : WcCore, 0.85f * al);
            }
            EfEnd();
        }

        /// Lifted off the floor by it (`way` 1: thrown forward).
        void WgJet(float t, float way, bool glow)
        {
            float age = WgAge(t);
            if (age < 0f || age > 0.42f)
                return;
            float u = age / 0.42f, al = 1f - u;
            WgBegin(Vector3.zero, out _);
            if (glow)
            {
                EfPuff(wgO, 8f, 34f * (0.5f + u), WcMid.WithAlpha(0.45f * al));
                EfEnd();
                return;
            }
            EfWave(wgO, 48f * WindClashMotion.Out(u), 14f * al + 1f, WcCore.WithAlpha(0.8f * al));
            for (int i = 0; i < WgN(7); i++)
            {
                float g = i * MathX.Tau / WgN(7) + age * 12f;
                WgWind(v =>
                {
                    float f = WindClashMotion.Out(u * 1.3f) * (0.3f + 0.7f * v), h = g + f * 3f;
                    return WgAt(Mathf.Cos(h) * 20f - way * 30f * (1f - f), Mathf.Sin(h) * 20f, 2f + 52f * f * (1f - 0.5f * way));
                }, 12, 4f, 0.5f, WcMid, al);
            }
            WgDust(Vector3.zero, 52f, age, 91, 9, 0.4f);
            EfEnd();
        }

        /// The sky's own weight of air coming down round you (it lands at `t`), and off over the floor.
        void WgFall(float t, float r, bool glow)
        {
            float age = wgT - t, u = (age + 0.16f) / 0.16f;
            if (age < -0.16f || age > 0.45f)
                return;
            WgBegin(Vector3.zero, out _);
            if (glow)
            {
                if (age >= 0f)
                    EfPuff(wgO, 8f, r * 0.55f, WcMid.WithAlpha(0.5f * (1f - age / 0.45f)));
                EfEnd();
                return;
            }
            int n = WgN(26);
            for (int i = 0; i < n; i++)
            {
                float g = i * 2.4f, rr = r * 0.82f * Mathf.Sqrt((i + 0.5f) / n), q = Mathf.Clamp01((u - 0.3f * WgHash(i)) / 0.75f);
                if (age < 0.06f && q > 0f)
                {
                    float z = 210f * (1f - q * q);
                    EfStick(WgRound(g, rr, z + 2f), WgRound(g, rr, z + 30f + 62f * q), i % 3 == 0 ? 5f : 3f, 0.3f, (i % 2 == 0 ? WcCore : WcMid).WithAlpha(0.9f * (age < 0f ? 1f : 1f - age / 0.06f)), WcMid.WithAlpha(0f));
                }
                if (age < 0f)
                    continue;
                float v0 = age / 0.45f, d = rr + 60f * WindClashMotion.Out(v0);
                WgStreak(v => WgRound(g + 0.9f * v + v0 * 0.6f, Mathf.Lerp(rr * 0.7f, d, v), 3f + 16f * v * v * v0), 9, 4.2f, 0.75f, v => WcCore.Mix(WcMid, 1f - v).WithAlpha(0.85f * (1f - v0)));
            }
            if (age >= 0f)
                EfWave(wgO, r * 0.6f * WindClashMotion.Out(age / 0.2f), 26f * (1f - age / 0.45f), WcCore.WithAlpha(0.6f * (1f - age / 0.45f)), 48, 0f, MathX.Tau, 0.8f);
            EfEnd();
        }

        // --- The switches ----------------------------------------------------------------------------------------------------

        /// The wind left behind you as you run: `way` is where you were at each moment, `al` how much of it is left.
        void WgWake(Func<float, V2> way, float from, float to, float al, bool glow)
        {
            if (to - from < 0.004f || al <= 0.01f)
                return;
            V2 c = way(to);
            EfBegin(c, 26f);
            if (glow)
            {
                EfPuff(c, 26f, 30f, WcMid.WithAlpha(0.35f * al));
                EfEnd();
                return;
            }
            for (int i = 0; i < WgN(9); i++)
            {
                float y = (i - 4f) * 5f, z = 8f + 9f * (i * 4 % 5), cut = 0.5f * WgHash(i), k = i;
                WgWind(v =>
                {
                    float s = Mathf.Lerp(Mathf.Lerp(from, to, cut), to, v), o = y * (1f + 0.9f * (1f - v)) + 3f * Mathf.Sin(v * 9f + k);
                    return EfV(way(s) + wgSide * o, z);
                }, 22, i % 2 == 0 ? 5f : 3f, 0.85f, i % 3 == 0 ? WcCore : WcMid, al);
            }
            EfEnd();
        }

        /// A wall of wind shoved out flat across the front.
        void WgWall(float t, float far, float half, bool glow)
        {
            float age = WgAge(t);
            if (age < 0f || age > 0.5f)
                return;
            float u = age / 0.5f, r = 26f + (far - 26f) * WindClashMotion.Out(u), al = 1f - WgSoft(u, 0.45f, 1f), h = 58f * WindClashMotion.Out(u / 0.3f) * (1f - 0.35f * u);
            WgBegin(new Vector3(r * 0.7f, 0f, 20f), out _);
            if (glow)
            {
                WgBank(r, h * 0.8f, half, 0.35f, WcMid.WithAlpha(0.34f * al), WcMid.WithAlpha(0f));
                EfEnd();
                return;
            }
            for (int i = 2; i >= 0; i--)
            {
                Rgba k = i == 0 ? WcCore : i == 1 ? WcMid : WcDeep;
                WgBank(Mathf.Max(6f, r - 15f * i), h * (1f - 0.22f * i), half * (1f - 0.05f * i), 0.35f, k.WithAlpha((0.6f - 0.14f * i) * al), k.WithAlpha(0f));
            }
            for (int i = 0; i < WgN(9); i++)
            {
                float z = 4f + h * i / 9f, s = (i % 2 == 0 ? 1f : -1f) * half * (0.75f + 0.25f * WgHash(i)), rr = r + z * 0.35f - 11f * WgHash(i + 2);
                WgWind(v => WgRound(s * (v * 1.9f - 0.95f), rr, 2f + z * Mathf.Sin(MathX.Pi * (0.08f + 0.84f * v))), 22, i % 3 == 0 ? 6f : 3.4f, 0.65f, i % 2 == 0 ? WcMid : WcCore, al);
            }
            for (int i = 0; i < WgN(12); i++)
            {
                float g = half * 0.95f * (i / 11f * 2f - 1f), z = 8f + 30f * WgHash(i + 9);
                EfStick(WgRound(g, Mathf.Max(20f, r - 70f - 30f * WgHash(i)), z), WgRound(g, r - 12f, z), 0.3f, 2.4f, WcMid.WithAlpha(0f), WcCore.WithAlpha(0.6f * al));
            }
            for (int i = 0; i < WgN(9); i++)
                WgPuffAt(WgRound(half * 0.9f * (i / 8f * 2f - 1f), r * 0.86f, 4f + 12f * u), 7f + 13f * u, WgGrit.WithAlpha(0.3f * (1f - u)));
            EfEnd();
        }

        /// The Thunderclap: a flat crack of air between the hands (`px`), a ball of it bursting, a wall out to either side.
        void WgClap(Vector3 px, float t, float far, bool glow)
        {
            WgWall(t, far, 1.45f, glow);
            float age = WgAge(t), u = age / 0.4f, al = 1f - u;
            if (age < 0f || u > 1f)
                return;
            WgBegin(px, out Vector3 at);
            if (glow)
            {
                WgPuffAt(at, 24f + 46f * WindClashMotion.Out(u), WcCore.WithAlpha(0.5f * al * al));
                EfEnd();
                return;
            }
            if (age < 0.07f)
                WgPuffAt(at, 22f, WcCore.WithAlpha(1f - age / 0.07f));
            for (int i = 0; i < 16; i++)
            {
                float g = i * MathX.Tau / 16f + 0.2f * WgHash(i), l = (i % 2 == 0 ? 92f : 60f) * WindClashMotion.Out(u * 1.4f);
                Vector3 d = new Vector3(0.35f * Mathf.Cos(g * 2f) + 0.25f, Mathf.Cos(g), Mathf.Sin(g) * 0.75f);
                EfStick(WgAt(px + d * (l * (0.25f + 0.7f * u))), WgAt(px + d * l), 5f * al, 0.3f, WcCore.WithAlpha(0.95f * al), WcMid.WithAlpha(0f));
            }
            for (int i = 0; i < 2; i++)
            {
                float rr = (40f + 40f * i) * WindClashMotion.Out(u) + 4f;
                WgStreak(v => WgAt(px + new Vector3(12f * u, Mathf.Cos(v * MathX.Tau) * rr, Mathf.Max(2f - px.z, Mathf.Sin(v * MathX.Tau) * rr * 0.8f))), 36, 6f * al, 0.5f, v => WcCore.WithAlpha(0.95f * al));
            }
            EfEnd();
        }
    }
}
