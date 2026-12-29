using System; using System.Collections.Generic; using System.IO; using System.Linq; using System.Reflection; using Arena; using UnityEngine;
// SCATCLIP=<id>[,<every>[,<from>,<to>]] (GPU=1 VIEW=3d; scattermock.sh runs it): a move of the Scattergun's rework acted out by the real figure, gun and enemies in the real arena
// (ScatMock below). A mockup: nothing is played by the game's rules, no damage is dealt; Docs/ScattergunRework.md says what each is. scattermock.sh compiles copies of a few of the
// game's files that ask this one first, so the game itself has nothing of it.
static partial class Shot {
  static bool ScatClip(string name, Action frame) {
    var env = Environment.GetEnvironmentVariable("SCATCLIP"); if (env == null) return false;
    var inv = System.Globalization.CultureInfo.InvariantCulture; Func<string, string, string> var_ = (k, no) => Environment.GetEnvironmentVariable(k) ?? no;
    var q = env.Split(','); int every = q.Length > 1 ? int.Parse(q[1]) : 1; const BindingFlags inst = BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance;
    var g = host.Game; g.Bot = false; g.Enemies.Clear(); g.Bullets.Clear(); g.Zones.Clear(); g.Orbs.Clear(); g.Coins.Clear(); g.Loots.Clear(); g.Patches.Clear(); g.Props.Clear(); g.Minions.Clear(); g.Effects.Clear();
    g.RoomsUp = false; g.Layout = LayoutId.Open; g.LayoutAge = 5f; typeof(Game).GetField("rng", inst).SetValue(g, new System.Random(4));
    var m = ScatMocks.Of(q[0]); V2 home = new V2(640f, 450f); foreach (var o in g.Players.Values.Where(p => p != me)) o.Pos = o.Disp = new V2(150f, 820f);
    me.Kit = Kit.Soldier; foreach (var pl in g.Players.Values) pl.Stats = new Stats(); me.Weapon = Defs.WeaponOf(WeaponId.Scattergun); me.Role = Role.Tank; me.Def = Defs.Get(me.Role); me.MaxHp = me.Hp = 500f; me.Pos = me.Disp = home; me.Aim = 0f;
    foreach (var sl in me.Slots) sl.Id = AbilityId.None;
    var foes = new List<Enemy>(); Func<EnemyType, V2, Enemy> put = (type, at) => { var e = (Enemy)typeof(Game).GetMethod("SpawnEnemyAt", inst).Invoke(g, new object[] { type, at, 0f, 0, false }); e.SpawnT = 0f; e.Spawning = false; e.Pos = e.Disp = at; e.Speed = 0f; e.Hp = e.MaxHp = 1e6f; return e; };
    foreach (var f in m.Foes) foes.Add(put(f.Type, home + ScatMocks.XY(f.At(0f)))); var far = put(EnemyType.Brute, new V2(1500f, 80f));
    float zoom = float.Parse(var_("SXZOOM", m.Zoom.ToString(inv)), inv); int len = q.Length > 3 ? int.Parse(q[3]) : Mathf.RoundToInt(m.RealLen * 60f), from = q.Length > 2 ? int.Parse(q[2]) : 0, n = 0;
    var steps = new List<string>(); var set = new Action<string, object>((k, v) => typeof(ArenaApp).GetField(k, f2).SetValue(app, v)); Input.mousePosition = new Vector3(1275f, 5f, 0f);
    ArenaApp.SxHome = home; ArenaApp.SxNow = m;
    for (int i = -30; i < len; i++) {
      float real = Mathf.Max(0f, i / 60f), t = m.Script(real); ArenaApp.SxT = t; ArenaApp.SxReal = real;
      g.State = MatchState.Fighting; me.Hp = me.MaxHp; me.FireCd = 1f; g.Orbs.Clear(); g.Coins.Clear(); g.Loots.Clear(); g.Bullets.Clear(); g.Effects.Clear();
      foreach (var id in g.Enemies.Keys.ToList()) if (!foes.Contains(g.Enemies[id]) && g.Enemies[id] != far) g.Enemies.Remove(id);
      HostInput = () => new PlayerInput { AimAt = me.Pos + new V2(220f, 0f) }; me.Pos = me.Disp = home + ScatMocks.XY(m.Base(t));
      me.InvulnT = 9f; foreach (var e in foes) e.Pos = e.Disp = new V2(1500f, 820f);  // (out of its way while the game plays its frame)
      Step(host); me.InvulnT = 0f; me.Flash = 0f; me.Pos = me.Disp = home + ScatMocks.XY(m.Base(t)); me.Aim = 0f; far.Pos = far.Disp = new V2(1500f, 80f); far.FireT = 99f;
      for (int k = 0; k < foes.Count; k++) {
        var e = foes[k]; var f = m.Foes[k]; var at = f.At(t); e.Pos = e.Disp = home + ScatMocks.XY(at); e.Hp = e.MaxHp; e.FireT = 99f; e.FrozenT = e.FrostChillT = e.IceT = e.SlowT = 0f; e.StunT = f.Stunned(t) ? 0.2f : 0f;
        e.AirFrom = 0f; e.AirMax = 0.96f; if (at.z < 8f) at.z = 0f; e.AirT = at.z <= 0.3f ? 0f : 0.96f * (1f - Mathf.Asin(Mathf.Clamp(at.z / 60.8f, 0f, 1f)) / MathX.Pi); e.Flash = 0f;
        foreach (var b in f.Blows) if (t >= b.T && real - m.Real(b.T) < 0.09f) e.Flash = 0.1f;
      }
      Time.time += 1f / 60f; Time.unscaledTime += 1f / 60f; Time.deltaTime = Time.unscaledDeltaTime = 1f / 60f; Time.frameCount++;
      V2 shake = V2.Zero; foreach (var v in m.Hits) { float a = real - m.Real(v.T); if (a >= 0f && a < 0.22f) shake += V2.FromAngle(a * 95f + v.T * 7f) * (v.Shake * (1f - a / 0.22f)); }
      foreach (var b in m.Blasts) { float a = real - m.Real(b.T); if (a >= 0f && a < 0.3f) shake += V2.FromAngle(b.Dir * Mathf.Deg2Rad) * (b.Kick * 9f * (1f - a / 0.3f) * (1f - a / 0.3f)); }  // (your own shot pushes the picture along your aim, as today)
      var lean = (V2)typeof(ArenaApp).GetField("tdLean", f2).GetValue(app); set("camZoom", zoom); set("camFocus", home + m.Look - new V2(lean.X, -lean.Y) + shake); set("trauma", 0f);
      if (i >= from && (i - from) % every == 0) { GpuRecord(name + "-" + n++.ToString("0000"), true, frame); steps.Add(var_("SXLABEL", "0") == "1" ? t.ToString("0.00") : ""); }
      else { Graphics.Card = (a, x, y, z) => { }; frame(); Graphics.Card = null; }
      GL.Tris.Clear(); GUI.Log.Clear();
    }
    File.WriteAllLines(name + ".steps", steps); Console.Error.WriteLine("{0} frames", n); Environment.Exit(0); return true;
  }
}

namespace Arena
{
    /// A move of the mockup. Body: KatanaMoves.cs's pose language: h the right hand on the grip, b the way the barrels point (round, up), g how far the left hand is on the pump, l where
    /// it is otherwise, the feet, the chest and the whole body; e and E the light the barrels and the stock leave. Gun: c the pump racked back (0 to 1), e the barrels' heat, E a shell in
    /// the left hand. In the figure's units (1.04 px), in the frame that turns, tips and lifts with the body. Everything else in px from where it began: x ahead, y to its right, z up.
    public sealed class ScatMock
    {
        internal ArenaApp.KtClip Body, Gun = new ArenaApp.KtClip("c 0 0");
        public float Len, Zoom = 3.6f;
        public V2 Look = new V2(70f, -14f);
        public Func<float, Vector3> Base = t => Vector3.zero;
        public List<Foe> Foes = new List<Foe>(); public List<Hit> Hits = new List<Hit>(); public List<Ball> Balls = new List<Ball>(); public List<Blast> Blasts = new List<Blast>();
        public Action<ArenaApp, bool> Fx = (a, glow) => { };   // the move's own (a grenade, fire)

        /// One it does something to: where it stands, then every blow that moved it.
        public sealed class Foe
        {
            public EnemyType Type = EnemyType.Grunt; public Vector3 Stand; public List<Blow> Blows = new List<Blow>(); public float Dizzy = 0.25f;
            public Func<float, Vector3> Held; public float HeldFrom = 99f, HeldTo = 99f;  // on the end of the gun
            public Vector3 At(float t)
            {
                if (t >= HeldFrom && t < HeldTo) return Held(t);
                Vector3 p = t >= HeldTo ? Held(HeldTo) : Stand; float up = p.z; if (t >= HeldTo) up *= Mathf.Clamp01(1f - (t - HeldTo) / 0.3f);
                foreach (var b in Blows) if (t > b.T && (b.T >= HeldTo || t < HeldFrom || HeldTo > 90f || t < HeldTo)) { float u = Mathf.Clamp01((t - b.T) / b.Dur), o = 1f - (1f - u) * (1f - u) * (1f - u); p += b.Go * o; up += b.Up * Mathf.Sin(MathX.Pi * Mathf.Clamp01(u * 1.1f)); }
                p.z = up; return p;
            }
            public bool Stunned(float t) => Blows.Any(b => b.Stun >= 0.4f && t >= b.T && t < b.T + b.Stun) || t >= HeldFrom && t < HeldTo + 0.6f;
        }
        public struct Blow { public float T, Dur, Up, Stun; public Vector3 Go; }
        public sealed class Hit { public float T, Size = 1f, Dir, Stop = 0.03f, Shake = 2.5f; public Vector3 At; public char Kind = 'h'; public bool Gold; }  // h a blow, s the floor struck, w a wave, c a wall of force, b a shot turned
        public sealed class Ball { public Func<float, Vector3?> At; public Func<float, bool> Ours = t => false; }  // a shot
        /// The gun fired: `Dir` round and `Up`, degrees; `Half` the cone's; `Sweep`: its pellets go one after another across the cone over that long. `Kick` 1: today's.
        public sealed class Blast { public float T, Dir, Up, Range = 190f, Half = 15f, Sweep, Kick = 1f, Stop = 0.03f, Pump = 0.22f, Lag = 0.13f; public int Pellets = 9; public bool Hot, Flat = true; }

        public float Script(float real) { float t = real; foreach (var h in stops) if (t > h.x) t = Mathf.Max(h.x, t - h.y); return t; }
        public float Real(float t) { float r = t; foreach (var h in stops) if (h.x < t) r += h.y; return r; }
        List<Vector2> stops = new List<Vector2>();
        public void Done() { stops = Hits.Select(h => new Vector2(h.T, h.Stop)).Concat(Blasts.Select(b => new Vector2(b.T, b.Stop))).Where(v => v.y > 0f).OrderBy(v => v.x).ToList(); }
        public float RealLen => Real(Len);

        /// A blast, and what it does to everyone in its cone: `push` px at the muzzle, less further off.
        public Blast Fire(float t, float dir = 0f, float push = 30f, float range = 190f, float half = 15f, float kick = 1f, float up = 6f, float stun = 0.2f, float stop = 0.03f, float sweep = 0f, float pump = 0.22f, float aimUp = 0f, bool flat = true, int pellets = 9, float size = 0.8f, float lag = 0.13f)
        {
            var b = new Blast { T = t, Dir = dir, Up = aimUp, Range = range, Half = half, Kick = kick, Stop = stop, Sweep = sweep, Pump = pump, Flat = flat, Pellets = pellets, Lag = lag }; Blasts.Add(b);
            if (!flat) return b;
            Vector3 o = Base(t);
            foreach (var f in Foes)
            {
                Vector3 d = f.At(t) - o; float r = Mathf.Sqrt(d.x * d.x + d.y * d.y), a = Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg - dir; a -= 360f * Mathf.Round(a / 360f);
                if (r > range + 14f || Mathf.Abs(a) > half + Mathf.Atan2(16f, r) * Mathf.Rad2Deg) continue;
                float near = Mathf.Clamp01(1.25f - 0.75f * r / range), go = t + Mathf.Max(0f, r - 50f) / 1300f + (sweep != 0f ? Mathf.Abs(sweep) * Mathf.Clamp01(0.5f + Mathf.Sign(sweep) * a / (2f * half)) : 0f); Vector3 e = new Vector3(d.x / r, d.y / r, 0f);
                f.Blows.Add(new Blow { T = go, Dur = 0.26f + 0.18f * near, Go = e * (push * near), Up = up * near, Stun = stun }); Hits.Add(new Hit { T = go, At = f.At(t) - e * 9f + new Vector3(0f, 0f, 24f), Size = size * (0.7f + 0.5f * near), Dir = Mathf.Atan2(e.y, e.x), Stop = 0f, Shake = 0f, Gold = r < 120f });
            }
            return b;
        }
        /// Everyone within `r` of `at`, thrown out from it.
        public void Round(float t, Vector3 at, float r, float push, float up, float stun, float lag = 0f, float blow = 0.8f)
        {
            foreach (var f in Foes)
            {
                Vector3 d = f.At(t) - at; d.z = 0f; float l = Mathf.Max(1f, d.magnitude); if (l > r + 12f) continue;
                Vector3 e = d / l; float go = t + lag * l / r; f.Blows.Add(new Blow { T = go, Dur = 0.45f, Go = e * push, Up = up, Stun = stun });
                if (blow > 0f) Hits.Add(new Hit { T = go, At = f.At(t) + new Vector3(-e.x * 8f, -e.y * 8f, 22f), Size = blow, Dir = Mathf.Atan2(e.y, e.x), Stop = 0f, Shake = 0f, Gold = true });
            }
        }
    }

    public static class ScatMocks
    {
        public static V2 XY(Vector3 v) => new V2(v.x, v.y);  // (it looks along x: its right is down the screen)
        static Vector3 V(float x, float y, float z = 0f) => new Vector3(x, y, z);
        static float S(float t, float a, float b) { float u = Mathf.Clamp01((t - a) / (b - a)); return u * u * (3f - 2f * u); }
        static float L(float t, float a, float b) => Mathf.Clamp01((t - a) / (b - a));
        static float Out(float t, float a, float b) { float u = 1f - L(t, a, b); return 1f - u * u * u; }
        static float Hop(float t, float a, float b) => Mathf.Sin(MathX.Pi * L(t, a, b));
        static Vector3 Mix(Vector3 a, Vector3 b, float u) => a + (b - a) * u;
        static bool On(float t, float a, float b) => t >= a && t < b;
        static ArenaApp.KtClip C(string s) => new ArenaApp.KtClip(s);
        static ScatMock.Hit H(float t, float x, float y, float size = 1f, float dir = 0f, float stop = 0.04f, float shake = 3f, float z = 24f, char kind = 'h', bool gold = false) => new ScatMock.Hit { T = t, At = V(x, y, z), Size = size, Dir = dir, Stop = stop, Shake = shake, Kind = kind, Gold = gold };
        static void Stand(ScatMock m, params float[] xy) { for (int i = 0; i < xy.Length; i += 2) m.Foes.Add(new ScatMock.Foe { Stand = V(xy[i], xy[i + 1]) }); }

        // The rifleman's stance: the stock in the right shoulder, the left foot ahead
        const string H0 = "13 7.5 28", B0 = "0 0", L0 = "16 -8 24", R0 = "-9 8 0", F0 = "10 -7 0";
        // From the hip
        const string Hh = "5 12 20";

        public static ScatMock Of(string id) { var m = Make(id); m.Hits.Sort((a, b) => a.T.CompareTo(b.T)); m.Done(); return m; }
        static ScatMock Make(string id)
        {
            ScatMock m;
            switch (id)
            {
                // ---- Fire: Breach and Clear. A blast, the stock across the jaw, a blast in the same breath, then the muzzle in its gut: up it goes, and off ----
                case "breach":
                    m = new ScatMock
                    {
                        Len = 2.45f, Look = new V2(86f, -22f), Zoom = 3.9f,
                        Body = C("h 0 " + H0 + ",.44 " + H0 + ",.54 6 14 27,.62 14 12 28,.68 24 -2 30,.75 14 -12 31,.88 11 -4 29,.98 13 7 28,1.2 12 8 27,1.36 2 12 17,1.44 4 11 17,1.51 23 4 21,1.62 22 4 26,1.76 20 4 31,1.95 16 6 29,2.2 " + H0
                            + "|b 0 " + B0 + ",.44 0 0,.54 -50 20,.62 -105 8,.68 -178 2,.75 -222 14,.85 -205 24,.94 -60 16,1.0 0 0,1.2 0 0,1.36 0 14,1.44 0 14,1.51 0 10,1.62 0 30,1.76 0 58,1.9 0 50,2.15 0 0|g 0 1|l 0 " + L0
                            + "|w 0 36,.44 36,.56 52,.68 -46,.75 -58,.86 -44,.98 30,1.2 34,1.38 50,1.51 -6,1.76 0,2.2 36|n 0 4,.12 6,.44 5,.56 2,.68 20,.8 16,.98 8,1.2 8,1.38 18,1.51 30,1.66 8,1.78 -10,1.95 -4,2.2 4|c 0 2,.44 3,.56 6,.68 5,.98 5,1.36 13,1.44 13,1.51 10,1.66 3,1.78 2,2.2 2|s 0 0,.68 6,.98 0"
                            + "|R 0 " + R0 + ",.5 " + R0 + ",.58 2 8 7,.67 18 7 0,.86 18 7 0,.94 6 9 4,1.02 -8 9 0,1.4 -10 9 0,1.46 4 8 6,1.52 16 7 0,1.9 16 7 0,2.05 2 9 5,2.2 " + R0 + "|L 0 " + F0 + ",.02 4 -7 5,.1 13 -8 0,.5 13 -8 0,.67 -8 -8 0,.92 -4 -8 0,1.02 13 -8 0,1.4 13 -8 0,1.52 -8 -9 0,1.95 -8 -9 0,2.08 2 -8 5,2.2 " + F0
                            + "|E 0 0,.57 0,.6 1,.75 1,.8 0|e 0 0"),
                        Base = t => V(8f * S(t, 0.02f, 0.11f) + 44f * S(t, 0.53f, 0.67f) + 8f * S(t, 0.9f, 1.0f) + 34f * S(t, 1.4f, 1.51f) - 10f * Out(t, 1.7f, 1.95f), 0f),
                    };
                    Stand(m, 104f, 0f, 142f, -34f, 150f, 30f, 192f, -6f);
                    m.Fire(0.12f, 0f, 16f, 180f, 15f);
                    { var f = m.Foes[0]; Vector3 at = f.At(0.675f); f.Blows.Add(new ScatMock.Blow { T = 0.675f, Dur = 0.2f, Go = V(5f, -9f), Up = 5f, Stun = 0.6f }); m.Hits.Add(H(0.675f, at.x - 8f, at.y, 1.25f, -1.2f, 0.07f, 6f, 29f, 'h', true)); }
                    m.Fire(1.02f, 0f, 24f, 170f, 15f, 1.1f, 8f, 0.6f, 0.04f);
                    {
                        var f = m.Foes[0]; Vector3 hold = f.At(1.51f); f.HeldFrom = 1.51f; f.HeldTo = 1.76f; f.Held = t => V(Mathf.Lerp(hold.x, m.Base(t).x + 50f, S(t, 1.51f, 1.74f)), Mathf.Lerp(hold.y, 2f, S(t, 1.51f, 1.62f)), 40f * S(t, 1.55f, 1.75f));
                        m.Hits.Add(H(1.512f, hold.x - 10f, hold.y, 1f, 0f, 0.06f, 5f, 24f, 'h', true)); m.Fire(1.76f, 0f, 0f, 170f, 15f, 1.9f, 0f, 0f, 0.12f, aimUp: 40f, flat: false, pellets: 14); m.Hits.Add(H(1.761f, m.Base(1.76f).x + 46f, 0f, 1.7f, 0f, 0f, 8f, 62f, 'h', true));
                        f.Blows.Add(new ScatMock.Blow { T = 1.762f, Dur = 0.55f, Go = V(150f, -10f), Up = 22f, Stun = 1f });
                        for (int i = 1; i < 4; i++) { var o = m.Foes[i]; Vector3 at = o.At(1.92f); float go = 1.85f + 0.05f * i; o.Blows.Add(new ScatMock.Blow { T = go, Dur = 0.4f, Go = V(26f, at.y < 0f ? -34f : 34f), Up = 20f, Stun = 0.8f }); m.Hits.Add(H(go, at.x - 6f, at.y, 0.9f, at.y < 0f ? -0.8f : 0.8f, 0f, 2f, 24f)); }
                    }
                    return m;

                // ---- Fire: Slamfire. Fire held: it walks into them, every blast sooner than the last, the sixth the big one; then two shells thumbed in ----
                case "slamfire":
                    m = new ScatMock
                    {
                        Len = 2.9f, Look = new V2(112f, -14f), Zoom = 3.5f,
                        Body = C("h 0 " + H0 + ",.1 13 8 27,.5 11 10 24,1.0 9 11 22,1.4 7 12 21,1.7 7 12 21,1.78 2 13 20,1.95 7 12 22,2.1 11 9 23,2.62 11 9 23,2.85 " + H0 + "|b 0 " + B0 + ",1.72 0 0,1.95 0 4,2.1 -28 18,2.62 -28 18,2.85 0 0|g 0 1,1.96 1,2.05 0,2.62 0,2.74 1"
                            + "|l 0 " + L0 + ",1.96 20 -4 22,2.06 4 -10 16,2.13 4 -10 16,2.22 17 1 22,2.28 19 1 23,2.36 4 -10 16,2.41 4 -10 16,2.5 17 1 22,2.56 19 1 23,2.7 24 -2 26|w 0 36,.5 30,1.0 24,1.45 20,1.72 18,1.8 34,2.1 22,2.6 22,2.85 36|n 0 4,.12 8,.5 10,1.0 14,1.45 20,1.7 24,1.78 -12,1.95 -4,2.1 12,2.6 12,2.85 4"
                            + "|c 0 2,.5 4,1.0 6,1.45 8,1.7 11,1.78 7,1.95 3,2.1 5,2.6 5,2.85 2|R 0 " + R0 + ",.2 -9 8 0,.36 4 8 7,.5 13 8 0,.68 2 8 0,.86 -8 8 0,.96 4 8 7,1.06 13 8 0,1.18 3 8 0,1.34 -8 8 0,1.54 -10 9 0,1.6 -4 9 6,1.68 -13 10 0,2.0 -13 10 0,2.2 -8 9 0,2.9 " + R0
                            + "|L 0 " + F0 + ",.04 8 -7 6,.13 14 -7 0,.36 2 -7 0,.5 -8 -7 0,.66 4 -7 7,.82 13 -7 0,1.0 1 -7 0,1.08 -8 -7 0,1.16 4 -7 7,1.26 13 -7 0,1.44 6 -8 0,1.68 16 -9 0,2.0 16 -9 0,2.2 10 -7 0"),
                        Gun = C("c 0 0|E 0 0,2.09 0,2.12 1,2.24 1,2.27 0,2.37 0,2.4 1,2.52 1,2.55 0|e 0 0,.8 .1,1.5 .6,1.75 1,2.9 .1"),
                        Base = t => V(16f * S(t, 0.04f, 0.13f) + 18f * S(t, 0.36f, 0.5f) + 18f * S(t, 0.66f, 0.82f) + 18f * S(t, 0.95f, 1.06f) + 16f * S(t, 1.15f, 1.26f) - 20f * Out(t, 1.72f, 2.0f), 0f),
                    };
                    Stand(m, 104f, 4f, 132f, -30f, 140f, 34f, 176f, 0f, 190f, -44f);
                    { var ts = new[] { 0.15f, 0.53f, 0.85f, 1.1f, 1.3f }; for (int i = 0; i < 5; i++) m.Fire(ts[i], 0f, 16f, 185f, 17f - i, 0.75f + 0.05f * i, 4f, 0.12f, 0.02f, pump: i < 4 ? (ts[i + 1] - ts[i]) * 0.5f : 0.15f, lag: i < 4 ? (ts[i + 1] - ts[i]) * 0.3f : 0.1f); }
                    m.Fire(1.72f, 0f, 84f, 215f, 21f, 2.1f, 34f, 0.8f, 0.11f, pellets: 18, size: 1.25f, lag: 0.16f);
                    return m;

                // ---- Fire: Spin Cock. One hand on it: swept across them, spun round the hand to load it, swept back, spun again, and the last into the floor at their feet ----
                case "spincock":
                    m = new ScatMock
                    {
                        Len = 2.2f, Look = new V2(74f, -18f), Zoom = 3.8f,
                        Body = C("h 0 " + H0 + ",.1 16 4 26,.17 21 -4 26,.28 20 15 26,.38 13 17 28,.6 13 17 27,.7 17 14 26,.77 21 13 26,.88 20 -5 26,.98 14 -2 29,1.2 14 2 31,1.3 6 5 46,1.38 8 4 44,1.45 17 4 27,1.6 16 4 30,1.85 14 6 29,2.15 " + H0
                            + "|b 0 " + B0 + ",.1 -40 0,.17 -52 0,.28 46 0,.38 42 20,.6 40 358,.7 50 360,.77 52 360,.88 -44 360,.98 -24 382,1.2 0 720,1.3 0 775,1.38 0 745,1.45 0 662,1.6 0 684,1.85 0 716,2.15 0 720|g 0 1,.03 1,.1 0,1.22 0,1.3 1"
                            + "|l 0 " + L0 + ",.1 10 -14 22,.28 -8 -17 24,.6 -6 -16 25,.77 4 -15 23,.88 -4 -19 26,1.1 2 -15 28,1.3 14 -4 48|w 0 36,.1 -20,.17 -34,.28 34,.4 40,.62 40,.77 42,.88 -30,1.0 -22,1.2 4,1.3 14,1.45 -4,1.8 8,2.15 36"
                            + "|n 0 4,.17 12,.28 12,.45 4,.77 13,.88 13,1.05 2,1.3 -16,1.45 40,1.6 26,1.85 14,2.15 4|c 0 2,.17 6,.28 6,.45 3,.77 7,.88 7,1.05 5,1.18 10,1.32 0,1.45 14,1.65 11,2.15 2|u 0 0,1.2 0,1.32 15,1.38 14,1.45 0|s 0 0,.17 6,.28 -6,.77 -6,.88 6,1.05 0"
                            + "|R 0 " + R0 + ",.7 -9 8 0,.75 4 8 6,.82 15 8 0,1.2 15 8 0,1.32 6 7 9,1.45 14 9 0,1.75 14 9 0,1.95 2 9 5,2.15 " + R0 + "|L 0 " + F0 + ",.08 10 -8 6,.16 17 -8 0,.72 17 -8 0,.84 4 -9 0,1.2 4 -9 0,1.32 -4 -8 9,1.45 -12 -9 0,1.8 -12 -9 0,2.0 0 -8 5,2.15 " + F0),
                        Gun = C("c 0 0|e 0 0"),
                        Base = t => V(16f * S(t, 0.07f, 0.17f) + 16f * S(t, 0.73f, 0.83f) + 26f * S(t, 1.2f, 1.45f), 0f),
                    };
                    Stand(m, 82f, -52f, 100f, -14f, 98f, 26f, 76f, 58f, 134f, 4f);
                    m.Fire(0.17f, 0f, 20f, 160f, 48f, 0.8f, 6f, 0.25f, 0.02f, sweep: 0.11f, pump: 0f, pellets: 15); m.Fire(0.77f, 0f, 18f, 160f, 48f, 0.8f, 6f, 0.25f, 0.02f, sweep: -0.11f, pump: 0f, pellets: 15);
                    m.Fire(1.46f, 0f, 0f, 40f, 30f, 1.3f, 0f, 0f, 0f, pump: 0f, aimUp: -58f, flat: false, pellets: 12);
                    m.Hits.Add(H(1.462f, m.Base(1.46f).x + 52f, 0f, 96f, 0f, 0.13f, 12f, 0f, 's', true)); m.Round(1.463f, V(m.Base(1.46f).x + 30f, 0f), 112f, 44f, 40f, 0.9f, 0.05f);
                    return m;

                // ---- Alt: Skeet. Today's shock grenade tossed up over them, and shot out of the air ----
                case "skeet":
                    {
                        m = new ScatMock
                        {
                            Len = 2.1f, Look = new V2(108f, -34f), Zoom = 3.4f,
                            Body = C("h 0 " + H0 + ",.12 5 13 20,.5 5 13 20,.66 10 9 27,.76 12 8 29,1.1 12 8 29,1.45 " + H0 + "|b 0 " + B0 + ",.12 14 -22,.45 14 -18,.66 0 30,.76 0 31,1.05 0 28,1.45 0 0|g 0 1,.03 1,.1 0,.62 0,.72 1"
                                + "|l 0 " + L0 + ",.12 3 -10 17,.18 3 -10 16,.28 4 -14 13,.36 19 -9 38,.42 14 -9 46,.52 14 -9 42,.66 24 -3 34|w 0 36,.12 10,.26 -14,.36 38,.5 34,.72 34,1.45 36|n 0 4,.12 12,.28 18,.37 -8,.5 -8,.72 -12,1.0 -10,1.45 4|c 0 2,.15 5,.28 9,.37 1,.6 3,1.45 2"
                                + "|R 0 " + R0 + ",1.45 " + R0 + "|L 0 " + F0 + ",.2 10 -7 0,.28 8 -7 5,.36 14 -8 0,1.2 14 -8 0,1.45 " + F0),
                        };
                        Stand(m, 122f, -12f, 150f, 34f, 176f, -40f, 198f, 14f, 108f, 52f, 232f, -20f);
                        const float up = 0.35f, bang = 0.86f; Vector3 top = V(152f, 0f, 100f); Func<float, Vector3> gren = t => { float u = L(t, up, 0.95f); return V(Mathf.Lerp(20f, 160f, u), Mathf.Lerp(-10f, 0f, u), 42f + 62f * Mathf.Sin(MathX.Pi * 0.62f * u)); }; top = gren(bang);
                        m.Fire(0.84f, 0f, 0f, 150f, 5f, 1.1f, 0f, 0f, 0.02f, aimUp: 29f, flat: false);
                        m.Hits.Add(H(bang, top.x, top.y, 1.6f, 0f, 0.09f, 9f, top.z)); m.Round(bang + 0.01f, V(top.x, 0f), 120f, 14f, 9f, 2f, 0.06f, 0.6f);
                        var struck = m.Foes.Select(f => new { f, at = f.At(bang + 0.05f) }).ToList();
                        m.Fx = (a, glow) => { float t = ArenaApp.SxT; if (On(t, 0.14f, bang)) a.SxGrenade(t < up ? (Vector3?)null : gren(t), t < up ? 0f : t - up, glow); a.SxShock(top, 120f, ArenaApp.SxReal - m.Real(bang), struck.Select(x => x.f.At(t)).ToList(), glow); };
                        return m;
                    }

                // ---- Alt: Dragon's Breath. A red shell thumbed in, racked, feet planted: a long roar of fire swept across them, and the floor goes on burning ----
                case "dragon":
                    m = new ScatMock
                    {
                        Len = 2.9f, Look = new V2(112f, -14f), Zoom = 3.4f,
                        Body = C("h 0 " + H0 + ",.12 10 9 24,.42 10 9 24,.6 6 12 21,.7 7 12 21,.76 3 13 21,1.5 3 13 21,1.75 8 11 23,2.3 " + H0 + "|b 0 " + B0 + ",.12 -24 14,.42 -24 14,.6 -16 0,.74 -17 0,1.12 2 0,1.46 17 0,1.75 6 6,2.3 0 0|g 0 1,.04 1,.12 0,.4 0,.5 1"
                            + "|l 0 " + L0 + ",.1 4 -10 16,.17 4 -10 16,.28 17 1 22,.34 19 1 23,.44 22 0 24|w 0 36,.2 22,.6 20,.74 10,1.1 26,1.46 40,1.8 30,2.3 36|n 0 4,.2 14,.55 10,.74 4,.8 12,1.46 12,1.65 0,2.3 4|c 0 2,.2 5,.55 8,.74 9,1.46 9,1.8 4,2.3 2"
                            + "|R 0 " + R0 + ",.5 " + R0 + ",.58 -11 9 5,.66 -15 11 0,1.7 -15 11 0,2.0 -9 9 0|L 0 " + F0 + ",.6 12 -8 0,.66 14 -10 0,1.7 14 -10 0,2.3 " + F0),
                        Gun = C("c 0 0,.5 0,.55 1,.6 1,.65 0|E 0 0,.13 0,.16 1,.3 1,.33 0|e 0 0,.72 0,.8 1,1.5 1,3 .2"),
                        Base = t => V(-16f * S(t, 0.76f, 1.5f), 0f),
                    };
                    Stand(m, 104f, -30f, 122f, 6f, 112f, 42f, 158f, -44f, 168f, 16f, 206f, -10f);
                    foreach (var f in m.Foes) { Vector3 p = f.Stand; float a = Mathf.Atan2(p.y, p.x) * Mathf.Rad2Deg, go = 0.82f + Mathf.Clamp01((a + 17f) / 34f) * 0.5f + p.x / 1500f; for (int i = 0; i < 4 && go + 0.11f * i < 1.6f; i++) { f.Blows.Add(new ScatMock.Blow { T = go + 0.11f * i, Dur = 0.2f, Go = p.normalized * 6f, Up = 2f, Stun = 0.15f }); } }
                    m.Hits.Add(H(0.76f, 40f, 0f, 0.01f, 0f, 0.05f, 6f, 22f)); for (int i = 1; i < 7; i++) m.Hits.Add(H(0.76f + 0.11f * i, 40f, 0f, 0.01f, 0f, 0f, 2.6f, 22f));
                    m.Fx = (a, glow) => a.SxDragon(m, 0.76f, 1.46f, -17f, 17f, 205f, glow);
                    return m;

                // ---- Alt: Overpump. Alt held: racked again and again, each one more shell in the chamber; let go, and all of them go at once ----
                case "overpump":
                    m = new ScatMock
                    {
                        Len = 2.45f, Look = new V2(84f, -14f), Zoom = 2.95f,
                        Body = C("h 0 " + H0 + ",.1 9 10 24,.9 7 12 21,1.2 6 12 20,1.3 5 12 20,1.42 -2 14 23,1.75 4 12 24,2.4 " + H0 + "|b 0 " + B0 + ",.1 -8 6,.18 -8 11,.28 -6 4,.4 -6 10,.5 -4 3,.62 -4 9,.72 -3 2,.84 -3 8,.94 0 0,1.3 0 0,1.4 0 24,1.7 0 12,2.4 0 0|g 0 1"
                            + "|w 0 36,.9 30,1.3 26,1.42 48,1.8 40,2.4 36|n 0 4,.1 8,.18 2,.3 9,.4 4,.52 12,.62 7,.74 15,.84 10,.96 18,1.3 22,1.4 -22,1.75 -8,2.4 4|c 0 2,.3 5,.52 7,.74 9,.96 12,1.3 13,1.42 8,1.8 5,2.4 2"
                            + "|R 0 " + R0 + ",.94 " + R0 + ",1.02 -12 10 5,1.1 -16 11 0,2.0 -16 11 0,2.4 " + R0 + "|L 0 " + F0 + ",.98 12 -8 0,1.1 14 -10 0,2.0 14 -10 0,2.4 " + F0),
                        Gun = C("c 0 0,.1 0,.17 1,.21 1,.28 0,.33 0,.4 1,.43 1,.5 0,.55 0,.62 1,.65 1,.72 0,.77 0,.84 1,.87 1,.94 0|e 0 0,.28 .12,.5 .35,.72 .65,.94 1,1.3 1,2.75 .3"),
                        Base = t => V(-84f * Out(t, 1.31f, 1.8f), 0f),
                    };
                    Stand(m, 78f, 2f, 112f, -34f, 116f, 32f, 156f, -10f, 172f, 42f, 196f, -48f);
                    m.Fire(1.3f, 0f, 120f, 250f, 32f, 3f, 48f, 1.2f, 0.15f, pellets: 34, size: 1.5f, pump: 0.26f, lag: 0.5f); m.Hits.Add(H(1.302f, 46f, 0f, 190f, 0f, 0f, 13f, 22f, 'c', true));
                    m.Fx = (a, glow) => { for (int i = 0; i < 4; i++) a.SxRack(0.28f + 0.22f * i, i, glow); };
                    return m;

                // ---- Alt: Blast Jump. Both feet, the muzzle at the floor: over their heads, one down on them on the way, and a landing ----
                case "blastjump":
                    m = new ScatMock
                    {
                        Len = 2f, Look = new V2(138f, -34f), Zoom = 3f,
                        Body = C("h 0 " + H0 + ",.14 6 11 27,.24 7 10 22,.34 6 11 30,.5 12 8 32,.68 16 6 27,.8 14 7 34,1.0 16 6 36,1.12 13 9 22,1.4 12 9 22,1.85 " + H0 + "|b 0 " + B0 + ",.14 0 -40,.24 0 -66,.34 0 -34,.5 0 -50,.68 0 -64,.8 0 -30,1.0 0 10,1.12 0 -8,1.85 0 0|g 0 1"
                            + "|w 0 36,.24 14,.68 8,1.12 16,1.85 36|n 0 4,.12 20,.24 32,.36 -6,.52 14,.68 30,.8 6,1.0 0,1.12 40,1.4 26,1.85 4|c 0 2,.12 12,.24 15,.34 -2,1.0 0,1.12 16,1.4 12,1.85 2|u 0 0,.24 0,.38 48,.54 84,.68 92,.82 84,.96 50,1.12 0|p 0 0,.24 0,.5 12,.68 18,.95 -4,1.12 0"
                            + "|R 0 " + R0 + ",.24 -8 9 0,.4 -12 8 -3,.62 2 8 9,.85 4 8 9,1.0 4 9 1,1.12 10 10 0,1.5 10 10 0,1.85 " + R0 + "|L 0 " + F0 + ",.24 8 -8 0,.4 -4 -7 -2,.62 10 -7 12,.85 10 -7 10,1.0 6 -9 1,1.12 -8 -11 0,1.5 -8 -11 0,1.85 " + F0),
                        Base = t => V(236f * (0.8f * L(t, 0.25f, 1.12f) + 0.2f * S(t, 0.25f, 1.12f)), 0f),
                    };
                    Stand(m, 104f, -26f, 124f, 18f, 152f, -8f, 60f, 40f, 214f, 26f, 262f, -30f, 252f, 34f);
                    m.Fire(0.25f, 0f, 0f, 40f, 34f, 1.2f, 0f, 0f, 0f, aimUp: -66f, flat: false, pump: 0.18f, lag: 0.08f); m.Hits.Add(H(0.251f, 26f, 0f, 62f, 0f, 0.05f, 7f, 0f, 's', true)); m.Round(0.252f, V(16f, 0f), 62f, 34f, 18f, 0.5f);
                    m.Fire(0.69f, 0f, 0f, 125f, 20f, 1.2f, 0f, 0f, 0.05f, aimUp: -78f, flat: false, pump: 0.2f, lag: 0.08f); m.Round(0.73f, V(m.Base(0.69f).x + 14f, 0f), 58f, 22f, 10f, 0.5f);
                    m.Hits.Add(H(1.12f, 236f, 0f, 90f, 0f, 0.12f, 12f, 0f, 's', true)); m.Round(1.121f, V(230f, 0f), 92f, 46f, 36f, 0.9f, 0.05f);
                    return m;

                // ---- Alt: Return to Sender. One round of nothing but pressure: a wall of it that turns every shot it meets, and shoves whoever fired them ----
                case "sender":
                    {
                        m = new ScatMock
                        {
                            Len = 1.95f, Look = new V2(118f, -14f), Zoom = 3.1f,
                            Body = C("h 0 " + H0 + ",.14 9 10 25,.36 4 13 23,.5 3 13 23,.56 19 7 25,.75 16 8 26,1.2 15 8 27,1.6 " + H0 + "|b 0 " + B0 + ",.14 -14 14,.36 -10 30,.5 -8 26,.56 0 0,1.6 0 0|g 0 1"
                                + "|w 0 36,.36 54,.5 56,.57 4,.8 10,1.6 36|n 0 4,.3 -8,.5 -12,.57 22,.8 16,1.6 4|c 0 2,.3 3,.46 0,.57 12,.8 10,1.6 2|R 0 " + R0 + ",.5 -10 9 0,.6 -14 9 0,1.2 -14 9 0,1.6 " + R0 + "|L 0 " + F0 + ",.3 8 -8 0,.38 5 -7 13,.48 7 -7 13,.555 19 -9 0,1.2 19 -9 0,1.6 " + F0),
                            Gun = C("c 0 0,.14 0,.22 1,.27 1,.34 0|e 0 0"),
                            Base = t => V(14f * S(t, 0.48f, 0.56f), 0f),
                        };
                        Stand(m, 86f, 14f, 206f, -74f, 232f, -10f, 212f, 62f, 262f, 30f);
                        const float go = 0.57f; m.Fire(go, 0f, 70f, 170f, 55f, 1.7f, 16f, 0.5f, 0.08f, pellets: 0, pump: 0.24f, lag: 0.3f); m.Hits.Add(H(go + 0.001f, 60f, 0f, 200f, 0f, 0f, 8f, 22f, 'c'));
                        for (int i = 0; i < 12; i++)
                        {
                            var from = m.Foes[1 + i % 4].Stand + V(-12f, 0f); Vector3 to = V(18f, -18f + 12f * (i % 4)), d = (to - from).normalized; float left = 0.02f + 0.075f * i, meet = go; Func<float, Vector3> way = s => from + d * (250f * (s - left)) + V(0f, 0f, 24f);
                            if (left > go + 0.05f) continue;
                            while (meet < 1.2f && (way(meet) - V(14f, 0f, 24f)).magnitude > 46f + 1000f * (meet - go)) meet += 0.004f; Vector3 at = way(meet); float hit = meet + (from - at).magnitude / 760f; int k = 1 + i % 4;
                            m.Balls.Add(new ScatMock.Ball { At = s => On(s, left, meet) ? way(s) : On(s, meet, hit) ? Mix(at, from + V(0f, 0f, 24f), L(s, meet, hit)) : (Vector3?)null, Ours = s => s >= meet }); m.Hits.Add(H(meet, at.x, at.y, 0.6f, Mathf.Atan2(-d.y, -d.x), 0f, 0f, 24f, 'b'));
                            m.Foes[k].Blows.Add(new ScatMock.Blow { T = hit, Dur = 0.22f, Go = d * -9f, Up = 4f, Stun = 0.25f }); m.Hits.Add(H(hit, from.x, from.y, 0.8f, Mathf.Atan2(-d.y, -d.x), 0f, 0.8f, 24f));
                        }
                        return m;
                    }
            }
            throw new Exception("no such move: " + id);
        }
    }

    public partial class ArenaApp
    {
        public static ScatMock SxNow;
        public static float SxT, SxReal;
        public static V2 SxHome;
        const float SxMuzzle = 24f * SdK, SxStock = 12.6f * SdK, SxFore = 12.5f * SdK;
        readonly KtBody sxBody = new KtBody();
        readonly float[] sxV = new float[KtN], sxQ = new float[KtN];
        static readonly Rgba SxDart = new Rgba(0.42f, 0.78f, 1f), SxHotCol = new Rgba(1f, 0.55f, 0.16f), SxInk = new Rgba(0.03f, 0.03f, 0.05f), SxFoe = new Rgba(1f, 0.42f, 0.28f), SxRed = new Rgba(0.85f, 0.2f, 0.16f);

        static bool SxOn(Player p) => SxNow != null && p != null && p.Weapon != null && p.Weapon.Id == WeaponId.Scattergun;

        /// The body `t` into the script, `kicked` by its own shots.
        void SxPose(float t, float[] v, bool kicked = true)
        {
            for (int k = 0; k < KtN; k++)
                v[k] = SxNow.Body.At(k, t, 0f);
            float calm = Mathf.Sin(SxReal * 2.4f);
            v[KtHand + 2] += 0.35f * calm; v[KtLeft + 2] += 0.35f * calm; v[KtCrouch] += 0.35f * calm;
            if (!kicked)
                return;
            foreach (var b in SxNow.Blasts)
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

        KtBody SxK(Player p)
        {
            var k = sxBody;
            k.Weapon = p.Weapon.Id;
            SxPose(SxT, k.Now);
            k.Stepped = true; k.Walks = false; k.Legs = 9f; k.At = KtClock - 1f; k.LegsOn = 1f; k.Clock = KtClock; k.Path.Clear();
            return k;
        }

        static Vector3 SxOut(float[] v, Vector3 fig, float u)
        {
            var d = KtTurn(v, fig - new Vector3(0f, 0f, KtHips));
            return new Vector3(d.x, d.y, d.z + KtHips + v[KtUp]) * u;
        }
        static Vector3 SxArena(Vector3 px) => new Vector3(SxHome.X + px.x, SxHome.Y + px.y, Mathf.Max(1f, px.z));

        /// The gun's up: it turns over with the barrels, right round if they do.
        static Vector3 SxUp(float round, float up) { round *= Mathf.Deg2Rad; up *= Mathf.Deg2Rad; return new Vector3(-Mathf.Sin(up) * Mathf.Cos(round), -Mathf.Sin(up) * Mathf.Sin(round), Mathf.Cos(up)); }

        /// A place on the gun at `t` (`along` from its grip, `right` of it, `over` it), in the arena.
        Vector3 SxGunAt(float t, float along, float over = 0f, float right = 0f, bool kicked = false)
        {
            SxPose(t, sxQ, kicked);
            Vector3 way = KtWay(sxQ[KtBlade], sxQ[KtBlade + 1]), up = SxUp(sxQ[KtBlade], sxQ[KtBlade + 1]);
            return SxArena(SxOut(sxQ, KtV(sxQ, KtHand) + way * along + up * over + Vector3.Cross(up, way) * right, 18f / 18f * MsHeroU) + SxNow.Base(t));
        }

        float SxPump(float t)
        {
            float c = SxNow.Gun.At(KtCrouch, t, 0f);
            foreach (var b in SxNow.Blasts)
                if (b.Pump > 0f && t > b.T + b.Lag && t < b.T + b.Lag + b.Pump)
                    c = Mathf.Max(c, Mathf.Sin(MathX.Pi * (t - b.T - b.Lag) / b.Pump));
            return Mathf.Clamp01(c);
        }

        void SxPart(string part, Vector3 at, Vector3 x, Vector3 z, Rgba hot = default(Rgba))
        {
            var g = WpFind(part, Kit.Soldier);
            if (g == null)
                return;
            BmPlace(at, x, z);
            bmScale = SdK; bmTint = Rgba.White; bmHot = hot;
            BmDraw(g.M.Part(part, BmLevel), 1f, 0f);
            bmHot = default(Rgba);
        }

        bool SxSoldier(Player p, float r, float t, Rgba col)
        {
            EngFrame(p.Disp, p.Aim, r, t, col.A, 0f);
            if (!PvModelBegin(mO))
                return false;
            float unit = mU;
            MsBeginHere(unit * M3Scale, MsHeroEdge(p.Def.Color));
            HeroLean(p);
            msCast = true;
            var v = SxK(p).Now;
            int role = Mathf.Min((int)p.Role, 2);
            float g = v[KtGrip], pump = SxPump(SxT);
            Vector3 way = KtWay(v[KtBlade], v[KtBlade + 1]), up = SxUp(v[KtBlade], v[KtBlade + 1]), rh = KtV(v, KtHand), lh = KtV(v, KtLeft);
            var body = WpBodyOf(p.Id);
            bool known = body.R.sqrMagnitude > 1f;
            if (known)
                rh = body.R + Vector3.ClampMagnitude(rh - body.R, 27f);
            float fore = SxFore;  // the front hand, as far out along the gun as its arm goes
            if (known)
                while (fore > 5f && (rh + way * fore + up * 0.5f - body.L).magnitude > 27f)
                    fore -= 0.25f;
            lh = Vector3.Lerp(lh, rh + way * (fore - 7f * pump) + up * 0.5f, g);
            if (known)
                lh = body.L + Vector3.ClampMagnitude(lh - body.L, 27f);
            mU = unit * MsHeroU;
            heroRodR = way; heroRodL = Vector3.Lerp(new Vector3(0.3f, 0f, 0.95f), way, g).normalized; heroTwist = float.NaN; heroBrace = 0f; heroElbowR = Vector3.zero; sdOn = false; sdMoveNow = null;
            MsHero(p, role, rh, lh, true, true, t);
            heroRodL = heroRodR = Vector3.right;
            mU = unit * MsHeroU;
            msGloss = 0.7f; m3Bias = 0f;
            float heat = SxNow.Gun.At(KtCut, SxT, 0f);
            Rgba hot = heat > 0.02f ? new Rgba(1f, 0.45f, 0.12f, 0.6f * heat) : default(Rgba);
            SxPart("Scattergun", rh, way, up, hot);
            SxPart("ScattergunPump", rh + way * ((13.5f - 5.2f * pump) * SdK), way, up, hot);
            if (SxNow.Gun.At(TmCut, SxT, 0f) > 0.5f)
            {
                MsLimb(lh + new Vector3(0f, 0f, 1f), lh + new Vector3(3.4f, 0f, 6.5f), 2f, 2f, SxRed, 9);
                MsLimb(lh + new Vector3(-1f, 0f, -0.6f), lh + new Vector3(0f, 0f, 1f), 2.2f, 2.2f, OaGold, 9);
            }
            msCast = false;
            MsEnd(MsHeroKey(p.Id, 0), p.Aim, Time.frameCount);
            PvModelEnd();
            return true;
        }

        // --- The light and the blows ---------------------------------------------------------------------------------------------

        readonly List<KtPath> sxPath = new List<KtPath>();

        /// What the barrels or the stock (what hits) left in the air.
        void SxTrail(bool stock, bool glow)
        {
            const float dt = 1f / 600f, life = 0.15f;
            sxPath.Clear();
            for (int i = Mathf.CeilToInt(life / dt); i >= 0; i--)
            {
                float age = i * dt, t = SxNow.Script(SxReal - age), lit = SxReal < age ? 0f : SxNow.Body.At(stock ? TmCut : KtCut, t, 0f);
                if (lit <= 0.02f && sxPath.Count == 0)
                    continue;
                Vector3 a = SxGunAt(t, stock ? -2f : 12f, 0f, 0f, true), b = SxGunAt(t, stock ? -SxStock - 3f : SxMuzzle, 0f, 0f, true);
                if (i > 0 && sxPath.Count > 0 && (b - sxPath[sxPath.Count - 1].Tip).sqrMagnitude < 9f)
                    continue;
                sxPath.Add(new KtPath { In = a, Tip = b, T = KtClock - age, E = lit });
            }
            if (sxPath.Count < 2)
                return;
            EfBegin(new V2(sxPath[0].In.x, sxPath[0].In.y));
            Rgba col = OaGold, deep = new Rgba(0.6f, 0.22f, 0.04f);
            for (int i = 1; i < sxPath.Count; i++)
            {
                KtPath a = sxPath[i - 1], b = sxPath[i];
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

        void SxFx(bool glow)
        {
            if (SxNow == null || !game.Players.Values.Any(SxOn))
                return;
            var m = SxNow;
            SxTrail(true, glow); SxTrail(false, glow);
            foreach (var b in m.Blasts)
            {
                float a = SxReal - m.Real(b.T);
                if (SxT >= b.T && a >= 0f && a < 1.4f)
                    SxBlast(b, a, glow);
            }
            m.Fx(this, glow);
            foreach (var b in m.Balls)
            {
                var at = b.At(SxT);
                if (at == null)
                    continue;
                Vector3 q = SxArena(at.Value); var was = b.At(SxT - 0.02f); V2 c = new V2(q.x, q.y); Rgba col = b.Ours(SxT) ? SxDart : SxFoe;
                EfBegin(c, q.z);
                if (glow)
                    EfPuff(c, q.z, 13f, col.WithAlpha(0.5f));
                else
                {
                    if (was != null)
                    {
                        Vector3 w = SxArena(was.Value); w = q + (w - q) * 1.6f;
                        EfBar(q, w, 4.4f, 0.4f, col.WithAlpha(0.8f), col.WithAlpha(0f));
                    }
                    EfBall(c, q.z, 5.4f, col, 10);
                    EfBall(c, q.z + 0.6f, 2.6f, Rgba.White.Mix(col, 0.35f), 8);
                }
                EfEnd();
            }
            foreach (var h in m.Hits)
            {
                float a = SxReal - m.Real(h.T);
                if (SxT < h.T || a < 0f || a > 1.4f || h.Size < 0.05f)
                    continue;
                Vector3 at = SxArena(h.At); int seed = (int)(h.T * 977f + h.At.y); V2 c = new V2(at.x, at.y);
                oaCol = h.Gold ? OaGold : SxDart;
                EfBegin(c, Mathf.Max(6f, at.z));
                switch (h.Kind)
                {
                    case 'h': OaHit(at, h.Dir, h.Size, a, seed, glow); break;
                    case 'b': OaStop(at, h.Dir, a, seed, glow); break;
                    case 's': SxSlam(c, h.Size, a, seed, glow); break;
                    case 'w': OaWave(c, h.Size, a, glow); break;
                    default: SxCone(c, h.Dir, h.Size, a, seed, glow); break;
                }
                EfEnd();
            }
        }

        /// The gun fired: light round the muzzle (no flash drawn), a front of pressure, glowing flechettes, sparks and smoke; then the shell thrown out of its side as it's racked.
        void SxBlast(ScatMock.Blast b, float a, bool glow)
        {
            var m = SxNow; int seed = (int)(b.T * 613f);
            Vector3 at = SxGunAt(b.T, SxMuzzle, 2.6f * SdK * 0.8f); V2 c = new V2(at.x, at.y);
            float dir = b.Dir * Mathf.Deg2Rad, half = b.Half * Mathf.Deg2Rad, el = b.Up * Mathf.Deg2Rad, k = Mathf.Sqrt(b.Kick), ce = Mathf.Cos(el), se = Mathf.Sin(el);
            EfBegin(c, Mathf.Max(6f, at.z));
            for (int i = 0; i < b.Pellets; i++)
            {
                float f = b.Pellets < 2 ? 0f : 2f * i / (b.Pellets - 1f) - 1f, late = b.Sweep == 0f ? 0f : Mathf.Abs(b.Sweep) * (b.Sweep > 0f ? 0.5f + 0.5f * f : 0.5f - 0.5f * f), n = a - late;
                if (n < 0f)
                    continue;
                float s = 1250f * n, g = dir + half * (f * 0.92f + 0.08f * EfNoise(seed + i)), e = el + (b.Flat ? 0.02f : half * 0.7f) * EfNoise(seed + i * 3);
                Vector3 o = b.Sweep == 0f ? at : SxGunAt(b.T + late, SxMuzzle, 3f), d = new Vector3(Mathf.Cos(g) * Mathf.Cos(e), Mathf.Sin(g) * Mathf.Cos(e), Mathf.Sin(e));
                float stop = b.Range - (b.Flat ? 40f : 0f); if (d.z < -0.05f) stop = Mathf.Min(stop, (o.z - 2f) / -d.z);
                if (s - 46f > stop)
                    continue;
                Vector3 head = o + d * Mathf.Min(s, stop), tail = o + d * Mathf.Max(0f, s - 46f);
                float fade = Mathf.Clamp01(1.25f - s / (b.Range + 40f));
                if (glow) { EfPuff(new V2(head.x, head.y), head.z, 7f, SxDart.WithAlpha(0.28f * fade)); continue; }
                Vector3 nose = Vector3.Lerp(head, tail, 0.22f); EfBar(nose, head, 3.4f, 0.4f, SxDart.WithAlpha(fade), SxDart.WithAlpha(fade)); EfBar(nose, tail, 3.4f, 0.3f, SxDart.WithAlpha(0.9f * fade), SxDart.WithAlpha(0f));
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
                EfBar(new Vector3(q.X, q.Y, z), new Vector3(q.X - e.X * 11f * ce, q.Y - e.Y * 11f * ce, z - 11f * se), 2.2f * (1f - u), 0.3f, new Rgba(1f, 0.9f, 0.6f), SxHotCol.WithAlpha(0f));
            }
            EfEnd();
            if (b.Pump > 0f)
                SxHull(b.T + b.Lag + b.Pump * 0.45f, seed);
        }

        /// An empty shell: out of the gun's side, over and over, a bounce, and it rolls.
        void SxHull(float t, int seed)
        {
            float a = SxReal - SxNow.Real(t);
            if (SxT < t || a < 0f || a > 1.5f)
                return;
            Vector3 o = SxGunAt(t, 9f, 2f, 2f);
            float vz = 150f + 30f * EfNoise(seed), land = (vz + Mathf.Sqrt(vz * vz + 2f * 620f * o.z)) / 620f, z = o.z + vz * a - 310f * a * a, run = Mathf.Min(a, land) + 0.35f * Mathf.Max(0f, a - land) * Mathf.Clamp01(2f - (a - land));
            if (a > land) { float q = a - land, hop = 0.17f; z = q < hop ? 180f * q * (1f - q / hop) * 0.6f : 0f; }
            Vector3 at = new Vector3(o.x + (-18f + 16f * EfNoise(seed + 5)) * run, o.y + (74f + 14f * EfNoise(seed + 9)) * run, Mathf.Max(2.2f, z + 2.2f));
            float g = 17f * Mathf.Min(a, land + 0.12f) + seed, lie = a > land + 0.15f ? 0f : 1f, fade = Mathf.Clamp01((1.5f - a) * 4f);
            Vector3 d = new Vector3(Mathf.Cos(g) * 0.8f, 0.6f * Mathf.Cos(g * 0.7f), Mathf.Sin(g) * lie).normalized;
            EfBegin(new V2(at.x, at.y), at.z);
            EfBar(at - d * 5f, at + d * 5f, 5.4f, 5.4f, SxRed.WithAlpha(fade), SxRed.Mix(Rgba.White, 0.15f).WithAlpha(fade));
            EfBar(at - d * 6.4f, at - d * 3.4f, 5.8f, 5.8f, OaGold.WithAlpha(fade), OaGold.WithAlpha(fade));
            EfEnd();
        }

        // --- What a move has of its own ------------------------------------------------------------------------------------------

        /// Skeet: the shock grenade, in the hand (null) or turning over in the air, crackling.
        public void SxGrenade(Vector3? where, float a, bool glow)
        {
            SxPose(SxT, sxQ);
            Vector3 at = where != null ? SxArena(where.Value) : SxArena(SxOut(sxQ, KtV(sxQ, KtLeft) + new Vector3(1.5f, 0f, 4f), MsHeroU) + SxNow.Base(SxT));
            V2 c = new V2(at.x, at.y); int fr = (int)(SxReal * 30f);
            EfBegin(c, at.z);
            if (glow)
                EfPuff(c, at.z, 26f, ShockBlue.WithAlpha(0.5f));
            else
            {
                float g = a * 13f + 1.2f; Vector3 d = new Vector3(Mathf.Cos(g), 0.25f, Mathf.Sin(g)).normalized;
                EfBar(at - d * 6.5f, at + d * 6.5f, 8f, 8f, new Rgba(0.2f, 0.24f, 0.3f), new Rgba(0.34f, 0.4f, 0.48f));
                EfBar(at - d * 2f, at + d * 2f, 9f, 9f, ShockBlue, ShockHot);
                for (int s = -1; s <= 1; s += 2)
                    EfBar(at + d * (6.5f * s), at + d * (10f * s), 2f, 1.4f, new Rgba(0.8f, 0.83f, 0.88f), new Rgba(0.8f, 0.83f, 0.88f));
                EfBolt(at - d * 12f, at + d * 12f + new Vector3(0f, 0f, 0.1f), 0.8f, 6f, ShockBlue, ShockHot, fr, 5);
                if (where != null)
                    for (int i = 1; i < 7; i++)
                        EfPuff(c - new V2(4.5f * i, 0f), at.z - 1.6f * i, 4.4f - 0.55f * i, ShockBlue.WithAlpha(0.4f - 0.055f * i));
            }
            EfEnd();
        }

        /// ...shot: it bursts up there and its lightning comes down on everyone under it.
        public void SxShock(Vector3 top, float r, float a, List<Vector3> on, bool glow)
        {
            const float life = 0.75f;
            if (a < 0f || a > life)
                return;
            Vector3 at = SxArena(top); V2 c = new V2(at.x, at.y); float u = a / life, fade = 1f - u, pop = Mathf.Clamp01(1f - a / 0.16f); int fr = (int)(SxReal * 24f);
            EfBegin(c, at.z);
            if (glow)
            {
                EfPuff(c, at.z, 60f + 50f * KnUp(u), ShockBlue.WithAlpha(0.55f * fade * fade + 0.35f * pop));
                EfPuff(c, 6f, r * 0.9f, ShockBlue.WithAlpha(0.3f * fade * fade));
            }
            else
            {
                EfPuff(c, at.z, 10f + 22f * pop, ShockHot.WithAlpha(0.9f * pop + 0.3f * fade));
                for (int i = 0; i < 9; i++)  // forks through the air round it
                {
                    float g = i * MathX.Tau / 9f + EfNoise(fr + i), e = 0.7f * EfNoise(fr * 3 + i), l = (34f + 34f * Mathf.Abs(EfNoise(fr * 7 + i))) * Mathf.Clamp01(a / 0.05f);
                    EfBolt(at, at + new Vector3(Mathf.Cos(g) * Mathf.Cos(e), Mathf.Sin(g) * Mathf.Cos(e), Mathf.Sin(e)) * l, 1.5f * fade, 9f, ShockBlue.WithAlpha(fade), ShockHot.WithAlpha(fade), fr * 11 + i, 5);
                }
                for (int i = 0; i < on.Count; i++)  // down into each
                {
                    Vector3 to = SxArena(on[i] + new Vector3(0f, 0f, 26f)); float hold = Mathf.Clamp01(1f - (a - 0.02f * i) / 0.42f);
                    if (a > 0.012f * i && hold > 0f)
                    {
                        EfBolt(at, to, 2.6f * hold, 15f, ShockBlue.WithAlpha(hold), ShockHot.WithAlpha(hold), fr * 5 + i * 31, 8);
                        EfBolt(at, to, 1.2f * hold, 22f, ShockBlue.WithAlpha(0.7f * hold), ShockHot.WithAlpha(0.8f * hold), fr * 9 + i * 37, 9);
                    }
                    if (EfNoise(fr * 3 + i) > -0.2f)  // still crackling
                        EfBolt(to + new Vector3(-13f, 6f * EfNoise(fr + i), 8f * EfNoise(fr * 2 + i)), to + new Vector3(13f, 6f * EfNoise(fr * 5 + i), 10f * EfNoise(fr * 4 + i)), 1.1f * fade, 7f, ShockBlue.WithAlpha(fade), ShockHot.WithAlpha(fade), fr + i * 7, 5);
                }
                EfWave(c, r * KnUp(Mathf.Clamp01(a / 0.35f)), 14f * fade + 2f, ShockBlue.WithAlpha(0.8f * fade));
                EfWave(c, r * 0.97f * KnUp(Mathf.Clamp01(a / 0.35f)), 6f * fade + 1f, ShockHot.WithAlpha(0.9f * fade));
            }
            EfEnd();
        }

        /// Dragon's Breath: fire rolling out of the muzzle from `t0` to `t1`, swept from `a0` to `a1` degrees; the floor it crosses burns on.
        public void SxDragon(ScatMock m, float t0, float t1, float a0, float a1, float far, bool glow)
        {
            const int n = 58; float clock = SxReal;
            Func<float, float> Dir = t => Mathf.Lerp(a0, a1, Mathf.Clamp01((t - t0) / (t1 - t0))) * Mathf.Deg2Rad;
            if (SxT >= t0 && SxT < t1 + 0.1f)
            {
                Vector3 mz = SxGunAt(Mathf.Min(SxT, t1), SxMuzzle + 3f, 3f); V2 c = new V2(mz.x, mz.y); float d = Dir(SxT), on = Mathf.Clamp01((t1 + 0.1f - SxT) / 0.1f), f = 0.9f + 0.1f * Mathf.Sin(clock * 70f);
                EfBegin(c, mz.z);
                if (glow) { EfPuff(c, mz.z, 58f * f, SxHotCol.WithAlpha(0.5f * on)); EfPuff(c + V2.FromAngle(d) * 90f, 12f, 95f * f, SxHotCol.WithAlpha(0.3f * on)); }
                EfEnd();
                if (!glow)
                    for (int i = 0; i < 3; i++)
                    {
                        float g = d + 0.1f * (i - 1), reach = far * (0.62f + 0.1f * Mathf.Sin(clock * 31f + i * 2f)) * Mathf.Clamp01((SxT - t0) / 0.12f); Vector3 way = new Vector3(Mathf.Cos(g), Mathf.Sin(g), -0.04f);
                        EfTrail(s => mz + way * (reach * (1f - s)) + new Vector3(0f, 0f, 8f * (1f - s)), 12, 44f - 8f * Mathf.Abs(i - 1), 0.55f, 0.55f * on, clock + i);
                        EfTrail(s => mz + way * (reach * 0.75f * s), 10, 17f, 1f, 0.9f * on, clock + i * 1.7f);
                    }
            }
            for (int i = 0; i < n && !glow; i++)  // rolling clouds
            {
                float b = Mathf.Lerp(t0, t1, i / (n - 1f)), life = 0.4f + 0.16f * Mathf.Abs(EfNoise(i * 3)), a = (SxT - b) / life;
                if (a <= 0f || a >= 1f)
                    continue;
                Vector3 mz = SxGunAt(b, SxMuzzle + 3f, 3f); float g = Dir(b) + (0.05f + 0.26f * a) * EfNoise(i * 7), l = far * (0.72f + 0.28f * Mathf.Abs(EfNoise(i * 5))) * KnUp(a);
                EfBillow(new Vector3(mz.x + Mathf.Cos(g) * l, mz.y + Mathf.Sin(g) * l, Mathf.Max(7f, mz.z - 6f * a + 24f * a * a + 8f * EfNoise(i * 11) * a)), 6f + 24f * Mathf.Sqrt(a), 1f - 0.85f * a, 0.92f * Mathf.Clamp01((1f - a) * 2.6f), clock, i * 1.3f);
            }
            for (int i = 0; i < 17; i++)  // the floor
            {
                float f = (i * 0.618f) % 1f, l = 70f + (far - 70f) * Mathf.Sqrt((i + 0.5f) / 17f), b = Mathf.Lerp(t0, t1, f) + l / 900f + 0.05f, a = SxT - b;
                if (a <= 0f)
                    continue;
                Vector3 mz = SxGunAt(t0 + 0.02f, SxMuzzle, 0f); float g = Dir(Mathf.Lerp(t0, t1, f)) * 1.25f, big = Mathf.Clamp01(a / 0.2f) * (0.85f + 0.55f * EfNoise(i * 3 + 1)); V2 c = new V2(SxHome.X + Mathf.Cos(g) * l, SxHome.Y + Mathf.Sin(g) * l);
                EfBegin(c, 6f);
                if (glow) EfPuff(c, 5f, 30f * big, SxHotCol.WithAlpha(0.2f));
                else { EfDown(); Circle(c, 17f * big, SxInk.WithAlpha(0.35f), 16); EfUp(); }
                EfEnd();
                if (!glow) EfFire(c, 0f, 19f * big, 38f * big, 0.95f, clock, i * 2.1f);
            }
            if (!glow)
                foreach (var f in m.Foes)  // and so do they
                {
                    float a = f.Blows.Count == 0 ? -1f : SxT - f.Blows[0].T;
                    if (a > 0.1f) { Vector3 p = SxArena(f.At(SxT)); for (int s = -1; s <= 1; s += 2) EfFire(new V2(p.x + 6f * s, p.y - 3f), 18f, 10f, 26f, 0.85f, clock, s * 3f + p.y); }
                }
        }

        /// Overpump: a shell more racked in: a ring of light off the breech, `i` + 1 of them lit along the gun.
        public void SxRack(float t, int i, bool glow)
        {
            float a = SxReal - SxNow.Real(t), fired = SxNow.Blasts[0].T;
            if (SxT < t || SxT > fired)
                return;
            Vector3 at = SxGunAt(SxT, 8f, 4f), lit = SxGunAt(SxT, 13f + 5.6f * i, 6.6f); V2 c = new V2(at.x, at.y); float u = a / 0.26f;
            EfBegin(c, at.z);
            if (glow)
            {
                if (u < 1f) EfPuff(c, at.z, 26f + 12f * i, OaGold.WithAlpha(0.6f * (1f - u)));
                EfPuff(new V2(lit.x, lit.y), lit.z, 9f, SxHotCol.WithAlpha(0.8f));
            }
            else
            {
                if (u < 1f) EfWave(new V2(SxHome.X, SxHome.Y), 18f + (24f + 12f * i) * KnUp(u), 10f * (1f - u), OaGold.WithAlpha(0.7f * (1f - u)));
                EfPuff(new V2(lit.x, lit.y), lit.z, 3f + 3f * Mathf.Clamp01(1f - u), new Rgba(1f, 0.93f, 0.7f));
            }
            EfEnd();
        }

        /// The floor struck: cracks lit from under, a wave standing on it, slabs and dust.
        void SxSlam(V2 at, float r, float a, int seed, bool glow)
        {
            float u = Mathf.Clamp01(a / 0.36f), grow = KnUp(u), fade = 1f - u, cool = Mathf.Clamp01(1f - (a - 0.5f) / 0.8f);
            if (glow)
            {
                EfPuff(at, 6f, r * (0.35f + 0.4f * grow), oaCol.WithAlpha(0.7f * fade * fade));
                EfWave(at, r * grow, 24f * fade + 4f, oaCol.WithAlpha(0.45f * fade));
                return;
            }
            EfDown();
            Circle(at, r * 0.4f * KnUp(a / 0.08f), SxInk.WithAlpha(0.55f * cool), 28);
            for (int i = 0; i < 9; i++)
                SxCrack(at, i * MathX.Tau / 9f + 0.3f * EfNoise(seed + i), r * (0.75f + 0.25f * EfNoise(seed + i * 5)) * KnUp(a / 0.1f), 4, 4.4f, seed + i * 9, a, cool);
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
                SxSlab(at + V2.FromAngle(g) * (r * (0.2f + 1.3f * a) * sp), (150f * a - 330f * a * a) * (0.8f + 0.35f * EfNoise(seed + i * 17)) * Mathf.Min(1.3f, r / 80f), 2.6f + 1.8f * sp, seed + i, a);
            }
        }

        void SxSlab(V2 at, float z, float size, int seed, float a)
        {
            if (z < 0f || a > 0.7f)
                return;
            EfUp(z + 3f);
            EfRock(at, size, seed, new Rgba(0.09f, 0.1f, 0.14f), new Rgba(0.27f, 0.29f, 0.36f), new Rgba(0.56f, 0.6f, 0.7f), oaCol.WithAlpha(0.6f), 1f);
        }

        void SxCrack(V2 at, float g, float len, int n, float wide, int seed, float a, float cool)
        {
            V2 was = at;
            for (int k = 1; k <= n; k++)
            {
                V2 q = at + V2.FromAngle(g + 0.16f * EfNoise(seed + k)) * (len * k / n);
                Line(was, q, wide * (1f - 0.8f * k / n), SxInk.WithAlpha(0.85f * cool));
                if (a < 0.5f)
                    Line(was, q, wide * 0.4f * (1f - 0.8f * k / n), oaCol.WithAlpha(1f - a / 0.5f));
                was = q;
            }
        }

        /// Force let go of ahead: three walls of it one after another, wider as they go, and the floor's dust with them.
        void SxCone(V2 at, float dir, float r, float a, int seed, bool glow)
        {
            const float half = 0.86f;
            V2 o = at - V2.FromAngle(dir) * 30f;
            for (int i = 0; i < 3; i++)
            {
                float u = (a - 0.045f * i) / 0.34f;
                if (u <= 0f || u >= 1f)
                    continue;
                float g = 30f + r * KnUp(u), fade = 1f - u; Rgba col = i == 1 ? OaPale : i == 0 ? OaGold : oaCol;
                for (int q = 0; q < 14; q++) { float mid = (q + 0.5f) / 7f - 1f, soft = Mathf.Clamp01((1f - Mathf.Abs(mid)) * 2.2f); EfWave(o, g, (46f - 9f * i) * (0.5f + 0.5f * fade) * (0.35f + 0.65f * soft), col.WithAlpha((glow ? 0.4f : 0.8f) * fade * soft), 4, dir - half + 2f * half * q / 14f, 2f * half / 14f, 0.2f); }
            }
            if (glow)
            {
                EfPuff(at, 24f, 60f, OaGold.WithAlpha(0.7f * Mathf.Clamp01(1f - a / 0.2f)));
                return;
            }
            if (a < 0.14f)
                EfPuff(at, 24f, 26f * (1f - a / 0.14f) + 6f, OaPale.WithAlpha(1f - a / 0.14f));
            for (int i = 0; i < 16; i++)
            {
                float g = dir + half * EfNoise(seed + i * 3), u = a / 0.4f, sp = 0.65f + 0.35f * EfNoise(seed + i * 7);
                if (u >= 1f)
                    break;
                float d0 = 20f + r * sp * KnUp(u), d1 = d0 + 34f * (1f - u), z = 8f + 34f * Mathf.Abs(EfNoise(seed + i * 5));
                V2 p = o + V2.FromAngle(g) * d0, q = o + V2.FromAngle(g) * d1;
                EfBar(new Vector3(p.X, p.Y, z), new Vector3(q.X, q.Y, z), 0.4f, 2.8f * (1f - u), oaCol.WithAlpha(0f), (i % 3 == 0 ? OaGold : OaPale).WithAlpha(1f - u));
            }
            for (int i = 0; i < 11; i++)
            {
                float v = Mathf.Clamp01(a / 0.7f);
                if (v < 1f)
                    EfPuff(o + V2.FromAngle(dir + half * (i / 5f - 1f)) * (24f + r * 0.85f * KnUp(v)), 5f + 14f * v, 12f + 20f * v, new Rgba(0.55f, 0.57f, 0.64f, 0.26f * (1f - v)));
            }
        }
    }
}
