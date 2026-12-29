using System; using System.Collections.Generic; using System.IO; using System.Linq; using System.Reflection; using Arena; using UnityEngine;
// KUSARICLIP=<id>[,<every>[,<from>,<to>]] (GPU=1 VIEW=3d; kusari.sh runs it): a move of the Kusarigama's rework acted out by the real figure, weapon and enemies in the real
// arena (KusariMock below). A mockup: nothing is played by the game's rules, no damage is dealt; Docs/KusarigamaRework.md says what each is.
static partial class Shot {
  static bool KusariClip(string name, Action frame) {
    var env = Environment.GetEnvironmentVariable("KUSARICLIP"); if (env == null) return false;
    Func<string, string, string> var_ = (k, no) => Environment.GetEnvironmentVariable(k) ?? no;
    var q = env.Split(','); int every = q.Length > 1 ? int.Parse(q[1]) : 1; const BindingFlags inst = BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance;
    var g = host.Game; g.Bot = false; g.Enemies.Clear(); g.Bullets.Clear(); g.Zones.Clear(); g.Orbs.Clear(); g.Coins.Clear(); g.Loots.Clear(); g.Patches.Clear(); g.Props.Clear(); g.Minions.Clear(); g.Effects.Clear();
    g.RoomsUp = false; g.Layout = LayoutId.Open; g.LayoutAge = 5f; typeof(Game).GetField("rng", inst).SetValue(g, new System.Random(4));
    var m = KusariMocks.Of(q[0]); V2 home = new V2(640f, 450f); foreach (var o in g.Players.Values.Where(p => p != me)) o.Pos = o.Disp = new V2(150f, 820f);
    me.Kit = Kit.Ninja; me.Role = Role.Tank; foreach (var pl in g.Players.Values) pl.Stats = new Stats(); me.Def = Defs.Get(Role.Tank); me.Weapon = Defs.WeaponOf(WeaponId.Kusarigama); me.MaxHp = me.Hp = 500f; me.Pos = me.Disp = home; me.Aim = 0f;
    foreach (var sl in me.Slots) sl.Id = AbilityId.None;
    var foes = new List<Enemy>(); Func<EnemyType, V2, Enemy> put = (type, at) => { var e = (Enemy)typeof(Game).GetMethod("SpawnEnemyAt", inst).Invoke(g, new object[] { type, at, 0f, 0, false }); e.SpawnT = 0f; e.Spawning = false; e.Pos = e.Disp = at; e.Speed = 0f; e.Hp = e.MaxHp = 1e6f; return e; };
    foreach (var f in m.Foes) foes.Add(put(f.Type, home + KusariMocks.XY(f.At(0f)))); var far = put(EnemyType.Brute, new V2(1500f, 80f));
    float zoom = float.Parse(var_("KSZOOM", m.Zoom.ToString(System.Globalization.CultureInfo.InvariantCulture)), System.Globalization.CultureInfo.InvariantCulture); int len = q.Length > 3 ? int.Parse(q[3]) : Mathf.RoundToInt(m.RealLen * 60f), from = q.Length > 2 ? int.Parse(q[2]) : 0, n = 0;
    var steps = new List<string>(); var set = new Action<string, object>((k, v) => typeof(ArenaApp).GetField(k, f2).SetValue(app, v)); Input.mousePosition = new Vector3(1275f, 5f, 0f);
    ArenaApp.KsHome = home; ArenaApp.KsNow = m;
    for (int i = -30; i < len; i++) {
      float real = Mathf.Max(0f, i / 60f), t = m.Script(real); ArenaApp.KsT = t; ArenaApp.KsReal = real;
      g.State = MatchState.Fighting; me.InvulnT = 0f; me.Hp = me.MaxHp; me.Flash = 0f; me.FireCd = 1f; g.Orbs.Clear(); g.Coins.Clear(); g.Loots.Clear(); g.Bullets.Clear(); g.Effects.Clear();
      foreach (var id in g.Enemies.Keys.ToList()) if (!foes.Contains(g.Enemies[id]) && g.Enemies[id] != far) g.Enemies.Remove(id);
      HostInput = () => new PlayerInput { AimAt = me.Pos + new V2(220f, 0f) }; me.Pos = me.Disp = home + KusariMocks.XY(m.Base(t));
      me.InvulnT = 9f; foreach (var e in foes) if ((e.Pos - me.Pos).Length < 90f) e.Pos = e.Disp = new V2(1500f, 820f);  // (out of its way while the game plays its frame: no blow, no dodge)
      Step(host); me.InvulnT = 0f; me.Flash = 0f; me.Pos = me.Disp = home + KusariMocks.XY(m.Base(t)); me.Aim = 0f; far.Pos = far.Disp = new V2(1500f, 80f); far.FireT = 99f;
      for (int k = 0; k < foes.Count; k++) {
        var e = foes[k]; var at = m.Foes[k].At(t); e.Pos = e.Disp = home + KusariMocks.XY(at); e.Hp = e.MaxHp; e.FireT = 99f; e.FrozenT = e.FrostChillT = e.IceT = e.SlowT = 0f; e.StunT = t >= m.Foes[k].Stun ? 0.2f : 0f;
        e.AirFrom = 0f; e.AirMax = 0.96f; e.AirT = at.z <= 0.3f ? 0f : 0.96f * (1f - Mathf.Asin(Mathf.Clamp(at.z / 60.8f, 0f, 1f)) / MathX.Pi); e.Flash = 0f;
        foreach (var v in m.Hits) if (t >= v.T && real - m.Real(v.T) < 0.09f && (KusariMocks.XY(v.At) - KusariMocks.XY(at)).Length < v.Reach + e.Radius) e.Flash = 0.1f;
      }
      Time.time += 1f / 60f; Time.unscaledTime += 1f / 60f; Time.deltaTime = Time.unscaledDeltaTime = 1f / 60f; Time.frameCount++;
      V2 shake = V2.Zero; foreach (var v in m.Hits) { float a = real - m.Real(v.T); if (a >= 0f && a < 0.22f) shake += V2.FromAngle(a * 95f + v.T * 7f) * (v.Shake * (1f - a / 0.22f)); }
      var lean = (V2)typeof(ArenaApp).GetField("tdLean", f2).GetValue(app); set("camZoom", zoom); set("camFocus", home + m.Look - new V2(lean.X, -lean.Y) + shake); set("trauma", 0f);
      if (i >= from && (i - from) % every == 0) { GpuRecord(name + "-" + n++.ToString("0000"), true, frame); steps.Add(var_("KSLABEL", "0") == "1" ? t.ToString("0.00") : ""); }
      else { Graphics.Card = (a, x, y, z) => { }; frame(); Graphics.Card = null; }
      GL.Tris.Clear(); GUI.Log.Clear();
    }
    File.WriteAllLines(name + ".steps", steps); Console.Error.WriteLine("{0} frames", n); Environment.Exit(0); return true;
  }
}

namespace Arena
{
    /// A move of the mockup. Its body in KatanaMoves.cs's pose language; everything else in px on the floor from where it began: x ahead, y to its right, z up.
    public sealed class KusariMock
    {
        public string Id; internal ArenaApp.KtClip Body;
        public float Len, Zoom = 3f;
        public V2 Look = new V2(60f, 0f);
        public Func<float, Vector3> Base = t => Vector3.zero;
        public Func<float, Vector3?> Weight = t => null, Sickle = t => null;  // where they fly, from the player's own place; null: in the hand
        public Func<float, float> Spin = t => 0f;                             // a flying sickle's turn (rad)
        public Func<float, float> Lit = t => 0f, WLit = t => 0f;              // how much of a stroke the blade, the weight leave
        public Func<float, float> Hot = t => 0f;                              // the chain's glow
        public float Reach = 108f, Lag = 0.03f, Sag = 4f;
        public Func<float, List<Vector3>> Path;                               // a chain that runs some other way (from the base): between the hand and the weight
        public Func<float, float> Yaw, Treads, Mill;                          // a turn of the whole body on top (deg), its feet stepping round, a flying sickle that grinds on the spot
        public Func<float, Vector3> Bight;                                    // ... bent towards here
        public Func<float, bool> Net;                                          // the chain runs between both ends, not from the hands
        public List<Foe> Foes = new List<Foe>(); public List<Hit> Hits = new List<Hit>();
        public sealed class Foe { public EnemyType Type = EnemyType.Grunt; internal ArenaApp.KtClip Way; public Func<float, Vector3> Fn; public float Stun = 99f; public Vector3 At(float t) => Fn != null ? Fn(t) : new Vector3(Way.At(0, t, 0f), Way.At(1, t, 0f), Way.At(2, t, 0f)); }
        public sealed class Hit { public float T, Reach = 30f, Size = 1f, Dir, Stop = 0.04f, Shake = 3f; public Vector3 At; public char Kind = 'h'; }  // h a blow, s the floor struck, w a ring

        /// The move's own time, `real` s in: it holds a moment on each blow.
        public float Script(float real) { float t = real; foreach (var h in Hits) if (t > h.T) t = Mathf.Max(h.T, t - h.Stop); return t; }
        public float Real(float t) { float r = t; foreach (var h in Hits) if (h.T < t) r += h.Stop; return r; }
        public float RealLen => Real(Len);
    }

    public static class KusariMocks
    {
        public static V2 XY(Vector3 v) => new V2(v.x, v.y);  // (it looks along x: its right is down the screen)
        static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
        static Vector3 P(float deg, float r, float z) => new Vector3(r * Mathf.Cos(deg * Mathf.Deg2Rad), r * Mathf.Sin(deg * Mathf.Deg2Rad), z);
        static float S(float t, float a, float b) { float u = Mathf.Clamp01((t - a) / (b - a)); return u * u * (3f - 2f * u); }
        static float L(float t, float a, float b) => Mathf.Clamp01((t - a) / (b - a));
        static float Out(float t, float a, float b) { float u = 1f - L(t, a, b); return 1f - u * u * u; }
        static float In(float t, float a, float b) { float u = L(t, a, b); return u * u; }
        static Vector3 Mix(Vector3 a, Vector3 b, float u) => a + (b - a) * u;
        static Vector3 Bez(Vector3 a, Vector3 c, Vector3 b, float u) => a * ((1f - u) * (1f - u)) + c * (2f * u * (1f - u)) + b * (u * u);
        static bool On(float t, float a, float b) => t >= a && t < b;
        static KusariMock.Foe F(string way, float stun = 99f, EnemyType type = EnemyType.Grunt) => new KusariMock.Foe { Way = new ArenaApp.KtClip("h " + way), Stun = stun, Type = type };
        static KusariMock.Foe F(Func<float, Vector3> way, float stun = 99f, EnemyType type = EnemyType.Grunt) => new KusariMock.Foe { Fn = way, Stun = stun, Type = type };
        static KusariMock.Hit H(float t, float x, float y, float size = 1f, float dir = 0f, float reach = 30f, float stop = 0.04f, float shake = 2.5f, float z = 24f, char kind = 'h') => new KusariMock.Hit { T = t, At = V(x, y, z), Size = size, Dir = dir, Reach = reach, Stop = stop, Shake = shake, Kind = kind };

        // The stance: side on and low, the sickle cocked by the ear, the off hand out in front with the weight swinging from it
        const string H0 = "-2 21 36", B0 = "70 48", L0 = "17 -9 28", R0 = "-14 9 0", F0 = "13 -7 0";

        public static KusariMock Of(string id) { var m = Make(id); m.Hits.Sort((a, b) => a.T.CompareTo(b.T)); return m; }
        static KusariMock Make(string id)
        {
            KusariMock m;
            switch (id)
            {
                // ---- The owner's string: Cut, Backhand, Out (the sickle thrown), Slam (the weight) ----
                case "string4":
                    m = new KusariMock
                    {
                        Len = 2.3f, Look = new V2(110f, 0f), Zoom = 3.1f, Sag = 0f, Lag = 0.03f,
                        Body = new ArenaApp.KtClip("h 0 -2 21 36,.14 -2 21 36,.21 -9 21 33,.26 20 14 23,.34 10 -20 26,.42 6 -21 28,.46 2 -21 27,.52 23 -8 25,.56 21 14 34,.64 3 24 44,.70 -14 20 42,.75 6 14 48,.79 25 4 32,.92 26 3 30,.98 26 3 29,1.16 -8 7 54,1.24 -2 5 57,1.33 22 4 22,1.40 21 4 15,1.71 20 5 16,2.01 -2 21 36|b 0 70 48,.14 70 48,.21 130 14,.26 45 0,.34 -70 0,.42 -100 12,.46 -112 6,.52 -10 0,.56 60 18,.64 115 40,.70 140 60,.78 0 0,.98 0 0,1.16 170 40,1.26 170 60,1.34 150 10,1.71 140 10,2.01 70 48|l 0 17 -9 28,.14 17 -9 28,.21 21 -4 28,.29 -8 -17 26,.42 -7 -20 27,.52 14 -17 28,.60 0 -20 25,.70 22 -6 32,.79 -8 -17 25,.98 10 -10 27,1.16 -8 -3 56,1.24 0 -3 58,1.33 25 -2 24,1.40 24 -2 15,1.71 23 -3 16,2.01 17 -9 28|c 0 7,.14 7,.21 9,.29 11,.42 8,.48 10,.56 4,.70 5,.79 11,.98 9,1.06 12,1.19 -1,1.26 -1,1.34 14,1.71 13,2.01 7|n 0 12,.14 12,.21 18,.29 32,.42 20,.48 26,.56 8,.70 -8,.79 36,.98 26,1.06 14,1.18 -24,1.24 -22,1.34 54,1.71 44,2.01 12|w 0 40,.14 40,.21 58,.29 -36,.42 -46,.47 -52,.56 40,.70 62,.79 -40,.98 -36,1.06 30,1.18 -6,1.34 0,1.71 0,2.01 40|s 0 -4,.21 10,.29 -10,.47 -8,.56 10,.70 -8,.79 8,2.01 -4|u 0 0,1.10 0,1.21 14,1.27 13,1.34 0|R 0 -14 9 0,.17 -14 9 0,.23 0 11 5,.28 14 10 0,.44 14 10 0,.55 -10 10 0,.72 -14 10 0,.79 -17 9 0,.98 -14 10 0,1.10 -8 12 0,1.21 -6 9 11,1.34 -15 11 0,1.71 -15 11 0,2.01 -14 9 0|L 0 13 -7 0,.20 13 -7 0,.28 -13 -9 0,.46 -13 -9 0,.50 0 -10 5,.55 15 -8 0,.72 12 -7 5,.79 21 -7 0,.98 19 -8 0,1.10 8 -12 0,1.21 4 -8 12,1.34 16 -11 0,1.71 16 -11 0,2.01 13 -7 0"),
                        Base = t => V(14f * S(t, 0.2f, 0.3f) + 14f * S(t, 0.47f, 0.57f), 0f, 0f),
                        Lit = t => On(t, 0.225f, 0.33f) || On(t, 0.475f, 0.6f) || On(t, 0.77f, 1.15f) ? 1f : 0f, WLit = t => On(t, 1.12f, 1.34f) ? 1f : 0f, Spin = t => 34f * (t - 0.77f),
                    };
                    StringFlight(m, 1.74f);
                    return m;

                // ---- The owner's string: Cut, Backhand, Out (the sickle thrown), Slam (the weight), Chop (a leap onto the crater) ----
                case "string5":
                    m = new KusariMock
                    {
                        Len = 2.6f, Look = new V2(110f, 0f), Zoom = 3.1f, Sag = 0f, Lag = 0.03f,
                        Body = new ArenaApp.KtClip("h 0 -2 21 36,.14 -2 21 36,.21 -9 21 33,.26 20 14 23,.34 10 -20 26,.42 6 -21 28,.46 2 -21 27,.52 23 -8 25,.56 21 14 34,.64 3 24 44,.70 -14 20 42,.75 6 14 48,.79 25 4 32,.92 26 3 30,.98 26 3 29,1.16 -8 7 54,1.24 -2 5 57,1.33 22 4 22,1.40 21 4 15,1.56 -2 14 44,1.66 -4 8 55,1.71 0 7 56,1.77 25 2 15,1.82 24 2 13,2.08 23 2 14,2.37 -2 21 36|b 0 70 48,.14 70 48,.21 130 14,.26 45 0,.34 -70 0,.42 -100 12,.46 -112 6,.52 -10 0,.56 60 18,.64 115 40,.70 140 60,.78 0 0,.98 0 0,1.16 170 40,1.26 170 60,1.34 150 10,1.56 60 90,1.66 0 128,1.71 0 138,1.77 0 -22,1.82 0 -32,2.08 0 -30,2.37 70 48|l 0 17 -9 28,.14 17 -9 28,.21 21 -4 28,.29 -8 -17 26,.42 -7 -20 27,.52 14 -17 28,.60 0 -20 25,.70 22 -6 32,.79 -8 -17 25,.98 10 -10 27,1.16 -8 -3 56,1.24 0 -3 58,1.33 25 -2 24,1.40 24 -2 15,1.54 -8 -17 24,1.66 6 -14 30,1.77 12 -13 19,2.08 12 -14 20,2.37 17 -9 28|c 0 7,.14 7,.21 9,.29 11,.42 8,.48 10,.56 4,.70 5,.79 11,.98 9,1.06 12,1.19 -1,1.26 -1,1.34 14,1.54 13,1.67 1,1.77 13.5,2.08 13,2.37 7|n 0 12,.14 12,.21 18,.29 32,.42 20,.48 26,.56 8,.70 -8,.79 36,.98 26,1.06 14,1.18 -24,1.24 -22,1.34 54,1.54 -14,1.67 -18,1.77 48,2.08 42,2.37 12|w 0 40,.14 40,.21 58,.29 -36,.42 -46,.47 -52,.56 40,.70 62,.79 -40,.98 -36,1.06 30,1.18 -6,1.34 0,1.54 -24,1.67 6,1.77 0,2.08 0,2.37 40|s 0 -4,.21 10,.29 -10,.47 -8,.56 10,.70 -8,.79 8,2.37 -4|u 0 0,1.10 0,1.21 14,1.27 13,1.34 0,1.58 0,1.67 9,1.73 8,1.77 0|R 0 -14 9 0,.17 -14 9 0,.23 0 11 5,.28 14 10 0,.44 14 10 0,.55 -10 10 0,.72 -14 10 0,.79 -17 9 0,.98 -14 10 0,1.10 -8 12 0,1.21 -6 9 11,1.34 -15 11 0,1.54 -17 10 0,1.59 -14 10 0,1.68 -6 9 9,1.77 -14 10 0,2.08 -14 10 0,2.37 -14 9 0|L 0 13 -7 0,.20 13 -7 0,.28 -13 -9 0,.46 -13 -9 0,.50 0 -10 5,.55 15 -8 0,.72 12 -7 5,.79 21 -7 0,.98 19 -8 0,1.10 8 -12 0,1.21 4 -8 12,1.34 16 -11 0,1.54 13 -9 0,1.59 12 -9 0,1.68 8 -8 11,1.77 18 -8 0,2.08 18 -8 0,2.37 13 -7 0"),
                        Base = t => V(14f * S(t, 0.2f, 0.3f) + 14f * S(t, 0.47f, 0.57f) + 74f * S(t, 1.6f, 1.77f), 0f, 0f),
                        Lit = t => On(t, 0.225f, 0.33f) || On(t, 0.475f, 0.6f) || On(t, 0.77f, 1.15f) || On(t, 1.715f, 1.79f) ? 1f : 0f, WLit = t => On(t, 1.12f, 1.34f) ? 1f : 0f, Spin = t => 34f * (t - 0.77f),
                    };
                    StringFlight(m, 1.52f);
                    m.Hits.Add(H(1.77f, 176f, 0f, 62f, 0f, 40f, 0.1f, 8f, 0f, 's'));
                    return m;

                // ---- Fire: Reap and Haul. Low reap, backhand, weight thrown and hauled in, and the sickle through what arrives ----
                case "reap":
                    m = new KusariMock
                    {
                        Len = 2.15f, Look = new V2(125f, 0f), Zoom = 3.4f,
                        Body = new ArenaApp.KtClip("h 0 " + H0 + ",.14 " + H0 + ",.21 -9 21 33,.26 20 14 23,.29 25 -6 21,.34 10 -20 26,.42 6 -21 28,.46 2 -21 27,.52 23 -8 25,.56 21 14 34,.64 3 24 44,.72 -2 22 40,.86 -8 18 34,1.02 -4 18 32,1.14 -2 14 44,1.24 -4 8 55,1.29 0 7 56,1.35 25 2 15,1.4 24 2 13,1.66 23 2 14,1.95 " + H0
                            + "|b 0 " + B0 + ",.14 " + B0 + ",.21 130 14,.26 45 0,.29 0 -5,.34 -70 0,.42 -100 12,.46 -112 6,.52 -10 0,.56 60 18,.64 115 40,.86 128 48,1.14 60 90,1.24 0 128,1.29 0 138,1.35 0 -22,1.4 0 -32,1.66 0 -30,1.95 " + B0
                            + "|l 0 " + L0 + ",.14 " + L0 + ",.21 21 -4 28,.29 -8 -17 26,.42 -7 -20 27,.52 14 -17 28,.6 0 -20 25,.7 -6 -20 26,.78 -15 -15 40,.83 2 -12 52,.88 24 -6 35,.98 25 -6 31,1.02 25 -6 30,1.12 -8 -17 24,1.24 6 -14 30,1.35 12 -13 19,1.66 12 -14 20,1.95 " + L0
                            + "|c 0 7,.14 7,.21 9,.29 11,.42 8,.48 10,.56 4,.7 5,.8 4,.88 10,1.02 9,1.12 13,1.25 1,1.35 13.5,1.66 13,1.95 7|n 0 12,.14 12,.21 18,.29 32,.42 20,.48 26,.56 8,.72 4,.8 -10,.88 36,1.02 30,1.12 -14,1.25 -18,1.35 48,1.66 42,1.95 12"
                            + "|w 0 40,.14 40,.21 58,.29 -36,.42 -46,.47 -52,.56 40,.66 46,.72 20,.8 -48,.88 46,1.02 44,1.12 -24,1.25 6,1.35 0,1.66 0,1.95 40|s 0 -4,.21 10,.29 -10,.47 -8,.56 10,.72 0,.8 -8,.88 0,1.95 -4|u 0 0,1.16 0,1.25 9,1.31 8,1.35 0"
                            + "|R 0 " + R0 + ",.17 " + R0 + ",.23 0 11 5,.28 14 10 0,.44 14 10 0,.55 -10 10 0,.76 -12 10 0,1.02 -14 10 0,1.12 -17 10 0,1.17 -14 10 0,1.26 -6 9 9,1.35 -14 10 0,1.66 -14 10 0,1.95 " + R0
                            + "|L 0 " + F0 + ",.2 " + F0 + ",.28 -13 -9 0,.46 -13 -9 0,.5 0 -10 5,.55 15 -8 0,.78 12 -8 0,.82 14 -8 5,.88 20 -7 0,1.02 20 -7 0,1.12 13 -9 0,1.17 12 -9 0,1.26 8 -8 11,1.35 18 -8 0,1.66 18 -8 0,1.95 " + F0),
                        Base = t => V(14f * S(t, 0.2f, 0.3f) + 14f * S(t, 0.47f, 0.57f) + 22f * S(t, 1.17f, 1.35f), 0f, 0f),
                        Lit = t => On(t, 0.225f, 0.33f) || On(t, 0.475f, 0.6f) || On(t, 1.295f, 1.37f) ? 1f : 0f, WLit = t => On(t, 0.78f, 0.97f) ? 1f : 0f,
                    };
                    m.Foes.Add(F("0 92 -36 0,.28 92 -36 0,.36 98 -48 0,.54 98 -48 0,.66 120 -58 0"));
                    m.Foes.Add(F("0 96 30 0,.27 96 30 0,.35 100 22 0,.55 100 22 0,.68 124 44 0"));
                    m.Foes.Add(F(t => V(Mathf.Lerp(252f, 118f, S(t, 1.0f, 1.16f)), 0f, 9f * Mathf.Sin(MathX.Pi * L(t, 1f, 1.18f))), 0.965f));
                    m.Foes.Add(F("0 262 62 0")); m.Foes.Add(F("0 285 -56 0"));
                    m.Weight = t => t < 0.7f || t > 1.4f ? (Vector3?)null : t < 0.84f ? VLoop(m, t, -90f - 190f * In(t, 0.7f, 0.84f), 14f + 14f * S(t, 0.7f, 0.8f))
                        : t < 0.96f ? Mix(V(8f, -12f, 74f), m.Foes[2].At(t) + V(-14f, 0f, 24f) - m.Base(t), L(t, 0.84f, 0.96f)) + V(0f, 0f, 10f * Mathf.Sin(MathX.Pi * L(t, 0.84f, 0.96f)))
                        : m.Foes[2].At(t) + V(-14f, 0f, 24f) - m.Base(t);
                    m.Hits.Add(H(0.265f, 94f, 28f, 0.8f, -1.6f)); m.Hits.Add(H(0.3f, 94f, -36f, 0.8f, -1.6f)); m.Hits.Add(H(0.515f, 98f, -46f, 0.8f, 1.6f, stop: 0.03f)); m.Hits.Add(H(0.54f, 102f, 22f, 0.8f, 1.6f, stop: 0.03f));
                    m.Hits.Add(H(0.96f, 238f, 0f, 1.1f, 0f, stop: 0.06f, shake: 4f)); m.Hits.Add(H(1.35f, 112f, 0f, 62f, 0f, 34f, 0.1f, 8f, 0f, 's'));
                    return m;

                // ---- Fire: Meteor. The weight does the work and never stops: across, all the way round, up and down ----
                case "meteor":
                    m = new KusariMock
                    {
                        Len = 2.05f, Look = new V2(70f, 0f), Zoom = 3f, Lag = 0.03f, Sag = 0f,
                        Body = new ArenaApp.KtClip("h 0 " + H0 + ",.14 " + H0 + ",.24 6 8 28,.4 4 20 26,.5 2 22 28,.74 0 22 28,.86 -4 18 36,1.0 -8 7 54,1.08 -2 5 57,1.17 22 4 22,1.24 21 4 15,1.55 20 5 16,1.85 " + H0
                            + "|b 0 " + B0 + ",.24 150 30,.4 150 20,.8 150 20,1 170 40,1.1 170 60,1.18 150 10,1.55 140 10,1.85 " + B0
                            + "|l 0 " + L0 + ",.14 " + L0 + ",.23 -12 -20 30,.3 14 -18 30,.36 25 -2 29,.42 16 12 28,.5 12 14 29,.56 25 -4 30,.7 26 0 31,.78 22 8 32,.88 4 6 44,1.0 -8 -3 56,1.08 0 -3 58,1.17 25 -2 24,1.24 24 -2 15,1.55 23 -3 16,1.85 " + L0
                            + "|y 0 0,.47 0,.56 70,.68 250,.78 360,.8 360|c 0 7,.23 11,.34 9,.48 9,.6 11,.78 9,.9 12,1.03 -1,1.1 -1,1.18 14,1.55 13,1.85 7|n 0 12,.23 20,.34 -2,.48 4,.6 -14,.76 -10,.9 14,1.02 -24,1.08 -22,1.18 54,1.55 44,1.85 12"
                            + "|w 0 40,.14 40,.23 -56,.36 20,.42 46,.52 10,.78 20,.9 30,1.02 -6,1.18 0,1.55 0,1.85 40|s 0 -4,.23 -8,.4 8,.6 0,1.85 -4|u 0 0,.94 0,1.05 14,1.11 13,1.18 0"
                            + "|R 0 " + R0 + ",.24 -12 12 0,.48 -8 13 0,.52 -4 13 4,.6 -6 13 0,.66 -4 13 4,.76 -8 13 0,.94 -8 12 0,1.05 -6 9 11,1.18 -15 11 0,1.55 -15 11 0,1.85 " + R0
                            + "|L 0 " + F0 + ",.24 10 -11 0,.48 8 -12 0,.54 6 -12 4,.62 6 -13 0,.7 6 -12 4,.78 8 -12 0,.94 8 -12 0,1.05 4 -8 12,1.18 16 -11 0,1.55 16 -11 0,1.85 " + F0),
                        WLit = t => On(t, 0.24f, 0.8f) || On(t, 1.0f, 1.18f) ? 1f : 0f,
                    };
                    m.Weight = t => t < 0.14f || t > 1.62f ? (Vector3?)null : t < 0.23f ? P(Mathf.Lerp(-40f, -155f, S(t, 0.14f, 0.23f)), Mathf.Lerp(24f, 60f, S(t, 0.14f, 0.23f)), Mathf.Lerp(12f, 34f, S(t, 0.14f, 0.23f)))
                        : t < 0.42f ? P(Mathf.Lerp(-155f, 95f, In(t, 0.21f, 0.4f) * 0.35f + 0.65f * L(t, 0.23f, 0.42f)), Mathf.Lerp(60f, 146f, Out(t, 0.23f, 0.34f)), 28f)
                        : t < 0.8f ? P(95f + 385f * (0.75f * L(t, 0.42f, 0.8f) + 0.25f * S(t, 0.42f, 0.8f)), 146f + 22f * Mathf.Sin(MathX.Pi * L(t, 0.42f, 0.8f)), 28f + 5f * Mathf.Sin(MathX.Tau * L(t, 0.42f, 0.8f)))
                        : t < 1.03f ? Bez(P(120f, 146f, 28f), V(-150f, 90f, 40f), V(-46f, 0f, 128f), Mathf.Lerp(L(t, 0.8f, 1.03f), S(t, 0.8f, 1.03f), 0.4f))
                        : Bez(V(-46f, 0f, 128f), V(90f, 0f, 190f), V(158f, 0f, 7f), In(t, 1.0f, 1.18f) * 0.6f + 0.4f * L(t, 1.03f, 1.18f));
                    Struck(m, m.Weight, V(104f, -92f, 0f), 1f, 0.03f, 1.18f, new[] { 0.23f, 0.42f, 26f, 26f }, new[] { 0.5f, 0.8f, 14f, 22f }, new[] { 1.18f, 0f, 34f, -28f, 44f });
                    Struck(m, m.Weight, V(142f, -4f, 0f), 1f, 0.03f, 1.18f, new[] { 0.23f, 0.42f, 0f, 26f }, new[] { 0.5f, 0.8f, 2f, 16f }, new[] { 1.18f, 0f, 14f, 46f, 50f });
                    Struck(m, m.Weight, V(104f, 88f, 0f), 1f, 0.03f, 99f, new[] { 0.23f, 0.42f, -22f, 16f }, new[] { 0.5f, 0.8f, -20f, 10f });
                    m.Foes.Add(F("0 192 6 0,1.18 188 4 0,1.4 218 6 54,1.64 236 8 0", 1.18f));
                    m.Hits.Add(H(1.18f, 158f, 0f, 88f, 0f, 60f, 0.12f, 11f, 0f, 's'));
                    return m;

                // ---- Fire: Twin Reaper. The sickle is sent out on the chain, ripped home, then both ends go round ----
                case "twin":
                    m = new KusariMock
                    {
                        Len = 1.95f, Look = new V2(60f, 0f), Zoom = 3f, Sag = 0f, Lag = 0.028f,
                        Body = new ArenaApp.KtClip("h 0 " + H0 + ",.14 " + H0 + ",.22 -14 20 42,.27 6 14 48,.31 25 4 32,.44 26 3 30,.5 26 3 29,.58 -6 20 27,.66 2 21 30,.72 10 16 32,.76 4 16 34,.84 2 26 32,1.28 2 26 32,1.36 12 -8 28,1.5 10 -6 28,1.75 " + H0
                            + "|b 0 " + B0 + ",.22 140 60,.3 0 0,.5 0 0,.58 60 20,.72 60 20,.84 90 0,1.28 90 0,1.36 -50 20,1.5 -50 20,1.75 " + B0
                            + "|l 0 " + L0 + ",.22 22 -6 32,.31 -8 -17 25,.5 10 -10 27,.58 -8 -17 25,.72 12 -12 28,.84 2 -26 32,1.28 2 -26 32,1.36 14 8 24,1.5 12 6 24,1.75 " + L0
                            + "|y 0 0,.74 0,.86 80,1.24 660,1.34 720|c 0 7,.22 5,.31 11,.5 9,.58 13,.66 11,.76 12,.86 3,1.2 3,1.34 13,1.5 12,1.75 7|n 0 12,.22 -8,.31 36,.5 26,.58 -12,.66 8,.76 22,.88 2,1.2 2,1.34 28,1.5 24,1.75 12"
                            + "|w 0 40,.22 62,.31 -40,.5 -36,.58 50,.68 20,.76 -30,.86 0,1.28 0,1.36 -20,1.5 -14,1.75 40|s 0 -4,.22 -8,.31 8,.58 0,1.75 -4|u 0 0,.77 0,.9 13,1.16 13,1.32 0"
                            + "|R 0 " + R0 + ",.24 -14 10 0,.31 -17 9 0,.5 -14 10 0,.58 -18 10 0,.74 -10 11 0,.88 -6 6 9,1.2 -6 6 9,1.33 -14 13 0,1.5 -14 13 0,1.75 " + R0
                            + "|L 0 " + F0 + ",.24 12 -7 5,.31 21 -7 0,.5 19 -8 0,.58 14 -9 0,.74 10 -11 0,.88 6 -5 5,1.2 6 -5 5,1.33 13 -13 0,1.5 13 -13 0,1.75 " + F0),
                        Lit = t => On(t, 0.29f, 0.64f) || On(t, 0.82f, 1.27f) ? 1f : 0f, WLit = t => On(t, 0.84f, 1.27f) ? 0.8f : 0f, Spin = t => t < 0.48f ? 34f * (t - 0.29f) : t < 0.68f ? 34f * 0.19f + 46f * (t - 0.48f) : 0f,
                    };
                    Func<float, float> turn = t => -10f + 720f * (0.8f * L(t, 0.8f, 1.28f) + 0.2f * S(t, 0.8f, 1.28f)), wide = t => 128f * Out(t, 0.78f, 0.95f) * (1f - In(t, 1.2f, 1.36f) * 0.85f);
                    m.Sickle = t => On(t, 0.29f, 0.66f) ? V(26f + 196f * Out(t, 0.29f, 0.46f) - 200f * In(t, 0.49f, 0.66f), 4f - 18f * Mathf.Sin(MathX.Pi * L(t, 0.29f, 0.47f)) + 14f * Mathf.Sin(MathX.Pi * L(t, 0.49f, 0.66f)), 28f) : On(t, 0.79f, 1.36f) ? P(turn(t) + 90f, 22f + wide(t), 32f) : (Vector3?)null;
                    m.Weight = t => On(t, 0.79f, 1.36f) ? P(turn(t) - 90f, 22f + wide(t), 28f) : (Vector3?)null;
                    // the line: cast out through it, then each dragged in as the sickle comes home
                    var line = new[] { V(98f, -14f, 0f), V(150f, 8f, 0f), V(206f, -10f, 0f) }; var drag = new[] { 0.605f, 0.565f, 0.51f }; var cast = new[] { 0.325f, 0.36f, 0.42f };
                    for (int i = 0; i < 3; i++)
                    {
                        Vector3 p0 = line[i], p1 = p0 + V(-24f - 14f * i, i == 1 ? 16f : -12f, 0f); float at = drag[i], turned = 0f;
                        m.Hits.Add(H(cast[i], p0.x, p0.y, 0.7f, 0f, 6f, 0.012f, 1.5f)); m.Hits.Add(H(at, p0.x, p0.y, 0.9f, 3.1f, 6f, 0.025f));
                        Struck(m, m.Sickle, p1, 0.8f, 0.015f, 99f, new[] { 0.86f, 1.06f, 20f, 8f }, new[] { 1.08f, 1.28f, 18f, 8f });
                        var after = m.Foes[m.Foes.Count - 1].Fn; m.Foes[m.Foes.Count - 1].Fn = t => t < 0.8f ? Mix(p0, p1, S(t, at, at + 0.12f)) : after(t + turned);
                    }
                    Struck(m, m.Weight, V(40f, 104f, 0f), 0.8f, 0.015f, 99f, new[] { 0.86f, 1.0f, -4f, 16f }, new[] { 1.05f, 1.26f, -8f, 14f }); Struck(m, m.Weight, V(-78f, -62f, 0f), 0.8f, 0.015f, 99f, new[] { 0.9f, 1.1f, -8f, -12f }, new[] { 1.12f, 1.28f, -8f, -10f });
                    return m;

                // ---- Alt: Grinder. The whirl redone as a hammer throw; let go and it's slung where you aim, the pack with it ----
                case "grinder":
                    {
                        const float up = 0.2f, go = 1.546f;  // (let go on its left, three turns on: that sends it ahead)
                        Func<float, float> ang = t => { float a = Mathf.Max(0f, Mathf.Min(t, go) - up); return a < 0.35f ? 14.757f * a * a / 0.7f : 14.757f * (a - 0.175f); };
                        Func<float, float> orb = t => 46f + 104f * Out(t, up, up + 0.4f);
                        m = new KusariMock
                        {
                            Len = 2.35f, Look = new V2(105f, 0f), Zoom = 2.6f, Lag = 0.03f, Sag = 0f,
                            Body = new ArenaApp.KtClip("h 0 " + H0 + ",.1 " + H0 + ",.26 20 7 30,1.5 23 5 31,1.546 25 5 32,1.62 24 8 38,1.7 18 12 40,1.85 4 18 38,2.1 " + H0 + "|b 0 " + B0 + ",.26 155 30,1.6 150 30,1.85 110 50,2.1 " + B0
                                + "|l 0 " + L0 + ",.1 " + L0 + ",.26 24 -4 28,1.5 26 -4 29,1.546 27 -4 31,1.62 26 -8 37,1.7 24 -10 34,1.85 20 -9 30,2.1 " + L0
                                + "|c 0 7,.18 11,.3 10,1.4 8,1.546 10,1.62 9,1.8 9,2.1 7|n 0 12,.18 22,.32 -12,.6 -20,1.5 -24,1.546 -10,1.6 38,1.8 30,2.1 12|w 0 40,.18 -20,.3 0,1.546 0,1.6 30,1.8 30,2.1 40|s 0 -4,.3 0,2.1 -4|u 0 0"
                                + "|R 0 " + R0 + ",.26 6 11 0,1.5 6 11 0,1.6 -16 9 0,1.8 -16 9 0,2.1 " + R0 + "|L 0 " + F0 + ",.26 8 -10 0,1.5 8 -10 0,1.6 20 -8 0,1.8 18 -8 0,2.1 " + F0),
                            WLit = t => On(t, 0.28f, 1.71f) ? 1f : 0f, Yaw = t => t < go ? ang(t) * Mathf.Rad2Deg : Mathf.Lerp(990f, 1080f, Out(t, go, 1.66f)), Treads = t => On(t, 0.3f, go) ? 1f : 0f,
                        };
                        m.Weight = t => t < 0.12f || t > 2.0f ? (Vector3?)null : t < up ? P(-30f * (1f - S(t, 0.12f, up)), Mathf.Lerp(26f, 46f, S(t, 0.12f, up)), Mathf.Lerp(12f, 30f, S(t, 0.12f, up))) : t < go ? P(ang(t) * Mathf.Rad2Deg, orb(t), 30f) : t < 1.71f ? Bez(P(-90f, 150f, 30f), V(150f, -140f, 62f), V(262f, 0f, 6f), L(t, go, 1.71f)) : V(262f, 0f, 6f);
                        Func<float, float, float, float, Func<float, Vector3>> drawn = (a0, r0, a1, r1) => t => { float k = S(t, 0.35f, 1.35f), slung = L(t, go + 0.015f, 1.7f), thrown = L(t, 1.71f, 2.05f); var at = P(Mathf.Lerp(a0, a1, k), Mathf.Lerp(r0, r1, k), 0f); var to = V(238f + 0.4f * r1 * Mathf.Cos(a1), 0.8f * r1 * Mathf.Sin(a1 * Mathf.Deg2Rad), 0f); return Mix(at, to, slung) + V(26f * Out(t, 1.71f, 2.05f), 0.5f * to.y * Out(t, 1.71f, 2.05f), 34f * Mathf.Sin(MathX.Pi * thrown)); };
                        m.Foes.Add(F(drawn(-70f, 165f, -34f, 74f), 0.7f)); m.Foes.Add(F(drawn(-8f, 185f, -4f, 82f), 0.7f)); m.Foes.Add(F(drawn(22f, 150f, 24f, 70f), 0.7f)); m.Foes.Add(F(drawn(64f, 175f, 46f, 88f), 0.7f)); m.Foes.Add(F("0 276 30 0,1.71 276 30 0,1.9 300 44 30,2.08 318 54 0", 1.71f));
                        for (int k = 0; k < 4; k++)  // (each as the chain comes round to it)
                        {
                            float was = 0f;
                            for (float t = 0.4f; t < go; t += 0.002f)
                            {
                                var p = m.Foes[k].At(t); float off = Mathf.Repeat(ang(t) - Mathf.Atan2(p.y, p.x) + MathX.Pi, MathX.Tau) - MathX.Pi;
                                if (was < 0f && off >= 0f && off < 1f) m.Hits.Add(H(t, p.x, p.y, 0.75f, Mathf.Atan2(p.y, p.x) + 1.57f, 6f, 0.008f, 1.2f));
                                was = off;
                            }
                        }
                        m.Hits.Add(H(1.56f, 82f, 0f, 1.1f, 0f, 80f, 0.05f, 4f)); m.Hits.Add(H(1.71f, 262f, 0f, 86f, 0f, 70f, 0.11f, 11f, 0f, 's'));
                        return m;
                    }

                // ---- Alt: Grave Leash. The weight bites, and the chain hauls you through everything to it ----
                case "leash":
                    m = new KusariMock
                    {
                        Len = 1.75f, Look = new V2(180f, 0f), Zoom = 2.7f, Sag = 0f,
                        Body = new ArenaApp.KtClip("h 0 " + H0 + ",.14 " + H0 + ",.3 -8 20 34,.5 -12 20 30,.58 -20 16 28,.7 -18 18 30,.76 8 22 28,.8 24 6 26,.85 12 -18 28,.95 6 -22 30,1.25 6 -22 30,1.55 " + H0
                            + "|b 0 " + B0 + ",.3 130 40,.5 150 10,.7 165 0,.76 80 0,.8 20 0,.85 -70 5,.95 -110 14,1.25 -110 14,1.55 " + B0
                            + "|l 0 " + L0 + ",.14 " + L0 + ",.22 -14 -16 42,.27 2 -12 52,.32 25 -5 36,.44 26 -4 32,.52 18 -5 30,.58 27 -3 32,.7 26 -3 30,.8 4 -16 26,.95 -8 -18 24,1.25 -8 -18 24,1.55 " + L0
                            + "|y 0 0,.8 0,.98 -180,1.3 -180,1.55 -360|c 0 7,.24 5,.32 11,.46 12,.52 13,.6 0,.74 0,.86 13,1.2 12,1.55 7|n 0 12,.24 -10,.32 36,.46 14,.52 -6,.6 70,.72 70,.86 30,.98 20,1.55 12|w 0 40,.24 -46,.32 44,.5 40,.7 50,.8 -10,.86 -36,.98 -40,1.25 -36,1.55 40|s 0 -4,1.55 -4"
                            + "|u 0 0,.53 0,.62 12,.72 13,.84 0|R 0 " + R0 + ",.3 -14 10 0,.52 -14 11 0,.6 -24 6 4,.74 -24 6 4,.85 12 13 0,1.25 12 13 0,1.55 " + R0 + "|L 0 " + F0 + ",.3 19 -8 0,.52 14 -9 0,.6 -20 -6 8,.74 -20 -6 8,.85 -16 -12 0,1.25 -16 -12 0,1.55 " + F0),
                        Base = t => V(352f * (0.35f * L(t, 0.54f, 0.84f) + 0.65f * S(t, 0.53f, 0.88f)) + 14f * Out(t, 0.86f, 1.05f), 0f, 0f), Reach = 74f,
                        Lit = t => On(t, 0.56f, 0.9f) ? 1f : 0f, WLit = t => On(t, 0.24f, 0.44f) ? 1f : 0f,
                    };
                    m.Foes.Add(F("0 300 -20 0,.45 300 -20 0,.5 294 -18 0,.76 294 -18 0,.86 302 -34 0", 0.45f, EnemyType.Brute));
                    m.Foes.Add(F("0 128 30 0,.63 128 30 0,.8 140 56 0")); m.Foes.Add(F("0 196 -36 0,.67 196 -36 0,.84 206 -62 0")); m.Foes.Add(F("0 212 38 0,.69 212 38 0,.86 224 64 0"));
                    m.Weight = t => t < 0.13f || t > 1.0f ? (Vector3?)null : t < 0.28f ? VLoop(m, t, -90f - 190f * In(t, 0.13f, 0.28f), 14f + 14f * S(t, 0.13f, 0.24f)) : t < 0.44f ? Mix(V(8f, -12f, 74f), V(282f, -18f, 30f), L(t, 0.28f, 0.44f)) + V(0f, 0f, 12f * Mathf.Sin(MathX.Pi * L(t, 0.28f, 0.44f))) : t < 0.8f ? m.Foes[0].At(t) + V(-16f, 2f, 30f) - m.Base(t) : Mix(m.Foes[0].At(0.8f) + V(-16f, 2f, 30f) - m.Base(t), V(-10f, 24f, 14f), S(t, 0.8f, 0.98f));
                    m.Hits.Add(H(0.44f, 284f, -18f, 1.1f, 0f, 24f, 0.06f, 4f)); m.Hits.Add(H(0.645f, 128f, 26f, 0.8f, 0f, 26f, 0.02f, 2f)); m.Hits.Add(H(0.69f, 200f, 0f, 0.8f, 0f, 46f, 0.02f, 2f)); m.Hits.Add(H(0.77f, 296f, -16f, 1.7f, -0.6f, 40f, 0.12f, 8f));
                    return m;

                // ---- Alt: Bound Fates. Thrown round the pack, pulled tight; what one feels, they all feel ----
                case "bound":
                    {
                        Vector3 mid = V(176f, 0f, 0f), knot = V(104f, 0f, 0f); const float a0 = -150f;
                        Func<float, float> run = t => a0 + 640f * (0.7f * L(t, 0.36f, 0.74f) + 0.3f * S(t, 0.36f, 0.74f)), rad = t => 82f - 22f * L(t, 0.36f, 0.76f);
                        m = new KusariMock
                        {
                            Len = 2.3f, Look = new V2(112f, 0f), Zoom = 3.4f, Sag = 0f, Lag = 0f, Hot = t => S(t, 0.85f, 0.95f),
                            Body = new ArenaApp.KtClip("h 0 " + H0 + ",.14 " + H0 + ",.3 -8 18 34,.78 2 14 32,.92 -10 16 26,1.2 -6 18 34,1.3 -10 21 34,1.36 20 13 24,1.39 25 -5 22,1.44 11 -20 26,1.7 8 -21 28,2.0 " + H0
                                + "|b 0 " + B0 + ",.9 130 40,1.2 128 40,1.3 130 14,1.36 45 0,1.39 0 -5,1.44 -70 0,1.7 -100 12,2.0 " + B0
                                + "|l 0 " + L0 + ",.14 " + L0 + ",.2 4 -8 56,.25 -6 0 58,.3 -4 -10 57,.36 20 -6 42,.5 22 -10 40,.62 24 2 40,.74 22 -8 38,.8 25 -4 34,.92 -10 -16 24,1.2 -8 -17 26,1.39 -12 -16 24,1.7 -8 -17 25,2.0 " + L0
                                + "|c 0 7,.22 4,.36 8,.74 7,.8 7,.92 14,1.2 11,1.39 11,1.7 9,2.0 7|n 0 12,.22 -8,.36 22,.74 14,.8 22,.92 -20,1.2 -4,1.3 12,1.39 32,1.7 20,2.0 12|w 0 40,.22 -10,.36 26,.5 6,.62 32,.78 40,.92 -30,1.2 10,1.3 56,1.39 -36,1.7 -40,2.0 40|s 0 -4,.92 0,2.0 -4"
                                + "|R 0 " + R0 + ",.8 " + R0 + ",.92 -18 11 0,1.3 -16 10 0,1.38 12 11 0,1.7 12 11 0,2.0 " + R0 + "|L 0 " + F0 + ",.36 18 -8 0,.8 18 -8 0,.92 14 -10 0,1.3 14 -10 0,1.38 -10 -10 0,1.7 -10 -10 0,2.0 " + F0),
                            Lit = t => On(t, 1.31f, 1.45f) ? 1f : 0f, WLit = t => On(t, 0.16f, 0.78f) ? 0.9f : 0f, Base = t => V(16f * S(t, 1.31f, 1.4f), 0f, 0f), Reach = 104f,
                        };
                        m.Weight = t => t < 0.12f ? (Vector3?)null : t < 0.3f ? P(-90f + 420f * In(t, 0.1f, 0.3f), 34f, 66f) : t < 0.36f ? Mix(P(-30f, 34f, 66f), mid + P(a0, 82f, 26f), L(t, 0.3f, 0.36f)) : t < 0.78f ? mid + P(run(t), rad(t), 26f) : Mix(mid + P(run(0.78f), rad(0.78f), 26f), knot + V(-34f, 8f, 18f) - m.Base(t), S(t, 0.78f, 0.92f));
                        m.Path = t =>
                        {
                            if (t < 0.36f) return null;
                            var l = new List<Vector3>(); float pull = S(t, 0.8f, 0.92f), sh = t < 0.78f ? 1f : 1f - 0.52f * pull, end = run(Mathf.Min(t, 0.78f)); var c = Mix(mid, knot, pull) - m.Base(t);
                            for (float a = a0 - 30f; a < end - 4f; a += 9f) l.Add(c + P(a, rad(Mathf.Min(t, 0.78f)) * sh, 26f - 7f * Mathf.Sin((a - a0) * 0.0055f) + (a - a0) * 0.012f));
                            return l;
                        };
                        var spots = new[] { V(150f, -34f, 0f), V(200f, -28f, 0f), V(214f, 22f, 0f), V(166f, 36f, 0f), V(176f, 0f, 0f) }; var ends = new[] { V(-6f, -21f, 0f), V(19f, -13f, 0f), V(22f, 13f, 0f), V(-4f, 21f, 0f), V(-1f, 0f, 0f) };
                        for (int i = 0; i < 5; i++) { int k = i; m.Foes.Add(F(t => Mix(spots[k], knot + ends[k], S(t, 0.8f, 0.92f)) + V(5f * Mathf.Sin(MathX.Pi * L(t, 1.38f, 1.6f)), 0f, 7f * Mathf.Sin(MathX.Pi * L(t, 0.8f, 0.96f))) + V(0.8f * Mathf.Sin(t * 31f + k * 2f) * S(t, 0.95f, 1f), 0.8f * Mathf.Sin(t * 27f + k) * S(t, 0.95f, 1f), 0f))); }
                        m.Hits.Add(H(0.92f, 106f, 0f, 1.5f, 3.1f, 60f, 0.09f, 7f)); m.Hits.Add(H(1.38f, 96f, 0f, 1.2f, -1.5f, 60f, 0.07f, 5f)); m.Hits.Add(H(1.4f, 108f, 0f, 60f, 0f, 60f, 0.02f, 2f, 20f, 'w'));
                        return m;
                    }

                // ---- Alt: Sickle Mill. The sickle spins in place at the cursor on a taut chain, then is ripped home ----
                case "mill":
                    {
                        Vector3 mid = V(186f, 0f, 24f);
                        m = new KusariMock
                        {
                            Len = 2.2f, Look = new V2(112f, 0f), Zoom = 3.4f, Sag = 0f, Reach = 0f,
                            Body = new ArenaApp.KtClip("h 0 " + H0 + ",.14 " + H0 + ",.22 -14 20 42,.27 6 14 50,.31 25 4 34,.4 24 5 30,.5 20 6 29,.7 22 6 30,.9 20 6 29,1.1 22 6 30,1.3 20 6 29,1.38 26 4 30,1.48 -10 20 26,1.56 2 20 34,1.62 -2 22 42,1.75 2 20 46,2.0 " + H0
                                + "|b 0 " + B0 + ",.22 140 60,.3 0 0,1.4 0 0,1.56 80 40,1.62 100 60,1.75 100 80,2.0 " + B0
                                + "|l 0 " + L0 + ",.22 22 -6 32,.31 -8 -17 25,.44 10 -4 28,1.38 12 -4 28,1.48 -8 -17 25,1.75 14 -12 26,2.0 " + L0
                                + "|c 0 7,.22 5,.31 11,.5 12,.9 12.5,1.38 11,1.48 14,1.62 7,2.0 7|n 0 12,.22 -8,.31 36,.46 -14,.7 -18,.9 -15,1.1 -19,1.38 -8,1.48 -22,1.62 2,2.0 12|w 0 40,.22 62,.31 -40,.46 14,1.38 10,1.48 56,1.62 40,2.0 40|s 0 -4,.22 -8,.46 0,2.0 -4"
                                + "|R 0 " + R0 + ",.31 -17 9 0,.46 -14 11 0,1.4 -14 11 0,1.48 -19 11 0,1.75 -14 10 0,2.0 " + R0 + "|L 0 " + F0 + ",.24 12 -7 5,.31 21 -7 0,.46 17 -9 0,1.4 17 -9 0,1.75 13 -8 0,2.0 " + F0),
                            Lit = t => On(t, 0.29f, 1.56f) ? 1f : 0f, Spin = t => t < 0.42f ? 34f * (t - 0.29f) : 4.4f + 30f * (t - 0.42f), Mill = t => S(t, 0.4f, 0.5f) * (1f - S(t, 1.36f, 1.46f)),
                        };
                        m.Sickle = t => On(t, 0.29f, 1.555f) ? (t < 0.42f ? Mix(V(26f, 4f, 30f), mid, Out(t, 0.29f, 0.42f)) : t < 1.4f ? mid + V(2f * Mathf.Sin(t * 23f), 2f * Mathf.Cos(t * 19f), 0f) : Mix(mid, V(18f, 12f, 30f), In(t, 1.4f, 1.555f))) : (Vector3?)null;
                        var spots = new[] { V(140f, -52f, 0f), V(226f, -46f, 0f), V(248f, 26f, 0f), V(176f, 62f, 0f) };
                        for (int i = 0; i < 4; i++) { int k = i; var near = new[] { V(-20f, -22f, 0f), V(20f, -20f, 0f), V(28f, 14f, 0f), V(-6f, 28f, 0f) }[k]; m.Foes.Add(F(t => { var at = Mix(spots[k], V(186f, 0f, 0f) + near, S(t, 0.42f, 0.9f)); float go = S(t, 1.42f, 1.6f); return at + V(-52f * go, near.y * 0.5f * go, 0f) + V(1.6f * Mathf.Sin(t * 60f + k), 1.6f * Mathf.Cos(t * 53f + k * 2f), 0f) * (S(t, 0.55f, 0.6f) * (1f - S(t, 1.35f, 1.45f))); })); }
                        for (int i = 0; i < 7; i++) { float a = 0.52f + 0.125f * i; m.Hits.Add(H(a, 186f + 18f * Mathf.Cos(i * 2.4f), 18f * Mathf.Sin(i * 2.4f), 0.6f, i * 2.4f + 1.5f, 24f, 0.008f, 1.6f)); }
                        m.Hits.Add(H(1.43f, 178f, 0f, 1.3f, 3.14f, 60f, 0.05f, 6f));
                        return m;
                    }

                // ---- Alt: Dragnet. Both ends flung wide round the crowd, and all of it hauled in on the chain ----
                case "dragnet":
                    {
                        Func<float, float, Vector3> end = (t, s) => { float fly = Out(t, 0.31f, 0.47f), haul = S(t, 0.62f, 0.84f); var far = P(s * Mathf.Lerp(64f, 38f, fly), 24f + 226f * fly, 26f + 16f * Mathf.Sin(MathX.Pi * L(t, 0.31f, 0.47f)) - 8f * L(t, 0.47f, 0.6f)); return Mix(far, V(74f, s * 46f, 16f), haul); };
                        m = new KusariMock
                        {
                            Len = 1.9f, Look = new V2(125f, 0f), Zoom = 3f, Sag = 0f, Lag = 0f, Reach = 0f, Net = t => On(t, 0.31f, 1.1f), Bight = t => Mix(Mix(V(60f, 0f, 40f), V(330f, 0f, 30f) + V(0f, 0f, 70f * Mathf.Sin(MathX.Pi * L(t, 0.38f, 0.58f))), S(t, 0.38f, 0.58f)), V(176f, 0f, 24f), S(t, 0.62f, 0.84f)),
                            Body = new ArenaApp.KtClip("h 0 " + H0 + ",.12 " + H0 + ",.24 12 -12 30,.28 10 -13 31,.34 18 22 34,.46 20 21 34,.56 25 6 34,.63 27 5 32,.76 -12 15 25,.86 -13 15 23,1.2 -11 15 24,1.55 " + H0
                                + "|b 0 " + B0 + ",.24 -120 20,.34 60 0,.63 0 0,.76 60 20,1.2 90 40,1.55 " + B0 + "|l 0 " + L0 + ",.12 " + L0 + ",.24 12 12 26,.28 10 13 26,.34 18 -22 34,.46 20 -21 34,.56 25 -6 34,.63 27 -5 32,.76 -12 -15 25,.86 -13 -15 23,1.2 -11 -15 24,1.55 " + L0
                                + "|c 0 7,.24 13,.34 4,.5 6,.63 8,.78 14.5,1.2 14,1.55 7|n 0 12,.24 34,.34 -6,.5 10,.63 30,.76 -26,.86 -22,1.2 -10,1.55 12|w 0 40,.24 0,1.25 0,1.55 40|s 0 -4,.24 0,1.25 0,1.55 -4|u 0 0,.27 0,.35 7,.44 0"
                                + "|R 0 " + R0 + ",.24 -8 11 0,.35 -8 12 5,.45 -4 14 0,.63 -4 14 0,.78 -10 14 0,1.2 -10 14 0,1.55 " + R0 + "|L 0 " + F0 + ",.24 8 -11 0,.35 8 -12 5,.45 14 -12 0,.63 14 -12 0,.78 18 -12 0,1.2 18 -12 0,1.55 " + F0),
                            Lit = t => On(t, 0.31f, 0.66f) ? 1f : 0f, WLit = t => On(t, 0.31f, 0.66f) ? 1f : 0f, Spin = t => 30f * (t - 0.31f),
                        };
                        m.Sickle = t => On(t, 0.31f, 1.15f) ? Mix(end(t, 1f), V(8f, 22f, 28f), S(t, 0.95f, 1.15f)) : (Vector3?)null; m.Weight = t => On(t, 0.31f, 1.15f) ? Mix(end(t, -1f), V(10f, -22f, 14f), S(t, 0.95f, 1.15f)) : (Vector3?)null;
                        var spots = new[] { V(130f, -58f, 0f), V(176f, 8f, 0f), V(140f, 62f, 0f), V(222f, -34f, 0f), V(228f, 44f, 0f) }; var ends = new[] { V(62f, -36f, 0f), V(80f, 2f, 0f), V(64f, 40f, 0f), V(102f, -26f, 0f), V(104f, 30f, 0f) };
                        for (int i = 0; i < 5; i++) { int k = i; m.Foes.Add(F(t => Mix(spots[k], ends[k], S(t, 0.64f + 0.004f * k, 0.84f)) + V(0f, 0f, 12f * Mathf.Sin(MathX.Pi * L(t, 0.65f, 0.87f))), 0.84f)); }
                        m.Hits.Add(H(0.66f, 214f, 0f, 1.1f, 3.14f, 60f, 0.05f, 4f)); m.Hits.Add(H(0.85f, 84f, 0f, 74f, 0f, 70f, 0.1f, 8f, 0f, 's'));
                        return m;
                    }
            }
            throw new Exception("no such move: " + id);
        }

        /// Both ends' ways through the owner's string, and who is struck: the sickle out through a line and back, the weight up and down.
        static void StringFlight(KusariMock m, float home)
        {
            m.Sickle = t => On(t, 0.77f, 1.15f) ? V(26f + 184f * Out(t, 0.77f, 0.94f) - 212f * In(t, 0.97f, 1.15f), 4f - 16f * Mathf.Sin(MathX.Pi * L(t, 0.77f, 0.95f)) + 12f * Mathf.Sin(MathX.Pi * L(t, 0.97f, 1.15f)), 28f + 34f * S(t, 1.0f, 1.15f)) : (Vector3?)null;
            m.Weight = t => t < 0.98f || t > home + 0.16f ? (Vector3?)null : t < 1.19f ? Bez(V(14f, -12f, 14f), V(-90f, -30f, 40f), V(-46f, 0f, 128f), S(t, 0.98f, 1.21f)) : t < 1.34f ? Bez(V(-46f, 0f, 128f), V(90f, 0f, 190f), V(158f, 0f, 7f), In(t, 1.17f, 1.34f) * 0.6f + 0.4f * L(t, 1.19f, 1.34f))
                : t < home ? V(158f, 0f, 7f) - (m.Base(t) - m.Base(1.34f)) : Mix(V(158f, 0f, 7f) - (m.Base(home) - m.Base(1.34f)), V(16f, -14f, 14f), S(t, home, home + 0.16f));
            m.Foes.Add(F("0 92 -36 0,.28 92 -36 0,.36 98 -48 0,.54 98 -48 0,.66 128 -60 0,1.34 128 -60 0,1.54 132 -84 34,1.7 134 -94 0", 1.34f));
            m.Foes.Add(F("0 96 30 0,.27 96 30 0,.35 100 22 0,.55 100 22 0,.68 130 50 0,1.34 130 50 0,1.54 130 74 36,1.7 130 84 0", 1.34f));
            m.Foes.Add(F("0 172 -4 0,1.34 172 -4 0,1.55 178 -14 46,1.76 182 -20 0", 1.34f)); m.Foes.Add(F("0 222 6 0,1.34 222 6 0,1.56 226 14 44,1.77 228 18 0", 1.34f));
            m.Hits.Add(H(0.265f, 94f, 28f, 0.8f, -1.6f)); m.Hits.Add(H(0.3f, 94f, -36f, 0.8f, -1.6f)); m.Hits.Add(H(0.515f, 98f, -46f, 0.8f, 1.6f, stop: 0.03f)); m.Hits.Add(H(0.54f, 102f, 22f, 0.8f, 1.6f, stop: 0.03f));
            m.Hits.Add(H(0.835f, 172f, -4f, 0.8f, 0f, 14f, 0.02f)); m.Hits.Add(H(0.9f, 222f, 6f, 0.9f, 0f, 14f, 0.03f));
            m.Hits.Add(H(1.34f, 186f, 0f, 88f, 0f, 74f, 0.12f, 11f, 0f, 's'));
        }

        /// An enemy each pass of `end` strikes: when it comes by (between the pass's first two times), it's knocked on by the next two. A pass with 5 numbers is a floor blow's: when, 0, x, y, how high.
        static void Struck(KusariMock m, Func<float, Vector3?> end, Vector3 p0, float size, float stop, float stun, params float[][] passes)
        {
            var when = new List<float>(); var by = new List<Vector3>(); var at = p0; float high = 0f, slam = 99f;
            foreach (var q in passes)
            {
                if (q.Length > 4) { when.Add(q[0]); by.Add(V(q[2], q[3], 0f)); slam = q[0]; high = q[4]; continue; }
                float best = 999f, t0 = q[0], a = Mathf.Atan2(at.y, at.x) * Mathf.Rad2Deg;
                for (float t = q[0]; t <= q[1]; t += 0.002f)
                {
                    var e = end(t); if (e == null) continue;
                    float off = Mathf.Abs(Mathf.Repeat(Mathf.Atan2(e.Value.y, e.Value.x) * Mathf.Rad2Deg - a + 180f, 360f) - 180f);
                    if (off < best) { best = off; t0 = t; }
                }
                m.Hits.Add(H(t0, at.x, at.y, size, (a + 90f) * Mathf.Deg2Rad, 6f, stop, 2.5f)); when.Add(t0); by.Add(V(q[2], q[3], 0f)); at += V(q[2], q[3], 0f);
            }
            float up = 0.24f + high * 0.0035f;
            m.Foes.Add(F(t => { var p = p0; for (int i = 0; i < when.Count; i++) p += by[i] * Out(t, when[i], when[i] + (when[i] == slam ? up : 0.16f)); return p + V(0f, 0f, high * Mathf.Sin(MathX.Pi * L(t, slam, slam + up))); }, stun));
        }

        /// A turn beside it, up and down, round its off hand: `deg` 0 ahead, 90 up.
        static Vector3 VLoop(KusariMock m, float t, float deg, float r)
        {
            var hand = V(m.Body.At(6, t, 0f), m.Body.At(7, t, 0f), m.Body.At(8, t, 0f));
            return hand + V(r * Mathf.Cos(deg * Mathf.Deg2Rad), -4f, r * Mathf.Sin(deg * Mathf.Deg2Rad));
        }
    }

    public partial class ArenaApp
    {
        public static KusariMock KsNow;
        public static float KsT, KsReal;
        public static V2 KsHome;
        const float KsSickle = 1.45f, KsWeight = 1.3f;
        readonly float[] ksV = new float[KtN];
        Vector3 ksShR = new Vector3(0f, 11f, 31f), ksShL = new Vector3(0f, -11f, 31f);

        partial void KusariMockOn(Player p, ref bool on) => on |= KsNow != null && p.Weapon.Id == WeaponId.Kusarigama && p.Kit == Kit.Ninja;

        void KsPose(float t, float[] v)
        {
            for (int k = 0; k < KtN; k++)
                v[k] = KsNow.Body.At(k, t, 0f);
            float calm = Mathf.Sin(KsReal * 2.4f);
            v[KtHand + 2] += 0.5f * calm; v[KtLeft + 2] += 0.5f * calm; v[KtCrouch] += 0.35f * calm;
            if (KsNow.Yaw != null)
                v[KtYaw] += KsNow.Yaw(t);
            if (KsNow.Treads != null && KsNow.Treads(t) > 0f)  // (stepping round on the spot)
            {
                v[KtFootR + 2] += 4f * Mathf.Max(0f, Mathf.Sin(t * 26f)); v[KtFootL + 2] += 4f * Mathf.Max(0f, -Mathf.Sin(t * 26f));
            }
        }

        partial void KusariMockPose(Player p, NjBody b)
        {
            bool on = false;
            KusariMockOn(p, ref on);
            if (!on)
                return;
            KsPose(KsT, b.K.Now);
            b.HandL = b.HandR = 1f; b.Legs = 1f;
            if (feel.TryGetValue(p.Id, out var speed))
                speed.GhostN = 0;  // (no copies of it left behind as it's hauled along)
            b.K.Stepped = true; b.K.Legs = 9f; b.K.At = KtClock - 1f; b.K.LegsOn = 1f;
        }

        // the floor's px (from the player's place) and the figure's own frame
        Vector3 KsFig(float[] v, Vector3 px, float u)
        {
            var hips = new Vector3(0f, 0f, KtHips);
            return KtUnturn(v, px / u - hips - new Vector3(0f, 0f, v[KtUp])) + hips;
        }
        static Vector3 KsOut(float[] v, Vector3 fig, float u)
        {
            var d = KtTurn(v, fig - new Vector3(0f, 0f, KtHips));
            return new Vector3(d.x, d.y, d.z + KtHips + v[KtUp]) * u;
        }
        Vector3 KsHand(float[] v, int k) { Vector3 sh = k == KtHand ? ksShR : ksShL; return sh + Vector3.ClampMagnitude(KtV(v, k) - sh, 27f); }

        /// Where the weight is (px from the player), and whether it's off its hand.
        Vector3 KsWeightAt(float t, float[] v, float u, out bool loose)
        {
            var w = KsNow.Weight(t);
            loose = w != null;
            var hand = KsOut(v, KsHand(v, KtLeft), u);
            var hang = hand + new Vector3(3f * Mathf.Sin(KsReal * 3.1f), 2f * Mathf.Sin(KsReal * 2.3f), -17f);
            return w ?? hang;
        }

        /// The blade's middle and tip (px from the player), and its length's way.
        void KsBladeAt(float t, float[] v, float u, out Vector3 root, out Vector3 tip)
        {
            var s = KsNow.Sickle(t);
            if (s != null)
            {
                float a = KsNow.Spin(t);
                Vector3 x = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f), y = new Vector3(-Mathf.Sin(a), Mathf.Cos(a), 0f);
                root = s.Value - x * 6f; tip = s.Value + (x * -5f + y * 19f) * KsSickle;
                return;
            }
            Vector3 hand = KsHand(v, KtHand), way = KtWay(v[KtBlade], v[KtBlade + 1]);
            root = KsOut(v, hand + way * 10f, u);
            tip = KsOut(v, hand + way * 32f, u);
        }

        partial void KusariMockDraw(Player p, ref bool drawn)
        {
            KusariMockOn(p, ref drawn);
            if (!drawn || !WpPose(p.Disp, 1f, "KusariSickle", p))
                return;
            var m = KsNow;
            float t = KsT, u = p.Def.BodyR / 18f * MsHeroU;
            var v = NjOf(p).K.Now;
            if (wpBodies.TryGetValue(p.Id, out var body) && body.R.sqrMagnitude > 1f)
            {
                ksShR = body.R; ksShL = body.L;
            }
            KtAxes(p.Aim, out V2 dir, out V2 side);
            Vector3 hr = KsHand(v, KtHand), hl = KsHand(v, KtLeft);
            var spot = m.Sickle(t);
            Vector3 butt, way = KtWay(v[KtBlade], v[KtBlade + 1]);
            wpHot = m.Lit(t) > 0.4f ? KusariLilac.Mix(Rgba.White, 0.5f).WithAlpha(1f) : default(Rgba);
            if (spot == null)
            {
                // the edge the way it cuts; at rest, hooked forward
                KsPose(t - 0.012f, ksV);
                Vector3 was = KsFig(v, KsOut(ksV, KsHand(ksV, KtHand) + KtWay(ksV[KtBlade], ksV[KtBlade + 1]) * 30f, u), u), cut = hr + way * 30f - was;
                Vector3 edge = Vector3.Lerp(new Vector3(0.9f, -0.3f, 0.1f), cut.normalized, Mathf.Clamp01(cut.magnitude / 4f));
                KsPart("KusariSickle", hr + way * (8f * KsSickle), way, KsRoll(way, edge), KsSickle, u, dir, side);
                butt = hr - way * (9f * KsSickle);
            }
            else
            {
                float a = m.Spin(t);
                Vector3 x = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f), y = new Vector3(-Mathf.Sin(a), Mathf.Cos(a), 0f);
                Vector3 at = KsFig(v, spot.Value, u), fx = KtUnturn(v, x), fy = KtUnturn(v, y);
                KsPart("KusariSickle", at, fx, KsRoll(fx, fy), KsSickle * 1.1f, u, dir, side);
                butt = at - fx * (17f * KsSickle);
            }
            wpHot = default(Rgba);
            KtArm(1, hr, way, u, dir, side);
            Vector3 w = KsFig(v, KsWeightAt(t, v, u, out bool loose), u), pull = (w - hl).normalized;
            KtArm(-1, hl, loose ? pull : NjUp, u, dir, side);
            // the chain: the sickle's end, the off hand, the weight
            ksLine.Clear();
            if (spot == null)
            {
                KsSagged(butt, hl, m.Yaw != null ? 3f : 9f);
                KsLinks(u, dir, side);
            }
            else
            {
                KsSagged(hr, butt, 0f); KsLinks(u, dir, side);
                if (m.Net != null && m.Net(t))  // (a bight between the ends, trailing them)
                {
                    float wide = Mathf.Clamp01((butt - w).magnitude / 60f);
                    ksLine.Clear();
                    Vector3 mid = (butt + w) * 0.5f, back = Vector3.Lerp(mid, KsFig(v, m.Bight(t), u), wide);
                    for (int i = 0; i <= 24; i++)
                    {
                        float f = i / 24f;
                        ksLine.Add(butt * ((1f - f) * (1f - f)) + back * (2f * f * (1f - f)) + w * (f * f));
                    }
                }
                else
                    KsSagged(hr, hl, 7f);
                KsLinks(u, dir, side);
            }
            var path = m.Path?.Invoke(t);
            float ring = 9.5f * KsWeight;
            if (path != null)
            {
                ksLine.Clear(); ksLine.Add(hl);
                foreach (var q in path)
                    ksLine.Add(KsFig(v, q, u));
                ksLine.Add(w);
            }
            else if (loose && m.Lag > 0f)  // (what is further from the hand lags behind the weight's way)
            {
                ksLine.Clear();
                const int n = 14;
                float len = (w - hl).magnitude;
                for (int i = 0; i <= n; i++)
                {
                    float f = (float)i / n * Mathf.Max(0.05f, 1f - ring / Mathf.Max(ring, len));
                    KsPose(t - m.Lag * 4f * f * (1f - f), ksV);
                    Vector3 then = KsFig(v, KsWeightAt(t - m.Lag * 4f * f * (1f - f), ksV, u, out _), u);
                    ksLine.Add(hl + (then - hl) * f);
                }
            }
            else
                KsSagged(hl, w - pull * ring, loose ? 0f : 0.5f);
            KsLinks(u, dir, side);
            wpHot = KusariLilac.WithAlpha(m.WLit(t) > 0.3f ? 1f : 0.3f);
            KsPart("KusariWeight", w, -(ksLine.Count > 1 ? (w - ksLine[ksLine.Count - 2]).normalized : pull), KsReal * 9f * (loose ? 1f : 0f), KsWeight, u, dir, side);
            wpHot = default(Rgba);
            if (!loose)
                GlowDisc(p.Disp, 1f, KusariLilac, 0f);
            WpDone();
            WpFlush();
        }

        static float KsRoll(Vector3 x, Vector3 edge)
        {
            Vector3 y = Vector3.Cross(Vector3.forward, x);
            y = y.sqrMagnitude < 1e-4f ? Vector3.up : y.normalized;
            Vector3 z = Vector3.Cross(x, y);
            return Mathf.Atan2(Vector3.Dot(edge, z), Vector3.Dot(edge, y));
        }

        void KsPart(string part, Vector3 at, Vector3 x, float roll, float size, float u, V2 dir, V2 side)
        {
            var hot = wpHot;
            KtPart(part, at, x, roll, 1f, u, dir, side, size);
            wpHot = hot;
        }

        readonly List<Vector3> ksLine = new List<Vector3>();
        void KsSagged(Vector3 a, Vector3 b, float sag)
        {
            ksLine.Clear();
            for (int i = 0; i <= 8; i++)
            {
                float f = i / 8f;
                ksLine.Add(a + (b - a) * f - new Vector3(0f, 0f, sag * 4f * f * (1f - f)));
            }
        }

        /// The links along ksLine, every other one on its side.
        void KsLinks(float u, V2 dir, V2 side)
        {
            const float link = 7.4f;
            float whole = 0f, hot = KsNow.Hot(KsT);
            for (int i = 1; i < ksLine.Count; i++)
                whole += (ksLine[i] - ksLine[i - 1]).magnitude;
            int n = Mathf.Clamp(Mathf.RoundToInt(whole / link), 1, 170), at = 1;
            float step = whole / n, gone = 0f;
            for (int i = 0; i < n; i++)
            {
                float want = (i + 0.5f) * step;
                while (at < ksLine.Count - 1 && gone + (ksLine[at] - ksLine[at - 1]).magnitude < want)
                {
                    gone += (ksLine[at] - ksLine[at - 1]).magnitude;
                    at++;
                }
                Vector3 a = ksLine[at - 1], d = ksLine[at] - a;
                float len = Mathf.Max(0.01f, d.magnitude);
                if (hot > 0.02f)
                    wpHot = KusariLilac.WithAlpha(0.55f * hot);
                KtPart("ChainLink", a + d * ((want - gone) / len), d / len, i % 2 * 1.57f, step / 6.4f / 1.15f, u, dir, side, 1.15f);
            }
            wpHot = default(Rgba);
        }

        // --- The ink and the blows -----------------------------------------------------------------------------------------------

        const float KsLife = 0.17f;
        static readonly Rgba KsDeep = new Rgba(0.3f, 0.24f, 0.62f), KsHot = new Rgba(0.93f, 0.91f, 1f);
        readonly List<KtPath> ksPath = new List<KtPath>();
        readonly List<KnTrail> ksTail = new List<KnTrail>();

        partial void KusariMockFx(bool glow)
        {
            if (KsNow == null || !game.Players.Values.Any(q => q.Weapon.Id == WeaponId.Kusarigama))
                return;
            var p = game.Players.Values.First(q => q.Weapon.Id == WeaponId.Kusarigama);
            var m = KsNow;
            float u = p.Def.BodyR / 18f * MsHeroU, now = KtClock;
            KtAxes(p.Aim, out V2 dir, out V2 side);
            // both ends' ways of the last moments, from the script itself
            ksPath.Clear(); ksTail.Clear();
            const float dt = 1f / 900f;
            for (int i = Mathf.CeilToInt(KsLife / dt); i >= 0; i--)
            {
                float t = m.Script(KsReal - i * dt), age = i * dt;
                if (KsReal - age < 0f)
                    continue;
                KsPose(t, ksV);
                Vector3 at = m.Base(t);
                float lit = m.Lit(t);
                if (lit > 0f || ksPath.Count > 0)
                {
                    KsBladeAt(t, ksV, u, out Vector3 root, out Vector3 tip);
                    bool out_ = m.Sickle(t) != null;
                    Vector3 far = tip;
                    if (!out_ && m.Reach > 0f)
                    {
                        Vector3 d = tip - new Vector3(0f, 0f, 30f * u);  // (longer the flatter it goes)
                        float len = Mathf.Max(1f, d.magnitude), flat = new Vector2(d.x, d.y).magnitude / len;
                        far = tip + d * (Mathf.Max(len, Mathf.Lerp(len * 1.15f, m.Reach, flat * flat)) / len - 1f);
                        root = Vector3.Lerp(root, far, 0.25f);
                    }
                    if (i > 0 && ksPath.Count > 0 && lit == ksPath[ksPath.Count - 1].E && (KsArena(far + at, dir, side) - ksPath[ksPath.Count - 1].Tip).sqrMagnitude < 12f)
                        lit = -1f;  // (hardly moved)
                    if (lit >= 0f)
                        ksPath.Add(new KtPath { In = KsArena(root + at, dir, side), Tip = KsArena(far + at, dir, side), T = now - age, E = lit });
                }
                float wl = m.WLit(t);
                if ((wl > 0f || ksTail.Count > 0) && (i % 3 == 0 || i == 0))
                    ksTail.Add(new KnTrail { At = KsArena(KsWeightAt(t, ksV, u, out _) + at, dir, side), T = now - age, E = wl });
            }
            if (ksPath.Count > 1)
            {
                EfBegin(p.Disp);
                KsInk(glow);
                EfEnd();
            }
            if (ksTail.Count > 1)
            {
                EfBegin(p.Disp);
                KsTailInk(glow);
                EfEnd();
            }
            float mill = m.Mill == null ? 0f : m.Mill(KsT);
            if (mill > 0.02f)
                KsMill(KsArena(m.Sickle(KsT) ?? Vector3.zero, dir, side), mill, glow);
            foreach (var h in m.Hits)
            {
                float a = KsReal - m.Real(h.T);
                if (KsT < h.T || a < 0f || a > 1.4f)
                    continue;
                Vector3 at = KsArena(h.At, dir, side);
                float way = (dir * Mathf.Cos(h.Dir) + side * Mathf.Sin(h.Dir)).Angle;
                EfBegin(new V2(at.x, at.y), Mathf.Max(6f, at.z));
                if (h.Kind == 'h')
                    KsHit(at, way, h.Size, a, (int)(h.T * 977f), glow);
                else if (h.Kind == 's')
                    KsSlam(new V2(at.x, at.y), h.Size, a, (int)(h.T * 977f), glow);
                else
                    KsPulse(at, h.Size, a, glow);
                EfEnd();
            }
        }

        static Vector3 KsArena(Vector3 px, V2 dir, V2 side) => new Vector3(KsHome.X + dir.X * px.x + side.X * px.y, KsHome.Y + dir.Y * px.x + side.Y * px.y, Mathf.Max(1.5f, px.z));

        /// The sickle's stroke: a loaded brush, its hairs parting as it dries, bright along its edge.
        void KsInk(bool glow)
        {
            const int hairs = 9;
            for (int i = 1; i < ksPath.Count; i++)
            {
                KtPath p = ksPath[i - 1], q = ksPath[i];
                float a = p.E * Mathf.Clamp01(1f - (KtClock - p.T) / KsLife), c = q.E * Mathf.Clamp01(1f - (KtClock - q.T) / KsLife);
                if (a + c < 0.01f || (q.Tip - p.Tip).sqrMagnitude < 0.01f)
                    continue;
                KtSlice(p, q);
                if (!glow)
                {
                    for (int k = 0; k < hairs; k++)
                    {
                        float f = (float)k / hairs, dry = Hash01(k * 7.31f) * 0.4f + 0.5f * (1f - f), pa = Mathf.Clamp01((a - dry) * 4f), qa = Mathf.Clamp01((c - dry) * 4f);
                        if (pa + qa < 0.02f)
                            continue;
                        float u0 = 0.3f + 0.7f * f, u1 = 0.3f + 0.7f * (k + 1.06f) / hairs;
                        Rgba col = KsDeep.Mix(KusariLilac, f * f);
                        TmStrip(Vector3.Lerp(p.In, p.Tip, u0), Vector3.Lerp(q.In, q.Tip, u0), Vector3.Lerp(q.In, q.Tip, u1), Vector3.Lerp(p.In, p.Tip, u1), col.WithAlpha(0.8f * pa), col.WithAlpha(0.8f * qa), col.WithAlpha(0.8f * qa), col.WithAlpha(0.8f * pa));
                    }
                    TmStrip(Vector3.Lerp(p.In, p.Tip, 0.93f), Vector3.Lerp(q.In, q.Tip, 0.93f), q.Tip, p.Tip, KsHot.WithAlpha(a), KsHot.WithAlpha(c), KsHot.WithAlpha(c), KsHot.WithAlpha(a));
                }
                else
                    TmStrip(Vector3.Lerp(p.In, p.Tip, 0.6f), Vector3.Lerp(q.In, q.Tip, 0.6f), q.Tip, p.Tip, KusariLilac.WithAlpha(0f), KusariLilac.WithAlpha(0f), KusariLilac.WithAlpha(0.4f * c), KusariLilac.WithAlpha(0.4f * a));
            }
        }

        /// The weight's: a comet's tail.
        void KsTailInk(bool glow)
        {
            knSmooth.Clear();
            for (int i = 0; i < ksTail.Count; i += 2)
                knSmooth.Add(ksTail[i]);
            if (knSmooth[knSmooth.Count - 1].T != ksTail[ksTail.Count - 1].T)
                knSmooth.Add(ksTail[ksTail.Count - 1]);
            if (glow)
                KnStrip(30f, KusariLilac, 0.3f, KsLife);
            else
            {
                KnStrip(19f, KsDeep, 0.7f, KsLife);
                KnStrip(11f, KusariLilac, 0.85f, KsLife);
                KnStrip(3.6f, KsHot, 1f, KsLife);
            }
        }

        /// The sickle grinding on the spot: rings of ink running in to it.
        void KsMill(Vector3 at, float on, bool glow)
        {
            V2 c = new V2(at.x, at.y);
            EfBegin(c, at.z);
            if (glow)
                EfPuff(c, at.z, 44f, KusariLilac.WithAlpha(0.35f * on));
            else
            {
                EfDown();
                Circle(c, 40f, new Rgba(0.05f, 0.04f, 0.12f, 0.4f * on), 30);
                for (int i = 0; i < 3; i++)
                {
                    float f = 1f - Mathf.Repeat(KsReal * 1.7f + i / 3f, 1f);
                    for (int k = 0; k < 3; k++)
                        Arc(c, 22f + 72f * f, 2.6f * f + 0.8f, KusariLilac.WithAlpha(0.7f * on * f * (1f - f) * 3f), 14, KsReal * 9f + k * 2.1f + f * 2f, 1.3f);
                }
                EfUp();
                for (int i = 0; i < 3; i++)
                    EfHoop(c, at.z - 6f + 6f * i, 27f + 3f * i, 2.4f, (i == 1 ? KsHot : KusariLilac).WithAlpha(0.8f * on), 18, KsReal * 26f + i * 2f, 2.6f);
            }
            EfEnd();
        }

        /// A blow: a white core, spikes the way it went, ink flung on.
        void KsHit(Vector3 at, float dir, float k, float a, int seed, bool glow)
        {
            float life = 0.2f + 0.08f * k, u = a / life;
            V2 c = new V2(at.x, at.y);
            Vector3 way = new Vector3(Mathf.Cos(dir), Mathf.Sin(dir), 0f), across = new Vector3(-way.y, way.x, 0f), up = Vector3.forward;
            if (a < 0.55f && !glow)  // ink, falling
                for (int i = 0; i < 9; i++)
                {
                    float sp = 60f + 130f * Mathf.Abs(EfNoise(seed + i * 3)), z = at.z + (70f + 60f * EfNoise(seed + i * 5)) * a - 420f * a * a;
                    if (z < 1f)
                        continue;
                    V2 q = c + V2.FromAngle(dir + 0.9f * EfNoise(seed + i * 7)) * (sp * a * k);
                    EfBall(q, z, (1.4f + 1.5f * Mathf.Abs(EfNoise(seed + i * 11))) * Mathf.Sqrt(k) * (1f - a / 0.6f), KusariLilac.Mix(KsDeep, 0.3f).WithAlpha(1f), 7);
                }
            if (u >= 1f)
                return;
            float fade = (1f - u) * (1f - u), grow = KnUp(u * 1.4f);
            if (glow)
            {
                EfPuff(c, at.z, (15f + 24f * grow) * k, KusariLilac.WithAlpha(0.55f * fade));
                return;
            }
            EfPuff(c, at.z, (12f - 6f * u) * k, KsHot.WithAlpha(0.95f * fade));
            for (int i = 0; i < 8; i++)
            {
                float g = i * MathX.Tau / 8f + EfNoise(seed + i), w = 0.5f + 0.5f * EfNoise(seed + i * 3);
                Vector3 d = (way * (1.1f + 0.4f * EfNoise(seed + i * 7)) + (across * Mathf.Cos(g) + up * Mathf.Sin(g)) * w * 1.2f).normalized;
                float l0 = (5f + 28f * grow) * k, l1 = l0 + (18f + 8f * EfNoise(seed + i * 13)) * k * (1f - u);
                Vector3 p = at + d * l0, q = at + d * l1;
                if (p.z > 0f && q.z > 0f)
                    EfBar(p, q, 3.2f * k * (1f - u), 0.4f, KsHot.WithAlpha(fade), KusariLilac.WithAlpha(fade));
            }
        }

        /// The floor struck: cracks inked into it, a wave standing on it, slabs and dust.
        void KsSlam(V2 at, float r, float a, int seed, bool glow)
        {
            float u = Mathf.Clamp01(a / 0.36f), grow = KnUp(u), fade = 1f - u, cool = Mathf.Clamp01(1f - (a - 0.5f) / 0.8f);
            if (glow)
            {
                EfPuff(at, 6f, r * (0.35f + 0.4f * grow), KusariLilac.WithAlpha(0.7f * fade * fade));
                EfWave(at, r * grow, 24f * fade + 4f, KusariLilac.WithAlpha(0.45f * fade));
                return;
            }
            EfDown();
            Circle(at, r * 0.4f * KnUp(a / 0.08f), new Rgba(0.03f, 0.02f, 0.07f, 0.55f * cool), 28);
            for (int i = 0; i < 9; i++)
            {
                float g = i * MathX.Tau / 9f + 0.3f * EfNoise(seed + i), len = r * (0.75f + 0.25f * EfNoise(seed + i * 5)) * KnUp(a / 0.1f);
                V2 was = at;
                for (int k = 1; k <= 4; k++)
                {
                    V2 q = at + V2.FromAngle(g + 0.16f * EfNoise(seed + i * 9 + k)) * (len * k / 4f);
                    Line(was, q, 4.4f - 0.9f * k, new Rgba(0.03f, 0.02f, 0.07f, 0.85f * cool));
                    if (a < 0.5f)
                        Line(was, q, 1.8f - 0.35f * k, KusariLilac.WithAlpha(1f - a / 0.5f));
                    was = q;
                }
            }
            EfUp();
            if (u < 1f)
            {
                EfWave(at, r * grow, 26f * fade + 5f, KusariLilac.WithAlpha(0.9f * fade));
                EfWave(at, r * grow * 0.97f, 11f * fade + 3f, KsHot.WithAlpha(fade));
            }
            for (int i = 0; i < 10; i++)
            {
                float g = i * MathX.Tau / 10f + 0.4f * EfNoise(seed + i * 5), v = Mathf.Clamp01(a / 0.75f);
                if (v < 1f)
                    EfPuff(at + V2.FromAngle(g) * (r * (0.35f + 0.6f * KnUp(v))), 5f + 13f * v, r * (0.12f + 0.13f * v), new Rgba(0.5f, 0.5f, 0.6f, 0.28f * (1f - v)));
            }
            for (int i = 0; i < 12; i++)
            {
                float g = i * MathX.Tau / 12f + 0.4f * EfNoise(seed + i * 7), sp = 0.75f + 0.35f * EfNoise(seed + i * 11), z = (150f * a - 330f * a * a) * (0.8f + 0.35f * EfNoise(seed + i * 17)) * Mathf.Min(1.3f, r / 80f);
                if (z < 0f || a > 0.7f)
                    continue;
                EfUp(z + 3f);
                EfRock(at + V2.FromAngle(g) * (r * (0.2f + 1.3f * a) * sp), 2.6f + 1.8f * sp, seed + i, new Rgba(0.09f, 0.1f, 0.14f), new Rgba(0.27f, 0.28f, 0.37f), new Rgba(0.55f, 0.56f, 0.7f), KusariLilac.WithAlpha(0.6f), 1f);
            }
        }

        /// One tied enemy's hurt running round the rest.
        void KsPulse(Vector3 at, float r, float a, bool glow)
        {
            float u = a / 0.4f;
            if (u >= 1f)
                return;
            V2 c = new V2(at.x, at.y);
            if (glow)
            {
                EfPuff(c, at.z, r * (0.6f + 0.6f * u), KusariLilac.WithAlpha(0.6f * (1f - u)));
                return;
            }
            for (int i = 0; i < 3; i++)
                EfHoop(c, 12f + 11f * i, r * (0.55f + 0.55f * KnUp(u - 0.05f * i)), 3.4f * (1f - u), (i == 1 ? KsHot : KusariLilac).WithAlpha(1f - u), 30);
        }
    }
}
