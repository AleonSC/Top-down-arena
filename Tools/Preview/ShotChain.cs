using System; using System.Collections.Generic; using System.IO; using System.Linq; using System.Reflection; using Arena; using UnityEngine;
// Chain Light through the real game (Core/ChainLight.cs, Core/ChainWheel.cs; looks Views/Models/ChainMoves.cs), a frame at a time for chainclip.sh:
//   CHAINPLAY=<fire|alt>[,<every>] (GPU=1 VIEW=3d). fire: Live Chain held till it's whole, then let go. alt: the Chain Wheel with enemies on you and their shots coming in.
static partial class Shot {
  static bool ChainPlayClip(string name, Action frame) {
    var env = Environment.GetEnvironmentVariable("CHAINPLAY"); if (env == null) return false;
    var q = env.Split(','); bool alt = q[0] == "alt"; int every = q.Length > 1 ? int.Parse(q[1]) : 1, n = 0; var inv = System.Globalization.CultureInfo.InvariantCulture;
    const BindingFlags inst = BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance; var g = host.Game; g.Bot = false;
    g.Enemies.Clear(); g.Bullets.Clear(); g.Zones.Clear(); g.Orbs.Clear(); g.Coins.Clear(); g.Loots.Clear(); g.Patches.Clear(); g.Props.Clear(); g.Minions.Clear(); g.Effects.Clear(); g.RoomsUp = false; g.Layout = LayoutId.Open; g.LayoutAge = 5f;
    V2 home = new V2(640f, 460f), mate = home + (alt ? new V2(-34f, 58f) : new V2(126f, 66f)), aim = home + (alt ? new V2(200f, -4f) : new V2(150f, -24f));
    foreach (var p in g.Players.Values) { p.Stats = new Stats(); p.AegisT = 0f; foreach (var sl in p.Slots) sl.Id = AbilityId.None; if (p != me) p.Pos = p.Disp = new V2(150f, 820f); }
    me.Kit = Kit.Elementalist; me.Role = Role.Healer; me.Def = Defs.Get(Role.Healer); me.Weapon = Defs.WeaponOf(WeaponId.ChainLight); me.MaxHp = me.Hp = me.Def.Hp; me.Pos = me.Disp = home; me.Aim = 0f;
    var ally = g.Players.Values.First(p => p != me); ally.Kit = Kit.Soldier; ally.Role = Role.Dps; ally.Def = Defs.Get(Role.Dps); ally.Weapon = Defs.Weapon(Role.Dps, Kit.Soldier, 0); ally.MaxHp = ally.Def.Hp; ally.Hp = ally.MaxHp * 0.35f;
    var foes = new List<Enemy>(); var spots = alt ? new[] { new V2(92f, -44f), new V2(100f, 40f), new V2(-84f, -58f), new V2(16f, -102f) } : new[] { new V2(150f, -24f), new V2(214f, -56f), new V2(266f, 0f), new V2(220f, 56f) };
    foreach (var s in spots) { var e = (Enemy)typeof(Game).GetMethod("SpawnEnemyAt", inst).Invoke(g, new object[] { EnemyType.Grunt, home + s, 0f, 0, false }); e.SpawnT = 0f; e.Spawning = false; e.Speed = 0f; e.Pos = e.Disp = home + s; e.Hp = e.MaxHp = 1e6f; foes.Add(e); }
    var set = new Action<string, object>((k, v) => typeof(ArenaApp).GetField(k, f2).SetValue(app, v)); Input.mousePosition = new Vector3(-400f, 360f, 0f); float zoom = float.Parse(Environment.GetEnvironmentVariable("CHAINZOOM") ?? "2.8", inv), end = alt ? 2.5f : 3.6f; var steps = new List<string>();
    for (int i = -60; i < end * 60f; i++) {
      float t = i / 60f; const float dt = 1f / 60f; bool fire = !alt && t >= 0.15f && t < 2.3f, press = alt && t >= 0.1f && t < 0.13f;
      if (alt && i >= 6 && i < 80 && i % 8 == 0) { V2 from = V2.FromAngle(i * 1.7f); typeof(Game).GetMethod("SpawnBullet", inst).Invoke(g, new object[] { (byte)10, home + from * 250f, from * -330f, 0f, 1.2f, 6f, 0, false, 0f }); }
      foreach (int id in new List<int>(g.Enemies.Keys)) if (!foes.Contains(g.Enemies[id])) g.Enemies.Remove(id);
      for (int k = 0; k < foes.Count; k++) { var e = foes[k]; e.FireT = 99f; e.Hp = 1e6f; e.Ang = MathX.Pi; if (t < 0f) e.Pos = home + spots[k]; }
      if (t < 0f) ally.Hp = ally.MaxHp * 0.35f; g.State = MatchState.Fighting; me.Pos = home; me.InvulnT = 0f; ally.Pos = mate; ally.InvulnT = 0f; ally.Flash = 0f;
      foreach (var c in others) c.Poll();  // (drawing is slow: a guest that stays silent is dropped)
      host.Poll(); g.FixedStep(dt, new PlayerInput { AimAt = aim, Fire = fire, WeaponAction = press }); g.Update(dt); me.Disp = me.Pos = home; ally.Disp = mate; ally.Aim = 0f;
      Time.time += dt; Time.unscaledTime += dt; Time.deltaTime = Time.unscaledDeltaTime = dt; Time.frameCount++;
      set("camZoom", zoom); set("camFocus", home + new V2(alt ? 10f : 140f, -6f)); set("tdLean", V2.Zero); set("aimLine", false);
      if (i >= 0 && i % every == 0) { GpuRecord(name + "-" + n++.ToString("000"), true, frame); steps.Add(Environment.GetEnvironmentVariable("CHAINLABEL") == "1" ? t.ToString("0.00", inv) : ""); } else { Graphics.Card = (m, x, y, z) => { }; frame(); Graphics.Card = null; }
      GL.Tris.Clear(); GUI.Log.Clear();
    }
    File.WriteAllLines(name + ".steps", steps); Console.Error.WriteLine("{0} frames", n); Environment.Exit(0); return true;
  }
}
