using System; using System.Collections.Generic; using System.IO; using System.Linq; using System.Reflection; using Arena; using UnityEngine;
// EXCALCLIP=<id>[,<every>[,<from>,<to>]] (GPU=1 VIEW=3d; excaliburmock.sh runs it): a part of Excalibur's rework acted out by the real figure, sword and enemies in the real arena
// (ExcalMock below). A mockup: nothing is played by the game's rules, no damage is dealt; Docs/ExcaliburRework.md says what each is. excaliburmock.sh compiles copies of a few of the
// game's files that ask this one first, so the game itself has nothing of it. The Warhammer's hands hold it: its clips have the whole figure.
static partial class Shot {
  static bool ExcalClip(string name, Action frame) {
    var env = Environment.GetEnvironmentVariable("EXCALCLIP"); if (env == null) return false;
    var inv = System.Globalization.CultureInfo.InvariantCulture; Func<string, string, string> var_ = (k, no) => Environment.GetEnvironmentVariable(k) ?? no;
    var q = env.Split(','); int every = q.Length > 1 ? int.Parse(q[1]) : 1; const BindingFlags inst = BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance;
    var g = host.Game; g.Bot = false; g.Enemies.Clear(); g.Bullets.Clear(); g.Zones.Clear(); g.Orbs.Clear(); g.Coins.Clear(); g.Loots.Clear(); g.Patches.Clear(); g.Props.Clear(); g.Minions.Clear(); g.Effects.Clear();
    g.RoomsUp = false; g.Layout = LayoutId.Open; g.LayoutAge = 5f; typeof(Game).GetField("rng", inst).SetValue(g, new System.Random(4));
    if (q[0].StartsWith("today")) return ExcalToday(name, frame, q[0] == "today-end", every, q.Length > 2 ? int.Parse(q[2]) : 0, q.Length > 3 ? int.Parse(q[3]) : 0);
    var m = ExcalMocks.Of(q[0]); V2 home = new V2(620f, 480f); foreach (var o in g.Players.Values.Where(p => p != me)) o.Pos = o.Disp = new V2(150f, 820f);
    me.Kit = Kit.Knight; me.Role = Role.Dps; foreach (var pl in g.Players.Values) pl.Stats = new Stats(); me.Def = Defs.Get(Role.Dps); me.Weapon = Defs.WeaponOf(WeaponId.Warhammer); me.MaxHp = me.Hp = 500f; me.Pos = me.Disp = home; me.Aim = 0f;
    foreach (var sl in me.Slots) sl.Id = AbilityId.None;
    var foes = new List<Enemy>(); Func<EnemyType, V2, Enemy> put = (type, at) => { var e = (Enemy)typeof(Game).GetMethod("SpawnEnemyAt", inst).Invoke(g, new object[] { type, at, 0f, 0, false }); e.SpawnT = 0f; e.Spawning = false; e.Pos = e.Disp = at; e.Speed = 0f; e.Hp = e.MaxHp = 1e6f; return e; };
    foreach (var f in m.Foes) foes.Add(put(f.Type, home + ExcalMocks.XY(f.At(0f)))); var far = put(EnemyType.Brute, new V2(1500f, 80f));
    float zoom = float.Parse(var_("EXZOOM", m.Zoom.ToString(inv)), inv); int len = q.Length > 3 ? int.Parse(q[3]) : Mathf.RoundToInt(m.RealLen * 60f), from = q.Length > 2 ? int.Parse(q[2]) : 0, n = 0;
    var steps = new List<string>(); var set = new Action<string, object>((k, v) => typeof(ArenaApp).GetField(k, f2).SetValue(app, v)); Input.mousePosition = new Vector3(1275f, 5f, 0f);
    var rattle = typeof(ArenaApp).GetMethod("Rattle", f2); float was = -1f;
    ArenaApp.XkHome = home; ArenaApp.XkNow = m;
    for (int i = -30; i < len; i++) {
      float real = Mathf.Max(0f, i / 60f), t = m.Script(real); ArenaApp.XkT = t; ArenaApp.XkReal = real;
      g.State = MatchState.Fighting; me.Hp = me.MaxHp; me.FireCd = 1f; g.Orbs.Clear(); g.Coins.Clear(); g.Loots.Clear(); g.Bullets.Clear(); g.Effects.Clear();
      foreach (var id in g.Enemies.Keys.ToList()) if (!foes.Contains(g.Enemies[id]) && g.Enemies[id] != far) g.Enemies.Remove(id);
      HostInput = () => new PlayerInput { AimAt = me.Pos + new V2(220f, 0f) }; me.Pos = me.Disp = home + ExcalMocks.XY(m.Base(t));
      me.InvulnT = 9f; foreach (var e in foes) e.Pos = e.Disp = new V2(1500f, 860f);  // (out of its way while the game plays its frame)
      // the shake through ClipFeel.cs, by the numbers the game would use (the hit-stop is Script's)
      if (i > 0) { foreach (var v in m.Hits) if (m.Real(v.T) > was && m.Real(v.T) <= real && v.Shake > 0f) rattle.Invoke(app, new object[] { v.Shake, 0.22f }); foreach (var v in m.Slams) if (m.Real(v.T) > was && m.Real(v.T) <= real && v.Shake > 0f) rattle.Invoke(app, new object[] { v.Shake, 0.22f }); was = real; }
      Step(host); me.InvulnT = 0f; me.Flash = 0f; me.Pos = me.Disp = home + ExcalMocks.XY(m.Base(t)); me.Aim = 0f; far.Pos = far.Disp = new V2(1500f, 80f); far.FireT = 99f;
      for (int k = 0; k < foes.Count; k++) {
        var e = foes[k]; var f = m.Foes[k]; var at = f.At(t); e.Pos = e.Disp = home + ExcalMocks.XY(at); e.Hp = e.MaxHp; e.FireT = 99f; e.FrozenT = e.FrostChillT = e.IceT = e.SlowT = 0f; e.StunT = f.Stunned(t) ? 0.2f : 0f; e.Flash = 0f;
        ArenaApp.XkLifts[e.Id] = at.z; e.AirFrom = 0f; e.AirMax = 0.6f; e.AirT = at.z > 3f ? 0.3f : 0f;
        foreach (float b in f.Struck) if (t >= b && real - m.Real(b) < 0.09f) e.Flash = 0.1f;
      }
      Time.time += 1f / 60f; Time.unscaledTime += 1f / 60f; Time.deltaTime = Time.unscaledDeltaTime = 1f / 60f; Time.frameCount++;
      var lean = (V2)typeof(ArenaApp).GetField("tdLean", f2).GetValue(app); set("camZoom", zoom); set("camFocus", home + m.Look - new V2(lean.X, -lean.Y)); set("trauma", 0f);
      if (i >= from && (i - from) % every == 0) { GpuRecord(name + "-" + n++.ToString("0000"), true, frame); steps.Add(var_("EXLABEL", "0") == "1" ? t.ToString("0.00") : ""); }
      else { Graphics.Card = (a, x, y, z) => { }; frame(); Graphics.Card = null; }
      GL.Tris.Clear(); GUI.Log.Clear();
    }
    File.WriteAllLines(name + ".steps", steps); Console.Error.WriteLine("{0} frames", n); Environment.Exit(0); return true;
  }

  /// The one in the game, played by the game: the cast at 0.25 s and Fire held from the end of its draw; or (`end`) its last half second and the burst.
  static bool ExcalToday(string name, Action frame, bool end, int every, int from, int len) {
    const BindingFlags inst = BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance; var g = host.Game; ArenaApp.XkNow = null; V2 home = new V2(620f, 480f); int n = 0;
    foreach (var o in g.Players.Values.Where(p => p != me)) o.Pos = o.Disp = new V2(150f, 820f);
    me.Kit = Kit.Knight; me.Role = Role.Dps; foreach (var pl in g.Players.Values) pl.Stats = new Stats(); me.Def = Defs.Get(Role.Dps); me.Weapon = Defs.Weapon(Role.Dps, Kit.Knight, 0); me.MaxHp = me.Hp = 500f; me.Pos = me.Disp = home; me.Aim = 0f;
    foreach (var sl in me.Slots) sl.Id = AbilityId.None;
    me.Slots[Upgrades.UltSlot].Id = AbilityId.Excalibur; me.Slots[Upgrades.UltSlot].Charges = 1; me.Slots[Upgrades.UltSlot].Timer = 0f;
    var cast = typeof(Game).GetMethod("HostAbility", BindingFlags.NonPublic | BindingFlags.Instance, null, new[] { typeof(int), typeof(int), typeof(V2), typeof(bool) }, null);
    var foes = new List<Enemy>(); float[] at = end ? new[] { 96f, -28f, 104f, 26f, 46f, -78f, 40f, 82f, -36f, -34f, -44f, 30f, 176f, -8f, 236f, 10f, 52f, -140f, 40f, 146f, -120f, 6f, 150f, -92f, 158f, 90f }
      : new[] { 104f, -56f, 120f, 6f, 100f, 62f, 178f, -30f, 184f, 40f, 262f, -78f, 276f, -8f, 258f, 66f, 372f, -44f, 380f, 30f, 470f, -20f, 480f, 34f, 548f, 4f, 556f, -40f };
    for (int i = 0; i < at.Length; i += 2) { var e = (Enemy)typeof(Game).GetMethod("SpawnEnemyAt", inst).Invoke(g, new object[] { EnemyType.Grunt, home + new V2(at[i], at[i + 1]), 0f, 0, false }); e.SpawnT = 0f; e.Spawning = false; e.Pos = e.Disp = home + new V2(at[i], at[i + 1]); e.Speed = 0f; e.Hp = e.MaxHp = 1e6f; foes.Add(e); }
    var set = new Action<string, object>((k, v) => typeof(ArenaApp).GetField(k, f2).SetValue(app, v)); Input.mousePosition = new Vector3(1275f, 5f, 0f); if (len == 0) len = end ? 110 : 190; int pre = end ? 80 : 30, go = end ? -70 : 15;
    float zoom = float.Parse(Environment.GetEnvironmentVariable("EXZOOM") ?? (end ? "2.1" : "1.42"), System.Globalization.CultureInfo.InvariantCulture); V2 look = end ? new V2(40f, -52f) : new V2(262f, -46f);
    for (int i = -pre; i < len; i++) {
      if (i == go) cast.Invoke(g, new object[] { me.Id, Upgrades.UltSlot, home + new V2(300f, 0f), false });
      if (end && i == 30) me.ExcT = 0.001f;
      bool fire = !end && i > go + 30; g.State = MatchState.Fighting; me.Hp = me.MaxHp; me.InvulnT = 9f; g.Orbs.Clear(); g.Coins.Clear(); g.Loots.Clear(); foreach (var id in g.Enemies.Keys.ToList()) if (!foes.Contains(g.Enemies[id])) g.Enemies.Remove(id);
      HostInput = () => new PlayerInput { AimAt = me.Pos + new V2(300f, 0f), Fire = fire }; me.Pos = me.Disp = home; foreach (var e in foes) { e.FireT = 99f; e.Hp = e.MaxHp; }
      Step(host); me.InvulnT = 0f; me.Pos = me.Disp = home; me.Aim = 0f; foreach (var e in foes) e.Disp = e.Pos;
      Time.time += 1f / 60f; Time.unscaledTime += 1f / 60f; Time.deltaTime = Time.unscaledDeltaTime = 1f / 60f; Time.frameCount++;
      var lean = (V2)typeof(ArenaApp).GetField("tdLean", f2).GetValue(app); set("camZoom", zoom); set("camFocus", home + look - new V2(lean.X, -lean.Y)); set("trauma", 0f);
      if (i >= from && (i - from) % every == 0) GpuRecord(name + "-" + n++.ToString("0000"), true, frame);
      else { Graphics.Card = (a, x, y, z) => { }; frame(); Graphics.Card = null; }
      GL.Tris.Clear(); GUI.Log.Clear();
    }
    File.WriteAllLines(name + ".steps", Enumerable.Repeat("", n)); Console.Error.WriteLine("{0} frames", n); Environment.Exit(0); return true;
  }
}

namespace Arena
{
    /// A move of the mockup. Body: a clip of KnightMoves.cs's (h both hands, b the way the sword points: round, up; E turned about itself, 90: its edge down; the chest, the feet and the
    /// whole body), with the weapon to itself. Size: the blade, 1 as it is today. Cut: the height the held blade ends at (stuck in something). Bare: how far its hands are empty. Everything else in px from where it began: x ahead, y to its right, z up.
    public sealed class ExcalMock
    {
        public string Body;
        public float Len, Zoom = 3f;
        public V2 Look = new V2(80f, -14f);
        public Func<float, Vector3> Base = t => Vector3.zero;
        public List<Foe> Foes = new List<Foe>(); public List<Hit> Hits = new List<Hit>(); public List<Slam> Slams = new List<Slam>();
        public Func<float, float> Size = t => 1f, Cut = t => -99f, Spread = t => 4.5f; public Func<float, bool> Bare = t => false, Pierce = t => false;  // (Pierce: the point may go into the floor)
       
        public Action<ArenaApp, bool> Fx = (a, glow) => { }; public Action<ArenaApp> Floor = a => { };
        public List<Loose> Swords = new List<Loose>();
        /// A sword nobody holds, from From to To: its grip's end, the way it points, the way its flat faces; Ghost: made of light.
        public sealed class Loose { public float From, To = 99f, Size = 1f, Cut = -99f, Alpha = 1f; public Func<float, Vector3> At, Way, Under;  // (Under: who stands on it, so it's drawn before them)
            public Func<float, Vector3> Flat = t => Vector3.forward; public bool Ghost; }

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

    public static class ExcalMocks
    {
        public static V2 XY(Vector3 v) => new V2(v.x, v.y);  // (it looks along x: its right is down the screen)
        static Vector3 V(float x, float y, float z = 0f) => new Vector3(x, y, z);
        static float S(float t, float a, float b) { float u = Mathf.Clamp01((t - a) / (b - a)); return u * u * (3f - 2f * u); }
        static float L(float t, float a, float b) => Mathf.Clamp01((t - a) / (b - a));
        static string N(float f) => f.ToString("0.###", System.Globalization.CultureInfo.InvariantCulture);
        static string K(float t, params float[] v) => "," + N(t) + " " + string.Join(" ", v.Select(N));
        static ExcalMock.Hit H(float t, float x, float y, float size = 1f, float dir = 0f, float stop = 0.04f, float shake = 3f, float z = 24f) => new ExcalMock.Hit { T = t, At = V(x, y, z), Size = size, Dir = dir, Stop = stop, Shake = shake };
        static void Stand(ExcalMock m, params float[] xy) { for (int i = 0; i < xy.Length; i += 2) m.Foes.Add(new ExcalMock.Foe { Stand = V(xy[i], xy[i + 1]) }); }
        static ExcalMock.Foe Way(ExcalMock m, string s) { var f = new ExcalMock.Foe { Way = new ArenaApp.KtClip("h " + s) }; m.Foes.Add(f); return f; }

        // At the ready: across the body, its point up and to its left
        const string H0 = "11 6 27", B0 = "-30 40", R0 = "-9 9 0", F0 = "9 -7 0";
        const string Idle = "|R 0 " + R0 + "|L 0 " + F0;

        public static ExcalMock Of(string id) { var m = Make(id); m.Hits.Sort((a, b) => a.T.CompareTo(b.T)); m.Slams.Sort((a, b) => a.T.CompareTo(b.T)); m.Done(); return m; }

        /// A sweep from bearing `a` to `b` (deg, right of ahead is +) while t0 to t1: everyone in `reach` thrown the way it goes.
        static void Sweep(ExcalMock m, float t0, float t1, float a, float b, float reach, float push, float up, float big = 1f, float near = 0f)
        {
            float way = Mathf.Sign(b - a); int n = 0;
            foreach (var f in m.Foes)
            {
                Vector3 d = f.At(t0) - m.Base((t0 + t1) * 0.5f); if (d.z > 26f) continue; d.z = 0f; float r = d.magnitude; if (r > reach || r < near) continue; float g = Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg, lo = Mathf.Min(a, b), hi = Mathf.Max(a, b);
                while (g < lo) g += 360f; if (g > hi) continue; float t = Mathf.Lerp(t0, t1, (g - a) / (b - a)); Vector3 o = d / Mathf.Max(1f, r), along = V(-o.y, o.x) * way;
                m.Knock(f, t, (o * 0.55f + along * 0.8f) * push, up, 0.42f, 0.3f); m.Hits.Add(H(t, f.At(t).x - 5f * along.x, f.At(t).y - 5f * along.y, 0.9f * big, Mathf.Atan2(along.y, along.x), n++ < 3 ? 0.02f * big : 0.004f, 2.4f * big));
            }
        }

        static ExcalMock Make(string id)
        {
            ExcalMock m;
            switch (id)
            {
                // ---- The draw: Sword in the Stone. A boulder comes up with it in; two heaves, and out it comes, the boulder with it ----
                case "stone":
                    {
                        m = new ExcalMock { Len = 2.35f, Look = new V2(66f, -34f), Zoom = 3f }; const float up = 0.16f, grab = 0.44f, rip = 1.06f; Vector3 rock = V(27f, 0f);
                        m.Body = "h 0 9 0 23,.2 2 0 30,.34 10 0 34,.44 22 0 42,.52 22 0 42,.6 20 0 45,.66 22 0 41,.72 22 0 41,.82 18 0 48,.89 22 0 41,.96 22 0 40,1.03 17 0 49,1.06 17 0 50,1.11 25 0 34,1.17 18 0 52,1.25 2 0 60,1.85 1 0 60,2.25 " + H0
                            + "|b 0 90 0,.34 90 0,.44 0 -88,1.06 0 -86,1.09 0 -48,1.13 0 0,1.18 0 56,1.25 0 92,1.85 0 90,2.25 " + B0 + "|E 0 0,.4 90,1.85 90,2.2 0"
                            + "|c 0 3,.16 3,.24 9,.4 6,.5 11,.6 5,.68 11,.8 3,.9 12,1.03 1,1.11 9,1.25 -2,1.85 0,2.25 6|n 0 4,.2 -14,.34 6,.5 26,.6 0,.68 24,.82 -12,.92 28,1.05 -20,1.12 14,1.25 -14,1.85 -10,2.25 10|w 0 0,1.25 0,2.25 8"
                            + "|s .5 0,.6 3,.68 0,.82 -4,.92 0|u 0 0,.17 0,.22 6,.3 0,1.12 0,1.2 5,1.28 0|R 0 " + R0 + ",.4 -11 10 0,1.05 -13 10 0,1.2 -9 9 0,2.2 " + R0 + "|L 0 " + F0 + ",.36 10 -7 8,.46 14 -6 19,1.05 14 -6 19,1.12 16 -8 8,1.2 12 -8 0,2.2 " + F0 + "|e 1.06 0,1.08 1,1.23 1,1.3 0";
                        m.Bare = t => t < grab; m.Spread = t => Mathf.Lerp(10f, 4.5f, S(t, 0.3f, grab)); m.Cut = t => t < rip ? 16f : -99f;
                        Func<float, float> rise = t => -62f * (1f - KnOut(L(t, up, up + 0.12f)));
                        m.Swords.Add(new ExcalMock.Loose { From = up + 0.02f, To = grab, Cut = 6f, At = t => V(23f, 0f, 55f + rise(t)), Way = t => V(0f, 0f, -1f), Flat = t => V(0f, 1f) });
                        Stand(m, 88f, -30f, 96f, 22f, 78f, 66f, 142f, -58f, 150f, -6f, 146f, 46f, 200f, -28f, 206f, 20f, -58f, -52f, -66f, 46f);
                        m.Slams.Add(new ExcalMock.Slam { T = up + 0.05f, At = rock, R = 46f, Power = 0.35f, Shake = 6f, Stop = 0f }); m.Slams.Add(new ExcalMock.Slam { T = rip, At = rock, R = 120f, Shake = 13f, Stop = 0.13f });
                        foreach (var f in m.Foes) { Vector3 d = f.Stand - rock; if (d.x < 0f) continue; float t = rip + 0.01f + d.magnitude / 1300f; m.Knock(f, t, d.normalized * (78f - 0.16f * d.magnitude), 46f - 0.1f * d.magnitude, 0.55f); m.Hits.Add(H(t, f.Stand.x - 8f, f.Stand.y, 0.9f, Mathf.Atan2(d.y, d.x), 0.006f, 1.5f)); }
                        m.Fx = (app, glow) => { app.XkBoulder(rock, rise, up, rip, new[] { 0.6f, 0.82f }, glow); app.XkBeam(t => m.Base(t) + V(4f, 0f), 1.22f, 2f, 46f, glow); };
                        return m;
                    }

                // ---- The draw: Lady of the Lake. An arm out of the water holds it up; taken, the arm waves, and the water goes round with the first swing ----
                case "lake":
                    {
                        m = new ExcalMock { Len = 2.4f, Look = new V2(34f, -40f), Zoom = 2.5f }; const float grab = 0.68f, turn0 = 1.12f, turn1 = 1.46f; Vector3 pool = V(50f, 0f);
                        m.Body = "h 0 9 0 23,.3 6 0 30,.5 14 0 34,.68 23 0 37,.76 20 0 44,.86 10 0 54,.96 2 6 52,1.08 -4 14 30,1.14 12 10 27,1.2 23 0 25,1.46 24 0 25,1.6 20 -8 27,2.2 " + H0
                            + "|b 0 90 0,.44 90 0,.68 0 88,.86 0 90,.96 50 70,1.08 118 14,1.16 50 2,1.24 0 0,1.46 -10 0,1.6 -60 16,2.2 " + B0 + "|E 0 90,.88 90,1.06 0"
                            + "|y 0 0,1.02 0,1.12 34,1.46 -360,2.4 -360|w 0 0,.4 0,.68 10,.96 6,1.08 40,1.2 6,1.46 -20,1.65 -20,2.2 8|c 0 3,.3 5,.5 3,.68 5,.86 0,1.08 10,1.46 9,1.8 6,2.2 6|n 0 4,.2 12,.36 -8,.5 6,.68 20,.86 -6,1.08 8,1.3 14,1.6 14,2.2 10"
                            + "|R 0 " + R0 + ",.5 -9 9 0,.58 2 9 5,.66 -8 9 0,1.1 -10 10 0,1.2 0 12 4,1.28 10 10 0,1.36 0 11 4,1.46 -9 10 0,2.2 " + R0 + "|L 0 " + F0 + ",.44 6 -7 0,.54 16 -7 5,.62 12 -8 0,1.14 11 -8 0,1.26 -4 -10 3,1.34 -10 -8 0,1.42 2 -9 3,1.52 10 -8 0,2.2 " + F0 + "|e 1.1 0,1.13 1,1.45 1,1.52 0";
                        m.Base = t => V(26f * S(t, 0.46f, 0.68f), 0f); m.Bare = t => t < grab; m.Spread = t => Mathf.Lerp(11f, 4.5f, S(t, 0.5f, grab));
                        Func<float, float> rise = t => Mathf.Lerp(-150f, 0f, KnOut(L(t, 0.12f, 0.46f))) + 2.5f * Mathf.Sin(t * 9f);
                        m.Swords.Add(new ExcalMock.Loose { From = 0.12f, To = grab, At = t => V(50f, 0f, 27f + rise(t) + 150f * 0.35f * (1f - S(t, 0.12f, 0.46f))), Way = t => V(0.05f * Mathf.Sin(t * 7f), 0.06f * Mathf.Sin(t * 5f), 1f), Flat = t => V(0f, 1f) });
                        for (int i = 0; i < 9; i++) { float g = (i * 40f + 14f) * Mathf.Deg2Rad, r = i % 2 == 0 ? 112f : 150f; Stand(m, 26f + Mathf.Cos(g) * r, Mathf.Sin(g) * r * 0.86f); }
                        foreach (var f in m.Foes) { Vector3 d = f.Stand - V(26f, 0f); float r = d.magnitude, t = 1.2f + (r - 60f) / 420f; m.Knock(f, t, d.normalized * 88f, 40f, 0.6f, 0.4f); m.Hits.Add(H(t, f.Stand.x - 8f * d.x / r, f.Stand.y - 8f * d.y / r, 0.6f, Mathf.Atan2(d.y, d.x), 0.004f, 1.6f)); }
                        m.Hits.Add(H(1.2f, 60f, 0f, 0.01f, 0f, 0.06f, 9f));
                        m.Floor = app => app.XkPool(pool, 54f * S(m0(), 0.02f, 0.3f) * (1f - S(m0(), 1.2f, 1.5f)), 1f);
                        m.Fx = (app, glow) => { app.XkArm(pool, t => rise(t) - 170f * S(t, 1.0f, 1.24f), t => t > grab + 0.04f ? 0.5f * Mathf.Sin((t - grab) * 25f) * S(t, 0.74f, 0.8f) : 0f, grab, glow); app.XkFlood(V(26f, 0f), 1.16f, 230f, glow); };
                        return m;
                    }

                // ---- Fire: Bigger Every Time ----
                case "grow":
                    {
                        m = new ExcalMock { Len = 3.35f, Look = new V2(262f, -46f), Zoom = 1.42f }; const float down = 2.32f;
                        m.Body = "h 0 " + H0 + ",.16 -2 14 28,.24 -2 14 28,.31 22 4 25,.37 14 -13 25,.6 0 -15 28,.76 -2 -14 28,.85 22 -3 25,.92 14 13 25,1.1 -2 14 27,1.24 0 13 26,1.32 22 0 25,1.64 23 0 25,1.76 16 0 36,1.94 -1 0 58,2.2 -2 0 59,2.27 18 0 45,2.32 25 0 19,2.75 24 0 19,3 16 4 24,3.25 " + H0
                            + "|b 0 " + B0 + ",.16 112 22,.24 118 18,.31 0 0,.37 -100 6,.6 -128 16,.76 -132 14,.85 0 0,.92 104 6,1.1 126 14,1.24 120 6,1.32 10 0,1.64 0 0,1.76 0 38,1.94 0 98,2.2 0 104,2.27 0 44,2.32 0 -4,2.75 0 -3,3 -10 18,3.25 " + B0
                            + "|E 0 0,1.64 0,1.8 90,2.75 90,3.1 0|y 0 0,.2 24,.31 -4,.4 -34,.6 -30,.76 -32,.85 4,.95 34,1.1 34,1.24 40,1.32 0,1.64 -360,3.35 -360"
                            + "|w 0 8,.2 32,.31 0,.4 -36,.6 -34,.76 -38,.85 0,.95 36,1.24 40,1.34 6,1.64 0,3.25 8|c 0 6,.2 8,.31 9,.6 7,.85 10,1.1 9,1.3 11,1.64 9,1.8 9,1.94 3,2.04 6,2.12 3,2.2 6,2.32 17,2.75 14,3.25 6"
                            + "|n 0 10,.2 4,.31 20,.6 8,.85 22,1.1 8,1.3 14,1.64 12,1.94 -20,2.2 -24,2.32 52,2.75 44,3.25 10|s 0 0,1.9 0,1.98 6,2.06 -6,2.14 5,2.22 0|u 2.2 0,2.27 6,2.32 0"
                            + "|R 0 " + R0 + ",.22 -10 10 0,.3 4 9 4,.38 12 9 0,.7 10 9 0,.84 -8 10 3,.92 -11 10 0,1.24 -10 10 0,1.32 4 11 4,1.42 12 9 0,1.52 0 11 4,1.62 -10 10 0,1.96 -11 10 0,2.06 -15 10 0,2.14 -12 10 0,2.32 -14 10 0,2.8 -13 10 0,3.2 " + R0
                            + "|L 0 " + F0 + ",.22 10 -8 0,.38 -9 -9 0,.7 -9 -9 0,.84 6 -9 4,.92 13 -8 0,1.3 12 -8 0,1.4 -4 -11 3,1.5 -11 -9 0,1.6 4 -10 3,1.7 11 -8 0,2 9 -8 0,2.22 8 -8 4,2.32 16 -9 0,2.8 15 -9 0,3.2 " + F0
                            + "|e .24 0,.26 1,.36 1,.42 0,.78 0,.8 1,.92 1,.98 0,1.26 0,1.29 1,1.62 1,1.7 0,2.22 0,2.24 1,2.32 1,2.38 0";
                        m.Size = t => 1f + 0.2f * Pop(t, 0.04f) + 0.55f * Pop(t, 0.5f) + 0.75f * Pop(t, 1.0f) + 0.9f * Pop(t, 1.8f) - 2.4f * S(t, 2.72f, 3.05f);
                        m.Base = t => V(8f * S(t, 0.24f, 0.36f) + 10f * S(t, 0.78f, 0.9f) - 6f * S(t, 1.94f, 2.1f) + 8f * S(t, 2.2f, 2.32f), 0f);
                        Stand(m, 104f, -56f, 120f, 6f, 100f, 62f, 178f, -30f, 184f, 40f, 262f, -78f, 276f, -8f, 258f, 66f, 372f, -44f, 380f, 30f, 470f, -20f, 480f, 34f, 548f, 4f, 556f, -40f);
                        Sweep(m, 0.26f, 0.36f, 80f, -80f, 205f, 14f, 14f); Sweep(m, 0.8f, 0.92f, -85f, 85f, 300f, 16f, 18f, 1.2f); Sweep(m, 1.31f, 1.6f, 20f, -340f, 430f, 26f, 26f, 1.4f);
                        for (int i = 0; i < 5; i++) m.Slams.Add(new ExcalMock.Slam { T = down + 0.018f * i, At = V(120f + 108f * i, 0f), R = i == 0 ? 76f : 58f, Power = i == 0 ? 1f : 0.55f, Shake = i == 0 ? 16f : 3f, Stop = i == 0 ? 0.14f : 0f });
                        foreach (var f in m.Foes) { Vector3 q = f.At(down); if (Mathf.Abs(q.y) > 70f || q.x < 30f) continue; float s = Mathf.Sign(q.y + 0.1f), t = down + 0.003f + q.x / 6000f; m.Knock(f, t, V(4f, s * 62f), 58f, 0.7f, 0.6f); m.Hits.Add(H(t, q.x, q.y - 6f * s, 1.2f, s * 1.4f, 0f, 2f)); }
                        return m;
                    }

                // ---- Fire, held: Hang Ten. Dropped flat, jumped on, ridden through them; kicked up into the hands for the last blow ----
                case "surf":
                    {
                        m = new ExcalMock { Len = 2.95f, Look = new V2(280f, -34f), Zoom = 1.62f }; const float on = 0.34f, off = 1.72f, got = 2.06f, down = 2.24f;
                        Func<float, Vector3> way = t => V(396f * L(t, on - 0.02f, off) + 34f * S(t, off, down), 62f * Mathf.Sin(MathX.Tau * L(t, on, off)) * 1f);
                        m.Body = "h 0 " + H0 + ",.1 6 6 44,.18 18 4 26,.24 14 0 32,.34 4 0 40,.5 2 0 36,.8 2 0 34,1.2 2 0 37,1.72 2 0 36,1.86 6 0 40,2.0 2 0 56,2.06 0 0 58,2.16 -1 0 59,2.2 18 0 45,2.24 25 0 19,2.55 24 0 19,2.88 " + H0
                            + "|b 0 " + B0 + ",.1 0 40,.18 0 -6,.24 90 0,.5 90 14,.72 90 -20,1.03 90 16,1.38 90 -18,1.72 90 10,1.9 90 0,2.02 0 60,2.06 0 88,2.16 0 104,2.2 0 44,2.24 0 -6,2.55 0 -5,2.88 " + B0 + "|E 0 0,1.9 0,2 90,2.6 90,2.8 0"
                            + "|y 0 0,.2 0,.34 -72,.6 -84,.8 -62,1.03 -58,1.3 -92,1.5 -88,1.72 -70,1.9 -20,2.04 0|r .34 0,.55 14,.8 -4,1.03 -20,1.3 -8,1.5 16,1.72 0|p 0 0|w 0 8,.3 20,1.72 20,2.06 0,2.88 8|c 0 6,.16 12,.26 4,.34 13,.5 9,.8 12,1.03 8,1.3 12,1.6 9,1.7 14,1.84 2,2.1 0,2.24 17,2.55 14,2.88 6"
                            + "|n 0 10,.16 26,.26 0,.36 16,.8 10,1.3 14,1.72 14,1.9 -4,2.14 -22,2.24 50,2.55 42,2.88 10|u 0 0,.18 0,.27 26,.34 11,.4 9,.8 9,1.03 12,1.3 9,1.7 9,1.88 40,2.04 46,2.14 34,2.24 0"
                            + "|R 0 " + R0 + ",.18 -8 8 0,.34 0 17 0,1.7 0 17 0,1.9 -8 8 0,2.24 -13 10 0,2.6 -12 10 0,2.85 " + R0 + "|L 0 " + F0 + ",.18 8 -8 0,.34 2 -17 0,1.7 2 -17 0,1.9 8 -7 2,2.24 15 -9 0,2.6 14 -9 0,2.85 " + F0 + "|e 2.14 0,2.16 1,2.24 1,2.3 0";
                        m.Base = way; m.Bare = t => t > 0.2f && t < got; m.Spread = t => t < 0.2f || t > got ? 4.5f : Mathf.Lerp(4.5f, 22f, S(t, 0.2f, 0.34f) * (1f - S(t, 1.9f, got)));
                        Func<float, V2> head = t => { Vector3 d = way(Mathf.Min(off, t + 0.03f)) - way(Mathf.Min(off, t + 0.03f) - 0.06f); d.x = Mathf.Max(d.x, 8f); return new V2(d.x, d.y).Normalized(); };
                        Func<float, float> bank = t => 0.5f * Mathf.Cos(MathX.Tau * L(t, on, off) + 1.57f);
                        m.Swords.Add(new ExcalMock.Loose { From = 0.2f, To = off, Under = way, At = t => { V2 d = head(t); float k = S(t, 0.2f, 0.32f); return way(t) + V(-92f * d.X * k + 14f * (1f - k), -92f * d.Y * k, Mathf.Lerp(26f, 7f, k)); }, Way = t => { V2 d = head(t); return V(d.X, d.Y, 0.045f + 0.3f * S(t, off - 0.08f, off)); }, Flat = t => { V2 d = head(t); float b = bank(t); return V(d.Y * b, -d.X * b, 1f); } });
                        m.Swords.Add(new ExcalMock.Loose { From = off, To = got, At = t => { float k = L(t, off, got), g = (0.3f + k * (MathX.Tau + 1.25f)); Vector3 mid = Vector3.Lerp(way(off) + V(0f, 0f, 26f), way(got) + V(0f, 0f, 176f), KnOut(k)); return mid - V(Mathf.Cos(g), 0f, Mathf.Sin(g)) * (92f * (1f - 0.1f * k)); }, Way = t => { float k = L(t, off, got), g = (0.3f + k * (MathX.Tau + 1.25f)); return V(Mathf.Cos(g), 0f, Mathf.Sin(g)); }, Flat = t => V(0f, 1f) });
                        Stand(m, 142f, 40f, 150f, 78f, 196f, 58f, 206f, 14f, 258f, 6f, 282f, -44f, 306f, -82f, 340f, -50f, 366f, -18f, 566f, -26f, 574f, 20f, 612f, -4f, 520f, 40f, 526f, -58f);
                        foreach (var f in m.Foes) { if (f.Stand.x > 500f) continue; float t = on; while (t < off) { V2 d = head(t); Vector3 tip = way(t) + V(d.X, d.Y) * 78f; if (tip.x > f.Stand.x - 8f) break; t += 0.004f; } V2 h = head(t); float side = Mathf.Sign((f.Stand.y - way(t).y - h.Y * 78f) * h.X + 0.01f); m.Knock(f, t, V(30f, side * 46f), 56f, 0.7f, 0.5f); m.Hits.Add(H(t, f.Stand.x - 6f, f.Stand.y, 1f, side * 0.8f, 0.012f, 2.6f)); }
                        m.Slams.Add(new ExcalMock.Slam { T = down, At = way(down) + V(118f, 0f), R = 96f, Shake = 14f, Stop = 0.13f }); m.Throw(down, way(down) + V(118f, 0f), 96f, 60f, 52f, 0.6f);
                        m.Floor = app => app.XkTrack(way, on, off); m.Fx = (app, glow) => app.XkSpray(way, head, on, off, glow);
                        return m;
                    }

                // ---- Fire: Too Heavy. Dragged behind, heaved round, and then it's the sword that swings the knight ----
                case "heavy":
                    {
                        m = new ExcalMock { Len = 3f, Look = new V2(128f, -46f), Zoom = 1.9f }; const float down = 1.86f; Vector3 crater = V(238f, 0f);
                        m.Body = "h 0 " + H0 + ",.12 -8 8 24,.2 -13 7 21,.62 -13 7 21,.7 0 15 23,.77 20 6 26,.84 16 -11 28,.9 20 -4 27,1.24 22 0 28,1.36 12 0 44,1.5 -4 0 57,1.74 -7 0 56,1.8 16 0 46,1.86 25 0 20,1.96 24 0 22,2.1 22 0 24,2.24 23 0 20,2.6 20 2 22,2.95 " + H0
                            + "|b 0 " + B0 + ",.05 60 40,.12 140 10,.2 170 -8,.62 172 -8,.7 104 -6,.77 10 0,.84 -72 10,.9 -30 8,1.24 0 6,1.36 0 50,1.5 0 112,1.6 0 124,1.74 0 118,1.8 0 46,1.86 0 -7,2.24 0 -6,2.6 0 -2,2.95 " + B0
                            + "|E 0 0,1.24 0,1.4 90,2.6 90,2.85 0|y 0 0,.2 26,.62 30,.7 34,.77 0,.84 -46,1.24 -406,1.36 -372,1.5 -360,3 -360|p 1.8 0,1.86 4,1.92 26,2.02 62,2.1 58,2.22 6,2.3 0|u 0 0,1.84 0,1.94 13,2.03 24,2.12 20,2.23 0"
                            + "|w 0 8,.2 36,.62 40,.7 36,.77 -4,.84 -30,1.24 -10,1.4 0,2.9 8|c 0 6,.2 9,.62 11,.74 12,.84 9,1.24 9,1.5 2,1.6 5,1.7 1,1.86 15,1.94 2,2.14 0,2.25 14,2.6 9,2.95 6|n 0 10,.12 20,.2 38,.62 44,.74 24,.84 10,1.24 -10,1.5 -26,1.62 -34,1.74 -30,1.86 44,1.96 16,2.1 10,2.25 32,2.6 16,2.95 10"
                            + "|s .84 0,.95 9,1.1 -9,1.24 0,1.5 0,1.58 7,1.66 -7,1.74 0"
                            + "|R 0 " + R0 + ",.1 -12 9 0,.18 2 8 7,.26 12 8 0,.34 -12 8 0,.42 0 8 7,.5 13 8 0,.58 -10 8 0,.68 -8 10 0,.78 -9 10 0,.9 6 11 6,1 12 9 0,1.1 -4 11 6,1.2 -10 10 0,1.5 -8 9 0,1.56 -18 9 4,1.62 -20 9 0,1.76 -12 9 0,1.86 -13 9 0,1.95 -10 6 0,2.1 -9 8 0,2.24 -12 10 0,2.9 " + R0
                            + "|L 0 " + F0 + ",.1 12 -8 0,.18 -11 -8 0,.26 0 -8 7,.34 12 -8 0,.42 -12 -8 0,.5 0 -8 7,.6 14 -8 0,.8 12 -8 0,.92 -10 -9 0,1 0 -11 6,1.12 12 -8 0,1.24 11 -8 0,1.52 8 -8 0,1.62 4 -8 5,1.7 -6 -8 0,1.78 6 -8 5,1.86 15 -9 0,1.95 -6 -6 0,2.1 -7 -7 0,2.24 13 -9 0,2.9 " + F0
                            + "|e .64 0,.67 1,1.24 1,1.32 0,1.76 0,1.78 1,1.86 1,1.92 0";
                        m.Base = t => V(98f * L(t, 0.12f, 0.64f) + 10f * S(t, 0.64f, 0.84f) - 16f * S(t, 1.5f, 1.72f) + 20f * S(t, 1.74f, 1.86f), 5f * Mathf.Sin(9f * L(t, 0.85f, 1.24f)));
                        const float lift = 1.88f, back = 2.24f; m.Bare = t => t > lift && t < back;  // (it stays in the floor; the knight goes up)
                        m.Swords.Add(new ExcalMock.Loose { From = lift, To = back, At = t => V(127f, 2f, 22f), Way = t => V(0.992f, 0f, -0.115f), Flat = t => V(0f, 1f) });
                        Stand(m, 158f, -72f, 176f, -18f, 172f, 40f, 130f, 88f, 60f, -84f, 44f, 86f, 236f, -34f, 244f, 26f, 262f, -4f, 296f, -52f, 300f, 46f, 338f, 6f);
                        Sweep(m, 0.7f, 0.84f, 100f, -100f, 208f, 18f, 24f, 1.2f); Sweep(m, 0.86f, 1.2f, 20f, -340f, 214f, 26f, 18f, 0.9f);
                        m.Slams.Add(new ExcalMock.Slam { T = down, At = crater, R = 122f, Shake = 16f, Stop = 0.14f, Line = 130f }); m.Throw(down, crater, 122f, 58f, 62f, 0.7f); m.Hits.Add(H(2.24f, 116f, 0f, 0.01f, 0f, 0.03f, 4f));
                        m.Floor = app => app.XkGash(0.2f, 0.66f); m.Fx = (app, glow) => app.XkScrape(0.18f, 0.7f, glow);
                        return m;
                    }

                // ---- The end: Round Table. Twelve more come down round them, go round once, and leave ----
                case "table":
                    {
                        m = new ExcalMock { Len = 2.75f, Look = new V2(0f, -30f), Zoom = 2f }; const float turn = 1.2f, stop = 1.72f, go = 1.92f; const float ring = 158f;
                        m.Body = "h 0 " + H0 + ",.16 6 0 50,.26 0 0 60,.98 0 0 60,1.1 -4 12 34,1.2 0 14 27,1.3 22 0 25,1.72 23 0 25,1.86 12 0 46,1.92 14 0 42,1.98 20 0 36,2.3 20 0 36,2.65 " + H0 + "|b 0 " + B0 + ",.16 -8 70,.26 0 90,.98 0 90,1.1 80 50,1.2 116 6,1.3 10 0,1.72 0 0,1.86 0 70,1.92 0 40,1.98 0 -84,2.3 0 -84,2.65 " + B0 + "|E 0 0,.2 90,1 90,1.16 0"
                            + "|y 0 0,1.1 10,1.2 36,1.72 -360,2.75 -360|w 0 8,.26 0,1.1 24,1.2 38,1.34 0,2.65 8|c 0 6,.14 10,.26 -2,.98 0,1.2 10,1.72 9,1.86 0,1.98 12,2.3 11,2.65 6|n 0 10,.14 18,.26 -14,.98 -12,1.2 10,1.72 12,1.86 -12,1.98 24,2.3 20,2.65 10|u .16 0,.22 5,.28 0,1.82 0,1.9 12,1.98 0"
                            + "|R 0 " + R0 + ",1.2 -10 10 0,1.32 4 11 5,1.44 12 9 0,1.56 0 11 5,1.7 -10 10 0,2.65 " + R0 + "|L 0 " + F0 + ",1.24 11 -8 0,1.38 -6 -11 4,1.5 -11 -9 0,1.62 4 -10 4,1.74 11 -8 0,2.65 " + F0 + "|e 1.2 0,1.24 1,1.7 1,1.78 0";
                        m.Cut = t => t > 1.95f && t < 2.4f ? 5f : -99f;
                        for (int i = 0; i < 12; i++)
                        {
                            float a = (i * 30f - 75f) * Mathf.Deg2Rad, land = 0.44f + 0.045f * i; Func<float, float> at = t => a - 3.6f * S(t, turn, stop + 0.06f), r = t => ring - 26f * S(t, turn, 1.4f) + 26f * S(t, stop, 1.84f) + 1500f * Mathf.Max(0f, t - go);
                            Func<float, float> tip = t => S(t, stop + 0.02f, go - 0.03f);  // laid over, pointing out
                            m.Swords.Add(new ExcalMock.Loose { From = land - 0.2f, To = go + 0.42f, Ghost = true, Cut = 3f, Size = 0.82f, At = t => { V2 d = V2.FromAngle(at(t)); float f = L(t, land - 0.2f, land), q = r(t) - 60f * tip(t); return V(d.X * q, d.Y * q, t < land ? Mathf.Lerp(620f, 116f, f) : Mathf.Lerp(116f + 14f * S(t, turn - 0.05f, turn + 0.1f), 32f, tip(t))); }, Way = t => { V2 d = V2.FromAngle(at(t)); float k = tip(t) * 1.5f, s = 0.32f * S(t, turn, turn + 0.12f) * (1f - S(t, stop, stop + 0.08f)); return V(d.X * Mathf.Sin(k) - d.Y * s, d.Y * Mathf.Sin(k) + d.X * s, -Mathf.Cos(k)); }, Flat = t => { V2 d = V2.FromAngle(at(t)); return tip(t) > 0.5f ? V(0f, 0f, 1f) : V(d.X, d.Y); } });
                            m.Slams.Add(new ExcalMock.Slam { T = land, At = V(Mathf.Cos(a) * ring, Mathf.Sin(a) * ring), R = 30f, Power = 0.3f, Shake = 3f, Stop = 0f });
                        }
                        for (int i = 0; i < 12; i++) { float g = (i * 30f - 62f) * Mathf.Deg2Rad, r = i % 3 == 0 ? 98f : i % 3 == 1 ? 138f : 206f; Stand(m, Mathf.Cos(g) * r, Mathf.Sin(g) * r); }
                        int k0 = 0; foreach (var f in m.Foes) { Vector3 d = f.Stand.normalized; float r = f.Stand.magnitude; if (r < 190f) { float t = turn + 0.1f + 0.03f * (k0 % 5); m.Knock(f, t, V(d.y, -d.x) * 40f, 22f, 0.34f, 0f); m.Hits.Add(H(t, f.Stand.x, f.Stand.y, 0.9f, Mathf.Atan2(-d.x, d.y), 0.01f, 2.4f)); } float u = go + Mathf.Max(0f, r - 150f) / 1500f + 0.02f; Vector3 q = f.At(u); q.z = 0f; m.Knock(f, u, q.normalized * 92f, 44f, 0.6f, 0.4f); m.Hits.Add(H(u, q.x, q.y, 1.1f, Mathf.Atan2(q.y, q.x), 0.004f, 1.5f)); k0++; }
                        m.Slams.Add(new ExcalMock.Slam { T = 1.98f, At = V(22f, 0f), R = 92f, Shake = 13f, Stop = 0.12f });
                        m.Fx = (app, glow) => { app.XkBeam(t => m.Base(t) + V(0f, 0f), 0.24f, 0.8f, 40f, glow); app.XkGhosts(glow); };
                        return m;
                    }

                // ---- The end: Give It Back. Thrown as far as it goes; the arm catches it, waves it round, and takes it down ----
                case "give":
                    {
                        m = new ExcalMock { Len = 3f, Look = new V2(238f, -36f), Zoom = 1.75f }; const float go = 0.6f, got = 1.14f, sink = 1.86f, gone = 2.12f; Vector3 pool = V(430f, 0f);
                        m.Body = "h 0 " + H0 + ",.14 -3 14 27,.24 -3 14 27,.34 20 6 25,.56 22 0 27,.6 24 0 30,.68 14 -10 38,.9 8 0 26,1.3 7 0 24,1.42 8 0 50,2 8 0 50,2.2 9 0 24|b 0 " + B0 + ",.14 116 12,.24 120 8,.34 20 0,.56 0 4,.6 0 10,.68 -40 20,.9 90 0,1.3 90 0,1.42 90 60,1.54 90 38,1.66 90 62,1.78 90 38,1.9 90 60,2.2 90 0"
                            + "|y 0 0,.14 30,.24 36,.6 -360,.72 -396,.95 -364,3 -360|w 0 8,.24 36,.4 6,.6 0,.7 -34,.95 0,3 0|c 0 6,.2 10,.5 9,.6 5,.72 8,1 4,2.05 3,2.12 8,2.3 3|n 0 10,.24 6,.6 24,.72 34,1 6,1.3 4,1.42 -6,2 -6,2.12 14,2.3 2"
                            + "|R 0 " + R0 + ",.26 -10 10 0,.36 4 11 5,.44 12 9 0,.52 2 11 5,.62 10 9 0,.8 11 9 0,1 -5 9 0|L 0 " + F0 + ",.28 11 -8 0,.4 -8 -10 4,.5 -11 -9 0,.62 -12 -8 0,.72 -15 -7 7,.92 -2 -8 2,1 5 -8 0|e .24 0,.27 1,.6 1,.66 0";
                        m.Base = t => V(18f * S(t, 0.36f, 0.66f), 0f); m.Bare = t => t > go; m.Spread = t => t < go ? 4.5f : Mathf.Lerp(4.5f, 15f, S(t, 0.68f, 0.9f));
                        Func<float, float> spin = t => 0.1f - 20.4f * L(t, go, got); Func<float, Vector3> mid = t => V(Mathf.Lerp(130f, 430f, L(t, go, got)), 0f, 34f + 44f * Mathf.Sin(MathX.Pi * L(t, go, got)) + 34f * S(t, 1.02f, got));
                        m.Swords.Add(new ExcalMock.Loose { From = go, To = got, At = t => mid(t) - V(Mathf.Cos(spin(t)), Mathf.Sin(spin(t)), 0.12f * Mathf.Sin(spin(t))) * 95f, Way = t => V(Mathf.Cos(spin(t)), Mathf.Sin(spin(t)), 0.12f * Mathf.Sin(spin(t))) });
                        Func<float, float> rise = t => -60f * (1f - KnOut(L(t, 0.86f, 1.1f))) - 230f * Mathf.Pow(L(t, sink, gone), 1.6f), wave = t => 0.55f * Mathf.Sin((t - 1.2f) * 17f) * S(t, 1.2f, 1.28f) * (1f - S(t, 1.76f, sink));
                        m.Swords.Add(new ExcalMock.Loose { From = got, To = gone, At = t => { float g = wave(t), k = 1f - S(t, got, got + 0.1f); return pool + V(44f * Mathf.Sin(g * 0.5f), 0f, 27f + rise(t)) + V(0f, 0f, 60f * k * k); }, Way = t => { float g = wave(t), k = 1f - S(t, got, got + 0.09f); return V(Mathf.Sin(g) - 0.9f * k, 0f, Mathf.Cos(g)); }, Flat = t => V(0f, 1f), Cut = 0f });
                        Stand(m, 104f, -30f, 112f, 34f, 170f, -52f, 182f, 8f, 250f, -28f, 262f, 40f);
                        foreach (var f in m.Foes) { float t = go; while (mid(t).x + 50f < f.Stand.x && t < got) t += 0.003f; float s = Mathf.Sign(f.Stand.y); m.Knock(f, t, V(44f, s * 52f), 46f, 0.6f, 0.5f); m.Hits.Add(H(t, f.Stand.x - 6f, f.Stand.y, 1.1f, s * 0.7f, 0.022f, 4f)); }
                        for (int i = 0; i < 7; i++)  // round and in with the water
                        {
                            float a = i * 0.9f + 0.4f, r = 104f + 34f * (i % 3) * 0.7f; string w = "0 " + N(430f + Mathf.Cos(a) * r) + " " + N(Mathf.Sin(a) * r) + " 0"; for (float t = 1.2f; t <= gone; t += 0.05f) { float u = L(t, 1.2f, gone), q = r * (1f - 0.72f * u * u), g = a - 4.2f * u * u; w += K(t, 430f + Mathf.Cos(g) * q, Mathf.Sin(g) * q, 0f); }
                            var f = Way(m, w); Vector3 o = f.At(gone) - pool; o.z = 0f; m.Knock(f, gone + 0.02f, o.normalized * 78f, 84f, 0.72f, 0.4f); m.Hits.Add(H(gone + 0.02f, pool.x + o.x, o.y, 0.8f, Mathf.Atan2(o.y, o.x), 0.004f, 1.5f));
                        }
                        m.Hits.Add(H(got, 430f, 0f, 0.8f, 0f, 0.05f, 4f, 70f)); m.Hits.Add(H(gone + 0.01f, 430f, 0f, 1.6f, 0f, 0.1f, 13f, 30f));
                        m.Floor = app => app.XkWhirl(pool, 150f, 0.72f, gone + 0.3f); m.Fx = (app, glow) => { if (XkT_() < gone) app.XkArm(pool, rise, wave, -1f, glow); app.XkGeyser(pool, gone, glow); app.XkSpin(mid, go, got, glow); };
                        return m;
                    }

                // ---- The end: Back in the Stone. A leap, and down to the hilt; the floor splits in a cross ----
                default:
                    {
                        m = new ExcalMock { Len = 2.9f, Look = new V2(40f, -52f), Zoom = 2.1f }; const float down = 0.82f, let = 1.62f; Vector3 at = V(46f, 0f);
                        m.Body = "h 0 " + H0 + ",.18 8 4 24,.32 12 0 40,.46 15 0 56,.7 14 0 58,.78 19 0 40,.82 21 0 24,.92 21 0 26,1 21 0 23,1.5 21 0 23,1.62 20 0 25,1.78 13 0 27,1.9 15 0 28,2.02 13 0 27,2.14 15 0 28,2.3 9 0 25|b 0 " + B0 + ",.18 -10 20,.32 0 40,.46 0 -30,.56 0 -84,1.62 0 -88,1.76 90 30,1.9 90 -30,2.02 90 30,2.14 90 -30,2.3 90 0|E 0 0,.2 90,1.6 90"
                            + "|c 0 6,.2 16,.3 0,.6 4,.82 18,1 15,1.08 18,1.5 16,1.75 3|n 0 10,.2 32,.34 -6,.6 -10,.82 44,1 34,1.08 42,1.5 38,1.75 2|w 0 8,.3 0|u 0 0,.24 0,.38 96,.5 138,.62 140,.7 112,.77 48,.82 0|p .24 0,.4 -8,.6 6,.82 0"
                            + "|R 0 " + R0 + ",.26 -10 9 0,.42 -12 7 2,.6 -4 8 9,.76 -6 9 4,.82 -13 10 0,1.5 -13 10 0,1.75 -6 9 0|L 0 " + F0 + ",.26 10 -8 0,.42 -4 -7 0,.6 8 -7 9,.76 8 -8 4,.82 9 -10 0,1.5 9 -10 0,1.75 5 -8 0|e .66 0,.68 1,.82 1,.88 0";
                        m.Base = t => V(24f * S(t, 0.24f, down) - 14f * S(t, let, 1.8f), 0f); m.Cut = t => t > 0.6f ? 5f : -99f; m.Bare = t => t > let; m.Pierce = t => t > 0.42f && t < let; m.Spread = t => t < let ? 4.5f : Mathf.Lerp(4.5f, 7f, S(t, let, 1.76f));
                        m.Swords.Add(new ExcalMock.Loose { From = let, Cut = 4f, At = t => V(24f + 21f * 1.04f, 0f, 24f * 1.04f + 10f), Way = t => V(0f, 0f, -1f), Flat = t => V(0f, 1f) });
                        Stand(m, 96f, -28f, 104f, 26f, 46f, -78f, 40f, 82f, -36f, -34f, -44f, 30f, 176f, -8f, 236f, 10f, 52f, -140f, 40f, 146f, -120f, 6f, 150f, -92f, 158f, 90f);
                        m.Slams.Add(new ExcalMock.Slam { T = down, At = at, R = 104f, Shake = 16f, Stop = 0.15f }); m.Throw(down, at, 104f, 56f, 48f, 0.6f);
                        foreach (var f in m.Foes) { Vector3 d = f.Stand - at; float r = d.magnitude; if (r < 112f || Mathf.Min(Mathf.Abs(d.x), Mathf.Abs(d.y)) > 30f) continue; float t = down + 0.02f + r / 760f; Vector3 side = Mathf.Abs(d.x) > Mathf.Abs(d.y) ? V(10f, Mathf.Sign(d.y + 0.1f) * 50f) : V(Mathf.Sign(d.x + 0.1f) * 50f, 10f); m.Knock(f, t, side, 72f, 0.75f, 0.6f); m.Hits.Add(H(t, f.Stand.x, f.Stand.y, 1.1f, Mathf.Atan2(side.y, side.x), 0.008f, 2.5f)); }
                        m.Floor = app => app.XkCross(at, down, 270f); m.Fx = (app, glow) => app.XkPillars(at, down, 270f, glow);
                        return m;
                    }
            }
        }
        static float KnOut(float u) { u = 1f - Mathf.Clamp01(u); return 1f - u * u * u; }
        static float Pop(float t, float at) { float u = Mathf.Clamp01((t - at) / 0.16f); return u >= 1f ? 1f : KnOut(u) + 0.22f * Mathf.Sin(MathX.Pi * u); }  // (past it, and back)
        static float m0() => ArenaApp.XkT;
        static float XkT_() => ArenaApp.XkT;
    }
}

namespace Arena
{
    public partial class ArenaApp
    {
        public static ExcalMock XkNow; public static float XkT, XkReal; public static V2 XkHome;
        public static readonly Dictionary<int, float> XkLifts = new Dictionary<int, float>();
        static readonly Rgba XkGold = new Rgba(1f, 0.78f, 0.36f), XkDark = new Rgba(0.09f, 0.1f, 0.13f), XkStone = new Rgba(0.3f, 0.32f, 0.38f), XkLite = new Rgba(0.58f, 0.61f, 0.7f), XkDustC = new Rgba(0.62f, 0.58f, 0.52f);
        static KmSet xkSet; static ExcalMock xkOf;

        static bool XkLift(Enemy e, out float z) => XkLifts.TryGetValue(e.Id, out z);

        /// Excalibur's clip while one of these plays: the guard, and the move.
        static KmSet XkSets(Player p)
        {
            if (XkNow == null || p == null || p.Weapon == null || p.Weapon.Id != WeaponId.Warhammer) return null;
            if (xkOf != XkNow) { xkOf = XkNow; xkSet = new KmSet("c 0 6|n 0 10|w 0 8|R 0 -9 9|L 0 9 -7", "!" + XkNow.Body) { Wide = 130f, Light = new Rgba(1f, 0.95f, 0.78f), Deep = new Rgba(0.85f, 0.55f, 0.16f), Rare = XkGold }; }
            return xkSet;
        }

        static bool XkMove(ref KmMove o) { if (XkNow == null) return false; o.Clip = 1; o.T = XkT; o.By = XkNow; o.Into = 0.001f; return true; }

        static Vector3 XkAt(Vector3 px) => new Vector3(XkHome.X + px.x, XkHome.Y + px.y, Mathf.Max(0.5f, px.z));

        static float XkAge(float t) => XkT < t ? -1f : XkReal - XkNow.Real(t);

        /// The game's own rings in the floor, from these slams.
        void XkRipples(float life)
        {
            if (XkNow == null) return;
            grWaves.Clear();
            foreach (var s in XkNow.Slams) { float a = XkAge(s.T); if (a >= 0f && a < life && s.Power >= 0.5f) { Vector3 c = XkAt(s.At); grWaves.Add(new GrWave { At = new V2(c.x, c.y), Reach = s.R, Past = GrPast, Age = a, High = 0.5f + 0.5f * s.Power }); } }
        }

        /// ... and its crater, dust and chips; the split running on ahead.
        void XkFloor()
        {
            if (XkNow == null) return;
            XkNow.Floor(this);
            foreach (var s in XkNow.Slams)
            {
                float a = XkAge(s.T); if (a < 0f) continue; Vector3 w = XkAt(s.At); V2 c = new V2(w.x, w.y); int seed = (int)(s.T * 811f); float pw = 0.45f + 0.55f * s.Power, cool = Mathf.Clamp01(1f - (a - 0.7f) / 1f);
                HammerCrater(c, s.R, pw, a); HammerDustPuffs(s.R, c, pw, a, seed); DrawHammerChips(pw, c, a, seed);
                for (int i = 0; i < 9; i++) XkCrack(c, i * MathX.Tau / 9f + 0.3f * EfNoise(seed + i), s.R * (0.7f + 0.25f * EfNoise(seed + i * 5)) * KnUp(a / 0.09f), 4, 4.6f * pw, seed + i * 9, a, cool);
                if (s.Line > 0f) for (int i = -1; i <= 1; i++) XkCrack(c + new V2(10f, i * 5f), 0.05f * i, (s.R + s.Line) * (i == 0 ? 1f : 0.82f) * Mathf.Clamp01(a / 0.26f), 12, i == 0 ? 10f : 5f, seed + 77 + i, a, cool);
            }
        }

        void XkCrack(V2 at, float g, float len, int n, float wide, int seed, float a, float cool)
        {
            V2 was = at;
            for (int k = 1; k <= n; k++)
            {
                V2 q = at + V2.FromAngle(g + 0.16f * EfNoise(seed + k)) * (len * k / n);
                Line(was, q, wide * (1f - 0.75f * k / n), new Rgba(0.02f, 0.02f, 0.03f, 0.88f * cool)); if (a < 0.6f) Line(was, q, wide * 0.4f * (1f - 0.75f * k / n), XkGold.WithAlpha(1f - a / 0.6f));
                was = q;
            }
        }

        void XkFx(bool glow)
        {
            if (XkNow == null) return;
            XkNow.Fx(this, glow); XkShines(glow);
            foreach (var s in XkNow.Slams) { float a = XkAge(s.T); if (a < 0f || a > 1.4f) continue; Vector3 w = XkAt(s.At); V2 c = new V2(w.x, w.y); EfBegin(c, 6f); XkSlam(c, s, a, (int)(s.T * 811f), glow); EfEnd(); }
            foreach (var h in XkNow.Hits)
            {
                float a = XkAge(h.T); if (a < 0f || a > 0.6f) continue;
                Vector3 at = XkAt(h.At); oaCol = XkGold; EfBegin(new V2(at.x, at.y), at.z); OaHit(at, h.Dir, h.Size, a, (int)(h.T * 977f + h.At.y), glow); EfEnd();
            }
        }

        /// What stands up off the floor when it's struck: light, a wave, dust, slabs of it.
        void XkSlam(V2 c, ExcalMock.Slam s, float a, int seed, bool glow)
        {
            float r = s.R, u = Mathf.Clamp01(a / 0.34f), grow = KnUp(u), fade = 1f - u, k = 0.5f + 0.5f * s.Power;
            if (glow) { if (u < 1f) { EfPuff(c, 8f, r * (0.45f + 0.4f * grow), XkGold.WithAlpha(0.7f * fade * fade * k)); EfWave(c, r * grow, 22f * fade * k + 3f, XkGold.WithAlpha(0.4f * fade * k)); } }
            else
            {
                if (u < 1f) { EfWave(c, r * 1.04f * grow, (24f * fade + 4f) * k, XkGold.WithAlpha(0.8f * fade)); EfWave(c, r * grow, (10f * fade + 2f) * k, Rgba.White.WithAlpha(0.9f * fade)); if (a < 0.09f) EfPuff(c, 10f, r * 0.4f * (1f - a / 0.12f), new Rgba(1f, 0.97f, 0.88f, 0.95f)); }
                for (int i = 0; i < 14; i++) { float g = i * MathX.Tau / 14f + 0.4f * EfNoise(seed + i * 5), v = Mathf.Clamp01(a / (0.7f + 0.25f * EfNoise(seed + i))); if (v < 1f) EfPuff(c + V2.FromAngle(g) * (r * (0.3f + 0.75f * KnUp(v))), 5f + 16f * v, r * (0.11f + 0.13f * v), XkDustC.WithAlpha(0.3f * k * (1f - v))); }
                int n = (int)(8 + 8 * s.Power); for (int i = 0; i < n; i++) { float g = i * MathX.Tau / n + 0.4f * EfNoise(seed + i * 7), sp = 0.75f + 0.35f * EfNoise(seed + i * 11); XkRock(c + V2.FromAngle(g) * (r * (0.2f + 1.25f * a) * sp), (190f * a - 400f * a * a) * (0.8f + 0.35f * EfNoise(seed + i * 17)) * k, (2.8f + 2f * sp) * k, seed + i, 1f); }
            }
            if (s.Line <= 0f) return;
            for (int i = 0; i < 9; i++)  // the split: the floor bursts up along it
            {
                float x = r * 0.4f + (s.Line + r * 0.5f) * i / 8f, b = a - 0.26f * x / (s.Line + r); if (b < 0f) continue; V2 q = c + new V2(x, 7f * EfNoise(seed + i * 3)); float v = Mathf.Clamp01(b / 0.4f);
                if (glow) { if (v < 1f) EfPuff(q, 12f, 26f, XkGold.WithAlpha(0.5f * (1f - v))); continue; }
                if (v < 1f) { EfPuff(q, 8f + 22f * v, 9f + 15f * v, XkDustC.WithAlpha(0.36f * (1f - v))); for (int j = 0; j < 3; j++) { Vector3 d = new Vector3(0.35f + 0.3f * EfNoise(seed + i * 5 + j), (j - 1) * 0.45f + 0.2f * EfNoise(seed + i + j * 9), 1f).normalized, o = new Vector3(q.X, q.Y, 2f); EfBar(o + d * (8f + 34f * KnUp(v)), o + d * (22f + 48f * KnUp(v)), 4f * (1f - v), 0.4f, new Rgba(1f, 0.95f, 0.84f, 1f - v), XkGold.WithAlpha(1f - v)); } }
                for (int j = -1; j <= 1; j += 2) XkRock(q + new V2(10f * b, j * (6f + 60f * b)), (210f * b - 430f * b * b) * (0.85f + 0.25f * EfNoise(seed + i * 13 + j)), 5.5f, seed + i * 7 + j, 1f);
            }
        }

        /// A lump of the floor in the air.
        void XkRock(V2 at, float z, float size, int seed, float alpha) { if (z < 0f || alpha <= 0f) return; EfUp(z + 3f); EfRock(at, size, seed, XkDark, XkStone, XkLite, XkGold.WithAlpha(0.35f), alpha); EfUp(); }

        // --- Excalibur itself --------------------------------------------------------------------------------------------------------

        static Vector3 xkHilt, xkTip; static bool xkIn;  // the held one, as last drawn (px)
        static WpGroup xkHiltG, xkBladeG;
        const float XkGrip = 11f, XkLong = 190f, XkRoot = 28f;
        static readonly Rgba XkHoly = new Rgba(1f, 0.96f, 0.8f), XkAqua = new Rgba(0.32f, 0.78f, 1f), XkFoam = new Rgba(0.86f, 0.97f, 1f), XkDeep = new Rgba(0.03f, 0.16f, 0.3f);

        static bool XkPierce => XkNow != null && XkNow.Pierce(XkT);

        /// KnightMoves.cs, as it places the weapon.
        static void XkSword(Vector3 hold, Vector3 tip) { xkHilt = hold; xkTip = tip; }

        /// In the hands, flat ahead: the clip has the rest. And those nobody holds.
        bool XkHold(Player p)
        {
            if (XkNow == null) return false;
            var m = XkNow; int n = 0;
            foreach (var s in m.Swords) { n++; if (XkT >= s.From && XkT < s.To) XkLoose(s, n); }
            if (!WpPose(p.Disp, 1f, "Warhammer", p)) return true;
            if (xkHiltG == null) { var b = BmModel.Get("Excalibur"); xkHiltG = new WpGroup { M = b, Name = "hilt" }; xkBladeG = new WpGroup { M = b, Name = "blade" }; }
            V2 dir = V2.FromAngle(p.Aim), o = dir * 14f; bool bare = m.Bare(XkT); xkIn = !bare; float size = m.Size(XkT), w = 1f + 0.42f * (size - 1f), sp = m.Spread(XkT), cut = m.Cut(XkT);
            if (cut > -90f)  // (stuck in something: no more of it than shows)
            {
                var c = XkSets(p).Clips[1]; float up = c.At(KtBlade + 1, XkT, 0f), z = (c.At(2, XkT, 25f) + c.At(KtUp, XkT, 0f)) * MsHeroU, s = -Mathf.Sin(up * Mathf.Deg2Rad);
                if (s > 0.2f) size = Mathf.Min(size, Mathf.Max(0.03f, ((z - cut) / s + XkGrip - XkRoot) / (XkLong - XkRoot)));
            }
            Vector3 x = new Vector3(dir.X, dir.Y, 0f), at = new Vector3(o.X, o.Y, 0f) - x * XkGrip; float tiny = bare ? 0.001f : 1f;
            wpItems.Add(new WpItem { G = xkHiltG, At = at, X = x, A = 1f, Px = tiny, Sx = 1f, Tint = Rgba.White });
            if (!bare) wpItems.Add(new WpItem { G = xkBladeG, At = at + x * (XkRoot * (1f - size)), X = x, A = 1f, Px = w, Sx = size / w, Tint = Rgba.White, Hot = new Rgba(1f, 0.97f, 0.8f, 0.12f) });
            WpArms(p.Disp + dir * (14f + sp), p.Disp + dir * (14f - sp), dir); WpDone(); return true;
        }

        void XkLoose(ExcalMock.Loose s, int n)
        {
            Vector3 at = XkRaw(s.At(XkT)), x = s.Way(XkT).normalized; float size = s.Size, full = size;
            if (s.Cut > -90f && x.z < -0.05f) size = Mathf.Min(size, ((at.z - s.Cut) / -x.z - XkRoot * full) / (XkLong - XkRoot));
            if (s.Cut > -90f && at.z + 24f * x.z < s.Cut) return;  // (all of it under)
            V2 o = new V2(at.x, at.y); if (s.Under != null) { Vector3 q = XkRaw(s.Under(XkT)); o = new V2(q.x, q.y - 4f); }
            PvFloor();
            if (!MsThingBegin(KwThings + 3000000 + n * 977 + Time.frameCount % 7 * 100003, o, 0f, 1f, XkGold, 195f, Time.frameCount, s.Ghost ? 0.82f : 1f, s.Ghost ? 0.25f : 0f, at.z)) return;
            if (BmAb("Excalibur"))
            {
                Vector3 flat = s.Flat(XkT); var b = BmBone.Along(new Vector3(at.x - o.X, o.Y - at.y, 0f), new Vector3(x.x, -x.y, x.z), new Vector3(flat.x, -flat.y, flat.z));  // (the model's y is to its left)
                if (s.Ghost) bmHot = new Rgba(1f, 0.93f, 0.62f, 0.55f);
                BmHang("hilt", b, 0f, full); if (size > 0.02f) { b.O += b.X * (XkRoot * (full - size)); BmHang("blade", b, 0f, full, size / full); }
                bmHot = default(Rgba);
            }
            MsThingEnd();
        }
        static Vector3 XkRaw(Vector3 px) => new Vector3(XkHome.X + px.x, XkHome.Y + px.y, px.z);

        /// The light off a blade, and what falls from it.
        void XkShine(Vector3 a, Vector3 b, bool glow, float k, int seed)
        {
            float len = (b - a).magnitude; if (len < 20f) return; V2 c = new V2((a.x + b.x) * 0.5f, (a.y + b.y) * 0.5f); EfBegin(c, Mathf.Max(1f, (a.z + b.z) * 0.5f));
            if (glow) { int n = Mathf.Clamp((int)(len / 34f), 2, 14); for (int i = 0; i <= n; i++) { Vector3 q = Vector3.Lerp(a, b, (i + 0.4f) / (n + 0.8f)); if (q.z > 0f) EfPuff(new V2(q.x, q.y), q.z, 24f + len * 0.02f, XkGold.WithAlpha(0.2f * k)); } }
            else for (int i = 0; i < 8; i++)
                {
                    float f = Mathf.Repeat(XkReal * 1.3f + i * 0.31f + seed * 0.13f, 1f); Vector3 q = Vector3.Lerp(a, b, 0.15f + 0.85f * Mathf.Repeat(i * 0.618f + 0.2f * EfNoise(seed + i), 1f)); q.z -= 22f * f;
                    if (q.z > 1f) EfBall(new V2(q.x + 8f * EfNoise(seed + i * 5) * f, q.y + 8f * EfNoise(seed + i * 7) * f), q.z, 1.7f * (1f - 0.6f * f), XkHoly.WithAlpha(0.9f * k * Mathf.Sin(MathX.Pi * f)), 6);
                }
            EfEnd();
        }
        void XkShines(bool glow)
        {
            if (xkIn) XkShine(xkHilt, xkTip, glow, 1f, 3);
            int n = 0; foreach (var s in XkNow.Swords) { n++; if (XkT < s.From || XkT >= s.To || s.Ghost) continue; Vector3 a = XkRaw(s.At(XkT)), x = s.Way(XkT).normalized; XkShine(a + x * 24f, a + x * XkLong, glow, 1f, n * 31); }
        }
        public void XkGhosts(bool glow)
        {
            int n = 0; foreach (var s in XkNow.Swords)
            {
                n++; if (!s.Ghost || XkT < s.From || XkT >= s.To) continue; Vector3 a = XkRaw(s.At(XkT)), x = s.Way(XkT).normalized; float dt = 0.02f;
                XkShine(a + x * 24f, a + x * (XkLong * s.Size), glow, 0.55f, n * 31);
                Vector3 b = XkRaw(s.At(Mathf.Max(s.From, XkT - dt * 2f))), v = a - b; if (v.magnitude < 6f) continue; V2 c = new V2(a.x, a.y); EfBegin(c, Mathf.Max(4f, a.z)); Vector3 mid = a + x * 70f; mid.z = Mathf.Max(mid.z, 6f);
                if (glow) EfBar(mid, mid - v * 1.6f, 16f, 2f, XkGold.WithAlpha(0.4f), XkGold.WithAlpha(0f)); else EfBar(mid, mid - v * 1.8f, 9f, 1f, XkHoly.WithAlpha(0.5f), XkGold.WithAlpha(0f)); EfEnd();
            }
        }

        // --- What each has of its own ----------------------------------------------------------------------------------------------

        /// Out of the sky, onto the blade held up to it.
        public void XkBeam(Func<float, Vector3> at, float from, float to, float wide, bool glow)
        {
            float k = Mathf.Clamp01((XkT - from) / 0.07f) * (1f - Mathf.Clamp01((XkT - to + 0.25f) / 0.25f)); if (k <= 0.01f) return; Vector3 w = XkRaw(at(XkT)); V2 c = new V2(w.x, w.y); float q = wide * (0.8f + 0.2f * k) * (1f + 0.06f * Mathf.Sin(XkReal * 40f));
            EfBegin(c, 60f); if (glow) { EfPillar(c, q * 3.4f, 900f, XkGold.WithAlpha(0.3f * k), 0.9f); EfPuff(c, 40f, 70f, XkGold.WithAlpha(0.3f * k)); } else { EfPillar(c, q * 1.5f, 900f, XkGold.WithAlpha(0.34f * k), 0.9f); EfPillar(c, q * 0.7f, 900f, XkHoly.WithAlpha(0.6f * k), 0.9f); }
            if (!glow) for (int i = 0; i < 14; i++) { float f = Mathf.Repeat(XkReal * 0.9f + i * 0.37f, 1f), g = i * 2.4f + f * 3f; V2 p = c + V2.FromAngle(g) * (q * (0.5f + 0.5f * EfNoise(i * 3))); EfBar(new Vector3(p.X, p.Y, 12f + 190f * f), new Vector3(p.X, p.Y, 26f + 190f * f), 1.8f, 0.5f, XkHoly.WithAlpha(0.8f * k * Mathf.Sin(MathX.Pi * f)), XkGold.WithAlpha(0f)); }
            EfEnd();
        }

        /// The boulder: up out of the floor, cracking with each heave, then in pieces through them.
        public void XkBoulder(Vector3 at, Func<float, float> rise, float from, float rip, float[] heaves, bool glow)
        {
            if (XkT < from) return; Vector3 w = XkAt(at); V2 c = new V2(w.x, w.y); float b = XkAge(rip); EfBegin(c, 20f);
            if (XkT <= rip || b < 0f)
            {
                float z = rise(XkT), shake = 0f; int cracks = 0; foreach (float h in heaves) { if (XkT > h - 0.06f) cracks++; shake += Mathf.Max(0f, 1f - Mathf.Abs(XkT - h) / 0.09f); }
                V2 j = new V2(2f * shake * Mathf.Sin(XkReal * 90f), 1.4f * shake * Mathf.Cos(XkReal * 77f));
                if (glow) { EfPuff(c, 34f, 20f + 10f * cracks, XkGold.WithAlpha((0.1f + 0.16f * cracks) * (0.8f + 0.2f * Mathf.Sin(XkReal * 20f)))); EfEnd(); return; }
                float[] px = { 0f, -11f, 12f, 1f, 3f, -7f, 13f }, py = { -3f, 6f, 5f, 13f, -14f, -11f, -8f }, pz = { 15f, 10f, 11f, 7f, 7f, 5f, 6f }, pr = { 19f, 13.5f, 14.5f, 12f, 12f, 10f, 11f };
                for (int i = 0; i < 7; i++) if (pz[i] + z > -4f) { EfUp(Mathf.Max(1f, pz[i] + z)); EfRock(c + j + new V2(px[i], py[i]), pr[i], 11 + i * 5, XkDark, XkStone.Mix(XkLite, 0.25f), XkLite, XkGold.WithAlpha(0.12f + 0.3f * cracks), 1f); }
                EfUp(30f); for (int i = 0; i < 4 + 4 * cracks && z > -8f; i++) { float g = i * 1.9f + 0.5f; Vector3 was = new Vector3(c.X + 4f * Mathf.Cos(g), c.Y + 4f * Mathf.Sin(g), 35f); for (int s = 1; s <= 3; s++) { Vector3 q = new Vector3(c.X + (4f + 7f * s) * Mathf.Cos(g + 0.3f * EfNoise(i * 7 + s)), c.Y + (4f + 7f * s) * Mathf.Sin(g + 0.3f * EfNoise(i * 7 + s)), 36f - 2.2f * s * s); EfBar(was, q, 1.8f, 1.4f, XkHoly.WithAlpha(0.35f + 0.3f * cracks), XkGold.WithAlpha(0.3f + 0.3f * cracks)); was = q; } }
                EfEnd(); return;
            }
            if (glow) { if (b < 0.25f) EfPuff(c, 30f, 90f * (1f - b), XkGold.WithAlpha(0.8f * (1f - b / 0.25f))); EfEnd(); return; }
            for (int i = 0; i < 44; i++)
            {
                float g = i < 34 ? 0.95f * EfNoise(i * 3 + 5) : i * 0.7f, sp = i < 34 ? 330f + 300f * Mathf.Abs(EfNoise(i * 7 + 1)) : 120f, x = sp * b * (1f - 0.35f * Mathf.Clamp01(b / 0.6f)), z = 18f + 16f * EfNoise(i * 11) + (150f + 70f * EfNoise(i * 13)) * b - 420f * b * b; if (z < 0f || b > 0.9f) continue;
                V2 q = c + V2.FromAngle(g) * (8f + x); Vector3 p = new Vector3(q.X, q.Y, z + 3f), d = new Vector3(Mathf.Cos(g), Mathf.Sin(g), 0.1f); float big = (4f + 5f * Mathf.Abs(EfNoise(i * 19))) * (i % 6 == 0 ? 1.8f : 1f);
                EfBar(p, p - d * Mathf.Min(x, 30f) * Mathf.Clamp01(1f - b * 1.5f), big * 0.8f, 0.4f, XkGold.WithAlpha(0.5f * Mathf.Clamp01(1f - b * 1.5f)), XkGold.WithAlpha(0f)); XkRock(q, z, big, i, 1f);
            }
            EfEnd();
        }

        /// A dark pool in the floor, rings running out from its middle.
        public void XkPool(Vector3 at, float r, float k)
        {
            if (r < 2f) return; Vector3 w = XkAt(at); V2 c = new V2(w.x, w.y); Circle(c, r + 2.5f, XkAqua.WithAlpha(0.5f * k), 48); Circle(c, r, XkDeep.WithAlpha(0.96f * k), 48); Circle(c, r * 0.72f, XkDeep.Mix(XkAqua, 0.16f).WithAlpha(0.8f * k), 40);
            for (int i = 0; i < 3; i++) { float f = Mathf.Repeat(XkReal * 0.9f + i / 3f, 1f); Arc(c, r * (0.15f + 0.82f * f), 2.4f * (1f - f) + 0.6f, XkFoam.WithAlpha(0.75f * k * (1f - f)), 40); }
            if (fxOn) GlowDisc(c, r * 1.8f, XkAqua, 0.24f * k);
        }

        /// The arm: a sleeve of water, a slim forearm, and a hand round the grip; let go (after `free`, over 0) it opens and waves.
        public void XkArm(Vector3 at, Func<float, float> rise, Func<float, float> wave, float free, bool glow)
        {
            float z = rise(XkT); if (z < -48f) return; Vector3 w = XkRaw(at); V2 c = new V2(w.x, w.y); float g = wave(XkT); bool open = free > 0f && XkT > free;
            Func<float, Vector3> on = h => { float k = Mathf.Clamp01((h + 10f) / 52f); return new Vector3(c.X + 44f * Mathf.Sin(g * 0.5f) * k * k, c.Y, h + z); };
            EfBegin(c, 20f); Vector3 fist = on(38f), wrist = on(30f), elbow = on(-6f);
            if (glow) { if (fist.z > 0f) EfPuff(new V2(fist.x, fist.y), Mathf.Max(3f, fist.z - 12f), 26f, XkAqua.WithAlpha(0.35f)); EfEnd(); return; }
            Rgba skin = XkAqua.Mix(XkFoam, 0.55f); 
            for (int i = 0; i < 13; i++) { float h = -6f + 3f * i; Vector3 q = on(h); if (q.z < 1f) continue; float r = Mathf.Lerp(7.2f, 4.2f, i / 12f) + 0.35f * Mathf.Sin(h * 0.7f - XkReal * 14f); EfBall(new V2(q.x, q.y), q.z, r, XkAqua.Mix(XkFoam, 0.32f + 0.02f * i).WithAlpha(0.94f), 14); }
            for (int i = 0; i < 9; i++) { float a = i * MathX.Tau / 9f + XkReal * 1.6f; Vector3 q = on(8f + 2f * Mathf.Sin(a * 2f + XkReal * 8f)), r = on(-4f); if (q.z < 2f) continue; EfBar(new Vector3(q.x + 7.4f * Mathf.Cos(a), q.y + 7.4f * Mathf.Sin(a), q.z), new Vector3(r.x + 12f * Mathf.Cos(a), r.y + 12f * Mathf.Sin(a), Mathf.Max(1f, r.z)), 4f, 6f, XkFoam.WithAlpha(0.8f), XkAqua.WithAlpha(0.25f)); }  // the sleeve, falling back
            if (fist.z > 2f)
            {
                EfBall(new V2(fist.x, fist.y), fist.z, 5.8f, skin, 14); Vector3 up = (fist - wrist).normalized, side = new Vector3(up.z, 0f, -up.x);
                if (open) for (int i = -2; i <= 2; i++) { Vector3 d = (up + side * (0.3f * i)).normalized, a = fist + d * 4f; float l = i == -2 ? 7f : 11.5f - Mathf.Abs(i) * 1.2f; EfStick(a, a + d * l, 3.4f, 2.4f, skin, XkFoam); }
                else for (int i = 0; i < 4; i++) { Vector3 q = fist + up * (4.4f - 2.9f * i); EfBall(new V2(q.x - 2.6f, q.y + 3.6f), q.z, 2.5f, skin.Mix(XkFoam, 0.4f), 9); }
            }
            for (int i = 0; i < 10; i++) { float f = Mathf.Repeat(XkReal * 1.4f + i * 0.31f, 1f); Vector3 q = on(30f - 34f * f); if (q.z > 1f) EfBall(new V2(q.x + 7f * EfNoise(i * 3), q.y + 8f * EfNoise(i * 5)), q.z, 1.7f, XkFoam.WithAlpha(0.9f), 6); }
            for (int i = 0; i < 12; i++) { float a = i * MathX.Tau / 12f + XkReal, h = 3f + 3f * Mathf.Sin(XkReal * 11f + i * 2f); V2 p = c + V2.FromAngle(a) * 11f; EfPuff(p, h, 5.5f, XkFoam.WithAlpha(0.4f)); }
            EfEnd();
        }

        /// The water flung round and out.
        public void XkFlood(Vector3 at, float from, float reach, bool glow)
        {
            float a = XkAge(from); if (a < 0f || a > 0.85f) return; Vector3 w = XkAt(at); V2 c = new V2(w.x, w.y); float u = Mathf.Clamp01(a / 0.55f), r = 40f + (reach - 40f) * u, fade = 1f - Mathf.Clamp01((a - 0.38f) / 0.4f), h = 44f * Mathf.Sin(MathX.Pi * Mathf.Clamp01(0.18f + 0.8f * u)) + 6f;
            EfBegin(c, 14f);
            for (int i = 0; i < 4; i++) { float q = r - 13f * i; if (q > 10f) EfWave(c, q, h * (1f - 0.2f * i), (i == 0 ? XkFoam : XkAqua.Mix(XkDeep, 0.12f * i)).WithAlpha((glow ? 0.14f : 0.72f - 0.13f * i) * fade), 56, 0f, MathX.Tau, 0.5f); }
            if (!glow) for (int i = 0; i < 64; i++)
                {
                    float g = i * MathX.Tau / 64f + 0.05f * EfNoise(i), curl = h * (0.85f + 0.22f * EfNoise(i * 3 + (int)(XkReal * 14f))); V2 d = V2.FromAngle(g), p = c + d * (r + curl * 0.42f);
                    EfPuff(p, curl, 6.5f + 2.5f * EfNoise(i * 5), XkFoam.WithAlpha(0.85f * fade)); if (i % 2 == 0) { float v = Mathf.Repeat(XkReal * 2.6f + i * 0.37f, 1f); V2 s = p + d * (24f * v); EfBall(s, Mathf.Max(1f, curl + 22f * v - 46f * v * v), 2.4f * (1f - 0.5f * v), XkFoam.WithAlpha(fade), 6); }
                }
            EfEnd();
        }

        /// The blade it rides: light left on the floor, spray thrown up on either side.
        public void XkTrack(Func<float, Vector3> way, float from, float to)
        {
            V2 was = default(V2); bool any = false; for (float t = from; t < Mathf.Min(XkT, to); t += 0.02f)
            {
                Vector3 w = XkAt(way(t)); V2 q = new V2(w.x, w.y); float a = 1f - Mathf.Clamp01((XkT - t) / 1.1f); if (any && a > 0f) { Line(was, q, 26f * a + 4f, XkGold.WithAlpha(0.3f * a)); Line(was, q, 9f * a + 2f, XkHoly.WithAlpha(0.75f * a)); } was = q; any = true;
            }
        }
        public void XkSpray(Func<float, Vector3> way, Func<float, V2> head, float from, float to, bool glow)
        {
            if (XkT < from || XkT > to + 0.5f) return;
            for (int i = 0; i < 26; i++)
            {
                float t = Mathf.Min(XkT, to) - 0.016f * i; if (t < from) break; float a = XkReal - XkNow.Real(t), v = a / 0.5f; if (v >= 1f) continue; Vector3 w = XkAt(way(t)); V2 d = head(t), s = new V2(-d.Y, d.X), c = new V2(w.x, w.y) - d * 30f; EfBegin(c, 6f);
                for (int e = -1; e <= 1; e += 2)
                {
                    V2 p = c + s * (e * (9f + 74f * KnUp(v))); float z = 3f + 150f * a - 330f * a * a; if (z < 0f) continue;
                    if (glow) { if (i % 2 == 0) EfPuff(p, z, 15f, XkGold.WithAlpha(0.32f * (1f - v))); continue; }
                    EfPuff(p, z, 7f + 9f * v, XkHoly.WithAlpha(0.5f * (1f - v))); V2 q = c + s * (e * (6f + 48f * KnUp(v))); EfBar(new Vector3(q.X, q.Y, Mathf.Max(1f, z * 0.45f)), new Vector3(p.X, p.Y, z + 5f), 7f * (1f - v), 1f, XkGold.WithAlpha(0.3f * (1f - v)), XkHoly.WithAlpha(0.4f * (1f - v)));
                }
                EfEnd();
            }
        }

        /// The floor cut open by a point dragged over it.
        static readonly List<Vector3> xkTrail = new List<Vector3>();  // where the point has been: x, y, and when
        public void XkGash(float from, float to)
        {
            if (XkT < from) xkTrail.Clear(); else if (XkT < to) xkTrail.Add(new Vector3(xkTip.x, xkTip.y, XkT));
            for (int i = 1; i < xkTrail.Count; i++) { Vector3 p = xkTrail[i - 1], q = xkTrail[i]; float a = 1f - Mathf.Clamp01((XkT - q.z) / 1.6f), n = 1.6f * EfNoise(i), o = 1.6f * EfNoise(i - 1); V2 x = new V2(p.x, p.y + o), y = new V2(q.x, q.y + n); Line(x, y, 7f, new Rgba(0.02f, 0.02f, 0.03f, 0.9f * a)); Line(x, y, 2.8f, XkGold.WithAlpha(a * a)); }
        }
        public void XkScrape(float from, float to, bool glow)
        {
            if (XkT < from || XkT > to) return; Vector3 q = xkTip; V2 c = new V2(q.x, q.y); EfBegin(c, 5f);
            if (glow) EfPuff(c, 6f, 24f, XkGold.WithAlpha(0.7f)); else { for (int i = 0; i < 16; i++) { float f = Mathf.Repeat(XkReal * 4.2f + i * 0.383f, 1f), g = 3.14f + 0.7f * EfNoise(i * 3); V2 d = V2.FromAngle(g), p = c + d * (70f * f); float z = 2f + (60f + 40f * EfNoise(i * 7)) * f - 90f * f * f; if (z > 0f) EfBar(new Vector3(p.X, p.Y, z), new Vector3(p.X - d.X * 12f, p.Y - d.Y * 12f, Mathf.Max(0.5f, z - 5f)), 2.4f * (1f - f), 0.4f, XkHoly.WithAlpha(1f - f * 0.5f), XkGold.WithAlpha(0f)); } for (int i = 0; i < 7; i++) { float f = Mathf.Repeat(XkReal * 1.9f + i * 0.29f, 1f); EfPuff(c + new V2(-14f + 6f * f, 9f * EfNoise(i * 5)), 3f + 16f * f, 6f + 12f * f, XkDustC.WithAlpha(0.34f * (1f - f))); } }
            EfEnd();
        }

        /// Thrown, turning flat: the rings it leaves.
        public void XkSpin(Func<float, Vector3> mid, float from, float to, bool glow)
        {
            if (XkT < from || XkT > to + 0.12f) return; float left = 1f - Mathf.Clamp01((XkT - to) / 0.12f); Vector3 w = XkRaw(mid(Mathf.Min(XkT, to))); V2 c = new V2(w.x, w.y); float g = 0.1f - 20.4f * (Mathf.Min(XkT, to) - from) / (to - from); EfBegin(c, w.z);
            for (int e = 0; e < 2; e++) for (int i = 0; i < 22; i++) { float a0 = g + e * MathX.Pi + 0.09f * i, a1 = a0 + 0.09f, k = (1f - i / 22f) * left; Vector3 p = w + new Vector3(Mathf.Cos(a0), Mathf.Sin(a0), 0f) * 90f, q = w + new Vector3(Mathf.Cos(a1), Mathf.Sin(a1), 0f) * 90f; if (glow) EfBar(p, q, 20f * k, 20f * k, XkGold.WithAlpha(0.3f * k), XkGold.WithAlpha(0.3f * k)); else { EfBar(p, q, 11f * k, 10f * k, XkGold.WithAlpha(0.5f * k), XkGold.WithAlpha(0.5f * k)); EfBar(p, q, 4f * k, 4f * k, XkHoly.WithAlpha(0.95f * k), XkHoly.WithAlpha(0.95f * k)); } }
            EfEnd();
        }

        /// Water turning in the floor, faster, and in.
        public void XkWhirl(Vector3 at, float reach, float from, float to)
        {
            float k = Mathf.Clamp01((XkT - from) / 0.3f) * (1f - Mathf.Clamp01((XkT - to + 0.25f) / 0.25f)); if (k <= 0.01f) return; Vector3 w = XkAt(at); V2 c = new V2(w.x, w.y); float big = Mathf.Clamp01((XkT - 1.14f) / 0.35f), r = Mathf.Lerp(46f, reach, big * big * (3f - 2f * big)) * k; XkPool(at, r, 1f);
            float turn = -3f * XkReal - 9f * Mathf.Max(0f, XkT - 1.2f) * Mathf.Max(0f, XkT - 1.2f) * 1.6f;
            for (int arm = 0; arm < 5; arm++) { V2 was = c; for (int i = 1; i <= 22; i++) { float f = i / 22f, g = turn + arm * MathX.Tau / 5f + 3.4f * f; V2 q = c + V2.FromAngle(g) * (r * f); Line(was, q, 1.5f + 5f * f * (1f - f) * 2f, (arm % 2 == 0 ? XkFoam : XkAqua).WithAlpha(0.72f * big * Mathf.Sin(MathX.Pi * Mathf.Min(1f, f + 0.12f)))); was = q; } }
        }
        public void XkGeyser(Vector3 at, float from, bool glow)
        {
            float a = XkAge(from); if (a < 0f || a > 0.95f) return; Vector3 w = XkAt(at); V2 c = new V2(w.x, w.y); float u = a / 0.95f, h = 230f * KnUp(a / 0.2f) * (1f - 0.96f * Mathf.Pow(Mathf.Clamp01((a - 0.22f) / 0.5f), 1.7f)), fade = 1f - Mathf.Clamp01((a - 0.5f) / 0.3f); EfBegin(c, 40f);
            if (glow) { EfPillar(c, 110f, h, XkAqua.WithAlpha(0.5f * fade), 0.2f); EfPuff(c, 30f, 90f, XkAqua.WithAlpha(0.4f * fade)); EfEnd(); return; }
            EfPillar(c, 92f, h, XkAqua.WithAlpha(0.75f * fade), 0.3f); EfPillar(c, 44f, h * 1.12f, XkFoam.WithAlpha(0.95f * fade), 0.4f); EfWave(c, 30f + 150f * KnUp(a / 0.5f), 34f * (1f - Mathf.Clamp01(a / 0.6f)), XkFoam.WithAlpha(0.8f * (1f - Mathf.Clamp01(a / 0.6f))));
            for (int i = 0; i < 26; i++) { float g = i * 2.4f, f = Mathf.Abs(EfNoise(i * 3)); EfPuff(c + V2.FromAngle(g) * (16f + 26f * f), h * (0.5f + 0.55f * f), 9f + 7f * u, XkFoam.WithAlpha(0.42f * fade)); }
            for (int i = 0; i < 16; i++) { float g = i * 2.4f; EfPuff(c + V2.FromAngle(g) * (2.6f * i), 5f + 6f * Mathf.Abs(EfNoise(i * 9)), 17f, XkFoam.WithAlpha(0.55f * fade)); }
            for (int i = 0; i < 18; i++) { float g = i * MathX.Tau / 18f; EfPuff(c + V2.FromAngle(g) * (38f + 60f * u + 8f * EfNoise(i * 3)), 6f + 8f * Mathf.Abs(EfNoise(i * 7)), 13f + 6f * u, XkFoam.WithAlpha(0.6f * fade)); }
            for (int i = 0; i < 54; i++) { float g = i * 2.4f, sp = 60f + 130f * Mathf.Abs(EfNoise(i * 7)), z = 20f + (330f + 150f * EfNoise(i * 3)) * a - 560f * a * a; if (z < 0f) continue; V2 p = c + V2.FromAngle(g) * (14f + sp * a); Vector3 q = new Vector3(p.X, p.Y, z); float vz = (330f + 150f * EfNoise(i * 3)) - 1120f * a; V2 d = V2.FromAngle(g) * sp; EfBar(q, q - new Vector3(d.X, d.Y, vz) * 0.045f, 5.4f, 1.2f, XkFoam.WithAlpha(0.95f), XkAqua.WithAlpha(0.1f)); }
            EfEnd();
        }

        /// The floor split four ways from the hilt, and what comes up through it.
        public void XkCross(Vector3 at, float from, float reach)
        {
            float a = XkAge(from); if (a < 0f) return; Vector3 w = XkAt(at); V2 c = new V2(w.x, w.y); float k = 1f - Mathf.Clamp01((XkT - from - 1.5f) / 0.5f);
            for (int q = 0; q < 4; q++) { V2 d = V2.FromAngle(q * MathX.Pi / 2f), s = new V2(-d.Y, d.X), was = c; float len = reach * KnUp(a / 0.34f); for (int i = 1; i <= 11; i++) { float f = i / 11f, wide = 21f * (1f - 0.86f * f) * (0.75f + 0.25f * Mathf.Sin(a * 9f)); V2 p = c + d * (len * f) + s * (4.5f * EfNoise(q * 31 + i) * (i < 11 ? 1f : 0f)); Line(was, p, wide + 9f, new Rgba(0.02f, 0.02f, 0.03f, 0.9f * k)); Line(was, p, wide, XkGold.WithAlpha(0.95f * k)); Line(was, p, wide * 0.45f, XkHoly.WithAlpha(k)); was = p; } }
            if (fxOn) GlowDisc(c, reach * 0.8f, XkGold, 0.34f * k);
        }
        public void XkPillars(Vector3 at, float from, float reach, bool glow)
        {
            float a = XkAge(from); if (a < 0f) return; Vector3 w = XkAt(at); V2 c = new V2(w.x, w.y);
            for (int q = 0; q < 4; q++) for (int i = 1; i <= 6; i++)
                {
                    float b = a - 0.055f * i; if (b < 0f || b > 0.75f) continue; float u = b / 0.75f, h = (190f - 17f * i) * KnUp(b / 0.13f), fade = 1f - u * u; V2 p = c + V2.FromAngle(q * MathX.Pi / 2f) * (reach * i / 6f); EfBegin(p, 20f);
                    if (glow) { EfPillar(p, 80f, h, XkGold.WithAlpha(0.42f * fade)); EfEnd(); continue; } EfPillar(p, 50f * (1f - 0.5f * u), h, XkGold.WithAlpha(0.62f * fade), 0.05f); EfPillar(p, 21f * (1f - 0.6f * u), h * 0.92f, XkHoly.WithAlpha(0.95f * fade), 0.05f);
                    for (int j = 0; j < 4; j++) { V2 d = V2.FromAngle(j * 1.7f + i + q); XkRock(p + d * (12f + 90f * b), (230f + 60f * EfNoise(i * 7 + j)) * b - 520f * b * b, 4.2f + 1.6f * EfNoise(j + i * 3), i * 9 + j, 1f); } EfEnd();
                }
            float r = XkAge(from); if (glow || r > 3f) return; EfBegin(c, 3f); for (int i = 0; i < 9; i++) { float g = i * MathX.Tau / 9f; XkRock(c + V2.FromAngle(g) * (15f + 3f * EfNoise(i)), 2f, 6.4f + 1.6f * EfNoise(i * 3), i + 60, 1f); } EfEnd();
        }
    }
}
