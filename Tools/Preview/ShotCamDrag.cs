using System; using System.Reflection; using Arena; using UnityEngine;
// CAMDRAG=1 (VIEW=3d; camdragcheck.sh runs it): the run's camera turned with the middle button (Game/CameraRotate.cs), a frame at a time through the Unity
// stubs, with enemies standing all round for the pointer to pass over, in the middle of the arena, by its walls and in a boss's bigger one. While it turns, the pointer must stand still on the screen, you must stay where you
// are on it, and the view must turn as far as the hand went; then nothing may jump when the button is let go, and by a wall the view must end up where it is held at that angle.
static partial class Shot {
  static void CamDragCheck() {
    if (Environment.GetEnvironmentVariable("CAMDRAG") == null) return;
    int fails = 0, checks = 0; const float most = 1f;  // (pixels of a 1280 x 720 screen)
    Action<bool, string, object[]> want = (ok, what, a) => { checks++; if (!ok) { fails++; Console.WriteLine("CAMDRAG FAIL: " + what, a); } };
    var g = host.Game; var me = g.Players[host.MyId]; g.RoomsUp = false; g.Layout = LayoutId.Open; g.Props.Clear(); g.Enemies.Clear(); g.Zones.Clear(); g.State = MatchState.Fighting; g.Bot = false;
    me.Offer = null; var foes = new System.Collections.Generic.List<Enemy>();
    for (int i = 0; i < 12; i++) {
      var e = (Enemy)typeof(Game).GetMethod("SpawnEnemyAt", f2 | BindingFlags.Public).Invoke(g, new object[] { EnemyType.Brute, new V2(800f, 450f), 0f, 0, false });
      e.SpawnT = 0f; e.Spawning = false; foes.Add(e);
    }
    CS("cursorWantPointer", false); CS("camLean", true); CS("scrollZoom", true); CS("camViewZoom", 1.35f); CM("SetCamDrag", true);
    float high = UnityEngine.Screen.height, turnPer = 240f * Mathf.Deg2Rad / high;
    // Where you stand (in the middle, by a wall, in a corner, all in the hub; in a corner of a boss arena that reaches past it), the zoom, where the pointer is and how fast it goes.
    BossArenaEdits.Set(0, DemoArena(0)); typeof(Game).GetMethod("StartBossArena", f2).Invoke(g, new object[] { 0 });  // (ShotBossArena.cs: every one shipped is the hub's size)
    want(g.ArenaBeyondHub, "the boss arena doesn't reach past the hub", new object[0]);
    foreach (var c in new[] {
      new { At = "mid", Zoom = 2.5f, X = 980f, Y = 480f, Step = 7f }, new { At = "mid", Zoom = 1.35f, X = 640f, Y = 690f, Step = -11f }, new { At = "mid", Zoom = 1f, X = 300f, Y = 200f, Step = 7f },
      new { At = "wall", Zoom = 1.35f, X = 300f, Y = 200f, Step = -11f }, new { At = "wall", Zoom = 2.5f, X = 640f, Y = 690f, Step = 7f },
      new { At = "corner", Zoom = 1.35f, X = 980f, Y = 480f, Step = 7f }, new { At = "corner", Zoom = 1f, X = 980f, Y = 480f, Step = -11f },
      new { At = "boss", Zoom = 1.35f, X = 980f, Y = 480f, Step = 7f }, new { At = "boss", Zoom = 1f, X = 300f, Y = 200f, Step = -11f },
    }) {
      typeof(Game).GetField("BossArenaUp", f2 | BindingFlags.Public).SetValue(g, c.At == "boss");
      me.Pos = me.Disp = c.At == "mid" ? new V2(800f, 450f) : c.At == "wall" ? new V2(1560f, 450f) : c.At == "corner" ? new V2(40f, 40f) : g.ArenaMin + new V2(40f, 40f);
      for (int i = 0; i < foes.Count; i++) foes[i].Pos = foes[i].Disp = me.Pos + V2.FromAngle(i * MathX.Tau / 12f) * 130f;
      CS("camAng", 0f); CS("zoomWant", c.Zoom); var start = new Vector3(c.X, c.Y, 0f); float step = c.Step;
      var mouse = new Vector3(start.x - step, start.y - 2f, 0f); Input.mousePosition = start; string who = string.Format("{0}, zoom {1}, from {2},{3}, {4} px a frame", c.At, c.Zoom, start.x, start.y, step);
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
      V2 last = you(); off = 0f; float leap = 0f, soft = 0f;
      for (int i = 0; i < 180; i++) { frame(); V2 y = you(); off = Mathf.Max(off, (y - at).Length); float go = (y - last).Length; if (i == 0) soft = go; leap = Mathf.Max(leap, go); last = y; }
      if (c.At == "mid") want(off < most, "{0}: you moved {1:0.0} px on the screen once it was let go", new object[] { who, off });
      else {  // (by a wall the view glides to where it's held at this angle)
        want(soft < 4f && leap < 60f, "{0}: the view jumped once it was let go ({1:0.0} px in the first frame, {2:0.0} in the fastest)", new object[] { who, soft, leap });
        bool boss = c.At == "boss"; V2 held = (V2)CM("HoldInView", me.Disp, boss ? g.ArenaMin : V2.Zero, boss ? g.ArenaMax : new V2(Game.Width, Game.Height));
        float far = ((V2)CF("camFocus") - held).Length; want(far < 2f, "{0}: the view ended {1:0.0} away from where it's held", new object[] { who, far });
      }
    }
    Console.WriteLine(fails == 0 ? "CAMDRAG ok ({1} checks)" : "CAMDRAG {0} of {1} checks failed", fails, checks);
    Environment.Exit(fails == 0 ? 0 : 1);
  }

  static object CF2(string n) => typeof(ArenaApp).GetProperty(n, f2 | BindingFlags.Static).GetValue(app, null);
}
