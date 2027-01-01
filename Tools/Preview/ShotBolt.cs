using System; using System.Collections.Generic; using System.IO; using System.Linq; using System.Reflection; using Arena; using UnityEngine;
// Living Bolt through the real game (Core/LivingBolt.cs; looks Views/Models/BallLightning.cs), a frame at a time for boltclip.sh:
//   BOLTPLAY=<pack|boss|friend|plain>[,<every>] (GPU=1 VIEW=3d). pack: Fire held among five, brought down by the key. boss: a lone Gatekeeper. friend: a teammate's, as you see it. plain: Visual effects off.
static partial class Shot {
  static bool BoltPlayClip(string name, Action frame) {
    var env = Environment.GetEnvironmentVariable("BOLTPLAY"); if (env == null) return false;
    var q = env.Split(','); string look = q[0]; int every = q.Length > 1 ? int.Parse(q[1]) : 1, n = 0; var inv = System.Globalization.CultureInfo.InvariantCulture; bool boss = look == "boss", mates = look == "friend";
    const BindingFlags inst = BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance; var g = host.Game; g.Bot = false; foreach (var o in others) o.Game.Bot = false; NetPeer.PeerTimeout = 1e9;
    g.Enemies.Clear(); g.Bullets.Clear(); g.Zones.Clear(); g.Orbs.Clear(); g.Coins.Clear(); g.Loots.Clear(); g.Patches.Clear(); g.Props.Clear(); g.Minions.Clear(); g.Effects.Clear(); g.RoomsUp = false; g.Layout = LayoutId.Open; g.LayoutAge = 5f;
    V2 home = new V2(560f, 470f); Player friend = null;
    foreach (var p in g.Players.Values) { p.Stats = new Stats(); p.AegisT = 0f; foreach (var sl in p.Slots) sl.Id = AbilityId.None; if (p != me) { p.Pos = p.Disp = new V2(150f, 820f); friend = friend ?? p; } }
    var who = mates ? friend : me; who.Kit = Kit.Elementalist; who.Role = Role.Dps; who.Def = Defs.Get(Role.Dps); who.Weapon = Defs.WeaponOf(WeaponId.Fireball); who.MaxHp = who.Hp = who.Def.Hp; who.Pos = who.Disp = home; who.Aim = 0f; who.Slots[Upgrades.UltSlot].Id = AbilityId.LivingBolt;
    if (mates) me.Pos = me.Disp = home + new V2(-60f, 110f);
    var foes = new List<Enemy>(); var spots = boss ? new[] { new V2(190f, 0f) } : new[] { new V2(130f, -60f), new V2(210f, 20f), new V2(120f, 60f), new V2(250f, -70f), new V2(190f, 100f) };
    foreach (var s in spots) { var e = (Enemy)typeof(Game).GetMethod("SpawnEnemyAt", inst).Invoke(g, new object[] { boss ? EnemyType.Gatekeeper : EnemyType.Grunt, home + s, 0f, 0, false }); e.SpawnT = 0f; e.Spawning = false; e.Speed = 0f; e.Pos = e.Disp = home + s; e.Hp = e.MaxHp = 1e6f; foes.Add(e); }
    var set = new Action<string, object>((k, v) => typeof(ArenaApp).GetField(k, f2).SetValue(app, v)); Input.mousePosition = new Vector3(-400f, 360f, 0f); float zoom = float.Parse(Environment.GetEnvironmentVariable("BOLTZOOM") ?? "2.45", inv), end = 4.4f; var steps = new List<string>(); if (look == "plain") set("fxOn", false);
    float from = float.Parse(Environment.GetEnvironmentVariable("BOLTFROM") ?? "0", inv), to = float.Parse(Environment.GetEnvironmentVariable("BOLTTO") ?? "9", inv); var cast = typeof(Game).GetMethod("HostAbility", inst); var hop = typeof(Game).GetMethod("HostBoltDash", inst); V2 cam = home + new V2(120f, 0f); int turn = 0;
    for (int i = -60; i < Math.Min(end, to) * 60f; i++) {
      float t = i / 60f; const float dt = 1f / 60f; V2 aim = home + (boss ? spots[0] : new V2(180f, 10f));
      foreach (int id in new List<int>(g.Enemies.Keys)) if (!foes.Contains(g.Enemies[id])) g.Enemies.Remove(id);
      for (int k = 0; k < foes.Count; k++) { var e = foes[k]; e.FireT = 99f; e.Hp = 1e6f; e.Ang = MathX.Pi; if (t < 0f || boss) e.Pos = home + spots[k]; } g.State = MatchState.Fighting; me.InvulnT = Math.Max(me.InvulnT, 0.02f); if (friend != null) friend.InvulnT = Math.Max(friend.InvulnT, 0.02f);
      if (i < 0) who.Pos = home; if (i == 6) { who.Slots[Upgrades.UltSlot].Charges = 1; cast.Invoke(g, new object[] { who.Id, Upgrades.UltSlot, who.Pos, false }); }
      if (i == 160) { if (mates) who.BoltT = Game.BoltRise; else cast.Invoke(g, new object[] { who.Id, Upgrades.UltSlot, who.Pos, false }); }
      if (mates && i > 45 && i < 160 && i % 9 == 0) { V2 at = foes[turn++ * 2 % foes.Count].Pos; hop.Invoke(g, new object[] { who, at }); who.Pos = at; }
      foreach (var c in others) c.Poll();  // (drawing is slow: a guest that stays silent is dropped)
      host.Poll(); g.FixedStep(dt, new PlayerInput { AimAt = aim, Fire = !mates && t >= 0.7f && t < 2.6f }); g.Update(dt); me.Disp = me.Pos; if (friend != null && mates) friend.Disp = V2.Lerp(friend.Disp, friend.Pos, 0.3f);
      Time.time += dt; Time.unscaledTime += dt; Time.deltaTime = Time.unscaledDeltaTime = dt; Time.frameCount++;
      set("camZoom", zoom); set("camFocus", cam); set("tdLean", V2.Zero); set("aimLine", false);
      if (t >= from - 0.001f && i >= 0 && i % every == 0) { GpuRecord(name + "-" + n++.ToString("000"), true, frame); steps.Add(Environment.GetEnvironmentVariable("BOLTLABEL") == "1" ? t.ToString("0.00", inv) : ""); } else { Graphics.Card = (m, x, y, z) => { }; frame(); Graphics.Card = null; }
      GL.Tris.Clear(); GUI.Log.Clear();
    }
    File.WriteAllLines(name + ".steps", steps); Console.Error.WriteLine("{0} frames", n); Environment.Exit(0); return true;
  }
}
