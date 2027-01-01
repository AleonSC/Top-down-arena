using UnityEngine;

namespace Arena
{
    /// What the Implosion's looks are made of (ImplosionLook.cs, DeadWeightLook.cs; the 3D view, from Tools/Preview/ShotImplodeMock.cs): wet blood in runs,
    /// drops and streams, the black hole and what falls into it, the splash that comes back out, and what's left on the floor.
    /// Sizes in px. Call between EfAir and EfEnd; what lies on the floor begins and ends itself.
    public partial class ArenaApp
    {
        static readonly Rgba ImDeep = new Rgba(0.3f, 0.01f, 0.05f), ImWet = new Rgba(0.78f, 0.05f, 0.11f), ImHot = new Rgba(1f, 0.25f, 0.33f), ImPale = new Rgba(1f, 0.8f, 0.82f), ImVoid = new Rgba(0.02f, 0f, 0.015f),
            ImStone = new Rgba(0.34f, 0.27f, 0.29f);
        readonly Vector3[] imWay = new Vector3[20];  // the run being laid (ImRun)

        /// Fewer of them with Reduced effects.
        int ImMany(int n) => FxCalm ? n / 3 : n;

        /// The first `n` + 1 points of imWay as a run of wet blood: dark at its edges, a shine along its top, `w0` wide at its start and `w1` at its end.
        void ImRun(int n, float w0, float w1, float a = 1f)
        {
            if (a <= 0.01f)
                return;
            for (int k = 0; k < 3; k++)
                for (int i = 0; i < n; i++)
                {
                    float wa = Mathf.Lerp(w0, w1, i / (float)n), wb = Mathf.Lerp(w0, w1, (i + 1f) / n);
                    Vector3 p = imWay[i], q = imWay[i + 1];
                    if (k == 0)
                        EfStick(p, q, wa * 1.35f + 1f, wb * 1.35f + 1f, ImDeep.WithAlpha(a), ImDeep.WithAlpha(a));
                    else if (k == 1)
                        EfStick(p, q, wa, wb, ImWet.WithAlpha(a), ImWet.WithAlpha(a));
                    else
                        EfStick(p + new Vector3(0f, 0f, wa * 0.22f), q + new Vector3(0f, 0f, wb * 0.22f), wa * 0.26f, wb * 0.26f, ImPale.WithAlpha(0.85f * a), ImPale.WithAlpha(0.85f * a));
                }
        }

        /// A drop going `way`, its tail behind it.
        void ImDrop(Vector3 p, Vector3 way, float r, float a = 1f)
        {
            if (r < 0.3f || a <= 0.02f)
                return;
            EfStick(p, p - way.normalized * (r * 3.4f), r * 1.7f, 0.4f, ImWet.WithAlpha(a), ImDeep.WithAlpha(a));
            EfBall(OrbXY(p), p.z, r, ImWet.WithAlpha(a), 9);
            EfBall(OrbXY(p) + new V2(-r * 0.25f, 0f), p.z + r * 0.35f, r * 0.3f, ImPale.WithAlpha(a), 6);
        }

        /// Blood torn out of `a` into `b`, writhing, drops riding it: `on` how far it has come (0-1), `a0` how solid.
        void ImStream(Vector3 a, Vector3 b, float t, int seed, float w, float on, float a0, float bend = 26f)
        {
            if (on <= 0f || a0 <= 0f)
                return;
            const int n = 16;
            for (int i = 0; i <= n; i++)
                imWay[i] = ImStreamAt(a, b, on * i / n, t, seed, bend);
            ImRun(n, w * 0.55f, w, a0);
            for (int i = 0; i < 5; i++)
            {
                float u = MathX.Fmod(OrbRnd(seed + i * 5) + t * 2.1f, 1f);
                if (u > on)
                    continue;
                Vector3 p = ImStreamAt(a, b, u, t, seed, bend), q = ImStreamAt(a, b, Mathf.Min(1f, u + 0.03f), t, seed, bend);
                V2 o = V2.FromAngle(i * 2.4f + t * 7f) * (w * 1.1f);
                ImDrop(p + new Vector3(o.X, o.Y * 0.5f, o.Y), q - p, w * (0.32f + 0.2f * OrbRnd(i + seed)), a0);
            }
        }

        static Vector3 ImStreamAt(Vector3 a, Vector3 b, float u, float t, int seed, float bend)
        {
            V2 n = (OrbXY(b) - OrbXY(a)).Normalized().Orthogonal();
            float h = Mathf.Sin(MathX.Pi * u), g = h * ((OrbRnd(seed) - 0.5f) * 2f * bend + 4f * Mathf.Sin(u * 11f - t * 19f + seed));
            Vector3 p = Vector3.Lerp(a, b, u);
            return new Vector3(p.x + n.X * g, p.y + n.Y * g, p.z + (10f + 22f * OrbRnd(seed + 3)) * h + 2.5f * h * Mathf.Cos(u * 13f - t * 17f));
        }

        // --- The hole ------------------------------------------------------------------------------------------------------------

        /// The ring of blood falling into it: pale where it's nearest, torn, turning.
        void ImRing(Vector3 p, float r0, float r1, float t, float a, float turn, float tip)
        {
            if (a <= 0.01f || r1 - r0 < 1f)
                return;
            const int rings = 7, segs = 44;
            V2 u = V2.FromAngle(turn), v = u.Orthogonal();
            float ct = Mathf.Cos(tip), st = Mathf.Sin(tip);
            for (int i = 0; i < segs; i++)
            {
                float a0 = i * MathX.Tau / segs, a1 = (i + 1) * MathX.Tau / segs;
                Vector3 d0 = ImRingWay(u, v, a0, ct, st), d1 = ImRingWay(u, v, a1, ct, st);
                EfSolidAt(OrbXY(p + d0 * ((r0 + r1) * 0.5f)));
                for (int k = 0; k < rings; k++)
                {
                    float ra = Mathf.Lerp(r0, r1, k / (float)rings), rb = Mathf.Lerp(r0, r1, (k + 1f) / rings);
                    EfQuadCam(EfCam(ImOver(p + d0 * ra)), EfCam(ImOver(p + d0 * rb)), EfCam(ImOver(p + d1 * rb)), EfCam(ImOver(p + d1 * ra)),
                        ImRingInk(k, a0, t, a), ImRingInk(k + 1, a0, t, a), ImRingInk(k + 1, a1, t, a), ImRingInk(k, a1, t, a));
                }
                EfSolidDone();
            }
        }

        static Vector3 ImRingWay(V2 u, V2 v, float an, float ct, float st)
        {
            V2 f = u * Mathf.Cos(an) + v * (Mathf.Sin(an) * ct);
            return new Vector3(f.X, f.Y, Mathf.Sin(an) * st);
        }

        static Vector3 ImOver(Vector3 p) => new Vector3(p.x, p.y, Mathf.Max(0.8f, p.z));

        Color ImRingInk(int k, float an, float t, float a)
        {
            float f = k / 7f, m = 0.5f + 0.5f * Mathf.Sin(an * 2f + f * 5f - t * (15f - 7f * f)), m2 = 0.5f + 0.5f * Mathf.Sin(an * 5f + f * 9f - t * (22f - 9f * f));
            float lit = Mathf.Min(1f, (0.42f + 0.75f * m * m) * (0.7f + 0.4f * m2));
            Rgba c = f < 0.22f ? ImPale.Mix(ImHot, f / 0.22f) : f < 0.6f ? ImHot.Mix(ImWet, (f - 0.22f) / 0.38f) : ImWet.Mix(ImDeep, (f - 0.6f) / 0.4f);
            return EfInk(c.WithAlpha(k == 7 ? 0f : a * lit * (1f - 0.5f * f)));
        }

        /// A hole in the world: a black ball, a thin bright ring bent round it, `ring` (0-1) of blood falling in.
        void ImHole(Vector3 p, float r, float t, float ring, float turn = 0.5f, float tip = 0.32f)
        {
            if (r < 0.6f)
                return;
            V2 c = OrbXY(p);
            EfPuff(c, p.z, r * 2.1f, ImVoid.WithAlpha(0.55f));
            EfPuff(c, p.z, r * 1.5f, ImWet.WithAlpha(0.45f));
            if (ring > 0f)
            {
                ImRing(p, r * 1.22f, r * (1.3f + 2.7f * ring), t, 1f, turn + t * 0.4f, tip);
                for (int k = 0; k < 5 && r > 7f; k++)
                {
                    float q = (k + 1f) / 5f;
                    OrbHoop(p, r * (1.32f + 2.5f * ring * q), turn, tip, (2.6f - 1.5f * q) * Mathf.Min(1.4f, r / 14f), (k == 0 ? ImPale : k < 3 ? ImHot : ImWet).WithAlpha(1f - 0.35f * q), 40, 0.8f - 0.12f * k);
                }
            }
            OrbDisc(p, r, ImVoid, ImVoid, ImVoid.Mix(ImWet, 0.5f));
            float w = 0.9f + r * 0.1f, b = 1f + 0.03f * Mathf.Sin(t * 41f);
            OrbHoop(p, r * 1.1f * b, 0f, MathX.Pi / 2f - 0.64f, w * 2.4f, ImHot.WithAlpha(0.55f), 30);
            OrbHoop(p, r * 1.1f * b, 0f, MathX.Pi / 2f - 0.64f, w, ImPale, 30);
        }

        /// What's drawn in from all round: streaks winding down into `p`.
        void ImInfall(Vector3 p, float R, float t, float a, int n, int seed, float w = 3f)
        {
            if (a <= 0.01f)
                return;
            n = ImMany(n);
            for (int i = 0; i < n; i++)
            {
                float u = MathX.Fmod(OrbRnd(i + seed) + t * (1.5f + 0.7f * OrbRnd(i + seed + 90)), 1f);
                Rgba col = i % 4 == 0 ? ImPale : i % 4 == 1 ? ImHot : ImWet;
                EfStick(ImInfallAt(p, R, Mathf.Max(0f, u - 0.13f), i + seed), ImInfallAt(p, R, u, i + seed), 0.3f, w * (0.5f + 0.8f * OrbRnd(i + seed + 11)), ImWet.WithAlpha(0f), col.WithAlpha(a * Mathf.Min(1f, u * 5f)));
            }
        }

        static Vector3 ImInfallAt(Vector3 p, float R, float q, int seed)
        {
            float e = q * q;
            V2 d = V2.FromAngle(OrbRnd(seed + 40) * MathX.Tau + 2.6f * e) * (R * (0.55f + 0.45f * OrbRnd(seed + 20)) * (1f - e));
            return new Vector3(p.x + d.X, p.y + d.Y, Mathf.Max(0.8f, Mathf.Lerp(2f + 46f * OrbRnd(seed + 70) * OrbRnd(seed + 71), p.z, e)));
        }

        /// The floor under a pull: darkened, arms of blood winding in.
        void ImSink(V2 c, float R, float t, float a)
        {
            if (a <= 0.01f)
                return;
            EfBegin(c);
            EfDown();
            FanGradient(c, R * 1.15f, ImVoid.WithAlpha(0.86f * a), ImVoid.WithAlpha(0f), 44);
            for (int k = 0; k < 6; k++)
            {
                V2 q = c;
                for (int i = 1; i <= 16; i++)
                {
                    float u = i / 16f;
                    V2 p = c + V2.FromAngle(k * MathX.Tau / 6f + t * 5f + u * 2.9f) * (R * u);
                    Line(q, p, 7f * (1f - u) + 1.5f, ImWet.WithAlpha(0.5f * a * (1f - 0.8f * u)));
                    Line(q, p, 2.6f * (1f - u) + 0.6f, ImHot.WithAlpha(0.8f * a * (1f - 0.7f * u)));
                    q = p;
                }
            }
            for (int k = 0; k < 3; k++)
            {
                float u = MathX.Fmod(t * 1.9f + k / 3f, 1f);
                Arc(c, R * (1f - u * u), 1.6f + 1.6f * u, ImHot.WithAlpha(0.75f * a * u), 48);
            }
            EfUp();
            EfEnd();
        }

        // --- What comes back out of it -------------------------------------------------------------------------------------------

        /// Blood left on the floor.
        void ImSplat(V2 c, float R, float a, int seed)
        {
            if (a <= 0.01f || R < 2f)
                return;
            EfBegin(c);
            EfDown();
            int fingers = R > 60f ? 21 : 13;
            for (int j = 0; j < fingers; j++)
            {
                float an = (j + 0.8f * OrbRnd(seed + j * 3 + 7)) * MathX.Tau / fingers, len = R * (0.72f + 0.67f * OrbRnd(seed + j * 3 + 8) * OrbRnd(seed + j * 3 + 9)), w = Mathf.Min(R, 55f) * (0.04f + 0.05f * OrbRnd(seed + j + 90));
                V2 d = V2.FromAngle(an), o = d.Orthogonal(), from = c + d * (R * 0.5f), to = c + d * len;
                Rgba deep = ImDeep.WithAlpha(a);
                VQuad(from + o * (w * 1.8f), deep, from - o * (w * 1.8f), deep, to - o * (w * 0.5f), deep, to + o * (w * 0.5f), deep);
                Circle(to, w * 1.25f, deep, 12);
                Circle(to + new V2(-w * 0.3f, -w * 0.35f), w * 0.4f, ImWet.Mix(ImDeep, 0.3f).WithAlpha(a), 8);
            }
            const int n = 60;
            V2 was = ImSplatEdge(0, n, R, seed);
            for (int i = 0; i < n; i++)
            {
                V2 now = ImSplatEdge(i + 1, n, R, seed);
                VTri(c, ImDeep.WithAlpha(0.95f * a), c + was, ImDeep.WithAlpha(a), c + now, ImDeep.WithAlpha(a));
                VTri(c, ImWet.WithAlpha(0.75f * a), c + was * 0.9f, ImWet.WithAlpha(0.3f * a), c + now * 0.9f, ImWet.WithAlpha(0.3f * a));
                was = now;
            }
            for (int i = 0; i < 16; i++)
            {
                V2 d = V2.FromAngle(OrbRnd(seed + i + 200) * MathX.Tau), p = c + d * (R * (0.9f + 0.5f * OrbRnd(seed + i + 230)));
                float r = 1.6f + 4f * OrbRnd(seed + i + 260);
                Circle(p, r, ImDeep.WithAlpha(0.95f * a), 9);
                Line(p, p - d * (r * 2.6f), r * 0.9f, ImDeep.WithAlpha(0.8f * a));
            }
            for (int i = 0; i < 4; i++)
                Arc(c, R * (0.22f + 0.1f * i), 1.5f, ImHot.WithAlpha(0.5f * a), 8, seed + i * 1.9f, 0.9f);
            EfUp();
            EfEnd();
        }

        static V2 ImSplatEdge(int i, int n, float R, int seed)
        {
            float an = (i % n) * MathX.Tau / n;
            return V2.FromAngle(an) * (R * (0.68f + 0.07f * Mathf.Sin(an * 3f + OrbRnd(seed) * 6f) + 0.06f * Mathf.Sin(an * 5f + OrbRnd(seed + 1) * 6f) + 0.045f * Mathf.Sin(an * 11f + OrbRnd(seed + 2) * 6f)));
        }

        /// The splash standing up round where it went in: a wall, and tips that let go of a drop.
        void ImCrown(V2 c, float R, float H, float age, int seed)
        {
            const float life = 0.52f;
            const int n = 17;
            if (age < 0f || age > life + 0.25f)
                return;
            float up = Mathf.Sin(MathX.Pi * Mathf.Clamp01(age / life)), r = R * (0.3f + 0.5f * OrbEase(age, 0f, 0.4f));
            if (up > 0.02f)
            {
                EfWave(c, r, H * 0.44f * up, ImDeep.WithAlpha(0.95f), 44, 0f, MathX.Tau, 0.4f);
                EfWave(c, r, H * 0.34f * up, ImWet.WithAlpha(0.95f), 44, 0f, MathX.Tau, 0.4f);
            }
            for (int i = 0; i < n; i++)
            {
                float h = H * (0.55f + 0.6f * OrbRnd(seed + i + 30)) * up, fly = age - 0.2f;
                V2 d = V2.FromAngle((i + 0.5f * OrbRnd(seed + i)) * MathX.Tau / n);
                if (h > 2f)
                {
                    for (int k = 0; k <= 5; k++)
                    {
                        float u = k / 5f;
                        imWay[k] = Orb3(c + d * (r + h * 0.5f * u * u), h * (1.5f * u - 0.5f * u * u));
                    }
                    Vector3 tip = imWay[5];
                    ImRun(5, 9f, 2.2f);
                    EfBall(OrbXY(tip), tip.z, 3.4f, ImWet, 9);
                    EfBall(OrbXY(tip), tip.z + 1.2f, 1f, ImPale, 6);
                }
                if (fly <= 0f || i % 2 == 1)
                    continue;
                float z0 = H * (0.8f + 0.4f * OrbRnd(seed + i + 60)), z = z0 + 150f * fly - 430f * fly * fly;
                if (z > 1f)
                {
                    V2 at = c + d * (r + H * 0.4f + 120f * fly);
                    ImDrop(new Vector3(at.X, at.Y, z), new Vector3(d.X * 120f, d.Y * 120f, 150f - 860f * fly), 2.8f);
                }
            }
        }

        /// It comes back out, `age` s ago: a white heart, the wave, the splash, the blood flung, and what's left on the floor for `stay` s.
        void ImBlast(V2 c, float R, float age, int seed, float H, float stay)
        {
            if (age < 0f)
                return;
            float e = OrbEase(age, 0f, 0.3f), k = OrbLin(age, 0f, 0.42f);
            ImSplat(c, R * 0.8f * OrbEase(age, 0f, 0.14f), 1f - OrbLin(age, stay, stay + 0.35f), seed);
            if (k < 1f)
            {
                EfBegin(c);
                EfDown();
                FanGradient(c, R * 1.1f, ImPale.WithAlpha(0.8f * (1f - k)), ImHot.WithAlpha(0f), 40);
                Arc(c, R * 1.15f * e, 7f * (1f - k) + 1.4f, ImPale.WithAlpha(1f - k), 60);
                EfUp();
                EfWave(c, R * 1.1f * e, 50f * (1f - k) + 4f, ImHot.WithAlpha(0.9f * (1f - k)), 52);
                EfWave(c, R * 0.95f * e, 24f * (1f - k), ImPale.WithAlpha(0.95f * (1f - k)), 48);
                EfEnd();
            }
            if (age < 0.17f)
            {
                float q = age / 0.17f, grown = OrbEase(q, 0f, 1f);
                EfDome(c, R * (0.3f + 0.6f * grown), R * (0.3f + 0.5f * grown), ImPale.WithAlpha(0.7f * (1f - q)));
                EfPuff(c, 26f, R * 0.5f * (0.7f + 0.6f * q), Rgba.White.WithAlpha((FxCalm ? 0.4f : 1f) * (1f - q)));
                Vector3 m = Orb3(c, 26f);
                for (int i = 0; i < 12; i++)
                {
                    Vector3 d = OrbFace(i * MathX.Tau / 12f + seed);
                    float len = R * (0.7f + 0.6f * OrbRnd(seed + i));
                    EfStick(m + d * (len * q * 0.7f), m + d * (len * (0.4f + 0.8f * q)), 6f * (1f - q), 0.5f, Rgba.White.WithAlpha(1f - q), ImHot.WithAlpha(1f - q));
                }
            }
            ImCrown(c, R, H, age - 0.02f, seed);
            if (age > 1.1f)
                return;
            for (int i = 0, n = ImMany(40); i < n; i++)
            {
                Vector3 p = ImFlungAt(c, R, age, i + seed);
                if (p.z < 1f)
                    continue;
                if (i % 3 == 0)
                    ImDrop(p, p - ImFlungAt(c, R, Mathf.Max(0f, age - 0.02f), i + seed), 2f + 2.2f * OrbRnd(i + seed + 80));
                else
                    EfStick(p, ImFlungAt(c, R, Mathf.Max(0f, age - 0.05f), i + seed), 2f + 3f * OrbRnd(i + seed + 90), 0.4f, i % 3 == 1 ? ImWet : ImHot, ImDeep.WithAlpha(0.4f));
            }
            for (int i = 0, n = ImMany(10); i < n; i++)
            {
                float u = OrbLin(age, 0.02f, 0.5f + 0.4f * OrbRnd(i + seed));
                if (u > 0f && u < 1f)
                    EfPuff(c + V2.FromAngle(i * 0.63f + seed) * (R * (0.3f + 0.7f * OrbEase(u, 0f, 1f))), 8f + 20f * u, 15f + 15f * u, new Rgba(0.45f, 0.03f, 0.08f, 0.4f * (1f - u)));
            }
        }

        static Vector3 ImFlungAt(V2 c, float R, float q, int seed)
        {
            V2 d = V2.FromAngle(OrbRnd(seed + 9) * MathX.Tau) * (R * (0.9f + 2.1f * OrbRnd(seed + 31)) * q * (1f - 0.35f * q));
            return new Vector3(c.X + d.X, c.Y + d.Y, 16f + (90f + 250f * OrbRnd(seed + 57)) * q - 470f * q * q);
        }

        /// A blow landing in a body, `age` s ago: a pop, and its blood.
        void ImHit(Vector3 p, float r, float age, int seed)
        {
            NdPop(p, r, age, ImHot);
            if (age < 0f || age > 0.34f)
                return;
            for (int i = 0; i < 9; i++)
            {
                float an = OrbRnd(i + seed) * MathX.Tau, v = r * (4f + 6f * OrbRnd(i + seed + 20)), vz = 40f + 130f * OrbRnd(i + seed + 40), was = Mathf.Max(0f, age - 0.045f);
                float z = p.z + vz * age - 460f * age * age;
                if (z <= 1f)
                    continue;
                var d = new Vector3(Mathf.Cos(an) * v, Mathf.Sin(an) * v, 0f);
                EfStick(p + d * age + new Vector3(0f, 0f, z - p.z), p + d * was + new Vector3(0f, 0f, vz * was - 460f * was * was), 3.4f, 0.4f, ImWet, ImDeep.WithAlpha(0.5f));
            }
        }
    }
}
