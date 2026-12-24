using System; using System.Collections.Generic; using System.IO; using System.Reflection; using Arena; using UnityEngine;
// GPU=1 (with VIEW=3d): the arena once more as it goes to the graphics card (Docs/ViewGpu.md), every mesh and setting written to <name>.gpu, and
// the same frame through the camera on the CPU to <name>.cpu. gpu.py draws both with OpenGL (on the CPU: Mesa), the first with the game's
// own View.shader, and says how far they are apart; the picture then shows the first.
static partial class Shot {
  static readonly string[] GpuNames = { "_PvLens", "_PvShake", "_PvHaze", "_PvFar", "_PvLow", "_PvBody", "_PvHole", "_PvRun", "_PvTint", "_PvGhost" };
  static void GpuFrames(string name) {
    if (Environment.GetEnvironmentVariable("GPU") != "1") return;
    var dw = typeof(ArenaApp).GetMethod("DrawWorld", f2);
    float dt = Time.deltaTime, udt = Time.unscaledDeltaTime; Time.deltaTime = Time.unscaledDeltaTime = 0f;  // (nothing moves between the two)
    bool was = Gl.Batched; Gl.Batched = true; Resources.Shaders = true; ArenaApp.msKeepAll = true;  // (the CPU's figures whole too: it leaves out what it thinks is hidden, thin edges as well)
    Action frame = () => { Gl.Use((Material)typeof(ArenaApp).GetField("glMaterial", f2).GetValue(app)); Gl.Begin(); dw.Invoke(app, null); Gl.End(); };
    ArenaApp.ViewGpu = true; Graphics.Card = (m, from, n, at) => { };
    for (int i = 0; i < 8; i++) { Time.time += 1f / 60f; Time.unscaledTime += 1f / 60f; Time.frameCount++; frame(); }  // (some figures are then on it from earlier frames, as in the game)
    foreach (var gpu in new[] { true, false }) {
      ArenaApp.ViewGpu = gpu;
      int draws = 0, view = 0, sets = 0, passes = 0; long corners = 0;
      using (var w = new BinaryWriter(File.Create(name + (gpu ? ".gpu" : ".cpu")))) {
        var sent = new Dictionary<Mesh, KeyValuePair<int, int>>();  // its version and number in the file
        int meshes = 0;
        Graphics.Card = (m, from, n, at) => {
          KeyValuePair<int, int> had;
          if (!sent.TryGetValue(m, out had) || had.Key != m.Version) {
            sent[m] = had = new KeyValuePair<int, int>(m.Version, meshes++); corners += m.V;
            w.Write((byte)'M'); w.Write(m.V); w.Write(m.I);
            for (int i = 0; i < m.V; i++) { var p = m.P[i]; var c = m.C[i]; var r = m.HasMore ? m.More[i] : default(Vector4); var u = m.HasArt ? m.Art[i] : default(Vector2); foreach (float f in new[] { p.x, p.y, p.z, c.r, c.g, c.b, c.a, r.x, r.y, r.z, r.w, u.x, u.y }) w.Write(f); }
            for (int i = 0; i < m.I; i++) w.Write(m.Ix[i]);
          }
          bool own = Material.Now.Of == "Shaders/View"; draws++; if (own) view++; if (own && Material.Passes != passes) { passes = Material.Passes; sets++; }
          w.Write((byte)'D'); w.Write(had.Value); w.Write(from); w.Write(n); w.Write((byte)(GL.Additive ? 1 : 0)); w.Write((byte)(!own ? 0 : Material.Now.Words.Contains("PV_ART") ? 2 : 1));  // 2: with the arena's own pictures (Views/Arena), their sheet beside it
          Texture sheet; if (own && draws == 1 + (draws - view) && Material.Now.Textures.TryGetValue("_PvArt", out sheet) && sheet != null) File.WriteAllBytes(name + ".sheet", ((Texture2D)sheet).File);
          if (own) foreach (float f in new[] { at.m00, at.m01, at.m02, at.m03, at.m10, at.m11, at.m12, at.m13, at.m20, at.m21, at.m22, at.m23, at.m30, at.m31, at.m32, at.m33 }) w.Write(f);
          if (own) foreach (var s in GpuNames) { var v = Material.Now.Vectors[s]; w.Write(v.x); w.Write(v.y); w.Write(v.z); w.Write(v.w); }
        };
        frame();
        Graphics.Card = null;
      }
      Console.Error.WriteLine("{0}: {1} draws ({2} through View.shader, set up {4} times), {3} corners sent", gpu ? "graphics card" : "CPU", draws, view, corners, sets);
    }
    Gl.Batched = was; Resources.Shaders = false; ArenaApp.msKeepAll = false; ArenaApp.ViewGpu = true; Time.deltaTime = dt; Time.unscaledDeltaTime = udt;
  }
}
