using System; using System.Collections; using System.Collections.Generic; using System.Reflection; using Arena; using UnityEngine;
// The Game Mode page's boss display (ModePageUi.cs, ModeTabKit.cs) in the 3D view.
//   SCOPETURN=<deg>   it turned that far round, e.g. VIEW=3d CAMPAIGN=3 SCOPETURN=60 shot.sh x lobby
//   SCOPEDRAG=<px>    being dragged that far to the right with the mouse, on the Campaign's page: VIEW=3d CAMPAIGN=4 SCOPEDRAG=80 shot.sh x lobby (the next boss: CAMPAIGN's + 1)
//   SCOPECHECK=<k>/<n> the check: Tools/Preview/scopecheck.sh (every nth boss from the kth, so it can run in parts at once). Each boss of the Campaign in turn is dragged round with real mouse events, a frame at a time as the
//                     game draws them (its picture and the list's portraits, PreviewPane.cs): it must stay the same boss, and face the way it was dragged in every frame.
static partial class Shot {
  static void ScopeTurn() {
    var turn = Environment.GetEnvironmentVariable("SCOPETURN");
    if (turn != null) CS("modeFacing", Mathf.PI / 2f + float.Parse(turn, System.Globalization.CultureInfo.InvariantCulture) * Mathf.Deg2Rad);
    var drag = Environment.GetEnvironmentVariable("SCOPEDRAG");
    if (drag == null) return;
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
    CS("viewWant", ViewMode.ThreeD);
    string tab = "DrawCampaignTab";
    Action<EventType, Vector2> gui = (type, at) => { Event.current = new Event { type = type, mousePosition = at }; CM(tab, page, Time.unscaledTime); };
    var kept = (IDictionary)CF("msKept"); int saltBy = (int)typeof(ArenaApp).GetField("PwSalt", f2 | BindingFlags.Static).GetRawConstantValue();
    for (int boss = int.Parse(part.Split('/')[0]); boss < 10; boss += int.Parse(part.Split('/')[1])) {
      var p = new Profile { TutorialDone = true };
      for (int i = 0; i < boss; i++) p.BossBeaten(BossSchedule.Campaign.BossAt((i + 1) * 5), 0);
      host.Game.ProfileOverride = p;
      var type = BossSchedule.Campaign.BossAt((boss + 1) * 5); var figure = type == EnemyType.ReaperOfDawn ? EnemyType.ReaperOfDusk : type;
      CS("modeFacing", Mathf.PI / 2f);
      var mouse = new Vector2(page.center.x, page.y + 200f);
      string shown = null; float worst = 0f; int wrong = 0, away = 0, frames = 0;
      Action<EventType?> frame = ev => {
        Time.frameCount++; Time.time += 1f / 60f; Time.unscaledTime += 1f / 60f; Time.deltaTime = Time.unscaledDeltaTime = 1f / 60f;
        float asked = (float)CF("modeFacing");  // (the pictures are drawn from what the last frame's menu asked for)
        CM("PwDrawPanes");
        foreach (DictionaryEntry q in (IDictionary)CF("pwPanes")) {
          var pt = q.Value.GetType(); var box = (Rect)pt.GetField("Box").GetValue(q.Value);
          if (box.height < 100f || (int)pt.GetField("Drawn").GetValue(q.Value) != Time.frameCount) continue;
          shown = (string)q.Key; int id = unchecked(900 + (int)figure + (int)pt.GetField("Salt").GetValue(q.Value) * saltBy);
          if (!shown.StartsWith("enemy " + (int)figure)) { if (ev != null) wrong++; continue; }
          if (!kept.Contains(id)) continue;
          float face = (float)kept[id].GetType().GetField("Face").GetValue(kept[id]), off = Mathf.Abs(MathX.WrapPi(face - asked)) * Mathf.Rad2Deg;
          if (ev == null && asked == Mathf.PI / 2f) continue;
          frames++; worst = Mathf.Max(worst, off); if (off > 1f) away++;
        }
        if (ev != null) gui(ev.Value, mouse);
        gui(EventType.Repaint, mouse);
      };
      for (int i = 0; i < 6; i++) frame(null);  // (the pictures come in, a few a frame)
      frame(EventType.MouseDown);
      for (int i = 0; i < 12; i++) { mouse.x += 12f; frame(EventType.MouseDrag); }
      frame(EventType.MouseUp);
      for (int i = 0; i < 6; i++) frame(null);
      checks += 3;
      if (Mathf.Cos((float)CF("modeFacing")) < 0.5f) { fails++; Console.WriteLine("SCOPECHECK FAIL: {0}: dragged to the right, its front went left", figure); }
      if (wrong > 0) { fails++; Console.WriteLine("SCOPECHECK FAIL: {0}: another boss shown while dragging ({1} frames)", figure, wrong); }
      if (away > 0 || frames < 12) { fails++; Console.WriteLine("SCOPECHECK FAIL: {0}: facing another way than dragged in {1} of {2} frames, by up to {3:0} degrees", figure, away, frames, worst); }
    }
    if (part.StartsWith("0/")) {  // Quick Play's rolls through the bosses you've met, but not under the pointer
      var p = new Profile { TutorialDone = true, QuickPlays = 1 }; for (int i = 1; i <= 10; i++) p.BossBeaten(BossSchedule.Campaign.BossAt(i * 5), 0);
      host.Game.ProfileOverride = p; tab = "DrawQuickPlayTab";
      Func<Vector2, int> rolled = at => { var seen = new HashSet<int>(); for (int i = 0; i < 12; i++) { Time.unscaledTime += 0.5f; gui(EventType.Repaint, at); if (i > 0) seen.Add((int)CF("modeShown")); } return seen.Count; };
      checks += 2;
      int off = rolled(new Vector2(0f, 0f)), on = rolled(new Vector2(page.center.x, page.y + 200f));
      if (off < 3) { fails++; Console.WriteLine("SCOPECHECK FAIL: Quick Play's bosses don't roll by ({0} in 6 s)", off); }
      if (on != 1) { fails++; Console.WriteLine("SCOPECHECK FAIL: Quick Play's boss changed under the pointer ({0} in 6 s)", on); }
    }
    Console.WriteLine("SCOPECHECK {0} of {1} checks failed", fails, checks);
    Environment.Exit(fails == 0 ? 0 : 1);
  }
}
