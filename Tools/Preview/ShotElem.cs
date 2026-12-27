using System;
using Arena;

partial class Shot {
  /// ELEMROW=1 [ELEMFOE=<EnemyType>] [ELEMT=<s>] [ELEMGAP=<px>]: the elemental statuses (Views/Models/EffectsStatus.cs) in a row, one enemy each:
  /// burning, chilled, frozen, wet, charged, brittle, dazzled. ELEMROW=mix: several at once (wet and charged; burning and brittle; chilled and brittle;
  /// frozen and wet; burning and dazzled), one thrown in the air, one just shattered. ELEMROW=bleed: bleeding, by one hit to the most, with
  /// wet, with burning, thrown in the air. ELEMROW=venom: venomed, with wet, with burning, then marked
  /// (Mark for Death: just now, with 2 s left, just hit), both thrown in the air. ELEMROW=crowd: 40 with any of them (the crowd's simpler look). e.g.
  /// ELEMROW=1 VIEW=3d NINJA=0 NOOFFER=1 MODELCLEAN=1 NOHUD=1 ZOOM=2.2 CAMAT=800,425 shot.sh x hud 3 1 1
  static void ElemRowScene(Player me) {
    var v = Environment.GetEnvironmentVariable("ELEMROW");
    if (v == null) return;
    var inv = System.Globalization.CultureInfo.InvariantCulture;
    var g = host.Game; g.Bot = false; g.Enemies.Clear(); g.Bullets.Clear(); g.Zones.Clear(); g.Effects.Clear();
    foreach (var o in g.Players.Values) o.Pos = o.Disp = new V2(-900f, -900f);
    var sp = typeof(Game).GetMethod("SpawnEnemyAt", f2);
    var foe = (EnemyType)Enum.Parse(typeof(EnemyType), Environment.GetEnvironmentVariable("ELEMFOE") ?? "Thug");
    float gap = float.Parse(Environment.GetEnvironmentVariable("ELEMGAP") ?? "74", inv);
    bool mix = v == "mix", bleed = v == "bleed", venom = v == "venom", crowd = v == "crowd";
    int[] sets = venom ? new[] { 256, 264, 257, 512, 512, 512, 768 } : bleed ? new[] { 128, 128, 128, 128, 136, 129, 128 } : mix ? new[] { 8 | 16, 1 | 32, 2 | 32, 4 | 8, 1 | 64, 1 | 16, 0 } : new[] { 1, 2, 4, 8, 16, 32, 64 };  // bits, in the row's order
    for (int i = 0; i < (crowd ? 40 : 7); i++) {
      int has = sets[i % 7];
      var at = crowd ? new V2(800f + gap * (i % 8 - 3.5f), 425f + 62f * (i / 8 - 2)) : new V2(800f + gap * (i - 3), 440f);
      if (has == 0) { g.Effects.Add(new Effect { Kind = FxKind.FrostBurst, Pos = at, Color = Game.BrittleColor, Radius = 1f, Dur = 0.9f, T = 0.16f }); continue; }
      var e = (Enemy)sp.Invoke(g, new object[] { foe, at, 0f, 0, false });
      e.SpawnT = 0f; e.Spawning = false; e.Disp = e.Pos = at; e.Facing = 1.35f;
      e.Burning = (has & 1) != 0; e.Chilled = (has & 2) != 0; e.Frozen = (has & 4) != 0; e.Charged = (has & 16) != 0; e.Brittle = (has & 32) != 0; e.Dazzled = (has & 64) != 0;
      if ((has & 128) != 0) { e.Bleeding = true; e.BleedHits = e.BleedStacks = i > 3 ? 4 : new[] { 1, 2, 4, 5 }[i]; if (i == 6) { e.AirMax = 0.7f; e.AirT = 0.35f; } }
      e.Venomed = (has & 256) != 0; e.Marked = (has & 512) != 0;
      if (e.Venomed) g.Effects.Add(new Effect { Kind = FxKind.VenomDart, Pos = new V2(-900f, -900f), Pos2 = at, Radius = e.Id, T = 2f, Dur = 6f });
      if (venom && i == 6) { e.AirMax = 0.7f; e.AirT = 0.35f; }
      if ((has & 8) != 0) { e.Wet = true; e.WetT = e.WetPeak = 8f; e.WetLeft = 5f; }
      if (mix && i == 5) { e.AirMax = 0.7f; e.AirT = 0.35f; }
    }
    g.AnimT = 20f;
    if ((Environment.GetEnvironmentVariable("VIEW") ?? "3d").StartsWith("3d")) {  // (grown in, as after its first moments in the game)
      typeof(ArenaApp).GetField("viewNow", f2).SetValue(app, ViewMode.ThreeD); typeof(ArenaApp).GetField("tdLoaded", f2).SetValue(app, true);
      var draw = typeof(ArenaApp).GetMethod("DrawWorld", f2);
      for (int i = 0; i < 6; i++) { draw.Invoke(app, null); g.AnimT += 0.08f; }
      if (Environment.GetEnvironmentVariable("ELEMTIME") != null)  // ELEMTIME=1: a frame's drawing time with the statuses, then without
        for (int pass = 0; pass < 2; pass++) {
          double best = 1e9;
          for (int i = 0; i < 40; i++) { var w = System.Diagnostics.Stopwatch.StartNew(); draw.Invoke(app, null); best = Math.Min(best, w.Elapsed.TotalMilliseconds); UnityEngine.GL.Tris.Clear(); g.AnimT += 0.02f; }
          Console.Error.WriteLine((pass == 0 ? "with: " : "without: ") + best.ToString("0.0", inv) + " ms");
          foreach (var e in g.Enemies.Values) e.Burning = e.Chilled = e.Frozen = e.Wet = e.Charged = e.Brittle = e.Dazzled = e.Bleeding = e.Venomed = e.Marked = false;
        }
      if (venom) {
        var seen = (System.Collections.IDictionary)typeof(ArenaApp).GetField("markSeen", f2).GetValue(app); int n = 0;
        foreach (var e in g.Enemies.Values) {
          if (!e.Marked) continue;
          if (n == 1) { var m = seen[e.Id]; m.GetType().GetField("Start").SetValue(m, g.AnimT - 4f); }
          if (n++ == 2) e.Flash = 0.1f;
        }
      }
      UnityEngine.GL.Tris.Clear();
    }
    g.AnimT = 20.5f + float.Parse(Environment.GetEnvironmentVariable("ELEMT") ?? "0", inv);
  }
}
