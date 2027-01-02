using System; using System.Collections.Generic; using System.IO; using System.Linq; using System.Reflection; using Arena; using UnityEngine;
// The Vein Tether through the real game (Core/VeinTether.cs, Core/Lamprey.cs; looks Views/Models/VeinMoves.cs), a frame at a time for veinclip.sh:
//   VEINPLAY=<fire|alt|boss>[,<every>] (GPU=1 VIEW=3d). fire: held on one grunt for three beats, swung on to the next, let go; a hurt ally near. alt: the Lamprey on four of them. boss: the beam, then the Lamprey, on a Gatekeeper.
static partial class Shot {
  static bool VeinPlayClip(string name, Action frame) {
    var env = Environment.GetEnvironmentVariable("VEINPLAY"); if (env == null) return false;
    var q = env.Split(','); string look = q[0]; bool alt = look == "alt"; int every = q.Length > 1 ? int.Parse(q[1]) : 1, n = 0; var inv = System.Globalization.CultureInfo.InvariantCulture;
    const BindingFlags inst = BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance; var g = host.Game; g.Bot = false; foreach (var o in others) o.Game.Bot = false; NetPeer.PeerTimeout = 1e9;
    g.Enemies.Clear(); g.Bullets.Clear(); g.Zones.Clear(); g.Orbs.Clear(); g.Coins.Clear(); g.Loots.Clear(); g.Patches.Clear(); g.Props.Clear(); g.Minions.Clear(); g.Effects.Clear(); g.RoomsUp = false; g.Layout = LayoutId.Open; g.LayoutAge = 5f;
    V2 home = new V2(620f, 460f), aim = home + new V2(200f, -50f), next = home + new V2(190f, 62f), mate = home + new V2(-64f, 74f); Player friend = null;
    foreach (var p in g.Players.Values) { p.Stats = new Stats(); p.AegisT = 0f; foreach (var sl in p.Slots) sl.Id = AbilityId.None; if (p != me) { p.Pos = p.Disp = friend == null ? mate : new V2(150f, 820f); friend = friend ?? p; p.Kit = Kit.Knight; p.Role = Role.Tank; p.Def = Defs.Get(Role.Tank); p.Weapon = Defs.WeaponOf(WeaponId.Greatsword); } }
    me.Kit = Kit.Hemomancer; me.Role = Role.Healer; me.Def = Defs.Get(Role.Healer); me.Weapon = Defs.WeaponOf(WeaponId.VeinTether); me.MaxHp = me.Def.Hp; me.Hp = me.MaxHp * 0.5f; me.Pos = me.Disp = home; me.Aim = 0f;
    var foes = new List<Enemy>(); var spots = look == "boss" ? new[] { new V2(200f, -50f) }
      : alt ? new[] { new V2(110f, -40f), new V2(160f, -14f), new V2(214f, -72f), new V2(250f, -40f) } : new[] { new V2(200f, -50f), new V2(190f, 62f), new V2(232f, -84f) };
    foreach (var s in spots) { var e = (Enemy)typeof(Game).GetMethod("SpawnEnemyAt", inst).Invoke(g, new object[] { look == "boss" && foes.Count == 0 ? EnemyType.Gatekeeper : EnemyType.Grunt, home + s, 0f, 0, false }); e.SpawnT = 0f; e.Spawning = false; e.Speed = 0f; e.Pos = e.Disp = home + s; e.Hp = e.MaxHp = 1e6f; foes.Add(e); }
    var set = new Action<string, object>((k, v) => typeof(ArenaApp).GetField(k, f2).SetValue(app, v)); Input.mousePosition = new Vector3(-400f, 360f, 0f); float zoom = float.Parse(Environment.GetEnvironmentVariable("VEINZOOM") ?? "2.7", inv), end = alt ? 2.9f : look == "boss" ? 4.6f : 4.2f; var steps = new List<string>();
    float from = float.Parse(Environment.GetEnvironmentVariable("VEINFROM") ?? "0", inv), to = float.Parse(Environment.GetEnvironmentVariable("VEINTO") ?? "9", inv);
    for (int i = -60; i < Math.Min(end, to) * 60f; i++) {
      float t = i / 60f; const float dt = 1f / 60f; bool press = t >= (look == "boss" ? 2.1f : 0.1f) && t < (look == "boss" ? 2.12f : 0.12f), held = !alt && t >= 0.1f && t < (look == "boss" ? 2f : 3.3f); V2 to1 = V2.Lerp(aim, next, look == "fire" ? MathX.Clamp01((t - 2.1f) / 0.14f) : 0f);
      foreach (int id in new List<int>(g.Enemies.Keys)) if (!foes.Contains(g.Enemies[id])) g.Enemies.Remove(id);
      for (int k = 0; k < foes.Count; k++) { var e = foes[k]; e.FireT = 99f; e.Hp = 1e6f; e.Ang = MathX.Pi; if (t < 0f || look == "boss" && k == 0) e.Pos = home + spots[k]; } g.State = MatchState.Fighting; me.Pos = home; me.InvulnT = 0f; friend.Pos = friend.Disp = mate; friend.InvulnT = 0f; friend.FireCd = 9f; g.Bullets.Clear(); friend.Hp = Math.Min(friend.Hp, friend.MaxHp * 0.6f);
      foreach (var c in others) c.Poll();  // (drawing is slow: a guest that stays silent is dropped)
      host.Poll(); g.FixedStep(dt, new PlayerInput { AimAt = to1, Fire = held, WeaponAction = press && look != "fire" }); g.Update(dt); me.Disp = me.Pos = home;
      Time.time += dt; Time.unscaledTime += dt; Time.deltaTime = Time.unscaledDeltaTime = dt; Time.frameCount++;
      set("camZoom", zoom); set("camFocus", home + new V2(92f, -20f)); set("tdLean", V2.Zero); set("aimLine", false);
      if (t >= from - 0.001f && i >= 0 && i % every == 0) { GpuRecord(name + "-" + n++.ToString("000"), true, frame); steps.Add(Environment.GetEnvironmentVariable("VEINLABEL") == "1" ? (t - 0.1f).ToString("0.00", inv) : ""); } else { Graphics.Card = (m, x, y, z) => { }; frame(); Graphics.Card = null; }
      GL.Tris.Clear(); GUI.Log.Clear();
    }
    File.WriteAllLines(name + ".steps", steps); Console.Error.WriteLine("{0} frames", n); Environment.Exit(0); return true;
  }
}
