using System; using System.Linq; using Arena;

// A boss coming in, or falling (Game/BossShow.cs): its real show in a cleared arena.
// BOSSSHOW=<Warden|HiveQueen|Reapers|DualReaper|Singularity|Colossus|Duelist|Lich|StormHerald|Devourer|Eclipse>,in|out|kill[,<s into it>[,<its hp, 0 to 1, before the blow>]]; clip.sh carries on from there.
// kill: the blow lands in the real game (the wave ends, the cards come after it); out: it only goes. The camera is on it with ZOOM set.
// e.g. BOSSSHOW=Colossus,in,0 VIEW=3d ZOOM=2.2 FRAMES=70 CLIPSTEP=3 Tools/Preview/clip.sh col hud -50 9 1
static partial class Shot {
  static bool showScene;

  static void BossShowScene(Player me) {
    string want = Environment.GetEnvironmentVariable("BOSSSHOW"); if (want == null) return;
    var ci = System.Globalization.CultureInfo.InvariantCulture; var q = want.Split(','); var g = host.Game;
    float s = q.Length > 2 ? float.Parse(q[2], ci) : 0f, hp = q.Length > 3 ? float.Parse(q[3], ci) : 0.3f;
    g.Enemies.Clear(); g.Bullets.Clear(); g.Minions.Clear(); g.Zones.Clear(); g.Props.Clear(); g.Effects.Clear(); g.Bot = false;
    typeof(ArenaApp).GetField("introWave", f2).SetValue(app, -99);
    showScene = true;
    bool pair = q[0] == "Reapers", comes = q[1] == "in";
    var types = pair ? new[] { EnemyType.ReaperOfDusk, EnemyType.ReaperOfDawn } : new[] { (EnemyType)Enum.Parse(typeof(EnemyType), q[0]) };
    var at = Game.ArenaMid;
    var spawn = typeof(Game).GetMethod("SpawnEnemyAt", f2);
    var them = types.Select((ty, i) => {
      var to = at + new V2(pair ? (i == 0 ? -95f : 95f) : 0f, 0f);
      var e = (Enemy)spawn.Invoke(g, new object[] { ty, to, comes ? Game.EntranceTime(ty) : 0f, 0, false });
      e.Disp = e.Pos = to; e.Facing = 1.57f; e.TargetId = me.Id;
      if (!comes) { e.Spawning = false; e.SpawnT = 0f; e.Hp = e.MaxHp * hp; }
      return e;
    }).ToArray();
    movesOf = them[0]; Environment.SetEnvironmentVariable("CAMAT", "warden");  // (the camera on it: Shot.cs)
    foreach (var p in g.Players.Values) p.Pos = p.Disp = at + new V2(0f, 260f);
    BossShowStep();
    if (!comes) {
      for (int k = 0; k < 20; k++) BossShowStep();
      g.Bullets.Clear(); g.Effects.Clear(); g.Zones.Clear();
      foreach (var e in them) {
        var stage = e.Boss == null ? null : e.Boss.GetType().GetField("Stage");  // (in its last phase, as it mostly dies)
        if (stage != null && stage.FieldType.IsEnum) stage.SetValue(e.Boss, Enum.GetValues(stage.FieldType).Cast<object>().Last());
        if (e.Type == EnemyType.Colossus) e.Radius = Game.ColRadius(e);
        e.Hp = 0f;
        if (q[1] != "kill") g.Enemies.Remove(e.Id);
      }
      BossShowStep();
    }
    for (int k = 0; k < Math.Round(s * 60f); k++) BossShowStep();
  }

  static void BossShowStep() {
    var g = host.Game;
    foreach (var p in g.Players.Values) p.InvulnT = 1f;
    Step(host); BossShowTick();
    UnityEngine.Time.time += 1f / 60f; UnityEngine.Time.unscaledTime += 1f / 60f; UnityEngine.Time.frameCount++;
  }

  /// What the app does each frame before it draws (no Update here).
  static void BossShowTick() {
    if (showScene) typeof(ArenaApp).GetMethod("TickBossShows", f2).Invoke(app, null);
    if (showScene) typeof(ArenaApp).GetMethod("TickEnding", f2).Invoke(app, new object[] { 1f / 60f });  // (the last boss's victory waits for its fall)
  }
}
