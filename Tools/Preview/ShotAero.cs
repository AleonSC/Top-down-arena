using System; using System.Collections.Generic; using System.IO; using System.Linq; using System.Reflection; using Arena; using UnityEngine;
// The Tank Elementalist's Aeroaegis through the real game (Core/Abilities/Elementalist/Aeroaegis.cs; its look Game/AeroaegisFxLook.cs), a frame at a time for aeroclip.sh:
//   AEROPLAY=<self|ally|mastered|break>[,<every>[,<from>,<to>]] (GPU=1 VIEW=3d, 3 players; from and to in frames). Five shoot, five rush in. self: on you, walking a little. ally: on a teammate. mastered: 4.5 s. break: shot to pieces.
static partial class Shot {
  static bool AeroPlayClip(string name, Action frame) {
    var env = Environment.GetEnvironmentVariable("AEROPLAY"); if (env == null) return false;
    var q = env.Split(','); string how = q[0]; int every = q.Length > 1 ? int.Parse(q[1]) : 1; var inv = System.Globalization.CultureInfo.InvariantCulture; NetPeer.PeerTimeout = 1e9;
    const BindingFlags inst = BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance; var g = host.Game; g.Bot = false; foreach (var o in others) o.Game.Bot = false;
    g.Enemies.Clear(); g.Bullets.Clear(); g.Zones.Clear(); g.Orbs.Clear(); g.Coins.Clear(); g.Loots.Clear(); g.Patches.Clear(); g.Props.Clear(); g.Minions.Clear(); g.Effects.Clear(); g.RoomsUp = false; g.Layout = LayoutId.Open; g.LayoutAge = 5f;
    bool given = how == "ally", best = how == "mastered"; const float Up = 0.35f; float last = best ? 4.5f : 3f; V2 mid = new V2(700f, 450f), home = given ? mid + new V2(-118f, 62f) : mid, away = new V2(150f, 820f);
    me.Kit = Kit.Elementalist; me.Role = Role.Tank; me.Def = Defs.Get(Role.Tank); me.Weapon = Defs.WeaponOf((WeaponId)Enum.Parse(typeof(WeaponId), Environment.GetEnvironmentVariable("AEROGUN") ?? "WindClash")); me.MaxHp = me.Hp = 500f; me.Pos = me.Disp = home; foreach (var sl in me.Slots) sl.Id = AbilityId.None;
    me.Slots[0].Id = AbilityId.Aeroaegis; me.Slots[0].Charges = 1; me.Slots[0].Timer = 0f; if (best) me.MasteryXp[AbilityId.Aeroaegis] = 1e6f;
    var ally = g.Players.Values.Where(p => p != me).OrderBy(p => p.Id).First(); ally.Kit = Kit.Soldier; ally.Role = Role.Dps; ally.Def = Defs.Get(Role.Dps); ally.Weapon = Defs.Weapon(Role.Dps, Kit.Soldier, 1); ally.MaxHp = ally.Hp = 200f; var ward = given ? ally : me;
    Func<V2, Enemy> put = spot => { var e = (Enemy)typeof(Game).GetMethod("SpawnEnemyAt", inst).Invoke(g, new object[] { EnemyType.Grunt, spot, 0f, 0, false }); e.SpawnT = 0f; e.Spawning = false; e.Pos = e.Disp = spot; e.Speed = 0f; e.Hp = e.MaxHp = 1e6f; return e; };
    var guns = new[] { 0.1f, -0.62f, -2.45f, 2.75f, 1.0f }.Select((a, i) => put(mid + V2.FromAngle(a) * (212f + 9f * (i % 3)))).ToList(); var gunAt = guns.Select(e => e.Pos).ToList();
    var rush = new[] { new V2(0.45f, 128f), new V2(-1.35f, 150f), new V2(2.1f, 140f), new V2(3.35f, 165f), new V2(-0.3f, 186f) }.Select(v => put(mid + V2.FromAngle(v.X) * v.Y)).ToList();
    float zoom = float.Parse(Environment.GetEnvironmentVariable("AEROZOOM") ?? "3", inv); int from = q.Length > 2 ? int.Parse(q[2]) : 0, to = q.Length > 3 ? int.Parse(q[3]) : Mathf.RoundToInt((Up + last + 1.3f) * 60f), n = 0, shots = 0; const float dt = 1f / 60f;
    var set = new Action<string, object>((k, v) => typeof(ArenaApp).GetField(k, f2).SetValue(app, v)); Input.mousePosition = new Vector3(-400f, 360f, 0f); var steps = new List<string>(); bool was = false; V2 cam = mid;
    var cast = typeof(Game).GetMethod("HostAbility", inst, null, new[] { typeof(int), typeof(int), typeof(V2), typeof(bool) }, null); var fire = typeof(Game).GetMethod("SpawnBullet", inst); if (Environment.GetEnvironmentVariable("REDUCED") != null) set("fxReduced", true);
    float deep = 0f, jump = 0f; int deepAt = 0, over = 0, jumpAt = 0, at = -40; var wasElbow = new Vector3[2]; var wasHand = new Vector3[2]; var armAt = new[] { -9, -9 };  // (the caster's arms against its body, as arms.sh does)
    ArenaApp.BmArmed = (s, b, sh, elbow, wrist, w0, rod) => {
      if (at < 0 || b.At.DistanceTo(me.Disp) > 30f) return; int a = s > 0 ? 1 : 0; float most = 0f;
      for (int k = 2; k <= 20; k++) { float u = k / 10f, r = u < 1f ? 2.6f * (u - 0.2f) / 0.8f : 2.4f; Vector3 way; most = Math.Max(most, ArenaApp.HaInside(b, u < 1f ? Vector3.Lerp(sh, elbow, u) : Vector3.Lerp(elbow, wrist, u - 1f), r, out way) - (u < 1f ? 1.5f * (1f - u) : 0f)); }
      if (most > 1.5f) over++; if (most > deep) { deep = most; deepAt = at; }
      if (armAt[a] == at - 1) { float j = (elbow - wasElbow[a]).magnitude - (wrist - wasHand[a]).magnitude; if (j > jump) { jump = j; jumpAt = at; } } wasElbow[a] = elbow; wasHand[a] = wrist; armAt[a] = at; };
    for (int i = -40; i < to; i++) { at = i;
      float t = i * dt, tc = t - Up; foreach (int k in g.Enemies.Keys.ToList()) if (!guns.Contains(g.Enemies[k]) && !rush.Contains(g.Enemies[k])) g.Enemies.Remove(k);
      g.State = MatchState.Fighting; me.InvulnT = 0f; me.DevGod = true; if (i < 0) me.Pos = home; g.Zones.Clear(); g.Orbs.Clear(); g.Minions.Clear();
      foreach (var p in g.Players.Values) if (p != me) { p.DevGod = true; p.Pos = p.Disp = given && p == ally ? mid : away; p.Firing = false; p.FireCd = 9f; p.DashT = 0f; foreach (var sl in p.Slots) sl.Id = AbilityId.None; } ally.Aim = 0.1f; ally.AimAt = ally.Pos + new V2(200f, 20f);
      for (int k = 0; k < guns.Count; k++) { var e = guns[k]; e.Pos = gunAt[k]; e.Ang = e.Facing = (ward.Pos - e.Pos).Angle; }
      for (int k = 0; k < rush.Count; k++) { var e = rush[k]; V2 off = ward.Pos - e.Pos; if (i >= 0 && tc < last + 0.2f && off.Length > 34f) e.Pos += off.Normalized() * ((92f + 9f * k) * dt); e.Ang = e.Facing = off.Angle; }
      foreach (var e in g.Enemies.Values) { e.FireT = 99f; e.Hp = 1e6f; }
      if (i == Mathf.RoundToInt(Up * 60f)) { cast.Invoke(g, new object[] { me.Id, 0, ward.Pos, false }); if (how == "break") ward.AegisHp = 60f; }
      for (; shots < 40 && tc > 0.02f + 0.118f * shots && tc < last - 0.6f; shots++) { var e = guns[shots * 3 % guns.Count]; V2 d = (ward.Pos + V2.FromAngle(shots * 2.4f) * 14f - e.Pos).Normalized(); fire.Invoke(g, new object[] { Defs.SmallShot, e.Pos + d * 16f, d * 330f, 0f, 2f, how == "break" ? 8f : 1f, 0, how == "break", 0f }); }
      foreach (var c in others) c.Poll(); host.Poll(); g.FixedStep(dt, new PlayerInput { AimAt = me.Pos + new V2(230f, given ? -120f : 30f), Move = !given && tc > 1.25f && tc < 2.25f ? new V2(0.94f, 0.34f) : V2.Zero }); g.Update(dt); me.Disp = me.Pos; if (given) ally.Pos = ally.Disp = mid;
      if (was && ward.AegisT <= 0f) Console.Error.WriteLine("over at {0:0.00} s", tc); was = ward.AegisT > 0f;
      Time.time += dt; Time.unscaledTime += dt; Time.deltaTime = Time.unscaledDeltaTime = dt; Time.frameCount++; cam += ((given ? (mid + home) * 0.5f + new V2(24f, 0f) : ward.Pos) - cam) * 0.06f;
      set("camZoom", zoom); set("camFocus", cam + new V2(0f, -18f)); set("tdLean", V2.Zero); set("aimLine", false);
      if (i >= from && i >= 0 && (i - from) % every == 0) { Graphics.Card = null; GpuRecord(name + "-" + n++.ToString("0000"), true, frame); steps.Add(Environment.GetEnvironmentVariable("AEROLABEL") == "1" ? t.ToString("0.00", inv) : ""); } else { Graphics.Card = (m, x, y, z) => { }; frame(); Graphics.Card = null; }
      GL.Tris.Clear(); GUI.Log.Clear();
    }
    File.WriteAllLines(name + ".steps", steps); Console.Error.WriteLine("{0} frames, {1} shots; arms: {2:0.0} in the body at {3}, over 1.5 for {4}; elbow jump {5:0.0} at {6}", n, shots, deep, deepAt, over, jump, jumpAt); Environment.Exit(0); return true;
  }
}
