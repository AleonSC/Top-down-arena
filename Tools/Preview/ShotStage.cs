using System; using System.Collections; using System.Collections.Generic; using System.IO; using System.Linq; using System.Reflection; using Arena; using UnityEngine;
// STAGECLIP=<WeaponId>[:alt|:ability|:ult|:skin|:chicken][,...] (:ability2, :ult3, ...: another of its role's) (GPU=1 VIEW=3d, mode lobby; stage.sh runs it, a weapon a run, and makes the sheets): the lobby's loadout preview (ShowcaseDeck.cs)
// playing that weapon as the game does, a frame after another: its private game stepped, its picture drawn (PwDrawPanes), then asked for again (OnGUI). <name>-000.gpu, ...
// STAGETO=<s> (4) how long, STAGEFROM=<s> (0.4), STAGEEVERY=<frames> (6), STAGEZOOM (1.6), STAGETURN=<deg> (its turntable held there; 0), STAGENEAR=<px> (framed on the player and that far ahead of it, not out to the furthest dummy).
static partial class Shot {
  static bool StageClip(string name) {
    var env = Environment.GetEnvironmentVariable("STAGECLIP"); if (env == null) return false;
    var ci = System.Globalization.CultureInfo.InvariantCulture;
    Func<string, float, float> num = (k, d) => { var v = Environment.GetEnvironmentVariable(k); return v == null ? d : float.Parse(v, ci); };
    float from = num("STAGEFROM", 0.4f), to = num("STAGETO", 4f); int every = (int)num("STAGEEVERY", 6f); float near = num("STAGENEAR", 0f);
    CS("showcaseMute", true); CS("showcaseZoom", num("STAGEZOOM", 1.6f)); CS("deckShut", true); CS("deckShutLoaded", true); CS("pwSpinLoaded", true); CS("pwSpinOn", false);
    ArenaApp.foeShotLook = (int)num("FOELOOK", ArenaApp.foeShotLook);
    ArenaApp.pwFirstTurn = num("STAGETURN", 0f) * Mathf.Deg2Rad;
    var panes = (IDictionary)CF("pwPanes"); var box = (Rect)panes["showcase"].GetType().GetField("Box").GetValue(panes["showcase"]);
    var le = host.Lobby[host.MyId]; var steps = new List<string>(); int n = 0;
    foreach (var one in env.Split(',')) {
      var q = one.Split(':'); string slot = q.Length > 1 ? q[1] : "main"; byte pick = 0; if (slot.Length > 3 && char.IsDigit(slot[slot.Length - 1])) { pick = (byte)(slot[slot.Length - 1] - '1'); slot = slot.Substring(0, slot.Length - 1); } var w = Defs.WeaponOf((WeaponId)Enum.Parse(typeof(WeaponId), q[0]));
      le.Role = w.Role; le.Kit = w.Kit; le.Weapon = (byte)w.Choice; le.Ability = slot == "ability" ? pick : (byte)0; le.Ult = slot == "ult" ? pick : (byte)0;
      CS("showcaseAlt", slot == "alt"); CS("detailSel", slot == "ability" ? 1 : slot == "ult" ? 2 : 0);
      foreach (DictionaryEntry p in panes) p.Value.GetType().GetField("Wanted").SetValue(p.Value, false);
      for (int i = 0; i < to * 60f; i++) {
        Time.time += 1f / 60f; Time.unscaledTime += 1f / 60f; Time.deltaTime = Time.unscaledDeltaTime = 1f / 60f; Time.frameCount++;
        CM("StepDeck", 1f / 60f, false);
        foreach (DictionaryEntry tb in (IDictionary)CF("pwTables")) tb.Value.GetType().GetField("By").SetValue(tb.Value, ArenaApp.pwFirstTurn);  // (held there)
        if (near > 0f) { var deck = typeof(ArenaApp).GetProperty("showcase", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(app); deck.GetType().GetProperty("Extent").SetValue(deck, near); }
        Action draw = () => CM("PwDrawPanes");
        if (i >= from * 60f && i % every == 0) { GpuRecord(name + "-" + n++.ToString("000"), true, draw); steps.Add(one + " " + (i / 60f).ToString("0.00", ci)); }
        else { Graphics.Card = (a, x, y, z) => { }; draw(); Graphics.Card = null; }
        foreach (DictionaryEntry p in panes) if ((int)p.Value.GetType().GetField("Bad").GetValue(p.Value) > 0) throw new Exception("the preview \"" + p.Key + "\" failed: " + one);
        Event.current = new Event { type = EventType.Repaint, mousePosition = new Vector2(-100f, -100f) };
        if (slot == "skin" || slot == "chicken") {  // the Look tab's weapon skin stage instead (WeaponSkinUi.cs), the standard look or the Rubber Chicken
          CS("skinKit", w.Kit); CS("skinRole", w.Role); CS("skinWeapon", (int)w.Choice);
          box = (Rect)typeof(ArenaApp).GetProperty("HbScope", BindingFlags.NonPublic | BindingFlags.Static).GetValue(null);
          CM("DrawSkinOnStage", typeof(ArenaApp).GetProperty("HbStand", BindingFlags.NonPublic | BindingFlags.Static).GetValue(null), 2.1f, w, slot == "chicken" ? Expertise.Skin("twin-chicken") : null, Time.unscaledTime);
        } else CM("DrawShowcase", le, box, Defs.Get(le.Role).Color.ToColor());
        GL.Tris.Clear(); GUI.Log.Clear();
      }
    }
    File.WriteAllLines(name + ".steps", steps); File.WriteAllText(name + ".log", ""); File.WriteAllText(name + ".box", string.Format(ci, "{0} {1} {2} {3}", box.x, box.y, box.width, box.height));
    Environment.Exit(0); return true;
  }
}
