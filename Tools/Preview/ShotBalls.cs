using System;
using System.Collections.Generic;
using System.Reflection;
using Arena;
using UnityEngine;

// BALLS=<s> [BALLKIND=Fireball|Waterball|Earthball] [BALLHOLD=<s>]: the Fireball and its variants (Core/BallCharge.cs,
// Game/BallChargeLook.cs), played through the real game: a ring of grunts round you (a heavy among them); you tap out a spray
// of small balls, hold one to full and let it go, then hold Alt and lob one. BALLHOLD=<s>: the last that many
// seconds you hold Fire, so the shot catches a ball growing in your hand.
// BALLCLIP=<primary|lob>:<Fireball|Waterball|Earthball> (GPU=1 VIEW=3d; ballclip.sh): the same as a clip through the game's shaders: four
// taps and a full charge, or Alt held and let go at three grunts. BALLAT=<s>,<s>: only those moments. BALLZOOM.
static partial class Shot {
  static void BallsScene() {
    string ts = Environment.GetEnvironmentVariable("BALLS");
    if (ts == null) return;
    var inv = System.Globalization.CultureInfo.InvariantCulture;
    float T = float.Parse(ts, inv), hold = float.Parse(Environment.GetEnvironmentVariable("BALLHOLD") ?? "0", inv);
    var gm = host.Game; gm.Bot = false;
    var flags = BindingFlags.NonPublic | BindingFlags.Instance;
    gm.Props.Clear(); gm.Layout = LayoutId.Open;
    gm.Enemies.Clear(); gm.Bullets.Clear(); gm.Effects.Clear(); gm.Zones.Clear(); gm.Minions.Clear(); gm.Orbs.Clear();
    V2 mid = new V2(560f, 520f);
    var kind = (WeaponId)Enum.Parse(typeof(WeaponId), Environment.GetEnvironmentVariable("BALLKIND") ?? "Fireball");
    me.Kit = Kit.Elementalist; me.Role = Role.Dps; me.Def = Defs.Get(Role.Dps); me.Weapon = Defs.WeaponOf(kind);
    me.Pos = me.Disp = mid; me.Aim = 0f;
    foreach (var q in gm.Players.Values) { q.DevGod = true; if (q != me) q.Pos = q.Disp = mid + new V2(-260f, 200f); }
    var spawn = typeof(Game).GetMethod("SpawnEnemyAt", flags);
    var rnd = new System.Random(7);
    for (int i = 0; i < 12; i++) {
      float a = i * MathX.Tau / 12f + 0.2f, d = i % 3 == 0 ? 95f : 230f + (float)rnd.NextDouble() * 90f;
      V2 at = mid + V2.FromAngle(a) * d;
      var e = (Enemy)spawn.Invoke(gm, new object[] { i == 5 ? EnemyType.Thug : EnemyType.Grunt, at, 0f, 0, false });
      e.SpawnT = 0f; e.Pos = e.Disp = at; e.Hp = e.MaxHp = 1e5f;
    }
    var sq = (List<EnemyType>)typeof(Game).GetField("spawnQueue", flags).GetValue(gm);
    sq.Clear(); for (int i = 0; i < 50; i++) sq.Add(EnemyType.Grunt);
    gm.State = MatchState.Fighting;
    var keep = new HashSet<int>(gm.Enemies.Keys);
    int frames = (int)Math.Round(T * 60f);
    for (int f = 0; f < frames; f++) {
      float t = f / 60f;
      foreach (var id in new List<int>(gm.Enemies.Keys)) if (!keep.Contains(id)) gm.Enemies.Remove(id);
      foreach (var e in gm.Enemies.Values) { e.Hp = 1e5f; }
      gm.State = MatchState.Fighting; me.Pos = mid;
      float aimA = t < 1.2f ? -0.5f + t * 0.8f : t < 3f ? 0.35f : 2.6f;
      bool fire = t < 1.1f ? (int)(t / 0.1f) % 2 == 0 : t >= 1.3f && t < 2.75f ||  hold > 0f && t >= T - hold;
      bool alt = t >= 3.4f && t < 4.1f;
      host.Poll(); gm.FixedStep(1f / 60f, new PlayerInput { AimAt = mid + V2.FromAngle(aimA) * 300f, Fire = fire, WeaponAction = alt }); gm.Update(1f / 60f);
    }
    foreach (var q in gm.Players.Values) q.Disp = q.Pos;
    foreach (var e in gm.Enemies.Values) e.Disp = e.Pos;
    int balls = 0; foreach (var b in gm.Bullets.Values) if (Game.IsBallShot(b.Kind)) balls++;
    Console.Error.WriteLine("balls: {0} in flight, zones {1}, draw {2:0.00}", balls, gm.Zones.Count, me.DrawT);
  }

  static bool BallClipLive(string name, Action frame) {
    var env = Environment.GetEnvironmentVariable("BALLCLIP"); if (env == null) return false;
    var q = env.Split(':'); bool lob = q[0] == "lob"; var kind = (WeaponId)Enum.Parse(typeof(WeaponId), q[1]);
    var inv = System.Globalization.CultureInfo.InvariantCulture; string only = Environment.GetEnvironmentVariable("BALLAT"); float[] at = only == null ? null : Array.ConvertAll(only.Split(','), x => float.Parse(x, inv));
    const BindingFlags inst = BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance; var g = host.Game; g.Bot = false;
    g.Enemies.Clear(); g.Bullets.Clear(); g.Zones.Clear(); g.Orbs.Clear(); g.Coins.Clear(); g.Loots.Clear(); g.Patches.Clear(); g.Props.Clear(); g.Minions.Clear(); g.Effects.Clear(); g.RoomsUp = false; g.Layout = LayoutId.Open; g.LayoutAge = 5f;
    V2 home = new V2(640f, 460f); foreach (var p in g.Players.Values) { p.DevGod = true; if (p != me) p.Pos = p.Disp = new V2(150f, 820f); }
    me.Kit = Kit.Elementalist; me.Role = Role.Dps; me.Def = Defs.Get(Role.Dps); me.Weapon = Defs.WeaponOf(kind); me.Pos = me.Disp = home;
    var foes = new List<Enemy>(); var spots = new List<V2>();
    foreach (var s in new[] { new V2(255f, -38f), new V2(300f, 14f), new V2(248f, 56f) }) { var e = (Enemy)typeof(Game).GetMethod("SpawnEnemyAt", inst).Invoke(g, new object[] { EnemyType.Grunt, home + s, 0f, 0, false }); e.SpawnT = 0f; e.Spawning = false; e.Speed = 0f; e.Pos = e.Disp = home + s; e.Hp = e.MaxHp = 1e6f; foes.Add(e); }
    var set = new Action<string, object>((k, v) => typeof(ArenaApp).GetField(k, f2).SetValue(app, v)); Input.mousePosition = new UnityEngine.Vector3(-400f, 360f, 0f);
    float zoom = float.Parse(Environment.GetEnvironmentVariable("BALLZOOM") ?? "2.1", inv); int n = 0, pre = 90, end = lob ? 200 : 235;
    Graphics.Card = (m, x, y, z) => { };
    for (int i = -pre; i < end; i++) {
      float t = i / 60f; bool fire = !lob && (t >= 0.1f && t < 0.95f ? MathX.Fmod(t - 0.1f, 0.25f) < 0.05f : t >= 1.25f && t < 2.5f), alt = lob && t >= 0.3f && t < 1.5f;
      float k = MathX.Clamp01((t - 0.45f) / 0.75f); V2 aim = lob ? home + V2.Lerp(new V2(150f, 78f), new V2(270f, 12f), 1f - (1f - k) * (1f - k)) : home + V2.FromAngle(t < 1f ? 0.18f * Mathf.Sin(t * 11f) : 0.04f) * 300f;
      foreach (int id in new List<int>(g.Enemies.Keys)) if (!foes.Contains(g.Enemies[id])) g.Enemies.Remove(id);
      foreach (var e in foes) { e.FireT = 99f; e.Hp = 1e6f; } g.State = MatchState.Fighting; me.Pos = home; me.InvulnT = 0f;
      host.Poll(); g.FixedStep(1f / 60f, new PlayerInput { AimAt = aim, Fire = fire, WeaponAction = alt }); g.Update(1f / 60f); me.Disp = me.Pos = home;
      Time.time += 1f / 60f; Time.unscaledTime += 1f / 60f; Time.deltaTime = Time.unscaledDeltaTime = 1f / 60f; Time.frameCount++;
      set("camZoom", zoom); set("camFocus", home + new V2(185f, 0f)); set("tdLean", V2.Zero); set("aimLine", false); set("trauma", 0f);
      bool keep = i >= 0 && (at != null ? Array.Exists(at, x => Math.Abs(x - t) < 1f / 120f) : i % 2 == 0);
      if (i == 0) Graphics.Card = null;
      if (keep) GpuRecord(name + "-" + n++.ToString("000"), true, frame); else if (i % 2 == 0) frame();
      GL.Tris.Clear(); GUI.Log.Clear();
    }
    Console.Error.WriteLine("{0} frames", n); Environment.Exit(0); return true;
  }
}
