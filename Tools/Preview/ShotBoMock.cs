using System; using System.Collections.Generic; using System.IO; using System.Linq; using System.Reflection; using Arena; using UnityEngine;
// BOCLIP=<move>[+<move>...][,<every>[,<tail>]] (GPU=1 VIEW=3d; bomock.sh runs it): the Bo Staff's two stances (Docs/BoStaffRework.md) played in the real game, move after move (BoMocks below). Each
// move's hits are the game's own swings, so the flashes, shoves, stuns, throws and hit-stop are too; its body, staff, wake and effects are here. A mockup: bomock.sh compiles copies of a few game
// files that ask this one first, so the game has nothing of it. `wait:<s>` in the list holds the pose; `today` is the chain and the shove as the game has them.
static partial class Shot {
  static bool BoMockClip(string name, Action frame) {
    var env = Environment.GetEnvironmentVariable("BOCLIP"); if (env == null) return false;
    var inv = System.Globalization.CultureInfo.InvariantCulture; Func<string, string, string> var_ = (k, no) => Environment.GetEnvironmentVariable(k) ?? no;
    const BindingFlags inst = BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance; var g = host.Game; g.Bot = false;
    g.Enemies.Clear(); g.Bullets.Clear(); g.Zones.Clear(); g.Orbs.Clear(); g.Coins.Clear(); g.Loots.Clear(); g.Patches.Clear(); g.Props.Clear(); g.Minions.Clear(); g.Effects.Clear();
    g.RoomsUp = false; g.Layout = LayoutId.Open; g.LayoutAge = 5f; typeof(Game).GetField("rng", inst).SetValue(g, new System.Random(4));
    var q = env.Split(','); int every = q.Length > 1 ? int.Parse(q[1]) : 1; float tail = q.Length > 2 ? float.Parse(q[2], inv) : 0f; var list = q[0].Split('+'); bool today = q[0] == "today";
    V2 home = new V2(700f, 450f); foreach (var o in g.Players.Values.Where(p => p != me)) o.Pos = o.Disp = new V2(150f, 820f);
    me.Kit = Kit.Ninja; me.Role = Role.Tank; foreach (var pl in g.Players.Values) pl.Stats = new Stats(); me.Def = Defs.Get(Role.Tank); me.Weapon = Defs.WeaponOf(WeaponId.BoStaff); me.MaxHp = me.Hp = 500f; me.Pos = me.Disp = home; me.Aim = 0f; foreach (var sl in me.Slots) sl.Id = AbilityId.None;
    var spots = new[] { new V2(92f, -4f), new V2(124f, -50f), new V2(116f, 46f), new V2(58f, -86f), new V2(172f, 6f), new V2(-72f, 58f) }; var foes = new List<Enemy>();
    foreach (var s in spots) { var e = (Enemy)typeof(Game).GetMethod("SpawnEnemyAt", inst).Invoke(g, new object[] { EnemyType.Grunt, home + s, 0f, 0, false }); e.SpawnT = 0f; e.Spawning = false; e.Pos = e.Disp = home + s; e.Speed = 0f; e.Hp = e.MaxHp = 1e6f; foes.Add(e); }
    var far = (Enemy)typeof(Game).GetMethod("SpawnEnemyAt", inst).Invoke(g, new object[] { EnemyType.Brute, new V2(1500f, 80f), 0f, 0, false }); far.Hp = far.MaxHp = 1e6f;
    var pending = (List<Swing>)typeof(Game).GetField("pendingSwings", inst).GetValue(g); var shove = typeof(Game).GetMethod("HostBoShove", inst); var spawn = typeof(Game).GetMethod("SpawnBullet", inst);
    var set = new Action<string, object>((k, v) => typeof(ArenaApp).GetField(k, f2).SetValue(app, v)); float zoom = float.Parse(var_("BOZOOM", "2.9"), inv); Input.mousePosition = new Vector3(1275f, 5f, 0f); set("aimLine", false);
    var steps = new List<string>(); int n = 0, at = 0, shot = 0; float next = 0f, end = 1e9f; string say = ""; BoMocks.On = !today; V2 cam = home; var clock = typeof(ArenaApp).GetProperty("KtClock", f2);
    var hitAt = new float[spots.Length]; for (int k = 0; k < hitAt.Length; k++) hitAt[k] = -9f; BoMove m = null; float began = 0f; V2 o0 = home; int done = 0, shots = 0; bool last = false;
    if (!today) ArenaApp.BoStart(BoMocks.Of(list.First(x => !x.StartsWith("wait:"))).From);
    for (int i = -40; i < 4000; i++) {
      float now = (float)clock.GetValue(app), t = now - began; if (i == 0) next = now; if (now >= end - 0.001f) break; if (today && i >= 158) break;
      g.State = MatchState.Fighting; me.InvulnT = 9f; me.Hp = me.MaxHp; me.Flash = 0f; if (!today) me.FireCd = 1f; g.Orbs.Clear(); g.Coins.Clear(); g.Loots.Clear();
      foreach (var id in g.Enemies.Keys.ToList()) if (!foes.Contains(g.Enemies[id]) && g.Enemies[id] != far) g.Enemies.Remove(id);
      if (today && i == 0) { me.BoStep = 0; me.FireCd = 0f; } bool fire = today && i >= 1 && i < 62; HostInput = () => new PlayerInput { AimAt = me.Pos + new V2(240f, 0f), Fire = fire };
      if (today && i == 112) { me.ShoveCd = 0f; shove.Invoke(g, new object[] { me, me.Pos + new V2(240f, 0f) }); }
      if (!today && i >= 0 && now >= next - 0.001f) {
        if (at >= list.Length) { if (end > 1e8f) { end = now + tail; if (tail <= 0f) break; } }
        else if (list[at].StartsWith("wait:")) next = now + float.Parse(list[at++].Substring(5), inv);
        else { if (m != null) me.Pos = o0 + m.PathAt(t >= m.Dur ? m.Dur : t); m = BoMocks.Of(list[at++]); say = m.Say; began = now; t = 0f; o0 = me.Pos; done = 0; shots = 0; last = at >= list.Length || list[at].StartsWith("wait:"); next = now + (last ? m.Dur : m.Next); ArenaApp.BoPress(m, now + 1f / 60f, o0); }
      }
      if (m != null && t <= m.Dur + 0.05f) {
        me.Pos = o0 + m.PathAt(t + 1f / 60f);
        while (done < m.Hits.Count && m.Hits[done].T <= t + 0.008f) { var s = m.Hits[done++].Make(); s.Owner = me.Id; s.Delay = 0f; s.NoFx = true; s.Silent = true; s.FromWeapon = true; s.FromSet = true; s.From = m.Hits[done - 1].From != null ? o0 + m.Hits[done - 1].From.Value : me.Pos; pending.Add(s); }
        while (shots < m.Shots.Length && m.Shots[shots] <= t) { V2 from = me.Pos + new V2(new[] { 232f, 256f, 240f, 262f, 250f }[shot % 5], new[] { -34f, 16f, -6f, 38f, -24f }[shot++ % 5]), d = me.Pos - from; shots++; spawn.Invoke(g, new object[] { Defs.SmallShot, from, d.Normalized() * 330f, 0f, 3f, 5f, -1, false, 0f }); }
      }
      for (int k = 0; k < foes.Count; k++) {
        var e = foes[k]; e.FireT = 99f; if (e.Hp < e.MaxHp) hitAt[k] = now; e.Hp = e.MaxHp; V2 d = me.Pos + spots[k] - e.Pos; float l = d.Length, left = last && m != null && !m.Travels ? m.Dur - t : 9f;
        if (i < 0) { e.Pos = me.Pos + spots[k]; continue; }
        if (!today && m != null && m.Pull != null && t >= m.Pull[0] && t <= m.Pull[1]) { V2 v = e.Pos - me.Pos; float r = v.Length, to = m.Pull[2]; if (r > to) { float step = Math.Min(r - to, (r - to) * 0.13f + 1.2f), turn = -0.055f * (r - to) / 60f; e.Pos = me.Pos + V2.FromAngle(v.Angle + turn) * (r - step); } hitAt[k] = now - 0.1f; continue; }
        if (!today && m != null && m.Plow != null && t >= m.Plow[0] && t <= m.Plow[1]) { float x = me.Pos.X + m.Plow[3]; if (Math.Abs(e.Pos.Y - me.Pos.Y) < m.Plow[2] && e.Pos.X > me.Pos.X - 4f && e.Pos.X < x) { e.Pos = new V2(x + 5f * (k % 3), e.Pos.Y); hitAt[k] = now; } }
        if (left < 0.34f) { e.Pos += d * Math.Min(1f, 0.16f + 0.05f / Math.Max(0.02f, left)); e.KnockLeft = V2.Zero; }
        else if (e.AirT <= 0f && l > 1f && now - hitAt[k] > 0.3f) e.Pos += d * Math.Min(0.08f, 3.6f / l);  // (they close in again)
      }
      Step(host); me.InvulnT = 0f; me.Flash = 0f; me.Hp = me.MaxHp; me.Disp = me.Pos; me.Aim = 0f; far.Pos = far.Disp = new V2(1500f, 80f); far.FireT = 99f; foreach (var e in foes) e.Disp = e.Pos;
      Time.time += 1f / 60f; Time.unscaledTime += 1f / 60f; Time.deltaTime = Time.unscaledDeltaTime = 1f / 60f; Time.frameCount++;
      cam += (me.Disp - cam) * 0.14f; if (i < 0) cam = me.Disp; var lean = (V2)typeof(ArenaApp).GetField("tdLean", f2).GetValue(app); set("camZoom", zoom); set("camFocus", cam + new V2(44f, -34f) - new V2(lean.X, -lean.Y)); set("trauma", 0f);
      if (i >= 0 && i % every == 0) { GpuRecord(name + "-" + n++.ToString("0000"), true, frame); steps.Add(var_("BOSAY", "0") == "1" ? say + (var_("BOSAY", "0") == "1" && m != null ? "  " + t.ToString("0.00", inv) : "") : ""); }
      else { Graphics.Card = (a, x, y, z) => { }; frame(); Graphics.Card = null; }
      GL.Tris.Clear(); GUI.Log.Clear();
    }
    File.WriteAllLines(name + ".steps", steps); Console.Error.WriteLine("{0} frames", n); Environment.Exit(0); return true;
  }
}

namespace Arena
{
    public sealed class BoHit { public float T; public V2? From; public Func<Swing> Make; }

    /// One move. Staff: "time round up x y z off gap" one after another: the way it points (0 ahead, 90 to the right; up), the place between the two hands, how far the staff's middle is from there
    /// along it, and half the way between the hands (the left one in front): in the figure's units, turned with its body. World: the same on the arena, from where it was pressed.
    public sealed class BoMove
    {
        public string Id, Say, Body, Staff, World, Long, Path; public int From, To; public float Dur, Next; public bool Travels;
        public float[] Fixed, FreeR, FreeL, Pull, Plow; public float[] Shots = new float[0]; public List<float[]> Lit = new List<float[]>(); public List<BoHit> Hits = new List<BoHit>();
        public Func<float, Vector3, Vector3> Way; public Action<ArenaApp, V2, float, bool> Air; public Action<ArenaApp, V2, float> Floor;
        BoTrack path; public V2 PathAt(float t) { if (Path == null) return V2.Zero; if (path == null) path = new BoTrack(Path); return new V2(path.At(0, t), path.At(1, t)); }
    }

    public sealed class BoTrack
    {
        readonly List<float[]> k = new List<float[]>();
        public BoTrack(string s) { foreach (var q in s.Split(',')) k.Add(q.Trim().Split(' ').Where(x => x.Length > 0).Select(x => float.Parse(x, System.Globalization.CultureInfo.InvariantCulture)).ToArray()); }
        public float Last(int c) => k[k.Count - 1][c + 1];
        public float At(int c, float t)
        {
            c++; int n = k.Count; if (t <= k[0][0]) return V(0, c); if (t >= k[n - 1][0]) return V(n - 1, c); int i = 0; while (t >= k[i + 1][0]) i++;
            float h = k[i + 1][0] - k[i][0], u = (t - k[i][0]) / h, d = (V(i + 1, c) - V(i, c)) / h, a = i > 0 ? S((V(i, c) - V(i - 1, c)) / (k[i][0] - k[i - 1][0]), d) : 0f, b = i + 2 < n ? S(d, (V(i + 2, c) - V(i + 1, c)) / (k[i + 2][0] - k[i + 1][0])) : 0f, u2 = u * u, u3 = u2 * u;
            return (2f * u3 - 3f * u2 + 1f) * V(i, c) + (u3 - 2f * u2 + u) * h * a + (3f * u2 - 2f * u3) * V(i + 1, c) + (u3 - u2) * h * b;
        }
        float V(int i, int c) => c < k[i].Length ? k[i][c] : 0f;
        static float S(float a, float b) => a * b <= 0f ? 0f : 2f * a * b / (a + b);
    }

    public static class BoMocks
    {
        public static bool On; public const int River = 0, Mountain = 1;
        /// The two guards: the body, and the staff.
        public static readonly string[] Body = { "c 7|n 8|w 30|s 0|R -11 11 0|L 12 -7 0|u 0|p 0|r 0|y 0|h -6 20 30|l 14 -14 30", "c 10|n 17|w 46|s -4|R -16 9 0|L 15 -6 0|u 0|p 0|r 0|y 0|h -6 20 30|l 14 -14 30" };
        public static readonly string[] Staff = { "-34 24 13 3 26 0 11", "-5 7 5 5 23 38 12" };

        static int groups = 900000;
        static void Arc(BoMove m, float t0, float t1, float a0, float a1, float reach, float dmg, float push = 16f, float launch = 0f, float stun = 0f, bool deflect = false)
        {
            int group = ++groups; float span = Mathf.Abs(a1 - a0); int n = Mathf.Max(1, Mathf.CeilToInt(span / 40f));
            for (int i = 0; i < n; i++) { float f = (i + 0.5f) / n, a = a0 + (a1 - a0) * f; m.Hits.Add(new BoHit { T = t0 + (t1 - t0) * f, Make = () => new Swing { Aim = a * Mathf.Deg2Rad, Reach = reach, HalfArc = (span / n * 0.5f + 7f) * Mathf.Deg2Rad, Dmg = dmg, Knock = push, NoKnock = push == 0f, Launch = launch, Stun = stun, StarStun = true, Heavy = true, Sweep = group, Deflect = deflect } }); }
            m.Lit.Add(new[] { Mathf.Min(t0, t1) - 0.03f, Mathf.Max(t0, t1) + 0.05f, reach });
        }
        static void Line(BoMove m, float t, float reach, float half, float dmg, float push, float launch = 0f, float stun = 0f) { m.Hits.Add(new BoHit { T = t, Make = () => new Swing { Reach = reach, HalfWidth = half, Dmg = dmg, Knock = push, Drive = true, Launch = launch, Stun = stun, StarStun = true, Heavy = true, Thrust = true } }); m.Lit.Add(new[] { t - 0.06f, t + 0.05f, 0f }); }
        static void Ring(BoMove m, float t, float ahead, float r, float dmg, float push, float launch = 0f, float stun = 0f, V2? from = null, int group = 0) => m.Hits.Add(new BoHit { T = t, From = from, Make = () => new Swing { Circle = r, CircleAt = ahead, Dmg = dmg, Knock = push, NoKnock = push == 0f, Launch = launch, Stun = stun, StarStun = true, Heavy = true, Sweep = group } });
        static BoMove New(string id, string say, int from, int to, float dur, float next, string staff, string body) => new BoMove { Id = id, Say = say, From = from, To = to, Dur = dur, Next = next, Staff = staff, Body = body };

        /// A wheel: the staff going round in the plane of `a` and `b`, over the keys' way where `on` is 1.
        static Func<float, Vector3, Vector3> Wheel(Vector3 a, Vector3 b, Func<float, float> turn, float t0, float t1, float ease)
        {
            a = a.normalized; b = b.normalized;
            return (t, d) => { float on = Mathf.Clamp01((t - t0) / ease) * Mathf.Clamp01((t1 - t) / ease); if (on <= 0f) return d; on = on * on * (3f - 2f * on); float g = turn(t) * Mathf.Deg2Rad; Vector3 w = a * Mathf.Cos(g) + b * Mathf.Sin(g); Vector3 r = Vector3.Lerp(d, w, on); return r.sqrMagnitude < 0.02f ? w : r.normalized; };
        }

        /// `<move>-r`: the same move begun and ended in River's guard, for a Bo Staff with no stances.
        public static BoMove Of(string id)
        {
            BoMove m; if (id.EndsWith("-r")) { m = Of(id.Substring(0, id.Length - 2)); m.Id = id; m.From = m.To = River; return m; }
            switch (id)
            {
                // --- River: held in the middle, both ends -------------------------------------------------------------------------
                case "tap":  // one end across them, the other end straight after it
                    m = New(id, "Twin Tap", River, River, 0.54f, 0.48f, ".07 66 22 9 9 31 0 10,.12 24 8 16 3 29 4 9,.17 -56 -8 18 -4 24 4 9,.235 -124 -14 13 0 23 0 7,.29 -178 -2 19 2 27 -5 9,.35 -240 10 16 -5 29 -4 9,.44 -325 26 13 0 28 0 8",
                        "c .06 9,.15 5,.22 9,.30 5,.42 8|n .06 2,.15 20,.22 12,.30 22,.42 10|w .07 52,.17 -38,.22 -10,.34 44,.44 34|s .07 6,.17 -6,.30 6,.42 0|R .1 -11 11 0,.24 -8 11 0,.29 8 11 4,.35 15 10 0,.44 2 11 3|L .05 13 -8 3,.13 20 -8 0,.27 18 -8 0,.42 13 -7 0");
                    Arc(m, 0.10f, 0.175f, 66f, -60f, 122f, 9f, 8f); Arc(m, 0.26f, 0.345f, 70f, -60f, 122f, 9f, 18f); break;
                case "reap":  // down on one heel and right round, the staff along the floor: their feet go
                    m = New(id, "Ankle Reap", River, River, 0.64f, 0.56f, ".10 40 0 12 10 17 10 9,.16 14 -6 18 4 11 30 9,.38 10 -6 18 4 11 30 9,.48 -10 10 14 2 20 8 10",
                        "y .11 0,.15 -14,.38 -360|c .1 13,.38 13.5,.5 10|n .1 24,.2 20,.38 24,.5 12|w .1 46,.17 10,.38 6|s .12 6,.38 -6|R .12 -4 16 0,.18 4 23 0,.36 4 23 0,.46 -8 13 0|L .12 4 -6 0,.38 4 -6 0");
                    Arc(m, 0.15f, 0.36f, 40f, -320f, 128f, 12f, 10f, 0.3f, 0.35f); m.Air = (a, o, t, glow) => a.BoSkim(t, 0.15f, 0.40f, glow); break;
                case "mill":  // a wheel in front of it: everyone it touches is hit again and again, and small shots go back
                    m = New(id, "Water Wheel", River, River, 0.90f, 0.82f, ".08 -60 30 17 2 31 0 5,.14 -90 0 20 0 34 0 3,.68 -90 0 20 0 34 0 3,.78 -60 30 15 2 30 0 8",
                        "c .1 9,.3 7,.66 7,.8 8|n .1 12,.3 2,.66 2,.8 10|w .1 20,.3 0,.66 0|R .12 -14 12 0,.7 -14 12 0|L .1 16 -9 4,.16 19 -9 0,.7 19 -9 0");
                    m.Way = Wheel(new Vector3(0f, -1f, 0f), new Vector3(-0.72f, 0f, 0.7f), t => Mathf.Clamp01((t - 0.06f) / 0.70f) * 1440f, 0.06f, 0.78f, 0.07f); m.Long = ".06 1 1,.14 .86 1,.68 .86 1,.78 1 1";
                    for (int i = 0; i < 4; i++) Arc(m, 0.16f + 0.14f * i, 0.17f + 0.14f * i, 30f, -30f, 126f, 6f, i == 3 ? 26f : 4f, 0f, 0f, true); foreach (var l in m.Lit) l[2] = 0f; m.Shots = new[] { 0f, 0.02f, 0.14f, 0.2f, 0.3f }; m.Air = (a, o, t, glow) => a.BoMill(t, 0.10f, 0.74f, glow); break;
                case "pool":  // whirled over the head: they're drawn in, and the last turn comes down round them all
                    m = New(id, "Whirlpool", River, River, 1.16f, 1.04f, ".10 -20 12 8 4 42 0 6,.18 0 0 2 1 53 0 3,.56 0 0 2 1 53 0 3,.64 84 4 6 8 40 24 8,.70 40 -2 15 4 27 38 9,.92 30 -4 15 4 24 38 9,1.04 -10 12 13 3 25 8 10",
                        "y .62 0,.68 -20,.92 -360|c .12 9,.2 3,.54 2,.64 9,.72 11,.92 11,1.04 8|n .2 -4,.54 -8,.64 6,.74 18,.92 18|w .2 0,.54 0,.64 48,.72 6,.92 0|R .16 -10 12 0,.56 -10 12 0,.66 -8 13 0,.92 -10 14 0|L .16 11 -11 0,.56 11 -11 0,.66 12 -11 0,.92 12 -11 0|u .6 0,.68 3,.74 0");
                    m.Way = Wheel(new Vector3(1f, 0f, 0.06f), new Vector3(0f, -1f, 0.06f), t => Mathf.Clamp01((t - 0.1f) / 0.52f) * 1080f, 0.10f, 0.64f, 0.07f);
                    m.Pull = new[] { 0.18f, 0.62f, 74f }; m.Lit.Add(new[] { 0.14f, 0.62f, 0f }); Arc(m, 0.70f, 0.90f, 30f, -330f, 148f, 30f, 62f, 0f, 0.6f); m.Floor = (a, o, t) => a.BoPool(t, 0.14f, 0.70f); m.Air = (a, o, t, glow) => a.BoDraw(t, 0.14f, 0.70f, 0.76f, glow); break;
                case "tail":  // the back end up from the floor, under the chin
                    m = New(id, "Rising Tail", River, River, 0.66f, 0.56f, ".09 0 42 8 4 28 -4 11,.14 0 66 12 3 33 -6 10,.20 0 120 18 1 40 -12 9,.26 0 205 20 0 40 -14 9,.33 0 232 16 0 42 -10 9,.42 0 262 12 0 36 0 8,.54 -20 350 13 2 28 0 9",
                        "c .09 12,.15 9,.24 0,.34 2,.46 8|n .09 20,.15 14,.24 -8,.34 -10,.46 6|w .09 40,.24 -24,.34 -20|u .13 0,.23 11,.32 9,.42 0|R .12 -10 11 0,.23 8 8 12,.33 6 8 9,.43 -6 11 0|L .12 13 -7 0,.24 8 -6 5,.43 11 -7 0");
                    Line(m, 0.225f, 118f, 42f, 18f, 12f, 0.40f); m.Air = (a, o, t, glow) => a.BoRise(o + new V2(78f, 0f), t - 0.22f, glow); break;
                // --- Mountain: held at its end, all its length and weight ------------------------------------------------------------
                case "ram":  // drawn back like a cue, and the whole body behind the end of it
                    m = New(id, "Ram", Mountain, Mountain, 0.56f, 0.48f, ".09 0 3 -10 8 24 32 13,.13 0 1 -7 7 24 36 13,.18 0 -1 20 1 26 56 9,.28 0 -1 20 1 26 56 9,.42 -3 5 7 4 23 42 12",
                        "c .1 12,.18 13,.28 12.5|n .1 0,.18 42,.28 36|w .1 60,.18 -8,.28 -4|s .1 -6,.18 0|R .12 -15 9 0,.18 -21 8 0,.3 -21 8 0|L .09 11 -7 5,.17 24 -7 0,.3 24 -7 0");
                    m.Path = "0 0 0,.12 -4 0,.18 22 0,.28 22 0,.5 0 0"; Line(m, 0.17f, 178f, 26f, 18f, 46f); m.Air = (a, o, t, glow) => a.BoRam(o + new V2(22f, 0f), t - 0.155f, glow); break;
                case "long":  // round the back and let out to its end: nobody near is left standing there
                    m = New(id, "Long Sweep", Mountain, Mountain, 0.78f, 0.68f, ".12 92 6 2 12 27 40 9,.18 76 2 8 10 27 48 8,.28 10 0 17 2 26 56 8,.48 4 0 17 2 26 56 8,.60 -20 8 10 4 25 46 11",
                        "y .14 0,.20 -26,.48 -360|c .12 11,.2 8,.34 5,.48 11,.6 10.5|n .12 8,.22 2,.36 0,.5 16|w .12 66,.24 30,.34 8,.5 -14,.62 20|s .12 8,.3 -8,.5 0|u .17 0,.28 6,.38 6,.46 0|R .16 -14 11 0,.3 -6 9 7,.4 -8 10 4,.48 -15 11 0|L .16 13 -9 0,.24 10 -9 3,.34 6 -8 8,.48 15 -9 0");
                    Arc(m, 0.20f, 0.46f, 50f, -310f, 172f, 24f, 34f); m.Air = (a, o, t, glow) => a.BoPuff(game(a).Disp, t - 0.46f, 1f, glow); break;
                case "falls":  // over the head and down, and round and down again
                    m = New(id, "Double Fall", Mountain, Mountain, 0.94f, 0.84f, ".09 0 70 0 4 40 38 11,.14 0 112 -2 3 46 38 11,.20 0 -8 17 0 21 44 11,.27 0 -9 17 0 20 44 11,.36 0 -96 12 4 30 30 9,.44 0 -200 6 6 42 26 9,.50 0 -236 0 3 48 40 11,.56 0 -250 -2 2 48 42 11,.62 0 -370 18 0 18 48 11,.76 0 -370 17 0 19 46 11",
                        "c .08 7,.14 3,.2 13,.28 12,.44 5,.54 0,.62 14,.76 13|n .08 6,.14 -16,.2 38,.28 32,.44 4,.54 -24,.62 50,.76 42|w .14 10,.2 0,.44 20,.54 6,.62 0,.76 4|u .44 0,.54 11,.58 9,.62 0|R .12 -14 9 0,.22 -17 9 0,.44 -14 9 0,.53 -8 8 8,.62 -19 9 0,.78 -19 9 0|L .07 14 -7 0,.13 15 -7 6,.2 19 -7 0,.44 17 -7 0,.53 12 -7 12,.62 22 -8 0,.78 22 -8 0");
                    Line(m, 0.195f, 150f, 30f, 18f, 8f); Line(m, 0.615f, 158f, 34f, 24f, 20f, 0f, 0.7f); m.Floor = (a, o, t) => { a.BoScar(o + new V2(112f, 0f), 34f, t - 0.2f); a.BoScar(o + new V2(122f, 0f), 58f, t - 0.62f); }; m.Air = (a, o, t, glow) => { a.BoSlam(o + new V2(112f, 0f), 46f, t - 0.2f, glow); a.BoSlam(o + new V2(122f, 0f), 84f, t - 0.62f, glow); }; break;
                case "pillar":  // stood on its end, it grows as tall as a house; then it falls on them
                    m = New(id, "Heaven Pillar", Mountain, Mountain, 1.62f, 1.44f, ".12 0 60 10 4 28 44 10,.20 0 90 12 0 34 48 8,.56 0 92 11 0 36 48 8,.68 0 99 8 0 40 48 9,.84 0 -4 17 0 23 50 9,1.14 0 -4 17 0 23 50 9,1.34 -2 6 8 3 23 42 11",
                        "c .14 9,.24 11,.5 9,.66 2,.84 14,1.14 13,1.34 10|n .14 8,.24 12,.5 -4,.68 -16,.84 46,1.14 40,1.34 20|w .16 10,.26 0,1.14 0|u .6 0,.7 7,.78 5,.84 0|R .14 -12 12 0,.56 -12 12 0,.7 -12 10 5,.84 -20 10 0,1.16 -20 10 0|L .14 13 -11 0,.56 13 -11 0,.7 12 -10 7,.84 22 -10 0,1.16 22 -10 0");
                    m.Long = ".20 1 1,.50 1.35 1.7,.66 1.4 1.75,.84 2.4 2,1.10 2.4 2,1.30 1 1"; Line(m, 0.845f, 330f, 40f, 56f, 14f, 0.5f, 1f); m.Lit[0][0] = 0.68f; m.Floor = (a, o, t) => a.BoFall(o, t - 0.845f); m.Air = (a, o, t, glow) => { a.BoGrow(o + new V2(13f, 0f), t, 0.20f, 0.56f, glow); a.BoFalls(o, t - 0.845f, glow); }; break;
                case "lever":  // its end driven under the floor out there, and all its weight on this one: a slab comes up with them on it
                    m = New(id, "Lever", Mountain, Mountain, 0.98f, 0.86f, ".10 0 20 -2 6 34 34 12,.17 0 -19 16 1 30 52 11,.26 0 -20 16 1 30 52 11,.36 0 -2 14 1 15 50 11,.40 0 5 13 1 11 50 11,.66 0 4 13 1 12 50 11,.80 -3 8 8 4 21 42 12",
                        "c .1 7,.18 8,.27 5,.38 16,.66 15.5,.8 11|n .1 0,.18 26,.27 18,.38 44,.66 42|w .1 30,.18 0,.66 0|u .24 0,.30 5,.36 0|R .1 -14 10 0,.18 -18 10 0,.3 -12 11 4,.38 -14 12 0,.68 -14 12 0|L .1 12 -8 3,.17 19 -9 0,.68 19 -9 0");
                    Ring(m, 0.39f, 128f, 66f, 28f, 0f, 0.5f, 0.2f); m.Floor = (a, o, t) => a.BoPit(o + new V2(128f, 0f), t - 0.35f); m.Air = (a, o, t, glow) => a.BoSlab(o + new V2(128f, 0f), t - 0.35f, glow); break;
                // --- Alt: into Mountain -----------------------------------------------------------------------------------------------
                case "perch":  // up it, and stood on the top of it on one foot; then all the way down with it
                    m = New(id, "Perch and Fall", River, Mountain, 1.42f, 1.30f, ".10 0 60 14 0 30 34 9,.94 0 128 -2 0 48 40 10,1.02 0 -6 18 0 19 44 10,1.22 0 -6 18 0 19 44 10",
                        "c .1 9,.18 2,.4 0,.52 5,.78 6,.84 9,.9 -2,1.02 15,1.22 14|n .1 12,.2 10,.42 0,.52 4,.78 2,.86 12,.94 -24,1.02 52,1.22 46|w .1 10,.4 0,.52 -10,.78 -10,.94 0,1.22 0|u .11 0,.2 24,.34 80,.42 98,.52 88,.80 88,.89 112,.95 88,1.02 0|y .16 0,.44 -360|s .5 4,.58 -5,.68 4,.78 0"
                        + "|R .1 -8 9 0,.2 4 6 4,.44 1 2 2,.52 0 1 0,.8 0 1 0,.9 -6 7 6,1.02 -20 9 0,1.24 -20 9 0|L .1 12 -8 0,.2 2 -6 8,.44 5 -4 8,.52 7 -3 14,.8 7 -3 14,.9 6 -7 10,1.02 22 -9 0,1.24 22 -9 0|h .4 2 22 40,.52 -4 27 42,.66 -4 27 38,.8 -2 26 42|l .4 2 -22 40,.52 4 -27 42,.66 4 -27 46,.8 6 -26 42");
                    m.World = "0 0 90 20 0 34 30.4 8,.14 0 90 20 0 34 30.4 8,.2 0 90 20 0 42 22.4 7,.34 0 90 20 0 78 -13.6 6,.5 0 90 20 0 82 -17.6 8,1.4 0 90 20 0 82 -17.6 8"; m.Long = "0 1 1,.11 1 1,.17 .68 1,.82 .68 1,.90 1 1"; m.Fixed = new[] { 0.10f, 0.86f, 0.07f }; m.FreeR = new[] { 0.34f, 0.84f }; m.FreeL = new[] { 0.34f, 0.84f }; m.Path = "0 0 0,.12 0 0,.36 20 0,.80 20 0,1.02 58 0"; m.Travels = true;
                    Ring(m, 1.02f, 40f, 130f, 24f, 20f, 0f, 1f); m.Lit.Add(new[] { 0.93f, 1.06f, 0f }); m.Shots = new[] { 0.16f, 0.26f, 0.34f, 0.42f }; m.Floor = (a, o, t) => { a.BoScar(o + new V2(20f * 1.04f, 0f), 20f, t - 0.13f); a.BoScar(o + new V2(150f, 0f), 96f, t - 1.02f); }; m.Air = (a, o, t, glow) => a.BoSlam(o + new V2(150f, 0f), 132f, t - 1.02f, glow); break;
                case "kick":  // the staff planted, and it swings right round it with both feet out
                    m = New(id, "Pole Kick", River, Mountain, 1.04f, 0.92f, ".10 0 66 20 2 32 28 9,.80 0 60 8 4 30 36 10,.90 -4 16 6 5 25 38 12", "");
                    m.Body = "y .16 0,.64 -360|p .12 0,.22 74,.56 74,.68 0|u .10 0,.20 12,.56 12,.68 0|c .1 8,.2 0,.58 0,.70 12,.84 11|n .1 12,.2 0,.58 0,.72 24|w .1 10,.2 0,.72 30|R .1 -4 9 0,.18 -4 6 -2,.24 1 5 -9,.56 1 5 -9,.66 -14 9 0|L .1 12 -7 0,.18 0 -5 0,.24 1 -5 -9,.56 1 -5 -9,.66 13 -7 0";
                    m.World = "0 0 90 34 0 37 27.4 7,2 0 90 34 0 37 27.4 7"; m.Fixed = new[] { 0.10f, 0.74f, 0.07f };
                    { var k = new List<string> { "0 0 0", ".14 8 0" }; for (int i = 0; i <= 24; i++) { float u = i / 24f, g = -360f * (3f * u * u - 2f * u * u * u) * Mathf.Deg2Rad, r = Mathf.Lerp(27f, 31f, Mathf.Sin(Mathf.PI * u)); k.Add(string.Format(System.Globalization.CultureInfo.InvariantCulture, "{0:0.####} {1:0.##} {2:0.##}", 0.16f + 0.48f * u, 35.4f - r * Mathf.Cos(g), -r * Mathf.Sin(g))); } k.Add(".8 20 0"); m.Path = string.Join(",", k); }
                    { int grp = ++groups; for (int i = 0; i < 9; i++) { float u = (i + 0.5f) / 9f, g = 180f - 360f * (3f * u * u - 2f * u * u * u); m.Hits.Add(new BoHit { T = 0.16f + 0.48f * u, From = new V2(35f, 0f), Make = () => new Swing { Aim = g * Mathf.Deg2Rad, Reach = 126f, HalfArc = 30f * Mathf.Deg2Rad, Dmg = 24f, Knock = 64f, Heavy = true, Sweep = grp, Stun = 0.4f, StarStun = true } }); } }
                    m.Floor = (a, o, t) => a.BoScar(o + new V2(35f, 0f), 20f, t - 0.12f); m.Air = (a, o, t, glow) => a.BoWhirl(o + new V2(35f, 0f), t, 0.18f, 0.64f, glow); break;
                // --- Alt: back to River -----------------------------------------------------------------------------------------------
                case "gate":  // turned across its body and run into them: the whole front goes back with it
                    m = New(id, "Floodgate", Mountain, River, 0.94f, 0.82f, ".10 60 4 0 2 26 10 14,.17 88 2 -2 0 25 0 17,.23 90 0 22 0 26 0 17,.50 90 0 22 0 26 0 17,.58 120 4 18 2 30 0 9,.66 210 10 14 2 31 0 5,.78 300 26 13 2 29 0 7",
                        "c .1 11,.17 14,.26 11,.5 12.5,.62 8|n .1 0,.17 -14,.25 44,.48 38,.62 8|w .1 20,.17 0,.5 0,.64 20|s .17 0|R .1 -14 10 0,.17 -16 11 0,.24 -18 10 0,.3 8 9 5,.36 20 9 0,.42 -4 9 4,.5 -20 10 0|L .1 13 -8 0,.17 8 -9 4,.24 20 -9 0,.3 4 -9 0,.36 -14 -9 0,.42 8 -9 5,.5 21 -9 0");
                    m.Path = "0 0 0,.17 -10 0,.24 30 0,.44 104 0,.52 110 0"; m.Travels = true; m.Plow = new[] { 0.19f, 0.50f, 74f, 42f }; Line(m, 0.22f, 84f, 66f, 14f, 30f, 0f, 0.5f); m.Hits.Add(new BoHit { T = 0.47f, Make = () => new Swing { Reach = 96f, HalfWidth = 70f, Dmg = 8f, Knock = 58f, Drive = true, Heavy = true } }); m.Air = (a, o, t, glow) => a.BoGate(t, 0.18f, 0.50f, glow); m.Floor = (a, o, t) => a.BoSkid(o, o + new V2(104f, 0f), t - 0.2f); break;
                case "fly":  // let go: it goes out spinning, through them all, and comes back to the hand
                    m = New(id, "Flying Mill", Mountain, River, 1.24f, 1.12f, ".10 84 8 -4 12 28 20 9,.16 60 2 4 10 28 20 8,.22 -10 0 24 0 28 0 8,1.00 -10 20 20 2 32 0 6,1.10 -24 24 14 3 28 0 9",
                        "y 0 0|c .1 12,.22 10,.4 8,.84 6,.98 8|n .1 10,.16 4,.23 38,.36 26,.7 10,.9 2,1.02 12|w .1 66,.16 60,.23 -44,.4 -34,.7 10,.92 20|s .1 8,.23 -6,.5 0|R .16 -16 10 0,.24 -18 10 0,.46 -12 11 0|L .1 12 -8 4,.2 22 -8 0,.5 15 -8 0|h .24 24 -2 30,.36 18 -10 28,.56 4 18 26,.78 22 8 36,.98 23 6 34|l .24 -8 -16 26,.5 2 -20 28,.8 18 -10 34,.98 20 -6 33");
                    { var k = new List<string>(); for (int i = 0; i <= 30; i++) { float u = i / 30f, t = 0.2f + 0.8f * u, x = 22f + 178f * Mathf.Sin(Mathf.PI * Mathf.Pow(u, 0.86f)); k.Add(string.Format(System.Globalization.CultureInfo.InvariantCulture, "{0:0.####} {1:0.#} {2:0.#} {3:0.#} {4:0.#} 27 0 7", t, -10f - 1800f * u, 3f * Mathf.Sin(u * 30f), x, -30f * Mathf.Sin(2f * Mathf.PI * u))); } m.World = string.Join(",", k); }
                    m.Fixed = new[] { 0.20f, 1.03f, 0.035f }; m.FreeR = new[] { 0.21f, 0.98f }; m.FreeL = new[] { 0.21f, 1.0f }; m.Lit.Add(new[] { 0.16f, 1.02f, 0f });
                    { int a0 = ++groups, b0 = ++groups; for (int i = 0; i < 16; i++) { float u = (i + 0.5f) / 16f, x = 22f + 178f * Mathf.Sin(Mathf.PI * Mathf.Pow(u, 0.86f)), y = -30f * Mathf.Sin(2f * Mathf.PI * u); bool back = Mathf.Pow(u, 0.86f) > 0.5f; Ring(m, 0.2f + 0.8f * u, 0f, 62f, 14f, back ? 0f : 10f, back ? 0f : 0f, 0.3f, new V2(x * 1.04f, y * 1.04f), back ? b0 : a0); } }
                    m.Air = (a, o, t, glow) => a.BoFly(o, t, 0.2f, 1.0f, glow); break;
                default: throw new Exception("no Bo Staff move " + id);
            }
            m.Hits.Sort((x, y) => x.T.CompareTo(y.T)); return m;
        }
        static Player game(ArenaApp a) => a.BoMe;

        /// A move's keys with the guard it begins in before them and the one it ends in after.
        public static string FullBody(BoMove m)
        {
            Func<int, Dictionary<char, string>> guard = g => Body[g].Split('|').ToDictionary(x => x[0], x => x.Substring(2)); var a = guard(m.From); var b = guard(m.To); var own = m.Body.Split('|').Where(x => x.Length > 1).ToDictionary(x => x[0], x => x.Substring(1).Trim()); var all = new List<string>(); string dur = m.Dur.ToString(System.Globalization.CultureInfo.InvariantCulture);
            foreach (var c in a.Keys) { own.TryGetValue(c, out string keys); string end = b[c]; if (c == 'y' && keys != null) end = keys.Split(',').Last().Trim().Split(' ')[1]; if (keys != null && keys.StartsWith("0 ")) keys = null; all.Add(c + " 0 " + a[c] + (keys == null ? "" : "," + keys) + "," + dur + " " + end); }
            return string.Join("|", all) + "|e 0 0|B 0 0 0|E 0 0|g 0 0";
        }
        public static BoTrack FullStaff(BoMove m)
        {
            var inv = System.Globalization.CultureInfo.InvariantCulture; var b = Staff[m.To].Split(' ').Select(x => float.Parse(x, inv)).ToArray(); var last = m.Staff.Split(',').Last().Trim().Split(' ').Select(x => float.Parse(x, inv)).ToArray();
            for (int i = 0; i < 2; i++) b[i] += 360f * Mathf.Round((last[i + 1] - b[i]) / 360f); return new BoTrack("0 " + Staff[m.From] + "," + m.Staff + "," + m.Dur.ToString(inv) + " " + string.Join(" ", b.Select(x => x.ToString(inv))));
        }
    }

    public partial class ArenaApp
    {
        sealed class BoPressed { public BoMove M; public float At; public V2 O; public BoTrack Staff, World, Long; public int Slot; }
        static readonly List<BoPressed> boPressed = new List<BoPressed>(); static int boTaken = -1, boFrom;
        public Player BoMe => game.Players[game.MyId];
        public void BoPuff(V2 c, float a, float k, bool glow) => NodDust(c, a, k, glow);
        public void BoSkid(V2 a, V2 b, float t) => NodSkid(a, b, new V2(1f, 0f), t);
        const float BoHalfU = 67f / 1.04f, BoU = 1.04f;  // (half the staff, in the figure's units; px a unit)
        static readonly Rgba[] BoLight = { new Rgba(0.66f, 0.96f, 0.62f), new Rgba(1f, 0.74f, 0.3f) }, BoPale = { new Rgba(0.95f, 1f, 0.92f), new Rgba(1f, 0.96f, 0.86f) };

        /// The guard of the first move's stance, held until it's pressed.
        public static void BoStart(int stance) { boPressed.Clear(); boTaken = -1; boFrom = stance; var m = new BoMove { Id = "guard", From = stance, To = stance, Dur = 9f, Next = 9f, Staff = "1 " + BoMocks.Staff[stance], Body = "" }; BoPress(m, -50f, V2.Zero); }
        public static void BoPress(BoMove m, float at, V2 o)
        {
            var p = new BoPressed { M = m, At = at, O = o, Staff = BoMocks.FullStaff(m), World = m.World == null ? null : new BoTrack(m.World), Long = m.Long == null ? null : new BoTrack(m.Long), Slot = boPressed.Count }; boPressed.Add(p);
            NjFire[WeaponId.BoStaff] = boPressed.Select(x => (NjMove)BoMocks.FullBody(x.M)).ToArray();
        }

        /// NjBegan: the newest press is its move.
        bool BoBegan(float now, out int move, out float age) { var p = boPressed[boPressed.Count - 1]; move = p.Slot; age = Mathf.Max(0f, now - p.At); if (boTaken == p.Slot) return false; boTaken = p.Slot; return true; }

        struct BoPoseNow { public Vector3 P, X; public float Off, Gap, Len, Wide, FreeR, FreeL; }
        static float BoOn(float[] w, float t, float ease) => w == null ? 0f : KtSoft((t - w[0]) / ease) * KtSoft((w[1] - t) / ease);

        /// The staff now, in the figure's frame.
        BoPoseNow BoNow(Player p)
        {
            var b = boPressed[boPressed.Count - 1]; float t = Mathf.Max(0f, KtClock - b.At); var r = BoIn(b, t, p); const float into = 0.05f;
            if (t < into && boPressed.Count > 1) { var w = boPressed[boPressed.Count - 2]; var q = BoIn(w, KtClock - w.At, p); float u = KtSoft(t / into); r.P = Vector3.Lerp(q.P, r.P, u); r.X = Vector3.Lerp(q.X, r.X, u).normalized; r.Off = Mathf.Lerp(q.Off, r.Off, u); r.Gap = Mathf.Lerp(q.Gap, r.Gap, u); }
            return r;
        }
        BoPoseNow BoIn(BoPressed b, float t, Player p)
        {
            var s = b.Staff; var r = new BoPoseNow { X = KtWay(s.At(0, t), s.At(1, t)), P = new Vector3(s.At(2, t), s.At(3, t), s.At(4, t)), Off = s.At(5, t), Gap = s.At(6, t), Len = 1f, Wide = 1f };
            if (b.M.Way != null) r.X = b.M.Way(t, r.X);
            if (b.World != null)
            {
                var f = b.M.Fixed; float on = KtSoft((t - f[0] + f[2] * 0.5f) / f[2]) * KtSoft((f[1] + f[2] * 0.5f - t) / f[2]);
                if (on > 0f)
                {
                    var w = b.World; var v = NjOf(p).K.Now; Vector3 hips = new Vector3(0f, 0f, KtHips), at = new Vector3(w.At(2, t) - (p.Disp.X - b.O.X) / BoU, w.At(3, t) - (p.Disp.Y - b.O.Y) / BoU, w.At(4, t)), x = KtWay(w.At(0, t), w.At(1, t)); float off = w.At(5, t);
                    at = KtUnturn(v, at - hips - new Vector3(0f, 0f, v[KtUp])) + hips; x = KtUnturn(v, x); r.P = Vector3.Lerp(r.P, at, on); r.X = Vector3.Lerp(r.X, x, on); r.X = r.X.sqrMagnitude < 0.02f ? x : r.X.normalized; r.Off = Mathf.Lerp(r.Off, off, on); r.Gap = Mathf.Lerp(r.Gap, w.At(6, t), on);
                }
            }
            if (b.Long != null) { r.Len = b.Long.At(0, t); r.Wide = b.Long.At(1, t); r.Off += BoHalfU * (r.Len - 1f) * (b.M.Id == "mill" ? 0f : 1f); }
            r.FreeR = BoOn(b.M.FreeR, t, 0.07f); r.FreeL = BoOn(b.M.FreeL, t, 0.07f); return r;
        }

        bool BoHands(Player p)
        {
            if (!BoMocks.On || p.Id != game.MyId) return false; var s = BoNow(p); var v = NjOf(p).K.Now;
            figR = Vector3.Lerp(s.P - s.X * s.Gap, KtV(v, KtHand), s.FreeR); figL = Vector3.Lerp(s.P + s.X * s.Gap, KtV(v, KtLeft), s.FreeL); heroRodR = Vector3.Lerp(s.X, NjUp, s.FreeR).normalized; heroRodL = Vector3.Lerp(s.X, NjUp, s.FreeL).normalized; return true;
        }

        /// NjPlace: the staff and the hands on it.
        bool BoPlace(Player p, WpItem w, ref Vector3 at, ref Vector3 x)
        {
            if (!BoMocks.On || p.Id != game.MyId) return false; var s = BoNow(p); var v = NjOf(p).K.Now;
            if (w.Arm > 0) { at = Vector3.Lerp(s.P - s.X * s.Gap, KtV(v, KtHand), s.FreeR); x = Vector3.Lerp(s.X, NjUp, s.FreeR).normalized; }
            else if (w.Arm < 0) { at = Vector3.Lerp(s.P + s.X * s.Gap, KtV(v, KtLeft), s.FreeL); x = Vector3.Lerp(s.X, NjUp, s.FreeL).normalized; }
            else { at = s.P + s.X * s.Off; x = s.X; }
            return true;
        }
        WpItem BoGrown(Player p, WpItem w) { if (!BoMocks.On || w.G == null || w.G.Name != "BoStaff" || p.Id != game.MyId) return w; var s = BoNow(p); w.Px = s.Wide; w.Sx = s.Len / s.Wide; float lit = Mathf.Clamp01((s.Len - 1f) * 1.4f); if (lit > 0f) w.Hot = BoLight[1].WithAlpha(0.55f * lit); return w; }

        // --- The wake: both ends' own paths through the air ----------------------------------------------------------------------------
        struct BoAt { public Vector3 C, A, B; public float T, EA, EB, Reach; public int Stance; }
        readonly List<BoAt> boPath = new List<BoAt>(); const float BoLife = 0.17f;

        void BoSee(Player p, WpItem w, Vector3 at, Vector3 x)
        {
            if (!BoMocks.On || w.G == null || w.G.Name != "BoStaff" || p.Id != game.MyId) return; float now = KtClock; if (boPath.Count > 0 && boPath[boPath.Count - 1].T >= now) return;
            var b = boPressed[boPressed.Count - 1]; float len = BoNow(p).Len * BoHalfU, t = now - b.At, reach = 0f, on = 0.12f; foreach (var l in b.M.Lit) if (t >= l[0] && t <= l[1]) { on = 1f; reach = Mathf.Max(reach, l[2]); }
            var q = new BoAt { C = M3W(at), A = M3W(at + x * len), B = M3W(at - x * len), T = now, Reach = reach, Stance = t > 0.05f ? b.M.To : b.M.From };
            if (boPath.Count > 0) { var l = boPath[boPath.Count - 1]; float dt = Mathf.Max(0.004f, now - l.T); q.EA = on * Mathf.Clamp01(((q.A - l.A).magnitude / dt - 500f) / 800f); q.EB = on * Mathf.Clamp01(((q.B - l.B).magnitude / dt - 500f) / 800f); }
            boPath.Add(q); while (boPath.Count > 0 && now - boPath[0].T > BoLife) boPath.RemoveAt(0);
        }

        void BoWake(bool glow)
        {
            if (boPath.Count < 2) return; EfBegin(BoMe.Disp); const int cut = 6;
            for (int end = 0; end < 2; end++) for (int i = 1; i < boPath.Count; i++)
            {
                BoAt a = boPath[Mathf.Max(0, i - 2)], b = boPath[i - 1], c = boPath[i], d = boPath[Mathf.Min(boPath.Count - 1, i + 1)]; float e0 = end == 0 ? b.EA : b.EB, e1 = end == 0 ? c.EA : c.EB; if (e0 + e1 < 0.02f) continue;
                Func<BoAt, Vector3> tip = q => end == 0 ? q.A : q.B, inn = q => Vector3.Lerp(q.C, end == 0 ? q.A : q.B, 0.45f); Rgba body = BoLight[c.Stance], edge = BoPale[c.Stance], deep = body.Darkened(0.5f); Vector3 p0 = inn(b), p1 = tip(b); float ea = e0 * Mathf.Clamp01(1f - (KtClock - b.T) / BoLife);
                for (int k = 1; k <= cut; k++)
                {
                    float u = k / (float)cut, e = Mathf.Lerp(e0, e1, u) * Mathf.Clamp01(1f - (KtClock - Mathf.Lerp(b.T, c.T, u)) / BoLife); Vector3 cc = NodCurve(a.C, b.C, c.C, d.C, u), q1 = BoRound(tip, a, b, c, d, u, cc), q0 = Vector3.Lerp(cc, q1, 0.45f); EfSliceAt(new V2((p1.x + q1.x) * 0.5f, (p1.y + q1.y) * 0.5f));
                    Vector3 pm = Vector3.Lerp(p0, p1, 0.6f), qm = Vector3.Lerp(q0, q1, 0.6f), pe = Vector3.Lerp(p0, p1, 0.88f), qe = Vector3.Lerp(q0, q1, 0.88f);
                    if (glow) TmStrip(pm, qm, q1, p1, body.WithAlpha(0f), body.WithAlpha(0f), body.WithAlpha(0.5f * e), body.WithAlpha(0.5f * ea));
                    else
                    {
                        TmStrip(p0, q0, qm, pm, deep.WithAlpha(0f), deep.WithAlpha(0f), body.WithAlpha(0.34f * e), body.WithAlpha(0.34f * ea)); TmStrip(pm, qm, q1, p1, body.WithAlpha(0.34f * ea), body.WithAlpha(0.34f * e), body.Mix(edge, 0.4f).WithAlpha(0.8f * e), body.Mix(edge, 0.4f).WithAlpha(0.8f * ea)); TmStrip(pe, qe, q1, p1, edge.WithAlpha(0.15f * ea), edge.WithAlpha(0.15f * e), edge.WithAlpha(0.95f * e), edge.WithAlpha(0.95f * ea));
                        float far = end == 1 ? 0f : Mathf.Max(0f, c.Reach - new V2(q1.x - BoMe.Disp.X, q1.y - BoMe.Disp.Y).Length); if (far > 4f) { Vector3 pw = (p1 - p0).normalized * far, qw = (q1 - q0).normalized * far; TmStrip(p1, q1, q1 + qw, p1 + pw, body.WithAlpha(0.4f * ea), body.WithAlpha(0.4f * e), body.WithAlpha(0f), body.WithAlpha(0f)); }
                    }
                    p0 = q0; p1 = q1; ea = e;
                }
            }
            EfEnd();
        }
        /// A tip between two frames: its curve, kept as far from the staff's middle as it is (it goes a long way round in a frame).
        static Vector3 BoRound(Func<BoAt, Vector3> tip, BoAt a, BoAt b, BoAt c, BoAt d, float u, Vector3 mid) { Vector3 q = NodCurve(tip(a) - a.C, tip(b) - b.C, tip(c) - c.C, tip(d) - d.C, u); float r = Mathf.Lerp((tip(b) - b.C).magnitude, (tip(c) - c.C).magnitude, u); return mid + (q.sqrMagnitude < 1f ? q : q.normalized * r); }

        void BoMockFx(bool glow) { if (!BoMocks.On) return; BoWake(glow); foreach (var n in boPressed) { float t = KtClock - n.At; if (t >= 0f && t < n.M.Dur + 0.9f) n.M.Air?.Invoke(this, n.O, t, glow); } }
        void BoMockFloor() { if (!BoMocks.On) return; foreach (var n in boPressed) { float t = KtClock - n.At; if (t >= 0f && t < n.M.Dur + 1.2f) n.M.Floor?.Invoke(this, n.O, t); } }

        // --- What the moves throw up ------------------------------------------------------------------------------------------------------
        static readonly Rgba BoGreen = BoLight[0], BoGold = BoLight[1], BoFoam = new Rgba(0.86f, 1f, 0.9f), BoStone = new Rgba(0.42f, 0.38f, 0.33f), BoStoneDark = new Rgba(0.17f, 0.15f, 0.14f), BoStoneLite = new Rgba(0.68f, 0.62f, 0.53f), BoDust = new Rgba(0.6f, 0.55f, 0.47f);

        /// Spray off the floor behind the low staff.
        public void BoSkim(float t, float a, float b, bool glow)
        {
            if (t < a || t > b + 0.3f || glow) return; V2 o = BoMe.Disp; EfBegin(o, 4f);
            for (int i = 0; i < 26; i++) { float at = Mathf.Lerp(a, b, i / 26f), v = (t - at) / 0.32f; if (v < 0f || v >= 1f) continue; float g = (20f - 360f * KtSoft(i / 26f)) * Mathf.Deg2Rad; V2 d = V2.FromAngle(g), s = new V2(d.Y, -d.X); V2 q = o + d * (84f + 30f * EfNoise(i) + 26f * v) + s * (20f * v); EfPuff(q, 3f + 10f * v, 6f + 8f * v, BoDust.WithAlpha(0.32f * (1f - v))); if (i % 2 == 0) { Vector3 w = Nv(q + d * 6f, 3f + 60f * v * (1f - v)); EfBar(w, w - new Vector3(d.X * 7f, d.Y * 7f, 3f), 2.4f * (1f - v), 0.4f, BoFoam.WithAlpha(1f - v), BoGreen.WithAlpha(0f)); } }
            EfEnd();
        }

        /// The Water Wheel: curls of light round its plane, drops thrown off its rim.
        public void BoMill(float t, float a, float b, bool glow)
        {
            if (t < a || t > b + 0.15f) return; float on = Mathf.Clamp01((t - a) / 0.08f) * Mathf.Clamp01((b + 0.15f - t) / 0.2f); V2 o = BoMe.Disp; Vector3 c = new Vector3(o.X + 22f, o.Y, 35f), e1 = new Vector3(0f, 1f, 0f), e2 = new Vector3(-0.72f, 0f, 0.7f); EfBegin(new V2(c.x, c.y), c.z);
            for (int k = 0; k < 4; k++)
            {
                float g0 = -t * 26f + k * MathX.Tau / 4f, r = 60f - 11f * (k % 2); const int n = 14; Vector3 was = Vector3.zero;
                for (int i = 0; i <= n; i++) { float w = i / (float)n, g = g0 + 1.5f * w; Vector3 q = c + (e1 * Mathf.Cos(g) + e2 * Mathf.Sin(g)) * (r + 4f * w); q.z = Mathf.Max(2f, q.z); if (i > 0) EfBar(was, q, (glow ? 9f : 4f) * (1f - w), (glow ? 9f : 4f) * (1f - w - 1f / n), (k % 2 == 0 ? BoGreen : BoFoam).WithAlpha((glow ? 0.28f : 0.7f) * on * (1f - w)), (k % 2 == 0 ? BoGreen : BoFoam).WithAlpha((glow ? 0.28f : 0.7f) * on * (1f - w))); was = q; }
            }
            if (!glow) for (int i = 0; i < 20; i++) { float f = Mathf.Repeat(t * 3.1f + i * 0.382f, 1f), g = i * 2.4f + Mathf.Floor(t * 3.1f + i * 0.382f) * 1.3f; Vector3 d = e1 * Mathf.Cos(g) + e2 * Mathf.Sin(g), q = c + d * (62f + 40f * f) + new Vector3(0f, 0f, -14f * f * f); if (q.z > 1f) EfBar(q, q - d * 9f, 2.6f * (1f - f), 0.3f, BoFoam.WithAlpha(on * (1f - f)), BoGreen.WithAlpha(0f)); }
            EfEnd();
        }

        /// The Whirlpool: arms of light on the floor turning in to its feet.
        public void BoPool(float t, float a, float b)
        {
            if (t < a || t > b + 0.12f) return; float on = Mathf.Clamp01((t - a) / 0.14f) * Mathf.Clamp01((b + 0.12f - t) / 0.16f); V2 o = BoMe.Disp;
            for (int k = 0; k < 5; k++) { float g0 = -(t - a) * 9f + k * MathX.Tau / 5f; V2 was = V2.Zero; const int n = 18; for (int i = 0; i <= n; i++) { float w = i / (float)n, r = 32f + 150f * w, g = g0 + 2.1f * w; V2 q = o + V2.FromAngle(g) * r; if (i > 0) { float s = Mathf.Sin(MathX.Pi * w); Line(was, q, 9f * s + 1f, BoGreen.WithAlpha(0.22f * on * s)); Line(was, q, 2.6f * s + 0.4f, BoFoam.WithAlpha(0.75f * on * s)); } was = q; } }
        }
        public void BoDraw(float t, float a, float b, float hit, bool glow)
        {
            V2 o = BoMe.Disp;
            if (t > a && t < b) { float on = Mathf.Clamp01((t - a) / 0.1f) * Mathf.Clamp01((b - t) / 0.1f); EfBegin(o, 12f); for (int i = 0; i < 34; i++) { float f = Mathf.Repeat((t - a) * 2.2f + i * 0.618f, 1f), r = 176f * (1f - f) + 26f * f, g = i * 2.4f - 2.6f * f; V2 q = o + V2.FromAngle(g) * r, s = o + V2.FromAngle(g + 0.16f) * (r + 9f); float z = 5f + 26f * f * f; EfBar(Nv(q, z), Nv(s, z - 2f), glow ? 5f : 2.5f, 0.3f, (i % 3 == 0 ? BoFoam : BoGreen).WithAlpha((glow ? 0.25f : 0.85f) * on * f), BoGreen.WithAlpha(0f)); } EfEnd(); }
            float u = (t - hit) / 0.34f; if (u >= 0f && u < 1f) { float f = 1f - u; EfBegin(o, 6f); EfWave(o, 60f + 100f * NodOut(u), (glow ? 30f : 22f) * f + 2f, BoGreen.WithAlpha((glow ? 0.35f : 0.6f) * f)); if (!glow) EfWave(o, 57f + 100f * NodOut(u), 9f * f + 1f, Rgba.White.WithAlpha(0.8f * f)); EfEnd(); }
        }

        /// The Rising Tail: a fan of it going up.
        public void BoRise(V2 c, float a, bool glow)
        {
            if (a < 0f || a > 0.34f) return; float u = a / 0.34f, f = 1f - u; EfBegin(c, 20f); if (a < 0.1f) EfPuff(c, 32f, 26f * (1f - a / 0.1f), (glow ? BoGreen : Rgba.White).WithAlpha(0.7f * (1f - a / 0.1f)));
            for (int i = 0; i < 9; i++) { float y = 40f * EfNoise(i * 3 + 1), z = 14f + 74f * NodOut(u) * (0.6f + 0.4f * Mathf.Repeat(i * 0.618f, 1f)); EfBar(Nv(c + new V2(8f * EfNoise(i), y), z), Nv(c + new V2(8f * EfNoise(i), y), z - 26f * f), glow ? 5f : 2.6f, 0.3f, BoFoam.WithAlpha((glow ? 0.35f : 0.9f) * f), BoGreen.WithAlpha(0f)); } EfEnd();
        }

        /// The Ram: what its end drives ahead of it.
        public void BoRam(V2 o, float a, bool glow)
        {
            if (a < 0f || a > 0.3f) return; float u = a / 0.3f, f = 1f - u, go = NodOut(a / 0.07f); V2 tip = o + new V2(134f, 0f), c1 = tip + new V2(44f * go, 0f); EfBegin(tip, 25f); if (a < 0.13f) EfPuff(tip + new V2(12f, 0f), 25f, 34f * (1f - a / 0.16f), (glow ? BoGold : Rgba.White).WithAlpha(0.85f * (1f - a / 0.13f)));
            NodLens(Nv(o + new V2(40f, 0f), 25f), Nv(c1, 25f), (glow ? 20f : 10f) * f, BoGold.WithAlpha((glow ? 0.45f : 0.75f) * f)); if (!glow) NodLens(Nv(o + new V2(60f, 0f), 25f), Nv(c1, 25f), 4f * f, Rgba.White.WithAlpha(f));
            for (int i = 0; i < 9; i++) { float g = i * MathX.Tau / 9f; Vector3 d = new Vector3(0.75f, 0.66f * Mathf.Cos(g), 0.66f * Mathf.Sin(g)), q = Nv(tip, 25f) + d * (16f + 52f * NodOut(u)); EfBar(q, q - d * (22f * f), glow ? 5f * f : 2.6f * f, 0.3f, BoPale[1].WithAlpha((glow ? 0.4f : 0.95f) * f), BoGold.WithAlpha(0f)); }
            for (int k = 0; k < 2; k++) { float r = (18f + 17f * k) * NodOut(u) + 4f; Vector3 was = Vector3.zero; for (int i = 0; i <= 18; i++) { float g = i * MathX.Tau / 18f; Vector3 q = Nv(tip + new V2(18f - 24f * k, Mathf.Cos(g) * r), 25f + Mathf.Sin(g) * r); if (i > 0) EfBar(was, q, (glow ? 6f : 3f) * f, (glow ? 6f : 3f) * f, BoGold.WithAlpha((glow ? 0.3f : 0.85f) * f), BoGold.WithAlpha((glow ? 0.3f : 0.85f) * f)); was = q; } }
            EfEnd();
        }

        /// The floor broken round where it lands.
        public void BoScar(V2 c, float r, float a)
        {
            if (a < 0f || a > 0.8f) return; float g = NodOut(a / 0.08f), cool = Mathf.Clamp01((0.8f - a) / 0.5f), hot = Mathf.Clamp01(1f - a / 0.5f);
            for (int i = 0; i < 9; i++) { float w = i * MathX.Tau / 9f + 0.35f * EfNoise(i * 3); V2 was = c; float l = r * (0.75f + 0.3f * EfNoise(i * 7)) * g; for (int k = 1; k <= 3; k++) { V2 q = c + V2.FromAngle(w + 0.22f * EfNoise(i * 5 + k)) * (l * k / 3f); Line(was, q, (5f - 1.3f * k) * Mathf.Min(1.2f, r / 60f) + 0.8f, new Rgba(0.03f, 0.025f, 0.02f, 0.88f * cool)); if (hot > 0f) Line(was, q, 1.7f - 0.4f * k, BoGold.WithAlpha(0.95f * hot)); was = q; } }
        }
        public void BoSlam(V2 c, float r, float a, bool glow)
        {
            if (a < 0f || a > 0.8f) return; float u = Mathf.Clamp01(a / 0.34f), f = 1f - u; EfBegin(c, 6f); if (f > 0f) { EfWave(c, r * NodOut(u), (glow ? 26f : 18f) * (0.3f + 0.7f * f) * Mathf.Min(1.2f, r / 80f), BoGold.WithAlpha((glow ? 0.4f : 0.7f) * f)); if (!glow) EfWave(c, r * 0.96f * NodOut(u), 7f * f + 1f, Rgba.White.WithAlpha(0.85f * f)); }
            if (a < 0.11f) EfPuff(c, 9f, r * 0.34f * (1f - a / 0.14f), (glow ? BoGold : Rgba.White).WithAlpha(0.85f * (1f - a / 0.11f)));
            if (!glow) { int n = (int)(8 + r / 9f); for (int i = 0; i < n; i++) { float v = a / (0.5f + 0.14f * EfNoise(i)); if (v >= 1f) continue; V2 d = V2.FromAngle(i * 2.4f); EfPuff(c + d * (r * (0.3f + 0.75f * NodOut(v))), 4f + 13f * v, 5f + 9f * v, BoDust.WithAlpha(0.3f * (1f - v))); if (i % 2 == 0) EfShard(Nv(c + d * (r * (0.2f + 0.7f * v)), Mathf.Max(1f, 3f + (76f + 30f * EfNoise(i * 7)) * 1.6f * v * (1f - v))), 3.6f, a * 9f + i, i % 4 == 0 ? BoStoneLite : BoStone); } }
            EfEnd();
        }

        /// The Heaven Pillar growing: light gathering round its foot and running up it.
        public void BoGrow(V2 c, float t, float a, float b, bool glow)
        {
            if (t < a || t > b + 0.25f) return; float u = Mathf.Clamp01((t - a) / (b - a)), on = Mathf.Clamp01((t - a) / 0.08f) * Mathf.Clamp01((b + 0.25f - t) / 0.25f); EfBegin(c, 8f);
            EfPillar(c, (glow ? 54f : 30f) * (0.5f + 0.5f * u), 330f * NodOut(u * 1.3f), BoGold.WithAlpha((glow ? 0.34f : 0.3f) * on)); for (int k = 0; k < 2; k++) { float w = Mathf.Repeat(u * 2f + 0.5f * k, 1f); EfWave(c, 74f * (1f - w) + 12f, 10f * w + 2f, BoGold.WithAlpha((glow ? 0.25f : 0.6f) * on * w)); }
            if (!glow) for (int i = 0; i < 22; i++) { float w = Mathf.Repeat(u * 2.2f + i * 0.382f, 1f), g = i * 2.4f + 3f * w; V2 q = c + V2.FromAngle(g) * (26f * (1f - w) + 7f); float z = 4f + 250f * w * u; EfBar(Nv(q, z), Nv(q, z - 16f), 2.6f * (1f - w), 0.3f, BoPale[1].WithAlpha(on * (1f - 0.6f * w)), BoGold.WithAlpha(0f)); }
            EfEnd();
        }
        /// ... and where it fell: the whole line of the floor.
        public void BoFall(V2 o, float a)
        {
            if (a < 0f || a > 0.78f) return; float g = NodOut(a / 0.05f), cool = Mathf.Clamp01((0.78f - a) / 0.35f), hot = Mathf.Clamp01(1f - a / 0.55f); V2 p = o + new V2(40f, 0f), q = o + new V2(40f + 290f * g, 0f); Line(p, q, 17f, new Rgba(0.03f, 0.025f, 0.02f, 0.7f * cool)); if (hot > 0f) Line(p, q, 7f, BoGold.WithAlpha(0.8f * hot));
            for (int i = 0; i < 14; i++) { float s = i % 2 == 0 ? 1f : -1f, x = 54f + 20f * i; if (x > 330f * g) break; V2 k = o + new V2(x, 7f * s), e = k + new V2(14f * EfNoise(i * 3), s * (24f + 14f * EfNoise(i * 5))); Line(k, e, 4.2f, new Rgba(0.03f, 0.025f, 0.02f, 0.85f * cool)); if (hot > 0.1f) Line(k, e, 1.6f, BoGold.WithAlpha(hot)); }
        }
        public void BoFalls(V2 o, float a, bool glow)
        {
            if (a < 0f || a > 1f) return;
            for (int i = 0; i < 12; i++)
            {
                V2 c = o + new V2(60f + 25f * i, 0f); EfBegin(c, 5f); if (a < 0.16f) EfPuff(c, 10f, (i % 2 == 0 ? 24f : 15f) * (1f - a / 0.2f), (glow ? BoGold : BoPale[1]).WithAlpha((glow ? 0.28f : 0.42f) * (1f - a / 0.16f)));
                if (!glow) for (int s = -1; s <= 1; s += 2) { float v = a / (0.55f + 0.15f * EfNoise(i * 2 + s)); if (v >= 1f) continue; V2 q = c + new V2(10f * EfNoise(i), s * (14f + 62f * NodOut(v))); EfPuff(q, 5f + 20f * v, 9f + 14f * v, BoDust.WithAlpha(0.34f * (1f - v))); EfShard(Nv(c + new V2(6f * EfNoise(i * 3), s * (10f + 46f * v)), Mathf.Max(1f, 4f + (110f + 40f * EfNoise(i * 7 + s)) * 1.5f * v * (1f - v))), 4.6f + 1.4f * EfNoise(i), a * 9f + i, i % 3 == 0 ? BoStoneLite : BoStone); }
                EfEnd();
            }
            if (a < 0.3f) { float u = a / 0.3f, f = 1f - u; for (int s = -1; s <= 1; s += 2) { V2 c = o + new V2(195f, s * (12f + 60f * NodOut(u))); EfBegin(c, 8f); NodLens(Nv(c - new V2(150f, 0f), 8f + 6f * f), Nv(c + new V2(150f, 0f), 8f + 6f * f), (glow ? 20f : 9f) * f, BoGold.WithAlpha((glow ? 0.4f : 0.8f) * f)); EfEnd(); } }
        }

        /// The Lever: the hole, and the slab that comes up out of it.
        public void BoPit(V2 c, float a) { if (a < 0f || a > 0.64f) return; float f = Mathf.Clamp01((0.64f - a) / 0.25f), g = NodOut(a / 0.07f), hot = Mathf.Clamp01(1f - a / 0.5f); Circle(c, 46f * g, new Rgba(0.04f, 0.035f, 0.03f, 0.9f * f), 9); Arc(c, 47f * g, 3f, BoGold.WithAlpha(0.9f * hot), 9); for (int i = 0; i < 9; i++) { V2 d = V2.FromAngle(i * MathX.Tau / 9f); Line(c + d * (44f * g), c + d * ((62f + 12f * EfNoise(i * 3)) * g), 3f, new Rgba(0.03f, 0.025f, 0.02f, 0.85f * f)); } }
        public void BoSlab(V2 c, float a, bool glow)
        {
            if (a < 0f || a > 0.6f) return; float up = NodOut(a / 0.11f) * (1f - KtSoft((a - 0.3f) / 0.28f)); if (glow) { if (a < 0.4f) { EfBegin(c, 8f); EfPuff(c, 10f, 62f, BoGold.WithAlpha(0.45f * (1f - a / 0.4f))); EfEnd(); } return; }
            for (int i = 0; i < 11; i++) { float g = i * 2.4f, r = i == 0 ? 0f : 14f + 24f * Mathf.Repeat(i * 0.618f, 1f); V2 f = c + V2.FromAngle(g) * r; float h = (i == 0 ? 52f : 40f - 0.5f * r + 9f * EfNoise(i * 5)) * up; if (h < 2f) continue; EfBegin(f, 4f); EfCrystal(Nv(f, -4f), Nv(f + new V2(13f * up, 0f) + V2.FromAngle(g) * (7f * up), h), i == 0 ? 17f : 12f, BoStoneDark.Mix(BoGold, 0.35f * Mathf.Clamp01(1f - a / 0.4f)), BoStone.Mix(BoStoneLite, 0.35f), 0.7f, 0.9f, 0.3f, 5); EfEnd(); }
            BoSlam(c, 70f, a, false);
        }

        /// The Pole Kick: the air its feet go round in.
        public void BoWhirl(V2 c, float t, float a, float b, bool glow)
        {
            if (t < a || t > b + 0.16f) return; float u = Mathf.Clamp01((t - a + 0.02f) / (b - a + 0.02f)), s = 3f * u * u - 2f * u * u * u, head = MathX.Pi - MathX.Tau * s, on = Mathf.Clamp01((t - a) / 0.06f) * Mathf.Clamp01((b + 0.16f - t) / 0.16f); EfBegin(c, 30f); const int n = 22;
            for (int i = 0; i < n; i++)
            {
                float w0 = i / (float)n, w1 = (i + 1f) / n, span = Mathf.Min(3.4f, MathX.Tau * s + 0.1f), g0 = head + span * w0, g1 = head + span * w1; Func<float, float, Vector3> at = (g, r) => Nv(c + V2.FromAngle(g) * r, 32f); EfSliceAt(c + V2.FromAngle(g0) * 80f); float f0 = on * (1f - w0) * (1f - w0), f1 = on * (1f - w1) * (1f - w1);
                if (glow) TmStrip(at(g0, 56f), at(g1, 56f), at(g1, 104f), at(g0, 104f), BoGold.WithAlpha(0f), BoGold.WithAlpha(0f), BoGold.WithAlpha(0.45f * f1), BoGold.WithAlpha(0.45f * f0));
                else { TmStrip(at(g0, 50f), at(g1, 50f), at(g1, 98f), at(g0, 98f), BoGold.WithAlpha(0f), BoGold.WithAlpha(0f), BoGold.WithAlpha(0.6f * f1), BoGold.WithAlpha(0.6f * f0)); TmStrip(at(g0, 90f), at(g1, 90f), at(g1, 102f), at(g0, 102f), BoPale[1].WithAlpha(0f), BoPale[1].WithAlpha(0f), BoPale[1].WithAlpha(0.95f * f1), BoPale[1].WithAlpha(0.95f * f0)); }
            }
            EfEnd();
        }

        /// The Floodgate: the wave it pushes along.
        public void BoGate(float t, float a, float b, bool glow)
        {
            if (t < a || t > b + 0.3f) return; float on = Mathf.Clamp01((t - a) / 0.05f) * Mathf.Clamp01((b + 0.3f - t) / 0.3f), past = Mathf.Max(0f, t - b), x0 = BoMe.Disp.X + 34f + 130f * NodOut(past / 0.3f) * (past > 0f ? 1f : 0f); V2 c = new V2(x0, BoMe.Disp.Y); EfBegin(c, 16f); const int n = 20;
            for (int k = 0; k < 3; k++) for (int i = 0; i < n; i++)
            {
                float v0 = -1f + 2f * i / n, v1 = -1f + 2f * (i + 1f) / n, half = 74f + 7f * k, h = (46f - 10f * k) * on; Func<float, float, Vector3> at = (v, z) => new Vector3(x0 + 11f * k - 24f * v * v + z * 0.35f + 1.6f * Mathf.Sin(t * 22f + v * 5f + k), c.Y + v * half, z * (1f - 0.55f * v * v) + 2f); EfSliceAt(new V2(at(v0, 0f).x, at(v0, 0f).y)); Rgba col = k == 1 ? BoFoam : BoGreen; float al = (glow ? 0.34f : 0.8f) * on * (1f - 0.22f * k);
                TmStrip(at(v0, 0f), at(v1, 0f), at(v1, h * 0.8f), at(v0, h * 0.8f), col.WithAlpha(0.1f * al), col.WithAlpha(0.1f * al), col.WithAlpha(al), col.WithAlpha(al)); if (!glow) TmStrip(at(v0, h * 0.8f), at(v1, h * 0.8f), at(v1, h), at(v0, h), BoFoam.WithAlpha(0.9f * on), BoFoam.WithAlpha(0.9f * on), BoFoam.WithAlpha(0.2f * on), BoFoam.WithAlpha(0.2f * on));
            }
            if (!glow) for (int i = 0; i < 18; i++) { float f = Mathf.Repeat(t * 3.4f + i * 0.382f, 1f), y = 74f * EfNoise(i * 3 + (int)(t * 3.4f + i * 0.382f)); V2 q = c + new V2(6f - 20f * f, y); EfPuff(q, 4f + 26f * f * (1f - f) * 2f, 5f + 6f * f, BoFoam.WithAlpha(0.35f * on * (1f - f))); }
            EfEnd();
        }

        /// The Flying Mill: rings of light where it goes.
        public void BoFly(V2 o, float t, float a, float b, bool glow)
        {
            if (t < a || t > b) return; var w = boPressed.Last(x => x.M.Id.StartsWith("fly")).World; V2 c = o + new V2(w.At(2, t), w.At(3, t)) * BoU; float on = Mathf.Clamp01((t - a) / 0.06f) * Mathf.Clamp01((b - t) / 0.06f); EfBegin(c, 27f);
            for (int k = 0; k < 4; k++) { float g0 = -t * 32f + k * MathX.Tau / 4f, r = 66f - 12f * (k % 2); Vector3 was = Vector3.zero; for (int i = 0; i <= 12; i++) { float u = i / 12f; V2 p = c + V2.FromAngle(g0 + 1.3f * u) * r; Vector3 q = Nv(p, 27f); if (i > 0) { EfSliceAt(p); EfBar(was, q, (glow ? 9f : 4f) * (1f - u), (glow ? 9f : 4f) * (1f - u), (k % 2 == 0 ? BoGreen : BoFoam).WithAlpha((glow ? 0.28f : 0.75f) * on * (1f - u)), (k % 2 == 0 ? BoGreen : BoFoam).WithAlpha((glow ? 0.28f : 0.75f) * on * (1f - u))); } was = q; } }
            EfEnd();
        }
    }
}
