using System; using System.Collections.Generic; using System.IO; using System.Linq; using System.Reflection; using Arena; using UnityEngine;
// The Honeybee Staff through the real game (Core/HoneybeeStaff.cs; looks Game/Views/Models/HoneyBeeMoves.cs), a frame at a time for beeclip.sh:
//   BEEPLAY=<fire|gold>[,<every>] (GPU=1 VIEW=3d). fire: clicks by enemies on a bare floor. gold: the spray lays honey, then clicks on it, and a last one on somebody weak who stands in it (the harvest).
static partial class Shot {
  static bool BeePlayClip(string name, Action frame) {
    var env = Environment.GetEnvironmentVariable("BEEPLAY"); if (env == null) return false;
    var q = env.Split(','); bool gold = q[0] == "gold"; int every = q.Length > 1 ? int.Parse(q[1]) : 1, n = 0; var inv = System.Globalization.CultureInfo.InvariantCulture;
    const BindingFlags inst = BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance; var g = host.Game; g.Bot = false; foreach (var o in others) o.Game.Bot = false; NetPeer.PeerTimeout = 1e9;
    g.Enemies.Clear(); g.Bullets.Clear(); g.Zones.Clear(); g.Orbs.Clear(); g.Coins.Clear(); g.Loots.Clear(); g.Patches.Clear(); g.Props.Clear(); g.Minions.Clear(); g.Effects.Clear(); g.RoomsUp = false; g.Layout = LayoutId.Open; g.LayoutAge = 5f;
    V2 home = new V2(560f, 520f), pool = home + new V2(150f, -2f);
    foreach (var p in g.Players.Values) { p.Stats = new Stats(); p.AegisT = 0f; foreach (var sl in p.Slots) sl.Id = AbilityId.None; if (p != me) p.Pos = p.Disp = new V2(150f, 820f); }
    me.Kit = Kit.Summoner; me.Role = Role.Dps; me.Def = Defs.Get(Role.Dps); me.Weapon = Defs.WeaponOf(WeaponId.HoneybeeStaff); me.MaxHp = me.Hp = me.Def.Hp; me.Pos = me.Disp = home; me.Aim = 0f; me.HoneyFill = Game.HoneyMax;
    var foes = new List<Enemy>(); var spots = new[] { new V2(238f, -52f), new V2(246f, 42f), new V2(292f, -6f), new V2(270f, -76f), new V2(292f, 62f) };
    foreach (var s in spots) { var e = (Enemy)typeof(Game).GetMethod("SpawnEnemyAt", inst).Invoke(g, new object[] { EnemyType.Grunt, home + s, 0f, 0, false }); e.SpawnT = 0f; e.Spawning = false; e.Speed = 0f; e.Pos = e.Disp = home + s; e.Hp = e.MaxHp = 1e6f; foes.Add(e); }
    var clicks = gold ? new[] { new V2(140f, -22f), new V2(142f, 20f), new V2(160f, 0f), new V2(140f, -22f), new V2(142f, 20f), new V2(160f, 0f) } : new[] { new V2(170f, -46f), new V2(176f, 44f), new V2(214f, 0f), new V2(170f, -46f), new V2(176f, 44f), new V2(214f, 0f) };
    float from = gold ? 1f : 0.15f, end = gold ? 4.3f : 3.1f; const float gap = 0.4f;
    var set = new Action<string, object>((k, v) => typeof(ArenaApp).GetField(k, f2).SetValue(app, v)); Input.mousePosition = new Vector3(-400f, 360f, 0f); float zoom = float.Parse(Environment.GetEnvironmentVariable("BEEZOOM") ?? "2.5", inv); var steps = new List<string>();
    string only = Environment.GetEnvironmentVariable("BEEAT"); var want = only == null ? null : only.Split(',').Select(x => float.Parse(x, inv)).ToList(); int asked = 0;
    for (int i = -60; i < end * 60f; i++) {
      float t = i / 60f; const float dt = 1f / 60f; int c = (int)((t - from) / gap); bool fire = t >= from && c < clicks.Length && t - from - c * gap < 0.05f, spray = gold && t >= 0.05f && t < 0.85f;
      V2 aim = c >= 0 && t >= from ? home + clicks[Math.Min(c, clicks.Length - 1)] : gold ? pool + new V2(0f, 34f * Mathf.Sin(t * 9f)) : home + clicks[0];
      if (gold && i == 200) { var w = foes[2]; w.Hp = 12f; w.Pos = pool + new V2(20f, 0f); typeof(Game).GetMethod("HatchBees", inst).Invoke(g, new object[] { me, 15f, 0 }); }
      foreach (int id in new List<int>(g.Enemies.Keys)) if (!foes.Contains(g.Enemies[id])) g.Enemies.Remove(id);
      for (int k = 0; k < foes.Count; k++) { var e = foes[k]; e.FireT = 99f; if (i < 200 || k != 2) { e.Hp = 1e6f; if (t < 0f) e.Pos = home + spots[k]; else if (e.StunT <= 0f && e.AirT <= 0f) { V2 d = home + spots[k] - e.Pos; e.Pos += d.LimitLength(2.4f); } } e.Ang = MathX.Pi; } g.State = MatchState.Fighting; me.Hp = me.MaxHp; me.Pos = home;
      if (spray != me.HoneyHeld) typeof(Game).GetMethod("HostHoney", inst).Invoke(g, new object[] { me, spray });
      foreach (var o in others) o.Poll();  // (drawing is slow: a guest that stays silent is dropped)
      host.Poll(); g.FixedStep(dt, new PlayerInput { AimAt = aim, Fire = fire }); g.Update(dt); me.Disp = me.Pos;
      Time.time += dt; Time.unscaledTime += dt; Time.deltaTime = Time.unscaledDeltaTime = dt; Time.frameCount++;
      set("camZoom", zoom); set("camFocus", home + new V2(150f, -24f)); set("tdLean", V2.Zero); set("aimLine", false);
      bool take = want == null ? i >= 0 && i % every == 0 : asked < want.Count && t >= want[asked] - 0.001f;
      if (take) { asked++; GpuRecord(name + "-" + n++.ToString("000"), true, frame); steps.Add(Environment.GetEnvironmentVariable("BEELABEL") == "1" ? t.ToString("0.00", inv) : ""); } else { Graphics.Card = (m, x, y, z) => { }; frame(); Graphics.Card = null; }
      GL.Tris.Clear(); GUI.Log.Clear();
    }
    File.WriteAllLines(name + ".steps", steps); Console.Error.WriteLine("{0} frames", n); Environment.Exit(0); return true;
  }
}
