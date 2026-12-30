using System; using System.Collections.Generic; using System.IO; using System.Linq; using System.Reflection; using Arena; using UnityEngine;
// PISTOLCLIP=<id>[,<every>[,<from>,<to>]] (GPU=1 VIEW=3d; pistolmock.sh runs it): a move of the Twin Pistols' rework acted out by the real figure, guns and enemies in the real arena (PistolMock below);
// today-fire and today-alt are the game as it is, played. A mockup: no rules, no damage; Docs/TwinPistolsRework.md says what each is. pistolmock.sh compiles copies of a few of the game's files that ask
// this one first, so the game itself has nothing of it.
static partial class Shot {
  static bool PistolClip(string name, Action frame) {
    var env = Environment.GetEnvironmentVariable("PISTOLCLIP"); if (env == null) return false;
    var inv = System.Globalization.CultureInfo.InvariantCulture; Func<string, string, string> var_ = (k, no) => Environment.GetEnvironmentVariable(k) ?? no;
    var q = env.Split(','); int every = q.Length > 1 ? int.Parse(q[1]) : 1; const BindingFlags inst = BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance; bool today = q[0].StartsWith("today");
    var g = host.Game; g.Bot = false; g.Enemies.Clear(); g.Bullets.Clear(); g.Zones.Clear(); g.Orbs.Clear(); g.Coins.Clear(); g.Loots.Clear(); g.Patches.Clear(); g.Props.Clear(); g.Minions.Clear(); g.Effects.Clear();
    g.RoomsUp = false; g.Layout = LayoutId.Open; g.LayoutAge = 5f; typeof(Game).GetField("rng", inst).SetValue(g, new System.Random(4));
    var m = PistolMocks.Of(q[0]); V2 home = new V2(640f, 450f); foreach (var o in g.Players.Values.Where(p => p != me)) o.Pos = o.Disp = new V2(150f, 820f);
    me.Kit = Kit.Soldier; foreach (var pl in g.Players.Values) pl.Stats = new Stats(); me.Weapon = Defs.WeaponOf(WeaponId.TwinPistols); me.Role = Role.Dps; me.Def = Defs.Get(me.Role); me.MaxHp = me.Hp = 500f; me.Pos = me.Disp = home; me.Aim = 0f;
    foreach (var sl in me.Slots) sl.Id = AbilityId.None;
    var foes = new List<Enemy>(); Func<EnemyType, V2, Enemy> put = (type, at) => { var e = (Enemy)typeof(Game).GetMethod("SpawnEnemyAt", inst).Invoke(g, new object[] { type, at, 0f, 0, false }); e.SpawnT = 0f; e.Spawning = false; e.Pos = e.Disp = at; e.Speed = 0f; e.Hp = e.MaxHp = 1e6f; return e; };
    foreach (var f in m.Foes) foes.Add(put(EnemyType.Grunt, home + PistolMocks.XY(f.At(0f)))); var far = put(EnemyType.Brute, new V2(1500f, 80f));
    float zoom = float.Parse(var_("ZPZOOM", m.Zoom.ToString(inv)), inv); int len = q.Length > 3 ? int.Parse(q[3]) : Mathf.RoundToInt(m.RealLen * 60f), from = q.Length > 2 ? int.Parse(q[2]) : 0, n = 0;
    var steps = new List<string>(); var set = new Action<string, object>((k, v) => typeof(ArenaApp).GetField(k, f2).SetValue(app, v)); Input.mousePosition = new Vector3(1275f, 5f, 0f);
    ArenaApp.ZpHome = home; ArenaApp.ZpNow = today ? null : m;
    for (int i = -30; i < len; i++) {
      float real = Mathf.Max(0f, i / 60f), t = m.Script(real); ArenaApp.ZpT = t; ArenaApp.ZpReal = real;
      g.State = MatchState.Fighting; me.Hp = me.MaxHp; g.Orbs.Clear(); g.Coins.Clear(); g.Loots.Clear(); if (!today) { me.FireCd = 1f; g.Bullets.Clear(); g.Effects.Clear(); }
      foreach (var id in g.Enemies.Keys.ToList()) if (!foes.Contains(g.Enemies[id]) && g.Enemies[id] != far) g.Enemies.Remove(id);
      if (today) {
        if (q[0] == "today-alt") me.TpLaserT = i >= 24 && i < 114 ? 2f : 0f; bool fire = i >= 8 && i < 126;
        HostInput = () => new PlayerInput { AimAt = home + new V2(150f, 0f), Fire = fire };
        for (int k = 0; k < foes.Count; k++) { foes[k].Pos = foes[k].Disp = home + PistolMocks.XY(m.Foes[k].Stand); foes[k].FireT = 99f; foes[k].Hp = foes[k].MaxHp; }
        me.InvulnT = 0f; me.Pos = me.Disp = home; Step(host); me.Pos = me.Disp = home; for (int k = 0; k < foes.Count; k++) foes[k].Pos = foes[k].Disp = home + PistolMocks.XY(m.Foes[k].Stand);
      }
      else {
        HostInput = () => new PlayerInput { AimAt = me.Pos + new V2(220f, 0f) }; me.Pos = me.Disp = home + PistolMocks.XY(m.Base(t));
        me.InvulnT = 9f; foreach (var e in foes) e.Pos = e.Disp = new V2(1500f, 820f);  // (out of its way while the game plays its frame)
        Step(host); me.InvulnT = 0f; me.Pos = me.Disp = home + PistolMocks.XY(m.Base(t)); me.Aim = 0f;
        for (int k = 0; k < foes.Count; k++) {
          var e = foes[k]; var f = m.Foes[k]; var at = f.At(t); e.Pos = e.Disp = home + PistolMocks.XY(at); e.Hp = e.MaxHp; e.FireT = 99f; e.FrozenT = e.FrostChillT = e.IceT = e.SlowT = 0f; e.StunT = f.Stunned(t) ? 0.2f : 0f;
          e.AirFrom = 0f; e.AirMax = 0.96f; if (at.z < 4f) at.z = 0f; e.AirT = at.z <= 0.3f ? 0f : 0.96f * (1f - Mathf.Asin(Mathf.Clamp(at.z / 60.8f, 0f, 1f)) / MathX.Pi); e.Flash = 0f;
          foreach (var b in f.Blows) if (t >= b.T && real - m.Real(b.T) < 0.07f) e.Flash = 0.1f;
        }
      }
      foreach (var o in g.Players.Values) if (o != me) o.Pos = o.Disp = new V2(1500f, 860f); me.Flash = 0f; far.Pos = far.Disp = new V2(1500f, 80f); far.FireT = 99f;
      Time.time += 1f / 60f; Time.unscaledTime += 1f / 60f; Time.deltaTime = Time.unscaledDeltaTime = 1f / 60f; Time.frameCount++;
      V2 shake = V2.Zero; if (!today) foreach (var v in m.Hits) { float a = real - m.Real(v.T); if (a >= 0f && a < 0.22f) shake += V2.FromAngle(a * 95f + v.T * 7f) * (v.Shake * (1f - a / 0.22f)); }
      if (!today) foreach (var b in m.Shots) { float a = real - m.Real(b.T); if (a >= 0f && a < 0.2f) shake -= b.Way2 * (b.Kick * 2.2f * (1f - a / 0.2f) * (1f - a / 0.2f)); }
      var lean = (V2)typeof(ArenaApp).GetField("tdLean", f2).GetValue(app); set("camZoom", zoom); set("camFocus", home + m.Look - new V2(lean.X, -lean.Y) + shake); set("trauma", 0f);
      if (i >= from && (i - from) % every == 0) { GpuRecord(name + "-" + n++.ToString("0000"), true, frame); steps.Add(var_("ZPLABEL", "0") == "1" ? t.ToString("0.00") : ""); }
      else { Graphics.Card = (a, x, y, z) => { }; frame(); Graphics.Card = null; }
      GL.Tris.Clear(); GUI.Log.Clear();
    }
    File.WriteAllLines(name + ".steps", steps); Console.Error.WriteLine("{0} frames", n); Environment.Exit(0); return true;
  }
}

namespace Arena
{
    /// A move of the mockup. Body: KatanaMoves.cs's pose language, a pistol in each hand: h, b the right hand and the way its gun points (round to its right, up); l, B the left's; the feet, the chest and the whole
    /// body as there. In the figure's units (1.04 px), in the frame that turns, tips and lifts with the body. Everything else in px from where it began: x ahead, y to its right, z up. Guns: 0 left, 1 right.
    public sealed class PistolMock
    {
        internal ArenaApp.KtClip Body;
        public float Len, Zoom = 3.2f;
        public V2 Look = new V2(60f, -20f);
        public Func<float, Vector3> Base = t => Vector3.zero;
        public List<Foe> Foes = new List<Foe>(); public List<Hit> Hits = new List<Hit>(); public List<Shot> Shots = new List<Shot>(); public List<Aim> Aims = new List<Aim>(); public List<Spin> Spins = new List<Spin>(); public List<Toss> Tosses = new List<Toss>();
        public Action<ArenaApp, bool> Fx = (a, glow) => { };
        public Func<float, bool> LeftAway = t => false;       // the left pistol on the hip, its hand free
        readonly SortedDictionary<char, List<KeyValuePair<float, string>>> keys = new SortedDictionary<char, List<KeyValuePair<float, string>>>();

        /// A pose at `t`: "h 19 10 29|b 0 0|..."; what isn't named runs on through.
        public PistolMock P(float t, string pose)
        {
            foreach (var part in pose.Split('|')) { string q = part.Trim(); if (!keys.ContainsKey(q[0])) keys[q[0]] = new List<KeyValuePair<float, string>>(); keys[q[0]].Add(new KeyValuePair<float, string>(t, q.Substring(1).Trim())); }
            return this;
        }
        public void Pose() { var inv = System.Globalization.CultureInfo.InvariantCulture; Body = new ArenaApp.KtClip(string.Join("|", keys.Select(k => k.Key + " " + string.Join(",", k.Value.OrderBy(v => v.Key).Select(v => v.Key.ToString("0.####", inv) + " " + v.Value))))); }

        public sealed class Foe
        {
            public Vector3 Stand; public List<Blow> Blows = new List<Blow>(); public Func<float, float> Up;
            public Vector3 At(float t)
            {
                Vector3 p = Stand; float up = 0f;
                foreach (var b in Blows) if (t > b.T) { float u = Mathf.Clamp01((t - b.T) / b.Dur), o = 1f - (1f - u) * (1f - u) * (1f - u); p += b.Go * o; up = Mathf.Max(up, b.Up * Mathf.Sin(MathX.Pi * Mathf.Clamp01(u * 1.1f))); }
                p.z = Up == null ? up : Mathf.Max(up, Up(t)); return p;
            }
            public bool Stunned(float t) => Blows.Any(b => b.Stun >= 2f && t >= b.T && t < b.T + b.Stun);
        }
        public struct Blow { public float T, Dur, Up, Stun; public Vector3 Go; }
        public sealed class Hit { public float T, Size = 1f, Dir, Stop, Shake; public Vector3 At; public char Kind = 'h'; public bool Red; }  // h a blow, s the floor struck, d a round into the floor
        /// A round: from the muzzle at T to To, there at End.
        public sealed class Shot { public float T, End, Kick = 1f, Big = 1f; public int Gun; public Vector3 From, To; public bool Red, Held = true; public V2 Way2; }
        /// A gun kept on something: the arm goes with it.
        public sealed class Aim { public float A, B, In = 0.06f, Out = 0.08f, Reach = 24f; public int Gun; public Func<float, Vector3> At; }
        public sealed class Spin { public float T, Dur = 0.4f, Turns = 1f; public int Gun; }
        public sealed class Toss { public float T, To, High = 48f, Turns = 3f; public int Gun; public bool Flat; }

        public float Script(float real) { float t = real; foreach (var h in stops) if (t > h.x) t = Mathf.Max(h.x, t - h.y); return t; }
        public float Real(float t) { float r = t; foreach (var h in stops) if (h.x < t) r += h.y; return r; }
        List<Vector2> stops = new List<Vector2>();
        public void Done() { stops = Hits.Where(h => h.Stop > 0f).Select(h => new Vector2(h.T, h.Stop)).OrderBy(v => v.x).ToList(); }
        public float RealLen => Real(Len);

        public const float Speed = 780f;
        public void Knock(Foe f, float t, Vector3 go, float up, float dur = 0.45f, float stun = 0.6f) => f.Blows.Add(new Blow { T = t, Dur = dur, Go = go, Up = up, Stun = stun });
        Shot Put(float t, int gun, Vector3 from, Vector3 to, float kick, float big, float speed)
        {
            Vector3 d = to - from; var s = new Shot { T = t, Gun = gun, From = from, To = to, End = t + d.magnitude / speed, Kick = kick, Big = big, Way2 = new V2(d.x, d.y).Normalized() }; Shots.Add(s); return s;
        }
        /// Fired at someone: they flinch when it gets there.
        public Shot Fire(float t, int gun, Foe f, float push = 3f, float kick = 1f, float big = 1f, float speed = Speed, float up = 0f, float high = 23f)
        {
            Vector3 from = ArenaApp.ZpMuzzleAt(this, gun, t); float end = t; for (int i = 0; i < 3; i++) end = t + (f.At(end) + new Vector3(0f, 0f, high) - from).magnitude / speed;
            Vector3 to = f.At(end) + new Vector3(0f, 0f, high), d = to - from; d.z = 0f; d = d.normalized; var s = Put(t, gun, from, to - d * 7f, kick, big, speed); Land(s, f, d, push, up); return s;
        }
        void Land(Shot s, Foe f, Vector3 d, float push, float up)
        {
            Hits.Add(new Hit { T = s.End, At = s.To, Size = 0.5f * s.Big, Dir = Mathf.Atan2(d.y, d.x), Shake = 0.7f * s.Big }); f.Blows.Add(new Blow { T = s.End, Dur = 0.16f, Go = d * push, Up = up });
        }
        /// Fired the way the gun points: into whoever stands near that line, or on to the floor or `far` px.
        public Shot FireOn(float t, int gun, float far = 230f, float wide = 15f, float push = 4f, float kick = 0.7f, Vector3? from = null, Vector3? way = null)
        {
            Vector3 o = from ?? ArenaApp.ZpMuzzleAt(this, gun, t), w = way ?? ArenaApp.ZpWayAt(this, gun, t); if (w.z < -0.05f) far = Mathf.Min(far, o.z / -w.z); Foe hit = null; float best = far;
            foreach (var f in Foes) { Vector3 e = f.At(t) - o; e.z = 0f; Vector3 h = new Vector3(w.x, w.y, 0f); float flat = Mathf.Max(0.05f, h.magnitude), along = Vector3.Dot(e, h / flat); if (along < -6f || along / flat > best + 10f || (e - h / flat * along).magnitude > wide) continue; best = Mathf.Max(8f, (along - 6f) / flat); hit = f; }
            var s = Put(t, gun, o, o + w * best, kick, 1f, Speed); s.Held = from == null; Vector3 d = new Vector3(w.x, w.y, 0f).normalized; if (hit != null) Land(s, hit, d, push, 0f); else if (w.z < -0.05f && best >= far - 0.5f) Hits.Add(new Hit { T = s.End, At = s.To, Kind = 'd', Size = 1f });
            return s;
        }
        public void Aimed(int gun, float a, float b, Func<float, Vector3> at, float reach = 24f, float in_ = 0.06f, float out_ = 0.08f) => Aims.Add(new Aim { Gun = gun, A = a, B = b, At = at, Reach = reach, In = in_, Out = out_ });
        public void Twirl(float t, float dur, float turns, int gun = -1) { for (int k = 0; k < 2; k++) if (gun < 0 || gun == k) Spins.Add(new Spin { T = t, Dur = dur, Turns = turns, Gun = k }); }
    }

    public static class PistolMocks
    {
        public static V2 XY(Vector3 v) => new V2(v.x, v.y);
        static Vector3 V(float x, float y, float z = 0f) => new Vector3(x, y, z);
        public static float S(float t, float a, float b) { float u = Mathf.Clamp01((t - a) / (b - a)); return u * u * (3f - 2f * u); }
        public static float L(float t, float a, float b) => Mathf.Clamp01((t - a) / (b - a));
        static float Hop(float t, float a, float b) => Mathf.Sin(MathX.Pi * L(t, a, b));
        static string N(float f) => f.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture);
        static PistolMock.Hit H(float t, Vector3 at, float size, float dir = 0f, float stop = 0f, float shake = 3f, char kind = 'h', bool red = false) => new PistolMock.Hit { T = t, At = at, Size = size, Dir = dir, Stop = stop, Shake = shake, Kind = kind, Red = red };
        static void Stand(PistolMock m, params float[] xy) { for (int i = 0; i < xy.Length; i += 2) m.Foes.Add(new PistolMock.Foe { Stand = V(xy[i], xy[i + 1]) }); }
        static readonly Vector3 Chest = V(0f, 0f, 23f);

        // Both up: the left foot ahead
        const string Up = "h 21 9 29|b 0 0|l 21 -9 29|B 0 0|w 0|n 7|c 4|s 0|R -9 9 0|L 10 -8 0";

        public static PistolMock Of(string id) { var m = Make(id); m.Pose(); m.Hits.Sort((a, b) => a.T.CompareTo(b.T)); m.Done(); return m; }
        static PistolMock Make(string id)
        {
            PistolMock m;
            switch (id)
            {
                case "today-fire": case "today-alt":
                    m = new PistolMock { Len = 2.4f, Look = new V2(92f, -16f), Zoom = 3.9f }; m.P(0f, Up); Stand(m, 150f, 0f, 128f, -40f, 136f, 44f, 196f, -26f, 204f, 24f); return m;

                // ---- Fire: Gun Kata. A string of stances: punched out straight, arms crossed for either side, a turn on the heel, both together ----
                case "kata":
                    {
                        m = new PistolMock { Len = 2.62f, Look = new V2(68f, -10f), Zoom = 3.45f };
                        Stand(m, 104f, -16f, 116f, 22f, 26f, -96f, 34f, 98f, -80f, -40f, -74f, 52f, 160f, 2f); var f = m.Foes;
                        m.Base = t => V(5f * S(t, 0.08f, 0.14f) + 5f * S(t, 0.21f, 0.27f) + 4f * S(t, 0.34f, 0.4f) + 4f * S(t, 0.47f, 0.53f) - 18f * S(t, 0.98f, 1.15f) + 34f * S(t, 1.66f, 1.78f), 0f);
                        const string lOut = "l 29 -4 30|B 0 0|h 5 13 27|b 0 48|w 34|n 12|c 6|s 3", rOut = "h 29 4 30|b 0 0|l 5 -13 27|B 0 48|w -34|n 12|c 6|s -3";
                        m.P(0f, Up).P(0.14f, lOut + "|L 17 -7 0|R -8 9 0").P(0.18f, lOut).P(0.27f, rOut + "|R 12 8 0|L -4 -8 0").P(0.31f, rOut).P(0.4f, lOut + "|L 17 -7 0|R -8 9 0").P(0.44f, lOut).P(0.53f, rOut + "|R 12 8 0|L -4 -8 0").P(0.57f, rOut);
                        m.Pose(); for (int i = 0; i < 4; i++) m.Fire(0.14f + 0.13f * i, i % 2, f[i % 2], 5f, 1.3f, 1.2f);
                        // crossed
                        const string cross = "h 13 -13 31|b -76 2|l 12 13 26|B 76 0|w 0|n 13|c 12|s 0|R -5 13 0|L 6 -13 0"; m.P(0.7f, cross).P(1f, cross); m.Pose();
                        for (int i = 0; i < 5; i++) { m.Fire(0.72f + 0.055f * i, 1 - i % 2, f[2 + i % 2], 4f, 0.9f); }
                        // the turn
                        m.P(0.96f, "y 0").P(1.06f, "y -14|h 10 20 30|b 40 0|l 10 -20 30|B -40 0|c 8|n 4|w -20").P(1.16f, "h 3 29 32|b 90 0|l 3 -29 32|B -90 0|c 1|n -2|w 0|R -1 5 5|L 1 -4 0").P(1.52f, "h 3 29 32|b 90 0|l 3 -29 32|B -90 0|c 1|n -2|w 0|R -1 5 5|L 1 -4 0").P(1.56f, "y 372").P(1.62f, "y 360|R -10 9 0|L 8 -8 0"); m.Pose();
                        for (int i = 0; i < 14; i++) m.FireOn(1.14f + 0.029f * i, i % 2, 190f, 26f, 7f, 0.5f);
                        // both
                        m.P(1.66f, "h 2 10 21|b 0 4|l 2 -10 21|B 0 4|c 9|n 0|w 0").P(1.78f, "h 28 5 27|b -2 0|l 28 -5 27|B 2 0|c 12|n 26|w 0|R -17 9 0|L 19 -8 0").P(1.86f, "h 20 6 32|b 0 34|l 20 -6 32|B 0 34|n 10|c 11").P(2f, "h 20 7 31|b 0 26|l 20 -7 31|B 0 26|n 8|c 9|R -17 9 0|L 19 -8 0").P(2.42f, Up).P(2.62f, Up); m.Pose();
                        m.Fire(1.78f, 0, f[0], 0f, 1.8f, 2.2f, 1600f); m.Fire(1.78f, 1, f[1], 0f, 1.8f, 2.2f, 1600f);
                        { float t = 1.82f; m.Hits.Add(H(t, V(108f, 2f, 24f), 2.1f, 0f, 0.09f, 8f)); m.Knock(f[0], t, V(74f, -26f), 26f, 0.55f, 1f); m.Knock(f[1], t, V(70f, 30f), 26f, 0.55f, 1f); m.Knock(f[6], t + 0.05f, V(62f, 2f), 20f, 0.5f, 1f); }
                        m.Twirl(2.02f, 0.42f, -2f); return m;
                    }

                // ---- Fire: Juggler. One pistol keeps shooting while the other is tossed up, spinning, and shoots by itself all round; caught, it's loaded again ----
                case "juggle":
                    {
                        m = new PistolMock { Len = 2.4f, Look = new V2(12f, -14f), Zoom = 3.45f };
                        Stand(m, 112f, 0f, 74f, -76f, 80f, 78f, -18f, -98f, -8f, 104f, -88f, -44f, -92f, 40f); var f = m.Foes;
                        const string lSide = "l 28 -4 30|B 0 0|w 38|n 6|c 5|L 14 -7 0|R -10 9 0", rSide = "h 28 4 30|b 0 0|w -38|n 6|c 5|R 14 7 0|L -10 -9 0";
                        m.P(0f, Up); for (int i = 0; i < 4; i++) m.P(0.08f + 0.1f * i, i % 2 == 0 ? "l 27 -6 30|h 13 11 28|b 0 12|B 0 0|w 14" : "h 27 6 30|l 13 -11 28|b 0 0|B 0 12|w -14");
                        m.P(0.5f, "h 6 15 15|b 0 20|" + lSide).P(0.6f, "h 11 12 49|b 0 80|" + lSide).P(0.75f, "h 4 15 24|b 0 60").P(1f, "h 3 15 25|b 0 60").P(1.14f, "h 11 12 50|b 0 60|" + lSide).P(1.24f, "h 24 8 29|b 0 0|l 22 -8 29|B 0 0|w 0|c 7");
                        m.P(1.42f, "l 6 -15 15|B 0 20|" + rSide).P(1.52f, "l 11 -12 49|B 0 80|" + rSide).P(1.67f, "l 4 -15 24|B 0 60").P(1.92f, "l 3 -15 25|B 0 60").P(2.06f, "l 11 -12 50|B 0 60|" + rSide).P(2.16f, "l 24 -8 29|B 0 0|h 22 8 29|b 0 0|w 0|c 7").P(2.4f, Up); m.Pose();
                        for (int i = 0; i < 4; i++) m.Fire(0.08f + 0.1f * i, i % 2, f[0], 2f);
                        for (int side = 1; side >= 0; side--)
                        {
                            float a = side == 1 ? 0.57f : 1.49f, b = a + 0.56f; int other = 1 - side; m.Tosses.Add(new PistolMock.Toss { T = a, To = b, High = 46f, Turns = 2.6f, Gun = side, Flat = true });
                            for (int i = 0; i < 6; i++) m.Fire(a - 0.03f + 0.1f * i, other, f[0], 0.4f, 0.8f);
                            for (int i = 0; i < 10; i++) { float t = a + 0.1f + 0.036f * i; Vector3 way = ArenaApp.ZpTossWay(m.Tosses.Last(), t), at = ArenaApp.ZpTossAt(m, m.Tosses.Last(), t); PistolMock.Foe near = m.Foes[1]; float best = 9f; foreach (var e in m.Foes) { Vector3 d = e.Stand - V(at.x, at.y); float g = Mathf.Abs(MathX.WrapPi(Mathf.Atan2(d.y, d.x) - Mathf.Atan2(way.y, way.x))); if (g < best) { best = g; near = e; } } Vector3 aim = (near.At(t) + Chest - at).normalized; aim = (aim + way * 0.35f).normalized; m.FireOn(t, side, 200f, 30f, 5f, 0.25f, at + aim * 9f, aim); }
                            m.Fire(b + 0.12f, side, f[0], 1f, 1.4f, 1.4f); m.Fire(b + 0.2f, other, f[0], 1f, 1.4f, 1.4f);
                        }
                        return m;
                    }

                // ---- Fire: Hang Time. Scooped up off the floor, kept up there by turns, and batted into the rest with both as it comes down ----
                case "hang":
                    {
                        m = new PistolMock { Len = 2.6f, Look = new V2(126f, -22f), Zoom = 3.5f };
                        Stand(m, 82f, 0f, 160f, -30f, 168f, 12f, 206f, -8f, 198f, 40f, 236f, 18f); var f = m.Foes; const float pop = 0.24f, bat = 1.66f;
                        f[0].Up = t => { if (t < pop + 0.05f || t > bat) return 0f; if (t < 0.5f) return 46f * Mathf.Sin(MathX.Pi * 0.5f * L(t, pop + 0.05f, 0.5f)); if (t < 1.4f) return 46f + 7f * Mathf.Sin((t - 0.5f) * MathX.Tau / 0.2f) * 0.6f + 5f * L(t, 0.5f, 1.4f); return Mathf.Lerp(51f, 14f, L(t, 1.4f, bat) * L(t, 1.4f, bat)); };
                        m.Base = t => V(14f * S(t, 0.06f, 0.2f) + 12f * S(t, 0.6f, 1.2f) + 10f * S(t, bat - 0.12f, bat), 0f);
                        m.P(0f, Up).P(0.13f, "h 4 11 13|b 0 -20|l 4 -11 13|B 0 -20|n 24|c 14|L 16 -8 0|R -9 9 0").P(pop, "h 24 7 24|b 0 26|l 24 -7 24|B 0 26|n 4|c 8|L 18 -8 0|R -10 9 0").P(0.36f, "h 22 7 40|b 0 40|l 22 -7 40|B 0 40|n -10|c 2");
                        const string lt = "|w 16|n -13|c 3", rt = "|w -16|n -13|c 3"; for (int i = 0; i < 10; i++) m.P(0.5f + 0.09f * i, i % 2 == 0 ? "w 16|n -12|c 3|s 3" : "w -16|n -12|c 4|s -3"); m.P(0.9f, "L 13 -9 0|R -13 10 0").P(1f, "L 17 -9 4").P(1.1f, "L 20 -9 0|R -11 10 0"); if (lt == rt) return m;
                        m.P(1.44f, "h 2 13 29|b 10 20|l 2 -13 29|B -10 20|w 0|n -8|c 6|s 0|L 14 -9 0|R -12 10 0").P(bat - 0.06f, "h 1 13 26|b 4 0|l 1 -13 26|B -4 0|c 12|n -2").P(bat, "h 28 5 29|b -3 0|l 28 -5 29|B 3 0|c 11|n 24|L 22 -8 0|R -18 10 0").P(bat + 0.09f, "h 20 7 34|b 0 30|l 20 -7 34|B 0 30|n 8|c 10").P(1.98f, "h 20 7 32|b 0 22|l 20 -7 32|B 0 22|n 7|c 8|L 22 -8 0|R -18 10 0").P(2.42f, Up).P(2.6f, Up);
                        for (int k = 0; k < 2; k++) m.Aimed(k, 0.36f, 1.34f, t => f[0].At(t + 0.06f) + Chest, 23f, 0.1f, 0.1f); m.Pose();
                        m.Fire(pop, 0, f[0], 3f, 1.4f, 1.5f, 1500f); m.Fire(pop, 1, f[0], 3f, 1.4f, 1.5f, 1500f); m.Hits.Add(H(pop + 0.045f, V(82f, 0f, 14f), 1.3f, 0f, 0.05f, 4f));
                        for (int i = 0; i < 10; i++) m.Fire(0.5f + 0.09f * i, i % 2, f[0], 1.2f, 1.1f, 1.1f, 1200f);
                        float hit = bat + 0.035f; m.Fire(bat, 0, f[0], 0f, 1.9f, 2.4f, 1700f); m.Fire(bat, 1, f[0], 0f, 1.9f, 2.4f, 1700f); m.Hits.Add(H(hit, V(98f, 0f, 30f), 2.3f, 0f, 0.11f, 9f)); m.Knock(f[0], hit, V(134f, 3f), 24f, 0.5f, 1.2f);
                        for (int i = 1; i < 6; i++) { float t = hit + 0.05f + 0.05f * (f[i].Stand.x - 150f) / 40f, side = f[i].Stand.y < 2f ? -1f : 1f; m.Knock(f[i], t, V(46f, 34f * side), 24f, 0.5f, 1.1f); m.Hits.Add(H(t, f[i].Stand + V(-8f, -6f * side, 22f), 1f, 0.5f * side, 0f, 2.5f)); }
                        m.Twirl(2.02f, 0.4f, -2f); return m;
                    }

                // ---- Alt: Downpour. A leap over their heads, upside down and spinning, both guns straight down ----
                case "downpour":
                    {
                        m = new PistolMock { Len = 2.35f, Look = new V2(128f, -34f), Zoom = 3.6f };
                        Stand(m, 78f, -14f, 98f, 32f, 112f, -42f, 128f, 4f, 152f, 38f, 160f, -26f, 180f, 8f); var f = m.Foes; const float off = 0.24f, down = 1.24f;
                        m.Base = t => V(26f * S(t, 0f, off) + 236f * (0.5f * S(t, off, down) + 0.5f * L(t, off, down)), 0f);
                        m.P(0f, Up + "|u 0|p 0|y 0").P(0.12f, "h 4 12 20|b 0 -20|l 4 -12 20|B 0 -20|n 16|c 9|R 14 7 0|L -10 -7 0|u 0|p 0").P(off, "h 14 12 40|b 0 50|l 14 -12 40|B 0 50|n 2|c 0|R 2 7 0|L -6 -7 6|u 0|p 6").P(0.46f, "u 88|p 128|n 4|R 4 6 9|L 8 -6 12").P(0.56f, "h 5 11 54|b 70 72|l 5 -11 54|B -70 72|u 97|p 180|y 0|n 0|R 2 7 3|L 6 -6 11").P(0.98f, "h 5 11 54|b 70 72|l 5 -11 54|B -70 72|u 94|p 186|y 860|R 2 7 3|L 6 -6 11").P(1.1f, "h 14 14 38|b 20 20|l 14 -14 38|B -20 20|u 50|p 282|y 900|R 8 7 9|L 8 -7 9");
                        m.P(down, "u 0|p 360|h 16 13 26|b 10 0|l 16 -13 26|B -10 0|n 18|c 15|R 15 9 0|L -12 -9 0|y 900").P(1.34f, "h 23 8 28|b -5 0|l 23 -8 28|B 5 0|n 16|c 13").P(1.6f, "h 23 8 28|b -5 0|l 23 -8 28|B 5 0|n 12|c 11|R 15 9 0|L -12 -9 0").P(2.2f, "h 21 9 29|b 0 0|l 21 -9 29|B 0 0|n 7|c 4|R 10 9 0|L -9 -8 0"); m.Pose();
                        for (int i = 0; i < 24; i++) m.FireOn(0.52f + 0.021f * i, i % 2, 200f, 22f, 2f, 0.35f);
                        foreach (var e in f) { Vector3 c = V(126f, 0f), d = (e.Stand - c).normalized; float t = 0.62f + 0.42f * L(e.Stand.x, 70f, 190f); m.Knock(e, t, V(d.x * (d.x > 0f ? 8f : 30f), d.y * 30f), 22f, 0.5f, 1.2f); m.Hits.Add(H(t, e.Stand + V(0f, 0f, 34f), 0.9f, Mathf.Atan2(d.y, d.x), 0f, 2f)); }
                        m.Hits.Add(H(off, V(26f, 0f), 26f, 0f, 0f, 2f, 's')); m.Hits.Add(H(down, V(262f, 0f), 36f, 0f, 0.05f, 6f, 's'));
                        m.Fire(1.4f, 0, f[6], 9f, 1.2f, 1.4f); m.Fire(1.48f, 1, f[4], 9f, 1.2f, 1.4f); m.Twirl(1.68f, 0.44f, -2f); return m;
                    }

                // ---- Alt: Dead Eye. Both lasers run over them and mark six; six shots in a blink; they fall when the guns are put away ----
                case "deadeye":
                    {
                        m = new PistolMock { Len = 2.55f, Look = new V2(90f, -10f), Zoom = 3.35f };
                        Stand(m, 60f, -92f, 126f, -56f, 164f, -16f, 168f, 24f, 128f, 60f, 62f, 94f); var f = m.Foes; const float click = 1.74f; var L0 = new[] { 0, 1, 2 }; var R0 = new[] { 5, 4, 3 };
                        Func<int, int, Vector3> who = (gun, i) => f[gun == 0 ? L0[i] : R0[i]].Stand + Chest; const float a0 = 0.34f, gap = 0.17f, b0 = 1.06f, quick = 0.1f;
                        Func<int, float, Vector3> sweep = (gun, t) => { int i = Mathf.Clamp((int)((t - a0) / gap), 0, 1); float u = S(t, a0 + gap * i + 0.05f, a0 + gap * (i + 1)); return Vector3.Lerp(who(gun, i), who(gun, i + 1), u); };
                        Func<int, float, Vector3> snap = (gun, t) => { float t0 = b0 + (gun == 0 ? 0f : quick * 0.5f); int i = Mathf.Clamp((int)((t - t0) / quick), 0, 1); return Vector3.Lerp(who(gun, i), who(gun, i + 1), S(t, t0 + quick * i + 0.045f, t0 + quick * (i + 1) - 0.01f)); };
                        m.P(0f, Up).P(0.14f, "h 7 12 43|b 0 78|l 7 -12 43|B 0 78|n -4|c 2").P(0.24f, "h 7 12 43|b 0 80|l 7 -12 43|B 0 80|n -5|c 2").P(0.36f, "n 10|c 9|R -8 13 0|L 9 -13 0").P(1f, "n 12|c 10|w 0").P(1.32f, "n 9|c 10|h 14 12 42|b 0 70|l 14 -12 42|B 0 70|R -8 13 0|L 9 -13 0").P(1.44f, "h 13 13 34|b 0 40|l 13 -13 34|B 0 40|n 0|c 4").P(click, "h 4 13 17|b 0 -74|l 4 -13 17|B 0 -74|n -4|c 0|R -3 9 0|L 3 -8 0").P(2.1f, "h 4 13 17|b 0 -74|l 4 -13 17|B 0 -74|n -4|c 0|R -3 9 0|L 3 -8 0").P(2.5f, Up);
                        for (int k = 0; k < 2; k++) { int gun = k; m.Aimed(k, 0.26f, 0.98f, t => sweep(gun, t), 24f, 0.08f, 0.02f); m.Aimed(k, 0.98f, 1.33f, t => snap(gun, t), 26f, 0.02f, 0.08f); } m.Pose();
                        for (int i = 0; i < 6; i++) { int gun = i % 2, k = i / 2; float t = b0 + quick * 0.5f * i + 0.01f; var s = m.Fire(t, gun, f[gun == 0 ? L0[k] : R0[k]], 0f, 1.5f, 1.4f, 2600f); s.Red = true; }
                        for (int i = 0; i < 6; i++) { Vector3 d = f[i].Stand.normalized; float t = click + 0.012f * i; m.Knock(f[i], t, d * 36f, 32f, 0.55f, 1.2f); m.Hits.Add(H(t, f[i].Stand + Chest, 1.5f, Mathf.Atan2(d.y, d.x), i == 0 ? 0.07f : 0f, i == 0 ? 8f : 1f, 'h', true)); }
                        m.Twirl(1.36f, 0.36f, -3f);
                        m.Fx = (a, glow) => { for (int k = 0; k < 2; k++) if (a.ZpIn(0.3f, 0.99f)) a.ZpBeam(k, ZpMeetOf(m, k), 1f, glow); for (int i = 0; i < 3; i++) { a.ZpMark(f[L0[i]], a0 + gap * i, b0 + quick * i + 0.05f, click, glow); a.ZpMark(f[R0[i]], a0 + gap * i, b0 + quick * i + 0.1f, click, glow); } };
                        return m;
                    }

                // ---- Alt: Coin Toss. A coin flicked up, shot out of the air, and the round goes on from one to the next ----
                case "coin":
                    {
                        m = new PistolMock { Len = 2.35f, Look = new V2(118f, -22f), Zoom = 3.45f };
                        Stand(m, 104f, -34f, 128f, 40f, 160f, -56f, 178f, 14f, 214f, -30f, 226f, 46f); var f = m.Foes; const float flick = 0.3f, shot = 0.74f, ping = 0.775f; Vector3 top = V(44f, -4f, 78f);
                        m.LeftAway = t => t > 0.12f && t < 1.98f;
                        m.P(0f, Up).P(0.12f, "l 1 -12 16|B 0 -70|h 16 10 28|w 4").P(0.24f, "l 15 -8 25|B 0 0|n 4|c 5|h 11 13 24|b 0 -10|w 14").P(flick, "l 17 -8 36|n 0|c 2|w 14").P(0.42f, "l 15 -11 31|h 9 13 20|b 0 -20|n -3|w 8").P(0.6f, "h 9 13 22|b 0 -10|l 8 -15 26|n -4|c 3").P(0.72f, "n -10|c 5|w -20|l 4 -16 24|R -9 9 0|L 10 -8 0").P(0.9f, "n -8|c 5|w -18|l 4 -16 24").P(1.1f, "h 18 10 34|b 0 40|n 0|c 3|w -4|l 9 -12 26").P(1.36f, "l 18 -8 36|h 12 13 27|b 0 50|w 12").P(1.44f, "l 18 -8 31|n 5|c 4").P(1.6f, "l 14 -9 33").P(1.92f, "l 1 -12 16|h 16 11 28|b 0 20|w 4").P(2.2f, Up);
                        Func<float, Vector3> coin = t => t < shot + 0.03f ? Vector3.Lerp(V(20f, -8f, 40f), top, L(t, flick, ping)) + V(0f, 0f, 26f * Hop(t, flick, ping)) : Vector3.Lerp(top, V(20f, -8f, 37f), L(t, ping, 1.4f)) + V(0f, 0f, 44f * Hop(t, ping, 1.4f));
                        m.Aimed(1, 0.62f, 0.86f, t => top, 25f, 0.1f, 0.14f); m.Pose();
                        var s = new PistolMock.Shot { T = shot, Gun = 1, From = ArenaApp.ZpMuzzleAt(m, 1, shot), To = top, End = ping, Kick = 1.8f, Big = 1.6f, Way2 = new V2(0.6f, 0f) }; m.Shots.Add(s); m.Hits.Add(H(ping, top, 1.2f, 0f, 0.09f, 3f));
                        var path = new List<Vector3> { top }; var when = new List<float> { ping }; for (int i = 0; i < 6; i++) { path.Add(f[i].Stand + Chest); when.Add(ping + 0.075f * (i + 1)); }
                        for (int i = 0; i < 6; i++) { Vector3 d = path[i + 1] - path[i]; d.z = 0f; d = d.normalized; bool last = i == 5; m.Knock(f[i], when[i + 1], last ? new Vector3(40f, 22f, 0f) : d * 15f, last ? 36f : 12f, last ? 0.6f : 0.4f, 1f); m.Hits.Add(H(when[i + 1], path[i + 1], last ? 2f : 1.1f, Mathf.Atan2(d.y, d.x), last ? 0.07f : 0.012f, last ? 7f : 2.5f)); }
                        m.Fx = (a, glow) => { a.ZpRicochet(path, when, glow); a.ZpCoin(coin, flick, 1.4f, glow); };
                        m.Twirl(1.5f, 0.36f, -2f, 1); return m;
                    }

                // ---- Alt: Cartwheel. Over sideways without a hand on the floor, both guns on them all the way round ----
                case "wheel":
                    {
                        m = new PistolMock { Len = 2.05f, Look = new V2(84f, -6f), Zoom = 3.4f };
                        Stand(m, 124f, -34f, 140f, 14f, 120f, 56f, 176f, -10f, 180f, 40f, 0f, 14f); var f = m.Foes; const float off = 0.22f, down = 0.9f;
                        m.Base = t => V(0f, -92f - 6f * S(t, 0f, 0.14f) + 16f * S(t, 0.14f, off) + 168f * (0.4f * S(t, off, down) + 0.6f * L(t, off, down)) + 20f * (1f - Mathf.Pow(1f - L(t, down, 1.2f), 3f)), 0f);
                        const string star = "R 0 19 8|L 0 -19 8"; m.P(0f, Up + "|r 0|u 0").P(0.14f, "h 14 14 24|b 0 0|l 14 -14 24|B 0 0|c 11|s -14|r -8|u 0|R -2 14 0|L 4 -12 0").P(off, "c 3|s 12|r 26|u 5|R -1 15 0|L 2 -17 7").P(0.4f, "r 118|u 30|s 4|n 4|c 0|" + star).P(0.56f, "r 188|u 36|" + star).P(0.74f, "r 276|u 26|" + star).P(down, "r 356|u 0|c 12|s -10|R 3 17 0|L -2 -15 0").P(0.98f, "r 364|c 15|s -14|n 14").P(1.22f, "r 360|c 12|s -8|n 12|R 3 17 0|L -2 -15 0").P(1.8f, Up);
                        m.P(1.3f, "h 22 9 29|b 0 0|l 22 -9 29|B 0 0"); Func<float, int> pick = t => t < 0.5f ? 0 : t < 0.78f ? 1 : 2; for (int k = 0; k < 2; k++) { int gun = k; m.Aimed(k, 0.16f, 1.24f, t => Vector3.Lerp(f[0].Stand, f[gun == 0 ? 1 : 2].Stand, S(t, 0.3f, 0.9f)) + Chest, 24f, 0.08f, 0.1f); } m.Pose();
                        for (int i = 0; i < 16; i++) { float t = off + 0.045f * i; m.Fire(t, i % 2, f[i % 5 == 3 ? 3 : i % 5 == 4 ? 4 : pick(t)], 4f, 0.7f); }
                        m.Fire(1.06f, 0, f[1], 0f, 1.6f, 1.8f, 1500f); m.Fire(1.06f, 1, f[2], 0f, 1.6f, 1.8f, 1500f); for (int i = 0; i < 5; i++) m.Knock(f[i], 1.12f, V(34f, (f[i].Stand.y - 10f) * 0.4f), i == 1 || i == 2 ? 20f : 0f, 0.45f, i == 1 || i == 2 ? 1f : 0f);
                        float kick = 0.62f; m.Knock(f[5], kick, V(66f, 34f), 34f, 0.6f, 1.2f); m.Hits.Add(H(kick, V(0f, 8f, 34f), 1.5f, 0.5f, 0.05f, 5f)); m.Hits.Add(H(down, V(0f, 76f), 28f, 0f, 0f, 3f, 's'));
                        m.Twirl(1.36f, 0.4f, -2f); return m;
                    }

                // ---- Alt: Shears. The laser sights turned up: arms flung wide, two long beams swept shut like scissors ----
                case "shears":
                    {
                        m = new PistolMock { Len = 2.2f, Look = new V2(100f, -16f), Zoom = 3.45f };
                        Stand(m, 88f, -74f, 92f, 78f, 142f, -84f, 148f, 82f, 176f, -36f, 180f, 34f, 118f, -30f, 122f, 32f); var f = m.Foes; const float on = 0.3f, go = 0.46f, shut = 0.78f;
                        Func<float, float> open = t => t < go ? 78f : 78f - 96f * Mathf.Pow(L(t, go, shut), 1.6f);
                        m.P(0f, Up).P(0.12f, "h 13 -6 31|b -50 0|l 13 6 28|B 50 0|c 9|n 12|w 0").P(0.28f, "h 4 28 32|b 78 0|l 4 -28 32|B -78 0|c 4|n -9|R -7 13 0|L 8 -13 0").P(go, "h 3 28 32|b 78 0|l 3 -28 32|B -78 0|c 5|n -11|R -7 13 0|L 8 -13 0");
                        for (int i = 1; i <= 8; i++) { float t = go + (shut - go) * i / 8f, g = open(t); Vector3 r = V(2f, 10f) + 25f * V(Mathf.Cos(g * Mathf.Deg2Rad), Mathf.Sin(g * Mathf.Deg2Rad)); if (r.y < -5f) r.y = -5f; m.P(t, "h " + N(r.x) + " " + N(r.y) + " 32|b " + N(g) + " 0|l " + N(r.x) + " " + N(-r.y) + " 27|B " + N(-g) + " 0"); }
                        m.P(0.66f, "n 4|c 9").P(shut, "n 20|c 13|R -14 11 0|L 17 -9 0").P(1.02f, "h 22 -7 32|b -20 0|l 22 7 27|B 20 0|n 16|c 12").P(1.3f, "h 14 11 38|b 0 60|l 14 -11 38|B 0 60|n -2|c 4|R -14 11 0|L 17 -9 0").P(1.6f, "h 14 11 38|b 0 60|l 14 -11 38|B 0 60").P(2.1f, Up);
                        m.Base = t => V(14f * S(t, go + 0.08f, shut), 0f); m.Pose();
                        for (int i = 0; i < 8; i++) { var e = f[i]; float g = Mathf.Abs(Mathf.Atan2(e.Stand.y, e.Stand.x)) * Mathf.Rad2Deg, t = go; while (t < shut && open(t) > g) t += 0.004f; float side = e.Stand.y < 0f ? 1f : -1f; m.Knock(e, t, V(6f, side * (Mathf.Abs(e.Stand.y) - 17f)), 8f, 0.3f, 1f); m.Hits.Add(H(t, e.Stand + Chest, 1f, side * 1.4f, 0f, 2f, 'h', true)); }
                        Vector3 mid = V(132f, 0f, 24f); m.Hits.Add(H(shut + 0.02f, mid, 2.6f, 0f, 0.12f, 10f, 'h', true)); foreach (var e in f) { Vector3 q = e.At(shut + 0.06f), d = q - V(110f, 0f); d.z = 0f; d = d.normalized; m.Knock(e, shut + 0.04f, d * 40f + V(16f, 0f), 34f, 0.6f, 1.3f); }
                        m.Fx = (a, glow) => { if (a.ZpIn(on, 1f)) a.ZpShears(on, go, shut, 1f, 262f, glow); a.ZpSmoke(1.1f, glow); };
                        m.Twirl(1.62f, 0.4f, -2f); return m;
                    }
            }
            throw new Exception("no such move: " + id);
        }
        static Vector3 ZpMeetOf(PistolMock m, int gun) => m.Aims.First(a => a.Gun == gun).At(ArenaApp.ZpT);
    }

    public partial class ArenaApp
    {
        public static PistolMock ZpNow;
        public static float ZpT, ZpReal;
        public static V2 ZpHome;
        static readonly float ZpU = MsHeroU * Defs.Get(Role.Dps).BodyR / 18f;  // px to one of its units
        const float ZpBarrel = 11.5f * SdK, ZpOver = 1.8f * SdK;
        readonly KtBody zpBody = new KtBody();
        static readonly float[] zpQ = new float[KtN];
        static readonly Rgba ZpInk = new Rgba(0.03f, 0.03f, 0.05f), ZpGold = new Rgba(1f, 0.8f, 0.36f), ZpPale = new Rgba(1f, 0.96f, 0.82f), ZpDust = new Rgba(0.6f, 0.57f, 0.53f), ZpBrass = new Rgba(1f, 0.76f, 0.3f);

        static bool ZpOn(Player p) => ZpNow != null && p != null && p.Weapon != null && p.Weapon.Id == WeaponId.TwinPistols;
        public bool ZpIn(float a, float b) => ZpT >= a && ZpT < b;

        /// The body `t` into the script: its arms on what they aim at, kicked by its own shots.
        static void ZpPose(PistolMock m, float t, float[] v, bool kicked = true)
        {
            for (int k = 0; k < KtN; k++) v[k] = m.Body.At(k, t, 0f);
            float calm = Mathf.Sin(ZpReal * 2.4f); v[KtHand + 2] += 0.3f * calm; v[KtLeft + 2] += 0.3f * calm; v[KtCrouch] += 0.3f * calm;
            Vector3 at = m.Base(t);
            foreach (var a in m.Aims)
            {
                float w = PistolMocks.S(t, a.A, a.A + a.In) * (1f - PistolMocks.S(t, a.B, a.B + a.Out)); if (w <= 0.001f) continue;
                int hand = a.Gun == 1 ? KtHand : KtLeft, gun = a.Gun == 1 ? KtBlade : TmBlade; float s = a.Gun == 1 ? 1f : -1f, tw = v[KtTwist] * Mathf.Deg2Rad;
                Vector3 sh = new Vector3(-s * 10f * Mathf.Sin(tw) + 0.22f * v[KtLean], s * 10f * Mathf.Cos(tw) + 0.22f * v[KtSide], 32f - 0.7f * v[KtCrouch]), way = (ZpFig(v, a.At(t) - at) - sh).normalized;
                Vector3 to = Vector3.Lerp(KtWay(v[gun], v[gun + 1]), way, w).normalized, h = Vector3.Lerp(KtV(v, hand), sh + way * a.Reach, w);
                v[hand] = h.x; v[hand + 1] = h.y; v[hand + 2] = h.z; v[gun] = Mathf.Atan2(to.y, to.x) * Mathf.Rad2Deg; v[gun + 1] = Mathf.Asin(Mathf.Clamp(to.z, -1f, 1f)) * Mathf.Rad2Deg;
            }
            if (!kicked) return;
            foreach (var b in m.Shots)
            {
                float a = t - b.T, life = 0.12f + 0.05f * b.Kick; if (!b.Held || a < 0f || a > life) continue;
                float k = Mathf.Sqrt(b.Kick) * (1f - a / life) * (1f - a / life); int hand = b.Gun == 1 ? KtHand : KtLeft, gun = b.Gun == 1 ? KtBlade : TmBlade; Vector3 way = KtWay(v[gun], v[gun + 1]);
                v[hand] -= way.x * 5.5f * k; v[hand + 1] -= way.y * 5.5f * k; v[hand + 2] -= way.z * 4f * k - 2.2f * k; v[gun + 1] += 20f * k * Mathf.Clamp01(1.2f - v[gun + 1] / 80f); v[KtTwist] += (b.Gun == 1 ? 6f : -6f) * k; v[KtLean] -= 4f * k;
            }
        }

        static Vector3 ZpOut(float[] v, Vector3 fig) { var d = KtTurn(v, fig - new Vector3(0f, 0f, KtHips)); return new Vector3(d.x, d.y, d.z + KtHips + v[KtUp]) * ZpU; }
        static Vector3 ZpFig(float[] v, Vector3 px) { var hips = new Vector3(0f, 0f, KtHips); return KtUnturn(v, px / ZpU - hips - new Vector3(0f, 0f, v[KtUp])) + hips; }
        static Vector3 ZpArena(Vector3 px) => new Vector3(ZpHome.X + px.x, ZpHome.Y + px.y, Mathf.Max(1f, px.z));
        static Vector3 ZpUpOf(float round, float up) { round *= Mathf.Deg2Rad; up *= Mathf.Deg2Rad; return new Vector3(-Mathf.Sin(up) * Mathf.Cos(round), -Mathf.Sin(up) * Mathf.Sin(round), Mathf.Cos(up)); }

        /// The muzzle of a gun at `t` and the way it points, in px from where the move began.
        public static Vector3 ZpMuzzleAt(PistolMock m, int gun, float t, bool kicked = false)
        {
            ZpPose(m, t, zpQ, kicked); int b = gun == 1 ? KtBlade : TmBlade; return ZpOut(zpQ, KtV(zpQ, gun == 1 ? KtHand : KtLeft) + KtWay(zpQ[b], zpQ[b + 1]) * ZpBarrel + ZpUpOf(zpQ[b], zpQ[b + 1]) * ZpOver) + m.Base(t);
        }
        public static Vector3 ZpWayAt(PistolMock m, int gun, float t) { ZpPose(m, t, zpQ, false); int b = gun == 1 ? KtBlade : TmBlade; return KtTurn(zpQ, KtWay(zpQ[b], zpQ[b + 1])); }
        static Vector3 ZpHandAt(PistolMock m, int gun, float t) { ZpPose(m, t, zpQ, false); return ZpOut(zpQ, KtV(zpQ, gun == 1 ? KtHand : KtLeft)) + m.Base(t); }
        public static Vector3 ZpTossAt(PistolMock m, PistolMock.Toss s, float t) { float u = Mathf.Clamp01((t - s.T) / (s.To - s.T)); return Vector3.Lerp(ZpHandAt(m, s.Gun, s.T), ZpHandAt(m, s.Gun, s.To), u) + new Vector3(0f, 0f, s.High * 4f * u * (1f - u)); }
        public static Vector3 ZpTossWay(PistolMock.Toss s, float t) { float g = Mathf.Clamp01((t - s.T) / (s.To - s.T)) * s.Turns * MathX.Tau * (s.Gun == 1 ? 1f : -1f); return new Vector3(Mathf.Cos(g), Mathf.Sin(g), -0.28f).normalized; }

        KtBody ZpK(Player p)
        {
            var k = zpBody; k.Weapon = p.Weapon.Id; ZpPose(ZpNow, ZpT, k.Now);
            k.Stepped = true; k.Walks = false; k.Legs = 9f; k.At = KtClock - 1f; k.LegsOn = 1f; k.Clock = KtClock; k.Path.Clear(); return k;
        }

        void ZpPistol(Vector3 at, Vector3 way, Vector3 up)
        {
            var g = WpFind("Pistol", Kit.Soldier); if (g == null) return;
            BmPlace(at, way, up); bmScale = SdK * 1.12f; bmTint = Rgba.White; bmHot = default(Rgba); BmDraw(g.M.Part("Pistol", BmLevel), 1f, 0f);
        }

        bool ZpSoldier(Player p, float r, float t, Rgba col)
        {
            EngFrame(p.Disp, p.Aim, r, t, col.A, 0f); if (!PvModelBegin(mO)) return false;
            float unit = mU, T = ZpT; MsBeginHere(unit * M3Scale, MsHeroEdge(p.Def.Color)); HeroLean(p); msCast = true;
            var v = ZpK(p).Now; int role = Mathf.Min((int)p.Role, 2); Vector3 rh = KtV(v, KtHand), lh = KtV(v, KtLeft), wr = KtWay(v[KtBlade], v[KtBlade + 1]), wl = KtWay(v[TmBlade], v[TmBlade + 1]), ur = ZpUpOf(v[KtBlade], v[KtBlade + 1]), ul = ZpUpOf(v[TmBlade], v[TmBlade + 1]);
            var body = WpBodyOf(p.Id); if (body.R.sqrMagnitude > 1f) { rh = body.R + Vector3.ClampMagnitude(rh - body.R, 27f); lh = body.L + Vector3.ClampMagnitude(lh - body.L, 27f); }
            bool away = ZpNow.LeftAway(T); PistolMock.Toss tr = ZpNow.Tosses.FirstOrDefault(s => s.Gun == 1 && T >= s.T && T < s.To), tl = ZpNow.Tosses.FirstOrDefault(s => s.Gun == 0 && T >= s.T && T < s.To);
            mU = unit * MsHeroU; heroRodR = tr != null ? new Vector3(0.3f, 0f, 0.95f) : wr; heroRodL = away || tl != null ? new Vector3(0.3f, 0f, 0.95f) : wl; heroTwist = float.NaN; heroBrace = 0f; heroElbowR = Vector3.zero; sdOn = false; sdMoveNow = null;
            MsHero(p, role, rh, lh, true, true, t); heroRodL = heroRodR = Vector3.right;
            mU = unit * MsHeroU; msGloss = 0.7f; m3Bias = 0f;
            for (int gun = 0; gun < 2; gun++)
            {
                var toss = gun == 1 ? tr : tl; Vector3 at = gun == 1 ? rh : lh, way = gun == 1 ? wr : wl, up = gun == 1 ? ur : ul;
                if (toss != null) { at = ZpFig(v, ZpTossAt(ZpNow, toss, T) - ZpNow.Base(T)); Vector3 w = ZpTossWay(toss, T); way = KtUnturn(v, w); up = KtUnturn(v, new Vector3(0.28f * w.x, 0.28f * w.y, 0.96f).normalized); up = (up - way * Vector3.Dot(up, way)).normalized; }
                else if (gun == 0 && away) { at = new Vector3(0.5f, -9.4f, 15f); way = KtWay(0f, -78f); up = ZpUpOf(0f, -78f); }
                foreach (var s in ZpNow.Spins) if (s.Gun == gun && T > s.T && T < s.T + s.Dur) { float g = PistolMocks.S(T, s.T, s.T + s.Dur) * s.Turns * MathX.Tau; Vector3 a = way * Mathf.Cos(g) + up * Mathf.Sin(g); up = up * Mathf.Cos(g) - way * Mathf.Sin(g); way = a; }
                ZpPistol(at, way, up);
            }
            msCast = false; MsEnd(MsHeroKey(p.Id, 0), p.Aim, Time.frameCount); PvModelEnd(); return true;
        }

        // --- The rounds, the brass and the blows -----------------------------------------------------------------------------------

        void ZpFx(bool glow)
        {
            if (ZpNow == null || !game.Players.Values.Any(ZpOn)) return;
            var m = ZpNow; m.Fx(this, glow);
            foreach (var s in m.Shots) { float a = ZpReal - m.Real(s.T); if (ZpT >= s.T && a >= 0f && a < 1.1f) ZpRound(s, a, glow); }
            foreach (var s in m.Tosses) if (ZpT > s.T && ZpT < s.To && !glow)  // the blur of a gun spinning in the air
                { Vector3 c = ZpArena(ZpTossAt(m, s, ZpT)); EfBegin(new V2(c.x, c.y), c.z); for (int i = 0; i < 14; i++) { Vector3 d0 = ZpTossWay(s, ZpT - 0.007f * i), d1 = ZpTossWay(s, ZpT - 0.007f * (i + 1)); EfBar(c + d0 * 13f, c + d1 * 13f, 3f * (1f - i / 14f), 3f * (1f - (i + 1) / 14f), ZpGold.WithAlpha(0.6f * (1f - i / 14f)), ZpGold.WithAlpha(0.6f * (1f - (i + 1) / 14f))); } EfEnd(); }
            foreach (var h in m.Hits)
            {
                float a = ZpReal - m.Real(h.T); if (ZpT < h.T || a < 0f || a > 1.2f) continue;
                Vector3 at = ZpArena(h.At); int seed = (int)(h.T * 977f + h.At.y); V2 c = new V2(at.x, at.y); oaCol = h.Red ? Game.TpLaserColor : OaGold; EfBegin(c, Mathf.Max(6f, at.z));
                if (h.Kind == 's') ZpKickUp(c, h.Size, a, seed, glow); else if (h.Kind == 'd') ZpChip(c, a, seed, glow); else OaHit(at, h.Dir, h.Size, a, seed, glow); EfEnd();
            }
        }

        /// A round on its way, the light and smoke at the muzzle (no flash drawn, as in the game's other guns) and its casing.
        void ZpRound(PistolMock.Shot s, float a, bool glow)
        {
            Rgba col = s.Red ? Game.TpLaserColor : ZpGold; Vector3 o = ZpArena(s.From), e = ZpArena(s.To), d = (e - o).normalized; float far = (e - o).magnitude, fly = Mathf.Max(0.01f, s.End - s.T), len = Mathf.Min(far, (s.Big > 1.3f ? 62f : 46f)), run = far * (ZpT - s.T) / fly; int seed = (int)(s.T * 613f) + s.Gun * 7; V2 c = new V2(o.x, o.y);
            if (run - len < far) { Vector3 h = o + d * Mathf.Min(run + 10f, far), b = o + d * Mathf.Clamp(run - len, 0f, far); V2 mid = new V2(h.x, h.y); if ((h - b).magnitude > 1f) { EfBegin(mid, h.z); if (glow) EfPuff(mid, h.z, 15f * s.Big, col.WithAlpha(0.4f)); else { EfBar(b, h, 0.6f, 5.6f * s.Big, col.WithAlpha(0f), col.WithAlpha(0.6f)); EfBar(b, h, 0.4f, 3f * s.Big, col.WithAlpha(0.1f), col); EfBar(Vector3.Lerp(b, h, 0.5f), h, 0.3f, 1.8f * s.Big, ZpPale.WithAlpha(0f), Rgba.White); } EfEnd(); } }
            EfBegin(c, Mathf.Max(6f, o.z));
            if (glow) { float u = a / 0.09f; if (u < 1f) { EfPuff(c, o.z, 24f * Mathf.Sqrt(s.Big) * (1f - 0.3f * u), col.WithAlpha(0.6f * (1f - u))); EfPuff(c, 3f, 34f * s.Big, col.WithAlpha(0.16f * (1f - u))); } EfEnd(); return; }
            for (int i = 0; i < 3 + 2 * s.Big; i++) { float v = Mathf.Clamp01(a / (0.3f + 0.2f * Mathf.Abs(EfNoise(seed + i * 5)))); if (v >= 1f) continue; Vector3 q = o + d * (4f + 13f * KnUp(v)) + new Vector3(EfNoise(seed + i * 3) * 6f * v, EfNoise(seed + i * 11) * 6f * v, 12f * v); EfPuff(new V2(q.x, q.y), Mathf.Max(3f, q.z), 2f + 5f * v, new Rgba(0.82f, 0.8f, 0.77f, 0.26f * (1f - v))); }
            EfEnd();
            float side = s.Gun == 1 ? 1f : -1f, vz = 95f + 30f * EfNoise(seed), z = o.z + vz * a - 330f * a * a, t = a; if (z < 1.5f) { t = (vz + Mathf.Sqrt(vz * vz + 1320f * Mathf.Max(0f, o.z - 1.5f))) / 660f; z = 1.5f + 7f * Mathf.Abs(Mathf.Sin((a - t) * 16f)) * Mathf.Clamp01(1f - (a - t) * 4f); t = Mathf.Min(a, t + 0.12f); }
            Vector3 out_ = new Vector3(-d.y * side, d.x * side, 0f) * (52f + 22f * EfNoise(seed + 3)) - d * 22f, k = o - d * 9f + out_ * t; k.z = z; float turn = a > t ? seed : seed + a * 26f; Vector3 way = new Vector3(Mathf.Cos(turn), Mathf.Sin(turn * 0.7f), a > t ? 0f : Mathf.Sin(turn)) * 2.3f; float fade = Mathf.Clamp01((1.1f - a) / 0.3f);
            EfBegin(new V2(k.x, k.y), k.z); EfBar(k - way * 1.15f, k + way * 1.15f, 3.4f, 3.4f, ZpInk.WithAlpha(0.8f * fade), ZpInk.WithAlpha(0.8f * fade)); EfBar(k - way, k + way, 2.2f, 2.2f, ZpBrass.WithAlpha(fade), ZpPale.WithAlpha(fade)); EfEnd();
        }

        void ZpChip(V2 c, float a, int seed, bool glow)
        {
            if (glow) { if (a < 0.08f) EfPuff(c, 4f, 12f, ZpGold.WithAlpha(0.5f * (1f - a / 0.08f))); return; }
            float cool = Mathf.Clamp01(1.4f - a / 0.8f); EfDown(); Circle(c, 3f, ZpInk.WithAlpha(0.6f * cool), 10); EfUp();
            for (int i = 0; i < 5; i++) { float u = a / 0.22f; if (u >= 1f) break; float g = i * 1.26f + EfNoise(seed + i); Vector3 d = new Vector3(Mathf.Cos(g) * 0.7f, Mathf.Sin(g) * 0.7f, 1f), o = new Vector3(c.X, c.Y, 1f) + d * (18f * KnUp(u)); EfBar(o, o + d * (6f * (1f - u)), 1.8f * (1f - u), 0.3f, ZpPale, ZpGold.WithAlpha(0f)); }
            for (int i = 0; i < 3; i++) { float v = a / 0.45f; if (v < 1f) EfPuff(c + V2.FromAngle(i * 2.1f + seed) * (6f * v), 3f + 12f * v, 3f + 5f * v, ZpDust.WithAlpha(0.3f * (1f - v))); }
        }

        void ZpKickUp(V2 c, float r, float a, int seed, bool glow)
        {
            float v = a / 0.6f; if (v >= 1f || glow) return;
            if (a < 0.24f) EfWave(c, r * 1.3f * KnUp(a / 0.24f), 8f * (1f - a / 0.24f) + 1f, new Rgba(0.9f, 0.86f, 0.78f, 0.5f * (1f - a / 0.24f)));
            for (int i = 0; i < 10; i++) EfPuff(c + V2.FromAngle(i * MathX.Tau / 10f + 0.5f * EfNoise(seed + i)) * (r * (0.3f + 0.9f * KnUp(v))), 4f + 9f * v, r * (0.2f + 0.24f * v), ZpDust.WithAlpha(0.36f * (1f - v)));
        }

        // --- What a move has of its own ------------------------------------------------------------------------------------------

        void ZpRay(Vector3 a, Vector3 b, float w, float al, bool glow)
        {
            Vector3 o = ZpArena(a), e = ZpArena(b); V2 mid = new V2((o.x + e.x) * 0.5f, (o.y + e.y) * 0.5f); Rgba c = Game.TpLaserColor; EfBegin(mid, o.z);
            if (glow) { int n = 14; for (int i = 0; i <= n; i++) { Vector3 q = Vector3.Lerp(o, e, (float)i / n); EfPuff(new V2(q.x, q.y), q.z, 6f + 6f * w, c.WithAlpha(0.12f * al * Mathf.Min(2f, w))); } }
            else { EfBar(o, e, 3.4f * w, 3.4f * w, c.WithAlpha(0.35f * al), c.WithAlpha(0.35f * al)); EfBar(o, e, 1.6f * w, 1.6f * w, c.WithAlpha(al), c.WithAlpha(al)); if (w > 1.5f) EfBar(o, e, 0.8f * w, 0.8f * w, Rgba.White.WithAlpha(0.95f * al), Rgba.White.WithAlpha(0.95f * al)); }
            EfEnd();
        }
        /// A laser sight from a gun to what it's on.
        public void ZpBeam(int gun, Vector3 to, float w, bool glow) { Vector3 o = ZpMuzzleAt(ZpNow, gun, ZpT); Vector3 d = to - o; ZpRay(o, to - d.normalized * 7f, w, 0.85f + 0.15f * Mathf.Sin(ZpReal * 47f), glow); }

        /// Dead Eye: a red mark that closes on someone, burns where the shot went in, and is gone when they fall.
        public void ZpMark(PistolMock.Foe f, float from, float shot, float click, bool glow)
        {
            if (ZpT < from || ZpT > click) return; Vector3 w = ZpArena(f.At(ZpT) + new Vector3(0f, 0f, 56f)); V2 c = new V2(w.x, w.y); float on = Mathf.Clamp01((ZpT - from) / 0.1f), r = Mathf.Lerp(26f, 9f, KnUp(on)), turn = Mathf.PI * 0.25f + (1f - on) * 2f; bool hit = ZpT >= shot; Rgba col = Game.TpLaserColor; Vector3 up = EfAcross(new Vector3(1f, 0f, 0f)).normalized;
            EfBegin(c, w.z); Vector3 zz = new Vector3(0f, 0f, 1f), xx = new Vector3(1f, 0f, 0f);
            if (glow) { EfPuff(c, w.z, hit ? 17f : 14f, col.WithAlpha(hit ? 0.55f : 0.35f * on)); EfEnd(); return; }
            for (int i = 0; i < 4; i++) { float g = turn + i * Mathf.PI * 0.5f; Vector3 d = xx * Mathf.Cos(g) + zz * Mathf.Sin(g), a = w + d * (hit ? 0f : r * 0.4f), b = w + d * r; EfBar(a, b, 5.6f, 5.6f, ZpInk.WithAlpha(on), ZpInk.WithAlpha(on)); EfBar(a, b, 3.2f, 3.2f, hit ? ZpPale : col.WithAlpha(on), col.WithAlpha(on)); }
            EfEnd(); EfBegin(ZpXY(f.At(ZpT)), 2f); EfDown(); Arc(ZpXY(f.At(ZpT)), 19f, 1.1f, col.WithAlpha(0.6f * on), 28); EfUp(); EfEnd(); if (up.x > 9f) return;
        }
        static V2 ZpXY(Vector3 px) => new V2(ZpHome.X + px.x, ZpHome.Y + px.y);

        /// Coin Toss: the coin, turning over and over.
        public void ZpCoin(Func<float, Vector3> at, float from, float to, bool glow)
        {
            if (ZpT < from || ZpT > to) return; Vector3 q = ZpArena(at(ZpT)); V2 c = new V2(q.x, q.y); float g = ZpT * 34f, k = Mathf.Abs(Mathf.Cos(g)); EfBegin(c, q.z);
            if (glow) { EfPuff(c, q.z, 15f + 9f * (1f - k), ZpGold.WithAlpha(0.55f)); EfEnd(); return; }
            for (int pass = 0; pass < 2; pass++) for (int i = -4; i <= 4; i++) { float big = pass == 0 ? 6.4f : 5f, x = i / 4.5f, h = big * Mathf.Sqrt(1f - x * x) * k + (pass == 0 ? 1.7f : 0.6f); Vector3 o = q + new Vector3(x * big, 0f, 0f), d = new Vector3(0f, 0f, h); EfBar(o - d, o + d, big * 0.27f, big * 0.27f, pass == 0 ? ZpInk : ZpBrass, pass == 0 ? ZpInk : ZpGold.Mix(Rgba.White, 0.3f + 0.6f * (1f - k))); }
            for (int i = 1; i < 9; i++) { float t = ZpT - 0.014f * i; if (t < from) break; Vector3 e = ZpArena(at(t)); EfPuff(new V2(e.x, e.y), e.z, 3f * (1f - i / 9f), ZpGold.WithAlpha(0.35f * (1f - i / 9f))); }
            EfEnd();
        }
        /// The round off the coin, from one to the next, its line left hanging.
        public void ZpRicochet(List<Vector3> path, List<float> when, bool glow)
        {
            for (int i = 0; i + 1 < path.Count; i++)
            {
                float u = Mathf.Clamp01((ZpT - when[i]) / (when[i + 1] - when[i])), old = Mathf.Clamp01((ZpReal - ZpNow.Real(when[i + 1])) / 0.38f); if (u <= 0f || old >= 1f) continue;
                Vector3 a = ZpArena(path[i]), b = Vector3.Lerp(a, ZpArena(path[i + 1]), u); float al = 1f - old, w = 1f - 0.7f * old; V2 mid = new V2((a.x + b.x) * 0.5f, (a.y + b.y) * 0.5f); if ((b - a).magnitude < 1f) continue; EfBegin(mid, a.z);
                if (glow) for (int k = 0; k <= 8; k++) { Vector3 q = Vector3.Lerp(a, b, k / 8f); EfPuff(new V2(q.x, q.y), q.z, 13f, ZpGold.WithAlpha(0.22f * al)); }
                else { EfBar(a, b, 8f * w, 8f * w, ZpGold.WithAlpha(0.35f * al), ZpGold.WithAlpha(0.35f * al)); EfBar(a, b, 4f * w, 4f * w, ZpGold.WithAlpha(al), ZpGold.WithAlpha(al)); EfBar(a, b, 1.9f * w, 1.9f * w, Rgba.White.WithAlpha(al), Rgba.White.WithAlpha(al)); }
                EfEnd();
            }
        }

        /// Shears: the two beams, the light they leave behind them and the burn on the floor.
        public void ZpShears(float on, float go, float shut, float off, float far, bool glow)
        {
            float al = Mathf.Clamp01((ZpT - on) / 0.05f) * Mathf.Clamp01((off - ZpT) / 0.2f), reach = far * KnUp((ZpT - on) / 0.09f), w = 2.3f * al * (0.92f + 0.08f * Mathf.Sin(ZpReal * 60f)); Rgba c = Game.TpLaserColor;
            for (int gun = 0; gun < 2; gun++)
            {
                if (!glow)
                {
                    const int n = 26; float dt = 0.13f / n; EfBegin(ZpXY(ZpNow.Base(ZpT)), 24f);
                    for (int i = 0; i < n; i++)
                    {
                        float t0 = ZpNow.Script(ZpReal - i * dt), t1 = ZpNow.Script(ZpReal - (i + 1) * dt); if (t1 < go || t0 - t1 < 0.0001f) continue;
                        Vector3 a0 = ZpMuzzleAt(ZpNow, gun, t0), a1 = ZpMuzzleAt(ZpNow, gun, t1), b0 = a0 + ZpFlat(ZpWayAt(ZpNow, gun, t0)) * reach, b1 = a1 + ZpFlat(ZpWayAt(ZpNow, gun, t1)) * reach; float x = al * (1f - (float)i / n), y = al * (1f - (i + 1f) / n);
                        TmStrip(ZpArena(a0), ZpArena(a1), ZpArena(b1), ZpArena(b0), c.WithAlpha(0.16f * x), c.WithAlpha(0.16f * y), c.WithAlpha(0.5f * y), c.WithAlpha(0.5f * x));
                    }
                    EfEnd();
                }
                Vector3 o = ZpMuzzleAt(ZpNow, gun, ZpT), e = o + ZpFlat(ZpWayAt(ZpNow, gun, ZpT)) * reach; if (w > 0.05f) ZpRay(o, e, w, Mathf.Clamp01(al * 1.5f), glow);
                Vector3 tip = ZpArena(new Vector3(e.x, e.y, 3f)); EfBegin(new V2(tip.x, tip.y), 4f); if (glow) EfPuff(new V2(tip.x, tip.y), 5f, 22f * al, c.WithAlpha(0.5f)); EfEnd();
            }
        }
        static Vector3 ZpFlat(Vector3 w) { w.z = 0f; return w.normalized; }

        /// Smoke curling off both muzzles.
        public void ZpSmoke(float from, bool glow)
        {
            float a = ZpT - from; if (a < 0f || glow) return;
            for (int gun = 0; gun < 2; gun++) for (int i = 0; i < 9; i++) { float b = i * 0.05f, v = (a - b) / 0.6f; if (v <= 0f || v >= 1f) continue; Vector3 q = ZpArena(ZpMuzzleAt(ZpNow, gun, from + b)); q += new Vector3(3f * Mathf.Sin(v * 6f + i), 0f, 26f * v); EfBegin(new V2(q.x, q.y), q.z); EfPuff(new V2(q.x, q.y), q.z, 2f + 5f * v, new Rgba(0.85f, 0.83f, 0.82f, 0.32f * (1f - v))); EfEnd(); }
        }
    }
}
