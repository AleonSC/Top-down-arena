using System; using System.Collections.Generic; using System.IO; using System.Linq; using System.Reflection; using Arena; using UnityEngine;
// FLAKMOCK=<id>[,<every>[,<from>,<to>]] (GPU=1 VIEW=3d; flakmock.sh runs it): a move of the Flak Cannon's rework acted out by the real figure, gun and enemies in the real arena
// (FlakMock below). A mockup: nothing is played by the game's rules, no damage is dealt; Docs/FlakCannonRework.md says what each is. flakmock.sh compiles copies of a few of the
// game's files that ask this one first, so the game itself has nothing of it.
static partial class Shot {
  static bool FlakMockClip(string name, Action frame) {
    var env = Environment.GetEnvironmentVariable("FLAKMOCK"); if (env == null) return false;
    var inv = System.Globalization.CultureInfo.InvariantCulture; Func<string, string, string> var_ = (k, no) => Environment.GetEnvironmentVariable(k) ?? no;
    var q = env.Split(','); int every = q.Length > 1 ? int.Parse(q[1]) : 1; const BindingFlags inst = BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance;
    var g = host.Game; g.Bot = false; g.Enemies.Clear(); g.Bullets.Clear(); g.Zones.Clear(); g.Orbs.Clear(); g.Coins.Clear(); g.Loots.Clear(); g.Patches.Clear(); g.Props.Clear(); g.Minions.Clear(); g.Effects.Clear();
    g.RoomsUp = false; g.Layout = LayoutId.Open; g.LayoutAge = 5f; typeof(Game).GetField("rng", inst).SetValue(g, new System.Random(4));
    var m = FlakMocks.Of(q[0]); V2 home = new V2(640f, 450f); foreach (var o in g.Players.Values.Where(p => p != me)) o.Pos = o.Disp = new V2(150f, 820f);
    me.Kit = Kit.Soldier; foreach (var pl in g.Players.Values) pl.Stats = new Stats(); me.Weapon = Defs.WeaponOf(WeaponId.FlakCannon); me.Role = Role.Tank; me.Def = Defs.Get(me.Role); me.MaxHp = me.Hp = 500f; me.Pos = me.Disp = home; me.Aim = 0f;
    foreach (var sl in me.Slots) sl.Id = AbilityId.None;
    var foes = new List<Enemy>(); Func<EnemyType, V2, Enemy> put = (type, at) => { var e = (Enemy)typeof(Game).GetMethod("SpawnEnemyAt", inst).Invoke(g, new object[] { type, at, 0f, 0, false }); e.SpawnT = 0f; e.Spawning = false; e.Pos = e.Disp = at; e.Speed = 0f; e.Hp = e.MaxHp = 1e6f; return e; };
    foreach (var f in m.Foes) foes.Add(put(f.Type, home + FlakMocks.XY(f.At(0f)))); var far = put(EnemyType.Brute, new V2(1500f, 80f));
    float zoom = float.Parse(var_("FKZOOM", m.Zoom.ToString(inv)), inv); int len = q.Length > 3 ? int.Parse(q[3]) : Mathf.RoundToInt(m.RealLen * 60f), from = q.Length > 2 ? int.Parse(q[2]) : 0, n = 0;
    var steps = new List<string>(); var set = new Action<string, object>((k, v) => typeof(ArenaApp).GetField(k, f2).SetValue(app, v)); Input.mousePosition = new Vector3(1275f, 5f, 0f);
    ArenaApp.FkHome = home; ArenaApp.FkNow = m;
    for (int i = -30; i < len; i++) {
      float real = Mathf.Max(0f, i / 60f), t = m.Script(real); ArenaApp.FkT = t; ArenaApp.FkReal = real;
      g.State = MatchState.Fighting; me.Hp = me.MaxHp; me.FireCd = 1f; g.Orbs.Clear(); g.Coins.Clear(); g.Loots.Clear(); g.Bullets.Clear(); g.Effects.Clear();
      foreach (var id in g.Enemies.Keys.ToList()) if (!foes.Contains(g.Enemies[id]) && g.Enemies[id] != far) g.Enemies.Remove(id);
      HostInput = () => new PlayerInput { AimAt = me.Pos + new V2(220f, 0f) }; me.Pos = me.Disp = home + FlakMocks.XY(m.Base(t));
      me.InvulnT = 9f; foreach (var e in foes) e.Pos = e.Disp = new V2(1500f, 820f);  // (out of its way while the game plays its frame)
      Step(host); me.InvulnT = 0f; me.Flash = 0f; me.Pos = me.Disp = home + FlakMocks.XY(m.Base(t)); me.Aim = 0f; far.Pos = far.Disp = new V2(1500f, 80f); far.FireT = 99f;
      for (int k = 0; k < foes.Count; k++) {
        var e = foes[k]; var f = m.Foes[k]; var at = f.At(t); e.Pos = e.Disp = home + FlakMocks.XY(at); e.Hp = e.MaxHp; e.FireT = 99f; e.FrozenT = e.FrostChillT = e.IceT = e.SlowT = 0f; e.StunT = f.Stunned(t) ? 0.2f : 0f;
        e.AirFrom = 0f; e.AirMax = 0.96f; if (at.z < 8f) at.z = 0f; e.AirT = at.z <= 0.3f ? 0f : 0.96f * (1f - Mathf.Asin(Mathf.Clamp(at.z / 60.8f, 0f, 1f)) / MathX.Pi); e.Flash = 0f;
        foreach (var b in f.Blows) if (t >= b.T && real - m.Real(b.T) < 0.09f) e.Flash = 0.1f;
      }
      Time.time += 1f / 60f; Time.unscaledTime += 1f / 60f; Time.deltaTime = Time.unscaledDeltaTime = 1f / 60f; Time.frameCount++;
      V2 shake = V2.Zero; foreach (var v in m.Hits) { float a = real - m.Real(v.T); if (a >= 0f && a < 0.22f) shake += V2.FromAngle(a * 95f + v.T * 7f) * (v.Shake * (1f - a / 0.22f)); }
      foreach (var v in m.Booms) { float a = real - m.Real(v.T); if (a >= 0f && a < 0.26f) shake += V2.FromAngle(a * 95f + v.T * 7f) * (v.Shake * (1f - a / 0.26f)); }
      foreach (var b in m.Blasts) { float a = real - m.Real(b.T); if (a >= 0f && a < 0.3f) shake += V2.FromAngle(b.Dir * Mathf.Deg2Rad) * (b.Kick * 9f * (1f - a / 0.3f) * (1f - a / 0.3f)); }  // (your own shot pushes the picture along your aim, as today)
      var lean = (V2)typeof(ArenaApp).GetField("tdLean", f2).GetValue(app); set("camZoom", zoom); set("camFocus", home + m.Look - new V2(lean.X, -lean.Y) + shake); set("trauma", 0f);
      if (i >= from && (i - from) % every == 0) { GpuRecord(name + "-" + n++.ToString("0000"), true, frame); steps.Add(var_("FKLABEL", "0") == "1" ? t.ToString("0.00") : ""); }
      else { Graphics.Card = (a, x, y, z) => { }; frame(); Graphics.Card = null; }
      GL.Tris.Clear(); GUI.Log.Clear();
    }
    File.WriteAllLines(name + ".steps", steps); Console.Error.WriteLine("{0} frames", n); Environment.Exit(0); return true;
  }
}

namespace Arena
{
    /// A move of the mockup. Body: KatanaMoves.cs's pose language: h the right hand on the grip, b the way the barrel points (round, up), g how far the left hand is on the carry handle, l where
    /// it is otherwise, y the whole body turned, the feet, the chest; e and E the light the barrel and the stock leave. Gun: e the bands' heat, E what the left hand holds (1 a shell, 2 a drum).
    /// In the figure's units (1.04 px), in the frame that turns, tips and lifts with the body. Everything else in px from where it began: x ahead, y to its right, z up.
    public sealed class FlakMock
    {
        internal ArenaApp.KtClip Body, Gun = new ArenaApp.KtClip("e 0 0");
        public float Len, Zoom = 3.3f;
        public V2 Look = new V2(90f, -18f);
        public Func<float, Vector3> Base = t => Vector3.zero;
        public List<Foe> Foes = new List<Foe>(); public List<Hit> Hits = new List<Hit>(); public List<Ball> Balls = new List<Ball>(); public List<Blast> Blasts = new List<Blast>(); public List<Shell> Shells = new List<Shell>(); public List<Boom> Booms = new List<Boom>();
        public Func<float, Vector4?> Drum, Mine;               // where a thrown drum or a laid shell is, and how far it has turned (degrees)
        public Action<ArenaApp, bool> Fx = (a, glow) => { };   // the move's own

        /// One it does something to: where it stands (or walks), then every blow that moved it.
        public sealed class Foe
        {
            public EnemyType Type = EnemyType.Grunt; public Vector3 Stand; public Func<float, Vector3> Walk; public List<Blow> Blows = new List<Blow>();
            public Vector3 At(float t)
            {
                Vector3 p = Walk != null ? Walk(t) : Stand; float up = 0f;
                foreach (var b in Blows) if (t > b.T) { float u = Mathf.Clamp01((t - b.T) / b.Dur), o = 1f - (1f - u) * (1f - u) * (1f - u); p += b.Go * o; up += b.Up * Mathf.Sin(MathX.Pi * Mathf.Clamp01(u * 1.1f)); }
                p.z = up; return p;
            }
            public bool Stunned(float t) => Blows.Any(b => b.Stun >= 0.4f && t >= b.T && t < b.T + b.Stun);
        }
        public struct Blow { public float T, Dur, Up, Stun; public Vector3 Go; }
        public sealed class Hit { public float T, Size = 1f, Dir, Stop = 0.03f, Shake = 2.5f; public Vector3 At; public char Kind = 'h'; public bool Gold; }  // h a blow, s the floor struck, w a wave, p an enemy's shot blown up
        public sealed class Ball { public Func<float, Vector3?> At; public Func<float, bool> Ours = t => false; }  // an enemy's shot
        /// The gun fired: `Dir` round and `Up`, degrees. `Kick` 1: today's. `Pump`: its case thrown out (0: none).
        public sealed class Blast { public float T, Dir, Up, Range = 190f, Half = 15f, Sweep, Kick = 1f, Stop = 0.02f, Pump = 0.2f, Lag = 0.06f; public int Pellets; public bool Hot, Flat = true; }
        public sealed class Shell { public float T0, T1, Lift, Size = 1f; public Vector3 To; public Vector3? From; }  // out of the muzzle, or `From`
        public sealed class Boom { public float T, R, Hang = 0.9f, Stop, Shake = 3f; public Vector3 At; public bool Small; }

        public float Script(float real) { float t = real; foreach (var h in stops) if (t > h.x) t = Mathf.Max(h.x, t - h.y); return t; }
        public float Real(float t) { float r = t; foreach (var h in stops) if (h.x < t) r += h.y; return r; }
        List<Vector2> stops = new List<Vector2>();
        public void Done() { stops = Hits.Select(h => new Vector2(h.T, h.Stop)).Concat(Blasts.Select(b => new Vector2(b.T, b.Stop))).Concat(Booms.Select(b => new Vector2(b.T, b.Stop))).Where(v => v.y > 0f).OrderBy(v => v.x).ToList(); }
        public float RealLen => Real(Len);

        public void Fire(float t, float dir = 0f, float up = 0f, float kick = 1f, float stop = 0.02f, bool eject = true) => Blasts.Add(new Blast { T = t, Dir = dir, Up = up, Kick = kick, Stop = stop, Pump = eject ? 0.2f : 0f, Flat = up < 45f });

        /// A shell going off at `at`: everyone within `r` thrown out from it.
        public void Burst(float t, Vector3 at, float r, float push, float up, float stun = 0.5f, float stop = 0.05f, float shake = 5f, float hang = 0.9f, bool small = false, float dur = 0.5f)
        {
            Booms.Add(new Boom { T = t, At = at, R = r, Hang = hang, Stop = stop, Shake = shake, Small = small });
            foreach (var f in Foes)
            {
                Vector3 d = f.At(t) - at; d.z = 0f; float l = Mathf.Max(1f, d.magnitude); if (l > r + 12f) continue;
                Vector3 e = d / l; float near = 1.15f - 0.4f * l / r; f.Blows.Add(new Blow { T = t + 0.03f * l / r, Dur = dur, Go = e * (push * near), Up = up * near, Stun = stun });
            }
        }
        /// Fired at `t`, over their heads (`lift` px), going off at `to`, `fly` s later.
        public void Send(float t, Vector3 to, float fly, float lift, float dir, float up, float r, float push, float high, float kick = 1f, float stop = 0.05f, float shake = 5f, float hang = 0.9f, float dur = 0.5f, float stun = 0.5f)
        { Fire(t, dir, up, kick); Shells.Add(new Shell { T0 = t, T1 = t + fly, To = to, Lift = lift }); Burst(t + fly, to, r, push, high, stun, stop, shake, hang, false, dur); }
    }

    public static class FlakMocks
    {
        public static V2 XY(Vector3 v) => new V2(v.x, v.y);  // (it looks along x: its right is down the screen)
        static Vector3 V(float x, float y, float z = 0f) => new Vector3(x, y, z);
        static float S(float t, float a, float b) { float u = Mathf.Clamp01((t - a) / (b - a)); return u * u * (3f - 2f * u); }
        static float L(float t, float a, float b) => Mathf.Clamp01((t - a) / (b - a));
        static float Out(float t, float a, float b) { float u = 1f - L(t, a, b); return 1f - u * u * u; }
        static float Hop(float t, float a, float b) => Mathf.Sin(MathX.Pi * L(t, a, b));
        static float Wild(int i) { float s = Mathf.Sin(i * 127.1f + 11.7f) * 43758.55f; return s - Mathf.Floor(s); }
        static bool On(float t, float a, float b) => t >= a && t < b;
        static ArenaApp.KtClip C(string s) => new ArenaApp.KtClip(s);
        static FlakMock.Hit H(float t, float x, float y, float size = 1f, float dir = 0f, float stop = 0.04f, float shake = 3f, float z = 24f, char kind = 'h', bool gold = false) => new FlakMock.Hit { T = t, At = V(x, y, z), Size = size, Dir = dir, Stop = stop, Shake = shake, Kind = kind, Gold = gold };
        static void Stand(FlakMock m, params float[] xy) { for (int i = 0; i < xy.Length; i += 2) m.Foes.Add(new FlakMock.Foe { Stand = V(xy[i], xy[i + 1]) }); }

        /// An enemy's shot going `v` a second along `way`, at `at` when it's blown up at `end`.
        static void Shot(FlakMock m, float from, float end, Vector3 at, Vector3 way, float v, bool pops = true)
        {
            way = way.normalized; m.Balls.Add(new FlakMock.Ball { At = t => On(t, from, end) ? at - way * (v * (end - t)) : (Vector3?)null });
            if (pops) m.Hits.Add(H(end, at.x, at.y, 1f, 0f, 0f, 0.4f, at.z, 'p'));
        }

        // At the hip: the grip by the right side, the left hand on the carry handle, the left foot ahead
        const string H0 = "7 9 21", B0 = "0 0", L0 = "18 -6 30", R0 = "-10 9 0", F0 = "10 -8 0";

        public static FlakMock Of(string id) { var m = Make(id); m.Hits.Sort((a, b) => a.T.CompareTo(b.T)); m.Done(); return m; }
        static FlakMock Make(string id)
        {
            FlakMock m;
            switch (id)
            {
                // ---- Fire: Ack-Ack. One into the floor under them: up they go. Then the barrel comes up after them, twice ----
                case "ackack":
                    m = new FlakMock
                    {
                        Len = 2.35f, Look = new V2(96f, -34f),
                        Body = C("h 0 " + H0 + ",.1 5 10 20,.2 5 10 20,.42 3 10 21,.56 6 9 25,1.15 6 9 25,1.6 " + H0 + "|b 0 " + B0 + ",.1 0 -11,.22 0 -11,.42 0 12,.55 0 34,.88 0 40,1.15 0 38,1.6 0 0|g 0 1|l 0 " + L0
                            + "|w 0 30,.14 20,.55 36,.95 40,1.6 30|n 0 6,.1 18,.22 16,.46 -6,.58 -13,.9 -18,1.2 -12,1.6 6|c 0 3,.1 9,.22 8,.46 5,.6 7,.92 10,1.2 7,1.6 3"
                            + "|R 0 " + R0 + ",.32 " + R0 + ",.42 -13 10 5,.52 -17 11 0,1.3 -17 11 0,1.45 -13 10 4,1.6 " + R0 + "|L 0 " + F0 + ",.02 11 -8 5,.1 16 -9 0,1.3 16 -9 0,1.6 " + F0),
                        Gun = C("e 0 .1,.16 .4,.6 .5,.95 1,2.3 .1"),
                    };
                    Stand(m, 124f, -26f, 150f, 6f, 178f, -20f, 136f, 38f, 190f, 28f, 160f, -48f);
                    m.Send(0.16f, V(150f, 0f, 5f), 0.14f, 3f, 0f, -11f, 66f, 5f, 50f, 1f, 0.05f, 6f, 0.5f, 1.15f, 1.4f);
                    m.Send(0.62f, V(148f, -8f, 58f), 0.13f, 8f, 0f, 34f, 74f, 7f, 27f, 1.2f, 0.05f, 6f, 0.9f, 0.85f, 1f);
                    m.Send(0.96f, V(156f, 2f, 66f), 0.13f, 8f, 0f, 40f, 86f, 44f, 34f, 1.6f, 0.1f, 10f, 1.1f, 0.8f, 1f);
                    return m;

                // ---- Fire: Flak Curtain. Feet planted, four of them walked across the front, left to right; the smoke hangs there and stops what's shot at you ----
                case "curtain":
                    {
                        m = new FlakMock
                        {
                            Len = 2.7f, Look = new V2(112f, -14f), Zoom = 2.85f,
                            Body = C("h 0 7 9 20,.12 6 8 19,1.2 6 11 19,1.9 7 9 20|b 0 0 2,.12 -27 5,.24 -27 5,.4 -9 5,.54 -9 5,.7 9 5,.84 9 5,1.0 27 5,1.2 27 5,1.7 0 2|g 0 1|l 0 " + L0
                                + "|w 0 30,.14 2,.24 2,.4 20,.54 20,.7 38,.84 38,1.0 54,1.2 54,1.7 30|n 0 8,.14 12,1.2 12,1.8 8|c 0 6,.14 10,1.25 10,1.9 6|s .14 -5,.54 -2,.84 2,1.1 6,1.7 0"
                                + "|R 0 -10 10 0,.04 -11 11 4,.12 -13 13 0,1.6 -13 13 0,1.8 -10 10 0|L 0 10 -9 0,.05 11 -11 4,.14 12 -13 0,1.6 12 -13 0,1.8 10 -9 0"),
                            Gun = C("e 0 .1,.2 .2,1.1 1,2.6 .1"),
                        };
                        Stand(m, 226f, -80f, 186f, -40f, 238f, -8f, 188f, 38f, 230f, 78f);
                        float[] at = { 0.2f, 0.5f, 0.8f, 1.1f }, y = { -70f, -24f, 24f, 70f };
                        for (int i = 0; i < 4; i++) m.Send(at[i], V(134f, y[i], 26f), 0.17f, 12f, -27f + 18f * i, 5f, 58f, 20f, 16f, 0.95f, 0.03f, 4f, 2.2f, 0.35f, 0.3f);
                        for (int i = 0; i < 44; i++)
                        {
                            int f = i * 3 % 5; Vector3 from = m.Foes[f].Stand, to = V(20f, -56f + 28f * f + 14f * (Wild(i) - 0.5f)), d = (to - from).normalized; float end = 0.36f + 0.043f * i, lane = from.y + d.y * (140f - from.x) / d.x; int k = Mathf.Clamp(Mathf.FloorToInt((lane + 94f) / 47f), 0, 3);
                            if (end < at[k] + 0.2f) end = at[k] + 0.2f + 0.045f * (i % 4);
                            float x = 148f - 20f * Wild(i + 40); Vector3 p = V(x, from.y + d.y * (x - from.x) / d.x, 24f); Shot(m, end - (from.x - 14f - x) / (-d.x * 190f), end, p, d, 190f);
                        }
                        return m;
                    }

                // ---- Fire: Skip Shot. One hand, side-arm: the shell skims off the floor and goes off at every skip. Then backhand ----
                case "skip":
                    m = new FlakMock
                    {
                        Len = 2.55f, Look = new V2(108f, -14f), Zoom = 3.2f,
                        Body = C("h 0 " + H0 + ",.14 0 14 20,.3 -7 17 17,.42 15 12 12,.5 18 1 14,.58 15 -6 17,.8 12 -7 19,1.08 4 -13 18,1.2 18 1 12,1.3 14 13 15,1.4 8 16 18,1.6 7 14 20,1.95 " + H0
                            + "|b 0 " + B0 + ",.14 50 -4,.3 104 -6,.42 0 -4,.5 -44 0,.58 -66 6,.8 -66 8,1.08 -96 0,1.2 0 -4,1.29 48 2,1.4 72 8,1.6 60 8,1.95 0 0|g 0 1,.03 1,.1 0,1.72 0,1.88 1|l 0 " + L0 + ",.14 12 -14 26,.3 15 -11 27,.5 -6 -20 24,.8 -4 -18 22,1.08 -10 -14 26,1.3 6 -20 28,1.6 12 -12 24"
                            + "|w 0 30,.3 62,.42 18,.58 -34,.8 -34,1.08 -52,1.2 8,1.4 52,1.6 46,1.95 30|n 0 6,.3 14,.42 30,.58 26,.8 16,1.08 18,1.2 32,1.4 24,1.95 6|c 0 3,.3 9,.42 14,.6 12,.85 7,1.08 10,1.2 14,1.45 10,1.95 3|s .3 8,.44 12,.8 0,1.08 -8,1.2 4,1.95 0"
                            + "|R 0 " + R0 + ",.86 " + R0 + ",.98 4 10 7,1.1 15 10 0,1.6 15 10 0,1.78 2 9 6,1.95 " + R0 + "|L 0 " + F0 + ",.24 9 -8 0,.32 15 -9 6,.4 21 -9 0,.86 21 -9 0,1.0 0 -9 0,1.1 -8 -9 0,1.7 -8 -9 0,1.8 4 -8 5,1.95 " + F0
                            + "|e .3 0,.35 1,.5 1,.6 0,1.1 0,1.14 1,1.32 1,1.42 0"),
                        Gun = C("e 0 .1,.42 .6,1 .4,1.2 1,2.4 .1"),
                        Base = t => V(12f * S(t, 0.28f, 0.42f) + 14f * S(t, 0.94f, 1.16f) - 26f * S(t, 1.66f, 1.95f), 0f),
                    };
                    Stand(m, 96f, -22f, 108f, 24f, 164f, -16f, 172f, 26f, 226f, -22f, 236f, 20f);
                    foreach (float go in new[] { 0.42f, 1.2f })
                    {
                        float x0 = go < 1f ? 98f : 104f, y = go < 1f ? 0f : 2f; m.Fire(go, 0f, -3f, 1.1f, 0.03f); Vector3 was = V(0f, 0f); float t = go;
                        for (int i = 0; i < 3; i++)
                        {
                            Vector3 to = V(x0 + 66f * i, y, 5f); float fly = i == 0 ? 0.1f : 0.13f; m.Shells.Add(new FlakMock.Shell { T0 = t, T1 = t + fly, To = to, Lift = i == 0 ? 0f : 20f, From = i == 0 ? (Vector3?)null : was, Size = 1.05f });
                            t += fly; m.Burst(t, to + V(0f, 0f, 5f), i == 2 ? 58f : 48f, go < 1f ? 13f : 26f, i == 2 ? 34f : 26f, 0.5f, i == 2 ? 0.05f : 0.025f, i == 2 ? 6f : 4f, 0.7f, false, 0.5f); was = to;
                        }
                    }
                    return m;

                // ---- Alt: Bouncing Betty. Today's proximity shell, stamped into the floor: stepped on, it springs up and goes off at head height ----
                case "betty":
                    m = new FlakMock
                    {
                        Len = 2.75f, Look = new V2(56f, -26f), Zoom = 3.3f,
                        Body = C("h 0 " + H0 + ",.14 5 10 21,.3 -2 15 24,.42 -3 16 23,.8 -2 15 24,1.0 " + H0 + ",1.6 7 9 21,1.72 11 5 27,1.82 9 5 26,2.1 9 6 24,2.45 " + H0 + "|b 0 " + B0 + ",.14 4 4,.32 60 76,.8 60 76,1.0 0 0,1.6 0 0,1.72 -34 28,2.1 -30 24,2.45 0 0|g 0 1,.03 1,.08 0,.84 0,.98 1"
                            + "|l 0 " + L0 + ",.1 15 0 20,.17 15 0 20,.3 12 -9 38,.42 22 -5 8,.48 22 -5 7,.6 2 -17 22,.72 -4 -19 24,.86 14 -8 28|w 0 30,.14 24,.3 -8,.42 34,.6 20,1.0 30,1.72 54,2.1 50,2.45 30|n 0 6,.14 12,.3 -8,.42 44,.5 44,.62 -4,.72 14,1.0 6,1.6 10,1.74 -10,1.85 22,2.1 14,2.45 6"
                            + "|c 0 3,.3 1,.42 15,.5 14,.62 3,.72 9,1.0 4,1.6 5,1.76 12,2.1 9,2.45 3|R 0 " + R0 + ",.5 " + R0 + ",.62 14 4 18,.7 25 0 3,.84 25 0 2,.94 10 7 6,1.02 -8 9 0,1.18 -8 9 0,1.26 -16 9 5,1.36 -16 9 0,1.44 -10 9 0,2.45 " + R0
                            + "|L 0 " + F0 + ",.1 11 -8 5,.2 14 -8 0,.5 8 -8 0,.9 8 -8 0,1.04 12 -8 0,1.12 6 -8 5,1.2 4 -8 0,1.36 14 -8 0,1.44 10 -8 0,2.45 " + F0),
                        Gun = C("e 0 .1|E 0 0,.13 0,.15 1,.42 1,.43 0"),
                        Base = t => V(-40f * L(t, 0.94f, 1.44f), 0f),
                        Mine = t => t < 0.42f ? (Vector4?)null : t < 0.7f ? new Vector4(30f, -4f, 5f, 0f) : t < 1.62f ? new Vector4(30f, -4f, 0f, 0f) : t < 1.8f ? new Vector4(30f, -4f, 46f * Out(t, 1.62f, 1.8f), 2000f * (t - 1.62f)) : (Vector4?)null,
                    };
                    foreach (var w in new[] { V(172f, -4f, 82f), V(198f, -36f, 80f), V(204f, 26f, 80f), V(236f, -10f, 82f), V(226f, 46f, 78f) }) m.Foes.Add(new FlakMock.Foe { Walk = t => V(w.x - w.z * Mathf.Min(t, 1.66f), w.y + 1.2f * Mathf.Sin(t * 14f + w.y)) });
                    m.Hits.Add(H(0.42f, 30f, -4f, 14f, 0f, 0.02f, 2f, 0f, 's', true)); m.Hits.Add(H(0.7f, 30f, -4f, 30f, 0f, 0.05f, 5f, 0f, 's', true));
                    m.Hits.Add(H(1.62f, 30f, -4f, 24f, 0f, 0.04f, 2f, 4f, 'w', true)); m.Burst(1.8f, V(30f, -4f, 46f), 100f, 62f, 44f, 1f, 0.13f, 12f, 1.1f, false, 0.7f);
                    m.Fx = (a, glow) => { if (On(ArenaApp.FkT, 0.75f, 1.62f)) a.FkBlink(V(30f, -4f, 6f), 95f, glow); };
                    return m;

                // ---- Alt: Fire for Effect. The gun stood on its butt, three shells dropped down the barrel; they come down a second later ----
                case "mortar":
                    {
                        m = new FlakMock
                        {
                            Len = 3.15f, Look = new V2(92f, -34f), Zoom = 3.0f,
                            Body = C("h 0 " + H0 + ",.14 10 8 24,.28 14 4 13,1.5 14 4 13,1.72 9 8 24,1.95 " + H0 + "|b 0 " + B0 + ",.14 0 50,.28 0 80,1.5 0 80,1.72 0 40,1.95 0 0|g 0 1,.14 1,.24 0,1.52 0,1.68 1"
                                + "|l 0 " + L0 + ",.26 4 -12 16,.34 4 -12 16,.5 14 -3 46,.56 17 1 47,.62 17 2 42,.66 6 -12 34,.72 4 -12 16,.78 4 -12 16,.88 14 -3 46,.93 17 1 47,.98 17 2 42,1.02 6 -12 34,1.08 4 -12 16,1.14 4 -12 16,1.24 14 -3 46,1.29 17 1 47,1.34 17 2 42,1.38 4 -14 36,1.5 6 -12 30"
                                + "|w 0 30,.28 12,1.5 12,1.95 30|n 0 6,.28 20,.56 6,.67 24,.78 16,.93 6,1.03 24,1.14 16,1.29 6,1.4 26,1.55 10,1.72 -8,2.3 -4,2.7 6|c 0 3,.28 13,.56 9,.67 14,.93 9,1.03 14,1.29 9,1.4 15,1.6 8,1.9 3"
                                + "|R 0 " + R0 + ",.1 -12 9 4,.2 -14 9 0,1.6 -14 9 0,1.85 " + R0 + "|L 0 " + F0 + ",.14 12 -10 4,.26 13 -11 0,1.6 13 -11 0,1.85 " + F0),
                            Gun = C("e 0 .1,.66 .4,1.38 1,3 .1|E 0 0,.32 0,.34 1,.62 1,.63 0,.76 0,.78 1,.98 1,.99 0,1.12 0,1.14 1,1.34 1,1.35 0"),
                        };
                        Stand(m, 128f, -36f, 146f, 26f, 168f, -10f, 196f, -34f, 204f, 24f, 114f, 6f);
                        m.Hits.Add(H(0.28f, 14f, 4f, 22f, 0f, 0.02f, 3f, 0f, 's', true));
                        Vector3[] to = { V(134f, -20f, 5f), V(190f, -8f, 5f), V(156f, 14f, 5f) };
                        for (int i = 0; i < 3; i++)
                        {
                            float go = 0.68f + 0.36f * i, down = 1.95f + 0.2f * i; m.Fire(go, 0f, 80f, 1.1f, 0.02f, false); m.Shells.Add(new FlakMock.Shell { T0 = go, T1 = go + 0.3f, To = V(60f, 0f, 330f), Lift = 0f, Size = 1.1f });
                            m.Shells.Add(new FlakMock.Shell { T0 = down - 0.24f, T1 = down, From = to[i] + V(-46f, 0f, 300f), To = to[i], Size = 1.5f }); m.Burst(down, to[i] + V(0f, 0f, 6f), i == 2 ? 84f : 66f, i == 2 ? 44f : 14f, i == 2 ? 46f : 30f, 0.8f, i == 2 ? 0.11f : 0.04f, i == 2 ? 12f : 7f, 1f, false, 0.65f);
                        }
                        m.Fx = (a, glow) => { for (int i = 0; i < 3; i++) if (On(ArenaApp.FkT, 0.72f + 0.36f * i, 1.95f + 0.2f * i)) a.FkMark(to[i], i == 2 ? 84f : 66f, L(ArenaApp.FkT, 0.72f + 0.36f * i, 1.95f + 0.2f * i), glow); };
                        return m;
                    }

                // ---- Alt: Clear Skies. One straight up: every enemy shot round you goes off where it is ----
                case "skies":
                    {
                        const float bang = 0.62f, far = 215f;
                        m = new FlakMock
                        {
                            Len = 2.05f, Look = new V2(6f, -22f), Zoom = 2.75f,
                            Body = C("h 0 " + H0 + ",.14 7 9 16,.3 10 5 27,.42 10 5 27,.5 10 5 22,.95 10 5 24,1.35 " + H0 + "|b 0 " + B0 + ",.14 0 -12,.3 0 84,.95 0 82,1.35 0 0|g 0 1|l 0 " + L0
                                + "|w 0 30,.14 24,.3 14,.95 14,1.35 30|n 0 6,.14 26,.3 -14,.42 -14,.5 4,.7 -6,.95 -4,1.35 6|c 0 3,.14 13,.3 1,.42 3,.49 16,.7 11,.95 9,1.35 3"
                                + "|R 0 " + R0 + ",.16 " + R0 + ",.22 -10 11 5,.3 -11 14 0,1.0 -11 14 0,1.3 " + R0 + "|L 0 " + F0 + ",.2 9 -9 5,.28 8 -13 0,1.0 8 -13 0,1.3 " + F0),
                            Gun = C("e 0 .1,.42 1,2 .1"),
                        };
                        for (int i = 0; i < 9; i++) { float g = i * MathX.Tau / 9f + 0.25f, r = 118f + 34f * (i % 3 == 0 ? 1f : i % 3 == 1 ? 0f : 0.5f); m.Foes.Add(new FlakMock.Foe { Stand = V(Mathf.Cos(g) * r, Mathf.Sin(g) * r * 0.82f) }); }
                        m.Hits.Add(H(0.421f, 0f, 0f, 46f, 0f, 0.05f, 6f, 0f, 's', true)); m.Fire(0.42f, 0f, 84f, 2f, 0.02f); m.Shells.Add(new FlakMock.Shell { T0 = 0.42f, T1 = bang, To = V(4f, 0f, 108f), Size = 1.5f });
                        m.Booms.Add(new FlakMock.Boom { T = bang, At = V(4f, 0f, 108f), R = 74f, Hang = 1.1f, Stop = 0.1f, Shake = 9f });
                        for (int i = 0; i < 46; i++)
                        {
                            float g = i * 2.39996f, r = 46f + 150f * Mathf.Sqrt((i + 0.5f) / 46f) * (0.85f + 0.3f * Wild(i)), end = bang + 0.02f + 0.3f * r / far; Vector3 at = V(Mathf.Cos(g) * r, Mathf.Sin(g) * r * 0.86f, 24f);
                            Shot(m, Mathf.Max(-1f, end - 150f / 135f), end, at, V(-at.x, -at.y), 135f, false); m.Booms.Add(new FlakMock.Boom { T = end, At = at, R = 21f + 8f * Wild(i + 9), Hang = 0.55f, Shake = 0.35f, Small = true });
                            foreach (var f in m.Foes) { Vector3 d = f.Stand - at; d.z = 0f; if (d.magnitude < 38f) f.Blows.Add(new FlakMock.Blow { T = end, Dur = 0.35f, Go = d.normalized * 13f, Up = 14f, Stun = 0.6f }); }
                        }
                        m.Fx = (a, glow) => a.FkSky(ArenaApp.FkReal - m.Real(bang), far, glow);
                        return m;
                    }

                // ---- Alt: Cook-Off. A spare drum, lit, bowled in among them: its rounds go off every which way, then the lot ----
                case "cookoff":
                    {
                        const float stop = 0.98f, end = 2.35f; Vector3 rest = V(150f, 0f);
                        m = new FlakMock
                        {
                            Len = 3.1f, Look = new V2(92f, -18f), Zoom = 3.2f,
                            Body = C("h 0 " + H0 + ",.14 3 13 24,.9 3 13 24,1.1 " + H0 + ",2.1 7 9 21,2.3 11 4 27,2.5 9 4 26,2.7 9 6 24,3.0 " + H0 + "|b 0 " + B0 + ",.14 16 36,.9 18 40,1.1 0 0,2.1 0 0,2.3 -40 30,2.7 -34 26,3.0 0 0|g 0 1,.03 1,.08 0,.94 0,1.08 1"
                                + "|l 0 " + L0 + ",.12 -7 -13 19,.18 -7 -13 19,.32 -19 -13 20,.42 -4 -15 10,.5 18 -11 9,.56 23 -8 18,.68 20 -4 36,.84 12 -10 28|w 0 30,.18 -12,.32 -34,.5 38,.68 46,.9 34,1.1 30,2.3 56,2.7 50,3.0 30|n 0 6,.18 6,.32 16,.48 42,.58 38,.72 14,.95 2,1.1 6,2.1 8,2.3 -10,2.4 22,2.7 14,3.0 6"
                                + "|c 0 3,.2 5,.34 9,.48 16,.6 13,.8 4,1.1 3,2.1 4,2.3 13,2.7 9,3.0 3|R 0 " + R0 + ",.3 -8 9 0,.38 6 9 7,.46 18 9 0,.86 18 9 0,1.0 2 9 5,1.12 " + R0 + "|L 0 " + F0 + ",.3 6 -8 0,.46 -10 -9 0,.86 -10 -9 0,1.12 " + F0),
                            Gun = C("e 0 .1|E 0 0,.15 0,.17 2,.505 2,.51 0"),
                            Base = t => V(14f * S(t, 0.32f, 0.47f) - 14f * S(t, 0.88f, 1.1f), 0f),
                            Drum = t =>
                            {
                                if (t < 0.51f || t >= end) return (Vector4?)null; if (t >= stop) { int k = (int)(t * 40f); return new Vector4(rest.x + 2.4f * (Wild(k) - 0.5f), rest.y + 2.4f * (Wild(k + 7) - 0.5f), 9f + 5f * Mathf.Abs(Mathf.Sin(t * 19f)), 700f); }
                                float u = L(t, 0.51f, stop), o = 1f - (1f - u) * (1f - u); return new Vector4(Mathf.Lerp(38f, rest.x, o), Mathf.Lerp(-9f, 0f, o), 9f + (u < 0.4f ? 20f * Hop(u, 0f, 0.4f) : u < 0.72f ? 9f * Hop(u, 0.4f, 0.72f) : 3f * Hop(u, 0.72f, 1f)), 700f * o);
                            },
                        };
                        Stand(m, 116f, -30f, 122f, 28f, 158f, -44f, 188f, 6f, 172f, 42f, 208f, -30f);
                        for (int i = 0; i < 15; i++)
                        {
                            float t = 1.06f + 0.078f * i, g = i * 2.39996f + 0.4f, r = 34f + 40f * Wild(i + 3); Vector3 to = rest + V(Mathf.Cos(g) * r, Mathf.Sin(g) * r * 0.9f, 8f + 48f * Wild(i + 21));
                            m.Shells.Add(new FlakMock.Shell { T0 = t - 0.07f, T1 = t, From = rest + V(0f, 0f, 12f), To = to, Size = 0.6f }); m.Burst(t, to, 32f, 5f, 12f, 0.3f, 0f, 1.6f, 0.6f, true, 0.3f);
                        }
                        m.Burst(end, rest + V(0f, 0f, 10f), 104f, 60f, 48f, 1f, 0.13f, 13f, 1.1f, false, 0.7f);
                        m.Fx = (a, glow) => { var q = m.Drum(ArenaApp.FkT); if (q != null) a.FkFuse(new Vector3(q.Value.x, q.Value.y, q.Value.z + 8f), L(ArenaApp.FkT, 0.9f, end), glow); };
                        return m;
                    }

                // ---- Alt: Full Circle. Right round once with the gun at arm's length, eight shells out of it on the way ----
                case "circle":
                    {
                        m = new FlakMock
                        {
                            Len = 2.25f, Look = new V2(6f, -14f), Zoom = 2.85f,
                            Body = C("h 0 " + H0 + ",.26 4 14 18,.38 15 6 20,1.0 15 6 20,1.16 9 9 18,1.7 " + H0 + "|b 0 " + B0 + ",.26 26 -4,.38 0 3,1.0 0 3,1.2 0 -4,1.7 0 0|g 0 1|l 0 " + L0 + "|y 0 0,.26 -46,.34 -30,.42 0,.98 315,1.08 356,1.18 360"
                                + "|w 0 30,.26 40,.4 4,1.0 4,1.2 22,1.7 30|n 0 6,.26 18,.4 -16,.98 -16,1.16 30,1.4 20,1.7 6|c 0 3,.26 12,.42 8,.98 8,1.16 16,1.4 11,1.7 3"
                                + "|R 0 " + R0 + ",.26 " + R0 + ",.4 -8 11 2,.5 -8 11 0,.6 -8 11 3,.7 -8 11 0,.8 -8 11 3,.9 -8 11 0,1.02 0 10 8,1.14 -14 12 0,1.5 -14 12 0,1.7 " + R0 + "|L 0 " + F0 + ",.3 11 -9 0,.45 8 -9 3,.55 8 -9 0,.65 8 -9 3,.75 8 -9 0,.85 8 -9 3,1.0 8 -9 0,1.14 15 -10 0,1.5 15 -10 0,1.7 " + F0
                                + "|e .28 0,.36 .8,1.0 .8,1.12 0"),
                            Gun = C("e 0 .1,.4 .2,1 1,2.2 .1"),
                        };
                        for (int i = 0; i < 9; i++) { float g = i * MathX.Tau / 9f + 0.2f, r = 82f + 26f * (i % 3 == 0 ? 0f : i % 3 == 1 ? 1f : 0.4f); m.Foes.Add(new FlakMock.Foe { Stand = V(Mathf.Cos(g) * r, Mathf.Sin(g) * r * 0.88f) }); }
                        for (int i = 0; i < 8; i++)
                        {
                            float t = 0.42f + 0.08f * i, g = m.Body.At(9, t, 0f), a = g * Mathf.Deg2Rad; Vector3 to = V(Mathf.Cos(a) * 92f, Mathf.Sin(a) * 92f * 0.9f, 22f); m.Fire(t, g, 3f, 0.7f, 0f, false); m.Shells.Add(new FlakMock.Shell { T0 = t, T1 = t + 0.07f, To = to, Size = 1.1f }); m.Booms.Add(new FlakMock.Boom { T = t + 0.07f, At = to, R = 52f, Hang = 0.9f, Stop = 0.012f, Shake = 4f });
                        }
                        foreach (var f in m.Foes) { Vector3 e = f.Stand.normalized; float g = Mathf.Atan2(e.y, e.x) * Mathf.Rad2Deg; if (g < -12f) g += 360f; int i = Mathf.Clamp(Mathf.RoundToInt(g / 45f), 0, 7); f.Blows.Add(new FlakMock.Blow { T = 0.5f + 0.08f * i, Dur = 0.65f, Go = e * 66f, Up = 40f, Stun = 0.9f }); }
                        m.Hits.Add(H(1.15f, 0f, 0f, 48f, 0f, 0.06f, 7f, 0f, 's', true));
                        return m;
                    }
            }
            throw new Exception("no such move: " + id);
        }
    }


    public partial class ArenaApp
    {
        public static FlakMock FkNow;
        public static float FkT, FkReal;
        public static V2 FkHome;
        const float FkMuzzle = 26f * SdK, FkStock = 10.4f * SdK, FkFore = 9.6f * SdK, FkOver = 8.6f * SdK;
        readonly KtBody fkBody = new KtBody();
        readonly float[] fkV = new float[KtN], fkQ = new float[KtN];
        static readonly Rgba FkDart = new Rgba(0.42f, 0.78f, 1f), FkHotCol = new Rgba(1f, 0.55f, 0.16f), FkInk = new Rgba(0.03f, 0.03f, 0.05f), FkFoe = new Rgba(1f, 0.42f, 0.28f), FkRed = new Rgba(0.85f, 0.2f, 0.16f);

        static bool FkOn(Player p) => FkNow != null && p != null && p.Weapon != null && p.Weapon.Id == WeaponId.FlakCannon;

        /// The body `t` into the script, `kicked` by its own shots.
        void FkPose(float t, float[] v, bool kicked = true)
        {
            for (int k = 0; k < KtN; k++)
                v[k] = FkNow.Body.At(k, t, 0f);
            float calm = Mathf.Sin(FkReal * 2.4f);
            v[KtHand + 2] += 0.35f * calm; v[KtLeft + 2] += 0.35f * calm; v[KtCrouch] += 0.35f * calm;
            if (!kicked)
                return;
            foreach (var b in FkNow.Blasts)
            {
                float a = t - b.T, life = 0.13f + 0.05f * b.Kick;
                if (a < 0f || a > life)
                    continue;
                float k = Mathf.Sqrt(b.Kick) * (1f - a / life) * (1f - a / life);
                Vector3 way = KtWay(v[KtBlade], v[KtBlade + 1]);
                v[KtHand] -= way.x * 5f * k; v[KtHand + 1] -= way.y * 5f * k; v[KtHand + 2] -= way.z * 5f * k - 1.4f * k;
                v[KtBlade + 1] += 11f * k; v[KtLean] -= 9f * k; v[KtTwist] += 7f * k; v[KtCrouch] += 1.6f * k;
            }
        }

        KtBody FkK(Player p)
        {
            var k = fkBody;
            k.Weapon = p.Weapon.Id;
            FkPose(FkT, k.Now);
            k.Stepped = true; k.Walks = false; k.Legs = 9f; k.At = KtClock - 1f; k.LegsOn = 1f; k.Clock = KtClock; k.Path.Clear();
            return k;
        }

        static Vector3 FkOut(float[] v, Vector3 fig, float u)
        {
            var d = KtTurn(v, fig - new Vector3(0f, 0f, KtHips));
            return new Vector3(d.x, d.y, d.z + KtHips + v[KtUp]) * u;
        }
        static Vector3 FkArena(Vector3 px) => new Vector3(FkHome.X + px.x, FkHome.Y + px.y, Mathf.Max(1f, px.z));

        /// The gun's up: it turns over with the barrels, right round if they do.
        static Vector3 FkUp(float round, float up) { round *= Mathf.Deg2Rad; up *= Mathf.Deg2Rad; return new Vector3(-Mathf.Sin(up) * Mathf.Cos(round), -Mathf.Sin(up) * Mathf.Sin(round), Mathf.Cos(up)); }

        /// A place on the gun at `t` (`along` from its grip, `right` of it, `over` it), in the arena.
        Vector3 FkGunAt(float t, float along, float over = 0f, float right = 0f, bool kicked = false)
        {
            FkPose(t, fkQ, kicked);
            Vector3 way = KtWay(fkQ[KtBlade], fkQ[KtBlade + 1]), up = FkUp(fkQ[KtBlade], fkQ[KtBlade + 1]);
            return FkArena(FkOut(fkQ, KtV(fkQ, KtHand) + way * along + up * over + Vector3.Cross(up, way) * right, 18f / 18f * MsHeroU) + FkNow.Base(t));
        }

        float FkPump(float t)
        {
            float c = FkNow.Gun.At(KtCrouch, t, 0f);
            foreach (var b in FkNow.Blasts)
                if (b.Pump > 0f && t > b.T + b.Lag && t < b.T + b.Lag + b.Pump)
                    c = Mathf.Max(c, Mathf.Sin(MathX.Pi * (t - b.T - b.Lag) / b.Pump));
            return Mathf.Clamp01(c);
        }

        void FkPart(string part, Vector3 at, Vector3 x, Vector3 z, Rgba hot = default(Rgba))
        {
            var g = WpFind(part, Kit.Soldier);
            if (g == null)
                return;
            BmPlace(at, x, z);
            bmScale = SdK; bmTint = Rgba.White; bmHot = hot;
            BmDraw(g.M.Part(part, BmLevel), 1f, 0f);
            bmHot = default(Rgba);
        }

        bool FkSoldier(Player p, float r, float t, Rgba col)
        {
            EngFrame(p.Disp, p.Aim, r, t, col.A, 0f);
            if (!PvModelBegin(mO))
                return false;
            float unit = mU;
            MsBeginHere(unit * M3Scale, MsHeroEdge(p.Def.Color));
            HeroLean(p);
            msCast = true;
            var v = FkK(p).Now;
            int role = Mathf.Min((int)p.Role, 2);
            float g = v[KtGrip], pump = FkPump(FkT);
            Vector3 way = KtWay(v[KtBlade], v[KtBlade + 1]), up = FkUp(v[KtBlade], v[KtBlade + 1]), rh = KtV(v, KtHand), lh = KtV(v, KtLeft);
            var body = WpBodyOf(p.Id);
            bool known = body.R.sqrMagnitude > 1f;
            if (known)
                rh = body.R + Vector3.ClampMagnitude(rh - body.R, 27f);
            float fore = FkFore;  // the front hand, as far out along the gun as its arm goes
            if (known)
                while (fore > 9f && (rh + way * fore + up * FkOver - body.L).magnitude > 27f)
                    fore -= 0.25f;
            lh = Vector3.Lerp(lh, rh + way * fore + up * FkOver, g);
            if (known)
                lh = body.L + Vector3.ClampMagnitude(lh - body.L, 27f);
            mU = unit * MsHeroU;
            heroRodR = way; heroRodL = Vector3.Lerp(new Vector3(0.3f, 0f, 0.95f), way, g).normalized; heroTwist = float.NaN; heroBrace = 0f; heroElbowR = Vector3.zero; sdOn = false; sdMoveNow = null;
            MsHero(p, role, rh, lh, true, true, t);
            heroRodL = heroRodR = Vector3.right;
            mU = unit * MsHeroU;
            msGloss = 0.7f; m3Bias = 0f;
            float heat = FkNow.Gun.At(KtCut, FkT, 0f);
            FkPart("FlakCannon", rh, way, up);
            Rgba band = new Rgba(1f, 0.62f, 0.23f).Mix(new Rgba(1f, 0.95f, 0.75f), heat * 0.7f).WithAlpha(0.25f + 0.75f * heat);
            foreach (float x in new[] { 9.4f, 16.4f }) FkPart("FlakBand", rh + way * (x * SdK), way, up, band);
            float held = FkNow.Gun.At(TmCut, FkT, 0f);
            if (held > 0.5f && held < 1.5f) { msGloss = 0.8f; FkRound(lh + new Vector3(1.5f, 0f, -1f), new Vector3(0.45f, 0f, 0.9f)); }
            else if (held > 1.5f) FkDrum(lh + new Vector3(1f, -1f, -5f), new Vector3(0f, 1f, 0f), 5.4f);
            msCast = false;
            MsEnd(MsHeroKey(p.Id, 0), p.Aim, Time.frameCount);
            PvModelEnd();
            FkProps(p);
            return true;
        }

        // --- The light and the blows ---------------------------------------------------------------------------------------------

        readonly List<KtPath> fkPath = new List<KtPath>();

        /// What the barrels or the stock (what hits) left in the air.
        void FkTrail(bool stock, bool glow)
        {
            const float dt = 1f / 600f, life = 0.15f;
            fkPath.Clear();
            for (int i = Mathf.CeilToInt(life / dt); i >= 0; i--)
            {
                float age = i * dt, t = FkNow.Script(FkReal - age), lit = FkReal < age ? 0f : FkNow.Body.At(stock ? TmCut : KtCut, t, 0f);
                if (lit <= 0.02f && fkPath.Count == 0)
                    continue;
                Vector3 a = FkGunAt(t, stock ? -2f : 12f, 0f, 0f, true), b = FkGunAt(t, stock ? -FkStock - 3f : FkMuzzle, 0f, 0f, true);
                if (i > 0 && fkPath.Count > 0 && (b - fkPath[fkPath.Count - 1].Tip).sqrMagnitude < 9f)
                    continue;
                fkPath.Add(new KtPath { In = a, Tip = b, T = KtClock - age, E = lit });
            }
            if (fkPath.Count < 2)
                return;
            EfBegin(new V2(fkPath[0].In.x, fkPath[0].In.y));
            Rgba col = OaGold, deep = new Rgba(0.6f, 0.22f, 0.04f);
            for (int i = 1; i < fkPath.Count; i++)
            {
                KtPath a = fkPath[i - 1], b = fkPath[i];
                float x = a.E * Mathf.Clamp01(1f - (KtClock - a.T) / life), y = b.E * Mathf.Clamp01(1f - (KtClock - b.T) / life);
                if (x + y < 0.01f)
                    continue;
                KtSlice(a, b);
                if (glow) { TmStrip(a.In, b.In, b.Tip, a.Tip, col.WithAlpha(0f), col.WithAlpha(0f), col.WithAlpha(0.3f * y), col.WithAlpha(0.3f * x)); continue; }
                TmStrip(a.In, b.In, b.Tip, a.Tip, deep.WithAlpha(0.04f * x), deep.WithAlpha(0.04f * y), col.WithAlpha(0.6f * y), col.WithAlpha(0.6f * x));
                TmStrip(Vector3.Lerp(a.In, a.Tip, 0.9f), Vector3.Lerp(b.In, b.Tip, 0.9f), b.Tip, a.Tip, OaPale.WithAlpha(0.2f * x), OaPale.WithAlpha(0.2f * y), OaPale.WithAlpha(0.95f * y), OaPale.WithAlpha(0.95f * x));
            }
            EfEnd();
        }

        void FkFx(bool glow)
        {
            if (FkNow == null || !game.Players.Values.Any(FkOn))
                return;
            var m = FkNow;
            FkTrail(true, glow); FkTrail(false, glow);
            foreach (var b in m.Blasts)
            {
                float a = FkReal - m.Real(b.T);
                if (FkT >= b.T && a >= 0f && a < 1.4f)
                    FkBlast(b, a, glow);
            }
            foreach (var q in m.Shells) FkShell(q, glow);
            foreach (var q in m.Booms) FkBoom(q, FkReal - m.Real(q.T), glow);
            m.Fx(this, glow);
            foreach (var b in m.Balls)
            {
                var at = b.At(FkT);
                if (at == null)
                    continue;
                Vector3 q = FkArena(at.Value); var was = b.At(FkT - 0.02f); V2 c = new V2(q.x, q.y); Rgba col = b.Ours(FkT) ? FkDart : FkFoe;
                EfBegin(c, q.z);
                if (glow)
                    EfPuff(c, q.z, 13f, col.WithAlpha(0.5f));
                else
                {
                    if (was != null)
                    {
                        Vector3 w = FkArena(was.Value); w = q + (w - q) * 1.6f;
                        EfBar(q, w, 4.4f, 0.4f, col.WithAlpha(0.8f), col.WithAlpha(0f));
                    }
                    EfBall(c, q.z, 5.4f, col, 10);
                    EfBall(c, q.z + 0.6f, 2.6f, Rgba.White.Mix(col, 0.35f), 8);
                }
                EfEnd();
            }
            foreach (var h in m.Hits)
            {
                float a = FkReal - m.Real(h.T);
                if (FkT < h.T || a < 0f || a > 1.4f || h.Size < 0.05f)
                    continue;
                Vector3 at = FkArena(h.At); int seed = (int)(h.T * 977f + h.At.y); V2 c = new V2(at.x, at.y);
                oaCol = h.Gold ? OaGold : FkDart;
                EfBegin(c, Mathf.Max(6f, at.z));
                switch (h.Kind)
                {
                    case 'h': OaHit(at, h.Dir, h.Size, a, seed, glow); break;
                    case 'p': FkPop(at, h.Size, a, seed, glow); break;
                    case 's': FkSlam(c, h.Size, a, seed, glow); break;
                    case 'w': OaWave(c, h.Size, a, glow); break;
                    default: break;
                }
                EfEnd();
            }
        }

        /// The gun fired: light round the muzzle (no flash drawn), a front of pressure, glowing flechettes, sparks and smoke; then the shell thrown out of its side as it's racked.
        void FkBlast(FlakMock.Blast b, float a, bool glow)
        {
            var m = FkNow; int seed = (int)(b.T * 613f);
            Vector3 at = FkGunAt(b.T, FkMuzzle, 2.6f * SdK * 0.8f); V2 c = new V2(at.x, at.y);
            float dir = b.Dir * Mathf.Deg2Rad, half = b.Half * Mathf.Deg2Rad, el = b.Up * Mathf.Deg2Rad, k = Mathf.Sqrt(b.Kick), ce = Mathf.Cos(el), se = Mathf.Sin(el);
            EfBegin(c, Mathf.Max(6f, at.z));
            for (int i = 0; i < b.Pellets; i++)
            {
                float f = b.Pellets < 2 ? 0f : 2f * i / (b.Pellets - 1f) - 1f, late = b.Sweep == 0f ? 0f : Mathf.Abs(b.Sweep) * (b.Sweep > 0f ? 0.5f + 0.5f * f : 0.5f - 0.5f * f), n = a - late;
                if (n < 0f)
                    continue;
                float s = 1250f * n, g = dir + half * (f * 0.92f + 0.08f * EfNoise(seed + i)), e = el + (b.Flat ? 0.02f : half * 0.7f) * EfNoise(seed + i * 3);
                Vector3 o = b.Sweep == 0f ? at : FkGunAt(b.T + late, FkMuzzle, 3f), d = new Vector3(Mathf.Cos(g) * Mathf.Cos(e), Mathf.Sin(g) * Mathf.Cos(e), Mathf.Sin(e));
                float stop = b.Range - (b.Flat ? 40f : 0f); if (d.z < -0.05f) stop = Mathf.Min(stop, (o.z - 2f) / -d.z);
                if (s - 46f > stop)
                    continue;
                Vector3 head = o + d * Mathf.Min(s, stop), tail = o + d * Mathf.Max(0f, s - 46f);
                float fade = Mathf.Clamp01(1.25f - s / (b.Range + 40f));
                if (glow) { EfPuff(new V2(head.x, head.y), head.z, 7f, FkDart.WithAlpha(0.28f * fade)); continue; }
                Vector3 nose = Vector3.Lerp(head, tail, 0.22f); EfBar(nose, head, 3.4f, 0.4f, FkDart.WithAlpha(fade), FkDart.WithAlpha(fade)); EfBar(nose, tail, 3.4f, 0.3f, FkDart.WithAlpha(0.9f * fade), FkDart.WithAlpha(0f));
                EfBar(nose, head, 1.7f, 0.3f, Rgba.White.WithAlpha(fade), Rgba.White.WithAlpha(fade)); EfBar(nose, Vector3.Lerp(head, tail, 0.6f), 1.7f, 0.2f, Rgba.White.WithAlpha(fade), Rgba.White.WithAlpha(0f));
            }
            Vector3 fwd = new Vector3(Mathf.Cos(dir) * ce, Mathf.Sin(dir) * ce, se);
            if (glow)
            {
                float u = a / 0.13f;
                if (u < 1f)
                    EfPuff(c, at.z, 60f * k * (1f - 0.3f * u), new Rgba(1f, 0.72f, 0.36f, 0.55f * (1f - u)));
                EfEnd();
                return;
            }
            {
                float u = a / 0.2f;
                if (u < 1f && b.Flat)
                    EfWave(c - V2.FromAngle(dir) * 18f, 22f + 74f * k * KnUp(u), 26f * k * (1f - u), new Rgba(1f, 0.88f, 0.66f, 0.55f * (1f - u)), 22, dir - half - 0.18f, 2f * half + 0.36f, 0.2f);
            }
            for (int i = 0; i < 9 * k; i++)  // smoke
            {
                float v = Mathf.Clamp01((a - 0.02f) / (0.55f + 0.3f * Mathf.Abs(EfNoise(seed + i * 5)))), g = dir + (half * 0.8f + 0.1f) * EfNoise(seed + i * 3), far = (14f + 62f * k * Mathf.Abs(EfNoise(seed + i * 7))) * KnUp(v);
                if (v > 0f && v < 1f)
                    EfPuff(c + V2.FromAngle(g) * (far * ce), Mathf.Max(3f, at.z + far * se + 18f * v), 5f + 13f * k * v, new Rgba(0.62f, 0.62f, 0.66f, 0.3f * (1f - v)));
            }
            for (int i = 0; i < 12 * k && a < 0.32f; i++)  // sparks
            {
                float g = dir + (half + 0.15f) * EfNoise(seed + i * 17), sp = (300f + 260f * Mathf.Abs(EfNoise(seed + i * 19))) * k, u = a / 0.32f, l = sp * a * (1f - 0.6f * u), z = at.z + l * se + 26f * EfNoise(seed + i * 23) * u - 60f * u * u;
                if (z < 1f)
                    continue;
                V2 e = V2.FromAngle(g), q = c + e * (l * ce);
                EfBar(new Vector3(q.X, q.Y, z), new Vector3(q.X - e.X * 11f * ce, q.Y - e.Y * 11f * ce, z - 11f * se), 2.2f * (1f - u), 0.3f, new Rgba(1f, 0.9f, 0.6f), FkHotCol.WithAlpha(0f));
            }
            EfEnd();
            if (b.Pump > 0f)
                FkHull(b.T + b.Lag + b.Pump * 0.45f, seed);
        }

        /// An empty shell: out of the gun's side, over and over, a bounce, and it rolls.
        void FkHull(float t, int seed)
        {
            float a = FkReal - FkNow.Real(t);
            if (FkT < t || a < 0f || a > 1.5f)
                return;
            Vector3 o = FkGunAt(t, 9f, 2f, 2f);
            float vz = 150f + 30f * EfNoise(seed), land = (vz + Mathf.Sqrt(vz * vz + 2f * 620f * o.z)) / 620f, z = o.z + vz * a - 310f * a * a, run = Mathf.Min(a, land) + 0.35f * Mathf.Max(0f, a - land) * Mathf.Clamp01(2f - (a - land));
            if (a > land) { float q = a - land, hop = 0.17f; z = q < hop ? 180f * q * (1f - q / hop) * 0.6f : 0f; }
            Vector3 at = new Vector3(o.x + (-18f + 16f * EfNoise(seed + 5)) * run, o.y + (74f + 14f * EfNoise(seed + 9)) * run, Mathf.Max(2.2f, z + 2.2f));
            float g = 17f * Mathf.Min(a, land + 0.12f) + seed, lie = a > land + 0.15f ? 0f : 1f, fade = Mathf.Clamp01((1.5f - a) * 4f);
            Vector3 d = new Vector3(Mathf.Cos(g) * 0.8f, 0.6f * Mathf.Cos(g * 0.7f), Mathf.Sin(g) * lie).normalized;
            EfBegin(new V2(at.x, at.y), at.z);
            EfBar(at - d * 5f, at + d * 5f, 5.4f, 5.4f, new Rgba(0.8f, 0.58f, 0.22f, fade), new Rgba(0.95f, 0.75f, 0.35f, fade));
            EfBar(at - d * 6.4f, at - d * 3.4f, 5.8f, 5.8f, OaGold.WithAlpha(fade), OaGold.WithAlpha(fade));
            EfEnd();
        }

        // --- Shells, bursts and what the moves have of their own -------------------------------------------------------------------

        static readonly Rgba FkFire = new Rgba(1f, 0.5f, 0.16f), FkSteel = new Rgba(0.3f, 0.34f, 0.4f), FkSteelHi = new Rgba(0.52f, 0.57f, 0.64f), FkAmber = new Rgba(1f, 0.72f, 0.3f);

        /// A flak shell, solid (inside a model): its body along `way`, an amber band, a pointed nose.
        void FkRound(Vector3 at, Vector3 way)
        {
            way = way.normalized;
            MsLimb(at - way * 5f, at + way * 3f, 2.9f, 2.9f, FkSteel, 10); MsLimb(at + way * 3f, at + way * 8f, 2.8f, 0.5f, FkSteelHi, 10);
            MsLimb(at - way * 0.6f, at + way * 1.2f, 3.2f, 3.2f, FkAmber, 10); MsLimb(at - way * 6f, at - way * 4.6f, 3.3f, 3.3f, OaGold, 10);
        }

        /// A drum of them, solid: `axis` through its middle, `r` round it.
        void FkDrum(Vector3 at, Vector3 axis, float r, float turned = 0f)
        {
            axis = axis.normalized; Vector3 x = Vector3.Cross(axis, Vector3.forward).normalized, z = Vector3.Cross(x, axis); msGloss = 0.7f;
            MsTube(at - axis * (r * 0.75f), at + axis * (r * 0.75f), axis, x, z, r, r, 16, FkSteel, true);
            foreach (int s in new[] { -1, 1 }) MsTube(at + axis * (s * r * 0.55f - 0.7f), at + axis * (s * r * 0.55f + 0.7f), axis, x, z, r * 1.08f, r * 1.08f, 16, FkAmber, true);
            for (int i = 0; i < 6; i++)
            {
                float g = turned * Mathf.Deg2Rad + i * MathX.Tau / 6f; Vector3 o = at + (x * Mathf.Cos(g) + z * Mathf.Sin(g)) * (r * 0.62f);
                foreach (int s in new[] { -1, 1 }) MsLimb(o + axis * (s * r * 0.7f), o + axis * (s * r * 0.95f), r * 0.2f, r * 0.14f, OaGold, 8);
            }
        }

        /// The drum thrown and the shell laid: models of their own, out on the floor.
        void FkProps(Player p)
        {
            var d = FkNow.Drum == null ? null : FkNow.Drum(FkT); var m = FkNow.Mine == null ? null : FkNow.Mine(FkT);
            if (d == null && m == null)
                return;
            Vector4 q = (d ?? m).Value; V2 at = new V2(FkHome.X + q.x, FkHome.Y + q.y);
            EngFrame(at, 0f, 10f, 0f, 1f, 0f);
            if (!PvModelBegin(at))
                return;
            MsBegin(at, 0f, MsHeroU, new Rgba(1f, 0.8f, 0.5f, 0.8f), 18f); msCast = true;
            if (d != null)
                FkDrum(new Vector3(0f, 0f, q.z), new Vector3(0.25f, 1f, 0f), 8.6f, q.w);
            else
            {
                float g = q.w * Mathf.Deg2Rad; msGloss = 0.8f; Vector3 c = new Vector3(0f, 0f, q.z);
                MsLimb(c + new Vector3(0f, 0f, -3f), c + new Vector3(0f, 0f, 5f), 6.4f, 6.4f, FkSteel, 14); MsLimb(c + new Vector3(0f, 0f, 1.6f), c + new Vector3(0f, 0f, 3.6f), 7f, 7f, FkAmber, 14); MsLimb(c + new Vector3(0f, 0f, 5f), c + new Vector3(0f, 0f, 8f), 3f, 2f, FkSteelHi, 10);
                for (int i = 0; i < 4; i++) { float a = g + i * MathX.Tau / 4f; Vector3 o = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f); MsLimb(c + o * 6f + new Vector3(0f, 0f, 1f), c + o * 11f + new Vector3(0f, 0f, -1f), 1.5f, 1f, FkSteelHi, 7); }
            }
            msCast = false;
            MsEnd(MsHeroKey(p.Id, 5), 0f, Time.frameCount);
            PvModelEnd();
        }

        /// A shell on its way: dark steel with a hot tail, smoke behind it.
        void FkShell(FlakMock.Shell s, bool glow)
        {
            float since = FkReal - FkNow.Real(s.T0), life = FkNow.Real(s.T1) - FkNow.Real(s.T0);
            if (FkT < s.T0 || since > life + 0.5f)
                return;
            Vector3 from = s.From != null ? FkArena(s.From.Value) : FkGunAt(s.T0, FkMuzzle, 2.4f * SdK), to = FkArena(s.To);
            Func<float, Vector3> at = u => { Vector3 q = from + (to - from) * u; q.z += s.Lift * 4f * u * (1f - u); return q; };
            float now = Mathf.Clamp01((FkT - s.T0) / (s.T1 - s.T0)), len = (to - from).magnitude; int n = Mathf.Clamp((int)(len / 13f), 3, 24), seed = (int)(s.T0 * 811f);
            if (!glow)
                for (int i = 0; i < n; i++)
                {
                    float u = (i + 0.5f) / n, a = since - u * life, v = a / 0.42f; if (a < 0f || v >= 1f) continue;
                    Vector3 q = at(u); EfPuff(new V2(q.x + 2f * EfNoise(seed + i), q.y), q.z + 7f * v, (3.4f + 6f * v) * s.Size, new Rgba(0.56f, 0.54f, 0.56f, 0.3f * (1f - v)));
                }
            if (FkT >= s.T1)
                return;
            Vector3 c = at(now), d = (at(Mathf.Min(1f, now + 0.02f)) - at(Mathf.Max(0f, now - 0.02f))).normalized; V2 g = new V2(c.x, c.y);
            EfBegin(g, c.z);
            if (glow) EfPuff(g, c.z, 20f * s.Size, FkFire.WithAlpha(0.6f));
            else
            {
                float back = Mathf.Min(62f * s.Size, now * len);
                EfBar(c, c - d * back, 6.5f * s.Size, 0.6f, FkFire.WithAlpha(0.9f), FkFire.WithAlpha(0f)); EfBar(c, c - d * (back * 0.55f), 3.4f * s.Size, 0.4f, new Rgba(1f, 0.93f, 0.72f), FkFire.WithAlpha(0f));
                EfBar(c - d * (6f * s.Size), c + d * (4f * s.Size), 7.6f * s.Size, 7.6f * s.Size, FkSteel, FkSteelHi); EfBar(c + d * (4f * s.Size), c + d * (11f * s.Size), 7.4f * s.Size, 0.8f, FkSteelHi, FkSteelHi); EfBar(c - d * (2f * s.Size), c + d * (1f * s.Size), 8.4f * s.Size, 8.4f * s.Size, FkAmber, FkAmber);
            }
            EfEnd();
        }

        /// A flak burst: a white pop, fire rolling out of it and going black, shrapnel every way, a ring as wide as it hurts; the black puff hangs.
        void FkBoom(FlakMock.Boom b, float a, bool glow)
        {
            if (FkT < b.T || a < 0f || a > b.Hang + 0.5f)
                return;
            Vector3 at = FkArena(b.At); V2 c = new V2(at.x, at.y); float r = b.R, life = b.Small ? 0.22f : 0.36f, u = Mathf.Clamp01(a / life), grow = KnUp(u), fade = 1f - u; int seed = (int)(b.T * 733f + b.At.y * 3f + b.At.x); bool low = at.z < 20f;
            EfBegin(c, at.z);
            if (glow)
            {
                if (u < 1f) { EfPuff(c, at.z, r * (0.5f + 0.4f * grow), FkFire.WithAlpha(0.75f * fade)); if (!b.Small) EfPuff(c, 3f, r * 0.9f, FkFire.WithAlpha(0.35f * fade)); }
                EfEnd(); return;
            }
            if (!b.Small)
            {
                float cool = Mathf.Clamp01(1f - (a - 0.5f) / 0.6f);
                if (low) { EfDown(); Circle(c, r * 0.4f * KnUp(a / 0.08f), FkInk.WithAlpha(0.55f * cool), 28); EfUp(); }
                if (u < 1f) { EfWave(c, r * grow, (low ? 24f : 9f) * fade + 3f, FkFire.WithAlpha((low ? 0.9f : 0.6f) * fade)); EfWave(c, r * grow * 0.95f, (low ? 11f : 4f) * fade + 2f, OaPale.WithAlpha((low ? 1f : 0.6f) * fade)); }
                if (!low && u < 1f) { EfHoop(c, at.z, r * 0.92f * grow, 6f * fade + 1f, FkAmber.WithAlpha(fade), 36); EfHoop(c, at.z, r * 0.6f * grow, 3f * fade + 0.6f, OaPale.WithAlpha(0.8f * fade), 30); }
            }
            EfEnd();
            int n = b.Small ? 4 : 10; float going = Mathf.Clamp01(1f - (a - 0.35f * b.Hang) / (0.65f * b.Hang));
            if (going > 0f)
                for (int i = 0; i < n; i++)  // fire, then the black puff
                {
                    float g = i * 2.39996f + seed, h = EfNoise(seed + i * 9), o = r * (b.Small ? 0.26f : 0.34f) * (0.45f + 0.55f * Mathf.Sqrt((i + 0.5f) / n)) * (0.35f + 0.65f * KnUp(a / 0.22f)), size = r * (b.Small ? 0.3f : 0.235f) * (0.6f + 0.4f * KnUp(a / 0.2f)) * (1f + 0.22f * h) * (1f + 0.25f * a / b.Hang);
                    EfBillow(new Vector3(c.X + Mathf.Cos(g) * o, c.Y + Mathf.Sin(g) * o, Mathf.Max(size * 0.6f, at.z + r * 0.24f * EfNoise(seed + i * 5) + 9f * a)), size, Mathf.Clamp01(1f - a / (life * (0.7f + 0.5f * Mathf.Abs(h)))), 0.8f * going, FkReal, i * 1.7f + seed);
                }
            EfBegin(c, at.z);
            if (a < 0.1f) EfPuff(c, at.z, r * (b.Small ? 0.62f : 0.55f) * (1f - a / 0.13f), OaPale.WithAlpha(1f - a / 0.12f));
            if (u < 1f)
                for (int i = 0; i < (b.Small ? 7 : 26); i++)  // shrapnel
                {
                    float g = i * 2.39996f + seed, e = low ? 0.15f + 0.8f * Mathf.Abs(EfNoise(seed + i * 13)) : 0.8f * EfNoise(seed + i * 13), l0 = r * (0.2f + 0.8f * grow) * (0.8f + 0.25f * EfNoise(seed + i * 7)); Vector3 d = new Vector3(Mathf.Cos(g) * Mathf.Cos(e), Mathf.Sin(g) * Mathf.Cos(e), Mathf.Sin(e)), p = at + d * l0, q = at + d * (l0 - r * 0.34f * fade);
                    if (p.z > 1f && q.z > 1f) EfBar(p, q, (b.Small ? 2f : 3.2f) * fade + 0.4f, 0.3f, new Rgba(1f, 0.95f, 0.8f, fade), FkFire.WithAlpha(0f));
                }
            EfEnd();
        }

        /// An enemy's shot blown up in the smoke.
        void FkPop(Vector3 at, float k, float a, int seed, bool glow)
        {
            float u = a / 0.24f; if (u >= 1f) return; V2 c = new V2(at.x, at.y);
            if (glow) { EfPuff(c, at.z, (10f + 14f * u) * k, FkFire.WithAlpha(0.7f * (1f - u))); return; }
            EfPuff(c, at.z, 9f * k * (1f - u), FkAmber.WithAlpha(1f - u));
            for (int i = 0; i < 7; i++) { float g = i * MathX.Tau / 7f + seed, e = 0.8f * EfNoise(seed + i); Vector3 d = new Vector3(Mathf.Cos(g) * Mathf.Cos(e), Mathf.Sin(g) * Mathf.Cos(e), Mathf.Sin(e)); EfBar(at + d * (20f * k * KnUp(u)), at + d * (8f * k * KnUp(u)), 2.6f * (1f - u), 0.3f, OaPale.WithAlpha(1f - u), FkFoe.WithAlpha(0f)); }
        }

        /// The laid shell's lamp, and how far it reaches.
        public void FkBlink(Vector3 where, float r, bool glow)
        {
            Vector3 at = FkArena(where); V2 c = new V2(at.x, at.y); float on = Mathf.Pow(0.5f + 0.5f * Mathf.Sin(FkReal * 21f), 3f);
            EfBegin(c, 9f);
            if (glow) EfPuff(c, 9f, 20f, FkFire.WithAlpha(0.7f * on));
            else { EfDown(); Arc(c, r, 1.6f, FkAmber.WithAlpha(0.35f), 48); Arc(c, r * 0.42f, 1.2f, FkAmber.WithAlpha(0.2f + 0.4f * on), 32); EfUp(); EfBall(c, 10f, 2.6f + 1.2f * on, FkFire.Mix(OaPale, on), 8); }
            EfEnd();
        }

        /// Where one comes down: a ring closing on the spot.
        public void FkMark(Vector3 where, float r, float u, bool glow)
        {
            if (glow) return;
            Vector3 at = FkArena(where); V2 c = new V2(at.x, at.y); float on = Mathf.Clamp01(u * 5f);
            EfBegin(c, 2f); EfDown();
            float q = r * (0.42f - 0.28f * u); Circle(c, r, FkFire.WithAlpha(0.05f * on), 40); Arc(c, q, 2f, FkAmber.WithAlpha(0.8f * on), 32);
            for (int i = 0; i < 4; i++) { V2 d = V2.FromAngle(i * MathX.Tau / 4f); Line(c + d * (q * 0.7f), c + d * (q * 1.4f), 2.2f, FkFire.WithAlpha(0.9f * on)); }
            EfUp(); EfEnd();
        }

        /// Clear Skies: the front going out over the floor and through the air.
        public void FkSky(float a, float far, bool glow)
        {
            float u = a / 0.42f; if (a < 0f || u >= 1f) return; float r = far * Mathf.Clamp01(a / 0.32f), fade = Mathf.Clamp01((1f - u) * 2.2f);
            EfBegin(FkHome, 24f);
            EfWave(FkHome, r, glow ? 40f : 30f, FkFire.WithAlpha((glow ? 0.4f : 0.7f) * fade), 56);
            if (!glow) { EfWave(FkHome, r * 0.985f, 12f, OaPale.WithAlpha(0.95f * fade), 56); EfHoop(FkHome, 26f, r, 4f, FkAmber.WithAlpha(0.9f * fade), 56); EfDown(); Circle(FkHome, r, FkFire.WithAlpha(0.07f * fade), 48); EfUp(); }
            EfEnd();
        }

        /// The drum cooking: sparks and smoke out of it, hotter and hotter.
        public void FkFuse(Vector3 where, float hot, bool glow)
        {
            Vector3 at = FkArena(where); V2 c = new V2(at.x, at.y); int fr = (int)(FkReal * 60f);
            EfBegin(c, at.z);
            if (glow) EfPuff(c, at.z - 6f, 10f + 18f * hot, FkFire.WithAlpha(0.15f + 0.55f * hot));
            else
                for (int i = 0; i < 6; i++) { float g = EfNoise(fr * 7 + i) * 3.2f, l = 8f + (8f + 14f * hot) * Mathf.Abs(EfNoise(fr * 3 + i * 5)); Vector3 d = new Vector3(Mathf.Cos(g) * 0.7f, Mathf.Sin(g) * 0.7f, 0.8f); EfBar(at + d * l, at + d * (l * 0.35f), 1.8f, 0.4f, OaPale, FkFire.WithAlpha(0.1f)); }
            EfEnd();
        }


        /// The floor struck: cracks lit from under, a wave standing on it, slabs and dust.
        void FkSlam(V2 at, float r, float a, int seed, bool glow)
        {
            float u = Mathf.Clamp01(a / 0.36f), grow = KnUp(u), fade = 1f - u, cool = Mathf.Clamp01(1f - (a - 0.5f) / 0.8f);
            if (glow)
            {
                EfPuff(at, 6f, r * (0.35f + 0.4f * grow), oaCol.WithAlpha(0.7f * fade * fade));
                EfWave(at, r * grow, 24f * fade + 4f, oaCol.WithAlpha(0.45f * fade));
                return;
            }
            EfDown();
            Circle(at, r * 0.4f * KnUp(a / 0.08f), FkInk.WithAlpha(0.55f * cool), 28);
            for (int i = 0; i < 9; i++)
                FkCrack(at, i * MathX.Tau / 9f + 0.3f * EfNoise(seed + i), r * (0.75f + 0.25f * EfNoise(seed + i * 5)) * KnUp(a / 0.1f), 4, 4.4f, seed + i * 9, a, cool);
            EfUp();
            if (u < 1f)
            {
                EfWave(at, r * grow, 26f * fade + 5f, oaCol.WithAlpha(0.9f * fade));
                EfWave(at, r * grow * 0.97f, 11f * fade + 3f, OaPale.WithAlpha(fade));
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
                FkSlab(at + V2.FromAngle(g) * (r * (0.2f + 1.3f * a) * sp), (150f * a - 330f * a * a) * (0.8f + 0.35f * EfNoise(seed + i * 17)) * Mathf.Min(1.3f, r / 80f), 2.6f + 1.8f * sp, seed + i, a);
            }
        }

        void FkSlab(V2 at, float z, float size, int seed, float a)
        {
            if (z < 0f || a > 0.7f)
                return;
            EfUp(z + 3f);
            EfRock(at, size, seed, new Rgba(0.09f, 0.1f, 0.14f), new Rgba(0.27f, 0.29f, 0.36f), new Rgba(0.56f, 0.6f, 0.7f), oaCol.WithAlpha(0.6f), 1f);
        }

        void FkCrack(V2 at, float g, float len, int n, float wide, int seed, float a, float cool)
        {
            V2 was = at;
            for (int k = 1; k <= n; k++)
            {
                V2 q = at + V2.FromAngle(g + 0.16f * EfNoise(seed + k)) * (len * k / n);
                Line(was, q, wide * (1f - 0.8f * k / n), FkInk.WithAlpha(0.85f * cool));
                if (a < 0.5f)
                    Line(was, q, wide * 0.4f * (1f - 0.8f * k / n), oaCol.WithAlpha(1f - a / 0.5f));
                was = q;
            }
        }

    }
}
