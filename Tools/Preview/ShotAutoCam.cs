using System; using System.Reflection; using Arena; using UnityEngine;
// AUTOCAM=<s>: the camera as UpdateCameraZoom has it that many seconds into the scene as it stands (Game/AutoCameraView.cs), the auto camera on;
// AUTOCAM=<s>,off: the same with it off (the before). clip.sh live keeps it going. AUTOPOS=<x>,<y> where you stand, AUTOFOE=<x>,<y> where the
// first boss (or enemy) does. Mode hud, e.g. AUTOCAM=4 VIEW=3d AUTOPOS=500,650 AUTOFOE=1200,250 Tools/Preview/shot.sh x hud 3 1 1.
static partial class Shot {
  static void AutoCamScene() {
    var env = Environment.GetEnvironmentVariable("AUTOCAM"); if (env == null) return;
    var q = env.Split(','); var g = host.Game; var me = g.Me;
    var at = Environment.GetEnvironmentVariable("AUTOPOS"); if (at != null) { var xy = at.Split(','); me.Pos = me.Disp = new V2(F(xy[0]), F(xy[1])); }
    var foe = Environment.GetEnvironmentVariable("AUTOFOE");
    if (foe != null) {
      Enemy big = null; foreach (var e in g.Enemies.Values) if (big == null || e.Def.IsBoss && !big.Def.IsBoss) big = e;
      if (big != null) { var xy = foe.Split(','); big.Pos = big.Disp = new V2(F(xy[0]), F(xy[1])); }
    }
    typeof(ArenaApp).GetField("camAutoLoaded", f2).SetValue(app, true); typeof(ArenaApp).GetField("camAutoV", f2).SetValue(app, q.Length < 2);
    for (float t = 0f; t < F(q[0]); t += 1f / 60f) AutoCamStep(1f / 60f);
    Console.Error.WriteLine("auto camera: zoom " + typeof(ArenaApp).GetField("camZoom", f2).GetValue(app) + " at " + ((V2)typeof(ArenaApp).GetField("camFocus", f2).GetValue(app)).X.ToString("0") + "," + ((V2)typeof(ArenaApp).GetField("camFocus", f2).GetValue(app)).Y.ToString("0"));
  }

  static void AutoCamStep(float dt) {
    if (Environment.GetEnvironmentVariable("AUTOCAM") != null) typeof(ArenaApp).GetMethod("UpdateCameraZoom", f2).Invoke(app, new object[] { dt });
  }
}
