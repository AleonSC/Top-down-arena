using System; using System.Collections.Generic; using System.IO; using System.Linq; using System.Reflection; using Arena; using UnityEngine;

// The Warden's iron ball (Core/WardenBall.cs, Game/WardenBallLook.cs), the real one: shackle.sh runs it and makes the video.
// SHACKLECLIP=<every>[,<from>,<to>] (GPU=1 VIEW=3d): he slams his baton down, a ball drops in beside you, its shackle snaps onto your ankle; you
// drag it about, slowed, then shoot it apart. SHACKLEZOOM, SHACKLEGUN=<WeaponId>.
static partial class Shot {
  static bool ShackleClip(string name, Action frame) {
    var env = Environment.GetEnvironmentVariable("SHACKLECLIP"); if (env == null) return false;
    var q = env.Split(',').Select(int.Parse).ToArray(); int every = q[0], from = q.Length > 2 ? q[1] : 0, to = q.Length > 2 ? q[2] : 530;
    const BindingFlags inst = BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance;
    float zoom = float.Parse(Environment.GetEnvironmentVariable("SHACKLEZOOM") ?? "2.7", System.Globalization.CultureInfo.InvariantCulture);
    var g = host.Game; var me = g.Players.Values.First(p => p.Id == host.Game.Me.Id); g.Bot = false;
    g.Enemies.Clear(); g.Bullets.Clear(); g.Zones.Clear(); g.Orbs.Clear(); g.Coins.Clear(); g.Loots.Clear(); g.Patches.Clear(); g.Props.Clear(); g.Minions.Clear(); g.Effects.Clear();
    V2 mid = Game.ArenaMid, home = mid + new V2(-40f, 90f);
    foreach (var p in g.Players.Values) if (p != me) p.Pos = p.Disp = new V2(150f, 820f);
    var gun = Defs.WeaponOf((WeaponId)Enum.Parse(typeof(WeaponId), Environment.GetEnvironmentVariable("SHACKLEGUN") ?? "BurstSmg")); me.Kit = gun.Kit; me.Role = gun.Role; me.Def = Defs.Get(gun.Role); me.Weapon = gun; me.FireCd = 0f;
    g.RoomsUp = false; g.Layout = LayoutId.Open; g.LayoutAge = 5f;
    me.Pos = me.Disp = home; me.MaxHp = me.Hp = 500f; me.ShieldHp = me.ShieldT = me.DomeT = me.AegisT = me.UltT = 0f;
    var e = movesOf = (Enemy)typeof(Game).GetMethod("SpawnEnemyAt", inst).Invoke(g, new object[] { EnemyType.Warden, mid, 0f, 0, false });
    e.Spawning = false; e.SpawnT = 0f; e.Speed = 0f; V2 stand = mid + new V2(0f, -70f);
    var w = e.Warden = new WardenState { Stage = WardenStage.Count, Turn = WardenTurn.Rest, TurnLen = 99f, BallsCalled = true }; Enemy k = null; float broke = 99f;
    var set = new Action<string, object>((f, v) => typeof(ArenaApp).GetField(f, f2).SetValue(app, v)); var steps = new List<string>(); int n = 0;
    V2 cam = home;
    for (int i = -40; i < to; i++) {
      float T = i / 60f;
      g.State = MatchState.Fighting; me.InvulnT = 0f; me.Hp = me.MaxHp; me.Flash = 0f;
      foreach (var id in g.Enemies.Keys.ToList()) if (g.Enemies[id] != e && g.Enemies[id].Type != EnemyType.IronBall) g.Enemies.Remove(id);
      // you: stand, run off with it, turn back round it, then stop and shoot it
      V2 go = V2.Zero; if (i == 0) w.BallsCalled = false; k = g.EnemiesOf(EnemyType.IronBall).FirstOrDefault(b => b.LinkId == me.Id); bool fire = T > 5.3f && k != null; if (T > 2f && k == null && broke > 9f) broke = T;
      if (T > 0.5f && T < 1.3f) go = new V2(0.55f, 0.1f);
      else if (T > 2.2f && T < 3.5f) go = new V2(1f, 0.12f);
      else if (T >= 3.5f && T < 4.3f) go = new V2(-0.15f, 1f);
      else if (T >= 4.3f && T < 5.2f) go = new V2(-1f, -0.1f);
      else if (T > 7.6f) go = new V2(-0.9f, -0.5f);
      if (go.Length > 1f) go = go.Normalized();
      V2 aim = k != null ? k.Pos : me.Pos + (go.Length > 0.1f ? go : new V2(0f, -1f)) * 200f;
      HostInput = () => new PlayerInput { AimAt = aim, Move = go, Fire = fire };
      if (i != 0) w.Turn = WardenTurn.Rest; w.TurnT = 1f; w.TurnLen = 99f; e.FireT = 99f; e.Pos = e.Disp = stand; e.Hp = e.MaxHp;
      Step(host);
      me.Disp = me.Pos; e.Pos = e.Disp = stand; e.Facing = (me.Pos - stand).Angle;
      g.Orbs.Clear(); g.Coins.Clear(); g.Loots.Clear();
      Time.time += 1f / 60f; Time.unscaledTime += 1f / 60f; Time.deltaTime = Time.unscaledDeltaTime = 1f / 60f; Time.frameCount++;
      V2 want = (me.Pos * 3f + stand + (k != null ? k.Pos : me.Pos) * 2f) / 6f + new V2(0f, 8f); if (k == null && T > broke + 0.9f || k != null && k.Phase != Game.BallOn) want = (me.Pos * 1.2f + stand) / 2.2f + new V2(0f, 14f); cam += (want - cam) * 0.07f; if (i <= 0) cam = want;
      set("camZoom", zoom); set("camFocus", cam); set("trauma", 0f);
      if (i >= from && (i - from) % every == 0) {
        GpuRecord(name + "-" + n++.ToString("000"), true, frame);
        steps.Add(T < Game.IronLand - Game.IronFall ? "Slams his baton" : T < Game.IronLand ? "Ball drops in" : T < Game.IronSnap ? "Shackle whips out" : T < 2.1f ? "Snaps on" : k == null ? "Broken: free" : fire ? "Shoot the ball" : "Dragging it: slowed");
      } else { Graphics.Card = (m, x, y, z) => { }; frame(); Graphics.Card = null; }
      GL.Tris.Clear(); GUI.Log.Clear();
    }
    File.WriteAllLines(name + ".steps", steps); Console.Error.WriteLine("{0} frames", n); Environment.Exit(0); return true;
  }
}
