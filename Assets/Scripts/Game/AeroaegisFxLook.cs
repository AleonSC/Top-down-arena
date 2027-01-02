using System;
using System.Collections.Generic;
using UnityEngine;

namespace Arena
{
    /// Aeroaegis in the 3D view, "Hurricane" (Docs/AeroaegisRework.md): a funnel comes down out of the sky and opens into a wall of storm cloud, with who it protects in its calm eye.
    ///   - A shot that meets the wall: the cloud flashes, whips it round and throws it back wound up in wind (harder ones thicker).
    ///   - An enemy held at the rim: the air piles up between them. Floor slabs it tore up go round with it.
    ///   - As its time runs out it tightens, lifts off into the sky and drops the slabs; broken early, the same at once.
    ///   - Mastered: lightning in the cloud.
    /// An HcShow is one storm on this screen, from FxKind.AeroaegisCast and AeroaegisTurn (HcSee) and the replicated AegisT (HcTick), so one that was up before this
    /// screen came is there too. HcDraw, both passes (from KtTrails); HcFloor, under everyone. The caster's move: SpellClips.cs. Its wind: WindClashWind.cs.
    /// Not from above, and not with Visual effects off: AeroaegisLook.cs.
    public partial class ArenaApp
    {
        const float HcOver = 1.35f;                     // s after it lifts off till its slabs are gone
        const float HcShut = 0.18f;                     // s before its end that it starts to tighten
        const float HcShotZ = 21f;                      // px up: a shot sent back
        const int HcMostHits = 30, HcG = 84, HcV = 10;  // shots remembered; pieces round the wall and up it
        static readonly Rgba HcSlate = new Rgba(0.3f, 0.39f, 0.49f), HcCloud = new Rgba(0.72f, 0.82f, 0.88f), HcSun = new Rgba(0.97f, 0.99f, 1f), HcTeal = new Rgba(0.34f, 0.84f, 0.86f), HcBolt = new Rgba(0.6f, 0.86f, 1f);

        /// A shot it sent back: when, which way from the middle, how hard, and the shot on its way home (`Shot` 0: not found yet).
        sealed class HcHit
        {
            public float T, G, Power, Gone = -1f;
            public int Seed, Shot;
            public V2 At, Dir, Pos;
        }

        sealed class HcShow
        {
            public int Ward, Salt, Count;
            public float Up, End, Full, Seen, Clock = -1f, Spin;  // End: when it lifts off (still ahead while it stands)
            public bool Shutting, Mastered, Fell;
            public V2 O, FellAt;
            public readonly List<HcHit> Hits = new List<HcHit>();
            public readonly float[] Slabs = new float[13];        // where round it each slab was last
        }
        readonly List<HcShow> hcShows = new List<HcShow>();
        readonly HashSet<int> hcShots = new HashSet<int>();       // the shots drawn here (HcShot)

        // The storm being drawn (HcSet), from its middle: how open, how tall, how far off the floor, how far it has turned; the shots it met lately.
        V2 hcO;
        float hcOpen, hcTall, hcFoot, hcSpin, hcNow;
        readonly List<Vector2> hcKicks = new List<Vector2>();
        readonly Vector3[,] hcP = new Vector3[HcG + 1, HcV + 1];
        readonly Color[,] hcInk = new Color[HcG + 1, HcV + 1];

        static Vector3 HcAt(float g, float r, float z = 0f) => new Vector3(Mathf.Cos(g) * r, Mathf.Sin(g) * r, z);
        static float HcTurn(float g) => Mathf.Repeat(g + MathX.Pi, MathX.Tau) - MathX.Pi;
        static float HcRand(int i) => WgHash(i * 3 + 1);
        static float HcOut(float u) { u = 1f - Mathf.Clamp01(u); return 1f - u * u * u; }
        /// 1 on the side away from the camera, -1 on the near one.
        float HcBack(float g) => (Mathf.Cos(g) * pvFwd.x + Mathf.Sin(g) * pvFwd.y) / Mathf.Max(0.1f, Mathf.Sqrt(pvFwd.x * pvFwd.x + pvFwd.y * pvFwd.y));
        /// From its middle to the arena.
        Vector3 HcW(Vector3 p) => new Vector3(hcO.X + p.x, hcO.Y + p.y, Mathf.Max(0.6f, p.z));

        void HcPuff(Vector3 p, float r, Rgba c)
        {
            Vector3 w = HcW(p);
            EfPuff(new V2(w.x, w.y), w.z, r, c);
        }

        /// Aeroaegis is drawn here, not by AeroaegisLook.cs.
        bool HcOn => In3D && fxOn;

        /// A shot Aeroaegis sent back, which is drawn here.
        bool HcShot(Bullet b) => b.Kind == Defs.ArcaneShot && HcOn && hcShots.Contains(b.Id);

        // --- What it goes by ------------------------------------------------------------------------------------------------------

        HcShow HcOf(int ward)
        {
            foreach (var s in hcShows)
                if (s.Ward == ward && s.Salt == pwSalt && !s.Shutting)
                    return s;
            return null;
        }

        HcShow HcRaise(Player p, float up, float full)
        {
            var s = new HcShow { Ward = p.Id, Salt = pwSalt, Up = up, End = up + full, Full = full, Seen = KtClock, O = p.Disp };
            hcShows.Add(s);
            return s;
        }

        /// A new AeroaegisCast or AeroaegisTurn (from the effects' first frame, Juice.cs).
        void HcSee(Effect fx)
        {
            if (!HcOn || fx.Kind != FxKind.AeroaegisCast && fx.Kind != FxKind.AeroaegisTurn)
                return;
            var p = BlbOwner(Mathf.FloorToInt(fx.Pos2.X));
            if (p == null)
                return;
            float at = KtClock - fx.T;
            var s = HcOf(p.Id);
            bool near = p.Id == game.MyId && pwSalt == 0 && !FxCalm;
            if (fx.Kind == FxKind.AeroaegisCast)
            {
                if (s == null)
                    s = HcRaise(p, at, fx.Pos2.Y);
                else if (at - s.Up < 0.3f)
                    s.Up = at;  // (its time came before its effect did)
                s.Full = fx.Pos2.Y;
                s.Mastered = fx.Pos2.X - Mathf.Floor(fx.Pos2.X) > 0.25f;
                if (near)
                    Rattle(5f, 0.25f);
                return;
            }
            if (s == null)
                foreach (var o in hcShows)  // (the shot that broke it)
                    if (o.Ward == p.Id && o.Salt == pwSalt)
                        s = o;
            if (s == null)
                return;
            V2 off = fx.Pos - p.Pos;
            if (s.Hits.Count >= HcMostHits)
                s.Hits.RemoveAt(0);
            s.Hits.Add(new HcHit { T = at, G = Mathf.Atan2(off.Y, off.X), Power = Mathf.Clamp(Mathf.Sqrt(Mathf.Max(0.1f, fx.Radius)), 0.9f, 1.8f), Seed = ++s.Count * 7, At = fx.Pos, Pos = fx.Pos, Dir = V2.FromAngle(fx.Pos2.Y) });
            if (near)
                Rattle(1.1f, 0.14f);
        }

        /// Once a frame: raises one for a storm this screen didn't see cast, shuts one that's over, turns them and follows their shots.
        void HcTick()
        {
            float now = KtClock;
            foreach (var p in game.Players.Values)
                if (p.AegisT > 0.1f && !p.Downed && HcOf(p.Id) == null)
                    HcRaise(p, now, p.AegisT);
            for (int i = hcShows.Count - 1; i >= 0; i--)
            {
                var s = hcShows[i];
                if (s.Salt != pwSalt || s.Clock == now)
                    continue;
                float dt = s.Clock < 0f ? 0f : now - s.Clock;
                s.Clock = now;
                if (dt < 0f || dt > 1f || s.Shutting && now - s.End > HcOver)  // (another match, or this screen was elsewhere)
                {
                    hcShows.RemoveAt(i);
                    continue;
                }
                var p = BlbOwner(s.Ward);
                bool stands = p != null && p.AegisT > 0f && !p.Downed;
                if (p != null)
                    s.O = p.Disp;
                if (!s.Shutting && stands)
                {
                    s.Seen = now;
                    float end = now + p.AegisT;
                    s.End = Mathf.Abs(end - s.End) > 0.25f ? end : s.End + (end - s.End) * (1f - Mathf.Exp(-12f * dt));  // (its time comes in steps from the host)
                    s.Full = Mathf.Max(s.Full, p.AegisT);
                }
                else if (!s.Shutting && (now - s.Seen > 0.35f || now - s.Up > 0.35f))
                {
                    s.Shutting = true;
                    s.End = s.End - now > 0.06f ? now + HcShut : Mathf.Min(s.End, now);  // (broken: it tightens first, as ever)
                }
                float e = now - s.End, age = Mathf.Max(0f, now - s.Up), u = Mathf.Clamp01((e + 0.3f) / 0.7f);
                s.Spin += dt * (2.6f + 17f * Mathf.Exp(-5f * age) + 20f * u * (1f - u) + 18f * Mathf.Max(0f, e));
                HcFollow(s, now);
            }
            if (hcShots.Count > 0)
                hcShots.RemoveWhere(id => !game.Bullets.ContainsKey(id));
        }

        /// Finds the shot each hit sent back, and keeps up with it.
        void HcFollow(HcShow s, float now)
        {
            for (int i = s.Hits.Count - 1; i >= 0; i--)
            {
                var h = s.Hits[i];
                float a = now - h.T;
                if (h.Shot == 0 && h.Gone < 0f)
                {
                    V2 want = h.At + h.Dir * (520f * a);
                    float best = 46f;
                    foreach (var b in game.Bullets.Values)
                        if (b.Kind == Defs.ArcaneShot && b.Owner == s.Ward && !hcShots.Contains(b.Id) && b.Pos.DistanceTo(want) < best && b.Vel.Normalized().Dot(h.Dir) > 0.9f)
                        {
                            best = b.Pos.DistanceTo(want);
                            h.Shot = b.Id;
                        }
                    if (h.Shot != 0)
                        hcShots.Add(h.Shot);
                    else if (a > 0.25f)
                        h.Gone = h.T;  // (it hit something first)
                }
                if (h.Shot != 0 && h.Gone < 0f)
                {
                    if (game.Bullets.TryGetValue(h.Shot, out var b))
                        h.Pos = b.Pos;
                    else
                        h.Gone = now;
                }
                if (a > 0.5f && h.Gone >= 0f && now - h.Gone > 0.2f)
                    s.Hits.RemoveAt(i);
            }
        }

        // --- The wall -------------------------------------------------------------------------------------------------------------

        /// Lays out the storm `s` as it stands now; how much of it there is (0: none).
        float HcSet(HcShow s, float now)
        {
            float age = now - s.Up, end = now - s.End, e = Mathf.Max(0f, end), pull = WgSoft(end, -HcShut, 0.22f);
            hcNow = now;
            hcO = s.O;
            hcSpin = s.Spin;
            hcOpen = Mathf.Lerp(0.13f, 1f, HcOut((age - 0.05f) / 0.26f)) * (1f - 0.62f * pull);
            hcTall = Mathf.Lerp(250f, 66f, WgSoft(age, 0.04f, 0.32f)) + 190f * pull;
            hcFoot = 250f * (1f - HcOut((age + 0.02f) / 0.1f)) + 528f * e * e;
            hcKicks.Clear();
            foreach (var h in s.Hits)
                if (now >= h.T && now - h.T < 0.4f)
                    hcKicks.Add(new Vector2(h.G + 2f * (now - h.T), 19f * h.Power * Mathf.Exp(-6f * (now - h.T)) * Mathf.Sin((now - h.T) * 17f - 0.9f)));
            return WgSoft(age, -0.03f, 0.05f) * (1f - WgSoft(end, 0.3f, 0.75f));
        }

        static float HcLump(float w, float v) => 0.5f * Mathf.Sin(5f * w + 4f * v) + 0.3f * Mathf.Sin(9f * w - 5f * v + 1.3f) + 0.22f * Mathf.Sin(15f * w + 9f * v + 4f);

        /// A spot of the wall: `g` the way from its middle, `v` from its foot (0) to its top (1). Lower toward the camera, so who is inside shows.
        Vector3 HcWall(float g, float v)
        {
            float w = g - hcSpin - 1.3f * v, tall = hcTall * (0.62f + 0.38f * WgSoft(HcBack(g), -0.7f, 0.8f)) * (1f + 0.07f * Mathf.Sin(3f * w));
            float r = (Game.AegisRadius - 1f) * hcOpen + (26f * v * v + 4.5f * HcLump(w, v) * (0.4f + v)) * (0.3f + 0.7f * hcOpen);
            foreach (var k in hcKicks)
            {
                float off = HcTurn(g - k.x);
                r += k.y * Mathf.Exp(-off * off * 11f);
            }
            return HcAt(g, r, hcFoot + tall * v);
        }

        Color HcLit(Rgba c, Vector3 n)
        {
            Vector3 l = EfToLight.normalized, v = pvFwd * -1f;
            float sheen = Mathf.Pow(Mathf.Max(0f, Vector3.Dot(n, (l + v).normalized)), 14f), rim = Mathf.Pow(1f - Mathf.Clamp01(Vector3.Dot(n, v)), 2.5f);
            return EfInk(EfShade(c, 0.5f + 0.62f * Mathf.Max(0f, Vector3.Dot(n, l))).Mix(HcTeal, 0.45f * rim).Mix(HcSun, 0.15f * sheen).WithAlpha(c.A));
        }

        void HcSkin(float al)
        {
            int G = FxCalm ? 48 : HcG, V = FxCalm ? 6 : HcV;
            for (int i = 0; i <= G; i++)
                for (int j = 0; j <= V; j++)
                    hcP[i, j] = HcW(HcWall(MathX.Tau * i / G, j / (float)V));
            for (int i = 0; i <= G; i++)
            {
                float g = MathX.Tau * i / G, see = Mathf.Lerp(0.5f, 0.96f, WgSoft(HcBack(g), -0.5f, 0.3f));  // (the side toward the camera is thinner)
                for (int j = 0; j <= V; j++)
                {
                    float v = j / (float)V, w = g - hcSpin - 1.3f * v;
                    Vector3 p = hcP[i, j], n = Vector3.Cross(hcP[i == G ? 1 : i + 1, j] - hcP[i == 0 ? G - 1 : i - 1, j], hcP[i, Mathf.Min(V, j + 1)] - hcP[i, Mathf.Max(0, j - 1)]).normalized;
                    if (Vector3.Dot(n, p - pvCam) > 0f)
                        n = -n;
                    float lump = HcLump(w, v), streak = Mathf.Sin(7f * w + 16f * v) * 0.5f + 0.5f * Mathf.Sin(17f * w + 31f * v);
                    Rgba c = HcSlate.Mix(HcCloud, Mathf.Clamp01(0.25f + 0.5f * v + 0.3f * lump + 0.16f * streak)).Mix(HcSun, Mathf.Clamp01(0.9f * v * v * (0.6f + 0.5f * lump) + 0.22f * Mathf.Max(0f, streak)));
                    float a = al * see * (1f - 0.55f * v * v) * Mathf.Clamp01(0.86f + 0.3f * lump + 0.16f * streak) * (0.45f + 0.55f * WgSoft(v, 0f, 0.16f));
                    hcInk[i, j] = HcLit(c.WithAlpha(a), (n + new Vector3(0.2f * lump, 0.1f * streak, 0.3f * lump)).normalized);
                }
            }
            for (int i = 0; i <= G; i++)
                for (int j = 0; j <= V; j++)
                    hcP[i, j] = EfCam(hcP[i, j]);
            for (int i = 0; i < G; i++)
            {
                float g = MathX.Tau * (i + 0.5f) / G;
                EfSliceAt(hcO + V2.FromAngle(g) * (Game.AegisRadius * hcOpen + 5f));
                bool far = HcBack(g) > 0f;
                for (int q = 0; q < V; q++)
                {
                    int j = far ? V - 1 - q : q;
                    EfQuadCam(hcP[i, j], hcP[i + 1, j], hcP[i + 1, j + 1], hcP[i, j + 1], hcInk[i, j], hcInk[i + 1, j], hcInk[i + 1, j + 1], hcInk[i, j + 1]);
                }
            }
        }

        /// The cloud blown off its top in long wisps, torn edges of it going round fast, white wind wound through it, and its arms trailing out over the floor.
        void HcClouds(float al, float arms)
        {
            for (int i = 0; i < WgN(64); i++)
            {
                float g0 = MathX.Tau * HcRand(i) + hcSpin * (0.8f + 0.3f * HcRand(i + 90)), v0 = 0.42f + 0.62f * HcRand(i + 200), big = (9f + 9f * HcRand(i + 300)) * (0.4f + 0.6f * hcOpen);
                Rgba c = HcSlate.Mix(HcCloud, 0.3f + 0.6f * HcRand(i + 411)).Mix(HcSun, 0.75f * v0 * HcRand(i + 500));
                for (int k = 0; k < 6; k++)
                {
                    float x = k / 5f, g = g0 - 0.62f * x, near = WgSoft(-HcBack(g), 0.1f, 0.8f);
                    HcPuff(HcWall(g, v0 + 0.1f * x) + HcAt(g, 9f * x * x, -2f * x), big * (1f - 0.62f * x) * (1f - 0.3f * near), c.WithAlpha((0.27f - 0.13f * near) * (1f - 0.55f * x) * al));
                }
            }
            for (int i = 0; i < WgN(26); i++)
            {
                float g0 = i * 2.4f + hcSpin * (1.05f + 0.35f * HcRand(i + 61)), v0 = 0.25f + 0.78f * HcRand(i + 77), len = 0.5f + 0.7f * HcRand(i + 83), lift = 2f + 5f * HcRand(i), near = WgSoft(-HcBack(g0), 0.1f, 0.8f);
                WgStreak(v => HcW(HcWall(g0 + len * v, v0 + 0.06f * v) + HcAt(g0 + len * v, lift)), 14, 7f, 0.6f, v => HcCloud.Mix(HcSun, v).WithAlpha((0.42f - 0.2f * near) * v * al));
            }
            for (int i = 0; i < WgN(9); i++)
            {
                float g0 = i * MathX.Tau / 9f + hcSpin * 1.25f, v0 = 0.12f + 0.55f * HcRand(i + 31);
                WgStreak(v => HcW(HcWall(g0 + 1.7f * v, v0 + 0.3f * v) + HcAt(g0 + 1.7f * v, 3f)), 24, 4.6f, 0.75f, v => GaleWhite.WithAlpha(0.8f * al));
            }
            if (arms <= 0.01f)
                return;
            for (int j = 0; j < 4; j++)
            {
                float g0 = j * MathX.Tau / 4f + hcSpin * 0.8f, R = Game.AegisRadius;
                for (int i = 0; i < WgN(15); i++)
                {
                    float x = (i + HcRand(i + j * 20)) / WgN(15);
                    HcPuff(HcAt(g0 - 1.75f * x, (R + 7f + 62f * x) * (0.5f + 0.5f * arms), 9f * (1f - x) + 4f), (14f - 7f * x) * (0.85f + 0.3f * HcRand(i * 7 + j)),
                        HcCloud.Mix(HcSun, 0.5f * HcRand(i + j * 9)).WithAlpha(0.62f * (1f - x) * (1f - 0.4f * x) * arms));
                }
                for (int i = 0; i < 2; i++)
                {
                    float off = 0.16f * i, z = 5f + 5f * i;
                    WgWind(v => HcW(HcAt(g0 - 1.9f * (1f - v) - off, R + 6f + 74f * (1f - v) * (1f - 0.12f * off), z)), 24, 4.2f - i, 0.8f, GalePale, 0.75f * arms);
                }
            }
        }

        // --- What it does ---------------------------------------------------------------------------------------------------------

        /// The floor slabs it tore up, going round with it; dropped where it stood once it lifts off.
        void HcSlabs(HcShow s, float age, float end)
        {
            for (int i = 0; i < (FxCalm ? 5 : s.Slabs.Length); i++)
            {
                float born = 0.06f + 0.03f * i, k = WgSoft(age, born, born + 0.25f);
                if (k <= 0.01f)
                    continue;
                float g = i * 2.4f + hcSpin * (0.62f + 0.3f * HcRand(i + 5)), r = Game.AegisRadius + 12f + 16f * HcRand(i + 11), size = 3.4f + 4.2f * HcRand(i + 70), turn = hcNow * (2f + 3f * HcRand(i + 8)) + i;
                float z = Mathf.Lerp(2f, 14f + 44f * HcRand(i + 60), k) * (0.68f + 0.32f * HcBack(g)) + 3f * Mathf.Sin(hcNow * 4f + i), drop = end - 0.12f - 0.1f * HcRand(i);
                Vector3 p = HcAt(g, r, z);
                if (drop > 0f)
                {
                    if (!s.Fell)
                    {
                        s.Fell = true;
                        s.FellAt = s.O;
                    }
                    g = s.Slabs[i];
                    float fall = Mathf.Sqrt(2f * Mathf.Max(1f, z) / 620f), q = Mathf.Min(drop, fall);
                    p = HcAt(g, r + 90f * q, Mathf.Max(size * 0.4f, z - 310f * q * q)) + new Vector3(s.FellAt.X - hcO.X, s.FellAt.Y - hcO.Y, 0f);
                    turn = i + 6f * q;
                    if (drop > fall && drop < fall + 0.3f)
                        HcPuff(p, 5f + 20f * (drop - fall), WgGrit.WithAlpha(0.5f * (1f - (drop - fall) / 0.3f)));
                    k *= 1f - WgSoft(drop, 0.6f, 0.85f);
                }
                else
                    s.Slabs[i] = g;
                HcSlab(HcW(p), new Vector3(size * 1.25f, size, size * 0.38f) * k, turn, i);
            }
        }

        static readonly Rgba HcTile = new Rgba(0.44f, 0.5f, 0.56f), HcTileSide = new Rgba(0.27f, 0.3f, 0.35f);

        /// A broken piece of floor tile, tumbling.
        void HcSlab(Vector3 at, Vector3 half, float a, int seed)
        {
            if (half.x < 0.4f)
                return;
            float b = a * 0.63f + seed;
            Vector3 x = new Vector3(Mathf.Cos(a) * Mathf.Cos(b), Mathf.Sin(a) * Mathf.Cos(b), Mathf.Sin(b)), y = Vector3.Cross(new Vector3(-Mathf.Cos(a) * Mathf.Sin(b), -Mathf.Sin(a) * Mathf.Sin(b), Mathf.Cos(b)), x).normalized;
            Vector3 z = Vector3.Cross(x, y).normalized * half.z;
            x = x * half.x;
            y = y * half.y;
            EfSliceAt(new V2(at.x, at.y));
            for (int i = 0; i < 6; i++)
            {
                int axis = i % 3;
                Vector3 f = axis == 0 ? x : axis == 1 ? y : z, p = axis == 0 ? y : axis == 1 ? z : x, q = axis == 0 ? z : axis == 1 ? x : y;
                if (i > 2)
                    f = -f;
                if (Vector3.Dot(f, at + f - pvCam) > 0f)
                    continue;
                Color ink = EfInk(EfLit(axis == 2 ? HcTile : HcTileSide, f.normalized, 0.2f));
                EfQuadCam(EfCam(VbOver(at + f + p + q)), EfCam(VbOver(at + f + p - q)), EfCam(VbOver(at + f - p - q)), EfCam(VbOver(at + f - p + q)), ink, ink, ink, ink);
            }
        }

        /// Each enemy it holds out: the air piles up between them.
        void HcHeld()
        {
            int n = 0;
            float R = Game.AegisRadius, t = hcNow;
            foreach (var e in game.Enemies.Values)
            {
                V2 off = e.Disp - hcO;
                if (e.SpawnT > 0f || off.Length > R + e.Radius + 5f)
                    continue;
                float g = Mathf.Atan2(off.Y, off.X);
                int k = n++;
                if (n > 12)
                    return;
                for (int i = 0; i < WgN(4); i++)
                {
                    float z = 8f + 9f * i, r = R + 5f + 1.5f * Mathf.Sin(t * 30f + i * 2f + k), w = 0.34f - 0.04f * i, run = Mathf.Repeat(t * 3f + i * 0.27f, 1f);
                    WgStreak(v => HcW(HcAt(g + w * (2f * v - 1f), r + 5f * Mathf.Sin(MathX.Pi * v), z)), 12, 4.4f, 0.2f + 0.6f * run, v => GaleWhite.WithAlpha(0.8f));
                }
                for (int i = 0; i < WgN(3); i++)
                {
                    float u = Mathf.Repeat(t * 2.3f + i / 3f + k * 0.2f, 1f);
                    HcPuff(HcAt(g + (i - 1) * 0.3f, R + 8f + 20f * u, 3f + 9f * u), 4f + 7f * u, WgGrit.WithAlpha(0.4f * (1f - u)));
                }
            }
        }

        /// The wall whips a shot round and back out.
        void HcWhip(HcHit h)
        {
            float a = hcNow - h.T, u = a / 0.3f, sweep = HcOut(u * 1.5f), g1 = h.G + 0.25f * u, R = Game.AegisRadius;
            if (a < 0f || a > 0.3f)
                return;
            for (int i = 0; i < WgN(3); i++)
            {
                int k = i;
                WgWind(v => HcW(HcAt(g1 - (1.5f - 0.25f * k) * (1f - v) * sweep, R + 4f + (12f + 10f * k) * v * v * sweep, 14f + 9f * k + 6f * v)), 20, (6f - 1.2f * k) * h.Power, 0.84f, GalePale, 1f - u);
            }
            for (int i = 0; i < WgN(5); i++)
                HcPuff(HcAt(h.G + 0.5f * (HcRand(i + h.Seed) - 0.5f), R + 8f + 30f * HcRand(i + h.Seed * 3) * sweep, 16f + 18f * HcRand(i + 9)), 6f + 9f * u, HcSun.WithAlpha(0.6f * (1f - u)));
        }

        /// A bolt in the cloud, from up it at `g` down to its foot.
        void HcLightning(float g, int seed, float al, bool glow)
        {
            if (al <= 0.02f)
                return;
            if (glow)
            {
                for (int i = 0; i < 3; i++)
                    HcPuff(HcWall(g + 0.1f * i, 0.25f + 0.3f * i), 30f, HcBolt.WithAlpha(0.4f * al));
                return;
            }
            Vector3 was = HcW(HcWall(g, 0.95f));
            for (int i = 1; i <= 6; i++)
            {
                float v = 0.95f - 0.15f * i;
                Vector3 to = HcW(HcWall(g + 0.36f * (HcRand(seed + i) - 0.5f), v) + HcAt(g, 4f));
                EfBar(was, to, 2.6f * al, 2.2f * al, HcSun.WithAlpha(al), HcSun.WithAlpha(al));
                if (i == 2 || i == 4)
                    EfBar(to, HcW(HcWall(g + (HcRand(seed + i + 9) > 0.5f ? 0.34f : -0.34f), v - 0.14f) + HcAt(g, 5f)), 1.7f * al, 0.3f, HcSun.WithAlpha(0.9f * al), HcBolt.WithAlpha(0f));
                was = to;
            }
        }

        /// A shot sent back: the crack of air where it was met, and the shot itself, wound up in wind, flying home.
        void HcLance(HcHit h, bool glow)
        {
            float a = hcNow - h.T, k = h.Power;
            if (a < 0f)
                return;
            V2 d = h.Dir, x = d.Orthogonal();
            Vector3 dir = new Vector3(d.X, d.Y, 0f), side = new Vector3(x.X, x.Y, 0f), up = new Vector3(0f, 0f, 1f);
            if (a < 0.34f)
            {
                Vector3 c = new Vector3(h.At.X, h.At.Y, HcShotZ);
                float u = a / 0.34f, o = HcOut(u), al = 1f - u;
                EfBegin(h.At, HcShotZ);
                if (glow)
                    EfPuff(h.At, HcShotZ, (12f + 24f * o) * k, HcTeal.WithAlpha(0.6f * al * al));
                else
                {
                    if (a < 0.07f)
                        EfPuff(h.At, HcShotZ, 13f * k, HcSun.WithAlpha(0.95f * (1f - a / 0.09f)));
                    for (int i = 0; i < WgN(2); i++)
                    {
                        float r = (13f + 11f * i) * (0.35f + 0.75f * o) * k, go = (6f + 20f * i) * o;
                        WgStreak(v => c + dir * go + side * (Mathf.Cos(v * MathX.Tau) * r) + up * (Mathf.Sin(v * MathX.Tau) * r * 0.9f), 26, 4.6f * al, 0.5f, v => GaleWhite.WithAlpha(0.95f * al));
                    }
                    for (int i = 0; i < WgN(9); i++)
                    {
                        float g = (i / 8f - 0.5f) * 2.3f, l = (30f + 26f * HcRand(i + h.Seed)) * o * k;
                        Vector3 w = dir * Mathf.Cos(g) + side * Mathf.Sin(g) + up * (0.7f * (HcRand(i * 5 + h.Seed) - 0.35f));
                        EfBar(c + w * (l * 0.45f), c + w * l, 3.2f * al, 0.3f, GaleWhite.WithAlpha(0.95f * al), GaleMid.WithAlpha(0f));
                    }
                }
                EfEnd();
            }
            float fade = h.Shot == 0 ? 0f : h.Gone < 0f ? 1f : 1f - (hcNow - h.Gone) / 0.16f, len = Mathf.Min(74f * k, h.Pos.DistanceTo(h.At));
            if (fade <= 0f || len < 2f)
                return;
            Vector3 p = new Vector3(h.Pos.X, h.Pos.Y, HcShotZ);
            EfBegin(h.Pos, HcShotZ);
            if (glow)
            {
                EfPuff(h.Pos, HcShotZ, 17f * k, HcTeal.WithAlpha(0.55f * fade));
                EfPuff(h.Pos - d * 14f, HcShotZ, 11f * k, GaleMid.WithAlpha(0.35f * fade));
            }
            else
            {
                WgStreak(v => p - dir * (len * (1f - v) - 7f * v), 12, 9f * fade * k, 0.86f, v => GaleMid.WithAlpha(0.55f * v * fade));
                WgStreak(v => p - dir * (len * 0.8f * (1f - v) - 9f * v), 12, 4.6f * fade * k, 0.88f, v => GaleWhite.WithAlpha((0.2f + 0.8f * v) * fade));
                for (int i = 0; i < (FxCalm ? 1 : 3); i++)
                {
                    float off = i * MathX.Tau / 3f + hcNow * 34f;
                    WgStreak(v =>
                    {
                        float g = off - (1f - v) * 7f, r = (3f + 7.5f * Mathf.Sin(MathX.Pi * Mathf.Clamp01(0.12f + 0.8f * v))) * k;
                        return p - dir * (len * 0.9f * (1f - v)) + side * (Mathf.Cos(g) * r) + up * (Mathf.Sin(g) * r);
                    }, 22, 2.8f * fade, 0.8f, v => GalePale.WithAlpha(0.85f * v * fade));
                }
            }
            EfEnd();
        }

        // --- Drawn ----------------------------------------------------------------------------------------------------------------

        void HcDraw(bool glow)
        {
            if (!HcOn || game == null)
                return;
            HcTick();
            if (hcShows.Count == 0)
                return;
            V2 wasO = wgO, wasDir = wgDir, wasSide = wgSide;
            float wasT = wgT, now = KtClock;
            foreach (var s in hcShows)
            {
                if (s.Salt != pwSalt)
                    continue;
                float al = HcSet(s, now), age = now - s.Up, end = now - s.End, arms = HcOut((age - 0.05f) / 0.26f) * (1f - WgSoft(end, 0f, 0.35f));
                WgFrame(hcO, 0f);
                wgT = now;
                EfBegin(hcO, 14f);
                if (glow)
                    HcGlow(s, al, age);
                else
                    HcSolid(s, al, arms, age, end);
                if (s.Mastered && !FxCalm && al > 0.5f)
                {
                    int beat = Mathf.FloorToInt(now / 0.42f);
                    float a = now - beat * 0.42f;
                    HcLightning(MathX.Tau * HcRand(beat % 977 + s.Ward * 13), beat % 977, WgSoft(a, -0.01f, 0.01f) * Mathf.Exp(-11f * a) * (0.7f + 0.3f * Mathf.Sin(a * 120f)) * al, glow);
                }
                EfEnd();
                foreach (var h in s.Hits)
                    HcLance(h, glow);
            }
            wgO = wasO;
            wgDir = wasDir;
            wgSide = wasSide;
            wgT = wasT;
        }

        void HcGlow(HcShow s, float al, float age)
        {
            foreach (var h in s.Hits)  // (the cloud lit from inside where it met a shot)
            {
                float a = hcNow - h.T, k = Mathf.Exp(-9f * a) * (0.6f + 0.4f * Mathf.Sin(a * 90f));
                if (a < 0f || a > 0.3f)
                    continue;
                if (FxCalm)
                    k = 0.5f * (1f - a / 0.3f);
                for (int i = -1; i <= 1; i++)
                    HcPuff(HcAt(h.G + 0.3f * i + a, Game.AegisRadius + 6f, 32f + 8f * i * i), 30f * h.Power, HcBolt.WithAlpha(0.5f * k));
            }
            for (int i = 0; i < 12 && al > 0.01f; i++)
                HcPuff(HcWall(i * MathX.Tau / 12f, 0.85f), 20f, GaleMid.WithAlpha(0.05f * al));
            if (age < 0.4f)
                HcPuff(Vector3.zero, 80f, HcCloud.WithAlpha(0.35f * (1f - age / 0.4f)));
        }

        void HcSolid(HcShow s, float al, float arms, float age, float end)
        {
            float R = Game.AegisRadius;
            if (al > 0.01f)
            {
                HcSkin(al);
                HcClouds(al, arms);
            }
            HcSlabs(s, age, end);
            if (al > 0.01f && end < 0f)
                HcHeld();
            foreach (var h in s.Hits)
                HcWhip(h);
            if (age < 0.55f)  // it lands
            {
                float u = age / 0.55f;
                EfWave(hcO, 16f + 104f * HcOut(u), 24f * (1f - u) + 1f, HcSun.WithAlpha(0.8f * (1f - u)), 48);
                WgDust(Vector3.zero, 110f, age, 31, 18, 0.5f);
            }
            if (end > 0f && end < 0.6f)  // and lifts off
            {
                float u = end / 0.6f;
                EfWave(hcO, R + 66f * HcOut(u), 20f * (1f - u) + 1f, HcSun.WithAlpha(0.7f * (1f - u)), 48);
                WgDust(Vector3.zero, 120f, end, 77, 18, 0.45f);
            }
            for (int i = 0; i < WgN(10) && al > 0.01f && end < 0f; i++)  // the eye is calm: motes rising
            {
                float u = Mathf.Repeat(hcNow * 0.5f + HcRand(i), 1f);
                Vector3 p = HcW(HcAt(i * 2.4f + hcNow * 0.5f, 12f + 30f * HcRand(i + 40), 4f + 62f * u));
                EfBall(new V2(p.x, p.y), p.z, 1.2f, GaleWhite.WithAlpha(0.8f * Mathf.Sin(MathX.Pi * u)), 6);
            }
        }

        /// On the floor, under everyone: its edge (the real size from the first moment), the air sweeping round inside it, and a thin ring of the time it has left.
        void HcFloor()
        {
            if (!HcOn || game == null)
                return;
            HcTick();
            float now = KtClock, R = Game.AegisRadius;
            foreach (var s in hcShows)
            {
                float age = now - s.Up, k = WgSoft(age, -0.03f, 0.08f) * (1f - WgSoft(now - s.End, -0.02f, 0.25f));
                if (s.Salt != pwSalt || k <= 0.01f)
                    continue;
                V2 o = s.O;
                Circle(o, R + 2f, HcCloud.WithAlpha(0.1f * k), 48);
                Arc(o, R + 3f, 20f, new Rgba(0.02f, 0.04f, 0.07f, 0.34f * k), 56);
                for (int i = 0; i < WgN(12); i++)
                    Arc(o, R * (0.42f + 0.5f * HcRand(i + 20)), 1.6f + 1.6f * HcRand(i + 7), HcCloud.WithAlpha(0.26f * k), 10, i * 2.4f + now * (2.2f + HcRand(i)), 0.5f + 0.9f * HcRand(i + 3));
                Arc(o, R + 1f, 2.4f, GalePale.WithAlpha(0.75f * k), 56);
                IndRing(o, R + 15f, 1.5f, GalePale.WithAlpha(0.12f * k), 1.5f, GalePale.WithAlpha(0.6f * k), Mathf.Clamp01((s.End - now) / Mathf.Max(0.1f, s.Full)), 64);
            }
        }
    }
}
