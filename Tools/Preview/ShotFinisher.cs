using System; using System.IO; using System.Reflection; using Arena; using UnityEngine;
// Two looks of the 3D view, through the real game (GPU=1 VIEW=3d, then gpu.py or finisher.sh):
//   FIGLIGHT=<k>  how strongly shots, blasts and beams light the figures (Game/Views/Models/FigureLight.cs; 0: not at all), any scene
//   FIGSHOW=blast|beam  a scene for it: a blast and a gunfight in a pack, or the Singularity's lasers by the players (ZOOM=3.2 CAMAT=800,450)
//   FINCLIP=wave|<EnemyType>,<frames a second>[,<0: no finisher camera>]  the wave's last kill, or that boss's fall, from just before the blow: <name>-000.gpu, ...
static partial class Shot {
  static void FigLight() {
    var k = Environment.GetEnvironmentVariable("FIGLIGHT");
    if (k != null) typeof(ArenaApp).GetField("flStrength", BindingFlags.NonPublic | BindingFlags.Static).SetValue(null, F(k));
    var show = Environment.GetEnvironmentVariable("FIGSHOW"); if (show == null) return;
    var g = host.Game; var me = g.Players[g.MyId]; g.Bot = false; var mid = Game.ArenaMid;
    g.Enemies.Clear(); g.Bullets.Clear(); g.Effects.Clear(); g.Zones.Clear(); g.Props.Clear(); g.Minions.Clear(); g.LayoutAge = 5f; g.Layout = LayoutId.Open;
    Func<EnemyType, V2, Enemy> put = (ty, at) => { var e = (Enemy)typeof(Game).GetMethod("SpawnEnemyAt", f2).Invoke(g, new object[] { ty, at, 0f, 0, false }); e.SpawnT = 0f; e.Spawning = false; e.Pos = e.Disp = at; e.Facing = (me.Pos - at).Angle; e.MaxHp = e.Hp = 1e6f; return e; };
    me.Pos = me.Disp = mid + new V2(-55f, 30f); me.Aim = -0.4f; me.Hp = me.MaxHp; me.Flash = 0f; me.InvulnT = 0f;
    int n = 0; foreach (var p in g.Players.Values) if (p != me) { p.Pos = p.Disp = mid + new V2(-60f + 90f * n++, 110f); p.Aim = -1f; p.InvulnT = 0f; }
    if (show == "beam") { var s = put(EnemyType.Singularity, mid + new V2(0f, -60f)); s.Phase = Game.SingLasers; s.Facing = 1.66f; set("laserAngle", 1.66f); put(EnemyType.SecurityGuard, mid + new V2(75f, 60f)); typeof(ArenaApp).GetMethod("ClearJuice", f2).Invoke(app, null); return; }
    foreach (var at in new[] { new V2(30f, -70f), new V2(35f, 12f) }) put(EnemyType.Grunt, mid + at);
    put(EnemyType.Brute, mid + new V2(150f, -30f)); put(EnemyType.SecurityGuard, mid + new V2(100f, 30f)); put(EnemyType.Thug, mid + new V2(95f, -80f)); typeof(ArenaApp).GetMethod("ClearJuice", f2).Invoke(app, null);
    g.Effects.Add(new Effect { Kind = FxKind.Boom, Pos = mid + new V2(70f, -28f), Color = new Rgba(1f, 0.55f, 0.2f), Radius = 60f, Dur = 0.4f, T = 0.07f });
    typeof(ArenaApp).GetMethod("NoteMuzzleLight", f2).Invoke(app, new object[] { me.Pos + V2.FromAngle(me.Aim) * 34f, new Rgba(1f, 0.8f, 0.4f), 95f, 0.4f, 9f });
  }

  static bool FinClip(string name, Action frame) {
    var env = Environment.GetEnvironmentVariable("FINCLIP"); if (env == null) return false;
    var q = env.Split(','); int every = 60 / int.Parse(q[1]); bool off = q.Length > 2 && q[2] == "0", boss = q[0] != "wave"; const float tick = 1f / 60f;
    var g = host.Game; g.Bot = false; var me = g.Players[g.MyId];
    g.Enemies.Clear(); g.Bullets.Clear(); g.Effects.Clear(); g.Zones.Clear(); g.Props.Clear(); g.Minions.Clear(); g.State = MatchState.Fighting;
    var at = Game.ArenaMid + (boss ? V2.Zero : new V2(190f, -90f)); me.Pos = me.Disp = Game.ArenaMid + (boss ? new V2(-150f, 190f) : new V2(-60f, 60f)); me.Aim = (at - me.Pos).Angle;
    int k = 0; foreach (var p in g.Players.Values) if (p != me) p.Pos = p.Disp = me.Pos + new V2(-90f + 150f * k++, 70f);
    var type = boss ? (EnemyType)Enum.Parse(typeof(EnemyType), q[0]) : EnemyType.Brute;
    var foe = (Enemy)typeof(Game).GetMethod("SpawnEnemyAt", f2).Invoke(g, new object[] { type, at, 0f, 0, false }); foe.SpawnT = 0f; foe.Spawning = false; foe.Pos = foe.Disp = at; foe.Facing = 2f; foe.Hp = foe.MaxHp * 0.3f;
    set("finT", -1f); set("introWave", g.Wave);
    int total = boss ? 330 : 110, blow = 20, n = 0; Func<string, object> get = f => typeof(ArenaApp).GetField(f, f2).GetValue(app);
    var tickShows = typeof(ArenaApp).GetMethod("TickBossShows", f2); var slow = typeof(ArenaApp).GetMethod("TickBossSlow", f2); var fin = typeof(ArenaApp).GetMethod("TickFinisher", f2); var speed = typeof(ArenaApp).GetProperty("EndSpeed", f2); float most = 0f;
    float owed = 0f;
    for (int i = 0; i < total; i++) {
      GL.Tris.Clear();
      if (i == blow) { foe.Hp = 0f; g.Enemies.Remove(foe.Id); g.Effects.Add(new Effect { Kind = FxKind.Boom, Pos = at, Color = foe.Def.Color, Radius = foe.Radius * 1.5f, Dur = 0.35f }); if (!boss) g.State = MatchState.Intermission; }
      owed += (float)speed.GetValue(app, null);
      while (owed >= 1f) { owed -= 1f; foreach (var p in g.Players.Values) p.InvulnT = 1f; if (i >= blow) g.StateTimer = 9f; Step(host); }
      tickShows.Invoke(app, null); slow.Invoke(app, new object[] { tick }); fin.Invoke(app, new object[] { tick }); if (off) set("finT", -1f);
      Time.time += tick; Time.unscaledTime += tick; Time.frameCount++; Time.deltaTime = Time.unscaledDeltaTime = tick; most = Math.Max(most, (float)get("finT"));
      if (i % every == 0) GpuRecord(name + "-" + (n++).ToString("000"), true, frame); else frame();
    }
    Console.Error.WriteLine("finisher: {0} frames, the camera had it for {1:0.00} s", n, most); File.WriteAllText(name + ".steps", new string('\n', n));
    return true;
  }
}
