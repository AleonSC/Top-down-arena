using System.Collections.Generic;
using UnityEngine;

namespace Arena
{
    /// Gale Wall in the 3D view (Core/GaleWall.cs has the rules, GaleWallLook.cs the look from above and the sounds), look A "Slipstream":
    ///   belt     nine lanes of streaks racing round the wall, out along its front and home along its back, curls thrown off its ends; taller, faster and
    ///            paler as it fills
    ///   caught   a ripple where a shot strikes (FxKind.GaleCatch); it cools from red to white and is carried along in a lane
    ///   marks    the time left as a line at its foot, the charge under the caster, the blast's reach on the caster's own screen
    ///   blast    every stream peels off the belt and flies down the cone, a shot at its head (FxKind.GaleBlast), gusts running along the floor
    /// The look keeps what it needs of each wall (GaleBelt), so a blast starts from the wall it was. FxCalm: fewer pieces.
    /// Preview: `Tools/Preview/cast.sh gale a:GaleWall`.
    public partial class ArenaApp
    {
        static readonly Rgba GaleDeep = new Rgba(0.1f, 0.4f, 0.5f), GaleMid = new Rgba(0.36f, 0.82f, 0.86f), GalePale = new Rgba(0.74f, 0.98f, 0.97f), GaleWhite = new Rgba(0.97f, 1f, 1f);
        static readonly Rgba GaleEmber = new Rgba(1f, 0.36f, 0.45f), GaleGrit = new Rgba(0.62f, 0.78f, 0.8f);
        const int GaleLanes = 9, GaleStreams = 34, GaleMostPts = 32;
        const float GaleLaneD = 9f;  // px from the wall's line to its front and its back

        /// A wall as this screen last saw it.
        sealed class GaleBelt
        {
            public Game Of;
            public int Id;
            public V2 Cast, By, C;     // where it was cast, its caster now, the middle of its arc
            public float Aim, Span;
            public float K, Ph, Last;  // its charge 0-1 (eased), how far the belt has run, when it was last drawn
            public readonly List<float> At = new List<float>();  // when each held shot was first seen

            public float Wide => Span * Game.GaleRadius;  // px from its middle to an end

            /// A spot of it: `u` -1..1 along it, `d` px out from its line, `z` up.
            public Vector3 Spot(float u, float d, float z) => EfV(C + V2.FromAngle(Aim + u * Span) * (Game.GaleRadius + d), z);

            public float LaneZ(int lane) => 5f + lane * (52f + 22f * K) / (GaleLanes - 1f);

            /// Round the belt, `s` 0..1: out along its front, round its end and home along its back. `wide`: how far it's open.
            public Vector3 Round(float s, float z, float deep, float wide)
            {
                float len = Wide * wide * 2f, turn = MathX.Pi * deep, x = Mathf.Repeat(s, 1f) * 2f * (len + turn), e = deep / Wide;
                if (x < len)
                    return Spot((x / len * 2f - 1f) * wide, deep, z);
                x -= len;
                if (x < turn)
                    return Spot(wide + e * Mathf.Sin(x / deep), deep * Mathf.Cos(x / deep), z);
                x -= turn;
                if (x < len)
                    return Spot((1f - x / len * 2f) * wide, -deep, z);
                x -= len;
                return Spot(-wide - e * Mathf.Sin(x / deep), -deep * Mathf.Cos(x / deep), z);
            }
        }

        readonly List<GaleBelt> galeBelts = new List<GaleBelt>();  // the walls up, and those just let go

        static float GaleRnd(int i) => GaleHash(i * 3 + 11);
        static float GaleOut(float u) { u = 1f - Mathf.Clamp01(u); return 1f - u * u * u; }
        static float GaleSmooth(float t, float a, float b) { float u = Mathf.Clamp01((t - a) / (b - a)); return u * u * (3f - 2f * u); }
        static float GaleLaneV(int lane) => 0.62f * (0.75f + 0.5f * GaleRnd(lane + 200));

        // --- Strokes: the points go in galePts, then one call draws them ------------------------------------------------------

        readonly Vector3[] galePts = new Vector3[GaleMostPts + 1], galeCam = new Vector3[GaleMostPts + 1], galeSide = new Vector3[GaleMostPts + 1];

        /// galePts 0..n into the camera's space, with the way across the stroke at each.
        void GaleLay(int n)
        {
            for (int i = 0; i <= n; i++)
            {
                galeCam[i] = EfCam(galePts[i]);
                galeSide[i] = EfAcross(galePts[Mathf.Max(i, 1)] - galePts[Mathf.Max(i, 1) - 1]);
            }
        }

        /// A streak along them: thin at both ends, `w` px thick `peak` of the way.
        void GaleStreak(int n, float w, float peak, Rgba col)
        {
            if (col.A <= 0.01f)
                return;
            Vector3 h0 = Vector3.zero;
            Color c0 = EfInk(col.WithAlpha(0f));
            for (int i = 1; i <= n; i++)
            {
                float u = i / (float)n, s = Mathf.Sqrt(Mathf.Clamp01(u < peak ? u / peak : (1f - u) / (1f - peak)));
                Vector3 h1 = galeSide[i] * (w * 0.5f * s);
                Color c1 = EfInk(col.WithAlpha(col.A * s));
                EfSolidAt(new V2((galePts[i].x + galePts[i - 1].x) * 0.5f, (galePts[i].y + galePts[i - 1].y) * 0.5f));
                EfQuadCam(galeCam[i - 1] + h0, galeCam[i] + h1, galeCam[i] - h1, galeCam[i - 1] - h0, c0, c1, c1, c0);
                EfSolidDone();
                h0 = h1; c0 = c1;
            }
        }

        /// A stream of wind along them: a soft halo, its body, a bright thread down its middle.
        void GaleWind(int n, float w, float peak, Rgba col, float a)
        {
            if (a <= 0.01f)
                return;
            GaleLay(n);
            GaleStreak(n, w * 2.1f, peak, col.WithAlpha(0.26f * a));
            GaleStreak(n, w, peak, col.Mix(GaleWhite, 0.25f).WithAlpha(0.75f * a));
            GaleStreak(n, w * 0.4f, peak, GaleWhite.WithAlpha(a));
        }

        /// A caught shot, `hot` 1 as it comes in to 0 once it's the wind's own, with a short wake from `was`.
        void GaleShot(Vector3 p, Vector3 was, float hot, float r, float a = 1f)
        {
            Rgba c = GalePale.Mix(GaleEmber, hot);
            V2 at = new V2(p.x, p.y);
            p.z = Mathf.Max(p.z, r);
            EfPuff(at, p.z, r * 2.6f, c.WithAlpha(0.4f * a));
            if ((p - was).sqrMagnitude > 1f)
                EfStick(was, p, 0.4f, r * 1.5f, c.WithAlpha(0f), c.WithAlpha(0.75f * a));
            const int segs = 10;  // a disc that shines by itself: white, its rim the shot's colour, a soft edge
            var unit = UnitCircle(segs);
            Vector3 m = EfCam(p);
            Rgba edge = c.Mix(GaleWhite, 0.15f);
            Color mid = EfInk(GaleWhite.WithAlpha(a)), rim = EfInk(edge.WithAlpha(a)), none = EfInk(edge.WithAlpha(0f));
            EfSolidAt(at);
            for (int i = 0; i < segs; i++)
            {
                Vector3 u = new Vector3(unit[i].X, unit[i].Y, 0f) * r, v = new Vector3(unit[i + 1].X, unit[i + 1].Y, 0f) * r;
                EfTriCam(m, m + u * 0.5f, m + v * 0.5f, mid, mid, mid);
                EfQuadCam(m + u * 0.5f, m + u, m + v, m + v * 0.5f, mid, rim, rim, mid);
                EfQuadCam(m + u, m + u * 1.2f, m + v * 1.2f, m + v, rim, none, none, rim);
            }
            EfSolidDone();
        }

        // --- The wall ---------------------------------------------------------------------------------------------------------

        /// Player p's wall as this screen keeps it, brought up to now. A new cast is a new one: the last may still be blasting.
        GaleBelt GaleBeltOf(Player p, float t)
        {
            galeBelts.RemoveAll(b => Mathf.Abs(t - b.Last) > 3f);
            GaleBelt belt = null;
            foreach (var b in galeBelts)
                if (b.Of == game && b.Id == p.Id && b.Cast.CloserThan(p.GalePos, 0.5f) && Mathf.Abs(b.Aim - p.GaleAim) < 0.01f && Mathf.Abs(t - b.Last) < 0.4f)
                    belt = b;
            if (belt == null)
                galeBelts.Add(belt = new GaleBelt { Of = game, Id = p.Id, Cast = p.GalePos, Aim = p.GaleAim, Last = t });
            float dt = Mathf.Clamp(t - belt.Last, 0f, 0.05f);
            belt.Last = t;
            belt.By = p.Pos;
            belt.C = Game.GaleCentre(p);
            belt.Span = Game.GaleSpan(p);
            int n = p.GaleDots.Count;
            if (belt.At.Count > n)
                belt.At.Clear();
            while (belt.At.Count < n)
                belt.At.Add(t);
            belt.K += (Mathf.Clamp01(n / (float)Game.GaleCapOf(p)) - belt.K) * Mathf.Min(1f, dt * 8f);
            belt.Ph += dt * GaleRush(belt);
            return belt;
        }

        static float GaleRush(GaleBelt b) => 1f + 1.4f * b.K;

        void DrawGaleWall3D(Player p, float t)
        {
            var b = GaleBeltOf(p, t);
            float age = Game.GaleTime - p.GaleT, a = Mathf.Clamp01(p.GaleT / 0.1f + 0.4f), open = GaleOut(age / 0.34f), k = b.K;
            GaleMarks(p, b, GaleOut(age / 0.35f), a, t);
            Vector3 mid = b.Spot(0f, 0f, 0f);
            V2 foot = new V2(mid.x, mid.y);
            EfBegin(foot, 20f);
            EfDown();
            FanGradient(foot, 110f + 40f * k, GaleMid.WithAlpha((0.13f + 0.17f * k) * a), GaleMid.WithAlpha(0f), 28);
            EfUp();

            // Its body: a faint sheet along its front and its back.
            float top = b.LaneZ(GaleLanes - 1) + 3f;
            const int panes = 24;
            for (int s = -1; s <= 1; s += 2)
            {
                Rgba body = (s > 0 ? GaleDeep : GaleMid).Mix(GalePale, 0.35f * k);
                float al = (s > 0 ? 0.3f : 0.13f) * a * open;
                for (int i = 0; i < panes; i++)
                {
                    Vector3 l = b.Spot((-1f + 2f * i / panes) * open, GaleLaneD * s, 1f), r = b.Spot((-1f + 2f * (i + 1) / panes) * open, GaleLaneD * s, 1f);
                    EfSheet(new V2(l.x, l.y), new V2(r.x, r.y), 1f, top, body.WithAlpha(al), body.WithAlpha(al * 0.35f));
                }
            }

            // The belt: streaks in every lane.
            int each = FxCalm ? 2 : 3;
            for (int lane = 0; lane < GaleLanes; lane++)
                for (int m = 0; m < each; m++)
                {
                    const int n = 30;
                    float z = b.LaneZ(lane), len = 0.2f + 0.1f * GaleRnd(lane * 3 + m), s0 = b.Ph * GaleLaneV(lane) + m / (float)each + GaleRnd(lane), w = lane % 3 == 0 ? 4.2f : lane % 3 == 1 ? 2.4f : 3f;
                    for (int i = 0; i <= n; i++)
                    {
                        float v = i / (float)n;
                        galePts[i] = b.Round(s0 + len * v, z + 1.8f * Mathf.Sin(v * 6f + lane + b.Ph * 3f), GaleLaneD + lane % 3 * 1.6f, Mathf.Max(0.02f, open));
                    }
                    GaleWind(n, w, 0.8f, lane % 2 == 0 ? GaleMid.Mix(GalePale, k) : GalePale, a * (lane % 3 == 1 ? 0.6f : 0.9f));
                }
            if (!FxCalm)
                for (int s = -1; s <= 1; s += 2)
                {
                    GaleCurls(b, s, open, a * open);
                    Vector3 end = b.Spot(0.8f * s, 0f, 0f);
                    for (int i = 0; i < 5; i++)  // grit off the floor at its ends
                    {
                        int seed = (s > 0 ? 3 : 31) + i;
                        float u = Mathf.Repeat(t / 0.5f + GaleRnd(seed + 40), 1f);
                        EfPuff(new V2(end.x, end.y) + V2.FromAngle(GaleRnd(seed) * MathX.Tau + u * 2f) * (12f * (0.5f + 1.1f * u)), 2f + 9f * u, 3f + 6f * u, GaleGrit.WithAlpha(a * open * u * (1f - u)));
                    }
                }

            // The shots it holds, each carried along in its lane.
            for (int i = 0; i < p.GaleDots.Count; i++)
                GaleShot(GaleHeldAt(p, b, i, t, t), GaleHeldAt(p, b, i, t - 0.07f, t), 1f - GaleSmooth(t - b.At[i], 0.1f, 0.9f), 2.8f);
            EfEnd();
        }

        /// Held shot i at time `at` (now, or just before it): from where it struck into its lane.
        static Vector3 GaleHeldAt(Player p, GaleBelt b, int i, float at, float now)
        {
            Game.GaleDot(p, i, out float lat, out float rad);
            int lane = Mathf.Min(GaleLanes - 1, (int)(GaleRnd(i) * GaleLanes));
            Vector3 there = b.Round((b.Ph + (at - now) * GaleRush(b)) * GaleLaneV(lane) + GaleRnd(i + 77), b.LaneZ(lane), 10f, 1f);
            return Vector3.Lerp(b.Spot(lat, rad * Game.GaleRadialSpread, PvShotLift), there, GaleSmooth(at - b.At[i], 0f, 0.45f));
        }

        /// The curls it throws off at one end (`s` -1 or 1).
        void GaleCurls(GaleBelt b, int s, float open, float a)
        {
            const int n = 16;
            V2 along = V2.FromAngle(b.Aim + s * b.Span).Orthogonal() * s, ahead = V2.FromAngle(b.Aim) * s;
            for (int m = 0; m < 3; m++)
            {
                float ph = Mathf.Repeat(b.Ph * 0.8f + m / 3f + (s > 0 ? 0f : 0.17f), 1f), z = b.LaneZ(2 + m * 3), r = 9f + 9f * ph;
                Vector3 end = b.Spot(s * open, 0f, z);
                V2 c = new V2(end.x, end.y) + along * (10f + 16f * ph);
                for (int i = 0; i <= n; i++)
                {
                    float v = i / (float)n, an = v * 5.2f;
                    galePts[i] = EfV(c + (along * Mathf.Cos(an) + ahead * Mathf.Sin(an)) * (r * (1f - 0.7f * v)), z + 3f * v);
                }
                GaleWind(n, 2f, 0.35f, GalePale, a * Mathf.Sin(ph * MathX.Pi) * 0.9f);
            }
        }

        /// The time left along its foot, the charge under the caster and, on the caster's own screen, where the blast will reach.
        void GaleMarks(Player p, GaleBelt b, float open, float a, float t)
        {
            float left = Mathf.Clamp01(p.GaleT / Game.GaleTime) * open;
            IndBand(b.C, Game.GaleRadius - 20f, 1.2f, b.Aim - b.Span * left, b.Span * 2f * left, 0.5f, 1.5f, GaleMid.WithAlpha(0.5f * a), GalePale.WithAlpha(0.55f * a));
            if (p.Downed)
                return;
            const float bw = 54f;
            V2 l = p.Disp + new V2(-bw * 0.5f, p.Def.BodyR + 14f);
            Line(l, l + new V2(bw, 0f), 5f, new Rgba(0.1f, 0.12f, 0.16f, 0.85f));
            if (b.K > 0.01f)
                Line(l, l + new V2(bw * b.K, 0f), 3.4f, GaleTint(b.K).Mix(Rgba.White, 0.3f));
            if (p.GaleDots.Count >= Game.GaleCapOf(p))
                Line(l, l + new V2(bw, 0f), 3.4f, Rgba.White.WithAlpha(0.5f + 0.5f * Mathf.Sin(t * 16f)));
            if (p.Id != game.MyId)
                return;
            float face = (p.AimAt - p.Pos).IsZero ? p.Aim : (p.AimAt - p.Pos).Angle, half = Game.GaleConeHalf, far = Game.GaleReach;
            var edge = GaleMid.WithAlpha(0.2f * a);
            for (int s = -1; s <= 1; s += 2)
                Line(p.Disp + V2.FromAngle(face + s * half) * 95f, p.Disp + V2.FromAngle(face + s * half) * far, 1.4f, edge);
            Arc(p.Disp, far, 1.4f, edge, 24, face - half, half * 2f);
        }

        // --- Its effects ------------------------------------------------------------------------------------------------------

        /// FxKind.GaleCatch: a ripple opening where the shot struck, facing out of the wall.
        void DrawGaleCatch3D(Effect fx)
        {
            float f = Mathf.Clamp01(fx.T / Mathf.Max(0.01f, fx.Dur)), r = 4f + 15f * GaleOut(f), aim = fx.Pos2.Y + MathX.Pi;
            Player by;
            if (game.Players.TryGetValue((int)fx.Pos2.X, out by) && by.GaleT > 0f)
                aim = by.GaleAim;
            V2 side = V2.FromAngle(aim).Orthogonal();
            const int n = 14;
            for (int k = 0; k < 2; k++)
            {
                for (int i = 0; i <= n; i++)
                {
                    float an = i * 2.7f / n + k * MathX.Pi + f * 4f;
                    galePts[i] = EfV(fx.Pos + side * (Mathf.Cos(an) * r), Mathf.Max(0.6f, PvShotLift + Mathf.Sin(an) * r));
                }
                GaleLay(n);
                GaleStreak(n, 2.4f, 0.6f, GaleWhite.WithAlpha(0.95f * (1f - f)));
            }
        }

        /// The wall a blast came from: the one let go there and then. None seen: one is made up where it would have stood.
        GaleBelt GaleBeltFor(Effect fx, float face)
        {
            GaleBelt best = null;
            float least = 250f;
            foreach (var b in galeBelts)
            {
                float off = b.By.DistanceTo(fx.Pos) + 300f * Mathf.Abs(game.AnimT - fx.T - b.Last);
                if (b.Of == game && off < least)
                {
                    least = off;
                    best = b;
                }
            }
            return best ?? new GaleBelt
            {
                C = fx.Pos - V2.FromAngle(face) * (Game.GaleRadius - Game.GaleFront), Aim = face, Span = Mathf.Asin(Game.GaleHalfWidth / Game.GaleRadius), K = Mathf.Clamp01(fx.Radius / Game.GaleCap),
            };
        }

        /// FxKind.GaleBlast: the belt comes apart and every stream of it flies down the cone.
        void DrawGaleBlast3D(Effect fx)
        {
            V2 o = fx.Pos, far = fx.Pos2 - fx.Pos;
            float face = far.Angle, reach = far.Length, half = Game.GaleConeHalf, q = fx.T, soft = 1f - Mathf.Clamp01((q - 0.05f) / 0.65f);
            var b = GaleBeltFor(fx, face);
            EfDown();
            FanGradient(o, reach * GaleOut(q / 0.3f), GalePale.WithAlpha(0.34f * soft), GaleMid.WithAlpha(0.03f * soft), 24, face - half, half * 2f);
            EfUp();
            GaleGusts(o, face, reach, q);

            int held = Mathf.Min(60, (int)fx.Radius), step = FxCalm ? 2 : 1;
            float a = 1f - Mathf.Clamp01((q - 0.5f) / 0.32f);
            const int n = 20;
            for (int i = 0; i < GaleStreams; i += step)
            {
                float u = (i + 0.5f) / GaleStreams * 2f - 1f, z = 5f + 64f * GaleRnd(i + 5), late = 0.12f * GaleRnd(i + 17), head = GaleOut((q - late) / 0.42f), tail = GaleSmooth(q - late, 0.1f, 0.55f);
                if (head <= tail + 0.01f)
                    continue;
                Vector3 s0 = b.Spot(u * 0.9f - 0.55f, 4f, z), s1 = b.Spot(u * 0.9f + 0.12f, 16f, z);
                V2 end = o + V2.FromAngle(face + u * half * 0.95f) * (reach * (0.86f + 0.14f * GaleRnd(i + 33)));
                for (int j = 0; j <= n; j++)
                    galePts[j] = GalePeel(s0, s1, end, z, i, tail + (head - tail) * j / n);
                GaleWind(n, i % 3 == 0 ? 6f : 3.4f, 0.85f, i % 2 == 0 ? GaleMid : GalePale, a);
                if (i < held)
                    GaleShot(GalePeel(s0, s1, end, z, i, head), GalePeel(s0, s1, end, z, i, Mathf.Max(0f, head - 0.05f)), 0f, 3f, a);
            }
        }

        /// `x` (0-1) of stream i's way: along the wall, off it past `s1`, to `end`.
        static Vector3 GalePeel(Vector3 s0, Vector3 s1, V2 end, float z, int i, float x)
        {
            V2 m = new V2(s1.x, s1.y), at = V2.Lerp(V2.Lerp(new V2(s0.x, s0.y), m, x), V2.Lerp(m, end, x), x);
            return EfV(at, Mathf.Max(0.6f, Mathf.Lerp(z, 9f + 16f * GaleRnd(i), x) + 5f * Mathf.Sin(x * 9f + i)));
        }

        /// The blast's gusts: streaks running out over the floor to its reach, behind a low wave.
        void GaleGusts(V2 o, float face, float reach, float q)
        {
            const int gusts = 26, n = 12;
            float half = Game.GaleConeHalf;
            for (int i = 0; i < gusts; i += FxCalm ? 2 : 1)
            {
                float an = face + ((i + 0.5f) / gusts * 2f - 1f) * half * 0.98f, late = 0.1f * GaleRnd(i), head = GaleOut((q - late) / 0.34f), tail = GaleOut((q - late - 0.13f) / 0.4f), z = 2f + 26f * GaleRnd(i + 60), sway = (GaleRnd(i + 90) - 0.5f) * 0.1f;
                if (head <= tail + 0.01f)
                    continue;
                for (int j = 0; j <= n; j++)
                {
                    float x = 50f + (reach - 55f) * (tail + (head - tail) * j / n);
                    galePts[j] = EfV(o + V2.FromAngle(an + sway * Mathf.Sin(x * 0.03f + i)) * x, z);
                }
                GaleLay(n);
                GaleStreak(n, 2.6f, 0.75f, GalePale.WithAlpha(0.33f));
            }
            float f = 1f - Mathf.Clamp01((q - 0.05f) / 0.37f);
            if (f > 0f)
                EfWave(o, reach * GaleOut(q / 0.32f), 30f * f + 6f, GalePale.WithAlpha(0.25f * f), 36, face - half, half * 2f, 0.6f);
        }

        /// Your own wall let go: the picked clip's shake (ClipFeel.cs). An ally's: none.
        void GaleFeel(Effect fx, Player me)
        {
            if (fx.Kind == FxKind.GaleBlast && me != null && fx.Pos.CloserThan(me.Pos, 40f))
                Rattle(4.5f, 0.3f);
        }
    }
}
