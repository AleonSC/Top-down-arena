using System; using System.Collections; using System.Collections.Generic; using System.IO; using System.Reflection; using Arena; using UnityEngine;
// GRIPDUMP=<file> with CASTCLIP (ShotCast.cs): where the player's body, fists and weapon from Blender are in each frame, for grips.py (grips.sh) to look for hands in a weapon and a weapon in the body.
static partial class Shot {
  static string gripTo = Environment.GetEnvironmentVariable("GRIPDUMP"); static BinaryWriter gripW; static MemoryStream gripMesh = new MemoryStream(); static Dictionary<BmPart, int> gripIds = new Dictionary<BmPart, int>(); static Dictionary<BmPart, string> gripNames = new Dictionary<BmPart, string>(); static int gripLoaded = -1;
  sealed class GripPart { public BmPart P; public bool Bent, Held; public Vector3 O, X, Y, Z; public int At; }

  static void GripFrame(Action frame, float t) {
    if (gripW == null) gripW = new BinaryWriter(File.Create(gripTo));
    var parts = new List<GripPart>(); var items = (IList)typeof(ArenaApp).GetField("wpItems", f2).GetValue(app); var vn = typeof(ArenaApp).GetField("bmVn", f2); var bv = typeof(ArenaApp).GetField("bmV", f2);
    var baked = new Dictionary<GripPart, Vector3[]>(); GripPart last = null;
    Action bake = () => { if (last == null || !last.Bent) return; var v = new Vector3[last.P.V.Length]; Array.Copy((Vector3[])bv.GetValue(app), last.At, v, 0, v.Length); baked[last] = v; last = null; };
    ArenaApp.BmPlaced = (p, bent, o, x, y, z) => { bake(); last = new GripPart { P = p, Bent = bent, Held = items.Count > 0, O = o, X = x, Y = y, Z = z, At = (int)vn.GetValue(app) - p.V.Length }; parts.Add(last); };
    ArenaApp.ViewGpu = false; frame(); bake(); ArenaApp.ViewGpu = true; ArenaApp.BmPlaced = null;
    var loaded = (IDictionary)typeof(BmModel).GetField("loaded", BindingFlags.NonPublic | BindingFlags.Static).GetValue(null);
    if (loaded.Count != gripLoaded) { gripLoaded = loaded.Count;
      foreach (DictionaryEntry m in loaded) if (m.Value != null) foreach (DictionaryEntry q in (IDictionary)typeof(BmModel).GetField("parts", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(m.Value)) foreach (var l in (BmPart[])q.Value) gripNames[l] = m.Key + "." + q.Key; }
    V2 at = me.Disp; var mine = parts.FindAll(p => { string n; if (!gripNames.TryGetValue(p.P, out n)) n = gripNames[p.P] = "Hero.fist"; return (n.StartsWith("Hero") || n.StartsWith("Weapons")) && new V2(p.O.x - at.X, p.O.y - at.Y).Length < 160f; });  // (a part the game made itself: a fist fitted to its grip)
    gripW.Write(t); gripW.Write(mine.Count);
    foreach (var p in mine) { int id; bool isNew = !gripIds.TryGetValue(p.P, out id); if (isNew) gripIds[p.P] = id = gripIds.Count;
      gripW.Write(id); gripW.Write(isNew);
      if (isNew) { gripW.Write(gripNames[p.P]); gripW.Write(p.P.V.Length); foreach (var v in p.P.V) GripV(v); gripW.Write(p.P.T.Length); foreach (int i in p.P.T) gripW.Write(i); }
      gripW.Write(p.Held); gripW.Write(p.Bent && baked.ContainsKey(p)); GripV(p.O); GripV(p.X); GripV(p.Y); GripV(p.Z); if (p.Bent && baked.ContainsKey(p)) foreach (var v in baked[p]) GripV(v); }
    gripW.Flush();
  }
  static void GripV(Vector3 v) { gripW.Write(v.x); gripW.Write(v.y); gripW.Write(v.z); }
}
