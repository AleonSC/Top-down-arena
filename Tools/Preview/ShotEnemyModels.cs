using System;
using Arena;

partial class Shot {
  /// ENEMYROW=1 [ENEMYSTYLE=<0-3>]: the basic faction's enemies in a row in front of you (Views/Models/EnemyModels.cs: 0 the
  /// card, 1 Prism, 2 Gem, 3 Sentry); e.g. VIEW=3d ENEMYROW=1 ENEMYSTYLE=2 ZOOM=2.2 NINJA=0 shot.sh x hud 3 1 1
  /// ENEMYROW=warden: the Warden's faction instead (Views/Models/OfficerModels.cs); ENEMYTURN=<radians> turns them from you.
  static void EnemyModelScene(Player me) {
    if (Environment.GetEnvironmentVariable("ENEMYSTYLE") != null)
      typeof(ArenaApp).GetField("pvEnemyStyle", f2).SetValue(app, int.Parse(Environment.GetEnvironmentVariable("ENEMYSTYLE")));
    if (Environment.GetEnvironmentVariable("ENEMYROW") == null) return;
    var g = host.Game; g.Enemies.Clear(); g.Bullets.Clear();
    var sp = typeof(Game).GetMethod("SpawnEnemyAt", f2);
    float rowY = float.Parse(Environment.GetEnvironmentVariable("ENEMYROWY") ?? "440", System.Globalization.CultureInfo.InvariantCulture);  // ENEMYROWY=<y>: the row's place
    me.Pos = me.Disp = new V2(800f, rowY + float.Parse(Environment.GetEnvironmentVariable("ENEMYGAP") ?? "120", System.Globalization.CultureInfo.InvariantCulture));
    foreach (var o in g.Players.Values) if (o != me) o.Pos = o.Disp = new V2(-900f, -900f);
    bool warden = Environment.GetEnvironmentVariable("ENEMYROW") == "warden";
    var types = warden
      ? new[] { EnemyType.Guard, EnemyType.Guard, EnemyType.TaserGuard, EnemyType.SecurityGuard, EnemyType.RiotShield, EnemyType.GasGrenadier, EnemyType.Turnkey, EnemyType.Thug, EnemyType.Shiv, EnemyType.Shiv }
      : new[] { EnemyType.Grunt, EnemyType.Sniper, EnemyType.Spinner, EnemyType.Mortar, EnemyType.Shielder, EnemyType.Brute, EnemyType.Lunger };
    float turn = float.Parse(Environment.GetEnvironmentVariable("ENEMYTURN") ?? "0", System.Globalization.CultureInfo.InvariantCulture);
    float step = warden ? 58f : 80f;
    for (int i = 0; i < types.Length; i++) {
      var at = new V2(800f - step * (types.Length - 1) / 2f + step * i, rowY + (i % 2) * 30f);
      var e = (Enemy)sp.Invoke(g, new object[] { types[i], at, 0f, 0, false });
      e.SpawnT = 0f; e.Spawning = false; e.Disp = e.Pos = at; e.Facing = (float)Math.Atan2(me.Pos.Y - at.Y, me.Pos.X - at.X) + turn;
      if (warden && i == 1) e.Variant = EnemyVariant.Sergeant;
      if (warden && types[i] == EnemyType.Shiv) e.Id = i;  // (one Hooded, one Twin Shanks: by id)
    }
  }
}
