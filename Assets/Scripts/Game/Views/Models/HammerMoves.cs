using System.Collections.Generic;
using UnityEngine;

namespace Arena
{
    /// The Warhammer's moves (rules: Core/Warhammer.cs; the body's clips: KnightClips.cs), drawn off its effects:
    ///   - FxKind.HammerSwing: who is playing which step (HamPlaying).
    ///   - FxKind.HammerSwingHit: sparks on each enemy struck, and Batter Up's ball leaves a tail of light and rings of air (HkBall).
    ///   - FxKind.Jab in Game.HammerBoomColor: the Slam or an aftershock landing: light, a wave, dust and lumps of floor (HkSlam); its crater and
    ///     cracks are on the floor pass (DrawHammerFloor, MeleeLooks.cs).
    /// HkDraw, in both passes of KtTrails (the 3D view). HamFeel: the sparks of the flat view.
    public partial class ArenaApp
    {
        static readonly Rgba HkDark = new Rgba(0.09f, 0.1f, 0.13f), HkStone = new Rgba(0.3f, 0.32f, 0.38f), HkLite = new Rgba(0.58f, 0.61f, 0.7f), HkDust = new Rgba(0.62f, 0.58f, 0.52f),
            HkAir = new Rgba(1f, 0.95f, 0.84f);
        const float HkTailTime = 0.18f, HkRingTime = 0.32f, HkBallHigh = 20f;  // s the tail trails, s a ring opens, px: the ball's middle over its feet

        static int HamStepOf(Effect fx) => Mathf.Clamp(Mathf.RoundToInt(fx.Radius) % 10, 1, Game.HamBat);

        /// The newest step of player `id` still playing, or null.
        Effect HamPlaying(int id)
        {
            Effect best = null;
            foreach (var fx in FxOf(FxKind.HammerSwing))
                if (fx.Kind == FxKind.HammerSwing && fx.T < fx.Dur && Mathf.FloorToInt(fx.Radius / 10f + 0.001f) == id && (best == null || fx.T < best.T))
                    best = fx;
            return best;
        }

        /// A FxKind.Jab that is the Warhammer's Slam or an aftershock of it.
        static bool IsHammerSlam(Effect fx) => fx.Kind == FxKind.Jab && SameRgb(fx.Color, Game.HammerBoomColor);

        /// KtTrails: the hammer's effects; `glow`: the additive pass.
        void HkDraw(bool glow)
        {
            foreach (var fx in game.Effects)
            {
                int seed = (int)Mathf.Abs(fx.Pos2.X * 7f + fx.Pos.Y * 13f) % 9973;
                if (IsHammerSlam(fx) && fx.T < 1.4f)
                {
                    EfBegin(fx.Pos2, 6f);
                    HkSlam(fx.Pos2, fx.Radius, 0.5f + 0.5f * Mathf.Clamp01((fx.Color.A - 0.2f) / 0.8f), fx.T, seed, glow);
                    EfEnd();
                }
                else if (fx.Kind == FxKind.HammerSwingHit && fx.T < fx.Dur)
                {
                    int code = Mathf.RoundToInt(fx.Pos2.Y);
                    seed = (int)Mathf.Abs(fx.Pos.X * 7f + fx.Pos.Y * 13f) % 9973;
                    float z = code == 1 ? 10f : code == 2 ? 26f : code == 3 ? 30f : 24f, size = code == 1 ? 0.8f : code == Game.HamBat ? 1.7f : code == Game.HamBowled ? 1f : 1.2f;
                    oaCol = Game.HamGold;
                    EfBegin(fx.Pos, z);
                    OaHit(new Vector3(fx.Pos.X, fx.Pos.Y, z), fx.Radius, size, fx.T, seed, glow);
                    EfEnd();
                    if (code == Game.HamBat)
                        HkBall(fx, glow);
                }
            }
        }

        /// What stands up off the floor when it's struck: light, a wave, dust, lumps of it.
        void HkSlam(V2 c, float r, float k, float a, int seed, bool glow)
        {
            float u = Mathf.Clamp01(a / 0.34f), grow = KnUp(u), fade = 1f - u;
            if (glow)
            {
                if (u < 1f)
                {
                    EfPuff(c, 8f, r * (0.45f + 0.4f * grow), Game.HamGold.WithAlpha(0.7f * fade * fade * k));
                    EfWave(c, r * grow, 22f * fade * k + 3f, Game.HamGold.WithAlpha(0.4f * fade * k));
                }
                return;
            }
            if (u < 1f)
            {
                EfWave(c, r * 1.04f * grow, (24f * fade + 4f) * k, Game.HamGold.WithAlpha(0.8f * fade));
                EfWave(c, r * grow, (10f * fade + 2f) * k, Rgba.White.WithAlpha(0.9f * fade));
                if (a < 0.09f)
                    EfPuff(c, 10f, r * 0.4f * (1f - a / 0.12f), new Rgba(1f, 0.97f, 0.88f, 0.95f));
            }
            for (int i = 0; i < 14; i++)
            {
                float g = i * MathX.Tau / 14f + 0.4f * EfNoise(seed + i * 5), v = Mathf.Clamp01(a / (0.7f + 0.25f * EfNoise(seed + i)));
                if (v < 1f)
                    EfPuff(c + V2.FromAngle(g) * (r * (0.3f + 0.75f * KnUp(v))), 5f + 16f * v, r * (0.11f + 0.13f * v), HkDust.WithAlpha(0.3f * k * (1f - v)));
            }
            const int n = 16;
            for (int i = 0; i < n; i++)
            {
                float g = i * MathX.Tau / n + 0.4f * EfNoise(seed + i * 7), sp = 0.75f + 0.35f * EfNoise(seed + i * 11), z = (190f * a - 400f * a * a) * (0.8f + 0.35f * EfNoise(seed + i * 17)) * k;
                if (z < 0f)
                    continue;
                EfUp(z + 3f);
                EfRock(c + V2.FromAngle(g) * (r * (0.2f + 1.25f * a) * sp), (2.8f + 2f * sp) * k, seed + i, HkDark, HkStone, HkLite, Game.HamGold.WithAlpha(0.35f), 1f);
                EfUp();
            }
        }

        /// DrawHammerFloor: the cracks running out from the crater, hot at first.
        void HkCracks(V2 c, float r, float pw, float a, int seed)
        {
            float cool = Mathf.Clamp01(1f - (a - 0.7f) / 1f);
            if (cool <= 0f)
                return;
            for (int i = 0; i < 9; i++)
            {
                float g = i * MathX.Tau / 9f + 0.3f * EfNoise(seed + i), len = r * (0.7f + 0.25f * EfNoise(seed + i * 5)) * KnUp(a / 0.09f), wide = 4.6f * pw;
                V2 was = c;
                for (int k = 1; k <= 4; k++)
                {
                    V2 q = c + V2.FromAngle(g + 0.16f * EfNoise(seed + i * 9 + k)) * (len * k / 4f);
                    float w = wide * (1f - 0.75f * k / 4f);
                    Line(was, q, w, new Rgba(0.02f, 0.02f, 0.03f, 0.88f * cool));
                    if (a < 0.6f)
                        Line(was, q, w * 0.4f, Game.HamGold.WithAlpha(1f - a / 0.6f));
                    was = q;
                }
            }
        }

        // --- Batter Up's ball -------------------------------------------------------------------------------------------------

        /// The way one enemy flew, noted as it goes (a wall, or its death, ends it early).
        sealed class HkFlight
        {
            public int Id = -1;
            public readonly List<Vector3> At = new List<Vector3>();
            public readonly List<float> T = new List<float>();
        }
        readonly Dictionary<Effect, HkFlight> hkFlights = new Dictionary<Effect, HkFlight>();
        readonly List<Effect> hkDone = new List<Effect>();

        void HkForget() => hkFlights.Clear();

        /// The flight that `fx` (the bat landing) began: whoever stood there, followed.
        HkFlight HkFlightOf(Effect fx)
        {
            if (hkFlights.TryGetValue(fx, out var f))
                return f;
            foreach (var old in hkFlights.Keys)
                if (old.T >= old.Dur)
                    hkDone.Add(old);
            foreach (var old in hkDone)
                hkFlights.Remove(old);
            hkDone.Clear();
            hkFlights[fx] = f = new HkFlight();
            if (fx.T > 0.15f)
                return f;  // (seen too late: nobody to follow)
            float best = 34f;
            foreach (var e in game.Enemies.Values)
            {
                float off = (e.Pos - V2.FromAngle(fx.Radius) * (e.Radius * 0.6f)).DistanceTo(fx.Pos);
                if (e.Hp > 0f && off - fx.T * 700f < best)
                {
                    best = off - fx.T * 700f;
                    f.Id = e.Id;
                }
            }
            return f;
        }

        void HkBall(Effect fx, bool glow)
        {
            var f = HkFlightOf(fx);
            int n = f.T.Count;
            if (!glow && fx.T < Game.HamBatTime + 0.08f && game.Enemies.TryGetValue(f.Id, out var e) && (n == 0 || fx.T > f.T[n - 1] + 0.004f))
            {
                var at = new Vector3(e.Disp.X, e.Disp.Y, HkBallHigh + LiftOf(e));
                if (n == 0 || (at - f.At[n - 1]).sqrMagnitude > 1f)
                {
                    f.At.Add(at);
                    f.T.Add(fx.T);
                    n++;
                }
            }
            if (n < 2)
                return;
            const float r = 13f;
            for (int i = 1; i < n; i++)
            {
                float k = 1f - (fx.T - f.T[i]) / HkTailTime;
                if (k <= 0f || k > 1f)
                    continue;
                Vector3 a = f.At[i - 1], b = f.At[i];
                EfBegin(new V2(b.x, b.y), b.z);
                if (glow)
                    EfBar(a, b, r * 3f * k, r * 3f * k, Game.HamGold.WithAlpha(0.35f * k), Game.HamGold.WithAlpha(0.35f * k));
                else
                {
                    EfBar(a, b, r * 1.7f * k, r * 1.8f * k, Game.HamGold.WithAlpha(0.55f * k), Game.HamGold.WithAlpha(0.6f * k));
                    EfBar(a, b, r * 0.7f * k, r * 0.75f * k, Rgba.White.WithAlpha(0.8f * k), Rgba.White.WithAlpha(0.85f * k));
                }
                EfEnd();
            }
            if (glow)
                return;
            for (int i = 0; i < 4; i++)  // rings of air it went through
            {
                float t = 0.02f + Game.HamBatTime * i / 4f, u = (fx.T - t) / HkRingTime;
                int j = 0;
                while (j < n && f.T[j] < t)
                    j++;
                if (u < 0f || u >= 1f || j == 0 || j >= n)
                    continue;
                Vector3 c = f.At[j], was = Vector3.zero;
                V2 side = (new V2(c.x, c.y) - new V2(f.At[j - 1].x, f.At[j - 1].y)).Normalized().Orthogonal();
                EfBegin(new V2(c.x, c.y), c.z);
                for (int s = 0; s <= 20; s++)
                {
                    float g = s * MathX.Tau / 20f, open = 8f + 26f * KnUp(u);
                    var q = new Vector3(c.x + side.X * Mathf.Cos(g) * open, c.y + side.Y * Mathf.Cos(g) * open, Mathf.Max(1f, c.z + Mathf.Sin(g) * open));
                    if (s > 0)
                        EfBar(was, q, 3f * (1f - u), 3f * (1f - u), HkAir.WithAlpha(0.8f * (1f - u)), Game.HamGold.WithAlpha(0.7f * (1f - u)));
                    was = q;
                }
                EfEnd();
            }
        }

        /// EffectFeel (Juice.cs), a new effect: the flat view's sparks (the 3D view draws its own: HkDraw).
        void HamFeel(Effect fx)
        {
            if (fx.Kind != FxKind.HammerSwingHit || In3D)
                return;
            bool big = Mathf.RoundToInt(fx.Pos2.Y) >= 2;
            Sparks(fx.Pos, Game.HamGold, big ? 18 : 11, big ? 340f : 280f, 0.4f, 2.4f);
            Ring(fx.Pos, big ? 44f : 34f, 0.25f, HkAir);
        }
    }
}
