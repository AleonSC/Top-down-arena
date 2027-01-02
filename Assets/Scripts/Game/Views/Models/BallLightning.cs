using System.Collections.Generic;
using UnityEngine;

namespace Arena
{
    /// Living Bolt in the 3D view: you are ball lightning (rules: Core/LivingBolt.cs; what was picked: Docs/LivingBoltRework.md).
    ///   - ZpTick, once a frame: where each ball is and has just been (ZpSeen: its hops come from FxKind.LivingBolt, its size from Player.BoltHits), and how your
    ///     own strikes feel.
    ///   - ZpDraw (KtTrails, both passes): the static running in and the sky's answer; the ball (ZpOrb) and the band it leaves; each strike; the rise, with its
    ///     streams running in and an arc to everyone held; the slam, the small balls it breaks into (Game.BoltSmallAt) and what still crackles on you after.
    ///   - ZpFloor, under everyone: their light, the burns, the slam's ring drawing shut, the time left round the ball in gold.
    /// Your body isn't there while you're the ball (BoltHides). The casting and the landing are SpellClips.cs's. Without effects: LivingBoltLook.cs's plain circles.
    public partial class ArenaApp
    {
        static readonly Rgba ZpWhite = new Rgba(0.95f, 0.99f, 1f), ZpCyan = new Rgba(0.38f, 0.82f, 1f), ZpBlue = new Rgba(0.16f, 0.4f, 1f), ZpViolet = new Rgba(0.62f, 0.38f, 1f),
            ZpDust = new Rgba(0.5f, 0.52f, 0.62f), ZpInk = new Rgba(0.02f, 0.02f, 0.05f);
        const float ZpMemory = 0.11f, ZpSmallest = 13f, ZpGrows = 20f, ZpRiseTo = 100f, ZpFalls = 0.1f, ZpCamEase = 3.5f, ZpCamFar = 150f;  // the band it leaves (s); its size; the rise, and its last moment down; the camera

        struct ZpSpot { public float T; public Vector3 At; }

        /// One player's ball as this screen sees it.
        sealed class ZpSeen
        {
            public float On = -99f, Size;                     // since when it's the ball
            public bool Rises;
            public V2 From;                                   // where the sky hit
            public Vector3 At;
            public V2 Cam;                                    // what your camera follows
            public readonly List<ZpSpot> Was = new List<ZpSpot>();
        }
        readonly Dictionary<int, ZpSeen> zpSeen = new Dictionary<int, ZpSeen>();
        readonly HashSet<Effect> zpFelt = new HashSet<Effect>();
        bool zpG;  // the pass that shines

        // --- small helpers ---
        static float ZpL(float t, float a, float b) => Mathf.Clamp01((t - a) / (b - a));
        static float ZpS(float t, float a, float b) { float u = ZpL(t, a, b); return u * u * (3f - 2f * u); }
        static float ZpOut(float t, float a, float b) { float u = 1f - ZpL(t, a, b); return 1f - u * u * u; }
        static float ZpH(int i) => 0.5f + 0.5f * EfNoise(i * 7 + 3);
        static V2 ZpXY(Vector3 v) => new V2(v.x, v.y);
        static Vector3 Zp3(V2 p, float z) => new Vector3(p.X, p.Y, Mathf.Max(0.5f, z));
        /// A seed that changes `rate` times a second.
        uint ZpSeed(int k, float rate = 26f) => unchecked((uint)(k * 7919 + Mathf.FloorToInt(KtClock * rate) * 104729 + 17));

        // --- What goes on --------------------------------------------------------------------------------------------------------

        /// Its newest hop; null: none still running.
        Effect ZpHop(Player p)
        {
            Effect best = null;
            foreach (var fx in FxOf(FxKind.LivingBolt))
                if ((int)fx.Radius == p.Id && (best == null || fx.T < best.T))
                    best = fx;
            return best;
        }

        /// Once a frame, before the bodies.
        void ZpTick()
        {
            float now = KtClock;
            foreach (var p in game.Players.Values)
            {
                if (!Game.BoltCharged(p))
                {
                    if (zpSeen.TryGetValue(p.Id, out var gone))
                        gone.Was.Clear();
                    continue;
                }
                if (!zpSeen.TryGetValue(p.Id, out var s))
                    zpSeen[p.Id] = s = new ZpSeen();
                float age = p.BoltAge - Game.BoltChannel;
                if (now - age - s.On > 0.3f)  // (a new cast)
                {
                    s.On = now - age;
                    s.From = s.Cam = p.Disp;
                    s.Size = 0f;
                    if (p.Id == game.MyId && age < 0.2f)
                        OrbBlow(0.03f, 6f);  // ClipFeel.cs
                }
                float want = ZpSmallest + ZpGrows * Game.BoltGrowth(p);
                float end = Game.BoltEnding(p) ? Game.BoltRise - p.BoltT : -1f;
                if (end >= 0f && !s.Rises)
                    game.Sounds.Add(Sfx.BoltCharge);
                s.Rises = end >= 0f;
                if (end >= 0f)
                    want += 9f * ZpS(end, 0f, 0.45f);
                s.Size = Mathf.Lerp(s.Size, want, 1f - Mathf.Exp(-18f * Time.deltaTime));
                float z = s.Size + 10f + 3f * Mathf.Sin(now * 9f);
                V2 at = p.Disp;
                var hop = ZpHop(p);
                if (hop != null && end < 0f && hop.T < (p.Id == game.MyId ? Game.BoltTravel : Game.BoltTravel + 0.08f))  // (a friend's place comes late: it waits where the hop went)
                {
                    float u = Game.BoltHeadAt(hop.T);
                    at = V2.Lerp(hop.Pos, hop.Pos2, u);
                    z += Mathf.Min(26f, hop.Pos.DistanceTo(hop.Pos2) * 0.16f) * Mathf.Sin(MathX.Pi * u);
                }
                if (end >= 0f)
                    z = Mathf.Lerp(Mathf.Lerp(z, ZpRiseTo, ZpS(end, 0f, 0.42f)), s.Size * 0.6f, Mathf.Pow(ZpL(end, Game.BoltRise - ZpFalls, Game.BoltRise), 2f));
                s.At = Zp3(at, z);
                s.Cam += (p.Disp - s.Cam) * (1f - Mathf.Exp(-ZpCamEase * Time.deltaTime));
                if (s.Cam.DistanceTo(p.Disp) > ZpCamFar)
                    s.Cam = p.Disp + (s.Cam - p.Disp).Normalized() * ZpCamFar;
                s.Was.RemoveAll(w => now - w.T > ZpMemory || w.T > now);
                s.Was.Add(new ZpSpot { T = now, At = s.At });
            }
            ZpFeels();
        }

        /// What the camera follows: you, eased, so ricocheting between two of them doesn't shake the screen.
        V2 ZpCamAt(Player me) => zpSeen.TryGetValue(me.Id, out var s) && KtClock - s.On < me.BoltAge + 1f ? s.Cam : me.Disp;

        void ZpFeels()
        {
            if (zpFelt.Count > 24)
                zpFelt.RemoveWhere(fx => !game.Effects.Contains(fx));
            foreach (var fx in FxOf(FxKind.LivingBolt))
                if (fx.T >= Game.BoltTravel && fx.T < 0.3f && zpFelt.Add(fx) && (int)fx.Radius == game.MyId && ZpStruck(fx))
                    OrbBlow(0f, 2.2f + 2.2f * (game.Me != null ? Game.BoltGrowth(game.Me) : 0f));
            foreach (var fx in FxOf(FxKind.LivingBoltSlam))
                if (fx.T < 0.3f && zpFelt.Add(fx))
                {
                    if ((int)fx.Pos2.X == game.MyId)
                        OrbBlow(0.09f, 14f);
                    if (In3D)
                        blasts.Add(new BlastSeen { At = fx.Pos, R = fx.Radius, T = juiceClock });  // BodyBlows.cs
                }
        }

        /// Somebody stands where that hop went.
        bool ZpStruck(Effect fx)
        {
            foreach (var e in game.Enemies.Values)
                if (!game.IsSpawning(e) && e.Disp.CloserThan(fx.Pos2, e.Radius + Game.BoltWidth))
                    return true;
            return false;
        }

        // --- Pieces ---------------------------------------------------------------------------------------------------------------

        readonly Vector3[][] zpPath = { new Vector3[80], new Vector3[80] };

        /// A bolt: a white core in blue light, forked.
        void ZpBolt(Vector3 a, Vector3 b, float w, float al, uint seed, float disp = -1f, int forks = 1, float bow = 0f, float thin = 0.75f, bool violet = false, int deep = 0)
        {
            float len = (b - a).magnitude;
            if (al <= 0.02f || len < 2f)
                return;
            if (disp < 0f)
                disp = Mathf.Min(26f, len * 0.13f);
            var p = zpPath[deep];
            int n = Mathf.Min(p.Length, Shk3Path(a, b, disp, bow, seed, len > 90f ? 4 : len > 24f ? 3 : 2));
            System.Array.Copy(shk3, p, n);
            Rgba c = violet ? ZpViolet : ZpCyan, wide = (violet ? ZpViolet : ZpBlue).WithAlpha(0.42f * al), white = ZpWhite.WithAlpha(al);
            for (int i = 0; i < n - 1; i++)
            {
                float u = w * Mathf.Lerp(1f, thin, i / (n - 1f)), v = w * Mathf.Lerp(1f, thin, (i + 1f) / (n - 1f));
                if (zpG)
                {
                    RailGlow(p[i], p[i + 1], u * 5f, wide);
                    if (w > 7f)
                        RailGlow(p[i], p[i + 1], u * 2.4f, c.WithAlpha(0.6f * al));
                    else
                        EfStick(p[i], p[i + 1], u * 2.2f, v * 2.2f, c.WithAlpha(0.5f * al), c.WithAlpha(0.5f * al));
                    continue;
                }
                Vector3 lap = w > 2.5f ? (p[i + 1] - p[i]).normalized * (u * 0.55f) : Vector3.zero;  // (its pieces overlap, so no joint shows)
                if (w <= 7f)
                    EfStick(p[i] - lap, p[i + 1] + lap, u * 2f, v * 2f, c.WithAlpha(0.6f * al), c.WithAlpha(0.6f * al));
                EfStick(p[i] - lap, p[i + 1] + lap, u, v, white, white);
                if (w > 7f && w < 20f)
                    EfBall(ZpXY(p[i + 1]), p[i + 1].z, v * 0.5f, white, 12);  // (a fat one's corners)
            }
            if (deep > 0)
                return;
            Vector3 way = (b - a) / len;
            for (int k = 0; k < forks; k++)
            {
                Vector3 q = p[1 + (int)(Rand01(ref seed) * (n - 2))], off = new Vector3(Rand01(ref seed) * 2f - 1f, Rand01(ref seed) * 2f - 1f, Rand01(ref seed) * 1.6f - 0.9f);
                float far = Mathf.Min(70f, len * 0.4f) * (0.4f + 0.6f * Rand01(ref seed));
                ZpBolt(q, q + (way * 0.7f + off).normalized * far, w * 0.5f, al * 0.9f, unchecked(seed * 31u + 7u), -1f, 0, 0f, 0.1f, violet, 1);
            }
        }

        void ZpLight(Vector3 p, float r, Rgba c, float a)
        {
            if (zpG)
                EfPuff(ZpXY(p), p.z, r, c.WithAlpha(Mathf.Clamp01(a)));
        }

        /// A ball that shines by itself: no shadow side, brightest in its middle.
        void ZpDisc(Vector3 p, float r, Rgba mid, Rgba body, Rgba rim)
        {
            const int N = 20;
            EfSolidAt(ZpXY(p));
            Vector3 at = EfCam(p);
            Color a = EfInk(mid), b = EfInk(body), c = EfInk(rim);
            for (int i = 0; i < N; i++)
            {
                V2 u = V2.FromAngle(i * MathX.Tau / N), v = V2.FromAngle((i + 1) * MathX.Tau / N);
                Vector3 u3 = new Vector3(u.X, u.Y, 0f) * r, v3 = new Vector3(v.X, v.Y, 0f) * r;
                EfTriCam(at, at + u3 * 0.45f, at + v3 * 0.45f, a, a, a);
                EfQuadCam(at + u3 * 0.45f, at + u3 * 0.8f, at + v3 * 0.8f, at + v3 * 0.45f, a, b, b, a);
                EfQuadCam(at + u3 * 0.8f, at + u3, at + v3, at + v3 * 0.8f, b, c, c, b);
            }
            EfSolidDone();
        }

        /// A shaft of light: soft sides, and a round foot that fades into the floor.
        void ZpShaft(V2 at, float w, float h, Rgba col, float top)
        {
            const int N = 12;
            if (col.A <= 0.01f)
                return;
            EfSolidAt(at);
            Color none = EfInk(col.WithAlpha(0f));
            Vector3 up = EfCam(Zp3(at, h)) - EfCam(Zp3(at, 0f));
            for (int i = 0; i < N; i++)
            {
                float a = -1f + 2f * i / N, b = -1f + 2f * (i + 1) / N, sa = Mathf.Sqrt(1f - a * a), sb = Mathf.Sqrt(Mathf.Max(0f, 1f - b * b));
                Color ca = EfInk(col.WithAlpha(col.A * sa * sa * sa)), cb = EfInk(col.WithAlpha(col.A * sb * sb * sb)), ta = EfInk(col.WithAlpha(col.A * top * sa)), tb = EfInk(col.WithAlpha(col.A * top * sb));
                Vector3 la = EfCam(Zp3(at + new V2(a * w * 0.5f, 0f), 1f)), lb = EfCam(Zp3(at + new V2(b * w * 0.5f, 0f), 1f));
                Vector3 fa = EfCam(Zp3(at + new V2(a * w * 0.5f, sa * w * 0.5f), 1f)), fb = EfCam(Zp3(at + new V2(b * w * 0.5f, sb * w * 0.5f), 1f));
                EfQuadCam(la, la + up, lb + up, lb, ca, ta, tb, cb);
                EfQuadCam(la, fa, fb, lb, ca, none, none, cb);
            }
            EfSolidDone();
        }

        /// A hoop round `p`, tipped by `tip` (0 level), turned by `turn`.
        void ZpHoop(Vector3 p, float r, float turn, float tip, float w, Rgba col, int segs)
        {
            V2 u = V2.FromAngle(turn), v = u.Orthogonal();
            float ct = Mathf.Cos(tip), st = Mathf.Sin(tip);
            Vector3 was = default(Vector3);
            for (int i = 0; i <= segs; i++)
            {
                float a = MathX.Tau * i / segs;
                V2 f = u * (Mathf.Cos(a) * r) + v * (Mathf.Sin(a) * r * ct);
                Vector3 at = p + new Vector3(f.X, f.Y, Mathf.Sin(a) * r * st);
                at.z = Mathf.Max(0.6f, at.z);
                if (i > 0)
                    EfStick(was, at, w, w, col, col);
                was = at;
            }
        }

        /// It strikes or lands: a flash, the wave, arcs run out over the floor, sparks and grit thrown.
        void ZpBurst(V2 at, float R, float age, int seed, float life, int arcs = 11, int sparks = 26)
        {
            if (age < 0f || age > life * 1.7f)
                return;
            float k = ZpL(age, 0f, life), f = 1f - k, e = ZpOut(age, 0f, life * 0.8f);
            Vector3 c = Zp3(at, 14f);
            EfBegin(at, 6f);
            if (zpG)
            {
                ZpLight(c, R * (0.5f + 0.4f * e), ZpBlue, 0.55f * f * f);
                ZpLight(c, R * 0.34f, ZpCyan, 0.7f * (1f - ZpL(age, 0f, 0.2f)));
                EfWave(at, R * e, 26f * f + 2f, ZpCyan.WithAlpha(0.5f * f), 44);
            }
            else
            {
                EfWave(at, R * 1.02f * e, 30f * f + 2f, ZpBlue.WithAlpha(0.7f * f), 48);
                EfWave(at, R * 0.98f * e, 13f * f + 1f, ZpWhite.WithAlpha(0.95f * f), 48);
                EfHoop(at, 4f + 20f * e, R * (0.3f + 0.45f * e), 4f * f, ZpCyan.WithAlpha(0.8f * f), 40);
                if (age < 0.08f)
                    EfBall(at, 16f, R * 0.3f * (1f - age / 0.1f), ZpWhite, 20);
            }
            if (k < 1f)
                for (int i = 0; i < arcs; i++)
                {
                    V2 d = V2.FromAngle(i * MathX.Tau / arcs + 0.5f * EfNoise(seed + i));
                    float r0 = R * 0.1f + R * 0.75f * ZpOut(age, 0.02f, life), r1 = r0 + R * 0.5f * f * (0.7f + 0.6f * ZpH(seed + i));
                    ZpBolt(Zp3(at + d * r0, 5f + 16f * f * ZpH(seed + i + 4)), Zp3(at + d * r1, 2f), (1.4f + R / 60f) * f, f, ZpSeed(seed + i), -1f, 1, 8f * f);
                }
            if (!zpG)
            {
                for (int i = 0; i < sparks; i++)
                {
                    V2 d = V2.FromAngle(i * 2.4f + seed);
                    float v = R * (1f + 2.6f * ZpH(seed + i + 11)), up = 110f + 230f * ZpH(seed + i + 23);
                    if (6f + up * age - 420f * age * age < 0f)
                        continue;
                    EfStick(ZpThrown(at, d, R, v, up, age), ZpThrown(at, d, R, v, up, Mathf.Max(0f, age - 0.045f)), 2.6f + R / 50f, 0.3f, i % 4 == 0 ? ZpViolet.Mix(ZpWhite, 0.3f) : ZpWhite, ZpCyan.WithAlpha(0.2f));
                }
                float s = Mathf.Clamp01(age / (life * 1.6f));
                for (int i = 0; i < arcs; i++)
                    EfPuff(at + V2.FromAngle(i * MathX.Tau / arcs + seed) * (R * (0.35f + 0.65f * ZpOut(s, 0f, 1f))), 6f + 20f * s, (9f + 15f * s) * R / 90f, ZpDust.WithAlpha(0.3f * (1f - s)));
            }
            EfEnd();
        }

        static Vector3 ZpThrown(V2 at, V2 d, float R, float v, float up, float t) => Zp3(at + d * (R * 0.15f + v * t * (1f - 0.4f * t)), 6f + up * t - 420f * t * t);

        /// Somebody struck: a white heart, a hoop, splinters of light.
        void ZpHit(Vector3 at, float size, float age, int seed)
        {
            const float Life = 0.26f;
            if (age < 0f || age > Life)
                return;
            float k = age / Life, f = 1f - k, e = ZpOut(k, 0f, 1f);
            EfBegin(ZpXY(at), at.z);
            ZpLight(at, size * 1.5f, ZpCyan, 0.8f * f * f);
            if (!zpG)
            {
                if (age < 0.07f)
                    EfBall(ZpXY(at), at.z, size * 0.42f * (1f - age / 0.08f), ZpWhite, 14);
                for (int i = 0; i < 9; i++)
                {
                    float a = i * MathX.Tau / 9f + seed;
                    var w = new Vector3(Mathf.Cos(a), -0.6f * Mathf.Sin(a), 0.8f * Mathf.Sin(a));  // (in the plane that faces the camera)
                    EfStick(at + w * (size * (0.2f + 0.7f * e)), at + w * (size * (0.5f + 0.9f * e) * (0.7f + 0.5f * ZpH(seed + i))), 3.2f * f, 0.3f, ZpWhite, ZpCyan.WithAlpha(0.3f));
                }
            }
            ZpHoop(at, size * (0.3f + 0.75f * e), seed, 1.2f, 3f * f, (zpG ? ZpBlue : ZpCyan).WithAlpha(f), 20);
            EfEnd();
        }

        /// The sky's own bolt, onto `at`.
        void ZpPillar(V2 at, float age, float life, float w, int seed, float top)
        {
            if (age < 0f || age > life)
                return;
            float f = 1f - ZpL(age, 0f, life), flick = 0.75f + 0.25f * EfNoise((int)(age * 60f) + seed);
            Vector3 foot = Zp3(at, 2f), sky = Zp3(at + new V2(10f * EfNoise(seed), -26f), top);
            EfBegin(at);
            if (zpG)
            {
                ZpShaft(at, w * 7f * f, top, ZpBlue.WithAlpha(0.42f * f), 0.9f);
                ZpShaft(at, w * 3f * f, top, ZpCyan.WithAlpha(0.4f * f), 1f);
                ZpLight(Zp3(at, 14f), w * 4f * f, ZpCyan, 0.6f * f);
            }
            ZpBolt(sky, foot, w * f * flick, 1f, ZpSeed(seed, 30f), 15f, 3, 0f, 1f);
            ZpBolt(sky, foot, w * 0.45f * f, f, ZpSeed(seed + 5, 30f), 34f, 3, 0f, 1f, true);
            ZpBolt(sky, foot, w * 0.36f * f, f, ZpSeed(seed + 9, 30f), 44f, 2, 0f, 1f);
            for (int i = 0; i < 3; i++)
                ZpHoop(Zp3(at, 12f + 46f * i + 130f * age), w * (1.6f + 0.5f * i) + 46f * ZpL(age, 0f, life), age * 9f + i, 0.2f, 2.6f * f, (zpG ? ZpBlue : ZpCyan).WithAlpha(0.9f * f), 20);
            EfEnd();
        }

        /// The ball: a white heart in blue light, hoops of lightning spinning round it, arcs off it, a few of them to the floor.
        void ZpOrb(Vector3 p, float r, float al, int seed, bool small = false)
        {
            if (r < 1f || al <= 0.02f)
                return;
            float t = KtClock;
            V2 at = ZpXY(p);
            EfBegin(at, p.z);
            if (zpG)
            {
                ZpLight(p, r * 3.1f, ZpBlue, 0.7f * al);
                ZpLight(p, r * 1.7f, ZpCyan, 0.6f * al);
            }
            else
            {
                ZpDisc(p, r * 1.05f, ZpCyan, ZpBlue.Mix(ZpViolet, 0.25f).WithAlpha(0.8f * al), ZpCyan.WithAlpha(0.95f * al));
                ZpDisc(p, r * (0.6f + 0.05f * Mathf.Sin(t * 50f)), ZpWhite, ZpWhite, ZpCyan.WithAlpha(0.6f * al));
            }
            for (int i = 0; i < (small ? 2 : 4); i++)
            {
                float a = t * (7f + 2f * i) + i * 1.57f, tip = a * 0.7f + i;
                Vector3 x = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f), y = new Vector3(-Mathf.Sin(a) * Mathf.Cos(tip), Mathf.Cos(a) * Mathf.Cos(tip), Mathf.Sin(tip));
                Shk3Hoop(p, x, y, r * (1.12f + 0.1f * i), r * 0.16f, 1.1f + r * 0.045f, i % 2 == 0 ? ZpBlue : ZpViolet, ZpWhite, ZpSeed(seed + i, 24f), al, small ? 12 : 18, 0.15f);
            }
            int n = small ? 3 : 5 + (int)(r / 8f);
            for (int i = 0; i < n; i++)
            {
                uint s = ZpSeed(seed + 20 + i, 18f);
                float an = Rand01(ref s) * MathX.Tau;
                Vector3 w = new Vector3(Mathf.Cos(an), Mathf.Sin(an), Rand01(ref s) * 1.6f - 0.8f).normalized;
                ZpBolt(p + w * r * 0.8f, p + w * (r * (1.7f + 0.9f * Rand01(ref s))), 0.9f + r * 0.03f, al, s, r * 0.3f, 1, 0f, 0.15f, i % 3 == 0);
                if (i < (small ? 1 : 3) && p.z < 120f)
                    ZpBolt(p - new Vector3(0f, 0f, r * 0.7f), Zp3(at + V2.FromAngle(an) * (r * (1f + Rand01(ref s))), 1f), 1f + r * 0.04f, al, unchecked(s * 3u), r * 0.3f, 1);
            }
            EfEnd();
        }

        /// The half second before: the floor's static runs in to you.
        void ZpCharge(V2 c, float t)
        {
            float k = ZpL(t, 0.02f, Game.BoltChannel);
            EfBegin(c);
            for (int i = 0; i < 9; i++)
            {
                float u = Mathf.Repeat(ZpH(i) + t * 2.6f, 1f);
                V2 d = V2.FromAngle(i * MathX.Tau / 9f + 0.5f * u);
                float r1 = (104f * (1f - u) + 16f) * (1.1f - 0.4f * k), r0 = r1 + 40f * (1f - u) + 8f;
                ZpBolt(Zp3(c + d * r0, 2f), Zp3(c + d * r1, 3f + 20f * u), 1.5f * k + 0.4f, k * Mathf.Sin(MathX.Pi * u), ZpSeed(i, 20f), 9f, 1, 5f, 1f, i % 3 == 0);
            }
            for (int i = 0; i < 3; i++)
                ZpHoop(Zp3(c, 8f + 17f * i + 4f * Mathf.Sin(t * 20f + i)), (54f - 9f * i) * (1f - k) + 21f, t * 12f + i, 0.25f, 1f + 2f * k, (zpG ? ZpBlue : ZpCyan).WithAlpha(0.9f * k), 26);
            ZpLight(Zp3(c, 26f), 20f + 34f * k, ZpBlue, 0.7f * k);
            ZpLight(Zp3(c, 24f), 12f + 10f * k, ZpCyan, 0.6f * k);
            if (!zpG)
                for (int i = 0; i < 16; i++)  // grit floating up
                {
                    float u = Mathf.Repeat(ZpH(i + 40) + t * 1.5f, 1f);
                    V2 p = c + V2.FromAngle(ZpH(i + 50) * MathX.Tau) * (20f + 44f * ZpH(i + 60));
                    EfStick(Zp3(p, 62f * u), Zp3(p, 62f * u + 5f), 1.6f * (1f - u), 0.4f, ZpWhite.WithAlpha(k), ZpCyan.WithAlpha(0.4f * k));
                }
            EfEnd();
        }

        // --- In the air (KtTrails; `glow`: the additive pass) ---------------------------------------------------------------------

        void ZpDraw(bool glow)
        {
            if (!fxOn || !In3D)
                return;
            zpG = glow;
            foreach (var p in game.Players.Values)
            {
                if (!Game.BoltOn(p) || p.VanishT > 0f)
                    continue;
                if (!Game.BoltCharged(p))
                {
                    ZpCharge(p.Disp, p.BoltAge);
                    continue;
                }
                if (!zpSeen.TryGetValue(p.Id, out var s))
                    continue;
                float age = KtClock - s.On;
                ZpPillar(s.From, age, 0.26f, 11f, 3 + p.Id, 420f);
                ZpBurst(s.From, 78f, age, 5 + p.Id, 0.4f);
                ZpBand(s);
                float flick = p.BoltT < 1.6f && !Game.BoltEnding(p) && Mathf.Sin(KtClock * 38f) > 0.2f ? 0.7f : 1f;  // (nearly out)
                ZpOrb(s.At, s.Size * (1f + 0.05f * Mathf.Sin(KtClock * 31f)), flick, 900 + p.Id * 40);
                if (Game.BoltEnding(p))
                    ZpHaul(p, s, Game.BoltRise - p.BoltT);
            }
            foreach (var fx in FxOf(FxKind.LivingBolt))
                ZpStrike(fx);
            foreach (var fx in FxOf(FxKind.LivingBoltSlam))
                ZpSlam(fx);
        }

        /// The band it leaves behind it, in one piece from where it was.
        void ZpBand(ZpSeen s)
        {
            for (int i = s.Was.Count - 1; i > 0; i--)
            {
                float k = 1f - (KtClock - s.Was[i].T) / ZpMemory, j = Mathf.Max(0f, 1f - (KtClock - s.Was[i - 1].T) / ZpMemory);
                Vector3 a = s.Was[i].At, b = s.Was[i - 1].At;
                if ((a - b).magnitude < 3f)
                    continue;
                EfBegin(ZpXY(a), a.z);
                if (zpG)
                    EfStick(a, b, s.Size * 2.2f * k, s.Size * 2.2f * j, ZpBlue.WithAlpha(0.5f * k), ZpBlue.WithAlpha(0.5f * j));
                else
                {
                    EfStick(a, b, s.Size * 1.5f * k, s.Size * 1.5f * j, ZpCyan.WithAlpha(0.6f * k), ZpCyan.WithAlpha(0.6f * j));
                    EfStick(a, b, s.Size * 0.7f * k, s.Size * 0.7f * j, ZpWhite.WithAlpha(0.8f * k), ZpWhite.WithAlpha(0.8f * j));
                }
                EfEnd();
            }
        }

        /// One hop: everyone it passes is struck as it does, and where it ends the floor crackles.
        void ZpStrike(Effect fx)
        {
            int seed = ((int)fx.Pos.X * 3 + (int)fx.Pos2.Y * 7) & 1023;
            float grown = game.Players.TryGetValue((int)fx.Radius, out var p) ? Game.BoltGrowth(p) : 0f;
            ZpBurst(fx.Pos2, 32f + 26f * grown, fx.T - Game.BoltTravel, seed, 0.24f, 7, 12);
            V2 way = fx.Pos2 - fx.Pos;
            float len = way.Length;
            if (len < 1f || fx.T > Game.BoltTravel + 0.3f)
                return;
            way /= len;
            foreach (var e in game.Enemies.Values)
            {
                float along = Mathf.Clamp((e.Disp - fx.Pos).Dot(way), 0f, len);
                if (along < len * 0.2f || game.IsSpawning(e) || e.Disp.FartherThan(fx.Pos + way * along, e.Radius + Game.BoltWidth))
                    continue;
                ZpHit(Zp3(e.Disp - way * (e.Radius * 0.4f), 22f + LiftOf(e)), 30f + 18f * grown, fx.T - Game.BoltTimeAt(along / len), e.Id * 5);
            }
        }

        /// Risen: light streams in to it, rings draw in over the floor, an arc holds everyone near.
        void ZpHaul(Player p, ZpSeen s, float t)
        {
            V2 c = ZpXY(s.At);
            float k = ZpL(t, 0f, 0.42f);
            EfBegin(c);
            int arcs = 0;
            foreach (var e in game.Enemies.Values)
                if (arcs < 10 && !game.IsSpawning(e) && e.Disp.CloserThan(c, Game.BoltSlamRadius + e.Radius))
                    ZpBolt(s.At, Zp3(e.Disp, 24f + LiftOf(e)), 1.6f + 2f * k, k, ZpSeed(940 + arcs++, 20f), 17f, 1, 10f);
            for (int i = 0; i < 26; i++)
            {
                float u = Mathf.Repeat(ZpH(i + 70) + KtClock * 2.1f, 1f), an = ZpH(i + 80) * MathX.Tau + 3f * u;
                EfStick(ZpStream(c, s.At.z, an, u), ZpStream(c, s.At.z, an, Mathf.Min(1f, u + 0.09f)), 0.5f, 3f, ZpCyan.WithAlpha(0f), ZpWhite.WithAlpha(k * (zpG ? 0.4f : 0.9f)));
            }
            for (int i = 0; i < 3; i++)
            {
                float u = Mathf.Repeat(KtClock * 2.4f + i / 3f, 1f);
                EfWave(c, Game.BoltSlamRadius * (1f - u) + 14f, 16f * u, (zpG ? ZpBlue : ZpCyan).WithAlpha(0.6f * k * Mathf.Sin(MathX.Pi * u)), 44);
            }
            for (int i = 0; i < 7; i++)  // little ones jumping up where it will land
            {
                uint r = ZpSeed(500 + i, 16f);
                V2 q = c + V2.FromAngle(Rand01(ref r) * MathX.Tau) * (Game.BoltSlamRadius * 0.85f * Mathf.Sqrt(Rand01(ref r)));
                ZpBolt(Zp3(q, 1f), Zp3(q + V2.FromAngle(Rand01(ref r) * MathX.Tau) * 12f, 12f + 34f * k * Rand01(ref r)), 1.3f, k, r, 5f, 0, 0f, 0.2f);
            }
            Shk3Hoop(Zp3(c, 3f), new Vector3(1f, 0f, 0f), new Vector3(0f, 1f, 0f), Game.BoltSlamRadius * (1.25f - 0.25f * ZpL(t, 0f, Game.BoltRise)), 5f, 1.8f, ZpBlue, ZpWhite, ZpSeed(44, 20f), 0.9f * k, 40);
            EfEnd();
        }

        static Vector3 ZpStream(V2 c, float z, float an, float u) => Zp3(c + V2.FromAngle(an + 0.8f * u) * (150f * (1f - u) + 10f), Mathf.Lerp(4f, z, u * u));

        /// The slam, and what it breaks into: small ones, skipping off over the floor.
        void ZpSlam(Effect fx)
        {
            V2 c = fx.Pos;
            float t = fx.T;
            ZpPillar(c, t, 0.36f, 20f, 980, 260f);
            ZpBurst(c, fx.Radius, t, 985, 0.6f);
            ZpBurst(c, fx.Radius * 0.6f, t - 0.12f, 991, 0.5f);
            int n = Mathf.RoundToInt(fx.Pos2.Y);
            if (t < Game.BoltSmallTime)
                for (int i = 0; i < n; i++)
                {
                    float size = 9f * (1f - ZpL(t, 0.6f, Game.BoltSmallTime)), z = 9f + 26f * Mathf.Abs(Mathf.Sin(t * 9f + i * 0.4f)) * (1f - t);
                    V2 at = Game.BoltSmallAt(c, i, n, t);
                    ZpOrb(Zp3(at, z), size, 1f, 1000 + i * 30, true);
                    EfBegin(at);
                    ZpBolt(Zp3(Game.BoltSmallAt(c, i, n, Mathf.Max(0f, t - 0.09f)), z), Zp3(at, z), size * 0.4f, 0.9f, ZpSeed(1300 + i), 6f, 1, 0f, 1.5f);
                    EfEnd();
                }
            if (game.Players.TryGetValue((int)fx.Pos2.X, out var p) && !p.Downed)
                ZpCrown(p.Disp, t);
            if (!zpG && t > 0.28f && t < 1.9f)
            {
                EfBegin(c);
                for (int i = 0; i < 9; i++)  // the burn smoking
                {
                    float u = Mathf.Repeat(ZpH(90 + i) + t * 0.9f, 1f);
                    EfPuff(c + V2.FromAngle(ZpH(99 + i) * MathX.Tau) * (12f + 34f * ZpH(109 + i)), 6f + 66f * u, 7f + 12f * u, ZpDust.WithAlpha(0.2f * Mathf.Sin(MathX.Pi * u) * ZpL(t, 0.28f, 0.5f) * (1f - ZpL(t, 1.4f, 1.9f))));
                }
                EfEnd();
            }
        }

        /// What still crackles on you, back in your body.
        void ZpCrown(V2 me, float t)
        {
            float a = ZpL(t, 0f, 0.05f) * (1f - ZpL(t, 0.5f, 0.95f));
            if (a <= 0f)
                return;
            EfBegin(me);
            for (int i = 0; i < 7; i++)
            {
                uint s = ZpSeed(i + 810, 20f);
                float an = Rand01(ref s) * MathX.Tau;
                ZpBolt(Zp3(me, 14f + 34f * Rand01(ref s)), Zp3(me + V2.FromAngle(an) * (26f + 30f * Rand01(ref s)), 60f * Rand01(ref s)), 1.5f * a, a, s, 8f, 1, 0f, 0.2f);
            }
            ZpLight(Zp3(me, 28f), 40f, ZpBlue, 0.6f * a);
            EfEnd();
        }

        // --- On the floor, under everyone -----------------------------------------------------------------------------------------

        void ZpFloor()
        {
            if (!fxOn || !In3D)
                return;
            foreach (var p in game.Players.Values)
            {
                if (!Game.BoltOn(p))
                    continue;
                if (!Game.BoltCharged(p))
                {
                    ZpLit(p.Disp, 130f, ZpBlue, 0.5f * ZpL(p.BoltAge, 0f, Game.BoltChannel));
                    continue;
                }
                if (!zpSeen.TryGetValue(p.Id, out var s))
                    continue;
                ZpBurn(s.From, 62f, KtClock - s.On, 7 + p.Id, 9);
                V2 at = ZpXY(s.At);
                ZpLit(at, 50f + 4.4f * s.Size, ZpCyan, 0.6f);
                IndRing(at, s.Size + 12f, 3f, Game.BoltGold.WithAlpha(0.18f), 2.5f, Game.BoltGold.WithAlpha(0.9f), BoltLeft(p), 40);
                if (!Game.BoltEnding(p))
                    continue;
                float k = 1f - p.BoltT / Game.BoltRise;
                Circle(at, Game.BoltSlamRadius, ZpBlue.WithAlpha(0.16f + 0.2f * k), 44);
                Circle(at, Game.BoltSlamRadius * k, ZpCyan.WithAlpha(0.22f), 44);
                Arc(at, Game.BoltSlamRadius, 3f, ZpCyan.WithAlpha(0.95f), 56);
            }
            foreach (var fx in FxOf(FxKind.LivingBolt))
                ZpBurn(fx.Pos2, 24f, (fx.T - Game.BoltTravel) * 3.4f, ((int)fx.Pos.X + (int)fx.Pos2.Y * 7) & 1023, 6);
            foreach (var fx in FxOf(FxKind.LivingBoltSlam))
            {
                ZpBurn(fx.Pos, fx.Radius * 0.93f, fx.T, 150, 12);
                ZpLit(fx.Pos, fx.Radius * 1.6f, ZpCyan, 0.5f * (1f - ZpL(fx.T, 0.04f, 0.5f)));
            }
        }

        void ZpLit(V2 at, float r, Rgba c, float a)
        {
            if (a > 0.01f)
                FanGradient(at, r, c.WithAlpha(Mathf.Min(0.8f, a)), c.WithAlpha(0f), 36);
        }

        /// Lightning's own mark on the floor: a fern of burns, white-hot and then cooling.
        void ZpBurn(V2 at, float R, float age, int seed, int arms)
        {
            float a = 1f - ZpL(age, 1.3f, 2.2f);
            if (age < 0f || a <= 0f)
                return;
            float grow = ZpOut(age, 0f, 0.13f), hot = 1f - ZpL(age, 0.1f, 0.75f);
            Circle(at, R * 0.5f * grow, ZpInk.WithAlpha(0.35f * a), 30);
            if (hot > 0f)
                FanGradient(at, R * 1.15f * grow, ZpCyan.WithAlpha(0.42f * hot), ZpBlue.WithAlpha(0f), 36);
            for (int i = 0; i < arms; i++)
                ZpFern(at, i * MathX.Tau / arms + 0.5f * EfNoise(seed + i), R * (0.72f + 0.28f * ZpH(seed + i)) * grow, 1.4f + R / 46f, R < 30f ? 2 : 3, seed * 13 + i * 101, hot, a);
        }

        void ZpFern(V2 p, float ang, float len, float w, int deep, int seed, float hot, float a)
        {
            const int N = 4;
            for (int i = 0; i < N; i++)
            {
                ang += 0.42f * EfNoise(seed + i * 3);
                V2 q = p + V2.FromAngle(ang) * (len / N);
                float k = 1f - 0.75f * i / N;
                Line(p, q, w * k * 1.7f, ZpInk.WithAlpha(0.62f * a));
                if (hot > 0.02f)
                {
                    Line(p, q, w * k * 1.25f, ZpBlue.Mix(ZpCyan, hot).WithAlpha(0.9f * hot));
                    Line(p, q, w * k * 0.6f, ZpWhite.WithAlpha(hot));
                }
                if (deep > 1 && i > 0)
                    ZpFern(q, ang + (i % 2 == 0 ? 0.75f : -0.75f), len * 0.42f * (1f - 0.18f * i), w * k * 0.6f, deep - 1, unchecked(seed * 7 + i * 17), hot, a);
                p = q;
            }
        }
    }
}
