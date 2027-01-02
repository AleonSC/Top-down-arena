using System;
using System.Collections.Generic;
using UnityEngine;

namespace Arena
{
    /// The Spirit Chalk's Living Drawings and Whale Breach in the 3D view (rules and timing: Core/SpiritChalk.cs; what was picked: Docs/SpiritChalkRework.md).
    ///   - The body's three strokes and the Whale Breach are SummonerMoves.cs's (its SmKit), begun as FxKind.ChalkStep comes in.
    ///   - A drawing is strokes of chalk a hand keeps redrawing (CkBoil), its body filled with deep blue: a CkArt, made once for each pose it takes.
    ///     First flat on the floor, stroke by stroke, then up off it (CkShow).
    ///   - The crane and the fox go by the newest FxKind.ChalkLeg told of them (CkTick, once a frame): from where they were last drawn, after whoever they're
    ///     going for as they are on this screen. The tiger, the whale, its water and its rain are drawn from the age of their own ChalkStep.
    /// With Visual effects off: the drawings and the rings on the floor, without their dust and light.
    public partial class ArenaApp
    {
        static readonly Rgba CkCore = new Rgba(0.95f, 0.99f, 1f), CkGlow = new Rgba(0.42f, 0.74f, 1f), CkDeep = new Rgba(0.22f, 0.46f, 1f), CkFill = new Rgba(0.1f, 0.24f, 0.62f), CkDust = new Rgba(0.8f, 0.89f, 1f);
        const float CkTrail = 0.34f, CkPopLife = 0.26f, CkCrumble = 0.28f;  // s
        const float CkFoxSize = 1.55f, CkCraneSize = 1.3f, CkTigerSize = 2.05f, CkWhaleSize = 1.75f;

        // --- The drawings: strokes, each point (ahead, to its right, up) -------------------------------------------------------------

        sealed class CkArt
        {
            public readonly List<Vector3[]> Lines = new List<Vector3[]>();
            public readonly List<bool> Fill = new List<bool>();
            public readonly List<float> W = new List<float>();

            /// A stroke through these points, rounded; `fill`: closed, and filled in.
            public void Add(bool fill, float w, params float[] q)
            {
                int m = q.Length / 3;
                var src = new Vector3[m];
                for (int i = 0; i < m; i++)
                    src[i] = new Vector3(q[i * 3], q[i * 3 + 1], q[i * 3 + 2]);
                var way = new Vector3[(m - 1) * 3 + 1];
                for (int i = 0; i < m - 1; i++)
                    for (int j = 0; j < 3; j++)
                    {
                        Vector3 a = src[i > 0 ? i - 1 : fill ? m - 2 : 0], b = src[i], c = src[i + 1], d = src[i + 2 < m ? i + 2 : fill ? 1 : m - 1];
                        float u = j / 3f, u2 = u * u, u3 = u2 * u;
                        way[i * 3 + j] = (b * 2f + (c - a) * u + (a * 2f - b * 5f + c * 4f - d) * u2 + (b * 3f - a - c * 3f + d) * u3) * 0.5f;
                    }
                way[way.Length - 1] = src[m - 1];
                Lines.Add(way);
                Fill.Add(fill);
                W.Add(w);
            }
        }

        const int CkPoses = 24;
        static readonly CkArt[] ckCranes = new CkArt[CkPoses], ckFoxes = new CkArt[CkPoses], ckTigers = new CkArt[CkPoses * 5], ckWhales = new CkArt[CkPoses];

        /// The pose nearest `v` (-1 to 1) of those made, and the value it's made for.
        static int CkPose(ref float v)
        {
            int i = Mathf.Clamp(Mathf.RoundToInt((v + 1f) * 0.5f * (CkPoses - 1)), 0, CkPoses - 1);
            v = i * 2f / (CkPoses - 1) - 1f;
            return i;
        }

        /// A crane, its wings down (-1) to up (1).
        static CkArt CkCrane(float flap)
        {
            int i = CkPose(ref flap);
            if (ckCranes[i] != null)
                return ckCranes[i];
            var a = ckCranes[i] = new CkArt();
            float up = 0.25f + 0.75f * flap, c = Mathf.Cos(up), s = Mathf.Sin(up), c2 = Mathf.Cos(up * 1.35f - 0.15f), s2 = Mathf.Sin(up * 1.35f - 0.15f);
            a.Add(false, 1.8f, -14, 2, -1, -28, 2, -3, -42, 2, -1);
            a.Add(false, 1.8f, -14, -2, 0, -28, -2, -1, -41, -2, 2);
            for (int k = -1; k <= 1; k += 2)
            {
                a.Add(true, 2.2f, 8, 0, 5, 9, k * 18 * c, 5 + 18 * s, -3, k * 46 * c2, 5 + 46 * s2, -12, k * 34 * c2, 3 + 33 * s2, -13, k * 20 * c, 3 + 18 * s, -12, 0, 4, 8, 0, 5);
                a.Add(false, 1.3f, 4, k * 16 * c, 5 + 16 * s, -9, k * 34 * c2, 4 + 34 * s2);
                a.Add(false, 1.3f, 0, k * 10 * c, 5 + 10 * s, -11, k * 24 * c, 4 + 22 * s);
            }
            a.Add(true, 2.2f, 38, 0, 15, 27, 0, 19, 20, 0, 15, 12, 0, 8, 0, 0, 6, -14, 0, 6, -28, 0, 11, -16, 0, 0, 0, 0, -5, 11, 0, 1, 20, 0, 9, 26, 0, 14, 38, 0, 15);
            a.Add(false, 2.6f, 25, 0, 17, 26.5f, 0, 17);
            return a;
        }

        static CkArt CkFox(float run)
        {
            int i = CkPose(ref run);
            return ckFoxes[i] ?? (ckFoxes[i] = CkBeastArt(run, false, 0f));
        }

        static CkArt CkTiger(float run, float jaw)
        {
            int i = CkPose(ref run), j = Mathf.Clamp(Mathf.RoundToInt(jaw * 4f), 0, 4);
            return ckTigers[i * 5 + j] ?? (ckTigers[i * 5 + j] = CkBeastArt(run, true, j / 4f));
        }

        /// A four-legged one: run -1 gathered, 1 stretched; cat: a tiger, or a fox; jaw 0-1 open.
        static CkArt CkBeastArt(float run, bool cat, float jaw)
        {
            var a = new CkArt();
            float ar = -run * 3f, th = cat ? 4.2f : 2.6f, deep = cat ? 3f : 1f;
            for (int k = -1; k <= 1; k += 2)  // (the far legs first)
            {
                float r = Mathf.Clamp(run + k * 0.25f, -1.2f, 1.2f), y = k * 4.5f, lift = 6f * Mathf.Abs(r), fx = 16 + 17 * r, bx = -15 - 19 * r, kx = 17 + 9 * r, hx = -19 - 6 * r, w = cat ? 2.3f : 1.9f;
                a.Add(true, w, 11, y, 3, kx - th, y, -6 + lift * 0.5f, fx - th * 0.7f, y, -15 + lift, fx - 1, y, -19 + lift, fx + 8, y, -19 + lift, fx + 8, y, -16 + lift, fx + th * 0.8f, y, -14 + lift,
                    kx + th, y, -5 + lift * 0.5f, 21, y, 6);
                a.Add(true, w, -22, y, 9, hx - th, y, -3 + lift * 0.3f, hx - 1 - th * 0.4f, y, -9 + lift * 0.6f, bx - th * 0.5f, y, -16 + lift, bx, y, -19 + lift, bx + 8, y, -19 + lift, bx + 8, y, -16 + lift,
                    bx + th, y, -13 + lift, hx + th + 1, y, -7 + lift * 0.5f, -10, y, 0);
            }
            if (cat)
            {
                a.Add(false, 3.4f, -22, 0, 10, -32, 0, 7, -41, 0, 12, -46, 0, 22, -42, 0, 30, -36, 0, 29);
                a.Add(true, 2.6f, 38, 0, 13, 35, 0, 19, 29, 0, 23, 26, 0, 29, 21, 0, 24, 12, 0, 18 + ar, -4, 0, 14 + ar, -19, 0, 14, -24, 0, 7, -19, 0, 0, -6, 0, -deep, 9, 0, -deep, 19, 0, 1, 27, 0, 6, 33, 0, 9, 38, 0, 13);
                a.Add(true, 2.2f, 25, 0, 7, 31, 0, 5 - 6 * jaw, 37, 0, 8 - 9 * jaw, 33, 0, 9 - 3 * jaw, 27, 0, 10);
                for (int i = 0; i < 6; i++)  // stripes
                {
                    float x = 13 - 6 * i;
                    a.Add(false, 2f, x, 0, 16 + ar - (i > 1 ? 2f : 0f), x - 2.5f, 0, 10 + ar * 0.6f, x - 1.5f, 0, 5);
                }
                a.Add(false, 1.8f, 24, 0, 24, 21, 0, 17);
                a.Add(false, 3f, 30.5f, 0, 18.5f, 32f, 0, 18.5f);
                return a;
            }
            a.Add(true, 2f, -17, 0, 9, -27, 0, 17, -41, 0, 20, -55, 0, 13, -42, 0, 7, -28, 0, 4, -18, 0, 4);
            a.Add(true, 2f, 42, 0, 9, 31, 0, 16, 28, 0, 19, 26, 0, 30, 20, 0, 19, 11, 0, 13 + ar, -4, 0, 10 + ar, -17, 0, 11, -20, 0, 4, -8, 0, -deep, 8, 0, -deep, 18, 0, 2, 28, 0, 5, 42, 0, 9);
            a.Add(false, 2.4f, 30f, 0, 13f, 31.5f, 0, 13f);
            return a;
        }

        /// A whale, its tail down (-1) to up (1).
        static CkArt CkWhale(float wag)
        {
            int n = CkPose(ref wag);
            if (ckWhales[n] != null)
                return ckWhales[n];
            var a = ckWhales[n] = new CkArt();
            float f = 8f * wag;
            for (int k = -1; k <= 1; k += 2)
                a.Add(true, 2.4f, -58, 0, 7 + f * 0.6f, -72, k * 9, 12 + f, -86, k * 27, 17 + f * 1.3f, -74, k * 13, 7 + f, -66, 0, 5 + f * 0.8f, -58, 0, 7 + f * 0.6f);
            a.Add(true, 2.4f, 18, -12, -8, 2, -24, -19, -12, -30, -22, -8, -18, -14, 6, -12, -9, 18, -12, -8);
            a.Add(true, 3f, 64, 0, 3, 58, 0, 14, 38, 0, 24, 8, 0, 27, -22, 0, 20, -48, 0, 9 + f * 0.4f, -64, 0, 8 + f * 0.7f, -62, 0, 3 + f * 0.7f, -44, 0, 0 + f * 0.3f, -18, 0, -11, 14, 0, -18, 42, 0, -15, 58, 0, -7, 64, 0, 3);
            for (int i = 0; i < 4; i++)
                a.Add(false, 1.5f, 57 - 3 * i, 0, -5 - 2.6f * i, 34 - 2 * i, 0, -8 - 2.6f * i, 6 + 2 * i, 0, -9 - 2.4f * i);
            a.Add(false, 2f, 63, 0, 1, 48, 0, 0, 36, 0, 3, 31, 0, 0);
            a.Add(true, 2.6f, 18, 12, -8, 2, 24, -19, -12, 30, -22, -8, 18, -14, 6, 12, -9, 18, 12, -8);
            a.Add(false, 3.4f, 36, 0, 8, 38, 0, 8);
            a.Add(false, 1.3f, 32, 0, 11, 37, 0, 13, 42, 0, 11);
            return a;
        }

        // --- Chalk --------------------------------------------------------------------------------------------------------------------

        /// A hand redraws it eight times a second: how far off this point is just now.
        float CkBoil(int i, float by) => (Hash01(i * 31 + 17 * ((int)(juiceClock * 8f) & 1023) + 5) - 0.5f) * 2f * by;

        /// A line of chalk in the air.
        void CkLine(Vector3 a, Vector3 b, float w, float al)
        {
            if (al <= 0.01f)
                return;
            if (fxOn)
                EfStick(a, b, w * 3.4f, w * 3.4f, CkGlow.WithAlpha(0.24f * al), CkGlow.WithAlpha(0.24f * al));
            EfStick(a, b, w, w, CkCore.WithAlpha(0.97f * al), CkCore.WithAlpha(0.97f * al));
        }

        /// A grain of chalk.
        void CkChip(Vector3 p, float s, float a, int i)
        {
            if (a <= 0.02f || s < 0.2f || FxCalm && i % 2 == 1)
                return;
            p.z = Mathf.Max(1f, p.z);
            Vector3 d = OrbFace(i * 1.9f + juiceClock * 5f) * s;
            EfStick(p - d, p + d, s, s * 0.7f, CkCore.WithAlpha(a), CkDust.WithAlpha(a));
        }

        /// The chalk where it draws.
        void CkNib(Vector3 p)
        {
            if (!fxOn)
                return;
            float t = juiceClock;
            EfPuff(OrbXY(p), p.z, 11f, CkGlow.WithAlpha(0.5f));
            EfPuff(OrbXY(p), p.z, 4.4f, CkCore);
            for (int i = 0; i < 6; i++)
            {
                float u = MathX.Fmod(t * 5f + OrbRnd(i), 1f);
                V2 d = V2.FromAngle(OrbRnd(i + (int)(t * 5f + OrbRnd(i)) * 7) * MathX.Tau);
                CkChip(p + new Vector3(d.X * 18f * u, d.Y * 15f * u, 24f * u * (1.2f - u)), 2.1f, 1f - u, i);
            }
        }

        void CkPuffs(Vector3 at, float r, float age, int n, int seed, float life = 0.55f)
        {
            if (age < 0f || age > life || !fxOn)
                return;
            float k = age / life;
            for (int i = 0; i < n; i++)
            {
                V2 d = V2.FromAngle(OrbRnd(i + seed) * MathX.Tau);
                float far = r * (0.35f + 0.8f * OrbRnd(i + seed + 20)) * OrbEase(k, 0f, 1f);
                EfPuff(new V2(at.x + d.X * far, at.y + d.Y * far), at.z + 5f + 22f * OrbRnd(i + seed + 40) * k, r * (0.2f + 0.3f * k), CkDust.WithAlpha(0.34f * (1f - k)));
                CkChip(at + new Vector3(d.X, d.Y, 0f) * (far * 1.5f) + new Vector3(0f, 0f, 6f + 70f * OrbRnd(i + seed + 60) * k * (1.4f - k)), 2.2f * (1f - 0.5f * k), 1f - k, i);
            }
        }

        /// A hit: a burst of chalk strokes.
        void CkHit(Vector3 p, float r, float age)
        {
            if (age < 0f || age > CkPopLife)
                return;
            float k = age / CkPopLife, e = OrbEase(k, 0f, 1f);
            EfPuff(OrbXY(p), p.z, r * (1f - k), CkCore.WithAlpha(0.85f));
            OrbHoop(p, r * (0.5f + 1.3f * e), 0f, MathX.Pi / 2f - 0.64f, 3.2f * (1f - k) + 0.3f, CkGlow.WithAlpha(1f - k), 20);
            for (int i = 0; i < 9; i++)
            {
                Vector3 d = OrbFace(i * MathX.Tau / 9f + p.x);
                EfStick(p + d * (r * (0.5f + 1.2f * k)), p + d * (r * (0.9f + 2.1f * e)), 4f * (1f - k), 0.6f, CkCore.WithAlpha(1f - k), CkGlow.WithAlpha(1f - k));
            }
        }

        /// A big one landing on the floor.
        void CkBurst(V2 c, float R, float age, int seed, float high)
        {
            if (age < 0f || age > 1f)
                return;
            float e = OrbEase(age, 0f, 0.32f), k = OrbLin(age, 0f, 0.46f), f = 1f - OrbLin(age, 0.1f, 1f);
            EfBegin(c);
            EfDown();
            FanGradient(c, R, CkCore.WithAlpha(0.6f * f), CkDeep.WithAlpha(0.18f * f), 40);
            Arc(c, R, 2.8f, CkCore.WithAlpha(0.9f * f), 56);
            if (k < 1f)
                Arc(c, R * e, 9f * (1f - k) + 1.5f, CkCore.WithAlpha(1f - k), 56);
            for (int i = 0; i < 22; i++)  // streaks dragged out over the floor
            {
                V2 d = V2.FromAngle((i + 0.6f * OrbRnd(i + seed)) * MathX.Tau / 22f);
                float a = R * (0.3f + 0.2f * OrbRnd(i + seed + 9)), b = R * (0.65f + 0.5f * OrbRnd(i + seed + 19)) * e;
                if (b > a)
                    Line(c + d * a, c + d * b, 3.6f, CkCore.WithAlpha(0.85f * f));
            }
            EfUp();
            if (k < 1f && fxOn)
            {
                EfWave(c, R * e, 62f * high * (1f - k) + 4f, CkCore.WithAlpha(0.85f * (1f - k)), 52);
                EfWave(c, R * 0.6f * e, 90f * high * (1f - k), CkGlow.WithAlpha(0.7f * (1f - k)), 44);
            }
            EfEnd();
            if (!fxOn)
                return;
            CkPuffs(Orb3(c, 4f), R * 0.8f, age, FxCalm ? 8 : 16, seed, 0.95f);
            for (int i = 0; i < 28; i++)
            {
                float life = 0.5f + 0.5f * OrbRnd(i + seed + 57), u = age / life;
                if (u < 1f)
                    CkChip(Orb3(c + V2.FromAngle(OrbRnd(i + seed + 9) * MathX.Tau) * (R * (0.3f + 0.9f * OrbRnd(i + seed + 31)) * OrbEase(u, 0f, 1f)), 8f + 190f * high * OrbRnd(i + seed + 77) * u * (1f - u) * 2f), 3.6f * (1f - 0.5f * u), 1f - u * u, i);
            }
        }

        /// The way a drawing of a beast's side is turned: where it's heading, but never so far up or down the screen that it's seen edge on.
        static V2 CkSide(V2 to, ref bool left)
        {
            if (Mathf.Abs(to.X) > 0.15f)
                left = to.X < 0f;
            float x = Mathf.Max(0.72f, Mathf.Abs(to.X));
            return new V2(left ? -x : x, Mathf.Clamp(to.Y, -0.69f, 0.69f)).Normalized();
        }

        readonly List<Vector3> ckAt = new List<Vector3>();  // (one stroke's points, as they stand)

        /// A drawing at `at`, heading `to`, its nose up by `tilt`; stand 0 flat on the floor, 1 upright; shown 0-1 how much of it is drawn; gone 0-1 crumbling.
        void CkShow(CkArt art, Vector3 at, V2 to, float tilt, float size, float stand, float shown, float gone, int seed)
        {
            float al = 1f - gone;
            if (al <= 0.02f || shown <= 0f)
                return;
            V2 sd = to.Orthogonal();
            if (sd.Y < 0f)
                sd = sd * -1f;
            float ct = Mathf.Cos(tilt), st = Mathf.Sin(tilt), cs = Mathf.Cos(stand * MathX.Pi / 2f), ss = Mathf.Sin(stand * MathX.Pi / 2f), off = 0.6f + 8f * gone, thick = Mathf.Min(1.9f, 0.5f + 0.62f * size);
            for (int n = 0; n < art.Lines.Count; n++)
            {
                float q = Mathf.Clamp01(shown * (art.Lines.Count * 0.35f + 1f) - n * 0.35f);
                if (q <= 0f)
                    continue;
                var way = art.Lines[n];
                bool shut = art.Fill[n];
                int last = way.Length - 1;
                ckAt.Clear();
                Vector3 mid = Vector3.zero;
                for (int i = 0; i <= last; i++)
                {
                    int id = seed + n * 50 + (shut && i == last ? 0 : i);
                    Vector3 p = way[i];
                    float f = (p.x * ct - p.z * st) * size + CkBoil(id, off), u = (p.x * st + p.z * ct) * size + CkBoil(id + 400, off) + 16f * gone * OrbRnd(id);
                    ckAt.Add(new Vector3(at.x + to.X * f + sd.X * p.y * size, at.y + to.Y * f + sd.Y * p.y * size - u * cs, at.z + u * ss + 1f - stand));
                    if (i < last)
                        mid += ckAt[i] / last;
                }
                int upto = Mathf.Max(1, Mathf.CeilToInt(last * q));
                if (shut && q > 0.95f)
                    CkFilled(mid, al);
                for (int i = 0; i < upto; i++)
                    if (ckAt[i].z >= 0f && ckAt[i + 1].z >= 0f)
                        CkLine(ckAt[i], ckAt[i + 1], art.W[n] * thick * (0.8f + 0.4f * Hash01(i * 13 + n)), al);
                if (shown < 1f && q < 1f)
                    CkNib(ckAt[upto]);
            }
            if (gone <= 0f || !fxOn)
                return;
            for (int i = 0; i < 30; i++)
            {
                V2 d = V2.FromAngle(OrbRnd(i + seed) * MathX.Tau);
                float along = (OrbRnd(i + seed + 30) - 0.5f) * 80f * size;
                CkChip(at + new Vector3(to.X * along + d.X * 20f * gone, to.Y * along + d.Y * 14f * gone, (OrbRnd(i + seed + 50) * 26f - 8f) * size + 10f - 34f * gone * gone), 2.8f * (1f - 0.5f * gone), Mathf.Sin(MathX.Pi * Mathf.Min(1f, gone + 0.1f)), i);
            }
        }

        /// The inside of the stroke in ckAt: deep blue, lighter in its middle.
        void CkFilled(Vector3 mid, float al)
        {
            EfSolidAt(new V2(mid.x, mid.y - 0.6f));
            Color rim = EfInk(CkFill.WithAlpha(0.78f * al)), heart = EfInk(CkDeep.WithAlpha(0.7f * al));
            mid.z = Mathf.Max(0.3f, mid.z);
            Vector3 m = EfCam(mid);
            for (int i = 0; i < ckAt.Count - 1; i++)
            {
                Vector3 a = ckAt[i], b = ckAt[i + 1];
                if (a.z < 0f && b.z < 0f)
                    continue;
                a.z = Mathf.Max(0.3f, a.z);
                b.z = Mathf.Max(0.3f, b.z);
                EfTriCam(m, EfCam(a), EfCam(b), heart, rim, rim);
            }
            EfSolidDone();
        }

        // --- Where the crane and the fox are ----------------------------------------------------------------------------------------

        sealed class CkBeast
        {
            public ChalkMove Move;
            public int Owner, Seed, Foe, Mate, Legs;
            public bool Home, Left, Bit, Over;
            public float Began, Dur, EndAt;       // (EndAt: when it started to crumble)
            public Vector3 From, At, Was;
            public V2 To, Face, Came;             // (Came: the way it was going as this leg began)
            public float Tilt;
            public readonly List<OrbWas> Path = new List<OrbWas>();
            public readonly HashSet<int> Through = new HashSet<int>();
        }
        struct CkPop { public Vector3 P; public float R, T; public bool Bite; }
        struct CkMend { public int Player; public float T; }

        readonly Dictionary<int, CkBeast> ckBeasts = new Dictionary<int, CkBeast>();  // by owner and serial
        readonly List<CkPop> ckPops = new List<CkPop>();
        readonly List<CkMend> ckMends = new List<CkMend>();
        readonly List<int> ckGone = new List<int>();
        readonly Dictionary<Effect, int> ckFelt = new Dictionary<Effect, int>();  // a tiger's or a whale's press -> which of its landings have been felt
        readonly List<Effect> ckFeltGone = new List<Effect>();

        static ChalkMove CkMoveOf(Effect fx) => (ChalkMove)(Mathf.RoundToInt(fx.Radius) & 15);
        static int CkOwnerOf(Effect fx) => Mathf.RoundToInt(fx.Radius) / 16;
        static float CkSizeOf(Effect fx) => fx.Color.A * 400f;

        /// SmSee: a press moves the body of whoever made it.
        void CkSee(Effect fx)
        {
            Player p;
            if (!game.Players.TryGetValue(CkOwnerOf(fx), out p) || p.Weapon.Id != WeaponId.SpiritChalk || !SmHas(p))
                return;
            var kit = SmKitOf(WeaponId.SpiritChalk);
            int step = (int)CkMoveOf(fx);
            SmBegin(SmBodyOf(p), step <= 3 ? kit.ComboC[Mathf.Max(0, step - 1)] : kit.AltC, SmMove.Alt, 1f);
        }

        /// Once a frame, before they're drawn.
        void CkTick(float dt)
        {
            ckPops.RemoveAll(q => juiceClock - q.T > CkPopLife || q.T > juiceClock);
            ckMends.RemoveAll(q => juiceClock - q.T > Game.OrbHealTime || q.T > juiceClock);
            if (!In3D)
            {
                ckBeasts.Clear();
                return;
            }
            foreach (var fx in FxOf(FxKind.ChalkLeg))
                if (fx.Kind == FxKind.ChalkLeg)
                    CkTold(fx);
            ckGone.Clear();
            foreach (var kv in ckBeasts)
            {
                CkGoes(kv.Value, dt);
                if (kv.Value.Over && juiceClock - kv.Value.EndAt > CkCrumble || kv.Value.Began > juiceClock + 1f)
                    ckGone.Add(kv.Key);
            }
            foreach (int id in ckGone)
                ckBeasts.Remove(id);
            CkLandings();
        }

        /// A leg told of: a new one, or one it has already been on.
        void CkTold(Effect fx)
        {
            int owner, serial;
            ChalkMove move;
            bool home;
            Game.ChalkLegOf(fx.Radius, out owner, out serial, out move, out home);
            float began = juiceClock - fx.T;
            CkBeast b;
            int key = owner * 64 + serial;
            bool fresh = !ckBeasts.TryGetValue(key, out b) || began > b.Began + 3f;
            if (!fresh && began <= b.Began + 0.02f)
                return;
            if (fresh)
            {
                if (fx.T > fx.Dur)
                    return;
                b = ckBeasts[key] = new CkBeast { Owner = owner, Move = move, Seed = serial * 7 + (int)move * 40, At = Orb3(fx.Pos, 16f), Face = (fx.Pos2 - fx.Pos).Normalized() };
                b.Was = b.At;
                b.Left = b.Face.X < 0f;
            }
            b.Began = began; b.Dur = Mathf.Max(0.05f, fx.Dur); b.Over = false; b.Bit = false;
            b.From = b.At; b.To = fx.Pos2; b.Came = b.Face; b.Home = home; b.Legs++;
            b.Foe = home ? 0 : WispFoeAt(fx.Pos2);
            b.Mate = 0;
            float near = 90f;
            if (home)
                foreach (var q in game.Players.Values)
                    if (q.Disp.DistanceTo(fx.Pos2) < near)
                    {
                        near = q.Disp.DistanceTo(fx.Pos2);
                        b.Mate = q.Id;
                    }
        }

        void CkGoes(CkBeast b, float dt)
        {
            if (b.Over)
                return;
            Player q;
            bool crane = b.Move == ChalkMove.Crane;
            if (b.Home && game.Players.TryGetValue(b.Mate, out q))
                b.To = q.Disp;
            else if (!b.Home)
                b.To = WispMark(b.Foe, ref b.To);
            float t = juiceClock - b.Began, u = Mathf.Clamp01(t / b.Dur), late = t - b.Dur, hump = 4f * u * (1f - u);
            V2 from = OrbXY(b.From), way = b.To - from, side = way.Normalized().Orthogonal();
            float far = way.Length, lift = b.Foe != 0 && game.Enemies.TryGetValue(b.Foe, out var e) ? Game.AirHeight(e) : 0f;
            b.Was = b.At;
            if (crane)
            {
                float bow = Mathf.Clamp((b.Came.X * side.X + b.Came.Y * side.Y) * far * 0.3f, -90f, 90f);
                b.At = Vector3.Lerp(b.From, Orb3(b.To, b.Home ? 58f : 34f + lift), u) + new Vector3(side.X * bow, side.Y * bow, b.Home ? 26f : 6f) * hump;
            }
            else if (far < 40f)  // (the same one again: off it to one side, and back in)
            {
                V2 away = (b.Came.Orthogonal() * (b.Legs % 2 == 0 ? 1f : -1f) - b.Came * 0.5f).Normalized();
                b.At = Vector3.Lerp(b.From, Orb3(b.To, 26f + lift), u) + new Vector3(away.X * 46f, away.Y * 46f, 30f) * hump;
            }
            else
                b.At = Vector3.Lerp(b.From, Orb3(b.To, 26f + lift), u) + new Vector3(0f, 0f, Mathf.Min(44f, 20f + far * 0.18f)) * hump;
            if (late > 0f && !b.Home && !(b.Move == ChalkMove.Fox && b.Foe == 0))  // (until the next is told of, it goes on the way it was)
                b.At += new Vector3(b.Face.X, b.Face.Y, 0f) * (Mathf.Min(late, 0.2f) * 260f);
            Vector3 v = (b.At - b.Was) / Mathf.Max(0.001f, dt);
            V2 v2 = new V2(v.x, v.y);
            float turn = 1f - Mathf.Exp(-dt * 20f);
            if (v2.Length > 30f)
                b.Face = (b.Face + (v2.Normalized() - b.Face) * turn).Normalized();
            if (b.Face.IsZero)
                b.Face = new V2(1f, 0f);
            b.Tilt += ((crane ? Mathf.Clamp(v.z * 0.0018f, -0.5f, 0.6f) : Mathf.Clamp(0.7f - 1.4f * u, -0.7f, 0.7f)) - b.Tilt) * turn;
            b.Path.RemoveAll(w => juiceClock - w.T > CkTrail || w.T > juiceClock);
            b.Path.Add(new OrbWas { P = b.At, T = juiceClock });
            if (crane)
                foreach (var f in game.Enemies.Values)
                    if (f.Hp > 0f && f.Disp.DistanceTo(OrbXY(b.At)) < 24f + f.Radius && b.Through.Add(f.Id))
                        CkPopAt(b, Orb3(f.Disp, 26f + Game.AirHeight(f)), false);
            if (u >= 1f && !b.Bit)
            {
                b.Bit = true;
                if (!crane && b.Foe != 0)
                    CkPopAt(b, Orb3(b.To, 24f + lift), true);
                if (b.Home)
                {
                    ckMends.Add(new CkMend { Player = b.Mate, T = juiceClock });
                    b.Over = true;
                    b.EndAt = juiceClock;
                }
            }
            if (late > 0.1f && !b.Over)
            {
                b.Over = true;
                b.EndAt = juiceClock;
            }
        }

        void CkPopAt(CkBeast b, Vector3 p, bool bite)
        {
            ckPops.Add(new CkPop { P = p, R = bite ? 25f : 23f, T = juiceClock, Bite = bite });
            if (b.Owner == game.MyId)
                OrbBlow(0.03f, bite ? 3.5f : 3f);  // ClipFeel.cs
        }

        /// The tiger's and the whale's blows, felt: the picture holds and shakes for its owner, a little for who's near.
        void CkLandings()
        {
            foreach (var fx in FxOf(FxKind.ChalkStep))
            {
                if (fx.Kind != FxKind.ChalkStep)
                    continue;
                var m = CkMoveOf(fx);
                int n = m == ChalkMove.Tiger ? fx.T >= ChalkMotion.TigerLand ? 1 : 0 : m == ChalkMove.Breach ? fx.T >= ChalkMotion.BreachDown ? 2 : fx.T >= ChalkMotion.BreachUp ? 1 : 0 : 0, was;
                ckFelt.TryGetValue(fx, out was);
                if (n <= was)
                    continue;
                ckFelt[fx] = n;
                float R = CkSizeOf(fx);
                foreach (var e in game.Enemies.Values)
                    if (e.Disp.DistanceTo(fx.Pos2) < R + e.Radius)
                        ckPops.Add(new CkPop { P = Orb3(e.Disp, 24f + Game.AirHeight(e)), R = 24f, T = juiceClock });
                bool up = m == ChalkMove.Breach && n == 1;
                var me = game.Me;
                if (CkOwnerOf(fx) == game.MyId)
                    OrbBlow(up ? 0.05f : m == ChalkMove.Breach ? 0.11f : 0.09f, up ? 7f : m == ChalkMove.Breach ? 15f : 11f);
                else if (me != null && trauma < 0.3f && me.Pos.DistanceTo(fx.Pos2) < 500f)
                    Shake(up ? 0.06f : 0.12f);
            }
            if (ckFelt.Count < 12)
                return;
            ckFeltGone.Clear();
            foreach (var fx in ckFelt.Keys)
                if (fx.T >= fx.Dur || !game.Effects.Contains(fx))
                    ckFeltGone.Add(fx);
            foreach (var fx in ckFeltGone)
                ckFelt.Remove(fx);
        }

        // --- Drawn -------------------------------------------------------------------------------------------------------------------

        /// DrawArenaOver: everything the Spirit Chalks have drawn.
        void DrawChalk()
        {
            if (!Ef3D)
                return;
            foreach (var fx in FxOf(FxKind.ChalkStep))
            {
                if (fx.Kind != FxKind.ChalkStep || fx.T >= fx.Dur)
                    continue;
                switch (CkMoveOf(fx))
                {
                    case ChalkMove.Crane: CkOnFloor(fx, ChalkMotion.CraneOff, CkCrane(0.3f), CkCraneSize); break;
                    case ChalkMove.Fox: CkOnFloor(fx, ChalkMotion.FoxOff, CkFox(0.2f), CkFoxSize); break;
                    case ChalkMove.Tiger: CkTigerGoes(fx); break;
                    case ChalkMove.Breach: CkBreach(fx); break;
                }
            }
            foreach (var b in ckBeasts.Values)
                CkBeastShown(b);
            foreach (var q in ckPops)
            {
                CkHit(q.P, q.R, juiceClock - q.T);
                if (q.Bite)
                    CkTeeth(q.P, juiceClock - q.T);
            }
            foreach (var q in ckMends)
                if (game.Players.TryGetValue(q.Player, out var p) && !p.Downed)
                    OrbMended(p.Disp, juiceClock - q.T, p.Id * 13);
        }

        /// A crane or a fox, stroke by stroke on the floor, until it gets up.
        void CkOnFloor(Effect fx, float off, CkArt art, float size)
        {
            float t = fx.T;
            V2 to = (fx.Pos2 - fx.Pos).Normalized();
            bool left = to.X < 0f;
            if (t < off + 0.02f)
            {
                CkFloorGlow(fx.Pos, 62f * size, 0.5f * OrbLin(t, 0f, off));
                CkShow(art, Orb3(fx.Pos, 1f + 15f * OrbSoft(t, off - 0.07f, off)), CkSide(to, ref left), 0f, size, OrbSoft(t, off - 0.07f, off), OrbLin(t, 0.02f, off - 0.07f), 0f, 3 + (int)CkMoveOf(fx) * 40);
            }
            CkPuffs(Orb3(fx.Pos, 3f), 40f, t - off, 8, 11);  // (what it leaves as it goes)
        }

        /// Soft blue light on the floor.
        void CkFloorGlow(V2 c, float r, float a)
        {
            if (!fxOn || a <= 0.01f)
                return;
            EfBegin(c);
            EfDown();
            FanGradient(c, r, CkDeep.WithAlpha(a), CkDeep.WithAlpha(0f), 30);
            EfUp();
            EfEnd();
        }

        void CkBeastShown(CkBeast b)
        {
            bool crane = b.Move == ChalkMove.Crane;
            float gone = b.Over ? OrbLin(juiceClock, b.EndAt, b.EndAt + CkCrumble) : 0f, u = Mathf.Clamp01((juiceClock - b.Began) / b.Dur);
            CkFloorGlow(OrbXY(b.At), 58f, 0.42f * (1f - gone));
            CkWake(b.Path, crane ? 15f : 9f, crane ? CkTrail : CkTrail * 0.8f, b.Seed);
            if (crane)
                CkShow(CkCrane(Mathf.Sin(juiceClock * 21f + b.Seed)), b.At, b.Face, b.Tilt, CkCraneSize, 1f, 1f, gone, b.Seed);
            else
                CkShow(CkFox(Mathf.Sin(MathX.Pi * u) * 2f - 1f), b.At, CkSide(b.Face, ref b.Left), b.Tilt, CkFoxSize, 1f, 1f, gone, b.Seed);
        }

        /// What one sheds as it goes: two streaks of chalk, `wide` apart, and grains.
        void CkWake(List<OrbWas> path, float wide, float len, int seed)
        {
            if (!fxOn || path.Count < 3)
                return;
            for (int i = 1; i < path.Count; i++)
            {
                OrbWas a = path[i - 1], b = path[i];
                float age = (juiceClock - b.T) / len;
                if (age >= 1f || (b.P - a.P).sqrMagnitude < 0.5f)
                    continue;
                V2 d = (OrbXY(b.P) - OrbXY(a.P)).Normalized().Orthogonal() * wide;
                float al = (1f - age) * (1f - age);
                for (int s = -1; s <= 1; s += 2)
                {
                    Vector3 o = new Vector3(d.X * s, d.Y * s, s * 3f);
                    EfStick(a.P + o, b.P + o, 3.4f * (1f - age), 3.4f * (1f - age), CkCore.WithAlpha(0.75f * al), CkCore.WithAlpha(0.75f * al));
                }
                EfStick(a.P, b.P, wide * 1.5f * (1f - age), wide * 1.5f * (1f - age), CkDeep.WithAlpha(0.35f * al), CkDeep.WithAlpha(0.35f * al));
                if (i % 2 == 0)
                    CkChip(b.P + new Vector3(14f * (OrbRnd(i + seed) - 0.5f), 12f * (OrbRnd(i + seed + 19) - 0.5f), 16f * (OrbRnd(i + seed + 29) - 0.4f) - 18f * age), 2.6f * (1f - age), 1f - age, i * 2);
            }
        }

        /// A bite: two rows of teeth shut on them.
        void CkTeeth(Vector3 p, float age)
        {
            float k = age / CkPopLife, open = 1f - OrbEase(k, 0f, 0.3f), al = 1f - OrbLin(k, 0.5f, 1f);
            if (al <= 0f)
                return;
            for (int s = -1; s <= 1; s += 2)
                for (int i = -2; i <= 2; i++)
                {
                    Vector3 root = p + OrbFace(0f) * (i * 8f) + OrbFace(MathX.Pi / 2f) * (s * (9f + 24f * open - 1.2f * i * i));
                    EfStick(root, root - OrbFace(MathX.Pi / 2f) * (s * 12f), 6f, 0.4f, CkCore.WithAlpha(al), CkCore.WithAlpha(al));
                }
        }

        // --- The tiger ---------------------------------------------------------------------------------------------------------------

        void CkTigerGoes(Effect fx)
        {
            const float rear = ChalkMotion.TigerRear, leap = ChalkMotion.TigerLeap, land = ChalkMotion.TigerLand, end = ChalkMotion.TigerDur;
            float t = fx.T, R = CkSizeOf(fx), after = t - land, go = OrbLin(t, leap, land);
            V2 way = fx.Pos2 - fx.Pos, to = way.Normalized();
            bool left = to.X < 0f;
            V2 side = CkSide(to, ref left);
            if (after < 0f)  // where it's coming down
            {
                float k = OrbLin(t, rear - 0.06f, land);
                EfBegin(fx.Pos2);
                EfDown();
                FanGradient(fx.Pos2, R, CkDeep.WithAlpha(0.05f + 0.3f * k), CkDeep.WithAlpha(0.02f), 40);
                Arc(fx.Pos2, R, 2.6f, CkCore.WithAlpha(0.85f * OrbLin(t, 0.06f, 0.22f)), 56);
                if (k > 0f)
                    Arc(fx.Pos2, R * (1f - k), 2.4f, CkGlow.WithAlpha(0.9f), 40);
                EfUp();
                EfEnd();
            }
            if (t < rear + 0.02f)  // drawn on the floor
            {
                CkFloorGlow(fx.Pos, 110f, 0.55f * OrbLin(t, 0f, rear));
                CkShow(CkTiger(0.1f, 0f), Orb3(fx.Pos, 1f), side, 0f, CkTigerSize, 0f, OrbLin(t, 0.02f, rear - 0.06f), 0f, 80);
            }
            else  // up on its hind legs, over, and down
            {
                float up = OrbSoft(t, rear, rear + 0.14f), down = OrbSoft(after, 0f, 0.08f), gone = OrbLin(t, end - 0.34f, end);
                Vector3 p = Orb3(fx.Pos + way * go, Mathf.Lerp(10f, 40f, up) + 62f * Mathf.Sin(MathX.Pi * go));
                float run = t < leap ? -0.5f * up : after < 0f ? -0.5f + 1.5f * OrbSoft(go, 0f, 0.5f) - 0.9f * OrbSoft(go, 0.7f, 1f) : 0.15f - 0.25f * down;
                float tilt = t < leap ? 0.75f * up : after < 0f ? 0.75f - 1.2f * go : -0.45f * (1f - down) + 0.1f * down;
                float jaw = (0.25f + 0.75f * OrbSoft(t, rear + 0.08f, leap)) * (1f - 0.4f * OrbLin(after, 0.35f, 0.55f));
                CkPuffs(Orb3(fx.Pos, 4f), 54f, t - rear, 10, 95);
                CkFloorGlow(OrbXY(p), 100f, 0.5f * (1f - gone));
                if (after < 0f && go > 0f && fxOn)  // claws drawn through the air
                    for (int i = -2; i <= 2; i++)
                    {
                        V2 o = to.Orthogonal() * (i * 9f);
                        Vector3 a = p + new Vector3(o.X, o.Y, i * 2f), b = Orb3(fx.Pos + way * Mathf.Max(0f, go - 0.5f) + o, Mathf.Lerp(10f, 40f, up) + 62f * Mathf.Sin(MathX.Pi * Mathf.Max(0f, go - 0.5f)) + i * 2f);
                        EfStick(b, a, 0.5f, 4.5f, CkGlow.WithAlpha(0f), CkCore.WithAlpha(0.8f));
                    }
                CkShow(CkTiger(run, jaw), p, side, tilt, CkTigerSize, Mathf.Clamp01(0.15f + up), 1f, gone, 80);
            }
            if (after < 0f)
                return;
            CkBurst(fx.Pos2, R, after, 7 + (int)fx.Pos2.X % 50, 1.1f);
            CkGashes(fx.Pos2, to, R, after);
            if (after < 0.5f)  // its roar
                for (int k = 0; k < 3; k++)
                {
                    float u = OrbLin(after, 0.06f + 0.07f * k, 0.28f + 0.07f * k);
                    if (u > 0f && u < 1f)
                        OrbHoop(Orb3(fx.Pos2 + side * (66f + 46f * u), 62f), 9f + 26f * u, 0f, MathX.Pi / 2f - 0.64f, 3f, CkCore.WithAlpha(1f - u), 20);
                }
        }

        /// Its claws' marks on the floor.
        void CkGashes(V2 c, V2 to, float R, float age)
        {
            float k = OrbEase(age, 0f, 0.12f), f = 1f - OrbLin(age, 0.3f, 0.78f);
            if (f <= 0f)
                return;
            V2 sd = to.Orthogonal();
            EfBegin(c);
            EfDown();
            for (int i = -2; i <= 2; i++)
            {
                V2 a = c - to * (R * 0.5f) + sd * (i * 15f - 10f), b = a + (to + sd * 0.25f).Normalized() * (R * (1.05f - 0.07f * i * i) * k), m = (a + b) * 0.5f + sd * 7f;
                Line(a, m, 11f, CkFill.WithAlpha(0.7f * f));
                Line(m, b, 7f, CkFill.WithAlpha(0.7f * f));
                Line(a, m, 5.5f, CkCore.WithAlpha(0.95f * f));
                Line(m, b, 3f, CkCore.WithAlpha(0.95f * f));
            }
            EfUp();
            EfEnd();
        }

        // --- Whale Breach ------------------------------------------------------------------------------------------------------------------

        void CkBreach(Effect fx)
        {
            const float up = ChalkMotion.BreachUp, down = ChalkMotion.BreachDown, sinks = down + 0.75f;
            float t = fx.T, R = CkSizeOf(fx), wide = R / Game.WhaleRadius, ring = OrbSoft(t, 0.04f, ChalkMotion.BreachRing), fade = 1f - OrbLin(t, sinks, sinks + 0.35f), sea = OrbLin(t, ChalkMotion.BreachRing, up - 0.04f) * fade;
            V2 c = fx.Pos2, to = (c - fx.Pos).Normalized();
            if (fade > 0f)
            {
                EfBegin(c);
                EfDown();
                if (sea > 0f)
                    CkSea(c, R, sea, t);
                if (t < up && t > ChalkMotion.BreachRing)  // its shadow coming up
                {
                    float k = OrbLin(t, ChalkMotion.BreachRing, up);
                    FanGradient(c, R * 0.72f * k, new Rgba(0.01f, 0.02f, 0.08f, 0.9f * k), CkDeep.WithAlpha(0f), 36);
                }
                CkRing(c, R, ring, fade);
                EfUp();
                EfEnd();
                if (ring < 1f)
                    CkNib(Orb3(c + V2.FromAngle(MathX.Pi + ring * MathX.Tau) * R, 6f));
            }
            bool left = to.X < 0f;
            V2 side = CkSide(to, ref left);
            float after = t - down, size = CkWhaleSize * wide;
            if (t >= up && after < 1f)
            {
                float u = OrbLin(t, up, down), high = after > 0f ? 40f + 8f * Mathf.Sin(after * 16f) * (1f - OrbLin(after, 0f, 0.35f)) - 100f * OrbSoft(after, 0.3f, 0.8f) : -90f + 560f * u * (1f - u) + 130f * u;
                V2 at = c + side * ((-50f + 66f * u) * wide);
                float tilt = after > 0f ? 0.12f * Mathf.Sin(after * 14f) * (1f - OrbLin(after, 0f, 0.4f)) : Mathf.Lerp(1.15f, -0.24f, OrbSoft(u, 0.1f, 0.95f));
                CkShow(CkWhale(Mathf.Sin(t * 9f)), new Vector3(at.X, at.Y, high), side, tilt, size, 1f, 1f, OrbLin(after, 0.5f, 0.85f), 120);
                if (fxOn && after < 0f)  // water pouring off it
                    for (int i = 0; i < 22; i++)
                    {
                        float v = MathX.Fmod(OrbRnd(i) + t * 2.4f, 1f);
                        V2 o = at + side * ((OrbRnd(i + 40) - 0.5f) * 120f * size / 1.75f);
                        float z = high * (1f - v);
                        if (z > 4f)
                            EfStick(Orb3(o, z), Orb3(o, z + 16f), 2.6f, 0.6f, CkCore.WithAlpha(0.8f * (1f - v)), CkGlow.WithAlpha(0.3f * (1f - v)));
                    }
            }
            float s = t - up;
            if (s >= 0f && s < 0.62f && fxOn)  // the water thrown up round it
            {
                float k = s / 0.62f;
                EfWave(c, 34f + 84f * wide * OrbEase(k, 0f, 1f), 96f * (1f - k), CkCore.WithAlpha(0.85f * (1f - k)), 44);
                EfWave(c, 20f + 50f * wide * OrbEase(k, 0f, 1f), 130f * (1f - k), CkGlow.WithAlpha(0.7f * (1f - k)), 36);
                for (int i = 0; i < 34; i++)
                    CkChip(Orb3(c + V2.FromAngle(OrbRnd(i) * MathX.Tau) * ((24f + 110f * OrbRnd(i + 9) * k) * wide), 6f + 400f * (0.4f + OrbRnd(i + 19)) * k * (1f - k)), 3.8f, 1f - k, i);
            }
            CkBurst(c, R, after, 61, 2f);
            if (t > ChalkMotion.BreachRain - 0.05f)
                CkRain(c, t);
        }

        /// The circle drawn, `k` of the way round.
        void CkRing(V2 c, float R, float k, float al)
        {
            int n = Mathf.CeilToInt(64 * k);
            for (int pass = 0; pass < 2; pass++)
            {
                V2 q = c + V2.FromAngle(MathX.Pi) * R;
                for (int i = 1; i <= n; i++)
                {
                    V2 p = c + V2.FromAngle(MathX.Pi + Mathf.Min(k, i / 64f) * MathX.Tau) * (R + CkBoil(i + 10, 1.1f));
                    Line(q, p, pass == 0 ? 24f : 7f * (0.8f + 0.35f * Hash01(i * 7)), pass == 0 ? CkGlow.WithAlpha(0.22f * al) : CkCore.WithAlpha(0.96f * al));
                    q = p;
                }
            }
        }

        /// The floor inside it, deep water.
        void CkSea(V2 c, float R, float k, float t)
        {
            Circle(c, R - 1f, new Rgba(0.02f, 0.07f, 0.24f, 0.9f * k), 52);
            FanGradient(c, R, CkDeep.WithAlpha(0.15f * k), CkDeep.WithAlpha(0.65f * k), 48);
            for (int i = 0; i < 4; i++)
            {
                float u = MathX.Fmod(t * 0.9f + i / 4f, 1f);
                Arc(c, R * u, 3f, CkCore.WithAlpha(0.7f * k * (1f - u)), 48);
            }
            for (int i = 0; i < 11; i++)  // little waves
            {
                V2 p = c + V2.FromAngle(OrbRnd(i + 3) * MathX.Tau) * (R * 0.85f * Mathf.Sqrt(OrbRnd(i + 23)));
                float w = 8f + 7f * OrbRnd(i), h = 1.5f * Mathf.Sin(t * 6f + i);
                Line(p + new V2(-w, h), p + new V2(0f, -2f), 2f, CkCore.WithAlpha(0.65f * k));
                Line(p + new V2(0f, -2f), p + new V2(w, h), 2f, CkCore.WithAlpha(0.65f * k));
            }
        }

        /// What it threw up comes down as rain that heals.
        void CkRain(V2 c, float t)
        {
            const float from = ChalkMotion.BreachRain, to = from + Game.WhaleRainTime, R = Game.WhaleRainRadius;
            float a = OrbLin(t, from - 0.05f, from + 0.1f) * (1f - OrbLin(t, to - 0.1f, to + 0.25f));
            if (a <= 0f)
                return;
            EfBegin(c);
            EfDown();
            FanGradient(c, R, OrbMend.WithAlpha(0.05f * a), OrbMend.WithAlpha(0.14f * a), 48);
            Arc(c, R, 2.2f, OrbMend.WithAlpha(0.6f * a), 64);
            int n = fxOn ? FxCalm ? 34 : 70 : 0;
            for (int i = 0; i < n; i++)  // (each drop's ring on the floor)
            {
                float u = MathX.Fmod(OrbRnd(i) + t * 1.5f, 1f);
                if (u > 0.86f)
                    Arc(CkDrop(c, i, t), 90f * (u - 0.86f), 1.6f, OrbMend.WithAlpha((1f - u) * 6f * a), 12);
            }
            EfUp();
            EfEnd();
            for (int i = 0; i < n; i++)
            {
                float u = MathX.Fmod(OrbRnd(i) + t * 1.5f, 1f) / 0.86f;
                if (u >= 1f)
                    continue;
                V2 p = CkDrop(c, i, t);
                EfStick(Orb3(p, 150f * (1f - u)), Orb3(p, 150f * (1f - u) + 18f), 2.2f, 0.6f, CkCore.Mix(OrbMend, 0.5f).WithAlpha(a * 0.9f), OrbMend.WithAlpha(0.2f * a));
            }
            float beat = MathX.Fmod(t - from, Game.OrbHealTime);
            foreach (var q in game.Players.Values)
                if (!q.Downed && q.Hp < q.MaxHp && q.Disp.DistanceTo(c) < R + q.Def.BodyR)
                    OrbMended(q.Disp, beat, q.Id * 13 + (int)((t - from) / Game.OrbHealTime));
        }

        /// Where drop `i` falls this time round.
        static V2 CkDrop(V2 c, int i, float t)
        {
            int n = i + 101 * (int)(OrbRnd(i) + t * 1.5f);
            return c + V2.FromAngle(OrbRnd(n + 50) * MathX.Tau) * (Game.WhaleRainRadius * Mathf.Sqrt(OrbRnd(n + 90)));
        }
    }
}
