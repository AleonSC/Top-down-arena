using System; using System.IO; using System.Reflection; using Arena; using UnityEngine;

// The Thug mockups (Game/ThugLooks.cs) as looping clips and a mob still, drawn by the real game code: thuglooks.py renders them.
//   THUGLOOKS=<folder> THUGSCENE=<look 0-4, 0 today's>,<walk|punch|charge|rage|mob>: writes <look>-<scene>-<frame>.tris (thuglooks.py runs them all).
partial class Shot {
  static void ThugLookFrames() {
    string dir = Environment.GetEnvironmentVariable("THUGLOOKS");
    if (dir == null) return;
    Directory.CreateDirectory(dir);
    var g = host.Game; g.Bot = false;
    var draw = typeof(ArenaApp).GetMethod("DrawWorld", f2);
    var spawn = typeof(Game).GetMethod("SpawnEnemyAt", BindingFlags.NonPublic | BindingFlags.Instance);
    var mid = new V2(800f, 445f);
    Action<V2, float> cam = (at, z) => { typeof(ArenaApp).GetField("camZoom", f2).SetValue(app, z); typeof(ArenaApp).GetField("camFocus", f2).SetValue(app, at); };
    Func<EnemyType, V2, float, Enemy> put = (ty, at, face) => {
      var e = (Enemy)spawn.Invoke(g, new object[] { ty, at, 0f, 0, false });
      e.SpawnT = 0f; e.Spawning = false; e.Pos = e.Disp = at; e.Facing = face; e.Traits = 0; e.Hp = e.MaxHp; e.Flash = 0f; return e;
    };
    Action clear = () => { g.Enemies.Clear(); g.Bullets.Clear(); g.Effects.Clear(); };
    Action<string> shoot = name => {
      GL.Tris.Clear(); GUI.Log.Clear(); Event.current = new Event { mousePosition = new Vector2 { x = -100, y = -100 } }; Event.current.type = EventType.Repaint;
      draw.Invoke(app, null);
      using (var w = new BinaryWriter(File.Create(Path.Combine(dir, name + ".tris")))) foreach (var v in GL.Tris) w.Write(v);
    };
    const float down = MathX.Pi / 2f, cycle = MathX.Tau / 5f;  // (a stride: sin(t * 5))
    float t0 = 4f * MathX.Tau;
    // one scene a run: taking its enemies away for the next would set off the kill effects
    var job = Environment.GetEnvironmentVariable("THUGSCENE").Split(','); int look = int.Parse(job[0]); string scene = job[1];
    var keys = Environment.GetEnvironmentVariable("THUGKEYS");  // THUGKEYS=4,17: only those frames
    var want = keys == null ? null : Array.ConvertAll(keys.Split(','), int.Parse);
    ArenaApp.ThugLook = look; clear();
    foreach (var p in g.Players.Values) p.Pos = p.Disp = new V2(0f, 9000f);
    if (scene != "mob") {
      cam(mid, 5f);
      int n = scene == "walk" ? 24 : scene == "punch" ? 28 : scene == "charge" ? 32 : 48;
      float off = scene == "punch" ? -26f : scene == "charge" ? -30f : -4f;
      var e = put(EnemyType.Thug, mid + new V2(0f, off), down);
      for (int i = 0; i < n; i++) {
        if (want != null && Array.IndexOf(want, i) < 0) continue;
        float s = i * 0.05f, t = t0;
        e.LarderStage = Game.LarderIdle; e.LarderT = 0f; e.Pos = e.Disp = mid + new V2(0f, off); e.Hp = e.MaxHp; e.Flash = 0f;
        if (scene == "walk") t += cycle * i / n;
        else if (scene == "punch") {  // a step, the wind-up (0.6 s), the jab (0.14 s, slowed a little to see it), a step on
          t += cycle * i / n;
          if (s >= 0.3f && s < 0.9f) { e.LarderStage = Game.LarderWinding; e.LarderT = Game.PunchWind - (s - 0.3f); }
          else if (s >= 0.9f && s < 1.1f) { e.LarderStage = Game.LarderActing; e.LarderT = Game.PunchFlash * (1f - Math.Min(0.99f, (s - 0.9f) / 0.2f)); }
        } else if (scene == "charge") {  // a short build-up, the lock (0.35 s), the rush out of the frame
          t += cycle * i / n;
          if (s >= 0.15f && s < 0.85f) { e.LarderStage = Game.ThugAiming; e.LarderT = Game.ChargeLock + Game.ChargeAim * (1f - (s - 0.15f) / 0.7f); }
          else if (s >= 0.85f && s < 1.2f) { e.LarderStage = Game.ThugLocked; e.LarderT = 1.2f - s; }
          else if (s >= 1.2f) { e.LarderStage = Game.ThugRushStage; e.LarderT = 0.3f; e.Pos = e.Disp = mid + new V2(0f, off + Game.ThugChargeSpeed * (s - 1.2f)); }
        } else {  // shot down a third at a time
          t += 2f * cycle * i / n;
          int step = i * 4 / n; float into = i - step * n / 4f;
          e.Hp = e.MaxHp * new[] { 1f, 0.66f, 0.33f, 0.06f }[step];
          e.Flash = step > 0 && into < 2f ? 0.1f : 0f;
        }
        g.AnimT = t; Time.time = Time.unscaledTime = 100f + s; Time.deltaTime = Time.unscaledDeltaTime = 0.05f; Time.frameCount++;
        shoot(look + "-" + scene + "-" + i.ToString("00"));
      }
      return;
    }
    // a mob at play size, you in the middle of it
    var me = g.Me; me.Pos = me.Disp = mid + new V2(70f, 40f); me.Aim = MathX.Pi;
    cam(mid, 1.5f);
    Action<EnemyType, float, float, float> mob = (ty, x, y, hp) => { var at = mid + new V2(x, y); var e = put(ty, at, (me.Pos - at).Angle); e.Hp = e.MaxHp * hp; };
    mob(EnemyType.Thug, -75f, -35f, 1f); mob(EnemyType.Thug, -25f, 105f, 0.25f); mob(EnemyType.Thug, 165f, -55f, 0.6f);
    mob(EnemyType.Rioter, -5f, -60f, 1f); mob(EnemyType.Rioter, -55f, 30f, 1f); mob(EnemyType.Rioter, 60f, -50f, 1f); mob(EnemyType.Rioter, -130f, 20f, 1f); mob(EnemyType.Rioter, 160f, 70f, 1f);
    mob(EnemyType.Shiv, -105f, 90f, 1f); mob(EnemyType.Shiv, 95f, 115f, 1f); mob(EnemyType.Guard, -170f, -45f, 1f);
    g.AnimT = t0 + 0.4f;
    shoot(look + "-mob-00");
  }
}
