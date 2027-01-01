using System.Collections.Generic;
using UnityEngine;

namespace Arena
{
    /// The Fuma Shuriken in the 3D view (Core/FumaMotion.cs: its moves; Game/FumaLook.cs: where its stars are).
    ///   - FumaSolid: the game's star, its disc tipped any way up; or one half of it, two of its four blades.
    ///   - FumaDraw (KtTrails, both passes): the band a star leaves in the air, the blur of its blades, the wire from the hand; and what the moves throw up:
    ///     the sparks off the floor, the Buzzsaw grinding, the wind round the Cyclone, a blow's ring and stones, those hauled in, and the mark on each enemy struck.
    ///   - FumaBlow and FumaGround: how your own hits feel (ClipFeel.cs).
    public partial class ArenaApp
    {
        static readonly Rgba FumaDust = new Rgba(0.56f, 0.54f, 0.62f), FumaStone = new Rgba(0.3f, 0.29f, 0.36f);
        static readonly Dictionary<int, BmPart[]> fumaHalves = new Dictionary<int, BmPart[]>();

        /// Two of a star's four blades (with the hub), by where round it each face is.
        static BmPart FumaHalf(BmPart p, int half)
        {
            if (fumaHalves.TryGetValue(p.Id, out var two))
                return two[half];
            two = new BmPart[2];
            for (int h = 0; h < 2; h++)
            {
                var q = p.Dyed(c => c);
                var map = new int[p.T.Length / 3];
                var tri = new List<ushort>();
                var bias = new List<float>();
                for (int i = 0; i < map.Length; i++)
                {
                    Vector3 c = (p.V[p.T[i * 3]] + p.V[p.T[i * 3 + 1]] + p.V[p.T[i * 3 + 2]]) / 3f;
                    int blade = Mathf.FloorToInt(Mathf.Repeat((Mathf.Atan2(c.y, c.x) + 0.72f) / (MathX.Pi / 2f), 4f));
                    bool mine = c.x * c.x + c.y * c.y < 6.4f * 6.4f || blade % 2 == h;
                    map[i] = mine ? tri.Count / 3 : -1;
                    if (!mine)
                        continue;
                    for (int k = 0; k < 3; k++)
                        tri.Add(p.T[i * 3 + k]);
                    if (p.Bias != null && i < p.Bias.Length)
                        bias.Add(p.Bias[i]);
                }
                var edge = new List<ushort>();
                for (int i = 0; i + 3 < p.E.Length; i += 4)
                {
                    int a = p.E[i + 2] == 65535 ? -1 : map[p.E[i + 2]], b = p.E[i + 3] == 65535 ? -1 : map[p.E[i + 3]];
                    if (a < 0 && b < 0)
                        continue;
                    if (a < 0)
                    {
                        a = b;
                        b = -1;
                    }
                    edge.Add(p.E[i]); edge.Add(p.E[i + 1]); edge.Add((ushort)a); edge.Add(b < 0 ? (ushort)65535 : (ushort)b);
                }
                q.T = tri.ToArray(); q.E = edge.ToArray();
                if (p.Bias != null)
                    q.Bias = bias.ToArray();
                two[h] = q;
            }
            fumaHalves[p.Id] = two;
            return two[half];
        }

        /// The star at `at`, its disc's `N` any way up, turned `spin`. `half`: 1 or 2, only those blades. False: its model isn't loaded.
        bool FumaSolid(Vector3 at, Vector3 N, float spin, float px, Rgba col, float hot, int half)
        {
            var g = WpReady && !rlOn ? WpFind("Fuma", Kit.Knight) : null;
            if (g == null)
                return false;
            var c = new V2(at.x, at.y);
            if (MsHeroOff(c, 30f))
                return true;
            if (wpLooseFrame != Time.frameCount)
            {
                wpLooseFrame = Time.frameCount;
                wpLoose = 0;
            }
            WpBegin(c, 0f, MsHeroU, new Rgba(0.9f, 0.93f, 1f), out var keep);
            mAlpha = 1f;
            FumaDisc(N, out var U, out var W);
            BmPlace(new Vector3(0f, 0f, at.z / mU), U * Mathf.Cos(spin) + W * Mathf.Sin(spin), N);
            bmScale = px / mU; bmTint = Rgba.White; bmHot = new Rgba(0f, 0f, 0f, 0f).Mix(col, 0.3f * hot);
            var part = g.M.Part(g.Name, BmLevel);
            BmDraw(half == 0 ? part : FumaHalf(part, half - 1), 1f, 0f);
            bmTint = Rgba.White; bmHot = default(Rgba);
            MsEnd(MsHeroIds - 4000000 - wpLoose++, 0f, 0);
            WpEnd(keep);
            return true;
        }

        /// Two ways across a disc whose up is `N`.
        static void FumaDisc(Vector3 N, out Vector3 U, out Vector3 W)
        {
            U = Vector3.Cross(Mathf.Abs(N.x) < 0.9f ? new Vector3(1f, 0f, 0f) : new Vector3(0f, 1f, 0f), N).normalized;
            W = Vector3.Cross(N, U);
        }

        /// KtTrails: the Fuma Shurikens' effects; `glow`: the additive pass.
        void FumaDraw(bool glow)
        {
            if (!fxOn || game == null)
                return;
            foreach (var p in game.Players.Values)
            {
                FumaView v;
                if (!FumaHas(p) || !fumaViews.TryGetValue(p.Id, out v) || Mathf.Abs(Time.frameCount - v.Drawn) > 2)
                    continue;
                Rgba col = FumaColor(v), rim = col.Mix(Rgba.White, 0.6f);
                foreach (var s in v.Star)
                {
                    FumaWake(s, col, rim, glow);
                    if (s.Seen && s.Way.Count > 0)
                        FumaBlur(s, v, col, rim, glow);
                }
                FumaWires(p, v, rim, glow);
                FumaSparks(v, glow);
                if (v.Move == (byte)FumaMove.Buzzsaw)
                    for (int i = 0; i < v.Star.Length; i += 2)
                        if (v.Star[i].Seen)
                            FumaGrinds(new V2(v.Star[i].At.x, v.Star[i].At.y), 92f, v.T, col, glow);
                if (v.Move == (byte)FumaMove.Cyclone)
                    FumaWind(p, v, 0.14f, 1f, col, glow);
                else if (v.Move == (byte)FumaMove.FlingOff)
                    FumaWind(p, v, 0.08f, 0.44f, col, glow);
            }
            foreach (var fx in FxOf(FxKind.FumaBlow))
                if (fx.Kind == FxKind.FumaBlow && fx.T < 0.9f)
                    FumaWave(fx, glow);
            foreach (var fx in FxOf(FxKind.FumaHaul))
                if (fx.Kind == FxKind.FumaHaul && fx.T < fx.Dur)
                    FumaDrag(fx, glow);
            foreach (var fx in FxOf(FxKind.FumaHit))
            {
                if (fx.Kind != FxKind.FumaHit || fx.T >= fx.Dur)
                    continue;
                var m = (FumaMove)(Mathf.RoundToInt(fx.Pos2.Y) % 20);
                oaCol = fx.Color;
                EfBegin(fx.Pos, 26f);
                OaHit(EfV(fx.Pos, 26f), fx.Radius, m == FumaMove.Ripsaw || m == FumaMove.Cyclone ? 1.25f : m == FumaMove.ReelIn ? 0.8f : 1f, fx.T, FumaSeed(fx.Pos), glow);
                EfEnd();
            }
        }

        /// What it leaves in the air: a band as wide as the star, both its rims bright.
        void FumaWake(FumaStar star, Rgba col, Rgba rim, bool glow)
        {
            var way = star.Way;
            if (way.Count < 2)
                return;
            var end = way[way.Count - 1];
            EfBegin(new V2(end.P.x, end.P.y), end.P.z);
            const int cut = 5;
            bool edged = false;
            Vector3 side = Vector3.zero;
            float now = KtClock;
            for (int i = 1; i < way.Count; i++)
            {
                FumaSpot a = way[Mathf.Max(0, i - 2)], b = way[i - 1], c = way[i], d = way[Mathf.Min(way.Count - 1, i + 1)];
                if (b.Hot + c.Hot < 0.05f || c.T - b.T > 0.05f)
                {
                    edged = false;
                    continue;
                }
                Vector3 was = b.P;
                float ea = b.Hot * Mathf.Clamp01(1f - (now - b.T) / FumaWakeLife);
                for (int k = 1; k <= cut; k++)
                {
                    float u = k / (float)cut, e = Mathf.Lerp(b.Hot, c.Hot, u) * Mathf.Clamp01(1f - (now - Mathf.Lerp(b.T, c.T, u)) / FumaWakeLife);
                    Vector3 q = NodCurve(a.P, b.P, c.P, d.P, u), go = q - was;
                    if (go.magnitude < 0.3f)
                        continue;
                    Vector3 ahead = k < cut ? NodCurve(a.P, b.P, c.P, d.P, u + 1f / cut) - was : d.P - was;
                    Vector3 s = Vector3.Cross(Vector3.Lerp(b.N, c.N, u), ahead.magnitude > 0.3f ? ahead : go).normalized * Mathf.Lerp(b.R, c.R, u);
                    if (edged && Vector3.Dot(s, side) < 0f)
                        s = -s;
                    if (!edged)
                        side = s;
                    Vector3 w0 = side * (0.35f + 0.6f * ea), w1 = s * (0.35f + 0.6f * e);
                    float k0 = glow ? 0.2f : 0.3f;
                    EfSliceAt(new V2(q.x, q.y));
                    TmStrip(was - w0, q - w1, q + w1, was + w0, col.WithAlpha(k0 * ea), col.WithAlpha(k0 * e), col.WithAlpha(k0 * e), col.WithAlpha(k0 * ea));
                    for (int h = -1; !glow && h <= 1; h += 2)
                        TmStrip(was + w0 * h, q + w1 * h, q + w1 * (0.8f * h), was + w0 * (0.8f * h), rim.WithAlpha(0.95f * ea), rim.WithAlpha(0.95f * e), rim.WithAlpha(0.1f * e), rim.WithAlpha(0.1f * ea));
                    was = q; ea = e; side = s; edged = true;
                }
            }
            EfEnd();
        }

        /// The blades' blur: a thin ring where their points go round.
        void FumaBlur(FumaStar s, FumaView v, Rgba col, Rgba rim, bool glow)
        {
            float on = Mathf.Clamp01((v.Turn - 1.5f) / 2.5f), r = 24f * FumaPx * v.Size, k = (glow ? 0.25f : 0.4f) * on;
            if (on <= 0f)
                return;
            FumaDisc(s.N, out var U, out var W);
            Rgba c = glow ? col : rim;
            EfBegin(new V2(s.At.x, s.At.y), s.At.z);
            const int n = 24;
            Vector3 was = U;
            for (int i = 1; i <= n; i++)
            {
                float a = i * MathX.Tau / n, lit = k * (0.45f + 0.55f * Mathf.Abs(Mathf.Sin(a * 2f - v.Spin)));
                Vector3 p = U * Mathf.Cos(a) + W * Mathf.Sin(a);
                TmStrip(s.At + was * (r * 0.66f), s.At + p * (r * 0.66f), s.At + p * (r * 0.99f), s.At + was * (r * 0.99f), c.WithAlpha(0f), c.WithAlpha(0f), c.WithAlpha(lit), c.WithAlpha(lit));
                was = p;
            }
            EfEnd();
        }

        /// The wire from the hand to each star that's out on it, sagging when it's slack.
        void FumaWires(Player p, FumaView v, Rgba rim, bool glow)
        {
            float on = (glow ? 0.18f : 0.85f) * v.Gold, w = glow ? 4f : 1.3f;
            if (on < 0.02f || KtClock - v.HandAt > 0.2f)
                return;
            Vector3 h = EfV(p.Disp, 0f) + v.Hand;
            for (int s = 0; s < v.Star.Length; s += 2)
            {
                if (!v.Star[s].Out)
                    continue;
                Vector3 e = v.Star[s].At, was = h;
                float sag = Mathf.Max(0f, 9f - (e - h).magnitude * 0.04f);
                EfBegin(new V2((h.x + e.x) * 0.5f, (h.y + e.y) * 0.5f), h.z);
                const int n = 10;
                for (int i = 1; i <= n; i++)
                {
                    float u = i / (float)n;
                    Vector3 q = Vector3.Lerp(h, e, u);
                    q.z -= sag * Mathf.Sin(MathX.Pi * u);
                    EfBar(was, q, w, w, rim.WithAlpha(on), rim.WithAlpha(on));
                    was = q;
                }
                EfEnd();
            }
        }

        // --- What the moves throw up ----------------------------------------------------------------------------------------------

        /// FxKind.FumaBlow: struck down, burst out, or kicked off: a ring, dust, stones.
        void FumaWave(Effect fx, bool glow)
        {
            float a = fx.T, r = fx.Radius, u = Mathf.Clamp01(a / 0.34f), f = 1f - u;
            V2 c = fx.Pos;
            Rgba col = fx.Color;
            int seed = FumaSeed(c);
            EfBegin(c, 6f);
            if (glow)
            {
                if (u < 1f)
                {
                    EfPuff(c, 8f, r * (0.35f + 0.3f * u), col.WithAlpha(0.5f * f * f));
                    EfWave(c, r * KnUp(u), 20f * f + 2f, col.WithAlpha(0.35f * f));
                }
                EfEnd();
                return;
            }
            if (u < 1f)
            {
                EfWave(c, r * KnUp(u), 17f * f + 2f, col.WithAlpha(0.7f * f));
                EfWave(c, r * 0.96f * KnUp(u), 6f * f + 1f, Rgba.White.WithAlpha(0.9f * f));
            }
            for (int i = 0; i < 14; i++)
            {
                float g = i * MathX.Tau / 14f + 0.4f * EfNoise(seed + i * 5), v = Mathf.Clamp01(a / (0.6f + 0.2f * EfNoise(seed + i)));
                if (v < 1f)
                    EfPuff(c + V2.FromAngle(g) * (r * (0.3f + 0.7f * KnUp(v))), 4f + 15f * v, 6f + 11f * v, FumaDust.WithAlpha(0.3f * (1f - v)));
            }
            for (int i = 0; i < 12 && Mathf.RoundToInt(fx.Pos2.Y) != Game.FumaKick; i++)
            {
                float g = i * 2.4f + seed, v = a / (0.5f + 0.15f * EfNoise(seed + i * 3)), z = 3f + (52f + 30f * EfNoise(seed + i * 7)) * 4f * v * (1f - v);
                if (v < 1f)
                    EfShard(EfV(c + V2.FromAngle(g) * (r * (0.2f + 0.6f * v)), z), 3.8f * (1f - 0.4f * v), a * 9f + i, i % 4 == 0 ? col : FumaStone);
            }
            EfEnd();
        }

        /// The sparks a star throws behind it as it runs along the floor.
        void FumaSparks(FumaView view, bool glow)
        {
            const float last = 0.42f;
            for (int i = 0; i < view.Cut.Count; i++)
            {
                var g = view.Cut[i];
                float a = KtClock - g.T;
                if (a < 0f || a > last)
                    continue;
                float back = (g.A - g.B).IsZero ? 0f : (g.A - g.B).Angle;
                int seedAt = FumaSeed(g.B);
                EfBegin(g.B, 8f);
                for (int k = 0; k < 4; k++)
                {
                    int seed = seedAt + k * 11;
                    float v = a / (0.22f + 0.16f * Mathf.Abs(EfNoise(seed))), sp = 90f + 150f * Mathf.Abs(EfNoise(seed + 5)), up = 120f + 110f * Mathf.Abs(EfNoise(seed + 7)), z = 4f + up * a - 430f * a * a;
                    if (v >= 1f || z < 1f)
                        continue;
                    V2 d = V2.FromAngle(back + 0.9f * EfNoise(seed + 3)), q = g.B + d * (sp * a), w = q - d * (sp * 0.035f);
                    EfBar(EfV(q, z), EfV(w, Mathf.Max(0.5f, z - (up - 860f * a) * 0.035f)), glow ? 4.4f : 2.2f, 0.3f, Game.FumaHot.Mix(Rgba.White, 0.5f * (1f - v)).WithAlpha((glow ? 0.5f : 1f) * (1f - v)), Game.FumaHot.WithAlpha(0f));
                }
                if (!glow && seedAt % 2 == 0)
                    EfPuff(g.B + V2.FromAngle(back) * (16f * KnUp(a / last)), 4f + 12f * a / last, 5f + 11f * a / last, FumaDust.WithAlpha(0.3f * (1f - a / last)));
                EfEnd();
            }
        }

        /// The Buzzsaw turning on the spot: the air drawn in to it, sparks flung off it.
        void FumaGrinds(V2 c, float r, float t, Rgba col, bool glow)
        {
            float a = t - 0.44f, on = Mathf.Clamp01(a / 0.08f) * Mathf.Clamp01((0.94f - t) / 0.1f);
            if (on <= 0f)
                return;
            EfBegin(c, 8f);
            for (int k = 0; k < 4; k++)  // arms of wind going in
            {
                float a0 = a * 15f + k * MathX.Tau / 4f;
                Vector3 was = Vector3.zero;
                const int n = 12;
                for (int i = 0; i <= n; i++)
                {
                    float w = i / (float)n, wide = (glow ? 9f : 4.6f) * (1f - w);
                    Vector3 v = EfV(c + V2.FromAngle(a0 - 1.9f * w) * (30f + (r - 24f) * w), 7f + 10f * w);
                    Rgba x = col.WithAlpha((glow ? 0.3f : 0.75f) * on * (1f - w));
                    if (i > 0)
                        EfBar(was, v, wide, wide, x, x);
                    was = v;
                }
            }
            for (int i = 0; i < 26; i++)
            {
                float f = Mathf.Repeat(a * 3.4f + i * 0.382f, 1f), g = a * 9f + i * 2.4f + Mathf.Floor(a * 3.4f + i * 0.382f) * 1.3f, z = 12f + 46f * f - 52f * f * f;
                V2 d = V2.FromAngle(g), q = c + d * (22f + 64f * f);
                EfBar(EfV(q, z), EfV(q - d * 11f, z - 5f * (1f - 2f * f)), glow ? 4.6f : 2.3f, 0.3f, Game.FumaHot.Mix(Rgba.White, 0.6f * (1f - f)).WithAlpha((glow ? 0.5f : 1f) * on * (1f - f)), Game.FumaHot.WithAlpha(0f));
            }
            for (int i = 0; i < 9 && !glow; i++)
            {
                float f = Mathf.Repeat(a * 1.8f + i * 0.383f, 1f);
                EfPuff(c + V2.FromAngle(i * 1.7f - a * 3f) * (r * (1f - 0.6f * f)), 4f + 8f * f, 8f, FumaDust.WithAlpha(0.26f * on * Mathf.Sin(MathX.Pi * f)));
            }
            EfEnd();
        }

        /// The air a star drags round with it, from `t0` to `t1` of its move.
        void FumaWind(Player p, FumaView v, float t0, float t1, Rgba col, bool glow)
        {
            float u = (v.T - t0) / (t1 - t0), on = Mathf.Clamp01(u * 6f) * Mathf.Clamp01((1f - u) * 4f);
            if (on <= 0f || !v.Star[0].Seen)
                return;
            V2 c = p.Disp, star = new V2(v.Star[0].At.x, v.Star[0].At.y) - c;
            float ang = star.Angle, r0 = star.Length;
            EfBegin(c, 8f);
            for (int k = 0; k < 3; k++)
            {
                float a0 = ang - 0.5f - k * 2.1f, r = r0 * (0.55f + 0.2f * k), z = 7f + 13f * k;
                const int n = 16;
                Vector3 was = Vector3.zero;
                for (int i = 0; i <= n; i++)
                {
                    float w = i / (float)n, wide = (glow ? 7f : 3.2f) * (1f - w);
                    Vector3 q = EfV(c + V2.FromAngle(a0 - 1.8f * w) * r, z);
                    Rgba x = (k == 1 ? Rgba.White.Mix(col, 0.4f) : col).WithAlpha((glow ? 0.22f : 0.55f) * on * (1f - w));
                    if (i > 0)
                        EfBar(was, q, wide, wide, x, x);
                    was = q;
                }
            }
            for (int i = 0; i < 12 && !glow; i++)
            {
                float f = Mathf.Repeat(KtClock * 1.9f + i * 0.383f, 1f);
                EfPuff(c + V2.FromAngle(ang * 0.6f + i * 1.7f) * (r0 * (0.5f + 0.6f * f)), 4f + 14f * f, 5f + 7f * f, FumaDust.WithAlpha(0.28f * on * (1f - f)));
            }
            EfEnd();
        }

        /// FxKind.FumaHaul: dragged along on the wire, from Pos to Pos2.
        void FumaDrag(Effect fx, bool glow)
        {
            const float dur = 0.26f;
            float a = fx.T, u = KnUp(Mathf.Clamp01(a / dur)), f = 1f - Mathf.Clamp01((a - dur) / 0.2f);
            V2 c = fx.Pos + (fx.Pos2 - fx.Pos) * u;
            Vector3 p = EfV(fx.Pos, 20f), q = EfV(c, 20f);
            Rgba col = fx.Color;
            EfBegin(c, 18f);
            EfBar(p, q, 0.5f, (glow ? 14f : 6f) * f, col.WithAlpha(0f), col.WithAlpha((glow ? 0.35f : 0.65f) * f));
            if (!glow)
            {
                EfBar(p, q, 0.3f, 2f * f, Rgba.White.WithAlpha(0f), Rgba.White.WithAlpha(0.8f * f));
                EfPuff(c, 4f + 16f * a, 6f + 12f * a, FumaDust.WithAlpha(0.3f * f));
            }
            EfEnd();
        }

        // --- How your own hits feel -----------------------------------------------------------------------------------------------

        /// FxKind.FumaHit, your own: an enemy struck, a pass's first harder than the rest.
        void FumaBlow(int code)
        {
            bool first = code < 20;
            switch ((FumaMove)(code % 20))
            {
                case FumaMove.Ripsaw: ClipBlow(first ? 0.035f : 0.006f, first ? 4.5f : 1.2f); break;
                case FumaMove.Buzzsaw: ClipBlow(0.006f, 2f); break;  // (the slam and the burst: FumaGround)
                case FumaMove.Lash: ClipBlow(first ? 0.02f : 0.005f, first ? 3.5f : 1.2f); break;
                case FumaMove.Backlash: ClipBlow(first ? 0.03f : 0.006f, first ? 4f : 1.2f); break;
                case FumaMove.Wheel: break;  // (FumaGround)
                case FumaMove.Cyclone: ClipBlow(first ? 0.025f : 0.005f, first ? 4f : 1.2f); break;
                case FumaMove.ReelIn: case FumaMove.FlingOff: ClipBlow(first ? 0.03f : 0.004f, first ? 4f : 0.8f); break;
                default: ClipBlow(first ? 0.028f : 0.006f, first ? 3.5f : 1.2f); break;
            }
        }

        /// FxKind.FumaBlow, your own: the star into the floor, or out of it.
        void FumaGround(int kind)
        {
            switch (kind)
            {
                case Game.FumaSlam: FloorBlow(0.06f, 7f); break;
                case Game.FumaBurst: FloorBlow(0.1f, 11f); break;
                case Game.FumaFall: FloorBlow(0.09f, 9f); break;
                default: FloorBlow(0.08f, 9f); break;
            }
        }
    }
}
