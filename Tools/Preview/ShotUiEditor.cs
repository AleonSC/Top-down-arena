using System; using System.Reflection; using Arena; using UnityEngine;
// The UI Editor over any mode (UiEditorUi.cs, Docs/UiEditor.md):
//   UIED=wc shot.sh x hud              the Wave cleared window from SAMPLE data, under the editor
//   UIED=hud,live shot.sh x hud        LIVE: the editor over the mode's own screen (hud, picker, shop, lobby)
// UIEDSEL=<part key>|el:<id>|col:<key> picks one (handles, inspector). UIEDELS=1 adds a few demo elements of your own.
// UIEDTUNE=key=value;... sets tunables first (numbers, or x,y,w,h for a box). UIEDPLAY=1 the PLAY mode, UIEDHELP=1 the ? sheet,
// UIEDPANELS=0 hides the side panels, UIEDADD=<kind> the add tool armed. UIEDSAMPLE=party,pieces,chests,status (e.g. 2,0,3,pb).
static partial class Shot {
  static void UiEdPreview() {
    var env = Environment.GetEnvironmentVariable("UIED");
    if (env == null) return;
    var p = env.Split(',');
    string[] screens = { "wc", "hud", "pick", "shop", "lobby", "menu" };
    var tune = Environment.GetEnvironmentVariable("UIEDTUNE");
    if (tune != null)
      foreach (var kv in tune.Split(';')) {
        var q = kv.Split('='); if (q.Length != 2) continue;
        var n = q[1].Split(',');
        Func<int, float> f = i => float.Parse(n[i], System.Globalization.CultureInfo.InvariantCulture);
        if (n.Length == 4) UiTune.SetBox(q[0], new UiBox(f(0), f(1), f(2), f(3)));
        else { float v; if (float.TryParse(q[1], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out v)) UiTune.SetNum(q[0], v); else UiTune.SetText(q[0], q[1]); }
      }
    if (Environment.GetEnvironmentVariable("UIEDELS") != null) {
      UiDoc.Add(new UiEl { Screen = "wc", Kind = UiElKind.Panel, X = 360f, Y = 536f, W = 560f, H = 150f, Text = "YOUR OWN PANEL", Size = 14, Color = "Head" });
      UiDoc.Add(new UiEl { Screen = "wc", Kind = UiElKind.Text, X = 384f, Y = 572f, W = 300f, H = 24f, Text = "{name:upper} · {gold:n0} gold · wave {wave}", Size = 15, Color = "Body" });
      UiDoc.Add(new UiEl { Screen = "wc", Kind = UiElKind.Tag, X = 700f, Y = 574f, W = 70f, H = 20f, Text = "NEW", Color = "Gold" });
      UiDoc.Add(new UiEl { Screen = "wc", Kind = UiElKind.Key, X = 384f, Y = 606f, W = 160f, H = 36f, Text = "READY", Size = 16, Action = "ready", Color = "Gold" });
      UiDoc.Add(new UiEl { Screen = "wc", Kind = UiElKind.Dropdown, X = 556f, Y = 609f, W = 170f, H = 30f, Choices = "Results|Next wave|Chests", Action = "tab" });
      UiDoc.Add(new UiEl { Screen = "wc", Kind = UiElKind.Switch, X = 740f, Y = 612f, W = 160f, H = 24f, Text = "Auto-ready", Action = "autoready", Value = "{autoready}" });
      UiDoc.Add(new UiEl { Screen = "wc", Kind = UiElKind.Bar, X = 384f, Y = 658f, W = 516f, H = 8f, Value = "0.6", Color = "Gold" });
    }
    if (Time.unscaledTime < 10f) Time.unscaledTime = 10f;  // (the box drops in from its birth time: settled)
    typeof(ArenaApp).GetMethod("OpenUiEditor", f2).Invoke(app, null);
    set("uiedScreen", Math.Max(0, Array.IndexOf(screens, p[0])));
    set("uiedSample", !(p.Length > 1 && p[1] == "live"));
    var sample = Environment.GetEnvironmentVariable("UIEDSAMPLE");
    if (sample != null) { var s = sample.Split(','); set("uiedParty", int.Parse(s[0])); if (s.Length > 1) set("uiedPieces", int.Parse(s[1])); if (s.Length > 2) set("uiedChests", int.Parse(s[2])); if (s.Length > 3) set("uiedStatus", s[3]); }
    var sel = Environment.GetEnvironmentVariable("UIEDSEL");
    if (Environment.GetEnvironmentVariable("UIEDPLAY") != null) set("uiedPlay", true);
    if (Environment.GetEnvironmentVariable("UIEDHELP") != null) set("uiedHelp", true);
    if (Environment.GetEnvironmentVariable("UIEDMENU") != null) set("uiedMenuWin", int.Parse(Environment.GetEnvironmentVariable("UIEDMENU")));  // UIEDMENU=0-4: the Esc menu sample's list, Settings, How to play, Records, Quit
    if (Environment.GetEnvironmentVariable("UIEDPANELS") == "0") set("uiedPanels", false);
    if (Environment.GetEnvironmentVariable("UIEDADD") != null) { set("uiedAdding", true); set("uiedAddKind", Enum.Parse(typeof(UiElKind), Environment.GetEnvironmentVariable("UIEDADD"), true)); }
    Event.current.type = EventType.Repaint; set("glMaterial", new Material(null)); GL.ToUi = true;
    var draw = typeof(ArenaApp).GetMethod("DrawScreens", f2);
    if (sel != null) {
      // a first frame notes the parts, then the pick is made and the shot drawn over the cleared first one
      int tris0 = GL.Tris.Count, log0 = GUI.Log.Count;
      draw.Invoke(app, null);
      GL.Tris.RemoveRange(tris0, GL.Tris.Count - tris0); GUI.Log.RemoveRange(log0, GUI.Log.Count - log0);
      if (sel.StartsWith("el:")) set("uiedSelEl", UiDoc.All[int.Parse(sel.Substring(3))].Id);
      else if (sel.StartsWith("col:")) set("uiedSelCol", sel.Substring(4));
      else set("uiedSel", sel);
    }
    draw.Invoke(app, null);
    GL.ToUi = false;
  }
}
