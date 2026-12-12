using System;
using System.Reflection;
using Arena;

// KILLPOP=<s since the kills> [KILLPOPOFF=1]: three kills at once (a Grunt, a Sniper, a Spinner) through Juice.cs's Shatter, aged
// that long: the kill pop's white silhouette (try 0.01, 0.04, 0.07), the flash ring, shards and sparks. KILLPOPOFF=1 leaves the
// silhouette out (the before). Use with mode hud, ZOOM=2.5.
static partial class Shot {
  static void KillPopScene() {
    string ts = Environment.GetEnvironmentVariable("KILLPOP");
    if (ts == null) return;
    float T = float.Parse(ts, System.Globalization.CultureInfo.InvariantCulture);
    bool off = Environment.GetEnvironmentVariable("KILLPOPOFF") == "1";
    var gm = host.Game;
    gm.Enemies.Clear(); gm.Bullets.Clear(); gm.Effects.Clear(); gm.Zones.Clear(); gm.Minions.Clear();
    V2 home = new V2(640f, 470f);
    foreach (var q in gm.Players.Values) if (q != me) q.Pos = q.Disp = new V2(150f, 820f);
    me.Pos = me.Disp = home; me.Aim = 0f;
    var af = BindingFlags.NonPublic | BindingFlags.Instance;
    var jg = typeof(ArenaApp).GetField("juiceGame", af); var appGame = typeof(ArenaApp).GetField("game", af);
    if (jg != null && appGame != null) jg.SetValue(app, appGame.GetValue(app));
    var seenT = typeof(ArenaApp).GetNestedType("EnemySeen", BindingFlags.NonPublic);
    var shatter = typeof(ArenaApp).GetMethod("Shatter", af);
    var partsF = typeof(ArenaApp).GetField("parts", af); var partNF = typeof(ArenaApp).GetField("partN", af);
    int from = (int)partNF.GetValue(app);
    var kills = new[] { EnemyType.Grunt, EnemyType.Sniper, EnemyType.Spinner };
    for (int i = 0; i < kills.Length; i++) {
      var d = Defs.Get(kills[i]);
      var s = Activator.CreateInstance(seenT, true);
      seenT.GetField("Pos").SetValue(s, home + new V2(90f + 60f * i, -60f + 60f * i));
      seenT.GetField("R").SetValue(s, d.Radius); seenT.GetField("Max").SetValue(s, d.Hp);
      seenT.GetField("Rot").SetValue(s, 0.4f * i); seenT.GetField("Sides").SetValue(s, d.Sides); seenT.GetField("Col").SetValue(s, d.Color);
      shatter.Invoke(app, new object[] { s, false });
    }
    var arr = (Array)partsF.GetValue(app); int to = (int)partNF.GetValue(app);
    for (int i = from; i < to; i++) {
      object o = arr.GetValue(i); var pt = o.GetType();
      float life = (float)pt.GetField("Life").GetValue(o) - T;
      if (off && (byte)pt.GetField("Kind").GetValue(o) == 26) life = 1e-5f;
      pt.GetField("Life").SetValue(o, Math.Max(1e-5f, life));
      pt.GetField("Pos").SetValue(o, (V2)pt.GetField("Pos").GetValue(o) + (V2)pt.GetField("Vel").GetValue(o) * T);
      pt.GetField("Rot").SetValue(o, (float)pt.GetField("Rot").GetValue(o) + (float)pt.GetField("Spin").GetValue(o) * T);
      arr.SetValue(o, i);
    }
  }
}
