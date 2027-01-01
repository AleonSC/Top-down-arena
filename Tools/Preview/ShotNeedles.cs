using System; using System.Collections.Generic; using System.IO; using System.Linq; using System.Reflection; using Arena; using UnityEngine;
// The Acupuncture Needles through the real game (Core/AcupunctureNeedles.cs, Core/StrawDoll.cs; looks Views/Models/NeedleMoves.cs), a frame at a time for needleclip.sh:
//   NEEDLEPLAY=<fire|mate|alt>[,<every>] (GPU=1 VIEW=3d). fire: the Pincushion held, a chain and the start of the next, at three enemies. mate: the same with a hurt teammate among them. alt: the Straw Doll on a pack with a heavy in it.
static partial class Shot {
  static bool NeedlePlayClip(string name, Action frame) {
    var env = Environment.GetEnvironmentVariable("NEEDLEPLAY"); if (env == null) return false;
    var q = env.Split(','); bool alt = q[0] == "alt", heal = q[0] == "mate"; int every = q.Length > 1 ? int.Parse(q[1]) : 1, n = 0; var inv = System.Globalization.CultureInfo.InvariantCulture;
    const BindingFlags inst = BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance; var g = host.Game; g.Bot = false;
    g.Enemies.Clear(); g.Bullets.Clear(); g.Zones.Clear(); g.Orbs.Clear(); g.Coins.Clear(); g.Loots.Clear(); g.Patches.Clear(); g.Props.Clear(); g.Minions.Clear(); g.Effects.Clear(); g.RoomsUp = false; g.Layout = LayoutId.Open; g.LayoutAge = 5f;
    V2 home = new V2(640f, 460f), mate = home + (alt ? new V2(30f, 92f) : heal ? new V2(140f, 20f) : new V2(40f, 420f)), aim = home + (alt ? new V2(205f, -6f) : heal ? new V2(140f, 20f) : new V2(190f, -8f));
    foreach (var p in g.Players.Values) { p.Stats = new Stats(); p.AegisT = 0f; foreach (var sl in p.Slots) sl.Id = AbilityId.None; if (p != me) p.Pos = p.Disp = new V2(150f, 820f); }
    me.Kit = Kit.Ninja; me.Role = Role.Healer; me.Def = Defs.Get(Role.Healer); me.Weapon = Defs.WeaponOf(WeaponId.AcupunctureNeedles); me.MaxHp = me.Hp = me.Def.Hp; me.Pos = me.Disp = home; me.Aim = 0f;
    var ally = g.Players.Values.First(p => p != me); ally.Kit = Kit.Soldier; ally.Role = Role.Dps; ally.Def = Defs.Get(Role.Dps); ally.Weapon = Defs.Weapon(Role.Dps, Kit.Soldier, 0); ally.MaxHp = ally.Def.Hp; ally.Hp = ally.MaxHp * (alt || heal ? 0.35f : 1f);
    var foes = new List<Enemy>(); var spots = alt ? new[] { new V2(160f, -52f), new V2(262f, -44f), new V2(276f, 34f), new V2(172f, 60f), new V2(222f, -4f) } : heal ? new[] { new V2(215f, -48f), new V2(250f, 30f) } : new[] { new V2(188f, -8f), new V2(232f, -66f), new V2(226f, 52f) };
    for (int k = 0; k < spots.Length; k++) { var e = (Enemy)typeof(Game).GetMethod("SpawnEnemyAt", inst).Invoke(g, new object[] { alt && k == 4 ? EnemyType.Gnomon : EnemyType.Grunt, home + spots[k], 0f, 0, false }); e.SpawnT = 0f; e.Spawning = false; e.Speed = 0f; e.Pos = e.Disp = home + spots[k]; e.Hp = e.MaxHp = 1e6f; foes.Add(e); }
    var set = new Action<string, object>((k, v) => typeof(ArenaApp).GetField(k, f2).SetValue(app, v)); Input.mousePosition = new Vector3(-400f, 360f, 0f); float zoom = float.Parse(Environment.GetEnvironmentVariable("NEEDLEZOOM") ?? "2.8", inv), end = float.Parse(Environment.GetEnvironmentVariable("NEEDLEEND") ?? (alt ? "2.6" : "2.5"), inv); var steps = new List<string>();
    for (int i = -60; i < end * 60f; i++) {
      float t = i / 60f; const float dt = 1f / 60f; bool fire = !alt && t >= 0.15f, press = alt && t >= 0.15f && t < 0.19f;
      foreach (int id in new List<int>(g.Enemies.Keys)) if (!foes.Contains(g.Enemies[id])) g.Enemies.Remove(id);
      for (int k = 0; k < foes.Count; k++) { var e = foes[k]; e.FireT = 99f; e.Hp = 1e6f; e.Ang = MathX.Pi; if (t < 0f) e.Pos = home + spots[k]; } g.State = MatchState.Fighting; me.Pos = home; me.InvulnT = 0f; ally.Pos = mate; ally.InvulnT = 0f; ally.Flash = 0f; ally.Firing = false; ally.FireCd = 9f;
      foreach (var c in others) c.Poll();  // (drawing is slow: a guest that stays silent is dropped)
      host.Poll(); g.FixedStep(dt, new PlayerInput { AimAt = aim, Fire = fire, WeaponAction = press }); g.Update(dt); me.Disp = me.Pos = home; ally.Disp = mate; ally.Aim = 0f;
      Time.time += dt; Time.unscaledTime += dt; Time.deltaTime = Time.unscaledDeltaTime = dt; Time.frameCount++;
      set("camZoom", zoom); set("camFocus", home + new V2(alt ? 130f : 120f, -10f)); set("tdLean", V2.Zero); set("aimLine", false);
      if (i >= 0 && i % every == 0) { GpuRecord(name + "-" + n++.ToString("000"), true, frame); steps.Add(Environment.GetEnvironmentVariable("NEEDLELABEL") == "1" ? t.ToString("0.00", inv) : ""); } else { Graphics.Card = (m, x, y, z) => { }; frame(); Graphics.Card = null; }
      GL.Tris.Clear(); GUI.Log.Clear();
    }
    File.WriteAllLines(name + ".steps", steps); Console.Error.WriteLine("{0} frames", n); Environment.Exit(0); return true;
  }
}
