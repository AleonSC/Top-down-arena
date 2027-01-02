using System; using System.Collections.Generic; using System.IO; using System.Linq; using System.Reflection; using Arena; using UnityEngine;
// The Blood Golem through the real game (Core/Abilities/Hemomancer/BloodGolem.cs), a frame at a time for golemclip.sh:
//   GOLEMPLAY=<pack|boss|friend|plain>[,<every>] (GPU=1 VIEW=3d). pack: cast among bled enemies, Fire held, the Alt twice, its end. boss: a lone Gatekeeper. friend: a teammate's. plain: Visual effects off.
static partial class Shot {
  static bool GolemPlayClip(string name, Action frame) {
    var env = Environment.GetEnvironmentVariable("GOLEMPLAY"); if (env == null) return false;
    var q = env.Split(','); string look = q[0]; int every = q.Length > 1 ? int.Parse(q[1]) : 1, n = 0; var inv = System.Globalization.CultureInfo.InvariantCulture; bool boss = look == "boss", mates = look == "friend";
    const BindingFlags inst = BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance; var g = host.Game; g.Bot = false; foreach (var o in others) o.Game.Bot = false; NetPeer.PeerTimeout = 1e9;
    g.Enemies.Clear(); g.Bullets.Clear(); g.Zones.Clear(); g.Orbs.Clear(); g.Coins.Clear(); g.Loots.Clear(); g.Patches.Clear(); g.Props.Clear(); g.Minions.Clear(); g.Effects.Clear(); g.RoomsUp = false; g.Layout = LayoutId.Open; g.LayoutAge = 5f;
    V2 home = new V2(560f, 470f); Player friend = null;
    foreach (var p in g.Players.Values) { p.Stats = new Stats(); p.AegisT = 0f; foreach (var sl in p.Slots) sl.Id = AbilityId.None; if (p != me) { p.Pos = p.Disp = new V2(150f, 820f); friend = friend ?? p; } }
    var who = mates ? friend : me; who.Kit = Kit.Hemomancer; who.Role = Role.Tank; who.Def = Defs.Get(Role.Tank); who.Weapon = Defs.WeaponOf(WeaponId.BloodLash); who.MaxHp = who.Hp = who.Def.Hp; who.Pos = who.Disp = home; who.Aim = 0f; who.Slots[Upgrades.UltSlot].Id = AbilityId.BloodGolem;
    if (mates) me.Pos = me.Disp = home + new V2(-60f, 110f);
    var foes = new List<Enemy>(); var spots = boss ? new[] { new V2(150f, 0f) } : new[] { new V2(150f, -60f), new V2(190f, 20f), new V2(130f, 70f), new V2(250f, -50f), new V2(240f, 90f), new V2(100f, -110f) };
    foreach (var s in spots) { var e = (Enemy)typeof(Game).GetMethod("SpawnEnemyAt", inst).Invoke(g, new object[] { boss ? EnemyType.Gatekeeper : EnemyType.Grunt, home + s, 0f, 0, false }); e.SpawnT = 0f; e.Spawning = false; e.Speed = 0f; e.Pos = e.Disp = home + s; e.Hp = e.MaxHp = 1e6f; foes.Add(e); }
    var set = new Action<string, object>((k, v) => typeof(ArenaApp).GetField(k, f2).SetValue(app, v)); Input.mousePosition = new Vector3(-400f, 360f, 0f); Func<string, string, float> F = (k, no) => float.Parse(Environment.GetEnvironmentVariable(k) ?? no, inv);
    float zoom = F("GOLEMZOOM", "2.45"), end = F("GOLEMEND", "13.5"), from = F("GOLEMFROM", "0"), to = F("GOLEMTO", "99"); var steps = new List<string>(); if (look == "plain") set("fxOn", false);
    var cast = typeof(Game).GetMethod("HostAbility", inst); var clot = typeof(Game).GetMethod("HostClot", inst); V2 cam = home + new V2(90f, 0f);
    for (int i = -60; i < Math.Min(end, to) * 60f; i++) {
      float t = i / 60f; const float dt = 1f / 60f; V2 aim = home + (boss ? spots[0] : new V2(180f, 10f));
      foreach (int id in new List<int>(g.Enemies.Keys)) if (!foes.Contains(g.Enemies[id])) g.Enemies.Remove(id);
      for (int k = 0; k < foes.Count; k++) { var e = foes[k]; e.FireT = 99f; e.Hp = 1e6f; e.Ang = MathX.Pi; if (t < 0f || boss) e.Pos = home + spots[k]; else e.Pos = V2.Lerp(e.Pos, home + spots[k] * 0.8f, 0.04f); if (i == 0) { e.BlastStacks = 1; e.BlastOwner = who.Id; } }
      g.State = MatchState.Fighting; if (friend != null && !mates) friend.InvulnT = 1f; who.Hp = Math.Max(who.Hp, who.MaxHp * 0.5f); who.Pos = home;
      if (i == 6) { who.Slots[Upgrades.UltSlot].Charges = 1; cast.Invoke(g, new object[] { who.Id, Upgrades.UltSlot, who.Pos, false }); }
      if (t >= F("GOLEMALT", "5") && t < F("GOLEMALT", "5") + 0.02f && clot != null) clot.Invoke(g, new object[] { who, home + new V2(250f, -40f) });
      foreach (var c in others) c.Poll();  // (drawing is slow: a guest that stays silent is dropped)
      host.Poll(); g.FixedStep(dt, new PlayerInput { AimAt = aim, Fire = !mates && t >= 2.9f && (t < 4.8f || t > 6f) }); g.Update(dt); me.Disp = me.Pos; if (friend != null && mates) friend.Disp = V2.Lerp(friend.Disp, friend.Pos, 0.3f);
      Time.time += dt; Time.unscaledTime += dt; Time.deltaTime = Time.unscaledDeltaTime = dt; Time.frameCount++;
      set("camZoom", zoom); set("camFocus", cam); set("tdLean", V2.Zero); set("aimLine", false);
      if (t >= from - 0.001f && i >= 0 && i % every == 0) { GpuRecord(name + "-" + n++.ToString("000"), true, frame); steps.Add(Environment.GetEnvironmentVariable("GOLEMLABEL") == "1" ? t.ToString("0.00", inv) : ""); } else { Graphics.Card = (m, x, y, z) => { }; frame(); Graphics.Card = null; }
      GL.Tris.Clear(); GUI.Log.Clear();
    }
    File.WriteAllLines(name + ".steps", steps); Console.Error.WriteLine("{0} frames", n); Environment.Exit(0); return true;
  }
}
