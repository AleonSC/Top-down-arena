using System; using System.Collections.Generic; using System.IO; using System.Linq; using System.Reflection; using Arena; using UnityEngine;
// The Tank Hemomancer's Blood Shell through the real game (Core/Abilities/Hemomancer/BloodShell.cs; its look Game/BloodShellFxLook.cs), a frame at a time for shellclip.sh:
//   SHELLPLAY=<burst|drop|walk>[,<every>] (GPU=1 VIEW=3d, 3 players). burst: shot at till it bursts, an ally inside. drop: let go with a second press. walk: walked about in, shooting.
static partial class Shot {
  static bool ShellPlayClip(string name, Action frame) {
    var env = Environment.GetEnvironmentVariable("SHELLPLAY"); if (env == null) return false;
    var q = env.Split(','); string how = q[0]; int every = q.Length > 1 ? int.Parse(q[1]) : 1, n = 0; var inv = System.Globalization.CultureInfo.InvariantCulture;
    const BindingFlags inst = BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance; var g = host.Game; g.Bot = false; foreach (var o in others) o.Game.Bot = false; NetPeer.PeerTimeout = 1e9;
    g.Enemies.Clear(); g.Bullets.Clear(); g.Zones.Clear(); g.Orbs.Clear(); g.Coins.Clear(); g.Loots.Clear(); g.Patches.Clear(); g.Props.Clear(); g.Minions.Clear(); g.Effects.Clear(); g.RoomsUp = false; g.Layout = LayoutId.Open; g.LayoutAge = 5f;
    V2 home = new V2(640f, 460f); var gun = (WeaponId)Enum.Parse(typeof(WeaponId), Environment.GetEnvironmentVariable("SHELLGUN") ?? "BloodBlast");
    foreach (var p in g.Players.Values) { p.Kit = Kit.Hemomancer; p.Role = Role.Dps; p.Def = Defs.Get(Role.Dps); p.Weapon = Defs.Weapon(Role.Dps, Kit.Hemomancer, 0); p.Stats = new Stats(); p.AegisT = 0f; foreach (var sl in p.Slots) sl.Id = AbilityId.None; p.Pos = p.Disp = new V2(150f, 820f); }
    me.Kit = Kit.Hemomancer; me.Role = Role.Tank; me.Def = Defs.Get(Role.Tank); me.Weapon = Defs.WeaponOf(gun); me.MaxHp = me.Hp = me.Def.Hp; me.Pos = me.Disp = home; me.Aim = 0f; me.Slots[0].Id = AbilityId.BloodShell; me.Slots[0].Charges = 1; me.Slots[0].Timer = 0f;
    var ally = g.Players.Values.First(p => p != me); ally.Kit = Kit.Soldier; ally.Role = Role.Dps; ally.Weapon = Defs.Weapon(Role.Dps, Kit.Soldier, 1); ally.MaxHp = 200f; ally.Hp = 60f;
    var foes = new List<Enemy>(); var spots = new[] { V2.FromAngle(0.15f) * 190f, V2.FromAngle(-0.75f) * 74f, V2.FromAngle(0.95f) * 200f, V2.FromAngle(2.5f) * 190f, V2.FromAngle(-2.6f) * 180f, V2.FromAngle(1.75f) * 72f, V2.FromAngle(-1.65f) * 176f };
    foreach (var s in spots) { var e = (Enemy)typeof(Game).GetMethod("SpawnEnemyAt", inst).Invoke(g, new object[] { EnemyType.Grunt, home + s, 0f, 0, false }); e.SpawnT = 0f; e.Spawning = false; e.Pos = e.Disp = home + s; e.Hp = e.MaxHp = 1e6f; foes.Add(e); }
    var cast = typeof(Game).GetMethod("HostAbility", inst, null, new[] { typeof(int), typeof(int), typeof(V2), typeof(bool) }, null);
    var set = new Action<string, object>((k, v) => typeof(ArenaApp).GetField(k, f2).SetValue(app, v)); Input.mousePosition = new Vector3(-400f, 360f, 0f); if (Environment.GetEnvironmentVariable("REDUCED") != null) set("fxReduced", true);
    float zoom = float.Parse(Environment.GetEnvironmentVariable("SHELLZOOM") ?? "2.6", inv), up = 0.15f, gap = how == "burst" ? 0.13f : 0.3f, end = how == "burst" ? 4.5f : how == "drop" ? 2.6f : 3f, down = how == "drop" ? 1.7f : 99f, next = 0.9f; int shot = 0; float from = float.Parse(Environment.GetEnvironmentVariable("SHELLFROM") ?? "0", inv); end = float.Parse(Environment.GetEnvironmentVariable("SHELLTO") ?? end.ToString(inv), inv); bool was = false; var steps = new List<string>();
    for (int i = -60; i < end * 60f; i++) {
      float t = i / 60f; const float dt = 1f / 60f; bool walk = how == "walk"; V2 move = walk && t > 0f ? V2.FromAngle(t * 2.1f) : V2.Zero;
      g.Minions.Clear(); foreach (int id in new List<int>(g.Enemies.Keys)) if (!foes.Contains(g.Enemies[id])) g.Enemies.Remove(id);
      for (int k = 0; k < foes.Count; k++) { var e = foes[k]; e.FireT = 99f; e.Hp = 1e6f; if (t < up) e.Pos = home + spots[k]; } g.State = MatchState.Fighting; if (t < 0f) { me.Hp = me.MaxHp; ally.Hp = 60f; } if (!walk) me.Pos = home; else if (t > 0f) me.Hp = me.MaxHp * 0.75f;
      if (i == Mathf.RoundToInt(up * 60f) || i == Mathf.RoundToInt(down * 60f)) cast.Invoke(g, new object[] { me.Id, 0, home, false });
      while (t >= next && me.ShellOn) { next += gap; float a = shot * 2.4f; g.Bullets[900001 + shot] = new Bullet { Id = 900001 + shot++, Kind = 10, Pos = me.Pos + V2.FromAngle(a) * 260f, Vel = V2.FromAngle(a) * -320f, Life = 2f, Radius = 5f, Dmg = 5f }; }
      ally.Pos = me.Pos + new V2(-30f, 44f); ally.InvulnT = 1f; foreach (var p in g.Players.Values) if (p != me && p != ally) { p.Pos = p.Disp = new V2(1500f, 860f); p.Firing = false; p.FireCd = 9f; } ally.FireCd = 9f; foreach (var c in others) c.Poll();  // (drawing is slow: a guest that stays silent is dropped)
      host.Poll(); g.FixedStep(dt, new PlayerInput { AimAt = me.Pos + new V2(240f, 0f), Move = move, Fire = walk && t > 0.9f && t < 2f }); g.Update(dt); me.Disp = me.Pos; ally.Disp = ally.Pos;
      if (was && !me.ShellOn) Console.Error.WriteLine("down at {0:0.00} s with {1:0} of {2:0} health after {3} shots; the ally has {4:0}", t, me.Hp, me.MaxHp, shot, ally.Hp); was = me.ShellOn;
      Time.time += dt; Time.unscaledTime += dt; Time.deltaTime = Time.unscaledDeltaTime = dt; Time.frameCount++;
      set("camZoom", zoom); set("camFocus", home + new V2(0f, -14f)); set("tdLean", V2.Zero); set("aimLine", false);
      if (t >= from && i % every == 0) { GpuRecord(name + "-" + n++.ToString("000"), true, frame); steps.Add(Environment.GetEnvironmentVariable("SHELLLABEL") == "1" ? t.ToString("0.00", inv) : ""); } else { Graphics.Card = (m, x, y, z) => { }; frame(); Graphics.Card = null; }
      GL.Tris.Clear(); GUI.Log.Clear();
    }
    File.WriteAllLines(name + ".steps", steps); Console.Error.WriteLine("{0} frames", n); Environment.Exit(0); return true;
  }
}
