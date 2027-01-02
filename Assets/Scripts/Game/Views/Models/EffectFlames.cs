using UnityEngine;

namespace Arena
{
    /// Fire for the 3D view, the Fireball's (BallOrbitLook.cs, BallLobLook.cs): every flame is one smooth sheet facing the camera,
    /// its colour from how hot it is there (FlHeat: smoke red, orange, gold, near white), hottest down its middle and at its root.
    ///   EfTongue   a tongue of flame that curls and flickers as it runs to its point
    ///   EfFire     a standing fire: tongues inside one another
    ///   EfBillow   a rolling cloud of it, cooling from white hot to smoke
    ///   EfFireball the ball: tongues peeling back round a churning, white-hot heart
    public partial class ArenaApp
    {
        static readonly float[] FlAcross = { -1f, -0.72f, -0.3f, 0.3f, 0.72f, 1f };
        static readonly Rgba FlSoot = new Rgba(0.13f, 0.11f, 0.12f);
        readonly Vector3[] flRow = new Vector3[6], flPrev = new Vector3[6];
        readonly Color[] flInk = new Color[6], flWas = new Color[6];

        /// The colour of fire this hot (0 to 1), and `a` opaque.
        static Rgba FlHeat(float h, float a)
        {
            h = Mathf.Clamp01(h);
            Rgba c = h < 0.3f ? new Rgba(0.5f, 0.06f, 0.03f).Mix(new Rgba(0.93f, 0.2f, 0.04f), h / 0.3f)
                : h < 0.55f ? new Rgba(0.93f, 0.2f, 0.04f).Mix(new Rgba(1f, 0.5f, 0.07f), (h - 0.3f) / 0.25f)
                : h < 0.8f ? new Rgba(1f, 0.5f, 0.07f).Mix(new Rgba(1f, 0.82f, 0.28f), (h - 0.55f) / 0.25f)
                : new Rgba(1f, 0.82f, 0.28f).Mix(new Rgba(1f, 0.98f, 0.86f), (h - 0.8f) / 0.2f);
            return c.WithAlpha(a);
        }

        /// A tongue from `root` running `way` (both in the camera's space), `width` across at its widest, leaning over by `bend` of its length;
        /// `foot`: it stands on something, so its root is rounded off.
        void EfTongue(Vector3 root, Vector3 way, float width, float bend, float heat, float a, float t, float seed, int n = 9, bool foot = false)
        {
            float len = new Vector2(way.x, way.y).magnitude;
            if (a <= 0.01f || len < 1f || width < 0.4f)
                return;
            Vector3 side = new Vector3(-way.y, way.x, 0f) / len;
            for (int j = 0; j <= n; j++)
            {
                float s = (float)j / n;
                float curl = s * (0.15f * Mathf.Sin(t * 10f + seed * 3.7f - s * 4.2f) + 0.06f * Mathf.Sin(t * 19f + seed * 7.1f - s * 9f)) + bend * s * s;
                float w = width * 0.5f * (s < 0.25f ? 0.62f + 0.38f * Mathf.Sin(s / 0.25f * MathX.Pi * 0.5f) : Mathf.Pow(Mathf.Max(0f, 1f - (s - 0.25f) / 0.75f), 0.8f));
                w *= 1f + 0.13f * Mathf.Sin(t * 15f + seed * 5.3f - s * 11f);
                Vector3 m = root + way * s + side * (curl * len);
                if (foot)
                    w *= Mathf.Sqrt(Mathf.Clamp01(s / 0.24f + 0.02f));
                float gone = a * Mathf.Clamp01((1f - s) * 2.2f);
                for (int i = 0; i < 6; i++)
                {
                    float u = FlAcross[i];
                    flRow[i] = m + side * (w * u);
                    flInk[i] = EfInk(FlHeat(heat * (1f - 0.62f * s) * (1f - 0.42f * u * u), i == 0 || i == 5 ? 0f : gone));
                }
                if (j > 0)
                    for (int i = 0; i < 5; i++)
                        EfQuadCam(flPrev[i], flRow[i], flRow[i + 1], flPrev[i + 1], flWas[i], flInk[i], flInk[i + 1], flWas[i + 1]);
                System.Array.Copy(flRow, flPrev, 6);
                System.Array.Copy(flInk, flWas, 6);
            }
        }

        /// Fire along a path (0 its head, 1 its tail), `w` across at the head, flickering to nothing: a trail.
        void EfTrail(System.Func<float, Vector3> at, int n, float w, float heat, float a, float t)
        {
            if (!Ef3D || a <= 0.01f)
                return;
            Vector3 head = at(0f), tail = at(1f), mid = at(0.4f);
            if ((head - tail).sqrMagnitude < 4f)
                return;
            EfSolidAt(new V2(mid.x, mid.y));
            Vector3 was = EfCam(head);
            for (int j = 0; j <= n; j++)
            {
                float s = (float)j / n;
                Vector3 m = EfCam(at(s)), nx = EfCam(at(Mathf.Min(1f, s + 0.5f / n))), run = j == n ? m - was : nx - m;
                float l = Mathf.Max(1e-3f, new Vector2(run.x, run.y).magnitude), half = w * 0.5f * Mathf.Pow(1f - s, 0.7f) * (1f + 0.16f * Mathf.Sin(t * 24f - s * 13f));
                Vector3 side = new Vector3(-run.y, run.x, 0f) / l;
                Vector3 c = m + side * (w * 0.32f * s * Mathf.Sin(t * 17f - s * 8f));
                for (int i = 0; i < 6; i++)
                {
                    float u = FlAcross[i];
                    flRow[i] = c + side * (half * u);
                    flInk[i] = EfInk(FlHeat(heat * (1f - 0.6f * s) * (1f - 0.42f * u * u), i == 0 || i == 5 ? 0f : a * Mathf.Clamp01((1f - s) * 1.7f)));
                }
                if (j > 0)
                    for (int i = 0; i < 5; i++)
                        EfQuadCam(flPrev[i], flRow[i], flRow[i + 1], flPrev[i + 1], flWas[i], flInk[i], flInk[i + 1], flWas[i + 1]);
                System.Array.Copy(flRow, flPrev, 6);
                System.Array.Copy(flInk, flWas, 6);
                was = m;
            }
            EfSolidDone();
        }

        /// A churning round of fire at `m` (the camera's space): `core` hot at `heart`, `rim` hot at its lumpy edge, `soot` dark there.
        void EfFireDisc(Vector3 m, float r, Vector3 heart, float core, float rim, float a, float t, float seed, float lump = 0.1f, int segs = 18, float soot = 0f)
        {
            Color c0 = EfInk(FlHeat(core, a)), c1 = EfInk(FlHeat(Mathf.Lerp(core, rim, 0.55f), a).Mix(FlSoot, soot * 0.6f).WithAlpha(a)), c2 = EfInk(FlHeat(rim, a).Mix(FlSoot, soot).WithAlpha(a * 0.92f)), c3 = EfInk(FlHeat(rim * 0.8f, 0f).Mix(FlSoot, soot).WithAlpha(0f));
            Vector3 pi = heart, pm = heart, po = heart;
            for (int i = 0; i <= segs; i++)
            {
                float g = MathX.Tau * (i % segs) / segs;
                float w = r * (1f + lump * (Mathf.Sin(g * 3f + seed * 2.9f + t * 6f) + 0.6f * Mathf.Sin(g * 5f - seed * 4.1f - t * 9f)));
                Vector3 d = new Vector3(Mathf.Cos(g), Mathf.Sin(g), 0f), ni = Vector3.Lerp(heart, m + d * w, 0.55f), nm = m + d * (w * 0.88f), no = m + d * (w * 1.1f);
                if (i > 0)
                {
                    EfTriCam(heart, pi, ni, c0, c1, c1);
                    EfQuadCam(pi, pm, nm, ni, c1, c2, c2, c1);
                    EfQuadCam(pm, po, no, nm, c2, c3, c3, c2);
                }
                pi = ni; pm = nm; po = no;
            }
        }

        /// A fire standing at `at`, `w` across its foot and `h` tall.
        void EfFire(V2 at, float z0, float w, float h, float a, float t, float seed, float lean = 0f)
        {
            if (!Ef3D || a <= 0.01f || h < 2f)
                return;
            EfSolidAt(at);
            Vector3 lo = EfCam(EfV(at, z0)), up = EfCam(EfV(at, z0 + h)) - lo;
            float f = 0.88f + 0.12f * Mathf.Sin(t * 12f + seed * 2.3f);
            Vector3 x = new Vector3(w * 0.3f, 0f, 0f);
            EfTongue(lo - x, up * (0.62f * f), w * 0.6f, lean - 0.12f, 0.62f, a * 0.85f, t, seed + 1.3f, 9, true);
            EfTongue(lo + x, up * (0.7f * (1.76f - f)), w * 0.6f, lean + 0.12f, 0.62f, a * 0.85f, t, seed + 2.9f, 9, true);
            EfTongue(lo, up * f, w, lean, 0.7f, a * 0.9f, t, seed, 10, true);
            EfTongue(lo, up * (0.6f * f), w * 0.55f, lean, 1f, a, t, seed + 0.4f, 9, true);
            EfSolidDone();
        }

        /// A cloud of fire rolling: `heat` 1 white hot, 0 gone to smoke. `card`: its smoke is two discs the graphics card rounds (12 corners for 126), where it can.
        void EfBillow(Vector3 p, float r, float heat, float a, float t, float seed, bool card = false)
        {
            if (!Ef3D || a <= 0.01f || r < 1f)
                return;
            EfSolidAt(new V2(p.x, p.y));
            Vector3 m = EfCam(p), lit = m + new Vector3(-r * 0.14f, r * 0.26f, 0f);
            if (heat > 0.12f)
                EfFireDisc(m, r, lit, heat, heat * 0.5f, a, t * 0.5f, seed, 0.09f, 16, Mathf.Clamp01(1.25f - heat * 1.5f));
            else  // smoke, a little fire left in it
            {
                Rgba hi = new Rgba(0.3f, 0.26f, 0.26f).Mix(FlHeat(0.3f, 1f), Mathf.Clamp01(heat * 4f)), lo = FlSoot;
                if (card && PvRounds)
                {
                    float top = r * 0.75f, all = r * 1.2f;
                    glCur = EfInk(lo.WithAlpha(a * 0.9f));
                    bool drawn = PvDiscAt(m, new Vector3(all, 0f, 0f), new Vector3(0f, all, 0f), all, 0.58f, 0.83f);
                    glCur = EfInk(hi.WithAlpha(a * 0.7f));
                    if (drawn && PvDiscAt(lit, new Vector3(top, 0f, 0f), new Vector3(0f, top, 0f), top, 0.5f, 0.5f))
                    {
                        EfSolidDone();
                        return;
                    }
                }
                const int segs = 14;
                Color c0 = EfInk(hi.WithAlpha(a)), c1 = EfInk(lo.WithAlpha(a * 0.75f)), c2 = EfInk(lo.WithAlpha(0f));
                var unit = UnitCircle(segs);
                for (int i = 0; i < segs; i++)
                {
                    Vector3 u = new Vector3(unit[i].X, unit[i].Y, 0f) * r, v = new Vector3(unit[i + 1].X, unit[i + 1].Y, 0f) * r;
                    EfTriCam(lit, m + u * 0.7f, m + v * 0.7f, c0, c1, c1);
                    EfQuadCam(m + u * 0.7f, m + u * 1.2f, m + v * 1.2f, m + v * 0.7f, c1, c2, c2, c1);
                }
            }
            EfSolidDone();
        }

        /// The fireball at `p`, `r` big, its flames streaming along `wake` (world; its length is how far they reach).
        void EfFireball(Vector3 p, float r, Vector3 wake, float charge, float t, float seed)
        {
            if (!Ef3D || r < 0.8f)
                return;
            EfPuff(new V2(p.x, p.y), p.z, r * (1.75f + 0.1f * Mathf.Sin(t * 21f + seed)), new Rgba(1f, 0.32f, 0.06f, 0.2f));
            EfSolidAt(new V2(p.x, p.y));
            Vector3 m = EfCam(p), w = EfCam(p + wake) - m;
            float len = Mathf.Max(0.01f, new Vector2(w.x, w.y).magnitude), stretch = Mathf.Max(len, r * 0.9f);
            Vector3 back = len < r * 0.2f ? new Vector3(0f, 1f, 0f) : new Vector3(w.x, w.y, 0f) / len, across = new Vector3(-back.y, back.x, 0f);
            int n = r < 12f ? 5 : 9;
            for (int pass = 0; pass < 2; pass++)  // the outer flames, then the hotter ones over them
            {
                int count = pass == 0 ? n : n - 2;
                for (int i = 0; i < count; i++)
                {
                    // the outermost first, so the long ones down the middle lie over them
                    float k = 1f - (i / 2) / (float)((count + 1) / 2), s = (i % 2 == 0 ? 1f : -1f) * k, ang = s * (pass == 0 ? 2.05f : 1.6f);
                    float lick = 0.78f + 0.3f * Mathf.Sin(t * (13f + i) + seed * 1.9f + i * 2.6f);
                    Vector3 o = back * Mathf.Cos(ang) + across * Mathf.Sin(ang);
                    float reach = (pass == 0 ? stretch * (1.25f - 0.75f * k * k) : stretch * (0.8f - 0.45f * k * k)) * lick;
                    Vector3 way = back * reach + o * (r * 0.42f * k);
                    EfTongue(m + o * (r * (pass == 0 ? 0.62f : 0.42f)), way, r * (pass == 0 ? 1.15f : 0.8f), -0.16f * s, pass == 0 ? 0.6f : 0.86f, pass == 0 ? 0.9f : 0.95f, t, seed + i * 1.7f + pass * 9f, r < 12f ? 7 : 9);
                }
            }
            EfFireDisc(m, r, m - back * (r * 0.22f), 1f, 0.6f, 1f, t, seed, 0.07f, r < 12f ? 14 : 20);
            EfFireDisc(m - back * (r * 0.16f), r * 0.5f, m - back * (r * 0.24f), 1f, 0.86f, 0.95f, t * 1.3f, seed + 4f, 0.12f, 12);
            for (int i = 0; i < 3; i++)  // licks curling over the heart itself
            {
                float s = i - 1f, l = 0.8f + 0.25f * Mathf.Sin(t * 17f + i * 2.1f + seed);
                EfTongue(m + across * (s * r * 0.5f) - back * (r * 0.35f), back * (r * 1.35f * l), r * 0.3f, s * -0.2f, 0.98f, 0.55f + 0.3f * charge, t, seed + 20f + i, 6);
            }
            EfSolidDone();
        }
    }
}
