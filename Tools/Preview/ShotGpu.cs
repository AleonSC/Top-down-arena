using System; using System.Collections.Generic; using System.IO; using System.Reflection; using Arena; using UnityEngine;
// GPU=1 (with VIEW=3d): the arena once more as it goes to the graphics card (Docs/ViewGpu.md), every mesh, setting and pose written to <name>.gpu, and
// the same frame through the camera on the CPU to <name>.cpu. gpu.py draws both with OpenGL (on the CPU: Mesa), the first with the game's
// own View.shader and Figures.shader, and says how far they are apart; the picture then shows the first.
//   GPU=2          models not posed on the card, only their triangles (F1, World, "Models posed on the graphics card" off)
//   GPULIGHT=pixel the models lit at each pixel
//   GPUHOLD=1      <name>.gpu is a frame held by a hit-pause: the one before it, drawn again (<name>.cpu a live one)
//   GPUFINE=0      <name>.cpu as the game draws it without the card: Blender's shapes coarser (default: as fine, so only mistakes differ)
static partial class Shot {
  static readonly string[] GpuNames = { "_PvLens", "_PvShake", "_PvHaze", "_PvFar", "_PvLow", "_PvBody", "_PvHole", "_PvRun", "_PvTint", "_PvGhost", "_GmRight", "_GmUp", "_GmAhead", "_GmLight", "_GmRim", "_PvArtCut", "_PvWorldX", "_PvWorldY", "_PvWorldZ", "_PvStill", "_PvStillX", "_PvStillY", "_PvStillRight" };
  /// One frame as it goes to the card (or through the camera on the CPU), to <name>.gpu (.cpu).
  static void GpuRecord(string name, bool gpu, Action frame) {
    int draws = 0, view = 0, sets = 0, passes = 0, posed = 0, other = 0, still = 0; Mesh whole = null; bool sheeted = false;  // (whole: the frame's own mesh, drawn first)
    long corners = 0; Texture2D pose = null; int poseAt = -1;
    using (var w = new BinaryWriter(File.Create(name + (gpu ? ".gpu" : ".cpu")))) {
      var sent = new Dictionary<Mesh, KeyValuePair<int, int>>();  // its version and number in the file
      int meshes = 0;
      GL.Cleared = colour => w.Write((byte)'C');
      Graphics.Card = (m, from, n, at) => {
        KeyValuePair<int, int> had;
        if (!sent.TryGetValue(m, out had) || had.Key != m.Version) {
          sent[m] = had = new KeyValuePair<int, int>(m.Version, meshes++); corners += m.V;
          w.Write((byte)'M'); w.Write(m.V); w.Write(m.I);
          for (int i = 0; i < m.V; i++) {
            var p = m.P[i]; var c = m.C[i]; var r = m.HasMore ? m.More[i] : default(Vector4); var q = m.HasWay ? m.N[i] : default(Vector3); var e = m.HasWay ? m.More2[i] : default(Vector4); var u = m.HasArt ? m.Art[i] : default(Vector4);
            foreach (float f in new[] { p.x, p.y, p.z, c.r, c.g, c.b, c.a, r.x, r.y, r.z, r.w, q.x, q.y, q.z, e.x, e.y, e.z, e.w, u.x, u.y, u.z, u.w }) w.Write(f);
          }
          for (int i = 0; i < m.I; i++) w.Write(m.Ix[i]);
        }
        string of = Material.Now.Of; float test; int own = of == "Shaders/View" ? Material.Now.Floats.TryGetValue("_PvTest", out test) && test == 4f ? 9 + Material.PassNow : 1 : of == "Shaders/Figures" ? 2 + Material.PassNow : 0;
        draws++; if (own > 0) view++; if (own > 1 && own < 9) posed++; if (own == 10) still++; if (own == 1 || own == 9) { whole = whole ?? m; if (m != whole) other++; } if (own > 0 && Material.Passes != passes) { passes = Material.Passes; sets++; }
        Texture had2; if (own > 1 && own != 9 && Material.Now.Textures.TryGetValue("_GmPose", out had2) && (had2 != pose || pose.Version != poseAt)) {
          pose = (Texture2D)had2; poseAt = pose.Version; w.Write((byte)'T'); w.Write(pose.w); w.Write(pose.h);
          for (int i = 0; i < pose.w * pose.h; i++) { var v = pose.Data[i]; w.Write(v.x); w.Write(v.y); w.Write(v.z); w.Write(v.w); }
        }
        w.Write((byte)'D'); w.Write(had.Value); w.Write(from); w.Write(n); w.Write((byte)(GL.Additive ? 1 : 0)); w.Write((byte)own);
        bool art = (own == 1 || own >= 9) && Material.Now.Words.Contains("PV_ART"); Texture sheet; w.Write((byte)(art ? 1 : 0));  // (with the arena's own pictures, Views/Arena: their sheet beside it)
        if (art && !sheeted && Material.Now.Textures.TryGetValue("_PvArt", out sheet) && sheet != null) { File.WriteAllBytes(name + ".sheet", ((Texture2D)sheet).File); sheeted = true; Texture bumps; if (Material.Now.Textures.TryGetValue("_PvArtBumps", out bumps) && bumps != null) File.WriteAllBytes(name + ".bumps", ((Texture2D)bumps).File); else File.Delete(name + ".bumps"); }
        if (own > 0) foreach (float f in new[] { at.m00, at.m01, at.m02, at.m03, at.m10, at.m11, at.m12, at.m13, at.m20, at.m21, at.m22, at.m23, at.m30, at.m31, at.m32, at.m33 }) w.Write(f);
        if (own > 0) foreach (var s in GpuNames) { Vector4 v; Material.Now.Vectors.TryGetValue(s, out v); w.Write(v.x); w.Write(v.y); w.Write(v.z); w.Write(v.w); }
      };
      frame();
      Graphics.Card = null; GL.Cleared = null;
    }
    Console.Error.WriteLine("{0}: {1} draws ({2} through the 3D view's shaders, set up {4} times; {5} of posed models, {7} of kept walls{6}), {3} corners in meshes", gpu ? "graphics card" : "CPU", draws, view, corners, sets, posed, other > 0 ? ", " + other + " of models as triangles" : "", still);
  }
  /// GPU=1 in a menu: its previews are asked for as pictures (Views/ThreeD/PreviewPane.cs) instead of drawn into it, before DrawMode; GpuFrames then
  /// records those, each at its place on the screen.
  static bool GpuMenu(string mode) {
    string how = Environment.GetEnvironmentVariable("GPU");
    if (how != "1" && how != "2" || mode == "hud") return false;
    Gl.Batched = Resources.Shaders = true;
    return true;
  }
  static void GpuPanes() {
    var all = (System.Collections.IDictionary)typeof(ArenaApp).GetField("pwPanes", f2).GetValue(app);
    foreach (var p in all.Values) p.GetType().GetField("Wanted").SetValue(p, true);
    typeof(ArenaApp).GetMethod("PwDrawPanes", f2).Invoke(app, null);
    foreach (System.Collections.DictionaryEntry p in all) if ((int)p.Value.GetType().GetField("Bad").GetValue(p.Value) > 0) throw new Exception("the menu preview \"" + p.Key + "\" failed");
  }
  static void GpuFrames(string name, bool menu = false) {
    string how = Environment.GetEnvironmentVariable("GPU");
    if (how != "1" && how != "2") return;
    var dw = typeof(ArenaApp).GetMethod("DrawWorld", f2);
    FigLight();  // FIGLIGHT=<k> (ShotFinisher.cs)
    float dt = Time.deltaTime, udt = Time.unscaledDeltaTime; Time.deltaTime = Time.unscaledDeltaTime = 0f;  // (nothing moves between the two)
    bool was = Gl.Batched; Gl.Batched = true; Resources.Shaders = true; ArenaApp.msKeepAll = true; ArenaApp.msFine = Environment.GetEnvironmentVariable("GPUFINE") != "0" && how == "1";  // (the CPU's figures whole too: it leaves out what it thinks is hidden, thin edges as well)
    Action frame = menu ? (Action)GpuPanes : () => { Gl.Use((Material)typeof(ArenaApp).GetField("glMaterial", f2).GetValue(app)); Gl.Begin(); dw.Invoke(app, null); Gl.End(); };
    ArenaApp.ViewGpu = true; ArenaApp.ViewPose = how == "1"; ArenaApp.gmPixelLight = Environment.GetEnvironmentVariable("GPULIGHT") == "pixel"; Graphics.Card = (m, from, n, at) => { };
    if (menu) { for (int i = 0; i < 6; i++) { Time.frameCount++; frame(); } var sw = System.Diagnostics.Stopwatch.StartNew(); for (int i = 0; i < 20; i++) { Time.frameCount++; Time.time += 1f / 60f; frame(); } Console.Error.WriteLine("menu previews: {0:0.0} ms a frame on the processor", sw.Elapsed.TotalMilliseconds / 20); }
    for (int i = 0; i < 8; i++) { Time.time += 1f / 60f; Time.unscaledTime += 1f / 60f; Time.frameCount++; frame(); }  // (some figures are then on it from earlier frames, as in the game)
    RescueHoundsScene(Environment.GetEnvironmentVariable("RHFILM"), frame);  // (ShotRescueHounds.cs)
    if (ArmCheck(name, frame) || StageClip(name) || GolemPlayClip(name, frame) || CallPlayClip(name, frame) || HiveClip(name, frame) || BeePlayClip(name, frame) || ThugRealClip(name, frame) || FoeClip(name, frame) || GuardFight(name, frame) || FinClip(name, frame) || GateClip(name, frame) || DoorClip(name, frame) || PortalClip(name, frame) || BossClip(name, frame) || GlitchClip(name, frame) || MeleeClip(name, frame) || KatanaClip(name, frame) || ShackleClip(name, frame) || KnuckleClip(name, frame) || NinjaClip(name, frame) || SlamClip(name, frame) || OrbitalClip(name, frame) || TwinClip(name, frame) || GreatClip(name, frame) || WalkClip(name, frame) || SoldierClip(name, frame) || FlickerClip(name, frame) || FrostClip(name, frame) || NeedlePlayClip(name, frame) || DartPlayClip(name, frame) || GorePlayClip(name, frame) || ShellPlayClip(name, frame) || AeroPlayClip(name, frame) || EmbolusPlayClip(name, frame) || SwarmPlayClip(name, frame) || OrbPlayClip(name, frame) || FanPlayClip(name, frame) || SangPlayClip(name, frame) || LeechPlayClip(name, frame) || VeinPlayClip(name, frame) || BoltPlayClip(name, frame) || HarvestPlayClip(name, frame) || ImplodePlayClip(name, frame) || WispPlayClip(name, frame) || ChalkPlayClip(name, frame) || WolfPlayClip(name, frame) || ChainPlayClip(name, frame) || BallClipLive(name, frame) || CastClip(name, frame) || MedicClip(name, frame) || DpsSoldierClip(name, frame) || ParryClip(name, frame)) { }  // BOSSCLIP=... (ShotBossClip.cs), GLITCHCLIP=... (ShotGlitch.cs): a frame after another instead
    else foreach (var gpu in new[] { true, false }) {
      ArenaApp.ViewGpu = gpu;
      if (Environment.GetEnvironmentVariable("GPUHOLD") == "1") {
        typeof(ArenaApp).GetField("holdT", f2).SetValue(app, gpu ? 1f : 0f); typeof(ArenaApp).GetField("holdOwed", f2).SetValue(app, false);
        if (gpu) frame();  // (kept; what's recorded is it again)
      }
      GpuRecord(name, gpu, frame);
    }
    Gl.Batched = was; Resources.Shaders = false; ArenaApp.msKeepAll = ArenaApp.msFine = false; ArenaApp.ViewGpu = true; ArenaApp.ViewPose = true; ArenaApp.gmPixelLight = false; Time.deltaTime = dt; Time.unscaledDeltaTime = udt;
  }
}
