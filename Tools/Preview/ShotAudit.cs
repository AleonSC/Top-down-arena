using System; using System.Collections.Generic; using System.Diagnostics; using System.Linq; using System.Reflection; using Arena; using UnityEngine;
// COSTAUDIT=<shard>/<shards>[,<WeaponId or a:AbilityId>...] shot.sh x hud 7 1 1: what each weapon (Fire, and its Alt tapped and held) and each ability costs a frame in the
// 3D view as it goes to the graphics card: the host's sim, DrawWorld and OnGUI (ms and garbage), corners sent and draws, against the same 24 enemies (one killed is back within 3 s) with nothing used.
// e:<EnemyType>: 24 of that enemy standing round you instead.
// One line each: id, then for sim / draw / ui: average ms, worst ms, garbage B a frame (the middle frame's; last two columns: draw's 95th percentile and most); corners and draws a frame (average, most). COSTSECS=<s> (8).
// COSTHOLD=1: lets the hit-stops happen and prints a HOLD line each: frames frozen, freezes a second, the longest (Freeze, ClipFeel.cs: keep a weapon under about 8%).
// COSTALT=<s>: a weapon's Alt alone, pressed that often (longer than its cooldown), and a line for every 4 frames since the press too (ALT: ms of each part, corners, draws, garbage,
// the average of every press and the worst frame): which moment of it is the heavy one.
static partial class Shot {
  // COSTN=<enemies> (24); COSTZOOM=<camera zoom> (1.5); COSTREC=<name>: each job's last frame recorded as out/<name>-<job>.gpu (e_Shade), for gpu.py.
  static bool CostAudit() {
    var env = Environment.GetEnvironmentVariable("COSTAUDIT"); if (env == null) return false;
    int crowd = int.Parse(Environment.GetEnvironmentVariable("COSTN") ?? "24"); string rec = Environment.GetEnvironmentVariable("COSTREC");
    const BindingFlags inst = BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance; var ci = System.Globalization.CultureInfo.InvariantCulture;
    var q = env.Split(','); int shard = int.Parse(q[0].Split('/')[0]), shards = int.Parse(q[0].Split('/')[1]); float secs = float.Parse(Environment.GetEnvironmentVariable("COSTSECS") ?? "8", ci);
    int castEvery = (int)(60f * float.Parse(Environment.GetEnvironmentVariable("COSTEVERY") ?? "1000", ci));  // COSTEVERY=<s>: an ability again that often (default: once)
    int altEvery = (int)(60f * float.Parse(Environment.GetEnvironmentVariable("COSTALT") ?? "0", ci));
    var jobs = new List<string>();
    if (q.Length > 1) jobs.AddRange(q.Skip(1));
    else {
      foreach (WeaponId id in Enum.GetValues(typeof(WeaponId))) jobs.Add(id.ToString());
      foreach (AbilityId id in Enum.GetValues(typeof(AbilityId))) if (id != AbilityId.None) jobs.Add("a:" + id);
      if (Environment.GetEnvironmentVariable("COSTFOES") != null) { jobs.Clear(); foreach (EnemyType et in Enum.GetValues(typeof(EnemyType))) jobs.Add("e:" + et); }  // COSTFOES=1: 24 of each enemy instead
      jobs = jobs.Where((j, i) => i % shards == shard).ToList();
    }
    jobs.Insert(0, "warmup"); jobs.Insert(1, "idle");
    var g = host.Game; g.Bot = false; foreach (var c in others) c.Game.Bot = false;
    var dw = typeof(ArenaApp).GetMethod("DrawWorld", f2); var gui = typeof(ArenaApp).GetMethod("OnGUI", f2);
    Gl.Batched = Resources.Shaders = true; ArenaApp.ViewGpu = ArenaApp.ViewPose = true;
    long corners = 0; int draws = 0; var sent = new Dictionary<Mesh, int>();
    Graphics.Card = (m, from, n, at) => { draws++; int v; if (!sent.TryGetValue(m, out v) || v != m.Version) { sent[m] = m.Version; corners += m.V; } };
    host.Screen = AppScreen.Game; set("sounds", null); GUI.Quiet = true;
    V2 home = new V2(640f, 420f); var cast = typeof(Game).GetMethod("HostAbility", inst, null, new[] { typeof(int), typeof(int), typeof(V2), typeof(bool) }, null);
    var letGo = typeof(Game).GetMethod("OnAbilityUp", inst); var spawn = typeof(Game).GetMethod("SpawnEnemyAt", inst); var sw = new Stopwatch();
    bool holds = Environment.GetEnvironmentVariable("COSTHOLD") != null; var held = typeof(ArenaApp).GetField("heldFrames", f2); int heldAt = 0, heldWas = 0, stops = 0, run = 0, most = 0;
    foreach (var job in jobs) {
      string err = null;
      try {
        bool spell = job.StartsWith("a:"), foe = job.StartsWith("e:"), idle = job == "idle" || job == "warmup" || foe; var kind = foe ? (EnemyType)Enum.Parse(typeof(EnemyType), job.Substring(2)) : EnemyType.Grunt; int slot = 0; Kit kit = Kit.Ninja; Role role = Role.Dps; WeaponDef w; AbilityId id = AbilityId.None;
        if (spell) { id = (AbilityId)Enum.Parse(typeof(AbilityId), job.Substring(2)); var def = Upgrades.Ability(id); if (def == null) continue; if (def.Choice == AbilityDef.Ult || def.UltKey > 0) slot = Upgrades.UltSlot; kit = def.Kit; role = def.Role; w = Defs.Weapon(role, kit, 0); }
        else { w = idle ? Defs.Weapon(role, kit, 0) : Defs.WeaponOf((WeaponId)Enum.Parse(typeof(WeaponId), job)); if (w == null) continue; kit = w.Kit; role = w.Role; }
        g.Enemies.Clear(); g.Bullets.Clear(); g.Zones.Clear(); g.Orbs.Clear(); g.Coins.Clear(); g.Loots.Clear(); g.Patches.Clear(); g.Props.Clear(); g.Minions.Clear(); g.Effects.Clear(); g.RoomsUp = false; g.Layout = LayoutId.Open; g.LayoutAge = 5f;
        typeof(ArenaApp).GetMethod("ClearJuice", f2).Invoke(app, null);
        foreach (var p in g.Players.Values) { p.DevGod = true; if (p != me) p.Pos = p.Disp = new V2(150f, 820f); }
        me.Kit = kit; me.Role = role; me.Def = Defs.Get(role); me.Weapon = w; me.MaxHp = me.Hp = 500f; me.Pos = me.Disp = home; foreach (var sl in me.Slots) sl.Id = AbilityId.None;
        if (spell) me.Slots[slot].Id = id;
        var foes = new List<Enemy>(); var spots = new List<V2>();
        for (int k = 0; k < crowd; k++) { var at = home + V2.FromAngle(k * 0.2618f * 2f + k / 12 * 0.26f) * (k < 12 ? 120f : 240f); var e = (Enemy)spawn.Invoke(g, new object[] { kind, at, 0f, 0, false }); if (e == null) continue; e.SpawnT = 0f; e.Spawning = false; e.Speed = 0f; e.Hp = e.MaxHp = 1e6f; foes.Add(e); spots.Add(at); }
        double[] ms = new double[3], worst = new double[3]; long[] gar = new long[3]; long cs = 0, cm = 0, ds = 0, dm = 0; int frames = 0, pre = idle ? 120 : 90, total = (int)(secs * 60f); int maxFx = 0, maxB = 0;
        var line = new double[altEvery / 4 + 1, 9];
        var tops = new List<double>(); var gs = new[] { new List<long>(), new List<long>(), new List<long>() };
        for (int i = -pre - total; i < total; i++) {  // (a whole pass first, not counted: what's compiled and loaded at first use)
          if (i < 0 && i >= -pre) { }  // (and a pause between the two)
          int j = i >= 0 ? i : i + pre + total; bool on = !idle && (i >= 0 || i < -pre); float t = j / 60f;
          bool fire = on && !spell && j % 40 < 36, tap = j % 150 < 4, holdAlt = t % 4f > 2.8f && t % 4f < 3.7f, alt = on && !spell && (tap || holdAlt);
          if (altEvery > 0) { fire = false; alt = on && !spell && j % altEvery < 4; }
          foreach (int k in g.Enemies.Keys.ToList()) if (!foes.Contains(g.Enemies[k])) g.Enemies.Remove(k);
          for (int k = 0; k < foes.Count; k++) { var e = foes[k]; if (!g.Enemies.ContainsKey(e.Id)) { if (j % 180 != 0) continue; g.Enemies[e.Id] = e; } e.FireT = 99f; e.Hp = 1e6f; if (j % 30 == 0) e.Pos = spots[k]; }
          g.State = MatchState.Fighting; me.Hp = me.MaxHp; me.InvulnT = 1f; me.Downed = false; if (j % 30 == 0) me.Pos = home;
          V2 dir = V2.FromAngle(t * 0.7f);
          if (spell && on) { var sl = me.Slots[slot]; sl.Id = id; if (j % castEvery == 30) { sl.Charges = 1; sl.Timer = 0f; cast.Invoke(g, new object[] { me.Id, slot, me.Pos + dir * 180f, false }); } if (j % castEvery == 80 && letGo != null) letGo.Invoke(g, new object[] { me.Id }); }
          var inp = new PlayerInput { AimAt = me.Pos + dir * 180f, Fire = fire, WeaponAction = alt };
          long a0 = GC.GetAllocatedBytesForCurrentThread(); sw.Restart(); host.Poll(); g.FixedStep(1f / 60f, inp); g.Update(1f / 60f); sw.Stop(); double m0 = sw.Elapsed.TotalMilliseconds; long g0 = GC.GetAllocatedBytesForCurrentThread() - a0;
          foreach (var c in others) c.Poll();
          Time.time += 1f / 60f; Time.unscaledTime += 1f / 60f; Time.deltaTime = Time.unscaledDeltaTime = 1f / 60f; Time.frameCount++;
          if (!holds) set("holdT", 0f); else if (i == 0) { heldAt = heldWas = (int)held.GetValue(app); stops = run = most = 0; } set("camZoom", float.Parse(Environment.GetEnvironmentVariable("COSTZOOM") ?? "1.5", ci)); set("camFocus", me.Pos);
          draws = 0; corners = 0;
          a0 = GC.GetAllocatedBytesForCurrentThread(); sw.Restart(); Gl.Use((Material)typeof(ArenaApp).GetField("glMaterial", f2).GetValue(app)); Gl.Begin(); dw.Invoke(app, null); Gl.End(); sw.Stop(); double m1 = sw.Elapsed.TotalMilliseconds; long g1 = GC.GetAllocatedBytesForCurrentThread() - a0;
          int hn = (int)held.GetValue(app); if (hn == heldWas) run = 0; else { if (run++ == 0) stops++; most = Math.Max(most, run); } heldWas = hn;
          int fd = draws; long fc = corners;
          GL.Tris.Clear(); GUI.Log.Clear(); Event.current = new Event { type = EventType.Repaint, mousePosition = new Vector2 { x = -100, y = -100 } };
          a0 = GC.GetAllocatedBytesForCurrentThread(); sw.Restart(); gui.Invoke(app, null); sw.Stop(); double m2 = sw.Elapsed.TotalMilliseconds; long g2 = GC.GetAllocatedBytesForCurrentThread() - a0;
          GL.Tris.Clear(); g.Sounds.Clear();
          if (i < 0) continue;
          frames++; ms[0] += m0; ms[1] += m1; ms[2] += m2; worst[0] = Math.Max(worst[0], m0); worst[1] = Math.Max(worst[1], m1); worst[2] = Math.Max(worst[2], m2); gar[0] += g0; gar[1] += g1; gar[2] += g2;
          if (altEvery > 0) { int b = j % altEvery / 4; line[b, 0]++; line[b, 1] += m0; line[b, 2] += m1; line[b, 3] += m2; line[b, 4] += fc; line[b, 5] += fd; line[b, 6] += g0 + g1 + g2; line[b, 7] = Math.Max(line[b, 7], m0 + m1 + m2); line[b, 8] = Math.Max(line[b, 8], fc); }
          cs += fc; cm = Math.Max(cm, fc); ds += fd; dm = Math.Max(dm, fd); maxFx = Math.Max(maxFx, g.Effects.Count); maxB = Math.Max(maxB, g.Bullets.Count); tops.Add(m1); gs[0].Add(g0); gs[1].Add(g1); gs[2].Add(g2);
        }
        if (altEvery > 0 && !idle) for (int b = 0; b < altEvery / 4; b++) { double n = Math.Max(1, line[b, 0]); Console.WriteLine(string.Format(ci, "ALT\t{0}\t{1:0.00}s\tsim {2:0.00}\tdraw {3:0.00}\tui {4:0.00}\tcorners {5:0}\tdraws {6:0}\tgarbage {7:0}\tworst {8:0.0} ms, {9:0} corners", job, b * 4 / 60f, line[b, 1] / n, line[b, 2] / n, line[b, 3] / n, line[b, 4] / n, line[b, 5] / n, line[b, 6] / n, line[b, 7], line[b, 8])); }
        if (rec != null && job != "warmup") { var keep = Graphics.Card; GpuRecord(rec + "-" + System.Text.RegularExpressions.Regex.Replace(job, "[^A-Za-z0-9]+", "_"), true, () => { Gl.Use((Material)typeof(ArenaApp).GetField("glMaterial", f2).GetValue(app)); Gl.Begin(); dw.Invoke(app, null); Gl.End(); }); Graphics.Card = keep; }
        foreach (var l in gs) l.Sort(); tops.Sort(); double p95 = tops[(int)(tops.Count * 0.95)];
        if (holds && job != "warmup") Console.WriteLine(string.Format(ci, "HOLD\t{0}\t{1:0.0}% of frames frozen\t{2:0.0} a second\tlongest {3} frames", job, 100.0 * (heldWas - heldAt) / frames, stops * 60.0 / frames, most));
        if (job != "warmup") Console.WriteLine(string.Format(ci, "COST\t{0}\t{1:0.00}\t{2:0.0}\t{3:0}\t{4:0.00}\t{5:0.0}\t{6:0.0}\t{7:0}\t{8:0.00}\t{9:0}\t{10:0}\t{11}\t{12:0}\t{13}\t{14}\t{15}\t{16}\t{17}", job, ms[0] / frames, worst[0], gs[0][frames / 2], ms[1] / frames, p95, worst[1], gs[1][frames / 2], ms[2] / frames, gs[2][frames / 2], cs / frames, cm, ds / (double)frames, dm, maxFx, maxB, gs[1][(int)(frames * 0.95)], gs[1][frames - 1]));
      } catch (Exception e) { err = (e.InnerException ?? e).ToString(); }
      if (err != null) Console.WriteLine("FAIL\t" + job + "\t" + string.Join(" | ", err.Split('\n').Take(4)));
      Console.Out.Flush();
    }
    Environment.Exit(0); return true;
  }
}
