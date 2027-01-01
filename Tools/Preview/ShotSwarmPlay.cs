using System; using System.Collections.Generic; using System.IO; using System.Linq; using System.Reflection; using Arena; using UnityEngine;
// The Needle Swarm through the real game (Core/NeedleSwarm.cs; look Views/Models/SwarmMoves.cs), a frame at a time for swarmclip.sh:
//   SWARMPLAY=<fire|alt>[,<every>] (GPU=1 VIEW=3d). fire: Murmuration held over three enemies, then let go. alt: the Iron Maiden round a pack with a heavy in it.
static partial class Shot {
  static bool SwarmPlayClip(string name, Action frame) {
    var env = Environment.GetEnvironmentVariable("SWARMPLAY"); if (env == null) return false;
    var q = env.Split(','); bool alt = q[0] == "alt"; int every = q.Length > 1 ? int.Parse(q[1]) : 1, n = 0; var inv = System.Globalization.CultureInfo.InvariantCulture;
    const BindingFlags inst = BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance; var g = host.Game; g.Bot = false;
    g.Enemies.Clear(); g.Bullets.Clear(); g.Zones.Clear(); g.Orbs.Clear(); g.Coins.Clear(); g.Loots.Clear(); g.Patches.Clear(); g.Props.Clear(); g.Minions.Clear(); g.Effects.Clear(); g.RoomsUp = false; g.Layout = LayoutId.Open; g.LayoutAge = 5f;
    V2 home = new V2(640f, 460f), mate = home + new V2(40f, 420f), spot = home + (alt ? new V2(200f, -6f) : new V2(205f, -4f));
    foreach (var p in g.Players.Values) { p.Stats = new Stats(); p.AegisT = 0f; foreach (var sl in p.Slots) sl.Id = AbilityId.None; if (p != me) p.Pos = p.Disp = new V2(150f, 820f); }
    me.Kit = Kit.Hemomancer; me.Role = Role.Dps; me.Def = Defs.Get(Role.Dps); me.Weapon = Defs.WeaponOf(WeaponId.NeedleSwarm); me.MaxHp = me.Hp = me.Def.Hp; me.Pos = me.Disp = home; me.Aim = 0f;
    var ally = g.Players.Values.First(p => p != me); ally.Kit = Kit.Soldier; ally.Role = Role.Dps; ally.Def = Defs.Get(Role.Dps); ally.Weapon = Defs.Weapon(Role.Dps, Kit.Soldier, 0); ally.MaxHp = ally.Def.Hp; ally.Hp = ally.MaxHp;
    var foes = new List<Enemy>(); var spots = alt ? new[] { new V2(150f, -48f), new V2(252f, -46f), new V2(262f, 34f), new V2(160f, 50f), new V2(206f, -4f) } : new[] { new V2(182f, -42f), new V2(246f, 8f), new V2(178f, 44f) };
    for (int k = 0; k < spots.Length; k++) { var e = (Enemy)typeof(Game).GetMethod("SpawnEnemyAt", inst).Invoke(g, new object[] { alt && k == 4 ? EnemyType.Gnomon : EnemyType.Grunt, home + spots[k], 0f, 0, false }); e.SpawnT = 0f; e.Spawning = false; e.Speed = 0f; e.Pos = e.Disp = home + spots[k]; e.Hp = e.MaxHp = 1e6f; foes.Add(e); }
    var set = new Action<string, object>((k, v) => typeof(ArenaApp).GetField(k, f2).SetValue(app, v)); Input.mousePosition = new Vector3(-400f, 360f, 0f); float zoom = float.Parse(Environment.GetEnvironmentVariable("SWARMZOOM") ?? "2.8", inv), end = float.Parse(Environment.GetEnvironmentVariable("SWARMEND") ?? (alt ? "2.8" : "3.2"), inv); var steps = new List<string>();
    for (int i = -60; i < end * 60f; i++) {
      float t = i / 60f; const float dt = 1f / 60f; bool fire = !alt && t >= 0.15f && t < 2.3f, press = alt && t >= 0.15f && t < 0.19f;
      foreach (int id in new List<int>(g.Enemies.Keys)) if (!foes.Contains(g.Enemies[id])) g.Enemies.Remove(id);
      for (int k = 0; k < foes.Count; k++) { var e = foes[k]; e.FireT = 99f; e.Hp = 1e6f; e.Ang = MathX.Pi; if (t < 0f) e.Pos = home + spots[k]; } g.State = MatchState.Fighting; me.Pos = home; me.InvulnT = 0f; me.Hp = me.MaxHp; ally.Pos = mate; ally.InvulnT = 0f; ally.Flash = 0f; ally.Firing = false; ally.FireCd = 9f;
      foreach (var c in others) c.Poll();  // (drawing is slow: a guest that stays silent is dropped)
      host.Poll(); g.FixedStep(dt, new PlayerInput { AimAt = alt ? spot : spot + new V2(34f * Mathf.Sin(t * 2.2f), 0f), Fire = fire, WeaponAction = press }); g.Update(dt); me.Disp = me.Pos = home; ally.Disp = mate; ally.Aim = 0f;
      Time.time += dt; Time.unscaledTime += dt; Time.deltaTime = Time.unscaledDeltaTime = dt; Time.frameCount++;
      set("camZoom", zoom); bool body = Environment.GetEnvironmentVariable("SWARMBODY") == "1"; set("camFocus", body ? home : home + new V2(alt ? 126f : 130f, -14f)); set("tdLean", V2.Zero); set("aimLine", false);
      if (i >= 0 && i % every == 0) { GpuRecord(name + "-" + n++.ToString("000"), true, frame); steps.Add(Environment.GetEnvironmentVariable("SWARMLABEL") == "1" ? t.ToString("0.00", inv) : ""); } else { Graphics.Card = (m, x, y, z) => { }; frame(); Graphics.Card = null; }
      GL.Tris.Clear(); GUI.Log.Clear();
    }
    File.WriteAllLines(name + ".steps", steps); Console.Error.WriteLine("{0} frames", n); Environment.Exit(0); return true;
  }
}
