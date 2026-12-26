using System; using System.Collections.Generic; using System.Reflection; using Arena; using UnityEngine;
// The boss gate's mockups (ShotGateMock.cs), in the 3D view, in one run each (GPU=1 VIEW=3d NINJA=0 NOHUD=1 GATE=0 shot.sh x hud 10 2 3, or gateclip.py, which draws them):
// GATELOOK=<0-4>|old, GATEBOSS=<EnemyType> (default the Warden), GATECLIP=<fps>: x-0000.gpu, ... the gate opening, three players walking in, its fill, and it taking them.
// GATESHOTS=<fill>:<players in>:<open 0-1>:<go 0-1>[,...]: one frame each instead. GATEZOOM=<zoom> (default 2.7), GATEUP=<px the camera looks above it>.
static partial class Shot {
  const float GcOpen = 1.3f, GcWalk = 1.7f, GcFill = 4.1f, GcFull = 1.5f, GcGo = 1.1f, GcAll = 7.4f;
  static readonly float[] GcIn = { 2.5f, 3.1f, 3.8f };  // when each player is in
  static bool GateClip(string name, Action frame) {
    string look = Environment.GetEnvironmentVariable("GATELOOK"); if (look == null) return false;
    var ci = System.Globalization.CultureInfo.InvariantCulture; var g = host.Game; V2 c = g.GatePos;
    var gb = Environment.GetEnvironmentVariable("GATEBOSS"); ArenaApp.gateBoss = gb != null ? (EnemyType)Enum.Parse(typeof(EnemyType), gb) : EnemyType.Warden;
    if (look != "old") { ArenaApp.gateMock = int.Parse(look); ArenaApp.gateDraw = (a, at, open, fill, inside, alive, t) => a.GateMockDraw(at, open, fill, inside, alive, t); }
    float zoom = float.Parse(Environment.GetEnvironmentVariable("GATEZOOM") ?? "2.7", ci), up = float.Parse(Environment.GetEnvironmentVariable("GATEUP") ?? "34", ci);
    Action<string, object> put = (f, v) => typeof(ArenaApp).GetField(f, f2 | BindingFlags.Static).SetValue(app, v);
    Input.mousePosition = new Vector3(640f, 360f, 0f);
    V2[] stand = { new V2(-40f, 26f), new V2(38f, 30f), new V2(0f, -22f) }, from = { new V2(-250f, 120f), new V2(260f, 150f), new V2(60f, 330f) };
    var order = new List<Player>(g.Players.Values);
    var err = Console.Error; Console.SetError(System.IO.TextWriter.Null);
    Action<float, float, float, float, Func<int, float>> pose = (clock, open, fill, go, there) => {
      g.GateFill = fill; app.gateAgeOverride = open * 0.9f; ArenaApp.gateGo = go; g.State = MatchState.Intermission; g.StateTimer = 20f;
      for (int i = 0; i < order.Count; i++) {
        var p = order[i]; float k = Mathf.Clamp01(there(i)); V2 a = c + from[i % 3], b = c + stand[i % 3];
        p.InvulnT = 0f;  // (or they blink)
        p.Pos = p.Disp = go > 0.12f ? new V2(-4000f, -4000f) : a + (b - a) * k; p.Aim = k < 1f ? (b - a).Angle : -Mathf.PI / 2f;
      }
      put("holdT", 0f); put("camFollow", false); put("camZoom", zoom); put("camFocus", c + new V2(0f, -up)); put("tdLean", V2.Zero); put("cursorWantPointer", true);
    };
    Action<Action> unseen = f => { Graphics.Card = (m, a, b, d) => { }; f(); Graphics.Card = null; };
    string shots = Environment.GetEnvironmentVariable("GATESHOTS"); int n = 0;
    if (shots != null) {
      foreach (var s in shots.Split(',')) {
        var q = s.Split(':'); int inn = int.Parse(q[1]);
        for (int i = 0; i < 12; i++) { Time.time += 1f / 30f; Time.unscaledTime += 1f / 30f; Time.deltaTime = Time.unscaledDeltaTime = 1f / 30f; Time.frameCount++; pose(0f, float.Parse(q[2], ci), float.Parse(q[0], ci), float.Parse(q[3], ci), k => k < inn ? 1f : 0.05f); if (i < 11) unseen(frame); }
        GpuRecord(name + "-" + (n++).ToString("0000"), true, frame); GL.Tris.Clear(); GUI.Log.Clear();
      }
    }
    else {
      int fps = int.Parse(Environment.GetEnvironmentVariable("GATECLIP") ?? "24"); float dt = 1f / fps;
      for (float t = -4 * dt; t < GcAll; t += dt) {
        Time.time += dt; Time.unscaledTime += dt; Time.deltaTime = Time.unscaledDeltaTime = dt; Time.frameCount++;
        g.AnimT += dt;
        float at = Mathf.Max(0f, t);
        pose(at, Mathf.Clamp01(at / GcOpen), Mathf.Clamp01((at - GcFill) / GcFull), Mathf.Clamp01((at - GcFill - GcFull - 0.15f) / GcGo), i => { float k = (at - (GcIn[i % 3] - GcWalk)) / GcWalk; return k; });
        while (System.IO.Directory.GetFiles(".", name + "-*.gpu").Length > 10) System.Threading.Thread.Sleep(10);  // (drawn as they come: gateclip.py)
        if (t < 0f) unseen(frame); else GpuRecord(name + "-" + (n++).ToString("0000"), true, frame);
        GL.Tris.Clear(); GUI.Log.Clear();
      }
    }
    Console.SetError(err); Console.Error.WriteLine("{0} frames", n);
    Environment.Exit(0); return true;
  }
}
