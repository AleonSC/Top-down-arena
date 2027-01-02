// The 3D desk of Who's playing? itself (DeskScene.cs, DeskCream.cs), not only its menus: DESK=3d has the game build and tick its scene, and
// writes it down (parts, places, materials, the textures drawn into) for desk3d.py, which draws it with the game's own shaders.
//   DESK=3d Tools/Preview/shot.sh <name> who     DESK=3d,open the carousel out · 3d,hue the LED picker · 3d,load,<s> / 3d,eject,<s> a disk on its way
//   DESKHUE=<0-1> the LEDs' colour   DESKMOUSE=<x>,<y> your pointer (0-1, from the bottom left)   DESKCLICK=1 its button held
//   DESKPLAIN=1 the desk built in code   DESKKEY=<legend> that key pointed at   DESKDISKS=<n> that many profiles   DESKAGE=<s> since it first showed (the camera easing in)
using System; using System.Collections.Generic; using System.Globalization; using System.IO; using System.Reflection; using System.Text; using UnityEngine; using Arena;

partial class Shot {
  static bool Desk3d => (Environment.GetEnvironmentVariable("DESK") ?? "").StartsWith("3d");

  static object DeskCall(string m, params object[] a) {
    return typeof(ArenaApp).GetMethod(m, BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static).Invoke(deskApp, a);
  }
  static FieldInfo DeskField(string n) { return typeof(ArenaApp).GetField(n, BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static); }
  static ArenaApp deskApp;

  /// The scene built, a second's ticks run, its textures drawn: written to <name>.desk.json, .desk.bin and one .ui a texture.
  static void DeskScene3d(ArenaApp app, string name) {
    deskApp = app;
    var inv = CultureInfo.InvariantCulture;
    Func<string, string> env = Environment.GetEnvironmentVariable;
    var how = env("DESK").Split(',');
    bool toUi = GL.ToUi;
    GameObject.Real = true;
    ((Session)DeskField("session").GetValue(app)).Screen = AppScreen.Menu;
    DeskField("deskPrefLoaded").SetValue(app, true);
    if (env("DESKHUE") != null) DeskField("deskHue").SetValue(app, float.Parse(env("DESKHUE"), inv));
    if (env("DESKPLAIN") != null) { DeskField("deskCreamRead").SetValue(null, true); DeskField("deskCream").SetValue(null, false); }
    if (how.Length > 1 && how[1] == "open") DeskField("deskRackOpen").SetValue(app, true);
    if (how.Length > 1 && how[1] == "hue") DeskField("deskHueOpen").SetValue(app, true);
    if (how.Length > 2) {
      DeskField(how[1] == "eject" ? "deskEject" : "deskLoad").SetValue(app, true); DeskField("deskSlotProfile").SetValue(app, 0); DeskField("deskDiskName").SetValue(app, "ACE");
      if (float.Parse(how[2], inv) > 0.4f && how[1] == "load") DeskField("whoOpen").SetValue(app, false);
    }
    var p = (env("DESKMOUSE") ?? "0.5,0.5").Split(',');
    Input.mousePosition = new Vector3(float.Parse(p[0], inv) * UnityEngine.Screen.width, float.Parse(p[1], inv) * UnityEngine.Screen.height, 0f);
    Input.Held = env("DESKCLICK") != null;
    float end = Time.unscaledTime;
    Time.unscaledDeltaTime = 1f / 30f;
    for (int i = 0; i < 60; i++) {
      Time.unscaledTime = end - (59 - i) / 30f;
      if (how.Length > 2) { DeskField("deskT").SetValue(app, float.Parse(how[2], inv)); DeskField("deskPrevT").SetValue(app, float.Parse(how[2], inv)); }
      if (i > 0) DeskField("deskShownAt").SetValue(app, end - float.Parse(env("DESKAGE") ?? "9", inv));
      if (env("DESKKEY") != null) {
        var keys = (System.Collections.IList)DeskField("deskKeys").GetValue(app);
        for (int k = 0; k < keys.Count; k++) if ((string)keys[k].GetType().GetField("legend").GetValue(keys[k]) == env("DESKKEY")) DeskField("deskHover").SetValue(app, k);
      }
      var who = (System.Collections.IList)DeskField("whoList").GetValue(app);
      while (env("DESKDISKS") != null && who.Count > int.Parse(env("DESKDISKS"))) who.RemoveAt(who.Count - 1);
      while (env("DESKDISKS") != null && who.Count > 0 && who.Count < int.Parse(env("DESKDISKS"))) who.Add(who[who.Count % 3]);
      DeskCall("TickDesk");
      if (i < 2 || i == 59) {  // (a disk shows once its face is drawn, so twice)
        Event.current = new Event { type = EventType.Repaint, mousePosition = new Vector2(-1000f, -1000f) };
        GL.ToUi = true;
        DeskCall("EnsureDeskTextures"); DeskCall("DrawDeskTextures");
        GL.ToUi = false;
      }
    }
    DeskCall("TickDesk");
    WriteDesk(app, name);
    GL.ToUi = toUi;
    Event.current = new Event { type = EventType.Repaint, mousePosition = env("DESKMOUSE") == null ? new Vector2(-1000f, -1000f) : new Vector2(Input.mousePosition.x, UnityEngine.Screen.height - Input.mousePosition.y) };
    GL.Tris.Clear(); GUI.Log.Clear();  // (the flat menus' background, drawn before this: the desk covers it)
    DeskCall("DeskGuiBegin");  // what it draws on the UI, under the menus
  }

  static string N(params float[] f) { return "[" + string.Join(",", Array.ConvertAll(f, x => x.ToString("R", CultureInfo.InvariantCulture))) + "]"; }

  static void WriteDesk(ArenaApp app, string name) {
    var js = new StringBuilder(); var bin = new BinaryWriter(File.Create(name + ".desk.bin"));
    var textures = new List<Texture>(); var texJs = new List<string>(); var draws = new List<string>(); var lights = new List<string>();
    Func<Texture, int> tex = t => {
      if (t == null) return -1;
      int i = textures.IndexOf(t);
      if (i >= 0) return i;
      textures.Add(t); i = textures.Count - 1;
      var rt = t as RenderTexture; var t2 = t as Texture2D;
      if (rt != null) { File.WriteAllLines(name + ".rt" + i + ".ui", rt.Log.ToArray()); File.WriteAllBytes(name + ".rt" + i + ".tris", new byte[0]); texJs.Add("{\"rt\":" + i + "}"); }
      else if (t2.File != null) { bin.Flush(); texJs.Add("{\"file\":[" + bin.BaseStream.Position + "," + t2.File.Length + "]}"); bin.Write(t2.File); }
      else {
        int w = t2.w, h = t2.h; bin.Flush(); texJs.Add("{\"raw\":[" + bin.BaseStream.Position + "," + w + "," + h + "],\"repeat\":" + (t2.wrapMode == TextureWrapMode.Repeat ? 1 : 0) + "}");
        for (int k = 0; k < w * h; k++) { var c = t2.px32 != null ? t2.px32[k] : t2.px == null ? new Color32(255, 255, 255, 255) : new Color32((byte)(Mathf.Clamp01(t2.px[k].r) * 255), (byte)(Mathf.Clamp01(t2.px[k].g) * 255), (byte)(Mathf.Clamp01(t2.px[k].b) * 255), 255); bin.Write(c.r); bin.Write(c.g); bin.Write(c.b); bin.Write(c.a); }
      }
      return i;
    };
    Func<float[], string> put = f => { while (bin.BaseStream.Position % 4 != 0) bin.Write((byte)0); bin.Flush(); long at = bin.BaseStream.Position; foreach (var x in f) bin.Write(x); return "[" + at + "," + f.Length + "]"; };
    foreach (var g in GameObject.All) {
      if (!g.Shown) continue;
      MeshFilter mf = null; MeshRenderer mr = null; Light li = null;
      foreach (var c in g.Parts) { mf = mf ?? c as MeshFilter; mr = mr ?? c as MeshRenderer; li = li ?? c as Light; }
      Vector3 at = new Vector3(0f, 0f, 0f), x = Vector3.right, y = Vector3.up, z = Vector3.forward;
      for (var t = g.transform; t != null; t = t.Parent) {
        Func<Vector3, Vector3> turn = v => t.rotation * new Vector3(v.x * t.localScale.x, v.y * t.localScale.y, v.z * t.localScale.z);
        at = turn(at) + t.position; x = turn(x); y = turn(y); z = turn(z);
      }
      if (li != null && li.enabled) lights.Add("{\"type\":" + (int)li.type + ",\"at\":" + N(at.x, at.y, at.z) + ",\"dir\":" + N(z.x, z.y, z.z) + ",\"color\":" + N(li.color.r * li.intensity, li.color.g * li.intensity, li.color.b * li.intensity) + ",\"range\":" + N(li.range) + ",\"angle\":" + N(li.spotAngle) + "}");
      if (mf == null || mr == null) continue;
      var m = mf.sharedMesh; var mat = mr.sharedMaterial;
      var pos = new float[m.vertices.Length * 3];
      for (int i = 0; i < m.vertices.Length; i++) { pos[i * 3] = m.vertices[i].x; pos[i * 3 + 1] = m.vertices[i].y; pos[i * 3 + 2] = m.vertices[i].z; }
      Func<Vector2[], string> two = u => { if (u == null) return "null"; var f = new float[u.Length * 2]; for (int i = 0; i < u.Length; i++) { f[i * 2] = u[i].x; f[i * 2 + 1] = u[i].y; } return put(f); };
      string col = "null";
      if (m.colors != null) { var f = new float[m.colors.Length * 4]; for (int i = 0; i < m.colors.Length; i++) { f[i * 4] = m.colors[i].r; f[i * 4 + 1] = m.colors[i].g; f[i * 4 + 2] = m.colors[i].b; f[i * 4 + 3] = m.colors[i].a; } col = put(f); }
      var props = new List<string>();
      foreach (var kv in mat.Vectors) props.Add("\"" + kv.Key + "\":" + N(kv.Value.x, kv.Value.y, kv.Value.z, kv.Value.w));
      foreach (var kv in mat.Floats) props.Add("\"" + kv.Key + "\":" + N(kv.Value));
      var tx = new List<string>();
      foreach (var kv in mat.Textures) tx.Add("\"" + kv.Key + "\":" + tex(kv.Value));
      draws.Add("{\"name\":\"" + g.name + "\",\"shader\":\"" + (mat.shader == null ? "" : mat.shader.name) + "\",\"queue\":" + mat.renderQueue + ",\"pos\":" + put(pos) + ",\"uv\":" + two(m.uv) + ",\"uv2\":" + two(m.uv2) + ",\"uv3\":" + two(m.uv3)
        + ",\"colors\":" + col + ",\"tris\":" + put(Array.ConvertAll(m.triangles, i => (float)i)) + ",\"m\":" + N(x.x, x.y, x.z, 0f, y.x, y.y, y.z, 0f, z.x, z.y, z.z, 0f, at.x, at.y, at.z, 1f)
        + ",\"color\":" + N(mat.color.r, mat.color.g, mat.color.b, mat.color.a) + ",\"main\":" + tex(mat.mainTexture) + ",\"st\":" + N(mat.mainTextureScale.x, mat.mainTextureScale.y, mat.mainTextureOffset.x, mat.mainTextureOffset.y)
        + ",\"props\":{" + string.Join(",", props) + "},\"tex\":{" + string.Join(",", tx) + "}}");
    }
    var cam = (Camera)DeskField("deskCam").GetValue(app);
    var ct = cam.transform; var cz = ct.rotation * Vector3.forward; var cy = ct.rotation * Vector3.up; var cx = ct.rotation * Vector3.right;
    var glob = new List<string>();
    foreach (var kv in Shader.Globals) glob.Add("\"" + kv.Key + "\":" + N(kv.Value.x, kv.Value.y, kv.Value.z, kv.Value.w));
    var amb = RenderSettings.ambientLight;
    js.Append("{\"cam\":{\"at\":" + N(ct.position.x, ct.position.y, ct.position.z) + ",\"x\":" + N(cx.x, cx.y, cx.z) + ",\"y\":" + N(cy.x, cy.y, cy.z) + ",\"z\":" + N(cz.x, cz.y, cz.z) + ",\"fov\":" + N(cam.fieldOfView) + ",\"near\":" + N(cam.nearClipPlane) + ",\"far\":" + N(cam.farClipPlane) + ",\"clear\":" + N(cam.backgroundColor.r, cam.backgroundColor.g, cam.backgroundColor.b)
      + "},\"ambient\":" + N(amb.r, amb.g, amb.b) + ",\"globals\":{" + string.Join(",", glob) + "},\"lights\":[" + string.Join(",", lights) + "],\"textures\":[" + string.Join(",", texJs) + "],\n\"draws\":[\n" + string.Join(",\n", draws) + "]}");
    bin.Close();
    File.WriteAllText(name + ".desk.json", js.ToString());
  }
}
