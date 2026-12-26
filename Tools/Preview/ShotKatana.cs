using System; using System.Collections.Generic; using System.IO; using System.Linq; using System.Reflection; using Arena; using UnityEngine;
// KATANACLIP=<moves 0-3>,<trail 0-2>[,<every>[,<from>,<to>]] (GPU=1 VIEW=3d; katana.sh runs it and makes the videos): you with the Katana in the 3D view, three grunts to cut
// (they don't die): Hayate's combo, a walk back, the switch, Senbon's combo. Each frame as it goes to the graphics card (x-000.gpu, ...), and x.steps: the
// step each shows. KATANAZOOM (default 2.5), KATANAHP=<health> (they die, and new ones come). REDUCED=1: Reduced effects.
static partial class Shot {
  static bool KatanaClip(string name, Action frame) {
    var env = Environment.GetEnvironmentVariable("KATANACLIP"); if (env == null) return false;
    var q = env.Split(',').Select(int.Parse).ToArray(); int every = q.Length > 2 ? q[2] : 1, from = q.Length > 3 ? q[3] : 0, to = q.Length > 4 ? q[4] : 268;
    ArenaApp.KatanaMoves = q[0]; ArenaApp.KatanaTrail = q[1];
    const BindingFlags inst = BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance;
    float zoom = float.Parse(Environment.GetEnvironmentVariable("KATANAZOOM") ?? "2.5", System.Globalization.CultureInfo.InvariantCulture), hp = float.Parse(Environment.GetEnvironmentVariable("KATANAHP") ?? "0");
    var g = host.Game; g.Bot = false; var w = Defs.WeaponOf(WeaponId.Katana);
    g.Enemies.Clear(); g.Bullets.Clear(); g.Zones.Clear(); g.Orbs.Clear(); g.Coins.Clear(); g.Loots.Clear(); g.Patches.Clear(); g.Props.Clear(); g.Minions.Clear(); g.Effects.Clear();
    g.RoomsUp = false; g.Layout = LayoutId.Open; g.LayoutAge = 5f; typeof(Game).GetField("rng", inst).SetValue(g, new System.Random(4));
    V2 home = new V2(700f, 450f), mid = home + new V2(66f, 0f);
    foreach (var p in g.Players.Values) if (p != me) p.Pos = p.Disp = new V2(150f, 820f);
    me.Kit = w.Kit; me.Role = w.Role; me.Def = Defs.Get(w.Role); me.Weapon = w; me.MaxHp = me.Hp = 500f; me.Pos = me.Disp = home; me.Aim = 0f; me.FireCd = 0f; me.KatanaStance = me.KatanaHay = me.KatanaSen = 0;
    var foes = new Dictionary<Enemy, V2>(); var spots = new[] { mid + new V2(-4f, -40f), mid + new V2(12f, 0f), mid + new V2(-4f, 40f) };
    Action<V2, EnemyType, float> put = (at, type, health) => { var e = (Enemy)typeof(Game).GetMethod("SpawnEnemyAt", inst).Invoke(g, new object[] { type, at, 0f, 0, false }); e.SpawnT = 0f; e.Spawning = false; e.Pos = e.Disp = at; e.Speed = 0f; e.Hp = e.MaxHp = health; foes[e] = at; };
    foreach (var s in spots) put(s, EnemyType.Grunt, hp > 0f ? hp : 1e6f);
    put(new V2(1500f, 80f), EnemyType.Brute, 1e6f);  // (the wave goes on)
    var set = new Action<string, object>((k, v) => typeof(ArenaApp).GetField(k, f2).SetValue(app, v)); int n = 0; var steps = new List<string>();
    string[] names = { "Kiri", "Kaeshi", "Tsumuji", "Momentum Burst" }, names2 = { "Agari", "Kaeshi", "Engetsu", "Senbon", "Caltrops" }; string now = "Hayate"; int shown = -1; float last = 0f;
    Input.mousePosition = new Vector3(640f, 360f, 0f); const int A0 = 14, A1 = A0 + 54, B0 = 146, B1 = B0 + 94, Swap = 126;
    for (int i = -30; i < to; i++) {
      g.State = MatchState.Fighting; me.InvulnT = 0f; me.Hp = me.MaxHp; me.Flash = 0f;
      foreach (var id in g.Enemies.Keys.ToList()) if (!foes.ContainsKey(g.Enemies[id])) g.Enemies.Remove(id);
      foreach (var e in foes.Keys) { e.FireT = 99f; if (hp <= 0f) { e.Hp = e.MaxHp; e.Pos += (foes[e] - e.Pos) * 0.05f; } }
      if (i == Swap) { typeof(Game).GetMethod("HostKatanaSwitch", inst).Invoke(g, new object[] { me }); now = "Senbon"; }
      bool a = i >= A0 && i < A1, b = i >= B0 && i < B1; V2 back = home - me.Pos, look = mid - me.Pos;
      V2 aim = b || i > Swap || look.Length < 30f ? new V2(100f, 0f) : look;  // (Hayate cuts back and forth through them)
      V2 walk = i >= A1 + 32 && i < Swap + 12 && back.Length > 6f ? back.Normalized() : V2.Zero;
      HostInput = () => new PlayerInput { AimAt = me.Pos + aim.Normalized() * 220f, Fire = a || b, Move = walk };
      Step(host); me.Disp = me.Pos; me.Flash = 0f; g.Orbs.Clear(); g.Coins.Clear(); g.Loots.Clear();
      if ((a || b) && me.FireCd > last + 0.05f) { shown = me.KatanaStep; now = shown < 8 ? "Hayate: " + names[shown & 3] : "Senbon: " + names2[Math.Min(shown - 8, 4)]; }
      last = me.FireCd;
      Time.time += 1f / 60f; Time.unscaledTime += 1f / 60f; Time.deltaTime = Time.unscaledDeltaTime = 1f / 60f; Time.frameCount++;
      set("camZoom", zoom); set("camFocus", home + new V2(62f, 0f)); set("trauma", 0f); if (Environment.GetEnvironmentVariable("REDUCED") != null) set("fxReduced", true);
      if (i >= from && (i - from) % every == 0) { GpuRecord(name + "-" + n++.ToString("000"), true, frame); steps.Add(now); }
      else { Graphics.Card = (m, x, y, z) => { }; frame(); Graphics.Card = null; }
      GL.Tris.Clear(); GUI.Log.Clear();
    }
    File.WriteAllLines(name + ".steps", steps); Console.Error.WriteLine("{0} frames", n); Environment.Exit(0); return true;
  }
}
