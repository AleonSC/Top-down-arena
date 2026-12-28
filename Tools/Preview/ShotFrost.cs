using System; using System.Collections.Generic; using System.Reflection; using Arena; using UnityEngine;
// The Frost Lance through the real game (Core/FrostLance.cs, Winterfall.cs; looks FrostLanceLook.cs, WinterfallLook.cs), a frame at a time for frostclip.sh:
//   FROSTCLIP=<garden|winterfall|both> (GPU=1 VIEW=3d). garden: Fire held for a chain and a bit. winterfall: hurled, left to stand, called back.
//   both: hurled, a chain while it stands, called back. BALLAT=<s>,<s>: only those moments.
static partial class Shot {
  static bool FrostClip(string name, Action frame) {
    var look = Environment.GetEnvironmentVariable("FROSTCLIP"); if (look == null) return false;
    var inv = System.Globalization.CultureInfo.InvariantCulture; string only = Environment.GetEnvironmentVariable("BALLAT"); float[] at = only == null ? null : Array.ConvertAll(only.Split(','), x => float.Parse(x, inv));
    const BindingFlags inst = BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance; var g = host.Game; g.Bot = false;
    g.Enemies.Clear(); g.Bullets.Clear(); g.Zones.Clear(); g.Orbs.Clear(); g.Coins.Clear(); g.Loots.Clear(); g.Patches.Clear(); g.Props.Clear(); g.Minions.Clear(); g.Effects.Clear(); g.RoomsUp = false; g.Layout = LayoutId.Open; g.LayoutAge = 5f;
    V2 home = new V2(640f, 460f); foreach (var p in g.Players.Values) { p.DevGod = true; if (p != me) p.Pos = p.Disp = new V2(150f, 820f); }
    me.Kit = Kit.Elementalist; me.Role = Role.Tank; me.Def = Defs.Get(Role.Tank); me.Weapon = Defs.WeaponOf(WeaponId.FrostLance); me.Pos = me.Disp = home; foreach (var sl in me.Slots) sl.Id = AbilityId.None;
    bool garden = look == "garden"; V2 spot = new V2(270f, 4f);
    var foes = new List<Enemy>(); var spots = new List<V2>();
    foreach (var s in garden ? new[] { new V2(120f, -62f), new V2(140f, 48f), new V2(195f, -8f), new V2(235f, 60f) } : new[] { new V2(225f, -44f), new V2(318f, -34f), new V2(300f, 50f), new V2(215f, 44f), new V2(120f, -6f) }) {
      var e = (Enemy)typeof(Game).GetMethod("SpawnEnemyAt", inst).Invoke(g, new object[] { EnemyType.Grunt, home + s, 0f, 0, false }); e.SpawnT = 0f; e.Spawning = false; e.Speed = 0f; e.Pos = e.Disp = home + s; e.Hp = e.MaxHp = 1e6f; e.Ang = MathX.Pi; foes.Add(e); spots.Add(home + s); }
    var set = new Action<string, object>((k, v) => typeof(ArenaApp).GetField(k, f2).SetValue(app, v)); Input.mousePosition = new UnityEngine.Vector3(-400f, 360f, 0f);
    float zoom = float.Parse(Environment.GetEnvironmentVariable("BALLZOOM") ?? (garden ? "2.1" : "1.9"), inv), end = garden ? 3f : look == "both" ? 4.4f : 3.6f; int n = 0; const int pre = 90;
    Graphics.Card = (m, x, y, z) => { };
    for (int i = -pre; i < end * 60f; i++) {
      float t = i / 60f; bool fire = garden ? t >= 0.15f && t < 2f : look == "both" && t >= 0.9f && t < 2.9f, alt = !garden && (t >= 0.2f && t < 0.25f || t >= (look == "both" ? 3.1f : 2.4f) && t < (look == "both" ? 3.15f : 2.45f));
      foreach (int id in new List<int>(g.Enemies.Keys)) if (!foes.Contains(g.Enemies[id])) g.Enemies.Remove(id);
      for (int k = 0; k < foes.Count; k++) { var e = foes[k]; e.FireT = 99f; e.Hp = 1e6f; e.Ang = MathX.Pi; if (t < 0f) e.Pos = spots[k]; } g.State = MatchState.Fighting; me.Pos = home; me.InvulnT = 0f;
      host.Poll(); g.FixedStep(1f / 60f, new PlayerInput { AimAt = home + (garden ? new V2(300f, 0f) : spot), Fire = fire, WeaponAction = alt }); g.Update(1f / 60f); me.Disp = me.Pos = home;
      Time.time += 1f / 60f; Time.unscaledTime += 1f / 60f; Time.deltaTime = Time.unscaledDeltaTime = 1f / 60f; Time.frameCount++;
      set("camZoom", zoom); set("camFocus", home + new V2(garden ? 130f : 155f, garden ? 0f : -40f)); set("tdLean", V2.Zero); set("aimLine", false); set("trauma", 0f);
      bool keep = i >= 0 && (at != null ? Array.Exists(at, x => Math.Abs(x - t) < 1f / 120f) : i % 2 == 0);
      if (i == 0) Graphics.Card = null;
      if (keep) GpuRecord(name + "-" + n++.ToString("000"), true, frame); else if (i % 2 == 0) frame();
      GL.Tris.Clear(); GUI.Log.Clear();
    }
    Console.Error.WriteLine("{0} frames", n); Environment.Exit(0); return true;
  }
}
