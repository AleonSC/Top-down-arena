using System; using System.Collections.Generic; using System.Globalization; using System.IO; using System.Linq; using System.Reflection; using Arena; using UnityEngine;
// LANCECLIP=<id>[+<id>...][,<every>[,<from>,<to>]] (GPU=1 VIEW=3d; lancemock.sh runs it, 1 player): the Lance's stance rework acted out by the real figure, lance, shield and enemies in
// the real arena: moves of LanceMocks below, one or several run together as one take (`loop`: both stances and both switches). `today`: the chain and Hook & Haul in the game, played by the
// game. A mockup: nothing else is played by the game's rules; Docs/LanceRework.md says what each is. It borrows the Lightbringer mockup's stage (ShotLightMock.cs: hits, slams, shots).
// lancemock.sh compiles copies of a few of the game's files that ask this one first, so the game has nothing of it.
static partial class Shot {
  static bool LanceClip(string name, Action frame) {
    var env = Environment.GetEnvironmentVariable("LANCECLIP"); if (env == null) return false;
    var inv = CultureInfo.InvariantCulture; var q = env.Split(','); int every = q.Length > 1 ? int.Parse(q[1]) : 1;
    const BindingFlags inst = BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance;
    var g = host.Game; g.Bot = false; g.Enemies.Clear(); g.Bullets.Clear(); g.Zones.Clear(); g.Orbs.Clear(); g.Coins.Clear(); g.Loots.Clear(); g.Patches.Clear(); g.Props.Clear(); g.Minions.Clear(); g.Effects.Clear();
    g.RoomsUp = false; g.Layout = LayoutId.Open; g.LayoutAge = 5f; typeof(Game).GetField("rng", inst).SetValue(g, new System.Random(4));
    bool today = q[0] == "today"; var ids = q[0] == "loop" ? LanceMocks.Loop : q[0].Split('+'); var s = today ? null : LanceMocks.Play(ids); var m = s == null ? null : s.M;
    V2 home = new V2(ids.Length > 1 ? 330f : 620f, 520f);
    me.Kit = Kit.Knight; me.Role = Role.Tank; me.Stats = new Stats(); me.Def = Defs.Get(Role.Tank); me.Weapon = Defs.WeaponOf(WeaponId.Lance); me.MaxHp = me.Hp = 500f; me.Pos = me.Disp = home; me.Aim = 0f; me.Combo = 0;
    foreach (var sl in me.Slots) sl.Id = AbilityId.None;
    var foes = new List<Enemy>(); Func<EnemyType, V2, Enemy> put = (type, at) => { var e = (Enemy)typeof(Game).GetMethod("SpawnEnemyAt", inst).Invoke(g, new object[] { type, at, 0f, 0, false }); e.SpawnT = 0f; e.Spawning = false; e.Pos = e.Disp = at; e.Speed = 0f; e.Hp = e.MaxHp = 1e6f; return e; };
    if (today) foreach (var at in new[] { new V2(96f, -10f), new V2(128f, 20f), new V2(150f, -26f), new V2(190f, 8f), new V2(236f, -14f) }) foes.Add(put(EnemyType.Grunt, home + at));
    else foreach (var f in m.Foes) foes.Add(put(f.Type, home + LightMocks.XY(f.At(0f))));
    V2 away = new V2(1560f, 60f); var far = put(EnemyType.Brute, away);  // (the fight goes on)
    float zoom = float.Parse(Environment.GetEnvironmentVariable("LKZOOM") ?? "2.7", inv); V2 look = new V2(94f, -28f);
    int len = q.Length > 3 ? int.Parse(q[3]) : today ? 205 : Mathf.RoundToInt(m.RealLen * 60f), from = q.Length > 2 ? int.Parse(q[2]) : 0, n = 0;
    var steps = new List<string>(); var set = new Action<string, object>((k, v) => typeof(ArenaApp).GetField(k, f2).SetValue(app, v)); Input.mousePosition = new Vector3(1275f, 5f, 0f); set("aimLine", false);
    var rattle = typeof(ArenaApp).GetMethod("Rattle", f2); float was = -1f; bool label = Environment.GetEnvironmentVariable("LKLABEL") == "1", named = Environment.GetEnvironmentVariable("LKNAMES") == "1";
    ArenaApp.LkHome = home; ArenaApp.LkNow = m; ArenaApp.LnmNow = s;
    for (int i = -30; i < len; i++) {
      float real = Mathf.Max(0f, i / 60f), t = today ? real : m.Script(real); ArenaApp.LkT = t; ArenaApp.LkReal = real;
      g.State = MatchState.Fighting; me.Hp = me.MaxHp; me.InvulnT = 9f; g.Orbs.Clear(); g.Coins.Clear(); g.Loots.Clear(); g.Bullets.Clear(); if (!today) { me.FireCd = 1f; g.Effects.Clear(); g.Zones.Clear(); }
      foreach (var id in g.Enemies.Keys.ToList()) if (!foes.Contains(g.Enemies[id]) && g.Enemies[id] != far) g.Enemies.Remove(id);
      bool fire = today && (i >= 12 && i < 92 || i >= 150); HostInput = () => new PlayerInput { AimAt = me.Pos + new V2(240f, 0f), Fire = fire };
      if (today && i == 122) typeof(Game).GetMethod("HostLanceHook", inst).Invoke(g, new object[] { me, me.Pos + new V2(240f, 0f) });
      if (!today) {
        me.Pos = me.Disp = home + LightMocks.XY(m.Base(t)); foreach (var e in foes) e.Pos = e.Disp = away;  // (out of its way while the game plays its frame)
        if (i > 0) { foreach (var v in m.Hits) if (m.Real(v.T) > was && m.Real(v.T) <= real && v.Shake > 0f) rattle.Invoke(app, new object[] { v.Shake, 0.22f }); foreach (var v in m.Slams) if (m.Real(v.T) > was && m.Real(v.T) <= real && v.Shake > 0f) rattle.Invoke(app, new object[] { v.Shake, 0.22f }); was = real; }
      } else foreach (var e in foes) { e.FireT = 99f; e.Hp = e.MaxHp; }
      Step(host); me.InvulnT = 0f; me.Flash = 0f; me.Aim = 0f; far.Pos = far.Disp = away; far.FireT = 99f;
      if (today) { foreach (var e in foes) e.Disp = e.Pos; me.Disp = me.Pos; }
      else {
        me.Pos = me.Disp = home + LightMocks.XY(m.Base(t)); g.Bullets.Clear();
        for (int k = 0; k < foes.Count; k++) {
          var e = foes[k]; var f = m.Foes[k]; var at = f.At(t); bool on = s.Shown(f, t); e.Pos = e.Disp = on ? home + LightMocks.XY(at) : away; e.Hp = e.MaxHp; e.FireT = 99f; e.FrozenT = e.FrostChillT = e.IceT = e.SlowT = 0f; e.StunT = f.Stunned(t) ? 0.2f : 0f; e.Flash = 0f;
          ArenaApp.LkLifts[e.Id] = at.z; e.AirFrom = 0f; e.AirMax = 0.6f; e.AirT = at.z > 3f ? 0.3f : 0f;
          foreach (float b in f.Struck) if (t >= b && real - m.Real(b) < 0.09f) e.Flash = 0.1f;
        }
        g.Effects.Clear(); g.Zones.Clear();
      }
      Time.time += 1f / 60f; Time.unscaledTime += 1f / 60f; Time.deltaTime = Time.unscaledDeltaTime = 1f / 60f; Time.frameCount++;
      var lean = (V2)typeof(ArenaApp).GetField("tdLean", f2).GetValue(app); V2 eye = today ? home + new V2(20f, 0f) : home + new V2(s.Eye(real), 0f);
      set("camZoom", zoom); set("camFocus", eye + look - new V2(lean.X, -lean.Y)); set("trauma", 0f);
      if (i >= from && (i - from) % every == 0) { GpuRecord(name + "-" + n++.ToString("0000"), true, frame); steps.Add(label ? t.ToString("0.00") : named && s != null ? s.Label(t) : ""); }
      else { Graphics.Card = (a, x, y, z) => { }; frame(); Graphics.Card = null; }
      GL.Tris.Clear(); GUI.Log.Clear();
    }
    File.WriteAllLines(name + ".steps", steps); Console.Error.WriteLine("{0} frames", n); Environment.Exit(0); return true;
  }
}

namespace Arena
{
    /// A take: moves run one after another, each from where the last left the knight. A move's own times and places are from its start; `Shield` and `Rush` are the two guards it
    /// leaves from and comes back to, so only its middle is written. Bearings of the lance (b) and the shield are the arena's, whatever the body turns to.
    public sealed class LanceTake
    {
        public readonly LightMock M = new LightMock(); public float T0, X0, Len; public int To;
        const string Names = "hbgyprucnwsRLeE"; static readonly int[] Wide = { 3, 2, 1, 1, 1, 1, 1, 1, 1, 1, 1, 3, 3, 1, 1 };
        readonly Dictionary<char, List<float[]>> keys = new Dictionary<char, List<float[]>>(); readonly List<float[]> sh = new List<float[]>(), sl = new List<float[]>(); readonly List<Action> late = new List<Action>();
        readonly List<Vector4> goes = new List<Vector4>(); readonly List<KeyValuePair<float, int>> stances = new List<KeyValuePair<float, int>>(); readonly List<KeyValuePair<float, string>> names = new List<KeyValuePair<float, string>>();
        readonly Dictionary<LightMock.Foe, Vector2> shown = new Dictionary<LightMock.Foe, Vector2>(); readonly List<Action<ArenaApp, bool>> fx = new List<Action<ArenaApp, bool>>(); readonly List<Action<ArenaApp>> floor = new List<Action<ArenaApp>>();
        readonly List<Vector4> bare = new List<Vector4>(); readonly List<KeyValuePair<Vector3, Vector3>> plants = new List<KeyValuePair<Vector3, Vector3>>(); public bool Chained;
        static readonly Dictionary<char, float[]>[] Guard =
        {
            // Shield: planted behind the shield, the lance level over its rim
            Parse("h 0 1 12 31|b 0 0 0|g 0 0|y 0 0|p 0 0|r 0 0|u 0 0|c 0 5|n 0 10|w 0 16|s 0 0|R 0 -10 8|L 0 9 -7|e 0 0|E 0 0").ToDictionary(k => k.Key, k => k.Value[0].Skip(1).ToArray()),
            // Rush: the shield on its back, both hands on the lance, low and leaning into it
            Parse("h 0 0 12 21|b 0 0 2|g 0 1|y 0 0|p 0 0|r 0 0|u 0 0|c 0 8|n 0 22|w 0 26|s 0 0|R 0 -12 8|L 0 12 -7|e 0 0|E 0 0").ToDictionary(k => k.Key, k => k.Value[0].Skip(1).ToArray()),
        };
        static readonly float[][] ShGuard = { new[] { 17f, -7f, 2f, -4f, 1.2f, 0f }, new[] { 17f, -7f, 2f, -4f, 1.15f, 1f } };  // x ahead, right, up over the hands, its face (deg), size, and how far it is on its back

        static Dictionary<char, List<float[]>> Parse(string s)
        {
            var o = new Dictionary<char, List<float[]>>();
            foreach (var part in s.Split('|')) { var p = part.Trim(); int w = Wide[Names.IndexOf(p[0])]; o[p[0]] = p.Substring(1).Split(',').Select(k => { var n = k.Trim().Split(' ').Select(x => float.Parse(x, CultureInfo.InvariantCulture)).ToArray(); var r = new float[w + 1]; Array.Copy(n, r, Mathf.Min(n.Length, w + 1)); return r; }).ToList(); }
            return o;
        }

        // --- What a move says ------------------------------------------------------------------------------------------------------

        /// Starts a move `len` s long, from stance `a` to stance `b` (0 Shield, 1 Rush), which it takes at `turn`.
        public void Begin(string name, float len, int a, int b, string body, string shield = null, float turn = 0f)
        {
            T0 += Len; X0 = GoAt(99f); Len = len; To = b; names.Add(new KeyValuePair<float, string>(T0, name)); if (stances.Count == 0) stances.Add(new KeyValuePair<float, int>(-1f, a)); stances.Add(new KeyValuePair<float, int>(T0 + turn, b));
            var said = Parse(body);
            for (int i = 0; i < Names.Length; i++)
            {
                char c = Names[i]; List<float[]> all, mine; if (!keys.TryGetValue(c, out all)) keys[c] = all = new List<float[]>(); if (!said.TryGetValue(c, out mine)) mine = new List<float[]>();
                bool turns = c == 'y' || c == 'p' || c == 'r' || c == 'b' || c == 'E'; float off = turns && all.Count > 0 ? 360f * Mathf.Round((all[all.Count - 1][1] - Guard[a][c][0]) / 360f) : 0f;
                Action<float, float[], float> key = (t, v, o) => { var r = new[] { t }.Concat(v).ToArray(); r[1] += o; if (all.Count > 0 && all[all.Count - 1][0] > t - 0.001f) return; all.Add(r); };
                if (mine.Count == 0 || mine[0][0] > 0.001f) key(T0, Guard[a][c], off);
                foreach (var k in mine) key(T0 + k[0], k.Skip(1).ToArray(), off);
                if (mine.Count == 0 || mine[mine.Count - 1][0] < len - 0.001f) key(T0 + len, Guard[b][c], turns ? 360f * Mathf.Round((all[all.Count - 1][1] - Guard[b][c][0]) / 360f) : 0f);
            }
            Action<float[]> shk = k => { if (sh.Count == 0 || sh[sh.Count - 1][0] < k[0] - 0.001f) sh.Add(k); };
            var ss = shield == null ? new List<float[]>() : shield.Split(',').Select(k => k.Trim().Split(' ').Select(x => float.Parse(x, CultureInfo.InvariantCulture)).ToArray()).ToList();
            if (ss.Count == 0 || ss[0][0] > 0.001f) shk(new[] { T0 }.Concat(ShGuard[a]).ToArray());
            foreach (var k in ss) { var r = new float[7]; Array.Copy(k, r, k.Length); if (k.Length < 7) r[6] = ShGuard[a][5]; r[0] += T0; shk(r); }
            shk(new[] { T0 + len }.Concat(ShGuard[b]).ToArray());
        }

        /// It moves `px` ahead between `a` and `b` (`ease` 0: as fast all the way).
        public void Go(float a, float b, float px) => goes.Add(new Vector4(T0 + a, T0 + b, px, 0f));
        float GoAt(float t) { float x = 0f; foreach (var g in goes) x += g.z * Ease(t, g.x, g.y); return x; }
        static float Ease(float t, float a, float b) { float u = Mathf.Clamp01((t - a) / (b - a)); return u * u * (3f - 2f * u); }
        public float At(float t) => T0 + t;
        public Vector3 P(float x, float y, float z = 0f) => new Vector3(X0 + x, y, z);

        /// The lance slid out through the hands: "time px, ...".
        public void Slide(string k) { foreach (var x in k.Split(',')) { var n = x.Trim().Split(' '); sl.Add(new[] { T0 + float.Parse(n[0], CultureInfo.InvariantCulture), float.Parse(n[1], CultureInfo.InvariantCulture) }); } }
        /// Out of its hands from `a` to `b`.
        public void Bare(float a, float b) => bare.Add(new Vector4(T0 + a, T0 + b, 0f, 0f));
        /// Its point stuck in the floor at `px` from `a` to `b`, whatever the hands do.
        public void Plant(float a, float b, Vector3 px) => plants.Add(new KeyValuePair<Vector3, Vector3>(new Vector3(T0 + a, T0 + b, 0f), px));
        public void Late(Action a) => late.Add(a);
        public void Fx(Action<ArenaApp, bool> a) => fx.Add(a);
        public void Floor(Action<ArenaApp> a) => floor.Add(a);

        /// An enemy at `x`, `y`; in a longer take it runs in before the move and is gone after it. `path`: its own way, "time x y z, ...".
        public LightMock.Foe Foe(float x, float y, EnemyType type = EnemyType.Grunt, string path = null)
        {
            var ks = path == null ? new List<Vector4>() : path.Split(',').Select(k => k.Trim().Split(' ').Select(v => float.Parse(v, CultureInfo.InvariantCulture)).ToArray()).Select(v => new Vector4(T0 + v[0], X0 + v[1], v[2], v.Length > 3 ? v[3] : 0f)).ToList();
            if (ks.Count == 0) ks.Add(new Vector4(T0, X0 + x, y, 0f));
            float into = Chained && T0 > 0.1f ? 0.5f : 0f; if (into > 0f) { var k = ks[0]; ks.Insert(0, new Vector4(T0 - into, k.y + 120f, k.z * 1.3f, 0f)); ks[1] = new Vector4(T0 - 0.02f, k.y, k.z, k.w); }
            var f = new LightMock.Foe { Type = type }; ways[f] = ks; M.Foes.Add(f); shown[f] = new Vector2(into > 0f ? T0 - into : -9f, Chained ? T0 + Len + 0.25f : 99f); Lay(f); return f;
        }
        readonly Dictionary<LightMock.Foe, List<Vector4>> ways = new Dictionary<LightMock.Foe, List<Vector4>>();
        void Lay(LightMock.Foe f) { var v = CultureInfo.InvariantCulture; f.Way = new ArenaApp.KtClip("h " + string.Join(",", ways[f].OrderBy(k => k.x).Select(k => string.Format(v, "{0} {1} {2} {3}", k.x, k.y, k.z, k.w)).ToArray())); }
        /// Stuck on the lance's point (`back` px behind it) from `a` to `b`, then along `path` ("time x y z").
        public void Carry(LightMock.Foe f, float a, float b, float back, string path)
        {
            float t0 = T0, x0 = X0; late.Add(() =>
            {
                var w = ways[f]; for (float t = t0 + a; t <= t0 + b + 0.001f; t += 1f / 60f) { var p = Tip(t, -back); w.Add(new Vector4(t, p.x, p.y, Mathf.Max(0f, p.z - 22f))); }
                foreach (var k in path.Split(',')) { var n = k.Trim().Split(' ').Select(v => float.Parse(v, CultureInfo.InvariantCulture)).ToArray(); w.Add(new Vector4(t0 + n[0], x0 + n[1], n[2], n[3])); }
                Lay(f);
            });
        }
        public void Hit(float t, LightMock.Foe f, Vector3 go, float up, float size = 1f, float stop = 0.03f, float shake = 2.5f, float dur = 0.35f, float stun = 0.3f, float dir = 0f)
        {
            float at = T0 + t; late.Add(() => { var p = f.At(at); M.Knock(f, at, go, up, dur, stun); M.Hits.Add(new LightMock.Hit { T = at, At = new Vector3(p.x - 7f, p.y, 28f + p.z), Size = size, Dir = dir, Stop = stop, Shake = shake }); });
        }
        public void Slam(float t, Vector3 at, float r, float shake, float stop) => M.Slams.Add(new LightMock.Slam { T = T0 + t, At = at, R = r, Shake = shake, Stop = stop });
        /// Impact: a shoved enemy meets another (the orange burst).
        public void Impact(float t, Vector3 at) { float a = T0 + t; M.Hits.Add(new LightMock.Hit { T = a, At = at + new Vector3(0f, 0f, 24f), Size = 0.9f, Stop = 0.035f, Shake = 4f }); Fx((app, glow) => { app.VmRing(at + new Vector3(0f, 0f, 24f), a, 34f, Orange, glow); app.VmRing(at + new Vector3(0f, 0f, 24f), a + 0.03f, 20f, Orange, glow); }); }
        public static readonly Rgba Orange = new Rgba(1f, 0.55f, 0.18f), Blue = new Rgba(0.45f, 0.75f, 1f), Amber = new Rgba(1f, 0.62f, 0.24f);
        public static Rgba ColOf(int stance) => stance == 1 ? Amber : Blue;

        // --- The take ----------------------------------------------------------------------------------------------------------------

        public int StanceAt(float t) { int s = 0; foreach (var k in stances) if (t >= k.Key) s = k.Value; return s; }
        /// What the clip says: the stance and the move, or the tap that switches.
        public string Label(float t) { string n = NameAt(t); return (n == "Pole Vault" || n == "Follow the Lance" || n == "Hook & Haul" || n == "Shield Drop" ? "TAP ALT: " : StanceAt(t) == 1 ? "RUSH STANCE: " : "SHIELD STANCE: ") + n; }
        public string NameAt(float t) { string s = ""; foreach (var k in names) if (t >= k.Key - 0.001f) s = k.Value; return s; }
        public bool Shown(LightMock.Foe f, float t) => t >= shown[f].x && t < shown[f].y;
        public bool IsBare(float t) => bare.Any(b => t >= b.x && t < b.y);
        public bool IsPlanted(float t) => plants.Any(b => t >= b.Key.x - 0.02f && t < b.Key.y + 0.1f);
        public float SlideAt(float t) => Lerped(sl, t, 1);
        static float Lerped(List<float[]> ks, float t, int i)
        {
            if (ks.Count == 0) return 0f; if (t <= ks[0][0]) return ks[0][i]; for (int k = 1; k < ks.Count; k++) if (t < ks[k][0]) return Mathf.Lerp(ks[k - 1][i], ks[k][i], Ease(t, ks[k - 1][0], ks[k][0])); return ks[ks.Count - 1][i];
        }
        ArenaApp.KtClip clip; public float V(int k, float t) => clip.At(k, t, 0f);
        float[] Pose(float t) { var v = new float[27]; for (int i = 0; i < 27; i++) v[i] = clip.At(i, t, 0f); return v; }
        const float U = 1.04f;  // (a Tank's figure)
        /// The right hand, in the arena from where the take began.
        public Vector3 Hand(float t) { var v = Pose(t); var p = ArenaApp.LnmAt(v, new Vector3(v[0], v[1], v[2])); return new Vector3(GoAt(t) + p.x * U, p.y * U, p.z * U); }
        public Vector3 Way(float t) => ArenaApp.LnmWay(Pose(t));
        public Vector3 Tip(float t, float more = 0f) => Hand(t) + Way(t) * (LanceMotion.Len + SlideAt(t) + more);

        /// The shield: ahead and right of the knight and up, as the body's yaw has been taken off (KnightMoves.cs, KmLeft), its face (rad) and rise, its size.
        public void Shield(float t, out Vector3 at, out float face, out float rise, out float size)
        {
            float x = Lerped(sh, t, 1), y = Lerped(sh, t, 2), z = Lerped(sh, t, 3), f = Lerped(sh, t, 4), k = Lerped(sh, t, 6), turn = V(9, t) + 0.8f * V(15, t) * (1f - 0.3f * k), lean = V(14, t); size = Lerped(sh, t, 5);
            float a = turn * Mathf.Deg2Rad, bx = -11f + 17f * Mathf.Sin(lean * Mathf.Deg2Rad); Vector3 back = new Vector3(bx * Mathf.Cos(a), bx * Mathf.Sin(a), 14f - V(13, t) * 0.8f); float arc = Mathf.Sin(MathX.Pi * k);
            at = Vector3.Lerp(new Vector3(x, y, z), back, k) + new Vector3(Mathf.Cos(a) * 2f, -16f * arc, 12f * arc);
            face = Mathf.Lerp(f, turn - 180f, k) * Mathf.Deg2Rad; rise = Mathf.Tan(lean * Mathf.Deg2Rad) * k;
        }

        List<float> eye;
        /// Where the camera looks: after the knight, and still on them as the take begins and ends.
        public float Eye(float real)
        {
            if (eye == null) { int n = Mathf.RoundToInt(M.RealLen * 60f) + 1; eye = new List<float>(); var x = Enumerable.Range(0, n + 1).Select(i => GoAt(M.Script(i / 60f))).ToArray(); for (int i = 0; i <= n; i++) { int w = Mathf.Min(14, Mathf.Min(i, n - i)); float sum = 0f, by = 0f; for (int k = -w; k <= w; k++) { float g = 1f + Mathf.Cos(MathX.Pi * k / (w + 1f)); sum += g * x[i + k]; by += g; } eye.Add(sum / by); } }
            return eye[Mathf.Clamp(Mathf.RoundToInt(real * 60f), 0, eye.Count - 1)];
        }

        string Body()
        {
            var v = CultureInfo.InvariantCulture; return string.Join("|", keys.Select(c => c.Key + " " + string.Join(",", c.Value.Select(k => string.Join(" ", k.Select(x => x.ToString("0.####", v)).ToArray())).ToArray())).ToArray());
        }

        public LanceTake Done()
        {
            M.Len = T0 + Len; M.Base = t => new Vector3(GoAt(t), 0f, 0f);
            // the lance's bearing, said as the arena's, in the turning body's frame; and the point that stays in the floor
            clip = new ArenaApp.KtClip(Body()); var b = new List<float[]>();
            for (int i = 0; i <= Mathf.CeilToInt(M.Len * 120f); i++)
            {
                float t = Mathf.Min(M.Len, i / 120f), round = clip.At(3, t, 0f) - clip.At(9, t, 0f), up = clip.At(4, t, 0f);
                foreach (var p in plants) if (t >= p.Key.x && t <= p.Key.y)
                {
                    var h = Hand(t); var d = p.Value - h; var w = ArenaApp.LnmBack(Pose(t), d.normalized); round = Mathf.Atan2(w.y, w.x) * Mathf.Rad2Deg; up = Mathf.Asin(w.z) * Mathf.Rad2Deg; sl.Add(new[] { t, d.magnitude - LanceMotion.Len });
                    if (b.Count > 0) round += 360f * Mathf.Round((b[b.Count - 1][1] - round) / 360f);
                }
                b.Add(new[] { t, round, up });
            }
            foreach (var p in plants) { sl.Add(new[] { p.Key.x - 0.05f, 0f }); sl.Add(new[] { p.Key.y + 0.14f, 0f }); }
            sl.Sort((x, y) => x[0].CompareTo(y[0])); keys['b'] = b; M.Body = Body(); clip = new ArenaApp.KtClip(M.Body);
            foreach (var a in late) a();
            M.Hits.Sort((x, y) => x.T.CompareTo(y.T)); M.Slams.Sort((x, y) => x.T.CompareTo(y.T)); M.Done();
            M.Fx = (app, glow) => { ArenaApp.LnmPalette(StanceAt(ArenaApp.LkT)); foreach (var f in fx) f(app, glow); if (Chained) foreach (var f in shown) if (f.Value.y < 90f) app.LnmGone(f.Key.At(f.Value.y), f.Value.y, glow); };
            M.Floor = app => { ArenaApp.LnmPalette(StanceAt(ArenaApp.LkT)); foreach (var f in floor) f(app); app.LnmRing(M.Base(ArenaApp.LkT), ColOf(StanceAt(ArenaApp.LkT))); };
            M.Glow = t => 0.5f; return this;
        }
    }

    public static class LanceMocks
    {
        public static readonly string[] Loop = { "jab", "bash", "sweep", "breach", "vault", "run", "hoist", "ride", "timber", "hook", "breach" };
        static Vector3 V(float x, float y, float z = 0f) => new Vector3(x, y, z);

        public static LanceTake Play(string[] ids) { var s = new LanceTake { Chained = ids.Length > 1 }; foreach (var id in ids) Make(s, id); return s.Done(); }

        static void Make(LanceTake s, string id)
        {
            switch (id)
            {
                // ======== Shield: planted behind the shield ========

                // ---- Rim Jab: a quick thrust over the shield's rim ----
                case "jab":
                    {
                        s.Begin("Rim Jab", 0.36f, 0, 0, "h .08 -8 12 33,.14 17 8 32,.2 16 8 32|b .08 0 4,.14 0 -5,.2 0 -5|w .08 32,.14 -24,.2 -22|c .08 4,.14 9,.2 8|n .08 2,.14 26,.2 23|R .14 -13 9,.24 -13 9|L .08 10 -7 4,.14 16 -7 0,.24 16 -7 0|e .09 0,.11 1,.19 1,.25 0",
                            ".08 15 -8 2 -10 1.2,.14 21 -9 2 -4 1.2,.22 21 -9 2 -4 1.2");
                        s.Go(0.07f, 0.16f, 8f); var a = s.Foe(112f, -4f); var b = s.Foe(150f, 8f); s.Foe(122f, 50f);
                        s.Hit(0.14f, a, V(26f, -4f), 4f, 1f, 0.03f, 3f); s.Hit(0.15f, b, V(22f, 6f), 3f, 0.9f, 0f, 0f);
                        Vector3 p = s.P(40f, 6f, 33f), q = s.P(184f, 2f, 28f); float t = s.At(0.13f); s.Fx((app, glow) => app.VmStab(p, q, t, glow)); return;
                    }

                // ---- Low Jab: under the rim, at their legs ----
                case "low":
                    {
                        s.Begin("Low Jab", 0.36f, 0, 0, "h .08 -8 13 20,.14 17 10 16,.2 16 10 16|b .08 0 0,.14 0 -3,.2 0 -3|w .08 36,.14 -26,.2 -24|c .08 12,.14 15,.2 14|n .08 20,.14 34,.2 32|R .14 -14 9,.24 -14 9|L .08 10 -8 4,.14 17 -8 0,.24 17 -8 0|e .09 0,.11 1,.19 1,.25 0",
                            ".08 15 -10 5 -14 1.2,.14 20 -11 7 -6 1.2,.22 20 -11 7 -6 1.2");
                        s.Go(0.07f, 0.16f, 8f); var a = s.Foe(112f, 6f); var b = s.Foe(150f, -6f); s.Foe(122f, -50f);
                        s.Hit(0.14f, a, V(18f, 6f), 12f, 1f, 0.03f, 3f, 0.4f, 0.5f); s.Hit(0.15f, b, V(16f, -6f), 10f, 0.9f, 0f, 0f, 0.4f, 0.5f);
                        Vector3 p = s.P(40f, 8f, 17f), q = s.P(184f, 6f, 12f); float t = s.At(0.13f); s.Fx((app, glow) => app.VmStab(p, q, t, glow)); return;
                    }

                // ---- Shield Bash: the shield punched into the nearest, who bowls into the next ----
                case "bash":
                    {
                        s.Begin("Shield Bash", 0.48f, 0, 0, "h .1 2 14 30,.17 -9 14 27,.3 -9 14 27|b .1 20 6,.17 34 12,.3 34 12|w .1 -22,.17 40,.3 37|c .1 10,.17 8,.3 8|n .1 2,.17 28,.3 24|R .1 -11 8,.17 -15 9,.3 -15 9|L .1 12 -8 5,.17 23 -8 0,.3 23 -8 0",
                            ".1 9 -11 0 -18 1.2,.17 37 -4 5 2 1.4,.27 35 -4 5 2 1.35");
                        s.Go(0.1f, 0.19f, 20f); var a = s.Foe(70f, -6f); var b = s.Foe(134f, -10f); var c = s.Foe(78f, 32f);
                        s.Hit(0.17f, a, V(52f, -2f), 8f, 1.35f, 0.06f, 7f, 0.26f, 0.6f); s.Hit(0.185f, c, V(34f, 18f), 5f, 0.8f, 0f, 0f, 0.3f);
                        s.Hit(0.275f, b, V(52f, -4f), 8f, 0.2f, 0f, 0f, 0.35f, 0.5f); s.Impact(0.275f, s.P(122f, -8f));
                        Vector3 p = s.P(58f, -4f, 30f); float t = s.At(0.17f); s.Fx((app, glow) => { app.VmRing(p, t, 42f, LanceTake.Blue, glow); app.LnmCone(p - V(16f, 0f, 24f), t, 96f, 0.62f, glow); }); return;
                    }

                // ---- Wide Sweep: the shaft flat across the front, batting them to the left ----
                case "sweep":
                    {
                        s.Begin("Wide Sweep", 0.56f, 0, 0, "h .12 -4 15 34,.19 10 14 30,.24 17 4 27,.3 14 -6 25,.37 11 -8 25|b .12 112 14,.19 50 2,.24 0 -5,.3 -74 -5,.37 -104 -2|y .12 38,.24 0,.3 -32,.37 -38|w .12 34,.24 0,.3 -28,.37 -32|c .12 2,.24 9,.37 9|n .12 -2,.24 20,.3 26,.37 22"
                                + "|s .12 8,.3 -10,.37 -8|R .12 -10 9,.24 10 9 4,.3 15 8 0,.4 15 8 0|L .24 -9 -9,.4 -9 -9|e .14 0,.17 1,.31 1,.38 0", ".12 15 -10 2 -30 1.15,.24 6 -16 2 -70 1.05,.37 2 -17 2 -90 1.05");
                        s.Go(0.16f, 0.3f, 12f); var f = new[] { s.Foe(96f, 58f), s.Foe(126f, 24f), s.Foe(138f, -8f), s.Foe(106f, -44f) }; float[] at = { 0.2f, 0.225f, 0.24f, 0.265f };
                        for (int k = 0; k < 4; k++) s.Hit(at[k], f[k], V(20f + 6f * k, -62f + 6f * k), 10f, 1.05f, k == 1 ? 0.05f : 0.012f, 4f, 0.38f, 0.3f, -1.4f); return;
                    }

                // ---- Breaching Thrust: coiled behind the shield, then all of it through them ----
                case "breach":
                    {
                        s.Begin("Breaching Thrust", 0.86f, 0, 0, "h .14 -8 14 25,.26 -13 14 20,.32 21 5 27,.5 20 5 27|b .26 0 1,.32 0 -1,.5 0 -1|y .14 34,.26 54,.29 32,.33 -18,.5 -16|w .26 34,.33 -30,.5 -27|c .26 16,.33 13,.5 12|n .14 20,.26 30,.33 46,.5 41|u .26 0,.3 6,.33 0"
                                + "|R .26 -14 9,.33 -21 6,.5 -21 6|L .26 10 -8,.3 16 -8 8,.33 25 -7 0,.5 25 -7 0|e .28 0,.3 1,.42 1,.5 0", ".14 18 -7 4 -4 1.25,.26 20 -4 4 0 1.35,.33 2 -19 3 -70 1.1,.5 2 -19 3 -70 1.1");
                        s.Go(0.26f, 0.34f, 34f); var f = new[] { s.Foe(104f, -14f), s.Foe(118f, 20f), s.Foe(150f, -2f), s.Foe(186f, 16f), s.Foe(192f, -22f) };
                        for (int k = 0; k < 5; k++) s.Hit(0.32f + 0.006f * k, f[k], V(118f - 10f * k, k % 2 == 0 ? -14f : 16f), 20f, 1.3f, k == 0 ? 0.12f : 0.004f, k == 0 ? 12f : 2f, 0.5f, 0.9f);
                        Vector3 p = s.P(60f, 4f, 30f), q = s.P(246f, 2f, 28f), w = s.P(40f, 0f, 2f); float t = s.At(0.32f); s.Fx((app, glow) => { app.LnmThrust(p, q, t, glow); app.VmWave(w, t, 62f, LanceTake.Blue, glow); app.LnmDust(w, t, 12, glow); }); return;
                    }

                // ---- Brace: the butt in the floor, the point up: whatever runs in, runs onto it ----
                case "brace":
                    {
                        s.Begin("Brace", 1.2f, 0, 0, "h .14 -5 13 13,.78 -6 13 13,.9 10 10 26|b .14 0 15,.56 0 15,.66 0 22,.9 0 4|c .14 17,.56 17,.62 19,.9 10|n .14 20,.58 14,.9 24|w .14 20,.9 -8|R .14 -17 8,.9 -14 8|L .14 13 -7|e .55 0,.58 1,.7 0", ".14 18 -7 -3 0 1.3,.56 18 -7 -3 0 1.3,.62 15 -7 -3 0 1.3,.9 18 -7 0 0 1.2");
                        var big = s.Foe(0f, 0f, EnemyType.Brute, "0 290 -2,.2 250 -2,.56 142 0"); var b = s.Foe(0f, 0f, EnemyType.Grunt, "0 300 34,.25 262 34,.62 150 26");
                        s.Hit(0.56f, big, V(64f, -4f), 10f, 1.7f, 0.12f, 11f, 0.45f, 1f); s.Hit(0.62f, b, V(56f, 16f), 12f, 1f, 0.02f, 3f, 0.4f, 0.6f);
                        Vector3 p = s.P(-26f, 12f, 2f), c = s.P(128f, 0f, 2f); float t = s.At(0.14f), t2 = s.At(0.56f); s.Fx((app, glow) => { app.VmWave(p, t, 30f, LanceTake.Blue, glow); app.LnmDust(p, t, 6, glow); app.VmWave(c, t2, 56f, LanceTake.Blue, glow); }); return;
                    }

                // ======== Rush: the shield on its back, both hands on the lance, every step covers ground ========

                // ---- Running Thrust: three strides and the point through the line ----
                case "run":
                    {
                        s.Begin("Running Thrust", 0.56f, 1, 1, "h .1 -8 13 23,.2 15 8 25,.34 14 8 25|b .1 0 3,.2 0 -1,.34 0 -1|w .1 38,.2 -12,.34 -10|c .1 9,.2 10|n .1 18,.2 38,.34 34|u .1 3,.14 5,.2 0|R .06 8 7 8,.12 14 7 0,.2 -12 8 0,.34 -12 8|L .06 -8 -7 0,.13 -10 -7 9,.2 22 -7 0,.34 22 -7|e .14 0,.16 1,.28 1,.36 0");
                        s.Go(0.03f, 0.25f, 66f); var f = new[] { s.Foe(132f, 4f), s.Foe(164f, -10f), s.Foe(200f, 10f) }; float[] at = { 0.15f, 0.175f, 0.205f };
                        for (int k = 0; k < 3; k++) s.Hit(at[k], f[k], V(60f - 6f * k, k % 2 == 0 ? 12f : -14f), 7f, 1.05f, k == 2 ? 0.05f : 0.018f, 3.5f);
                        Vector3 p = s.P(96f, 8f, 26f), q = s.P(236f, 4f, 25f); float t = s.At(0.19f), a0 = s.At(0.03f), a1 = s.At(0.25f); s.Fx((app, glow) => { app.VmStab(p, q, t, glow); app.LkStreak(s.M.Base, a0, a1, glow); }); return;
                    }

                // ---- Hoist: one caught on the point, heaved up and pitched into the rest ----
                case "hoist":
                    {
                        s.Begin("Hoist", 0.92f, 1, 1, "h .08 -6 13 20,.15 14 9 19,.32 6 8 30,.42 0 6 42,.48 8 5 42,.56 20 6 26,.7 18 7 24|b .08 0 0,.15 0 -4,.32 0 40,.42 0 66,.46 0 62,.56 0 -2,.7 0 -4|w .08 36,.15 -8,.42 10,.56 -14,.7 -10|c .15 15,.32 12,.42 2,.56 13,.7 12|n .08 24,.15 36,.32 8,.42 -18,.56 42,.7 36"
                                + "|u .42 0,.49 7,.56 0|R .15 -13 9,.42 -13 9,.49 2 8 7,.56 16 8 0,.7 16 8|L .15 15 -7,.56 -9 -8,.7 -9 -8|e .11 0,.13 1,.2 .4,.44 .5,.48 1,.58 1,.66 0");
                        s.Go(0.07f, 0.16f, 14f); s.Go(0.44f, 0.56f, 16f); var a = s.Foe(142f, 2f); var f = new[] { s.Foe(212f, -18f), s.Foe(228f, 18f), s.Foe(256f, -4f) };
                        s.Hit(0.15f, a, V(0f, 0f), 0f, 1.2f, 0.06f, 5f, 0.2f, 1.2f); s.Carry(a, 0.15f, 0.49f, 12f, ".54 168 0 66,.6 198 0 34,.655 222 0 0,1.3 236 0 0");
                        s.Slam(0.65f, s.P(222f, 0f), 62f, 10f, 0.09f); for (int k = 0; k < 3; k++) s.Hit(0.655f + 0.004f * k, f[k], V(k == 2 ? 50f : 26f, k == 0 ? -46f : k == 1 ? 46f : -4f), 20f, 1f, 0.004f, 1f, 0.45f, 0.5f);
                        s.Impact(0.652f, s.P(222f, 0f)); return;
                    }

                // ---- Ride Through: couched, head down, right through the crowd; they're thrown to both sides ----
                case "ride":
                    {
                        s.Begin("Ride Through", 0.82f, 1, 1, "h .12 -5 13 20,.2 6 11 21,.52 6 11 21,.62 12 9 23|b .12 0 3,.2 0 0,.52 0 0|w .12 36,.2 14,.52 14|c .12 15,.2 9,.52 9,.6 14|n .12 26,.2 44,.5 44,.6 14,.7 20|s .6 6|u .2 0,.24 5,.28 0,.32 5,.36 0,.4 5,.44 0|R .12 -15 8,.2 14 7 8,.28 -14 7 2,.36 14 7 8,.44 -14 7 2,.52 16 8 0,.66 16 8"
                                + "|L .12 12 -7,.2 -14 -7 2,.28 14 -7 8,.36 -14 -7 2,.44 14 -7 8,.52 -10 -8 0,.66 -10 -8|e .18 0,.22 1,.5 1,.58 0");
                        s.Go(0.13f, 0.54f, 186f); var xy = new[] { V(168f, -12f), V(190f, 14f), V(224f, -16f), V(252f, 10f), V(290f, -8f) }; var f = xy.Select(p => s.Foe(p.x, p.y)).ToArray();
                        for (int k = 0; k < 5; k++) s.Hit(0.215f + 0.052f * k, f[k], V(34f, xy[k].y < 0f ? -66f : 66f), 24f, 1.1f, 0.02f, 4f, 0.5f, 0.6f, xy[k].y < 0f ? -0.9f : 0.9f);
                        float a0 = s.At(0.14f), a1 = s.At(0.54f); s.Fx((app, glow) => { app.LkStreak(s.M.Base, a0, a1, glow); app.LnmBow(() => s.Tip(ArenaApp.LkT), a0 + 0.05f, a1, glow); });
                        Vector3 k0 = s.P(4f, 0f, 2f), k1 = s.P(190f, 0f, 2f); s.Fx((app, glow) => { app.LnmDust(k0, a0, 8, glow); app.LnmDust(k1, a1 - 0.04f, 10, glow); }); return;
                    }

                // ---- Timber: the whole lance stood on end, and felled along a line ----
                case "timber":
                    {
                        s.Begin("Timber", 1.12f, 1, 1, "h .1 8 12 20,.26 4 6 46,.38 -2 3 54,.44 -4 3 56,.53 22 5 15,.78 21 5 15|b .1 0 -6,.26 0 62,.38 0 100,.44 0 106,.53 0 -5,.78 0 -5|w .26 6,.53 0,.78 2|c .1 15,.26 4,.38 -3,.44 -2,.53 20,.78 18|n .1 32,.26 2,.38 -20,.44 -24,.53 54,.78 48|u .3 0,.42 20,.46 18,.53 0"
                                + "|R .26 -10 8,.42 -10 8 8,.53 17 9 0,.78 17 9|L .26 10 -7,.42 4 -7 12,.53 -14 -9 0,.78 -14 -9|e .43 0,.45 1,.56 1,.64 0");
                        s.Go(0.32f, 0.53f, 26f); var f = new[] { s.Foe(92f, -12f), s.Foe(120f, 16f), s.Foe(152f, -14f), s.Foe(184f, 12f), s.Foe(222f, -8f), s.Foe(254f, 14f) };
                        s.Slam(0.53f, s.P(112f, 0f), 54f, 15f, 0.13f); for (int k = 0; k < 6; k++) s.Hit(0.535f + 0.016f * k, f[k], V(14f, k % 2 == 0 ? -44f : 44f), 40f, 1.15f, 0.003f, 2f, 0.6f, 0.8f, k % 2 == 0 ? -1.2f : 1.2f);
                        Vector3 p = s.P(48f, 2f, 1f), q = s.P(292f, 2f, 1f); float t = s.At(0.53f); s.Floor(app => app.LnmCrack(p, q, t)); s.Fx((app, glow) => app.LnmRow(p, q, t, glow)); return;
                    }

                // ---- Pennant Whirl: all the way round at arm's length ----
                case "whirl":
                    {
                        s.Begin("Pennant Whirl", 0.84f, 1, 1, "h .1 2 14 26,.2 15 9 27,.5 15 9 27,.6 12 10 25|b .1 70 8,.2 0 2,.34 -140 -2,.48 -280 -2,.58 -350 2,.66 -360 2|y .1 44,.2 0,.34 -140,.48 -280,.58 -350,.66 -360|w .1 34,.2 4,.5 -4|c .1 9,.2 7,.5 9|n .1 10,.2 14,.5 14|u .14 0,.3 9,.46 0|r .2 0,.3 -8,.44 0"
                                + "|R .1 -12 9,.24 8 9 5,.46 11 9 0|L .1 10 -7,.3 2 -8 8,.46 -10 -8 0|e .13 0,.17 1,.54 1,.62 0");
                        s.Go(0.14f, 0.5f, 22f); var xy = new[] { V(118f, 6f), V(66f, -92f), V(-60f, -84f), V(-86f, 40f), V(52f, 96f), V(120f, -46f) }; float[] at = { 0.2f, 0.27f, 0.33f, 0.395f, 0.45f, 0.235f };
                        for (int k = 0; k < 6; k++) { var o = xy[k].normalized; var f = s.Foe(xy[k].x, xy[k].y); s.Hit(at[k], f, o * 54f + V(o.y, -o.x) * 24f, 14f, 1.05f, 0.016f, 3.5f, 0.42f, 0.4f, Mathf.Atan2(o.y, o.x) - 1f); } return;
                    }

                // ======== The switches ========

                // ---- Pole Vault (into Rush): the point planted, over their heads, both feet into whoever is behind them ----
                case "vault":
                    {
                        s.Begin("Pole Vault", 1.16f, 0, 1, "h .09 -2 12 34,.17 16 6 30,.3 16 2 44,.42 12 0 46,.5 8 4 34,.6 -4 10 26,.72 0 12 22|b .09 0 8,.17 0 -16,.46 0 -84,.52 0 -44,.58 0 -18,.66 0 -4,.78 0 4|g .17 0,.24 1|p .17 0,.3 -34,.42 -62,.54 -30,.64 0|c .09 11,.17 8,.3 0,.5 0,.64 18,.8 12|n .09 20,.17 18,.3 -8,.46 14,.64 30,.8 26"
                                + "|w .17 6,.42 0,.64 10|u .17 0,.3 46,.4 66,.5 60,.58 30,.66 0|R .17 -12 8 0,.3 -6 7 6,.42 12 6 14,.54 24 6 10,.64 10 8 0,.82 -4 8 3|L .17 14 -7 0,.24 4 -7 8,.42 12 -6 14,.54 24 -6 10,.64 12 -8 0|e .1 0,.12 1,.17 0,.56 0,.6 1,.72 1,.8 0",
                            ".17 15 -10 6 -20 1.2 0,.24 8 -14 8 -50 1.15 0,.46 17 -7 2 -4 1.15 1", 0.4f);
                        s.Go(0.08f, 0.2f, 14f); s.Go(0.2f, 0.66f, 200f); s.Plant(0.17f, 0.45f, s.P(126f, 4f, 0f));
                        foreach (var p in new[] { V(92f, -26f), V(108f, 26f), V(150f, -22f), V(158f, 24f) }) { var e = s.Foe(p.x, p.y); s.Hit(0.175f, e, V(0f, p.y < 0f ? -14f : 14f), 4f, 0.5f, 0f, 0f, 0.3f, 0.5f); }
                        var f = new[] { s.Foe(246f, -12f), s.Foe(252f, 18f), s.Foe(284f, 2f) };
                        s.Hit(0.6f, f[0], V(76f, -14f), 16f, 1.3f, 0.07f, 8f, 0.45f, 0.7f); s.Hit(0.605f, f[1], V(66f, 22f), 14f, 1.1f, 0f, 0f, 0.45f, 0.7f); s.Hit(0.68f, f[2], V(58f, 4f), 14f, 0.9f, 0.02f, 3f, 0.4f, 0.5f);
                        s.Slam(0.66f, s.P(216f, 0f), 64f, 9f, 0.05f); Vector3 foot = s.P(126f, 4f, 2f), up = s.P(216f, 0f, 30f); float t = s.At(0.17f), t2 = s.At(0.4f), a1 = s.At(0.66f);
                        s.Fx((app, glow) => { app.VmWave(foot, t, 40f, LanceTake.Blue, glow); app.LnmDust(foot, t, 7, glow); app.VmRing(up, a1, 40f, LanceTake.Amber, glow); app.LnmTurn(s, t2, glow); }); return;
                    }

                // ---- Follow the Lance (into Rush): hurled into the crowd, run down and ripped back out ----
                case "follow":
                    {
                        s.Begin("Follow the Lance", 1.34f, 0, 1, "h .1 -6 13 40,.2 -14 13 46,.27 20 6 42,.36 16 8 30,.5 4 12 24,.8 14 8 26,.9 16 8 30,1.02 4 12 30,1.14 0 12 24|b .1 0 6,.2 0 10,.27 0 -6,.36 0 -10,.84 0 -34,.94 0 -34,1.02 0 34,1.16 0 2|g .84 0,.92 1|w .2 44,.27 -32,.36 -24,.5 10,.84 0|c .2 6,.27 8,.5 8,.84 12,.94 14,1.02 5|n .2 -14,.27 36,.5 36,.84 24,.94 30,1.02 -6,1.16 22"
                                + "|u .48 0,.52 4,.56 0,.6 4,.64 0,.68 4,.72 0|R .2 -14 9,.27 -14 8,.4 14 7 8,.48 -12 7 2,.56 14 7 8,.64 -12 7 2,.72 14 7 8,.84 -12 8 0|L .18 12 -7 6,.27 20 -7 0,.4 -12 -7 2,.48 14 -7 8,.56 -12 -7 2,.64 14 -7 8,.72 -12 -7 2,.84 14 -7 0|e .97 0,.99 1,1.06 1,1.12 0",
                            ".2 20 -8 6 -4 1.2 0,.27 6 -17 3 -70 1.1 0,.38 8 -14 8 -50 1.15 0,.62 17 -7 2 -4 1.15 1", 0.45f);
                        s.Go(0.2f, 0.28f, 8f); s.Go(0.36f, 0.86f, 158f); s.Bare(0.27f, 0.86f); s.Plant(0.86f, 0.95f, s.P(288f, 2f, 0f));
                        var xy = new[] { V(128f, -6f), V(176f, 10f), V(262f, -26f), V(270f, 30f), V(312f, 0f) }; var f = xy.Select(p => s.Foe(p.x, p.y)).ToArray();
                        s.Hit(0.325f, f[0], V(20f, -46f), 14f, 1.1f, 0.02f, 3f, 0.45f, 0.8f, -1f); s.Hit(0.36f, f[1], V(20f, 46f), 14f, 1.1f, 0.02f, 3f, 0.45f, 0.8f, 1f);
                        s.Slam(0.43f, s.P(288f, 2f), 66f, 10f, 0.08f); for (int k = 2; k < 5; k++) { var o = (xy[k] - V(288f, 2f)).normalized; s.Hit(0.435f + 0.004f * k, f[k], o * 40f, 20f, 1f, 0.003f, 1f, 0.45f, 0.9f); }
                        Vector3 stuck = s.P(288f, 2f, 0f); float t0 = s.At(0.27f), t1 = s.At(0.43f), t2 = s.At(0.86f), t3 = s.At(0.96f);
                        s.Fx((app, glow) => { app.LnmFly(s, stuck, t0, t1, t2, glow); app.LkStreak(s.M.Base, t0 + 0.12f, t2, glow); app.LnmTurn(s, t0 + 0.18f, glow); app.LnmDust(stuck, t3, 9, glow); app.VmWave(stuck + V(0f, 0f, 2f), t3, 40f, LanceTake.Amber, glow); }); return;
                    }

                // ---- Hook & Haul (into Shield): one hooked at range and hauled onto the shield as it comes round ----
                case "hook":
                    {
                        s.Begin("Hook & Haul", 1.04f, 1, 0, "h .07 -5 13 24,.16 16 9 27,.24 16 9 27,.44 -9 14 31,.56 -11 14 28,.72 -10 14 28|b .07 0 4,.16 0 -1,.24 0 -1,.4 0 8,.5 24 16,.56 36 14,.72 34 13|g .18 1,.26 0|w .07 34,.16 -18,.24 -16,.42 36,.49 -10,.56 40,.72 36|c .16 9,.24 9,.42 15,.56 9,.72 8|n .16 30,.24 28,.42 -8,.56 28,.72 23"
                                + "|R .16 -13 9,.5 -13 9,.56 -15 9,.72 -15 9|L .1 12 -7 5,.16 19 -7 0,.42 13 -8 0,.5 14 -8 5,.56 24 -8 0,.72 24 -8 0|e .09 0,.11 1,.2 1,.26 .5,.42 0",
                            ".18 17 -7 2 -4 1.15 1,.44 12 -10 2 -14 1.25 0,.5 9 -11 1 -16 1.25 0,.56 37 -4 5 2 1.4 0,.68 35 -4 5 2 1.35 0", 0.3f);
                        s.Slide(".06 0,.17 112,.24 112,.46 0"); s.Go(0.5f, 0.58f, 14f); var a = s.Foe(266f, -2f); var b = s.Foe(146f, 44f); var c = s.Foe(170f, -46f); var d = s.Foe(190f, 6f);
                        s.Hit(0.17f, a, V(0f, 0f), 0f, 1.1f, 0.06f, 5f, 0.2f, 0.9f); s.Carry(a, 0.17f, 0.4f, 10f, ".46 92 0 8,.55 66 0 0,1.5 66 0 0"); s.Hit(0.29f, d, V(-26f, 30f), 8f, 0.8f, 0.01f, 2f, 0.35f, 0.5f);
                        s.Hit(0.56f, a, V(92f, -4f), 16f, 1.6f, 0.11f, 11f, 0.42f, 1f); Vector3 p = s.P(54f, -4f, 30f); float t = s.At(0.56f), t0 = s.At(0.17f), t1 = s.At(0.44f), t2 = s.At(0.3f);
                        s.Fx((app, glow) => { app.LnmHaul(s, a, t0, t1, glow); app.VmRing(p, t, 50f, LanceTake.Blue, glow); app.LnmCone(p - V(16f, 0f, 24f), t, 110f, 0.62f, glow); app.LnmTurn(s, t2, glow); }); return;
                    }

                // ---- Shield Drop (into Shield): a skid to a stop, and the shield off the back and into the floor ----
                case "drop":
                    {
                        s.Begin("Shield Drop", 1.0f, 1, 0, "h .1 2 13 24,.24 -4 14 30,.34 -6 14 34,.42 -2 14 26,.62 -2 14 27|b .1 0 4,.24 16 20,.34 24 30,.42 22 12,.62 20 10|g .1 1,.18 0|w .1 30,.3 30,.42 -4,.62 0|c .14 13,.3 3,.36 1,.42 19,.62 15|n .14 -4,.3 -14,.36 -16,.42 32,.62 24|u .28 0,.35 12,.42 0|R .12 -15 8,.3 -12 8,.42 -14 9,.62 -14 9|L .12 18 -7,.3 12 -7,.36 10 -7 9,.42 15 -8 0,.62 15 -8 0",
                            ".1 17 -7 2 -4 1.15 1,.32 14 -5 38 0 1.35 0,.36 16 -4 40 0 1.4 0,.42 26 -2 -6 0 1.5 0,.64 25 -3 -3 0 1.4 0", 0.3f);
                        s.Go(0.0f, 0.36f, 54f); var xy = new[] { V(106f, -16f), V(114f, 22f), V(70f, 62f), V(66f, -66f), V(152f, 0f) };
                        s.Slam(0.42f, s.P(80f, 0f), 96f, 13f, 0.11f); for (int k = 0; k < 5; k++) { var f = s.Foe(xy[k].x, xy[k].y); var o = (xy[k] - V(64f, 0f)).normalized; s.Hit(0.425f + 0.005f * k, f, o * 58f, 16f, 1f, 0.004f, 2f, 0.42f, 0.6f, Mathf.Atan2(o.y, o.x)); }
                        for (int k = 0; k < 3; k++) { Vector3 from = s.P(300f, -50f + 50f * k, 28f); s.M.Shots.Add(new LightMock.Shot_ { From = s.At(-0.1f + 0.06f * k), To = s.At(0.43f + 0.01f * k), A = from, B = s.P(128f, -14f + 14f * k, 28f) }); }
                        Vector3 p = s.P(80f, 0f, 2f); float t = s.At(0.42f), t2 = s.At(0.3f), a0 = s.At(0.02f); s.Fx((app, glow) => { app.VmWave(p, t, 124f, LanceTake.Blue, glow); app.LnmTurn(s, t2, glow); app.LnmDust(p - V(40f, 0f), a0 + 0.1f, 8, glow); }); return;
                    }
            }
            throw new Exception("no move " + id);
        }
    }

    public partial class ArenaApp
    {
        public static LanceTake LnmNow; static KmSet lnmSet; static LanceTake lnmOf; static readonly object lnmShield = new object(), lnmRush = new object();
        /// How far behind the right hand the left one holds the lance (KnightMoves.cs has 6; less than 0: ahead of it).
        static float LnmGrip => LnmNow == null ? 6f : -19f;
        /// The lance may point where it likes (a take knows its floor).
        static bool LnmFree => LnmNow != null;

        static KmSet LnmSets(Player p)
        {
            if (LnmNow == null || p == null || p.Weapon == null || p.Weapon.Id != WeaponId.Lance) return null;
            if (lnmOf != LnmNow)
            {
                lnmOf = LnmNow; var yaw = LkNow.Body.Split('|').First(x => x.StartsWith("y ")); string back = "|B " + string.Join(",", yaw.Substring(2).Split(',').Select(k => k.Trim().Split(' ')[0] + " 0 0").ToArray());
                lnmSet = new KmSet("c 0 5|n 0 10|w 0 16|R 0 -10 8|L 0 9 -7", "!" + LkNow.Body + back) { Shield = "HeaterShield", OneHand = true, Slip = 2f, Wide = 58f, Light = new Rgba(0.72f, 0.92f, 1f), Deep = new Rgba(0.2f, 0.45f, 0.85f), Rare = new Rgba(1f, 0.74f, 0.36f) };
            }
            return lnmSet;
        }

        static bool LnmMove(ref KmMove o) { if (LnmNow == null) return false; bool c = LnmNow.StanceAt(LkT) == 1; o.Clip = 1; o.T = LkT; o.By = c ? lnmRush : lnmShield; o.Rare = c; o.Into = 0.001f; return true; }

        bool LnmHold(Player p)
        {
            if (LnmNow == null || p.Weapon.Id != WeaponId.Lance) return false;
            V2 dir = V2.FromAngle(p.Aim), side = new V2(-dir.Y, dir.X), hR = p.Disp + dir * 14f + side * 6f; if (!WpPose(p.Disp, 1f, "Lance", p)) return true;
            bool charge = LnmNow.StanceAt(LkT) == 1, cut = LnmNow.V(KtCut, LkT) > 0.3f; float slide = LnmNow.SlideAt(LkT); LnmNow.Shield(LkT, out Vector3 at, out float face, out float rise, out float size);
            Rgba hot = charge ? new Rgba(1f, 0.72f, 0.38f, cut ? 1f : 0.35f) : new Rgba(0.75f, 0.92f, 1f, cut ? 1f : 0.25f);
            if (!LnmNow.IsBare(LkT)) { wpHot = hot; WpAdd("Lance", hR + dir * slide, dir); wpHot = default(Rgba); WpAdd("LancePennant", hR + dir * slide, dir, 1f, 1f, false, 1f); }
            else { WpAdd("Lance", hR, dir, 0.001f); }
            V2 hL = p.Disp + dir * at.x + side * at.y, way = V2.FromAngle(p.Aim + face); wpZ = at.z; wpSlope = rise; WpAdd("HeaterShield", hL, way, 0.9f + 0.1f * size); wpSlope = 0f;
            wpZ = 0f; WpArm(1, hR, dir); wpZ = at.z; WpArm(-1, hL, way.Orthogonal()); wpZ = 0f; WpDone(); return true;
        }

        /// A place in a pose's own frame, out of it (its turn, tip and lift), and the way its lance points; and back.
        public static Vector3 LnmAt(float[] v, Vector3 p) { var d = KtTurn(v, p - new Vector3(0f, 0f, KtHips)); d.z += KtHips + v[KtUp]; return d; }
        public static Vector3 LnmWay(float[] v) => KtTurn(v, KtWay(v[KtBlade], v[KtBlade + 1]));
        public static Vector3 LnmBack(float[] v, Vector3 d)
        {
            float c = Mathf.Cos(v[KtPitch] * Mathf.Deg2Rad), s = Mathf.Sin(v[KtPitch] * Mathf.Deg2Rad); d = new Vector3(d.x * c - d.z * s, d.y, d.z * c + d.x * s);
            c = Mathf.Cos(v[KtRoll] * Mathf.Deg2Rad); s = Mathf.Sin(v[KtRoll] * Mathf.Deg2Rad); d = new Vector3(d.x, d.y * c - d.z * s, d.z * c + d.y * s);
            c = Mathf.Cos(v[KtYaw] * Mathf.Deg2Rad); s = Mathf.Sin(v[KtYaw] * Mathf.Deg2Rad); return new Vector3(d.x * c + d.y * s, d.y * c - d.x * s, d.z);
        }

        /// The light of the stance it's in: cold steel for Shield, embers for Rush.
        public static void LnmPalette(int stance)
        {
            if (stance == 1) { LkGold = new Rgba(1f, 0.64f, 0.26f); LkWarm = new Rgba(1f, 0.88f, 0.66f); LkDeep = new Rgba(0.9f, 0.36f, 0.1f); }
            else { LkGold = new Rgba(0.42f, 0.74f, 1f); LkWarm = new Rgba(0.8f, 0.94f, 1f); LkDeep = new Rgba(0.18f, 0.42f, 0.85f); }
        }

        public void LnmRing(Vector3 px, Rgba col)
        {
            V2 c = Lk2(LkAt(px)); const int n = 44; for (int i = 0; i < n; i++) { V2 p = c + V2.FromAngle(i * MathX.Tau / n) * 35f, q = c + V2.FromAngle((i + 1) * MathX.Tau / n) * 35f; Line(p, q, 9f, col.WithAlpha(0.18f)); Line(p, q, 3.4f, col.WithAlpha(0.9f)); }
        }

        /// The stance taken: a ring of its light up the body.
        public void LnmTurn(LanceTake s, float t, bool glow) => VmRing(s.M.Base(LkT) + new Vector3(0f, 0f, 34f + s.V(KtUp, LkT)), t, 36f, LanceTake.ColOf(s.StanceAt(t)), glow);

        /// Dust kicked up off the floor.
        public void LnmDust(Vector3 px, float t, int n, bool glow)
        {
            float a = LkAge(t); if (glow || a < 0f || a > 0.6f) return; V2 c = Lk2(LkAt(px)); float u = a / 0.6f; EfBegin(c, 5f);
            for (int i = 0; i < n; i++) { float g = i * MathX.Tau / n + 0.5f * EfNoise(i * 5 + n); EfPuff(c + V2.FromAngle(g) * ((16f + 30f * Mathf.Abs(EfNoise(i * 3))) * KnUp(u)), 4f + 16f * u, 6f + 10f * u, LkDust.WithAlpha(0.34f * (1f - u))); } EfEnd();
        }

        /// An enemy that's done for.
        public void LnmGone(Vector3 px, float t, bool glow)
        {
            float a = LkAge(t); if (a < 0f || a > 0.4f) return; V2 c = Lk2(LkAt(px)); float u = a / 0.4f; EfBegin(c, 18f);
            for (int i = 0; i < 9; i++) { V2 q = c + V2.FromAngle(i * 2.4f) * (22f * KnUp(u)); if (glow) EfPuff(q, 18f + 16f * u, 7f * (1f - u), LkRed.WithAlpha(0.4f * (1f - u))); else EfBall(q, 18f + (20f + 16f * EfNoise(i)) * u, 3f * (1f - u), LkRed.WithAlpha(1f - u), 6); } EfEnd();
        }

        /// The bash's shove: short bars of light thrown ahead in a fan.
        public void LnmCone(Vector3 px, float t, float r, float half, bool glow)
        {
            float a = LkAge(t); if (a < 0f || a > 0.3f) return; float u = a / 0.3f; V2 c = Lk2(LkAt(px)); EfBegin(c, 10f);
            EfWave(c, r * (0.35f + 0.65f * KnUp(u)), (glow ? 26f : 15f) * (1f - u) + 1f, (glow ? LkGold : LkWarm).WithAlpha((glow ? 0.5f : 0.9f) * (1f - u)), 18, -half, 2f * half, 0.5f, 10f);
            EfWave(c, r * (0.2f + 0.5f * KnUp(u)), (glow ? 14f : 7f) * (1f - u) + 1f, LkGold.WithAlpha(0.7f * (1f - u)), 18, -half, 2f * half, 0.5f, 10f); EfEnd();
        }

        /// The Breaching Thrust: a spearhead of light driven out along it, gone in a moment, and the air it broke.
        public void LnmThrust(Vector3 from, Vector3 to, float t, bool glow)
        {
            float a = LkAge(t); if (a < 0f || a > 0.5f) return; float u = KnUp(Mathf.Clamp01(a / 0.08f)), fade = 1f - Mathf.Clamp01((a - 0.1f) / 0.22f); Vector3 p = LkAt(from), e = LkAt(to), q = Vector3.Lerp(p, e, u), d = (e - p).normalized, s = new Vector3(-d.y, d.x, 0f).normalized;
            if (fade > 0f) for (int i = 0; i < 8; i++)
            {
                Vector3 a0 = Vector3.Lerp(p, q, i / 8f), a1 = Vector3.Lerp(p, q, (i + 1) / 8f); float w0 = (4f + 46f * i / 8f) * fade, w1 = (4f + 46f * (i + 1) / 8f) * fade, k0 = i / 8f, k1 = (i + 1) / 8f; V2 c = new V2(a1.x, a1.y); EfBegin(c, a1.z);
                if (glow) EfBar(a0, a1, w0, w1, LkGold.WithAlpha(0.3f * k0 * fade), LkGold.WithAlpha(0.3f * k1 * fade));
                else { EfBar(a0, a1, w0 * 0.72f, w1 * 0.72f, LkGold.WithAlpha(0.42f * k0 * fade), LkGold.WithAlpha(0.42f * k1 * fade)); EfBar(a0, a1, w0 * 0.24f, w1 * 0.24f, LkWhite.WithAlpha(0.95f * k0 * fade), LkWhite.WithAlpha(0.95f * k1 * fade)); } EfEnd();
            }
            V2 h = new V2(q.x, q.y); EfBegin(h, q.z);
            if (fade > 0f) { if (glow) EfPuff(h, q.z, 26f * fade, LkGold.WithAlpha(0.6f * fade)); else { EfBar(q, q + d * 42f, 36f * fade, 0.3f, LkWarm.WithAlpha(0.9f * fade), LkGold.WithAlpha(0f)); EfBar(q, q + d * 34f, 12f * fade, 0.3f, LkWhite.WithAlpha(fade), LkWhite.WithAlpha(0.2f * fade)); } }
            EfEnd(); if (glow) return;
            for (int k = 0; k < 3; k++)
            {
                float v = (a - 0.02f - 0.03f * k) / 0.34f; if (v < 0f || v >= 1f) continue; Vector3 m = Vector3.Lerp(p, e, 0.28f + 0.3f * k), was = Vector3.zero; EfBegin(new V2(m.x, m.y), m.z); float rr = 12f + 30f * KnUp(v);
                for (int j = 0; j <= 20; j++) { float g = j * MathX.Tau / 20f; Vector3 n = m + s * (Mathf.Cos(g) * rr) + new Vector3(0f, 0f, Mathf.Max(-m.z + 1f, Mathf.Sin(g) * rr)); if (j > 0) EfBar(was, n, 2.8f * (1f - v), 2.8f * (1f - v), LkWarm.WithAlpha(1f - v), LkWarm.WithAlpha(1f - v)); was = n; } EfEnd();
            }
        }

        /// The air pushed aside by the couched point.
        public void LnmBow(Func<Vector3> tip, float from, float to, bool glow)
        {
            float k = Mathf.Clamp01((LkT - from) / 0.06f) * (1f - Mathf.Clamp01((LkT - to) / 0.1f)); if (LkT < from || k <= 0.02f) return; Vector3 w = LkAt(tip()); V2 c = new V2(w.x, w.y); EfBegin(c, w.z);
            for (int side = -1; side <= 1; side += 2) for (int j = 0; j < 3; j++)
            {
                Vector3 was = w + new Vector3(12f - 15f * j, 0f, 0f), from0 = was; for (int i = 1; i <= 7; i++) { float u = i / 7f; Vector3 q = from0 + new Vector3(-74f * u * (1f - 0.15f * j), side * (34f - 7f * j) * Mathf.Sqrt(u), (i % 2 == 0 ? 1f : -1f) * 0.4f); float f = (1f - u) * k * (1f - 0.28f * j); EfBar(was, q, (glow ? 15f : 5.5f) * f, (glow ? 13f : 4.5f) * f, (j == 0 ? LkWhite : LkGold).WithAlpha((glow ? 0.35f : 0.95f) * f), LkGold.WithAlpha((glow ? 0.3f : 0.8f) * f)); was = q; }
            }
            if (glow) EfPuff(c, w.z, 30f * k, LkGold.WithAlpha(0.6f * k)); EfEnd();
        }

        /// The floor split along the line the lance was felled on.
        public void LnmCrack(Vector3 a, Vector3 b, float t)
        {
            float age = LkAge(t); if (age < 0f) return; float grow = Mathf.Clamp01(age / 0.14f), cool = 1f - Mathf.Clamp01((age - 0.9f) / 0.6f); if (cool <= 0f) return; V2 was = Lk2(LkAt(a)); const int n = 18;
            for (int i = 1; i <= n; i++)
            {
                float u = (float)i / n; if (u > grow) break; V2 p = Lk2(LkAt(Vector3.Lerp(a, b, u))) + new V2(0f, 7f * EfNoise(i * 7)); Line(was, p, 7f * (1f - 0.5f * u), new Rgba(0.03f, 0.03f, 0.05f, 0.9f * cool)); if (age < 0.8f) Line(was, p, 3.4f * (1f - 0.5f * u), LkGold.WithAlpha(1f - age / 0.8f));
                if (i % 2 == 0) { float g = (i % 4 == 0 ? 1f : -1f) * (0.8f + 0.3f * EfNoise(i)); V2 e = p + V2.FromAngle(g) * (22f + 12f * EfNoise(i * 3)); Line(p, e, 3f, new Rgba(0.03f, 0.03f, 0.05f, 0.85f * cool)); if (age < 0.5f) Line(p, e, 1.4f, LkGold.WithAlpha(1f - age / 0.5f)); } was = p;
            }
        }

        /// What bursts up along it.
        public void LnmRow(Vector3 a, Vector3 b, float t, bool glow)
        {
            for (int i = 0; i < 13; i++)
            {
                float u = (i + 0.5f) / 13f, age = LkAge(t) - 0.13f * u; if (age < 0f || age > 0.5f) continue; float v = age / 0.5f, up = Mathf.Sin(MathX.Pi * Mathf.Min(1f, v * 1.15f)); Vector3 w = LkAt(Vector3.Lerp(a, b, u) + new Vector3(0f, 8f * EfNoise(i * 11), 0f)); V2 c = new V2(w.x, w.y); EfBegin(c, 12f);
                float high = (34f + 26f * Mathf.Abs(EfNoise(i * 5))) * up; Vector3 foot = new Vector3(w.x, w.y, 1f);
                if (glow) EfBar(foot, foot + new Vector3(0f, 0f, high * 1.1f), 26f * (1f - v), 8f * (1f - v), LkGold.WithAlpha(0.45f * (1f - v)), LkGold.WithAlpha(0f));
                else
                {
                    EfBar(foot, foot + new Vector3(0f, 6f * EfNoise(i), high), 11f * (1f - v) + 1f, 0.6f, LkWarm.WithAlpha(1f - v), LkGold.WithAlpha(0f)); EfPuff(c, 6f + 16f * v, 8f + 9f * v, LkDust.WithAlpha(0.35f * (1f - v)));
                    for (int k = 0; k < 2; k++) { V2 q = c + V2.FromAngle(k == 0 ? 1.4f : -1.4f) * (30f * v); EfBall(q, 3f + 90f * v * (1f - v) + 10f * k, 2.6f * (1f - v), LkDust.WithAlpha(1f - v), 5); }
                }
                EfEnd();
            }
        }

        /// The lance thrown, flying, and stuck in the floor at `to` until `t2`.
        public void LnmFly(LanceTake s, Vector3 to, float t0, float t1, float t2, bool glow)
        {
            if (LkT < t0 || LkT >= t2) return; float u = Mathf.Clamp01((LkT - t0) / (t1 - t0)); Vector3 from = s.Tip(t0);
            Func<float, Vector3> at = k => Vector3.Lerp(from, to, k) + new Vector3(0f, 0f, 22f * Mathf.Sin(MathX.Pi * k)); float slope = u < 1f ? (at(Mathf.Min(1f, u + 0.05f)).z - at(Mathf.Max(0f, u - 0.05f)).z) / Mathf.Max(1f, at(Mathf.Min(1f, u + 0.05f)).x - at(Mathf.Max(0f, u - 0.05f)).x) : -0.72f; slope = Mathf.Lerp(slope, -0.72f, u * u);
            float shiver = u >= 1f ? 0.1f * Mathf.Sin((LkReal - s.M.Real(t1)) * 60f) * Mathf.Exp(-(LkReal - s.M.Real(t1)) * 8f) : 0f; Vector3 d = new Vector3(1f, 0f, slope + shiver).normalized, tip = at(u), grip = LkAt(tip - d * 124f); V2 c = new V2(grip.x, grip.y);
            if (!glow) { wpHot = LkWarm.WithAlpha(u < 1f ? 0.9f : 0.5f); WpLoose("Lance", c, 0f, grip.z, 1f, 1f, 0f, slope + shiver, "LancePennant"); wpHot = default(Rgba); }
            if (u < 1f) { Vector3 h = LkAt(tip), was = h; EfBegin(new V2(h.x, h.y), h.z); for (int i = 1; i <= 12; i++) { float k = u - 0.05f * i; if (k < 0f) break; Vector3 q = LkAt(at(k)); float f = 1f - i / 13f; EfBar(was, q, (glow ? 18f : 6f) * f, (glow ? 16f : 5f) * f, (glow ? LkGold : LkWarm).WithAlpha((glow ? 0.35f : 0.85f) * f), (glow ? LkGold : LkWarm).WithAlpha((glow ? 0.3f : 0.75f) * f)); was = q; } if (glow) EfPuff(new V2(h.x, h.y), h.z, 26f, LkGold.WithAlpha(0.6f)); EfEnd(); }
        }

        /// The haul: a taut line of light from the hand to the one that's hooked.
        public void LnmHaul(LanceTake s, LightMock.Foe f, float from, float to, bool glow)
        {
            if (LkT < from || LkT > to) return; float k = 1f - Mathf.Clamp01((LkT - to + 0.1f) / 0.1f); Vector3 p = LkAt(s.Hand(LkT)), e = f.At(LkT), q = LkAt(e + new Vector3(0f, 0f, 24f)); V2 c = new V2(q.x, q.y); EfBegin(c, q.z);
            EfBar(p, q, (glow ? 10f : 2.2f) * k, (glow ? 14f : 3.4f) * k, LkGold.WithAlpha((glow ? 0.2f : 0.5f) * k), (glow ? LkGold : LkWhite).WithAlpha((glow ? 0.4f : 0.95f) * k)); if (glow) EfPuff(c, q.z, 22f * k, LkGold.WithAlpha(0.6f)); EfEnd();
        }
    }
}
