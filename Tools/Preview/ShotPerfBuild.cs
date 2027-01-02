using System; using System.Diagnostics; using System.Linq; using System.Reflection; using Arena; using UnityEngine;
// PERFBUILD=<frames>: a build round played frame by frame as the game draws it (the world for the graphics card, the build screen over it), six
// stretches of that many frames: before, a piece placed, the other pieces placed, the screen shut, the next wave, later in it. Prints each slow
// frame (over 40 ms) and a line a stretch: ms (sim, world, screen), corners sent, garbage, and how many frames the placing effect (DrawPlaceFx)
// and the tour of the new rooms (ArrivalTour.cs) were on. PERFPLACE=0: nothing placed, to compare. PERFEACH=1: a line every frame.
// EXPANDVOTE=0 GRID=1 GRIDCARDS=tett:combat,tetl,tril,domino,mono PERFBUILD=200 Tools/Preview/shot.sh x hud 7 1 1
static partial class Shot {
  static void PerfBuild() {
    string env = Environment.GetEnvironmentVariable("PERFBUILD");
    if (env == null) return;
    int n = int.Parse(env); var g = host.Game; host.Screen = AppScreen.Game;
    var world = typeof(ArenaApp).GetMethod("DrawWorld", f2); var ui = typeof(ArenaApp).GetMethod("OnGUI", f2); var late = typeof(ArenaApp).GetMethod("UpdateLayout", f2);
    long corners = 0, draws = 0; var sent = new System.Collections.Generic.Dictionary<Mesh, int>();
    Gl.Batched = Resources.Shaders = true; ArenaApp.ViewGpu = ArenaApp.ViewPose = true; GUI.Quiet = true;
    Graphics.Card = (m, from, c, at) => { draws++; int had; if (!sent.TryGetValue(m, out had) || had != m.Version) { sent[m] = m.Version; corners += m.V; } };
    Func<string, object> get = f => typeof(ArenaApp).GetField(f, f2).GetValue(app);
    foreach (var p in g.Players.Values) { p.Offer = null; p.PendingPicks = p.PendingLegendary = p.PendingMods = p.PendingCards = p.PrizePicks = p.PendingMilestones = 0; p.LegendaryQueue.Clear(); }
    var tick = typeof(ArenaApp).GetMethod("TickArrivals", f2); var cam = typeof(ArenaApp).GetMethod("UpdateCameraZoom", f2);
    bool place = Environment.GetEnvironmentVariable("PERFPLACE") != "0";  // PERFPLACE=0: the same with nothing placed, to compare
    string[] names = { "build screen, before", "a piece placed", "the other pieces placed", "screen shut", "the next wave", "later in the wave" };
    var sw = new Stopwatch(); bool each = Environment.GetEnvironmentVariable("PERFEACH") != null;
    for (int part = 0; part < names.Length; part++) {
      if (place && (part == 1 || part == 2))
        for (int slot = 0; slot < g.Me.Hand.Length; slot++) {
          var card = (PieceCard)g.Me.Hand[slot]; if (!Expansion.IsGridPieceCard(card)) continue;
          var ats = Expansion.PlacementsForCard(g.Expanded, g.Nodes, card); if (ats.Count == 0) continue;
          var at = ats[(slot * 7) % ats.Count]; int was = g.Expanded.Count;
          g.PlayPieceCard(slot, at.Orient, at.X, at.Y); Console.WriteLine("placed {0} at {1},{2}: {3} -> {4} rooms", Expansion.CardName(card), at.X, at.Y, was, g.Expanded.Count); if (g.Expanded.Count == was) continue; slot--;
          if (part == 1) break;
        }
      if (part == 3) set("expOpen", false);
      if (part == 4) { foreach (var p in g.Players.Values) p.Ready = true; g.StateTimer = 0f; }
      double wms = 0, ums = 0, sms = 0; long garbage = 0, cn = 0, dn = 0; int lays0 = (int)get("arLays"), slam = 0, tour = 0; var all = new double[n];
      for (int i = 0; i < n; i++) {
        if (part < 4) g.StateTimer = 60f; g.Bot = part >= 4; foreach (var c in others) c.Game.Bot = part >= 4;
        foreach (var p in g.Players.Values) { p.InvulnT = 1f; p.Hp = p.MaxHp; p.PendingPicks = p.PendingLegendary = p.PendingMods = p.PendingCards = p.PrizePicks = p.PendingMilestones = 0; p.Offer = null; p.LegendaryQueue.Clear(); }
        sw.Restart(); Step(host); double s = sw.Elapsed.TotalMilliseconds; foreach (var c in others) Step(c);
        Time.time += 1f / 60f; Time.unscaledTime += 1f / 60f; Time.deltaTime = Time.unscaledDeltaTime = 1f / 60f; Time.frameCount++;
        GL.Tris.Clear(); GUI.Log.Clear(); corners = draws = 0; Event.current = new Event { type = EventType.Repaint, mousePosition = new Vector2 { x = -100, y = -100 } };
        long a0 = GC.GetAllocatedBytesForCurrentThread();
        sw.Restart(); tick.Invoke(app, null); cam.Invoke(app, new object[] { 1f / 60f }); Gl.Use((Material)get("glMaterial")); Gl.Begin(); world.Invoke(app, null); Gl.End(); double w = sw.Elapsed.TotalMilliseconds; long c1 = corners, d1 = draws;
        sw.Restart(); ui.Invoke(app, null); double u = sw.Elapsed.TotalMilliseconds;
        garbage += GC.GetAllocatedBytesForCurrentThread() - a0; wms += w; ums += u; sms += s; cn += c1; dn += d1; all[i] = w + u + s;
        if (Time.unscaledTime - (float)get("placeFxT0") < 1.4f && (float)get("buildDrawnT") == Time.unscaledTime) slam++;
        if ((float)get("arrTourAt") >= 0f) tour++;
        if (each || w + u + s > 40) Console.WriteLine("  {0} {1}: sim {2:0} world {3:0} screen {4:0} ms, {5} corners, {6} draws", each ? "frame" : "slow frame", i, s, w, u, c1, d1);
      }
      Array.Sort(all);
      Console.WriteLine("{0,-24} sim {1:0.0} world {2:0.0} screen {3:0.0} ms avg | p50 {4:0.0} p95 {5:0.0} worst {6:0} | {7} corners {8} draws | {9} B garbage | laid {10}x | slam {11} tour {12} frames | {13} {14} foes, {15} rooms",
        names[part], sms / n, wms / n, ums / n, all[n / 2], all[n * 95 / 100], all[n - 1], cn / n, dn / n, garbage / n, (int)get("arLays") - lays0, slam, tour, g.State, g.Enemies.Count, g.Expanded.Count);
    }
    Environment.Exit(0);
  }
}
