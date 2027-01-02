using System; using System.Collections.Generic; using System.IO; using System.Linq; using System.Reflection; using Arena; using UnityEngine;
// TITHECLIP=<id>[,<every>[,<from>,<to>]] (GPU=1 VIEW=3d; tithemock.sh runs it, 1 player): the Vein Tithe's rework acted out by the real figure and enemies in the real arena
// (TitheMocks below; Docs/VeinTitheRework.md says what each is). Ids: bloodroot openheart. A mockup: no rules are played. The stage is ShotMockKit.cs's, the blood ShotLashMock.cs's (Ls...), the tubes ShotHealMock.cs's.
// tithemock.sh compiles copies of a few of the game's files that ask this one first, so the game has nothing of it.
static partial class Shot {
  static bool TitheClip(string name, Action frame) {
    var env = Environment.GetEnvironmentVariable("TITHECLIP"); if (env == null) return false;
    var inv = System.Globalization.CultureInfo.InvariantCulture; Func<string, string, string> var_ = (k, no) => Environment.GetEnvironmentVariable(k) ?? no;
    var q = env.Split(','); int every = q.Length > 1 ? int.Parse(q[1]) : 1;
    const BindingFlags inst = BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance;
    var g = host.Game; g.Bot = false; g.Enemies.Clear(); g.Bullets.Clear(); g.Zones.Clear(); g.Orbs.Clear(); g.Coins.Clear(); g.Loots.Clear(); g.Patches.Clear(); g.Props.Clear(); g.Minions.Clear(); g.Effects.Clear();
    g.RoomsUp = false; g.Layout = LayoutId.Open; g.LayoutAge = 5f; typeof(Game).GetField("rng", inst).SetValue(g, new System.Random(4));
    var m = TitheMocks.Of(q[0]); V2 home = new V2(640f, 470f);
    me.Kit = Kit.Hemomancer; me.Role = Role.Tank; me.Stats = new Stats(); me.Def = Defs.Get(Role.Tank); me.Weapon = Defs.WeaponOf(WeaponId.BloodBlast); me.MaxHp = me.Hp = 500f; me.Pos = me.Disp = home; me.Aim = 0f; me.Combo = 0;
    foreach (var sl in me.Slots) sl.Id = AbilityId.None;
    var foes = new List<Enemy>(); Func<EnemyType, V2, Enemy> put = (type, at) => { var e = (Enemy)typeof(Game).GetMethod("SpawnEnemyAt", inst).Invoke(g, new object[] { type, at, 0f, 0, false }); e.SpawnT = 0f; e.Spawning = false; e.Pos = e.Disp = at; e.Speed = 0f; e.Hp = e.MaxHp = 1e6f; return e; };
    for (int k = 0; k < TitheMocks.Foes.Length; k++) foes.Add(put(TitheMocks.Kind(k), home + LightMocks.XY(TitheMocks.At(k, 0f))));
    var far = put(EnemyType.Brute, new V2(1500f, 80f));
    float zoom = float.Parse(var_("TTZOOM", "2.4"), inv); V2 look = new V2(8f, -18f);
    int from = q.Length > 2 ? int.Parse(q[2]) : 0, len = q.Length > 3 ? int.Parse(q[3]) : Mathf.RoundToInt(m.RealLen * 60f), n = 0;
    var steps = new List<string>(); var set = new Action<string, object>((k, v) => typeof(ArenaApp).GetField(k, f2).SetValue(app, v)); Input.mousePosition = new Vector3(1275f, 5f, 0f); set("aimLine", false);
    var rattle = typeof(ArenaApp).GetMethod("Rattle", f2); float was = -1f; ArenaApp.LkHome = home; ArenaApp.LkNow = m; ArenaApp.LsStart();
    for (int i = -30; i < len; i++) {
      float real = Mathf.Max(0f, i / 60f), t = m.Script(real); ArenaApp.LkT = t; ArenaApp.LkReal = real;
      g.State = MatchState.Fighting; me.Hp = me.MaxHp; me.InvulnT = 9f; me.FireCd = 1f; g.Orbs.Clear(); g.Coins.Clear(); g.Loots.Clear(); g.Bullets.Clear(); g.Effects.Clear(); g.Zones.Clear();
      foreach (var id in g.Enemies.Keys.ToList()) if (!foes.Contains(g.Enemies[id]) && g.Enemies[id] != far) g.Enemies.Remove(id);
      HostInput = () => new PlayerInput { AimAt = me.Pos + new V2(240f, 0f) }; me.Pos = me.Disp = home + LightMocks.XY(m.Base(t));
      foreach (var e in foes) e.Pos = e.Disp = new V2(1500f, 860f);  // (out of its way while the game plays its frame)
      if (i > 0) { foreach (var v in m.Hits) if (m.Real(v.T) > was && m.Real(v.T) <= real && v.Shake > 0f) rattle.Invoke(app, new object[] { v.Shake, 0.22f }); was = real; }
      Step(host); me.InvulnT = 0f; me.Flash = 0f; me.Aim = 0f; far.Pos = far.Disp = new V2(1500f, 80f); far.FireT = 99f; me.Pos = me.Disp = home + LightMocks.XY(m.Base(t)); g.Bullets.Clear(); g.Effects.Clear(); g.Zones.Clear();
      for (int k = 0; k < foes.Count; k++) {
        var e = foes[k]; var at = TitheMocks.At(k, t); e.Pos = e.Disp = home + LightMocks.XY(at); e.Hp = e.MaxHp; e.FireT = 99f; e.FrozenT = e.FrostChillT = e.IceT = e.SlowT = 0f; e.StunT = 0f; e.Flash = 0f; e.Ang = e.Facing = (me.Pos - e.Pos).Angle;
        ArenaApp.LkLifts[e.Id] = at.z; e.AirFrom = 0f; e.AirMax = 0.6f; e.AirT = at.z > 3f ? 0.3f : 0f; foreach (float b in TitheMocks.Struck[k]) if (t >= b && real - m.Real(b) < 0.09f) e.Flash = 0.1f;
      }
      Time.time += 1f / 60f; Time.unscaledTime += 1f / 60f; Time.deltaTime = Time.unscaledDeltaTime = 1f / 60f; Time.frameCount++;
      var lean = (V2)typeof(ArenaApp).GetField("tdLean", f2).GetValue(app); set("camZoom", zoom); set("camFocus", home + look + LightMocks.XY(m.Base(t)) * 0.5f - new V2(lean.X, -lean.Y)); set("trauma", 0f);
      if (i >= from && (i - from) % every == 0) { GpuRecord(name + "-" + n++.ToString("0000"), true, frame); steps.Add(var_("TTLABEL", "0") == "1" ? t.ToString("0.00", inv) : TitheMocks.Say(t)); }
      else { Graphics.Card = (a, x, y, z) => { }; frame(); Graphics.Card = null; }
      GL.Tris.Clear(); GUI.Log.Clear();
    }
    File.WriteAllLines(name + ".steps", steps); Console.Error.WriteLine("{0} frames", n); Environment.Exit(0); return true;
  }
}

namespace Arena
{
    public static class TitheMocks
    {
        // --- The stage: px from where it began, x ahead, y to its right (down the screen), z up
        public static readonly Vector2[] Foes = { new Vector2(118f, 26f), new Vector2(92f, -78f), new Vector2(-98f, 52f), new Vector2(186f, -34f), new Vector2(-122f, -52f), new Vector2(160f, 92f), new Vector2(-196f, 8f), new Vector2(30f, 104f) };
        public static EnemyType Kind(int k) => k == 3 ? EnemyType.Brute : EnemyType.Grunt;
        public static bool Heavy(int k) => k == 3;
        public static float Wide(int k) => Heavy(k) ? 24f : 14.5f;
        public static readonly List<float>[] Struck = Foes.Select(f => new List<float>()).ToArray();
        static Vector3 V(float x, float y, float z = 0f) => new Vector3(x, y, z);
        public static float S(float t, float a, float b) { float u = Mathf.Clamp01((t - a) / (b - a)); return u * u * (3f - 2f * u); }
        public static float L(float t, float a, float b) => Mathf.Clamp01((t - a) / (b - a));
        public static float Out(float t, float a, float b) { float u = 1f - L(t, a, b); return 1f - u * u * u; }
        public static bool Root; static LightMock m; internal static ArenaApp.KtClip Body;
        public const float End = 4.9f, Len = 6.3f;      // when it ends for them, how long the clip is
        static readonly float[] Beats = { 1.35f, 2.05f, 2.75f, 3.45f, 4.1f };
        public static float Beat(float t) { float b = 0f; foreach (float x in Beats) if (t >= x) b = Mathf.Exp(-(t - x) * 6f); return b; }
        /// How far out the last beat's pulse is, 0 to 1 (past 1: none).
        public static float Pulse(float t) { float p = 2f; foreach (float x in Beats) if (t >= x) p = (t - x) / 0.42f; return p; }
        /// Which are nearer get it first.
        public static float Caught(int k) => Root ? 0.5f + 0.0023f * Foes[k].magnitude : 0.74f + 0.0009f * Foes[k].magnitude;
        public static float Freed(int k) => Root ? End + 0.0012f * k : End + 0.05f + 0.0011f * Foes[k].magnitude;
        public static string Say(float t) => t < 1.3f ? "The cast" : t < 4.25f ? "Held (15 s in the game)" : "The end: every one of them is hit";

        /// Where enemy k is.
        public static Vector3 At(int k, float t)
        {
            float c = Caught(k), f = Freed(k), walk = Mathf.Min(t, c) - c; Vector2 s = Foes[k], way = s * (-1f / s.magnitude); Vector3 p = V(s.x + way.x * 34f * walk, s.y + way.y * 34f * walk);
            float b = Beat(t), shiver = t > c && t < f ? 1f : 0f; p.x += shiver * 1.1f * Mathf.Sin(t * 41f + k * 2f); p.y += shiver * 0.8f * Mathf.Sin(t * 37f + k);
            if (Root)
            {
                float high = Heavy(k) ? 13f : 31f + 5f * ArenaApp.LsNoise(k * 7); if (t > c) p.z = high * Out(t, c + 0.02f, c + 0.34f) * (1f + 0.07f * Mathf.Sin(t * 2.6f + k)) + 5f * b * S(t, c, c + 0.5f);
                p.z += (Heavy(k) ? 16f : 40f) * S(t, 4.42f, 4.72f); if (t > f - 0.11f) { float u = L(t, f - 0.11f, f); p.z *= 1f - u * u; } if (t > f) p.z = (Heavy(k) ? 4f : 20f) * Mathf.Sin(MathX.Pi * L(t, f, f + 0.34f));
            }
            else
            {
                float jerk = 15f * Mathf.Sin(MathX.Pi * 0.5f * Out(t, c, c + 0.12f)) + (Heavy(k) ? 3f : 9f) * b * S(t, c, c + 0.4f) + 16f * S(t, 4.35f, 4.75f); if (t > c) { p.x += way.x * jerk; p.y += way.y * jerk; }
                if (t > f) { float o = Out(t, f, f + 0.5f) * (Heavy(k) ? 14f : 52f); p.x -= way.x * o; p.y -= way.y * o; p.z = (Heavy(k) ? 5f : 34f) * Mathf.Sin(MathX.Pi * L(t, f, f + 0.46f)); }
            }
            return p;
        }

        // --- The body (KatanaMoves.cs's clip language; HemoClips.cs says what the letters are)
        const string Guard0 = "h 0 13 12 23", RootBody =
              "h 0 13 12 23,.14 15 9 15,.27 3 9 55,.33 3 8 57,.42 21 9 6,.92 21 9 6,1.22 13 21 25,1.35 14 20 20,1.6 13 21 26,2.05 14 20 20,2.3 13 21 26,2.75 14 20 20,3 13 21 26,3.45 14 20 20,3.7 13 21 26,4.1 15 19 16,4.38 17 15 10,4.66 1 19 54,4.78 1 18 56,4.9 22 12 8,5.35 22 12 8,5.8 13 12 23"
            + "|l 0 14 -11 25,.14 15 -9 15,.27 3 -9 55,.33 3 -8 57,.42 21 -9 6,.92 21 -9 6,1.22 13 -21 25,1.35 14 -20 20,1.6 13 -21 26,2.05 14 -20 20,2.3 13 -21 26,2.75 14 -20 20,3 13 -21 26,3.45 14 -20 20,3.7 13 -21 26,4.1 15 -19 16,4.38 17 -15 10,4.66 1 -19 54,4.78 1 -18 56,4.9 22 -12 8,5.35 22 -12 8,5.8 14 -11 25"
            + "|n 0 12,.14 26,.28 -20,.42 54,.92 50,1.22 6,1.35 15,1.6 5,2.05 15,2.3 5,2.75 15,3 5,3.45 15,3.7 5,4.1 24,4.38 36,4.66 -24,4.78 -28,4.9 50,5.35 44,5.8 12|c 0 4,.14 10,.28 0,.42 14,.92 13,1.22 5,4.1 7,4.38 11,4.66 -1,4.78 -1,4.9 13,5.35 12,5.8 4|w 0 8,.14 0,5.35 0,5.8 8|u .16 0,.28 17,.34 18,.42 0,4.5 0,4.7 9,4.8 9,4.9 0"
            + "|R 0 -6 7 0,.28 -7 7 9,.42 -12 9 0,.92 -12 9 0,1.2 -6 9 0,4.4 -8 9 0,4.72 -7 9 5,4.9 -12 10 0,5.4 -12 10 0,5.8 -6 7 0|L 0 7 -6 0,.28 6 -7 12,.42 13 -8 0,.92 13 -8 0,1.2 7 -8 0,4.4 9 -9 0,4.72 7 -8 6,4.9 14 -9 0,5.4 14 -9 0,5.8 7 -6 0"
            + "|g 0 0,.2 1,.4 1,.44 .2,1.2 .5,4.3 .6,4.6 1,4.9 1,5 0|e .26 0,.33 1,.46 1,.56 0,4.5 0,4.6 1,4.96 1,5.1 0|E .26 0,.33 1,.46 1,.56 0,4.5 0,4.6 1,4.96 1,5.1 0",
            HeartBody =
              "h 0 13 12 23,.13 12 4 32,.3 11 2 31,.38 11 2 32,.47 0 28 37,.68 -1 28 38,.95 6 17 53,1.35 8 13 47,1.5 6 15 54,2.05 8 13 47,2.2 6 15 54,2.75 8 13 47,2.9 6 15 54,3.45 8 13 47,3.6 6 15 54,4.1 9 10 49,4.35 7 10 57,4.72 19 9 37,4.8 19 9 37,4.9 20 2 32,4.96 20 2 31,5.04 2 27 30,5.35 3 26 28,5.8 13 12 23"
            + "|l 0 14 -11 25,.13 12 -4 32,.3 11 -2 31,.38 11 -2 32,.47 0 -28 37,.68 -1 -28 38,.95 6 -17 53,1.35 8 -13 47,1.5 6 -15 54,2.05 8 -13 47,2.2 6 -15 54,2.75 8 -13 47,2.9 6 -15 54,3.45 8 -13 47,3.6 6 -15 54,4.1 9 -10 49,4.35 7 -10 57,4.72 19 -9 37,4.8 19 -9 37,4.9 20 -2 32,4.96 20 -2 31,5.04 2 -27 30,5.35 3 -26 28,5.8 14 -11 25"
            + "|n 0 12,.14 30,.38 38,.48 -34,.68 -30,.95 -10,1.35 0,1.5 -10,2.05 0,2.2 -10,2.75 0,2.9 -10,3.45 0,3.6 -10,4.1 4,4.35 -12,4.72 14,4.88 34,4.97 36,5.05 -20,5.35 -14,5.8 12|c 0 4,.14 9,.38 11,.48 0,.95 2,1.35 5,1.5 2,2.05 5,2.2 2,2.75 5,2.9 2,3.45 5,3.6 2,4.35 2,4.72 8,4.9 12,5.05 1,5.8 4|w 0 8,.14 0,5.35 0,5.8 8|s .14 0,.2 4,.26 -4,.32 4,.38 0|u .4 0,.5 6,.62 0,4.97 0,5.06 7,5.18 0"
            + "|R 0 -6 7 0,.3 -6 8 0,.5 -9 10 0,1.2 -7 9 0,4.6 -9 9 0,5.04 -9 11 0,5.8 -6 7 0|L 0 7 -6 0,.3 7 -7 0,.5 8 -10 0,1.2 7 -9 0,4.6 10 -9 0,5.04 9 -11 0,5.8 7 -6 0"
            + "|g 0 0,.3 1,.45 1,.55 .2,4.3 .3,4.8 1,5 0|e .4 0,.43 1,.6 1,.72 0,4.97 0,5 1,5.14 1,5.24 0|E .4 0,.43 1,.6 1,.72 0,4.97 0,5 1,5.14 1,5.24 0";

        public static Vector3 Hand(int s, float t)
        {
            int o = s > 0 ? 0 : 6; Vector3 p = V(Body.At(o, t, 0f), Body.At(o + 1, t, 0f), Body.At(o + 2, t, 0f)); return m.Base(t) + V(p.x, p.y, p.z + Body.At(12, t, 0f)) * 1.04f;
        }

        // --- Open Heart: where the heart is, how big (px a lobe), how hard it's squeezed
        public static Vector3 HeartAt(float t) { Vector3 b = m.Base(t), a = Vector3.Lerp(V(9f, 0f, 24f), V(2f, 0f, 78f + 2.5f * Mathf.Sin(t * 2.2f)), Out(t, 0.45f, 0.72f)); return b + Vector3.Lerp(a, V(21f, 0f, 20f), S(t, 4.35f, 4.72f)); }
        public static float HeartSize(float t) => Mathf.Lerp(3.5f, 20f, Out(t, 0.45f, 0.78f)) * (1f - 0.42f * S(t, 4.35f, 4.72f)) * (1f - 0.35f * L(t, 4.8f, End)) * (1f + 0.13f * Beat(t));
        public static Vector3 HeartMid(float t) => HeartAt(t) + V(0f, 0f, 1.25f * HeartSize(t));

        // --- What happens when
        static void Shake(float t, float shake, float stop = 0f) => m.Hits.Add(new LightMock.Hit { T = t, At = V(-9000f, 0f), Size = 0.01f, Stop = stop, Shake = shake });
        static void Fx(Action<ArenaApp, bool> f) { var w = m.Fx; m.Fx = (a, g) => { w(a, g); f(a, g); }; }
        static void Floor(Action<ArenaApp> f) { var w = m.Floor; m.Floor = a => { w(a); f(a); }; }
        static void Hit(int k, float t, float size) { Struck[k].Add(t); var p = At(k, t) + V(0f, 0f, 24f); float g = Mathf.Atan2(p.y, p.x); Fx((a, glow) => a.LsHit(p, g, size, t, k, glow)); }
        static Vector3[] Around(Vector3 c, float r, int n, float turn) => Enumerable.Range(0, n).Select(i => c + V(Mathf.Cos(turn + i * MathX.Tau / n) * r, Mathf.Sin(turn + i * MathX.Tau / n) * r)).ToArray();

        public static LightMock Of(string id)
        {
            Root = id == "bloodroot"; if (!Root && id != "openheart") throw new Exception("no such mockup: " + id);
            m = new LightMock { Len = Len, Glow = t => 0f }; foreach (var s in Struck) s.Clear(); m.Body = Root ? RootBody : HeartBody; Body = new ArenaApp.KtClip(m.Body);
            m.Base = t => V(30f * S(t, 1.5f, 4.15f), -16f * S(t, 1.5f, 4.15f));
            Vector3 o = V(0f, 0f), e = m.Base(End);
            if (Root)
            {
                Shake(0.42f, 11f, 0.09f); Floor(a => a.LsPool(V(20f, 0f), 62f, 0.42f, 0.9f)); Fx((a, g) => { a.LsRing(V(20f, 0f), 120f, 0.42f, g); a.LsCrack(V(21f, 0f, 8f), 1.4f, 0.42f, g); });
                Floor(a => a.VtMVeins());
                for (int k = 0; k < Foes.Length; k++)
                {
                    int j = k; float c = Caught(k), f = Freed(k); Vector3 p = At(k, c), q = At(k, f); p.z = q.z = 0f; Hit(k, c + 0.03f, 1.05f); Shake(c + 0.02f, 4f, 0.012f); Fx((a, g) => a.LsRing(p, 52f, c, g));
                    Hit(k, f, 1.5f); var at = Around(q, Wide(k) + 15f, 6, k); Floor(a => a.LsPool(q, Heavy(j) ? 62f : 48f, f, 0.9f)); Fx((a, g) => { a.LsRing(q, 78f, f, g); a.LsThorns(at, q, Heavy(j) ? 52f : 42f, f + 0.01f, 0.6f, 0.008f, true, g); });
                }
                Shake(End, 17f, 0.14f); Fx((a, g) => { a.LsRing(e + V(22f, 0f), 190f, End, g); a.LsCrack(e + V(22f, 0f, 8f), 1.8f, End, g); }); Floor(a => a.LsPool(e + V(22f, 0f), 70f, End, 0.8f));
            }
            else
            {
                Shake(0.44f, 9f, 0.08f); Fx((a, g) => { a.LsCrack(V(10f, 0f, 32f), 1.5f, 0.44f, g); a.LsHit(V(10f, 0f, 32f), 0f, 1.7f, 0.44f, 3, g); a.LsHit(V(10f, 0f, 34f), 1.2f, 1.3f, 0.46f, 9, g); a.LsHit(V(10f, 0f, 34f), -1.2f, 1.3f, 0.46f, 21, g); }); Floor(a => a.LsPool(V(12f, 0f), 46f, 0.5f, 1.6f));
                Shake(0.72f, 7f, 0.05f); Fx((a, g) => a.LsCrack(HeartMid(0.72f), 2f, 0.72f, g));
                for (int k = 0; k < Foes.Length; k++)
                {
                    int j = k; float c = Caught(k), f = Freed(k); Vector3 q = At(k, f); q.z = 0f; Hit(k, c, 1.15f); Shake(c, 3f, 0.008f); Hit(k, f, 1.7f); var at = Around(q, Wide(k) + 7f, 7, k); Floor(a => a.LsPool(q, Heavy(j) ? 66f : 52f, f, 0.9f));
                    Fx((a, g) => { a.LsRing(q, 74f, f, g); a.LsCrack(q + V(0f, 0f, 24f), 1.5f, f, g); a.LsThorns(at, q, Heavy(j) ? 54f : 44f, f + 0.005f, 0.5f, 0.004f, true, g); });
                }
                Shake(End, 18f, 0.15f); var h = HeartMid(End - 0.01f); Fx((a, g) => { a.LsCrack(h, 3f, End, g); a.LsRing(V(h.x, h.y), 210f, End, g); for (int i = 0; i < 6; i++) a.LsHit(h, i * 1.05f, 1.9f, End + 0.004f * i, 40 + i, g); }); Floor(a => a.LsPool(V(h.x, h.y), 92f, End, 0.9f));
                foreach (float b in Beats) { float x = b; var c = m.Base(b); Fx((a, g) => a.VtMThud(x, g)); }
            }
            foreach (float b in Beats) Shake(b, 2.5f);
            Fx((a, g) => a.VtMLights(g)); m.Hits.Sort((a, b) => a.T.CompareTo(b.T)); m.Done(); return m;
        }
    }

    public partial class ArenaApp
    {
        static readonly Rgba VtMVein = new Rgba(0.46f, 0.02f, 0.065f), VtMDark = new Rgba(0.22f, 0.01f, 0.035f), VtMEdge = new Rgba(0.8f, 0.07f, 0.13f), VtMRock = new Rgba(0.34f, 0.37f, 0.43f);
        /// HmTick, as its pose is made: the mockup's.
        void VtMPose(Player p, HmBody b, float[] v)
        {
            if (LkNow == null || TitheMocks.Body == null) return; for (int k = 0; k < KtN; k++) v[k] = TitheMocks.Body.At(k, LkT, 0f); v[KtHand + 2] += 0.5f * Mathf.Sin(LkReal * 2.6f); v[KtLeft + 2] += 0.5f * Mathf.Sin(LkReal * 2.6f + 0.6f);
            float pull = LkT > 1.3f && LkT < TitheMocks.End ? 0.6f : LkT > 0.12f && LkT < 0.42f ? 1f : 0f; v[KtHand + 1] += pull * 0.7f * Mathf.Sin(LkReal * 47f); v[KtLeft + 1] += pull * 0.7f * Mathf.Sin(LkReal * 53f); v[KtLean] += pull * Mathf.Sin(LkReal * 39f); b.Feet = LkT > 1.5f && LkT < 4.15f ? 0f : 1f;
        }

        // --- Solids (a thing's own frame has its y the other way round: VtMIn)
        static Vector3 VtMIn(Vector3 p) => new Vector3(p.x, -p.y, p.z);
        void VtMTube(Func<float, Vector3> way, Func<float, float> rad, Rgba col, int rings, int sides) => HqTube(u => VtMIn(way(u)), rad, col, rings, sides);
        /// Everything of it that's solid, among the figures.
        void VtMSolids()
        {
            if (LkNow == null || TitheMocks.Body == null) return; float t = LkT;
            if (TitheMocks.Root) { for (int k = 0; k < TitheMocks.Foes.Length; k++) { VtMCoils(k, t, false); VtMCoils(k, t, true); } VtMReins(t); } else VtMHeart(t);
        }
        static float VtMBulge(float u, float t, float how) { float p = TitheMocks.Pulse(t), d = (u - p) / 0.13f; return p > 1.1f ? 1f : 1f + how * Mathf.Exp(-d * d); }

        /// Bloodroot: what comes up round one of them, the half of it behind them or the half in front: torn-up floor, four roots wound round them.
        void VtMCoils(int k, float t, bool front)
        {
            float c = TitheMocks.Caught(k) - 0.07f, f = TitheMocks.Freed(k); if (t < c || t > f + 1.1f) return; Vector3 at = TitheMocks.At(k, t); float lift = at.z, wide = TitheMocks.Wide(k), big = TitheMocks.Heavy(k) ? 1.5f : 1f; at.z = 0f;
            float grown = TitheMocks.Out(t, c, c + 0.3f) * (1f - TitheMocks.L(t, f + 0.02f, f + 0.2f)), up = TitheMocks.Out(t, c, c + 0.16f) * (1f - TitheMocks.S(t, f + 0.75f, f + 1.05f)), beat = TitheMocks.Beat(t); Vector3 o = at + new Vector3(0f, front ? wide * 0.8f : -wide * 0.8f, 0f);
            HqThing(100 + k * 2 + (front ? 1 : 0), o, 0f, 1f, 70f, () =>
            {
                for (int i = 0; i < 9; i++)
                {
                    float g = i * MathX.Tau / 9f + k, r = (wide + 11f + 4f * EfNoise(k * 31 + i)) * (0.7f + 0.3f * up); if (Mathf.Sin(g) > 0f != front) continue; Vector3 d = new Vector3(Mathf.Cos(g), -Mathf.Sin(g), 0f), tip = (d * 0.75f + Vector3.forward * (0.95f + 0.3f * EfNoise(i * 7 + k))).normalized, w = Vector3.Cross(Vector3.forward, d), nn = Vector3.Cross(w, tip).normalized;
                    float h = (8f + 4f * EfNoise(i * 13 + k)) * big; MsBox(VtMIn(at - o) + d * r + tip * (h * (up * 1.7f - 1f)), tip, w, nn, new Vector3(h, 5.2f * big, 1.9f), 0.5f, VtMRock.Mix(new Rgba(0f, 0f, 0f), 0.12f + 0.12f * EfNoise(i + k)));
                }
                msGloss = 0.9f; if (grown < 0.03f) return;
                for (int i = 0; i < 3; i++)
                {
                    float a0 = i * MathX.Tau / 3f + k * 0.8f, turns = (1.3f + 0.2f * EfNoise(k * 5 + i)) * (i % 2 == 0 ? 1f : -1f), top = lift + (8f + 9f * i) * (TitheMocks.Heavy(k) ? 1.35f : 1f), thick = (i == 0 ? 3.1f : 2.3f) * big * (1f + 0.16f * beat), sq = 1f - 0.1f * beat; int j = i;
                    Func<float, Vector3> way = u =>
                    {
                        float q = u * grown, rise = TitheMocks.S(q, 0f, 0.62f), g = a0 + turns * MathX.Tau * TitheMocks.S(q, 0.12f, 1f) + 0.1f * Mathf.Sin(t * 3f + j + q * 5f), r = Mathf.Lerp(wide + 7f + 5f * Mathf.Sin(MathX.Pi * Mathf.Clamp01(q / 0.5f)), wide * 0.72f * sq, TitheMocks.S(q, 0.2f, 0.6f));
                        return at - o + new Vector3(Mathf.Cos(g) * r, Mathf.Sin(g) * r, top * rise + 3f * Mathf.Sin(q * 9f + j));
                    };
                    VtMHalves(way, u => thick * Mathf.Lerp(1f, 0.3f, u * u) * VtMBulge(u, t, 0.45f), i % 2 == 0 ? VtMVein : VtMVein.Mix(VtMDark, 0.35f), at.y - o.y, front);
                }
            }, 1f, 0f, VtMEdge);
        }
        /// The parts of a tube on one side of `y` (in front of what it winds round, or behind), each piece closed by itself.
        void VtMHalves(Func<float, Vector3> way, Func<float, float> rad, Rgba col, float y, bool front)
        {
            const int n = 40; int from = -1; for (int i = 0; i <= n + 1; i++)
            {
                bool on = i <= n && way(i / (float)n).y > y == front; if (on && from < 0) from = i; if (on || from < 0) continue;
                float a = Mathf.Max(0, from - 1) / (float)n, b = Mathf.Min(n, i) / (float)n; if (b > a) VtMTube(u => way(Mathf.Lerp(a, b, u)), u => rad(Mathf.Lerp(a, b, u)), col, Mathf.Max(4, i - from + 2), 8); from = -1;
            }
        }
        /// Bloodroot: the veins out of his own hands, into the floor at his feet.
        void VtMReins(float t)
        {
            float on = TitheMocks.S(t, 0.42f, 0.6f) * (1f - TitheMocks.L(t, TitheMocks.End + 0.3f, TitheMocks.End + 0.5f)); if (on < 0.03f) return; Vector3 b = LkNow.Base(t), o = b + new Vector3(16f, 3f, 0f);
            HqThing(90, o, 0f, 1f, 60f, () =>
            {
                msGloss = 0.9f; for (int s = -1; s <= 1; s += 2) for (int i = 0; i < 3; i++)
                {
                    Vector3 h = TitheMocks.Hand(s, t), f = b + new Vector3(18f + 13f * i, s * (25f + 8f * i - 6f * i * i), 0f), side = new Vector3(0.5f, s, 0f).normalized; int j = i;
                    VtMTube(u => Vector3.Lerp(h, f, u * on) - o + side * ((7f + 4f * j) * Mathf.Sin(MathX.Pi * u * on)) + new Vector3(Mathf.Sin(t * 3f + j * 2f + u * 5f), Mathf.Cos(t * 2.3f + j + u * 4f), 0f) * (2f * Mathf.Sin(MathX.Pi * u)), u => (i == 0 ? 2.3f : 1.6f) * Mathf.Lerp(0.8f, 1.5f, u) * VtMBulge(u * 0.3f, t, 0.6f), i == 1 ? VtMVein.Mix(VtMDark, 0.35f) : VtMVein, 12, 7);
                }
            }, 1f, 0f, VtMEdge);
        }

        /// Open Heart: the heart out of his chest, and an artery with a barb on it into each of them.
        void VtMHeart(float t)
        {
            if (t < 0.45f) return; float beat = TitheMocks.Beat(t); Vector3 hm = TitheMocks.HeartMid(t); float size = TitheMocks.HeartSize(t);
            if (t < TitheMocks.End) { Vector3 h = TitheMocks.HeartAt(t); MsHeartForm(77, LkHome + LightMocks.XY(h), size, h.z, VtMVein.Mix(LsWet, 0.55f), Mathf.Max(beat * 0.9f, TitheMocks.L(t, 4.78f, TitheMocks.End)), t, 1f); }
            if (t < TitheMocks.End && t < 9f) HqThing(91, LkNow.Base(t) + new Vector3(4f, 1f, 0f), 0f, 1f, 90f, () =>  // (the cords it still hangs on, out of his chest)
            {
                msGloss = 0.9f; Vector3 o = LkNow.Base(t) + new Vector3(4f, 1f, 0f), chest = LkNow.Base(t) + new Vector3(7f, 0f, 31f); for (int i = 0; i < 3; i++) { int j = i; float g = i * 2.1f; VtMTube(u => Vector3.Lerp(chest, hm - new Vector3(0f, 0f, size * 0.7f), u) - o + new Vector3(Mathf.Cos(g + u * 5f + t), Mathf.Sin(g + u * 5f + t), 0f) * (5f * Mathf.Sin(MathX.Pi * u)), u => Mathf.Lerp(1.3f, 2.2f, u), VtMVein, 11, 7); }
            }, 1f, 0f, VtMEdge);
            for (int k = 0; k < TitheMocks.Foes.Length; k++)
            {
                float c = TitheMocks.Caught(k), f = TitheMocks.Freed(k), grown = TitheMocks.L(t, 0.72f, c), gone = TitheMocks.L(t, f, f + 0.22f); if (grown <= 0f || gone >= 1f) continue; int j = k;
                Vector3 foe = TitheMocks.At(k, Mathf.Min(t, f)) + new Vector3(0f, 0f, TitheMocks.Heavy(k) ? 25f : 15f), from = t < TitheMocks.End ? hm : TitheMocks.HeartMid(TitheMocks.End - 0.01f), flat = foe - from; flat.z = 0f; from += flat.normalized * (size * 0.85f) + new Vector3(0f, 0f, size * 0.35f * EfNoise(k * 9)); Vector3 dir = flat.normalized, side = new Vector3(-dir.y, dir.x, 0f), end = Vector3.Lerp(from, foe + (dir * 13f + new Vector3(0f, 0f, -4f)) * (t > c ? 1f : 0f), grown), o = (from + foe) * 0.5f; o.z = 0f;
                float taut = TitheMocks.S(t, c, c + 0.5f) * (1f - 0.75f * beat) * (1f - TitheMocks.S(t, 4.4f, 4.75f)), big = TitheMocks.Heavy(k) ? 1.45f : 1f, swell = TitheMocks.L(t, TitheMocks.End - 0.02f, f); 
                Func<float, Vector3> way = u => { Vector3 p = Vector3.Lerp(from, end, u); float s = Mathf.Sin(MathX.Pi * u); return p + side * (s * taut * (12f * (j % 2 == 0 ? 1f : -1f) + 5f * Mathf.Sin(t * 2.1f + j))) + new Vector3(0f, 0f, s * (-13f * taut + (1f - TitheMocks.S(t, c, c + 0.3f)) * 9f)); };
                HqThing(120 + k, o, 0f, 1f, 110f, () =>
                {
                    msGloss = 0.9f; float a = gone;  // (once it has burst what is left runs out to them and is gone)
                    VtMTube(u => way(Mathf.Lerp(a, 1f, u)) - o, u => { float q = Mathf.Lerp(a, 1f, u), b0 = (q - swell * 1.15f) / 0.12f; return big * (Mathf.Lerp(3.3f, 2.3f, q) * (1f - 0.6f * a)) * VtMBulge(q, t, 0.95f) * (1f + (swell > 0f ? 2f * Mathf.Exp(-b0 * b0) : 0f)); }, VtMVein, 22, 9);
                    VtMTube(u => way(Mathf.Lerp(a, 1f, u)) - o + (side * Mathf.Cos(u * 16f + t) + Vector3.forward * Mathf.Sin(u * 16f + t)) * (big * Mathf.Lerp(3.5f, 2.5f, u)), u => 0.9f * big * (1f - a), VtMDark.Mix(VtMVein, 0.3f), 30, 6);
                    if (a > 0f) return; Vector3 tip = VtMIn(way(1f) - o), ax = VtMIn(way(1f) - way(0.96f)).normalized, sd = VtMIn(side); MsLimb(tip, tip + ax * (13f * big), 3.6f * big, 0.2f, LsWet.Mix(LsPink, 0.25f), 8); for (int i = 0; i < 4; i++) { float g = i * MathX.Tau / 4f + 0.6f; Vector3 w = sd * Mathf.Cos(g) + Vector3.Cross(ax, sd) * Mathf.Sin(g); MsLimb(tip + ax * 3f, tip + (w * 10f - ax * 6f) * big, 2f * big, 0.2f, LsWet, 6); }
                }, 1f, swell > 0f && swell < 1f ? 0.25f : 0f, VtMEdge);
            }
        }

        // --- Light
        /// A beat of the heart felt through the air.
        public void VtMThud(float at, bool glow)
        {
            float a = LkAge(at), u = a / 0.5f; if (a < 0f || u >= 1f) return; Vector3 h = LkAt(TitheMocks.HeartMid(at)); V2 c = Lk2(h); EfBegin(c, 6f); EfWave(c, 30f + 190f * KnUp(u), (glow ? 22f : 9f) * (1f - u) + 1f, (glow ? LsGlow : LsPink).WithAlpha((glow ? 0.25f : 0.5f) * (1f - u)), 56); EfEnd();
        }
        /// What glows: the pulse running along each of them, the heart, his hands.
        public void VtMLights(bool glow)
        {
            float t = LkT, beat = TitheMocks.Beat(t), p = TitheMocks.Pulse(t); if (!glow) { VtMDrips(t); return; }
            if (!TitheMocks.Root && t > 0.45f && t < TitheMocks.End)
            {
                Vector3 h = LkAt(TitheMocks.HeartMid(t)); float s = TitheMocks.HeartSize(t), hot = TitheMocks.L(t, 4.72f, TitheMocks.End); EfBegin(Lk2(h), h.z); EfPuff(Lk2(h), h.z, s * (2.5f + 1.4f * beat + 2f * hot), LsGlow.WithAlpha(0.28f + 0.35f * beat + 0.4f * hot)); EfEnd();
                if (p <= 1f) for (int k = 0; k < TitheMocks.Foes.Length; k++) { Vector3 a = TitheMocks.HeartMid(t), b = TitheMocks.At(k, t) + new Vector3(0f, 0f, 24f), q = LkAt(Vector3.Lerp(a, b, p)); EfBegin(Lk2(q), q.z); EfPuff(Lk2(q), q.z, 15f, LsGlow.Mix(LsHot, 0.35f).WithAlpha(0.65f)); EfEnd(); }
            }
            for (int k = 0; k < TitheMocks.Foes.Length; k++)
            {
                if (t < TitheMocks.Caught(k) || t > TitheMocks.Freed(k)) continue; float hit = p > 0.85f && p < 2f ? Mathf.Exp(-(p - 0.85f) * 2.6f) : 0f; Vector3 q = LkAt(TitheMocks.At(k, t) + new Vector3(0f, 0f, 22f)); EfBegin(Lk2(q), q.z); EfPuff(Lk2(q), q.z, TitheMocks.Wide(k) * 2.1f, LsGlow.WithAlpha(0.14f + 0.4f * hit)); EfEnd();
            }
        }
        /// Blood running off whoever is held.
        void VtMDrips(float t)
        {
            for (int k = 0; k < TitheMocks.Foes.Length; k++) for (int i = 0; i < 5; i++)
            {
                if (t < TitheMocks.Caught(k) + 0.3f || t > TitheMocks.Freed(k)) continue; float a = Mathf.Repeat(t * 1.5f + i * 0.2f + k * 0.13f, 1f) * 0.42f, g = i * 1.27f + k; Vector3 f = TitheMocks.At(k, t), w = LkAt(f + new Vector3(Mathf.Cos(g) * TitheMocks.Wide(k) * 0.8f, Mathf.Sin(g) * TitheMocks.Wide(k) * 0.8f, 16f)); EfBegin(Lk2(w), w.z); LsDrop(w, Vector3.zero, a, 2.4f, 1f); EfEnd();
            }
        }
        /// Bloodroot, under everyone: the veins that run through the floor from him to each of them, forking, a pulse of light down them on every beat.
        public void VtMVeins()
        {
            float t = LkT, p = TitheMocks.Pulse(t), dry = 1f - TitheMocks.L(t, TitheMocks.End + 0.55f, TitheMocks.End + 1.1f); if (t < 0.42f || dry <= 0f) return; V2 from = Lk2(LkAt(LkNow.Base(t) + new Vector3(20f, 0f, 0f)));
            for (int pass = 0; pass < 3; pass++) for (int k = 0; k < TitheMocks.Foes.Length; k++)
            {
                float c = TitheMocks.Caught(k), grown = TitheMocks.L(t, 0.42f, c - 0.04f); Vector3 f = TitheMocks.At(k, t); f.z = 0f; V2 to = Lk2(LkAt(f)), d = to - from, n = d.Orthogonal().Normalized(), was = from; const int N = 16; float w0 = TitheMocks.Heavy(k) ? 1.4f : 1f;
                for (int i = 1; i <= N && i <= grown * N + 0.01f; i++)
                {
                    float u = i / (float)N, env = Mathf.Sin(MathX.Pi * u); V2 q = from + d * u + n * (env * (16f * EfNoise(k * 17 + 3) + 9f * EfNoise(k * 41 + i))); float w = Mathf.Lerp(9f, 5.5f, u) * w0 * VtMBulge(u, t, 0.5f), lit = Mathf.Max(p > 1.15f ? 0f : Mathf.Exp(-(u - p) * (u - p) / 0.018f), t < c ? Mathf.Exp(-(grown - u) * 9f) : 0f);
                    VtMLine(was, q, w, pass, lit, dry);
                    if (i % 3 == 1 && u < 0.95f) { V2 e = q; float g = d.Angle + (i % 2 == 0 ? 0.75f : -0.75f) + 0.4f * EfNoise(i * 7 + k); for (int s = 1; s <= 4; s++) { V2 x = e + V2.FromAngle(g) * (8f * w0); g += 0.55f * EfNoise(i * 11 + s * 5 + k); VtMLine(e, x, w * (0.62f - 0.13f * s), pass, lit, dry); e = x; } }
                    was = q;
                }
            }
        }
        void VtMLine(V2 a, V2 b, float w, int pass, float lit, float al)
        {
            if (pass == 0) { Line(a, b, w + 5f, new Rgba(0.05f, 0.005f, 0.015f).WithAlpha(0.8f * al)); return; } if (pass == 1) { Line(a, b, w, new Rgba(0.5f, 0.025f, 0.08f).Mix(LsWet, lit).WithAlpha(al)); return; } Line(a, b, w * (0.28f + 0.3f * lit), new Rgba(0.85f, 0.14f, 0.2f).Mix(LsHot, lit).WithAlpha((0.55f + 0.45f * lit) * al));
        }
    }
}
