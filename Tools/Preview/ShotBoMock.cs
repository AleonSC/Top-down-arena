using System; using System.Collections.Generic; using System.IO; using System.Linq; using System.Reflection; using Arena; using UnityEngine;
// BOCLIP=<move>[+<move>...][,<every>[,<tail>]] (GPU=1 VIEW=3d; bomock.sh runs it): the Bo Staff played in the real game, move after move (Docs/BoStaffRework.md): the host's own steps and stance switch
// (Core/BoStaff.cs) on a crowd that closes in again, so the hits, shoves, stuns, throws and hit-stop are the game's.
static partial class Shot {
  static readonly string[] boNames = { "tap", "reap", "mill", "pool", "gate", null, null, null, "ram", "long", "falls", "pillar", "kick" };
  static bool BoMockClip(string name, Action frame) {
    var env = Environment.GetEnvironmentVariable("BOCLIP"); if (env == null) return false;
    var inv = System.Globalization.CultureInfo.InvariantCulture; Func<string, string, string> var_ = (k, no) => Environment.GetEnvironmentVariable(k) ?? no;
    const BindingFlags inst = BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance; var g = host.Game; g.Bot = false;
    g.Enemies.Clear(); g.Bullets.Clear(); g.Zones.Clear(); g.Orbs.Clear(); g.Coins.Clear(); g.Loots.Clear(); g.Patches.Clear(); g.Props.Clear(); g.Minions.Clear(); g.Effects.Clear();
    g.RoomsUp = false; g.Layout = LayoutId.Open; g.LayoutAge = 5f; typeof(Game).GetField("rng", inst).SetValue(g, new System.Random(4));
    var q = env.Split(','); int every = q.Length > 1 ? int.Parse(q[1]) : 1; float tail = q.Length > 2 ? float.Parse(q[2], inv) : 0f; var list = q[0].Split('+'); V2 home = new V2(700f, 450f);
    foreach (var o in g.Players.Values.Where(p => p != me)) o.Pos = o.Disp = new V2(150f, 820f);
    me.Kit = Kit.Ninja; me.Role = Role.Tank; foreach (var pl in g.Players.Values) pl.Stats = new Stats(); me.Def = Defs.Get(Role.Tank); me.Weapon = Defs.WeaponOf(WeaponId.BoStaff); me.MaxHp = me.Hp = 500f; me.Pos = me.Disp = home; foreach (var sl in me.Slots) sl.Id = AbilityId.None;
    Func<string, int> codeOf = s => { int c = Array.IndexOf(boNames, s == "plain-in" ? "kick" : s == "plain-out" ? "gate" : s); if (c < 0) throw new Exception("no Bo Staff move " + s); return c; };
    { int c = codeOf(list.First(x => !x.StartsWith("wait:"))); me.BoStance = (byte)(BoMotion.IsChange(c) ? BoMotion.StanceOf(c) ^ 1 : BoMotion.StanceOf(c)); me.BoRiver = me.BoMountain = 0; }
    float aim = float.Parse(var_("BOAIM", "0"), inv) * MathX.Pi / 180f, look = float.Parse(var_("BOLOOK", "0"), inv) * MathX.Pi / 180f; V2 ahead = V2.FromAngle(aim); Func<V2, V2> T = v => new V2(ahead.X * v.X - ahead.Y * v.Y, ahead.Y * v.X + ahead.X * v.Y);
    var spots = new[] { new V2(92f, -4f), new V2(124f, -50f), new V2(116f, 46f), new V2(58f, -86f), new V2(172f, 6f), new V2(-72f, 58f) }.Select(T).ToArray(); var foes = new List<Enemy>(); var hitAt = spots.Select(x => -9f).ToArray();
    foreach (var s in spots) { var e = (Enemy)typeof(Game).GetMethod("SpawnEnemyAt", inst).Invoke(g, new object[] { EnemyType.Grunt, home + s, 0f, 0, false }); e.SpawnT = 0f; e.Spawning = false; e.Pos = e.Disp = home + s; e.Speed = 0f; e.Hp = e.MaxHp = 1e6f; foes.Add(e); }
    var far = (Enemy)typeof(Game).GetMethod("SpawnEnemyAt", inst).Invoke(g, new object[] { EnemyType.Brute, new V2(1500f, 80f), 0f, 0, false }); far.Hp = far.MaxHp = 1e6f;
    var fire = typeof(Game).GetMethod("FireBoStaff", inst); var swap = typeof(Game).GetMethod("HostBoSwitch", inst); var spawn = typeof(Game).GetMethod("SpawnBullet", inst);
    var set = new Action<string, object>((k, v) => typeof(ArenaApp).GetField(k, f2).SetValue(app, v)); float zoom = float.Parse(var_("BOZOOM", "2.9"), inv); Input.mousePosition = new Vector3(1275f, 5f, 0f); set("aimLine", false);
    var steps = new List<string>(); int n = 0, at = 0, shot = 0; float next = 0f, end = 1e9f, began = -9f; string say = ""; V2 cam = home; BoMotion.Step step = null; bool last = false; me.Aim = aim;
    for (int i = -40; i < 4000; i++) {
      float now = i / 60f, t = now - began; if (now >= end - 0.001f) break;
      g.State = MatchState.Fighting; me.InvulnT = 9f; me.Hp = me.MaxHp; me.Flash = 0f; me.FireCd = 1f; g.Orbs.Clear(); g.Coins.Clear(); g.Loots.Clear();
      foreach (var id in g.Enemies.Keys.ToList()) if (!foes.Contains(g.Enemies[id]) && g.Enemies[id] != far) g.Enemies.Remove(id);
      for (int k = 0; k < foes.Count; k++) {
        var e = foes[k]; e.FireT = 99f; if (e.Hp < e.MaxHp) hitAt[k] = now; e.Hp = e.MaxHp; V2 d = me.Pos + spots[k] - e.Pos; float l = d.Length, left = last && step != null && step.Path == null ? step.Dur - t : 9f;
        if (i < 0) e.Pos = me.Pos + spots[k];
        else if (step != null && step.Pull != null && t < 0.7f) hitAt[k] = now - 0.1f;
        else if (left < 0.34f) { e.Pos += d * Math.Min(1f, 0.16f + 0.05f / Math.Max(0.02f, left)); e.KnockLeft = V2.Zero; }
        else if (e.AirT <= 0f && l > 1f && now - hitAt[k] > 0.3f) e.Pos += d * Math.Min(0.08f, 3.6f / l);  // (they close in again)
      }
      float turned = aim + (t > 0.1f ? look : 0f);  // (BOLOOK: where it has aimed by the middle of a move)
      HostInput = () => new PlayerInput { AimAt = me.Pos + V2.FromAngle(turned) * 240f };
      if (i >= 0 && now >= next - 0.001f) {
        if (at >= list.Length) { if (end > 1e8f) { end = now + tail; if (tail <= 0f) break; } }
        else if (list[at].StartsWith("wait:")) next = now + float.Parse(list[at++].Substring(5), inv);
        else {
          string id = list[at++]; int code = codeOf(id), stance = BoMotion.StanceOf(code); bool plain = id.StartsWith("plain"); step = BoMotion.StepOf(code); say = plain ? "" : step.Name; last = at >= list.Length || list[at].StartsWith("wait:"); began = now;
          if (BoMotion.IsChange(code)) { me.BoStance = (byte)(stance ^ 1); me.BoSwitchCd = 0f; me.BoKickCd = me.BoGateCd = plain ? 9f : 0f; swap.Invoke(g, new object[] { me, me.Pos + ahead * 240f }); }
          else { me.BoStance = (byte)stance; if (stance == 0) me.BoRiver = (byte)(code & 7); else me.BoMountain = (byte)(code & 7); fire.Invoke(g, new object[] { me, aim, 1f, int.Parse(var_("BOEXTRA", "0")) }); }
          next = now + (plain ? 0.3f : last ? step.Dur : step.Next); if (plain) step = null;
        }
      }
      if (step != null && step.Bats != null && new[] { 0, 1, 8, 12, 18 }.Contains(Mathf.RoundToInt((now - began) * 60f))) { V2 from = me.Pos + T(new V2(new[] { 232f, 256f, 240f, 262f, 250f }[shot % 5], new[] { -34f, 16f, -6f, 38f, -24f }[shot++ % 5])), d = me.Pos - from; spawn.Invoke(g, new object[] { Defs.SmallShot, from, d.Normalized() * 330f, 0f, 3f, 5f, -1, false, 0f }); }
      Step(host); me.InvulnT = 0f; me.Flash = 0f; me.Hp = me.MaxHp; me.Disp = me.Pos; me.Aim = turned; far.Pos = far.Disp = new V2(1500f, 80f); far.FireT = 99f; foreach (var e in foes) e.Disp = e.Pos;
      Time.time += 1f / 60f; Time.unscaledTime += 1f / 60f; Time.deltaTime = Time.unscaledDeltaTime = 1f / 60f; Time.frameCount++;
      cam += (me.Disp - cam) * 0.14f; if (i < 0) cam = me.Disp; var lean = (V2)typeof(ArenaApp).GetField("tdLean", f2).GetValue(app); set("camZoom", zoom); set("camFocus", cam + new V2(44f, -34f) - new V2(lean.X, -lean.Y)); set("trauma", 0f);
      if (i >= 0 && i % every == 0) { GpuRecord(name + "-" + n++.ToString("0000"), true, frame); steps.Add(var_("BOSAY", "0") == "1" ? say : ""); }
      else { Graphics.Card = (a, x, y, z) => { }; frame(); Graphics.Card = null; }
      GL.Tris.Clear(); GUI.Log.Clear();
    }
    File.WriteAllLines(name + ".steps", steps); Console.Error.WriteLine("{0} frames", n); Environment.Exit(0); return true;
  }
}
