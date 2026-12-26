using System; using System.Collections.Generic; using System.IO; using System.Linq; using System.Reflection; using Arena; using UnityEngine;
// WALKCLIP=<every>[,<from>,<to>] (GPU=1 VIEW=3d; walk.sh runs it and makes the videos): how figures walk (Core/WalkMotion.cs), a frame after another as it
// goes to the graphics card (x-000.gpu, ...), and x.steps: what each shows.
//   WALKWHO=<class>/<role>[/<WeaponId>] (default Soldier/Dps): that player runs, strafes, backs off, stops, turns where it stands and runs a circle
//   WALKWHO=<EnemyType>,<EnemyType>,... these enemies walk to the right side by side, at their own speed. WALKZOOM (default 4), WALKTILT (the
//   camera's, degrees: 30 as in the game, 80 nearly from the side).
static partial class Shot {
  static bool WalkClip(string name, Action frame) {
    var env = Environment.GetEnvironmentVariable("WALKCLIP"); if (env == null) return false;
    var q = env.Split(',').Select(int.Parse).ToArray(); int every = q[0], from = q.Length > 1 ? q[1] : 0, to = q.Length > 2 ? q[2] : 330;
    const BindingFlags inst = BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance;
    float zoom = float.Parse(Environment.GetEnvironmentVariable("WALKZOOM") ?? "4", System.Globalization.CultureInfo.InvariantCulture); float tilt = float.Parse(Environment.GetEnvironmentVariable("WALKTILT") ?? "0", System.Globalization.CultureInfo.InvariantCulture); string who = Environment.GetEnvironmentVariable("WALKWHO") ?? "Soldier/Dps";
    var g = host.Game; g.Bot = false; bool foes = !who.Contains("/");
    g.Enemies.Clear(); g.Bullets.Clear(); g.Zones.Clear(); g.Orbs.Clear(); g.Coins.Clear(); g.Loots.Clear(); g.Patches.Clear(); g.Props.Clear(); g.Minions.Clear(); g.Effects.Clear();
    g.RoomsUp = false; g.Layout = LayoutId.Open; g.LayoutAge = 5f; typeof(Game).GetField("rng", inst).SetValue(g, new System.Random(4));
    foreach (var p in g.Players.Values) if (p != me) p.Pos = p.Disp = new V2(150f, 820f);
    V2 home = foes ? new V2(1450f, 820f) : new V2(520f, 400f);
    if (!foes) {
      var k = who.Split('/'); me.Kit = (Kit)Enum.Parse(typeof(Kit), k[0]); me.Role = (Role)Enum.Parse(typeof(Role), k[1]); me.Def = Defs.Get(me.Role);
      me.Weapon = k.Length > 2 ? Defs.WeaponOf((WeaponId)Enum.Parse(typeof(WeaponId), k[2])) : Defs.Weapon(me.Role, me.Kit, 0);
    }
    me.MaxHp = me.Hp = 500f; me.Pos = me.Disp = home; me.Aim = 0f; me.FireCd = 0f;
    Func<EnemyType, V2, Enemy> put = (type, at) => { var e = (Enemy)typeof(Game).GetMethod("SpawnEnemyAt", inst).Invoke(g, new object[] { type, at, 0f, 0, false }); e.SpawnT = 0f; e.Spawning = false; e.Pos = e.Disp = at; return e; };
    var walkers = foes ? who.Split(',').Select((n1, i) => put((EnemyType)Enum.Parse(typeof(EnemyType), n1), new V2(560f, 360f + 62f * i))).ToList() : new List<Enemy>(); var pace = walkers.Select(e => e.Speed).ToList();
    put(EnemyType.Brute, new V2(1500f, 80f));  // (the wave goes on)
    var keep = new HashSet<int>(g.Enemies.Keys);
    var set = new Action<string, object>((k, v) => typeof(ArenaApp).GetField(k, f2).SetValue(app, v)); int n = 0; var steps = new List<string>(); V2 cam = home;
    Input.mousePosition = new Vector3(1275f, 5f, 0f);  // (its cross out of the picture)
    for (int i = -20; i < to; i++) {
      g.State = MatchState.Fighting; me.InvulnT = 0f; me.Hp = me.MaxHp; me.Flash = 0f; string now;
      foreach (var id in g.Enemies.Keys.ToList()) if (!keep.Contains(id)) g.Enemies.Remove(id);
      V2 move = V2.Zero; float aim = me.Aim;
      if (foes) {
        now = who; for (int w = 0; w < walkers.Count; w++) { var e = walkers[w]; e.Pos = e.Disp = i < 10 || i > 200 ? e.Pos : e.Pos + new V2(pace[w] / 60f, 0f); e.Facing = 0f; e.FireT = 99f; }
        cam = walkers.Aggregate(V2.Zero, (a, e) => a + e.Disp) / walkers.Count;
      } else {
        if (i < 10) { now = "Standing"; aim = 0f; }
        else if (i < 70) { now = "Running"; move = new V2(1f, 0f); aim = 0f; }
        else if (i < 120) { now = "Strafing"; move = new V2(0f, 1f); aim = 0f; }
        else if (i < 170) { now = "Backing off"; move = new V2(-1f, 0f); aim = 0f; }
        else if (i < 190) { now = "Stopped"; aim = 0f; }
        else if (i < 250) { now = "Turning where it stands"; aim = (i - 190) / 60f * 4.4f; }
        else { now = "Running a circle"; aim = 4.4f + (i - 250) / 60f * 2.6f; move = V2.FromAngle(aim); }
        HostInput = () => new PlayerInput { AimAt = me.Pos + V2.FromAngle(aim) * 220f, Move = move };
      }
      if (!foes) { Step(host); me.Disp = me.Pos; me.Flash = 0f; cam = me.Disp; } else { g.AnimT += 1f / 60f; }
      Time.time += 1f / 60f; Time.unscaledTime += 1f / 60f; Time.deltaTime = Time.unscaledDeltaTime = 1f / 60f; Time.frameCount++;
      var lean = (V2)typeof(ArenaApp).GetField("tdLean", f2).GetValue(app); if (tilt > 0f) { set("tdLoaded", true); set("tdTiltV", tilt); }
      set("camZoom", zoom); set("camFocus", cam - new V2(lean.X, -lean.Y) + new V2(0f, tilt > 0f ? 0f : -14f)); set("trauma", 0f); if (Environment.GetEnvironmentVariable("REDUCED") != null) set("fxReduced", true);
      if (i >= from && (i - from) % every == 0) { GpuRecord(name + "-" + n++.ToString("000"), true, frame); steps.Add(now); }
      else { Graphics.Card = (m, x, y, z) => { }; frame(); Graphics.Card = null; }
      GL.Tris.Clear(); GUI.Log.Clear();
    }
    File.WriteAllLines(name + ".steps", steps); Console.Error.WriteLine("{0} frames", n); Environment.Exit(0); return true;
  }
}
