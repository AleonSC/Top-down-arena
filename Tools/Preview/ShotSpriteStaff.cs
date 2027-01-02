using System;
using System.Reflection;
using Arena;

// SPRITESTAFF=<seconds> [SPRITEPATH=<file>]: the Sprite Staff (Core/SpriteStaff.cs SteerFirefly, Game/ShotLooks.cs
// DrawFlutterSprite) through the real game: you at (520, 470) as the Healer Summoner, firing to the right for <seconds>
// with grunts (held still, unkillable) spread 250-420 px ahead, so the sprites weave out to them and hop on.
// SPRITEPATH: also write every sprite's position each frame (id x y) to that file, for a path plot.
static partial class Shot {
  static void SpriteStaffScene() {
    string ts = Environment.GetEnvironmentVariable("SPRITESTAFF");
    if (ts == null) return;
    float secs = float.Parse(ts, System.Globalization.CultureInfo.InvariantCulture);
    string pathFile = Environment.GetEnvironmentVariable("SPRITEPATH");
    var log = pathFile != null ? new System.IO.StreamWriter(pathFile) : null;
    var gm = host.Game; gm.Bot = false;
    var spawn = typeof(Game).GetMethod("SpawnEnemyAt", BindingFlags.NonPublic | BindingFlags.Instance);
    foreach (var e in gm.Enemies.Values) e.Hp = 0f;
    gm.Props.Clear(); gm.Layout = LayoutId.Open;
    for (int i = 0; i < 3; i++) Step(host);
    gm.Bullets.Clear(); gm.Effects.Clear(); gm.Zones.Clear(); gm.Minions.Clear(); gm.Orbs.Clear();
    me.Kit = Kit.Summoner; me.Role = Role.Healer; me.Def = Defs.Get(Role.Healer); me.Weapon = Defs.Weapon(Role.Healer, Kit.Summoner, 0);
    V2 home = new V2(520f, 470f);
    foreach (var q in gm.Players.Values) if (q != me) q.Pos = q.Disp = new V2(150f, 820f);
    var spots = new[] { new V2(300f, -150f), new V2(400f, 20f), new V2(260f, 140f), new V2(420f, -40f), new V2(330f, 230f) };
    var held = new System.Collections.Generic.List<Enemy>();
    foreach (var s in spots) {
      var en = (Enemy)spawn.Invoke(gm, new object[] { EnemyType.Grunt, home + s, 0f, 0, false });
      en.Hp = en.MaxHp = 1e6f; en.SpawnT = 0f; en.FireT = 99f; held.Add(en);
    }
    int frames = (int)Math.Round(secs * 60f);
    for (int f = 0; f <= frames; f++) {
      for (int k = 0; k < held.Count; k++) { held[k].Pos = held[k].Disp = home + spots[k]; held[k].FireT = 99f; held[k].SeededT = 0f; }
      me.Pos = me.Disp = home; me.InvulnT = 1f; me.Aim = 0f;
      host.Poll(); gm.FixedStep(1f / 60f, new PlayerInput { AimAt = home + new V2(200f, 0f), Fire = true }); gm.Update(1f / 60f);
      foreach (var q in gm.Players.Values) q.Disp = q.Pos;
      if (log != null)
        foreach (var b in gm.Bullets.Values)
          if (b.Kind == Defs.FireflyShot) log.WriteLine("{0} {1:0.0} {2:0.0}", b.Id, b.Pos.X, b.Pos.Y);
    }
    if (log != null) log.Close();
    Console.Error.WriteLine("spritestaff: {0} sprites flying", System.Linq.Enumerable.Count(gm.Bullets.Values, b => b.Kind == Defs.FireflyShot));
  }
}
