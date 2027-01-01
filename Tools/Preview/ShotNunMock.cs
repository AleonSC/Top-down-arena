using System; using System.Collections.Generic; using System.IO; using System.Linq; using System.Reflection; using Arena; using UnityEngine;
// NUNCLIP=<move>[+<move>...][,<every>[,<tail>]] (GPU=1 VIEW=3d; nunmock.sh runs it): the Nunchaku's rework (Docs/NunchakuRework.md) in the real arena, move after move: today's moves, the new
// ones and the stance switches' own (NunMocks below). The hits, shoves, stuns, swatted shots, hit-stop and shake are the game's; the body, both chucks, their wake and the effects are here.
// A mockup: nunmock.sh compiles copies of a few game files that ask this one first, so the game has nothing of it. `wait:<s>` in the list holds the stance.
static partial class Shot {
  static bool NunMockClip(string name, Action frame) {
    var env = Environment.GetEnvironmentVariable("NUNCLIP"); if (env == null) return false;
    var inv = System.Globalization.CultureInfo.InvariantCulture; Func<string, string, string> var_ = (k, no) => Environment.GetEnvironmentVariable(k) ?? no;
    const BindingFlags inst = BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance; var g = host.Game; g.Bot = false;
    g.Enemies.Clear(); g.Bullets.Clear(); g.Zones.Clear(); g.Orbs.Clear(); g.Coins.Clear(); g.Loots.Clear(); g.Patches.Clear(); g.Props.Clear(); g.Minions.Clear(); g.Effects.Clear();
    g.RoomsUp = false; g.Layout = LayoutId.Open; g.LayoutAge = 5f; typeof(Game).GetField("rng", inst).SetValue(g, new System.Random(4));
    var q = env.Split(','); int every = q.Length > 1 ? int.Parse(q[1]) : 1; float tail = q.Length > 2 ? float.Parse(q[2], inv) : 0f; var list = q[0].Split('+'); V2 home = new V2(700f, 450f);
    foreach (var o in g.Players.Values.Where(p => p != me)) o.Pos = o.Disp = new V2(150f, 820f);
    me.Kit = Kit.Ninja; me.Role = Role.Dps; foreach (var pl in g.Players.Values) pl.Stats = new Stats(); me.Def = Defs.Get(Role.Dps); me.Weapon = Defs.WeaponOf(WeaponId.Nunchaku); me.MaxHp = me.Hp = 500f; me.Pos = me.Disp = home; me.Aim = 0f; foreach (var sl in me.Slots) sl.Id = AbilityId.None;
    bool real = list[0].StartsWith("game-"); var first = NunMocks.Of(real ? "t1" : list.First(x => !x.Contains(":"))); me.NunGuard = first.From == 1; me.Combo = 0; me.NunSwats = (byte)int.Parse(var_("NUNSWATS", first.From == 1 ? "3" : "0"));
    var spots = new[] { new V2(78f, -4f), new V2(108f, -46f), new V2(104f, 42f), new V2(52f, -82f), new V2(158f, 8f), new V2(-66f, 54f) }; var foes = new List<Enemy>();
    foreach (var s in spots) { var e = (Enemy)typeof(Game).GetMethod("SpawnEnemyAt", inst).Invoke(g, new object[] { EnemyType.Grunt, home + s, 0f, 0, false }); e.SpawnT = 0f; e.Spawning = false; e.Pos = e.Disp = home + s; e.Speed = 0f; e.Hp = e.MaxHp = 1e6f; foes.Add(e); }
    var far = (Enemy)typeof(Game).GetMethod("SpawnEnemyAt", inst).Invoke(g, new object[] { EnemyType.Brute, new V2(1500f, 80f), 0f, 0, false }); far.Hp = far.MaxHp = 1e6f;
    var set = new Action<string, object>((k, v) => typeof(ArenaApp).GetField(k, f2).SetValue(app, v)); float zoom = float.Parse(var_("NUNZOOM", "3.5"), inv); Input.mousePosition = new Vector3(1275f, 5f, 0f); set("aimLine", false);
    var steps = new List<string>(); bool hold = false; int n = 0, at = 0, shot = 0; float next = 0f, end = 1e9f; string say = ""; V2 cam = home; var clock = typeof(ArenaApp).GetProperty("KtClock", f2); var due = new List<int>(); ArenaApp.NunPressed.Clear(); ArenaApp.NunOn = !real; var fire = typeof(Game).GetMethod("FireNunchaku", inst); var swap = typeof(Game).GetMethod("HostNunSwitch", inst);
    NunMove now_ = null; int began = 0; float went = 0f; var free = new float[foes.Count];
    for (int i = -40; i < 3600; i++) {
      float now = i / 60f; if (now >= end - 0.001f) break;
      g.State = MatchState.Fighting; me.InvulnT = 9f; me.Hp = me.MaxHp; me.Flash = 0f; me.FireCd = 1f; g.Orbs.Clear(); g.Coins.Clear(); g.Loots.Clear();
      foreach (var id in g.Enemies.Keys.ToList()) if (!foes.Contains(g.Enemies[id]) && g.Enemies[id] != far) g.Enemies.Remove(id);
      for (int k = 0; k < foes.Count; k++) { var e = foes[k]; e.FireT = 99f; e.Hp = e.MaxHp; V2 spot = spots[k] * (hold ? 1.5f : 1f); V2 d = me.Pos + spot - e.Pos; float l = d.Length; if (i < 0) e.Pos = me.Pos + spots[k] * (list[0].StartsWith("hold:") ? 1.5f : 1f); else if (e.AirT <= 0f && now >= free[k] && l > 1f) e.Pos += d * Math.Min(0.07f, 3.4f / l); }  // (they close in again)
      HostInput = () => new PlayerInput { AimAt = me.Pos + new V2(240f, 0f) };
      if (i >= 0 && now >= next - 0.001f) {
        if (at >= list.Length) { if (end > 1e8f) end = now + tail; }
        else if (list[at].StartsWith("hold:")) { next = now + float.Parse(list[at++].Substring(5), inv); say = "the guard, standing"; hold = true; }
        else if (list[at].StartsWith("wait:")) { next = now + float.Parse(list[at++].Substring(5), inv); }
        else if (real) { if (list[at] == "game-alt") { me.NunSwitchCd = 0f; swap.Invoke(g, new object[] { me }); next = now + 0.15f; say = me.NunGuard ? "Twin Windmill" : ""; for (int k = 0; me.NunGuard && k < 6; k++) due.Add(i + 2 + 7 * k); }
          else { me.FireCd = 0f; fire.Invoke(g, new object[] { me, 0f, 1f, 0 }); next = now + me.FireCd; say = me.NunGuard ? "Twin Counter" : NunchakuMotion.Steps[Game.NunStepOf(me.Combo) - 1].Name; } at++; }
        else {
          hold = false; var m = NunMocks.Of(list[at++]); say = (m.From != m.To || m.Id != list[at - 1] ? "ALT:  " : "") + m.Say; bool last = at >= list.Length || list[at].StartsWith("wait:") || list[at].StartsWith("hold:");
          me.NunGuard = m.To == 1; int had = me.NunSwats; if (m.To == 0) me.NunSwats = 0; if (m.Volley) for (int k = 0; k < had; k++) ArenaApp.NunBolts.Add(new ArenaApp.NunBolt { Me = true, To = foes[k % foes.Count], T = (float)clock.GetValue(app) + 0.37f + 0.025f * k }); now_ = m; began = i; went = 0f; g.NunMockPress(me, m);
          ArenaApp.NunPressed.Add(new ArenaApp.NunPress { M = m, At = (float)clock.GetValue(app) + 1f / 60f, O = me.Pos, Swats = me.NunSwats }); if (m.Spends) me.NunSwats = 0;
          next = now + (last ? m.Dur : m.Next);
        }
      }
      if (now_ != null && i >= began) { float t = (i - began) / 60f, to = now_.Way(t); me.Pos += new V2(to - went, 0f); went = to; }
      if (now_ != null && i >= began) { float t = (i - began) / 60f; if (t >= now_.Drag0 && t < now_.Drag1) for (int k = 0; k < foes.Count; k++) { V2 d = me.Pos - foes[k].Pos; if (d.Length > 66f) foes[k].Pos += d.Normalized() * 2.1f + new V2(-d.Y, d.X).Normalized() * -0.9f; free[k] = now + 0.25f; } }
      foreach (int s in due) if (s == i) { V2 from = me.Pos + new V2(new[] { 172f, 186f, 198f, 180f, 205f }[shot % 5], new[] { -34f, 16f, -6f, 38f, -24f }[shot++ % 5]), d = me.Pos - from; typeof(Game).GetMethod("SpawnBullet", inst).Invoke(g, new object[] { Defs.SmallShot, from, d.Normalized() * 340f, 0f, 3f, 5f, -1, false, 0f }); }
      if (!real) {
        float ck = (float)clock.GetValue(app) + 1f / 60f, t = now_ == null ? 9f : (i - began) / 60f; bool inMove = now_ != null && i >= began && t < now_.Dur;
        if (me.NunGuard && i >= -34 && i % 7 == 0) { float a = new[] { -0.3f, 0.12f, 0.52f, -0.62f, 0.3f, -0.1f, -0.45f }[shot % 7]; V2 from = me.Pos + V2.FromAngle(a) * 250f, to = Game.NunDiscAt(me.Pos, 0f, a > 0f); shot++; typeof(Game).GetMethod("SpawnBullet", inst).Invoke(g, new object[] { Defs.SmallShot, from, (to - from).Normalized() * 330f, 0f, 3f, 5f, -1, false, 0f }); }
        var zones = new List<Vector3>(); if (inMove && now_.Bat != null) zones.AddRange(now_.Bat(t)); else if (me.NunGuard) { zones.AddRange(NunMocks.Wheels); }
        foreach (var b in g.Bullets.Values.Where(b => b.Kind == Defs.SmallShot).ToList()) foreach (var z in zones) if (b.Pos.CloserThan(me.Pos + new V2(z.x, z.y), z.z + b.Radius)) {
          g.Bullets.Remove(b.Id); var to = foes.OrderBy(e => (e.Pos - b.Pos).Length + 60f * ((e.Id + shot) % 3)).First(); ArenaApp.NunBolts.Add(new ArenaApp.NunBolt { From = b.Pos, To = to, T = ck }); if (me.NunGuard) me.NunSwats = Math.Min(Game.NunSwatCap, me.NunSwats + 1); break; }
        me.NunAttackT = 0.5f; if (i == 0) me.NunSwats = int.Parse(var_("NUNSWATS", "0"));
        foreach (var b in ArenaApp.NunBolts) { if (b.Me && b.T <= ck && b.From.IsZero) b.From = me.Pos; if (!b.Done && b.T <= ck && ck - b.T >= b.Trip) { b.Done = true; b.To.Flash = 0.1f; } }
      }
      Step(host); me.InvulnT = 0f; me.Flash = 0f; me.Hp = me.MaxHp; me.Disp = me.Pos; me.Aim = 0f; far.Pos = far.Disp = new V2(1500f, 80f); far.FireT = 99f; ArenaApp.NunLifts.Clear(); ArenaApp.NunTied = null;
      if (now_ != null && now_.Held != null && ArenaApp.NunPressed.Count > 0) {  // the one on the chain goes where the move has it
        float t = (float)clock.GetValue(app) + 1f / 60f - ArenaApp.NunPressed[ArenaApp.NunPressed.Count - 1].At; var e = foes[now_.Foe]; var h = now_.Held(t, spots[now_.Foe]);
        if (h.On) { V2 o = ArenaApp.NunPressed[ArenaApp.NunPressed.Count - 1].O; e.Pos = o + new V2(h.At.x, h.At.y); ArenaApp.NunLifts[e.Id] = h.At.z; free[now_.Foe] = now + 0.35f; e.StunT = Math.Max(e.StunT, 0.1f); if (h.Tied) ArenaApp.NunTied = e; }
      }
      foreach (var e in foes) e.Disp = e.Pos;
      Time.time += 1f / 60f; Time.unscaledTime += 1f / 60f; Time.deltaTime = Time.unscaledDeltaTime = 1f / 60f; Time.frameCount++;
      cam += (me.Disp - cam) * 0.14f; if (i < 0) cam = me.Disp; var lean = (V2)typeof(ArenaApp).GetField("tdLean", f2).GetValue(app); set("camZoom", zoom); set("camFocus", cam + new V2(48f, -14f) - new V2(lean.X, -lean.Y)); set("trauma", 0f);
      if (i >= 0 && i % every == 0) { GpuRecord(name + "-" + n++.ToString("0000"), true, frame); steps.Add(var_("NUNSAY", "0") == "1" ? (me.NunGuard ? "WINDMILL   " : "STORM   ") + say : ""); }
      else { Graphics.Card = (a, x, y, z) => { }; frame(); Graphics.Card = null; }
      GL.Tris.Clear(); GUI.Log.Clear();
    }
    File.WriteAllLines(name + ".steps", steps); Console.Error.WriteLine("{0} frames", n); Environment.Exit(0); return true;
  }
}

namespace Arena
{
    /// One chuck: where its hand is (x ahead, y out to its own side, z up; the figure's units) and how its handle points: `a` degrees round in a plane that `q` turns out to
    /// its side and `p` tips up (0 flat, 90 a wheel standing along the aim; a 0: ahead, 90: out or up). `n`: how much chain is out. `k`: 1 the loose stick stays in line.
    public struct NunArm
    {
        public float X, Y, Z, A, P, Q, N, K;
        public Vector3 Way(float side, float a) { float c = Mathf.Cos(Q * Mathf.Deg2Rad), s = Mathf.Sin(Q * Mathf.Deg2Rad), cp = Mathf.Cos(P * Mathf.Deg2Rad), sp = Mathf.Sin(P * Mathf.Deg2Rad), ca = Mathf.Cos(a * Mathf.Deg2Rad), sa = Mathf.Sin(a * Mathf.Deg2Rad);
            return new Vector3(ca * c - sa * cp * s, side * (ca * s + sa * cp * c), sa * sp); }
        public static NunArm operator +(NunArm l, NunArm r) => l.Plus(r, 1f);
        public NunArm Plus(NunArm r, float k) => new NunArm { X = X + r.X * k, Y = Y + r.Y * k, Z = Z + r.Z * k, A = A + r.A * k, P = P + r.P * k, Q = Q + r.Q * k, N = N + r.N * k, K = K + r.K * k };
    }

    /// Both arms in time: "h t x y z,..|a t angle,..|p t tip turn,..|n t chain,..|k t on,.." for the right; capitals for the left, or `=<s>`: the left does the same that much later.
    public sealed class NunArms
    {
        const string Names = "hhhappnkHHHAPPNK"; readonly List<float>[] T = new List<float>[16], V = new List<float>[16]; readonly float late = -1f;
        public NunArms(string s)
        {
            foreach (var part in s.Split('|'))
            {
                string q = part.Trim(); if (q[0] == '=') { late = float.Parse(q.Substring(1), System.Globalization.CultureInfo.InvariantCulture); continue; }
                int at = Names.IndexOf(q[0]), wide = Names.LastIndexOf(q[0]) - at + 1;
                foreach (var key in q.Substring(1).Split(',')) { var n = key.Trim().Split(' ').Select(x => float.Parse(x, System.Globalization.CultureInfo.InvariantCulture)).ToArray();
                    for (int i = 0; i < wide; i++) { if (T[at + i] == null) { T[at + i] = new List<float>(); V[at + i] = new List<float>(); } T[at + i].Add(n[0]); V[at + i].Add(n[i + 1]); } }
            }
        }
        float At(int k, float t, float no)
        {
            var ts = T[k]; if (ts == null) return no; var vs = V[k]; int n = ts.Count; if (t <= ts[0]) return vs[0]; if (t >= ts[n - 1]) return vs[n - 1]; int i = 0; while (t >= ts[i + 1]) i++;
            float h = ts[i + 1] - ts[i], u = (t - ts[i]) / h, d = (vs[i + 1] - vs[i]) / h, a = i > 0 ? Slope((vs[i] - vs[i - 1]) / (ts[i] - ts[i - 1]), d) : 0f, b = i + 2 < n ? Slope(d, (vs[i + 2] - vs[i + 1]) / (ts[i + 2] - ts[i + 1])) : 0f, u2 = u * u, u3 = u2 * u;
            return (2f * u3 - 3f * u2 + 1f) * vs[i] + (u3 - 2f * u2 + u) * h * a + (3f * u2 - 2f * u3) * vs[i + 1] + (u3 - u2) * h * b;
        }
        static float Slope(float a, float b) => a * b <= 0f ? 0f : 2f * a * b / (a + b);
        public NunArm Of(int hand, float t) { int o = hand == 0 || late >= 0f ? 0 : 8; if (hand == 1 && late >= 0f) t -= late; return new NunArm { X = At(o, t, 14f), Y = At(o + 1, t, 10f), Z = At(o + 2, t, 28f), A = At(o + 3, t, 60f), P = At(o + 4, t, 84f), Q = At(o + 5, t, 0f), N = At(o + 6, t, 10f), K = At(o + 7, t, 0f) }; }
    }

    public struct NunHeld { public bool On, Tied; public Vector3 At; }  // the foe on the chain: where it is from where the move began (z: off the floor)
    public sealed class NunMove
    {
        public string Id, Say, Body; public int From, To, Foe; public float Dur, Next, Stop = 9f; public Func<int, float, NunArm> Arm; public Swing[] Hits = new Swing[0]; public float[] Steps = new float[0];  // (Steps: from s, to s, px)
        public bool Spends, Volley; public Func<float, Vector3[]> Bat; public float Drag0 = 9f, Drag1 = 9f; public Func<float, bool> Link = t => false; public Func<float, V2, NunHeld> Held;
        public Action<ArenaApp, V2, float, bool> Air; public Action<ArenaApp, V2, float> Floor;  // (from where it was pressed, seconds since)
        public float Way(float t) { float x = 0f; for (int i = 0; i + 2 < Steps.Length; i += 3) { float u = Mathf.Clamp01((t - Steps[i]) / (Steps[i + 1] - Steps[i])); x += Steps[i + 2] * u * u * (3f - 2f * u); } return x; }
    }

    public partial class Game
    {
        /// The hits of a mockup's move, queued as the Nunchaku's own are, and the step effect that starts its body.
        public void NunMockPress(Player p, NunMove m)
        {
            pendingSwings.RemoveAll(s => s.Owner == p.Id && s.Nun && s.Delay > 0f); ArenaApp.NunBody(m.Body);
            foreach (var h in m.Hits)
            {
                float mult = h.Dmg + (m.Spends ? 0.3f * p.NunSwats : 0f); var s = NunSwing(p, 0f, h.Reach, h.HalfArc, 20f * mult, h.Delay, Sfx.None);
                s.HalfWidth = h.HalfWidth; s.Thrust = h.HalfWidth > 0f; s.Knock = h.Knock; s.Stun = h.Stun; s.StarStun = true; s.Launch = h.Launch; s.Circle = h.Circle; s.CircleAt = h.CircleAt; s.Power = h.Power; s.Heavy = h.Heavy; s.Deflect = h.Deflect;
            }
            BroadcastFx(FxKind.NunStep, p.Pos, p.Pos + new V2(90f, 0f), NunCrimson, p.Id * 10 + 1, m.Dur, Sfx.None);
        }
    }

    public static class NunMocks
    {
        static Swing Line(float at, float reach, float half, float dmg, float knock = 0f, float stun = 0f, bool heavy = false) => new Swing { Delay = at, Reach = reach, HalfWidth = half, Dmg = dmg, Knock = knock, Stun = stun, Heavy = heavy };
        static Swing Arc(float at, float reach, float deg, float dmg, float knock = 0f, float stun = 0f, float launch = 0f, bool bats = false, bool heavy = false) => new Swing { Delay = at, Reach = reach, HalfArc = deg, Dmg = dmg, Knock = knock, Stun = stun, Launch = launch, Deflect = bats, Heavy = heavy };
        static Swing Ring(float at, float ahead, float r, float dmg, float knock = 0f, float stun = 0f, float launch = 0f, bool heavy = false) => new Swing { Delay = at, Reach = Mathf.Max(1f, ahead), CircleAt = ahead, Circle = r, Dmg = dmg, Knock = knock, Stun = stun, Launch = launch, Power = heavy ? 0.8f : 0.3f, Heavy = heavy };
        static NunMove New(string id, string say, int from, int to, float dur, float next, string arms, string body, params Swing[] hits) { var a = new NunArms(arms); return new NunMove { Id = id, Say = say, From = from, To = to, Dur = dur, Next = next, Body = body, Arm = a.Of, Hits = hits }; }
        /// A move of the game's now: its own hands and body.
        static NunMove Today(string id, int code, string body, params Swing[] hits)
        {
            var s = NunchakuMotion.StepOf(code); const float u = 1.04f;
            return new NunMove { Id = id, Say = s.Name, From = code == 5 ? 1 : 0, To = code == 5 ? 1 : 0, Dur = s.Dur, Next = s.Dur * s.Next, Body = body, Hits = hits, Arm = (h, t) => { var p = NunchakuMotion.At(s, t, t); var m = h == 0 ? p.R : p.L; float side = h == 0 ? 1f : -1f;
                return new NunArm { X = m.X / u, Y = side * m.Y / u, Z = 24.5f, A = side * m.Th * Mathf.Rad2Deg, N = 10f }; } };
        }

        // Storm: a stick up in each fist, the other hanging from it. Windmill: a wheel spinning at each side, tipped back to the front.
        public static NunArm Rest(int stance, int hand, float t) => stance == 0
            ? hand == 0 ? new NunArm { X = 17f, Y = 8f, Z = 31f + 0.8f * Mathf.Sin(t * 3f), A = 62f + 5f * Mathf.Sin(t * 3f), P = 84f, N = 10f } : new NunArm { X = 9f, Y = 13f, Z = 27f + 0.8f * Mathf.Sin(t * 3f + 1f), A = 74f + 5f * Mathf.Sin(t * 3f + 1f), P = 84f, N = 10f }
            : new NunArm { X = 21f, Y = 14f, Z = 31f, A = -Spin * t + 180f * hand, P = Tip, Q = Turn, N = 12f };
        static readonly Vector3 Wr = new Vector3(20f, 15f, 32f), Wl = new Vector3(20f, -15f, 32f); public static readonly Vector3[] Wheels = { Wr, Wl };  // (the wheels at rest: where, and how far they reach)
        public const float Spin = 1500f, Tip = 66f, Turn = 30f;
        static readonly string[] bodies = { ArenaApp.NunBodyToday(0), ArenaApp.NunBodyToday(1), ArenaApp.NunBodyToday(2), ArenaApp.NunBodyToday(3) };
        static string W(float t0, float a0, float t1, float turns) => "a " + N(t0) + " " + N(a0) + "," + N(t1) + " " + N(a0 - 360f * turns);
        static string N(float v) => v.ToString("0.###", System.Globalization.CultureInfo.InvariantCulture);
        static float Soft(float u) { u = Mathf.Clamp01(u); return u * u * (3f - 2f * u); }

        public static NunMove Of(string id)
        {
            NunMove m; if (id == "burst-volley") { m = Of("burst-out"); m.Volley = true; return m; }  // (every shot it has turned round goes back out with it)
            if (id.StartsWith("alt-")) { m = Of(id.Substring(4)); m.From = m.To = 0; return m; }  // (a move of a stance as the Alt of a weapon with none)
            switch (id)
            {
                // --- the game's now -------------------------------------------------------------------------------------------------
                case "t1": return Today(id, 1, bodies[0], Line(0.12f, 95f, 22f, 1f));
                case "t2": return Today(id, 2, bodies[1], Arc(0.134f, 90f, 140f, 1.1f));
                case "t3": return Today(id, 3, bodies[2], Arc(0.095f, 85f, 110f, 0.6f), Arc(0.105f, 85f, 110f, 0.6f), Arc(0.215f, 85f, 110f, 0.6f), Arc(0.225f, 85f, 110f, 0.6f));
                case "t4": m = Today(id, 4, bodies[3], Ring(0.32f, 40f, 100f, 3.4f, 38f, 0.7f, 0f, true)); m.Floor = (a, o, t) => a.NunShock(o + new V2(40f, 0f), t - 0.32f, 100f, Game.NunCrimson); m.Air = (a, o, t, glow) => a.NunRing(o + new V2(40f, 0f), t - 0.32f, 100f, Game.NunCrimson, glow); return m;
                case "t5": m = Today(id, 5, ArenaApp.NunBodyToday(4), Line(0.25f, 175f, 22f, 1f, 0f, 0f, true)); m.Spends = true; m.Air = (a, o, t, glow) => a.NunLash(o, t - 0.24f, 175f, glow); return m;
                // --- Storm ----------------------------------------------------------------------------------------------------------
                case "snap":  // one, two: each cocked by the ear and cracked straight out on its chain
                    m = New(id, "Double Snap", 0, 0, 0.54f, 0.36f, "h 0 14 10 31,.06 3 14 38,.13 27 5 30,.19 26 5 29,.34 15 9 30|a 0 70,.06 196,.13 -4,.2 -8,.36 62|p 0 84 0|n 0 10,.08 12,.155 50,.2 44,.3 10|=0.14",
                        "c 0 5,.05 3,.14 9,.21 7,.29 10,.54 8|n 0 20,.06 4,.14 36,.21 26,.29 40,.54 40|w 0 24,.06 42,.14 -34,.2 -40,.29 34,.54 24|R 0 -10 8,.14 -15 8,.3 -15 8,.54 -11 8|L 0 8 -7,.05 11 -7 5,.13 17 -7 0,.36 17 -7 0,.54 9 -8", Line(0.16f, 118f, 22f, 0.7f), Line(0.30f, 118f, 22f, 0.7f));
                    m.Steps = new[] { 0.05f, 0.14f, 10f }; m.Air = (a, o, t, glow) => { a.NunCrack(o + new V2(128f, 6f), t - 0.155f, 1f, Game.NunCrimson, glow); a.NunCrack(o + new V2(128f, -6f), t - 0.295f, 1f, Game.NunCrimson, glow); }; break;
                case "coil":  // both wrapped round its own body, and the whole of it unwound
                    m = New(id, "Coil", 0, 0, 0.7f, 0.48f, "h 0 14 10 31,.15 9 -9 35,.25 19 12 31,.36 21 18 30,.5 18 18 30,.68 15 10 30|a 0 -50,.15 -172,.25 -60,.36 84,.5 104,.7 62|p 0 30 0,.12 0 0,.5 0 0,.7 84 0|n 0 10,.18 10,.31 58,.44 54,.58 10"
                        + "|H 0 10 12 26,.15 7 -7 25,.25 17 12 24,.36 21 18 25,.5 18 18 25,.68 11 12 28|A 0 -50,.15 -166,.25 -60,.36 84,.5 104,.7 72|P 0 30 0,.12 0 0,.5 0 0,.7 84 0|N 0 10,.18 10,.31 58,.44 54,.58 10",
                        "y .1 0,.15 30,.5 -360|c 0 6,.13 12,.28 1,.5 10,.7 8|n 0 24,.13 34,.28 4,.5 20,.7 44|w 0 0,.15 -30,.24 10,.5 24|s 0 0|u .14 0,.28 9,.42 0|R 0 -10 8 0,.15 -9 10 0,.28 -4 8 6,.46 -13 10 0,.7 -11 8 0|L 0 8 -8 0,.15 7 -10 0,.28 3 -8 7,.46 12 -10 0,.7 9 -8 0", Arc(0.31f, 128f, 360f, 1.3f, 30f));
                    m.Air = (a, o, t, glow) => a.NunGust(o, t - 0.26f, 128f, Game.NunCrimson, glow); break;
                case "drum":  // overhand, right and left and right: six beats down on whatever is in front, walking over it
                    m = New(id, "Drumroll", 0, 0, 0.92f, 0.76f, "h 0 14 10 31,.08 8 9 43,.17 26 7 25,.27 14 9 42,.37 27 7 25,.47 14 9 42,.57 27 7 25,.7 15 9 31|a 0 70,.08 160,.17 0,.27 -190,.37 -360,.47 -550,.57 -720,.63 -738,.8 -658|p 0 88 0|n 0 10,.15 26,.62 26,.74 10|=0.1",
                        "c 0 6,.09 2,.19 11,.24 5,.29 11,.34 5,.39 11,.44 5,.49 11,.54 5,.59 11,.64 5,.7 13,.92 8|n 0 20,.09 4,.19 36,.24 26,.29 38,.34 26,.39 38,.44 26,.49 38,.54 26,.59 38,.64 24,.7 46,.92 44|w 0 20,.09 30,.19 -24,.29 24,.39 -24,.49 24,.59 -24,.7 26,.92 24"
                        + "|R 0 -10 8 0,.14 -12 8 0,.24 4 8 6,.3 12 8 0,.44 -4 8 0,.54 4 8 6,.6 12 8 0,.92 -11 8 0|L 0 8 -8 0,.14 13 -8 0,.3 -6 -8 0,.38 4 -8 6,.45 13 -8 0,.6 -4 -8 0,.66 6 -8 6,.72 15 -8 0,.92 9 -8 0",
                        Line(0.2f, 105f, 28f, 0.4f, 2f), Line(0.3f, 105f, 28f, 0.4f, 2f), Line(0.4f, 105f, 28f, 0.4f, 2f), Line(0.5f, 105f, 28f, 0.4f, 2f), Line(0.6f, 105f, 28f, 0.4f, 2f), Line(0.7f, 105f, 30f, 0.8f, 24f, 0f, true));
                    m.Steps = new[] { 0.1f, 0.7f, 46f }; m.Floor = (a, o, t) => { for (int i = 0; i < 6; i++) a.NunBeat(o + new V2(84f + 8f * i, i % 2 == 0 ? 7f : -7f), t - 0.19f - 0.1f * i, i == 5 ? 1.6f : 1f); }; m.Air = (a, o, t, glow) => { for (int i = 0; i < 6; i++) a.NunBeatAir(o + new V2(84f + 8f * i, i % 2 == 0 ? 7f : -7f), t - 0.19f - 0.1f * i, i == 5 ? 1.6f : 1f, glow); }; break;
                case "clap":  // arms thrown wide, off the floor, and both brought together on whoever is between them
                    m = New(id, "Thunderclap", 0, 0, 1.04f, 0.86f, "h 0 14 10 31,.14 2 20 33,.26 -4 24 35,.34 12 20 32,.4 26 4 30,.66 25 4 29,.9 15 9 30|a 0 40,.14 130,.26 168,.34 84,.4 2,.44 -4,.66 -4,.92 62|p 0 40 0,.12 6 0,.7 6 0,.92 84 0|n 0 10,.24 14,.38 58,.64 52,.8 10|k .32 0,.42 1,.6 1,.7 0|=0",
                        "c 0 6,.12 13,.25 -2,.4 13,.66 12,1.04 8|n 0 24,.12 30,.26 -22,.4 44,.66 38,1.04 44|w 0 24,.14 0,.7 0,1.04 24|u .13 0,.26 15,.34 11,.4 0|R 0 -10 8 0,.13 -11 9 0,.27 -12 8 10,.4 -14 11 0,.7 -14 11 0,1.04 -11 8 0|L 0 8 -8 0,.13 8 -9 0,.27 -2 -8 13,.4 14 -11 0,.7 14 -11 0,1.04 9 -8 0", Arc(0.41f, 175f, 96f, 3f, 34f, 0.8f, 0.45f, false, true));
                    m.Steps = new[] { 0.16f, 0.4f, 22f }; m.Floor = (a, o, t) => a.NunFans(o + new V2(22f, 0f), t - 0.405f); m.Air = (a, o, t, glow) => a.NunClap(o + new V2(22f, 0f), t - 0.4f, glow); break;
                // --- Windmill -------------------------------------------------------------------------------------------------------
                case "saw":  // the right wheel stood up and leaned into them, grinding; the left keeps the guard
                    m = New(id, "Buzzsaw", 1, 1, 0.62f, 0.44f, "h 0 21 14 31,.09 8 18 33,.18 27 6 25,.42 28 5 24,.62 21 14 31|" + W(0f, 0f, 0.62f, 4.3f) + "|p 0 66 30,.14 90 0,.44 90 0,.62 66 30|n 0 12,.18 30,.42 30,.56 12|H 0 21 14 31,.18 13 16 33,.42 13 16 33,.62 21 14 31|A 0 0,.62 -930|P 0 66 30|N 0 12",
                        "u 0 0|c 0 6,.09 5,.19 12,.42 12,.62 6|n 0 14,.09 2,.19 36,.42 38,.62 14|w 0 10,.09 40,.19 -36,.42 -40,.62 10|s 0 0|R 0 -9 8 0,.19 -17 8 0,.44 -17 8 0,.62 -9 8 0|L 0 9 -7 0,.1 12 -7 6,.18 18 -7 0,.44 18 -7 0,.62 9 -7 0", Line(0.2f, 112f, 24f, 0.35f, 2f), Line(0.27f, 112f, 24f, 0.35f, 2f), Line(0.34f, 112f, 24f, 0.35f, 2f), Line(0.42f, 112f, 24f, 0.5f, 26f));
                    m.Bat = t => new[] { t > 0.14f && t < 0.48f ? new Vector3(44f, 6f, 34f) : Wr, Wl }; m.Steps = new[] { 0.06f, 0.2f, 34f }; m.Air = (a, o, t, glow) => a.NunGrind(o + new V2(106f, 6f), t - 0.19f, 0.25f, glow); m.Floor = (a, o, t) => a.NunScore(o + new V2(62f, 6f), o + new V2(116f, 6f), t - 0.19f); break;
                case "gate":  // the wheels run into each other, and burst apart
                    m = New(id, "Gate", 1, 1, 0.64f, 0.44f, "h 0 21 14 31,.13 21 -3 31,.24 19 18 30,.4 16 21 30,.62 21 14 31|a 0 -20,.13 -150,.24 -20,.34 88,.44 96,.64 -240|p 0 66 30,.1 14 0,.42 10 0,.6 66 30|n 0 12,.14 10,.27 52,.4 46,.52 12|=0",
                        "u 0 0,.14 4,.24 0|c 0 7,.13 11,.25 6,.42 7,.64 7|n 0 14,.13 32,.25 -4,.42 2,.64 14|w 0 0|s 0 0|R 0 -9 8 0,.13 -8 7 0,.25 -13 13 0,.44 -13 13 0,.64 -9 8 0|L 0 9 -7 0,.13 10 -6 4,.25 13 -12 0,.44 13 -12 0,.64 9 -7 0", Arc(0.25f, 122f, 170f, 0.8f, 92f, 0f, 0f, true));
                    m.Bat = t => t < 0.22f ? new[] { new Vector3(22f, 0f, 34f) } : t < 0.42f ? new[] { new Vector3(50f, 0f, 62f) } : new[] { Wr, Wl }; m.Air = (a, o, t, glow) => a.NunWall(o, t - 0.22f, glow); break;
                case "cross":  // arms out, the wheels laid flat, and twice round: the wind it makes drags them in
                    m = New(id, "Crosswind", 1, 1, 1f, 0.8f, "h 0 21 14 31,.16 4 25 33,.78 4 25 33,1 21 14 31|" + W(0f, 0f, 1f, 5f) + "|p 0 66 30,.16 6 0,.76 6 0,1 66 30|n 0 12,.22 38,.7 38,.88 12|=0",
                        "y .1 0,.18 -20,.8 -720|u 0 0,.2 3,.7 3,.8 0|c 0 7,.14 12,.4 4,.66 4,.8 11,1 7|n 0 14,.14 22,.4 4,.66 4,.8 20,1 14|w 0 0|s 0 0,.3 -8,.66 -8,.8 0|R 0 -9 8 0,.16 -9 12 0,.3 -3 8 5,.64 -3 8 5,.8 -11 11 0,1 -9 8 0|L 0 9 -7 0,.16 10 -12 0,.3 3 -8 3,.64 3 -8 3,.8 12 -11 0,1 9 -7 0", Ring(0.28f, 0f, 145f, 0.4f, 0.1f), Ring(0.5f, 0f, 145f, 0.4f, 0.1f), Ring(0.72f, 0f, 145f, 0.5f, 0.1f));
                    m.Bat = t => t < 0.12f || t > 0.84f ? new[] { Wr, Wl } : new[] { new Vector3(0f, 0f, 68f) }; m.Drag0 = 0.2f; m.Drag1 = 0.74f; m.Air = (a, o, t, glow) => a.NunPull(o, t - 0.14f, 0.66f, glow); break;
                case "rise":  // both wheels run backwards along the floor and up through them
                    m = New(id, "Updraft", 1, 1, 0.68f, 0.48f, "h 0 21 14 31,.13 10 13 14,.22 24 9 20,.34 25 9 46,.46 21 11 46,.68 21 14 31|a 0 -40,.13 -150,.36 150,.44 190,.68 -40|p 0 66 30,.12 88 0,.46 88 0,.68 66 30|n 0 12,.14 14,.27 46,.4 38,.54 12|=0",
                        "u 0 0,.2 0,.33 13,.46 0|c 0 7,.13 15,.3 -2,.46 8,.68 7|n 0 14,.13 42,.32 -16,.46 4,.68 14|w 0 0|s 0 0|R 0 -9 8 0,.13 -13 9 0,.33 -7 8 8,.48 -10 9 0,.68 -9 8 0|L 0 9 -7 0,.13 14 -9 0,.33 4 -7 11,.48 10 -8 0,.68 9 -7 0", Arc(0.26f, 125f, 110f, 0.9f, 6f, 0f, 0.55f));
                    m.Bat = t => t > 0.14f && t < 0.46f ? new[] { new Vector3(38f, 0f, 48f) } : new[] { Wr, Wl }; m.Steps = new[] { 0.1f, 0.26f, 16f }; m.Floor = (a, o, t) => a.NunScore(o + new V2(30f, 0f), o + new V2(96f, 0f), t - 0.14f); m.Air = (a, o, t, glow) => a.NunUp(o + new V2(82f, 0f), t - 0.22f, glow); break;
                case "link":  // the two hooked end to end: once round overhead, and the whole length brought down
                    m = New(id, "Long Link", 1, 1, 1.24f, 1.02f, "h 0 21 10 31,.14 8 4 46,.34 2 5 53,.48 -6 4 50,.58 25 1 24,.94 24 1 22,1.24 21 14 31|a 0 0,.14 150,.3 20,.4 -110,.5 -222,.6 -366,.94 -366,1.24 -640|p 0 66 30,.14 8 0,.38 10 0,.5 88 0,1 88 0,1.24 66 30|n 0 12,.3 22,.5 24,.6 34,.94 34,1.08 12|k 0 1,.96 1,1.1 0"
                        + "|H 0 21 14 31,.14 9 2 41,.34 3 1 47,.48 -5 2 45,.58 20 3 24,.94 19 3 22,1.24 21 14 31|A 0 0,.14 150,.3 20,.4 -110,.5 -222,.6 -366,.94 -366,1.24 -640|P 0 66 30,.14 8 0,.38 10 0,.5 88 0,1 88 0,1.24 66 30|N 0 12",
                        "u 0 0,.44 0,.52 11,.59 0|c 0 7,.16 10,.34 5,.5 -2,.6 15,.94 14,1.24 7|n 0 14,.16 2,.36 -8,.5 -26,.6 50,.94 46,1.24 14|w 0 0,.16 -24,.34 24,.5 0|s 0 0,.18 -6,.34 6,.5 0|R 0 -9 8 0,.16 -10 10 0,.44 -10 10 0,.6 -16 9 0,.96 -16 9 0,1.24 -9 8 0|L 0 9 -7 0,.16 10 -9 0,.42 10 -9 0,.52 8 -7 11,.6 17 -8 0,.96 17 -8 0,1.24 9 -7 0", Line(0.63f, 262f, 30f, 1.5f, 20f, 0.8f, true));
                    m.Bat = t => t < 0.54f ? new[] { new Vector3(0f, 0f, 76f) } : t < 1f ? new Vector3[0] : new[] { Wr, Wl }; m.Spends = true; m.Link = t => t > 0.1f && t < 1.04f; m.Floor = (a, o, t) => a.NunSplit(o, t - 0.625f); m.Air = (a, o, t, glow) => a.NunSplitAir(o, t - 0.625f, glow); break;
                // --- The switch: into the Windmill, and back to the Storm ------------------------------------------------------------
                case "whirl-in":  // a hop back behind both of them, and the wheels are already turning
                    m = New(id, "Whirl Back", 0, 1, 0.64f, 0.44f, "h 0 14 10 31,.1 24 -2 31,.24 21 18 31,.64 21 14 31|a 0 60,.07 30,.64 -900|p 0 84 0,.12 30 10,.3 66 30|n 0 10,.12 38,.24 30,.36 12|=0.02",
                        "u 0 0,.13 13,.26 0|c 0 8,.06 11,.16 2,.28 12,.64 7|n 0 30,.08 24,.16 -14,.28 24,.64 14|w 0 20,.08 -20,.2 20,.64 0|R 0 -10 8 0,.13 -8 9 9,.27 -18 10 0,.64 -9 8 0|L 0 8 -8 0,.13 13 -7 9,.28 13 -9 0,.64 9 -7 0", Arc(0.1f, 120f, 160f, 0.8f, 50f, 0f, 0f, true));
                    m.Steps = new[] { 0.02f, 0.26f, -92f }; m.Floor = (a, o, t) => a.NunSkid(o + new V2(-48f, 0f), o + new V2(-92f, 0f), new V2(1f, 0f), t - 0.18f); m.Air = (a, o, t, glow) => { a.NunWall(o, t - 0.08f, glow); a.NunDust(o + new V2(-92f, 0f), t - 0.25f, 1f, glow); }; break;
                case "burst-out":  // straight through them behind the wheels, and both flung open on the far side
                    m = New(id, "Break Through", 1, 0, 0.78f, 0.54f, "h 0 21 14 31,.08 12 14 31,.16 26 8 28,.27 26 6 28,.34 20 14 30,.42 20 19 30,.54 17 18 30,.76 15 9 30|a 0 0,.28 -780,.3 -800,.42 -630,.54 -612,.78 -658|p 0 66 30,.12 88 0,.24 88 0,.32 4 0,.56 4 0,.76 84 0|n 0 12,.14 18,.28 16,.38 62,.5 54,.62 10|=0",
                        "y .26 0,.52 -360|u .06 0,.14 4,.24 2,.36 8,.48 0|c 0 7,.08 12,.2 10,.34 3,.5 10,.78 8|n 0 14,.08 34,.2 48,.34 6,.5 22,.78 44|w 0 0,.78 24|R 0 -9 8 0,.08 -12 8 0,.18 10 8 5,.26 -12 9 0,.36 -4 8 6,.5 -13 9 0,.78 -11 8 0|L 0 9 -7 0,.08 14 -8 0,.18 -12 -8 5,.26 12 -9 0,.36 3 -8 6,.5 12 -9 0,.78 9 -8 0", Line(0.1f, 90f, 34f, 0.3f, 2f), Line(0.18f, 90f, 34f, 0.3f, 2f), Ring(0.38f, 0f, 132f, 0.9f, 24f, 0f, 0.45f));
                    m.Bat = t => t < 0.4f ? new[] { new Vector3(28f, 0f, 44f) } : new Vector3[0]; m.Steps = new[] { 0.06f, 0.3f, 150f }; m.Floor = (a, o, t) => a.NunSkid(o, o + new V2(140f, 0f), new V2(1f, 0f), t - 0.06f); m.Air = (a, o, t, glow) => { a.NunRush(o, new V2(1f, 0f), t - 0.04f, glow); a.NunGust(o + new V2(150f, 0f), t - 0.34f, 132f, Game.NunCrimson, glow); }; break;
                case "noose-in":  // the chain round the neck of the one at the back, and it's hauled in to the wheels
                    m = New(id, "Noose", 0, 1, 0.98f, 0.76f, "h 0 14 10 31,.07 2 15 38,.15 27 4 31,.32 27 4 30,.42 2 12 30,.56 -2 14 28,.72 21 14 31|a 0 70,.07 190,.15 0,.5 0,.56 -20,.98 -700|p 0 84 0,.5 60 0,.66 66 30|n 0 10,.09 14,.17 104,.3 100,.5 14,.98 12|H 0 9 13 27,.15 -2 18 30,.34 18 10 30,.44 4 14 28,.6 21 14 31|A 0 74,.4 60,.98 -840|P 0 84 0,.5 66 30|N 0 10,.6 12",
                        "u 0 0|c 0 6,.07 4,.16 12,.32 12,.44 9,.56 11,.98 7|n 0 20,.07 2,.16 42,.32 36,.44 -14,.58 -4,.98 14|w 0 24,.07 44,.16 -36,.32 -32,.44 42,.58 34,.98 0|R 0 -10 8 0,.16 -18 8 0,.34 -18 8 0,.58 -16 9 0,.98 -9 8 0|L 0 8 -7 0,.07 11 -7 6,.15 19 -7 0,.34 19 -7 0,.4 8 -8 4,.48 2 -9 0,.98 9 -7 0", Line(0.17f, 184f, 20f, 0.6f, 0.1f), Ring(0.6f, 66f, 44f, 0.5f, 6f, 0.7f));
                    m.Foe = 4; m.Held = (t, s) => { float u = (t - 0.3f) / 0.26f, v = Soft(u); return new NunHeld { On = t > 0.16f && t < 0.72f, Tied = t > 0.17f && t < 0.58f, At = new Vector3(Mathf.Lerp(s.X, 66f, v), Mathf.Lerp(s.Y, 2f, v), u > 0f && u < 1f ? 62f * u * (1f - u) : 0f) }; };
                    m.Air = (a, o, t, glow) => { a.NunCrack(o + new V2(158f, 8f), t - 0.165f, 1.1f, NunWind, glow); a.NunGrind(o + new V2(60f, 2f), t - 0.58f, 0.2f, glow); }; break;
                case "throw-out":  // the nearest one caught by the neck, once round on the end of the chain, and let go into the rest
                    m = New(id, "Hammer Throw", 1, 0, 1.08f, 0.84f, "h 0 21 14 31,.06 8 16 36,.13 26 4 31,.22 24 4 30,.5 24 3 31,.6 25 2 32,.72 20 8 31,1.04 16 9 31|a 0 120,.06 190,.13 0,.6 0,.7 -30,1.08 62|p 0 66 20,.1 84 0|n 0 12,.08 12,.14 24,.22 22,.5 34,.58 44,.72 40,.86 10|H 0 21 14 31,.14 8 8 30,.24 18 0 29,.5 20 1 29,.64 8 18 30,1.04 10 12 27|A 0 0,.14 40,1.08 74|P 0 66 30,.14 84 0|N 0 10",
                        "y .2 0,.27 24,.56 -360|u 0 0|c 0 7,.13 12,.22 13,.4 9,.56 13,.76 11,1.08 8|n 0 14,.13 34,.22 20,.4 -14,.56 34,.76 30,1.08 44|w 0 0,.06 30,.13 -24,.3 0,.56 -30,.76 -26,1.08 24|R 0 -9 8 0,.13 -15 8 0,.24 -14 10 0,.34 -2 10 5,.42 -11 11 0,.58 -16 9 0,.78 -16 9 0,1.08 -11 8 0|L 0 9 -7 0,.13 16 -7 0,.24 13 -10 0,.4 11 -11 0,.48 4 -9 6,.58 17 -8 0,.78 17 -8 0,1.08 9 -8 0", Line(0.15f, 100f, 22f, 0.5f, 0.1f), Ring(0.8f, 190f, 82f, 1.3f, 44f, 0.4f, 0f, true));
                    m.Foe = 0; m.Held = (t, s) =>
                    {
                        if (t < 0.14f || t > 0.95f) return default(NunHeld); if (t < 0.25f) return new NunHeld { On = true, Tied = true, At = new Vector3(s.X, s.Y, 0f) };
                        if (t < 0.58f) { float u = Soft((t - 0.25f) / 0.33f * 0.85f + 0.02f) / Soft(0.87f), a = -MathX.Tau * u, r = 78f + 18f * u; return new NunHeld { On = true, Tied = true, At = new Vector3(r * Mathf.Cos(a), r * Mathf.Sin(a) + s.Y * (1f - u), 26f * Mathf.Clamp01(u * 4f)) }; }
                        float v = Mathf.Clamp01((t - 0.58f) / 0.22f); return new NunHeld { On = true, At = new Vector3(Mathf.Lerp(96f, 190f, v), 0f, t < 0.8f ? 26f * (1f - v) + 84f * v * (1f - v) : 0f) };
                    };
                    m.Floor = (a, o, t) => a.NunShock(o + new V2(190f, 0f), t - 0.8f, 82f, Game.NunCrimson); m.Air = (a, o, t, glow) => { a.NunGust(o, t - 0.3f, 104f, Game.NunCrimson, glow); a.NunRing(o + new V2(190f, 0f), t - 0.8f, 82f, Game.NunCrimson, glow); }; break;
                case "rotor-in":  // both overhead like the blades of a helicopter: up, over them, and down on the other side
                    m = New(id, "Rotor", 0, 1, 1.04f, 0.82f, "h 0 14 10 31,.14 8 9 50,.3 5 8 56,.66 5 8 56,.78 14 15 36,1.04 21 14 31|a 0 60,.1 20,.72 -1500,1.04 -2200|p 0 84 0,.16 4 0,.66 4 0,.84 66 30|n 0 10,.2 34,.66 34,.8 12|H 0 9 13 27,.14 2 9 46,.3 0 8 50,.66 0 8 50,.78 14 15 36,1.04 21 14 31|A 0 74,.1 200,.72 -1320,1.04 -2020|P 0 84 0,.16 4 0,.66 4 0,.84 66 30|N 0 10,.2 34,.66 34,.8 12",
                        "u .12 0,.3 44,.46 52,.6 40,.74 0|c 0 8,.12 15,.26 -3,.6 -2,.74 15,1.04 7|n 0 30,.12 20,.3 4,.6 10,.74 32,1.04 14|w 0 20,.14 0,1.04 0|s 0 0,.3 -6,.46 6,.6 0|R 0 -10 8 0,.12 -9 9 0,.3 -6 6 12,.58 -2 7 8,.74 -11 12 0,1.04 -9 8 0|L 0 8 -8 0,.12 9 -9 0,.3 3 -6 18,.58 8 -7 10,.74 11 -12 0,1.04 9 -7 0", Ring(0.74f, 0f, 116f, 0.9f, 42f, 0f, 0f, true));
                    m.Steps = new[] { 0.14f, 0.72f, 112f }; m.Floor = (a, o, t) => a.NunShock(o + new V2(112f, 0f), t - 0.74f, 116f, NunWind); m.Air = (a, o, t, glow) => { a.NunLiftAir(o, t - 0.12f, glow); a.NunRing(o + new V2(112f, 0f), t - 0.74f, 116f, NunWind, glow); }; break;
                case "fall-out":  // straight up off the wheels, and both brought down out of it
                    m = New(id, "Hammerfall", 1, 0, 1.06f, 0.82f, "h 0 21 14 31,.14 14 12 20,.3 4 9 54,.44 -8 8 50,.54 26 5 22,.8 25 5 22,1.04 16 9 31|a 0 0,.16 -500,.3 -620,.44 -520,.54 -726,.8 -728,1.06 -658|p 0 66 30,.16 88 0|n 0 12,.3 20,.46 24,.56 32,.78 28,.92 10|k .5 0,.56 1,.76 1,.86 0|=0",
                        "u .14 0,.3 44,.42 48,.48 34,.54 0|c 0 7,.13 15,.28 -4,.44 0,.54 16,.8 14,1.06 8|n 0 14,.13 36,.3 -14,.44 -36,.54 56,.8 48,1.06 44|w 0 0,.8 0,1.06 24|s 0 0|R 0 -9 8 0,.13 -10 9 0,.3 -12 7 10,.44 -14 8 16,.54 -14 11 0,.82 -14 11 0,1.06 -11 8 0|L 0 9 -7 0,.13 10 -9 0,.3 0 -7 18,.44 -4 -8 20,.54 13 -11 0,.82 13 -11 0,1.06 9 -8 0", Ring(0.56f, 52f, 122f, 1.6f, 40f, 0.6f, 0.3f, true));
                    m.Steps = new[] { 0.3f, 0.54f, 30f }; m.Floor = (a, o, t) => a.NunShock(o + new V2(96f, 0f), t - 0.55f, 122f, Game.NunCrimson); m.Air = (a, o, t, glow) => { a.NunDust(o, t - 0.15f, 1f, glow); a.NunRing(o + new V2(96f, 0f), t - 0.55f, 122f, Game.NunCrimson, glow); }; break;
                default: throw new Exception("no Nunchaku move " + id);
            }
            return m;
        }
        public static readonly Rgba NunWind = new Rgba(0.5f, 0.93f, 1f);
    }

    public partial class ArenaApp
    {
        public class NunPress { public NunMove M; public float At; public V2 O; public int Swats; }
        public static bool NunOn; public static readonly List<NunPress> NunPressed = new List<NunPress>(); public static readonly Dictionary<int, float> NunLifts = new Dictionary<int, float>(); public static Enemy NunTied;
        public class NunBolt { public V2 From; public Enemy To; public float T; public bool Done, Me; public float Trip => Mathf.Max(0.05f, (To.Pos - From).Length / 720f); }
        public static readonly List<NunBolt> NunBolts = new List<NunBolt>(); readonly Vector3[] nunHub = new Vector3[2], nunA = new Vector3[2], nunB = new Vector3[2]; readonly float[] nunRim = new float[2], nunSpin = new float[2];
        static NjMove[] nunToday;
        static void NunKeep() { if (nunToday == null) { var f = NjFire[WeaponId.Nunchaku]; nunToday = new[] { f[0], f[1], f[2], f[3], NjAlts[WeaponId.Nunchaku].Go }; } }
        public static string NunBodyToday(int i) => "=" + i;
        public static void NunBody(string s) { NunKeep(); NjFire[WeaponId.Nunchaku][0] = s[0] == '=' ? nunToday[s[1] - '0'] : (NjMove)s; }
        static bool NunLift(Enemy e, out float z) => NunLifts.TryGetValue(e.Id, out z);
        static Rgba NunCol(int stance) => stance == 0 ? Game.NunCrimson : NunMocks.NunWind;

        // --- Both chucks, held and swung: what the move (or the stance) has them do, going on from wherever they were ------------------------------------------
        readonly NunArm[] nunLast = new NunArm[2], nunOff = new NunArm[2]; readonly List<Vector2>[] nunTurned = { new List<Vector2>(), new List<Vector2>() }; readonly float[] nunFast = new float[2]; int nunKey = -1; float nunSet = -9f, nunSaw = -9f;

        bool NunMockDraw(Player p, float t)
        {
            if (!NunOn || p.Id != game.MyId || p.Weapon.Id != WeaponId.Nunchaku) return false;
            float now = KtClock, dt = Mathf.Clamp(now - nunSaw, 0f, 0.05f); NunPress n = NunPressed.Count == 0 ? null : NunPressed[NunPressed.Count - 1]; float age = n == null ? 9f : now - n.At; bool busy = n != null && age < n.M.Dur; int stance = p.NunGuard ? 1 : 0, key = busy ? NunPressed.Count * 2 : NunPressed.Count * 2 + 1;
            Func<int, NunArm> src = h => busy ? n.M.Arm(h, Mathf.Max(0f, age)) : NunMocks.Rest(stance, h, now); var arm = new NunArm[2];
            if (key != nunKey) { bool born = nunKey < 0; nunKey = key; nunSet = now; for (int h = 0; h < 2; h++) { var s = src(h); var off = born ? default(NunArm) : nunLast[h].Plus(s, -1f); off.A -= 360f * Mathf.Round(off.A / 360f); nunOff[h] = off; if (!born) for (int i = 0; i < nunTurned[h].Count; i++) nunTurned[h][i] += new Vector2(0f, s.A + off.A - nunLast[h].A); } }
            float left = 1f - KtSoft((now - nunSet) / 0.1f); float u = p.Def.BodyR / 18f * MsHeroU; V2 f = V2.FromAngle(p.Aim), sd = new V2(-f.Y, f.X); bool link = busy && n.M.Link(age);
            if (!WpPose(p.Disp, 1f, "NunStick")) return true;
            Func<Vector3, V2> flat = v => p.Disp + (f * v.x + sd * v.y) * u; Action<string, Vector3, Vector3, float> part = (name, at, way, mark) => { wpZ = (at.z - MsHeldZ) * u; wpSlope = way.z; WpAdd(name, flat(at), f * way.x + sd * way.y, 1f, mark); wpSlope = 0f; };
            Action<Vector3, Vector3> chain = (a, b) => { wpZ = (a.z - MsHeldZ) * u; WpChain(flat(a), flat(b), 0f, 3.6f, 0.52f, "ChainLink", (b.z - a.z) * u); }; const float stick = 24f / 1.04f;
            for (int h = 0; h < 2; h++)
            {
                float side = h == 0 ? 1f : -1f; var m = src(h).Plus(nunOff[h], left); nunLast[h] = m; arm[h] = m; var was = nunTurned[h];
                if (was.Count == 0 || now > was[was.Count - 1].x) was.Add(new Vector2(now, m.A)); while (was.Count > 30) was.RemoveAt(0);
                Func<float, float> ago = s => { float w = now - s; for (int i = was.Count - 1; i > 0; i--) if (was[i - 1].x <= w) return Mathf.Lerp(was[i - 1].y, was[i].y, (w - was[i - 1].x) / Mathf.Max(0.0001f, was[i].x - was[i - 1].x)); return was[0].y; };
                float lag = m.A - ago(0.045f), fast = Mathf.Max(KtSoft((Mathf.Abs(lag) - 6f) / 14f), m.K); nunFast[h] += (fast - nunFast[h]) * (1f - Mathf.Exp(-dt * (fast > nunFast[h] ? 60f : 11f)));
                Vector3 hand = new Vector3(m.X, side * m.Y, m.Z), rod = m.Way(side, m.A), end = hand + rod * stick, loose = Vector3.Lerp(new Vector3(0.12f, 0.1f * side, -1f).normalized, m.Way(side, m.A - lag * 1.15f * (1f - m.K)), nunFast[h]).normalized;
                float spin = Mathf.Clamp01((Mathf.Abs(lag) / 0.045f - 850f) / 450f) * (p.NunGuard ? 1f : 0f); nunSpin[h] += (spin - nunSpin[h]) * (1f - Mathf.Exp(-dt * 16f)); if (h == 1 && link) nunSpin[h] = 0f; nunRim[h] = (2f * stick + m.N) * (link ? 1.5f : 1f) * u; nunHub[h] = Nv(flat(hand), hand.z * u);
                Vector3 w0 = m.Way(side, 0f), w1 = m.Way(side, 90f); nunA[h] = Nv(flat(hand + w0), (hand.z + w0.z) * u) - nunHub[h]; nunB[h] = Nv(flat(hand + w1), (hand.z + w1.z) * u) - nunHub[h];
                float sink = 0f; if (njBodies.TryGetValue(unchecked(p.Id + pwSalt), out var body)) sink = 0.75f * body.K.Now[KtCrouch] - body.K.Now[TmCut] - body.K.Now[KtUp];  // (how much lower the pose holds it all)
                if (h == 1 && link) { wpZ = (hand.z - MsHeldZ) * u; wpSlope = rod.z; WpArm(-1, flat(hand), f * rod.x + sd * rod.y); wpSlope = 0f; continue; }  // (the left's two sticks are on the end of the right's chain)
                Vector3 tied = Vector3.zero; bool noose = h == 0 && NunTied != null; if (noose) { V2 d = NunTied.Disp - p.Disp; tied = new Vector3(d.Dot(f) / u, d.Dot(sd) / u, (NunLifts.TryGetValue(NunTied.Id, out var up) ? up : 0f) / u + 31f + sink); float yaw = body == null ? 0f : -body.K.Now[KtYaw] * Mathf.Deg2Rad; tied = new Vector3(tied.x * Mathf.Cos(yaw) - tied.y * Mathf.Sin(yaw), tied.x * Mathf.Sin(yaw) + tied.y * Mathf.Cos(yaw), tied.z); rod = (tied - hand).normalized; end = hand + rod * stick; loose = rod; }
                part("NunStick", end, -rod, 1f); Vector3 from = end;
                if (noose) { chain(end, tied - rod * 7f); const int N = 12; for (int i = 0; i < N; i++) { float a = MathX.Tau * i / N; Vector3 r = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f) * 8f; wpRoll = i % 2 * 1.57f; part("ChainLink", tied + r, new Vector3(-Mathf.Sin(a), Mathf.Cos(a), 0f), 1.1f); } wpRoll = 0f; part("NunStick", tied + new Vector3(-2f, 8f, 0f), new Vector3(-0.3f, 0.5f, -0.8f).normalized, 1f); }
                else for (int i = 0; i < (link ? 3 : 1); i++)
                {
                    Vector3 way = i == 0 && !link ? loose : m.Way(side, m.A - (m.A - ago(0.03f + 0.03f * i)) * 1.1f); float low = 3f + sink; if (from.z + way.z * (m.N + stick) < low) way.z = Mathf.Min(0f, (low - from.z) / (m.N + stick)); way = way.normalized;  // (over the floor, never in it)
                    Vector3 to = from + way * m.N; chain(from, to); part("NunStick", to, way, i == (link ? 2 : 0) ? h == 0 ? 1.0001f : 1.0002f : 1f); from = to + way * stick;
                }
                wpZ = (hand.z - MsHeldZ) * u; wpSlope = rod.z; WpArm(h == 0 ? 1 : -1, flat(hand), f * rod.x + sd * rod.y); wpSlope = 0f;
            }
            wpZ = wpSlope = wpRoll = 0f; WpDone(); nunSaw = now; if (p.NunGuard) DrawNunPips(p, t); return true;
        }

        // --- The wake: each loose stick's own path through the air (WeaponBlender.cs's copy tells where it was drawn) ------------------------------
        struct NunAt { public Vector3 In, Tip; public float T, E; public int Stance; }
        readonly List<NunAt>[] nunPath = { new List<NunAt>(), new List<NunAt>() };
        const float NunLife = 0.15f;

        void NunMockSee(Player p, WpItem w, Vector3 at, Vector3 x)
        {
            if (!NunOn || w.G == null || w.G.Name != "NunStick" || w.Sx == 1f || p.Id != game.MyId) return; var path = nunPath[w.Sx > 1.00015f ? 1 : 0];
            float now = KtClock, u = w.Px / mU; Vector3 tip = M3W(at + x * (24f * u)), root = M3W(at); if (path.Count > 0 && path[path.Count - 1].T >= now) return;
            float e = 0f; if (path.Count > 0) { var l = path[path.Count - 1]; e = Mathf.Clamp01(((tip - l.Tip).magnitude / Mathf.Max(0.004f, now - l.T) - 320f) / 650f); }
            path.Add(new NunAt { In = root, Tip = tip, T = now, E = e, Stance = p.NunGuard ? 1 : 0 }); while (path.Count > 0 && now - path[0].T > NunLife) path.RemoveAt(0);
        }

        void NunWake(List<NunAt> path, bool glow)
        {
            if (path.Count < 2) return; EfBegin(game.Players[game.MyId].Disp); const int cut = 5;
            for (int i = 1; i < path.Count; i++)
            {
                NunAt a = path[Mathf.Max(0, i - 2)], b = path[i - 1], c = path[i], d = path[Mathf.Min(path.Count - 1, i + 1)]; if (b.E + c.E < 0.02f) continue; Rgba body = NunCol(c.Stance), edge = body.Mix(Rgba.White, 0.75f);
                Vector3 p0 = b.In, p1 = b.Tip; float ea = b.E * Mathf.Clamp01(1f - (KtClock - b.T) / NunLife);
                for (int k = 1; k <= cut; k++)
                {
                    float u = k / (float)cut, e = Mathf.Lerp(b.E, c.E, u) * Mathf.Clamp01(1f - (KtClock - Mathf.Lerp(b.T, c.T, u)) / NunLife); Vector3 q0 = NodCurve(a.In, b.In, c.In, d.In, u), q1 = NodCurve(a.Tip, b.Tip, c.Tip, d.Tip, u); EfSliceAt(new V2((p1.x + q1.x) * 0.5f, (p1.y + q1.y) * 0.5f));
                    Vector3 pe = Vector3.Lerp(p0, p1, 1f - 0.16f * ea), qe = Vector3.Lerp(q0, q1, 1f - 0.16f * e), pi = Vector3.Lerp(p1, p0, ea), qi = Vector3.Lerp(q1, q0, e);
                    if (glow) TmStrip(pi, qi, q1, p1, body.WithAlpha(0f), body.WithAlpha(0f), body.WithAlpha(0.5f * e), body.WithAlpha(0.5f * ea));
                    else { TmStrip(pi, qi, q1, p1, body.WithAlpha(0.02f), body.WithAlpha(0.02f), body.WithAlpha(0.62f * e), body.WithAlpha(0.62f * ea)); TmStrip(pe, qe, q1, p1, edge.WithAlpha(0.3f * ea), edge.WithAlpha(0.3f * e), edge.WithAlpha(0.95f * e), edge.WithAlpha(0.95f * ea)); }
                    p0 = q0; p1 = q1; ea = e;
                }
            }
            EfEnd();
        }

        /// The wheels as a guard: a clear rim round each, brighter the more shots it has turned round, and lit up as it turns one.
        void NunGuardLook(bool glow)
        {
            var me = game.Players[game.MyId]; float load = me.NunSwats / (float)Game.NunSwatCap, hit = 0f; foreach (var b in NunBolts) if (!b.Me && KtClock >= b.T) hit = Mathf.Max(hit, 1f - (KtClock - b.T) / 0.16f);
            for (int h = 0; h < 2; h++)
            {
                float on = nunSpin[h]; if (on < 0.03f) continue; float r = nunRim[h] / (me.Def.BodyR / 18f * MsHeroU); Rgba c = NunMocks.NunWind.Mix(Rgba.White, 0.25f + 0.45f * hit); const int N = 36; EfBegin(me.Disp, 4f);
                for (int i = 0; i < N; i++)
                {
                    float a0 = i * MathX.Tau / N, a1 = (i + 1) * MathX.Tau / N; Vector3 d0 = nunA[h] * Mathf.Cos(a0) + nunB[h] * Mathf.Sin(a0), d1 = nunA[h] * Mathf.Cos(a1) + nunB[h] * Mathf.Sin(a1), p0 = nunHub[h] + d0 * r, p1 = nunHub[h] + d1 * r, q0 = nunHub[h] + d0 * (r * 0.45f), q1 = nunHub[h] + d1 * (r * 0.45f);
                    float al = on * (glow ? 0.06f + 0.1f * load + 0.2f * hit : 0.07f + 0.07f * load + 0.15f * hit); TmStrip(q0, q1, p1, p0, c.WithAlpha(0f), c.WithAlpha(0f), c.WithAlpha(al), c.WithAlpha(al));
                    if (!glow) EfBar(p0, p1, 1.1f + 1f * load + 1f * hit, 1.1f + 1f * load + 1f * hit, c.WithAlpha(on * (0.38f + 0.4f * load)), c.WithAlpha(on * (0.38f + 0.4f * load)));
                }
                EfEnd();
            }
        }

        /// A shot turned round: the flash where the wheel met it, and the bolt going back to whoever's nearest.
        void NunBoltLook(NunBolt b, bool glow)
        {
            float a = KtClock - b.T, trip = b.Trip; if (a < 0f || a > trip + 0.2f || b.From.IsZero) return; Rgba c = NunMocks.NunWind; V2 to = b.To.Pos, d = (to - b.From).Normalized(); if (!b.Me) NunCrack(b.From, a, 0.62f, c, glow);
            if (a < trip) { V2 at = b.From + (to - b.From) * (a / trip); float len = Mathf.Min((at - b.From).Length, 46f); EfBegin(at, 27f); NodLens(Nv(at - d * len, 27f), Nv(at + d * 9f, 27f), glow ? 11f : 5f, c.WithAlpha(glow ? 0.55f : 0.95f)); if (!glow) NodLens(Nv(at - d * (len * 0.5f), 27f), Nv(at + d * 9f, 27f), 2.6f, Rgba.White); EfPuff(at, 27f, glow ? 11f : 4.5f, (glow ? c : Rgba.White).WithAlpha(0.9f)); EfEnd(); }
            else NunCrack(to - d * 8f, a - trip, 0.7f, c, glow);
        }

        void NunMockFx(bool glow) { if (!NunOn) return; NunGuardLook(glow); foreach (var b in NunBolts) NunBoltLook(b, glow); NunWake(nunPath[0], glow); NunWake(nunPath[1], glow); foreach (var n in NunPressed) { float t = KtClock - n.At; if (t >= 0f && t < n.M.Dur + 0.9f) n.M.Air?.Invoke(this, n.O, t, glow); } }
        void NunMockFloor() { if (!NunOn) return; foreach (var n in NunPressed) { float t = KtClock - n.At; if (t >= 0f && t < n.M.Dur + 1.1f) n.M.Floor?.Invoke(this, n.O, t); } }

        // --- What the moves throw up (from a place on the floor, `a` seconds since; `glow`: the additive pass). NodOut, Nv, NodLens, NodDust ...: ShotNodMock.cs -----------
        /// The crack of a stick at the end of its chain: a small star and sparks going on.
        public void NunCrack(V2 c, float a, float k, Rgba col, bool glow)
        {
            if (a < 0f || a > 0.2f) return; float u = a / 0.2f, r = k * (14f + 16f * NodOut(u)); EfBegin(c, 27f); Vector3 m = Nv(c, 27f); Vector3 up = new Vector3(0f, 0f, 1f), ac = new Vector3(0.4f, 1f, 0f).normalized, fw = new Vector3(1f, 0f, 0f);
            foreach (var d in new[] { up, ac, (up + ac).normalized * 0.6f, (up - ac).normalized * 0.6f }) NodLens(m - d * r, m + d * r, (glow ? 7f : 3.4f) * (1f - u), (glow ? col : Rgba.White).WithAlpha((glow ? 0.5f : 0.95f) * (1f - u)));
            NodLens(m, m + fw * (r * 1.7f), (glow ? 9f : 4.4f) * (1f - u), (glow ? col : col.Mix(Rgba.White, 0.5f)).WithAlpha(1f - u)); EfPuff(c, 27f, k * 13f * (1f - u), (glow ? col : Rgba.White).WithAlpha(0.7f * (1f - u))); EfEnd();
        }

        /// The air a full turn throws out: a low ring, and streaks going round in it.
        public void NunGust(V2 c, float a, float r, Rgba col, bool glow)
        {
            if (a < 0f || a > 0.42f) return; float u = a / 0.42f, f = 1f - u; EfBegin(c, 6f); EfWave(c, r * (0.45f + 0.55f * NodOut(u)), (glow ? 17f : 12f) * f, col.WithAlpha((glow ? 0.3f : 0.6f) * f));
            for (int k = 0; k < 6; k++) { float a0 = -a * 9f + k * MathX.Tau / 6f, rr = r * (0.5f + 0.48f * NodOut(u)), z = 16f + 7f * (k % 3); Vector3 was = Vector3.zero; for (int i = 0; i <= 14; i++) { float w = i / 14f; Vector3 q = Nv(c + V2.FromAngle(a0 + 0.8f * w) * rr, z); if (i > 0) EfBar(was, q, (glow ? 5f : 2.4f) * (1f - w), (glow ? 5f : 2.4f) * (1f - w), col.Mix(Rgba.White, 0.4f).WithAlpha(0.7f * f * (1f - w)), col.WithAlpha(0.5f * f * (1f - w))); was = q; } }
            EfEnd(); NodDust(c, a, 1.1f, glow);
        }

        /// A beat of the Drumroll: a dent with cracks in the floor, and what jumps out of it.
        public void NunBeat(V2 c, float a, float k)
        {
            if (a < 0f || a > 0.5f) return; float f = Mathf.Clamp01((0.5f - a) / 0.35f), g = NodOut(a / 0.08f), hot = Mathf.Clamp01(1f - a / 0.3f); int id = (int)c.X;
            for (int i = 0; i < 5; i++) { float w = i * MathX.Tau / 5f + 0.5f * EfNoise(i + id); V2 m = c + V2.FromAngle(w) * (k * g * (8f + 3f * EfNoise(i * 3 + id))), e = m + V2.FromAngle(w + 0.7f * EfNoise(i * 7 + id)) * (k * g * (8f + 4f * EfNoise(i * 5 + id))); Line(c, m, 1.9f * k, new Rgba(0.02f, 0.02f, 0.03f, 0.6f * f)); Line(m, e, 1f * k, new Rgba(0.02f, 0.02f, 0.03f, 0.5f * f)); if (hot > 0f) Line(c, m, 1f * k, Game.NunCrimson.WithAlpha(hot)); }
        }
        public void NunBeatAir(V2 c, float a, float k, bool glow)
        {
            if (a < 0f || a > 0.34f) return; float u = a / 0.34f, f = 1f - u; EfBegin(c, 4f); EfWave(c, k * 34f * NodOut(u), (glow ? 14f : 10f) * f * k, Game.NunCrimson.WithAlpha((glow ? 0.35f : 0.65f) * f)); if (a < 0.07f) EfPuff(c, 9f, k * 17f * (1f - a / 0.09f), (glow ? Game.NunCrimson : Rgba.White).WithAlpha(0.8f));
            if (!glow) for (int i = 0; i < 6; i++) { V2 q = c + V2.FromAngle(i * 1.05f + c.X) * (6f + 26f * k * u); EfShard(Nv(q, Mathf.Max(1f, 4f + 70f * k * u * (1f - u))), 3f * k, a * 11f + i, NodStone); } EfEnd();
        }

        /// A slam: cracks under it, and the ring it sends out.
        public void NunDust(V2 c, float a, float k, bool glow) { NodDust(c, a, k, glow); }  // (the Nodachi's own, lent)
        public void NunSkid(V2 a, V2 b, V2 f, float t) { NodSkid(a, b, f, t); }
        public void NunRush(V2 o, V2 f, float t, bool glow) { NodRush(o, f, t, glow); }

        public void NunShock(V2 c, float a, float r, Rgba col)
        {
            if (a < 0f || a > 1.1f) return; float f = Mathf.Clamp01((1.1f - a) / 0.6f), g = NodOut(a / 0.1f), hot = Mathf.Clamp01(1f - a / 0.5f); var ink = new Rgba(0.02f, 0.02f, 0.03f, 0.88f * f);
            for (int i = 0; i < 9; i++) { float w = i * MathX.Tau / 9f + 0.3f * EfNoise(i); V2 was = c; for (int k = 1; k <= 4; k++) { w += 0.42f * EfNoise(i * 13 + k * 5); V2 to = was + V2.FromAngle(w) * (g * r * (0.15f + 0.03f * EfNoise(i * 3 + k))); float wide = 4.6f - k; Line(was, to, wide, ink); if (hot > 0f) Line(was, to, wide * 0.4f, col.WithAlpha(hot * (1.1f - 0.2f * k))); if (k == 2 && i % 2 == 0) Line(to, to + V2.FromAngle(w + 0.8f) * (g * r * 0.12f), 1.5f, ink); was = to; } }
            Circle(c, 9f * g, ink, 14);
        }
        public void NunRing(V2 c, float a, float r, Rgba col, bool glow)
        {
            if (a < 0f || a > 0.7f) return; float u = Mathf.Clamp01(a / 0.38f), f = 1f - u; EfBegin(c, 6f); EfWave(c, r * NodOut(u), (glow ? 34f : 26f) * f, col.WithAlpha((glow ? 0.35f : 0.7f) * f)); if (!glow) EfWave(c, r * 0.97f * NodOut(u), 9f * f, Rgba.White.WithAlpha(0.8f * f)); if (a < 0.11f) EfPuff(c, 10f, 38f * (1f - a / 0.14f), (glow ? col : Rgba.White).WithAlpha(0.85f * (1f - a / 0.11f)));
            if (!glow) for (int i = 0; i < 16; i++) { float v = a / (0.5f + 0.14f * EfNoise(i)); if (v >= 1f) continue; V2 q = c + V2.FromAngle(i * 2.4f) * (10f + 62f * NodOut(v)); EfLevel(Mathf.Max(0.5f, 3f + 96f * v * (1f - v) * (1f + 0.4f * EfNoise(i * 3)))); EfRock(q, i % 3 == 0 ? 6f : 3.4f, i * 1.7f, NodStoneDark, NodStone, NodStoneLite, col.WithAlpha(0.6f * (1f - v)), 1f); } EfEnd(); NodDust(c, a, 1.5f, glow);
        }

        /// Thunderclap: what goes out ahead of the two sticks meeting: hoops of air, and a fan of light.
        public void NunClap(V2 o, float a, bool glow)
        {
            if (a < 0f || a > 0.6f) return; V2 c = o + new V2(102f, 0f); Rgba col = Game.NunCrimson; EfBegin(c, 28f); if (a < 0.14f) { float u = a / 0.14f; EfPuff(c, 28f, 46f * (1f - u), (glow ? col : Rgba.White).WithAlpha(0.95f * (1f - u))); for (int i = 0; i < 8; i++) { float w = i * MathX.Pi / 8f; Vector3 d = new Vector3(0.35f * Mathf.Sin(w * 2f), Mathf.Cos(w), Mathf.Sin(w)) * ((i % 2 == 0 ? 64f : 38f) * (0.4f + 0.6f * NodOut(u))); NodLens(Nv(c, 28f) - d, Nv(c, 28f) + d, (glow ? 9f : 4.5f) * (1f - u), (glow ? col : Rgba.White).WithAlpha(1f - u)); } }
            for (int k = 0; k < 3; k++)  // the air it drives ahead: three crescents, one over another
            {
                float b = a - 0.045f * k; if (b < 0f || b > 0.42f) continue; float u = b / 0.42f, f = (1f - u) * (1f - 0.22f * k), r = 84f + 104f * NodOut(u), half = 0.5f + 0.34f * NodOut(u); Rgba e = k == 0 ? Rgba.White : col.Mix(Rgba.White, 0.35f); const int N = 24;
                for (int i = 0; i < N; i++)
                {
                    float v0 = -1f + 2f * i / N, v1 = -1f + 2f * (i + 1f) / N; Func<float, float, float, Vector3> at = (v, back, z) => { float w = 1f - v * v; return Nv(o + V2.FromAngle(v * half) * (r - back * w), 4f + z * (0.25f + 0.75f * w)); }; EfSliceAt(new V2(at(v0, 0f, 0f).x, at(v0, 0f, 0f).y));
                    TmStrip(at(v0, 26f, 4f), at(v1, 26f, 4f), at(v1, 0f, 46f), at(v0, 0f, 46f), col.WithAlpha(0f), col.WithAlpha(0f), col.WithAlpha((glow ? 0.35f : 0.6f) * f), col.WithAlpha((glow ? 0.35f : 0.6f) * f));
                    if (!glow) EfBar(at(v0, 0f, 46f), at(v1, 0f, 46f), 4.5f * f * (1f - v0 * v0) + 0.3f, 4.5f * f * (1f - v1 * v1) + 0.3f, e.WithAlpha(0.9f * f), e.WithAlpha(0.9f * f));
                }
            }
            if (!glow) for (int i = 0; i < 18; i++) { float v = a / (0.34f + 0.12f * EfNoise(i)); if (v >= 1f) continue; V2 d = V2.FromAngle(0.75f * EfNoise(i * 3)); Vector3 q = Nv(c + d * (20f + 130f * NodOut(v)), 26f + 22f * EfNoise(i * 7) * v), w = Nv(c + d * (20f + 130f * NodOut(v) - 26f * (1f - v)), 26f + 18f * EfNoise(i * 7) * v); EfBar(q, w, 2.6f * (1f - v), 0.3f, new Rgba(1f, 0.85f, 0.75f, 1f - v), col.WithAlpha(0f)); }
            EfEnd(); NodDust(c, a, 1.4f, glow);
        }
        public void NunFans(V2 o, float a) { if (a < 0f || a > 0.4f) return; float g = NodOut(a / 0.16f), f = Mathf.Clamp01((0.4f - a) / 0.3f); for (int i = -3; i <= 3; i++) { V2 d = V2.FromAngle(i * 0.24f + 0.04f * EfNoise(i + 9)); float r1 = 98f + (44f + 16f * EfNoise(i + 20)) * g; Line(o + d * 98f, o + d * r1, 2.2f, new Rgba(0.02f, 0.02f, 0.03f, 0.5f * f)); Line(o + d * 98f, o + d * r1, 1.3f, Game.NunCrimson.WithAlpha(Mathf.Clamp01(1f - a / 0.45f))); } }

        /// The Twin Counter's lash, as the game has it.
        public void NunLash(V2 o, float a, float r, bool glow) { if (a < 0f || a > 0.3f) return; float u = a / 0.3f; EfBegin(o + new V2(r * 0.5f, 0f), 27f); for (int s = -1; s <= 1; s += 2) { NodLens(Nv(o + new V2(40f, 7f * s), 27f), Nv(o + new V2(r, 3f * s), 27f), (glow ? 13f : 7f) * (1f - u), NunMocks.NunWind.WithAlpha((glow ? 0.45f : 0.75f) * (1f - u))); if (!glow) NodLens(Nv(o + new V2(40f, 7f * s), 27f), Nv(o + new V2(r, 3f * s), 27f), 2.6f * (1f - u), Rgba.White.WithAlpha(1f - u)); } EfEnd(); }

        /// The Buzzsaw biting: sparks thrown back off the rim for `dur`.
        public void NunGrind(V2 c, float a, float dur, bool glow)
        {
            if (a < 0f || a > dur + 0.16f) return; EfBegin(c, 24f); if (a < dur) EfPuff(c, 24f, (glow ? 15f : 7f) * (0.8f + 0.3f * Mathf.Sin(a * 130f)), (glow ? NunMocks.NunWind : Rgba.White).WithAlpha(0.75f));
            for (int i = 0; i < 40; i++) { float b = a - dur * i / 40f, v = b / (0.13f + 0.04f * EfNoise(i)); if (v < 0f || v >= 1f) continue; Vector3 d = new Vector3(-0.35f + 0.9f * EfNoise(i * 3), 0.9f * EfNoise(i * 5), 0.55f + 0.5f * EfNoise(i * 7)).normalized, q = Nv(c, 24f) + d * (64f * v) - new Vector3(0f, 0f, 34f * v * v); EfBar(q, q - d * (15f * (1f - v)), (glow ? 4f : 2.2f) * (1f - v), 0.3f, (i % 3 == 0 ? NunMocks.NunWind : new Rgba(1f, 0.88f, 0.55f)).WithAlpha(1f - v), new Rgba(1f, 0.6f, 0.3f, 0f)); } EfEnd();
        }
        public void NunScore(V2 a, V2 b, float t) { if (t < 0f || t > 0.9f) return; float f = Mathf.Clamp01((0.9f - t) / 0.6f), g = NodOut(t / 0.16f); for (int s = -1; s <= 1; s += 2) { V2 o = new V2(0f, 6f * s); Line(a + o, V2.Lerp(a, b, g) + o, 3.6f, new Rgba(0.02f, 0.02f, 0.03f, 0.8f * f)); if (t < 0.4f) Line(a + o, V2.Lerp(a, b, g) + o, 1.3f, NunMocks.NunWind.WithAlpha(1f - t / 0.4f)); } }

        /// Gate: two walls of air going out from the middle.
        public void NunWall(V2 o, float a, bool glow)
        {
            if (a < 0f || a > 0.36f) return; float u = a / 0.36f, f = 1f - u; Rgba col = NunMocks.NunWind; EfBegin(o, 6f);
            for (int k = 0; k < 3; k++) { float r = 56f + 78f * NodOut(u) - 13f * k, z = 12f + 12f * k; Vector3 was = Vector3.zero; for (int i = 0; i <= 22; i++) { float w = -1.35f + 2.7f * i / 22f, edge = Mathf.Sin(MathX.Pi * (0.04f + 0.92f * i / 22f)); Vector3 q = Nv(o + V2.FromAngle(w) * r, z); if (i > 0) EfBar(was, q, (glow ? 11f : 5f) * f * edge, (glow ? 11f : 5f) * f * edge, (k == 0 && !glow ? Rgba.White : col).WithAlpha((glow ? 0.3f : 0.75f) * f), (k == 0 && !glow ? Rgba.White : col).WithAlpha((glow ? 0.3f : 0.75f) * f)); was = q; } }
            if (!glow) for (int i = 0; i < 14; i++) { float v = Mathf.Min(1f, u * (1.1f + 0.3f * EfNoise(i))); V2 q = o + V2.FromAngle(-1.3f + 2.6f * i / 13f) * (60f + 74f * NodOut(v)); EfPuff(q, 5f + 8f * v, 6f + 8f * v, NodDirt.WithAlpha(0.3f * (1f - v))); } EfEnd();
        }

        /// Crosswind: streaks and dust going round and in.
        public void NunPull(V2 o, float a, float dur, bool glow)
        {
            if (a < 0f || a > dur + 0.1f) return; float on = Mathf.Clamp01(a * 7f) * Mathf.Clamp01((dur + 0.1f - a) * 7f); V2 c = game.Players[game.MyId].Disp; Rgba col = NunMocks.NunWind; EfBegin(c, 8f);
            for (int k = 0; k < 12; k++) { float v = Mathf.Repeat(a * 2.1f + k * 0.382f, 1f), r0 = 158f - 96f * v, a0 = -a * 8f + k * 2.4f, z = 8f + 34f * Mathf.Repeat(k * 0.618f, 1f), fade = on * Mathf.Sin(MathX.Pi * v); Vector3 was = Vector3.zero; for (int i = 0; i <= 14; i++) { float w = i / 14f; Vector3 q = Nv(c + V2.FromAngle(a0 + 0.85f * w) * (r0 + 20f * w), z); if (i > 0) EfBar(was, q, (glow ? 7f : 3.4f) * (1f - w), (glow ? 7f : 3.4f) * (0.9f - w * 0.9f), (k % 3 == 0 ? Rgba.White : col).WithAlpha((glow ? 0.25f : 0.7f) * fade), col.WithAlpha((glow ? 0.2f : 0.5f) * fade * (1f - w))); was = q; } }
            if (!glow) for (int i = 0; i < 16; i++) { float v = Mathf.Repeat(a * 1.7f + i * 0.31f, 1f); EfPuff(c + V2.FromAngle(-a * 6f + i * 1.9f) * (150f - 90f * v), 4f + 5f * v, 8f - 4f * v, NodDirt.WithAlpha(0.32f * on * Mathf.Sin(MathX.Pi * v))); } EfEnd();
        }

        /// Updraft: wind standing up where they were.
        public void NunUp(V2 c, float a, bool glow)
        {
            if (a < 0f || a > 0.5f) return; float u = a / 0.5f, f = 1f - u; Rgba col = NunMocks.NunWind; EfBegin(c, 8f); EfWave(c, 62f * NodOut(u), (glow ? 15f : 10f) * f, col.WithAlpha((glow ? 0.3f : 0.6f) * f));
            for (int k = 0; k < 14; k++) { float v = Mathf.Clamp01(u * 1.3f - 0.02f * k), w = k * 2.4f + a * 7f, r = 12f + 34f * Mathf.Repeat(k * 0.618f, 1f); if (v <= 0f || v >= 1f) continue; Vector3 was = Vector3.zero; for (int i = 0; i <= 6; i++) { float s = i / 6f; Vector3 q = Nv(c + V2.FromAngle(w - 0.7f * s) * r, Mathf.Max(1f, 104f * v - 34f * s)); if (i > 0) EfBar(was, q, (glow ? 6f : 3f) * (1f - s), (glow ? 6f : 3f) * (1f - s), (k % 3 == 0 ? Rgba.White : col).WithAlpha((glow ? 0.3f : 0.75f) * (1f - v)), col.WithAlpha(0.4f * (1f - v) * (1f - s))); was = q; } } EfEnd(); NodDust(c, a, 1.1f, glow);
        }

        /// Long Link: the line it leaves in the floor, and the stone thrown up along it.
        public void NunSplit(V2 o, float a) { if (a < 0f || a > 1.2f) return; float g = NodOut(a / 0.07f), f = Mathf.Clamp01((1.2f - a) / 0.5f), hot = Mathf.Clamp01(1f - a / 0.55f); V2 was = o + new V2(58f, 0f); for (int i = 1; i <= 10; i++) { float u = i / 10f; if (u > g + 0.02f) break; V2 p = o + new V2(58f + 204f * u, 6f * EfNoise(i * 7 + 2)); Line(was, p, 7f, new Rgba(0.02f, 0.02f, 0.03f, 0.9f * f)); if (hot > 0f) Line(was, p, 2.8f, NunMocks.NunWind.WithAlpha(hot)); int s = EfNoise(i * 11) > 0f ? 1 : -1; V2 b0 = p + new V2(12f + 5f * EfNoise(i), s * (9f + 5f * EfNoise(i * 3))), b1 = b0 + new V2(5f + 7f * EfNoise(i * 5), s * (10f + 5f * EfNoise(i * 9))); Line(p, b0, 2.8f, new Rgba(0.02f, 0.02f, 0.03f, 0.85f * f)); Line(b0, b1, 1.6f, new Rgba(0.02f, 0.02f, 0.03f, 0.8f * f)); was = p; } }
        public void NunSplitAir(V2 o, float a, bool glow)
        {
            if (a < 0f || a > 0.7f) return; Rgba col = NunMocks.NunWind; float u = Mathf.Clamp01(a / 0.22f), f = 1f - u; EfBegin(o + new V2(160f, 0f), 8f);
            if (f > 0f) { NodLens(Nv(o + new V2(50f, 0f), 9f), Nv(o + new V2(276f, 0f), 9f), (glow ? 34f : 19f) * f, col.WithAlpha((glow ? 0.45f : 0.7f) * f)); if (!glow) NodLens(Nv(o + new V2(50f, 0f), 9f), Nv(o + new V2(276f, 0f), 9f), 8f * f, Rgba.White.WithAlpha(f)); }
            V2 end = o + new V2(244f, 0f); float w = Mathf.Clamp01(a / 0.36f); EfWave(end, 64f * NodOut(w), (glow ? 28f : 21f) * (1f - w), col.WithAlpha((glow ? 0.35f : 0.7f) * (1f - w)));
            if (!glow) for (int i = 0; i < 26; i++) { float v = a / (0.5f + 0.12f * EfNoise(i)); if (v >= 1f) continue; V2 q = o + new V2(64f + 200f * i / 25f, EfNoise(i * 3) * (8f + 40f * v)); EfLevel(Mathf.Max(0.5f, 3f + 118f * v * (1f - v) * (1f + 0.4f * EfNoise(i * 5)))); EfRock(q, i % 3 == 0 ? 6f : 3.2f, i * 1.7f, NodStoneDark, NodStone, NodStoneLite, col.WithAlpha(0.6f * (1f - v)), 1f); } EfEnd(); NodDust(end, a, 1.2f, glow);
        }

        /// Rotor: the wind under it while it's up.
        public void NunLiftAir(V2 o, float a, bool glow)
        {
            if (a < 0f || a > 0.62f) return; V2 c = game.Players[game.MyId].Disp; float on = Mathf.Clamp01(a * 8f) * Mathf.Clamp01((0.62f - a) * 8f); Rgba col = NunMocks.NunWind; EfBegin(c, 5f); for (int k = 0; k < 3; k++) { float v = Mathf.Repeat(a * 2.6f + k / 3f, 1f); EfWave(c, 20f + 74f * v, (glow ? 11f : 7f) * (1f - v), col.WithAlpha((glow ? 0.25f : 0.5f) * on * (1f - v))); }
            if (!glow) for (int i = 0; i < 14; i++) { float v = Mathf.Repeat(a * 2f + i * 0.382f, 1f); EfPuff(c + V2.FromAngle(i * 2.4f) * (18f + 76f * v), 4f + 5f * v, 5f + 7f * v, NodDirt.WithAlpha(0.34f * on * (1f - v))); } EfEnd();
        }
    }
}
