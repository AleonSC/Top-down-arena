using System.Collections.Generic;
using UnityEngine;

namespace Arena
{
    /// The DPS Ninja's Shuriken in the 3D view (Docs/ShurikenRework.md, the owner's picks; its rules: Core/SkipStars.cs, Core/GreatStar.cs):
    ///   Skipping Stars  each star with its stroke of ink, hopping from one to the next (SrStar); the single one flipping off into the air after its last; the
    ///                   two thrown out of the leap caught again (SrGlint)
    ///   Ride the Route  the Great Star under its rider: its spin, the sparks it grinds out, the furrow behind it and the ink it takes up (DrawStarRide, the
    ///                   floor's part of it), then off it and the star back in the hand
    /// The body's part (SrKeep, SrBegan) is played by NinjaMoves.cs and NinjaAlts.cs; the throws are NinjaMoves.cs's. Everyone's, on every screen, from the bullets,
    /// Player.StarRiding and FxKind.StarHit and StarCatch. Tools/Preview/ninja.sh shows it: fire:Shuriken, ride:Shuriken.
    public partial class ArenaApp
    {
        static readonly Rgba SrInk = new Rgba(0.66f, 0.58f, 1f), SrPale = new Rgba(0.93f, 0.93f, 1f), SrDeep = new Rgba(0.4f, 0.3f, 0.86f), SrSpark = new Rgba(1f, 0.82f, 0.5f), SrDust = new Rgba(0.62f, 0.58f, 0.52f);
        const float SrZ = 27f, SrHop = 10f, SrSize = 1.45f, SrSpin = 34f;           // how high a star flies, and how much higher in the middle of a skip; its size; rad/s
        const float SrTrail = 0.1f, SrFlip = 0.24f, SrFlipOut = 420f, SrFlipUp = 150f;  // s of ink behind it; s, px/s: flipping off
        const float SrBig = 1.5f, SrBigZ = 5f, SrBigSpin = 26f, SrBehind = 8f;      // the ridden star; px behind its rider, who so stands on it
        const float SrFurrow = 0.8f, SrHome = 0.13f, SrLand = 0.34f;                // s: the furrow stays; the star goes up into the hand; they land

        /// A star in the air, as this screen has seen it.
        sealed class SrFlight
        {
            public readonly List<Vector3> At = new List<Vector3>();
            public readonly List<float> T = new List<float>();
            public V2 Way, From;
            public float Leg, Born;  // px its skip is long (0: not skipping)
            public bool Seen;
        }

        /// A ride: where the star has been.
        sealed class SrRide
        {
            public readonly List<V2> At = new List<V2>();
            public readonly List<float> T = new List<float>();
            public float On = -9f, Last = -9f, Turn;  // as it began, and was last seen; how fast it's turning, rad/s
        }

        struct SrPuff { public V2 At; public float T; }

        readonly Dictionary<int, SrFlight> srFlights = new Dictionary<int, SrFlight>();
        readonly Dictionary<int, SrRide> srRides = new Dictionary<int, SrRide>();
        readonly List<SrPuff> srPuffs = new List<SrPuff>();
        readonly List<int> srGone = new List<int>();

        void SrForget()
        {
            srFlights.Clear(); srRides.Clear(); srPuffs.Clear();
        }

        /// KtTrails draws this shot (so its flat look, its trail and its flash are not).
        bool SrDraws(byte kind) => Ef3D && fxOn && (Game.IsSkipStar(kind) || kind == Defs.GreatStar || CwDraws(kind));  // (or a reworked Calling weapon's: CallingMoves.cs)

        // --- What this screen sees of them -----------------------------------------------------------------------------------------

        void SrSee(float now)
        {
            foreach (var f in srFlights.Values)
                f.Seen = false;
            foreach (var b in game.Bullets.Values)
            {
                if (!Game.IsSkipStar(b.Kind))
                    continue;
                if (!srFlights.TryGetValue(b.Id, out var f))
                {
                    srFlights[b.Id] = f = new SrFlight { Way = b.Vel.Normalized(), From = b.Pos, Born = now };
                    if (b.Kind == Defs.SkipStarTwin && game.Players.TryGetValue(b.Owner, out var p) && p.Pos.CloserThan(b.Pos, 90f))
                        srPuffs.Add(new SrPuff { At = p.Disp, T = now + 0.2f });  // (as the leap it was thrown from lands)
                }
                f.Seen = true;
                V2 way = b.Vel.Normalized();
                if (way.Dot(f.Way) < 0.9f)
                {
                    f.From = b.Pos;
                    f.Leg = SrLeg(b, way);
                }
                f.Way = way;
                float z = SrZ;
                if (f.Leg > 0f)
                    z += SrHop * Mathf.Sin(MathX.Pi * Mathf.Clamp01(f.From.DistanceTo(b.Pos) / f.Leg));
                if (f.T.Count > 0 && f.T[f.T.Count - 1] >= now)
                    continue;  // (the picture is held)
                f.At.Add(new Vector3(b.Pos.X, b.Pos.Y, z)); f.T.Add(now);
                while (f.T.Count > 2 && f.T[1] < now - SrTrail)
                {
                    f.At.RemoveAt(0); f.T.RemoveAt(0);
                }
            }
            srGone.Clear();
            foreach (var kv in srFlights)
                if (!kv.Value.Seen)
                    srGone.Add(kv.Key);
            foreach (int id in srGone)
                srFlights.Remove(id);
            srPuffs.RemoveAll(q => now - q.T > 0.6f || q.T > now + 1f);

            foreach (var p in game.Players.Values)
            {
                srRides.TryGetValue(p.Id, out var r);
                if (!p.StarRiding)
                {
                    if (r != null && (now - r.Last > SrFurrow + 0.3f || now < r.Last))
                        srRides.Remove(p.Id);
                    continue;
                }
                if (r == null || now - r.Last > 0.1f || now < r.Last)
                    srRides[p.Id] = r = new SrRide { On = now };
                int n = r.At.Count;
                if (n > 0 && r.T[n - 1] >= now)
                    continue;
                if (n > 1 && p.Disp.FartherThan(r.At[n - 1], 0.5f))
                {
                    float a = (r.At[n - 1] - r.At[n - 2]).Angle, turn = MathX.WrapPi((p.Disp - r.At[n - 1]).Angle - a) / Mathf.Max(0.001f, now - r.T[n - 1]);
                    r.Turn += (Mathf.Clamp(turn, -9f, 9f) - r.Turn) * 0.25f;
                }
                r.At.Add(p.Disp); r.T.Add(now); r.Last = now;
                while (r.T.Count > 2 && r.T[1] < now - SrFurrow)
                {
                    r.At.RemoveAt(0); r.T.RemoveAt(0);
                }
            }
        }

        /// How far the star has to go: to the first enemy ahead, else back to whose it is.
        float SrLeg(Bullet b, V2 way)
        {
            float best = Game.SkipStarReach + 60f;
            bool any = false;
            foreach (var e in game.Enemies.Values)
            {
                V2 d = e.Pos - b.Pos;
                float along = d.Dot(way);
                if (along > e.Radius + 6f && along < best && Mathf.Abs(d.Dot(way.Orthogonal())) < e.Radius)
                {
                    best = along; any = true;
                }
            }
            return any ? best : game.Players.TryGetValue(b.Owner, out var p) ? Mathf.Max(40f, p.Pos.DistanceTo(b.Pos)) : best;
        }

        /// Where it was at `t`.
        static V2 SrRideAt(SrRide r, float t)
        {
            int n = r.T.Count;
            if (n == 0)
                return V2.Zero;
            for (int i = n - 1; i > 0; i--)
                if (t >= r.T[i - 1])
                    return V2.Lerp(r.At[i - 1], r.At[i], Mathf.Clamp01((t - r.T[i - 1]) / Mathf.Max(0.0001f, r.T[i] - r.T[i - 1])));
            return r.At[0];
        }

        // --- Drawing: KtTrails ------------------------------------------------------------------------------------------------------

        void SrDraw(bool glow)
        {
            if (game == null || !fxOn)
                return;
            float now = KtClock;
            if (!glow)
                SrSee(now);
            foreach (var b in game.Bullets.Values)
                if (srFlights.TryGetValue(b.Id, out var f) && f.At.Count > 0)
                    SrStar(b, f, now, glow);
            foreach (var p in game.Players.Values)
                if (srRides.TryGetValue(p.Id, out var r) && r.T.Count > 0)
                {
                    SrUnder(p, r, now, glow);
                    SrGrind(p, r, now, glow);
                }
            foreach (var fx in FxOf(FxKind.StarHit))
                if (fx.Kind == FxKind.StarHit)
                    SrHit(fx, glow);
            foreach (var fx in FxOf(FxKind.StarCatch))
                if (fx.Kind == FxKind.StarCatch)
                    SrCaught(fx, glow);
            if (!glow)
                foreach (var q in srPuffs)
                    SrLanding(q.At, now - q.T);
        }

        /// A skipping star and its stroke of ink.
        void SrStar(Bullet b, SrFlight f, float now, bool glow)
        {
            int n = f.At.Count;
            Vector3 w = f.At[n - 1];
            float seen = TeammateShotAlpha(b);
            V2 c = new V2(w.x, w.y);
            if (!glow)
            {
                wpHot = SrPale.WithAlpha(0.25f);
                WpLoose("Shuriken", c, 0f, w.z, seen, SrSize, 0f, 0f, null, now * SrSpin + b.Id, SrInk);
                wpHot = default(Rgba);
            }
            EfBegin(c, w.z);
            const float wide = 7f * SrSize;
            for (int i = n - 1; i > 0; i--)
            {
                float k = 1f - (now - f.T[i]) / SrTrail, k2 = Mathf.Max(0f, 1f - (now - f.T[i - 1]) / SrTrail);
                if (k <= 0f)
                    break;
                SrStroke(f.At[i], f.At[i - 1], wide * k, wide * k2, k * seen, k2 * seen, glow);
            }
            if (glow)
                EfPuff(c, w.z, 9f * SrSize, SrInk.WithAlpha(0.4f * seen));
            EfEnd();
        }

        /// A piece of ink stroke: deep violet, pale in the middle.
        void SrStroke(Vector3 a, Vector3 b, float wa, float wb, float k, float k2, bool glow)
        {
            if (glow)
            {
                EfBar(a, b, wa * 1.5f, wb * 1.5f, SrInk.WithAlpha(0.3f * k), SrInk.WithAlpha(0.3f * k2));
                return;
            }
            EfBar(a, b, wa, wb, SrDeep.WithAlpha(0.55f * k), SrDeep.WithAlpha(0.55f * k2));
            EfBar(a, b, wa * 0.32f, wb * 0.32f, SrPale.WithAlpha(0.85f * k), SrPale.WithAlpha(0.85f * k2));
        }

        /// FxKind.StarHit: the cut, and a star done with its skips flipping off into the air.
        void SrHit(Effect fx, bool glow)
        {
            int what = Mathf.RoundToInt(fx.Pos2.Y), seed = (int)Mathf.Abs(fx.Pos.X * 31f + fx.Pos.Y * 17f) % 9973;
            V2 d = V2.FromAngle(fx.Radius);
            float k = what == Game.StarHitRide ? 1.1f : what == Game.StarHitFirst ? 1f : 0.85f;
            oaCol = SrInk;
            var at = new Vector3(fx.Pos.X - d.X * 7f, fx.Pos.Y - d.Y * 7f, SrZ + 1f);
            EfBegin(new V2(at.x, at.y), at.z);
            OaHit(at, fx.Radius, k, fx.T, seed, glow);
            EfEnd();
            if (what != Game.StarHitLast || fx.T >= SrFlip)
                return;
            Vector3 w = SrFlipAt(fx.Pos, d, fx.T), was = w;
            float left = 1f - fx.T / SrFlip;
            V2 c = new V2(w.x, w.y);
            if (!glow)
                WpLoose("Shuriken", c, 0f, w.z, Mathf.Clamp01(left * 2.5f), SrSize, 0f, fx.T * 9f, null, fx.T * SrSpin + seed, SrInk);
            EfBegin(c, w.z);
            for (int i = 1; i <= 7; i++)
            {
                float t = fx.T - 0.011f * i;
                if (t < 0f)
                    break;
                Vector3 q = SrFlipAt(fx.Pos, d, t);
                float a = (1f - (i - 1f) / 7f) * left, a2 = (1f - i / 7f) * left;
                SrStroke(was, q, 7f * SrSize * a, 7f * SrSize * a2, 0.6f * a, 0.6f * a2, glow);
                was = q;
            }
            EfEnd();
        }

        static Vector3 SrFlipAt(V2 from, V2 d, float t) => new Vector3(from.X + d.X * SrFlipOut * t, from.Y + d.Y * SrFlipOut * t, SrZ + SrFlipUp * t);

        /// FxKind.StarCatch: a star home in the hand; the Great Star's rider lands.
        void SrCaught(Effect fx, bool glow)
        {
            if (!game.Players.TryGetValue(Mathf.RoundToInt(fx.Pos2.X), out var p) || p.Downed)
                return;
            bool big = Mathf.RoundToInt(fx.Pos2.Y) == Game.StarCatchBig;
            V2 hand = p.Disp + V2.FromAngle(p.Aim) * 16f;
            if (!big)
            {
                SrGlint(new Vector3(hand.X, hand.Y, 28f), fx.T, 1f, glow);
                return;
            }
            if (fx.T < SrHome && !glow)  // (up after them, into the hand)
            {
                float u = fx.T / SrHome;
                V2 at = p.Disp + new V2(0f, -SrBehind * (1f - u));
                WpLoose("GreatStar", at, 0f, SrBigZ + 52f * u, 1f, Mathf.Lerp(SrBig, 0.95f, u), 0f, 0f, null, KtClock * SrBigSpin, SrInk);
            }
            SrGlint(new Vector3(p.Disp.X, p.Disp.Y, 56f), fx.T - SrHome + 0.03f, 1.5f, glow);
            if (!glow)
                SrLanding(p.Disp, fx.T - SrLand + 0.02f);
        }

        void SrGlint(Vector3 w, float a, float k, bool glow)
        {
            float u = a / 0.22f;
            if (u < 0f || u > 1f)
                return;
            V2 c = new V2(w.x, w.y);
            EfBegin(c, w.z);
            if (glow)
                EfPuff(c, w.z, 20f * k * (1f - u), SrInk.WithAlpha(0.6f * (1f - u)));
            else
                for (int i = 0; i < 4; i++)
                {
                    float g = i * MathX.Pi / 2f + 0.5f, l = (i % 2 == 0 ? 20f : 12f) * k * Mathf.Sin(MathX.Pi * Mathf.Min(1f, u + 0.25f));
                    EfBar(w, w + new Vector3(Mathf.Cos(g) * l, 0f, Mathf.Sin(g) * l), 3f * (1f - u), 0.3f, Rgba.White.WithAlpha(1f - u), SrInk.WithAlpha(0f));
                }
            EfEnd();
        }

        /// Dust where they come down.
        void SrLanding(V2 c, float a)
        {
            if (a < 0f || a > 0.5f)
                return;
            EfBegin(c, 5f);
            for (int i = 0; i < 9; i++)
            {
                float g = i * MathX.Tau / 9f, v = a / (0.35f + 0.1f * EfNoise(i));
                if (v < 1f)
                    EfPuff(c + V2.FromAngle(g) * (8f + 22f * KnUp(v)), 3f + 7f * v, 4f + 7f * v, SrDust.WithAlpha(0.3f * (1f - v)));
            }
            EfEnd();
        }

        /// The Great Star under its rider, its four points leaving light.
        void SrUnder(Player p, SrRide r, float now, bool glow)
        {
            if (!p.StarRiding)
                return;
            V2 c = p.Disp + new V2(0f, -SrBehind);
            if (!glow)
            {
                wpHot = SrInk.WithAlpha(0.3f);
                WpLoose("GreatStar", c, 0f, SrBigZ, 1f, SrBig, 0f, 0f, null, now * SrBigSpin, SrInk);
                wpHot = default(Rgba);
            }
            EfBegin(c, SrBigZ);
            const float R = 18.5f * SrBig, step = 0.0055f;
            for (int b = 0; b < 4; b++)
            {
                Vector3 was = SrTip(r, now, b, R);
                for (int i = 1; i <= 9 && now - step * i >= r.T[0]; i++)
                {
                    Vector3 q = SrTip(r, now - step * i, b, R);
                    float k = 1f - (i - 1f) / 9f, k2 = 1f - i / 9f;
                    EfBar(was, q, (glow ? 9f : 4.5f) * k, (glow ? 9f : 4.5f) * k2, (glow ? SrInk : SrPale).WithAlpha((glow ? 0.28f : 0.7f) * k), SrInk.WithAlpha((glow ? 0.28f : 0.7f) * k2));
                    was = q;
                }
            }
            if (glow)
                EfPuff(c, SrBigZ, 30f * SrBig, SrInk.WithAlpha(0.35f));
            EfEnd();
        }

        static Vector3 SrTip(SrRide r, float t, int blade, float R)
        {
            V2 o = SrRideAt(r, t);
            float g = t * SrBigSpin + blade * MathX.Pi / 2f;
            return new Vector3(o.X + Mathf.Cos(g) * R, o.Y - SrBehind + Mathf.Sin(g) * R, SrBigZ + 2f);
        }

        /// The sparks it grinds out of the floor.
        void SrGrind(Player p, SrRide r, float now, bool glow)
        {
            float from = r.On + 0.05f, to = r.Last;
            if (now > to + 0.3f)
                return;
            V2 c = SrRideAt(r, now);
            EfBegin(c, 7f);
            if (glow)
            {
                if (p.StarRiding)
                    EfPuff(c, 7f, 13f + 3f * Mathf.Sin(now * 70f), SrSpark.WithAlpha(0.35f));
                EfEnd();
                return;
            }
            const int n = 15;
            const float life = 0.26f;
            for (int i = 0; i < n; i++)
            {
                float born = (Mathf.Floor(now / life - i / (float)n) + i / (float)n) * life, a = now - born;
                if (born < from || born > to || a < 0f || a > life)
                    continue;
                int seed = i * 31 + (int)(born * 1000f) % 9973;
                V2 o = SrRideAt(r, born), d = V2.FromAngle(born * 40f + i * 2.4f), dir = d * 0.5f + d.Orthogonal() * 0.86f;
                float sp = 115f + 95f * Mathf.Abs(EfNoise(seed)), vz = 50f + 60f * EfNoise(seed + 3), z = 7f + vz * a - 420f * a * a, v = a / life, back = 0.045f * sp;
                if (z < 1f)
                    continue;
                V2 q = o + d * 20f + dir * (sp * a);
                EfBar(new Vector3(q.X, q.Y, z), new Vector3(q.X - dir.X * back, q.Y - dir.Y * back, Mathf.Max(0.5f, z - (vz - 840f * a) * 0.03f)), 2.2f * (1f - v), 0.3f, Rgba.White.Mix(SrSpark, v).WithAlpha(1f), SrSpark.WithAlpha(0f));
            }
            EfEnd();
        }

        /// The floor's part of a ride, under everyone (WorldRenderer.cs): the ink still ahead of it, which it takes up, and the furrow behind it.
        void DrawStarRide(Player p, float t)
        {
            if (p.StarRiding && game.StarRideOf(p.Id, out var line, out float gone, out float outLen) && gone < outLen)
                StarInk(line, gone, outLen, t, p.Id == game.MyId ? 1f : 0.55f);
            if (!srRides.TryGetValue(p.Id, out var r))
                return;
            float now = KtClock;
            for (int i = 1; i < r.At.Count; i++)
            {
                float k = 1f - (now - r.T[i]) / SrFurrow;
                if (k <= 0f || r.T[i] < r.On + 0.08f)
                    continue;
                Line(r.At[i - 1], r.At[i], 15f * k, new Rgba(0.04f, 0.03f, 0.08f, 0.42f * k));
                Line(r.At[i - 1], r.At[i], 4f * k, SrInk.WithAlpha(0.75f * k * k));
            }
        }

        // --- The body (NinjaAlts.cs plays it) ---------------------------------------------------------------------------------------

        static readonly NjMove
            // the free hand out to the cursor, the star hauled back behind it
            SrPen = "g 0 0|h 0 -16 21 30,2 -18 21 28,4 -16 21 30|b 0 142 22|l 0 24 -1 32,2 25 -1 33,4 24 -1 32|c 0 10,2 11,4 10|n 0 18|w 0 32|s 0 -3,2 3,4 -3|u 0 0|R 0 -14 11 0|L 0 13 -9 0",
            // slung down flat, and up onto it in the same step
            SrOn = "h 0 -12 20 22,.04 14 18 10,.08 24 8 10,.2 -4 24 36|b 0 100 0,.04 30 0,.08 0 0,.2 120 20|l 0 0 -10 30,.08 -6 -18 30,.2 12 -18 34|c 0 11,.08 10,.13 2,.22 8|n 0 24,.08 38,.22 12|w 0 44,.08 -28,.2 50|s 0 0|u 0 0,.05 4,.11 17,.2 13"
                + "|R 0 -14 9 0,.08 -12 6 4,.16 -10 4 0|L 0 14 -8 0,.08 8 -5 5,.16 11 -3 0",
            // side on, low, the arms out and riding it
            SrStand = "g 0 0|h 0 -4 24 36,.3 -12 22 34,.6 -6 25 38,.9 -13 22 33,1.2 -4 24 36|b 0 120 20|l 0 12 -18 34,.3 18 -12 30,.6 12 -20 36,.9 18 -12 30,1.2 12 -18 34|c 0 9,.6 7,1.2 9|n 0 15,.6 9,1.2 15|w 0 50|s 0 0|u 0 13|R 0 -10 4 0|L 0 11 -3 0",
            // off it, high and round, the star up into the hand and back on the shoulder
            SrOff = "h 0 -6 22 36,.06 6 20 48,.19 14 14 50,.35 -6 16 34,.55 5 14 36|b 0 120 20,.19 60 60,.35 150 30,.55 165 40|l 0 14 -18 34,.06 6 -18 44,.34 15 -9 14,.55 13 -10 21|c 0 8,.05 2,.17 6,.34 12,.55 4|n 0 12,.05 0,.17 20,.34 38,.55 8|w 0 50,.1 10,.55 26|s 0 0|u 0 13,.13 34,.34 0|y 0 0,.32 -360"
                + "|R 0 -10 4 0,.06 -4 6 5,.17 4 5 9,.34 -11 8 0|L 0 11 -3 0,.06 5 -6 7,.17 7 -5 10,.34 9 -8 0",
            // both hands out for the two on their way home
            SrCup = "g 0 0|h 0 22 12 34|b 0 20 40|l 0 20 -12 34|c 0 7|n 0 14|w 0 0|R 0 -11 8 0|L 0 11 -8 0";

        /// NjAltBegan, the Shuriken's: onto the Great Star, and off it. `b.Rode`: it was on it a frame ago.
        KtClip SrBegan(Player p, NjBody b, bool fresh)
        {
            bool was = b.Rode;
            b.Rode = p.StarRiding;
            return fresh || was == b.Rode ? null : (b.Rode ? SrOn : SrOff).Clip;
        }

        /// NjAltKeep, the Shuriken's: what it keeps to over the stance's: drawing the route, riding it, waiting for its two stars. How far it's in one.
        float SrKeep(Player p, NjBody b, float now, float dt, float[] v)
        {
            bool still = !p.Downed && !p.StarRiding, draws = p.Id == game.MyId && game.GreatStarRoute.Count > 0;  // (nobody else sees it drawn)
            b.Draws = Mathf.MoveTowards(b.Draws, still && draws && GreatStarHeld(p) ? 1f : 0f, dt / 0.14f);
            b.Rides = Mathf.MoveTowards(b.Rides, p.StarRiding ? 1f : 0f, dt / 0.08f);
            b.Cups = Mathf.MoveTowards(b.Cups, still && !game.HoldingFire(p) && p.StarStance == 0 && SrTwinsOut(p) ? 1f : 0f, dt / 0.16f);
            float on = Mathf.Max(SrPose(SrCup, KtSoft(b.Cups), 0f, v), Mathf.Max(SrPose(SrPen, KtSoft(b.Draws), now % 4f, v), SrPose(SrStand, KtSoft(b.Rides), now % 1.2f, v)));
            if (b.Rides > 0f && srRides.TryGetValue(p.Id, out var r))  // (it leans into the turns)
            {
                v[KtSide] += Mathf.Clamp(r.Turn * 3.2f, -16f, 16f) * b.Rides;
                v[KtPitch] += 1.5f * Mathf.Sin(now * 41f) * b.Rides;
            }
            return on;
        }

        static float SrPose(NjMove move, float on, float t, float[] v)
        {
            if (on <= 0f)
                return 0f;
            var c = move.Clip;
            for (int k = 0; k < KtN; k++)
                if (c.T[k] != null)
                    v[k] += (c.At(k, t, v[k]) - v[k]) * on;
            return on;
        }

        /// The two stars of a third throw are still out.
        bool SrTwinsOut(Player p)
        {
            foreach (var b in game.Bullets.Values)
                if (b.Kind == Defs.SkipStarTwin && b.Owner == p.Id)
                    return true;
            return false;
        }

        /// What its right hand holds (HeldWeaponsBlender.cs): 0 nothing, 1 a star, 2 the Great Star; `drawn`: how far that is off the shoulder.
        int SrInHand(Player p, out float drawn)
        {
            drawn = 0f;
            var b = NjOn(p) && !PwLone ? NjOf(p) : null;
            if (Game.InGreatStar(p))
            {
                if (!GreatStarHeld(p))
                    return 0;
                if (srRides.TryGetValue(p.Id, out var r) && KtClock >= r.Last && KtClock - r.Last < SrHome)
                    return 0;  // (on its way up into it)
                drawn = b == null ? 0f : KtSoft(b.Draws);
                return 2;
            }
            if (b == null)
                return 1;
            return KtClock - b.Took >= 0f && KtClock - b.Took < 0.12f || SrTwinsOut(p) && b.Wound < 0.3f ? 0 : 1;  // (just thrown; both out, till the next is drawn)
        }
    }
}
