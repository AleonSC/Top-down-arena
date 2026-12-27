using System; using System.Collections.Generic; using System.IO; using System.Linq; using System.Reflection; using Arena; using UnityEngine;
// KNCLIP=<show>[,<every>] (GPU=1 VIEW=3d; knuckles.sh runs it): the Arc Knuckles played in the real game on a few enemies. Shows: combo (Sky Breaker, held), chain
// (a Chain Fist into its Haymaker on the floor), air (an Uppercut, then the Chain Fist from the air, and the combo goes on), heavy (pulled to a Heavy one, from the air), counter, hang (up to the Uppercut, or the Flurry with KNHANG=2, then left hanging and down).
// Each frame as it goes to the graphics card (x-000.gpu, ...), and x.steps: the move each shows. KNZOOM (3), KNAT=<x>,<y>: the middle of the picture, px from the player; KNAIM=<degrees>: the way they face; KNFROM=<s>: filmed from there.
static partial class Shot {
  static bool KnuckleClip(string name, Action frame) {
    var env = Environment.GetEnvironmentVariable("KNCLIP"); if (env == null) return false;
    var q = env.Split(','); string show = q[0]; int every = q.Length > 1 ? int.Parse(q[1]) : 1; var inv = System.Globalization.CultureInfo.InvariantCulture;
    float zoom = float.Parse(Environment.GetEnvironmentVariable("KNZOOM") ?? "2.8", inv);
    const BindingFlags inst = BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance; var g = host.Game; g.Bot = false; var w = Defs.WeaponOf(WeaponId.ArcKnuckles);
    g.Enemies.Clear(); g.Bullets.Clear(); g.Zones.Clear(); g.Orbs.Clear(); g.Coins.Clear(); g.Loots.Clear(); g.Patches.Clear(); g.Props.Clear(); g.Minions.Clear(); g.Effects.Clear();
    g.RoomsUp = false; g.Layout = LayoutId.Open; g.LayoutAge = 5f; typeof(Game).GetField("rng", inst).SetValue(g, new System.Random(4));
    V2 home = new V2(700f, 450f); foreach (var p in g.Players.Values) if (p != me) p.Pos = p.Disp = new V2(150f, 820f);
    me.Kit = w.Kit; me.Role = w.Role; me.Def = Defs.Get(w.Role); me.Weapon = w; me.MaxHp = me.Hp = 500f; me.Pos = me.Disp = home; me.Aim = float.Parse(Environment.GetEnvironmentVariable("KNAIM") ?? "0", inv) * Mathf.Deg2Rad; me.FireCd = 0f; me.KnuckleArmed = show == "counter"; me.KnuckleArmedT = 9f;
    var spawn = typeof(Game).GetMethod("SpawnEnemyAt", inst); var foes = new List<Enemy>();
    Func<V2, EnemyType, Enemy> put = (at, type) => { var e = (Enemy)spawn.Invoke(g, new object[] { type, at, 0f, 0, false }); e.SpawnT = 0f; e.Spawning = false; e.Pos = e.Disp = at; e.Speed = 0f; e.Hp = e.MaxHp = 1e6f; foes.Add(e); return e; };
    bool near = show != "chain" && show != "hang"; if (near) { put(home + new V2(57f, 0f), EnemyType.Grunt); put(home + new V2(74f, -24f), EnemyType.Grunt); put(home + new V2(78f, 26f), EnemyType.Grunt); }
    Enemy mark = null; if (show == "heavy") mark = put(home + new V2(215f, -10f), (EnemyType)Array.FindIndex(Defs.Enemies, d => d != null && d.Heavy && !d.IsBoss));
    else if (show != "combo" && show != "counter" && show != "hang") { mark = put(home + new V2(185f, 0f), EnemyType.Grunt); put(home + new V2(205f, -36f), EnemyType.Grunt); put(home + new V2(212f, 34f), EnemyType.Grunt); }
    var other = put(new V2(1500f, 80f), EnemyType.Brute); var keep = new HashSet<Enemy>(foes);
    var set = new Action<string, object>((k, v) => typeof(ArenaApp).GetField(k, f2).SetValue(app, v)); Input.mousePosition = new Vector3(820f, 340f, 0f); var steps = new List<string>(); var atq = Environment.GetEnvironmentVariable("KNAT"); V2 at0 = atq != null ? new V2(float.Parse(atq.Split(',')[0], inv), float.Parse(atq.Split(',')[1], inv)) : new V2(near && show == "combo" || show == "counter" ? 40f : 90f, -20f); int n = 0; bool pressed = false; float since = 0f, end = show == "combo" ? 3.7f : show == "air" ? 3.6f : show == "heavy" ? 2.6f : show == "hang" ? 2.9f : 1.9f; float turn = float.Parse(Environment.GetEnvironmentVariable("KNAIM") ?? "0", inv) * Mathf.Deg2Rad, film = float.Parse(Environment.GetEnvironmentVariable("KNFROM") ?? "0", inv); var stop = Environment.GetEnvironmentVariable("KNHANG") == "2" ? KnuckleMove.Flurry : KnuckleMove.Uppercut; bool hung = false;
    for (int i = -20; i < end * 60f; i++) {
      float t = i / 60f; hung |= me.KnuckleMove == stop; bool fire = show == "hang" ? t > 0.15f && !hung : show == "combo" ? t > 0.15f && t < 2.5f : show == "counter" ? t > 0.15f && t < 0.2f : show == "chain" ? t > 0.7f && t < 0.9f : t > 0.15f && t < (show == "air" ? 2.75f : 1.75f), alt = false;
      if (!pressed && (show == "chain" && t > 0.15f || (show == "air" || show == "heavy") && me.KnuckleAir && (since += 1f / 60f) > 0.12f)) { pressed = true; alt = true; }
      HostInput = () => new PlayerInput { AimAt = alt && mark != null ? mark.Pos : me.Pos + V2.FromAngle(turn) * 220f, Fire = fire, WeaponAction = alt };
      g.State = MatchState.Fighting; me.Hp = me.MaxHp; Step(host); me.Disp = me.Pos; me.Flash = 0f; me.InvulnT = Math.Min(me.InvulnT, 0.01f);
      foreach (var id in g.Enemies.Keys.ToList()) if (!keep.Contains(g.Enemies[id])) g.Enemies.Remove(id);
      foreach (var e in foes) { e.Hp = e.MaxHp; e.FireT = 99f; } g.Orbs.Clear(); g.Coins.Clear(); g.Loots.Clear(); g.Bullets.Clear();
      Time.time += 1f / 60f; Time.unscaledTime += 1f / 60f; Time.deltaTime = Time.unscaledDeltaTime = 1f / 60f; Time.frameCount++;
      set("camZoom", zoom); set("camFocus", home + at0); set("trauma", 0f);
      if (t >= film && i % every == 0) { GpuRecord(name + "-" + n++.ToString("0000"), true, frame); steps.Add(me.KnuckleMove == KnuckleMove.None ? "" : me.KnuckleMove.ToString()); }
      else { Graphics.Card = (m, x, y, z) => { }; frame(); Graphics.Card = null; }
      GL.Tris.Clear(); GUI.Log.Clear();
    }
    File.WriteAllLines(name + ".steps", steps); Console.Error.WriteLine("{0} frames", n); Environment.Exit(0); return true;
  }
}
