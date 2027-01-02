using System;
using System.Collections.Generic;
using UnityEngine;

namespace Arena
{
    /// Two new looks for Crimson Harvest (Docs/CrimsonHarvestLooks.md), preview only: HARVESTLOOK=burst|rose with harvestmock.sh, which hooks them into copies of the game's files.
    /// The timing, the sizes and the numbers are the ult's own (Game.Harvest*); each is a show of the Blood Blast's (VbShow), so it can move into the game as it is.
    ///   burst   thick arteries torn out of everyone, a heaving ball of liquid, a splash that rolls out as a wave
    ///   rose    thorned vines that bite, petals streaming up them into a rose, which bursts open over the whole blast
    public partial class ArenaApp
    {
        static readonly string hkLook = (Environment.GetEnvironmentVariable("HARVESTLOOK") ?? "").Replace("-close", "");
        static bool HkOn => hkLook == "burst" || hkLook == "rose";
        static bool HkRose => hkLook == "rose";

        sealed class HkCast { public VbShow Show; public Player P; public float Was, R; public readonly HashSet<int> Torn = new HashSet<int>(); }
        struct HkLoose { public float T, Life, Size, Seed; public Vector3 P, V; }
        sealed class HkThrown { public VbShow Show; public Effect Fx; public readonly List<HkLoose> Loose = new List<HkLoose>(); }

        readonly Dictionary<int, HkCast> hkCasts = new Dictionary<int, HkCast>();
        readonly List<HkThrown> hkBursts = new List<HkThrown>();

        // --- What is up -------------------------------------------------------------------------------------------------------------

        void HkTick()
        {
            foreach (var c in hkCasts.Values)
                if (!Game.HarvestActive(c.P) || c.P.HarvestClock < c.Was)
                    c.Show.End = -1f;
                else
                    c.Was = c.P.HarvestClock;
            hkBursts.RemoveAll(b => b.Show.T > b.Show.End);
            foreach (var fx in game.Effects)  // (before the floor is drawn, or the ball would be gone for a frame)
                if (HkOn && fx.Kind == FxKind.HarvestThrow)
                    HkSee(fx);
        }

        void HkPlayer(Player p)
        {
            if (p.Downed || !Game.HarvestActive(p))
                return;
            float el = p.HarvestClock;
            if (!hkCasts.TryGetValue(p.Id, out var c) || c.Show.End < 0f)
            {
                var s = vbNew = new VbShow { Salt = pwSalt, At = KtClock - el, Seed = p.Id * 31 + 5, Here = VbFrame.Plain };
                hkCasts[p.Id] = c = new HkCast { Show = s, P = p, Was = el };
                vbPin = VbFree; vbReach = 1f;
                var me = c;
                VbAdd(s.Floor, 0f, 99f, glow => HkCastFloor(me));
                VbAdd(s.Air, 0f, 99f, glow => HkCastAir(me, glow));
                vbShows.Add(s);
            }
            float R = Game.HarvestBallR(p.HarvestBlood) * VbS(el, 0f, 0.4f);
            c.R += (R - c.R) * Mathf.Min(1f, 9f * Time.deltaTime);
            foreach (var e in game.Enemies.Values)
                if (e.SpawnT <= 0f && e.Hp > 0f && el < Game.HarvestRip && el >= HkStart(p, e) && c.Torn.Add(e.Id))
                    HkTear(c, e);
            if (Game.HarvestHolding(p))
                IndClock(p.Disp, Game.HarvestBallR(p.HarvestBlood) + 22f, 6f, HvAmber.WithAlpha(0.95f), Mathf.Clamp01(Game.HarvestLeft(p) / Mathf.Max(0.1f, p.HarvestHold)), 48);
        }

        void HkThrow(Effect fx) { }

        void HkSee(Effect fx)
        {
            if (hkBursts.Exists(b => b.Fx == fx))
                return;
            var s = vbNew = new VbShow { Salt = pwSalt, At = KtClock - fx.T, Seed = (int)Mathf.Abs(fx.Pos2.X * 3f + fx.Pos2.Y * 7f) % 997, Here = VbFrame.Plain };
            var me = new HkThrown { Show = s, Fx = fx };
            vbPin = VbFree; vbReach = 1f;
            if (HkRose) HkLayRose(me); else HkLayBurst(me);
            hkBursts.Add(me);
            vbShows.Add(s);
        }

        static float HkStart(Player p, Enemy e) => Game.HarvestStart(e.Pos.DistanceTo(p.Disp + new V2(0f, -Game.HarvestLift)), e.Id);
        static float HkWide(Enemy e) => e.Def.IsBoss ? 2f : e.Def.Heavy ? 1.5f : 1f;
        static Vector3 HkV(V2 p, float z) => new Vector3(p.X, p.Y, z);
        static Vector3 HkBez(Vector3 a, Vector3 b, Vector3 c, float u) => a * ((1f - u) * (1f - u)) + b * (2f * u * (1f - u)) + c * (u * u);
        Vector3 HkBall(Player p) => HkV(p.Disp, Game.HarvestLift + 24f + 6f * Mathf.Sin(vbT * 2.2f));
        /// Thump-thump: 0 to 1, quicker as the hold runs out.
        static float HkBeat(float t) { float q = Mathf.Repeat(t * 1.15f, 1f); return Mathf.Exp(-60f * (q - 0.12f) * (q - 0.12f)) + 0.6f * Mathf.Exp(-70f * (q - 0.36f) * (q - 0.36f)); }
        static Vector3 HkFly(Effect fx, float p) { V2 g = V2.Lerp(fx.Pos, fx.Pos2, p); return HkV(g, (Game.HarvestLift + 24f) * (1f - p) + 440f * p * (1f - p)); }

        // --- Solids made of many faces, sorted far to near ------------------------------------------------------------------------------

        struct HkQuad { public Vector3 A, B, C, D; public Color Ca, Cb, Cc, Cd; }
        static HkQuad[] hkQuads = new HkQuad[4096];
        static float[] hkKeys = new float[4096];
        static int[] hkOrder = new int[4096];
        int hkN;
        V2 hkMid;
        bool hkCut;

        /// `cut`: each face stands at its own depth in the arena (something big others stand in), not all at the middle's.
        void HkBegin(Vector3 mid, bool cut) { hkN = 0; hkMid = VbXY(mid); hkCut = cut; EfBegin(hkMid, mid.z); }

        void HkPut(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color ca, Color cb, Color cc, Color cd)
        {
            if (hkN == hkQuads.Length)
            {
                Array.Resize(ref hkQuads, hkN * 2); Array.Resize(ref hkKeys, hkN * 2); Array.Resize(ref hkOrder, hkN * 2);
            }
            Vector3 m = (a + b + c + d) * 0.25f;
            float far = Vector3.Dot(m - HkV(hkMid, 0f), pvFwd);
            if (hkCut)
                far += 2000f * Mathf.FloorToInt(((m.x - hkMid.X) * pvFwd.x + (m.y - hkMid.Y) * pvFwd.y) / EfSliceDeep);
            hkKeys[hkN] = -far; hkOrder[hkN] = hkN;
            hkQuads[hkN++] = new HkQuad { A = VbOver(a), B = VbOver(b), C = VbOver(c), D = VbOver(d), Ca = ca, Cb = cb, Cc = cc, Cd = cd };
        }

        void HkEnd()
        {
            Array.Sort(hkKeys, hkOrder, 0, hkN);
            if (!hkCut)
                EfSliceAt(hkMid);
            for (int i = 0; i < hkN; i++)
            {
                var q = hkQuads[hkOrder[i]];
                if (hkCut)
                    EfSliceAt(VbXY((q.A + q.B + q.C + q.D) * 0.25f));
                EfQuadCam(EfCam(q.A), EfCam(q.B), EfCam(q.C), EfCam(q.D), q.Ca, q.Cb, q.Cc, q.Cd);
            }
            EfEnd();
        }

        /// VbInk with a small sharp glint in place of its broad one: big shapes went white.
        Color HkInk(Vector3 n, Rgba deep, Rgba core, float soft, float glint)
        {
            Vector3 l = EfToLight.normalized, h = (l - pvFwd).normalized;
            float w = Mathf.Max(0f, Vector3.Dot(n, l)), s = Mathf.Max(0f, Vector3.Dot(n, h)), rim = Mathf.Pow(1f - Mathf.Clamp01(-Vector3.Dot(n, pvFwd)), 3f);
            return EfInk(deep.Mix(core, Mathf.Clamp01(0.1f + 1.0f * w)).Mix(VbHot, Mathf.Clamp01(0.34f * rim + soft * Mathf.Pow(s, 8f))).Mix(VbPale, Mathf.Clamp01(glint * Mathf.Pow(s, 60f))));
        }

        // --- On the floor -----------------------------------------------------------------------------------------------------------------

        /// One pool of it with a ragged, living edge, `r` px: dark at its rim, a wet light along one side.
        void HkPool(V2 c, float r, int seed, float t, float ragged = 1f)
        {
            if (r < 1.5f)
                return;
            const int n = 144;
            Func<int, float, V2> at = (i, k) =>
            {
                float g = MathX.Tau * i / n, x = Mathf.Cos(g), y = Mathf.Sin(g);
                float e = 0.84f + ragged * (0.24f * (BwNoise(seed + 20f + 2.3f * x, seed * 0.7f + 20f + 2.3f * y) - 0.5f) + 0.2f * (BwNoise(seed + 20f + 6f * x, 20f + 6f * y) - 0.5f)) + 0.01f * Mathf.Sin(5f * g + t * 2f);
                return c + new V2(x, y) * (r * e * k);
            };
            for (int layer = 0; layer < 4; layer++)
            {
                float k = layer == 0 ? 1f + Mathf.Min(0.05f, 2.2f / r) : layer == 1 ? 1f : layer == 2 ? 1f - Mathf.Min(0.1f, 7f / r) : 0.72f;
                SetColor(layer == 0 ? VbFloorC.Mix(VbBlack, 0.72f) : layer == 1 ? VbFloorC.Mix(VbMid, 0.5f) : layer == 2 ? VbFloorC.Mix(VbBlack, 0.05f) : VbFloorC.Mix(VbBlack, 0.2f));
                V2 was = at(0, k);
                for (int i = 1; i <= n; i++)
                {
                    V2 now = at(i, k);
                    Tri(c, was, now);
                    was = now;
                }
            }
            for (int band = 0; band < 1; band++)  // the light on it
                for (int i = 0; i < 22; i++)
                {
                    int j = 78 + band * 7 + i;
                    float w = Mathf.Sin(MathX.Pi * (i + 0.5f) / 22f), k = 0.88f - 0.07f * band;
                    Line(at(j, k), at(j + 1, k), Mathf.Min(5f, 0.035f * r) * w * (1f - 0.4f * band), VbHot.Mix(VbPale, 0.35f).WithAlpha(0.55f - 0.13f * band));
                }
        }

        /// Where it would land: the rim, the core, who it reaches.
        void HkAim(Player p, float k)
        {
            V2 at = game.HarvestAimPoint(p, p.AimAt);
            float R = Game.HarvestRadius(p.HarvestBlood), t = vbT;
            HkMark(at, R, t, k);
            foreach (var e in game.Enemies.Values)
                if (e.SpawnT <= 0f && e.Hp > 0f && e.Disp.DistanceTo(at) <= R + e.Radius)
                    Arc(e.Disp, e.Radius + 6f, 3f, HvAmber.WithAlpha(0.9f * k), 16);
        }

        void HkMark(V2 at, float R, float t, float a)
        {
            R *= 0.94f + 0.06f * a;
            Circle(at, R, new Rgba(0.75f, 0.02f, 0.1f, 0.13f * a), 64);
            const int n = 120;
            if (!HkRose)
            {
                for (int w = 0; w < 3; w++)  // blood drawn in over the floor to where it lands
                {
                    float q = Mathf.Repeat(t * 0.55f + w / 3f, 1f);
                    Arc(at, R * (1f - 0.55f * q), 2.4f, VbHot.WithAlpha(0.3f * a * Mathf.Sin(MathX.Pi * q)), 64);
                }
                for (int i = 0; i < n; i++)  // a running rim, thick and thin
                {
                    float g0 = MathX.Tau * i / n, g1 = MathX.Tau * (i + 1) / n, r0 = R + 3f * Mathf.Sin(g0 * 9f + t * 3f), r1 = R + 3f * Mathf.Sin(g1 * 9f + t * 3f), thick = 3f + 3.4f * Mathf.Pow(0.5f + 0.5f * Mathf.Sin(g0 * 6f - t * 4f), 2f);
                    Line(at + V2.FromAngle(g0) * r0, at + V2.FromAngle(g1) * r1, thick + 2.4f, VbFloorC.Mix(VbBlack, 0.4f).WithAlpha(0.8f * a));
                    Line(at + V2.FromAngle(g0) * r0, at + V2.FromAngle(g1) * r1, thick, VbHot.Mix(VbMid, 0.35f).WithAlpha(0.95f * a));
                }
            }
            else
            {
                for (int k = 0; k < 2; k++)  // two stems plaited round it, thorns outward
                    for (int i = 0; i < n; i++)
                    {
                        float g0 = MathX.Tau * i / n, g1 = MathX.Tau * (i + 1) / n, s = k == 0 ? 1f : -1f, r0 = R + s * 4.5f * Mathf.Sin(g0 * 12f + t * 0.6f), r1 = R + s * 4.5f * Mathf.Sin(g1 * 12f + t * 0.6f);
                        Line(at + V2.FromAngle(g0) * r0, at + V2.FromAngle(g1) * r1, 2.8f, (k == 0 ? VbHot.Mix(VbMid, 0.3f) : VbMid).WithAlpha(0.95f * a));
                    }
                SetColor(VbHot.WithAlpha(0.95f * a));
                for (int i = 0; i < 24; i++)
                {
                    V2 d = V2.FromAngle(MathX.Tau * i / 24f - 0.05f * t), o = d.Orthogonal(), b = at + d * (R + 2f);
                    Tri(b - o * 4f, b + o * 4f, b + d * 12f + o * 5f);
                }
                for (int i = 0; i < 5; i++)  // the flower it will be, faint
                    for (int j = 0; j < 12; j++)
                    {
                        float g = MathX.Tau * i / 5f + 0.12f * t;
                        Line(HkLeaf(at, g, R * 0.5f, 0.62f, j / 12f * 2f - 1f), HkLeaf(at, g, R * 0.5f, 0.62f, (j + 1) / 12f * 2f - 1f), 2f, VbHot.WithAlpha(0.38f * a));
                    }
            }
            Arc(at, R * 0.5f, 2.5f, new Rgba(1f, 0.82f, 0.84f, 0.5f * a), 40);  // the core
        }

        void HkArc(Player p, V2 at, float a)
        {
            Vector3 from = HkBall(p);
            EfAir();
            for (int i = 2; i < 24; i++)
            {
                float q = i / 24f, run = 0.5f + 0.5f * Mathf.Sin(q * 30f - vbT * 9f);
                V2 g = V2.Lerp(p.Disp, at, q);
                if ((HkV(g, from.z * (1f - q) + 440f * q * (1f - q)) - from).magnitude < 1.45f * Game.HarvestBallR(p.HarvestBlood))
                    continue;
                EfBall(g, from.z * (1f - q) + 440f * q * (1f - q), 2.4f + 2.4f * run, VbHot.Mix(VbPale, 0.5f * run).WithAlpha(0.75f * a), 6);
            }
            EfEnd();
        }

        void HkCastFloor(HkCast c)
        {
            var p = c.P;
            float el = p.HarvestClock;
            Circle(p.Disp, c.R * 0.72f, new Rgba(0f, 0f, 0f, 0.3f), 24);
            if (HkRose)
                HkRoseFloor(c, el);
            else
                HkBurstFloor(c, el);
            if (Game.HarvestHolding(p) && p.Id == game.MyId)
                HkAim(p, VbS(el, Game.HarvestRip, Game.HarvestRip + 0.3f));
        }

        void HkCastAir(HkCast c, bool glow)
        {
            var p = c.P;
            float el = p.HarvestClock;
            Vector3 ball = HkBall(p);
            foreach (var e in game.Enemies.Values)
                if (c.Torn.Contains(e.Id) && el < Game.HarvestRip + 0.1f)
                    if (HkRose) HkVine(c, e, ball, el, glow); else HkArtery(c, e, ball, el, glow);
            if (HkRose) HkRoseAir(c, ball, el, glow); else HkBurstAir(c, ball, el, glow);
            if (!glow && Game.HarvestHolding(p) && p.Id == game.MyId)
                HkArc(p, game.HarvestAimPoint(p, p.AimAt), VbS(el, Game.HarvestRip, Game.HarvestRip + 0.3f));
        }

        /// The moment it has hold of someone: blood out of them, and what falls on the way.
        void HkTear(HkCast c, Enemy e)
        {
            vbNew = c.Show;
            vbPin = VbFree; vbReach = 1f;
            float t = c.P.HarvestClock, w = HkWide(e);
            Vector3 from = HkV(e.Disp, 24f * w), to = HkV(c.P.Disp, Game.HarvestLift + 24f), way = (to - from).normalized;
            float hit = HkRose ? t + 0.3f : t;
            VbAddFlash(hit, from, 20f * w);
            VbSpurt(hit, from, way + Vector3.forward * 0.5f, HkRose ? 8 : 14, 190f);
            VbAddPool(hit, hit + 2.2f, HkV(e.Disp, 0f), 15f * w);
            if (HkRose)
                return;
            Vector3 mid = HkSag(from, to, e.Id, t + 0.6f);
            for (int i = 0; i < 16; i++)  // dripping off the artery
            {
                float u = 0.1f + 0.8f * VbR(i + e.Id, 3);
                VbDropAt(t + 0.3f + 0.9f * VbR(i + e.Id, 4), HkBez(from, mid, to, u), VbV(20f * VbN(i + e.Id, 5), 20f * VbN(i + e.Id, 6), 10f), 1.2f + 1.8f * VbR(i + e.Id, 7));
            }
            for (int i = 0; i < Game.HarvestDrops; i += 2)  // each gob's splash as it goes in
            {
                float at = t + 0.3f + i * 0.08f + 0.47f;
                Vector3 o = (mid - to).normalized;
                VbSpurt(at, to + o * (Game.HarvestBallR(6f) * 0.95f), o + Vector3.forward * 0.4f, 4, 130f);
            }
        }

        // === Bloodburst ===================================================================================================================

        static Vector3 HkSag(Vector3 from, Vector3 to, int id, float t)
        {
            Vector3 d = to - from, side = new Vector3(-d.y, d.x, 0f).normalized;
            float s = id % 2 == 0 ? -1f : 1f, len = d.magnitude;
            return (from + to) * 0.5f + side * (s * len * 0.16f + 12f * Mathf.Sin(t * 5f + id)) + new Vector3(0f, 0f, 40f + 0.1f * len);
        }

        void HkArtery(HkCast c, Enemy e, Vector3 ball, float el, bool glow)
        {
            float start = HkStart(c.P, e), a = el - start, w = HkWide(e);
            float head = VbS(a, 0f, 0.3f), tail = VbS(a, 1.1f, 1.45f);
            if (head - tail < 0.01f || tail >= 1f)
                return;
            Vector3 from = HkV(e.Disp, 24f * w), mid = HkSag(from, ball, e.Id, el), end = ball + (mid - ball).normalized * (c.R * 0.86f);
            float len = (end - from).magnitude;
            Vector3 dir = (end - from) / Mathf.Max(1f, len), sx = new Vector3(-dir.y, dir.x, 0f).normalized, sy = Vector3.Cross(dir, sx);
            Func<float, Vector3> at = u => HkBez(from, mid, end, u) + (sx * Mathf.Sin(u * 11f - el * 9f + e.Id) + sy * Mathf.Cos(u * 8f - el * 7f)) * (5f * Mathf.Sin(MathX.Pi * u));
            if (glow)
            {
                for (int i = 1; i < 7; i++)
                    VbPuff(at(Mathf.Lerp(tail, head, i / 7f)), 15f * w, VbGlowC.WithAlpha(0.13f));
                return;
            }
            Func<float, float> rad = u =>
            {
                float r = 2.6f + 0.7f * Mathf.Sin(u * 23f - el * 18f);
                for (int i = 0; i < Game.HarvestDrops; i++)
                {
                    float q = (a - 0.3f - i * 0.08f) / 0.5f;
                    if (q > 0f && q < 1f)
                    {
                        float d = (u - q * q * (3f - 2f * q)) / 0.032f;
                        r += 4.6f * Mathf.Exp(-d * d);
                    }
                }
                return r * w * Mathf.Min(1f, 0.25f + 8f * (head - u)) * Mathf.Min(1f, 0.25f + 6f * (u - tail));
            };
            for (int half = 0; half < 2; half++)  // (two runs, for enough joints)
            {
                float h = half;
                VbTube(z => at(Mathf.Lerp(tail, head, 0.5f * (h + z))), z => rad(Mathf.Lerp(tail, head, 0.5f * (h + z))), 24, 7, VbDeep, VbMid);
            }
            for (int k = 0; k < 2; k++)  // two thin strands wound round it
            {
                float s = k * MathX.Pi;
                VbTube(z => { float u = Mathf.Lerp(tail, head, z), g = u * 19f - el * 11f + s; return at(u) + (sx * Mathf.Cos(g) + sy * Mathf.Sin(g)) * ((6f + 5f * Mathf.Sin(u * 7f + el * 3f)) * w); }, z => 1.15f * Mathf.Sin(MathX.Pi * Mathf.Clamp01(z * 0.94f + 0.03f)), 25, 5, VbDeep, VbMid.Mix(VbHot, 0.4f));
            }
            if (head < 1f)
                VbBall(at(head), 7f * w, VbMid.Mix(VbHot, 0.3f));
        }

        const int HkBu = 64, HkBv = 30;
        static readonly Vector3[,] hkBp = new Vector3[HkBu + 1, HkBv + 1];
        static readonly Color[,] hkBc = new Color[HkBu + 1, HkBv + 1];
        static readonly float[,] hkBk = new float[HkBu + 1, HkBv + 1];

        /// The ball of it: swollen and sunk by the currents running round it; drawn out `pull` times along `go`.
        void HkLiquid(Vector3 c, float R, float t, float heat, Vector3 go, float pull)
        {
            if (R < 2f)
                return;
            for (int i = 0; i <= HkBu; i++)
                for (int j = 0; j <= HkBv; j++)
                {
                    float g = MathX.Tau * (i % HkBu) / HkBu, h = MathX.Pi * j / HkBv, z = -Mathf.Cos(h), s = Mathf.Sin(h);
                    var d = new Vector3(s * Mathf.Cos(g), s * Mathf.Sin(g), z);
                    float w = 1.5f * z + t * 0.9f, x = d.x * Mathf.Cos(w) - d.y * Mathf.Sin(w), y = d.x * Mathf.Sin(w) + d.y * Mathf.Cos(w);
                    float big = BwNoise(20f + 1.5f * x + 0.5f * z, 20f + 1.5f * y + t * 0.9f), run = BwNoise(30f + 2.6f * x + 2.2f * z, 30f + 2.6f * y - t * 1.5f), fine = BwNoise(40f + 6f * x - 3f * z, 30f + 6f * y + 4f * z + t * 2f);
                    float ridge = 0.5f + 0.5f * Mathf.Sin(3f * (g + w * 1.1f) + 7f * (run - 0.5f) + 5f * (big - 0.5f) + 1.2f * z);
                    ridge = Mathf.Lerp(0.5f, ridge * ridge, s);
                    hkBk[i, j] = 0.5f * ridge + 0.34f * run + 0.16f * fine;
                    Vector3 o = d * (R * (1f + 0.26f * (big - 0.5f) + 0.1f * (ridge - 0.4f) + 0.03f * (fine - 0.5f)));
                    o += go * (Vector3.Dot(o, go) * (pull - 1f));
                    hkBp[i, j] = c + o;
                }
            for (int i = 0; i <= HkBu; i++)
                for (int j = 0; j <= HkBv; j++)
                {
                    int i0 = (i + HkBu - 1) % HkBu, i1 = (i + 1) % HkBu, j0 = Math.Max(0, j - 1), j1 = Math.Min(HkBv, j + 1);
                    Vector3 o = (hkBp[i, j] - c).normalized, n = Vector3.Cross(hkBp[i1, j] - hkBp[i0, j], hkBp[i, j1] - hkBp[i, j0]);
                    n = n.sqrMagnitude < 1e-3f ? o : n.normalized;
                    if (Vector3.Dot(n, o) < 0f)
                        n = -n;
                    float k = hkBk[i, j], crest = VbS(k, 0.28f, 0.72f);
                    Rgba col = VbDeep.Mix(VbMid, 0.12f + 0.88f * crest).Mix(VbHot, 0.6f * VbS(k, 0.58f, 0.84f) + 0.2f * heat * crest);
                    hkBc[i, j] = HkInk(n, VbDeep.Mix(VbBlack, 0.4f), col, 0.12f, 0.85f);
                }
            HkBegin(c, false);
            for (int i = 0; i < HkBu; i++)
                for (int j = 0; j < HkBv; j++)
                {
                    Vector3 a = hkBp[i, j], b = hkBp[i + 1, j], e = hkBp[i + 1, j + 1], f = hkBp[i, j + 1], m = (a + b + e + f) * 0.25f, n = Vector3.Cross(e - a, f - b);
                    if (Vector3.Dot(n, m - c) < 0f)
                        n = -n;
                    if (Vector3.Dot(n, m - pvCam) < 0f)
                        HkPut(a, b, e, f, hkBc[i, j], hkBc[i + 1, j], hkBc[i + 1, j + 1], hkBc[i, j + 1]);
                }
            HkEnd();
        }

        /// Arches of it thrown off the ball and falling back in.
        void HkArches(Vector3 c, float R, float t, int n, float wild)
        {
            for (int i = 0; i < n; i++)
            {
                float cyc = t * (0.55f + 0.2f * VbRand(i + 5)) + VbRand(i + 9) * 5f, ph = cyc - Mathf.Floor(cyc);
                int s = Mathf.FloorToInt(cyc) * 16 + i;
                float g = MathX.Tau * VbRand(s + 40) + t * 0.7f, z = -0.35f + 1.2f * VbRand(s + 50), q = Mathf.Sqrt(Mathf.Max(0.05f, 1f - z * z)), high = (0.3f + 0.35f * VbRand(s + 60)) * wild * Mathf.Sin(MathX.Pi * ph), span = 0.9f + 0.7f * VbRand(s + 70);
                var a = new Vector3(q * Mathf.Cos(g), q * Mathf.Sin(g), z);
                var b = new Vector3(-Mathf.Sin(g), Mathf.Cos(g), 0.7f * (VbRand(s + 80) - 0.5f)).normalized;
                float from = VbS(ph, 0.45f, 1f), to = VbS(ph, 0f, 0.6f);
                if (to - from < 0.03f)
                    continue;
                VbTube(x => { float u = Mathf.Lerp(from, to, x), v = span * (u - 0.5f); return c + (a * Mathf.Cos(v) + b * Mathf.Sin(v)).normalized * (R * (0.96f + high * Mathf.Sin(MathX.Pi * u))); },
                    x => R * 0.062f * (0.55f + 0.45f * Mathf.Sin(x * 9f + t * 8f)) * Mathf.Sin(MathX.Pi * Mathf.Clamp01(0.08f + 0.84f * x)) + 0.8f, 16, 7, VbDeep, VbMid.Mix(VbHot, 0.25f));
            }
            for (int i = 0; i < 14; i++)  // gobs going round it
            {
                float g = i * 2.4f + t * (1.5f + 0.5f * VbRand(i + 3)), z = 0.8f * (VbRand(i + 4) - 0.4f), r = R * (1.22f + 0.2f * VbRand(i + 6) + 0.05f * Mathf.Sin(t * 3f + i));
                float size = R * (0.022f + 0.05f * VbRand(i + 8) * VbRand(i + 8));
                Func<float, Vector3> at = x => c + new Vector3(Mathf.Cos(g - 0.22f * x), Mathf.Sin(g - 0.22f * x), z) * r;
                VbTube(at, x => size * (1f - 0.9f * x), 5, 6, VbDeep, VbMid.Mix(VbHot, 0.3f));
                VbBall(at(0f), size * 1.05f, VbMid.Mix(VbHot, 0.25f));
            }
        }

        void HkBurstFloor(HkCast c, float el)
        {
            float k = VbS(el, 0.5f, 2f);
            HkPool(c.P.Disp, 62f * k, 3, el);
            for (int i = 0; i < 3 && k > 0.5f; i++)
            {
                float q = Mathf.Repeat(el * 0.9f + i / 3f, 1f);
                Arc(c.P.Disp, 46f * q * k, 1.8f * (1f - q), VbHot.WithAlpha(0.5f * (1f - q)), 28);
            }
        }

        void HkBurstAir(HkCast c, Vector3 ball, float el, bool glow)
        {
            bool hold = Game.HarvestHolding(c.P);
            float heat = hold ? Mathf.Clamp01((el - Game.HarvestRip) / Mathf.Max(0.1f, c.P.HarvestHold)) : 0.15f, beat = hold ? HkBeat(el) : 0.3f * Mathf.Max(0f, Mathf.Sin(el * 16f)), R = c.R * (1f + 0.07f * beat);
            if (glow)
            {
                VbPuff(ball, R * 1.5f, VbGlowC.WithAlpha(0.14f + 0.16f * beat + 0.1f * heat));
                return;
            }
            HkLiquid(ball, R, el, heat * 0.6f + 0.4f * beat, Vector3.forward, 1f - 0.05f * beat);
            HkArches(ball, R, el, 7, 1f + 0.5f * heat);
            for (int i = 0; i < 7; i++)  // it can't hold it all: strings running off its underside
            {
                float cyc = el * (0.8f + 0.5f * VbRand(i + 21)) + VbRand(i + 22), ph = cyc - Mathf.Floor(cyc), g = 2.4f * i + Mathf.Floor(cyc) * 1.7f, r = R * 0.62f * VbRand(i + 23 + (int)cyc);
                var top = ball + new Vector3(r * Mathf.Cos(g), r * Mathf.Sin(g), -Mathf.Sqrt(Mathf.Max(0f, R * R - r * r)) * 0.9f);
                float fall = (top.z - 2f) * ph * ph;
                if (R < 20f)
                    continue;
                VbTube(x => top + new Vector3(0f, 0f, -Mathf.Lerp(Mathf.Max(0f, fall - 26f), fall, x)), x => 0.8f + 2.6f * x * x, 6, 6, VbDeep, VbMid);
                VbBall(top + new Vector3(0f, 0f, -fall), 3.2f, VbMid);
            }
        }

        void HkLayBurst(HkThrown b)
        {
            var fx = b.Fx;
            var s = b.Show;
            float R = Game.HarvestRadius(fx.Radius), ballR = Game.HarvestBallR(fx.Radius), land = Game.HarvestThrowT, over = land + 4.5f;
            Vector3 c = HkV(fx.Pos2, 0f);
            VbAdd(s.Floor, 0f, land, glow => { float p = vbT / land; HkMark(fx.Pos2, R, vbT, 1f); HkPool(fx.Pos, 62f * (1f - p), 3, vbT); Circle(VbXY(HkFly(fx, p)), ballR * (0.5f + 0.4f * p), new Rgba(0f, 0f, 0f, 0.35f), 24); });
            VbAdd(s.Air, 0f, land, glow =>
            {
                float p = vbT / land;
                Vector3 at = HkFly(fx, p), go = (HkFly(fx, p + 0.01f) - HkFly(fx, p - 0.01f)).normalized;
                if (glow) { VbPuff(at, ballR * 1.6f, VbGlowC.WithAlpha(0.34f)); return; }
                for (int i = 0; i < 9; i++)  // it streams out behind
                {
                    float g = i * 2.4f, off = ballR * (0.25f + 0.5f * VbRand(i + 2)), l = 0.2f + 0.16f * VbRand(i + 7);
                    Vector3 sx = new Vector3(-go.y, go.x, 0f).normalized, sy = Vector3.Cross(go, sx), o = sx * (off * Mathf.Cos(g)) + sy * (off * Mathf.Sin(g));
                    VbTube(x => HkFly(fx, Mathf.Max(0f, p - l * x)) + o * (1f - 0.35f * x) + (sx * Mathf.Sin(x * 7f - vbT * 30f + i) + sy * Mathf.Cos(x * 6f - vbT * 26f)) * (9f * x), x => ballR * 0.2f * Mathf.Pow(1f - x, 0.8f) + 0.3f, 14, 7, VbDeep, VbMid);
                }
                HkLiquid(at, ballR, vbT * 2.5f + 3f, 0.8f, go, 1f + 0.28f * Mathf.Sin(MathX.Pi * Mathf.Min(1f, p * 1.3f)));
                HkArches(at, ballR, vbT * 2f + 3f, 4, 0.9f);
            });
            for (int i = 0; i < 70; i++)
            {
                float p = (i + 0.5f) / 70f, g = i * 2.4f;
                VbDropAt(land * p, HkFly(fx, p) + VbV(ballR * 0.7f * Mathf.Cos(g), ballR * 0.7f * Mathf.Sin(g), ballR * 0.4f * VbN(i, 1)), VbV(70f * VbN(i, 2), 70f * VbN(i, 3), 90f * VbR(i, 4)), 1.8f + 3.6f * VbR(i, 5) * VbR(i, 6));
            }
            // it lands
            VbAdd(s.Floor, land, over, glow =>
            {
                float a = vbT - land, dry = 1f - VbS(vbT, over - 1.1f, over);
                for (int i = 0; i < 26; i++)  // flung out past the pool, in streaks
                {
                    float g = MathX.Tau * (i + 0.7f * VbRand(i + 90)) / 26f, l = R * (0.72f + 0.26f * VbRand(i + 91)) * KnUp(a / 0.35f), w = (4f + 7f * VbRand(i + 92)) * dry;
                    V2 d = V2.FromAngle(g), tip = fx.Pos2 + d * l;
                    SetColor(VbFloorC.Mix(VbMid, 0.1f));
                    Tri(fx.Pos2 + d * (l * 0.45f) - d.Orthogonal() * w, fx.Pos2 + d * (l * 0.45f) + d.Orthogonal() * w, tip);
                    Circle(tip, w * 0.75f, VbFloorC.Mix(VbMid, 0.1f), 12);
                    if (i % 2 == 0)
                        Circle(tip + d * (w * 2.4f), w * 0.4f, VbFloorC.Mix(VbMid, 0.1f), 9);
                }
                HkPool(fx.Pos2, R * 0.72f * KnUp(a / 0.42f) * (0.55f + 0.45f * dry) * (dry > 0.02f ? Mathf.Min(1f, dry * 3f) : 0f), s.Seed, vbT);
                for (int i = 0; i < 5; i++)  // rings running through it
                {
                    float q = (a - 0.5f - i * 0.32f) / 1.1f;
                    if (q > 0f && q < 1f)
                        Arc(fx.Pos2, R * 0.6f * q, 4f * (1f - q), VbHot.Mix(VbPale, 0.2f).WithAlpha(0.6f * (1f - q)), 48);
                }
            });
            VbAdd(s.Air, land, land + 0.9f, glow => HkSurge(c, R, land, glow));
            VbAddFlash(land, c + VbV(0f, 0f, 40f), R * 0.62f);
            VbAddRipple(land, c, R * 0.9f);
            VbAddCrown(land, c, R * 0.3f, 120f);
            VbAddCrown(land + 0.07f, c, R * 0.52f, 84f);
            VbAdd(s.Air, land + 0.16f, land + 0.95f, glow =>  // the column that stands up after it
            {
                float u = (vbT - land - 0.16f) / 0.79f, h = 170f * Mathf.Sin(MathX.Pi * Mathf.Pow(u, 0.7f));
                if (h < 2f) return;
                if (glow) { VbPuff(c + VbV(0f, 0f, h * 0.7f), 34f, VbGlowC.WithAlpha(0.3f)); return; }
                VbTube(x => c + VbV(5f * Mathf.Sin(x * 7f + vbT * 9f), 5f * Mathf.Cos(x * 6f + vbT * 8f), h * x - 2f), x => (34f * Mathf.Pow(1f - x, 2.2f) + 7f) * (1f - 0.5f * u) * (1f + 0.14f * Mathf.Sin(x * 15f - vbT * 24f)), 18, 11, VbDeep, VbMid);
                VbBall(c + VbV(5f * Mathf.Sin(7f + vbT * 9f), 5f * Mathf.Cos(6f + vbT * 8f), h + 6f), 13f * (1f - 0.4f * u), VbMid);
            });
            VbSpray(land, c + VbV(0f, 0f, 20f), 150, R * 0.95f, 420f);
            VbSpray(land + 0.05f, c + VbV(0f, 0f, 20f), 90, R * 0.5f, 560f);
            for (int i = 0; i < 7; i++)
            {
                V2 d = V2.FromAngle(i * MathX.Tau / 7f + 0.4f) * (R * (0.55f + 0.2f * VbR(i, 8)));
                VbAddCrown(land + 0.5f + 0.25f * VbR(i, 9), c + VbV(d.X, d.Y), 9f, 20f);
            }
        }

        const int HkSg = 192, HkSv = 9;
        static readonly Vector3[,] hkSp = new Vector3[HkSg + 1, HkSv + 1];
        static readonly Color[,] hkSc = new Color[HkSg + 1, HkSv + 1];

        /// The wave it rolls out as, curling over outward, to the edge of the blast.
        void HkSurge(Vector3 c, float R, float from, bool glow)
        {
            float u = (vbT - from) / 0.72f;
            if (u <= 0f || u >= 1f)
                return;
            float r = R * (0.16f + 0.86f * (1f - (1f - u) * (1f - u))), high = 84f * VbS(u, 0f, 0.14f) * (1f - 0.55f * VbS(u, 0.3f, 0.8f)) * (1f - VbS(u, 0.8f, 1f)), curl = 0.35f + 0.9f * u, t = vbT;
            if (high < 1f)
                return;
            if (glow)
            {
                for (int i = 0; i < 20; i++)
                    VbPuff(c + new Vector3(Mathf.Cos(i * MathX.Tau / 20f) * r, Mathf.Sin(i * MathX.Tau / 20f) * r, high * 0.6f), 30f, VbGlowC.WithAlpha(0.16f * (1f - u)));
                return;
            }
            Func<int, float, Vector3> at = (i, v) =>
            {
                float g = MathX.Tau * (i % HkSg) / HkSg, x = Mathf.Cos(g), y = Mathf.Sin(g), k = 0.6f + 0.7f * BwNoise(20f + 4f * x, 20f + 4f * y + t * 1.5f) + 0.25f * (BwNoise(20f + 13f * x, 20f + 13f * y) - 0.5f), jag = BwNoise((i % HkSg) * 64f / HkSg + 7f, 3f + t * 6f), h = high * k * (1f + (v > 0.5f ? 1.5f * (jag - 0.42f) * (v - 0.5f) * 2f : 0f)), o, z;
                if (v < 0.5f) { float q = v / 0.5f; o = Mathf.Lerp(-40f * Mathf.Min(1f, r / 90f), 0f, q); z = h * q * q * (1.9f - 0.9f * q); }
                else { float q = (v - 0.5f) / 0.5f * (1.1f + 1.3f * curl); o = 0.5f * h * Mathf.Sin(q); z = h * (1f - 0.45f * (1f - Mathf.Cos(q))); }
                o += r + 26f * (jag - 0.5f) * v * v + 22f * (BwNoise(20f + 6f * x, 40f + 6f * y) - 0.5f);
                return c + new Vector3(x * o, y * o, z);
            };
            for (int i = 0; i <= HkSg; i++)
                for (int j = 0; j <= HkSv; j++)
                    hkSp[i, j] = at(i, j / (float)HkSv);
            for (int i = 0; i <= HkSg; i++)
                for (int j = 0; j <= HkSv; j++)
                {
                    int i0 = (i + HkSg - 1) % HkSg, i1 = (i + 1) % HkSg, j0 = Math.Max(0, j - 1), j1 = Math.Min(HkSv, j + 1);
                    Vector3 p = hkSp[i, j], n = Vector3.Cross(hkSp[i1, j] - hkSp[i0, j], hkSp[i, j1] - hkSp[i, j0]).normalized;
                    if (Vector3.Dot(n, p - pvCam) > 0f)
                        n = -n;
                    float v = j / (float)HkSv, k = 0.5f * BwNoise(i * 64f / HkSg, v * 2.2f - t * 5f) + 0.5f * BwNoise(i * 128f / HkSg, v * 3f - t * 8f);
                    Rgba col = VbMid.Mix(VbDeep, Mathf.Clamp01(2.15f - 3.7f * k + 0.35f * (1f - v))).Mix(VbHot, 0.55f * VbS(k, 0.6f, 0.8f) + 0.6f * VbS(v, 0.8f, 1f));
                    hkSc[i, j] = HkInk((n + new Vector3(0.9f * (k - 0.5f), 0.9f * (k - 0.5f), 0f)).normalized, VbDeep, col, 0.25f, 0.6f);
                }
            HkBegin(c + VbV(0f, 0f, 10f), true);
            for (int i = 0; i < HkSg; i++)
                for (int j = 0; j < HkSv; j++)
                    HkPut(hkSp[i, j], hkSp[i + 1, j], hkSp[i + 1, j + 1], hkSp[i, j + 1], hkSc[i, j], hkSc[i + 1, j], hkSc[i + 1, j + 1], hkSc[i, j + 1]);
            HkEnd();
            for (int i = 0; i < HkSg; i++)  // spray off its lip
            {
                float w = 1.6f + 4.4f * VbRand(i + 31) * VbRand(i + 32);
                VbBall(hkSp[i, HkSv] + new Vector3(4f * Mathf.Sin(t * 21f + i), 4f * Mathf.Cos(t * 17f + i * 2f), 4f * VbRand(i + 33)), w * (1f - 0.5f * u), VbMid.Mix(VbHot, 0.3f + 0.6f * VbRand(i + 34)));
            }
        }

        // === Blood Rose ===================================================================================================================

        const int HkPu = 8, HkPv = 9, HkPn = 14;
        static readonly float[] hkPr = new float[HkPn + 1], hkPz = new float[HkPn + 1];
        static readonly Vector3[,] hkPp = new Vector3[HkPu + 1, HkPv + 1];
        static readonly Color[,] hkPc = new Color[HkPu + 1, HkPv + 1];

        /// A petal's edge drawn flat on the floor: `u` -1 to 1 from its foot round its tip and back.
        static V2 HkLeaf(V2 c, float g, float len, float half, float u)
        {
            float v = 1f - Mathf.Abs(u), w = Mathf.Pow(Mathf.Sin(MathX.Pi * Mathf.Clamp01(1f - Mathf.Pow(1f - 0.5f * v, 1f))), 0.8f) * (1f - 0.15f * v), along = Mathf.Sin(MathX.Pi * 0.5f * v);
            return c + V2.FromAngle(g) * (len * along) + V2.FromAngle(g).Orthogonal() * (Mathf.Sign(u) * half * len * Mathf.Sin(MathX.Pi * Mathf.Pow(1f - v, 0.75f)) * 0.75f);
        }

        /// One petal of a flower with its foot at `foot` (X, Y, Z: the flower's own axes), out the way `g`: `len` long, `wide` across at most, climbing from the angle
        /// `a0` at its foot to `a1` at its tip (0 flat out, half a turn: back over the middle), its lip rolled out by `lip`. Its faces go to HkPut.
        void HkPetal(Vector3 foot, Vector3 X, Vector3 Y, Vector3 Z, float g, float len, float wide, float a0, float a1, float lip, float from, int seed, float lit)
        {
            if (len < 2f || wide < 1f)
                return;
            float rho = from, z = 0f, step = len / HkPn;
            for (int j = 0; j <= HkPn; j++)
            {
                if (j > 0)
                {
                    float m = (j - 0.5f) / HkPn, a = Mathf.Lerp(a0, a1, m) - lip * VbS(m, 0.66f, 1f);
                    rho += step * Mathf.Cos(a);
                    z += step * Mathf.Sin(a);
                }
                hkPr[j] = rho; hkPz[j] = z;
            }
            Vector3 o = X * Mathf.Cos(g) + Y * Mathf.Sin(g), s = Y * Mathf.Cos(g) - X * Mathf.Sin(g);
            for (int i = 0; i <= HkPu; i++)
                for (int j = 0; j <= HkPv; j++)
                {
                    float u = 2f * i / HkPu - 1f, v = j / (float)HkPv * (1f - 0.34f * Mathf.Pow(Mathf.Abs(u), 2.4f)), x = Mathf.Min(HkPn - 0.001f, v * HkPn);
                    int n = (int)x;
                    float r0 = Mathf.Lerp(hkPr[n], hkPr[n + 1], x - n), z0 = Mathf.Lerp(hkPz[n], hkPz[n + 1], x - n), w = wide * 0.5f * Mathf.Pow(Mathf.Sin(MathX.Pi * Mathf.Clamp01(0.07f + 0.6f * v)), 0.85f);
                    float bend = Mathf.Max(wide * 0.42f, Mathf.Abs(r0)), q = w * u / bend, wave = 0.03f * len * v * v * Mathf.Sin(u * 4.5f + seed * 1.7f);
                    hkPp[i, j] = foot + o * (r0 - bend * (1f - Mathf.Cos(q)) + wave + 0.05f * len * u * u * v) + s * (bend * Mathf.Sin(q)) + Z * (z0 + wave * 0.7f - 0.03f * len * u * u * v);
                }
            for (int i = 0; i <= HkPu; i++)
                for (int j = 0; j <= HkPv; j++)
                {
                    int i0 = Math.Max(0, i - 1), i1 = Math.Min(HkPu, i + 1), j0 = Math.Max(0, j - 1), j1 = Math.Min(HkPv, j + 1);
                    Vector3 p = hkPp[i, j], n = Vector3.Cross(hkPp[i1, j] - hkPp[i0, j], hkPp[i, j1] - hkPp[i, j0]).normalized;
                    if (Vector3.Dot(n, p - pvCam) > 0f)
                        n = -n;
                    float v = j / (float)HkPv, u = Mathf.Abs(2f * i / HkPu - 1f), rim = Mathf.Max(VbS(v, 0.84f, 1f), 0.55f * VbS(u, 0.72f, 1f) * VbS(v, 0.3f, 0.7f)), vein = 0.10f * Mathf.Sin(i * 3.1f + v * 2f);
                    Rgba col = VbDeep.Mix(VbMid, Mathf.Clamp01(0.02f + 0.98f * v * v + vein)).Mix(VbHot, Mathf.Clamp(0.42f * rim + lit * v * v * 0.3f, -0.4f, 0.8f));
                    hkPc[i, j] = HkInk(n, VbDeep.Mix(VbBlack, 0.35f), col, 0.1f, 0.12f);
                }
            for (int i = 0; i < HkPu; i++)
                for (int j = 0; j < HkPv; j++)
                    HkPut(hkPp[i, j], hkPp[i + 1, j], hkPp[i + 1, j + 1], hkPp[i, j + 1], hkPc[i, j], hkPc[i + 1, j], hkPc[i + 1, j + 1], hkPc[i, j + 1]);
        }

        static readonly int[] HkRows = { 3, 4, 5, 6, 7 };

        /// The rose, `R` px: row on row of petals round a tight heart. `full` 0 to 1: how many of them it has; `open`: how far the outer ones have let go.
        void HkFlower(Vector3 c, float R, float turn, Vector3 Z, float full, float open, float lit)
        {
            if (R < 3f)
                return;
            Vector3 X = Vector3.Cross(Vector3.up, Z).normalized, Y = Vector3.Cross(Z, X);
            Vector3 foot = c - Z * (R * 0.92f);
            HkBegin(c, false);
            int no = 0, all = 25;
            for (int k = 0; k < HkRows.Length; k++)
                for (int i = 0; i < HkRows[k]; i++, no++)
                {
                    float grown = Mathf.Clamp01(full * (all + 3f) - no) ;
                    if (grown <= 0f)
                        continue;
                    grown = VbSpring(grown);
                    float q = k / 4f, loose = open * (0.25f + 0.75f * q), g = turn + i * MathX.Tau / HkRows[k] + k * 0.9f;
                    float a0 = Mathf.Lerp(1.35f, 0.18f, q), a1 = Mathf.Lerp(1.95f, 2.05f, q) - 0.95f * loose, len = R * Mathf.Lerp(1.72f, 2.0f, q), wide = R * Mathf.Lerp(0.72f, 1.5f, q);
                    HkPetal(foot + Z * (R * 0.16f * (1f - q)), X, Y, Z, g, len * (0.4f + 0.6f * grown), wide * grown, a0, a1, 0.55f + 0.9f * q + 0.5f * loose, R * 0.05f, no, lit);
                }
            for (int i = 0; i < 5; i++)  // the dark leaves it sits in
                HkPetal(foot - Z * (R * 0.04f), X, Y, Z, turn + 0.4f + i * MathX.Tau / 5f, R * 0.95f, R * 0.42f, 0.05f, 0.9f, 1.1f, R * 0.03f, 50 + i, -1.2f);
            HkEnd();
        }

        /// A single petal adrift at `p`, tumbling.
        void HkAdrift(Vector3 p, float size, float tumble, float seed)
        {
            float a = tumble, b = 0.7f * tumble + seed;
            Vector3 x = new Vector3(Mathf.Cos(b), Mathf.Sin(b), 0.5f * Mathf.Sin(a)).normalized, y = Vector3.Cross(new Vector3(0.6f * Mathf.Sin(a), 0.6f * Mathf.Cos(a), 1f), x).normalized, n = Vector3.Cross(x, y);
            if (Vector3.Dot(n, p - pvCam) > 0f)
                n = -n;
            Vector3 cup = n * (-0.28f * size);
            Color lo = VbInk(n, VbDeep, VbMid.Mix(VbDeep, 0.45f), 0.4f), hi = VbInk((n + x * 0.3f).normalized, VbDeep, VbMid.Mix(VbHot, 0.15f), 0.35f), lip = VbInk(n, VbMid, VbMid.Mix(VbHot, 0.6f), 0.2f);
            EfSliceAt(VbXY(p));
            Vector3 f = p - x * size, l = p + y * (size * 0.68f) - cup, r = p - y * (size * 0.68f) - cup, m = p + cup * 0.3f, tl = p + x * (size * 0.85f) + y * (size * 0.5f) - cup, tr = p + x * (size * 0.85f) - y * (size * 0.5f) - cup, t = p + x * (size * 0.98f) - cup * 0.5f;
            EfQuadCam(EfCam(VbOver(f)), EfCam(VbOver(l)), EfCam(VbOver(m)), EfCam(VbOver(r)), lo, hi, lo, hi);
            EfQuadCam(EfCam(VbOver(m)), EfCam(VbOver(l)), EfCam(VbOver(tl)), EfCam(VbOver(t)), lo, hi, lip, lip);
            EfQuadCam(EfCam(VbOver(m)), EfCam(VbOver(r)), EfCam(VbOver(tr)), EfCam(VbOver(t)), lo, hi, lip, lip);
        }

        /// A thorned stem along `at`, from `a` to `b` of it.
        void HkStem(Func<float, Vector3> at, float a, float b, float r, float gap, int seed)
        {
            if (b - a < 0.01f)
                return;
            VbTube(z => at(Mathf.Lerp(a, b, z)), z => r * (0.8f + 0.2f * Mathf.Sin(z * 31f)) * Mathf.Min(1f, 0.15f + 7f * (1f - z)), 25, 6, VbDeep.Mix(VbBlack, 0.3f), VbMid.Mix(VbDeep, 0.35f));
            int k = 0;
            for (float u = gap * 0.5f; u < 1f; u += gap, k++)
            {
                float grown = Mathf.Clamp01((b - u) / 0.12f);
                if (u < a || grown <= 0f)
                    continue;
                Vector3 p = at(u), d = (at(u + 0.01f) - p).normalized, s = Vector3.Cross(d, Vector3.forward);
                s = s.sqrMagnitude < 0.01f ? Vector3.right : s.normalized;
                float g = k * 2.3f + seed;
                Vector3 o = s * Mathf.Cos(g) + Vector3.Cross(s, d) * Mathf.Sin(g);
                VbTube(z => p + (o * (4.4f * r * z) - d * (1.6f * r * z * z)) * grown, z => 0.85f * r * (1f - z) + 0.05f, 3, 5, VbDeep, VbMid.Mix(VbHot, 0.3f));
            }
        }

        void HkVine(HkCast c, Enemy e, Vector3 ball, float el, bool glow)
        {
            float start = HkStart(c.P, e), a = el - start, w = HkWide(e), reach = VbS(a, 0f, 0.3f) * (1f - VbS(a, 1.12f, 1.5f));
            if (reach < 0.01f)
                return;
            Vector3 to = HkV(e.Disp, 24f * w), mid = HkSag(to, ball, e.Id, 0.3f * el), from = ball + (mid - ball).normalized * (c.R * 0.8f);
            Vector3 dir = (to - from).normalized, sx = new Vector3(-dir.y, dir.x, 0f).normalized, sy = Vector3.Cross(dir, sx);
            float len = (to - from).magnitude;
            Func<float, Vector3> at = u => HkBez(from, mid, to, u) + (sx * Mathf.Sin(u * len * 0.03f + e.Id) + sy * Mathf.Cos(u * len * 0.03f + e.Id)) * (7f * Mathf.Sin(MathX.Pi * u));
            if (glow)
            {
                if (reach > 0.95f)
                    VbPuff(to, 22f * w, VbGlowC.WithAlpha(0.4f));
                return;
            }
            HkStem(at, 0f, reach, 2.1f * w, Mathf.Clamp(26f / len, 0.05f, 0.2f), e.Id);
            EfAir();
            for (int i = 0; i < 16; i++)  // what it drinks: petals, up the stem
            {
                float q = (a - 0.32f - i * 0.05f) / (0.48f + 0.12f * VbRand(e.Id * 13 + i));
                if (q <= 0f || q >= 1f)
                    continue;
                float u = 1f - q * q * (3f - 2f * q), g = i * 2.4f + q * 9f;
                HkAdrift(at(u) + (sx * Mathf.Cos(g) + sy * Mathf.Sin(g)) * (11f * w * Mathf.Sin(MathX.Pi * Mathf.Clamp01(q + 0.1f))), (5.2f + 3f * VbRand(i + e.Id)) * w * Mathf.Min(1f, 5f * q), el * 9f + i, i);
            }
            EfEnd();
            float bloom = VbSpring((a - 0.26f) / 0.18f) * (1f - VbS(a, 1.05f, 1.2f));
            if (bloom > 0.03f)  // where it bit, a flower opens
            {
                HkBegin(to + VbV(0f, 0f, 6f), false);
                Vector3 Z = (from - to + VbV(0f, 0f, 60f)).normalized, X = Vector3.Cross(Vector3.up, Z).normalized, Y = Vector3.Cross(Z, X);
                for (int i = 0; i < 9; i++)
                    HkPetal(to + Z * 3f, X, Y, Z, i * 2.2f, (i < 5 ? 17f : 12f) * w * bloom, 14f * w * bloom, i < 5 ? 0.2f : 0.7f, i < 5 ? 0.9f : 1.6f, 0.8f, 1f, i, 0.4f);
                HkEnd();
            }
        }

        void HkRoseFloor(HkCast c, float el)
        {
            float k = VbS(el, 0.2f, 1.6f);
            for (int ring = 0; ring < 2; ring++)  // roots out of the floor round him
                for (int i = 0; i < 9; i++)
                {
                    float g = i * MathX.Tau / 9f + 0.5f * ring, l = (54f + 22f * VbRand(i + 9 * ring)) * k;
                    V2 was = c.P.Disp;
                    for (int j = 1; j <= 8; j++)
                    {
                        float u = j / 8f;
                        V2 now = c.P.Disp + V2.FromAngle(g + 0.5f * Mathf.Sin(u * 4f + i) * u) * (l * u);
                        Line(was, now, (ring == 0 ? 6f : 3f) * (1.1f - u), ring == 0 ? VbFloorC.Mix(VbBlack, 0.5f) : VbMid.Mix(VbDeep, 0.3f));
                        was = now;
                    }
                }
        }

        void HkRoseAir(HkCast c, Vector3 ball, float el, bool glow)
        {
            var p = c.P;
            bool hold = Game.HarvestHolding(p);
            float heat = hold ? Mathf.Clamp01((el - Game.HarvestRip) / Mathf.Max(0.1f, p.HarvestHold)) : 0f, beat = hold ? HkBeat(el) : 0f, R = c.R * (1f + 0.035f * beat), full = VbS(el, 0.15f, Game.HarvestRip - 0.1f);
            if (glow)
            {
                VbPuff(ball + VbV(0f, 0f, R * 0.35f), R * 1.25f, VbGlowC.WithAlpha(0.1f + 0.2f * beat + 0.14f * heat));
                return;
            }
            for (int i = 0; i < 3; i++)  // its stems, up out of his hands
            {
                float g = i * MathX.Tau / 3f + 0.4f * el;
                Vector3 foot = HkV(p.Disp, 34f), top = ball - VbV(0f, 0f, R * 0.86f);
                HkStem(u => Vector3.Lerp(foot, top, u) + VbV(Mathf.Cos(g + 4f * u), Mathf.Sin(g + 4f * u)) * (11f * Mathf.Sin(MathX.Pi * (0.15f + 0.85f * u))), 0f, VbS(el, 0f, 0.35f), 2.4f, 0.24f, i);
            }
            HkFlower(ball, R, el * 0.35f, (Vector3.forward + VbV(0.1f * Mathf.Sin(el * 1.1f), 0.22f + 0.06f * Mathf.Cos(el * 1.3f))).normalized, full, 0.25f + 0.1f * beat + 0.55f * heat, 0.25f * beat + 0.5f * heat);
            EfAir();
            for (int i = 0; i < 22; i++)  // loose ones falling from it, and some whirled round it
            {
                float cyc = el * (0.3f + 0.12f * VbRand(i + 61)) + VbRand(i + 62), ph = cyc - Mathf.Floor(cyc), g = i * 2.4f + el * 1.1f;
                if (el < 0.7f)
                    break;
                Vector3 at = i % 2 == 0 ? ball + VbV(Mathf.Cos(g), Mathf.Sin(g)) * (R * (1.05f + 0.35f * ph)) + VbV(8f * Mathf.Sin(el * 3f + i), 0f, R * 0.3f - (ball.z + R * 0.3f) * ph)
                    : ball + VbV(Mathf.Cos(g * 1.3f), Mathf.Sin(g * 1.3f), 0.5f * Mathf.Sin(i * 1.9f)) * (R * (1.25f + 0.1f * Mathf.Sin(el + i)));
                HkAdrift(at, (6f + 3f * VbRand(i + 63)) * Mathf.Min(1f, i % 2 == 0 ? 8f * ph * (1.02f - ph) + 0.05f : 1f), el * 3.4f + i, i);
            }
            EfEnd();
        }

        void HkLayRose(HkThrown b)
        {
            var fx = b.Fx;
            var s = b.Show;
            float R = Game.HarvestRadius(fx.Radius), ballR = Game.HarvestBallR(fx.Radius), land = Game.HarvestThrowT, over = land + 4.5f;
            Vector3 c = HkV(fx.Pos2, 0f);
            VbAdd(s.Floor, 0f, land, glow => { float p = vbT / land; HkMark(fx.Pos2, R, vbT, 1f); Circle(VbXY(HkFly(fx, p)), ballR * (0.5f + 0.4f * p), new Rgba(0f, 0f, 0f, 0.35f), 24); });
            VbAdd(s.Air, 0f, land, glow =>
            {
                float p = vbT / land;
                Vector3 at = HkFly(fx, p), go = (HkFly(fx, p + 0.01f) - HkFly(fx, p - 0.01f)).normalized;
                if (glow) { VbPuff(at, ballR * 1.4f, VbGlowC.WithAlpha(0.3f)); return; }
                HkFlower(at, ballR * (1f - 0.12f * p), 0.35f * 3f + vbT * 13f, Vector3.Lerp(Vector3.forward, go, VbS(p, 0f, 0.35f) * 0.9f).normalized, 1f, 0.25f * (1f - p), 0.6f);
            });
            for (int i = 0; i < 90; i++)  // shed as it flies
            {
                float p = (i + 0.5f) / 90f, g = i * 2.4f;
                b.Loose.Add(new HkLoose { T = land * p, Life = 0.9f + 0.7f * VbR(i, 1), Size = 6f + 5f * VbR(i, 2), Seed = i, P = HkFly(fx, p) + VbV(Mathf.Cos(g), Mathf.Sin(g)) * (ballR * 0.75f), V = VbV(70f * Mathf.Cos(g), 70f * Mathf.Sin(g), 30f * VbN(i, 3)) });
            }
            for (int i = 0; i < 150; i++)  // thrown up as it opens
            {
                float g = i * 2.4f, v = R * (0.3f + 1.1f * VbR(i, 4));
                b.Loose.Add(new HkLoose { T = land + 0.1f + 0.25f * VbR(i, 5), Life = 2f + 2f * VbR(i, 6), Size = 7f + 7f * VbR(i, 7), Seed = i + 100, P = c + VbV(Mathf.Cos(g), Mathf.Sin(g)) * (R * 0.25f * VbR(i, 8)) + VbV(0f, 0f, 20f), V = VbV(Mathf.Cos(g) * v, Mathf.Sin(g) * v, 260f + 330f * VbR(i, 9)) });
            }
            VbAdd(s.Air, 0f, over, glow => { if (!glow) HkLooseAir(b); });
            VbAdd(s.Floor, land, over, glow =>
            {
                float a = vbT - land, dry = 1f - VbS(vbT, over - 1.1f, over);
                for (int row = 2; row >= 0; row--)  // the flower pressed into the floor
                {
                    int n = row == 2 ? 9 : row == 1 ? 7 : 5;
                    float len = R * (row == 2 ? 0.88f : row == 1 ? 0.6f : 0.35f) * KnUp((a - 0.05f) / 0.35f) * (0.6f + 0.4f * dry), half = (row == 2 ? 0.44f : row == 1 ? 0.56f : 0.75f) * dry;
                    for (int i = 0; i < n; i++)
                        for (int lay = 0; lay < 3; lay++)
                        {
                            float g = i * MathX.Tau / n + row * 0.45f, k = lay == 0 ? 1f : lay == 1 ? 0.985f : 0.93f;
                            SetColor(lay == 0 ? VbFloorC.Mix(VbBlack, 0.6f) : lay == 1 ? VbFloorC.Mix(VbMid, 0.4f) : VbFloorC.Mix(VbBlack, 0.02f + 0.16f * (2 - row)));
                            V2 m = fx.Pos2 + V2.FromAngle(g) * (len * 0.5f), was = HkLeaf(fx.Pos2, g, len * k, half * k, -1f);
                            for (int j = 1; j <= 22; j++)
                            {
                                V2 now = HkLeaf(fx.Pos2, g, len * k, half * k, j / 11f - 1f);
                                Tri(m, was, now);
                                was = now;
                            }
                        }
                }
            });
            VbAdd(s.Air, land, land + 1.5f, glow => HkOpen(c, R, land, s.Seed, glow));
            VbAddFlash(land, c + VbV(0f, 0f, 40f), R * 0.6f);
            VbAddFlash(land + 0.16f, c + VbV(0f, 0f, 60f), R * 0.5f);
            VbAddRipple(land, c, R * 0.98f);
            VbAddRipple(land + 0.12f, c, R * 0.7f);
            VbSpray(land, c + VbV(0f, 0f, 10f), 120, R * 0.9f, 380f);
        }

        /// The rose opening over the whole blast, `R` px: roots first, then row after row, then it wilts into the floor.
        void HkOpen(Vector3 c, float R, float from, int seed, bool glow)
        {
            float a = vbT - from, wilt = VbS(a, 0.8f, 1.45f);
            if (glow)
            {
                VbPuff(c + VbV(0f, 0f, 46f), R * 0.5f, VbGlowC.WithAlpha(0.4f * VbS(a, 0f, 0.1f) * (1f - VbS(a, 0.3f, 0.9f))));
                return;
            }
            for (int i = 0; i < 14; i++)
            {
                float g = i * MathX.Tau / 14f + 0.2f, l = R * (0.9f + 0.1f * VbRand(i + 70)), s = i % 2 == 0 ? 1f : -1f;
                HkStem(u => { float h = g + s * 0.22f * Mathf.Sin(u * 7f) * u; return c + VbV(Mathf.Cos(h) * l * u, Mathf.Sin(h) * l * u, 4f + 15f * Mathf.Abs(Mathf.Sin(u * 11f + i)) * (1f - u)); }, 0f, VbS(a, 0f, 0.16f) * (1f - wilt), 4.6f * (1f - 0.6f * wilt), 0.11f, i);
            }
            HkBegin(c + VbV(0f, 0f, 20f), true);
            for (int row = 0; row < 4; row++)
            {
                int n = row == 0 ? 4 : row == 1 ? 5 : row == 2 ? 7 : 9;
                float q = row / 3f, open = VbSpring((a - 0.05f - 0.05f * (3 - row)) / 0.34f), len = R * Mathf.Lerp(0.3f, 0.9f, q) * Mathf.Min(1f, 0.25f + open) * (1f - 0.75f * wilt), wide = R * Mathf.Lerp(0.26f, 0.52f, q) * Mathf.Min(1f, 0.3f + open) * (1f - wilt);
                if (open <= 0f || wilt >= 1f)
                    continue;
                for (int i = 0; i < n; i++)
                    HkPetal(c + VbV(0f, 0f, 3f + 7f * (3 - row)), Vector3.right, Vector3.up, Vector3.forward, i * MathX.Tau / n + row * 0.45f, len, wide, Mathf.Lerp(1.4f, Mathf.Lerp(0.95f, 0.12f, q), open) * (1f - 0.8f * wilt), Mathf.Lerp(2.5f, Mathf.Lerp(1.5f, 0.62f, q), open) * (1f - 0.85f * wilt), (0.5f + 0.6f * open) * (1f - wilt), R * 0.03f, i + row * 10 + seed, 0.7f * (1f - VbS(a, 0.2f, 0.7f)));
            }
            HkEnd();
        }

        void HkLooseAir(HkThrown b)
        {
            EfAir();
            foreach (var l in b.Loose)
            {
                float a = vbT - l.T;
                if (a <= 0f || a >= l.Life)
                    continue;
                float drag = (1f - Mathf.Exp(-2.6f * a)) / 2.6f;  // (light: it slows, then sways down)
                Vector3 p = l.P + l.V * drag + VbV(14f * Mathf.Sin(a * 2.6f + l.Seed), 10f * Mathf.Cos(a * 2.1f + l.Seed * 2f), -46f * (a - drag));
                bool down = p.z < 2f;
                p.z = Mathf.Max(2f, p.z);
                HkAdrift(p, l.Size * Mathf.Min(1f, a / 0.08f) * (1f - VbS(a, l.Life - 0.4f, l.Life)), down ? l.Seed : a * 4f + l.Seed, l.Seed);
            }
            EfEnd();
        }
    }
}
