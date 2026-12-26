using System; using System.Collections; using System.Collections.Generic; using System.Reflection; using Arena; using UnityEngine;
// The menus' 3D previews turned (Views/ThreeD/PreviewTurn.cs), and the Game Mode page's boss display (ModePageUi.cs, ModeTabKit.cs).
//   PREVIEWTURN=<deg> every preview on a turntable that far round (any menu mode; with VIEW=top the boss display alone), e.g. PREVIEWTURN=120 shot.sh x lobby
//   PREVIEWSPIN=0     the turntables switched off
//   PREVIEWAT=<x>,<y> your pointer, e.g. over the round-arrow key: PREVIEWAT=720,98 shot.sh x lobby
//   SCOPEDRAG=<px>    the boss display being dragged that far to the right with the mouse, on the Campaign's page: CAMPAIGN=4 SCOPEDRAG=80 shot.sh x lobby (the next boss: CAMPAIGN's + 1)
//   SCOPECHECK=<k>/<n> the check: Tools/Preview/scopecheck.sh (every nth boss from the kth, so it can run in parts at once). Each boss of the Campaign in turn is dragged round with real mouse events, a frame at a time as the
//                     game draws them (its picture and the list's portraits, PreviewPane.cs), with the left button and back with the middle one: it must stay the same boss, and face the way it was dragged in every
//                     frame; then go on round by itself, and come back to face you when the turntable is switched off.
static partial class Shot {
  static void PreviewTurn() {
    if (Environment.GetEnvironmentVariable("PREVIEWSPIN") == "0") { CS("pwSpinLoaded", true); CS("pwSpinOn", false); }
    var ci = System.Globalization.CultureInfo.InvariantCulture; var at = Environment.GetEnvironmentVariable("PREVIEWAT")?.Split(',');
    if (at != null) Event.current.mousePosition = new Vector2(float.Parse(at[0], ci), float.Parse(at[1], ci));
    var turn = Environment.GetEnvironmentVariable("PREVIEWTURN"); if (turn == null) return;
    float by = float.Parse(turn, ci) * Mathf.Deg2Rad;
    ArenaApp.pwFirstTurn = by; CS("modeFacing", Mathf.PI / 2f + by);
  }

  static void ScopeDrag() {
    var drag = Environment.GetEnvironmentVariable("SCOPEDRAG"); if (drag == null) return;
    int tris = GL.Tris.Count, log = GUI.Log.Count; var at = new Vector2(620f, 330f); set("glMaterial", new Material(null));
    foreach (var type in new[] { EventType.Repaint, EventType.MouseDown, EventType.MouseDrag }) {
      if (type == EventType.MouseDrag) at.x += float.Parse(drag, System.Globalization.CultureInfo.InvariantCulture);
      Time.frameCount++; Event.current = new Event { type = type, mousePosition = at }; CM("DrawCampaignTab", new Rect(36f, 108f, 1208f, 576f), Time.unscaledTime);
    }
    GL.Tris.RemoveRange(tris, GL.Tris.Count - tris); GUI.Log.RemoveRange(log, GUI.Log.Count - log);
    Time.frameCount++; Event.current = new Event { type = EventType.Repaint, mousePosition = at };
  }

  static void ScopeCheck() {
    var part = Environment.GetEnvironmentVariable("SCOPECHECK"); if (part == null) return;
    int checks = 0, fails = 0;
    var page = new Rect(60f, 60f, 1160f, 600f);
    set("glMaterial", new Material(null)); set("sounds", System.Runtime.Serialization.FormatterServices.GetUninitializedObject(typeof(SoundBank)));
    Gl.Batched = Resources.Shaders = true; ArenaApp.ViewGpu = ArenaApp.ViewPose = true; Graphics.Card = (m, from, n, at) => { };
    CS("viewWant", ViewMode.ThreeD); CS("fxReduced", false);
    string tab = "DrawCampaignTab";
    Action<EventType, Vector2, int> gui = (type, at, button) => { Event.current = new Event { type = type, mousePosition = at, button = button }; CM("PwTurnEvent", false); CM(tab, page, Time.unscaledTime); };
    var kept = (IDictionary)CF("msKept"); int saltBy = (int)typeof(ArenaApp).GetField("PwSalt", f2 | BindingFlags.Static).GetRawConstantValue();
    Action<string, object, object[]> bad = (what, figure, a) => { fails++; Console.WriteLine("SCOPECHECK FAIL: " + figure + ": " + what, a); };
    float hand = (float)typeof(ArenaApp).GetField("PwHandTurn", f2 | BindingFlags.Static).GetRawConstantValue(), rate = (float)typeof(ArenaApp).GetField("PwSpinRate", f2 | BindingFlags.Static).GetRawConstantValue();
    for (int boss = int.Parse(part.Split('/')[0]); boss < 10; boss += int.Parse(part.Split('/')[1])) {
      var p = new Profile { TutorialDone = true };
      for (int i = 0; i < boss; i++) p.BossBeaten(BossSchedule.Campaign.BossAt((i + 1) * 5), 0);
      host.Game.ProfileOverride = p;
      var type = BossSchedule.Campaign.BossAt((boss + 1) * 5); var figure = type == EnemyType.ReaperOfDawn ? EnemyType.ReaperOfDusk : type;
      CM("SetPwSpin", true);
      var mouse = new Vector2(page.center.x, page.y + 200f);
      string shown = null; float worst = 0f, by = 0f, asked = 0f; int wrong = 0, away = 0, frames = 0, rows = 0;  // (by: how far round it's to be; asked: last frame, which the pictures are drawn from)
      Func<float> round = () => { var table = CM("PwTableAt", "scope"); return table == null ? 99f : (float)table.GetType().GetField("By").GetValue(table); };
      Action<EventType?, int> frame = (ev, button) => {
        Time.frameCount++; Time.time += 1f / 60f; Time.unscaledTime += 1f / 60f; Time.deltaTime = Time.unscaledDeltaTime = 1f / 60f;
        CM("PwDrawPanes");
        foreach (DictionaryEntry q in (IDictionary)CF("pwPanes")) {
          var pt = q.Value.GetType(); var box = (Rect)pt.GetField("Box").GetValue(q.Value);
          if ((int)pt.GetField("Drawn").GetValue(q.Value) != Time.frameCount) continue;
          var shot = pt.GetField("Shot").GetValue(q.Value); float turned = (float)shot.GetType().GetField("Turn").GetValue(shot);
          if (box.height < 100f) { if (turned != 0f) rows++; continue; }
          shown = (string)q.Key; int id = unchecked(900 + (int)figure + (int)pt.GetField("Salt").GetValue(q.Value) * saltBy);
          if (!shown.StartsWith("enemy " + (int)figure)) { if (ev != null) wrong++; continue; }
          if (!kept.Contains(id)) continue;
          float face = (float)kept[id].GetType().GetField("Face").GetValue(kept[id]) + turned, off = Mathf.Abs(MathX.WrapPi(face - Mathf.PI / 2f - asked)) * Mathf.Rad2Deg;
          frames++; worst = Mathf.Max(worst, off); if (off > 1f) away++;
        }
        if (ev != null) gui(ev.Value, mouse, button);
        gui(EventType.Repaint, mouse, 0);
        asked = by;
      };
      Action<int, float> drag = (button, step) => {
        Input.Held = true; Input.HeldButton = button;
        frame(EventType.MouseDown, button);
        for (int i = 0; i < 12; i++) { mouse.x += step; by -= step * hand; frame(EventType.MouseDrag, button); }
        Input.Held = false; frame(EventType.MouseUp, button);
        for (int i = 0; i < 6; i++) frame(null, 0);
      };
      for (int i = 0; i < 6; i++) frame(null, 0);  // (the pictures come in, a few a frame)
      drag(0, 12f);
      float left = round();
      drag(2, -9f);
      checks += 6;
      if (Mathf.Cos(Mathf.PI / 2f + left) < 0.5f) bad("dragged to the right, its front went left", figure, new object[0]);
      if (wrong > 0) bad("another boss shown while dragging ({0} frames)", figure, new object[] { wrong });
      if (away > 0 || frames < 24) bad("facing another way than dragged in {0} of {1} frames, by up to {2:0} degrees", figure, new object[] { away, frames, worst });
      if (rows > 0) bad("the list's portraits turned too ({0} times)", figure, new object[] { rows });
      Action<int> wait = tenths => { for (int i = 0; i < tenths; i++) { Time.frameCount++; Time.unscaledTime += 0.1f; Time.unscaledDeltaTime = 0.1f; gui(EventType.Repaint, mouse, 0); } };
      wait(30); float from = round(); wait(10); float went = MathX.WrapPi(round() - from);
      if (Mathf.Abs(went - rate) > 0.02f) bad("left alone it turned {0:0} degrees in a second, not {1:0}", figure, new object[] { went * Mathf.Rad2Deg, rate * Mathf.Rad2Deg });
      CM("SetPwSpin", false); wait(15);
      if (Mathf.Abs(round()) > 0.02f) bad("switched off, it's still {0:0} degrees round", figure, new object[] { round() * Mathf.Rad2Deg });
    }
    if (part.StartsWith("0/")) {  // Quick Play's rolls through the bosses you've met, but not under the pointer
      var p = new Profile { TutorialDone = true, QuickPlays = 1 }; for (int i = 1; i <= 10; i++) p.BossBeaten(BossSchedule.Campaign.BossAt(i * 5), 0);
      host.Game.ProfileOverride = p; tab = "DrawQuickPlayTab";
      Func<Vector2, int> rolled = at => { var seen = new HashSet<int>(); for (int i = 0; i < 12; i++) { Time.unscaledTime += 0.5f; gui(EventType.Repaint, at, 0); if (i > 0) seen.Add((int)CF("modeShown")); } return seen.Count; };
      checks += 2;
      int off = rolled(new Vector2(0f, 0f)), on = rolled(new Vector2(page.center.x, page.y + 200f));
      if (off < 3) { fails++; Console.WriteLine("SCOPECHECK FAIL: Quick Play's bosses don't roll by ({0} in 6 s)", off); }
      if (on != 1) { fails++; Console.WriteLine("SCOPECHECK FAIL: Quick Play's boss changed under the pointer ({0} in 6 s)", on); }
    }
    Console.WriteLine("SCOPECHECK {0} of {1} checks failed", fails, checks);
    Environment.Exit(fails == 0 ? 0 : 1);
  }
}
