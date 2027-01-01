using System; using System.Collections.Generic; using System.IO; using System.Linq; using System.Reflection; using Arena; using UnityEngine;
// What the rework mockups still waiting for a pick share (Shot*Mock.cs): the stage they act on, and the small shapes and timings that came with mockups since built and deleted.
// Nothing here is a mockup by itself. Delete what no mockup uses any more.

static partial class Shot {
  /// What the drawing remembers of a player's body: a jump is no movement, so it leaves no trail.
  static void Forget(int id) { foreach (var f in typeof(ArenaApp).GetFields(BindingFlags.NonPublic | BindingFlags.Instance)) { var t = f.FieldType; if (t.IsGenericType && t.GetGenericTypeDefinition() == typeof(Dictionary<,>) && t.GetGenericArguments()[0] == typeof(int) && t.GetGenericArguments()[1].IsNested && t.GetGenericArguments()[1].IsClass) { var d = f.GetValue(app) as System.Collections.IDictionary; if (d != null) d.Remove(id); } } }
}

namespace Arena {
    /// A move of the mockup. Body: a clip of KnightMoves.cs's (h the sword hand, b the way the sword points: round, up; g the other hand on it too; E turned about itself, 90: flat;
    /// the chest, the feet and the whole body), with the weapon to itself. Everything else in px from where it began: x ahead, y to its right, z up.
    public sealed class LightMock
    {
        public string Body;
        public float Len, Zoom = 2.7f;
        public V2 Look = new V2(40f, -6f);
        public Func<float, Vector3> Base = t => Vector3.zero, Eye = t => Vector3.zero;  // (Eye: how far the camera has gone with it)
        public float From, To; public Func<float, string> Say = t => "";  // the part a clip shows (s; To 0: all), and the words on it
        public List<Foe> Foes = new List<Foe>(); public List<Hit> Hits = new List<Hit>(); public List<Slam> Slams = new List<Slam>(); public List<Shot_> Shots = new List<Shot_>();
        public List<Ally> Allies = new List<Ally>();
        public Action<ArenaApp, bool> Fx = (a, glow) => { }; public Action<ArenaApp> Floor = a => { };
        public Func<float, bool> Bare = t => false, Flip = t => false;  // (Bare: its hands empty; Flip: held by the blade, hilt out)
        public Func<float, float> Glow = t => 0.25f;                   // the blade's light

        public sealed class Foe
        {
            public EnemyType Type = EnemyType.Grunt; public Vector3 Stand; internal ArenaApp.KtClip Way; public List<Blow> Blows = new List<Blow>(); public List<float> Struck = new List<float>();
            public float StunFrom = 99f, StunTo = 99f; public List<Vector2> Stuns = new List<Vector2>();
            public Vector3 At(float t)
            {
                Vector3 p = Way != null ? new Vector3(Way.At(0, t, 0f), Way.At(1, t, 0f), Way.At(2, t, 0f)) : Stand; float up = 0f;
                foreach (var b in Blows) if (t > b.T) { float u = Mathf.Clamp01((t - b.T) / b.Dur), o = 1f - (1f - u) * (1f - u); p += b.Go * o; up = Mathf.Max(up, b.Up * Mathf.Sin(MathX.Pi * u)); }
                p.z += up; return p;
            }
            public bool Stunned(float t) => t >= StunFrom && t < StunTo || Stuns.Any(s => t >= s.x && t < s.y);
        }
        public struct Blow { public float T, Dur, Up; public Vector3 Go; }
        public sealed class Hit { public float T, Size = 1f, Dir, Stop = 0.03f, Shake = 2.5f; public Vector3 At; }
        public sealed class Slam { public float T, R, Shake = 8f, Stop = 0.08f; public Vector3 At; }
        public sealed class Shot_ { public float From, To; public Vector3 A, B; }  // an enemy shot, stopped at B
        public sealed class Heal { public float T, Amount; public bool Big, Mark = true; }
        public sealed class Ally
        {
            public Vector3 Stand; public Func<float, Vector3> Moves; public float Hp = 0.4f, DownUntil = -99f, ReviveFrom = 99f, WardFrom = 99f, WardTo = 99f; public List<Heal> Heals = new List<Heal>(); public List<float> Wards = new List<float>();
            public Vector3 At(float t) => Moves != null ? Moves(t) : Stand;
            public float Health(float t) { float h = Hp; foreach (var x in Heals) h += x.Amount * Mathf.Clamp01((t - x.T) / 0.14f); return Mathf.Clamp01(h); }
        }

        public float Script(float real) { float t = real; foreach (var h in stops) if (t > h.x) t = Mathf.Max(h.x, t - h.y); return t; }
        public float Real(float t) { float r = t; foreach (var h in stops) if (h.x < t) r += h.y; return r; }
        List<Vector2> stops = new List<Vector2>();
        public void Done() { stops = Hits.Select(h => new Vector2(h.T, h.Stop)).Concat(Slams.Select(b => new Vector2(b.T, b.Stop))).Where(v => v.y > 0f).OrderBy(v => v.x).ToList(); }
        public float RealLen => Real(Len);

        public void Knock(Foe f, float t, Vector3 go, float up, float dur = 0.45f, float stun = 0.6f)
        {
            f.Blows.Add(new Blow { T = t, Dur = dur, Go = go, Up = up }); f.Struck.Add(t);
            if (stun > 0f) { f.StunFrom = Mathf.Min(f.StunFrom, t + dur * 0.9f); f.StunTo = t + dur + stun; }
        }
        /// Everyone within `r` of `at` thrown out from it.
        public void Throw(float t, Vector3 at, float r, float push, float up, float dur = 0.5f, float stun = 0.6f)
        {
            foreach (var f in Foes)
            {
                Vector3 d = f.At(t) - at; if (d.z > 14f) continue; d.z = 0f; float l = Mathf.Max(1f, d.magnitude); if (l > r + 12f) continue;
                float near = 1f - 0.45f * l / (r + 12f); Knock(f, t + 0.06f * l / r + 0.002f, d / l * (push * near), up * near, dur * (0.75f + 0.25f * near), stun);
            }
        }
    }
    public static class LightMocks { public static V2 XY(Vector3 v) => new V2(v.x, v.y); }  // (the stage looks along x: its right is down the screen)
  public partial class ArenaApp {
        public static LightMock LkNow;
 public static float LkT, LkReal;
 public static V2 LkHome;
        public static readonly Dictionary<int, float> LkLifts = new Dictionary<int, float>();
        public static readonly List<KeyValuePair<V2, float>> LkBarsOf = new List<KeyValuePair<V2, float>>();
        static Rgba LkGold = new Rgba(1f, 0.8f, 0.38f), LkWarm = new Rgba(1f, 0.93f, 0.68f), LkWhite = new Rgba(1f, 0.99f, 0.94f), LkDeep = new Rgba(0.95f, 0.62f, 0.18f), LkGreen = new Rgba(0.55f, 0.98f, 0.62f), LkDust = new Rgba(0.62f, 0.58f, 0.52f), LkRed = new Rgba(1f, 0.42f, 0.28f);
        static bool LkLift(Enemy e, out float z) => LkLifts.TryGetValue(e.Id, out z);
        static Vector3 LkAt(Vector3 px) => new Vector3(LkHome.X + px.x, LkHome.Y + px.y, Mathf.Max(0.5f, px.z));
        static V2 Lk2(Vector3 w) => new V2(w.x, w.y);
        static float LkAge(float t) => LkT < t ? -1f : LkReal - LkNow.Real(t);
        /// Under everyone: the cracks of light where the floor was struck, and what a move lays on it.
        void LkFloor()
        {
            if (LkNow == null) return;
            LkNow.Floor(this);
            foreach (var s in LkNow.Slams)
            {
                float a = LkAge(s.T); if (a < 0f || a > 1.2f || s.R >= 190f) continue; V2 c = Lk2(LkAt(s.At)); int seed = (int)(s.T * 811f); float cool = Mathf.Clamp01(1f - (a - 0.6f) / 0.6f), grow = Mathf.Clamp01(a / 0.09f);
                for (int i = 0; i < 8; i++)
                {
                    float g = i * MathX.Tau / 8f + 0.3f * EfNoise(seed + i), len = Mathf.Min(70f, s.R * 0.7f) * (0.75f + 0.3f * EfNoise(seed + i * 5)) * grow; V2 was = c;
                    for (int k = 1; k <= 3; k++) { V2 n = c + V2.FromAngle(g + 0.18f * EfNoise(seed + i * 9 + k)) * (len * k / 3f); Line(was, n, 3.4f * (1f - 0.7f * k / 3f), new Rgba(0.03f, 0.03f, 0.05f, 0.8f * cool)); if (a < 0.6f) Line(was, n, 1.6f * (1f - 0.7f * k / 3f), LkGold.WithAlpha(1f - a / 0.6f)); was = n; }
                }
            }
        }
        void LkFx(bool glow)
        {
            if (!glow) LkBars();
            if (LkNow == null) return;
            LkNow.Fx(this, glow);
            foreach (var s in LkNow.Shots) LkShot(s, glow);
            foreach (var s in LkNow.Slams) { float a = LkAge(s.T); if (a < 0f || a > 0.9f) continue; V2 c = Lk2(LkAt(s.At)); EfBegin(c, 6f); LkSlam(c, s, a, (int)(s.T * 811f), glow); EfEnd(); }
            foreach (var h in LkNow.Hits)
            {
                float a = LkAge(h.T); if (a < 0f || a > 0.6f) continue;
                Vector3 at = LkAt(h.At); oaCol = LkGold; EfBegin(new V2(at.x, at.y), at.z); OaHit(at, h.Dir, h.Size, a, (int)(h.T * 977f + h.At.y), glow); EfEnd();
            }
        }
        /// The allies' health, so a heal shows.
        void LkBars()
        {
            foreach (var b in LkBarsOf)
            {
                V2 c = b.Key; const float z = 66f, w = 16f; EfBegin(c, z);
                EfBar(new Vector3(c.X - w - 1.2f, c.Y, z), new Vector3(c.X + w + 1.2f, c.Y, z), 6.4f, 6.4f, new Rgba(0.05f, 0.05f, 0.07f, 0.9f), new Rgba(0.05f, 0.05f, 0.07f, 0.9f));
                float f = Mathf.Clamp01(b.Value); Rgba col = f < 0.4f ? new Rgba(1f, 0.45f, 0.32f) : new Rgba(0.42f, 0.9f, 0.45f);
                if (f > 0.01f) EfBar(new Vector3(c.X - w, c.Y, z + 0.6f), new Vector3(c.X - w + 2f * w * f, c.Y, z + 0.6f), 4f, 4f, col, col);
                EfEnd();
            }
        }
        /// What stands up off the floor when it's struck: light, a wave, dust, motes.
        void LkSlam(V2 c, LightMock.Slam s, float a, int seed, bool glow)
        {
            float r = s.R, u = Mathf.Clamp01(a / 0.34f), grow = KnUp(u), fade = 1f - u, k = r >= 190f ? 0.8f : 1f;
            if (glow) { if (u < 1f) { EfPuff(c, 8f, Mathf.Min(r, 90f) * (0.45f + 0.4f * grow), LkGold.WithAlpha(0.6f * fade * fade)); EfWave(c, r * grow, 20f * fade + 3f, LkGold.WithAlpha(0.4f * fade)); } return; }
            if (u < 1f) { EfWave(c, r * 1.03f * grow, (20f * fade + 4f) * k, LkGold.WithAlpha(0.8f * fade)); EfWave(c, r * grow, (9f * fade + 2f) * k, Rgba.White.WithAlpha(0.9f * fade)); if (a < 0.09f) EfPuff(c, 10f, Mathf.Min(r, 90f) * 0.4f * (1f - a / 0.12f), LkWhite.WithAlpha(0.9f)); }
            float spread = Mathf.Min(r, 100f);
            for (int i = 0; i < 12; i++) { float g = i * MathX.Tau / 12f + 0.4f * EfNoise(seed + i * 5), v = Mathf.Clamp01(a / (0.6f + 0.2f * EfNoise(seed + i))); if (v < 1f) EfPuff(c + V2.FromAngle(g) * (spread * (0.3f + 0.7f * KnUp(v))), 4f + 14f * v, 6f + 9f * v, LkDust.WithAlpha(0.26f * (1f - v))); }
            for (int i = 0; i < 16; i++) { float g = i * MathX.Tau / 16f + 0.4f * EfNoise(seed + i * 7), v = a / 0.8f; if (v >= 1f) continue; V2 q = c + V2.FromAngle(g) * (spread * (0.35f + 0.6f * KnUp(v))); float z = 6f + (40f + 30f * EfNoise(seed + i * 3)) * KnUp(v); EfBall(q, z, 1.9f * (1f - v), LkWarm.WithAlpha(1f - v), 6); }
        }
        void LkShot(LightMock.Shot_ b, bool glow)
        {
            float u = (LkT - b.From) / (b.To - b.From), a = LkAge(b.To);
            if (u >= 0f && u < 1f)
            {
                Vector3 q = LkAt(Vector3.Lerp(b.A, b.B, u)), w = LkAt(Vector3.Lerp(b.A, b.B, Mathf.Max(0f, u - 0.07f))); V2 c = new V2(q.x, q.y); EfBegin(c, q.z);
                if (glow) EfPuff(c, q.z, 13f, LkRed.WithAlpha(0.55f)); else { EfBar(q, w, 4.4f, 0.4f, LkRed.WithAlpha(0.8f), LkRed.WithAlpha(0f)); EfBall(c, q.z, 5.4f, LkRed, 10); EfBall(c, q.z + 0.6f, 2.6f, Rgba.White.Mix(LkRed, 0.35f), 8); } EfEnd();
            }
            else if (a >= 0f && a < 0.4f)
            {
                Vector3 at = LkAt(b.B); V2 c = new V2(at.x, at.y); float v = a / 0.4f; EfBegin(c, at.z);
                for (int i = 0; i < 6; i++) { float g = i * MathX.Tau / 6f + b.From * 9f; Vector3 q = at + new Vector3(Mathf.Cos(g) * 16f * KnUp(v), Mathf.Sin(g) * 16f * KnUp(v), 14f * v); EfBall(new V2(q.x, q.y), q.z, 2.2f * (1f - v), (glow ? LkGold : LkWhite).WithAlpha(1f - v), 6); }
                EfEnd();
            }
        }
    static readonly Rgba MmWhite = new Rgba(1f, 0.96f, 0.8f), MmGold = new Rgba(1f, 0.74f, 0.28f), MmFire = new Rgba(1f, 0.45f, 0.1f), MmEmber = new Rgba(0.85f, 0.2f, 0.04f), MmSoot = new Rgba(0.07f, 0.045f, 0.04f);
    static readonly Rgba MmDark = new Rgba(0.12f, 0.07f, 0.055f), MmCrust = new Rgba(0.33f, 0.2f, 0.15f), MmLite = new Rgba(0.6f, 0.4f, 0.28f), MmShotC = new Rgba(1f, 0.3f, 0.4f);
    /// An enemy's shot, as the arena draws one: a red ball, a pale heart.
    void MmFoeShot(V2 at, V2 dir) { Vector3 p = Ro(at, 22f); EfPuff(at, 22f, 11f, MmShotC.WithAlpha(0.35f)); EfStick(p - new Vector3(dir.X, dir.Y, 0f) * 16f, p, 0.4f, 6f, MmShotC.WithAlpha(0f), MmShotC.WithAlpha(0.7f)); RoDisc(p, 5.4f, new Rgba(1f, 0.95f, 0.95f), MmShotC.Mix(MmWhite, 0.25f), MmShotC); }
    // ---- pieces
    void AnGlow(V2 c, float r, Rgba col) { if (col.A <= 0.01f) return; EfBegin(c); EfDown(); FanGradient(c, r, col, col.WithAlpha(0f), 32); EfUp(); EfEnd(); }
    void AnMote(Vector3 p, float s, float a, Rgba col) { if (a <= 0f || s < 0.2f) return; p.z = Mathf.Max(1f, p.z); Rgba core = col.Mix(Rgba.White, 0.65f); for (int k = 0; k < 2; k++) { Vector3 d = RoFace(k * MathX.Pi / 2f + p.x) * (s * 1.7f); EfStick(p - d, p + d, s * 0.7f, s * 0.7f, core.WithAlpha(a), col.WithAlpha(a)); } }
    /// Where needle `i` in a body stands, and which way it points.
    static Vector3 AnIn(Vector3 body, int i, out Vector3 dir) { float an = MathX.Pi + (new[] { 0.1f, -0.75f, -1.25f, 0.5f, -0.35f, 0.9f })[i % 6], up = (new[] { 0.35f, 0.15f, 0.5f, 0.6f, 0.8f, 0.2f })[i % 6]; var o = new Vector3(Mathf.Cos(an), Mathf.Sin(an), up).normalized; dir = -o; return body + new Vector3(o.x * 6f, o.y * 6f, (new[] { 2f, 9f, -5f, 12f, 5f, -2f })[i % 6]); }
    /// A hit: a flat ring facing you and a few sparks.
    void AnPop(Vector3 p, float r, float age, Rgba col) {
      if (age < 0f || age > 0.2f) return; float k = age / 0.2f; EfPuff(RoXY(p), p.z, r * 0.8f * (1f - k), col.Mix(Rgba.White, 0.5f).WithAlpha(0.9f)); RoHoop(p, r * (0.4f + 1.1f * RoOut(k, 0f, 1f)), 0f, MathX.Pi / 2f - 0.64f, 2.6f * (1f - k) + 0.4f, col.WithAlpha(1f - k), 20);
      for (int i = 0; i < 8; i++) { Vector3 d = RoFace(i * MathX.Tau / 8f + p.x); EfStick(p + d * (r * (0.5f + 1.2f * k)), p + d * (r * (0.9f + 1.8f * RoOut(k, 0f, 1f))), 2.6f * (1f - k), 0.4f, Rgba.White.WithAlpha(1f - k), col.WithAlpha(1f - k)); }
    }
    /// It goes off on the floor at `at`: `hot` its heart, `col` the rest.
    void AnBurst(V2 at, float R, float age, int seed, Rgba hot, Rgba col, float pillar = 0f) {
      if (age < 0f || age > 0.95f) return; float e = RoOut(age, 0f, 0.3f), k = RoL(age, 0f, 0.42f), f = 1f - RoL(age, 0.08f, 0.8f);
      EfBegin(at); EfDown(); FanGradient(at, R, hot.WithAlpha(0.6f * f), col.WithAlpha(0.1f * f), 40); if (k < 1f) Arc(at, R * e, 6f * (1f - k) + 1.5f, hot.WithAlpha(1f - k), 56); EfUp(); if (k < 1f) { EfWave(at, R * e, 44f * (1f - k) + 4f, col.WithAlpha(0.85f * (1f - k)), 52); EfWave(at, R * 0.6f * e, 60f * (1f - k), hot.WithAlpha(0.6f * (1f - k)), 44); } EfEnd();
      if (age < 0.2f) { float q = age / 0.2f; EfDome(at, R * (0.35f + 0.55f * RoOut(q, 0f, 1f)), R * (0.3f + 0.4f * RoOut(q, 0f, 1f)), col.WithAlpha(0.55f * (1f - q))); EfPuff(at, 20f, R * 0.42f * (0.6f + 0.6f * q), hot.WithAlpha(0.95f * (1f - q))); }
      for (int i = 0; i < 14 && k < 1f; i++) { float an = (i + 0.7f * RoH(i + seed)) * MathX.Tau / 14f, up = 0.15f + 0.75f * RoH(i + seed + 40), far = R * (0.75f + 0.5f * RoH(i + seed + 80)); V2 d = V2.FromAngle(an); Func<float, Vector3> o = u => Ro(at + d * (far * u), 12f + far * 0.55f * up * u); EfStick(o(e * (0.2f + 0.75f * k)), o(e), 4.5f * (1f - k), 0.6f, Rgba.White.WithAlpha(1f - k), col.WithAlpha(0.8f * (1f - k))); }
      for (int i = 0; i < 20; i++) { float an = RoH(i + seed + 9) * MathX.Tau, sp = R * (0.5f + 0.9f * RoH(i + seed + 31)), life = 0.45f + 0.5f * RoH(i + seed + 57); if (age > life) continue; float u = age / life; AnMote(Ro(at + V2.FromAngle(an) * (sp * (1f - (1f - u) * (1f - u))), 14f + (80f * RoH(i + seed + 77)) * u * (1.5f - u)), 2.6f * (1f - 0.6f * u), 1f - u, col); }
      if (pillar > 0f && age < 0.55f) { float q = 1f - RoL(age, 0.06f, 0.55f); RoShaft(at, R * 0.9f * q + 6f, pillar, col.WithAlpha(0.6f * q)); RoShaft(at, R * 0.4f * q + 3f, pillar * 1.2f, hot.WithAlpha(0.9f * q)); }
    }
    /// A ring closing on a body: it's marked.
    void AnMark(V2 c, float r, float a, float t, Rgba col) { if (a <= 0f) return; EfBegin(c); EfDown(); FanGradient(c, r, col.WithAlpha(0.3f * a), col.WithAlpha(0.06f * a), 28); Arc(c, r, 2.2f, col.WithAlpha(0.9f * a), 32); for (int i = 0; i < 5; i++) { V2 d = V2.FromAngle(t * 1.6f + i * MathX.Tau / 5f); Line(c + d * (r - 5f), c + d * (r + 5f), 2.4f, col.Mix(Rgba.White, 0.4f).WithAlpha(a)); } EfUp(); EfEnd(); }
    static readonly Rgba RoCore = new Rgba(1f, 1f, 0.9f), RoHot = new Rgba(1f, 0.87f, 0.42f), RoMid = new Rgba(1f, 0.68f, 0.18f), RoDeep = new Rgba(1f, 0.42f, 0.08f), RoHeal = new Rgba(0.45f, 1f, 0.55f);
    static float RoS(float t, float a, float b) { float u = Mathf.Clamp01((t - a) / (b - a)); return u * u * (3f - 2f * u); }
    static float RoL(float t, float a, float b) => Mathf.Clamp01((t - a) / (b - a));
    static float RoOut(float t, float a, float b) { float u = 1f - RoL(t, a, b); return 1f - u * u * u; }
    static float RoH(int i) => Hash01(i * 7 + 3);
    static V2 RoXY(Vector3 v) => new V2(v.x, v.y);
    static Vector3 Ro(V2 p, float z) => new Vector3(p.X, p.Y, Mathf.Max(0.5f, z));
    /// A way in the plane that faces the camera.
    static Vector3 RoFace(float a) => new Vector3(Mathf.Cos(a), -0.6f * Mathf.Sin(a), 0.8f * Mathf.Sin(a));
    static Vector3 RoFly(Vector3 at, V2 by, float t, float t0, float high, float over = 0.5f) => at + new Vector3(by.X, by.Y, 0f) * RoOut(t, t0, t0 + over) + new Vector3(0f, 0f, high * Mathf.Sin(MathX.Pi * RoL(t, t0, t0 + over * 0.9f)));
    /// A ball that shines by itself: no shadow side, brightest in its middle.
    void RoDisc(Vector3 p, float r, Rgba mid, Rgba body, Rgba rim) {
      EfSolidAt(RoXY(p)); Vector3 at = EfCam(p); Color a = EfInk(mid), b = EfInk(body), c = EfInk(rim); const int n = 20;
      for (int i = 0; i < n; i++) { V2 u = V2.FromAngle(i * MathX.Tau / n), v = V2.FromAngle((i + 1) * MathX.Tau / n); Vector3 u3 = new Vector3(u.X, u.Y, 0f) * r, v3 = new Vector3(v.X, v.Y, 0f) * r; EfTriCam(at, at + u3 * 0.45f, at + v3 * 0.45f, a, a, a); EfQuadCam(at + u3 * 0.45f, at + u3 * 0.8f, at + v3 * 0.8f, at + v3 * 0.45f, a, b, b, a); EfQuadCam(at + u3 * 0.8f, at + u3, at + v3, at + v3 * 0.8f, b, c, c, b); }
      EfSolidDone();
    }
    /// A shaft of light: soft sides, and a round foot that fades into the floor.
    void RoShaft(V2 at, float w, float h, Rgba col, float top = 0f, float z0 = 0f) {
      if (col.A <= 0.01f) return; EfSolidAt(at); const int n = 12; Color none = EfInk(col.WithAlpha(0f)); Vector3 hi0 = EfCam(Ro(at, z0 + h)) - EfCam(Ro(at, z0));
      for (int i = 0; i < n; i++) {
        float a = -1f + 2f * i / n, b = -1f + 2f * (i + 1) / n, sa = Mathf.Sqrt(1f - a * a), sb = Mathf.Sqrt(1f - b * b); Color ca = EfInk(col.WithAlpha(col.A * sa * sa * sa)), cb = EfInk(col.WithAlpha(col.A * sb * sb * sb)), ta = EfInk(col.WithAlpha(col.A * top * sa)), tb = EfInk(col.WithAlpha(col.A * top * sb));
        Vector3 la = EfCam(Ro(at + new V2(a * w * 0.5f, 0f), z0 + 1f)), lb = EfCam(Ro(at + new V2(b * w * 0.5f, 0f), z0 + 1f)), fa = EfCam(Ro(at + new V2(a * w * 0.5f, sa * w * 0.5f), z0 + 1f)), fb = EfCam(Ro(at + new V2(b * w * 0.5f, sb * w * 0.5f), z0 + 1f));
        EfQuadCam(la, la + hi0, lb + hi0, lb, ca, ta, tb, cb); EfQuadCam(la, fa, fb, lb, ca, none, none, cb);
      }
      EfSolidDone();
    }
    /// A hoop round `p`, tipped by `tip` (0 level), turned by `turn`.
    void RoHoop(Vector3 p, float r, float turn, float tip, float w, Rgba col, int segs, float part = 1f) {
      V2 u = V2.FromAngle(turn), v = u.Orthogonal(); float ct = Mathf.Cos(tip), st = Mathf.Sin(tip); Vector3 q = default(Vector3);
      for (int i = 0; i <= segs; i++) { float a = MathX.Tau * part * i / segs; V2 f = u * (Mathf.Cos(a) * r) + v * (Mathf.Sin(a) * r * ct); Vector3 n = p + new Vector3(f.X, f.Y, Mathf.Sin(a) * r * st); n.z = Mathf.Max(0.6f, n.z); if (i > 0) EfStick(q, n, w, w, col, col); q = n; }
    }
    /// The ally healed: a green ring climbing it, crosses rising.
    void RoHealed(V2 at, float age, int seed) {
      if (age < 0f || age > 0.9f) return; float k = age / 0.9f, a = 1f - RoL(k, 0.5f, 1f); EfBegin(at); EfDown(); Circle(at, 26f, RoHeal.WithAlpha(0.28f * a), 24); Arc(at, 26f, 2.4f, RoHeal.WithAlpha(0.9f * a), 32); EfUp(); EfEnd(); EfWave(at, 23f, 30f, RoHeal.WithAlpha(0.45f * a), 26, 0f, MathX.Tau, 0f); RoHoop(Ro(at, 4f + 46f * RoOut(k, 0f, 1f)), 21f, 0f, 0f, 2.2f, RoHeal.WithAlpha(a * (1f - k)), 22);
      for (int i = 0; i < 6; i++) { float an = RoH(i + seed) * MathX.Tau; Vector3 p = Ro(at + V2.FromAngle(an) * (13f + 9f * RoH(i + seed + 5)), 8f + (40f + 26f * RoH(i + seed + 11)) * k); float s = 4.2f; EfStick(p - RoFace(0f) * s, p + RoFace(0f) * s, 2.6f, 2.6f, RoHeal.WithAlpha(a), RoHeal.WithAlpha(a)); EfStick(p - RoFace(MathX.Pi / 2f) * s, p + RoFace(MathX.Pi / 2f) * s, 2.6f, 2.6f, RoHeal.WithAlpha(a), RoHeal.WithAlpha(a)); }
    }
    static readonly Rgba BwMid = Hx(0xb3162c), BwDust = Hx(0x8a6a62);
    static float BwH(int i) => Hash01(i * 7 + 5);
    static float BwOut(float x) { x = Mathf.Clamp01(x); return 1f - (1f - x) * (1f - x) * (1f - x); }
    static Vector3 Bw3(V2 p, float z) => new Vector3(p.X, p.Y, Mathf.Max(0.5f, z));
    static V2 BwXY(Vector3 v) => new V2(v.x, v.y);
    /// A cord of two veins wound round each other from your hand to `b`; `pulse` 0-1: a beat of blood on its way to the fist; `taut` 0-1.
    void BwCord(Vector3 a, Vector3 b, float t, float pulse, float taut, float w = 1f) {
      Vector3 d = b - a; float len = d.magnitude; if (len < 6f) return; Vector3 f = d / len, s = Vector3.Cross(f, new Vector3(0f, 0f, 1f)).normalized, u = Vector3.Cross(s, f); int n = Mathf.Clamp((int)(len / 9f), 5, 30); float sag = (1f - taut) * Mathf.Min(16f, len * 0.12f);
      Func<float, Vector3> mid = q => { Vector3 p = a + d * q - new Vector3(0f, 0f, sag * 4f * q * (1f - q)); p.z = Mathf.Max(p.z, 2f); return p; };
      for (int k = 0; k < 2; k++) { Vector3 p = a; float w0 = 1f;
        for (int i = 1; i <= n; i++) { float q = i / (float)n, an = q * len * 0.11f - t * 5f + k * MathX.Pi, r = 2.5f * w * Mathf.Sin(q * MathX.Pi), g = pulse > 0f && pulse < 1f ? Mathf.Exp(-(q - pulse) * (q - pulse) * 160f) : 0f; Vector3 at = mid(q) + (s * Mathf.Cos(an) + u * Mathf.Sin(an)) * (r + 1.6f * g); float wide = (2.6f + 0.8f * Mathf.Sin(q * 40f)) * w * (1f + 1.6f * g);
          Rgba c = (k == 0 ? BsRedC : BwMid).Mix(BsHot, g * 0.8f); EfStick(p, at, w0, wide, c, c); p = at; w0 = wide; } }
      if (pulse > 0f && pulse < 1f) { Vector3 p = mid(pulse); EfPuff(BwXY(p), p.z, 8f * w, BsBright.WithAlpha(0.6f)); }
    }
    void BwHoop(Vector3 c, Vector3 way, float r, float w, Rgba col) {
      Vector3 s = Vector3.Cross(way, Mathf.Abs(way.z) > 0.9f ? new Vector3(1f, 0f, 0f) : new Vector3(0f, 0f, 1f)).normalized, u = Vector3.Cross(s, way); Vector3 p = c + s * r;
      for (int i = 1; i <= 24; i++) { float a = MathX.Tau * i / 24f; Vector3 q = c + s * (Mathf.Cos(a) * r) + u * (Mathf.Sin(a) * r); if (q.z > 0.5f && p.z > 0.5f) EfStick(p, q, w, w, col, col); p = q; }
    }
    /// A blow landing: a small white heart, a hoop standing across the way it went, the blood knocked out the far side.
    void BwImpact(Vector3 at, Vector3 way, float a, float size, int seed) {
      const float life = 0.34f; if (a < 0f || a > life) return; way = way.normalized; float k = a / life, e = BwOut(k * 1.3f), f = 1f - k; Vector3 s = Vector3.Cross(way, Mathf.Abs(way.z) > 0.9f ? new Vector3(1f, 0f, 0f) : new Vector3(0f, 0f, 1f)).normalized, u = Vector3.Cross(s, way);
      if (a < 0.07f) { float q = 1f - a / 0.07f; EfBall(BwXY(at), at.z, 7f * size * q, Rgba.White); for (int i = 0; i < 6; i++) { float an = i * MathX.Tau / 6f + seed; Vector3 o = s * Mathf.Cos(an) + u * Mathf.Sin(an) - way * 0.25f; EfStick(at + o * (6f * size), at + o * ((12f + 16f * BwH(seed + i)) * size), 3.2f * size * q, 0.4f, Rgba.White, BsHot.WithAlpha(0.2f)); } }
      BwHoop(at + way * (10f * size * e), way, (8f + 24f * e) * size, 4.6f * size * f * f + 0.4f, BsBright.WithAlpha(f)); BwHoop(at + way * (24f * size * e), way, (5f + 15f * e) * size, 2.6f * size * f * f + 0.3f, BsHot.WithAlpha(f * 0.8f));
      int n = (int)(8 + 5 * size); for (int i = 0; i < n; i++) { float an = i * 2.4f + seed, open = 0.18f + 0.5f * BwH(seed + i * 3), l = (24f + 44f * BwH(seed + i)) * size; Vector3 d = (way + (s * Mathf.Cos(an) + u * Mathf.Sin(an)) * open).normalized, h = at + d * (l * e + 6f), b = at + d * (l * BwOut(k * 0.8f - 0.12f) * 0.8f + 2f); float drop = 60f * a * a * (1f + BwH(i)); h.z = Mathf.Max(1f, h.z - drop); b.z = Mathf.Max(1f, b.z - drop * 0.6f); EfStick(h, b, (4.2f + 2.4f * BwH(i + 9)) * size * f + 0.3f, 0.5f, BsRedC.Mix(BsHot, 0.5f * f * BwH(i + 4)), BsDark.WithAlpha(0.5f * f)); if (i % 2 == 0) EfBall(BwXY(h), h.z, (1.6f + 1.8f * BwH(i + 2)) * size * f + 0.3f, BsRedC); }
    }
    /// The floor broken: a dent, cracks run out of it with blood in them, the dust and the wave.
    void BwCrater(V2 at, float R, float a, int seed) {
      if (a < 0f || a > 1.6f) return; float e = BwOut(a / 0.18f), fade = Mathf.Clamp01((1.6f - a) / 0.6f);
      EfDown(); Circle(at, R * 0.62f * e, BsDark.WithAlpha(0.55f * fade), 30); Circle(at, R * 0.36f * e, new Rgba(0.06f, 0f, 0.02f).WithAlpha(0.7f * fade), 26);
      for (int i = 0; i < 11; i++) { float an = i * MathX.Tau / 11f + 0.3f * BwH(seed + i); V2 p = at + V2.FromAngle(an) * (R * 0.2f); for (int j = 0; j < 4; j++) { an += (BwH(seed + i * 5 + j) - 0.5f) * 0.9f; V2 q = p + V2.FromAngle(an) * (R * (0.17f + 0.12f * BwH(i + j)) * e); Line(p, q, (6f - 1.4f * j) * R / 90f, new Rgba(0.05f, 0f, 0.02f).WithAlpha(0.85f * fade)); Line(p, q, (2.6f - 0.6f * j) * R / 90f, BsRedC.Mix(BsBright, Mathf.Clamp01(1f - a * 2f)).WithAlpha(0.9f * fade)); p = q; } } EfUp(EfHand);
      float w = Mathf.Clamp01(1f - a / 0.45f); if (w > 0f) { EfWave(at, R * (0.35f + 0.75f * BwOut(a / 0.4f)), R * 0.42f * w, BsRedC.WithAlpha(0.95f * w), 44); EfWave(at, R * (0.2f + 0.6f * BwOut(a / 0.4f)), R * 0.7f * w * (1f - w * 0.4f), BsBright.WithAlpha(0.6f * w), 40, 0.3f); EfHoop(at, 3f, R * (0.4f + 0.85f * BwOut(a / 0.35f)), 5f * w, BsHot.WithAlpha(w), 44); }
      for (int i = 0; i < 26; i++) { V2 d = V2.FromAngle(i * 2.4f + seed); float v = R * (0.5f + 1.6f * BwH(seed + i + 11)), up = 90f + 190f * BwH(seed + i + 23); Func<float, Vector3> way = q => Bw3(at + d * (R * 0.25f + v * q), 6f + up * q - 330f * q * q); if (6f + up * a - 330f * a * a < 0f) continue; EfStick(way(a), way(Mathf.Max(0f, a - 0.055f)), 5.4f * R / 90f, 0.6f, BsRedC.Mix(BsHot, 0.3f * BwH(i)), BsDark.WithAlpha(0.3f)); }
      for (int i = 0; i < 9; i++) { float s = Mathf.Clamp01(a / 0.8f); if (s >= 1f) break; V2 q = at + V2.FromAngle(i * 0.7f) * (R * (0.45f + 0.7f * BwOut(s))); EfPuff(q, 7f + 12f * s, (11f + 13f * s) * R / 90f, BwDust.WithAlpha(0.42f * (1f - s))); }
    }
    static string pnLook;  // which; null: the game's own
    static bool PnIs(string look) => look == "warfan" || look == "tatami" || look == "ink" || look == "blades";
  }
}
