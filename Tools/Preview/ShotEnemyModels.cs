using System;
using Arena;

partial class Shot {
  /// ENEMYROW=1 [ENEMYSTYLE=<0-3>]: the basic faction's enemies in a row in front of you (Views/Models/EnemyModels.cs: 0 the
  /// card, 1 Prism, 2 Gem, 3 Sentry); e.g. VIEW=3d ENEMYROW=1 ENEMYSTYLE=2 ZOOM=2.2 NINJA=0 shot.sh x hud 3 1 1
  static void EnemyModelScene(Player me) {
    if (Environment.GetEnvironmentVariable("ENEMYSTYLE") != null)
      typeof(ArenaApp).GetField("pvEnemyStyle", f2).SetValue(app, int.Parse(Environment.GetEnvironmentVariable("ENEMYSTYLE")));
    if (Environment.GetEnvironmentVariable("ENEMYROW") == null) return;
    var g = host.Game; g.Enemies.Clear(); g.Bullets.Clear();
    var sp = typeof(Game).GetMethod("SpawnEnemyAt", f2);
    me.Pos = me.Disp = new V2(800f, 560f);
    foreach (var o in g.Players.Values) if (o != me) o.Pos = o.Disp = new V2(-900f, -900f);
    var types = new[] { EnemyType.Grunt, EnemyType.Sniper, EnemyType.Spinner, EnemyType.Mortar, EnemyType.Shielder, EnemyType.Brute, EnemyType.Lunger };
    for (int i = 0; i < types.Length; i++) {
      var at = new V2(800f - 240f + 80f * i, 440f + (i % 2) * 30f);
      var e = (Enemy)sp.Invoke(g, new object[] { types[i], at, 0f, 0, false });
      e.SpawnT = 0f; e.Spawning = false; e.Disp = e.Pos = at; e.Facing = (float)Math.Atan2(me.Pos.Y - at.Y, me.Pos.X - at.X);
    }
  }
}
