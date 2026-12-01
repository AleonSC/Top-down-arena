using System;
using System.Collections.Generic;
using System.Reflection;
using Arena;

// PERFPICK=1|one|none (Shift+F3's Compare captures window, PerfPickUi.cs): 1 lists nine made-up captures (A and B on the
// two newest, so it scrolls), "one" a single capture, "none" an empty folder. Use with mode hud.
static partial class Shot {
  static void PerfPickScene() {
    string val = Environment.GetEnvironmentVariable("PERFPICK");
    if (val == null) return;
    var caps = new List<PerfRecorder.PerfCapture>();
    int n = val == "none" ? 0 : val == "one" ? 1 : 9;
    float[] fps = { 141, 98, 144, 87, 62, 120, 58, 110, 90 }, low = { 92, 41, 95, 33, 24, 70, 19, 61, 45 };
    string[] verdict = { "Smooth", "OK", "Smooth", "OK", "Rough", "Smooth", "Rough", "OK", "OK" };
    var t = new DateTime(2026, 12, 1, 21, 40, 0);
    for (int i = 0; i < n; i++)
      caps.Add(new PerfRecorder.PerfCapture { Path = "perf-" + i + ".csv", Name = "perf-" + i, Title = "", StartedAt = t.AddMinutes(-37 * i), Seconds = 64 + 41 * i % 300, AvgFps = fps[i], Low1 = low[i], Verdict = verdict[i], Frames = 9000 });
    set("perfCaps", caps);
    set("perfPickB", n > 0 ? 0 : -1);
    set("perfPickA", n > 1 ? 1 : -1);
    var screen = typeof(ArenaApp).GetProperty("PerfPickScreen", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(app);
    typeof(ArenaApp).GetMethod("OpenScreen", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(app, new[] { screen });
  }
}
