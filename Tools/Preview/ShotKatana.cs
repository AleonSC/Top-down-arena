using System; using System.Collections.Generic; using System.IO; using System.Linq; using System.Reflection; using Arena; using UnityEngine;
// KATANACLIP=<every>[,<from>,<to>] (GPU=1 VIEW=3d; katana.sh runs it and makes the videos): you with the Katana in the 3D view, three grunts to cut
// (they don't die): the whole combo, the quick slashes started again by the parry three times, then dashes back and forth. Each frame as it goes to the
// graphics card (x-000.gpu, ...), and x.steps: the step each shows. KATANAZOOM (default 2.5), KATANAHP=<health> (they die). REDUCED=1: Reduced effects.
static partial class Shot {
  static bool KatanaClip(string name, Action frame) {
    var env = Environment.GetEnvironmentVariable("KATANACLIP"); if (env == null) return false;
    ArenaApp.GgPick = int.Parse(Environment.GetEnvironmentVariable("HOLOSLAM") ?? "0");
    var q = env.Split(',').Select(int.Parse).ToArray(); int every = q[0], from = q.Length > 1 ? q[1] : 0, to = q.Length > 2 ? q[2] : 400;
    const BindingFlags inst = BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance;
    float zoom = float.Parse(Environment.GetEnvironmentVariable("KATANAZOOM") ?? "2.5", System.Globalization.CultureInfo.InvariantCulture), hp = float.Parse(Environment.GetEnvironmentVariable("KATANAHP") ?? "0");
    var g = host.Game; g.Bot = false; var w = Defs.WeaponOf(WeaponId.Katana);
    g.Enemies.Clear(); g.Bullets.Clear(); g.Zones.Clear(); g.Orbs.Clear(); g.Coins.Clear(); g.Loots.Clear(); g.Patches.Clear(); g.Props.Clear(); g.Minions.Clear(); g.Effects.Clear();
    g.RoomsUp = false; g.Layout = LayoutId.Open; g.LayoutAge = 5f; typeof(Game).GetField("rng", inst).SetValue(g, new System.Random(4));
    V2 home = new V2(700f, 450f), mid = home + new V2(66f, 0f);
    foreach (var p in g.Players.Values) if (p != me) p.Pos = p.Disp = new V2(150f, 820f);
    me.Kit = w.Kit; me.Role = w.Role; me.Def = Defs.Get(w.Role); me.Weapon = w; me.MaxHp = me.Hp = 500f; me.Pos = me.Disp = home; me.Aim = 0f; me.FireCd = 0f; me.KatanaNext = 0;
    var foes = new Dictionary<Enemy, V2>(); var spots = new[] { mid + new V2(-4f, -40f), mid + new V2(12f, 0f), mid + new V2(-4f, 40f) };
    Action<V2, EnemyType, float> put = (at, type, health) => { var e = (Enemy)typeof(Game).GetMethod("SpawnEnemyAt", inst).Invoke(g, new object[] { type, at, 0f, 0, false }); e.SpawnT = 0f; e.Spawning = false; e.Pos = e.Disp = at; e.Speed = 0f; e.Hp = e.MaxHp = health; foes[e] = at; };
    foreach (var s in spots) put(s, EnemyType.Grunt, hp > 0f ? hp : 1e6f);
    put(new V2(1500f, 80f), EnemyType.Brute, 1e6f);  // (the wave goes on)
    var set = new Action<string, object>((k, v) => typeof(ArenaApp).GetField(k, f2).SetValue(app, v)); int n = 0; var steps = new List<string>();
    string[] names = { "Slash 1", "Slash 2", "Slash 3", "Slash 4", "Slash 5", "Full-moon spin", "Ground slam", "Dash" }; string now = ""; byte seen = me.KatanaCount;
    Input.mousePosition = new Vector3(640f, 360f, 0f); const int A0 = 14, A1 = A0 + 70, B0 = 178, B1 = B0 + 118, C0 = 326; int tap = 0; bool left = false;  // the combo; parried; the dashes
    for (int i = -30; i < to; i++) {
      g.State = MatchState.Fighting; me.InvulnT = 0f; me.Hp = me.MaxHp; me.Flash = 0f;
      foreach (var id in g.Enemies.Keys.ToList()) if (!foes.ContainsKey(g.Enemies[id])) g.Enemies.Remove(id);
      foreach (var e in foes.Keys) { e.FireT = 99f; if (hp <= 0f) { e.Hp = e.MaxHp; e.Pos += (foes[e] - e.Pos) * 0.05f; } }
      bool a = i >= A0 && i < A1, b = i >= B0 && i < B1, c = i >= C0 && i < C0 + 56, dash = i >= C0 && i < C0 + 66 && (i - C0) % 22 == 0; V2 back = home - me.Pos;
      if (dash) left = me.Pos.X > mid.X;
      if (b && tap <= 0 && me.KatanaNext == Game.KatanaMoon && me.KatanaIdle > 0.06f) tap = 4;  // (a tap of the parry)
      bool parry = tap-- > 0; V2 walk = i >= A1 + 40 && i < C0 && back.Length > 6f ? back.Normalized() : V2.Zero, aim = new V2(left ? -1f : 1f, 0f);
      HostInput = () => new PlayerInput { AimAt = me.Pos + aim * 220f, Fire = a || b || c, Move = walk, Parry = parry, WeaponAction = dash };
      Step(host); me.Disp = me.Pos; me.Flash = 0f; g.Orbs.Clear(); g.Coins.Clear(); g.Loots.Clear();
      if (me.KatanaCount != seen) { seen = me.KatanaCount; now = names[me.KatanaStep]; }
      if (parry) now = "Parry"; else if (i == A1 + 60 || i == C0 - 12) now = "";
      Time.time += 1f / 60f; Time.unscaledTime += 1f / 60f; Time.deltaTime = Time.unscaledDeltaTime = 1f / 60f; Time.frameCount++;
      set("camZoom", zoom); set("camFocus", home + new V2(62f, 0f)); set("trauma", 0f); if (Environment.GetEnvironmentVariable("REDUCED") != null) set("fxReduced", true);
      if (i >= from && (i - from) % every == 0) { GpuRecord(name + "-" + n++.ToString("000"), true, frame); steps.Add(now); }
      else { Graphics.Card = (m, x, y, z) => { }; frame(); Graphics.Card = null; }
      GL.Tris.Clear(); GUI.Log.Clear();
    }
    File.WriteAllLines(name + ".steps", steps); Console.Error.WriteLine("{0} frames", n); Environment.Exit(0); return true;
  }
}
