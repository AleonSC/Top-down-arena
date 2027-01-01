using System; using System.Collections.Generic; using System.IO; using System.Linq; using System.Reflection; using Arena; using UnityEngine;
// The Gore Mortar through the real game (Core/GoreMortar.cs, Core/RedLeap.cs; looks Views/Models/GoreMoves.cs), a frame at a time for goreclip.sh:
//   GOREPLAY=<fire|alt>[,<every>] (GPU=1 VIEW=3d). fire: Three Shells, Fire held for a chain. alt: the Red Leap into a pack.
static partial class Shot {
  static bool GorePlayClip(string name, Action frame) {
    var env = Environment.GetEnvironmentVariable("GOREPLAY"); if (env == null) return false;
    var q = env.Split(','); bool alt = q[0] == "alt"; int every = q.Length > 1 ? int.Parse(q[1]) : 1, n = 0; var inv = System.Globalization.CultureInfo.InvariantCulture;
    const BindingFlags inst = BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance; var g = host.Game; g.Bot = false; foreach (var o in others) o.Game.Bot = false; NetPeer.PeerTimeout = 1e9;
    g.Enemies.Clear(); g.Bullets.Clear(); g.Zones.Clear(); g.Orbs.Clear(); g.Coins.Clear(); g.Loots.Clear(); g.Patches.Clear(); g.Props.Clear(); g.Minions.Clear(); g.Effects.Clear(); g.RoomsUp = false; g.Layout = LayoutId.Open; g.LayoutAge = 5f;
    V2 home = new V2(560f, 460f), aim = home + (alt ? new V2(238f, -4f) : new V2(220f, 2f));
    foreach (var p in g.Players.Values) { p.Stats = new Stats(); p.AegisT = 0f; foreach (var sl in p.Slots) sl.Id = AbilityId.None; if (p != me) p.Pos = p.Disp = new V2(150f, 820f); }
    me.Kit = Kit.Hemomancer; me.Role = Role.Tank; me.Def = Defs.Get(Role.Tank); me.Weapon = Defs.WeaponOf(WeaponId.GoreMortar); me.MaxHp = me.Hp = me.Def.Hp; me.Pos = me.Disp = home; me.Aim = 0f;
    var foes = new List<Enemy>(); V2 mid = aim - home; var spots = new[] { mid + new V2(-52f, -26f), mid + new V2(6f, 10f), mid + new V2(-26f, 44f), mid + new V2(44f, -36f), mid + new V2(52f, 30f) };
    foreach (var s in spots) { var e = (Enemy)typeof(Game).GetMethod("SpawnEnemyAt", inst).Invoke(g, new object[] { EnemyType.Grunt, home + s, 0f, 0, false }); e.SpawnT = 0f; e.Spawning = false; e.Speed = 0f; e.Pos = e.Disp = home + s; e.Hp = e.MaxHp = 1e6f; foes.Add(e); }
    var set = new Action<string, object>((k, v) => typeof(ArenaApp).GetField(k, f2).SetValue(app, v)); Input.mousePosition = new Vector3(-400f, 360f, 0f); float zoom = float.Parse(Environment.GetEnvironmentVariable("GOREZOOM") ?? "2.7", inv), end = alt ? 2.6f : 4f; var steps = new List<string>();
    for (int i = -60; i < end * 60f; i++) {
      float t = i / 60f; const float dt = 1f / 60f; bool fire = !alt && t >= 0.1f && t < 2.2f, press = alt && t >= 0.1f && t < 0.11f;
      foreach (int id in new List<int>(g.Enemies.Keys)) if (!foes.Contains(g.Enemies[id])) g.Enemies.Remove(id);
      for (int k = 0; k < foes.Count; k++) { var e = foes[k]; e.FireT = 99f; e.Hp = 1e6f; e.Ang = MathX.Pi; if (t < 0f) e.Pos = home + spots[k]; } g.State = MatchState.Fighting; me.Hp = me.MaxHp; if (t < 0f || !alt) me.Pos = home;
      foreach (var c in others) c.Poll();  // (drawing is slow: a guest that stays silent is dropped)
      host.Poll(); g.FixedStep(dt, new PlayerInput { AimAt = aim, Fire = fire, WeaponAction = press }); g.Update(dt); me.Disp = me.Pos;
      Time.time += dt; Time.unscaledTime += dt; Time.deltaTime = Time.unscaledDeltaTime = dt; Time.frameCount++;
      set("camZoom", zoom); set("camFocus", home + new V2(150f, -40f)); set("tdLean", V2.Zero); set("aimLine", false);
      if (i >= 0 && i % every == 0) { GpuRecord(name + "-" + n++.ToString("000"), true, frame); steps.Add(Environment.GetEnvironmentVariable("GORELABEL") == "1" ? t.ToString("0.00", inv) : ""); } else { Graphics.Card = (m, x, y, z) => { }; frame(); Graphics.Card = null; }
      GL.Tris.Clear(); GUI.Log.Clear();
    }
    File.WriteAllLines(name + ".steps", steps); Console.Error.WriteLine("{0} frames; he ends {1:0} px on", n, me.Pos.X - home.X); Environment.Exit(0); return true;
  }
}
