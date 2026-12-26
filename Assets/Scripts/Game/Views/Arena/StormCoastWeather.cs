using System.Collections.Generic;
using UnityEngine;

namespace Arena
{
    /// The storm over the Storm Herald's harbour (StormCoastArena.cs), drawn anew each frame: rain blown east and where it lands, torn cloud, waves
    /// breaking over the rim with their spray hanging after, lightning in the wall tops, the lighthouse's light. All of it is worked out from the clock, so
    /// nothing is kept. Nothing here is on the floor for longer than a drop, or bright over it: his strikes, the shots and the fighters read through it.
    /// Reduced effects: the waves stand still, and there's no rain or lightning.
    public partial class ArenaApp
    {
        abstract partial class ArTheme
        {
            /// What moves by itself, each frame after the walls (still sorted by where it is: PvGroupAt); `k`: how far the arena's own light is up.
            public virtual void Live(ArenaApp a, float k) { }
        }

        /// The theme's Live, unless the arena is a hologram now.
        void ArLive()
        {
            if (!ArOwn)
                return;
            float k = arShow;
            if (ArFxOn && !GcBreaks)  // (the boss gate breaks the floor and walls, not the weather)
            {
                var c = PvLookedAt();
                var s = ArStageAt(c.x, c.y, true);
                if (s.Kind != ArKind.Made)
                    return;
                k *= s.Dim;
            }
            if (k > 0.02f)
                arNow.Live(this, k);
        }

        /// The place on the floor in the middle of the picture.
        Vector3 PvLookedAt() => pvCam + pvFwd * (pvCam.z / Mathf.Max(0.05f, -pvFwd.z));

        sealed partial class StormCoastTheme
        {
            const float RainHigh = 190f, RainFast = 640f, RainSlant = 0.95f, RainPer = 0.0026f, RainWide = 0.95f;  // how high it starts, how fast it falls, how far east for each unit down, streaks for each square unit
            const int RainMost = 2600, Lands = 340, Scuds = 7;
            const float LandFor = 0.17f, ScudFast = 95f, ScudZ = 100f;
            const float WaveFor = 1.35f, WaveRest = 1.6f, HangFor = 3.1f;   // seconds: a wave in the air, the most between two, its spray after
            const float StrikeEvery = 6.5f, StrikeFor = 0.5f, BoltHigh = 300f, BoltWide = 120f;
            const int Moments = 6;                                          // a wave's pictures (stormcoast.py, MOMENTS)
            static readonly string[,] Waves = Named("wave", 2, Moments);
            static readonly string[] Puffs = { "puff0", "puff1", "puff2", "puff3" }, Scud = { "scud0", "scud1" }, Bolts = { "bolt0", "bolt1", "bolt2" };
            static readonly Color Rain = new Color(0.72f, 0.82f, 0.98f, 0.62f), RainFar = new Color(0.66f, 0.77f, 0.94f, 0.36f), Land = new Color(0.72f, 0.82f, 0.92f, 0.50f), Cloud = new Color(0.52f, 0.62f, 0.70f, 0.15f);

            int strike = -1;       // the lightning now: its number, where it stands (z 0: nowhere)
            Vector3 strikeAt;

            static string[,] Named(string name, int n, int m)
            {
                var s = new string[n, m];
                for (int i = 0; i < n; i++)
                    for (int j = 0; j < m; j++)
                        s[i, j] = name + i + j;
                return s;
            }

            /// A steady 0..1 for a number.
            static float Of(int n)
            {
                uint h = unchecked((uint)n * 2654435769u);
                h ^= h >> 15; h = unchecked(h * 2246822519u); h ^= h >> 13; h = unchecked(h * 3266489917u); h ^= h >> 16;
                return (h & 0xffffff) / 16777216f;
            }

            static void Near(ArenaApp a, Vector3 at, float nearer) => a.PvGroupAt((at.x - a.pvCam.x) * a.pvFwd.x + (at.y - a.pvCam.y) * a.pvFwd.y - nearer);

            public override void Live(ArenaApp a, float k)
            {
                if (!a.pvGpu)
                    return;  // (all of it is pictures)
                float t = Time.time;
                bool wall = a.pvWallNow;
                a.pvWallNow = false;  // (not see-through over the HUD as the walls are)
                foreach (var r in rims)
                    Breaking(a, r, t, k);
                Beacon(a, t, k);
                if (!a.arCalm)
                {
                    var mid = a.PvLookedAt();
                    float far = (a.pvCam - mid).magnitude / a.pvFocal, wide = far * UnityEngine.Screen.width + 260f, deep = far * UnityEngine.Screen.height / Mathf.Max(0.3f, -a.pvFwd.z) + 260f;
                    wide = Mathf.Ceil(wide / 240f) * 240f; deep = Mathf.Ceil(deep / 240f) * 240f;  // (in steps, or zooming would stir it)
                    if (Mathf.Abs(a.pvRight.x) < 0.7f) (wide, deep) = (deep, wide);
                    Lightning(a, t, k);
                    Landing(a, mid, wide, deep, t, k);
                    a.PvGroupAt(-1e6f);  // (before everything)
                    Clouds(a, mid, wide, deep, t, k);
                    Falling(a, mid, wide, deep, t, k);
                }
                a.pvWallNow = wall;
            }

            /// Where a place that was 0..1 across a square `wide` a side is now, kept to the world as the camera moves over it.
            static float Round(float mid, float wide, float at) => mid + Mathf.Repeat(at * wide - mid + wide * 0.5f, wide) - wide * 0.5f;

            static void Falling(ArenaApp a, Vector3 mid, float wide, float deep, float t, float k)
            {
                int n = Mathf.Min(RainMost, (int)(wide * deep * RainPer));
                float lasts = RainHigh / RainFast, reach = RainSlant * RainHigh * 0.5f;
                for (int i = 0; i < n; i++)
                {
                    float c = t / lasts + Of(i * 3 + 1), turn = Mathf.Floor(c), f = c - turn, z = RainHigh * (1f - f);
                    int seed = i * 7919 + (int)turn % 8192 * 131;
                    float x = Round(mid.x, wide, Of(seed)) + RainSlant * RainHigh * f - reach, y = Round(mid.y, deep, Of(seed + 1)) + 0.06f * RainHigh * f, long_ = 28f + 42f * Of(seed + 2);
                    Vector3 head = a.PvToCam(x, y, z), tail = a.PvToCam(x - RainSlant * long_, y - 0.06f * long_, z + long_);
                    float dx = tail.x - head.x, dy = tail.y - head.y, w = RainWide * 0.5f * (0.6f + 0.7f * Of(seed + 3)) / Mathf.Max(0.01f, Mathf.Sqrt(dx * dx + dy * dy));
                    var side = new Vector3(-dy * w, dx * w, 0f);
                    var col = i % 2 == 0 ? Rain : RainFar;
                    col.a *= k;
                    glCur = col.WithAlpha(0f); a.PvVtx(tail);
                    glCur = col; a.PvVtx(head - side); a.PvVtx(head + side);
                }
            }

            /// Drops hitting the floor and the tops.
            static void Landing(ArenaApp a, Vector3 mid, float wide, float deep, float t, float k)
            {
                Vector3 right = new Vector3(a.pvRight.x, a.pvRight.y, 0f);
                for (int up = 0; up < 2; up++)  // (the floor's under everything, the tops' over)
                {
                    a.PvGroupAt(up == 0 ? float.MaxValue : -1e5f);
                    for (int i = 0; i < Lands; i++)
                    {
                        float c = t / LandFor + Of(i * 5 + 2), turn = Mathf.Floor(c), f = c - turn;
                        int seed = i * 6151 + (int)turn % 8192 * 97 + 40000;
                        float x = Round(mid.x, wide, Of(seed)), y = Round(mid.y, deep, Of(seed + 1));
                        if (a.ArInWall(x, y) != (up == 1) || up == 0 && !a.ArOnFloor(x, y))
                            continue;
                        float big = (0.45f + 0.55f * f) * (0.7f + 0.5f * Of(seed + 2)), z = up == 1 ? TopZ : 0.3f;
                        a.ArPutWire(new ArWire { A = new Vector3(x, y, z - 1.4f * big), B = new Vector3(x, y, z + 6.6f * big), Half = 3.8f * big, Pic = "splash", Col = Land.WithAlpha(Land.a * k * (1f - f * f)), U1 = 1f }, right);
                    }
                }
            }

            static void Clouds(ArenaApp a, Vector3 mid, float wide, float deep, float t, float k)
            {
                float over = wide + 700f;
                for (int i = 0; i < Scuds; i++)
                {
                    float x = Round(mid.x, over, Of(i + 900) + t * ScudFast * (0.8f + 0.4f * Of(i + 910)) / over), y = Round(mid.y, deep, (i + Of(i + 920)) / Scuds);
                    var c = a.PvToCam(x, y, ScudZ);
                    float w = 170f + 90f * Of(i + 930), h = 34f + 22f * Of(i + 940), end = Mathf.Clamp01((over * 0.5f - Mathf.Abs(x - mid.x)) / 160f);
                    Card(a, Scud[i % 2], c, w, h, Cloud.WithAlpha(Cloud.a * k * end));
                }
            }

            /// A picture square to the camera round c (its space), w and h each way.
            static void Card(ArenaApp a, string pic, Vector3 c, float w, float h, Color col)
            {
                var q = a.ArOf(pic, c, c, c, c, Vector3.zero, col);
                q.La = q.Lb = q.Lc = q.Ld = col;
                a.ArPut(q, c + new Vector3(-w, -h, 0f), c + new Vector3(w, -h, 0f), c + new Vector3(w, h, 0f), c + new Vector3(-w, h, 0f));
            }

            // --- The sea ------------------------------------------------------------------------------------------------------------------------

            /// A wave breaking over one place of the rim now and then, and its spray blowing in.
            static void Breaking(ArenaApp a, in Rim r, float t, float k)
            {
                if (!a.ArSeen(a.PvToCam(r.At.x, r.At.y, r.At.z + 40f), 150f))
                    return;
                int place = Mathf.RoundToInt(r.At.x * 0.37f + r.At.y * 5.1f);
                float every = WaveFor + 1.2f + WaveRest * Of(place), c = a.arCalm ? 0.5f + place % 97 : t / every + Of(place + 1), turn = Mathf.Floor(c), age = a.arCalm ? 0.45f * WaveFor : (c - turn) * every;
                int seed = place * 31 + (int)turn % 4096 * 17;
                if (Of(seed) > r.Share)
                    return;
                float big = r.Big * (0.62f + 0.5f * Of(seed + 1)), slip = 40f * (Of(seed + 2) - 0.5f);
                Vector3 right = new Vector3(a.pvRight.x, a.pvRight.y, 0f), at = r.At - new Vector3(r.In.X, r.In.Y, 0f) * 14f + new Vector3(Mathf.Abs(r.In.Y), Mathf.Abs(r.In.X), 0f) * slip;
                at.z -= r.In.Y < 0f ? 6f : 12f;
                float hang = (age - 0.35f) / HangFor;
                if (hang > 0f && hang < 1f)
                {
                    float much = Mathf.Clamp01(hang * 6f) * (1f - hang) * 0.70f * k, grown = big * (0.62f + 0.55f * hang);
                    for (int i = 0; i < 2; i++)
                    {
                        var p = at + new Vector3(r.In.X, r.In.Y, 0f) * (10f + 44f * hang) + right * ((26f + 20f * i) * hang + (i * 34f - 17f) * big) + new Vector3(0f, 0f, 32f * big + 12f * hang);
                        Near(a, p, 6f);
                        a.ArPutWire(Standing(Puffs[(seed >> 2 & 3 ^ i) & 3], p, 158f * grown, 104f * grown, Vector3.zero, Mist.WithAlpha(much)), right);
                    }
                }
                float f = age / WaveFor * Moments - 0.5f;
                if (f >= Moments)
                    return;
                Near(a, at, 8f);
                int now = Mathf.FloorToInt(f), s = Of(seed + 3) < 0.5f ? 0 : 1;
                float part = Mathf.Clamp01((f - now) * 1.6f - 0.3f);  // (each picture on its own for a moment, then into the next)
                for (int i = 0; i < 2; i++)
                {
                    int m = now + i;
                    float much = i == 0 ? (part < 0.5f ? 1f : 2f - 2f * part) : (part < 0.5f ? 2f * part : 1f);  // (the one over the other: never thin between)
                    if (m >= Moments - 1)
                        much *= Mathf.Clamp01(Moments - f);
                    if (m < 0 || m >= Moments || much <= 0.01f)
                        continue;
                    Wave(a, Waves[s, m], at + right * (8f * big) + new Vector3(0f, 0f, 36f * big), 126f * big, 104f * big, new Color(0.58f * k, 0.58f * k, 0.58f * k, much), right);
                }
            }

            /// One of a wave's pictures, turned to the camera, thinner toward its sides: its drops fly out of the picture there.
            static void Wave(ArenaApp a, string pic, Vector3 mid, float wide, float high, Color c, Vector3 right)
            {
                const float edge = 0.16f;
                for (int i = 0; i < 3; i++)
                {
                    float u0 = i == 0 ? 0f : i == 1 ? edge : 1f - edge, u1 = i == 0 ? edge : i == 1 ? 1f - edge : 1f;
                    Vector3 l = mid + right * ((u0 - 0.5f) * wide), r = mid + right * ((u1 - 0.5f) * wide), up = new Vector3(0f, 0f, high * 0.5f);
                    var q = a.ArOf(pic, l - up, r - up, r + up, l + up, new Vector3(0f, 0f, 1f), c, u0, 0f, u1, 1f);
                    q.La = q.Ld = c.WithAlpha(i == 0 ? 0f : c.a);
                    q.Lb = q.Lc = c.WithAlpha(i == 2 ? 0f : c.a);
                    a.ArPut(q);
                }
            }

            /// The lighthouse's light, swinging to and fro over the sea.
            void Beacon(ArenaApp a, float t, float k)
            {
                var c = a.PvToCam(beacon.x, beacon.y, beacon.z);
                if (!a.ArSeen(c, 700f))
                    return;
                Near(a, beacon, 2f);
                bool was = a.pvGlowNow;
                a.pvGlowNow = true;
                float at = MathX.Pi * 1.5f + (a.arCalm ? 0.9f : 1.35f * Mathf.Sin(t * 0.55f));
                Color lit = new Color(1f, 0.94f, 0.78f, 0.20f * k), none = lit.WithAlpha(0f);
                V2 way = V2.FromAngle(at), side = way.Orthogonal();
                Vector3 p = a.PvToCam(beacon.x + way.X * 620f + side.X * 46f, beacon.y + way.Y * 620f + side.Y * 46f, beacon.z), q = a.PvToCam(beacon.x + way.X * 620f - side.X * 46f, beacon.y + way.Y * 620f - side.Y * 46f, beacon.z);
                glCur = lit; a.PvVtx(c); glCur = none; a.PvVtx(p); a.PvVtx(q);
                a.pvGlowNow = was;
                a.ArHalo(c, new Color(1f, 0.92f, 0.72f, 0.55f * k), 34f, 12);
            }

            // --- Lightning ----------------------------------------------------------------------------------------------------------------------

            void Lightning(ArenaApp a, float t, float k)
            {
                float c = t / StrikeEvery, turn = Mathf.Floor(c);
                int n = (int)turn;
                float age = (c - turn) * StrikeEvery - 3f * Of(n + 7000);
                if (age < 0f || age >= StrikeFor || tops.Count == 0)
                    return;
                if (strike != n)
                {
                    strike = n;
                    strikeAt = Vector3.zero;
                    for (int i = 0; i < 12 && strikeAt.z == 0f; i++)  // (a top that's in the picture)
                    {
                        var p = tops[(int)(Of(n * 13 + i + 7100) * tops.Count) % tops.Count];
                        if (a.ArSeen(a.PvToCam(p.x, p.y, p.z), -30f))
                            strikeAt = p;
                    }
                }
                if (strikeAt.z == 0f)
                    return;
                float e = (age < 0.07f ? 1f : age < 0.13f ? 0.3f : age < 0.2f ? 0.85f : 0.85f * (StrikeFor - age) / (StrikeFor - 0.2f)) * k;  // (it flickers once, then dies)
                var foot = a.PvToCam(strikeAt.x, strikeAt.y, strikeAt.z);
                Near(a, strikeAt, 24f);
                a.ArHalo(foot, new Color(0.50f, 0.70f, 1f, 0.42f * e), 150f, 18);
                a.ArHalo(foot, new Color(0.80f, 0.90f, 1f, 0.7f * e), 26f, 12);
                bool was = a.pvGlowNow, turned = Of(n + 7300) < 0.5f;
                a.pvGlowNow = true;
                a.ArPutWire(new ArWire { A = strikeAt, B = strikeAt + new Vector3(0f, 0f, BoltHigh), Half = BoltWide * 0.5f, Pic = Bolts[(int)(Of(n + 7200) * Bolts.Length)], Col = new Color(0.95f * e, 0.95f * e, 0.95f * e, 1f), U0 = turned ? 1f : 0f, U1 = turned ? 0f : 1f },
                    new Vector3(a.pvRight.x, a.pvRight.y, 0f));
                a.pvGlowNow = was;
            }
        }
    }
}
