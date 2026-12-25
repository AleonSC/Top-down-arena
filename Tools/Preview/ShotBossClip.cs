using System; using System.Collections.Generic; using System.Linq; using System.Reflection; using Arena; using UnityEngine;
// BOSSCLIP=<EnemyType>,<turn>,<from s>,<to s>: a live fight from that turn of the boss's, bots playing and kept alive, the boss's health held in the
// turn's phase; each frame (30 a second) as it goes to the graphics card: x-000.gpu, ... (GPU=1 VIEW=3d; bossclip.sh runs it, draws them and makes the video).
// BOSSCLIP=<EnemyType>,list: its turns instead, a line each: phase, turn, seconds, and the health the phase starts and ends at. BOSSCLIPSET="...", settings with spaces between:
//   zoom=<z> (left out: by the boss's size), low=<y> (the camera's middle no lower than that), mid (the camera still, on the arena's middle), boss=<0-1> (how much it follows the boss, the rest you),
//   at=<x>:<y> (the camera still, there), pos=<x>:<y>;<x>:<y> (where the players start), foe=<x>:<y> (where the boss does), nofire (the players' shots taken away), net=<s> (you walk off slowly until then, then stand still: the
//   Warden's searchlight, a cage or his charge catches you), stop=cell (ends as you're locked in a Holding Cell), start=cell (starts then), cell=<z> (the zoom in there), every=<n> (every nth frame only)
static partial class Shot {
  static bool BossClip(string name, Action frame) {
    var env = Environment.GetEnvironmentVariable("BOSSCLIP"); if (env == null) return false;
    const BindingFlags inst = BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance, stat = BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Static;
    var q = env.Split(','); var type = (EnemyType)Enum.Parse(typeof(EnemyType), q[0], true); bool reapers = Game.IsReaper(type); if (reapers) type = EnemyType.ReaperOfDusk;
    var o = new Dictionary<string, string>();
    foreach (var s in (Environment.GetEnvironmentVariable("BOSSCLIPSET") ?? "").Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries)) { int i = s.IndexOf('='); o[i < 0 ? s : s.Substring(0, i)] = i < 0 ? "1" : s.Substring(i + 1); }
    Func<string, float, float> num = (key, no) => o.ContainsKey(key) ? F(o[key]) : no;
    var g = host.Game; const float tick = 1f / 60f; const int per = 2;

    // A clean arena, the boss in it as his fight starts: the rooms down, his own arena up if he has one.
    ArenaApp.ArByHand = true; ArenaApp.WallBossOverride = type;
    ArenaApp.ArCrashAge = ArenaApp.ArLoadAge = ArenaApp.ArRippleAge = -1f; ArenaApp.ArUnstable = 0f;
    g.Enemies.Clear(); g.Bullets.Clear(); g.Zones.Clear(); g.Orbs.Clear(); g.Coins.Clear(); g.Loots.Clear(); g.Patches.Clear(); g.Props.Clear();
    g.BossSlot = true; g.RoomsUp = false; g.Layout = LayoutId.Open; g.State = MatchState.Fighting;
    int arena = BossArenas.IndexOf(type);
    if (arena >= 0 && !BossArenas.Plain(BossArenas.All[arena])) { typeof(Game).GetField("arenaIdx", inst).SetValue(g, arena); g.BossArenaUp = true; typeof(Game).GetMethod("BossArenaProps", inst).Invoke(g, null); }
    g.LayoutAge = 5f;
    Func<EnemyType, V2, Enemy> put = (t0, at) => { var e = (Enemy)typeof(Game).GetMethod("SpawnEnemyAt", inst).Invoke(g, new object[] { t0, at, 0f, 0, false }); e.SpawnT = 0f; e.Spawning = false; e.Pos = e.Disp = at; return e; };
    var boss = put(type, Game.ArenaMid + new V2(reapers ? -120f : 0f, -40f)); if (reapers) put(EnemyType.ReaperOfDawn, Game.ArenaMid + new V2(120f, -40f));
    Step(host);  // (its state is made)

    // Its fight: every boss has a BossFight with a Stage and a Turn, a table of turns, NextXTurn and (not the Reapers) EnterXStage.
    BossFight fight = reapers ? g.Reapers : boss.Boss; var ft = fight.GetType(); FieldInfo stageF = ft.GetField("Stage"), turnF = ft.GetField("Turn"), changing = ft.GetField("Trans");
    var table = typeof(Game).GetFields(stat).First(x => x.FieldType == turnF.FieldType.MakeArrayType().MakeArrayType());
    var turns = ((Array)table.GetValue(null)).Cast<Array>().Select(a => a.Cast<object>().ToArray()).ToArray();
    var timesF = typeof(Game).GetField(table.Name.Replace("Turns", "Times"), stat); var times = timesF != null ? timesF.GetValue(null) as float[][] : null;
    var rows = ((Dictionary<EnemyType, BossStage[]>)typeof(Game).GetField("StageRows", stat).GetValue(null))[type];
    Func<int, float> starts = s => { int i = Array.FindIndex(rows, r => r.Stage == s); return i < 0 ? 0.05f : rows[i].At; };  // the health share a phase starts at, and ends at
    Func<int, float> until = s => { int i = Array.FindLastIndex(rows, r => r.Stage == s); return i < 0 || i + 1 >= rows.Length ? 0f : rows[i + 1].At; };
    if (q[1] == "list") {
      for (int s = 0; s < turns.Length; s++) for (int i = 0; i < turns[s].Length; i++)
        Console.Error.WriteLine("turn\t{0}\t{1}\t{2}\t{3}\t{4}", Enum.ToObject(stageF.FieldType, s), turns[s][i], times != null ? times[s][i] : 6f, starts(s), until(s));
      Environment.Exit(0);
    }
    object turn = Enum.Parse(turnF.FieldType, q[1], true); float from = F(q[2]), to = F(q[3]);
    int stage = Array.FindIndex(turns, l => l.Contains(turn)); if (stage < 0) { Console.Error.WriteLine("error: " + type + " has no turn " + q[1]); Environment.Exit(1); }
    object stageV = Enum.ToObject(stageF.FieldType, stage);
    float hp = starts(stage) - (starts(stage) - until(stage)) * 0.4f;
    var enter = typeof(Game).GetMethods(inst).FirstOrDefault(m => m.Name.StartsWith("Enter") && m.GetParameters().Length == 2 && m.GetParameters()[1].ParameterType == stageF.FieldType);
    var next = typeof(Game).GetMethods(inst).First(m => m.Name.StartsWith("Next") && m.Name.EndsWith("Turn") && m.GetParameters().Any(p => p.ParameterType == ft));

    // The players: at full health, never down for long, no card picks.
    float net = num("net", -1f), t = Math.Min(from, 0f) - 0.8f; bool begun = false; int k = 0;
    Func<string, V2> spotOf = s => { var c = s.Split(':'); return new V2(F(c[0]), F(c[1])); };
    var spots = (o.ContainsKey("pos") ? o["pos"] : "620:640;1010:660;800:720").Split(';').Select(spotOf).ToArray();
    if (o.ContainsKey("foe")) boss.Pos = boss.Disp = spotOf(o["foe"]);
    foreach (var p in g.Players.Values) { p.Pos = p.Disp = spots[k++ % spots.Length]; p.Hp = p.MaxHp; p.InvulnT = 0f; }
    foreach (var c in others) foreach (var p in c.Game.Players.Values) if (g.Players.ContainsKey(p.Id)) p.Pos = p.Disp = g.Players[p.Id].Pos;
    g.Bot = true; g.BotLevel = BotSkill.Good; foreach (var c in others) { c.Game.Bot = true; c.Game.BotLevel = BotSkill.Good; }
    Action hold = () => {
      g.State = MatchState.Fighting; var w = boss.Warden;
      foreach (var e in g.Enemies.Values) if (e.Type == type || reapers && Game.IsReaper(e.Type)) e.Hp = e.MaxHp * (begun || enter == null ? hp : 1f);
      if (w != null && w.ArmorMax > 0f) w.Armor = Math.Max(w.Armor, w.ArmorMax * 0.55f);  // (the Warden's armor and shield don't break mid-clip)
      if (w != null && w.RiotShieldMax > 0f) w.RiotShield = Math.Max(w.RiotShield, w.RiotShieldMax * 0.35f);
      foreach (var p in g.Players.Values) { if (!p.Downed) p.Hp = Math.Max(p.Hp, p.MaxHp * 0.55f); p.PendingPicks = p.PendingLegendary = p.PendingMods = p.PendingCards = p.PrizePicks = p.PendingMilestones = 0; p.Offer = null; p.LegendaryQueue.Clear(); }
      if (o.ContainsKey("nofire")) foreach (var id in g.Bullets.Values.Where(b => b.Owner > 0).Select(b => b.Id).ToList()) g.Bullets.Remove(id);
    };
    Action begin = () => {
      fight.TransT = 0f; if (enter != null) enter.Invoke(g, new object[] { boss, stageV });
      if (enter != null && turnF.GetValue(fight).Equals(turn)) return;
      fight.Step = Array.IndexOf(turns[stage], turn) - 1;
      next.Invoke(g, next.GetParameters().Select(p => p.ParameterType == ft ? fight : p.ParameterType == typeof(Enemy) ? (object)boss : me).ToArray());
    };
    if (enter == null)  // the Reapers change phase themselves, at their health: let them, unseen
      for (int i = 0; i < 1800 && !(stageF.GetValue(fight).Equals(stageV) && Convert.ToInt32(changing.GetValue(fight)) == 0); i++) { hold(); Step(host); foreach (var c in others) Step(c); }

    Input.mousePosition = new Vector3(640f, 360f, 0f);  // (the camera leans toward the pointer)
    V2 lo = g.BossArenaOn ? g.ArenaMin : V2.Zero, hi = g.BossArenaOn ? g.ArenaMax : new V2(Game.Width, Game.Height), cam = V2.Zero;
    float zoom = num("zoom", 0f), follow = num("boss", 0.6f), low = num("low", 450f); int every = (int)num("every", 1f), n = 0, ticks = 0; bool first = true, wasIn = false;
    Action<Action> unseen = f => { Graphics.Card = (m, a, b, c) => { }; f(); Graphics.Card = null; };
    var err = Console.Error; Console.SetError(System.IO.TextWriter.Null);
    while (t < to || o.ContainsKey("start") && !wasIn && t < 60f) {
      if (!begun && t >= 0f) { begun = true; begin(); }
      if (!begun) {  // (Rest, and its shots from before the turn taken away)
        turnF.SetValue(fight, Enum.ToObject(turnF.FieldType, 0)); fight.TurnT = 0f; fight.TurnLen = 99f;
        foreach (var id in g.Bullets.Values.Where(b => b.Owner <= 0).Select(b => b.Id).ToList()) g.Bullets.Remove(id);
      }
      bool jailed = Game.InCellZone(me.Pos);
      if (jailed && !wasIn) { wasIn = true; if (o.ContainsKey("stop")) break; if (o.ContainsKey("start")) { to = t + to - from; from = t; } }
      if (net >= 0f) { if (g.CageOf(me) == null) boss.TargetId = me.Id; g.Bot = jailed; float at = t; HostInput = () => new PlayerInput { AimAt = boss.Pos, Fire = at < net + 1.2f, Move = at < net ? new V2(-0.42f, 0.1f) : V2.Zero }; }
      Step(host); foreach (var c in others) Step(c);
      hold();
      t += tick; Time.time += tick; Time.unscaledTime += tick;
      if (++ticks % per != 0) continue;
      Time.deltaTime = Time.unscaledDeltaTime = tick * per; Time.frameCount++;
      var foe = g.Enemies.ContainsKey(boss.Id) ? boss : g.Enemies.Values.FirstOrDefault(e => reapers && Game.IsReaper(e.Type)) ?? boss;  // (fused: the Dual Reaper)
      var want = o.ContainsKey("at") ? spotOf(o["at"]) : o.ContainsKey("mid") ? new V2(Game.Width / 2f, low) : foe.Disp * follow + me.Disp * (1f - follow);
      if (!g.BossArenaOn && want.Y > low) want = new V2(want.X, low);
      cam = first || o.ContainsKey("mid") || o.ContainsKey("at") ? want : cam + (want - cam) * Math.Min(1f, tick * per * 2.2f); first = false;
      set("holdT", 0f); set("cursorWantPointer", true); set("camCell", jailed); set("apartCell", jailed); set("camFollow", g.BossArenaOn);
      set("camZoom", jailed ? num("cell", 1f) : zoom > 0f ? zoom : Math.Min(1.3f, 78f / foe.Radius));  // (a big one from further off)
      set("camFocus", jailed ? typeof(ArenaApp).GetMethod("CellViewFocus", f2).Invoke(app, new object[] { me }) : typeof(ArenaApp).GetMethod("HoldInView", f2).Invoke(app, new object[] { cam, lo, hi }));
      if (t < from || o.ContainsKey("start") && !wasIn || n++ % every != 0) { if (every - (n + every - 1) % every <= 6) unseen(frame); }  // (only the last few before one that's kept)
      else GpuRecord(name + "-" + (n - 1).ToString("0000"), true, frame);
      GL.Tris.Clear(); GUI.Log.Clear();
    }
    Console.SetError(err); Console.Error.WriteLine("{0} frames", n);
    Environment.Exit(0); return true;
  }
}
