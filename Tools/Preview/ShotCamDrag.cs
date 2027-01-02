using System; using System.Reflection; using Arena; using UnityEngine;
// CAMDRAG=1 (VIEW=3d; camdragcheck.sh runs it): the run's camera turned with the middle button (Game/CameraRotate.cs), a frame at a time through the Unity
// stubs, with enemies standing all round for the pointer to pass over. While it turns, the pointer must stand still on the screen, you must stay where you
// are on it, and the view must turn as far as the hand went; then nothing may jump when the button is let go.
static partial class Shot {
  static void CamDragCheck() {
    if (Environment.GetEnvironmentVariable("CAMDRAG") == null) return;
    int fails = 0, checks = 0; const float most = 1f;  // (pixels of a 1280 x 720 screen)
    Action<bool, string, object[]> want = (ok, what, a) => { checks++; if (!ok) { fails++; Console.WriteLine("CAMDRAG FAIL: " + what, a); } };
    var g = host.Game; var me = g.Players[host.MyId]; g.RoomsUp = false; g.Layout = LayoutId.Open; g.Props.Clear(); g.Enemies.Clear(); g.Zones.Clear(); g.State = MatchState.Fighting; g.Bot = false;
    me.Pos = me.Disp = new V2(800f, 450f); me.Offer = null;
    for (int i = 0; i < 12; i++) {
      var e = (Enemy)typeof(Game).GetMethod("SpawnEnemyAt", f2 | BindingFlags.Public).Invoke(g, new object[] { EnemyType.Brute, me.Pos + V2.FromAngle(i * MathX.Tau / 12f) * 130f, 0f, 0, false });
      e.SpawnT = 0f; e.Spawning = false; e.Disp = e.Pos;
    }
    CS("cursorWantPointer", false); CS("camLean", true); CS("zoomWant", 2.5f); CS("scrollZoom", true); CS("camViewZoom", 1.35f); CM("SetCamDrag", true);
    float high = UnityEngine.Screen.height, turnPer = 240f * Mathf.Deg2Rad / high;
    foreach (var start in new[] { new Vector3(980f, 480f, 0f), new Vector3(640f, 690f, 0f), new Vector3(300f, 200f, 0f) }) foreach (float step in new[] { 7f, -11f }) {
      var mouse = new Vector3(start.x - step, start.y - 2f, 0f); Input.mousePosition = start; string who = string.Format("from {0},{1}, {2} px a frame", start.x, start.y, step);
      Action frame = () => {
        Time.frameCount++; Time.time += 1f / 60f; Time.unscaledTime += 1f / 60f; Time.deltaTime = Time.unscaledDeltaTime = 1f / 60f;
        CM("UpdateCameraLean", 1f / 60f); CM("TdBeginWorld");
      };
      Func<V2> you = () => (V2)CM("PvToUi", me.Disp, 20f);
      Input.Key = Input.KeyNew = KeyCode.None;
      for (int i = 0; i < 240; i++) frame();  // (the zoom and the lean settle, with the pointer where the turn will start: a step on from where the button goes down)
      V2 at = you(); float ang = (float)CF("camAng"), off = 0f, slid = 0f, by = 0f;
      Input.Key = Input.KeyNew = KeyCode.Mouse2; Input.mousePosition = mouse; frame(); Input.KeyNew = KeyCode.None;
      for (int i = 0; i < 90; i++) {
        Input.mousePosition = mouse = new Vector3(mouse.x + step, mouse.y + 2f, 0f); if (i > 0) by -= step * turnPer;  // (the first step is the one that starts the turn)
        frame();
        off = Mathf.Max(off, (you() - at).Length); V2 p = (V2)CF2("MouseScreen"); slid = Mathf.Max(slid, (p - new V2(start.x, start.y)).Length);
      }
      want(off < most, "{0}: you moved {1:0.0} px on the screen while it turned", new object[] { who, off });
      want(slid < 0.01f, "{0}: the pointer moved {1:0.0} px while it turned", new object[] { who, slid });
      float went = Mathf.Abs(MathX.WrapPi((float)CF("camAng") - ang - by)) * Mathf.Rad2Deg;
      want(went < 0.5f, "{0}: it turned {1:0.0} degrees too far or too little", new object[] { who, went });
      Input.Key = KeyCode.None; frame(); Input.mousePosition = start;  // (DesktopPointer puts it back; the stubs have none)
      off = 0f; for (int i = 0; i < 60; i++) { frame(); off = Mathf.Max(off, (you() - at).Length); }
      want(off < most, "{0}: you moved {1:0.0} px on the screen once it was let go", new object[] { who, off });
    }
    Console.WriteLine(fails == 0 ? "CAMDRAG ok ({1} checks)" : "CAMDRAG {0} of {1} checks failed", fails, checks);
    Environment.Exit(fails == 0 ? 0 : 1);
  }

  static object CF2(string n) => typeof(ArenaApp).GetProperty(n, f2 | BindingFlags.Static).GetValue(app, null);
}
