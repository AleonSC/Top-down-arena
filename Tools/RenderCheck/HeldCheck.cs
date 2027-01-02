using System; using System.Collections; using System.Linq; using System.Reflection; using Arena; using UnityEngine;
// Whether what a player holds is sorted with their body in the 3D view on the graphics card. The two share a slice of the depth (ProjectionGpu.cs, pvJoin), so a
// weapon sorted further back takes the body there with it, under what's drawn between them: the glow on the floor covered whoever walked toward the camera. Part of juice.sh.
static class HeldCheck {
  const BindingFlags F = BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static;

  /// What a PvList holds (Views/Projection/PvList.cs).
  static IEnumerable Live(object list) { var items = (Array)list.GetType().GetField("Items").GetValue(list); int n = (int)list.GetType().GetField("Count").GetValue(list); for (int i = 0; i < n; i++) yield return items.GetValue(i); }

  /// Every class and role walking each way: how many bodies were seen with what they hold, how many of those were sorted further back than their player, and whose the first was.
  public static void Run(out int seen, out int behind, out string who) {
    seen = behind = 0; who = "";
    bool batched = Gl.Batched; Gl.Batched = Resources.Shaders = true; ArenaApp.ViewGpu = ArenaApp.ViewPose = true; Graphics.Card = (m, from, n, at) => { };
    Time.deltaTime = Time.unscaledDeltaTime = 1f / 60f;
    foreach (Kit kit in Enum.GetValues(typeof(Kit))) foreach (Role role in new[] { Role.Tank, Role.Healer, Role.Dps }) {
      var s = new Session { StartWave = 1 }; s.HostOffline(role, kit, 0, 0); var g = s.Game; g.HostStart(); var p = g.Players.Values.First(); var app = new ArenaApp();
      Action<string, object> set = (f, v) => typeof(ArenaApp).GetField(f, F).SetValue(app, v); Func<string, object> get = f => typeof(ArenaApp).GetField(f, F).GetValue(app);
      Func<object, string, object> of = (o, f) => o.GetType().GetField(f, F).GetValue(o);
      set("session", s); set("game", g); set("scale", 1f); set("drawScale", 1280f / Game.Width); set("viewLoaded", true); set("viewWant", ViewMode.ThreeD); set("viewNow", ViewMode.ThreeD);
      var draw = typeof(ArenaApp).GetMethod("DrawWorld", F); p.Disp = p.Pos = new V2(700f, 450f); p.Aim = 0f;
      for (int i = 0; i < 4 * 6; i++) {
        p.Disp += V2.FromAngle(1.5708f * (i / 6)) * (p.Def.Speed / 60f); p.Pos = p.Disp; Time.time += 1f / 60f; Time.frameCount++;
        bool look = i % 6 == 5; set("holdOwed", false); set("holdT", look ? 1f : 0f);  // (a hit-pause keeps what was collected)
        Gl.Begin(); draw.Invoke(app, null); Gl.End();
        if (!look) continue;
        var figs = (IList)get("pvFigs"); var cam = (Vector3)get("pvCam"); var fwd = (Vector3)get("pvFwd"); int joined = 0;
        float feet = (p.Disp.X - cam.x) * fwd.x + (p.Disp.Y - cam.y) * fwd.y, back = float.MinValue;
        foreach (var run in Live(get("pvRuns"))) {
          int fig = (int)of(run, "Fig");
          if (fig > 0 && (int)of(figs[fig - 1], "Join") != 0) { joined++; back = Math.Max(back, (float)of(run, "Depth")); }
        }
        if (joined < 2) continue;
        seen++;
        if (back > feet + 0.01f) { behind++; if (who == "") who = kit + " " + role; }
      }
    }
    Gl.Batched = batched; Resources.Shaders = false; Graphics.Card = null;
    Gl.Begin(); Gl.End();  // (which way it draws is settled at a Begin: back to how it was, for whoever draws without one)
  }
}
