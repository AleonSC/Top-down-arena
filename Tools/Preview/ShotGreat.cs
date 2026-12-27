using System; using System.Collections.Generic; using System.IO; using System.Linq; using System.Reflection; using Arena; using UnityEngine;
// GREATCLIP=<every> (GPU=1 VIEW=3d; great.sh runs it and makes the videos): the Greatsword (Views/Models/GreatswordMoves.cs) played through the real game:
// <name>-chain-000.gpu, ...: Runaway with the button held, on three grunts that keep up with you; <name>-skewer-..: Skewer and Hurl through four of them into two more; <name>-parry-..: the chain cut short.
// GREATONLY=chain,skewer: only those. GREATZOOM (3.7).
static partial class Shot {
  static bool GreatClip(string name, Action frame) {
    var env = Environment.GetEnvironmentVariable("GREATCLIP"); if (env == null) return false;
    int every = int.Parse(env); var only = Environment.GetEnvironmentVariable("GREATONLY")?.Split(',');
    const BindingFlags inst = BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance;
    float zoom = float.Parse(Environment.GetEnvironmentVariable("GREATZOOM") ?? "3.7", System.Globalization.CultureInfo.InvariantCulture);
    var g = host.Game; g.Bot = false; var w = Defs.WeaponOf(WeaponId.Greatsword); V2 home = new V2(700f, 450f);
    Action<string, object> set = (k, v) => typeof(ArenaApp).GetField(k, f2).SetValue(app, v);
    g.RoomsUp = false; g.Layout = LayoutId.Open; g.LayoutAge = 5f; Input.mousePosition = new Vector3(640f, 360f, 0f);
    foreach (var p in g.Players.Values) if (p != me) p.Pos = p.Disp = new V2(150f, 820f);
    foreach (var tag in new[] { "chain", "skewer", "parry" }) {
      if (only != null && !only.Contains(tag)) continue;
      bool skewer = tag == "skewer", parry = tag == "parry";
      g.Enemies.Clear(); g.Bullets.Clear(); g.Zones.Clear(); g.Orbs.Clear(); g.Coins.Clear(); g.Loots.Clear(); g.Patches.Clear(); g.Props.Clear(); g.Minions.Clear(); g.Effects.Clear();
      typeof(Game).GetField("rng", inst).SetValue(g, new System.Random(4));
      me.Kit = w.Kit; me.Role = w.Role; me.Def = Defs.Get(w.Role); me.Weapon = w; me.MaxHp = me.Hp = 500f; me.Pos = me.Disp = home; me.Aim = 0f; me.FireCd = 0f; me.Combo = 0; me.GreatStep = 0; me.FangCd = 0f;
      typeof(Game).GetField("fangLocalCd", inst).SetValue(g, 0f);
      var foes = new Dictionary<Enemy, V2>();
      Action<V2, EnemyType> put = (at, type) => { var e = (Enemy)typeof(Game).GetMethod("SpawnEnemyAt", inst).Invoke(g, new object[] { type, at, 0f, 0, false }); e.SpawnT = 0f; e.Spawning = false; e.Pos = e.Disp = at; e.Speed = 0f; e.Hp = e.MaxHp = 1e6f; foes[e] = at - home; };
      foreach (var at in skewer ? new[] { new V2(70f, 4f), new V2(105f, -8f), new V2(140f, 7f), new V2(172f, -3f), new V2(300f, -34f), new V2(318f, 30f) } : new[] { new V2(78f, -46f), new V2(96f, 4f), new V2(74f, 52f) }) put(home + at, EnemyType.Grunt);
      put(new V2(1500f, 80f), EnemyType.Brute);  // (the wave goes on)
      var far = foes.Keys.Last();
      int n = 0, total = skewer ? 130 : parry ? 70 : 262; var steps = new List<string>();
      for (int i = -24; i < total; i++) {
        g.State = MatchState.Fighting; me.InvulnT = 0f; me.Hp = me.MaxHp; me.Flash = 0f;
        foreach (var id in g.Enemies.Keys.ToList()) if (!foes.ContainsKey(g.Enemies[id])) g.Enemies.Remove(id);
        foreach (var e in foes.Keys) { e.FireT = 99f; e.Hp = e.MaxHp; if (!skewer && !Game.Airborne(e) && e != far) e.Pos += (me.Pos + foes[e] - e.Pos) * 0.07f; }  // (they keep up with you)
        int now = i;
        HostInput = () => new PlayerInput { AimAt = skewer ? home + new V2(290f, 0f) : me.Pos + new V2(220f, 0f), WeaponAction = skewer && now == 8, Fire = !skewer && now >= 8 && now < (parry ? 40 : 212), Parry = parry && now >= 40 && now < 43 };
        Step(host); me.Disp = me.Pos; me.Flash = 0f; g.Orbs.Clear(); g.Coins.Clear(); g.Loots.Clear();
        Time.time += 1f / 60f; Time.unscaledTime += 1f / 60f; Time.deltaTime = Time.unscaledDeltaTime = 1f / 60f; Time.frameCount++;
        set("camZoom", skewer ? zoom * .78f : zoom); set("camFocus", skewer ? home + new V2(140f, -14f) : me.Pos + new V2(34f, -14f)); set("trauma", 0f);
        if (i >= 0 && i % every == 0) { GpuRecord(name + "-" + tag + "-" + n++.ToString("000"), true, frame); steps.Add(me.GreatStep == 0 ? "" : Game.GreatMoves[me.GreatStep].Name); }
        else { Graphics.Card = (a, x, y, z) => { }; frame(); Graphics.Card = null; }
        GL.Tris.Clear(); GUI.Log.Clear();
      }
      File.WriteAllLines(name + "-" + tag + ".steps", steps); File.WriteAllText(name + "-" + tag + ".log", "");
    }
    Environment.Exit(0); return true;
  }
}
