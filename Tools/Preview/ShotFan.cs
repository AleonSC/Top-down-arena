using System; using System.Collections.Generic; using System.IO; using System.Linq; using System.Reflection; using Arena; using UnityEngine;
// The Spirit Fan through the real game (Core/SpiritFan.cs, Core/GreatFan.cs; looks Views/Models/FanMoves.cs), a frame at a time for fanclip.sh:
//   FANPLAY=<fire|alt>[,<every>] (GPU=1 VIEW=3d). fire: Updraft, Fire held for a chain and the start of the next. alt: the Great Fan into a pack and its shots, with a heavy in it.
static partial class Shot {
  static bool FanPlayClip(string name, Action frame) {
    var env = Environment.GetEnvironmentVariable("FANPLAY"); if (env == null) return false;
    var q = env.Split(','); bool alt = q[0] == "alt"; int every = q.Length > 1 ? int.Parse(q[1]) : 1, n = 0; var inv = System.Globalization.CultureInfo.InvariantCulture;
    const BindingFlags inst = BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance; var g = host.Game; g.Bot = false;
    g.Enemies.Clear(); g.Bullets.Clear(); g.Zones.Clear(); g.Orbs.Clear(); g.Coins.Clear(); g.Loots.Clear(); g.Patches.Clear(); g.Props.Clear(); g.Minions.Clear(); g.Effects.Clear(); g.RoomsUp = false; g.Layout = LayoutId.Open; g.LayoutAge = 5f;
    V2 home = new V2(640f, 460f), mate = home + (alt ? new V2(64f, 78f) : new V2(66f, 76f)), aim = home + new V2(alt ? 220f : 150f, 2f);
    foreach (var p in g.Players.Values) { p.Stats = new Stats(); p.AegisT = 0f; foreach (var sl in p.Slots) sl.Id = AbilityId.None; if (p != me) p.Pos = p.Disp = new V2(150f, 820f); }
    me.Kit = Kit.Ninja; me.Role = Role.Healer; me.Def = Defs.Get(Role.Healer); me.Weapon = Defs.WeaponOf(WeaponId.SpiritFan); me.MaxHp = me.Hp = me.Def.Hp; me.Pos = me.Disp = home; me.Aim = 0f;
    var ally = g.Players.Values.First(p => p != me); ally.Kit = Kit.Soldier; ally.Role = Role.Dps; ally.Def = Defs.Get(Role.Dps); ally.Weapon = Defs.Weapon(Role.Dps, Kit.Soldier, 0); ally.MaxHp = ally.Def.Hp; ally.Hp = ally.MaxHp * 0.35f;
    var foes = new List<Enemy>(); var spots = alt ? new[] { new V2(92f, -62f), new V2(140f, 2f), new V2(112f, 54f), new V2(178f, -46f), new V2(30f, -92f) } : new[] { new V2(118f, -44f), new V2(168f, 6f), new V2(126f, 44f), new V2(212f, -34f), new V2(222f, 40f) };
    foreach (var s in spots) { var e = (Enemy)typeof(Game).GetMethod("SpawnEnemyAt", inst).Invoke(g, new object[] { EnemyType.Grunt, home + s, 0f, 0, false }); e.SpawnT = 0f; e.Spawning = false; e.Speed = 0f; e.Pos = e.Disp = home + s; e.Hp = e.MaxHp = 1e6f; foes.Add(e); }
    var hail = new[] { new V2(74f, -96f), new V2(128f, -74f), new V2(96f, -26f), new V2(150f, -34f), new V2(112f, 20f), new V2(170f, 26f), new V2(84f, 62f), new V2(134f, 78f), new V2(40f, 112f) }; var spawnShot = typeof(Game).GetMethod("SpawnBullet", inst);
    var set = new Action<string, object>((k, v) => typeof(ArenaApp).GetField(k, f2).SetValue(app, v)); Input.mousePosition = new Vector3(-400f, 360f, 0f); float zoom = float.Parse(Environment.GetEnvironmentVariable("FANZOOM") ?? (alt ? "2.6" : "2.9"), inv), end = alt ? 1.9f : 2.5f; var steps = new List<string>();
    for (int i = -60; i < end * 60f; i++) {
      float t = i / 60f; const float dt = 1f / 60f; bool fire = !alt && t >= 0.1f, press = alt && t >= 0.1f && t < 0.14f;
      foreach (int id in new List<int>(g.Enemies.Keys)) if (!foes.Contains(g.Enemies[id])) g.Enemies.Remove(id);
      if (alt && i == 12) foreach (var s in hail) { var args = spawnShot.GetParameters().Select(x => x.HasDefaultValue ? x.DefaultValue : null).ToArray(); object[] set1 = { Defs.SmallShot, home + s + s.Normalized() * 80f, s.Normalized() * -150f, 0f, 3f, 5f, 0 }; for (int k = 0; k < set1.Length; k++) args[k] = set1[k]; spawnShot.Invoke(g, args); }
      for (int k = 0; k < foes.Count; k++) { var e = foes[k]; e.FireT = 99f; e.Hp = 1e6f; e.Ang = MathX.Pi; if (t < 0f) e.Pos = home + spots[k]; } g.State = MatchState.Fighting; me.Pos = home; me.InvulnT = 0f; me.Hp = me.MaxHp; ally.Pos = mate; ally.InvulnT = 0f; ally.Flash = 0f; ally.FireCd = 9f;
      foreach (var c in others) c.Poll();  // (drawing is slow: a guest that stays silent is dropped)
      host.Poll(); g.FixedStep(dt, new PlayerInput { AimAt = aim, Fire = fire, WeaponAction = press }); g.Update(dt); me.Disp = me.Pos = home; ally.Disp = mate; ally.Aim = 0f;
      Time.time += dt; Time.unscaledTime += dt; Time.deltaTime = Time.unscaledDeltaTime = dt; Time.frameCount++;
      set("camZoom", zoom); set("camFocus", home + (alt ? new V2(110f, -16f) : new V2(112f, -22f))); set("tdLean", V2.Zero); set("aimLine", false);
      if (i >= 0 && i % every == 0) { GpuRecord(name + "-" + n++.ToString("000"), true, frame); steps.Add(Environment.GetEnvironmentVariable("FANLABEL") == "1" ? t.ToString("0.00", inv) : ""); } else { Graphics.Card = (m, x, y, z) => { }; frame(); Graphics.Card = null; }
      GL.Tris.Clear(); GUI.Log.Clear();
    }
    File.WriteAllLines(name + ".steps", steps); Console.Error.WriteLine("{0} frames; hit {1}", n, string.Join(" ", foes.Select(e => e.Pos.DistanceTo(home).ToString("0", inv)).ToArray())); Environment.Exit(0); return true;
  }
}
