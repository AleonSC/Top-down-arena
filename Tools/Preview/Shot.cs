using System; using System.IO; using System.Reflection; using System.Threading; using Arena; using UnityEngine;
// Renders one screen to GL triangles and an IMGUI log (shot.sh turns them into a PNG). Main sets up a run and
// runs it; ShotScenes.cs poses it (the environment flags), ShotModes.cs draws the chosen screen.
static partial class Shot {
  // A plain box room for a scene (no checks: the scene's own map).
  static ExpansionRoom? Box(int x, int y, int w, int h, PathId floor = PathId.None) => new ExpansionRoom { X = x, Y = y, W = w, H = h, Kind = floor == PathId.None ? RoomKind.Combat : RoomKind.Floor, Floor = floor };

  // The preview's "now" for made-up saves: fixed, so their dates (and uishots.sh -r compares) don't change.
  public static readonly DateTime Now = new DateTime(2026, 11, 7, 18, 0, 0, DateTimeKind.Utc);
  static void Step(Session s) { s.Poll(); s.Game.FixedStep(1f/60f, s == host && HostInput != null ? HostInput() : new PlayerInput()); s.Game.Update(1f/60f); }
  static Func<PlayerInput> HostInput;  // a scene's own input for you, each step of a live clip (ShotMyDomain.cs)
  static bool heraldOn, eclipseOn;
  static bool devourOn;
  // Two made-up saved runs and a profile in a temp folder, for the menu's Continue list, Records and the lobby.
  static bool savesMade;  // (UIPERF draws a mode again and again: its saves are made once)
  static void PreviewSaves() {
    if (savesMade) return;
    savesMade = true;
    string dir = Path.Combine(Path.GetTempPath(), "arena-preview-saves");
    if (Directory.Exists(dir)) Directory.Delete(dir, true);
    SaveStore.Folder = dir; Profile.Folder = dir; Profile.Reload();
    var a = new RunSave { Id = "a", SavedAt = Shot.Now.AddMinutes(-40), Wave = 23, Score = 18450, RunTime = 2710f, Mods = RunMod.Lucky | RunMod.Frenzy, CurrentPath = PathId.Bazaar, PathFrom = 21, PathTo = 24 };
    a.Seats.Add(new SeatSave { Name = "Anthony", Role = Role.Tank, Kit = Kit.Knight, Weapon = 1, Ability = 2, Level = 17 });
    a.Seats.Add(new SeatSave { Name = "Aleon", Role = Role.Dps, Kit = Kit.Elementalist, Weapon = 0, Ability = 1, Level = 16 });
    var b = new RunSave { Id = "b", SavedAt = Shot.Now.AddDays(-2), Wave = 7, Score = 3120, RunTime = 690f };
    b.Seats.Add(new SeatSave { Name = "Anthony", Role = Role.Healer, Kit = Kit.Ninja, Weapon = 2, Ability = 0, Level = 6 });
    SaveStore.Write(a); SaveStore.Write(b);
    var pr = new Profile { RunsStarted = 14, RunsWon = 1, RunsLost = 9, BestWave = 50, BestScore = 41200, BestEndlessWave = 0, PlayTime = 41000f, Kills = 6812, BossKills = 52, Downs = 37, Revives = 21, DamageDealt = 2.3e6f, HealingDone = 81000f };
    foreach (var t in new[] { EnemyType.Warden, EnemyType.Warden, EnemyType.HiveQueen, EnemyType.ReaperOfDusk, EnemyType.Singularity, EnemyType.Colossus, EnemyType.Duelist, EnemyType.Lich, EnemyType.StormHerald, EnemyType.Devourer, EnemyType.Eclipse }) pr.BossBeaten(t, 10);
    pr.BossGraded(EnemyType.Warden, BossGrade.Flawless); pr.BossGraded(EnemyType.HiveQueen, BossGrade.S); pr.BossGraded(EnemyType.Colossus, BossGrade.A); pr.BossGraded(EnemyType.Lich, BossGrade.B); pr.BossGraded(EnemyType.Eclipse, BossGrade.C);
    pr.RunsAs[Profile.ClassKey(Role.Tank, Kit.Knight)] = 6; pr.RunsAs[Profile.ClassKey(Role.Dps, Kit.Elementalist)] = 3; pr.RunsAs[Profile.ClassKey(Role.Healer, Kit.Ninja)] = 1; pr.WinsAs[Profile.ClassKey(Role.Tank, Kit.Knight)] = 1; pr.RoomsPlayed["Defend"] = 5; pr.RoomsWon["Defend"] = 4; pr.RoomsPlayed["MiniBoss"] = 3; pr.RoomsWon["MiniBoss"] = 2; pr.RoomsPlayed["KillRush"] = 3; pr.RoomsWon["KillRush"] = 3; pr.RoomsPlayed["HoldZones"] = 4; pr.RoomsWon["HoldZones"] = 2; pr.RoomsPlayed["Mirror"] = 2; pr.RoomsWon["Mirror"] = 1;
    // Rank (Rank.cs): rank 8 with a few runs logged, as after the run in the "gameover" preview (RANKUP=1: just ranked up).
    pr.Xp = Rank.XpAt(Environment.GetEnvironmentVariable("RANK") != null ? int.Parse(Environment.GetEnvironmentVariable("RANK")) : 9) + 115; pr.Trail = Environment.GetEnvironmentVariable("TRAIL") ?? "trail-ember"; pr.Frame = Environment.GetEnvironmentVariable("FRAME") ?? ""; pr.NameFx = Environment.GetEnvironmentVariable("NAMEFX") ?? "";  // RANK=40 TRAIL=trail-prism FRAME=frame-storm NAMEFX=name-electric for the cosmetics window
    pr.Recent.Add(new RankLog { Wave = 11, Result = 0, Xp = 810, MultPct = 150, Mods = "Tough Crowd|Nightfall" });
    pr.Recent.Add(new RankLog { Wave = 23, Result = 1, Xp = 3120, MultPct = 175, Mods = "Death Throes|Frenzy|Tough Crowd" });
    pr.Recent.Add(new RankLog { Wave = 14, Result = 0, Xp = 440, MultPct = 100, Mods = "" });
    // Recent runs (RunGraphs.cs): eight made-up runs with curves, newest first, plus the three older log lines above.
    var rng = new System.Random(5);
    string[] modes = { "Endless", "Campaign", "Endless", "Campaign", "Endless", "Campaign", "Endless", "Endless" };
    string[] cls = { "Knight Tank", "Soldier DPS", "Elementalist DPS", "Ninja Healer", "Knight Tank", "Soldier DPS", "Knight Tank", "Ninja Healer" };
    int[] mins = { 21, 14, 15, 9, 18, 12, 7, 16 }, party = { 3, 1, 2, 1, 3, 1, 1, 2 };
    bool[] won = { false, true, false, true, false, false, false, true };
    var older = new System.Collections.Generic.List<RankLog>(pr.Recent);
    pr.Recent.Clear();
    for (int i = 0; i < 8; i++) {
      var tl = new RunTimeline { Id = "2026110" + (8 - i) + "-120000-ab" + i, Mode = modes[i], Class = cls[i], Diff = "Normal", Mods = i % 2 == 0 ? "Tough Crowd" : "", Won = won[i], Wave = 6 + mins[i] / 2 };
      string[] names = { "Anthony", "Mira", "Jonas" };
      for (int pl = 0; pl < party[i]; pl++) tl.PlayerIndex(pl + 1, names[pl], pl == 0);
      var tot = new RunStats[party[i]]; for (int pl = 0; pl < tot.Length; pl++) tot[pl] = new RunStats();
      var hp = new float[party[i]]; for (int pl = 0; pl < hp.Length; pl++) hp[pl] = 100f;
      for (float t = 0f; t <= mins[i] * 60f; t += 10f) {
        float inten = 0.5f + t / (mins[i] * 60f) * 0.9f + 0.25f * (float)Math.Sin(t / 30f);
        var smp = tl.Begin(t, 1 + (int)(t / 70f), t / 70f % 1f > 0.55f && (int)(t / 70f) % 5 == 4);
        for (int pl = 0; pl < tot.Length; pl++) {
          float dmg = (700f + 1200f * inten) * (0.7f + (float)rng.NextDouble() * 0.6f) / (1 + pl * 0.3f);
          float hit = (float)rng.NextDouble() < 0.22f ? 380f * inten : 60f * (float)rng.NextDouble();
          tot[pl].DamageDealt += dmg; tot[pl].DamageTaken += hit; tot[pl].HealingDone += pl == 0 && i == 3 ? 300f : 30f; tot[pl].Kills += (int)(dmg / 150f);
          tot[pl].ShotsFired += 90; tot[pl].ShotsHit += (int)(90 * (0.35f + 0.4f * (float)rng.NextDouble()));
          hp[pl] = Math.Max(4f, Math.Min(100f, hp[pl] - hit / 14f + (float)rng.NextDouble() * 6f + (rng.NextDouble() < 0.08 ? 18f : 0f)));
          if (hp[pl] < 14f && rng.NextDouble() < 0.3) { tot[pl].Downs++; hp[pl] = 60f; }
          tl.Set(smp, pl, tot[pl], hp[pl]);
        }
      }
      tl.Seconds = mins[i] * 60f;
      // Their breakdowns (RunBreakdown.cs: the Damage, Survival and Team tabs).
      EnemyType[] foes = { EnemyType.Grunt, EnemyType.Sniper, EnemyType.Swarmer, EnemyType.Shielder, EnemyType.Mortar, EnemyType.Spinner };
      string[] hurts = { "Sniper", "Grunt (contact)", "The Warden", "Mortar", "Swarmer (contact)", "The Warden (aimed)", "Spinner", "Fire" };
      AbilityId[] casts = { AbilityId.Barrier, AbilityId.ShieldWall, AbilityId.Fortress };
      for (int pl = 0; pl < tot.Length; pl++) {
        var br = new RunBreakdown();
        float d = tot[pl].DamageDealt;
        br.Dealt[0] = d * 0.62f; br.Dealt[1] = d * 0.21f; br.Dealt[2] = i == 3 ? d * 0.12f : 0f; br.Dealt[3] = d - br.Dealt[0] - br.Dealt[1] - br.Dealt[2];
        int left = tot[pl].Kills;
        for (int f = 0; f < foes.Length && left > 0; f++) { int k = f == foes.Length - 1 ? left : Math.Max(1, (int)(left * (0.45f - f * 0.05f))); br.Kills[foes[f]] = Math.Min(left, k); left -= Math.Min(left, k); }
        float tk = tot[pl].DamageTaken;
        for (int h = 0; h < hurts.Length; h++) br.Taken[hurts[h]] = tk * (h == hurts.Length - 1 ? 0.04f : 0.32f / (h + 1));
        for (float ct = 20f; ct < tl.Seconds; ct += 25f + (float)rng.NextDouble() * 40f) br.Casts.Add(new CastMark { T = ct, Id = casts[(int)(ct / 37f) % (ct > tl.Seconds * 0.7f ? 3 : 2)] });
        for (int gy = 0; gy < RunBreakdown.GridH; gy++) for (int gx = 0; gx < RunBreakdown.GridW; gx++) {
          float dx = (gx - 5.5f - pl) / 3f, dy = (gy - 3.5f) / 2.2f;
          br.Grid[gy * RunBreakdown.GridW + gx] = tk * 0.02f * (float)Math.Exp(-(dx * dx + dy * dy)) + (float)rng.NextDouble() * tk * 0.002f;
        }
        tl.Players[pl].Br = br;
      }
      string fileId = RunTimelineStore.Save(tl, 99);
      pr.Recent.Add(new RankLog { Wave = tl.Wave, Result = won[i] ? 1 : 0, Xp = 300 + (int)(tl.Wave * 38), MultPct = 100, Mods = tl.Mods, Class = cls[i], Mode = modes[i], Seconds = tl.Seconds, Dealt = tot[0].DamageDealt, Taken = tot[0].DamageTaken, Heal = tot[0].HealingDone, Players = party[i], File = i == 6 ? "" : fileId });
    }
    pr.Recent.AddRange(older);
    File.WriteAllText(Path.Combine(dir, "profile.txt"), pr.ToText()); Profile.Reload();
  }
  // A few made-up profiles in a temp folder, for the "Who's playing?" screen (ProfilesUi.cs).
  static void PreviewWho() {
    string dir = Path.Combine(Path.GetTempPath(), "arena-preview-who");
    if (Directory.Exists(dir)) Directory.Delete(dir, true);
    ProfileStore.Init(dir, "");
    if (Environment.GetEnvironmentVariable("EMPTY") != null) return;
    var names = Environment.GetEnvironmentVariable("TWO") != null ? new[] { "Anthony", "Sam" } : new[] { "Anthony", "Sam", "Little Bee" };
    if (Environment.GetEnvironmentVariable("SANDREAS") != null) names[names.Length - 1] = "GTA:SA";  // the San Andreas disk easter egg
    if (Environment.GetEnvironmentVariable("DOOM") != null) names[1] = "Doom";  // the Doom disk easter egg
    if (Environment.GetEnvironmentVariable("PAC") != null) names[1] = "Pacman";  // the Pac-Man disk easter egg
    if (Environment.GetEnvironmentVariable("HOLO") != null) names[0] = "Antaleon";  // the hologram disk easter egg
    if (Environment.GetEnvironmentVariable("WIN95") != null) names[2] = "Windows 95";  // the Windows 95 disk easter egg
    if (Environment.GetEnvironmentVariable("MI") != null) names[0] = "Mission Impossible";  // the Mission: Impossible disk easter egg
    int[] ranks = { 14, 6, 3 };
    // MANY=<n>: n profiles (up to 50), for the carousel's count and wrap.
    if (Environment.GetEnvironmentVariable("MANY") != null) {
      string[] pool = { "Anthony", "Little Bee", "Sam", "Aleon", "Rook", "Mira", "Juno", "Kestrel", "Pip", "Nova", "Ash", "Wren", "Bram", "Ivy", "Cato", "Lux", "Odile", "Fenn", "Rue", "Tamsin", "Hugo", "Sable", "Quill", "Zara", "Moss", "Echo", "Vale", "Rhea", "Otto", "Briar", "Indy", "Kai", "Lark", "Nell", "Orrin", "Pax", "Rowan", "Sky", "Teo", "Uma", "Vex", "Wynn", "Xan", "Yara", "Zed", "Ada", "Bo", "Cleo", "Dax", "Elio" };
      names = System.Linq.Enumerable.ToArray(System.Linq.Enumerable.Take(pool, Math.Min(50, int.Parse(Environment.GetEnvironmentVariable("MANY")))));
      ranks = new int[names.Length]; for (int k = 0; k < names.Length; k++) ranks[k] = 1 + (k * 7 + 13) % 28;
    }
    for (int i = 0; i < names.Length; i++) {
      string id = ProfileStore.Create(names[i]);
      new Profile { Name = names[i], Xp = Rank.XpAt(ranks[i]) + 40, RunsWon = ranks[i] / 3, RunsLost = ranks[i] * 2 }.SaveTo(Path.Combine(dir, "profiles", id));
    }
    ProfileStore.SetActive(ProfileStore.List()[0].Id);
  }
  // Shared by Main and the scene and mode code (ShotScenes.cs, ShotModes.cs).
  static string[] args;
  static int wave, players;
  static float seconds;
  static string melee, mode;
  static Kit meleeKit;
  static Session host;
  static System.Collections.Generic.List<Session> others;
  static Player me;
  static ArenaApp app;
  static Action atLast;  // what a scene has left to do right before its picture is drawn
  static BindingFlags f2;
  static Action<string, object> set;
  /// The main menu's bay on page p (MenuMachine.cs BayPage: None, Play, Join, Settings, Wiki); shown: the screen shows it too.
  static void Bay(string p, bool shown = true) {
    var bt = typeof(ArenaApp).GetNestedType("BayPage", BindingFlags.NonPublic);
    set("bayPage", Enum.Parse(bt, p));
    if (shown) set("bayShown", Enum.Parse(bt, p));
  }
  static float launchAt, recallAt, endingAt;
  static readonly System.Collections.Generic.HashSet<int> rodMine = new System.Collections.Generic.HashSet<int>();  // ROD=: the scene's grunts
  static readonly V2 RodHome = new V2(Game.Width / 2f - 300f, Game.Height / 2f + 190f);
  /// The view: the game's own default, the 3D view, where a run shows (VIEW unset; 3d,<tilt> to tip it another way), or VIEW=top: Top-down, and the menus' previews
  /// flat with it. The menus' own modes have no run to show: only their previews follow. FPV= keeps its own.
  static readonly string[] MenuModes = { "lobby", "menu", "records", "cosmetics", "profile", "who", "whotr", "pacman", "celled", "bg", "bosscards", "drafts", "kitgrid", "englook" };
  static void PickView(string mode) {
    if (Environment.GetEnvironmentVariable("VIEW") == null && Environment.GetEnvironmentVariable("FPV") == null && Array.IndexOf(MenuModes, mode) < 0) Environment.SetEnvironmentVariable("VIEW", "3d");
  }
  static void Main(string[] args) {
    if (Array.TrueForAll(new[] { "RELAY", "PERFRUN", "PERFBUILD" }, v => Environment.GetEnvironmentVariable(v) == null)) ArenaApp.ArLightQuads = int.MaxValue;  // (a still: lit at once; the lag tools as the game does)
    if (Environment.GetEnvironmentVariable("LIGHTQUADS") != null) ArenaApp.ArLightQuads = int.Parse(Environment.GetEnvironmentVariable("LIGHTQUADS"));
    if (Environment.GetEnvironmentVariable("RANDOM") == null) Game.SeedForTests(1);  // the same rolls every run, so uishots.sh -r can compare pixels (RANDOM=1: as random as the game)
    Expansion.RoomKitsOn = Environment.GetEnvironmentVariable("ROOMKITS") != null;  // ROOMKITS=1: the retired room kits back on (KITS, KITTOAST and KITSPENT need it)
    PickView(args.Length > 4 ? args[4] : "hud");
    Shot.args = args; wave = int.Parse(args[1]); seconds = float.Parse(args[2]); players = int.Parse(args[3]);
    UnityEngine.Screen.width = 1280; UnityEngine.Screen.height = 720;
    Gl.Batched = false;  // GL immediate mode (GlBatch.cs): the tools call DrawWorld without OnPostRender's Gl.Begin..End, so a batch still open at its end (the first-person frame's near cards, enemy bodies) was never drawn
    if (Environment.GetEnvironmentVariable("CRTHUE") != null) CrtUi.Hue = float.Parse(Environment.GetEnvironmentVariable("CRTHUE"), System.Globalization.CultureInfo.InvariantCulture);  // CRT colour: the shared hue (0..1; -1 the blue)
    melee = Environment.GetEnvironmentVariable("KNIGHT") ?? Environment.GetEnvironmentVariable("NINJA") ?? Environment.GetEnvironmentVariable("BLOOD");
    meleeKit = Environment.GetEnvironmentVariable("NINJA") != null ? Kit.Ninja : Environment.GetEnvironmentVariable("BLOOD") != null ? Kit.Hemomancer : Kit.Knight;
    var rodEnv = Environment.GetEnvironmentVariable("ROD");  // ROD=<seconds since the cast>: you take Lightning Rod (the tank Elementalist's second ultimate) and cast it that long before the shot
    if (!LabShotSetup()) {  // mode lab: a Boss Lab fight instead (ShotBossLab.cs)
      host = new Session { AutoStart = players, StartWave = wave }; host.Game.Bot = true;
      PerfRunSetup();  // PERFRUN=: Quick Play on the Expanding arena (ShotPerf.cs)
      int port0 = new System.Random().Next(500), tries = 0;  // (the next free port on: tools started together roll the same one, and the second had no game)
      while (!host.Host(7990 + (port0 + tries) % 500, "Anthony", Role.Tank, melee != null ? int.Parse(melee) : 0, 0, melee != null ? meleeKit : Kit.Elementalist, 0, (rodEnv != null && melee == null) || Environment.GetEnvironmentVariable("DOGMA") != null ? 1 : 0) && ++tries < 500) { }  // (DOGMA=: Dragon's Dogma, key 1 of the Tank Ninja's Ultimate row)
      others = new System.Collections.Generic.List<Session>();
      string[] names = { "Aleon", "Sam" }; Role[] roles = { Role.Dps, Role.Healer }; Kit[] kits = melee != null ? new[] { meleeKit, meleeKit } : new[] { Kit.Soldier, Kit.Summoner };
      for (int i = 1; i < players; i++) { var c = new Session(); c.Game.Bot = true; c.Join("127.0.0.1", host.Port, names[i-1], roles[i-1], 0, 0, kits[i-1]); others.Add(c); }
      if (Environment.GetEnvironmentVariable("CAMPAIGNRUN") != null) host.Mode = GameMode.Campaign;  // CAMPAIGNRUN=1: a Campaign, not Quick Play; SKIPBOSS=<s>[,bot] with it: F1's SKIP TO BOSS that long before the shot (bot: the picks taken)
      if (Environment.GetEnvironmentVariable("CELLEDMODE") != null) host.Mode = GameMode.CellEditor;  // CELLEDMODE=1: the Cell Editor mode's map (CellEditorMode.cs); CELLEDAT=x,y where you stand, CAMAT/ZOOM to look
      if (players == 1) host.StartMatch();
      for (int i = 0; i < 600 && !host.Game.Running; i++) { Step(host); foreach (var c in others) Step(c); Thread.Sleep(2); }
      // Some upgrades so the bars have content.
    }
    string cedRooms = Environment.GetEnvironmentVariable("CELLEDROOMS");  // CELLEDROOMS=pick:x:y,... (with CELLEDMODE=1): rooms spawned on the blank canvas (catalog number, lattice cell)
    if (cedRooms != null) foreach (var cr in cedRooms.Split(',')) { var q = Array.ConvertAll(cr.Split(':'), int.Parse); host.Game.CellEdSpawn(q[0], q[1], q[2]); }
    string cedAt = Environment.GetEnvironmentVariable("CELLEDAT");
    if (cedAt != null) { var ca = Array.ConvertAll(cedAt.Split(','), int.Parse); foreach (var pl in host.Game.Players.Values) pl.Pos = pl.Disp = new V2(ca[0], ca[1]); }
    for (int f = 0; f < seconds * 60; f++) {
      Step(host); foreach (var c in others) Step(c); if (f % 4 == 0) Thread.Sleep(1);
      LabShotWatch();  // (ShotBossLab.cs)
      var skipEnv = (Environment.GetEnvironmentVariable("SKIPBOSS") ?? "").Split(',');
      if (skipEnv[0] != "" && f == Math.Max(0, (int)((seconds - float.Parse(skipEnv[0])) * 60))) { host.Game.Bot = skipEnv.Length > 1; host.Game.DevSkipToBoss(); }
      foreach (var p in host.Game.Players.Values) { p.InvulnT = 1f; }
      var rainEnv = Environment.GetEnvironmentVariable("RAIN");  // RAIN=<seconds since the cast>: a Bullet Rain zone in the middle of the arena
      if (rainEnv != null && f == Math.Max(0, (int)((seconds - float.Parse(rainEnv)) * 60)) && host.Game.Players.ContainsKey(1))
        typeof(Game).GetMethod("AddZone", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(host.Game, new object[] { ZoneKind.BulletRain, host.Game.Players[1], new V2(800f, 450f), Game.BulletRainRadius, 6f });
      if (rodEnv != null && f > 60) foreach (var p in host.Game.Players.Values) { p.InvulnT = 0f; p.Hp = Math.Max(p.Hp, p.MaxHp * 0.6f); }  // ROD=: the hits land, for the grey numbers
      if (rodEnv != null && f == Math.Max(0, (int)((seconds - float.Parse(rodEnv)) * 60)) && host.Game.Players.ContainsKey(1))
      {
        host.Game.Bot = false;  // (it stands still from here: no 1st ability or fire hiding the charge)
        foreach (var bp in host.Game.Players.Values) { bp.AegisT = 0f; bp.BarrierT = 0f; }
        // A clean stage: the tank in the middle, five grunts in an arc ahead of it (caged: they only shoot when this scene says).
        host.Game.Enemies.Clear(); host.Game.Bullets.Clear(); rodMine.Clear();
        var rsp = typeof(Game).GetMethod("SpawnEnemyAt", BindingFlags.NonPublic | BindingFlags.Instance);
        for (int k = 0; k < 5; k++)
        {
          var re = (Enemy)rsp.Invoke(host.Game, new object[] { k == 2 ? EnemyType.Brute : EnemyType.Grunt, RodHome + V2.FromAngle(-MathX.Pi / 2f + (k - 2) * 0.38f) * (k % 2 == 0 ? 250f : 200f), 0f, 0, false });
          re.SpawnT = 0f; re.Hp = re.MaxHp = 1e5f; re.CageT = 999f; rodMine.Add(re.Id);
        }
        typeof(Game).GetMethod("Ultimate", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(host.Game, new object[] { host.Game.Players[1], host.Game.Players[1].Slots[Upgrades.UltSlot].Id, host.Game.Players[1].Pos });
      }
      if (rodEnv != null && rodMine.Count > 0)
      {
        foreach (var id in new System.Collections.Generic.List<int>(host.Game.Enemies.Keys)) if (!rodMine.Contains(id)) host.Game.Enemies.Remove(id);
        foreach (var bp in host.Game.Players.Values) { bp.Pos = bp.Disp = RodHome; bp.Aim = -MathX.Pi / 2f; }
      }
      // While the charge is up, the nearest enemies take turns landing a shot on you every 0.3 s (the last 0.07 s before the shot), so bolts are falling.
      if (rodEnv != null && host.Game.Players.ContainsKey(1) && host.Game.Players[1].RodT > 0f && ((int)(seconds * 60) - f - 4) % 18 == 0)
      {
        var rme = host.Game.Players[1];
        var near = new System.Collections.Generic.List<Enemy>(host.Game.Enemies.Values);
        near.RemoveAll(e => host.Game.IsSpawning(e) || e.Pos.DistanceTo(rme.Pos) > 700f);
        near.Sort((x, y) => x.Pos.DistanceSq(rme.Pos).CompareTo(y.Pos.DistanceSq(rme.Pos)));
        if (near.Count > 0)
        {
          var shooter = near[(f / 18) % near.Count];
          var gf = BindingFlags.NonPublic | BindingFlags.Instance;
          typeof(Game).GetField("actingEnemy", gf).SetValue(host.Game, shooter);
          V2 dir = (rme.Pos - shooter.Pos).Normalized();
          typeof(Game).GetMethod("SpawnBullet", gf).Invoke(host.Game, new object[] { Defs.SmallShot, rme.Pos - dir * 6f, dir * 300f, 0f, 2f, Defs.BulletDamage(Defs.SmallShot), 0, false, 0f });
          typeof(Game).GetField("actingEnemy", gf).SetValue(host.Game, null);
        }
      }
      if (Environment.GetEnvironmentVariable("PARRY") != null && f == (int)(seconds * 60) - 50) { host.Game.HoldParry = true; host.Game.Bot = false; }
      if (Environment.GetEnvironmentVariable("PARRY") != null && f > (int)(seconds * 60) - 60) foreach (var e in host.Game.Enemies.Values) if (e.Type == EnemyType.Warden) { host.Game.Players[1].Pos = e.Pos + new V2(-60f, 180f); host.Game.Players[1].Aim = (e.Pos - host.Game.Players[1].Pos).Angle; }
      // ECLIPSESOLO=1: the Eclipse alone in the middle from the first frame (everything else cleared each frame), for its
      // look; with ECLIPSE=<health> ECLIPSETURN=<turn> below. ECLIPSEPOS=x,y pins it there.
      if (Environment.GetEnvironmentVariable("ECLIPSESOLO") != null)
      {
        var eg = host.Game;
        bool has = false;
        foreach (var id in new System.Collections.Generic.List<int>(eg.Enemies.Keys)) { if (eg.Enemies[id].Type == EnemyType.Eclipse) has = true; else eg.Enemies.Remove(id); }
        if (!has)
        {
          var esp = typeof(Game).GetMethod("SpawnEnemyAt", BindingFlags.NonPublic | BindingFlags.Instance);
          var ee = (Enemy)esp.Invoke(eg, new object[] { EnemyType.Eclipse, new V2(Game.Width / 2f, Game.Height / 2f), 0f, 0, false });
          ee.SpawnT = 0f; ee.Spawning = false; ee.Disp = ee.Pos;
        }
        eg.Bot = false;  // you stand below it, not shooting
        foreach (var pl in eg.Players.Values) { pl.Pos = pl.Disp = new V2(Game.Width / 2f + 60f, Game.Height / 2f + 230f); pl.Aim = -MathX.Pi / 2f; }
        foreach (var bid in new System.Collections.Generic.List<int>(eg.Bullets.Keys)) if (eg.Bullets[bid].Owner != 0 || Environment.GetEnvironmentVariable("ECLIPSECLEAR") != null) eg.Bullets.Remove(bid);  // ECLIPSECLEAR=1: its shots too
        var epin = Environment.GetEnvironmentVariable("ECLIPSEPOS");
        if (epin != null) foreach (var e in eg.Enemies.Values) { var xy = epin.Split(','); e.Pos = e.Disp = new V2(float.Parse(xy[0]), float.Parse(xy[1])); }
      }
      // SING=<health fraction>: hold the Singularity there (so the shot lands in that phase); SINGTURN=<turn> skips its
      // turns until that one (Pull, Collapse, Lasers, Cage, Slingshot, TwinLasers, Hawking, WhiteHole, Split, Last).
      if (Environment.GetEnvironmentVariable("SING") != null) foreach (var e in host.Game.Enemies.Values) if (e.Type == EnemyType.Singularity)
      {
        e.Hp = e.MaxHp * float.Parse(Environment.GetEnvironmentVariable("SING"));
        var want = Environment.GetEnvironmentVariable("SINGTURN");
        if (want != null && e.Sing != null && e.Sing.TransT <= 0f && e.Sing.Turn.ToString() != want && f < (int)(seconds * 60) - 60) e.Sing.TurnT = 999f;
      }
      // HERALD=<health fraction>: hold the Storm Herald there; HERALDTURN=<turn> starts that turn HERALDT seconds (default
      // 2.5) before the shot (Strikes, Rods, Thunderclap, Crosswind, BallLightning, Downburst, StormFront, StrikeRain, RodCage, Eye).
      if (Environment.GetEnvironmentVariable("HERALD") != null) foreach (var e in host.Game.Enemies.Values) if (e.Type == EnemyType.StormHerald)
      {
        e.Hp = e.MaxHp * float.Parse(Environment.GetEnvironmentVariable("HERALD"));
        var want = Environment.GetEnvironmentVariable("HERALDTURN");
        int from = (int)(seconds * 60) - (int)(60 * float.Parse(Environment.GetEnvironmentVariable("HERALDT") ?? "2.5"));
        if (want != null && e.Herald != null && e.Herald.TransT <= 0f && !heraldOn && f >= from - 10)
        {
          if (e.Herald.Turn.ToString() == want && f >= from) heraldOn = true;
          else e.Herald.TurnT = 999f;
        }
      }
      // ECLIPSE=<health fraction>: hold the Eclipse there; ECLIPSETURN=<turn> starts that turn ECLIPSET seconds (default 2.5)
      // before the shot (Spiral, CoronaRings, Flares, LunarWake, Flash, Gravity, Crescents, ClosingUmbra, DarkSpiral,
      // EchoColossus, EchoLich, EchoHerald, EchoSingularity, FranticSpiral, ShadowNova, SolarStorm, Totality).
      if (Environment.GetEnvironmentVariable("ECLIPSE") != null) foreach (var e in host.Game.Enemies.Values) if (e.Type == EnemyType.Eclipse)
      {
        e.Hp = e.MaxHp * float.Parse(Environment.GetEnvironmentVariable("ECLIPSE"));
        var want = Environment.GetEnvironmentVariable("ECLIPSETURN");
        int from = (int)(seconds * 60) - (int)(60 * float.Parse(Environment.GetEnvironmentVariable("ECLIPSET") ?? "2.5"));
        if (want != null && e.Eclipse != null && e.Eclipse.TransT <= 0f && !eclipseOn && f >= from - 10)
        {
          if (e.Eclipse.Turn.ToString() == want && f >= from) eclipseOn = true;
          else e.Eclipse.TurnT = 999f;
        }
      }
      // DUEL=<health fraction>: hold the Duelist there; DUELTURN=<turn> skips its turns until that one
      // (Volleys, Lunge, Guard, Blink, Masquerade, Crossing, LungeChain, Salute, Flurry, Flourish).
      if (Environment.GetEnvironmentVariable("DUEL") != null) foreach (var e in host.Game.Enemies.Values) if (e.Type == EnemyType.Duelist)
      {
        e.Hp = e.MaxHp * float.Parse(Environment.GetEnvironmentVariable("DUEL"));
        var want = Environment.GetEnvironmentVariable("DUELTURN");
        if (want != null && e.Duel != null && e.Duel.TransT <= 0f && e.Duel.Turn.ToString() != want && e.Duel.Dash == DuelDash.None && e.Duel.SaluteT <= 0f && f < (int)(seconds * 60) - 90) e.Duel.TurnT = 999f;
      }
      // COL=<health fraction>: hold the Colossus there (so the shot lands in that phase); COLTURN=<turn> skips its turns
      // until that one (Stomps, Boulders, Fissures, Charge, Rockslide, Aftershocks, LavaStomps, Meteors, CaveIn, Last).
      if (Environment.GetEnvironmentVariable("COL") != null) foreach (var e in host.Game.Enemies.Values) if (e.Type == EnemyType.Colossus)
      {
        e.Hp = e.MaxHp * float.Parse(Environment.GetEnvironmentVariable("COL"));
        var want = Environment.GetEnvironmentVariable("COLTURN");
        if (want != null && e.Colossus != null && e.Colossus.TransT <= 0f && e.Colossus.Turn.ToString() != want && f < (int)(seconds * 60) - 60) e.Colossus.TurnT = 999f;
      }
      // DEVOUR=<health fraction>: hold the Devourer there; DEVOURTURN=<turn> starts that turn DEVOURT seconds (default
      // 2.5) before the shot (Spiral, Snap, Hungry, Inhale, Bile, Burrow, Frenzy, Jaws, Vomit, LastMeal).
      if (Environment.GetEnvironmentVariable("DEVOUR") != null) foreach (var e in host.Game.Enemies.Values) if (e.Type == EnemyType.Devourer)
      {
        e.Hp = e.MaxHp * float.Parse(Environment.GetEnvironmentVariable("DEVOUR"));
        var want = Environment.GetEnvironmentVariable("DEVOURTURN");
        int from = (int)(seconds * 60) - (int)(60 * float.Parse(Environment.GetEnvironmentVariable("DEVOURT") ?? "2.5"));
        if (want != null && e.Devour != null && e.Devour.TransT <= 0f && !devourOn && f >= from - 10)
        {
          if (e.Devour.Turn.ToString() == want) devourOn = true;
          else { e.Devour.Lunging = false; e.Devour.BurrowT = 0f; e.Devour.InhaleT = 0f; e.Devour.TurnT = 999f; }  // skip it, busy or not
        }
      }
      // WARDEN=<health fraction>: hold the Warden at that health, so the shot lands in that phase.
      if (Environment.GetEnvironmentVariable("WARDEN") != null) foreach (var e in host.Game.Enemies.Values) if (e.Type == EnemyType.Warden) e.Hp = (e.MaxHp * float.Parse(Environment.GetEnvironmentVariable("WARDEN")));
      // REAPERS=<health fraction>: the same for the Twin Reapers (or the Dual Reaper).
      if (Environment.GetEnvironmentVariable("REAPERS") != null) foreach (var e in host.Game.Enemies.Values) if (Game.IsReaper(e.Type) && !host.Game.IsSpawning(e)) e.Hp = e.MaxHp * float.Parse(Environment.GetEnvironmentVariable("REAPERS"));
      // QUEEN=<health fraction>: the same for the Hive Queen.
      if (Environment.GetEnvironmentVariable("QUEEN") != null) foreach (var e in host.Game.Enemies.Values) if (e.Type == EnemyType.HiveQueen) e.Hp = (e.MaxHp * float.Parse(Environment.GetEnvironmentVariable("QUEEN")));
      // LICH=<health fraction> (and LICHTURN=<turn name>): hold the Lich in a phase, skipping to that turn.
      if (Environment.GetEnvironmentVariable("LICH") != null) foreach (var e in host.Game.Enemies.Values) if (e.Type == EnemyType.Lich && !host.Game.IsSpawning(e))
      {
        e.Hp = e.MaxHp * float.Parse(Environment.GetEnvironmentVariable("LICH"));
        var want = Environment.GetEnvironmentVariable("LICHTURN");
        if (want != null && e.Lich != null && e.Lich.TransT <= 0f && e.Lich.Turn.ToString() != want && f < (int)(seconds * 60) - 90) e.Lich.TurnT = 999f;
      }
    }
    if (host.Game.Reapers != null) { var R = host.Game.Reapers; Console.WriteLine("reapers stage {0} turn {1} turnT {2:0.0} trans {3} {4:0.0} suck {5:0.0} trapped {6} holes {7}", R.Stage, R.Turn, R.TurnT, R.Trans, R.TransT, R.Suck, R.Trapped, R.Holes.Count); }
    // DEVOURAT=x,y[,deg]: pin the Devourer there, facing deg (default 90: down), for a close look at its body, with no shots about (use with ZOOM and CAMAT on the same spot).
    if (Environment.GetEnvironmentVariable("DEVOURAT") != null) { var da = Environment.GetEnvironmentVariable("DEVOURAT").Split(','); foreach (var e in host.Game.Enemies.Values) if (e.Type == EnemyType.Devourer) { e.Pos = new V2(float.Parse(da[0]), float.Parse(da[1])); e.Disp = e.Pos; e.Facing = (da.Length > 2 ? float.Parse(da[2]) : 90f) * MathX.Pi / 180f; } host.Game.Bullets.Clear(); }
    // REDWARN=<EnemyType>,<age 0-0.3>: that boss 260 px above you with a warned red volley of three lanes aimed down, that long into the warning (RedVolleyLook.cs).
    if (Environment.GetEnvironmentVariable("REDWARN") != null) { var rw = Environment.GetEnvironmentVariable("REDWARN").Split(','); var rb = (Enemy)typeof(Game).GetMethod("SpawnEnemyAt", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(host.Game, new object[] { (EnemyType)Enum.Parse(typeof(EnemyType), rw[0]), System.Linq.Enumerable.First(host.Game.Players.Values).Pos + new V2(0f, -260f), 0f, 0, false }); rb.SpawnT = 0f; rb.Disp = rb.Pos; host.Game.Bullets.Clear(); for (int ri = -1; ri <= 1; ri++) host.Game.Effects.Add(new Effect { Kind = FxKind.RedWarn, Pos = rb.Pos, Pos2 = rb.Pos + V2.FromAngle(MathX.Pi / 2f + ri * 0.15f) * Game.RedWarnLength, Color = new Rgba(1f, 0.15f, 0.12f), Radius = rb.Id, T = float.Parse(rw[1], System.Globalization.CultureInfo.InvariantCulture), Dur = Game.RedWarnTime }); }
    // LICHAT=x,y: pin the Lich there for a close look at its body (LichBodyLook.cs; use with ZOOM and CAMAT on the same spot).
    // LICHPRISON=<s since it began to rise>: one bone prison at (640, 560), its gap facing down, no shots (LichBodyLook.cs; use with LICH=0.5 CAMAT=640,560).
    if (Environment.GetEnvironmentVariable("LICHPRISON") != null) foreach (var e in host.Game.Enemies.Values) if (e.Type == EnemyType.Lich && e.Lich != null) { e.Lich.Prisons.Clear(); e.Lich.Prisons.Add(new BonePrison { Center = new V2(640f, 560f), Gap = MathX.Pi / 2f, T = float.Parse(Environment.GetEnvironmentVariable("LICHPRISON")) }); host.Game.Bullets.Clear(); }
    if (Environment.GetEnvironmentVariable("LICHAT") != null) { var la = Environment.GetEnvironmentVariable("LICHAT").Split(','); foreach (var e in host.Game.Enemies.Values) if (e.Type == EnemyType.Lich) { e.Pos = new V2(float.Parse(la[0]), float.Parse(la[1])); e.Disp = e.Pos; } }
    foreach (var e in host.Game.Enemies.Values) if (e.Type == EnemyType.Lich) Console.WriteLine("lich stage {0} turn {1} turnT {2:0.0} prisons {3} spirits {4} sweep {5}", e.Lich?.Stage, e.Lich?.Turn, e.Lich?.TurnT, e.Lich?.Prisons.Count, e.Lich?.Spirits.Count, e.Lich?.SweepOn);
    foreach (var e in host.Game.Enemies.Values) if (e.Type == EnemyType.HiveQueen) Console.WriteLine("queen stage {0} turn {1} turnT {2:0.0} trans {3:0.0} cells {4} cloud {5}", e.Queen?.Stage, e.Queen?.Turn, e.Queen?.TurnT, e.Queen?.TransT, e.Queen?.Cells.Count, e.Queen?.CloudOn);
    // MECH=Easy|Normal|Hard|Nightmare: the run's mechanics tier (Docs/DifficultyTiers.md; e.g. the Warden's bar has no Last Stand cell on Easy).
    if (Environment.GetEnvironmentVariable("MECH") != null) host.Game.Diff.Set(DiffKnob.Mechanics, (float)(MechTier)Enum.Parse(typeof(MechTier), Environment.GetEnvironmentVariable("MECH")));
    // WARDENSET=exposed|stun|fan: the Warden blinded by its own light (the light on it), stunned, or warning of a fan volley.
    var wset = Environment.GetEnvironmentVariable("WARDENSET");
    if (wset != null) foreach (var e in host.Game.Enemies.Values) if (e.Type == EnemyType.Warden && e.Warden != null)
    {
      var ww = e.Warden;
      if (wset == "exposed") { ww.Turn = WardenTurn.Light; ww.LightMode = WardenLight.Follow; ww.Light = ww.LightDisp = e.Pos + new V2(20f, 10f); ww.ExposedT = 2.2f; }
      if (wset == "stun") ww.StunT = 1f;
      if (wset == "fan") { ww.Turn = WardenTurn.Fan; ww.FanWarn = 0.08f; ww.FanAim = (host.Game.Players[1].Pos - e.Pos).Angle; }
    }
    // GATEHOLD=1: every Warden gate on screen is caught in its stop just inside the arena (doors flashing).
    if (Environment.GetEnvironmentVariable("GATEHOLD") != null) foreach (var e in host.Game.Enemies.Values) if (e.Type == EnemyType.Warden && e.Warden != null)
      foreach (var gt in e.Warden.Gates) { gt.Warn = -(Game.GateHoldIn / Game.GateSpeed + 0.1f); gt.Front = (gt.Dir > 0f ? 6f : Game.Height - 6f) + gt.Dir * Game.GateHoldIn; }
    foreach (var e in host.Game.Enemies.Values) if (e.Type == EnemyType.Warden) Console.WriteLine("warden stage {0} turn {1} turnT {2:0.0} trans {3:0.0} light {4} gates {5} pos {6:0},{7:0}", e.Warden?.Stage, e.Warden?.Turn, e.Warden?.TurnT, e.Warden?.TransT, e.Warden?.LightMode, e.Warden?.Gates.Count, e.Pos.X, e.Pos.Y);
    me = host.Game.Players[1]; if (Environment.GetEnvironmentVariable("PARRY") == null) me.Hp = me.MaxHp * 0.62f; me.ShieldHp = 40f; me.Xp = Defs.XpToNext(me.Level) * 0.4f;
    me.Slots[1].Charges = 0; me.Slots[1].Timer = 4.2f;
    PlayerScenes();
    app = new ArenaApp();
    if (Environment.GetEnvironmentVariable("VIEW") == "top") { typeof(ArenaApp).GetField("viewLoaded", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(app, true); typeof(ArenaApp).GetField("viewWant", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(app, ViewMode.TopDown); }
    if ((Environment.GetEnvironmentVariable("VIEW") ?? "").StartsWith("3d")) typeof(ArenaApp).GetField("viewNow", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(app, ViewMode.ThreeD);  // (the scenes' own warm-up frames too: a gun's shots leave its 3D barrel, GunMuzzle.cs)
    f2 = BindingFlags.NonPublic | BindingFlags.Instance;
    if (laneSincePending.Count > 0) {  // GUARD=3: the lungers' wind-up clocks (ShotScenes.cs)
      var lane = (System.Collections.Generic.Dictionary<int, float>)typeof(ArenaApp).GetField("laneSince", f2).GetValue(app);
      foreach (var kv in laneSincePending) lane[kv.Key] = kv.Value;
    }
    if (Environment.GetEnvironmentVariable("LIVESUSED") != null) { host.Game.Quick = false; host.Game.LivesUsed = int.Parse(Environment.GetEnvironmentVariable("LIVESUSED")); }  // the lives on the HUD (a Campaign run)
    if (Environment.GetEnvironmentVariable("DEVSPAWNER") != null)  // dev spawners (DevSpawnerLook.cs): a Grunt one 2 of 5 alive and filling, an elite one full; DEVSPAWNERAT=x,y moves the first
    {
      var sp = host.Game.DevSpawners;
      int a1 = host.Game.DevPlaceSpawner(1, EnemyType.Grunt, 2f, 5, false), a2 = host.Game.DevPlaceSpawner(1, EnemyType.Sniper, 4f, 3, true);
      var at = (Environment.GetEnvironmentVariable("DEVSPAWNERAT") ?? (me.Pos.X + 220f) + "," + (me.Pos.Y - 120f)).Split(',');
      sp[a1].Pos = new V2(float.Parse(at[0]), float.Parse(at[1])); sp[a1].T = 0.7f; sp[a1].Alive = 2;
      sp[a2].Pos = sp[a1].Pos + new V2(170f, 40f); sp[a2].Alive = 3;
    }
    if (Environment.GetEnvironmentVariable("HANGOUTPADS") != null)  // the Hangout's spawners (HangoutSpawnerLook.cs): three on, you standing on the top-left one (its tag)
    {
      host.Game.HangoutOn = true;
      typeof(Game).GetMethod("ResetSpawners", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(host.Game, null);
      host.Game.Enemies.Clear(); host.Game.Bullets.Clear();
      foreach (int k in new[] { 0, 3, 9 }) host.Game.Spawners[k].On = true;
      me.Pos = me.Disp = host.Game.Spawners[0].Pos + new V2(0f, 10f);
    }
    if (Environment.GetEnvironmentVariable("GOLD") != null) me.Vectors = int.Parse(Environment.GetEnvironmentVariable("GOLD"));  // the Bazaar's gold on the HUD
    set = (n, v) => typeof(ArenaApp).GetField(n, f2).SetValue(app, v);
    // LICHSHED=<0-1>: the Lich that far through shedding its cloak as the Final Rite starts (LichBodyLook.cs; use with LICH=0.05).
    if (Environment.GetEnvironmentVariable("LICHSHED") != null) set("lichShedForce", float.Parse(Environment.GetEnvironmentVariable("LICHSHED")));
    if (Environment.GetEnvironmentVariable("RANDOM") == null) set("juiceRng", new System.Random(1));  // (Juice.cs rolls its own)
    set("session", host); set("game", host.Game); set("scale", 1f); set("drawScale", 1280f / Game.Width);
    LabShotApp();  // mode lab (ShotBossLab.cs)
    if (Environment.GetEnvironmentVariable("FXOFF") != null) set("fxOn", false);
    if (Environment.GetEnvironmentVariable("LIGHTS") == "0") set("lightsOn", false);  // LIGHTS=0: Dynamic lighting off (LightingLook.cs)
    if (Environment.GetEnvironmentVariable("LIGHTSOFT") != null) set("lightsSoft", Environment.GetEnvironmentVariable("LIGHTSOFT") == "1");  // LIGHTSOFT=0|1: hard or soft shadow edges
    if (Environment.GetEnvironmentVariable("FLOORDIM") != null) set("floorDim", int.Parse(Environment.GetEnvironmentVariable("FLOORDIM")));  // FLOORDIM=0-2: the floor dim under the lights
    if (Environment.GetEnvironmentVariable("UTIME") != null) Time.unscaledTime = float.Parse(Environment.GetEnvironmentVariable("UTIME"), System.Globalization.CultureInfo.InvariantCulture);  // UTIME=7.3: the UI clock (animated looks: frames, name effects)  // FXOFF=1: Visual effects off (the plain looks)
    ArenaScenes();
    GrappleSwingScene();  // SWING=<s> [SWINGREL=<s>] (ShotGrappleSwing.cs, a mockup; after ArenaScenes, which puts you back)
    WolfPoses();  // WOLFPACK=lineup: each wolf's stride and bite (ShotWolfPack.cs)
    GadgetsWheelScene();  // GADGETS=wheel (ShotGadgets.cs)
    VectorGainScene();  // VECGAIN=<s since> [VECGAINN=10] (ShotScenes.cs)
    EngineerScene();  // ENGINEER=strider|pylon|breach [ENGT=<s>] (ShotEngineer.cs)
    CellDoorScene();  // TKDOORS=1 (ShotCellDoor.cs)
    DevPathsScene();  // DEVPATHS=<hub plan> [DEVPATHST=<s>] (ShotDevPaths.cs)
    ArcanistScene();  // ARCANIST=tank|healer|dps (ShotArcanist.cs)
    ColossusSheetScene();  // COLSHEET=1 COLLOOK=0-3 (ShotColossusLook.cs)
    // WARDENTRANS=<to 1-3>,<s into the change>: the Warden's 5 s phase change (1 Lockdown, 2 Riot, 3 Last Stand) in the middle,
    // two players nearby (WardenBodyLook.cs WardenShiftPose). A negative time: in that phase, not changing. WARDENHP=<health>[,<armor>]
    // sets its health (and last-stand armor) fractions, for the Cell Blocks bar (HudBossBars.cs). Use with KNIGHT=1 ZOOM=2.6 CAMAT=800,470 shot.sh x hud 3 1 1.
    var wtr = Environment.GetEnvironmentVariable("WARDENTRANS");
    if (wtr != null)
    {
      host.Game.Enemies.Clear(); host.Game.Bullets.Clear();
      var wspT = typeof(Game).GetMethod("SpawnEnemyAt", BindingFlags.NonPublic | BindingFlags.Instance);
      var parts = wtr.Split(',');
      int to = int.Parse(parts[0]); float into = float.Parse(parts[1], System.Globalization.CultureInfo.InvariantCulture);
      var at = new V2(Game.Width / 2f, Game.Height / 2f);
      var we = (Enemy)wspT.Invoke(host.Game, new object[] { EnemyType.Warden, at, 0f, 0, false });
      we.Spawning = false; we.SpawnT = 0f; we.Disp = we.Pos = at; we.Facing = MathX.Pi / 2f;
      we.Hp = we.MaxHp * (to == 1 ? 0.645f : to == 2 ? 0.295f : 0.095f);
      we.Warden = into < 0f ? new WardenState { Stage = (WardenStage)to, Turn = WardenTurn.Rest }
        : new WardenState { Stage = (WardenStage)(to - 1), TransTo = (WardenStage)to, TransT = Math.Max(0.001f, Game.WardenTransTime - into) };
      if (Environment.GetEnvironmentVariable("WARDENCAGE") != null) {  // WARDENCAGE=1 (with WARDENTRANS=1,-1): his cages (WardenCageLook.cs): one with you in it, a shadow standing still, one falling
        var pp = host.Game.Players[1]; pp.Pos = pp.Disp = at + new V2(0f, 170f);
        we.Warden.Turn = WardenTurn.Cage; we.Warden.TurnT = 5f;
        we.Warden.Cages.Add(new WardenCage { Pos = pp.Pos + new V2(6f, 0f), T = 2.6f, Left = 2.7f, Prisoner = 1 });
        we.Warden.Cages.Add(new WardenCage { Pos = pp.Pos + new V2(200f, 0f), T = Game.CageWarn - 0.5f }); we.Warden.Cages.Add(new WardenCage { Pos = pp.Pos + new V2(-200f, 0f), T = Game.CageWarn - 0.07f });
      }
      var whp = Environment.GetEnvironmentVariable("WARDENHP");  // WARDENHP=<health fraction>[,<armor fraction>]
      if (whp != null) { var hp = whp.Split(','); we.Hp = we.MaxHp * float.Parse(hp[0], System.Globalization.CultureInfo.InvariantCulture);
        if (hp.Length > 1) { we.Warden.ArmorMax = we.MaxHp * Game.WardenArmorFrac; we.Warden.Armor = we.Warden.ArmorMax * float.Parse(hp[1], System.Globalization.CultureInfo.InvariantCulture); } }
      int pk2 = 0; foreach (var wp in host.Game.Players.Values) { wp.Pos = wp.Disp = new V2(Game.Width / 2f + (pk2++ == 0 ? -150f : 150f), Game.Height / 2f + 190f); wp.Aim = -MathX.Pi / 2f; }
    }
    // WARDENSHEET=all: fifteen Wardens in a grid, one per pose (WardenBodyLook.cs), left to right, top to bottom: walking, fan (just fired),
    // fan (racking), spiral, radio, exposed, cross (baton slam), cross (dash), gas throw, riot shield, charge wind-up, charging, armoring up,
    // last stand, stunned. Use with NINJA=0 ZOOM=0.75 shot.sh x hud 3 1 1. WARDENSHEET=<1-15>: only that pose, in the middle (ZOOM=3).
    if (Environment.GetEnvironmentVariable("WARDENSHEET") != null)
    {
      host.Game.Enemies.Clear(); host.Game.Bullets.Clear();
      var wsp2 = typeof(Game).GetMethod("SpawnEnemyAt", BindingFlags.NonPublic | BindingFlags.Instance);
      Action<WardenState, Enemy>[] sets = {
        (w, e) => { w.Turn = WardenTurn.Rest; },
        (w, e) => { w.Turn = WardenTurn.Fan; w.TurnT = 0.67f; },
        (w, e) => { w.Turn = WardenTurn.Fan; w.TurnT = 0.5f; w.FanWarn = 0.17f; w.FanAim = e.Facing; },
        (w, e) => { w.Turn = WardenTurn.Spiral; w.TurnT = 1.1f; },
        (w, e) => { w.Turn = WardenTurn.Light; w.LightMode = WardenLight.Follow; w.LightT = 0.5f; w.TurnT = 0.5f; },
        (w, e) => { w.Turn = WardenTurn.Light; w.LightMode = WardenLight.Follow; w.LightT = 5f; w.ExposedT = 2f; w.LightDisp = w.Light = e.Pos + new V2(40f, -30f); },
        (w, e) => { w.Turn = WardenTurn.Cross; w.TurnT = 4.22f; },
        (w, e) => { w.Turn = WardenTurn.Cross; w.TurnT = 3.4f; w.Dashing = true; },
        (w, e) => { w.Turn = WardenTurn.Gas; w.Stage = WardenStage.Lockdown; w.TurnT = 4.12f; },
        (w, e) => { w.Turn = WardenTurn.Rioters; w.Stage = WardenStage.Riot; w.TurnT = 2f; w.RiotShield = w.RiotShieldMax = 100f; w.Aux = e.Facing; },
        (w, e) => { w.Turn = WardenTurn.Charge; w.Stage = WardenStage.Riot; w.TurnT = 0.6f; w.Aux = e.Facing; },
        (w, e) => { w.Turn = WardenTurn.Charge; w.Stage = WardenStage.Riot; w.TurnT = 1.3f; w.Aux = e.Facing; },
        (w, e) => { w.Stage = WardenStage.Riot; w.TransT = 0.9f; w.TransTo = WardenStage.LastStand; },
        (w, e) => { w.Stage = WardenStage.LastStand; w.Turn = WardenTurn.LastStand; w.TurnT = 2f; w.Armor = w.ArmorMax = 100f; },
        (w, e) => { w.Turn = WardenTurn.Rest; w.StunT = 1f; },
      };
      int only = 0; int.TryParse(Environment.GetEnvironmentVariable("WARDENSHEET"), out only);
      for (int i = 0; i < sets.Length; i++)
      {
        if (only > 0 && i != only - 1) continue;
        var at = only > 0 ? new V2(Game.Width / 2f, Game.Height / 2f) : new V2(Game.Width / 2f + (i % 5 - 2) * 290f, Game.Height / 2f + (i / 5 - 1) * 250f);
        var we = (Enemy)wsp2.Invoke(host.Game, new object[] { EnemyType.Warden, at, 0f, 0, false });
        we.Spawning = false; we.SpawnT = 0f; we.Disp = we.Pos = at; we.Facing = -0.35f;
        we.Warden = new WardenState(); sets[i](we.Warden, we);
      }
      foreach (var wp in host.Game.Players.Values) { wp.Pos = wp.Disp = only > 0 ? new V2(Game.Width / 2f + 120f, Game.Height / 2f + 50f) : new V2(Game.Width / 2f, Game.Height / 2f + 380f); wp.Aim = MathX.Pi; }
    }
    // HERALDSHEET=1: four Storm Heralds in a row, one per phase (Gathering, Gale with an east wind, Supercell, last
    // stand: HeraldBodyLook.cs). Use with ZOOM=1.38 CAMAT=640,360 shot.sh x hud 3 1 1. HERALDSHEET=poses: its twelve poses
    // (ZOOM=1 CAMAT=640,360); HERALDSHEET=poses:<1-12>: one, in the middle (ZOOM=2.2 CAMAT=640,360).
    if (Environment.GetEnvironmentVariable("HERALDSHEET") != null)
    {
      host.Game.Enemies.Clear(); host.Game.Bullets.Clear(); host.Game.Hazards.Clear();
      var hsp = typeof(Game).GetMethod("SpawnEnemyAt", BindingFlags.NonPublic | BindingFlags.Instance);
      for (int i = 0; i < 4; i++)
      {
        var at = new V2(Game.Width / 2f + (i - 1.5f) * 220f, Game.Height / 2f);
        var he = (Enemy)hsp.Invoke(host.Game, new object[] { EnemyType.StormHerald, at, 0f, 0, false });
        he.Spawning = false; he.SpawnT = 0f; he.Disp = he.Pos = at; he.Facing = MathX.Pi / 2f; he.Flash = 0f;
        he.Herald = new HeraldState { Stage = (HeraldStage)i, Wind = i == 1 ? 1 : 0 };
      }
      string hsheet = Environment.GetEnvironmentVariable("HERALDSHEET");
      if (hsheet.StartsWith("poses"))  // HERALDSHEET=poses: one Herald per pose (HeraldPose), 4 x 3; poses:<1-12> only that one, in the middle
      {
        host.Game.Enemies.Clear();
        Action<HeraldState, Enemy>[] poses = {
          (h, e) => { h.Turn = HeraldTurn.Rest; h.TurnT = 1.35f; },                                    // Idle (a jab with the volley)
          (h, e) => { h.Turn = HeraldTurn.Strikes; h.TurnT = 2.15f; },                                 // Call, the sky answering
          (h, e) => { h.Turn = HeraldTurn.Rods; h.TurnT = 0.4f; h.Rods.Add(new HeraldRod { Pos = e.Pos + new V2(0f, 600f), Fall = 0.85f }); },  // Plant
          (h, e) => { h.Turn = HeraldTurn.Rods; h.TurnT = 2f; h.Rods.Add(new HeraldRod { Pos = e.Pos + new V2(0f, 600f) }); },  // Conduct
          (h, e) => { h.Turn = HeraldTurn.Thunderclap; h.TurnT = 1.65f; },                             // Slam, lifting
          (h, e) => { h.Turn = HeraldTurn.Thunderclap; h.TurnT = 1.9f; },                              // Slam, down
          (h, e) => { h.Stage = HeraldStage.Gale; h.Wind = 1; h.Turn = HeraldTurn.Crosswind; h.TurnT = 1.15f; },  // Sweep (upwind)
          (h, e) => { h.Stage = HeraldStage.Gale; h.Wind = 1; h.Turn = HeraldTurn.BallLightning; h.TurnT = 3.4f; },  // Gather
          (h, e) => { h.Stage = HeraldStage.Gale; h.Wind = 1; h.Turn = HeraldTurn.Downburst; h.TurnT = 2.55f; },  // Downburst
          (h, e) => { h.Stage = HeraldStage.Supercell; h.Turn = HeraldTurn.StormFront; h.TurnT = 2.32f; },  // Front
          (h, e) => { h.Stage = HeraldStage.Supercell; h.Turn = HeraldTurn.Rest; h.TurnT = 0.7f; h.CondId = 1; h.CondT = 1f; },  // Mark (you)
          (h, e) => { h.Stage = HeraldStage.Gale; h.TransTo = HeraldStage.Supercell; h.TransT = 1.2f; },  // Hunch
        };
        int onlyPose = hsheet.Length > 6 ? int.Parse(hsheet.Substring(6)) : 0;
        for (int i = 0; i < poses.Length; i++)
        {
          if (onlyPose > 0 && i != onlyPose - 1) continue;
          var at = onlyPose > 0 ? new V2(Game.Width / 2f, Game.Height / 2f) : new V2(Game.Width / 2f + (i % 4 - 1.5f) * 230f, Game.Height / 2f + (i / 4 - 1) * 230f);
          var he = (Enemy)hsp.Invoke(host.Game, new object[] { EnemyType.StormHerald, at, 0f, 0, false });
          he.Spawning = false; he.SpawnT = 0f; he.Disp = he.Pos = at; he.Facing = MathX.Pi / 2f; he.Flash = 0f;
          he.Herald = new HeraldState(); poses[i](he.Herald, he);
        }
      }
      foreach (var hp in host.Game.Players.Values) { hp.Pos = hp.Disp = new V2(Game.Width / 2f, Game.Height / 2f + 330f); hp.Aim = -MathX.Pi / 2f; }
    }
    // LAUNCH=<seconds>: a run launching from the lobby, that far in (LaunchIntro.cs).
    launchAt = Environment.GetEnvironmentVariable("LAUNCH") != null ? float.Parse(Environment.GetEnvironmentVariable("LAUNCH")) : -1f;
    if (launchAt >= 0f) {
      set("launchT", launchAt); set("launchFromLobby", true); set("launchRippled", true);
      host.Game.State = launchAt < 5f ? MatchState.Intermission : MatchState.Fighting; host.Game.Wave = launchAt < 5f ? 0 : 1; host.Game.StateTimer = Math.Max(0.1f, 5f - launchAt);
      host.Game.Enemies.Clear(); host.Game.Bullets.Clear(); foreach (var pl in host.Game.Players.Values) { pl.Offer = null; pl.PendingPicks = 0; }
      float hk = Math.Max(0f, Math.Min(1f, (launchAt - 1.7f) / 0.35f)); set("miniT", hk);
    }
    // RECALL=<seconds>: everyone beaming out back to the lobby, that far in (Recall.cs).
    recallAt = Environment.GetEnvironmentVariable("RECALL") != null ? float.Parse(Environment.GetEnvironmentVariable("RECALL"), System.Globalization.CultureInfo.InvariantCulture) : -1f;
    if (recallAt >= 0f) { host.Screen = AppScreen.Game; set("recallT", recallAt); set("miniT", Math.Max(0f, 1f - recallAt / 0.3f)); }
    // ENDING=<seconds>: a run ending, that far in (RunEnding.cs); with mode gameover or victory.
    endingAt = Environment.GetEnvironmentVariable("ENDING") != null ? float.Parse(Environment.GetEnvironmentVariable("ENDING")) : -1f;
    if (endingAt >= 0f) {
      bool win = args.Length > 4 && args[4] == "victory";
      host.Game.State = win ? MatchState.Victory : MatchState.GameOver;
      V2 focus = me.Disp;
      if (win) { foreach (var en in host.Game.Enemies.Values) if (en.Def.IsBoss) focus = en.Disp; var shots = (System.Collections.Generic.List<V2>)typeof(ArenaApp).GetField("endShots", f2).GetValue(app); foreach (var b in host.Game.Bullets.Values) if (Defs.IsEnemyShot(b.Kind)) shots.Add(b.Pos); }
      else foreach (var pl in host.Game.Players.Values) pl.Downed = true;
      set("endT", endingAt); set("endWin", win); set("endFocus", focus); set("endWasOver", true); set("endStamped", endingAt > 1.3f);
    }
    // WOUNDFLASH=<s>: everyone's wound grew that many seconds ago, so the wound tick is flashing (HealthBars.cs WoundFlash). Use with WOUND=<share>.
    string wfl = Environment.GetEnvironmentVariable("WOUNDFLASH");
    if (wfl != null) {
      var wf = typeof(ArenaApp).GetMethod("WoundFlash", f2);
      foreach (var pl in host.Game.Players.Values) {
        float w = pl.Wound; pl.Wound = w * 0.8f; Time.unscaledTime = 99f; wf.Invoke(app, new object[] { pl });
        pl.Wound = w; Time.unscaledTime = 100f; wf.Invoke(app, new object[] { pl });
      }
      Time.unscaledTime = 100f + float.Parse(wfl, System.Globalization.CultureInfo.InvariantCulture);
    }
    // HURTBAR=<s>[,armor]: every player lost health (or only vest armor) that many seconds ago, so the bars over them are up or fading (HealthBars.cs HurtBarShown).
    string hurtBar = Environment.GetEnvironmentVariable("HURTBAR");
    if (hurtBar != null) {
      var hb = typeof(ArenaApp).GetMethod("HurtBarShown", f2);
      Time.unscaledTime = 100f;
      foreach (var pl in host.Game.Players.Values) {
        float hp = pl.Hp, vest = pl.Armor; if (hurtBar.EndsWith(",armor")) pl.Armor = vest + 10f; else pl.Hp = hp + 10f; hb.Invoke(app, new object[] { pl });
        pl.Hp = hp; pl.Armor = vest; hb.Invoke(app, new object[] { pl });
      }
      Time.unscaledTime = 100f + float.Parse(hurtBar.Split(',')[0], System.Globalization.CultureInfo.InvariantCulture);
    }
    // DOWNED=<phase>:<value>: you going down or getting back up (DownedLooks.cs). down:<seconds since the hit>, revive:<0-1 revive progress with an ally standing by>, up:<seconds since you stood back up>. Use with mode hud and 2 players.
    string dwn = Environment.GetEnvironmentVariable("DOWNED");
    if (dwn != null) {
      var ci = System.Globalization.CultureInfo.InvariantCulture;
      string[] dp = dwn.Split(':'); float dv = float.Parse(dp[1], ci);
      var trk = typeof(ArenaApp).GetMethod("UpdateDownedLooks", f2);
      host.Game.State = MatchState.Fighting; host.Game.Enemies.Clear(); host.Game.Bullets.Clear();
      Time.unscaledTime = 100f; trk.Invoke(app, null);                       // everyone seen standing
      me.Downed = true; me.Hp = 0f; Time.unscaledTime = 101f; trk.Invoke(app, null);  // the hit: down at 101 s
      me.DownedBy = Environment.GetEnvironmentVariable("DOWNEDBY");  // DOWNEDBY=<cause>: what downed you, as Msg.DownedBy says it
      if (dp[0] == "down") Time.unscaledTime = 101f + dv;
      else if (dp[0] == "revive") {
        foreach (var o in host.Game.Players.Values) if (o != me) { o.Disp = o.Pos = me.Pos + new V2(-60f, 6f); o.Downed = false; }
        me.Revive = 0.05f; Time.unscaledTime = 104f; trk.Invoke(app, null);
        me.Revive = dv; Time.unscaledTime = 104.1f; trk.Invoke(app, null);
      }
      else if (dp[0] == "up") {
        foreach (var o in host.Game.Players.Values) if (o != me) { o.Disp = o.Pos = me.Pos + new V2(-60f, 6f); o.Downed = false; }
        me.Revive = 0.9f; Time.unscaledTime = 104.9f; trk.Invoke(app, null);
        me.Downed = false; me.Hp = me.MaxHp * 0.35f; me.Revive = 0f; Time.unscaledTime = 105f; trk.Invoke(app, null);
        Time.unscaledTime = 105f + dv;
      }
    }
    if (Environment.GetEnvironmentVariable("NONSHOOT") != null) {  // NONSHOOT=1: the Hook Thrower, caught mid-move (NonShooterLooks.cs)
      var ng = host.Game; ng.Enemies.Clear(); ng.Bullets.Clear();
      var nsp = typeof(Game).GetMethod("SpawnEnemyAt", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
      Func<EnemyType, V2, byte, float, float, float, Enemy> put = (t, at, ph, pt, t2, face) => { var e = (Enemy)nsp.Invoke(ng, new object[] { t, at, 0f, 0, false }); e.SpawnT = 0f; e.Spawning = false; e.Disp = e.Pos; e.Phase = ph; e.PhaseT = pt; e.T2 = t2; e.Facing = face; return e; };
      me.Pos = me.Disp = new V2(560f, 450f);
      put(EnemyType.HookThrower, new V2(860f, 300f), 1, 0.2f, 0f, (me.Pos - new V2(860f, 300f)).Angle);   // aiming
      put(EnemyType.HookThrower, new V2(900f, 600f), 2, 0f, 210f, (me.Pos - new V2(900f, 600f)).Angle);   // harpoon out
      put(EnemyType.HookThrower, new V2(1150f, 450f), 0, 0.5f, 0f, MathX.Pi);                   // spinning
      put(EnemyType.HookThrower, new V2(1250f, 250f), 4, 0.6f, 60f, MathX.Pi);                  // open after a miss
    }
    if (Environment.GetEnvironmentVariable("PORTALS") != null) {  // PORTALS=1: spawn portals opening, letting a burst out and closing (SpawnPortalLook.cs)
      var pg = host.Game; pg.Enemies.Clear(); pg.Bullets.Clear();
      var psp = typeof(Game).GetMethod("SpawnEnemyAt", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
      var page = typeof(ArenaApp).GetMethod("PortalAge", f2);
      me.Pos = me.Disp = new V2(820f, 470f); me.Aim = 0f;
      foreach (var o in pg.Players.Values) if (o != me) { o.Pos = o.Disp = me.Pos + new V2(-40f, 90f); o.Aim = 0.3f; }
      Func<EnemyType, V2, Enemy> pput = (t, at) => { var e = (Enemy)psp.Invoke(pg, new object[] { t, at, 0f, 0, false }); e.SpawnT = 0f; e.Spawning = false; e.Disp = e.Pos; e.Facing = (me.Pos - at).Angle; return e; };
      Action<Enemy, byte, float> phase = (e, ph, age) => { e.Phase = ph; Time.time = 100f - age; page.Invoke(app, new object[] { e }); };
      var a = pput(EnemyType.SpawnPortal, new V2(1300f, 140f)); phase(a, SpawnPortals.Opening, 0.5f);
      var b = pput(EnemyType.SpawnPortal, new V2(1420f, 640f)); phase(b, SpawnPortals.Emitting, 1f); b.Hp = b.MaxHp * 0.55f;
      var d = pput(EnemyType.SpawnPortal, new V2(560f, 820f)); phase(d, SpawnPortals.Closing, 0.2f);
      V2 fwd = V2.FromAngle(b.Facing);
      pput(EnemyType.Grunt, b.Pos + fwd * 55f + fwd.Orthogonal() * 18f).Facing = b.Facing;
      pput(EnemyType.Swarmer, b.Pos + fwd * 110f - fwd.Orthogonal() * 20f).Facing = b.Facing;
      pput(EnemyType.Grunt, b.Pos + fwd * 170f + fwd.Orthogonal() * 6f).Facing = b.Facing;
      if (Environment.GetEnvironmentVariable("SQUADPORTAL") != null) {  // SQUADPORTAL=1: a Line squad's portal opening (orange, bigger, under its warning) and one letting the squad out
        var osp = typeof(Game).GetMethod("OpenSquadPortal", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        pg.Effects.Clear();
        osp.Invoke(pg, new object[] { Game.Squads[1], 901, new V2(330f, 130f) });
        var sqa = System.Linq.Enumerable.Last(pg.Enemies.Values, e => e.Type == EnemyType.SpawnPortal); sqa.SpawnT = 0f; sqa.Spawning = false; sqa.Disp = sqa.Pos; phase(sqa, SpawnPortals.SquadOpening, 0.8f);
        foreach (var fx in pg.Effects) fx.T = 0.8f;
        osp.Invoke(pg, new object[] { Game.Squads[2], 902, new V2(1000f, 800f) });
        var sqb = System.Linq.Enumerable.Last(pg.Enemies.Values, e => e.Type == EnemyType.SpawnPortal); sqb.SpawnT = 0f; sqb.Spawning = false; sqb.Disp = sqb.Pos; phase(sqb, SpawnPortals.SquadEmitting, 0.3f);
        pg.Effects.RemoveAll(fx => fx.T < 0.5f && fx.Pos.DistanceTo(sqb.Pos) < 1f);
        V2 sf = V2.FromAngle(sqb.Facing);
        pput(EnemyType.Brute, sqb.Pos + sf * 60f).Facing = sqb.Facing;
        pput(EnemyType.Brute, sqb.Pos + sf * 120f + sf.Orthogonal() * 25f).Facing = sqb.Facing;
      }
      if (Environment.GetEnvironmentVariable("SQUADPINCER") != null) {  // SQUADPINCER=1: a Pincer squad's two portals opening across the party (Core/SpawnPortals.cs OpenPincerPortals)
        pg.Enemies.Clear(); pg.Effects.Clear();
        var opp = typeof(Game).GetMethod("OpenSquadPortal", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        var pin = new SquadDef { Name = "Dusk and Dawn", Form = SquadForm.Pincer, Members = new[] { EnemyType.Mourner, EnemyType.Mourner, EnemyType.Acolyte, EnemyType.Acolyte, EnemyType.Acolyte, EnemyType.Acolyte } };
        opp.Invoke(pg, new object[] { pin, 903, new V2(240f, 300f) });
        foreach (var pe in pg.Enemies.Values) { pe.SpawnT = 0f; pe.Spawning = false; pe.Disp = pe.Pos; phase(pe, SpawnPortals.SquadOpening, 1.0f); }
        foreach (var fx in pg.Effects) fx.T = 1.0f;
      }
      if (Environment.GetEnvironmentVariable("PORTALSURGE") != null) foreach (var o in new[] { a, b }) o.Winding = true;  // PORTALSURGE=1: a surge is on (faster chase, more bits)
      var sealAt = Environment.GetEnvironmentVariable("PORTALSEAL");  // PORTALSEAL=<0-1>: a portal shot closed that far through its flash, by the opening one
      if (sealAt != null) pg.Effects.Add(new Effect { Kind = FxKind.PortalSeal, Pos = new V2(1050f, 330f), Color = new Rgba(0.78f, 0.35f, 1f), Radius = d.Radius, Dur = SpawnPortals.SealFx, T = SpawnPortals.SealFx * float.Parse(sealAt, System.Globalization.CultureInfo.InvariantCulture) });
      Time.time = 100f;
    }
    if (Environment.GetEnvironmentVariable("SPAWNGATES") != null) {  // SPAWNGATES=1: a wave's singles coming in one at a time through scattered gates at every stage, a few just out (SpawnGateLook.cs, Core/SpawnGates.cs)
      var gg = host.Game; gg.Enemies.Clear(); gg.Bullets.Clear(); gg.Effects.Clear();
      var gsp = typeof(Game).GetMethod("SpawnEnemyAt", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
      me.Pos = me.Disp = new V2(800f, 450f); me.Aim = 0f;
      foreach (var o in gg.Players.Values) if (o != me) { o.Pos = o.Disp = me.Pos + new V2(-40f, 90f); o.Aim = 0.3f; }
      var kinds = new[] { EnemyType.Grunt, EnemyType.Swarmer, EnemyType.Brute, EnemyType.Spitter, EnemyType.Grunt, EnemyType.Lunger, EnemyType.Grunt, EnemyType.Spitter };
      for (int k = 0; k < kinds.Length; k++) {
        V2 at = gg.OpenSpawnGate(kinds[k]);
        var fx = gg.Effects[gg.Effects.Count - 1];
        fx.T = fx.Dur * (k / (float)kinds.Length);
        if (fx.T >= SpawnGates.OpenTime) { var e = (Enemy)gsp.Invoke(gg, new object[] { kinds[k], at, 0f, 0, false }); e.SpawnT = 0f; e.Spawning = false; e.Disp = e.Pos; e.Facing = (me.Pos - at).Angle; }
      }
      Time.time = 100f;
    }
    var squadWarnAt = Environment.GetEnvironmentVariable("SQUADWARN");  // SQUADWARN=<0-1>: two squads forming up under their warning, that far through the spawn-in (SquadWarnLook.cs)
    if (squadWarnAt != null) {
      var sg = host.Game; sg.Enemies.Clear(); sg.Bullets.Clear(); sg.Effects.Clear();
      var ssq = typeof(Game).GetMethod("SpawnSquadAt", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
      var ssz = typeof(Game).GetMethod("Sized", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
      me.Pos = me.Disp = new V2(760f, 520f); me.Aim = -MathX.Pi / 2f;
      ssq.Invoke(sg, new object[] { ssz.Invoke(sg, new object[] { Game.Squads[1] }), (V2?)new V2(800f, 90f) });
      ssq.Invoke(sg, new object[] { ssz.Invoke(sg, new object[] { Game.Squads[2] }), (V2?)new V2(140f, 420f) });
      float fu = float.Parse(squadWarnAt, System.Globalization.CultureInfo.InvariantCulture);
      foreach (var fx in sg.Effects) if (fx.Kind == FxKind.SquadWarn) fx.T = fx.Dur * fu;
      sg.Effects.RemoveAll(fx => fx.Kind != FxKind.SquadWarn || Environment.GetEnvironmentVariable("SQUADWARNOFF") != null);  // SQUADWARNOFF=1: the same without the warning (the old look)
      foreach (var e in sg.Enemies.Values) { e.Disp = e.Pos; e.SpawnT = e.Def.IsBoss ? 0f : SpawnRules.SquadSpawnIn * (1f - fu); e.Spawning = e.SpawnT > 0f; }
    }
    if (Environment.GetEnvironmentVariable("TAGS") != null) {  // TAGS=1: a set of enemies on first sight, each with its name tag (EnemyTagLook.cs); a fresh profile, so nothing is saved to yours
      var tg = host.Game; tg.Enemies.Clear(); tg.Bullets.Clear();
      tg.ProfileOverride = new Profile();
      var tsp = typeof(Game).GetMethod("SpawnEnemyAt", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
      me.Pos = me.Disp = new V2(1200f, 900f);
      var tk = new[] { EnemyType.Grunt, EnemyType.Swarmer, EnemyType.Mortar, EnemyType.HookThrower, EnemyType.Shade, EnemyType.Lunger };
      for (int k = 0; k < tk.Length; k++) { var e = (Enemy)tsp.Invoke(tg, new object[] { tk[k], new V2(250f + 170f * k, 300f), 0f, 0, false }); e.SpawnT = 0f; e.Spawning = false; e.Disp = e.Pos; }
    }
    if (Environment.GetEnvironmentVariable("AIM") != null) {  // AIM=<0-1>: the aimed shooters winding up (ShooterAimLook.cs); draw once, then move the clock on
      var ag = host.Game; ag.Enemies.Clear(); ag.Bullets.Clear();
      var asp = typeof(Game).GetMethod("SpawnEnemyAt", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
      Func<EnemyType, V2, Enemy> aput = (t, at) => { var e = (Enemy)asp.Invoke(ag, new object[] { t, at, 0f, 0, false }); e.SpawnT = 0f; e.Spawning = false; e.Disp = e.Pos; e.Winding = true; e.Facing = 0f; return e; };
      me.Pos = me.Disp = new V2(1200f, 900f);
      var kinds = new[] { EnemyType.Sniper, EnemyType.Shard, EnemyType.Shade, EnemyType.TaserGuard, EnemyType.Grunt };
      for (int k = 0; k < kinds.Length; k++) aput(kinds[k], new V2(250f, 130f + 105f * k));
      typeof(ArenaApp).GetMethod("DrawWorld", f2).Invoke(app, null);
      ag.AnimT += float.Parse(Environment.GetEnvironmentVariable("AIM"), System.Globalization.CultureInfo.InvariantCulture) * 0.3f;
    }
    if (Environment.GetEnvironmentVariable("RESKIN") != null) {  // RESKIN=1: the Rioter, Thug, Shiv and the Brute and Lunger they reskin (PrisonLook.cs)
      var rg = host.Game; rg.Enemies.Clear(); rg.Bullets.Clear();
      var rsp = typeof(Game).GetMethod("SpawnEnemyAt", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
      me.Pos = me.Disp = new V2(1200f, 900f);
      var kinds = new[] { EnemyType.Rioter, EnemyType.Thug, EnemyType.Brute, EnemyType.Shiv, EnemyType.Lunger };
      for (int k = 0; k < kinds.Length; k++) { var e = (Enemy)rsp.Invoke(rg, new object[] { kinds[k], new V2(300f + 120f * k, 300f), 0f, 0, false }); e.SpawnT = 0f; e.Spawning = false; e.Disp = e.Pos; e.Facing = 0f; }
    }
    if (Environment.GetEnvironmentVariable("HIVE") != null) {  // HIVE=<s into the clock>: the eight Hive enemies in two rows (HiveLook.cs): the Stinger charging with a dart in flight, the Needler with a few rounds left, the Hornet winding up; set beside Docs/Mockups/hive-faction.html
      var hg = host.Game; hg.Enemies.Clear(); hg.Bullets.Clear();
      var hsp = typeof(Game).GetMethod("SpawnEnemyAt", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
      me.Pos = me.Disp = new V2(1200f, 900f);
      var hk = new[] { EnemyType.Worker, EnemyType.Soldier, EnemyType.CombShield, EnemyType.HoneyLobber, EnemyType.Stinger, EnemyType.Needler, EnemyType.Bumble, EnemyType.Hornet };
      for (int k = 0; k < hk.Length; k++) {
        var e = (Enemy)hsp.Invoke(hg, new object[] { hk[k], new V2(300f + 220f * (k % 4), 260f + 240f * (k / 4)), 0f, 0, false });
        e.SpawnT = 0f; e.Spawning = false; e.Disp = e.Pos; e.Facing = 0f;
        if (hk[k] == EnemyType.Soldier && Environment.GetEnvironmentVariable("HIVECHARGE") != null) e.Phase = 1;  // HIVECHARGE=1: the Soldier charging, its armour plates closed
        if (hk[k] == EnemyType.Stinger) e.Winding = true;
        if (hk[k] == EnemyType.Needler) e.Phase = 5;
        if (hk[k] == EnemyType.Hornet) { e.Phase = 1; e.PhaseT = 0.5f; }
      }
      hg.Bullets[9001] = new Bullet { Id = 9001, Kind = Defs.StingBolt, Pos = new V2(640f, 500f), Vel = new V2(260f, 0f), Radius = 7f, Dmg = 8f };
      var lobber = System.Linq.Enumerable.First(hg.Enemies.Values, q => q.Type == EnemyType.HoneyLobber);
      if (Environment.GetEnvironmentVariable("HIVELOB") != null) {  // HIVELOB=<s into the lob>: the Honey Lobber's ring, then the glob in flight (throw at 1.2 s, lands at 2.1 s); a puddle lands there too
        float la = float.Parse(Environment.GetEnvironmentVariable("HIVELOB"), System.Globalization.CultureInfo.InvariantCulture);
        hg.Effects.Add(new Effect { Kind = FxKind.GasLob, Pos = lobber.Pos + new V2(230f, 40f), Pos2 = new V2(lobber.Id, 0.9f), Color = new Rgba(1f, 0.77f, 0.2f), Radius = 55f, Dur = 2.1f, T = la });
        lobber.Winding = la < 1.2f;
      }
      hg.AnimT += float.Parse(Environment.GetEnvironmentVariable("HIVE"), System.Globalization.CultureInfo.InvariantCulture);
    }
    if (Environment.GetEnvironmentVariable("INFALL") != null) {  // INFALL=<s into the clock>: the Singularity's faction, step 1 (InfallLook.cs): four Debris, an Acolyte winding up with a volley in flight, a Pulsar flickering and one sweeping; set beside Docs/Mockups/singularity-faction.html
      var ig = host.Game; ig.Enemies.Clear(); ig.Bullets.Clear();
      var isp = typeof(Game).GetMethod("SpawnEnemyAt", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
      Func<EnemyType, V2, Enemy> iput = (t, at) => { var e = (Enemy)isp.Invoke(ig, new object[] { t, at, 0f, 0, false }); e.SpawnT = 0f; e.Spawning = false; e.Disp = e.Pos; return e; };
      me.Pos = me.Disp = new V2(1000f, 560f);
      for (int k = 0; k < 4; k++) { float a = 3.6f + k * 0.5f, rr = 300f - 50f * k; iput(EnemyType.Debris, me.Pos + new V2((float)Math.Cos(a) * rr, (float)Math.Sin(a) * rr * 0.8f)); }
      var aco = iput(EnemyType.VoidAcolyte, new V2(700f, 600f)); aco.Facing = 0f;
      typeof(Game).GetMethod("AcolyteVolley", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).Invoke(ig, new object[] { aco, me.Pos, 0f });
      foreach (var b in ig.Bullets.Values) for (int i = 0; i < 45; i++) { b.Vel = b.Vel.Rotated(b.AngVel * 0.02f); b.Pos += b.Vel * 0.02f; }
      aco.Winding = true;
      var warn = iput(EnemyType.Pulsar, new V2(1250f, 400f)); warn.Phase = 1; warn.SeenT = 0.6f; warn.Facing = 2.0f;
      var on = iput(EnemyType.Pulsar, new V2(1200f, 690f)); on.Phase = 2; on.Facing = 3.75f;
      ig.AnimT += float.Parse(Environment.GetEnvironmentVariable("INFALL"), System.Globalization.CultureInfo.InvariantCulture);
    }
    if (Environment.GetEnvironmentVariable("PENUMBRAL") != null) {  // PENUMBRAL=<s into the clock>: the Eclipse's faction, step 1 (PenumbralLook.cs): three Embers weaving in with their sparks hanging behind, a Corona Priest winding up with a ring in flight, a Heliograph aiming and one burning; set beside Docs/Mockups/eclipse-faction.html
      var cg = host.Game; cg.Enemies.Clear(); cg.Bullets.Clear();
      var csp = typeof(Game).GetMethod("SpawnEnemyAt", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
      Func<EnemyType, V2, Enemy> cput = (t, at) => { var e = (Enemy)csp.Invoke(cg, new object[] { t, at, 0f, 0, false }); e.SpawnT = 0f; e.Spawning = false; e.Disp = e.Pos; return e; };
      me.Pos = me.Disp = new V2(1000f, 560f);
      int cid = 9200;
      for (int k = 0; k < 3; k++) {
        V2 at = me.Pos + new V2(-200f - 40f * k, -120f + 120f * k);
        var em = cput(EnemyType.Ember, at); em.Facing = (me.Pos - at).Angle;
        for (int j = 1; j <= 7; j++) {  // its trail: older sparks further back along its weave
          float back = j * 27f, life = Game.EmberSparkLife - j * 0.2f;
          V2 sp = at - V2.FromAngle(em.Facing) * back + V2.FromAngle(em.Facing).Orthogonal() * (float)Math.Sin(j * 0.9f + k) * 16f;
          cg.Bullets[cid] = new Bullet { Id = cid, Kind = Defs.EmberSpark, Pos = sp, Vel = V2.Zero, Radius = Defs.BulletRadius(Defs.EmberSpark), Dmg = 6f, Life = life, Life0 = Game.EmberSparkLife }; cid++;
        }
      }
      var pr = cput(EnemyType.CoronaPriest, new V2(1330f, 330f)); pr.Facing = (me.Pos - pr.Pos).Angle;
      typeof(Game).GetMethod("CoronaRing", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).Invoke(cg, new object[] { pr, pr.Facing });
      foreach (var b in cg.Bullets.Values) if (b.Kind != Defs.EmberSpark) b.Pos += b.Vel * 0.9f;
      pr.Winding = true;
      var aim = cput(EnemyType.Heliograph, new V2(1340f, 780f)); aim.Phase = 1; aim.SeenT = 0.6f; aim.Facing = (me.Pos + new V2(0f, 40f) - aim.Pos).Angle;
      var burn = cput(EnemyType.Heliograph, new V2(640f, 860f)); burn.Phase = 2; burn.SeenT = 0.12f; burn.Facing = -0.25f;
      cg.AnimT += float.Parse(Environment.GetEnvironmentVariable("PENUMBRAL"), System.Globalization.CultureInfo.InvariantCulture);
    }
    if (Environment.GetEnvironmentVariable("PENUMBRAL2") != null) {  // PENUMBRAL2=<s into the clock>: the Eclipse's faction, step 2 (PenumbralLook.cs): a Moonward, a Gnomon planted with its lantern swelling and its shadow on the floor, a Dusk Lobber winding up, and a Dusk pool you stand at the edge of
      var dg = host.Game; dg.Enemies.Clear(); dg.Bullets.Clear(); dg.Patches.Clear();
      var dsp = typeof(Game).GetMethod("SpawnEnemyAt", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
      Func<EnemyType, V2, Enemy> dput = (t, at) => { var e = (Enemy)dsp.Invoke(dg, new object[] { t, at, 0f, 0, false }); e.SpawnT = 0f; e.Spawning = false; e.Disp = e.Pos; return e; };
      me.Pos = me.Disp = new V2(1000f, 560f);
      var mw = dput(EnemyType.Moonward, new V2(1180f, 760f)); mw.Facing = 0.5f;
      var gn = dput(EnemyType.Gnomon, new V2(1260f, 380f)); gn.Phase = 1; gn.SeenT = float.Parse(Environment.GetEnvironmentVariable("GNOMON") ?? "1.0", System.Globalization.CultureInfo.InvariantCulture); gn.Facing = (me.Pos - gn.Pos).Angle + Game.GnomonOffset;
      if (gn.SeenT > Game.GnomonSwell) { gn.Phase = 2; gn.SeenT -= Game.GnomonSwell; }
      var dl = dput(EnemyType.DuskLobber, new V2(560f, 700f)); dl.Facing = (me.Pos - dl.Pos).Angle; dl.Winding = true;
      dg.Patches[801] = new PathPatch { Id = 801, Kind = PatchKind.Dusk, Pos = me.Pos + new V2(-70f, 60f), Warn = 0.8f, Life = 0.8f + Game.DuskLife, Age = 2f, R0 = Game.DuskPoolR, R1 = Game.DuskPoolR };
      dput(EnemyType.Ember, me.Pos + new V2(-110f, 80f)).Facing = -0.6f;  // an Ember inside the pool: hidden in the dark
      dg.AnimT += float.Parse(Environment.GetEnvironmentVariable("PENUMBRAL2"), System.Globalization.CultureInfo.InvariantCulture);
    }
    if (Environment.GetEnvironmentVariable("PENUMBRAL3") != null) {  // PENUMBRAL3=<s into the clock>: the Eclipse's faction, step 3 (PenumbralLook.cs): a Sickle winding up with a crescent on its loop, a Moon court's Moonward, a Nova with its fuse two-thirds gone and one darting in
      var ng = host.Game; ng.Enemies.Clear(); ng.Bullets.Clear(); ng.Patches.Clear();
      var nsp = typeof(Game).GetMethod("SpawnEnemyAt", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
      Func<EnemyType, V2, Enemy> nput = (t, at) => { var e = (Enemy)nsp.Invoke(ng, new object[] { t, at, 0f, 0, false }); e.SpawnT = 0f; e.Spawning = false; e.Disp = e.Pos; return e; };
      me.Pos = me.Disp = new V2(1000f, 560f);
      var sk = nput(EnemyType.Sickle, new V2(760f, 380f)); sk.Facing = (me.Pos - sk.Pos).Angle;
      typeof(Game).GetMethod("SickleThrow", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).Invoke(ng, new object[] { sk, me.Pos, 1 });
      foreach (var b in ng.Bullets.Values) for (int i = 0; i < 40; i++) { b.Vel = b.Vel.Rotated(b.AngVel * 0.02f); b.Pos += b.Vel * 0.02f; }
      sk.Winding = true;
      var mw3 = nput(EnemyType.Moonward, new V2(700f, 470f)); mw3.Facing = 2.4f;
      var lit = nput(EnemyType.Nova, me.Pos + new V2(85f, 40f)); lit.Phase = 1; lit.SeenT = float.Parse(Environment.GetEnvironmentVariable("NOVAT") ?? "2.0", System.Globalization.CultureInfo.InvariantCulture);
      nput(EnemyType.Nova, new V2(1330f, 330f));
      ng.AnimT += float.Parse(Environment.GetEnvironmentVariable("PENUMBRAL3"), System.Globalization.CultureInfo.InvariantCulture);
    }
    if (Environment.GetEnvironmentVariable("LASTLIGHT") != null) {  // LASTLIGHT=<s into the square>: the Eclipse's set piece (Penumbral.cs): four Heliographs at the corners and eight Embers along the sides of a square round you, turning and closing, the Embers' sparks hanging along the edge, one corner flaring
      var lg2 = host.Game; lg2.Enemies.Clear(); lg2.Bullets.Clear(); lg2.Patches.Clear();
      me.Pos = me.Disp = new V2(1000f, 560f);
      float at = float.Parse(Environment.GetEnvironmentVariable("LASTLIGHT"), System.Globalization.CultureInfo.InvariantCulture);
      float spin0 = 0.3f;
      Func<float, float> half = tt => Math.Max(Game.LastLightEnd, Game.LastLightStart - Game.LastLightClose * tt);
      var fin = Approaches.For(EnemyType.Eclipse).Finale;
      var lsp = typeof(Game).GetMethod("SpawnEnemyAt", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
      int sid = 9400;
      for (int i = 0; i < fin.Members.Length; i++) {
        V2 p = Game.LastLightPoint(me.Pos, spin0 + Game.LastLightSpin * at, Game.LastLightU(i), half(at));
        var e = (Enemy)lsp.Invoke(lg2, new object[] { fin.Members[i], p, 0f, 0, false }); e.SpawnT = 0f; e.Spawning = false; e.Disp = e.Pos; e.Facing = (me.Pos - p).Angle;
        if (fin.Members[i] == EnemyType.Ember)
          for (int k = 1; k <= 7; k++) {  // its sparks: where it was over the last 1.4 s
            float tt = Math.Max(0f, at - k * 0.2f);
            V2 sp = Game.LastLightPoint(me.Pos, spin0 + Game.LastLightSpin * tt, Game.LastLightU(i), half(tt));
            lg2.Bullets[sid] = new Bullet { Id = sid, Kind = Defs.EmberSpark, Pos = sp, Vel = V2.Zero, Radius = Defs.BulletRadius(Defs.EmberSpark), Dmg = 6f, Life = Game.EmberSparkLife - k * 0.2f, Life0 = Game.EmberSparkLife }; sid++;
          }
        if (i == 3) { e.Phase = 2; e.SeenT = 0.1f; e.Facing = (me.Pos + new V2(60f, -30f) - p).Angle; }
        if (i == 9) { e.Phase = 1; e.SeenT = 0.5f; }
      }
      lg2.AnimT += at;
    }
    if (Environment.GetEnvironmentVariable("INFALL2") != null) {  // INFALL2=<s into the clock>: the Singularity's faction, step 2 (InfallLook.cs): a Graviton winding up beside its landed Small Well, an Orbiter flaring with a slung orb in flight, a hurt Collapsar and an Implosion half-way
      var ig = host.Game; ig.Enemies.Clear(); ig.Bullets.Clear();
      var isp = typeof(Game).GetMethod("SpawnEnemyAt", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
      Func<EnemyType, V2, Enemy> iput = (t, at) => { var e = (Enemy)isp.Invoke(ig, new object[] { t, at, 0f, 0, false }); e.SpawnT = 0f; e.Spawning = false; e.Disp = e.Pos; return e; };
      me.Pos = me.Disp = new V2(1000f, 560f);
      var gv = iput(EnemyType.Graviton, new V2(700f, 380f)); gv.Facing = 0.6f; gv.Winding = true;
      iput(EnemyType.SmallWell, new V2(880f, 470f));
      var ob = iput(EnemyType.Orbiter, new V2(1280f, 380f)); ob.Facing = (me.Pos - ob.Pos).Angle; ob.Winding = true; ob.Phase = 1; ob.SeenT = 0.4f;
      ig.Bullets[9101] = new Bullet { Id = 9101, Kind = Defs.FastShot, Pos = new V2(1140f, 470f), Vel = (me.Pos - new V2(1140f, 470f)).Normalized() * 330f, Radius = 5f, Dmg = 17f, Look = ShotLook.Round };
      var co = iput(EnemyType.Collapsar, new V2(760f, 720f)); co.Hp = co.MaxHp * 0.4f;
      var im = iput(EnemyType.Implosion, new V2(1240f, 720f)); im.SeenT = 0.4f;
      ig.AnimT += float.Parse(Environment.GetEnvironmentVariable("INFALL2"), System.Globalization.CultureInfo.InvariantCulture);
    }
    if (Environment.GetEnvironmentVariable("INFALL3") != null) {  // INFALL3=<s into the clock>: the Singularity's faction, step 3 (InfallLook.cs): a Lens facing you with your shots bending round its face, a White Dwarf flashing and one darting in
      var ig = host.Game; ig.Enemies.Clear(); ig.Bullets.Clear();
      var isp = typeof(Game).GetMethod("SpawnEnemyAt", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
      Func<EnemyType, V2, Enemy> iput = (t, at) => { var e = (Enemy)isp.Invoke(ig, new object[] { t, at, 0f, 0, false }); e.SpawnT = 0f; e.Spawning = false; e.Disp = e.Pos; return e; };
      me.Pos = me.Disp = new V2(1000f, 560f);
      var ln = iput(EnemyType.Lens, new V2(720f, 560f)); ln.Facing = 0f;
      var bend = typeof(Game).GetMethod("BendRoundLenses", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
      typeof(Game).GetMethod("PrepareLenses", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).Invoke(ig, null);
      for (int k = 0; k < 4; k++) {  // four of your shots at different stages of passing its face
        var b = new Bullet { Id = 9200 + k, Kind = Defs.TankShot, Owner = me.Id, Pos = me.Pos + new V2(-20f, (k % 2 == 0 ? -4f : 4f)), Vel = new V2(-700f, 0f), Radius = 4f, Dmg = 10f };
        for (int i = 0; i < 30 + k * 9; i++) { bend.Invoke(ig, new object[] { b, 0.01f }); b.Pos += b.Vel * 0.01f; }
        ig.Bullets[b.Id] = b;
      }
      var wd = iput(EnemyType.WhiteDwarf, new V2(1150f, 380f)); wd.Phase = 1; wd.SeenT = 0.35f;
      iput(EnemyType.WhiteDwarf, new V2(1260f, 720f));
      ig.AnimT += float.Parse(Environment.GetEnvironmentVariable("INFALL3"), System.Globalization.CultureInfo.InvariantCulture);
    }
    if (Environment.GetEnvironmentVariable("ACCRETION") != null) {  // ACCRETION=<s into the ring>: the Singularity's set piece (Infall.cs): eight Debris and four Orbiters in a ring round you, turning and closing, two gaps open
      var ig = host.Game; ig.Enemies.Clear(); ig.Bullets.Clear();
      me.Pos = me.Disp = new V2(1000f, 560f);
      float at = float.Parse(Environment.GetEnvironmentVariable("ACCRETION"), System.Globalization.CultureInfo.InvariantCulture);
      float spin = 0.7f, radius = Math.Max(Game.AccretionEnd, Game.AccretionStart - Game.AccretionClose * at);
      var fin = Approaches.For(EnemyType.Singularity).Finale;
      var isp = typeof(Game).GetMethod("SpawnEnemyAt", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
      for (int i = 0; i < fin.Members.Length; i++) {
        V2 p = me.Pos + V2.FromAngle(spin + Game.AccretionSpin * at + MathX.Tau * Game.AccretionSlot(i) / Game.AccretionSlots) * radius;
        var e = (Enemy)isp.Invoke(ig, new object[] { fin.Members[i], p, 0f, 0, false }); e.SpawnT = 0f; e.Spawning = false; e.Disp = e.Pos; e.Facing = (me.Pos - p).Angle;
        if (i == 3) e.Winding = true;
      }
      ig.AccretionBands.Add(new Game.AccretionBand { Center = me.Pos, Radius = radius, Spin = spin + Game.AccretionSpin * at });
      ig.AnimT += at;
    }
    if (Environment.GetEnvironmentVariable("LARDER") != null) {  // LARDER=<s into the clock>: the Devourer's step-1 faction (LarderLook.cs): two Gnawlings, a Butcher winding up and one chopping, a Gulper swelling and one breathing in; set beside Docs/Mockups/devourer-faction.html
      var lg = host.Game; lg.Enemies.Clear(); lg.Bullets.Clear();
      var lsp = typeof(Game).GetMethod("SpawnEnemyAt", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
      Func<EnemyType, V2, float, Enemy> lput = (t, at, face) => { var e = (Enemy)lsp.Invoke(lg, new object[] { t, at, 0f, 0, false }); e.SpawnT = 0f; e.Spawning = false; e.Disp = e.Pos; e.Facing = face; e.Elite = false; e.Traits = 0; return e; };
      me.Pos = me.Disp = new V2(1450f, 820f);
      lput(EnemyType.Gnawling, new V2(260f, 250f), 0.3f); lput(EnemyType.Gnawling, new V2(300f, 330f), 0.1f);
      var bw = lput(EnemyType.Butcher, new V2(560f, 300f), 0.2f); bw.LarderStage = Game.LarderWinding; bw.LarderT = Game.ChopWind * 0.35f;
      var bc = lput(EnemyType.Butcher, new V2(860f, 260f), 0.5f); bc.LarderStage = Game.LarderActing; bc.LarderT = Game.ChopFlash * 0.5f;
      lput(EnemyType.Butcher, new V2(700f, 470f), 2.6f);
      var gw = lput(EnemyType.Gulper, new V2(380f, 640f), 0.1f); gw.LarderStage = Game.LarderWinding; gw.LarderT = Game.GulpWind * 0.3f;
      var gi = lput(EnemyType.Gulper, new V2(1050f, 640f), 0.4f); gi.LarderStage = Game.LarderActing; gi.LarderT = Game.GulpTime * 0.5f;
      lput(EnemyType.Gulper, new V2(1150f, 330f), MathX.Pi);
      if (Environment.GetEnvironmentVariable("LARDER3") != null) {  // LARDER3=1 with LARDER: step 3 instead: Gutworms (on the surface, a ripple underground, a mark about to erupt), Hook Throwers (swinging, its line showing, the hook out) and Maw Priests (turned toward you, one charging)
        lg.Enemies.Clear(); lg.Patches.Clear(); lg.Effects.Clear();
        lput(EnemyType.Gutworm, new V2(250f, 250f), 0.3f);
        var gw1 = lput(EnemyType.Gutworm, new V2(470f, 250f), 0f); gw1.LarderStage = Game.LarderWinding; gw1.LarderT = 1f;
        var gw2 = lput(EnemyType.Gutworm, new V2(700f, 250f), 0f); gw2.LarderStage = Game.LarderActing; gw2.LarderT = Game.GutMark * 0.4f;
        lput(EnemyType.HookThrower, new V2(250f, 600f), 0f).PhaseT = 2f;
        var ht2 = lput(EnemyType.HookThrower, new V2(450f, 520f), 0.2f); ht2.Phase = 1; ht2.PhaseT = Game.HookThrowAim * 0.4f;
        var ht3 = lput(EnemyType.HookThrower, new V2(450f, 680f), -0.1f); ht3.Phase = 2; ht3.T2 = 180f;
        lput(EnemyType.MawPriest, new V2(950f, 300f), 2.4f);
        var mp2 = lput(EnemyType.MawPriest, new V2(1000f, 600f), 0.5f); mp2.Winding = true;
      }
      if (Environment.GetEnvironmentVariable("LARDER2") != null) {  // LARDER2=1 with LARDER: step 2 instead: Carcass Bearers (whole, flashing, torn, broken with its morsel down and a fed Gnawling eating), Bile Spitters (winding up, glob in flight) and a bile pool
        lg.Enemies.Clear(); lg.Patches.Clear(); lg.Effects.Clear();
        var setRiot = typeof(Game).GetMethod("SetRiotState", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static);
        lput(EnemyType.CarcassBearer, new V2(250f, 250f), 0f);
        var cb2 = lput(EnemyType.CarcassBearer, new V2(450f, 250f), 0f); setRiot.Invoke(null, new object[] { cb2, Game.RiotWinding, 0.3f });
        var cb3 = lput(EnemyType.CarcassBearer, new V2(650f, 250f), 0f); cb3.Phase = (byte)(Game.RiotWalk << 3 | 3);
        var cb4 = lput(EnemyType.CarcassBearer, new V2(850f, 250f), 0f); cb4.Phase = (byte)(Game.RiotFlail << 3 | Game.RiotCracked);
        lput(EnemyType.Morsel, new V2(895f, 260f), 0f);
        var fed = lput(EnemyType.Gnawling, new V2(1050f, 230f), MathX.Pi); fed.LarderStage = Game.GnawFed;
        lput(EnemyType.Gnawling, new V2(1100f, 300f), MathX.Pi);
        var bs1 = lput(EnemyType.BileSpitter, new V2(250f, 600f), 0f);
        lg.Effects.Add(new Effect { Kind = FxKind.GasLob, Pos = new V2(470f, 560f), Pos2 = new V2(bs1.Id, 1f), Color = Game.BileColor, Radius = Game.SpitPoolR, Dur = 2.07f, T = 0.7f });
        var bs2 = lput(EnemyType.BileSpitter, new V2(700f, 600f), 0f);
        lg.Effects.Add(new Effect { Kind = FxKind.GasLob, Pos = new V2(950f, 600f), Pos2 = new V2(bs2.Id, 1f), Color = Game.BileColor, Radius = Game.SpitPoolR, Dur = 2.07f, T = 1.55f });
        lg.Patches[702] = new PathPatch { Id = 702, Kind = PatchKind.Bile, Pos = new V2(1150f, 600f), Warn = 0f, Life = 4f, Age = 1.2f, R0 = Game.SpitPoolR, R1 = Game.SpitPoolR };
      }
      lg.AnimT += float.Parse(Environment.GetEnvironmentVariable("LARDER"), System.Globalization.CultureInfo.InvariantCulture);
    }
    if (Environment.GetEnvironmentVariable("QUARRY") != null) {  // QUARRY=<s into the clock>: the Colossus's step-1 faction (QuarryLook.cs): two Rubble, a Quarryman swinging at you, a Stomper walking, one lifting its foot (gap showing) and one whose ring is out; set beside Docs/Mockups/colossus-faction.html
      var qg = host.Game; qg.Enemies.Clear(); qg.Bullets.Clear();
      var qsp = typeof(Game).GetMethod("SpawnEnemyAt", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
      Func<EnemyType, V2, float, Enemy> qput = (t, at, face) => { var e = (Enemy)qsp.Invoke(qg, new object[] { t, at, 0f, 0, false }); e.SpawnT = 0f; e.Spawning = false; e.Disp = e.Pos; e.Facing = face; e.Elite = false; e.Traits = 0; return e; };
      me.Pos = me.Disp = new V2(1450f, 820f);
      qput(EnemyType.Rubble, new V2(260f, 250f), 0f); qput(EnemyType.Rubble, new V2(300f, 330f), 0f);
      qput(EnemyType.Quarryman, new V2(560f, 330f), 0f);
      qput(EnemyType.Stomper, new V2(900f, 300f), MathX.Pi);
      var sw = qput(EnemyType.Stomper, new V2(420f, 640f), 0f);
      sw.Stomp = new StompRing { Center = sw.Pos, Radius = sw.Radius + 6f, Warn = 0.3f, Gap1 = -0.5f };
      var so = qput(EnemyType.Stomper, new V2(980f, 660f), MathX.Pi);
      so.Stomp = new StompRing { Center = so.Pos, Radius = 150f, Warn = 0f, Gap1 = MathX.Pi - 0.4f };
      if (Environment.GetEnvironmentVariable("QUARRY2") != null) {  // QUARRY2=1 with QUARRY: step 2 instead: Slab Bearers (whole, flashing, cracked, broken with its slab down) and Rock Hurlers (winding up, boulder in flight, a landed pile)
        qg.Enemies.Clear(); qg.Patches.Clear(); qg.Effects.Clear();
        var setRiot = typeof(Game).GetMethod("SetRiotState", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static);
        var sb1 = qput(EnemyType.SlabBearer, new V2(250f, 250f), 0f);
        var sb2 = qput(EnemyType.SlabBearer, new V2(450f, 250f), 0f); setRiot.Invoke(null, new object[] { sb2, Game.RiotWinding, 0.3f });
        var sb3 = qput(EnemyType.SlabBearer, new V2(650f, 250f), 0f); sb3.Phase = (byte)(Game.RiotWalk << 3 | 3);
        var sb4 = qput(EnemyType.SlabBearer, new V2(850f, 250f), 0f); sb4.Phase = (byte)(Game.RiotFlail << 3 | Game.RiotCracked);
        qg.Patches[701] = new PathPatch { Id = 701, Kind = PatchKind.Slab, Pos = new V2(885f, 250f), Warn = 0f, Life = 3f, Age = 1f, R0 = Game.SlabCoverHalfL, R1 = 0f };
        var rh1 = qput(EnemyType.RockHurler, new V2(250f, 600f), 0f);
        qg.Effects.Add(new Effect { Kind = FxKind.GasLob, Pos = new V2(470f, 560f), Pos2 = new V2(rh1.Id, 1f), Color = Game.HurlerColor, Radius = Game.HurlerLandR, Dur = 2.07f, T = 0.7f });
        var rh2 = qput(EnemyType.RockHurler, new V2(700f, 600f), 0f);
        qg.Effects.Add(new Effect { Kind = FxKind.GasLob, Pos = new V2(950f, 600f), Pos2 = new V2(rh2.Id, 1f), Color = Game.HurlerColor, Radius = Game.HurlerLandR, Dur = 2.07f, T = 1.55f });
        qg.Patches[702] = new PathPatch { Id = 702, Kind = PatchKind.Rubble, Pos = new V2(1150f, 600f), Warn = 0f, Life = 2f, Age = 0.6f, R0 = Game.RubbleR, R1 = Game.RubbleR };
      }
      if (Environment.GetEnvironmentVariable("QUARRY3") != null) {  // QUARRY3=1 with QUARRY: step 3 instead: a Driller winding up and one whose crack is about to erupt, a Geomancer charging and one whose crack races, a Cinder Priest charging with a magma bolt out and a lava pool
        qg.Enemies.Clear(); qg.Patches.Clear(); qg.Effects.Clear(); qg.Bullets.Clear();
        var d1 = qput(EnemyType.Driller, new V2(250f, 250f), 0f); d1.Phase = 1; d1.PhaseT = 0.3f;
        var d2 = qput(EnemyType.Driller, new V2(700f, 250f), 0f); d2.Phase = 3;
        d2.Crack = new ColCrack { From = new V2(460f, 250f), Ang = 0f, Len = 220f, Max = 220f, Wait = 0.2f, Seed = 5 };
        var g1 = qput(EnemyType.Geomancer, new V2(250f, 600f), 0f); g1.Winding = true;
        var g2 = qput(EnemyType.Geomancer, new V2(550f, 470f), 0f);
        g2.Crack = new ColCrack { From = new V2(570f, 470f), Ang = 0f, Len = 200f, Max = 380f, Seed = 9 };
        var c1 = qput(EnemyType.CinderPriest, new V2(820f, 640f), MathX.Pi); c1.Winding = true;
        var c2 = qput(EnemyType.CinderPriest, new V2(1150f, 450f), MathX.Pi);
        qg.Bullets[9101] = new Bullet { Id = 9101, Kind = Defs.MagmaBolt, Pos = new V2(1040f, 450f), Vel = new V2(-240f, 0f), Radius = 8f, Dmg = 9f };
        qg.Patches[703] = new PathPatch { Id = 703, Kind = PatchKind.Lava, Pos = new V2(1150f, 680f), Warn = 0.2f, Life = 2.7f, Age = 1f, R0 = Game.MagmaPoolR, R1 = Game.MagmaPoolR };
      }
      qg.AnimT += float.Parse(Environment.GetEnvironmentVariable("QUARRY"), System.Globalization.CultureInfo.InvariantCulture);
    }
    if (Environment.GetEnvironmentVariable("SQUALL") != null) {  // SQUALL=<s into the clock>: the Storm Herald's faction, step 1 (SquallLook.cs): four Dust Devils, a Squall Gunner winding up with a volley in flight, a Stormcaller winding up and its strike's ring filling under you; set beside Docs/Mockups/storm-herald-faction.html
      var sg = host.Game; sg.Enemies.Clear(); sg.Bullets.Clear(); sg.Hazards.Clear();
      var ssp = typeof(Game).GetMethod("SpawnEnemyAt", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
      Func<EnemyType, V2, Enemy> sput = (t, at) => { var e = (Enemy)ssp.Invoke(sg, new object[] { t, at, 0f, 0, false }); e.SpawnT = 0f; e.Spawning = false; e.Disp = e.Pos; return e; };
      me.Pos = me.Disp = new V2(1000f, 560f);
      for (int k = 0; k < 4; k++) { float a = 3.4f + k * 0.45f, rr = 280f - 45f * k; var d = sput(EnemyType.DustDevil, me.Pos + new V2((float)Math.Cos(a) * rr, (float)Math.Sin(a) * rr * 0.8f)); d.Facing = a + 3.14f; }
      var gun = sput(EnemyType.SquallGunner, new V2(700f, 620f)); gun.Facing = -0.2f; gun.Strafe = 1f;
      typeof(Game).GetMethod("GunnerVolley", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).Invoke(sg, new object[] { gun, me.Pos, (me.Pos - gun.Pos).Angle });
      foreach (var b in sg.Bullets.Values) for (int i = 0; i < 40; i++) { b.Vel = b.Vel.Rotated(b.AngVel * 0.02f); b.Pos += b.Vel * 0.02f; }
      gun.Winding = true;
      var cal = sput(EnemyType.Stormcaller, new V2(1240f, 380f)); cal.Facing = 2.5f; cal.Winding = true;
      var hz = (Hazard)typeof(Game).GetMethod("AddHazard", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).Invoke(sg, new object[] { me.Pos + new V2(30f, -10f), Game.CallerRadius, Game.CallerWarn });
      hz.Kind = Game.HazardCaller; hz.T = Game.CallerWarn * 0.45f;
      sg.AnimT += float.Parse(Environment.GetEnvironmentVariable("SQUALL"), System.Globalization.CultureInfo.InvariantCulture);
    }
    if (Environment.GetEnvironmentVariable("SQUALL2") != null) {  // SQUALL2=<s into the clock>: the Storm Herald's faction, step 2 (SquallLook.cs): a Grounder half charged with a clap in flight, a Pylon pair firing either side of you, a Lineman with its mark ring on you
      var sg = host.Game; sg.Enemies.Clear(); sg.Bullets.Clear(); sg.Hazards.Clear();
      var np2 = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
      var ssp = typeof(Game).GetMethod("SpawnEnemyAt", np2);
      Func<EnemyType, V2, Enemy> sput = (t, at) => { var e = (Enemy)ssp.Invoke(sg, new object[] { t, at, 0f, 0, false }); e.SpawnT = 0f; e.Spawning = false; e.Disp = e.Pos; return e; };
      me.Pos = me.Disp = new V2(1000f, 560f);
      var gr = sput(EnemyType.Grounder, new V2(760f, 520f)); gr.Facing = (me.Pos - gr.Pos).Angle;
      typeof(Game).GetMethod("Thunderclap", np2).Invoke(sg, new object[] { gr });
      foreach (var b in sg.Bullets.Values) b.Pos += b.Vel * 0.35f;
      gr.Phase = 7;
      var pa = sput(EnemyType.Pylon, new V2(1130f, 380f));
      foreach (var e in sg.Enemies.Values) if (e.Type == EnemyType.Pylon && e != pa) { e.Pos = e.Disp = new V2(880f, 720f); e.Phase = Game.PylonFiring; }
      pa.Phase = Game.PylonFiring;
      var ln = sput(EnemyType.Lineman, new V2(1230f, 640f)); ln.Facing = (me.Pos - ln.Pos).Angle; ln.Phase = 1; ln.LinkId = me.Id; ln.SeenPhase = 1; ln.SeenT = 1.1f;
      sg.AnimT += float.Parse(Environment.GetEnvironmentVariable("SQUALL2"), System.Globalization.CultureInfo.InvariantCulture);
    }
    if (Environment.GetEnvironmentVariable("SQUALL3") != null) {  // SQUALL3=<s into the clock>: the Storm Herald's faction, step 3 (SquallLook.cs): a Thunderhead flashing with its row of strikes coming at you, two Ball Lightning arcing to each other, a Supercell's Lineman and Dust Devils
      var sg = host.Game; sg.Enemies.Clear(); sg.Bullets.Clear(); sg.Hazards.Clear();
      var np3 = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
      var ssp = typeof(Game).GetMethod("SpawnEnemyAt", np3);
      Func<EnemyType, V2, Enemy> sput = (t, at) => { var e = (Enemy)ssp.Invoke(sg, new object[] { t, at, 0f, 0, false }); e.SpawnT = 0f; e.Spawning = false; e.Disp = e.Pos; e.T = 2f; return e; };
      me.Pos = me.Disp = new V2(1000f, 560f);
      var th = sput(EnemyType.Thunderhead, new V2(740f, 470f)); th.Phase = 1; th.SeenPhase = 1;
      typeof(Game).GetMethod("TickThunderhead", np3).Invoke(sg, new object[] { new Enemy { Type = EnemyType.Thunderhead, Pos = th.Pos, Radius = th.Radius, T = 2f, Phase = 0, PhaseT = 0f }, me.Pos, 0f });
      int hk = 0; foreach (var h in sg.Hazards.Values) h.T = Math.Max(0.05f, h.T - 0.55f - 0.15f * hk++);
      sput(EnemyType.BallLightning, new V2(1180f, 380f)); sput(EnemyType.BallLightning, new V2(1300f, 520f));
      var ln = sput(EnemyType.Lineman, new V2(780f, 720f)); ln.Facing = (me.Pos - ln.Pos).Angle; ln.Phase = 1; ln.LinkId = me.Id; ln.SeenPhase = 1; ln.SeenT = 0.8f;
      for (int k = 0; k < 3; k++) { float a = 0.4f + k * 2.1f; sput(EnemyType.DustDevil, me.Pos + new V2((float)Math.Cos(a) * 60f, (float)Math.Sin(a) * 50f)); }
      sg.AnimT += float.Parse(Environment.GetEnvironmentVariable("SQUALL3"), System.Globalization.CultureInfo.InvariantCulture);
    }
    if (Environment.GetEnvironmentVariable("SQUALL4") != null) {  // SQUALL4=<s into the clock>: the Storm Herald's set piece, the Storm front (Squall.cs): six Stormcallers behind two Grounders, their wall of strikes sweeping across you with its two-slot gap
      var sg = host.Game; sg.Enemies.Clear(); sg.Bullets.Clear(); sg.Hazards.Clear();
      var np4 = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
      me.Pos = me.Disp = new V2(1000f, 560f);
      typeof(Game).GetMethod("SpawnSquadAt", np4).Invoke(sg, new object[] { Approaches.For(EnemyType.StormHerald).Finale, (V2?)new V2(420f, 560f) });
      foreach (var e in sg.Enemies.Values) { e.SpawnT = 0f; e.Spawning = false; e.Pos += new V2(120f, 0f); e.Disp = e.Pos; e.Facing = 0f; e.T = 3f; if (e.Type == EnemyType.Stormcaller) e.Winding = true; }
      var tick = typeof(Game).GetMethod("TickStormFronts", np4);
      tick.Invoke(sg, new object[] { Game.FrontFirst });
      for (int k = 0; k < 9; k++) { foreach (var h in sg.Hazards.Values) h.T = Math.Max(0.03f, h.T - Game.FrontEvery); var old = new System.Collections.Generic.List<int>(); foreach (var h in sg.Hazards.Values) if (h.T <= 0.03f) old.Add(h.Id); foreach (var id in old) sg.Hazards.Remove(id); tick.Invoke(sg, new object[] { Game.FrontEvery }); }
      sg.AnimT += float.Parse(Environment.GetEnvironmentVariable("SQUALL4"), System.Globalization.CultureInfo.InvariantCulture);
    }
    if (Environment.GetEnvironmentVariable("COURT") != null) {  // COURT=<s into the clock>: the Duelist's step-1 faction (CourtLook.cs): Fencers (walking, line showing, hopping), a Blade Dancer showing its line and one with blades hanging, Parriers (whole, flashing, cracked, broken); set beside Docs/Mockups/duelist-faction.html
      var cg = host.Game; cg.Enemies.Clear(); cg.Bullets.Clear(); cg.Patches.Clear(); cg.Effects.Clear();
      var csp = typeof(Game).GetMethod("SpawnEnemyAt", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
      Func<EnemyType, V2, float, Enemy> cput = (t, at, face) => { var e = (Enemy)csp.Invoke(cg, new object[] { t, at, 0f, 0, false }); e.SpawnT = 0f; e.Spawning = false; e.Disp = e.Pos; e.Facing = face; e.Elite = false; e.Traits = 0; return e; };
      me.Pos = me.Disp = new V2(570f, 520f);  // (between the rows, so ZOOM frames them)
      cput(EnemyType.Fencer, new V2(330f, 330f), 0f);
      var f1 = cput(EnemyType.Fencer, new V2(470f, 330f), 0f); f1.Phase = 1; f1.PhaseT = 0.2f;
      var f2 = cput(EnemyType.Fencer, new V2(610f, 330f), 0f); f2.Phase = 2;
      var bd1 = cput(EnemyType.BladeDancer, new V2(260f, 440f), 0f);
      bd1.Duel = new DuelState { Dash = DuelDash.Dancer, DashWarn = 0.3f, DashFrom = bd1.Pos, DashAng = 0f, DashLen = Game.DancerReach };
      var bd2 = cput(EnemyType.BladeDancer, new V2(900f, 440f), 0f);
      bd2.Duel = new DuelState();
      for (int k = 1; k <= 3; k++) bd2.Duel.Blades.Add(new DuelBlade { Pos = new V2(900f - Game.DancerReach + k * Game.DancerBladeEvery - 20f, 440f), Ang = 0f, T = 0.3f, Speed = Game.DancerBladeSpeed });
      var setRiotC = typeof(Game).GetMethod("SetRiotState", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static);
      cput(EnemyType.Parrier, new V2(300f, 610f), 0f);
      var pa2 = cput(EnemyType.Parrier, new V2(450f, 610f), 0f); setRiotC.Invoke(null, new object[] { pa2, Game.RiotWinding, 0.3f });
      var pa3 = cput(EnemyType.Parrier, new V2(690f, 610f), 0f); pa3.Phase = (byte)(Game.RiotWalk << 3 | 2);
      var pa4 = cput(EnemyType.Parrier, new V2(850f, 610f), 0f); pa4.Phase = (byte)(Game.RiotStaggered << 3 | Game.RiotCracked);
      if (Environment.GetEnvironmentVariable("COURT2") != null) {  // COURT2=1 with COURT: step 2 instead: Seconds (walking, winding up, daggers in flight), Marshals (walking, baton up) and a circle round you (forming beside it, formed round you), Gallants (walking, saluting, reeling after a parry)
        cg.Enemies.Clear(); cg.Patches.Clear(); cg.Bullets.Clear();
        cput(EnemyType.Second, new V2(330f, 330f), 0f);
        var s2 = cput(EnemyType.Second, new V2(470f, 330f), 0.4f); s2.Winding = true;
        var s3 = cput(EnemyType.Second, new V2(330f, 420f), 0.3f);
        var spawnB = typeof(Game).GetMethod("SpawnBullet", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        for (int k = 0; k < Game.SecondFan; k++) { float a = 0.3f + (k - 2) * Game.SecondSpread; spawnB.Invoke(cg, new object[] { Defs.ThrownDagger, s3.Pos + V2.FromAngle(a) * 90f, V2.FromAngle(a) * Game.SecondSpeed, 0f, 3f, 10f, 0, false, 0f }); }
        cput(EnemyType.Marshal, new V2(760f, 330f), MathX.Pi);
        var m2 = cput(EnemyType.Marshal, new V2(820f, 440f), MathX.Pi); m2.Winding = true;
        cg.Patches[801] = new PathPatch { Id = 801, Kind = PatchKind.DuelCircle, Pos = me.Pos, Warn = Game.MarshalWarn, Life = Game.MarshalWarn + Game.MarshalHold, Age = 1.8f, R0 = Game.MarshalR, R1 = Game.MarshalR };
        cg.Patches[802] = new PathPatch { Id = 802, Kind = PatchKind.DuelCircle, Pos = new V2(1000f, 470f), Warn = Game.MarshalWarn, Life = Game.MarshalWarn + Game.MarshalHold, Age = 0.35f, R0 = Game.MarshalR, R1 = Game.MarshalR };
        cput(EnemyType.Gallant, new V2(300f, 640f), 0f);
        var g2 = cput(EnemyType.Gallant, new V2(470f, 640f), 0f); g2.Duel = new DuelState { SaluteT = 0.35f };
        var g3 = cput(EnemyType.Gallant, new V2(690f, 640f), 0f); g3.Duel = new DuelState { StaggerT = 1.5f };
      }
      if (Environment.GetEnvironmentVariable("COURT3") != null) {  // COURT3=1 with COURT: step 3 instead: a Harlequin walking, one showing its first line through you and one dashing the crossing arm with blades hanging on both; a Mummer walking, and one masked with its two copies round you firing (solid and hollow shots)
        cg.Enemies.Clear(); cg.Patches.Clear(); cg.Bullets.Clear();
        var spawnB3 = typeof(Game).GetMethod("SpawnBullet", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        cput(EnemyType.Harlequin, new V2(300f, 330f), 0f);
        var h2 = cput(EnemyType.Harlequin, new V2(330f, 520f), 0f);
        h2.Duel = new DuelState { Dash = DuelDash.Cross, DashWarn = 0.4f, DashFrom = h2.Pos, DashAng = 0f, DashLen = 410f };
        var h3 = cput(EnemyType.Harlequin, new V2(900f, 600f), -MathX.Pi / 2f);
        h3.Duel = new DuelState { Dash = DuelDash.Cross, DashWarn = 0f, DashFrom = new V2(900f, 720f), DashAng = -MathX.Pi / 2f, DashLen = 340f };
        for (int k = 1; k <= 4; k++) { h3.Duel.Blades.Add(new DuelBlade { Pos = new V2(780f + k * 70f, 600f), Ang = 0f, T = 0.2f, Speed = 200f }); }
        h3.Duel.Blades.Add(new DuelBlade { Pos = new V2(900f, 670f), Ang = -MathX.Pi / 2f, T = 0.6f, Speed = 200f });
        cput(EnemyType.Mummer, new V2(470f, 330f), 0f);
        V2 mc = new V2(760f, 360f);
        for (int k = 0; k < 3; k++)
        {
          V2 at = mc + V2.FromAngle(0.6f + MathX.Tau * k / 3f) * 95f;
          var m = cput(k == 0 ? EnemyType.Mummer : EnemyType.MummerCopy, at, (mc - at).Angle);
          V2 dir = (mc - at).Normalized();
          spawnB3.Invoke(cg, new object[] { k == 0 ? Defs.SmallShot : Defs.HollowShot, at + dir * 40f, dir * 260f, 0f, 3f, k == 0 ? 10f : 0f, 0, true, 0f });
        }
      }
      if (Environment.GetEnvironmentVariable("COURT4") != null) {  // COURT4=1 with COURT: step 4 instead: the Ring of Honour round you (ten Fencers, two Gallants), an opposite pair of Fencers showing their lines in, one Gallant saluting
        cg.Enemies.Clear(); cg.Patches.Clear(); cg.Bullets.Clear();
        for (int k = 0; k < Game.HonourSlots; k++)
        {
          V2 at = me.Pos + V2.FromAngle(0.2f + MathX.Tau * k / Game.HonourSlots) * 230f;
          var e = cput(k == 2 || k == 8 ? EnemyType.Gallant : EnemyType.Fencer, at, (me.Pos - at).Angle);
          if (k == 0 || k == 6) { e.Phase = 1; e.PhaseT = 0.2f; }
          if (k == 2) e.Duel = new DuelState { SaluteT = 0.4f };
        }
      }
      cg.AnimT += float.Parse(Environment.GetEnvironmentVariable("COURT"), System.Globalization.CultureInfo.InvariantCulture);
    }
    if (Environment.GetEnvironmentVariable("LUNGE") != null) {  // LUNGE=<0-1>: the four lungers part-way through their wind-up (LungeLaneLook.cs); the lane fills with the client's clock, so draw once, then move it on
      var lg = host.Game; lg.Enemies.Clear(); lg.Bullets.Clear();
      var lsp = typeof(Game).GetMethod("SpawnEnemyAt", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
      Func<EnemyType, V2, Enemy> lput = (t, at) => { var e = (Enemy)lsp.Invoke(lg, new object[] { t, at, 0f, 0, false }); e.SpawnT = 0f; e.Spawning = false; e.Disp = e.Pos; e.Phase = 1; e.PhaseT = 0.5f; e.Facing = 0f; return e; };
      me.Pos = me.Disp = new V2(1200f, 900f);
      lput(EnemyType.Lunger, new V2(300f, 200f)); lput(EnemyType.Shiv, new V2(300f, 330f)); lput(EnemyType.ScytheWraith, new V2(300f, 460f));
      var rs = lput(EnemyType.RiotShield, new V2(300f, 590f)); rs.Phase = 0; typeof(Game).GetMethod("SetRiotState", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static).Invoke(null, new object[] { rs, Game.RiotWinding, 0.4f });
      typeof(ArenaApp).GetMethod("DrawWorld", f2).Invoke(app, null);
      lg.AnimT += float.Parse(Environment.GetEnvironmentVariable("LUNGE"), System.Globalization.CultureInfo.InvariantCulture) * 0.6f;
    }
    if (Environment.GetEnvironmentVariable("SWORD") != null) {  // SWORD=1: the Acolyte's sickle cut in each phase: closing in, wind-up, cut, recovery (SwordsmanLook.cs)
      var sg = host.Game; sg.Enemies.Clear(); sg.Bullets.Clear();
      var ssp = typeof(Game).GetMethod("SpawnEnemyAt", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
      me.Pos = me.Disp = new V2(1500f, 900f);
      var ages = new[] { 0f, 0.3f, 0.07f, 0.35f };
      for (int ph = 0; ph < 4; ph++) {
        var e = (Enemy)ssp.Invoke(sg, new object[] { EnemyType.Acolyte, new V2(260f + 260f * ph, 370f), 0f, 0, false });
        e.SpawnT = 0f; e.Spawning = false; e.Disp = e.Pos; e.Facing = 0f; e.Phase = (byte)ph; e.SeenPhase = (byte)ph; e.SeenT = ages[ph];
      }
      typeof(ArenaApp).GetMethod("DrawWorld", f2).Invoke(app, null);
    }
    if (Environment.GetEnvironmentVariable("CULT") != null) {  // CULT=1: the Twin Reapers' cult caught mid-move (ReaperCultLook.cs): Wisps, an Acolyte raising its sickle, a Gravedigger, a Shade; a Bound pair with its tether and one channelling a revive; a Scythe Wraith marking; Lamplighters' lines and cross; a Mourner weeping
      var cg = host.Game; cg.Enemies.Clear(); cg.Bullets.Clear();
      var csp = typeof(Game).GetMethod("SpawnEnemyAt", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
      Func<EnemyType, V2, float, Enemy> cput = (t, at, face) => { var e = (Enemy)csp.Invoke(cg, new object[] { t, at, 0f, 0, false }); e.SpawnT = 0f; e.Spawning = false; e.Disp = e.Pos = at; e.Facing = face; return e; };
      Func<Enemy, Enemy> partner = e => cg.Enemies[e.LinkId];
      me.Pos = me.Disp = new V2(1480f, 470f);
      foreach (var o in cg.Players.Values) if (o != me) { o.Pos = o.Disp = new V2(1500f, 820f); }
      for (int k = 0; k < 3; k++) cput(EnemyType.Wisp, new V2(170f + 34f * k, 180f + 30f * (k % 2)), 0.2f);
      var aco = cput(EnemyType.Acolyte, new V2(560f, 190f), 0f); aco.Phase = 1; aco.SeenPhase = 1; aco.SeenT = 0.3f;
      cput(EnemyType.Gravedigger, new V2(700f, 200f), 0.3f);
      cput(EnemyType.Shade, new V2(1000f, 300f), 0f);
      var b1 = cput(EnemyType.BoundWraith, new V2(200f, 600f), 0f); var b2 = partner(b1); b2.Pos = b2.Disp = new V2(340f, 540f);  // tethered
      var c1 = cput(EnemyType.BoundWraith, new V2(560f, 600f), 0f); var c2 = partner(c1); c2.Pos = c2.Disp = new V2(-900f, -900f);   // one fell: the other channels it back
      c1.Phase = Game.BoundChanneling; c1.PhaseT = 1.2f; c1.Waypoint = new V2(660f, 540f); c1.LinkId = 0;
      var sw = cput(EnemyType.ScytheWraith, new V2(900f, 560f), 0f); sw.Phase = 1; sw.PhaseT = 0.3f;
      var l1 = cput(EnemyType.Lamplighter, new V2(200f, 380f), 0.15f); l1.Winding = true; l1.Phase = 0;
      var l2 = cput(EnemyType.Lamplighter, new V2(600f, 380f), -0.1f); l2.Winding = true; l2.Phase = 1;
      var mo = cput(EnemyType.Mourner, new V2(1180f, 640f), 0f); mo.Phase = 1;
      var fire = typeof(Game).GetMethod("ReaperCultFire_Mourner", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
      for (int k = 0; k < 16; k++) { fire.Invoke(cg, new object[] { mo, 0f }); foreach (var bl in cg.Bullets.Values) bl.Pos += bl.Vel * 0.12f; }
      typeof(ArenaApp).GetMethod("DrawWorld", f2).Invoke(app, null);
      cg.AnimT += 0.3f;
    }
    ReaperLookScene(me);  // MOCKUP: REAPERLOOK= (ShotReaperLook.cs)
    Record();  // RECORD=<folder>: the bosses' clips, for their .blend files (ShotRecord.cs)
    ModelSheet(me);  // MODELSHEET=enemies|minions|zones|shots|cards (ShotModels.cs)
    ArenaMockScene(me);  // MOCKFIGHT=1 (ShotArenaMock.cs)
    WardenMoveScene(me);  // WARDENMOVE=<turn>,<s> (ShotWardenMoves.cs)
    QueenMoveScene(me);  // QUEENMOVE=<turn>,<s> (ShotQueenMoves.cs)
    ReaperMoveScene(me);  // REAPERMOVE=<turn>,<s> (ShotReaperMoves.cs)
    SingMoveScene(me);  // SINGMOVE=<turn>,<s> (ShotSingMoves.cs)
    ColMoveScene(me);  // COLMOVE=<turn>,<s> (ShotColMoves.cs)
    DuelMoveScene(me);  // DUELMOVE=<turn>,<s> (ShotDuelMoves.cs)
    LichMoveScene(me);  // LICHMOVE=<turn>,<s> (ShotLichMoves.cs)
    HeraldMoveScene(me);  // HERALDMOVE=<turn>,<s> (ShotHeraldMoves.cs)
    DevourMoveScene(me);  // DEVOURMOVE=<turn>,<s> (ShotDevourMoves.cs)
    EclipseMoveScene(me);  // ECLIPSEMOVE=<turn>,<s> (ShotEclipseMoves.cs)
    BossShowScene(me);  // BOSSSHOW=<boss>,in|out[,<s>] (ShotBossShow.cs)
    GlitchScene();  // ARGLITCH=... (ShotGlitch.cs)
    ElemRowScene(me);  // ELEMROW=1 (ShotElem.cs)
    EnemyModelScene(me);  // ENEMYROW=1 ENEMYSTYLE=<n> (ShotEnemyModels.cs)
    if (Environment.GetEnvironmentVariable("ZOOM") != null) {  // ZOOM=<1-2>: the scroll-wheel zoom, centred on you and held inside the arena (CameraZoom.cs)
      float z = float.Parse(Environment.GetEnvironmentVariable("ZOOM"), System.Globalization.CultureInfo.InvariantCulture);
      int crot = Environment.GetEnvironmentVariable("CAMROT") != null ? int.Parse(Environment.GetEnvironmentVariable("CAMROT")) : 0;  // CAMROT=<quarter turns clockwise> (CameraRotate.cs); CAMROTANG=<deg>: any angle instead (the 3D view's, or mid-swing)
      float cang = Environment.GetEnvironmentVariable("CAMROTANG") != null ? float.Parse(Environment.GetEnvironmentVariable("CAMROTANG"), System.Globalization.CultureInfo.InvariantCulture) * 0.017453292f : crot * 1.5707964f;
      typeof(ArenaApp).GetField("camRot", f2).SetValue(app, crot); typeof(ArenaApp).GetField("camAng", f2).SetValue(app, cang);
      typeof(ArenaApp).GetField("camZoom", f2).SetValue(app, z);
      V2 focus = me.Disp;
      string camAt = Environment.GetEnvironmentVariable("CAMAT");  // CAMAT=x,y: centre the zoom there instead of on you
      if (reaperMoves) { focus = ReaperCam(); camAt = null; }  // CAMAT=reapers|dusk|dawn (REAPERMOVE)
      if ((camAt == "warden" || camAt == "queen" || camAt == "sing" || camAt == "col" || camAt == "duel" || camAt == "lich" || camAt == "devourer" || camAt == "eclipse") && movesOf != null) { focus = movesOf.Disp; camAt = null; }  // CAMAT=warden|queen|sing|col|duel|lich|devourer|eclipse: on the boss of WARDENMOVE, QUEENMOVE, SINGMOVE, COLMOVE, DUELMOVE or LICHMOVE
      if (camAt == "herald") { foreach (var he in host.Game.Enemies.Values) if (he.Type == EnemyType.StormHerald) focus = he.Disp; camAt = null; }  // CAMAT=herald: on the Storm Herald (HERALDMOVE's, or HERALDSHEET's)
      if (camAt != null) { var cp = camAt.Split(','); focus = new V2(float.Parse(cp[0], System.Globalization.CultureInfo.InvariantCulture), float.Parse(cp[1], System.Globalization.CultureInfo.InvariantCulture)); }
      typeof(ArenaApp).GetField("camFocus", f2).SetValue(app, typeof(ArenaApp).GetMethod("HoldInView", f2).Invoke(app, new object[] { focus, V2.Zero, new V2(Game.Width, Game.Height) }));
    }
    if (Environment.GetEnvironmentVariable("MODELCLEAN") == "1") me.Pos = me.Disp = new V2(0f, 9000f);
    if (Environment.GetEnvironmentVariable("CEDWARP") != null) {  // CEDWARP=<search> (with CELLEDMODE=1): the WARP panel open with that typed (CellEditorModeUi.cs)
      typeof(ArenaApp).GetField("cedWarpOpen", f2).SetValue(app, true);
      typeof(ArenaApp).GetField("cedWarpFind", f2).SetValue(app, Environment.GetEnvironmentVariable("CEDWARP"));
    }
    if (Environment.GetEnvironmentVariable("CEDSPAWN") != null) {  // CEDSPAWN=<search> (with CELLEDMODE=1): the SPAWN panel open with that typed; CEDPLACE=<pick> a room being placed, CEDREMOVE=1 REMOVE on; CEDMOUSE=x,y the pointer (CellEditorModeUi.cs)
      typeof(ArenaApp).GetField("cedSpawnOpen", f2).SetValue(app, true);
      typeof(ArenaApp).GetField("cedSpawnFind", f2).SetValue(app, Environment.GetEnvironmentVariable("CEDSPAWN"));
    }
    if (Environment.GetEnvironmentVariable("CEDPLACE") != null) typeof(ArenaApp).GetField("cedPlacing", f2).SetValue(app, int.Parse(Environment.GetEnvironmentVariable("CEDPLACE")));
    if (Environment.GetEnvironmentVariable("CEDREMOVE") != null) typeof(ArenaApp).GetField("cedRemoving", f2).SetValue(app, true);
    if (Environment.GetEnvironmentVariable("CEDMOUSE") != null) {
      var cm = Environment.GetEnvironmentVariable("CEDMOUSE").Split(',');
      Input.mousePosition = new Vector3(float.Parse(cm[0], System.Globalization.CultureInfo.InvariantCulture), UnityEngine.Screen.height - float.Parse(cm[1], System.Globalization.CultureInfo.InvariantCulture), 0f);
    }
    if (Environment.GetEnvironmentVariable("DEVCELL") != null) {  // DEVCELL=x,y (with EXPANDMAP): Dev Kit DELETE CELL on, the mouse at that screen point (DevCellUi.cs)
      var dc = Environment.GetEnvironmentVariable("DEVCELL").Split(',');
      typeof(ArenaApp).GetField("devCellOn", f2).SetValue(app, true);
      Input.mousePosition = new Vector3(float.Parse(dc[0], System.Globalization.CultureInfo.InvariantCulture), UnityEngine.Screen.height - float.Parse(dc[1], System.Globalization.CultureInfo.InvariantCulture), 0f);
    }
    if (Environment.GetEnvironmentVariable("EXPANDMAP") != null || Environment.GetEnvironmentVariable("SURVIVAL") != null || Environment.GetEnvironmentVariable("CELLEDMODE") != null) {  // the rooms' following camera (CameraZoom.cs), at the ZOOM if any
      float z = (float)typeof(ArenaApp).GetField("camZoom", f2).GetValue(app);
      typeof(ArenaApp).GetField("camFollow", f2).SetValue(app, true);
      if (Environment.GetEnvironmentVariable("ZOOMHINT") != null) typeof(ArenaApp).GetField("zoomHintT", f2).SetValue(app, 6f);  // ZOOMHINT=1: the open Rooms map's "scroll to zoom out" prompt
      V2 follow = me.Disp;
      string followAt = Environment.GetEnvironmentVariable("CAMAT");  // CAMAT=x,y here too: look at that spot of the map
      if (followAt != null && followAt.Contains(",")) { var fp = followAt.Split(','); follow = new V2(float.Parse(fp[0], System.Globalization.CultureInfo.InvariantCulture), float.Parse(fp[1], System.Globalization.CultureInfo.InvariantCulture)); }
      typeof(ArenaApp).GetField("camFocus", f2).SetValue(app, follow);
      if (Environment.GetEnvironmentVariable("MODELCLEAN") == "1") me.Pos = me.Disp = new V2(0f, 9000f);  // MODELCLEAN=1 (with MODELSHEET and CAMAT): you out of the picture
      string sealAge = Environment.GetEnvironmentVariable("ARRIVALSEAL");  // ARRIVALSEAL=<s> (with ARRIVING): its blast doors first seen that long ago (they slam shut from 0.45 to 0.67 s; ArrivingRoomLook.cs)
      if (sealAge != null) {
        const System.Reflection.BindingFlags sf = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
        var sealSeen = (System.Collections.Generic.Dictionary<long, float>)typeof(ArenaApp).GetField("sealSeen", sf).GetValue(app);
        foreach (var sd in host.Game.CurrentWorld.Arrivals) sealSeen[((long)Mathf.RoundToInt(sd.Pos.X) << 32) ^ (uint)Mathf.RoundToInt(sd.Pos.Y)] = host.Game.AnimT - float.Parse(sealAge, System.Globalization.CultureInfo.InvariantCulture);
      }
      if (Environment.GetEnvironmentVariable("REVEALCAM") != null) {  // REVEALCAM=1 (with MYSTERYOPEN or ARRIVING): the camera zoomed out on the new room (ArrivalTour.cs), mid-hold
        var mfa = BindingFlags.NonPublic | BindingFlags.Instance;
        object[] ra = { follow, z, null, null };
        if (Environment.GetEnvironmentVariable("REVEALCAM") == "wave") for (int ri = 0; ri < host.Game.Expanded.Count; ri++) { var rq = host.Game.Expanded[ri]; rq.Arriving = false; host.Game.Expanded[ri] = rq; }  // REVEALCAM=wave: opened mid-wave (no tour)
        bool on = (bool)typeof(ArenaApp).GetMethod("MysteryRevealFocus", mfa).Invoke(app, ra);
        if (!on) {
          ((System.Collections.Generic.HashSet<long>)typeof(ArenaApp).GetField("arrToured", mfa).GetValue(app)).Clear();
          typeof(ArenaApp).GetMethod("StartArrivalTour", mfa).Invoke(app, null);
          var holds = (System.Collections.Generic.List<float>)typeof(ArenaApp).GetField("arrTourHolds", mfa).GetValue(app);
          if (holds.Count > 0) {
            if (UnityEngine.Time.unscaledTime < 10f) UnityEngine.Time.unscaledTime = 10f;
            typeof(ArenaApp).GetField("arrTourAt", mfa).SetValue(app, UnityEngine.Time.unscaledTime - 0.45f - holds[0] * 0.5f);
            on = (bool)typeof(ArenaApp).GetMethod("ArrivalTourFocus", mfa).Invoke(app, ra);
          }
        }
        Console.Error.WriteLine("revealcam: " + on + " zoom " + ra[3]);
        if (on) { typeof(ArenaApp).GetField("camFocus", f2).SetValue(app, ra[2]); typeof(ArenaApp).GetField("camZoom", f2).SetValue(app, ra[3]); }
      }
      if (Environment.GetEnvironmentVariable("BREACHTOUR") != null) {  // BREACHTOUR=1 (with BREACHAGE on a breach wave): the warning's camera tour (BreachTour.cs), no enemies yet
        host.Game.Enemies.Clear();
        var tourArgs = new object[] { typeof(ArenaApp).GetField("camFocus", f2).GetValue(app), null };
        if ((bool)typeof(ArenaApp).GetMethod("BreachTourFocus", f2).Invoke(app, tourArgs)) typeof(ArenaApp).GetField("camFocus", f2).SetValue(app, tourArgs[1]);
      }
    }
    if (Environment.GetEnvironmentVariable("CEDBUILD") != null) {  // CEDBUILD=1 (with CELLEDMODE=1): the BUILD view over CAMAT (or you); CEDEDIT=x,y a world point whose cell is edited in place; CEDCURSOR=x,y,what another player's pointer (PLAYERS=2) (CellEditorBuildUi.cs)
      typeof(ArenaApp).GetField("cedBuildOn", f2).SetValue(app, true);
      var cfAt = Environment.GetEnvironmentVariable("CAMAT");
      V2 bf = me.Disp; if (cfAt != null) { var bp = cfAt.Split(','); bf = new V2(float.Parse(bp[0]), float.Parse(bp[1])); }
      typeof(ArenaApp).GetField("cedBuildFocus", f2).SetValue(app, bf);
      if (Environment.GetEnvironmentVariable("ZOOM") != null) typeof(ArenaApp).GetField("cedBuildZoom", f2).SetValue(app, float.Parse(Environment.GetEnvironmentVariable("ZOOM"), System.Globalization.CultureInfo.InvariantCulture));
      var ce = Environment.GetEnvironmentVariable("CEDEDIT");
      if (ce != null) { var cp = ce.Split(','); typeof(ArenaApp).GetMethod("CedEditAt", f2).Invoke(app, new object[] { new V2(float.Parse(cp[0]), float.Parse(cp[1])) }); }
      if (ce != null && Environment.GetEnvironmentVariable("CEDWHOLE") != null) typeof(ArenaApp).GetMethod("CedWholeInPlace", f2).Invoke(app, null);  // CEDWHOLE=1: that room drawn whole in place
      var cpad = Environment.GetEnvironmentVariable("CEDPAD");  // CEDPAD=0|1|2: the hub, core or a boss arena on the START pad
      if (cpad != null) { typeof(ArenaApp).GetMethod("CedPadOpen", f2).Invoke(app, null); var k = int.Parse(cpad); typeof(ArenaApp).GetMethod("ArPick", f2).Invoke(app, new object[] { k, 0 }); }
      var cc = Environment.GetEnvironmentVariable("CEDCURSOR");
      if (cc != null) { var cp = cc.Split(','); foreach (var pl in host.Game.Players.Values) if (pl.Id != host.Game.MyId) host.Game.BuildCursorsNow[pl.Id] = new BuildCursor { At = new V2(float.Parse(cp[0]), float.Parse(cp[1])), State = BuildCursors.Editing, What = cp.Length > 2 ? cp[2] : "" }; }
      typeof(ArenaApp).GetMethod("CedBuildCam", f2).Invoke(app, new object[] { 0f });
    }
    if (Environment.GetEnvironmentVariable("SWING") != null)  // draw the swings once first (then throw that away), so each is already seen (its owner known) as after its first frame in the game
    {
      var slashE = typeof(ArenaApp).GetMethod("DrawSlashE", f2);
      foreach (var e in host.Game.Effects)
        if (e.Kind == FxKind.Slash) slashE.Invoke(app, new object[] { e, 0f });
      GL.Tris.Clear();
      typeof(ArenaApp).GetField("holdT", f2).SetValue(app, 0f);  // (a hit-pause it started would replay a frame)
    }
    if (Environment.GetEnvironmentVariable("PACSKIN") != null) Profile.Current.DiskLook = "pac";  // the Pac-Man skin (PacmanLook.cs)
    if (Environment.GetEnvironmentVariable("MXFX") != null) { host.Game.Enemies.Clear(); host.Game.Bullets.Clear(); host.Game.Zones.Clear(); }  // (mastery moments: a clear floor so the keys read)
    if (Environment.GetEnvironmentVariable("MYKIT") != null) {  // MYKIT=<Kit>[,<Role>[,<choice>]]: you as that class (and role), holding that weapon (its first by default; Views/Models/ClassFigure.cs, Soldier3D.cs)
      var mk = Environment.GetEnvironmentVariable("MYKIT").Split(',');
      me.Kit = (Kit)Enum.Parse(typeof(Kit), mk[0]);
      if (mk.Length > 1) { me.Role = (Role)Enum.Parse(typeof(Role), mk[1]); me.Def = Defs.Get(me.Role); }
      me.Weapon = Defs.Weapon(me.Role, me.Kit, mk.Length > 2 ? int.Parse(mk[2]) : 0);
    }
    if (Environment.GetEnvironmentVariable("VIEW") != null && Environment.GetEnvironmentVariable("VIEW").StartsWith("3d")) {  // VIEW=3d[,<tilt deg>]: the 3D view (Views/ThreeD)
      var vw = Environment.GetEnvironmentVariable("VIEW").Split(',');
      typeof(ArenaApp).GetField("viewNow", f2).SetValue(app, ViewMode.ThreeD);
      typeof(ArenaApp).GetField("tdLoaded", f2).SetValue(app, true);
      if (vw.Length > 1) typeof(ArenaApp).GetField("tdTiltV", f2).SetValue(app, float.Parse(vw[1], System.Globalization.CultureInfo.InvariantCulture));
      GL.Tris.Clear();  // (a scene's warm-up frame, e.g. CULT or LUNGE, was drawn flat: not under the 3D one)
    }
    AutoCamScene();  // AUTOCAM=<s> (ShotAutoCam.cs)
    CamDragCheck();  // CAMDRAG=1 (ShotCamDrag.cs)
    if (Environment.GetEnvironmentVariable("FPV") != null) {  // FPV=<yaw deg>[,<pitch deg>]: the first-person view, looking that way (FirstPerson.cs)
      var fp = Environment.GetEnvironmentVariable("FPV").Split(',');
      typeof(ArenaApp).GetField("viewNow", f2).SetValue(app, ViewMode.FirstPerson);
      float fyaw = 0f;
      if (fp[0] == "big") { Enemy big = null; foreach (var fe in host.Game.Enemies.Values) if (big == null || fe.Def.Radius > big.Def.Radius) big = fe; if (big != null) fyaw = (big.Disp - me.Disp).Angle; }  // FPV=big: facing the biggest enemy
      else if (fp[0] == "coin") { Coin cn = null; foreach (var fc in host.Game.Coins.Values) if (cn == null || (fc.Disp - me.Disp).Length < (cn.Disp - me.Disp).Length) cn = fc; if (cn != null) { if (Environment.GetEnvironmentVariable("FPVNEAR") != null) { var away = (me.Disp - cn.Disp).Normalized(); me.Pos = me.Disp = cn.Disp + away * float.Parse(Environment.GetEnvironmentVariable("FPVNEAR"), System.Globalization.CultureInfo.InvariantCulture); } fyaw = (cn.Disp - me.Disp).Angle; } }  // FPV=coin: facing the nearest coin or vector pickup
      else if (!float.TryParse(fp[0], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float _) && Enum.TryParse(fp[0], out EnemyType fty)) {  // (a number is a yaw, not an EnemyType's value)  // FPV=<EnemyType>: facing the nearest one (FPVNEAR=<units>: you stand that far from it; FPVBOTTLE=1: a bottle Rioter)
        Enemy near = null; foreach (var fe in host.Game.Enemies.Values) if (fe.Type == fty && (Environment.GetEnvironmentVariable("FPVBOTTLE") == null || Game.BottleRioter(fe)) && (near == null || (fe.Disp - me.Disp).Length < (near.Disp - me.Disp).Length)) near = fe;
        if (near != null) {
          if (Environment.GetEnvironmentVariable("FPVNEAR") != null) { var away = (me.Disp - near.Disp).Normalized(); me.Pos = me.Disp = near.Disp + away * float.Parse(Environment.GetEnvironmentVariable("FPVNEAR"), System.Globalization.CultureInfo.InvariantCulture); }
          fyaw = (near.Disp - me.Disp).Angle;
          if (Environment.GetEnvironmentVariable("FPVFACE") != null) near.Facing = (me.Disp - near.Disp).Angle + float.Parse(Environment.GetEnvironmentVariable("FPVFACE"), System.Globalization.CultureInfo.InvariantCulture) * 0.017453292f;  // FPVFACE=<deg>: it turned that far from facing you
          if (Environment.GetEnvironmentVariable("FPVVARIANT") != null) near.Variant = (EnemyVariant)Enum.Parse(typeof(EnemyVariant), Environment.GetEnvironmentVariable("FPVVARIANT"));  // FPVVARIANT=<EnemyVariant>
        }
      }
      else fyaw = float.Parse(fp[0], System.Globalization.CultureInfo.InvariantCulture) * 0.017453292f;
      typeof(ArenaApp).GetField("fpvYaw", f2).SetValue(app, fyaw);
      if (Environment.GetEnvironmentVariable("FPVHIT") != null) {  // FPVHIT=<deg>[,<age s>]: a hit just came from that way, round from where you look (FirstPersonThreats.cs)
        var fh = Environment.GetEnvironmentVariable("FPVHIT").Split(',');
        var hits = (Array)typeof(ArenaApp).GetField("fpvHits", f2).GetValue(app);
        var h0 = hits.GetValue(0); var ht = h0.GetType();
        ht.GetField("Angle").SetValue(h0, fyaw + float.Parse(fh[0], System.Globalization.CultureInfo.InvariantCulture) * 0.017453292f);
        ht.GetField("Age").SetValue(h0, fh.Length > 1 ? float.Parse(fh[1], System.Globalization.CultureInfo.InvariantCulture) : 0.1f);
        hits.SetValue(h0, 0);
        typeof(ArenaApp).GetField("fpvHitN", f2).SetValue(app, 1);
      }
      if (fp.Length > 1) typeof(ArenaApp).GetField("fpvPitch", f2).SetValue(app, float.Parse(fp[1], System.Globalization.CultureInfo.InvariantCulture) * 0.017453292f);
      if (Environment.GetEnvironmentVariable("FPVWEAPON") != null) foreach (var fw in Defs.Weapons) if (fw.Id.ToString() == Environment.GetEnvironmentVariable("FPVWEAPON")) { me.Weapon = fw; break; }  // FPVWEAPON=<WeaponId>: hold that weapon (its view model)
      if (Environment.GetEnvironmentVariable("FPVKICK") != null) {  // FPVKICK=<1-0>[,<swings>]: the weapon that far into its kick (1 the moment it fires; FirstPersonWeapon.cs)
        var fk = Environment.GetEnvironmentVariable("FPVKICK").Split(',');
        typeof(ArenaApp).GetField("fpvVmKick", f2).SetValue(app, float.Parse(fk[0], System.Globalization.CultureInfo.InvariantCulture));
        if (fk.Length > 1) typeof(ArenaApp).GetField("fpvVmSwings", f2).SetValue(app, int.Parse(fk[1]));
        typeof(ArenaApp).GetField("fpvVmBeat", f2).SetValue(app, 99f);
      }
    }
    var glMat = typeof(ArenaApp).GetField("glMaterial", f2);
    if (glMat.GetValue(app) == null) glMat.SetValue(app, new Material(null));  // (as OnPostRender makes it: without it, everything after the glow pass, enemy shots included, stayed additive)
    HeroFire(me);  // HEROFIRE=<s> (ShotModels.cs)
    if (FxAudit(me)) return;  // FXAUDIT=<file> (ShotFxAudit.cs)
    if (Environment.GetEnvironmentVariable("BOSSLOOP") != null) {  // BOSSLOOP=<name>|<type>|<turn>|<zoom>|<x,y>|<old 0/1>[|<fineness>];...: a picture each, one run
      var ci9 = System.Globalization.CultureInfo.InvariantCulture; var dw9 = typeof(ArenaApp).GetMethod("DrawWorld", f2);
      float tick9 = float.Parse(Environment.GetEnvironmentVariable("BOSSTICK") ?? "9", ci9);  // (BOSSTICK=<s>: how far the clock goes on for each draw; small for an animation's frames)
      foreach (var one in Environment.GetEnvironmentVariable("BOSSLOOP").Split(';')) {
        var q = one.Split('|'); float z = float.Parse(q[3], ci9); var c9 = q[4].Split(',');
        Environment.SetEnvironmentVariable("MODELSHEET", "enemies:" + q[1]); Environment.SetEnvironmentVariable("MODELTURN", q[2]); ArenaApp.BossBlender = ArenaApp.WardenBlender = ArenaApp.HiveBlender = ArenaApp.CultBlender = ArenaApp.InfallBlender = ArenaApp.CourtBlender = ArenaApp.QuarryBlender = ArenaApp.LarderBlender = ArenaApp.SquallBlender = ArenaApp.ZombieBlender = q[5] != "1"; ArenaApp.BossTurn = float.Parse(q[2], ci9); ArenaApp.BossLevel = q.Length > 6 ? int.Parse(q[6]) : -1;
        ModelSheet(me); me.Pos = me.Disp = new V2(0f, 9000f); typeof(ArenaApp).GetMethod("ClearJuice", f2).Invoke(app, null);
        ArenaApp.PenumbralBlender = q[5] != "1";
        typeof(ArenaApp).GetField("camZoom", f2).SetValue(app, z); typeof(ArenaApp).GetField("camFocus", f2).SetValue(app, new V2(float.Parse(c9[0], ci9), float.Parse(c9[1], ci9)));
        for (int k9 = 0; k9 < 2; k9++) { UnityEngine.Time.frameCount += 60; UnityEngine.Time.time += tick9; UnityEngine.Time.unscaledTime += tick9; host.Game.Effects.RemoveAll(q9 => q9.Kind != FxKind.GasLob); GL.Tris.Clear(); dw9.Invoke(app, null); }
        using (var w = new BinaryWriter(File.Create(q[0] + ".tris"))) foreach (var v in GL.Tris) w.Write(v);
        GpuFrames(q[0]);  // (GPU=1: the same through the game's shaders, for gpu.py)
      }
      return;
    }
    if (Environment.GetEnvironmentVariable("DRAWPERF") != null) {  // DRAWPERF=<frames>: time DrawWorld over that many frames (and GL vertices a frame)
      int nf = int.Parse(Environment.GetEnvironmentVariable("DRAWPERF")); var dw = typeof(ArenaApp).GetMethod("DrawWorld", f2);
      dw.Invoke(app, null); var swp = System.Diagnostics.Stopwatch.StartNew(); int v0 = GL.Tris.Count;
      for (int k = 0; k < nf; k++) { UnityEngine.Time.frameCount++; dw.Invoke(app, null); }
      Console.Error.WriteLine("DRAWPERF DrawWorld " + (swp.Elapsed.TotalMilliseconds / nf).ToString("0.00") + " ms, tris/frame " + (GL.Tris.Count - v0) / nf);
      GL.Tris.Clear();
      if (Environment.GetEnvironmentVariable("DRAWPARTS") != null) {  // DRAWPARTS=1: time each of DrawWorldFrame's big steps
        foreach (var mi in typeof(ArenaApp).GetMethods(f2)) {
          if (!mi.Name.StartsWith("Draw") || mi.ReturnType != typeof(void)) continue;
          var ps = mi.GetParameters(); object[] argv;
          if (ps.Length == 0) argv = new object[0];
          else if (ps.Length == 1 && ps[0].ParameterType == typeof(float)) argv = new object[] { 1f };
          else continue;
          if (mi.Name == "DrawWorld" || mi.Name == "DrawWorldFrame" || mi.Name.Contains("Menu") || mi.Name.Contains("Lobby")) continue;
          try {
            var sw2 = System.Diagnostics.Stopwatch.StartNew(); for (int k = 0; k < 5; k++) mi.Invoke(app, argv); double ms2 = sw2.Elapsed.TotalMilliseconds / 5;
            if (ms2 > 1.0) Console.Error.WriteLine("PART " + ms2.ToString("0.0") + " ms " + mi.Name);
          } catch { }
          GL.Tris.Clear();
        }
      }
    }
    atLast?.Invoke();
    typeof(ArenaApp).GetMethod("DrawWorld", f2).Invoke(app, null);
    Ui.Init();
    Event.current = new Event { mousePosition = new Vector2 { x = -100, y = -100 } };
    mode = args.Length > 4 ? args[4] : "hud";
    if (Environment.GetEnvironmentVariable("MASTERY") != null) {
      Func<string, int> U0 = n => Array.FindIndex(Upgrades.All, u => u.Name == n);
      host.Game.GrantUpgrade(1, U0("Shockwave")); host.Game.GrantUpgrade(1, U0("Blink"));
      float[] xs = { 900f, 420f, 130f, 0f, 20f };
      for (int k = 0; k < 5; k++) if (me.Slots[k].Id != AbilityId.None) me.MasteryXp[me.Slots[k].Id] = xs[k];
      host.Game.MasteryToasts.Add(new MasteryToast { Ability = me.Slots[1].Id, Level = 3, T = 2f });
      if (Environment.GetEnvironmentVariable("HOVER") != null) Event.current.mousePosition = new Vector2 { x = 500, y = 400 };
    }
    if (Environment.GetEnvironmentVariable("PICKHELD") != null) {  // PICKHELD=1: a level-up won mid-fight between waves, its cards held while enemies are near (Game.PickHeld)
      var pg = host.Game; pg.State = MatchState.Intermission; pg.StateTimer = 12f; me.Offer = new[] { 0, 1, 2 }; me.PendingPicks = 2;
      if (!pg.PickHeld(me)) Console.Error.WriteLine("PICKHELD: no awake enemy near you in this scene");
    }
    if (Environment.GetEnvironmentVariable("WAVECLEARED") != null) {  // the between-waves box: WAVECLEARED=1 (waiting), =auto (everyone on auto-ready), =boss (the boss is next), =beaten (the boss was just beaten)
      var wg = host.Game; string wc = Environment.GetEnvironmentVariable("WAVECLEARED");
      wg.State = MatchState.Intermission; wg.Wave = Environment.GetEnvironmentVariable("WCWAVE") != null ? int.Parse(Environment.GetEnvironmentVariable("WCWAVE")) : wc == "boss" || wc == "beaten" ? 5 : 4; wg.BossSlot = wc == "beaten"; wg.Leg = 1;  // (a Campaign: both legs of the wave cleared; boss: the boss comes next; beaten: it was just beaten; WCWAVE=<n>: the wave just cleared)
      wg.ProfileOverride = new Profile(); wg.StateTimer = 3.2f; wg.Me.Offer = null;
      var rep = new WaveSummary { Wave = wg.Wave, ClearTime = 42f, ScoreGain = 120 };
      int wi = 0; foreach (var wp in wg.Players.Values) { rep.Lines.Add(new WaveLine { Id = wp.Id, Kills = new[] { 18, 21, 13 }[wi % 3], Damage = new[] { 2140f, 2880f, 1310f }[wi % 3], Taken = new[] { 0f, 96f, 22f }[wi % 3], Awards = new[] { WaveAward.Untouched, WaveAward.MostDamage | WaveAward.MostKills, WaveAward.Reviver }[wi % 3] }); wp.AutoReady = wc == "auto"; wp.Ready = wi == 1; wi++; }
      rep.Chests = 2; rep.Lines[0].Vectors = 46; rep.Lines[0].Elites = 2; rep.Lines[0].Levels = 1;
      foreach (var wl in rep.Lines) { wl.Dealt[0] = wl.Damage * 0.62f; wl.Dealt[1] = wl.Damage * 0.31f; wl.Dealt[3] = wl.Damage * 0.07f; if (wl.Taken > 0f) { wl.HurtBy.Add(new System.Collections.Generic.KeyValuePair<string, float>("Shiv", wl.Taken * 0.6f)); wl.HurtBy.Add(new System.Collections.Generic.KeyValuePair<string, float>("Taser Guard", wl.Taken * 0.3f)); wl.HurtBy.Add(new System.Collections.Generic.KeyValuePair<string, float>("Swarmer", wl.Taken * 0.1f)); } }
      if (Environment.GetEnvironmentVariable("WCHURT") != null) rep.Lines[0].Taken = 74f;  // WCHURT=1: you took damage (Hurt most by lists it)
      if (Environment.GetEnvironmentVariable("WCHURT") != null) { rep.Lines[0].Awards = WaveAward.None; rep.Lines[0].HurtBy.Add(new System.Collections.Generic.KeyValuePair<string, float>("Shiv", 44f)); rep.Lines[0].HurtBy.Add(new System.Collections.Generic.KeyValuePair<string, float>("Taser Guard", 22f)); rep.Lines[0].HurtBy.Add(new System.Collections.Generic.KeyValuePair<string, float>("Swarmer", 8f)); }  // (the right column: tiles and the kills by type)
      var wkinds = new[] { EnemyType.Swarmer, EnemyType.Grunt, EnemyType.TaserGuard, EnemyType.Shiv, EnemyType.Brute };
      int[] wcounts = { 9, 6, 3, 2, 1 };
      int wnk = Environment.GetEnvironmentVariable("WCKINDS") != null ? int.Parse(Environment.GetEnvironmentVariable("WCKINDS")) : wkinds.Length;  // WCKINDS=<n>: that many types killed (more than fit: the "+n more" line)
      for (int k = 0; k < wnk; k++) rep.Kinds.Add(new WaveKill { Type = k < wkinds.Length ? wkinds[k] : (EnemyType)(k * 7 + 3), Count = k < wcounts.Length ? wcounts[k] : 1 });
      GradeScene(rep);  // GRADE=<grade> (ShotSkill.cs)
      wg.WaveReport = rep;
      // WCT=<seconds>: that long since the box appeared (its 0.35 s drop-in); settled by default (the preview's clock doesn't move).
      float wct = Environment.GetEnvironmentVariable("WCT") != null ? float.Parse(Environment.GetEnvironmentVariable("WCT"), System.Globalization.CultureInfo.InvariantCulture) : 1f;
      if (Time.unscaledTime < 5f) Time.unscaledTime = 5f;  // (a negative birth time reads as "not up yet")
      set("wcBorn", Time.unscaledTime - wct); set("wcWave", wg.Wave);
      // WCINTRO=<seconds>: that long since the WAVE CLEARED banner began (0.3-2.2 the banner, 2.2-2.75 the dock, then the card's keys); done by default.
      float wcin = Environment.GetEnvironmentVariable("WCINTRO") != null ? float.Parse(Environment.GetEnvironmentVariable("WCINTRO"), System.Globalization.CultureInfo.InvariantCulture) : 10f;
      set("wcIntroWave", wg.Wave); set("wcIntroAt", Time.unscaledTime - wcin);
      if (Environment.GetEnvironmentVariable("WCREPORT") != null || Environment.GetEnvironmentVariable("WCSTEP") != null) set("wcReport", true);  // WCREPORT=1: the full wave report (the card's Wave report key)
      if (Environment.GetEnvironmentVariable("WCSTEP") != null) set("wcStep", int.Parse(Environment.GetEnvironmentVariable("WCSTEP")));  // WCSTEP=0|2: the report's Results or Next wave tab (Next wave needs EXPANDVOTE=<rooms> EXPANDCHIP=1)
      if (Environment.GetEnvironmentVariable("WCMIN") != null) { set("wcMin", true); set("wcMinWas", true); }  // WCMIN=1: minimized to the chip in the top-left corner
      if (Environment.GetEnvironmentVariable("WCSTATUS") != null) {  // WCSTATUS=pbslr-: each player's status chip in id order (picking, building, shopping, looting, ready, none)
        var wids = new System.Collections.Generic.List<int>(wg.Players.Keys); wids.Sort(); string ws = Environment.GetEnvironmentVariable("WCSTATUS");
        for (int k = 0; k < wids.Count && k < ws.Length; k++) { var wp = wg.Players[wids[k]]; int si = "-pbslr".IndexOf(ws[k]); wp.Break = (BreakStatus)Math.Max(0, si); wp.Ready = ws[k] == 'r'; wp.AutoReady = false; }
      }
    }
    if (Environment.GetEnvironmentVariable("PATHOFFER") != null) { host.Game.PathOffer = Environment.GetEnvironmentVariable("PATHOFFER") == "bazaar" ? new[] { PathId.Bazaar, PathId.EliteGauntlet } : Environment.GetEnvironmentVariable("PATHOFFER") == "4" ? new[] { PathId.Fogbound, PathId.NarrowPass } : Environment.GetEnvironmentVariable("PATHOFFER") == "3" ? new[] { PathId.FrozenLake, PathId.BloodMoon } : Environment.GetEnvironmentVariable("PATHOFFER") == "2" ? new[] { PathId.BurningGrounds, PathId.Sanctuary } : new[] { PathId.SwarmFields, PathId.EliteGauntlet }; host.Game.State = MatchState.Intermission; host.Game.Route.Add(PathId.SniperRidge); }
    if (Environment.GetEnvironmentVariable("EXPANDVOTE") != null) {  // EXPANDVOTE=<rooms already bought>: the Expanding arena's building round (ExpansionUi.cs)
      var eg = host.Game; eg.Diff.Set(DiffKnob.ArenaExpanding, 1f); eg.State = MatchState.Intermission;  // (free building: the team vote is gone)
      string gridEnv = Environment.GetEnvironmentVariable("GRID");  // GRID=1: a Grid run (GridRooms.cs, PieceShapes.cs); GRIDCARDS=tril,tetl:burninggrounds+combat+loot_piece+oneway,mono:combat,shop,... the hand (piece[:floor][+combat] or a service card); GRIDSEL=n the picked slot; MOUSE=x,y the pointer; EXPANDBUILT=x,y,w,h;... rooms already built
      if (gridEnv != null) {
        eg.RoomsUp = true; eg.LayoutAge = 5f; if (!eg.Expanded.Exists(Expansion.IsGridCore)) { eg.Expanded.AddRange(Expansion.GridCore()); eg.Openings.AddRange(Expansion.GridCoreCuts()); }  // (the core a Grid run starts with, once)
        if (Environment.GetEnvironmentVariable("GRIDMINI") != null && Expansion.GridMinisWaiting(eg.Expanded) == 0) { var gmr = Expansion.GridMiniFor(3, 0, eg.Expanded, eg.Nodes); if (gmr.HasValue) { var gq = gmr.Value; gq.Mini = (byte)eg.MiniBossNow(); eg.Expanded.Add(gq); } }  // GRIDMINI=1: a mini-boss room waiting on the lattice (GridPieces.cs)
        if (Environment.GetEnvironmentVariable("GRIDNODES") != null)  // GRIDNODES=1: a shrine room and a relic room waiting on the lattice (Docs/NodeRooms.md)
          foreach (var gk in new[] { NodeKind.Shrine, NodeKind.Relic }) if (Expansion.NodeRoomsWaiting(eg.Expanded, eg.Nodes, gk) == 0) { var gnr = Expansion.GridNodeRoomFor(3, 0, gk, eg.Expanded, eg.Nodes, out MapNode gnd); if (gnr.HasValue) { if (gk == NodeKind.Relic) gnd.Rule = (byte)((int)Relics.NextOfFaction(0, eg.Nodes) + 1); eg.Expanded.Add(gnr.Value); eg.Nodes.Add(gnd); } }
        string gow = Environment.GetEnvironmentVariable("ONEWAY");  // ONEWAY=<shape>: a One-way piece built first, at the spot with the most one-way doors (OneWayDoors.cs)
        if (gow != null) {
          var owShape = (PieceShape)Enum.Parse(typeof(PieceShape), gow, true); System.Collections.Generic.List<ExpansionRoom> owBest = null; int owMost = 0;
          foreach (var oo in Expansion.PlacementsFor(eg.Expanded, owShape)) { var ol = new System.Collections.Generic.List<ExpansionRoom>(eg.Expanded); foreach (var orr in oo.Rooms) { var o2 = orr; o2.OneWay = true; o2.Owner = 1; ol.Add(o2); } int on = System.Linq.Enumerable.Count(Expansion.Build(ol, eg.Openings).Doors, dd => dd.Pass != 0); if (on > owMost) { owMost = on; owBest = ol; } }
          if (owBest != null) { eg.Expanded.Clear(); eg.Expanded.AddRange(owBest); typeof(Game).GetField("expWorld", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).SetValue(eg, null); }
        }
        var gcards = Environment.GetEnvironmentVariable("GRIDCARDS") ?? "mono,domino,tril,tett:burninggrounds,shop";
        int gi = 0;
        foreach (var gc in gcards.Split(',')) {
          if (gc.Length == 0 || gi >= eg.Me.Hand.Length) continue;
          var gp = gc.Split(':'); PieceShape piece; PieceCard rc; int gmods = 0;
          if (gp.Length > 1) foreach (var gmod in gp[1].Split('+')) {  // modifiers: a floor name and/or combat, e.g. tetl:burninggrounds+combat
            PathId pf;
            if (gmod.Equals("combat", StringComparison.OrdinalIgnoreCase)) gmods = PieceMods.Combat.Set(gmods, 1);
            else if (gmod.Equals("oneway", StringComparison.OrdinalIgnoreCase)) gmods = PieceMods.OneWay.Set(gmods, 1);
            else if (gmod.StartsWith("loot", StringComparison.OrdinalIgnoreCase)) { ChestKind lk = ChestKind.Gold; if (gmod.Length > 5) Enum.TryParse(gmod.Substring(5), true, out lk); gmods = PieceMods.Loot.Set(gmods, (int)lk + 1); }  // loot or loot_<chestkind>
            else if (Enum.TryParse(gmod, true, out pf)) gmods = PieceMods.Floor.Set(gmods, (int)pf);
            else Console.Error.WriteLine("GRIDCARDS: no modifier " + gmod);
          }
          if (Enum.TryParse(gp[0], true, out piece) && Enum.IsDefined(typeof(PieceShape), piece)) eg.Me.Hand[gi++] = (int)Expansion.MakePieceCardMods(piece, gmods);
          else if (Enum.TryParse(gp[0], true, out rc)) eg.Me.Hand[gi++] = (int)rc;
          else Console.Error.WriteLine("GRIDCARDS: no piece " + gc);
        }
        if (Environment.GetEnvironmentVariable("GRIDSEL") != null) typeof(ArenaApp).GetField("expGridSlot", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).SetValue(app, int.Parse(Environment.GetEnvironmentVariable("GRIDSEL")));
        var gm = Environment.GetEnvironmentVariable("MOUSE"); if (gm != null) { var xy = gm.Split(','); Event.current.mousePosition = new Vector2(float.Parse(xy[0]), float.Parse(xy[1])); }
      }
      int bought = int.Parse(Environment.GetEnvironmentVariable("EXPANDVOTE"));
      if (!eg.Expanded.Exists(Expansion.IsGridCore)) { eg.Expanded.InsertRange(0, Expansion.GridCore()); eg.Openings.AddRange(Expansion.GridCoreCuts()); }  // (every Expanding map starts from its core)
      for (int k = 0; k < bought; k++) { var bo = Expansion.PlacementsFor(eg.Expanded, k % 2 == 0 ? PieceShape.Domino : PieceShape.Mono); if (bo.Count > 0) { var bp = bo[(k * 5) % bo.Count]; foreach (var br0 in bp.Rooms) { var b1 = br0; b1.Owner = 1 + k % 2; eg.Expanded.Add(b1); } } }  // EXPANDVOTE=<n>: n pieces placed
      string ebuilt = Environment.GetEnvironmentVariable("EXPANDBUILT");  // EXPANDBUILT=x,y,w,h;...: plain boxes on the map first, owner 1
      if (ebuilt != null) foreach (var part in ebuilt.Split(';')) { var q = Array.ConvertAll(part.Split(','), int.Parse); string bw = null; var br = Box(q[0], q[1], q[2], q[3]); if (br.HasValue) { var b2 = br.Value; b2.Owner = 1; eg.Expanded.Add(b2); } else Console.Error.WriteLine("EXPANDBUILT " + part + ": " + bw); }

      if (gridEnv != null) PutRoomsOn(eg);  // ROOMSON=foundry,mint,...: buff rooms that are on (ShotBuffRooms.cs)
      if (gridEnv != null) typeof(Game).GetField("expWorld", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).SetValue(eg, null);  // (the rooms just added show)
      eg.StateTimer = 8f; eg.ExpandOpen = true;  // the round is open
      if (Environment.GetEnvironmentVariable("EXPANDMIDWAVE") != null) { eg.State = MatchState.Fighting; eg.ExpandOpen = false; eg.Wave = 7; eg.RoomsUp = true; eg.BreachAge = 12f; MockBreachRooms(eg); }  // EXPANDMIDWAVE=1: the draw screen mid-wave (Open wall only; a breach wave, so its breaches show)
      if (Environment.GetEnvironmentVariable("MYSTERY") != null) { eg.Wave = Math.Max(eg.Wave, 3); var mfl2 = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance; typeof(Game).GetMethod("RollMysteryDoors", mfl2).Invoke(eg, null); if (eg.MysteryDoors.Count < 2) typeof(Game).GetMethod("RollMysteryDoors", mfl2).Invoke(eg, null); MysteryTiersForShot(eg); if (eg.MysteryDoors.Count > 0 && Environment.GetEnvironmentVariable("MYSTERYSAVED") != null) { var smd = eg.MysteryDoors[0]; smd.Saver = eg.MyId; eg.MysteryDoors[0] = smd; } }  // MYSTERY=1: mystery doors on the draw screen's map too (MYSTERYSAVED=1: the first one yours, saved)
      int pk = 0;
      foreach (var pl in eg.Players.Values) pl.Vectors = 30 + 8 * pk++;
      // EXPANDCHIP=1: the round open with its window shut (the wave card's Build); otherwise the window is open
      if (Environment.GetEnvironmentVariable("EXPANDCHIP") != "1") typeof(ArenaApp).GetField("expOpen", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).SetValue(app, true);
      {  // BUILDAGE=<s>: the build screen <s> seconds after it opened (BuildMotion.cs; settled by default); WALLETSPEND=n,s: n vectors spent s seconds ago
        var bfm = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance; var cim = System.Globalization.CultureInfo.InvariantCulture;
        float bage = Environment.GetEnvironmentVariable("BUILDAGE") != null ? float.Parse(Environment.GetEnvironmentVariable("BUILDAGE"), cim) : 99f;
        typeof(ArenaApp).GetField("buildDrawnT", bfm).SetValue(app, Time.unscaledTime);
        typeof(ArenaApp).GetField("buildOpenT0", bfm).SetValue(app, Time.unscaledTime - bage);
        string ws = Environment.GetEnvironmentVariable("WALLETSPEND");
        if (ws != null && eg.Me != null) {
          var wq = Array.ConvertAll(ws.Split(','), v => float.Parse(v, cim));
          int have = eg.Me.Vectors;
          typeof(ArenaApp).GetField("walletLast", bfm).SetValue(app, have);
          typeof(ArenaApp).GetField("walletDelta", bfm).SetValue(app, -(int)wq[0]);
          typeof(ArenaApp).GetField("walletFrom", bfm).SetValue(app, have + wq[0]);
          typeof(ArenaApp).GetField("walletT0", bfm).SetValue(app, Time.unscaledTime - wq[1]);
        }
      }
      string drawAt = Environment.GetEnvironmentVariable("EXPANDDRAW");  // EXPANDDRAW=x,y,w,h: the build screen with the tool's two points there (a portal pair's ends)
      if (drawAt != null) {
        var dq = drawAt.Split(','); var ci = System.Globalization.CultureInfo.InvariantCulture;
        var bf = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
        float dx0 = float.Parse(dq[0], ci), dy0 = float.Parse(dq[1], ci), dw0 = float.Parse(dq[2], ci), dh0 = float.Parse(dq[3], ci);
        typeof(ArenaApp).GetField("expDrawing", bf).SetValue(app, true);
        typeof(ArenaApp).GetField("expA", bf).SetValue(app, new V2(dx0, dy0));
        typeof(ArenaApp).GetField("expB", bf).SetValue(app, new V2(dx0 + dw0, dy0 + dh0));
        string dz = Environment.GetEnvironmentVariable("EXPANDZOOM");  // EXPANDZOOM=z,x,y: the draw map zoomed z times on that world point
        if (dz != null) { var zq = Array.ConvertAll(dz.Split(','), v => float.Parse(v, ci)); typeof(ArenaApp).GetField("expZoom", bf).SetValue(app, zq[0]); typeof(ArenaApp).GetField("expViewC", bf).SetValue(app, new V2(zq[1], zq[2])); }
        if (Environment.GetEnvironmentVariable("EXPANDGATEMODE") != null) {  // EXPANDGATEMODE=1: the draw screen in Gate mode (one gate already fitted); MOUSE over a door to point at it
          typeof(ArenaApp).GetField("expGateMode", bf).SetValue(app, true);
          eg.GateFits.Add(Gates.Of(eg.ExpansionWorld.Doors[0]));
        }
        string kitsEnv = Environment.GetEnvironmentVariable("KITS");  // KITS=shop,FrozenLake,...: your room kits (a Shop kit, or a floor kit by PathId), for the Rooms tab
        if (kitsEnv != null) foreach (var kn in kitsEnv.Split(',')) eg.RoomTokens.Add(kn == "shop" ? new RoomToken { Kind = RoomKind.Shop } : new RoomToken { Kind = RoomKind.Floor, Floor = (PathId)Enum.Parse(typeof(PathId), kn) });
        string stashEnv = Environment.GetEnvironmentVariable("STASH");  // STASH=teleporters,turrets,landmines,slow fields: your stash (Market.cs), for the Constructables list
        if (stashEnv != null && eg.Me != null) { var sq = Array.ConvertAll(stashEnv.Split(','), int.Parse); for (int si = 0; si < sq.Length && si < eg.Me.Stash.Length; si++) eg.Me.Stash[si] = (byte)sq[si]; }
        if (Environment.GetEnvironmentVariable("EXPANDLINK") != null) {  // EXPANDLINK=1: the draw screen in Portal mode with the best pair placed (and one pair already built)
          typeof(ArenaApp).GetField("expLinkMode", bf).SetValue(app, true);
          var first = Expansion.BestLink(eg.ExpansionWorld, 0);
          if (first.HasValue) { eg.Links.Add(first.Value); typeof(Game).GetField("expWorld", bf).SetValue(eg, null); }
          var next = Expansion.BestLink(eg.ExpansionWorld, eg.Links.Count);
          var lm = Environment.GetEnvironmentVariable("MOUSE");  // MOUSE=x,y: nothing placed yet, the mouse there (the tool's wall-spot ghost)
          if (lm != null) { var lxy = lm.Split(','); Event.current.mousePosition = new Vector2(float.Parse(lxy[0], ci), float.Parse(lxy[1], ci)); }
          else if (next.HasValue) { typeof(ArenaApp).GetField("expA", bf).SetValue(app, next.Value.A); typeof(ArenaApp).GetField("expB", bf).SetValue(app, next.Value.B); }
        }
      }
    }
    if (Environment.GetEnvironmentVariable("EXPANDSHOP") != null) {  // EXPANDSHOP=1: the shop is open in the Expanding arena and you're not in the shop room (hint banner); EXPANDSHOP=2: you're in it (the shop)
      var xg = host.Game; xg.Diff.Set(DiffKnob.ArenaExpanding, 1f); xg.State = MatchState.Intermission; xg.RoomsUp = true;
      bool atBlackMarket = Environment.GetEnvironmentVariable("EXPANDSHOP") == "3";  bool atArms = Environment.GetEnvironmentVariable("EXPANDSHOP") == "4";  // EXPANDSHOP=4: the Arms Dealer (ArmsDealer.cs; MODSHELD=a,b gives you those mods first)  // EXPANDSHOP=3: you're in the vendor's room (the Black Market); with CARDS=1 its room cards too (Pieces.cs); SHOPCAT=0|1 opens a category
      string xw; var xr = Box(1600, 300, 600, 300).Value; xr.Kind = atArms ? RoomKind.Arms : atBlackMarket ? RoomKind.BlackMarket : RoomKind.Shop; xg.Expanded.Add(xr); typeof(Game).GetField("expWorld", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).SetValue(xg, null);
      var xa = Array.Find(xg.CurrentWorld.Areas, a => a.Kind == xr.Kind);  // (the scene may have rooms of its own: find the shop's)
      foreach (var pl in xg.Players.Values) { pl.Vectors = 180; pl.Vectors = 40; pl.Pos = pl.Disp = Environment.GetEnvironmentVariable("EXPANDSHOP") != "1" ? xa.Mid : new V2(800f, 450f); if (Environment.GetEnvironmentVariable("CARDS") != null) { pl.Hand[0] = (int)PieceCard.Box; pl.Hand[1] = (int)PieceCard.Hall; } }
      if (Environment.GetEnvironmentVariable("MODSHELD") != null) foreach (var mn in Environment.GetEnvironmentVariable("MODSHELD").Split(',')) { int mi = Array.FindIndex(Upgrades.All, u => u.Name == mn); if (mi >= 0) xg.GrantUpgrade(xg.MyId, mi); else Console.Error.WriteLine("MODSHELD: no upgrade " + mn); }
      if (Environment.GetEnvironmentVariable("SHOPCAT") != null) typeof(ArenaApp).GetField("shopCat", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).SetValue(app, int.Parse(Environment.GetEnvironmentVariable("SHOPCAT")));
      typeof(Game).GetMethod("OpenShop", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).Invoke(xg, null);
    }
    if (Environment.GetEnvironmentVariable("PATHOFFER") != null || Environment.GetEnvironmentVariable("PATHON") != null || Environment.GetEnvironmentVariable("EXPANDVOTE") != null || Environment.GetEnvironmentVariable("EXPANDSHOP") != null || Environment.GetEnvironmentVariable("WAVECLEARED") != null || mode == "picker" || Environment.GetEnvironmentVariable("DRILL") != null) { Event.current.type = EventType.Repaint; set("glMaterial", new Material(null)); GL.ToUi = true; }
    if (Environment.GetEnvironmentVariable("WARDENTRANS") != null) set("hudT", 1f);  // the boss bar shown (a short scene starts with the HUD faded out)
    if (Environment.GetEnvironmentVariable("HUDT") != null) { float ht = float.Parse(Environment.GetEnvironmentVariable("HUDT")); set("miniT", ht); }  // (the corner HUD easing in; the full console is retired)
    if (Environment.GetEnvironmentVariable("HUDMODE") != null) { int hm = int.Parse(Environment.GetEnvironmentVariable("HUDMODE")); set("hudMode", hm); set("miniT", hm < 2 ? 1f : 0f); }  // HUDMODE=0 corner (default), 1 on the player, 2 hidden
    var vtxBy = new System.Collections.Generic.Dictionary<string, int>();  // VTXTRACE=1: the frame's top vertex sources, printed (GL.Trace in Stubs.cs)
    if (Environment.GetEnvironmentVariable("VTXTRACE") != null) Gl.Batched = false;  // (the trace reads each vertex's call stack: GL immediate mode, GlBatch.cs)
    if (Environment.GetEnvironmentVariable("VTXTRACE") != null) GL.Trace = () => { var st = new System.Diagnostics.StackTrace(3, false); string key = ""; for (int fi = 0; fi < Math.Min(int.Parse(Environment.GetEnvironmentVariable("VTXDEPTH") ?? "5"), st.FrameCount); fi++) key += st.GetFrame(fi).GetMethod().Name + " < "; int c0; vtxBy.TryGetValue(key, out c0); vtxBy[key] = c0 + 1; };
    if (GL.Trace != null) { int keep = GL.Tris.Count; Event.current = new Event { mousePosition = new Vector2 { x = -100, y = -100 } }; typeof(ArenaApp).GetMethod("DrawWorld", f2).Invoke(app, null); GL.Tris.RemoveRange(keep, GL.Tris.Count - keep); GL.Trace = null; }  // (one world frame traced; the shot itself drawn as usual below)
    // WIKISCREEN=<query>[,<page>]: the wiki as a screen over any mode (WikiPick.cs); WIKISHELF=<n> its shelf (0 All, 6 Bosses...), WIKISEL=<row> the selection. WIKIPICK=x,y: the Wiki key held with the pointer
    // there (the eyedropper): a first pass finds the text under it, as the game's frame before does, then is dropped.
    var wikiPickEnv = Environment.GetEnvironmentVariable("WIKIPICK");
    // WIKIBOSS=<EnemyType>,<health 0-1>: a boss alive at that health (the wiki dock's THIS FIGHT, WikiDock.cs; with WIKISCREEN and 2 players).
    if (Environment.GetEnvironmentVariable("WIKIBOSS") != null) { var wb = Environment.GetEnvironmentVariable("WIKIBOSS").Split(','); var be = (Enemy)typeof(Game).GetMethod("SpawnEnemyAt", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(host.Game, new object[] { (EnemyType)Enum.Parse(typeof(EnemyType), wb[0]), new V2(640f, 300f), 0f, 0, false }); be.Hp = be.MaxHp * float.Parse(wb[1], System.Globalization.CultureInfo.InvariantCulture); }
    if (Environment.GetEnvironmentVariable("PERFPICK") != null) { Event.current.type = EventType.Repaint; typeof(ArenaApp).GetMethod("DrawScreens", f2).Invoke(app, null); }  // Shift+F3's window over the run (ShotPerfPick.cs)
    if (Environment.GetEnvironmentVariable("WIKISCREEN") != null) { var wq = Environment.GetEnvironmentVariable("WIKISCREEN").Split(','); set("sounds", System.Runtime.Serialization.FormatterServices.GetUninitializedObject(typeof(SoundBank))); typeof(ArenaApp).GetMethod("OpenWiki", f2).Invoke(app, new object[] { wq.Length > 1 ? Wiki.Find(wq[1]) : null }); set("wikiQuery", wq[0]); set("wikiOpenedAt", -100f); if (Environment.GetEnvironmentVariable("WIKISHELF") != null) set("wikiShelf", int.Parse(Environment.GetEnvironmentVariable("WIKISHELF"))); if (Environment.GetEnvironmentVariable("WIKISEL") != null) set("wikiSel", int.Parse(Environment.GetEnvironmentVariable("WIKISEL"))); }
    if (wikiPickEnv != null) { var wp = wikiPickEnv.Split(','); set("wikiPicking", true); Event.current.mousePosition = new Vector2(float.Parse(wp[0]), float.Parse(wp[1])); Input.mousePosition = new Vector3(float.Parse(wp[0]), Screen.height - float.Parse(wp[1]), 0f);
      int tris0 = GL.Tris.Count, log0 = GUI.Log.Count; Event.current.type = EventType.Repaint;
      typeof(ArenaApp).GetMethod("PickBeginGui", f2).Invoke(app, null); DrawMode(); typeof(ArenaApp).GetMethod("PickEndGui", f2).Invoke(app, null);
      GL.Tris.RemoveRange(tris0, GL.Tris.Count - tris0); GUI.Log.RemoveRange(log0, GUI.Log.Count - log0);
      typeof(ArenaApp).GetMethod("PickBeginGui", f2).Invoke(app, null); Event.current.type = EventType.Repaint; typeof(ArenaApp).GetMethod("WikiPickBeginGui", f2).Invoke(app, null); }
    PreviewTurn();  // PREVIEWTURN=<deg>, PREVIEWSPIN=0 (ShotScope.cs)
    bool gpuMenu = GpuMenu(mode);  // (ShotGpu.cs)
    DrawMode();
    if (wikiPickEnv != null) typeof(ArenaApp).GetMethod("PickEndGui", f2).Invoke(app, null);
    if (Environment.GetEnvironmentVariable("WIKISCREEN") != null) { Event.current.type = EventType.Repaint; set("glMaterial", new Material(null)); GL.ToUi = true; typeof(ArenaApp).GetMethod("DrawScreens", f2).Invoke(app, null); GL.ToUi = false; }  // (GL.ToUi: a page's live model, WikiDossier.cs)
    if (wikiPickEnv != null) { Event.current.type = EventType.Repaint; typeof(ArenaApp).GetMethod("DrawWikiPickTag", f2).Invoke(app, null); }
    UiEdPreview();  // UIED=: the UI Editor over the mode (ShotUiEditor.cs)
    if (vtxBy.Count > 0) { Console.WriteLine("vertices {0}", System.Linq.Enumerable.Sum(vtxBy.Values)); foreach (var kv in System.Linq.Enumerable.Take(System.Linq.Enumerable.OrderByDescending(vtxBy, k => k.Value), 14)) Console.WriteLine("  {0,7} {1}", kv.Value, kv.Key); }
    Event.current.type = EventType.Repaint; typeof(ArenaApp).GetMethod("DrawCabEdges", f2).Invoke(app, null);  // the cabinet menus' soft edges, as ArenaApp.OnGUI draws them (CrtWindows.cs)
    GpuFrames(args[0], gpuMenu);  // GPU=1 (ShotGpu.cs)
    using (var w = new BinaryWriter(File.Create(args[0] + ".tris"))) foreach (var v in GL.Tris) w.Write(v);
    File.WriteAllLines(args[0] + ".ui", GUI.Log.ToArray());
    Console.WriteLine("state {0} wave {1}, tris {2}, ui items {3}", host.Game.State, host.Game.Wave, GL.Tris.Count / 18, GUI.Log.Count);
    CostAudit();  // COSTAUDIT=<shard>/<shards> (ShotAudit.cs)
    PerfBuild();  // PERFBUILD=<frames>: a build round, a piece placed (ShotPerfBuild.cs)
    PerfRun();
    RelayCheck();  // RELAY=<boss,...|all>: the themed arena laid in part against laid whole (ShotRelay.cs)
    UiPerf();  // UIPERF=<frames>: the UI's cost a frame (ShotPerf.cs)
    ClipFrames();
    host.Leave(""); foreach (var c in others) c.Leave("");
  }
}
