using System; using System.Collections.Generic; using System.IO; using System.Linq; using System.Reflection; using Arena; using UnityEngine;
// HAMMERCLIP=<id>[,<every>[,<from>,<to>]] (GPU=1 VIEW=3d; hammermock.sh runs it): a move of the Warhammer's rework acted out by the real figure, hammer and enemies in the real arena
// (HammerMock below). A mockup: nothing is played by the game's rules, no damage is dealt; Docs/WarhammerRework.md says what each is. hammermock.sh compiles copies of a few of the
// game's files that ask this one first, so the game itself has nothing of it.
static partial class Shot {
  static bool HammerClip(string name, Action frame) {
    var env = Environment.GetEnvironmentVariable("HAMMERCLIP"); if (env == null) return false;
    var inv = System.Globalization.CultureInfo.InvariantCulture; Func<string, string, string> var_ = (k, no) => Environment.GetEnvironmentVariable(k) ?? no;
    var q = env.Split(','); int every = q.Length > 1 ? int.Parse(q[1]) : 1; const BindingFlags inst = BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance;
    var g = host.Game; g.Bot = false; g.Enemies.Clear(); g.Bullets.Clear(); g.Zones.Clear(); g.Orbs.Clear(); g.Coins.Clear(); g.Loots.Clear(); g.Patches.Clear(); g.Props.Clear(); g.Minions.Clear(); g.Effects.Clear();
    g.RoomsUp = false; g.Layout = LayoutId.Open; g.LayoutAge = 5f; typeof(Game).GetField("rng", inst).SetValue(g, new System.Random(4));
    var m = HammerMocks.Of(q[0]); V2 home = new V2(620f, 640f); foreach (var o in g.Players.Values.Where(p => p != me)) o.Pos = o.Disp = new V2(150f, 820f);
    me.Kit = Kit.Knight; me.Role = Role.Tank; foreach (var pl in g.Players.Values) pl.Stats = new Stats(); me.Def = Defs.Get(Role.Tank); me.Weapon = Defs.WeaponOf(WeaponId.Warhammer); me.MaxHp = me.Hp = 500f; me.Pos = me.Disp = home; me.Aim = 0f;
    foreach (var sl in me.Slots) sl.Id = AbilityId.None;
    var foes = new List<Enemy>(); Func<EnemyType, V2, Enemy> put = (type, at) => { var e = (Enemy)typeof(Game).GetMethod("SpawnEnemyAt", inst).Invoke(g, new object[] { type, at, 0f, 0, false }); e.SpawnT = 0f; e.Spawning = false; e.Pos = e.Disp = at; e.Speed = 0f; e.Hp = e.MaxHp = 1e6f; return e; };
    foreach (var f in m.Foes) foes.Add(put(f.Type, home + HammerMocks.XY(f.At(0f)))); var far = put(EnemyType.Brute, new V2(1500f, 80f));
    float zoom = float.Parse(var_("HMZOOM", m.Zoom.ToString(inv)), inv); int len = q.Length > 3 ? int.Parse(q[3]) : Mathf.RoundToInt(m.RealLen * 60f), from = q.Length > 2 ? int.Parse(q[2]) : 0, n = 0;
    var steps = new List<string>(); var set = new Action<string, object>((k, v) => typeof(ArenaApp).GetField(k, f2).SetValue(app, v)); Input.mousePosition = new Vector3(1275f, 5f, 0f);
    var rattle = typeof(ArenaApp).GetMethod("Rattle", f2); float was = -1f;
    ArenaApp.HkHome = home; ArenaApp.HkNow = m;
    for (int i = -30; i < len; i++) {
      float real = Mathf.Max(0f, i / 60f), t = m.Script(real); ArenaApp.HkT = t; ArenaApp.HkReal = real;
      g.State = MatchState.Fighting; me.Hp = me.MaxHp; me.FireCd = 1f; g.Orbs.Clear(); g.Coins.Clear(); g.Loots.Clear(); g.Bullets.Clear(); g.Effects.Clear();
      foreach (var id in g.Enemies.Keys.ToList()) if (!foes.Contains(g.Enemies[id]) && g.Enemies[id] != far) g.Enemies.Remove(id);
      HostInput = () => new PlayerInput { AimAt = me.Pos + new V2(220f, 0f) }; me.Pos = me.Disp = home + HammerMocks.XY(m.Base(t));
      me.InvulnT = 9f; foreach (var e in foes) e.Pos = e.Disp = new V2(1500f, 820f);  // (out of its way while the game plays its frame)
      // the shake through ClipFeel.cs, by the numbers the game would use (the hit-stop is Script's)
      if (i > 0) { foreach (var v in m.Hits) if (m.Real(v.T) > was && m.Real(v.T) <= real && v.Shake > 0f) rattle.Invoke(app, new object[] { v.Shake, 0.22f }); foreach (var v in m.Slams) if (m.Real(v.T) > was && m.Real(v.T) <= real && v.Shake > 0f) rattle.Invoke(app, new object[] { v.Shake, 0.22f }); was = real; }
      Step(host); me.InvulnT = 0f; me.Flash = 0f; me.Pos = me.Disp = home + HammerMocks.XY(m.Base(t)); me.Aim = 0f; far.Pos = far.Disp = new V2(1500f, 80f); far.FireT = 99f;
      for (int k = 0; k < foes.Count; k++) {
        var e = foes[k]; var f = m.Foes[k]; var at = f.At(t); e.Pos = e.Disp = home + HammerMocks.XY(at); e.Hp = e.MaxHp; e.FireT = 99f; e.FrozenT = e.FrostChillT = e.IceT = e.SlowT = 0f; e.StunT = f.Stunned(t) ? 0.2f : 0f; e.Flash = 0f;
        ArenaApp.HkLifts[e.Id] = at.z; e.AirFrom = 0f; e.AirMax = 0.6f; e.AirT = at.z > 3f ? 0.3f : 0f;
        foreach (float b in f.Struck) if (t >= b && real - m.Real(b) < 0.09f) e.Flash = 0.1f;
      }
      Time.time += 1f / 60f; Time.unscaledTime += 1f / 60f; Time.deltaTime = Time.unscaledDeltaTime = 1f / 60f; Time.frameCount++;
      var lean = (V2)typeof(ArenaApp).GetField("tdLean", f2).GetValue(app); set("camZoom", zoom); set("camFocus", home + m.Look - new V2(lean.X, -lean.Y)); set("trauma", 0f);
      if (i >= from && (i - from) % every == 0) { GpuRecord(name + "-" + n++.ToString("0000"), true, frame); steps.Add(var_("HMLABEL", "0") == "1" ? t.ToString("0.00") : ""); }
      else { Graphics.Card = (a, x, y, z) => { }; frame(); Graphics.Card = null; }
      GL.Tris.Clear(); GUI.Log.Clear();
    }
    File.WriteAllLines(name + ".steps", steps); Console.Error.WriteLine("{0} frames", n); Environment.Exit(0); return true;
  }
}

namespace Arena
{
    /// A move of the mockup. Body: a clip of KnightMoves.cs's (h both hands, b the way the hammer points: round, up; g how much of the handle is behind them; E turned about itself, 90: its
    /// face down; the chest, the feet and the whole body), with the weapon to itself. Everything else in px from where it began: x ahead, y to its right, z up.
    public sealed class HammerMock
    {
        public string Body;
        public float Len, Zoom = 3f;
        public V2 Look = new V2(80f, -14f);
        public Func<float, Vector3> Base = t => Vector3.zero;
        public List<Foe> Foes = new List<Foe>(); public List<Hit> Hits = new List<Hit>(); public List<Slam> Slams = new List<Slam>(); public List<Ball> Balls = new List<Ball>();
        public Action<ArenaApp, bool> Fx = (a, glow) => { };

        public sealed class Foe
        {
            public EnemyType Type = EnemyType.Grunt; public Vector3 Stand; internal ArenaApp.KtClip Way; public List<Blow> Blows = new List<Blow>(); public List<float> Struck = new List<float>();
            public float StunFrom = 99f, StunTo = 99f;
            public Vector3 At(float t)
            {
                Vector3 p = Way != null ? new Vector3(Way.At(0, t, 0f), Way.At(1, t, 0f), Way.At(2, t, 0f)) : Stand; float up = 0f;
                foreach (var b in Blows) if (t > b.T) { float u = Mathf.Clamp01((t - b.T) / b.Dur), o = 1f - (1f - u) * (1f - u); p += b.Go * o; up = Mathf.Max(up, b.Up * Mathf.Sin(MathX.Pi * u)); }
                p.z += up; return p;
            }
            public bool Stunned(float t) => t >= StunFrom && t < StunTo;
        }
        public struct Blow { public float T, Dur, Up; public Vector3 Go; }
        public sealed class Hit { public float T, Size = 1f, Dir, Stop = 0.03f, Shake = 2.5f; public Vector3 At; }
        /// The floor struck: R its circle; Power 0 to 1; Line: how far a split runs ahead of it.
        public sealed class Slam { public float T, R, Power = 1f, Shake = 8f, Stop = 0.08f, Line; public Vector3 At; }
        public sealed class Ball { public float From, To; public Vector3 A, B; }  // an enemy shot, stopped at B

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
        /// Everyone within `r` of a slam thrown out from it.
        public void Throw(float t, Vector3 at, float r, float push, float up, float dur = 0.5f, Vector3 drift = default(Vector3))
        {
            foreach (var f in Foes)
            {
                Vector3 d = f.At(t) - at; if (d.z > 14f) continue; d.z = 0f; float l = Mathf.Max(1f, d.magnitude); if (l > r + 12f) continue;
                float near = 1f - 0.45f * l / (r + 12f); Knock(f, t + 0.04f * l / r + 0.002f, d / l * (push * near) + drift, up * near, dur * (0.75f + 0.25f * near));
            }
        }
    }

    public static class HammerMocks
    {
        public static V2 XY(Vector3 v) => new V2(v.x, v.y);  // (it looks along x: its right is down the screen)
        static Vector3 V(float x, float y, float z = 0f) => new Vector3(x, y, z);
        static float S(float t, float a, float b) { float u = Mathf.Clamp01((t - a) / (b - a)); return u * u * (3f - 2f * u); }
        static float L(float t, float a, float b) => Mathf.Clamp01((t - a) / (b - a));
        static string N(float f) => f.ToString("0.###", System.Globalization.CultureInfo.InvariantCulture);
        static string K(float t, params float[] v) => "," + N(t) + " " + string.Join(" ", v.Select(N));
        static HammerMock.Hit H(float t, float x, float y, float size = 1f, float dir = 0f, float stop = 0.04f, float shake = 3f, float z = 24f) => new HammerMock.Hit { T = t, At = V(x, y, z), Size = size, Dir = dir, Stop = stop, Shake = shake };
        static void Stand(HammerMock m, params float[] xy) { for (int i = 0; i < xy.Length; i += 2) m.Foes.Add(new HammerMock.Foe { Stand = V(xy[i], xy[i + 1]) }); }
        static HammerMock.Foe Way(HammerMock m, string s) { var f = new HammerMock.Foe { Way = new ArenaApp.KtClip("h " + s) }; m.Foes.Add(f); return f; }

        // At the ready: across the body, its head up
        const string H0 = "9 8 25", B0 = "-24 44", R0 = "-8 9 0", F0 = "8 -7 0";

        public static HammerMock Of(string id) { var m = Make(id); m.Hits.Sort((a, b) => a.T.CompareTo(b.T)); m.Slams.Sort((a, b) => a.T.CompareTo(b.T)); m.Done(); return m; }
        static HammerMock Make(string id)
        {
            HammerMock m;
            switch (id)
            {
                // ---- Fire: Hammer and Nail. Their legs swept, swung up from under, and driven back into the floor out of the air ----
                case "nail":
                    {
                        m = new HammerMock { Len = 2.2f, Look = new V2(74f, -22f), Zoom = 3.3f };
                        m.Body = "h 0 " + H0 + ",.15 -4 14 20,.22 -4 15 18,.28 19 6 14,.34 14 -12 16,.44 4 -16 18,.56 -6 -15 17,.63 14 -5 13,.68 24 0 20,.75 14 1 46,.84 5 2 54,1 0 2 56,1.08 0 2 57,1.14 20 1 46,1.19 27 0 18,1.55 26 0 17,1.78 16 5 22,2.05 " + H0
                            + "|b 0 " + B0 + ",.15 100 16,.22 122 -2,.28 14 -14,.34 -78 -10,.44 -112 -4,.56 -132 -14,.63 -34 -26,.68 0 -12,.75 4 74,.84 4 116,1 0 148,1.08 0 152,1.14 0 58,1.19 0 -14,1.55 0 -14,1.78 6 8,2.05 " + B0
                            + "|g 0 36,.2 20,.7 20,.9 32,1.19 32,1.6 32,2.05 36|E 0 0,.52 0,.64 90,1.7 90,1.95 0"
                            + "|y 0 0,.22 34,.28 0,.36 -40,.5 -46,.6 -34,.68 0,.8 6,1 0|w 0 6,.22 40,.28 -6,.36 -34,.56 -44,.66 -6,.75 10,1 6,1.19 0,2.05 6|c 0 5,.2 9,.28 12,.36 11,.56 13,.64 14,.7 2,.78 -2,.88 6,.94 7,1.02 -1,1.19 17,1.5 15,1.8 8,2.05 5"
                            + "|n 0 9,.2 14,.28 30,.36 26,.56 28,.64 26,.72 -14,.82 -22,.9 -8,1.05 -28,1.19 54,1.5 48,1.8 12,2.05 9|s 0 0,.22 6,.3 -8,.56 -8,.68 0|u 0 0,.7 0,.76 5,.84 0,.92 0,1.05 30,1.11 28,1.19 0|p 0 0,.7 0,.78 -8,.9 0,1.06 -14,1.19 13,1.4 6,1.6 0"
                            + "|R 0 " + R0 + ",.2 -11 10 0,.27 6 9 5,.33 14 9 0,.54 12 10 0,.64 -8 10 0,.78 -6 9 3,.9 -10 9 0,1.02 0 8 9,1.19 17 9 0,1.6 17 9 0,1.8 4 9 4,2.05 " + R0
                            + "|L 0 " + F0 + ",.2 10 -8 0,.36 -10 -8 0,.52 -8 -8 0,.62 10 -8 4,.68 14 -8 0,.9 12 -8 0,1.02 6 -7 9,1.19 -15 -9 0,1.6 -13 -9 0,1.85 0 -7 3,2.05 " + F0
                            + "|e .22 0,.235 1,.34 1,.42 0,.58 0,.61 1,.78 1,.86 0,1.09 0,1.1 1,1.19 1,1.24 0";
                        m.Base = t => V(12f * S(t, 0.2f, 0.3f) + 12f * S(t, 0.56f, 0.68f) + 44f * S(t, 0.92f, 1.19f), 0f);
                        string[] ways = {
                            "0 80 -22 0,.27 80 -22 0,.36 86 -34 9,.46 88 -36 0,.67 88 -36 0,.8 98 -30 42,.95 106 -26 58,1.1 112 -24 52,1.14 114 -24 44,1.19 118 -24 0,1.3 122 -34 14,1.42 126 -40 0",
                            "0 86 16 0,.27 86 16 0,.36 90 4 9,.46 92 0 0,.67 92 0 0,.8 104 2 48,.95 114 2 66,1.1 120 2 58,1.14 122 2 48,1.19 126 2 0,1.3 128 2 12,1.42 130 2 0",
                            "0 74 46 0,.27 74 46 0,.36 80 34 9,.46 82 32 0,.67 82 32 0,.8 94 30 40,.95 104 28 54,1.1 110 28 48,1.14 112 28 42,1.19 116 28 0,1.3 122 40 14,1.42 126 46 0" };
                        float[] sweep = { 0.292f, 0.278f, 0.266f };
                        for (int i = 0; i < 3; i++) { var f = Way(m, ways[i]); f.Struck.AddRange(new[] { sweep[i], 0.68f + 0.01f * i, 1.14f }); f.StunFrom = 1.42f; f.StunTo = 9f; m.Hits.Add(H(sweep[i], f.At(0f).x - 4f, f.At(0f).y, 0.8f, -1.4f, 0.018f, 2f, 10f)); }
                        m.Hits.Add(H(0.68f, 96f, 0f, 1.3f, -0.3f, 0.07f, 5f, 26f)); m.Hits.Add(H(1.14f, 122f, 0f, 1.3f, 0.3f, 0.03f, 3f, 52f));
                        Stand(m, 178f, -46f, 184f, 34f);
                        m.Slams.Add(new HammerMock.Slam { T = 1.19f, At = V(126f, 0f), R = 80f, Shake = 13f, Stop = 0.12f });
                        foreach (var f in m.Foes.Skip(3)) { Vector3 d = f.Stand - V(126f, 0f); m.Knock(f, 1.21f, d.normalized * 40f, 26f, 0.42f); }
                        return m;
                    }

                // ---- Fire: Rolling Thunder. It never stops: each slam bounces it up and over into the next, further on, the last one head over heels ----
                case "tremor":
                    {
                        m = new HammerMock { Len = 2.2f, Look = new V2(168f, -22f), Zoom = 2.4f };
                        m.Body = "h 0 " + H0 + ",.1 4 5 46,.2 -4 4 55,.26 18 1 46,.31 27 0 18,.36 26 0 18,.43 24 1 36,.52 6 2 54,.6 -4 3 56,.67 18 1 46,.72 27 0 18,.77 26 0 18,.84 24 1 38,.92 8 1 54,1.02 0 1 57,1.2 0 1 57,1.25 20 0 44,1.3 27 0 18,1.62 26 0 17,1.85 16 5 22,2.1 " + H0
                            + "|b 0 " + B0 + ",.1 -6 84,.2 0 134,.26 0 56,.31 0 -14,.36 0 -8,.43 0 44,.52 0 112,.6 0 142,.67 0 58,.72 0 -14,.77 0 -6,.84 0 56,.92 0 108,1.02 0 128,1.2 0 128,1.25 0 50,1.3 0 -14,1.62 0 -14,1.85 6 8,2.1 " + B0
                            + "|g 0 36,.2 34,1.7 32,2.1 36|E 0 0,.12 90,1.75 90,2 0"
                            + "|w 0 6,.2 12,.31 0,.6 -12,.72 0,2.1 6|c 0 5,.12 8,.2 0,.31 13,.4 10,.5 2,.6 0,.72 14,.8 12,.88 6,1 4,1.18 4,1.3 18,1.6 16,1.85 8,2.1 5"
                            + "|n 0 9,.2 -22,.31 46,.4 30,.52 -10,.6 -24,.72 50,.8 34,.9 0,1.02 24,1.18 24,1.3 54,1.6 48,1.85 12,2.1 9|u 0 0,.14 0,.22 5,.31 0,.5 0,.62 12,.72 0,.88 0,1.02 34,1.14 38,1.3 0"
                            + "|p 0 0,.2 -8,.31 9,.45 0,.6 -10,.72 11,.86 0,.94 -6,1.1 180,1.24 344,1.3 372,1.5 364,1.65 360,2.1 360"
                            + "|R 0 " + R0 + ",.2 -10 9 0,.31 -10 9 0,.42 -8 9 0,.56 10 8 8,.68 16 9 0,.84 14 9 0,.98 6 8 6,1.2 6 8 6,1.3 16 9 0,1.65 16 9 0,1.85 4 9 4,2.1 " + R0
                            + "|L 0 " + F0 + ",.16 10 -7 5,.27 15 -8 0,.46 13 -8 0,.62 -2 -8 5,.72 -14 -9 0,.8 -12 -9 0,.94 2 -8 7,1.2 2 -8 7,1.3 -15 -9 0,1.65 -13 -9 0,1.9 0 -7 3,2.1 " + F0
                            + "|e .21 0,.22 1,.31 1,.36 0,.61 0,.62 1,.72 1,.77 0,.98 0,1.02 1,1.3 1,1.36 0";
                        m.Base = t => V(8f * S(t, 0.16f, 0.31f) + 52f * S(t, 0.42f, 0.72f) + 72f * S(t, 0.88f, 1.3f), 0f);
                        Stand(m, 82f, -26f, 92f, 14f, 104f, 42f, 142f, -34f, 156f, 6f, 148f, 44f, 214f, -26f, 226f, 14f, 270f, -8f, 300f, 14f, 336f, -10f);
                        m.Slams.Add(new HammerMock.Slam { T = 0.31f, At = V(98f, 0f), R = 50f, Power = 0.4f, Shake = 5f, Stop = 0.05f }); m.Slams.Add(new HammerMock.Slam { T = 0.72f, At = V(150f, 0f), R = 62f, Power = 0.7f, Shake = 8f, Stop = 0.07f });
                        m.Slams.Add(new HammerMock.Slam { T = 1.3f, At = V(222f, 0f), R = 70f, Shake = 13f, Stop = 0.12f, Line = 150f });
                        m.Throw(0.31f, V(98f, 0f), 50f, 26f, 20f, 0.4f); m.Throw(0.72f, V(150f, 0f), 62f, 34f, 32f, 0.5f); m.Throw(1.3f, V(222f, 0f), 56f, 50f, 56f, 0.7f);
                        foreach (var f in m.Foes) if (f.Stand.x > 260f) m.Knock(f, 1.3f + (f.Stand.x - 222f) / 620f, V(10f, Mathf.Sign(f.Stand.y) * 34f), 44f, 0.6f);
                        return m;
                    }

                // ---- Fire, held: Wrecking Ball. Round and round, faster and faster; let go and the last turn goes over the top ----
                case "wreck":
                    {
                        m = new HammerMock { Len = 2.75f, Look = new V2(38f, -18f), Zoom = 2.75f };
                        const float a = 0.22f, b = 1.66f, land = 1.96f; Func<float, float> turn = t => t < a ? -70f * S(t, 0f, a) : -70f + (1440f + 70f) * Mathf.Pow(L(t, a, b), 1.45f);
                        string y = "y 0 0", R = "R 0 " + R0, F = "L 0 " + F0, nn = "n 0 9", c = "c 0 5"; for (float t = 0.06f; t < b - 0.02f; t += 0.04f) y += K(t, turn(t)); y += K(b, 1440f) + K(land, 1440f) + K(2.7f, 1440f);
                        int step = 0; for (float q = 0f; q < 1440f; q += 90f) { float t = a; while (turn(t) < q) t += 0.004f; bool r = step++ % 2 == 0; R += K(t, r ? 5f : -5f, 11f, r ? 3f : 0f); F += K(t, r ? -5f : 5f, -11f, r ? 0f : 3f); }
                        m.Body = "h 0 " + H0 + ",.2 16 8 22,.36 24 1 25,1.6 25 0 27,1.68 22 0 34,1.8 2 1 56,1.86 0 1 56,1.91 20 0 45,1.96 27 0 18,2.3 26 0 17,2.5 16 5 22,2.72 " + H0 + "|b 0 " + B0 + ",.2 10 -6,.36 0 -8,.8 0 -4,1.2 0 2,1.6 0 5,1.68 0 28,1.8 0 128,1.86 0 134,1.91 0 58,1.96 0 -14,2.3 0 -14,2.5 6 8,2.72 " + B0
                            + "|g 0 36,.3 22,.8 14,1.64 12,1.86 30,2.72 36|E 0 0,1.62 0,1.78 90,2.4 90,2.6 0|" + y + "|p 0 0,.3 -4,1 -10,1.6 -15,1.7 -6,1.84 -12,1.96 12,2.2 4,2.4 0|u 0 0,1.68 0,1.8 22,1.88 24,1.96 0"
                            + "|w 0 6,.2 22,.4 14,1.6 10,1.8 4,2.72 6|" + nn + ",.3 14,.6 4,1.6 -8,1.84 -26,1.96 54,2.25 48,2.5 12,2.72 9|" + c + ",.3 11,1.6 8,1.7 11,1.82 0,1.96 17,2.25 15,2.5 8,2.72 5"
                            + "|" + R + K(1.68f, -8f, 9f, 0f) + ",1.84 4 8 8,1.96 17 9 0,2.3 17 9 0,2.5 4 9 4,2.72 " + R0 + "|" + F + K(1.68f, 10f, -8f, 0f) + ",1.84 -4 -7 8,1.96 -15 -9 0,2.3 -13 -9 0,2.55 0 -7 3,2.72 " + F0 + "|e .24 0,.32 .6,.8 1,1.66 1,1.74 0,1.85 0,1.86 1,1.96 1,2.01 0";
                        m.Base = t => V(16f * L(t, 0.4f, 1.6f) + 20f * S(t, 1.7f, land), 0f);
                        Stand(m, 78f, -34f, 58f, 60f, -48f, 62f, -78f, -14f, -14f, -84f, 88f, 26f);
                        m.Foes.Add(new HammerMock.Foe { Way = new ArenaApp.KtClip("h 0 215 -26 0,1.7 138 -20 0") }); m.Foes.Add(new HammerMock.Foe { Way = new ArenaApp.KtClip("h 0 225 12 0,1.7 146 8 0") }); m.Foes.Add(new HammerMock.Foe { Way = new ArenaApp.KtClip("h 0 205 46 0,1.7 134 36 0") });
                        foreach (var f in m.Foes.Take(6))
                            for (int k = 0; k < 4; k++)
                            {
                                float bear = Mathf.Atan2(f.Stand.y, f.Stand.x) * Mathf.Rad2Deg; if (bear < 0f) bear += 360f; float t = a; while (t < b && turn(t) < bear + 360f * k) t += 0.002f; if (t >= b - 0.02f) break;
                                Vector3 d = f.At(t) - m.Base(t); d.z = 0f; if (d.magnitude > 122f) break; Vector3 o = d.normalized, along = V(-o.y, o.x); float pow = 1f + k;
                                m.Knock(f, t, o * (9f * pow * pow) + along * (7f * pow), 7f * pow, 0.24f + 0.07f * k, 0.5f); m.Hits.Add(H(t, f.At(t).x, f.At(t).y, 0.7f + 0.2f * k, Mathf.Atan2(along.y, along.x), k > 1 ? 0.012f : 0.016f, 1.4f + 0.7f * k));
                            }
                        m.Slams.Add(new HammerMock.Slam { T = land, At = V(126f, 0f), R = 90f, Shake = 14f, Stop = 0.13f }); m.Throw(land, V(126f, 0f), 90f, 54f, 54f, 0.65f);
                        m.Fx = (app, glow) => app.HkWind(t => Mathf.Clamp01((turn(t) - 200f) / 900f) * (1f - S(t, b, b + 0.16f)), turn, glow);
                        return m;
                    }

                // ---- Alt: Batter Up. One of them knocked off the plate, through all the rest ----
                case "batter":
                    {
                        m = new HammerMock { Len = 2f, Look = new V2(182f, -20f), Zoom = 2.4f };
                        const float hit = 0.52f;
                        m.Body = "h 0 " + H0 + ",.16 0 14 31,.24 0 14 33,.32 0 14 31,.42 -6 14 30,.48 8 12 25,.52 23 2 24,.57 14 -14 26,.66 2 -16 34,1.2 2 -15 34,1.6 " + H0 + "|b 0 " + B0 + ",.16 128 58,.24 140 74,.32 126 56,.42 150 40,.48 96 4,.52 6 -1,.57 -84 8,.66 -150 36,1.2 -152 40,1.6 -24 44,1.62 " + B0
                            + "|g 0 36,.2 18,.8 18,1.6 36|E 0 0|y 0 0,.2 36,.42 44,.48 26,.52 -6,.6 -50,.7 -58,1.2 -54,1.6 0|w 0 6,.2 26,.42 42,.48 14,.52 -20,.6 -44,1.2 -40,1.6 6|c 0 5,.2 7,.32 6,.42 9,.52 9,.66 5,1.2 4,1.6 5|n 0 9,.2 4,.42 0,.52 16,.66 2,1.2 0,1.6 9|s 0 0,.42 7,.52 -5,.7 -8,1.6 0"
                            + "|R 0 " + R0 + ",.18 -9 9 0,.46 -9 9 0,.56 -8 7 3,1.2 -8 7 3,1.6 " + R0 + "|L 0 " + F0 + ",.18 6 -10 0,.3 6 -10 0,.38 6 -11 9,.47 18 -10 0,1.3 18 -10 0,1.45 12 -8 4,1.6 " + F0 + "|e .44 0,.45 1,.58 1,.66 0";
                        m.Base = t => V(12f * S(t, 0.36f, 0.5f), 0f);
                        var ball = Way(m, "0 90 0 0,.52 90 0 0,.62 170 0 17,.72 240 2 20,.82 300 3 18,.92 352 4 14,1.02 386 5 0,1.12 398 5 8,1.22 404 5 0"); ball.Struck.Add(hit); ball.StunFrom = 1.22f; ball.StunTo = 9f;
                        Stand(m, 166f, -22f, 172f, 24f, 228f, -30f, 240f, -2f, 232f, 32f, 296f, -20f, 300f, 26f, 344f, 2f);
                        m.Hits.Add(H(hit, 88f, 0f, 1.7f, 0f, 0.15f, 9f, 24f));
                        foreach (var f in m.Foes.Skip(1)) { float t = hit; while (ball.At(t).x < f.Stand.x - 14f) t += 0.003f; float side = f.Stand.y == 0f ? 1f : Mathf.Sign(f.Stand.y + 0.1f); m.Knock(f, t, V(38f, side * 44f), 34f, 0.55f); m.Hits.Add(H(t, f.Stand.x - 6f, f.Stand.y * 0.6f, 1f, side * 0.7f, 0.012f, 3.5f)); }
                        m.Fx = (app, glow) => app.HkFlown(t => ball.At(t) + V(0f, 0f, 20f), hit, 1.02f, 13f, glow);
                        return m;
                    }

                // ---- Alt: Quarry. A slab of the floor knocked up on its end; it stops shots; hit it, and it's gone through them ----
                case "quarry":
                    {
                        m = new HammerMock { Len = 2.75f, Look = new V2(128f, -26f), Zoom = 2.7f };
                        const float up = 0.3f, hit = 1.5f; Vector3 wall = V(84f, 0f);
                        m.Body = "h 0 " + H0 + ",.1 4 5 46,.19 -4 4 55,.25 16 1 44,.3 25 0 18,.5 24 0 18,.66 10 6 24,.74 12 8 25,1.16 12 8 25,1.3 -4 14 27,1.42 -6 14 27,1.5 20 3 25,1.56 14 -13 27,1.66 4 -16 32,2.1 4 -15 32,2.5 " + H0
                            + "|b 0 " + B0 + ",.1 -6 84,.19 0 134,.25 0 56,.3 0 -14,.5 0 -14,.66 -14 30,.74 " + B0 + ",1.16 " + B0 + ",1.3 118 30,1.42 146 20,1.5 6 0,1.56 -86 8,1.66 -140 30,2.1 -142 34,2.5 " + B0 + "|g 0 36,.25 46,.5 46,.7 36,1.2 36,1.36 22,1.7 22,2.5 36|E 0 0,.1 90,.5 90,.66 0"
                            + "|y 0 0,1.2 0,1.42 34,1.5 -4,1.6 -44,2.1 -46,2.5 0|w 0 6,.2 12,.3 0,.7 6,1.2 6,1.42 38,1.5 -14,1.62 -40,2.1 -36,2.5 6|c 0 5,.12 8,.19 0,.3 15,.5 13,.7 8,1.2 8,1.42 10,1.5 10,1.7 5,2.5 5|n 0 9,.19 -20,.3 46,.5 38,.7 14,1.2 14,1.42 2,1.5 22,1.7 4,2.5 9|u 0 0,.14 0,.21 5,.3 0"
                            + "|R 0 " + R0 + ",1.44 -11 10 0,1.6 -6 8 3,2.1 -6 8 3,2.5 " + R0 + "|L 0 " + F0 + ",.16 10 -7 5,.27 14 -8 0,.7 12 -8 0,1.3 10 -8 0,1.4 12 -9 7,1.48 18 -9 0,2.2 18 -9 0,2.4 12 -8 4,2.5 " + F0 + "|e .2 0,.21 1,.3 1,.35 0,1.43 0,1.44 1,1.57 1,1.65 0";
                        m.Base = t => V(8f * S(t, 1.36f, 1.5f), 0f);
                        for (int i = 0; i < 7; i++) { float t = 0.62f + 0.12f * i, y = new[] { -8f, 22f, -30f, 10f, 34f, -20f, 2f }[i]; m.Balls.Add(new HammerMock.Ball { From = t - 0.45f, To = t, A = V(290f, y * 2.4f, 24f), B = V(93f, y, 26f) }); }
                        Stand(m, 178f, -34f, 184f, 14f, 176f, 52f, 236f, -58f, 240f, -8f, 244f, 40f, 298f, -30f, 300f, 26f);
                        m.Slams.Add(new HammerMock.Slam { T = up, At = V(84f, 0f), R = 46f, Power = 0.5f, Shake = 7f, Stop = 0.05f }); m.Hits.Add(H(hit, 80f, 0f, 1.8f, 0f, 0.15f, 11f, 28f));
                        foreach (var f in m.Foes) { Vector3 d = f.Stand - wall; m.Knock(f, hit + 0.01f + (d.magnitude - 10f) / 900f, d.normalized * (70f - 0.1f * d.magnitude), 38f - 0.05f * d.magnitude, 0.55f); m.Hits.Add(H(f.Blows[0].T, f.Stand.x - 8f, f.Stand.y, 0.9f, Mathf.Atan2(d.y, d.x), 0.008f, 1.5f)); }
                        m.Fx = (app, glow) => app.HkQuarry(wall, up, hit, glow);
                        return m;
                    }

                // ---- Alt: Tent Pegs. Knocked on the head till they're in the floor to the waist, and there they stay ----
                case "peg":
                    {
                        m = new HammerMock { Len = 2.9f, Look = new V2(70f, -22f), Zoom = 3.5f };
                        const float one = 0.3f, two = 0.68f, three = 1.1f;
                        m.Body = "h 0 " + H0 + ",.1 4 5 46,.2 -2 4 54,.26 18 1 47,.3 25 0 36,.38 22 0 38,.48 6 2 52,.58 -2 2 55,.64 18 1 43,.68 26 0 29,.76 24 0 31,.88 6 1 53,1 -3 1 57,1.05 18 0 42,1.1 27 0 22,1.4 26 0 22,1.62 8 12 31,2.4 7 12 31,2.8 " + H0
                            + "|b 0 " + B0 + ",.1 -6 84,.2 0 126,.26 0 58,.3 0 4,.38 0 16,.48 0 96,.58 0 128,.64 0 52,.68 0 -3,.76 0 10,.88 0 104,1 0 148,1.05 0 58,1.1 0 -11,1.4 0 -11,1.62 128 38,2.4 128 38,2.62 40 70,2.8 " + B0
                            + "|g 0 36,.2 38,1.4 38,1.7 42,2.4 42,2.8 36|E 0 0,.1 90,1.45 90,1.62 0|w 0 6,.2 12,.3 0,1.4 0,1.62 -14,2.4 -14,2.8 6|c 0 5,.2 0,.3 7,.4 4,.56 0,.68 10,.8 6,.9 8,1 -2,1.1 16,1.35 14,1.62 2,2.4 2,2.8 5|n 0 9,.2 -18,.3 26,.56 -20,.68 36,.8 14,1 -30,1.1 52,1.35 44,1.62 -4,2.4 -4,2.8 9"
                            + "|u 0 0,.2 3,.3 0,.6 4,.68 0,.86 0,.98 20,1.04 18,1.1 0|p 0 0,.9 0,1 -12,1.1 11,1.4 0|R 0 " + R0 + ",.9 -9 9 0,1 0 8 7,1.1 14 9 0,1.4 14 9 0,1.55 4 9 4,1.65 -4 10 0,2.4 -4 10 0,2.8 " + R0 + "|L 0 " + F0 + ",.16 10 -7 4,.27 13 -8 0,.9 13 -8 0,1 4 -7 7,1.1 -13 -9 0,1.4 -13 -9 0,1.6 6 -9 0,2.8 " + F0
                            + "|e .2 0,.21 1,.3 1,.34 0,.58 0,.59 1,.68 1,.72 0,1 0,1.01 1,1.1 1,1.15 0";
                        m.Base = t => V(8f * S(t, 0.9f, 1.1f), 0f);
                        Vector3 mid = V(92f, 0f); Vector2[] at = { new Vector2(94f, -2f), new Vector2(76f, 32f), new Vector2(82f, -34f), new Vector2(116f, 26f), new Vector2(120f, -24f) };
                        for (int i = 0; i < 5; i++) { string p = N(at[i].x) + " " + N(at[i].y) + " "; float l = 0.012f * i; var f = Way(m, "0 " + p + "0" + "," + N(one + l) + " " + p + "0" + "," + N(one + 0.04f + l) + " " + p + "-7," + N(two + l) + " " + p + "-7," + N(two + 0.04f + l) + " " + p + "-14," + N(three + l) + " " + p + "-14," + N(three + 0.04f + l) + " " + p + "-23,3 " + p + "-23"); f.Struck.AddRange(new[] { one + l, two + l, three + l }); }
                        m.Slams.Add(new HammerMock.Slam { T = one, At = mid, R = 58f, Power = 0.3f, Shake = 5f, Stop = 0.05f }); m.Slams.Add(new HammerMock.Slam { T = two, At = mid, R = 62f, Power = 0.5f, Shake = 7f, Stop = 0.06f }); m.Slams.Add(new HammerMock.Slam { T = three, At = mid, R = 70f, Shake = 13f, Stop = 0.12f });
                        m.Hits.Add(H(one, 94f, -2f, 0.9f, 0f, 0f, 0f, 38f)); m.Hits.Add(H(two, 94f, -2f, 1f, 0f, 0f, 0f, 30f)); m.Hits.Add(H(three, 94f, -2f, 1.2f, 0f, 0f, 0f, 22f));
                        m.Fx = (app, glow) => { foreach (var p in at) app.HkBurrow(V(p.x, p.y), one, two, three, glow); };
                        return m;
                    }

                // ---- Alt: Don't Let Go. Thrown like a hammer thrower's, by one who forgot to open its hands ----
                default:
                    {
                        m = new HammerMock { Len = 2.3f, Look = new V2(182f, -20f), Zoom = 2.3f };
                        const float go = 0.5f, down = 1.04f;
                        m.Body = "h 0 " + H0 + ",.14 16 8 22,.24 24 1 24,.46 25 0 28,.56 10 0 50,.64 6 0 57,.94 6 0 57,1 20 0 42,1.04 27 0 19,1.4 26 0 17,1.7 16 5 22,2 " + H0 + "|b 0 " + B0 + ",.14 24 -8,.24 0 -4,.46 0 8,.56 0 62,.64 0 82,.94 0 82,1 0 30,1.04 0 -14,1.4 0 -14,1.7 6 8,2 " + B0
                            + "|g 0 36,.24 16,.94 16,1.04 28,1.4 32,2 36|E 0 0,.5 0,.62 90,1.5 90,1.8 0|y 0 0,.14 -70,.2 -40,.3 110,.4 300,.46 360,2.3 360|p 0 0,.3 -9,.46 -6,.56 40,.64 78,.9 74,1 34,1.04 14,1.2 4,1.4 0|u 0 0,.46 0,.56 14,.68 20,.86 18,.98 10,1.04 0"
                            + "|w 0 6,.14 24,.3 10,.5 0,2 6|c 0 5,.14 10,.4 8,.5 4,.6 -2,.94 -2,1.04 17,1.35 15,1.7 8,2 5|n 0 9,.14 14,.3 2,.46 0,.56 10,.64 -8,.94 -4,1.04 50,1.35 46,1.7 12,2 9"
                            + "|R 0 " + R0 + ",.14 -10 10 0,.22 0 12 4,.3 8 10 0,.38 0 12 4,.46 14 9 0,.56 -4 6 0,.62 -7 5 -4,.7 3 5 0,.78 -7 5 -4,.86 3 5 0,.94 -5 5 0,1.04 16 9 0,1.4 16 9 0,1.7 4 9 4,2 " + R0
                            + "|L 0 " + F0 + ",.14 10 -9 0,.26 -4 -10 0,.36 4 -11 4,.46 -12 -8 0,.56 -8 -6 0,.62 3 -5 0,.7 -7 -5 -4,.78 3 -5 0,.86 -7 -5 -4,.94 3 -5 0,1.04 -15 -9 0,1.4 -13 -9 0,1.75 0 -7 3,2 " + F0 + "|e .16 0,.2 1,.5 1,.54 .8,.9 .8,.98 1,1.04 1,1.09 0";
                        m.Base = t => V(8f * S(t, 0.2f, go) + 222f * (0.75f * L(t, go, down) + 0.25f * S(t, go, down)), 0f);
                        Stand(m, 78f, -34f, 70f, 42f, 132f, -8f, 168f, 16f, 206f, -14f, 246f, 10f, 306f, -24f, 322f, 12f, 296f, 44f, 356f, -34f);
                        m.Knock(m.Foes[0], 0.41f, V(26f, 34f - 60f), 16f, 0.4f); m.Hits.Add(H(0.41f, 78f, -34f, 1f, 0.6f, 0.02f, 3f)); m.Knock(m.Foes[1], 0.29f, V(16f, 34f), 16f, 0.4f); m.Hits.Add(H(0.29f, 70f, 42f, 1f, 1.9f, 0.02f, 3f));
                        for (int i = 2; i < 6; i++) { var f = m.Foes[i]; float t = go; while (m.Base(t).x + 92f < f.Stand.x && t < down) t += 0.002f; m.Knock(f, t, V(40f, Mathf.Sign(f.Stand.y) * 48f), 46f, 0.6f); m.Hits.Add(H(t, f.Stand.x - 6f, f.Stand.y, 1.2f, Mathf.Sign(f.Stand.y) * 0.6f, 0.025f, 4f)); }
                        m.Slams.Add(new HammerMock.Slam { T = down, At = V(320f, 0f), R = 72f, Shake = 13f, Stop = 0.12f }); m.Throw(down, V(320f, 0f), 72f, 46f, 48f, 0.6f, V(8f, 0f));
                        m.Fx = (app, glow) => app.HkRush(go, down, glow);
                        return m;
                    }
            }
        }
    }

    public partial class ArenaApp
    {
        public static HammerMock HkNow; public static float HkT, HkReal; public static V2 HkHome;
        public static readonly Dictionary<int, float> HkLifts = new Dictionary<int, float>();
        static readonly Rgba HkGold = new Rgba(1f, 0.78f, 0.36f), HkDark = new Rgba(0.09f, 0.1f, 0.13f), HkStone = new Rgba(0.3f, 0.32f, 0.38f), HkLite = new Rgba(0.58f, 0.61f, 0.7f), HkDustC = new Rgba(0.62f, 0.58f, 0.52f);
        static KmSet hkSet; static HammerMock hkOf;

        static bool HkLift(Enemy e, out float z) => HkLifts.TryGetValue(e.Id, out z);

        /// The Warhammer's clips while one of these plays: the guard, and the move.
        static KmSet HkSets(Player p)
        {
            if (HkNow == null || p == null || p.Weapon == null || p.Weapon.Id != WeaponId.Warhammer) return null;
            if (hkOf != HkNow) { hkOf = HkNow; hkSet = new KmSet("c 0 5|n 0 9|w 0 6|R 0 -8 9|L 0 8 -7", "!" + HkNow.Body) { Wide = 40f, Light = new Rgba(1f, 0.93f, 0.78f), Deep = new Rgba(0.7f, 0.46f, 0.2f), Rare = HkGold }; }
            return hkSet;
        }

        static bool HkMove(ref KmMove o) { if (HkNow == null) return false; o.Clip = 1; o.T = HkT; o.By = HkNow; o.Into = 0.001f; return true; }

        /// The hammer, flat ahead: the clip has the rest.
        bool HkHold(Player p)
        {
            if (HkNow == null) return false;
            HammerAt(p.Disp, p.Aim, 0.33f, 74f, 1f, true, p.Def.Color, 0f, 1f); return true;
        }

        static Vector3 HkAt(Vector3 px) => new Vector3(HkHome.X + px.x, HkHome.Y + px.y, Mathf.Max(0.5f, px.z));

        static float HkAge(float t) => HkT < t ? -1f : HkReal - HkNow.Real(t);

        /// The game's own rings in the floor, from these slams.
        void HkRipples(float life)
        {
            if (HkNow == null) return;
            grWaves.Clear();
            foreach (var s in HkNow.Slams) { float a = HkAge(s.T); if (a >= 0f && a < life && s.Power >= 0.5f) { Vector3 c = HkAt(s.At); grWaves.Add(new GrWave { At = new V2(c.x, c.y), Reach = s.R, Past = GrPast, Age = a, High = 0.5f + 0.5f * s.Power }); } }
        }

        /// ... and its crater, dust and chips; the split running on ahead.
        void HkFloor()
        {
            if (HkNow == null) return;
            foreach (var s in HkNow.Slams)
            {
                float a = HkAge(s.T); if (a < 0f) continue; Vector3 w = HkAt(s.At); V2 c = new V2(w.x, w.y); int seed = (int)(s.T * 811f); float pw = 0.45f + 0.55f * s.Power, cool = Mathf.Clamp01(1f - (a - 0.7f) / 1f);
                HammerCrater(c, s.R, pw, a); HammerDustPuffs(s.R, c, pw, a, seed); DrawHammerChips(pw, c, a, seed);
                for (int i = 0; i < 9; i++) HkCrack(c, i * MathX.Tau / 9f + 0.3f * EfNoise(seed + i), s.R * (0.7f + 0.25f * EfNoise(seed + i * 5)) * KnUp(a / 0.09f), 4, 4.6f * pw, seed + i * 9, a, cool);
                if (s.Line > 0f) for (int i = -1; i <= 1; i++) HkCrack(c + new V2(10f, i * 5f), 0.05f * i, (s.R + s.Line) * (i == 0 ? 1f : 0.82f) * Mathf.Clamp01(a / 0.26f), 12, i == 0 ? 10f : 5f, seed + 77 + i, a, cool);
            }
        }

        void HkCrack(V2 at, float g, float len, int n, float wide, int seed, float a, float cool)
        {
            V2 was = at;
            for (int k = 1; k <= n; k++)
            {
                V2 q = at + V2.FromAngle(g + 0.16f * EfNoise(seed + k)) * (len * k / n);
                Line(was, q, wide * (1f - 0.75f * k / n), new Rgba(0.02f, 0.02f, 0.03f, 0.88f * cool)); if (a < 0.6f) Line(was, q, wide * 0.4f * (1f - 0.75f * k / n), HkGold.WithAlpha(1f - a / 0.6f));
                was = q;
            }
        }

        void HkFx(bool glow)
        {
            if (HkNow == null) return;
            HkNow.Fx(this, glow);
            foreach (var b in HkNow.Balls) HkShot(b, glow);
            foreach (var s in HkNow.Slams) { float a = HkAge(s.T); if (a < 0f || a > 1.4f) continue; Vector3 w = HkAt(s.At); V2 c = new V2(w.x, w.y); EfBegin(c, 6f); HkSlam(c, s, a, (int)(s.T * 811f), glow); EfEnd(); }
            foreach (var h in HkNow.Hits)
            {
                float a = HkAge(h.T); if (a < 0f || a > 0.6f) continue;
                Vector3 at = HkAt(h.At); oaCol = HkGold; EfBegin(new V2(at.x, at.y), at.z); OaHit(at, h.Dir, h.Size, a, (int)(h.T * 977f + h.At.y), glow); EfEnd();
            }
        }

        /// What stands up off the floor when it's struck: light, a wave, dust, slabs of it.
        void HkSlam(V2 c, HammerMock.Slam s, float a, int seed, bool glow)
        {
            float r = s.R, u = Mathf.Clamp01(a / 0.34f), grow = KnUp(u), fade = 1f - u, k = 0.5f + 0.5f * s.Power;
            if (glow) { if (u < 1f) { EfPuff(c, 8f, r * (0.45f + 0.4f * grow), HkGold.WithAlpha(0.7f * fade * fade * k)); EfWave(c, r * grow, 22f * fade * k + 3f, HkGold.WithAlpha(0.4f * fade * k)); } }
            else
            {
                if (u < 1f) { EfWave(c, r * 1.04f * grow, (24f * fade + 4f) * k, HkGold.WithAlpha(0.8f * fade)); EfWave(c, r * grow, (10f * fade + 2f) * k, Rgba.White.WithAlpha(0.9f * fade)); if (a < 0.09f) EfPuff(c, 10f, r * 0.4f * (1f - a / 0.12f), new Rgba(1f, 0.97f, 0.88f, 0.95f)); }
                for (int i = 0; i < 14; i++) { float g = i * MathX.Tau / 14f + 0.4f * EfNoise(seed + i * 5), v = Mathf.Clamp01(a / (0.7f + 0.25f * EfNoise(seed + i))); if (v < 1f) EfPuff(c + V2.FromAngle(g) * (r * (0.3f + 0.75f * KnUp(v))), 5f + 16f * v, r * (0.11f + 0.13f * v), HkDustC.WithAlpha(0.3f * k * (1f - v))); }
                int n = (int)(8 + 8 * s.Power); for (int i = 0; i < n; i++) { float g = i * MathX.Tau / n + 0.4f * EfNoise(seed + i * 7), sp = 0.75f + 0.35f * EfNoise(seed + i * 11); HkRock(c + V2.FromAngle(g) * (r * (0.2f + 1.25f * a) * sp), (190f * a - 400f * a * a) * (0.8f + 0.35f * EfNoise(seed + i * 17)) * k, (2.8f + 2f * sp) * k, seed + i, 1f); }
            }
            if (s.Line <= 0f) return;
            for (int i = 0; i < 9; i++)  // the split: the floor bursts up along it
            {
                float x = r * 0.4f + (s.Line + r * 0.5f) * i / 8f, b = a - 0.26f * x / (s.Line + r); if (b < 0f) continue; V2 q = c + new V2(x, 7f * EfNoise(seed + i * 3)); float v = Mathf.Clamp01(b / 0.4f);
                if (glow) { if (v < 1f) EfPuff(q, 12f, 26f, HkGold.WithAlpha(0.5f * (1f - v))); continue; }
                if (v < 1f) { EfPuff(q, 8f + 22f * v, 9f + 15f * v, HkDustC.WithAlpha(0.36f * (1f - v))); for (int j = 0; j < 3; j++) { Vector3 d = new Vector3(0.35f + 0.3f * EfNoise(seed + i * 5 + j), (j - 1) * 0.45f + 0.2f * EfNoise(seed + i + j * 9), 1f).normalized, o = new Vector3(q.X, q.Y, 2f); EfBar(o + d * (8f + 34f * KnUp(v)), o + d * (22f + 48f * KnUp(v)), 4f * (1f - v), 0.4f, new Rgba(1f, 0.95f, 0.84f, 1f - v), HkGold.WithAlpha(1f - v)); } }
                for (int j = -1; j <= 1; j += 2) HkRock(q + new V2(10f * b, j * (6f + 60f * b)), (210f * b - 430f * b * b) * (0.85f + 0.25f * EfNoise(seed + i * 13 + j)), 5.5f, seed + i * 7 + j, 1f);
            }
        }

        /// A lump of the floor in the air.
        void HkRock(V2 at, float z, float size, int seed, float alpha) { if (z < 0f || alpha <= 0f) return; EfUp(z + 3f); EfRock(at, size, seed, HkDark, HkStone, HkLite, HkGold.WithAlpha(0.35f), alpha); EfUp(); }

        void HkShot(HammerMock.Ball b, bool glow)
        {
            Rgba col = new Rgba(1f, 0.42f, 0.28f); float u = (HkT - b.From) / (b.To - b.From), a = HkAge(b.To);
            if (u >= 0f && u < 1f)
            {
                Vector3 q = HkAt(Vector3.Lerp(b.A, b.B, u)), w = HkAt(Vector3.Lerp(b.A, b.B, Mathf.Max(0f, u - 0.07f))); V2 c = new V2(q.x, q.y); EfBegin(c, q.z);
                if (glow) EfPuff(c, q.z, 13f, col.WithAlpha(0.55f)); else { EfBar(q, w, 4.4f, 0.4f, col.WithAlpha(0.8f), col.WithAlpha(0f)); EfBall(c, q.z, 5.4f, col, 10); EfBall(c, q.z + 0.6f, 2.6f, Rgba.White.Mix(col, 0.35f), 8); } EfEnd();
            }
            else if (a >= 0f && a < 0.4f) { Vector3 at = HkAt(b.B); oaCol = col; EfBegin(new V2(at.x, at.y), at.z); OaHit(at, 0f, 0.45f, a, (int)(b.To * 700f), glow); EfEnd(); }
        }

        // --- What a move has of its own ------------------------------------------------------------------------------------------

        /// Wrecking Ball: the air dragged round, thicker the faster it goes, and the floor's dust with it.
        public void HkWind(Func<float, float> on, Func<float, float> turn, bool glow)
        {
            float k = on(HkT); if (k <= 0.02f) return; Vector3 w = HkAt(HkNow.Base(HkT)); V2 c = new V2(w.x, w.y); float head = turn(HkT) * Mathf.Deg2Rad;
            EfBegin(c, 14f);
            for (int i = 0; i < 4; i++) { float r = 116f - 15f * i, len = (2.6f - 0.4f * i) * k; EfWave(c, r, (glow ? 16f : 10f) * k * (1f - 0.18f * i), (i % 2 == 0 ? HkGold : new Rgba(1f, 0.97f, 0.9f)).WithAlpha((glow ? 0.12f : 0.3f) * k), 40, head - 0.15f - len - 0.5f * i, len, 0.15f, 8f + 7f * i); }
            if (!glow) for (int i = 0; i < 26; i++) { float f = Mathf.Repeat(HkReal * 1.5f + i * 0.383f, 1f), g = head * 0.6f + i * 2.4f, r = 66f + 62f * f; EfPuff(c + V2.FromAngle(g) * r, 4f + 16f * f, 6f + 12f * f, HkDustC.WithAlpha(0.3f * k * Mathf.Sin(MathX.Pi * f))); }
            EfEnd();
        }

        /// Someone knocked through the air: rings of it left behind, a tail of light.
        public void HkFlown(Func<float, Vector3> at, float from, float to, float r, bool glow)
        {
            if (HkT < from) return; float left = 1f - Mathf.Clamp01((HkT - to) / 0.14f);
            for (int i = 14; i >= 1 && left > 0f; i--)
            {
                float t0 = Mathf.Max(from, Mathf.Min(HkT, to) - 0.013f * i), t1 = Mathf.Max(from, Mathf.Min(HkT, to) - 0.013f * (i - 1)); if (t1 <= t0) continue; float k = (1f - i / 15f) * left; Vector3 a = HkAt(at(t0)), b = HkAt(at(t1));
                EfBegin(new V2(b.x, b.y), b.z); if (glow) EfBar(a, b, r * 3f * k, r * 3f * k, HkGold.WithAlpha(0.35f * k), HkGold.WithAlpha(0.35f * k)); else { EfBar(a, b, r * 1.7f * k, r * 1.8f * k, HkGold.WithAlpha(0.55f * k), HkGold.WithAlpha(0.6f * k)); EfBar(a, b, r * 0.7f * k, r * 0.75f * k, Rgba.White.WithAlpha(0.8f * k), Rgba.White.WithAlpha(0.85f * k)); } EfEnd();
            }
            for (int i = 0; i < 4 && !glow; i++)
            {
                float t = from + 0.02f + (to - from) * i / 4f, a = HkAge(t); if (a < 0f || a > 0.32f) continue; float u = a / 0.32f; Vector3 c = HkAt(at(t)), was = Vector3.zero; EfBegin(new V2(c.x, c.y), c.z);
                for (int j = 0; j <= 20; j++) { float g = j * MathX.Tau / 20f; Vector3 q = c + new Vector3(0f, Mathf.Cos(g), Mathf.Sin(g)) * (8f + 26f * KnUp(u)); q.z = Mathf.Max(1f, q.z); if (j > 0) EfBar(was, q, 3f * (1f - u), 3f * (1f - u), new Rgba(1f, 0.95f, 0.84f, 0.8f * (1f - u)), HkGold.WithAlpha(0.7f * (1f - u))); was = q; }
                EfEnd();
            }
        }

        /// Quarry: the slab, knocked up on its end, standing, then in pieces on its way through them.
        public void HkQuarry(Vector3 wall, float up, float hit, bool glow)
        {
            float a = HkAge(up), b = HkAge(hit); if (a < 0f) return; Vector3 w = HkAt(wall + new Vector3(4f, 0f, 0f)); V2 c = new V2(w.x, w.y);
            if (HkT <= hit || b < 0f || HkT < hit + 0.0001f)
            {
                float v = Mathf.Clamp01(a / 0.15f), rise = v < 1f ? KnUp(v) * 1.1f : 1f + 0.1f * Mathf.Max(0f, 1f - (a - 0.15f) / 0.1f), h = 56f * rise; if (glow) return; int cracks = HkNow.Balls.Count(x => HkT >= x.To);
                EfBegin(c, 20f);
                Func<float, V2> bow = y => new V2(-0.0052f * y * y, y);  // bent round whoever stands behind it
                for (int i = -3; i <= 3; i++)  // seven columns of it, none as high as the next
                {
                    float top = h * (1f - 0.05f * Mathf.Abs(i) + 0.07f * EfNoise(i * 7 + 3)); V2 p = c + bow(i * 17f - 8.7f), q = c + bow(i * 17f + 8.7f);
                    EfSlab(p, q, 20f, 0f, top, HkStone.Mix(HkLite, 0.55f + 0.2f * EfNoise(i * 3)).WithAlpha(1f), HkLite.Mix(Rgba.White, 0.12f).WithAlpha(1f));
                }
                for (int i = 0; i < 3 + cracks; i++) { float y = 44f * EfNoise(i * 11 + 2), z = 10f + 36f * Mathf.Abs(EfNoise(i * 13 + 4)); Vector3 was = new Vector3(c.X + bow(y).X - 11.5f, c.Y + y, z * rise); for (int j = 1; j <= 4; j++) { Vector3 q = was + new Vector3(0f, 7f * EfNoise(i * 17 + j), -5f - 3f * EfNoise(i * 19 + j)); if (q.z < 1f) break; EfBar(was, q, 2.2f, 1.6f, HkDark, HkDark); was = q; } }
                for (int i = 0; i < 12; i++) HkRock(c + bow((i - 5.5f) * 11f) + new V2(14f * Mathf.Sign(EfNoise(i * 3 + 1)), 0f), 0.5f, 4.5f + 2f * EfNoise(i * 7), i + 40, 1f);
                if (a < 0.6f) for (int i = 0; i < 10; i++) { float d = a / 0.6f; EfPuff(c + new V2(14f * EfNoise(i) * (1f + d), (i - 4.5f) * 12f), 5f + 20f * d, 8f + 12f * d, HkDustC.WithAlpha(0.34f * (1f - d))); }
                EfEnd(); return;
            }
            EfBegin(c, 24f); float u = b / 0.55f;
            if (glow) { if (b < 0.2f) EfPuff(c, 26f, 70f * (1f - 2f * b), HkGold.WithAlpha(0.7f * (1f - b / 0.2f))); }
            else
            {
                for (int i = 0; i < 46; i++)
                {
                    float g = 0.62f * EfNoise(i * 3 + 5), sp = 520f + 380f * Mathf.Abs(EfNoise(i * 7 + 1)), x = sp * b * (1f - 0.35f * Mathf.Clamp01(u)), z = 10f + 40f * Mathf.Abs(EfNoise(i * 11)) + 60f * EfNoise(i * 13) * b - 130f * b * b, y = 48f * EfNoise(i * 17); if (z < 0f || b > 0.7f) continue;
                    V2 q = c + new V2(Mathf.Cos(g) * x, y + Mathf.Sin(g) * x); Vector3 p = new Vector3(q.X, q.Y, z + 3f), tail = p - new Vector3(Mathf.Cos(g), Mathf.Sin(g), 0f) * Mathf.Min(x, 34f) * (1f - Mathf.Clamp01(u)); float big = 4f + 6f * Mathf.Abs(EfNoise(i * 19)) * (i % 5 == 0 ? 1.7f : 1f);
                    EfBar(p, tail, big * 0.9f, 0.4f, new Rgba(1f, 0.92f, 0.76f, 0.55f), HkGold.WithAlpha(0f)); HkRock(q, z, big, i, 1f);
                }
                for (int i = 0; i < 30; i++) { float g = 0.7f * EfNoise(i * 5 + 3), v = b / (0.6f + 0.3f * Mathf.Abs(EfNoise(i * 3))); if (v >= 1f) continue; float x = (30f + 230f * Mathf.Abs(EfNoise(i * 7))) * KnUp(v); EfPuff(c + new V2(Mathf.Cos(g) * x, 40f * EfNoise(i * 9) + Mathf.Sin(g) * x), 10f + 26f * v, 12f + 20f * v, HkDustC.WithAlpha(0.32f * (1f - v))); }
                for (int i = 0; i < 10; i++) HkRock(c + new V2(10f * EfNoise(i * 3 + 1), (i - 4.5f) * 10.5f), 0.5f, 5f + 2f * EfNoise(i * 7), i + 40, 1f);
            }
            EfEnd();
        }

        /// Tent Pegs: the floor broken round one of them, higher each time.
        public void HkBurrow(Vector3 px, float one, float two, float three, bool glow)
        {
            if (glow || HkT < one) return; Vector3 w = HkAt(px); V2 c = new V2(w.x, w.y); int seed = (int)(px.x * 7f + px.y); float k = HkT < two ? 0.45f : HkT < three ? 0.7f : 1f;
            EfBegin(c, 2f); for (int i = 0; i < 11; i++) { float g = i * MathX.Tau / 11f + 0.25f * EfNoise(seed + i); HkRock(c + V2.FromAngle(g) * (13f + 5f * k + 2.5f * EfNoise(seed + i * 3)), 1.5f * k, (4f + 1.4f * EfNoise(seed + i * 5)) * (0.5f + 0.6f * k), seed + i, 1f); } EfEnd();
        }

        /// Don't Let Go: the air it goes through, streaks and dust behind.
        public void HkRush(float from, float to, bool glow)
        {
            float k = Mathf.Clamp01((HkT - from) / 0.06f) * (1f - Mathf.Clamp01((HkT - to + 0.05f) / 0.1f)); if (k <= 0.02f) return; Vector3 w = HkAt(HkNow.Base(HkT)); V2 at = new V2(w.x, w.y); float z = 38f;
            EfBegin(at, z);
            for (int i = 0; i < 3; i++)  // cones of air off the hammer's head
            {
                float r = 15f + 13f * i, x = 112f - 17f * i; Vector3 was = Vector3.zero;
                for (int j = 0; j <= 18; j++) { float g = j * MathX.Tau / 18f; Vector3 q = new Vector3(at.X + x, at.Y + Mathf.Cos(g) * r, Mathf.Max(1f, z + Mathf.Sin(g) * r)); if (j > 0) { if (glow) EfBar(was, q, 7f, 7f, HkGold.WithAlpha(0.16f * k), HkGold.WithAlpha(0.16f * k)); else EfBar(was, q, 2.6f - 0.5f * i, 2.6f - 0.5f * i, (i == 0 ? Rgba.White : HkGold).WithAlpha((0.75f - 0.18f * i) * k), (i == 0 ? Rgba.White : HkGold).WithAlpha((0.75f - 0.18f * i) * k)); } was = q; }
            }
            if (!glow)
            {
                for (int i = 0; i < 16; i++) { float f = Mathf.Repeat(HkReal * 4f + i * 0.37f, 1f), g = i * 2.4f, r = 17f + 12f * Mathf.Abs(EfNoise(i * 3)), x = 100f - 210f * f; Vector3 p = new Vector3(at.X + x, at.Y + Mathf.Cos(g) * r, Mathf.Max(3f, z + Mathf.Sin(g) * r)); EfBar(p, p - new Vector3(58f, 0f, 0f), 2.1f, 0.3f, (i % 2 == 0 ? HkGold : Rgba.White).WithAlpha(0.65f * k * Mathf.Sin(MathX.Pi * f)), HkGold.WithAlpha(0f)); }
                for (int i = 0; i < 14; i++) { float f = Mathf.Repeat(HkReal * 2.2f + i * 0.29f, 1f); EfPuff(at + new V2(20f - 120f * f, EfNoise(i * 3) * 20f * (1f + f)), 4f + 12f * f, 8f + 15f * f, HkDustC.WithAlpha(0.32f * k * (1f - f))); }
            }
            EfEnd();
        }
    }
}
