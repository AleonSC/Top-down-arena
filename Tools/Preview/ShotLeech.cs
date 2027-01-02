using System; using System.Collections.Generic; using System.IO; using System.Linq; using System.Reflection; using Arena; using UnityEngine;
// The Leech Tendrils through the real game (Core/LeechTendrils.cs, Core/SwallowWhole.cs; looks Views/Models/LeechMoves.cs), a frame at a time for leechclip.sh:
//   LEECHPLAY=<fire|alt|lone|boss|latch>[,<every>] (GPU=1 VIEW=3d). fire: the Thresher on five grunts. alt: Swallow Whole on them, the cursor moved on for the spit. lone: one grunt. boss: latched on to a Gatekeeper. latch: Swallow Whole on a Warden.
static partial class Shot {
  static bool LeechPlayClip(string name, Action frame) {
    var env = Environment.GetEnvironmentVariable("LEECHPLAY"); if (env == null) return false;
    var q = env.Split(','); string look = q[0]; bool alt = look == "alt" || look == "latch"; int every = q.Length > 1 ? int.Parse(q[1]) : 1, n = 0; var inv = System.Globalization.CultureInfo.InvariantCulture;
    const BindingFlags inst = BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance; var g = host.Game; g.Bot = false; foreach (var o in others) o.Game.Bot = false; NetPeer.PeerTimeout = 1e9;
    g.Enemies.Clear(); g.Bullets.Clear(); g.Zones.Clear(); g.Orbs.Clear(); g.Coins.Clear(); g.Loots.Clear(); g.Patches.Clear(); g.Props.Clear(); g.Minions.Clear(); g.Effects.Clear(); g.RoomsUp = false; g.Layout = LayoutId.Open; g.LayoutAge = 5f;
    V2 home = new V2(640f, 460f), aim = home + new V2(alt ? 170f : 158f, alt ? 2f : 4f), spit = home + new V2(262f, 26f);
    foreach (var p in g.Players.Values) { p.Stats = new Stats(); p.AegisT = 0f; foreach (var sl in p.Slots) sl.Id = AbilityId.None; if (p != me) p.Pos = p.Disp = new V2(150f, 820f); }
    me.Kit = Kit.Hemomancer; me.Role = Role.Tank; me.Def = Defs.Get(Role.Tank); me.Weapon = Defs.WeaponOf(WeaponId.LeechTendrils); me.MaxHp = me.Def.Hp; me.Hp = me.MaxHp * 0.5f; me.Pos = me.Disp = home; me.Aim = 0f;
    var foes = new List<Enemy>(); var spots = look == "lone" ? new[] { new V2(120f, 0f) } : look == "latch" ? new[] { new V2(178f, 0f) } : look == "boss" ? new[] { new V2(165f, 0f), new V2(110f, 62f) }
      : alt ? new[] { new V2(140f, -26f), new V2(186f, -20f), new V2(150f, 34f), new V2(200f, 26f), new V2(272f, 62f) } : new[] { new V2(104f, -44f), new V2(116f, 4f), new V2(104f, 48f), new V2(178f, 60f), new V2(182f, -58f) };
    foreach (var s in spots) { var e = (Enemy)typeof(Game).GetMethod("SpawnEnemyAt", inst).Invoke(g, new object[] { (look == "boss" || look == "latch") && foes.Count == 0 ? (look == "latch" ? EnemyType.Warden : EnemyType.Gatekeeper) : EnemyType.Grunt, home + s, 0f, 0, false }); e.SpawnT = 0f; e.Spawning = false; e.Speed = 0f; e.Pos = e.Disp = home + s; e.Hp = e.MaxHp = 1e6f; foes.Add(e); }
    var set = new Action<string, object>((k, v) => typeof(ArenaApp).GetField(k, f2).SetValue(app, v)); Input.mousePosition = new Vector3(-400f, 360f, 0f); float zoom = float.Parse(Environment.GetEnvironmentVariable("LEECHZOOM") ?? "3", inv), end = 2.5f; var steps = new List<string>();
    float from = float.Parse(Environment.GetEnvironmentVariable("LEECHFROM") ?? "0", inv), to = float.Parse(Environment.GetEnvironmentVariable("LEECHTO") ?? "9", inv);
    for (int i = -60; i < Math.Min(end, to) * 60f; i++) {
      float t = i / 60f; const float dt = 1f / 60f; bool press = t >= 0.1f && t < 0.12f;
      foreach (int id in new List<int>(g.Enemies.Keys)) if (!foes.Contains(g.Enemies[id])) g.Enemies.Remove(id);
      for (int k = 0; k < foes.Count; k++) { var e = foes[k]; e.FireT = 99f; e.Hp = 1e6f; e.Ang = MathX.Pi; if (t < 0f || (look == "boss" || look == "latch") && k == 0) e.Pos = home + spots[k]; } g.State = MatchState.Fighting; me.Pos = home; me.InvulnT = 0f;
      foreach (var c in others) c.Poll();  // (drawing is slow: a guest that stays silent is dropped)
      host.Poll(); g.FixedStep(dt, new PlayerInput { AimAt = alt && t > 0.75f ? spit : aim, Fire = press && !alt, WeaponAction = press && alt }); g.Update(dt); me.Disp = me.Pos = home;
      Time.time += dt; Time.unscaledTime += dt; Time.deltaTime = Time.unscaledDeltaTime = dt; Time.frameCount++;
      set("camZoom", zoom); set("camFocus", home + new V2(118f, -36f)); set("tdLean", V2.Zero); set("aimLine", false);
      if (t >= from - 0.001f && i >= 0 && i % every == 0) { GpuRecord(name + "-" + n++.ToString("000"), true, frame); steps.Add(Environment.GetEnvironmentVariable("LEECHLABEL") == "1" ? (t - 0.1f).ToString("0.00", inv) : ""); } else { Graphics.Card = (m, x, y, z) => { }; frame(); Graphics.Card = null; }
      GL.Tris.Clear(); GUI.Log.Clear();
    }
    File.WriteAllLines(name + ".steps", steps); Console.Error.WriteLine("{0} frames", n); Environment.Exit(0); return true;
  }
}
