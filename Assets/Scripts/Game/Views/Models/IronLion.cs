using System.Collections.Generic;
using UnityEngine;

namespace Arena
{
    /// The Tank Soldier's Roar in the 3D view (Core/Roar.cs; Docs/RoarRework.md, "Iron Lion"), as its picked clip had it: breath runs in to its
    /// chest (IlBreath) while a lion's head of hot iron rises over it (IlLion), then the jaws open and waves of sound and embers run down the
    /// cone (IlBlast) over torn floor. Everyone who hears it gets a red "!" (IlMarks: it turns them all on you), whoever a wave reaches sparks.
    /// All from FxKind.IronLion, sent for the breath (Radius 0) and for the roar. The body's own move is SoldierCasts.cs's. IlFlat: the flat look.
    public partial class ArenaApp
    {
        static readonly Rgba IlDeep = new Rgba(0.42f, 0.06f, 0.03f), IlRed = new Rgba(0.95f, 0.2f, 0.07f), IlEmber = new Rgba(1f, 0.47f, 0.13f), IlGold = new Rgba(1f, 0.76f, 0.3f),
            IlPale = new Rgba(1f, 0.95f, 0.8f), IlInk = new Rgba(0.03f, 0.03f, 0.05f);
        const float IlShut = 0.4f;  // how long the head takes to go, its jaws shut

        struct IlTri { public Vector3 A, B, C; public Color Ca, Cb, Cc; public float D; }
        readonly List<IlTri> ilTris = new List<IlTri>();

        /// Who (`Foe`) or whose shot (0: at `At`) a roar reaches, `Lag` s in.
        struct IlStruck { public int Owner, Foe; public V2 At; public float Dir, Lag; }
        readonly List<IlStruck> ilStruck = new List<IlStruck>();

        /// KtTrails: every Roar going on; `glow`: the additive pass.
        void IlDraw(bool glow)
        {
            if (!fxOn)
                return;
            foreach (var fx in FxOf(FxKind.IronLion))
            {
                Player p;
                if (!game.Players.TryGetValue((int)fx.Pos2.X, out p) || LaunchHides(p))
                    continue;
                if (fx.Radius > 0f)
                    IlRoaring(fx, p, glow);
                else if (!p.Downed && !IlRoared(fx))
                    IlRising(fx.T, p, glow);
            }
        }

        /// This breath's roar is here already.
        bool IlRoared(Effect breath)
        {
            foreach (var fx in FxOf(FxKind.IronLion))
                if (fx.Radius > 0f && (int)fx.Pos2.X == (int)breath.Pos2.X && fx.T < breath.T)
                    return true;
            return false;
        }

        static float IlStep(float t, float a, float b) => GlSmooth(Mathf.Clamp01((t - a) / (b - a)));

        static Vector3 IlOver(Player p, float aim, float ahead, float up) => new Vector3(p.Disp.X + Mathf.Cos(aim) * ahead, p.Disp.Y + Mathf.Sin(aim) * ahead, up);

        /// The breath: the head comes up over it, its jaws still shut.
        void IlRising(float t, Player p, bool glow)
        {
            IlBreath(p.Disp, 120f, IlStep(t, 0.04f, 0.26f) * (1f - IlStep(t, 0.34f, Game.RoarYell)), glow);
            float on = IlStep(t, 0.2f, Game.RoarYell + 0.02f), gone = Mathf.Clamp01((t - Game.RoarYell - 0.2f) / 0.25f);  // (the roar is a moment behind on a guest's screen; if none comes, it fades)
            if (on > 0f && gone < 1f)
                IlLion(IlOver(p, p.Aim, 8f + 30f * on, 30f + 62f * on), p.Aim, -0.3f * (1f - IlStep(t, 0.3f, Game.RoarYell)) * on, 22f + 30f * on, -0.02f + 0.14f * IlStep(t, 0.26f, 0.36f), 0f, Mathf.Min(1f, on * 1.6f) * (1f - gone), glow);
        }

        void IlRoaring(Effect fx, Player p, bool glow)
        {
            float a = fx.T, aim = fx.Pos2.Y, last = Game.RoarLasts, gone = IlStep(a, last, last + IlShut);
            IlBlast(p.Disp, fx.Pos, aim, a, last, glow);
            IlWave(fx.Pos, a, glow);
            IlMarks(fx.Pos, a, glow);
            IlSparks(fx, a, glow);
            if (gone >= 1f || p.Downed)
                return;
            float wide = Mathf.Clamp01((a + 0.06f) / 0.16f), shut = Mathf.Clamp01((a - last + 0.14f) / 0.14f), hop = a < 0.3f ? Mathf.Sin(MathX.Pi * a / 0.3f) : 0f;
            float jaw = 0.12f + 0.98f * KnUp(wide) - 1.09f * shut * shut, pitch = 0.34f * KnUp(Mathf.Clamp01((a + 0.03f) / 0.13f)) * (1f - IlStep(a, last - 0.1f, last + 0.05f));
            IlLion(IlOver(p, aim, 38f, 92f + 26f * gone), aim, pitch, 52f * (1f + 0.07f * hop + 0.2f * gone), jaw, a < last - 0.1f ? 1f : 0f, 1f - gone, glow);
        }

        /// Juice's new-effects pass (ClipEffect): one begins to roar. Who and what its waves will reach sparks as they do.
        void IlWentOff(Effect fx)
        {
            int owner = (int)fx.Pos2.X;
            ilStruck.RemoveAll(h => h.Owner == owner);
            if (fx.Radius <= 0f)
                return;
            foreach (var e in game.Enemies.Values)
            {
                if (ilStruck.Count >= 40)
                    break;
                V2 to = e.Disp - fx.Pos;
                if (!game.IsSpawning(e) && MathX.InCone(fx.Pos, fx.Pos2.Y, Game.RoarHalf, fx.Radius, e.Disp, e.Radius, inner: -1f, padBody: false))
                    ilStruck.Add(new IlStruck { Owner = owner, Foe = e.Id, At = e.Disp, Dir = to.Angle, Lag = to.Length / Game.RoarSpeed });
            }
            int shots = 0;
            foreach (var b in game.Bullets.Values)
            {
                if (shots >= 24)
                    break;
                V2 to = b.Pos - fx.Pos;
                if (!Defs.IsEnemyShot(b.Kind) || !MathX.InCone(fx.Pos, fx.Pos2.Y, Game.RoarHalf, fx.Radius, b.Pos, b.Radius, inner: -1f, padBody: true))
                    continue;
                float lag = to.Length / (Game.RoarSpeed + b.Vel.Length);
                ilStruck.Add(new IlStruck { Owner = owner, At = b.Pos + b.Vel * lag, Dir = fx.Pos2.Y, Lag = lag });
                shots++;
            }
        }

        void IlSparks(Effect fx, float a, bool glow)
        {
            oaCol = IlGold;
            foreach (var h in ilStruck)
            {
                if (h.Owner != (int)fx.Pos2.X)
                    continue;
                Enemy e = null;
                if (h.Foe != 0)
                    game.Enemies.TryGetValue(h.Foe, out e);
                for (int k = 0; k < (e != null ? Game.RoarWaves.Length : 1); k++)
                {
                    float s = a - h.Lag - (k > 0 ? Game.RoarWaves[k] + 0.08f : 0f);  // (it's been blown back a way by the second)
                    if (s < 0f || s > 0.5f)
                        continue;
                    V2 at = e != null ? e.Disp : h.At;
                    EfBegin(at, 26f);
                    OaHit(new Vector3(at.X, at.Y, 26f), h.Dir, h.Foe == 0 ? 0.7f : k == 0 ? 1.2f : 0.6f, s, h.Foe * 7 + k * 31 + (int)h.At.X, glow);
                    EfEnd();
                }
            }
        }

        /// The breath before it: air and dust run in to its chest.
        void IlBreath(V2 c, float r, float on, bool glow)
        {
            if (on <= 0.02f)
                return;
            EfBegin(c, 26f);
            if (glow)
                EfPuff(c, 30f, 30f * on, IlEmber.WithAlpha(0.6f * on));
            else
            {
                for (int i = 0; i < 30; i++)
                {
                    float u = Mathf.Repeat(0.5f + 0.5f * EfNoise(i * 5) + game.AnimT * 3.2f, 1f), g = EfNoise(i * 11) * MathX.Pi + 0.9f * u, l0 = 8f + r * (1f - u), l1 = l0 + 22f * (1f - 0.5f * u), z = 28f + 24f * EfNoise(i * 7) * (1f - u);
                    V2 d = V2.FromAngle(g), e = V2.FromAngle(g - 0.16f);
                    EfBar(new Vector3(c.X + d.X * l0, c.Y + d.Y * l0, z), new Vector3(c.X + e.X * l1, c.Y + e.Y * l1, z), 2.8f, 0.4f, IlPale.WithAlpha(u * on), IlEmber.WithAlpha(0f));
                }
                for (int i = 0; i < 2; i++)
                {
                    float u = Mathf.Repeat(game.AnimT * 3.2f + 0.5f * i, 1f);
                    EfWave(c, r * (1f - u) + 10f, 12f * u, IlEmber.WithAlpha(0.5f * u * on));
                }
            }
            EfEnd();
        }

        /// The first shout, out every way: everyone hears it.
        void IlWave(V2 c, float a, bool glow)
        {
            float u = a / 0.55f;
            if (u >= 1f)
                return;
            float r = 300f * KnUp(u), f = 1f - u;
            EfBegin(c, 8f);
            if (glow)
                EfWave(c, r, 26f * f, IlEmber.WithAlpha(0.3f * f), 48);
            else
            {
                EfWave(c, r, 30f * f + 3f, IlEmber.WithAlpha(0.6f * f), 52, 0f, MathX.Tau, 0.5f);
                EfWave(c, r * 0.9f, 16f * f + 2f, IlPale.WithAlpha(0.5f * f), 52, 0f, MathX.Tau, 0.5f);
            }
            EfEnd();
        }

        /// Each that hears it: a red "!" over it, popping up.
        void IlMarks(V2 from, float age, bool glow)
        {
            foreach (var e in game.Enemies.Values)
            {
                float a = age - 0.05f - Mathf.Min(0.35f, e.Disp.DistanceTo(from) / 1400f);
                if (a < 0f || a > 1f || game.IsSpawning(e) || Game.DevourUnder(e))
                    continue;
                float pop = KnUp(a / 0.12f) * (1f + 0.35f * Mathf.Max(0f, 1f - a / 0.22f)), al = 1f - Mathf.Clamp01((a - 0.8f) / 0.2f), z = 40f + e.Radius + 4f * Mathf.Sin(a * 9f);
                V2 c = e.Disp;
                EfBegin(c, z);
                if (glow)
                    EfPuff(c, z + 8f, 13f * pop, IlRed.WithAlpha(0.55f * al));
                else
                {
                    Vector3 lo = new Vector3(c.X, c.Y, z + 2f), hi = new Vector3(c.X, c.Y, z + 2f + 19f * pop);
                    EfBar(lo, hi, 5f * pop, 9f * pop, IlDeep.WithAlpha(al), IlDeep.WithAlpha(al));
                    EfBar(lo + new Vector3(0f, 0f, 1f), hi - new Vector3(0f, 0f, 1.2f), 2.8f * pop, 6.4f * pop, IlEmber.WithAlpha(al), IlGold.WithAlpha(al));
                    EfBall(c, z - 4f, 4f * pop, IlDeep.WithAlpha(al), 9);
                    EfBall(c, z - 4f, 2.8f * pop, IlGold.WithAlpha(al), 9);
                }
                EfEnd();
            }
        }

        // --- What comes out of its mouth ---------------------------------------------------------------------------------------

        /// Hoops of sound growing down the cone from `c`, walls of it over the floor, embers in them; the floor torn from `floor`, where it began.
        void IlBlast(V2 c, V2 floor, float aim, float a, float lasts, bool glow)
        {
            if (a < 0f || a > lasts + 0.5f)
                return;
            const float far = Game.RoarReach, half = Game.RoarHalf, v = Game.RoarSpeed, gap = 0.085f;
            V2 dir = V2.FromAngle(aim);
            Vector3 way = new Vector3(dir.X, dir.Y, 0f);
            float end = 1f - Mathf.Clamp01((a - lasts) / 0.5f), reach = Mathf.Min(far, a * v);
            for (int i = 0; gap * i <= lasts - 0.1f; i++)
            {
                float r = v * (a - gap * i), u = r / far;
                if (r < 30f || u >= 1f)
                    continue;
                float f = Mathf.Min(1f, (r - 30f) / 50f) * (1f - u * u), wide = half * (0.75f + 0.25f * u);
                V2 q = c + dir * r;
                EfBegin(q, 40f);
                if (glow)
                    EfWave(c, r, 52f, IlEmber.WithAlpha(0.28f * f), 20, aim - half, 2f * half);
                else
                {
                    EfWave(c, r, 30f + 44f * u, (i % 2 == 0 ? IlEmber : IlGold).WithAlpha(0.72f * f), 26, aim - wide, 2f * wide, 0.55f);
                    EfWave(c, r - 4f, 12f + 10f * u, IlPale.WithAlpha(0.8f * f), 26, aim - half * 0.9f, 1.8f * half, 0.4f);
                    IlHoop(new Vector3(q.X, q.Y, Mathf.Lerp(74f, 48f, u)), way, 15f + 62f * u, IlPale.Mix(IlEmber, u).WithAlpha(0.95f * f), a * 60f - i, 26f + 30f * u);
                }
                EfEnd();
            }
            if (glow)
                return;
            EfBegin(c + dir * 120f, 30f);
            EfDown();
            for (int i = 0; i < 7; i++)
            {
                float l = reach - 40f - 24f * Mathf.Abs(EfNoise(i * 7)), g = aim + half * 0.92f * (i - 3f) / 3f;
                if (l > 10f)
                    IlRip(floor + V2.FromAngle(g) * 40f, g, l, 8, 7f, i * 13 + 5, end);
            }
            EfUp();
            for (int i = 0; i < 46 && a < lasts + 0.15f; i++)  // embers on the way
            {
                float u = Mathf.Repeat(0.5f + 0.5f * EfNoise(i * 3) + a * 2.3f, 1f), r = 36f + u * (far - 36f);
                if (r > reach || a - r / v > lasts)
                    continue;
                float z = Mathf.Max(3f, Mathf.Lerp(62f, 34f, u) + (10f + 34f * u) * EfNoise(i * 23));
                V2 d = V2.FromAngle(aim + half * 0.95f * EfNoise(i * 17)), p = c + d * r, q = c + d * Mathf.Min(far, r + 30f);
                EfBar(new Vector3(p.X, p.Y, z), new Vector3(q.X, q.Y, z), 0.5f, 4f * (1f - 0.6f * u), IlEmber.WithAlpha(0f), (i % 3 == 0 ? IlPale : IlGold).WithAlpha(1f - u * u));
            }
            for (int i = 0; i < 18; i++)  // dust off the floor
            {
                float u = Mathf.Repeat(0.5f + 0.5f * EfNoise(i * 5) + a * 1.2f, 1f);
                if (u * far < reach)
                    EfPuff(c + V2.FromAngle(aim + half * EfNoise(i * 19)) * (u * far), 6f + 20f * u, 9f + 20f * u, new Rgba(0.58f, 0.5f, 0.46f, 0.26f * (1f - u) * end));
            }
            for (int i = 0; i < 16; i++)  // chips of it, thrown
            {
                float s = a - 0.05f * i;
                if (s >= 0f && s < 0.58f)
                    IlChunk(floor + V2.FromAngle(aim + half * 0.9f * EfNoise(i * 29)) * (60f + 330f * s), 110f * s - 190f * s * s, 3.4f + 1.4f * EfNoise(i), i);
            }
            EfEnd();
        }

        /// A hoop of sound in the air, square to `way`: a bright band and, `skirt` px long, what it drags behind it.
        void IlHoop(Vector3 mid, Vector3 way, float r, Rgba col, float seed, float skirt)
        {
            const int n = 40;
            const float w = 5.5f;
            Vector3 x = new Vector3(-way.y, way.x, 0f).normalized, y = Vector3.Cross(way, x).normalized;
            Color lit = EfInk(col), half = EfInk(col.WithAlpha(col.A * 0.45f)), none = EfInk(col.WithAlpha(0f));
            Vector3 w0 = Vector3.zero, w1 = w0, w2 = w0, w3 = w0, w4 = w0;
            for (int i = 0; i <= n; i++)
            {
                float g = i * MathX.Tau / n, q = r * (1f + 0.05f * Mathf.Sin(g * 9f + seed));
                Vector3 d = x * Mathf.Cos(g) + y * Mathf.Sin(g);
                Vector3 n0 = IlAir(mid + d * (q - w * 0.5f)), n1 = IlAir(mid + d * (q + w * 0.5f)), n2 = IlAir(mid + d * q - way * (w * 0.5f)), n3 = IlAir(mid + d * q + way * (w * 0.5f)), n4 = IlAir(mid + d * (q * 0.86f) - way * skirt);
                if (i > 0)
                {
                    EfQuadCam(w0, n0, n1, w1, lit, lit, lit, lit);
                    EfQuadCam(w2, n2, n3, w3, lit, lit, lit, lit);
                    EfQuadCam(w1, n1, n4, w4, half, half, none, none);
                }
                w0 = n0; w1 = n1; w2 = n2; w3 = n3; w4 = n4;
            }
        }

        /// To the camera, never under the floor.
        Vector3 IlAir(Vector3 p)
        {
            p.z = Mathf.Max(1f, p.z);
            return EfCam(p);
        }

        /// A furrow: torn floor, embers in it cooling with `cool`.
        void IlRip(V2 at, float g, float len, int n, float wide, int seed, float cool)
        {
            V2 was = at;
            for (int k = 1; k <= n; k++)
            {
                V2 q = at + V2.FromAngle(g + 0.045f * EfNoise(seed + k)) * (len * k / n);
                float w = wide * (1f - 0.7f * k / n);
                Line(was, q, w, IlInk.WithAlpha(0.8f * Mathf.Min(1f, cool * 2f)));
                Line(was, q, w * 0.42f, IlEmber.WithAlpha(0.95f * cool));
                was = q;
            }
        }

        void IlChunk(V2 at, float z, float size, int seed)
        {
            if (z < 0f)
                return;
            EfUp(z + 3f);
            EfRock(at, size, seed, new Rgba(0.09f, 0.1f, 0.14f), new Rgba(0.27f, 0.29f, 0.36f), new Rgba(0.56f, 0.6f, 0.7f), IlEmber.WithAlpha(0.6f), 1f);
        }

        // --- The head ----------------------------------------------------------------------------------------------------------

        /// A head (or the half of it out to `Y`) where it is: x ahead, y out, z up, in `S` px. `Al`: how solid it is.
        struct IlHead
        {
            public Vector3 O, F, Y, U;
            public float S, Cj, Sj, Al;

            public Vector3 P(float x, float y, float z) => O + (F * x + Y * y + U * z) * S;

            /// A point of the lower jaw, swung open.
            public Vector3 J(float x, float y, float z)
            {
                float dx = x - 0.02f, dz = z + 0.2f;
                return P(0.02f + dx * Cj + dz * Sj, y, -0.2f - dx * Sj + dz * Cj);
            }
        }

        void IlSkin(Vector3 a, Vector3 b, Vector3 c, Rgba k, Vector3 mid) => IlFace(a, b, c, k, k, k, mid, 0.33f);

        /// A tooth from `foot` to `top`.
        void IlFang(IlHead h, Vector3 foot, Vector3 top, float w)
        {
            Rgba bone = new Rgba(1f, 0.96f, 0.86f, h.Al);
            Vector3 ax = top - foot, x = Vector3.Cross(ax, h.F).normalized * (w * h.S), y = Vector3.Cross(ax, x).normalized * (w * h.S), m = foot + ax * 0.3f;
            for (int i = 0; i < 4; i++)
            {
                float g0 = i * MathX.Tau / 4f, g1 = g0 + MathX.Tau / 4f;
                IlFace(foot + x * Mathf.Cos(g0) + y * Mathf.Sin(g0), foot + x * Mathf.Cos(g1) + y * Mathf.Sin(g1), top, bone, bone, Rgba.White.WithAlpha(h.Al), m, 0.6f);
            }
        }

        /// One face of it, lit; put by for sorting. `both`: seen from behind too.
        void IlFace(Vector3 a, Vector3 b, Vector3 c, Rgba ca, Rgba cb, Rgba cc, Vector3 mid, float shine, bool both = false)
        {
            Vector3 n = Vector3.Cross(b - a, c - a);
            if (n.magnitude < 1e-4f)
                return;
            n = n.normalized;
            if (Vector3.Dot(n, a - mid) < 0f)
                n = -n;
            if (Vector3.Dot(n, a - pvCam) > 0f)
            {
                if (!both)
                    return;
                n = -n;
            }
            ilTris.Add(new IlTri { A = a, B = b, C = c, Ca = EfInk(EfLit(ca, n, shine)), Cb = EfInk(EfLit(cb, n, shine)), Cc = EfInk(EfLit(cc, n, shine)), D = Vector3.Dot((a + b + c) * (1f / 3f) - pvCam, pvFwd) });
        }

        /// A lion's head of hot iron and embers at `o`: `s` px to its half, `jaw` (radians) open, its mane streaming back (`blow`: in its own roar).
        void IlLion(Vector3 o, float yaw, float pitch, float s, float jaw, float blow, float al, bool glow)
        {
            V2 c = new V2(o.x, o.y);
            float t = game.AnimT;
            int shake = (int)(t * 60f);
            o += new Vector3(EfNoise(shake), EfNoise(shake + 9), EfNoise(shake + 21)) * (1.5f * blow);
            Vector3 F = new Vector3(Mathf.Cos(yaw) * Mathf.Cos(pitch), Mathf.Sin(yaw) * Mathf.Cos(pitch), Mathf.Sin(pitch)), Y = new Vector3(-Mathf.Sin(yaw), Mathf.Cos(yaw), 0f);
            var h = new IlHead { O = o, F = F, Y = Y, U = Vector3.Cross(F, Y), S = s, Cj = Mathf.Cos(jaw), Sj = Mathf.Sin(jaw), Al = al };
            if (glow)
            {
                EfBegin(c, o.z);
                EfPuff(c, o.z, s * 1.9f, IlRed.WithAlpha(0.26f * al));
                Vector3 th = h.P(0.8f, 0f, -0.25f);
                EfPuff(new V2(th.x, th.y), th.z, s * (0.3f + 0.22f * blow), IlEmber.WithAlpha((0.3f + 0.3f * blow) * al));
                for (int e = -1; e <= 1; e += 2)
                {
                    Vector3 q = h.P(0.5f, e * 0.48f, 0.47f);
                    EfPuff(new V2(q.x, q.y), q.z, s * 0.15f, IlGold.WithAlpha(0.6f * al));
                }
                EfEnd();
                return;
            }
            ilTris.Clear();
            IlMane(h, blow, t);
            for (int e = -1; e <= 1; e += 2)
            {
                h.Y = Y * e;
                IlHalf(h, blow);
            }
            h.Y = Y;
            ilTris.Sort(IlFarFirst);
            EfBegin(c, o.z);
            EfSolidAt(c);
            foreach (var q in ilTris)
                EfTriCam(EfCam(q.A), EfCam(q.B), EfCam(q.C), q.Ca, q.Cb, q.Cc);
            EfSolidDone();
            for (int i = 0; i < 34; i++)  // embers off the mane
            {
                float u = Mathf.Repeat(0.5f + 0.5f * EfNoise(i * 3) + t * (1.1f + 1.3f * blow), 1f), g = EfNoise(i * 11) * MathX.Pi;
                Vector3 q = h.P(-0.5f - (1.1f + 1.3f * blow) * u, Mathf.Cos(g) * (0.9f + 0.5f * u), 0.2f + Mathf.Sin(g) * (0.9f + 0.4f * u) + 0.35f * u);
                EfBall(new V2(q.x, q.y), q.z, 2.6f * (1f - u) * s / 50f, IlGold.Mix(IlRed, u).WithAlpha(al * (1f - u)), 6);
            }
            EfEnd();
        }

        static readonly System.Comparison<IlTri> IlFarFirst = (a, b) => b.D.CompareTo(a.D);
        static readonly Rgba[] IlRoots = { new Rgba(0.86f, 0.42f, 0.14f), new Rgba(0.8f, 0.3f, 0.09f), new Rgba(0.6f, 0.17f, 0.06f), new Rgba(0.42f, 0.06f, 0.03f) },
            IlTips = { new Rgba(1f, 0.76f, 0.3f), new Rgba(1f, 0.47f, 0.13f), new Rgba(0.95f, 0.2f, 0.07f), new Rgba(0.75f, 0.12f, 0.05f) };

        /// The mane: four rows of tufts, the back ones longest and darkest.
        void IlMane(IlHead h, float blow, float t)
        {
            Vector3 F = h.F, Y = h.Y, U = h.U;
            float s = h.S, al = h.Al;
            for (int row = 0; row < 4; row++)
            {
                int n = 15 + row;
                float x0 = 0.22f - 0.3f * row, r0 = 0.66f + 0.1f * row, len = 0.62f + 0.2f * row, half = (0.19f + 0.03f * row) * s, back = 0.45f + 0.16f * row + 0.55f * blow;
                Rgba root = IlRoots[row].WithAlpha(al), tip = IlTips[row].WithAlpha(al), mix = root.Mix(tip, 0.45f);
                for (int i = 0; i < n; i++)
                {
                    float g = (i + 0.5f * (row % 2)) * MathX.Tau / n, cy = Mathf.Cos(g), cz = Mathf.Sin(g), wave = 0.13f * Mathf.Sin(t * (9f + 15f * blow) + i * 1.9f + row * 1.3f);
                    float l = len * (0.9f + 0.22f * EfNoise(i * 7 + row * 31)) * (1f + 0.14f * blow) * s;
                    Vector3 foot = h.P(x0, cy * r0, 0.16f + cz * r0 * 0.94f), dir = (F * -back + Y * (cy + wave * cz) + U * (cz - wave * cy + 0.12f)).normalized, across = (Y * -cz + U * cy) * half;
                    Vector3 top = foot + dir * l - F * (0.1f * s * blow), mid = foot + dir * (l * 0.45f), ridge = mid + F * (0.13f * s), inside = foot - dir * s, near = across * 0.7f;
                    IlFace(foot - near, mid - across, ridge, root, root, mix, inside, 0.2f, true);
                    IlFace(foot + near, mid + across, ridge, root, root, mix, inside, 0.2f, true);
                    IlFace(foot - near, foot + near, ridge, root, root, root, inside, 0.1f, true);
                    IlFace(mid - across, top, ridge, root, tip, mix, inside, 0.25f, true);
                    IlFace(mid + across, top, ridge, root, tip, mix, inside, 0.25f, true);
                }
            }
        }

        /// One half of the face (h.Y: out to its side), in head halves.
        void IlHalf(IlHead h, float blow)
        {
            float s = h.S, al = h.Al;
            Vector3 mid = h.P(0.15f, 0f, 0.15f), jm = h.J(0.5f, 0f, -0.38f), under = h.J(0.5f, 0f, -0.6f);
            Rgba hide = new Rgba(0.86f, 0.42f, 0.14f, al), lite = new Rgba(1f, 0.68f, 0.3f, al), dark = new Rgba(0.5f, 0.16f, 0.06f, al), ink = new Rgba(0.13f, 0.03f, 0.03f, al), eye = new Rgba(1f, 0.97f, 0.66f, al);
            Rgba hot = IlEmber.Mix(IlPale, 0.55f * blow).WithAlpha(al), red = IlRed.WithAlpha(al), deep = IlDeep.WithAlpha(al);

            // crown, brow, nose, cheeks
            Vector3 C0 = h.P(-0.6f, 0f, 0.98f), B0 = h.P(0.26f, 0f, 0.84f), N0 = h.P(0.9f, 0f, 0.5f), N1 = h.P(1.24f, 0f, 0.4f), N2 = h.P(1.27f, 0f, 0.16f), L0 = h.P(1.18f, 0f, -0.06f), C1 = h.P(-0.6f, 0.62f, 0.8f), T1 = h.P(0.04f, 0.7f, 0.62f);
            Vector3 B1 = h.P(0.42f, 0.4f, 0.8f), K1 = h.P(0.1f, 0.82f, 0.08f), E0 = h.P(0.58f, 0.25f, 0.56f), E1 = h.P(0.34f, 0.62f, 0.48f), E2 = h.P(0.55f, 0.47f, 0.36f), M1 = h.P(0.9f, 0.25f, 0.43f), M2 = h.P(1.02f, 0.45f, 0.1f), L2 = h.P(0.3f, 0.6f, -0.2f);
            Vector3 L1 = h.P(1.04f, 0.37f, -0.13f), N3 = h.P(1.2f, 0.19f, 0.36f), J1 = h.P(-0.6f, 0.78f, 0f), H0 = h.P(-0.25f, 0f, -0.02f);
            IlSkin(C0, C1, B1, hide, mid); IlSkin(C0, B1, B0, lite, mid); IlSkin(C1, T1, B1, hide, mid); IlSkin(B0, B1, E0, lite, mid);
            IlSkin(B0, E0, M1, lite, mid); IlSkin(B0, M1, N0, hide, mid); IlSkin(N0, M1, N3, lite, mid); IlSkin(N0, N3, N1, hide, mid);
            IlSkin(B1, T1, E1, lite, mid); IlSkin(B1, E1, E0, dark, mid); IlSkin(E0, E2, M1, hide, mid); IlSkin(E2, M2, M1, lite, mid);
            IlSkin(E1, K1, E2, hide, mid); IlSkin(E2, K1, M2, hide, mid); IlSkin(T1, K1, E1, hide, mid); IlSkin(C1, J1, T1, dark, mid);
            IlSkin(T1, J1, K1, dark, mid);
            IlSkin(K1, L2, M2, hide, mid); IlSkin(M2, L2, L1, dark, mid); IlSkin(M1, M2, N3, lite, mid); IlSkin(N3, M2, L1, lite, mid);
            IlSkin(N3, L1, L0, hide, mid); IlSkin(J1, L2, K1, dark, mid);
            IlFace(N1, N3, N2, ink, ink, ink, mid, 0.5f);
            IlFace(N3, L0, N2, ink, ink, ink, mid, 0.3f);
            // the eye, burning in its socket
            Vector3 en = Vector3.Cross(E1 - E0, E2 - E0).normalized;
            if (Vector3.Dot(en, E0 - mid) < 0f)
                en = -en;
            Vector3 off = en * (0.02f * s), g = (E0 + E1 + E2) * (1f / 3f) + off;
            IlFace(E0, E1, E2, ink, ink, ink, mid, 0f);
            int was = ilTris.Count;
            IlFace(Vector3.Lerp(g, E0 + off, 0.8f), Vector3.Lerp(g, E1 + off, 0.8f), Vector3.Lerp(g, E2 + off, 0.62f), eye, eye, eye, mid, 0f);
            if (ilTris.Count > was)
            {
                var q = ilTris[was];
                q.Ca = q.Cb = q.Cc = EfInk(eye);  // (unlit: it shines)
                q.D -= 2f;
                ilTris[was] = q;
            }
            // the throat, lit from inside; the lower jaw, the tongue
            IlFace(L0, L1, H0, red, red, hot, mid, 0f, true);
            IlFace(L1, L2, H0, red, deep, hot, mid, 0f, true);
            Vector3 JH = h.J(0f, 0.6f, -0.2f), JC = h.J(0.95f, 0.3f, -0.2f), JT = h.J(1.08f, 0f, -0.18f), CH = h.J(0.98f, 0f, -0.52f), JB = h.J(0.1f, 0.48f, -0.58f), CS = h.J(0.9f, 0.24f, -0.48f), B2 = h.J(0.1f, 0f, -0.64f), H1 = h.J(0f, 0f, -0.3f);
            IlSkin(JH, JB, CS, dark, jm); IlSkin(JH, CS, JC, hide, jm); IlSkin(JC, CS, CH, lite, jm); IlSkin(JC, CH, JT, lite, jm);
            IlSkin(JB, CS, CH, dark, jm); IlSkin(JB, CH, B2, dark, jm);
            IlFace(JT, JC, H1, red, deep, hot, under, 0f, true);
            IlFace(JC, JH, H1, deep, deep, hot, under, 0f, true);
            IlFace(H1, h.J(0.5f, 0.26f, -0.22f), h.J(0.9f, 0f, -0.2f), hot, red, IlEmber.WithAlpha(al), under, 0.2f, true);
            IlFace(JH, L2, H1, deep, deep, hot, mid, 0f, true);
            IlFace(L2, H0, H1, deep, hot, hot, mid, 0f, true);
            // the teeth
            IlFang(h, h.P(1.02f, 0.3f, -0.08f), h.P(1.06f, 0.29f, -0.56f), 0.085f);
            IlFang(h, h.P(1.13f, 0.1f, -0.06f), h.P(1.15f, 0.1f, -0.22f), 0.05f);
            IlFang(h, h.J(0.96f, 0.22f, -0.2f), h.J(0.98f, 0.22f, 0.2f), 0.075f);
            IlFang(h, h.J(1.03f, 0.08f, -0.18f), h.J(1.05f, 0.08f, -0.05f), 0.045f);
            for (int i = 0; i < 3; i++)
            {
                IlFang(h, h.P(0.82f - 0.19f * i, 0.42f + 0.05f * i, -0.13f), h.P(0.82f - 0.19f * i, 0.4f + 0.05f * i, -0.34f), 0.06f);
                IlFang(h, h.J(0.74f - 0.19f * i, 0.36f + 0.06f * i, -0.2f), h.J(0.74f - 0.19f * i, 0.35f + 0.06f * i, -0.03f), 0.055f);
            }
            // the ear
            Vector3 e0 = h.P(-0.34f, 0.44f, 0.9f), e1 = h.P(-0.3f, 0.78f, 0.7f), e2 = h.P(-0.5f - 0.18f * blow, 0.82f, 1.24f), e3 = h.P(-0.55f, 0.62f, 0.8f);
            IlFace(e0, e1, e2, dark, dark, hide, mid, 0.1f, true);
            IlFace(e0, e3, e2, hide, hide, lite, mid, 0.3f, true);
            IlFace(e1, e3, e2, hide, hide, lite, mid, 0.3f, true);
        }

        /// WorldEffects: the roar's cone, flat (and with Visual effects off).
        void IlFlat(Effect fx)
        {
            if (Ef3D && fxOn || fx.Radius <= 0f)
                return;
            float half = Game.RoarHalf, aim = fx.Pos2.Y;
            Player p;
            V2 c = game.Players.TryGetValue((int)fx.Pos2.X, out p) ? p.Disp : fx.Pos;
            for (int k = 0; k < Game.RoarWaves.Length; k++)
            {
                float r = (fx.T - Game.RoarWaves[k]) * Game.RoarSpeed, f = 1f - r / fx.Radius;
                if (r > 0f && f > 0f)
                    Arc(c, r, 8f * f + 2f, (k == 0 ? IlPale : IlEmber).WithAlpha(0.9f * f), 24, aim - half, 2f * half);
            }
        }
    }
}
