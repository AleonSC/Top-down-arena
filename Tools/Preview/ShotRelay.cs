using System; using System.Collections; using System.Collections.Generic; using System.Diagnostics; using System.Linq; using System.Reflection; using Arena; using UnityEngine;
// RELAY=<theme's boss,...|all>: the themed arena laid again as the map grows, shrinks and has walls cut (ArenaLay.cs, ArenaKeep.cs): each change's frame timed, and what was
// laid in part held against all of it laid anew: every piece, its light, its place on the card. relay.sh runs it. RELAYROOMS=<n> pieces round the core (default 4). LIGHTQUADS=<n>: another budget for the light a frame works out (ArLitNow).
static partial class Shot {
  static void RelayCheck() {
    string env = Environment.GetEnvironmentVariable("RELAY");
    if (env == null) return;
    var g = host.Game; var at = typeof(ArenaApp);
    Func<string, FieldInfo> F = n => at.GetField(n, f2); Func<string, object> get = n => F(n).GetValue(app);
    Action<string> call = n => at.GetMethod(n, f2, null, Type.EmptyTypes, null).Invoke(app, null);
    var draw = at.GetMethod("DrawWorld", f2); var light = at.GetMethod("ArLightPiece", f2);
    Gl.Batched = Resources.Shaders = true; ArenaApp.ViewGpu = ArenaApp.ViewPose = true; Graphics.Card = (m, from, n, o) => { };
    var bosses = env == "all" ? new[] { "Warden", "HiveQueen", "ReaperOfDusk", "Eclipse", "Duelist", "Colossus", "Lich", "Singularity", "StormHerald", "Devourer" } : env.Split(',');
    var sw = new Stopwatch(); int bad = 0;
    Func<double> frame = () => {
      Time.time += 1f / 60f; Time.unscaledTime += 1f / 60f; Time.deltaTime = Time.unscaledDeltaTime = 1f / 60f; Time.frameCount++;
      GL.Tris.Clear(); GUI.Log.Clear(); Event.current = new Event { mousePosition = new Vector2 { x = -100, y = -100 } };
      F("holdT").SetValue(app, 0f); F("camFollow").SetValue(app, true); if (g.Me != null) F("camFocus").SetValue(app, g.Me.Disp);
      sw.Restart(); Gl.Use((Material)get("glMaterial")); Gl.Begin(); draw.Invoke(app, null); Gl.End(); return sw.Elapsed.TotalMilliseconds;
    };
    var core = Expansion.GridCore(); var cuts = Expansion.GridCoreCuts(); var rooms = new List<ExpansionRoom>(core); var steps = new List<List<ExpansionRoom>> { new List<ExpansionRoom>(rooms) };
    var shapes = new[] { PieceShape.TetL, PieceShape.TetT, PieceShape.TriI, PieceShape.Mono };
    for (int k = 0; k < int.Parse(Environment.GetEnvironmentVariable("RELAYROOMS") ?? "4"); k++) { var mo = Expansion.PlacementsFor(rooms, shapes[k % 4]); if (mo.Count == 0) break; rooms.AddRange(mo[(k * 7) % mo.Count].Rooms); steps.Add(new List<ExpansionRoom>(rooms)); }
    steps.Add(steps[steps.Count - 2]); steps.Add(steps[steps.Count - 2]); steps.Add(steps[2]); steps.Add(rooms);  // one away, back, most away, all back
    g.Diff.Set(DiffKnob.ArenaExpanding, 1f); g.Openings.Clear(); g.Openings.AddRange(cuts);
    foreach (string b in bosses) {
      ArenaApp.WallBossOverride = (EnemyType)Enum.Parse(typeof(EnemyType), b);
      double worst = 0, sum = 0; int n = 0, kept = 0, all = 0; string why = null;
      for (int s = 0; s < steps.Count; s++) {
        g.Expanded.Clear(); g.Expanded.AddRange(steps[s]); typeof(Game).GetField("expWorld", f2).SetValue(g, null);
        var me = g.Me; if (me != null) me.Pos = me.Disp = new V2(steps[s][steps[s].Count - 1].X + 200f, steps[s][steps[s].Count - 1].Y + 200f);
        if (s % 3 == 2) { g.Expanded.Clear(); g.Expanded.AddRange(steps[(s + 2) % steps.Count]); frame(); frame(); g.Expanded.Clear(); g.Expanded.AddRange(steps[s]); typeof(Game).GetField("expWorld", f2).SetValue(g, null); }  // (another change on its way: that laying is dropped)
        object warm = g.CurrentWorld, plan = g.ActiveLayout;  // (the sim's part, out of the time)
        var was = new HashSet<object>(((IEnumerable)get("arPieces")).Cast<object>());
        double ms = frame(); if (s > 0) { worst = Math.Max(worst, ms); sum += ms; n++; }
        for (int i = 0; i < 24; i++) { double m2 = frame(); if (s > 0) worst = Math.Max(worst, m2); }
        foreach (object p in (IEnumerable)get("arPieces")) { all++; if (was.Contains(p)) kept++; }
        string card = RelayCard(get); if (card != null && why == null) why = "step " + s + " on the card: " + card;
        var part = RelayAll(get, light); var slabs = RelaySlabs; F("arLaid").SetValue(app, null); frame(); var whole = RelayAll(get, light);
        foreach (var k in RelaySlabs) if (why == null && slabs.TryGetValue(k.Key, out string had) && !RelaySame(had, k.Value)) why = "step " + s + " slab\n    part  " + had + "\n    whole " + k.Value;
        for (int i = 0; why == null && i < Math.Max(part.Count, whole.Count); i++)
          if (i >= part.Count || i >= whole.Count || !RelaySame(part[i], whole[i])) why = "step " + s + " line " + i + " of " + part.Count + "/" + whole.Count + "\n    part  " + (i < part.Count ? part[i] : "-") + "\n    whole " + (i < whole.Count ? whole[i] : "-");
      }
      Console.WriteLine("RELAY {0,-13} change {1,6:0.0} ms avg {2,6:0.0} worst | kept {3,3:0}% | {4}", b, sum / n, worst, 100.0 * kept / all, why == null ? "same as laid whole" : "DIFFERENT: " + why);
      if (why != null) bad++;
    }
    Environment.Exit(bad > 0 ? 1 : 0);
  }

  static readonly Dictionary<Type, Dictionary<string, FieldInfo>> relayFields = new Dictionary<Type, Dictionary<string, FieldInfo>>();
  static Dictionary<string, FieldInfo> RelayFields(Type t) {
    if (!relayFields.TryGetValue(t, out var of)) relayFields[t] = of = t.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic).ToDictionary(f => f.Name);
    return of;
  }
  static object RelayField(object o, string n) => RelayFields(o.GetType())[n].GetValue(o);

  /// The same but for the light's last digit: it's kept by half pixels, so it goes a little by which corner there asked first.
  static bool RelaySame(string a, string b) {
    if (a == b) return true;
    var x = a.Split(' ', '='); var y = b.Split(' ', '=');
    if (x.Length != y.Length) return false;
    for (int i = 0; i < x.Length; i++) if (x[i] != y[i] && !(double.TryParse(x[i], out double p) && double.TryParse(y[i], out double q) && Math.Abs(p - q) < 0.01)) return false;
    return true;
  }

  /// Everything laid, a line each, in order, all of it lit.
  static List<string> RelayAll(Func<string, object> get, MethodInfo light) {
    var res = new List<string>();
    foreach (string list in new[] { "arPieces", "arPaint", "arOutside" })
      foreach (object p in (IEnumerable)get(list)) {
        if (list != "arOutside" && !(bool)RelayField(p, "Lit")) light.Invoke(app, new[] { p });
        res.Add(list + " " + RelayText(p));
      }
    foreach (object l in (IEnumerable)get("arLamps")) res.Add("lamp " + RelayText(l));
    foreach (string n in new[] { "rims", "tops" }) { var f = get("arNow").GetType().GetField(n, f2); if (f != null) foreach (object r in (IEnumerable)f.GetValue(get("arNow"))) res.Add(n + " " + RelayText(r)); }
    var slabs = (IDictionary)get("arSlabs"); var near = new Dictionary<object, string>();
    foreach (object k in slabs.Keys) if (slabs[k] != null && (bool)RelayField(slabs[k], "Lit")) near[k] = RelayText(slabs[k]);
    RelaySlabs = near; return res;
  }
  static Dictionary<object, string> RelaySlabs;  // the floor's, those in the picture

  static readonly HashSet<string> RelaySkip = new HashSet<string> { "Lit", "Draft", "Still", "StillFrom", "StillTo", "StillSent", "StillTris", "StillWires", "StillLight", "StillEnd", "StillLow", "StillHigh", "LitNow", "LightNow", "LightAt", "Bare" };
  static string RelayText(object o) { var sb = new System.Text.StringBuilder(); RelayText(o, sb); return sb.ToString(); }
  static void RelayText(object o, System.Text.StringBuilder to) {
    if (o == null) to.Append('-');
    else if (o is float) to.Append(Math.Round((float)o, 3));
    else if (o is string || o.GetType().IsPrimitive) to.Append(o);
    else if (o is IEnumerable) { to.Append('['); foreach (object x in (IEnumerable)o) RelayText(x, to); to.Append(']'); }
    else { to.Append('{'); foreach (var f in RelayFields(o.GetType())) if (!RelaySkip.Contains(f.Key)) { to.Append(f.Key).Append('='); RelayText(f.Value.GetValue(o), to); to.Append(' '); } to.Append('}'); }
  }

  /// What the card has of each piece that's on it: its own number, places and light. Null: all as it should be.
  static string RelayCard(Func<string, object> get) {
    var P = (Vector3[])get("arStP"); var C = (Color[])get("arStC"); var L = (Vector4[])get("arStLook"); int v = (int)get("arStillV"), seen = 0;
    var took = new HashSet<int>();
    foreach (object p in ((IEnumerable)get("arPieces")).Cast<object>().Concat(((IEnumerable)get("arPaint")).Cast<object>()).Concat(((IDictionary)get("arSlabs")).Values.Cast<object>().Where(x => x != null))) {
      int no = (int)RelayField(p, "Still"), from = (int)RelayField(p, "StillFrom"); if (no == 0) continue;
      if (!(bool)RelayField(p, "Lit")) return "a piece on it that isn't lit";
      if (no > 1 && !took.Add(no)) return "two pieces with number " + no;
      foreach (object q in (IEnumerable)RelayField(p, "Quads")) {
        if (from + 4 > v) return "past its end";
        if (L[from].x != no - 1) return "piece " + no + " is numbered " + L[from].x;
        var a = (Vector3)RelayField(q, "A"); var c = (Color)RelayField(q, "La");
        if (P[from].x != a.x || P[from].y != a.y || P[from].z != a.z) return "another place";
        if (C[from].r != c.r || C[from].g != c.g || C[from].b != c.b) return "another light";
        from += 4; seen++;
      }
    }
    return seen == 0 ? "nothing" : null;
  }
}
