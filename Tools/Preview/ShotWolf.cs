using System; using System.Collections.Generic; using System.IO; using System.Linq; using System.Reflection; using Arena; using UnityEngine;
// The Wolf Whistle through the real game (Core/WolfWhistle.cs, Core/MoonHowl.cs; looks Views/Models/WolfWhistleMoves.cs), a frame at a time for wolfclip.sh:
//   WOLFPLAY=<sweep|one|alt>[,<every>] (GPU=1 VIEW=3d). sweep: marks swept over four and called, twice. one: every mark on a Brute. alt: Moon Howl on a crowd, a whistle in its light.
// Env: WOLFPACKN: how many wolves (4; one: 2), WOLFZOOM, WOLFLABEL=1 (the time on the sheet).
static partial class Shot {
  static bool WolfPlayClip(string name, Action frame) {
    var env = Environment.GetEnvironmentVariable("WOLFPLAY"); if (env == null) return false;
    var q = env.Split(','); string look = q[0]; int every = q.Length > 1 ? int.Parse(q[1]) : 1, n = 0; var inv = System.Globalization.CultureInfo.InvariantCulture;
    const BindingFlags inst = BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance; var g = host.Game; g.Bot = false; bool alt = look == "alt", one = look == "one";
    g.Enemies.Clear(); g.Bullets.Clear(); g.Zones.Clear(); g.Orbs.Clear(); g.Coins.Clear(); g.Loots.Clear(); g.Patches.Clear(); g.Props.Clear(); g.Minions.Clear(); g.Effects.Clear(); g.RoomsUp = false; g.Layout = LayoutId.Open; g.LayoutAge = 5f;
    V2 home = new V2(640f, 460f), mate = new V2(150f, 820f);
    foreach (var p in g.Players.Values) { p.Stats = new Stats(); p.AegisT = 0f; foreach (var sl in p.Slots) sl.Id = AbilityId.None; if (p != me) p.Pos = p.Disp = mate; }
    me.Kit = Kit.Summoner; me.Role = Role.Dps; me.Def = Defs.Get(Role.Dps); me.Weapon = Defs.WeaponOf(WeaponId.WolfWhistle); me.MaxHp = me.Hp = me.Def.Hp; me.Pos = me.Disp = home; me.Aim = 0f;
    var ally = g.Players.Values.First(p => p != me); ally.Kit = Kit.Soldier; ally.Role = Role.Dps; ally.Def = Defs.Get(Role.Dps); ally.Weapon = Defs.Weapon(Role.Dps, Kit.Soldier, 0); ally.MaxHp = ally.Def.Hp; ally.Hp = ally.MaxHp;
    var foes = new List<Enemy>(); var spots = one ? new[] { new V2(210f, -10f) } : alt ? new[] { new V2(104f, -52f), new V2(150f, 8f), new V2(92f, 64f), new V2(196f, -58f), new V2(202f, 58f) } : new[] { new V2(182f, -96f), new V2(238f, -36f), new V2(240f, 36f), new V2(184f, 94f) };
    foreach (var s in spots) { var e = (Enemy)typeof(Game).GetMethod("SpawnEnemyAt", inst).Invoke(g, new object[] { one ? EnemyType.Brute : EnemyType.Grunt, home + s, 0f, 0, false }); e.SpawnT = 0f; e.Spawning = false; e.Speed = 0f; e.Pos = e.Disp = home + s; e.Hp = e.MaxHp = 1e6f; foes.Add(e); }
    g.ShowcaseWolves(me, int.Parse(Environment.GetEnvironmentVariable("WOLFPACKN") ?? (one ? "2" : "4")));
    var set = new Action<string, object>((k, v) => typeof(ArenaApp).GetField(k, f2).SetValue(app, v)); Input.mousePosition = new Vector3(-400f, 360f, 0f); float zoom = float.Parse(Environment.GetEnvironmentVariable("WOLFZOOM") ?? (alt ? "2.7" : "2.9"), inv), end = alt ? 4.2f : one ? 3.2f : 3.4f; var steps = new List<string>();
    Func<float, float> ease = u => { u = MathX.Clamp01(u); return u * u * (3f - 2f * u); };
    for (int i = -150; i < end * 60f; i++) {
      float t = i / 60f, turn = MathX.Fmod(Math.Max(0f, t), 1.7f); const float dt = 1f / 60f; bool press = alt && t >= 0.15f && t < 0.19f;
      bool fire = alt ? t > 2.1f && t < 2.75f : t >= 0.1f && turn >= 0.1f && turn < (one ? 1.15f : 0.95f);
      float a = one || alt ? 0f : -0.5f * ease(turn / 0.15f) + 1f * MathX.Clamp01((turn - 0.18f) / 0.72f) * (turn < 1f ? 1f : 1f) - 0.5f * ease((turn - 1f) / 0.3f); V2 aim = home + V2.FromAngle(a) * 240f;
      foreach (int id in new List<int>(g.Enemies.Keys)) if (!foes.Contains(g.Enemies[id])) g.Enemies.Remove(id);
      for (int k = 0; k < foes.Count; k++) { var e = foes[k]; e.FireT = 99f; e.Hp = 1e6f; e.Ang = MathX.Pi; if (t < 0f) e.Pos = home + spots[k]; else if (e.AirT <= 0f && !alt) e.Pos += (home + spots[k] - e.Pos).LimitLength(60f * dt); } g.State = MatchState.Fighting; me.Pos = home; me.InvulnT = 0f; ally.Pos = mate; ally.InvulnT = 0f; ally.Flash = 0f;
      foreach (var c in others) c.Poll();  // (drawing is slow: a guest that stays silent is dropped)
      host.Poll(); g.FixedStep(dt, new PlayerInput { AimAt = aim, Fire = fire, WeaponAction = press }); g.Update(dt); me.Disp = me.Pos = home; ally.Disp = mate; ally.Aim = 0f;
      Time.time += dt; Time.unscaledTime += dt; Time.deltaTime = Time.unscaledDeltaTime = dt; Time.frameCount++;
      set("camZoom", zoom); set("camFocus", home + new V2(alt ? 70f : 110f, alt ? -34f : -18f)); set("tdLean", V2.Zero); set("aimLine", false);
      if (i >= 0 && i % every == 0) { GpuRecord(name + "-" + n++.ToString("000"), true, frame); steps.Add(Environment.GetEnvironmentVariable("WOLFLABEL") == "1" ? t.ToString("0.00", inv) : ""); } else { Graphics.Card = (m, x, y, z) => { }; frame(); Graphics.Card = null; }
      GL.Tris.Clear(); GUI.Log.Clear();
    }
    File.WriteAllLines(name + ".steps", steps); Console.Error.WriteLine("{0} frames", n); Environment.Exit(0); return true;
  }
}
