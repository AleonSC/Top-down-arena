using System; using System.Collections.Generic; using System.IO; using System.Linq; using System.Reflection; using Arena; using UnityEngine;
// SLAMCLIP=<WeaponId>,<every>,<frames> (GPU=1 VIEW=3d; slams.sh runs it): you with a weapon that slams, played in the real game on a few grunts until its slam sends the
// ground rippling (Game/GroundRippleLook.cs), then <frames> frames from there, one in <every>, as they go to the graphics card (x-000.gpu, ...), and x.steps.
// Exits 1 if no slam ripples within 30 s. SLAMZOOM (1.7). SLAMSKIP=<n>: not the first n waves. SLAMFOES=<n> (3): a crowd. REDUCED=1: Reduced effects.
static partial class Shot {
  static bool SlamClip(string name, Action frame) {
    var env = Environment.GetEnvironmentVariable("SLAMCLIP"); if (env == null) return false;
    var q = env.Split(','); var id = (WeaponId)Enum.Parse(typeof(WeaponId), q[0]); int every = int.Parse(q[1]), frames = int.Parse(q[2]), skip = int.Parse(Environment.GetEnvironmentVariable("SLAMSKIP") ?? "0");
    const BindingFlags inst = BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance; var g = host.Game; g.Bot = false; var w = Defs.WeaponOf(id);
    float zoom = float.Parse(Environment.GetEnvironmentVariable("SLAMZOOM") ?? "1.7", System.Globalization.CultureInfo.InvariantCulture);
    g.Enemies.Clear(); g.Bullets.Clear(); g.Zones.Clear(); g.Orbs.Clear(); g.Coins.Clear(); g.Loots.Clear(); g.Patches.Clear(); g.Props.Clear(); g.Minions.Clear(); g.Effects.Clear();
    g.RoomsUp = false; g.Layout = LayoutId.Open; g.LayoutAge = 5f; typeof(Game).GetField("rng", inst).SetValue(g, new System.Random(4));
    V2 home = new V2(700f, 450f); foreach (var p in g.Players.Values) if (p != me) p.Pos = p.Disp = new V2(150f, 820f);
    me.Kit = w.Kit; me.Role = w.Role; me.Def = Defs.Get(w.Role); me.Weapon = w; me.MaxHp = me.Hp = 500f; me.Pos = me.Disp = home; me.Aim = 0f; me.FireCd = 0f; me.VgStance = (byte)(id == WeaponId.Vowguard ? 1 : 0); me.VgChain = VowguardMotion.DefaultPack;  // (Sanctuary: the Halo)
    var spawn = typeof(Game).GetMethod("SpawnEnemyAt", inst); var foes = new Dictionary<Enemy, V2>();
    Action<V2, EnemyType> put = (at, type) => { var e = (Enemy)spawn.Invoke(g, new object[] { type, at, 0f, 0, false }); e.SpawnT = 0f; e.Spawning = false; e.Pos = e.Disp = at; e.Speed = 0f; e.Hp = e.MaxHp = 1e6f; foes[e] = at; };
    put(home + new V2(55f, -30f), EnemyType.Grunt); put(home + new V2(60f, 28f), EnemyType.Grunt); put(home + new V2(105f, 0f), EnemyType.Grunt); put(new V2(1500f, 80f), EnemyType.Brute);
    for (int k = 3, most = int.Parse(Environment.GetEnvironmentVariable("SLAMFOES") ?? "3"); k < most; k++) put(home + new V2(80f, 0f) + V2.FromAngle(k * 2.4f) * (70f + 7f * k), EnemyType.Grunt);
    bool clicks = id == WeaponId.HeartFlail, alt = id == WeaponId.StormHammer || id == WeaponId.BoneGuard || id == WeaponId.WyvernStaff || id == WeaponId.BumbleRemote || id == WeaponId.GolemStaff;
    var set = new Action<string, object>((k, v) => typeof(ArenaApp).GetField(k, f2).SetValue(app, v)); Input.mousePosition = new Vector3(760f, 360f, 0f);
    var waves = (System.Collections.IList)typeof(ArenaApp).GetField("grWaves", f2).GetValue(app); var steps = new List<string>(); int n = 0, from = -1, before = 0;
    for (int i = 0; i < 1800 && (from < 0 || i < from + frames); i++) {
      bool fire = i > 20 && (!clicks || i % 24 < 3) && !(id == WeaponId.StormHammer || id == WeaponId.WyvernStaff), press = alt && i > 60 && i % 150 == 0;
      HostInput = () => new PlayerInput { AimAt = me.Pos + new V2(100f, 0f), Fire = fire, WeaponAction = press };
      g.State = MatchState.Fighting; me.Hp = me.MaxHp; Step(host); me.Disp = me.Pos; me.Flash = 0f; me.InvulnT = Math.Min(me.InvulnT, 0.01f);
      foreach (var k in g.Enemies.Keys.ToList()) if (!foes.ContainsKey(g.Enemies[k])) g.Enemies.Remove(k);
      foreach (var e in foes.Keys) { e.Hp = e.MaxHp; e.FireT = 99f; e.Pos += (foes[e] - e.Pos) * 0.06f; } g.Orbs.Clear(); g.Coins.Clear(); g.Loots.Clear();
      Time.time += 1f / 60f; Time.unscaledTime += 1f / 60f; Time.deltaTime = Time.unscaledDeltaTime = 1f / 60f; Time.frameCount++;
      set("camZoom", zoom); set("camFocus", home + new V2(60f, 0f)); set("trauma", 0f); if (Environment.GetEnvironmentVariable("REDUCED") != null) set("fxReduced", true);
      if (from >= 0 && (i - from) % every == 0) { GpuRecord(name + "-" + n++.ToString("000"), true, frame); steps.Add(id.ToString()); }
      else { Graphics.Card = (m, x, y, z) => { }; frame(); Graphics.Card = null; }
      GL.Tris.Clear(); GUI.Log.Clear();
      if (from < 0 && waves.Count > before && skip-- <= 0) from = i + 1;
      before = waves.Count;
    }
    File.WriteAllLines(name + ".steps", steps); Console.Error.WriteLine(from < 0 ? id + ": no slam rippled" : id + ": rippled at frame " + from); Environment.Exit(from < 0 ? 1 : 0); return true;
  }
}
