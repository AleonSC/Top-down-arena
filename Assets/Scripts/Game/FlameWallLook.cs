using System.Collections.Generic;
using UnityEngine;

namespace Arena
{
    /// The Tank Elementalist's Flame Wall (Core/Abilities/Elementalist/FlameWall.cs; Docs/FlameWallRework.md, "Firebreak"): what of it comes when.
    ///   the tear  the floor splits from its left end to its right behind the hand that drags across it: scorched, glowing, cracks running off it, its lips pushed up
    ///   the rise  the heave pulls the curtain up out of it, over its height and back, with a blast to both sides and a kick for whoever is near
    ///   it stands three sheets of running fire, tongues leaping off the top, smoke and embers; it flares up where a shot burns in it or an enemy comes through
    ///   the end   it sinks from its ends in, and the tear cools
    /// All of it is read from the zone and its FxKind.FlameWallHit effects; only how solid it is and its two kicks are kept (FlmVis). Top-down: DrawFlameWallFlat.
    public partial class ArenaApp
    {
        sealed class FlmVis { public float See = 1f; public bool Torn, Up; }

        const float FlmTall = 112f;
        const int FlmCols = 62, FlmRows = 15, FlmHitsMax = 12;
        readonly Dictionary<int, FlmVis> flmVis = new Dictionary<int, FlmVis>();
        readonly List<int> flmGone = new List<int>();
        readonly List<Effect> flmHits = new List<Effect>();                                            // what has hit the one being drawn
        readonly float[] flmFlare = new float[FlmCols + 1], flmHot = new float[FlmCols + 1];            // how much each column of it flares up from that, and how much hotter it is
        Vector3[] flmRow = new Vector3[FlmRows + 1], flmRowWas = new Vector3[FlmRows + 1];
        Color[] flmInk = new Color[FlmRows + 1], flmInkWas = new Color[FlmRows + 1];

        static float FlmS(float a, float b, float x) { float u = Mathf.Clamp01((x - a) / (b - a)); return u * u * (3f - 2f * u); }
        static float FlmNoise(float x, float y)
        {
            int i = Mathf.FloorToInt(x), j = Mathf.FloorToInt(y);
            float u = x - i, v = y - j;
            u = u * u * (3f - 2f * u);
            v = v * v * (3f - 2f * v);
            return Mathf.Lerp(Mathf.Lerp(Hash01(i, j), Hash01(i + 1, j), u), Mathf.Lerp(Hash01(i, j + 1), Hash01(i + 1, j + 1), u), v);
        }

        /// How far the floor is torn open at `u`, 0-1; nothing where it can't stand.
        float FlmTorn(Zone z, float u, float age, float over) => age > Game.FlameTear && game.FlameOpenAt(z, u) ? FlmS(0f, over, age - Game.FlameTornAt(u)) : 0f;

        /// How tall it stands at `u` (1: all of it): a low fire along the tear, up with the heave, over and back; going out from its ends in.
        float FlmHigh(Zone z, float u, float age)
        {
            if (!game.FlameOpenAt(z, u))
                return 0f;
            float q = (age - Game.FlameUp + 0.03f - Game.FlameSweep * u) / 0.2f;
            if (q <= 0f)
                return 0.13f * FlmTorn(z, u, age, 0.08f);
            float in_ = Mathf.Min(u, 1f - u), gone = Game.FlameEnd(z) + 2f * Game.FlameLast * in_;
            float up = q < 1f ? 1.28f * (1f - (1f - q) * (1f - q)) : 1f + 0.28f * Mathf.Exp(-3.4f * (q - 1f)) * Mathf.Cos(3.1f * (q - 1f));
            return Mathf.Max(0.13f, up) * (0.5f + 0.5f * FlmS(0f, 0.11f, in_)) * (1f - FlmS(gone - 0.25f, gone + 0.3f, age));
        }

        /// Whether it stands between the camera and somebody at `at`.
        bool FlmHides(Zone z, V2 at)
        {
            if (at.DistanceSq(z.Pos) > 90000f)
                return false;
            V2 back = new V2(-pvFwd.x, -pvFwd.y).Normalized();
            float from = Game.FlameGap(z, at, out _);
            for (float d = 15f; d < 110f; d += 15f)
                if (Game.FlameGap(z, at + back * d, out float u) * from < 0f && u > 0.02f && u < 0.98f)
                    return true;
            return false;
        }

        /// Every frame (Juice.cs): the kicks for whoever is near, and how solid it is drawn: thinner while it stands between the camera and an enemy,
        /// thinner still between the camera and you.
        void UpdateFlameWallLook()
        {
            var me = game.Me;
            foreach (var z in game.Zones.Values)
            {
                if (z.Kind != ZoneKind.FlameWall)
                    continue;
                float age = Game.FlameAge(z);
                if (!flmVis.TryGetValue(z.Id, out var v))
                    flmVis[z.Id] = v = new FlmVis { Torn = age > Game.FlameTear + 0.2f, Up = age > Game.FlameUp + 0.25f };
                float near = me == null ? 0f : (z.Owner == game.MyId ? 1f : 0.6f) * Mathf.Clamp01(1.5f - me.Pos.DistanceTo(z.Pos) / 450f), want = 1f;
                if (!v.Torn && age > Game.FlameTear)
                {
                    v.Torn = true;
                    Rattle(4f * near, 0.24f);
                }
                if (!v.Up && age > Game.FlameUp)
                {
                    v.Up = true;
                    Rattle(12f * near, 0.26f);
                }
                if (me != null && !me.Downed && FlmHides(z, me.Disp))
                    want = 0.45f;
                else
                    foreach (var e in game.Enemies.Values)
                        if (e.Hp > 0f && FlmHides(z, e.Disp))
                        {
                            want = 0.7f;
                            break;
                        }
                v.See += (want - v.See) * Mathf.Min(1f, 6f * Time.deltaTime);
            }
            if (flmVis.Count == 0)
                return;
            flmGone.Clear();
            foreach (int id in flmVis.Keys)
                if (!game.Zones.TryGetValue(id, out var z) || z.Kind != ZoneKind.FlameWall)
                    flmGone.Add(id);
            foreach (int id in flmGone)
                flmVis.Remove(id);
        }

        /// Its light on the arena: three of them along it (LightingLook.cs).
        void FlameWallLight(Zone z, float t)
        {
            float age = Game.FlameAge(z), flick = 0.88f + 0.08f * Mathf.Sin(t * 17f + z.Id) + 0.04f * Mathf.Sin(t * 31f + z.Id * 2.3f);
            for (int i = 0; i < 3; i++)
            {
                float u = 0.18f + 0.32f * i;
                AddLight(Game.FlameAt(z, u), 165f, FireLightA * 0.72f * flick * Mathf.Min(1f, FlmHigh(z, u, age)), FireLight);
            }
        }

        /// ZoneKind.FlameWall.
        void DrawFlameWall(Zone z, float t)
        {
            float age = Game.FlameAge(z);
            if (age < Game.FlameTear)
                return;
            flmHits.Clear();
            foreach (var fx in game.Effects)
                if (fx.Kind == FxKind.FlameWallHit && (int)fx.Pos2.X == z.Id)
                    flmHits.Add(fx);
            if (flmHits.Count > FlmHitsMax)
                flmHits.RemoveRange(0, flmHits.Count - FlmHitsMax);
            if (!Ef3D || !fxOn)
            {
                DrawFlameWallFlat(z, age, t);
                return;
            }
            float cool = FlmS(Game.FlameEnd(z), z.Duration, age), see = flmVis.TryGetValue(z.Id, out var v) ? v.See : 1f;
            FlmFloor(z, age, cool);
            FlmLips(z, age, cool);
            FlmSheets(z, age, t, see);
            FlmOffTop(z, age, t, see);
            if (age < Game.FlameTear + Game.FlameTearFor + 0.07f)
                FlmTearHead(z, age);
            if (age > Game.FlameUp && age < Game.FlameUp + 0.55f)
                FlmBlast(z, age - Game.FlameUp, t);
            foreach (var h in flmHits)
                FlmBurst(h, Game.FlameAway(z, h.Radius), t);
        }

        /// The floor: scorched, lit by it, the tear and the cracks running off it.
        void FlmFloor(Zone z, float age, float cool)
        {
            EfBegin(Game.FlameAt(z, 0.5f));
            EfDown();
            for (int i = 0; i < 16; i++)
            {
                float u = (i + 0.5f) / 16f, on = FlmTorn(z, u, age, 0.1f);
                if (on > 0f)
                    FanGradient(Game.FlameAt(z, u), 62f, new Rgba(0.05f, 0.03f, 0.025f, 0.34f * on * (1f - cool)), new Rgba(0.05f, 0.03f, 0.025f, 0f), 22);
            }
            for (int i = 0; i < 11; i++)
            {
                float u = (i + 0.5f) / 11f, on = FlmTorn(z, u, age, 0.1f) * (0.45f + 0.55f * FlmHigh(z, u, age)) * (1f - cool);
                if (on > 0.01f)
                    FanGradient(Game.FlameAt(z, u), 120f, new Rgba(1f, 0.4f, 0.08f, 0.17f * on), new Rgba(1f, 0.35f, 0.05f, 0f), 26);
            }
            float shut = 1f - FlmS(0.55f, 1f, cool);
            for (int k = 0; k < 4; k++)
            {
                float w = k == 0 ? 17f : k == 1 ? 11f : k == 2 ? 6.5f : 3f;
                Rgba c = k == 0 ? new Rgba(0.04f, 0.02f, 0.02f, 0.95f * shut) : FlHeat((k == 1 ? 0.42f : k == 2 ? 0.7f : 0.98f) * (1f - 0.85f * cool), k == 3 ? 1f - cool : (1f - 0.6f * cool) * shut);
                V2 was = V2.Zero;
                for (int i = 0; i <= 40; i++)
                {
                    float u = i / 40f, on = FlmTorn(z, u, age, 0.07f), thin = Mathf.Sqrt(Mathf.Clamp01(7f * Mathf.Min(u, 1f - u)));
                    V2 p = Game.FlameAt(z, u) + Game.FlameAway(z, u) * (4.5f * EfNoise(i * 3 + 1));
                    if (i > 0 && on > 0f)
                        Line(was, p, w * on * thin * (0.8f + 0.35f * Hash01(i, 5)) * (0.4f + 0.6f * shut), c);
                    was = p;
                }
            }
            for (int i = 0; i < 26; i++)
            {
                float u = (i + 0.3f + 0.5f * Hash01(i, 1)) / 26f, on = FlmTorn(z, u, age - 0.02f, 0.18f);
                if (on <= 0f)
                    continue;
                V2 p = Game.FlameAt(z, u), away = Game.FlameAway(z, u), o = (away * (i % 2 == 0 ? 1f : -1f) + away.Orthogonal() * (0.9f * EfNoise(i * 7))).Normalized();
                float l = (15f + 24f * Hash01(i, 2)) * on;
                for (int k = 1; k <= 3; k++)
                {
                    V2 to = p + (o + o.Orthogonal() * (0.5f * EfNoise(i * 11 + k))) * (l / 3f);
                    Line(p, to, 4.2f - k, new Rgba(0.04f, 0.02f, 0.02f, 0.9f * shut));
                    Line(p, to, (4.2f - k) * 0.5f, FlHeat(0.75f - 0.13f * k, 1f - cool));
                    p = to;
                }
            }
            EfUp();
            EfEnd();
        }

        /// The broken floor pushed up along both sides of the tear.
        void FlmLips(Zone z, float age, float cool)
        {
            Rgba lit = MtDark.Mix(MtFire, 0.75f * (1f - cool));
            for (int i = 0; i < 34; i++)
            {
                float u = (i + 0.6f * Hash01(i, 3)) / 34f, s = (4.5f + 6f * Hash01(i, 4)) * FlmTorn(z, u, age, 0.1f) * (1f - FlmS(0.55f, 1f, cool));
                if (s < 0.5f)
                    continue;
                V2 o = Game.FlameAway(z, u) * (i % 2 == 0 ? 1f : -1f), p = Game.FlameAt(z, u) + o * (8f + 3f * Hash01(i, 6));
                EfCrystal(EfV(p - o * (s * 0.5f), 0f), EfV(p + o * (s * 1.1f), s * (1.2f + 0.9f * Hash01(i, 7))), s * 1.1f, lit, MtCrust.Mix(MtLite, 0.5f * Hash01(i, 8)), 0.5f, 0.95f, 0.1f, 5);
            }
        }

        /// The curtain: a far sheet of fire, a near one, and a low hot one at the foot.
        void FlmSheets(Zone z, float age, float t, float see)
        {
            float calm = FxCalm ? 0.45f : 1f;
            for (int i = 0; i <= FlmCols; i++)
            {
                float u = i / (float)FlmCols, flare = 0f, hot = 0f;
                foreach (var h in flmHits)
                {
                    bool foe = h.Pos2.Y != 0f;
                    float dx = (u - h.Radius) * Game.FlameLong / (foe ? 30f : 21f), k = Mathf.Exp(-dx * dx) * (h.T < 0.08f ? h.T / 0.08f : Mathf.Max(0f, 1f - (h.T - 0.08f) / 0.62f));
                    flare += (foe ? 0.36f : 0.5f) * k;
                    hot += 0.45f * k;
                }
                flmFlare[i] = Mathf.Min(0.75f, flare) * calm;
                flmHot[i] = Mathf.Min(0.9f, hot);
            }
            V2 ahead = V2.FromAngle(z.Aim);
            float facing = ahead.X * pvFwd.x + ahead.Y * pvFwd.y < 0f ? -1f : 1f;  // (the far sheet is the one away from the camera, whichever side that's on)
            EfBegin(Game.FlameAt(z, 0.5f));
            for (int layer = 0; layer < 3; layer++)
            {
                float off = facing * (layer == 0 ? 8f : layer == 1 ? -5f : -9f), high = FlmTall * (layer == 0 ? 1.12f : layer == 1 ? 0.94f : 0.42f), thick = (layer == 0 ? 0.95f : layer == 1 ? 0.8f : 0.85f) * (layer == 2 ? 0.5f + 0.5f * see : see);
                bool drew = false;
                for (int i = 0; i <= FlmCols; i++)
                {
                    float u = i / (float)FlmCols, x = u * Game.FlameLong, H = high * FlmHigh(z, u, age) * (1f + flmFlare[i]) * (0.86f + 0.3f * FlmNoise(x / 34f + layer * 9f, t * 1.7f));
                    if (H < 0.5f)
                    {
                        drew = false;
                        continue;
                    }
                    V2 away = Game.FlameAway(z, u), on = Game.FlameAt(z, u), foot = on + away * off, along = away.Orthogonal();
                    EfSliceAt(on);  // (all three in the one slice, so they lie over each other in the same order all along it)
                    float end = FlmS(0f, 0.02f, Mathf.Min(u, 1f - u)) * Mathf.Clamp01(H / 6f);
                    for (int j = 0; j <= FlmRows; j++)
                    {
                        float v = j / (float)FlmRows, up = v * H, n = 0.62f * FlmNoise(x / 19f + layer * 17f, up / 30f - t * 3.4f) + 0.38f * FlmNoise(x / 9f - layer * 5f, up / 15f - t * 6.1f), side = (FlmNoise(x / 40f, up / 42f - t * 2.3f) - 0.5f) * 30f * v;
                        float heat = (layer == 2 ? 1.12f : layer == 1 ? 1.02f : 0.86f) - 0.86f * v + (n - 0.5f) * (0.75f + 0.95f * v) + flmHot[i] * (1f - v), a = FlmS(0.13f, 0.36f, heat) * (1f - FlmS(0.9f, 1f, v)) * thick * end;
                        flmRow[j] = EfCam(EfV(foot + along * side + away * (7f * (n - 0.5f) * v), up));
                        flmInk[j] = EfInk(FlHeat(heat * (layer == 0 ? 0.78f : 0.97f), a));
                    }
                    if (drew)
                        for (int j = 0; j < FlmRows; j++)
                            EfQuadCam(flmRowWas[j], flmRow[j], flmRow[j + 1], flmRowWas[j + 1], flmInkWas[j], flmInk[j], flmInk[j + 1], flmInkWas[j + 1]);
                    var row = flmRow;
                    flmRow = flmRowWas;
                    flmRowWas = row;
                    var ink = flmInk;
                    flmInk = flmInkWas;
                    flmInkWas = ink;
                    drew = true;
                }
            }
            EfEnd();
        }

        /// What comes off the top of it: tongues leaping, smoke, embers.
        void FlmOffTop(Zone z, float age, float t, float see)
        {
            for (int i = 0; i < 17; i++)
            {
                float u = (i + 0.5f) / 17f, k = t * (1.25f + 0.5f * Hash01(i, 9)) + Hash01(i, 10), f = k - Mathf.Floor(k), tall = FlmHigh(z, u, age);
                if (tall < 0.35f)
                    continue;
                int s = i * 31 + (int)Mathf.Floor(k);
                V2 p = Game.FlameAt(z, Mathf.Clamp01(u + 0.05f * EfNoise(s)));
                Vector3 lo = EfV(p, FlmTall * tall * (0.42f + 0.55f * f)), hi = lo + new Vector3(10f * EfNoise(s + 3), 0f, (30f + 26f * Hash01(s, 2)) * (1f - 0.5f * f));
                EfSolidAt(p);
                EfTongue(EfCam(lo), EfCam(hi) - EfCam(lo), (13f + 9f * Hash01(s, 4)) * (1f - 0.55f * f), 0.3f * EfNoise(s + 5), 0.8f - 0.35f * f, Mathf.Min(1f, 4f * f) * (1f - f * f) * see, t, i);
                EfSolidDone();
            }
            for (int i = 0; i < 9; i++)
            {
                float k = t * 0.62f + Hash01(i, 11), f = k - Mathf.Floor(k), u = (i + 0.5f) / 9f, tall = FlmHigh(z, u, age);
                if (tall > 0.3f)
                    EfPuff(Game.FlameAt(z, u) + new V2(9f * Mathf.Sin(k * 3f), 0f), FlmTall * tall * (0.95f + 0.55f * f), 11f + 17f * f, new Rgba(0.1f, 0.075f, 0.07f, 0.3f * Mathf.Min(1f, 3f * f) * (1f - f) * see));
            }
            for (int i = 0; i < (FxCalm ? 20 : 58); i++)
            {
                float k = t * (0.7f + 0.5f * Hash01(i, 12)) + Hash01(i, 13), f = k - Mathf.Floor(k), u = Hash01(i, 14 + (int)k % 977);
                if (FlmHigh(z, u, age) < 0.3f)
                    continue;
                V2 away = Game.FlameAway(z, u), p = Game.FlameAt(z, u) + away * (26f * EfNoise(i * 5 + (int)k) * (0.3f + f)) + away.Orthogonal() * (11f * Mathf.Sin(k * 7f));
                float up = 12f + 150f * f * (0.6f + 0.6f * Hash01(i, 15));
                EfStick(EfV(p, up), EfV(p + new V2(2f * Mathf.Cos(k * 7f), 0f), up + 5f), 0.8f, 2f * (1f - f), MtFire.WithAlpha(0.9f * (1f - f)), MtGold.Mix(MtWhite, 0.5f).WithAlpha(1f - f * f));
            }
        }

        /// The tear running across the floor with the hand that draws it.
        void FlmTearHead(Zone z, float age)
        {
            float u = Mathf.Clamp01((age - Game.FlameTear) / Game.FlameTearFor);
            if (!game.FlameOpenAt(z, u))
                return;
            V2 p = Game.FlameAt(z, u), back = Game.FlameAway(z, u).Orthogonal() * -1f;
            EfPuff(p, 8f, 26f, MtFire.WithAlpha(0.5f));
            EfPuff(p, 8f, 12f, MtWhite.WithAlpha(0.9f));
            int step = (int)(age * 60f);
            for (int i = 0; i < 16; i++)
            {
                V2 d = (back + V2.FromAngle(Hash01(i, 21 + step) * 6.3f) * 0.8f).Normalized();
                float l = 10f + 30f * Hash01(i, 22 + step);
                MtSpark(EfV(p + d * l, 6f + l * 0.7f), new Vector3(d.X * 9f, d.Y * 9f, 6f), 2.4f, 0.9f);
            }
        }

        /// The blast as it comes up: a wave off both sides, rolling fire and sparks thrown.
        void FlmBlast(Zone z, float rise, float t)
        {
            float k = rise / 0.55f, go = 1f - (1f - k) * (1f - k);
            EfBegin(Game.FlameAt(z, 0.5f));
            for (int s = 0; s < 2; s++)
                EfWave(Game.FlameMid(z), Game.FlameBow + (s == 0 ? 1f : -1f) * 70f * go, 26f * (1f - k), MtGold.WithAlpha(0.6f * (1f - k)), 36, z.Aim - Game.FlameSpan / 2f, Game.FlameSpan, s == 0 ? 0.4f : -0.4f);
            EfEnd();
            for (int i = 0; i < 20; i++)
            {
                float u = (i + 0.5f) / 20f;
                if (game.FlameOpenAt(z, u))
                    EfBillow(EfV(Game.FlameAt(z, u) + Game.FlameAway(z, u) * ((i % 2 == 0 ? 1f : -1f) * (12f + 42f * k)), 8f + 20f * k), 9f + 15f * k, 0.95f - 1.15f * k, 0.75f * (1f - k), t, i);
            }
            for (int i = 0; i < 20; i++)
            {
                float u = Hash01(i, 31), vz = 190f + 190f * Hash01(i, 32), up = vz * rise - 340f * rise * rise;
                if (up > 0f && game.FlameOpenAt(z, u))
                    MtSpark(EfV(Game.FlameAt(z, u) + Game.FlameAway(z, u) * (110f * EfNoise(i * 13) * rise), up), new Vector3(0f, 0f, (vz - 680f * rise) * 0.05f), 3.4f, 1f - k);
            }
        }

        /// A shot burnt up in it (thrown back the way it came), or an enemy come through (out on the caster's side).
        void FlmBurst(Effect h, V2 away, float t)
        {
            float a = h.T, k = a / 0.5f;
            if (k > 1f)
                return;
            bool foe = h.Pos2.Y != 0f;
            int s = (int)(h.Pos.X * 7f + h.Pos.Y * 13f);
            float big = foe ? 1.6f : 1f;
            V2 to = foe ? away * -1f : away;
            if (a < 0.14f)
            {
                float f = 1f - a / 0.14f;
                EfPuff(h.Pos, 22f, 24f * big, MtWhite.WithAlpha(0.95f * f));
                EfPuff(h.Pos, 22f, 42f * big, MtGold.WithAlpha(0.5f * f));
            }
            for (int i = 0; i < (foe ? 7 : 4); i++)
            {
                V2 d = (to + to.Orthogonal() * (0.8f * EfNoise(s + i))).Normalized();
                EfBillow(EfV(h.Pos + d * (38f * big * (1f - (1f - k) * (1f - k)) * (0.5f + 0.5f * Hash01(s, i))), 22f + 16f * k), (7f + 9f * k) * big, 1.05f - 1.3f * k, 0.9f * (1f - k), t, s + i);
            }
            for (int i = 0; i < 12; i++)
            {
                V2 d = (to + to.Orthogonal() * (1.5f * EfNoise(s + i * 3))).Normalized();
                float go = (90f + 150f * Hash01(s + i, 2)) * big, vz = 50f + 130f * Hash01(s + i, 3), up = 22f + vz * a - 260f * a * a;
                if (up > 0f)
                    MtSpark(EfV(h.Pos + d * (go * a), up), new Vector3(d.X * go, d.Y * go, vz - 520f * a) * 0.045f, 2.6f, 1f - k);
            }
        }

        /// From above, or with Visual effects off: the tear and the band of fire over it, brighter where something hits it.
        void DrawFlameWallFlat(Zone z, float age, float t)
        {
            const int n = 30;
            float cool = FlmS(Game.FlameEnd(z), z.Duration, age);
            for (int i = 0; i < n; i++)
            {
                float u = (i + 0.5f) / n, on = FlmTorn(z, u, age, 0.1f) * (1f - cool);
                if (on <= 0f)
                    continue;
                V2 a = Game.FlameAt(z, i / (float)n), b = Game.FlameAt(z, (i + 1f) / n), o = Game.FlameAway(z, u) * (2f * Mathf.Sin(u * 40f - t * 9f));
                float up = Mathf.Clamp01(FlmHigh(z, u, age)), lit = 0f;
                foreach (var h in flmHits)
                    lit = Mathf.Max(lit, (1f - Mathf.Clamp01(Mathf.Abs(u - h.Radius) * 14f)) * (1f - Mathf.Clamp01(h.T / 0.5f)));
                Line(a, b, 6f * on, FireRed.WithAlpha(0.8f * on));
                Line(a, b, 2f * Game.FlameHalf * up, FireOrange.WithAlpha(0.8f * up));
                Line(a + o, b + o, (8f + 8f * lit) * up, FireYellow.Mix(FireWhite, lit).WithAlpha(0.9f * up));
            }
        }
    }
}
