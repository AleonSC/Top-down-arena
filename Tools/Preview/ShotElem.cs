using System;
using Arena;

partial class Shot {
  /// ELEMMOCK=<0-3> [ELEMT=<s>] [ELEMFOE=<EnemyType>] [ELEMONLY=<status 0-6>]: the seven elemental statuses in a row, one enemy each (burning, chilled,
  /// frozen, wet, charged, brittle, dazzled): 0 as the game has them, 1-3 the mockups in ShotElemMock.cs. e.g.
  /// ELEMMOCK=1 VIEW=3d NINJA=0 NOOFFER=1 MODELCLEAN=1 NOHUD=1 ZOOM=2.2 CAMAT=800,425 shot.sh x hud 3 1 1
  static void ElemMockScene(Player me) {
    var v = Environment.GetEnvironmentVariable("ELEMMOCK");
    if (v == null) return;
    var inv = System.Globalization.CultureInfo.InvariantCulture;
    var g = host.Game; g.Bot = false; g.Enemies.Clear(); g.Bullets.Clear(); g.Zones.Clear(); g.Effects.Clear();
    foreach (var o in g.Players.Values) o.Pos = o.Disp = new V2(-900f, -900f);
    var sp = typeof(Game).GetMethod("SpawnEnemyAt", f2);
    var foe = (EnemyType)Enum.Parse(typeof(EnemyType), Environment.GetEnvironmentVariable("ELEMFOE") ?? "Thug");
    int only = int.Parse(Environment.GetEnvironmentVariable("ELEMONLY") ?? "-1");
    ArenaApp.ElemMockOf.Clear();
    for (int i = 0; i < 7; i++) {
      if (only >= 0 && i != only) continue;
      var at = new V2(only >= 0 ? 800f : 800f + 74f * (i - 3), 440f);
      var e = (Enemy)sp.Invoke(g, new object[] { foe, at, 0f, 0, false });
      e.SpawnT = 0f; e.Spawning = false; e.Disp = e.Pos = at; e.Facing = 1.35f;
      ArenaApp.ElemMockOf[e.Id] = i;
      if (i == 0) e.Burning = true;
      if (i == 1) e.Chilled = true;
      if (i == 2) e.Frozen = true;
      if (i == 3) { e.Wet = true; e.WetT = e.WetPeak = 8f; e.WetLeft = 5f; }
      if (i == 4) e.Charged = true;
      if (i == 5) e.Brittle = true;
      if (i == 6) e.Dazzled = true;
    }
    g.AnimT = 20f + float.Parse(Environment.GetEnvironmentVariable("ELEMT") ?? "0.4", inv);
    ArenaApp.elemStyle = int.Parse(v);
    if (ArenaApp.elemStyle > 0) { ArenaApp.elemDraw = ArenaApp.ElemMockUnder; ArenaApp.elemOver = ArenaApp.ElemMockOver; }
  }
}
