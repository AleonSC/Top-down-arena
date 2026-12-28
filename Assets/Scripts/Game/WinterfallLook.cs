using System;
using UnityEngine;

namespace Arena
{
    /// Winterfall's look (Core/Winterfall.cs has the rules), all of it from the zone's or the effect's age, so every screen sees the same.
    ///   the throw   (WfPose) the lance whirled overhead, snow drawn up into it, and let go; a new one grows in the hands
    ///   the flight  up in an arc, over, and straight down (WfPath), growing (WfSize) as ice closes round it, two strands of frost twined
    ///               round its trail, hoops of frost left hanging, a rune closing on the spot below
    ///   the fall    (FxKind.FrostBurst 2) a shaft of light, two waves, snow thrown up, cracks racing out
    ///   standing    the lance quivering in a crown of ice, three rings of it breaking up one after another, a snowstorm winding up round it,
    ///               the time it has left running out along the rim; called back, it all strains for WfPull
    ///   the burst   (FxKind.FrostBurst 3) the crown thrown outward crystal by crystal
    ///   home        (FxKind.WinterfallBack) the lance a wheel of frost cutting back to the hand, ice breaking up in its wake, caught with a twirl
    public partial class ArenaApp
    {
        const float WfRise = 150f, WfTall = 1.5f;  // px it climbs, how much bigger it lands

        static Vector3 WfV(V2 p, float z) => new Vector3(p.X, p.Y, z);

        /// Where the hurled lance's point is, `u` through its flight: over the target at the top, then straight down.
        static Vector3 WfPath(V2 hand, V2 at, float u)
        {
            float go = FlSeg(u, 0f, 0.62f), up = u < 0.5f ? 1f - (1f - u * 2f) * (1f - u * 2f) : 1f - Mathf.Pow((u - 0.5f) * 2f, 2.6f);
            return WfV(V2.Lerp(hand, at, 1f - (1f - go) * (1f - go)), 46f * (1f - u) + WfRise * up);
        }

        static float WfSize(float u) => Mathf.Lerp(1f, WfTall, FlEio(FlSeg(u, 0.1f, 0.6f)));

        /// A hoop of frost in the air round `c`, square to `way`.
        void WfHoop(Vector3 c, Vector3 way, float r, float w, Rgba col, int n = 18)
        {
            if (w < 0.2f || col.A < 0.02f)
                return;
            way = way.normalized;
            Vector3 x = Vector3.Cross(way, Mathf.Abs(way.z) > 0.9f ? new Vector3(1f, 0f, 0f) : new Vector3(0f, 0f, 1f)).normalized, y = Vector3.Cross(way, x), p = c + x * r;
            for (int i = 1; i <= n; i++)
            {
                float a = MathX.Tau * i / n;
                Vector3 q = c + (x * Mathf.Cos(a) + y * Mathf.Sin(a)) * r;
                if (p.z > 0.5f && q.z > 0.5f)
                    EfStick(p, q, w, w, col, col);
                p = q;
            }
        }

        /// A ribbon through the air along `at` (0 its head, 1 its tail), thinning out.
        void WfRibbon(Func<float, Vector3> at, int n, float w, float a, Rgba head, Rgba tail)
        {
            Vector3 p = at(0f);
            for (int i = 1; i <= n; i++)
            {
                float u0 = (i - 1f) / n, u1 = i / (float)n;
                Vector3 q = at(u1);
                if (p.z > 0.5f && q.z > 0.5f)
                    EfStick(p, q, w * (1f - u0) + 0.3f, w * (1f - u1) + 0.3f, head.Mix(tail, u0).WithAlpha(a * (1f - u0 * u0)), head.Mix(tail, u1).WithAlpha(a * (1f - u1 * u1)));
                p = q;
            }
        }

        /// The lance by itself, its point at `tip`, along `way`, `size` as big, `roll` round itself.
        void WfLance(Vector3 tip, Vector3 way, float size, float roll, float a = 1f)
        {
            way = way.normalized;
            V2 d = new V2(way.x, way.y);
            float flat = Mathf.Max(0.06f, d.Length);
            d = d.Length > 0.001f ? d.Normalized() : new V2(1f, 0f);
            Vector3 butt = tip - way * (FlLen * size);
            if (WpLoose("FrostLance", new V2(butt.x, butt.y), d.Angle, butt.z, a, size, roll, way.z / flat))
                return;
            V2 o = Ef3D ? new V2(butt.x, butt.y) : new V2(tip.x, tip.y) - d * (FlLen * size * flat);  // (Top-down)
            FlLance(o, d, 0f, FlLen * size * Mathf.Max(0.35f, flat), 0f, a, 0f);
        }

        // --- in the hands ---

        /// The lance held while it's being hurled or caught: false when neither is going on.
        bool WfPose(Player p, float t, out FlPose m, ref object key)
        {
            m = FlIdlePose(p, t);
            var z = game.WinterfallOf(p.Id);
            float c = z != null ? Game.WinterfallAge(z) : 9f;
            if (c < Game.WfWind)  // whirled overhead, faster and faster, then tipped back
            {
                float u = c / Game.WfWind, spin = u * u * (3f - 2f * u), up = FlEo(u / 0.45f), aim = (z.Pos - p.Disp).Angle;
                m.A = aim + 0.28f + MathX.Tau * spin;
                m.Bx = Mathf.Lerp(-18f, -46f, up);
                m.Z = 34f * up;
                m.Up = 0.35f * FlEo(FlSeg(u, 0.6f, 1f));
                m.Glow = 0.5f + 1.6f * u;
                key = z;
                return true;
            }
            if (c < Game.WfWind + 0.46f)  // gone: the arms follow through, a new one grows
            {
                float u = c - Game.WfWind, grow = FlEo(FlSeg(u, 0.12f, 0.42f));
                m.Bx = Mathf.Lerp(16f, -18f, FlEio(FlSeg(u, 0.04f, 0.4f)));
                m.Z = 20f * (1f - FlEo(u / 0.3f));
                m.Len = Mathf.Max(0.02f, grow);
                m.Glow = 0.4f + 1.2f * Mathf.Sin(MathX.Pi * FlSeg(u, 0.1f, 0.46f));
                key = p;  // (its own source: FlPoseOf cuts to it, the old lance has left)
                return true;
            }
            foreach (var fx in FxOf(FxKind.WinterfallBack))
            {
                float a = fx.T - Game.WfBackTime + 0.03f;
                if (fx.Kind != FxKind.WinterfallBack || Mathf.RoundToInt(fx.Pos2.X) != p.Id || a < 0f || a > 0.42f)
                    continue;
                float u = a / 0.42f, s = 1f - (1f - u) * (1f - u);  // caught: its spin runs out round the hand
                m.A = p.Aim + 0.28f + MathX.Tau * 1.5f * (s - 1f);
                m.Bx = Mathf.Lerp(-44f, -18f, FlEio(u));
                m.Z = 14f * (1f - u);
                m.Glow = 2f - 1.6f * u;
                key = fx;
                return true;
            }
            return false;
        }

        // --- the lance out there ---

        /// From DrawArenaOver.
        void DrawWinterfalls(float t)
        {
            foreach (var z in game.Zones.Values)
                if (z.Kind == ZoneKind.Winterfall)
                {
                    float c = Game.WinterfallAge(z);
                    if (c < Game.WfLand)
                        DrawWinterfallFlight(z, c, t);
                    else
                        DrawWinterfallCrown(z, c - Game.WfLand, t);
                }
            foreach (var fx in FxOf(FxKind.WinterfallBack))
                if (fx.Kind == FxKind.WinterfallBack)
                    DrawWinterfallHome(fx, fx.T);
        }

        void DrawWinterfallFlight(Zone z, float c, float t)
        {
            Player p;
            game.Players.TryGetValue(z.Owner, out p);
            V2 home = p != null ? p.Disp : z.Origin, at = z.Pos, dir = (at - z.Origin).Length > 1f ? (at - z.Origin).Normalized() : new V2(1f, 0f), hand = z.Origin + dir * 30f;
            float R = z.Radius, u = (c - Game.WfWind) / Game.WfFlight, seen = FlEo(c / 0.25f);
            bool air = Ef3D;
            // the spot below
            EfBegin(at);
            EfDown();
            Circle(at, R, FlDeep.WithAlpha(0.2f * seen), 44);
            Arc(at, R, 2.5f, FlRim.WithAlpha(0.85f * seen), 52);
            if (u > 0f)
            {
                Arc(at, Mathf.Lerp(R, 12f, u * u), 3f, Rgba.White.WithAlpha(0.9f), 48);  // closing as it falls
                Circle(at, 10f + 16f * u, new Rgba(0f, 0.02f, 0.05f, 0.45f * u), 18);   // its shadow
            }
            EfUp();
            FlRune(at, R * 0.8f * seen, (0.35f + 0.5f * Mathf.Clamp01(u)) * seen, t * 1.1f);
            EfEnd();
            if (u <= 0f)
            {
                WfGather(home, c / Game.WfWind, t);
                return;
            }
            Vector3 tip = WfPath(hand, at, u), way = WfPath(hand, at, Mathf.Min(1f, u + 0.02f)) - WfPath(hand, at, Mathf.Max(0f, u - 0.03f));
            float size = WfSize(u);
            if (!air)
            {
                WfLance(new Vector3(tip.x, tip.y - tip.z * 0.4f, 0f), way, size * (1f + 0.3f * Mathf.Sin(MathX.Pi * u)), 0f);
                return;
            }
            Vector3 tail = way.normalized * (FlLen * size);
            Func<float, Vector3> spine = q =>  // the way its butt went, back to the hand
            {
                float v = Mathf.Max(0f, u - q);
                Vector3 w = WfPath(hand, at, Mathf.Min(1f, v + 0.02f)) - WfPath(hand, at, Mathf.Max(0f, v - 0.03f));
                return WfPath(hand, at, v) - w.normalized * (FlLen * WfSize(v) * 0.75f * Mathf.Clamp01(v * 5f));
            };
            EfAir();
            WfRibbon(k => spine(k * 0.5f), 18, 26f, 0.5f, FlIce, FlDeep);  // the comet's tail
            WfRibbon(k => spine(k * 0.32f), 12, 11f, 0.95f, Rgba.White, FlIce);
            for (int s = 0; s < 2; s++)  // and the two strands twined round it
            {
                float a0 = s * MathX.Pi;
                WfRibbon(k =>
                {
                    float q = k * 0.55f, an = (u - q) * 34f + a0, r = 9f + 20f * k;
                    Vector3 m = spine(q);
                    V2 side = dir.Orthogonal();
                    return new Vector3(m.x + side.X * Mathf.Cos(an) * r + dir.X * Mathf.Sin(an) * r * 0.5f, m.y + side.Y * Mathf.Cos(an) * r + dir.Y * Mathf.Sin(an) * r * 0.5f, m.z + Mathf.Sin(an) * r * 0.8f);
                }, 26, 5.5f, 0.95f, FlTip, FlMid);
            }
            float[] marks = { 0.04f, 0.2f, 0.4f, 0.72f };
            foreach (float k in marks)  // hoops left hanging where it broke through
            {
                float a = (u - k) * Game.WfFlight / 0.26f;
                if (a > 0f && a < 1f)
                    WfHoop(WfPath(hand, at, k), WfPath(hand, at, k + 0.03f) - WfPath(hand, at, Mathf.Max(0f, k - 0.03f)), 14f + 40f * FlEo(a), 5f * (1f - a), FlRim.WithAlpha(1f - a));
            }
            for (int i = 0; i < (FxCalm ? 8 : 26); i++)  // snow shaken off, drifting down
            {
                float born = BoH(i) * 0.95f, a = (u - born) * Game.WfFlight;
                if (a < 0f)
                    continue;
                Vector3 q = WfPath(hand, at, born);
                V2 off = V2.FromAngle(i * 2.4f) * (10f + 70f * a);
                EfShard(new Vector3(q.x + off.X, q.y + off.Y, Mathf.Max(2f, q.z - 60f * a - 90f * a * a)), 3f + 2.5f * BoH(i + 9), t * 9f + i, FlTip.WithAlpha(Mathf.Clamp01(1f - a * 2f)));
            }
            float ice = FlEo(FlSeg(u, 0.35f, 0.75f));
            if (ice > 0f)  // ice closing round its head as it turns over
            {
                Vector3 f = way.normalized, x = Vector3.Cross(f, Mathf.Abs(f.z) > 0.9f ? new Vector3(1f, 0f, 0f) : new Vector3(0f, 0f, 1f)).normalized, y = Vector3.Cross(f, x);
                for (int i = 0; i < 5; i++)
                {
                    float an = i * MathX.Tau / 5f + u * 9f;
                    Vector3 o = x * Mathf.Cos(an) + y * Mathf.Sin(an);
                    EfCrystal(tip - f * (74f * size) + o * (11f * ice), tip - f * (4f + 10f * (i % 2)) + o * 2f, 6.5f * ice, FlDeep.Mix(FlMid, 0.35f), FlMid.Mix(FlTip, 0.35f), 0.35f, 0.3f);
                }
            }
            EfEnd();
            WfLance(tip, tail, size, u * 14f);
        }

        /// The wind-up, `u` through it: snow spiralling up off the floor into the lance over the thrower's head.
        void WfGather(V2 home, float u, float t)
        {
            EfBegin(home);
            EfDown();
            Arc(home, 58f * (1f - 0.55f * u), 3f, FlRim.WithAlpha(0.8f * u), 36);
            FanGradient(home, 64f, FlRim.WithAlpha(0.35f * u), FlIce.WithAlpha(0f), 28);
            EfUp();
            if (Ef3D)
            {
                for (int s = 0; s < 3; s++)
                {
                    float a0 = s * MathX.Tau / 3f;
                    WfRibbon(k =>
                    {
                        float q = Mathf.Max(0f, u * 1.25f - k * 0.5f), an = q * 11f + a0;
                        return WfV(home + V2.FromAngle(an) * Mathf.Lerp(62f, 16f, q), 4f + 78f * Mathf.Min(1f, q));
                    }, 16, 6f, 0.9f * Mathf.Clamp01(u * 3f), Rgba.White, FlMid);
                }
                for (int i = 0; i < 16; i++)
                {
                    float q = MathX.Fmod(BoH(i) + u * 1.7f, 1f), an = i * 2.4f + q * 5f;
                    EfShard(WfV(home + V2.FromAngle(an) * (66f * (1f - q) + 8f), 6f + 74f * q), 3.4f, t * 10f + i, FlTip.WithAlpha(Mathf.Sin(q * MathX.Pi) * u));
                }
            }
            EfEnd();
        }

        static readonly int[] WfCrownN = { 5, 9, 15 };
        static readonly float[] WfCrownAt = { 0.36f, 0.66f, 0.95f }, WfCrownH = { 26f, 30f, 42f };

        /// The crown's crystal `i` of ring `k` (its foot, which way it leans, how tall).
        static V2 WfCrownFoot(V2 at, float R, int k, int i, out float ang, out float h)
        {
            ang = (i + 0.5f * (k & 1) + 0.35f * (BoH(k * 23 + i) - 0.5f)) * MathX.Tau / WfCrownN[k];
            h = WfCrownH[k] * (0.8f + 0.5f * BoH(k * 31 + i + 7));
            return at + V2.FromAngle(ang) * (R * WfCrownAt[k] * (0.94f + 0.1f * BoH(k * 41 + i)));
        }

        /// Standing in the floor, `h` s after it landed.
        void DrawWinterfallCrown(Zone z, float h, float t)
        {
            V2 at = z.Pos, dir = (at - z.Origin).Length > 1f ? (at - z.Origin).Normalized() : new V2(1f, 0f);
            float R = z.Radius, size = R / Game.WfR, seed = z.Id % 89, pull = 1f - Mathf.Clamp01(z.T / (h < 0.3f ? Game.WfPull : 0.4f));
            pull *= pull;
            float open = FlEo(h / 0.22f);
            EfBegin(at);
            EfDown();
            FanGradient(at, R * open, new Rgba(0.9f, 0.98f, 1f, 0.42f + 0.3f * pull), new Rgba(0.45f, 0.78f, 1f, 0.12f), 44);
            for (int i = 0; i < 13; i++)  // the cracks, light running out along them
            {
                float a = i * MathX.Tau / 13f + 0.3f * BoH(i + (int)seed);
                V2 was = at + V2.FromAngle(a) * 12f;
                float lim = R * (0.75f + 0.25f * BoH(i + 50)) * open, wave = MathX.Fmod(h * 1.3f, 1f) * R;
                for (float r = 30f; r < lim; r += 17f)
                {
                    a += 0.32f * (BoH(i * 13 + (int)r) - 0.5f);
                    V2 q = at + V2.FromAngle(a) * r;
                    float hot = Mathf.Max(pull, Mathf.Clamp01(1f - Mathf.Abs(r - wave) / 22f));
                    Line(was, q, 1.6f + 1.8f * hot, FlRim.Mix(Rgba.White, hot).WithAlpha(0.45f + 0.5f * hot));
                    was = q;
                }
            }
            Arc(at, R, 1.5f, FlIce.WithAlpha(0.5f), 52);
            if (h < 0.3f)
                Arc(at, R * open, 5f * (1f - h / 0.3f), Rgba.White.WithAlpha(1f - h / 0.3f), 52);
            if (Ef3D)
                IndClock(at, R + 7f, 3f, FlRim.WithAlpha(0.95f), Mathf.Clamp01(z.T / Game.WfStand), 52);  // what it has left
            else
                Arc(at, R + 5f, 3f, FlRim, 52, -MathX.Pi / 2f, MathX.Tau * Mathf.Clamp01(z.T / Game.WfStand));
            EfUp();
            for (int k = 0; k < 3; k++)  // the crown, ring after ring
                for (int i = 0; i < WfCrownN[k]; i++)
                {
                    float ang, tall, born = 0.015f + 0.055f * k + 0.03f * BoH(i + k * 9), up = TombBack(FlSeg(h, born, born + 0.16f));
                    V2 foot = WfCrownFoot(at, R, k, i, out ang, out tall);
                    if (up <= 0f)
                        continue;
                    tall *= size * up * (1f + pull * (0.18f + 0.06f * Mathf.Sin(t * 70f + i * 2f)));
                    FlSpike(foot, tall / 1.55f, ang + (k == 0 ? 0f : 0.35f * (BoH(i + 70) - 0.5f)), 1f, i + k * 20);
                }
            if (Ef3D)
            {
                for (int i = 0; i < 6; i++)  // the ice it stands in
                {
                    V2 d = V2.FromAngle(i * MathX.Tau / 6f + 0.4f);
                    float up = TombBack(FlSeg(h, 0.02f, 0.17f)), tall = (58f + 26f * BoH(i + 4)) * size * up * (1f + 0.1f * pull);
                    if (up > 0f)
                        EfCrystal(WfV(at + d * 13f, -2f), WfV(at + d * (13f + tall * 0.24f), tall), 10f * size * up, FlDeep.Mix(FlMid, 0.55f), FlMid.Mix(FlTip, 0.6f * pull), 0.6f, 0.9f, 0.35f);
                }
                WfStorm(at, R, h, pull, t);
                if (pull > 0f)
                    EfPuff(at, 60f, 70f * size * pull, FlTip.WithAlpha(0.55f * pull));
            }
            EfEnd();
            float shake = 0.16f * Mathf.Sin(h * 75f) * Mathf.Max(0f, 1f - h * 3.4f) + 0.05f * pull * Mathf.Sin(t * 90f), sink = -10f + 16f * pull;
            V2 lean = dir * 0.14f + dir.Orthogonal() * shake;
            if (Ef3D)
                WfLance(WfV(at, sink), new Vector3(lean.X, lean.Y, -1f), WfSize(1f), 14f);
            else
                WfLance(WfV(at, 0f), new Vector3(dir.X * 0.6f + lean.X, dir.Y * 0.6f + lean.Y, -0.6f), WfSize(1f), 0f);
        }

        /// The snowstorm round the standing lance: streams winding up it, flakes in their orbits, a cold wall at the rim.
        void WfStorm(V2 at, float R, float h, float pull, float t)
        {
            float on = Mathf.Clamp01((h - 0.1f) / 0.3f);
            if (on <= 0f)
                return;
            EfWave(at, R * 0.98f, (20f + 5f * Mathf.Sin(t * 3f)) * on + 26f * pull, FlIce.WithAlpha((0.3f + 0.4f * pull) * on), 48, 0f, MathX.Tau, 0.1f);
            for (int s = 0; s < 5; s++)
            {
                float a0 = s * MathX.Tau / 5f, rise = MathX.Fmod(h * 0.7f + s * 0.4f, 1f);
                float a = on * Mathf.Sin(MathX.Pi * Mathf.Clamp01(rise * 1.1f));
                WfRibbon(k =>
                {
                    float q = Mathf.Max(0f, rise * 1.2f - k * 0.34f), an = a0 + q * 7f + h * 2.4f;
                    return WfV(at + V2.FromAngle(an) * Mathf.Lerp(R * 0.95f, 26f, q) * (1f - 0.4f * pull), 10f + 175f * q);
                }, 34, 7f, a, Rgba.White, FlIce);
            }
            for (int i = 0; i < (FxCalm ? 10 : 34); i++)
            {
                float q = MathX.Fmod(BoH(i) + h * (0.25f + 0.2f * BoH(i + 20)), 1f), an = i * 2.4f + h * (2.2f + 1.6f * BoH(i + 40)) + pull * 2f, r = R * (0.25f + 0.75f * BoH(i + 60)) * (1f - 0.5f * pull);
                EfShard(WfV(at + V2.FromAngle(an) * r, 8f + 120f * q), 2.6f + 2.4f * BoH(i + 80), t * 5f + i, FlTip.WithAlpha(on * Mathf.Sin(q * MathX.Pi)));
            }
        }

        // --- the blasts (FxKind.FrostBurst 2 and 3, from DrawFrostBurstFx) ---

        /// It lands, or (`burst`) the crown goes: `c` s ago, `R` px out.
        void DrawWinterfallBlast(V2 at, float R, float c, bool burst, float seed)
        {
            float far = burst ? 1.45f : 1.2f, e = FlEo(c / 0.3f), w = 1f - FlSeg(c, 0f, 0.42f), f = 1f - FlSeg(c, 0.1f, 1.05f);
            EfDown();
            FanGradient(at, R * Mathf.Min(1f, 0.4f + e), new Rgba(0.92f, 0.99f, 1f, 0.6f * f), new Rgba(0.5f, 0.82f, 1f, 0.12f * f), 44);
            if (w > 0f)
            {
                Arc(at, R * far * e, 7f * w + 1f, Rgba.White.WithAlpha(w), 60);
                Arc(at, R * far * 0.7f * e, 3f * w + 1f, FlIce.WithAlpha(0.8f * w), 52);
            }
            EfUp();
            FlShards(at, c, burst ? 44 : 30, R * (burst ? 4.6f : 3.2f), seed, 7f);
            if (!Ef3D)
                return;
            float flash = 1f - FlSeg(c, 0.03f, 0.2f);
            if (flash > 0f)
            {
                EfPillar(at, R * (burst ? 0.8f : 0.55f) * (0.5f + 0.5f * flash), 330f, FlTip.WithAlpha(0.85f * flash), 0.1f);
                EfPuff(at, 26f, R * (0.45f + 2.2f * c), Rgba.White.WithAlpha(0.95f * flash));
            }
            if (w > 0f)
            {
                EfWave(at, R * far * e, 58f * w + 6f, FlRim.WithAlpha(0.9f * w), 56);
                EfWave(at, R * far * 0.62f * FlEo((c - 0.05f) / 0.3f), 84f * w, FlIce.WithAlpha(0.55f * w), 44);
                EfDome(at, R * e, R * (burst ? 0.75f : 0.5f) * e, FlIce.WithAlpha(0.4f * w));
            }
            for (int i = 0; i < (FxCalm ? 6 : 14); i++)  // snow thrown up, rolling out
            {
                float s = FlSeg(c, 0f, 0.55f + 0.35f * BoH(i));
                if (s >= 1f)
                    continue;
                V2 d = V2.FromAngle(i * MathX.Tau / 14f + 0.3f * BoH(i + 5));
                EfPuff(at + d * (R * (0.3f + (0.75f + 0.3f * BoH(i + 15)) * FlEo(s))), 9f + 30f * s * BoH(i + 25), (16f + 18f * BoH(i + 35)) * (0.6f + 0.7f * s), new Rgba(0.86f, 0.95f, 1f, 0.5f * (1f - s)));
            }
            if (burst)
                for (int k = 0; k < 3; k++)  // the crown flying apart, tumbling
                    for (int i = 0; i < WfCrownN[k]; i++)
                    {
                        float ang, tall, late = 0.012f * k, a = c - late;
                        V2 foot = WfCrownFoot(at, R, k, i, out ang, out tall);
                        float v = (150f + 210f * BoH(i + k * 17)) * (1.25f - 0.25f * k), up = 170f + 210f * BoH(i + k * 11 + 3), life = 0.85f;
                        if (a < 0f || a > life)
                            continue;
                        float zz = 10f + up * a - 430f * a * a;
                        if (zz < 0f)
                            continue;
                        V2 d = V2.FromAngle(ang);
                        float turn = a * (7f + 8f * BoH(i + 90)) + 1.1f, len = tall * 0.55f * (1f - 0.5f * a / life);
                        Vector3 m = WfV(foot + d * (v * a), zz), x = new Vector3(d.X * Mathf.Cos(turn), d.Y * Mathf.Cos(turn), Mathf.Sin(turn)) * len;
                        EfCrystal(m - x, m + x, len * 0.3f, FlDeep.Mix(FlMid, 0.4f), FlMid.Mix(FlTip, 0.3f), 0.55f, 0.4f);
                    }
            else
                for (int i = 0; i < 9; i++)  // jets of ice knifing outward as it hits
                {
                    float a = i * MathX.Tau / 9f + 0.35f * BoH(i + 45), r = R * 0.95f * FlEo(c / 0.14f), k = 1f - FlSeg(c, 0.08f, 0.26f);
                    V2 d = V2.FromAngle(a);
                    if (k > 0f)
                        EfCrystal(WfV(at + d * (r * 0.35f), 10f), WfV(at + d * r, 14f + r * 0.4f), 8f * k, FlMid.WithAlpha(k), FlTip.WithAlpha(k), 0.35f, 0.2f);
                }
        }

        // --- home ---

        /// FxKind.WinterfallBack, `b` s after it was torn loose.
        void DrawWinterfallHome(Effect fx, float b)
        {
            Player p;
            if (!game.Players.TryGetValue(Mathf.RoundToInt(fx.Pos2.X), out p))
                return;
            V2 from = fx.Pos, to = p.Disp, way = to - from, d = way.Length > 1f ? way.Normalized() : new V2(1f, 0f), n = d.Orthogonal();
            float dist = way.Length, u = b / Game.WfBackTime;
            // the wake it cuts: ice breaking up on both sides and sinking away
            EfBegin(from);
            for (float x = 34f; x < dist - 30f; x += 25f)
            {
                float q = x / Mathf.Max(1f, dist), born = Mathf.Sqrt(q) * 0.92f * Game.WfBackTime, a = b - born;  // (about when it passes: WinterfallHome)
                if (a < 0f)
                    break;
                int i = Mathf.RoundToInt(x / 25f);
                float up = TombBack(FlSeg(a, 0f, 0.12f)) * (1f - FlEio(FlSeg(a, 0.2f, 0.46f)));
                EfDown();
                Line(from + d * (x - 13f), from + d * (x + 13f), 7f, FlRim.WithAlpha(0.6f * (1f - FlSeg(a, 0.1f, 0.6f))));
                EfUp();
                if (up > 0f)
                    for (int s = -1; s <= 1; s += 2)
                        FlSpike(from + d * x + n * (s * (13f + 8f * BoH(i + s + 1))), (12f + 7f * BoH(i * 2 + s + 1)) * up, d.Angle + s * 1.1f, 1f, i * 2 + s + 1);
            }
            EfEnd();
            if (u < 1f)
            {
                Func<float, Vector3> path = q =>
                {
                    float k = Game.WinterfallHome(Mathf.Max(0f, b - q));
                    return WfV(from + way * k + n * (26f * Mathf.Sin(MathX.Pi * k)), 24f + 26f * (1f - k) + 40f * 4f * k * (1f - k) * 0.6f);
                };
                Vector3 m = path(0f);
                V2 c = new V2(m.x, m.y);
                float spin = b * 36f, size = Mathf.Lerp(WfTall, 1f, FlEio(u)), r = FlLen * 0.5f * size;
                if (Ef3D)
                {
                    EfBegin(c, m.z);
                    for (int s = 0; s < 2; s++)  // the wheel its two ends draw
                    {
                        float a1 = spin + s * MathX.Pi;
                        EfSweep(c, r * 0.3f, r * 1.04f, a1 - 2.5f, a1, m.z + 9f, m.z - 5f, FlIce.WithAlpha(0.42f), Rgba.White.WithAlpha(0.95f), 5f, 20);
                        EfSweep(c, r * 0.75f, r * 1.3f, a1 - 1.7f, a1, m.z + 4f, m.z - 9f, FlMid.WithAlpha(0.2f), FlRim.WithAlpha(0.5f), 2.5f, 16);
                    }
                    WfRibbon(k => path(k * 0.2f), 14, 22f, 0.45f, FlIce, FlDeep);
                    for (int s = 0; s < 2; s++)
                    {
                        float a0 = s * MathX.Pi;
                        WfRibbon(k =>
                        {
                            Vector3 q = path(k * 0.22f);
                            V2 off = V2.FromAngle(spin - k * 7f + a0) * (r * (1f - 0.6f * k));
                            return new Vector3(q.x + off.X, q.y + off.Y, q.z);
                        }, 24, 5f, 0.95f, Rgba.White, FlMid);
                    }
                    FlShards(c, 0.06f, 5, 420f, Mathf.Floor(b * 30f) * 3f, 4.5f);
                    EfEnd();
                }
                V2 along = V2.FromAngle(spin);
                WfLance(new Vector3(m.x + along.X * r, m.y + along.Y * r, Ef3D ? m.z : 0f), new Vector3(along.X, along.Y, 0.12f), size, 0f);
                return;
            }
            float h = b - Game.WfBackTime, fade = 1f - FlSeg(h, 0f, 0.38f);  // caught
            if (fade <= 0f)
                return;
            EfBegin(to);
            EfDown();
            Arc(to, 20f + 52f * FlEo(h / 0.3f), 4f * fade + 0.5f, FlRim.WithAlpha(fade), 40);
            EfUp();
            EfWave(to, 18f + 40f * FlEo(h / 0.3f), 30f * fade, FlIce.WithAlpha(0.7f * fade), 36);
            FlShards(to, h, 16, 260f, 31f, 4.5f);
            if (Ef3D)
                for (int s = 0; s < 2; s++)
                {
                    float a0 = s * MathX.Pi;
                    WfRibbon(k => WfV(to + V2.FromAngle(h * 13f - k * 3.4f + a0) * (34f + 26f * k), 26f + 46f * h - 14f * k), 16, 6f, 0.9f * fade, Rgba.White, FlMid);
                }
            EfEnd();
        }

        /// The additive part, from DrawFrostLanceGlow.
        void DrawWinterfallGlow()
        {
            foreach (var z in game.Zones.Values)
                if (z.Kind == ZoneKind.Winterfall)
                {
                    float h = Game.WinterfallAge(z) - Game.WfLand, pull = 1f - Mathf.Clamp01(z.T / 0.4f);
                    if (h >= 0f)
                        GlowDisc(z.Pos, z.Radius * 1.15f, FlIce, 0.22f + 0.06f * Mathf.Sin(Time.time * 4f) + 0.4f * pull);
                    else
                        GlowDisc(z.Pos, z.Radius * 0.7f, FlIce, 0.3f * Mathf.Clamp01(1f + h / Game.WfFlight));
                }
            foreach (var fx in FxOf(FxKind.WinterfallBack))
                if (fx.Kind == FxKind.WinterfallBack && fx.T < Game.WfBackTime + 0.2f && game.Players.TryGetValue(Mathf.RoundToInt(fx.Pos2.X), out var p))
                    GlowDisc(V2.Lerp(fx.Pos, p.Disp, Game.WinterfallHome(fx.T)), 80f, FlRim, 0.5f * (1f - FlSeg(fx.T, Game.WfBackTime, Game.WfBackTime + 0.2f)));
        }
    }
}
