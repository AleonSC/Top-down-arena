using System; using System.Collections.Generic; using System.IO; using System.Linq; using System.Reflection; using Arena; using UnityEngine;
// NUNCLIP=<move>[+<move>...][,<every>[,<tail>]] (GPU=1 VIEW=3d; nunmock.sh runs it): the Nunchaku played in the real game, move after move (Docs/NunchakuRework.md): snap coil drum clap, saw gate cross
// link, and the stance changes rotor and fall (plain: a change while its move cools down). Each is pressed as a player would, so everything in it is the game's. `hold:<s>` stands there,
// under fire in the Windmill; `wait:<s>` only waits.
static partial class Shot {
  static readonly string[] nunIds = { "snap", "coil", "drum", "clap", "fall", "", "", "", "saw", "gate", "cross", "link", "rotor" };
  static bool NunMockClip(string name, Action frame) {
    var env = Environment.GetEnvironmentVariable("NUNCLIP"); if (env == null) return false;
    var inv = System.Globalization.CultureInfo.InvariantCulture; Func<string, string, string> var_ = (k, no) => Environment.GetEnvironmentVariable(k) ?? no;
    const BindingFlags inst = BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance; var g = host.Game; g.Bot = false;
    g.Enemies.Clear(); g.Bullets.Clear(); g.Zones.Clear(); g.Orbs.Clear(); g.Coins.Clear(); g.Loots.Clear(); g.Patches.Clear(); g.Props.Clear(); g.Minions.Clear(); g.Effects.Clear();
    g.RoomsUp = false; g.Layout = LayoutId.Open; g.LayoutAge = 5f; typeof(Game).GetField("rng", inst).SetValue(g, new System.Random(4));
    var q = env.Split(','); int every = q.Length > 1 ? int.Parse(q[1]) : 1; float tail = q.Length > 2 ? float.Parse(q[2], inv) : 0f; var list = q[0].Split('+'); V2 home = new V2(700f, 450f);
    foreach (var o in g.Players.Values.Where(p => p != me)) o.Pos = o.Disp = new V2(150f, 820f);
    me.Kit = Kit.Ninja; me.Role = Role.Dps; foreach (var pl in g.Players.Values) pl.Stats = new Stats(); me.Def = Defs.Get(Role.Dps); me.Weapon = Defs.WeaponOf(WeaponId.Nunchaku); me.MaxHp = me.Hp = 500f; me.Pos = me.Disp = home; me.Aim = 0f; foreach (var sl in me.Slots) sl.Id = AbilityId.None;
    int first = Array.IndexOf(nunIds, list.FirstOrDefault(x => Array.IndexOf(nunIds, x) >= 0) ?? "saw"); me.NunStance = (byte)(first == 12 || first < 8 && first != 4 ? 0 : 1); me.Combo = 0; me.NunSwats = 0;
    float turn = float.Parse(var_("NUNAIM", "0"), inv) * MathX.Pi / 180f; V2 ahead = V2.FromAngle(turn); Func<V2, V2> T = v => new V2(ahead.X * v.X - ahead.Y * v.Y, ahead.Y * v.X + ahead.X * v.Y); me.Aim = turn;
    var spots = new[] { new V2(78f, -4f), new V2(108f, -46f), new V2(104f, 42f), new V2(52f, -82f), new V2(158f, 8f), new V2(-66f, 54f) }.Select(T).ToArray(); var foes = new List<Enemy>();
    foreach (var s in spots) { var e = (Enemy)typeof(Game).GetMethod("SpawnEnemyAt", inst).Invoke(g, new object[] { EnemyType.Grunt, home + s, 0f, 0, false }); e.SpawnT = 0f; e.Spawning = false; e.Pos = e.Disp = home + s; e.Speed = 0f; e.Hp = e.MaxHp = 1e6f; foes.Add(e); }
    var far = (Enemy)typeof(Game).GetMethod("SpawnEnemyAt", inst).Invoke(g, new object[] { EnemyType.Brute, new V2(1500f, 80f), 0f, 0, false }); far.Hp = far.MaxHp = 1e6f;
    var set = new Action<string, object>((k, v) => typeof(ArenaApp).GetField(k, f2).SetValue(app, v)); float zoom = float.Parse(var_("NUNZOOM", "3.5"), inv); Input.mousePosition = new Vector3(1275f, 5f, 0f); set("aimLine", false);
    var steps = new List<string>(); bool hold = list[0].StartsWith("hold:"); int n = 0, at = 0, shot = 0; float next = 0f, end = 1e9f; string say = ""; V2 cam = home; var fire = typeof(Game).GetMethod("FireNunchaku", inst); var swap = typeof(Game).GetMethod("HostNunSwitch", inst); var free = new float[foes.Count];
    for (int i = -40; i < 3600; i++) {
      float now = i / 60f; if (now >= end - 0.001f) break;
      g.State = MatchState.Fighting; me.InvulnT = 9f; me.Hp = me.MaxHp; me.Flash = 0f; me.FireCd = 1f; g.Orbs.Clear(); g.Coins.Clear(); g.Loots.Clear();
      foreach (var id in g.Enemies.Keys.ToList()) if (!foes.Contains(g.Enemies[id]) && g.Enemies[id] != far) g.Enemies.Remove(id);
      var play = Game.NunPlaying(me, out float c); if (play != null && c >= play.PullFrom && c < play.PullTo) for (int k = 0; k < free.Length; k++) free[k] = now + 0.25f;
      for (int k = 0; k < foes.Count; k++) { var e = foes[k]; e.FireT = 99f; e.Hp = e.MaxHp; V2 spot = spots[k] * (hold ? 1.5f : 1f), d = me.Pos + spot - e.Pos; float l = d.Length; if (i < 0) e.Pos = me.Pos + spot; else if (e.AirT <= 0f && now >= free[k] && l > 1f) e.Pos += d * Math.Min(0.07f, 3.4f / l); }  // (they close in again)
      HostInput = () => new PlayerInput { AimAt = me.Pos + ahead * 240f };
      if (i >= 0 && now >= next - 0.001f) {
        if (at >= list.Length) { if (end > 1e8f) end = now + tail; }
        else if (list[at].Contains(":")) { hold = list[at].StartsWith("hold:"); next = now + float.Parse(list[at++].Substring(5), inv); say = ""; }
        else {
          hold = false; string id = list[at++]; int code = id == "plain" ? me.NunStance == 0 ? 12 : 4 : Array.IndexOf(nunIds, id); if (code < 0 || id == "") throw new Exception("no Nunchaku move " + id);
          bool last = at >= list.Length || list[at].Contains(":"); var s = NunchakuMotion.StepOf(code); say = (NunchakuMotion.IsChange(code) ? "ALT:  " : "") + s.Name;
          if (NunchakuMotion.IsChange(code)) { me.NunStance = (byte)(1 - NunchakuMotion.StanceOf(code)); me.NunSwitchCd = 0f; me.NunRotorCd = me.NunFallCd = id == "plain" ? 9f : 0f; swap.Invoke(g, new object[] { me }); next = now + (id == "plain" ? 0.3f : last ? s.Dur : s.Next); }
          else { me.NunStance = (byte)NunchakuMotion.StanceOf(code); me.Combo = me.Combo & ~7 | code & 7; me.ComboT = 1f; fire.Invoke(g, new object[] { me, turn, 1f, int.Parse(var_("NUNEXTRA", "0")) }); next = now + (last ? s.Dur : s.Next); }
        }
      }
      if (me.NunStance == 1 && i >= -34 && i % 7 == 0) { float a = new[] { -0.3f, 0.12f, 0.52f, -0.62f, 0.3f, -0.1f, -0.45f }[shot++ % 7]; V2 from = me.Pos + T(V2.FromAngle(a) * 250f), to = Game.NunWheelAt(me.Pos, turn, NunchakuMotion.Rest[a > 0f ? 0 : 1]); typeof(Game).GetMethod("SpawnBullet", inst).Invoke(g, new object[] { Defs.SmallShot, from, (to - from).Normalized() * 330f, 0f, 3f, 5f, -1, false, 0f }); }
      if (i == -1) me.NunSwats = int.Parse(var_("NUNSWATS", "0"));
      Step(host); me.InvulnT = 0f; me.Flash = 0f; me.Hp = me.MaxHp; me.Disp = me.Pos; me.Aim = turn; far.Pos = far.Disp = new V2(1500f, 80f); far.FireT = 99f; foreach (var e in foes) e.Disp = e.Pos;
      Time.time += 1f / 60f; Time.unscaledTime += 1f / 60f; Time.deltaTime = Time.unscaledDeltaTime = 1f / 60f; Time.frameCount++;
      cam += (me.Disp - cam) * 0.14f; if (i < 0) cam = me.Disp; var lean = (V2)typeof(ArenaApp).GetField("tdLean", f2).GetValue(app); set("camZoom", zoom); set("camFocus", cam + new V2(48f, -14f) - new V2(lean.X, -lean.Y)); set("trauma", 0f);
      if (i >= 0 && i % every == 0) { GpuRecord(name + "-" + n++.ToString("0000"), true, frame); steps.Add(var_("NUNSAY", "0") == "1" ? (me.NunStance == 1 ? "WINDMILL   " : "STORM   ") + say : ""); }
      else { Graphics.Card = (a, x, y, z) => { }; frame(); Graphics.Card = null; }
      GL.Tris.Clear(); GUI.Log.Clear();
    }
    File.WriteAllLines(name + ".steps", steps); Console.Error.WriteLine("{0} frames", n); Environment.Exit(0); return true;
  }
}
