using System; using System.Diagnostics; using System.Linq; using System.Reflection; using Arena; using UnityEngine;
// PERFRUN=<seconds>[,boss]: Quick Play with that boss's approach (default the Twin Reapers) on an Expanding map with two
// rooms, the bots playing from the wave given; every frame drawn, and every 2 s the enemies, particles, GL vertices,
// draw time and the garbage a frame makes (drawing and, at the end, the host's sim) printed, with the top vertex sources of one traced frame.
static partial class Shot {
  static void PerfRunSetup() {
    string env = Environment.GetEnvironmentVariable("PERFRUN");
    if (env == null) return;
    var parts = env.Split(',');
    host.Mode = GameMode.Quick;
    QuickPlay.OrderOverride = new[] { parts.Length > 1 ? (EnemyType)Enum.Parse(typeof(EnemyType), parts[1]) : EnemyType.ReaperOfDusk, EnemyType.Warden, EnemyType.HiveQueen };
  }
  static void PerfRun() {
    string env = Environment.GetEnvironmentVariable("PERFRUN");
    if (env == null) return;
    int secs = int.Parse(env.Split(',')[0]);
    int idleFor = int.Parse(Environment.GetEnvironmentVariable("PERFIDLE") ?? "0");
    var g = host.Game;
    bool surv = g.SurvivalOn;  // with SURVIVAL=<clock s> (and SURVMARKS=<n> for a crowd): Survival's room as it is
    string why; var rooms = new System.Collections.Generic.List<ExpansionRoom>();
    foreach (var box in new[] { new[] { 1600, 100, 800, 600 }, new[] { -900, 100, 800, 600 } }) { rooms.Add(new ExpansionRoom { X = box[0], Y = box[1], W = box[2], H = box[3] }); }
    string bigMap = Environment.GetEnvironmentVariable("PERFMAP");  // PERFMAP=<n>: a grown map instead (the grid core and n pieces round it, about 2n+2 breaches' worth)
    if (bigMap != null) {
      rooms = Expansion.GridCore(); var core = Expansion.GridCoreCuts();
      for (int k = 0; k < int.Parse(bigMap); k++) { var mo = Expansion.PlacementsFor(rooms, k % 3 == 0 ? PieceShape.TetL : k % 3 == 1 ? PieceShape.TetT : PieceShape.TriI); if (mo.Count == 0) break; rooms.AddRange(mo[(k * 7) % mo.Count].Rooms); }
      foreach (var gg in new[] { g }.Concat(others.Select(o => o.Game))) { gg.Openings.Clear(); gg.Openings.AddRange(core); }
    }
    if (!surv) foreach (var gg in new[] { g }.Concat(others.Select(o => o.Game))) { gg.Diff.Set(DiffKnob.ArenaExpanding, 1f); gg.Expanded.Clear(); gg.Expanded.AddRange(rooms); typeof(Game).GetField("expWorld", f2).SetValue(gg, null); }
    var draw = typeof(ArenaApp).GetMethod("DrawWorld", f2);
    var partN = typeof(ArenaApp).GetField("partN", f2);
    Gl.Batched = false;  // (the traced frames read each vertex's call stack: GL immediate mode, GlBatch.cs)
    bool card = Environment.GetEnvironmentVariable("PERFGPU") != null;  // PERFGPU=1: as it goes to the graphics card (Docs/ViewGpu.md), what the game does: corners sent and draws a frame in place of the vertex trace, and the models read while it runs
    long corners = 0, draws = 0; var sent = new System.Collections.Generic.Dictionary<Mesh, int>(); var read = (System.Collections.ICollection)typeof(BmModel).GetField("loaded", BindingFlags.NonPublic | BindingFlags.Static).GetValue(null); var known = new System.Collections.Generic.HashSet<string>();
    if (card) { Gl.Batched = Resources.Shaders = true; ArenaApp.ViewGpu = ArenaApp.ViewPose = true; Graphics.Card = (m, from, n, at) => { draws++; int had; if (!sent.TryGetValue(m, out had) || had != m.Version) { sent[m] = m.Version; corners += m.V; } }; }
    var all = new System.Collections.Generic.List<double>(); var gars = new System.Collections.Generic.List<long>(); double simMs = 0; long cornersAll = 0, drawsAll = 0; double enemiesAll = 0;
    var sw = new Stopwatch(); double ms = 0, worst = 0; long verts = 0, alloc = 0, simAlloc = 0; int maxV = 0, maxP = 0, frames = 0, kills0 = 0;
    var bin = new double[6];  // (PERFGPU: the last 2 s)
    string wh = Environment.GetEnvironmentVariable("PERFWHERE"); int whereFrom = wh == null ? int.MaxValue : int.Parse(wh) * 60, whereN = 0; double whereMs = 0;  // (ShotWhere.cs)
    Console.WriteLine("PERFRUN quick {0} wave {1}", g.Quick, g.Wave);
    for (int i = 0; i < secs * 60; i++) {
      bool idle = i < idleFor * 60;  // PERFIDLE=<s>: the bots stand still that long, so a crowd builds
      g.Bot = !idle; foreach (var c in others) c.Game.Bot = !idle;
      long sa0 = GC.GetAllocatedBytesForCurrentThread(); sw.Restart(); Step(host); sw.Stop(); simMs += sw.Elapsed.TotalMilliseconds; simAlloc += GC.GetAllocatedBytesForCurrentThread() - sa0; foreach (var c in others) Step(c);
      foreach (var p in g.Players.Values) { p.InvulnT = 1f; p.Hp = p.MaxHp; p.PendingPicks = p.PendingLegendary = p.PendingMods = p.PendingCards = p.PrizePicks = p.PendingMilestones = 0; p.Offer = null; p.LegendaryQueue.Clear(); }
      Time.time += 1f / 60f; Time.unscaledTime += 1f / 60f; Time.deltaTime = Time.unscaledDeltaTime = 1f / 60f; Time.frameCount++;
      bool trace = i % 120 == 119 && !card;
      var by = new System.Collections.Generic.Dictionary<string, int>();
      if (trace) GL.Trace = () => { var st = new StackTrace(3, false); string key = ""; for (int fi = 0; fi < Math.Min(6, st.FrameCount); fi++) key += st.GetFrame(fi).GetMethod().Name + " < "; by[key] = by.TryGetValue(key, out int c0) ? c0 + 1 : 1; };
      GL.Tris.Clear(); GUI.Log.Clear(); Event.current = new Event { mousePosition = new Vector2 { x = -100, y = -100 } };
      typeof(ArenaApp).GetField("holdT", f2).SetValue(app, 0f);
      if (g.RoomsOn) { typeof(ArenaApp).GetField("camFollow", f2).SetValue(app, true); if (g.Me != null) typeof(ArenaApp).GetField("camFocus", f2).SetValue(app, g.Me.Disp); }  // the rooms' following camera, as in the game (CameraZoom.cs: its culling)
      long a0 = GC.GetAllocatedBytesForCurrentThread(); sw.Restart(); if (i >= whereFrom) Where.On(); if (card) { Gl.Use((Material)typeof(ArenaApp).GetField("glMaterial", f2).GetValue(app)); Gl.Begin(); } draw.Invoke(app, null); if (card) Gl.End(); sw.Stop(); Where.Off(); if (i >= whereFrom) { whereMs += sw.Elapsed.TotalMilliseconds; whereN++; } GL.Trace = null; long da = GC.GetAllocatedBytesForCurrentThread() - a0;
      if (!trace) { alloc += da; ms += sw.Elapsed.TotalMilliseconds; worst = Math.Max(worst, sw.Elapsed.TotalMilliseconds); frames++; }
      if (card) {
        string fresh = ""; foreach (System.Collections.DictionaryEntry kv in (System.Collections.IDictionary)read) if (known.Add((string)kv.Key)) fresh += " " + kv.Key;
        if (fresh != "") Console.WriteLine("t {0:0.0}s {1:0.0} ms, first drawn:{2}", i / 60f, sw.Elapsed.TotalMilliseconds, fresh);
        if (i >= 120) { all.Add(sw.Elapsed.TotalMilliseconds); gars.Add(da); cornersAll += corners; drawsAll += draws; enemiesAll += g.Enemies.Count; } bin[0]++; bin[1] += sw.Elapsed.TotalMilliseconds; bin[2] = Math.Max(bin[2], sw.Elapsed.TotalMilliseconds); bin[3] += corners; bin[4] += draws; bin[5] += da;
        if (i % 120 == 119) { Console.WriteLine("t {0,3:0}s wave {1} {2,-12} enemies {3,3} bullets {4,3} effects {5,3} zones {6,3} particles {7,4} | draw {8,5:0.0} ms avg {9,5:0.0} worst | {10,7:0} corners {11,4:0} draws | {12,7:0} B/frame", i / 60f, g.Wave, g.State, g.Enemies.Count, g.Bullets.Count, g.Effects.Count, g.Zones.Count, partN.GetValue(app), bin[1] / bin[0], bin[2], bin[3] / bin[0], bin[4] / bin[0], bin[5] / bin[0]); Array.Clear(bin, 0, bin.Length); }
        corners = draws = 0;
      }
      int v = GL.Tris.Count / 6; verts += v; maxV = Math.Max(maxV, v); maxP = Math.Max(maxP, (int)partN.GetValue(app));
      if (trace) {
        int kills = g.Players.Values.Sum(p => p.Run.Kills);
        Console.WriteLine("t {0,4:0}s wave {1,2} {2,-12} breaches {11} props {12} enemies {3,3} bullets {4,4} kills/2s {5,3} | verts avg {6,6} max {7,6} | particles max {8,4} | draw {9,5:0.0} ms avg {10,5:0.0} worst | alloc {13,6:0} B/frame",
          i / 60f, g.Wave, g.State, g.Enemies.Count, g.Bullets.Count, kills - kills0, verts / 120, maxV, maxP, ms / Math.Max(1, frames), worst, g.BreachesOn ? g.ActiveBreaches.Length : 0, g.Props.Count, alloc / (double)Math.Max(1, frames));
        foreach (var kv in by.OrderByDescending(kv => kv.Value).Take(6)) Console.WriteLine("    {0,6} {1}", kv.Value, kv.Key);
        kills0 = kills; ms = worst = 0; verts = 0; alloc = 0; maxV = maxP = frames = 0;
      }
    }
    if (card) { double avg = all.Average(); all.Sort(); gars.Sort(); int nn = all.Count; Console.WriteLine("FIGHT draw {0:0.00} ms avg {1:0.0} p50 {2:0.0} p95 {3:0.0} p99 {4:0.0} worst | garbage {5} B the middle frame, {6} p95 | {7} corners, {8} draws, {9:0} enemies a frame | sim {10:0.00} ms", avg, all[nn / 2], all[nn * 95 / 100], all[nn * 99 / 100], all[nn - 1], gars[nn / 2], gars[nn * 95 / 100], cornersAll / nn, drawsAll / nn, enemiesAll / nn, simMs / (secs * 60)); }
    if (whereN > 0) Where.Report(whereMs / whereN);
    Console.WriteLine("sim garbage (host) {0:0} B/frame", simAlloc / (double)Math.Max(1, secs * 60));
    Environment.Exit(0);
  }
}

// UIPERF=<frames>: after the shot's scene is set up and drawn, the game's own frame run that many times with the clocks moving
// and the stubs recording nothing (GUI.Quiet): OnPostRender (the GL world or menu background), OnGUI's Repaint (the UI) and,
// in the lobby, the loadout preview's step (ShowcaseFixedStep). Prints each part's ms and the garbage it makes a frame.
static partial class Shot {
  static void UiPerf() {
    string env = Environment.GetEnvironmentVariable("UIPERF");
    if (env == null) return;
    int n = int.Parse(env);
    var parts = new[] { "OnPostRender", "OnGUI", "ShowcaseFixedStep" };
    var ms = new double[3]; var worst = new double[3]; var garbage = new long[3];
    var sw = new Stopwatch();
    var deck = (Showcase[])typeof(ArenaApp).GetField("deck", f2).GetValue(app);  // the lobby's loadout preview: its loops' sims, stepped as StepDeck does
    if (mode == "lobby" && deck != null) {
      double dms = 0; long dg = 0; int live = 0;
      foreach (var sc in deck) if (sc != null) live++;
      for (int i = 0; i < n + 30; i++) {
        long a0 = GC.GetAllocatedBytesForCurrentThread(); sw.Restart();
        foreach (var sc in deck) if (sc != null) { sc.Step(1f / 60f); sc.Game.Sounds.Clear(); }
        sw.Stop();
        if (i >= 30) { dms += sw.Elapsed.TotalMilliseconds; dg += GC.GetAllocatedBytesForCurrentThread() - a0; }
      }
      Console.WriteLine("UIPERF {0}: {1,-18} {2,6:0.00} ms a frame (its {3} loops)    garbage {4,8:0} B a frame", mode, "deck step", dms / n, live, dg / (double)n);
    }
    Gl.Batched = false;  // (the stub's meshes copy every vertex: not the game's cost)
    if (mode == "lobby") { host.Screen = AppScreen.Lobby; set("showcaseMute", true); }  // (no sound bank in the tool) (DrawMode draws a mode's screen directly; OnGUI goes by the session's)
    else if (mode == "menu") host.Screen = AppScreen.Menu;
    else if (mode == "hud" || mode == "pause") host.Screen = AppScreen.Game;
    if (mode == "pause") { set("pauseMenuOpen", true); set("sounds", null); }  // (pause mode leaves a hollow sound bank)
    GUI.Quiet = true;
    for (int i = 0; i < n + 30; i++) {
      Time.time += 1f / 60f; Time.unscaledTime += 1f / 60f; Time.deltaTime = Time.unscaledDeltaTime = 1f / 60f; Time.frameCount++;
      for (int k = 0; k < 3; k++) {
        GL.Tris.Clear(); Event.current = new Event { type = EventType.Repaint, mousePosition = new Vector2 { x = -100, y = -100 } };
        var m = typeof(ArenaApp).GetMethod(parts[k], f2);
        long a0 = GC.GetAllocatedBytesForCurrentThread(); sw.Restart();
        m.Invoke(app, k == 2 ? new object[] { 1f / 60f } : null);
        sw.Stop(); long da = GC.GetAllocatedBytesForCurrentThread() - a0;
        if (i < 30) continue;  // (the first frames fill caches: textures, styles, measured text)
        ms[k] += sw.Elapsed.TotalMilliseconds; worst[k] = Math.Max(worst[k], sw.Elapsed.TotalMilliseconds); garbage[k] += da;
      }
    }
    GUI.Quiet = false;
    Console.WriteLine("UIPERF {0} ({1} frames)", mode, n);
    for (int k = 0; k < 3; k++)
      Console.WriteLine("  {0,-18} {1,6:0.00} ms a frame ({2,5:0.0} worst)  garbage {3,8:0} B a frame", parts[k], ms[k] / n, worst[k], garbage[k] / (double)n);
    Environment.Exit(0);
  }
}

