using System.Collections.Generic;
using UnityEngine;

namespace Arena
{
    /// The Grenade Launcher with the whole body, in the 3D view (rules: Core/GrenadeLauncher.cs; what was picked: Docs/GrenadeLauncherRework.md). Two clips in
    /// KatanaMoves.cs's pose language, played through the Soldier's own body as the Scattergun's are (SdTick, ScPose: ScatterMoves.cs):
    ///   - Skipping Stones (NmSkip): swung out low from the hip like a stone over water. Its clock is s after the shot, so the shot puts the clip where it
    ///     belongs; held, it winds up for the next.
    ///   - Danger Close (NmRain): it leans back and empties the gun straight up, then it's back in its stance. Its clock is the volley's (ZoneKind.DangerClose).
    ///   - NmDraw, in both passes: each shot's smoke and sparks (no muzzle flash), the grenades skipping, going up and coming down, where they'll land, and the
    ///     blasts (FxKind.NadeBlast).
    public partial class ArenaApp
    {
        // h the grip, b the way the barrel points, g the left hand on the foregrip, l where that hand is otherwise, y w n c s the body, R L the feet
        const string NmH0 = "12 8 27", NmL0 = "16 -8 24", NmR0 = "-9 8 0", NmF0 = "10 -7 0";
        const float NmHold = 0.46f, NmRest = 0.3f, NmRainEnd = 0.95f;  // s into NmSkip it's wound up again; the swing's over; Danger Close's clip
        static readonly KtClip NmSkip = new KtClip("h 0 14 10 17,.12 14 3 21,.28 6 13 20,.44 -3 17 17,.5 -3 17 17|b 0 0 -2,.12 -26 10,.28 14 4,.44 44 -4,.5 44 -4|g 0 1|l 0 " + NmL0
            + "|w 0 0,.12 -24,.28 24,.44 50,.5 50|c 0 13,.28 6,.44 9,.5 9|n 0 20,.14 16,.28 8,.44 4,.5 4|s 0 10,.28 4,.44 12,.5 12"
            + "|R 0 -11 9 0,.14 -14 9 0,.24 -12 9 3,.32 -11 9 0|L 0 18 -8 0,.18 16 -8 0,.32 11 -8 0,.44 8 -8 5,.5 8 -8 5");
        static readonly KtClip NmRain = new KtClip("h 0 " + NmH0 + ",.16 10 9 28,.72 10 9 28,.95 " + NmH0 + "|b 0 0 8,.16 0 66,.72 0 70,.95 0 8|g 0 1|l 0 " + NmL0
            + "|w 0 34,.16 14,.72 14,.95 34|n 0 4,.16 -14,.72 -18,.95 4|c 0 2,.16 7,.72 8,.95 2|R 0 " + NmR0 + ",.1 -13 10 0,.74 -13 10 0,.84 -11 9 3,.95 " + NmR0
            + "|L 0 " + NmF0 + ",.1 12 -9 0,.8 12 -9 0,.95 " + NmF0);
        const float NmTall = 380f, NmFall = 0.3f, NmSeen = 330f;  // px: how high they come from; s they take down; above this they're out of the picture
        static readonly Rgba NmInk = new Rgba(0.03f, 0.03f, 0.05f), NmOlive = new Rgba(0.42f, 0.5f, 0.24f), NmOliveLt = new Rgba(0.6f, 0.68f, 0.36f), NmTip = new Rgba(0.93f, 0.33f, 0.16f),
            NmFire = new Rgba(1f, 0.52f, 0.14f), NmHot = new Rgba(1f, 0.84f, 0.46f), NmDust = new Rgba(0.55f, 0.52f, 0.48f);

        struct NmShot { public float T, Kick; public Vector3 At, Way; public V2 Feet; public int Seed; }

        sealed class NmState
        {
            public float Fired = -9f, Rate = 1f, RainAt = -9f;  // when its last skipping grenade went, and how fast it fires; when Danger Close began
            public readonly List<NmShot> Shots = new List<NmShot>();
        }
        readonly Dictionary<int, NmState> nmStates = new Dictionary<int, NmState>();

        sealed class NmVolley { public int Up; public float At; public readonly Vector3[] From = new Vector3[Game.RainShots]; }
        readonly Dictionary<int, NmVolley> nmVolleys = new Dictionary<int, NmVolley>();  // by zone

        NmState NmOf(Player p)
        {
            int key = unchecked(p.Id + pwSalt);
            if (!nmStates.TryGetValue(key, out var s))
                nmStates[key] = s = new NmState();
            return s;
        }

        void ClearNadeMoves() { nmStates.Clear(); nmVolleys.Clear(); }

        /// Juice, each frame: the volleys going up (UpdateGrenadeLauncherLooks tells of the other shots).
        void UpdateNadeMoves()
        {
            foreach (var s in nmStates.Values)
                while (s.Shots.Count > 0 && juiceClock - s.Shots[0].T > 0.9f)
                    s.Shots.RemoveAt(0);
            foreach (var z in game.Zones.Values)
            {
                if (z.Kind != ZoneKind.DangerClose)
                    continue;
                game.Players.TryGetValue(z.Owner, out var p);
                bool armed = p != null && p.Weapon != null && p.Weapon.Id == WeaponId.GrenadeLauncher;
                if (!nmVolleys.TryGetValue(z.Id, out var v))
                {
                    nmVolleys[z.Id] = v = new NmVolley { At = juiceClock - (z.Duration - z.T) };
                    if (armed)
                        NmOf(p).RainAt = v.At;
                }
                while (v.Up < Game.RainShots && juiceClock - v.At >= Game.RainUp(v.Up))
                {
                    int i = v.Up++;
                    Vector3 at = p != null ? new Vector3(p.Disp.X, p.Disp.Y, 50f) : new Vector3(z.Pos.X, z.Pos.Y, NmTall);
                    if (armed && GunTipOf(p, 1, out V2 tip, out float high))
                        at = new Vector3(tip.X, tip.Y, high);
                    v.From[i] = at;
                    if (armed && juiceClock - v.At - Game.RainUp(i) < 0.2f)
                        GlShotGone(p, GlOf(p.Id), true);
                }
            }
            altGone.Clear();
            foreach (int id in nmVolleys.Keys)
                if (!game.Zones.ContainsKey(id))
                    altGone.Add(id);
            foreach (int id in altGone)
                nmVolleys.Remove(id);
        }

        /// A grenade has just left the gun (OnGlShot): skipping, or straight `up`.
        void NmFired(Player p, Vector3 at, bool up)
        {
            var s = NmOf(p);
            V2 d = V2.FromAngle(p.Aim);
            if (!up)
            {
                s.Fired = juiceClock;
                s.Rate = PwLone ? 1f : game.FireRate(p);
            }
            s.Shots.Add(new NmShot { T = juiceClock, Kick = NadeKick(up), At = at, Way = up ? new Vector3(d.X * 0.35f, d.Y * 0.35f, 0.94f) : new Vector3(d.X, d.Y, 0f), Feet = p.Disp, Seed = (int)(juiceClock * 613f) % 9973 });
        }

        // --- The body ------------------------------------------------------------------------------------------------------------

        /// Where in which clip it is; null: in none (ScClipOf's, for this gun).
        KtClip NmClipOf(Player p, out float at)
        {
            at = 0f;
            if (PwLone || p.Weapon.Id != WeaponId.GrenadeLauncher || !nmStates.TryGetValue(unchecked(p.Id + pwSalt), out var s))
                return null;
            at = juiceClock - s.RainAt;
            if (at >= 0f && at < NmRainEnd && s.Fired < s.RainAt)
                return NmRain;
            at = (juiceClock - s.Fired) * s.Rate * (0.5f / Game.GlGap);
            if (at < 0f || at > NmRest && (p.GlReload > 0f || !SdFiring(p) || at > 1.5f))
                return null;
            at = Mathf.Min(at, NmHold);  // (wound up, waiting to fire)
            return NmSkip;
        }

        // --- The light -----------------------------------------------------------------------------------------------------------

        void NmDraw(bool glow)
        {
            foreach (var s in nmStates.Values)
                foreach (var b in s.Shots)
                    NmPuffs(b, juiceClock - b.T, glow);
            foreach (var z in game.Zones.Values)
                if (z.Kind == ZoneKind.DangerClose && nmVolleys.TryGetValue(z.Id, out var v))
                    NmRainDraw(z, v, juiceClock - v.At, glow);
            foreach (var b in game.Bullets.Values)
                if (b.Kind == Defs.GrenadeShot && Game.GlSkips(b))
                {
                    float age = Mathf.Clamp(b.Life0 - b.Life, 0f, b.Life0);
                    NmNade(t => NmSkipAt(b, t), age, 1.25f, 1500f, false, b.Id, glow);
                }
            int live = 0;
            foreach (var fx in FxOf(FxKind.NadeBlast))
                live++;
            foreach (var fx in FxOf(FxKind.NadeBlast))
                if (fx.T < fx.Dur)
                {
                    EfBegin(fx.Pos, 6f);
                    NmBoom(fx.Pos, fx.Radius, fx.T, (int)Mathf.Abs(fx.Pos.X * 7f + fx.Pos.Y * 13f) % 9973, live > 9 ? 0.5f : 1f, glow);
                    EfEnd();
                }
        }

        /// Where a skipping grenade is, `t` s after its shot: out of the drawn muzzle, down to the floor, and over it in hops.
        Vector3 NmSkipAt(Bullet b, float t)
        {
            float u = Mathf.Clamp01(t / b.Life0), first = Game.GlSkipWhen[0] * b.Life0, along = GlSkipAlong(u, out float z, out _);
            V2 from = b.Pos - b.Vel * (b.Life0 - b.Life), at = from + b.Vel * (b.Life0 * along) + GlLaunchOff(b.Id, b.Owner, from, t, first);
            return new Vector3(at.X, at.Y, z + GlLaunchUp(b.Id, t, first) + 3f);
        }

        void NmRainDraw(Zone z, NmVolley v, float age, bool glow)
        {
            V2.Axes(z.Aim, out V2 dir, out V2 side);
            for (int i = 0; i < Game.RainShots; i++)
            {
                float up = age - Game.RainUp(i), down = Game.RainDown(i), left = down - age; bool last = i == Game.RainShots - 1;
                V2 to = Game.RainSpot(z, i);
                NmMark(to, Game.RainReach(z, i) * 0.77f, (age - RainMarkAt - 0.07f * i) / (down - RainMarkAt - 0.07f * i), glow);
                if (i < v.Up && up >= 0f && up < NmFall)
                {
                    Vector3 from = v.From[i], way = new Vector3(dir.X * (24f + 6f * i) + side.X * (i - 2.5f) * 8f, dir.Y * (24f + 6f * i) + side.Y * (i - 2.5f) * 8f, NmTall);
                    NmNade(t => from + way * (t / NmFall), up, 1.05f, 200f, false, i, glow);
                }
                if (left > 0f && left < NmFall)
                    NmNade(t => { float k = 1f - t / NmFall; return new Vector3(to.X - dir.X * 20f * k, to.Y - dir.Y * 20f * k, NmTall * k + 3f); }, NmFall - left, last ? 2.1f : 1.15f, 0f, last, i, glow);
            }
        }
        const float RainMarkAt = 0.95f;  // s after the press the landing marks begin to show

        /// Where one will land: a thin ring, and a disc that fills it as it comes.
        void NmMark(V2 c, float r, float u, bool glow)
        {
            if (u <= 0f || u >= 1f || glow)
                return;
            float on = Mathf.Clamp01(u * 4f);
            EfBegin(c, 1f); EfDown();
            Circle(c, r * (0.15f + 0.4f * u), NmInk.WithAlpha(0.4f * u), 24); Arc(c, r, 0.8f, NmFire.WithAlpha(0.4f * on), 40); Circle(c, r * u, NmFire.WithAlpha(0.13f * on), 32);
            EfUp(); EfEnd();
        }

        /// A grenade in the air, `age` s along `path`: `turn` degrees a second end over end (0: nose first), its smoke and fire behind it.
        void NmNade(System.Func<float, Vector3> path, float age, float k, float turn, bool fat, int seed, bool glow)
        {
            Vector3 q = path(age);
            if (q.z > NmSeen)
                return;
            V2 c = new V2(q.x, q.y); Vector3 run = q - path(Mathf.Max(0f, age - 0.012f)), d = run.sqrMagnitude > 0.05f ? run.normalized : Vector3.forward;
            if (turn > 0f)
            {
                float g = 0.6f + seed - age * turn * Mathf.Deg2Rad;
                d = new Vector3(Mathf.Cos(g), 0.3f, Mathf.Sin(g)).normalized;
            }
            if (glow)
            {
                EfBegin(c, q.z); EfPuff(c, q.z, 11f * k, NmFire.WithAlpha(0.4f)); EfEnd();
                return;
            }
            if (q.z > 4f)  // its shadow
            {
                EfBegin(c, 1f); EfDown(); Circle(c, 6.5f * k * Mathf.Clamp01(1.3f - q.z / 240f), NmInk.WithAlpha(0.45f * Mathf.Clamp01(1.2f - q.z / 260f)), 14); EfUp(); EfEnd();
            }
            const int many = 12;
            for (int i = many; i >= 1; i--)
            {
                float t = age - 0.016f * i, u = i / (many + 1f);
                if (t < 0f)
                    continue;
                Vector3 e = path(t); V2 ec = new V2(e.x, e.y);
                if (e.z > NmSeen)
                    continue;
                EfBegin(ec, e.z);
                EfPuff(ec, e.z + 3f * u, (2.6f + 4.4f * u) * k, new Rgba(0.84f, 0.8f, 0.72f, 0.42f * (1f - u)));
                if (i < 6)
                    EfPuff(ec, e.z, (3.2f - 0.4f * i) * k, NmFire.WithAlpha(0.75f * (1f - u)));
                EfEnd();
            }
            float l = 6f * k, w = (fat ? 8f : 7f) * k;
            EfBegin(c, q.z);
            EfBar(q - d * (l + 1.4f), q + d * (l + 1.4f), w + 2.4f, w + 2.4f, NmInk, NmInk); EfBall(new V2(q.x + d.x * l, q.y + d.y * l), q.z + d.z * l, w * 0.5f + 1.2f, NmInk, 12);
            EfBar(q - d * l, q + d * l * 0.7f, w, w, NmOlive, NmOlive.Mix(NmOliveLt, 0.45f));
            EfBar(q - d * l, q - d * (l * 0.55f), w * 1.06f, w * 1.06f, OaGold, OaGold); EfBar(q + d * (l * 0.25f), q + d * (l * 0.45f), w * 1.04f, w * 1.04f, OaGold, OaGold);
            EfBall(new V2(q.x + d.x * l * 0.85f, q.y + d.y * l * 0.85f), q.z + d.z * l * 0.85f, w * 0.48f, NmTip, 12);
            EfEnd();
        }

        /// The gun fired: light at the muzzle and under it (no flash drawn), a kick of smoke, sparks, dust round its feet.
        void NmPuffs(NmShot s, float a, bool glow)
        {
            if (a < 0f || a > 0.85f)
                return;
            Vector3 at = s.At, way = s.Way; V2 c = new V2(at.x, at.y); float k = Mathf.Sqrt(s.Kick); int seed = s.Seed;
            Rgba col = new Rgba(1f, 0.72f, 0.36f);
            EfBegin(c, Mathf.Max(6f, at.z));
            if (glow)
            {
                float u = a / 0.14f;
                if (u < 1f) { EfPuff(c, at.z, 46f * k * (1f - 0.3f * u), col.WithAlpha(0.55f * (1f - u))); EfPuff(c, 3f, 60f * k, col.WithAlpha(0.2f * (1f - u))); }
                EfEnd();
                return;
            }
            for (int i = 0; i < 11 * k; i++)
            {
                float v = Mathf.Clamp01(a / (0.5f + 0.3f * Mathf.Abs(EfNoise(seed + i * 5)))), far = (6f + 34f * k * Mathf.Abs(EfNoise(seed + i * 7))) * KnUp(v);
                if (v >= 1f)
                    continue;
                Vector3 e = at + way * far + new Vector3(EfNoise(seed + i * 3), EfNoise(seed + i * 11), EfNoise(seed + i * 13)) * (12f * v) + new Vector3(0f, 0f, 14f * v);
                EfPuff(new V2(e.x, e.y), Mathf.Max(3f, e.z), 3.5f + 9f * k * v, new Rgba(0.75f, 0.73f, 0.7f, 0.34f * (1f - v)));
            }
            for (int i = 0; i < 9 && a < 0.2f; i++)
            {
                float u = a / 0.2f; Vector3 e = (way + new Vector3(EfNoise(seed + i * 17), EfNoise(seed + i * 19), EfNoise(seed + i * 23)) * 0.35f).normalized, o = at + e * (60f * k * KnUp(u));
                EfBar(o, o + e * (9f * (1f - u)), 2f * (1f - u), 0.3f, NmHot, col.WithAlpha(0f));
            }
            EfEnd();
            float w = a / 0.55f;
            if (w >= 1f)
                return;
            EfBegin(s.Feet, 4f);
            for (int i = 0; i < 7; i++)
                EfPuff(s.Feet + V2.FromAngle(i * 0.9f + EfNoise(seed + i)) * (12f + 20f * KnUp(w)), 3f + 6f * w, 5f + 7f * w, NmDust.WithAlpha(0.22f * (1f - w)));
            EfEnd();
        }

        /// A lump of fire `v` through its life: white hot, orange, then soft smoke that thins out.
        void NmRoll(Vector3 p, float r, float v, float seed)
        {
            float hot = Mathf.Clamp01(1f - v / 0.42f), smoke = Mathf.Clamp01((v - 0.2f) / 0.25f) * Mathf.Clamp01((1f - v) / 0.55f);
            if (smoke > 0.01f)
                EfPuff(new V2(p.x, p.y), p.z + 3f, r * 1.75f, new Rgba(0.2f, 0.18f, 0.18f).Mix(new Rgba(0.46f, 0.43f, 0.42f), v).WithAlpha(0.3f * smoke));
            if (hot > 0.01f)
                EfBillow(p, r, 0.34f + 0.72f * hot, 0.95f * Mathf.Clamp01(hot * 2.6f), juiceClock, seed);
        }

        /// A grenade going off on the floor: a white heart, fire rolling up and out of it, a wave, slabs, splinters, then smoke and a scorch. `much`: how much of the fire.
        void NmBoom(V2 c, float r, float a, int seed, float much, bool glow)
        {
            float u = Mathf.Clamp01(a / 0.3f), grow = KnUp(u), fade = 1f - u;
            if (glow)
            {
                if (u < 1f) { EfPuff(c, r * 0.25f, r * (0.8f + 0.5f * grow), NmHot.WithAlpha(0.75f * fade)); EfPuff(c, 3f, r * 1.7f, NmFire.WithAlpha(0.4f * fade)); }
                return;
            }
            float cool = Mathf.Clamp01(1f - (a - 0.7f) / 0.8f);
            EfDown(); Circle(c, r * 0.5f * KnUp(a / 0.08f), NmInk.WithAlpha(0.28f * cool), 28); Circle(c, r * 0.34f * KnUp(a / 0.08f), NmInk.WithAlpha(0.4f * cool), 24);
            for (int i = 0; i < 7; i++)
                NmCrack(c, i * MathX.Tau / 7f + 0.4f * EfNoise(seed + i), r * (0.62f + 0.2f * EfNoise(seed + i * 5)) * KnUp(a / 0.1f), 3.4f * r / 50f, seed + i * 9, a, cool);
            EfUp();
            if (u < 1f) { EfWave(c, r * 1.1f * grow, (14f + 0.16f * r) * fade + 2f, NmFire.Mix(NmHot, 0.5f).WithAlpha(0.85f * fade)); EfWave(c, r * 1.07f * grow, 7f * fade + 2f, OaPale.WithAlpha(0.95f * fade)); }
            int n = Mathf.RoundToInt((r > 66f ? 40 : 22) * much);
            for (int i = 0; i < n; i++)  // fire, rolling up as it cools to smoke
            {
                float late = 0.05f * Mathf.Abs(EfNoise(seed + i * 23)), life = 0.62f + 0.4f * Mathf.Abs(EfNoise(seed + i * 3)), v = (a - late) / life;
                if (v <= 0f || v >= 1f)
                    continue;
                float g = i * 2.4f + 0.4f * EfNoise(seed + i), far = r * (0.1f + 0.5f * Mathf.Sqrt((i + 0.5f) / n)) * KnUp(v * 1.6f), z = r * (0.12f + 0.5f * (1f - (float)i / n)) * KnUp(v * 1.3f) + 16f * v * v;
                NmRoll(new Vector3(c.X + Mathf.Cos(g) * far, c.Y + Mathf.Sin(g) * far, 4f + z), r * (0.1f + 0.13f * Mathf.Sqrt(v)), v, seed + i * 1.7f);
            }
            if (a < 0.1f)
                EfPuff(c, r * 0.22f, r * 0.62f * (1f - a / 0.13f), OaPale);
            if (u < 1f)
                for (int i = 0; i < 16; i++)  // splinters
                {
                    float g = i * 2.4f + EfNoise(seed + i * 13), e = 0.25f + 0.9f * Mathf.Abs(EfNoise(seed + i * 29)), l0 = r * (0.3f + 1.05f * grow);
                    Vector3 d = new Vector3(Mathf.Cos(g) * Mathf.Cos(e), Mathf.Sin(g) * Mathf.Cos(e), Mathf.Sin(e)), o = new Vector3(c.X, c.Y, 5f);
                    EfBar(o + d * l0, o + d * (l0 + r * 0.3f * fade), 3f * fade, 0.4f, OaPale.WithAlpha(fade), NmFire.WithAlpha(0.6f * fade));
                }
            for (int i = 0; i < 9 && a < 0.7f; i++)  // slabs of the floor
            {
                float g = i * MathX.Tau / 9f + 0.5f * EfNoise(seed + i * 7), sp = 0.75f + 0.35f * EfNoise(seed + i * 11), z = (170f * a - 360f * a * a) * (0.8f + 0.35f * EfNoise(seed + i * 17)) * Mathf.Min(1.3f, r / 62f);
                if (z < 0f)
                    continue;
                EfUp(z + 3f);
                EfRock(c + V2.FromAngle(g) * (r * (0.2f + 1.5f * a) * sp), (2f + 1.5f * sp) * Mathf.Min(1.3f, r / 50f), seed + i, new Rgba(0.09f, 0.1f, 0.14f), new Rgba(0.27f, 0.29f, 0.36f), new Rgba(0.56f, 0.6f, 0.7f), NmFire.WithAlpha(0.6f), 1f);
            }
        }

        void NmCrack(V2 at, float g, float len, float wide, int seed, float a, float cool)
        {
            V2 was = at;
            for (int k = 1; k <= 3; k++)
            {
                V2 q = at + V2.FromAngle(g + 0.16f * EfNoise(seed + k)) * (len * k / 3f);
                Line(was, q, wide * (1f - 0.8f * k / 3f), NmInk.WithAlpha(0.85f * cool));
                if (a < 0.5f)
                    Line(was, q, wide * 0.4f * (1f - 0.8f * k / 3f), NmFire.WithAlpha(1f - a / 0.5f));
                was = q;
            }
        }
    }
}
