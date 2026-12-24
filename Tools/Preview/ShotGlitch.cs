using System; using System.Globalization; using System.Reflection; using Arena; using UnityEngine;

partial class Shot {
  /// ARGLITCH=early|late|crash|load[,<s>]: the Warden's arena slipping between waves (a wave cleared at 0 s), crashing as he dies at 0 s, or rendering in from
  /// 0 s (Game/Views/Arena/ArenaGlitch.cs). Use with GPU=1 VIEW=3d WALLBOSS=Warden MOCKFIGHT=1
  /// NINJA=0 HUDMODE=2 MAPVIEW=2,2,1 ZOOM=1.5 CAMAT=800,440 shot.sh x hud 1 1 3, then gpu.py x -o.
  /// ARGLITCH=run:<wave>[,<s>]: the run's own state instead, so the game starts it all (ArenaCrash.cs): track wave <wave> (the one before a boss) is cleared at 0 s, its boss
  /// comes at 1.5 s and dies at 2.5 s, the next wave starts at 5.7 s. ARGLITCH=start: a new run, wave 1 at 2 s. REDUCED=1: with Reduced effects.
  /// ARGLITCH=none: everything in pieces but nothing slipping, against ARGLITCH=off (with WALLBOSS=ReaperOfDusk, the two should look the same).
  /// ARGLITCH=walk[,<s>]: nothing glitching but round you, walking behind a wall and back (ArenaSteps.cs): WALLOPENS=Soft|Blocks|Rows|Hologram, STEPS=None|Tiles|Patch|Sparks.
  /// GLITCHCLIP=<from>:<to>:<frames a second>[:<keep every nth>]: x-000.gpu, x-001.gpu, ... for a clip (gpu.py draws them all in one go).
  static float F(string s) => float.Parse(s, CultureInfo.InvariantCulture);
  static string glitchScene; static V2[] glitchAt;

  static void GlitchScene() {
    var env = Environment.GetEnvironmentVariable("ARGLITCH"); if (env == null) return;
    var part = env.Split(','); glitchScene = part[0].Split(':')[0];
    if (glitchScene == "run") glitchWave = int.Parse(part[0].Split(':')[1]);
    ArenaApp.ArByHand = glitchScene != "run" && glitchScene != "start";
    var g = host.Game; g.Bullets.Clear(); g.Enemies.Clear(); g.Zones.Clear();
    if (Environment.GetEnvironmentVariable("REDUCED") != null) set("fxReduced", true);
    var opens = Environment.GetEnvironmentVariable("WALLOPENS"); if (opens != null) ArenaApp.PvOpens = (ArenaApp.PvOpening)Enum.Parse(typeof(ArenaApp.PvOpening), opens);
    var steps = Environment.GetEnvironmentVariable("STEPS"); if (steps != null) ArenaApp.ArSteps = (ArenaApp.ArStepLook)Enum.Parse(typeof(ArenaApp.ArStepLook), steps);
    glitchBossAt = ArenaApp.ArCrashAt = new V2(985f, 440f); ArenaApp.ArLoadFrom = new V2(800f, 440f);
    if (glitchScene == "crash") GlitchBoss(EnemyType.Warden);
    glitchAt = new V2[8]; int k = 0; foreach (var p in g.Players.Values) glitchAt[p.Id & 7] = p.Id == g.MyId ? new V2(790f, 480f) : k++ == 0 ? new V2(690f, 385f) : new V2(590f, 470f);
    if (glitchScene == "walk") foreach (var p in g.Players.Values) if (p.Id != g.MyId) glitchAt[p.Id & 7] += new V2(420f, 0f);  // (out of the way)
    GlitchAt(part.Length > 1 ? F(part[1]) : -0.5f);
  }

  static int glitchWave; static V2 glitchBossAt;
  static void GlitchBoss(EnemyType b) {
    int w = host.Game.Wave; host.Game.Wave = 1;  // (a late boss's health takes a minute to work out here)
    var e = (Enemy)typeof(Game).GetMethod("SpawnEnemyAt", f2).Invoke(host.Game, new object[] { b, glitchBossAt, 0f, 0, false });
    host.Game.Wave = w; e.SpawnT = 0f; e.Spawning = false; e.Disp = e.Pos = glitchBossAt; e.Facing = (float)Math.PI;
  }

  /// The run's state `s` seconds in, as the host's waves would set it.
  static void GlitchRun(Game g, float s) {
    ArenaApp.WallBossOverride = null; g.Quick = false;  // (the Campaign: a boss after every fifth track wave)
    if (glitchScene == "start") { g.Wave = s < 2f ? 0 : 1; g.BossSlot = false; g.State = s < 0f ? MatchState.Idle : s < 2f ? MatchState.Intermission : MatchState.Fighting; return; }
    g.Leg = 1; g.Wave = s < 5.7f ? glitchWave : glitchWave + 1; g.BossSlot = s >= 1.5f && s < 5.7f;
    g.State = s < 0f || s >= 1.5f && s < 2.7f || s >= 5.7f ? MatchState.Fighting : MatchState.Intermission;
    if (s >= 1.5f && s < 2.5f) { if (g.Enemies.Count == 0) GlitchBoss(g.BossAt(glitchWave)); } else g.Enemies.Clear();
  }

  /// The scene `s` seconds in (below 0: before it happens); the players stroll about.
  static void GlitchAt(float s) {
    var g = host.Game;
    if (!ArenaApp.ArByHand) GlitchRun(g, s);
    else GlitchAges(g, s);
    foreach (var p in g.Players.Values) {
      float a = s * 0.55f + p.Id * 2.1f; var c = glitchAt[p.Id & 7];
      p.Pos = p.Disp = c + new V2((float)Math.Sin(a) * 62f, (float)Math.Sin(a * 2f) * 16f);
      p.Aim = 0f;
      if (glitchScene == "walk" && p.Id == g.MyId) p.Pos = p.Disp = GlitchWalk(s, out p.Aim);
    }
  }

  static readonly V2[] walkBy = WalkBy();
  static V2[] WalkBy() {  // WALKBY=x,y;x,y;...: round these, at 230 a second
    var l = (Environment.GetEnvironmentVariable("WALKBY") ?? "800,450;715,560;560,560;600,450").Split(';'); var r = new V2[l.Length];
    for (int i = 0; i < l.Length; i++) { var q = l[i].Split(','); r[i] = new V2(F(q[0]), F(q[1])); }
    return r;
  }
  static V2 GlitchWalk(float s, out float aim) {
    float left = Math.Max(0f, s) * 230f; int i = 0; V2 a, b;
    while (true) { a = walkBy[i % walkBy.Length]; b = walkBy[(i + 1) % walkBy.Length]; float l = (b - a).Length; if (left < l) break; left -= l; i++; }
    var d = (b - a).Normalized(); aim = d.Angle; return a + d * left;
  }

  static void GlitchAges(Game g, float s) {
    ArenaApp.ArCrashAge = ArenaApp.ArLoadAge = ArenaApp.ArRippleAge = -1f; ArenaApp.ArUnstable = 0f;
    if (glitchScene == "crash") { ArenaApp.ArCrashAge = s < 0f ? -1f : s; if (s >= 0f) g.Enemies.Clear(); }
    else if (glitchScene == "load") { ArenaApp.ArCrashAge = 99f; ArenaApp.ArLoadAge = s < 0f ? -1f : s; }
    else if (glitchScene == "none") ArenaApp.ArRippleAge = 50f;
    else if (glitchScene != "off" && glitchScene != "walk") { ArenaApp.ArRippleAge = s < 0f || s > 0.6f ? -1f : s; ArenaApp.ArUnstable = s < 0.6f ? 0f : glitchScene == "late" ? 1f : 0.05f; }
  }

  static bool GlitchClip(string name, Action frame) {
    var env = Environment.GetEnvironmentVariable("GLITCHCLIP"); if (env == null || glitchScene == null) return false;
    var q = env.Split(':'); float from = F(q[0]), to = F(q[1]), dt = 1f / F(q[2]); int n = (int)Math.Round((to - from) / dt), every = q.Length > 3 ? int.Parse(q[3]) : 1;
    var err = Console.Error; Console.SetError(System.IO.TextWriter.Null);
    Time.deltaTime = Time.unscaledDeltaTime = 0.1f;
    for (int i = 0; i < 40; i++) { Time.time += 0.1f; Time.unscaledTime += 0.1f; Time.frameCount++; GlitchAt(from); frame(); }  // (the camera settles)
    for (int i = 0; i < n; i++) {
      Time.time += dt; Time.unscaledTime += dt; Time.deltaTime = Time.unscaledDeltaTime = dt; Time.frameCount++;
      GlitchAt(from + i * dt);
      if (i % every == 0) GpuRecord(name + "-" + (i / every).ToString("000"), true, frame);
      else frame();
    }
    Console.SetError(err); Console.Error.WriteLine("{0} frames", n);
    return true;
  }
}
