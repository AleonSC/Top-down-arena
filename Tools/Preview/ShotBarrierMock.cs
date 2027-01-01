using System; using System.Collections.Generic; using System.IO; using System.Linq; using System.Reflection; using Arena; using UnityEngine;
// BARMOCK=<id>[,<every>[,<from>,<to>]] (GPU=1 VIEW=3d; barriermock.sh runs it): a rework of the Tank Soldier's Barrier acted out by the real figure, allies and enemies in the real arena
// (BarMocks below). A mockup: nothing is played by the game's rules, no damage is dealt; Docs/BarrierRework.md says what each is. barriermock.sh compiles copies of a few of the
// game's files that ask this one first, so the game itself has nothing of it. "today" is the game's own Barrier, drawn by its own code.
static partial class Shot {
  static bool BarClip(string name, Action frame) {
    var env = Environment.GetEnvironmentVariable("BARMOCK"); if (env == null) return false;
    var inv = System.Globalization.CultureInfo.InvariantCulture; Func<string, string, string> var_ = (k, no) => Environment.GetEnvironmentVariable(k) ?? no;
    var q = env.Split(','); int every = q.Length > 1 ? int.Parse(q[1]) : 1; const BindingFlags inst = BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance;
    NetPeer.PeerTimeout = 1e9;  // (drawing is slower than real time: the quiet allies would be dropped)
    var g = host.Game; g.Bot = false; g.Enemies.Clear(); g.Bullets.Clear(); g.Zones.Clear(); g.Orbs.Clear(); g.Coins.Clear(); g.Loots.Clear(); g.Patches.Clear(); g.Props.Clear(); g.Minions.Clear(); g.Effects.Clear();
    g.RoomsUp = false; g.Layout = LayoutId.Open; g.LayoutAge = 5f; typeof(Game).GetField("rng", inst).SetValue(g, new System.Random(4));
    var m = BarMocks.Of(q[0]); V2 home = new V2(640f, 450f); ArenaApp.ZbTurn = m.Turn; bool today = q[0].EndsWith("today") && !m.Game, real_ = today || m.Game, roar = q[0].StartsWith("roar-");
    me.Kit = Kit.Soldier; foreach (var pl in g.Players.Values) { pl.Stats = new Stats(); pl.AegisT = 0f; foreach (var sl in pl.Slots) sl.Id = AbilityId.None; }
    me.Weapon = Defs.WeaponOf(WeaponId.Scattergun); me.Role = Role.Tank; me.Def = Defs.Get(me.Role); me.MaxHp = me.Hp = 500f; me.Pos = me.Disp = home; me.Aim = m.Turn;
    var allies = g.Players.Values.Where(p => p != me).ToList(); var role = new[] { Role.Dps, Role.Dps };
    for (int i = 0; i < allies.Count; i++) { var o = allies[i]; o.Kit = Kit.Soldier; o.Role = role[i % 2]; o.Def = Defs.Get(o.Role); o.Weapon = Defs.Weapon(o.Role, Kit.Soldier, i % 2 == 0 ? 0 : 1); o.MaxHp = o.Hp = o.Def.Hp; }
    var foes = new List<Enemy>(); Func<EnemyType, V2, Enemy> put = (type, at) => { var e = (Enemy)typeof(Game).GetMethod("SpawnEnemyAt", inst).Invoke(g, new object[] { type, at, 0f, 0, false }); e.SpawnT = 0f; e.Spawning = false; e.Pos = e.Disp = at; e.Speed = 0f; e.Hp = e.MaxHp = 1e6f; return e; };
    foreach (var f in m.Foes) foes.Add(put(f.Type, home + BarMocks.XY(f.At(0f)))); var far = put(EnemyType.Brute, new V2(1500f, 80f));
    float zoom = float.Parse(var_("ZBZOOM", m.Zoom.ToString(inv)), inv); int len = q.Length > 3 ? int.Parse(q[3]) : Mathf.RoundToInt(m.RealLen * 60f), from = q.Length > 2 ? int.Parse(q[2]) : 0, n = 0;
    var steps = new List<string>(); var set = new Action<string, object>((k, v) => typeof(ArenaApp).GetField(k, f2).SetValue(app, v)); Input.mousePosition = new Vector3(1275f, 5f, 0f);
    var note = typeof(ArenaApp).GetMethod("NoteBarrierBlock", inst); float was = 0f;
    ArenaApp.ZbHome = home; ArenaApp.ZbNow = m; ArenaApp.ZbAct = !real_;
    for (int i = -30; i < len; i++) {
      float real = Mathf.Max(0f, i / 60f), t = m.Script(real); ArenaApp.ZbT = t; ArenaApp.ZbReal = real;
      g.State = MatchState.Fighting; me.Hp = me.MaxHp; me.FireCd = 1f; g.Orbs.Clear(); g.Coins.Clear(); g.Loots.Clear(); g.Bullets.Clear(); g.Effects.Clear(); g.Zones.Clear(); foreach (var o in allies) o.DashT = 0f; ((System.Collections.IDictionary)typeof(ArenaApp).GetField("hurtBars", f2).GetValue(app)).Clear();
      foreach (var id in g.Enemies.Keys.ToList()) if (!foes.Contains(g.Enemies[id]) && g.Enemies[id] != far) g.Enemies.Remove(id);
      HostInput = () => new PlayerInput { AimAt = me.Pos + V2.FromAngle(m.Turn + m.Aim) * 220f }; me.Pos = me.Disp = home + BarMocks.XY(m.Base(t)); me.BarrierT = me.TauntT = 0f;
      foreach (var o in g.Players.Values) o.InvulnT = 9f; foreach (var e in foes) e.Pos = e.Disp = new V2(1500f, 820f);  // (out of its way while the game plays its frame)
      Step(host); g.Bullets.Clear(); g.Effects.Clear(); me.InvulnT = 0f; me.Flash = 0f; me.Pos = me.Disp = home + BarMocks.XY(m.Base(t)); me.Aim = m.Turn + m.Aim; far.Pos = far.Disp = new V2(1500f, 80f); far.FireT = 99f;
      for (int k = 0; k < allies.Count; k++) { var o = allies[k]; o.InvulnT = 0f; o.Flash = 0f; o.Hp = o.MaxHp; o.Pos = o.Disp = k < m.Allies.Count ? home + BarMocks.XY(m.Allies[k] + (m.AllyGo != null ? m.AllyGo(t) : Vector3.zero)) : new V2(150f, 820f); o.Aim = m.Turn; o.AimAt = o.Pos + V2.FromAngle(m.Turn) * 200f; o.FireCd = 9f; o.Firing = false; }
      for (int k = 0; k < foes.Count; k++) {
        var e = foes[k]; var f = m.Foes[k]; var at = f.At(t); e.Pos = e.Disp = home + BarMocks.XY(at); e.Hp = e.MaxHp; e.FireT = 99f; e.FrozenT = e.FrostChillT = e.IceT = e.SlowT = 0f; e.StunT = f.Stunned(t) ? 0.2f : 0f; e.Ang = MathX.Pi + m.Turn; if (m.Face != null) e.Ang = e.Facing = m.Face(k, t); if (f.Gone != null && f.Gone(t)) e.Pos = e.Disp = new V2(1500f, 820f);
        e.AirFrom = 0f; e.AirMax = 0.96f; if (at.z < 8f) at.z = 0f; e.AirT = at.z <= 0.3f ? 0f : 0.96f * (1f - Mathf.Asin(Mathf.Clamp(at.z / 60.8f, 0f, 1f)) / MathX.Pi); e.Flash = 0f;
        foreach (var b in f.Blows) if (b.Hurts && t >= b.T && real - m.Real(b.T) < 0.09f) e.Flash = 0.1f;
      }
      if (today && roar) {  // the game's own Roar: its callout (the body's move, the wave) and the taunt
        float up = t - BarMocks.TodayAt;
        if (up >= 0f) { me.TauntT = Mathf.Max(0f, 5f - up); if (up < Game.CalloutTime) g.Effects.Add(new Effect { Kind = FxKind.Callout, Pos = me.Pos, Pos2 = new V2(me.Id, (float)AbilityId.Roar), Color = new Rgba(1f, 1f, 1f), T = up, Dur = Game.CalloutTime });
          g.Effects.Add(new Effect { Kind = FxKind.IronLion, Pos = me.Pos, Pos2 = new V2(me.Id, me.Aim), T = up, Dur = Game.RoarFx }); if (up >= Game.RoarYell) g.Effects.Add(new Effect { Kind = FxKind.IronLion, Pos = me.Pos, Pos2 = new V2(me.Id, me.Aim), Radius = Game.RoarReach, T = up - Game.RoarYell, Dur = Game.RoarFx }); }
      }
      else if (today) {  // the game's own: its callout (the body's move), its plates and what they feel
        const float cast = BarMocks.TodayAt; float up = t - cast;
        if (up >= 0f && m.Cast == AbilityId.Bulldoze) {
          if (up < Game.CalloutTime) g.Effects.Add(new Effect { Kind = FxKind.Callout, Pos = home + BarMocks.XY(m.Base(0f)), Pos2 = new V2(me.Id, (float)m.Cast), Color = new Rgba(1f, 1f, 1f), T = up, Dur = Game.CalloutTime });
        } else if (up >= 0f) {
          me.BarrierMax = me.BarrierHp = 360f; me.BarrierT = Mathf.Max(0f, 4f - up); me.BarrierFrac = 1f - 0.022f * m.Knocks.Count(k => !k.Out && t > k.T);
          if (up < Game.CalloutTime) g.Effects.Add(new Effect { Kind = FxKind.Callout, Pos = me.Pos, Pos2 = new V2(me.Id, (float)AbilityId.Barrier), Color = new Rgba(1f, 1f, 1f), T = up, Dur = Game.CalloutTime });
          if (up < 0.4f) g.Effects.Add(new Effect { Kind = FxKind.Ring, Pos = me.Pos, Color = new Rgba(0.5f, 0.8f, 1f), Radius = Game.BarrierRadius, T = up, Dur = 0.4f });
          foreach (var k in m.Knocks) { V2 edge = me.Pos + V2.FromAngle(k.Ang) * Game.BarrierRadius; if (!k.Out) { if (t >= k.T && was < k.T) note.Invoke(app, new object[] { edge }); } else if (t >= k.T && t < k.T + Game.BarrierPushFx) g.Effects.Add(new Effect { Kind = FxKind.BarrierPush, Pos = edge, Pos2 = me.Pos, Color = new Rgba(0.5f, 0.8f, 1f), Radius = Game.BarrierRadius, T = t - k.T, Dur = Game.BarrierPushFx }); }
        }
        was = t;
      }
      if (m.Each != null) m.Each(g, me, t);
      if (m.Things != null) g.Zones[76] = new Zone { Id = 76, Kind = ZoneKind.Cover, Owner = me.Id, Radius = 41f, Duration = Game.CoverLife, T = Game.CoverLife - 5f, SoakMax = 400f, BlockHp = 400f, GuardFrac = 1f, Pos = home + new V2(64f, 0f) };
      Time.time += 1f / 60f; Time.unscaledTime += 1f / 60f; Time.deltaTime = Time.unscaledDeltaTime = 1f / 60f; Time.frameCount++;
      V2 shake = V2.Zero; foreach (var v in m.Hits) { float a = real - m.Real(v.T); if (a >= 0f && a < 0.22f) shake += V2.FromAngle(a * 95f + v.T * 7f) * (v.Shake * (1f - a / 0.22f)); }
      var lean = (V2)typeof(ArenaApp).GetField("tdLean", f2).GetValue(app); set("camZoom", zoom); set("camFocus", home + BarMocks.XY(m.Look(t)) - new V2(lean.X, -lean.Y) + shake); set("trauma", 0f);
      if (i >= from && (i - from) % every == 0) { GpuRecord(name + "-" + n++.ToString("0000"), true, frame); steps.Add(var_("ZBLABEL", "0") == "1" ? t.ToString("0.00") : ""); }
      else { Graphics.Card = (a, x, y, z) => { }; frame(); Graphics.Card = null; }
      GL.Tris.Clear(); GUI.Log.Clear();
    }
    File.WriteAllLines(name + ".steps", steps); Console.Error.WriteLine("{0} frames", n); Environment.Exit(0); return true;
  }
}

namespace Arena
{
    /// A move of the mockup. Body: KatanaMoves.cs's pose language (h the gun hand, b its barrel, l the free hand, g how far that is on the pump, the feet R and L, the chest and the
    /// whole body), in the figure's units. Everything else in px from where it began: x ahead, y to its right, z up.
    public sealed class BarMock
    {
        internal ArenaApp.KtClip Body;
        public float Len, Zoom = 2.7f, Aim;
        public Func<int, float, float> Face;  // which way each enemy faces (none: back at it)
        public Func<float, Vector3> Look = t => new Vector3(30f, -10f, 0f);
        public float Turn;  // the way it faces (the whole mockup turned round where it began)
        public AbilityId Cast = AbilityId.Barrier;  // "today": which of the game's own
        public Func<float, Vector3> Base = t => Vector3.zero;
        public Func<float, bool> Hidden = t => false;  // it's inside the ball
        public List<Vector3> Allies = new List<Vector3>();
        public List<Foe> Foes = new List<Foe>(); public List<Hit> Hits = new List<Hit>(); public List<Ball> Balls = new List<Ball>(); public List<Knock> Knocks = new List<Knock>();
        public Func<float, List<Plate>> Plates = t => new List<Plate>();
        public Action<ArenaApp, bool> Fx = (a, glow) => { };
        public Action<ArenaApp> Things;  // what stands in the arena (ShotCoverMock.cs)
        public Action<Game, Player, float> Each;  // the game's own state, set before each frame is drawn
        public Func<float, Vector3> AllyGo;
        public bool Game;  // the game's own figure, not the mockup's

        /// One of the eight plates: its middle, the way it faces, its up; `Heat` 0 to 1 how much its light has soaked up; `Sag` how far its ends bend back.
        public struct Plate { public Vector3 C, N, U; public float W, H, A, Heat, Flash, Sag; }
        public struct Knock { public float T, Ang; public bool Out; public int On; }  // something hit the ring from outside (Out: an enemy bounced off it); On: whose ring
        public sealed class Foe
        {
            public EnemyType Type = EnemyType.Grunt; public Vector3 Stand; public Func<float, Vector3> Walk; public Func<float, bool> Gone; public List<Blow> Blows = new List<Blow>();
            public Vector3 At(float t) { Vector3 p = Walk != null ? Walk(t) : Stand; float up = p.z; foreach (var b in Blows) if (t > b.T) { float u = Mathf.Clamp01((t - b.T) / b.Dur), o = 1f - (1f - u) * (1f - u) * (1f - u); p += b.Go * o; up += b.Up * Mathf.Sin(MathX.Pi * Mathf.Clamp01(u * 1.1f)); } p.z = up; return p; }
            public bool Stunned(float t) => Blows.Any(b => b.Stun >= 0.4f && t >= b.T && t < b.T + b.Stun);
        }
        public struct Blow { public float T, Dur, Up, Stun; public Vector3 Go; public bool Hurts; }
        public sealed class Hit { public float T, Size = 1f, Dir, Stop, Shake; public Vector3 At; public char Kind = 'h'; public bool Gold; }  // h a blow, s the floor struck, w a wave, b a shot stopped
        public sealed class Ball { public Func<float, Vector3?> At; public bool Ours; }  // a shot

        public float Script(float real) { float t = real; foreach (var h in stops) if (t > h.x) t = Mathf.Max(h.x, t - h.y); return t; }
        public float Real(float t) { float r = t; foreach (var h in stops) if (h.x < t) r += h.y; return r; }
        List<Vector2> stops = new List<Vector2>();
        public void Done() { Hits.Sort((a, b) => a.T.CompareTo(b.T)); stops = Hits.Where(h => h.Stop > 0f).Select(h => new Vector2(h.T, h.Stop)).ToList(); }
        public float RealLen => Real(Len);

        /// Everyone from `r0` to `r` of `at`, thrown out from it: `to` px from it at the least (0: `push` px).
        public void Round(float t, Vector3 at, float r, float push, float up, float stun, float lag = 0f, float blow = 0.8f, float to = 0f, bool hurts = true)
        {
            foreach (var f in Foes)
            {
                Vector3 d = f.At(t) - at; d.z = 0f; float l = Mathf.Max(1f, d.magnitude); if (l > r + 12f) continue;
                Vector3 e = d / l; float go = t + lag * l / r; f.Blows.Add(new Blow { T = go, Dur = 0.45f, Go = e * (to > 0f ? to - l : push), Up = up, Stun = stun, Hurts = hurts });
                if (blow > 0f) Hits.Add(new Hit { T = go, At = f.At(t) + new Vector3(-e.x * 8f, -e.y * 8f, 22f), Size = blow, Dir = Mathf.Atan2(e.y, e.x), Gold = true });
            }
        }
    }

    public static partial class BarMocks
    {
        public const float TodayAt = 0.3f, R0 = Game.BarrierRadius;
        public static V2 XY(Vector3 v) { float c = Mathf.Cos(ArenaApp.ZbTurn), s = Mathf.Sin(ArenaApp.ZbTurn); return new V2(v.x * c - v.y * s, v.x * s + v.y * c); }
        public static float Turned(float g) => g + ArenaApp.ZbTurn;
         // (it looks along x: its right is down the screen)
        static Vector3 V(float x, float y, float z = 0f) => new Vector3(x, y, z);
        static Vector3 Dir(float a, float r = 1f) => new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, 0f);
        static float Ang(Vector3 v) => Mathf.Atan2(v.y, v.x);
        static float S(float t, float a, float b) { float u = Mathf.Clamp01((t - a) / (b - a)); return u * u * (3f - 2f * u); }
        static float L(float t, float a, float b) => Mathf.Clamp01((t - a) / (b - a));
        static float Out(float t, float a, float b) { float u = 1f - L(t, a, b); return 1f - u * u * u; }
        static float In(float t, float a, float b) { float u = L(t, a, b); return u * u * u; }
        static float Hop(float t, float a, float b) => Mathf.Sin(MathX.Pi * L(t, a, b));
        static Vector3 Mix(Vector3 a, Vector3 b, float u) => a + (b - a) * u;
        static bool On(float t, float a, float b) => t >= a && t < b;
        static float Wrap(float a) => a - MathX.Tau * Mathf.Round(a / MathX.Tau);
        static ArenaApp.KtClip C(string s) => new ArenaApp.KtClip(s);
        static BarMock.Hit H(float t, float x, float y, float size = 1f, float dir = 0f, float stop = 0.04f, float shake = 3f, float z = 24f, char kind = 'h', bool gold = false) => new BarMock.Hit { T = t, At = V(x, y, z), Size = size, Dir = dir, Stop = stop, Shake = shake, Kind = kind, Gold = gold };
        static void Stand(BarMock m, params float[] xy) { for (int i = 0; i < xy.Length; i += 2) m.Foes.Add(new BarMock.Foe { Stand = V(xy[i], xy[i + 1]) }); }

        /// A shot from `from` at `t`, at the ring `R` round `mid`: stopped on it.
        static void Shoot(BarMock m, float t, Vector3 from, Vector3 mid, float R, int on = 0, float speed = 330f)
        {
            Vector3 d = mid - from; d.z = 0f; float far = d.magnitude; d /= far; float meet = t + (far - R) / speed;
            m.Balls.Add(new BarMock.Ball { At = s => On(s, t, meet) ? from + d * (speed * (s - t)) + V(0f, 0f, 24f) : (Vector3?)null });
            Vector3 at = mid - d * R; m.Hits.Add(H(meet, at.x, at.y, 0.6f, Ang(-d), 0f, 0.5f, 24f, 'b')); m.Knocks.Add(new BarMock.Knock { T = meet, Ang = Ang(-d), On = on });
        }
        /// One walks at `mid` from `from`, bounces off the ring round it at `t`, and comes on again.
        static void Charge(BarMock m, Vector3 from, Vector3 mid, float t, float R)
        {
            Vector3 d = (from - mid).normalized, edge = mid + d * (R + 14f); m.Foes.Add(new BarMock.Foe { Walk = s => Mix(from, edge, L(s, 0.1f, t)) });
            var f = m.Foes[m.Foes.Count - 1]; f.Blows.Add(new BarMock.Blow { T = t, Dur = 0.4f, Go = d * 42f, Up = 12f, Stun = 0.2f }); Vector3 at = mid + d * R; m.Hits.Add(H(t, at.x, at.y, 0.7f, Ang(d), 0f, 1.2f)); m.Knocks.Add(new BarMock.Knock { T = t, Ang = Ang(d), Out = true });
        }

        /// A plate standing on the ring round `mid`, at angle `g`.
        static BarMock.Plate Ring(Vector3 mid, float g, float r, float w = 62f, float h = 42f, float z = 4f, float tip = 0.12f)
        {
            Vector3 d = Dir(g); return new BarMock.Plate { C = mid + d * r + V(0f, 0f, z + h * 0.5f), N = (d + V(0f, 0f, tip)).normalized, U = (V(0f, 0f, 1f) - d * tip).normalized, W = w, H = h, A = 1f, Sag = Mathf.Min(9f, w * w / (8f * Mathf.Max(20f, r))) };
        }
        /// The ring's plates slammed down one after another from `t0`: how far each has come (0 to 1), and its flash as it lands.
        static BarMock.Plate Drop(BarMock.Plate p, int i, float t, float t0)
        {
            float u = L(t, t0 + 0.022f * i, t0 + 0.022f * i + 0.16f), land = t - (t0 + 0.022f * i + 0.16f); p.C += V(0f, 0f, 92f * (1f - u * u)); p.A *= Mathf.Clamp01(u * 5f); if (land > 0f) p.Flash = Mathf.Max(p.Flash, 1f - land / 0.16f); return p;
        }
        /// What hit the ring round player `on`: the plate there gives, or shoves out, and lights up.
        static BarMock.Plate Feel(BarMock m, BarMock.Plate p, float g, float t, int on = 0, float half = 0.42f)
        {
            foreach (var k in m.Knocks) { float a = t - k.T; if (k.On != on || a < 0f || a > 0.35f || Mathf.Abs(Wrap(k.Ang - g)) > half) continue; float q = (1f - a / 0.35f); p.C += Dir(g) * (k.Out ? 10f * Mathf.Sin(MathX.Pi * a / 0.35f) : -8f * q * q); p.Flash = Mathf.Max(p.Flash, q * q); }
            return p;
        }

        // At rest: the gun low in the right hand, the left fist loose
        const string H0 = "9 12 21", B0 = "-14 -14", L0 = "11 -10 23", R_ = "-7 7 0", F_ = "7 -7 0";
        // The fist into the floor: up it goes, and down (0.24)
        const string FistL = "l 0 11 -10 23,.13 4 -12 50,.17 5 -11 50,.24 19 -6 9,.42 19 -6 9", FistH = "h 0 9 12 21,.13 6 14 22,.24 0 17 22,.42 0 17 22", FistN = "n 0 4,.14 -14,.24 42,.42 38", FistC = "c 0 2,.14 0,.24 13,.42 13", FistW = "w 0 0,.14 -24,.24 30,.42 28",
            FistU = "u 0 0,.15 11,.19 10,.24 0", FistR = "R 0 -7 7 0,.13 -7 7 3,.24 -13 8 0,.42 -13 8 0", FistF = "L 0 7 -7 0,.13 6 -7 4,.24 11 -9 0,.42 11 -9 0";
        const float Fist = 0.24f;

        public static BarMock Of(string id) { var m = Bull(id) ?? Make(id); m.Done(); return m; }
        static BarMock Make(string id)
        {
            BarMock m; float tau = MathX.Tau;
            switch (id)
            {

                // ---- Today: a ring of plates, 4 s, and it's gone ----
                case "today":
                    m = new BarMock { Len = 5.0f, Zoom = 2.45f, Look = t => V(24f, -8f) };
                    Stand(m, 58f, 22f, -46f, -38f, 250f, -60f, 262f, 30f, -196f, 40f);
                    m.Round(TodayAt, V(0f, 0f), R0, 0f, 26f, 0.2f, 0f, 0f, R0 + 74f, false);
                    Charge(m, V(40f, 260f), V(0f, 0f), 1.5f, R0); Charge(m, V(-120f, -230f), V(0f, 0f), 2.3f, R0); Charge(m, V(230f, 120f), V(0f, 0f), 3.2f, R0);
                    for (int i = 0; i < 14; i++) { var f = m.Foes[2 + i % 3]; Shoot(m, 0.5f + 0.24f * i, f.Stand, V(0f, 0f), R0); }
                    return m;

                // ---- Payback: every shot it stops heats the plates; pressed again, they go off ----
                case "payback":
                    {
                        const float boom = 2.02f;
                        m = new BarMock
                        {
                            Len = 3.05f, Zoom = 2.35f, Look = t => V(26f, -10f),
                            Body = C(FistL + ",.62 17 -4 33,1.5 17 -4 33,1.68 12 5 27,1.94 11 6 26,2.02 0 -27 38,2.4 1 -25 36,2.8 11 -10 23|" + FistH + ",.62 5 14 22,1.5 5 14 22,1.68 12 -1 25,1.94 11 -2 24,2.02 0 27 36,2.4 1 25 34,2.8 9 12 21"
                                + "|b 0 -14 -14,.24 30 -20,.62 6 8,1.5 6 8,1.68 -58 34,1.94 -62 36,2.02 62 30,2.4 58 26,2.8 -14 -14|" + FistN + ",.62 10,1.5 14,1.68 30,1.94 36,2.02 -24,2.4 -18,2.8 4|" + FistC + ",.62 5,1.5 6,1.68 11,1.94 15,2.02 0,2.14 6,2.4 5,2.8 2"
                                + "|" + FistW + ",.62 26,1.5 26,1.7 0,2.8 0|" + FistU + ",1.92 0,2.03 13,2.1 11,2.2 0|" + FistR + ",.62 -11 8 0,1.96 -11 8 0,2.04 -7 11 3,2.2 -5 13 0,2.8 -7 7 0|" + FistF + ",.62 10 -8 0,1.96 10 -8 0,2.04 7 -11 3,2.2 5 -13 0,2.8 7 -7 0"),
                        };
                        Stand(m, 58f, 24f, -48f, -36f, 196f, -88f, 214f, 6f, 186f, 86f, -186f, 24f, -148f, -108f);
                        m.Hits.Add(H(Fist, 20f, -6f, 74f, 0f, 0.05f, 8f, 0f, 's')); m.Round(Fist + 0.02f, V(0f, 0f), R0, 0f, 26f, 0.5f, 0.03f, 0f, R0 + 46f, false); Charge(m, V(30f, 236f), V(0f, 0f), 1.15f, R0);
                        for (int i = 0; i < 24; i++) { var f = m.Foes[2 + (i * 2) % 5]; float at = 0.08f + 0.062f * i; if (at + 0.33f > 0.44f) Shoot(m, at, f.Stand, V(0f, 0f), R0); }
                        m.Knocks.RemoveAll(k => k.T > boom - 0.1f); int all = m.Knocks.Count(k => !k.Out);
                        Func<float, float> heat = t => m.Knocks.Count(k => !k.Out && t > k.T) / (float)all;
                        m.Hits.Add(H(boom, 0f, 0f, 118f, 0f, 0.12f, 14f, 0f, 's', true)); m.Hits.Add(H(boom + 0.002f, 0f, 0f, 210f, 0f, 0f, 0f, 0f, 'w', true)); m.Round(boom + 0.01f, V(0f, 0f), 235f, 92f, 46f, 1f, 0.12f, 1.3f);
                        m.Plates = t =>
                        {
                            var ps = new List<BarMock.Plate>(); float draw = S(t, 1.62f, 1.94f), go = L(t, boom, boom + 0.42f), h = heat(t); if (t < Fist - 0.1f || go >= 1f) return ps;
                            for (int i = 0; i < 8; i++)
                            {
                                float g = (i + 0.5f) * tau / 8f, r = Mathf.Lerp(R0, 66f, draw) + 210f * Out(t, boom, boom + 0.42f), rattle = h * (0.6f + 1.6f * draw); var p = Ring(V(0f, 0f), g + 0.25f * draw, r, Mathf.Lerp(62f, 46f, draw));
                                p = Drop(p, i, t, Fist - 0.1f); if (t < boom) { p = Feel(m, p, g, t); p.C += V(rattle * Mathf.Sin(t * 97f + i * 2f), rattle * Mathf.Sin(t * 113f + i * 3f), 0f); } p.Heat = h; p.Flash = Mathf.Max(p.Flash, 0.8f * S(t, 1.84f, boom) * (1f - go));
                                if (go > 0f) { float turn = go * 5f * (i % 2 == 0 ? 1f : -1f); Vector3 n = p.N, u = p.U; p.N = n * Mathf.Cos(turn) + u * Mathf.Sin(turn); p.U = u * Mathf.Cos(turn) - n * Mathf.Sin(turn); p.C += V(0f, 0f, 26f * Mathf.Sin(MathX.Pi * go)); p.A = 1f - go * go; }
                                ps.Add(p);
                            }
                            return ps;
                        };
                        m.Fx = (a, glow) => { float t = ArenaApp.ZbT; if (t > Fist + 0.05f && t < boom) a.ZbField(V(0f, 0f), Mathf.Lerp(R0, 66f, S(t, 1.62f, 1.94f)), heat(t), L(t, Fist, Fist + 0.2f), glow); a.ZbCharge(V(0f, 0f), 60f, S(t, 1.6f, boom) * (t < boom ? 1f : 0f), glow); };
                        return m;
                    }

                // ---- Plate Toss: the plates circle it; each press throws one flat at the cursor, held, the rest go in a fan ----
                case "toss":
                    {
                        var at = new[] { 0.86f, 1.26f, 1.64f }; const float fan = 2.16f; var aims = new[] { -0.16f, 0.2f, 0.02f };
                        m = new BarMock
                        {
                            Len = 3.1f, Zoom = 2.6f, Look = t => V(104f, -10f),
                            Body = C(FistL + ",.6 2 -16 30,.76 -6 12 30,.82 -3 13 30,.88 22 -10 31,1.0 12 -26 30,1.16 6 -26 28,1.22 5 -27 28,1.28 24 2 30,1.4 14 14 28,1.54 -4 12 34,1.58 -5 12 34,1.66 24 -8 33,1.78 12 -24 30,2.0 -8 -18 44,2.08 -9 -17 46,2.18 25 0 30,2.3 23 6 26,2.5 21 4 27,2.95 11 -10 23"
                                + "|" + FistH + ",.6 2 15 21,1.9 2 15 21,2.08 0 16 24,2.18 -5 16 20,2.5 -4 16 20,2.95 9 12 21|b 0 -14 -14,.24 30 -20,.6 24 -20,2.95 -14 -14|" + FistN + ",.6 6,.8 10,.9 18,1.05 12,1.28 18,1.42 12,1.58 6,1.68 20,1.85 10,2.06 -14,2.18 32,2.5 26,2.95 4|" + FistC + ",.6 4,.88 7,1.05 5,1.28 7,1.45 5,1.66 8,1.85 5,2.06 2,2.18 11,2.5 9,2.95 2"
                                + "|" + FistW + ",.6 10,.8 58,.9 -34,1.05 -46,1.2 -50,1.3 36,1.42 46,1.56 54,1.68 -30,1.85 -34,2.06 -46,2.18 34,2.5 28,2.95 0|" + FistU + ",1.98 0,2.08 9,2.18 0|" + FistR + ",.6 -10 8 0,2.02 -10 8 0,2.1 -10 8 5,2.18 -12 9 0,2.95 -7 7 0|" + FistF + ",.6 9 -8 0,.8 8 -8 5,.88 14 -8 0,1.98 14 -8 0,2.08 8 -8 7,2.18 17 -9 0,2.6 17 -9 0,2.95 7 -7 0"),
                        };
                        Stand(m, 176f, -34f, 236f, -38f, 196f, 42f, 262f, 40f, 296f, 0f, 58f, 14f); m.Hits.Add(H(Fist, 20f, -6f, 60f, 0f, 0.05f, 7f, 0f, 's')); m.Round(Fist + 0.02f, V(0f, 0f), 80f, 0f, 24f, 0.4f, 0.03f, 0f, 118f, false);
                        const float sp = 620f; Func<int, float, Vector3> fly = (k, t) => { Vector3 d = Dir(aims[k]); float s = t - at[k]; return Dir(aims[k], 26f) + d * (sp * s) + V(0f, 0f, 29f - 3f * s); };
                        Action<float, float, float, float> cut = (t0, g, spd, push) => { foreach (var f in m.Foes) { Vector3 p = f.At(t0 + 0.2f), d = Dir(g); float along = p.x * d.x + p.y * d.y, off = Mathf.Abs(p.x * d.y - p.y * d.x); if (off > 24f || along < 30f) continue; float hit = t0 + (along - 26f) / spd; if (hit > t0 + 0.6f) continue; f.Blows.Add(new BarMock.Blow { T = hit, Dur = 0.34f, Go = d * push, Up = push * 0.6f, Stun = 0.5f, Hurts = true }); m.Hits.Add(H(hit, p.x - 6f, p.y, 1f, g, 0.02f, 2.5f, 27f, 'h', false)); } };
                        for (int k = 0; k < 3; k++) cut(at[k], aims[k], sp, 16f);
                        for (int k = 0; k < 5; k++) cut(fan, (k - 2) * 0.21f, 700f, 48f); m.Hits.Add(H(fan, 30f, 0f, 0.8f, 0f, 0.06f, 8f, 28f, 'h', false));
                        { float t0 = 1.12f; for (int i = 0; i < 3; i++) { float y = -6f + 9f * i; Vector3 from = V(290f, y); float tt = t0 + 0.09f * i; float meet = tt; while (meet < 2.2f && from.x - 330f * (meet - tt) > fly(2, Mathf.Max(meet, at[2])).x + 14f) meet += 0.002f; float mt = meet; float x = from.x - 330f * (mt - tt); m.Balls.Add(new BarMock.Ball { At = s => On(s, tt, mt) ? from + V(-330f * (s - tt), 0f, 27f) : (Vector3?)null }); m.Hits.Add(H(mt, x, y, 0.6f, 0f, 0f, 1f, 27f, 'b')); } }  // (three shots meet the third plate)
                        for (int i = 0; i < 8; i++) Shoot(m, 0.12f + 0.2f * i, m.Foes[(i * 3) % 4].Stand, V(0f, 0f), 58f);
                        Func<float, float> spin = t => 2.1f * Mathf.Max(0f, t - 0.4f);
                        m.Plates = t =>
                        {
                            var ps = new List<BarMock.Plate>(); if (t < Fist - 0.1f) return ps; int left = 8;
                            for (int i = 0; i < 8; i++)
                            {
                                float t0 = i < 3 ? at[i] : fan, g = (i + 0.5f) * tau / 8f + spin(t), aim = i < 3 ? aims[i] : (i - 5) * 0.21f; var p = Drop(Ring(V(0f, 0f), g, 60f, 40f, 40f, 6f), i, t, Fist - 0.1f); p = Feel(m, p, g, t, 0, 0.6f);
                                float grab = S(t, t0 - 0.12f, t0), a = t - t0;
                                if (a < 0f) { if (grab > 0f) { float w = Wrap(aim - g); p = Ring(V(0f, 0f), g + w * grab, Mathf.Lerp(60f, 26f, grab), 40f, 40f, 6f + 6f * grab); p.N = Vector3.Lerp(p.N, V(0f, 0f, 1f), grab).normalized; p.U = Vector3.Lerp(p.U, Dir(aim), grab).normalized; p.C = Vector3.Lerp(p.C, V(Mathf.Cos(aim) * 26f, Mathf.Sin(aim) * 26f, 29f), grab); p.Flash = grab * 0.6f; } ps.Add(p); continue; }
                                float v = i < 3 ? sp : 700f, far = Mathf.Min(v * a, 330f); if (v * a > 420f) continue; float s2 = aim + a * 26f; Vector3 c = Dir(aim, 26f + v * a) + V(0f, 0f, 29f);
                                ps.Add(new BarMock.Plate { C = c, N = V(0.12f * Mathf.Cos(s2), 0f, 1f).normalized, U = Dir(s2), W = 40f, H = 40f, A = Mathf.Clamp01((420f - v * a) / 70f), Flash = 0.25f, Sag = 4f, Heat = 0f });
                            }
                            return ps;
                        };
                        m.Fx = (a, glow) => { float t = ArenaApp.ZbT; for (int i = 0; i < 8; i++) { float t0 = i < 3 ? at[i] : fan, aim = i < 3 ? aims[i] : (i - 5) * 0.21f, v = i < 3 ? sp : 700f, s = t - t0; if (s > 0f && v * s < 480f) a.ZbWake(Dir(aim, 26f + Mathf.Max(0f, v * s - 110f)) + V(0f, 0f, 29f), Dir(aim, 26f + Mathf.Min(420f, v * s)) + V(0f, 0f, 29f), 34f, Mathf.Clamp01((480f - v * s) / 80f), glow); } };
                        return m;
                    }

                // ---- Wrecking Ball: the plates shut round it into a ball, and it rolls ----
                case "ball":
                    {
                        const float shut = 0.62f, open = 2.3f, R = 35f; Func<float, float> run = t => t < shut ? 0f : t > open ? 1f : L(t, shut, open);
                        Func<float, Vector3> way = t => { float u = run(t); float x = -104f + 322f * (0.25f * u * u * (3f - 2f * u) + 0.75f * u), y = 34f * Mathf.Sin(u * 5.4f) * (1f - 0.55f * u); return V(x, y); };
                        m = new BarMock
                        {
                            Len = 3.0f, Zoom = 2.35f, Look = t => V(62f, -14f), Hidden = t => On(t, shut - 0.03f, open),
                            Body = C(FistL + ",.5 11 4 25,.62 10 5 24,2.3 10 5 24,2.38 0 -26 40,2.62 2 -24 36,2.95 11 -10 23|" + FistH + ",.5 8 2 24,.62 8 2 24,2.3 8 2 24,2.38 0 25 36,2.62 2 23 33,2.95 9 12 21|b 0 -14 -14,.24 30 -20,.5 -60 40,2.3 -60 40,2.38 50 30,2.95 -14 -14"
                                + "|" + FistN + ",.5 34,.62 44,2.3 44,2.38 -16,2.62 -6,2.95 4|" + FistC + ",.5 13,.62 15,2.3 15,2.4 2,2.5 10,2.7 6,2.95 2|" + FistW + ",.5 0|" + FistU + ",.44 0,.6 14,2.3 16,2.38 20,2.48 0|" + FistR + ",.5 -4 6 0,.6 4 6 8,2.3 4 6 8,2.38 -6 12 6,2.48 -6 13 0,2.95 -7 7 0|" + FistF + ",.5 6 -6 0,.6 6 -6 8,2.3 6 -6 8,2.38 6 -12 6,2.48 6 -13 0,2.95 7 -7 0"),
                            Base = way,
                        };
                        Stand(m, 116f, 0f, 146f, -20f, 146f, 20f, 176f, -40f, 176f, 0f, 176f, 40f, 14f, 24f);  // (six of them, set up like pins, and one on the way)
                        m.Hits.Add(H(Fist, -84f, -6f, 60f, 0f, 0.05f, 7f, 0f, 's')); float first = 99f;
                        foreach (var f in m.Foes) { for (float t = shut; t < open; t += 0.004f) { Vector3 d = f.Stand - way(t); if (d.magnitude > R + 16f) continue; if (f.Stand.x > 60f) first = Mathf.Min(first, t); float s = f.Stand.y < -3f ? -1f : f.Stand.y > 3f ? 1f : (f.Stand.x > 150f ? 0.7f : -0.35f); Vector3 go = f.Stand.x < 60f ? V(20f, 104f) : V(126f, 100f * s); f.Blows.Add(new BarMock.Blow { T = t, Dur = 0.62f, Go = go, Up = 50f + 12f * Mathf.Sin(f.Stand.x), Stun = 1f, Hurts = true }); m.Hits.Add(H(t, f.Stand.x - 8f, f.Stand.y, 1.4f, Ang(go), 0.035f, 7f, 26f, 'h', true)); break; } }
                        foreach (var f in m.Foes) if (f.Blows.Count == 0) { Vector3 go = V(96f, f.Stand.y < 0f ? -90f : 90f); f.Blows.Add(new BarMock.Blow { T = first + 0.16f, Dur = 0.55f, Go = go, Up = 44f, Stun = 1f, Hurts = true }); m.Hits.Add(H(first + 0.16f, f.Stand.x, f.Stand.y, 1.1f, Ang(go), 0f, 3f, 26f, 'h', true)); }
                        for (int i = 0; i < 9; i++) { float t = 0.7f + 0.15f * i; Vector3 from = V(330f - 14f * (i % 3), -96f + 24f * (i * 5 % 9)), to; float meet = t; do { meet += 0.003f; to = way(meet); } while ((to - from).magnitude - R > 330f * (meet - t) && meet < open); if (meet >= open) continue; Vector3 mid = way(meet), d = (mid - from).normalized, end = mid - d * R; float t1 = meet; m.Balls.Add(new BarMock.Ball { At = s => On(s, t, t1) ? Mix(from, end, L(s, t, t1)) + V(0f, 0f, 26f) : (Vector3?)null }); m.Hits.Add(H(t1, end.x, end.y, 0.6f, Ang(-d), 0f, 1f, 30f, 'b')); }
                        Vector3 last = way(open); m.Hits.Add(H(open, last.x, last.y, 74f, 0f, 0.07f, 9f, 0f, 's')); m.Hits.Add(H(open + 0.002f, last.x, last.y, 110f, 0f, 0f, 0f, 0f, 'w'));
                        m.Plates = t =>
                        {
                            var ps = new List<BarMock.Plate>(); if (t < Fist - 0.1f || On(t, shut, open)) return ps; float fold = In(t, 0.44f, shut), go = L(t, open, open + 0.45f); if (go >= 1f) return ps; Vector3 mid = way(t);
                            for (int i = 0; i < 8; i++)
                            {
                                float g = (i + 0.5f) * tau / 8f + 2.4f * fold; var p = Drop(Ring(mid, g, Mathf.Lerp(74f, 24f, fold), Mathf.Lerp(48f, 28f, fold), 42f, 4f), i, t, Fist - 0.1f); p.Flash = Mathf.Max(p.Flash, fold);
                                if (go > 0f) { p = Ring(mid, g, 34f + 120f * Out(t, open, open + 0.45f), 34f, 36f, 8f); float turn = go * 6f * (i % 2 == 0 ? 1f : -1f); Vector3 n = p.N, u = p.U; p.N = n * Mathf.Cos(turn) + u * Mathf.Sin(turn); p.U = u * Mathf.Cos(turn) - n * Mathf.Sin(turn); p.C += V(0f, 0f, 34f * Mathf.Sin(MathX.Pi * go)); p.A = 1f - go * go; }
                                ps.Add(p);
                            }
                            return ps;
                        };
                        m.Fx = (a, glow) => { float t = ArenaApp.ZbT; if (On(t, shut, open)) a.ZbBall(way, t, shut, R, glow); };
                        return m;
                    }

                // ---- Lockup: the ring thrown over them instead: they can't get out, nor can their shots, and it slams shut ----
                case "lockup":
                    {
                        const float throwAt = 0.36f, land = 0.62f, clench = 2.0f, crush = 2.16f; Vector3 c = V(196f, 0f); const float PR = 82f;
                        m = new BarMock
                        {
                            Len = 3.05f, Zoom = 2.6f, Look = t => V(108f, -14f),
                            Body = C("h 0 9 12 21,.2 4 16 22,.36 -2 16 20,.6 2 15 21,1.86 2 15 21,2.0 0 16 24,2.16 -4 17 20,2.5 -2 16 20,2.95 9 12 21|b 0 -14 -14,.36 26 -20,2.5 24 -20,2.95 -14 -14|l 0 11 -10 23,.12 2 -16 14,.24 -13 -16 14,.29 -14 -15 14,.38 24 -8 38,.5 20 -8 44,.72 23 -7 34,1.86 23 -7 34,1.98 26 -8 40,2.08 25 -8 38,2.16 8 -13 20,2.5 9 -12 21,2.95 11 -10 23"
                                + "|n 0 4,.14 16,.28 24,.38 -4,.52 -6,.72 8,1.86 8,1.98 14,2.16 -10,2.5 -4,2.95 4|c 0 2,.14 6,.28 10,.38 2,.6 5,1.86 5,2.0 3,2.16 9,2.5 6,2.95 2|w 0 0,.14 -22,.28 -44,.38 34,.6 26,1.86 26,2.0 34,2.16 -28,2.5 -20,2.95 0|R 0 -7 7 0,.6 -11 8 0,2.5 -11 8 0,2.95 -7 7 0|L 0 7 -7 0,.24 8 -7 5,.36 15 -8 0,2.5 15 -8 0,2.95 7 -7 0"),
                        };
                        var seat = new[] { V(-40f, -22f), V(-8f, 40f), V(30f, -34f), V(44f, 24f), V(-2f, -2f) }; m.Hits.Add(H(land, c.x, c.y, 82f, 0f, 0.05f, 7f, 0f, 's'));
                        for (int k = 0; k < 5; k++)
                        {
                            var s0 = seat[k]; float g = Ang(s0) + 0.3f, bump = 1.05f + 0.13f * k; Vector3 wall = Dir(g, PR - 18f); int kk = k;
                            m.Foes.Add(new BarMock.Foe { Walk = t => { float pull = In(t, clench, crush); Vector3 p = Mix(s0, kk == 4 ? s0 : wall, kk == 4 ? 0f : S(t, 0.75f, bump) - 0.55f * Out(t, bump, bump + 0.3f) + 0.45f * S(t, bump + 0.35f, bump + 0.7f) - 0.35f * Out(t, bump + 0.7f, bump + 0.95f)); p = Mix(p, s0 * 0.36f, pull); return c + p; } });
                            if (k < 4) foreach (float b in new[] { bump, bump + 0.7f }) if (b < clench) { m.Knocks.Add(new BarMock.Knock { T = b, Ang = g, Out = true }); Vector3 e = c + Dir(g, PR - 6f); m.Hits.Add(H(b, e.x, e.y, 0.6f, g + MathX.Pi, 0f, 1.2f)); }
                        }
                        for (int i = 0; i < 9; i++)  // their own shots, off the walls and into them
                        {
                            float t0 = 0.8f + 0.12f * i, g = 2.4f * i; Vector3 from = c + seat[i % 5], wall1 = c + Dir(g, PR - 8f), wall2 = c + Dir(g + 2.3f, PR - 8f); int into = (i + 2) % 5; const float v = 300f; float t1 = t0 + (wall1 - from).magnitude / v, t2 = t1 + (wall2 - wall1).magnitude / v, t3 = t2 + 60f / v; if (t3 > clench - 0.02f) continue; Vector3 end = m.Foes[into].At(t3); t3 = t2 + (end - wall2).magnitude / v; if (t3 > clench) continue; end = m.Foes[into].At(t3);
                            m.Balls.Add(new BarMock.Ball { At = s => On(s, t0, t1) ? Mix(from, wall1, L(s, t0, t1)) + V(0f, 0f, 24f) : (Vector3?)null }); m.Balls.Add(new BarMock.Ball { Ours = true, At = s => On(s, t1, t2) ? Mix(wall1, wall2, L(s, t1, t2)) + V(0f, 0f, 24f) : On(s, t2, t3) ? Mix(wall2, end, L(s, t2, t3)) + V(0f, 0f, 24f) : (Vector3?)null });
                            m.Hits.Add(H(t1, wall1.x, wall1.y, 0.6f, g, 0f, 0.4f, 24f, 'b')); m.Hits.Add(H(t2, wall2.x, wall2.y, 0.6f, g + 2.3f, 0f, 0.4f, 24f, 'b')); m.Knocks.Add(new BarMock.Knock { T = t1, Ang = Wrap(g), Out = true }); m.Knocks.Add(new BarMock.Knock { T = t2, Ang = Wrap(g + 2.3f), Out = true });
                            m.Hits.Add(H(t3, end.x, end.y, 0.7f, Ang(end - wall2), 0f, 1.5f, 26f, 'h')); m.Foes[into].Blows.Add(new BarMock.Blow { T = t3, Dur = 0.2f, Go = V(0f, 0f), Up = 6f, Hurts = true });
                        }
                        m.Hits.Add(H(crush, c.x, c.y, 100f, 0f, 0.13f, 13f, 0f, 's', true)); m.Hits.Add(H(crush + 0.002f, c.x, c.y, 130f, 0f, 0f, 0f, 0f, 'w', true));
                        for (int k = 0; k < 5; k++) { Vector3 d = Dir(Ang(seat[k])); m.Foes[k].Blows.Add(new BarMock.Blow { T = crush + 0.01f, Dur = 0.6f, Go = d * (k == 4 ? 4f : 46f), Up = 46f + 5f * k, Stun = 1f, Hurts = true }); m.Hits.Add(H(crush + 0.01f, c.x + d.x * 16f, c.y + d.y * 16f, 1.3f, Ang(d), 0f, 0f, 28f, 'h', true)); }
                        Func<float, Vector3> puck = t => { float u = L(t, throwAt, land); return Mix(V(24f, -8f, 38f), c + V(0f, 0f, 6f), u) + V(0f, 0f, 58f * Mathf.Sin(MathX.Pi * u)); };
                        m.Plates = t =>
                        {
                            var ps = new List<BarMock.Plate>(); if (t < 0.06f) return ps; float go = L(t, crush, crush + 0.45f); if (go >= 1f) return ps;
                            for (int i = 0; i < 8; i++)
                            {
                                float g = (i + 0.5f) * tau / 8f, s = Out(t, land, land + 0.2f), shut = In(t, clench, crush); BarMock.Plate p;
                                if (t < land) { float w = t * 24f + i * tau / 8f, big = S(t, 0.06f, 0.2f); Vector3 mid = t < throwAt ? ZbHand(m, t) : puck(t); p = new BarMock.Plate { C = mid + Dir(w, 9f) + V(0f, 0f, (i - 3.5f) * 0.6f), N = (V(0f, 0f, 1f) + Dir(w, 0.25f)).normalized, U = Dir(w), W = 17f, H = 20f, A = big, Flash = 0.2f, Sag = 1f }; ps.Add(p); continue; }
                                p = Ring(c, g, Mathf.Lerp(Mathf.Lerp(14f, PR, s), 30f, shut) + 64f * Out(t, crush, crush + 0.45f), Mathf.Lerp(Mathf.Lerp(18f, 50f, s), 28f, shut), Mathf.Lerp(14f, 46f, s), 3f + 26f * Mathf.Sin(MathX.Pi * L(t, land, land + 0.2f)), -0.1f - 0.3f * shut); p = Feel(m, p, g, t); p.Flash = Mathf.Max(p.Flash, 1f - L(t, land + 0.12f, land + 0.35f)); p.Flash = Mathf.Max(p.Flash, 0.7f * shut); p.Heat = 0.5f * S(t, clench - 0.1f, crush); p.A = 1f - go * go; p.C += V(0f, 0f, 30f * Mathf.Sin(MathX.Pi * go)); ps.Add(p);
                            }
                            return ps;
                        };
                        m.Fx = (a, glow) => { float t = ArenaApp.ZbT; if (On(t, land, crush)) a.ZbField(c, Mathf.Lerp(PR, 30f, In(t, clench, crush)), 0.35f * S(t, clench - 0.1f, crush), L(t, land, land + 0.2f), glow); if (On(t, throwAt, land)) a.ZbWake(puck(Mathf.Max(throwAt, t - 0.1f)), puck(t), 20f, 1f, glow); if (On(t, clench - 0.14f, crush)) for (int i = 0; i < 8; i++) { float g = (i + 0.5f) * tau / 8f; } };
                        return m;
                    }

                // ---- Spread Out: half the plates go to its allies; pressed again, they all come home, through whoever is in the way ----
                default:
                    {
                        if (id.StartsWith("roar-")) return Roar(id);  // (the Roar's: ShotRoarMock.cs)
                        if (id != "spread") { var c = CovMake(id); if (c != null) return c; throw new Exception("no such move: " + id); }
                        const float send = 0.78f, there = 1.02f, call = 2.1f, home = 2.42f; const float AR = 44f; var al = new[] { V(-34f, -128f), V(-20f, 136f) };
                        m = new BarMock
                        {
                            Len = 3.15f, Zoom = 2.3f, Look = t => V(56f, -8f),
                            Body = C(FistL + ",.6 6 6 27,.72 6 8 27,.82 4 -28 32,1.0 5 -26 32,1.3 14 -8 30,1.9 14 -8 30,2.04 6 -22 48,2.12 5 -22 50,2.2 13 -2 28,2.44 11 3 27,2.6 11 3 27,3.0 11 -10 23|" + FistH + ",.6 9 -2 22,.72 9 -3 22,.82 4 27 28,1.0 5 25 28,1.3 6 14 22,1.9 6 14 22,2.04 4 20 26,2.2 8 4 22,2.44 8 2 22,2.6 8 2 22,3.0 9 12 21"
                                + "|b 0 -14 -14,.24 30 -20,.6 -50 10,.72 -54 10,.82 56 6,1.0 54 4,1.3 6 4,1.9 6 4,2.04 40 20,2.2 -40 24,2.6 -44 26,3.0 -14 -14|" + FistN + ",.6 18,.72 20,.82 -12,1.0 -6,1.3 8,1.9 8,2.04 -16,2.2 14,2.44 22,2.6 18,3.0 4|" + FistC + ",.6 8,.72 9,.82 3,1.0 5,1.3 5,1.9 5,2.04 2,2.2 7,2.44 12,2.6 9,3.0 2"
                                + "|" + FistW + ",.6 0,3.0 0|" + FistU + ",.74 0,.83 7,.92 0|" + FistR + ",.6 -8 8 0,.82 -4 12 0,1.9 -4 12 0,3.0 -7 7 0|" + FistF + ",.6 8 -8 0,.82 6 -12 0,1.9 6 -12 0,3.0 7 -7 0"),
                        };
                        m.Allies.AddRange(al); Stand(m, 232f, -96f, 250f, 0f, 232f, 104f, 56f, 20f, -22f, -72f, 22f, 78f); var near = m.Foes.Skip(3).ToList(); m.Foes.RemoveRange(3, 3);
                        m.Foes.Add(near[0]); m.Hits.Add(H(Fist, 20f, -6f, 66f, 0f, 0.05f, 7f, 0f, 's')); m.Round(Fist + 0.02f, V(0f, 0f), 80f, 0f, 24f, 0.4f, 0.03f, 0f, 122f, false);
                        m.Foes.Add(new BarMock.Foe { Walk = t => Mix(V(120f, -170f), V(8f, -72f), S(t, 0.9f, 2.0f)) }); m.Foes.Add(new BarMock.Foe { Walk = t => Mix(V(140f, 190f), V(14f, 76f), S(t, 0.95f, 2.05f)) });
                        for (int i = 0; i < 18; i++) { float t = 0.86f + 0.075f * i; int on = i % 3; if (t < call - 0.35f) Shoot(m, t, m.Foes[on == 0 ? 1 : on == 1 ? 0 : 2].Stand + V(0f, (i % 2) * 8f), on == 0 ? V(0f, 0f) : al[on - 1], on == 0 ? 56f : AR, on); }
                        for (int k = 0; k < 2; k++) { var f = m.Foes[4 + k]; Vector3 p = f.At(2.2f), d = (V(0f, 0f) - al[k]).normalized; float hit = 2.23f + 0.03f * k; f.Blows.Add(new BarMock.Blow { T = hit, Dur = 0.5f, Go = V(78f, k == 0 ? -20f : 20f), Up = 40f, Stun = 1f, Hurts = true }); m.Hits.Add(H(hit, p.x - 4f, p.y, 1.3f, k == 0 ? -0.2f : 0.2f, 0.035f, 5f, 27f, 'h', true)); }
                        m.Hits.Add(H(home, 0f, 0f, 90f, 0f, 0.05f, 6f, 0f, 'w'));
                        Func<int, float, BarMock.Plate> own = (i, t) => { float g = (i + 0.5f) * tau / 8f; return Feel(m, Drop(Ring(V(0f, 0f), g, 74f, 46f, 42f), i, t, Fist - 0.1f), g, t); };
                        m.Plates = t =>
                        {
                            var ps = new List<BarMock.Plate>(); if (t < Fist - 0.1f) return ps; float end = 1f - S(t, 2.85f, 3.1f);
                            for (int i = 0; i < 8; i++)
                            {
                                var p = own(i, t); int to = i % 2 == 0 ? -1 : (i == 5 || i == 7 ? 0 : 1);
                                if (to < 0) { float lap = S(t, send, there) * (1f - S(t, call, home)), g = (i / 2) * tau / 4f + 1.7f * Mathf.Max(0f, t - send) * 1f, k = (i + 0.5f) * tau / 8f; var q = Feel(m, Ring(V(0f, 0f), g, 56f, 46f, 42f), g, t, 0, 0.8f); p = Blend(p, q, lap); }
                                else
                                {
                                    float g = (i / 4) * MathX.Pi + (i % 4 == 1 ? 0f : MathX.Pi) * 0f + (i == 1 || i == 5 ? 0f : MathX.Pi) + 2.4f * Mathf.Max(0f, t - send); var q = Feel(m, Ring(al[to], g, AR, 44f, 42f), g, t, 1 + to, 1.6f); float u = S(t, send, there) * (1f - In(t, call, home - 0.04f)); bool flies = u > 0.001f && u < 0.999f;
                                    if (flies) { var a0 = p; p = Blend(a0, q, u); float w = t * 30f; p.N = (V(0f, 0f, 1f) + Dir(w, 0.2f)).normalized; p.U = Dir(w); p.C += V(0f, 0f, (t < call ? 34f : 4f) * Mathf.Sin(MathX.Pi * u)); p.Flash = 0.35f; p.W = 40f; p.H = 38f; } else if (u >= 0.999f) p = q; else if (t > home - 0.06f) p.Flash = Mathf.Max(p.Flash, 1f - L(t, home - 0.04f, home + 0.2f));
                                }
                                p.A *= end; ps.Add(p);
                            }
                            return ps;
                        };
                        m.Fx = (a, glow) => { float t = ArenaApp.ZbT, e = 1f - S(t, 2.85f, 3.1f), lap = S(t, send, there) * (1f - S(t, call, home)); if (t > Fist + 0.05f) a.ZbField(V(0f, 0f), Mathf.Lerp(74f, 56f, lap), 0f, L(t, Fist, Fist + 0.2f) * e, glow); for (int k = 0; k < 2; k++) if (On(t, there - 0.05f, call + 0.05f)) a.ZbField(al[k], AR, 0f, L(t, there - 0.05f, there + 0.1f) * (1f - L(t, call, call + 0.05f)), glow); };
                        return m;
                    }
            }
        }
        static BarMock.Plate Blend(BarMock.Plate a, BarMock.Plate b, float u) { b.C = Mix(a.C, b.C, u); b.N = Vector3.Lerp(a.N, b.N, u).normalized; b.U = Vector3.Lerp(a.U, b.U, u).normalized; b.W = Mathf.Lerp(a.W, b.W, u); b.H = Mathf.Lerp(a.H, b.H, u); b.Flash = Mathf.Max(a.Flash, b.Flash); b.A = Mathf.Min(a.A, b.A); b.Sag = Mathf.Lerp(a.Sag, b.Sag, u); return b; }
        static Vector3 ZbHand(BarMock m, float t) => ArenaApp.ZbLeft(m, t);
    }

    public partial class ArenaApp
    {
        public static BarMock ZbNow;
        public static float ZbT, ZbReal, ZbTurn;
        public static bool ZbAct;
        public static V2 ZbHome;
        readonly KtBody zbBody = new KtBody();
        const float ZbFore = 12.5f * SdK;
        static readonly Rgba ZbInk = new Rgba(0.03f, 0.03f, 0.05f), ZbFoe = new Rgba(1f, 0.42f, 0.28f), ZbCyan = new Rgba(0.36f, 0.82f, 1f), ZbGold = new Rgba(1f, 0.74f, 0.22f), ZbSteel = new Rgba(0.3f, 0.52f, 0.82f), ZbDark = new Rgba(0.1f, 0.17f, 0.3f);

        static bool ZbOn(Player p) => ZbNow != null && ZbAct && p != null && p.Weapon != null && p.Weapon.Id == WeaponId.Scattergun;

        static void ZbPose(BarMock m, float t, float calmAt, float[] v)
        {
            for (int k = 0; k < KtN; k++)
                v[k] = m.Body.At(k, t, 0f);
            float calm = Mathf.Sin(calmAt * 2.4f);
            v[KtHand + 2] += 0.35f * calm; v[KtLeft + 2] += 0.35f * calm; v[KtCrouch] += 0.35f * calm;
        }

        KtBody ZbK(Player p)
        {
            var k = zbBody;
            k.Weapon = p.Weapon.Id;
            ZbPose(ZbNow, ZbT, ZbReal, k.Now);
            k.Stepped = true; k.Walks = false; k.Legs = 9f; k.At = KtClock - 1f; k.LegsOn = 1f; k.Clock = KtClock; k.Path.Clear();
            return k;
        }

        /// The free hand at `t`, in px from where the move began.
        public static Vector3 ZbLeft(BarMock m, float t) { var v = new float[KtN]; ZbPose(m, t, t, v); return ZbOut(v, KtV(v, KtLeft) + new Vector3(3f, 0f, 2f), MsHeroU) + m.Base(t); }

        static Vector3 ZbOut(float[] v, Vector3 fig, float u)
        {
            var d = KtTurn(v, fig - new Vector3(0f, 0f, KtHips));
            return new Vector3(d.x, d.y, d.z + KtHips + v[KtUp]) * u;
        }
        static Vector3 ZbArena(Vector3 px) { V2 q = BarMocks.XY(px); return new Vector3(ZbHome.X + q.X, ZbHome.Y + q.Y, Mathf.Max(1f, px.z)); }

        /// The gun's up: it turns over with the barrels, right round if they do.
        static Vector3 ZbUp(float round, float up) { round *= Mathf.Deg2Rad; up *= Mathf.Deg2Rad; return new Vector3(-Mathf.Sin(up) * Mathf.Cos(round), -Mathf.Sin(up) * Mathf.Sin(round), Mathf.Cos(up)); }

        void ZbPart(string part, Vector3 at, Vector3 x, Vector3 z, Rgba hot = default(Rgba))
        {
            var g = WpFind(part, Kit.Soldier);
            if (g == null)
                return;
            BmPlace(at, x, z);
            bmScale = SdK; bmTint = Rgba.White; bmHot = hot;
            BmDraw(g.M.Part(part, BmLevel), 1f, 0f);
            bmHot = default(Rgba);
        }

        /// The floor struck: cracks lit from under, a wave standing on it, slabs and dust.
        void ZbSlam(V2 at, float r, float a, int seed, bool glow)
        {
            float u = Mathf.Clamp01(a / 0.36f), grow = KnUp(u), fade = 1f - u, cool = Mathf.Clamp01(1f - (a - 0.5f) / 0.8f);
            if (glow)
            {
                EfPuff(at, 6f, r * (0.35f + 0.4f * grow), oaCol.WithAlpha(0.7f * fade * fade));
                EfWave(at, r * grow, 24f * fade + 4f, oaCol.WithAlpha(0.45f * fade));
                return;
            }
            EfDown();
            Circle(at, r * 0.4f * KnUp(a / 0.08f), ZbInk.WithAlpha(0.55f * cool), 28);
            for (int i = 0; i < 9; i++)
                ZbCrack(at, i * MathX.Tau / 9f + 0.3f * EfNoise(seed + i), r * (0.75f + 0.25f * EfNoise(seed + i * 5)) * KnUp(a / 0.1f), 4, 4.4f, seed + i * 9, a, cool);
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
                ZbSlab(at + V2.FromAngle(g) * (r * (0.2f + 1.3f * a) * sp), (150f * a - 330f * a * a) * (0.8f + 0.35f * EfNoise(seed + i * 17)) * Mathf.Min(1.3f, r / 80f), 2.6f + 1.8f * sp, seed + i, a);
            }
        }

        void ZbSlab(V2 at, float z, float size, int seed, float a)
        {
            if (z < 0f || a > 0.7f)
                return;
            EfUp(z + 3f);
            EfRock(at, size, seed, new Rgba(0.09f, 0.1f, 0.14f), new Rgba(0.27f, 0.29f, 0.36f), new Rgba(0.56f, 0.6f, 0.7f), oaCol.WithAlpha(0.6f), 1f);
        }

        void ZbCrack(V2 at, float g, float len, int n, float wide, int seed, float a, float cool)
        {
            V2 was = at;
            for (int k = 1; k <= n; k++)
            {
                V2 q = at + V2.FromAngle(g + 0.16f * EfNoise(seed + k)) * (len * k / n);
                Line(was, q, wide * (1f - 0.8f * k / n), ZbInk.WithAlpha(0.85f * cool));
                if (a < 0.5f)
                    Line(was, q, wide * 0.4f * (1f - 0.8f * k / n), oaCol.WithAlpha(1f - a / 0.5f));
                was = q;
            }
        }


        bool ZbSoldier(Player p, float r, float t, Rgba col)
        {
            if (ZbNow.Hidden(ZbT))
                return true;
            EngFrame(p.Disp, p.Aim, r, t, col.A, 0f);
            if (!PvModelBegin(mO))
                return false;
            float unit = mU;
            MsBeginHere(unit * M3Scale, MsHeroEdge(p.Def.Color));
            HeroLean(p);
            msCast = true;
            var v = ZbK(p).Now;
            int role = Mathf.Min((int)p.Role, 2);
            float g = v[KtGrip];
            Vector3 way = KtWay(v[KtBlade], v[KtBlade + 1]), up = ZbUp(v[KtBlade], v[KtBlade + 1]), rh = KtV(v, KtHand), lh = KtV(v, KtLeft);
            var body = WpBodyOf(p.Id);
            bool known = body.R.sqrMagnitude > 1f;
            if (known)
                rh = body.R + Vector3.ClampMagnitude(rh - body.R, 27f);
            lh = Vector3.Lerp(lh, rh + way * ZbFore + up * 0.5f, g);
            if (known)
                lh = body.L + Vector3.ClampMagnitude(lh - body.L, 27f);
            mU = unit * MsHeroU;
            heroRodR = way; heroRodL = Vector3.Lerp(new Vector3(0.3f, 0f, 0.95f), way, g).normalized; heroTwist = float.NaN; heroBrace = 0f; heroElbowR = Vector3.zero; sdOn = false; sdMoveNow = null;
            MsHero(p, role, rh, lh, true, true, t);
            heroRodL = heroRodR = Vector3.right;
            mU = unit * MsHeroU;
            msGloss = 0.7f; m3Bias = 0f;
            ZbPart("Scattergun", rh, way, up);
            ZbPart("ScattergunPump", rh + way * (13.5f * SdK), way, up);
            msCast = false;
            MsEnd(MsHeroKey(p.Id, 0), p.Aim, Time.frameCount);
            PvModelEnd();
            return true;
        }

        static Rgba ZbLamp(float heat) => heat < 0.6f ? ZbCyan.Mix(ZbGold, Mathf.Clamp01(heat / 0.6f)) : ZbGold.Mix(new Rgba(1f, 0.95f, 0.78f), Mathf.Clamp01((heat - 0.6f) / 0.4f));
        static readonly float[] ZbX = { -1f, -0.56f, 0.56f, 1f }, ZbY = { 0.6f, 1f, 1f, 0.6f };

        /// A plate: steel, its corners cut and its ends bent back, a dark panel in each face with a lit chevron.
        void ZbPlate(BarMock.Plate p, bool glow)
        {
            if (p.A <= 0.02f)
                return;
            Vector3 c = p.C + new Vector3(ZbHome.X, ZbHome.Y, 0f), side = Vector3.Cross(p.U, p.N).normalized; V2 at = new V2(c.x, c.y); Rgba lamp = ZbLamp(p.Heat);
            float hw = p.W * 0.5f, hh = p.H * 0.5f, th = 1.9f; bool front = Vector3.Dot(p.N, c - pvCam) < 0f; float f = front ? 1f : -1f;
            if (glow)
            {
                EfBegin(at, Mathf.Max(3f, c.z)); EfPuff(at, Mathf.Max(3f, c.z), Mathf.Max(hw, hh) * (0.75f + 0.5f * p.Flash), lamp.WithAlpha((0.16f + 0.24f * p.Heat + 0.45f * p.Flash) * p.A)); EfEnd();
                return;
            }
            Func<float, float, float, Vector3> on = (x, y, n) => { Vector3 q = c + side * (x * hw) + p.U * (y * hh) + p.N * (n - p.Sag * x * x); q.z = Mathf.Max(0.6f, q.z); return q; };
            Rgba steel = ZbSteel.Mix(lamp, 0.35f * p.Heat).Mix(Rgba.White, 0.75f * p.Flash).WithAlpha(p.A), dark = ZbDark.Mix(lamp, 0.3f * p.Heat).Mix(Rgba.White, 0.55f * p.Flash).WithAlpha(p.A), rim = new Rgba(0.76f, 0.88f, 1f).Mix(lamp, 0.6f * p.Heat).WithAlpha(p.A);
            EfBegin(at, Mathf.Max(3f, c.z)); EfSolidAt(at);
            Vector3 mid = c - p.N * (p.Sag * 0.4f);
            for (int i = 0; i < 3; i++)  // its edge, then the face you see
            {
                for (int s = -1; s <= 1; s += 2)
                {
                    Vector3 a = on(ZbX[i], s * ZbY[i], -th), b = on(ZbX[i + 1], s * ZbY[i + 1], -th), d = on(ZbX[i + 1], s * ZbY[i + 1], th), e = on(ZbX[i], s * ZbY[i], th); Rgba k = EfShade(steel, 0.8f).WithAlpha(p.A);
                    EfFacet(a, b, d, mid, k, 0.3f); EfFacet(a, d, e, mid, k, 0.3f);
                }
            }
            for (int s = -1; s <= 1; s += 2)
            {
                Vector3 a = on(s, -0.6f, -th), b = on(s, 0.6f, -th), d = on(s, 0.6f, th), e = on(s, -0.6f, th); Rgba k = EfShade(steel, 0.8f).WithAlpha(p.A);
                EfFacet(a, b, d, mid, k, 0.3f); EfFacet(a, d, e, mid, k, 0.3f);
            }
            Vector3 behind = c - p.N * (f * 60f);
            for (int pass = 0; pass < 2; pass++)
            {
                float k = pass == 0 ? 1f : 0.76f, n = f * (th + 0.5f * pass); Rgba lo = pass == 0 ? EfShade(steel, 0.78f).WithAlpha(p.A) : EfShade(dark, 0.7f).WithAlpha(p.A), hi = pass == 0 ? steel : dark;
                for (int i = 0; i < 3; i++)
                {
                    Vector3 a = on(ZbX[i] * k, -ZbY[i] * k, n), b = on(ZbX[i + 1] * k, -ZbY[i + 1] * k, n), d = on(ZbX[i + 1] * k, ZbY[i + 1] * k, n), e = on(ZbX[i] * k, ZbY[i] * k, n);
                    EfFacet(a, b, d, behind, lo, lo, hi, 0.45f); EfFacet(a, d, e, behind, lo, hi, hi, 0.45f);
                }
            }
            EfSolidDone();
            if (p.W < 40f) { EfEnd(); return; }  // folded up: too small for its lines
            float z = f * (th + 0.9f), wide = Mathf.Clamp(p.W / 62f, 0.35f, 1f); Rgba light = lamp.Mix(Rgba.White, 0.25f + 0.6f * p.Flash).WithAlpha(p.A);
            for (int i = 0; i < 3; i++) { Vector3 a = on(ZbX[i], ZbY[i], z * 0.6f), b = on(ZbX[i + 1], ZbY[i + 1], z * 0.6f), a2 = on(ZbX[i], -ZbY[i], z * 0.6f), b2 = on(ZbX[i + 1], -ZbY[i + 1], z * 0.6f); EfBar(a, b, 1.7f * wide, 1.7f * wide, rim, rim); EfBar(a2, b2, 1.1f * wide, 1.1f * wide, rim.WithAlpha(0.6f * p.A), rim.WithAlpha(0.6f * p.A)); }
            for (int s = -1; s <= 1; s += 2) EfBar(on(s, -0.6f, z * 0.6f), on(s, 0.6f, z * 0.6f), 1.5f * wide, 1.5f * wide, rim, rim);
            for (int k = 0; k < 2; k++) { float y = 0.24f - 0.42f * k; EfBar(on(-0.44f, y - 0.26f, z), on(0f, y + 0.12f, z), 3.4f * wide, 3.4f * wide, light, light); EfBar(on(0f, y + 0.12f, z), on(0.44f, y - 0.26f, z), 3.4f * wide, 3.4f * wide, light, light); }
            EfEnd();
        }

        /// The light between the plates: a ring on the floor, beams from plate to plate, a thin dome.
        public void ZbField(Vector3 mid, float r, float heat, float on, bool glow)
        {
            if (on <= 0f) return; V2 c = new V2(ZbHome.X + mid.x, ZbHome.Y + mid.y); Rgba col = ZbLamp(heat);
            if (glow) { EfWave(c, r, 26f, col.WithAlpha((0.1f + 0.3f * heat) * on), 40); return; }
            EfBegin(c); EfDown(); FanGradient(c, r, col.WithAlpha(0.02f * on), col.WithAlpha((0.14f + 0.16f * heat) * on), 48); Arc(c, r, 2.2f, col.WithAlpha(0.75f * on), 56); EfUp(); EfEnd();
            EfWave(c, r - 1f, 40f, col.WithAlpha((0.2f + 0.2f * heat) * on), 48, 0f, MathX.Tau, -0.1f); EfDome(c, r, r * 0.72f, col.WithAlpha((0.1f + 0.1f * heat) * on));
        }

        /// It draws itself in: what it soaked, running into it.
        public void ZbCharge(Vector3 mid, float r, float on, bool glow)
        {
            if (on <= 0.02f) return; V2 c = new V2(ZbHome.X + mid.x, ZbHome.Y + mid.y); EfBegin(c, 26f);
            if (glow) EfPuff(c, 28f, 46f * on, ZbGold.WithAlpha(0.5f * on));
            else for (int i = 0; i < 22; i++) { float u = Mathf.Repeat(EfNoise(i * 5) + ZbReal * 2.6f, 1f), g = EfNoise(i * 11) * MathX.Pi + u, l0 = r * (1f - u), l1 = l0 + 15f * on, z = 26f + 22f * EfNoise(i * 7) * (1f - u); V2 d = V2.FromAngle(g); EfBar(new Vector3(c.X + d.X * l0, c.Y + d.Y * l0, z), new Vector3(c.X + d.X * l1, c.Y + d.Y * l1, z), 2.6f * on, 0.4f, new Rgba(1f, 0.95f, 0.8f, u * on), ZbGold.WithAlpha(0f)); }
            EfEnd();
        }

        /// What a thrown plate leaves in the air behind it.
        public void ZbWake(Vector3 a, Vector3 b, float w, float k, bool glow)
        {
            a.x += ZbHome.X; a.y += ZbHome.Y; b.x += ZbHome.X; b.y += ZbHome.Y; Vector3 d = b - a; if (d.magnitude < 2f || k <= 0f) return; Vector3 n = new Vector3(-d.y, d.x, 0f).normalized * (w * 0.5f); V2 c = new V2((a.x + b.x) * 0.5f, (a.y + b.y) * 0.5f);
            EfBegin(c, b.z); if (glow) TmStrip(a, a, b + n, b - n, ZbCyan.WithAlpha(0f), ZbCyan.WithAlpha(0f), ZbCyan.WithAlpha(0.35f * k), ZbCyan.WithAlpha(0.35f * k));
            else { TmStrip(a - n * 0.4f, a + n * 0.4f, b + n, b - n, ZbCyan.WithAlpha(0f), ZbCyan.WithAlpha(0f), ZbCyan.WithAlpha(0.42f * k), ZbCyan.WithAlpha(0.42f * k)); for (int s = -1; s <= 1; s += 2) EfBar(a + n * (0.6f * s), b + n * s, 0.4f, 2.6f, OaPale.WithAlpha(0f), OaPale.WithAlpha(0.9f * k)); }
            EfEnd();
        }

        /// The eight plates shut into a ball, rolling along `way`: an eighth of it each, light in the seams.
        public void ZbBall(Func<float, Vector3> way, float t, float t0, float R, bool glow)
        {
            Vector3 w = way(t); V2 c = new V2(ZbHome.X + w.x, ZbHome.Y + w.y); Vector3 o = new Vector3(c.X, c.Y, R + 2f); Vector3 v = way(t + 0.01f) - way(t - 0.01f); v.z = 0f; float fast = Mathf.Clamp01(v.magnitude / 4f); v = v.normalized;
            float gone = 0f; { Vector3 q = way(t0); for (int i = 1; i <= 24; i++) { Vector3 n = way(Mathf.Lerp(t0, t, i / 24f)); gone += (n - q).magnitude; q = n; } }
            float th = gone / R, cs = Mathf.Cos(th), sn = Mathf.Sin(th); Vector3 axis = Vector3.Cross(new Vector3(0f, 0f, 1f), v).normalized, up = new Vector3(0f, 0f, 1f);
            Vector3 fx = v * cs - up * sn, fz = up * cs + v * sn;  // (rolled forward)
            float pop = 1f - Mathf.Clamp01((t - t0) / 0.14f), rr = R * (1f + 0.16f * pop); Rgba lamp = ZbCyan;
            if (glow) { EfBegin(c, R); EfPuff(c, R, R * (1.35f + pop), lamp.WithAlpha(0.32f + 0.4f * pop)); EfEnd(); return; }
            EfBegin(c, R); EfDown(); FanGradient(c, R * 1.15f, new Rgba(0f, 0f, 0f, 0.55f), new Rgba(0f, 0f, 0f, 0f), 28); EfUp(); EfEnd();
            for (int i = 0; i < 9; i++) { float u = Mathf.Repeat(EfNoise(i * 3) + t * 3.1f, 1f), was = t - 0.34f * u; if (was < t0) continue; Vector3 q = way(was); EfPuff(new V2(ZbHome.X + q.x + 9f * EfNoise(i * 7), ZbHome.Y + q.y + 16f * EfNoise(i * 9)), 4f + 14f * u, 6f + 15f * u, new Rgba(0.6f, 0.62f, 0.68f, 0.32f * (1f - u))); }  // dust
            for (int s = -1; s <= 1; s += 2) { Vector3 q = o; for (int i = 1; i <= 9; i++) { float was = t - 0.022f * i; if (was < t0) break; Vector3 p = way(was); Vector3 a = new Vector3(ZbHome.X + p.x, ZbHome.Y + p.y, R) + axis * (s * R * 0.92f); if (i > 1) EfStick(q, a, 5f * (1f - (i - 1) / 9f), 5f * (1f - i / 9f), lamp.WithAlpha(0.65f * (1f - (i - 1) / 9f)), lamp.WithAlpha(0.65f * (1f - i / 9f))); q = a; } }
            EfBegin(c, R); EfSolidAt(c); const int n2 = 4;
            {   // the light inside
                Vector3 m = EfCam(o); Color a = EfInk(new Rgba(0.85f, 0.97f, 1f)), b = EfInk(lamp); for (int i = 0; i < 28; i++) { V2 p = V2.FromAngle(i * MathX.Tau / 28f) * (rr * 0.97f), q = V2.FromAngle((i + 1) * MathX.Tau / 28f) * (rr * 0.97f); EfTriCam(m, m + new Vector3(p.X, p.Y, 0f), m + new Vector3(q.X, q.Y, 0f), a, b, b); }
            }
            for (int k = 0; k < 8; k++)
            {
                Vector3 A = fx * ((k & 1) == 0 ? 1f : -1f), B = axis * ((k & 2) == 0 ? 1f : -1f), D = fz * ((k & 4) == 0 ? 1f : -1f), heart = (A + B + D).normalized; Rgba steel = (k % 3 == 0 ? ZbSteel : k % 3 == 1 ? EfShade(ZbSteel, 0.82f) : EfShade(ZbSteel, 0.92f)).Mix(Rgba.White, 0.8f * pop);
                Func<int, int, float, Vector3> pt = (i, j, r) => { float x = i / (float)n2, y = j / (float)n2; Vector3 q = (A * (1f - x - y) + B * x + D * y).normalized; q = Vector3.Lerp(q, heart, 0.07f).normalized; return o + q * r; };
                for (int i = 0; i < n2; i++) for (int j = 0; j < n2 - i; j++) { bool core = i > 0 && j > 0 && i + j < n2 - 1; EfFacet(pt(i, j, rr), pt(i + 1, j, rr), pt(i, j + 1, rr), o, core ? ZbDark : steel, 0.7f); if (i + j < n2 - 1) EfFacet(pt(i + 1, j, rr), pt(i + 1, j + 1, rr), pt(i, j + 1, rr), o, i + j == 1 ? ZbDark : steel, 0.7f); }
                if (Vector3.Dot(heart, o + heart * rr - pvCam) < 0f) { for (int s = 0; s < 3; s++) for (int i = 0; i < n2; i++) { Vector3 a = s == 0 ? pt(i, 0, rr + 0.5f) : s == 1 ? pt(0, i, rr + 0.5f) : pt(i, n2 - i, rr + 0.5f), b = s == 0 ? pt(i + 1, 0, rr + 0.5f) : s == 1 ? pt(0, i + 1, rr + 0.5f) : pt(i + 1, n2 - i - 1, rr + 0.5f); EfBar(a, b, 1.5f, 1.5f, new Rgba(0.76f, 0.88f, 1f), new Rgba(0.76f, 0.88f, 1f)); }
                    Vector3 m = o + heart * (rr + 0.8f), t1 = Vector3.Cross(heart, A).normalized * (rr * 0.2f), t2 = Vector3.Cross(heart, t1).normalized * (rr * 0.2f); EfBar(m - t1 - t2, m + t2 * 0.6f, 3f, 3f, lamp, lamp); EfBar(m + t2 * 0.6f, m + t1 - t2, 3f, 3f, lamp, lamp); }
            }
            EfSolidDone(); EfEnd();
        }

        void ZbFx(bool glow)
        {
            if (ZbNow == null)
                return;
            var m = ZbNow;
            if (ZbAct) { m.Fx(this, glow); foreach (var p in m.Plates(ZbT)) ZbPlate(p, glow); }
            foreach (var b in m.Balls)
            {
                var at = b.At(ZbT);
                if (at == null)
                    continue;
                Vector3 q = ZbArena(at.Value); var was = b.At(ZbT - 0.02f); V2 c = new V2(q.x, q.y); Rgba col = b.Ours ? ZbCyan : ZbFoe;
                EfBegin(c, q.z);
                if (glow)
                    EfPuff(c, q.z, 13f, col.WithAlpha(0.5f));
                else
                {
                    if (was != null) { Vector3 w = ZbArena(was.Value); w = q + (w - q) * 1.6f; EfBar(q, w, 4.4f, 0.4f, col.WithAlpha(0.8f), col.WithAlpha(0f)); }
                    EfBall(c, q.z, 5.4f, col, 10); EfBall(c, q.z + 0.6f, 2.6f, Rgba.White.Mix(col, 0.35f), 8);
                }
                EfEnd();
            }
            foreach (var h in m.Hits)
            {
                float a = ZbReal - m.Real(h.T);
                if (ZbT < h.T || a < 0f || a > 1.4f)
                    continue;
                Vector3 at = ZbArena(h.At); int seed = (int)(h.T * 977f + h.At.y); V2 c = new V2(at.x, at.y);
                oaCol = h.Gold ? OaGold : ZbCyan;
                EfBegin(c, Mathf.Max(6f, at.z));
                switch (h.Kind) { case 'h': OaHit(at, h.Dir + ZbTurn, h.Size, a, seed, glow); break; case 'b': OaStop(at, h.Dir + ZbTurn, a, seed, glow); break; case 's': ZbSlam(c, h.Size, a, seed, glow); break; default: OaWave(c, h.Size, a, glow); break; }
                EfEnd();
            }
        }

    }
}
