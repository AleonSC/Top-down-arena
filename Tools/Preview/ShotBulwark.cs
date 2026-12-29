using System; using System.Collections.Generic; using System.IO; using System.Linq; using System.Reflection; using Arena; using UnityEngine;
// BULWARKCLIP=<id>[,<every>[,<from>,<to>]] (GPU=1 VIEW=3d; bulwark.sh runs it): a move of the Bulwark Barrier's rework acted out by the real figure, shield and enemies in the
// real arena (BulwarkMock below). A mockup: nothing is played by the game's rules, no damage is dealt; Docs/BulwarkRework.md says what each is.
static partial class Shot {
  static bool BulwarkClip(string name, Action frame) {
    var env = Environment.GetEnvironmentVariable("BULWARKCLIP"); if (env == null) return false;
    Func<string, string, string> var_ = (k, no) => Environment.GetEnvironmentVariable(k) ?? no;
    var q = env.Split(','); int every = q.Length > 1 ? int.Parse(q[1]) : 1; const BindingFlags inst = BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance;
    var g = host.Game; g.Bot = false; g.Enemies.Clear(); g.Bullets.Clear(); g.Zones.Clear(); g.Orbs.Clear(); g.Coins.Clear(); g.Loots.Clear(); g.Patches.Clear(); g.Props.Clear(); g.Minions.Clear(); g.Effects.Clear();
    g.RoomsUp = false; g.Layout = LayoutId.Open; g.LayoutAge = 5f; typeof(Game).GetField("rng", inst).SetValue(g, new System.Random(4));
    var m = BulwarkMocks.Of(q[0]); V2 home = new V2(640f, 450f); foreach (var o in g.Players.Values.Where(p => p != me)) o.Pos = o.Disp = new V2(150f, 820f);
    me.Kit = Kit.Knight; me.Role = Role.Tank; foreach (var pl in g.Players.Values) pl.Stats = new Stats(); me.Def = Defs.Get(Role.Tank); me.Weapon = Defs.WeaponOf(WeaponId.BulwarkBarrier); me.MaxHp = me.Hp = 500f; me.Pos = me.Disp = home; me.Aim = 0f;
    foreach (var sl in me.Slots) sl.Id = AbilityId.None;
    var foes = new List<Enemy>(); Func<EnemyType, V2, Enemy> put = (type, at) => { var e = (Enemy)typeof(Game).GetMethod("SpawnEnemyAt", inst).Invoke(g, new object[] { type, at, 0f, 0, false }); e.SpawnT = 0f; e.Spawning = false; e.Pos = e.Disp = at; e.Speed = 0f; e.Hp = e.MaxHp = 1e6f; return e; };
    foreach (var f in m.Foes) foes.Add(put(f.Type, home + BulwarkMocks.XY(f.At(0f)))); var far = put(EnemyType.Brute, new V2(1500f, 80f));
    float zoom = float.Parse(var_("BWZOOM", m.Zoom.ToString(System.Globalization.CultureInfo.InvariantCulture)), System.Globalization.CultureInfo.InvariantCulture); int len = q.Length > 3 ? int.Parse(q[3]) : Mathf.RoundToInt(m.RealLen * 60f), from = q.Length > 2 ? int.Parse(q[2]) : 0, n = 0;
    var steps = new List<string>(); var set = new Action<string, object>((k, v) => typeof(ArenaApp).GetField(k, f2).SetValue(app, v)); Input.mousePosition = new Vector3(1275f, 5f, 0f);
    ArenaApp.MeleeFlowOff = true; ArenaApp.BwkHome = home; ArenaApp.BwkNow = m;
    for (int i = -30; i < len; i++) {
      float real = Mathf.Max(0f, i / 60f), t = m.Script(real); ArenaApp.BwkT = t; ArenaApp.BwkReal = real;
      g.State = MatchState.Fighting; me.InvulnT = 0f; me.Hp = me.MaxHp; me.Flash = 0f; me.FireCd = 1f; g.Orbs.Clear(); g.Coins.Clear(); g.Loots.Clear(); g.Bullets.Clear(); g.Effects.Clear();
      foreach (var id in g.Enemies.Keys.ToList()) if (!foes.Contains(g.Enemies[id]) && g.Enemies[id] != far) g.Enemies.Remove(id);
      HostInput = () => new PlayerInput { AimAt = me.Pos + new V2(220f, 0f) }; me.Pos = me.Disp = home + BulwarkMocks.XY(m.Base(t));
      me.InvulnT = 9f; foreach (var e in foes) if ((e.Pos - me.Pos).Length < 90f) e.Pos = e.Disp = new V2(1500f, 820f);  // (out of its way while the game plays its frame: no blow, no dodge)
      Step(host); me.InvulnT = 0f; me.Flash = 0f; me.Pos = me.Disp = home + BulwarkMocks.XY(m.Base(t)); me.Aim = 0f; far.Pos = far.Disp = new V2(1500f, 80f); far.FireT = 99f;
      for (int k = 0; k < foes.Count; k++) {
        var e = foes[k]; var at = m.Foes[k].At(t); e.Pos = e.Disp = home + BulwarkMocks.XY(at); e.Hp = e.MaxHp; e.FireT = 99f; e.FrozenT = e.FrostChillT = e.IceT = e.SlowT = 0f; e.StunT = t >= m.Foes[k].Stun ? 0.2f : 0f;
        e.AirFrom = 0f; e.AirMax = 0.96f; e.AirT = at.z <= 0.3f ? 0f : 0.96f * (1f - Mathf.Asin(Mathf.Clamp(at.z / 60.8f, 0f, 1f)) / MathX.Pi); e.Flash = 0f;
        foreach (var v in m.Hits) if (t >= v.T && real - m.Real(v.T) < 0.09f && (BulwarkMocks.XY(v.At) - BulwarkMocks.XY(at)).Length < v.Reach + e.Radius) e.Flash = 0.1f;
      }
      Time.time += 1f / 60f; Time.unscaledTime += 1f / 60f; Time.deltaTime = Time.unscaledDeltaTime = 1f / 60f; Time.frameCount++;
      V2 shake = V2.Zero; foreach (var v in m.Hits) { float a = real - m.Real(v.T); if (a >= 0f && a < 0.22f) shake += V2.FromAngle(a * 95f + v.T * 7f) * (v.Shake * (1f - a / 0.22f)); }
      var lean = (V2)typeof(ArenaApp).GetField("tdLean", f2).GetValue(app); set("camZoom", zoom); set("camFocus", home + m.Look - new V2(lean.X, -lean.Y) + shake); set("trauma", 0f);
      if (i >= from && (i - from) % every == 0) { GpuRecord(name + "-" + n++.ToString("0000"), true, frame); steps.Add(var_("BWLABEL", "0") == "1" ? t.ToString("0.00") : ""); }
      else { Graphics.Card = (a, x, y, z) => { }; frame(); Graphics.Card = null; }
      GL.Tris.Clear(); GUI.Log.Clear();
    }
    File.WriteAllLines(name + ".steps", steps); Console.Error.WriteLine("{0} frames", n); Environment.Exit(0); return true;
  }
}

namespace Arena
{
    /// A move of the mockup. Its body in KatanaMoves.cs's pose language: h the shield's middle (the right hand, once it's let go), b the way its face looks (round, up), E its turn
    /// about its face, g the left hand on it too (0-1), l where that hand is otherwise. Everything else in px on the floor from where it began: x ahead, y to its right, z up.
    public sealed class BulwarkMock
    {
        internal ArenaApp.KtClip Body;
        public float Len, Zoom = 3.2f;
        public V2 Look = new V2(70f, 0f);
        public Func<float, Vector3> Base = t => Vector3.zero;
        public Func<float, Pose?> Loose = t => null;                     // the shield out of its hands: where it is and how it lies
        public Func<float, float> Lit = t => 0f;                         // how much of a stroke it leaves
        public Func<float, float> Guard = t => 1f, Brace = t => 0f, Ram = t => 0f;  // the guard's light, how far it's braced, how full of Ram (0-1)
        public Func<float, float> Rush, Runs, Wall;                      // a bow wave ahead of it; its feet running; the light round a planted one
        public float Reach = 0f;
        public List<Foe> Foes = new List<Foe>(); public List<Hit> Hits = new List<Hit>(); public List<Ball> Balls = new List<Ball>();
        public struct Pose { public Vector3 At; public float Round, Up, Turn; }
        public sealed class Foe { public EnemyType Type = EnemyType.Grunt; internal ArenaApp.KtClip Way; public Func<float, Vector3> Fn; public float Stun = 99f; public Vector3 At(float t) => Fn != null ? Fn(t) : new Vector3(Way.At(0, t, 0f), Way.At(1, t, 0f), Way.At(2, t, 0f)); }
        public sealed class Hit { public float T, Reach = 30f, Size = 1f, Dir, Stop = 0.04f, Shake = 3f; public Vector3 At; public char Kind = 'h'; }  // h a blow, s the floor struck, c a cone of force, l a line of it along the floor, b a shot stopped
        public sealed class Ball { public Func<float, Vector3?> At; public Func<float, bool> Ours = t => false; }  // a shot

        /// The move's own time, `real` s in: it holds a moment on each blow.
        public float Script(float real) { float t = real; foreach (var h in Hits) if (t > h.T) t = Mathf.Max(h.T, t - h.Stop); return t; }
        public float Real(float t) { float r = t; foreach (var h in Hits) if (h.T < t) r += h.Stop; return r; }
        public float RealLen => Real(Len);
    }

    public static class BulwarkMocks
    {
        public static V2 XY(Vector3 v) => new V2(v.x, v.y);  // (it looks along x: its right is down the screen)
        static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
        static float S(float t, float a, float b) { float u = Mathf.Clamp01((t - a) / (b - a)); return u * u * (3f - 2f * u); }
        static float L(float t, float a, float b) => Mathf.Clamp01((t - a) / (b - a));
        static float Out(float t, float a, float b) { float u = 1f - L(t, a, b); return 1f - u * u * u; }
        static float In(float t, float a, float b) { float u = L(t, a, b); return u * u; }
        static float Hop(float t, float a, float b) => Mathf.Sin(MathX.Pi * L(t, a, b));
        static Vector3 Mix(Vector3 a, Vector3 b, float u) => a + (b - a) * u;
        static bool On(float t, float a, float b) => t >= a && t < b;
        static BulwarkMock.Foe F(string way, float stun = 99f, EnemyType type = EnemyType.Grunt) => new BulwarkMock.Foe { Way = new ArenaApp.KtClip("h " + way), Stun = stun, Type = type };
        static BulwarkMock.Foe F(Func<float, Vector3> way, float stun = 99f, EnemyType type = EnemyType.Grunt) => new BulwarkMock.Foe { Fn = way, Stun = stun, Type = type };
        static BulwarkMock.Hit H(float t, float x, float y, float size = 1f, float dir = 0f, float reach = 30f, float stop = 0.04f, float shake = 2.5f, float z = 24f, char kind = 'h') => new BulwarkMock.Hit { T = t, At = V(x, y, z), Size = size, Dir = dir, Reach = reach, Stop = stop, Shake = shake, Kind = kind };
        static BulwarkMock.Pose P(Vector3 at, float round, float up, float turn = 0f) => new BulwarkMock.Pose { At = at, Round = round, Up = up, Turn = turn };

        // The guard: the shield up before it, the off hand behind it, knees bent
        const string H0 = "17 3 23", B0 = "0 6", L0 = "8 -13 24", R0 = "-10 8 0", F0 = "9 -7 0";
        // The Brace: a shoulder in it, the back leg out
        const string Hb = "15 0 20", Bb = "0 10", Rb = "-17 9 0", Fb = "11 -8 0";

        /// `n` shots coming at the shield, one each `gap` s from `t0`, each stopped `r` px ahead of the base; the hit marks go with them.
        static void Volley(BulwarkMock m, int n, float t0, float gap, float r, Func<int, float, Vector3?> after = null)
        {
            for (int i = 0; i < n; i++)
            {
                int k = i; float t = t0 + gap * i, a = new[] { 4f, -34f, 26f, -12f, 44f, -50f, 14f, -24f, 36f, -4f }[i % 10] * Mathf.Deg2Rad;
                Vector3 to = V(r * Mathf.Cos(a), r * Mathf.Sin(a), 24f), from = V(330f, to.y * 2.6f, 24f);
                m.Balls.Add(new BulwarkMock.Ball { At = s => s < t ? (s < t - 0.62f ? (Vector3?)null : Mix(from, to, L(s, t - 0.62f, t))) : after?.Invoke(k, s), Ours = s => s >= t });
                m.Hits.Add(H(t, to.x, to.y, 0.55f, a, 0f, 0f, 0.8f, 24f, 'b'));
            }
        }

        public static BulwarkMock Of(string id) { var m = Make(id); m.Hits.Sort((a, b) => a.T.CompareTo(b.T)); return m; }
        static BulwarkMock Make(string id)
        {
            BulwarkMock m;
            switch (id)
            {
                // ---- Fire: Breaker. A punch with the face, scooped up off the floor with the rim, and a leap down on what's in the air ----
                case "breaker":
                    m = new BulwarkMock
                    {
                        Len = 1.75f, Look = new V2(74f, 0f), Zoom = 3.5f,
                        Body = new ArenaApp.KtClip("h 0 " + H0 + ",.12 " + H0 + ",.21 7 9 24,.28 29 2 27,.36 27 2 26,.48 10 9 9,.53 21 5 13,.6 22 2 42,.68 13 3 50,.78 3 1 60,.86 0 0 61,.93 20 0 40,.97 24 0 6,1.32 23 0 6,1.62 " + H0
                            + "|b 0 " + B0 + ",.12 " + B0 + ",.21 26 8,.28 -4 4,.36 -4 4,.48 10 72,.53 0 62,.6 0 14,.68 0 24,.78 0 52,.86 0 62,.93 0 -20,.97 0 -88,1.32 0 -88,1.62 " + B0 + "|g 0 0,.4 0,.48 1,1.36 1,1.5 0|l 0 " + L0
                            + ",.21 17 -13 30,.28 -7 -15 24,.4 0 -15 22,1.62 " + L0
                            + "|c 0 5,.21 9,.28 8,.36 8,.48 14,.6 -1,.68 7,.78 0,.88 -2,.97 15,1.32 13,1.62 5|n 0 10,.21 0,.28 32,.36 28,.48 40,.6 -14,.68 -6,.78 -22,.88 -26,.97 54,1.32 46,1.62 10|w 0 10,.21 42,.28 -34,.36 -30,.48 22,.6 -12,.78 0,1.32 0,1.62 10"
                            + "|u 0 0,.53 0,.6 4,.67 0,.72 0,.84 24,.9 20,.97 0|p 0 0,.72 0,.86 -14,.97 12,1.12 5,1.3 0"
                            + "|R 0 " + R0 + ",.16 " + R0 + ",.22 2 8 5,.28 17 7 0,.4 17 7 0,.46 -2 9 3,.53 -12 10 0,.68 -10 9 0,.72 -12 9 0,.84 -9 8 9,.97 -14 10 0,1.32 -14 10 0,1.62 " + R0
                            + "|L 0 " + F0 + ",.2 " + F0 + ",.28 -12 -8 0,.4 -12 -8 0,.47 4 -8 5,.53 15 -8 0,.72 14 -8 0,.84 5 -8 13,.97 15 -9 0,1.32 15 -9 0,1.62 " + F0),
                        Base = t => V(14f * S(t, 0.2f, 0.29f) + 10f * S(t, 0.44f, 0.54f) + 50f * S(t, 0.72f, 0.97f), 0f, 0f),
                        Lit = t => On(t, 0.23f, 0.3f) ? 0.5f : On(t, 0.5f, 0.64f) || On(t, 0.88f, 0.98f) ? 1f : 0f, Guard = t => 1f - S(t, 0.4f, 0.48f) + S(t, 1.45f, 1.65f),
                    };
                    m.Foes.Add(F("0 66 -26 0,.28 66 -26 0,.36 88 -30 0,.55 88 -30 0,.72 97 -28 52,.86 100 -26 50,.96 100 -24 0,1.02 100 -24 0,1.2 116 -48 16,1.36 124 -58 0", 0.55f));
                    m.Foes.Add(F("0 70 6 0,.28 70 6 0,.36 94 6 0,.55 94 6 0,.72 105 4 60,.86 108 2 56,.96 108 2 0,1.02 108 2 0,1.2 140 6 18,1.38 154 8 0", 0.55f));
                    m.Foes.Add(F("0 62 36 0,.28 62 36 0,.36 84 40 0,.55 84 40 0,.72 94 36 48,.86 98 32 46,.96 98 30 0,1.02 98 30 0,1.2 112 58 16,1.36 118 70 0", 0.55f));
                    m.Foes.Add(F("0 168 -34 0,.97 168 -34 0,1.16 180 -46 30,1.34 186 -52 0", 0.97f)); m.Foes.Add(F("0 160 46 0,.97 160 46 0,1.16 170 62 30,1.34 176 70 0", 0.97f));
                    m.Hits.Add(H(0.28f, 62f, 4f, 1.25f, 0f, 44f, 0.06f, 4f)); m.Hits.Add(H(0.55f, 82f, 4f, 1.2f, 0f, 48f, 0.06f, 4f, 30f)); m.Hits.Add(H(0.97f, 100f, 0f, 84f, 0f, 74f, 0.13f, 12f, 0f, 's'));
                    return m;

                // ---- Fire: Discus. The rim across them, a full turn with it at arm's length, and let go: it goes from one to the next and home ----
                case "discus":
                    {
                        m = new BulwarkMock
                        {
                            Len = 2.05f, Look = new V2(110f, 6f), Zoom = 2.9f, Reach = 34f,
                            Body = new ArenaApp.KtClip("h 0 " + H0 + ",.12 " + H0 + ",.22 -4 21 31,.27 17 14 28,.3 25 -2 27,.36 8 -19 26,.42 6 -19 26,.54 22 12 27,.78 23 12 28,.88 -9 20 30,.95 -10 20 29,1.01 14 16 32,1.05 27 0 33,1.16 22 -8 30,1.4 12 14 34,1.66 20 7 30,1.72 9 8 27,1.9 " + H0
                                + "|b 0 " + B0 + ",.12 " + B0 + ",.22 125 78,.27 40 82,.3 -5 82,.36 -105 80,.42 -110 80,.54 42 82,.78 42 82,.88 130 78,.95 135 78,1.01 50 82,1.05 0 84,1.4 0 84,1.66 0 70,1.75 0 14,1.9 " + B0
                                + "|l 0 " + L0 + ",.22 18 -10 28,.32 -8 -17 25,.42 -4 -18 26,.54 -10 -18 27,.78 -10 -18 27,.88 19 -9 30,.95 20 -8 31,1.05 -12 -16 24,1.4 -6 -16 24,1.6 14 -10 27,1.9 " + L0 + "|g 0 0,1.62 0,1.68 1,1.8 0"
                                + "|y 0 0,.42 0,.5 -60,.68 -290,.8 -360,2 -360|c 0 5,.22 9,.31 10,.42 9,.55 8,.78 10,.9 13,1.05 9,1.2 8,1.5 6,1.72 10,1.9 5|n 0 10,.22 8,.31 28,.42 16,.55 -8,.78 -4,.92 14,1.05 36,1.2 28,1.45 4,1.66 6,1.72 -12,1.9 10"
                                + "|w 0 10,.22 52,.31 -30,.42 -44,.55 10,.78 20,.9 58,.95 60,1.05 -40,1.2 -44,1.45 6,1.9 10|s 0 0,.22 8,.36 -6,.55 -8,.8 0"
                                + "|R 0 " + R0 + ",.18 " + R0 + ",.24 2 10 5,.3 15 9 0,.44 15 9 0,.55 4 13 4,.66 2 12 0,.78 -8 12 0,.92 -13 11 0,.98 0 10 6,1.05 18 7 0,1.3 18 7 0,1.45 -8 9 0,1.68 -8 9 0,1.76 -14 9 0,1.9 " + R0
                                + "|L 0 " + F0 + ",.22 9 -7 0,.3 -12 -8 0,.46 -8 -11 0,.55 -2 -11 0,.66 4 -10 5,.78 12 -9 0,.98 14 -9 0,1.05 -12 -9 0,1.3 -12 -9 0,1.45 9 -8 0,1.9 " + F0),
                            Base = t => V(12f * S(t, 0.2f, 0.31f) + 10f * S(t, 0.46f, 0.72f) + 12f * S(t, 0.96f, 1.06f) - 8f * S(t, 1.67f, 1.76f), 0f, 0f),
                            Lit = t => On(t, 0.23f, 0.36f) || On(t, 0.46f, 0.8f) ? 1f : On(t, 0.97f, 1.66f) ? 0.8f : 0f, Guard = t => 1f - S(t, 0.14f, 0.22f) + S(t, 1.72f, 1.9f),
                        };
                        var way = new[] { V(62f, 0f, 33f), V(166f, -40f, 26f), V(258f, 8f, 26f), V(196f, 74f, 26f), V(112f, 50f, 26f), V(58f, 8f, 30f) }; var when = new[] { 1.05f, 1.16f, 1.27f, 1.38f, 1.48f, 1.67f };
                        m.Loose = t =>
                        {
                            if (!On(t, 1.05f, 1.67f)) return null;
                            int i = 0; while (i < 4 && t >= when[i + 1]) i++;
                            return P(Mix(way[i], way[i + 1], L(t, when[i], when[i + 1])) - m.Base(t) + V(0f, 0f, 9f * Hop(t, when[i], when[i + 1])), (t - 1.05f) * 1650f, 88f);
                        };
                        m.Foes.Add(F("0 84 -34 0,.27 84 -34 0,.34 88 -42 0,.52 88 -42 0,.7 94 -72 0", 99f)); m.Foes.Add(F("0 88 22 0,.27 88 22 0,.34 94 12 0,.62 94 12 0,.78 112 50 0,1.48 112 50 0,1.58 106 58 0", 1.48f));
                        for (int i = 1; i <= 3; i++) { int k = i; Vector3 a = V(way[i].x, way[i].y, 0f), d = (way[i] - way[i - 1]).normalized * 20f; m.Foes.Add(F(t => a + V(d.x, d.y, 0f) * Out(t, when[k], when[k] + 0.16f), when[k])); m.Hits.Add(H(when[i], way[i].x, way[i].y, 1f, Mathf.Atan2(d.y, d.x), 8f, 0.035f, 3f)); }
                        m.Hits.Add(H(1.48f, 112f, 50f, 0.9f, -2.8f, 8f, 0.03f, 2.5f)); m.Hits.Add(H(0.27f, 84f, 20f, 0.8f, -1.6f, 16f, 0.02f)); m.Hits.Add(H(0.31f, 84f, -34f, 0.9f, -1.6f, 16f, 0.04f)); m.Hits.Add(H(0.545f, 88f, -44f, 0.9f, -1.6f, 16f, 0.03f)); m.Hits.Add(H(0.625f, 92f, 14f, 0.8f, 1.6f, 16f, 0.02f));
                        m.Foes.Add(F("0 -64 30 0,.63 -64 30 0,.78 -90 40 0")); m.Hits.Add(H(0.645f, -60f, 30f, 0.8f, 2.6f, 16f, 0.02f));
                        return m;
                    }

                // ---- Fire: Vault. Two stabs with the point, the shield spiked into the floor, over the top of it with both boots, and it comes after ----
                case "vault":
                    m = new BulwarkMock
                    {
                        Len = 1.95f, Look = new V2(92f, 0f), Zoom = 3.3f, Reach = 0f,
                        Body = new ArenaApp.KtClip("h 0 " + H0 + ",.1 " + H0 + ",.18 -6 15 26,.25 30 4 27,.32 28 4 27,.4 -4 15 32,.47 31 2 36,.54 28 3 36,.66 6 4 58,.72 8 2 60,.79 22 1 24,.92 21 1 36,1.0 14 2 40,1.12 -4 18 34,1.24 -10 16 48,1.36 10 14 40,1.5 " + H0
                            + "|b 0 " + B0 + ",.1 " + B0 + ",.18 0 80,.32 0 82,.4 0 96,.54 0 98,.66 0 30,.72 0 24,.79 0 0,1.3 0 0,1.5 " + B0
                            + "|l 0 " + L0 + ",.18 19 -9 30,.25 -9 -15 25,.32 -8 -15 25,.4 18 -8 34,.47 -9 -15 26,.56 0 -12 34,1.0 14 -4 40,1.12 2 -17 34,1.3 10 -15 30,1.5 " + L0 + "|g 0 0,.56 0,.64 1,.92 1,.98 0"
                            + "|c 0 5,.18 9,.25 10,.32 9,.4 8,.47 5,.54 5,.66 -1,.72 -1,.79 14,.86 13,.93 4,1.12 0,1.22 4,1.3 14,1.42 10,1.6 5|n 0 10,.18 0,.25 36,.32 30,.4 -4,.47 26,.54 20,.66 -20,.72 -24,.79 48,.86 44,.95 24,1.05 10,1.12 -6,1.24 8,1.3 26,1.6 10"
                            + "|w 0 10,.18 46,.25 -36,.32 -32,.4 46,.47 -38,.54 -32,.66 0,1.3 0,1.6 10|u 0 0,.6 0,.7 7,.79 0,.88 0,1.0 28,1.1 27,1.18 20,1.29 0|p 0 0,.88 0,.96 24,1.02 0,1.09 -58,1.15 -56,1.29 -4,1.36 0"
                            + "|R 0 " + R0 + ",.14 " + R0 + ",.19 0 8 5,.25 18 6 0,.34 18 6 0,.4 10 7 0,.47 20 6 0,.56 18 6 0,.66 12 7 5,.79 -12 9 0,.88 -14 9 0,.98 0 7 10,1.04 14 6 18,1.09 15 5 1,1.15 15 5 1,1.29 11 9 0,1.4 11 9 0,1.6 " + R0
                            + "|L 0 " + F0 + ",.18 " + F0 + ",.25 -14 -8 0,.54 -14 -8 0,.66 -8 -8 5,.79 13 -9 0,.88 13 -9 0,.98 4 -7 10,1.04 13 -6 18,1.09 13 -5 -3,1.15 13 -5 -3,1.29 -12 -9 0,1.4 -12 -9 0,1.6 " + F0),
                        Base = t => V(12f * S(t, 0.17f, 0.26f) + 12f * S(t, 0.4f, 0.48f) + 8f * S(t, 0.62f, 0.79f) + 58f * L(t, 0.9f, 1.12f) + 10f * S(t, 1.12f, 1.29f), 0f, 0f),
                        Lit = t => On(t, 0.7f, 0.8f) ? 1f : On(t, 1.16f, 1.4f) ? 0.8f : 0f, Guard = t => 1f - S(t, 0.12f, 0.2f) + S(t, 1.4f, 1.6f),
                    };
                    m.Loose = t => !On(t, 0.79f, 1.4f) ? (BulwarkMock.Pose?)null : t < 1.15f ? P(V(32f + 23f, 1f, 17f) - m.Base(t), 0f, -6f)
                        : P(Mix(V(55f, 1f, 17f), V(100f + 17f, 3f, 23f), S(t, 1.15f, 1.4f)) - m.Base(t) + V(0f, 0f, 52f * Hop(t, 1.15f, 1.4f)), 0f, -6f - 354f * S(t, 1.16f, 1.4f) + 6f * L(t, 1.3f, 1.4f));
                    m.Foes.Add(F("0 92 -4 0,.25 92 -4 0,.33 104 -4 0,.47 104 -4 0,.56 118 -4 0,1.1 122 -2 0,1.3 214 -8 32,1.5 262 -12 0", 0.79f));
                    m.Foes.Add(F("0 122 40 0,.8 122 40 0,.95 130 48 10,1.1 130 44 0,1.3 206 66 28,1.5 240 82 0", 0.8f)); m.Foes.Add(F("0 128 -46 0,.8 128 -46 0,.95 136 -52 10,1.1 134 -46 0,1.3 208 -74 28,1.5 244 -90 0", 0.8f));
                    m.Foes.Add(F("0 190 10 0,.86 190 10 0,1.0 198 14 14,1.12 200 14 0,1.24 204 18 0,1.4 246 30 14,1.55 262 34 0", 0.86f));
                    m.Hits.Add(H(0.25f, 80f, -2f, 0.95f, 0f, 16f, 0.04f, 3f)); m.Hits.Add(H(0.47f, 92f, -2f, 1.05f, 0f, 16f, 0.05f, 3.5f, 34f)); m.Hits.Add(H(0.79f, 60f, 0f, 150f, 0f, 0f, 0.09f, 8f, 0f, 'l')); m.Hits.Add(H(0.8f, 122f, 0f, 0.8f, 0f, 50f, 0f, 0f));
                    m.Hits.Add(H(1.1f, 114f, 0f, 1.7f, 0f, 52f, 0.12f, 9f));
                    return m;

                // ---- Alt: Snowplough. Braced, soaking; then a charge that takes everyone along on the shield and throws them off its end ----
                case "plough":
                    m = new BulwarkMock
                    {
                        Len = 2.5f, Look = new V2(192f, 0f), Zoom = 2.35f,
                        Body = new ArenaApp.KtClip("h 0 " + H0 + ",.1 " + H0 + ",.22 " + Hb + ",.8 " + Hb + ",.92 9 0 19,1.0 22 0 20,1.62 22 0 20,1.7 14 0 17,1.78 28 0 34,1.95 26 0 36,2.25 " + H0 + "|b 0 " + B0 + ",.22 " + Bb + ",.92 0 16,1.0 0 8,1.62 0 8,1.7 0 30,1.78 0 22,1.95 0 20,2.25 " + B0
                            + "|g 0 0,.18 1,2.0 1,2.15 0|l 0 " + L0 + "|c 0 5,.22 12,.8 12,.92 15,1.0 10,1.62 10,1.7 14,1.78 5,1.95 6,2.25 5|n 0 10,.22 28,.8 28,.92 36,1.0 46,1.62 44,1.7 34,1.78 8,1.95 10,2.25 10|w 0 10,.22 -10,.92 16,1.0 8,1.62 8,1.78 0,2.25 10|s 0 0"
                            + "|R 0 " + R0 + ",.22 " + Rb + ",.86 " + Rb + ",.98 -20 8 0,1.6 -4 7 0,1.7 -16 9 0,1.95 -16 9 0,2.25 " + R0 + "|L 0 " + F0 + ",.22 " + Fb + ",.86 " + Fb + ",.98 2 -7 0,1.6 -4 -7 0,1.68 14 -8 0,1.95 14 -8 0,2.25 " + F0),
                        Base = t => V(300f * (0.35f * S(t, 0.94f, 1.66f) + 0.65f * L(t, 0.97f, 1.64f)), 0f, 0f), Runs = t => On(t, 0.98f, 1.62f) ? 1f : 0f, Rush = t => S(t, 0.98f, 1.06f) * (1f - S(t, 1.62f, 1.7f)),
                        Guard = t => 1f, Brace = t => S(t, 0.14f, 0.24f) * (1f - S(t, 1.8f, 2.0f)), Ram = t => S(t, 0.3f, 0.86f) * (1f - S(t, 1.72f, 1.8f)),
                    };
                    Volley(m, 6, 0.34f, 0.085f, 40f);
                    {
                        var spots = new[] { V(120f, -18f, 0f), V(150f, 24f, 0f), V(196f, -30f, 0f), V(226f, 6f, 0f), V(262f, 34f, 0f) }; var pile = new[] { V(42f, -15f, 0f), V(43f, 15f, 0f), V(62f, -30f, 0f), V(68f, 0f, 0f), V(62f, 31f, 0f) }; var end = new[] { V(112f, -56f, 0f), V(118f, 52f, 0f), V(88f, -88f, 0f), V(142f, -4f, 0f), V(92f, 90f, 0f) };
                        for (int i = 0; i < 5; i++)
                        {
                            int k = i; float at = 0.98f; while (m.Base(at).x + pile[k].x < spots[k].x && at < 1.6f) at += 0.004f; float hit = at;
                            m.Foes.Add(F(t => t < hit ? spots[k] : t < 1.77f ? V(m.Base(t).x, 0f, 0f) + V(pile[k].x + 1.5f * Mathf.Sin(t * 60f + k), Mathf.Lerp(spots[k].y, pile[k].y, S(t, hit, hit + 0.12f)), 4f + 3f * Mathf.Sin(t * 40f + k * 2f)) : V(300f, 0f, 0f) + Mix(pile[k], end[k], Out(t, 1.77f, 2.15f)) + V(0f, 0f, 44f * Hop(t, 1.77f, 2.1f)), hit));
                            m.Hits.Add(H(hit, spots[k].x - 8f, spots[k].y, 0.9f, 0f, 10f, 0.018f, 3f));
                        }
                    }
                    m.Hits.Add(H(1.77f, 345f, 0f, 96f, 0f, 60f, 0.11f, 10f, 22f, 'c'));
                    return m;

                // ---- Alt: Repulse. What it stops hangs in the light on its face; let go, and all of it goes back ----
                case "repulse":
                    m = new BulwarkMock
                    {
                        Len = 2.25f, Look = new V2(120f, 0f), Zoom = 2.9f,
                        Body = new ArenaApp.KtClip("h 0 " + H0 + ",.1 " + H0 + ",.2 " + Hb + ",1.05 " + Hb + ",1.2 5 2 20,1.27 29 0 27,1.45 27 0 27,1.8 " + H0 + "|b 0 " + B0 + ",.2 " + Bb + ",1.05 " + Bb + ",1.2 0 26,1.27 0 -2,1.45 0 0,1.8 " + B0
                            + "|g 0 0,.18 1,1.5 1,1.7 0|l 0 " + L0 + "|c 0 5,.2 12,1.05 13,1.2 16,1.27 8,1.45 8,1.8 5|n 0 10,.2 28,1.05 30,1.2 10,1.27 40,1.45 34,1.8 10|w 0 10,.2 -10,1.05 -10,1.2 14,1.27 -8,1.8 10"
                            + "|R 0 " + R0 + ",.2 " + Rb + ",1.18 " + Rb + ",1.27 -20 9 0,1.5 -20 9 0,1.8 " + R0 + "|L 0 " + F0 + ",.2 " + Fb + ",1.16 " + Fb + ",1.21 14 -8 5,1.27 21 -8 0,1.5 21 -8 0,1.8 " + F0),
                        Base = t => V(12f * S(t, 1.18f, 1.28f), 0f, 0f), Brace = t => S(t, 0.12f, 0.22f) * (1f - S(t, 1.45f, 1.65f)), Ram = t => S(t, 0.3f, 1.05f) * (1f - S(t, 1.27f, 1.36f)),
                    };
                    Volley(m, 10, 0.3f, 0.078f, 42f, (k, t) =>
                    {
                        float a = new[] { 4f, -34f, 26f, -12f, 44f, -50f, 14f, -24f, 36f, -4f }[k] * Mathf.Deg2Rad, r = t < 1.26f ? 42f - 7f * S(t, 1.06f, 1.2f) + 1.2f * Mathf.Sin(t * 21f + k) : 42f + 640f * (t - 1.26f);
                        if (t >= 1.26f) a *= 0.92f;
                        return r > 380f ? (Vector3?)null : V(r * Mathf.Cos(a) + m.Base(t).x, r * Mathf.Sin(a), 24f);
                    });
                    {
                        var at = new[] { V(150f, -6f, 0f), V(140f, 58f, 0f), V(146f, -72f, 0f), V(222f, 34f, 0f), V(230f, -50f, 0f) };
                        for (int i = 0; i < 5; i++) { int k = i; float r = at[k].magnitude, when = 1.27f + (r - 54f) / 640f; var d = at[k] / r; m.Foes.Add(F(t => at[k] + d * (r < 180f ? 74f : 40f) * Out(t, when, when + 0.34f) + V(0f, 0f, 26f * Hop(t, when, when + 0.3f)), when)); m.Hits.Add(H(when, at[k].x - 8f, at[k].y, 1f, Mathf.Atan2(d.y, d.x), 8f, 0.012f, 3f)); }
                    }
                    m.Hits.Add(H(1.265f, 50f, 0f, 200f, 0f, 0f, 0.09f, 9f, 22f, 'c'));
                    return m;

                // ---- Alt: Shield Surf. Thrown down and jumped on: a ride through them, and it's kicked back up into the hand ----
                case "surf":
                    m = new BulwarkMock
                    {
                        Len = 2.05f, Look = new V2(168f, 0f), Zoom = 2.5f,
                        Body = new ArenaApp.KtClip("h 0 " + H0 + ",.08 " + H0 + ",.18 8 8 40,.26 24 6 20,.34 8 20 36,.5 -6 23 40,.8 -4 24 34,1.2 -6 23 40,1.34 2 22 44,1.44 10 16 52,1.5 12 12 54,1.62 14 6 36,1.8 " + H0 + "|b 0 " + B0 + ",.08 " + B0 + ",.18 0 40,.26 0 86,1.6 0 40,1.8 " + B0
                            + "|l 0 " + L0 + ",.18 10 -14 34,.34 12 -19 38,.5 8 -24 40,.8 10 -22 44,1.2 8 -24 40,1.34 4 -23 34,1.6 10 -14 26,1.8 " + L0
                            + "|y 0 0,.24 0,.36 62,1.3 62,1.42 0,1.5 0|c 0 5,.18 3,.26 9,.33 6,.42 11,.7 8,.95 10,1.25 9,1.33 13,1.42 2,1.6 5|n 0 10,.18 -8,.26 24,.34 6,.42 20,.7 12,1.25 16,1.33 -8,1.42 -14,1.6 4,1.8 10|w 0 10,.26 -10,.36 -34,1.3 -34,1.42 10,1.8 10|s 0 0,.42 -6,.7 5,.95 -7,1.25 0,1.6 0"
                            + "|u 0 0,.22 0,.3 17,.38 10,1.28 10,1.33 9,1.42 14,1.54 0|p 0 0,.4 0,.55 0,1.2 0,1.32 0"
                            + "|R 0 " + R0 + ",.2 " + R0 + ",.3 2 9 8,.38 2 11 0,1.28 2 11 0,1.34 -8 10 0,1.42 -4 9 0,1.54 -12 9 0,1.8 " + R0 + "|L 0 " + F0 + ",.24 " + F0 + ",.3 4 -9 8,.38 2 -11 0,1.28 2 -11 0,1.34 10 -8 0,1.41 22 -4 14,1.48 16 -6 6,1.56 11 -8 0,1.8 " + F0),
                        Base = t => V(26f * S(t, 0.22f, 0.37f) + 290f * (0.3f * S(t, 0.36f, 1.32f) + 0.7f * Out(t, 0.36f, 1.45f)), 13f * Mathf.Sin(MathX.Tau * L(t, 0.4f, 1.25f)), 0f),
                        Lit = t => 0f, Guard = t => 1f - S(t, 0.08f, 0.16f) + S(t, 1.62f, 1.8f), Rush = t => 0.45f * S(t, 0.38f, 0.48f) * (1f - S(t, 1.2f, 1.36f)),
                    };
                    m.Loose = t => !On(t, 0.26f, 1.56f) ? (BulwarkMock.Pose?)null : t < 0.36f ? P(Mix(V(26f, 4f, 14f), V(4f, 0f, 9f), S(t, 0.26f, 0.36f)), 0f, 86f)
                        : t < 1.35f ? P(V(4f, 0f, 9f + 1.2f * Mathf.Sin(t * 30f)), -8f * Mathf.Cos(MathX.Tau * L(t, 0.4f, 1.25f)), 90f + 7f * S(t, 0.4f, 0.5f) + 30f * S(t, 1.29f, 1.35f), 0f)
                        : P(Mix(V(8f, 0f, 9f), V(18f, 8f, 44f), S(t, 1.35f, 1.56f)) + V(12f * Hop(t, 1.35f, 1.56f), 0f, 26f * Hop(t, 1.35f, 1.56f)), 0f, 120f + 280f * L(t, 1.35f, 1.56f));
                    {
                        var spots = new[] { V(126f, -10f, 0f), V(170f, 26f, 0f), V(214f, -24f, 0f), V(262f, 14f, 0f) };
                        for (int i = 0; i < 4; i++) { int k = i; float at = 0.36f; while (m.Base(at).x + 26f < spots[k].x && at < 1.3f) at += 0.003f; float hit = at, side = k % 2 == 0 ? -1f : 1f; m.Foes.Add(F(t => spots[k] + V(34f, side * 62f, 0f) * Out(t, hit, hit + 0.42f) + V(0f, 0f, 48f * Hop(t, hit, hit + 0.42f)), hit)); m.Hits.Add(H(hit, spots[k].x - 6f, spots[k].y, 1.05f, side * 0.9f, 10f, 0.025f, 3.5f)); }
                        m.Foes.Add(F("0 366 0 0,1.38 366 0 0,1.6 396 -4 58,1.84 418 -8 0", 1.38f)); m.Hits.Add(H(1.38f, 350f, 0f, 1.5f, 0f, 22f, 0.08f, 6f, 26f));
                    }
                    return m;

                // ---- Alt: Rampart. The shield planted and left standing as cover; then the boot, and it goes out through them and comes home ----
                case "rampart":
                    m = new BulwarkMock
                    {
                        Len = 2.75f, Look = new V2(118f, 0f), Zoom = 2.8f, Reach = 0f,
                        Body = new ArenaApp.KtClip("h 0 " + H0 + ",.1 " + H0 + ",.24 5 3 58,.3 6 2 60,.38 24 1 26,.48 22 1 28,.64 12 15 25,.8 14 13 29,1.4 14 13 28,1.52 4 20 30,1.6 -8 20 26,1.8 -2 19 28,2.1 10 16 34,2.32 20 8 30,2.38 8 8 27,2.6 " + H0
                            + "|b 0 " + B0 + ",.1 " + B0 + ",.24 0 30,.3 0 24,.38 0 0,2.3 0 0,2.6 " + B0 + "|l 0 " + L0 + ",.55 8 -13 24,.64 17 -9 27,.8 18 -8 31,1.4 18 -8 30,1.52 16 -12 34,1.6 16 -14 38,1.8 10 -15 26,2.1 12 -12 28,2.6 " + L0 + "|g 0 0,.1 0,.18 1,.5 1,.56 0,2.28 0,2.34 1,2.5 0"
                            + "|c 0 5,.24 -1,.3 -1,.38 14,.5 11,.62 10,.8 8,1.4 8,1.5 11,1.6 3,1.7 5,1.8 10,2.1 6,2.36 10,2.6 5|n 0 10,.24 -20,.3 -24,.38 46,.5 24,.62 24,.8 14,1.4 14,1.5 22,1.6 -30,1.7 -22,1.8 14,2.1 8,2.36 -10,2.6 10|w 0 10,.24 0,.5 0,.64 -14,.8 16,1.1 12,1.4 16,1.6 -10,1.8 20,2.6 10"
                            + "|u 0 0,.2 0,.29 8,.38 0,.5 0,.57 7,.64 0,1.42 0,1.5 6,1.56 0|R 0 " + R0 + ",.3 -4 8 6,.38 -12 9 0,.5 -12 9 0,.57 -6 9 6,.64 -13 9 0,1.44 -13 9 0,1.52 -6 8 6,1.6 26 3 17,1.66 25 3 17,1.8 14 7 0,2.1 14 7 0,2.3 -8 9 0,2.38 -14 9 0,2.6 " + R0
                            + "|L 0 " + F0 + ",.3 2 -8 6,.38 14 -9 0,.5 14 -9 0,.57 4 -8 6,.64 10 -8 0,1.42 10 -8 0,1.48 2 -8 5,1.56 -4 -6 0,1.75 -4 -6 0,1.85 -12 -9 0,2.1 -12 -9 0,2.3 9 -8 0,2.6 " + F0),
                        Base = t => V(4f * S(t, 0.2f, 0.38f) - 44f * S(t, 0.5f, 0.64f) + 42f * S(t, 1.42f, 1.6f) - 8f * S(t, 2.33f, 2.43f), 0f, 0f), Guard = t => 1f - S(t, 0.1f, 0.2f) + S(t, 2.38f, 2.55f), Lit = t => On(t, 0.29f, 0.385f) ? 1f : On(t, 1.6f, 2.32f) ? 0.8f : 0f,
                    };
                    {
                        Vector3 stand = V(34f, 0f, 17f), apex = V(262f, 0f, 24f);
                        m.Loose = t => !On(t, 0.38f, 2.33f) ? (BulwarkMock.Pose?)null : P((t < 1.6f ? stand + V(2f * Hop(t, 1.0f, 1.05f), 0f, 0f) : t < 1.95f ? Mix(stand + V(0f, 0f, 6f), apex, Out(t, 1.6f, 1.95f)) : Mix(apex, V(18f, 4f, 28f) + m.Base(2.33f), In(t, 1.98f, 2.33f))) - m.Base(t),
                            t < 1.6f ? 0f : (t - 1.6f) * 1500f, t < 1.6f ? -4f : Mathf.Lerp(-4f, 88f, S(t, 1.6f, 1.66f)));
                        m.Wall = t => S(t, 0.38f, 0.5f) * (1f - S(t, 1.58f, 1.62f));
                        for (int i = 0; i < 8; i++)
                        {
                            float t = 0.72f + 0.085f * i, y = new[] { -8f, 22f, -30f, 40f, 6f, -44f, 28f, -16f }[i], x = 52f - y * y * 0.006f; Vector3 from = V(330f, y * 1.5f, 24f), to = V(x, y, 24f);
                            m.Balls.Add(new BulwarkMock.Ball { At = s => On(s, t - 0.5f, t) ? Mix(from, to, L(s, t - 0.5f, t)) : (Vector3?)null }); m.Hits.Add(H(t, x, y, 0.55f, 0f, 0f, 0f, 0.6f, 24f, 'b'));
                        }
                        var spots = new[] { V(110f, 4f, 0f), V(150f, -12f, 0f), V(196f, 10f, 0f), V(238f, -6f, 0f) };
                        for (int i = 0; i < 4; i++)
                        {
                            int k = i; float o = 1.6f, b = 1.98f; while (Mix(stand, apex, Out(o, 1.6f, 1.95f)).x < spots[k].x) o += 0.002f; while (b < 2.32f && Mix(apex, V(18f, 0f, 0f), In(b, 1.98f, 2.33f)).x > spots[k].x + 12f) b += 0.002f; float go = o, back = b, side = k % 2 == 0 ? 1f : -1f;
                            m.Foes.Add(F(t => spots[k] + V(12f, side * 5f, 0f) * Out(t, go, go + 0.14f) + V(-26f, side * 14f, 0f) * Out(t, back, back + 0.2f), go)); m.Hits.Add(H(go, spots[k].x, spots[k].y, 0.9f, 0f, 8f, 0.018f, 3f)); m.Hits.Add(H(back, spots[k].x + 12f, spots[k].y, 0.9f, 3.1f, 8f, 0.018f, 2.5f));
                        }
                        m.Hits.Add(H(0.38f, 34f, 0f, 46f, 0f, 0f, 0.08f, 6f, 0f, 's')); m.Hits.Add(H(1.6f, 34f, 0f, 1.5f, 0f, 0f, 0.09f, 7f));
                    }
                    return m;
            }
            throw new Exception("no such move: " + id);
        }
    }

    public partial class ArenaApp
    {
        public static BulwarkMock BwkNow;
        public static float BwkT, BwkReal;
        public static V2 BwkHome;
        const float BwkSize = 1.55f, BwkBack = 4.8f;  // the kite as big as its bearer's body; how far behind its middle the hands are
        readonly float[] bwkV = new float[KtN];
        Vector3 bwkShR = new Vector3(0f, 11f, 31f), bwkShL = new Vector3(0f, -11f, 31f);

        static bool BwkOn(Player p) => BwkNow != null && p.Weapon.Id == WeaponId.BulwarkBarrier;

        void BwkPose(float t, float[] v)
        {
            for (int k = 0; k < KtN; k++)
                v[k] = BwkNow.Body.At(k, t, 0f);
            float calm = Mathf.Sin(BwkReal * 2.4f);
            v[KtHand + 2] += 0.4f * calm; v[KtLeft + 2] += 0.4f * calm; v[KtCrouch] += 0.35f * calm;
            float run = BwkNow.Runs == null ? 0f : BwkNow.Runs(t);
            if (run > 0f)
            {
                float ph = t * 27f;
                v[KtFootR] += 15f * run * Mathf.Sin(ph); v[KtFootR + 2] += 8f * run * Mathf.Max(0f, Mathf.Cos(ph));
                v[KtFootL] -= 15f * run * Mathf.Sin(ph); v[KtFootL + 2] += 8f * run * Mathf.Max(0f, -Mathf.Cos(ph));
                v[KtCrouch] += 1.6f * run * Mathf.Cos(ph * 2f); v[KtTwist] += 7f * run * Mathf.Sin(ph);
            }
        }

        partial void BulwarkMockPose(Player p, KtBody k)
        {
            if (!BwkOn(p))
                return;
            BwkPose(BwkT, k.Now);
            if (feel.TryGetValue(p.Id, out var speed))
                speed.GhostN = 0;  // (no copies of it left behind)
            k.Stepped = true; k.Walks = false; k.Legs = 9f; k.At = KtClock - 1f; k.LegsOn = 1f;
            k.Path.Clear();
        }

        /// The way its face looks, and its top, in the figure's frame.
        static void BwkAxes(float round, float up, float turn, out Vector3 face, out Vector3 top)
        {
            float r = round * Mathf.Deg2Rad, a = up * Mathf.Deg2Rad, c = Mathf.Cos(turn * Mathf.Deg2Rad), s = Mathf.Sin(turn * Mathf.Deg2Rad);
            face = new Vector3(Mathf.Cos(a) * Mathf.Cos(r), Mathf.Cos(a) * Mathf.Sin(r), Mathf.Sin(a));
            var t0 = new Vector3(-Mathf.Sin(a) * Mathf.Cos(r), -Mathf.Sin(a) * Mathf.Sin(r), Mathf.Cos(a));
            top = t0 * c + Vector3.Cross(face, t0) * s;
        }

        Vector3 BwkHand(Vector3 sh, Vector3 at) => sh + Vector3.ClampMagnitude(at - sh, 27f);

        /// The shield in the hand: its middle no further than the arm goes.
        Vector3 BwkHeld(float[] v, Vector3 face) => BwkHand(bwkShR, KtV(v, KtHand) - face * BwkBack) + face * BwkBack;

        partial void BulwarkMockHands(Player p, ref Vector3 rh, ref Vector3 lh, ref bool placed)
        {
            if (!BwkOn(p))
                return;
            placed = true;
            if (wpBodies.TryGetValue(p.Id, out var body) && body.R.sqrMagnitude > 1f)
            {
                bwkShR = body.R; bwkShL = body.L;
            }
            var v = KmOf(p).K.Now;
            BwkAxes(v[KtBlade], v[KtBlade + 1], v[TmCut], out var face, out var top);
            bool loose = BwkNow.Loose(BwkT) != null;
            var at = BwkHeld(v, face);
            Vector3 side = Vector3.Cross(top, face);
            rh = loose ? BwkHand(bwkShR, KtV(v, KtHand)) : at - face * BwkBack + side * (6f * v[KtGrip]);
            lh = Vector3.Lerp(BwkHand(bwkShL, KtV(v, KtLeft)), BwkHand(bwkShL, (loose ? KtV(v, KtHand) : at - face * BwkBack) - side * (loose ? 12f : 6f)), v[KtGrip]);
        }

        // the floor's px (from the player's place) and the figure's own frame
        static Vector3 BwkFig(float[] v, Vector3 px, float u)
        {
            var hips = new Vector3(0f, 0f, KtHips);
            return KtUnturn(v, px / u - hips - new Vector3(0f, 0f, v[KtUp])) + hips;
        }
        static Vector3 BwkOut(float[] v, Vector3 fig, float u)
        {
            var d = KtTurn(v, fig - new Vector3(0f, 0f, KtHips));
            return new Vector3(d.x, d.y, d.z + KtHips + v[KtUp]) * u;
        }

        partial void BulwarkMockDraw(Player p, ref bool drawn)
        {
            if (!BwkOn(p))
                return;
            drawn = true;
            if (!WpPose(p.Disp, 1f, "BulwarkKite", p))
                return;
            float u = p.Def.BodyR / 18f * MsHeroU;
            var v = KmOf(p).K.Now;
            KtAxes(p.Aim, out V2 dir, out V2 side);
            Vector3 at, face, top;
            var loose = BwkNow.Loose(BwkT);
            if (loose != null)
            {
                var o = loose.Value;
                BwkAxes(o.Round, o.Up, o.Turn, out face, out top);
                at = BwkFig(v, o.At, u); face = KtUnturn(v, face); top = KtUnturn(v, top);
            }
            else
            {
                BwkAxes(v[KtBlade], v[KtBlade + 1], v[TmCut], out face, out top);
                at = BwkHeld(v, face);
            }
            float ram = BwkNow.Ram(BwkT);
            wpHot = Game.BbGlow.Mix(Game.BbGold, ram).WithAlpha(0.25f + 0.75f * ram);
            Vector3 x = Vector3.Cross(-top, face);
            KtPart("BulwarkKite", at, x, BwkRoll(x, -top), 1f, u, dir, side, BwkSize);
            wpHot = default(Rgba);
            WpDone();
            WpFlush();
        }

        static float BwkRoll(Vector3 x, Vector3 edge)
        {
            Vector3 y = Vector3.Cross(Vector3.forward, x);
            y = y.sqrMagnitude < 1e-4f ? Vector3.up : y.normalized;
            Vector3 z = Vector3.Cross(x, y);
            return Mathf.Atan2(Vector3.Dot(edge, z), Vector3.Dot(edge, y));
        }

        // --- The light and the blows ---------------------------------------------------------------------------------------------

        const float BwkLife = 0.16f;
        static readonly Rgba BwkDeep = new Rgba(0.12f, 0.3f, 0.75f), BwkPale = new Rgba(0.93f, 0.97f, 1f), BwkInk = new Rgba(0.02f, 0.04f, 0.09f), BwkShot = new Rgba(1f, 0.42f, 0.28f);
        readonly List<KtPath> bwkPath = new List<KtPath>();

        static Vector3 BwkArena(Vector3 px, V2 dir, V2 side) => new Vector3(BwkHome.X + dir.X * px.x + side.X * px.y, BwkHome.Y + dir.Y * px.x + side.Y * px.y, Mathf.Max(1.5f, px.z));

        partial void BulwarkMockFx(bool glow)
        {
            if (BwkNow == null)
                return;
            var p = game.Players.Values.FirstOrDefault(BwkOn);
            if (p == null)
                return;
            var m = BwkNow;
            float u = p.Def.BodyR / 18f * MsHeroU, now = KtClock;
            KtAxes(p.Aim, out V2 dir, out V2 side);
            // the shield's own way of the last moments, from the script itself
            bwkPath.Clear();
            const float dt = 1f / 900f;
            for (int i = Mathf.CeilToInt(BwkLife / dt); i >= 0; i--)
            {
                float t = m.Script(BwkReal - i * dt), age = i * dt, lit = m.Lit(t);
                if (BwkReal - age < 0f || lit <= 0f && bwkPath.Count == 0)
                    continue;
                BwkPose(t, bwkV);
                Vector3 at, face, top;
                var o = m.Loose(t);
                if (o != null)
                {
                    BwkAxes(o.Value.Round, o.Value.Up, o.Value.Turn, out face, out top);
                    at = o.Value.At;
                    if (Mathf.Abs(face.z) > 0.7f)  // (spinning flat: as wide as it is, across its way)
                    {
                        Vector3 d = at + m.Base(t); var q = m.Loose(Mathf.Max(0f, t - 0.004f)); d = q == null ? Vector3.right : d - q.Value.At - m.Base(Mathf.Max(0f, t - 0.004f));
                        d.z = 0f; top = d.sqrMagnitude < 0.0001f ? top : new Vector3(-d.y, d.x, 0f).normalized;
                    }
                }
                else
                {
                    BwkAxes(bwkV[KtBlade], bwkV[KtBlade + 1], bwkV[TmCut], out face, out top);
                    at = BwkOut(bwkV, BwkHeld(bwkV, face), u); face = KtTurn(bwkV, face); top = KtTurn(bwkV, top);
                }
                bool rim = Mathf.Abs(face.z) > 0.7f && o == null;
                Vector3 a = at + top * (o != null || !rim ? 17f : -4f), b = at - top * (o != null || !rim ? 19f : 22f + m.Reach), off = m.Base(t);
                Vector3 pa = BwkArena(a + off, dir, side), pb = BwkArena(b + off, dir, side);
                if (i > 0 && bwkPath.Count > 0 && lit == bwkPath[bwkPath.Count - 1].E && (pb - bwkPath[bwkPath.Count - 1].Tip).sqrMagnitude < 9f && (pa - bwkPath[bwkPath.Count - 1].In).sqrMagnitude < 9f)
                    continue;  // (hardly moved)
                bwkPath.Add(new KtPath { In = pa, Tip = pb, T = now - age, E = lit });
            }
            if (bwkPath.Count > 1)
            {
                EfBegin(p.Disp);
                BwkWake(glow);
                EfEnd();
            }
            BwkGuardLight(p, dir, glow);
            float rush = m.Rush == null ? 0f : m.Rush(BwkT);
            if (rush > 0.02f)
                BwkBow(p.Disp, p.Aim, rush, m.Ram(BwkT), glow);
            foreach (var b in m.Balls)
            {
                var at = b.At(BwkT);
                if (at == null)
                    continue;
                Vector3 q = BwkArena(at.Value, dir, side);
                var was = b.At(BwkT - 0.02f); V2 c = new V2(q.x, q.y);
                Rgba col = b.Ours(BwkT) ? Game.BbGold : BwkShot;
                EfBegin(c, q.z);
                if (glow)
                    EfPuff(c, q.z, b.Ours(BwkT) && BwkNow.Brace(BwkT) > 0.9f && BwkT < 1.26f ? 8f : 13f, col.WithAlpha(b.Ours(BwkT) ? 0.22f : 0.55f));
                else
                {
                    if (was != null)
                    {
                        Vector3 w = BwkArena(was.Value, dir, side); w = q + (w - q) * 1.6f;
                        EfBar(q, w, 4.4f, 0.4f, col.WithAlpha(0.8f), col.WithAlpha(0f));
                    }
                    EfBall(c, q.z, 5.4f, b.Ours(BwkT) ? new Rgba(1f, 0.66f, 0.2f) : col, 10);
                    EfBall(c, q.z + 0.6f, 2.6f, Rgba.White.Mix(col, 0.35f), 8);
                }
                EfEnd();
            }
            foreach (var h in m.Hits)
            {
                float a = BwkReal - m.Real(h.T);
                if (BwkT < h.T || a < 0f || a > 1.4f)
                    continue;
                Vector3 at = BwkArena(h.At, dir, side);
                float way = (dir * Mathf.Cos(h.Dir) + side * Mathf.Sin(h.Dir)).Angle;
                V2 c = new V2(at.x, at.y);
                EfBegin(c, Mathf.Max(6f, at.z));
                switch (h.Kind)
                {
                    case 'h': BwkHit(at, way, h.Size, a, (int)(h.T * 977f), glow); break;
                    case 'b': BwkStop(at, way, a, (int)(h.T * 977f), m.Brace(BwkT) > 0.5f, glow); break;
                    case 's': BwkSlam(c, h.Size, a, (int)(h.T * 977f), glow); break;
                    case 'c': BwkCone(c, way, h.Size, a, (int)(h.T * 977f), glow); break;
                    default: BwkLine(c, way, h.Size, a, (int)(h.T * 977f), glow); break;
                }
                EfEnd();
            }
        }

        void BwkWake(bool glow)
        {
            for (int i = 1; i < bwkPath.Count; i++)
            {
                KtPath p = bwkPath[i - 1], q = bwkPath[i];
                float a = p.E * Mathf.Clamp01(1f - (KtClock - p.T) / BwkLife), c = q.E * Mathf.Clamp01(1f - (KtClock - q.T) / BwkLife);
                if (a + c < 0.01f)
                    continue;
                KtSlice(p, q);
                if (glow)
                {
                    TmStrip(Vector3.Lerp(p.In, p.Tip, 0.4f), Vector3.Lerp(q.In, q.Tip, 0.4f), q.Tip, p.Tip, Game.BbGlow.WithAlpha(0f), Game.BbGlow.WithAlpha(0f), Game.BbGlow.WithAlpha(0.42f * c), Game.BbGlow.WithAlpha(0.42f * a));
                    continue;
                }
                TmStrip(p.In, q.In, q.Tip, p.Tip, BwkDeep.WithAlpha(0.05f * a), BwkDeep.WithAlpha(0.05f * c), Game.BbGlow.WithAlpha(0.62f * c), Game.BbGlow.WithAlpha(0.62f * a));
                TmStrip(Vector3.Lerp(p.In, p.Tip, 0.9f), Vector3.Lerp(q.In, q.Tip, 0.9f), q.Tip, p.Tip, BwkPale.WithAlpha(0.2f * a), BwkPale.WithAlpha(0.2f * c), BwkPale.WithAlpha(0.95f * c), BwkPale.WithAlpha(0.95f * a));
            }
        }

        /// The guard: a low wall of light round what it covers; braced, wider and higher, gold as it fills. And a planted shield's.
        void BwkGuardLight(Player p, V2 dir, bool glow)
        {
            var m = BwkNow;
            float g = m.Guard(BwkT), b = m.Brace(BwkT), ram = m.Ram(BwkT), wall = m.Wall == null ? 0f : m.Wall(BwkT);
            Rgba col = Game.BbGlow.Mix(Game.BbGold, ram);
            if (g > 0.02f)
            {
                float half = Mathf.Lerp(90f, 110f, b) * Mathf.Deg2Rad, r = Mathf.Lerp(33f, 40f, b), a0 = p.Aim - half;
                EfBegin(p.Disp);
                EfWave(p.Disp, r, Mathf.Lerp(15f, 44f, b), col.WithAlpha((glow ? 0.12f : 0.2f) * g * (1f + 1.5f * b)), 36, a0, 2f * half, 0.12f);
                if (!glow)
                {
                    EfWave(p.Disp, r, 3.4f, col.Mix(Rgba.White, 0.4f).WithAlpha(0.7f * g), 36, a0, 2f * half, 0f);
                    if (b > 0.05f)
                        EfHoop(p.Disp, 44f, r + 5f, 1.5f, col.WithAlpha(0.6f * b), 30, a0, 2f * half);
                }
                EfEnd();
            }
            if (wall > 0.02f)
            {
                V2 side = new V2(-dir.Y, dir.X), o = BwkHome + dir * 36f;
                EfBegin(o);
                const int n = 12;
                for (int i = 0; i < n; i++)
                {
                    float y0 = (i / (float)n * 2f - 1f) * 58f * wall, y1 = ((i + 1) / (float)n * 2f - 1f) * 58f * wall;
                    V2 q0 = o + side * y0 - dir * (y0 * y0 * 0.006f - 6f), q1 = o + side * y1 - dir * (y1 * y1 * 0.006f - 6f);
                    EfSheet(q0, q1, 0f, 46f, col.WithAlpha((glow ? 0.16f : 0.5f) * wall), col.WithAlpha((glow ? 0.03f : 0.1f) * wall));
                    if (!glow)
                    {
                        EfSheet(q0, q1, 0f, 3f, BwkPale.WithAlpha(0.8f * wall), col.WithAlpha(0.5f * wall));
                        EfSheet(q0, q1, 44f, 46f, col.WithAlpha(0.7f * wall), BwkPale.WithAlpha(0.8f * wall));
                    }
                }
                EfEnd();
            }
        }

        /// Air heaped up before it as it charges, streaks past it, and dust.
        void BwkBow(V2 at, float aim, float on, float ram, bool glow)
        {
            V2 d = V2.FromAngle(aim), s = new V2(-d.Y, d.X);
            Rgba col = Game.BbGlow.Mix(Game.BbGold, ram);
            EfBegin(at);
            V2 c = at - d * 34f;
            for (int i = 0; i < (glow ? 1 : 3); i++)
                EfWave(c, 82f - 9f * i, 40f - 7f * i, (i == 1 ? BwkPale : col).WithAlpha((glow ? 0.3f : 0.5f - 0.1f * i) * on), 24, aim - 0.62f, 1.24f, -0.25f);
            if (!glow)
            {
                for (int i = 0; i < 9; i++)
                {
                    float f = Mathf.Repeat(BwkReal * 3.4f + i * 0.37f, 1f), y = (i - 4f) * 9.5f;
                    V2 q = at + s * y + d * (24f - 120f * f);
                    float z = 8f + 34f * Mathf.Abs(EfNoise(i * 5));
                    EfBar(new Vector3(q.X, q.Y, z), new Vector3(q.X - d.X * 46f, q.Y - d.Y * 46f, z), 1.9f, 0.3f, col.WithAlpha(0.6f * on * Mathf.Sin(MathX.Pi * f)), col.WithAlpha(0f));
                }
                for (int i = 0; i < 8; i++)
                {
                    float f = Mathf.Repeat(BwkReal * 2.3f + i * 0.29f, 1f);
                    EfPuff(at + s * (EfNoise(i * 3) * 24f * (1f + f)) - d * (10f + 95f * f), 4f + 12f * f, 7f + 15f * f, new Rgba(0.55f, 0.58f, 0.66f, 0.3f * on * (1f - f)));
                    float z = 26f * f - 30f * f * f; V2 k = at - d * (6f + 60f * f) + s * (EfNoise(i * 7) * 26f * f);
                    if (z > 0f)
                        EfBar(new Vector3(k.X, k.Y, z), new Vector3(k.X - d.X * 9f, k.Y - d.Y * 9f, z + 3f), 1.7f, 0.3f, Game.BbSpark.WithAlpha(on * (1f - f)), Game.BbSpark.WithAlpha(0f));
                }
            }
            EfEnd();
        }

        /// A blow: a white core, spikes the way it went, sparks off steel.
        void BwkHit(Vector3 at, float dir, float k, float a, int seed, bool glow)
        {
            float life = 0.2f + 0.08f * k, u = a / life;
            V2 c = new V2(at.x, at.y);
            Vector3 way = new Vector3(Mathf.Cos(dir), Mathf.Sin(dir), 0f), across = new Vector3(-way.y, way.x, 0f), up = Vector3.forward;
            if (a < 0.5f && !glow)
                for (int i = 0; i < 12; i++)
                {
                    float sp = 90f + 170f * Mathf.Abs(EfNoise(seed + i * 3)), vz = 60f + 90f * EfNoise(seed + i * 5), z = at.z + vz * a - 430f * a * a;
                    if (z < 1f)
                        continue;
                    V2 w = V2.FromAngle(dir + 1.1f * EfNoise(seed + i * 7)), q = c + w * (sp * a * k);
                    float back = 0.035f * sp * k, fall = (vz - 860f * a) * 0.035f;
                    EfBar(new Vector3(q.X, q.Y, z), new Vector3(q.X - w.X * back, q.Y - w.Y * back, Mathf.Max(0.5f, z - fall)), 2f * (1f - a / 0.5f), 0.3f, BwkPale.Mix(Game.BbSpark, Mathf.Clamp01(a * 6f)).WithAlpha(1f), Game.BbSpark.WithAlpha(0f));
                }
            if (u >= 1f)
                return;
            float fade = (1f - u) * (1f - u), grow = KnUp(u * 1.4f);
            if (glow)
            {
                EfPuff(c, at.z, (15f + 24f * grow) * k, Game.BbGlow.WithAlpha(0.55f * fade));
                return;
            }
            EfPuff(c, at.z, (12f - 6f * u) * k, BwkPale.WithAlpha(0.95f * fade));
            for (int i = 0; i < 8; i++)
            {
                float g = i * MathX.Tau / 8f + EfNoise(seed + i), w = 0.5f + 0.5f * EfNoise(seed + i * 3);
                Vector3 d = (way * (1.1f + 0.4f * EfNoise(seed + i * 7)) + (across * Mathf.Cos(g) + up * Mathf.Sin(g)) * w * 1.2f).normalized;
                float l0 = (5f + 28f * grow) * k, l1 = l0 + (18f + 8f * EfNoise(seed + i * 13)) * k * (1f - u);
                Vector3 p = at + d * l0, q = at + d * l1;
                if (p.z > 0f && q.z > 0f)
                    EfBar(p, q, 3.2f * k * (1f - u), 0.4f, BwkPale.WithAlpha(fade), Game.BbGlow.WithAlpha(fade));
            }
        }

        /// A shot stopped on the light: a ripple on it and a few sparks.
        void BwkStop(Vector3 at, float dir, float a, int seed, bool soaked, bool glow)
        {
            float u = a / 0.24f;
            if (u >= 1f)
                return;
            V2 c = new V2(at.x, at.y);
            Rgba col = soaked ? Game.BbGold : Game.BbGlow;
            if (glow)
            {
                EfPuff(c, at.z, 10f + 14f * u, col.WithAlpha(0.7f * (1f - u)));
                return;
            }
            Vector3 across = new Vector3(-Mathf.Sin(dir), Mathf.Cos(dir), 0f), up = Vector3.forward;
            float r = 4f + 15f * KnUp(u);
            Vector3 was = at + across * r;
            for (int i = 1; i <= 14; i++)
            {
                float g = i * MathX.Tau / 14f; Vector3 q = at + (across * Mathf.Cos(g) + up * Mathf.Sin(g)) * r;
                EfBar(was, q, 2.6f * (1f - u), 2.6f * (1f - u), BwkPale.WithAlpha(1f - u), col.WithAlpha(1f - u));
                was = q;
            }
            EfPuff(c, at.z, 8f * (1f - u), BwkPale.WithAlpha(1f - u));
        }

        /// The floor struck: cracks lit from under, a wave standing on it, slabs and dust.
        void BwkSlam(V2 at, float r, float a, int seed, bool glow)
        {
            float u = Mathf.Clamp01(a / 0.36f), grow = KnUp(u), fade = 1f - u, cool = Mathf.Clamp01(1f - (a - 0.5f) / 0.8f);
            if (glow)
            {
                EfPuff(at, 6f, r * (0.35f + 0.4f * grow), Game.BbGlow.WithAlpha(0.7f * fade * fade));
                EfWave(at, r * grow, 24f * fade + 4f, Game.BbGlow.WithAlpha(0.45f * fade));
                return;
            }
            EfDown();
            Circle(at, r * 0.4f * KnUp(a / 0.08f), BwkInk.WithAlpha(0.55f * cool), 28);
            for (int i = 0; i < 9; i++)
                BwkCrack(at, i * MathX.Tau / 9f + 0.3f * EfNoise(seed + i), r * (0.75f + 0.25f * EfNoise(seed + i * 5)) * KnUp(a / 0.1f), 4, 4.4f, seed + i * 9, a, cool);
            EfUp();
            if (u < 1f)
            {
                EfWave(at, r * grow, 26f * fade + 5f, Game.BbGlow.WithAlpha(0.9f * fade));
                EfWave(at, r * grow * 0.97f, 11f * fade + 3f, BwkPale.WithAlpha(fade));
            }
            for (int i = 0; i < 10; i++)
            {
                float g = i * MathX.Tau / 10f + 0.4f * EfNoise(seed + i * 5), v = Mathf.Clamp01(a / 0.75f);
                if (v < 1f)
                    EfPuff(at + V2.FromAngle(g) * (r * (0.35f + 0.6f * KnUp(v))), 5f + 13f * v, r * (0.12f + 0.13f * v), new Rgba(0.55f, 0.57f, 0.64f, 0.28f * (1f - v)));
            }
            for (int i = 0; i < 12; i++)
            {
                float g = i * MathX.Tau / 12f + 0.4f * EfNoise(seed + i * 7), sp = 0.75f + 0.35f * EfNoise(seed + i * 11);
                BwkSlab(at + V2.FromAngle(g) * (r * (0.2f + 1.3f * a) * sp), (150f * a - 330f * a * a) * (0.8f + 0.35f * EfNoise(seed + i * 17)) * Mathf.Min(1.3f, r / 80f), 2.6f + 1.8f * sp, seed + i, a);
            }
        }

        void BwkSlab(V2 at, float z, float size, int seed, float a)
        {
            if (z < 0f || a > 0.7f)
                return;
            EfUp(z + 3f);
            EfRock(at, size, seed, new Rgba(0.09f, 0.1f, 0.14f), new Rgba(0.27f, 0.29f, 0.36f), new Rgba(0.56f, 0.6f, 0.7f), Game.BbGlow.WithAlpha(0.6f), 1f);
        }

        void BwkCrack(V2 at, float g, float len, int n, float wide, int seed, float a, float cool)
        {
            V2 was = at;
            for (int k = 1; k <= n; k++)
            {
                V2 q = at + V2.FromAngle(g + 0.16f * EfNoise(seed + k)) * (len * k / n);
                Line(was, q, wide * (1f - 0.8f * k / n), BwkInk.WithAlpha(0.85f * cool));
                if (a < 0.5f)
                    Line(was, q, wide * 0.4f * (1f - 0.8f * k / n), Game.BbGlow.WithAlpha(1f - a / 0.5f));
                was = q;
            }
        }

        /// Force let go of ahead: three walls of it one after another, wider as they go, and the floor's dust with them.
        void BwkCone(V2 at, float dir, float r, float a, int seed, bool glow)
        {
            const float half = 0.86f;
            V2 o = at - V2.FromAngle(dir) * 30f;
            for (int i = 0; i < 3; i++)
            {
                float u = (a - 0.045f * i) / 0.34f;
                if (u <= 0f || u >= 1f)
                    continue;
                float g = 30f + r * KnUp(u), fade = 1f - u; Rgba col = i == 1 ? BwkPale : i == 0 ? Game.BbGold : Game.BbGlow;
                EfWave(o, g, (46f - 9f * i) * (0.5f + 0.5f * fade), col.WithAlpha((glow ? 0.4f : 0.85f) * fade), 34, dir - half, 2f * half, 0.2f);
            }
            if (glow)
            {
                EfPuff(at, 24f, 60f, Game.BbGold.WithAlpha(0.7f * Mathf.Clamp01(1f - a / 0.2f)));
                return;
            }
            if (a < 0.14f)
                EfPuff(at, 24f, 26f * (1f - a / 0.14f) + 6f, BwkPale.WithAlpha(1f - a / 0.14f));
            for (int i = 0; i < 16; i++)
            {
                float g = dir + half * EfNoise(seed + i * 3), u = a / 0.4f, sp = 0.65f + 0.35f * EfNoise(seed + i * 7);
                if (u >= 1f)
                    break;
                float d0 = 20f + r * sp * KnUp(u), d1 = d0 + 34f * (1f - u), z = 8f + 34f * Mathf.Abs(EfNoise(seed + i * 5));
                V2 p = o + V2.FromAngle(g) * d0, q = o + V2.FromAngle(g) * d1;
                EfBar(new Vector3(p.X, p.Y, z), new Vector3(q.X, q.Y, z), 0.4f, 2.8f * (1f - u), Game.BbGlow.WithAlpha(0f), (i % 3 == 0 ? Game.BbGold : BwkPale).WithAlpha(1f - u));
            }
            for (int i = 0; i < 11; i++)
            {
                float v = Mathf.Clamp01(a / 0.7f);
                if (v < 1f)
                    EfPuff(o + V2.FromAngle(dir + half * (i / 5f - 1f)) * (24f + r * 0.85f * KnUp(v)), 5f + 14f * v, 12f + 20f * v, new Rgba(0.55f, 0.57f, 0.64f, 0.26f * (1f - v)));
            }
        }

        /// The floor split ahead of a planted shield: one long crack, slabs thrown up along it as it runs.
        void BwkLine(V2 at, float dir, float len, float a, int seed, bool glow)
        {
            V2 d = V2.FromAngle(dir), s = new V2(-d.Y, d.X);
            float run = Mathf.Clamp01(a / 0.16f), cool = Mathf.Clamp01(1f - (a - 0.5f) / 0.8f);
            for (int i = 0; i < 9; i++)
            {
                float f = (i + 0.5f) / 9f, b = a - 0.16f * f;
                if (b < 0f)
                    continue;
                V2 c = at + d * (len * f) + s * (6f * EfNoise(seed + i));
                float v = b / 0.3f, tall = (30f + 22f * f) * Mathf.Sin(MathX.Pi * Mathf.Clamp01(v * 0.8f + 0.2f)), w = 10f + 16f * f;
                if (glow)
                {
                    if (v < 1f)
                        EfPuff(c, 8f, 18f + 14f * f, Game.BbGlow.WithAlpha(0.45f * (1f - v)));
                    continue;
                }
                if (v < 1f)
                {
                    EfSheet(c - s * w, c + d * 5f, 0f, tall, BwkPale.WithAlpha(1f - v), Game.BbGlow.WithAlpha(0f), d * 7f);
                    EfSheet(c + d * 5f, c + s * w, 0f, tall, BwkPale.WithAlpha(1f - v), Game.BbGlow.WithAlpha(0f), d * 7f);
                }
                if (b < 0.6f)
                    EfPuff(c + s * (14f * EfNoise(seed + i * 3)), 5f + 20f * b, 8f + 24f * b, new Rgba(0.55f, 0.57f, 0.64f, 0.3f * (1f - b / 0.6f)));
                for (int k = -1; k <= 1; k += 2)
                    BwkSlab(c + s * (k * (5f + 45f * b)) + d * (22f * b), (150f * b - 350f * b * b) * (0.8f + 0.3f * EfNoise(seed + i * 11 + k)), 2.8f + 2f * f, seed + i * 5 + k, b);
            }
            if (glow)
                return;
            EfDown();
            for (int k = -1; k <= 1; k++)
                BwkCrack(at + d * (len * 0.16f * Mathf.Abs(k)), dir + 0.24f * k, (len * (k == 0 ? 1f : 0.7f)) * run, 7, k == 0 ? 7f : 4f, seed + k * 13, a, cool);
            EfUp();
        }
    }
}
