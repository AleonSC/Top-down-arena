using System; using System.Globalization; using System.Reflection; using Arena; using UnityEngine;

partial class Shot {
  /// ARGLITCH=early|late|crash|load[,<s>]: the Warden's arena slipping between waves (a wave cleared at 0 s), crashing as he dies at 0 s, or rendering in from
  /// 0 s (Game/Views/Arena/ArenaGlitch.cs). HOLOLOOK=Signal|Wire|Corrupt, LOADLOOK=Sweep|Tiles|Print. Use with GPU=1 VIEW=3d WALLBOSS=Warden MOCKFIGHT=1
  /// NINJA=0 HUDMODE=2 MAPVIEW=2,2,1 ZOOM=1.5 CAMAT=800,440 shot.sh x hud 1 1 3, then gpu.py x -o.
  /// GLITCHCLIP=<from>:<to>:<frames a second>: x-000.gpu, x-001.gpu, ... for a clip (gpu.py draws them all in one go).
  static float F(string s) => float.Parse(s, CultureInfo.InvariantCulture);
  static string glitchScene; static V2[] glitchAt;

  static void GlitchScene() {
    var env = Environment.GetEnvironmentVariable("ARGLITCH"); if (env == null) return;
    var part = env.Split(','); glitchScene = part[0];
    var hl = Environment.GetEnvironmentVariable("HOLOLOOK"); if (hl != null) ArenaApp.ArHolo = (ArenaApp.ArHoloLook)Enum.Parse(typeof(ArenaApp.ArHoloLook), hl);
    var ll = Environment.GetEnvironmentVariable("LOADLOOK"); if (ll != null) ArenaApp.ArLoad3 = (ArenaApp.ArLoadLook)Enum.Parse(typeof(ArenaApp.ArLoadLook), ll);
    var g = host.Game; g.Bullets.Clear(); g.Enemies.Clear(); g.Zones.Clear();
    ArenaApp.ArCrashAt = new V2(985f, 440f); ArenaApp.ArLoadFrom = new V2(800f, 440f);
    if (glitchScene == "crash") {
      var e = (Enemy)typeof(Game).GetMethod("SpawnEnemyAt", f2).Invoke(g, new object[] { EnemyType.Warden, ArenaApp.ArCrashAt, 0f, 0, false });
      e.SpawnT = 0f; e.Spawning = false; e.Disp = e.Pos = ArenaApp.ArCrashAt; e.Facing = (float)Math.PI;
    }
    glitchAt = new V2[8]; int k = 0; foreach (var p in g.Players.Values) glitchAt[p.Id & 7] = p.Id == g.MyId ? new V2(790f, 480f) : k++ == 0 ? new V2(690f, 385f) : new V2(590f, 470f);
    GlitchAt(part.Length > 1 ? F(part[1]) : -0.5f);
  }

  /// The scene `s` seconds in (below 0: before it happens); the players stroll about.
  static void GlitchAt(float s) {
    var g = host.Game;
    ArenaApp.ArCrashAge = ArenaApp.ArLoadAge = ArenaApp.ArRippleAge = -1f; ArenaApp.ArUnstable = 0f;
    if (glitchScene == "crash") { ArenaApp.ArCrashAge = s < 0f ? -1f : s; if (s >= 0f) g.Enemies.Clear(); }
    else if (glitchScene == "load") { ArenaApp.ArCrashAge = 99f; ArenaApp.ArLoadAge = s < 0f ? -1f : s; }
    else { ArenaApp.ArRippleAge = s < 0f || s > 0.6f ? -1f : s; ArenaApp.ArUnstable = s < 0.6f ? 0f : glitchScene == "late" ? 1f : 0.05f; }
    foreach (var p in g.Players.Values) {
      float a = s * 0.55f + p.Id * 2.1f; var c = glitchAt[p.Id & 7];
      p.Pos = p.Disp = c + new V2((float)Math.Sin(a) * 62f, (float)Math.Sin(a * 2f) * 16f);
      p.Aim = 0f;
    }
  }

  static bool GlitchClip(string name, Action frame) {
    var env = Environment.GetEnvironmentVariable("GLITCHCLIP"); if (env == null || glitchScene == null) return false;
    var q = env.Split(':'); float from = F(q[0]), to = F(q[1]), dt = 1f / F(q[2]); int n = (int)Math.Round((to - from) / dt);
    var err = Console.Error; Console.SetError(System.IO.TextWriter.Null);
    Time.deltaTime = Time.unscaledDeltaTime = 0.1f;
    for (int i = 0; i < 40; i++) { Time.time += 0.1f; Time.unscaledTime += 0.1f; Time.frameCount++; GlitchAt(from); frame(); }  // (the camera settles)
    for (int i = 0; i < n; i++) {
      Time.time += dt; Time.unscaledTime += dt; Time.deltaTime = Time.unscaledDeltaTime = dt; Time.frameCount++;
      GlitchAt(from + i * dt);
      GpuRecord(name + "-" + i.ToString("000"), true, frame);
    }
    Console.SetError(err); Console.Error.WriteLine("{0} frames", n);
    return true;
  }
}
