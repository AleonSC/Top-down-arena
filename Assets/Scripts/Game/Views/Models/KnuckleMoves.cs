using System.Collections.Generic;
using UnityEngine;

namespace Arena
{
    /// Mockup, nothing in the game plays it yet (Docs/KnuckleMoves3D.md): new movesets for the Arc Knuckles in the 3D view, for the owner to pick from.
    /// A move is a few poses in time in the Katana's words (KtClip, KatanaMoves.cs) with two fists instead of a blade: h the right fist, l the left,
    /// b how much light each leaves behind it (right, left), g the coils' charge, e how far the right gauntlet has flown off its hand on its chain.
    /// Tools/Preview/ShotKnuckles.cs plays them (KnPlay) with what they hit; knuckles.sh films it.
    public partial class ArenaApp
    {
        internal enum KnLook { Hit, Wave, SkyBolt, Cone, Fault, Clap, Shock, Leap, Link }

        /// One effect of a move, drawn from its age.
        internal sealed class KnMark
        {
            public KnLook Look = KnLook.Hit;
            public Vector3 At = Vector3.zero, To = Vector3.zero;   // arena px, z up (To: where a link or a leap goes)
            public float T = 0f, Size = 1f, Dir = 0f;
            public bool Gold = false;
        }

        struct KnTrail { public Vector3 At; public float T, E; }

        /// The moves being shown: whose, their pose now, the effects so far.
        internal sealed class KnShow
        {
            public int Who = 0;
            public float T = 0f;  // its clock, s (the preview runs it)
            public readonly float[] Now = new float[24];
            public readonly List<KnMark> Marks = new List<KnMark>();
            public readonly Dictionary<int, Vector3> Turned = new Dictionary<int, Vector3>();  // enemies tipped over: the way (x, y), how far (rad)
        }
        internal KnShow knPlay;
        readonly KtBody knBody = new KtBody();
        readonly List<KnTrail>[] knTrails = { new List<KnTrail>(), new List<KnTrail>() };

        static readonly Rgba KnBlue = new Rgba(0.3f, 0.72f, 1f), KnHot = new Rgba(0.86f, 0.97f, 1f), KnSun = new Rgba(1f, 0.74f, 0.22f), KnSunHot = new Rgba(1f, 0.95f, 0.78f);

        bool KnOn(Player p) => knPlay != null && p != null && p.Id == knPlay.Who && In3D;

        KtBody KnOf()
        {
            System.Array.Copy(knPlay.Now, knBody.Now, KtN);
            knBody.Stepped = true; knBody.At = juiceClock;  // (its feet are the move's)
            return knBody;
        }

        // --- The gauntlets ----------------------------------------------------------------------------------------------------

        /// Where a fist is in the figure's frame, as far as its arm lets it, and the way it points.
        Vector3 KnFist(Player p, float[] v, int s, out Vector3 way)
        {
            Vector3 at = KtV(v, s > 0 ? KtHand : KtLeft), sh;
            if (wpBodies.TryGetValue(p.Id, out var b))
                sh = s > 0 ? b.R : b.L;
            else
                sh = new Vector3(0f, 10.4f * s, 31.5f);
            Vector3 d = at - sh;
            if (d.magnitude > 27f)
                at = sh + d.normalized * 27f;
            // (the forearm's way: from about where the elbow is)
            Vector3 elbow = Vector3.Lerp(sh, at, 0.45f) + new Vector3(-3f, 3f * s, -4f) * Mathf.Clamp01(1.3f - d.magnitude / 27f) * 2f;
            way = (at - elbow).normalized;
            return at;
        }

        /// Both arms and gauntlets in the move's pose, and the paths their fists leave. False: not playing.
        bool KnFists(Player p)
        {
            if (!KnOn(p) || !WpPose(p.Disp, 1f, "Gauntlet", p))
                return false;
            var v = knPlay.Now;
            float u = p.Def.BodyR / 18f * MsHeroU, charge = Mathf.Clamp01(v[KtGrip]);
            V2.Axes(p.Aim, out V2 dir, out V2 side);
            side = new V2(-dir.Y, dir.X);
            for (int s = 1; s >= -1; s -= 2)
            {
                Vector3 at = KnFist(p, v, s, out Vector3 way);
                Vector3 thumb = Vector3.Cross(way, Vector3.forward);
                thumb = thumb.magnitude < 0.2f ? new Vector3(0f, -s, 0f) : thumb.normalized;
                if (thumb.y * s > 0f)
                    thumb = -thumb;
                KtArm(s, at, thumb, u, dir, side);
                float lit = v[s > 0 ? KtBlade : KtBlade + 1], hot = Mathf.Max(charge, lit * 0.8f);
                Vector3 fist = at;
                if (s > 0 && v[KtCut] > 0.5f)  // fired off on its chain
                {
                    fist = at + new Vector3(v[KtCut], 0f, 0f); way = Vector3.right;
                    Vector3 a = KtArena(new Vector3(at.x, at.y, at.z - MsHeldZ), dir, side) * u, b = KtArena(new Vector3(fist.x - 9f, fist.y, fist.z - MsHeldZ), dir, side) * u;
                    wpZ = a.z;
                    WpChain(p.Disp + new V2(a.x, a.y), p.Disp + new V2(b.x, b.y), 1.5f, 6.4f, 1f, "ChainLink", b.z - a.z);
                    wpZ = 0f;
                }
                wpHot = hot > 0.02f ? KnBlue.Mix(Rgba.White, 0.75f * hot).WithAlpha(1f) : default(Rgba);
                var g = WpFind("Gauntlet", wpP.Kit);
                if (g != null)
                    wpItems.Add(new WpItem { G = g, At = KtArena(new Vector3(fist.x, fist.y, fist.z - MsHeldZ), dir, side) * u, X = KtArena(way, dir, side), Roll = -0.6f * s, Px = u * KnBig, Sx = 1f, A = 1f, Mirror = s < 0, Tint = Rgba.White, Hot = wpHot });
                wpHot = default(Rgba);
                var path = knTrails[s > 0 ? 0 : 1];
                if (path.Count > 0 && path[path.Count - 1].T > knPlay.T)
                    path.Clear();
                if (path.Count == 0 || path[path.Count - 1].T < knPlay.T)
                    path.Add(new KnTrail { At = KtAt(v, p.Disp, p.Aim, u, fist + way * 7f), T = knPlay.T, E = lit });
                while (path.Count > 0 && knPlay.T - path[0].T > KnTrailLife)
                    path.RemoveAt(0);
            }
            WpDone();
            return true;
        }
        const float KnTrailLife = 0.13f, KnBig = 0.92f;

        /// EnemyLean: one the moves have turned over, round its middle.
        bool KnFoeLean(Enemy e)
        {
            if (knPlay == null || !knPlay.Turned.TryGetValue(e.Id, out var r) || Mathf.Abs(r.z) < 0.01f)
                return false;
            float c = Mathf.Cos(r.z), k = Mathf.Sin(r.z), mid = e.Radius * 1.1f;
            V2 w = new V2(r.x, r.y);
            Vector3 along = new Vector3(w.X * c, w.Y * c, -k), across = new Vector3(-w.Y, w.X, 0f), z = new Vector3(w.X * k, w.Y * k, c);
            M3Lean(along * w.X - across * w.Y, along * w.Y + across * w.X, z, new Vector3(0f, 0f, mid) - z * mid);
            return true;
        }

        // --- What a blow leaves in the air ------------------------------------------------------------------------------------

        /// With the Katana's trails: the fists' paths and the marks, the world's pass (what covers), then the glow's (what shines).
        void KnDraw(bool glow)
        {
            if (knPlay == null || !Ef3D || !game.Players.TryGetValue(knPlay.Who, out var p))
                return;
            EfBegin(p.Disp);
            for (int i = 0; i < 2; i++)
                KnRibbon(knTrails[i], glow);
            float charge = knPlay.Now[KtGrip];
            if (charge > 0.05f)
                for (int i = 0; i < 2; i++)
                    if (knTrails[i].Count > 0)
                        KnCrackle(knTrails[i][knTrails[i].Count - 1].At, 9f + 8f * charge, charge, 3, i * 31, glow);
            EfEnd();
            foreach (var m in knPlay.Marks)
            {
                float a = knPlay.T - m.T;
                if (a < 0f || a > 1.6f)
                    continue;
                EfBegin(new V2(m.At.x, m.At.y), Mathf.Max(1f, m.At.z));
                switch (m.Look)
                {
                    case KnLook.Hit: KnHit(m, a, glow); break;
                    case KnLook.Wave: KnWave(m, a, glow); break;
                    case KnLook.SkyBolt: KnSkyBolt(m, a, glow); break;
                    case KnLook.Cone: KnCone(m, a, glow); break;
                    case KnLook.Fault: KnFault(m, a, glow); break;
                    case KnLook.Clap: KnClap(m, a, glow); break;
                    case KnLook.Shock: KnShock(m, a, glow); break;
                    case KnLook.Leap: KnLeap(m, a, glow); break;
                    case KnLook.Link: KnLinkBolt(m, a, glow); break;
                }
                EfEnd();
            }
        }

        static int KnTick(float a, float per = 24f) => Mathf.FloorToInt(a * per);
        static Rgba KnCol(KnMark m) => m.Gold ? KnSun : KnBlue;
        static Rgba KnCore(KnMark m) => m.Gold ? KnSunHot : KnHot;
        static float KnUp(float u) { u = Mathf.Clamp01(u); return 1f - (1f - u) * (1f - u) * (1f - u); }

        /// A fist's path, rounded between the frames: a broad blue streak, a white core.
        void KnRibbon(List<KnTrail> path, bool glow)
        {
            const int sub = 4;
            int n = path.Count;
            if (n < 2)
                return;
            knSmooth.Clear();
            for (int i = 0; i + 1 < n; i++)
            {
                Vector3 p0 = path[Mathf.Max(0, i - 1)].At, p1 = path[i].At, p2 = path[i + 1].At, p3 = path[Mathf.Min(n - 1, i + 2)].At;
                for (int k = 0; k < (i + 2 == n ? sub + 1 : sub); k++)
                {
                    float u = (float)k / sub, u2 = u * u, u3 = u2 * u;
                    knSmooth.Add(new KnTrail
                    {
                        At = (p1 * 2f + (p2 - p0) * u + (p0 * 2f - p1 * 5f + p2 * 4f - p3) * u2 + (p1 * 3f - p0 - p2 * 3f + p3) * u3) * 0.5f,
                        T = Mathf.Lerp(path[i].T, path[i + 1].T, u), E = Mathf.Lerp(path[i].E, path[i + 1].E, u),
                    });
                }
            }
            if (glow)
                KnStrip(26f, KnBlue, 0.3f);
            else
            {
                KnStrip(15f, KnBlue, 0.6f);
                KnStrip(6f, KnHot, 0.95f);
            }
        }
        readonly List<KnTrail> knSmooth = new List<KnTrail>();

        /// The smoothed path as one strip facing the camera, `wide` at the fist and thinner to its tail.
        void KnStrip(float wide, Rgba col, float alpha)
        {
            Vector3 l = Vector3.zero, r = Vector3.zero, side = Vector3.zero;
            float was = 0f;
            for (int i = 0; i < knSmooth.Count; i++)
            {
                KnTrail q = knSmooth[i];
                Vector3 d = knSmooth[Mathf.Min(knSmooth.Count - 1, i + 1)].At - knSmooth[Mathf.Max(0, i - 1)].At;
                float left = Mathf.Clamp01(1f - (knPlay.T - q.T) / KnTrailLife), a = alpha * q.E * left;
                if (d.sqrMagnitude > 0.02f)
                {
                    Vector3 s = EfAcross(d);
                    side = Vector3.Dot(s, side) < 0f ? -s : s;
                }
                Vector3 c = EfCam(q.At), h = side * (wide * 0.5f * left);
                if (i > 0 && a + was > 0.01f)
                {
                    EfSliceAt(new V2(q.At.x, q.At.y));
                    Color ca = EfInk(col.WithAlpha(was)), cb = EfInk(col.WithAlpha(a));
                    EfQuadCam(l, c + h, c - h, r, ca, cb, cb, ca);
                }
                l = c + h; r = c - h; was = a;
            }
        }

        /// Small arcs jumping about a point.
        void KnCrackle(Vector3 at, float r, float a, int n, int seed, bool glow, bool gold = false)
        {
            int s = seed + KnTick(knPlay.T, 30f) * 17;
            Rgba c = gold ? KnSun : KnBlue, h = gold ? KnSunHot : KnHot;
            if (glow)
            {
                EfPuff(new V2(at.x, at.y), at.z, r * 1.3f, c.WithAlpha(0.22f * a));
                return;
            }
            for (int i = 0; i < n; i++)
            {
                Vector3 d = new Vector3(EfNoise(s + i * 5), EfNoise(s + i * 11 + 3), EfNoise(s + i * 23 + 7) * 0.8f).normalized, q = at + d * r;
                q.z = Mathf.Max(1f, q.z);
                EfBolt(at + d * r * 0.25f, q, 0.9f, r * 0.28f, c.WithAlpha(0.5f * a), h.WithAlpha(a), s + i * 3, 4);
            }
        }

        /// A fist landing: a white core, spikes thrown the way it went, a ring square to it, arcs.
        void KnHit(KnMark m, float a, bool glow)
        {
            float life = 0.2f + 0.08f * m.Size, u = a / life;
            if (u >= 1f)
                return;
            float fade = (1f - u) * (1f - u), out_ = KnUp(u * 1.4f), k = m.Size;
            V2 at = new V2(m.At.x, m.At.y);
            Vector3 way = new Vector3(Mathf.Cos(m.Dir), Mathf.Sin(m.Dir), m.To.z).normalized, across = Vector3.Cross(way, Vector3.forward).normalized, up = Vector3.Cross(across, way);
            Rgba c = KnCol(m), h = KnCore(m);
            if (glow)
            {
                EfPuff(at, m.At.z, (16f + 26f * out_) * k, c.WithAlpha(0.6f * fade));
                return;
            }
            EfPuff(at, m.At.z, (13f - 6f * u) * k, h.WithAlpha(0.95f * fade));
            int seed = (int)(m.T * 997f);
            for (int i = 0; i < 9; i++)
            {
                float ang = i * MathX.Tau / 9f + EfNoise(seed + i), wide = 0.55f + 0.5f * EfNoise(seed + i * 3);
                Vector3 d = (way * (1.1f + 0.4f * EfNoise(seed + i * 7)) + (across * Mathf.Cos(ang) + up * Mathf.Sin(ang)) * wide * 1.3f).normalized;
                float l0 = (6f + 30f * out_) * k, l1 = l0 + (20f + 9f * EfNoise(seed + i * 13)) * k * (1f - u);
                Vector3 p = m.At + d * l0, q = m.At + d * l1;
                if (p.z > 0f && q.z > 0f)
                    EfBar(p, q, 3.4f * k * (1f - u), 0.4f, h.WithAlpha(fade), c.WithAlpha(fade));
            }
            KnRing(m.At, (across * 0.72f + way * 0.7f).normalized, up, (8f + 26f * out_) * k, 3.4f * k * (1f - u), c.WithAlpha(0.95f * fade), h.WithAlpha(fade));
            KnCrackle(m.At, 30f * k * (0.5f + 0.5f * out_), fade, 4, seed, false, m.Gold);
        }

        /// A ring in the air, across any two ways.
        void KnRing(Vector3 at, Vector3 x, Vector3 y, float r, float w, Rgba c, Rgba h)
        {
            const int n = 36;
            Vector3 was = x;
            for (int i = 1; i <= n; i++)
            {
                float g = i * MathX.Tau / n;
                Vector3 now = x * Mathf.Cos(g) + y * Mathf.Sin(g);
                if ((at + was * r).z > 0.5f && (at + now * r).z > 0.5f)
                {
                    EfSliceAt(new V2(at.x + now.x * r, at.y + now.y * r));
                    KnRingBand(at, was, now, r, w * 1.1f, c);
                    KnRingBand(at, was, now, r, w * 0.38f, h);
                }
                was = now;
            }
        }

        void KnRingBand(Vector3 at, Vector3 a, Vector3 b, float r, float half, Rgba col)
        {
            Color k = EfInk(col);
            EfQuadCam(EfCam(at + a * (r - half)), EfCam(at + b * (r - half)), EfCam(at + b * (r + half)), EfCam(at + a * (r + half)), k, k, k, k);
        }

        /// The floor struck: a flash, a wave standing on it, burnt cracks with light in them, slabs and grit thrown up, dust.
        void KnWave(KnMark m, float a, bool glow)
        {
            V2 at = new V2(m.At.x, m.At.y);
            float r = m.Size, u = Mathf.Clamp01(a / 0.34f), grow = KnUp(u), fade = 1f - u, cool = Mathf.Clamp01(1f - (a - 0.35f) / 0.9f);
            Rgba c = KnCol(m), h = KnCore(m);
            int seed = (int)(m.T * 991f);
            if (glow)
            {
                EfPuff(at, 6f, r * (0.35f + 0.4f * grow), c.WithAlpha(0.75f * fade * fade));
                EfWave(at, r * grow, 26f * fade + 4f, c.WithAlpha(0.5f * fade));
                return;
            }
            EfDown();
            Circle(at, r * 0.42f * KnUp(a / 0.08f), new Rgba(0.02f, 0.03f, 0.05f, 0.5f * cool), 28);
            for (int i = 0; i < 11; i++)  // cracks
            {
                float g = i * MathX.Tau / 11f + 0.35f * EfNoise(seed + i), len = r * (0.56f + 0.22f * EfNoise(seed + i * 3)) * KnUp(a / 0.1f);
                V2 p = at + V2.FromAngle(g) * (r * 0.08f);
                for (int k = 0; k < 4; k++)
                {
                    g += 0.38f * EfNoise(seed + i * 9 + k);
                    V2 q = p + V2.FromAngle(g) * (len / 4f);
                    float w = 4.2f - 0.9f * k;
                    Line(p, q, w, new Rgba(0.015f, 0.02f, 0.035f, 0.95f * cool));
                    Line(p, q, w * 0.42f, h.Mix(c, Mathf.Clamp01(a * 2.5f)).WithAlpha(cool * cool));
                    p = q;
                }
            }
            EfUp();
            if (u < 1f)
            {
                EfWave(at, r * grow, 30f * fade + 5f, c.WithAlpha(0.9f * fade));
                EfWave(at, r * grow * 0.97f, 12f * fade + 3f, h.WithAlpha(fade));
                EfWave(at, r * KnUp((a - 0.05f) / 0.34f) * 0.7f, 16f * fade, c.WithAlpha(0.5f * fade));
            }
            for (int i = 0; i < 10; i++)  // dust rolling out
            {
                float g = i * MathX.Tau / 10f + 0.4f * EfNoise(seed + i * 5), v = Mathf.Clamp01(a / 0.75f);
                if (v < 1f)
                    EfPuff(at + V2.FromAngle(g) * (r * (0.35f + 0.6f * KnUp(v))), 5f + 13f * v, r * (0.13f + 0.13f * v), new Rgba(0.52f, 0.54f, 0.6f, 0.3f * (1f - v)));
            }
            for (int i = 0; i < 13; i++)  // stones
            {
                float g = i * MathX.Tau / 13f + 0.4f * EfNoise(seed + i * 7), sp = 0.75f + 0.35f * EfNoise(seed + i * 11), z = (150f * a - 330f * a * a) * (0.8f + 0.35f * EfNoise(seed + i * 17)) * Mathf.Min(1.4f, r / 85f);
                if (z < 0f || a > 0.7f)
                    continue;
                V2 q = at + V2.FromAngle(g) * (r * (0.2f + 1.3f * a) * sp);
                EfUp(z + 3f);
                EfRock(q, 3f + 2f * sp, seed + i, new Rgba(0.09f, 0.1f, 0.14f), new Rgba(0.27f, 0.3f, 0.37f), new Rgba(0.55f, 0.6f, 0.7f), c.WithAlpha(0.7f), 1f);
            }
            if (a < 0.25f)
                KnCrackle(new Vector3(at.X, at.Y, 8f), r * 0.75f, 1f - a / 0.25f, 7, seed, false, m.Gold);
        }

        /// Lightning down out of the sky onto a point.
        void KnSkyBolt(KnMark m, float a, bool glow)
        {
            float life = 0.36f;
            if (a > life)
                return;
            float fade = 1f - a / life, flick = KnTick(a, 30f) % 3 == 1 ? 0.45f : 1f;
            V2 at = new V2(m.At.x, m.At.y);
            Rgba c = KnCol(m), h = KnCore(m);
            int seed = (int)(m.T * 991f) + KnTick(a, 20f) * 13;
            if (glow)
            {
                EfPillar(at, 60f * fade, 300f, c.WithAlpha(0.55f * fade * flick), 0.6f, m.At.z);
                EfPuff(at, m.At.z, 46f * m.Size * fade + 8f, c.WithAlpha(0.8f * fade));
                return;
            }
            Vector3 top = m.At + new Vector3(-26f, -14f, 300f);
            EfBolt(top, m.At, 3.4f * fade + 0.6f, 15f, c.WithAlpha(0.6f * fade * flick), h.WithAlpha(flick * Mathf.Min(1f, fade * 1.6f)), seed, 11);
            for (int i = 0; i < 3; i++)
            {
                Vector3 from = Vector3.Lerp(m.At, top, 0.25f + 0.2f * i);
                EfBolt(from, from + new Vector3(45f * EfNoise(seed + i), 45f * EfNoise(seed + i * 3 + 1), -42f), 1.1f * fade + 0.2f, 8f, c.WithAlpha(0.4f * fade * flick), h.WithAlpha(0.8f * fade * flick), seed + i * 5, 5);
            }
            EfPuff(at, m.At.z, 15f * m.Size * fade, h.WithAlpha(fade));
        }

        /// A fan of lightning ahead: Size long, To.x wide (rad).
        void KnCone(KnMark m, float a, bool glow)
        {
            const float life = 0.42f;
            if (a > life)
                return;
            float u = a / life, fade = 1f - u, grow = KnUp(a / 0.12f), wide = m.To.x;
            V2 at = new V2(m.At.x, m.At.y);
            Rgba c = KnCol(m), h = KnCore(m);
            int seed = (int)(m.T * 991f) + KnTick(a, 22f) * 19;
            if (glow)
            {
                EfPuff(at + V2.FromAngle(m.Dir) * (m.Size * 0.4f), m.At.z, m.Size * 0.6f * grow, c.WithAlpha(0.5f * fade * fade));
                return;
            }
            for (int i = 0; i < 9; i++)
            {
                float g = m.Dir + wide * (i / 8f - 0.5f) + 0.07f * EfNoise(seed + i), len = m.Size * grow * (0.85f + 0.2f * EfNoise(seed + i * 3));
                V2 q = at + V2.FromAngle(g) * len;
                EfBolt(m.At, new Vector3(q.X, q.Y, Mathf.Max(3f, m.At.z * 0.65f + 12f * EfNoise(seed + i * 7))), 2.1f * fade + 0.3f, 9f, c.WithAlpha(0.5f * fade), h.WithAlpha(Mathf.Min(1f, 1.5f * fade)), seed + i * 29, 8);
            }
            for (int k = 0; k < 3; k++)
            {
                float g = KnUp((a - 0.04f * k) / 0.22f);
                if (g > 0f)
                    EfWave(at, m.Size * g * (1f - 0.12f * k), 34f * fade, (k == 0 ? h : c).WithAlpha(0.75f * fade), 20, m.Dir - wide * 0.5f, wide, 0.2f);
            }
        }

        /// The floor torn open in a line: slabs jump up one after another with light between them. Size long.
        void KnFault(KnMark m, float a, bool glow)
        {
            V2.Axes(m.Dir, out V2 dir, out V2 side);
            V2 at = new V2(m.At.x, m.At.y);
            Rgba c = KnCol(m), h = KnCore(m);
            int seed = (int)(m.T * 991f), n = Mathf.RoundToInt(m.Size / 21f);
            for (int i = 0; i < n; i++)
            {
                float b = a - 0.022f * i, x = 26f + 21f * i;
                if (b < 0f)
                    continue;
                float up = KnUp(b / 0.09f) * (1f - Mathf.Clamp01((b - 0.55f) / 0.4f)), hot = Mathf.Clamp01(1f - b / 0.5f), k = 0.65f + 0.55f * i / n;
                V2 o = at + dir * x + side * (4f * EfNoise(seed + i));
                if (glow)
                {
                    EfPillar(o, 34f * k, 62f * k * hot, c.WithAlpha(0.6f * hot * hot), 0f);
                    continue;
                }
                EfDown();
                Line(o - dir * 13f, o + dir * 13f, 9f * k, new Rgba(0.015f, 0.02f, 0.035f, 0.95f * Mathf.Clamp01(up * 3f)));
                Line(o - dir * 13f, o + dir * 13f, 3.5f * k, c.Mix(h, hot).WithAlpha(Mathf.Clamp01(up * 2f)));
                EfUp();
                if (up > 0.02f)
                    for (int s = -1; s <= 1; s += 2)
                    {
                        V2 f = o + side * (s * 8f * k), t = o + side * (s * (17f + 5f * EfNoise(seed + i * 3 + s)) * k) + dir * (9f * EfNoise(seed + i * 5 + s));
                        EfCrystal(new Vector3(f.X, f.Y, -4f), new Vector3(t.X, t.Y, (31f + 11f * EfNoise(seed + i * 7 + s)) * k * up), 8.5f * k, new Rgba(0.1f, 0.12f, 0.17f), new Rgba(0.33f, 0.37f, 0.46f), 0.5f, 0.9f, 0.25f, 4);
                    }
                if (hot > 0.05f)
                {
                    int q = seed + i * 7 + KnTick(b, 26f) * 11;
                    EfBolt(new Vector3(o.X, o.Y, 2f), new Vector3(o.X + 16f * EfNoise(q), o.Y + 16f * EfNoise(q + 3), 52f * k), 1.5f * hot, 7f, c.WithAlpha(0.5f * hot), h.WithAlpha(hot), q, 5);
                }
                if (b < 0.6f)
                    EfPuff(o + side * (12f * EfNoise(seed + i * 9)), 8f + 30f * b, 13f + 16f * b, new Rgba(0.5f, 0.52f, 0.58f, 0.34f * (1f - b / 0.6f)));
            }
        }

        /// Two gauntlets meeting: rings running ahead one inside the other, standing up.
        void KnClap(KnMark m, float a, bool glow)
        {
            const float life = 0.4f;
            if (a > life)
                return;
            float fade = 1f - a / life;
            Vector3 way = new Vector3(Mathf.Cos(m.Dir), Mathf.Sin(m.Dir), 0f), across = new Vector3(-way.y, way.x, 0f), up = Vector3.forward;
            Rgba c = KnCol(m), h = KnCore(m);
            V2 at = new V2(m.At.x, m.At.y);
            if (glow)
            {
                EfPuff(at, m.At.z, 50f * fade + 14f, c.WithAlpha(0.8f * fade * fade));
                return;
            }
            for (int k = 0; k < 4; k++)
            {
                float g = KnUp((a - 0.035f * k) / 0.3f);
                if (g > 0.01f)
                    KnRing(m.At + way * (m.Size * g), (across * 0.8f + way * 0.6f).normalized, up, 10f + m.Size * 0.36f * g, 5f * fade, c.WithAlpha(0.75f * fade), h.WithAlpha(0.95f * fade));
            }
            EfPuff(at, m.At.z, 22f * fade, h.WithAlpha(fade));
            KnCrackle(m.At, 44f, fade, 6, (int)(m.T * 991f), false, m.Gold);
        }

        /// Arcs left crawling over something hit, Size s long, `To.x` px round.
        void KnShock(KnMark m, float a, bool glow)
        {
            if (a < m.Size)
                KnCrackle(m.At, m.To.x, 0.9f * (1f - a / m.Size), 4, (int)(m.At.x * 3f + m.At.y), glow, m.Gold);
        }

        /// The jet of a leap: a scorch, a column of arcs up from where it left the floor.
        void KnLeap(KnMark m, float a, bool glow)
        {
            const float life = 0.4f;
            if (a > life)
                return;
            float fade = 1f - a / life;
            V2 at = new V2(m.At.x, m.At.y);
            int seed = (int)(m.T * 991f) + KnTick(a, 24f) * 7;
            if (glow)
            {
                EfPillar(at, 44f * fade, m.Size, KnBlue.WithAlpha(0.6f * fade), 0f);
                return;
            }
            for (int i = 0; i < 3; i++)
                EfBolt(new Vector3(at.X, at.Y, 0f), new Vector3(at.X + 14f * EfNoise(seed + i), at.Y + 14f * EfNoise(seed + i * 3), m.Size * KnUp(a / 0.1f)), 2f * fade, 10f, KnBlue.WithAlpha(0.5f * fade), KnHot.WithAlpha(fade), seed + i * 5, 7);
            EfWave(at, 46f * KnUp(a / 0.3f), 14f * fade, KnBlue.WithAlpha(0.8f * fade));
            for (int i = 0; i < 7; i++)
                EfPuff(at + V2.FromAngle(i * MathX.Tau / 7f) * (12f + 34f * KnUp(a / life)), 5f + 14f * a, 9f + 12f * a, new Rgba(0.55f, 0.57f, 0.63f, 0.4f * fade));
        }

        /// Lightning from one body to the next.
        void KnLinkBolt(KnMark m, float a, bool glow)
        {
            const float life = 0.3f;
            if (a > life)
                return;
            float fade = 1f - a / life;
            int seed = (int)(m.T * 991f) + (int)m.To.y + KnTick(a, 24f) * 7;
            if (glow)
            {
                EfBar(m.At, m.To, 20f, 20f, KnCol(m).WithAlpha(0.35f * fade), KnCol(m).WithAlpha(0.35f * fade));
                EfPuff(new V2(m.To.x, m.To.y), m.To.z, 26f, KnCol(m).WithAlpha(0.6f * fade));
                return;
            }
            EfBolt(m.At, m.To, 2.6f * fade + 0.3f, 9f, KnCol(m).WithAlpha(0.6f * fade), KnCore(m).WithAlpha(Mathf.Min(1f, fade * 1.6f)), seed, 8);
            KnCrackle(m.To, 24f, fade, 4, seed, false, m.Gold);
        }
    }
}
