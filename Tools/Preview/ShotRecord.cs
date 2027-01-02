using System; using System.Collections; using System.Collections.Generic; using System.IO; using System.Linq; using System.Reflection; using Arena; using UnityEngine;
// RECORD=<folder>: every boss's clips (Assets/Resources/Models/*Moves.bytes) played through the game's own drawing, each of its parts where the game puts it,
// 30 times a second, into <folder>/<Boss>Moves.rec; then it stops. RECORDONLY=Warden,Lich: those. Tools/Blender/blend_moves.py makes the .blend files of it.
static partial class Shot {
  static readonly string[] recBosses = { "Warden", "Queen", "Reaper", "Singularity", "Colossus", "Duelist", "Lich", "Herald", "Devourer", "Eclipse" };
  const float RecFps = 30f;
  static readonly int recDevourChips = (int)typeof(ArenaApp).GetField("DvChips", BindingFlags.NonPublic | BindingFlags.Static).GetRawConstantValue();
  static FieldInfo RecF(string n) { return typeof(ArenaApp).GetField(n, f2); }
  static T RecGet<T>(string n) { return (T)RecF(n).GetValue(app); }
  static FieldInfo RecIn(object o, string n) { for (var t = o.GetType(); ; t = t.BaseType) { var f = t.GetField(n, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.DeclaredOnly); if (f != null) return f; } }

  /// The boss a clip is made for, and the stage it's in then (its state's Stage, as a number).
  static EnemyType RecType(string boss, string clip, out int stage) {
    stage = 0;
    switch (boss) {
      case "Queen": stage = clip == "ToFrenzy" ? 1 : 0; return EnemyType.HiveQueen;
      case "Reaper": return "Unfurl,Warm,Beam,Suck,Blast,Chase,FallIn,Braced,Broken,Hung,Leap,Crack".Split(',').Contains(clip) ? EnemyType.DualReaper : EnemyType.ReaperOfDusk;
      case "Lich": stage = clip[0] == 'W' && clip != "WBorn" ? 3 : 0; return EnemyType.Lich;
      case "Herald": return EnemyType.StormHerald;
      default: return (EnemyType)Enum.Parse(typeof(EnemyType), boss);
    }
  }

  static void Record() {
    string to = Environment.GetEnvironmentVariable("RECORD"); if (to == null) return;
    Directory.CreateDirectory(to);
    var only = Environment.GetEnvironmentVariable("RECORDONLY"); UnityEngine.Time.deltaTime = 1f / RecFps; ArenaApp.BossLevel = 0;
    foreach (var boss in recBosses) if (only == null || only.Split(',').Contains(boss)) RecordBoss(boss, Path.Combine(to, boss + "Moves.rec"));
    Environment.Exit(0);
  }

  sealed class RecTrack { public int Mesh; public string Name; public BinaryWriter W = new BinaryWriter(new MemoryStream()); public int Frames; }

  static void RecordBoss(string boss, string file) {
    var g = host.Game; g.Enemies.Clear(); g.Bullets.Clear(); g.Minions.Clear(); g.Zones.Clear(); g.Props.Clear(); g.Effects.Clear(); g.Bot = false;
    var clips = BossClips.Get(boss + "Moves"); var all = (IDictionary)typeof(BossClips).GetField("clips", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(clips);
    var motionHad = typeof(ArenaApp).GetMethod("BossMotionHad", f2); var lookOf = typeof(ArenaApp).GetMethod("MsLookOf", f2); var begin = typeof(ArenaApp).GetMethod("MsBegin", f2);
    var foes = new Dictionary<string, Enemy>(); var tracks = new Dictionary<string, RecTrack>(); var meshes = new List<BmPart>(); var meshAt = new Dictionary<BmPart, int>();
    var names = new Dictionary<BmPart, string>(); var levels = new Dictionary<BmPart, int>(); int named = -1, frame = 0; var marks = new List<string>(); int solids = 0;
    var loaded = (IDictionary)typeof(BmModel).GetField("loaded", BindingFlags.NonPublic | BindingFlags.Static).GetValue(null);
    foreach (BossClips.Clip clip in all.Values) {
      int stage; var type = RecType(boss, clip.Name, out stage); string who = type + "/" + stage; Enemy e;
      if (!foes.TryGetValue(who, out e)) {
        e = foes[who] = (Enemy)typeof(Game).GetMethod("SpawnEnemyAt", f2).Invoke(g, new object[] { type, Game.ArenaMid, 0f, 0, false });
        e.Spawning = false; e.SpawnT = 0f; e.Disp = e.Pos = Game.ArenaMid; e.Facing = 0f;
        if (Game.IsReaper(type)) g.Reapers = null;
        else if (e.Boss == null) {
          string own = type == EnemyType.HiveQueen ? "Queen" : type == EnemyType.StormHerald ? "Herald" : type == EnemyType.Duelist ? "Duel" : type == EnemyType.Singularity ? "Sing" : type == EnemyType.Devourer ? "Devour" : type.ToString();
          typeof(Enemy).GetField("Boss").SetValue(e, Activator.CreateInstance(typeof(Enemy).GetProperty(own).PropertyType));
        }
        if (stage > 0) { var b = e.Boss; var sf = RecIn(b, "Stage"); sf.SetValue(b, Enum.ToObject(sf.FieldType, stage)); }
      }
      int n = Mathf.Max(1, Mathf.RoundToInt(clip.Len * RecFps)) + 1; marks.Add(clip.Name + " " + frame + " " + (frame + n - 1));
      for (int i = 0; i < n; i++, frame++) {
        Time.frameCount++; Time.time += 1f / RecFps; Time.unscaledTime += 1f / RecFps; g.AnimT += 1f / RecFps;
        float t = g.AnimT, at = Mathf.Min(clip.Len - (clip.Loops ? 0f : 0.0001f), i / RecFps);
        var look = lookOf.Invoke(app, new object[] { type }); var face = (Delegate)RecIn(look, "Face").GetValue(look); var draw = (Delegate)RecIn(look, "Draw").GetValue(look);
        typeof(ArenaApp).GetMethod("MsStepOn", f2).Invoke(app, new object[] { e, 1f });
        if (face != null) face.DynamicInvoke(e, t);  // (its motion, this frame's: what it would play by itself, replaced below)
        var s = motionHad.Invoke(app, new object[] { e });
        foreach (var m in new[] { s, type == EnemyType.DualReaper ? RecIn(s, "Back").GetValue(s) : null }) {
          if (m == null) continue;
          byte bits; RecIn(m, "Clip").SetValue(m, clip.Name); RecIn(m, "At").SetValue(m, at); RecIn(m, "Face").SetValue(m, 0f);
          clips.Pose(clip, clip.Loops && i == n - 1 ? 0f : at, (float[])RecIn(m, "V").GetValue(m), (float[])RecIn(m, "Loose").GetValue(m), out bits); RecIn(m, "Bits").SetValue(m, bits);
        }
        var parts = new List<BmPart>(); var bents = new List<bool>(); var axes = new List<Vector3>();
        RecF("pvCam").SetValue(app, new Vector3(900f, 0f, 420f)); RecF("pvFwd").SetValue(app, new Vector3(-900f, 0f, -390f).normalized);  // (before it, a little above: the Eclipse and the Singularity face whoever looks)
        begin.Invoke(app, new object[] { V2.Zero, 0f, 1f, Rgba.White, 54f }); RecF("gmOn").SetValue(app, false); RecF("bmVn").SetValue(app, 0); RecF("bmTn").SetValue(app, 0);
        ArenaApp.BmPlaced = (p, bent, o, x, y, z) => { parts.Add(p); bents.Add(bent); axes.Add(x); axes.Add(y); axes.Add(z); axes.Add(o); };
        if (clip.Name[0] == 'b' && clip.Name.Length > 1 && char.IsUpper(clip.Name[1])) {  // (a burst of rubble, as CoBroken and DrawDevourerAir have it: not the boss)
          typeof(ArenaApp).GetMethod("BmBoss", f2).Invoke(app, new object[] { "Colossus" });
          typeof(ArenaApp).GetMethod("CoPieces", f2).Invoke(app, new object[] { boss == "Devourer" ? recDevourChips : clips.Columns, RecIn(s, "Loose").GetValue(s), RecIn(s, "V").GetValue(s), 1, 0f, Rgba.White });
        }
        else draw.DynamicInvoke(e, Rgba.White, t);
        ArenaApp.BmPlaced = null; solids += RecGet<IList>("m3Solids").Count;
        var v = RecGet<Vector3[]>("bmV"); int at0 = 0;
        if (loaded.Count != named || parts.Any(p => !names.ContainsKey(p))) {
          named = loaded.Count;
          foreach (DictionaryEntry m in loaded) if (m.Value != null) foreach (DictionaryEntry q in (IDictionary)typeof(BmModel).GetField("parts", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(m.Value)) { var lv = (BmPart[])q.Value; for (int l = lv.Length - 1; l >= 0; l--) { names[lv[l]] = m.Key + "." + q.Key; levels[lv[l]] = l; } }
        }
        var seen = new Dictionary<string, int>();
        for (int k = 0; k < parts.Count; k++) {
          var p = parts[k]; string name; if (!names.TryGetValue(p, out name)) name = "part" + p.Id;
          int mesh; if (!meshAt.TryGetValue(p, out mesh)) { meshAt[p] = mesh = meshes.Count; meshes.Add(p); }
          int level = levels.ContainsKey(p) ? levels[p] : 0; if (level > 0) name += " simpler";
          int no; seen.TryGetValue(name, out no); seen[name] = no + 1; string key = no == 0 ? name : name + " " + (no + 1);
          RecTrack tr; if (!tracks.TryGetValue(key, out tr)) tracks[key] = tr = new RecTrack { Mesh = mesh, Name = key };
          if (tr.Mesh != mesh) throw new Exception(key + " is two shapes");
          bool bent = bents[k]; tr.Frames++; tr.W.Write(frame); tr.W.Write(bent ? 1 : 0);
          if (!bent) for (int r = 0; r < 4; r++) { var q = axes[k * 4 + r]; tr.W.Write(q.x); tr.W.Write(q.y); tr.W.Write(q.z); }
          else for (int i2 = 0; i2 < p.V.Length; i2++) { var q = v[at0 + i2]; tr.W.Write(q.x); tr.W.Write(q.y); tr.W.Write(q.z); }
          at0 += p.V.Length;
        }
      }
    }
    using (var w = new BinaryWriter(File.Create(file))) {
      w.Write(frame); w.Write(marks.Count); foreach (var m in marks) w.Write(m);
      w.Write(meshes.Count);
      foreach (var p in meshes) {
        w.Write(p.V.Length); w.Write(p.T.Length / 3);
        for (int i = 0; i < p.V.Length; i++) { w.Write(p.V[i].x); w.Write(p.V[i].y); w.Write(p.V[i].z); w.Write(p.C[i].R); w.Write(p.C[i].G); w.Write(p.C[i].B); w.Write(p.C[i].A); w.Write(p.Gloss[i]); w.Write(p.Glow[i] ? 1f : 0f); }
        foreach (var i in p.T) w.Write((int)i);
      }
      w.Write(tracks.Count);
      foreach (var t in tracks.Values) { w.Write(t.Name); w.Write(t.Mesh); w.Write(t.Frames); w.Write(((MemoryStream)t.W.BaseStream).ToArray()); }
    }
    Console.Error.WriteLine(boss + ": " + marks.Count + " clips, " + frame + " frames, " + tracks.Count + " parts" + (solids > 0 ? " (left out: " + solids + " of the kit's own solids, its sparks and arcs)" : ""));
  }
}
