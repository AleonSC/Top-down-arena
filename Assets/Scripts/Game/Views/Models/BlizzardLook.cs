using System.Collections.Generic;
using UnityEngine;

namespace Arena
{
    /// The DPS Elementalist's Blizzard in the 3D view (Core/Blizzard.cs; Docs/BlizzardRework.md, "Northwind").
    ///   The breath  (BlizzardGust s) snow drawn in over its caster's shoulder
    ///   The wall    the front, a tumbling wall of snow running down the lane
    ///   The wind    snow rolling along the floor, streaks, ribbons of wind and ice in it; snow that keeps lying deeper and banks up
    ///               against whoever it has hold of; rime standing along both sides, blown over
    ///   The melt    (BlizzardMelt s) the snow and the rime sink away
    /// None of it goes where there's a wall or no floor (NwOpen).
    /// The lane is worked out in its own px (x along the wind, y across it, as the plain size has them: NwAt makes them the arena's). What a screen
    /// has of it comes in steps (the snapshot), so its age is smoothed here (NwVis). The body: SpellClips.cs and CmGale below. Top-down: DrawBlizzardFlat.
    public partial class ArenaApp
    {
        static readonly Rgba NwWhite = new Rgba(0.97f, 0.99f, 1f), NwPale = new Rgba(0.8f, 0.92f, 1f), NwIce = new Rgba(0.5f, 0.8f, 1f), NwDeep = new Rgba(0.12f, 0.36f, 0.78f);
        static readonly Rgba NwShade = new Rgba(0.43f, 0.57f, 0.8f), NwHollow = new Rgba(0.27f, 0.42f, 0.72f), NwLying = new Rgba(0.83f, 0.91f, 1f), NwNight = new Rgba(0.02f, 0.06f, 0.15f);

        /// A Blizzard as this screen shows it: its age, how deep the snow is banked against each enemy in it (0 to 1), and where its lane is open (1) or shut
        /// (0: a wall, a pillar, past the floor's edge), for the lane `Laid` has (NwLay).
        sealed class NwVis
        {
            public float Age, Clock;
            public bool Gusted;
            public readonly Dictionary<int, float> Bank = new Dictionary<int, float>();
            public readonly float[,] Open = new float[NwOx + 1, NwOy + 1];
            public Vector4 Laid;
        }
        readonly Dictionary<int, NwVis> nwVis = new Dictionary<int, NwVis>();
        readonly List<Vector3> nwBanks = new List<Vector3>();  // where they are in the lane (x, y) and how deep (z), for the one being drawn
        readonly List<int> nwGone = new List<int>();

        // the lane being drawn
        V2 nwFrom, nwAlong, nwAcross;
        float nwSize;
        float[,] nwOpen;
        readonly float[,] nwHigh = new float[NwNx + 3, NwNy + 3];
        readonly Vector3[,] nwCam = new Vector3[NwNx + 1, NwNy + 1];
        readonly Color[,] nwInk = new Color[NwNx + 1, NwNy + 1];
        const int NwNx = 58, NwNy = 26;
        const int NwOx = 30, NwOy = 14;
        const float NwX0 = 14f, NwX1 = 512f, NwY = 112f;  // px: what the lying snow covers

        static float NwUp(float t, float a, float b) => Mathf.Clamp01((t - a) / (b - a));
        static float NwSoft(float t, float a, float b) { float u = NwUp(t, a, b); return u * u * (3f - 2f * u); }
        static float NwRnd(int i) => Hash01(i * 7 + 3);
        static float NwCell(int i, int j) => 0.5f + 0.5f * EfNoise(i * 157 + j * 311 + 9);
        static float NwSpring(float a) => a <= 0f ? 0f : 1f - Mathf.Exp(-9f * a) * Mathf.Cos(15f * a);
        static float NwBump(float d, float r) { float k = Mathf.Clamp01(1f - d * d / (r * r)); return k * k; }

        /// Smooth noise, 0 to 1.
        static float NwNoise(float x, float y)
        {
            int i = Mathf.FloorToInt(x), j = Mathf.FloorToInt(y);
            float u = x - i, v = y - j;
            u = u * u * (3f - 2f * u); v = v * v * (3f - 2f * v);
            return Mathf.Lerp(Mathf.Lerp(NwCell(i, j), NwCell(i + 1, j), u), Mathf.Lerp(NwCell(i, j + 1), NwCell(i + 1, j + 1), u), v);
        }

        V2 NwAt(float u, float v) => nwFrom + nwAlong * (u * nwSize) + nwAcross * (v * nwSize);
        Vector3 NwAt(float u, float v, float z) => EfV(NwAt(u, v), Mathf.Max(0.5f, z));
        Vector3 NwWay(float u, float v, float z) => new Vector3(nwAlong.X * u + nwAcross.X * v, nwAlong.Y * u + nwAcross.Y * v, z);

        /// Where the lane is open, worked out once it's thrown.
        void NwLay(NwVis vis, Zone z)
        {
            nwOpen = vis.Open;
            var lane = new Vector4(z.Pos.X, z.Pos.Y, z.Aim, z.Radius);
            if (vis.Laid.Equals(lane))
                return;
            vis.Laid = lane;
            bool any = game.BlizzardOpen(z.Pos);  // (in a room off the map nothing is known to be open: then it all is)
            for (int i = 0; i <= NwOx; i++)
                for (int j = 0; j <= NwOy; j++)
                    vis.Open[i, j] = !any || game.BlizzardOpen(NwAt(Mathf.Lerp(NwX0, NwX1, (float)i / NwOx), Mathf.Lerp(-NwY, NwY, (float)j / NwOy))) ? 1f : 0f;
        }

        /// How open the lane is there, 0 to 1.
        float NwOpen(float u, float v)
        {
            float x = Mathf.Clamp01((u - NwX0) / (NwX1 - NwX0)) * NwOx, y = Mathf.Clamp01((v + NwY) / (2f * NwY)) * NwOy;
            int i = Mathf.Min((int)x, NwOx - 1), j = Mathf.Min((int)y, NwOy - 1);
            return Mathf.Lerp(Mathf.Lerp(nwOpen[i, j], nwOpen[i + 1, j], x - i), Mathf.Lerp(nwOpen[i, j + 1], nwOpen[i + 1, j + 1], x - i), y - j);
        }

        NwVis NwOf(Zone z, float t)
        {
            float age = Game.BlizzardAge(z);
            if (!nwVis.TryGetValue(z.Id, out var v) || t < v.Clock || t - v.Clock > 0.5f)
                nwVis[z.Id] = v = new NwVis { Age = age, Clock = t, Gusted = age > Game.BlizzardGust + 0.25f };
            float dt = Mathf.Min(t - v.Clock, 0.05f);
            if (dt <= 0f)
                return v;
            v.Clock = t;
            v.Age += dt + (age - v.Age - dt) * (1f - Mathf.Exp(-dt * 8f));
            bool blows = Game.BlizzardBlows(z, v.Age);
            foreach (var e in game.Enemies.Values)
            {
                v.Bank.TryGetValue(e.Id, out float was);
                float want = blows && Game.InBlizzard(z, e.Disp, e.Radius) ? e.Frozen ? 1f : 0.3f + 0.25f * e.FrostChill : 0f;
                float now = was + (want - was) * (1f - Mathf.Exp(-dt * (want > was ? 3f : 2f)));
                if (now > 0.01f || want > 0f)
                    v.Bank[e.Id] = now;
                else if (was > 0f)
                    v.Bank.Remove(e.Id);
            }
            return v;
        }

        /// Every frame (Juice.cs): the gust kicks the picture of whoever is near, and the ones that are over are forgotten.
        void UpdateBlizzardLook(float t)
        {
            var me = game.Me;
            foreach (var z in game.Zones.Values)
            {
                if (z.Kind != ZoneKind.Blizzard)
                    continue;
                var v = NwOf(z, t);
                if (v.Gusted || v.Age < Game.BlizzardGust)
                    continue;
                v.Gusted = true;
                if (me != null)
                    Shake((z.Owner == game.MyId ? 0.34f : 0.2f) * Mathf.Clamp01(1.4f - me.Pos.DistanceTo(z.Pos) / 500f));
            }
            if (nwVis.Count == 0)
                return;
            nwGone.Clear();
            foreach (int id in nwVis.Keys)
                if (!game.Zones.ContainsKey(id))
                    nwGone.Add(id);
            foreach (int id in nwGone)
                nwVis.Remove(id);
        }

        /// ZoneKind.Blizzard.
        void DrawBlizzard(Zone z, float t)
        {
            if (!Ef3D)
            {
                DrawBlizzardFlat(z, t);  // ElementalistLooks.cs
                return;
            }
            var vis = NwOf(z, t);
            float age = vis.Age, w = age - Game.BlizzardGust, calm = z.Duration - Game.BlizzardMelt, gone = NwUp(age, z.Duration - 0.5f, z.Duration);
            nwFrom = z.Pos; nwSize = z.Radius / Game.BlizzardReach;
            V2.Axes(z.Aim, out nwAlong, out nwAcross);
            if (w < 0f)
            {
                if (game.Players.TryGetValue(z.Owner, out var p))
                {
                    nwFrom = p.Disp;
                    V2.Axes(p.Aim, out nwAlong, out nwAcross);
                }
                NwBreath(age);
                return;
            }
            NwLay(vis, z);
            float front = Game.BlizzardReach * Game.BlizzardFrontAt(age), blow = NwUp(w, 0f, 0.1f) * (1f - NwUp(age, calm - 0.25f, calm + 0.3f));
            NwFloor(vis, age, calm, front, 1f - gone);
            if (blow > 0.01f)
                NwGale(w, front, blow);
            if (w < 0.8f)
                NwFront(w, front);
        }

        /// Snow drawn in from all round, over its back shoulder.
        void NwBreath(float age)
        {
            for (int i = 0, n = FxCalm ? 9 : 26; i < n; i++)
            {
                float u = MathX.Fmod(NwRnd(i) + age * 2.6f, 1f), an = NwRnd(i + 9) * MathX.Tau + 1.4f * u, d = 86f * (1f - u);
                V2 o = V2.FromAngle(an);
                NwStreak(EfV(nwFrom - nwAlong * 9f + o * d, 34f + 20f * (NwRnd(i + 4) - 0.5f) * (1f - u)), new Vector3(-o.X, -o.Y, 0f) * (22f * (1f - 0.4f * u)), 2.4f, 2.6f * u * (1f - u) * NwUp(age, 0f, 0.15f));
            }
        }

        // --- On the floor -----------------------------------------------------------------------------------------------------

        void NwFloor(NwVis vis, float age, float calm, float front, float a)
        {
            for (int i = 0; i < 5; i++)  // the light goes out of it
            {
                float u = 40f + 105f * i;
                if (u >= front)
                    continue;
                V2 at = NwAt(u, 0f);
                EfBegin(at);
                EfDown();
                FanGradient(at, Game.BlizzardHalfAt(u) * 1.5f * nwSize, NwNight.WithAlpha(0.3f * a), NwNight.WithAlpha(0f), 40);
                EfUp();
                EfEnd();
            }
            nwBanks.Clear();
            foreach (var kv in vis.Bank)
                if (kv.Value > 0.02f && game.Enemies.TryGetValue(kv.Key, out var e))
                {
                    V2 d = e.Disp - nwFrom;
                    nwBanks.Add(new Vector3(d.Dot(nwAlong) / nwSize, d.Dot(nwAcross) / nwSize, kv.Value));
                }
            NwSnow(age, calm, a);
            for (int i = 0, n = FxCalm ? 14 : 30; i < n; i++)  // rime standing along both its sides, blown over
            {
                float side = i % 2 == 0 ? -1f : 1f, u = 60f + 456f * i / n + 8f * NwRnd(i), g = NwSpring(age - Game.BlizzardGust - 0.06f - u / 820f) * a;
                float v = side * Game.BlizzardHalfAt(u) * (0.93f + 0.07f * NwRnd(i + 6)), open = NwOpen(u, v);
                if (g > 0f && open > 0.5f)
                    EfIceSpike(NwAt(u, v), (11f + 23f * NwRnd(i + 2) * NwRnd(i + 2)) * g, nwAlong.Angle + side * (0.35f + 0.5f * NwRnd(i + 8)), 0.95f, i, NwDeep, NwIce);
            }
        }

        /// The snow lying in it: waves of it creeping down the wind, deep along its sides and against whoever is stuck in it.
        void NwSnow(float age, float calm, float a)
        {
            if (a <= 0.01f)
                return;
            int step = FxCalm ? 2 : 1, nx = NwNx / step, ny = NwNy / step;
            float dx = (NwX1 - NwX0) / nx, dy = 2f * NwY / ny, creep = Mathf.Min(age, calm + 0.3f);  // (it lies still once the wind is gone)
            for (int i = 0; i < nx + 3; i++)
                for (int j = 0; j < ny + 3; j++)
                    nwHigh[i, j] = Mathf.Max(0f, NwDepth(NwX0 + dx * (i - 1), -NwY + dy * (j - 1), age, creep));
            EfBegin(NwAt(0.5f * (NwX0 + NwX1), 0f));
            for (int i = 0; i <= nx; i++)
                for (int j = 0; j <= ny; j++)
                {
                    float z = nwHigh[i + 1, j + 1];
                    float sx = (nwHigh[i, j + 1] - nwHigh[i + 2, j + 1]) / (dx * nwSize), sy = (nwHigh[i + 1, j] - nwHigh[i + 1, j + 2]) / (dy * nwSize);
                    float lit = Mathf.Clamp01(Vector3.Dot(NwWay(sx, sy, 0.72f).normalized, EfToLight) * 1.9f - 0.86f);
                    nwCam[i, j] = EfCam(NwAt(NwX0 + dx * i, -NwY + dy * j, z * Mathf.Lerp(0.3f, 1f, a)));
                    nwInk[i, j] = EfInk(NwHollow.Mix(NwLying, lit).WithAlpha(a * NwOpen(NwX0 + dx * i, -NwY + dy * j) * Mathf.Clamp01(z / 2.6f) * 0.95f));
                }
            for (int i = 0; i < nx; i++)
                for (int j = 0; j < ny; j++)
                {
                    Color c0 = nwInk[i, j], c1 = nwInk[i + 1, j], c2 = nwInk[i + 1, j + 1], c3 = nwInk[i, j + 1];
                    if (c0.a + c1.a + c2.a + c3.a < 0.02f)
                        continue;
                    EfSliceAt(NwAt(NwX0 + dx * (i + 0.5f), -NwY + dy * (j + 0.5f)));
                    EfQuadCam(nwCam[i, j], nwCam[i + 1, j], nwCam[i + 1, j + 1], nwCam[i, j + 1], c0, c1, c2, c3);
                }
            EfEnd();
        }

        /// How deep it lies there, px.
        float NwDepth(float x, float y, float age, float creep)
        {
            float from = Game.BlizzardGust + 0.1f + x / 900f, on = NwSoft(age, from, from + 0.4f);
            if (on <= 0f)
                return 0f;
            float h = 0f, across = Mathf.Abs(y) / Game.BlizzardHalfAt(x);
            if (across < 1.3f)
            {
                float side = y > 0f ? 1f : 6f, deep = NwUp(age, Game.BlizzardGust, 3.4f);
                float wave = NwNoise((x - creep * 46f) / 21f + 0.9f * NwNoise(x / 60f, y / 26f), y / 27f), fine = NwNoise((x - creep * 70f) / 9f + y * 0.05f, y / 15f);
                float edge = 1f - NwSoft(across + 0.14f * NwNoise(x / 17f, side + 2f), 0.9f, 1.1f), ends = NwSoft(x, 14f, 60f) * (1f - NwSoft(x + 26f * NwNoise(y / 15f, 4f), 430f, 512f));
                h = edge * ends * ((1.5f + 5.5f * deep) * (0.1f + 1.05f * wave) + (0.8f + 1.6f * deep) * fine + (4f + 11f * deep) * NwBump(across - 0.84f, 0.24f) * (0.5f + 0.8f * NwNoise(x / 24f, side)));
            }
            foreach (var b in nwBanks)
            {
                float ax = (x - b.x - 7f) * 0.8f, ay = y - b.y, d = ax * ax + ay * ay;
                if (d < 961f)
                    h += 9f * b.z * NwBump(Mathf.Sqrt(d), 31f);
            }
            return on * h;
        }

        // --- In the air -------------------------------------------------------------------------------------------------------

        /// The wind, `w` s in: what's in it comes round again and again, and none of it is further than the front.
        void NwGale(float w, float front, float blow)
        {
            const float L = Game.BlizzardReach;
            int rolls = FxCalm ? 14 : 44, streaks = FxCalm ? 40 : 190, ribbons = FxCalm ? 4 : 13, chips = FxCalm ? 0 : 26;
            for (int i = 0; i < rolls; i++)  // snow rolling along the floor
            {
                float u = MathX.Fmod(NwRnd(i) * L + w * (260f + 210f * NwRnd(i + 3)), L), k = u / L;
                if (u > front)
                    continue;
                float v = 2f * (NwRnd(i + 5) - 0.5f) * Game.BlizzardHalfAt(u) * 0.92f + 6f * Mathf.Sin(w * 5f + i), r = (13f + 21f * NwRnd(i + 7)) * (0.5f + 0.6f * Mathf.Min(1f, u / 130f));
                NwPuff(NwAt(u, v, 5f + 30f * NwRnd(i + 11) * NwRnd(i + 11)), r * nwSize, 0.5f * blow * NwOpen(u, v) * Mathf.Min(1f, 7f * k) * Mathf.Min(1f, 5f * (1f - k)));
            }
            for (int i = 0; i < streaks; i++)
            {
                float u = MathX.Fmod(NwRnd(i) * L + w * (760f + 420f * NwRnd(i + 3)), L), k = u / L, h = NwRnd(i + 11);
                if (u > front)
                    continue;
                float v = 2f * (NwRnd(i + 5) - 0.5f) * Game.BlizzardHalfAt(u) * (1f - 0.25f * h);
                NwStreak(NwAt(u, v, 3f + 72f * h * Mathf.Min(1f, 0.3f + u / 150f)), NwWay(44f + 64f * NwRnd(i + 2), 5f * Mathf.Sin(w * 3f + i), 3f * Mathf.Sin(w * 7f + i)),
                    1.7f + 2.5f * NwRnd(i + 1), (0.5f + 0.5f * NwRnd(i + 13)) * blow * NwOpen(u, v) * Mathf.Min(1f, 9f * k) * Mathf.Min(1f, 5f * (1f - k)));
            }
            for (int i = 0; i < ribbons; i++)  // the wind itself
            {
                float u = MathX.Fmod(NwRnd(i + 50) * 620f + w * (560f + 180f * NwRnd(i + 51)), 620f) - 90f, len = 120f + 70f * NwRnd(i + 52);
                if (u + len * 0.5f <= front)
                    NwRibbon(u, len, 2f * (NwRnd(i + 53) - 0.5f), 16f + 54f * NwRnd(i + 54), i, w, 0.5f * blow * (1f - NwUp(u + len, L, L + 60f)));
            }
            for (int i = 0; i < chips; i++)  // ice in it
            {
                float u = MathX.Fmod(NwRnd(i + 20) * L + w * (480f + 220f * NwRnd(i + 23)), L);
                float v = 2f * (NwRnd(i + 25) - 0.5f) * Game.BlizzardHalfAt(u) * 0.9f;
                if (u <= front && u >= 30f)
                    EfShard(NwAt(u, v, 10f + 40f * NwRnd(i + 27) + 8f * Mathf.Sin(w * 9f + i)), 3f + 9f * NwRnd(i + 21) * NwRnd(i + 22), w * 11f + i, (i % 2 == 0 ? NwPale : NwIce).WithAlpha(blow * NwOpen(u, v) * Mathf.Min(1f, 6f * (1f - u / L))), 0.32f, 0.9f);
            }
        }

        /// The wall of it, running ahead, and the burst as it leaves the hands.
        void NwFront(float w, float front)
        {
            float a = 1f - NwUp(w, 0.45f, 0.8f), half = Game.BlizzardHalfAt(front);
            for (int i = 0, n = FxCalm ? 18 : 46; i < n; i++)
            {
                float v = 2f * (NwRnd(i) - 0.5f), back = NwRnd(i + 3), u = front - 74f * back - 58f * v * v + 9f * Mathf.Sin(w * 20f + i);
                if (u >= 12f)
                    NwPuff(NwAt(u, v * half, 6f + NwRnd(i + 5) * 86f * (1f - 0.55f * v * v) * (1f - 0.45f * back) * Mathf.Min(1f, front / 130f)), (15f + 17f * NwRnd(i + 7)) * Mathf.Min(1f, 0.35f + front / 170f) * nwSize, 0.85f * a * NwOpen(u, v * half) * (1f - 0.6f * back));
            }
            if (w >= 0.16f)
                return;
            float q = w / 0.16f;
            EfPuff(NwAt(30f, 0f), 32f, 20f + 46f * q, NwWhite.WithAlpha(1f - q));
            EfWave(nwFrom, 30f + 60f * q, 34f * (1f - q), NwWhite.WithAlpha(0.8f * (1f - q)), 30);
        }

        /// A billow of snow, lit from above and blue below.
        void NwPuff(Vector3 p, float r, float a)
        {
            if (a <= 0.012f || r < 1f)
                return;
            EfSolidAt(new V2(p.x, p.y));
            const int n = 12;
            var unit = UnitCircle(n);
            Vector3 m = EfCam(p), lit = m + new Vector3(-r * 0.16f, r * 0.3f, 0f);
            Color mid = EfInk(NwWhite.WithAlpha(a));
            for (int i = 0; i < n; i++)
            {
                Vector3 u = new Vector3(unit[i].X, unit[i].Y, 0f) * r, v = new Vector3(unit[i + 1].X, unit[i + 1].Y, 0f) * r;
                Rgba cu = NwShade.Mix(NwWhite, 0.5f + 0.5f * unit[i].Y), cv = NwShade.Mix(NwWhite, 0.5f + 0.5f * unit[i + 1].Y);
                Color a0 = EfInk(cu.WithAlpha(a * 0.72f)), a1 = EfInk(cv.WithAlpha(a * 0.72f)), b0 = EfInk(cu.WithAlpha(0f)), b1 = EfInk(cv.WithAlpha(0f));
                EfTriCam(lit, m + u * 0.66f, m + v * 0.66f, mid, a0, a1);
                EfQuadCam(m + u * 0.66f, m + u * 1.2f, m + v * 1.2f, m + v * 0.66f, a0, b0, b1, a1);
            }
            EfSolidDone();
        }

        /// A streak of snow on the wind, its head at `p`.
        void NwStreak(Vector3 p, Vector3 back, float w, float a)
        {
            if (a <= 0.015f)
                return;
            Vector3 m = p - back * 0.35f;
            EfStick(p - back, m, 0.2f, w, NwPale.WithAlpha(0f), NwWhite.WithAlpha(a));
            EfStick(m, p, w, 0.3f, NwWhite.WithAlpha(a), NwWhite.WithAlpha(0f));
        }

        /// A ribbon of wind from `u0` on, `len` long, weaving, fading at both its ends.
        void NwRibbon(float u0, float len, float v0, float z, int id, float w, float a)
        {
            if (a <= 0.01f)
                return;
            const int n = 14;
            Vector3 was = Vector3.zero;
            float e0 = 0f;
            for (int i = 0; i <= n; i++)
            {
                float s = (float)i / n, u = Mathf.Max(6f, u0 + len * s), v = (v0 + 0.13f * Mathf.Sin(u * 0.02f + id)) * Game.BlizzardHalfAt(u) * 0.86f, e1 = Mathf.Sin(MathX.Pi * s) * NwOpen(u, v);
                Vector3 p = NwAt(u, v, (z + 9f * Mathf.Sin(u * 0.026f + id * 2f + w * 2f)) * Mathf.Min(1f, 0.45f + u / 180f));
                if (i > 0)
                    EfStick(was, p, 4.4f * e0, 4.4f * e1, NwPale.WithAlpha(a * e0), NwPale.WithAlpha(a * e1));
                was = p; e0 = e1;
            }
        }

        // --- Its caster -------------------------------------------------------------------------------------------------------

        /// Leant into the wind for as long as it blows and you stand there (a second and a fifth, round and round); and out of it.
        static readonly CmSpell CmLeant = new CmSpell(CmEl.Ice, "H 0 25 7 34,.6 27 6 31,1.2 25 7 34|F 0 1|n 0 27,.6 31,1.2 27|c 0 7|g 0 -4|s 0 0,.3 2,.6 0,.9 -2,1.2 0|R 0 -12 8|L 0 11 -7|Q 0 1,1.2 1");
        static readonly CmSpell CmUnleant = new CmSpell(CmEl.Ice, "H 0 25 7 33,.22 14 11 26|F 0 1,.22 0|n 0 26,.22 6|c 0 7,.22 3|g 0 -4,.22 0|R 0 -12 8,.2 -4 7|L 0 11 -7,.2 5 -6|Q 0 1,.2 0");
        const float CmLeanAt = 0.8f;  // s into the cast (SpellClips.cs): both palms out, leant into it

        /// The Blizzard `id` has blowing now, or null.
        Zone NwBlowing(int id)
        {
            foreach (var z in game.Zones.Values)
                if (z.Kind == ZoneKind.Blizzard && z.Owner == id && Game.BlizzardBlows(z, Game.BlizzardAge(z)))
                    return z;
            return null;
        }

        /// CmWatch: after the throw it stays leant into the wind, until that drops or it walks, fires or casts.
        void CmGale(Player p, CmBody b, float now)
        {
            if (b.Clip == null || !b.Cast)
                return;
            bool lean = b.Clip == CmLeant.Clip;
            if (!lean && (b.Clip != CmCasts[AbilityId.Blizzard].Clip || now - b.At < CmLeanAt || now - b.At > CmLeanAt + 0.3f))
                return;
            var walk = WalkOf(p);
            bool stays = (walk == null || !walk.Moving) && !game.HoldingFire(p) && NwBlowing(p.Id) != null;
            if (!lean && stays)
                CmPlay(b, CmLeant.Clip, CmEl.Ice, CmMove.None, 0f, true);
            else if (lean && !stays)
                CmPlay(b, CmUnleant.Clip, CmEl.Ice, CmMove.None, 0f, true);
            else if (lean && now - b.At >= CmLeant.Clip.End)
                b.At += CmLeant.Clip.End;
        }
    }
}
