using System; using System.IO; using Arena; using UnityEngine;
// FOECLIP=<EnemyType>,<seconds>[,<every>[,<how far you stand>]]: one enemy by itself in an empty arena, attacking you for real (it stands still, you can't be
// hurt), a frame every <every> ticks (4) as it goes to the graphics card: x-000.gpu, ... FOETURN=<deg> where you stand from it (90: below), ZOOM. foeclip.sh runs it, draws them
// and makes the GIF, e.g. foeclip.sh sniper Sniper,3.2,4,200
static partial class Shot {
  static bool FoeClip(string name, Action frame) {
    var env = Environment.GetEnvironmentVariable("FOECLIP"); if (env == null) return false;
    var ci = System.Globalization.CultureInfo.InvariantCulture; Func<string, string, float> num = (k, no) => float.Parse(Environment.GetEnvironmentVariable(k) ?? no, ci);
    var q = env.Split(','); var type = (EnemyType)Enum.Parse(typeof(EnemyType), q[0], true); int total = (int)(float.Parse(q[1], ci) * 60f), every = q.Length > 2 ? int.Parse(q[2]) : 4; float far = q.Length > 3 ? float.Parse(q[3], ci) : 200f;
    var g = host.Game; g.Bot = false; var me = g.Players[g.MyId]; const float tick = 1f / 60f;
    g.Enemies.Clear(); g.Bullets.Clear(); g.Effects.Clear(); g.Zones.Clear(); g.Props.Clear(); g.Minions.Clear(); g.Orbs.Clear(); g.Coins.Clear(); g.Loots.Clear(); g.Patches.Clear();
    g.RoomsUp = false; g.Layout = LayoutId.Open; g.LayoutAge = 5f; g.State = MatchState.Fighting;
    V2 at = new V2(700f, 400f), you = at + V2.FromAngle(num("FOETURN", "90") * MathX.Pi / 180f) * far;
    foreach (var p in g.Players.Values) if (p != me) p.Pos = p.Disp = new V2(150f, 820f);
    var e = (Enemy)typeof(Game).GetMethod("SpawnEnemyAt", f2).Invoke(g, new object[] { type, at, 0f, 0, false });
    e.SpawnT = 0f; e.Spawning = false; e.Pos = e.Disp = at; e.Hp = e.MaxHp = 1e6f; e.Facing = (you - at).Angle;
    typeof(ArenaApp).GetMethod("ClearJuice", f2).Invoke(app, null);
    int n = 0, shots = 0; var seen = new System.Collections.Generic.HashSet<int>();
    for (int i = 0; i < total; i++) {
      me.Pos = me.Disp = you; me.InvulnT = 1f; me.Aim = (at - you).Angle; e.Pos = e.Disp = at; g.StateTimer = 9f;
      Step(host); e.Pos = e.Disp = at;
      foreach (var b in g.Bullets.Values) if (b.Owner <= 0 && seen.Add(b.Id)) { shots++; Console.Error.WriteLine("shot at {0:0.00} s, frame {1}", i * tick, n); }
      Time.time += tick; Time.unscaledTime += tick; Time.frameCount++; Time.deltaTime = Time.unscaledDeltaTime = tick;
      typeof(ArenaApp).GetField("camZoom", f2).SetValue(app, num("ZOOM", "8")); typeof(ArenaApp).GetField("camFocus", f2).SetValue(app, at + V2.FromAngle((you - at).Angle) * num("FOEAHEAD", "14") - new V2(0f, 10f)); typeof(ArenaApp).GetField("tdLean", f2).SetValue(app, V2.Zero); typeof(ArenaApp).GetField("trauma", f2)?.SetValue(app, 0f);
      GL.Tris.Clear(); if (i % every == 0) GpuRecord(name + "-" + (n++).ToString("000"), true, frame); else frame();
    }
    Console.Error.WriteLine("foe clip: {0} frames, {1} shots", n, shots); return true;
  }
}
